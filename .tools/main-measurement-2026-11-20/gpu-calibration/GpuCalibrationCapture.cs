using System.Text.Json.Serialization;
using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.GpuCalibration;

internal sealed record CalibrationFrame(string Phase, int CompletedBatches, NvmlGpuSample Sensor);
internal sealed record GpuScoredWindow(EmiCpuPowerWindow Cpu, NvmlGpuSample Gpu, int CompletedBatches,
    double ScoredSeconds, double BatchesPerSecond)
{
    internal const string CurrentScoreVersion = "gpu-completed-batches-per-second-v1";
    [JsonRequired]
    public string ScoreVersion { get; init; } = CurrentScoreVersion;
}

internal sealed class CalibrationTrace
{
    internal const string Completed = "capture_completed";
    internal const string Incomplete = "capture_incomplete";

    [JsonRequired]
    public string Status { get; set; } = Incomplete;
    public string? WorkloadVersion { get; set; }
    public string? AdapterLuid { get; set; }
    [JsonRequired]
    public long TimestampFrequency { get; set; }
    public uint? DriverSlowdownTemperatureC { get; set; }
    public uint? StopTemperatureC { get; set; }
    public long? FirstBatchCallStarted { get; set; }
    public long? LastBatchCompletionObserved { get; set; }
    [JsonRequired]
    public int CompletedBatches { get; set; }
    [JsonRequired]
    public bool LastBatchVerified { get; set; }
    [JsonRequired]
    public bool? NvmlShutdownSucceeded { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GpuScoredWindow? MeasurementWindow { get; set; }
    [JsonRequired]
    public List<CalibrationFrame> Samples { get; init; } = [];
    [JsonRequired]
    public List<string> Errors { get; init; } = [];
}

internal static class GpuCalibrationCapture
{
    private static readonly TimeSpan QuietPhase = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan LoadPhase = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan SamplePeriod = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan MeasurementWarmup = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MeasurementCpuTimingTolerance = TimeSpan.FromMilliseconds(5);

    internal static GpuScoredWindow? Capture(CalibrationTrace trace, TimeProvider time, Action<TimeSpan> wait,
        Func<NvmlGpuSample> read, Func<bool> onAc, uint stopTemperature, Action<CancellationToken> executeBatch,
        CancellationToken token, EmiCpuPowerReader? cpuPower = null)
    {
        trace.TimestampFrequency = time.TimestampFrequency;
        ObserveQuiet("baseline");
        Sample("baseline");

        var loadStart = time.GetTimestamp();
        var lastSample = loadStart;
        long? scoreStarted = null;
        long lastScoredCompletion = 0;
        var batchesBeforeScore = 0;
        GpuScoredWindow? measurement = null;
        while (time.GetElapsedTime(loadStart) < LoadPhase)
        {
            token.ThrowIfCancellationRequested();
            if (cpuPower is not null && scoreStarted is null && time.GetElapsedTime(loadStart) >= MeasurementWarmup)
            {
                var begin = cpuPower.BeginWindow();
                if (begin.Status != ControlStatus.Success) throw new InvalidOperationException(begin.Reason);
                scoreStarted = time.GetTimestamp();
                lastScoredCompletion = trace.LastBatchCompletionObserved!.Value;
                batchesBeforeScore = trace.CompletedBatches;
                token.ThrowIfCancellationRequested();
                if (time.GetElapsedTime(loadStart) >= LoadPhase) break;
            }

            CheckAc();
            trace.FirstBatchCallStarted ??= time.GetTimestamp();
            executeBatch(token);
            var completion = time.GetTimestamp();
            trace.LastBatchCompletionObserved = completion;
            trace.CompletedBatches++;
            if (scoreStarted is long start)
            {
                if (time.GetElapsedTime(lastScoredCompletion, completion) > SamplePeriod)
                    throw new InvalidOperationException("GPU 计分期间的批次完成间隔超过 250 ms。");
                lastScoredCompletion = completion;

                if (time.GetElapsedTime(start, completion) >= NvmlGpuTelemetryReader.PowerAveragingPeriod
                    && time.GetElapsedTime(loadStart, completion) <= LoadPhase)
                {
                    var gpu = Sample("load");
                    token.ThrowIfCancellationRequested();
                    var end = cpuPower!.EndWindow();
                    if (end.Status != ControlStatus.Success) throw new InvalidOperationException(end.Reason);
                    var cpu = end.Value!;
                    var timingProblem = BenchmarkTelemetrySampler.TimingProblem(time, cpu, gpu, MeasurementCpuTimingTolerance);
                    if (timingProblem is not null) throw new InvalidOperationException(timingProblem);
                    if (time.GetElapsedTime(completion, cpu.End.ReadStartedTimestamp) > SamplePeriod)
                        throw new InvalidOperationException("GPU 最后一批完成到 CPU 尾帧之间的间隔超过 250 ms。");

                    var seconds = time.GetElapsedTime(cpu.Start.ReadCompletedTimestamp, cpu.End.ReadStartedTimestamp).TotalSeconds;
                    var scoredBatches = trace.CompletedBatches - batchesBeforeScore;
                    measurement = new(cpu, gpu, scoredBatches, seconds, scoredBatches / seconds);
                    trace.MeasurementWindow = measurement;
                    break;
                }
            }

            if (time.GetElapsedTime(lastSample) >= SamplePeriod)
            {
                Sample("load");
                lastSample = time.GetTimestamp();
            }
        }

        if (cpuPower is not null && measurement is null)
            throw new TimeoutException("GPU 负载的 4 秒预算内未采齐联合测量窗口。");
        ObserveQuiet("cooldown");
        return measurement;

        void ObserveQuiet(string phase)
        {
            var start = time.GetTimestamp();
            var nextSample = TimeSpan.Zero;
            while (true)
            {
                token.ThrowIfCancellationRequested();
                var elapsed = time.GetElapsedTime(start);
                if (elapsed >= QuietPhase) return;
                if (elapsed >= nextSample)
                {
                    Sample(phase);
                    nextSample = time.GetElapsedTime(start) + SamplePeriod;
                    continue;
                }

                var wakeAt = nextSample < QuietPhase ? nextSample : QuietPhase;
                // Round up so Thread.Sleep cannot truncate a positive wait to zero.
                wait(TimeSpan.FromMilliseconds(Math.Ceiling((wakeAt - elapsed).TotalMilliseconds)));
            }
        }

        NvmlGpuSample Sample(string phase)
        {
            token.ThrowIfCancellationRequested();
            CheckAc();
            var sensor = read();
            trace.Samples.Add(new(phase, trace.CompletedBatches, sensor));
            if (sensor.TemperatureC == 0 || sensor.TemperatureC >= stopTemperature)
                throw new InvalidOperationException($"GPU 温度 {sensor.TemperatureC} °C 超出本次诊断条件，停止采集。");
            return sensor;
        }

        void CheckAc()
        {
            if (!onAc()) throw new InvalidOperationException("未确认接通交流电源，停止采集。");
        }
    }
}
