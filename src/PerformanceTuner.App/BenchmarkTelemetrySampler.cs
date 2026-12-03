using PerformanceTuner.Core;

namespace PerformanceTuner.App;

// Sensor-to-load alignment still requires hardware calibration.
internal sealed record BenchmarkTelemetryWindow(EmiCpuPowerWindow Cpu, NvmlGpuSample Gpu);

internal sealed class BenchmarkTelemetrySampler(TimeProvider time,
    Func<HardwareResult<EmiCpuPowerReader>> openCpu, Func<HardwareResult<NvmlGpuTelemetryReader>> openGpu)
{
    // Workload evidence and both readers use the same monotonic clock.
    internal async Task<HardwareResult<BenchmarkTelemetryWindow>> CaptureAsync(TimeSpan cpuTimingTolerance,
        Func<long, long, CancellationToken, Task<bool>> verifyStableInterval, CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(cpuTimingTolerance, TimeSpan.Zero);
        token.ThrowIfCancellationRequested();
        var now = time.GetTimestamp();
        var steady = await verifyStableInterval(now, now, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        if (!steady) return new(ControlStatus.Unavailable, Reason: "负载尚未确认进入稳态。");

        var cpuResult = openCpu();
        using var cpu = cpuResult.Value;
        token.ThrowIfCancellationRequested();
        if (cpuResult.Status != ControlStatus.Success) return new(cpuResult.Status, Reason: cpuResult.Reason);

        var gpuResult = openGpu();
        if (gpuResult.Status != ControlStatus.Success)
        {
            // NVML reports Failed when cleanup after a partial open failed.
            if (gpuResult.Status == ControlStatus.Unavailable) token.ThrowIfCancellationRequested();
            return new(gpuResult.Status, Reason: gpuResult.Reason);
        }
        using var gpu = gpuResult.Value!;

        HardwareResult<BenchmarkTelemetryWindow> result;
        try
        {
            result = await ReadWindowAsync(cpu!, gpu, cpuTimingTolerance, verifyStableInterval, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            result = new(ControlStatus.Cancelled, Reason: "采样已取消。");
        }

        var closed = gpu.Close();
        if (closed.Status != ControlStatus.Success)
            return new(closed.Status, Reason: result.Reason is null ? closed.Reason : $"{result.Reason} {closed.Reason}");
        token.ThrowIfCancellationRequested();
        return result;
    }

    private async Task<HardwareResult<BenchmarkTelemetryWindow>> ReadWindowAsync(
        EmiCpuPowerReader cpu, NvmlGpuTelemetryReader gpu, TimeSpan cpuTimingTolerance,
        Func<long, long, CancellationToken, Task<bool>> verifyStableInterval, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var started = cpu.BeginWindow();
        if (started.Status != ControlStatus.Success) return new(started.Status, Reason: started.Reason);

        await Task.Delay(NvmlGpuTelemetryReader.PowerAveragingPeriod, time, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var gpuResult = gpu.Read();
        if (gpuResult.Status != ControlStatus.Success) return new(gpuResult.Status, Reason: gpuResult.Reason);

        token.ThrowIfCancellationRequested();
        var cpuResult = cpu.EndWindow();
        if (cpuResult.Status != ControlStatus.Success) return new(cpuResult.Status, Reason: cpuResult.Reason);
        var cpuWindow = cpuResult.Value!;
        var gpuSample = gpuResult.Value!;

        var timingProblem = TimingProblem(time, cpuWindow, gpuSample, cpuTimingTolerance);
        if (timingProblem is not null) return new(ControlStatus.Failed, Reason: timingProblem);

        token.ThrowIfCancellationRequested();
        var covered = await verifyStableInterval(cpuWindow.Start.ReadStartedTimestamp, cpuWindow.End.ReadCompletedTimestamp, token).ConfigureAwait(false);
        return covered ? new(ControlStatus.Success, new(cpuWindow, gpuSample))
            : new(ControlStatus.Conflict, Reason: "无法确认负载在整个采样区间持续稳态。");
    }

    internal static string? TimingProblem(TimeProvider time, EmiCpuPowerWindow cpuWindow,
        NvmlGpuSample gpuSample, TimeSpan cpuTimingTolerance)
    {
        if (cpuWindow.TimestampFrequency != time.TimestampFrequency || gpuSample.TimestampFrequency != time.TimestampFrequency
            || time.GetElapsedTime(cpuWindow.Start.ReadCompletedTimestamp, gpuSample.ReadStartedTimestamp) < gpuSample.ApproximatePowerAveragingPeriod
            || gpuSample.ReadCompletedTimestamp > cpuWindow.End.ReadStartedTimestamp)
            return "GPU 功耗的名义平均区间未落在 CPU 采样边界内。";

        return cpuWindow.MatchesLocalDuration(time, cpuTimingTolerance)
            ? null : "CPU 设备测量时差与本地采样区间不一致。";
    }
}
