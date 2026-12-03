using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class ActualAverageClockAggregationTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(ComputesCpuAverageClockMHzWithMperfWeighting), ComputesCpuAverageClockMHzWithMperfWeighting),
        (nameof(ReturnsNullWhenProcessorSetsDoNotMatch), ReturnsNullWhenProcessorSetsDoNotMatch),
        (nameof(ReturnsNullWhenCounterWindowsAreIncompleteOrDiffer), ReturnsNullWhenCounterWindowsAreIncompleteOrDiffer),
        (nameof(ReturnsNullForZeroCounterDeltas), ReturnsNullForZeroCounterDeltas),
        (nameof(ReturnsNullForInvalidTscOrResult), ReturnsNullForInvalidTscOrResult)
    };

    private static void ComputesCpuAverageClockMHzWithMperfWeighting()
    {
        var result = Calculate(
            new[] { 0, 1 },
            new[]
            {
                new CpuClockCounterWindow(0, 2, 1, 10, 20),
                new CpuClockCounterWindow(1, 1, 3, 10, 20)
            });

        TestAssert.Equal<double?>(750.0, result);
    }

    private static void ReturnsNullWhenProcessorSetsDoNotMatch()
    {
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0, 1 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 10, 20) }));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[]
            {
                new CpuClockCounterWindow(0, 2, 1, 10, 20),
                new CpuClockCounterWindow(1, 1, 3, 10, 20)
            }));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0, 0 },
            new[]
            {
                new CpuClockCounterWindow(0, 2, 1, 10, 20),
                new CpuClockCounterWindow(1, 1, 3, 10, 20)
            }));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0, 1 },
            new[]
            {
                new CpuClockCounterWindow(0, 2, 1, 10, 20),
                new CpuClockCounterWindow(0, 1, 3, 10, 20)
            }));
    }

    private static void ReturnsNullWhenCounterWindowsAreIncompleteOrDiffer()
    {
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 10, 20) },
            10,
            10));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 9, 20) }));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 10, 21) }));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0, 1 },
            new[]
            {
                new CpuClockCounterWindow(0, 2, 1, 10, 20),
                new CpuClockCounterWindow(1, 1, 3, 11, 21)
            }));
    }

    private static void ReturnsNullForZeroCounterDeltas()
    {
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 0, 1, 10, 20) }));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 1, 0, 10, 20) }));
    }

    private static void ReturnsNullForInvalidTscOrResult()
    {
        TestAssert.Equal<double?>(null, Calculate(Array.Empty<int>(), Array.Empty<CpuClockCounterWindow>()));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 10, 20) },
            tscFrequencyMHz: 0));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 10, 20) },
            tscFrequencyMHz: -1));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 10, 20) },
            tscFrequencyMHz: double.NaN));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 10, 20) },
            tscFrequencyMHz: double.PositiveInfinity));
        TestAssert.Equal<double?>(null, Calculate(
            new[] { 0 },
            new[] { new CpuClockCounterWindow(0, 2, 1, 10, 20) },
            tscFrequencyMHz: double.MaxValue));
    }

    private static double? Calculate(
        IReadOnlyList<int> workloadProcessorIds,
        IReadOnlyList<CpuClockCounterWindow> processorWindows,
        long measurementWindowStartTimestamp = 10,
        long measurementWindowEndTimestamp = 20,
        double tscFrequencyMHz = 1000)
        => ActualClockAggregation.CalculateCpuAverageClockMHz(
            workloadProcessorIds,
            processorWindows,
            measurementWindowStartTimestamp,
            measurementWindowEndTimestamp,
            tscFrequencyMHz);
}
