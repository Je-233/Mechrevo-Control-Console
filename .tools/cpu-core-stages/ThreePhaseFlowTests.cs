using System;
using System.Linq;

namespace CpuCoreStages;

internal static class ThreePhaseFlowTests
{
    private static readonly SimulatedWorkResult Completed = new(true, false, true, true);
    private static readonly SimulatedWorkResult FailedButSettled = new(false, false, true, true);
    private static readonly SimulatedWorkResult CancelledButSettled = new(false, true, true, true);
    private static readonly SimulatedWorkResult FailedUnsettled = new(false, false, false, false);
    private static readonly SimulatedWorkResult SettledWithoutCleanup = new(false, false, true, false);

    public static void Run()
    {
        CompletesAllThreePhasesInOrder();
        RejectsBeforeWriteWhenPreflightOrBaselineFails();
        RejectsElevatedObserverOrUnavailableSensorsBeforeBaseline();
        DoesNotApplyAfterCancelledOrUnsettledBaseline();
        StopsBetweenStagesWithoutStartingMoreWork();
        RequiresIdleConfirmationAndTargetOwnershipBeforeEarlyRestore();
        ApplyRequestAndReadbackAreSeparateEvidence();
        DoesNotRunAppliedPhaseWhenTargetIsNotConfirmed();
        SettledAppliedFailureRestoresOnceButDoesNotRunRestoredWork();
        DoesNotRestoreUntilWorkerSettlementAndCleanup();
        DoesNotOverwriteStateThatChangedBeforeRestore();
        DoesNotRepeatRestoreWhenReadbackIsUnknownOrConflicting();
        UsesReadbackAfterLostRestoreResponse();
        PreservesCancellationWhenRestoreStateIsUnconfirmed();
        KeepsSuccessfulRestoreSeparateFromRestoredPhaseFailure();
        FinalizationFailuresPreserveRecovery();
        AcceptsEitherSingleTargetPerRun();
    }

    private static void CompletesAllThreePhasesInOrder()
    {
        ThreePhaseFlowResult result = ThreePhaseFlow.Simulate(Scenario());

        Equal(SimulatedFlowStatus.Completed, result.Status, "complete flow status");
        Equal(SimulatedRecoveryStatus.OriginalConfirmed, result.Recovery, "complete flow recovery");
        True(result.ApplyAttempted && result.RestoreAttempted, "both transitions attempted once");
        Equal(SimulatedPowerObservation.Target, result.Apply.Readback, "applied readback");
        Equal(SimulatedPowerObservation.Target, result.Restore.BeforeRequest, "restore precondition");
        Equal(SimulatedPowerObservation.Original, result.Restore.Readback, "restore readback");
        Equal(SimulatedStageStatus.Completed, result.Before.Status, "baseline stage result");
        Equal(SimulatedStageStatus.Completed, result.Applied.Status, "applied stage result");
        Equal(SimulatedStageStatus.Completed, result.Restored.Status, "restored stage result");
        string[] expected =
        [
            "preflight_passed", "before_started", "before_completed", "apply_requested", "apply_target_observed",
            "applied_started", "applied_completed", "applied_workers_settled", "applied_cleanup_confirmed",
            "restore_precondition_target_observed", "restore_requested_once", "restore_readback_original_observed",
            "restored_started", "restored_completed"
        ];
        True(result.Events.SequenceEqual(expected), "phase event order");
    }

    private static void RejectsBeforeWriteWhenPreflightOrBaselineFails()
    {
        ThreePhaseFlowResult rejected = ThreePhaseFlow.Simulate(Scenario() with { PreflightPassed = false });
        Equal(SimulatedPreflightStatus.Failed, rejected.Preflight, "preflight status");
        True(!rejected.ApplyAttempted && !rejected.RestoreAttempted, "preflight must not write");
        Equal(SimulatedStageStatus.NotStarted, rejected.Before.Status, "preflight must not start work");

        ThreePhaseFlowResult beforeFailed = ThreePhaseFlow.Simulate(Scenario() with { Before = FailedButSettled });
        Equal(SimulatedFlowStatus.Failed, beforeFailed.Status, "baseline status");
        True(!beforeFailed.ApplyAttempted && !beforeFailed.RestoreAttempted, "baseline failure must not write");
        Equal(SimulatedStageStatus.Failed, beforeFailed.Before.Status, "baseline failure retained");
    }

    private static void RejectsElevatedObserverOrUnavailableSensorsBeforeBaseline()
    {
        foreach (var (scenario, reason) in new[]
        {
            (Scenario() with { ObserverElevated = true }, "observer_elevated"),
            (Scenario() with { RequiredSensorsOpened = false }, "required_sensor_open_failed")
        })
        {
            ThreePhaseFlowResult result = ThreePhaseFlow.Simulate(scenario);
            Equal(SimulatedPreflightStatus.Failed, result.Preflight, reason);
            Equal(SimulatedFlowStatus.Failed, result.Status, reason);
            Equal(SimulatedStageStatus.NotStarted, result.Before.Status, reason);
            True(!result.ApplyAttempted && !result.RestoreAttempted, $"{reason} must block both requests");
            True(result.Events.Contains(reason) && !result.Events.Contains("before_started"), reason);
        }
    }

    private static void DoesNotApplyAfterCancelledOrUnsettledBaseline()
    {
        ThreePhaseFlowResult cancelled = ThreePhaseFlow.Simulate(Scenario() with { Before = CancelledButSettled });
        Equal(SimulatedFlowStatus.Cancelled, cancelled.Status, "baseline cancellation status");
        True(!cancelled.ApplyAttempted && !cancelled.RestoreAttempted, "baseline cancellation must not write");

        ThreePhaseFlowResult unsettled = ThreePhaseFlow.Simulate(Scenario() with { Before = FailedUnsettled });
        Equal(SimulatedFlowStatus.Failed, unsettled.Status, "unsettled baseline status");
        True(!unsettled.ApplyAttempted && !unsettled.RestoreAttempted, "unsettled baseline must not write");
    }

    private static void StopsBetweenStagesWithoutStartingMoreWork()
    {
        foreach (var (reason, expected) in new[]
        {
            (SimulatedStopReason.Cancellation, SimulatedFlowStatus.Cancelled),
            (SimulatedStopReason.SafetyStop, SimulatedFlowStatus.Failed)
        })
        {
            ThreePhaseFlowResult beforeApply = ThreePhaseFlow.Simulate(Scenario() with { StopBeforeApply = reason });
            Equal(expected, beforeApply.Status, $"{reason} before apply");
            Equal(SimulatedStageStatus.Completed, beforeApply.Before.Status, "completed baseline retained");
            Equal(SimulatedRecoveryStatus.NotAttempted, beforeApply.Recovery, "nothing to restore");
            True(!beforeApply.ApplyAttempted && !beforeApply.RestoreAttempted, "stop before dispatch blocks writes");

            ThreePhaseFlowResult beforeWork = ThreePhaseFlow.Simulate(Scenario() with
            {
                StopBeforeAppliedWork = reason,
                NoAppliedWorkConfirmed = true
            });
            Equal(expected, beforeWork.Status, $"{reason} after target confirmation");
            Equal(SimulatedPowerObservation.Target, beforeWork.Apply.Readback, "target was observed");
            Equal(SimulatedStageStatus.NotStarted, beforeWork.Applied.Status, "target work skipped");
            True(beforeWork.Applied.Work is null && !beforeWork.Events.Contains("applied_started"),
                "skipped target work has no worker evidence");
            Equal(1, beforeWork.Events.Count(item => item == "restore_requested_once"), "one conditional restore");
            Equal(SimulatedRecoveryStatus.OriginalConfirmed, beforeWork.Recovery, "idle stop permits recovery");
            Equal(SimulatedStageStatus.NotStarted, beforeWork.Restored.Status, "stop survives recovery");

            ThreePhaseFlowResult afterRestore = ThreePhaseFlow.Simulate(Scenario() with { StopBeforeRestoredWork = reason });
            Equal(expected, afterRestore.Status, $"{reason} after recovery");
            Equal(SimulatedStageStatus.Completed, afterRestore.Applied.Status, "target work completed");
            Equal(SimulatedRecoveryStatus.OriginalConfirmed, afterRestore.Recovery, "original already observed");
            Equal(SimulatedStageStatus.NotStarted, afterRestore.Restored.Status, "final work skipped");
            True(afterRestore.Restored.Work is null && !afterRestore.Events.Contains("restored_started"),
                "stop after readback precedes the final worker");
            Equal(1, afterRestore.Events.Count(item => item == "restore_requested_once"), "no second restore on stop");
        }
    }

    private static void RequiresIdleConfirmationAndTargetOwnershipBeforeEarlyRestore()
    {
        var stopped = Scenario() with { StopBeforeAppliedWork = SimulatedStopReason.Cancellation };
        ThreePhaseFlowResult uncertain = ThreePhaseFlow.Simulate(stopped);
        Equal(SimulatedFlowStatus.Cancelled, uncertain.Status, "cancelled before target work");
        Equal(SimulatedRecoveryStatus.BlockedByWorkers, uncertain.Recovery, "idle state is unconfirmed");
        True(!uncertain.RestoreAttempted && uncertain.Restore.BeforeRequest is null, "no restore until idle");

        ThreePhaseFlowResult conflict = ThreePhaseFlow.Simulate(stopped with
        {
            NoAppliedWorkConfirmed = true,
            BeforeRestore = SimulatedPowerObservation.Conflict
        });
        Equal(SimulatedFlowStatus.Conflict, conflict.Status, "external change before early restore");
        Equal(SimulatedRecoveryStatus.Conflict, conflict.Recovery, "early restore checks ownership");
        True(!conflict.RestoreAttempted, "idle confirmation cannot authorize overwriting external changes");
    }

    private static void ApplyRequestAndReadbackAreSeparateEvidence()
    {
        ThreePhaseFlowResult notDispatched = ThreePhaseFlow.Simulate(Scenario() with { ApplyDispatched = false });
        True(!notDispatched.ApplyAttempted && notDispatched.Apply.Readback is null,
            "an undispatched apply must have no request or readback evidence");

        ThreePhaseFlowResult original = ThreePhaseFlow.Simulate(Scenario() with
        {
            AfterApply = SimulatedPowerObservation.Original
        });
        True(original.ApplyAttempted, "dispatched apply request must be retained");
        Equal(SimulatedPowerObservation.Original, original.Apply.Readback, "original apply readback retained");
        Equal(SimulatedRecoveryStatus.OriginalObserved, original.Recovery, "original state after apply");
        True(!original.RestoreAttempted, "observing original after apply must not send another write");
    }

    private static void DoesNotRunAppliedPhaseWhenTargetIsNotConfirmed()
    {
        foreach (SimulatedPowerObservation observation in new[]
                 { SimulatedPowerObservation.Unknown, SimulatedPowerObservation.Conflict })
        {
            ThreePhaseFlowResult result = ThreePhaseFlow.Simulate(Scenario() with { AfterApply = observation });
            Equal(observation == SimulatedPowerObservation.Conflict ? SimulatedFlowStatus.Conflict : SimulatedFlowStatus.Failed,
                result.Status, $"apply {observation} status");
            Equal(observation == SimulatedPowerObservation.Conflict ? SimulatedRecoveryStatus.Conflict : SimulatedRecoveryStatus.Unconfirmed,
                result.Recovery, $"apply {observation} recovery");
            True(result.ApplyAttempted && !result.RestoreAttempted, $"apply {observation} must not restore blindly");
            Equal(SimulatedStageStatus.NotStarted, result.Applied.Status, $"apply {observation} must block work");
        }
    }

    private static void SettledAppliedFailureRestoresOnceButDoesNotRunRestoredWork()
    {
        ThreePhaseFlowResult cancelled = ThreePhaseFlow.Simulate(Scenario() with { Applied = CancelledButSettled });
        Equal(SimulatedFlowStatus.Cancelled, cancelled.Status, "cancelled applied phase status");
        Equal(SimulatedRecoveryStatus.OriginalConfirmed, cancelled.Recovery, "cancelled flow recovery");
        True(cancelled.RestoreAttempted, "settled cancelled work permits one restore");
        Equal(1, cancelled.Events.Count(item => item == "restore_requested_once"), "cancelled restore request count");
        Equal(SimulatedStageStatus.NotStarted, cancelled.Restored.Status, "cancelled flow must not run restored work");

        ThreePhaseFlowResult failed = ThreePhaseFlow.Simulate(Scenario() with { Applied = FailedButSettled });
        Equal(SimulatedFlowStatus.Failed, failed.Status, "settled applied failure status");
        Equal(SimulatedRecoveryStatus.OriginalConfirmed, failed.Recovery, "settled applied failure recovery");
        True(failed.RestoreAttempted, "settled applied failure permits conditional restore");
        Equal(SimulatedStageStatus.NotStarted, failed.Restored.Status, "failed applied work blocks restored workload");
    }

    private static void DoesNotRestoreUntilWorkerSettlementAndCleanup()
    {
        ThreePhaseFlowResult unsettled = ThreePhaseFlow.Simulate(Scenario() with { Applied = FailedUnsettled });
        Equal(SimulatedRecoveryStatus.BlockedByWorkers, unsettled.Recovery, "unsettled worker recovery");
        True(!unsettled.RestoreAttempted, "unsettled workers must block concurrent power restore");

        ThreePhaseFlowResult unclean = ThreePhaseFlow.Simulate(Scenario() with { Applied = SettledWithoutCleanup });
        Equal(SimulatedRecoveryStatus.BlockedByCleanup, unclean.Recovery, "unclean worker recovery");
        True(!unclean.RestoreAttempted, "unconfirmed cleanup must block power restore");
    }

    private static void DoesNotOverwriteStateThatChangedBeforeRestore()
    {
        foreach (SimulatedPowerObservation observation in new[]
                 { SimulatedPowerObservation.Original, SimulatedPowerObservation.Unknown, SimulatedPowerObservation.Conflict })
        {
            ThreePhaseFlowResult result = ThreePhaseFlow.Simulate(Scenario() with { BeforeRestore = observation });
            True(!result.RestoreAttempted, $"{observation} before restore must block a write");
            Equal(observation, result.Restore.BeforeRequest, $"{observation} before-restore evidence");
            Equal(SimulatedStageStatus.NotStarted, result.Restored.Status, $"{observation} before restore blocks final work");
            Equal(observation == SimulatedPowerObservation.Original ? SimulatedRecoveryStatus.OriginalObserved :
                observation == SimulatedPowerObservation.Conflict ? SimulatedRecoveryStatus.Conflict : SimulatedRecoveryStatus.Unconfirmed,
                result.Recovery, $"{observation} before-restore status");
        }
    }

    private static void DoesNotRepeatRestoreWhenReadbackIsUnknownOrConflicting()
    {
        foreach (SimulatedPowerObservation observation in new[]
                 { SimulatedPowerObservation.Unknown, SimulatedPowerObservation.Target, SimulatedPowerObservation.Conflict })
        {
            ThreePhaseFlowResult result = ThreePhaseFlow.Simulate(Scenario() with { AfterRestore = observation });
            True(result.RestoreAttempted, "one restore request was recorded");
            Equal(observation, result.Restore.Readback, $"{observation} restore readback");
            True(!result.Events.Contains("restore_response_lost"), "readback alone does not imply a lost response");
            Equal(1, result.Events.Count(item => item == "restore_requested_once"), "restore request count");
            Equal(SimulatedStageStatus.NotStarted, result.Restored.Status, $"{observation} restoration blocks final phase");
            Equal(observation == SimulatedPowerObservation.Conflict ? SimulatedRecoveryStatus.Conflict : SimulatedRecoveryStatus.Unconfirmed,
                result.Recovery, $"{observation} recovery status");
        }
    }

    private static void UsesReadbackAfterLostRestoreResponse()
    {
        var lost = Scenario() with { RestoreResponseLost = true };
        ThreePhaseFlowResult confirmed = ThreePhaseFlow.Simulate(lost);
        Equal(SimulatedFlowStatus.Completed, confirmed.Status, "complete original readback permits final work");
        Equal(SimulatedRecoveryStatus.OriginalConfirmed, confirmed.Recovery, "lost response with original readback");
        Equal(SimulatedStageStatus.Completed, confirmed.Restored.Status, "final work after original readback");
        True(confirmed.Events.Contains("restore_response_lost"), "response loss recorded despite successful readback");
        Equal(1, confirmed.Events.Count(item => item == "restore_requested_once"), "lost response cannot trigger retry");

        ThreePhaseFlowResult unknown = ThreePhaseFlow.Simulate(lost with { AfterRestore = SimulatedPowerObservation.Unknown });
        Equal(SimulatedFlowStatus.Failed, unknown.Status, "lost response and unknown readback");
        Equal(SimulatedRecoveryStatus.Unconfirmed, unknown.Recovery, "no confirmation from unknown readback");
        Equal(SimulatedStageStatus.NotStarted, unknown.Restored.Status, "unknown readback blocks final work");
        True(unknown.Events.TakeLast(3).SequenceEqual(new[]
        {
            "restore_requested_once", "restore_response_lost", "restore_readback_state_unknown"
        }), "response loss and unknown readback are separate observations");
        Equal(1, unknown.Events.Count(item => item == "restore_requested_once"), "no retry after unknown readback");
    }

    private static void KeepsSuccessfulRestoreSeparateFromRestoredPhaseFailure()
    {
        ThreePhaseFlowResult result = ThreePhaseFlow.Simulate(Scenario() with { Restored = FailedButSettled });
        Equal(SimulatedFlowStatus.Failed, result.Status, "restored phase failure status");
        Equal(SimulatedRecoveryStatus.OriginalConfirmed, result.Recovery, "recovery remains confirmed after phase failure");
        Equal(SimulatedStageStatus.Failed, result.Restored.Status, "restored phase failure retained");
        True(result.RestoreAttempted, "restoration did occur");

        ThreePhaseFlowResult cancelledAfterRestore = ThreePhaseFlow.Simulate(Scenario() with
        {
            Restored = CancelledButSettled
        });
        Equal(SimulatedFlowStatus.Cancelled, cancelledAfterRestore.Status, "restored phase cancellation status");
        Equal(SimulatedRecoveryStatus.OriginalConfirmed, cancelledAfterRestore.Recovery,
            "restored phase cancellation preserves recovery result");
    }

    private static void PreservesCancellationWhenRestoreStateIsUnconfirmed()
    {
        ThreePhaseFlowResult beforeRestoreUnknown = ThreePhaseFlow.Simulate(Scenario() with
        {
            Applied = CancelledButSettled,
            BeforeRestore = SimulatedPowerObservation.Unknown
        });
        Equal(SimulatedFlowStatus.Cancelled, beforeRestoreUnknown.Status,
            "cancellation remains the diagnostic status when restore precondition is unknown");
        Equal(SimulatedRecoveryStatus.Unconfirmed, beforeRestoreUnknown.Recovery,
            "restore precondition remains independently unconfirmed");

        ThreePhaseFlowResult afterRestoreUnknown = ThreePhaseFlow.Simulate(Scenario() with
        {
            Applied = CancelledButSettled,
            AfterRestore = SimulatedPowerObservation.Unknown
        });
        Equal(SimulatedFlowStatus.Cancelled, afterRestoreUnknown.Status,
            "cancellation remains the diagnostic status when restore readback is unknown");
        Equal(SimulatedRecoveryStatus.Unconfirmed, afterRestoreUnknown.Recovery,
            "restore readback remains independently unconfirmed");
        Equal(1, afterRestoreUnknown.Events.Count(item => item == "restore_requested_once"),
            "unknown readback must not repeat restoration");
    }

    private static void FinalizationFailuresPreserveRecovery()
    {
        foreach (var (scenario, failure) in new[]
        {
            (Scenario() with { SensorsClosed = false }, "sensor_close_failed"),
            (Scenario() with { FinalEvidenceWritten = false }, "final_evidence_write_failed"),
            (Scenario() with { HistoryReviewPassed = false }, "history_review_failed")
        })
        {
            ThreePhaseFlowResult result = ThreePhaseFlow.Simulate(scenario);
            Equal(SimulatedFlowStatus.Failed, result.Status, failure);
            Equal(SimulatedStageStatus.Completed, result.Restored.Status, $"{failure} retains completed work");
            Equal(SimulatedRecoveryStatus.OriginalConfirmed, result.Recovery, $"{failure} retains recovery");
            Equal(SimulatedPowerObservation.Original, result.Restore.Readback, $"{failure} retains readback");
            Equal(failure, result.Events.Last(), "failure recorded after restored work");
            Equal(1, result.Events.Count(item => item == "restore_requested_once"), $"{failure} must not retry");
        }

        ThreePhaseFlowResult cancelled = ThreePhaseFlow.Simulate(Scenario() with
        {
            Applied = CancelledButSettled,
            AfterRestore = SimulatedPowerObservation.Unknown,
            FinalEvidenceWritten = false
        });
        Equal(SimulatedFlowStatus.Cancelled, cancelled.Status, "retain cancellation on write failure");
        Equal(SimulatedRecoveryStatus.Unconfirmed, cancelled.Recovery, "write failure preserves uncertain recovery");
        True(cancelled.Events.Contains("final_evidence_write_failed"), "record write failure even on cancellation");
    }

    private static void AcceptsEitherSingleTargetPerRun()
    {
        foreach (int power in new[] { 60, 75 })
        {
            ThreePhaseFlowResult result = ThreePhaseFlow.Simulate(Scenario() with { TargetPowerW = power });
            Equal(SimulatedFlowStatus.Completed, result.Status, $"{power} W simulated status");
            Equal(power, result.TargetPowerW, $"{power} W retained");
        }

        ThreePhaseFlowResult invalid = ThreePhaseFlow.Simulate(Scenario() with { TargetPowerW = 65 });
        Equal(SimulatedPreflightStatus.UnsupportedTarget, invalid.Preflight, "unsupported target preflight");
        True(!invalid.ApplyAttempted && !invalid.RestoreAttempted, "unsupported target must be rejected before any write");
    }

    private static ThreePhaseScenario Scenario() => new(
        TargetPowerW: 60,
        PreflightPassed: true,
        Before: Completed,
        ApplyDispatched: true,
        AfterApply: SimulatedPowerObservation.Target,
        Applied: Completed,
        BeforeRestore: SimulatedPowerObservation.Target,
        AfterRestore: SimulatedPowerObservation.Original,
        Restored: Completed);

    private static void Equal<T>(T expected, T actual, string label)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException($"{label}: expected {expected}, actual {actual}.");
    }

    private static void True(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
    }
}
