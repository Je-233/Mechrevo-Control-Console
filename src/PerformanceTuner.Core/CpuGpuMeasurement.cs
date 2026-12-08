namespace PerformanceTuner.Core;

public sealed record CpuGpuRunRequest(Guid RunId, OperatingMode Mode);

public sealed record GpuMeasurementResult(Guid RunId, Guid CaptureId, string ResultPath, bool Completed,
    bool Cancelled, double? BatchesPerSecond, double? GpuPowerW, double? CpuPowerW, uint? MaximumTemperatureC,
    uint? GraphicsClockMHz, string? WorkloadVersion, IReadOnlyList<string> Errors)
{
    public bool FormalEligible => false;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GpuClockWindow? ClockWindow { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GpuClockWindowEvidence? ClockEvidence { get; init; }
    public double? ActualAverageClockMHz => Completed && !Cancelled && Errors.Count == 0 && ClockWindow is { } window
        ? ClockEvidence?.CalculateAverageClockMHz(RunId, CaptureId, WorkloadVersion, window) : null;
}

public sealed record CpuGpuRunResult(CpuGpuRunRequest Request, string Status, GamePl1Result? Cpu,
    GpuMeasurementResult? Gpu, string? Error)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public CpuRecoveryReviewReceipt? RecoveryReview { get; init; }
    public GcuCpuStageResult? GcuCpu { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public GcuCpuValidation? GcuValidation { get; init; }
    public bool RecoveryBlocked => Status == "running" || GcuCpu is { } gcu &&
        (gcu.RunId != Request.RunId || GcuValidation?.RecoverySafe != true) || Cpu is { } cpu &&
        (cpu.Record is { } record && record.RunId != Request.RunId || !CpuGpuMeasurement.RecoveryConfirmed(cpu));
    public bool Completed => Status == "completed";
    public bool FormalEligible => false;
}

public static class CpuGpuMeasurement
{
    public static async Task<CpuGpuRunResult> RunGcuAsync(CpuGpuRunRequest request,
        Func<Guid, Action<string>, CancellationToken, Task<GcuCpuRunOutcome>> runCpu,
        Func<Guid, CancellationToken, Task<GpuMeasurementResult>> runGpu,
        Func<CpuGpuRunResult, Task> save, Action<string> progress, CancellationToken token)
    {
        if (request.RunId == Guid.Empty || request.Mode != OperatingMode.Gaming)
            throw new ArgumentException("共同测量需要非空运行编号和游戏模式。", nameof(request));
        if (token.IsCancellationRequested) return new(request, "cancelled", null, null, "启动前已停止。");
        progress("正在准备CPU后台测量。");
        // The launcher owns startup uncertainty and must return its bound package evidence.
        var outcome = await runCpu(request.RunId, progress, token).ConfigureAwait(false);
        bool cancelled = token.IsCancellationRequested || outcome.Cancelled;
        var result = new CpuGpuRunResult(request, cancelled ? "cancelled" : "failed", null, null, outcome.Error);
        if (outcome.LaunchState == GcuCpuLaunchState.NotStarted)
            return result with { Error = outcome.Error ?? "后台CPU未启动。" };
        if (outcome.Evidence is not { } cpu || cpu.Stage.RunId != request.RunId)
            throw new InvalidDataException("后台CPU未返回绑定本轮的包证据，恢复状态未知。");
        bool complete = outcome.LaunchState == GcuCpuLaunchState.Launched && outcome.ProcessExited && outcome.Error is null
            && cpu.Stage.EvidenceState == "verified" && cpu.Stage.CaptureId is { } capture && capture != Guid.Empty && capture != request.RunId
            && cpu.Validation.CpuComplete && cpu.Validation.RecoverySafe;
        result = result with { GcuCpu = cpu.Stage, GcuValidation = cpu.Validation,
            Status = cancelled ? "cancelled" : complete ? "cpu_completed" : "failed",
            Error = outcome.Error ?? (complete && !cancelled ? null : cancelled ? "后台CPU已停止。" : cpu.Validation.Reason ?? "后台CPU未完整退出或核验未通过。") };
        progress("CPU清理与恢复流程已返回，正在保存CPU结果。");
        if (!await Save().ConfigureAwait(false) || result.Status != "cpu_completed") return result;
        if (token.IsCancellationRequested)
        {
            result = result with { Status = "cancelled", Error = "CPU已保存，GPU启动前已停止。" };
            await Save().ConfigureAwait(false); return result;
        }
        progress("CPU完整成功并已保存，正在测量当前设置的GPU。");
        try
        {
            var gpu = await runGpu(request.RunId, token).ConfigureAwait(false);
            string? error = GpuFailure(request, cpu.Stage.CaptureId!.Value, gpu, out bool sameRun);
            result = result with { Gpu = sameRun ? gpu : null,
                Status = !sameRun ? "failed" : gpu.Cancelled || token.IsCancellationRequested ? "cancelled" : error is null ? "completed" : "failed", Error = error };
        }
        catch (Exception error)
        { result = result with { Status = token.IsCancellationRequested ? "cancelled" : "failed", Error = $"GPU阶段失败：{error.Message}" }; }
        progress("正在保存共同测量结果。");
        await Save().ConfigureAwait(false); return result;

        async Task<bool> Save()
        {
            try { await save(result).ConfigureAwait(false); return true; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            { result = result with { Status = "failed", Error = $"共同结果保存失败：{error.Message} {result.Error}".Trim() }; return false; }
        }
    }

    public static async Task<CpuGpuRunResult> RunAsync(CpuGpuRunRequest request,
        Func<Guid, CancellationToken, Task<GamePl1Result>> runCpu,
        Func<Guid, CancellationToken, Task<GpuMeasurementResult>> runGpu,
        Func<CpuGpuRunResult, Task> save, Action<string> progress, CancellationToken token)
    {
        if (request.RunId == Guid.Empty || request.Mode != OperatingMode.Gaming)
            throw new ArgumentException("共同测量需要非空运行编号和游戏模式。", nameof(request));

        var result = new CpuGpuRunResult(request, "running", null, null, null);
        if (token.IsCancellationRequested)
        {
            result = result with { Status = "cancelled", Error = "启动前已停止。" };
            await Save().ConfigureAwait(false);
            return result;
        }

        progress("正在测量 CPU：游戏档 75 W，4 轮预热和 3 轮计分；完成后等待恢复。");
        GamePl1Result cpu;
        try { cpu = await runCpu(request.RunId, token).ConfigureAwait(false); }
        catch (Exception error)
        {
            cpu = new(false, token.IsCancellationRequested, false,
                new(RecoveryStatus.Failed, "CPU 阶段未返回恢复记录，请核对官方界面。"), error.Message);
        }
        string? cpuError = CpuFailure(request, cpu);
        result = result with { Cpu = cpu, Status = cpu.Cancelled || token.IsCancellationRequested ? "cancelled"
            : cpuError is null ? "cpu_completed" : "failed", Error = cpuError };
        if (!await Save().ConfigureAwait(false) || result.Status != "cpu_completed") return result;

        progress("CPU 已完成且恢复已确认，准备测量当前设置的 GPU。");
        if (token.IsCancellationRequested)
        {
            result = result with { Status = "cancelled", Error = "CPU 已保存，GPU 启动前已停止。" };
            await Save().ConfigureAwait(false);
            return result;
        }
        try
        {
            var gpu = await runGpu(request.RunId, token).ConfigureAwait(false);
            string? gpuError = GpuFailure(request, cpu.Record!.CaptureId!.Value, gpu, out bool sameRun);
            result = result with { Gpu = sameRun ? gpu : null, Status = !sameRun ? "failed" : gpu.Cancelled || token.IsCancellationRequested ? "cancelled"
                : gpuError is null ? "completed" : "failed", Error = gpuError };
        }
        catch (Exception error)
        {
            result = result with { Status = token.IsCancellationRequested ? "cancelled" : "failed", Error = $"GPU 阶段失败：{error.Message}" };
        }
        await Save().ConfigureAwait(false);
        return result;

        async Task<bool> Save()
        {
            try { await save(result).ConfigureAwait(false); return true; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                result = result with { Status = "failed", Error = $"共同结果保存失败：{error.Message} {result.Error}".Trim() };
                return false;
            }
        }
    }

    public static bool RecoveryConfirmed(GamePl1Result cpu)
    {
        if (!cpu.WorkStarted && !cpu.WriteAttempted && cpu.Recovery.Status == RecoveryStatus.NotAttempted) return true;
        if (cpu.Recovery.Status != RecoveryStatus.Restored || !string.IsNullOrEmpty(cpu.Recovery.Reason)
            || cpu.Record is not { } record) return false;
        var before = record.Observations.FirstOrDefault(value => value.Phase == "before");
        var restored = record.Observations.LastOrDefault(value => value.Phase == "restored");
        return before is { ReadError: null or "", Window: { } original } && !string.IsNullOrWhiteSpace(original.Id)
            && before.Firmware == original.Values && original.Values == new GamePlValues(80, 80, 165)
            && restored is { ReadError: null or "", Window: { } current }
            && current == original && restored.Firmware == original.Values;
    }

    public static string? CpuFailure(CpuGpuRunRequest request, GamePl1Result cpu)
    {
        var record = cpu.Record;
        if (record is null || record.RunId != request.RunId || record.CaptureId is null || record.CaptureId == Guid.Empty
            || record.CaptureId == request.RunId || record.RequestedPowerLimitW != 75)
            return "CPU 运行或采集身份不完整或不属于本轮。";
        if (cpu.Cancelled || cpu.Error is not null || !cpu.WorkStarted || !cpu.WriteAttempted)
            return cpu.Error ?? "CPU 阶段未完整运行或已停止。";
        if (!record.ControlVerified) return "CPU 的 75 W 控制确认不完整。";
        if (!RecoveryConfirmed(cpu)) return cpu.Recovery.Reason ?? "CPU 恢复读回未确认。";
        return MeasurementFailure(record.Measurement);
    }

    public static string? MeasurementFailure(GamePl1Measurement? measurement)
    {
        if (measurement is null || measurement.Status != "capture_completed" || measurement.Cancelled
            || measurement.Errors.Count != 0 || !Positive(measurement.MeanSamplesPerMinute)
            || string.IsNullOrWhiteSpace(measurement.ManifestPath) || measurement.Rounds.Count != 7)
            return "CPU 未完成完整的 4 轮预热和 3 轮计分。";
        foreach (var (phase, count) in new[] { ("warmup", 4), ("scoring", 3) })
            for (int index = 1; index <= count; index++)
            {
                var rounds = measurement.Rounds.Where(round => round.Phase == phase && round.Index == index).ToArray();
                if (rounds.Length != 1 || rounds[0].Status != "complete" || rounds[0].ThermalStop is not null
                    || !Positive(rounds[0].TotalSamplesPerMinute) || rounds[0].Scenes.Count != 3
                    || !rounds[0].Scenes.Select(scene => scene.Scene).Order().SequenceEqual(new[] { "classroom", "junkshop", "monster" })
                    || rounds[0].Scenes.Any(scene => !Positive(scene.SamplesPerMinute) || scene.RenderStatus != "complete"))
                    return "CPU 的七轮三场景成绩不完整或无效。";
            }
        return null;
    }

    public static string? GpuFailure(CpuGpuRunRequest request, Guid cpuCaptureId, GpuMeasurementResult gpu, out bool sameRun)
    {
        sameRun = gpu.RunId == request.RunId && gpu.CaptureId != Guid.Empty && gpu.CaptureId != cpuCaptureId
            && gpu.CaptureId != request.RunId && !string.IsNullOrWhiteSpace(gpu.ResultPath);
        if (!sameRun) return "GPU 运行或采集身份不属于本轮。";
        if (gpu.Cancelled || !gpu.Completed || gpu.Errors.Count != 0)
            return gpu.Errors.Count == 0 ? "GPU 阶段未完成或已停止。" : string.Join("；", gpu.Errors);
        if (!Positive(gpu.BatchesPerSecond) || gpu.GpuPowerW is not >= 0 || !double.IsFinite(gpu.GpuPowerW.Value)
            || gpu.CpuPowerW is not >= 0 || !double.IsFinite(gpu.CpuPowerW.Value)
            || gpu.MaximumTemperatureC is not > 0 || string.IsNullOrWhiteSpace(gpu.WorkloadVersion))
            return "GPU 完成记录缺少有效成绩或遥测。";
        return null;
    }

    private static bool Positive(double? value) => value is > 0 && double.IsFinite(value.Value);
}
