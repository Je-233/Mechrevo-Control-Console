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
            var frozen = await _history.ReadReviewRequestAsync(runId, checkId, token).ConfigureAwait(false);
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
            var current = await _history.ReadReviewRequestAsync(runId, checkId, token).ConfigureAwait(false);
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
