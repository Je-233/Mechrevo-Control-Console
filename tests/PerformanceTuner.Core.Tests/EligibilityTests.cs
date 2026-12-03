using System.Runtime.CompilerServices;
using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class EligibilityTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
        new (string, Action)[]
        {
            (nameof(CompleteReportAndLowerCombinationScoreAreEligible), CompleteReportAndLowerCombinationScoreAreEligible),
            (nameof(IncompleteOrFailedStatesAreRejected), IncompleteOrFailedStatesAreRejected),
            (nameof(UnknownOrMismatchedIdentityIsRejected), UnknownOrMismatchedIdentityIsRejected),
            (nameof(ForgedRecommendationIsRejected), ForgedRecommendationIsRejected),
            (nameof(MixedScopeVersionOrRequestParametersAreRejected), MixedScopeVersionOrRequestParametersAreRejected),
            (nameof(MissingRetestOrCombinationIsRejected), MissingRetestOrCombinationIsRejected),
            (nameof(ErrorsAndMissingActualTelemetryAreRejected), ErrorsAndMissingActualTelemetryAreRejected),
            (nameof(RetestAggregateCanBeTheRecommendation), RetestAggregateCanBeTheRecommendation),
            (nameof(OrdinaryInvalidTrialDoesNotRejectValidRecommendations), OrdinaryInvalidTrialDoesNotRejectValidRecommendations),
            (nameof(CompletedReportsWithExplicitErrorsRemainRejected), CompletedReportsWithExplicitErrorsRemainRejected),
            (nameof(ReportJsonRoundTripPreservesEligibility), ReportJsonRoundTripPreservesEligibility)
        };

    private static EligibilityResult Validate(RunReport report, OperatingMode mode = OperatingMode.Office,
        ReportIdentity? identity = null, BenchmarkVersions? versions = null, string revision = "fixture-interface-v1") =>
        RecommendationEligibility.Validate(report, mode, identity ?? TestData.Identity,
            versions ?? TestData.Versions, revision);

    private static void Reject(RunReport report)
    {
        var result = Validate(report);
        TestAssert.True(!result.IsEligible && !string.IsNullOrWhiteSpace(result.Reason));
    }

    private static void CompleteReportAndLowerCombinationScoreAreEligible()
    {
        TestAssert.True(Validate(TestData.Report()).IsEligible);
        var report = TestData.Report();
        var low = TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, score: 1);
        TestAssert.True(Validate(TestData.Copy(report, combination: new(VerificationStatus.Completed,
            low, report.CombinationValidation.GpuMeasurement))).IsEligible);
        TestAssert.True(!Validate(report, OperatingMode.Gaming).IsEligible);
    }

    private static void IncompleteOrFailedStatesAreRejected()
    {
        var report = TestData.Report();
        foreach (var status in Enum.GetValues<RunStatus>().Where(s => s != RunStatus.Completed))
            Reject(TestData.Copy(report, status: status));
        foreach (var status in Enum.GetValues<VerificationStatus>().Where(s => s != VerificationStatus.Completed))
        {
            Reject(TestData.Copy(report, retestStatus: status));
            Reject(TestData.Copy(report, combination: new(status, report.CpuRecommendation, report.GpuRecommendation)));
        }
        foreach (var status in Enum.GetValues<RecoveryStatus>().Where(s => s != RecoveryStatus.Restored))
            Reject(TestData.Copy(report, recovery: new(status)));
        Reject(TestData.Copy(report, statusReason: "fixture calculation error"));
        Reject(TestData.Copy(report, retestReason: "fixture safety error"));
        Reject(TestData.Copy(report, recovery: new(RecoveryStatus.Restored, "fixture conflict")));
    }

    private static void UnknownOrMismatchedIdentityIsRejected()
    {
        var report = TestData.Report();
        var identities = new[]
        {
            TestData.Identity with { MachineModel = null }, TestData.Identity with { CpuModel = " " },
            TestData.Identity with { GpuModel = "other" }, TestData.Identity with { OfficialDriverVersion = null },
            TestData.Identity with { HardwareInterfaceVersion = "unknown" },
            TestData.Identity with { CpuWorkloadVersion = "other" }, TestData.Identity with { GpuWorkloadVersion = null }
        };
        foreach (var identity in identities)
        {
            TestAssert.True(!Validate(report, identity: identity).IsEligible);
            Reject(TestData.Copy(report, identity: identity));
        }
        var unknown = new ReportIdentity(null, null, null, null, null, null, null);
        TestAssert.True(!Validate(TestData.Copy(report, identity: unknown), identity: unknown).IsEligible);
        TestAssert.True(!Validate(report, versions: new(null, "fixture-gpu-v1")).IsEligible);
        TestAssert.True(!Validate(report, versions: new("other", "fixture-gpu-v1")).IsEligible);
        TestAssert.True(!Validate(report, revision: " ").IsEligible);
        TestAssert.True(!Validate(report, revision: "other").IsEligible);
    }

    private static void ForgedRecommendationIsRejected()
    {
        var report = TestData.Report();
        Reject(TestData.Copy(report, cpu: TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, power: 1)));
        Reject(TestData.Copy(report, cpu: TestData.Point(Guid.NewGuid(), BenchmarkKind.Cpu)));
        Reject(TestData.Copy(report, cpu: TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, mode: OperatingMode.Turbo)));
        var higherPower = TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, power: 30);
        Reject(TestData.Copy(report, measurements: report.Measurements.Append(higherPower).ToArray(), cpu: higherPower));
    }

    private static void MixedScopeVersionOrRequestParametersAreRejected()
    {
        var report = TestData.Report();
        var invalid = new[]
        {
            TestData.Point(Guid.NewGuid(), BenchmarkKind.Cpu),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, mode: OperatingMode.Gaming),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, version: "other"),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, offset: 1),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, setpoint: 46),
            TestData.Point(report.Request.RunId, (BenchmarkKind)99)
        };
        foreach (var point in invalid)
            Reject(TestData.Copy(report, measurements: report.Measurements.Append(point).ToArray()));
        var request = new ScanRequest(report.Request.RunId, OperatingMode.Office, new double[] { 45, 50 }, new[] { 1200 }, report.Request.CoreOffsetMHz, report.Request.OfficialOffset);
        Reject(TestData.Copy(report, request: request));
    }

    private static void MissingRetestOrCombinationIsRejected()
    {
        var report = TestData.Report();
        Reject(TestData.Copy(report, retests: Array.Empty<MeasurementPoint>()));
        Reject(TestData.Copy(report, retests: new[] { report.CpuRecommendation! }));
        Reject(TestData.Copy(report, measurements: new[] { report.GpuRecommendation! }));
        Reject(TestData.Copy(report, combination: new(VerificationStatus.Completed, null, report.GpuRecommendation)));
        Reject(TestData.Copy(report, combination: new(VerificationStatus.Completed,
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, setpoint: 50), report.GpuRecommendation)));
        Reject(TestData.Copy(report, combination: new(VerificationStatus.Completed,
            report.CpuRecommendation, report.GpuRecommendation, "fixture safety error")));
    }

    private static void ErrorsAndMissingActualTelemetryAreRejected()
    {
        var report = TestData.Report();
        var points = new[]
        {
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, errors: 1),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, reason: "fixture unsafe"),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, validity: MeasurementValidity.Unknown),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, power: null),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, power: double.NaN),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, score: double.PositiveInfinity),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, clock: null),
            TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, temperature: null)
        };
        foreach (var point in points)
        {
            var withUnusedPoint = TestData.Copy(report, measurements: report.Measurements.Append(point).ToArray());
            if (point.ErrorCount != 0) Reject(withUnusedPoint);
            else TestAssert.True(Validate(withUnusedPoint).IsEligible);
            Reject(TestData.Copy(report, cpu: point));
            Reject(TestData.Copy(report, measurements: new[] { point, report.GpuRecommendation! }));
            Reject(TestData.Copy(report, retests: new[] { point, report.GpuRecommendation! }));
            Reject(TestData.Copy(report, combination: new(VerificationStatus.Completed, point, report.GpuRecommendation)));
        }
    }

    private static void RetestAggregateCanBeTheRecommendation()
    {
        var report = TestData.Report();
        var retest = TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, score: 96, power: 9);
        TestAssert.True(Validate(TestData.Copy(report, retests: new[] { retest, report.GpuRecommendation! }, cpu: retest)).IsEligible);
    }

    private static void OrdinaryInvalidTrialDoesNotRejectValidRecommendations()
    {
        var report = TestData.Report();
        var request = new ScanRequest(report.Request.RunId, OperatingMode.Office, new double[] { 40, 45 }, new[] { 1200 }, report.Request.CoreOffsetMHz, report.Request.OfficialOffset);
        var missing = TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, setpoint: 40,
            score: null, power: null, clock: null, validity: MeasurementValidity.Invalid,
            reason: "fixture missing sample; this text is not a structured run-error flag");
        var historical = TestData.Copy(report, request: request,
            measurements: new[] { missing, report.CpuRecommendation!, report.GpuRecommendation! },
            retests: report.Retests.Append(missing).ToArray());
        TestAssert.True(Validate(historical).IsEligible);
        var loaded = JsonSerializer.Deserialize<RunReport>(JsonSerializer.Serialize(historical))!;
        TestAssert.True(Validate(loaded).IsEligible);
        Reject(TestData.Copy(historical, status: RunStatus.Aborted));
        Reject(TestData.Copy(historical, status: RunStatus.Failed, statusReason: "fixture calculation/safety failure"));
        Reject(TestData.Copy(historical, retestStatus: VerificationStatus.Failed));
        Reject(TestData.Copy(historical, measurements: report.Measurements));
    }

    private static void CompletedReportsWithExplicitErrorsRemainRejected()
    {
        var report = TestData.Report();
        var request = new ScanRequest(report.Request.RunId, OperatingMode.Office, new double[] { 40, 45 }, new[] { 1200 }, report.Request.CoreOffsetMHz, report.Request.OfficialOffset);
        foreach (var validity in new[] { MeasurementValidity.Valid, MeasurementValidity.Invalid, MeasurementValidity.Incomplete })
        {
            var error = TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, setpoint: 40,
                errors: 1, validity: validity);
            Reject(TestData.Copy(report, request: request,
                measurements: report.Measurements.Append(error).ToArray()));
            var scan = TestData.Point(report.Request.RunId, BenchmarkKind.Cpu, setpoint: 40);
            Reject(TestData.Copy(report, request: request,
                measurements: report.Measurements.Append(scan).ToArray(), retests: report.Retests.Append(error).ToArray()));
        }
    }
    private static void ReportJsonRoundTripPreservesEligibility()
    {
        var report = TestData.Report();
        var loaded = JsonSerializer.Deserialize<RunReport>(JsonSerializer.Serialize(report))!;
        TestAssert.Equal(report.CpuRecommendation, loaded.CpuRecommendation);
        TestAssert.Equal(report.GpuRecommendation, loaded.GpuRecommendation);
        TestAssert.Equal(report.Request.RunId, loaded.Request.RunId);
        TestAssert.True(Validate(loaded).IsEligible);
    }
}

internal static class TestData
{
    // Resolve the expected project from the compiled test source, independently of the product allowlist.
    internal static string WorkspacePath(string relativePath, [CallerFilePath] string testSource = "")
    {
        string root = Path.GetFullPath(@"..\..", Path.GetDirectoryName(testSource)!);
        return BlenderPaths.Check(JsonStore.AllowedWorkspaceRoot, Path.GetFullPath(relativePath, root), BlenderPaths.IsLink);
    }

    public static readonly ReportIdentity Identity = new("fixture-machine", "fixture-cpu", "fixture-gpu",
        "fixture-driver-v1", "fixture-interface-v1", "fixture-cpu-v1", "fixture-gpu-v1");
    public static readonly BenchmarkVersions Versions = new("fixture-cpu-v1", "fixture-gpu-v1");

    // Fixture identity only: never a verified mapping for the local official console.
    public static OfficialOffsetEvidence Offset(OperatingMode mode = OperatingMode.Office, int offset = 0) =>
        new(mode, $"fixture-only-profile-{mode}", "fixture-only-source", "fixture-only-protocol-v1", offset);

    public static MeasurementPoint Point(Guid run, BenchmarkKind kind, OperatingMode mode = OperatingMode.Office,
        double? score = 100, double? power = 10, double? clock = 3000, double? temperature = 70,
        double? setpoint = null, int offset = 0, int errors = 0, string? reason = null,
        MeasurementValidity validity = MeasurementValidity.Valid, string? version = null) =>
        new(run, mode, kind, setpoint ?? (kind == BenchmarkKind.Gpu ? 1200 : 45), offset,
            score, power, clock, temperature, errors, validity, reason,
            version ?? (kind == BenchmarkKind.Gpu ? Versions.Gpu : Versions.Cpu));

    public static RunReport Report(OperatingMode mode = OperatingMode.Office)
    {
        var run = Guid.NewGuid();
        var cpu = Point(run, BenchmarkKind.Cpu, mode);
        var gpu = Point(run, BenchmarkKind.Gpu, mode);
        return new(RunReport.CurrentFormatVersion, Identity, new(run, mode, new double[] { 45 }, new[] { 1200 }, 0, Offset(mode)),
            new[] { cpu, gpu }, new[] { cpu, gpu }, RunStatus.Completed, VerificationStatus.Completed,
            cpu, gpu, new(VerificationStatus.Completed, cpu, gpu), new(RecoveryStatus.Restored));
    }

    public static RunReport Copy(RunReport report, ReportIdentity? identity = null, ScanRequest? request = null,
        IReadOnlyList<MeasurementPoint>? measurements = null, IReadOnlyList<MeasurementPoint>? retests = null,
        RunStatus? status = null, VerificationStatus? retestStatus = null, MeasurementPoint? cpu = null,
        CombinationValidation? combination = null, RecoveryResult? recovery = null,
        string? statusReason = null, string? retestReason = null) =>
        new(report.FormatVersion, identity ?? report.Identity, request ?? report.Request, measurements ?? report.Measurements,
            retests ?? report.Retests, status ?? report.Status, retestStatus ?? report.RetestStatus,
            cpu ?? report.CpuRecommendation, report.GpuRecommendation, combination ?? report.CombinationValidation,
            recovery ?? report.Recovery, statusReason, retestReason);
}

