using PerformanceTuner.CpuCalibration;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Security.Cryptography;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderCpuStageTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(BlenderCpuStageAcceptsStrictCommandBeforeCapture), BlenderCpuStageAcceptsStrictCommandBeforeCapture),
        (nameof(BlenderCpuStageRejectsInvalidArgumentsBeforeEffects), BlenderCpuStageRejectsInvalidArgumentsBeforeEffects),
        (nameof(BlenderCpuStagePersistsIdentityAndSevenReferenceSuites), BlenderCpuStagePersistsIdentityAndSevenReferenceSuites),
        (nameof(BlenderCpuStagePreservesCancelledAndFailedEvidence), BlenderCpuStagePreservesCancelledAndFailedEvidence),
        (nameof(BlenderCpuStageKeepsLegacyReferenceWithoutContext), BlenderCpuStageKeepsLegacyReferenceWithoutContext),
        (nameof(BlenderCpuStageReportReadsSavedRoundsAndUnits), BlenderCpuStageReportReadsSavedRoundsAndUnits),
        (nameof(BlenderCpuStageReportMarksIncompleteEvidence), BlenderCpuStageReportMarksIncompleteEvidence),
        (nameof(BlenderCpuStageReportRejectsInvalidIdentityAndShape), BlenderCpuStageReportRejectsInvalidIdentityAndShape),
        (nameof(BlenderCpuStageReportProtectsPathsAndExistingOutput), BlenderCpuStageReportProtectsPathsAndExistingOutput),
        (nameof(BlenderCpuStageRejectsExistingCaptureDirectory), BlenderCpuStageRejectsExistingCaptureDirectory),
        (nameof(GamePl1SettingsEvidenceVerifiesMatchingReadbacks), GamePl1SettingsEvidenceVerifiesMatchingReadbacks),
        (nameof(GamePl1SettingsEvidenceRejectsInvalidReadbacks), GamePl1SettingsEvidenceRejectsInvalidReadbacks),
        (nameof(BlenderCpuStageRequiresGaming75SettingsEvidence), BlenderCpuStageRequiresGaming75SettingsEvidence),
        (nameof(BlenderCpuStageCliKeepsControlUnverified), BlenderCpuStageCliKeepsControlUnverified),
        (nameof(BlenderCpuStageReportReadsVerifiedSettingsEvidence), BlenderCpuStageReportReadsVerifiedSettingsEvidence),
        (nameof(BlenderCpuStageReportRejectsConflictingSettingsEvidence), BlenderCpuStageReportRejectsConflictingSettingsEvidence),
        (nameof(BlenderCpuStageReportKeepsMissingSettingsEvidenceCompatible), BlenderCpuStageReportKeepsMissingSettingsEvidenceCompatible),
        (nameof(BlenderCpuStageLogUsesSettingsVerification), BlenderCpuStageLogUsesSettingsVerification),
        (nameof(BlenderCpuStageReportShowsSavedThermalPolicyAndStop), BlenderCpuStageReportShowsSavedThermalPolicyAndStop),
        (nameof(BlenderCpuStageReportKeepsMissingThermalPolicyUnknown), BlenderCpuStageReportKeepsMissingThermalPolicyUnknown),
        (nameof(BlenderCpuStageReportRejectsInvalidThermalEvidence), BlenderCpuStageReportRejectsInvalidThermalEvidence)
    ];

    private static void BlenderCpuStageReportShowsSavedThermalPolicyAndStop()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace,Args(mode:"Gaming",power:"75"),Guid.NewGuid());
        var data = JsonNode.Parse(File.ReadAllBytes(capture.Manifest))!;
        var trace = data["captureTrace"]!;
        trace["thermalPolicy"] = JsonSerializer.SerializeToNode(new BlenderThermalPolicy("saved-policy",79,94,89,8500,"per-suite-observed"),SettingsJsonOptions);
        trace["suites"]![0]!["thermalStop"] = JsonSerializer.SerializeToNode(new BlenderThermalStop("sustained",91,90,10050,12000,12001,1950),SettingsJsonOptions);
        string input = Path.Combine(workspace,"thermal-policy.json"), output = Path.Combine(workspace,"thermal-policy.md");
        File.WriteAllText(input,data.ToJsonString());
        TestAssert.Equal(0,ReadReport(input,output));
        string report = File.ReadAllText(output);
        TestAssert.True(report.Contains("saved-policy") && report.Contains("79°C") && report.Contains("94°C") && report.Contains("89°C") && report.Contains("8500 ms"));
        TestAssert.True(report.Contains("持续高温触线") && report.Contains("91°C") && report.Contains("10050 ms"));
        TestAssert.True(report.Contains("套间") && report.Contains("不合并"));
        TestAssert.True(report.Contains("记录不完整") && !report.Contains("## 已记录的后三轮统计"));
    }

    private static void BlenderCpuStageReportKeepsMissingThermalPolicyUnknown()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace,Args(),Guid.NewGuid(),"cancel");
        var data = JsonNode.Parse(File.ReadAllBytes(capture.Manifest))!;
        foreach (bool explicitNull in new[] { false,true })
        {
            if (explicitNull) data["captureTrace"]!["thermalPolicy"] = null;
            else data["captureTrace"]!.AsObject().Remove("thermalPolicy");
            string input = Path.Combine(workspace,$"thermal-legacy-{explicitNull}.json"), output = Path.Combine(workspace,$"thermal-legacy-{explicitNull}.md");
            File.WriteAllText(input,data.ToJsonString());
            TestAssert.Equal(0,ReadReport(input,output));
            string report = File.ReadAllText(output);
            TestAssert.True(report.Contains("旧版/未记录") && !report.Contains("gaming75-sustained-v1"));
            TestAssert.True(report.Contains("记录不完整") && !report.Contains("## 已记录的后三轮统计"));
        }
    }

    private static void BlenderCpuStageReportRejectsInvalidThermalEvidence()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace,Args(),Guid.NewGuid());
        var data = JsonNode.Parse(File.ReadAllBytes(capture.Manifest))!;
        data["captureTrace"]!["thermalPolicy"] = JsonSerializer.SerializeToNode(new BlenderThermalPolicy("gaming75-sustained-v1",80,95,90,10000,"per-suite-observed"),SettingsJsonOptions);
        Action<JsonNode>[] corruptions =
        [
            trace => trace["thermalPolicy"]!["sustainedDurationMilliseconds"] = null,
            trace => trace["thermalPolicy"]!["sustainedDurationMilliseconds"] = -1,
            trace => trace["thermalPolicy"]!.AsObject().Remove("instantStopTemperatureCelsius"),
            trace => trace["suites"]![0]!["thermalStop"] = JsonSerializer.SerializeToNode(new BlenderThermalStop("sustained",90,90,-1,10000,10001,0),SettingsJsonOptions)
        ];
        for (int index=0; index<corruptions.Length; index++)
        {
            var changed = data.DeepClone();
            corruptions[index](changed["captureTrace"]!);
            string input = Path.Combine(workspace,$"thermal-invalid-{index}.json"), output = Path.Combine(workspace,$"thermal-invalid-{index}.md");
            File.WriteAllText(input,changed.ToJsonString());
            TestAssert.Equal(1,ReadReport(input,output));
            TestAssert.True(!File.Exists(output));
        }
    }

    private static void BlenderCpuStageAcceptsStrictCommandBeforeCapture()
    {
        string workspace = Workspace();
        string calibration = Path.Combine(workspace, ".tools", "main-measurement-2026-11-20", "cpu-calibration");
        Directory.CreateDirectory(calibration);
        bool called = false;
        int exit = BlenderOpenDataCaptureEntry.Run(
            ["--capture-blender-cpu-stage", "--run-id", "528d207b-e5bf-4d46-8557-489b07c5868c",
                "--mode", "Office", "--cpu-power-w", "15.5", "--stage", "scan", "--measurement-index", "1"],
            calibration, (trace, _, _, _) =>
            {
                called = true;
                throw new InvalidOperationException("Synthetic capture stopped before any native operation.");
            }, Guid.NewGuid, _ => false);
        TestAssert.Equal(1, exit);
        TestAssert.True(called);
    }

    private static string Workspace() => TestData.WorkspacePath(Path.Combine(".test-data", "blender-stage", Guid.NewGuid().ToString("N")));

    private static string[] Args(Guid? runId = null, string mode = "Office", string power = "15.5", string stage = "scan", string index = "1") =>
        ["--capture-blender-cpu-stage", "--run-id", (runId ?? Guid.NewGuid()).ToString("D"),
            "--mode", mode, "--cpu-power-w", power, "--stage", stage, "--measurement-index", index];

    private static void BlenderCpuStageRejectsInvalidArgumentsBeforeEffects()
    {
        string workspace = Workspace();
        var valid = Args();
        List<string[]> invalid = [[], valid[..^1], [.. valid, "extra"], [.. valid, "--confirmed-profile", "办公"]];
        foreach (var (position, value) in new (int, string)[]
        {
            (0, "--other"), (1, "--mode"), (3, "--run-id"), (5, "--power"), (7, "--phase"), (9, "--index"),
            (2, "not-a-guid"), (2, Guid.Empty.ToString()), (4, "office"), (4, "1"), (4, "办公"),
            (6, "0"), (6, "-1"), (6, "NaN"), (6, "Infinity"), (6, "1e9999"), (6, "15,5"),
            (8, "Scan"), (8, "diagnostic"), (10, "0"), (10, "-1"), (10, "1.0"), (10, "2147483648")
        }) { var altered = (string[])valid.Clone(); altered[position] = value; invalid.Add(altered); }
        foreach (var command in invalid)
            TestAssert.Equal(2, BlenderOpenDataCaptureEntry.Run(command, Path.Combine(workspace, ".tools", "main-measurement-2026-11-20", "cpu-calibration"),
                (_, _, _, _) => throw new InvalidOperationException("Invalid command reached capture."),
                () => throw new InvalidOperationException("Invalid command requested an id."),
                _ => throw new InvalidOperationException("Invalid command reached paths.")));
        TestAssert.True(!Directory.Exists(workspace));
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            TestAssert.True(BlenderCpuStage.TryParse(valid, out var context));
            TestAssert.Equal(15.5, context!.RequestedPowerLimitW);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    private static void BlenderCpuStagePersistsIdentityAndSevenReferenceSuites()
    {
        foreach (var (mode, label, stage, stageJson, power, index) in new[]
        {
            ("Office", "办公", "scan", "scan", "15.5", "1"),
            ("Gaming", "游戏", "candidate-retest", "candidateRetest", "30", "2"),
            ("Turbo", "狂飙", "combined-validation", "combinedValidation", "45", "3")
        })
        {
            Guid runId = Guid.NewGuid(), captureId = Guid.NewGuid();
            var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(Workspace(), Args(runId, mode, power, stage, index), captureId);
            TestAssert.Equal(0, capture.ExitCode);
            TestAssert.Equal($"blender-cpu-stage-{captureId:N}", Path.GetFileName(Path.GetDirectoryName(capture.Manifest)));
            TestAssert.Equal(runId, capture.Trace.StageContext!.RunId);
            TestAssert.True(runId != captureId);
            TestAssert.Equal(label, capture.Trace.ConfirmedProfile);
            TestAssert.Equal(7, capture.Trace.Suites.Count);
            TestAssert.True(capture.Trace.Suites.Take(4).All(suite => suite.Phase == "warmup"));
            TestAssert.True(capture.Trace.Suites.Skip(4).All(suite => suite.Phase == "scoring"));
            TestAssert.True(capture.Trace.Suites.All(suite => suite.Scenes.Select(scene => scene.Scene).SequenceEqual(new[] { "monster", "junkshop", "classroom" })));
            TestAssert.Equal(7, capture.Commands.Count(command => command[0] == "benchmark"));
            TestAssert.True(capture.Commands.Where(command => command[0] == "benchmark")
                .All(command => command.SequenceEqual(new[] { "benchmark", "monster", "junkshop", "classroom",
                    "--blender-version", "5.2.0", "--device-type", "CPU", "--json", "--verbosity", "3",
                    "--blender-executable", capture.Trace.Blender!.ExecutablePath })));
            TestAssert.Equal(90d, capture.Trace.Summary!.SuiteTotals.MeanSamplesPerMinute);
            using var document = JsonDocument.Parse(File.ReadAllBytes(capture.Manifest));
            var context = document.RootElement.GetProperty("captureTrace").GetProperty("stageContext");
            TestAssert.Equal(runId, context.GetProperty("runId").GetGuid());
            TestAssert.Equal(stageJson, context.GetProperty("stage").GetString());
            TestAssert.Equal(double.Parse(power, CultureInfo.InvariantCulture), context.GetProperty("requestedPowerLimitW").GetDouble());
            TestAssert.Equal(int.Parse(index), context.GetProperty("measurementIndex").GetInt32());
            TestAssert.True(!context.GetProperty("controlVerified").GetBoolean() && !context.GetProperty("formalEligible").GetBoolean());
            TestAssert.Equal(JsonValueKind.Null, context.GetProperty("actualAverageClockMHz").ValueKind);
            string log = File.ReadAllText(Path.Combine(Path.GetDirectoryName(capture.Manifest)!, BlenderOpenDataCaptureLog.LogFileName));
            TestAssert.True(log.Contains(runId.ToString("D")) && log.Contains("套级平均封装功耗") && log.Contains("ActualAverageClockMHz=null"));
            Console.WriteLine("SYNTHETIC_STAGE_MANIFEST=" + capture.Manifest);
        }
    }

    private static void BlenderCpuStagePreservesCancelledAndFailedEvidence()
    {
        foreach (string failure in new[] { "cancel", "invalid-result", "exception", "cancel-after-complete", "log-collision" })
        {
            var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(Workspace(), Args(), Guid.NewGuid(), failure);
            TestAssert.Equal(1, capture.ExitCode);
            TestAssert.True(capture.Trace.StageContext is not null && capture.Trace.Summary is null);
            TestAssert.Equal("capture_incomplete", capture.Trace.Status);
            using var saved = JsonDocument.Parse(File.ReadAllBytes(capture.Manifest));
            var trace = saved.RootElement.GetProperty("captureTrace");
            TestAssert.Equal(capture.Trace.StageContext!.RunId, trace.GetProperty("stageContext").GetProperty("runId").GetGuid());
            TestAssert.Equal(JsonValueKind.Null, trace.GetProperty("summary").ValueKind);
            if (failure.StartsWith("cancel")) TestAssert.True(trace.GetProperty("cancelled").GetBoolean());
            if (failure == "log-collision") TestAssert.Equal("keep existing log", File.ReadAllText(Path.Combine(Path.GetDirectoryName(capture.Manifest)!, BlenderOpenDataCaptureLog.LogFileName)));
        }
    }

    private static void BlenderCpuStageKeepsLegacyReferenceWithoutContext()
    {
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(Workspace(),
            ["--capture-blender-cpu-reference", "--confirmed-profile", "Legacy operator label"], Guid.NewGuid());
        TestAssert.Equal(0, capture.ExitCode);
        TestAssert.True(capture.Trace.StageContext is null);
        using var saved = JsonDocument.Parse(File.ReadAllBytes(capture.Manifest));
        TestAssert.True(!saved.RootElement.GetProperty("captureTrace").TryGetProperty("stageContext", out _));
        TestAssert.True(Path.GetFileName(Path.GetDirectoryName(capture.Manifest))!.StartsWith("blender-cpu-reference-"));
    }

    private static int ReadReport(string manifest, string output) => BlenderCpuStageReport.Run(
        ["--read-blender-cpu-stage", "--manifest", manifest, "--output", output]);

    private static void BlenderCpuStageReportReadsSavedRoundsAndUnits()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace, Args(), Guid.NewGuid());
        TestAssert.Equal(0, capture.ExitCode);
        byte[] before = File.ReadAllBytes(capture.Manifest);
        string output = Path.Combine(workspace, "report.md");
        TestAssert.Equal(0, ReadReport(capture.Manifest, output));
        string report = File.ReadAllText(output);
        foreach (string expected in new[] { "记录完整", "仅展示", "不构成正式验收", "预热（不计分）", "计分原值",
            "套级平均封装功耗", "计分窗口功耗", "ActualAverageClockMHz=null", "ControlVerified=false", "FormalEligible=false",
            "样本/分", "15.5 W", "已记录的后三轮统计", "| 1 | 10 | 20 | 30 | 60 |", "| 2 | 20 | 30 | 40 | 90 |",
            "| 3 | 30 | 40 | 50 | 120 |", "| 总分 | 90 | 60 | 120 | 60 |",
            capture.Trace.StageContext!.RunId.ToString("D"), Convert.ToHexString(SHA256.HashData(before)) })
            TestAssert.True(report.Contains(expected, StringComparison.Ordinal));
        TestAssert.True(before.SequenceEqual(File.ReadAllBytes(capture.Manifest)));
        Console.WriteLine("SYNTHETIC_REPORT=" + output);
    }

    private static void BlenderCpuStageReportMarksIncompleteEvidence()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace, Args(), Guid.NewGuid());
        Action<JsonNode>[] changes =
        [
            trace => trace["errors"]!.AsArray().Add("Synthetic <error>|detail\nnext"),
            trace => trace["cancelled"] = true,
            trace => trace["status"] = "capture_incomplete",
            trace => trace["summary"] = null,
            trace => trace["suites"]!.AsArray().RemoveAt(0),
            trace => trace["suites"]![6]!["scenes"]!.AsArray().RemoveAt(1),
            trace => trace["suites"]![6]!["status"] = "incomplete",
            trace => trace["suites"]![6]!["error"] = "Synthetic suite error",
            trace => trace["suites"]![6]!["exitCode"] = 1,
            trace => trace["suites"]![6]!["activeProcessCount"] = null,
            trace => trace["suites"]![6]!["totalSamplesPerMinute"] = null
        ];
        for (int index = 0; index < changes.Length; index++)
        {
            var data = JsonNode.Parse(File.ReadAllBytes(capture.Manifest))!;
            changes[index](data["captureTrace"]!);
            string input = Path.Combine(workspace, $"partial-{index}.json"), output = Path.Combine(workspace, $"partial-{index}.md");
            File.WriteAllText(input, data.ToJsonString());
            TestAssert.Equal(0, ReadReport(input, output));
            string report = File.ReadAllText(output);
            TestAssert.True(report.Contains("记录不完整") && !report.Contains("已记录的后三轮统计"));
            if (index == 0) TestAssert.True(report.Contains("&lt;error&gt;") && report.Contains("detail"));
        }
        foreach (string failure in new[] { "cancel", "invalid-result", "exception" })
        {
            var partial = BlenderOpenDataCaptureTests.CaptureStageFixture(Workspace(), Args(), Guid.NewGuid(), failure);
            string output = Path.Combine(Path.GetDirectoryName(partial.Manifest)!, "partial.md");
            TestAssert.Equal(0, ReadReport(partial.Manifest, output));
            TestAssert.True(File.ReadAllText(output).Contains("记录不完整"));
        }
    }

    private static void BlenderCpuStageReportRejectsInvalidIdentityAndShape()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace, Args(), Guid.NewGuid());
        Action<JsonNode>[] changes =
        [
            data => data["schemaVersion"] = 2,
            data => data["schemaVersion"] = "1",
            data => data["captureTrace"]!.AsObject().Remove("stageContext"),
            data => data["captureTrace"]!["stageContext"]!["runId"] = Guid.Empty.ToString(),
            data => data["captureTrace"]!["stageContext"]!["mode"] = "unknown",
            data => data["captureTrace"]!["stageContext"]!["stage"] = "diagnostic",
            data => data["captureTrace"]!["stageContext"]!["requestedPowerLimitW"] = 0,
            data => data["captureTrace"]!["stageContext"]!["requestedPowerLimitW"] = "NaN",
            data => data["captureTrace"]!["stageContext"]!["measurementIndex"] = 0,
            data => data["captureTrace"]!["stageContext"]!["workloadId"] = "unknown",
            data => data["captureTrace"]!["stageContext"]!["controlVerified"] = true,
            data => data["captureTrace"]!["stageContext"]!["formalEligible"] = true,
            data => data["captureTrace"]!["stageContext"]!["actualAverageClockMHz"] = 3000,
            data => data["captureTrace"]!["confirmedProfile"] = "狂飙",
            data => data["captureTrace"]!["stageContext"]!["profileLabel"] = "狂飙",
            data => data["captureTrace"]!["cancelled"] = "false",
            data => data["captureTrace"]!.AsObject().Remove("errors"),
            data => data["captureTrace"]!["suites"]![0]!["phase"] = "diagnostic",
            data => data["captureTrace"]!["suites"]![0]!["index"] = 2,
            data => data["captureTrace"]!["suites"]![6]!["index"] = 4,
            data => data["captureTrace"]!["suites"]![0]!["scenes"]![0]!["scene"] = "classroom",
            data => data["captureTrace"]!["suites"]![0]!["scenes"]![0]!["samplesPerMinute"] = "NaN",
            data => data["captureTrace"]!["suites"]![0]!["scenes"]![0]!["samplesPerMinute"] = -1,
            data => data["captureTrace"]!["summary"]!["suiteTotals"]!["meanSamplesPerMinute"] = "Infinity"
        ];
        for (int index = 0; index < changes.Length; index++)
        {
            var data = JsonNode.Parse(File.ReadAllBytes(capture.Manifest))!;
            changes[index](data);
            string input = Path.Combine(workspace, $"bad-{index}.json"), output = Path.Combine(workspace, $"bad-{index}.md");
            File.WriteAllText(input, data.ToJsonString());
            TestAssert.Equal(1, ReadReport(input, output));
            TestAssert.True(!File.Exists(output));
        }
        string damaged = Path.Combine(workspace, "damaged.json");
        File.WriteAllText(damaged, "{broken");
        TestAssert.Equal(1, ReadReport(damaged, Path.Combine(workspace, "damaged.md")));
        string overflow = Path.Combine(workspace, "nonfinite.json");
        File.WriteAllText(overflow, File.ReadAllText(capture.Manifest).Replace("\"samplesPerMinute\": 100", "\"samplesPerMinute\": 1e9999"));
        TestAssert.Equal(1, ReadReport(overflow, Path.Combine(workspace, "nonfinite.md")));
        var legacy = BlenderOpenDataCaptureTests.CaptureStageFixture(Workspace(),
            ["--capture-blender-cpu-reference", "--confirmed-profile", "办公"], Guid.NewGuid());
        TestAssert.Equal(1, ReadReport(legacy.Manifest, Path.Combine(workspace, "legacy.md")));
    }

    private static void BlenderCpuStageReportProtectsPathsAndExistingOutput()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace, Args(), Guid.NewGuid());
        string existing = Path.Combine(workspace, "existing.md");
        File.WriteAllText(existing, "keep original");
        TestAssert.Equal(1, ReadReport(capture.Manifest, existing));
        TestAssert.Equal("keep original", File.ReadAllText(existing));
        string outside = Path.GetFullPath(Path.Combine(JsonStore.AllowedWorkspaceRoot, "..", "stage-must-not-write.md"));
        TestAssert.Equal(1, ReadReport(capture.Manifest, outside));
        string archivedOutput = Path.Combine(TestData.WorkspacePath("."), "Archive", $"{Guid.NewGuid():N}.md");
        var previousError = Console.Error;
        using var errors = new StringWriter();
        try
        {
            Console.SetError(errors);
            // A missing input keeps the archive untouched even if the output guard regresses.
            TestAssert.Equal(1, ReadReport(Path.Combine(workspace, "missing.json"), archivedOutput));
        }
        finally { Console.SetError(previousError); }
        TestAssert.True(errors.ToString().Contains("Archive is read-only", StringComparison.Ordinal));
        TestAssert.True(!File.Exists(archivedOutput));
        TestAssert.Equal(2, ReadReport("relative.json", Path.Combine(workspace, "relative.md")));
        TestAssert.Equal(2, ReadReport(capture.Manifest, "relative.md"));
        TestAssert.Equal(2, BlenderCpuStageReport.Run(["--read-blender-cpu-stage", "--manifest", capture.Manifest, "--output", existing, "extra"]));
        TestAssert.Equal(2, BlenderCpuStageReport.Run(["--read-blender-cpu-stage", "--output", existing, "--manifest", capture.Manifest]));
        TestAssert.Equal(1, ReadReport(Path.Combine(workspace, "missing.json"), Path.Combine(workspace, "missing.md")));
    }

    private static void BlenderCpuStageRejectsExistingCaptureDirectory()
    {
        string workspace = Workspace();
        Guid id = Guid.NewGuid();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace, Args(), id);
        byte[] original = File.ReadAllBytes(capture.Manifest);
        TestAssert.Equal(1, BlenderOpenDataCaptureEntry.Run(Args(), Path.Combine(workspace, ".tools", "main-measurement-2026-11-20", "cpu-calibration"),
            (_, _, _, _) => throw new InvalidOperationException("Collision reached capture."), () => id, _ => false));
        TestAssert.True(original.SequenceEqual(File.ReadAllBytes(capture.Manifest)));
    }

    private static readonly JsonSerializerOptions SettingsJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private static GamePl1SettingsEvidence SettingsEvidenceFixture()
    {
        var utc = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        return new(new("before", utc, new("G1:window1", new(80, 80, 165)), new(80, 80, 165)),
            new("applied", utc.AddSeconds(1), new("G1:window1", new(75, 80, 165)), new(75, 80, 165)));
    }

    private static void GamePl1SettingsEvidenceVerifiesMatchingReadbacks()
    {
        var evidence = SettingsEvidenceFixture();
        TestAssert.True(evidence.Verified);
        TestAssert.True((evidence with
        {
            Before = evidence.Before with { ReadError = "" },
            Applied = evidence.Applied with { ReadError = "" }
        }).Verified);
    }

    private static void GamePl1SettingsEvidenceRejectsInvalidReadbacks()
    {
        var evidence = SettingsEvidenceFixture();
        TestAssert.True(!(evidence with { Before = null! }).Verified);
        TestAssert.True(!(evidence with { Applied = null! }).Verified);
        TestAssert.True(!(evidence with { Before = evidence.Applied, Applied = evidence.Before }).Verified);
        foreach (bool before in new[] { true, false })
        {
            var observation = before ? evidence.Before : evidence.Applied;
            var window = observation.Window!;
            GamePl1Observation[] invalid =
            [
                observation with { Phase = "restored" },
                observation with { Phase = null! },
                observation with { ReadError = "read_failed" },
                observation with { ReadError = " " },
                observation with { Window = null },
                observation with { Firmware = null },
                observation with { Window = window with { Id = "G1:other-window" } },
                observation with { Window = window with { Values = null! } }
            ];
            foreach (var changed in invalid)
                TestAssert.True(!(before ? evidence with { Before = changed } : evidence with { Applied = changed }).Verified);
            foreach (var values in new[]
            {
                window.Values with { Pl1 = window.Values.Pl1 - 1 },
                window.Values with { Pl2 = 79 },
                window.Values with { Pl4 = 164 }
            })
            {
                foreach (var changed in new[]
                {
                    observation with { Window = window with { Values = values } },
                    observation with { Firmware = values },
                    observation with { Window = window with { Values = values }, Firmware = values }
                })
                    TestAssert.True(!(before ? evidence with { Before = changed } : evidence with { Applied = changed }).Verified);
            }
        }
        foreach (string? id in new string?[] { null, "", " " })
            TestAssert.True(!(evidence with
            {
                Before = evidence.Before with { Window = evidence.Before.Window! with { Id = id! } },
                Applied = evidence.Applied with { Window = evidence.Applied.Window! with { Id = id! } }
            }).Verified);
    }

    private static void BlenderCpuStageRequiresGaming75SettingsEvidence()
    {
        var evidence = SettingsEvidenceFixture();
        var context = new BlenderCpuStageContext(Guid.NewGuid(), OperatingMode.Gaming, 75, BlenderCpuStagePhase.Scan, 1)
        { SettingsEvidence = evidence };
        TestAssert.True(context.ControlVerified);
        TestAssert.True(!context.FormalEligible && context.ActualAverageClockMHz is null);
        foreach (var invalid in new[]
        {
            context with { SettingsEvidence = null },
            context with { SettingsEvidence = evidence with { Applied = evidence.Applied with { ReadError = "read_failed" } } },
            context with { Mode = OperatingMode.Office },
            context with { Mode = OperatingMode.Turbo },
            context with { RequestedPowerLimitW = 80 },
            context with { RequestedPowerLimitW = 74.9 }
        })
            TestAssert.True(!invalid.ControlVerified && !invalid.FormalEligible);
    }

    private static void BlenderCpuStageCliKeepsControlUnverified()
    {
        TestAssert.True(BlenderCpuStage.TryParse(Args(mode: "Gaming", power: "75"), out var context));
        TestAssert.True(context!.SettingsEvidence is null && !context.ControlVerified && !context.FormalEligible);
    }

    private static void BlenderCpuStageReportReadsVerifiedSettingsEvidence()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace, Args(mode: "Gaming", power: "75"), Guid.NewGuid());
        TestAssert.Equal(0, capture.ExitCode);
        var data = JsonNode.Parse(File.ReadAllBytes(capture.Manifest))!;
        var context = capture.Trace.StageContext! with { SettingsEvidence = SettingsEvidenceFixture() };
        var savedContext = JsonSerializer.SerializeToNode(context, SettingsJsonOptions)!;
        TestAssert.True(savedContext["controlVerified"]!.GetValue<bool>());
        TestAssert.True(savedContext["settingsEvidence"]!["verified"]!.GetValue<bool>());
        data["captureTrace"]!["stageContext"] = savedContext;
        data["captureTrace"]!["renderTelemetry"] = JsonNode.Parse("""{"scope":"render-call-with-synchronization","counters":null}""");
        string input = Path.Combine(workspace, "settings-verified.json"), output = Path.Combine(workspace, "settings-verified.md");
        File.WriteAllText(input, data.ToJsonString());
        byte[] original = File.ReadAllBytes(input);
        TestAssert.Equal(0, ReadReport(input, output));
        string report = File.ReadAllText(output);
        foreach (string expected in new[] { "ControlVerified=true", "FormalEligible=false", "EC", "设置", "实测功耗", "持续", "75", "记录完整" })
            TestAssert.True(report.Contains(expected, StringComparison.Ordinal));
        TestAssert.True(!report.Contains("ControlVerified=false", StringComparison.Ordinal));
        TestAssert.True(original.SequenceEqual(File.ReadAllBytes(input)));
    }

    private static void BlenderCpuStageReportRejectsConflictingSettingsEvidence()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace, Args(mode: "Gaming", power: "75"), Guid.NewGuid());
        TestAssert.Equal(0, capture.ExitCode);
        var data = JsonNode.Parse(File.ReadAllBytes(capture.Manifest))!;
        var identity = data["captureTrace"]!["stageContext"]!;
        identity["settingsEvidence"] = JsonSerializer.SerializeToNode(SettingsEvidenceFixture(), SettingsJsonOptions);
        // Keep this boundary fixture independent of the derived flags under test.
        identity["settingsEvidence"]!["verified"] = true;
        identity["controlVerified"] = true;
        Action<JsonNode>[] changes =
        [
            trace => trace["stageContext"]!["controlVerified"] = false,
            trace => trace["stageContext"]!["settingsEvidence"]!["verified"] = false,
            trace => trace["stageContext"]!.AsObject().Remove("settingsEvidence"),
            trace => trace["stageContext"]!["settingsEvidence"] = null,
            trace => trace["stageContext"]!["settingsEvidence"] = new JsonObject { ["verified"] = true },
            trace => trace["stageContext"]!["settingsEvidence"] = "invalid-evidence",
            trace => trace["stageContext"]!["settingsEvidence"]!["before"] = null,
            trace => trace["stageContext"]!["settingsEvidence"]!["applied"] = null,
            trace => trace["stageContext"]!["settingsEvidence"]!["before"]!["phase"] = "applied",
            trace => trace["stageContext"]!["settingsEvidence"]!["applied"]!["readError"] = "read_failed",
            trace => trace["stageContext"]!["settingsEvidence"]!["applied"]!["window"]!["id"] = "G1:other-window",
            trace => trace["stageContext"]!["settingsEvidence"]!["applied"]!["window"]!["values"]!["pl2"] = 81,
            trace => trace["stageContext"]!["settingsEvidence"]!["applied"]!["firmware"]!["pl1"] = 80,
            trace => trace["stageContext"]!["settingsEvidence"]!["before"]!["firmware"]!["pl4"] = 164,
            trace => trace["stageContext"]!["settingsEvidence"]!["applied"]!["firmware"]!["pl1"] = "75",
            trace => trace["stageContext"]!["requestedPowerLimitW"] = 80,
            trace => trace["stageContext"]!["profileLabel"] = "办公",
            trace => trace["confirmedProfile"] = "办公",
            trace => trace["suites"]![0]!["confirmedProfile"] = "办公",
            trace =>
            {
                trace["stageContext"]!["mode"] = "office";
                trace["stageContext"]!["profileLabel"] = "办公";
                trace["confirmedProfile"] = "办公";
                foreach (var suite in trace["suites"]!.AsArray()) suite!["confirmedProfile"] = "办公";
            }
        ];
        for (int index = 0; index < changes.Length; index++)
        {
            var changed = data.DeepClone();
            changes[index](changed["captureTrace"]!);
            string input = Path.Combine(workspace, $"settings-conflict-{index}.json"), output = Path.Combine(workspace, $"settings-conflict-{index}.md");
            File.WriteAllText(input, changed.ToJsonString());
            TestAssert.Equal(1, ReadReport(input, output));
            TestAssert.True(!File.Exists(output));
        }
    }

    private static void BlenderCpuStageReportKeepsMissingSettingsEvidenceCompatible()
    {
        string workspace = Workspace();
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace, Args(mode: "Gaming", power: "75"), Guid.NewGuid());
        TestAssert.Equal(0, capture.ExitCode);
        foreach (bool explicitNull in new[] { false, true })
        {
            var data = JsonNode.Parse(File.ReadAllBytes(capture.Manifest))!;
            var identity = data["captureTrace"]!["stageContext"]!;
            if (explicitNull) identity["settingsEvidence"] = null;
            else identity.AsObject().Remove("settingsEvidence");
            var context = identity.Deserialize<BlenderCpuStageContext>(SettingsJsonOptions)!;
            TestAssert.True(context.SettingsEvidence is null && !context.ControlVerified && !context.FormalEligible);
            string input = Path.Combine(workspace, $"settings-missing-{explicitNull}.json"), output = Path.Combine(workspace, $"settings-missing-{explicitNull}.md");
            File.WriteAllText(input, data.ToJsonString());
            TestAssert.Equal(0, ReadReport(input, output));
            TestAssert.True(File.ReadAllText(output).Contains("ControlVerified=false", StringComparison.Ordinal));
        }
    }

    private static void BlenderCpuStageLogUsesSettingsVerification()
    {
        foreach (bool verified in new[] { false, true })
        {
            string workspace = Workspace();
            Directory.CreateDirectory(workspace);
            var trace = new BlenderOpenDataCaptureTrace
            {
                StageContext = new(Guid.NewGuid(), OperatingMode.Gaming, 75, BlenderCpuStagePhase.Scan, 1)
                { SettingsEvidence = verified ? SettingsEvidenceFixture() : null },
                ConfirmedProfile = "游戏"
            };
            TestAssert.True(!BlenderOpenDataCaptureLog.Write(trace, workspace,
                new(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddSeconds(1), 0, 1000, 1000)));
            string log = File.ReadAllText(Path.Combine(workspace, BlenderOpenDataCaptureLog.LogFileName));
            TestAssert.True(log.Contains(verified ? "ControlVerified=true" : "ControlVerified=false", StringComparison.Ordinal));
            TestAssert.True(!log.Contains(verified ? "ControlVerified=false" : "ControlVerified=true", StringComparison.Ordinal));
            if (verified)
                foreach (string expected in new[] { "EC", "设置", "实测功耗", "持续", "75" })
                    TestAssert.True(log.Contains(expected, StringComparison.Ordinal));
        }
    }
}
