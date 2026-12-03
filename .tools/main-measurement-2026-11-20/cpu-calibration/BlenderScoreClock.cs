using System.Globalization;
using System.Text.RegularExpressions;

namespace PerformanceTuner.CpuCalibration;

public sealed record BlenderScoreClockAnchor(int Line, int Pid, long Qpf, long BeforeTicks, double NowSeconds,
    long NowTicks, long AfterTicks);

public sealed record BlenderScoreWindow(int SummaryLine, int MarkerLine, string Marker, int Samples, double SummarySeconds,
    double StartSeconds, double EndSeconds, long StartTicks, long EndTicks,
    BlenderScoreClockAnchor BeginAnchor, BlenderScoreClockAnchor EndAnchor);

public sealed record BlenderScoreClockResult(BlenderScoreWindow? Window, string? Error);

public static class BlenderScoreClock
{
    private const string WindowTag = "PT_SCORE_WINDOW_V1";
    private const string ClockTag = "PT_SCORE_CLOCK_V1";
    private const string Seconds = @"([0-9]+(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?)";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly Regex FinalSummary = new(@"^Rendered ([0-9]+) samples in ([0-9]+\.[0-9]{6}) seconds\z");
    private static readonly Regex LauncherSample = new(@"Rendered [0-9]+ samples in -?[0-9]+(?:\.[0-9]+)? seconds");
    private static readonly Regex Marker = new("^" + WindowTag + @" samples=([0-9]+) start_s=" + Seconds + " end_s=" + Seconds + @"\z");
    private static readonly Regex Anchor = new("^" + ClockTag + @" phase=(begin|end) pid=([0-9]+) qpf=([0-9]+) before=([0-9]+) now_s=" + Seconds + @" after=([0-9]+)\z");

    // The caller binds one full invocation to its official time_for_samples and independent render timestamps.
    public static BlenderScoreClockResult Parse(string rawLog, int officialSamples, double officialScoreSeconds,
        int expectedPid, long expectedQpf, long renderStartTicks, long renderEndTicks)
    {
        static BlenderScoreClockResult Reject(string reason) => new(null, reason);
        if (officialSamples <= 0) return Reject("Expected positive official samples.");
        if (!double.IsFinite(officialScoreSeconds) || officialScoreSeconds <= 0) return Reject("Expected finite positive official score seconds.");
        if (expectedPid <= 0) return Reject("Expected a positive Blender PID.");
        if (expectedQpf != 10_000_000) return Reject("Only the 10 MHz QPF is verified for this Blender build.");
        if (renderStartTicks < 0 || renderEndTicks <= renderStartTicks) return Reject("Invalid outer render interval.");
        if (string.IsNullOrWhiteSpace(rawLog)) return Reject("Missing raw scene log and score marker.");
        if (rawLog.Contains("PT_SCORE_CLOCK_ERROR", StringComparison.Ordinal)) return Reject("Native QPC read failed (PT_SCORE_CLOCK_ERROR).");
        int markerCount = rawLog.AsSpan().Count(WindowTag.AsSpan());
        if (markerCount != 1) return Reject($"Expected one score marker, found {markerCount}.");
        int anchorCount = rawLog.AsSpan().Count(ClockTag.AsSpan());
        if (anchorCount != 2) return Reject($"Expected two native clock anchors, found {anchorCount}.");

        int headingLine = 0, summaryLine = 0, markerLine = 0;
        Match? summary = null, marker = null;
        var anchors = new List<BlenderScoreClockAnchor>(2);
        using var reader = new StringReader(rawLog);
        for (int number = 1; reader.ReadLine() is { } raw; number++)
        {
            const string launcherPrefix = "BLENDER: ";
            int prefix = raw.IndexOf(launcherPrefix, StringComparison.Ordinal);
            var line = prefix < 0 ? raw : raw[(prefix + launcherPrefix.Length)..];
            var detail = line[(line.LastIndexOf('|') + 1)..].Trim();
            if (line.Contains(WindowTag, StringComparison.Ordinal))
            {
                marker = Marker.Match(detail);
                if (!marker.Success) return Reject($"Malformed score marker at line {number}.");
                markerLine = number;
            }
            if (line.Contains(ClockTag, StringComparison.Ordinal))
            {
                var m = Anchor.Match(detail);
                string phase = anchors.Count == 0 ? "begin" : "end";
                if (!m.Success || m.Groups[1].Value != phase) return Reject($"Expected {phase} clock anchor at line {number}.");
                if (!int.TryParse(m.Groups[2].Value, Invariant, out var pid) || pid != expectedPid)
                    return Reject($"{phase} anchor PID differs from the expected Blender PID at line {number}.");
                if (!long.TryParse(m.Groups[3].Value, Invariant, out var qpf) || qpf != expectedQpf)
                    return Reject($"{phase} anchor QPF differs from the expected QPF at line {number}.");
                if (!long.TryParse(m.Groups[4].Value, Invariant, out var before) || !TrySeconds(m.Groups[5], out var now) ||
                    !long.TryParse(m.Groups[6].Value, Invariant, out var after)) return Reject($"Invalid {phase} anchor readings at line {number}.");
                if (UniqueTick(now) is not long tick) return Reject($"{phase} anchor now_s has no unique QPC tick at line {number}.");
                if (before > tick || tick > after) return Reject($"{phase} time_dt falls outside its native QPC bracket at line {number}.");
                if (before < renderStartTicks || after > renderEndTicks) return Reject($"{phase} anchor falls outside the outer render interval at line {number}.");
                anchors.Add(new(number, pid, qpf, before, now, tick, after));
            }
            if (detail == "Render Scheduler Summary")
            {
                if (headingLine != 0) return Reject($"Duplicate scheduler heading at line {number}.");
                headingLine = number;
            }
            if (detail.StartsWith("Rendered ", StringComparison.Ordinal) && detail.EndsWith(" seconds", StringComparison.Ordinal))
            {
                if (summary is not null) return Reject($"Duplicate final sample summary at line {number}.");
                summary = FinalSummary.Match(detail);
                if (!summary.Success) return Reject($"Malformed six-decimal sample summary at line {number}.");
                summaryLine = number;
            }
            // The Go launcher keeps the last samples-in-time match, including a later batch with an occupancy suffix.
            else if (summary is not null && IsLauncherSample(line))
                return Reject($"A later sample record at line {number} supersedes the final summary in the launcher.");
        }

        if (headingLine == 0) return Reject("Missing final Render Scheduler Summary heading.");
        if (summary is null) return Reject("Missing final six-decimal sample summary.");
        if (marker is null || markerLine != summaryLine + 1) return Reject("The score marker must be adjacent to and immediately after the final summary.");
        if (anchors.Count != 2) return Reject("Expected begin and end anchors on separate lines.");
        var begin = anchors[0];
        var end = anchors[1];
        if (!(begin.Line < headingLine && headingLine < summaryLine && markerLine < end.Line))
            return Reject("Invalid order of clock anchors, scheduler heading, final summary and marker.");
        if (!int.TryParse(summary.Groups[1].Value, Invariant, out var summarySamples) || summarySamples != officialSamples ||
            !int.TryParse(marker.Groups[1].Value, Invariant, out var markerSamples) || markerSamples != officialSamples)
            return Reject("Samples disagree between the marker, final summary and official scene result.");
        if (!TrySeconds(summary.Groups[2], out var summarySeconds) || summarySeconds != officialScoreSeconds)
            return Reject("Final summary seconds differ from the official time_for_samples.");
        if (!TrySeconds(marker.Groups[2], out var startSeconds) || !TrySeconds(marker.Groups[3], out var endSeconds) ||
            startSeconds <= 0 || endSeconds <= startSeconds) return Reject("Invalid score marker endpoints (expected 0 < start_s < end_s).");
        if ((endSeconds - startSeconds).ToString("F6", Invariant) != summary.Groups[2].Value)
            return Reject("The score marker duration does not reproduce the six-decimal final summary.");
        if (UniqueTick(startSeconds) is not long startTicks) return Reject("Score start_s has no unique QPC tick.");
        if (UniqueTick(endSeconds) is not long endTicks) return Reject("Score end_s has no unique QPC tick.");
        if (begin.AfterTicks > startTicks || endTicks > end.BeforeTicks) return Reject("Score endpoints fall outside the two native clock anchors.");
        return new(new(summaryLine, markerLine, marker.Value, markerSamples, summarySeconds, startSeconds, endSeconds,
            startTicks, endTicks, begin, end), null);
    }

    internal static bool IsLauncherSample(string blenderPayload) =>
        !blenderPayload.StartsWith("Benchmark JSON Data: ", StringComparison.Ordinal) && LauncherSample.IsMatch(blenderPayload);

    private static bool TrySeconds(Group field, out double value) =>
        double.TryParse(field.Value, NumberStyles.Float, Invariant, out value) && double.IsFinite(value);

    internal static long? UniqueTick(double seconds)
    {
        // Match this build's time_dt(): integer nanoseconds first, then binary64 multiplication by 1e-9.
        static double Emitted(long tick) => (double)(tick * 100L) * 1e-9;
        const long maxTick = long.MaxValue / 100;
        long low = 0, high = maxTick;
        while (low < high)
        {
            long mid = low + (high - low) / 2;
            if (Emitted(mid) < seconds) low = mid + 1;
            else high = mid;
        }
        if (Emitted(low) != seconds || (low < maxTick && Emitted(low + 1) == seconds)) return null;
        return low;
    }
}
