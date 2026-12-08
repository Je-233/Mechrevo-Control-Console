using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PerformanceTuner.Core;

public sealed class CpuGpuHistoryReader
{
    private sealed record SavedResult(int FormatVersion, CpuGpuRunResult Result);
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true, RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true,
        AllowDuplicateProperties = false, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private readonly string _directory;
    private readonly string _root;

    public CpuGpuHistoryReader(string workspaceRoot)
    {
        _root = CheckPath(workspaceRoot);
        _directory = CheckPath(Path.Combine(workspaceRoot, "outputs", "cpu-gpu"));
    }

    public async Task<CpuRecoveryReviewRequest> ReadReviewRequestAsync(Guid runId, Guid checkId, CancellationToken token) =>
        await ReviewSourceAsync(await ReadOriginalAsync(runId, token).ConfigureAwait(false), checkId, token).ConfigureAwait(false);
    public async Task<CpuGpuRunResult> ReadAsync(Guid runId, CancellationToken token)
    {
        var result = await ReadOriginalAsync(runId, token).ConfigureAwait(false);
        return result.GcuCpu is not null ? result : result with { RecoveryReview = await ReadReviewAsync(result, token).ConfigureAwait(false) };
    }

    private async Task<CpuGpuRunResult> ReadOriginalAsync(Guid runId, CancellationToken token)
    {
        var saved = JsonSerializer.Deserialize<SavedResult>(await File.ReadAllTextAsync(ResultPath(runId), token).ConfigureAwait(false), Options)
            ?? throw new JsonException("缺少共同测量记录。");
        var result = saved.Result;
        if (saved.FormatVersion is not (1 or 2) || result.Request.RunId != runId || result.Request.Mode != OperatingMode.Gaming
            || result.Status is not ("running" or "cpu_completed" or "completed" or "failed" or "cancelled"))
            throw new JsonException("共同测量记录版本、身份或状态无效。");
        bool cpuComplete;
        Guid? cpuCapture;
        if (saved.FormatVersion == 2)
        {
            if (result.Cpu is not null || result.GcuCpu is not { } backend || backend.RunId != runId || result.Status == "running"
                || backend.PackageSha256.Length != 64 || !backend.PackageSha256.All(Uri.IsHexDigit))
                throw new JsonException("后台共同记录来源无效。");
            var read = await GcuDiagnosticHistory.ReadCpuAsync(_root, runId, backend.PackageSha256, token).ConfigureAwait(false);
            if (backend.EvidenceState == "unverified")
            {
                var reference = GcuCpuReadResult.Unverified(runId, backend.PackageSha256).Stage;
                if (result.Status is not ("failed" or "cancelled") || result.Gpu is not null
                    || JsonSerializer.Serialize(backend with { Error = reference.Error }, Options) != JsonSerializer.Serialize(reference, Options))
                    throw new JsonException("未核实后台记录只能保留失败状态和包引用。");
                // 未核实引用可在PS后来收尾后显示新事实，磁盘上的原失败保持。
                result = result with { GcuCpu = read.Stage };
            }
            else if (JsonSerializer.Serialize(backend, Options) != JsonSerializer.Serialize(read.Stage, Options))
                throw new JsonException("后台共同投影与原件不一致。");
            result = result with { GcuValidation = read.Validation };
            cpuComplete = read.Validation.CpuComplete;
            cpuCapture = read.Stage.CaptureId;
        }
        else
        {
            if (result.GcuCpu is not null) throw new JsonException("旧共同记录不能混入后台来源。");
            cpuComplete = result.Cpu is not null && CpuGpuMeasurement.CpuFailure(result.Request, result.Cpu) is null;
            cpuCapture = result.Cpu?.Record?.CaptureId;
        }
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
            if (record.Measurement is { } clockMeasurement)
            {
                var rounds = clockMeasurement.Rounds.Select(round => round with
                {
                    Scenes = round.Scenes.Select(scene => scene.ClockEvidence is { } evidence
                        && (evidence.Call.RunId != runId || evidence.Call.CaptureId != record.CaptureId
                            || evidence.Call.Phase != round.Phase || evidence.Call.Index != round.Index)
                        ? scene with { ClockEvidence = null } : scene).ToArray()
                }).ToArray();
                result = result with { Cpu = result.Cpu! with { Record = record with { Measurement = clockMeasurement with { Rounds = rounds } } } };
            }
        }
        if (result.Gpu is { } gpu)
        {
            if (gpu.RunId != runId || gpu.CaptureId == Guid.Empty || gpu.CaptureId == runId
                || gpu.CaptureId == cpuCapture || gpu.Errors.Any(string.IsNullOrWhiteSpace))
                throw new JsonException("GPU 记录的身份或内容无效。");
            string name = Path.GetFileName(CheckPath(gpu.ResultPath));
            string expected = $"gpu-stage-{gpu.CaptureId:D}.json";
            if (!name.Equals(expected, StringComparison.OrdinalIgnoreCase)
                && (gpu.Completed || !name.Equals(expected + ".pending", StringComparison.OrdinalIgnoreCase)))
                throw new JsonException("GPU 原件路径与采集编号不一致。");
        }
        if (result.Status is "cpu_completed" or "completed" && !cpuComplete
            || result.Gpu is not null && !cpuComplete
            || result.Status == "completed" && (result.Error is not null || result.Gpu is null
                || CpuGpuMeasurement.GpuFailure(result.Request, cpuCapture!.Value, result.Gpu, out _) is not null))
            throw new JsonException("共同测量完成状态与阶段证据矛盾。");
        return result;
    }

    public string ResultPath(Guid runId)
    {
        if (runId == Guid.Empty) throw new ArgumentException("运行编号不能为空。", nameof(runId));
        return CheckPath(Path.Combine(_directory, $"{runId:D}.json"));
    }

    public async Task<string?> CheckAsync(CancellationToken token)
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
                var result = await ReadAsync(runId, token).ConfigureAwait(false);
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

    private async Task<CpuRecoveryReviewRequest> ReviewSourceAsync(CpuGpuRunResult original, Guid checkId, CancellationToken token)
    {
        if (original.GcuCpu is not null || original.Status is not ("failed" or "cancelled") || !original.RecoveryBlocked
            || original.Cpu is not { WriteAttempted: true, Record: { } record } cpu
            || record.RunId != original.Request.RunId)
            throw new InvalidDataException("仅能复核已结束且写入后恢复未知的共同测量。");
        var before = record.Observations.FirstOrDefault(value => value.Phase == "before");
        if (before is not { ReadError: null or "", Window: { Values: { Pl1: 80, Pl2: 80, Pl4: 165 } } window }
            || string.IsNullOrWhiteSpace(window.Id) || before.Firmware != window.Values)
            throw new InvalidDataException("旧记录没有可核对的双路 80/80/165 W 原基线。");
        byte[] cpuBytes = await File.ReadAllBytesAsync(CheckPath(record.ResultPath), token).ConfigureAwait(false);
        var sourceCpu = JsonSerializer.Deserialize<GamePl1Result>(cpuBytes, Options)
            ?? throw new JsonException("CPU 原件为空。");
        if (JsonSerializer.Serialize(sourceCpu, Options) != JsonSerializer.Serialize(cpu, Options))
            throw new InvalidDataException("共同记录与关联 CPU 原件不匹配。");
        return new(original.Request.RunId, checkId, await HashAsync(ResultPath(original.Request.RunId), token).ConfigureAwait(false),
            Convert.ToHexString(SHA256.HashData(cpuBytes)), window.Values);
    }

    private async Task<CpuRecoveryReviewReceipt?> ReadReviewAsync(CpuGpuRunResult original, CancellationToken token)
    {
        if (!original.RecoveryBlocked) return null;
        string receiptPath = ReviewReceiptPath(original.Request.RunId);
        try
        {
            byte[] bytes;
            try { bytes = await File.ReadAllBytesAsync(receiptPath, token).ConfigureAwait(false); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            var receipt = JsonSerializer.Deserialize<CpuRecoveryReviewReceipt>(bytes, Options) ?? throw new JsonException("恢复复核收据为空。");
            var source = await ReviewSourceAsync(original, receipt.Request.CheckId, token).ConfigureAwait(false);
            if (receipt.FormatVersion != 1 || receipt.Request != source) throw new JsonException("恢复复核收据与原件不一致。");
            string directory = ReviewAttemptDirectory(receipt.Request.CheckId);
            string requestPath = CheckPath(Path.Combine(directory, "request.json"));
            string attemptPath = CheckPath(Path.Combine(directory, "result.json"));
            var request = JsonSerializer.Deserialize<CpuRecoveryReviewRequest>(await File.ReadAllBytesAsync(requestPath, token).ConfigureAwait(false), Options);
            var attempt = JsonSerializer.Deserialize<CpuRecoveryReviewAttempt>(await File.ReadAllBytesAsync(attemptPath, token).ConfigureAwait(false), Options);
            if (request != source || attempt is null || attempt.Request != source || !CpuRecoveryReview.Passed(attempt)
                || receipt.ReviewedUtc != attempt.EndedUtc || receipt.RequestSha256 != await HashAsync(requestPath, token).ConfigureAwait(false)
                || receipt.AttemptSha256 != await HashAsync(attemptPath, token).ConfigureAwait(false))
                throw new JsonException("恢复复核尝试结果无法核实。");
            return receipt;
        }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private string ReviewAttemptDirectory(Guid checkId) => CheckPath(Path.Combine(_directory, "recovery-attempts", checkId.ToString("D")));
    private string ReviewReceiptPath(Guid runId) => CheckPath(Path.Combine(_directory, "recovery", $"{runId:D}.json"));
    private static async Task<string> HashAsync(string path, CancellationToken token) => Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path, token).ConfigureAwait(false)));
    internal static string CheckPath(string path)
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
