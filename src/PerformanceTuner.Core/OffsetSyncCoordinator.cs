using System.Globalization;

namespace PerformanceTuner.Core;

public sealed record OffsetEdit(Guid EditId, OfficialOffsetSnapshot Baseline);

public enum OffsetSyncPhase
{
    Unknown, Ready, Editing, Submitting, Saved, PendingVerification, Conflict, Failed, Stopped
}

public sealed record OffsetSyncView(OperatingMode Mode, int? ConfirmedMHz, string Draft,
    OffsetSyncPhase Phase, OffsetConfirmation Saved, OffsetConfirmation Applied, string? Reason);

public sealed class OffsetSyncCoordinator
{
    private sealed class ModeState(OperatingMode mode)
    {
        public OffsetSyncView View = new(mode, null, string.Empty, OffsetSyncPhase.Unknown,
            OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null);
        public OfficialOffsetSnapshot? Snapshot;
        public long Generation;
        public long Sequence = -1;
        public string? SequenceSession;
    }

    private readonly IOfficialOffsetSession _official;
    private readonly ModeApplicationCoordinator _modes;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _stateGate = new();
    private readonly HashSet<(OperatingMode Mode, string Session)> _retiredSessions = new();
    private readonly Dictionary<OperatingMode, ModeState> _states = Enum.GetValues<OperatingMode>()
        .ToDictionary(mode => mode, mode => new ModeState(mode));
    private OffsetEdit? _edit;
    private OperatingMode? _editMode;
    private int _runSuspensions;
    private int _stopped;

    public OffsetSyncCoordinator(IOfficialOffsetSession official, ModeApplicationCoordinator modes)
    {
        _official = official ?? throw new ArgumentNullException(nameof(official));
        _modes = modes ?? throw new ArgumentNullException(nameof(modes));
        _official.Changed += OnOfficialChanged;
    }

    public event Action? StateChanged;
    public event Action<OfficialOffsetChange>? OfficialChanged;

    public OffsetSyncView GetView(OperatingMode mode)
    {
        lock (_stateGate) return _states[mode].View;
    }

    public async Task RefreshAsync(OperatingMode mode, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        var refreshGeneration = -1L;
        try
        {
            EnsureRunning();
            lock (_stateGate)
            {
                if (_editMode == mode) { _edit = null; _editMode = null; }
                refreshGeneration = ++_states[mode].Generation;
                SetView(_states[mode], OffsetSyncPhase.Unknown, null, string.Empty,
                    OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null);
            }
            NotifyStateChanged();
            await ReadAndPublishAsync(mode, token);
        }
        catch (Exception e)
        {
            if (e is not OperationCanceledException)
            {
                var current = false;
                lock (_stateGate)
                {
                    current = !IsStopped && _states[mode].Generation == refreshGeneration;
                    if (current) SetView(_states[mode], OffsetSyncPhase.Failed, null, string.Empty,
                        OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, e.Message);
                }
                if (current) NotifyStateChanged();
            }
            throw;
        }
        finally { _gate.Release(); }
    }
    public OffsetEdit? BeginEdit(OperatingMode mode)
    {
        lock (_stateGate)
        {
            var state = _states[mode];
            if (IsStopped || _modes.IsBlocked || _modes.IsStopped || Volatile.Read(ref _runSuspensions) > 0
                || _editMode is OperatingMode activeMode
                    && _states[activeMode].View.Phase is OffsetSyncPhase.Submitting or OffsetSyncPhase.PendingVerification
                || state.View.Phase is not (OffsetSyncPhase.Ready or OffsetSyncPhase.Saved)) return null;
            if (_editMode is OperatingMode previous && previous != mode)
                SetView(_states[previous], _states[previous].Snapshot is null ? OffsetSyncPhase.Unknown : OffsetSyncPhase.Ready,
                    _states[previous].View.ConfirmedMHz, _states[previous].View.ConfirmedMHz?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                    OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null);
            if (state.Snapshot is null || !OfficialOffsetGuard.Validate(state.Snapshot, mode).IsEligible) return null;
            _edit = new(Guid.NewGuid(), state.Snapshot);
            _editMode = mode;
            SetView(state, OffsetSyncPhase.Editing, state.Snapshot.Evidence!.CoreOffsetMHz,
                state.Snapshot.Evidence.CoreOffsetMHz.ToString(CultureInfo.InvariantCulture),
                OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null);
            NotifyStateChanged();
            return _edit;
        }
    }
    public void UpdateDraft(OffsetEdit edit, string text)
    {
        lock (_stateGate)
        {
            if (!IsCurrentEdit(edit, out var state) || state.View.Phase != OffsetSyncPhase.Editing) return;
            state.View = state.View with { Draft = text };
        }
        NotifyStateChanged();
    }

    public void CancelEdit(OffsetEdit edit)
    {
        lock (_stateGate)
        {
            if (!IsCurrentEdit(edit, out var state)) return;
            _edit = null; _editMode = null;
            state.View = state.View with
            {
                Draft = state.View.ConfirmedMHz?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                Phase = OffsetSyncPhase.Ready, Reason = null
            };
        }
        NotifyStateChanged();
    }

    public async Task<OfficialOffsetWriteResult> CommitAsync(OffsetEdit edit, CancellationToken token)
    {
        try { await _gate.WaitAsync(token); }
        catch (OperationCanceledException e) { return Result(ControlStatus.Cancelled, e.Message); }
        IAsyncDisposable? modeSuspension = null;
        var requestSent = false;
        var modeKnown = false;
        OperatingMode mode = default;
        long generation = -1;
        try
        {
            EnsureRunning();
            if (Volatile.Read(ref _runSuspensions) > 0)
                return Result(ControlStatus.Unavailable, "Official offset editing is suspended for a run.");
            if (!TryGetCurrentEdit(edit, out mode, out var state))
                return Result(ControlStatus.Conflict, "This edit is no longer current.");
            modeKnown = true;
            string draft;
            lock (_stateGate)
            {
                if (IsStopped || !IsCurrentEdit(edit, out state) || state.View.Phase != OffsetSyncPhase.Editing)
                    return Result(ControlStatus.Conflict, "This edit is not open for submission.");
                draft = state.View.Draft;
            }
            if (!OfficialOffsetGuard.Validate(edit.Baseline, mode).IsEligible)
                return FailEdit(state, ControlStatus.Conflict, "The edit baseline is no longer trusted.");
            if (!int.TryParse(draft, NumberStyles.Integer, CultureInfo.InvariantCulture, out var requested)
                || requested < edit.Baseline.MinimumMHz || requested > edit.Baseline.MaximumMHz)
                return RejectDraft(state, "Enter a whole-number offset within the confirmed range.");
            if (requested == edit.Baseline.Evidence!.CoreOffsetMHz)
            {
                var unchangedSnapshot = await ReadRequiredAsync(mode, token);
                EnsureSameSnapshot(edit.Baseline, unchangedSnapshot);
                lock (_stateGate)
                {
                    if (IsStopped || !IsCurrentEdit(edit, out state) || state.View.Phase != OffsetSyncPhase.Editing
                        || state.Snapshot is null || state.Snapshot != unchangedSnapshot)
                        return Result(ControlStatus.Conflict, "This edit is no longer unchangedSnapshot.");
                    _edit = null; _editMode = null;
                    state.Snapshot = unchangedSnapshot;
                    SetView(state, OffsetSyncPhase.Saved, requested, requested.ToString(CultureInfo.InvariantCulture),
                        OffsetConfirmation.Confirmed,
                        unchangedSnapshot.ActualMode == mode ? OffsetConfirmation.Confirmed : OffsetConfirmation.NotApplicable, null);
                }
                NotifyStateChanged();
                return new(ControlStatus.Success, OffsetConfirmation.Confirmed,
                    unchangedSnapshot.ActualMode == mode ? OffsetConfirmation.Confirmed : OffsetConfirmation.NotApplicable,
                    unchangedSnapshot, null);
            }
            lock (_stateGate)
            {
                if (IsStopped || !IsCurrentEdit(edit, out state) || state.View.Phase != OffsetSyncPhase.Editing)
                    return Result(ControlStatus.Conflict, "This edit is no longer current.");
                generation = state.Generation;
                state.View = state.View with { Phase = OffsetSyncPhase.Submitting, Reason = null };
            }
            NotifyStateChanged();
            await _modes.SuspendAsync(token);
            modeSuspension = new ModeSuspension(_modes);
            if (_modes.IsBlocked || _modes.IsStopped)
                return FailEdit(state, ControlStatus.Unavailable, _modes.BlockReason ?? "Mode application is blocked or stopped.");

            var invalidated = await _modes.InvalidateRecommendationForModeAsync(mode,
                "Official core offset is being changed; the prior recommendation must not be reapplied.", token);
            if (invalidated.Status != ControlStatus.Success || !invalidated.IntentDisabled || !string.IsNullOrWhiteSpace(invalidated.Reason))
                return FailEdit(state, invalidated.Status == ControlStatus.Success ? ControlStatus.Failed : invalidated.Status,
                    invalidated.Reason ?? "The prior recommendation could not be safely disabled.");

            EnsureUnchanged(mode, edit, generation);
            var current = await ReadRequiredAsync(mode, token);
            EnsureSameSnapshot(edit.Baseline, current);
            EnsureUnchanged(mode, edit, generation);

            requestSent = true;
            OfficialOffsetWriteResult saved;
            try { saved = await _official.SaveAsync(new(Guid.NewGuid(), current, requested), token); }
            catch (Exception e)
            {
                SetPending(mode, requested, $"The save outcome is unknown and must be verified; it will not be retried. {e.Message}");
                return Result(e is OperationCanceledException ? ControlStatus.Cancelled : ControlStatus.Failed,
                    "The save may have reached the official service; verify its current value before editing again.");
            }

            if (!IsUnchanged(mode, generation) || !TryGetCurrentEdit(edit, out _, out _))
            {
                SetPending(mode, requested, "An official change arrived during the save; the response is not accepted as confirmation.");
                return Result(ControlStatus.Conflict, "An official change arrived during the save; refresh to verify the current value.");
            }
            var expectedApplied = saved.Readback?.ActualMode == mode
                ? OffsetConfirmation.Confirmed : OffsetConfirmation.NotApplicable;
            if (saved.Status != ControlStatus.Success || saved.Saved != OffsetConfirmation.Confirmed
                || saved.Applied != expectedApplied || saved.Readback is null
                || saved.Readback.Evidence?.Mode != mode || saved.Readback.Evidence.CoreOffsetMHz != requested)
            {
                var reason = saved.Reason ?? "Official save/application was not fully confirmed.";
                var status = saved.Status == ControlStatus.Success ? ControlStatus.Conflict : saved.Status;
                if (saved.Status != ControlStatus.Success && saved.Readback is not null
                    && saved.Readback.Evidence?.Mode == mode && OfficialOffsetGuard.Validate(saved.Readback, mode).IsEligible)
                {
                    var readbackMatchesRequest = saved.Readback.Evidence.CoreOffsetMHz == requested;
                    var readbackApplied = saved.Readback.ActualMode == mode
                        ? OffsetConfirmation.Confirmed : OffsetConfirmation.NotApplicable;
                    var appliedConsistent = saved.Applied == OffsetConfirmation.Unknown
                        || saved.Applied == OffsetConfirmation.NotApplicable && readbackApplied == OffsetConfirmation.NotApplicable
                        || saved.Applied == OffsetConfirmation.Confirmed && readbackMatchesRequest
                            && readbackApplied == OffsetConfirmation.Confirmed;
                    var confirmationsConsistent = (saved.Saved != OffsetConfirmation.Confirmed || readbackMatchesRequest)
                        && appliedConsistent;
                    if (confirmationsConsistent)
                    {
                        SetPending(mode, requested, reason, saved.Saved, saved.Applied, saved.Readback.Evidence.CoreOffsetMHz);
                        return new(status, saved.Saved, saved.Applied, saved.Readback, reason);
                    }
                    reason = $"The official failure result conflicts with its readback confirmation. {reason}";
                    SetPending(mode, requested, reason, confirmedMHz: saved.Readback.Evidence.CoreOffsetMHz);
                    return new(ControlStatus.Conflict, OffsetConfirmation.Unknown, OffsetConfirmation.Unknown,
                        saved.Readback, reason);
                }
                SetPending(mode, requested, reason);
                return Result(status, reason);
            }
            var verified = await ReadRequiredAsync(mode, token);
            if (!IsUnchanged(mode, generation) || !SameConfirmedWrite(saved.Readback, verified, requested))
            {
                SetPending(mode, requested, "The post-save read differs or an official change arrived; the result remains unverified.");
                return Result(ControlStatus.Conflict, "The post-save value could not be confirmed; refresh before another edit.");
            }
            var published = false;
            lock (_stateGate)
            {
                if (!IsStopped && state.Generation == generation && IsCurrentEdit(edit, out state))
                {
                    _edit = null; _editMode = null;
                    state.Snapshot = verified;
                    state.View = new(mode, requested, requested.ToString(CultureInfo.InvariantCulture), OffsetSyncPhase.Saved,
                        saved.Saved, saved.Applied, null);
                    published = true;
                }
            }
            if (!published)
            {
                SetPending(mode, requested, "An official change arrived while publishing the save; refresh to verify the current value.");
                return Result(ControlStatus.Conflict, "An official change arrived while publishing the save; refresh to verify the current value.");
            }
            NotifyStateChanged();
            return saved;
        }
        catch (OperationCanceledException e)
        {
            if (requestSent) SetPending(mode, null, "The save may have reached the official service; verify before editing again.");
            else if (modeKnown) SetModeFailure(mode, OffsetSyncPhase.Unknown, e.Message);
            return Result(ControlStatus.Cancelled, e.Message);
        }
        catch (Exception e)
        {
            if (requestSent) SetPending(mode, null, $"The save outcome is unknown and will not be retried. {e.Message}");
            else if (modeKnown) SetModeFailure(mode, OffsetSyncPhase.Conflict, e.Message);
            return Result(e is ControlFailure f ? f.Status : ControlStatus.Failed, e.Message);
        }
        finally
        {
            try { if (modeSuspension is not null) await modeSuspension.DisposeAsync(); }
            finally { _gate.Release(); }
        }
    }
    public async Task<IAsyncDisposable> SuspendForRunAsync(CancellationToken token)
    {
        EnsureRunning();
        Interlocked.Increment(ref _runSuspensions);
        if (IsStopped)
        {
            Interlocked.Decrement(ref _runSuspensions);
            throw new ControlFailure(ControlStatus.Unavailable, "Synchronization is stopped.");
        }
        lock (_stateGate)
        {
            if (_editMode is OperatingMode mode && _states[mode].View.Phase == OffsetSyncPhase.Editing)
            {
                var state = _states[mode];
                state.View = state.View with { Draft = state.View.ConfirmedMHz?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                    Phase = state.Snapshot is null ? OffsetSyncPhase.Unknown : OffsetSyncPhase.Ready };
                _edit = null; _editMode = null;
            }
        }
        NotifyStateChanged();
        try
        {
            await _gate.WaitAsync(token);
            _gate.Release();
            if (IsStopped) throw new ControlFailure(ControlStatus.Unavailable, "Synchronization is stopped.");
            return new RunSuspension(this);
        }
        catch { Interlocked.Decrement(ref _runSuspensions); throw; }
    }

    public async Task<OfficialOffsetSnapshot> VerifyForRunAsync(ScanRequest request, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.OfficialOffset is null)
            throw new ControlFailure(ControlStatus.Unavailable, "Verified official offset provenance is missing; control is disabled.");
        await _gate.WaitAsync(token);
        try
        {
            EnsureRunning();
            long generation;
            lock (_stateGate) generation = _states[request.Mode].Generation;
            var snapshot = await ReadRequiredAsync(request.Mode, token);
            if (snapshot.ActualMode != request.Mode || snapshot.Evidence != request.OfficialOffset)
                throw new ControlFailure(ControlStatus.Conflict,
                    "The current official profile, source, protocol or offset differs from the frozen run request.");
            lock (_stateGate)
            {
                if (IsStopped) throw new ControlFailure(ControlStatus.Unavailable, "Synchronization is stopped.");
                var state = _states[request.Mode];
                if (state.Generation != generation)
                    throw new ControlFailure(ControlStatus.Conflict, "An official change arrived while verifying the run offset.");
                state.Snapshot = snapshot;
                SetView(state, OffsetSyncPhase.Ready, snapshot.Evidence!.CoreOffsetMHz,
                    snapshot.Evidence.CoreOffsetMHz.ToString(CultureInfo.InvariantCulture),
                    OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null);
            }
            NotifyStateChanged();
            return snapshot;
        }
        finally { _gate.Release(); }
    }

    public async Task StopAsync()
    {
        var firstStop = Interlocked.Exchange(ref _stopped, 1) == 0;
        if (firstStop)
        {
            _official.Changed -= OnOfficialChanged;
            lock (_stateGate)
            {
                _edit = null; _editMode = null;
                foreach (var state in _states.Values)
                    if (state.View.Phase is not (OffsetSyncPhase.PendingVerification or OffsetSyncPhase.Submitting))
                        state.View = state.View with { Phase = OffsetSyncPhase.Stopped,
                            Draft = string.Empty, Saved = OffsetConfirmation.Unknown,
                            Applied = OffsetConfirmation.Unknown, Reason = "Synchronization is stopped." };
            }
            NotifyStateChanged();
        }
        await _gate.WaitAsync();
        var changed = false;
        try
        {
            lock (_stateGate)
            {
                foreach (var state in _states.Values)
                {
                    state.Snapshot = null;
                    if (state.View.Phase == OffsetSyncPhase.PendingVerification) continue;
                    state.View = state.View with { Phase = OffsetSyncPhase.Stopped, Draft = string.Empty,
                        Saved = OffsetConfirmation.Unknown, Applied = OffsetConfirmation.Unknown,
                        Reason = "Synchronization is stopped." };
                    changed = true;
                }
            }
        }
        finally { _gate.Release(); }
        if (changed) NotifyStateChanged();
    }
    private void OnOfficialChanged(OfficialOffsetChange change)
    {
        if (IsStopped) return;
        Dictionary<OperatingMode, long> generations = new();
        var deferModeObservation = false;
        var notifyImmediately = false;
        lock (_stateGate)
        {
            IEnumerable<ModeState> affected = change.Mode is OperatingMode mode && Enum.IsDefined(mode)
                ? [_states[mode]] : _states.Values;
            foreach (var state in affected)
            {
                if (change.SessionId is not null && _retiredSessions.Contains((state.View.Mode, change.SessionId))) continue;
                if (change.SessionId is not null && state.SequenceSession == change.SessionId
                    && change.Sequence > 0 && change.Sequence <= state.Sequence) continue;
                if (change.Mode == state.View.Mode && change.SessionId is not null && state.SequenceSession != change.SessionId) deferModeObservation = true;
                if (change.SessionId is not null && state.SequenceSession == change.SessionId) state.Sequence = change.Sequence;
                state.Generation++;
                state.Snapshot = null;
                if (_editMode == state.View.Mode) { _edit = null; _editMode = null; }
                SetView(state, OffsetSyncPhase.Conflict, null, string.Empty,
                    OffsetConfirmation.Unknown, OffsetConfirmation.Unknown,
                    "The official setting changed; the previous value and any draft were discarded.");
                generations[state.View.Mode] = state.Generation;
            }
            notifyImmediately = !deferModeObservation || change.Impact == OffsetChangeImpact.Unknown
                || Volatile.Read(ref _runSuspensions) > 0;
        }
        if (generations.Count == 0) return;
        if (!deferModeObservation)
        {
            _modes.ObserveOfficialOffsetChange(change);
            try { OfficialChanged?.Invoke(change); } catch { }
        }
        else if (notifyImmediately)
        {
            try { OfficialChanged?.Invoke(change); } catch { }
        }
        NotifyStateChanged();
        foreach (var (mode, generation) in generations)
            _ = ProcessOfficialChangeAsync(change, mode, generation, deferModeObservation, notifyImmediately);
    }

    private async Task ProcessOfficialChangeAsync(OfficialOffsetChange change, OperatingMode mode, long generation, bool deferModeObservation, bool notifyImmediately)
    {
        try
        {
            await _gate.WaitAsync();
            try
            {
                if (IsStopped) return;
                var snapshot = await ReadRequiredAsync(mode, CancellationToken.None);
                if (change.SessionId is not null && snapshot.SessionId != change.SessionId)
                {
                    lock (_stateGate)
                    {
                        var state = _states[mode];
                        if (IsStopped || state.Generation != generation) return;
                        state.Snapshot = null;
                        state.View = state.View with { ConfirmedMHz = null, Phase = OffsetSyncPhase.Unknown,
                            Saved = OffsetConfirmation.Unknown, Applied = OffsetConfirmation.Unknown,
                            Reason = "The official session changed; refresh to verify the active profile." };
                    }
                    NotifyStateChanged();
                    return;
                }
                lock (_stateGate)
                    if (IsStopped || _states[mode].Generation != generation) return;

                if (deferModeObservation)
                {
                    _modes.ObserveOfficialOffsetChange(change);
                    if (!notifyImmediately) try { OfficialChanged?.Invoke(change); } catch { }
                }
                var invalidation = await _modes.InvalidateRecommendationForModeAsync(mode,
                    "Official offset or profile changed; the saved recommendation is no longer trusted.", CancellationToken.None);
                if (invalidation.Status != ControlStatus.Success || !invalidation.IntentDisabled)
                {
                    lock (_stateGate)
                    {
                        var state = _states[mode];
                        if (IsStopped || state.Generation != generation) return;
                        state.Snapshot = null;
                        state.View = state.View with { ConfirmedMHz = null, Phase = OffsetSyncPhase.Failed,
                            Saved = OffsetConfirmation.Unknown, Applied = OffsetConfirmation.Unknown,
                            Reason = invalidation.Reason ?? "The saved recommendation could not be safely invalidated." };
                    }
                    NotifyStateChanged();
                    return;
                }

                lock (_stateGate)
                {
                    var state = _states[mode];
                    if (IsStopped || state.Generation != generation) return;
                    if (state.SequenceSession != snapshot.SessionId)
                    {
                        if (state.SequenceSession is not null) _retiredSessions.Add((mode, state.SequenceSession));
                        state.SequenceSession = snapshot.SessionId;
                        state.Sequence = snapshot.SessionId == change.SessionId && change.Sequence > 0 ? change.Sequence : -1;
                    }
                    else if (change.SessionId == snapshot.SessionId && change.Sequence > state.Sequence) state.Sequence = change.Sequence;
                    state.Snapshot = snapshot;
                    SetView(state, OffsetSyncPhase.Ready, snapshot.Evidence!.CoreOffsetMHz,
                        snapshot.Evidence.CoreOffsetMHz.ToString(CultureInfo.InvariantCulture),
                        OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null);
                }
                NotifyStateChanged();
            }
            finally { _gate.Release(); }
        }
        catch (Exception e)
        {
            var changed = false;
            lock (_stateGate)
            {
                var state = _states[mode];
                if (!IsStopped && state.Generation == generation)
                {
                    state.Snapshot = null;
                    state.View = state.View with { ConfirmedMHz = null, Phase = OffsetSyncPhase.Unknown,
                        Saved = OffsetConfirmation.Unknown, Applied = OffsetConfirmation.Unknown, Reason = e.Message };
                    changed = true;
                }
            }
            if (changed) NotifyStateChanged();
        }
    }
    private async Task<OfficialOffsetSnapshot> ReadRequiredAsync(OperatingMode mode, CancellationToken token)
    {
        var result = await _official.ReadAsync(mode, token);
        if (result.Status != ControlStatus.Success || result.Value is null || !string.IsNullOrWhiteSpace(result.Reason))
            throw new ControlFailure(result.Status == ControlStatus.Success ? ControlStatus.Failed : result.Status,
                result.Reason ?? "Official offset read failed.");
        var guard = OfficialOffsetGuard.Validate(result.Value, mode);
        if (!guard.IsEligible) throw new ControlFailure(ControlStatus.Unavailable, guard.Reason ?? "Official offset is not trusted.");
        return result.Value;
    }

    private async Task ReadAndPublishAsync(OperatingMode mode, CancellationToken token)
    {
        long generation;
        lock (_stateGate) generation = _states[mode].Generation;
        var snapshot = await ReadRequiredAsync(mode, token);
        lock (_stateGate)
        {
            var state = _states[mode];
            if (IsStopped || state.Generation != generation) return;
            if (state.SequenceSession != snapshot.SessionId)
            {
                if (state.SequenceSession is not null) _retiredSessions.Add((state.View.Mode, state.SequenceSession));
                state.SequenceSession = snapshot.SessionId; state.Sequence = -1;
            }
            state.Snapshot = snapshot;
            SetView(state, OffsetSyncPhase.Ready, snapshot.Evidence!.CoreOffsetMHz,
                snapshot.Evidence.CoreOffsetMHz.ToString(CultureInfo.InvariantCulture),
                OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null);
        }
        NotifyStateChanged();
    }

    private void EnsureUnchanged(OperatingMode mode, OffsetEdit edit, long generation)
    {
        if (!IsUnchanged(mode, generation) || !TryGetCurrentEdit(edit, out _, out _))
            throw new ControlFailure(ControlStatus.Conflict, "The official value or edit changed; refresh before submitting.");
    }

    private bool IsUnchanged(OperatingMode mode, long generation)
    {
        lock (_stateGate) return _states[mode].Generation == generation && !IsStopped;
    }

    private static void EnsureSameSnapshot(OfficialOffsetSnapshot expected, OfficialOffsetSnapshot current)
    {
        if (expected != current)
            throw new ControlFailure(ControlStatus.Conflict, "Official profile, session, state token, active mode or confirmed range changed.");
    }

    private static bool SameConfirmedWrite(OfficialOffsetSnapshot expected, OfficialOffsetSnapshot current, int value) =>
        current.Evidence?.CoreOffsetMHz == value && current.Evidence == expected.Evidence
        && current.ActualMode == expected.ActualMode && current.SessionId == expected.SessionId
        && current.StateToken == expected.StateToken && OfficialOffsetGuard.Validate(current, current.Evidence.Mode).IsEligible;

    private bool IsCurrentEdit(OffsetEdit edit, out ModeState state)
    {
        state = null!;
        return _edit?.EditId == edit.EditId && _edit.Baseline == edit.Baseline
            && _editMode is OperatingMode mode && (state = _states[mode]) is not null;
    }

    private bool TryGetCurrentEdit(OffsetEdit edit, out OperatingMode mode, out ModeState state)
    {
        lock (_stateGate)
        {
            mode = _editMode.GetValueOrDefault();
            state = null!;
            return _editMode is not null && IsCurrentEdit(edit, out state);
        }
    }

    private OfficialOffsetWriteResult FailEdit(ModeState state, ControlStatus status, string reason)
    {
        lock (_stateGate)
        {
            if (_editMode == state.View.Mode) { _edit = null; _editMode = null; }
            state.View = state.View with { Phase = OffsetSyncPhase.Failed, Reason = reason };
        }
        NotifyStateChanged();
        return Result(status, reason);
    }
    private OfficialOffsetWriteResult RejectDraft(ModeState state, string reason)
    {
        lock (_stateGate) state.View = state.View with { Reason = reason };
        NotifyStateChanged();
        return Result(ControlStatus.Failed, reason);
    }

    private void SetPending(OperatingMode mode, int? requested, string reason,
        OffsetConfirmation saved = OffsetConfirmation.Unknown, OffsetConfirmation applied = OffsetConfirmation.Unknown,
        int? confirmedMHz = null)
    {
        lock (_stateGate)
        {
            if (Enum.IsDefined(mode))
            {
                var state = _states[mode]; state.Snapshot = null;
                if (_editMode == mode) { _edit = null; _editMode = null; }
                state.View = state.View with { ConfirmedMHz = confirmedMHz, Draft = requested?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                    Phase = OffsetSyncPhase.PendingVerification, Saved = saved,
                    Applied = applied, Reason = reason };
            }
        }
        NotifyStateChanged();
    }
    private void SetModeFailure(OperatingMode mode, OffsetSyncPhase phase, string reason)
    {
        lock (_stateGate)
        {
            if (Enum.IsDefined(mode))
            {
                var state = _states[mode]; state.Snapshot = null;
                state.View = state.View with { ConfirmedMHz = null, Phase = phase,
                    Saved = OffsetConfirmation.Unknown, Applied = OffsetConfirmation.Unknown, Reason = reason };
            }
        }
        NotifyStateChanged();
    }

    private static void SetView(ModeState state, OffsetSyncPhase phase, int? confirmed, string draft,
        OffsetConfirmation saved, OffsetConfirmation applied, string? reason)
    {
        state.View = new(state.View.Mode, confirmed, draft, phase, saved, applied, reason);
    }

    private OfficialOffsetWriteResult Result(ControlStatus status, string reason) =>
        new(status, OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null, reason);

    private void EnsureRunning()
    {
        if (IsStopped) throw new ControlFailure(ControlStatus.Unavailable, "Synchronization is stopped.");
    }

    private bool IsStopped => Volatile.Read(ref _stopped) != 0;

    private void NotifyStateChanged()
    {
        try { StateChanged?.Invoke(); } catch { }
    }

    private sealed class ModeSuspension(ModeApplicationCoordinator modes) : IAsyncDisposable
    {
        private int _disposed;
        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0 && !modes.IsBlocked && !modes.IsStopped)
                await modes.ResumeAsync(CancellationToken.None);
        }
    }

    private sealed class RunSuspension(OffsetSyncCoordinator owner) : IAsyncDisposable
    {
        private int _disposed;
        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) Interlocked.Decrement(ref owner._runSuspensions);
            return ValueTask.CompletedTask;
        }
    }
}



