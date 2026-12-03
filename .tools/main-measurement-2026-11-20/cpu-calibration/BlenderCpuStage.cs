using System.Globalization;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal enum BlenderCpuStagePhase { Scan, CandidateRetest, CombinedValidation }

internal sealed record BlenderCpuStageContext(Guid RunId, OperatingMode Mode, double RequestedPowerLimitW,
    BlenderCpuStagePhase Stage, int MeasurementIndex)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GamePl1SettingsEvidence? SettingsEvidence { get; init; }
    public bool ScoreClock { get; init; }
    public string WorkloadId => ScoreClock ? BlenderCpuStage.ScoreClockWorkloadId : BlenderCpuStage.WorkloadId;
    public bool ControlVerified => Mode == OperatingMode.Gaming && RequestedPowerLimitW == 75 && SettingsEvidence is { Verified: true };
    public bool FormalEligible => false;
    public double? ActualAverageClockMHz => null;
    public string ProfileLabel => Mode switch
    {
        OperatingMode.Office => "办公",
        OperatingMode.Gaming => "游戏",
        OperatingMode.Turbo => "狂飙",
        _ => throw new ArgumentOutOfRangeException(nameof(Mode))
    };
}

public static class BlenderCpuStage
{
    public static string WorkloadId => "blender-cpu-5.2.0-three-scenes-4w3s-v1";
    public const string ScoreClockWorkloadId = "blender-cpu-5.2.0-three-scenes-4w3s-score-clock-v1";
    internal const string CaptureFlag = "--capture-blender-cpu-stage";
    internal const string ReadFlag = "--read-blender-cpu-stage";

    internal static bool TryParse(string[] args, out BlenderCpuStageContext? context)
    {
        context = null;
        if (args is not { Length: 11 or 12 } || (args.Length == 12 && args[11] != "--score-clock")
            || args[0] != CaptureFlag || args[1] != "--run-id"
            || args[3] != "--mode" || args[5] != "--cpu-power-w" || args[7] != "--stage"
            || args[9] != "--measurement-index"
            || !Guid.TryParse(args[2], out var runId) || runId == Guid.Empty
            || args[4] is not ("Office" or "Gaming" or "Turbo")
            || !double.TryParse(args[6], NumberStyles.Float, CultureInfo.InvariantCulture, out double power)
            || !double.IsFinite(power) || power <= 0
            || args[8] is not ("scan" or "candidate-retest" or "combined-validation")
            || !int.TryParse(args[10], NumberStyles.None, CultureInfo.InvariantCulture, out int index) || index <= 0)
            return false;
        context = new(runId, Enum.Parse<OperatingMode>(args[4]), power, args[8] switch
        {
            "scan" => BlenderCpuStagePhase.Scan,
            "candidate-retest" => BlenderCpuStagePhase.CandidateRetest,
            _ => BlenderCpuStagePhase.CombinedValidation
        }, index) { ScoreClock = args.Length == 12 };
        return true;
    }
}
