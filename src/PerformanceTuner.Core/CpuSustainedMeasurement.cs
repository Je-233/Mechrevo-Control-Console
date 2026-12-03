namespace PerformanceTuner.Core;

public readonly record struct CpuSustainedWindow(
    long StartTimestamp,
    long EndTimestamp,
    long CompletedWorkUnits,
    double AveragePackagePowerW,
    double MeanTemperatureCelsius,
    double MaximumTemperatureCelsius);

public enum CpuSustainedStatus
{
    Stable,
    Incomplete,
    Unstable,
    SafetyStop
}

public sealed record CpuSustainedResult(
    CpuSustainedStatus Status,
    string Reason,
    double? WorkUnitsPerSecond,
    double? AveragePackagePowerW,
    double? MaximumTemperatureCelsius,
    double? ScoredSeconds);

public static class CpuSustainedMeasurement
{
    private const int MinimumWarmupWindows = 4;
    private const int MaximumWarmupWindows = 10;
    private const int StableWindowCount = 3;
    private const int ScoringWindowCount = 3;
    private const double WindowSeconds = 30;
    private const double MaximumTemperatureLimitCelsius = 85;
    private const double PowerSpreadFloorW = 2;
    private const double PowerSpreadFraction = 0.05;
    private const double ScoreSpreadFraction = 0.05;
    private const double MeanTemperatureSpreadCelsius = 2;

    public static CpuSustainedResult Assess(
        IReadOnlyList<CpuSustainedWindow> warmupWindows,
        IReadOnlyList<CpuSustainedWindow> scoringWindows,
        long timestampFrequency)
    {
        if (warmupWindows is null || scoringWindows is null)
            return Failure(CpuSustainedStatus.Incomplete, "missing-window-list");

        if (ReachesTemperatureLimit(warmupWindows) || ReachesTemperatureLimit(scoringWindows))
            return Failure(CpuSustainedStatus.SafetyStop, "maximum-temperature-limit-reached");

        if (timestampFrequency <= 0 || warmupWindows.Count < MinimumWarmupWindows ||
            scoringWindows.Count != ScoringWindowCount)
            return Failure(CpuSustainedStatus.Incomplete, "invalid-window-count-or-clock");

        if (!IsValidSequence(warmupWindows, timestampFrequency, scoring: false) ||
            !IsValidSequence(scoringWindows, timestampFrequency, scoring: true) ||
            warmupWindows[^1].EndTimestamp != scoringWindows[0].StartTimestamp)
            return Failure(CpuSustainedStatus.Incomplete, "invalid-window-data-or-timing");

        if (warmupWindows.Count > MaximumWarmupWindows)
            return Failure(CpuSustainedStatus.Unstable, "warmup-limit-exceeded");

        var stableWarmup = warmupWindows.Skip(warmupWindows.Count - StableWindowCount).ToArray();
        if (!HasStablePower(stableWarmup.Select(window => window.AveragePackagePowerW).ToArray()) ||
            !HasStableTemperature(stableWarmup.Select(window => window.MeanTemperatureCelsius).ToArray()))
            return Failure(CpuSustainedStatus.Unstable, "warmup-not-stable");

        var scoreRates = scoringWindows
            .Select(window => window.CompletedWorkUnits / WindowSeconds)
            .ToArray();
        if (!HasStableScore(scoreRates) ||
            !HasStablePower(scoringWindows.Select(window => window.AveragePackagePowerW).ToArray()) ||
            !HasStableTemperature(scoringWindows.Select(window => window.MeanTemperatureCelsius).ToArray()))
            return Failure(CpuSustainedStatus.Unstable, "scoring-not-stable");

        var scoredSeconds = ScoringWindowCount * WindowSeconds;
        var workUnitsPerSecond = scoringWindows.Sum(window => (double)window.CompletedWorkUnits) / scoredSeconds;
        var averagePackagePowerW = Mean3(scoringWindows[0].AveragePackagePowerW,
            scoringWindows[1].AveragePackagePowerW, scoringWindows[2].AveragePackagePowerW);
        var maximumTemperatureCelsius = Math.Max(
            warmupWindows.Max(window => window.MaximumTemperatureCelsius),
            scoringWindows.Max(window => window.MaximumTemperatureCelsius));

        if (!double.IsFinite(workUnitsPerSecond) || workUnitsPerSecond <= 0 ||
            !double.IsFinite(averagePackagePowerW) || averagePackagePowerW <= 0 ||
            !double.IsFinite(maximumTemperatureCelsius))
            return Failure(CpuSustainedStatus.Incomplete, "invalid-aggregate");

        return new(CpuSustainedStatus.Stable, "stable", workUnitsPerSecond,
            averagePackagePowerW, maximumTemperatureCelsius, scoredSeconds);
    }

    private static bool IsValidSequence(
        IReadOnlyList<CpuSustainedWindow> windows,
        long timestampFrequency,
        bool scoring)
    {
        for (var index = 0; index < windows.Count; index++)
        {
            var window = windows[index];
            var durationTicks = (decimal)window.EndTimestamp - window.StartTimestamp;
            if (window.EndTimestamp <= window.StartTimestamp ||
                durationTicks != (decimal)timestampFrequency * (decimal)WindowSeconds ||
                window.CompletedWorkUnits < 0 || (scoring && window.CompletedWorkUnits == 0) ||
                !double.IsFinite(window.AveragePackagePowerW) || window.AveragePackagePowerW <= 0 ||
                !double.IsFinite(window.MeanTemperatureCelsius) || window.MeanTemperatureCelsius <= 0 ||
                !double.IsFinite(window.MaximumTemperatureCelsius) ||
                window.MaximumTemperatureCelsius < window.MeanTemperatureCelsius)
                return false;

            if (index > 0 && windows[index - 1].EndTimestamp != window.StartTimestamp)
                return false;
        }

        return true;
    }

    private static bool ReachesTemperatureLimit(IReadOnlyList<CpuSustainedWindow> windows)
    {
        foreach (var window in windows)
            if (double.IsFinite(window.MaximumTemperatureCelsius) &&
                window.MaximumTemperatureCelsius >= MaximumTemperatureLimitCelsius)
                return true;

        return false;
    }

    private static bool HasStablePower(double[] values)
    {
        var average = Mean3(values[0], values[1], values[2]);
        return double.IsFinite(average) && average > 0 &&
            values.Max() - values.Min() <= Math.Max(PowerSpreadFloorW, average * PowerSpreadFraction);
    }

    private static bool HasStableScore(double[] values)
    {
        var average = Mean3(values[0], values[1], values[2]);
        return double.IsFinite(average) && average > 0 &&
            values.Max() - values.Min() <= average * ScoreSpreadFraction;
    }

    private static bool HasStableTemperature(double[] values) =>
        values.Max() - values.Min() <= MeanTemperatureSpreadCelsius;

    private static double Mean3(double first, double second, double third) =>
        first / 3 + second / 3 + third / 3;

    private static CpuSustainedResult Failure(CpuSustainedStatus status, string reason) =>
        new(status, reason, null, null, null, null);
}
