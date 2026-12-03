using System.Text.Json.Serialization;

namespace PerformanceTuner.Core;

public sealed record ModeConfiguration
{
    public OperatingMode Mode { get; }
    public IReadOnlyList<double> CpuPowerLimitsW { get; }
    public IReadOnlyList<int> GpuLockedClocksMHz { get; }
    public int CoreOffsetMHz { get; }
    public Guid? EnabledRunId { get; }

    [JsonConstructor]
    public ModeConfiguration(OperatingMode mode, IReadOnlyList<double> cpuPowerLimitsW,
        IReadOnlyList<int> gpuLockedClocksMHz, int coreOffsetMHz = 0, Guid? enabledRunId = null)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        var powers = ModelGuard.Copy(cpuPowerLimitsW, nameof(cpuPowerLimitsW));
        var clocks = ModelGuard.Copy(gpuLockedClocksMHz, nameof(gpuLockedClocksMHz));
        if (powers.Any(p => !double.IsFinite(p) || p <= 0) || clocks.Any(c => c <= 0))
            throw new ArgumentException("Scan setpoints must be finite and positive.");
        if (enabledRunId == Guid.Empty) throw new ArgumentException("Enabled run ID must not be empty.");
        Mode = mode;
        CpuPowerLimitsW = powers;
        GpuLockedClocksMHz = clocks;
        CoreOffsetMHz = coreOffsetMHz;
        EnabledRunId = enabledRunId;
    }
}

public sealed record ModeSettings
{
    public const int CurrentFormatVersion = 1;
    public int FormatVersion { get; }
    public IReadOnlyList<ModeConfiguration> Modes { get; }

    [JsonConstructor]
    public ModeSettings(int formatVersion, IReadOnlyList<ModeConfiguration> modes)
    {
        if (formatVersion != CurrentFormatVersion) throw new ArgumentOutOfRangeException(nameof(formatVersion));
        var copy = ModelGuard.Copy(modes, nameof(modes));
        if (copy.Count != 3 || copy.Select(m => m.Mode).Distinct().Count() != 3)
            throw new ArgumentException("Settings must contain Office, Gaming and Turbo exactly once.", nameof(modes));
        FormatVersion = formatVersion;
        Modes = copy;
    }

    public static ModeSettings CreateDefault() => new(1, Enum.GetValues<OperatingMode>()
        .Select(mode => new ModeConfiguration(mode, Array.Empty<double>(), Array.Empty<int>())).ToArray());

    public ModeSettings WithMode(ModeConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return new(FormatVersion, Modes.Select(m => m.Mode == configuration.Mode ? configuration : m).ToArray());
    }
}

public sealed record RecoveryRecord
{
    public const int CurrentFormatVersion = 1;
    public int FormatVersion { get; }
    public Guid RunId { get; }
    public OperatingMode Mode { get; }
    public ReportIdentity Identity { get; }
    // Opaque adapter evidence, never manufactured hardware values or an executable restoration command.
    public string? OriginalState { get; }
    public string? AppliedState { get; }
    public RecoveryResult Result { get; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ConfirmedNoWrite { get; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ReportInvalidReason { get; }

    [JsonConstructor]
    public RecoveryRecord(int formatVersion, Guid runId, OperatingMode mode, ReportIdentity identity,
        string? originalState, string? appliedState, RecoveryResult result, bool confirmedNoWrite = false,
        string? reportInvalidReason = null)
    {
        if (formatVersion != CurrentFormatVersion) throw new ArgumentOutOfRangeException(nameof(formatVersion));
        ModelGuard.ValidateScope(runId, mode);
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(result);
        if (!Enum.IsDefined(result.Status)) throw new ArgumentOutOfRangeException(nameof(result));
        if (confirmedNoWrite && (result.Status != RecoveryStatus.NotAttempted
            || !string.IsNullOrWhiteSpace(result.Reason) || !string.IsNullOrWhiteSpace(appliedState)))
            throw new ArgumentException("确认未写入的记录应为未尝试恢复，且没有恢复原因和已应用状态。", nameof(confirmedNoWrite));
        FormatVersion = formatVersion;
        RunId = runId;
        Mode = mode;
        Identity = identity;
        OriginalState = originalState;
        AppliedState = appliedState;
        Result = result;
        ConfirmedNoWrite = confirmedNoWrite;
        ReportInvalidReason = reportInvalidReason;
    }
}
