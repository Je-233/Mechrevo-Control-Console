using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class CpuSustainedMeasurementTests
{
    private const long TimestampFrequency = 1000;
    private const long WindowTicks = 30_000;

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(AggregatesStableSustainedWindows), AggregatesStableSustainedWindows),
        (nameof(AcceptsStabilityThresholdBoundaries), AcceptsStabilityThresholdBoundaries),
        (nameof(RejectsInsufficientOrOverlongWarmup), RejectsInsufficientOrOverlongWarmup),
        (nameof(RejectsDriftingWarmup), RejectsDriftingWarmup),
        (nameof(RejectsNonRepeatableScoredWindows), RejectsNonRepeatableScoredWindows),
        (nameof(StopsAtTheTemperatureLimit), StopsAtTheTemperatureLimit),
        (nameof(RejectsMalformedOrInvalidWindows), RejectsMalformedOrInvalidWindows)
    ];

    private static void AggregatesStableSustainedWindows()
    {
        var warmup = StableWarmup().Select((window, index) => index == 3
            ? window with { MaximumTemperatureCelsius = 82 }
            : window).ToArray();
        var result = CpuSustainedMeasurement.Assess(warmup, StableScoring(), TimestampFrequency);

        TestAssert.Equal(CpuSustainedStatus.Stable, result.Status);
        TestAssert.Equal(100d, result.WorkUnitsPerSecond!.Value);
        TestAssert.Equal(50.5d, result.AveragePackagePowerW!.Value);
        TestAssert.Equal(82d, result.MaximumTemperatureCelsius!.Value);
        TestAssert.Equal(90d, result.ScoredSeconds!.Value);
    }

    private static void AcceptsStabilityThresholdBoundaries()
    {
        var warmup = new[]
        {
            Window(0, 30_000, 0, 17, 68, 74),
            Window(30_000, 60_000, 0, 19, 69, 75),
            Window(60_000, 90_000, 0, 20, 70, 76),
            Window(90_000, 120_000, 0, 21, 71, 77)
        };
        var scoring = new[]
        {
            Window(120_000, 150_000, 2925, 48.75, 72, 77),
            Window(150_000, 180_000, 3000, 50, 73, 78),
            Window(180_000, 210_000, 3075, 51.25, 74, 80)
        };

        var result = CpuSustainedMeasurement.Assess(warmup, scoring, TimestampFrequency);

        TestAssert.Equal(CpuSustainedStatus.Stable, result.Status);
        TestAssert.Equal(100d, result.WorkUnitsPerSecond!.Value);
        TestAssert.Equal(50d, result.AveragePackagePowerW!.Value);
    }

    private static void RejectsInsufficientOrOverlongWarmup()
    {
        var shortWarmup = StableWarmup().Take(3).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(shortWarmup, StableScoring(90_000), TimestampFrequency).Status);

        var maximumWarmup = Enumerable.Range(0, 10)
            .Select(index => Window(index * WindowTicks, (index + 1) * WindowTicks, 0, 50, 70, 75))
            .ToArray();
        TestAssert.Equal(CpuSustainedStatus.Stable,
            CpuSustainedMeasurement.Assess(maximumWarmup, StableScoring(300_000), TimestampFrequency).Status);

        var overlongWarmup = Enumerable.Range(0, 11)
            .Select(index => Window(index * WindowTicks, (index + 1) * WindowTicks, 0, 50, 70, 75))
            .ToArray();
        var overlongResult = CpuSustainedMeasurement.Assess(overlongWarmup, StableScoring(330_000), TimestampFrequency);
        TestAssert.Equal(CpuSustainedStatus.Unstable,
            overlongResult.Status);
        AssertNoSummary(overlongResult);
    }

    private static void RejectsDriftingWarmup()
    {
        var powerDrift = new[]
        {
            Window(0, 30_000, 0, 40, 65, 70),
            Window(30_000, 60_000, 0, 48, 69, 75),
            Window(60_000, 90_000, 0, 54, 72, 78),
            Window(90_000, 120_000, 0, 60, 75, 82)
        };
        TestAssert.Equal(CpuSustainedStatus.Unstable,
            CpuSustainedMeasurement.Assess(powerDrift, StableScoring(), TimestampFrequency).Status);

        var temperatureDrift = StableWarmup().Select((window, index) => index == 3
            ? window with { MeanTemperatureCelsius = 74 }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Unstable,
            CpuSustainedMeasurement.Assess(temperatureDrift, StableScoring(), TimestampFrequency).Status);
    }

    private static void RejectsNonRepeatableScoredWindows()
    {
        var scoreSpread = StableScoring().Select((window, index) => index switch
        {
            1 => window with { CompletedWorkUnits = 3300 },
            2 => window with { CompletedWorkUnits = 2700 },
            _ => window
        }).ToArray();
        var scoreSpreadResult = CpuSustainedMeasurement.Assess(StableWarmup(), scoreSpread, TimestampFrequency);
        TestAssert.Equal(CpuSustainedStatus.Unstable, scoreSpreadResult.Status);
        AssertNoSummary(scoreSpreadResult);

        var powerSpread = StableScoring().Select((window, index) => index switch
        {
            1 => window with { AveragePackagePowerW = 60 },
            _ => window
        }).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Unstable,
            CpuSustainedMeasurement.Assess(StableWarmup(), powerSpread, TimestampFrequency).Status);

        var temperatureSpread = StableScoring().Select((window, index) => index switch
        {
            2 => window with { MeanTemperatureCelsius = 77 },
            _ => window
        }).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Unstable,
            CpuSustainedMeasurement.Assess(StableWarmup(), temperatureSpread, TimestampFrequency).Status);
    }

    private static void StopsAtTheTemperatureLimit()
    {
        var hotWarmup = StableWarmup().Select((window, index) => index == 2
            ? window with { MaximumTemperatureCelsius = 85 }
            : window).ToArray();
        var result = CpuSustainedMeasurement.Assess(hotWarmup, StableScoring(), TimestampFrequency);

        TestAssert.Equal(CpuSustainedStatus.SafetyStop, result.Status);
        TestAssert.True(result.WorkUnitsPerSecond is null);
        TestAssert.True(result.AveragePackagePowerW is null);
        TestAssert.True(result.MaximumTemperatureCelsius is null);

        var hotScoring = StableScoring().Select((window, index) => index == 1
            ? window with { MaximumTemperatureCelsius = 85 }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.SafetyStop,
            CpuSustainedMeasurement.Assess(StableWarmup(), hotScoring, TimestampFrequency).Status);
    }

    private static void RejectsMalformedOrInvalidWindows()
    {
        var gap = StableScoring().Select((window, index) => index == 1
            ? window with
            {
                StartTimestamp = window.StartTimestamp + 1,
                EndTimestamp = window.EndTimestamp + 1
            }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), gap, TimestampFrequency).Status);

        var wrongDuration = StableScoring().Select((window, index) => index == 1
            ? window with { EndTimestamp = window.EndTimestamp - 1 }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), wrongDuration, TimestampFrequency).Status);

        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), StableScoring().Take(2).ToArray(), TimestampFrequency).Status);
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), StableScoring().Append(Window(210_000, 240_000, 3000, 50, 74, 80)).ToArray(), TimestampFrequency).Status);

        var invalidPower = StableScoring().Select((window, index) => index == 1
            ? window with { AveragePackagePowerW = double.NaN }
            : window).ToArray();
        var invalidPowerResult = CpuSustainedMeasurement.Assess(StableWarmup(), invalidPower, TimestampFrequency);
        TestAssert.Equal(CpuSustainedStatus.Incomplete, invalidPowerResult.Status);
        AssertNoSummary(invalidPowerResult);

        var missingScore = StableScoring().Select((window, index) => index == 0
            ? window with { CompletedWorkUnits = 0 }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), missingScore, TimestampFrequency).Status);

        var zeroPower = StableWarmup().Select((window, index) => index == 1
            ? window with { AveragePackagePowerW = 0 }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(zeroPower, StableScoring(), TimestampFrequency).Status);

        var negativeWork = StableScoring().Select((window, index) => index == 0
            ? window with { CompletedWorkUnits = -1 }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), negativeWork, TimestampFrequency).Status);

        var invalidTemperature = StableWarmup().Select((window, index) => index == 0
            ? window with { MeanTemperatureCelsius = 0 }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(invalidTemperature, StableScoring(), TimestampFrequency).Status);

        var meanAboveMaximum = StableScoring().Select((window, index) => index == 0
            ? window with { MaximumTemperatureCelsius = 70 }
            : window).ToArray();
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), meanAboveMaximum, TimestampFrequency).Status);

        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), StableScoring(), 0).Status);
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(null!, StableScoring(), TimestampFrequency).Status);
        TestAssert.Equal(CpuSustainedStatus.Incomplete,
            CpuSustainedMeasurement.Assess(StableWarmup(), null!, TimestampFrequency).Status);
    }

    private static CpuSustainedWindow[] StableWarmup() =>
    [
        Window(0, 30_000, 0, 44, 68, 74),
        Window(30_000, 60_000, 0, 49, 69, 75),
        Window(60_000, 90_000, 0, 50, 70, 76),
        Window(90_000, 120_000, 0, 51, 71, 77)
    ];

    private static CpuSustainedWindow[] StableScoring(long startTimestamp = 120_000) =>
    [
        Window(startTimestamp, startTimestamp + WindowTicks, 3000, 50, 72, 77),
        Window(startTimestamp + WindowTicks, startTimestamp + 2 * WindowTicks, 3030, 51, 73, 78),
        Window(startTimestamp + 2 * WindowTicks, startTimestamp + 3 * WindowTicks, 2970, 50.5, 74, 80)
    ];

    private static CpuSustainedWindow Window(long start, long end, long work, double power,
        double meanTemperature, double maxTemperature) =>
        new(start, end, work, power, meanTemperature, maxTemperature);

    private static void AssertNoSummary(CpuSustainedResult result)
    {
        TestAssert.True(result.WorkUnitsPerSecond is null);
        TestAssert.True(result.AveragePackagePowerW is null);
        TestAssert.True(result.MaximumTemperatureCelsius is null);
        TestAssert.True(result.ScoredSeconds is null);
    }
}
