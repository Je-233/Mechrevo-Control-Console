namespace PerformanceTuner.Core;

public static class SweetSpotSelector
{
    public static MeasurementPoint? Select(Guid runId, OperatingMode mode, BenchmarkKind kind,
        IReadOnlyList<MeasurementPoint> points)
    {
        ModelGuard.ValidateScope(runId, mode);
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));
        var snapshot = ModelGuard.Copy(points, nameof(points));
        var scoped = snapshot.Where(point => point.RunId == runId && point.Mode == mode
            && point.BenchmarkKind == kind).ToArray();
        var versions = scoped.Select(point => point.WorkloadVersion)
            .Where(version => !string.IsNullOrWhiteSpace(version))
            .Distinct(StringComparer.Ordinal).ToArray();
        // Check before eligibility filtering so invalid points cannot conceal a mixed-version run.
        if (versions.Length > 1)
            throw new ArgumentException($"Mixed workload versions in the selected run/mode/benchmark: {string.Join(", ", versions)}.", nameof(points));

        var valid = scoped.Where(IsEligible).ToArray();
        if (valid.Length == 0)
            return null;
        var threshold = valid.Max(point => point.Score!.Value) * 0.95;
        return valid.Where(point => point.Score!.Value >= threshold)
            .OrderBy(point => point.ActualAveragePowerW!.Value)
            .ThenByDescending(point => point.Score!.Value)
            .ThenBy(point => point.Setpoint)
            .FirstOrDefault();
    }

    private static bool IsEligible(MeasurementPoint point) =>
        point.Validity == MeasurementValidity.Valid
        && point.ErrorCount == 0
        && string.IsNullOrWhiteSpace(point.InvalidReason)
        && !string.IsNullOrWhiteSpace(point.WorkloadVersion)
        && double.IsFinite(point.Setpoint) && point.Setpoint > 0
        && IsFinitePositive(point.Score)
        && IsFinitePositive(point.ActualAveragePowerW)
        && IsFinitePositive(point.ActualAverageClockMHz)
        && point.MaxTemperatureC is double temperature && double.IsFinite(temperature);

    private static bool IsFinitePositive(double? value) =>
        value is double number && double.IsFinite(number) && number > 0;
}
