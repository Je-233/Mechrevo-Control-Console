using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal static class BlenderScoreCounterCoverage
{
    internal static string Assess(BlenderRawCounterSnapshot? start, BlenderRawCounterSnapshot? end,
        IReadOnlyList<ProcessorAddress> expected, long qpf, long scoreStart, long scoreEnd)
    {
        const string missing = "missing_or_invalid_counter_evidence";
        const string wrongClock = "qpc_frequency_mismatch";
        const string wrongProcessors = "processor_set_mismatch";
        if (start is not { Ok: true, Errors.Count: 0, Processors: not null } ||
            end is not { Ok: true, Errors.Count: 0, Processors: not null })
            return missing;
        if (qpf <= 0 || start.TimestampFrequency != qpf || end.TimestampFrequency != qpf)
            return wrongClock;

        var declared = expected.ToHashSet();
        if (declared.Count == 0 || declared.Count != expected.Count || declared.Any(p => p.Number >= 64))
            return wrongProcessors;

        bool coversScore = scoreStart < scoreEnd;
        bool allAtEndpoints = true;
        foreach (var (snapshot, endpoint, isStart) in new[] { (start, scoreStart, true), (end, scoreEnd, false) })
        {
            if (snapshot.Processors.Count != declared.Count) return wrongProcessors;
            var remaining = new HashSet<ProcessorAddress>(declared);
            long previousAfter = snapshot.StartedTimestamp;
            foreach (var row in snapshot.Processors)
            {
                if (row is not { Frame: not null, Errors.Count: 0 }) return missing;
                if (!remaining.Remove(row.Processor)) return wrongProcessors;
                foreach (var (call, msr) in new[] { (row.Frame.Aperf, 0xE8u), (row.Frame.Mperf, 0xE7u) })
                {
                    if (call is not { Operation: "read_msr", NtStatus: 0, ReturnedCount: 1, RawValue: not null } ||
                        call.Msr != msr)
                        return missing;
                    if (call.TimestampFrequency != qpf) return wrongClock;
                    if (call.BeforeTimestamp < previousAfter || call.AfterTimestamp < call.BeforeTimestamp ||
                        call.AfterTimestamp > snapshot.EndedTimestamp)
                        return missing;
                    previousAfter = call.AfterTimestamp;

                    coversScore &= isStart ? call.AfterTimestamp <= endpoint : call.BeforeTimestamp >= endpoint;
                    allAtEndpoints &= call.BeforeTimestamp == endpoint && call.AfterTimestamp == endpoint;
                }
            }
        }

        if (!coversScore) return "score_window_not_covered";
        // Matching QPC ticks describe the observed call bounds. A hardware latch needs independent evidence.
        return allAtEndpoints ? "observed_exact_qpc_endpoints" : "score_window_covered_only";
    }
}
