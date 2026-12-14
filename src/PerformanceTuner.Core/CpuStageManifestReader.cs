using System.Text.Json;

namespace PerformanceTuner.Core;

public sealed record CpuDiagnosticSource(string Kind, Guid RunId, string EvidenceRelativePath, string EvidenceSha256);
public sealed record CpuStageManifestRead(Guid RunId, Guid? CaptureId, OperatingMode Mode, double RequestedPowerLimitW,
    string Stage, int MeasurementIndex, string ProfileLabel, string WorkloadId, bool ScoreClock,
    GamePl1SettingsEvidence? SettingsEvidence, CpuDiagnosticSource? DiagnosticSource, GamePl1Measurement Measurement, bool Complete);

public static class CpuStageManifestReader
{
    public static CpuStageManifestRead ReadFull(JsonElement manifest, string manifestPath, GcuFullCpuKind kind)
        => ReadCore(manifest, manifestPath, GcuFullCpuContract.ForPower(kind switch
        { GcuFullCpuKind.Gaming60 => 60, GcuFullCpuKind.Gaming75 => 75, _ => throw new JsonException("Unknown full CPU kind.") }));
    public const string WorkloadId = "blender-cpu-5.2.0-three-scenes-4w3s-v1";
    public const string ScoreClockWorkloadId = "blender-cpu-5.2.0-three-scenes-4w3s-score-clock-v1";
    private static readonly string[] SceneNames = ["monster", "junkshop", "classroom"];
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static CpuStageManifestRead Read(JsonElement manifest, string manifestPath) => ReadCore(manifest, manifestPath, null);

    private static CpuStageManifestRead ReadCore(JsonElement manifest, string manifestPath, GcuFullCpuIdentity? full)
    {
        if (manifest.GetProperty("schemaVersion").GetInt32() != 1) throw new JsonException("Unknown manifest schemaVersion.");
        var trace = manifest.GetProperty("captureTrace");
        var identity = trace.GetProperty("stageContext");
        var settings = Optional<GamePl1SettingsEvidence>(identity, "settingsEvidence");
        if (settings is not null && identity.GetProperty("settingsEvidence").TryGetProperty("verified", out var verified)
            && verified.GetBoolean() != settings.Verified)
            throw new JsonException("CPU settings verification conflicts with raw readbacks.");
        Guid runId = identity.GetProperty("runId").GetGuid();
        Guid? capture = trace.TryGetProperty("captureId", out var savedCapture) && savedCapture.ValueKind == JsonValueKind.String
            && Guid.TryParse(savedCapture.GetString(), out var parsed) && parsed != Guid.Empty ? parsed : null;
        var mode = Text(identity, "mode") switch
        {
            "office" => OperatingMode.Office, "gaming" => OperatingMode.Gaming, "turbo" => OperatingMode.Turbo,
            _ => throw new JsonException("Unknown CPU stage mode.")
        };
        string profile = mode switch { OperatingMode.Office => "办公", OperatingMode.Gaming => "游戏", _ => "狂飙" };
        double power = Number(identity.GetProperty("requestedPowerLimitW"), true);
        string stage = Text(identity, "stage");
        if (stage is not ("scan" or "candidateRetest" or "combinedValidation")) throw new JsonException("Unknown CPU stage phase.");
        int index = identity.GetProperty("measurementIndex").GetInt32();
        bool scoreClock = identity.TryGetProperty("scoreClock", out var clock) && clock.GetBoolean();
        string workload = full?.Workload ?? (scoreClock ? ScoreClockWorkloadId : WorkloadId);
        var source = Optional<CpuDiagnosticSource>(identity, "diagnosticSource");
        if (source is not null && (source.Kind != "gcu_service_diagnostic" || source.RunId != runId
            || string.IsNullOrWhiteSpace(source.EvidenceRelativePath) || Path.IsPathRooted(source.EvidenceRelativePath)
            || source.EvidenceSha256 is not { Length: 64 } || !source.EvidenceSha256.All(Uri.IsHexDigit) || settings is not null))
            throw new JsonException("Invalid or conflicting GCU diagnostic source.");
        bool control = source is null && mode == OperatingMode.Gaming && power == 75 && settings is { Verified: true };
        if (full is not null && (Text(identity, "measurementKind") != full.KindName || power != full.Power || mode != OperatingMode.Gaming
            || stage != "scan" || index != 1 || !scoreClock || source is null || trace.TryGetProperty("monsterProbe", out var probe) && probe.ValueKind != JsonValueKind.Null))
            throw new JsonException("Full CPU manifest identity conflicts with its measurement kind.");
        if (runId == Guid.Empty || index <= 0 || Text(identity, "workloadId") != workload
            || Text(identity, "profileLabel") != profile || Text(trace, "confirmedProfile") != profile
            || identity.GetProperty("controlVerified").GetBoolean() != control || identity.GetProperty("formalEligible").GetBoolean()
            || identity.GetProperty("actualAverageClockMHz").ValueKind != JsonValueKind.Null)
            throw new JsonException("Missing or conflicting CPU stage identity/availability fields.");

        string status = Text(trace, "status");
        if (status is not ("capture_completed" or "capture_incomplete")) throw new JsonException("Unknown capture status.");
        bool cancelled = trace.GetProperty("cancelled").GetBoolean();
        var errors = trace.GetProperty("errors").EnumerateArray().Select(e => e.GetString() ?? throw new JsonException("Invalid trace error.")).ToArray();
        var policy = Optional<BlenderThermalPolicy>(trace, "thermalPolicy");
        if (policy is not null && (string.IsNullOrEmpty(policy.Version) || string.IsNullOrEmpty(policy.MonitoringScope)
            || policy.MaximumStartingTemperatureCelsius <= 0 || policy.InstantStopTemperatureCelsius <= 0
            || policy.SustainedTemperatureCelsius.HasValue != policy.SustainedDurationMilliseconds.HasValue
            || policy.SustainedTemperatureCelsius <= 0 || policy.SustainedDurationMilliseconds <= 0))
            throw new JsonException("Invalid sustained thermal policy.");
        bool telemetry = trace.TryGetProperty("renderTelemetry", out var savedTelemetry) && savedTelemetry.ValueKind != JsonValueKind.Null;
        if (telemetry && Text(savedTelemetry, "scope") != "render-call-with-synchronization")
            throw new JsonException("Unknown render telemetry scope.");
        var rounds = new List<GamePl1RoundMeasurement>();
        int previousOrdinal = -1;
        bool allComplete = true;
        foreach (var suite in trace.GetProperty("suites").EnumerateArray())
        {
            string phase = Text(suite, "phase");
            int roundIndex = suite.GetProperty("index").GetInt32();
            int max = phase switch { "warmup" => 4, "scoring" => 3, _ => throw new JsonException("Unknown round phase.") };
            int ordinal = phase == "warmup" ? roundIndex - 1 : roundIndex + 3;
            if (roundIndex <= 0 || roundIndex > max || ordinal <= previousOrdinal)
                throw new JsonException("Conflicting, duplicate or out-of-order round identity.");
            previousOrdinal = ordinal;
            if (Text(suite, "confirmedProfile") != profile) throw new JsonException("Round profile conflicts with stage mode.");
            string roundStatus = Text(suite, "status");
            var scenes = new List<GamePl1SceneMeasurement>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            JsonElement[] windows = suite.TryGetProperty("renderWindows", out var savedWindows) && savedWindows.ValueKind != JsonValueKind.Null
                ? savedWindows.EnumerateArray().ToArray() : [];
            if (telemetry)
                foreach (var window in windows)
                {
                    if (Text(window, "scope") != "render-call-with-synchronization" || Text(window, "powerScope") != "energy-snapshots-bracketing-render-call"
                        || window.GetProperty("actualAverageClockMHz").ValueKind != JsonValueKind.Null)
                        throw new JsonException("Invalid render telemetry identity or clock.");
                    string? name = window.GetProperty("scene").GetString();
                    if (name is not null && !SceneNames.Contains(name, StringComparer.Ordinal)) throw new JsonException("Unknown render scene.");
                    if (name is null) _ = Text(window, "sceneCacheKey");
                    if (Text(window, "status") is not ("complete" or "incomplete")) throw new JsonException("Unknown render window status.");
                    _ = window.GetProperty("error").GetString();
                    _ = NullableNumber(window.GetProperty("averagePackagePowerW"));
                }
            CpuFullEnergyTrace? energy = null;
            string? energyIssue = null;
            bool hasEnergy = suite.TryGetProperty("fullEnergy", out var savedEnergy)
                && savedEnergy.ValueKind != JsonValueKind.Null && full is not null;
            if (hasEnergy)
            {
                try
                {
                    energy = savedEnergy.Deserialize<CpuFullEnergyTrace>(Options);
                    if (energy is null || energy.SchemaVersion != 1 || energy.RunId != runId || energy.CaptureId != capture
                        || energy.Phase != phase || energy.Index != roundIndex || energy.SourceId != "emi-v2/RAPL_Package0_PKG"
                        || energy.TimestampFrequency != OptionalNumber(suite, "timestampFrequency")
                        || energy.TimestampFrequency != OptionalNumber(trace, "timestampFrequency")
                        || energy.TargetIntervalMilliseconds != 250 || energy.SamplingJoined != true
                        || energy.SamplingStartedTimestamp is not >= 0 || energy.SamplingStoppedTimestamp < energy.SamplingStartedTimestamp
                        || energy.SamplingStoppedTimestamp is null || energy.Issue is not null)
                        energyIssue = "invalid_energy_stream";
                }
                catch (JsonException) { energyIssue = "malformed_energy_stream"; }
            }
            foreach (var scene in suite.GetProperty("scenes").EnumerateArray())
            {
                string name = Text(scene, "scene");
                if (!SceneNames.Contains(name, StringComparer.Ordinal) || !seen.Add(name)) throw new JsonException("Unknown or duplicate scene.");
                if (Text(scene, "deviceType") != "CPU" || Text(scene, "blenderVersion") is not ("5.2.0" or "5.2.0 LTS"))
                    throw new JsonException("Scene workload identity conflicts with CPU stage.");
                double? score = scene.TryGetProperty("samplesPerMinute", out var savedScore) && savedScore.ValueKind == JsonValueKind.Number
                    && savedScore.TryGetDouble(out double value) && value > 0 && double.IsFinite(value) ? value : null;
                if (score is null && !scoreClock) throw new JsonException("Expected a positive scene score.");
                BlenderSceneScoreTiming? timing = null;
                // Malformed score timing remains a report diagnostic, as in the original report.
                try { timing = Optional<BlenderSceneScoreTiming>(scene, "scoreTiming"); } catch (JsonException) { }
                var window = windows.FirstOrDefault(w => w.TryGetProperty("scene", out var n) && n.GetString() == name);
                CpuClockWindowEvidence? clockEvidence = null;
                try { clockEvidence = Optional<CpuClockWindowEvidence>(scene, "clockEvidence"); } catch (JsonException) { }
                if (clockEvidence is not null)
                {
                    var call = timing?.Call;
                    var interval = timing?.Interval;
                    var renderCall = window.ValueKind == JsonValueKind.Object ? Optional<BlenderScoreCall>(window, "call") : null;
                    bool matching = status == "capture_completed" && !cancelled && errors.Length == 0 && scoreClock
                        && OptionalText(trace, "timestampSource") == "TimeProvider.System (Stopwatch)"
                        && roundStatus == "complete" && score.HasValue && OptionalText(window, "status") == "complete"
                        && window.TryGetProperty("renderSucceeded", out var renderSucceeded) && renderSucceeded.ValueKind == JsonValueKind.True
                        && windows.Count(w => OptionalText(w, "scene") == name) == 1
                        && call is not null && call == renderCall && call.RunId == runId && call.CaptureId == capture
                        && call.Phase == phase && call.Index == roundIndex && call.ProcessId > 0
                        && call.Pipe == OptionalText(suite, "renderPipeName") && !string.IsNullOrWhiteSpace(call.Pipe)
                        && call.SceneChecksum == OptionalText(scene, "sceneChecksum") && !string.IsNullOrWhiteSpace(call.SceneChecksum)
                        && interval is { QpcFrequency: 10_000_000 } && interval.StartQpc > 0 && interval.StartQpc < interval.EndQpc
                        && OptionalNumber(trace, "timestampFrequency") == interval.QpcFrequency
                        && OptionalNumber(suite, "timestampFrequency") == interval.QpcFrequency
                        && OptionalNumber(window, "timestampFrequency") == interval.QpcFrequency
                        && OptionalNumber(window, "startedTimestamp") <= interval.StartQpc
                        && OptionalNumber(window, "endedTimestamp") >= interval.EndQpc
                        && double.IsFinite(interval.StartSeconds) && double.IsFinite(interval.EndSeconds)
                        && interval.StartSeconds == (double)interval.StartQpc / interval.QpcFrequency
                        && interval.EndSeconds == (double)interval.EndQpc / interval.QpcFrequency
                        && OptionalNumber(scene, "timeForSamples") is > 0 and var seconds
                        && Math.Abs(seconds - (interval.EndSeconds - interval.StartSeconds)) <= 0.0000005
                        && OptionalNumber(scene, "numberOfSamples") is > 0 and var samples
                        && Math.Abs(score.Value - 60 * samples / seconds) <= 0.000001
                        && clockEvidence.CalculateAverageClockMHz(timing) is not null;
                    if (!matching) clockEvidence = null;
                }
                CpuScoreEnergyEvidence? scoreEnergy = null;
                if (hasEnergy && timing?.Call is { } scoreCall && timing.Interval is { } scoreWindow)
                {
                    var renderCall = window.ValueKind == JsonValueKind.Object ? Optional<BlenderScoreCall>(window, "call") : null;
                    bool matching = scoreClock && roundStatus == "complete" && score.HasValue && scoreCall == renderCall
                        && scoreCall.RunId == runId && scoreCall.CaptureId == capture && scoreCall.Phase == phase
                        && scoreCall.Index == roundIndex && scoreCall.ProcessId > 0
                        && scoreCall.ProcessId == OptionalNumber(window, "processId")
                        && scoreCall.Pipe == OptionalText(suite, "renderPipeName") && !string.IsNullOrWhiteSpace(scoreCall.Pipe)
                        && scoreCall.SceneChecksum == OptionalText(scene, "sceneChecksum") && !string.IsNullOrWhiteSpace(scoreCall.SceneChecksum)
                        && windows.Count(w => OptionalText(w, "scene") == name) == 1
                        && OptionalText(window, "status") == "complete" && window.TryGetProperty("renderSucceeded", out var succeeded)
                        && succeeded.ValueKind == JsonValueKind.True && OptionalText(trace, "timestampSource") == "TimeProvider.System (Stopwatch)"
                        && OptionalText(suite, "blenderSha256") == "69AD118ABC38D540682FDE0BCB2C86FD650CA360EE538E597745C005F5869084"
                        && scoreWindow.QpcFrequency == 10_000_000 && scoreWindow.StartQpc > 0 && scoreWindow.StartQpc < scoreWindow.EndQpc
                        && OptionalNumber(trace, "timestampFrequency") == scoreWindow.QpcFrequency
                        && OptionalNumber(suite, "timestampFrequency") == scoreWindow.QpcFrequency
                        && OptionalNumber(window, "timestampFrequency") == scoreWindow.QpcFrequency
                        && OptionalNumber(window, "startedTimestamp") <= scoreWindow.StartQpc
                        && OptionalNumber(window, "endedTimestamp") >= scoreWindow.EndQpc
                        && double.IsFinite(scoreWindow.StartSeconds) && double.IsFinite(scoreWindow.EndSeconds)
                        && scoreWindow.StartSeconds == (double)scoreWindow.StartQpc / scoreWindow.QpcFrequency
                        && scoreWindow.EndSeconds == (double)scoreWindow.EndQpc / scoreWindow.QpcFrequency
                        && OptionalNumber(scene, "timeForSamples") is > 0 and var seconds
                        && Math.Abs(seconds - (scoreWindow.EndSeconds - scoreWindow.StartSeconds)) <= 0.0000005
                        && OptionalNumber(scene, "numberOfSamples") is > 0 and var samples
                        && Math.Abs(score.Value - 60 * samples / seconds) <= 0.000001;
                    if (!matching || energyIssue is not null)
                        scoreEnergy = new(scoreCall, scoreWindow, "invalid", energyIssue ?? "energy_score_identity_mismatch", 0, 0,
                            null, null, null, null, null, null, null, null);
                    else scoreEnergy = CpuScoreEnergyProjection.Calculate(energy!, scoreCall, timing, null, null);
                }
                scenes.Add(new(name, score, OptionalNumber(window, "averagePackagePowerW"), OptionalText(window, "status"))
                    { ScoreTiming = timing, ClockEvidence = clockEvidence, ScoreEnergy = scoreEnergy });
            }
            if (full is not null && !suite.GetProperty("scenes").EnumerateArray().Select(s => Text(s, "scene")).SequenceEqual(SceneNames))
                allComplete = false;
            foreach (var window in windows)
            {
                string? name = OptionalText(window, "scene");
                if (name is not null && seen.Add(name)) scenes.Add(new(name, null, OptionalNumber(window, "averagePackagePowerW"), OptionalText(window, "status")));
            }
            double? total = NullableNumber(suite.GetProperty("totalSamplesPerMinute"));
            double? averagePower = NullableNumber(suite.GetProperty("averagePackagePowerW"));
            int? exit = NullableInt(suite.GetProperty("exitCode")), active = NullableInt(suite.GetProperty("activeProcessCount"));
            string? error = suite.GetProperty("error").GetString();
            var thermalStop = Optional<BlenderThermalStop>(suite, "thermalStop");
            if (thermalStop is not null && (string.IsNullOrEmpty(thermalStop.Kind) || thermalStop.TemperatureCelsius <= 0
                || thermalStop.ThresholdCelsius <= 0 || thermalStop.ObservedDurationMilliseconds is { } duration && (!double.IsFinite(duration) || duration < 0)))
                throw new JsonException("Invalid thermal stop.");
            allComplete &= roundStatus == "complete" && exit == 0 && active == 0 && error is null
                && scenes.Count == 3 && scenes.All(s => s.SamplesPerMinute is not null) && total > 0 && thermalStop is null;
            rounds.Add(new(phase, roundIndex, roundStatus, total, averagePower, OptionalNumber(suite, "meanTemperatureCelsius"),
                suite.TryGetProperty("maximumTemperatureCelsius", out var maximum) ? NullableInt(maximum) : null, scenes) { ThermalStop = thermalStop });
        }
        double? mean = null;
        var summary = trace.GetProperty("summary");
        if (summary.ValueKind != JsonValueKind.Null)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var scene in summary.GetProperty("sceneScores").EnumerateObject())
            {
                if (!SceneNames.Contains(scene.Name, StringComparer.Ordinal) || !seen.Add(scene.Name)) throw new JsonException("Unknown or duplicate summary scene.");
                ReadRange(scene.Value);
            }
            if (seen.Count != 3) throw new JsonException("Missing summary scene.");
            mean = ReadRange(summary.GetProperty("suiteTotals"));
        }
        bool complete = status == "capture_completed" && !cancelled && errors.Length == 0 && rounds.Count == 7 && allComplete && mean.HasValue;
        if (!complete)
            rounds = rounds.Select(round => round with
                { Scenes = round.Scenes.Select(scene => scene with { ClockEvidence = null }).ToArray() }).ToList();
        return new(runId, capture, mode, power, stage, index, profile, workload, scoreClock, settings, source,
            new(status, cancelled, manifestPath, rounds, complete ? mean : null, errors) { ThermalPolicy = policy }, complete);
    }

    private static T? Optional<T>(JsonElement obj, string name) where T : class => obj.TryGetProperty(name, out var value)
        && value.ValueKind != JsonValueKind.Null ? value.Deserialize<T>(Options) ?? throw new JsonException($"Invalid {name}.") : null;
    private static string Text(JsonElement obj, string name) => obj.GetProperty(name).GetString() is { Length: > 0 } value ? value : throw new JsonException($"Missing {name}.");
    private static string? OptionalText(JsonElement obj, string name) => obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value) ? value.GetString() : null;
    private static double? OptionalNumber(JsonElement obj, string name) => obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value) ? NullableNumber(value) : null;
    private static double Number(JsonElement value, bool positive = false)
    {
        double n = value.GetDouble();
        return double.IsFinite(n) && (positive ? n > 0 : n >= 0) ? n : throw new JsonException("Expected a finite nonnegative number (positive for scores/power request).");
    }
    private static double? NullableNumber(JsonElement value) => value.ValueKind == JsonValueKind.Null ? null : Number(value);
    private static int? NullableInt(JsonElement value) => value.ValueKind == JsonValueKind.Null ? null : value.GetInt32();
    private static double ReadRange(JsonElement value)
    {
        double mean = Number(value.GetProperty("meanSamplesPerMinute"), true);
        _ = Number(value.GetProperty("minimumSamplesPerMinute"), true);
        _ = Number(value.GetProperty("maximumSamplesPerMinute"), true);
        _ = Number(value.GetProperty("rangeSamplesPerMinute"));
        return mean;
    }
}
