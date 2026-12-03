using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal sealed class MemoryPerformanceStore : IPerformanceStore
{
    private static readonly TrustedSource FixtureSource = new(TestData.Identity, TestData.Versions, "fixture-interface-v1");
    public TrustedSource? Source { get; set; } = FixtureSource;
    public ModeSettings Settings = ModeSettings.CreateDefault();
    public readonly Dictionary<Guid, RunReport> Reports = new();
    public readonly Dictionary<Guid, RecoveryRecord> Recovery = new();
    public StorageStatus LoadStatus = StorageStatus.Success;
    public bool FailSnapshot, FailReport, FailSettings;
    public int Saves;
    public Func<Task>? BeforeReportSave;
    public Func<Task>? AfterReportPublication;
    public Func<CancellationToken, Task>? BeforeRecoveryHistoryCheck;
    public async Task<StoreResult> CheckRecoveryHistoryAsync(CancellationToken t)
    {
        if (BeforeRecoveryHistoryCheck is { } beforeCheck) await beforeCheck(t);
        var pending = Recovery.Values.FirstOrDefault(r => !(r.Result.Status == RecoveryStatus.Restored && string.IsNullOrWhiteSpace(r.Result.Reason)) && !r.ConfirmedNoWrite
            && !(r.Result.Status == RecoveryStatus.NotAttempted && r.Result.Reason is null && r.AppliedState is not null
                && Settings.Modes.Any(m => m.Mode == r.Mode && m.EnabledRunId == r.RunId)));
        return pending is null ? new(StorageStatus.Success) : new(StorageStatus.Conflict, $"需核对测算 {pending.RunId} 的恢复记录。");
    }
    public Task<StoreResult<ModeSettings>> LoadSettingsAsync(CancellationToken t) => Task.FromResult(new StoreResult<ModeSettings>(LoadStatus, LoadStatus == StorageStatus.Success ? Settings : null));
    public Task<StoreResult<RunReport>> LoadReportAsync(Guid id, CancellationToken t) => Task.FromResult(Reports.TryGetValue(id, out var r) ? new StoreResult<RunReport>(StorageStatus.Success, r) : new(StorageStatus.NotFound));
    public Task<StoreResult<RecoveryRecord>> LoadRecoveryAsync(Guid id, CancellationToken t) => Task.FromResult(Recovery.TryGetValue(id, out var r) ? new StoreResult<RecoveryRecord>(StorageStatus.Success, r) : new(StorageStatus.NotFound));
    public Task<StoreResult> SaveSettingsAsync(ModeSettings s, CancellationToken t)
    {
        Saves++;
        if (FailSettings) return Task.FromResult(new StoreResult(StorageStatus.Failed, "settings failure"));
        Settings = s; return Task.FromResult(new StoreResult(StorageStatus.Success));
    }
    public async Task<StoreResult<ModeSettings>> ClearEnabledIntentAsync(OperatingMode mode, Guid? expectedRunId, CancellationToken t)
    {
        if (t.IsCancellationRequested) return new(StorageStatus.Cancelled);
        if (!Enum.IsDefined(mode) || expectedRunId == Guid.Empty)
            return new(StorageStatus.InvalidPath);
        if (Source != FixtureSource) return new(StorageStatus.SourceMismatch);
        if (LoadStatus != StorageStatus.Success) return new(LoadStatus);
        var current = Settings.Modes.Single(configuration => configuration.Mode == mode);
        if (current.EnabledRunId != expectedRunId)
            return new(StorageStatus.Conflict);
        if (current.EnabledRunId is null) return new(StorageStatus.Success, Settings);
        var updated = Settings.WithMode(new(mode, current.CpuPowerLimitsW, current.GpuLockedClocksMHz, current.CoreOffsetMHz));
        var saved = await SaveSettingsAsync(updated, t);
        return new(saved.Status, saved.Status == StorageStatus.Success ? updated : null, saved.Reason);
    }
    public async Task<StoreResult> SaveReportAsync(RunReport r, CancellationToken t)
    {
        Saves++;
        if (BeforeReportSave is not null) await BeforeReportSave();
        t.ThrowIfCancellationRequested();
        if (FailReport || Reports.ContainsKey(r.Request.RunId)) return new StoreResult(StorageStatus.Failed, "report failure");
        Reports.Add(r.Request.RunId, r);
        if (AfterReportPublication is not null) await AfterReportPublication();
        return new StoreResult(StorageStatus.Success);
    }
    public Task<StoreResult> SaveRecoveryAsync(RecoveryRecord r, CancellationToken t)
    {
        Saves++;
        if (FailSnapshot) return Task.FromResult(new StoreResult(StorageStatus.Failed, "recovery failure"));
        if (Recovery.TryGetValue(r.RunId, out var old) && old.OriginalState is not null && old.OriginalState != r.OriginalState)
            return Task.FromResult(new StoreResult(StorageStatus.Conflict));
        Recovery[r.RunId] = r; return Task.FromResult(new StoreResult(StorageStatus.Success));
    }
    public void Seed(RunReport r)
    {
        Reports[r.Request.RunId] = r;
        Recovery[r.Request.RunId] = new(1, r.Request.RunId, r.Request.Mode, r.Identity, FakeHardwareSession.Original(r.Request.Mode), null, new(RecoveryStatus.Restored));
    }
}

internal sealed class FakeHardwareSession : IHardwareSession
{
    public static string Original(OperatingMode m) => $"original-{m}";
    public HardwareSnapshot Current = new(OperatingMode.Office, Original(OperatingMode.Office));
    public double? CapturedCpuPowerLimitW = 72;
    public int? CapturedGpuLockedClockMHz = 1560;
    public readonly List<HardwareWriteRequest> IssuedWrites = new();
    public HardwareCapabilities Capabilities = new(TestData.Identity, TestData.Versions, "fixture-interface-v1", true, true, true, true, true);
    public bool RejectRequest, FailCapture, FailApply, BadReadbackAfterWrite, FailTelemetry, FailRestore;
    public bool BadReadback { get; set; }
    public bool RestoreTokenCancelled;
    public int Acquisitions, Writes, Restores, Releases, TelemetryReads, ReadsAtRestore, CapabilityReads;
    public RecoveryResult? ScriptedRestore;
    public MemoryPerformanceStore? Store;
    public TaskCompletionSource? ApplyEntered, ApplyRelease;
    public Action? AfterApplyWrite, BeforeRestore;
    public Func<OfficialOffsetEvidence?>? OfficialOffset { get; set; }
    private HardwareSnapshot? _owned;
    private OfficialOffsetEvidence? _appliedOfficialOffset;
    private IControlLease? _lease;
    public Task<HardwareResult<HardwareCapabilities>> GetCapabilitiesAsync(CancellationToken t) { CapabilityReads++; return Task.FromResult(new HardwareResult<HardwareCapabilities>(ControlStatus.Success, Capabilities)); }
    public Task<ControlResult> ValidateRequestAsync(ScanRequest r, CancellationToken t) => Task.FromResult(new ControlResult(RejectRequest ? ControlStatus.Unavailable : ControlStatus.Success));
    public Task<HardwareResult<IControlLease>> AcquireControlAsync(CancellationToken t)
    {
        Acquisitions++;
        if (_lease is not null) return Task.FromResult(new HardwareResult<IControlLease>(ControlStatus.Conflict));
        _lease = new ReleasingLease(this); return Task.FromResult(new HardwareResult<IControlLease>(ControlStatus.Success, _lease));
    }
    private sealed class ReleasingLease(FakeHardwareSession owner) : IControlLease
    {
        public ValueTask DisposeAsync() { owner._lease = null; owner.Releases++; return ValueTask.CompletedTask; }
    }
    public Task<HardwareResult<HardwareCapture>> CaptureAsync(IControlLease l, CancellationToken t)
    {
        _owned = Current;
        return Task.FromResult(FailCapture ? new HardwareResult<HardwareCapture>(ControlStatus.Unavailable) : new(ControlStatus.Success,
            new(Current, CapturedCpuPowerLimitW, CapturedGpuLockedClockMHz)));
    }
    public async Task<HardwareResult<HardwareSnapshot>> ApplyTemporaryAsync(IControlLease l, HardwareWriteRequest r, CancellationToken t)
    {
        TestAssert.True(Store is null || Store.Recovery.ContainsKey(r.Scan.RunId));
        if (Current != r.ExpectedState || Current.Mode != r.Scan.Mode || OfficialOffset is not null && OfficialOffset() != r.Scan.OfficialOffset) return new(ControlStatus.Conflict, Reason: "external state");
        ApplyEntered?.TrySetResult();
        try
        {
            if (ApplyRelease is not null) await ApplyRelease.Task.WaitAsync(t);
            t.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (t.IsCancellationRequested)
        {
            return new(ControlStatus.Cancelled, r.ExpectedState, "Cancelled before issuing the write.");
        }
        if (Current != r.ExpectedState || Current.Mode != r.Scan.Mode || OfficialOffset is not null && OfficialOffset() != r.Scan.OfficialOffset) return new(ControlStatus.Conflict, Reason: "external state while apply was paused");
        if (FailApply) return new(ControlStatus.Failed, Reason: "ambiguous write");
        Writes++;
        IssuedWrites.Add(r);
        Current = new(r.Scan.Mode, $"applied-{r.Scan.Mode}-{r.CpuPowerLimitW}-{r.GpuLockedClockMHz}-{r.Scan.CoreOffsetMHz}");
        _owned = Current;
        _appliedOfficialOffset = r.Scan.OfficialOffset;
        AfterApplyWrite?.Invoke();
        return new(ControlStatus.Success, Current);
    }
    public Task<HardwareResult<HardwareTelemetry>> ReadTelemetryAsync(IControlLease l, CancellationToken t)
    {
        TelemetryReads++;
        return Task.FromResult(FailTelemetry ? new HardwareResult<HardwareTelemetry>(ControlStatus.Unavailable) : new(ControlStatus.Success,
            new(BadReadback || (BadReadbackAfterWrite && Writes > 0) ? new(Current.Mode, "wrong-readback") : Current, 10, 10, true, true)));
    }
    public Task<RecoveryResult> TryRestoreAsync(IControlLease l, HardwareSnapshot original, HardwareSnapshot? expected, CancellationToken t)
    {
        BeforeRestore?.Invoke();
        Restores++; ReadsAtRestore = TelemetryReads; RestoreTokenCancelled |= t.IsCancellationRequested;
        if (OfficialOffset is not null && OfficialOffset() != _appliedOfficialOffset)
            return Task.FromResult(new RecoveryResult(RecoveryStatus.Conflict, "official offset/profile changed"));
        if (ScriptedRestore is not null) return Task.FromResult(ScriptedRestore);
        if (FailRestore) return Task.FromResult(new RecoveryResult(RecoveryStatus.Failed, "restore failure"));
        if (expected is null || Current != expected || Current != _owned || Current.Mode != original.Mode)
            return Task.FromResult(new RecoveryResult(RecoveryStatus.Conflict, "external or uncertain state"));
        Current = original; _owned = original; return Task.FromResult(new RecoveryResult(RecoveryStatus.Restored));
    }
}

internal sealed class FakeRecoveryMonitor : IRecoveryMonitor
{
    public bool Available = true, Healthy = true;
    public Task<ControlResult> GetAvailabilityAsync(CancellationToken t) => Task.FromResult(new ControlResult(Available ? ControlStatus.Success : ControlStatus.Unavailable));
    public Task<HardwareResult<IRecoveryWatch>> ArmAsync(IControlLease l, HardwareSnapshot s, CancellationToken t) => Task.FromResult(new HardwareResult<IRecoveryWatch>(ControlStatus.Success, new Watch(this)));
    private sealed class Watch(FakeRecoveryMonitor owner) : IRecoveryWatch
    {
        public bool IsHealthy => owner.Healthy;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
