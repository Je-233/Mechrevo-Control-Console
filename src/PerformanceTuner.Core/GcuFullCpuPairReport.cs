using System.Security.Cryptography;
using System.Text.Json;

namespace PerformanceTuner.Core;

public sealed record GcuFullCpuPairConditions(bool? SameFan, bool? SamePowerSupplyAndStand,
    bool? SameBackground, bool? ContinuousIdleConfirmed, string Source, DateTimeOffset RecordedAt);
public sealed record GcuFullCpuScoreDistribution(IReadOnlyList<double> Values, double Mean, double Min, double Max, double Range);
public sealed record GcuFullCpuScoreComparison(string Label, GcuFullCpuScoreDistribution At60,
    GcuFullCpuScoreDistribution At75, double Difference, double RelativeChangePercent);
public sealed record GcuFullCpuWrapperEvidence(DateTimeOffset? StartedUtc, DateTimeOffset? ExitedUtc,
    bool Complete, string? Issue, IReadOnlyList<GcuFileReference> Files);
public sealed record GcuFullCpuScoringEnergy(string Status, int SceneCount, int AvailableSceneCount,
    double? EnergyJ, double? DeviceSeconds, double? CoveredHostSeconds, double? GapSeconds, double? AveragePackagePowerW)
{
    public static GcuFullCpuScoringEnergy FromMeasurement(GamePl1Measurement? measurement)
    {
        var scenes = measurement?.Rounds.Where(r => r.Phase == "scoring").SelectMany(r => r.Scenes).ToArray() ?? [];
        var available = scenes.Select(s => s.ScoreEnergy).Where(e => e is { Status: "partial" or "covered",
            EnergyJ: > 0, DeviceSeconds: > 0, CoveredHostSeconds: > 0 }).Select(e => e!).ToArray();
        if (available.Length == 0)
        {
            string status = scenes.Any(s => s.ScoreEnergy?.Status == "invalid") ? "invalid"
                : scenes.Any(s => s.ScoreEnergy?.Status == "unknown_semantics") ? "unknown_semantics" : "unavailable";
            return new(status, scenes.Length, 0, null, null, null, null, null);
        }
        double joules = available.Sum(e => e.EnergyJ!.Value), seconds = available.Sum(e => e.DeviceSeconds!.Value);
        bool covered = scenes.Length == 9 && available.Length == 9 && available.All(e => e.Status == "covered");
        return new(covered ? "covered" : "partial", scenes.Length, available.Length, joules, seconds,
            available.Sum(e => e.CoveredHostSeconds!.Value), available.Length == scenes.Length && available.All(e => e.GapSeconds.HasValue)
                ? available.Sum(e => e.GapSeconds!.Value) : null, joules / seconds);
    }
}
public sealed record GcuFullCpuPairRun(GcuFullCpuReadResult Result, GcuFullCpuWrapperEvidence Wrapper,
    GcuFullCpuScoringEnergy ScoringEnergy, IReadOnlyList<double?> ScoringSuiteMeanTemperaturesC,
    IReadOnlyList<int?> ScoringSuiteMaximumTemperaturesC)
{
    public string TemperatureScope => "scoring-suite-including-loading-and-scene-switches";
    public string PowerScope => "covered-score-intervals-only";
}
public sealed record GcuFullCpuPairReport(bool ScoresComplete, bool RecoverySafe, bool PairConditionsMatched,
    bool ScoreEnergyAvailable, IReadOnlyList<GcuFullCpuScoreComparison> Scores, IReadOnlyList<string> Issues,
    IReadOnlyList<GcuFileReference> Files)
{
    public GcuFullCpuPairRun? At60 { get; init; }
    public GcuFullCpuPairRun? At75 { get; init; }
    public GcuFullCpuPairConditions? Conditions { get; init; }
    public double? CoolingSeconds { get; init; }
    public bool FormalEligible => false;

    public static async Task<GcuFullCpuPairReport> ReadAsync(string root, Guid run60, string sha60, Guid run75,
        string sha75, GcuFullCpuPairConditions conditions, CancellationToken token)
    {
        var first = await GcuDiagnosticHistory.ReadFullCpuAsync(root, run60, sha60, GcuFullCpuKind.Gaming60, token).ConfigureAwait(false);
        var second = await GcuDiagnosticHistory.ReadFullCpuAsync(root, run75, sha75, GcuFullCpuKind.Gaming75, token).ConfigureAwait(false);
        var at60 = await ReadRun(first).ConfigureAwait(false);
        var at75 = await ReadRun(second).ConfigureAwait(false);
        bool complete = first.Cpu.Validation.CpuComplete && second.Cpu.Validation.CpuComplete;
        bool safe = first.Cpu.Validation.RecoverySafe && second.Cpu.Validation.RecoverySafe;
        var issues = new List<string>();
        if (!complete) issues.Add("scores_incomplete");
        if (!safe) issues.Add("recovery_unconfirmed");
        if (first.InputFingerprint.Length == 0 || first.InputFingerprint != second.InputFingerprint) issues.Add("input_fingerprint_mismatch");
        int? temp60 = first.RunFacts?.InitialTemperatureC, temp75 = second.RunFacts?.InitialTemperatureC;
        if (temp60 is null || temp75 is null) issues.Add("initial_temperature_unavailable");
        else if (temp60 > 70 || temp75 > 70 || Math.Abs((long)temp60.Value - temp75.Value) > 3) issues.Add("initial_temperature_mismatch");
        if (!at60.Wrapper.Complete) issues.Add("60w_wrapper_unconfirmed");
        if (!at75.Wrapper.Complete) issues.Add("75w_wrapper_unconfirmed");
        double? cooling = at60.Wrapper.ExitedUtc is { } exit && at75.Wrapper.StartedUtc is { } start ? (start - exit).TotalSeconds : null;
        if (cooling is null || cooling < 600) issues.Add("cooling_interval_unconfirmed");
        if (conditions.SameFan != true || conditions.SamePowerSupplyAndStand != true || conditions.SameBackground != true
            || conditions.ContinuousIdleConfirmed != true || string.IsNullOrWhiteSpace(conditions.Source) || conditions.RecordedAt == default)
            issues.Add("user_conditions_unconfirmed");
        bool conditionsMatched = issues.Count == 0;
        bool energyAvailable = at60.ScoringEnergy.AvailableSceneCount > 0 && at75.ScoringEnergy.AvailableSceneCount > 0;
        if (!energyAvailable) issues.Add("score_energy_unavailable");
        var scores = new List<GcuFullCpuScoreComparison>();
        if (complete)
            foreach (string label in new[] { "monster", "junkshop", "classroom", "total" })
            {
                var a = Distribution(first, label); var b = Distribution(second, label);
                scores.Add(new(label, a, b, b.Mean - a.Mean, (b.Mean - a.Mean) / a.Mean * 100));
            }
        return new(complete, safe, conditionsMatched, energyAvailable, scores, issues,
            first.Cpu.Stage.Files.Concat(second.Cpu.Stage.Files).Concat(at60.Wrapper.Files).Concat(at75.Wrapper.Files)
                .Distinct().OrderBy(f => f.RelativePath, StringComparer.Ordinal).ToArray())
        { At60 = at60, At75 = at75, Conditions = conditions, CoolingSeconds = cooling };

        async Task<GcuFullCpuPairRun> ReadRun(GcuFullCpuReadResult result)
        {
            var wrapper = await GcuDiagnosticHistory.ReadFullCpuWrapperAsync(root, result, token).ConfigureAwait(false);
            var rounds = result.Cpu.Stage.Measurement?.Rounds.Where(r => r.Phase == "scoring").ToArray() ?? [];
            return new(result, wrapper, GcuFullCpuScoringEnergy.FromMeasurement(result.Cpu.Stage.Measurement),
                rounds.Select(r => r.MeanTemperatureC).ToArray(), rounds.Select(r => r.MaximumTemperatureC).ToArray());
        }
    }

    private static GcuFullCpuScoreDistribution Distribution(GcuFullCpuReadResult run, string label)
    {
        var values = run.Cpu.Stage.Measurement!.Rounds.Where(r => r.Phase == "scoring").Select(r => label == "total"
            ? r.Scenes.Sum(s => s.SamplesPerMinute!.Value) : r.Scenes.Single(s => s.Scene == label).SamplesPerMinute!.Value).ToArray();
        return new(values, values.Average(), values.Min(), values.Max(), values.Max() - values.Min());
    }
}

public static partial class GcuDiagnosticHistory
{
    private static DateTimeOffset? FullCpuDate(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object
        && value.TryGetProperty(name, out var date) && date.ValueKind == JsonValueKind.String
        && date.TryGetDateTimeOffset(out var parsed) && parsed != default ? parsed : null;

    private static GcuFullCpuRunFacts FullCpuFacts(JsonElement manifest, DateTimeOffset launched, DateTimeOffset? finished)
    {
        if (manifest.ValueKind != JsonValueKind.Object || !manifest.TryGetProperty("captureTrace", out var trace))
            return new(null, launched, null, null, finished);
        int? first = null;
        if (trace.TryGetProperty("suites", out var suites) && suites.ValueKind == JsonValueKind.Array)
            foreach (var suite in suites.EnumerateArray())
            {
                if (!suite.TryGetProperty("temperatureChecks", out var readings) || readings.ValueKind != JsonValueKind.Array) continue;
                foreach (var reading in readings.EnumerateArray())
                    if (reading.ValueKind == JsonValueKind.Object && reading.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True
                        && reading.TryGetProperty("temperatureCelsius", out var temperature) && temperature.ValueKind == JsonValueKind.Number
                        && temperature.TryGetInt32(out int celsius)) { first = celsius; break; }
                if (first.HasValue) break;
            }
        return new(first, launched, FullCpuDate(trace, "startedUtc"), FullCpuDate(trace, "endedUtc"), finished);
    }

    internal static async Task<GcuFullCpuWrapperEvidence> ReadFullCpuWrapperAsync(string root, GcuFullCpuReadResult run, CancellationToken token)
    {
        var references = new List<GcuFileReference>();
        DateTimeOffset? started = null, exited = null;
        try
        {
            root = CpuGpuHistoryReader.CheckPath(root);
            string directory = Within(root, $".tools/gcu-pl1-control/evidence/full-cpu-launch/{run.Cpu.Stage.RunId:N}");
            var records = new List<JsonElement>();
            foreach (string name in new[] { "launch-intent.json", "verification.json", "exit.json" })
            {
                string path = Within(directory, name);
                byte[] bytes = await File.ReadAllBytesAsync(path, token).ConfigureAwait(false);
                using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { AllowDuplicateProperties = false });
                var record = doc.RootElement;
                Require(Id(record, "packageId") == run.Cpu.Stage.RunId && Text(record, "sha256") == run.Cpu.Stage.PackageSha256
                    && Number(record, "applyPl1") == run.Identity.Power && Text(record, "measurementKind") == run.Identity.KindName,
                    "前台包装身份与包不一致。");
                references.Add(new(Path.GetRelativePath(root, path).Replace('\\', '/'), Convert.ToHexString(SHA256.HashData(bytes))));
                records.Add(record.Clone());
            }
            started = FullCpuDate(records[0], "atUtc");
            var verified = FullCpuDate(records[1], "atUtc");
            exited = FullCpuDate(records[2], "atUtc");
            var facts = run.RunFacts;
            Require(started is not null && verified is not null && exited is not null
                && facts is { LaunchClaimedUtc: not null, CaptureStartedUtc: not null, CaptureEndedUtc: not null, ControlFinishedUtc: not null }
                && started <= verified && verified <= facts.LaunchClaimedUtc && facts.LaunchClaimedUtc <= facts.CaptureStartedUtc
                && facts.CaptureStartedUtc < facts.CaptureEndedUtc && facts.CaptureEndedUtc <= facts.ControlFinishedUtc
                && facts.ControlFinishedUtc <= exited, "前台包装、采集与控制收尾时间链不完整。");
            Require(Text(records[1], "status") == "verified" && Text(records[2], "status") == "exited"
                && Number(records[2], "exitCode") == 0 && Number(records[2], "nativeExitCode") == 0
                && !Flag(records[2], "cancellationForwardingFailed") && run.Cpu.Stage.CleanupConfirmed == true,
                "前台包装退出或worker清理未确认。");
            return new(started, exited, true, null, references);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
            or KeyNotFoundException or FormatException or ArgumentException or OverflowException)
        {
            token.ThrowIfCancellationRequested();
            return new(started, exited, false, "wrapper_identity_time_or_exit_unconfirmed", references);
        }
    }
}
