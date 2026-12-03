namespace PerformanceTuner.Core;

public enum ControlStatus { Success, Unavailable, Conflict, Failed, Cancelled }
public sealed record ControlResult(ControlStatus Status, string? Reason = null, bool IntentDisabled = false, RecoveryResult? Recovery = null);
public sealed record HardwareResult<T>(ControlStatus Status, T? Value = default, string? Reason = null);
public sealed record TrustedSource(ReportIdentity Identity, BenchmarkVersions Versions, string Revision);
public sealed record HardwareCapabilities(ReportIdentity? Identity, BenchmarkVersions Versions, string? Revision,
    bool ControlVerified, bool TelemetryVerified, bool RecoveryVerified, bool ModeMappingVerified, bool ConcurrencyVerified);
public sealed record HardwareSnapshot(OperatingMode? Mode, string OpaqueState);
// These are confirmed control settings from the snapshot, not measured package power or a live GPU clock.
public sealed record HardwareCapture(HardwareSnapshot State, double? CpuPowerLimitW, int? GpuLockedClockMHz);
public sealed record HardwareTelemetry(HardwareSnapshot State, double? CpuPowerW, double? GpuPowerW, bool IsFresh, bool IsSafe);
public sealed record HardwareWriteRequest(ScanRequest Scan, HardwareSnapshot ExpectedState, double CpuPowerLimitW, int GpuLockedClockMHz);
public sealed record BenchmarkRequest(ScanRequest Scan, BenchmarkKind Kind, double CpuPowerLimitW, int GpuLockedClockMHz, bool Combined);

public interface IControlLease : IAsyncDisposable { }
public interface IHardwareSession
{
    Task<HardwareResult<HardwareCapabilities>> GetCapabilitiesAsync(CancellationToken token);
    Task<ControlResult> ValidateRequestAsync(ScanRequest request, CancellationToken token);
    Task<HardwareResult<IControlLease>> AcquireControlAsync(CancellationToken token);
    Task<HardwareResult<HardwareCapture>> CaptureAsync(IControlLease lease, CancellationToken token);
    // Lease + expected state must be checked atomically with writing; success means both requested targets/offset were read back.
    // Only return Cancelled with request.ExpectedState if no write was issued; uncertain cancellations carry no state.
    Task<HardwareResult<HardwareSnapshot>> ApplyTemporaryAsync(IControlLease lease, HardwareWriteRequest request, CancellationToken token);
    Task<HardwareResult<HardwareTelemetry>> ReadTelemetryAsync(IControlLease lease, CancellationToken token);
    // Never switch modes or overwrite external/ambiguous state; null expected is not permission to write.
    Task<RecoveryResult> TryRestoreAsync(IControlLease lease, HardwareSnapshot original, HardwareSnapshot? expected, CancellationToken token);
}
public interface IBenchmarkRunner
{
    Task<HardwareResult<BenchmarkVersions>> GetAvailabilityAsync(CancellationToken token);
    // Returns a verified aggregate window tied to the request/control state, not a setpoint masquerading as actual telemetry.
    Task<HardwareResult<MeasurementPoint>> MeasureAsync(BenchmarkRequest request, CancellationToken token);
}
public interface IRecoveryWatch : IAsyncDisposable { bool IsHealthy { get; } }
public interface IRecoveryMonitor
{
    Task<ControlResult> GetAvailabilityAsync(CancellationToken token);
    Task<HardwareResult<IRecoveryWatch>> ArmAsync(IControlLease lease, HardwareSnapshot snapshot, CancellationToken token);
}
public interface IPerformanceStore
{
    TrustedSource? Source { get; }
    Task<StoreResult> CheckRecoveryHistoryAsync(CancellationToken token);
    Task<StoreResult<ModeSettings>> LoadSettingsAsync(CancellationToken token);
    Task<StoreResult> SaveSettingsAsync(ModeSettings settings, CancellationToken token);
    // The expected ID must match exactly, including null; the result does not authorize applying any remaining references.
    Task<StoreResult<ModeSettings>> ClearEnabledIntentAsync(OperatingMode mode, Guid? expectedRunId, CancellationToken token);
    Task<StoreResult<RunReport>> LoadReportAsync(Guid runId, CancellationToken token);
    Task<StoreResult> SaveReportAsync(RunReport report, CancellationToken token);
    Task<StoreResult<RecoveryRecord>> LoadRecoveryAsync(Guid runId, CancellationToken token);
    Task<StoreResult> SaveRecoveryAsync(RecoveryRecord record, CancellationToken token);
}

public sealed class JsonPerformanceStore : IPerformanceStore
{
    private readonly JsonStore _store;
    public TrustedSource Source { get; }
    public JsonPerformanceStore(string workspaceRoot, TrustedSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var problem = RecommendationEligibility.SourceProblem(source.Identity, source.Identity, source.Versions, source.Revision);
        if (problem is not null) throw new ArgumentException(problem, nameof(source));
        Source = source; _store = new(workspaceRoot, source.Identity, source.Versions, source.Revision);
    }
    public Task<StoreResult<ModeSettings>> LoadSettingsAsync(CancellationToken t) => _store.LoadSettingsAsync(t);
    public Task<StoreResult> CheckRecoveryHistoryAsync(CancellationToken t) => _store.CheckRecoveryHistoryAsync(t);
    public Task<StoreResult> SaveSettingsAsync(ModeSettings s, CancellationToken t) => _store.SaveSettingsAsync(s, t);
    public Task<StoreResult<ModeSettings>> ClearEnabledIntentAsync(OperatingMode mode, Guid? expectedRunId, CancellationToken t) =>
        _store.ClearEnabledIntentAsync(mode, expectedRunId, t);
    public Task<StoreResult<RunReport>> LoadReportAsync(Guid id, CancellationToken t) => _store.LoadReportAsync(id, t);
    public Task<StoreResult> SaveReportAsync(RunReport r, CancellationToken t) => _store.SaveReportAsync(r, t);
    public Task<StoreResult<RecoveryRecord>> LoadRecoveryAsync(Guid id, CancellationToken t) => _store.LoadRecoveryAsync(id, t);
    public Task<StoreResult> SaveRecoveryAsync(RecoveryRecord r, CancellationToken t) => _store.SaveRecoveryAsync(r, t);
}

public sealed class UnavailableHardwareSession : IHardwareSession
{
    private const string Reason = "Real mode mapping, control, telemetry, safety limits and conflict-safe recovery are unverified.";
    public Task<HardwareResult<HardwareCapabilities>> GetCapabilitiesAsync(CancellationToken t) => Task.FromResult(new HardwareResult<HardwareCapabilities>(ControlStatus.Unavailable, Reason: Reason));
    public Task<ControlResult> ValidateRequestAsync(ScanRequest r, CancellationToken t) => Task.FromResult(new ControlResult(ControlStatus.Unavailable, Reason));
    public Task<HardwareResult<IControlLease>> AcquireControlAsync(CancellationToken t) => Task.FromResult(new HardwareResult<IControlLease>(ControlStatus.Unavailable, Reason: Reason));
    public Task<HardwareResult<HardwareCapture>> CaptureAsync(IControlLease l, CancellationToken t) => Task.FromResult(new HardwareResult<HardwareCapture>(ControlStatus.Unavailable, Reason: Reason));
    public Task<HardwareResult<HardwareSnapshot>> ApplyTemporaryAsync(IControlLease l, HardwareWriteRequest r, CancellationToken t) => Task.FromResult(new HardwareResult<HardwareSnapshot>(ControlStatus.Unavailable, Reason: Reason));
    public Task<HardwareResult<HardwareTelemetry>> ReadTelemetryAsync(IControlLease l, CancellationToken t) => Task.FromResult(new HardwareResult<HardwareTelemetry>(ControlStatus.Unavailable, Reason: Reason));
    public Task<RecoveryResult> TryRestoreAsync(IControlLease l, HardwareSnapshot s, HardwareSnapshot? e, CancellationToken t) => Task.FromResult(new RecoveryResult(RecoveryStatus.Unavailable, Reason));
}
public sealed class UnavailableBenchmarkRunner : IBenchmarkRunner
{
    public Task<HardwareResult<BenchmarkVersions>> GetAvailabilityAsync(CancellationToken t) => Task.FromResult(new HardwareResult<BenchmarkVersions>(ControlStatus.Unavailable, Reason: "Verified workload/window policy is unavailable."));
    public Task<HardwareResult<MeasurementPoint>> MeasureAsync(BenchmarkRequest r, CancellationToken t) => Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Unavailable, Reason: "Production workload is not started."));
}
public sealed class UnavailableRecoveryMonitor : IRecoveryMonitor
{
    public Task<ControlResult> GetAvailabilityAsync(CancellationToken t) => Task.FromResult(new ControlResult(ControlStatus.Unavailable, "Independent recovery monitor is unimplemented."));
    public Task<HardwareResult<IRecoveryWatch>> ArmAsync(IControlLease l, HardwareSnapshot s, CancellationToken t) => Task.FromResult(new HardwareResult<IRecoveryWatch>(ControlStatus.Unavailable, Reason: "Independent recovery monitor is unimplemented."));
}

internal sealed class ControlFailure(ControlStatus status, string reason) : Exception(reason)
{
    internal ControlStatus Status { get; } = status;
}
internal static class ControlGuard
{
    internal static bool IsCleanRecovery(RecoveryResult result) =>
        result.Status == RecoveryStatus.Restored && string.IsNullOrWhiteSpace(result.Reason);
    internal static RecoveryResult NormalizeRecovery(RecoveryResult result) =>
        result.Status == RecoveryStatus.Restored && !IsCleanRecovery(result) ? new(RecoveryStatus.Failed, result.Reason) : result;
    internal static T Require<T>(HardwareResult<T> result) where T : class =>
        result.Status == ControlStatus.Success && result.Value is not null && string.IsNullOrWhiteSpace(result.Reason)
            ? result.Value : throw new ControlFailure(result.Status == ControlStatus.Success ? ControlStatus.Failed : result.Status, result.Reason ?? "Missing verified result.");
    internal static void Require(ControlResult result)
    {
        if (result.Status != ControlStatus.Success || !string.IsNullOrWhiteSpace(result.Reason))
            throw new ControlFailure(result.Status == ControlStatus.Success ? ControlStatus.Failed : result.Status, result.Reason ?? "Control unavailable.");
    }
    internal static void Saved(StoreResult result)
    {
        if (result.Status != StorageStatus.Success) throw new ControlFailure(ControlStatus.Failed, result.Reason ?? $"Storage: {result.Status}");
    }
    internal static T Loaded<T>(StoreResult<T> result) where T : class => result.Status == StorageStatus.Success && result.Value is not null
        ? result.Value : throw new ControlFailure(ControlStatus.Failed, result.Reason ?? $"Storage: {result.Status}");
    internal static TrustedSource Source(IPerformanceStore? store)
    {
        var s = store?.Source;
        if (s is null || RecommendationEligibility.SourceProblem(s.Identity, s.Identity, s.Versions, s.Revision) is not null)
            throw new ControlFailure(ControlStatus.Unavailable, "Trusted current source is unknown; persistence and real actions are disabled.");
        return s;
    }
    internal static async Task CheckAsync(IHardwareSession hardware, IRecoveryMonitor monitor, TrustedSource source, ScanRequest request, CancellationToken t)
    {
        if (request.OfficialOffset is null)
            throw new ControlFailure(ControlStatus.Unavailable, "Verified official offset provenance is missing; control is disabled.");
        var c = Require(await hardware.GetCapabilitiesAsync(t));
        if (!c.ControlVerified || !c.TelemetryVerified || !c.RecoveryVerified || !c.ModeMappingVerified || !c.ConcurrencyVerified
            || RecommendationEligibility.SourceProblem(c.Identity, source.Identity, source.Versions, source.Revision) is not null
            || c.Versions != source.Versions || c.Revision != source.Revision)
            throw new ControlFailure(ControlStatus.Unavailable, "Verified control/telemetry/mode/recovery/concurrency/source gates are missing.");
        Require(await hardware.ValidateRequestAsync(request, t)); Require(await monitor.GetAvailabilityAsync(t));
    }
}

internal sealed class ControlSession(IHardwareSession hardware, IControlLease lease, HardwareCapture capture, IRecoveryWatch watch)
{
    internal HardwareCapture Capture { get; } = capture;
    internal HardwareSnapshot Original => Capture.State;
    internal HardwareSnapshot? Current { get; private set; } = capture.State;
    internal bool WriteAttempted { get; private set; }
    private int _closed;
    internal static async Task<ControlSession> OpenAsync(IHardwareSession h, IRecoveryMonitor m, OperatingMode mode, CancellationToken t)
    {
        var l = ControlGuard.Require(await h.AcquireControlAsync(t));
        IRecoveryWatch? w = null;
        try
        {
            var capture = ControlGuard.Require(await h.CaptureAsync(l, t));
            var s = capture.State;
            if (s.Mode != mode || !Enum.IsDefined(mode) || string.IsNullOrWhiteSpace(s.OpaqueState))
                throw new ControlFailure(ControlStatus.Conflict, "Select the confirmed active mode in the official console first.");
            w = ControlGuard.Require(await m.ArmAsync(l, s, t));
            if (!w.IsHealthy) throw new ControlFailure(ControlStatus.Unavailable, "Recovery watch is unhealthy.");
            return new(h, l, capture, w);
        }
        catch { try { if (w is not null) await w.DisposeAsync(); } finally { await l.DisposeAsync(); } throw; }
    }
    internal async Task ReadAsync(CancellationToken t)
    {
        t.ThrowIfCancellationRequested();
        if (!watch.IsHealthy) throw new ControlFailure(ControlStatus.Unavailable, "Recovery monitor failed.");
        var r = ControlGuard.Require(await hardware.ReadTelemetryAsync(lease, t));
        if (Current is null || r.State != Current) throw new ControlFailure(ControlStatus.Conflict, "External mode/state changed or readback mismatched.");
        if (!r.IsFresh || !r.IsSafe || !Positive(r.CpuPowerW) || !Positive(r.GpuPowerW))
            throw new ControlFailure(ControlStatus.Failed, "Fresh, safe actual power telemetry is required.");
        t.ThrowIfCancellationRequested();
    }
    internal async Task WriteAsync(ScanRequest scan, double cpu, int gpu, CancellationToken t)
    {
        await ReadAsync(t); var expected = Current!;
        var previouslyAttempted = WriteAttempted;
        WriteAttempted = true; Current = null;
        var write = await hardware.ApplyTemporaryAsync(lease, new(scan, expected, cpu, gpu), t);
        if (write.Status == ControlStatus.Cancelled && write.Value == expected)
        {
            Current = expected; WriteAttempted = previouslyAttempted;
        }
        var applied = ControlGuard.Require(write);
        if (applied.Mode != scan.Mode || string.IsNullOrWhiteSpace(applied.OpaqueState)) throw new ControlFailure(ControlStatus.Conflict, "Applied state is unknown.");
        Current = applied; await ReadAsync(t);
    }
    internal async Task<RecoveryResult> RestoreAsync(HardwareSnapshot? target = null)
    {
        if (!WriteAttempted && target is null) return new(RecoveryStatus.NotAttempted);
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            if (!watch.IsHealthy) return new(RecoveryStatus.Unavailable, "Recovery monitor failed; no unguarded restore.");
            var r = ControlGuard.NormalizeRecovery(await hardware.TryRestoreAsync(lease, target ?? Original, Current, cleanup.Token));
            if (!ControlGuard.IsCleanRecovery(r)) return r;
            Current = target ?? Original; await ReadAsync(cleanup.Token); return r;
        }
        catch (Exception e) { return new(e is ControlFailure { Status: ControlStatus.Conflict } ? RecoveryStatus.Conflict : RecoveryStatus.Failed, e.Message); }
    }
    internal async Task CloseAsync() { if (Interlocked.Exchange(ref _closed, 1) != 0) return; try { await watch.DisposeAsync(); } finally { await lease.DisposeAsync(); } }
    private static bool Positive(double? n) => n is double v && double.IsFinite(v) && v > 0;
}
