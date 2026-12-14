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
    WorkloadCalibrationRun Pilot,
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

    internal static WorkloadCalibrationReport Simulate(int targetPowerW) =>
        Simulate(targetPowerW, qpc => new(new(70, qpc, qpc), true));

    internal static WorkloadCalibrationReport Simulate(int targetPowerW, Func<long, TransitionSample?> sampleAt)
    {
        const long frequency = 1_000;
        var safety = new ContinuousSafety(frequency);
        long now = 0;
        long nextCheck = 0;
        long decision = 0;

        void MonitorUntil(long end)
        {
            for (; nextCheck <= end; nextCheck += 50)
            {
                var sample = sampleAt(nextCheck);
                if (sample is null)
                {
                    safety.CoverThrough(nextCheck);
                    continue;
                }
                decision = sample.Temperature.DecisionQpc;
                safety.Observe(sample.Temperature, sample.OnAc);
            }
            // A read started on the boundary can finish after the simulated work did.
            safety.CoverThrough(Math.Max(end, decision));
            now = end;
        }

        WorkloadCalibrationRun Sample(int count, long duration)
        {
            long start = now;
            try
            {
                MonitorUntil(start + duration);
                return new(count, count, duration, frequency, true, true);
            }
            catch (InvalidDataException error)
            {
                return new(count, null, Math.Min(duration, Math.Max(nextCheck, decision) - start), frequency, true, true,
                    StopReason: error.Message);
            }
        }

        Func<int, WorkloadCalibrationRun>[] Runs(params long[] durations) =>
            durations.Select<long, Func<int, WorkloadCalibrationRun>>(duration => units => Sample(units, duration)).ToArray();

        return Evaluate(targetPowerW, () => Sample(PilotUnits, 3_000), Runs(3_900, 4_000, 4_100),
            Runs(3_920, 4_000, 4_080), Runs(3_960, 4_000, 4_040), () => MonitorUntil(now + 100));
    }

    internal static WorkloadCalibrationReport Evaluate(
        int targetPowerW,
        Func<WorkloadCalibrationRun> runPilot,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> baselineRuns,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> targetRuns,
        IReadOnlyList<Func<int, WorkloadCalibrationRun>> restoredRuns,
        Action? checkTransition = null)
    {
        if (targetPowerW is not (60 or 75))
            throw new ArgumentOutOfRangeException(nameof(targetPowerW), "Target power must be 60 W or 75 W.");
        ArgumentNullException.ThrowIfNull(runPilot);
        ArgumentNullException.ThrowIfNull(baselineRuns);
        ArgumentNullException.ThrowIfNull(targetRuns);
        ArgumentNullException.ThrowIfNull(restoredRuns);

        var phases = new List<WorkloadCalibrationPhaseReport>(3)
        {
            NotStarted("baseline", 80),
            NotStarted("target", targetPowerW),
            NotStarted("restored", 80)
        };

        WorkloadCalibrationRun pilot = runPilot();
        string? pilotStop = ValidateRun(pilot, PilotUnits, pilot.QpcFrequency);
        if (pilotStop is not null)
            return Report(null, "stopped", pilotStop);

        Int128 scaledCandidate = (Int128)PilotUnits * PilotTargetSeconds * pilot.QpcFrequency;
        if (scaledCandidate < (Int128)MinimumUnits * pilot.ElapsedQpc ||
            scaledCandidate > (Int128)MaximumUnits * pilot.ElapsedQpc)
            return Report(null, "failed", "candidate_units_out_of_range");

        int candidateUnits = (int)(scaledCandidate / pilot.ElapsedQpc / Threads * Threads);
        var inputs = new[]
        {
            (Name: "baseline", PowerW: 80, Runs: baselineRuns),
            (Name: "target", PowerW: targetPowerW, Runs: targetRuns),
            (Name: "restored", PowerW: 80, Runs: restoredRuns)
        };

        for (int index = 0; index < inputs.Length; index++)
        {
            var input = inputs[index];
            if (index > 0)
            {
                try
                {
                    checkTransition?.Invoke();
                }
                catch (InvalidDataException error)
                {
                    return Report(candidateUnits, "stopped", error.Message);
                }
            }
            WorkloadCalibrationPhaseReport phase = EvaluatePhase(
                input.Name, input.PowerW, input.Runs, candidateUnits, pilot.QpcFrequency);
            phases[index] = phase;
            if (phase.Status != "completed")
                return Report(candidateUnits, phase.Status, phase.StopReason);
        }

        return Report(candidateUnits, "completed", null);

        WorkloadCalibrationReport Report(int? units, string status, string? reason) =>
            new(targetPowerW, Threads, pilot, units, phases.ToArray(), status, reason);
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
