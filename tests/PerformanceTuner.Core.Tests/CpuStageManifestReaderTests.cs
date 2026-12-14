using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class CpuStageManifestReaderTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuCpuManifestProjectionKeepsSevenRounds), GcuCpuManifestProjectionKeepsSevenRounds),
        (nameof(GcuCpuManifestProjectionPreservesPartial), GcuCpuManifestProjectionPreservesPartial),
        (nameof(CpuManifestReaderMatchesExistingRejections), CpuManifestReaderMatchesExistingRejections),
        (nameof(CpuClockReaderComputesVerifiedSceneWindow), CpuClockReaderComputesVerifiedSceneWindow),
        (nameof(CpuClockReaderMatchesBlenderNanosecondConversion), CpuClockReaderMatchesBlenderNanosecondConversion),
        (nameof(CpuClockReaderKeepsIncompleteEvidenceNull), CpuClockReaderKeepsIncompleteEvidenceNull)
    ];

    private static readonly Guid Run = new("00000000-0000-4000-8000-000000000001");
    private static readonly Guid Capture = new("00000000-0000-4000-8000-000000000002");
    private const string ManifestPath = "fixture.json";
    private const string AppliedPath = ".tools/gcu-pl1-control/results/00000000000040008000000000000001/Applied.json";
    private static readonly string AppliedSha256 = new('A', 64);

    private static void GcuCpuManifestProjectionKeepsSevenRounds()
    {
        var manifest = CompleteManifest();
        using var document = JsonDocument.Parse(manifest.ToJsonString());
        var read = CpuStageManifestReader.Read(document.RootElement, ManifestPath);
        string report = BlenderCpuStageReport.Format(document.RootElement, ManifestPath, "fixture", out bool reportComplete);

        TestAssert.True(read.Complete && reportComplete);
        TestAssert.Equal(Run, read.RunId);
        TestAssert.Equal<Guid?>(Capture, read.CaptureId);
        TestAssert.Equal(OperatingMode.Gaming, read.Mode);
        TestAssert.Equal(75d, read.RequestedPowerLimitW);
        TestAssert.Equal("scan", read.Stage);
        TestAssert.Equal(1, read.MeasurementIndex);
        TestAssert.Equal("游戏", read.ProfileLabel);
        TestAssert.True(read.ScoreClock && read.SettingsEvidence is null);
        TestAssert.Equal("blender-cpu-5.2.0-three-scenes-4w3s-score-clock-v1", read.WorkloadId);
        TestAssert.True(read.DiagnosticSource is { Kind: "gcu_service_diagnostic" } source
            && source.RunId == Run && source.EvidenceRelativePath == AppliedPath && source.EvidenceSha256 == AppliedSha256);
        TestAssert.Equal("capture_completed", read.Measurement.Status);
        TestAssert.Equal(ManifestPath, read.Measurement.ManifestPath);
        TestAssert.Equal<double?>(540d, read.Measurement.MeanSamplesPerMinute);
        TestAssert.True(!read.Measurement.Cancelled && read.Measurement.Errors.Count == 0);
        TestAssert.True(read.Measurement.Rounds.Select(round => (round.Phase, round.Index)).SequenceEqual(
            [("warmup", 1), ("warmup", 2), ("warmup", 3), ("warmup", 4), ("scoring", 1), ("scoring", 2), ("scoring", 3)]));
        TestAssert.Equal(3, read.Measurement.Rounds.Count(round => round.Phase == "scoring"));
        foreach (var round in read.Measurement.Rounds)
        {
            TestAssert.Equal<double?>(540d, round.TotalSamplesPerMinute);
            TestAssert.True(round.Scenes.Select(scene => scene.Scene).SequenceEqual(["monster", "junkshop", "classroom"]));
            TestAssert.True(round.Scenes.All(scene => scene.SamplesPerMinute == 180 && scene.RenderStatus == "complete"));
        }
        TestAssert.True(CpuGpuMeasurement.MeasurementFailure(read.Measurement) is null);
        TestAssert.True(report.Contains("ControlVerified=false") && report.Contains("FormalEligible=false")
            && report.Contains("ActualAverageClockMHz=null"));

        foreach (string diagnostic in new[] { "qpc", "coverage", "missingCapture" })
        {
            var changed = manifest.DeepClone();
            var trace = changed["captureTrace"]!;
            var suite = trace["suites"]![4]!;
            if (diagnostic == "qpc") suite["scenes"]![0]!["scoreTiming"]!["interval"]!["endQpc"] = 20_000_100L;
            if (diagnostic == "coverage") suite["renderWindows"]![0]!["end"]!.AsObject().Remove("counters");
            if (diagnostic == "missingCapture") trace.AsObject().Remove("captureId");
            using var changedDocument = JsonDocument.Parse(changed.ToJsonString());
            var diagnosed = CpuStageManifestReader.Read(changedDocument.RootElement, ManifestPath);
            string diagnosticReport = BlenderCpuStageReport.Format(changedDocument.RootElement, ManifestPath, "fixture", out bool complete);
            TestAssert.True(diagnosed.Complete && complete);
            TestAssert.Equal<double?>(540d, diagnosed.Measurement.MeanSamplesPerMinute);
            TestAssert.True(CpuGpuMeasurement.MeasurementFailure(diagnosed.Measurement) is null);
            TestAssert.True(diagnosticReport.Contains(diagnostic switch
                { "qpc" => "结束 QPC", "coverage" => "结束侧", _ => "CaptureId" }));
            if (diagnostic == "missingCapture") TestAssert.True(diagnosed.CaptureId is null);
        }
    }

    private static void GcuCpuManifestProjectionPreservesPartial()
    {
        var manifest = CompleteManifest();
        var trace = manifest["captureTrace"]!;
        trace["status"] = "capture_incomplete";
        trace["cancelled"] = true;
        trace["errors"]!.AsArray().Add("fixture worker stopped");
        trace["summary"] = null;
        var suites = trace["suites"]!.AsArray();
        suites.RemoveAt(6);
        suites.RemoveAt(5);
        var partialSuite = suites[4]!;
        partialSuite["status"] = "incomplete";
        partialSuite["totalSamplesPerMinute"] = null;
        partialSuite["averagePackagePowerW"] = null;
        partialSuite["error"] = "fixture scene interrupted";
        partialSuite["scenes"]!.AsArray().RemoveAt(2);
        partialSuite["renderWindows"]!.AsArray().RemoveAt(2);
        partialSuite["renderWindows"]![1]!["status"] = "incomplete";
        partialSuite["renderWindows"]![1]!["renderSucceeded"] = false;
        partialSuite["scenes"]![1]!["scoreTiming"]!["interval"] = null;
        partialSuite["scenes"]![1]!["scoreTiming"]!["issue"] = "日志缺少 END";

        using var document = JsonDocument.Parse(manifest.ToJsonString());
        var read = CpuStageManifestReader.Read(document.RootElement, ManifestPath);
        string report = BlenderCpuStageReport.Format(document.RootElement, ManifestPath, "fixture", out bool reportComplete);
        TestAssert.True(!read.Complete && !reportComplete && read.Measurement.MeanSamplesPerMinute is null);
        TestAssert.Equal("capture_incomplete", read.Measurement.Status);
        TestAssert.True(read.Measurement.Cancelled && read.Measurement.Errors.Contains("fixture worker stopped"));
        TestAssert.Equal(5, read.Measurement.Rounds.Count);
        var partial = read.Measurement.Rounds[4];
        TestAssert.Equal("scoring", partial.Phase);
        TestAssert.Equal(1, partial.Index);
        TestAssert.Equal("incomplete", partial.Status);
        TestAssert.True(partial.TotalSamplesPerMinute is null && partial.AveragePackagePowerW is null);
        TestAssert.True(partial.Scenes.Select(scene => scene.Scene).SequenceEqual(["monster", "junkshop"]));
        TestAssert.Equal<double?>(180d, partial.Scenes[0].SamplesPerMinute);
        TestAssert.Equal("complete", partial.Scenes[0].RenderStatus);
        TestAssert.Equal("incomplete", partial.Scenes[1].RenderStatus);
        TestAssert.True(partial.Scenes[1].ScoreTiming is { Interval: null, Issue: "日志缺少 END" });
        TestAssert.True(CpuGpuMeasurement.MeasurementFailure(read.Measurement) is not null);
        TestAssert.True(report.Contains("记录不完整") && report.Contains("日志缺少 END") && !report.Contains("## 已记录的后三轮统计"));
    }

    private static void CpuManifestReaderMatchesExistingRejections()
    {
        var manifest = CompleteManifest();
        (string Name, Action<JsonNode> Edit)[] invalid =
        [
            ("schema", data => data["schemaVersion"] = 2),
            ("missing identity", data => data["captureTrace"]!.AsObject().Remove("stageContext")),
            ("empty run", data => data["captureTrace"]!["stageContext"]!["runId"] = Guid.Empty),
            ("mode", data => data["captureTrace"]!["stageContext"]!["mode"] = "unknown"),
            ("stage", data => data["captureTrace"]!["stageContext"]!["stage"] = "diagnostic"),
            ("power", data => data["captureTrace"]!["stageContext"]!["requestedPowerLimitW"] = 0),
            ("measurement index", data => data["captureTrace"]!["stageContext"]!["measurementIndex"] = 0),
            ("workload", data => data["captureTrace"]!["stageContext"]!["workloadId"] = "unknown"),
            ("legacy control", data => data["captureTrace"]!["stageContext"]!["controlVerified"] = true),
            ("formal", data => data["captureTrace"]!["stageContext"]!["formalEligible"] = true),
            ("average clock", data => data["captureTrace"]!["stageContext"]!["actualAverageClockMHz"] = 3000),
            ("profile", data => data["captureTrace"]!["confirmedProfile"] = "狂飙"),
            ("source kind", data => data["captureTrace"]!["stageContext"]!["diagnosticSource"]!["kind"] = "window"),
            ("source run", data => data["captureTrace"]!["stageContext"]!["diagnosticSource"]!["runId"] = Capture),
            ("source hash", data => data["captureTrace"]!["stageContext"]!["diagnosticSource"]!["evidenceSha256"] = "bad"),
            ("round order", data => data["captureTrace"]!["suites"]![0]!["index"] = 2),
            ("round profile", data => data["captureTrace"]!["suites"]![0]!["confirmedProfile"] = "狂飙"),
            ("duplicate scene", data => data["captureTrace"]!["suites"]![0]!["scenes"]![0]!["scene"] = "classroom"),
            ("device", data => data["captureTrace"]!["suites"]![0]!["scenes"]![0]!["deviceType"] = "GPU"),
            ("version", data => data["captureTrace"]!["suites"]![0]!["scenes"]![0]!["blenderVersion"] = "other"),
            ("summary", data => data["captureTrace"]!["summary"]!["suiteTotals"]!["meanSamplesPerMinute"] = -1),
            ("telemetry scope", data => data["captureTrace"]!["renderTelemetry"]!["scope"] = "score"),
            ("render scope", data => data["captureTrace"]!["suites"]![0]!["renderWindows"]![0]!["scope"] = "score"),
            ("power scope", data => data["captureTrace"]!["suites"]![0]!["renderWindows"]![0]!["powerScope"] = "score"),
            ("render clock", data => data["captureTrace"]!["suites"]![0]!["renderWindows"]![0]!["actualAverageClockMHz"] = 3000),
            ("render status", data => data["captureTrace"]!["suites"]![0]!["renderWindows"]![0]!["status"] = "unknown")
        ];
        foreach (var (name, edit) in invalid)
        {
            var changed = manifest.DeepClone();
            edit(changed);
            using var document = JsonDocument.Parse(changed.ToJsonString());
            MustReject(() => BlenderCpuStageReport.Format(document.RootElement, ManifestPath, "fixture"), "report: " + name);
            MustReject(() => CpuStageManifestReader.Read(document.RootElement, ManifestPath), "reader: " + name);
        }

        var renderIncomplete = manifest.DeepClone();
        renderIncomplete["captureTrace"]!["suites"]![0]!["renderWindows"]![0]!["status"] = "incomplete";
        using var renderDocument = JsonDocument.Parse(renderIncomplete.ToJsonString());
        var read = CpuStageManifestReader.Read(renderDocument.RootElement, ManifestPath);
        _ = BlenderCpuStageReport.Format(renderDocument.RootElement, ManifestPath, "fixture", out bool reportComplete);
        TestAssert.True(read.Complete && reportComplete);
        TestAssert.Equal("incomplete", read.Measurement.Rounds[0].Scenes[0].RenderStatus);
        TestAssert.True(CpuGpuMeasurement.MeasurementFailure(read.Measurement) is not null);
    }

    private static void CpuClockReaderComputesVerifiedSceneWindow()
    {
        var manifest = ClockManifest();
        using var document = JsonDocument.Parse(manifest.ToJsonString());
        var read = CpuStageManifestReader.Read(document.RootElement, ManifestPath);
        var scene = read.Measurement.Rounds[4].Scenes[0];
        TestAssert.Equal<double?>(750, scene.ActualAverageClockMHz);
        TestAssert.Equal<double?>(36, scene.ScoreWindowAveragePackagePowerW);
        string report = BlenderCpuStageReport.Format(document.RootElement, ManifestPath, "fixture", out bool complete);
        TestAssert.True(complete && read.Complete && report.Contains("ActualAverageClockMHz=750")
            && report.Contains("synthetic-latch-proof") && report.Contains("FormalEligible=false")
            && report.Contains("ControlVerified=false"));
    }

    private static void CpuClockReaderMatchesBlenderNanosecondConversion()
    {
        var manifest = ClockManifest();
        var scene = manifest["captureTrace"]!["suites"]![4]!["scenes"]![0]!;
        var interval = scene["scoreTiming"]!["interval"]!;
        var evidence = scene["clockEvidence"]!;
        interval["startQpc"] = 10_000_002;
        interval["endQpc"] = 20_000_002;
        interval["startSeconds"] = 1.0000002000000001;
        interval["endSeconds"] = 2.0000002;
        foreach (var window in evidence["processorWindows"]!.AsArray().Append(evidence["powerWindow"]))
        {
            window!["startTimestamp"] = 10_000_002;
            window["endTimestamp"] = 20_000_002;
        }
        double? ReadClock()
        {
            evidence["window"] = interval.DeepClone();
            return CpuStageManifestReader.Read(JsonSerializer.SerializeToElement(manifest), ManifestPath)
                .Measurement.Rounds[4].Scenes[0].ActualAverageClockMHz;
        }
        TestAssert.Equal<double?>(750, ReadClock());
        interval["startSeconds"] = 1.0000002;
        TestAssert.Equal<double?>(null, ReadClock());
    }

    private static void CpuClockReaderKeepsIncompleteEvidenceNull()
    {
        foreach (var fault in new[] { "legacy", "semantics", "proof", "tsc", "processors", "counter-window", "power-window", "foreign", "qpf", "score", "incomplete", "cancelled", "suite-failure", "missing-summary", "duplicate-render", "power-duration", "missing-power", "clock-source", "render-failed" })
        {
            var manifest = ClockManifest();
            var trace = manifest["captureTrace"]!;
            var scene = trace["suites"]![4]!["scenes"]![0]!;
            var evidence = scene["clockEvidence"]!;
            switch (fault)
            {
                case "legacy": scene.AsObject().Remove("clockEvidence"); break;
                case "semantics": evidence["updateSemanticsVerified"] = false; break;
                case "proof": evidence["verificationEvidence"] = ""; break;
                case "tsc": evidence["referenceClockSource"] = "cpuid.16h-specification"; break;
                case "processors": evidence["processorWindows"]!.AsArray().RemoveAt(1); break;
                case "counter-window": evidence["processorWindows"]![0]!["startTimestamp"] = 9999999; break;
                case "power-window": evidence["powerWindow"]!["startTimestamp"] = 9999999; break;
                case "foreign": evidence["call"]!["captureId"] = Guid.NewGuid(); break;
                case "qpf": trace["timestampFrequency"] = 999; break;
                case "score": scene["timeForSamples"] = 2; break;
                case "incomplete": trace["status"] = "capture_incomplete"; trace["summary"] = null; break;
                case "cancelled": trace["cancelled"] = true; break;
                case "suite-failure": trace["suites"]![4]!["exitCode"] = 1; break;
                case "missing-summary": trace["summary"] = null; break;
                case "duplicate-render": trace["suites"]![4]!["renderWindows"]!.AsArray().Add(trace["suites"]![4]!["renderWindows"]![0]!.DeepClone()); break;
                case "power-duration": evidence["powerWindow"]!["endDeviceTime100Ns"] = 30000000UL; break;
                case "missing-power": evidence.AsObject().Remove("powerWindow"); break;
                case "clock-source": trace["timestampSource"] = "unverified-clock"; break;
                case "render-failed": trace["suites"]![4]!["renderWindows"]![0]!["renderSucceeded"] = false; break;
            }
            using var document = JsonDocument.Parse(manifest.ToJsonString());
            var read = CpuStageManifestReader.Read(document.RootElement, ManifestPath);
            var projected = read.Measurement.Rounds[4].Scenes[0];
            TestAssert.Equal<double?>(null, projected.ActualAverageClockMHz);
            string report = BlenderCpuStageReport.Format(document.RootElement, ManifestPath, "fixture");
            TestAssert.True(!report.Contains("ActualAverageClockMHz=750") && report.Contains("FormalEligible=false"));
        }
    }

    internal static JsonNode ClockManifest()
    {
        var manifest = CompleteManifest();
        var scene = manifest["captureTrace"]!["suites"]![4]!["scenes"]![0]!;
        scene["clockEvidence"] = JsonSerializer.SerializeToNode(new
        {
            call = scene["scoreTiming"]!["call"]!.DeepClone(),
            window = scene["scoreTiming"]!["interval"]!.DeepClone(),
            counterSource = "synthetic-latched-aperf-mperf", counterSemantics = "latched-common-window-v1",
            updateSemanticsVerified = true, verificationEvidence = "synthetic-latch-proof",
            referenceClockSource = "tsc", tscFrequencyMHz = 1000,
            workloadProcessorIds = new[] { 0, 1 },
            processorWindows = new[] { new CpuClockCounterWindow(0, 2, 1, 10000000, 20000000), new CpuClockCounterWindow(1, 1, 3, 10000000, 20000000) },
            powerWindow = new { startTimestamp = 10000000L, endTimestamp = 20000000L, timestampFrequency = 10000000L,
                startEnergyPwh = 100UL, endEnergyPwh = 10000000100UL, startDeviceTime100Ns = 10000000UL, endDeviceTime100Ns = 20000000UL }
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        return manifest;
    }

    internal static JsonNode CompleteManifest()
    {
        JsonNode? manifest = null;
        Action<JsonNode, JsonNode, JsonNode, JsonNode> retain = (trace, _, _, _) => manifest = trace.Parent!.DeepClone();
        // Reuse the existing in-memory timing fixture without changing another worker's file.
        var report = typeof(BlenderSceneTimingReportTests).GetMethod("Report", BindingFlags.Static | BindingFlags.NonPublic)!;
        _ = report.Invoke(null, [retain]);
        var trace = manifest!["captureTrace"]!;
        var stage = trace["stageContext"]!;
        stage["mode"] = "gaming";
        stage["requestedPowerLimitW"] = 75;
        stage["profileLabel"] = "游戏";
        stage["diagnosticSource"] = new JsonObject
        {
            ["kind"] = "gcu_service_diagnostic", ["runId"] = Run,
            ["evidenceRelativePath"] = AppliedPath, ["evidenceSha256"] = AppliedSha256
        };
        trace["confirmedProfile"] = "游戏";
        trace["status"] = "capture_completed";
        var template = trace["suites"]![0]!.DeepClone();
        var classroom = template["scenes"]![1]!.DeepClone();
        classroom["scene"] = "classroom";
        classroom["sceneChecksum"] = "classroom-checksum";
        classroom["scoreTiming"]!["call"]!["sceneChecksum"] = "classroom-checksum";
        classroom["scoreTiming"]!["call"]!["processId"] = 433;
        template["scenes"]!.AsArray().Add(classroom);
        var classroomWindow = template["renderWindows"]![1]!.DeepClone();
        classroomWindow["scene"] = "classroom";
        classroomWindow["sceneCacheKey"] = "classroom-checksum";
        classroomWindow["processId"] = 433;
        classroomWindow["call"]!["sceneChecksum"] = "classroom-checksum";
        classroomWindow["call"]!["processId"] = 433;
        foreach (string side in new[] { "start", "end" })
        {
            classroomWindow[side]!["counters"]!["call"]!["sceneChecksum"] = "classroom-checksum";
            classroomWindow[side]!["counters"]!["call"]!["processId"] = 433;
        }
        template["renderWindows"]!.AsArray().Add(classroomWindow);
        var suites = trace["suites"]!.AsArray();
        suites.Clear();
        for (int ordinal = 0; ordinal < 7; ordinal++)
        {
            var suite = template.DeepClone();
            string phase = ordinal < 4 ? "warmup" : "scoring";
            int index = ordinal < 4 ? ordinal + 1 : ordinal - 3;
            suite["phase"] = phase;
            suite["index"] = index;
            suite["status"] = "complete";
            suite["confirmedProfile"] = "游戏";
            suite["totalSamplesPerMinute"] = 540;
            suite["averagePackagePowerW"] = 50;
            foreach (var scene in suite["scenes"]!.AsArray())
            {
                scene!["scoreTiming"]!["call"]!["phase"] = phase;
                scene["scoreTiming"]!["call"]!["index"] = index;
            }
            foreach (var window in suite["renderWindows"]!.AsArray())
            {
                window!["call"]!["phase"] = phase;
                window["call"]!["index"] = index;
                foreach (string side in new[] { "start", "end" })
                {
                    window[side]!["counters"]!["call"]!["phase"] = phase;
                    window[side]!["counters"]!["call"]!["index"] = index;
                }
            }
            suites.Add(suite);
        }
        trace["summary"] = JsonSerializer.SerializeToNode(new
        {
            sceneScores = new[] { "monster", "junkshop", "classroom" }.ToDictionary(scene => scene,
                _ => new BlenderScoreRange(180, 180, 180, 0)),
            suiteTotals = new BlenderScoreRange(540, 540, 540, 0)
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        return manifest!;
    }

    private static void MustReject(Action read, string name)
    {
        try { read(); }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException)
        { return; }
        throw new InvalidOperationException("Existing rejection was lost: " + name);
    }
}
