using System.Text.Json;
using System.Text.RegularExpressions;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal static class BlenderSceneTiming
{
    private const string Begin = "PT_SCORE_CALL_BEGIN_V1";
    private const string End = "PT_SCORE_CALL_END_V1";
    private const string Marker = "PT_SCORE_WINDOW_V1";
    // Go can write several progress updates without a newline before its BLENDER: prefix.
    private static readonly Regex LauncherProgress = new(@"^(?:[0-9]+ / [0-9]+ \[[-_>]*\] [0-9]+\.[0-9]{2}% (?:[0-9]+|\?) p/s)+\z");
    internal const string SystemClock = "TimeProvider.System (Stopwatch)";
    private static readonly Regex Arguments = new(@"(?m)^.*?\bbenchmark\.go:\d+: arguments: \[(?<args>[^\r\n]*)\]$", RegexOptions.CultureInvariant);

    internal static void Attach(BlenderOpenDataCaptureTrace trace, BlenderOpenDataSuiteTrace suite, string stderr)
    {
        var log = stderr.ReplaceLineEndings("\n");
        var calls = Arguments.Matches(log);
        for (int i = 0; i < suite.Scenes.Count; i++)
        {
            var scene = suite.Scenes[i];
            var windows = suite.RenderWindows?.Where(w => w.SceneCacheKey.Equals(scene.SceneChecksum, StringComparison.OrdinalIgnoreCase)).ToArray();
            var timing = windows is [var w] ? Pair(trace, suite, scene, w, log, calls)
                : new BlenderSceneScoreTiming(null, null, null, "缺少唯一的场景渲染调用");
            suite.Scenes[i] = scene with { ScoreTiming = timing };
        }
    }

    private static BlenderSceneScoreTiming Pair(BlenderOpenDataCaptureTrace trace, BlenderOpenDataSuiteTrace suite,
        BlenderSceneResult scene, BlenderRenderWindow window, string log, MatchCollection calls)
    {
        var call = window.Call;
        BlenderSceneScoreTiming Reject(string reason) => new(call, null, null, reason);
        if (call is null || call.RunId != (trace.StageContext?.RunId ?? trace.TelemetryCheckRunId) || call.CaptureId != trace.CaptureId
            || call.Phase != suite.Phase || call.Index != suite.Index || call.Pipe != suite.RenderPipeName
            || call.SceneChecksum != scene.SceneChecksum || call.ProcessId != window.ProcessId || window.Scene != scene.Scene)
            return Reject($"渲染调用身份不符，读到 {call}");
        if (window.Status != "complete" || window.RenderSucceeded != true || window.StartedTimestamp is not long start || window.EndedTimestamp is not long end)
            return Reject("缺少完整渲染调用的外围时间戳");

        string? block = null;
        for (int j = 0; j < calls.Count; j++)
        {
            var command = calls[j];
            var args = command.Groups["args"].Value;
            if (!args.EndsWith(" -- --device-type CPU", StringComparison.Ordinal) ||
                !args.Contains($" --engine CYCLES {window.ScenePath} --python ", StringComparison.OrdinalIgnoreCase)) continue;
            if (block is not null) return Reject("同一场景的完整调用重复");
            int next = j + 1 < calls.Count ? calls[j + 1].Index : log.Length;
            block = log[(command.Index + command.Length)..next];
        }
        if (block is null) return Reject("在本轮启动器日志中找不到该场景文件的完整调用");
        if (!block.Contains(Marker, StringComparison.Ordinal)) return Reject("缺少计分起止标记 PT_SCORE_WINDOW_V1");
        if (trace.StageContext?.ScoreClock != true || !string.Equals(suite.BlenderSha256, BlenderOpenDataRuntime.ScoreBlenderSha256, StringComparison.OrdinalIgnoreCase)
            || trace.TimestampSource != SystemClock || trace.TimestampFrequency != window.TimestampFrequency || suite.TimestampFrequency != window.TimestampFrequency)
            return Reject("诊断构建或 QPC 时钟身份不符");
        if (scene.NumberOfSamples is not int n || scene.TimeForSamples is not double seconds || 60 / (seconds / n) != scene.SamplesPerMinute)
            return Reject("官方样本数、计分秒数和样本/分不一致或缺失");

        var lines = block.Split('\n');
        int begin = -1, finish = -1;
        int progressTail = -1;
        bool laterSample = false;
        try
        {
            for (int i = 0; i < lines.Length; i++)
            {
                const string prefix = "BLENDER: ";
                string line = lines[i];
                int pos = line.IndexOf(prefix, StringComparison.Ordinal);
                if (pos < 0) continue;
                if (pos > 0 && i != progressTail && !LauncherProgress.IsMatch(line.AsSpan(0, pos)))
                {
                    // Both the benchmark result and the end marker can interrupt one progress update.
                    const string resultPrefix = "BLENDER: Benchmark JSON Data: ";
                    if (i == 0) continue;
                    string previous = lines[i - 1];
                    int split = previous.IndexOf(resultPrefix, StringComparison.Ordinal);
                    if (split <= 0) continue;
                    string progress = string.Concat(previous.AsSpan(0, split), line.AsSpan(0, pos));
                    bool needsTail = !LauncherProgress.IsMatch(progress);
                    if (needsTail)
                    {
                        if (!line.AsSpan(pos).StartsWith(prefix + End + " ", StringComparison.Ordinal) || i + 1 >= lines.Length) continue;
                        string next = lines[i + 1];
                        int tail = next.IndexOf(prefix, StringComparison.Ordinal);
                        if (tail <= 0 || !LauncherProgress.IsMatch(string.Concat(progress, next.AsSpan(0, tail)))) continue;
                    }
                    using var result = JsonDocument.Parse(previous.AsMemory(split + resultPrefix.Length));
                    if (result.RootElement.ValueKind != JsonValueKind.Object) continue;
                    if (needsTail) progressTail = i + 1;
                }
                var payload = line[(pos + prefix.Length)..];
                string tag;
                if (payload.StartsWith(Begin + " ", StringComparison.Ordinal))
                {
                    if (begin >= 0) return Reject($"调用的 {Begin} 重复");
                    begin = i;
                    tag = Begin;
                }
                else if (payload.StartsWith(End + " ", StringComparison.Ordinal))
                {
                    if (finish >= 0) return Reject($"调用的 {End} 重复");
                    finish = i;
                    tag = End;
                }
                else
                {
                    if (finish >= 0 && BlenderScoreClock.IsLauncherSample(payload)) laterSample = true;
                    continue;
                }
                using var doc = JsonDocument.Parse(payload.AsMemory(tag.Length + 1), new JsonDocumentOptions { AllowDuplicateProperties = false });
                var root = doc.RootElement;
                var pipe = root.GetProperty("pipe").GetString();
                int pid = root.GetProperty("pid").GetInt32();
                var path = root.GetProperty("scenePath").GetString();
                if (pipe != call.Pipe || pid != call.ProcessId || !window.ScenePath.Equals(path, StringComparison.OrdinalIgnoreCase))
                    return Reject($"{tag} 调用错配，读到 pipe={pipe}, PID={pid}, 场景={path}，期望 pipe={call.Pipe}, PID={call.ProcessId}, 场景={window.ScenePath}");
            }
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        { return Reject("场景调用标识无效：" + error.Message); }

        if (begin < 0) return Reject($"调用的 {Begin} 缺失");
        if (finish < 0) return Reject($"调用的 {End} 缺失");
        if (finish < begin) return Reject($"调用的 {End} 出现在 {Begin} 之前");
        if (laterSample) return Reject("Go launcher 在 wrapper 结束后又读到样本行，已覆盖本次计分汇总");
        var body = string.Join("\n", lines, begin + 1, finish - begin - 1);
        var parsed = BlenderScoreClock.Parse(body, n, seconds, call.ProcessId, window.TimestampFrequency, start, end);
        if (parsed.Window is not { } score) return Reject(parsed.Error!);
        var interval = new BlenderScoreInterval(score.StartSeconds, score.EndSeconds, score.StartTicks, score.EndTicks, window.TimestampFrequency);
        var first = window.Start?.Counters;
        var last = window.End?.Counters;
        foreach (var (sample, side) in new[] { (first, "起始"), (last, "结束") })
            if (sample is not null && sample.Call != call)
                return new(call, interval, null, $"{side}逐核读数的调用身份不符，读到 {sample.Call}，期望 {call}");
        var coverage = BlenderScoreCounterCoverage.Assess(first, last, trace.RenderTelemetry?.Counters?.LogicalProcessors ?? [],
            interval.QpcFrequency, interval.StartQpc, interval.EndQpc);
        return new(call, interval, coverage, null);
    }
}
