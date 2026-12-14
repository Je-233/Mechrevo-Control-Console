using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CpuCoreStages;

internal static class TransitionReplayTests
{
    public static void Run()
    {
        var capture = PhasePlanTests.Build();
        var transitions = Transitions(capture);
        PhasePlan.Validate(capture.Control, capture.Phases, transitions);

        var gap = transitions.ToList();
        int request = gap.FindIndex(row => row.Temperature.Qpc == capture.Control.ApplyRequestQpc);
        gap.RemoveAt(request);
        PhasePlan.Validate(capture.Control, capture.Phases, gap);
        gap.RemoveAt(request);
        Reject(capture, gap, "a 150 ms gap across the apply request");

        var powerLoss = transitions.ToArray();
        powerLoss[request] = powerLoss[request] with { OnAc = false };
        Reject(capture, powerLoss, "AC loss during the transition");

        PhasePlan.Validate(capture.Control, capture.Phases, transitions[..^1]);
        Reject(capture, transitions[..^2], "an uncovered session tail");

        var phases = capture.Phases.ToArray();
        var before = phases[0];
        long hotStart = before.EndQpc - 8 * capture.QpcFrequency;
        long threshold = before.EndQpc + 2 * capture.QpcFrequency;
        phases[0] = before with
        {
            Temperatures = before.Temperatures.Select(sample => sample.Qpc >= hotStart
                ? sample with { TemperatureC = 90 } : sample).ToArray(),
            LastC = 90,
            PeakC = 90
        };
        var hotCapture = capture with { Phases = phases };
        var hotTransitions = transitions.Select(row =>
            row.Temperature.Qpc > before.EndQpc && row.Temperature.Qpc < threshold
                ? row with { Temperature = row.Temperature with { TemperatureC = 90 } }
                : row).ToArray();
        PhasePlan.Validate(hotCapture.Control, hotCapture.Phases, hotTransitions);

        // Only the 10-second reading changes; the following sample is already cool.
        int limit = Array.FindIndex(hotTransitions, row => row.Temperature.Qpc == threshold);
        hotTransitions[limit] = new(new(90, threshold, threshold), true);
        Reject(hotCapture, hotTransitions, "exactly 10 seconds at 90 C across the first transition");

        var missingActivity = capture.Phases.ToArray();
        var applied = missingActivity[1];
        missingActivity[1] = applied with { Activity = null };
        Reject(capture with { Phases = missingActivity }, transitions, "a missing activity window");
        missingActivity[1] = applied with { Activity = applied.Activity! with { HasWindow = false } };
        Reject(capture with { Phases = missingActivity }, transitions, "an uncaptured activity window");
    }

    internal static TransitionSample[] Transitions(ThreePhaseCapture capture)
    {
        var samples = new List<TransitionSample>();
        long interval = Math.Max(1, capture.QpcFrequency / 20);
        long next = capture.Control.BeginQpc;
        foreach (var phase in capture.Phases)
        {
            AddGap(next, phase.StartQpc);
            next = phase.EndQpc + interval;
        }
        AddGap(next, capture.Control.EndQpc);
        return samples.ToArray();

        void AddGap(long firstQpc, long endQpc)
        {
            for (long qpc = firstQpc; qpc < endQpc; qpc += interval)
                samples.Add(new(new(44, qpc, qpc), true));
        }
    }

    private static void Reject(ThreePhaseCapture capture, IReadOnlyList<TransitionSample> transitions, string label)
    {
        try
        {
            PhasePlan.Validate(capture.Control, capture.Phases, transitions);
        }
        catch (InvalidDataException)
        {
            return;
        }
        throw new InvalidOperationException($"Transition replay accepted {label}.");
    }
}
