using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

// Use the software read-start timestamp in the capture clock's timebase; cached readings keep that original timestamp.
internal sealed record CpuTemperatureSample(double Celsius, long? SampleTimestamp);
internal sealed record CpuThermalLimits(double StopTemperatureC, TimeSpan MaximumSampleAge, TimeSpan MaximumCheckInterval);

internal sealed record CpuScoredWindow(long CompletedHashes, double ScoredSeconds, double HashesPerSecond,
    long TimestampFrequency, long ScoreStartTimestamp, long ScoreEndTimestamp, EmiCpuPowerWindow? CpuPower)
{
    public string WorkloadVersion => CpuHashLoad.Version;
    public string ScoreVersion => "cpu-verified-hashes-per-second-v1";
}

internal static class CpuCalibrationCapture
{
    internal static CpuScoredWindow Capture(TimeProvider time, Func<CancellationToken, int> runBatch,
        Action checkSafe, TimeSpan warmup, TimeSpan scoredDuration, CancellationToken token) =>
        Capture(time, runBatch, checkSafe, warmup, scoredDuration, token, null, default);

    internal static CpuScoredWindow CaptureWithPower(TimeProvider time, Func<CancellationToken, int> runBatch,
        Func<HardwareResult<CpuTemperatureSample>> readTemperature, CpuThermalLimits thermalLimits,
        TimeSpan warmup, TimeSpan scoredDuration, CancellationToken token,
        EmiCpuPowerReader dedicatedPowerReader, TimeSpan cpuTimingTolerance)
    {
        using var cpuPower = dedicatedPowerReader;
        ArgumentOutOfRangeException.ThrowIfLessThan(cpuTimingTolerance, TimeSpan.Zero);
        if (!double.IsFinite(thermalLimits.StopTemperatureC) || thermalLimits.StopTemperatureC <= 0)
            throw new ArgumentOutOfRangeException(nameof(thermalLimits), "CPU 停测温度必须为有限正值。");
        if (thermalLimits.MaximumSampleAge <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(thermalLimits), "CPU 温度样本的有效期必须为正值。");
        if (thermalLimits.MaximumCheckInterval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(thermalLimits), "CPU 温控检查的最大间隔必须为正值。");

        long? previousReadStarted = null;
        return Capture(time, runBatch, CheckTemperature, warmup, scoredDuration, token, cpuPower, cpuTimingTolerance);

        void CheckTemperature()
        {
            var result = readTemperature();
            if (result.Status != ControlStatus.Success || result.Value is not { } sample)
                throw new InvalidOperationException(result.Reason ?? "CPU 温度读取失败，停止采集。");
            if (!double.IsFinite(sample.Celsius) || sample.Celsius <= 0)
                throw new InvalidOperationException("CPU 温度读数无效，停止采集。");
            if (sample.SampleTimestamp is not long sampledAt)
                throw new InvalidOperationException("CPU 温度缺少可信采样时间，停止采集。");

            var now = time.GetTimestamp();
            if (sampledAt > now)
                throw new InvalidOperationException("CPU 温度采样时间无效，停止采集。");
            if (time.GetElapsedTime(sampledAt, now) > thermalLimits.MaximumSampleAge)
                throw new InvalidOperationException("CPU 温度样本已过期，停止采集。");
            // Include this read's duration so a fresh timestamp cannot hide the gap since the previous successful check.
            if (previousReadStarted is long previous && time.GetElapsedTime(previous, now) > thermalLimits.MaximumCheckInterval)
                throw new InvalidOperationException("CPU 温控检查间隔超限，停止采集。");
            if (sample.Celsius >= thermalLimits.StopTemperatureC)
                throw new InvalidOperationException($"CPU 温度 {sample.Celsius} °C 已达到停测线，停止采集。");
            previousReadStarted = sampledAt;
        }
    }

    private static CpuScoredWindow Capture(TimeProvider time, Func<CancellationToken, int> runBatch,
        Action checkSafe, TimeSpan warmup, TimeSpan scoredDuration, CancellationToken token,
        EmiCpuPowerReader? cpuPower, TimeSpan cpuTimingTolerance)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(warmup, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(scoredDuration, TimeSpan.Zero);
        token.ThrowIfCancellationRequested();

        var warmupStart = time.GetTimestamp();
        while (time.GetElapsedTime(warmupStart) < warmup)
            RunCheckedBatch();

        if (cpuPower is not null)
        {
            CheckSafety();
            var begin = cpuPower.BeginWindow();
            if (begin.Status != ControlStatus.Success) throw new InvalidOperationException(begin.Reason);
        }

        var scoreStart = time.GetTimestamp();
        long completed = 0;
        long scoreEnd;
        TimeSpan elapsed;
        do
        {
            completed = checked(completed + RunCheckedBatch());
            scoreEnd = time.GetTimestamp();
            elapsed = time.GetElapsedTime(scoreStart, scoreEnd);
        } while (elapsed < scoredDuration);

        EmiCpuPowerWindow? powerWindow = null;
        if (cpuPower is not null)
        {
            token.ThrowIfCancellationRequested();
            var end = cpuPower.EndWindow();
            if (end.Status != ControlStatus.Success) throw new InvalidOperationException(end.Reason);
            powerWindow = end.Value!;
            if (powerWindow.TimestampFrequency != time.TimestampFrequency
                || powerWindow.Start.ReadCompletedTimestamp > scoreStart
                || powerWindow.End.ReadStartedTimestamp < scoreEnd
                || !powerWindow.MatchesLocalDuration(time, cpuTimingTolerance))
                throw new InvalidOperationException("CPU 能耗窗口与计分时间不一致。");

            scoreStart = powerWindow.Start.ReadCompletedTimestamp;
            scoreEnd = powerWindow.End.ReadStartedTimestamp;
            elapsed = time.GetElapsedTime(scoreStart, scoreEnd);
        }

        CheckSafety();
        return new(completed, elapsed.TotalSeconds, completed / elapsed.TotalSeconds,
            time.TimestampFrequency, scoreStart, scoreEnd, powerWindow);

        int RunCheckedBatch()
        {
            CheckSafety();
            var batchCount = runBatch(token);
            CheckSafety();
            if (batchCount <= 0)
                throw new InvalidOperationException("CPU 批次缺少已校验的计算结果。");
            return batchCount;
        }

        void CheckSafety()
        {
            token.ThrowIfCancellationRequested();
            checkSafe();
            token.ThrowIfCancellationRequested();
        }
    }
}
