using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreStages;

internal static class GuardedWorkTests
{
    public static void Run()
    {
        CompletesFixedUnitsOnAllThreads();
        PinsEveryWorkerAndRestoresItsBinding();
        ReportsWorkerAffinityRestoreFailure();
        RejectsHighStartingTemperature();
        StopsAtInstantTemperature();
        StopsAfterSustainedTemperature();
        StopsWhenCheckIntervalExceedsLimit();
        StopsWhenAcIsDisconnected();
        StopsWhenAcReadFails();
        StopsWhenTemperatureReadFails();
        StopsAtHardDeadline();
        PreservesEvidenceOnCancellation();
        PreservesUnrelatedWorkerCancellation();
    }

    private static void PinsEveryWorkerAndRestoresItsBinding()
    {
        var processors = new ProcessorAddress[GuardedWork.Threads];
        for (int index = 0; index < processors.Length; index++)
            processors[index] = new((ushort)(index / 6), (byte)(index % 6));
        var bound = new ConcurrentDictionary<int, ProcessorAddress>();
        var calls = new ConcurrentBag<(ProcessorAddress Processor, int Thread, bool Restored)>();
        var clock = new FakeTimeProvider();

        WorkResult result = GuardedWork.RunForTest(
            () => 40,
            () => true,
            CancellationToken.None,
            clock,
            (_, _) => { },
            (thread, count, complete, token) =>
            {
                token.ThrowIfCancellationRequested();
                if (!bound.TryGetValue(Environment.CurrentManagedThreadId, out ProcessorAddress actual) || actual != processors[thread])
                    throw new InvalidOperationException("Worker was not pinned to its mapped processor.");
                for (int unit = 0; unit < count; unit++) complete();
            },
            GuardedWork.Threads,
            TimeSpan.FromSeconds(1),
            processors,
            processor =>
            {
                int thread = Environment.CurrentManagedThreadId;
                if (!bound.TryAdd(thread, processor))
                    throw new InvalidOperationException("Two work scopes used one worker thread.");
                return new TestAffinityScope(() =>
                {
                    bool removed = bound.TryRemove(thread, out ProcessorAddress restored);
                    calls.Add((processor, thread, removed && restored == processor &&
                        Environment.CurrentManagedThreadId == thread));
                });
            });

        Equal(GuardedWork.Threads, result.UnitsCompleted, "pinned worker completion");
        Equal(GuardedWork.Threads, calls.Count, "affinity scope restore count");
        True(bound.IsEmpty, "all worker affinities restored");
        True(calls.Select(call => call.Processor).OrderBy(cpu => cpu.Group).ThenBy(cpu => cpu.Number)
            .SequenceEqual(processors.OrderBy(cpu => cpu.Group).ThenBy(cpu => cpu.Number)), "one binding per mapped logical processor");
        True(calls.All(call => call.Restored), "affinity disposed on its worker thread");
    }

    private static void ReportsWorkerAffinityRestoreFailure()
    {
        var processors = Enumerable.Range(0, GuardedWork.Threads)
            .Select(index => new ProcessorAddress(0, (byte)index)).ToArray();
        WorkFailedException failure = Failure(() => GuardedWork.RunForTest(
            () => 40,
            () => true,
            CancellationToken.None,
            new FakeTimeProvider(),
            (_, _) => { },
            (_, count, complete, token) =>
            {
                token.ThrowIfCancellationRequested();
                for (int unit = 0; unit < count; unit++) complete();
            },
            GuardedWork.Threads,
            TimeSpan.FromSeconds(1),
            processors,
            processor => new TestAffinityScope(() =>
            {
                if (processor.Number == 3) throw new InvalidOperationException("simulated_affinity_restore_failed");
            })));

        True(failure.ToString().Contains("simulated_affinity_restore_failed", StringComparison.Ordinal),
            "affinity restore error retained");
    }

    private static void CompletesFixedUnitsOnAllThreads()
    {
        var clock = new FakeTimeProvider();
        using var gate = new ManualResetEventSlim(false);
        using var workersStarted = new CountdownEvent(GuardedWork.Threads);
        using var workersFinished = new CountdownEvent(GuardedWork.Threads);
        int[] completedByThread = new int[GuardedWork.Threads];
        int reads = 0;
        const int units = GuardedWork.Threads * 2;

        WorkResult result = GuardedWork.RunForTest(
            () => Interlocked.Increment(ref reads) == 1 ? 40 : 41,
            () => true,
            CancellationToken.None,
            clock,
            (_, token) =>
            {
                if (!workersStarted.Wait(TimeSpan.FromSeconds(5), token))
                    throw new TimeoutException("Work threads did not reach the test gate.");
                gate.Set();
                if (!workersFinished.Wait(TimeSpan.FromSeconds(5), token))
                    throw new TimeoutException("Work threads did not finish the test units.");
            },
            (thread, count, complete, token) =>
            {
                workersStarted.Signal();
                try
                {
                    gate.Wait(token);
                    for (int unit = 0; unit < count; unit++)
                    {
                        token.ThrowIfCancellationRequested();
                        complete();
                        Interlocked.Increment(ref completedByThread[thread]);
                    }
                }
                finally { workersFinished.Signal(); }
            },
            units,
            TimeSpan.FromSeconds(2));

        Equal(units, result.UnitsCompleted, "completed unit count");
        Equal(40, result.FirstC, "first temperature");
        Equal(41, result.LastC, "last temperature");
        Equal(41, result.PeakC, "peak temperature");
        Equal(GuardedWork.Threads, completedByThread.Length, "thread count");
        for (int thread = 0; thread < completedByThread.Length; thread++)
            Equal(2, completedByThread[thread], $"thread {thread} unit count");
        True(result.Observations.Count >= 2, "temperature observations");
        True(result.MaxCheckIntervalMs is >= 0 and <= 100, "maximum check interval");
        Equal(1_000, result.QpcFrequency, "QPC frequency");
    }

    private static void RejectsHighStartingTemperature()
    {
        WorkFailedException failure = Failure(
            () => GuardedWork.RunForTest(
                () => 81,
                () => true,
                CancellationToken.None,
                new FakeTimeProvider(),
                (_, _) => { },
                NoWork,
                GuardedWork.Threads,
                TimeSpan.FromSeconds(1)));

        Equal(81, failure.Evidence.FirstC, "starting temperature evidence");
        Equal(0, failure.Evidence.UnitsCompleted, "starting rejection unit count");
    }

    private static void StopsAtInstantTemperature()
    {
        var clock = new FakeTimeProvider();
        using var gate = new ManualResetEventSlim(false);
        int reads = 0;
        WorkFailedException failure = Failure(
            () => Interlocked.Increment(ref reads) == 1 ? 40 : 95,
            () => true,
            CancellationToken.None,
            clock,
            (delay, _) =>
            {
                clock.AdvanceMilliseconds((long)delay.TotalMilliseconds);
                gate.Set();
            },
            BlockingWork(gate),
            GuardedWork.Threads,
            TimeSpan.FromSeconds(2));

        Equal(95, failure.Evidence.PeakC, "instant stop peak");
        Equal(2, failure.Evidence.Observations.Count, "instant stop observations");
    }

    private static void StopsAfterSustainedTemperature()
    {
        var clock = new FakeTimeProvider();
        using var gate = new ManualResetEventSlim(false);
        int reads = 0;
        WorkFailedException failure = Failure(
            () => Interlocked.Increment(ref reads) == 1 ? 40 : 90,
            () => true,
            CancellationToken.None,
            clock,
            (delay, _) => clock.AdvanceMilliseconds((long)delay.TotalMilliseconds),
            BlockingWork(gate),
            GuardedWork.Threads,
            TimeSpan.FromSeconds(20));

        Equal(90, failure.Evidence.PeakC, "sustained stop peak");
        True(failure.Evidence.Observations.Count >= 200, "sustained temperature observations");
        True(failure.Evidence.MaxCheckIntervalMs is <= 100, "sustained interval limit");
    }

    private static void StopsWhenCheckIntervalExceedsLimit()
    {
        var clock = new FakeTimeProvider();
        using var gate = new ManualResetEventSlim(false);
        WorkFailedException failure = Failure(
            () => 40,
            () => true,
            CancellationToken.None,
            clock,
            (delay, _) =>
            {
                clock.AdvanceMilliseconds((long)delay.TotalMilliseconds + 51);
                gate.Set();
            },
            BlockingWork(gate),
            GuardedWork.Threads,
            TimeSpan.FromSeconds(2));

        True(failure.Evidence.MaxCheckIntervalMs > 100, "interval failure evidence");
        Equal(2, failure.Evidence.Observations.Count, "interval failure observations");
    }

    private static void StopsWhenAcIsDisconnected()
    {
        var clock = new FakeTimeProvider();
        using var gate = new ManualResetEventSlim(false);
        int checks = 0;
        WorkFailedException failure = Failure(
            () => 40,
            () => Interlocked.Increment(ref checks) == 1,
            CancellationToken.None,
            clock,
            (delay, _) =>
            {
                clock.AdvanceMilliseconds((long)delay.TotalMilliseconds);
                gate.Set();
            },
            BlockingWork(gate),
            GuardedWork.Threads,
            TimeSpan.FromSeconds(2));

        Equal(1, failure.Evidence.Observations.Count, "AC failure observations");
    }

    private static void StopsWhenAcReadFails()
    {
        WorkFailedException failure = Failure(
            () => 40,
            () => throw new InvalidOperationException("simulated AC state read failure"),
            CancellationToken.None,
            new FakeTimeProvider(),
            (_, _) => { },
            NoWork,
            GuardedWork.Threads,
            TimeSpan.FromSeconds(1));

        Equal(0, failure.Evidence.Observations.Count, "AC read failure observations");
    }

    private static void StopsWhenTemperatureReadFails()
    {
        var clock = new FakeTimeProvider();
        WorkFailedException failure = Failure(
            () => throw new InvalidOperationException("simulated temperature read failure"),
            () => true,
            CancellationToken.None,
            clock,
            (_, _) => { },
            NoWork,
            GuardedWork.Threads,
            TimeSpan.FromSeconds(1));

        Equal(0, failure.Evidence.Observations.Count, "temperature read failure observations");
        Equal(0, failure.Evidence.UnitsCompleted, "temperature read failure units");
    }

    private static void StopsAtHardDeadline()
    {
        var clock = new FakeTimeProvider();
        using var gate = new ManualResetEventSlim(false);
        WorkFailedException failure = Failure(
            () => 40,
            () => true,
            CancellationToken.None,
            clock,
            (delay, _) =>
            {
                clock.AdvanceMilliseconds((long)delay.TotalMilliseconds);
                gate.Set();
            },
            BlockingWork(gate),
            GuardedWork.Threads,
            TimeSpan.FromMilliseconds(25));

        True(failure.Evidence.Observations.Count >= 2, "deadline observations");
        True(failure.Evidence.UnitsCompleted < GuardedWork.Threads, "deadline partial work");
    }

    private static void PreservesEvidenceOnCancellation()
    {
        var clock = new FakeTimeProvider();
        using var gate = new ManualResetEventSlim(false);
        using var cancellation = new CancellationTokenSource();
        bool preserved = false;

        try
        {
            GuardedWork.RunForTest(
                () => 40,
                () => true,
                cancellation.Token,
                clock,
                (delay, _) =>
                {
                    clock.AdvanceMilliseconds((long)delay.TotalMilliseconds);
                    cancellation.Cancel();
                },
                BlockingWork(gate),
                GuardedWork.Threads,
                TimeSpan.FromSeconds(2));
        }
        catch (OperationCanceledException error)
        {
            preserved = error.Data[nameof(WorkResult)] is WorkResult evidence
                && evidence.FirstC == 40
                && evidence.Observations.Count == 1;
        }

        True(preserved, "cancellation evidence");
    }

    private static void PreservesUnrelatedWorkerCancellation()
    {
        WorkFailedException failure = Failure(
            () => 40,
            () => true,
            CancellationToken.None,
            new FakeTimeProvider(),
            (_, _) => { },
            (_, _, _, _) => throw new OperationCanceledException("worker stopped outside the shared token", CancellationToken.None),
            GuardedWork.Threads,
            TimeSpan.FromSeconds(2));
        True(failure.InnerException?.ToString().Contains("worker stopped outside the shared token", StringComparison.Ordinal) == true,
            "an unrelated worker cancellation must remain a failure");
    }

    private static WorkUnitWorker BlockingWork(ManualResetEventSlim gate) =>
        (_, _, _, token) => gate.Wait(token);

    private static void NoWork(int _, int __, Action ___, CancellationToken ____) { }

    private static WorkFailedException Failure(Action action)
    {
        try
        {
            action();
        }
        catch (WorkFailedException error)
        {
            return error;
        }
        throw new InvalidOperationException("Expected guarded work to fail.");
    }

    private static WorkFailedException Failure(
        Func<int> readC,
        Func<bool> onAc,
        CancellationToken token,
        TimeProvider time,
        Action<TimeSpan, CancellationToken> wait,
        WorkUnitWorker worker,
        int units,
        TimeSpan maximumDuration) =>
        Failure(() => GuardedWork.RunForTest(
            readC, onAc, token, time, wait, worker, units, maximumDuration));

    private static void Equal<T>(T expected, T actual, string name)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{name}: expected {expected}, actual {actual}.");
    }

    private static void True(bool condition, string name)
    {
        if (!condition)
            throw new InvalidOperationException($"{name}: condition was false.");
    }

    private sealed class TestAffinityScope(Action dispose) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            dispose();
        }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private long timestamp;

        public override long TimestampFrequency => 1_000;

        public override long GetTimestamp() => Interlocked.Read(ref timestamp);

        public void AdvanceMilliseconds(long milliseconds) =>
            Interlocked.Add(ref timestamp, milliseconds);
    }
}
