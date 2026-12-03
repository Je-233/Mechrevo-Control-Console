using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderSceneTimingReportTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(SceneReportShowsScoreBoundsAlongsideOfficialScores), SceneReportShowsScoreBoundsAlongsideOfficialScores),
        (nameof(SceneReportIdentifiesForeignTimingAndRenderCalls), SceneReportIdentifiesForeignTimingAndRenderCalls),
        (nameof(SceneReportKeepsBoundsWhenCounterCallsAreForeign), SceneReportKeepsBoundsWhenCounterCallsAreForeign),
        (nameof(SceneReportRechecksCachedCoverageAgainstRawReads), SceneReportRechecksCachedCoverageAgainstRawReads),
        (nameof(SceneReportChecksScoreClockAndOuterBounds), SceneReportChecksScoreClockAndOuterBounds),
        (nameof(SceneReportRetainsPartialEvidenceAndMissingIdentities), SceneReportRetainsPartialEvidenceAndMissingIdentities)
    ];

    private static readonly Guid Run = new("00000000-0000-4000-8000-000000000001");
    private static readonly Guid Capture = new("00000000-0000-4000-8000-000000000002");
    private static readonly Guid Foreign = new("00000000-0000-4000-8000-000000000099");
    private const long Hz = 10_000_000;
    private const string ValidBounds = "| 10000000 | 20000000 | 10000000 | 431 |";

    private static void SceneReportShowsScoreBoundsAlongsideOfficialScores()
    {
        string report = Report();
        var row = ScoreRow(report);
        TestAssert.True(report.Contains("| 轮次 | monster | junkshop | classroom | 总分 |"));
        TestAssert.True(report.Contains("整段渲染调用遥测") && report.Contains("ActualAverageClockMHz=null"));
        TestAssert.True(row.StartsWith("| scoring/1 | monster | 180 |", StringComparison.Ordinal)
            && row.Contains(ValidBounds) && row.Contains("仅覆盖计分段"));
    }

    private static void SceneReportIdentifiesForeignTimingAndRenderCalls()
    {
        foreach (var (source, field, value, detail) in new (string, string, JsonNode, string)[] {
            ("成绩", "captureId", JsonValue.Create(Foreign)!, "CaptureId"),
            ("渲染", "runId", JsonValue.Create(Foreign)!, "RunId"),
            ("成绩", "phase", "warmup", "warmup"), ("成绩", "index", 2, "轮次"),
            ("渲染", "pipe", "pipe-other", "pipe-other"), ("成绩", "sceneChecksum", "other-scene", "other-scene"),
            ("渲染", "processId", 432, "432") })
        {
            string report = Report((trace, suite, scene, window) =>
                (source == "成绩" ? scene["scoreTiming"]! : window)["call"]![field] = value);
            string row = ScoreRow(report);
            TestAssert.True(row.Contains(source) && row.Contains(detail) && row.Contains("不符"));
            if (field is "captureId" or "runId") TestAssert.True(row.Contains(Foreign.ToString()));
            TestAssert.True(!row.Contains(ValidBounds) && !row.Contains("仅覆盖计分段"));
        }
    }

    private static void SceneReportKeepsBoundsWhenCounterCallsAreForeign()
    {
        foreach (var (side, label, field) in new[] { ("start", "起始侧", "runId"), ("end", "结束侧", "captureId") })
        {
            string report = Report((trace, suite, scene, window) => window[side]!["counters"]!["call"]![field] = Foreign);
            string row = ScoreRow(report);
            TestAssert.True(row.Contains(ValidBounds) && row.Contains(label) && row.Contains(Foreign.ToString()));
            TestAssert.True(row.Contains(field == "runId" ? "RunId" : "CaptureId") && !row.Contains("仅覆盖计分段"));
        }
    }

    private static void SceneReportRechecksCachedCoverageAgainstRawReads()
    {
        string report = Report((trace, suite, scene, window) => {
            var counters = window["start"]!["counters"]!;
            counters["endedTimestamp"] = Hz + 1;
            counters["processors"]![0]!["frame"]!["mperf"]!["afterTimestamp"] = Hz + 1;
        });
        string row = ScoreRow(report);
        TestAssert.True(row.Contains(ValidBounds) && row.Contains("| 未覆盖完整计分段 |"));
        TestAssert.True(row.Contains("保存的覆盖结论") && row.Contains("不符"));
    }

    private static void SceneReportChecksScoreClockAndOuterBounds()
    {
        foreach (var (edit, detail) in new (Action<JsonNode, JsonNode, JsonNode, JsonNode>, string)[] {
            ((trace, suite, scene, window) => trace["timestampFrequency"] = Hz + 1, "采集 QPF"),
            ((trace, suite, scene, window) => suite["timestampFrequency"] = Hz + 1, "本轮 QPF"),
            ((trace, suite, scene, window) => window["timestampFrequency"] = Hz + 1, "渲染窗口 QPF"),
            ((trace, suite, scene, window) => window["endedTimestamp"] = 2 * Hz - 1, "外围"),
            ((trace, suite, scene, window) => window["startedTimestamp"] = Hz + 1, "外围"),
            ((trace, suite, scene, window) => scene["scoreTiming"]!["interval"]!["endQpc"] = 2 * Hz + 1, "结束 QPC"),
            ((trace, suite, scene, window) => scene["scoreTiming"]!["interval"]!["startQpc"] = Hz - 1, "起始 QPC"),
            ((trace, suite, scene, window) => scene.AsObject().Remove("numberOfSamples"), "样本数"),
            ((trace, suite, scene, window) => scene["numberOfSamples"] = 0, "样本数"),
            ((trace, suite, scene, window) => scene["numberOfSamples"] = 4, "样本/分"),
            ((trace, suite, scene, window) => scene.AsObject().Remove("timeForSamples"), "计分用时"),
            ((trace, suite, scene, window) => scene.AsObject().Remove("samplesPerMinute"), "样本/分"),
            ((trace, suite, scene, window) => scene["samplesPerMinute"] = "损坏", "样本/分"),
            ((trace, suite, scene, window) => scene["samplesPerMinute"] = 179, "样本/分"),
            ((trace, suite, scene, window) => {
                scene["timeForSamples"] = 1.0000001;
                scene["samplesPerMinute"] = 60 / (1.0000001 / 3);
            }, "六位小数"),
            ((trace, suite, scene, window) => {
                scene["timeForSamples"] = 2;
                scene["samplesPerMinute"] = 90;
            }, "六位小数"),
            ((trace, suite, scene, window) => suite["renderWindows"]!.AsArray().Add(window.DeepClone()), "重复") })
        {
            string report = Report(edit);
            string row = ScoreRow(report);
            TestAssert.True(row.Contains(detail) && !row.Contains(ValidBounds) && !row.Contains("仅覆盖计分段"));
            if (detail is not ("采集 QPF" or "本轮 QPF"))
                TestAssert.True(ScoreRow(report, "junkshop").Contains("| 10000000 | 20000000 | 10000000 | 432 | 仅覆盖计分段 |"));
        }

        string rounded = ScoreRow(Report((trace, suite, scene, window) => {
            scene["scoreTiming"]!["interval"]!["endQpc"] = 2 * Hz + 1;
            scene["scoreTiming"]!["interval"]!["endSeconds"] = ((2 * Hz + 1) * 100L) * 1e-9;
        }));
        TestAssert.True(rounded.Contains("| 10000000 | 20000001 | 10000000 | 431 | 仅覆盖计分段 |"));
    }

    private static void SceneReportRetainsPartialEvidenceAndMissingIdentities()
    {
        string row = ScoreRow(Report((trace, suite, scene, window) => {
            scene["scoreTiming"]!["interval"] = null;
            scene["scoreTiming"]!["issue"] = "日志缺少 END";
        }));
        TestAssert.True(row.Contains("缺少计分起止") && row.Contains("日志缺少 END"));
        row = ScoreRow(Report((trace, suite, scene, window) => trace.AsObject().Remove("captureId")));
        TestAssert.True(row.Contains("CaptureId") && !row.Contains(ValidBounds));
        row = ScoreRow(Report((trace, suite, scene, window) => window["end"]!.AsObject().Remove("counters")));
        TestAssert.True(row.Contains(ValidBounds) && row.Contains("结束侧") && !row.Contains("| 仅覆盖计分段 |"));
    }

    private static string ScoreRow(string report, string scene = "monster") => report.Split('\n')
        .SkipWhile(line => !line.StartsWith("## 逐场景计分边界", StringComparison.Ordinal))
        .Single(line => line.StartsWith($"| scoring/1 | {scene} |", StringComparison.Ordinal));

    private static string Report(Action<JsonNode, JsonNode, JsonNode, JsonNode>? edit = null)
    {
        var context = new BlenderCpuStageContext(Run, OperatingMode.Office, 15, BlenderCpuStagePhase.Scan, 1) { ScoreClock = true };
        ProcessorAddress processor = new(1, 3);
        BlenderRawCounterSnapshot Snapshot(long tick, BlenderScoreCall call) => new(true, [], tick, tick, Hz, default, default,
            [new(processor, new CpuCounterFrame {
                Aperf = new("read_msr", 0, tick, tick, Hz, default, default, 0xE8, 1, 1),
                Mperf = new("read_msr", 0, tick, tick, Hz, default, default, 0xE7, 1, 1) }, [])]) { Call = call };
        (BlenderSceneResult Scene, BlenderRenderWindow Window) Evidence(string name, int pid)
        {
            var call = new BlenderScoreCall(Run, Capture, "scoring", 1, "pipe-one", name + "-checksum", pid);
            var window = new BlenderRenderWindow { Call = call, Scene = name, SceneCacheKey = call.SceneChecksum,
                ScenePath = "fixture", ProcessId = pid, TimestampFrequency = Hz, StartedTimestamp = Hz - 10, EndedTimestamp = 2 * Hz + 10,
                RenderSucceeded = true, Status = "complete", Start = new(null, null, Snapshot(Hz - 20, call)), End = new(null, null, Snapshot(2 * Hz + 20, call)) };
            var scene = new BlenderSceneResult(name, "5.2.0 LTS", "launcher", "CPU", call.SceneChecksum, "Windows", 1, 1, 180, 30, 1.2)
            { NumberOfSamples = 3, TimeForSamples = 1, ScoreTiming = new(call, new(1, 2, Hz, 2 * Hz, Hz), "score_window_covered_only", null) };
            return (scene, window);
        }
        var monster = Evidence("monster", 431);
        var junkshop = Evidence("junkshop", 432);
        var suite = new { phase = "scoring", index = 1, renderPipeName = "pipe-one", timestampFrequency = Hz,
            blenderSha256 = BlenderOpenDataRuntime.ScoreBlenderSha256, confirmedProfile = context.ProfileLabel, status = "incomplete",
            scenes = new[] { monster.Scene, junkshop.Scene }, renderWindows = new[] { monster.Window, junkshop.Window },
            totalSamplesPerMinute = (double?)null, averagePackagePowerW = (double?)null,
            exitCode = 0, activeProcessCount = 0, error = (string?)null };
        var trace = new { stageContext = context, captureId = Capture, confirmedProfile = context.ProfileLabel, timestampFrequency = Hz,
            timestampSource = BlenderSceneTiming.SystemClock, status = "capture_incomplete", cancelled = false, errors = Array.Empty<string>(),
            renderTelemetry = new { scope = monster.Window.Scope, counters = new { logicalProcessors = new[] { processor }, closeResult = (object?)null } },
            suites = new[] { suite }, summary = (object?)null };
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };
        var manifest = JsonSerializer.SerializeToNode(new { schemaVersion = 1, captureTrace = trace }, options)!;
        var t = manifest["captureTrace"]!;
        var s = t["suites"]![0]!;
        edit?.Invoke(t, s, s["scenes"]![0]!, s["renderWindows"]![0]!);
        using var doc = JsonDocument.Parse(manifest.ToJsonString());
        return BlenderCpuStageReport.Format(doc.RootElement, "fixture.json", "fixture");
    }
}
