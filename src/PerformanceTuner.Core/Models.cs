using System.Text.Json.Serialization;

namespace PerformanceTuner.Core;

// These are logical modes, not official API mode IDs.
public enum OperatingMode { Office, Gaming, Turbo }
public enum BenchmarkKind { Cpu, Gpu }
public enum MeasurementValidity { Unknown, Valid, Invalid, Incomplete }
public enum RunStatus { NotStarted, Running, Completed, Stopped, Aborted, Failed, RecoveryFailed }
public enum VerificationStatus { NotRun, Incomplete, Completed, Failed }
public enum RecoveryStatus { NotAttempted, Unavailable, Restored, Conflict, Failed }

public sealed record ScanRequest
{
    public Guid RunId { get; }
    public OperatingMode Mode { get; }
    public IReadOnlyList<double> CpuPowerLimitsW { get; }
    public IReadOnlyList<int> GpuLockedClocksMHz { get; }
    public int CoreOffsetMHz { get; }
    public OfficialOffsetEvidence? OfficialOffset { get; }

    [JsonConstructor]
    public ScanRequest(Guid runId, OperatingMode mode, IReadOnlyList<double> cpuPowerLimitsW,
        IReadOnlyList<int> gpuLockedClocksMHz, int coreOffsetMHz = 0, OfficialOffsetEvidence? officialOffset = null)
    {
        ModelGuard.ValidateScope(runId, mode);
        var powers = ModelGuard.Copy(cpuPowerLimitsW, nameof(cpuPowerLimitsW));
        var clocks = ModelGuard.Copy(gpuLockedClocksMHz, nameof(gpuLockedClocksMHz));
        if (powers.Any(value => !double.IsFinite(value) || value <= 0))
            throw new ArgumentException("CPU power setpoints must be finite and positive.", nameof(cpuPowerLimitsW));
        if (clocks.Any(value => value <= 0))
            throw new ArgumentException("GPU clock setpoints must be positive.", nameof(gpuLockedClocksMHz));
        if (officialOffset is not null && (officialOffset.Mode != mode || officialOffset.CoreOffsetMHz != coreOffsetMHz))
            throw new ArgumentException("Official offset provenance must match the request mode and offset.", nameof(officialOffset));
        RunId = runId;
        Mode = mode;
        CpuPowerLimitsW = powers;
        GpuLockedClocksMHz = clocks;
        CoreOffsetMHz = coreOffsetMHz;
        OfficialOffset = officialOffset;
    }
}

// Raw rejected observations remain representable; the selector decides eligibility.
public sealed record MeasurementPoint
{
    public Guid RunId { get; }
    public OperatingMode Mode { get; }
    public BenchmarkKind BenchmarkKind { get; }
    [JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
    public double Setpoint { get; }
    public int CoreOffsetMHz { get; }
    [JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
    public double? Score { get; }
    [JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
    public double? ActualAveragePowerW { get; }
    [JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
    public double? ActualAverageClockMHz { get; }
    [JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
    public double? MaxTemperatureC { get; }
    public int ErrorCount { get; }
    public MeasurementValidity Validity { get; }
    public string? InvalidReason { get; }
    public string? WorkloadVersion { get; }

    [JsonConstructor]
    public MeasurementPoint(Guid runId, OperatingMode mode, BenchmarkKind benchmarkKind,
        double setpoint, int coreOffsetMHz, double? score, double? actualAveragePowerW,
        double? actualAverageClockMHz, double? maxTemperatureC, int errorCount,
        MeasurementValidity validity, string? invalidReason, string? workloadVersion)
    {
        RunId = runId;
        Mode = mode;
        BenchmarkKind = benchmarkKind;
        Setpoint = setpoint;
        CoreOffsetMHz = coreOffsetMHz;
        Score = score;
        ActualAveragePowerW = actualAveragePowerW;
        ActualAverageClockMHz = actualAverageClockMHz;
        MaxTemperatureC = maxTemperatureC;
        ErrorCount = errorCount;
        Validity = validity;
        InvalidReason = invalidReason;
        WorkloadVersion = workloadVersion;
    }
}

public sealed record ReportIdentity(
    string? MachineModel,
    string? CpuModel,
    string? GpuModel,
    string? OfficialDriverVersion,
    string? HardwareInterfaceVersion,
    string? CpuWorkloadVersion,
    string? GpuWorkloadVersion);

public sealed record CombinationValidation(
    VerificationStatus Status,
    MeasurementPoint? CpuMeasurement,
    MeasurementPoint? GpuMeasurement,
    string? Reason = null);

public sealed record RecoveryResult(RecoveryStatus Status, string? Reason = null);

public sealed record RunReport
{
    public const int CurrentFormatVersion = 2;
    public int FormatVersion { get; }
    public ReportIdentity Identity { get; }
    public ScanRequest Request { get; }
    public IReadOnlyList<MeasurementPoint> Measurements { get; }
    public IReadOnlyList<MeasurementPoint> Retests { get; }
    public RunStatus Status { get; }
    public VerificationStatus RetestStatus { get; }
    public MeasurementPoint? CpuRecommendation { get; }
    public MeasurementPoint? GpuRecommendation { get; }
    public CombinationValidation CombinationValidation { get; }
    public RecoveryResult Recovery { get; }
    public string? StatusReason { get; }
    public string? RetestReason { get; }

    [JsonConstructor]
    public RunReport(int formatVersion, ReportIdentity identity, ScanRequest request,
        IReadOnlyList<MeasurementPoint> measurements, IReadOnlyList<MeasurementPoint> retests,
        RunStatus status, VerificationStatus retestStatus, MeasurementPoint? cpuRecommendation,
        MeasurementPoint? gpuRecommendation, CombinationValidation combinationValidation,
        RecoveryResult recovery, string? statusReason = null, string? retestReason = null)
    {
        if (formatVersion is not (1 or CurrentFormatVersion))
            throw new ArgumentOutOfRangeException(nameof(formatVersion), formatVersion, "Only report format versions 1 and 2 are supported.");
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(combinationValidation);
        ArgumentNullException.ThrowIfNull(recovery);
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));
        if (!Enum.IsDefined(retestStatus))
            throw new ArgumentOutOfRangeException(nameof(retestStatus));
        if (!Enum.IsDefined(combinationValidation.Status))
            throw new ArgumentOutOfRangeException(nameof(combinationValidation));
        if (!Enum.IsDefined(recovery.Status))
            throw new ArgumentOutOfRangeException(nameof(recovery));
        if (formatVersion == CurrentFormatVersion && request.OfficialOffset is null
            && (status is not (RunStatus.NotStarted or RunStatus.Failed) || cpuRecommendation is not null || gpuRecommendation is not null))
            throw new ArgumentException("A v2 report without official offset provenance must be unstarted/failed without recommendations.", nameof(request));
        FormatVersion = formatVersion;
        Identity = identity;
        Request = request;
        Measurements = ModelGuard.Copy(measurements, nameof(measurements));
        Retests = ModelGuard.Copy(retests, nameof(retests));
        Status = status;
        RetestStatus = retestStatus;
        CpuRecommendation = cpuRecommendation;
        GpuRecommendation = gpuRecommendation;
        CombinationValidation = combinationValidation;
        Recovery = recovery;
        StatusReason = statusReason;
        RetestReason = retestReason;
    }
}

internal static class ModelGuard
{
    internal static void ValidateScope(Guid runId, OperatingMode mode)
    {
        if (runId == Guid.Empty)
            throw new ArgumentException("Run ID must not be empty.", nameof(runId));
        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode));
    }

    internal static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> values, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(values, parameterName);
        var copy = values.ToArray();
        if (copy.Any(value => value is null))
            throw new ArgumentException("Collections must not contain null entries.", parameterName);
        return Array.AsReadOnly(copy);
    }
}
