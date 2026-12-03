namespace PerformanceTuner.Core;

public sealed record CpuRecoveryReviewRequest(Guid RunId, Guid CheckId, string CombinedSha256,
    string CpuSha256, GamePlValues Baseline);

public sealed record CpuRecoveryReviewAttempt(CpuRecoveryReviewRequest Request, DateTimeOffset StartedUtc,
    DateTimeOffset? BeforeUtc, GamePlWindowState? Before, DateTimeOffset? FirmwareUtc, GamePlValues? Firmware,
    DateTimeOffset? AfterUtc, GamePlWindowState? After, DateTimeOffset EndedUtc, bool Cancelled, string? Error);

public sealed record CpuRecoveryReviewReceipt(int FormatVersion, CpuRecoveryReviewRequest Request,
    string RequestSha256, string AttemptSha256, DateTimeOffset ReviewedUtc);

public sealed record CpuRecoveryReviewResult(Guid RunId, Guid CheckId, bool Passed, bool Cancelled,
    string? Error, string? ReceiptPath);

public static class CpuRecoveryReview
{
    public static CpuRecoveryReviewAttempt Capture(CpuRecoveryReviewRequest request, Func<GamePlWindowState> readPage,
        Func<GamePlValues> readFirmware, CancellationToken token, TimeProvider? clock = null)
    {
        clock ??= TimeProvider.System;
        var started = clock.GetUtcNow();
        DateTimeOffset? beforeUtc = null, firmwareUtc = null, afterUtc = null;
        GamePlWindowState? before = null, after = null;
        GamePlValues? firmware = null;
        string? error = null;
        bool cancelled = false;
        try
        {
            token.ThrowIfCancellationRequested();
            before = readPage(); beforeUtc = clock.GetUtcNow();
            token.ThrowIfCancellationRequested();
            firmware = readFirmware(); firmwareUtc = clock.GetUtcNow();
            token.ThrowIfCancellationRequested();
            after = readPage(); afterUtc = clock.GetUtcNow();
            token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { cancelled = true; }
        catch (Exception failure) { error = failure.Message; }
        var attempt = new CpuRecoveryReviewAttempt(request, started, beforeUtc, before, firmwareUtc, firmware,
            afterUtc, after, clock.GetUtcNow(), cancelled, error);
        return error is null && !cancelled && !Passed(attempt)
            ? attempt with { Error = "Profile-1 两次页面、控件身份或固件原值不一致。" } : attempt;
    }

    public static bool Passed(CpuRecoveryReviewAttempt attempt) =>
        !attempt.Cancelled && attempt.Error is null && attempt.Request.RunId != Guid.Empty && attempt.Request.CheckId != Guid.Empty
        && attempt.Request.Baseline == new GamePlValues(80, 80, 165)
        && attempt.Before is { } before && !string.IsNullOrWhiteSpace(before.Id) && before == attempt.After
        && before.Values == attempt.Request.Baseline && attempt.Firmware == attempt.Request.Baseline
        && attempt.BeforeUtc >= attempt.StartedUtc && attempt.FirmwareUtc >= attempt.BeforeUtc
        && attempt.AfterUtc >= attempt.FirmwareUtc && attempt.EndedUtc >= attempt.AfterUtc;
}
