using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using CpuCoreDiagnostic;

namespace CpuCoreStages;

internal static class PhasePlanTests
{
    public static void Run()
    {
        var capture = Build();
        var result = PhasePlan.Compare(PhasePlan.Validate(capture.Control, capture.Phases));
        using (JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(result, JsonSerializerOptions.Web)))
        {
            JsonElement root = document.RootElement;
            Require(root.GetProperty("powerW").GetInt32() == 60, "The 60 W target was not retained.");
            double before = root.GetProperty("phases")[0].GetProperty("ratio").GetDouble();
            double applied = root.GetProperty("phases")[1].GetProperty("ratio").GetDouble();
            double restored = root.GetProperty("phases")[2].GetProperty("ratio").GetDouble();
            Require(Math.Abs(before - 5.125) < 1e-9 && Math.Abs(applied - 4.8125) < 1e-9 &&
                Math.Abs(restored - 5.125) < 1e-9, "The pooled three-phase ratios were not preserved.");
            int[] dropped = root.GetProperty("logicalChanges").EnumerateArray()
                .Where(row => row.GetProperty("dropFromBefore").GetBoolean())
                .Select(row => row.GetProperty("number").GetInt32()).Order().ToArray();
            Require(dropped.SequenceEqual([2, 3]), "The synthetic same-core drop was not localized to processors 2 and 3.");
            Require(root.GetProperty("logicalChanges").EnumerateArray()
                .All(row => !row.GetProperty("stillLowerAfterRestore").GetBoolean()),
                "The recovered processors remained marked as low after restoration.");
            JsonElement cores = root.GetProperty("phases")[1].GetProperty("physicalCores");
            JsonElement lowCore = cores.EnumerateArray().Single(row => row.GetProperty("core").GetInt32() == 1);
            Require(cores.GetArrayLength() == 6 &&
                Math.Abs(lowCore.GetProperty("ratio").GetDouble() - 3.25) < 1e-9 &&
                root.GetProperty("physicalCoreChanges").EnumerateArray().Single(row =>
                    row.GetProperty("core").GetInt32() == 1).GetProperty("dropFromBefore").GetBoolean(),
                "The synthetic physical-core change was not aggregated from its mapped logical processors.");
            Require(root.GetProperty("phases").EnumerateArray().All(phase =>
            {
                JsonElement rows = phase.GetProperty("logicalProcessors");
                return rows.GetArrayLength() == 12 && rows.EnumerateArray().All(row =>
                    row.GetProperty("busyPercent").GetDouble() == 25 &&
                    row.GetProperty("limitPercent").GetDouble() == 100 &&
                    row.GetProperty("limitFlags").GetUInt32() == 0);
            }), "Per-processor activity readings were not carried into each phase.");
            Require(root.GetProperty("missing").EnumerateArray().Count(item => item.GetString()!.EndsWith(":scheduling")) == 3,
                "Missing scheduling attribution was not stated for all phases.");
        }
        var seventyFive = Build(75);
        ThreePhaseCapture validatedSeventyFive = PhasePlan.Validate(seventyFive.Control, seventyFive.Phases);
        Require(validatedSeventyFive.PowerW == 75, "A valid 75 W three-phase capture was rejected.");
        using (JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(
            PhasePlan.Compare(validatedSeventyFive), JsonSerializerOptions.Web)))
            Require(document.RootElement.GetProperty("powerW").GetInt32() == 75,
                "The 75 W target was not retained in the comparison.");
        Reject(Build(65), "unsupported applied power");
        var withinPhaseCounterReset = capture.Phases.ToArray();
        withinPhaseCounterReset[0] = withinPhaseCounterReset[0] with
        {
            Last = withinPhaseCounterReset[0].Last.Select(row => row.Number == 0
                ? row with { Aperf = withinPhaseCounterReset[0].First.Single(first => first.Number == 0).Aperf - 1 }
                : row).ToArray()
        };
        Reject(capture with { Phases = withinPhaseCounterReset }, "counter rollback within phase");
        var overlapping = capture.Phases.ToArray();
        var sweep = overlapping[0].Last.ToArray();
        sweep[1] = sweep[1] with { AperfStartQpc = sweep[0].MperfEndQpc - 1 };
        overlapping[0] = overlapping[0] with { Last = sweep };
        Reject(capture with { Phases = overlapping }, "overlapping processor calls in a serial sweep");
        var window = capture.Phases[0].Activity!;
        var validReading = window.Readings[0];
        foreach (var contradictory in new[]
        {
            validReading with { BusyError = 0xC0000BC6 }, validReading with { LimitError = 0xC0000BC6 },
            validReading with { FlagsError = 0xC0000BC6 }
        })
        {
            var phases = capture.Phases.ToArray();
            phases[0] = phases[0] with { Activity = window with { Readings = [contradictory, .. window.Readings.Skip(1)] } };
            Reject(capture with { Phases = phases }, "processor activity with a value and an error");
        }
        var badActivity = capture.Phases.ToArray();
        badActivity[0] = badActivity[0] with
        {
            Activity = badActivity[0].Activity! with
            {
                End = badActivity[0].Activity!.End with { StartQpc = badActivity[0].EndQpc - 1 }
            }
        };
        Reject(capture with { Phases = badActivity }, "activity overlap");
        var missingActivity = capture.Phases.ToArray();
        ProcessorActivityWindow activity = missingActivity[1].Activity!;
        ProcessorActivityReading[] readings = activity.Readings.Select(reading => reading.Binding.Number == 8
            ? reading with { BusyPercent = null, BusyError = 0xC0000BC6 }
            : reading).ToArray();
        missingActivity[1] = missingActivity[1] with { Activity = activity with { Readings = readings } };
        using (JsonDocument missing = JsonDocument.Parse(JsonSerializer.Serialize(
            PhasePlan.Compare(PhasePlan.Validate(capture.Control, missingActivity)), JsonSerializerOptions.Web)))
        {
            JsonElement row = missing.RootElement.GetProperty("phases")[1].GetProperty("logicalProcessors")
                .EnumerateArray().Single(item => item.GetProperty("number").GetInt32() == 8);
            Require(row.GetProperty("busyPercent").ValueKind == JsonValueKind.Null &&
                row.GetProperty("busyError").GetUInt32() == 0xC0000BC6 &&
                missing.RootElement.GetProperty("missing").EnumerateArray()
                    .Any(item => item.GetString() == "applied:busyPercent"),
                "Missing activity data was converted to a value or omitted from the missing list.");
        }
        Reject(capture with { Phases = capture.Phases.Skip(1).ToArray() }, "phase order");
        Reject(capture with { Control = capture.Control with { RestoredW = 60 } }, "restore power");
        Reject(Build(65), "unsupported applied power");
        var bad = capture.Phases.ToArray();
        bad[1] = bad[1] with { WorkHash = "different" };
        Reject(capture with { Phases = bad }, "mixed workload");
        bad = capture.Phases.ToArray();
        bad[1] = bad[1] with { Topology = bad[1].Topology.Select(cpu => cpu.Number is 2 or 3
            ? cpu with { Core = 2 } : cpu.Number is 4 or 5 ? cpu with { Core = 1 } : cpu).ToArray() };
        Reject(capture with { Phases = bad }, "phase topology changed");
        bad = capture.Phases.ToArray();
        bad[1] = bad[1] with { Temperatures = [bad[1].Temperatures[0], bad[1].Temperatures[1] with { TemperatureC = 45 }] };
        Reject(capture with { Phases = bad }, "temperature summary disagrees with raw readings");
        bad = capture.Phases.ToArray();
        var instant = bad[1].Temperatures.ToArray();
        instant[10] = instant[10] with { TemperatureC = 95 };
        bad[1] = bad[1] with { Temperatures = instant };
        Reject(capture with { Phases = bad }, "raw instant-temperature threshold");
        bad = capture.Phases.ToArray();
        bad[1] = bad[1] with { MaxCheckIntervalMs = -1 };
        Reject(capture with { Phases = bad }, "negative temperature interval summary");
        bad = capture.Phases.ToArray();
        bad[1] = bad[1] with { Temperatures = [bad[1].Temperatures[0],
            new(44, bad[1].Temperatures[0].Qpc + 101, bad[1].Temperatures[0].Qpc + 101)] };
        Reject(capture with { Phases = bad }, "raw check interval over 100 ms");
        bad = capture.Phases.ToArray();
        bad[1] = bad[1] with
        {
            LastC = 90,
            PeakC = 90,
            Temperatures = bad[1].Temperatures.Select(item => item.Qpc >= bad[1].StartQpc + 1_000
                ? item with { TemperatureC = 90 } : item).ToArray()
        };
        Reject(capture with { Phases = bad }, "sustained temperature stop threshold");
        bad = capture.Phases.ToArray();
        bad[2] = bad[2] with { First = bad[2].First.Select(row => row with { Aperf = 1 }).ToArray() };
        Reject(capture with { Phases = bad }, "counter rollback");
    }

    internal static ThreePhaseCapture Build(int appliedW = 60)
    {
        const string session = "11111111-1111-4111-8111-111111111111";
        var topology = Enumerable.Range(0, 12).Select(i => new CoreBinding(0, i, i / 2)).ToArray();
        var control = new ControlCapture(session, 80, appliedW, 80, 10, 15_000, 16_000, 30_000, 31_000, 50_000, true, true, true);
        var phases = new[]
        {
            Phase(session, "before", 80, topology, 100, 14_000, 5_000_000_000UL),
            Phase(session, "applied", appliedW, topology, 17_000, 29_000, 11_000_000_000UL, true),
            Phase(session, "restored", 80, topology, 32_000, 45_000, 17_000_000_000UL)
        };
        return new(session, appliedW, 1_000, control, phases);
    }

    private static PhaseCapture Phase(string session, string name, int power, IReadOnlyList<CoreBinding> topology,
        long start, long end, ulong baseAperf, bool lower = false)
    {
        var first = new List<CycleSample>();
        var last = new List<CycleSample>();
        for (int i = 0; i < topology.Count; i++)
        {
            CoreBinding cpu = topology[i];
            ulong mperf = name switch { "before" => 1_000_000_000UL, "applied" => 3_000_000_000UL, _ => 5_000_000_000UL };
            ulong delta = lower && i is 2 or 3 ? 3_250_000_000UL : 5_125_000_000UL;
            long left = start - 5 - (topology.Count - i) * 4;
            long right = end + 1 + i * 4;
            first.Add(new((ushort)cpu.Group, (byte)cpu.Number, baseAperf + (ulong)i, mperf + (ulong)i,
                left, left + 1, left + 2, left + 3));
            last.Add(new((ushort)cpu.Group, (byte)cpu.Number, baseAperf + delta + (ulong)i, mperf + 1_000_000_000UL + (ulong)i,
                right, right + 1, right + 2, right + 3));
        }
        var readings = topology.Select(cpu => new ProcessorActivityReading(cpu, 25, 100, 0, null, null, null)).ToArray();
        var activity = new ProcessorActivityWindow(
            new(start - 5, start - 4, start - 5, null),
            new(end, end + 1, end + 1, null), true, readings);
        var temperatures = new List<TemperatureObservation>();
        for (long qpc = start; qpc < end; qpc += 50)
            temperatures.Add(new(temperatures.Count == 0 ? 42 : 44, qpc, qpc));
        if (temperatures[^1].Qpc != end) temperatures.Add(new(44, end, end));
        return new(session, power, name, "synthetic-work-v1", 120, 120, 12, 42, 44, 44, true,
            start, end, 1_000, topology, first, last, activity,
            temperatures, 50, "synthetic");
    }

    private static void Reject(ThreePhaseCapture capture, string label)
    {
        try { PhasePlan.Validate(capture.Control, capture.Phases); }
        catch (Exception error) when (error is ArgumentException or InvalidDataException or InvalidOperationException) { return; }
        throw new InvalidOperationException($"Accepted invalid {label} capture.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
