namespace PerformanceTuner.Core;

public sealed record GcuFileReference(string RelativePath, string Sha256);
public sealed record GcuSessionError(string Stage, string Category, string ExceptionType, string? ScriptFile, int? LineNumber);
public sealed record GcuCpuStageResult(Guid RunId, string PackageSha256, Guid? CaptureId,
    string EvidenceState, string? DiagnosticStatus, string? OriginalRecovery, bool? CleanupConfirmed, bool? Cancelled,
    GamePl1Measurement? Measurement, IReadOnlyList<GcuFileReference> Files, GcuSessionError? SessionError, string? Error)
{
    public string Kind => "gcu_service_diagnostic";
    public bool FormalEligible => false;
    public double? ActualAverageClockMHz => null;
}
public sealed record GcuCpuValidation(bool CpuComplete, bool RecoverySafe, Guid? IndependentRecoveryCheckId, string? Reason)
{
    public bool NoPowerWriteAttempted { get; init; }
    public string? BaselineRejectionReason { get; init; }
}
public sealed record GcuCpuReadResult(GcuCpuStageResult Stage, GcuCpuValidation Validation)
{
    public static GcuCpuReadResult Unverified(Guid runId, string packageSha256)
    {
        const string reason = "后台CPU原件缺失、尚未收尾或核验不通过。";
        return new(new(runId, packageSha256, null, "unverified", null, null, null, null, null, [], null, reason), new(false, false, null, reason));
    }
}
public enum GcuCpuLaunchState { NotStarted, Launched, Unknown }
public sealed record GcuCpuRunOutcome(GcuCpuLaunchState LaunchState, bool ProcessExited, bool Cancelled, GcuCpuReadResult? Evidence, string? Error);
