namespace PerformanceTuner.Core;

public sealed record GcuFullCpuReadResult(GcuFullCpuIdentity Identity, string InputFingerprint, GcuCpuReadResult Cpu)
{
    public GcuFullCpuRunFacts? RunFacts { get; init; }
}

public sealed record GcuFullCpuRunFacts(int? InitialTemperatureC, DateTimeOffset? LaunchClaimedUtc,
    DateTimeOffset? CaptureStartedUtc, DateTimeOffset? CaptureEndedUtc, DateTimeOffset? ControlFinishedUtc);
