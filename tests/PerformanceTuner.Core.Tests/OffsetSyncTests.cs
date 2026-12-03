using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class OffsetSyncTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(RefreshReadsThreeModesWithoutWriting), ControllerFixture.Case(RefreshReadsThreeModesWithoutWriting)),
        (nameof(SameValueCommitDoesNotWrite), ControllerFixture.Case(SameValueCommitDoesNotWrite)),
        (nameof(ChangedValueClearsRecommendationBeforeOfficialSave), ControllerFixture.Case(ChangedValueClearsRecommendationBeforeOfficialSave)),
        (nameof(InvalidAndOutOfRangeDraftsDoNotWrite), ControllerFixture.Case(InvalidAndOutOfRangeDraftsDoNotWrite)),
        (nameof(OfficialChangeInvalidatesOldEdit), ControllerFixture.Case(OfficialChangeInvalidatesOldEdit)),
        (nameof(OfficialChangeDuringSaveLeavesOutcomeUnknown), ControllerFixture.Case(OfficialChangeDuringSaveLeavesOutcomeUnknown)),
        (nameof(FailureConfirmationMustMatchReadback), ControllerFixture.Case(FailureConfirmationMustMatchReadback)),
        (nameof(ExternalChangeClearsRecommendationWithoutRestore), ControllerFixture.Case(ExternalChangeClearsRecommendationWithoutRestore)),
        (nameof(ExternalChangeDuringApplyClearsIntentAfterBlockedApplyDrains), ControllerFixture.Case(ExternalChangeDuringApplyClearsIntentAfterBlockedApplyDrains)),
        (nameof(RetiredSessionNotificationDoesNotChangeCurrentState), ControllerFixture.Case(RetiredSessionNotificationDoesNotChangeCurrentState)),
        (nameof(UnverifiedSessionNotificationStaysUnknown), ControllerFixture.Case(UnverifiedSessionNotificationStaysUnknown)),
        (nameof(ActiveAndNonActiveSaveConfirmDifferentApplicationStates), ControllerFixture.Case(ActiveAndNonActiveSaveConfirmDifferentApplicationStates)),
        (nameof(RunSuspensionTokensReleaseOnlyOnceAndIndependently), ControllerFixture.Case(RunSuspensionTokensReleaseOnlyOnceAndIndependently)),
        (nameof(RunSuspensionWaitsForSaveToDrain), ControllerFixture.Case(RunSuspensionWaitsForSaveToDrain))
    };

    private static async Task RefreshReadsThreeModesWithoutWriting()
    {
        var fixture = new ControllerFixture();
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        await coordinator.RefreshAsync(OperatingMode.Gaming, default);
        await coordinator.RefreshAsync(OperatingMode.Turbo, default);

        TestAssert.Equal((int?)100, coordinator.GetView(OperatingMode.Office).ConfirmedMHz);
        TestAssert.Equal((int?)70, coordinator.GetView(OperatingMode.Gaming).ConfirmedMHz);
        TestAssert.Equal((int?)150, coordinator.GetView(OperatingMode.Turbo).ConfirmedMHz);
        TestAssert.Equal(0, official.SaveCalls);
        TestAssert.Equal(0, fixture.Official.Writes);
        TestAssert.Equal(0, fixture.Store.Saves);
        await coordinator.StopAsync();
    }

    private static async Task SameValueCommitDoesNotWrite()
    {
        var fixture = new ControllerFixture();
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var edit = coordinator.BeginEdit(OperatingMode.Office)!;
        coordinator.UpdateDraft(edit, "100");

        var result = await coordinator.CommitAsync(edit, default);

        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.Equal(OffsetConfirmation.Confirmed, result.Saved);
        TestAssert.Equal(OffsetConfirmation.Confirmed, result.Applied);
        TestAssert.Equal(0, official.SaveCalls);
        TestAssert.Equal(0, fixture.Official.Writes);
        TestAssert.Equal(0, fixture.Store.Saves);
        await coordinator.StopAsync();
    }

    private static async Task ChangedValueClearsRecommendationBeforeOfficialSave()
    {
        var fixture = new ControllerFixture();
        var runId = Guid.NewGuid();
        var otherRunId = Guid.NewGuid();
        fixture.Store.Settings = fixture.Store.Settings
            .WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 13, runId))
            .WithMode(new(OperatingMode.Gaming, new double[] { 55 }, new[] { 1300 }, 17, otherRunId));
        var otherBefore = fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Gaming);
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var savedAfterIntentClear = false;
        official.BeforeSave = () =>
        {
            var office = fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Office);
            var gaming = fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Gaming);
            savedAfterIntentClear = office.EnabledRunId is null && office.CoreOffsetMHz == 13 && gaming == otherBefore;
            return Task.CompletedTask;
        };
        var edit = coordinator.BeginEdit(OperatingMode.Office)!;
        coordinator.UpdateDraft(edit, "101");

        var result = await coordinator.CommitAsync(edit, default);

        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.True(savedAfterIntentClear);
        TestAssert.Equal(1, fixture.Official.Writes);
        TestAssert.Equal(1, official.SaveCalls);
        TestAssert.Equal(1, fixture.Store.Saves);
        TestAssert.True(fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Office).EnabledRunId is null);
        TestAssert.Equal(otherBefore, fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Gaming));
        TestAssert.Equal(13, fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Office).CoreOffsetMHz);
        await coordinator.StopAsync();
    }

    private static async Task InvalidAndOutOfRangeDraftsDoNotWrite()
    {
        var fixture = new ControllerFixture();
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var edit = coordinator.BeginEdit(OperatingMode.Office)!;

        coordinator.UpdateDraft(edit, string.Empty);
        var empty = await coordinator.CommitAsync(edit, default);
        coordinator.UpdateDraft(edit, "-");
        var negativeSign = await coordinator.CommitAsync(edit, default);
        coordinator.UpdateDraft(edit, "-201");
        var belowRange = await coordinator.CommitAsync(edit, default);
        coordinator.UpdateDraft(edit, "100.5");
        var invalid = await coordinator.CommitAsync(edit, default);
        coordinator.UpdateDraft(edit, "201");
        var outOfRange = await coordinator.CommitAsync(edit, default);

        TestAssert.Equal(ControlStatus.Failed, empty.Status);
        TestAssert.Equal(ControlStatus.Failed, negativeSign.Status);
        TestAssert.Equal(ControlStatus.Failed, belowRange.Status);
        TestAssert.Equal(ControlStatus.Failed, invalid.Status);
        TestAssert.Equal(ControlStatus.Failed, outOfRange.Status);
        TestAssert.Equal(0, official.SaveCalls);
        TestAssert.Equal(0, fixture.Official.Writes);
        TestAssert.Equal(0, fixture.Store.Saves);
        await coordinator.StopAsync();
    }

    private static async Task OfficialChangeInvalidatesOldEdit()
    {
        var fixture = new ControllerFixture();
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var edit = coordinator.BeginEdit(OperatingMode.Office)!;
        coordinator.UpdateDraft(edit, "101");

        official.Change(OperatingMode.Office, 102, OffsetChangeImpact.ActiveStateChanged);
        var result = await coordinator.CommitAsync(edit, default);

        TestAssert.Equal(ControlStatus.Conflict, result.Status);
        TestAssert.Equal(0, official.SaveCalls);
        TestAssert.Equal(0, fixture.Official.Writes);
        await coordinator.StopAsync();
    }

    private static async Task ExternalChangeClearsRecommendationWithoutRestore()
    {
        var fixture = new ControllerFixture();
        var report = TestData.Report();
        var otherRunId = Guid.NewGuid();
        fixture.Store.Seed(report);
        fixture.Store.Settings = fixture.Store.Settings
            .WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, report.Request.RunId))
            .WithMode(new(OperatingMode.Gaming, new double[] { 55 }, new[] { 1300 }, 0, otherRunId));
        var otherBefore = fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Gaming);
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var refreshed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Modes.Block("simulated invalidated apply");
        coordinator.StateChanged += () =>
        {
            var view = coordinator.GetView(OperatingMode.Office);
            if (view.Phase == OffsetSyncPhase.Ready && view.ConfirmedMHz == 102) refreshed.TrySetResult();
        };

        official.Change(OperatingMode.Office, 102, OffsetChangeImpact.ActiveStateChanged);
        await refreshed.Task.WaitAsync(TimeSpan.FromSeconds(2));

        TestAssert.True(fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Office).EnabledRunId is null);
        TestAssert.Equal(otherBefore, fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Gaming));
        TestAssert.Equal(0, fixture.Hardware.Restores);
        TestAssert.Equal(OffsetSyncPhase.Ready, coordinator.GetView(OperatingMode.Office).Phase);
        await coordinator.StopAsync();
    }
    private static async Task ExternalChangeDuringApplyClearsIntentAfterBlockedApplyDrains()
    {
        var fixture = new ControllerFixture();
        var report = TestData.Report(); fixture.Store.Seed(report);
        fixture.Store.Settings = fixture.Store.Settings.WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, report.Request.RunId));
        fixture.Store.Recovery[report.Request.RunId] = new(1, report.Request.RunId, OperatingMode.Office, TestData.Identity,
            FakeHardwareSession.Original(OperatingMode.Office), "fixture-applied-state", new(RecoveryStatus.NotAttempted));
        var official = new OffsetTestSession(fixture.Official);
        official.Set(OperatingMode.Office, OfficialOffsetTests.Snapshot(OperatingMode.Office, report.Request.CoreOffsetMHz));
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        fixture.Hardware.ApplyEntered = ControllerFixture.Signal();
        fixture.Hardware.ApplyRelease = ControllerFixture.Signal();
        var applying = fixture.Modes.EnableForModeAsync(OperatingMode.Office, report, default);
        await fixture.Hardware.ApplyEntered!.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var refreshed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        coordinator.StateChanged += () =>
        {
            var view = coordinator.GetView(OperatingMode.Office);
            if (view.Phase == OffsetSyncPhase.Ready && view.ConfirmedMHz == 102) refreshed.TrySetResult();
        };

        official.Change(OperatingMode.Office, 102, OffsetChangeImpact.ActiveStateChanged);
        fixture.Hardware.ApplyRelease!.TrySetResult();
        TestAssert.Equal(ControlStatus.Conflict, (await applying).Status);
        await refreshed.Task.WaitAsync(TimeSpan.FromSeconds(2));

        TestAssert.True(fixture.Modes.IsBlocked && fixture.Modes.EffectiveRunId is null);
        TestAssert.True(fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Office).EnabledRunId is null);
        TestAssert.Equal(0, fixture.Hardware.Restores);
        await coordinator.StopAsync();
    }
    private static async Task OfficialChangeDuringSaveLeavesOutcomeUnknown()
    {
        var fixture = new ControllerFixture();
        var official = new OffsetTestSession(fixture.Official)
        {
            SaveEntered = new(TaskCreationOptions.RunContinuationsAsynchronously),
            SaveRelease = new(TaskCreationOptions.RunContinuationsAsynchronously)
        };
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var edit = coordinator.BeginEdit(OperatingMode.Office)!;
        coordinator.UpdateDraft(edit, "101");
        var commit = coordinator.CommitAsync(edit, default);
        await official.SaveEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

        official.Change(OperatingMode.Office, 102, OffsetChangeImpact.ActiveStateChanged);
        TestAssert.Equal(OffsetSyncPhase.Conflict, coordinator.GetView(OperatingMode.Office).Phase);
        official.SaveRelease.TrySetResult();
        var result = await commit;

        TestAssert.True(result.Status != ControlStatus.Success);
        TestAssert.Equal(OffsetConfirmation.Unknown, result.Saved);
        TestAssert.Equal(OffsetConfirmation.Unknown, result.Applied);
        TestAssert.Equal(1, official.SaveCalls);
        TestAssert.Equal(0, fixture.Official.Writes);
        await coordinator.StopAsync();
    }

    private static async Task RetiredSessionNotificationDoesNotChangeCurrentState()
    {
        var fixture = new ControllerFixture();
        var report = TestData.Report(); fixture.Store.Seed(report);
        fixture.Store.Settings = fixture.Store.Settings.WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, report.Request.RunId));
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var refreshed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        coordinator.StateChanged += () =>
        {
            var view = coordinator.GetView(OperatingMode.Office);
            if (view.Phase == OffsetSyncPhase.Ready && view.ConfirmedMHz == 100) refreshed.TrySetResult();
        };
        official.Set(OperatingMode.Office, fixture.Official.Current with { SessionId = "fixture-live-session", StateToken = "fixture-live-token" });
        official.Emit(new(OperatingMode.Office, "fixture-live-session", 1, OffsetChangeImpact.ActiveStateChanged));
        await refreshed.Task.WaitAsync(TimeSpan.FromSeconds(2));

        fixture.Store.Settings = fixture.Store.Settings.WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, report.Request.RunId));
        official.Emit(new(OperatingMode.Office, "fixture-only-session", 99, OffsetChangeImpact.ActiveStateChanged));

        TestAssert.Equal(OffsetSyncPhase.Ready, coordinator.GetView(OperatingMode.Office).Phase);
        TestAssert.Equal((int?)100, coordinator.GetView(OperatingMode.Office).ConfirmedMHz);
        TestAssert.Equal(report.Request.RunId, fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Office).EnabledRunId);
        await coordinator.StopAsync();
    }
    private static async Task UnverifiedSessionNotificationStaysUnknown()
    {
        var fixture = new ControllerFixture();
        var report = TestData.Report(); fixture.Store.Seed(report);
        fixture.Store.Settings = fixture.Store.Settings.WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, report.Request.RunId));
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var unknown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var forwarded = 0;
        coordinator.OfficialChanged += _ => forwarded++;
        coordinator.StateChanged += () =>
        {
            if (coordinator.GetView(OperatingMode.Office).Phase == OffsetSyncPhase.Unknown) unknown.TrySetResult();
        };

        official.Emit(new(OperatingMode.Office, "fixture-unverified-session", 1, OffsetChangeImpact.ActiveStateChanged));
        await unknown.Task.WaitAsync(TimeSpan.FromSeconds(2));

        TestAssert.Equal((int?)null, coordinator.GetView(OperatingMode.Office).ConfirmedMHz);
        TestAssert.Equal(report.Request.RunId, fixture.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Office).EnabledRunId);
        TestAssert.Equal(0, forwarded);
        await coordinator.StopAsync();
    }
    private static async Task FailureConfirmationMustMatchReadback()
    {
        var inconsistentResults = new[]
        {
            new OfficialOffsetWriteResult(ControlStatus.Failed, OffsetConfirmation.Confirmed, OffsetConfirmation.Unknown,
                OfficialOffsetTests.Snapshot(OperatingMode.Office, 100), "The write failed."),
            new OfficialOffsetWriteResult(ControlStatus.Failed, OffsetConfirmation.Unknown, OffsetConfirmation.Confirmed,
                OfficialOffsetTests.Snapshot(OperatingMode.Office, 101) with { ActualMode = OperatingMode.Gaming }, "The active mode differed.")
        };
        foreach (var response in inconsistentResults)
        {
            var fixture = new ControllerFixture();
            var official = new OffsetTestSession(fixture.Official)
            {
                SaveOverride = (_, _) => Task.FromResult(response)
            };
            var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
            await coordinator.RefreshAsync(OperatingMode.Office, default);
            var edit = coordinator.BeginEdit(OperatingMode.Office)!;
            coordinator.UpdateDraft(edit, "101");

            var result = await coordinator.CommitAsync(edit, default);

            TestAssert.Equal(ControlStatus.Conflict, result.Status);
            TestAssert.Equal(OffsetConfirmation.Unknown, result.Saved);
            TestAssert.Equal(OffsetConfirmation.Unknown, result.Applied);
            TestAssert.Equal(OffsetSyncPhase.PendingVerification, coordinator.GetView(OperatingMode.Office).Phase);
            TestAssert.Equal(OffsetConfirmation.Unknown, coordinator.GetView(OperatingMode.Office).Saved);
            TestAssert.Equal(OffsetConfirmation.Unknown, coordinator.GetView(OperatingMode.Office).Applied);
            await coordinator.StopAsync();
        }

        var inactiveFixture = new ControllerFixture();
        var partialFailure = new OfficialOffsetWriteResult(ControlStatus.Failed, OffsetConfirmation.Unknown,
            OffsetConfirmation.NotApplicable,
            OfficialOffsetTests.Snapshot(OperatingMode.Office, 100) with { ActualMode = OperatingMode.Gaming },
            "The inactive profile could not be saved.");
        var inactiveOfficial = new OffsetTestSession(inactiveFixture.Official)
        {
            SaveOverride = (_, _) => Task.FromResult(partialFailure)
        };
        var inactiveCoordinator = new OffsetSyncCoordinator(inactiveOfficial, inactiveFixture.Modes);
        await inactiveCoordinator.RefreshAsync(OperatingMode.Office, default);
        var inactiveEdit = inactiveCoordinator.BeginEdit(OperatingMode.Office)!;
        inactiveCoordinator.UpdateDraft(inactiveEdit, "101");

        var inactiveResult = await inactiveCoordinator.CommitAsync(inactiveEdit, default);

        TestAssert.Equal(ControlStatus.Failed, inactiveResult.Status);
        TestAssert.Equal(OffsetConfirmation.Unknown, inactiveResult.Saved);
        TestAssert.Equal(OffsetConfirmation.NotApplicable, inactiveResult.Applied);
        TestAssert.Equal(OffsetConfirmation.NotApplicable, inactiveCoordinator.GetView(OperatingMode.Office).Applied);
        await inactiveCoordinator.StopAsync();
    }
    private static async Task ActiveAndNonActiveSaveConfirmDifferentApplicationStates()
    {
        var fixture = new ControllerFixture();
        var official = new OffsetTestSession(fixture.Official);
        official.Set(OperatingMode.Gaming, OfficialOffsetTests.Snapshot(OperatingMode.Gaming, 70) with { ActualMode = OperatingMode.Office });
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        await coordinator.RefreshAsync(OperatingMode.Gaming, default);

        var activeEdit = coordinator.BeginEdit(OperatingMode.Office)!;
        coordinator.UpdateDraft(activeEdit, "101");
        var active = await coordinator.CommitAsync(activeEdit, default);
        var nonActiveEdit = coordinator.BeginEdit(OperatingMode.Gaming)!;
        coordinator.UpdateDraft(nonActiveEdit, "71");
        var nonActive = await coordinator.CommitAsync(nonActiveEdit, default);

        TestAssert.Equal(ControlStatus.Success, active.Status);
        TestAssert.Equal(OffsetConfirmation.Confirmed, active.Saved);
        TestAssert.Equal(OffsetConfirmation.Confirmed, active.Applied);
        TestAssert.Equal(ControlStatus.Success, nonActive.Status);
        TestAssert.Equal(OffsetConfirmation.Confirmed, nonActive.Saved);
        TestAssert.Equal(OffsetConfirmation.NotApplicable, nonActive.Applied);
        TestAssert.Equal(OffsetConfirmation.Confirmed, coordinator.GetView(OperatingMode.Office).Applied);
        TestAssert.Equal(OffsetConfirmation.NotApplicable, coordinator.GetView(OperatingMode.Gaming).Applied);
        TestAssert.Equal(2, fixture.Official.Writes);
        await coordinator.StopAsync();
    }

    private static async Task RunSuspensionTokensReleaseOnlyOnceAndIndependently()
    {
        var fixture = new ControllerFixture();
        var official = new OffsetTestSession(fixture.Official);
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var first = await coordinator.SuspendForRunAsync(default);
        var second = await coordinator.SuspendForRunAsync(default);

        TestAssert.True(coordinator.BeginEdit(OperatingMode.Office) is null);
        await first.DisposeAsync();
        await first.DisposeAsync();
        TestAssert.True(coordinator.BeginEdit(OperatingMode.Office) is null);
        await second.DisposeAsync();
        var edit = coordinator.BeginEdit(OperatingMode.Office);
        TestAssert.True(edit is not null);
        coordinator.CancelEdit(edit!);
        await coordinator.StopAsync();
    }

    private static async Task RunSuspensionWaitsForSaveToDrain()
    {
        var fixture = new ControllerFixture();
        var official = new OffsetTestSession(fixture.Official)
        {
            SaveEntered = new(TaskCreationOptions.RunContinuationsAsynchronously),
            SaveRelease = new(TaskCreationOptions.RunContinuationsAsynchronously)
        };
        var coordinator = new OffsetSyncCoordinator(official, fixture.Modes);
        await coordinator.RefreshAsync(OperatingMode.Office, default);
        var edit = coordinator.BeginEdit(OperatingMode.Office)!;
        coordinator.UpdateDraft(edit, "101");
        var commit = coordinator.CommitAsync(edit, default);
        await official.SaveEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var suspension = coordinator.SuspendForRunAsync(default);
        TestAssert.True(!suspension.IsCompleted);
        official.SaveRelease.TrySetResult();
        TestAssert.Equal(ControlStatus.Success, (await commit).Status);
        var token = await suspension;
        TestAssert.True(coordinator.BeginEdit(OperatingMode.Office) is null);
        await token.DisposeAsync();
        await coordinator.StopAsync();
    }
    // Tests inject notifications explicitly so a fixture save can return its direct confirmation.
    internal sealed class OffsetTestSession(FakeOfficialOffsetSession inner) : IOfficialOffsetSession
    {
        private readonly Dictionary<OperatingMode, OfficialOffsetSnapshot> _snapshots = new()
        {
            [OperatingMode.Office] = OfficialOffsetTests.Snapshot(OperatingMode.Office, 100),
            [OperatingMode.Gaming] = OfficialOffsetTests.Snapshot(OperatingMode.Gaming, 70) with { ActualMode = OperatingMode.Office },
            [OperatingMode.Turbo] = OfficialOffsetTests.Snapshot(OperatingMode.Turbo, 150) with { ActualMode = OperatingMode.Office }
        };
        private long _sequence;

        public int SaveCalls { get; private set; }
        public Func<Task>? BeforeSave { get; set; }
        public Func<OfficialOffsetWrite, CancellationToken, Task<OfficialOffsetWriteResult>>? SaveOverride { get; set; }
        public TaskCompletionSource? SaveEntered { get; set; }
        public TaskCompletionSource? SaveRelease { get; set; }
        public event Action<OfficialOffsetChange>? Changed;

        public void Set(OperatingMode mode, OfficialOffsetSnapshot snapshot) => _snapshots[mode] = snapshot;
        public void Emit(OfficialOffsetChange change) => Changed?.Invoke(change);

        public Task<HardwareResult<OfficialOffsetSnapshot>> ReadAsync(OperatingMode mode, CancellationToken token)
        {
            inner.Current = _snapshots[mode];
            return inner.ReadAsync(mode, token);
        }

        public async Task<OfficialOffsetWriteResult> SaveAsync(OfficialOffsetWrite request, CancellationToken token)
        {
            SaveCalls++;
            var mode = request.Expected.Evidence!.Mode;
            inner.Current = _snapshots[mode];
            SaveEntered?.TrySetResult();
            if (SaveRelease is not null) await SaveRelease.Task.WaitAsync(token);
            if (BeforeSave is not null) await BeforeSave();
            if (SaveOverride is not null) return await SaveOverride(request, token);
            var result = await inner.SaveAsync(request, token);
            if (result.Status == ControlStatus.Success && result.Readback is not null)
                _snapshots[mode] = result.Readback;
            return result;
        }

        public void Change(OperatingMode mode, int offsetMHz, OffsetChangeImpact impact)
        {
            var current = _snapshots[mode];
            var evidence = current.Evidence!;
            var changed = current with
            {
                Evidence = new OfficialOffsetEvidence(evidence.Mode, evidence.ProfileId, evidence.SourceId,
                    evidence.ProtocolRevision, offsetMHz),
                StateToken = $"fixture-external-{++_sequence}"
            };
            _snapshots[mode] = changed;
            inner.Current = changed;
            Changed?.Invoke(new(mode, changed.SessionId, _sequence, impact));
        }

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}

