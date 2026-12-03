namespace PerformanceTuner.Core;

public sealed class ModeApplicationCoordinator(IHardwareSession hardware, IRecoveryMonitor monitor, IPerformanceStore? store, IOfficialOffsetSession? officialOffsets = null,
    string? workspaceRoot = null)
{
    private sealed record Effective(OperatingMode Mode, Guid RunId);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _storeGate = new();
    private Task? _runUsingStore;
    private ModeSettings? _settings;
    private string? _exitBlockReason;
    private string? _historyBlockReason;
    private Effective? _effective;
    private int _suspensions, _stopped, _blocked;
    private long _generation;
    private readonly object _modeObservationGate = new();
    private OperatingMode? _observedMode;
    private readonly Dictionary<OperatingMode, long> _configurationGenerations = Enum.GetValues<OperatingMode>().ToDictionary(mode => mode, _ => 0L);
    private readonly Dictionary<OperatingMode, string> _officialSessions = new();
    private readonly HashSet<(OperatingMode Mode, string Session)> _retiredOfficialSessions = new();
    private readonly Dictionary<(OperatingMode Mode, string Session), long> _officialSequences = new();
    public bool IsBlocked => Volatile.Read(ref _blocked) != 0 || HistoryBlockReason is not null;
    public string? HistoryBlockReason => Volatile.Read(ref _historyBlockReason);
    public bool IsStopped => Volatile.Read(ref _stopped) != 0;
    public string? BlockReason { get; private set; }
    public string? ExitBlockReason => Volatile.Read(ref _exitBlockReason);
    public Guid? EffectiveRunId => IsStopped || IsBlocked ? null : Volatile.Read(ref _effective)?.RunId;
    public ModeSettings? Settings => Volatile.Read(ref _settings);
    public IPerformanceStore? CurrentStore => Volatile.Read(ref store);
    internal IPerformanceStore? CaptureStoreForRun(Task run)
    {
        lock (_storeGate)
        {
            RequireStoreIdle();
            Volatile.Write(ref _runUsingStore, run);
            return store;
        }
    }
    private void RequireStoreIdle()
    {
        if (Volatile.Read(ref _runUsingStore) is { IsCompleted: false })
            throw new InvalidOperationException("A run is using the performance store.");
    }
    public async Task ReplaceStoreAsync(IPerformanceStore? next, CancellationToken token)
    {
        RequireStoreIdle();
        await _gate.WaitAsync(token);
        try
        {
            lock (_storeGate)
            {
                RequireStoreIdle();
                Volatile.Write(ref _runUsingStore, null);
                Volatile.Write(ref store, next);
                Volatile.Write(ref _settings, null); Volatile.Write(ref _effective, null);
            }
        }
        finally { _gate.Release(); }
    }
    public event Action<OperatingMode?>? ModeObserved;
    public void Block(string reason)
    {
        Volatile.Write(ref _exitBlockReason, reason);
        BlockAutomaticApplication(reason);
    }
    private void BlockAutomaticApplication(string reason)
    {
        BlockReason = reason; Interlocked.Exchange(ref _blocked, 1); Volatile.Write(ref _effective, null);
    }
    public void ObserveOfficialOffsetChange(OfficialOffsetChange change)
    {
        lock (_modeObservationGate)
        {
            if (change.Mode is not OperatingMode mode || !Enum.IsDefined(mode)
                || string.IsNullOrWhiteSpace(change.SessionId) || !Enum.IsDefined(change.Impact))
            {
                Interlocked.Increment(ref _generation);
                return;
            }
            if (_retiredOfficialSessions.Contains((mode, change.SessionId))) return;
            if (_officialSessions.TryGetValue(mode, out var current) && current != change.SessionId)
            {
                _retiredOfficialSessions.Add((mode, current));
                _officialSessions[mode] = change.SessionId;
            }
            var key = (mode, change.SessionId);
            if (_officialSequences.TryGetValue(key, out var last) && change.Sequence <= last) return;
            _officialSequences[key] = change.Sequence;
            _configurationGenerations[mode]++;
        }
    }
    public async Task<ControlResult> InvalidateRecommendationForModeAsync(OperatingMode mode, string reason, CancellationToken token)
    {
        if (!Enum.IsDefined(mode)) return new(ControlStatus.Failed, "Unknown mode.");
        if (IsStopped) return new(ControlStatus.Unavailable, "Application is stopped.");
        lock (_modeObservationGate) _configurationGenerations[mode]++;
        try
        {
            await _gate.WaitAsync(token);
            try
            {
                if (IsStopped) return new(ControlStatus.Unavailable, "Application is stopped.");
                if (store is null) throw new ControlFailure(ControlStatus.Unavailable, reason);
                var settings = _settings ?? ControlGuard.Loaded(await store.LoadSettingsAsync(token));
                var expected = settings.Modes.Single(configuration => configuration.Mode == mode).EnabledRunId;
                var cleared = await store.ClearEnabledIntentAsync(mode, expected, token);
                var updated = ControlGuard.Loaded(cleared);
                if (updated.Modes.Single(configuration => configuration.Mode == mode).EnabledRunId is not null)
                    throw new ControlFailure(ControlStatus.Conflict, "The mode enabled intent was not cleared.");
                _settings = updated;
                if (_effective?.Mode == mode) _effective = null;
                return new(ControlStatus.Success, IntentDisabled: true);
            }
            finally { _gate.Release(); }
        }
        catch (Exception e)
        {
            Block($"{reason}: {e.Message}");
            return Failure(e);
        }
    }
    private long ConfigurationGeneration(OperatingMode mode)
    {
        lock (_modeObservationGate) return _configurationGenerations[mode];
    }
    private void CheckGeneration(long global, OperatingMode mode, long configuration)
    {
        if (global != Volatile.Read(ref _generation) || configuration != ConfigurationGeneration(mode) || IsBlocked)
            throw new ControlFailure(ControlStatus.Conflict, "Mode configuration or official offset changed during application; no control contention.");
    }
    private async Task CheckOfficialOffsetAsync(RunReport report, long global, long configuration, CancellationToken token)
    {
        CheckGeneration(global, report.Request.Mode, configuration);
        if (officialOffsets is null) throw new ControlFailure(ControlStatus.Unavailable, "Verified official offset session is unavailable.");
        var result = await officialOffsets.ReadAsync(report.Request.Mode, token);
        var snapshot = ControlGuard.Require(result);
        var match = OfficialOffsetGuard.Matches(report, snapshot);
        if (!match.IsEligible) throw new ControlFailure(ControlStatus.Conflict, match.Reason ?? "Current official offset differs from the report.");
        lock (_modeObservationGate)
        {
            if (global != Volatile.Read(ref _generation) || configuration != _configurationGenerations[report.Request.Mode])
                throw new ControlFailure(ControlStatus.Conflict, "Official offset changed while its current state was read.");
            var mode = report.Request.Mode;
            if (_officialSessions.TryGetValue(mode, out var previous) && previous != snapshot.SessionId)
            {
                _retiredOfficialSessions.Add((report.Request.Mode, previous));
                _officialSessions[mode] = snapshot.SessionId!;
                _configurationGenerations[mode]++;
                throw new ControlFailure(ControlStatus.Conflict, "Official offset session changed during application.");
            }
            _officialSessions[mode] = snapshot.SessionId!;
        }
        CheckGeneration(global, report.Request.Mode, configuration);
    }
    public Task<StoreResult> CheckRecoveryHistoryAsync(CancellationToken token) => CheckRecoveryHistoryAsync(CurrentStore, token);
    internal async Task<StoreResult> CheckRecoveryHistoryAsync(IPerformanceStore? snapshot, CancellationToken token)
    {
        var result = snapshot is null
            ? await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(workspaceRoot ?? JsonStore.AllowedWorkspaceRoot, token)
            : await snapshot.CheckRecoveryHistoryAsync(token);
        lock (_storeGate)
        {
            if (ReferenceEquals(snapshot, store) && result.Status != StorageStatus.Cancelled)
                Volatile.Write(ref _historyBlockReason, result.Status == StorageStatus.Success ? null
                    : result.Reason ?? $"旧测算的恢复记录无法确认：{result.Status}。");
        }
        return result;
    }

    public async Task<ControlResult> InitializeAsync(CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            await LoadAsync(token, initializing: true);
            return _settings is null ? new(ControlStatus.Unavailable, "尚无模式设置。") : new(ControlStatus.Success);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception e) { token.ThrowIfCancellationRequested(); Block(e.Message); return Failure(e); }
        finally { _gate.Release(); }
    }
    private async Task LoadAsync(CancellationToken t, bool initializing = false)
    {
        _settings = null;
        try
        {
            var source = ControlGuard.Source(store);
            var loaded = await store!.LoadSettingsAsync(t);
            if (initializing && loaded.Status == StorageStatus.NotFound)
            {
                t.ThrowIfCancellationRequested();
                _effective = null; return;
            }
            var settings = Read(loaded);
            foreach (var c in settings.Modes.Where(c => c.EnabledRunId.HasValue))
            {
                var report = Read(await store.LoadReportAsync(c.EnabledRunId!.Value, t));
                Validate(report, c.Mode, source);
                if (c.CoreOffsetMHz != report.Request.CoreOffsetMHz || !c.CpuPowerLimitsW.SequenceEqual(report.Request.CpuPowerLimitsW)
                    || !c.GpuLockedClocksMHz.SequenceEqual(report.Request.GpuLockedClocksMHz))
                    throw new ControlFailure(ControlStatus.Failed, "Enabled parameters differ from the saved report.");
                ValidateRecord(Read(await store.LoadRecoveryAsync(c.EnabledRunId.Value, t)), report, true);
            }
            if (initializing) t.ThrowIfCancellationRequested();
            _settings = settings;
            if (_effective is { } effective && settings.Modes.Single(c => c.Mode == effective.Mode).EnabledRunId != effective.RunId)
                _effective = null;
        }
        catch { _effective = null; throw; }

        T Read<T>(StoreResult<T> result) where T : class => initializing && result.Status == StorageStatus.Cancelled
            ? throw new OperationCanceledException(result.Reason, t) : ControlGuard.Loaded(result);
    }
    public async Task SuspendAsync(CancellationToken token)
    {
        Interlocked.Increment(ref _suspensions);
        try { await _gate.WaitAsync(token); _effective = null; _gate.Release(); }
        catch { ReleaseSuspension(); throw; }
    }
    public Task ResumeAsync(CancellationToken token) { token.ThrowIfCancellationRequested(); ReleaseSuspension(); return Task.CompletedTask; }
    private void ReleaseSuspension()
    {
        int count;
        do { count = Volatile.Read(ref _suspensions); if (count == 0) return; }
        while (Interlocked.CompareExchange(ref _suspensions, count - 1, count) != count);
    }
    public async Task StopAsync()
    {
        Interlocked.Exchange(ref _stopped, 1); Volatile.Write(ref _effective, null);
        await _gate.WaitAsync(); _gate.Release();
    }
    private bool Paused => IsStopped || IsBlocked || Volatile.Read(ref _suspensions) > 0;
    public async Task<ControlResult> EnableForModeAsync(OperatingMode mode, RunReport report, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            if (Paused) return new(ControlStatus.Unavailable, BlockReason ?? "Application is suspended or stopped.");
            await LoadAsync(token);
            var source = ControlGuard.Source(store); Validate(report, mode, source);
            var saved = ControlGuard.Loaded(await store!.LoadReportAsync(report.Request.RunId, token));
            if (!SameReport(saved, report)) return new(ControlStatus.Conflict, "The supplied report differs from the saved report.");
            var enabled = _settings!.Modes.Single(c => c.Mode == mode).EnabledRunId;
            if (enabled.HasValue && enabled != report.Request.RunId) return new(ControlStatus.Conflict, "Disable this mode's existing recommendation first.");
            return await ApplyAsync(mode, saved, enabled.HasValue, token);
        }
        catch (Exception e) { if (e is not OperationCanceledException) Block(e.Message); return Failure(e); }
        finally { _gate.Release(); }
    }
    public async Task<ControlResult> HandleModeChangedAsync(OperatingMode? mode, CancellationToken token)
    {
        long generation;
        lock (_modeObservationGate)
        {
            if (mode is null || !Enum.IsDefined(mode.Value) || _observedMode != mode)
                Interlocked.Increment(ref _generation);
            _observedMode = mode is not null && Enum.IsDefined(mode.Value) ? mode : null;
            generation = Volatile.Read(ref _generation);
        }
        ModeObserved?.Invoke(mode);
        if (mode is null || !Enum.IsDefined(mode.Value)) BlockAutomaticApplication("Unknown external mode; automatic application is locked.");
        await _gate.WaitAsync(token);
        try
        {
            if (generation != Volatile.Read(ref _generation)) return new(ControlStatus.Conflict, "Superseded mode event.");
            if (_effective?.Mode != mode) _effective = null;
            if (Paused) return new(ControlStatus.Unavailable, BlockReason ?? "Application is suspended or stopped.");
            await LoadAsync(token);
            var id = _settings!.Modes.Single(c => c.Mode == mode).EnabledRunId;
            if (!id.HasValue) return new(ControlStatus.Success);
            var report = ControlGuard.Loaded(await store!.LoadReportAsync(id.Value, token));
            return await ApplyAsync(mode!.Value, report, true, token);
        }
        catch (Exception e) { Block(e.Message); return Failure(e); }
        finally { _gate.Release(); }
    }
    private async Task<ControlResult> ApplyAsync(OperatingMode mode, RunReport report, bool alreadyEnabled, CancellationToken t)
    {
        var history = await CheckRecoveryHistoryAsync(t);
        if (history.Status != StorageStatus.Success) return new(history.Status == StorageStatus.Cancelled ? ControlStatus.Cancelled : ControlStatus.Unavailable, history.Reason);
        var generation = Volatile.Read(ref _generation);
        var configuration = ConfigurationGeneration(mode);
        var previousSettings = _settings;
        ControlSession? session = null; RecoveryRecord? record = null;
        try
        {
            var source = ControlGuard.Source(store); Validate(report, mode, source);
            await CheckOfficialOffsetAsync(report, generation, configuration, t);
            await ControlGuard.CheckAsync(hardware, monitor, source, report.Request, t);
            session = await ControlSession.OpenAsync(hardware, monitor, mode, t);
            await CheckOfficialOffsetAsync(report, generation, configuration, t);
            lock (_modeObservationGate)
            {
                CheckGeneration(generation, mode, configuration);
                _observedMode = mode;
            }
            record = ControlGuard.Loaded(await store!.LoadRecoveryAsync(report.Request.RunId, t));
            ValidateRecord(record, report, alreadyEnabled);
            CheckGeneration(generation, mode, configuration);
            if (session.Original.OpaqueState != record.OriginalState && session.Original.OpaqueState != record.AppliedState)
                throw new ControlFailure(ControlStatus.Conflict, "Original state is frozen; current state was externally changed.");
            if (alreadyEnabled && session.Original.OpaqueState == record.AppliedState)
            {
                await session.ReadAsync(t);
                CheckGeneration(generation, mode, configuration);
                await CheckOfficialOffsetAsync(report, generation, configuration, t);
            }
            else
            {
                ControlGuard.Saved(await store.SaveRecoveryAsync(new(1, record.RunId, mode, source.Identity,
                    record.OriginalState, record.AppliedState, new(RecoveryStatus.NotAttempted)), t));
                CheckGeneration(generation, mode, configuration);
                await CheckOfficialOffsetAsync(report, generation, configuration, t);
                await session.WriteAsync(report.Request, report.CpuRecommendation!.Setpoint, checked((int)report.GpuRecommendation!.Setpoint), t);
                await CheckOfficialOffsetAsync(report, generation, configuration, t);
                CheckGeneration(generation, mode, configuration);
                record = new(1, record.RunId, mode, source.Identity, record.OriginalState, session.Current!.OpaqueState, new(RecoveryStatus.NotAttempted));
                ControlGuard.Saved(await store.SaveRecoveryAsync(record, t));
            }
            CheckGeneration(generation, mode, configuration); t.ThrowIfCancellationRequested();
            await CheckOfficialOffsetAsync(report, generation, configuration, t);
            if (!alreadyEnabled)
            {
                var next = _settings!.WithMode(new(mode, report.Request.CpuPowerLimitsW, report.Request.GpuLockedClocksMHz,
                    report.Request.CoreOffsetMHz, report.Request.RunId));
                ControlGuard.Saved(await store!.SaveSettingsAsync(next, t)); _settings = next;
            }
            CheckGeneration(generation, mode, configuration); t.ThrowIfCancellationRequested();
            await CheckOfficialOffsetAsync(report, generation, configuration, t);
            await session.CloseAsync(); session = null; CheckGeneration(generation, mode, configuration);
            // Stop can be requested while an in-flight application is draining; never claim effective after stop.
            _effective = IsStopped || IsBlocked ? null : new(mode, report.Request.RunId); return new(ControlStatus.Success);
        }
        catch (Exception e)
        {
            if (session is null && record is null && e is ControlFailure { Status: ControlStatus.Conflict }) return Failure(e);
            _effective = null; _settings = previousSettings;
            var recovery = new RecoveryResult(RecoveryStatus.Conflict, "The current official offset is not confirmed; restoration is blocked.");
            if (generation == Volatile.Read(ref _generation) && configuration == ConfigurationGeneration(mode))
            {
                if (session is null) recovery = new(RecoveryStatus.NotAttempted);
                else
                {
                    using var verification = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    try
                    {
                        await CheckOfficialOffsetAsync(report, generation, configuration, verification.Token);
                        Task<RecoveryResult> restore;
                        lock (_modeObservationGate)
                        {
                            CheckGeneration(generation, mode, configuration);
                            restore = session.RestoreAsync();
                        }
                        recovery = await restore;
                    }
                    catch { }
                }
            }
            recovery = ControlGuard.NormalizeRecovery(recovery);
            if (record is not null)
            {
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try
                {
                    ControlGuard.Saved(await store!.SaveRecoveryAsync(new(1, record.RunId, mode, record.Identity,
                        record.OriginalState, session?.Current?.OpaqueState ?? record.AppliedState,
                        new(recovery.Status, $"Application failed: {e.Message}; cleanup: {recovery.Status} {recovery.Reason}")), cleanup.Token));
                }
                catch (Exception persistence) { Block(persistence.Message); }
            }
            Block(e.Message); return Failure(e);
        }
        finally
        {
            if (session is not null) try { await session.CloseAsync(); } catch (Exception e) { Block(e.Message); }
        }
    }
    public async Task<ControlResult> DisableForModeAsync(OperatingMode mode, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        ControlSession? session = null; RecoveryRecord? record = null;
        var generation = Volatile.Read(ref _generation);
        var intentDisabled = false; var restorationAttempted = false;
        var recovery = new RecoveryResult(RecoveryStatus.NotAttempted);
        try
        {
            await LoadAsync(token); var source = ControlGuard.Source(store);
            var config = _settings!.Modes.Single(c => c.Mode == mode);
            if (!config.EnabledRunId.HasValue) return new(ControlStatus.Success, IntentDisabled: true, Recovery: recovery);
            var report = ControlGuard.Loaded(await store!.LoadReportAsync(config.EnabledRunId.Value, token)); Validate(report, mode, source);
            record = ControlGuard.Loaded(await store.LoadRecoveryAsync(config.EnabledRunId.Value, token)); ValidateRecord(record, report, true);
            var next = _settings.WithMode(new(mode, config.CpuPowerLimitsW, config.GpuLockedClocksMHz, config.CoreOffsetMHz));
            ControlGuard.Saved(await store.SaveSettingsAsync(next, token)); _settings = next; intentDisabled = true;
            if (_effective?.Mode == mode) _effective = null;
            if (Paused) return new(ControlStatus.Unavailable, BlockReason ?? "Intent disabled; recovery is suspended or stopped.",
                IntentDisabled: true, Recovery: new(RecoveryStatus.Unavailable, "Intent disabled; no hardware recovery while suspended, stopped or locked."));
            await ControlGuard.CheckAsync(hardware, monitor, source, report.Request, token);
            session = await ControlSession.OpenAsync(hardware, monitor, mode, token);
            if (session.Original.OpaqueState != record.AppliedState)
                throw new ControlFailure(ControlStatus.Conflict, "External modifications must not be overwritten by disable.");
            CheckGeneration(generation); restorationAttempted = true;
            recovery = ControlGuard.NormalizeRecovery(await session.RestoreAsync(new(mode, record.OriginalState!)));
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            ControlGuard.Saved(await store.SaveRecoveryAsync(new(1, record.RunId, mode, record.Identity, record.OriginalState, record.AppliedState, recovery), cleanup.Token));
            if (!ControlGuard.IsCleanRecovery(recovery))
                throw new ControlFailure(recovery.Status == RecoveryStatus.Conflict ? ControlStatus.Conflict : ControlStatus.Failed, recovery.Reason ?? "Disable recovery failed.");
            await session.CloseAsync(); session = null;
            return new(ControlStatus.Success, IntentDisabled: true, Recovery: recovery);
        }
        catch (Exception e)
        {
            Block(e.Message);
            if (intentDisabled && !restorationAttempted)
                recovery = new(e is ControlFailure { Status: ControlStatus.Conflict } ? RecoveryStatus.Conflict
                    : e is ControlFailure { Status: ControlStatus.Unavailable } ? RecoveryStatus.Unavailable
                    : e is OperationCanceledException ? RecoveryStatus.NotAttempted : RecoveryStatus.Failed, e.Message);
            if (restorationAttempted && record is not null)
            {
                if (ControlGuard.IsCleanRecovery(recovery)) recovery = new(RecoveryStatus.Failed, e.Message);
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try { ControlGuard.Saved(await store!.SaveRecoveryAsync(new(1, record.RunId, mode, record.Identity, record.OriginalState, record.AppliedState, recovery), cleanup.Token)); }
                catch (Exception persistence) { Block($"{e.Message}; recovery record: {persistence.Message}"); }
            }
            var failure = Failure(e);
            return new(failure.Status, failure.Reason, intentDisabled, recovery);
        }
        finally { if (session is not null) try { await session.CloseAsync(); } catch (Exception e) { Block(e.Message); } _gate.Release(); }
    }
    private void CheckGeneration(long value)
    {
        if (value != Volatile.Read(ref _generation) || IsBlocked) throw new ControlFailure(ControlStatus.Conflict, "Mode changed during application; no control contention.");
    }
    private static void Validate(RunReport report, OperatingMode mode, TrustedSource source)
    {
        var r = RecommendationEligibility.Validate(report, mode, source.Identity, source.Versions, source.Revision);
        if (!r.IsEligible) throw new ControlFailure(ControlStatus.Unavailable, r.Reason ?? "Ineligible report.");
    }
    private static void ValidateRecord(RecoveryRecord r, RunReport report, bool enabled)
    {
        if (!string.IsNullOrWhiteSpace(r.ReportInvalidReason)) throw new ControlFailure(ControlStatus.Unavailable, r.ReportInvalidReason);
        if (r.RunId != report.Request.RunId || r.Mode != report.Request.Mode || r.Identity != report.Identity
            || string.IsNullOrWhiteSpace(r.OriginalState) || (enabled && string.IsNullOrWhiteSpace(r.AppliedState))
            || r.Result.Status is RecoveryStatus.Unavailable or RecoveryStatus.Conflict or RecoveryStatus.Failed || !string.IsNullOrWhiteSpace(r.Result.Reason))
            throw new ControlFailure(ControlStatus.Failed, "Recovery evidence is missing, mismatched or blocked.");
    }
    private static bool SameReport(RunReport a, RunReport b) => a.FormatVersion == b.FormatVersion && a.Identity == b.Identity
        && a.Request.RunId == b.Request.RunId && a.Request.Mode == b.Request.Mode && a.Request.CoreOffsetMHz == b.Request.CoreOffsetMHz
        && a.Request.OfficialOffset == b.Request.OfficialOffset
        && a.Request.CpuPowerLimitsW.SequenceEqual(b.Request.CpuPowerLimitsW) && a.Request.GpuLockedClocksMHz.SequenceEqual(b.Request.GpuLockedClocksMHz)
        && a.Measurements.SequenceEqual(b.Measurements) && a.Retests.SequenceEqual(b.Retests) && a.CpuRecommendation == b.CpuRecommendation
        && a.GpuRecommendation == b.GpuRecommendation && a.Status == b.Status && a.RetestStatus == b.RetestStatus
        && a.CombinationValidation == b.CombinationValidation && a.Recovery == b.Recovery && a.StatusReason == b.StatusReason && a.RetestReason == b.RetestReason;
    private static ControlResult Failure(Exception e) => new(e is OperationCanceledException ? ControlStatus.Cancelled : e is ControlFailure f ? f.Status : ControlStatus.Failed, e.Message);
}




