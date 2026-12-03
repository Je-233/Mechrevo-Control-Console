using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class GamePl1RecordTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GameRecordUsesLastAppliedObservation), GameRecordUsesLastAppliedObservation),
        (nameof(GameRecordCancelledConfirmationUsesLastAppliedObservation), GameRecordCancelledConfirmationUsesLastAppliedObservation),
        (nameof(GameRecordTimingRoundTripsAndLegacyStaysUnknown), GameRecordTimingRoundTripsAndLegacyStaysUnknown),
        (nameof(GameRecordRejectsIncompleteTimingObjects), GameRecordRejectsIncompleteTimingObjects),
        (nameof(GameRecordKeepsSettingAndLowMeasuredPowerSeparate), GameRecordKeepsSettingAndLowMeasuredPowerSeparate),
        (nameof(GameScoreClockMissingEvidenceKeepsPartialAndRestores), GameScoreClockMissingEvidenceKeepsPartialAndRestores),
        (nameof(GameScoreClockMissingCounterReadKeepsPartialAndRestores), GameScoreClockMissingCounterReadKeepsPartialAndRestores),
        (nameof(GameScoreClockForeignRoundKeepsPartialAndRestores), GameScoreClockForeignRoundKeepsPartialAndRestores),
        (nameof(GameScoreClockSevenRoundsKeepNineScoredScenesAndRestore), GameScoreClockSevenRoundsKeepNineScoredScenesAndRestore),
        (nameof(GameScoreClockKnownUncoveredWindowKeepsScoreAndRestores), GameScoreClockKnownUncoveredWindowKeepsScoreAndRestores),
        (nameof(GameScoreClockInstantStopKeepsPartialAndRestores), GameScoreClockInstantStopKeepsPartialAndRestores),
        (nameof(GameScoreClockSustainedStopKeepsPartialAndRestores), GameScoreClockSustainedStopKeepsPartialAndRestores),
        (nameof(GameScoreClockCancellationKeepsPartialAndRestores), GameScoreClockCancellationKeepsPartialAndRestores),
        (nameof(GameRecordKeepsPartialMeasurementOnThermalStop), GameRecordKeepsPartialMeasurementOnThermalStop),
        (nameof(GameRecordKeepsMeasurementWhenRestoreFails), GameRecordKeepsMeasurementWhenRestoreFails),
        (nameof(GameRecordNoLoadHasNoMeasurement), GameRecordNoLoadHasNoMeasurement),
        (nameof(GameRecordCancellationKeepsPartialMeasurement), GameRecordCancellationKeepsPartialMeasurement),
        (nameof(GameRecordCallbackRetainsEvidenceBeforeCaptureThrows), GameRecordCallbackRetainsEvidenceBeforeCaptureThrows),
        (nameof(GameRecordJsonPreservesEvidenceAndLegacyResult), GameRecordJsonPreservesEvidenceAndLegacyResult),
        (nameof(GameMeasurementMapsActualValuesAndSuppressesIncompleteMean), GameMeasurementMapsActualValuesAndSuppressesIncompleteMean),
        (nameof(GameMeasurementPreservesThermalPolicyAndStopEvidence), GameMeasurementPreservesThermalPolicyAndStopEvidence),
        (nameof(GameMeasurementLegacyThermalFieldsStayUnknown), GameMeasurementLegacyThermalFieldsStayUnknown),
        (nameof(GameThermalManifestAndLogKeepPartialStopEvidence), GameThermalManifestAndLogKeepPartialStopEvidence),
        (nameof(GameResultRejectsIncompleteThermalObjects), GameResultRejectsIncompleteThermalObjects)
    ];
    private static void GameRecordUsesLastAppliedObservation()
    {
        var window = new Window(); var clock = new GamePl1ControlTests.TestClock(); int reads = 0;
        var result = BlenderGamePl1Stage.RunControlledAsync(Guid.NewGuid(),null,window,
            () => ++reads == 2 ? new(80,80,165) : window.State.Values,
            (e,_,_) => { TestAssert.True(e.Verified); return Task.CompletedTask; },
            _ => {},CancellationToken.None,clock).GetAwaiter().GetResult();
        TestAssert.True(result.WorkStarted && result.Record!.ControlVerified && result.Recovery.Status == RecoveryStatus.Restored);
        var observations = result.Record!.Observations;
        TestAssert.Equal(2,observations.Count(o => o.Phase == "applied"));
        TestAssert.Equal(observations.Last(o => o.Phase == "applied"),result.Record.SettingsEvidence!.Applied);
        TestAssert.Equal(80,observations[1].Firmware!.Pl1);
    }

    private static void GameRecordCancelledConfirmationUsesLastAppliedObservation()
    {
        var window = new Window(); var clock = new GamePl1ControlTests.TestClock(); int reads = 0;
        using var stop = new CancellationTokenSource(); clock.OnDelay = stop.Cancel;
        var result = BlenderGamePl1Stage.RunControlledAsync(Guid.NewGuid(),null,window,
            () => ++reads == 2 ? new(80,80,165) : window.State.Values,
            (_,_,_) => throw new InvalidOperationException("work must not start"),
            _ => {},stop.Token,clock).GetAwaiter().GetResult();
        TestAssert.True(!result.WorkStarted && result.Cancelled && result.Record!.ControlVerified && result.Recovery.Status == RecoveryStatus.Restored);
        TestAssert.Equal(result.Record!.Observations.Last(o => o.Phase == "applied"),result.Record.SettingsEvidence!.Applied);
    }

    private static void GameRecordTimingRoundTripsAndLegacyStaysUnknown()
    {
        var result = Run(new Window(),(_,_) => Task.FromResult<GamePl1Measurement?>(null),null);
        var saved = JsonSerializer.Deserialize<GamePl1Result>(JsonSerializer.Serialize(result))!;
        TestAssert.True(saved.WriteTimings!.SequenceEqual(result.WriteTimings!));
        TestAssert.True(saved.Record!.Observations.SequenceEqual(result.Record!.Observations));
        TestAssert.True(saved.WriteTimings!.Count == 2 && saved.Record.Observations.All(o => o.UiReadTiming is not null && o.FirmwareReadTiming is not null));
        const string oldResult = """
            {"WorkStarted":false,"Cancelled":false,"WriteAttempted":false,"Recovery":{"Status":0},"Error":null}
            """;
        const string oldObservation = """
            {"Phase":"before","Utc":"2026-12-01T00:00:00+00:00","Window":{"Id":"old","Values":{"Pl1":80,"Pl2":80,"Pl4":165}},"Firmware":{"Pl1":80,"Pl2":80,"Pl4":165}}
            """;
        TestAssert.True(JsonSerializer.Deserialize<GamePl1Result>(oldResult)!.WriteTimings is null);
        var old = JsonSerializer.Deserialize<GamePl1Observation>(oldObservation)!;
        TestAssert.True(old.UiReadTiming is null && old.FirmwareReadTiming is null);
    }

    private static void GameRecordRejectsIncompleteTimingObjects()
    {
        var result = Run(new Window(),(_,_) => Task.FromResult<GamePl1Measurement?>(null),null);
        var complete = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(result))!;
        foreach (string kind in new[] { "write", "ui", "firmware" })
        {
            var timing = kind == "write" ? complete["WriteTimings"]![0]!["Timing"]!
                : complete["Record"]!["Observations"]![0]![kind == "ui" ? "UiReadTiming" : "FirmwareReadTiming"]!;
            foreach (string field in timing.AsObject().Select(item => item.Key))
            {
                var changed = complete.DeepClone();
                var target = kind == "write" ? changed["WriteTimings"]![0]!["Timing"]!
                    : changed["Record"]!["Observations"]![0]![kind == "ui" ? "UiReadTiming" : "FirmwareReadTiming"]!;
                target.AsObject().Remove(field);
                TestAssert.Throws<JsonException>(() => JsonSerializer.Deserialize<GamePl1Result>(changed.ToJsonString()));
            }
        }
    }
    private static void GameMeasurementPreservesThermalPolicyAndStopEvidence()
    {
        var policy = new BlenderThermalPolicy("gaming75-sustained-v1",80,95,90,10000,"per-suite-observed");
        var stop = new BlenderThermalStop("sustained",92,90,10025,10250,10255,225);
        var trace = new BlenderOpenDataCaptureTrace { ThermalPolicy=policy, Status="capture_incomplete" };
        trace.Errors.Add("持续高温停止");
        trace.Suites.Add(new() { Phase="warmup",Index=1,ThermalStop=stop });
        var summary = BlenderGamePl1Stage.Summarize(trace,"thermal-manifest.json");
        var saved = JsonSerializer.Deserialize<GamePl1Measurement>(JsonSerializer.Serialize(summary))!;
        TestAssert.Equal(policy,saved.ThermalPolicy);
        TestAssert.Equal(stop,saved.Rounds.Single().ThermalStop);
        TestAssert.True(saved.MeanSamplesPerMinute is null && saved.Status == "capture_incomplete");
        TestAssert.True(saved.Errors.Contains("持续高温停止"));
    }

    private static void GameMeasurementLegacyThermalFieldsStayUnknown()
    {
        const string oldJson = """
            {"Status":"capture_incomplete","Cancelled":false,"ManifestPath":"old.json",
             "Rounds":[{"Phase":"warmup","Index":1,"Status":"incomplete","TotalSamplesPerMinute":null,
             "AveragePackagePowerW":34.3,"MeanTemperatureC":77.9,"MaximumTemperatureC":86,"Scenes":[]}],
             "MeanSamplesPerMinute":null,"Errors":["CPU 86°C 停测"]}
            """;
        var legacy = JsonSerializer.Deserialize<GamePl1Measurement>(oldJson)!;
        TestAssert.True(legacy.ThermalPolicy is null && legacy.Rounds.Single().ThermalStop is null);
        TestAssert.True(legacy.Status == "capture_incomplete" && legacy.MeanSamplesPerMinute is null);
        TestAssert.Equal("CPU 86°C 停测",legacy.Errors.Single());
    }

    private static void GameThermalManifestAndLogKeepPartialStopEvidence()
    {
        string directory = Path.Combine(JsonStore.AllowedWorkspaceRoot,".test-data","thermal-report",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string stdout = Path.Combine(directory,"stdout.txt"), stderr = Path.Combine(directory,"stderr.txt");
        File.WriteAllText(stdout,"partial"); File.WriteAllText(stderr,"");
        var trace = new BlenderOpenDataCaptureTrace
        {
            ThermalPolicy=new("gaming75-sustained-v1",80,95,90,10000,"per-suite-observed"),
            TimestampFrequency=1000
        };
        trace.Suites.Add(new() { Phase="warmup",Index=1,StandardOutputPath=stdout,StandardErrorPath=stderr,
            ThermalStop=new("instant",96,95,50,1050,1055,1000) });
        bool completed = BlenderOpenDataCaptureLog.Write(trace,directory,new(DateTimeOffset.UnixEpoch,DateTimeOffset.UnixEpoch,0,2000,1000));
        TestAssert.True(!completed);
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory,BlenderOpenDataCaptureLog.ManifestFileName)));
        var saved = json.RootElement.GetProperty("captureTrace");
        TestAssert.Equal("gaming75-sustained-v1",saved.GetProperty("thermalPolicy").GetProperty("version").GetString());
        TestAssert.Equal("instant",saved.GetProperty("suites")[0].GetProperty("thermalStop").GetProperty("kind").GetString());
        TestAssert.Equal("capture_incomplete",saved.GetProperty("status").GetString());
        string log = File.ReadAllText(Path.Combine(directory,BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(log.Contains("gaming75-sustained-v1") && log.Contains("95°C") && log.Contains("90°C") && log.Contains("10000"));
        TestAssert.True(log.Contains("即时温度触线") && log.Contains("96°C") && log.Contains("50 ms"));
        TestAssert.True(log.Contains("套间") && log.Contains("不合并"));
        string legacyDirectory = Path.Combine(directory,"legacy");
        Directory.CreateDirectory(legacyDirectory);
        BlenderOpenDataCaptureLog.Write(new(),legacyDirectory,new(DateTimeOffset.UnixEpoch,DateTimeOffset.UnixEpoch,0,0,1000));
        string legacyLog = File.ReadAllText(Path.Combine(legacyDirectory,BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(legacyLog.Contains("旧版/未记录") && !legacyLog.Contains("gaming75-sustained-v1"));
    }

    private static void GameResultRejectsIncompleteThermalObjects()
    {
        var measurement = Measurement() with
        {
            ThermalPolicy=new("gaming75-sustained-v1",80,95,90,10000,"per-suite-observed"),
            Rounds=[Measurement().Rounds.Single() with { ThermalStop=new("instant",95,95,null,100,101,null) }]
        };
        var result = Run(new Window(),(_,_)=>Task.FromResult<GamePl1Measurement?>(measurement),Guid.NewGuid());
        var complete = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(result))!;
        foreach (bool policy in new[] { true,false })
        {
            var source = policy ? complete["Record"]!["Measurement"]!["ThermalPolicy"]!
                : complete["Record"]!["Measurement"]!["Rounds"]![0]!["ThermalStop"]!;
            foreach (var field in source.AsObject().Select(item=>item.Key))
            {
                var changed = complete.DeepClone();
                var target = policy ? changed["Record"]!["Measurement"]!["ThermalPolicy"]!
                    : changed["Record"]!["Measurement"]!["Rounds"]![0]!["ThermalStop"]!;
                target.AsObject().Remove(field);
                TestAssert.Throws<JsonException>(()=>JsonSerializer.Deserialize<GamePl1Result>(changed.ToJsonString()));
            }
        }
    }

    private sealed class Window : IGamePl1Window
    {
        internal GamePlWindowState State = new("game-profile-1", new(80,80,165));
        internal bool FailRestore;
        public GamePlWindowState Read() => State;
        public void SetPl1(GamePlWindowState expected, int target)
        {
            if (target == 80 && FailRestore) throw new InvalidOperationException("fixture_restore_failed");
            State = State with { Values = State.Values with { Pl1 = target } };
        }
    }
    internal static GamePl1Measurement Measurement(string status = "capture_completed") =>
        new(status, false, "fixture-manifest.json",
            [new("scoring",1,"complete",90,42.5,65,70,[new("monster",30,40,"complete")])],
            status == "capture_completed" ? 90 : null, status == "capture_completed" ? [] : ["CPU 86 °C 停测"]);
    private static GamePl1Result Run(Window window, Func<GamePl1SettingsEvidence,CancellationToken,Task<GamePl1Measurement?>> work,
        Guid? captureId, CancellationToken token = default) =>
        BlenderGamePl1Stage.RunControlledAsync(Guid.Parse("f9e1da46-794d-45e5-9bb6-3d6525ba3bd7"),captureId,
            window,()=>window.State.Values,async (e,t,save)=>save(await work(e,t)),_=>{},token).GetAwaiter().GetResult();
    private static void GameRecordKeepsSettingAndLowMeasuredPowerSeparate()
    {
        var window = new Window(); var captureId = Guid.NewGuid();
        var result = Run(window, (e,t) => { TestAssert.True(e.Verified); return Task.FromResult<GamePl1Measurement?>(Measurement()); },captureId);
        var record = result.Record!;
        TestAssert.True(record is not null && record.ControlVerified && !record.FormalEligible);
        TestAssert.Equal(captureId,record!.CaptureId!.Value);
        TestAssert.Equal(75d,record.RequestedPowerLimitW);
        TestAssert.Equal(42.5,record.Measurement!.Rounds[0].AveragePackagePowerW!.Value);
        TestAssert.Equal(RecoveryStatus.Restored,result.Recovery.Status);
        TestAssert.True(result.Error is null && record.Observations.Select(o=>o.Phase).SequenceEqual(new[]{"before","applied","before-restore","restored"}));
    }
    private static void GameScoreClockMissingEvidenceKeepsPartialAndRestores()
    {
        var (result, exit) = RunGameScoreClock(GamingScoreFault.MissingMarker);
        var last = AssertRejectedLastScene(result, exit);
        TestAssert.True(last.ScoreTiming is { Call: not null, Interval: null, Issue: not null } &&
            last.ScoreTiming.Issue.Contains("PT_SCORE_WINDOW_V1", StringComparison.Ordinal));
    }

    private static void GameScoreClockMissingCounterReadKeepsPartialAndRestores()
    {
        var (result, exit) = RunGameScoreClock(GamingScoreFault.MissingCounterRead);
        var last = AssertRejectedLastScene(result, exit);
        TestAssert.True(last.ScoreTiming is { Interval: not null, CounterCoverage: "missing_or_invalid_counter_evidence" });
    }

    private static void GameScoreClockForeignRoundKeepsPartialAndRestores()
    {
        var (result, exit) = RunGameScoreClock(GamingScoreFault.PreviousRoundTiming);
        var last = AssertRejectedLastScene(result, exit);
        var previous = result.Record!.Measurement!.Rounds[5].Scenes.Single(scene => scene.Scene == "classroom");
        TestAssert.True(previous.ScoreTiming is { Call.Index: 2, Interval: not null, Issue: null });
        TestAssert.True(last.ScoreTiming is { Call.Index: 2, Interval: null, Issue: not null }
            && last.ScoreTiming.Issue.Contains("错配", StringComparison.Ordinal));
    }

    private static GamePl1SceneMeasurement AssertRejectedLastScene(GamePl1Result result, int exit)
    {
        TestAssert.Equal(1, exit);
        var measurement = result.Record!.Measurement!;
        TestAssert.True(result.Error is not null && !result.Cancelled && !measurement.Cancelled);
        TestAssert.Equal("capture_incomplete", measurement.Status);
        TestAssert.True(measurement.MeanSamplesPerMinute is null && measurement.Errors.Count > 0);
        TestAssert.Equal(7, measurement.Rounds.Count);
        var scoring = measurement.Rounds.Where(round => round.Phase == "scoring").ToArray();
        TestAssert.Equal(9, scoring.Sum(round => round.Scenes.Count));
        TestAssert.Equal(8, scoring.SelectMany(round => round.Scenes.Where(scene => round.Index != 3 || scene.Scene != "classroom"))
            .Count(scene => scene.ScoreTiming is { Interval: not null, Issue: null }));
        var last = scoring[^1].Scenes.Single(scene => scene.Scene == "classroom");
        TestAssert.Equal(18000d, last.SamplesPerMinute);
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(measurement.ManifestPath!));
        var saved = manifest.RootElement.GetProperty("captureTrace");
        TestAssert.Equal("capture_incomplete", saved.GetProperty("status").GetString());
        TestAssert.Equal(JsonValueKind.Null, saved.GetProperty("summary").ValueKind);
        var savedScene = saved.GetProperty("suites")[6].GetProperty("scenes")[2];
        TestAssert.Equal(18000d, savedScene.GetProperty("samplesPerMinute").GetDouble());
        var savedTiming = savedScene.GetProperty("scoreTiming");
        TestAssert.Equal(last.ScoreTiming!.Issue, savedTiming.GetProperty("issue").GetString());
        TestAssert.Equal(last.ScoreTiming.CounterCoverage, savedTiming.GetProperty("counterCoverage").GetString());
        return last;
    }

    private static void GameScoreClockSevenRoundsKeepNineScoredScenesAndRestore()
    {
        var (result, exit) = RunGameScoreClock();
        TestAssert.Equal(0, exit);
        TestAssert.True(result.Error is null && !result.Cancelled);
        var record = result.Record!;
        var measurement = record.Measurement!;
        TestAssert.Equal("capture_completed", measurement.Status);
        TestAssert.Equal(36000d, measurement.MeanSamplesPerMinute);
        TestAssert.True(!measurement.Cancelled && measurement.Errors.Count == 0);
        TestAssert.True(measurement.Rounds.Select(round => (round.Phase, round.Index)).SequenceEqual(
            [("warmup", 1), ("warmup", 2), ("warmup", 3), ("warmup", 4), ("scoring", 1), ("scoring", 2), ("scoring", 3)]));
        string path = measurement.ManifestPath!;
        byte[] bytes = File.ReadAllBytes(path);
        using var manifest = JsonDocument.Parse(bytes);
        string report = BlenderCpuStageReport.Format(manifest.RootElement, path,
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)));
        var rows = report.Split('\n', StringSplitOptions.TrimEntries)
            .SkipWhile(line => !line.StartsWith("## 逐场景计分边界", StringComparison.Ordinal))
            .Where(line => line.StartsWith("| scoring/", StringComparison.Ordinal)).ToArray();
        TestAssert.Equal(9, rows.Length);
        var trace = manifest.RootElement.GetProperty("captureTrace");
        TestAssert.Equal(BlenderSceneTiming.SystemClock, trace.GetProperty("timestampSource").GetString());
        TestAssert.Equal(BlenderOpenDataRuntime.ScoreBlenderSha256, trace.GetProperty("blender").GetProperty("sha256").GetString());
        long previousEnd = 0;
        int rowIndex = 0;
        foreach (var round in measurement.Rounds.Where(round => round.Phase == "scoring"))
        {
            TestAssert.True(round.Scenes.Select(scene => scene.Scene).SequenceEqual(["monster", "junkshop", "classroom"]));
            TestAssert.True(round.Scenes.Select(scene => scene.SamplesPerMinute).SequenceEqual(new double?[] { 6000, 12000, 18000 }));
            var savedSuite = trace.GetProperty("suites")[3 + round.Index];
            var postLaunch = savedSuite.GetProperty("temperatureChecks")[1].GetProperty("call").GetProperty("afterTimestamp").GetInt64();
            int sceneIndex = 0;
            foreach (var scene in round.Scenes)
            {
                var timing = scene.ScoreTiming!;
                TestAssert.True(timing.Issue is null && timing.Interval is { QpcFrequency: 10_000_000 });
                TestAssert.True(timing.Call is { Phase: "scoring" } call && call.RunId == record.RunId &&
                    call.CaptureId == record.CaptureId && call.Index == round.Index);
                TestAssert.Equal("score_window_covered_only", timing.CounterCoverage);
                long start = postLaunch + new long[] { 20_000, 150_000, 280_000 }[sceneIndex++];
                long end = start + 100_000;
                TestAssert.Equal(start, timing.Interval!.StartQpc);
                TestAssert.Equal(end, timing.Interval.EndQpc);
                TestAssert.True(previousEnd < start && end < savedSuite.GetProperty("endedTimestamp").GetInt64());
                previousEnd = end;
                string expected = FormattableString.Invariant($"| scoring/{round.Index} | {scene.Scene} | {scene.SamplesPerMinute:0} | {start} | {end} | 10000000 | {round.Index * 100 + sceneIndex} | 仅覆盖计分段 | — |");
                TestAssert.Equal(expected, rows[rowIndex++]);
            }
        }
    }

    private static void GameScoreClockKnownUncoveredWindowKeepsScoreAndRestores()
    {
        var (result, exit) = RunGameScoreClock(GamingScoreFault.LateCounterRead);
        TestAssert.Equal(0, exit);
        TestAssert.True(result.Error is null && !result.Cancelled);
        var measurement = result.Record!.Measurement!;
        TestAssert.Equal("capture_completed", measurement.Status);
        var last = measurement.Rounds[^1].Scenes.Single(scene => scene.Scene == "classroom");
        TestAssert.True(last.ScoreTiming is { Interval: not null, CounterCoverage: "score_window_not_covered", Issue: null });
        TestAssert.Equal(18000d, last.SamplesPerMinute);
    }

    private static void GameScoreClockInstantStopKeepsPartialAndRestores()
    {
        var (result, exit) = RunGameScoreClock(temperature: suite =>
            suite is { Phase: "scoring", Index: 2 } && suite.TemperatureChecks.Count == 1 ? 95 : 65);
        var stopped = AssertPartialSecondScoringRound(result, exit, cancelled: false);
        TestAssert.True(stopped.ThermalStop is { Kind: "instant", TemperatureCelsius: 95, ThresholdCelsius: 95 });
    }

    private static void GameScoreClockSustainedStopKeepsPartialAndRestores()
    {
        var (result, exit) = RunGameScoreClock(temperature: suite => suite is { Phase: "scoring", Index: 2 } ? 90 : 65,
            holdSecondScoringRound: true);
        var stopped = AssertPartialSecondScoringRound(result, exit, cancelled: false);
        TestAssert.True(stopped.ThermalStop is { Kind: "sustained", TemperatureCelsius: 90, ThresholdCelsius: 90,
            ObservedDurationMilliseconds: 10000, SustainedSinceTimestamp: not null });
    }

    private static void GameScoreClockCancellationKeepsPartialAndRestores()
    {
        using var stop = new CancellationTokenSource();
        var (result, exit) = RunGameScoreClock(temperature: suite =>
        {
            if (suite is { Phase: "scoring", Index: 2 } && suite.TemperatureChecks.Count == 1) stop.Cancel();
            return 65;
        }, token: stop.Token);
        var interrupted = AssertPartialSecondScoringRound(result, exit, cancelled: true);
        TestAssert.True(interrupted.ThermalStop is null);
    }

    private static GamePl1RoundMeasurement AssertPartialSecondScoringRound(GamePl1Result result, int exit, bool cancelled)
    {
        TestAssert.Equal(1, exit);
        TestAssert.Equal(cancelled, result.Cancelled);
        if (!cancelled) TestAssert.True(result.Error is not null);
        var measurement = result.Record!.Measurement!;
        TestAssert.Equal(cancelled, measurement.Cancelled);
        TestAssert.Equal("capture_incomplete", measurement.Status);
        TestAssert.True(measurement.MeanSamplesPerMinute is null && measurement.Rounds.Count == 6);
        var completed = measurement.Rounds[4];
        TestAssert.True(completed is { Phase: "scoring", Index: 1, Status: "complete", Scenes.Count: 3 });
        TestAssert.True(completed.Scenes.All(scene => scene.ScoreTiming?.Interval is not null));
        var stopped = measurement.Rounds[5];
        TestAssert.True(stopped is { Phase: "scoring", Index: 2, Status: "incomplete", TotalSamplesPerMinute: null, Scenes.Count: 0 });
        return stopped;
    }

    private static (GamePl1Result Result, int Exit) RunGameScoreClock(GamingScoreFault fault = GamingScoreFault.None,
        Func<BlenderOpenDataSuiteTrace, int>? temperature = null, bool holdSecondScoringRound = false, CancellationToken token = default)
    {
        var window = new Window();
        Guid runId = Guid.NewGuid(), captureId = Guid.NewGuid();
        int exit = -1;
        var result = BlenderGamePl1Stage.RunControlledAsync(runId, captureId, window, () => window.State.Values,
            (settings, stop, save) =>
            {
                exit = BlenderOpenDataCaptureTests.CaptureGaming75Fixture(runId, captureId, settings,
                    (trace, manifest) => save(BlenderGamePl1Stage.Summarize(trace, manifest)), stop, fault, temperature, holdSecondScoringRound);
                return Task.CompletedTask;
            }, _ => { }, token, new GamePl1ControlTests.TestClock()).GetAwaiter().GetResult();
        var record = result.Record!;
        TestAssert.True(result.WorkStarted && record.ControlVerified && !record.FormalEligible);
        TestAssert.Equal(RecoveryStatus.Restored, result.Recovery.Status);
        TestAssert.True(record.Observations.Select(o => o.Phase).SequenceEqual(["before", "applied", "before-restore", "restored"]));
        TestAssert.True(record.Observations.Select(o => o.Firmware!.Pl1).SequenceEqual([80, 75, 75, 80]));
        TestAssert.True(record.Observations.All(o => o.Window!.Values == o.Firmware));
        TestAssert.Equal(new GamePlValues(80, 80, 165), window.State.Values);
        var measurement = record.Measurement!;
        TestAssert.Equal(new BlenderThermalPolicy("gaming75-sustained-v1", 80, 95, 90, 10000, "per-suite-observed"), measurement.ThermalPolicy);
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(measurement.ManifestPath!));
        var saved = manifest.RootElement.GetProperty("captureTrace");
        var context = saved.GetProperty("stageContext");
        TestAssert.True(context.GetProperty("scoreClock").GetBoolean() && context.GetProperty("controlVerified").GetBoolean());
        TestAssert.Equal(BlenderCpuStage.ScoreClockWorkloadId, context.GetProperty("workloadId").GetString());
        TestAssert.Equal(runId, context.GetProperty("runId").GetGuid());
        TestAssert.Equal(captureId, saved.GetProperty("captureId").GetGuid());
        return (result, exit);
    }

    private static void GameRecordKeepsPartialMeasurementOnThermalStop()
    {
        var window = new Window();
        var result = Run(window, (_,_)=>Task.FromResult<GamePl1Measurement?>(Measurement("capture_incomplete")),Guid.NewGuid());
        TestAssert.True(result.Record!.ControlVerified && result.Error!.Contains("未完成"));
        TestAssert.Equal("capture_incomplete",result.Record.Measurement!.Status);
        TestAssert.True(result.Record.Measurement.MeanSamplesPerMinute is null && result.Record.Measurement.Rounds.Count == 1);
        TestAssert.Equal(RecoveryStatus.Restored,result.Recovery.Status);
    }
    private static void GameRecordKeepsMeasurementWhenRestoreFails()
    {
        var window = new Window { FailRestore=true };
        var result = Run(window, (_,_)=>Task.FromResult<GamePl1Measurement?>(Measurement()),Guid.NewGuid());
        TestAssert.Equal(RecoveryStatus.Failed,result.Recovery.Status);
        TestAssert.True(result.Record!.ControlVerified && result.Record.Measurement!.MeanSamplesPerMinute == 90);
    }
    private static void GameRecordNoLoadHasNoMeasurement()
    {
        var result = Run(new Window(), (_,_)=>Task.FromResult<GamePl1Measurement?>(null),null);
        TestAssert.True(result.Record!.ControlVerified && result.Record.CaptureId is null && result.Record.Measurement is null);
        TestAssert.Equal(RecoveryStatus.Restored,result.Recovery.Status);
    }
    private static void GameRecordCancellationKeepsPartialMeasurement()
    {
        using var stop = new CancellationTokenSource();
        var result = Run(new Window(), (_,_)=> { stop.Cancel(); return Task.FromResult<GamePl1Measurement?>(Measurement("capture_incomplete") with { Cancelled=true }); },Guid.NewGuid(),stop.Token);
        TestAssert.True(result.Cancelled && result.Record!.Measurement!.Cancelled);
        TestAssert.Equal(RecoveryStatus.Restored,result.Recovery.Status);
    }
    private static void GameRecordJsonPreservesEvidenceAndLegacyResult()
    {
        var result = Run(new Window(),(_,_)=>Task.FromResult<GamePl1Measurement?>(Measurement()),Guid.NewGuid());
        var saved=JsonSerializer.Deserialize<GamePl1Result>(JsonSerializer.Serialize(result))!;
        TestAssert.True(saved.Record!.ControlVerified && saved.Record.Measurement!.Rounds[0].Scenes[0].RenderAveragePackagePowerW == 40);
        TestAssert.Equal(result.Recovery,saved.Recovery);
        var legacy=JsonSerializer.Deserialize<GamePl1Result>("{\"WorkStarted\":true,\"Cancelled\":false,\"WriteAttempted\":true,\"Recovery\":{\"Status\":2,\"Reason\":null},\"Error\":null}")!;
        TestAssert.True(legacy.Record is null && legacy.Recovery.Status == RecoveryStatus.Restored);
    }
    private static void GameRecordCallbackRetainsEvidenceBeforeCaptureThrows()
    {
        var window=new Window();
        var result=BlenderGamePl1Stage.RunControlledAsync(Guid.NewGuid(),Guid.NewGuid(),window,()=>window.State.Values,
            (_,_,save)=>{ save(Measurement("capture_incomplete")); throw new IOException("fixture_after_capture_failure"); },
            _=>{},CancellationToken.None).GetAwaiter().GetResult();
        TestAssert.Equal(RecoveryStatus.Restored,result.Recovery.Status);
        TestAssert.True(result.Error!.Contains("fixture_after_capture_failure") && result.Record!.Measurement!.Rounds.Count==1);
    }
    private static void GameMeasurementMapsActualValuesAndSuppressesIncompleteMean()
    {
        var trace=new BlenderOpenDataCaptureTrace { Status="capture_completed",
            Summary=new(new Dictionary<string,BlenderScoreRange>(),new(90,80,100,20)) };
        var suite=new BlenderOpenDataSuiteTrace { Phase="scoring",Index=1,Status="complete",AveragePackagePowerW=42.5,TotalSamplesPerMinute=90 };
        suite.TemperatureChecks.Add(new(true,null,null,100,30,70));
        trace.Suites.Add(suite);
        var complete=BlenderGamePl1Stage.Summarize(trace,"fixture.json");
        TestAssert.Equal(42.5,complete.Rounds[0].AveragePackagePowerW!.Value);
        TestAssert.Equal(70,complete.Rounds[0].MaximumTemperatureC!.Value);
        TestAssert.Equal(90d,complete.MeanSamplesPerMinute!.Value);
        trace.Status="capture_incomplete"; trace.Errors.Add("temperature_stop");
        var partial=BlenderGamePl1Stage.Summarize(trace,"fixture.json");
        TestAssert.True(partial.MeanSamplesPerMinute is null && partial.Rounds.Count==1 && partial.Errors.Contains("temperature_stop"));
    }
}

