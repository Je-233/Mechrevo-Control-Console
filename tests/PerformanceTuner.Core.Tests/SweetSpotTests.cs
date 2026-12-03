using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class SweetSpotTests
{
    private static readonly Guid RunId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherRunId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
        new (string, Action)[]
        {
            (nameof(ThresholdIncludesExactly95Percent), ThresholdIncludesExactly95Percent),
            (nameof(InvalidPointsDoNotParticipateOrRaiseTheThreshold), InvalidPointsDoNotParticipateOrRaiseTheThreshold),
            (nameof(NoValidPointsReturnsNull), NoValidPointsReturnsNull),
            (nameof(ModeKindAndRunAreIsolated), ModeKindAndRunAreIsolated),
            (nameof(MixedWorkloadVersionsAreRejectedWithReason), MixedWorkloadVersionsAreRejectedWithReason),
            (nameof(InvalidPointDoesNotHideMixedVersions), InvalidPointDoesNotHideMixedVersions),
            (nameof(NonMonotonicCurveUsesActualPower), NonMonotonicCurveUsesActualPower),
            (nameof(SetPowerDoesNotReplaceActualPower), SetPowerDoesNotReplaceActualPower),
            (nameof(EqualPowerPrefersHigherScore), EqualPowerPrefersHigherScore),
            (nameof(EqualPowerAndScorePreferLowerSetpoint), EqualPowerAndScorePreferLowerSetpoint),
            (nameof(ExactTiePreservesInputOrder), ExactTiePreservesInputOrder),
            (nameof(ScanRequestCopiesInputsAndDefaultsOffsetToZero), ScanRequestCopiesInputsAndDefaultsOffsetToZero),
            (nameof(ScanRequestRejectsInvalidBasicConfiguration), ScanRequestRejectsInvalidBasicConfiguration),
            (nameof(MeasurementPointHasImmutableJsonContract), MeasurementPointHasImmutableJsonContract),
            (nameof(NonFiniteTelemetrySurvivesJsonWithoutBecomingValid), NonFiniteTelemetrySurvivesJsonWithoutBecomingValid),
            (nameof(RunReportCopiesInputsAndRoundTripsStatuses), RunReportCopiesInputsAndRoundTripsStatuses),
            (nameof(RunReportRejectsUnsupportedFormatAndNullPoints), RunReportRejectsUnsupportedFormatAndNullPoints),
            (nameof(SelectorRejectsInvalidArguments), SelectorRejectsInvalidArguments)
        };

    private static MeasurementPoint Point(
        double? score = 100,
        double? power = 10,
        double setpoint = 45,
        Guid? runId = null,
        OperatingMode mode = OperatingMode.Office,
        BenchmarkKind kind = BenchmarkKind.Cpu,
        double? clock = 3000,
        double? temperature = 70,
        int errors = 0,
        MeasurementValidity validity = MeasurementValidity.Valid,
        string? workloadVersion = "cpu-v1",
        string? invalidReason = null)
    {
        return new MeasurementPoint(runId ?? RunId, mode, kind, setpoint, 0,
            score, power, clock, temperature, errors, validity, invalidReason, workloadVersion);
    }

    private static MeasurementPoint? Select(params MeasurementPoint[] points) =>
        SweetSpotSelector.Select(RunId, OperatingMode.Office, BenchmarkKind.Cpu, points);

    private static void ThresholdIncludesExactly95Percent()
    {
        var below = Point(score: 94.999, power: 10);
        var boundary = Point(score: 95, power: 20);
        var maximum = Point(score: 100, power: 30);
        Same(boundary, Select(below, boundary, maximum));
    }

    private static void InvalidPointsDoNotParticipateOrRaiseTheThreshold()
    {
        var invalidPoints = new[]
        {
            Point(score: null), Point(score: 0), Point(score: -1),
            Point(score: double.NaN), Point(score: double.PositiveInfinity), Point(score: double.NegativeInfinity),
            Point(power: null), Point(power: 0), Point(power: -1),
            Point(power: double.NaN), Point(power: double.PositiveInfinity), Point(power: double.NegativeInfinity),
            Point(clock: null), Point(clock: 0), Point(clock: -1),
            Point(clock: double.NaN), Point(clock: double.PositiveInfinity), Point(clock: double.NegativeInfinity),
            Point(temperature: null), Point(temperature: double.NaN),
            Point(temperature: double.PositiveInfinity), Point(temperature: double.NegativeInfinity),
            Point(setpoint: 0), Point(setpoint: -1), Point(setpoint: double.NaN),
            Point(setpoint: double.PositiveInfinity), Point(setpoint: double.NegativeInfinity),
            Point(score: 10000, power: 1, errors: 1), Point(errors: -1),
            Point(score: 10000, power: 1, validity: MeasurementValidity.Invalid),
            Point(score: 10000, power: 1, validity: MeasurementValidity.Incomplete),
            Point(score: 10000, power: 1, validity: MeasurementValidity.Unknown),
            Point(validity: (MeasurementValidity)999),
            Point(workloadVersion: null), Point(workloadVersion: ""), Point(workloadVersion: " "),
            Point(invalidReason: "Readback failed")
        };
        var boundary = Point(score: 95, power: 20);
        var maximum = Point(score: 100, power: 30);
        foreach (var invalid in invalidPoints)
        {
            Same(boundary, Select(invalid, boundary, maximum));
            Same(null, Select(invalid));
        }
    }

    private static void NoValidPointsReturnsNull()
    {
        Same(null, Select());
        Same(null, Select(Point(validity: MeasurementValidity.Incomplete), Point(power: null)));
    }

    private static void ModeKindAndRunAreIsolated()
    {
        var boundary = Point(score: 95, power: 20);
        var maximum = Point(score: 100, power: 30);
        var turbo = Point(score: 1000, power: 1, mode: OperatingMode.Turbo, workloadVersion: "turbo-v2");
        var gaming = Point(score: 1000, power: 1, mode: OperatingMode.Gaming);
        var gpu = Point(score: 1000, power: 1, kind: BenchmarkKind.Gpu, workloadVersion: "gpu-v2");
        var otherRun = Point(score: 1000, power: 1, runId: OtherRunId, workloadVersion: "cpu-v2");
        Same(boundary, Select(turbo, gaming, gpu, otherRun, boundary, maximum));
        Same(turbo, SweetSpotSelector.Select(RunId, OperatingMode.Turbo, BenchmarkKind.Cpu,
            new[] { boundary, turbo, gpu, otherRun }));
        Same(gpu, SweetSpotSelector.Select(RunId, OperatingMode.Office, BenchmarkKind.Gpu,
            new[] { boundary, turbo, gpu, otherRun }));
        Same(otherRun, SweetSpotSelector.Select(OtherRunId, OperatingMode.Office, BenchmarkKind.Cpu,
            new[] { boundary, turbo, gpu, otherRun }));
    }

    private static void MixedWorkloadVersionsAreRejectedWithReason()
    {
        var exception = Throws<ArgumentException>(() => Select(
            Point(score: 95, workloadVersion: "cpu-v1"),
            Point(score: 1000, workloadVersion: "cpu-v2")));
        Equal("points", exception.ParamName);
        True(exception.Message.Contains("Mixed workload versions", StringComparison.Ordinal));
        True(exception.Message.Contains("cpu-v1", StringComparison.Ordinal));
        True(exception.Message.Contains("cpu-v2", StringComparison.Ordinal));
        Throws<ArgumentException>(() => Select(Point(workloadVersion: "V1"), Point(workloadVersion: "v1")));
    }

    private static void InvalidPointDoesNotHideMixedVersions()
    {
        Throws<ArgumentException>(() => Select(Point(workloadVersion: "cpu-v1"),
            Point(validity: MeasurementValidity.Invalid, workloadVersion: "cpu-v2")));
    }

    private static void NonMonotonicCurveUsesActualPower()
    {
        var first = Point(score: 95, power: 30, setpoint: 20);
        var maximum = Point(score: 100, power: 20, setpoint: 30);
        var lowestPower = Point(score: 97, power: 10, setpoint: 40);
        Same(lowestPower, Select(first, maximum, lowestPower));
    }

    private static void SetPowerDoesNotReplaceActualPower()
    {
        var set45Actual30 = Point(score: 95, power: 30, setpoint: 45);
        var set50Actual20 = Point(score: 95, power: 20, setpoint: 50);
        Same(set50Actual20, Select(set45Actual30, set50Actual20, Point(score: 100, power: 40, setpoint: 60)));
    }

    private static void EqualPowerPrefersHigherScore()
    {
        var lowerScore = Point(score: 95, power: 20, setpoint: 30);
        var higherScore = Point(score: 99, power: 20, setpoint: 40);
        Same(higherScore, Select(lowerScore, higherScore, Point(score: 100, power: 30)));
    }

    private static void EqualPowerAndScorePreferLowerSetpoint()
    {
        var higherSetpoint = Point(score: 100, power: 20, setpoint: 50);
        var lowerSetpoint = Point(score: 100, power: 20, setpoint: 40);
        Same(lowerSetpoint, Select(higherSetpoint, lowerSetpoint));
    }

    private static void ExactTiePreservesInputOrder()
    {
        var first = Point();
        var second = Point();
        True(!ReferenceEquals(first, second));
        Same(first, Select(first, second));
        Same(second, Select(second, first));
    }

    private static void ScanRequestCopiesInputsAndDefaultsOffsetToZero()
    {
        var powers = new List<double> { 15, 25 };
        var clocks = new List<int> { 900, 1200 };
        var request = new ScanRequest(RunId, OperatingMode.Office, powers, clocks, 0, TestData.Offset());
        powers[0] = 999;
        powers.Clear();
        clocks[0] = 999;
        clocks.Clear();
        Equal(2, request.CpuPowerLimitsW.Count);
        Equal(15d, request.CpuPowerLimitsW[0]);
        Equal(900, request.GpuLockedClocksMHz[0]);
        Equal(0, request.CoreOffsetMHz);
        Throws<NotSupportedException>(() => ((IList<double>)request.CpuPowerLimitsW)[0] = 999);
        Throws<NotSupportedException>(() => ((IList<int>)request.GpuLockedClocksMHz)[0] = 999);
        var copy = JsonSerializer.Deserialize<ScanRequest>(JsonSerializer.Serialize(request))!;
        Equal(request.RunId, copy.RunId);
        Equal(request.Mode, copy.Mode);
        Equal(15d, copy.CpuPowerLimitsW[0]);
        Equal(0, copy.CoreOffsetMHz);
    }

    private static void ScanRequestRejectsInvalidBasicConfiguration()
    {
        foreach (var power in new[] { 0d, -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            Throws<ArgumentException>(() => new ScanRequest(RunId, OperatingMode.Office, new[] { power }, new[] { 900 }));
        Throws<ArgumentException>(() => new ScanRequest(RunId, OperatingMode.Office, new[] { 15d }, new[] { 0 }));
        Throws<ArgumentException>(() => new ScanRequest(Guid.Empty, OperatingMode.Office, new[] { 15d }, new[] { 900 }));
        Throws<ArgumentOutOfRangeException>(() => new ScanRequest(RunId, (OperatingMode)999, new[] { 15d }, new[] { 900 }));
        Throws<ArgumentNullException>(() => new ScanRequest(RunId, OperatingMode.Office, null!, new[] { 900 }));
        Throws<ArgumentNullException>(() => new ScanRequest(RunId, OperatingMode.Office, new[] { 15d }, null!));
        Equal(-50, new ScanRequest(RunId, OperatingMode.Office, new[] { 15d }, new[] { 900 }, -50).CoreOffsetMHz);
    }

    private static void MeasurementPointHasImmutableJsonContract()
    {
        var point = Point(power: null, validity: MeasurementValidity.Incomplete, invalidReason: "Power missing");
        var copy = JsonSerializer.Deserialize<MeasurementPoint>(JsonSerializer.Serialize(point))!;
        Equal(point, copy);
        Same(null, Select(copy));
        True(typeof(MeasurementPoint).GetProperties().All(property => property.SetMethod is null));
        True(typeof(RunReport).GetProperties().All(property => property.SetMethod is null));
        var missing = JsonSerializer.Deserialize<MeasurementPoint>("{}")!;
        Equal(MeasurementValidity.Unknown, missing.Validity);
        Same(null, Select(missing));
    }

    private static void NonFiniteTelemetrySurvivesJsonWithoutBecomingValid()
    {
        var point = Point(score: double.NaN, power: double.PositiveInfinity, clock: double.NegativeInfinity);
        var copy = JsonSerializer.Deserialize<MeasurementPoint>(JsonSerializer.Serialize(point))!;
        True(double.IsNaN(copy.Score!.Value));
        Equal(double.PositiveInfinity, copy.ActualAveragePowerW!.Value);
        Equal(double.NegativeInfinity, copy.ActualAverageClockMHz!.Value);
        Same(null, Select(copy));
    }

    private static RunReport Report(IReadOnlyList<MeasurementPoint> measurements,
        IReadOnlyList<MeasurementPoint> retests, int formatVersion = RunReport.CurrentFormatVersion)
    {
        var request = new ScanRequest(RunId, OperatingMode.Office, new[] { 15d, 25d }, new[] { 900, 1200 }, 0, TestData.Offset());
        var identity = new ReportIdentity("GM5TGEO", "i5-11400H", "RTX 3050 Laptop",
            "driver-evidence-v1", "interface-evidence-v1", "cpu-v1", "gpu-v1");
        return new RunReport(formatVersion, identity, request, measurements, retests,
            RunStatus.RecoveryFailed, VerificationStatus.Completed, Point(),
            Point(kind: BenchmarkKind.Gpu, workloadVersion: "gpu-v1"),
            new CombinationValidation(VerificationStatus.Completed, Point(score: 90),
                Point(score: 90, kind: BenchmarkKind.Gpu, workloadVersion: "gpu-v1"), "Score dropped, not a calculation error"),
            new RecoveryResult(RecoveryStatus.Conflict, "External settings changed"),
            "Recovery conflict", "Retests complete");
    }

    private static void RunReportCopiesInputsAndRoundTripsStatuses()
    {
        var point = Point();
        var measurements = new List<MeasurementPoint> { point };
        var retests = new List<MeasurementPoint> { point };
        var report = Report(measurements, retests);
        measurements.Clear();
        retests[0] = Point(score: 1);
        retests.Clear();
        Equal(1, report.Measurements.Count);
        Equal(1, report.Retests.Count);
        Same(point, report.Measurements[0]);
        Same(point, report.Retests[0]);
        Throws<NotSupportedException>(() => ((IList<MeasurementPoint>)report.Measurements).Clear());
        Throws<NotSupportedException>(() => ((IList<MeasurementPoint>)report.Retests)[0] = Point());
        var copy = JsonSerializer.Deserialize<RunReport>(JsonSerializer.Serialize(report))!;
        Equal(RunReport.CurrentFormatVersion, copy.FormatVersion);
        Equal(report.Identity, copy.Identity);
        Equal(report.Request.RunId, copy.Request.RunId);
        Equal(report.Measurements[0], copy.Measurements[0]);
        Equal(report.Retests[0], copy.Retests[0]);
        Equal(report.CpuRecommendation, copy.CpuRecommendation);
        Equal(report.GpuRecommendation, copy.GpuRecommendation);
        Equal(VerificationStatus.Completed, copy.RetestStatus);
        Equal(VerificationStatus.Completed, copy.CombinationValidation.Status);
        Equal(90d, copy.CombinationValidation.CpuMeasurement!.Score!.Value);
        Equal(RecoveryStatus.Conflict, copy.Recovery.Status);
        Equal("External settings changed", copy.Recovery.Reason);
        Equal(RunStatus.RecoveryFailed, copy.Status);
        Equal(report.StatusReason, copy.StatusReason);
        Equal(report.RetestReason, copy.RetestReason);
    }

    private static void RunReportRejectsUnsupportedFormatAndNullPoints()
    {
        Throws<ArgumentOutOfRangeException>(() => Report(Array.Empty<MeasurementPoint>(), Array.Empty<MeasurementPoint>(), 3));
        Throws<ArgumentException>(() => Report(new MeasurementPoint[] { null! }, Array.Empty<MeasurementPoint>()));
        Throws<ArgumentException>(() => Report(Array.Empty<MeasurementPoint>(), new MeasurementPoint[] { null! }));
    }

    private static void SelectorRejectsInvalidArguments()
    {
        Throws<ArgumentNullException>(() => SweetSpotSelector.Select(RunId, OperatingMode.Office, BenchmarkKind.Cpu, null!));
        Throws<ArgumentException>(() => SweetSpotSelector.Select(Guid.Empty, OperatingMode.Office, BenchmarkKind.Cpu, Array.Empty<MeasurementPoint>()));
        Throws<ArgumentOutOfRangeException>(() => SweetSpotSelector.Select(RunId, (OperatingMode)999, BenchmarkKind.Cpu, Array.Empty<MeasurementPoint>()));
        Throws<ArgumentOutOfRangeException>(() => SweetSpotSelector.Select(RunId, OperatingMode.Office, (BenchmarkKind)999, Array.Empty<MeasurementPoint>()));
        Throws<ArgumentException>(() => Select(new MeasurementPoint[] { null! }));
    }

    private static void Same(object? expected, object? actual)
    {
        if (!ReferenceEquals(expected, actual))
            throw new InvalidOperationException("Expected the same selected instance (or null).");
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}; actual {actual}.");
    }

    private static void True(bool condition)
    {
        if (!condition)
            throw new InvalidOperationException("Assertion failed.");
    }

    private static TException Throws<TException>(Action action) where TException : Exception
    {
        try { action(); }
        catch (TException exception) { return exception; }
        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }
}
