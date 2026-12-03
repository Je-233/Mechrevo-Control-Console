using System.Globalization;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderScoreClockTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(ScoreClockReplaysObservedFrame), ScoreClockReplaysObservedFrame),
        (nameof(ScoreClockReadsThreeLauncherScenes), ScoreClockReadsThreeLauncherScenes),
        (nameof(ScoreClockAcceptsLauncherProgressPrefixes), ScoreClockAcceptsLauncherProgressPrefixes),
        (nameof(ScoreClockReadsBareScientificSeconds), ScoreClockReadsBareScientificSeconds),
        (nameof(ScoreClockRequiresOneAdjacentMarker), ScoreClockRequiresOneAdjacentMarker),
        (nameof(ScoreClockRequiresFinalLauncherSummary), ScoreClockRequiresFinalLauncherSummary),
        (nameof(ScoreClockChecksSamplesAndPrintedSeconds), ScoreClockChecksSamplesAndPrintedSeconds),
        (nameof(ScoreClockRejectsMalformedEndpoints), ScoreClockRejectsMalformedEndpoints),
        (nameof(ScoreClockRequiresOrderedAnchors), ScoreClockRequiresOrderedAnchors),
        (nameof(ScoreClockChecksProcessAndFrequency), ScoreClockChecksProcessAndFrequency),
        (nameof(ScoreClockChecksBracketsAndRenderBounds), ScoreClockChecksBracketsAndRenderBounds),
        (nameof(ScoreClockRequiresGloballyUniqueTicks), ScoreClockRequiresGloballyUniqueTicks)
    ];

    // Verbatim evidence payloads from clock-run-ri1an1a0/blender.log, with unrelated progress omitted.
    private const string Begin = "PT_SCORE_CLOCK_V1 phase=begin pid=24204 qpf=10000000 before=939482813380 now_s=93948.281338000001 after=939482813380";
    private const string Batch = "Rendered 3 samples in 0.0038664 seconds (0.0012888 seconds per sample), occupancy: 1";
    private const string Heading = "Render Scheduler Summary";
    private const string Summary = "Rendered 4 samples in 0.005576 seconds";
    private const string Marker = "PT_SCORE_WINDOW_V1 samples=4 start_s=93948.281344100003 end_s=93948.286920600003";
    private const string End = "PT_SCORE_CLOCK_V1 phase=end pid=24204 qpf=10000000 before=939482869480 now_s=93948.286948100009 after=939482869481";
    private const string Row = "                            | ";
    private static readonly string Frame = string.Join("\n",
        "00:01.907  cycles           | " + Begin, "00:01.922  cycles           | " + Batch,
        Row + Heading, Row + "Resolution: 64x64", Row + Summary, Row + Marker,
        Row + "Average time per sample: 0.001394 seconds", Row + End);

    private static BlenderScoreClockResult Parse(string log, int samples = 4, double seconds = 0.005576,
        int pid = 24204, long qpf = 10_000_000, long renderStart = 939482762995, long renderEnd = 939482880895)
        => BlenderScoreClock.Parse(log, samples, seconds, pid, qpf, renderStart, renderEnd);

    private static BlenderScoreWindow Accepted(BlenderScoreClockResult result)
    {
        TestAssert.Equal<string?>(null, result.Error);
        return result.Window ?? throw new InvalidOperationException("Missing score window.");
    }

    private static void Rejected(BlenderScoreClockResult result, string reason)
    {
        TestAssert.True(result.Window is null);
        if (result.Error?.Contains(reason, StringComparison.OrdinalIgnoreCase) != true)
            throw new InvalidOperationException($"Expected a reason containing '{reason}', got '{result.Error}'.");
    }

    private static void ScoreClockReplaysObservedFrame()
    {
        var w = Accepted(Parse(Frame.ReplaceLineEndings("\r\n")));
        TestAssert.Equal(Marker, w.Marker);
        TestAssert.Equal((5, 6, 4, 0.005576), (w.SummaryLine, w.MarkerLine, w.Samples, w.SummarySeconds));
        TestAssert.Equal((93948.281344100003, 93948.286920600003), (w.StartSeconds, w.EndSeconds));
        TestAssert.Equal((939482813441L, 939482869206L, 55_765L), (w.StartTicks, w.EndTicks, w.EndTicks - w.StartTicks));
        TestAssert.Equal(new BlenderScoreClockAnchor(1, 24204, 10_000_000, 939482813380, 93948.281338000001,
            939482813380, 939482813380), w.BeginAnchor);
        TestAssert.Equal(new BlenderScoreClockAnchor(8, 24204, 10_000_000, 939482869480, 93948.286948100009,
            939482869481, 939482869481), w.EndAnchor);
    }

    private static void ScoreClockReadsThreeLauncherScenes()
    {
        // Archived round 3 settings and official scores; only the clock readings here are synthetic.
        foreach (var (scene, size, samples, score, endSeconds, endTick) in new[]
        {
            ("monster", "1024x1024", 33, 35.569554, "40035.569554000002", 400355695540L),
            ("junkshop", "2000x1000", 21, 30.625554, "40030.625554000006", 400306255540L),
            ("classroom", "1920x1080", 17, 36.324508, "40036.324508000005", 400363245080L)
        })
        {
            var log = FormattableString.Invariant($"""
                BLENDER: Read blend: {scene}.blend
                BLENDER: 00:01.907  cycles           | PT_SCORE_CLOCK_V1 phase=begin pid=73 qpf=10000000 before=399999999999 now_s=40000 after=400000000000
                BLENDER: 00:02.000  cycles           | {Batch}
                BLENDER: 00:37.672  cycles           | Full path tracing report:
                BLENDER:                             | Path tracing on: Test CPU (CPU) (12 threads) [CPU]
                BLENDER:                             | Render Scheduler Summary
                BLENDER:                             | Resolution: {size}
                BLENDER:                             | Rendered {samples} samples in {score:F6} seconds
                BLENDER:                             | PT_SCORE_WINDOW_V1 samples={samples} start_s=40000 end_s={endSeconds}
                BLENDER:                             | PT_SCORE_CLOCK_V1 phase=end pid=73 qpf=10000000 before={endTick} now_s={endSeconds} after={endTick}
                """);
            var w = Accepted(Parse(log, samples, score, 73, 10_000_000, 399999999999, endTick));
            TestAssert.Equal((samples, 400000000000L, endTick), (w.Samples, w.StartTicks, w.EndTicks));
            TestAssert.Equal((8, 9), (w.SummaryLine, w.MarkerLine));
        }
    }

    private static void ScoreClockAcceptsLauncherProgressPrefixes()
    {
        const string progress = "117 / 100 [---------->] 117.00% 3 p/sBLENDER: ";
        string[] lines = [progress + "00:01.907  cycles           | " + Begin, "BLENDER: " + Heading,
            progress + Summary, progress + Marker, progress + Row + End];
        var w = Accepted(Parse(string.Join("\r\n", lines)));
        TestAssert.Equal((3, 4, Marker), (w.SummaryLine, w.MarkerLine, w.Marker));
    }

    private static void ScoreClockReadsBareScientificSeconds()
    {
        var bare = string.Join("\n", Begin, Heading, Summary,
            Marker.Replace("93948.281344100003", "9.3948281344100003e+04"), End);
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var w = Accepted(Parse(bare));
            TestAssert.Equal(939482813441L, w.StartTicks);
            TestAssert.True(w.Marker.Contains("9.3948281344100003e+04", StringComparison.Ordinal));
        }
        finally { CultureInfo.CurrentCulture = original; }
    }

    private static void ScoreClockRequiresOneAdjacentMarker()
    {
        var historical = Parse(string.Join("\n", Batch, Heading, Summary));
        Rejected(historical, "marker");
        TestAssert.Equal("Expected one score marker, found 0.", historical.Error);
        TestAssert.Equal("Missing raw scene log and score marker.", Parse("\r\n").Error);
        Rejected(Parse(Frame + "\n" + Row + Marker), "marker");
        Rejected(Parse(Frame.Replace(Marker, Marker + " | " + Marker)), "marker");
        Rejected(Parse(Frame.Replace(Row + Marker, "\n" + Row + Marker)), "adjacent");
        Rejected(Parse(string.Join("\n", Begin, Heading, Marker, Summary, End)), "adjacent");
        Rejected(Parse(Frame.Replace(Marker, Marker + " extra=1")), "marker");
    }

    private static void ScoreClockRequiresFinalLauncherSummary()
    {
        Rejected(Parse(Frame.Replace(Heading, "")), "scheduler");
        Rejected(Parse(Frame.Replace(Heading, Heading + "\n" + Row + Heading)), "scheduler");
        Rejected(Parse(Frame.Replace(Summary, Batch)), "summary");
        Rejected(Parse(Frame + "\n" + Row + Summary), "summary");
        Rejected(Parse(Frame.Replace("0.005576 seconds", "0.0055760 seconds")), "summary");
        Rejected(Parse(Frame + "\nBLENDER: 00:02.000  cycles           | " + Batch), "launcher");
    }

    private static void ScoreClockChecksSamplesAndPrintedSeconds()
    {
        Rejected(Parse(Frame, samples: 3), "samples");
        Rejected(Parse(Frame.Replace("samples=4", "samples=5")), "samples");
        Rejected(Parse(Frame.Replace("Rendered 4 samples", "Rendered 40 samples")), "samples");
        Rejected(Parse(Frame, seconds: 0.00557600001), "seconds");
        Rejected(Parse(Frame.Replace("0.005576 seconds", "0.005577 seconds"), seconds: 0.005577), "duration");
        Rejected(Parse(Frame, samples: 0), "samples");
        Rejected(Parse(Frame, seconds: double.NaN), "seconds");
    }

    private static void ScoreClockRejectsMalformedEndpoints()
    {
        foreach (var seconds in new[] { "nan", "Infinity", "1e400", "93948,281344100003", "-1", "0", "93948.286920600003" })
            Rejected(Parse(Frame.Replace("93948.281344100003", seconds)), "marker");
        Rejected(Parse(Frame.Replace(" end_s=93948.286920600003", "")), "marker");
        Rejected(Parse(Frame.Replace(" end_s=93948.286920600003", " end_s=1")), "marker");
    }

    private static void ScoreClockRequiresOrderedAnchors()
    {
        Rejected(Parse(Frame.Replace(Begin, "")), "anchor");
        Rejected(Parse(Frame.Replace(End, "")), "anchor");
        Rejected(Parse(Frame + "\n" + End), "anchor");
        Rejected(Parse(Frame.Replace("phase=end", "phase=begin")), "anchor");
        Rejected(Parse(Frame.Replace(End, End + " trailing")), "anchor");
        Rejected(Parse(string.Join("\n", Heading, Begin, Summary, Marker, End)), "order");
        Rejected(Parse(string.Join("\n", Begin, Heading, End, Summary, Marker)), "order");
        Rejected(Parse(Frame + "\n" + Row + "PT_SCORE_CLOCK_ERROR phase=end"), "PT_SCORE_CLOCK_ERROR");
    }

    private static void ScoreClockChecksProcessAndFrequency()
    {
        foreach (var anchor in new[] { Begin, End })
        {
            Rejected(Parse(Frame.Replace(anchor, anchor.Replace("pid=24204", "pid=73"))), "pid");
            Rejected(Parse(Frame.Replace(anchor, anchor.Replace("qpf=10000000", "qpf=9999999"))), "QPF");
        }
        Rejected(Parse(Frame, pid: 0), "pid");
        Rejected(Parse(Frame.Replace("qpf=10000000", "qpf=24000000"), qpf: 24_000_000), "QPF");
    }

    private static void ScoreClockChecksBracketsAndRenderBounds()
    {
        Rejected(Parse(Frame.Replace("before=939482813380", "before=939482813381")), "bracket");
        Rejected(Parse(Frame.Replace("after=939482869481", "after=939482869480")), "bracket");
        Rejected(Parse(Frame, renderStart: 939482813381), "render");
        Rejected(Parse(Frame, renderEnd: 939482869480), "render");
        Rejected(Parse(Frame, renderEnd: 939482762995), "render");
        Rejected(Parse(Frame, renderStart: -1), "render");
        Rejected(Parse(Frame.Replace("after=939482813380", "after=939482813442")), "score endpoints");
        Rejected(Parse(Frame.Replace("before=939482869480", "before=939482869205")), "score endpoints");
    }

    private static void ScoreClockRequiresGloballyUniqueTicks()
    {
        Rejected(Parse(Frame.Replace("93948.286948100009", "93948.286948099994")), "unique");
        Rejected(Parse(Frame.Replace("93948.281344100003", "93948.28134410002")), "unique");
        Rejected(Parse(Frame.Replace("93948.286920600003", "93948.28692059999")), "unique");
        Rejected(Parse(Frame.Replace("now_s=93948.281338000001", "now_s=1e300")), "unique");
        const long ambiguousTick = (1L << 32) * 10_000_000;
        var plateau = FormattableString.Invariant($"PT_SCORE_CLOCK_V1 phase=begin pid=24204 qpf=10000000 before={ambiguousTick} now_s=4294967296 after={ambiguousTick}");
        Rejected(Parse(Frame.Replace(Begin, plateau), renderStart: 0, renderEnd: long.MaxValue), "unique");
    }
}
