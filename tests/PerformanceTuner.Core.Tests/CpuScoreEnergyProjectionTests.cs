using PerformanceTuner.Core;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class CpuScoreEnergyProjectionTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(ScoreEnergyUnknownSemanticsRejectsFlagsAndKeepsScores), ScoreEnergyUnknownSemanticsRejectsFlagsAndKeepsScores),
        (nameof(ScoreEnergyUsesExactBlenderClockEndpoints), ScoreEnergyUsesExactBlenderClockEndpoints),
        (nameof(ScoreEnergyProjectionWeightsCoverageWithoutClippingOrBridging), ScoreEnergyProjectionWeightsCoverageWithoutClippingOrBridging),
        (nameof(ScoreEnergyProjectionWorksWithNullClockAndRejectsIdentityMismatch), ScoreEnergyProjectionWorksWithNullClockAndRejectsIdentityMismatch),
        (nameof(ScoreEnergyManifestRejectsClaimsAndPreservesOptionalFailures), ScoreEnergyManifestRejectsClaimsAndPreservesOptionalFailures)
    ];

    private static void ScoreEnergyUnknownSemanticsRejectsFlagsAndKeepsScores()
    {
        var trace = Trace();
        var timing = Timing(trace.RunId, trace.CaptureId);
        var result = CpuScoreEnergyProjection.Calculate(trace, timing.Call!, timing,
            [new(1, 2, 0, 10_000_000)], semanticsEvidenceId: null);

        TestAssert.Equal("unknown_semantics", result!.Status);
        TestAssert.Equal(3, result.CandidateIntervalCount);
        TestAssert.Equal(0, result.AcceptedIntervalCount);
        TestAssert.True(result.AveragePackagePowerW is null && result.EnergyJ is null);
        TestAssert.True(result.SemanticsEvidenceId is null);
    }

    private static void ScoreEnergyProjectionWeightsCoverageWithoutClippingOrBridging()
    {
        var trace = Trace();
        var timing = Timing(trace.RunId, trace.CaptureId);
        var result = CpuScoreEnergyProjection.Calculate(trace, timing.Call!, timing,
            [new(1, 2, 0, 10_000_000), new(3, 4, 30_000_000, 50_000_000)],
            semanticsEvidenceId: "fixture-not-device-proof");

        TestAssert.Equal("partial", result!.Status);
        TestAssert.Equal(2, result.AcceptedIntervalCount);
        TestAssert.True(Math.Abs(result.EnergyJ!.Value - 180) < 1e-9);
        TestAssert.True(Math.Abs(result.DeviceSeconds!.Value - 3) < 1e-9);
        TestAssert.True(Math.Abs(result.AveragePackagePowerW!.Value - 60) < 1e-9);
        TestAssert.True(Math.Abs(result.CoveredHostSeconds!.Value - 3) < 1e-9);
        TestAssert.True(Math.Abs(result.HostEnvelopeSeconds!.Value - 5) < 1e-9);
        TestAssert.True(Math.Abs(result.GapSeconds!.Value - 2) < 1e-9);
        TestAssert.True(Math.Abs(result.CoverageRatio!.Value - 0.6) < 1e-9);
        foreach (var invalid in new CpuEnergyMappedInterval[][]
        {
            [new(1, 3, 0, 30_000_000)], [new(1, 2, -1, 10_000_000)],
            [new(3, 4, 30_000_000, 50_000_001)], [new(1, 2, 0, 10_000_000), new(1, 2, 0, 10_000_000)],
            [new(3, 4, 30_000_000, 50_000_000), new(1, 2, 0, 10_000_000)]
        })
            TestAssert.Equal("invalid", CpuScoreEnergyProjection.Calculate(trace, timing.Call!, timing, invalid,
                "fixture-not-device-proof")!.Status);
        trace.Samples[1] = trace.Samples[1] with { Error = "emi_read_failed", EnergyPwh = null, DeviceTime100Ns = null };
        TestAssert.Equal("invalid", CpuScoreEnergyProjection.Calculate(trace, timing.Call!, timing,
            [new(1, 3, 0, 30_000_000)], "fixture-not-device-proof")!.Status);
    }

    private static void ScoreEnergyUsesExactBlenderClockEndpoints()
    {
        var trace = Trace();
        var timing = Timing(trace.RunId, trace.CaptureId);
        // First scored monster window in the 75 W recording.
        var observed = new BlenderScoreInterval(154426.07252420002, 154457.02584810002,
            1_544_260_725_242, 1_544_570_258_481, 10_000_000);
        CpuScoreEnergyEvidence? Project(BlenderScoreInterval interval) =>
            CpuScoreEnergyProjection.Calculate(trace, timing.Call!, timing with { Interval = interval }, null, null);
        TestAssert.True(Project(observed) is { Status: "unknown_semantics", AveragePackagePowerW: null });
        TestAssert.True(Project(observed with { StartQpc = observed.StartQpc + 1 }) is null);
        TestAssert.True(Project(observed with { EndSeconds = Math.BitIncrement(observed.EndSeconds) }) is null);
        TestAssert.True(Project(observed with { EndSeconds = double.NaN }) is null);
        const long ambiguous = (1L << 32) * 10_000_000;
        TestAssert.True(Project(observed with { EndQpc = ambiguous, EndSeconds = 4294967296 }) is null);
    }

    private static void ScoreEnergyProjectionWorksWithNullClockAndRejectsIdentityMismatch()
    {
        var trace = Trace();
        var timing = Timing(trace.RunId, trace.CaptureId);
        var accepted = CpuScoreEnergyProjection.Calculate(trace, timing.Call!, timing,
            [new(1, 2, 0, 10_000_000)], "fixture-not-device-proof");
        TestAssert.True(accepted!.AveragePackagePowerW.HasValue);

        var wrong = Timing(Guid.NewGuid(), trace.CaptureId);
        TestAssert.True(CpuScoreEnergyProjection.Calculate(trace, wrong.Call!, wrong, null, "fixture-not-device-proof") is null);
        TestAssert.True(CpuScoreEnergyProjection.Calculate(trace, timing.Call!, timing with
            { Interval = timing.Interval! with { QpcFrequency = 1000 } }, null, null) is null);
    }

    private static void ScoreEnergyManifestRejectsClaimsAndPreservesOptionalFailures()
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var manifest = CpuStageManifestReaderTests.CompleteManifest();
        var suite = manifest["captureTrace"]!["suites"]![4]!;
        var call = suite["scenes"]![0]!["scoreTiming"]!["call"]!.Deserialize<BlenderScoreCall>(options)!;
        var stream = new CpuFullEnergyTrace
        {
            RunId = call.RunId, CaptureId = call.CaptureId, Phase = call.Phase, Index = call.Index,
            SourceId = "emi-v2/RAPL_Package0_PKG", TimestampFrequency = 10_000_000,
            TargetIntervalMilliseconds = 250, SamplingStartedTimestamp = 9_000_000,
            SamplingStoppedTimestamp = 21_000_000, SamplingJoined = true
        };
        stream.Samples.Add(new(1, 100, 10_000_000, 10_000_000, 10_000_001, null));
        stream.Samples.Add(new(2, 10_000_000_100, 20_000_000, 19_999_999, 20_000_000, null));
        suite["fullEnergy"] = JsonSerializer.SerializeToNode(stream, options);
        suite["fullEnergy"]!["updateSemanticsVerified"] = true;
        suite["fullEnergy"]!["semanticsEvidenceId"] = "asserted-by-file";
        suite["scenes"]![0]!["scoreEnergy"] = new JsonObject { ["averagePackagePowerW"] = 999, ["status"] = "covered" };
        var captureTrace = manifest["captureTrace"]!;
        captureTrace["cleanup"] = JsonSerializer.SerializeToNode(new BlenderCaptureCleanup { CaptureReturned = true }, options);
        captureTrace["preparation"] = new JsonArray();
        foreach (var savedSuite in captureTrace["suites"]!.AsArray())
        {
            savedSuite!["workerJoined"] = true;
            savedSuite["cleanup"] = JsonSerializer.SerializeToNode(new BlenderProcessCleanup
            { StartAttempted = true, StartReturned = true, CompletionObserved = true, SessionDisposed = true }, options);
        }
        var stage = manifest["captureTrace"]!["stageContext"]!;
        stage["measurementKind"] = "cpu_gaming75_4w3s_v1";
        stage["workloadId"] = GcuFullCpuContract.ForPower(75).Workload;
        var read = CpuStageManifestReader.ReadFull(JsonSerializer.SerializeToElement(manifest), "fixture.json", GcuFullCpuKind.Gaming75);
        TestAssert.True(read.Complete);
        var scene = JsonSerializer.SerializeToElement(read.Measurement.Rounds[4].Scenes[0], options);
        TestAssert.Equal("unknown_semantics", scene.GetProperty("scoreEnergy").GetProperty("status").GetString()!);
        TestAssert.Equal(JsonValueKind.Null, scene.GetProperty("scoreEnergy").GetProperty("averagePackagePowerW").ValueKind);
        TestAssert.Equal(1, scene.GetProperty("scoreEnergy").GetProperty("candidateIntervalCount").GetInt32());
        TestAssert.True(read.Measurement.Rounds[4].Scenes[0].ActualAverageClockMHz is null);
        TestAssert.True(read.Measurement.Rounds[4].Scenes[0].ScoreWindowAveragePackagePowerW is null);
        var fractional = manifest.DeepClone();
        var interval = fractional["captureTrace"]!["suites"]![4]!["scenes"]![0]!["scoreTiming"]!["interval"]!;
        interval["endQpc"] = 20_000_001;
        foreach (var (seconds, expected) in new[] { (2.0000001000000003, "unknown_semantics"), (2.0000001, "invalid") })
        {
            interval["endSeconds"] = seconds;
            var projected = CpuStageManifestReader.ReadFull(JsonSerializer.SerializeToElement(fractional), "fixture.json",
                GcuFullCpuKind.Gaming75).Measurement.Rounds[4].Scenes[0];
            TestAssert.Equal(expected, projected.ScoreEnergy!.Status);
            TestAssert.True(projected.ScoreEnergy.AveragePackagePowerW is null && projected.SamplesPerMinute == 180);
        }
        string report = System.Net.WebUtility.HtmlDecode(BlenderCpuStageReport.Format(JsonSerializer.SerializeToElement(manifest), "fixture.json", "fixture"));
        TestAssert.True(report.Contains("独立计分窗功耗", StringComparison.Ordinal) && report.Contains("unknown_semantics", StringComparison.Ordinal));
        TestAssert.True(report.Contains("清理确认：已确认", StringComparison.Ordinal));
        TestAssert.True(report.Contains(GcuFullCpuContract.ForPower(75).Workload, StringComparison.Ordinal));
        var at60 = manifest.DeepClone();
        at60["captureTrace"]!["stageContext"]!["measurementKind"] = GcuFullCpuContract.ForPower(60).KindName;
        at60["captureTrace"]!["stageContext"]!["workloadId"] = GcuFullCpuContract.ForPower(60).Workload;
        at60["captureTrace"]!["stageContext"]!["requestedPowerLimitW"] = 60;
        string report60 = BlenderCpuStageReport.Format(JsonSerializer.SerializeToElement(at60), "fixture.json", "fixture");
        TestAssert.True(report60.Contains(GcuFullCpuContract.ForPower(60).Workload, StringComparison.Ordinal));
        TestAssert.True(!report60.Contains("全程保持75 W", StringComparison.Ordinal));
        foreach (string fault in new[] { "run", "capture", "phase", "index", "frequency", "sequence", "nullsample", "sampletype", "type", "pipe", "pid", "scene" })
        {
            var altered = manifest.DeepClone(); var round = altered["captureTrace"]!["suites"]![4]!;
            var energy = round["fullEnergy"]!;
            if (fault is "run" or "capture") energy[fault == "run" ? "runId" : "captureId"] = Guid.NewGuid();
            if (fault == "phase") energy["phase"] = "warmup";
            if (fault == "index") energy["index"] = 2;
            if (fault == "frequency") energy["timestampFrequency"] = 1000;
            if (fault == "sequence") energy["samples"]![1]!["sequence"] = 1;
            if (fault == "nullsample") energy["samples"]![1] = null;
            if (fault == "sampletype") energy["samples"]![1]!["energyPwh"] = "invalid optional sample";
            if (fault == "type") round["fullEnergy"] = "invalid optional stream";
            if (fault == "pipe") round["scenes"]![0]!["scoreTiming"]!["call"]!["pipe"] = "other";
            if (fault == "pid") round["scenes"]![0]!["scoreTiming"]!["call"]!["processId"] = 999;
            if (fault == "scene") round["scenes"]![0]!["scoreTiming"]!["call"]!["sceneChecksum"] = "other";
            var result = CpuStageManifestReader.ReadFull(JsonSerializer.SerializeToElement(altered), "fixture.json", GcuFullCpuKind.Gaming75);
            TestAssert.True(result.Complete);
            TestAssert.Equal(180.0, result.Measurement.Rounds[4].Scenes[0].SamplesPerMinute!.Value);
            var evidence = JsonSerializer.SerializeToElement(result.Measurement.Rounds[4].Scenes[0], options).GetProperty("scoreEnergy");
            TestAssert.True(evidence.ValueKind == JsonValueKind.Null || evidence.GetProperty("status").GetString() == "invalid");
            string damagedReport = BlenderCpuStageReport.Format(JsonSerializer.SerializeToElement(altered), "fixture.json", "fixture", out bool complete);
            TestAssert.True(complete && damagedReport.Contains("清理确认：已确认", StringComparison.Ordinal));
        }
        var unsafeCleanup = manifest.DeepClone();
        unsafeCleanup["captureTrace"]!["suites"]![4]!["workerJoined"] = false;
        string unsafeReport = System.Net.WebUtility.HtmlDecode(BlenderCpuStageReport.Format(JsonSerializer.SerializeToElement(unsafeCleanup), "fixture.json", "fixture"));
        TestAssert.True(unsafeReport.Contains("清理确认：未确认", StringComparison.Ordinal) && unsafeReport.Contains("worker_not_joined", StringComparison.Ordinal));
        unsafeCleanup["captureTrace"]!["cleanup"]!["captureReturned"] = "invalid required cleanup";
        TestAssert.Throws<JsonException>(() => BlenderCpuStageReport.Format(JsonSerializer.SerializeToElement(unsafeCleanup), "fixture.json", "fixture"));
        stage.AsObject().Remove("measurementKind");
        stage["workloadId"] = CpuStageManifestReader.ScoreClockWorkloadId;
        var legacy = CpuStageManifestReader.Read(JsonSerializer.SerializeToElement(manifest), "fixture.json");
        TestAssert.True(!JsonSerializer.SerializeToElement(legacy.Measurement.Rounds[4].Scenes[0], options).TryGetProperty("scoreEnergy", out _));
    }

    private static CpuFullEnergyTrace Trace()
    {
        var trace = new CpuFullEnergyTrace
        {
            RunId = Guid.NewGuid(), CaptureId = Guid.NewGuid(), Phase = "scoring", Index = 1,
            SourceId = "emi-v2/RAPL_Package0_PKG", TimestampFrequency = 10_000_000,
            TargetIntervalMilliseconds = 250
        };
        trace.Samples.Add(new(1, 0, 0, 0, 1, null));
        trace.Samples.Add(new(2, 10_000_000_000, 10_000_000, 10_000_000, 10_000_000, null));
        trace.Samples.Add(new(3, 20_000_000_000, 20_000_000, 30_000_000, 30_000_000, null));
        trace.Samples.Add(new(4, 60_000_000_000, 40_000_000, 50_000_000, 50_000_000, null));
        return trace;
    }

    private static BlenderSceneScoreTiming Timing(Guid run, Guid capture)
    {
        var call = new BlenderScoreCall(run, capture, "scoring", 1, "pipe", "scene", 123);
        return new(call, new(0, 5, 0, 50_000_000, 10_000_000), null, null);
    }
}
