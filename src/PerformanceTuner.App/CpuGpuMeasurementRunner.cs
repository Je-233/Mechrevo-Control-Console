using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using PerformanceTuner.Core;

namespace PerformanceTuner.App;

internal interface ICpuGpuMeasurementRunner
{
    Task<CpuGpuRunResult> RunAsync(Guid runId, Action<string> progress, CancellationToken token);
    Task<CpuGpuRunResult> ReadAsync(Guid runId);
    Task<string?> CheckRecoveryHistoryAsync(CancellationToken token);
    bool CanReviewRecovery => false;
    Task<CpuRecoveryReviewResult> ReviewRecoveryAsync(Guid runId, CancellationToken token) =>
        Task.FromResult(new CpuRecoveryReviewResult(runId, Guid.Empty, false, false, "恢复复核未接入。", null));
    string ResultPath(Guid runId);
}

internal sealed partial class CpuGpuMeasurementRunner : ICpuGpuMeasurementRunner
{
    private sealed record SavedResult(int FormatVersion, CpuGpuRunResult Result);
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true, RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true,
        AllowDuplicateProperties = false, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private readonly Func<Guid, CancellationToken, Task<GamePl1Result>> _runCpu;
    private readonly Func<Guid, CancellationToken, Task<GpuMeasurementResult>> _runGpu;
    private readonly string _directory;

    public CpuGpuMeasurementRunner(Func<Guid, CancellationToken, Task<GamePl1Result>> runCpu,
        Func<Guid, CancellationToken, Task<GpuMeasurementResult>> runGpu, string? workspaceRoot = null,
        Func<CpuRecoveryReviewRequest, CancellationToken, Task>? reviewCpu = null)
    {
        _runCpu = runCpu;
        _runGpu = runGpu;
        _reviewCpu = reviewCpu;
        _directory = CheckPath(Path.Combine(workspaceRoot ?? JsonStore.AllowedWorkspaceRoot, "outputs", "cpu-gpu"));
    }

    public async Task<CpuGpuRunResult> RunAsync(Guid runId, Action<string> progress, CancellationToken token)
    {
        var request = new CpuGpuRunRequest(runId, OperatingMode.Gaming);
        string path = ResultPath(runId);
        try
        {
            Directory.CreateDirectory(_directory);
            using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            JsonSerializer.Serialize(file, new SavedResult(1, new(request, "running", null, null, null)), Options);
            file.Flush(flushToDisk: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new(request, "failed", null, null, $"共同结果保存位置不可用：{error.Message}");
        }
        return await CpuGpuMeasurement.RunAsync(request, _runCpu, _runGpu, async result =>
        {
            string pending = CheckPath(path + ".pending");
            using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(file, new SavedResult(1, result), Options).ConfigureAwait(false);
                file.Flush(flushToDisk: true);
            }
            File.Move(pending, CheckPath(path), overwrite: true);
        }, progress, token).ConfigureAwait(false);
    }

    public async Task<CpuGpuRunResult> ReadAsync(Guid runId)
    {
        var result = await ReadOriginalAsync(runId).ConfigureAwait(false);
        return result with { RecoveryReview = await ReadReviewAsync(result, CancellationToken.None).ConfigureAwait(false) };
    }

    private async Task<CpuGpuRunResult> ReadOriginalAsync(Guid runId)
    {
        var saved = JsonSerializer.Deserialize<SavedResult>(await File.ReadAllTextAsync(ResultPath(runId)).ConfigureAwait(false), Options)
            ?? throw new JsonException("缺少共同测量记录。");
        var result = saved.Result;
        if (saved.FormatVersion != 1 || result.Request.RunId != runId || result.Request.Mode != OperatingMode.Gaming
            || result.Status is not ("running" or "cpu_completed" or "completed" or "failed" or "cancelled"))
            throw new JsonException("共同测量记录版本、身份或状态无效。");
        if (result.Cpu?.Record is { } record)
        {
            if (record.RunId != runId || record.CaptureId == Guid.Empty || record.CaptureId == runId
                || record.Observations.Any(value => value is null)
                || record.Measurement is { } measurement && (measurement.Errors.Any(string.IsNullOrWhiteSpace)
                    || measurement.Rounds.Any(round => round is null || round.Scenes.Any(scene => scene is null))))
                throw new JsonException("CPU 记录的身份或内容无效。");
            if (!Path.GetFileName(CheckPath(record.ResultPath)).Equals($"game-pl1-{runId:N}.json", StringComparison.OrdinalIgnoreCase))
                throw new JsonException("CPU 原件路径与运行编号不一致。");
            if (record.Measurement?.ManifestPath is { } manifest)
            {
                manifest = CheckPath(manifest);
                if (record.CaptureId is not { } captureId
                    || !Path.GetFileName(manifest).Equals("blender-open-data-manifest.json", StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(Path.GetFileName(Path.GetDirectoryName(manifest)), $"blender-cpu-stage-{captureId:N}", StringComparison.OrdinalIgnoreCase))
                    throw new JsonException("CPU 采集清单路径与采集编号不一致。");
            }
        }
        if (result.Gpu is { } gpu)
        {
            if (gpu.RunId != runId || gpu.CaptureId == Guid.Empty || gpu.CaptureId == runId
                || gpu.CaptureId == result.Cpu?.Record?.CaptureId || gpu.Errors.Any(string.IsNullOrWhiteSpace))
                throw new JsonException("GPU 记录的身份或内容无效。");
            string name = Path.GetFileName(CheckPath(gpu.ResultPath));
            string expected = $"gpu-stage-{gpu.CaptureId:D}.json";
            if (!name.Equals(expected, StringComparison.OrdinalIgnoreCase)
                && (gpu.Completed || !name.Equals(expected + ".pending", StringComparison.OrdinalIgnoreCase)))
                throw new JsonException("GPU 原件路径与采集编号不一致。");
        }
        if (result.Status is "cpu_completed" or "completed" && (result.Cpu is null
            || CpuGpuMeasurement.CpuFailure(result.Request, result.Cpu) is not null)
            || result.Gpu is not null && (result.Cpu is null || CpuGpuMeasurement.CpuFailure(result.Request, result.Cpu) is not null)
            || result.Status == "completed" && (result.Error is not null || result.Gpu is null
                || CpuGpuMeasurement.GpuFailure(result.Request, result.Cpu!.Record!.CaptureId!.Value, result.Gpu, out _) is not null))
            throw new JsonException("共同测量完成状态与阶段证据矛盾。");
        return result;
    }

    public string ResultPath(Guid runId)
    {
        if (runId == Guid.Empty) throw new ArgumentException("运行编号不能为空。", nameof(runId));
        return CheckPath(Path.Combine(_directory, $"{runId:D}.json"));
    }

    public async Task<string?> CheckRecoveryHistoryAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string examined = _directory;
        try
        {
            CheckPath(_directory);
            FileAttributes attributes;
            try { attributes = File.GetAttributes(_directory); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            if (!attributes.HasFlag(FileAttributes.Directory)) throw new IOException("共同结果保存位置不是目录。");
            foreach (string path in Directory.EnumerateFiles(_directory, "*.json", SearchOption.TopDirectoryOnly))
            {
                token.ThrowIfCancellationRequested();
                examined = path;
                if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "D", out Guid runId) || runId == Guid.Empty)
                    throw new JsonException("共同记录文件名不是有效运行编号。");
                var result = await ReadAsync(runId).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                if (result.RecoveryBlocked && result.RecoveryReview is null)
                    return $"共同测量 {runId:D} 的恢复尚未确认，请先人工核对。{result.Cpu?.Recovery.Reason ?? result.Error} 记录：{path}";
            }
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            token.ThrowIfCancellationRequested();
            return $"共同测量历史无法确认恢复，请先人工核对。记录：{examined}；{error.Message}";
        }
    }

    private static string CheckPath(string path)
    {
        string full = JsonStore.NormalizeWritableWorkspacePath(path);
        if (Path.GetRelativePath(JsonStore.AllowedWorkspaceRoot, full).Contains(':')) throw new IOException("结果路径不能包含 NTFS 数据流。");
        for (string? part = full; part is not null; part = Path.GetDirectoryName(part))
        {
            try
            {
                if (File.GetAttributes(part).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("结果路径不能经过重解析点。");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return full;
    }
}

internal static class CpuGpuMeasurementText
{
    public static string Describe(CpuGpuRunResult result, string path)
    {
        var text = new StringBuilder();
        string status = result.Status switch { "running" => "尚在运行或未留下完整收尾", "cpu_completed" => "CPU 已完成，GPU 尚未完成", "completed" => "全部完成", "cancelled" => "已停止", _ => "失败" };
        text.AppendLine($"共同运行编号：{result.Request.RunId:D}；状态：{status}");
        text.AppendLine($"共同记录：{path}");
        if (result.RecoveryReview is { } review)
            text.AppendLine($"上次失败记录保持；已于 {review.ReviewedUtc:yyyy-MM-dd HH:mm:ss zzz} 独立只读复核当前原值 80/80/165 W。复核编号：{review.Request.CheckId:D}。");
        if (result.Cpu is { } cpu)
        {
            string recovery = cpu.Recovery.Status switch { RecoveryStatus.NotAttempted => "未调节，无需恢复", RecoveryStatus.Restored => result.RecoveryBlocked ? "恢复尚未确认" : "恢复已确认", RecoveryStatus.Conflict => "恢复设置冲突", RecoveryStatus.Failed => "恢复失败", _ => "恢复不可用" };
            text.AppendLine($"CPU 恢复：{recovery}；{cpu.Recovery.Reason}");
            if (cpu.Record is { } record)
            {
                text.AppendLine($"CPU 原件：{record.ResultPath}");
                text.AppendLine("CPU 75 W 为设置值；套级平均功耗含装载和场景切换。");
                if (record.Measurement is { } measurement)
                {
                    text.AppendLine($"CPU 得分：{Number(measurement.MeanSamplesPerMinute)} 样本/分；已记录 {measurement.Rounds.Count} 轮。");
                    foreach (var round in measurement.Rounds)
                        text.AppendLine($"  {(round.Phase == "warmup" ? "预热" : round.Phase == "scoring" ? "计分" : "未知阶段")} {round.Index}：{Number(round.TotalSamplesPerMinute)} 样本/分，套级封装平均功耗 {Number(round.AveragePackagePowerW)} W，最高温度 {round.MaximumTemperatureC?.ToString() ?? "未知"} °C。");
                    text.AppendLine($"CPU 采集清单：{measurement.ManifestPath}");
                }
            }
            if (cpu.Error is not null) text.AppendLine($"CPU：{cpu.Error}");
        }
        if (result.Gpu is { } gpu)
        {
            text.AppendLine($"GPU 当前设置：{(gpu.Completed ? "完成" : "未完成")}；得分 {Number(gpu.BatchesPerSecond)} 批次/秒。");
            text.AppendLine($"GPU 约一秒平均功耗 {Number(gpu.GpuPowerW)} W，CPU 同窗口封装功耗 {Number(gpu.CpuPowerW)} W；最高温度 {gpu.MaximumTemperatureC?.ToString() ?? "未知"} °C。");
            text.AppendLine($"GPU 瞬时图形频率 {gpu.GraphicsClockMHz?.ToString() ?? "未知"} MHz；原件：{gpu.ResultPath}");
            foreach (var error in gpu.Errors) text.AppendLine($"GPU：{error}");
        }
        if (result.Error is not null) text.AppendLine(result.Error);
        text.AppendLine("CPU 和 GPU 分别计分；实际平均频率与正式推荐未开放。");
        return text.ToString();

        static string Number(double? value) => value?.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) ?? "未知";
    }
}
