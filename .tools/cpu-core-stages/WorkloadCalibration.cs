using System;
using System.Collections.Generic;
using System.Linq;

namespace CpuCoreStages;

internal sealed record WorkloadCalibrationRun(
    int Units,
    int? UnitsCompleted,
    long ElapsedQpc,
    long QpcFrequency,
    bool WorkersSettled,
    bool CleanupConfirmed,
    bool Cancelled = false,
    string? StopReason = null);

internal sealed record WorkloadCalibrationPhaseReport(
    string Phase,
    int PowerW,
    IReadOnlyList<WorkloadCalibrationRun> Runs,
    double? MinimumSeconds,
    double? MedianSeconds,
    double? MaximumSeconds,
    double? SpreadPercent,
    string Status,
    string? StopReason);

internal sealed record WorkloadCalibrationReport(
    int TargetPowerW,
    int Threads,
    WorkloadCalibrationRun? Pilot,
    int? CandidateUnits,
    IReadOnlyList<WorkloadCalibrationPhaseReport> Phases,
    string Status,
    string? StopReason)
{
    public int? UnitsPerThread => CandidateUnits / Threads;
    public int? AcceptedUnits => Status == "completed" ? CandidateUnits : null;
}

internal static class WorkloadCalibration
{
    private const int Threads = GuardedWork.Threads;
    private const int PilotUnits = 12_000;
    private const int MinimumUnits = 12_000;
    private const int MaximumUnits = GuardedWork.Units;
    private const int Repetitions = 3;
    private const int PilotTargetSeconds = 4;
    private const int PhaseMaximumSeconds = 12;
    private const int HardMaximumSeconds = 15;
    private const int MaximumSpreadPercent = 10;

    internal static WorkloadCalibrationReport Simulate(int targetPowerW, Func<long, TransitionSample?>? sampleAt = null) =>
        CalibrationFlow.Simulate(targetPowerW, "success", sampleAt).Calibration;

    internal static WorkloadCalibrationReport Evaluate(
        int targetPowerW,
        Func<WorkloadCalibrationRun> runPilot,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> baselineRuns,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> targetRuns,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> restoredRuns) =>
        EvaluateControlled(CalibrationFlow.DefaultScenario(targetPowerW), runPilot, baselineRuns,
            targetRuns, restoredRuns).Calibration;

    internal static CalibrationFlowResult EvaluateControlled(
        ThreePhaseScenario scenario,
        Func<WorkloadCalibrationRun> runPilot,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> baselineRuns,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> targetRuns,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> restoredRuns,
        Func<int, string?>? checkBoundary = null)
    {
        var phases = new[] { NotStarted("baseline", 80), NotStarted("target", scenario.TargetPowerW), NotStarted("restored", 80) };
        var inputs = new[] { baselineRuns, targetRuns, restoredRuns };
        WorkloadCalibrationRun? pilot = null;
        int? candidate = null;
        string? reason = null;
        string? transitionError = null;
        string status = "failed";

        SimulatedWorkResult Stage(int index)
        {
            if (index == 0)
            {
                pilot = runPilot();
                reason = ValidateRun(pilot, PilotUnits, pilot.QpcFrequency);
                if (reason is not null)
                {
                    status = "stopped";
                    return new(false, pilot.Cancelled, pilot.WorkersSettled, pilot.CleanupConfirmed);
                }
                Int128 scaled = (Int128)PilotUnits * PilotTargetSeconds * pilot.QpcFrequency;
                if (scaled < (Int128)MinimumUnits * pilot.ElapsedQpc || scaled > (Int128)MaximumUnits * pilot.ElapsedQpc)
                {
                    reason = "candidate_units_out_of_range";
                    return new(false, false, true, true);
                }
                candidate = (int)(scaled / pilot.ElapsedQpc / Threads * Threads);
            }

            var phase = phases[index] = EvaluatePhase(phases[index].Phase, phases[index].PowerW,
                inputs[index], candidate!.Value, pilot!.QpcFrequency);
            if (phase.Status != "completed")
            {
                reason = phase.StopReason;
                status = phase.Status;
            }
            var last = phase.Runs.LastOrDefault();
            return new(phase.Status == "completed", last?.Cancelled == true,
                last?.WorkersSettled == true, last?.CleanupConfirmed == true);
        }

        SimulatedStopReason Boundary(int index)
        {
            var error = checkBoundary?.Invoke(index);
            if (error is null) return SimulatedStopReason.None;
            if (index != 0) transitionError = error;
            reason ??= error;
            status = "stopped";
            return SimulatedStopReason.SafetyStop;
        }

        var flow = ThreePhaseFlow.Simulate(scenario, Stage, Boundary);
        if (flow.Status == SimulatedFlowStatus.Completed)
            status = "completed";
        else
        {
            if (flow.Status == SimulatedFlowStatus.Cancelled) status = "stopped";
            reason ??= flow.Events.FirstOrDefault(e => e.StartsWith("cancelled_", StringComparison.Ordinal)) ?? flow.Events[^1];
        }
        return new(new(scenario.TargetPowerW, Threads, pilot, candidate, phases, status, reason), flow, transitionError);
    }

    private static WorkloadCalibrationPhaseReport EvaluatePhase(
        string name,
        int powerW,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> runs,
        int expectedUnits,
        long expectedFrequency)
    {
        var observed = new List<WorkloadCalibrationRun>(Repetitions);
        if (runs.Count != Repetitions)
            return Failed(name, powerW, observed, "phase_requires_three_runs");

        foreach (var repeat in runs)
        {
            WorkloadCalibrationRun run = repeat(expectedUnits);
            observed.Add(run);
            string? stop = ValidateRun(run, expectedUnits, expectedFrequency);
            if (stop is not null)
                return Stopped(name, powerW, observed, stop);
            if (run.ElapsedQpc > (Int128)run.QpcFrequency * PhaseMaximumSeconds)
                return Failed(name, powerW, observed, "phase_runtime_over_12_seconds");
        }

        long[] ticks = observed.Select(run => run.ElapsedQpc).Order().ToArray();
        Int128 spreadScaled = (Int128)(ticks[2] - ticks[0]) * 100;
        bool stable = spreadScaled <= (Int128)ticks[1] * MaximumSpreadPercent;
        double frequency = expectedFrequency;
        return new(name, powerW, observed, ticks[0] / frequency, ticks[1] / frequency, ticks[2] / frequency,
            (double)spreadScaled / ticks[1], stable ? "completed" : "failed",
            stable ? null : "phase_spread_over_10_percent");
    }

    private static string? ValidateRun(WorkloadCalibrationRun run, int expectedUnits, long expectedFrequency)
    {
        if (run.StopReason is not null)
            return run.StopReason;
        if (run.QpcFrequency <= 0)
            return "invalid_qpc_frequency";
        if (run.ElapsedQpc <= 0)
            return "invalid_elapsed_qpc";
        if (run.QpcFrequency != expectedFrequency)
            return "qpc_frequency_changed";
        if (run.ElapsedQpc > (Int128)run.QpcFrequency * HardMaximumSeconds)
            return "runtime_over_15_seconds";
        if (run.Cancelled)
            return "cancelled";
        if (!run.WorkersSettled)
            return "workers_unsettled";
        if (!run.CleanupConfirmed)
            return "cleanup_unconfirmed";
        if (run.Units != expectedUnits || run.UnitsCompleted != expectedUnits)
            return "incomplete_units";
        return null;
    }

    private static WorkloadCalibrationPhaseReport NotStarted(string phase, int powerW) =>
        new(phase, powerW, Array.Empty<WorkloadCalibrationRun>(), null, null, null, null, "not_started", null);

    private static WorkloadCalibrationPhaseReport Failed(
        string phase,
        int powerW,
        IReadOnlyList<WorkloadCalibrationRun> runs,
        string reason) =>
        new(phase, powerW, runs, null, null, null, null, "failed", reason);

    private static WorkloadCalibrationPhaseReport Stopped(
        string phase,
        int powerW,
        IReadOnlyList<WorkloadCalibrationRun> runs,
        string reason) =>
        new(phase, powerW, runs, null, null, null, null, "stopped", reason);
}
