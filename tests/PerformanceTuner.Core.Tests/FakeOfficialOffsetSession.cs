using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

// Fixture-only official boundary; no local device/profile mapping or official process access.
internal sealed class FakeOfficialOffsetSession : IOfficialOffsetSession
{
    public OfficialOffsetSnapshot Current = OfficialOffsetTests.Snapshot();
    public int Writes;
    public TaskCompletionSource? SaveEntered, SaveRelease;
    private long _sequence;
    public event Action<OfficialOffsetChange>? Changed;

    public Task<HardwareResult<OfficialOffsetSnapshot>> ReadAsync(OperatingMode mode, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var guard = OfficialOffsetGuard.Validate(Current, mode);
        return Task.FromResult(guard.IsEligible
            ? new HardwareResult<OfficialOffsetSnapshot>(ControlStatus.Success, Current)
            : new HardwareResult<OfficialOffsetSnapshot>(ControlStatus.Unavailable, Reason: guard.Reason));
    }

    public async Task<OfficialOffsetWriteResult> SaveAsync(OfficialOffsetWrite request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        SaveEntered?.TrySetResult();
        if (SaveRelease is not null) await SaveRelease.Task.WaitAsync(token);
        if (request.OperationId == Guid.Empty)
            return new OfficialOffsetWriteResult(ControlStatus.Failed,
                OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null, "fixture missing operation ID");
        var expected = request.Expected;
        var scope = Current.Evidence?.Mode ?? OperatingMode.Office;
        if (!OfficialOffsetGuard.Validate(Current, scope).IsEligible
            || !OfficialOffsetGuard.Validate(expected, scope).IsEligible
            || expected.SessionId != Current.SessionId || expected.StateToken != Current.StateToken
            || expected.Evidence != Current.Evidence)
            return new OfficialOffsetWriteResult(ControlStatus.Conflict,
                OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null, "fixture current session/token/scope conflict");
        if (request.CoreOffsetMHz < Current.MinimumMHz!.Value || request.CoreOffsetMHz > Current.MaximumMHz!.Value)
            return new OfficialOffsetWriteResult(ControlStatus.Failed,
                OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null, "fixture offset outside confirmed range");
        var evidence = Current.Evidence!;
        var active = Current.ActualMode == evidence.Mode;
        Writes++;
        Current = Current with
        {
            Evidence = new(evidence.Mode, evidence.ProfileId, evidence.SourceId, evidence.ProtocolRevision, request.CoreOffsetMHz),
            StateToken = $"fixture-state-after-{++_sequence}"
        };
        Changed?.Invoke(new(evidence.Mode, Current.SessionId, _sequence,
            active ? OffsetChangeImpact.ActiveStateChanged : OffsetChangeImpact.NonActiveSavedOnly));
        return new OfficialOffsetWriteResult(ControlStatus.Success, OffsetConfirmation.Confirmed,
            active ? OffsetConfirmation.Confirmed : OffsetConfirmation.NotApplicable, Current, null);
    }

    public void Raise(OfficialOffsetChange change) => Changed?.Invoke(change);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}