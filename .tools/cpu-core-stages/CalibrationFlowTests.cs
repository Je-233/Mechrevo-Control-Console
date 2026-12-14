using System;
using System.Linq;
using FlowStatus = CpuCoreStages.SimulatedFlowStatus;
using Power = CpuCoreStages.SimulatedPowerObservation;
using Recovery = CpuCoreStages.SimulatedRecoveryStatus;
using StageStatus = CpuCoreStages.SimulatedStageStatus;

namespace CpuCoreStages;

internal static class CalibrationFlowTests
{
    public static void Run()
    {
        foreach (int power in new[] { 60, 75 })
        {
            CheckTarget(power);
            CheckBoundaries(power);
        }

        Reject(80, "success");
        Reject(60, "unsupported");
    }

    private static void CheckTarget(int power)
    {
        SimulatedRestoreOutcome confirmed = new(Power.Target, true, Power.Original);
        SimulatedRestoreOutcome skipped = new(null, false, null);

        Check("success", FlowStatus.Completed, Recovery.OriginalConfirmed, confirmed, [3, 3, 3]);
        Check("target-failed", FlowStatus.Failed, Recovery.OriginalConfirmed, confirmed, [3, 2, 0]);
        Check("target-cancelled", FlowStatus.Cancelled, Recovery.OriginalConfirmed, confirmed, [3, 2, 0]);
        Check("target-hot", FlowStatus.Failed, Recovery.OriginalConfirmed, confirmed, [3, 2, 0]);
        Check("target-slow", FlowStatus.Failed, Recovery.OriginalConfirmed, confirmed, [3, 2, 0]);
        Check("workers-unsettled", FlowStatus.Failed, Recovery.BlockedByWorkers, skipped, [3, 2, 0]);
        Check("cleanup-missing", FlowStatus.Failed, Recovery.BlockedByCleanup, skipped, [3, 2, 0]);

        Check("restore-conflict", FlowStatus.Conflict, Recovery.Conflict, new(Power.Conflict, false, null), [3, 3, 0]);
        Check("restore-unknown", FlowStatus.Failed, Recovery.Unconfirmed, new(Power.Unknown, false, null), [3, 3, 0]);
        Check("restore-original", FlowStatus.Failed, Recovery.OriginalObserved, new(Power.Original, false, null), [3, 3, 0]);
        Check("readback-unknown", FlowStatus.Failed, Recovery.Unconfirmed, new(Power.Target, true, Power.Unknown), [3, 3, 0]);
        Check("baseline-failed", FlowStatus.Failed, Recovery.NotAttempted, skipped, null);
        Check("apply-unknown", FlowStatus.Failed, Recovery.Unconfirmed, skipped, [3, 0, 0]);

        void Check(string scenario, FlowStatus status, Recovery recovery, SimulatedRestoreOutcome restore, int[]? counts)
        {
            var result = CalibrationFlow.Simulate(power, scenario);
            var flow = result.Flow;
            var report = result.Calibration;
            var phases = report.Phases;

            void Require(bool condition, string detail)
            {
                if (!condition) throw new InvalidOperationException($"{power} W {scenario}: {detail}");
            }

            Require(flow.TargetPowerW == power && report.TargetPowerW == power &&
                phases.Select(p => p.PowerW).SequenceEqual([80, power, 80]), "phase powers");
            Require(flow.Status == status && flow.Recovery == recovery, $"observed {flow.Status}, {flow.Recovery}");
            Require(flow.Restore == restore, $"observed {flow.Restore}");
            Require(flow.Events.Count(e => e == "restore_requested_once") == (restore.Requested ? 1 : 0), "restore count");
            if (counts is not null)
                Require(phases.Select(p => p.Runs.Count).SequenceEqual(counts), "phase run counts");

            bool completed = status == FlowStatus.Completed;
            Require(flow.Restored.Status == (completed ? StageStatus.Completed : StageStatus.NotStarted), "restored stage");
            if (completed)
                Require(report.AcceptedUnits is > 0 && phases.All(p => p.Runs.All(r =>
                    r.Units == report.AcceptedUnits && r.UnitsCompleted == r.Units)), "nine complete runs");
            else
                Require(report.AcceptedUnits is null, "interrupted calibration accepted units");

            var target = phases[1].Runs;
            if (scenario == "baseline-failed")
            {
                Require(flow.Before.Status == StageStatus.Failed && !flow.ApplyAttempted, "baseline must block apply");
                Require(target.Count == 0 && phases[2].Runs.Count == 0 && flow.Applied.Status == StageStatus.NotStarted,
                    "work after baseline failure");
                return;
            }

            Require(flow.Before.Status == StageStatus.Completed && flow.ApplyAttempted, "apply after baseline");
            if (scenario == "apply-unknown")
            {
                Require(flow.Apply.Readback == Power.Unknown && flow.Applied.Status == StageStatus.NotStarted,
                    "unconfirmed target must block work");
                return;
            }

            Require(flow.Apply.Readback == Power.Target, "target readback");
            if (target.Count == 3)
            {
                Require(flow.Applied.Status == StageStatus.Completed, "target stage");
                return;
            }

            var second = target[1];
            Require(flow.Applied.Status == (second.Cancelled ? StageStatus.Cancelled : StageStatus.Failed), "target stop");
            if (restore.Requested)
                Require(second.WorkersSettled && second.CleanupConfirmed, "restore before worker exit and cleanup");
            Require(scenario switch
            {
                "target-failed" => second.UnitsCompleted != second.Units && !second.Cancelled,
                "target-cancelled" => second.Cancelled,
                "target-hot" => !second.Cancelled && !string.IsNullOrWhiteSpace(second.StopReason),
                "target-slow" => report.StopReason == "phase_runtime_over_12_seconds",
                "workers-unsettled" => !second.WorkersSettled,
                "cleanup-missing" => second.WorkersSettled && !second.CleanupConfirmed,
                _ => false
            }, "second target run");
        }
    }

    private static void CheckBoundaries(int power)
    {
        CalibrationFlowResult Interrupted(string scenario)
        {
            var result = CalibrationFlow.Simulate(power, scenario);
            if (result.Flow.Status == FlowStatus.Completed || result.Calibration.AcceptedUnits is not null ||
                string.IsNullOrWhiteSpace(result.Calibration.StopReason))
                throw new InvalidOperationException($"{scenario}: interruption lost");
            return result;
        }

        foreach (string scenario in new[] { "preflight-failed", "start-hot" })
        {
            var rejected = Interrupted(scenario);
            if (rejected.Calibration.Pilot is not null || rejected.Flow.Before.Status != StageStatus.NotStarted ||
                rejected.Flow.ApplyAttempted || rejected.Flow.RestoreAttempted)
                throw new InvalidOperationException($"{scenario}: started before admission");
        }

        var early = Interrupted("before-target-cancelled");
        var uncertain = Interrupted("idle-unknown");
        if (early.Flow.Applied.Status != StageStatus.NotStarted || !early.Flow.RestoreAttempted ||
            uncertain.Flow.RestoreAttempted || uncertain.Flow.Recovery != Recovery.BlockedByWorkers)
            throw new InvalidOperationException("Early cancellation must check that no target work started.");

        var unstable = Interrupted("target-unstable");
        if (unstable.Calibration.Phases[1].Runs.Count != 3 || unstable.Flow.Applied.Status != StageStatus.Failed ||
            !unstable.Flow.RestoreAttempted || unstable.Flow.Restored.Status != StageStatus.NotStarted)
            throw new InvalidOperationException("The last repeat cannot override a rejected group.");

        var hot = Interrupted("target-hot");
        if (hot.SafetyStop is not { AtMs: 20_000, TemperatureC: 90, OnAc: true } ||
            hot.Calibration.StopReason != hot.SafetyStop.Reason || hot.TransitionError is not null)
            throw new InvalidOperationException("Recovery obscured the original temperature stop.");
        foreach (var (scenario, blocked) in new[] { ("workers-unsettled", Recovery.BlockedByWorkers),
                     ("cleanup-missing", Recovery.BlockedByCleanup) })
        {
            var combined = CalibrationFlow.Simulate(power, scenario,
                qpc => new(new(qpc < 10_000 ? 80 : 90, qpc, qpc), true));
            var target = combined.Calibration.Phases[1].Runs;
            if (combined.Flow.Recovery != blocked || combined.Flow.RestoreAttempted ||
                combined.Flow.Restored.Status != StageStatus.NotStarted || combined.Calibration.AcceptedUnits is not null ||
                combined.SafetyStop != hot.SafetyStop || target.Count != 2 || target[1].StopReason != hot.SafetyStop.Reason ||
                target[1].CleanupConfirmed || target[1].WorkersSettled != (blocked == Recovery.BlockedByCleanup))
                throw new InvalidOperationException($"{power} W {scenario} with heat: expected {blocked}, got {combined.Flow.Recovery}, restore={combined.Flow.RestoreAttempted}.");
        }
        foreach (bool unknown in new[] { false, true })
        {
            var stopped = Interrupted(unknown ? "restore-hot-unknown" : "restore-hot");
            if (stopped.SafetyStop is not { AtMs: 27_150, TemperatureC: 90 } ||
                stopped.TransitionError != stopped.SafetyStop.Reason || !stopped.Flow.RestoreAttempted ||
                stopped.Flow.Recovery != (unknown ? Recovery.Unconfirmed : Recovery.OriginalConfirmed) ||
                stopped.Flow.Restored.Status != StageStatus.NotStarted)
                throw new InvalidOperationException("Thermal stop and restore observation must be independent.");
        }

        foreach (string scenario in new[] { "close-failed", "evidence-failed", "history-failed" })
        {
            var result = Interrupted(scenario);
            if (result.Flow.Recovery != Recovery.OriginalConfirmed || result.Calibration.CandidateUnits is null ||
                result.Calibration.Phases.Any(p => p.Runs.Count != 3 || p.Status != "completed"))
                throw new InvalidOperationException($"{scenario}: lost completed repeats or recovery");
        }
    }

    private static void Reject(int power, string scenario)
    {
        try { CalibrationFlow.Simulate(power, scenario); }
        catch (ArgumentOutOfRangeException) { return; }
        throw new InvalidOperationException($"Unexpectedly accepted {power} W {scenario}.");
    }
}
