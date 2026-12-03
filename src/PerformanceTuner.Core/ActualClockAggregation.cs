namespace PerformanceTuner.Core;

public readonly record struct CpuClockCounterWindow(
    int ProcessorId,
    ulong AperfDelta,
    ulong MperfDelta,
    long StartTimestamp,
    long EndTimestamp);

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
}
