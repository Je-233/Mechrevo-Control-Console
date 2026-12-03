using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class ControllerTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(CancelledUnknownOfficialOffsetReturnsFailedWithoutWrite), ControllerFixture.Case(CancelledUnknownOfficialOffsetReturnsFailedWithoutWrite)),
        (nameof(UnknownOfficialOffsetNeverAcquiresControlOrMeasures), ControllerFixture.Case(UnknownOfficialOffsetNeverAcquiresControlOrMeasures)),
        (nameof(MissingGatesNeverWriteOrMeasure), ControllerFixture.Case(MissingGatesNeverWriteOrMeasure)),
        (nameof(UnknownProductionDoesNotSaveOrRun), ControllerFixture.Case(UnknownProductionDoesNotSaveOrRun)),
        (nameof(CompleteSequenceMatchesEligibility), ControllerFixture.Case(CompleteSequenceMatchesEligibility)),
        (nameof(SingleAxisScansAndRetestsKeepCapturedBaseline), ControllerFixture.Case(SingleAxisScansAndRetestsKeepCapturedBaseline)),
        (nameof(UnconfirmedScanBaselineNeverWritesOrRuns), ControllerFixture.Case(UnconfirmedScanBaselineNeverWritesOrRuns)),
        (nameof(NewRunChecksUnreferencedRecoveryBeforeControl), ControllerFixture.Case(NewRunChecksUnreferencedRecoveryBeforeControl)),
        (nameof(RunStoreCannotChangeBeforeRecoveryHistoryCheck), ControllerFixture.Case(RunStoreCannotChangeBeforeRecoveryHistoryCheck)),
        (nameof(RunStoreStaysFixedThroughReportPublication), ControllerFixture.Case(RunStoreStaysFixedThroughReportPublication)),
        (nameof(FixedStoreConstructorUsesInjectedHistoryAndReports), ControllerFixture.Case(FixedStoreConstructorUsesInjectedHistoryAndReports)),
        (nameof(FixedStoreConstructorKeepsExplicitNullUnavailable), ControllerFixture.Case(FixedStoreConstructorKeepsExplicitNullUnavailable)),
        (nameof(RejectedRunIdDoesNotCreateRecoveryEvidence), ControllerFixture.Case(RejectedRunIdDoesNotCreateRecoveryEvidence)),
        (nameof(UnissuedFirstWriteDuringModeChangeNeedsNoRestore), ControllerFixture.Case(UnissuedFirstWriteDuringModeChangeNeedsNoRestore)),
        (nameof(ReportSaveFailurePreservesKnownRecovery), ControllerFixture.Case(ReportSaveFailurePreservesKnownRecovery)),
        (nameof(CancellationAndStopRestoreOnce), ControllerFixture.Case(CancellationAndStopRestoreOnce)),
        (nameof(StopBeforeFirstOrSecondWriteKeepsKnownState), ControllerFixture.Case(StopBeforeFirstOrSecondWriteKeepsKnownState)),
        (nameof(CancelWithUnconfirmedWriteDoesNotForceRestore), ControllerFixture.Case(CancelWithUnconfirmedWriteDoesNotForceRestore)),
        (nameof(MeasurementCancellationResultMatchesUserStop), ControllerFixture.Case(MeasurementCancellationResultMatchesUserStop)),
        (nameof(DuplicateStartIsRejected), ControllerFixture.Case(DuplicateStartIsRejected)),
        (nameof(SnapshotSaveFailurePreventsWrite), ControllerFixture.Case(SnapshotSaveFailurePreventsWrite)),
        (nameof(BenchmarkAndSensorFailuresAbort), ControllerFixture.Case(BenchmarkAndSensorFailuresAbort)),
        (nameof(DirtyRestoredLocksWithoutResume), ControllerFixture.Case(DirtyRestoredLocksWithoutResume)),
        (nameof(RestoreFailureLocksFurtherWork), ControllerFixture.Case(RestoreFailureLocksFurtherWork)),
        (nameof(ExternalModeDoesNotForceRestore), ControllerFixture.Case(ExternalModeDoesNotForceRestore)),
        (nameof(LateCompletionCannotPublishSuccess), ControllerFixture.Case(LateCompletionCannotPublishSuccess)),
        (nameof(PowerInterruptionLocksApplication), ControllerFixture.Case(PowerInterruptionLocksApplication)),
        (nameof(CancelBeforeReportCommitDoesNotPublishCompleted), ControllerFixture.Case(CancelBeforeReportCommitDoesNotPublishCompleted)),
        (nameof(CancelAfterReportCommitKeepsSavedHistoryButBlocksEnable), ControllerFixture.Case(CancelAfterReportCommitKeepsSavedHistoryButBlocksEnable)),
        (nameof(ReportFailureHasNoNewRecommendation), ControllerFixture.Case(ReportFailureHasNoNewRecommendation)),
        (nameof(HighestAndSweetSpotAreRetested), ControllerFixture.Case(HighestAndSweetSpotAreRetested)),
        (nameof(SuspendDrainsApplicationBeforeSnapshot), ControllerFixture.Case(SuspendDrainsApplicationBeforeSnapshot)),
        (nameof(RunDrainsOffsetCommitBeforeSnapshot), ControllerFixture.Case(RunDrainsOffsetCommitBeforeSnapshot)),
        (nameof(ChangedOfficialOffsetRejectsFrozenRequestBeforeHardware), ControllerFixture.Case(ChangedOfficialOffsetRejectsFrozenRequestBeforeHardware)),
        (nameof(ChangedOfficialProvenanceOrModeRejectsBeforeHardware), ControllerFixture.Case(ChangedOfficialProvenanceOrModeRejectsBeforeHardware)),
        (nameof(MissingOffsetCoordinatorRejectsMeasurement), ControllerFixture.Case(MissingOffsetCoordinatorRejectsMeasurement)),
        (nameof(ActiveOrUnknownOfficialChangeAbortsAndStaysLatched), ControllerFixture.Case(ActiveOrUnknownOfficialChangeAbortsAndStaysLatched)),
        (nameof(OfficialChangeThenRevertDoesNotPublishCompleted), ControllerFixture.Case(OfficialChangeThenRevertDoesNotPublishCompleted)),
        (nameof(NonActiveSavedOnlyDoesNotAbortRun), ControllerFixture.Case(NonActiveSavedOnlyDoesNotAbortRun)),
        (nameof(OfficialChangeDuringAnyRunStageCannotPublishCompleted), ControllerFixture.Case(OfficialChangeDuringAnyRunStageCannotPublishCompleted)),
        (nameof(OfficialChangeDuringReportSaveCannotPublishCompleted), ControllerFixture.Case(OfficialChangeDuringReportSaveCannotPublishCompleted)),
    };
    private static async Task CancelledUnknownOfficialOffsetReturnsFailedWithoutWrite()
    {
        var f = new ControllerFixture();
        var request = new ScanRequest(Guid.NewGuid(), OperatingMode.Office, new[] { 45d }, new[] { 1200 });
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var result = await f.Controller.StartAsync(request, cancellation.Token);
        TestAssert.Equal(RunStatus.Failed, result.Status);
        TestAssert.Equal(RunReport.CurrentFormatVersion, result.FormatVersion);
        TestAssert.True(result.Request.OfficialOffset is null && !string.IsNullOrWhiteSpace(result.StatusReason));
        TestAssert.True(result.CpuRecommendation is null && result.GpuRecommendation is null);
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Runner.Calls);
    }

    private static async Task UnknownOfficialOffsetNeverAcquiresControlOrMeasures()
    {
        var f = new ControllerFixture();
        var request = new ScanRequest(Guid.NewGuid(), OperatingMode.Office, new[] { 45d }, new[] { 1200 });
        var result = await f.Controller.StartAsync(request, default);
        TestAssert.Equal(RunStatus.Failed, result.Status);
        TestAssert.Equal(RunReport.CurrentFormatVersion, result.FormatVersion);
        TestAssert.True(result.Request.OfficialOffset is null);
        TestAssert.True(result.CpuRecommendation is null && result.GpuRecommendation is null);
        TestAssert.Equal(0, f.Hardware.CapabilityReads);
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Runner.Calls);
    }

    private static async Task MissingGatesNeverWriteOrMeasure()
    {
        for (var i = 0; i < 10; i++)
        {
            var f = new ControllerFixture();
            switch (i)
            {
                case 0: f.Hardware.Capabilities = f.Hardware.Capabilities with { ControlVerified = false }; break;
                case 1: f.Hardware.Capabilities = f.Hardware.Capabilities with { TelemetryVerified = false }; break;
                case 2: f.Hardware.Capabilities = f.Hardware.Capabilities with { RecoveryVerified = false }; break;
                case 3: f.Hardware.Capabilities = f.Hardware.Capabilities with { ModeMappingVerified = false }; break;
                case 4: f.Hardware.Capabilities = f.Hardware.Capabilities with { ConcurrencyVerified = false }; break;
                case 5: f.Monitor.Available = false; break;
                case 6: f.Runner.Available = false; break;
                case 7: f.Hardware.RejectRequest = true; break;
                case 8: f.Hardware.FailCapture = true; break;
                case 9: f.Hardware.Current = new(null, "unknown"); break;
            }
            var r = await f.Controller.StartAsync(f.Request(), default);
            TestAssert.True(r.Status != RunStatus.Completed && r.CpuRecommendation is null);
            TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Runner.Calls);
        }
    }
    private static async Task UnknownProductionDoesNotSaveOrRun()
    {
        var store = new MemoryPerformanceStore { Source = null };
        var hardware = new UnavailableHardwareSession();
        var monitor = new UnavailableRecoveryMonitor();
        var modes = new ModeApplicationCoordinator(hardware, monitor, store);
        var controller = new RunController(hardware, new UnavailableBenchmarkRunner(), monitor, modes, store);
        var r = await controller.StartAsync(new ControllerFixture().Request(), default);
        TestAssert.Equal(RunStatus.Failed, r.Status); TestAssert.Equal(0, store.Saves);
        TestAssert.True(r.Identity.MachineModel is null);
    }
    private static async Task CompleteSequenceMatchesEligibility()
    {
        var f = new ControllerFixture(); var phases = new List<RunPhase>();
        f.Runner.Script = (q, t) => { phases.Add(f.Controller.Phase); return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success, TestData.Point(q.Scan.RunId, q.Kind))); };
        var request = f.Request();
        var r = await f.Controller.StartAsync(request, default);
        TestAssert.Equal(RunStatus.Completed, r.Status);
        TestAssert.Equal(RunReport.CurrentFormatVersion, r.FormatVersion);
        TestAssert.Equal(request.OfficialOffset, r.Request.OfficialOffset);
        TestAssert.True(phases.SequenceEqual(new[] { RunPhase.CpuScan, RunPhase.GpuScan, RunPhase.CandidateRetest, RunPhase.CandidateRetest, RunPhase.CombinedValidation, RunPhase.CombinedValidation }));
        TestAssert.True(RecommendationEligibility.Validate(r, r.Request.Mode, TestData.Identity, TestData.Versions, "fixture-interface-v1").IsEligible);
        TestAssert.True(f.Controller.Phase == RunPhase.Completed && f.Hardware.Restores == 1 && f.Runner.Calls == 6);
        TestAssert.Equal(FakeHardwareSession.Original(OperatingMode.Office), f.Hardware.Current.OpaqueState);
        TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
    }
    private static async Task SingleAxisScansAndRetestsKeepCapturedBaseline()
    {
        var f = new ControllerFixture(); f.Hardware.CapturedCpuPowerLimitW = 63; f.Hardware.CapturedGpuLockedClockMHz = 1470;
        var actual = new List<(double, int)>();
        f.Runner.Script = (r, _) =>
        {
            actual.Add((r.CpuPowerLimitW, r.GpuLockedClockMHz));
            return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success, TestData.Point(r.Scan.RunId, r.Kind)));
        };
        var report = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Completed, report.Status);
        (double, int)[] expected = [(45,1470), (63,1200), (45,1470), (63,1200), (45,1200)];
        TestAssert.True(f.Hardware.IssuedWrites.Select(w => (w.CpuPowerLimitW, w.GpuLockedClockMHz)).SequenceEqual(expected));
        TestAssert.True(actual.SequenceEqual(expected.Append((45d,1200))));
    }

    private static async Task UnconfirmedScanBaselineNeverWritesOrRuns()
    {
        foreach (var (cpu,gpu) in new (double?,int?)[] { (null,1560), (72,null), (double.NaN,1560), (72,0) })
        {
            var f = new ControllerFixture(); f.Hardware.CapturedCpuPowerLimitW = cpu; f.Hardware.CapturedGpuLockedClockMHz = gpu;
            var report = await f.Controller.StartAsync(f.Request(), default);
            TestAssert.True(report.Status != RunStatus.Completed && report.CpuRecommendation is null);
            TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Runner.Calls);
        }
    }

    private static async Task NewRunChecksUnreferencedRecoveryBeforeControl()
    {
        var f = new ControllerFixture(); var old = Guid.NewGuid();
        f.Store.Recovery[old] = new(1, old, OperatingMode.Gaming, TestData.Identity, "original", null, new(RecoveryStatus.NotAttempted));
        var result = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.True(result.Status != RunStatus.Completed && result.StatusReason!.Contains(old.ToString()));
        TestAssert.Equal(0, f.Hardware.Acquisitions); TestAssert.Equal(0, f.Hardware.Restores);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Runner.Calls);
        f.Store.Recovery[old] = new(1, old, OperatingMode.Gaming, TestData.Identity, "original", "applied", new(RecoveryStatus.Restored));
        TestAssert.Equal(StorageStatus.Success, (await f.Modes.CheckRecoveryHistoryAsync(default)).Status);
        var next = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Completed, next.Status);
        TestAssert.Equal(ControlStatus.Success, (await f.Modes.EnableForModeAsync(next.Request.Mode, next, default)).Status);
    }

    private static async Task RunStoreCannotChangeBeforeRecoveryHistoryCheck()
    {
        var f = new ControllerFixture();
        var old = Guid.NewGuid();
        f.Store.Recovery[old] = new(1, old, OperatingMode.Office, TestData.Identity,
            "original", "applied", new(RecoveryStatus.Failed, "readback failed"));
        var replacement = new MemoryPerformanceStore();
        Task? change = null;
        f.Controller.ProgressChanged += progress =>
        {
            if (progress.Phase == RunPhase.Checking) change = f.Modes.ReplaceStoreAsync(replacement, default);
        };

        var report = await f.Controller.StartAsync(f.Request(), default);

        TestAssert.Equal(RunStatus.Aborted, report.Status);
        TestAssert.True(report.StatusReason?.Contains(old.ToString()) == true);
        TestAssert.True(change is not null && ReferenceEquals(f.Modes.CurrentStore, f.Store));
        TestAssert.Throws<InvalidOperationException>(() => change!.GetAwaiter().GetResult());
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Store.Saves);
        TestAssert.Equal(0, replacement.Saves);
        await f.Modes.ReplaceStoreAsync(replacement, default);
        TestAssert.True(ReferenceEquals(f.Modes.CurrentStore, replacement));
    }

    private static async Task RunStoreStaysFixedThroughReportPublication()
    {
        var f = new ControllerFixture();
        var replacement = new MemoryPerformanceStore();
        Task? change = null;
        IPerformanceStore? storeDuringPublication = null;
        f.Store.AfterReportPublication = () =>
        {
            change = f.Modes.ReplaceStoreAsync(replacement, default);
            storeDuringPublication = f.Modes.CurrentStore;
            return Task.CompletedTask;
        };

        var first = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Completed, first.Status);
        TestAssert.True(change is not null && ReferenceEquals(f.Store, storeDuringPublication));
        TestAssert.Throws<InvalidOperationException>(() => change!.GetAwaiter().GetResult());
        TestAssert.Equal(RecoveryStatus.Restored, f.Store.Recovery[first.Request.RunId].Result.Status);
        TestAssert.True(f.Store.Reports.ContainsKey(first.Request.RunId));
        TestAssert.Equal(0, replacement.Saves);

        await f.Modes.ReplaceStoreAsync(replacement, default);
        f.Hardware.Store = replacement;
        var second = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Completed, second.Status);
        TestAssert.True(replacement.Reports.ContainsKey(second.Request.RunId) && !f.Store.Reports.ContainsKey(second.Request.RunId));
        TestAssert.Equal(RecoveryStatus.Restored, replacement.Recovery[second.Request.RunId].Result.Status);
    }

    private static async Task FixedStoreConstructorUsesInjectedHistoryAndReports()
    {
        var f = new ControllerFixture();
        var fixedStore = new MemoryPerformanceStore();
        f.Hardware.Store = fixedStore;
        var controller = new RunController(f.Hardware, f.Runner, f.Monitor, f.Modes, fixedStore, f.Offsets);
        var first = await controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Completed, first.Status);
        TestAssert.True(fixedStore.Reports.ContainsKey(first.Request.RunId));
        TestAssert.Equal(RecoveryStatus.Restored, fixedStore.Recovery[first.Request.RunId].Result.Status);

        var old = Guid.NewGuid();
        fixedStore.Recovery[old] = new(1, old, OperatingMode.Gaming, TestData.Identity,
            "original", "applied", new(RecoveryStatus.Failed, "readback failed"));
        var acquisitions = f.Hardware.Acquisitions;
        var rejected = await controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Aborted, rejected.Status);
        TestAssert.True(rejected.StatusReason?.Contains(old.ToString()) == true);
        TestAssert.Equal(acquisitions, f.Hardware.Acquisitions);
        TestAssert.True(!fixedStore.Reports.ContainsKey(rejected.Request.RunId));
        TestAssert.Equal(0, f.Store.Saves);
    }

    private static async Task FixedStoreConstructorKeepsExplicitNullUnavailable()
    {
        var f = new ControllerFixture();
        var controller = new RunController(f.Hardware, f.Runner, f.Monitor, f.Modes, null, f.Offsets);
        var report = await controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Failed, report.Status);
        TestAssert.True(report.Identity.MachineModel is null);
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Store.Saves);
    }

    private static async Task RejectedRunIdDoesNotCreateRecoveryEvidence()
    {
        var f = new ControllerFixture(); var same = f.Request();
        var prior = new RecoveryRecord(1, same.RunId, same.Mode, TestData.Identity, "original", null, new(RecoveryStatus.NotAttempted));
        f.Store.Recovery.Add(prior.RunId, prior);
        var result = await f.Controller.StartAsync(same, default);
        TestAssert.True(result.Status != RunStatus.Completed);
        TestAssert.True(!f.Store.Reports.ContainsKey(prior.RunId));
        TestAssert.Equal(prior, f.Store.Recovery[prior.RunId]); TestAssert.Equal(0, f.Hardware.Acquisitions);
    }

    private static async Task UnissuedFirstWriteDuringModeChangeNeedsNoRestore()
    {
        var f = new ControllerFixture(); f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var run = f.Controller.StartAsync(f.Request(), default); await f.Hardware.ApplyEntered.Task;
        await f.Modes.HandleModeChangedAsync(OperatingMode.Gaming, default);
        var report = await run;
        TestAssert.Equal(RunStatus.Aborted, report.Status); TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
        TestAssert.True(f.Store.Recovery[report.Request.RunId].ConfirmedNoWrite);
        TestAssert.Equal(StorageStatus.Success, (await f.Store.CheckRecoveryHistoryAsync(default)).Status);
    }

    private static async Task ReportSaveFailurePreservesKnownRecovery()
    {
        foreach (bool withoutWrite in new[] { true, false })
        {
            var f = new ControllerFixture(); f.Store.FailReport = true;
            if (withoutWrite) f.Hardware.CapturedCpuPowerLimitW = null;
            var report = await f.Controller.StartAsync(f.Request(), default);
            var stored = f.Store.Recovery[report.Request.RunId];
            TestAssert.True(report.Status != RunStatus.Completed);
            TestAssert.Equal(withoutWrite, stored.ConfirmedNoWrite);
            TestAssert.Equal(new RecoveryResult(withoutWrite ? RecoveryStatus.NotAttempted : RecoveryStatus.Restored), stored.Result);
            TestAssert.Equal(StorageStatus.Success, (await f.Store.CheckRecoveryHistoryAsync(default)).Status);
        }
    }

    private static async Task CancellationAndStopRestoreOnce()
    {
        var f = new ControllerFixture(); var entered = ControllerFixture.Signal();
        f.Runner.Script = async (r, t) => { entered.TrySetResult(); await Task.Delay(Timeout.Infinite, t); return new(ControlStatus.Failed); };
        using var cancel = new CancellationTokenSource();
        var run = f.Controller.StartAsync(f.Request(), cancel.Token); await entered.Task;
        cancel.Cancel(); await Task.WhenAll(f.Controller.StopAsync(), f.Controller.StopAsync());
        TestAssert.Equal(RunStatus.Stopped, (await run).Status);
        TestAssert.Equal(1, f.Hardware.Restores); TestAssert.True(!f.Hardware.RestoreTokenCancelled);
        var report = await run;
        TestAssert.Equal(new RecoveryResult(RecoveryStatus.Restored), f.Store.Recovery[report.Request.RunId].Result);
        TestAssert.Equal(report.Recovery, f.Store.Recovery[report.Request.RunId].Result);
    }
    private static async Task StopBeforeFirstOrSecondWriteKeepsKnownState()
    {
        foreach (var priorWrites in new[] { 1, 0 })
        {
            var f = new ControllerFixture(); var entered = ControllerFixture.Signal();
            void PauseNextWrite() { f.Hardware.ApplyEntered = entered; f.Hardware.ApplyRelease = ControllerFixture.Signal(); }
            if (priorWrites == 0) PauseNextWrite(); else f.Hardware.AfterApplyWrite = PauseNextWrite;
            var scan = f.Request();
            var request = new ScanRequest(scan.RunId, scan.Mode, new double[] { 45, 50 }, scan.GpuLockedClocksMHz, scan.CoreOffsetMHz, scan.OfficialOffset);
            var run = f.Controller.StartAsync(request, default); await entered.Task;
            await f.Controller.StopAsync(); var report = await run;
            TestAssert.Equal(RunStatus.Stopped, report.Status);
            TestAssert.Equal(priorWrites, f.Hardware.Writes); TestAssert.Equal(priorWrites, f.Hardware.Restores);
            TestAssert.Equal(FakeHardwareSession.Original(scan.Mode), f.Hardware.Current.OpaqueState);
            TestAssert.Equal(new RecoveryResult(priorWrites == 0 ? RecoveryStatus.NotAttempted : RecoveryStatus.Restored), report.Recovery);
            TestAssert.Equal(report.Recovery, f.Store.Recovery[scan.RunId].Result);
            TestAssert.Equal(priorWrites == 0, f.Store.Recovery[scan.RunId].ConfirmedNoWrite);
            if (priorWrites == 0) TestAssert.True(f.Store.Recovery[scan.RunId].AppliedState is null);
            else TestAssert.True(f.Hardware.TelemetryReads > f.Hardware.ReadsAtRestore);
        }
    }
    private static async Task CancelWithUnconfirmedWriteDoesNotForceRestore()
    {
        var f = new ControllerFixture(); using var cancel = new CancellationTokenSource();
        f.Hardware.AfterApplyWrite = () => { if (f.Hardware.Writes == 2) { cancel.Cancel(); throw new OperationCanceledException(cancel.Token); } };
        var report = await f.Controller.StartAsync(f.Request(), cancel.Token);
        TestAssert.Equal(RunStatus.RecoveryFailed, report.Status); TestAssert.Equal(RecoveryStatus.Conflict, report.Recovery.Status);
        TestAssert.Equal(2, f.Hardware.Writes); TestAssert.True(f.Modes.IsBlocked);
        TestAssert.True(f.Hardware.Current.OpaqueState != FakeHardwareSession.Original(OperatingMode.Office));
    }
    private static async Task MeasurementCancellationResultMatchesUserStop()
    {
        foreach (var userStopped in new[] { true, false })
        {
            var f = new ControllerFixture(); var entered = ControllerFixture.Signal(); var release = ControllerFixture.Signal();
            f.Runner.Script = async (_, _) => { entered.TrySetResult(); await release.Task; return new(ControlStatus.Cancelled); };
            var run = f.Controller.StartAsync(f.Request(), default); await entered.Task;
            var stop = userStopped ? f.Controller.StopAsync() : Task.CompletedTask;
            release.TrySetResult(); await stop; var report = await run;
            TestAssert.Equal(userStopped ? RunStatus.Stopped : RunStatus.Failed, report.Status);
            TestAssert.Equal(new RecoveryResult(RecoveryStatus.Restored), report.Recovery);
            TestAssert.Equal(1, f.Hardware.Restores);
        }
    }
    private static async Task DuplicateStartIsRejected()
    {
        var f = new ControllerFixture(); var request = f.Request(); var entered = ControllerFixture.Signal();
        f.Runner.Script = async (r, t) => { entered.TrySetResult(); await Task.Delay(Timeout.Infinite, t); return new(ControlStatus.Failed); };
        var run = f.Controller.StartAsync(request, default); await entered.Task;
        TestAssert.Throws<InvalidOperationException>(() => f.Controller.StartAsync(request, default));
        await f.Controller.StopAsync(); await run;
        TestAssert.Throws<InvalidOperationException>(() => f.Controller.StartAsync(request, default));
    }
    private static async Task SnapshotSaveFailurePreventsWrite()
    {
        var f = new ControllerFixture(); f.Store.FailSnapshot = true;
        await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Runner.Calls);
    }
    private static async Task BenchmarkAndSensorFailuresAbort()
    {
        for (var i = 0; i < 6; i++)
        {
            var f = new ControllerFixture();
            if (i == 0) f.Runner.Script = (r, t) => throw new InvalidOperationException("process died");
            if (i == 1) f.Runner.Script = (r, t) => Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success, TestData.Point(r.Scan.RunId, r.Kind, power: null)));
            if (i == 2) f.Hardware.FailTelemetry = true;
            if (i == 3) f.Hardware.BadReadbackAfterWrite = true;
            if (i == 4) f.Hardware.FailApply = true;
            if (i == 5) f.Runner.Script = (r, t) => { f.Monitor.Healthy = false; return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success, TestData.Point(r.Scan.RunId, r.Kind))); };
            var report = await f.Controller.StartAsync(f.Request(), default);
            TestAssert.True(report.Status != RunStatus.Completed && report.CpuRecommendation is null);
        }
    }
    private static async Task DirtyRestoredLocksWithoutResume()
    {
        var f = new ControllerFixture(); f.Hardware.ScriptedRestore = new(RecoveryStatus.Restored, "readback failed");
        var report = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.RecoveryFailed, report.Status); TestAssert.Equal(RunPhase.RecoveryBlocked, f.Controller.Phase);
        TestAssert.Equal(RecoveryStatus.Failed, report.Recovery.Status); TestAssert.Equal("readback failed", report.Recovery.Reason);
        TestAssert.True(report.CpuRecommendation is null && report.GpuRecommendation is null && f.Modes.IsBlocked);
        TestAssert.Equal(1, f.Hardware.Restores); TestAssert.True(!f.Hardware.RestoreTokenCancelled);
        TestAssert.Equal(f.Hardware.ReadsAtRestore, f.Hardware.TelemetryReads);
        var writes = f.Hardware.Writes; await f.Modes.ResumeAsync(default);
        await f.Modes.HandleModeChangedAsync(OperatingMode.Office, default); await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(writes, f.Hardware.Writes); TestAssert.True(f.Modes.IsBlocked);
    }
    private static async Task RestoreFailureLocksFurtherWork()
    {
        var f = new ControllerFixture(); f.Hardware.FailRestore = true;
        var r = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.RecoveryFailed, r.Status); TestAssert.Equal(RunPhase.RecoveryBlocked, f.Controller.Phase);
        var writes = f.Hardware.Writes; await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(writes, f.Hardware.Writes); TestAssert.True(f.Modes.IsBlocked);
    }
    private static async Task ExternalModeDoesNotForceRestore()
    {
        var f = new ControllerFixture();
        f.Runner.Script = async (r, t) =>
        {
            f.Hardware.Current = new(OperatingMode.Gaming, FakeHardwareSession.Original(OperatingMode.Gaming));
            await f.Modes.HandleModeChangedAsync(OperatingMode.Gaming, default);
            return new(ControlStatus.Success, TestData.Point(r.Scan.RunId, r.Kind));
        };
        var report = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.True(report.Status != RunStatus.Completed && f.Hardware.Current.Mode == OperatingMode.Gaming);
        TestAssert.Equal(1, f.Hardware.Writes);
    }
    private static async Task LateCompletionCannotPublishSuccess()
    {
        var f = new ControllerFixture(); var entered = ControllerFixture.Signal(); var release = ControllerFixture.Signal();
        f.Runner.Script = async (r, t) => { entered.TrySetResult(); await release.Task; return new(ControlStatus.Success, TestData.Point(r.Scan.RunId, r.Kind)); };
        var run = f.Controller.StartAsync(f.Request(), default); await entered.Task;
        var stop = f.Controller.StopAsync(); release.TrySetResult(); await stop;
        TestAssert.Equal(RunStatus.Stopped, (await run).Status); TestAssert.Equal(1, f.Runner.Calls);
    }
    private static async Task PowerInterruptionLocksApplication()
    {
        var f = new ControllerFixture(); var entered = ControllerFixture.Signal();
        f.Runner.Script = async (r, t) => { entered.TrySetResult(); await Task.Delay(Timeout.Infinite, t); return new(ControlStatus.Failed); };
        var run = f.Controller.StartAsync(f.Request(), default); await entered.Task;
        await f.Controller.NotifyPowerInterruptionAsync();
        TestAssert.True(f.Modes.IsBlocked && (await run).Status != RunStatus.Completed);
    }
    private static async Task CancelBeforeReportCommitDoesNotPublishCompleted()
    {
        var f = new ControllerFixture(); var entered = ControllerFixture.Signal(); var release = ControllerFixture.Signal();
        f.Store.BeforeReportSave = async () => { entered.TrySetResult(); await release.Task; };
        var run = f.Controller.StartAsync(f.Request(), default); await entered.Task;
        var stop = f.Controller.StopAsync(); release.TrySetResult(); await stop;
        var report = await run;
        TestAssert.True(report.Status != RunStatus.Completed && report.CpuRecommendation is null);
        TestAssert.True(!f.Store.Reports.ContainsKey(report.Request.RunId));
        TestAssert.Equal(new RecoveryResult(RecoveryStatus.Restored), f.Store.Recovery[report.Request.RunId].Result);
        TestAssert.True(!string.IsNullOrWhiteSpace(f.Store.Recovery[report.Request.RunId].ReportInvalidReason));
    }
    private static async Task CancelAfterReportCommitKeepsSavedHistoryButBlocksEnable()
    {
        var f = new ControllerFixture(); var entered = ControllerFixture.Signal(); var release = ControllerFixture.Signal();
        f.Store.AfterReportPublication = async () => { entered.TrySetResult(); await release.Task; };
        var run = f.Controller.StartAsync(f.Request(), default); await entered.Task;
        var stop = f.Controller.StopAsync(); release.TrySetResult(); await stop;
        var report = await run;
        TestAssert.True(report.Status != RunStatus.Completed && report.CpuRecommendation is null);
        var published = f.Store.Reports[report.Request.RunId];
        TestAssert.Equal(RunStatus.Completed, published.Status);
        TestAssert.Equal(new RecoveryResult(RecoveryStatus.Restored), f.Store.Recovery[report.Request.RunId].Result);
        TestAssert.True(!string.IsNullOrWhiteSpace(f.Store.Recovery[report.Request.RunId].ReportInvalidReason));
        TestAssert.True((await f.Modes.EnableForModeAsync(OperatingMode.Office, published, default)).Status != ControlStatus.Success);
        var restarted = new ModeApplicationCoordinator(f.Hardware, f.Monitor, f.Store, f.Official);
        var writes = f.Hardware.Writes;
        TestAssert.True((await restarted.EnableForModeAsync(OperatingMode.Office, published, default)).Status != ControlStatus.Success);
        TestAssert.Equal(writes, f.Hardware.Writes);
    }    private static async Task ReportFailureHasNoNewRecommendation()
    {
        var f = new ControllerFixture(); f.Store.FailReport = true;
        var r = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.True(r.Status != RunStatus.Completed && r.CpuRecommendation is null && r.Recovery.Status == RecoveryStatus.Restored);
    }
    private static async Task HighestAndSweetSpotAreRetested()
    {
        var f = new ControllerFixture(); var powers = new List<double> { 30, 45 }; var clocks = new List<int> { 1000, 1200 };
        f.Official.Current = OfficialOffsetTests.Snapshot(OperatingMode.Office, 7);
        var request = new ScanRequest(Guid.NewGuid(), OperatingMode.Office, powers, clocks, 7, TestData.Offset(offset: 7)); powers.Clear(); clocks.Clear();
        var seen = new List<BenchmarkRequest>();
        f.Runner.Script = (r, t) =>
        {
            seen.Add(r); var high = r.Kind == BenchmarkKind.Cpu ? r.CpuPowerLimitW == 45 : r.GpuLockedClockMHz == 1200;
            return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success, TestData.Point(r.Scan.RunId, r.Kind,
                score: high ? 100 : 96, power: high ? 20 : 10, setpoint: r.Kind == BenchmarkKind.Cpu ? r.CpuPowerLimitW : r.GpuLockedClockMHz, offset: 7)));
        };
        var report = await f.Controller.StartAsync(request, default);
        TestAssert.Equal(RunStatus.Completed, report.Status); TestAssert.Equal(4, report.Retests.Count);
        TestAssert.Equal(10, seen.Count); TestAssert.True(seen.All(r => r.Scan.CoreOffsetMHz == 7));
        TestAssert.Equal(30d, report.CpuRecommendation!.Setpoint); TestAssert.Equal(1000d, report.GpuRecommendation!.Setpoint);
    }
    private static async Task SuspendDrainsApplicationBeforeSnapshot()
    {
        var f = new ControllerFixture(); var report = TestData.Report(); f.Store.Seed(report);
        f.Hardware.ApplyEntered = ControllerFixture.Signal(); f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var enable = f.Modes.EnableForModeAsync(OperatingMode.Office, report, default); await f.Hardware.ApplyEntered.Task;
        var run = f.Controller.StartAsync(f.Request(), default);
        TestAssert.True(!run.IsCompleted && f.Runner.Calls == 0);
        f.Hardware.ApplyRelease.TrySetResult(); await enable; await run;
    }
    private static async Task RunDrainsOffsetCommitBeforeSnapshot()
    {
        var f = new ControllerFixture();
        await f.Offsets.RefreshAsync(OperatingMode.Office, default);
        var edit = f.Offsets.BeginEdit(OperatingMode.Office)!;
        f.Offsets.UpdateDraft(edit, "5");
        f.Official.SaveEntered = ControllerFixture.Signal();
        f.Official.SaveRelease = ControllerFixture.Signal();
        var request = f.Request();
        var commit = f.Offsets.CommitAsync(edit, default);
        await f.Official.SaveEntered.Task;
        var run = f.Controller.StartAsync(request, default);
        await Task.Yield();
        TestAssert.True(!run.IsCompleted);
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Runner.Calls);
        f.Official.SaveRelease.TrySetResult();
        await commit;
        var report = await run;
        TestAssert.True(report.Status != RunStatus.Completed);
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Runner.Calls);
    }

    private static async Task ChangedOfficialOffsetRejectsFrozenRequestBeforeHardware()
    {
        var f = new ControllerFixture();
        var current = f.Official.Current;
        f.Official.Current = current with
        {
            Evidence = new OfficialOffsetEvidence(current.Evidence!.Mode, current.Evidence.ProfileId, current.Evidence.SourceId, current.Evidence.ProtocolRevision, 9),
            StateToken = "fixture-changed-before-run"
        };
        var result = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.True(result.Status != RunStatus.Completed);
        TestAssert.Equal(0, f.Hardware.CapabilityReads);
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Runner.Calls);
    }

    private static async Task MissingOffsetCoordinatorRejectsMeasurement()
    {
        var f = new ControllerFixture();
        var controller = new RunController(f.Hardware, f.Runner, f.Monitor, f.Modes, null);
        var result = await controller.StartAsync(f.Request(), default);
        TestAssert.True(result.Status != RunStatus.Completed);
        TestAssert.Equal(0, f.Hardware.CapabilityReads);
        TestAssert.Equal(0, f.Hardware.Acquisitions);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Runner.Calls);
    }

    private static async Task ChangedOfficialProvenanceOrModeRejectsBeforeHardware()
    {
        var baseline = OfficialOffsetTests.Snapshot();
        foreach (var current in new[]
        {
            baseline with { Evidence = OfficialOffsetTests.Evidence(profile: "fixture-other-profile") },
            baseline with { Evidence = OfficialOffsetTests.Evidence(source: "fixture-other-source") },
            baseline with { Evidence = OfficialOffsetTests.Evidence(protocol: "fixture-other-protocol") },
            baseline with { ActualMode = OperatingMode.Gaming }
        })
        {
            var f = new ControllerFixture();
            f.Official.Current = current;
            var result = await f.Controller.StartAsync(f.Request(), default);
            TestAssert.True(result.Status != RunStatus.Completed);
            TestAssert.Equal(0, f.Hardware.CapabilityReads);
            TestAssert.Equal(0, f.Hardware.Acquisitions);
            TestAssert.Equal(0, f.Hardware.Writes);
            TestAssert.Equal(0, f.Runner.Calls);
        }
    }

    private static async Task ActiveOrUnknownOfficialChangeAbortsAndStaysLatched()
    {
        foreach (var change in new[]
        {
            new OfficialOffsetChange(OperatingMode.Office, "fixture-only-session", 1, OffsetChangeImpact.ActiveStateChanged),
            new OfficialOffsetChange(OperatingMode.Office, "fixture-only-session", 1, OffsetChangeImpact.NonActiveSavedOnly),
            new OfficialOffsetChange(OperatingMode.Gaming, "fixture-only-session", 1, OffsetChangeImpact.ActiveStateChanged),
            new OfficialOffsetChange(null, null, 0, OffsetChangeImpact.Unknown)
        })
        {
            var f = new ControllerFixture();
            await f.Offsets.RefreshAsync(OperatingMode.Office, default);
            var baseline = f.Official.Current;
            f.Runner.Script = (request, token) =>
            {
                if (f.Runner.Calls == 1)
                {
                    f.Official.Raise(change);
                    f.Official.Current = baseline with { Evidence = OfficialOffsetTests.Evidence(offset: 9), StateToken = "fixture-changed" };
                    f.Official.Raise(change with { Sequence = change.Sequence + 1, Impact = OffsetChangeImpact.ActiveStateChanged });
                    f.Official.Current = baseline;
                    f.Official.Raise(change with { Sequence = change.Sequence + 2, Impact = OffsetChangeImpact.ActiveStateChanged });
                }
                return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success,
                    TestData.Point(request.Scan.RunId, request.Kind)));
            };
            var result = await f.Controller.StartAsync(f.Request(), default);
            TestAssert.True(result.Status != RunStatus.Completed);
            TestAssert.True(result.CpuRecommendation is null && result.GpuRecommendation is null);
            TestAssert.Equal(1, f.Runner.Calls);
            TestAssert.Equal(1, f.Hardware.Writes);
        }
    }

    private static async Task OfficialChangeThenRevertDoesNotPublishCompleted()
    {
        var f = new ControllerFixture();
        await f.Offsets.RefreshAsync(OperatingMode.Office, default);
        f.Runner.Script = (request, token) =>
        {
            if (f.Runner.Calls == 1)
            {
                f.Official.Raise(new(OperatingMode.Office, "fixture-only-session", 1, OffsetChangeImpact.ActiveStateChanged));
                f.Official.Raise(new(OperatingMode.Office, "fixture-only-session", 2, OffsetChangeImpact.ActiveStateChanged));
            }
            return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success,
                TestData.Point(request.Scan.RunId, request.Kind)));
        };
        var runRequest = f.Request();
        var result = await f.Controller.StartAsync(runRequest, default);
        TestAssert.True(result.Status != RunStatus.Completed);
        TestAssert.True(result.CpuRecommendation is null && result.GpuRecommendation is null);
        TestAssert.True(!f.Store.Reports.TryGetValue(runRequest.RunId, out var saved) || saved.Status != RunStatus.Completed);
        TestAssert.Equal(1, f.Runner.Calls);
    }

    private static async Task NonActiveSavedOnlyDoesNotAbortRun()
    {
        var f = new ControllerFixture();
        var office = f.Official.Current;
        f.Official.Current = OfficialOffsetTests.Snapshot(OperatingMode.Gaming) with
        {
            ActualMode = OperatingMode.Office,
            SessionId = office.SessionId,
            StateToken = office.StateToken
        };
        await f.Offsets.RefreshAsync(OperatingMode.Gaming, default);
        f.Official.Current = office;
        await f.Offsets.RefreshAsync(OperatingMode.Office, default);
        f.Runner.Script = (request, token) =>
        {
            if (f.Runner.Calls == 1)
                f.Official.Raise(new(OperatingMode.Gaming, office.SessionId, 1,
                    OffsetChangeImpact.NonActiveSavedOnly));
            return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success,
                TestData.Point(request.Scan.RunId, request.Kind)));
        };
        var request = f.Request();
        var result = await f.Controller.StartAsync(request, default);
        TestAssert.Equal(RunStatus.Completed, result.Status);
        TestAssert.Equal(request.OfficialOffset, result.Request.OfficialOffset);
        TestAssert.Equal(6, f.Runner.Calls);
    }

    private static async Task OfficialChangeDuringReportSaveCannotPublishCompleted()
    {
        var f = new ControllerFixture();
        await f.Offsets.RefreshAsync(OperatingMode.Office, default);
        f.Store.BeforeReportSave = () =>
        {
            f.Official.Raise(new(OperatingMode.Office, "fixture-only-session", 1,
                OffsetChangeImpact.ActiveStateChanged));
            return Task.CompletedTask;
        };
        var result = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.True(result.Status != RunStatus.Completed);
        TestAssert.True(!f.Store.Reports.TryGetValue(result.Request.RunId, out var saved)
            || saved.Status != RunStatus.Completed);
    }
    private static async Task OfficialChangeDuringAnyRunStageCannotPublishCompleted()
    {
        foreach (var stage in new[] { "cpu", "gpu", "retest", "combined", "restore" })
        {
            var f = new ControllerFixture();
            await f.Offsets.RefreshAsync(OperatingMode.Office, default);
            var change = new OfficialOffsetChange(OperatingMode.Office, "fixture-only-session", 1,
                OffsetChangeImpact.ActiveStateChanged);
            f.Runner.Script = (request, token) =>
            {
                var hit = stage switch
                {
                    "cpu" => f.Runner.Calls == 1,
                    "gpu" => request.Kind == BenchmarkKind.Gpu && !request.Combined,
                    "retest" => f.Runner.Calls == 3,
                    "combined" => request.Combined,
                    _ => false
                };
                if (hit) f.Official.Raise(change);
                return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success,
                    TestData.Point(request.Scan.RunId, request.Kind)));
            };
            HardwareSnapshot? beforeRestore = null;
            if (stage == "restore")
                f.Hardware.BeforeRestore = () =>
                {
                    f.Hardware.OfficialOffset = () => f.Official.Current.Evidence;
                    beforeRestore = f.Hardware.Current;
                    var current = f.Official.Current;
                    f.Official.Current = current with
                    {
                        Evidence = new(current.Evidence!.Mode, current.Evidence.ProfileId, current.Evidence.SourceId,
                            current.Evidence.ProtocolRevision, current.Evidence.CoreOffsetMHz + 1),
                        StateToken = "external-offset-during-restore"
                    };
                    f.Official.Raise(change);
                };
            var result = await f.Controller.StartAsync(f.Request(), default);
            TestAssert.True(result.Status != RunStatus.Completed);
            TestAssert.True(result.CpuRecommendation is null && result.GpuRecommendation is null);
            TestAssert.True(!f.Store.Reports.TryGetValue(result.Request.RunId, out var published) || published.Status != RunStatus.Completed);
            if (stage == "restore")
            {
                TestAssert.Equal(1, f.Hardware.Restores);
                TestAssert.Equal(beforeRestore, f.Hardware.Current);
                TestAssert.Equal(RecoveryStatus.Conflict, result.Recovery.Status);
            }
        }
    }

}




