using System.Collections.Generic;

namespace CpuCoreStages;

internal enum SimulatedPowerObservation { Original, Target, Conflict, Unknown }
internal enum SimulatedPreflightStatus { Passed, Failed, UnsupportedTarget }
internal enum SimulatedFlowStatus { Completed, Failed, Cancelled, Conflict }
internal enum SimulatedStageStatus { NotStarted, Completed, Failed, Cancelled }
internal enum SimulatedStopReason { None, Cancellation, SafetyStop }
internal enum SimulatedRecoveryStatus
{
    NotAttempted,
    OriginalObserved,
    OriginalConfirmed,
    Unconfirmed,
    Conflict,
    BlockedByWorkers,
    BlockedByCleanup
}

internal sealed record SimulatedWorkResult(bool Completed, bool Cancelled, bool WorkersSettled, bool CleanupConfirmed);

internal sealed record ThreePhaseScenario(
    int TargetPowerW,
    bool PreflightPassed,
    SimulatedWorkResult Before,
    bool ApplyDispatched,
    SimulatedPowerObservation AfterApply,
    SimulatedWorkResult Applied,
    SimulatedPowerObservation BeforeRestore,
    SimulatedPowerObservation AfterRestore,
    SimulatedWorkResult Restored)
{
    public bool ObserverElevated { get; init; }
    public bool RequiredSensorsOpened { get; init; } = true;
    public SimulatedStopReason StopBeforeBaseline { get; init; }
    public SimulatedStopReason StopBeforeApply { get; init; }
    public SimulatedStopReason StopBeforeAppliedWork { get; init; }
    public bool NoAppliedWorkConfirmed { get; init; }
    public bool RestoreResponseLost { get; init; }
    public SimulatedStopReason StopBeforeRestoredWork { get; init; }
    public bool SensorsClosed { get; init; } = true;
    public bool FinalEvidenceWritten { get; init; } = true;
    public bool HistoryReviewPassed { get; init; } = true;
}

internal sealed record SimulatedStageOutcome(SimulatedStageStatus Status, SimulatedWorkResult? Work);

internal sealed record SimulatedApplyOutcome(bool Requested, SimulatedPowerObservation? Readback);

internal sealed record SimulatedRestoreOutcome(
    SimulatedPowerObservation? BeforeRequest,
    bool Requested,
    SimulatedPowerObservation? Readback);

internal sealed record ThreePhaseFlowResult(
    int TargetPowerW,
    SimulatedPreflightStatus Preflight,
    SimulatedStageOutcome Before,
    SimulatedApplyOutcome Apply,
    SimulatedStageOutcome Applied,
    SimulatedRestoreOutcome Restore,
    SimulatedStageOutcome Restored,
    SimulatedFlowStatus Status,
    SimulatedRecoveryStatus Recovery,
    IReadOnlyList<string> Events)
{
    public bool ApplyAttempted => Apply.Requested;
    public bool RestoreAttempted => Restore.Requested;
}

// Callbacks generate synthetic evidence only after the corresponding stage is allowed.
internal static class ThreePhaseFlow
{
    public static ThreePhaseFlowResult Simulate(ThreePhaseScenario scenario,
        Func<int, SimulatedWorkResult>? simulateStage = null, Func<int, SimulatedStopReason>? checkBoundary = null)
    {
        var events = new List<string>();
        var preflight = SimulatedPreflightStatus.Failed;
        if (scenario.TargetPowerW is not (60 or 75))
        {
            preflight = SimulatedPreflightStatus.UnsupportedTarget;
            events.Add("unsupported_target");
        }
        else if (!scenario.PreflightPassed)
            events.Add("preflight_failed");
        else if (scenario.ObserverElevated)
            events.Add("observer_elevated");
        else if (!scenario.RequiredSensorsOpened)
            events.Add("required_sensor_open_failed");
        else
            preflight = SimulatedPreflightStatus.Passed;

        var before = new SimulatedStageOutcome(SimulatedStageStatus.NotStarted, null);
        var apply = new SimulatedApplyOutcome(false, null);
        var applied = new SimulatedStageOutcome(SimulatedStageStatus.NotStarted, null);
        var restore = new SimulatedRestoreOutcome(null, false, null);
        var restored = new SimulatedStageOutcome(SimulatedStageStatus.NotStarted, null);

        if (preflight != SimulatedPreflightStatus.Passed)
            return Finish(SimulatedFlowStatus.Failed, SimulatedRecoveryStatus.NotAttempted);

        events.Add("preflight_passed");
        var beforeBaseline = BoundaryStop(0, scenario.StopBeforeBaseline);
        if (beforeBaseline != SimulatedStopReason.None)
            return Finish(RecordStop(beforeBaseline, "before_baseline"), SimulatedRecoveryStatus.NotAttempted);
        events.Add("before_started");
        before = Observe(simulateStage?.Invoke(0) ?? scenario.Before);
        if (before.Status != SimulatedStageStatus.Completed)
        {
            events.Add(StageEvent("before", before.Status));
            return Finish(FlowStatusFor(before.Status), SimulatedRecoveryStatus.NotAttempted);
        }
        events.Add("before_completed");

        if (scenario.StopBeforeApply != SimulatedStopReason.None)
            return Finish(RecordStop(scenario.StopBeforeApply, "before_apply"), SimulatedRecoveryStatus.NotAttempted);

        if (!scenario.ApplyDispatched)
        {
            events.Add("apply_not_dispatched");
            return Finish(SimulatedFlowStatus.Failed, SimulatedRecoveryStatus.NotAttempted);
        }

        apply = new(true, scenario.AfterApply);
        events.Add("apply_requested");
        var beforeApplied = BoundaryStop(1, scenario.StopBeforeAppliedWork);
        events.Add(ObservationEvent("apply", scenario.AfterApply));
        if (scenario.AfterApply == SimulatedPowerObservation.Original)
            return Finish(SimulatedFlowStatus.Failed, SimulatedRecoveryStatus.OriginalObserved);
        if (scenario.AfterApply != SimulatedPowerObservation.Target)
        {
            SimulatedRecoveryStatus recovery = scenario.AfterApply == SimulatedPowerObservation.Conflict
                ? SimulatedRecoveryStatus.Conflict
                : SimulatedRecoveryStatus.Unconfirmed;
            SimulatedFlowStatus status = scenario.AfterApply == SimulatedPowerObservation.Conflict
                ? SimulatedFlowStatus.Conflict
                : SimulatedFlowStatus.Failed;
            return Finish(status, recovery);
        }

        SimulatedFlowStatus appliedStatus;
        if (beforeApplied != SimulatedStopReason.None)
        {
            appliedStatus = RecordStop(beforeApplied, "before_applied_work");
            if (!scenario.NoAppliedWorkConfirmed)
            {
                events.Add("no_applied_work_unconfirmed");
                return Finish(appliedStatus, SimulatedRecoveryStatus.BlockedByWorkers);
            }
            events.Add("no_applied_work_confirmed");
        }
        else
        {
            events.Add("applied_started");
            var work = simulateStage?.Invoke(1) ?? scenario.Applied;
            applied = Observe(work);
            appliedStatus = FlowStatusFor(applied.Status);
            events.Add(StageEvent("applied", applied.Status));
            if (!work.WorkersSettled)
            {
                events.Add("applied_workers_unsettled");
                return Finish(appliedStatus, SimulatedRecoveryStatus.BlockedByWorkers);
            }
            events.Add("applied_workers_settled");
            if (!work.CleanupConfirmed)
            {
                events.Add("applied_cleanup_unconfirmed");
                return Finish(appliedStatus, SimulatedRecoveryStatus.BlockedByCleanup);
            }
            events.Add("applied_cleanup_confirmed");
        }

        var incompleteStatus = appliedStatus == SimulatedFlowStatus.Cancelled
            ? SimulatedFlowStatus.Cancelled
            : SimulatedFlowStatus.Failed;
        restore = restore with { BeforeRequest = scenario.BeforeRestore };
        events.Add(ObservationEvent("restore_precondition", scenario.BeforeRestore));
        if (scenario.BeforeRestore == SimulatedPowerObservation.Original)
            return Finish(incompleteStatus, SimulatedRecoveryStatus.OriginalObserved);
        if (scenario.BeforeRestore == SimulatedPowerObservation.Conflict)
            return Finish(SimulatedFlowStatus.Conflict, SimulatedRecoveryStatus.Conflict);
        if (scenario.BeforeRestore != SimulatedPowerObservation.Target)
            return Finish(incompleteStatus, SimulatedRecoveryStatus.Unconfirmed);

        restore = restore with { Requested = true, Readback = scenario.AfterRestore };
        events.Add("restore_requested_once");
        if (scenario.RestoreResponseLost)
            events.Add("restore_response_lost");
        var beforeRestored = BoundaryStop(2, scenario.StopBeforeRestoredWork);
        events.Add(ObservationEvent("restore_readback", scenario.AfterRestore));
        if (scenario.AfterRestore == SimulatedPowerObservation.Conflict)
            return Finish(SimulatedFlowStatus.Conflict, SimulatedRecoveryStatus.Conflict);
        if (scenario.AfterRestore != SimulatedPowerObservation.Original)
            return Finish(incompleteStatus, SimulatedRecoveryStatus.Unconfirmed);

        if (appliedStatus != SimulatedFlowStatus.Completed)
            return Finish(appliedStatus, SimulatedRecoveryStatus.OriginalConfirmed);
        if (beforeRestored != SimulatedStopReason.None)
            return Finish(RecordStop(beforeRestored, "before_restored_work"),
                SimulatedRecoveryStatus.OriginalConfirmed);

        events.Add("restored_started");
        restored = Observe(simulateStage?.Invoke(2) ?? scenario.Restored);
        events.Add(StageEvent("restored", restored.Status));
        return Finish(FlowStatusFor(restored.Status), SimulatedRecoveryStatus.OriginalConfirmed);

        SimulatedStopReason BoundaryStop(int index, SimulatedStopReason stop)
        {
            var observed = checkBoundary?.Invoke(index) ?? SimulatedStopReason.None;
            return observed == SimulatedStopReason.None ? stop : observed;
        }

        SimulatedFlowStatus RecordStop(SimulatedStopReason reason, string point)
        {
            bool cancelled = reason == SimulatedStopReason.Cancellation;
            events.Add(cancelled ? $"cancelled_{point}" : $"safety_stop_{point}");
            return cancelled ? SimulatedFlowStatus.Cancelled : SimulatedFlowStatus.Failed;
        }

        ThreePhaseFlowResult Finish(SimulatedFlowStatus status, SimulatedRecoveryStatus recovery)
        {
            if (preflight == SimulatedPreflightStatus.Passed && !scenario.SensorsClosed)
                events.Add("sensor_close_failed");
            if (!scenario.FinalEvidenceWritten)
                events.Add("final_evidence_write_failed");
            if (!scenario.HistoryReviewPassed)
                events.Add("history_review_failed");
            if (status == SimulatedFlowStatus.Completed &&
                (!scenario.SensorsClosed || !scenario.FinalEvidenceWritten || !scenario.HistoryReviewPassed))
                status = SimulatedFlowStatus.Failed;

            return new(scenario.TargetPowerW, preflight, before, apply, applied, restore, restored,
                status, recovery, events.ToArray());
        }
    }

    private static SimulatedStageOutcome Observe(SimulatedWorkResult result)
    {
        SimulatedStageStatus status = result.Cancelled
            ? SimulatedStageStatus.Cancelled
            : result.Completed && result.WorkersSettled && result.CleanupConfirmed
                ? SimulatedStageStatus.Completed
                : SimulatedStageStatus.Failed;
        return new(status, result);
    }

    private static SimulatedFlowStatus FlowStatusFor(SimulatedStageStatus status) => status switch
    {
        SimulatedStageStatus.Completed => SimulatedFlowStatus.Completed,
        SimulatedStageStatus.Cancelled => SimulatedFlowStatus.Cancelled,
        _ => SimulatedFlowStatus.Failed
    };

    private static string StageEvent(string stage, SimulatedStageStatus status) => status switch
    {
        SimulatedStageStatus.Completed => $"{stage}_completed",
        SimulatedStageStatus.Cancelled => $"{stage}_cancelled",
        SimulatedStageStatus.Failed => $"{stage}_failed",
        _ => $"{stage}_not_started"
    };

    private static string ObservationEvent(string transition, SimulatedPowerObservation observation) => observation switch
    {
        SimulatedPowerObservation.Original => $"{transition}_original_observed",
        SimulatedPowerObservation.Target => $"{transition}_target_observed",
        SimulatedPowerObservation.Conflict => $"{transition}_conflict_observed",
        _ => $"{transition}_state_unknown"
    };
}
