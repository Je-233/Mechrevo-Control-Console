using System.Text.Json;
using System.Globalization;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderSceneTimingTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(SceneTimingPairsRepeatedCallsAndPreservesTheOfficialScore), SceneTimingPairsRepeatedCallsAndPreservesTheOfficialScore),
        (nameof(SceneTimingIdentifiesMissingForeignAndDuplicateEvidence), SceneTimingIdentifiesMissingForeignAndDuplicateEvidence),
        (nameof(SceneTimingRejectsForeignCounterSnapshots), SceneTimingRejectsForeignCounterSnapshots),
        (nameof(SceneTimingRejectsTransposedLabelsAndKeepsPartialWindow), SceneTimingRejectsTransposedLabelsAndKeepsPartialWindow),
        (nameof(SceneTimingReplaysNineScoreRecordsWithSimulatedBoundaries), SceneTimingReplaysNineScoreRecordsWithSimulatedBoundaries),
        (nameof(SceneTimingReadsAllHistoricalRoundsWithoutEndpoints), SceneTimingReadsAllHistoricalRoundsWithoutEndpoints),
    ];

    private static readonly Guid Run = Guid.Parse("9c624175-ab59-4858-a2a0-09cb47d9f311");
    private static readonly Guid Capture = Guid.Parse("5af84344-258b-4972-9d9c-7d53ee35d750");
    private const long Hz = 10_000_000;
    private const string ScenePath = @"D:\Test Scenes\monster\s\main.blend";

    internal static (BlenderOpenDataCaptureTrace Trace, BlenderOpenDataSuiteTrace Suite, BlenderRenderWindow Window, string Raw) Fixture(int round, int pid)
    {
        var trace = new BlenderOpenDataCaptureTrace { StageContext = new(Run, OperatingMode.Office, 15, BlenderCpuStagePhase.Scan, 1) { ScoreClock = true },
            CaptureId = Capture, TimestampSource = "TimeProvider.System (Stopwatch)", TimestampFrequency = Hz };
        var suite = new BlenderOpenDataSuiteTrace { Phase = "scoring", Index = round, RenderPipeName = $"pipe-{round}", TimestampFrequency = Hz,
            BlenderSha256 = BlenderOpenDataRuntime.ScoreBlenderSha256, RenderWindows = [] };
        var call = new BlenderScoreCall(Run, Capture, suite.Phase, round, suite.RenderPipeName, "key", pid);
        var w = new BlenderRenderWindow { Scene = "monster", SceneCacheKey = "key", ScenePath = ScenePath, Call = call,
            ProcessId = pid, TimestampFrequency = Hz, StartedTimestamp = 9000000, EndedTimestamp = 21000000,
            Status = "complete", RenderSucceeded = true };
        suite.Scenes.Add(new("monster", "5.2.0 LTS", "launcher", "CPU", "key", "Windows", 12, 12, 180, 30, 1.2)
            { NumberOfSamples = 3, TimeForSamples = 1 });
        suite.RenderWindows.Add(w);
        trace.Suites.Add(suite);
        var label = JsonSerializer.Serialize(new { pipe = call.Pipe, pid, scenePath = ScenePath });
        var args = $"2026/12/02 12:00:00 benchmark.go:154: arguments: [--background --engine CYCLES {ScenePath} --python D:\\test\\main.py --log render -- --device-type CPU";
        var raw = string.Join('\n', args + " --warm-up]", "BLENDER: | PT_SCORE_WINDOW_V1 ignored-warmup", args + "]",
            "BLENDER: PT_SCORE_CALL_BEGIN_V1 " + label,
            $"BLENDER: | PT_SCORE_CLOCK_V1 phase=begin pid={pid} qpf={Hz} before=9000000 now_s=1 after=10000000",
            "BLENDER: | Render Scheduler Summary", "BLENDER: | Rendered 3 samples in 1.000000 seconds",
            "BLENDER: | PT_SCORE_WINDOW_V1 samples=3 start_s=1 end_s=2",
            $"BLENDER: | PT_SCORE_CLOCK_V1 phase=end pid={pid} qpf={Hz} before=20000000 now_s=2 after=21000000",
            "BLENDER: PT_SCORE_CALL_END_V1 " + label);
        return (trace, suite, w, raw);
    }

    private static void SceneTimingPairsRepeatedCallsAndPreservesTheOfficialScore()
    {
        foreach (var round in new[] { 1, 2 })
        {
            var (trace, suite, w, raw) = Fixture(round, 41);
            BlenderSceneTiming.Attach(trace, suite, raw);
            var timing = suite.Scenes.Single().ScoreTiming!;
            TestAssert.Equal(w.Call, timing.Call);
            TestAssert.Equal(10_000_000L, timing.Interval!.StartQpc);
            TestAssert.Equal(20_000_000L, timing.Interval.EndQpc);
            TestAssert.Equal(Hz, timing.Interval.QpcFrequency);
            TestAssert.Equal(180d, suite.Scenes.Single().SamplesPerMinute);
            TestAssert.Equal(timing, BlenderGamePl1Stage.Summarize(trace, null).Rounds.Single().Scenes.Single().ScoreTiming);
            TestAssert.True(w.ActualAverageClockMHz is null && !trace.StageContext!.FormalEligible);
        }
    }

    private static void SceneTimingIdentifiesMissingForeignAndDuplicateEvidence()
    {
        var (trace, suite, _, raw) = Fixture(1, 41);
        foreach (var (text, reason) in new[] { (raw.Replace("PT_SCORE_WINDOW_V1 samples", "absent samples"), "PT_SCORE_WINDOW_V1"),
            (Fixture(2, 41).Raw, "pipe-2"), (Fixture(1, 42).Raw, "42"), (raw + "\n" + raw, "重复"),
            (raw.Replace("samples in 1.000000", "samples in 1.100000"), ""),
            (raw.Replace("main.blend --python", "other.blend --python"), "场景"),
            (raw.Replace("PT_SCORE_CALL_END_V1", "missing-end"), "END") })
        {
            BlenderSceneTiming.Attach(trace, suite, text);
            var timing = suite.Scenes.Single().ScoreTiming!;
            TestAssert.True(timing.Interval is null && timing.Issue?.Contains(reason, StringComparison.Ordinal) == true);
        }
        trace.TimestampSource = "foreign-clock";
        BlenderSceneTiming.Attach(trace, suite, raw);
        TestAssert.True(suite.Scenes.Single().ScoreTiming is { Interval: null, Issue: not null });
    }

    private static void SceneTimingRejectsForeignCounterSnapshots()
    {
        var (trace, suite, w, raw) = Fixture(1, 41);
        var foreign = w.Call! with { RunId = Guid.NewGuid() };
        var sample = new BlenderRawCounterSnapshot(true, [], 0, 1, Hz, default, default, []) { Call = w.Call };
        w.Start = new(null, null, sample);
        w.End = new(null, null, sample with { Call = foreign });
        BlenderSceneTiming.Attach(trace, suite, raw);
        var timing = suite.Scenes.Single().ScoreTiming!;
        TestAssert.True(timing.Interval is not null && timing.CounterCoverage is null && timing.Issue!.Contains(foreign.RunId.ToString()));
    }

    private static void SceneTimingRejectsTransposedLabelsAndKeepsPartialWindow()
    {
        var assets = BlenderRenderAssets.Load(JsonStore.AllowedWorkspaceRoot);
        var (trace, suite, w, raw) = Fixture(1, 41);
        var scene = suite.Scenes[0];
        var trustedName = assets.SceneLabels.Single(pair => pair.Value == "monster");
        TestAssert.Equal("monster", assets.SceneLabels[trustedName.Key.ToUpperInvariant()]);
        w.Scene = trustedName.Value;
        suite.Scenes[0] = scene with { Scene = "junkshop" };
        BlenderSceneTiming.Attach(trace, suite, raw);
        TestAssert.True(suite.Scenes[0].ScoreTiming is { Interval: null, Issue: not null });
        suite.Scenes.Clear();
        TestAssert.Throws<InvalidDataException>(() => suite.RecordScores([scene with { Scene = "junkshop", SceneChecksum = trustedName.Key }], 180, assets.SceneLabels));
        TestAssert.Equal(0, suite.Scenes.Count);
        var partial = BlenderGamePl1Stage.Summarize(trace, null).Rounds.Single().Scenes.Single();
        TestAssert.Equal("monster", partial.Scene);
        TestAssert.True(partial.SamplesPerMinute is null && partial.ScoreTiming is null);
    }

    private static string HistoricalResults()
    {
        var key = Path.Combine(JsonStore.AllowedWorkspaceRoot, ".test-data", "scene-timing", "legacy-capture.txt");
        var captureId = Guid.ParseExact(File.ReadAllText(key).Trim(), "N");
        return Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/blender/results", $"blender-cpu-stage-{captureId:N}");
    }

    private static void SceneTimingReadsAllHistoricalRoundsWithoutEndpoints()
    {
        string manifest = Path.Combine(HistoricalResults(), BlenderOpenDataCaptureLog.ManifestFileName);
        string dir = Directory.CreateDirectory(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".test-data/scene-timing", Guid.NewGuid().ToString("N"))).FullName;
        string report = Path.Combine(dir, "history.md");
        TestAssert.Equal(0, BlenderCpuStageReport.Run([BlenderCpuStage.ReadFlag, "--manifest", manifest, "--output", report]));
        var rows = File.ReadLines(report).Where(line => line.StartsWith("| scoring/") && line.Contains("缺少计分起止")).ToArray();
        TestAssert.Equal(9, rows.Length);
        TestAssert.Equal(9, rows.Select(row => row.Split('|')[1].Trim() + row.Split('|')[2].Trim()).Distinct().Count());
    }

    private static void SceneTimingReplaysNineScoreRecordsWithSimulatedBoundaries()
    {
        var root = HistoricalResults();
        using var saved = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, BlenderOpenDataCaptureLog.ManifestFileName)));
        var traceJson = saved.RootElement.GetProperty("captureTrace");
        var opt = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var counterTrace = new BlenderRawCounterTrace();
        counterTrace.LogicalProcessors.AddRange(traceJson.GetProperty("renderTelemetry").GetProperty("counters").GetProperty("logicalProcessors")
            .Deserialize<PerformanceTuner.CpuTemperature.ProcessorAddress[]>(opt)!);
        var trace = Fixture(1, 41).Trace;
        trace.RenderTelemetry = new() { Launcher = new("fixture", "fixture", "fixture", "fixture"), Script = new("fixture", "fixture", []), Counters = counterTrace };
        int verified = 0;
        static string Seconds(long tick) => ((double)(tick * 100) * 1e-9).ToString("G17", CultureInfo.InvariantCulture);
        foreach (var original in traceJson.GetProperty("suites").EnumerateArray().Where(s => s.GetProperty("phase").GetString() == "scoring"))
        {
            int round = original.GetProperty("index").GetInt32();
            string directory = Path.Combine(root, "suites", "scoring", round.ToString("D2"));
            var scenes = BlenderOpenDataResultParser.Parse(File.ReadAllText(Path.Combine(directory, "stdout.json")), ["monster", "junkshop", "classroom"]);
            TestAssert.Equal<string?>(null, scenes.Error);
            var suite = Fixture(round, 41).Suite;
            suite.Scenes.Clear();
            suite.Scenes.AddRange(scenes.Scenes);
            suite.RenderWindows!.Clear();
            var lines = File.ReadAllLines(Path.Combine(directory, "stderr.txt")).ToList();
            foreach (var originalWindow in original.GetProperty("renderWindows").EnumerateArray())
            {
                var source = originalWindow.Deserialize<BlenderRenderWindow>(opt)!;
                var s = suite.Scenes.Single(row => row.Scene == source.Scene);
                var call = new BlenderScoreCall(Run, Capture, "scoring", round, suite.RenderPipeName!, s.SceneChecksum, source.ProcessId);
                var w = new BlenderRenderWindow { Call = call, Scene = source.Scene, ScenePath = source.ScenePath, SceneCacheKey = source.SceneCacheKey,
                    ProcessId = source.ProcessId, TimestampFrequency = source.TimestampFrequency, StartedTimestamp = source.StartedTimestamp,
                    EndedTimestamp = source.EndedTimestamp, Status = source.Status, RenderSucceeded = source.RenderSucceeded,
                    Start = source.Start! with { Counters = source.Start.Counters with { Call = call } },
                    End = source.End! with { Counters = source.End.Counters with { Call = call } } };
                suite.RenderWindows.Add(w);
                long t0 = w.StartedTimestamp!.Value + 100000;
                long t1 = t0 + (long)Math.Round(s.TimeForSamples!.Value * Hz);
                string id = JsonSerializer.Serialize(new { pipe = call.Pipe, pid = w.ProcessId, scenePath = w.ScenePath });
                int launch = lines.FindIndex(line => line.Contains("benchmark.go:") && line.Contains("arguments: ") &&
                    line.Contains(w.ScenePath, StringComparison.OrdinalIgnoreCase) && line.EndsWith(" -- --device-type CPU]"));
                TestAssert.True(launch >= 0);
                int summary = lines.FindIndex(launch, line => line.TrimEnd().EndsWith($"Rendered {s.NumberOfSamples} samples in {s.TimeForSamples.Value.ToString("F6", CultureInfo.InvariantCulture)} seconds"));
                int finish = lines.FindIndex(launch, line => line.EndsWith("Finished benchmark."));
                TestAssert.True(summary > launch && finish > summary);
                lines.Insert(finish, "BLENDER: PT_SCORE_CALL_END_V1 " + id);
                lines.InsertRange(summary + 1, [ $"BLENDER: | PT_SCORE_WINDOW_V1 samples={s.NumberOfSamples} start_s={Seconds(t0)} end_s={Seconds(t1)}",
                    $"BLENDER: | PT_SCORE_CLOCK_V1 phase=end pid={w.ProcessId} qpf={Hz} before={t1} now_s={Seconds(t1)} after={t1}" ]);
                lines.InsertRange(launch + 1, [ "BLENDER: PT_SCORE_CALL_BEGIN_V1 " + id,
                    $"BLENDER: | PT_SCORE_CLOCK_V1 phase=begin pid={w.ProcessId} qpf={Hz} before={t0} now_s={Seconds(t0)} after={t0}" ]);
            }
            BlenderSceneTiming.Attach(trace, suite, string.Join('\n', lines));
            foreach (var s in suite.Scenes)
            {
                var w = suite.RenderWindows.Single(row => row.Scene == s.Scene);
                TestAssert.Equal(w.StartedTimestamp!.Value + 100000, s.ScoreTiming!.Interval!.StartQpc);
                TestAssert.Equal("score_window_covered_only", s.ScoreTiming.CounterCoverage);
                TestAssert.True(w.ActualAverageClockMHz is null);
                verified++;
            }
        }
        TestAssert.Equal(9, verified);
    }
}
