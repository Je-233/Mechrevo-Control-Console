using System.Text.Json.Serialization;

namespace PerformanceTuner.Core;

// Report provenance is not a live session/token authorization to write.
public sealed record OfficialOffsetEvidence
{
    public OperatingMode Mode { get; }
    public string ProfileId { get; }
    public string SourceId { get; }
    public string ProtocolRevision { get; }
    public int CoreOffsetMHz { get; }

    [JsonConstructor]
    public OfficialOffsetEvidence(OperatingMode mode, string profileId, string sourceId,
        string protocolRevision, int coreOffsetMHz)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        if (new[] { profileId, sourceId, protocolRevision }.Any(value => string.IsNullOrWhiteSpace(value)
            || value.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Official offset provenance requires a known profile, source and protocol revision.");
        Mode = mode;
        ProfileId = profileId;
        SourceId = sourceId;
        ProtocolRevision = protocolRevision;
        CoreOffsetMHz = coreOffsetMHz;
    }
}

public sealed record OfficialOffsetSnapshot(OfficialOffsetEvidence? Evidence, OperatingMode? ActualMode,
    string? SessionId, string? StateToken, int? MinimumMHz, int? MaximumMHz,
    bool IsFresh, bool ConcurrencyVerified);
public enum OffsetChangeImpact { NonActiveSavedOnly, ActiveStateChanged, Unknown }
public sealed record OfficialOffsetChange(OperatingMode? Mode, string? SessionId, long Sequence, OffsetChangeImpact Impact);
public sealed record OfficialOffsetWrite(Guid OperationId, OfficialOffsetSnapshot Expected, int CoreOffsetMHz);
public enum OffsetConfirmation { Unknown, Confirmed, NotApplicable }

public sealed record OfficialOffsetWriteResult
{
    public ControlStatus Status { get; }
    public OffsetConfirmation Saved { get; }
    public OffsetConfirmation Applied { get; }
    public OfficialOffsetSnapshot? Readback { get; }
    public string? Reason { get; }

    [JsonConstructor]
    public OfficialOffsetWriteResult(ControlStatus status, OffsetConfirmation saved, OffsetConfirmation applied,
        OfficialOffsetSnapshot? readback, string? reason = null)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (!Enum.IsDefined(saved) || saved == OffsetConfirmation.NotApplicable)
            throw new ArgumentOutOfRangeException(nameof(saved));
        if (!Enum.IsDefined(applied)) throw new ArgumentOutOfRangeException(nameof(applied));
        if (status == ControlStatus.Success
            && (saved != OffsetConfirmation.Confirmed || !string.IsNullOrWhiteSpace(reason)))
            throw new ArgumentException("Success requires confirmed saving without a contradictory reason.");
        if (status == ControlStatus.Success || applied == OffsetConfirmation.NotApplicable)
        {
            if (readback is null || readback.Evidence is null
                || !OfficialOffsetGuard.Validate(readback, readback.Evidence.Mode).IsEligible)
                throw new ArgumentException("Save/application confirmation requires trusted current readback.", nameof(readback));
            var active = readback.ActualMode == readback.Evidence.Mode;
            if (applied == OffsetConfirmation.NotApplicable && active
                || status == ControlStatus.Success
                    && applied != (active ? OffsetConfirmation.Confirmed : OffsetConfirmation.NotApplicable))
                throw new ArgumentException("Application confirmation does not match the confirmed active mode.", nameof(applied));
        }
        Status = status;
        Saved = saved;
        Applied = applied;
        Readback = readback;
        Reason = reason;
    }
}

public interface IOfficialOffsetSession : IAsyncDisposable
{
    event Action<OfficialOffsetChange>? Changed;
    Task<HardwareResult<OfficialOffsetSnapshot>> ReadAsync(OperatingMode mode, CancellationToken token);
    // A real boundary must atomically check Expected and confirm saving/application; otherwise stay unavailable.
    Task<OfficialOffsetWriteResult> SaveAsync(OfficialOffsetWrite request, CancellationToken token);
}

public sealed class UnavailableOfficialOffsetSession : IOfficialOffsetSession
{
    public event Action<OfficialOffsetChange>? Changed { add { } remove { } }
    public Task<HardwareResult<OfficialOffsetSnapshot>> ReadAsync(OperatingMode mode, CancellationToken token) =>
        Task.FromResult(new HardwareResult<OfficialOffsetSnapshot>(ControlStatus.Unavailable,
            Reason: "Verified official offset protocol and profile mapping are unavailable."));
    public Task<OfficialOffsetWriteResult> SaveAsync(OfficialOffsetWrite request, CancellationToken token) =>
        Task.FromResult(new OfficialOffsetWriteResult(ControlStatus.Unavailable,
            OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null,
            "Verified official offset saving/application protocol is unavailable."));
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public static class OfficialOffsetGuard
{
    public static EligibilityResult Validate(OfficialOffsetSnapshot? snapshot, OperatingMode mode)
    {
        if (!Enum.IsDefined(mode) || snapshot?.Evidence is null)
            return new(false, "Official offset provenance or requested mode is unknown.");
        if (snapshot.Evidence.Mode != mode)
            return new(false, "Official offset provenance belongs to a different mode.");
        if (snapshot.ActualMode is not OperatingMode actual || !Enum.IsDefined(actual))
            return new(false, "The confirmed actual mode is unknown.");
        if (!snapshot.IsFresh || !snapshot.ConcurrencyVerified
            || new[] { snapshot.SessionId, snapshot.StateToken }.Any(value => string.IsNullOrWhiteSpace(value)
                || value.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase)))
            return new(false, "Fresh official session/token and atomic expected-state support are required.");
        if (snapshot.MinimumMHz is not int minimum || snapshot.MaximumMHz is not int maximum
            || minimum > maximum || snapshot.Evidence.CoreOffsetMHz < minimum || snapshot.Evidence.CoreOffsetMHz > maximum)
            return new(false, "The confirmed MHz range is missing or does not contain the offset.");
        return new(true);
    }

    public static EligibilityResult Matches(RunReport? report, OfficialOffsetSnapshot? current)
    {
        if (report is null || report.FormatVersion != RunReport.CurrentFormatVersion || report.Request.OfficialOffset is null)
            return new(false, "Only a current-format report with official offset provenance can match.");
        var validity = Validate(current, report.Request.Mode);
        if (!validity.IsEligible) return validity;
        return report.Request.OfficialOffset == current!.Evidence
            ? new(true) : new(false, "The official profile, source, protocol or offset differs from the report.");
    }
}
