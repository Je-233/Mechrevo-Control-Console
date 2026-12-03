namespace PerformanceTuner.Core;

public sealed record BenchmarkVersions(string? Cpu, string? Gpu);
public sealed record EligibilityResult(bool IsEligible, string? Reason = null);

public static class RecommendationEligibility
{
    public static EligibilityResult Validate(RunReport? report, OperatingMode mode,
        ReportIdentity? currentIdentity, BenchmarkVersions? benchmarkVersion, string? capabilityRevision)
    {
        if (report is null) return Reject("Report is missing.");
        if (!Enum.IsDefined(mode) || report.Request.Mode != mode) return Reject("Mode does not match.");
        var source = SourceProblem(report.Identity, currentIdentity, benchmarkVersion, capabilityRevision);
        if (source is not null) return Reject(source);
        if (report.FormatVersion != RunReport.CurrentFormatVersion) return Reject("Unsupported report format.");
        if (report.Request.OfficialOffset is null) return Reject("Verified official offset provenance is missing.");
        if (report.Status != RunStatus.Completed || HasReason(report.StatusReason)) return Reject("Run is not cleanly completed.");
        if (report.RetestStatus != VerificationStatus.Completed || HasReason(report.RetestReason))
            return Reject("Retests are not cleanly completed.");
        if (report.CombinationValidation.Status != VerificationStatus.Completed || HasReason(report.CombinationValidation.Reason))
            return Reject("Combination is not cleanly completed.");
        if (report.Recovery.Status != RecoveryStatus.Restored || HasReason(report.Recovery.Reason))
            return Reject("Recovery is not cleanly restored.");
        if (report.Request.CpuPowerLimitsW.Count == 0 || report.Request.GpuLockedClocksMHz.Count == 0)
            return Reject("Both scan plans are required.");

        var points = report.Measurements.Concat(report.Retests).ToArray();
        foreach (var point in points)
        {
            var problem = ScopeProblem(point, report.Request, report.Identity);
            if (problem is not null) return Reject(problem);
        }
        foreach (var setpoint in report.Request.CpuPowerLimitsW)
            if (!report.Measurements.Any(p => p.BenchmarkKind == BenchmarkKind.Cpu && p.Setpoint == setpoint))
                return Reject("A requested CPU scan setpoint is missing.");
        foreach (var setpoint in report.Request.GpuLockedClocksMHz)
            if (!report.Measurements.Any(p => p.BenchmarkKind == BenchmarkKind.Gpu && p.Setpoint == setpoint))
                return Reject("A requested GPU scan setpoint is missing.");

        foreach (var kind in Enum.GetValues<BenchmarkKind>())
        {
            var recommendation = kind == BenchmarkKind.Cpu ? report.CpuRecommendation : report.GpuRecommendation;
            if (recommendation is null || recommendation.BenchmarkKind != kind)
                return Reject($"{kind} recommendation is missing or has the wrong kind.");
            var problem = PointProblem(recommendation, report.Request, report.Identity);
            if (problem is not null) return Reject(problem);
            if (!report.Measurements.Any(p => SameParameters(p, recommendation) && PointProblem(p, report.Request, report.Identity) is null)
                || !report.Retests.Any(p => SameParameters(p, recommendation) && PointProblem(p, report.Request, report.Identity) is null))
                return Reject($"{kind} recommendation lacks a matching scan and retest.");
            try
            {
                // Entries already represent aggregate windows; do not invent weights or require identical scan/retest telemetry.
                var selected = SweetSpotSelector.Select(report.Request.RunId, mode, kind, points);
                if (selected != recommendation) return Reject($"{kind} recommendation differs from the recorded effective selection.");
            }
            catch (ArgumentException exception) { return Reject(exception.Message); }
            var combined = kind == BenchmarkKind.Cpu ? report.CombinationValidation.CpuMeasurement : report.CombinationValidation.GpuMeasurement;
            if (combined is null || !SameParameters(combined, recommendation))
                return Reject($"{kind} combination parameters differ from the recommendation.");
            problem = PointProblem(combined, report.Request, report.Identity);
            if (problem is not null) return Reject(problem);
        }
        return new(true);
    }

    public static string? SourceProblem(ReportIdentity? identity, ReportIdentity? current,
        BenchmarkVersions? versions, string? revision)
    {
        (string Name, string? Recorded, string? Current, string? Expected)[] fields =
        [
            ("整机型号", identity?.MachineModel, current?.MachineModel, current?.MachineModel),
            ("CPU 型号", identity?.CpuModel, current?.CpuModel, current?.CpuModel),
            ("GPU 型号", identity?.GpuModel, current?.GpuModel, current?.GpuModel),
            ("官方驱动版本", identity?.OfficialDriverVersion, current?.OfficialDriverVersion, current?.OfficialDriverVersion),
            ("控制接口版本", identity?.HardwareInterfaceVersion, current?.HardwareInterfaceVersion, revision),
            ("CPU 负载版本", identity?.CpuWorkloadVersion, current?.CpuWorkloadVersion, versions?.Cpu),
            ("GPU 负载版本", identity?.GpuWorkloadVersion, current?.GpuWorkloadVersion, versions?.Gpu)
        ];
        var missing = fields.Where(f => Unknown(f.Recorded) || Unknown(f.Current) || Unknown(f.Expected)).Select(f => f.Name).ToArray();
        if (missing.Length != 0) return $"缺少可核实的{string.Join("、", missing)}。";
        var changed = fields.Where(f => f.Recorded != f.Current || f.Current != f.Expected).Select(f => f.Name).ToArray();
        return changed.Length == 0 ? null : $"来源不匹配：{string.Join("、", changed)}。";
    }

    private static bool Unknown(string? value) => string.IsNullOrWhiteSpace(value)
        || value.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase);
    private static bool HasReason(string? value) => !string.IsNullOrWhiteSpace(value);
    private static EligibilityResult Reject(string reason) => new(false, reason);

    private static bool SameParameters(MeasurementPoint left, MeasurementPoint right) =>
        left.RunId == right.RunId && left.Mode == right.Mode && left.BenchmarkKind == right.BenchmarkKind
        && left.Setpoint == right.Setpoint && left.CoreOffsetMHz == right.CoreOffsetMHz
        && string.Equals(left.WorkloadVersion, right.WorkloadVersion, StringComparison.Ordinal);

    private static string? ScopeProblem(MeasurementPoint point, ScanRequest request, ReportIdentity identity)
    {
        if (point.RunId != request.RunId || point.Mode != request.Mode || !Enum.IsDefined(point.BenchmarkKind))
            return "Measurement scope does not match the requested run/mode/benchmark.";
        var version = point.BenchmarkKind == BenchmarkKind.Cpu ? identity.CpuWorkloadVersion : identity.GpuWorkloadVersion;
        if (!string.Equals(point.WorkloadVersion, version, StringComparison.Ordinal)) return "Measurement workload version does not match.";
        if (point.CoreOffsetMHz != request.CoreOffsetMHz
            || (point.BenchmarkKind == BenchmarkKind.Cpu ? !request.CpuPowerLimitsW.Contains(point.Setpoint)
                : !request.GpuLockedClocksMHz.Any(c => c == point.Setpoint)))
            return "Measurement parameters do not match the request.";
        if (point.ErrorCount != 0) return "Measurement has a nonzero explicit error count.";
        return null;
    }

    private static string? PointProblem(MeasurementPoint point, ScanRequest request, ReportIdentity identity)
    {
        var scope = ScopeProblem(point, request, identity);
        if (scope is not null) return scope;
        if (point.Validity != MeasurementValidity.Valid || HasReason(point.InvalidReason))
            return "Measurement is not a valid recommendation/support/combination candidate.";
        if (!Positive(point.Score) || !Positive(point.ActualAveragePowerW) || !Positive(point.ActualAverageClockMHz)
            || point.MaxTemperatureC is not double temperature || !double.IsFinite(temperature))
            return "Required actual telemetry is missing or non-finite/non-positive.";
        return null;
    }

    private static bool Positive(double? value) => value is double number && double.IsFinite(number) && number > 0;
}


