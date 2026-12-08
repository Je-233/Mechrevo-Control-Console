namespace PerformanceTuner.Core;

public readonly record struct CpuClockCounterWindow(
    int ProcessorId,
    ulong AperfDelta,
    ulong MperfDelta,
    long StartTimestamp,
    long EndTimestamp);

public readonly record struct GpuClockSample(long Timestamp, double ClockMHz);

public static class ActualClockAggregation
{
    public static double? CalculateCpuAverageClockMHz(
        IReadOnlyList<int> workloadProcessorIds,
        IReadOnlyList<CpuClockCounterWindow> processorWindows,
        long measurementWindowStartTimestamp,
        long measurementWindowEndTimestamp,
        double tscFrequencyMHz)
    {
        if (workloadProcessorIds.Count == 0 ||
            workloadProcessorIds.Count != processorWindows.Count ||
            measurementWindowStartTimestamp >= measurementWindowEndTimestamp ||
            !double.IsFinite(tscFrequencyMHz) ||
            tscFrequencyMHz <= 0)
            return null;

        var declaredProcessorIds = new HashSet<int>();
        foreach (var processorId in workloadProcessorIds)
            if (!declaredProcessorIds.Add(processorId))
                return null;

        var observedProcessorIds = new HashSet<int>();
        decimal sumAperf = 0;
        decimal sumMperf = 0;
        foreach (var processorWindow in processorWindows)
        {
            if (!observedProcessorIds.Add(processorWindow.ProcessorId) ||
                !declaredProcessorIds.Contains(processorWindow.ProcessorId) ||
                processorWindow.StartTimestamp != measurementWindowStartTimestamp ||
                processorWindow.EndTimestamp != measurementWindowEndTimestamp ||
                processorWindow.StartTimestamp >= processorWindow.EndTimestamp ||
                processorWindow.AperfDelta == 0 ||
                processorWindow.MperfDelta == 0)
                return null;

            sumAperf += processorWindow.AperfDelta;
            sumMperf += processorWindow.MperfDelta;
        }

        if (!observedProcessorIds.SetEquals(declaredProcessorIds))
            return null;

        var result = tscFrequencyMHz * (double)(sumAperf / sumMperf);
        return double.IsFinite(result) && result > 0 ? result : null;
    }

    public static double? CalculateGpuAverageClockMHz(
        IReadOnlyList<GpuClockSample> samples,
        long measurementWindowStartTimestamp,
        long measurementWindowEndTimestamp,
        long maximumSampleInterval)
    {
        if (samples.Count < 2 ||
            measurementWindowStartTimestamp >= measurementWindowEndTimestamp ||
            maximumSampleInterval <= 0 ||
            samples[0].Timestamp != measurementWindowStartTimestamp ||
            samples[samples.Count - 1].Timestamp != measurementWindowEndTimestamp)
            return null;

        var windowDuration = (decimal)measurementWindowEndTimestamp - measurementWindowStartTimestamp;
        double averageClockMHz = 0;
        for (int index = 0; index < samples.Count; index++)
        {
            var sample = samples[index];
            if (!double.IsFinite(sample.ClockMHz) || sample.ClockMHz <= 0)
                return null;
            if (index == 0)
                continue;

            var previous = samples[index - 1];
            var interval = (decimal)sample.Timestamp - previous.Timestamp;
            if (interval < 0 || interval > maximumSampleInterval)
                return null;
            if (interval == 0)
                continue;

            // The sampler must verify that each left value represents the interval [t_i, t_i+1).
            averageClockMHz += previous.ClockMHz * (double)(interval / windowDuration);
        }

        return double.IsFinite(averageClockMHz) && averageClockMHz > 0 ? averageClockMHz : null;
    }
}
