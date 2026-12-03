using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal sealed class CpuSustainedCaptureTrace
{
    public string Status { get; set; } = "capture_incomplete";
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset EndedUtc { get; set; }
    public HostIdentity? Host { get; set; }
    public string WorkloadVersion => CpuHashLoad.Version;
    public int WorkerLanes => CpuHashLoad.WorkerLanes;
    public int HashesPerLane => CpuHashLoad.HashesPerLane;
    public int RequiredTargetCelsius => 100;
    public int MaximumStartingTemperatureCelsius => 80;
    public int StopTemperatureCelsius => 85;
    public int MaximumSampleAgeMilliseconds => 100;
    public int MaximumTemperatureCheckIntervalMilliseconds => 100;
    public int MaximumBatchDurationMilliseconds => 100;
    public int TargetWindowDurationSeconds => 30;
    public int TargetWarmupWindowCount => 10;
    public int TargetScoringWindowCount => 3;
    public string StabilityAssessment => "not_assessed";
    public bool ProductReady => false;
    public bool Cancelled { get; set; }
    public long TimestampFrequency { get; set; }
    public long? WorkloadStartedTimestamp { get; set; }
    public DtsOpenResult? TemperatureOpen { get; set; }
    public DtsReadResult? InitialTemperatureCheck { get; set; }
    public DtsCloseResult? TemperatureClose { get; set; }
    public ControlStatus? EmiOpenStatus { get; set; }
    public List<CpuSustainedCaptureWindowTrace> WarmupWindows { get; } = [];
    public List<CpuSustainedCaptureWindowTrace> ScoringWindows { get; } = [];
    public List<string> Errors { get; } = [];
}

internal sealed class CpuSustainedCaptureWindowTrace(string phase, int index)
{
    public string Phase { get; } = phase;
    public int Index { get; } = index;
    public int TargetDurationSeconds => 30;
    public string Status { get; set; } = "incomplete";
    public long? StartTimestamp { get; set; }
    public long? EndTimestamp { get; set; }
    public double? ActualSeconds { get; set; }
    public long CompletedHashes { get; set; }
    public int CompletedBatchCount { get; set; }
    public EmiCpuEnergyReading? EmiStart { get; set; }
    public EmiCpuEnergyReading? EmiEnd { get; set; }
    public double? AveragePackagePowerW { get; set; }
    public List<CpuBatchTiming> Batches { get; } = [];
    public List<DtsReadResult> TemperatureChecks { get; } = [];
    public int TemperatureReadCount => TemperatureChecks.Count;
    public int TemperatureSampleCount => TemperatureChecks.Count(reading => reading.Ok && reading.TemperatureCelsius.HasValue);
    public double? MeanTemperatureCelsius
    {
        get
        {
            var samples = TemperatureChecks.Where(reading => reading.Ok && reading.TemperatureCelsius.HasValue)
                .Select(reading => (double)reading.TemperatureCelsius!.Value).ToArray();
            return samples.Length == 0 ? null : samples.Average();
        }
    }
    public int? MaximumTemperatureCelsius
    {
        get
        {
            var samples = TemperatureChecks.Where(reading => reading.Ok && reading.TemperatureCelsius.HasValue)
                .Select(reading => reading.TemperatureCelsius!.Value).ToArray();
            return samples.Length == 0 ? null : samples.Max();
        }
    }
}

internal static class CpuSustainedCapture
{
    private const int WarmupWindowCount = 10;
    private const int ScoringWindowCount = 3;
    private static readonly TimeSpan TargetWindow = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan MaximumSampleAge = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan MaximumCheckInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan MaximumBatchDuration = TimeSpan.FromMilliseconds(100);

    internal static void Execute(CpuSustainedCaptureTrace trace, DtsReader temperatureReader, TimeProvider time,
        Func<bool> onAc, Func<HardwareResult<EmiCpuPowerReader>> openPower,
        Func<CancellationToken, int> runBatch, CancellationToken token)
    {
        trace.TimestampFrequency = time.TimestampFrequency;
        EmiCpuPowerReader? power = null;
        long? previousTemperatureReadStarted = null;

        try
        {
            token.ThrowIfCancellationRequested();
            if (time.TimestampFrequency <= 0)
                throw new InvalidOperationException("CPU 计时器频率无效，停止采集。");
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
            CheckTemperature(null, starting: true);

            for (var index = 1; index <= WarmupWindowCount; index++)
                CaptureWindow(trace.WarmupWindows, "warmup", index);
            for (var index = 1; index <= ScoringWindowCount; index++)
                CaptureWindow(trace.ScoringWindows, "scoring", index);
        }
        catch (Exception error)
        {
            trace.Cancelled = error is OperationCanceledException && token.IsCancellationRequested;
            trace.Errors.Add($"{error.GetType().Name}: {error.Message}");
        }
        finally
        {
            try
            {
                power?.Dispose();
            }
            catch (Exception error)
            {
                trace.Errors.Add($"emi_close_failed: {error.GetType().Name}: {error.Message}");
            }
            finally
            {
                try
                {
                    trace.TemperatureClose = temperatureReader.Close();
                    if (!trace.TemperatureClose.Ok) trace.Errors.Add("temperature_close_failed");
                }
                catch (Exception error)
                {
                    trace.Errors.Add($"temperature_close_failed: {error.GetType().Name}: {error.Message}");
                }
            }
        }

        if (token.IsCancellationRequested && !trace.Cancelled)
        {
            trace.Cancelled = true;
            trace.Errors.Add("capture_cancelled");
        }

        bool allWindowsComplete = trace.WarmupWindows.Count == WarmupWindowCount
            && trace.ScoringWindows.Count == ScoringWindowCount
            && trace.WarmupWindows.Concat(trace.ScoringWindows).All(window => window.Status == "complete");
        trace.Status = allWindowsComplete && trace.Errors.Count == 0 && !trace.Cancelled
            ? "capture_completed" : "capture_incomplete";

        void CaptureWindow(List<CpuSustainedCaptureWindowTrace> windows, string phase, int index)
        {
            var window = new CpuSustainedCaptureWindowTrace(phase, index);
            windows.Add(window);
            try
            {
                token.ThrowIfCancellationRequested();
                var begin = power!.BeginWindow(out var startReading);
                if (begin.Status != ControlStatus.Success)
                    throw new InvalidOperationException(begin.Reason ?? "CPU 能耗窗口无法开始。");
                window.EmiStart = startReading;
                window.StartTimestamp = time.GetTimestamp();

                while (time.GetElapsedTime(window.StartTimestamp.Value) < TargetWindow)
                {
                    CheckTemperature(window, starting: false);
                    long batchStarted = time.GetTimestamp();
                    int? completedHashes = null;
                    long? batchEnded = null;
                    try
                    {
                        trace.WorkloadStartedTimestamp ??= batchStarted;
                        completedHashes = runBatch(token);
                        batchEnded = time.GetTimestamp();
                        if (completedHashes <= 0)
                            throw new InvalidOperationException("CPU 批次缺少已校验的计算结果。");

                        window.CompletedHashes = checked(window.CompletedHashes + completedHashes.Value);
                        window.CompletedBatchCount++;
                        if (time.GetElapsedTime(batchStarted, batchEnded.Value) > MaximumBatchDuration)
                            throw new TimeoutException("CPU 单批计算超过 100ms 时间上限，停止采集。");
                    }
                    finally
                    {
                        window.Batches.Add(new(batchStarted, batchEnded ?? time.GetTimestamp(), completedHashes));
                    }

                    CheckTemperature(window, starting: false);
                }

                window.EndTimestamp = time.GetTimestamp();
                window.ActualSeconds = time.GetElapsedTime(window.StartTimestamp.Value, window.EndTimestamp.Value).TotalSeconds;
                var end = power.EndWindow(out var endReading);
                window.EmiEnd = endReading;
                if (end.Status != ControlStatus.Success || end.Value is null)
                    throw new InvalidOperationException(end.Reason ?? "CPU 能耗窗口无法结束。");
                window.AveragePackagePowerW = end.Value.AveragePowerW;
                if (!double.IsFinite(window.AveragePackagePowerW.Value) || window.AveragePackagePowerW <= 0)
                    throw new InvalidOperationException("CPU 封装平均功耗读数无效。");
                window.Status = "complete";
            }
            finally
            {
                if (window.StartTimestamp is long start)
                {
                    window.EndTimestamp ??= time.GetTimestamp();
                    if (window.EndTimestamp is long finish)
                    window.ActualSeconds ??= time.GetElapsedTime(start, finish).TotalSeconds;
                }
            }
        }

        void CheckTemperature(CpuSustainedCaptureWindowTrace? window, bool starting)
        {
            token.ThrowIfCancellationRequested();
            if (!onAc()) throw new InvalidOperationException("交流供电不可用，停止 CPU 采集。");
            var reading = temperatureReader.Read();
            if (window is null) trace.InitialTemperatureCheck = reading;
            else window.TemperatureChecks.Add(reading);
            if (!reading.Ok)
                throw new InvalidOperationException(reading.Error ?? "CPU 温度读取失败，停止采集。");

            long sampledAt = reading.Call!.BeforeTimestamp;
            long now = time.GetTimestamp();
            if (sampledAt > now)
                throw new InvalidOperationException("CPU 温度采样时间无效，停止采集。");
            if (time.GetElapsedTime(sampledAt, now) > MaximumSampleAge)
                throw new InvalidOperationException("CPU 温度样本已过期，停止采集。");
            if (previousTemperatureReadStarted is long previous
                && time.GetElapsedTime(previous, now) > MaximumCheckInterval)
                throw new InvalidOperationException("CPU 温控检查间隔超限，停止采集。");
            if (starting && reading.TemperatureCelsius > trace.MaximumStartingTemperatureCelsius)
                throw new InvalidOperationException("CPU 启动前温度高于 80°C，未启动负载。");
            if (reading.TemperatureCelsius >= trace.StopTemperatureCelsius)
                throw new InvalidOperationException($"CPU 温度 {reading.TemperatureCelsius} °C 已达到停测线，停止采集。");
            previousTemperatureReadStarted = sampledAt;
        }
    }
}
