using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class PresentationStateTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(UnknownCapabilitiesDisableActions), UnknownCapabilitiesDisableActions),
        (nameof(UnselectedModeDisablesActions), UnselectedModeDisablesActions),
        (nameof(ViewSelectionDoesNotSwitchHardware), ViewSelectionDoesNotSwitchHardware),
        (nameof(ExecutingLocksDrafts), ExecutingLocksDrafts),
        (nameof(RecoveryFailureWarnsAndBlocks), RecoveryFailureWarnsAndBlocks),
        (nameof(IntentCancellationIsNotRecovery), IntentCancellationIsNotRecovery),
        (nameof(DirtyRecoveryCannotReadAsSuccess), DirtyRecoveryCannotReadAsSuccess),
        (nameof(UnknownOffsetHasNoValueAndDisablesEditing), UnknownOffsetHasNoValueAndDisablesEditing),
        (nameof(OfficialOffsetShowsConfirmedZero), ControllerFixture.Case(OfficialOffsetShowsConfirmedZero)),
        (nameof(OffsetEditSubmitsOnceAcrossEnterAndFocusLoss), ControllerFixture.Case(OffsetEditSubmitsOnceAcrossEnterAndFocusLoss)),
        (nameof(SwitchingOffsetSelectionDiscardsOldDraft), ControllerFixture.Case(SwitchingOffsetSelectionDiscardsOldDraft)),
        (nameof(InvalidOffsetDraftCanBeCorrected), ControllerFixture.Case(InvalidOffsetDraftCanBeCorrected)),
        (nameof(SwitchDuringQueuedInvalidCommitDiscardsDraft), ControllerFixture.Case(SwitchDuringQueuedInvalidCommitDiscardsDraft)),
        (nameof(StoppingDuringSavePreservesUnknownOutcome), ControllerFixture.Case(StoppingDuringSavePreservesUnknownOutcome)),
        (nameof(UnknownModeLocksApplicationWithoutBlockingExit), ControllerFixture.Case(UnknownModeLocksApplicationWithoutBlockingExit)),
        (nameof(OffsetStatusSeparatesSaveFromApplication), OffsetStatusSeparatesSaveFromApplication),
        (nameof(EmptyChartHasNoSegments), EmptyChartHasNoSegments),
        (nameof(ChartOrdersActualPowerNotSetpoint), ChartOrdersActualPowerNotSetpoint),
        (nameof(InvalidSetpointBreaksLine), InvalidSetpointBreaksLine),
        (nameof(ChartKeepsRunModeAndKindSeparate), ChartKeepsRunModeAndKindSeparate),
        (nameof(MixedVersionsDoNotDraw), MixedVersionsDoNotDraw),
        (nameof(MissingTelemetryDoesNotDraw), MissingTelemetryDoesNotDraw),
        (nameof(RecommendationRejectsWrongRun), RecommendationRejectsWrongRun),
        (nameof(RecommendationRejectsWrongMode), RecommendationRejectsWrongMode),
        (nameof(RecommendationRejectsWrongKind), RecommendationRejectsWrongKind),
        (nameof(RecommendationRejectsInvalidPoint), RecommendationRejectsInvalidPoint),
        (nameof(RecommendationAcceptsNormalSupport), RecommendationAcceptsNormalSupport),
        (nameof(RecommendationRejectsMissingValidSupport), RecommendationRejectsMissingValidSupport),
        (nameof(RecommendationRejectsDifferentSelection), RecommendationRejectsDifferentSelection),
        (nameof(RecommendationAcceptsSelectedRetest), RecommendationAcceptsSelectedRetest),
        (nameof(RecommendationRejectsMixedVersions), RecommendationRejectsMixedVersions)
    };

    private static void UnknownOffsetHasNoValueAndDisablesEditing()
    {
        var view = new ControllerFixture().Offsets.GetView(OperatingMode.Office);
        TestAssert.Equal("", view.Draft);
        TestAssert.Equal("官方核心偏移：未知", OffsetEditorPresentation.DescribeConfirmed(view.ConfirmedMHz));
        TestAssert.True(!OffsetEditorPresentation.CanEdit(view, true));
    }

    private static async Task OfficialOffsetShowsConfirmedZero()
    {
        var f = new ControllerFixture();
        await f.Offsets.RefreshAsync(OperatingMode.Office, default);
        var view = f.Offsets.GetView(OperatingMode.Office);
        TestAssert.Equal("官方核心偏移：0 MHz", OffsetEditorPresentation.DescribeConfirmed(view.ConfirmedMHz));
        TestAssert.True(OffsetEditorPresentation.CanEdit(view, true));
        TestAssert.True(!OffsetEditorPresentation.CanEdit(view, false));
    }

    private static async Task OffsetEditSubmitsOnceAcrossEnterAndFocusLoss()
    {
        var f = new ControllerFixture();
        var official = new OffsetSyncTests.OffsetTestSession(f.Official)
        {
            SaveEntered = ControllerFixture.Signal(), SaveRelease = ControllerFixture.Signal()
        };
        var offsets = new OffsetSyncCoordinator(official, f.Modes);
        await offsets.RefreshAsync(OperatingMode.Office, default);
        var editor = new OffsetEditorPresentation(offsets);
        editor.Begin(OperatingMode.Office);
        editor.Update("101");
        TestAssert.Equal(0, official.SaveCalls);
        TestAssert.Equal(100, offsets.GetView(OperatingMode.Office).ConfirmedMHz);
        TestAssert.Equal("101", offsets.GetView(OperatingMode.Office).Draft);
        var enter = editor.CommitAsync();
        await official.SaveEntered.Task;
        var wasSubmitting = editor.IsSubmitting;
        var focusLoss = editor.CommitAsync();
        var duplicateReturned = focusLoss.IsCompletedSuccessfully;
        official.SaveRelease.SetResult();
        await Task.WhenAll(enter, focusLoss);
        await editor.CommitAsync();
        TestAssert.True(wasSubmitting && duplicateReturned && !editor.IsSubmitting);
        TestAssert.Equal(1, official.SaveCalls);
        TestAssert.Equal(OffsetSyncPhase.Saved, offsets.GetView(OperatingMode.Office).Phase);
    }

    private static async Task SwitchingOffsetSelectionDiscardsOldDraft()
    {
        var f = new ControllerFixture();
        var official = new OffsetSyncTests.OffsetTestSession(f.Official);
        var offsets = new OffsetSyncCoordinator(official, f.Modes);
        await offsets.RefreshAsync(OperatingMode.Office, default);
        await offsets.RefreshAsync(OperatingMode.Gaming, default);
        var editor = new OffsetEditorPresentation(offsets);
        editor.Begin(OperatingMode.Office);
        editor.Update("101");
        editor.Cancel();
        await editor.CommitAsync();
        editor.Begin(OperatingMode.Gaming);
        TestAssert.Equal("100", offsets.GetView(OperatingMode.Office).Draft);
        TestAssert.Equal("70", offsets.GetView(OperatingMode.Gaming).Draft);
        TestAssert.Equal(0, official.SaveCalls);
    }

    private static async Task InvalidOffsetDraftCanBeCorrected()
    {
        var f = new ControllerFixture();
        var official = new OffsetSyncTests.OffsetTestSession(f.Official);
        var offsets = new OffsetSyncCoordinator(official, f.Modes);
        await offsets.RefreshAsync(OperatingMode.Office, default);
        var editor = new OffsetEditorPresentation(offsets);
        editor.Begin(OperatingMode.Office);
        editor.Update("-");
        await editor.CommitAsync();
        var view = offsets.GetView(OperatingMode.Office);
        TestAssert.True(view.Phase == OffsetSyncPhase.Editing && !string.IsNullOrWhiteSpace(view.Reason));
        TestAssert.Equal(0, official.SaveCalls);
        editor.Update("-1");
        await editor.CommitAsync();
        TestAssert.Equal(1, official.SaveCalls);
        TestAssert.Equal(-1, offsets.GetView(OperatingMode.Office).ConfirmedMHz);
    }

    private static async Task SwitchDuringQueuedInvalidCommitDiscardsDraft()
    {
        var f = new ControllerFixture();
        var official = new OffsetSyncTests.OffsetTestSession(f.Official);
        var offsets = new OffsetSyncCoordinator(official, f.Modes);
        await offsets.RefreshAsync(OperatingMode.Office, default);
        var editor = new OffsetEditorPresentation(offsets);
        editor.Begin(OperatingMode.Office);
        editor.Update("-");

        // Refresh publishes its first state while holding the gate, so the commit has to wait.
        Task? commit = null;
        void SwitchWhileQueued()
        {
            offsets.StateChanged -= SwitchWhileQueued;
            commit = editor.CommitAsync();
            editor.Cancel();
        }
        offsets.StateChanged += SwitchWhileQueued;
        await offsets.RefreshAsync(OperatingMode.Gaming, default);
        await commit!;
        TestAssert.Equal(OffsetSyncPhase.Ready, offsets.GetView(OperatingMode.Office).Phase);
        TestAssert.Equal("100", offsets.GetView(OperatingMode.Office).Draft);
        TestAssert.Equal(0, official.SaveCalls);
    }

    private static async Task StoppingDuringSavePreservesUnknownOutcome()
    {
        var f = new ControllerFixture();
        var entered = ControllerFixture.Signal();
        var release = ControllerFixture.Signal();
        var official = new OffsetSyncTests.OffsetTestSession(f.Official)
        {
            SaveEntered = entered, SaveRelease = release
        };
        var offsets = new OffsetSyncCoordinator(official, f.Modes);
        await offsets.RefreshAsync(OperatingMode.Office, default);
        var editor = new OffsetEditorPresentation(offsets);
        editor.Begin(OperatingMode.Office);
        editor.Update("101");
        var commit = editor.CommitAsync();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var stop = offsets.StopAsync();
        var wasWaiting = !stop.IsCompleted;
        release.SetResult();
        await Task.WhenAll(commit, stop);
        var view = offsets.GetView(OperatingMode.Office);
        TestAssert.True(wasWaiting && view.Phase == OffsetSyncPhase.PendingVerification);
        TestAssert.Equal(OffsetConfirmation.Unknown, view.Saved);
        TestAssert.Equal(OffsetConfirmation.Unknown, view.Applied);
        TestAssert.Equal(1, official.SaveCalls);
        TestAssert.Equal(0, f.Hardware.Restores);
    }

    private static async Task UnknownModeLocksApplicationWithoutBlockingExit()
    {
        var f = new ControllerFixture();
        await f.Modes.HandleModeChangedAsync(null, default);
        TestAssert.True(f.Modes.IsBlocked);
        TestAssert.Equal<string?>(null, f.Modes.ExitBlockReason);

        f.Modes.Block("recovery requires review");
        await f.Modes.HandleModeChangedAsync(null, default);
        await f.Modes.StopAsync();
        TestAssert.Equal("recovery requires review", f.Modes.ExitBlockReason);
    }

    private static void OffsetStatusSeparatesSaveFromApplication()
    {
        var view = new OffsetSyncView(OperatingMode.Office, 15, "15", OffsetSyncPhase.PendingVerification,
            OffsetConfirmation.Confirmed, OffsetConfirmation.Unknown, "fixture reason");
        var text = OffsetEditorPresentation.DescribeStatus(view);
        TestAssert.True(text.Contains("保存已确认") && text.Contains("生效未确认") && text.Contains("fixture reason"));
        TestAssert.True(!OffsetEditorPresentation.CanEdit(view, true));
        var savedOnly = view with { Phase = OffsetSyncPhase.Saved, Applied = OffsetConfirmation.NotApplicable, Reason = null };
        TestAssert.True(OffsetEditorPresentation.DescribeStatus(savedOnly).Contains("非活动模式"));
    }

    private static PresentationState Ready(OperatingMode? selected = OperatingMode.Office,
        OperatingMode? actual = OperatingMode.Office, bool verified = true,
        RunPhase phase = RunPhase.Idle, RecoveryResult? recovery = null) =>
        PresentationState.Create(selected, actual, verified, true, true, true, true, phase, recovery);

    private static void UnknownCapabilitiesDisableActions()
    {
        var state = Ready(verified: false);
        TestAssert.True(!state.CanStart && !state.CanApply && state.CanEditParameters);
        var unknown = PresentationState.Create(OperatingMode.Office, null, false, false,
            false, false, false, RunPhase.Idle, null);
        TestAssert.True(!unknown.CanDisable && unknown.DisabledReason.Contains("硬件接口未核实"));
    }
    private static void UnselectedModeDisablesActions()
    {
        var state = Ready(selected: null);
        TestAssert.True(!state.CanStart && !state.CanApply && !state.CanDisable && !state.CanEditParameters);
    }
    private static void ViewSelectionDoesNotSwitchHardware()
    {
        var state = Ready(actual: OperatingMode.Gaming);
        TestAssert.True(!state.CanStart && !state.CanApply && state.DisabledReason.Contains("实际模式"));
    }
    private static void ExecutingLocksDrafts()
    {
        foreach (var phase in new[] { RunPhase.Checking, RunPhase.Snapshotting, RunPhase.CpuScan,
            RunPhase.GpuScan, RunPhase.CandidateRetest, RunPhase.CombinedValidation, RunPhase.Restoring })
        {
            var state = Ready(phase: phase);
            TestAssert.True(!state.CanEditParameters && !state.CanStart && !state.CanApply && state.CanStop);
        }
    }
    private static void RecoveryFailureWarnsAndBlocks()
    {
        foreach (var status in new[] { RecoveryStatus.Failed, RecoveryStatus.Conflict })
        {
            var state = Ready(recovery: new(status, "未确认恢复"));
            TestAssert.True(state.HasRecoveryWarning && !state.CanStart && !state.CanApply);
        }
    }
    private static void IntentCancellationIsNotRecovery()
    {
        var text = PresentationState.DescribeControl(new(ControlStatus.Unavailable, "接口不可用",
            true, new(RecoveryStatus.Unavailable)), true);
        TestAssert.True(text.Contains("意图已确认关闭") && text.Contains("恢复不可用") && !text.Contains("恢复成功"));
        text = PresentationState.DescribeControl(new(ControlStatus.Failed, "保存失败",
            false, new(RecoveryStatus.NotAttempted)), true);
        TestAssert.True(text.Contains("未确认关闭") && text.Contains("未尝试"));
    }
    private static void DirtyRecoveryCannotReadAsSuccess()
    {
        var result = new RecoveryResult(RecoveryStatus.Restored, "读回失败");
        TestAssert.True(Ready(recovery: result).HasRecoveryWarning);
        TestAssert.True(!PresentationState.DescribeRecovery(result).Contains("恢复成功"));
    }

    private static readonly Guid Run = Guid.Parse("61c9c1cc-d4a8-4a3e-b1b2-e6b3782242cc");
    private static MeasurementPoint Point(double setpoint, double? power, MeasurementValidity validity = MeasurementValidity.Valid,
        string version = "cpu-v1", OperatingMode mode = OperatingMode.Office, BenchmarkKind kind = BenchmarkKind.Cpu,
        Guid? run = null) => new(run ?? Run, mode, kind, setpoint, 0, 100, power, 1800, 65,
            0, validity, null, version);
    private static IReadOnlyList<IReadOnlyList<MeasurementPoint>> Segments(params MeasurementPoint[] points) =>
        PresentationState.ChartSegments(Run, OperatingMode.Office, BenchmarkKind.Cpu, points);
    private static void EmptyChartHasNoSegments() => TestAssert.Equal(0, Segments().Count);
    private static void ChartOrdersActualPowerNotSetpoint()
    {
        var low = Point(30, 20); var high = Point(20, 30);
        var segments = Segments(high, low);
        TestAssert.Equal(1, segments.Count);
        TestAssert.Equal(low, segments[0][0]);
        TestAssert.Equal(high, segments[0][1]);
    }
    private static void InvalidSetpointBreaksLine()
    {
        var segments = Segments(Point(10, 11), Point(20, 22, MeasurementValidity.Invalid), Point(30, 33));
        TestAssert.Equal(2, segments.Count);
        TestAssert.True(segments.All(segment => segment.Count == 1));
    }
    private static void ChartKeepsRunModeAndKindSeparate()
    {
        var segments = Segments(Point(10, 10), Point(20, 20, mode: OperatingMode.Gaming),
            Point(30, 30, kind: BenchmarkKind.Gpu), Point(40, 40, run: Guid.NewGuid()));
        TestAssert.Equal(1, segments.Count);
        TestAssert.Equal(1, segments[0].Count);
    }
    private static void MixedVersionsDoNotDraw() => TestAssert.Throws<ArgumentException>(() =>
        Segments(Point(10, 10), Point(20, 20, MeasurementValidity.Invalid, "cpu-v2")));
    private static void MissingTelemetryDoesNotDraw() => TestAssert.Equal(0, Segments(Point(10, null)).Count);

    private static RunReport ChartReport(MeasurementPoint recommendation,
        IReadOnlyList<MeasurementPoint>? scans = null, IReadOnlyList<MeasurementPoint>? retests = null) =>
        new(RunReport.CurrentFormatVersion, new ReportIdentity(null, null, null, null, null, "cpu-v1", "gpu-v1"),
            new ScanRequest(Run, OperatingMode.Office, new[] { 10d, 20d }, new[] { 1000 }, 0, TestData.Offset()),
            scans ?? new[] { Point(10, 10), Point(20, 20) }, retests ?? new[] { Point(10, 10) },
            RunStatus.Completed, VerificationStatus.Completed, recommendation, null,
            new(VerificationStatus.NotRun, null, null), new(RecoveryStatus.NotAttempted));

    private static void RejectRecommendation(RunReport report)
    {
        var result = PresentationState.CheckChartRecommendation(report, BenchmarkKind.Cpu);
        TestAssert.True(result.Recommendation is null && result.ScanSupports.Count == 0
            && !string.IsNullOrWhiteSpace(result.Reason));
        // Rejected recommendation evidence does not remove valid raw scanning data.
        TestAssert.True(PresentationState.ChartSegments(Run, OperatingMode.Office,
            BenchmarkKind.Cpu, report.Measurements).SelectMany(s => s).Any());
    }
    private static void RecommendationRejectsWrongRun() =>
        RejectRecommendation(ChartReport(Point(10, 10, run: Guid.NewGuid())));
    private static void RecommendationRejectsWrongMode() =>
        RejectRecommendation(ChartReport(Point(10, 10, mode: OperatingMode.Gaming)));
    private static void RecommendationRejectsWrongKind() =>
        RejectRecommendation(ChartReport(Point(10, 10, kind: BenchmarkKind.Gpu)));
    private static void RecommendationRejectsInvalidPoint()
    {
        RejectRecommendation(ChartReport(Point(10, 10, MeasurementValidity.Invalid)));
        RejectRecommendation(ChartReport(Point(10, null)));
        RejectRecommendation(ChartReport(new(Run, OperatingMode.Office, BenchmarkKind.Cpu,
            10, 0, 100, 10, 1800, 65, 1, MeasurementValidity.Valid, null, "cpu-v1")));
    }
    private static void RecommendationAcceptsNormalSupport()
    {
        var recommendation = Point(10, 10);
        var result = PresentationState.CheckChartRecommendation(ChartReport(recommendation), BenchmarkKind.Cpu);
        TestAssert.Equal(recommendation, result.Recommendation);
        TestAssert.Equal(1, result.ScanSupports.Count);
        TestAssert.Equal(recommendation, result.ScanSupports[0]);
        TestAssert.True(result.Reason is null);
    }
    private static void RecommendationRejectsMissingValidSupport()
    {
        var recommendation = Point(10, 10);
        RejectRecommendation(ChartReport(recommendation, retests: Array.Empty<MeasurementPoint>()));
        RejectRecommendation(ChartReport(recommendation, retests: new[] { Point(10, 10, MeasurementValidity.Invalid) }));
        RejectRecommendation(ChartReport(recommendation, scans: new[] { Point(20, 20) }));
    }
    private static void RecommendationRejectsDifferentSelection() => RejectRecommendation(ChartReport(Point(20, 20),
        retests: new[] { Point(10, 10), Point(20, 20) }));
    private static void RecommendationAcceptsSelectedRetest()
    {
        var recommendation = Point(10, 9);
        var scan = Point(10, 10);
        var result = PresentationState.CheckChartRecommendation(ChartReport(recommendation,
            scans: new[] { scan, Point(20, 20) }, retests: new[] { recommendation }), BenchmarkKind.Cpu);
        TestAssert.Equal(recommendation, result.Recommendation);
        TestAssert.Equal(scan, result.ScanSupports.Single());
    }
    private static void RecommendationRejectsMixedVersions()
    {
        var result = PresentationState.CheckChartRecommendation(ChartReport(Point(10, 10),
            retests: new[] { Point(10, 10), Point(20, 20, MeasurementValidity.Invalid, "cpu-v2") }), BenchmarkKind.Cpu);
        TestAssert.True(result.Recommendation is null && result.ScanSupports.Count == 0
            && !string.IsNullOrWhiteSpace(result.Reason));
    }
}


