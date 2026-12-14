using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderScoreCallBoundaryTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(WrapperRequiresBlenderPayloadStart), WrapperRequiresBlenderPayloadStart),
        (nameof(WrapperRejoinsProgressSplitByBenchmarkJson), WrapperRejoinsProgressSplitByBenchmarkJson),
        (nameof(WrapperRecognizesEndInsideThreePartProgress), WrapperRecognizesEndInsideThreePartProgress),
        (nameof(WrapperRejectsUnrelatedProgressFragments), WrapperRejectsUnrelatedProgressFragments),
        (nameof(WrapperRequiresOneOrderedPair), WrapperRequiresOneOrderedPair),
        (nameof(WrapperScopesClockEvidenceToItsBody), WrapperScopesClockEvidenceToItsBody),
        (nameof(WrapperRejectsLaterGoSampleOverride), WrapperRejectsLaterGoSampleOverride)
    ];

    private const string Begin = "BLENDER: PT_SCORE_CALL_BEGIN_V1 ";
    private const string End = "BLENDER: PT_SCORE_CALL_END_V1 ";
    private const string Progress = "0 / 100 [________] 0.00% ? p/s117 / 100 [------->] 117.00% 3 p/s";
    // scoring/02/classroom, lines 2541–2542 of capture eb03eaed, with the machine details omitted.
    private const string SplitProgress = "127 / 100 [---------------BLENDER: Benchmark JSON Data: " +
        "{\"timestamp\":\"2026-12-12T21:02:42.073904+00:00\"}\n---------------------------------------------------------->] 127.00% 3 p/s";

    private static BlenderSceneScoreTiming Pair(Func<string, string> edit)
    {
        var (trace, suite, _, raw) = BlenderSceneTimingTests.Fixture(1, 41);
        BlenderSceneTiming.Attach(trace, suite, edit(raw));
        return suite.Scenes.Single().ScoreTiming!;
    }

    private static void Accepted(BlenderSceneScoreTiming timing)
    {
        TestAssert.Equal<string?>(null, timing.Issue);
        TestAssert.Equal(10_000_000L, timing.Interval!.StartQpc);
        TestAssert.Equal(20_000_000L, timing.Interval.EndQpc);
    }

    private static void Rejected(BlenderSceneScoreTiming timing, string evidence)
    {
        TestAssert.True(timing.Interval is null && timing.Issue?.Contains(evidence, StringComparison.Ordinal) == true);
    }

    private static void WrapperRequiresBlenderPayloadStart()
    {
        foreach (string wrapper in new[] { Begin, End })
        {
            string tag = wrapper["BLENDER: ".Length..].TrimEnd();
            foreach (string prefix in new[] { "", "BLENDER: ignored ", "BLENDER:  ", "BLENDER: cycles | ",
                "BLENDER: quoted BLENDER: ", "launcher note: BLENDER: " })
                Rejected(Pair(raw => raw.Replace(wrapper, prefix + tag + " ")), tag);
        }
        Accepted(Pair(raw => raw.Replace(Begin, Progress + Begin).Replace(End, Progress + End).ReplaceLineEndings("\r\n")));
    }

    private static void WrapperRequiresOneOrderedPair()
    {
        foreach (string wrapper in new[] { Begin, End })
        {
            string tag = wrapper["BLENDER: ".Length..].TrimEnd();
            Rejected(Pair(raw => raw + "\n" + raw.Split('\n').Single(line => line.StartsWith(wrapper, StringComparison.Ordinal))), tag);
        }
        Rejected(Pair(raw => raw.Replace(Begin, "swap-wrapper ").Replace(End, Begin).Replace("swap-wrapper ", End)), "END");
        Accepted(Pair(raw => raw + "\nBLENDER: summary mentions PT_SCORE_CALL_BEGIN_V1 and PT_SCORE_CALL_END_V1"));
    }

    private static void WrapperRejoinsProgressSplitByBenchmarkJson()
    {
        Accepted(Pair(raw => raw.Replace(End, Progress + SplitProgress + End).ReplaceLineEndings("\r\n")));
        Rejected(Pair(raw => raw + "\n" + SplitProgress + raw.Split('\n').Last()), "重复");
        Rejected(Pair(raw => raw + "\n" + SplitProgress + "BLENDER: Rendered 2 samples in 0.75 seconds"), "launcher");
    }

    private static void WrapperRejectsUnrelatedProgressFragments()
    {
        foreach (string fragment in new[] { SplitProgress.Split('\n')[1], SplitProgress.Replace("127 / 100 [", "note: ["),
            SplitProgress.Replace("Benchmark JSON Data", "other"), SplitProgress.Replace("\n", "\nBLENDER: ignored\n"),
            SplitProgress.Replace("3 p/s", "3 p/s note: "), SplitProgress.Replace("timestamp", "timestamp\"") })
            TestAssert.True(Pair(raw => raw.Replace(End, fragment + End)).Interval is null);
    }

    private static void WrapperRecognizesEndInsideThreePartProgress()
    {
        // warmup/04/classroom, lines 2536–2538 of capture f7630a99.
        const string head = "121 / 100 BLENDER: Benchmark JSON Data: {\"devices\":[]}\n[--------------------------------------------";
        const string tail = "\n----------------------------->] 121.00% 3 p/sBLENDER: ";
        static string Split(string raw) => raw.Replace(End, Progress + head + End) + tail;
        Accepted(Pair(raw => Split(raw).ReplaceLineEndings("\r\n")));
        Rejected(Pair(raw => Split(raw) + "Rendered 1 samples in 0.750000 seconds"), "launcher");
        Rejected(Pair(raw => Split(raw) + raw.Split('\n').Last()["BLENDER: ".Length..]), "重复");
        Rejected(Pair(raw => Split(raw).Replace(End, "BLENDER: ignored " + End)), "END");
        Rejected(Pair(raw => Split(raw).Replace(head + End, head + End + "{}")), "无效");
        Rejected(Pair(raw => Split(raw).Replace(tail, "\nBLENDER: unrelated" + tail)), "END");
        Rejected(Pair(raw => Split(raw).Replace("121.00%", "broken")), "END");
        Rejected(Pair(raw => Split(raw).Replace("{\"devices\":[]}", "[]")), "END");
        Rejected(Pair(raw => Split(raw).Replace("Benchmark JSON Data", "note")), "END");
        Rejected(Pair(raw => Split(raw).Replace(tail, "")), "END");
    }

    private static void WrapperScopesClockEvidenceToItsBody()
    {
        const string error = "BLENDER: 00:02.000  cycles | PT_SCORE_CLOCK_ERROR phase=end";
        Accepted(Pair(raw => raw.Replace(Begin, error + "\n" + Begin) + "\n" + error));
        Rejected(Pair(raw => raw.Replace(End, error + "\n" + End)), "PT_SCORE_CLOCK_ERROR");
        Rejected(Pair(raw =>
        {
            var lines = raw.Split('\n').ToList();
            string anchor = lines.Single(line => line.Contains("PT_SCORE_CLOCK_V1 phase=begin", StringComparison.Ordinal));
            lines.Remove(anchor);
            lines.Insert(lines.FindIndex(line => line.StartsWith(Begin, StringComparison.Ordinal)), anchor);
            return string.Join('\n', lines);
        }), "anchor");
    }

    private static void WrapperRejectsLaterGoSampleOverride()
    {
        foreach (string payload in new[] { "| Rendered 3 samples in 1.000000 seconds",
            "00:02.000 cycles | Rendered 2 samples in 0.75 seconds (0.375 seconds per sample), occupancy: 1",
            "info: Rendered 2 samples in -1 seconds" })
            Rejected(Pair(raw => raw + "\n" + Progress + "BLENDER: " + payload), "launcher");
        const string ignored = "Rendered 2 samples in 0.750000 seconds";
        Accepted(Pair(raw => raw + "\n" + Progress + "BLENDER: Benchmark JSON Data: {\"note\":\"" + ignored + "\"}" +
            "\n2026/12/02 12:00:01 benchmark.go:182: " + ignored + "\nlauncher note: BLENDER: " + ignored));
        Accepted(Pair(raw => raw + "\n2026/12/02 12:00:01 benchmark.go:154: arguments: [next scene]\nBLENDER: | " + ignored));
    }
}
