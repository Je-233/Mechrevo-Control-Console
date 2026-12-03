using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderOpenDataResultParserTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(BlenderParserMonsterDiagnosticAcceptsExactlyOneMonster), BlenderParserMonsterDiagnosticAcceptsExactlyOneMonster),
        (nameof(BlenderParserMonsterDiagnosticRejectsWrongScenesAndMetadata), BlenderParserMonsterDiagnosticRejectsWrongScenesAndMetadata),
        (nameof(BlenderParserMonsterDiagnosticLeavesLegacyThreeSceneRuleStrict), BlenderParserMonsterDiagnosticLeavesLegacyThreeSceneRuleStrict),
        (nameof(BlenderOpenDataParserValidatesAllThreeScenesAndOfficialScore), BlenderOpenDataParserValidatesAllThreeScenesAndOfficialScore),
        (nameof(BlenderParserReplaysRecordedLtsCpuWarmup), BlenderParserReplaysRecordedLtsCpuWarmup),
        (nameof(BlenderParserRejectsMalformedAndMixedOutput), BlenderParserRejectsMalformedAndMixedOutput),
        (nameof(BlenderParserRejectsWrongSceneSet), BlenderParserRejectsWrongSceneSet),
        (nameof(BlenderParserRejectsWrongVersionOrDevice), BlenderParserRejectsWrongVersionOrDevice),
        (nameof(BlenderParserRejectsInvalidNumbersAndMetadata), BlenderParserRejectsInvalidNumbersAndMetadata)
    ];

    private static readonly string[] Scenes = ["monster", "junkshop", "classroom"];

    // Synthetic values in the public VirtualClient 3.6.0 fixture shape; not a recorded 5.2.0 run.
    private static string Suite(params (string label, double score)[] rows) => JsonSerializer.Serialize(rows.Select(r => new {
        blender_version = new { version = "5.2.0" }, benchmark_launcher = new { label = "synthetic-launcher" },
        scene = new { label = r.label, checksum = new string('a', 64) },
        system_info = new { system = "Windows", num_cpu_threads = 12, devices = new[] { new { type = "CUDA", name = "Example GPU" } } },
        device_info = new { device_type = "CPU", num_cpu_threads = 6, compute_devices = new[] { new { type = "CPU", name = "Example CPU" } } },
        stats = new { samples_per_minute = r.score, time_limit = 30, total_render_time = 31.5 }
    }));
    private static string Valid() => Suite(("classroom", 3.5), ("monster", 1.25), ("junkshop", 2.75));
    private static void Reject(string stdout)
    {
        var result = BlenderOpenDataResultParser.Parse(stdout, Scenes);
        TestAssert.True(result.Error is not null && result.TotalSamplesPerMinute is null && result.Scenes.Count == 0);
    }
    private static void BlenderOpenDataParserValidatesAllThreeScenesAndOfficialScore()
    {
        var result = BlenderOpenDataResultParser.Parse(Valid(), Scenes);
        TestAssert.True(result.Error is null);
        TestAssert.Equal(7.5, result.TotalSamplesPerMinute);
        TestAssert.True(result.Scenes.Select(s => s.Scene).SequenceEqual(Scenes));
        TestAssert.Equal(new BlenderSceneResult("monster", "5.2.0", "synthetic-launcher", "CPU", new string('a', 64), "Windows", 12, 6, 1.25, 30, 31.5), result.Scenes[0]);
    }

    private static void BlenderParserMonsterDiagnosticAcceptsExactlyOneMonster()
    {
        var result = BlenderOpenDataResultParser.ParseMonsterDiagnostic(Suite(("monster", 1.25)));
        TestAssert.Equal<string?>(null, result.Error);
        TestAssert.Equal(1.25, result.TotalSamplesPerMinute);
        TestAssert.Equal(new BlenderSceneResult("monster", "5.2.0", "synthetic-launcher", "CPU",
            new string('a', 64), "Windows", 12, 6, 1.25, 30, 31.5), result.Scenes.Single());
    }

    private static void BlenderParserMonsterDiagnosticRejectsWrongScenesAndMetadata()
    {
        string monster = Suite(("monster", 1.25));
        foreach (string text in new[] { "", "{}", "[]", "[null]", "log\n" + monster, monster + monster,
            Valid(), Suite(("junkshop", 1)), Suite(("monster", 1), ("monster", 2)),
            monster.Replace("5.2.0", "5.2.1"), monster.Replace("CPU", "CUDA"),
            monster.Replace("\"time_limit\":30", "\"time_limit\":29"),
            monster.Replace("\"time_limit\":30", "\"time_limit\":30.000000000000001"),
            monster.Replace("\"samples_per_minute\":1.25", "\"samples_per_minute\":0"),
            monster.Replace("\"total_render_time\":31.5", "\"total_render_time\":0"),
            monster.Replace("\"num_cpu_threads\":6", "\"num_cpu_threads\":0"),
            monster.Replace(new string('a', 64), " "),
            monster.Replace("\"time_limit\":30", "\"time_limit\":30,\"time_limit\":30") })
        {
            var result = BlenderOpenDataResultParser.ParseMonsterDiagnostic(text);
            TestAssert.True(result.Error is not null && result.Scenes.Count == 0 && result.TotalSamplesPerMinute is null);
        }
    }

    private static void BlenderParserMonsterDiagnosticLeavesLegacyThreeSceneRuleStrict()
    {
        foreach (string[] expected in new[] { Scenes, new[] { "monster" }, new[] { "monster", "monster", "monster" } })
        {
            var result = BlenderOpenDataResultParser.Parse(Suite(("monster", 1.25)), expected);
            TestAssert.True(result.Error is not null && result.Scenes.Count == 0 && result.TotalSamplesPerMinute is null);
        }
        TestAssert.Equal(7.5, BlenderOpenDataResultParser.Parse(Valid(), Scenes).TotalSamplesPerMinute);
    }
    private static void BlenderParserReplaysRecordedLtsCpuWarmup()
    {
        using var stream = typeof(BlenderOpenDataResultParserTests).Assembly.GetManifestResourceStream(
            "PerformanceTuner.Core.Tests.Fixtures.BlenderOpenData.5.2.0-lts-cpu-warmup.json")!;
        using var reader = new StreamReader(stream);
        var result = BlenderOpenDataResultParser.Parse(reader.ReadToEnd(), Scenes);
        TestAssert.Equal<string?>(null, result.Error);
        TestAssert.True(result.Scenes.Select(s => s.Scene).SequenceEqual(Scenes));
        TestAssert.Equal(48.576663648032216, result.TotalSamplesPerMinute);
        double[] expectedScores = [20.201464306201064, 17.556845897028513, 10.818353444802641];
        for (var i = 0; i < result.Scenes.Count; i++)
        {
            var scene = result.Scenes[i];
            TestAssert.Equal("5.2.0 LTS", scene.BlenderVersion);
            TestAssert.Equal("3.3.0", scene.LauncherLabel);
            TestAssert.Equal("Windows", scene.SystemName);
            TestAssert.Equal("CPU", scene.DeviceType);
            TestAssert.Equal(12, scene.SystemCpuThreads);
            TestAssert.Equal(12, scene.DeviceCpuThreads);
            TestAssert.Equal(expectedScores[i], scene.SamplesPerMinute);
            TestAssert.Equal(30.0, scene.TimeLimitSeconds);
            TestAssert.True(double.IsFinite(scene.TotalRenderTimeSeconds) && scene.TotalRenderTimeSeconds > 0);
        }
    }
    private static void BlenderParserRejectsMalformedAndMixedOutput()
    {
        foreach (var text in new[] { "", "{", "{}", "null", "[null,1,2]", "log\n" + Valid(), Valid() + "\nlog", Valid() + Valid() }) Reject(text);
    }
    private static void BlenderParserRejectsWrongSceneSet()
    {
        Reject(Suite(("monster", 1), ("junkshop", 2)));
        Reject(Suite(("monster", 1), ("junkshop", 2), ("monster", 3)));
        Reject(Suite(("monster", 1), ("junkshop", 2), ("elsewhere", 3)));
    }
    private static void Mutate(Action<JsonNode> change)
    {
        var suite = JsonNode.Parse(Valid())!;
        change(suite[2]!);
        Reject(suite.ToJsonString());
    }
    private static void BlenderParserRejectsWrongVersionOrDevice()
    {
        foreach (var version in new[] { "3.6.0", "5.2.1 LTS", "5.2.0-beta", "5.2.0 LTS extra", "5.2.0LTS",
            " 5.2.0", "5.2.0 ", " 5.2.0 LTS", "5.2.0 LTS " })
            Mutate(r => r["blender_version"]!["version"] = version);
        Mutate(r => r["device_info"]!["device_type"] = "CUDA");
        Mutate(r => r["device_info"]!["compute_devices"]!.AsArray().Add(new JsonObject { ["type"] = "CUDA", ["name"] = "Example GPU" }));
        Mutate(r => r["device_info"]!["compute_devices"] = new JsonArray());
        Mutate(r => r["device_info"]!["compute_devices"]![0]!["name"] = " ");
    }
    private static void BlenderParserRejectsInvalidNumbersAndMetadata()
    {
        foreach (var key in new[] { "samples_per_minute", "time_limit", "total_render_time" })
        {
            Mutate(r => r["stats"]![key] = 0);
            Mutate(r => r["stats"]![key] = "1");
            Mutate(r => r["stats"]!.AsObject().Remove(key));
        }
        Mutate(r => r["stats"]!["time_limit"] = 29);
        static string WithLimit(string rawNumber) => Valid().Replace("\"time_limit\":30,", $"\"time_limit\":{rawNumber},");
        foreach (var exact in new[] { "30", "30.0", "3e1" })
        {
            var result = BlenderOpenDataResultParser.Parse(WithLimit(exact), Scenes);
            TestAssert.True(result.Error is null && result.TotalSamplesPerMinute == 7.5 && result.Scenes.All(s => s.TimeLimitSeconds == 30));
        }
        foreach (var unequal in new[] { "30.000000000000001", "29.999999999999999", "30.00000000000000000000000000000000000000001" })
            Reject(WithLimit(unequal));
        Mutate(r => r["scene"]!["checksum"] = " ");
        Mutate(r => r["benchmark_launcher"]!["label"] = null);
        Mutate(r => r["system_info"]!["system"] = false);
        Mutate(r => r["system_info"]!["num_cpu_threads"] = -1);
        Mutate(r => r["device_info"]!["num_cpu_threads"] = 1.5);
        Reject(Valid().Replace("3.5", "1e999"));
        Reject(Suite(("monster", 1e308), ("junkshop", 1e308), ("classroom", 1)));
    }
}
