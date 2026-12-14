using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PerformanceTuner.Core;

public static partial class GcuDiagnosticHistory
{
    public static async Task<GcuFullCpuReadResult> ReadFullCpuAsync(string root, Guid runId, string packageSha256,
        GcuFullCpuKind expectedKind, CancellationToken token)
    {
        var identity = GcuFullCpuContract.ForPower(expectedKind switch
        { GcuFullCpuKind.Gaming60 => 60, GcuFullCpuKind.Gaming75 => 75, _ => throw new ArgumentOutOfRangeException(nameof(expectedKind)) });
        var read = await ReadCpuCoreAsync(root, runId, packageSha256, identity, token).ConfigureAwait(false);
        return new(identity, read.Fingerprint, read.Cpu) { RunFacts = read.Facts };
    }
    public static async Task<string?> CheckAsync(string workspaceRoot, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string examined = workspaceRoot;
        try
        {
            string root = CpuGpuHistoryReader.CheckPath(workspaceRoot);
            string packages = Within(root, ".tools/gcu-pl1-control/packages");
            string results = Within(root, ".tools/gcu-pl1-control/results");
            var recoveryChecks = await ReadRecoveryPackages(root, token).ConfigureAwait(false);
            var launchReviews = await ReadLaunchFailureReviews(root, token).ConfigureAwait(false);
            var launched = new HashSet<Guid>();
            foreach (string directory in Directories(packages))
            {
                token.ThrowIfCancellationRequested();
                examined = directory;
                Require(Guid.TryParseExact(Path.GetFileName(directory), "N", out Guid id) && id != Guid.Empty, "包目录编号无效。");
                examined = $"{id:D}；{directory}";
                var package = await Read(Within(directory, "package.json"), token).ConfigureAwait(false);
                int version = package.GetProperty("schemaVersion").GetInt32();
                var control = CheckPackage(package, id, version);
                string marker = Within(directory, "launch.once");
                if (!Exists(marker))
                {
                    Require(!Exists(Within(directory, "launch-completion.json")), "包没有启动标记但存在启动结果。");
                    continue;
                }
                Require(DateTimeOffset.TryParse(await File.ReadAllTextAsync(marker, token).ConfigureAwait(false), CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out _), "包启动标记无效。");
                launched.Add(id);
                if (launchReviews.Contains(id))
                {
                    Require(!recoveryChecks.ContainsKey(id), "启动前失败处置不能混用独立恢复记录。");
                    continue;
                }
                var launch = await Read(Within(directory, "launch-completion.json"), token).ConfigureAwait(false);
                string runDirectory = Within(results, id.ToString("N"));
                Require(Id(launch, "packageId") == id && SamePath(Within(root, Text(launch, "runPath")), runDirectory), "包与运行目录不一致。");
                var run = await CheckRun(root, runDirectory, id, control, Within(directory, "package.json"), Text(launch, "status"), token).ConfigureAwait(false);
                var safety = await CheckRecovery(root, runDirectory, id, Within(directory, "package.json"), run, control,
                    recoveryChecks.GetValueOrDefault(id) ?? [], token).ConfigureAwait(false);
                Require(safety.Safe, safety.Reason ?? "恢复尚未确认。");
            }
            Require(recoveryChecks.Keys.All(launched.Contains), "独立恢复缺少对应的已启动原运行。");
            Require(launchReviews.All(launched.Contains), "启动失败处置缺少对应的已启动原运行。");

            // 老模拟没有现场包；现场包的来源判定不能被结果中的模拟标签覆盖。
            foreach (string directory in Directories(results))
            {
                token.ThrowIfCancellationRequested();
                examined = directory;
                if (Guid.TryParseExact(Path.GetFileName(directory), "N", out Guid id) && launched.Contains(id)) continue;
                bool simulation = false;
                foreach (string name in new[] { "completion.json", "cpu-request.json", "cpu-diagnostic.json" })
                {
                    string path = Within(directory, name);
                    if (!Exists(path)) continue;
                    var record = await Read(path, token).ConfigureAwait(false);
                    var source = name == "completion.json" ? record.GetProperty("value") : record;
                    string kind = Text(source, "inputKind");
                    Require(kind == "offline_simulation", "孤立现场记录缺少已启动固定包，不能确认恢复。");
                    simulation = true;
                }
                Require(simulation, "孤立运行缺少可核实的来源或收尾记录。");
            }
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
            or InvalidOperationException or KeyNotFoundException or FormatException or ArgumentException or OverflowException)
        {
            token.ThrowIfCancellationRequested();
            return $"后台诊断历史无法确认恢复，请先人工核对。记录：{examined}；{error.Message}";
        }
    }

    private sealed record RunEvidence(JsonElement Result, Dictionary<string, (string Path, JsonElement Value)> Stages, CpuEvidence? Cpu,
        DateTimeOffset? FinishedUtc);
    private sealed record CpuEvidence(JsonElement Summary, JsonElement Work, Guid? CaptureId, JsonElement Worker, JsonElement Manifest, string? ManifestPath);
    private sealed record RecoveryEvidence(bool Safe, Guid? CheckId, string? Reason);
    private sealed record PackageControl(int Version, int ApplyPl1, GcuMonsterProbeKind? ProbeKind, GcuFullCpuIdentity? Full = null);

    private static PackageControl CheckPackage(JsonElement package, Guid id, int version)
    {
        if (version == 4)
        {
            var full = GcuFullCpuContract.ReadPackage(package, id);
            return new(4, full.Power, null, full);
        }
        Require(version is 1 or 2 or 3 && Id(package, "packageId") == id, "包版本或编号无效。");
        Require(Text(package, "status") == "prepared" && !Flag(package, "executed"), "包准备记录无效。");
        var scope = package.GetProperty("scope");
        GcuMonsterProbeKind? kind = version == 3 ? GcuMonsterProbeManifest.ParseKind(Text(scope, "kind")) : null;
        int power = kind.HasValue ? GcuMonsterProbeManifest.Identity(kind.Value).Power : 75;
        Require(Number(scope, "operatingMode") == 1 && Number(scope, "profileIndex") == 0
            && Number(scope, "applyPl1") == power && Number(scope, "restorePl1") == 80 && !Flag(scope, "formalEligible"), "包范围无效。");
        Require(version == 1 ? !Flag(scope, "load") : Flag(scope, "load") && (version == 3 || Text(scope, "kind") == "cpu_gaming75_4w3s")
            && Text(package, "inputKind") == "field_diagnostic", "包现场来源或CPU范围无效。");
        if (version == 3)
            Require(Number(scope, "outerSuites") == 1 && Number(scope, "internalWarmups") == 1 && Number(scope, "fullAttempts") == 1
                && Number(scope, "afterBeginMilliseconds") == 5000 && Number(scope, "totalMilliseconds") == 20000 && Number(scope, "energyIntervalMilliseconds") == 250
                && Number(scope, "maximumStartingTemperatureCelsius") == 80 && Number(scope, "instantStopTemperatureCelsius") == 95
                && Number(scope, "sustainedTemperatureCelsius") == 90 && Number(scope, "sustainedDurationMilliseconds") == 10000
                && Strings(scope, "scenes").SequenceEqual(new[] { "monster" }) && !Flag(scope, "openOfficialUi")
                && Flag(scope, "serviceMaySaveOfficialProfileAndLogs"), "短诊断固定范围无效。");
        return new(version, power, kind);
    }

    private static async Task<RunEvidence> CheckRun(string root, string directory, Guid id, PackageControl control, string packagePath, string launchStatus,
        CancellationToken token)
    {
        Require((await File.ReadAllTextAsync(Within(directory, "started.once"), token).ConfigureAwait(false)).Trim() == id.ToString("D"), "运行启动编号不一致。");
        var completion = await Read(Within(directory, "completion.json"), token).ConfigureAwait(false);
        Require(Id(completion, "runId") == id && Text(completion, "stage") == "Finished", "运行收尾编号或阶段无效。");
        var result = completion.GetProperty("value");
        string status = Text(result, "status");
        Require(Text(result, "inputKind") == "field_diagnostic" && status == launchStatus
            && status is ("diagnostic_completed" or "failed" or "cancelled" or "rejected"), "现场运行来源或终态无效。");
        Require(Flag(result, "closed") && Flag(result, "evidenceComplete"), "连接关闭或证据保存未确认。");
        foreach (string name in new[] { "hardwareVerified", "recoveryConfirmed", "FormalEligible", "ConcurrencyVerified", "requestCorrelated", "serviceFreshnessConfirmed" })
            Require(!Flag(result, name), "后台诊断不能升级正式验证标志。");
        Strings(result, "errors");

        var stages = new Dictionary<string, (string Path, JsonElement Value)>(StringComparer.Ordinal);
        foreach (string path in Directory.EnumerateFiles(directory, "*.json"))
        {
            token.ThrowIfCancellationRequested();
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.Length < 8 || name[6] != '-' || !name.AsSpan(0, 6).ToString().All(char.IsAsciiDigit)) continue;
            var stage = await Read(Within(directory, path), token).ConfigureAwait(false);
            Require(Id(stage, "runId") == id && Text(stage, "stage") == name[7..], "阶段原件的编号或文件名不一致。");
            Require(stages.TryAdd(name[7..], (path, stage.GetProperty("value"))), "阶段原件重复。");
        }
        Require(stages.TryGetValue("Finished", out var finished) && JsonElement.DeepEquals(finished.Value, result), "Finished与completion原件不一致。");
        Require(stages.ContainsKey("Protocol"), "缺少协议收尾原件。");
        bool applied = Flag(result, "applyAttempted"), restored = Flag(result, "restoreAttempted");
        Require(applied == stages.ContainsKey("BeforeApply") && restored == stages.ContainsKey("BeforeRestoreRequest"), "设置请求与阶段记录矛盾。");
        if (applied) Require(Text(stages["BeforeApply"].Value, "PL1") == control.ApplyPl1.ToString(CultureInfo.InvariantCulture), "功耗请求原件与包不符。");
        if (restored) Require(Text(stages["BeforeRestoreRequest"].Value, "PL1") == "80", "80 W请求原件无效。");
        // 独立功耗恢复不能替代原CPU进程退出和资源清理证据。
        var cpu = control.Version >= 2 ? await CheckCpu(root, directory, id, packagePath, result, stages, control.ProbeKind, control.Full, token).ConfigureAwait(false) : null;
        if (control.Version == 1) Require(!result.TryGetProperty("work", out _), "无负载v1包不能包含CPU工作阶段。");
        return new(result, stages, cpu, FullCpuDate(completion, "recordedAtUtc"));
    }

    private static async Task<RecoveryEvidence> CheckRecovery(string root, string directory, Guid id, string packagePath,
        RunEvidence run, PackageControl control, IReadOnlyList<JsonElement> recoveryChecks, CancellationToken token)
    {
        var result = run.Result;
        var stages = run.Stages;
        bool applied = Flag(result, "applyAttempted"), restored = Flag(result, "restoreAttempted");
        string status = Text(result, "status"), recovery = Text(result, "recovery");
        if (recoveryChecks.Count > 0)
        {
            Require(applied && !restored && status == "failed" && recovery == "unconfirmed", "独立恢复与原失败状态不匹配。");
            foreach (var check in recoveryChecks)
                await CheckIndependentRecovery(root, directory, id, packagePath, result, stages, check, control.ApplyPl1, token).ConfigureAwait(false);
            return new(true, Id(recoveryChecks[^1], "checkId"), null);
        }
        if (!applied) Require(!restored && recovery == "not_attempted", "未写入记录的恢复结论矛盾。");
        else
        {
            if (!(recovery == "observed_original" && restored || recovery == "observed_original_without_restore" && !restored))
                return new(false, null, "写后恢复尚未观察到原值。");
            var observations = result.GetProperty("observations");
            Require(observations.ValueKind == JsonValueKind.Object, "缺少观察原件。");
            Require(observations.EnumerateObject().Select(item => item.Name).ToHashSet(StringComparer.Ordinal).SetEquals(
                stages.Keys.Where(name => name is "Baseline" or "Applied" or "BeforeRestore" or "Restored" || name.StartsWith("Wait", StringComparison.Ordinal))), "阶段观察未完整纳入收尾记录。");
            JsonElement baseline = observations.GetProperty("Baseline");
            JsonElement? baseProfile = null;
            string? mainHash = null;
            foreach (var observation in observations.EnumerateObject().OrderBy(item => item.Name == "Baseline" ? 0 : 1))
            {
                Require(stages.TryGetValue(observation.Name, out var stage) && JsonElement.DeepEquals(stage.Value, observation.Value), "观察汇总与阶段原件不一致。");
                bool serviceOnly = observation.Value.TryGetProperty("serviceOnly", out var only) && only.GetBoolean();
                if (serviceOnly)
                {
                    Require(observation.Name.StartsWith("Wait", StringComparison.Ordinal), "恢复阶段不能使用仅服务观察。");
                    ValidateStates(observation.Value, baseline, null, control.ApplyPl1);
                    continue;
                }
                int power = observation.Name is "Baseline" or "Restored" || observation.Name == "BeforeRestore" && !restored ? 80 : control.ApplyPl1;
                var profile = await CheckObservation(directory, observation.Value, baseline, power, token).ConfigureAwait(false);
                if (observation.Name == "Baseline") { baseProfile = profile; mainHash = Text(observation.Value.GetProperty("snapshot"), "mainOptionSha256"); }
                else
                {
                    Require(baseProfile is not null && Text(observation.Value.GetProperty("snapshot"), "mainOptionSha256") == mainHash, "MainOption与原基线不同。");
                    var normalized = JsonNode.Parse(profile.GetRawText())!;
                    normalized["CPU"]!["PL1"] = 80;
                    Require(JsonElement.DeepEquals(baseProfile!.Value, JsonSerializer.SerializeToElement(normalized)), "完整档案的非PL1字段变化。");
                }
            }
            Require(observations.TryGetProperty("BeforeRestore", out _) && (!restored || observations.TryGetProperty("Restored", out _)), "缺少恢复观察原件。");
        }
        return new(true, null, null);
    }

    private static async Task<JsonElement> CheckObservation(string directory, JsonElement value, JsonElement baseline, int power, CancellationToken token)
    {
        Require(!value.TryGetProperty("serviceOnly", out var serviceOnly) || !serviceOnly.GetBoolean(), "完整观察不能使用仅服务缓存记录。");
        Require(Flag(value, "valid"), "观察未确认。");
        ValidateStates(value, baseline, power, power);
        var firmware = value.GetProperty("firmware");
        Require(firmware.ValueKind == JsonValueKind.Array && firmware.GetArrayLength() == 3
            && firmware[0].GetInt32() == power && firmware[1].GetInt32() == 80 && firmware[2].GetInt32() == 165, "固件原件不匹配。");
        var snapshot = value.GetProperty("snapshot");
        string profilePath = Within(directory, Text(snapshot, "profileFile"));
        string mainPath = Within(directory, Text(snapshot, "mainOptionFile"));
        await CheckHash(profilePath, Text(snapshot, "profileSha256"), token).ConfigureAwait(false);
        await CheckHash(mainPath, Text(snapshot, "mainOptionSha256"), token).ConfigureAwait(false);
        var profile = await Read(profilePath, token).ConfigureAwait(false);
        var cpu = profile.GetProperty("CPU");
        Require(Text(profile, "Name") == Text(snapshot, "name") && Text(profile, "Name") == "Mode1_Profile1"
            && Flag(profile, "Activated") == Flag(snapshot, "activated"), "档案身份原件不匹配。");
        foreach (var (key, projected) in new[] { ("PL1", "pl1"), ("PL2", "pl2"), ("PL4", "pl4"), ("AmdSPL", "amdSpl"), ("AmdSPPT", "amdSppt") })
            Require(Number(cpu, key) == Number(snapshot, projected) && Number(cpu, key) == Number(value.GetProperty("before"), "CPU_" + key), "档案原件与服务、快照值不一致。");
        return profile;
    }

    private static void ValidateStates(JsonElement value, JsonElement baseline, int? power, int appliedPower)
    {
        string identity = Text(baseline, "identity");
        Require(Flag(value, "valid") && Text(value, "identity") == identity, "服务身份变化或观察无效。");
        if (power is not null)
            Require(Text(value, "identityBefore") == identity && Text(value, "identityAfter") == identity, "服务身份变化。");
        var states = value.GetProperty("observedStates");
        Require(states.ValueKind == JsonValueKind.Array && states.GetArrayLength() > 0, "缺少服务观察。");
        var origin = baseline.GetProperty("before");
        Require(Number(origin, "OperatingMode") == 1 && Number(origin, "GamingProfileIndex") == 0
            && Text(origin, "ProfileName") == "Mode1_Profile1" && Number(origin, "CPU_PL1") == 80
            && Number(origin, "CPU_PL2") == 80 && Number(origin, "CPU_PL4") == 165, "原基线无效。");
        var allStates = states.EnumerateArray().AsEnumerable();
        if (power is not null) allStates = allStates.Concat(new[] { value.GetProperty("before"), value.GetProperty("after") });
        foreach (var state in allStates)
        {
            foreach (var field in origin.EnumerateObject())
                if (field.Name != "CPU_PL1") Require(JsonElement.DeepEquals(field.Value, state.GetProperty(field.Name)), "已观察服务字段冲突。");
            if (power is null) Require(Number(state, "CPU_PL1") == appliedPower, "服务功耗原件不匹配。");
        }
        if (power is not null)
            Require(Number(value.GetProperty("before"), "CPU_PL1") == power && Number(value.GetProperty("after"), "CPU_PL1") == power, "服务功耗原件不匹配。");
    }

    private static async Task<CpuEvidence> CheckCpu(string root, string directory, Guid id, string packagePath, JsonElement result,
        Dictionary<string, (string Path, JsonElement Value)> stages, GcuMonsterProbeKind? probeKind, GcuFullCpuIdentity? full, CancellationToken token)
    {
        bool probe = probeKind.HasValue;
        int cpuVersion = full is not null ? 3 : probe ? 2 : 1;
        string? kind = probe ? GcuMonsterProbeManifest.Identity(probeKind!.Value).Kind : null;
        var summary = await Read(Within(directory, "cpu-diagnostic.json"), token).ConfigureAwait(false);
        Require(Number(summary, "schemaVersion") == cpuVersion && Text(summary, "kind") == "gcu_cpu_diagnostic"
            && Id(summary, "runId") == id && Text(summary, "inputKind") == "field_diagnostic" && !Flag(summary, "formalEligible"), "CPU总结版本或来源无效。");
        await CheckHash(packagePath, Text(summary, "packageSha256"), token).ConfigureAwait(false);
        if (full is not null) Require(Text(summary, "measurementKind") == full.KindName, "完整CPU总结类型不符。");
        foreach (string name in new[] { "status", "recovery", "closed", "evidenceComplete" })
            Require(JsonElement.DeepEquals(summary.GetProperty(name), result.GetProperty(name)), "CPU总结与控制终态不一致。");
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in summary.GetProperty("files").EnumerateArray())
        {
            string path = Within(directory, Within(root, Text(item, "path")));
            Require(!SamePath(path, Within(directory, "cpu-diagnostic.json")) && listed.Add(path), "CPU证据清单重复或引用自身。");
            await CheckHash(path, Text(item, "sha256"), token).ConfigureAwait(false);
        }
        var actual = Directory.EnumerateFiles(directory).Where(path => Path.GetFileName(path) != "cpu-diagnostic.json"
            && (Path.GetExtension(path) is ".json" or ".bin" || Path.GetFileName(path) == "started.once"));
        Require(listed.SetEquals(actual), "CPU证据清单缺件或多件。");
        bool hasWork = result.TryGetProperty("work", out var work) && work.ValueKind != JsonValueKind.Null;
        bool started = hasWork && Flag(work, "started");
        bool measured = hasWork && Flag(work, "measurementCompleted");
        bool cleaned = hasWork && Flag(work, "cleanupConfirmed");
        if (probe) Require(Text(summary, "diagnosticKind") == kind && !measured && !Flag(summary, "measurementCompleted"), "短诊断类型不符或声明CPU完整成绩。");
        Require(Flag(summary, "measurementCompleted") == measured && Flag(summary, "cleanupConfirmed") == cleaned, "CPU工作终态与总结不一致。");
        if (hasWork) { Flag(work, "settled"); Flag(work, "cancelled"); Strings(work, "errors"); }
        string requestPath = Within(directory, "cpu-request.json"), workerPath = Within(directory, "cpu-worker-result.json");
        string startedPath = Within(directory, "cpu-worker-started.once");
        if (!started)
        {
            if (probe) Require(!Flag(summary, "diagnosticUsable") && summary.GetProperty("stopReason").ValueKind == JsonValueKind.Null, "未启动诊断不能提供采集结论。");
            Require(!measured && !Exists(workerPath) && !Exists(startedPath)
                && (!hasWork || work.GetProperty("workerResult").ValueKind == JsonValueKind.Null), "未启动CPU却含启动标记或工作结果。");
            Require(!hasWork || Flag(work, "settled"), "CPU启动结论尚未明确。");
            Require(Text(result, "status") != "diagnostic_completed", "未启动CPU不能标完整诊断成功。");
        }
        else Require(Flag(work, "settled") && cleaned, "已启动CPU的退出或清理尚未确认。");
        if (probe && started) Require(Flag(work, "diagnosticUsable") == Flag(summary, "diagnosticUsable")
            && JsonElement.DeepEquals(work.GetProperty("stopReason"), summary.GetProperty("stopReason")), "短诊断工作与总结不符。");
        if (!Exists(requestPath))
        {
            Require(!started && summary.GetProperty("captureId").ValueKind == JsonValueKind.Null, "缺少本轮CPU请求。");
            return new(summary, work, null, default, default, null);
        }
        var request = await Read(requestPath, token).ConfigureAwait(false);
        Guid capture = Id(request, "captureId");
        Require(Number(request, "schemaVersion") == cpuVersion && Id(request, "runId") == id && capture != id
            && Id(summary, "captureId") == capture && Text(request, "inputKind") == "field_diagnostic" && Number(request, "parentPid") > 0, "CPU请求编号或来源不一致。");
        if (probe) Require(Text(request, "diagnosticKind") == kind, "短诊断请求类型不符。");
        if (full is not null) Require(Text(request, "measurementKind") == full.KindName, "完整CPU请求类型不符。");
        await CheckHash(packagePath, Text(request, "packageSha256"), token).ConfigureAwait(false);
        Require(stages.TryGetValue("Applied", out var applied) && SamePath(Within(root, Text(request, "appliedPath")), applied.Path), "CPU请求未绑定本轮Applied。");
        await CheckHash(applied.Path, Text(request, "appliedSha256"), token).ConfigureAwait(false);
        if (!started) return new(summary, work, capture, default, default, null);
        var claim = await Read(startedPath, token).ConfigureAwait(false);
        Require(Number(claim, "schemaVersion") == 1 && Id(claim, "runId") == id && Id(claim, "captureId") == capture, "CPU启动标记与本轮不一致。");
        await CheckHash(requestPath, Text(claim, "requestSha256"), token).ConfigureAwait(false);
        var reference = work.GetProperty("workerResult");
        Require(SamePath(Within(root, Text(reference, "path")), workerPath), "CPU结果引用不属于本轮。");
        await CheckHash(workerPath, Text(reference, "sha256"), token).ConfigureAwait(false);
        var worker = await Read(workerPath, token).ConfigureAwait(false);
        Require(Number(worker, "schemaVersion") == cpuVersion && Id(worker, "runId") == id && Id(worker, "captureId") == capture
            && Text(worker, "inputKind") == "field_diagnostic" && Text(worker, "packageSha256") == Text(request, "packageSha256"), "CPU工作结果编号或来源不一致。");
        await CheckHash(requestPath, Text(worker, "requestSha256"), token).ConfigureAwait(false);
        if (full is not null) Require(Text(worker, "measurementKind") == full.KindName, "完整CPU结果类型不符。");
        Require(Flag(worker, "cleanupConfirmed") && Strings(worker, "cleanupErrors").Length == 0, "CPU工作结果未证明清理完成。");
        Strings(worker, "errors");
        if (probe)
            Require(Text(worker, "diagnosticKind") == kind && !Flag(worker, "measurementCompleted")
                && Flag(worker, "diagnosticUsable") == Flag(summary, "diagnosticUsable")
                && JsonElement.DeepEquals(worker.GetProperty("stopReason"), summary.GetProperty("stopReason")), "短诊断结论与总结不符。");
        Require(!measured || Flag(worker, "measurementCompleted") && !Flag(worker, "cancelled"), "CPU测量完成结论矛盾。");
        Require(!Flag(worker, "cancelled") || Flag(work, "cancelled"), "CPU取消结论矛盾。");
        var manifest = worker.GetProperty("manifestPath");
        if (manifest.ValueKind == JsonValueKind.Null) Require(!Flag(worker, "measurementCompleted") && (!probe || !Flag(worker, "diagnosticUsable")
            && worker.GetProperty("stopReason").ValueKind == JsonValueKind.Null), "CPU完成却缺少采集清单。");
        else
        {
            string expected = Within(root, $".tools/blender/results/blender-cpu-stage-{capture:N}/blender-open-data-manifest.json");
            Require(SamePath(Within(root, manifest.GetString()!), expected), "采集清单不属于本轮CaptureId。");
            await CheckHash(expected, Text(worker, "manifestSha256"), token).ConfigureAwait(false);
            var manifestDocument = await Read(expected, token).ConfigureAwait(false);
            var trace = manifestDocument.GetProperty("captureTrace");
            Require(Id(trace, "captureId") == capture, "trace采集编号不一致。");
            var stage = trace.GetProperty("stageContext");
            var source = stage.GetProperty("diagnosticSource");
            Require(Id(stage, "runId") == id && !Flag(stage, "controlVerified")
                && (!stage.TryGetProperty("settingsEvidence", out var settings) || settings.ValueKind == JsonValueKind.Null)
                && Id(source, "runId") == id && Text(source, "kind") == "gcu_service_diagnostic"
                && SamePath(Within(root, Text(source, "evidenceRelativePath")), applied.Path)
                && Text(source, "evidenceSha256") == Text(request, "appliedSha256"), "trace后台来源未绑定本轮Applied。");
            CheckCleanup(trace);
            if (probe)
            {
                var diagnostic = GcuMonsterProbeManifest.Read(manifestDocument, probeKind!.Value);
                Require(diagnostic.Usable == Flag(worker, "diagnosticUsable") && diagnostic.StopReason == worker.GetProperty("stopReason").GetString(), "短诊断清单与结果不符。");
            }
            if (full is not null) _ = CpuStageManifestReader.ReadFull(manifestDocument, expected, full.Kind);
            return new(summary, work, capture, worker, manifestDocument, expected);
        }
        return new(summary, work, capture, worker, default, null);
    }

    public static async Task<GcuCpuReadResult> ReadCpuAsync(string workspaceRoot, Guid runId, string packageSha256, CancellationToken token)
        => (await ReadCpuCoreAsync(workspaceRoot, runId, packageSha256, null, token).ConfigureAwait(false)).Cpu;

    private static async Task<(GcuCpuReadResult Cpu, string Fingerprint, GcuFullCpuRunFacts? Facts)> ReadCpuCoreAsync(string workspaceRoot, Guid runId,
        string packageSha256, GcuFullCpuIdentity? full, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            string root = CpuGpuHistoryReader.CheckPath(workspaceRoot);
            Require(runId != Guid.Empty, "运行编号不能为空。");
            string packageDirectory = Within(root, $".tools/gcu-pl1-control/packages/{runId:N}");
            string packagePath = Within(packageDirectory, "package.json");
            await CheckHash(packagePath, packageSha256, token).ConfigureAwait(false);
            var package = await Read(packagePath, token).ConfigureAwait(false);
            int version = Number(package, "schemaVersion");
            var control = CheckPackage(package, runId, version);
            Require(full is null ? version == 2 : version == 4 && control.Full == full, "CPU读取入口与包类型不符。");
            string fingerprint = "";
            if (full is not null)
            {
                var inputs = new List<string[]>();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var file in package.GetProperty("files").EnumerateArray())
                {
                    string path = Text(file, "path").Replace('\\', '/'), hash = Text(file, "sha256");
                    Require(!Path.IsPathRooted(path) && !path.Contains(':') && !path.Split('/').Any(p => p is "" or "." or "..")
                        && seen.Add(path) && hash.Length == 64 && hash.All(Uri.IsHexDigit), "完整CPU输入清单无效。");
                    inputs.Add([path, hash.ToUpperInvariant()]);
                }
                Require(inputs.Count > 0, "完整CPU输入清单为空。");
                var runtime = package.GetProperty("runtime");
                string[] keys = ["framework", "powershellVersion", "processArchitecture"];
                Require(runtime.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).SequenceEqual(keys), "完整CPU运行时字段无效。");
                var values = keys.Select(k => new[] { k, Text(runtime, k) }).ToArray();
                fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { inputs, runtime = values })));
            }
            string marker = Within(packageDirectory, "launch.once");
            Require(DateTimeOffset.TryParse(await File.ReadAllTextAsync(marker, token).ConfigureAwait(false), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var launchClaimedUtc), "包启动标记无效。");
            string launchPath = Within(packageDirectory, "launch-completion.json");
            var launch = await Read(launchPath, token).ConfigureAwait(false);
            string directory = Within(root, $".tools/gcu-pl1-control/results/{runId:N}");
            Require(Id(launch, "packageId") == runId && SamePath(Within(root, Text(launch, "runPath")), directory), "包与运行目录不一致。");
            var run = await CheckRun(root, directory, runId, control, packagePath, Text(launch, "status"), token).ConfigureAwait(false);
            var originalSafety = await CheckRecovery(root, directory, runId, packagePath, run, control, [], token).ConfigureAwait(false);
            var result = run.Result;
            var cpu = run.Cpu!;
            bool hasWork = cpu.Work.ValueKind == JsonValueKind.Object;
            bool started = hasWork && Flag(cpu.Work, "started");
            bool cancelled = (result.TryGetProperty("cancelled", out var stopped) && stopped.GetBoolean()) || hasWork && Flag(cpu.Work, "cancelled");
            bool? cleaned = hasWork ? Flag(cpu.Work, "cleanupConfirmed") : null;
            GcuSessionError? sessionError = null;
            if (result.TryGetProperty("sessionError", out var session) && session.ValueKind != JsonValueKind.Null)
            {
                string stage = Text(session, "stage"), category = Text(session, "category"), exception = Text(session, "exceptionType");
                string? script = session.GetProperty("scriptFile").GetString();
                int? line = session.GetProperty("lineNumber").ValueKind == JsonValueKind.Null ? null : Number(session, "lineNumber");
                Require(new[] { stage, category, exception }.All(s => s.Length <= 200 && s.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.' or '-' or '+'))
                    && (script is null || script.Length <= 200 && script == Path.GetFileName(script) && !script.Contains(':') && !script.Contains('/') && !script.Contains('\\'))
                    && (line is null || line > 0), "安全错误字段无效。");
                sessionError = new(stage, category, exception, script, line);
            }
            GamePl1Measurement? measurement = null;
            bool manifestComplete = false;
            string? stageError = null;
            if (cpu.ManifestPath is { } manifestPath)
            {
                try
                {
                    var read = full is null ? CpuStageManifestReader.Read(cpu.Manifest, manifestPath)
                        : CpuStageManifestReader.ReadFull(cpu.Manifest, manifestPath, full.Kind);
                    measurement = read.Measurement;
                    manifestComplete = read.Complete && read.Mode == OperatingMode.Gaming && read.RequestedPowerLimitW == (full?.Power ?? 75)
                        && read.CaptureId == cpu.CaptureId && CpuGpuMeasurement.MeasurementFailure(measurement) is null;
                    if (!manifestComplete) measurement = measurement with { MeanSamplesPerMinute = null };
                }
                catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or ArgumentException or OverflowException)
                { stageError = "CPU采集清单的成绩读取未通过。"; }
            }
            bool complete = Text(result, "status") == "diagnostic_completed" && Text(result, "recovery") == "observed_original"
                && originalSafety.Safe && started && cleaned == true && Flag(cpu.Work, "settled") && Flag(cpu.Work, "measurementCompleted")
                && !cancelled && Strings(result, "errors").Length == 0 && Strings(cpu.Work, "errors").Length == 0
                && cpu.Worker.ValueKind == JsonValueKind.Object && Flag(cpu.Worker, "measurementCompleted")
                && !Flag(cpu.Worker, "cancelled") && Strings(cpu.Worker, "errors").Length == 0 && sessionError is null && manifestComplete;
            if (!complete) stageError ??= "后台CPU阶段未完整成功，原始记录已保留。";
            var paths = cpu.Summary.GetProperty("files").EnumerateArray().Select(f => Within(root, Text(f, "path")))
                .Concat(new[] { packagePath, marker, launchPath, Within(directory, "cpu-diagnostic.json") }).ToList();
            if (cpu.ManifestPath is not null) paths.Add(cpu.ManifestPath);
            string workerStarted = Within(directory, "cpu-worker-started.once");
            if (Exists(workerStarted)) paths.Add(workerStarted);
            var references = new List<GcuFileReference>();
            foreach (string path in paths.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => Path.GetRelativePath(root, p), StringComparer.Ordinal))
                references.Add(new(Path.GetRelativePath(root, path).Replace('\\', '/'),
                    Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path, token).ConfigureAwait(false)))));
            var stageResult = new GcuCpuStageResult(runId, packageSha256, cpu.CaptureId, "verified", Text(result, "status"),
                Text(result, "recovery"), cleaned, cancelled, measurement, references, sessionError, stageError);
            RecoveryEvidence safety;
            try
            {
                var recoveries = await ReadRecoveryPackages(root, token).ConfigureAwait(false);
                safety = recoveries.TryGetValue(runId, out var checks)
                    ? await CheckRecovery(root, directory, runId, packagePath, run, control, checks, token).ConfigureAwait(false) : originalSafety;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
                or KeyNotFoundException or FormatException or ArgumentException or OverflowException)
            { safety = new(false, null, "独立恢复原件未通过核验。"); }
            bool noPowerWrite = !Flag(result, "applyAttempted");
            string? baselineReason = null;
            if (Text(result, "status") == "rejected" && noPowerWrite && !started
                && run.Stages.TryGetValue("Baseline", out var baseline) && baseline.Value.ValueKind == JsonValueKind.Object
                && baseline.Value.TryGetProperty("valid", out var valid) && valid.ValueKind == JsonValueKind.False)
            {
                baselineReason = "CPU基线条件未通过，未启动测量。";
                if (baseline.Value.TryGetProperty("before", out var before) && before.ValueKind == JsonValueKind.Object
                    && baseline.Value.TryGetProperty("after", out var after) && after.ValueKind == JsonValueKind.Object
                    && before.TryGetProperty("OperatingMode", out var first) && first.ValueKind == JsonValueKind.Number && first.TryGetInt32(out int mode)
                    && after.TryGetProperty("OperatingMode", out var last) && last.ValueKind == JsonValueKind.Number && last.TryGetInt32(out int afterMode)
                    && mode == afterMode && mode != (int)OperatingMode.Gaming)
                {
                    string name = mode switch { (int)OperatingMode.Office => "办公模式", (int)OperatingMode.Turbo => "狂飙模式", _ => $"未知模式（编号{mode}）" };
                    baselineReason = $"CPU基线条件未通过：当次服务报告{name}，本次要求游戏模式 Profile-1。程序内的“游戏”只切换查看页。";
                }
            }
            return (new(stageResult, new(complete, safety.Safe, safety.CheckId, safety.Reason ?? baselineReason ?? stageError)
                { NoPowerWriteAttempted = noPowerWrite, BaselineRejectionReason = baselineReason }), fingerprint,
                full is null ? null : FullCpuFacts(cpu.Manifest, launchClaimedUtc, run.FinishedUtc));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
            or KeyNotFoundException or FormatException or ArgumentException or OverflowException)
        {
            token.ThrowIfCancellationRequested();
            return (GcuCpuReadResult.Unverified(runId, packageSha256), "", null);
        }
    }

    private static void CheckCleanup(JsonElement trace)
    {
        var facts = trace.GetProperty("cleanup");
        Require(Flag(facts, "captureReturned") && (!Flag(facts, "nativeLibraryLoadAttempted") || Flag(facts, "nativeLibraryReleased"))
            && (!Flag(facts, "emiOpenAttempted") || Flag(facts, "emiClosed")) && trace.GetProperty("emiCloseError").ValueKind == JsonValueKind.Null, "trace采集或资源清理不明。");
        var temperature = trace.GetProperty("temperatureClose");
        Require(!Flag(facts, "temperatureOpenAttempted") || temperature.ValueKind == JsonValueKind.Object && Flag(temperature, "ok"), "trace温度读取器关闭未确认。");
        Require(temperature.ValueKind == JsonValueKind.Null || Flag(temperature, "ok"), "trace温度读取器关闭失败。");
        if (trace.GetProperty("temperatureOpen") is { ValueKind: JsonValueKind.Object } opened
            && opened.TryGetProperty("cleanup", out var openCleanup) && openCleanup.ValueKind != JsonValueKind.Null)
            Require(Flag(openCleanup, "ok"), "trace温度初始化清理失败。");
        JsonElement counterClose = default;
        if (trace.TryGetProperty("renderTelemetry", out var telemetry) && telemetry.ValueKind == JsonValueKind.Object
            && telemetry.TryGetProperty("counters", out var counters) && counters.ValueKind == JsonValueKind.Object)
            counters.TryGetProperty("closeResult", out counterClose);
        Require(!Flag(facts, "countersOpenAttempted") || counterClose.ValueKind == JsonValueKind.Object && Flag(counterClose, "ok"), "trace计数器关闭未确认。");
        Require(counterClose.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null || Flag(counterClose, "ok"), "trace计数器关闭失败。");
        foreach (string collection in new[] { "preparation", "suites" })
        foreach (var session in trace.GetProperty(collection).EnumerateArray())
        {
            if (collection == "suites")
                Require(Flag(session, "workerJoined") && (!Flag(session, "renderPipeStartAttempted") || Flag(session, "renderPipeClosed")), "trace采集线程或渲染管道清理不明。");
            var cleanup = session.GetProperty("cleanup");
            if (!Flag(cleanup, "startAttempted")) continue;
            Require(Flag(cleanup, "startReturned") && Flag(cleanup, "completionObserved") && Number(session, "activeProcessCount") == 0
                && (!Flag(cleanup, "terminationAttempted") || Flag(cleanup, "terminationSucceeded")) && Flag(cleanup, "sessionDisposed"), "trace负载进程清理不明。");
        }
    }

    private static async Task<JsonElement> Read(string path, CancellationToken token)
    {
        using var document = JsonDocument.Parse(await File.ReadAllBytesAsync(path, token).ConfigureAwait(false), new JsonDocumentOptions { AllowDuplicateProperties = false });
        return document.RootElement.Clone();
    }
    private static async Task CheckHash(string path, string expected, CancellationToken token) =>
        Require(expected.Length == 64 && Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path, token).ConfigureAwait(false))) == expected, "原件SHA-256不一致：" + path);
    private static bool SamePath(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    private static string Within(string root, string path)
    {
        string full = CpuGpuHistoryReader.CheckPath(Path.GetFullPath(Path.Combine(root, path)));
        Require(full.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "原件路径越出关联目录。");
        return full;
    }
    private static bool Exists(string path)
    {
        try { Require(!File.GetAttributes(path).HasFlag(FileAttributes.Directory), "原件位置不是文件。"); return true; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }
    private static IEnumerable<string> Directories(string path)
    {
        FileAttributes attributes;
        try { attributes = File.GetAttributes(path); }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
        Require(attributes.HasFlag(FileAttributes.Directory), "历史位置不是目录。");
        return Directory.EnumerateFileSystemEntries(path).Select(child =>
        {
            child = Within(path, child);
            Require(File.GetAttributes(child).HasFlag(FileAttributes.Directory), "历史根目录含未知文件。");
            return child;
        });
    }
    private static string Text(JsonElement value, string name)
    {
        string? text = value.GetProperty(name).GetString();
        Require(!string.IsNullOrWhiteSpace(text), "缺少字段：" + name);
        return text!;
    }
    private static bool Flag(JsonElement value, string name) => value.GetProperty(name).GetBoolean();
    private static int Number(JsonElement value, string name) => value.GetProperty(name).GetInt32();
    private static Guid Id(JsonElement value, string name)
    {
        Require(Guid.TryParseExact(Text(value, name), "D", out Guid id) && id != Guid.Empty, "编号无效：" + name);
        return id;
    }
    private static string[] Strings(JsonElement value, string name) => value.GetProperty(name).EnumerateArray().Select(item => item.GetString() ?? throw new JsonException("错误列表不能含null。")).ToArray();
    private static void Require(bool condition, string message) { if (!condition) throw new JsonException(message); }
}
