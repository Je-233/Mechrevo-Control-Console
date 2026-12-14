using System.Text.Json;

namespace CpuCoreStages;

internal static class Program
{
    public static int Main(string[] args)
    {
        if (args is ["--self-test"])
        {
            PhasePlanTests.Run();
            Console.WriteLine("PASS PhasePlan");
            ThreePhaseFlowTests.Run();
            Console.WriteLine("PASS ThreePhaseFlow");
            ContinuousSafetyTests.Run();
            Console.WriteLine("PASS ContinuousSafety");
            TransitionReplayTests.Run();
            Console.WriteLine("PASS TransitionReplay");
            PhaseEvidenceProtocolTests.Run();
            Console.WriteLine("PASS PhaseEvidenceProtocol");
            StageSensorsTests.Run();
            Console.WriteLine("PASS StageSensors");
            GuardedWorkTests.Run();
            Console.WriteLine("PASS GuardedWork");
            WorkloadCalibrationTests.Run();
            Console.WriteLine("PASS WorkloadCalibration");
            CalibrationFlowTests.Run();
            Console.WriteLine("PASS CalibrationFlow");
            return 0;
        }
        if (args is ["--simulate"])
        {
            var capture = PhasePlanTests.Build();
            var validated = PhasePlan.Validate(capture.Control, capture.Phases);
            Console.WriteLine(JsonSerializer.Serialize(PhasePlan.Compare(validated), JsonSerializerOptions.Web));
            return 0;
        }
        if (args is ["--simulate-evidence"] or ["--simulate-evidence", "60" or "75"])
        {
            int target = args is [_, "75"] ? 75 : 60;
            Console.OpenStandardOutput().Write(PhaseEvidenceJson.Bytes(PhaseEvidenceProtocolTests.Example(target).Evidence));
            return 0;
        }
        if (args is ["--simulate-calibration"] or ["--simulate-calibration", "60" or "75"])
        {
            int target = args is [_, "75"] ? 75 : 60;
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                source = "simulation",
                formalEligible = false,
                hardwareVerified = false,
                calibration = WorkloadCalibration.Simulate(target)
            }, JsonSerializerOptions.Web));
            return 0;
        }
        if (args is ["--simulate-calibration-flow", "60" or "75", var scenario])
        {
            try
            {
                var result = CalibrationFlow.Simulate(args[1] == "75" ? 75 : 60, scenario);
                Console.OpenStandardOutput().Write(PhaseEvidenceJson.Bytes(new
                {
                    source = "simulation", formalEligible = false, hardwareVerified = false, recoveryConfirmed = false,
                    scenario, result.Calibration, result.Flow, result.TransitionError, result.SafetyStop
                }));
                return 0;
            }
            catch (ArgumentOutOfRangeException error) when (error.ParamName == nameof(scenario))
            {
                Console.Error.WriteLine("Unknown calibration scenario. See the offline tool README for supported cases.");
                return 2;
            }
        }
        if (args is ["--replay-simulation", "60" or "75"])
        {
            try
            {
                var expected = PhaseEvidenceProtocolTests.Binding(args[1] == "75" ? 75 : 60);
                var result = PhaseEvidenceJson.Replay(Console.OpenStandardInput(), expected);
                var last = result.Evidence.Phases[^1].Result;
                Console.OpenStandardOutput().Write(PhaseEvidenceJson.Bytes(new
                {
                    source = "simulation", formalEligible = false, hardwareVerified = false, recoveryConfirmed = false,
                    result.Flow, last.Sequence, last.PhaseId, last.WorkerStarted, last.StopReason, last.Errors,
                    comparison = result.Capture is null ? null : PhasePlan.Compare(result.Capture)
                }));
                return 0;
            }
            catch (Exception error) when (error is InvalidDataException or JsonException or InvalidOperationException
                or ArgumentException or OverflowException)
            {
                Console.Error.WriteLine($"Rejected simulation: {error.Message}");
                return 1;
            }
        }
        Console.WriteLine("Offline only: --self-test | --simulate | --simulate-evidence [60|75] | --simulate-calibration [60|75] | --simulate-calibration-flow 60|75 scenario | --replay-simulation 60|75");
        return args.Length == 0 ? 0 : 2;
    }
}
