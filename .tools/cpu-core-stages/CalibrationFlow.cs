using Power = CpuCoreStages.SimulatedPowerObservation;
using Stop = CpuCoreStages.SimulatedStopReason;

namespace CpuCoreStages;

internal sealed record CalibrationSafetyStop(long AtMs, int? TemperatureC, bool? OnAc, string Reason);

internal sealed record CalibrationFlowResult(
    WorkloadCalibrationReport Calibration, ThreePhaseFlowResult Flow, string? TransitionError,
    CalibrationSafetyStop? SafetyStop = null);

internal static class CalibrationFlow
{
    internal static ThreePhaseScenario DefaultScenario(int targetPowerW)
    {
        if (targetPowerW is not (60 or 75))
            throw new ArgumentOutOfRangeException(nameof(targetPowerW));

        var idle = new SimulatedWorkResult(false, false, false, false);
        return new(targetPowerW, true, idle, true, Power.Target, idle, Power.Target, Power.Original, idle)
        {
            NoAppliedWorkConfirmed = true
        };
    }

    internal static CalibrationFlowResult Simulate(int targetPowerW, string scenario,
        Func<long, TransitionSample?>? sampleAt = null)
    {
        var normal = DefaultScenario(targetPowerW);
        var control = scenario switch
        {
            "success" or "start-hot" or "baseline-failed" or "target-failed" or "target-cancelled" or
            "target-hot" or "target-slow" or "target-unstable" or "workers-unsettled" or "cleanup-missing" or
            "hot-workers-unsettled" or "hot-cleanup-missing" or "apply-gap" or "restore-hot" or "restored-failed" => normal,
            "preflight-failed" => normal with { PreflightPassed = false },
            "before-apply-cancelled" => normal with { StopBeforeApply = Stop.Cancellation },
            "apply-unknown" => normal with { AfterApply = Power.Unknown },
            "before-target-cancelled" or "idle-unknown" => normal with
            {
                StopBeforeAppliedWork = Stop.Cancellation,
                NoAppliedWorkConfirmed = scenario != "idle-unknown"
            },
            "restore-conflict" => normal with { BeforeRestore = Power.Conflict },
            "restore-unknown" => normal with { BeforeRestore = Power.Unknown },
            "restore-original" => normal with { BeforeRestore = Power.Original },
            "readback-unknown" or "restore-hot-unknown" => normal with { AfterRestore = Power.Unknown },
            "response-lost" => normal with { RestoreResponseLost = true },
            "restore-cancelled" => normal with { StopBeforeRestoredWork = Stop.Cancellation },
            "close-failed" => normal with { SensorsClosed = false },
            "evidence-failed" => normal with { FinalEvidenceWritten = false },
            "history-failed" => normal with { HistoryReviewPassed = false },
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };

        const long frequency = 1_000;
        var safety = new ContinuousSafety(frequency);
        long now = 0;
        long nextCheck = 0;
        long decision = 0;
        CalibrationSafetyStop? safetyStop = null;

        TransitionSample? Reading(long qpc)
        {
            if (sampleAt is not null) return sampleAt(qpc);
            if (scenario == "apply-gap" && qpc is >= 15_000 and <= 15_100) return null;
            int temperature = scenario switch
            {
                "start-hot" => 81,
                "target-hot" or "hot-workers-unsettled" or "hot-cleanup-missing" when qpc >= 10_000 => 90,
                "restore-hot" or "restore-hot-unknown" when qpc >= 17_150 => 90,
                _ => 70
            };
            return new(new(temperature, qpc, qpc), true);
        }

        string? MonitorUntil(long end)
        {
            // A safety stop blocks further sampling, not the independent recovery decision.
            if (safetyStop is not null) return null;
            TransitionSample? sample = null;
            try
            {
                for (; nextCheck <= end; nextCheck += 50)
                {
                    sample = Reading(nextCheck);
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
                return null;
            }
            catch (InvalidDataException error)
            {
                safetyStop = new(Math.Max(Math.Min(nextCheck, end), decision), sample?.Temperature.TemperatureC,
                    sample?.OnAc, error.Message);
                return error.Message;
            }
        }

        WorkloadCalibrationRun Sample(int count, long duration)
        {
            long start = now;
            var error = MonitorUntil(start + duration);
            return error is null
                ? new(count, count, duration, frequency, true, true)
                : new(count, null, Math.Min(duration, safetyStop!.AtMs - start), frequency, true, true, StopReason: error);
        }

        WorkloadCalibrationRun TargetRepeat(int units)
        {
            var run = Sample(units, scenario switch
            {
                "target-slow" => 12_001,
                "target-unstable" => 4_500,
                "target-cancelled" => 1_000,
                _ => 4_000
            });
            // A thermal stop says nothing about whether the workers exited or cleanup succeeded.
            return scenario switch
            {
                "target-failed" when run.StopReason is null => run with { UnitsCompleted = units - 1 },
                "target-cancelled" when run.StopReason is null => run with { Cancelled = true, UnitsCompleted = null },
                "workers-unsettled" or "hot-workers-unsettled" =>
                    run with { WorkersSettled = false, CleanupConfirmed = false, UnitsCompleted = null },
                "cleanup-missing" or "hot-cleanup-missing" => run with { CleanupConfirmed = false },
                _ => run
            };
        }

        var result = WorkloadCalibration.EvaluateControlled(control, () => Sample(12_000, 3_000),
            [u => Sample(u, 3_900), u => Sample(u, scenario == "baseline-failed" ? 12_001 : 4_000), u => Sample(u, 4_100)],
            [u => Sample(u, 3_920), TargetRepeat, u => Sample(u, 4_080)],
            [u => Sample(u, 3_960), u => Sample(u, scenario == "restored-failed" ? 12_001 : 4_000), u => Sample(u, 4_040)],
            index => MonitorUntil(index == 0 ? 0 : now + 100));
        return result with { SafetyStop = safetyStop };
    }
}
