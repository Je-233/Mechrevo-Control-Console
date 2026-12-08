using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace PerformanceTuner.Core;

public static partial class GcuDiagnosticHistory
{
    private static async Task<Dictionary<Guid, List<JsonElement>>> ReadRecoveryPackages(string root, CancellationToken token)
    {
        var byRun = new Dictionary<Guid, List<JsonElement>>();
        var launched = new HashSet<Guid>();
        foreach (string directory in Directories(Within(root, ".tools/gcu-pl1-control/recovery-packages")))
        {
            token.ThrowIfCancellationRequested();
            Require(Guid.TryParseExact(Path.GetFileName(directory), "N", out Guid checkId) && checkId != Guid.Empty, "独立恢复包目录编号无效。");
            var package = await Read(Within(directory, "package.json"), token).ConfigureAwait(false);
            Guid runId = Id(package, "sourceRunId");
            Require(Number(package, "schemaVersion") is 1 or 2 && Text(package, "kind") == "independent_recovery"
                && Id(package, "checkId") == checkId && checkId != runId
                && Text(package, "status") == "prepared" && !Flag(package, "executed"), "独立恢复包版本或编号无效。");
            string marker = Within(directory, "launch.once");
            if (!Exists(marker))
            {
                Require(!Exists(Within(directory, "launch-completion.json")), "独立恢复包缺少启动标记。");
                continue;
            }
            Require(DateTimeOffset.TryParse(await File.ReadAllTextAsync(marker, token).ConfigureAwait(false), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out _), "独立恢复启动标记无效。");
            launched.Add(checkId);
            if (!byRun.TryGetValue(runId, out var checks)) byRun.Add(runId, checks = []);
            checks.Add(package);
        }
        foreach (string directory in Directories(Within(root, ".tools/gcu-pl1-control/recovery-checks")))
            Require(Guid.TryParseExact(Path.GetFileName(directory), "N", out Guid id) && launched.Contains(id), "独立恢复原件缺少对应已启动包。");
        return byRun;
    }

    private static async Task CheckIndependentRecovery(string root, string oldDirectory, Guid runId, string oldPackagePath,
        JsonElement oldResult, Dictionary<string, (string Path, JsonElement Value)> oldStages, JsonElement package, int appliedPower, CancellationToken token)
    {
        Guid checkId = Id(package, "checkId");
        string directory = Within(root, $".tools/gcu-pl1-control/recovery-checks/{checkId:N}");
        string packageDirectory = Within(root, $".tools/gcu-pl1-control/recovery-packages/{checkId:N}");
        int version = Number(package, "schemaVersion");
        Require(package.TryGetProperty("appliedPl1", out var packagePower) ? packagePower.GetInt32() == appliedPower : version == 1 && appliedPower == 75,
            "独立恢复包未绑定原运行功耗。");
        var scope = package.GetProperty("scope");
        Require(Number(scope, "operatingMode") == 1 && Number(scope, "profileIndex") == 0 && Text(scope, "profileName") == "Mode1_Profile1"
            && Number(scope, "applyRequests") == 0 && Number(scope, "restorePl1") == 80 && Number(scope, "maxRestoreRequests") == 1
            && Number(scope, "maxGetStatus") == 4 && Number(scope, "maxObservationGroups") == 2 && Number(scope, "waitSeconds") == 0
            && !Flag(scope, "load") && !Flag(scope, "openOfficialUi") && !Flag(scope, "reconnect")
            && !Flag(scope, "atomicOwnership") && !Flag(scope, "formalEligible") && !Flag(scope, "unlocksHistory"), "独立恢复包范围无效。");
        var launch = await Read(Within(packageDirectory, "launch-completion.json"), token).ConfigureAwait(false);
        Require(Id(launch, "checkId") == checkId && Id(launch, "sourceRunId") == runId && Text(launch, "status") == "diagnostic_completed"
            && launch.GetProperty("error").ValueKind == JsonValueKind.Null && SamePath(Within(root, Text(launch, "path")), directory), "独立恢复启动结果未成功或关联错误。");
        Require((await File.ReadAllTextAsync(Within(directory, "started.once"), token).ConfigureAwait(false)).Trim() == checkId.ToString("D"), "独立恢复启动编号不一致。");
        Require(!Exists(Within(directory, "cancel.request")), "独立恢复存在取消标记。");

        var source = await Read(Within(directory, "source.json"), token).ConfigureAwait(false);
        Require(Id(source, "checkId") == checkId && Id(source, "sourceRunId") == runId, "独立恢复来源编号不一致。");
        int sourceVersion = source.TryGetProperty("schemaVersion", out var schema) ? schema.GetInt32() : 1;
        Require(sourceVersion is 1 or 2
            && (source.TryGetProperty("appliedPl1", out var sourcePower) ? sourcePower.GetInt32() == appliedPower : sourceVersion == 1 && appliedPower == 75)
            && (!source.TryGetProperty("baselinePl1", out var baselinePower) || baselinePower.GetInt32() == 80),
            "独立恢复来源版本或功耗不匹配。");
        var expected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sourceDirectories = new List<string> { oldDirectory };
        string oldPackageDirectory = Path.GetDirectoryName(oldPackagePath)!;
        foreach (string name in new[] { "package.json", "launch.once", "launch-completion.json" }) expected.Add(Within(oldPackageDirectory, name));
        string requestPath = Within(oldDirectory, "cpu-request.json");
        if (Exists(requestPath))
        {
            var request = await Read(requestPath, token).ConfigureAwait(false);
            sourceDirectories.Add(Within(root, $".tools/blender/results/blender-cpu-stage-{Id(request, "captureId"):N}"));
        }
        foreach (string sourceDirectory in sourceDirectories)
        {
            var pending = new Queue<string>();
            pending.Enqueue(sourceDirectory);
            while (pending.TryDequeue(out string? parent))
                foreach (string entry in Directory.EnumerateFileSystemEntries(parent))
                {
                    string path = Within(sourceDirectory, entry);
                    if (File.GetAttributes(path).HasFlag(FileAttributes.Directory)) pending.Enqueue(path);
                    else expected.Add(path);
                }
        }
        var packageFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in package.GetProperty("files").EnumerateArray())
            Require(packageFiles.TryAdd(Within(root, Text(item, "path")), Text(item, "sha256")), "独立恢复包文件清单重复。");
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in source.GetProperty("files").EnumerateArray())
        {
            string path = Within(root, Text(item, "path")), hash = Text(item, "sha256");
            Require(expected.Contains(path) && listed.Add(path) && packageFiles.TryGetValue(path, out string? bound) && bound == hash,
                "独立恢复来源未完整绑定原运行及准备包。");
            await CheckHash(path, hash, token).ConfigureAwait(false);
        }
        Require(listed.SetEquals(expected), "独立恢复来源清单缺件。");

        var oldObservations = oldResult.GetProperty("observations");
        var observationStages = oldStages.Keys.Where(name => name is not ("BeforeApply" or "Protocol" or "Finished")).ToArray();
        Require(observationStages.All(name => Regex.IsMatch(name,
            @"\A(?:Baseline|Applied|BeforeRestore|Wait[0-9]+|(?:Apply|Restore)(?:Identity|Pending[0-9]+))\z", RegexOptions.CultureInvariant)),
            "独立恢复原失败阶段无效。");
        Require(oldObservations.EnumerateObject().Select(item => item.Name).ToHashSet(StringComparer.Ordinal)
            .SetEquals(observationStages),
            "独立恢复原失败观察范围不符。");
        foreach (var observation in oldObservations.EnumerateObject())
            Require(oldStages.TryGetValue(observation.Name, out var stage) && JsonElement.DeepEquals(stage.Value, observation.Value), "原失败观察汇总与阶段不一致。");
        var baseline = oldObservations.GetProperty("Baseline");
        var applied = oldObservations.GetProperty("Applied");
        Require(Text(package, "sourceIdentity") == Text(baseline, "identity"), "独立恢复未绑定原服务身份。");
        var baseProfile = await CheckObservation(oldDirectory, baseline, baseline, 80, token).ConfigureAwait(false);
        var appliedProfile = await CheckObservation(oldDirectory, applied, baseline, appliedPower, token).ConfigureAwait(false);
        foreach (var observation in new[] { baseline, applied })
            foreach (var state in observation.GetProperty("observedStates").EnumerateArray())
                Require(Number(state, "CPU_PL1") == Number(observation.GetProperty("before"), "CPU_PL1"), "原完整观察含额外功耗冲突。");
        var normalized = JsonNode.Parse(appliedProfile.GetRawText())!;
        normalized["CPU"]!["PL1"] = 80;
        Require(JsonElement.DeepEquals(baseProfile, JsonSerializer.SerializeToElement(normalized))
            && Text(applied.GetProperty("snapshot"), "mainOptionSha256") == Text(baseline.GetProperty("snapshot"), "mainOptionSha256"), "原Applied存在非PL1档案变化。");
        foreach (var observation in oldObservations.EnumerateObject().Where(item => item.Name != "Baseline" && item.Name != "Applied"))
        {
            // 辅助失败观察保留原事实；已保存的快照仍须由原字节证明。
            if (!observation.Value.TryGetProperty("snapshot", out var snapshot) || snapshot.ValueKind == JsonValueKind.Null) continue;
            foreach (string part in new[] { "profile", "mainOption" })
                await CheckHash(Within(oldDirectory, Text(snapshot, part + "File")), Text(snapshot, part + "Sha256"), token).ConfigureAwait(false);
        }

        var completion = await Read(Within(directory, "completion.json"), token).ConfigureAwait(false);
        Require(Id(completion, "checkId") == checkId && Id(completion, "sourceRunId") == runId && Text(completion, "stage") == "Finished", "独立恢复收尾编号不一致。");
        var result = completion.GetProperty("value");
        bool restored = Flag(result, "restoreAttempted");
        Require(Text(result, "inputKind") == "field_diagnostic" && Text(result, "status") == "diagnostic_completed"
            && Text(result, "recovery") == (!restored && version == 2 ? "observed_original_without_restore" : "observed_original") && !Flag(result, "cancelled")
            && Flag(result, "closed") && Flag(result, "evidenceComplete") && result.GetProperty("errors").GetArrayLength() == 0, "独立恢复收尾未成功或清理不完整。");
        foreach (string name in new[] { "hardwareVerified", "recoveryConfirmed", "FormalEligible", "ConcurrencyVerified", "requestCorrelated", "serviceFreshnessConfirmed" })
            Require(!Flag(result, name), "独立恢复不能升级正式验证标志。");
        string[] sequence = restored ? ["Current", "BeforeRestoreRequest", "Restored", "Protocol", "Finished"] : ["Current", "Protocol", "Finished"];
        var stages = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        var evidence = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "source.json", "started.once", "completion.json" };
        for (int i = 0; i < sequence.Length; i++)
        {
            string name = $"{i + 1:D6}-{sequence[i]}.json";
            var stage = await Read(Within(directory, name), token).ConfigureAwait(false);
            Require(Id(stage, "checkId") == checkId && Id(stage, "sourceRunId") == runId && Text(stage, "stage") == sequence[i], "独立恢复阶段编号或顺序错误。");
            stages.Add(sequence[i], stage.GetProperty("value"));
            evidence.Add(name);
        }
        Require(JsonElement.DeepEquals(stages["Finished"], result) && stages["Protocol"].ValueKind == JsonValueKind.Array, "独立恢复Finished或协议收尾不一致。");
        var operations = stages["Protocol"].EnumerateArray().Select(item => Text(item, "kind")).ToArray();
        Require(operations.Count(kind => kind == "connect") == 1 && operations.Count(kind => kind == "subscribe") == 1
            && operations.Count(kind => kind == "publish") == (restored ? 5 : 2), "独立恢复协议请求次数与观察或恢复请求不一致。");
        var observations = result.GetProperty("observations");
        Require(observations.EnumerateObject().Select(item => item.Name).ToHashSet(StringComparer.Ordinal)
            .SetEquals(restored ? new[] { "Current", "Restored" } : new[] { "Current" }), "独立恢复观察缺件或多件。");
        foreach (var observation in observations.EnumerateObject())
        {
            var value = observation.Value;
            bool atApplied = observation.Name == "Current" && restored;
            var original = atApplied ? applied : baseline;
            Require(JsonElement.DeepEquals(value, stages[observation.Name]) && Flag(value, "firmwareClosed"), "独立恢复观察汇总或读取器关闭不一致。");
            await CheckObservation(directory, value, baseline, atApplied ? appliedPower : 80, token).ConfigureAwait(false);
            foreach (var state in value.GetProperty("observedStates").EnumerateArray().Concat(new[] { value.GetProperty("before"), value.GetProperty("after") }))
                Require(JsonElement.DeepEquals(state, original.GetProperty("before")), "独立恢复存在完整服务状态冲突。");
            var snapshot = value.GetProperty("snapshot");
            foreach (string part in new[] { "profile", "mainOption" })
            {
                Require(Text(snapshot, part + "Sha256") == Text(original.GetProperty("snapshot"), part + "Sha256"), "独立恢复档案原字节不同于原观察。");
                string name = Text(snapshot, part + "File");
                Require(name == Path.GetFileName(name) && evidence.Add(name), "独立恢复快照路径重复或越出本次观察。");
            }
            var comparison = value.GetProperty("comparison");
            Require(Flag(comparison, "matched") && Text(comparison, "phase") == (atApplied ? "Applied" : "Restored")
                && comparison.GetProperty("differences").GetArrayLength() == 0, "独立恢复整档比较未匹配。");
        }
        if (restored)
        {
            var request = stages["BeforeRestoreRequest"];
            Require(Text(request, "PL1") == "80" && Text(request, "identity") == Text(baseline, "identity")
                && Flag(request, "matched") && !Flag(request, "cancelled"), "独立恢复请求未获完整状态确认。");
            foreach (var state in request.GetProperty("observedStates").EnumerateArray())
                Require(JsonElement.DeepEquals(state, applied.GetProperty("before")), "独立恢复发送前观察存在冲突。");
        }
        Require(evidence.SetEquals(Directory.EnumerateFileSystemEntries(directory).Select(Path.GetFileName)!), "独立恢复目录存在缺失或未知原件。");
    }
}
