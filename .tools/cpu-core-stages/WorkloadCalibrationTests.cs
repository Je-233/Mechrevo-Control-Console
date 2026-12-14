using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace CpuCoreStages;

internal static class WorkloadCalibrationTests
{
    private const int Candidate = 15_996;

    public static void Run()
    {
        SimulationIsDeterministicAndSerializable();
        CandidateUsesRawRangeAndFloorToTwelve();
        PilotStopsOnUnsafeOrIncompleteInput();
        PhaseStopsOnUnsafeOrIncompleteInput();
        EnforcesRuntimeAndRepeatabilityBoundaries();
        RequiresThreeEqualCompleteRunsPerPhase();
        SafetyMonitoringSpansEveryCalibrationRun();
        RejectsUnsupportedTarget();
    }

    private static void SimulationIsDeterministicAndSerializable()
    {
        WorkloadCalibrationReport first = WorkloadCalibration.Simulate(60);
        WorkloadCalibrationReport second = WorkloadCalibration.Simulate(60);
        WorkloadCalibrationReport seventyFive = WorkloadCalibration.Simulate(75);

        Equal("completed", first.Status, "simulation status");
        Equal(12, first.Threads, "fixed thread count");
        Equal(Candidate, first.CandidateUnits, "four-second candidate");
        Equal(1_333, first.UnitsPerThread, "whole units per worker");
        Equal(3, first.Phases.Count, "phase count");
        Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second), "deterministic report JSON");
        Equal(75, seventyFive.TargetPowerW, "target retained");
        foreach (var result in new[] { first, seventyFive })
        {
            Equal(Candidate, result.AcceptedUnits, "complete calibration accepts units");
            True(result.Phases.Select(p => p.PowerW).SequenceEqual([80, result.TargetPowerW, 80]), "phase targets");
            True(result.Phases.All(p => p.Status == "completed" && p.Runs.Count == 3 &&
                p.Runs.All(r => r.UnitsCompleted == result.Threads * result.UnitsPerThread)), "nine full repetitions");
            True(result.Phases.Select(p => p.SpreadPercent).SequenceEqual([5d, 4d, 2d]), "independent spreads");
        }

        using JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(first,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Equal(Candidate, document.RootElement.GetProperty("candidateUnits").GetInt32(), "JSON candidate field");
    }

    private static void CandidateUsesRawRangeAndFloorToTwelve()
    {
        WorkloadCalibrationReport floored = Evaluate(Pilot(3_010), WithUnits(15_936), WithUnits(15_936), WithUnits(15_936));
        Equal(15_936, floored.CandidateUnits, "floor to twelve");
        Equal("completed", floored.Status, "floored candidate accepted");

        WorkloadCalibrationReport minimum = Evaluate(Pilot(4_000), WithUnits(12_000), WithUnits(12_000), WithUnits(12_000));
        Equal(12_000, minimum.AcceptedUnits, "minimum candidate accepted");

        WorkloadCalibrationReport maximum = Evaluate(new(12_000, 12_000, 1_000, 10_000, true, true),
            WithUnits(480_000, 10_000), WithUnits(480_000, 10_000), WithUnits(480_000, 10_000));
        Equal(480_000, maximum.AcceptedUnits, "maximum candidate accepted");

        foreach (var (ticks, units) in new[] { (1_000_001, 479_988), (39_999_999, 12_000) })
        {
            var runs = WithUnits(units, 10_000_000);
            var inside = Evaluate(Sample(12_000, ticks, 10_000_000), runs, runs, runs);
            Equal(units, inside.AcceptedUnits, "one tick inside the range");
        }

        WorkloadCalibrationReport rawAboveMaximum = Evaluate(new(12_000, 12_000, 48_000, 480_001, true, true),
            WithUnits(480_000), WithUnits(480_000), WithUnits(480_000));
        Equal("failed", rawAboveMaximum.Status, "raw estimate above maximum rejected");
        Equal("candidate_units_out_of_range", rawAboveMaximum.StopReason, "raw range failure reason");
        True(rawAboveMaximum.CandidateUnits is null, "raw over-range estimate is not floored into range");

        WorkloadCalibrationReport belowMinimum = Evaluate(Pilot(4_001), WithUnits(12_000), WithUnits(12_000), WithUnits(12_000));
        Equal("failed", belowMinimum.Status, "one QPC millisecond below minimum is rejected");
        True(belowMinimum.CandidateUnits is null, "below-minimum estimate is not clamped");

        WorkloadCalibrationReport oneTickAboveMaximum = Evaluate(new(12_000, 12_000, 999, 10_000, true, true),
            WithUnits(480_000), WithUnits(480_000), WithUnits(480_000));
        Equal("failed", oneTickAboveMaximum.Status, "one QPC tick above maximum rejected");
        True(oneTickAboveMaximum.CandidateUnits is null, "one-tick excess is not clamped");
    }

    private static void PilotStopsOnUnsafeOrIncompleteInput()
    {
        foreach (WorkloadCalibrationRun pilot in new[]
        {
            Pilot(16_000),
            Pilot(3_000) with { StopReason = "temperature" },
            Pilot(3_000) with { Cancelled = true },
            Pilot(3_000) with { WorkersSettled = false },
            Pilot(3_000) with { CleanupConfirmed = false },
            Pilot(3_000) with { UnitsCompleted = 11_999 },
            Pilot(3_000) with { ElapsedQpc = 0 },
            Pilot(3_000) with { QpcFrequency = 0 }
        })
        {
            WorkloadCalibrationReport report = Evaluate(pilot, WithUnits(Candidate), WithUnits(Candidate), WithUnits(Candidate));
            Equal("stopped", report.Status, "pilot stop status");
            True(report.CandidateUnits is null, "stopped pilot has no candidate");
            True(report.Phases.All(phase => phase.Status == "not_started"), "pilot stop precedes phases");
        }
    }

    private static void PhaseStopsOnUnsafeOrIncompleteInput()
    {
        foreach (WorkloadCalibrationRun run in new[]
        {
            Sample(Candidate, 15_001),
            Sample(Candidate, 4_000) with { StopReason = "thermal" },
            Sample(Candidate, 4_000) with { Cancelled = true },
            Sample(Candidate, 4_000) with { WorkersSettled = false },
            Sample(Candidate, 4_000) with { CleanupConfirmed = false },
            Sample(Candidate, 4_000) with { UnitsCompleted = Candidate - 1 },
            Sample(Candidate, 4_000) with { QpcFrequency = 10_000 }
        })
        {
            WorkloadCalibrationReport report = Evaluate(Pilot(3_000), [run, Sample(Candidate, 4_000), Sample(Candidate, 4_000)],
                WithUnits(Candidate), WithUnits(Candidate));
            Equal("stopped", report.Status, "phase stop status");
            True(report.AcceptedUnits is null, "stopped validation cannot accept the candidate");
            Equal("stopped", report.Phases[0].Status, "baseline stop retained");
            Equal(1, report.Phases[0].Runs.Count, "calibration stops after the first failing run");
            Equal("not_started", report.Phases[1].Status, "later phase remains unstarted");
        }
    }

    private static void EnforcesRuntimeAndRepeatabilityBoundaries()
    {
        WorkloadCalibrationReport softLimit = Evaluate(Pilot(3_000),
            [Sample(Candidate, 12_001), Sample(Candidate, 4_000), Sample(Candidate, 4_000)],
            WithUnits(Candidate), WithUnits(Candidate));
        Equal("failed", softLimit.Status, "phase over twelve-second acceptance limit");
        Equal("phase_runtime_over_12_seconds", softLimit.StopReason, "soft limit reason");
        Equal(1, softLimit.Phases[0].Runs.Count, "no following repeat after soft-limit failure");

        WorkloadCalibrationReport hardLimit = Evaluate(Pilot(3_000),
            [Sample(Candidate, 15_001), Sample(Candidate, 4_000), Sample(Candidate, 4_000)],
            WithUnits(Candidate), WithUnits(Candidate));
        Equal("stopped", hardLimit.Status, "runtime beyond hard limit stops");
        Equal("runtime_over_15_seconds", hardLimit.StopReason, "hard limit reason");

        var exactHardLimit = Evaluate(Pilot(3_000), WithUnits(Candidate),
            [Sample(Candidate, 15_000), .. WithUnits(Candidate).Skip(1)], []);
        Equal("phase_runtime_over_12_seconds", exactHardLimit.StopReason, "exactly 15 s fails the soft limit only");
        Equal("not_started", exactHardLimit.Phases[2].Status, "target failure blocks restored work");

        WorkloadCalibrationReport softLimitExact = Evaluate(Pilot(3_000),
            [Sample(Candidate, 12_000), Sample(Candidate, 12_000), Sample(Candidate, 12_000)],
            WithUnits(Candidate), WithUnits(Candidate));
        Equal("completed", softLimitExact.Status, "twelve-second limit is inclusive");

        WorkloadCalibrationReport boundary = Evaluate(Pilot(3_000),
            [Sample(Candidate, 3_800), Sample(Candidate, 4_000), Sample(Candidate, 4_200)],
            WithUnits(Candidate), WithUnits(Candidate));
        Equal("completed", boundary.Status, "ten-percent spread boundary accepted exactly");
        Equal(10d, boundary.Phases[0].SpreadPercent, "spread percentage");

        WorkloadCalibrationReport excessive = Evaluate(Pilot(3_000),
            [Sample(Candidate, 3_799), Sample(Candidate, 4_000), Sample(Candidate, 4_200)],
            WithUnits(Candidate), WithUnits(Candidate));
        Equal("failed", excessive.Status, "spread over ten percent rejected");
        Equal("phase_spread_over_10_percent", excessive.StopReason, "spread failure reason");
        var unstableRestored = Evaluate(Pilot(3_000), WithUnits(Candidate), WithUnits(Candidate),
            [Sample(Candidate, 4_200), Sample(Candidate, 3_799), Sample(Candidate, 4_000)]);
        Equal(4d, unstableRestored.Phases[2].MedianSeconds, "median is independent of collection order");
        Equal("phase_spread_over_10_percent", unstableRestored.StopReason, "last phase can reject the candidate");
        True(unstableRestored.AcceptedUnits is null, "two successful phases cannot validate the workload");
    }

    private static void RequiresThreeEqualCompleteRunsPerPhase()
    {
        WorkloadCalibrationReport missingRun = Evaluate(Pilot(3_000),
            [Sample(Candidate, 4_000), Sample(Candidate, 4_000)], WithUnits(Candidate), WithUnits(Candidate));
        Equal("failed", missingRun.Status, "missing run status");
        Equal("phase_requires_three_runs", missingRun.StopReason, "missing run reason");

        int calls = 0;
        WorkloadCalibrationRun Repeat(int units)
        {
            calls++;
            return Sample(units, 4_000);
        }
        var extraRun = WorkloadCalibration.Evaluate(60, () => Pilot(3_000),
            [Repeat, Repeat, Repeat, Repeat], [], []);
        Equal("failed", extraRun.Status, "extra run rejected");
        Equal("phase_requires_three_runs", extraRun.StopReason, "extra run reason");
        Equal(0, calls, "reject wrong repetition count before running any work in that phase");

        WorkloadCalibrationReport unequalUnits = Evaluate(Pilot(3_000),
            [Sample(Candidate, 4_000), Sample(Candidate, 4_000), Sample(Candidate - 12, 4_000)],
            WithUnits(Candidate), WithUnits(Candidate));
        Equal("stopped", unequalUnits.Status, "unequal units stop status");
        Equal("incomplete_units", unequalUnits.StopReason, "unequal units reason");
        Equal("not_started", unequalUnits.Phases[1].Status, "later target phase not run");
    }

    private static void SafetyMonitoringSpansEveryCalibrationRun()
    {
        var delayed = WorkloadCalibration.Simulate(60, qpc => new(new(70, qpc, qpc + 1), true));
        Equal(Candidate, delayed.AcceptedUnits, "one millisecond reads also succeed at run boundaries");
        var late = WorkloadCalibration.Simulate(60, qpc =>
            new(new(70, qpc, qpc == 50 ? 101 : qpc), true));
        True(late.StopReason!.Contains("100 ms") && late.CandidateUnits is null,
            "read duration counts towards the temperature deadline");

        long lastCheck = -1;
        var hot = WorkloadCalibration.Simulate(60, qpc =>
        {
            lastCheck = qpc;
            return new(new(qpc < 10_000 ? 80 : 90, qpc, qpc), true);
        });
        Equal(20_000L, lastCheck, "high temperature spans repeats and the first power transition");
        True(hot.Status == "stopped" && hot.StopReason!.Contains("10 seconds") && hot.AcceptedUnits is null,
            "sustained heat stops calibration without a usable result");
        Equal(2, hot.Phases[1].Runs.Count, "second target repeat interrupted");
        Equal(980L, hot.Phases[1].Runs[1].ElapsedQpc, "interrupted duration retained");
        True(hot.Phases[1].Runs[1].UnitsCompleted is null && hot.Phases[2].Runs.Count == 0,
            "no fabricated completion or subsequent runs");

        var start = WorkloadCalibration.Simulate(60, qpc => new(new(81, qpc, qpc), true));
        True(start.StopReason!.Contains("80 C") && start.CandidateUnits is null, "hot pilot refused");
        var instant = WorkloadCalibration.Simulate(75, qpc => new(new(qpc == 3_050 ? 95 : 70, qpc, qpc), true));
        True(instant.StopReason!.Contains("95 C") && instant.Phases[0].Runs.Count == 1, "instant stop in baseline");

        var gap = WorkloadCalibration.Simulate(75, qpc => qpc is >= 15_000 and <= 15_100 ? null : new(new(70, qpc, qpc), true));
        True(gap.Status == "stopped" && gap.AcceptedUnits is null && gap.Phases[0].Status == "completed" &&
            gap.Phases[1].Status == "not_started", "a gap across the transition blocks target work");
        var loss = WorkloadCalibration.Simulate(60, qpc => new(new(70, qpc, qpc), qpc != 27_150));
        True(loss.StopReason!.Contains("AC power") && loss.AcceptedUnits is null &&
            loss.Phases[2].Status == "not_started", "loss of AC during the second transition blocks restored work");
    }

    private static void RejectsUnsupportedTarget()
    {
        int samples = 0;
        Throws<ArgumentOutOfRangeException>(() => WorkloadCalibration.Simulate(65, qpc =>
        {
            samples++;
            return new(new(70, qpc, qpc), true);
        }), "unsupported target");
        Equal(0, samples, "reject the target before starting the pilot");
    }

    private static WorkloadCalibrationReport Evaluate(
        WorkloadCalibrationRun pilot,
        IReadOnlyList<WorkloadCalibrationRun> baseline,
        IReadOnlyList<WorkloadCalibrationRun> target,
        IReadOnlyList<WorkloadCalibrationRun> restored)
    {
        static Func<int, WorkloadCalibrationRun>[] Inputs(IReadOnlyList<WorkloadCalibrationRun> runs) =>
            runs.Select<WorkloadCalibrationRun, Func<int, WorkloadCalibrationRun>>(run => _ => run).ToArray();
        return WorkloadCalibration.Evaluate(60, () => pilot, Inputs(baseline), Inputs(target), Inputs(restored));
    }

    private static WorkloadCalibrationRun Pilot(long milliseconds) =>
        new(12_000, 12_000, milliseconds, 1_000, true, true);

    private static IReadOnlyList<WorkloadCalibrationRun> WithUnits(int units, long frequency = 1_000) =>
        [Sample(units, frequency * 39 / 10, frequency), Sample(units, frequency * 4, frequency),
            Sample(units, frequency * 41 / 10, frequency)];

    private static WorkloadCalibrationRun Sample(int units, long elapsedQpc, long frequency = 1_000) =>
        new(units, units, elapsedQpc, frequency, true, true);

    private static void Equal<T>(T expected, T actual, string label)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException($"{label}: expected {expected}, actual {actual}.");
    }

    private static void True(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
    }

    private static void Throws<T>(Action action, string label) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException($"{label}: expected {typeof(T).Name}.");
    }
}
