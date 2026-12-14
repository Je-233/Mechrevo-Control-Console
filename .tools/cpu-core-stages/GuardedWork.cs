using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using PerformanceTuner.CpuTemperature;
using CpuCoreDiagnostic;

namespace CpuCoreStages;

internal sealed record TemperatureObservation(int TemperatureC, long Qpc, long DecisionQpc);

internal sealed record WorkResult(
    int? FirstC,
    int? LastC,
    int? PeakC,
    int UnitsCompleted,
    IReadOnlyList<TemperatureObservation> Observations,
    double? MaxCheckIntervalMs,
    long QpcFrequency);

internal sealed class WorkFailedException : Exception
{
    public WorkFailedException(string message, WorkResult evidence, Exception innerException)
        : base(message, innerException)
    {
        Evidence = evidence;
        Data[nameof(WorkResult)] = evidence;
    }

    public WorkResult Evidence { get; }
}

internal delegate void WorkUnitWorker(
    int threadIndex,
    int units,
    Action unitCompleted,
    CancellationToken token);

internal static class GuardedWork
{
    public const int Units = 480_000;
    public const int Threads = 12;

    private const int PayloadBytes = 64 * 1024;
    private const int PollMilliseconds = 50;
    private const int MaximumIntervalMilliseconds = 100;
    private const int MaximumStartingCelsius = 80;
    private const int SustainedCelsius = 90;
    private const int InstantCelsius = 95;
    private const int SustainedMilliseconds = 10_000;
    private static readonly TimeSpan MaximumDuration = TimeSpan.FromSeconds(15);
    private static readonly byte[] Payload = CreatePayload();
    private static readonly byte[] ExpectedHash = Convert.FromHexString(
        "7DACA2095D0438260FA849183DFC67FAA459FDF4936E1BC91EEC6B281B27E4C2");

    public static WorkResult Run(
        IReadOnlyList<ProcessorAddress> processors,
        Func<ProcessorAddress, IDisposable> pin,
        Func<int> readC,
        Func<bool> onAc,
        CancellationToken token) =>
        RunCore(processors, pin, readC, onAc, token, TimeProvider.System, null, RunHashWorker, Units, MaximumDuration);

    internal static WorkResult RunForTest(
        Func<int> readC,
        Func<bool> onAc,
        CancellationToken token,
        TimeProvider time,
        Action<TimeSpan, CancellationToken> wait,
        WorkUnitWorker worker,
        int units,
        TimeSpan maximumDuration,
        IReadOnlyList<ProcessorAddress>? processors = null,
        Func<ProcessorAddress, IDisposable>? pin = null) =>
        RunCore(processors, pin, readC, onAc, token, time, wait, worker, units, maximumDuration);

    private static WorkResult RunCore(
        IReadOnlyList<ProcessorAddress>? processors,
        Func<ProcessorAddress, IDisposable>? pin,
        Func<int> readC,
        Func<bool> onAc,
        CancellationToken token,
        TimeProvider time,
        Action<TimeSpan, CancellationToken>? wait,
        WorkUnitWorker worker,
        int units,
        TimeSpan maximumDuration)
    {
        ArgumentNullException.ThrowIfNull(readC);
        ArgumentNullException.ThrowIfNull(onAc);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(worker);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(units, 0);
        ArgumentOutOfRangeException.ThrowIfNotEqual(units % Threads, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maximumDuration, TimeSpan.Zero);
        if (time.TimestampFrequency <= 0)
            throw new ArgumentOutOfRangeException(nameof(time), "QPC frequency must be positive.");
        ProcessorAddress[]? workerProcessors = processors?.ToArray();
        if (workerProcessors is not null)
        {
            if (pin is null || workerProcessors.Length != Threads || workerProcessors.Distinct().Count() != workerProcessors.Length)
                throw new ArgumentException("A complete unique processor mapping is required.", nameof(processors));
        }

        var evidence = new EvidenceBuilder(time.TimestampFrequency);
        long startedQpc = time.GetTimestamp();
        int completed = 0;
        var tasks = new List<Task>(Threads);
        using var workersStop = CancellationTokenSource.CreateLinkedTokenSource(token);

        try
        {
            CheckSafety(starting: true);
            int unitsPerThread = units / Threads;
            for (int threadIndex = 0; threadIndex < Threads; threadIndex++)
            {
                int index = threadIndex;
                tasks.Add(Task.Factory.StartNew(
                    () => RunWorker(index, unitsPerThread, () => Interlocked.Increment(ref completed), workersStop.Token),
                    CancellationToken.None,
                    TaskCreationOptions.LongRunning | TaskCreationOptions.DenyChildAttach,
                    TaskScheduler.Default));
            }

            while (tasks.Any(task => !task.IsCompleted))
            {
                token.ThrowIfCancellationRequested();
                if (tasks.Any(task => task.IsFaulted))
                {
                    workersStop.Cancel();
                    Task.WhenAll(tasks).GetAwaiter().GetResult();
                }

                CheckDeadline(time.GetTimestamp());
                if (wait is null)
                    token.WaitHandle.WaitOne(TimeSpan.FromMilliseconds(PollMilliseconds));
                else
                    wait(TimeSpan.FromMilliseconds(PollMilliseconds), token);
                token.ThrowIfCancellationRequested();
                CheckSafety(starting: false);
            }

            Task.WhenAll(tasks).GetAwaiter().GetResult();
            CheckSafety(starting: false);
            if (Volatile.Read(ref completed) != units)
                throw new InvalidOperationException($"Work completed {completed} of {units} units.");
            return evidence.Snapshot(completed);
        }
        catch (OperationCanceledException error) when (token.IsCancellationRequested)
        {
            Exception? cleanupError = StopWorkers(workersStop, tasks);
            if (cleanupError is not null)
                throw new WorkFailedException("Worker cleanup or affinity restoration failed.",
                    evidence.Snapshot(Volatile.Read(ref completed)), cleanupError);
            var cancelled = new OperationCanceledException(error.Message, error, token);
            cancelled.Data[nameof(WorkResult)] = evidence.Snapshot(Volatile.Read(ref completed));
            throw cancelled;
        }
        catch (Exception error)
        {
            Exception? cleanupError = StopWorkers(workersStop, tasks);
            if (cleanupError is not null)
                error = new AggregateException(error, cleanupError);
            throw new WorkFailedException(error.Message, evidence.Snapshot(Volatile.Read(ref completed)), error);
        }

        void RunWorker(int index, int count, Action complete, CancellationToken workerToken)
        {
            if (workerProcessors is null)
            {
                worker(index, count, complete, workerToken);
                return;
            }

            using IDisposable affinity = pin!(workerProcessors[index]);
            worker(index, count, complete, workerToken);
        }

        void CheckSafety(bool starting)
        {
            token.ThrowIfCancellationRequested();
            bool connected;
            try
            {
                connected = onAc();
            }
            catch (Exception error)
            {
                throw new InvalidOperationException("AC power state could not be read.", error);
            }
            if (!connected)
                throw new InvalidOperationException("AC power was disconnected.");

            long sampleQpc = time.GetTimestamp();
            int temperature;
            try
            {
                temperature = readC();
            }
            catch (Exception error)
            {
                evidence.RecordFailedRead(sampleQpc, time.GetTimestamp(), time);
                throw new InvalidOperationException("CPU temperature could not be read.", error);
            }

            long decisionQpc = time.GetTimestamp();
            evidence.Record(temperature, sampleQpc, decisionQpc, time);
            if (starting && temperature > MaximumStartingCelsius)
                throw new InvalidOperationException($"Starting temperature {temperature} C exceeds {MaximumStartingCelsius} C.");
            if (temperature >= InstantCelsius)
                throw new InvalidOperationException($"Temperature {temperature} C reached the {InstantCelsius} C stop threshold.");
            if (temperature >= SustainedCelsius && evidence.HighTemperatureElapsed(sampleQpc, time) >=
                TimeSpan.FromMilliseconds(SustainedMilliseconds))
                throw new InvalidOperationException(
                    $"Temperature remained at or above {SustainedCelsius} C for {SustainedMilliseconds} ms.");

            CheckDeadline(decisionQpc);
        }

        void CheckDeadline(long nowQpc)
        {
            if (time.GetElapsedTime(startedQpc, nowQpc) > maximumDuration)
                throw new TimeoutException($"Guarded CPU work exceeded {maximumDuration.TotalMilliseconds:F0} ms.");
        }
    }

    private static Exception? StopWorkers(CancellationTokenSource workersStop, IReadOnlyList<Task> tasks)
    {
        workersStop.Cancel();
        try
        {
            Task.WhenAll(tasks).GetAwaiter().GetResult();
            return null;
        }
        catch
        {
            Exception[] errors = tasks.Where(task => task.IsFaulted)
                .SelectMany(task => task.Exception!.Flatten().InnerExceptions)
                .Where(error => error is not OperationCanceledException cancelled ||
                    !workersStop.IsCancellationRequested || cancelled.CancellationToken != workersStop.Token)
                .ToArray();
            return errors.Length switch
            {
                0 => null,
                1 => errors[0],
                _ => new AggregateException(errors)
            };
        }
    }

    private static void RunHashWorker(int threadIndex, int units, Action unitCompleted, CancellationToken token)
    {
        Span<byte> digest = stackalloc byte[SHA256.HashSizeInBytes];
        for (int unit = 0; unit < units; unit++)
        {
            token.ThrowIfCancellationRequested();
            SHA256.HashData(Payload, digest);
            if (!digest.SequenceEqual(ExpectedHash))
                throw new InvalidOperationException("CPU workload hash did not match its expected value.");
            unitCompleted();
        }
    }

    private static byte[] CreatePayload()
    {
        var payload = new byte[PayloadBytes];
        for (int index = 0; index < payload.Length; index++)
            payload[index] = unchecked((byte)index);
        return payload;
    }

    private sealed class EvidenceBuilder(long qpcFrequency)
    {
        private readonly List<TemperatureObservation> observations = [];
        private long? previousReadQpc;
        private long? highTemperatureStartQpc;
        private double? maximumIntervalMs;

        public void Record(int temperature, long sampleQpc, long decisionQpc, TimeProvider time)
        {
            if (decisionQpc < sampleQpc || (previousReadQpc is long previous && sampleQpc < previous))
                throw new InvalidOperationException("Temperature readings moved backwards in QPC time.");

            observations.Add(new(temperature, sampleQpc, decisionQpc));
            if (temperature >= SustainedCelsius)
                highTemperatureStartQpc ??= sampleQpc;
            else
                highTemperatureStartQpc = null;

            RecordInterval(sampleQpc, decisionQpc, time);
        }

        public void RecordFailedRead(long sampleQpc, long decisionQpc, TimeProvider time) =>
            RecordInterval(sampleQpc, decisionQpc, time);

        public TimeSpan HighTemperatureElapsed(long sampleQpc, TimeProvider time) =>
            highTemperatureStartQpc is long start ? time.GetElapsedTime(start, sampleQpc) : TimeSpan.Zero;

        public WorkResult Snapshot(int completed) => new(
            observations.Count == 0 ? null : observations[0].TemperatureC,
            observations.Count == 0 ? null : observations[^1].TemperatureC,
            observations.Count == 0 ? null : observations.Max(item => item.TemperatureC),
            completed,
            observations.ToArray(),
            maximumIntervalMs,
            qpcFrequency);

        private void RecordInterval(long sampleQpc, long decisionQpc, TimeProvider time)
        {
            if (previousReadQpc is long prior)
            {
                double intervalMs = time.GetElapsedTime(prior, decisionQpc).TotalMilliseconds;
                maximumIntervalMs = maximumIntervalMs is double maximum
                    ? Math.Max(maximum, intervalMs)
                    : intervalMs;
                if (intervalMs > MaximumIntervalMilliseconds)
                    throw new TimeoutException(
                        $"Temperature check interval {intervalMs:F3} ms exceeded {MaximumIntervalMilliseconds} ms.");
            }
            previousReadQpc = sampleQpc;
        }
    }
}
