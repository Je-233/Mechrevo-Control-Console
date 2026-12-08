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
        (nameof(ReturnsNullForInvalidTscOrResult), ReturnsNullForInvalidTscOrResult),
        (nameof(ComputesGpuAverageClockMHzWithTimeWeighting), ComputesGpuAverageClockMHzWithTimeWeighting),
        (nameof(ReturnsNullForMissingGpuClockSamples), ReturnsNullForMissingGpuClockSamples),
        (nameof(ReturnsNullForInvalidGpuClockSamples), ReturnsNullForInvalidGpuClockSamples),
        (nameof(ReturnsNullForNonMonotonicGpuClockSamples), ReturnsNullForNonMonotonicGpuClockSamples),
        (nameof(ReturnsNullWhenGpuClockSamplesDoNotMatchWindow), ReturnsNullWhenGpuClockSamplesDoNotMatchWindow),
        (nameof(ReturnsNullForGpuClockSampleGaps), ReturnsNullForGpuClockSampleGaps),
        (nameof(ReturnsNullForInvalidGpuClockWindowOrInterval), ReturnsNullForInvalidGpuClockWindowOrInterval),
        (nameof(IgnoresZeroLengthGpuClockIntervals), IgnoresZeroLengthGpuClockIntervals),
        (nameof(NeverReturnsNonFiniteGpuAverageClockMHz), NeverReturnsNonFiniteGpuAverageClockMHz)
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

    private static void ComputesGpuAverageClockMHzWithTimeWeighting()
    {
        var result = ActualClockAggregation.CalculateGpuAverageClockMHz(
            new[] { new GpuClockSample(10, 1000), new GpuClockSample(12, 2000), new GpuClockSample(20, 4000) },
            10, 20, 8);

        TestAssert.Equal<double?>(1800.0, result);
        TestAssert.Equal<double?>(1500.0, ActualClockAggregation.CalculateGpuAverageClockMHz(
            new[] { new GpuClockSample(10, 1500), new GpuClockSample(20, 4000) },
            10, 20, 10));
    }

    private static void ReturnsNullForMissingGpuClockSamples()
    {
        TestAssert.Equal<double?>(null, ActualClockAggregation.CalculateGpuAverageClockMHz(
            Array.Empty<GpuClockSample>(), 10, 20, 10));
        TestAssert.Equal<double?>(null, ActualClockAggregation.CalculateGpuAverageClockMHz(
            new[] { new GpuClockSample(10, 1500) }, 10, 20, 10));
    }

    private static void ReturnsNullForInvalidGpuClockSamples()
    {
        foreach (var clockMHz in new[] { 0.0, -1.0, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            for (int index = 0; index < 3; index++)
            {
                var samples = new[] { new GpuClockSample(10, 1000), new GpuClockSample(12, 2000), new GpuClockSample(20, 4000) };
                samples[index] = samples[index] with { ClockMHz = clockMHz };
                TestAssert.Equal<double?>(null, ActualClockAggregation.CalculateGpuAverageClockMHz(samples, 10, 20, 8));
            }
        }
    }

    private static void ReturnsNullForNonMonotonicGpuClockSamples()
    {
        TestAssert.Equal<double?>(null, ActualClockAggregation.CalculateGpuAverageClockMHz(
            new[] { new GpuClockSample(10, 1000), new GpuClockSample(18, 2000), new GpuClockSample(17, 1500), new GpuClockSample(20, 4000) },
            10, 20, 10));
    }

    private static void ReturnsNullWhenGpuClockSamplesDoNotMatchWindow()
    {
        foreach (var (start, end) in new[] { (11L, 20L), (10L, 19L), (9L, 20L), (10L, 21L) })
        {
            TestAssert.Equal<double?>(null, ActualClockAggregation.CalculateGpuAverageClockMHz(
                new[] { new GpuClockSample(start, 1000), new GpuClockSample(end, 2000) },
                10, 20, 20));
        }
    }

    private static void ReturnsNullForGpuClockSampleGaps()
    {
        TestAssert.Equal<double?>(null, ActualClockAggregation.CalculateGpuAverageClockMHz(
            new[] { new GpuClockSample(10, 1000), new GpuClockSample(12, 2000), new GpuClockSample(20, 4000) },
            10, 20, 7));
    }

    private static void ReturnsNullForInvalidGpuClockWindowOrInterval()
    {
        foreach (var (start, end) in new[] { (10L, 10L), (20L, 10L) })
        {
            TestAssert.Equal<double?>(null, ActualClockAggregation.CalculateGpuAverageClockMHz(
                new[] { new GpuClockSample(start, 1000), new GpuClockSample(end, 2000) },
                start, end, 10));
        }
        foreach (var maximumInterval in new[] { 0L, -1L })
        {
            TestAssert.Equal<double?>(null, ActualClockAggregation.CalculateGpuAverageClockMHz(
                new[] { new GpuClockSample(10, 1000), new GpuClockSample(20, 2000) },
                10, 20, maximumInterval));
        }
    }

    private static void IgnoresZeroLengthGpuClockIntervals()
    {
        TestAssert.Equal<double?>(1800.0, ActualClockAggregation.CalculateGpuAverageClockMHz(
            new[]
            {
                new GpuClockSample(10, 9000), new GpuClockSample(10, 1000),
                new GpuClockSample(12, 8000), new GpuClockSample(12, 2000),
                new GpuClockSample(20, 7000), new GpuClockSample(20, 6000)
            },
            10, 20, 8));
    }

    private static void NeverReturnsNonFiniteGpuAverageClockMHz()
    {
        var result = ActualClockAggregation.CalculateGpuAverageClockMHz(
            new[] { new GpuClockSample(10, double.MaxValue), new GpuClockSample(20, double.MaxValue) },
            10, 20, 10);

        TestAssert.Equal(true, result is null || double.IsFinite(result.Value) && result.Value > 0);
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
