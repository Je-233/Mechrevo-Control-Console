using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using PerformanceTuner.Core;

namespace PerformanceTuner.App;

internal sealed partial class CpuGpuMeasurementRunner
{
    private readonly Func<CpuRecoveryReviewRequest, CancellationToken, Task>? _reviewCpu;
    public bool CanReviewRecovery => _reviewCpu is not null;
    public async Task<CpuRecoveryReviewResult> ReviewRecoveryAsync(Guid runId, CancellationToken token)
    {
        Guid checkId = Guid.NewGuid();
        string? attemptDirectory = null;
        try
        {
            attemptDirectory = Directory.CreateDirectory(ReviewAttemptDirectory(checkId)).FullName;
            token.ThrowIfCancellationRequested();
            if (_reviewCpu is null) throw new InvalidOperationException("恢复复核未接入。");
            var original = await ReadOriginalAsync(runId).ConfigureAwait(false);
            var frozen = await ReviewSourceAsync(original, checkId, token).ConfigureAwait(false);
            string previousReceipt = ReviewReceiptPath(runId);
            if (File.Exists(previousReceipt)) File.Move(previousReceipt, CheckPath(Path.Combine(attemptDirectory, "previous-receipt.json")));
            string requestPath = CheckPath(Path.Combine(attemptDirectory, "request.json"));
            await WriteNewAsync(requestPath, frozen).ConfigureAwait(false);
            string requestHash = await HashAsync(requestPath, token).ConfigureAwait(false);
            try { await _reviewCpu(frozen, token).ConfigureAwait(false); }
            catch (Win32Exception error) when (error.NativeErrorCode == 1223)
            {
                throw new OperationCanceledException("用户已取消管理员权限确认，未启动只读复核助手。", error);
            }
            string attemptPath = CheckPath(Path.Combine(attemptDirectory, "result.json"));
            var attempt = JsonSerializer.Deserialize<CpuRecoveryReviewAttempt>(await File.ReadAllBytesAsync(attemptPath).ConfigureAwait(false), Options)
                ?? throw new JsonException("缺少只读助手结果。");
            token.ThrowIfCancellationRequested();
            if (attempt.Request != frozen || !CpuRecoveryReview.Passed(attempt))
                throw new InvalidOperationException(attempt.Error ?? "只读复核没有确认原功耗。");
            var current = await ReviewSourceAsync(await ReadOriginalAsync(runId).ConfigureAwait(false), checkId, token).ConfigureAwait(false);
            if (current != frozen || requestHash != await HashAsync(requestPath, token).ConfigureAwait(false))
                throw new IOException("复核期间原记录或请求已改变，未采纳新证据。");
            var receipt = new CpuRecoveryReviewReceipt(1, frozen, requestHash, await HashAsync(attemptPath, token).ConfigureAwait(false), attempt.EndedUtc);
            string receiptPath = ReviewReceiptPath(runId);
            Directory.CreateDirectory(Path.GetDirectoryName(receiptPath)!);
            string pending = CheckPath(Path.Combine(attemptDirectory, "receipt.pending"));
            await WriteNewAsync(pending, receipt).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            File.Move(pending, receiptPath, overwrite: true);
            return new(runId, checkId, true, false, null, receiptPath);
        }
        catch (Exception error)
        {
            string message = error.Message;
            bool cancelled = token.IsCancellationRequested || error is OperationCanceledException;
            if (attemptDirectory is null) message = $"无法保存复核失败记录：{message}";
            else
            {
                try { await WriteNewAsync(CheckPath(Path.Combine(attemptDirectory, "completion.json")), new CpuRecoveryReviewResult(runId, checkId, false, cancelled, message, null)).ConfigureAwait(false); }
                catch (Exception saveError) when (saveError is IOException or UnauthorizedAccessException or JsonException) { message += $"；复核失败记录保存失败：{saveError.Message}"; }
            }
            return new(runId, checkId, false, cancelled, message, null);
        }
    }

    private async Task<CpuRecoveryReviewRequest> ReviewSourceAsync(CpuGpuRunResult original, Guid checkId, CancellationToken token)
    {
        if (original.Status is not ("failed" or "cancelled") || !original.RecoveryBlocked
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
    private static async Task WriteNewAsync<T>(string path, T value)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(file, value, Options).ConfigureAwait(false);
        file.Flush(true);
    }
}
