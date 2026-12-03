namespace PerformanceTuner.Core;

public enum RunPhase { Idle, Checking, Snapshotting, CpuScan, GpuScan, CandidateRetest, CombinedValidation, Restoring, Completed, Stopped, Failed, RecoveryBlocked }

public sealed record RunProgress(Guid RunId, OperatingMode Mode, RunPhase Phase, int CompletedMeasurements,
    BenchmarkKind? Kind = null, double? Setpoint = null, MeasurementPoint? Measurement = null);

public sealed class RunController
{
    private readonly IHardwareSession _hardware;
    private readonly IBenchmarkRunner _runner;
    private readonly IRecoveryMonitor _monitor;
    private readonly ModeApplicationCoordinator _modes;
    private readonly OffsetSyncCoordinator? _offsets;
    private readonly IPerformanceStore? _fixedStore;
    private bool UseCurrentStore { get; init; }
    private readonly object _sync = new();
    private readonly HashSet<Guid> _started = new();
    private Task<RunReport>? _active;
    private CancellationTokenSource? _cancel;
    private ScanRequest? _request;
    private string? _externalReason;
    private bool _stopRequested, _modeConflict, _officialConflict;
    private string? _runOfficialSessionId;
    private int _phase;
    private RunProgress? _progress;
    public event Action<RunProgress>? ProgressChanged;
    public RunProgress? Progress => Volatile.Read(ref _progress);
    public RunPhase Phase => (RunPhase)Volatile.Read(ref _phase);
    public RunController(IHardwareSession hardware, IBenchmarkRunner runner, IRecoveryMonitor monitor,
        ModeApplicationCoordinator modes, IPerformanceStore? store, OffsetSyncCoordinator? offsets = null)
    {
        _hardware = hardware; _runner = runner; _monitor = monitor; _modes = modes; _fixedStore = store; _offsets = offsets;
        modes.ModeObserved += OnModeObserved;
        if (offsets is not null) offsets.OfficialChanged += NotifyOfficialOffsetChanged;
    }
    public static RunController ForCurrentStore(IHardwareSession hardware, IBenchmarkRunner runner, IRecoveryMonitor monitor,
        ModeApplicationCoordinator modes, OffsetSyncCoordinator? offsets) =>
        new(hardware, runner, monitor, modes, null, offsets) { UseCurrentStore = true };
    public Task<RunReport> StartAsync(ScanRequest request, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(request);
        TaskCompletionSource<RunReport> completion; CancellationTokenSource cancel; IPerformanceStore? store;
        lock (_sync)
        {
            if (_active is { IsCompleted: false } || _started.Contains(request.RunId))
                throw new InvalidOperationException("A run is active or this run ID has already started.");
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            cancel = CancellationTokenSource.CreateLinkedTokenSource(token);
            try { store = _modes.CaptureStoreForRun(completion.Task); }
            catch { cancel.Dispose(); throw; }
            if (!UseCurrentStore) store = _fixedStore;
            _started.Add(request.RunId);
            _progress = new(request.RunId, request.Mode, RunPhase.Idle, 0);
            _request = request; _externalReason = null; _stopRequested = false; _modeConflict = false;
            _officialConflict = false; _runOfficialSessionId = null;
            _cancel = cancel; _active = completion.Task;
        }
        _ = CompleteAsync();
        return completion.Task;

        async Task CompleteAsync()
        {
            try
            {
                RunReport report;
                using (cancel) report = await ExecuteAsync(request, store, cancel.Token);
                completion.SetResult(report);
            }
            catch (Exception e)
            {
                _modes.Block(e.Message); SetPhase(RunPhase.RecoveryBlocked);
                lock (_sync) { _request = null; _cancel = null; _runOfficialSessionId = null; }
                completion.SetException(e);
            }
        }
    }
    public async Task StopAsync()
    {
        Task<RunReport>? active; CancellationTokenSource? cancel;
        lock (_sync) { active = _active; cancel = _cancel; if (_request is not null) _stopRequested = true; }
        Cancel(cancel); if (active is not null) await active;
    }
    public Task NotifyPowerInterruptionAsync()
    {
        lock (_sync) { if (_request is not null) _externalReason = "Power/shutdown notification; run interrupted."; }
        _modes.Block("Power/shutdown notification; automatic application is locked.");
        return StopAsync();
    }
    private void OnModeObserved(OperatingMode? mode)
    {
        CancellationTokenSource? cancel = null;
        lock (_sync)
        {
            if (_request is not null && mode != _request.Mode)
            { _externalReason = "External mode changed or became unknown; no forced mode switch."; _modeConflict = true; cancel = _cancel; }
        }
        Cancel(cancel);
    }
    public void NotifyOfficialOffsetChanged(OfficialOffsetChange change)
    {
        CancellationTokenSource? cancel = null;
        lock (_sync)
        {
            if (_request is null) return;
            if (change.Impact == OffsetChangeImpact.NonActiveSavedOnly
                && change.Mode is OperatingMode mode && Enum.IsDefined(mode) && mode != _request.Mode
                && change.SessionId is not null && change.SessionId == _runOfficialSessionId) return;
            _officialConflict = true;
            _externalReason = "The official offset, profile or active state changed or became unknown; no old run state will be restored.";
            cancel = _cancel;
        }
        Cancel(cancel);
    }
    private static void Cancel(CancellationTokenSource? cancel)
    {
        try { cancel?.Cancel(); } catch (ObjectDisposedException) { }
    }
    private void PublishProgress(RunProgress progress)
    {
        Volatile.Write(ref _progress, progress);
        // UI notification failures must not interrupt hardware restoration.
        try { ProgressChanged?.Invoke(progress); } catch { }
    }
    private void SetPhase(RunPhase phase)
    {
        Volatile.Write(ref _phase, (int)phase);
        if (Progress is { } progress) PublishProgress(progress with { Phase = phase, Kind = null, Setpoint = null, Measurement = null });
    }
    private async Task<RunReport> ExecuteAsync(ScanRequest request, IPerformanceStore? store, CancellationToken t)
    {
        TrustedSource? source = null; ControlSession? session = null; IAsyncDisposable? offsetSuspension = null;
        var measurements = new List<MeasurementPoint>(); var retests = new List<MeasurementPoint>();
        MeasurementPoint? cpu = null, gpu = null;
        var combined = new CombinationValidation(VerificationStatus.NotRun, null, null);
        var recovery = new RecoveryResult(RecoveryStatus.NotAttempted);
        var status = RunStatus.Failed; string? reason = null; var suspended = false;
        var retestStatus = VerificationStatus.NotRun;
        try
        {
            SetPhase(RunPhase.Checking); t.ThrowIfCancellationRequested();
            if (_offsets is null) throw new ControlFailure(ControlStatus.Unavailable, "Official offset verification is unavailable; measurement is disabled.");
            offsetSuspension = await _offsets.SuspendForRunAsync(t);
            var trusted = ControlGuard.Source(store);
            if (_modes.HistoryBlockReason is { } historyReason)
                throw new ControlFailure(ControlStatus.Conflict, historyReason);
            if (_modes.IsBlocked || _modes.IsStopped) throw new ControlFailure(ControlStatus.Unavailable, "Coordinator is stopped or recovery-locked.");
            if (request.CpuPowerLimitsW.Count == 0 || request.GpuLockedClocksMHz.Count == 0)
                throw new ControlFailure(ControlStatus.Unavailable, "Both explicit scan plans are required.");
            var previous = await store!.LoadRecoveryAsync(request.RunId, t);
            if (previous.Status != StorageStatus.NotFound) throw new ControlFailure(ControlStatus.Conflict, "Run ID has existing or unreadable recovery evidence.");
            var oldReport = await store.LoadReportAsync(request.RunId, t);
            if (oldReport.Status != StorageStatus.NotFound) throw new ControlFailure(ControlStatus.Conflict, "Run ID has an existing or unreadable report.");
            await _modes.SuspendAsync(t); suspended = true;
            if (_modes.IsBlocked || _modes.IsStopped) throw new ControlFailure(ControlStatus.Unavailable, "Coordinator became stopped or locked.");
            var history = await _modes.CheckRecoveryHistoryAsync(store, t);
            if (history.Status != StorageStatus.Success)
            {
                t.ThrowIfCancellationRequested();
                throw new ControlFailure(ControlStatus.Conflict, history.Reason ?? "旧测算的恢复记录无法确认。");
            }
            // Only a fresh run ID with checked history can publish a report, even for a rejected run.
            source = trusted;
            var official = await _offsets.VerifyForRunAsync(request, t);
            lock (_sync)
            {
                if (_externalReason is not null) throw new ControlFailure(ControlStatus.Conflict, _externalReason);
                _runOfficialSessionId = official.SessionId;
            }
            await ControlGuard.CheckAsync(_hardware, _monitor, source, request, t);
            if (ControlGuard.Require(await _runner.GetAvailabilityAsync(t)) != source.Versions)
                throw new ControlFailure(ControlStatus.Unavailable, "Verified benchmark versions do not match the trusted source.");
            SetPhase(RunPhase.Snapshotting);
            session = await ControlSession.OpenAsync(_hardware, _monitor, request.Mode, t);
            if (session.Capture.CpuPowerLimitW is not double baseCpu || !double.IsFinite(baseCpu) || baseCpu <= 0
                || session.Capture.GpuLockedClockMHz is not int baseGpu || baseGpu <= 0)
                throw new ControlFailure(ControlStatus.Unavailable, "无法确认当前模式原有的 CPU 功耗上限或 GPU 锁频设置，未开始扫描。");
            ControlGuard.Saved(await store.SaveRecoveryAsync(new(1, request.RunId, request.Mode, source.Identity,
                session.Original.OpaqueState, null, new(RecoveryStatus.NotAttempted)), t));
            SetPhase(RunPhase.CpuScan);
            foreach (var power in request.CpuPowerLimitsW)
                measurements.Add(await MeasureAsync(session, request, BenchmarkKind.Cpu, power, baseGpu, false, source, t));
            SetPhase(RunPhase.GpuScan);
            foreach (var clock in request.GpuLockedClocksMHz)
                measurements.Add(await MeasureAsync(session, request, BenchmarkKind.Gpu, baseCpu, clock, false, source, t));
            SetPhase(RunPhase.CandidateRetest); retestStatus = VerificationStatus.Incomplete;
            foreach (var kind in Enum.GetValues<BenchmarkKind>())
            {
                var sweet = Select(request, kind, measurements);
                var highest = measurements.Where(p => p.BenchmarkKind == kind).OrderByDescending(p => p.Score).First();
                foreach (var point in new[] { highest, sweet }.DistinctBy(p => p.Setpoint))
                    retests.Add(await MeasureAsync(session, request, kind,
                        kind == BenchmarkKind.Cpu ? point.Setpoint : baseCpu,
                        kind == BenchmarkKind.Gpu ? checked((int)point.Setpoint) : baseGpu, false, source, t));
            }
            retestStatus = VerificationStatus.Completed;
            var all = measurements.Concat(retests).ToArray(); cpu = Select(request, BenchmarkKind.Cpu, all); gpu = Select(request, BenchmarkKind.Gpu, all);
            if (!retests.Any(p => p.BenchmarkKind == BenchmarkKind.Cpu && p.Setpoint == cpu.Setpoint)
                || !retests.Any(p => p.BenchmarkKind == BenchmarkKind.Gpu && p.Setpoint == gpu.Setpoint))
                throw new ControlFailure(ControlStatus.Failed, "Final selection lacks a matching candidate retest; no speculative retry policy.");
            SetPhase(RunPhase.CombinedValidation); combined = new(VerificationStatus.Incomplete, null, null);
            await session.WriteAsync(request, cpu.Setpoint, checked((int)gpu.Setpoint), t);
            var combinedCpu = await MeasureAsync(session, request, BenchmarkKind.Cpu, cpu.Setpoint, checked((int)gpu.Setpoint), true, source, t);
            var combinedGpu = await MeasureAsync(session, request, BenchmarkKind.Gpu, cpu.Setpoint, checked((int)gpu.Setpoint), true, source, t);
            combined = new(VerificationStatus.Completed, combinedCpu, combinedGpu);
            t.ThrowIfCancellationRequested(); status = RunStatus.Completed;
        }
        catch (Exception e)
        {
            string? external; lock (_sync) { external = _externalReason; }
            var stopped = e is OperationCanceledException || (t.IsCancellationRequested && e is ControlFailure { Status: ControlStatus.Cancelled });
            status = external is not null ? RunStatus.Aborted : stopped ? RunStatus.Stopped
                : e is ControlFailure { Status: ControlStatus.Conflict } ? RunStatus.Aborted : RunStatus.Failed;
            reason = external ?? e.Message;
        }
        finally
        {
            SetPhase(RunPhase.Restoring);
            if (session is not null)
            {
                var appliedState = session.WriteAttempted ? session.Current?.OpaqueState : null;
                bool modeConflict, officialConflict; lock (_sync) { modeConflict = _modeConflict; officialConflict = _officialConflict; }
                recovery = session.WriteAttempted && (modeConflict || officialConflict)
                    ? new(RecoveryStatus.Conflict, "External mode or official offset state changed or became unknown; restoration is blocked.")
                    : await session.RestoreAsync();
                recovery = ControlGuard.NormalizeRecovery(recovery);
                if (session.WriteAttempted && !ControlGuard.IsCleanRecovery(recovery))
                { status = RunStatus.RecoveryFailed; reason = recovery.Reason ?? "Recovery was not completed."; _modes.Block(reason); }
                if (source is not null)
                {
                    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    try { ControlGuard.Saved(await store!.SaveRecoveryAsync(new(1, request.RunId, request.Mode, source.Identity,
                        session.Original.OpaqueState, appliedState, recovery,
                        confirmedNoWrite: !session.WriteAttempted && recovery.Status == RecoveryStatus.NotAttempted && string.IsNullOrWhiteSpace(recovery.Reason)), cleanup.Token)); }
                    catch (Exception e) { status = RunStatus.RecoveryFailed; reason = e.Message; _modes.Block(reason); }
                }
                try { await session.CloseAsync(); }
                catch (Exception e) { recovery = new(RecoveryStatus.Failed, e.Message); status = RunStatus.RecoveryFailed; reason = e.Message; _modes.Block(reason); }
            }
        }
        try
        {
            string? beforePublication; lock (_sync) { beforePublication = _externalReason; }
            if (status == RunStatus.Completed && (t.IsCancellationRequested || beforePublication is not null || _modes.IsStopped || _modes.IsBlocked))
            {
                status = beforePublication is not null ? RunStatus.Aborted : RunStatus.Stopped;
                reason = beforePublication ?? "Stopped before report publication.";
            }
            string? external; lock (_sync) { external = _externalReason; }
            if (status == RunStatus.Completed && (t.IsCancellationRequested || external is not null || _modes.IsStopped || _modes.IsBlocked))
            { status = external is not null ? RunStatus.Aborted : RunStatus.Stopped; reason = external ?? "Stopped before report publication."; }
            RunReport Report()
            {
                // A source-less run never controls hardware; v2 records its cancellation/conflict reason as failure.
                if (request.OfficialOffset is null) status = RunStatus.Failed;
                return new(RunReport.CurrentFormatVersion, source?.Identity ?? new(null, null, null, null, null, null, null), request,
                measurements, retests, status, retestStatus, status == RunStatus.Completed ? cpu : null,
                status == RunStatus.Completed ? gpu : null, combined, recovery, reason);
            }
            var report = Report();
            if (status == RunStatus.Completed)
            {
                var eligibility = RecommendationEligibility.Validate(report, request.Mode, source!.Identity, source.Versions, source.Revision);
                if (!eligibility.IsEligible) { status = RunStatus.Failed; reason = eligibility.Reason; report = Report(); }
            }
            var invalidatePublication = false;
            if (source is not null)
            {
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try { ControlGuard.Saved(await store!.SaveReportAsync(report, status == RunStatus.Completed ? t : cleanup.Token)); }
                catch (Exception e) { invalidatePublication = true; if (status != RunStatus.RecoveryFailed) status = t.IsCancellationRequested ? RunStatus.Stopped : RunStatus.Failed; reason = $"Report publication failed: {e.Message}"; report = Report(); _modes.Block(reason); }
            }
            bool lateStop; string? lateExternal;
            lock (_sync)
            {
                lateExternal = _externalReason;
                lateStop = _stopRequested || t.IsCancellationRequested || lateExternal is not null || _modes.IsStopped || _modes.IsBlocked;
                _request = null; _cancel = null; _runOfficialSessionId = null;
            }
            if (status == RunStatus.Completed && lateStop)
            {
                invalidatePublication = true;
                status = lateExternal is not null ? RunStatus.Aborted : RunStatus.Stopped;
                reason = lateExternal ?? "Stopped during report publication; any published success is not enabled."; report = Report();
                _modes.Block(reason);
            }
            // A report can be unusable even when the hardware was never written or was cleanly restored.
            if (source is not null && session is not null && (invalidatePublication || status == RunStatus.RecoveryFailed))
            {
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try
                {
                    var savedRecovery = ControlGuard.Loaded(await store!.LoadRecoveryAsync(request.RunId, cleanup.Token));
                    ControlGuard.Saved(await store.SaveRecoveryAsync(new(1, request.RunId, request.Mode, source.Identity,
                        savedRecovery.OriginalState, savedRecovery.AppliedState,
                        status == RunStatus.RecoveryFailed ? new(recovery.Status, reason ?? "Recovery failed.") : savedRecovery.Result,
                        confirmedNoWrite: status != RunStatus.RecoveryFailed && savedRecovery.ConfirmedNoWrite,
                        reportInvalidReason: invalidatePublication ? reason : savedRecovery.ReportInvalidReason), cleanup.Token));
                }
                catch (Exception e) { _modes.Block(e.Message); }
            }
            if (suspended) { await _modes.ResumeAsync(CancellationToken.None); suspended = false; }
            if (offsetSuspension is not null) { await offsetSuspension.DisposeAsync(); offsetSuspension = null; }
            SetPhase(status == RunStatus.Completed ? RunPhase.Completed : status == RunStatus.RecoveryFailed ? RunPhase.RecoveryBlocked
                : status is RunStatus.Stopped or RunStatus.Aborted ? RunPhase.Stopped : RunPhase.Failed);
            return report;
        }
        finally
        {
            try { if (suspended) await _modes.ResumeAsync(CancellationToken.None); }
            finally { if (offsetSuspension is not null) await offsetSuspension.DisposeAsync(); }
        }
    }
    private async Task<MeasurementPoint> MeasureAsync(ControlSession session, ScanRequest scan, BenchmarkKind kind,
        double cpu, int gpu, bool combined, TrustedSource source, CancellationToken t)
    {
        PublishProgress(Progress! with { Kind = kind, Setpoint = kind == BenchmarkKind.Cpu ? cpu : gpu, Measurement = null });
        if (!combined) await session.WriteAsync(scan, cpu, gpu, t);
        await session.ReadAsync(t);
        var p = ControlGuard.Require(await _runner.MeasureAsync(new(scan, kind, cpu, gpu, combined), t));
        t.ThrowIfCancellationRequested(); await session.ReadAsync(t);
        var version = kind == BenchmarkKind.Cpu ? source.Versions.Cpu : source.Versions.Gpu;
        if (p.RunId != scan.RunId || p.Mode != scan.Mode || p.BenchmarkKind != kind || p.CoreOffsetMHz != scan.CoreOffsetMHz
            || p.Setpoint != (kind == BenchmarkKind.Cpu ? cpu : gpu) || p.WorkloadVersion != version
            || SweetSpotSelector.Select(scan.RunId, scan.Mode, kind, new[] { p }) is null)
            throw new ControlFailure(ControlStatus.Failed, "Benchmark returned invalid, incomplete or mismatched actual measurement evidence.");
        PublishProgress(Progress! with { CompletedMeasurements = Progress!.CompletedMeasurements + 1, Measurement = p });
        return p;
    }
    private static MeasurementPoint Select(ScanRequest scan, BenchmarkKind kind, IReadOnlyList<MeasurementPoint> points) =>
        SweetSpotSelector.Select(scan.RunId, scan.Mode, kind, points) ?? throw new ControlFailure(ControlStatus.Failed, "No valid candidate.");
}


