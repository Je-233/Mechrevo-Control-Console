using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CpuCoreDiagnostic;

namespace CpuCoreStages;

internal sealed record PhaseCapture(
    string SessionId,
    int PowerW,
    string Name,
    string WorkHash,
    int Units,
    int UnitsCompleted,
    int Threads,
    int? FirstC,
    int? LastC,
    int? PeakC,
    bool OnAc,
    long StartQpc,
    long EndQpc,
    long QpcFrequency,
    IReadOnlyList<CoreBinding> Topology,
    IReadOnlyList<CycleSample> First,
    IReadOnlyList<CycleSample> Last,
    ProcessorActivityWindow? Activity,
    IReadOnlyList<TemperatureObservation> Temperatures,
    double? MaxCheckIntervalMs,
    string? Policy);

internal sealed record ControlCapture(
    string SessionId,
    int BaselineW,
    int AppliedW,
    int RestoredW,
    long BeginQpc,
    long? ApplyRequestQpc,
    long? ApplyObservedQpc,
    long? RestoreRequestQpc,
    long? RestoreObservedQpc,
    long EndQpc,
    bool ApplyConfirmed,
    bool RestoreConfirmed,
    bool CleanupConfirmed);

internal sealed record ThreePhaseCapture(
    string SessionId,
    int PowerW,
    long QpcFrequency,
    ControlCapture Control,
    IReadOnlyList<PhaseCapture> Phases);

internal static class PhasePlan
{
    private const double VisibleDifference = 1.0;
    private const double TemperatureSummaryToleranceMs = 0.001;
    private const int MaximumStartingCelsius = 80;
    private const int InstantCelsius = 95;
    private static readonly TimeSpan MaximumCheckInterval = TimeSpan.FromMilliseconds(100);

    public static ThreePhaseCapture Validate(ControlCapture control, IReadOnlyList<PhaseCapture> phases,
        IReadOnlyList<TransitionSample>? transitions = null)
    {
        if (string.IsNullOrWhiteSpace(control.SessionId) || !Guid.TryParseExact(control.SessionId, "D", out Guid session) || session == Guid.Empty)
            throw new ArgumentException("A valid control session identifier is required.", nameof(control));
        if (phases.Count != 3 || phases[0].Name != "before" || phases[1].Name != "applied" || phases[2].Name != "restored")
            throw new ArgumentException("The phase order must be before, applied, restored.", nameof(phases));
        if (control.BaselineW != 80 || control.AppliedW is not (60 or 75) || control.RestoredW != 80 || !control.ApplyConfirmed ||
            !control.RestoreConfirmed || !control.CleanupConfirmed)
            throw new InvalidOperationException("The supported 80 -> 60/75 -> 80 control flow and cleanup were not confirmed.");

        if (control.ApplyRequestQpc is not long applyRequest || control.ApplyObservedQpc is not long applyObserved ||
            control.RestoreRequestQpc is not long restoreRequest || control.RestoreObservedQpc is not long restoreObserved ||
            control.BeginQpc < 0 || control.BeginQpc >= applyRequest || applyRequest >= applyObserved ||
            applyObserved >= restoreRequest || restoreRequest >= restoreObserved || restoreObserved >= control.EndQpc)
            throw new InvalidDataException("Control QPC boundaries are invalid.");

        var ranges = new[]
        {
            (Name: "before", Start: control.BeginQpc, End: applyRequest),
            (Name: "applied", Start: applyObserved, End: restoreRequest),
            (Name: "restored", Start: restoreObserved, End: control.EndQpc)
        };
        long frequency = phases[0].QpcFrequency;
        if (frequency <= 0) throw new InvalidDataException("QPC frequency must be positive.");

        CoreBinding[] topology = Normalize(phases[0].Topology);
        var safety = transitions is null ? null : new ContinuousSafety(frequency);
        if (transitions is not null && (transitions.Any(row => row?.Temperature is null) ||
            Math.Min(transitions.FirstOrDefault()?.Temperature.Qpc ?? long.MaxValue,
                phases[0].Temperatures?.FirstOrDefault()?.Qpc ?? long.MaxValue) != control.BeginQpc))
            throw new InvalidDataException("The safety record must start at the beginning of the control session.");
        int next = 0;
        long boundary = control.BeginQpc;
        void ObserveGap(long until)
        {
            while (next < transitions!.Count && transitions[next].Temperature.Qpc < until)
            {
                var observation = transitions[next++];
                if (observation.Temperature.Qpc < boundary || observation.Temperature.DecisionQpc > until)
                    throw new InvalidDataException("A transition observation overlaps a workload or lies outside the run.");
                safety!.Observe(observation.Temperature, observation.OnAc);
            }
        }
        string workHash = phases[0].WorkHash;
        int units = phases[0].Units;
        int threads = phases[0].Threads;
        var results = new List<PhaseCapture>(3);
        var previousCounts = new Dictionary<(int Group, int Number), (ulong APerf, ulong MPerf)>();

        for (int index = 0; index < phases.Count; index++)
        {
            PhaseCapture phase = phases[index];
            var range = ranges[index];
            CoreBinding[] phaseTopology = index == 0 ? topology : Normalize(phase.Topology);
            if (phase.SessionId != session.ToString("D") || phase.PowerW != (index == 1 ? control.AppliedW : 80) ||
                phase.Name != range.Name || phase.QpcFrequency != frequency)
                throw new InvalidDataException("A phase has a different session, power state, name or clock.");
            if (!phaseTopology.SequenceEqual(topology))
                throw new InvalidDataException("A processor's physical-core mapping changed between phases.");
            if (!string.Equals(phase.WorkHash, workHash, StringComparison.OrdinalIgnoreCase) || phase.Units != units || phase.Threads != threads || phase.UnitsCompleted != units ||
                phase.Threads != 12 || phase.Units <= 0 || phase.Units % phase.Threads != 0)
                throw new InvalidDataException("A phase did not complete the identical 12-thread workload.");
            if (phase.StartQpc < range.Start || phase.EndQpc > range.End || phase.StartQpc >= phase.EndQpc)
                throw new InvalidDataException("A phase workload crosses a control transition.");
            if (safety is not null && phase.EndQpc - phase.StartQpc > (Int128)frequency * 15)
                throw new InvalidDataException("The phase exceeded the 15-second limit.");
            if (phase.OnAc != true || phase.FirstC is not int firstC || phase.LastC is not int lastC || phase.PeakC is not int peakC ||
                phase.MaxCheckIntervalMs is not double maxInterval ||
                firstC > MaximumStartingCelsius || lastC >= InstantCelsius || peakC >= InstantCelsius ||
                !double.IsFinite(maxInterval) || maxInterval > MaximumCheckInterval.TotalMilliseconds)
                throw new InvalidDataException("A phase is missing safe, complete temperature or AC evidence.");
            if (safety is not null) ObserveGap(phase.StartQpc);
            ValidateTemperatures(phase, frequency, firstC, lastC, peakC, maxInterval, safety ?? new ContinuousSafety(frequency));
            boundary = phase.EndQpc;

            var start = Samples(phase.First, phaseTopology, range.Start, phase.StartQpc, previousCounts, updatePrevious: false);
            var end = Samples(phase.Last, phaseTopology, phase.EndQpc, range.End, previousCounts, updatePrevious: true);
            for (int cpu = 0; cpu < start.Length; cpu++)
            {
                CounterDelta(start[cpu].Aperf, end[cpu].Aperf);
                CounterDelta(start[cpu].Mperf, end[cpu].Mperf);
            }
            ValidateActivity(phase.Activity, phaseTopology, start, end, phase.StartQpc, phase.EndQpc, requireWindow: safety is not null);
            results.Add(phase with { Topology = phaseTopology, First = start, Last = end });
        }

        if (safety is not null)
        {
            ObserveGap(control.EndQpc);
            if (next != transitions!.Count)
                throw new InvalidDataException("A transition sample lies beyond the control session.");
            safety.CoverThrough(control.EndQpc);
        }
        return new(session.ToString("D"), control.AppliedW, frequency, control, results);
    }

    public static object Compare(ThreePhaseCapture capture)
    {
        PhaseCapture before = capture.Phases[0], applied = capture.Phases[1], restored = capture.Phases[2];
        var changes = new List<object>(12);
        var coreChanges = new List<object>(6);
        var phaseRows = new List<object>(3);
        var missing = new List<string>();
        foreach (PhaseCapture phase in capture.Phases)
        {
            Dictionary<(int Group, int Number), CycleSample> left = SampleMap(phase.First);
            Dictionary<(int Group, int Number), CycleSample> right = SampleMap(phase.Last);
            var activity = phase.Activity is null
                ? new Dictionary<(int Group, int Number), ProcessorActivityReading>()
                : phase.Activity.Readings.ToDictionary(row => (row.Binding.Group, row.Binding.Number));
            var logical = new List<object>(12);
            var ratios = new List<double>(12);
            var cores = CoreMetrics(phase);
            if (phase.Activity?.HasWindow != true) missing.Add(phase.Name + ":activityWindow");
            if (string.IsNullOrWhiteSpace(phase.Policy)) missing.Add(phase.Name + ":policy");
            missing.Add(phase.Name + ":scheduling");
            foreach (CoreBinding cpu in phase.Topology)
            {
                var key = (cpu.Group, cpu.Number);
                ulong ap = CounterDelta(left[key].Aperf, right[key].Aperf);
                ulong mp = CounterDelta(left[key].Mperf, right[key].Mperf);
                double ratio = (double)ap / mp;
                ratios.Add(ratio);
                activity.TryGetValue(key, out ProcessorActivityReading? reading);
                if (reading?.BusyPercent is null) missing.Add(phase.Name + ":busyPercent");
                if (reading?.LimitPercent is null) missing.Add(phase.Name + ":limitPercent");
                if (reading?.LimitFlags is null) missing.Add(phase.Name + ":limitFlags");
                logical.Add(new { cpu.Group, cpu.Number, cpu.Core, APerfDelta = ap, MPerfDelta = mp, ratio,
                    busyPercent = reading?.BusyPercent, limitPercent = reading?.LimitPercent,
                    limitFlags = reading?.LimitFlags, busyError = reading?.BusyError,
                    limitError = reading?.LimitError, flagsError = reading?.FlagsError });
            }
            phaseRows.Add(new { phase.Name, phase.PowerW, phase.StartQpc, phase.EndQpc, Ratio = Weighted(phase),
                Spread = ratios.Max() - ratios.Min(), activityWindow = phase.Activity?.HasWindow == true,
                LogicalProcessors = logical, physicalCores = cores.OrderBy(pair => pair.Key).Select(pair =>
                    new { core = pair.Key, logicalProcessorCount = pair.Value.LogicalProcessors,
                        APerfDelta = pair.Value.APerfDelta, MPerfDelta = pair.Value.MPerfDelta, ratio = pair.Value.Ratio }) });
        }

        var ratiosBefore = Ratios(before);
        var ratiosApplied = Ratios(applied);
        var ratiosRestored = Ratios(restored);
        foreach (CoreBinding cpu in capture.Phases[0].Topology)
        {
            var key = (cpu.Group, cpu.Number);
            double a = ratiosBefore[key], b = ratiosApplied[key], c = ratiosRestored[key];
            bool dropped = a - b >= VisibleDifference;
            changes.Add(new { cpu.Group, cpu.Number, cpu.Core, appliedMinusBefore = b - a,
                restoredMinusBefore = c - a, dropFromBefore = dropped,
                stillLowerAfterRestore = dropped && a - c >= VisibleDifference });
        }
        var coresBefore = CoreMetrics(before);
        var coresApplied = CoreMetrics(applied);
        var coresRestored = CoreMetrics(restored);
        foreach (int core in coresBefore.Keys.Order())
        {
            double a = coresBefore[core].Ratio, b = coresApplied[core].Ratio, c = coresRestored[core].Ratio;
            bool dropped = a - b >= VisibleDifference;
            coreChanges.Add(new { core, appliedMinusBefore = b - a, restoredMinusBefore = c - a,
                dropFromBefore = dropped, stillLowerAfterRestore = dropped && a - c >= VisibleDifference });
        }

        return new { schema = "cpu-core-stages-result-v1", capture.SessionId, capture.PowerW, capture.QpcFrequency,
            phases = phaseRows, logicalChanges = changes, physicalCoreChanges = coreChanges,
            missing = missing.Distinct().ToArray(), descriptionGap = VisibleDifference,
            formalEligible = false, hardwareCause = (string?)null, exactScorePowerW = (double?)null };
    }

    private static void ValidateTemperatures(PhaseCapture phase, long frequency, int firstC, int lastC, int peakC,
        double reportedMaximumIntervalMs, ContinuousSafety safety)
    {
        var samples = phase.Temperatures;
        if (samples is null || samples.Count < 2 || samples.Any(item => item is null) ||
            samples[0].Qpc < phase.StartQpc || samples[0].DecisionQpc - phase.StartQpc > frequency / 10 ||
            samples[^1].DecisionQpc > phase.EndQpc)
            throw new InvalidDataException("Temperature samples do not cover the work interval.");

        double maximum = 0;
        for (int i = 0; i < samples.Count; i++)
        {
            var sample = samples[i];
            safety.Observe(sample, phase.OnAc);
            if (i > 0)
                maximum = Math.Max(maximum, (sample.DecisionQpc - samples[i - 1].Qpc) * 1000.0 / frequency);
        }
        safety.CoverThrough(phase.EndQpc);
        if (samples[0].TemperatureC != firstC || samples[^1].TemperatureC != lastC ||
            samples.Max(item => item.TemperatureC) != peakC || reportedMaximumIntervalMs <= 0 ||
            Math.Abs(maximum - reportedMaximumIntervalMs) > TemperatureSummaryToleranceMs)
            throw new InvalidDataException("Temperature summaries do not match the raw samples.");
    }

    private static void ValidateActivity(ProcessorActivityWindow? activity, IReadOnlyList<CoreBinding> topology,
        IReadOnlyList<CycleSample> first, IReadOnlyList<CycleSample> last, long workStart, long workEnd,
        bool requireWindow = false)
    {
        if (activity is null)
        {
            if (requireWindow) throw new InvalidDataException("The completed phase has no processor-activity window.");
            return;
        }
        var readings = new Dictionary<(int Group, int Number), ProcessorActivityReading>();
        foreach (ProcessorActivityReading reading in activity.Readings)
        {
            if (reading?.Binding is null) throw new InvalidDataException("Missing activity processor identity.");
            var key = (reading.Binding.Group, reading.Binding.Number);
            if (!readings.TryAdd(key, reading) || !topology.Contains(reading.Binding))
                throw new InvalidDataException("A processor activity reading is duplicated or mismatched.");
            if ((reading.BusyPercent.HasValue && reading.BusyError.HasValue) ||
                (reading.LimitPercent.HasValue && reading.LimitError.HasValue) ||
                (reading.LimitFlags.HasValue && reading.FlagsError.HasValue))
                throw new InvalidDataException("A failed processor counter cannot also supply a value.");
            if (reading.BusyPercent is double busy && (!double.IsFinite(busy) || busy is < 0 or > 100) ||
                reading.LimitPercent is double limit && (!double.IsFinite(limit) || limit < 0))
                throw new InvalidDataException("A processor activity reading is outside its valid range.");
        }
        if (readings.Count != topology.Count || topology.Any(cpu => !readings.ContainsKey((cpu.Group, cpu.Number))))
            throw new InvalidDataException("A processor activity window is missing or repeats a logical processor.");
        if (!activity.HasWindow)
        {
            if (requireWindow) throw new InvalidDataException("The completed phase activity window was not captured.");
            return;
        }

        ProcessorActivityBoundary? start = activity.Start;
        ProcessorActivityBoundary end = activity.End;
        if (start is null || start.QueryError is not null || end.QueryError is not null ||
            start.FileTime is not long startFileTime || startFileTime <= 0 ||
            end.FileTime is not long endFileTime || endFileTime <= startFileTime ||
            start.StartQpc < first.Max(row => row.MperfEndQpc) || start.StartQpc > start.EndQpc ||
            start.EndQpc > workStart || workEnd > end.StartQpc || end.StartQpc > end.EndQpc ||
            end.EndQpc > last.Min(row => row.AperfStartQpc) || start.EndQpc >= end.StartQpc)
            throw new InvalidDataException("The processor activity window is outside the phase or crosses a counter sweep.");
    }

    private static double Weighted(PhaseCapture phase)
    {
        Dictionary<(int Group, int Number), CycleSample> left = SampleMap(phase.First), right = SampleMap(phase.Last);
        ulong aperf = 0, mperf = 0;
        foreach (CoreBinding cpu in phase.Topology)
        {
            var key = (cpu.Group, cpu.Number);
            aperf = checked(aperf + CounterDelta(left[key].Aperf, right[key].Aperf));
            mperf = checked(mperf + CounterDelta(left[key].Mperf, right[key].Mperf));
        }
        return (double)aperf / mperf;
    }

    private static Dictionary<int, (ulong APerfDelta, ulong MPerfDelta, double Ratio, int LogicalProcessors)> CoreMetrics(
        PhaseCapture phase)
    {
        Dictionary<(int Group, int Number), CycleSample> left = SampleMap(phase.First), right = SampleMap(phase.Last);
        return phase.Topology.GroupBy(cpu => cpu.Core).ToDictionary(group => group.Key, group =>
        {
            ulong aperf = 0, mperf = 0;
            int count = 0;
            foreach (CoreBinding cpu in group)
            {
                var key = (cpu.Group, cpu.Number);
                aperf = checked(aperf + CounterDelta(left[key].Aperf, right[key].Aperf));
                mperf = checked(mperf + CounterDelta(left[key].Mperf, right[key].Mperf));
                count++;
            }
            return (aperf, mperf, (double)aperf / mperf, count);
        });
    }

    private static Dictionary<(int Group, int Number), double> Ratios(PhaseCapture phase)
    {
        Dictionary<(int Group, int Number), CycleSample> left = SampleMap(phase.First), right = SampleMap(phase.Last);
        return phase.Topology.ToDictionary(cpu => (cpu.Group, cpu.Number), cpu =>
        {
            var key = (cpu.Group, cpu.Number);
            return (double)CounterDelta(left[key].Aperf, right[key].Aperf) / CounterDelta(left[key].Mperf, right[key].Mperf);
        });
    }

    private static CycleSample[] Samples(IReadOnlyList<CycleSample> samples, IReadOnlyList<CoreBinding> topology,
        long lower, long upper, Dictionary<(int Group, int Number), (ulong APerf, ulong MPerf)> previous, bool updatePrevious)
    {
        Dictionary<(int Group, int Number), CycleSample> rows = SampleMap(samples);
        if (rows.Count != topology.Count || topology.Any(cpu => !rows.ContainsKey((cpu.Group, cpu.Number))))
            throw new InvalidDataException("A counter sweep is missing or repeats a logical processor.");
        long earliest = lower;
        foreach (CycleSample row in samples)
        {
            var key = (row.Group, row.Number);
            if (row.AperfStartQpc < earliest || row.MperfEndQpc > upper || row.AperfStartQpc > row.AperfEndQpc ||
                row.AperfEndQpc > row.MperfStartQpc || row.MperfStartQpc > row.MperfEndQpc)
                throw new InvalidDataException("A counter sweep is outside its phase or incorrectly timed.");
            earliest = row.MperfEndQpc;
            if (previous.TryGetValue(key, out var prior) && (row.Aperf < prior.APerf || row.Mperf < prior.MPerf))
                throw new InvalidDataException("A counter reset separates measurement phases.");
            if (updatePrevious) previous[key] = (row.Aperf, row.Mperf);
        }
        return topology.Select(cpu => rows[(cpu.Group, cpu.Number)]).ToArray();
    }

    private static Dictionary<(int Group, int Number), CycleSample> SampleMap(IReadOnlyList<CycleSample> samples)
    {
        var result = new Dictionary<(int Group, int Number), CycleSample>();
        foreach (CycleSample sample in samples)
            if (!result.TryAdd((sample.Group, sample.Number), sample))
                throw new InvalidDataException("A processor counter sweep contains a duplicate address.");
        return result;
    }

    internal static CoreBinding[] Normalize(IReadOnlyList<CoreBinding> topology)
    {
        if (topology is null || topology.Any(cpu => cpu is null))
            throw new InvalidDataException("Missing processor mapping.");
        var result = topology.OrderBy(cpu => cpu.Group).ThenBy(cpu => cpu.Number).ToArray();
        if (result.Length != 12 || result.Any(cpu => cpu.Group < 0 || cpu.Group > ushort.MaxValue || cpu.Number < 0 || cpu.Number >= 64 || cpu.Core < 0) ||
            result.Select(cpu => (cpu.Group, cpu.Number)).Distinct().Count() != 12 || result.Select(cpu => cpu.Core).Distinct().Count() != 6 ||
            result.GroupBy(cpu => cpu.Core).Any(group => group.Count() != 2))
            throw new InvalidDataException("The mapped 12 logical processors on six physical cores are invalid.");
        return result;
    }

    private static ulong CounterDelta(ulong left, ulong right)
    {
        if (right <= left) throw new InvalidDataException("A cycle counter did not increase during the work interval.");
        return right - left;
    }
}
