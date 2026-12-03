using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal static class BlenderCpuStageReport
{
    private static readonly string[] SceneNames = ["monster", "junkshop", "classroom"];
    private static readonly JsonSerializerOptions SettingsJsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private static readonly JsonSerializerOptions TimingJsonOptions = new(SettingsJsonOptions) { RespectRequiredConstructorParameters = true };
    private sealed record Round(string Phase, int Index, string Status, double?[] Scores,
        double? Total, double? PowerW, int? ExitCode, int? ActiveProcesses, string? Error, bool Complete);

    internal static int Run(string[] args)
    {
        if (args is not { Length: 5 } || args[0] != BlenderCpuStage.ReadFlag || args[1] != "--manifest"
            || args[3] != "--output" || !Path.IsPathFullyQualified(args[2]) || !Path.IsPathFullyQualified(args[4]))
        {
            Console.Error.WriteLine("Usage: CpuCalibration --read-blender-cpu-stage --manifest <absolute-path> --output <absolute-markdown-path>");
            return 2;
        }
        try
        {
            string input = Path.GetFullPath(args[2]);
            string output = BlenderPaths.Check(JsonStore.AllowedWorkspaceRoot, args[4], BlenderPaths.IsLink);
            byte[] bytes = File.ReadAllBytes(input);
            using var document = JsonDocument.Parse(bytes);
            string report = Format(document.RootElement, input, Convert.ToHexString(SHA256.HashData(bytes)));
            using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            stream.Write(Encoding.UTF8.GetBytes(report));
            stream.Flush(flushToDisk: true);
            Console.WriteLine(output);
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or System.Security.SecurityException or JsonException
            or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException)
        {
            Console.Error.WriteLine($"CPU阶段报告读取/输出失败: {error.Message}");
            return 1;
        }
    }

    internal static string Format(JsonElement manifest, string path, string hash)
    {
        if (manifest.GetProperty("schemaVersion").GetInt32() != 1) throw new JsonException("Unknown manifest schemaVersion.");
        var trace = manifest.GetProperty("captureTrace");
        var identity = trace.GetProperty("stageContext");
        GamePl1SettingsEvidence? settingsEvidence = null;
        if (identity.TryGetProperty("settingsEvidence", out var savedEvidence) && savedEvidence.ValueKind != JsonValueKind.Null)
        {
            settingsEvidence = savedEvidence.Deserialize<GamePl1SettingsEvidence>(SettingsJsonOptions)
                ?? throw new JsonException("Invalid CPU settings evidence.");
            if (savedEvidence.TryGetProperty("verified", out var verified) && verified.GetBoolean() != settingsEvidence.Verified)
                throw new JsonException("CPU settings verification conflicts with raw readbacks.");
        }
        var context = new BlenderCpuStageContext(identity.GetProperty("runId").GetGuid(),
            Text(identity, "mode") switch
            {
                "office" => OperatingMode.Office, "gaming" => OperatingMode.Gaming, "turbo" => OperatingMode.Turbo,
                _ => throw new JsonException("Unknown CPU stage mode.")
            }, Number(identity.GetProperty("requestedPowerLimitW"), positive: true),
            Text(identity, "stage") switch
            {
                "scan" => BlenderCpuStagePhase.Scan, "candidateRetest" => BlenderCpuStagePhase.CandidateRetest,
                "combinedValidation" => BlenderCpuStagePhase.CombinedValidation,
                _ => throw new JsonException("Unknown CPU stage phase.")
            }, identity.GetProperty("measurementIndex").GetInt32())
        {
            SettingsEvidence = settingsEvidence,
            ScoreClock = identity.TryGetProperty("scoreClock", out var scoreClock) && scoreClock.GetBoolean()
        };
        if (context.RunId == Guid.Empty || context.MeasurementIndex <= 0
            || Text(identity, "workloadId") != context.WorkloadId
            || Text(identity, "profileLabel") != context.ProfileLabel
            || Text(trace, "confirmedProfile") != context.ProfileLabel
            || identity.GetProperty("controlVerified").GetBoolean() != context.ControlVerified
            || identity.GetProperty("formalEligible").GetBoolean()
            || identity.GetProperty("actualAverageClockMHz").ValueKind != JsonValueKind.Null)
            throw new JsonException("Missing or conflicting CPU stage identity/availability fields.");

        string status = Text(trace, "status");
        if (status is not ("capture_completed" or "capture_incomplete")) throw new JsonException("Unknown capture status.");
        bool cancelled = trace.GetProperty("cancelled").GetBoolean();
        string[] errors = trace.GetProperty("errors").EnumerateArray()
            .Select(error => error.GetString() ?? throw new JsonException("Invalid trace error.")).ToArray();
        var rounds = new List<Round>();
        int previousOrdinal = -1;
        foreach (var suite in trace.GetProperty("suites").EnumerateArray())
        {
            string phase = Text(suite, "phase");
            int index = suite.GetProperty("index").GetInt32();
            int maxIndex = phase switch { "warmup" => 4, "scoring" => 3, _ => throw new JsonException("Unknown round phase.") };
            int ordinal = phase == "warmup" ? index - 1 : index + 3;
            if (index <= 0 || index > maxIndex || ordinal <= previousOrdinal)
                throw new JsonException("Conflicting, duplicate or out-of-order round identity.");
            previousOrdinal = ordinal;
            if (Text(suite, "confirmedProfile") != context.ProfileLabel) throw new JsonException("Round profile conflicts with stage mode.");
            string roundStatus = Text(suite, "status");
            var scores = new double?[3];
            var seen = new HashSet<int>();
            foreach (var scene in suite.GetProperty("scenes").EnumerateArray())
            {
                int sceneIndex = Array.IndexOf(SceneNames, Text(scene, "scene"));
                if (sceneIndex < 0 || !seen.Add(sceneIndex)) throw new JsonException("Unknown or duplicate scene.");
                if (Text(scene, "deviceType") != "CPU" || Text(scene, "blenderVersion") is not ("5.2.0" or "5.2.0 LTS"))
                    throw new JsonException("Scene workload identity conflicts with CPU stage.");
                scores[sceneIndex] = PositiveField(scene, "samplesPerMinute");
                if (scores[sceneIndex] is null && !context.ScoreClock) throw new JsonException("Expected a positive scene score.");
            }
            double? total = NullableNumber(suite.GetProperty("totalSamplesPerMinute"));
            double? power = NullableNumber(suite.GetProperty("averagePackagePowerW"));
            int? exit = NullableInt(suite.GetProperty("exitCode"));
            int? active = NullableInt(suite.GetProperty("activeProcessCount"));
            string? error = suite.GetProperty("error").GetString();
            bool complete = roundStatus == "complete" && exit == 0 && active == 0 && error is null
                && scores.All(score => score.HasValue) && total is > 0
                && !(suite.TryGetProperty("thermalStop",out var thermalStop) && thermalStop.ValueKind != JsonValueKind.Null);
            rounds.Add(new(phase, index, roundStatus, scores, total, power, exit, active, error, complete));
        }

        BlenderOpenDataCaptureSummary? summary = null;
        var savedSummary = trace.GetProperty("summary");
        if (savedSummary.ValueKind != JsonValueKind.Null)
        {
            var sceneScores = new Dictionary<string, BlenderScoreRange>();
            foreach (var scene in savedSummary.GetProperty("sceneScores").EnumerateObject())
            {
                if (!SceneNames.Contains(scene.Name, StringComparer.Ordinal) || !sceneScores.TryAdd(scene.Name, Range(scene.Value)))
                    throw new JsonException("Unknown or duplicate summary scene.");
            }
            if (sceneScores.Count != 3) throw new JsonException("Missing summary scene.");
            summary = new(sceneScores, Range(savedSummary.GetProperty("suiteTotals")));
        }
        bool completeRecord = status == "capture_completed" && !cancelled && errors.Length == 0
            && rounds.Count == 7 && rounds.All(round => round.Complete) && summary is not null;
        var text = new StringBuilder();
        text.AppendLine("# Blender 内部 CPU 阶段逐轮报告");
        text.AppendLine();
        text.AppendLine("仅展示已保存记录，不构成正式验收。计分边界与逐核覆盖依据 manifest 逐场景核对。");
        text.AppendLine($"输入绝对路径：{Escape(path)}");
        text.AppendLine($"输入 SHA-256：{hash}");
        text.AppendLine($"RunId：{context.RunId:D}；阶段：{context.Stage}；测量序号：{context.MeasurementIndex}");
        text.AppendLine($"工作负载：{context.WorkloadId}");
        text.AppendLine($"档位：{context.ProfileLabel}（{(context.ControlVerified ? "保存的官方界面与 EC 设置读回一致" : "用户声明，未确认设置读回")}）");
        text.AppendLine($"请求功耗设置：{F(context.RequestedPowerLimitW)} W。");
        text.AppendLine($"ControlVerified={context.ControlVerified.ToString().ToLowerInvariant()}；FormalEligible=false；ActualAverageClockMHz=null（未知频率，MHz）。");
        text.AppendLine("EC 设置确认不等于实测功耗，不要求负载持续达到设置值。");
        text.AppendLine("套级平均封装功耗包含装载、场景切换和结果处理，不是计分窗口功耗。");
        if (trace.TryGetProperty("thermalPolicy",out var policy) && policy.ValueKind != JsonValueKind.Null)
        {
            string version = Text(policy,"version"), scope = Text(policy,"monitoringScope");
            double starting = Number(policy.GetProperty("maximumStartingTemperatureCelsius"),positive:true);
            double instant = Number(policy.GetProperty("instantStopTemperatureCelsius"),positive:true);
            int? sustained = NullableInt(policy.GetProperty("sustainedTemperatureCelsius"));
            int? duration = NullableInt(policy.GetProperty("sustainedDurationMilliseconds"));
            if (sustained.HasValue != duration.HasValue || sustained <= 0 || duration <= 0)
                throw new JsonException("Invalid sustained thermal policy.");
            text.AppendLine($"温度策略：{Escape(version)}；首套起温上限 {F(starting)}°C；即时停止≥{F(instant)}°C；" +
                (sustained.HasValue ? $"持续高温≥{F(sustained)}°C 达 {F(duration)} ms；" : "未启用持续高温判据；") +
                $"监测范围：{Escape(scope)}。");
            if (scope == "per-suite-observed")
                text.AppendLine("每套连续观测段内计时；套间无测温区间未知，不合并高温时间，也不推断已降温。");
        }
        else text.AppendLine("温度策略：旧版/未记录。");
        foreach (var suite in trace.GetProperty("suites").EnumerateArray())
        {
            if (!suite.TryGetProperty("thermalStop",out var stop) || stop.ValueKind == JsonValueKind.Null) continue;
            string kind = Text(stop,"kind") switch { "starting" => "起温超过门槛", "instant" => "即时温度触线", "sustained" => "持续高温触线", var other => other };
            text.AppendLine($"温停 {Escape(Text(suite,"phase"))}/{suite.GetProperty("index").GetInt32()}：{Escape(kind)}；" +
                $"实测 {F(Number(stop.GetProperty("temperatureCelsius"),positive:true))}°C；" +
                $"阈值 {F(Number(stop.GetProperty("thresholdCelsius"),positive:true))}°C；" +
                $"已观测持续时间 {F(NullableNumber(stop.GetProperty("observedDurationMilliseconds")))} ms。");
        }
        text.AppendLine($"捕获状态：{status}；Cancelled={cancelled.ToString().ToLowerInvariant()}；trace.Errors={errors.Length}");
        text.AppendLine(completeRecord ? "展示状态：记录完整（仅展示意义）。" : "展示状态：记录不完整；缺失、取消或失败不补0，不展示后三轮统计。");
        if (summary is null) text.AppendLine("缺少已记录 Summary。");
        foreach (string error in errors) text.AppendLine($"错误：{Escape(error)}");

        foreach (var (phase, count, title) in new[] { ("warmup", 4, "预热（不计分）"), ("scoring", 3, "计分原值") })
        {
            text.AppendLine();
            text.AppendLine($"## {title}");
            text.AppendLine();
            text.AppendLine("三场景及总分单位：样本/分；功耗单位：W。");
            text.AppendLine();
            text.AppendLine("| 轮次 | monster | junkshop | classroom | 总分 | 套级平均封装功耗 W | 状态 / 错误 |");
            text.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");
            foreach (var round in rounds.Where(round => round.Phase == phase))
                text.AppendLine($"| {round.Index} | {F(round.Scores[0])} | {F(round.Scores[1])} | {F(round.Scores[2])} | {F(round.Total)} | {F(round.PowerW)} | " +
                    $"{Escape(round.Status)}; exit={round.ExitCode?.ToString(CultureInfo.InvariantCulture) ?? "未知"}; active={round.ActiveProcesses?.ToString(CultureInfo.InvariantCulture) ?? "未知"}; " +
                    $"{(round.Complete ? "完整" : "不完整")}{(round.Error is null ? "" : "; " + Escape(round.Error))} |");
            int[] missing = Enumerable.Range(1, count).Except(rounds.Where(round => round.Phase == phase).Select(round => round.Index)).ToArray();
            if (missing.Length > 0) text.AppendLine($"缺失轮次：{string.Join(", ", missing)}。");
        }
        AppendRenderTelemetry(text, trace);
        if (completeRecord)
        {
            text.AppendLine();
            text.AppendLine("## 已记录的后三轮统计");
            text.AppendLine();
            text.AppendLine("原 Summary 值，单位：样本/分。预热排除，慢轮保留；不据此建立稳定性合格线。");
            text.AppendLine();
            text.AppendLine("| 场景 | 均值 | 最小 | 最大 | 极差 |");
            text.AppendLine("| --- | --- | --- | --- | --- |");
            foreach (string scene in SceneNames.Append("总分"))
            {
                var range = scene == "总分" ? summary!.SuiteTotals : summary!.SceneScores[scene];
                text.AppendLine($"| {scene} | {F(range.MeanSamplesPerMinute)} | {F(range.MinimumSamplesPerMinute)} | {F(range.MaximumSamplesPerMinute)} | {F(range.RangeSamplesPerMinute)} |");
            }
        }
        AppendScoreTimings(text, trace, context, rounds);
        return text.ToString();
    }

    private static void AppendScoreTimings(StringBuilder text, JsonElement trace, BlenderCpuStageContext context, List<Round> rounds)
    {
        text.AppendLine();
        text.AppendLine("## 逐场景计分边界与计数覆盖");
        text.AppendLine();
        text.AppendLine("每行对应一项已保存的官方成绩。QPC 是时钟刻度，QPF 是每秒刻度数。逐核调用前后戳即使都落在计分端点，也只表示在该刻度观测到重合。");
        text.AppendLine();
        text.AppendLine("| 阶段/轮次 | 场景 | 样本/分 | 起始 QPC | 结束 QPC | QPF (Hz) | Blender PID | 逐核计数覆盖 | 诊断 |");
        text.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var (suite, round) in trace.GetProperty("suites").EnumerateArray().Zip(rounds))
        {
            foreach (var scene in suite.GetProperty("scenes").EnumerateArray())
            {
                string name = Text(scene, "scene");
                double? samplesPerMinute = round.Scores[Array.IndexOf(SceneNames, name)];
                var issues = new List<string>();
                BlenderScoreInterval? interval = null;
                int? pid = null;
                string coverage = "未知";
                try
                {
                    var saved = Field(scene, "scoreTiming");
                    if (saved.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                        issues.Add("缺少计分起止");
                    else
                    {
                        if (Field(saved, "issue") is { ValueKind: JsonValueKind.String } issue) issues.Add(issue.GetString()!);
                        if (Field(saved, "interval").ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            issues.Add("缺少计分起止");
                        var timing = saved.Deserialize<BlenderSceneScoreTiming>(SettingsJsonOptions);
                        if (timing is not null)
                        {
                            var window = FindScoreWindow(suite, scene);
                            if (TextField(trace, "captureId") is not { } id || !Guid.TryParse(id, out var captureId) || captureId == Guid.Empty)
                                throw new JsonException("采集记录缺少有效的 CaptureId");
                            string pipe = TextField(suite, "renderPipeName") ?? throw new JsonException("本轮缺少 renderPipeName");
                            string checksum = TextField(scene, "sceneChecksum") ?? throw new JsonException("成绩缺少场景校验值");
                            if (IntegerField(window, "processId") is not (> 0 and <= int.MaxValue))
                                throw new JsonException("渲染窗口缺少有效 PID");
                            var expected = new BlenderScoreCall(context.RunId, captureId, round.Phase, round.Index, pipe, checksum, window.GetProperty("processId").GetInt32());
                            CheckCall("渲染窗口", ReadCall(window), expected);
                            pid = expected.ProcessId;
                            CheckCall("成绩", timing.Call, expected);
                            if (timing.Interval is { } score)
                            {
                                CheckScoreInterval(trace, suite, window, context, score, scene, samplesPerMinute);
                                interval = score;
                                coverage = ReadCoverage(trace, window, expected, score, timing.CounterCoverage, issues);
                            }
                        }
                    }
                }
                catch (JsonException error) { issues.Add(error.Message); }
                text.AppendLine($"| {round.Phase}/{round.Index} | {Escape(name)} | {F(samplesPerMinute)} | " +
                    $"{Ticks(interval?.StartQpc)} | {Ticks(interval?.EndQpc)} | {Ticks(interval?.QpcFrequency)} | {Ticks(pid)} | {coverage} | " +
                    $"{(issues.Count == 0 ? "—" : Escape(string.Join("。", issues)))} |");
            }
        }
    }

    private static JsonElement FindScoreWindow(JsonElement suite, JsonElement scene)
    {
        string name = Text(scene, "scene");
        string checksum = TextField(scene, "sceneChecksum") ?? throw new JsonException("成绩缺少场景校验值");
        var windows = Field(suite, "renderWindows");
        var matches = windows.ValueKind == JsonValueKind.Array ? windows.EnumerateArray().Where(w =>
            TextField(w, "scene") == name || string.Equals(TextField(w, "sceneCacheKey"), checksum, StringComparison.OrdinalIgnoreCase)).ToArray() : [];
        if (matches.Length != 1) throw new JsonException(matches.Length == 0 ? "缺少对应的渲染窗口" : "场景渲染窗口重复");
        var window = matches[0];
        if (TextField(window, "scene") != name || !string.Equals(TextField(window, "sceneCacheKey"), checksum, StringComparison.OrdinalIgnoreCase))
            throw new JsonException($"渲染窗口的场景或校验值不符，读到 {TextField(window, "scene") ?? "未知"} / {TextField(window, "sceneCacheKey") ?? "未知"}，期望 {name} / {checksum}");
        return window;
    }

    private static BlenderScoreCall? ReadCall(JsonElement source) => Field(source, "call") is { ValueKind: JsonValueKind.Object } call
        ? call.Deserialize<BlenderScoreCall>(SettingsJsonOptions) : null;

    private static void CheckCall(string side, BlenderScoreCall? call, BlenderScoreCall expected)
    {
        if (call is null) throw new JsonException($"{side}缺少调用标识");
        if (call == expected) return;
        string detail = call.RunId != expected.RunId ? $"RunId 读到 {call.RunId:D}，期望 {expected.RunId:D}"
            : call.CaptureId != expected.CaptureId ? $"CaptureId 读到 {call.CaptureId:D}，期望 {expected.CaptureId:D}"
            : call.Phase != expected.Phase ? $"阶段读到 {call.Phase ?? "未知"}，期望 {expected.Phase}"
            : call.Index != expected.Index ? $"轮次读到 {call.Index}，期望 {expected.Index}"
            : call.Pipe != expected.Pipe ? $"管道读到 {call.Pipe ?? "未知"}，期望 {expected.Pipe}"
            : call.SceneChecksum != expected.SceneChecksum ? $"场景校验值读到 {call.SceneChecksum ?? "未知"}，期望 {expected.SceneChecksum}"
            : $"PID 读到 {call.ProcessId}，期望 {expected.ProcessId}";
        throw new JsonException($"{side}调用身份不符，{detail}");
    }

    private static void CheckScoreInterval(JsonElement trace, JsonElement suite, JsonElement window,
        BlenderCpuStageContext context, BlenderScoreInterval score, JsonElement scene, double? samplesPerMinute)
    {
        if (!context.ScoreClock || TextField(trace, "timestampSource") != BlenderSceneTiming.SystemClock ||
            !string.Equals(TextField(suite, "blenderSha256"), BlenderOpenDataRuntime.ScoreBlenderSha256, StringComparison.OrdinalIgnoreCase))
            throw new JsonException("计分时钟来源或 Blender 诊断构建身份不符");
        if (score.QpcFrequency != 10_000_000) throw new JsonException($"计分 QPF 为 {score.QpcFrequency}，该构建验证的频率为 10000000 Hz");
        foreach (var (source, label) in new[] { (trace, "采集"), (suite, "本轮"), (window, "渲染窗口") })
        {
            long? saved = IntegerField(source, "timestampFrequency");
            if (saved != score.QpcFrequency) throw new JsonException($"{label} QPF 不符，读到 {Ticks(saved)}，计分 QPF 为 {score.QpcFrequency}");
        }
        if (TextField(window, "status") != "complete" || Field(window, "renderSucceeded").ValueKind != JsonValueKind.True ||
            IntegerField(window, "startedTimestamp") is not long start || IntegerField(window, "endedTimestamp") is not long end)
            throw new JsonException("缺少完整渲染调用的外围边界");
        if (score.StartQpc <= 0 || score.EndQpc <= score.StartQpc || start < 0 || score.StartQpc < start || score.EndQpc > end)
            throw new JsonException($"计分区间 [{score.StartQpc}, {score.EndQpc}] 与外围边界 [{start}, {end}] 不符");
        if (BlenderScoreClock.UniqueTick(score.StartSeconds) != score.StartQpc)
            throw new JsonException($"起始 QPC {score.StartQpc} 与保存的起始秒数不符");
        if (BlenderScoreClock.UniqueTick(score.EndSeconds) != score.EndQpc)
            throw new JsonException($"结束 QPC {score.EndQpc} 与保存的结束秒数不符");

        if (IntegerField(scene, "numberOfSamples") is not long samples || samples is <= 0 or > int.MaxValue)
            throw new JsonException("官方样本数缺失或无效");
        if (PositiveField(scene, "timeForSamples") is not double seconds)
            throw new JsonException("官方计分用时缺失或无效");
        if (samplesPerMinute != 60 / (seconds / samples))
            throw new JsonException("官方样本/分缺失或与样本数、计分用时不符");
        string sixDecimalSeconds = (score.EndSeconds - score.StartSeconds).ToString("F6", CultureInfo.InvariantCulture);
        if (double.Parse(sixDecimalSeconds, CultureInfo.InvariantCulture) != seconds)
            throw new JsonException($"计分两端秒差按六位小数为 {sixDecimalSeconds}，官方计分用时为 {F(seconds)}");
    }

    private static string ReadCoverage(JsonElement trace, JsonElement window, BlenderScoreCall expected,
        BlenderScoreInterval score, string? saved, List<string> issues)
    {
        var first = ReadSnapshot("start", "起始侧");
        var last = ReadSnapshot("end", "结束侧");
        if (first is null || last is null) return "未知";
        var processors = Field(Field(Field(trace, "renderTelemetry"), "counters"), "logicalProcessors");
        if (processors.ValueKind != JsonValueKind.Array) throw new JsonException("缺少声明的逻辑处理器集合");
        var declared = processors.Deserialize<ProcessorAddress[]>(TimingJsonOptions)!;
        string assessed = BlenderScoreCounterCoverage.Assess(first, last, declared, score.QpcFrequency, score.StartQpc, score.EndQpc);
        if (saved is not null && saved != assessed) issues.Add($"保存的覆盖结论 {saved} 与原始逐核读数复核结果不符");
        return assessed switch
        {
            "missing_or_invalid_counter_evidence" => "逐核读数缺失或无效",
            "qpc_frequency_mismatch" => "逐核时钟频率不符",
            "processor_set_mismatch" => "逻辑处理器集合不符",
            "score_window_not_covered" => "未覆盖完整计分段",
            "score_window_covered_only" => "仅覆盖计分段",
            "observed_exact_qpc_endpoints" => "所有逐核调用前后戳均观测在计分端点",
            _ => throw new JsonException($"未知的逐核覆盖结论 {assessed}")
        };

        BlenderRawCounterSnapshot? ReadSnapshot(string key, string side)
        {
            var counters = Field(Field(window, key), "counters");
            try
            {
                if (counters.ValueKind != JsonValueKind.Object) throw new JsonException("缺少逐核快照");
                var snapshot = counters.Deserialize<BlenderRawCounterSnapshot>(TimingJsonOptions)!;
                CheckCall("逐核", snapshot.Call, expected);
                return snapshot;
            }
            catch (JsonException error) { issues.Add($"{side}逐核计数，{error.Message}"); return null; }
        }
    }

    private static JsonElement Field(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value) ? value : default;
    private static string? TextField(JsonElement obj, string name) => Field(obj, name) is { ValueKind: JsonValueKind.String } field &&
        !string.IsNullOrWhiteSpace(field.GetString()) ? field.GetString() : null;
    private static long? IntegerField(JsonElement obj, string name) => Field(obj, name) is { ValueKind: JsonValueKind.Number } field &&
        field.TryGetInt64(out long value) ? value : null;
    private static double? PositiveField(JsonElement obj, string name) => Field(obj, name) is { ValueKind: JsonValueKind.Number } field &&
        field.TryGetDouble(out double value) && double.IsFinite(value) && value > 0 ? value : null;
    private static string Ticks(long? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "未知";

    private static void AppendRenderTelemetry(StringBuilder text, JsonElement trace)
    {
        text.AppendLine();
        text.AppendLine("## 整段渲染调用遥测");
        text.AppendLine();
        if (!trace.TryGetProperty("renderTelemetry", out var telemetry) || telemetry.ValueKind == JsonValueKind.Null)
        {
            text.AppendLine("该记录未包含渲染调用遥测；不能从套级功耗倒推逐场景功耗或频率。");
            return;
        }
        if (Text(telemetry, "scope") != "render-call-with-synchronization") throw new JsonException("Unknown render telemetry scope.");
        text.AppendLine("官方样本/分保持原算法。调用耗时包含同步开销；功耗由调用外侧两端能耗快照计算，包含通信与采样外延，尚未现场验证精确对应关系。");
        text.AppendLine("逐逻辑处理器的原始 APERF/MPERF 和各自时间边界保存在 manifest；顺序采样不冒充共同端点，平均频率仍为未知。");
        text.AppendLine();
        text.AppendLine("| 外层阶段/轮次 | 场景 | 调用秒 | 能耗设备区间秒 | 封装功耗 W | 起/止计数处理器数 | 平均频率 MHz | 状态/错误 |");
        text.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var suite in trace.GetProperty("suites").EnumerateArray())
        {
            if (!suite.TryGetProperty("renderWindows", out var windows) || windows.ValueKind == JsonValueKind.Null) continue;
            foreach (var window in windows.EnumerateArray())
            {
                long? frequency = IntegerField(window, "timestampFrequency");
                if (Text(window, "scope") != "render-call-with-synchronization"
                    || Text(window, "powerScope") != "energy-snapshots-bracketing-render-call"
                    || window.GetProperty("actualAverageClockMHz").ValueKind != JsonValueKind.Null)
                    throw new JsonException("Invalid render telemetry identity or clock.");
                string? scene = window.GetProperty("scene").GetString();
                if (scene is not null && !SceneNames.Contains(scene, StringComparer.Ordinal)) throw new JsonException("Unknown render scene.");
                long? start = IntegerField(window, "startedTimestamp"), end = IntegerField(window, "endedTimestamp");
                double? seconds = start is >= 0 && end >= start && frequency is > 0 ? (end - start) / (double?)frequency : null;
                var first = Field(window, "start");
                var last = Field(window, "end");
                ulong? DeviceTime(JsonElement sample) => Field(Field(sample, "energy"), "deviceTime100Ns") is { ValueKind: JsonValueKind.Number } time
                    && time.TryGetUInt64(out ulong value) ? value : null;
                int? Count(JsonElement sample) => Field(Field(sample, "counters"), "processors") is { ValueKind: JsonValueKind.Array } rows
                    ? rows.GetArrayLength() : null;
                ulong? firstTime = DeviceTime(first), lastTime = DeviceTime(last);
                double? deviceSeconds = firstTime is not null && lastTime >= firstTime ? (lastTime - firstTime) * 1e-7 : null;
                string status = Text(window, "status");
                if (status is not ("complete" or "incomplete")) throw new JsonException("Unknown render window status.");
                string? error = window.GetProperty("error").GetString();
                text.AppendLine($"| {Escape(Text(suite, "phase"))}/{suite.GetProperty("index").GetInt32()} | {Escape(scene ?? Text(window, "sceneCacheKey"))} | " +
                    $"{F(seconds)} | {F(deviceSeconds)} | {F(NullableNumber(window.GetProperty("averagePackagePowerW")))} | {Count(first)?.ToString() ?? "未知"}/{Count(last)?.ToString() ?? "未知"} | 未知 | " +
                    $"{Escape(status)}{(error is null ? "" : "; " + Escape(error))} |");
            }
        }
        string close = Field(Field(Field(telemetry, "counters"), "closeResult"), "ok").ValueKind switch
        {
            JsonValueKind.True => "成功", JsonValueKind.False => "失败", _ => "未记录"
        };
        text.AppendLine($"原始计数器句柄关闭：{close}。");
    }

    private static string Text(JsonElement obj, string name) => obj.GetProperty(name).GetString()
        is { Length: > 0 } value ? value : throw new JsonException($"Missing {name}.");

    private static double Number(JsonElement value, bool positive = false)
    {
        double number = value.GetDouble();
        return double.IsFinite(number) && (positive ? number > 0 : number >= 0)
            ? number : throw new JsonException("Expected a finite nonnegative number (positive for scores/power request).");
    }

    private static double? NullableNumber(JsonElement value) => value.ValueKind == JsonValueKind.Null ? null : Number(value);
    private static int? NullableInt(JsonElement value) => value.ValueKind == JsonValueKind.Null ? null : value.GetInt32();
    private static BlenderScoreRange Range(JsonElement value) => new(
        Number(value.GetProperty("meanSamplesPerMinute"), true), Number(value.GetProperty("minimumSamplesPerMinute"), true),
        Number(value.GetProperty("maximumSamplesPerMinute"), true), Number(value.GetProperty("rangeSamplesPerMinute")));
    private static string F(double? value) => value?.ToString("R", CultureInfo.InvariantCulture) ?? "未记录";
    private static string Escape(string value) => WebUtility.HtmlEncode(value).Replace("|", "&#124;", StringComparison.Ordinal)
        .Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal)
        .Replace("*", "&#42;", StringComparison.Ordinal).Replace("_", "&#95;", StringComparison.Ordinal)
        .Replace("[", "&#91;", StringComparison.Ordinal).Replace("]", "&#93;", StringComparison.Ordinal)
        .Replace("`", "&#96;", StringComparison.Ordinal).Replace("\\", "&#92;", StringComparison.Ordinal);
}
