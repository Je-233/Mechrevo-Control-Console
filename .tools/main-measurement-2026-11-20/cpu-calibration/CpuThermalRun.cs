using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal sealed record CpuBatchTiming(long BeforeTimestamp, long AfterTimestamp, int? CompletedHashes);

internal sealed class CpuThermalTrace
{
    public string Status { get; set; } = "capture_incomplete";
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset EndedUtc { get; set; }
    public HostIdentity? Host { get; set; }
    public string WorkloadVersion => CpuHashLoad.Version;
    public int WorkerLanes => CpuHashLoad.WorkerLanes;
    public int HashesPerLane => CpuHashLoad.HashesPerLane;
    public int RequiredTargetCelsius => 100;
    public int MaximumStartingTemperatureC => 80;
    public int StopTemperatureC => 85;
    public int MaximumSampleAgeMs => 100;
    public int MaximumCheckIntervalMs => 100;
    public int MaximumBatchDurationMs => 100;
    public int WarmupMs => 250;
    public int ScoredDurationMs => 1000;
    public int EmiTimingToleranceMs => 5;
    public string TimingNote => "Read-before timestamps use the same TimeProvider as scoring. Cooperative limits do not preempt a native call, a SHA operation or OS scheduling.";
    public bool ProductReady => false;
    public bool Cancelled { get; set; }
    public long TimestampFrequency { get; set; }
    public long? WorkloadStartedTimestamp { get; set; }
    public DtsOpenResult? TemperatureOpen { get; set; }
    public List<DtsReadResult> TemperatureChecks { get; } = [];
    public DtsCloseResult? TemperatureClose { get; set; }
    public ControlStatus? EmiOpenStatus { get; set; }
    public List<CpuBatchTiming> Batches { get; } = [];
    public CpuScoredWindow? MeasurementWindow { get; set; }
    public List<string> Errors { get; } = [];
}

internal static class CpuThermalRun
{
    internal static void Execute(CpuThermalTrace trace, DtsReader temperatureReader, TimeProvider time,
        Func<bool> onAc, Func<HardwareResult<EmiCpuPowerReader>> openPower,
        Func<CancellationToken, int> runBatch, CancellationToken token)
    {
        trace.TimestampFrequency = time.TimestampFrequency;
        EmiCpuPowerReader? power = null;
        CpuScoredWindow? measurement = null;
        try
        {
            token.ThrowIfCancellationRequested();
            if (!onAc()) throw new InvalidOperationException("需要交流供电，未启动 CPU 负载。");
            trace.TemperatureOpen = temperatureReader.Open();
            if (!trace.TemperatureOpen.Ok)
                throw new InvalidOperationException(trace.TemperatureOpen.Error);
            if (trace.TemperatureOpen.TargetCelsius != trace.RequiredTargetCelsius)
                throw new InvalidOperationException("CPU 温度参考与本机已验证的 100°C 不同，需要重新核对限值。");

            token.ThrowIfCancellationRequested();
            var opened = openPower();
            trace.EmiOpenStatus = opened.Status;
            if (opened.Status != ControlStatus.Success || opened.Value is null)
                throw new InvalidOperationException(opened.Reason ?? "CPU 能耗接口未打开。");
            power = opened.Value;
            measurement = CpuCalibrationCapture.CaptureWithPower(time, RunBatch, ReadTemperature,
                new(trace.StopTemperatureC, TimeSpan.FromMilliseconds(trace.MaximumSampleAgeMs),
                    TimeSpan.FromMilliseconds(trace.MaximumCheckIntervalMs)),
                TimeSpan.FromMilliseconds(trace.WarmupMs), TimeSpan.FromMilliseconds(trace.ScoredDurationMs),
                token, power, TimeSpan.FromMilliseconds(trace.EmiTimingToleranceMs));
            token.ThrowIfCancellationRequested();
        }
        catch (Exception error)
        {
            trace.Cancelled = error is OperationCanceledException && token.IsCancellationRequested;
            trace.Errors.Add($"{error.GetType().Name}: {error.Message}");
        }
        finally
        {
            try { power?.Dispose(); }
            finally
            {
                trace.TemperatureClose = temperatureReader.Close();
                if (!trace.TemperatureClose.Ok) trace.Errors.Add("temperature_close_failed");
            }
        }

        if (token.IsCancellationRequested && !trace.Cancelled)
        {
            trace.Cancelled = true;
            trace.Errors.Add("capture_cancelled");
        }
        if (measurement is not null && trace.Errors.Count == 0)
        {
            trace.MeasurementWindow = measurement;
            trace.Status = "capture_completed";
        }

        HardwareResult<CpuTemperatureSample> ReadTemperature()
        {
            if (!onAc()) return new(ControlStatus.Failed, Reason: "交流供电不可用，停止 CPU 采集。");
            var reading = temperatureReader.Read();
            trace.TemperatureChecks.Add(reading);
            if (!reading.Ok)
                return new(ControlStatus.Failed, Reason: reading.Error ?? "CPU 温度读取失败。");
            if (trace.WorkloadStartedTimestamp is null && reading.TemperatureCelsius > trace.MaximumStartingTemperatureC)
                return new(ControlStatus.Failed, Reason: "CPU 启动前温度高于 80°C，未启动负载。");
            return new(ControlStatus.Success, new(reading.TemperatureCelsius!.Value, reading.Call!.BeforeTimestamp));
        }

        int RunBatch(CancellationToken cancellation)
        {
            long before = time.GetTimestamp();
            trace.WorkloadStartedTimestamp ??= before;
            int? completed = null;
            try
            {
                completed = runBatch(cancellation);
                return completed.Value;
            }
            finally
            {
                trace.Batches.Add(new(before, time.GetTimestamp(), completed));
            }
        }
    }
}
