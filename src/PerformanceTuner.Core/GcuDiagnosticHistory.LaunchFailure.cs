using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PerformanceTuner.Core;

public sealed record GcuLaunchFailureFile(string Role, string Path, long Bytes, string Sha256);
public sealed record GcuLaunchFailureCheck(bool Eligible, string Classification, Guid SourceRunId, string PackageSha256,
    string SourceRuleVersion, string? EvidenceDigest, IReadOnlyList<GcuLaunchFailureFile> Files, string Reason);

public static partial class GcuDiagnosticHistory
{
    private const string LaunchFailureKind = "pre_control_launch_failure";
    private const string LaunchFailureRule = "g60-monster-pre-control-v1";
    private const string S4LaunchFailureRule = "s4-monster-pre-control-v1";
    private const string PfLaunchFailureRule = "pf-monster-pre-control-v1";
    private static readonly JsonSerializerOptions LaunchFailureJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
    private static readonly string[] LaunchOriginalRoles = ["package", "launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification",
        "intent", "wrapperExit", "wrapperProcess", "wrapperStderr", "wrapperStdout"];
    private static readonly string[] LaunchRuntimeRoots = [".tools/gcu-pl1-control/packages", ".tools/gcu-pl1-control/results", ".tools/gcu-pl1-control/evidence",
        ".tools/gcu-pl1-control/recovery-packages", ".tools/gcu-pl1-control/recovery-checks", ".tools/blender/results", "outputs/cpu-gpu",
        ".tools/main-measurement-2026-11-20/gpu-calibration/results"];

    public static async Task<GcuLaunchFailureCheck> CheckLaunchFailureAsync(string workspaceRoot, Guid runId, string packageSha256,
        string evidenceManifestPath, CancellationToken token)
    {
        try
        {
            string root = CpuGpuHistoryReader.CheckPath(workspaceRoot);
            var manifest = await Read(Within(root, evidenceManifestPath), token).ConfigureAwait(false);
            Require(manifest.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal).SetEquals(["schemaVersion", "sourceRunId", "files"])
                && Number(manifest, "schemaVersion") == 1 && Id(manifest, "sourceRunId") == runId, "证据定位清单的版本或编号无效。");
            return await CheckLaunchFailureFiles(root, runId, packageSha256, manifest.GetProperty("files"), token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
            or KeyNotFoundException or FormatException or ArgumentException or OverflowException)
        {
            token.ThrowIfCancellationRequested();
            return new(false, "blocked", runId, packageSha256, LaunchFailureRule, null, [], error.Message);
        }
    }

    public static async Task<GcuLaunchFailureCheck> RecordLaunchFailureAsync(string workspaceRoot, Guid runId, string packageSha256,
        string evidenceManifestPath, string expectedEvidenceDigest, CancellationToken token)
    {
        var check = await CheckLaunchFailureAsync(workspaceRoot, runId, packageSha256, evidenceManifestPath, token).ConfigureAwait(false);
        if (!check.Eligible) return check;
        try
        {
            Require(check.EvidenceDigest == expectedEvidenceDigest, "证据摘要与待记录的检查结果不一致。");
            string root = CpuGpuHistoryReader.CheckPath(workspaceRoot);
            string path = Within(root, $".tools/gcu-pl1-control/launch-failure-reviews/{runId:N}/review.json");
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new { schemaVersion = 1, kind = LaunchFailureKind, sourceRunId = runId,
                packageSha256, sourceRuleVersion = check.SourceRuleVersion, reviewedAtUtc = DateTimeOffset.UtcNow, evidenceDigest = check.EvidenceDigest, files = check.Files }, LaunchFailureJson);
            token.ThrowIfCancellationRequested();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(bytes);
            stream.Flush(true);
            return check with { Reason = "已记录启动前失败处置；原失败保留，每次历史检查仍重验原件。" };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException)
        {
            token.ThrowIfCancellationRequested();
            return check with { Eligible = false, Classification = "blocked", Reason = "处置记录未写入：" + error.Message };
        }
    }

    private static async Task<HashSet<Guid>> ReadLaunchFailureReviews(string root, CancellationToken token)
    {
        var ids = new HashSet<Guid>();
        foreach (string directory in Directories(Within(root, ".tools/gcu-pl1-control/launch-failure-reviews")))
        {
            Require(Guid.TryParseExact(Path.GetFileName(directory), "N", out Guid id) && id != Guid.Empty, "启动失败处置目录编号无效。");
            Require(Directory.EnumerateFileSystemEntries(directory).Select(Path.GetFileName).SequenceEqual(["review.json"]), "启动失败处置目录包含缺失或未知文件。");
            var review = await Read(Within(directory, "review.json"), token).ConfigureAwait(false);
            Require(review.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal).SetEquals(
                ["schemaVersion", "kind", "sourceRunId", "packageSha256", "sourceRuleVersion", "reviewedAtUtc", "evidenceDigest", "files"])
                && Number(review, "schemaVersion") == 1 && Text(review, "kind") == LaunchFailureKind && Id(review, "sourceRunId") == id
                && Text(review, "sourceRuleVersion") is LaunchFailureRule or S4LaunchFailureRule or PfLaunchFailureRule, "启动失败处置格式或身份不符。");
            DateTimeOffset reviewed = LaunchTime(review, "reviewedAtUtc");
            var check = await CheckLaunchFailureFiles(root, id, Text(review, "packageSha256"), review.GetProperty("files"), token,
                verifyRuntimeFileSet: false).ConfigureAwait(false);
            Require(Text(review, "sourceRuleVersion") == check.SourceRuleVersion && Text(review, "evidenceDigest") == check.EvidenceDigest, "启动失败处置版本或证据已改变。");
            bool pf = check.SourceRuleVersion == PfLaunchFailureRule;
            // 完整角色布局和功耗已重验，直接入口只保存管理员子进程退出时间。
            bool direct75 = pf && !check.Files.Any(f => f.Role == "stageCloseout");
            var closeout = await Read(Within(root, check.Files.Single(f => f.Role == (direct75 ? "exit" : pf ? "stageCloseout" : "protectionFinal")).Path), token).ConfigureAwait(false);
            Require(reviewed >= LaunchTime(closeout, direct75 ? "atUtc" : pf ? "closedAtUtc" : "checkedAtBeijing"), "处置早于原记录收尾。");
            ids.Add(id);
        }
        return ids;
    }

    private static async Task<GcuLaunchFailureCheck> CheckLaunchFailureFiles(string root, Guid id, string packageSha,
        JsonElement fileList, CancellationToken token, bool verifyRuntimeFileSet = true)
    {
        Require(id != Guid.Empty, "运行编号不能为空。");
        using var sourceStream = typeof(GcuDiagnosticHistory).Assembly.GetManifestResourceStream("PerformanceTuner.Core.GcuLaunchFailureSources.json")
            ?? throw new InvalidOperationException("缺少已审阅源版本。");
        using var supportedDocument = JsonDocument.Parse(sourceStream);
        var catalog = supportedDocument.RootElement;
        var matchingRules = new[] { catalog }.Concat(catalog.GetProperty("additionalRules").EnumerateArray()).Where(rule =>
            rule.GetProperty("sources").EnumerateArray().All(source => fileList.EnumerateArray().Any(file =>
                Text(file, "role") == "source:" + Text(source, "inputPath") && Text(file, "sha256") == Text(source, "sha256")
                && file.GetProperty("bytes").GetInt64() == source.GetProperty("bytes").GetInt64()))).ToArray();
        Require(matchingRules.Length == 1, "执行源码不属于唯一已固化版本。");
        var supported = matchingRules[0];
        string sourceRule = Text(supported, "sourceRuleVersion");
        Require(sourceRule is LaunchFailureRule or S4LaunchFailureRule or PfLaunchFailureRule, "内部支持版本不符。");
        bool s4 = sourceRule == S4LaunchFailureRule, pf = sourceRule == PfLaunchFailureRule;
        var sourceRoles = supported.GetProperty("sources").EnumerateArray().Select(s => "source:" + Text(s, "inputPath")).ToArray();
        var directRoles = LaunchOriginalRoles.Take(8).Append("baselinePackage").Concat(sourceRoles).ToHashSet(StringComparer.Ordinal);
        bool direct75 = pf && directRoles.SetEquals(fileList.EnumerateArray().Select(f => Text(f, "role")));
        if (pf && !direct75) await CheckTrustedPfAuditScript(root, supported, token).ConfigureAwait(false);
        var required = direct75 ? directRoles : (s4 || pf ? LaunchOriginalRoles.Take(10).Concat(new[] { "runner", "stageCloseout", "runtimeBefore", "protectionFinal", "authorization", "baselinePackage", "scopeDocument", "authorizationDocument" })
            : LaunchOriginalRoles.Concat(new[] { "runner", "originals", "processCloseout", "runtimeBefore", "runtimeAfter", "runnerCheck", "protectedBefore", "protectionFinal", "authorization", "baselinePackage", "scopeDocument", "authorizationDocument" }))
            .Concat(pf ? new[] { "originals", "runtimeAdditions", "preflight", "packages", "failureAudit", "conditions" } : [])
            .Concat(sourceRoles).ToHashSet(StringComparer.Ordinal);
        var files = new Dictionary<string, GcuLaunchFailureFile>(StringComparer.Ordinal);
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in fileList.EnumerateArray())
        {
            string role = Text(item, "role"), path = LaunchRelativePath(root, Text(item, "path"));
            var file = new GcuLaunchFailureFile(role, path, item.GetProperty("bytes").GetInt64(), Text(item, "sha256"));
            Require(files.TryAdd(role, file) && paths.Add(path) && required.Contains(role), "证据有重复或未知角色/路径。");
            string full = Within(root, path);
            Require(new FileInfo(full).Length == file.Bytes, "原件长度不符：" + path);
            await CheckHash(full, file.Sha256, token).ConfigureAwait(false);
        }
        Require(required.SetEquals(files.Keys), "启动失败处置证据角色不完整。");
        string P(string role) => files[role].Path;
        Task<JsonElement> J(string role) => Read(Within(root, P(role)), token);
        void Bind(string role, string path) => Require(P(role) == path, "证据位置与运行不符：" + role);
        string pkg = $".tools/gcu-pl1-control/packages/{id:N}", launch = $".tools/gcu-pl1-control/evidence/monster-launch/{id:N}";
        Bind("package", pkg + "/package.json"); Bind("launch", pkg + "/launch.once"); Bind("completion", pkg + "/launch-completion.json");
        foreach (var pair in new[] { ("exit", "exit.json"), ("launchIntent", "launch-intent.json"), ("stderr", "run.stderr.txt"), ("stdout", "run.stdout.json"), ("verification", "verification.json") })
            Bind(pair.Item1, launch + "/" + pair.Item2);
        Require(Directory.EnumerateFileSystemEntries(Within(root, pkg)).Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal)
            .SetEquals(["package.json", "launch.once", "launch-completion.json"]), "包目录含未知或缺失原件。");
        string[] environmentNames = ["TEMP", "TMP", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "DOTNET_CLI_HOME", "XDG_CACHE_HOME", "XDG_CONFIG_HOME"];
        Require(Directory.EnumerateFileSystemEntries(Within(root, launch)).Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal)
            .SetEquals(new[] { "exit.json", "launch-intent.json", "run.stderr.txt", "run.stdout.json", "verification.json" }.Concat(environmentNames)), "启动目录含未知或缺失原件。");
        var environmentDirectories = new Stack<string>(environmentNames.Select(name => Within(root, launch + "/" + name)));
        while (environmentDirectories.TryPop(out string? environmentDirectory))
        {
            foreach (string entry in Directory.EnumerateFileSystemEntries(environmentDirectory))
            {
                string checkedEntry = Within(root, entry);
                Require(File.GetAttributes(checkedEntry).HasFlag(FileAttributes.Directory), "启动环境目录包含未列明文件。");
                environmentDirectories.Push(checkedEntry);
            }
        }
        Require(files["package"].Sha256 == packageSha, "预期包摘要不符。");
        var package = await J("package").ConfigureAwait(false);
        var control = CheckPackage(package, id, Number(package, "schemaVersion"));
        Require(control.Version == 3, "只支持已审阅的旧monster启动入口。");
        var packageFiles = LaunchListedFiles(root, package.GetProperty("files"));
        foreach (var source in supported.GetProperty("sources").EnumerateArray())
        {
            string input = Text(source, "inputPath"), sha = Text(source, "sha256");
            var file = files["source:" + input];
            Require(file.Sha256 == sha && file.Bytes == source.GetProperty("bytes").GetInt64()
                && packageFiles.TryGetValue(input, out var entry) && Text(entry, "sha256") == sha, "不支持或缺失的执行源码：" + input);
        }
        foreach (string absent in new[] { $".tools/gcu-pl1-control/results/{id:N}", $"outputs/cpu-gpu/{id:D}.json", $"outputs/cpu-gpu/staging/{id:N}" })
            Require(!Path.Exists(Within(root, absent)), "出现控制/共同测量证据，不能按启动前失败处置：" + absent);
        var completion = await J("completion").ConfigureAwait(false);
        Require(Id(completion, "packageId") == id && Text(completion, "status") == "launch_failed"
            && completion.GetProperty("runPath").ValueKind == JsonValueKind.Null, "启动终态不是明确的控制前候选。");
        Require(JsonElement.DeepEquals(completion, await J("stdout").ConfigureAwait(false)), "启动stdout与保存终态不一致。");
        Require((s4 || pf ? new[] { "stderr" } : new[] { "stderr", "wrapperStderr", "wrapperStdout" }).All(r => files[r].Bytes == 0), "启动标准输出/错误存在额外内容。");
        if (s4 || pf) Require(completion.TryGetProperty("launchError", out var error) && JsonElement.DeepEquals(error, supported.GetProperty("launchError")), "异常不是已固化的连接预检拒绝形态。");
        var verify = await J("verification").ConfigureAwait(false);
        Require(Number(verify, "schemaVersion") == 1 && Text(verify, "status") == "verified" && !Flag(verify, "executed")
            && Id(verify, "packageId") == id && Text(verify, "sha256") == packageSha && Number(verify, "inputCount") == packageFiles.Count, "自动Verify未绑定原包。");
        Guid baselineId = Id(verify, "baselinePackageId");
        Require(baselineId != id, "输入基准不能代替本次候选。");
        Bind("baselinePackage", $".tools/gcu-pl1-control/packages/{baselineId:N}/package.json");
        Require(files["baselinePackage"].Sha256 == Text(verify, "baselineSha256"), "输入基准摘要不符。");
        var baseline = await J("baselinePackage").ConfigureAwait(false);
        CheckPackage(baseline, baselineId, Number(baseline, "schemaVersion"));
        Require(JsonElement.DeepEquals(package.GetProperty("files"), baseline.GetProperty("files")) && JsonElement.DeepEquals(package.GetProperty("scope"), baseline.GetProperty("scope")), "输入基准与候选不一致。");
        Require(package.TryGetProperty("runtime", out var runtime) == baseline.TryGetProperty("runtime", out var baselineRuntime)
            && (runtime.ValueKind == JsonValueKind.Undefined || JsonElement.DeepEquals(runtime, baselineRuntime)), "输入基准运行时不符。");

        if (pf)
        {
            if (direct75)
            {
                Require(control.ApplyPl1 == 75 && Text(package.GetProperty("scope"), "kind") == "cpu_gaming75_monster_probe_v1", "pf直接启动前规则仅支持75 W。");
                var intent = await J("launchIntent").ConfigureAwait(false);
                var exit = await J("exit").ConfigureAwait(false);
                Require(Id(intent, "packageId") == id && Text(intent, "sha256") == packageSha && Number(exit, "exitCode") == 1, "pf直接启动意图或退出记录不符。");
                DateTimeOffset launched = DateTimeOffset.Parse(await File.ReadAllTextAsync(Within(root, P("launch")), token).ConfigureAwait(false), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                Require(LaunchTime(intent, "atUtc") <= launched && launched <= LaunchTime(exit, "atUtc"), "pf直接启动/退出时间顺序不符。");
            }
            else
            {
                Require(control.ApplyPl1 == 60, "pf包装启动前规则仅支持60 W。");
                await CheckPfLaunchFailure(root, id, packageSha, baselineId, packageFiles.Count, files, supported, token, verifyRuntimeFileSet).ConfigureAwait(false);
            }
            await CheckPfControlCounterevidence(root, id, token).ConfigureAwait(false);
        }
        else if (s4)
            await CheckS4LaunchFailure(root, id, packageSha, control.ApplyPl1, baselineId, files, supported, token).ConfigureAwait(false);
        else
        {
        string[] runnerParts = P("runner").Split('/');
        Require(runnerParts.Length == 5 && runnerParts[0] == ".tools" && runnerParts[2] == "acceptance"
            && runnerParts[3] == control.ApplyPl1 + "w" && runnerParts[4] == "Run-Once.ps1", "不支持的普通包装目录布局。");
        string run = string.Join('/', runnerParts[..4]), acceptance = string.Join('/', runnerParts[..3]);
        foreach (var pair in new[] { ("intent", "run-intent.json"), ("wrapperExit", "wrapper-exit.json"), ("wrapperProcess", "wrapper-process.json"),
            ("wrapperStderr", "wrapper.stderr.txt"), ("wrapperStdout", "wrapper.stdout.txt"), ("originals", "run-originals.json"), ("processCloseout", "process-closeout.json") }) Bind(pair.Item1, run + "/" + pair.Item2);
        foreach (var pair in new[] { ("runtimeBefore", "runtime-files-before.json"), ("runtimeAfter", "new-runtime-files.json"), ("runnerCheck", "runner-check.json"),
            ("protectedBefore", "protected-before.json"), ("protectionFinal", "protection-final.json"), ("authorization", "authorization.json") }) Bind(pair.Item1, acceptance + "/" + pair.Item2);
        var intent = await J("intent").ConfigureAwait(false); var elevated = await J("launchIntent").ConfigureAwait(false);
        var process = await J("wrapperProcess").ConfigureAwait(false); var exit = await J("exit").ConfigureAwait(false); var wrapperExit = await J("wrapperExit").ConfigureAwait(false);
        Require(Id(intent, "runId") == id && Text(intent, "sha256") == packageSha && Flag(intent, "ordinaryPermission") && Flag(intent, "singleAttempt")
            && Id(elevated, "packageId") == id && Text(elevated, "sha256") == packageSha, "两层启动意图不符。");
        Require(P("scopeDocument") == LaunchRelativePath(root, Text(intent, "scope")) && P("scopeDocument").StartsWith("docs/", StringComparison.Ordinal)
            && P("scopeDocument").All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '.' or '-' or '_')
            && P("authorizationDocument").StartsWith("docs/", StringComparison.Ordinal), "范围文档定位不符。");
        Require(Id(process, "runId") == id && Id(wrapperExit, "runId") == id && Flag(process, "ordinaryPermission") && Flag(process, "hidden")
            && Number(process, "wrapperPid") > 0 && Number(process, "launcherPid") > 0 && Number(process, "wrapperPid") != Number(process, "launcherPid")
            && Number(process, "wrapperPid") == Number(wrapperExit, "wrapperPid") && Number(exit, "exitCode") == 1 && Number(wrapperExit, "exitCode") == 1, "两层退出或PID关联不完整。");
        DateTimeOffset launchedAt = DateTimeOffset.Parse(await File.ReadAllTextAsync(Within(root, P("launch")), token).ConfigureAwait(false), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        Require(LaunchTime(intent, "startedAtUtc") <= LaunchTime(process, "startedAtUtc") && LaunchTime(process, "startedAtUtc") <= LaunchTime(elevated, "atUtc")
            && LaunchTime(elevated, "atUtc") <= launchedAt && launchedAt <= LaunchTime(exit, "atUtc") && LaunchTime(exit, "atUtc") <= LaunchTime(wrapperExit, "finishedAtUtc"), "启动/完整退出时间顺序不符。");
        var closeout = await J("processCloseout").ConfigureAwait(false);
        Require(Number(closeout, "count") == 0 && closeout.GetProperty("processes").GetArrayLength() == 0 && Flag(closeout, "noProcessTerminated")
            && closeout.GetProperty("knownPids").EnumerateArray().Select(n => n.GetInt32()).Order().SequenceEqual(new[] { Number(process, "wrapperPid"), Number(process, "launcherPid") }.Order())
            && LaunchTime(closeout, "checkedAtBeijing") >= LaunchTime(wrapperExit, "finishedAtUtc"), "缺少匹配的进程收尾记录。");
        var runners = (await J("runnerCheck").ConfigureAwait(false)).EnumerateArray().Where(r => Id(r, "runId") == id).ToArray();
        Require(runners.Length == 1, "包装检查缺少唯一运行身份。");
        var runner = runners[0];
        Require(Text(runner, "sha256") == packageSha && LaunchRelativePath(root, Text(runner, "path")) == P("runner")
            && Text(runner, "scriptSha256") == files["runner"].Sha256 && Text(runner, "stage") == control.ApplyPl1 + "w"
            && Number(runner, "syntaxErrors") == 0 && Number(runner, "rootDepth") == 4 && Flag(runner, "gaming60") == (control.ApplyPl1 == 60) && Flag(runner, "singleCreateNewIntent"), "原包装参数或摘要不符。");
        string template = (await File.ReadAllTextAsync(Within(root, P("runner")), token).ConfigureAwait(false))
            .Replace(id.ToString("D"), "@@RUN_ID@@", StringComparison.Ordinal).Replace(packageSha, "@@PACKAGE_SHA@@", StringComparison.Ordinal)
            .Replace(P("scopeDocument"), "@@SCOPE@@", StringComparison.Ordinal);
        Require(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(template))) == Text(supported.GetProperty("runnerTemplateSha256"), control.ApplyPl1.ToString(CultureInfo.InvariantCulture)), "普通包装不属于已审阅模板。");

        var originals = await J("originals").ConfigureAwait(false);
        var originalFiles = LaunchListedFiles(root, originals.GetProperty("files"));
        Require(Id(originals, "runId") == id && Number(originals, "count") == 13 && originalFiles.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(LaunchOriginalRoles.Select(P)), "13份原件清单不完整。");
        foreach (string role in LaunchOriginalRoles) LaunchMatchReference(originalFiles[P(role)], files[role]);
        Require(LaunchTime(originals, "recordedAtBeijing") >= LaunchTime(closeout, "checkedAtBeijing"), "原件清单早于进程收尾。");

        var before = await J("runtimeBefore").ConfigureAwait(false); var after = await J("runtimeAfter").ConfigureAwait(false);
        Require(Strings(before, "roots").Select(p => LaunchRelativePath(root, p)).ToHashSet(StringComparer.Ordinal).SetEquals(LaunchRuntimeRoots), "原运行目录清单覆盖不完整。");
        var oldFiles = LaunchListedFiles(root, before.GetProperty("files")); var newFiles = LaunchListedFiles(root, after.GetProperty("newFiles"));
        Require(Number(before, "count") == oldFiles.Count && Number(after, "priorCount") == oldFiles.Count && Number(after, "newCount") == newFiles.Count
            && Number(after, "currentCount") == oldFiles.Count + newFiles.Count && oldFiles.Keys.All(p => !newFiles.ContainsKey(p)), "运行清单数量或集合矛盾。");
        foreach (string field in new[] { "missing", "priorLengthChanges", "unexpected" }) Require(after.GetProperty(field).GetArrayLength() == 0, "原运行目录存在缺失或变更。");
        Require(oldFiles.Keys.Concat(newFiles.Keys).All(p => LaunchRuntimeRoots.Any(r => p.StartsWith(r + "/", StringComparison.Ordinal))), "运行清单包含范围外路径。");
        Require(oldFiles.TryGetValue(P("package"), out var oldPackage) && oldPackage.GetProperty("bytes").GetInt64() == files["package"].Bytes, "原开工清单未绑定候选包。");
        string[] addedRoles = ["launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification"];
        Require(newFiles.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(addedRoles.Select(P)), "本次新增目录证据不止启动与退出，或证据不完整。");
        foreach (string role in addedRoles) LaunchMatchReference(newFiles[P(role)], files[role]);
        foreach (string path in oldFiles.Keys.Concat(newFiles.Keys))
        {
            bool mentionsId = path.Contains(id.ToString("N"), StringComparison.OrdinalIgnoreCase) || path.Contains(id.ToString("D"), StringComparison.OrdinalIgnoreCase);
            Require(!mentionsId || path == P("package") || addedRoles.Select(P).Contains(path, StringComparer.Ordinal), "原目录清单出现本run控制/采集证据。");
        }
        Require(LaunchTime(before, "recordedAtBeijing") <= LaunchTime(intent, "startedAtUtc") && LaunchTime(after, "checkedAtBeijing") >= LaunchTime(originals, "recordedAtBeijing"), "目录清单时间不符。");

        var authorization = await J("authorization").ConfigureAwait(false); var protectionBefore = await J("protectedBefore").ConfigureAwait(false); var protection = await J("protectionFinal").ConfigureAwait(false);
        Require(Number(authorization, "maxAttemptsPerCandidate") == 1 && !Flag(authorization, "retryAllowed") && LaunchTime(authorization, "recordedAtBeijing") <= LaunchTime(intent, "startedAtUtc"), "本组单次范围记录不符。");
        var authorizedPackages = authorization.GetProperty("packages").EnumerateArray().ToArray();
        foreach (var pair in new[] { (Id: id, Role: "package", Name: "candidate" + control.ApplyPl1, Execute: true), (Id: baselineId, Role: "baselinePackage", Name: "baseline" + control.ApplyPl1, Execute: false) })
        {
            var matches = authorizedPackages.Where(p => Id(p, "id") == pair.Id).ToArray();
            Require(matches.Length == 1 && Text(matches[0], "role") == pair.Name && Flag(matches[0], "executionAllowed") == pair.Execute
                && Number(matches[0], "applyPl1") == control.ApplyPl1 && LaunchRelativePath(root, Text(matches[0], "path")) == P(pair.Role)
                && Text(matches[0], "sha256") == files[pair.Role].Sha256, "授权编号/包关联不符。");
            var finalPackages = protection.GetProperty("packages").EnumerateArray().Where(p => Id(p, "id") == pair.Id).ToArray();
            Require(finalPackages.Length == 1 && Text(finalPackages[0], "role") == pair.Name && Text(finalPackages[0], "sha256") == files[pair.Role].Sha256, "包收尾摘要不符。");
        }
        var documents = LaunchListedFiles(root, authorization.GetProperty("documents"));
        var finalDocuments = LaunchListedFiles(root, protection.GetProperty("authorizedDocuments"));
        Require(documents.Keys.ToHashSet(StringComparer.Ordinal).SetEquals([P("scopeDocument"), P("authorizationDocument")]) && documents.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(finalDocuments.Keys), "范围文档集合不符。");
        foreach (string role in new[] { "scopeDocument", "authorizationDocument" })
        {
            LaunchMatchReference(documents[P(role)], files[role]);
            Require(Text(finalDocuments[P(role)], "sha256") == files[role].Sha256, "范围收尾摘要不符。");
        }
        var protectedFiles = LaunchListedFiles(root, protectionBefore.GetProperty("files"));
        var changed = LaunchListedFiles(root, protection.GetProperty("changed"));
        Require(Number(protectionBefore, "count") == protectedFiles.Count && Number(protection, "count") == protectedFiles.Count
            && Number(protection, "expectedChangedCount") == changed.Count && Number(protection, "unchanged") + changed.Count == protectedFiles.Count, "保护清单数量不符。");
        var allowed = Strings(protectionBefore, "allowedChanges").Select(p => LaunchRelativePath(root, p)).ToHashSet(StringComparer.Ordinal);
        foreach (var pair in changed)
        {
            Require(allowed.Contains(pair.Key) && protectedFiles.TryGetValue(pair.Key, out _)
                && !paths.Contains(pair.Key), "保护清单变更涉及本次证据或未授权位置。");
            var old = protectedFiles[pair.Key];
            Require(Text(pair.Value, "beforeSha256") == Text(old, "sha256") && pair.Value.GetProperty("beforeBytes").GetInt64() == old.GetProperty("bytes").GetInt64(), "保护变更缺少原摘要关联。");
        }
        foreach (string field in new[] { "missing", "unexpected", "currentRunOriginalChanges" }) Require(protection.GetProperty(field).GetArrayLength() == 0, "保护记录有缺失或意外变更。");
        Require(Number(protection, "currentRunOriginalCount") == 13, "保护记录缺少本次13原件。");
        foreach (string role in new[] { "package", "baselinePackage", "scopeDocument", "authorizationDocument" })
        {
            Require(protectedFiles.TryGetValue(P(role), out var entry), "开工保护未包含：" + role);
            LaunchMatchReference(entry, files[role]);
        }
        // 包装可在开工快照后准备；固定模板、参数和runner-check始终必验。
        if (protectedFiles.TryGetValue(P("runner"), out var protectedRunner)) LaunchMatchReference(protectedRunner, files["runner"]);
        Require(LaunchTime(protectionBefore, "recordedAtBeijing") <= LaunchTime(intent, "startedAtUtc") && LaunchTime(protection, "checkedAtBeijing") >= LaunchTime(after, "checkedAtBeijing"), "保护记录时间顺序不符。");
        }
        var ordered = files.Values.OrderBy(f => f.Path, StringComparer.Ordinal).ToArray();
        string digestText = string.Concat(ordered.Select(f => f.Path + "\n" + f.Bytes.ToString(CultureInfo.InvariantCulture) + "\n" + f.Sha256 + "\n"));
        string digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(digestText)));
        return new(true, LaunchFailureKind, id, packageSha, sourceRule, digest, ordered, "启动失败；经证据核对未进入控制流程。原失败保留，不代表硬件状态或恢复成功。");
    }

    private static async Task CheckPfLaunchFailure(string root, Guid id, string packageSha, Guid baselineId, int inputCount,
        Dictionary<string, GcuLaunchFailureFile> files, JsonElement supported, CancellationToken token, bool verifyRuntimeFileSet)
    {
        string P(string role) => files[role].Path;
        Task<JsonElement> J(string role) => Read(Within(root, P(role)), token);
        void Bind(string role, string path) => Require(P(role) == path, "pf证据位置与运行不符：" + role);
        const string field = ".tools/gcu-preflight-field-20261208", run = field + "/60w-foreground";
        foreach (var pair in new[] { ("runner", "Start-Foreground.ps1"), ("intent", "run-intent.json"), ("wrapperExit", "wrapper-exit.json"),
            ("stageCloseout", "stage60-closeout.json"), ("originals", "original-files.json") }) Bind(pair.Item1, run + "/" + pair.Item2);
        foreach (var pair in new[] { ("runtimeBefore", "runtime-files-before.json"), ("runtimeAdditions", "runtime-additions.json"),
            ("protectionFinal", "protection-final.json"), ("authorization", "authorization.json"), ("preflight", "preflight.json"),
            ("packages", "packages.json"), ("failureAudit", "failure-audit.json"), ("conditions", "conditions-confirmed.json") }) Bind(pair.Item1, field + "/" + pair.Item2);
        Bind("scopeDocument", "docs/gcu-monster-60-75-matched-fan-scope-2026-12-07.md");
        Bind("authorizationDocument", "docs/gcu-monster-60-75-preflight-packages-2026-12-08.md");

        var intent = await J("intent").ConfigureAwait(false); var elevated = await J("launchIntent").ConfigureAwait(false);
        var exit = await J("exit").ConfigureAwait(false); var wrapperExit = await J("wrapperExit").ConfigureAwait(false);
        Require(Id(intent, "runId") == id && Text(intent, "sha256") == packageSha && Flag(intent, "ordinaryPermission")
            && Flag(intent, "foregroundConsole") && Flag(intent, "singleAttempt")
            && Id(elevated, "packageId") == id && Text(elevated, "sha256") == packageSha, "pf两层启动意图不符。");
        Require(Id(wrapperExit, "runId") == id && Flag(wrapperExit, "foregroundConsole") && Number(wrapperExit, "exitCode") == 1
            && Number(exit, "exitCode") == 1, "pf两层退出记录不符。");
        string template = (await File.ReadAllTextAsync(Within(root, P("runner")), token).ConfigureAwait(false))
            .Replace(id.ToString("D"), "@@RUN_ID@@", StringComparison.Ordinal).Replace(packageSha, "@@PACKAGE_SHA@@", StringComparison.Ordinal);
        Require(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(template))) == Text(supported.GetProperty("runnerTemplateSha256"), "60"), "pf前台包装不是已固化模板。");

        var stage = await J("stageCloseout").ConfigureAwait(false);
        Require(Id(stage, "runId") == id && Text(stage, "sha256") == packageSha && Text(stage, "status") == "launch_failed"
            && stage.GetProperty("runPath").ValueKind == JsonValueKind.Null && Number(stage, "adminExitCode") == 1 && Number(stage, "wrapperExitCode") == 1
            && JsonElement.DeepEquals(stage.GetProperty("launchError"), supported.GetProperty("launchError"))
            && Number(stage, "ordinaryVerifyInputCount") == inputCount && !Flag(stage, "measurementDataAvailable")
            && stage.GetProperty("firstDts").ValueKind == JsonValueKind.Null && stage.GetProperty("powerMeasurements").ValueKind == JsonValueKind.Null
            && !Flag(stage, "recoveryVerified") && !Flag(stage, "currentHardwareStateVerified") && !Flag(stage, "historyAllowed") && !Flag(stage, "continue75") && Flag(stage, "groupEnded")
            && !Flag(stage, "formalFailureDispositionRecorded") && stage.GetProperty("runningRelatedMeasurementProcesses").GetArrayLength() == 0,
            "pf收尾终态、异常或证据边界不符。");
        string[] absentPaths = [$".tools/gcu-pl1-control/results/{id:N}", $"outputs/cpu-gpu/{id:D}.json", $"outputs/cpu-gpu/staging/{id:N}"];
        string[] absent = Strings(stage, "absentRunPaths");
        Require(absent.Length == 3 && absent.ToHashSet(StringComparer.Ordinal).SetEquals(absentPaths), "pf无控制原件路径声明不符。");
        var originals = LaunchListedFiles(root, await J("originals").ConfigureAwait(false));
        string[] originalRoles = LaunchOriginalRoles.Take(10).Append("runner").ToArray();
        Require(Number(stage, "originalFileCount") == 11 && originals.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(originalRoles.Select(P)), "pf十一份原件清单不完整。");
        foreach (string role in originalRoles) LaunchMatchReference(originals[P(role)], files[role]);

        DateTimeOffset launched = DateTimeOffset.Parse(await File.ReadAllTextAsync(Within(root, P("launch")), token).ConfigureAwait(false), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        DateTimeOffset started = LaunchTime(intent, "startedAtBeijing"), finished = LaunchTime(wrapperExit, "finishedAtBeijing");
        Require(started <= LaunchTime(elevated, "atUtc") && LaunchTime(elevated, "atUtc") <= launched && launched <= LaunchTime(exit, "atUtc")
            && LaunchTime(exit, "atUtc") <= finished && finished <= LaunchTime(stage, "closedAtUtc")
            && LaunchTime(stage, "startedAtBeijing") == started && LaunchTime(stage, "launchOnceUtc") == launched
            && LaunchTime(stage, "finishedAtBeijing") == finished, "pf完整启动/退出时间链不符。");

        var oldFiles = LaunchListedFiles(root, await J("runtimeBefore").ConfigureAwait(false));
        foreach (string role in new[] { "package", "baselinePackage" })
        {
            Require(oldFiles.TryGetValue(P(role), out var reference), "pf开工清单缺少原包或基准。");
            LaunchMatchReference(reference, files[role]);
        }
        string[] snapshotRoots = [".tools/gcu-pl1-control/packages", ".tools/gcu-pl1-control/results", ".tools/gcu-pl1-control/launch-failure-reviews",
            ".tools/gcu-pl1-control/evidence", ".tools/blender/results", "outputs"];
        foreach (var entry in oldFiles)
        {
            Require(entry.Value.GetProperty("bytes").GetInt64() >= 0 && Text(entry.Value, "sha256").Length == 64
                && snapshotRoots.Any(r => entry.Key.StartsWith(r + "/", StringComparison.Ordinal)), "pf运行清单的长度、摘要或范围不符。");
            Require((!entry.Key.Contains(id.ToString("N"), StringComparison.OrdinalIgnoreCase) && !entry.Key.Contains(id.ToString("D"), StringComparison.OrdinalIgnoreCase))
                || entry.Key == P("package"), "pf开工清单已存在本run控制/采集证据。");
        }
        var additions = LaunchListedFiles(root, await J("runtimeAdditions").ConfigureAwait(false));
        string[] addedRoles = ["launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification"];
        Require(additions.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(addedRoles.Select(P)) && additions.Keys.All(p => !oldFiles.ContainsKey(p)), "pf新增运行原件集合不符。");
        foreach (string role in addedRoles)
        {
            LaunchMatchReference(additions[P(role)], files[role]);
            Require(Flag(additions[P(role)], "allowed"), "pf存在未允许的新增原件。");
        }
        if (verifyRuntimeFileSet) CheckPfRuntimeFileSet(root, id, oldFiles, additions, snapshotRoots);
        var protection = await J("protectionFinal").ConfigureAwait(false);
        Require(Flag(protection, "passed") && Number(protection, "count") == oldFiles.Count && Number(protection, "unchanged") == oldFiles.Count
            && protection.GetProperty("mismatches").GetArrayLength() == 0 && Number(stage, "protectedOldRuntimeFiles") == oldFiles.Count
            && Flag(stage, "oldRuntimeFilesUnchanged"), "pf旧运行文件保护不符。");

        var authorization = await J("authorization").ConfigureAwait(false); var conditions = await J("conditions").ConfigureAwait(false);
        var preflight = await J("preflight").ConfigureAwait(false); var audit = await J("failureAudit").ConfigureAwait(false);
        Require(Number(authorization, "maxAttemptsEach") == 1 && Number(authorization, "maxUac") == 2 && Flag(authorization, "noRetry")
            && Flag(authorization, "foregroundByUser") && Flag(authorization, "serviceOwnCDriveProfileAndLogWritesAllowed")
            && Flag(authorization, "assistantWritesOnlyWorkspace") && Flag(authorization, "noGpuOrSevenSuites"), "pf单次前台授权范围不符。");
        Require(Text(conditions, "source") == "user_confirmation" && !Flag(conditions, "hardwareFreshStateVerified")
            && new[] { "gamingProfile1", "officialWindowClosed", "fullFanSetting", "sameStandAndAcPower", "noObviousHighLoad", "idleAtLeast10Minutes" }.All(n => Flag(conditions, n))
            && LaunchTime(conditions, "recordedAtUtc") == LaunchTime(authorization, "recordedAtUtc")
            && LaunchTime(authorization, "recordedAtUtc") <= LaunchTime(preflight, "checkedAtUtc") && LaunchTime(preflight, "checkedAtUtc") <= started,
            "pf用户条件来源或授权/预检时间不符。");
        Require(Flag(preflight, "passed") && Flag(preflight, "ordinaryPermission") && Number(preflight, "historyExitCode") == 0
            && Flag(preflight, "historyAllowed") && preflight.GetProperty("historyReasons").GetArrayLength() == 0 && !Flag(preflight, "hardwareStarted")
            && Number(preflight, "runtimeFilesBeforeCount") == oldFiles.Count && Number(preflight, "runningRelatedProcesses") == 0
            && LaunchRelativePath(root, Text(preflight, "calibration")) == ".build/pf/bin/CpuCalibration/Release/net10.0/CpuCalibration.dll", "pf预检记录不符。");
        var packages = (await J("packages").ConfigureAwait(false)).EnumerateArray().ToDictionary(p => Text(p, "role"), StringComparer.Ordinal);
        string[] packageRoles = ["app-baseline", "monster75-baseline", "monster60-baseline", "monster60-candidate", "monster75-candidate"];
        Require(packages.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(packageRoles)
            && packages.Values.Select(p => Id(p, "packageId")).Distinct().Count() == 5, "pf五包角色或编号不符。");
        var beforePackages = preflight.GetProperty("packages").EnumerateArray().ToDictionary(p => Text(p, "role"), StringComparer.Ordinal);
        var finalPackages = stage.GetProperty("packages").EnumerateArray().ToDictionary(p => Text(p, "role"), StringComparer.Ordinal);
        Require(beforePackages.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(packageRoles) && finalPackages.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(packageRoles), "pf前后五包集合不符。");
        foreach (var pair in packages)
        {
            var before = beforePackages[pair.Key]; var after = finalPackages[pair.Key]; Guid packageId = Id(pair.Value, "packageId");
            Require(LaunchRelativePath(root, Text(pair.Value, "path")) == $".tools/gcu-pl1-control/packages/{packageId:N}/package.json"
                && Number(pair.Value, "exitCode") == 0 && Number(pair.Value, "prepareCount") == 1
                && Id(before, "packageId") == packageId && Id(after, "packageId") == packageId
                && Text(before, "sha256") == Text(pair.Value, "sha256") && Text(after, "sha256") == Text(pair.Value, "sha256")
                && Flag(before, "matched") && Flag(before, "unstarted") && Flag(after, "unchanged")
                && Flag(after, "started") == (pair.Key == "monster60-candidate"), "pf五包前后身份或启动状态不符。");
        }
        foreach (var pair in new[] { (Name: "monster60-candidate", Role: "package", Id: id), (Name: "monster60-baseline", Role: "baselinePackage", Id: baselineId) })
        {
            var package = packages[pair.Name];
            Require(Id(package, "packageId") == pair.Id && LaunchRelativePath(root, Text(package, "path")) == P(pair.Role), "pf候选或基准角色不符。");
            LaunchMatchReference(package, files[pair.Role]);
        }
        var candidates = authorization.GetProperty("candidates").EnumerateArray().ToDictionary(p => Text(p, "role"), StringComparer.Ordinal);
        Require(candidates.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(["monster60-candidate", "monster75-candidate"]), "pf授权候选集合不符。");
        foreach (var pair in candidates) Require(JsonElement.DeepEquals(pair.Value, packages[pair.Key]), "pf授权候选未绑定原包清单。");
        var verifications = preflight.GetProperty("verification").EnumerateArray().ToDictionary(p => Text(p, "role"), StringComparer.Ordinal);
        Require(verifications.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(candidates.Keys) && Number(verifications["monster60-candidate"], "exitCode") == 0
            && JsonElement.DeepEquals(verifications["monster60-candidate"].GetProperty("receipt"), await J("verification").ConfigureAwait(false)), "pf预检Verify与启动Verify不一致。");
        Require(Flag(audit, "passed") && Number(audit, "boundInputCount") == inputCount && audit.GetProperty("inputMismatches").GetArrayLength() == 0
            && Number(audit, "newRuntimeFiles") == additions.Count && Number(audit, "unexpectedAdditions") == 0 && !Flag(audit, "newFormalDisposition"), "pf失败收尾核验不符。");
        var documents = LaunchListedFiles(root, audit.GetProperty("scopeAndAppendix"));
        Require(documents.Keys.ToHashSet(StringComparer.Ordinal).SetEquals([P("scopeDocument"), P("authorizationDocument")]), "pf范围文档集合不符。");
        foreach (string role in new[] { "scopeDocument", "authorizationDocument" }) Require(Text(documents[P(role)], "sha256") == files[role].Sha256, "pf范围文档摘要不符。");
    }

    private static async Task CheckPfControlCounterevidence(string root, Guid id, CancellationToken token)
    {
        // 缺少开跑前恢复目录快照，只检查当前关联反证，不推导历史零变化或硬件恢复。
        foreach (string directory in new[] { ".tools/gcu-pl1-control/results", ".tools/gcu-pl1-control/recovery-packages", ".tools/gcu-pl1-control/recovery-checks",
            ".tools/blender/results", "outputs/cpu-gpu", ".tools/main-measurement-2026-11-20/gpu-calibration/results" })
        {
            string start = Within(root, directory);
            if (!Directory.Exists(start)) continue;
            var pending = new Stack<string>(); pending.Push(start);
            while (pending.TryPop(out string? current))
                foreach (string entry in Directory.EnumerateFileSystemEntries(current))
                {
                    token.ThrowIfCancellationRequested();
                    string path = Within(root, entry), relative = Path.GetRelativePath(root, path);
                    Require(!relative.Contains(id.ToString("D"), StringComparison.OrdinalIgnoreCase) && !relative.Contains(id.ToString("N"), StringComparison.OrdinalIgnoreCase), "pf出现本run控制/恢复/采集路径：" + relative);
                    if (File.GetAttributes(path).HasFlag(FileAttributes.Directory)) pending.Push(path);
                    else if (Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase))
                    {
                        string json = await File.ReadAllTextAsync(path, token).ConfigureAwait(false);
                        Require(!json.Contains(id.ToString("D"), StringComparison.OrdinalIgnoreCase) && !json.Contains(id.ToString("N"), StringComparison.OrdinalIgnoreCase), "pf出现关联本run的控制/恢复/采集原件：" + relative);
                    }
                }
        }
    }

    private static async Task CheckTrustedPfAuditScript(string root, JsonElement supported, CancellationToken token)
    {
        var audit = supported.GetProperty("auditScript");
        string path = LaunchRelativePath(root, Text(audit, "path"));
        Require(path == ".tools/gcu-preflight-field-20261208/Audit-Failed60.ps1", "pf审计脚本位置不符。");
        string full = Within(root, path);
        Require(new FileInfo(full).Length == audit.GetProperty("bytes").GetInt64(), "pf审计脚本长度不符。");
        await CheckHash(full, Text(audit, "sha256"), token).ConfigureAwait(false);
    }

    private static void CheckPfRuntimeFileSet(string root, Guid id, Dictionary<string, JsonElement> oldFiles,
        Dictionary<string, JsonElement> additions, string[] snapshotRoots)
    {
        var expected = oldFiles.Keys.Concat(additions.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string review = $".tools/gcu-pl1-control/launch-failure-reviews/{id:N}/review.json";
        if (File.Exists(Within(root, review))) expected.Add(review);
        var actual = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string snapshotRoot in snapshotRoots)
        {
            string full = Within(root, snapshotRoot);
            if (!Directory.Exists(full)) continue;
            foreach (string file in Directory.EnumerateFiles(full, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                actual.Add(LaunchRelativePath(root, relative));
            }
        }
        Require(actual.SetEquals(expected), "pf运行目录存在未列明文件。");
    }

    private static async Task CheckS4LaunchFailure(string root, Guid id, string packageSha, int power, Guid baselineId,
        Dictionary<string, GcuLaunchFailureFile> files, JsonElement supported, CancellationToken token)
    {
        string P(string role) => files[role].Path;
        Task<JsonElement> J(string role) => Read(Within(root, P(role)), token);
        void Bind(string role, string path) => Require(P(role) == path, "S4证据位置与运行不符：" + role);
        string[] runnerParts = P("runner").Split('/');
        Require(runnerParts.Length == 5 && runnerParts[0] == ".tools" && runnerParts[2] == "acceptance"
            && runnerParts[3] == power + "w-foreground" && runnerParts[4] == "Start-Foreground.ps1", "S4前台包装目录布局不符。");
        string run = string.Join('/', runnerParts[..4]), acceptance = string.Join('/', runnerParts[..3]);
        Bind("intent", run + "/run-intent.json"); Bind("wrapperExit", run + "/wrapper-exit.json"); Bind("stageCloseout", run + $"/stage{power}-closeout.json");
        foreach (var pair in new[] { ("runtimeBefore", "runtime-files-before.json"), ("protectionFinal", "protection-final.json"), ("authorization", "authorization.json") })
            Bind(pair.Item1, acceptance + "/" + pair.Item2);
        Bind("scopeDocument", "docs/gcu-monster-60-75-matched-fan-scope-2026-12-07.md");
        Bind("authorizationDocument", "docs/gcu-monster-60-75-matched-fan-packages-2026-12-08.md");
        foreach (string role in new[] { "scopeDocument", "authorizationDocument" })
            Require(P(role).StartsWith("docs/", StringComparison.Ordinal) && P(role).All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '.' or '-' or '_'), "S4范围文档定位不符。");

        var intent = await J("intent").ConfigureAwait(false); var elevated = await J("launchIntent").ConfigureAwait(false);
        var exit = await J("exit").ConfigureAwait(false); var wrapperExit = await J("wrapperExit").ConfigureAwait(false);
        Require(Id(intent, "runId") == id && Text(intent, "sha256") == packageSha && Flag(intent, "ordinaryPermission") && Flag(intent, "foregroundConsole") && Flag(intent, "singleAttempt")
            && Id(elevated, "packageId") == id && Text(elevated, "sha256") == packageSha, "S4两层启动意图不符。");
        Require(Id(wrapperExit, "runId") == id && Flag(wrapperExit, "foregroundConsole") && Number(wrapperExit, "exitCode") == 1 && Number(exit, "exitCode") == 1, "S4两层退出记录不符。");
        if (power == 60)
            Require(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Text(intent, "replacesAborted"))))
                == "AA22251C39AD1F15ADA92B140271918B9C58E366E0AD6F4472952FAA25AD271F", "S4替代包装来源不符。");
        string template = (await File.ReadAllTextAsync(Within(root, P("runner")), token).ConfigureAwait(false))
            .Replace(id.ToString("D"), "@@RUN_ID@@", StringComparison.Ordinal).Replace(packageSha, "@@PACKAGE_SHA@@", StringComparison.Ordinal);
        Require(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(template))) == Text(supported.GetProperty("runnerTemplateSha256"), power.ToString(CultureInfo.InvariantCulture)), "S4前台包装不是已固化模板。");

        var stage = await J("stageCloseout").ConfigureAwait(false);
        Require(Id(stage, "runId") == id && Text(stage, "stage") == power + "w" && Text(stage, "diagnosticKind") == $"cpu_gaming{power}_monster_probe_v1"
            && Text(stage, "status") == "launch_failed" && stage.GetProperty("runPath").ValueKind == JsonValueKind.Null
            && Number(stage, "wrapperExitCode") == 1 && Number(stage, "adminExitCode") == 1 && Flag(stage, "runStdoutMatchesLaunchCompletion")
            && !Flag(stage, "measurementDataProduced") && !Flag(stage, "retryOrRecoveryExecuted")
            && JsonElement.DeepEquals(stage.GetProperty("launchError"), supported.GetProperty("launchError")), "S4收尾终态或异常位置不符。");
        var boundary = stage.GetProperty("staticBoundary");
        Require(Flag(boundary, "resultsDirAbsent") && !Flag(boundary, "reachedSessionRunOrMqttOrPl1WriteOrWorker"), "S4收尾边界不支持启动前分类。");
        var absent = stage.GetProperty("absentControlArtifacts");
        string[] absentPaths = [$".tools/gcu-pl1-control/results/{id:N}", $"outputs/cpu-gpu/{id:D}.json", $"outputs/cpu-gpu/staging/{id:N}"];
        Require(absent.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal).SetEquals(absentPaths) && absentPaths.All(p => Flag(absent, p)), "S4无控制原件声明不符。");
        var originals = LaunchListedFiles(root, stage.GetProperty("originals"));
        Require(originals.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(LaunchOriginalRoles.Take(10).Select(P)), "S4十份原件清单不完整。");
        foreach (string role in LaunchOriginalRoles.Take(10)) LaunchMatchReference(originals[P(role)], files[role]);

        DateTimeOffset launchedAt = DateTimeOffset.Parse(await File.ReadAllTextAsync(Within(root, P("launch")), token).ConfigureAwait(false), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        DateTimeOffset started = LaunchTime(intent, "startedAtBeijing"), finished = LaunchTime(wrapperExit, "finishedAtBeijing");
        Require(started <= LaunchTime(elevated, "atUtc") && LaunchTime(elevated, "atUtc") <= launchedAt && launchedAt <= LaunchTime(exit, "atUtc")
            && LaunchTime(exit, "atUtc") <= finished && finished <= LaunchTime(stage, "recordedAtBeijing")
            && LaunchTime(stage, "wrapperStartedAtBeijing") == started && LaunchTime(stage, "launchOnceAtBeijing") == launchedAt && LaunchTime(stage, "wrapperFinishedAtBeijing") == finished, "S4完整启动/退出时间链不符。");

        var oldFiles = LaunchListedFiles(root, await J("runtimeBefore").ConfigureAwait(false));
        Require(oldFiles.TryGetValue(P("package"), out var oldPackage) && oldPackage.GetProperty("length").GetInt64() == files["package"].Bytes, "S4开工目录清单未绑定原包长度。");
        foreach (var entry in oldFiles)
        {
            Require(entry.Value.GetProperty("length").GetInt64() >= 0, "S4运行清单包含无效长度。");
            bool mentionsId = entry.Key.Contains(id.ToString("N"), StringComparison.OrdinalIgnoreCase) || entry.Key.Contains(id.ToString("D"), StringComparison.OrdinalIgnoreCase);
            Require(!mentionsId || entry.Key == P("package"), "S4开工清单已出现本run控制/结果文件。");
        }
        var authorization = await J("authorization").ConfigureAwait(false); var protection = await J("protectionFinal").ConfigureAwait(false);
        Require(Number(authorization, "maxAttemptsPerCandidate") == 1 && !Flag(authorization, "retryAllowed") && LaunchTime(authorization, "recordedAtBeijing") <= started, "S4单次范围记录不符。");
        var packages = authorization.GetProperty("packages").EnumerateArray().ToArray();
        Require(packages.Select(p => Text(p, "role")).Distinct(StringComparer.Ordinal).Count() == packages.Length && packages.Select(p => Id(p, "id")).Distinct().Count() == packages.Length, "S4授权包含重复角色或编号。");
        foreach (var pair in new[] { (Id: id, Role: "package", Name: $"monster{power}-candidate", Execute: true), (Id: baselineId, Role: "baselinePackage", Name: $"monster{power}-baseline", Execute: false) })
        {
            var matches = packages.Where(p => Id(p, "id") == pair.Id).ToArray();
            Require(matches.Length == 1 && Text(matches[0], "role") == pair.Name && Flag(matches[0], "executionAllowed") == pair.Execute && Number(matches[0], "applyPl1") == power
                && LaunchRelativePath(root, Text(matches[0], "path")) == P(pair.Role) && Text(matches[0], "sha256") == files[pair.Role].Sha256, "S4授权角色或包引用不符。");
        }
        var baselines = protection.GetProperty("baselines").EnumerateArray().ToArray();
        string[] baselineRoles = ["app-baseline", "monster60-baseline", "monster75-baseline"];
        Require(baselines.Length == 3 && baselines.Select(p => Text(p, "role")).ToHashSet(StringComparer.Ordinal).SetEquals(baselineRoles), "S4三基准保护集合不符。");
        foreach (var item in baselines)
        {
            var authorized = packages.Where(p => Text(p, "role") == Text(item, "role")).ToArray();
            Require(authorized.Length == 1 && Id(authorized[0], "id") == Id(item, "packageId") && !Flag(authorized[0], "executionAllowed")
                && Flag(item, "shaMatch") && Flag(item, "zeroTraces"), "S4基准保护或授权身份不符。");
        }
        var documents = LaunchListedFiles(root, authorization.GetProperty("documents"));
        var finalDocuments = LaunchListedFiles(root, protection.GetProperty("scopeAndAppendixDocsUnchanged"));
        Require(documents.Keys.ToHashSet(StringComparer.Ordinal).SetEquals([P("scopeDocument"), P("authorizationDocument")])
            && documents.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(finalDocuments.Keys), "S4范围文档集合不符。");
        foreach (string role in new[] { "scopeDocument", "authorizationDocument" })
        {
            LaunchMatchReference(documents[P(role)], files[role]);
            Require(Flag(finalDocuments[P(role)], "shaMatch") && Flag(finalDocuments[P(role)], "bytesMatch"), "S4授权文档保护不符。");
        }
        Require(Number(protection, "runtimeBeforeCount") == oldFiles.Count && Number(protection, "runtimeMissingCount") == 0 && Number(protection, "runtimeLengthChangedCount") == 0
            && protection.GetProperty("runtimeMissing").GetArrayLength() == 0 && protection.GetProperty("runtimeLengthChanged").GetArrayLength() == 0
            && Flag(protection, "gitHeadUnchanged") && Text(protection, "gitHeadBefore") == Text(protection, "gitHeadNow")
            && LaunchTime(protection, "checkedAtBeijing") >= finished, "S4最终保护或时间不符。");
    }

    private static string LaunchRelativePath(string root, string path)
    {
        Require(!Path.IsPathRooted(path), "证据引用必须是工程相对路径。");
        string normalized = path.Replace('\\', '/');
        string relative = Path.GetRelativePath(root, Within(root, path)).Replace('\\', '/');
        Require(normalized == relative && !normalized.Contains(':') && !normalized.Contains('\n') && !normalized.Contains('\r'), "证据路径不是规范相对路径。");
        return relative;
    }
    private static Dictionary<string, JsonElement> LaunchListedFiles(string root, JsonElement list)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in list.EnumerateArray())
            Require(result.TryAdd(LaunchRelativePath(root, Text(entry, "path")), entry), "证据清单包含重复路径。");
        return result;
    }
    private static void LaunchMatchReference(JsonElement reference, GcuLaunchFailureFile file) =>
        Require(reference.GetProperty("bytes").GetInt64() == file.Bytes && Text(reference, "sha256") == file.Sha256, "清单原件摘要或长度不符：" + file.Role);
    private static DateTimeOffset LaunchTime(JsonElement record, string name) => DateTimeOffset.Parse(Text(record, name), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
}
