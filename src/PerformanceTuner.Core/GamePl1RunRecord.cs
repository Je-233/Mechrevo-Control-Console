namespace PerformanceTuner.Core;

public sealed record BlenderScoreCall(Guid RunId, Guid CaptureId, string Phase, int Index,
    string Pipe, string SceneChecksum, int ProcessId);
public sealed record BlenderScoreInterval(double StartSeconds, double EndSeconds, long StartQpc, long EndQpc, long QpcFrequency);
public sealed record BlenderSceneScoreTiming(BlenderScoreCall? Call, BlenderScoreInterval? Interval, string? CounterCoverage, string? Issue);

public sealed record GamePl1SceneMeasurement(string Scene, double? SamplesPerMinute,
    double? RenderAveragePackagePowerW, string? RenderStatus)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BlenderSceneScoreTiming? ScoreTiming { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CpuClockWindowEvidence? ClockEvidence { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CpuScoreEnergyEvidence? ScoreEnergy { get; init; }
    public double? ActualAverageClockMHz => SamplesPerMinute is > 0 && RenderStatus == "complete"
        ? ClockEvidence?.CalculateAverageClockMHz(ScoreTiming) : null;
    public double? ScoreWindowAveragePackagePowerW => ActualAverageClockMHz.HasValue ? ClockEvidence?.PowerWindow.AveragePowerW : null;
}
public sealed record GamePl1RoundMeasurement(string Phase, int Index, string Status,
    double? TotalSamplesPerMinute, double? AveragePackagePowerW, double? MeanTemperatureC,
    int? MaximumTemperatureC, IReadOnlyList<GamePl1SceneMeasurement> Scenes)
{
    public BlenderThermalStop? ThermalStop { get; init; }
}
public sealed record GamePl1Measurement(string Status, bool Cancelled, string? ManifestPath,
    IReadOnlyList<GamePl1RoundMeasurement> Rounds, double? MeanSamplesPerMinute, IReadOnlyList<string> Errors)
{
    public BlenderThermalPolicy? ThermalPolicy { get; init; }
}
public sealed record GamePl1RunRecord(Guid RunId, Guid? CaptureId, double RequestedPowerLimitW,
    GamePl1SettingsEvidence? SettingsEvidence, IReadOnlyList<GamePl1Observation> Observations,
    GamePl1Measurement? Measurement, string ResultPath)
{
    public bool ControlVerified => SettingsEvidence?.Verified == true;
    public bool FormalEligible => false;
}

