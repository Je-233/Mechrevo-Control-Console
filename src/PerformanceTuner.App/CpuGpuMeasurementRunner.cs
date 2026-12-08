using System;
using System.Collections.Generic;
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
    private readonly Func<Guid, CancellationToken, Task<GamePl1Result>>? _runCpu;
    private readonly Func<Guid, Action<string>, CancellationToken, Task<GcuCpuRunOutcome>>? _runGcuCpu;
    private readonly Func<Guid, CancellationToken, Task<GpuMeasurementResult>> _runGpu;
    private readonly string _directory;
    private readonly CpuGpuHistoryReader _history;
    private readonly string _root;
    private readonly Dictionary<Guid, string> _startupResultPaths = new();

    public CpuGpuMeasurementRunner(Func<Guid, CancellationToken, Task<GamePl1Result>> runCpu,
        Func<Guid, CancellationToken, Task<GpuMeasurementResult>> runGpu, string? workspaceRoot = null,
        Func<CpuRecoveryReviewRequest, CancellationToken, Task>? reviewCpu = null)
    {
        _runCpu = runCpu;
        _runGpu = runGpu;
        _reviewCpu = reviewCpu;
        _root = workspaceRoot ?? JsonStore.AllowedWorkspaceRoot;
        _history = new(workspaceRoot ?? JsonStore.AllowedWorkspaceRoot);
        _directory = CheckPath(Path.Combine(workspaceRoot ?? JsonStore.AllowedWorkspaceRoot, "outputs", "cpu-gpu"));
    }

    public CpuGpuMeasurementRunner(Func<Guid, Action<string>, CancellationToken, Task<GcuCpuRunOutcome>> runGcuCpu,
        Func<Guid, CancellationToken, Task<GpuMeasurementResult>> runGpu, string? workspaceRoot = null,
        Func<CpuRecoveryReviewRequest, CancellationToken, Task>? reviewCpu = null)
    {
        _runGcuCpu = runGcuCpu; _runGpu = runGpu; _reviewCpu = reviewCpu;
        _root = workspaceRoot ?? JsonStore.AllowedWorkspaceRoot;
        _history = new(_root); _directory = CheckPath(Path.Combine(_root, "outputs", "cpu-gpu"));
    }

    public async Task<CpuGpuRunResult> RunAsync(Guid runId, Action<string> progress, CancellationToken token)
    {
        var request = new CpuGpuRunRequest(runId, OperatingMode.Gaming);
        string path = _history.ResultPath(runId);
        _startupResultPaths.Remove(runId);
        if (_runGcuCpu is not null)
        {
            if (token.IsCancellationRequested) return new(request, "cancelled", null, null, "启动前已停止。");
            string staging = CheckPath(Path.Combine(_directory, "staging", runId.ToString("N")));
            string pending = CheckPath(Path.Combine(staging, "result.pending"));
            FileStream reservation;
            try
            {
                if (Path.Exists(path)) throw new IOException("本次共同结果已存在。");
                Directory.CreateDirectory(staging);
                reservation = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                try
                {
                    var description = new { schemaVersion = 1, kind = "gcu_joint_start", runId, packageSha256 = (string?)null };
                    JsonSerializer.Serialize(reservation, description); reservation.Flush(true);
                    using var start = new FileStream(CheckPath(Path.Combine(staging, "start.json")), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                    JsonSerializer.Serialize(start, description); start.Flush(true);
                }
                catch { reservation.Dispose(); throw; }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            { return new(request, "failed", null, null, $"共同结果保存位置不可用：{error.Message}"); }
            using (reservation)
            {
                bool published = false;
                var outcome = await CpuGpuMeasurement.RunGcuAsync(request, _runGcuCpu, _runGpu, async result =>
                {
                    if (!published)
                    {
                        reservation.Position = 0; reservation.SetLength(0);
                        await JsonSerializer.SerializeAsync(reservation, new SavedResult(2, result), Options).ConfigureAwait(false);
                        reservation.Flush(true); reservation.Dispose();
                        File.Move(CheckPath(pending), CheckPath(path), overwrite: false); published = true;
                    }
                    else
                    {
                        string update = CheckPath(path + ".pending");
                        using (var file = new FileStream(update, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        { await JsonSerializer.SerializeAsync(file, new SavedResult(2, result), Options).ConfigureAwait(false); file.Flush(true); }
                        File.Move(update, CheckPath(path), overwrite: true);
                    }
                }, progress, token).ConfigureAwait(false);
                if (outcome.GcuCpu is null)
                {
                    using var failure = new FileStream(CheckPath(Path.Combine(staging, "startup-result.json")), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                    JsonSerializer.Serialize(failure, outcome, Options); failure.Flush(true);
                    _startupResultPaths[runId] = failure.Name;
                }
                return outcome;
            }
        }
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
        return await CpuGpuMeasurement.RunAsync(request, _runCpu!, _runGpu, async result =>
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
        _startupResultPaths.Remove(runId);
        try { return await _history.ReadAsync(runId, CancellationToken.None).ConfigureAwait(false); }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        string staging = CheckPath(Path.Combine(_directory, "staging", runId.ToString("N")));
        using var document = JsonDocument.Parse(await File.ReadAllBytesAsync(CheckPath(Path.Combine(staging, "start.json"))).ConfigureAwait(false),
            new JsonDocumentOptions { AllowDuplicateProperties = false });
        var start = document.RootElement;
        if (start.GetProperty("schemaVersion").GetInt32() != 1 || start.GetProperty("kind").GetString() != "gcu_joint_start"
            || start.GetProperty("runId").GetGuid() != runId) throw new JsonException("共同启动描述身份无效。");
        string? hash = start.GetProperty("packageSha256").GetString();
        if (hash is not null && (hash.Length != 64 || !hash.All(Uri.IsHexDigit))) throw new JsonException("启动包摘要无效。");
        bool launched = Path.Exists(CheckPath(Path.Combine(_root, ".tools/gcu-pl1-control/packages", runId.ToString("N"), "launch.once")))
            || Path.Exists(CheckPath(Path.Combine(_root, ".tools/gcu-pl1-control/packages", runId.ToString("N"), "launch-completion.json")))
            || Path.Exists(CheckPath(Path.Combine(_root, ".tools/gcu-pl1-control/results", runId.ToString("N"))));
        string failure = CheckPath(Path.Combine(staging, "startup-result.json"));
        if (File.Exists(failure) && !launched)
        {
            var failed = JsonSerializer.Deserialize<CpuGpuRunResult>(await File.ReadAllBytesAsync(failure).ConfigureAwait(false), Options)
                ?? throw new JsonException("启动失败记录为空。");
            if (failed.Request.RunId != runId || failed.Request.Mode != OperatingMode.Gaming || failed.GcuCpu is not null || failed.Cpu is not null || failed.Gpu is not null
                || failed.Status is not ("failed" or "cancelled")) throw new JsonException("启动失败记录不属于本轮。");
            _startupResultPaths[runId] = failure;
            return failed;
        }
        if (hash is null)
        {
            return new(new(runId, OperatingMode.Gaming), "running", null, null, "共同记录未完成，尚未取得完整准备或启动事实。");
        }
        var cpu = await GcuDiagnosticHistory.ReadCpuAsync(_root, runId, hash, CancellationToken.None).ConfigureAwait(false);
        return new(new(runId, OperatingMode.Gaming), "failed", null, null, "后台原件已只读加载，共同记录未完成；不会继续GPU。")
            { GcuCpu = cpu.Stage, GcuValidation = cpu.Validation };
    }

    public string ResultPath(Guid runId)
    {
        string path = _history.ResultPath(runId);
        return _startupResultPaths.TryGetValue(runId, out var failure) ? CheckPath(failure) : path;
    }

    public Task<string?> CheckRecoveryHistoryAsync(CancellationToken token) => _history.CheckAsync(token);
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
        string? displayedCpuError = null;
        string status = result.Status switch { "running" => "尚在运行或未留下完整收尾", "cpu_completed" => "CPU 已完成，GPU 尚未完成", "completed" => "全部完成", "cancelled" => "已停止", _ => "失败" };
        text.AppendLine($"共同运行编号：{result.Request.RunId:D}；状态：{status}");
        text.AppendLine($"共同记录：{path}");
        if (result.RecoveryReview is { } review)
            text.AppendLine($"上次失败记录保持；已于 {review.ReviewedUtc:yyyy-MM-dd HH:mm:ss zzz} 独立只读复核当前原值 80/80/165 W。复核编号：{review.Request.CheckId:D}。");
        if (result.GcuCpu is { } backend)
        {
            text.AppendLine("CPU来源：后台服务诊断。");
            displayedCpuError = result.GcuValidation?.BaselineRejectionReason ?? backend.Error;
            if (displayedCpuError is not null) text.AppendLine(displayedCpuError);
            if (result.GcuValidation?.NoPowerWriteAttempted == true)
            {
                text.AppendLine("本次未尝试修改CPU功耗，无需恢复。");
                if (backend.CaptureId is null) text.AppendLine("CPU测量未启动。");
            }
            else text.AppendLine($"CPU清理：{(backend.CleanupConfirmed == true ? "已确认" : backend.CleanupConfirmed == false ? "未确认" : "未知")}；原恢复：{backend.OriginalRecovery ?? "未知"}。");
            text.AppendLine($"当前原件核验：{(result.GcuValidation?.RecoverySafe == true ? "恢复安全已确认" : "恢复安全未确认")}。");
            if (result.GcuValidation?.IndependentRecoveryCheckId is { } check)
                text.AppendLine($"独立恢复复核编号：{check:D}；原失败保持，不续GPU。");
            if (backend.Measurement is { } measurement)
            {
                text.AppendLine($"CPU得分：{Number(measurement.MeanSamplesPerMinute)} 样本/分；已记录 {measurement.Rounds.Count} 轮，{(result.GcuValidation?.CpuComplete == true ? "完整" : "部分结果")}。");
                foreach (var round in measurement.Rounds)
                    text.AppendLine($"  {(round.Phase == "warmup" ? "预热" : "计分")} {round.Index}：{Number(round.TotalSamplesPerMinute)} 样本/分，套级封装平均功耗 {Number(round.AveragePackagePowerW)} W，最高温度 {round.MaximumTemperatureC?.ToString() ?? "未知"} °C。");
                text.AppendLine($"CPU采集清单：{measurement.ManifestPath}");
                text.AppendLine("75 W是CPU设置值；套级功耗包含装载和场景切换。");
            }
            foreach (var reference in backend.Files) text.AppendLine($"CPU原件：{reference.RelativePath}；SHA-256={reference.Sha256}");
            if (backend.SessionError is { } failure)
                text.AppendLine($"协议错误：{failure.Stage} / {failure.Category} / {failure.ExceptionType}；{failure.ScriptFile}:{failure.LineNumber}");
            if (result.RecoveryBlocked) text.AppendLine("请保留本轮编号和原件，按本轮后台来源处理恢复；旧窗口复核不适用。");
        }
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
            text.AppendLine($"GPU 实测平均频率 {Number(gpu.ActualAverageClockMHz)} MHz（已验证同窗证据；未知时不以瞬时值代替）。");
            foreach (var error in gpu.Errors) text.AppendLine($"GPU：{error}");
        }
        if (result.Error is not null && (result.GcuCpu is null || result.Error != displayedCpuError && result.Error != result.GcuCpu.Error))
        {
            string message = result.Error;
            if (displayedCpuError is not null && message.StartsWith("共同结果保存失败：", StringComparison.Ordinal)
                && message.EndsWith(" " + displayedCpuError, StringComparison.Ordinal))
                message = message[..^(displayedCpuError.Length + 1)];
            text.AppendLine(message);
        }
        var cpuMeasurement = result.GcuCpu?.Measurement ?? result.Cpu?.Record?.Measurement;
        if (cpuMeasurement is not null)
            foreach (var round in cpuMeasurement.Rounds)
                foreach (var scene in round.Scenes.Where(scene => scene.ActualAverageClockMHz.HasValue))
                    text.AppendLine($"CPU {round.Phase}/{round.Index} {scene.Scene} 实测平均频率 {Number(scene.ActualAverageClockMHz)} MHz；同窗封装功耗 {Number(scene.ScoreWindowAveragePackagePowerW)} W。");
        text.AppendLine("CPU 和 GPU 分别计分；缺少已验证同窗时钟证据时平均频率未知，正式推荐未开放。");
        return text.ToString();

        static string Number(double? value) => value?.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) ?? "未知";
    }
}
