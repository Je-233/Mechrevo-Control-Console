using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class ModeApplicationTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(MissingOfficialAdapterRejectsApply), ControllerFixture.Case(MissingOfficialAdapterRejectsApply)),
        (nameof(MismatchedOfficialEvidenceRejectsApply), ControllerFixture.Case(MismatchedOfficialEvidenceRejectsApply)),
        (nameof(UntrustedOfficialSnapshotRejectsApply), ControllerFixture.Case(UntrustedOfficialSnapshotRejectsApply)),
        (nameof(OfficialChangeDuringApplyNeverRestores), ControllerFixture.Case(OfficialChangeDuringApplyNeverRestores)),
        (nameof(OfficialChangeAfterWriteNeverRestores), ControllerFixture.Case(OfficialChangeAfterWriteNeverRestores)),
        (nameof(OfficialReadbackChangeAfterWritePreventsPublication), ControllerFixture.Case(OfficialReadbackChangeAfterWritePreventsPublication)),
        (nameof(OfficialOffsetChangeAwayAndBackStillCancelsApply), ControllerFixture.Case(OfficialOffsetChangeAwayAndBackStillCancelsApply)),
        (nameof(NonActiveSaveDoesNotInterruptOtherModeApply), ControllerFixture.Case(NonActiveSaveDoesNotInterruptOtherModeApply)),
        (nameof(DuplicateAndOldOfficialSequencesDoNotInterruptApply), ControllerFixture.Case(DuplicateAndOldOfficialSequencesDoNotInterruptApply)),
        (nameof(RetiredOfficialSessionDoesNotInterruptApply), ControllerFixture.Case(RetiredOfficialSessionDoesNotInterruptApply)),
        (nameof(UnknownOfficialChangeInvalidatesInFlightApply), ControllerFixture.Case(UnknownOfficialChangeInvalidatesInFlightApply)),
        (nameof(InvalidationWhileSuspendedClearsOnlyTargetIntent), ControllerFixture.Case(InvalidationWhileSuspendedClearsOnlyTargetIntent)),
        (nameof(InvalidationFailureBlocksWithoutRestore), ControllerFixture.Case(InvalidationFailureBlocksWithoutRestore)),
        (nameof(InvalidationAllowsSafeClearWhenBlockedButRejectsStopped), ControllerFixture.Case(InvalidationAllowsSafeClearWhenBlockedButRejectsStopped)),
        (nameof(InvalidationClearsIneligibleIntentWithoutRecovery), ControllerFixture.Case(InvalidationClearsIneligibleIntentWithoutRecovery)),
        (nameof(InvalidationWithoutStoreBlocks), ControllerFixture.Case(InvalidationWithoutStoreBlocks)),
        (nameof(SuppliedReportCannotReplaceSavedOfficialEvidence), ControllerFixture.Case(SuppliedReportCannotReplaceSavedOfficialEvidence)),
        (nameof(NonActiveSelectionAndUnenabledEventsDoNothing), ControllerFixture.Case(NonActiveSelectionAndUnenabledEventsDoNothing)),
        (nameof(EnableAndDuplicateEventsAreIdempotent), ControllerFixture.Case(EnableAndDuplicateEventsAreIdempotent)),
        (nameof(EnabledModeReappliesOnlyOnReturn), ControllerFixture.Case(EnabledModeReappliesOnlyOnReturn)),
        (nameof(SuspensionAndStopPreventApplications), ControllerFixture.Case(SuspensionAndStopPreventApplications)),
        (nameof(DisablePersistsOffBeforeUnavailableRecovery), ControllerFixture.Case(DisablePersistsOffBeforeUnavailableRecovery)),
        (nameof(DisableStoreFailureKeepsIntentAndEvidence), ControllerFixture.Case(DisableStoreFailureKeepsIntentAndEvidence)),
        (nameof(DisableDirtyRestoredLocks), ControllerFixture.Case(DisableDirtyRestoredLocks)),
        (nameof(ApplyRollbackDirtyRestoredLocks), ControllerFixture.Case(ApplyRollbackDirtyRestoredLocks)),
        (nameof(DisableRestoresOriginalNotFactory), ControllerFixture.Case(DisableRestoresOriginalNotFactory)),
        (nameof(DisableDoesNotOverwriteExternalChanges), ControllerFixture.Case(DisableDoesNotOverwriteExternalChanges)),
        (nameof(UnknownEventStopsAutomaticRetry), ControllerFixture.Case(UnknownEventStopsAutomaticRetry)),
        (nameof(PersistenceAndReadbackFailuresNeverEnable), ControllerFixture.Case(PersistenceAndReadbackFailuresNeverEnable)),
        (nameof(CorruptSettingsNeverApply), ControllerFixture.Case(CorruptSettingsNeverApply)),
        (nameof(MissingSettingsOnInitializationDoNotBlockExitOrWrite), ControllerFixture.Case(MissingSettingsOnInitializationDoNotBlockExitOrWrite)),
        (nameof(MissingSettingsOnInitializationPreserveRecoveryWarning), ControllerFixture.Case(MissingSettingsOnInitializationPreserveRecoveryWarning)),
        (nameof(ChangedOriginalIsRejectedWithoutWrite), ControllerFixture.Case(ChangedOriginalIsRejectedWithoutWrite)),
        (nameof(CancelledEnableUsesIndependentCleanup), ControllerFixture.Case(CancelledEnableUsesIndependentCleanup)),
        (nameof(ReloadFailureAfterInitializationBlocksAutomaticApply), ControllerFixture.Case(ReloadFailureAfterInitializationBlocksAutomaticApply)),
        (nameof(DisabledIntentAfterInitializationDoesNotApply), ControllerFixture.Case(DisabledIntentAfterInitializationDoesNotApply)),
        (nameof(ChangedEnabledIntentUsesLatestReport), ControllerFixture.Case(ChangedEnabledIntentUsesLatestReport)),
        (nameof(ReloadRevalidatesEnabledReferences), ControllerFixture.Case(ReloadRevalidatesEnabledReferences)),
        (nameof(EnableReloadFailureDoesNotUseCache), ControllerFixture.Case(EnableReloadFailureDoesNotUseCache)),
        (nameof(EnablePreservesLatestOtherModeSettings), ControllerFixture.Case(EnablePreservesLatestOtherModeSettings)),
        (nameof(EnableRequiresDisableForLatestEnabledRun), ControllerFixture.Case(EnableRequiresDisableForLatestEnabledRun)),
        (nameof(DisableReloadFailureKeepsEvidence), ControllerFixture.Case(DisableReloadFailureKeepsEvidence)),
        (nameof(DisableAlreadyClosedIntentDoesNotRestore), ControllerFixture.Case(DisableAlreadyClosedIntentDoesNotRestore)),
        (nameof(DisablePreservesLatestOtherModeSettings), ControllerFixture.Case(DisablePreservesLatestOtherModeSettings)),
        (nameof(DuplicateObservationDuringApplyCompletes), ControllerFixture.Case(DuplicateObservationDuringApplyCompletes)),
        (nameof(DuplicateObservationDuringApplyStillRollsBackFailure), ControllerFixture.Case(DuplicateObservationDuringApplyStillRollsBackFailure)),
        (nameof(RealModeChangeDuringApplyBlocksRecovery), ControllerFixture.Case(RealModeChangeDuringApplyBlocksRecovery)),
        (nameof(DuplicateObservationDoesNotOverwriteExternalState), ControllerFixture.Case(DuplicateObservationDoesNotOverwriteExternalState)),
        (nameof(DuplicateObservationDoesNotHideReadbackConflict), ControllerFixture.Case(DuplicateObservationDoesNotHideReadbackConflict)),
        (nameof(RestartLoadsIntentWithoutClaimingEffective), ControllerFixture.Case(RestartLoadsIntentWithoutClaimingEffective))
    };
    private static async Task MissingSettingsOnInitializationDoNotBlockExitOrWrite()
    {
        var f = new ControllerFixture();
        TestAssert.Equal(ControlStatus.Success, (await f.Modes.InitializeAsync(default)).Status);
        f.Store.LoadStatus = StorageStatus.NotFound;
        TestAssert.Equal(ControlStatus.Unavailable, (await f.Modes.InitializeAsync(default)).Status);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        TestAssert.Throws<OperationCanceledException>(() => f.Modes.InitializeAsync(cancelled.Token).GetAwaiter().GetResult());
        TestAssert.True(f.Modes.Settings is null && f.Modes.ExitBlockReason is null);
        TestAssert.Equal(0, f.Store.Saves);
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Hardware.Restores);
    }

    private static async Task MissingSettingsOnInitializationPreserveRecoveryWarning()
    {
        var f = new ControllerFixture();
        f.Hardware.FailRestore = true;
        var run = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.RecoveryFailed, run.Status);
        var exitReason = f.Modes.ExitBlockReason;
        TestAssert.True(!string.IsNullOrWhiteSpace(exitReason));
        var saves = f.Store.Saves;

        f.Store.LoadStatus = StorageStatus.NotFound;
        TestAssert.Equal(ControlStatus.Unavailable, (await f.Modes.InitializeAsync(default)).Status);
        f.Store.LoadStatus = StorageStatus.Cancelled;
        TestAssert.Throws<OperationCanceledException>(() => f.Modes.InitializeAsync(default).GetAwaiter().GetResult());
        TestAssert.Equal(exitReason, f.Modes.ExitBlockReason);
        TestAssert.True(f.Modes.IsBlocked);
        TestAssert.Equal(saves, f.Store.Saves);
        TestAssert.Equal(1, f.Hardware.Restores);
    }

    private static async Task SuppliedReportCannotReplaceSavedOfficialEvidence()
    {
        foreach (var evidence in new[]
        {
            OfficialOffsetTests.Evidence(profile: "fixture-other-profile"),
            OfficialOffsetTests.Evidence(source: "fixture-other-source"),
            OfficialOffsetTests.Evidence(protocol: "fixture-other-protocol")
        })
        {
            var f = new ControllerFixture();
            var saved = TestData.Report();
            f.Store.Seed(saved);
            var request = saved.Request;
            var supplied = TestData.Copy(saved, request: new ScanRequest(request.RunId, request.Mode,
                request.CpuPowerLimitsW, request.GpuLockedClocksMHz, request.CoreOffsetMHz, evidence));
            TestAssert.True(RecommendationEligibility.Validate(supplied, request.Mode, TestData.Identity,
                TestData.Versions, "fixture-interface-v1").IsEligible);
            var result = await f.Modes.EnableForModeAsync(request.Mode, supplied, default);
            TestAssert.Equal(ControlStatus.Conflict, result.Status);
            TestAssert.Equal(0, f.Hardware.Writes);
            TestAssert.Equal(0, f.Store.Saves);
            TestAssert.True(f.Modes.EffectiveRunId is null);
            TestAssert.Equal(saved, f.Store.Reports[request.RunId]);
            TestAssert.True(f.Store.Settings.Modes.All(mode => mode.EnabledRunId is null));
        }
    }

    private static async Task NonActiveSelectionAndUnenabledEventsDoNothing()
    {
        var f = new ControllerFixture(); var r = TestData.Report(OperatingMode.Gaming); f.Store.Seed(r);
        f.Official.Current = OfficialOffsetTests.Snapshot(OperatingMode.Gaming) with { Evidence = r.Request.OfficialOffset };
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Gaming, r, default);
        TestAssert.Equal(ControlStatus.Conflict, result.Status);
        await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
    }
    private static async Task EnableAndDuplicateEventsAreIdempotent()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        TestAssert.Equal(ControlStatus.Success, (await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default)).Status);
        await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(r.Request.RunId, f.Modes.EffectiveRunId);
        TestAssert.True(f.Store.Settings.Modes.Where(m => m.Mode != OperatingMode.Office).All(m => m.EnabledRunId is null));
    }
    private static async Task EnabledModeReappliesOnlyOnReturn()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        f.Hardware.Current = new(OperatingMode.Gaming, FakeHardwareSession.Original(OperatingMode.Gaming));
        await f.Modes.HandleModeChangedAsync(OperatingMode.Gaming, default);
        TestAssert.Equal(1, f.Hardware.Writes);
        f.Hardware.Current = new(OperatingMode.Office, FakeHardwareSession.Original(OperatingMode.Office));
        await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        TestAssert.Equal(2, f.Hardware.Writes);
    }
    private static async Task SuspensionAndStopPreventApplications()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.SuspendAsync(default); await f.Modes.SuspendAsync(default);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); TestAssert.Equal(0, f.Hardware.Writes);
        await f.Modes.ResumeAsync(default); await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); TestAssert.Equal(0, f.Hardware.Writes);
        await f.Modes.ResumeAsync(default); await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        await Task.WhenAll(f.Modes.StopAsync(), f.Modes.StopAsync());
        await f.Modes.ResumeAsync(default); await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        TestAssert.Equal(1, f.Hardware.Writes);
    }
    private static async Task DisablePersistsOffBeforeUnavailableRecovery()
    {
        for (var i = 0; i < 5; i++)
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
            var before = f.Store.Recovery[r.Request.RunId]; var other = f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Gaming);
            if (i == 0)
            {
                f.Hardware.Current = new(OperatingMode.Gaming, FakeHardwareSession.Original(OperatingMode.Gaming));
                await f.Modes.HandleModeChangedAsync(OperatingMode.Gaming, default);
            }
            if (i == 1) f.Hardware.Capabilities = f.Hardware.Capabilities with { ControlVerified = false };
            if (i == 2) f.Monitor.Available = false;
            if (i == 3) f.Modes.Block("previous hardware failure");
            if (i == 4) await f.Modes.SuspendAsync(default);
            var writes = f.Hardware.Writes; var restores = f.Hardware.Restores;
            var result = await f.Modes.DisableForModeAsync(OperatingMode.Office, default);
            TestAssert.True(result.IntentDisabled && result.Status != ControlStatus.Success);
            TestAssert.Equal(i == 0 ? RecoveryStatus.Conflict : RecoveryStatus.Unavailable, result.Recovery!.Status);
            TestAssert.True(f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId is null);
            TestAssert.Equal(other, f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Gaming));
            TestAssert.Equal(before, f.Store.Recovery[r.Request.RunId]); TestAssert.True(f.Modes.EffectiveRunId is null);
            TestAssert.Equal(writes, f.Hardware.Writes); TestAssert.Equal(restores, f.Hardware.Restores);
            var restarted = new ModeApplicationCoordinator(f.Hardware, f.Monitor, f.Store);
            TestAssert.Equal(ControlStatus.Success, (await restarted.InitializeAsync(default)).Status);
            await restarted.HandleModeChangedAsync(OperatingMode.Office, default);
            TestAssert.Equal(writes, f.Hardware.Writes); TestAssert.Equal(restores, f.Hardware.Restores);
        }
    }
    private static async Task DisableStoreFailureKeepsIntentAndEvidence()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        var settings = f.Store.Settings; var evidence = f.Store.Recovery[r.Request.RunId]; var writes = f.Hardware.Writes;
        f.Store.FailSettings = true;
        var result = await f.Modes.DisableForModeAsync(OperatingMode.Office, default);
        TestAssert.True(!result.IntentDisabled && result.Status == ControlStatus.Failed);
        TestAssert.Equal(RecoveryStatus.NotAttempted, result.Recovery!.Status);
        TestAssert.Equal(settings, f.Store.Settings); TestAssert.Equal(evidence, f.Store.Recovery[r.Request.RunId]);
        TestAssert.Equal(writes, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task DisableDirtyRestoredLocks()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        var evidence = f.Store.Recovery[r.Request.RunId];
        f.Hardware.ScriptedRestore = new(RecoveryStatus.Restored, "readback failed");
        var result = await f.Modes.DisableForModeAsync(OperatingMode.Office, default);
        TestAssert.True(result.IntentDisabled && result.Status == ControlStatus.Failed && f.Modes.IsBlocked);
        TestAssert.Equal(RecoveryStatus.Failed, result.Recovery!.Status); TestAssert.Equal("readback failed", result.Recovery.Reason);
        TestAssert.Equal(RecoveryStatus.Failed, f.Store.Recovery[r.Request.RunId].Result.Status);
        TestAssert.Equal(evidence.OriginalState, f.Store.Recovery[r.Request.RunId].OriginalState);
        TestAssert.Equal(evidence.AppliedState, f.Store.Recovery[r.Request.RunId].AppliedState);
        TestAssert.Equal(f.Hardware.ReadsAtRestore, f.Hardware.TelemetryReads);
        var writes = f.Hardware.Writes; await f.Modes.ResumeAsync(default); await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        TestAssert.Equal(writes, f.Hardware.Writes);
    }
    private static async Task ApplyRollbackDirtyRestoredLocks()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        f.Store.FailSettings = true; f.Hardware.ScriptedRestore = new(RecoveryStatus.Restored, "rollback readback failed");
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        TestAssert.True(result.Status == ControlStatus.Failed && f.Modes.IsBlocked);
        TestAssert.Equal(RecoveryStatus.Failed, f.Store.Recovery[r.Request.RunId].Result.Status);
        TestAssert.True(f.Store.Recovery[r.Request.RunId].Result.Reason!.Contains("rollback readback failed"));
        TestAssert.Equal(f.Hardware.ReadsAtRestore, f.Hardware.TelemetryReads);
        var writes = f.Hardware.Writes; await f.Modes.ResumeAsync(default); await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        TestAssert.Equal(writes, f.Hardware.Writes);
    }
    private static async Task DisableRestoresOriginalNotFactory()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        TestAssert.Equal(ControlStatus.Success, (await f.Modes.DisableForModeAsync(OperatingMode.Office, default)).Status);
        await f.Modes.DisableForModeAsync(OperatingMode.Office, default);
        TestAssert.Equal(1, f.Hardware.Restores); TestAssert.Equal(FakeHardwareSession.Original(OperatingMode.Office), f.Hardware.Current.OpaqueState);
        TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
    }
    private static async Task DisableDoesNotOverwriteExternalChanges()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        f.Hardware.Current = new(OperatingMode.Office, "external-user-value");
        TestAssert.True((await f.Modes.DisableForModeAsync(OperatingMode.Office, default)).Status != ControlStatus.Success);
        TestAssert.Equal("external-user-value", f.Hardware.Current.OpaqueState); TestAssert.Equal(0, f.Hardware.Restores);
        TestAssert.True(f.Modes.IsBlocked);
    }
    private static async Task UnknownEventStopsAutomaticRetry()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        await f.Modes.HandleModeChangedAsync(null, default); await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        TestAssert.Equal(1, f.Hardware.Writes); TestAssert.True(f.Modes.IsBlocked);
    }
    private static async Task PersistenceAndReadbackFailuresNeverEnable()
    {
        for (var i = 0; i < 3; i++)
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            if (i == 0) f.Store.FailSnapshot = true;
            if (i == 1) f.Store.FailSettings = true;
            if (i == 2) f.Hardware.BadReadbackAfterWrite = true;
            var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
            TestAssert.True(result.Status != ControlStatus.Success && f.Modes.EffectiveRunId is null);
            TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
            if (i == 0) TestAssert.Equal(0, f.Hardware.Writes);
        }
    }
    private static async Task CorruptSettingsNeverApply()
    {
        var f = new ControllerFixture(); f.Store.LoadStatus = StorageStatus.Corrupt;
        await f.Modes.InitializeAsync(default); await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.True(f.Modes.IsBlocked);
    }
    private static async Task ChangedOriginalIsRejectedWithoutWrite()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        f.Hardware.Current = new(OperatingMode.Office, "another-original");
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
        TestAssert.True(result.Status != ControlStatus.Success); TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(FakeHardwareSession.Original(OperatingMode.Office), f.Store.Recovery[r.Request.RunId].OriginalState);
    }
    private static async Task CancelledEnableUsesIndependentCleanup()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        using var c = new CancellationTokenSource();
        var enable = f.Modes.EnableForModeAsync(OperatingMode.Office, r, c.Token); await f.Hardware.ApplyEntered.Task; c.Cancel();
        await enable; TestAssert.True(!f.Hardware.RestoreTokenCancelled && f.Modes.EffectiveRunId is null);
    }
    private static async Task ReloadFailureAfterInitializationBlocksAutomaticApply()
    {
        foreach (var status in new[] { StorageStatus.Corrupt, StorageStatus.NotFound, StorageStatus.Failed, StorageStatus.InvalidReference })
        foreach (var atOriginal in new[] { true, false })
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
            TestAssert.Equal(ControlStatus.Success, (await f.Modes.InitializeAsync(default)).Status);
            if (atOriginal) f.Hardware.Current = new(OperatingMode.Office, FakeHardwareSession.Original(OperatingMode.Office));
            var settings = f.Store.Settings; var evidence = f.Store.Recovery[r.Request.RunId]; var saves = f.Store.Saves;
            f.Store.LoadStatus = status;
            var result = await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
            TestAssert.Equal(ControlStatus.Failed, result.Status);
            TestAssert.True(f.Modes.IsBlocked && f.Modes.EffectiveRunId is null && f.Modes.Settings is null);
            TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
            TestAssert.Equal(saves, f.Store.Saves); TestAssert.Equal(settings, f.Store.Settings);
            TestAssert.Equal(evidence, f.Store.Recovery[r.Request.RunId]);
            f.Store.LoadStatus = StorageStatus.Success;
            await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
            TestAssert.Equal(1, f.Hardware.Writes); TestAssert.True(f.Modes.IsBlocked);
        }
    }
    private static async Task DisabledIntentAfterInitializationDoesNotApply()
    {
        foreach (var atOriginal in new[] { true, false })
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Modes.InitializeAsync(default);
            var c = f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office);
            f.Store.Settings = f.Store.Settings.WithMode(new(c.Mode, c.CpuPowerLimitsW, c.GpuLockedClocksMHz, c.CoreOffsetMHz));
            if (atOriginal) f.Hardware.Current = new(OperatingMode.Office, FakeHardwareSession.Original(OperatingMode.Office));
            var saves = f.Store.Saves; var evidence = f.Store.Recovery[r.Request.RunId];
            TestAssert.Equal(ControlStatus.Success, (await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default)).Status);
            TestAssert.True(!f.Modes.IsBlocked && f.Modes.EffectiveRunId is null);
            TestAssert.True(f.Modes.Settings!.Modes.Single(m => m.Mode == c.Mode).EnabledRunId is null);
            TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
            TestAssert.Equal(saves, f.Store.Saves); TestAssert.Equal(evidence, f.Store.Recovery[r.Request.RunId]);
        }
    }
    private static async Task ChangedEnabledIntentUsesLatestReport()
    {
        foreach (var restored in new[] { true, false })
        {
            var f = new ControllerFixture(); var first = TestData.Report(); f.Store.Seed(first);
            await f.Modes.EnableForModeAsync(OperatingMode.Office, first, default); await f.Modes.InitializeAsync(default);
            if (restored) TestAssert.Equal(RecoveryStatus.Restored, (await f.Modes.DisableForModeAsync(OperatingMode.Office, default)).Recovery!.Status);
            var latest = TestData.Report(); f.Store.Seed(latest);
            f.Store.Recovery[latest.Request.RunId] = new(1, latest.Request.RunId, OperatingMode.Office, latest.Identity,
                FakeHardwareSession.Original(OperatingMode.Office), "previous-applied-office", new(RecoveryStatus.Restored));
            f.Store.Settings = f.Store.Settings.WithMode(new(OperatingMode.Office, latest.Request.CpuPowerLimitsW,
                latest.Request.GpuLockedClocksMHz, latest.Request.CoreOffsetMHz, latest.Request.RunId));
            f.Hardware.Current = new(OperatingMode.Office, FakeHardwareSession.Original(OperatingMode.Office));
            var result = await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
            TestAssert.Equal(restored ? ControlStatus.Success : ControlStatus.Unavailable, result.Status);
            TestAssert.Equal(restored ? latest.Request.RunId : (Guid?)null, f.Modes.EffectiveRunId);
            TestAssert.Equal(restored ? 2 : 1, f.Hardware.Writes);
            if (!restored) TestAssert.True(result.Reason!.Contains(first.Request.RunId.ToString()));
        }
    }
    private static async Task ReloadRevalidatesEnabledReferences()
    {
        for (var i = 0; i < 4; i++)
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Modes.InitializeAsync(default);
            if (i == 0) f.Store.Reports.Remove(r.Request.RunId);
            if (i == 1)
            {
                var record = f.Store.Recovery[r.Request.RunId];
                f.Store.Recovery[r.Request.RunId] = new(1, record.RunId, record.Mode, record.Identity,
                    record.OriginalState, record.AppliedState, new(RecoveryStatus.Failed, "external recovery failure"));
            }
            if (i == 2) f.Store.Settings = f.Store.Settings.WithMode(new(OperatingMode.Office,
                r.Request.CpuPowerLimitsW, r.Request.GpuLockedClocksMHz, r.Request.CoreOffsetMHz + 1, r.Request.RunId));
            if (i == 3) f.Store.Source = null;
            var saves = f.Store.Saves;
            var result = await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
            TestAssert.True(result.Status != ControlStatus.Success && f.Modes.IsBlocked);
            TestAssert.True(f.Modes.EffectiveRunId is null && f.Modes.Settings is null);
            TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores); TestAssert.Equal(saves, f.Store.Saves);
        }
    }
    private static async Task EnableReloadFailureDoesNotUseCache()
    {
        foreach (var status in new[] { StorageStatus.Corrupt, StorageStatus.NotFound })
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            await f.Modes.InitializeAsync(default); f.Store.LoadStatus = status;
            var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default);
            TestAssert.Equal(ControlStatus.Failed, result.Status);
            TestAssert.True(f.Modes.IsBlocked && f.Modes.Settings is null && f.Modes.EffectiveRunId is null);
            TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Store.Saves);
        }
    }
    private static async Task EnablePreservesLatestOtherModeSettings()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r); await f.Modes.InitializeAsync(default);
        var other = new ModeConfiguration(OperatingMode.Gaming, new double[] { 30 }, new[] { 900 }, 7);
        f.Store.Settings = f.Store.Settings.WithMode(other);
        TestAssert.Equal(ControlStatus.Success, (await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default)).Status);
        TestAssert.Equal(other, f.Store.Settings.Modes.Single(m => m.Mode == other.Mode));
        TestAssert.Equal(r.Request.RunId, f.Modes.EffectiveRunId);
    }
    private static async Task EnableRequiresDisableForLatestEnabledRun()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r); await f.Modes.InitializeAsync(default);
        var other = TestData.Report(); f.Store.Seed(other);
        f.Store.Recovery[other.Request.RunId] = new(1, other.Request.RunId, OperatingMode.Office, other.Identity,
            FakeHardwareSession.Original(OperatingMode.Office), "other-applied-office", new(RecoveryStatus.Restored));
        f.Store.Settings = f.Store.Settings.WithMode(new(OperatingMode.Office, other.Request.CpuPowerLimitsW,
            other.Request.GpuLockedClocksMHz, other.Request.CoreOffsetMHz, other.Request.RunId));
        TestAssert.Equal(ControlStatus.Conflict, (await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default)).Status);
        TestAssert.Equal(other.Request.RunId, f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Store.Saves);
    }
    private static async Task DisableReloadFailureKeepsEvidence()
    {
        foreach (var status in new[] { StorageStatus.Corrupt, StorageStatus.NotFound })
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Modes.InitializeAsync(default);
            var settings = f.Store.Settings; var record = f.Store.Recovery[r.Request.RunId]; var saves = f.Store.Saves;
            f.Store.LoadStatus = status;
            var result = await f.Modes.DisableForModeAsync(OperatingMode.Office, default);
            TestAssert.True(result.Status == ControlStatus.Failed && !result.IntentDisabled && f.Modes.IsBlocked);
            TestAssert.Equal(RecoveryStatus.NotAttempted, result.Recovery!.Status);
            TestAssert.True(f.Modes.Settings is null && f.Modes.EffectiveRunId is null);
            TestAssert.Equal(settings, f.Store.Settings); TestAssert.Equal(record, f.Store.Recovery[r.Request.RunId]);
            TestAssert.Equal(saves, f.Store.Saves); TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
        }
    }
    private static async Task DisableAlreadyClosedIntentDoesNotRestore()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Modes.InitializeAsync(default);
        var c = f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office);
        f.Store.Settings = f.Store.Settings.WithMode(new(c.Mode, c.CpuPowerLimitsW, c.GpuLockedClocksMHz, c.CoreOffsetMHz));
        var saves = f.Store.Saves; var record = f.Store.Recovery[r.Request.RunId]; var current = f.Hardware.Current;
        var result = await f.Modes.DisableForModeAsync(OperatingMode.Office, default);
        TestAssert.True(result.Status == ControlStatus.Success && result.IntentDisabled && f.Modes.EffectiveRunId is null);
        TestAssert.Equal(RecoveryStatus.NotAttempted, result.Recovery!.Status);
        TestAssert.Equal(saves, f.Store.Saves); TestAssert.Equal(0, f.Hardware.Restores);
        TestAssert.Equal(record, f.Store.Recovery[r.Request.RunId]); TestAssert.Equal(current, f.Hardware.Current);
    }
    private static async Task DisablePreservesLatestOtherModeSettings()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Modes.InitializeAsync(default);
        var other = new ModeConfiguration(OperatingMode.Turbo, new double[] { 40 }, new[] { 1100 }, -3);
        f.Store.Settings = f.Store.Settings.WithMode(other);
        var result = await f.Modes.DisableForModeAsync(OperatingMode.Office, default);
        TestAssert.True(result.Status == ControlStatus.Success && result.IntentDisabled);
        TestAssert.Equal(RecoveryStatus.Restored, result.Recovery!.Status);
        TestAssert.Equal(other, f.Store.Settings.Modes.Single(m => m.Mode == other.Mode));
        TestAssert.True(f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId is null);
    }
    private static async Task DuplicateObservationDuringApplyCompletes()
    {
        foreach (var observedBefore in new[] { false, true })
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            if (observedBefore) await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
            f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
            var enable = f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Hardware.ApplyEntered.Task;
            var duplicate = f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
            TestAssert.True(!duplicate.IsCompleted);
            f.Hardware.ApplyRelease.TrySetResult();
            TestAssert.Equal(ControlStatus.Success, (await enable).Status);
            TestAssert.Equal(ControlStatus.Success, (await duplicate).Status);
            TestAssert.True(!f.Modes.IsBlocked); TestAssert.Equal(r.Request.RunId, f.Modes.EffectiveRunId);
            TestAssert.Equal(r.Request.RunId, f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId);
            TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
        }
    }
    private static async Task DuplicateObservationDuringApplyStillRollsBackFailure()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r); f.Store.FailSettings = true;
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var enable = f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Hardware.ApplyEntered.Task;
        var duplicate = f.Modes.HandleModeChangedAsync(OperatingMode.Office, default); f.Hardware.ApplyRelease.TrySetResult();
        TestAssert.Equal(ControlStatus.Failed, (await enable).Status); await duplicate;
        TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(1, f.Hardware.Restores);
        TestAssert.Equal(FakeHardwareSession.Original(OperatingMode.Office), f.Hardware.Current.OpaqueState);
        TestAssert.Equal(RecoveryStatus.Restored, f.Store.Recovery[r.Request.RunId].Result.Status);
        TestAssert.True(!f.Hardware.RestoreTokenCancelled && f.Modes.IsBlocked && f.Modes.EffectiveRunId is null);
        TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
    }
    private static async Task RealModeChangeDuringApplyBlocksRecovery()
    {
        foreach (var changed in new OperatingMode?[] { OperatingMode.Gaming, null, (OperatingMode)999 })
        foreach (var returnBeforeRelease in new[] { false, true })
        {
            var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
            f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
            var enable = f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Hardware.ApplyEntered.Task;
            f.Hardware.Current = new(changed, "external-mode-state");
            var notification = f.Modes.HandleModeChangedAsync(changed, default);
            Task<ControlResult>? returned = null;
            if (returnBeforeRelease)
            {
                f.Hardware.Current = new(OperatingMode.Office, FakeHardwareSession.Original(OperatingMode.Office));
                returned = f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
            }
            var external = f.Hardware.Current;
            f.Hardware.ApplyRelease.TrySetResult();
            TestAssert.Equal(ControlStatus.Conflict, (await enable).Status); await notification;
            if (returned is not null) await returned;
            TestAssert.True(f.Modes.IsBlocked && f.Modes.EffectiveRunId is null);
            TestAssert.Equal(RecoveryStatus.Conflict, f.Store.Recovery[r.Request.RunId].Result.Status);
            TestAssert.Equal(0, f.Hardware.Restores);
            TestAssert.Equal(returnBeforeRelease ? 1 : 0, f.Hardware.Writes);
            if (!returnBeforeRelease) TestAssert.Equal(external, f.Hardware.Current);
            TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
            var writes = f.Hardware.Writes; await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default);
            TestAssert.Equal(writes, f.Hardware.Writes);
        }
    }
    private static async Task DuplicateObservationDoesNotOverwriteExternalState()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var enable = f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Hardware.ApplyEntered.Task;
        f.Hardware.Current = new(OperatingMode.Office, "external-user-state");
        var duplicate = f.Modes.HandleModeChangedAsync(OperatingMode.Office, default); f.Hardware.ApplyRelease.TrySetResult();
        TestAssert.Equal(ControlStatus.Conflict, (await enable).Status); await duplicate;
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(1, f.Hardware.Restores);
        TestAssert.Equal("external-user-state", f.Hardware.Current.OpaqueState);
        TestAssert.Equal(RecoveryStatus.Conflict, f.Store.Recovery[r.Request.RunId].Result.Status);
        TestAssert.True(f.Modes.IsBlocked && f.Modes.EffectiveRunId is null);
    }
    private static async Task DuplicateObservationDoesNotHideReadbackConflict()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var enable = f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Hardware.ApplyEntered.Task;
        f.Hardware.BadReadbackAfterWrite = true;
        var duplicate = f.Modes.HandleModeChangedAsync(OperatingMode.Office, default); f.Hardware.ApplyRelease.TrySetResult();
        TestAssert.Equal(ControlStatus.Conflict, (await enable).Status); await duplicate;
        TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(1, f.Hardware.Restores);
        TestAssert.Equal(RecoveryStatus.Conflict, f.Store.Recovery[r.Request.RunId].Result.Status);
        TestAssert.True(f.Modes.IsBlocked && f.Modes.EffectiveRunId is null);
        TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
    }
    private static async Task RestartLoadsIntentWithoutClaimingEffective()
    {
        var f = new ControllerFixture(); var r = TestData.Report(); f.Store.Seed(r);
        await f.Modes.EnableForModeAsync(OperatingMode.Office, r, default); await f.Modes.StopAsync();
        var modes = new ModeApplicationCoordinator(f.Hardware, f.Monitor, f.Store, f.Official);
        await modes.InitializeAsync(default); TestAssert.True(modes.EffectiveRunId is null);
        await modes.HandleModeChangedAsync(OperatingMode.Office, default);
        TestAssert.Equal(r.Request.RunId, modes.EffectiveRunId);
    }
    private static async Task MissingOfficialAdapterRejectsApply()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        var modes = new ModeApplicationCoordinator(f.Hardware, f.Monitor, f.Store);
        var result = await modes.EnableForModeAsync(OperatingMode.Office, report, default);
        TestAssert.Equal(ControlStatus.Unavailable, result.Status);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task MismatchedOfficialEvidenceRejectsApply()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Official.Current = f.Official.Current with { Evidence = OfficialOffsetTests.Evidence(profile: "fixture-wrong-profile") };
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, report, default);
        TestAssert.Equal(ControlStatus.Conflict, result.Status);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task UntrustedOfficialSnapshotRejectsApply()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Official.Current = f.Official.Current with { IsFresh = false };
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, report, default);
        TestAssert.Equal(ControlStatus.Unavailable, result.Status);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task OfficialChangeDuringApplyNeverRestores()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Hardware.OfficialOffset = () => f.Official.Current.Evidence;
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var applying = f.Modes.EnableForModeAsync(OperatingMode.Office, report, default); await f.Hardware.ApplyEntered.Task;
        f.Official.Current = f.Official.Current with { Evidence = OfficialOffsetTests.Evidence(offset: 15), StateToken = "fixture-after-external-offset-change" };
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, f.Official.Current.SessionId, 1, OffsetChangeImpact.ActiveStateChanged));
        f.Hardware.ApplyRelease.TrySetResult();
        TestAssert.Equal(ControlStatus.Conflict, (await applying).Status);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
        TestAssert.True(f.Modes.IsBlocked && f.Modes.EffectiveRunId is null);
    }
    private static async Task OfficialChangeAfterWriteNeverRestores()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Hardware.OfficialOffset = () => f.Official.Current.Evidence;
        HardwareSnapshot? written = null;
        f.Hardware.AfterApplyWrite = () =>
        {
            written = f.Hardware.Current;
            f.Official.Current = f.Official.Current with { Evidence = OfficialOffsetTests.Evidence(offset: 20) };
            f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, f.Official.Current.SessionId, 3, OffsetChangeImpact.ActiveStateChanged));
        };
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, report, default);
        TestAssert.Equal(ControlStatus.Conflict, result.Status);
        TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
        TestAssert.Equal(written, f.Hardware.Current);
        TestAssert.Equal(RecoveryStatus.Conflict, f.Store.Recovery[report.Request.RunId].Result.Status);
        TestAssert.True(f.Modes.IsBlocked && f.Modes.EffectiveRunId is null);
    }
    private static async Task OfficialReadbackChangeAfterWritePreventsPublication()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Hardware.OfficialOffset = () => f.Official.Current.Evidence;
        f.Hardware.AfterApplyWrite = () => f.Official.Current = f.Official.Current with { Evidence = OfficialOffsetTests.Evidence(offset: 25) };
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, report, default);
        TestAssert.Equal(ControlStatus.Conflict, result.Status);
        TestAssert.True(f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId is null);
        TestAssert.Equal(1, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task OfficialOffsetChangeAwayAndBackStillCancelsApply()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var applying = f.Modes.EnableForModeAsync(OperatingMode.Office, report, default); await f.Hardware.ApplyEntered.Task;
        var original = f.Official.Current;
        f.Official.Current = original with { Evidence = OfficialOffsetTests.Evidence(offset: 15), StateToken = "fixture-away" };
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, f.Official.Current.SessionId, 10, OffsetChangeImpact.ActiveStateChanged));
        f.Official.Current = original with { StateToken = "fixture-back" };
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, f.Official.Current.SessionId, 11, OffsetChangeImpact.ActiveStateChanged));
        f.Hardware.ApplyRelease.TrySetResult();
        TestAssert.Equal(ControlStatus.Conflict, (await applying).Status);
        TestAssert.True(f.Modes.IsBlocked && f.Modes.EffectiveRunId is null);
        TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task NonActiveSaveDoesNotInterruptOtherModeApply()
    {
        var f = new ControllerFixture(); var report = TestData.Report(OperatingMode.Gaming); f.Store.Seed(report);
        f.Official.Current = OfficialOffsetTests.Snapshot(OperatingMode.Gaming) with { Evidence = report.Request.OfficialOffset };
        f.Hardware.Current = new(OperatingMode.Gaming, FakeHardwareSession.Original(OperatingMode.Gaming));
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var applying = f.Modes.EnableForModeAsync(OperatingMode.Gaming, report, default); await f.Hardware.ApplyEntered.Task;
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, f.Official.Current.SessionId, 1, OffsetChangeImpact.NonActiveSavedOnly));
        f.Hardware.ApplyRelease.TrySetResult();
        TestAssert.Equal(ControlStatus.Success, (await applying).Status);
        TestAssert.Equal(report.Request.RunId, f.Modes.EffectiveRunId); TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task DuplicateAndOldOfficialSequencesDoNotInterruptApply()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report); var session = f.Official.Current.SessionId;
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, session, 2, OffsetChangeImpact.ActiveStateChanged));
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, session, 2, OffsetChangeImpact.ActiveStateChanged));
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, session, 1, OffsetChangeImpact.ActiveStateChanged));
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, report, default);
        TestAssert.Equal(ControlStatus.Success, result.Status); TestAssert.Equal(1, f.Hardware.Writes);
    }
    private static async Task RetiredOfficialSessionDoesNotInterruptApply()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Official.Current = f.Official.Current with { SessionId = "fixture-live-session" };
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, "fixture-live-session", 1, OffsetChangeImpact.ActiveStateChanged));
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, "fixture-retired-session", 100, OffsetChangeImpact.ActiveStateChanged));
        f.Modes.ObserveOfficialOffsetChange(new(OperatingMode.Office, "fixture-retired-session", 101, OffsetChangeImpact.ActiveStateChanged));
        var result = await f.Modes.EnableForModeAsync(OperatingMode.Office, report, default);
        TestAssert.Equal(ControlStatus.Success, result.Status); TestAssert.Equal(1, f.Hardware.Writes);
    }
    private static async Task UnknownOfficialChangeInvalidatesInFlightApply()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var applying = f.Modes.EnableForModeAsync(OperatingMode.Office, report, default); await f.Hardware.ApplyEntered.Task;
        f.Modes.ObserveOfficialOffsetChange(new(null, f.Official.Current.SessionId, 1, OffsetChangeImpact.Unknown));
        f.Hardware.ApplyRelease.TrySetResult();
        TestAssert.Equal(ControlStatus.Conflict, (await applying).Status);
        TestAssert.Equal(0, f.Hardware.Restores); TestAssert.True(f.Modes.IsBlocked);
    }
    private static async Task InvalidationWhileSuspendedClearsOnlyTargetIntent()
    {
        var f = new ControllerFixture(); var office = TestData.Report(OperatingMode.Office); var gaming = TestData.Report(OperatingMode.Gaming);
        f.Store.Seed(office); f.Store.Seed(gaming);
        f.Store.Settings = f.Store.Settings
            .WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 1, office.Request.RunId))
            .WithMode(new(OperatingMode.Gaming, new double[] { 55 }, new[] { 1300 }, 2, gaming.Request.RunId));
        var other = f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Gaming);
        await f.Modes.SuspendAsync(default);
        var result = await f.Modes.InvalidateRecommendationForModeAsync(OperatingMode.Office, "fixture official change", default);
        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.True(f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId is null);
        TestAssert.Equal(other, f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Gaming));
        TestAssert.Equal(0, f.Hardware.Restores); TestAssert.True(!f.Modes.IsBlocked);
    }
    private static async Task InvalidationFailureBlocksWithoutRestore()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Store.Settings = f.Store.Settings.WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, report.Request.RunId));
        f.Store.FailSettings = true;
        var result = await f.Modes.InvalidateRecommendationForModeAsync(OperatingMode.Office, "fixture change", default);
        TestAssert.Equal(ControlStatus.Failed, result.Status); TestAssert.True(f.Modes.IsBlocked);
        TestAssert.Equal(report.Request.RunId, f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId);
        TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task InvalidationAllowsSafeClearWhenBlockedButRejectsStopped()
    {
        var blocked = new ControllerFixture();
        var report = TestData.Report(); blocked.Store.Seed(report);
        blocked.Store.Settings = blocked.Store.Settings.WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, report.Request.RunId));
        blocked.Modes.Block("fixture blocked");
        var cleared = await blocked.Modes.InvalidateRecommendationForModeAsync(OperatingMode.Office, "fixture change", default);
        TestAssert.Equal(ControlStatus.Success, cleared.Status);
        TestAssert.True(blocked.Store.Settings.Modes.Single(mode => mode.Mode == OperatingMode.Office).EnabledRunId is null);
        TestAssert.True(blocked.Modes.IsBlocked);
        TestAssert.Equal(0, blocked.Hardware.Restores);

        var stopped = new ControllerFixture();
        await stopped.Modes.StopAsync();
        var rejected = await stopped.Modes.InvalidateRecommendationForModeAsync(OperatingMode.Office, "fixture change", default);
        TestAssert.True(rejected.Status != ControlStatus.Success);
    }
    private static async Task InvalidationClearsIneligibleIntentWithoutRecovery()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Store.Settings = f.Store.Settings.WithMode(new(OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, report.Request.RunId));
        f.Store.Reports[report.Request.RunId] = TestData.Copy(report, status: RunStatus.Failed);
        var result = await f.Modes.InvalidateRecommendationForModeAsync(OperatingMode.Office, "fixture ineligible", default);
        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.True(f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId is null);
        TestAssert.Equal(0, f.Hardware.Restores);
    }
    private static async Task InvalidationWithoutStoreBlocks()
    {
        var modes = new ModeApplicationCoordinator(new UnavailableHardwareSession(), new UnavailableRecoveryMonitor(), null);
        var result = await modes.InvalidateRecommendationForModeAsync(OperatingMode.Office, "fixture missing store", default);
        TestAssert.Equal(ControlStatus.Unavailable, result.Status); TestAssert.True(modes.IsBlocked);
    }}


