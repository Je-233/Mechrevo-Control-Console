using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.CpuCalibration;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuFullCpuPairReportTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(GcuFullCpuPairSeparatesScoresConditionsAndEnergy), () => GcuFullCpuPairSeparatesScoresConditionsAndEnergy().GetAwaiter().GetResult()),
        (nameof(GcuFullCpuPairRejectsPartialOrMismatchedRuns), () => GcuFullCpuPairRejectsPartialOrMismatchedRuns().GetAwaiter().GetResult()),
        (nameof(GcuFullCpuPairReportsScoringDistributionOnly), () => GcuFullCpuPairReportsScoringDistributionOnly().GetAwaiter().GetResult()),
        (nameof(GcuFullCpuPairCliIsReadonly), () => GcuFullCpuPairCliIsReadonly().GetAwaiter().GetResult()),
        (nameof(GcuFullCpuPairEnergyUsesCoveredScoringIntervals), GcuFullCpuPairEnergyUsesCoveredScoringIntervals)
    };

    internal sealed class Pair
    {
        internal readonly string Root = TestData.WorkspacePath(".tools/gcu-full-cpu-implementation-20261211/fixtures/pair/" + Guid.NewGuid().ToString("N"));
        internal readonly Files At60, At75;
        internal readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-01T01:02:03.1234567+08:00");
        internal GcuFullCpuPairConditions Conditions;
        internal Pair()
        {
            At60 = GcuFullCpuHistoryTests.Full(60, root: Root);
            At75 = GcuFullCpuHistoryTests.Full(75, root: Root);
            Configure(At60, Start, 51);
            Configure(At75, Start.AddSeconds(707), 52);
            Conditions = new(true, true, true, true, "user_confirmation:fixture", Start.AddSeconds(705));
        }
        internal Task<GcuFullCpuPairReport> Read() => GcuFullCpuPairReport.ReadAsync(Root, At60.Id, Hash(At60.PackagePath),
            At75.Id, Hash(At75.PackagePath), Conditions, CancellationToken.None);
        internal void Configure(Files f, DateTimeOffset start, int temperature)
        {
            var m = GcuDiagnosticHistoryTests.Read(f.Manifest!); var trace = m["captureTrace"]!;
            trace["startedUtc"] = start; trace["endedUtc"] = start.AddSeconds(100);
            foreach (var suite in trace["suites"]!.AsArray())
                suite!["temperatureChecks"] = new JsonArray(new JsonObject { ["ok"] = false, ["temperatureCelsius"] = 999 },
                    new JsonObject { ["ok"] = true, ["temperatureCelsius"] = temperature });
            Write(f.Manifest!, m);
            File.WriteAllText(Path.Combine(f.PackageDirectory, "launch.once"), start.AddSeconds(-3).ToString("O"));
            Save(f, start);
        }
        internal void Save(Files f, DateTimeOffset? start = null)
        {
            var at = start ?? (f == At60 ? Start : Start.AddSeconds(707));
            GcuFullCpuHistoryTests.Save(f);
            foreach (string path in new[] { f.Run("000008-Finished.json"), f.Run("completion.json") })
            { var value = GcuDiagnosticHistoryTests.Read(path); value["recordedAtUtc"] = at.AddSeconds(101); Write(path, value); }
            // Rebind the summary after changing the control finish timestamp.
            var summary = GcuDiagnosticHistoryTests.Read(f.Run("cpu-diagnostic.json"));
            foreach (var item in summary["files"]!.AsArray()) item!["sha256"] = Hash(Path.Combine(Root, item["path"]!.GetValue<string>()));
            Write(f.Run("cpu-diagnostic.json"), summary);
            Wrapper(f, at);
        }
        internal void Wrapper(Files f, DateTimeOffset start)
        {
            int power = f == At60 ? 60 : 75;
            string directory = Path.Combine(Root, ".tools/gcu-pl1-control/evidence/full-cpu-launch", f.Id.ToString("N"));
            var identity = new JsonObject { ["packageId"] = f.Id, ["sha256"] = Hash(f.PackagePath), ["applyPl1"] = power,
                ["measurementKind"] = $"cpu_gaming{power}_4w3s_v1" };
            var intent = identity.DeepClone(); intent["atUtc"] = start.AddSeconds(-5); Write(Path.Combine(directory, "launch-intent.json"), intent);
            var verify = identity.DeepClone(); verify["atUtc"] = start.AddSeconds(-4); verify["status"] = "verified"; Write(Path.Combine(directory, "verification.json"), verify);
            var exit = identity.DeepClone(); exit["atUtc"] = start.AddSeconds(102); exit["status"] = "exited";
            exit["exitCode"] = 0; exit["nativeExitCode"] = 0; exit["cancellationForwardingFailed"] = false;
            Write(Path.Combine(directory, "exit.json"), exit);
        }
    }

    private static async Task GcuFullCpuPairSeparatesScoresConditionsAndEnergy()
    {
        var p = new Pair();
        foreach (var (f, kind) in new[] { (p.At60, GcuFullCpuKind.Gaming60), (p.At75, GcuFullCpuKind.Gaming75) })
            TestAssert.True((await GcuDiagnosticHistory.ReadFullCpuAsync(p.Root, f.Id, Hash(f.PackagePath), kind, CancellationToken.None)).Cpu.Validation.CpuComplete);
        var report = await p.Read();
        TestAssert.True(report.ScoresComplete && report.RecoverySafe && report.PairConditionsMatched);
        TestAssert.True(!report.ScoreEnergyAvailable && report.Issues.Contains("score_energy_unavailable"));
        TestAssert.Equal(4, report.Scores.Count);
        TestAssert.True(report.Files.Count > 40);
    }

    private static async Task GcuFullCpuPairRejectsPartialOrMismatchedRuns()
    {
        foreach (string fault in new[] { "partial", "failed", "fingerprint", "temperature", "hot", "gap", "idle", "fan", "stand", "background", "source", "recordedAt", "wrapper", "finish", "reverse", "forwarding" })
        {
            var p = new Pair();
            if (fault is "partial" or "failed")
            {
                if (fault == "partial") { var m = Read(p.At60.Manifest!); m["captureTrace"]!["suites"]!.AsArray().RemoveAt(6); Write(p.At60.Manifest!, m); }
                else { p.At60.Result["status"] = "failed"; p.At60.Result["work"]!["cancelled"] = true; }
                p.Save(p.At60);
            }
            if (fault == "fingerprint")
            {
                var package = Read(p.At75.PackagePath); package["files"]![0]!["sha256"] = new string('B', 64); Write(p.At75.PackagePath, package);
                p.At75.Request!["packageSha256"] = Hash(p.At75.PackagePath); p.At75.WriteRequest();
                Write(p.At75.Run("cpu-worker-started.once"), new { schemaVersion = 1, runId = p.At75.Id, captureId = p.At75.Capture, requestSha256 = Hash(p.At75.Run("cpu-request.json")) });
                p.At75.Worker!["packageSha256"] = Hash(p.At75.PackagePath); p.At75.Worker["requestSha256"] = Hash(p.At75.Run("cpu-request.json")); p.Save(p.At75);
            }
            if (fault is "temperature" or "hot") p.Configure(p.At75, p.Start.AddSeconds(707), fault == "hot" ? 71 : 55);
            if (fault == "gap") p.Configure(p.At75, p.Start.AddSeconds(706.9999999), 52);
            if (fault == "reverse") p.Configure(p.At75, p.Start.AddSeconds(-1000), 52);
            if (fault == "idle") p.Conditions = p.Conditions with { ContinuousIdleConfirmed = null };
            if (fault == "fan") p.Conditions = p.Conditions with { SameFan = false };
            if (fault == "stand") p.Conditions = p.Conditions with { SamePowerSupplyAndStand = null };
            if (fault == "background") p.Conditions = p.Conditions with { SameBackground = null };
            if (fault == "source") p.Conditions = p.Conditions with { Source = " " };
            if (fault == "recordedAt") p.Conditions = p.Conditions with { RecordedAt = default };
            if (fault == "wrapper") File.Delete(Path.Combine(p.Root, ".tools/gcu-pl1-control/evidence/full-cpu-launch", p.At60.Id.ToString("N"), "exit.json"));
            if (fault == "finish")
            {
                string path = Path.Combine(p.Root, ".tools/gcu-pl1-control/evidence/full-cpu-launch", p.At60.Id.ToString("N"), "exit.json");
                var exit = Read(path); exit["atUtc"] = p.Start.AddSeconds(100); Write(path, exit);
            }
            if (fault == "forwarding")
            {
                string path = Path.Combine(p.Root, ".tools/gcu-pl1-control/evidence/full-cpu-launch", p.At60.Id.ToString("N"), "exit.json");
                var exit = Read(path); exit["cancellationForwardingFailed"] = true; Write(path, exit);
            }
            var r = await p.Read(); TestAssert.True(!r.PairConditionsMatched);
            if (fault is "partial" or "failed") TestAssert.True(!r.ScoresComplete && r.Scores.Count == 0);
            else TestAssert.True(r.ScoresComplete && r.RecoverySafe);
        }
    }

    private static void GcuFullCpuPairEnergyUsesCoveredScoringIntervals()
    {
        var call = new BlenderScoreCall(Guid.NewGuid(), Guid.NewGuid(), "scoring", 1, "fixture", "fixture", 1);
        var window = new BlenderScoreInterval(0, 5, 0, 50, 10);
        GamePl1SceneMeasurement Scene(double? joules = null, double? seconds = null) =>
            new("monster", 100, null, "complete")
            {
                ScoreEnergy = joules.HasValue ? new(call, window, "partial", null, 1, 1, joules, seconds, seconds, 5,
                    5 - seconds, seconds / 5, joules / seconds, "fixture-only") : null
            };
        GamePl1RoundMeasurement Round(string phase, int index, params GamePl1SceneMeasurement[] scenes) =>
            new(phase, index, "complete", 300, 99999, 60, 65, scenes);
        var measurement = new GamePl1Measurement("capture_completed", false, "fixture", new[]
        {
            Round("warmup", 1, Scene(999999, 1)),
            Round("scoring", 1, Scene(36, 1), Scene(144, 2), Scene()),
            Round("scoring", 2, Scene(), Scene(), Scene()), Round("scoring", 3, Scene(), Scene(), Scene())
        }, 300, []);
        var summary = GcuFullCpuScoringEnergy.FromMeasurement(measurement);
        TestAssert.Equal("partial", summary.Status); TestAssert.Equal(9, summary.SceneCount); TestAssert.Equal(2, summary.AvailableSceneCount);
        TestAssert.Equal<double?>(180, summary.EnergyJ); TestAssert.Equal<double?>(3, summary.DeviceSeconds);
        TestAssert.Equal<double?>(60, summary.AveragePackagePowerW); TestAssert.Equal<double?>(3, summary.CoveredHostSeconds);
        TestAssert.True(summary.GapSeconds is null);
        var unknown = GcuFullCpuScoringEnergy.FromMeasurement(measurement with { Rounds = [] });
        TestAssert.True(unknown.EnergyJ is null && unknown.DeviceSeconds is null && unknown.AveragePackagePowerW is null);
    }

    private static async Task GcuFullCpuPairReportsScoringDistributionOnly()
    {
        var p = new Pair();
        foreach (var (f, values) in new[] { (p.At60, new[] { 90d, 100d, 110d }), (p.At75, new[] { 99d, 110d, 121d }) })
        {
            var m = Read(f.Manifest!);
            foreach (var suite in m["captureTrace"]!["suites"]!.AsArray())
            {
                double value = suite!["phase"]!.GetValue<string>() == "warmup" ? 100000 : values[suite["index"]!.GetValue<int>() - 1];
                foreach (var scene in suite["scenes"]!.AsArray()) scene!["samplesPerMinute"] = value;
                suite["totalSamplesPerMinute"] = value * 3;
            }
            Write(f.Manifest!, m); p.Save(f);
        }
        var r = await p.Read(); TestAssert.True(r.ScoresComplete);
        var monster = r.Scores.Single(s => s.Label == "monster");
        TestAssert.True(monster.At60.Values.SequenceEqual(new[] { 90d, 100d, 110d }));
        TestAssert.Equal(100d, monster.At60.Mean); TestAssert.Equal(110d, monster.At75.Mean);
        TestAssert.Equal(20d, monster.At60.Range); TestAssert.Equal(22d, monster.At75.Range);
        TestAssert.Equal(10d, monster.Difference); TestAssert.Equal(10d, monster.RelativeChangePercent);
        var total = r.Scores.Single(s => s.Label == "total");
        TestAssert.True(total.At60.Values.SequenceEqual(new[] { 270d, 300d, 330d }));
        TestAssert.Equal(330d, total.At75.Mean);
    }

    private static async Task GcuFullCpuPairCliIsReadonly()
    {
        var p = new Pair(); string path = Path.Combine(p.Root, "conditions.json");
        Write(path, JsonSerializer.SerializeToNode(p.Conditions, BlenderGcuDiagnostic.JsonOptions)!);
        Dictionary<string, string> Snapshot() => Directory.GetFiles(p.Root, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, f => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))));
        var before = Snapshot();
        string[] args = ["--read-gcu-full-cpu-pair", p.At60.Id.ToString("D"), Hash(p.At60.PackagePath), p.At75.Id.ToString("D"), Hash(p.At75.PackagePath), path];
        using var output = new StringWriter();
        TestAssert.Equal<int?>(0, await BlenderGcuDiagnostic.RunPairReportCommandAsync(args, p.Root, output));
        using var json = JsonDocument.Parse(output.ToString());
        TestAssert.True(json.RootElement.GetProperty("scoresComplete").GetBoolean() && json.RootElement.GetProperty("pairConditionsMatched").GetBoolean());
        foreach (string[] invalid in new[] { args[..5], args.Concat(new[] { "--capture-gcu-full-cpu" }).ToArray(), args.Select((a, i) => i == 1 ? "bad" : a).ToArray() })
        { using var text = new StringWriter(); TestAssert.Equal<int?>(2, await BlenderGcuDiagnostic.RunPairReportCommandAsync(invalid, p.Root, text)); }
        var conditions = Read(path); conditions["sameFan"] = null; Write(path, conditions);
        using var missing = new StringWriter(); TestAssert.Equal<int?>(0, await BlenderGcuDiagnostic.RunPairReportCommandAsync(args, p.Root, missing));
        TestAssert.True(!JsonDocument.Parse(missing.ToString()).RootElement.GetProperty("pairConditionsMatched").GetBoolean());
        Write(path, JsonSerializer.SerializeToNode(p.Conditions, BlenderGcuDiagnostic.JsonOptions)!);
        var after = Snapshot(); TestAssert.True(before.Count == after.Count && before.All(f => after[f.Key] == f.Value));
    }
}
