using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static partial class GcuLaunchFailureTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(LaunchFailureCliRejectsIncompleteEvidence), ControllerFixture.Case(LaunchFailureCliRejectsIncompleteEvidence)),
        (nameof(LaunchFailureReviewAllowsOnlyExplicitVerifiedHistory), ControllerFixture.Case(LaunchFailureReviewAllowsOnlyExplicitVerifiedHistory)),
        (nameof(LaunchFailureRejectsContradictions), () => LaunchFailureRejectsContradictions().WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult()),
        (nameof(LaunchFailureReviewRevokesAndDoesNotHideOtherFailures), ControllerFixture.Case(LaunchFailureReviewRevokesAndDoesNotHideOtherFailures)),
        (nameof(LaunchFailureRejectsReceiptMutationAndIncompleteWrites), ControllerFixture.Case(LaunchFailureRejectsReceiptMutationAndIncompleteWrites)),
        (nameof(LaunchFailureNeverMasksWrittenFailure), ControllerFixture.Case(LaunchFailureNeverMasksWrittenFailure)),
        (nameof(LaunchFailureRejectsUnexpectedLaunchFiles), ControllerFixture.Case(LaunchFailureRejectsUnexpectedLaunchFiles)),
        (nameof(LaunchFailureBindsRunnerPreparedAfterSnapshot), ControllerFixture.Case(LaunchFailureBindsRunnerPreparedAfterSnapshot)),
        (nameof(LaunchFailureCannotBorrowIndependentRecovery), ControllerFixture.Case(LaunchFailureCannotBorrowIndependentRecovery))
        ,(nameof(S4LaunchFailureReviewAndLegacyCoexist), () => S4LaunchFailureReviewAndLegacyCoexist().WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult())
        ,(nameof(S4LaunchFailureRejectsEvidenceContradictions), () => S4LaunchFailureRejectsEvidenceContradictions().WaitAsync(TimeSpan.FromSeconds(30)).GetAwaiter().GetResult())
        ,(nameof(S4LaunchFailureRejectsReviewMutation), () => S4LaunchFailureRejectsReviewMutation().WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult())
        ,(nameof(S4LaunchFailureRejectsSwappedDocumentRoles), ControllerFixture.Case(S4LaunchFailureRejectsSwappedDocumentRoles))
        ,.. PfCases
    ];

    private static async Task LaunchFailureCliRejectsIncompleteEvidence()
    {
        string root = Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-launch-preflight-s4-20261208/fixtures/launch-history-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var output = new StringWriter();
        TestAssert.Equal<int?>(1, await BlenderGcuDiagnostic.RunHistoryCommandAsync(
            ["--check-gcu-launch-failure", Guid.NewGuid().ToString("D"), new string('A', 64), "missing.json"], root, output));
        TestAssert.True(!JsonNode.Parse(output.ToString())!["eligible"]!.GetValue<bool>());
        TestAssert.Equal<int?>(2, await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--record-gcu-launch-failure"], root, new StringWriter()));
    }

    private static async Task LaunchFailureReviewAllowsOnlyExplicitVerifiedHistory()
    {
        foreach (int power in new[] { 60, 75 })
        {
            var f = new Fixture(power);
            var hashes = f.Paths.Values.ToDictionary(p => p, p => Hash(f.Full(p)));
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
            var (code, check) = await f.Command();
            TestAssert.Equal<int?>(0, code);
            TestAssert.True(check["eligible"]!.GetValue<bool>());
            TestAssert.Equal("pre_control_launch_failure", check["classification"]!.GetValue<string>());
            TestAssert.True(!File.Exists(f.Review));
            TestAssert.Equal<int?>(0, (await f.Command(record: true, digest: check["evidenceDigest"]!.GetValue<string>())).Code);
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
            TestAssert.Equal<int?>(1, (await f.Command(record: true, digest: check["evidenceDigest"]!.GetValue<string>())).Code);
            foreach (var pair in hashes) TestAssert.Equal(pair.Value, Hash(f.Full(pair.Key)));
            TestAssert.Equal("launch_failed", f.Read("completion")["status"]!.GetValue<string>());
            TestAssert.True(!File.ReadAllText(f.Review).Contains("cleanupConfirmed", StringComparison.Ordinal));
        }
    }

    private static async Task LaunchFailureRejectsContradictions()
    {
        foreach (string fault in new[] { "results", "staging", "common", "stderr", "stdout", "exitTime", "pid", "verify", "version", "source", "runner", "runtime", "originals", "protected", "duplicate", "duplicateJson", "escape", "unknown", "missing", "digest" })
        {
            var f = new Fixture(60);
            if (fault == "results") Directory.CreateDirectory(f.Full($".tools/gcu-pl1-control/results/{f.Id:N}"));
            if (fault == "staging") Directory.CreateDirectory(f.Full($"outputs/cpu-gpu/staging/{f.Id:N}"));
            if (fault == "common") Write(f.Full($"outputs/cpu-gpu/{f.Id:D}.json"), new { runId = f.Id });
            if (fault == "stderr") File.AppendAllText(f.Full(f.Paths["stderr"]), "error");
            if (fault == "stdout") f.Mutate("stdout", n => n["status"] = "completed");
            if (fault == "exitTime") f.Mutate("exit", n => n["atUtc"] = "2000-01-01T00:00:00Z");
            if (fault == "pid") f.Mutate("wrapperExit", n => n["wrapperPid"] = 999);
            if (fault == "verify") f.Mutate("verification", n => n["packageId"] = Guid.NewGuid());
            if (fault == "version") f.Mutate("package", n => n["schemaVersion"] = 2);
            if (fault == "source") File.AppendAllText(f.Full(f.Paths.First(p => p.Key.StartsWith("source:", StringComparison.Ordinal)).Value), "\n# drift");
            if (fault == "runner") File.AppendAllText(f.Full(f.Paths["runner"]), "\nRemove-Item anything");
            if (fault == "runtime") f.Mutate("runtimeBefore", n => { n["files"]!.AsArray().Add(new JsonObject { ["path"] = $".tools/gcu-pl1-control/results/{f.Id:N}/started.once", ["bytes"] = 1 }); n["count"] = 3; });
            if (fault == "originals") f.Mutate("originals", n => n["files"]!.AsArray().RemoveAt(0));
            if (fault == "protected") f.Mutate("protectionFinal", n => n["changed"]!.AsArray().Add(new JsonObject { ["path"] = f.Paths["package"] }));
            if (fault == "missing") File.Move(f.Full(f.Paths["exit"]), f.Full(f.Paths["exit"]) + ".removed");
            f.Refresh();
            if (fault == "duplicateJson")
            {
                string manifest = File.ReadAllText(f.Manifest);
                File.WriteAllText(f.Manifest, manifest[..^1] + ",\"schemaVersion\":1}");
            }
            if (fault is "duplicate" or "escape" or "unknown")
            {
                var manifest = JsonNode.Parse(File.ReadAllText(f.Manifest))!;
                if (fault == "duplicate") manifest["files"]!.AsArray().Add(manifest["files"]![0]!.DeepClone());
                if (fault == "escape") manifest["files"]![0]!["path"] = "../outside.json";
                if (fault == "unknown") manifest["files"]![0]!["role"] = "approved";
                Write(f.Manifest, manifest);
            }
            var result = await f.Command(record: fault == "digest", digest: new string('F', 64));
            TestAssert.Equal<int?>(1, result.Code);
            TestAssert.True(!File.Exists(f.Review));
        }
    }

    private static async Task LaunchFailureReviewRevokesAndDoesNotHideOtherFailures()
    {
        var f = new Fixture(60); var check = await f.Command();
        TestAssert.Equal<int?>(0, check.Code);
        TestAssert.Equal<int?>(0, (await f.Command(true, check.Value["evidenceDigest"]!.GetValue<string>())).Code);
        string moved = f.Review + ".withdrawn";
        File.Move(f.Review, moved);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        File.Move(moved, f.Review);
        var other = new Fixture(75, f.Root);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        var otherCheck = await other.Command();
        TestAssert.Equal<int?>(0, (await other.Command(true, otherCheck.Value["evidenceDigest"]!.GetValue<string>())).Code);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
        Directory.CreateDirectory(f.Full($".tools/gcu-pl1-control/results/{f.Id:N}"));
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
    }

    private static async Task LaunchFailureRejectsReceiptMutationAndIncompleteWrites()
    {
        foreach (string fault in new[] { "source", "identity", "duplicate", "partial", "orphan" })
        {
            var f = new Fixture(60); var check = await f.Command();
            TestAssert.Equal<int?>(0, (await f.Command(true, check.Value["evidenceDigest"]!.GetValue<string>())).Code);
            if (fault == "source") File.AppendAllText(f.Full(f.Paths["runner"]), "# changed");
            else if (fault == "partial") File.WriteAllText(f.Review, "{");
            else if (fault == "orphan") Directory.Move(Path.GetDirectoryName(f.Review)!, f.Full($".tools/gcu-pl1-control/launch-failure-reviews/{Guid.NewGuid():N}"));
            else
            {
                var receipt = JsonNode.Parse(File.ReadAllText(f.Review))!;
                if (fault == "identity") receipt["sourceRunId"] = Guid.NewGuid();
                else receipt["files"]!.AsArray().Add(receipt["files"]![0]!.DeepClone());
                Write(f.Review, receipt);
            }
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        }
    }

    private static async Task LaunchFailureNeverMasksWrittenFailure()
    {
        var f = new Fixture(60); var check = await f.Command();
        TestAssert.Equal<int?>(0, (await f.Command(true, check.Value["evidenceDigest"]!.GetValue<string>())).Code);
        var written = new GcuDiagnosticHistoryTests.Files(f.Root);
        written.Package(2); written.Complete(cpu: true, recoveryUnconfirmed: true);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        TestAssert.True((await GcuDiagnosticHistory.ReadCpuAsync(f.Root, written.Id, Hash(written.PackagePath), default)).Validation.RecoverySafe == false);
    }

    private static async Task LaunchFailureCannotBorrowIndependentRecovery()
    {
        foreach (bool reviewed in new[] { false, true })
        {
            var f = new Fixture(60);
            if (reviewed)
            {
                var check = await f.Command();
                TestAssert.Equal<int?>(0, (await f.Command(true, check.Value["evidenceDigest"]!.GetValue<string>())).Code);
                TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
            }
            Guid checkId = Guid.NewGuid();
            string directory = f.Full($".tools/gcu-pl1-control/recovery-packages/{checkId:N}");
            Write(Path.Combine(directory, "package.json"), new { schemaVersion = 2, kind = "independent_recovery", checkId, sourceRunId = f.Id,
                appliedPl1 = 60, status = "prepared", executed = false });
            File.WriteAllText(Path.Combine(directory, "launch.once"), DateTimeOffset.UtcNow.ToString("O"));
            string? reason = await GcuDiagnosticHistory.CheckAsync(f.Root, default);
            TestAssert.True(reason is not null);
            if (reviewed) TestAssert.True(reason?.Contains("启动前失败处置不能混用独立恢复记录", StringComparison.Ordinal) == true);
        }
    }

    private static async Task LaunchFailureRejectsUnexpectedLaunchFiles()
    {
        foreach (string role in new[] { "package", "exit", "environment", "nestedEnvironment" })
        {
            var f = new Fixture(60);
            string directory = Path.GetDirectoryName(f.Full(f.Paths[role is "environment" or "nestedEnvironment" ? "exit" : role]))!;
            string path = role switch { "environment" => "TEMP/unexpected.json", "nestedEnvironment" => "LOCALAPPDATA/Microsoft/Windows/Caches/unexpected.json", _ => "unexpected.json" };
            Write(Path.Combine(directory, path), new { stage = "unknown" });
            TestAssert.Equal<int?>(1, (await f.Command()).Code);
        }
    }

    private static async Task LaunchFailureBindsRunnerPreparedAfterSnapshot()
    {
        var f = new Fixture(60);
        f.Mutate("protectedBefore", n =>
        {
            var files = n["files"]!.AsArray();
            files.Remove(files.Single(item => item!["path"]!.GetValue<string>() == f.Paths["runner"]));
            n["count"] = files.Count;
        });
        f.Mutate("protectionFinal", n => { n["count"] = 4; n["unchanged"] = 4; });
        f.Refresh();
        TestAssert.Equal<int?>(0, (await f.Command()).Code);
        File.AppendAllText(f.Full(f.Paths["runner"]), "# changed");
        f.Mutate("runnerCheck", n => n[0]!["scriptSha256"] = Hash(f.Full(f.Paths["runner"])));
        f.Refresh();
        TestAssert.Equal<int?>(1, (await f.Command()).Code);
    }

    internal static void Write(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(value), new UTF8Encoding(false));
    }
    internal static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    private static async Task S4LaunchFailureReviewAndLegacyCoexist()
    {
        foreach (int power in new[] { 60, 75 })
        {
            var old = new Fixture(60);
            var oldCheck = await old.Command();
            TestAssert.Equal<int?>(0, oldCheck.Code);
            TestAssert.Equal<int?>(0, (await old.Command(true, oldCheck.Value["evidenceDigest"]!.GetValue<string>())).Code);
            string oldHash = Hash(old.Review);
            var f = new Fixture(power, old.Root, s4: true);
            var check = await f.Command();
            TestAssert.Equal<int?>(0, check.Code);
            TestAssert.Equal("s4-monster-pre-control-v1", check.Value["sourceRuleVersion"]!.GetValue<string>());
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
            TestAssert.Equal<int?>(0, (await f.Command(true, check.Value["evidenceDigest"]!.GetValue<string>())).Code);
            TestAssert.Equal("s4-monster-pre-control-v1", JsonNode.Parse(File.ReadAllText(f.Review))!["sourceRuleVersion"]!.GetValue<string>());
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
            TestAssert.Equal(oldHash, Hash(old.Review));
            File.Move(f.Review, f.Review + ".withdrawn");
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        }
    }

    private static async Task S4LaunchFailureRejectsEvidenceContradictions()
    {
        foreach (string fault in new[] { "script", "line", "exception", "stage", "category", "missingError", "extraError", "runner", "source",
            "closeout", "originals", "protection", "baselineRole", "candidateRole", "crossRun", "results", "runtimeControl", "runtimeLength",
            "time", "reviewTime", "duplicateRole", "unknownRole", "missingRole", "extraEnvironment", "baselineRuntime", "authorization", "documents" })
        {
            var f = new Fixture(75, s4: true);
            if (fault is "script" or "line" or "exception" or "stage" or "category" or "missingError" or "extraError")
            {
                f.Mutate("completion", n =>
                {
                    if (fault == "missingError") n.AsObject().Remove("launchError");
                    else if (fault == "script") n["launchError"]!["scriptFile"] = "FieldSession.ps1";
                    else if (fault == "line") n["launchError"]!["lineNumber"] = 38;
                    else if (fault == "exception") n["launchError"]!["exceptionType"] = "System.Exception";
                    else if (fault == "stage") n["launchError"]!["stage"] = "prepare";
                    else if (fault == "category") n["launchError"]!["category"] = "failed";
                    else n["launchError"]!["preflightCode"] = "requires_admin";
                });
                Write(f.Full(f.Paths["stdout"]), f.Read("completion"));
                f.Mutate("stageCloseout", n => n["launchError"] = f.Read("completion")["launchError"]?.DeepClone());
                f.SyncOriginals();
            }
            if (fault == "runner") File.AppendAllText(f.Full(f.Paths["runner"]), "\n# changed");
            if (fault == "source") File.AppendAllText(f.Full(f.Paths.First(p => p.Key.StartsWith("source:", StringComparison.Ordinal)).Value), "\n# changed");
            if (fault == "closeout") f.Mutate("stageCloseout", n => n["staticBoundary"]!["reachedSessionRunOrMqttOrPl1WriteOrWorker"] = true);
            if (fault == "originals") f.Mutate("stageCloseout", n => n["originals"]!.AsArray().RemoveAt(0));
            if (fault == "protection") f.Mutate("protectionFinal", n => n["baselines"]![0]!["zeroTraces"] = false);
            if (fault == "baselineRole") f.Mutate("authorization", n => n["packages"]![1]!["role"] = "candidate75");
            if (fault == "candidateRole") f.Mutate("authorization", n => n["packages"]![0]!["role"] = "monster60-candidate");
            if (fault == "crossRun") f.Mutate("intent", n => n["runId"] = Guid.NewGuid());
            if (fault == "results") Directory.CreateDirectory(f.Full($".tools/gcu-pl1-control/results/{f.Id:N}"));
            if (fault == "runtimeControl") f.Mutate("runtimeBefore", n => n.AsArray().Add(new JsonObject { ["path"] = $".tools/gcu-pl1-control/results/{f.Id:N}/started.once", ["length"] = 1 }));
            if (fault == "runtimeLength") f.Mutate("runtimeBefore", n => n[0]!["length"] = 1);
            if (fault == "time") f.Mutate("wrapperExit", n => n["finishedAtBeijing"] = "2000-01-01T00:00:00Z");
            if (fault == "reviewTime") f.Mutate("protectionFinal", n => n["checkedAtBeijing"] = "2000-01-01T00:00:00Z");
            if (fault == "extraEnvironment") Write(f.Full(Path.GetDirectoryName(f.Paths["exit"]) + "/TEMP/extra.json"), new { unknown = true });
            if (fault == "baselineRuntime") f.Mutate("baselinePackage", n => n["runtime"] = new JsonObject { ["different"] = true });
            if (fault == "authorization") f.Mutate("authorization", n => n["retryAllowed"] = true);
            if (fault == "documents") f.Mutate("protectionFinal", n => n["scopeAndAppendixDocsUnchanged"]![0]!["shaMatch"] = false);
            f.Refresh();
            if (fault is "duplicateRole" or "unknownRole" or "missingRole")
            {
                var manifest = JsonNode.Parse(File.ReadAllText(f.Manifest))!;
                if (fault == "duplicateRole") manifest["files"]!.AsArray().Add(manifest["files"]![0]!.DeepClone());
                if (fault == "unknownRole") manifest["files"]![0]!["role"] = "approved";
                if (fault == "missingRole") manifest["files"]!.AsArray().RemoveAt(0);
                Write(f.Manifest, manifest);
            }
            var result = await f.Command();
            if (result.Code != 1) throw new InvalidOperationException("S4 accepted contradiction: " + fault);
            TestAssert.Equal("blocked", result.Value["classification"]!.GetValue<string>());
            TestAssert.True(!File.Exists(f.Review));
        }
    }

    private static async Task S4LaunchFailureRejectsReviewMutation()
    {
        foreach (string fault in new[] { "rule", "digest", "time", "run" })
        {
            var f = new Fixture(75, s4: true); var check = await f.Command();
            TestAssert.Equal<int?>(0, check.Code);
            TestAssert.Equal<int?>(0, (await f.Command(true, check.Value["evidenceDigest"]!.GetValue<string>())).Code);
            var review = JsonNode.Parse(File.ReadAllText(f.Review))!;
            if (fault == "rule") review["sourceRuleVersion"] = "g60-monster-pre-control-v1";
            if (fault == "digest") review["evidenceDigest"] = new string('A', 64);
            if (fault == "time") review["reviewedAtUtc"] = "2000-01-01T00:00:00Z";
            if (fault == "run") review["sourceRunId"] = Guid.NewGuid();
            Write(f.Review, review);
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        }
    }

    private static async Task S4LaunchFailureRejectsSwappedDocumentRoles()
    {
        var f = new Fixture(75, s4: true); var check = await f.Command();
        TestAssert.Equal<int?>(0, check.Code);
        var manifest = JsonNode.Parse(File.ReadAllText(f.Manifest))!;
        var scope = manifest["files"]!.AsArray().Single(n => n!["role"]!.GetValue<string>() == "scopeDocument")!;
        var authorization = manifest["files"]!.AsArray().Single(n => n!["role"]!.GetValue<string>() == "authorizationDocument")!;
        scope["role"] = "authorizationDocument"; authorization["role"] = "scopeDocument";
        Write(f.Manifest, manifest);
        TestAssert.Equal<int?>(1, (await f.Command()).Code);
        f.Refresh();
        TestAssert.Equal<int?>(0, (await f.Command(true, check.Value["evidenceDigest"]!.GetValue<string>())).Code);
        var review = JsonNode.Parse(File.ReadAllText(f.Review))!;
        scope = review["files"]!.AsArray().Single(n => n!["role"]!.GetValue<string>() == "scopeDocument")!;
        authorization = review["files"]!.AsArray().Single(n => n!["role"]!.GetValue<string>() == "authorizationDocument")!;
        scope["role"] = "authorizationDocument"; authorization["role"] = "scopeDocument";
        Write(f.Review, review);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
    }

    private sealed class Fixture
    {
        public readonly Guid Id = Guid.NewGuid();
        public readonly string Root;
        public readonly Dictionary<string, string> Paths = new(StringComparer.Ordinal);
        public string Manifest => Full($"fixture/{Id:N}/manifest.json");
        public string Review => Full($".tools/gcu-pl1-control/launch-failure-reviews/{Id:N}/review.json");
        public string Full(string path) => Path.Combine(Root, path);
        public JsonNode Read(string role) => JsonNode.Parse(File.ReadAllText(Full(Paths[role])))!;
        public void Mutate(string role, Action<JsonNode> change) { var n = Read(role); change(n); Write(Full(Paths[role]), n); }
        private object Ref(string role) { string p = Paths[role]; return new { path = p, bytes = new FileInfo(Full(p)).Length, sha256 = Hash(Full(p)) }; }
        private void Put(string role, string path, object value) { Paths.Add(role, path); Write(Full(path), value); }
        private static string Time(int n) => new DateTimeOffset(2026, 12, 7, 1, 0, 0, TimeSpan.Zero).AddSeconds(n).ToString("O");

        public Fixture(int power, string? root = null, bool s4 = false)
        {
            Root = root ?? Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-launch-preflight-s4-20261208/fixtures/launch-history-tests", Guid.NewGuid().ToString("N"));
            string pkg = $".tools/gcu-pl1-control/packages/{Id:N}", launch = $".tools/gcu-pl1-control/evidence/monster-launch/{Id:N}";
            foreach (string name in new[] { "TEMP", "TMP", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "DOTNET_CLI_HOME", "XDG_CACHE_HOME", "XDG_CONFIG_HOME" })
                Directory.CreateDirectory(Full(launch + "/" + name));
            Directory.CreateDirectory(Full(launch + "/LOCALAPPDATA/Microsoft/Windows/Caches"));
            string acceptance = $".tools/fixture-{Id:N}/acceptance", run = acceptance + $"/{power}w";
            var source = JsonNode.Parse(File.ReadAllText(Path.Combine(JsonStore.AllowedWorkspaceRoot, "src/PerformanceTuner.Core/GcuLaunchFailureSources.json")))!;
            if (s4) source = new JsonObject { ["sources"] = JsonNode.Parse(File.ReadAllText(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-launch-preflight-s4-20261208/source-archive-check.json"))) };
            foreach (var item in source["sources"]!.AsArray())
            {
                string input = item!["inputPath"]!.GetValue<string>(), path = $"fixture/{Id:N}/sources/" + input;
                Directory.CreateDirectory(Path.GetDirectoryName(Full(path))!);
                File.Copy(Path.Combine(JsonStore.AllowedWorkspaceRoot, s4 ? ".tools/gcu-launch-preflight-s4-20261208/sources" : ".tools/gcu-launch-history-20261207/sources", input), Full(path));
                Paths.Add("source:" + input, path);
            }
            var inputs = source["sources"]!.AsArray().Select(n => new { path = n!["inputPath"]!.GetValue<string>(), sha256 = n["sha256"]!.GetValue<string>() }).ToArray();
            var scope = new { kind = $"cpu_gaming{power}_monster_probe_v1", operatingMode = 1, profileIndex = 0, applyPl1 = power, restorePl1 = 80,
                scenes = new[] { "monster" }, outerSuites = 1, internalWarmups = 1, fullAttempts = 1, afterBeginMilliseconds = 5000, totalMilliseconds = 20000,
                energyIntervalMilliseconds = 250, maximumStartingTemperatureCelsius = 80, instantStopTemperatureCelsius = 95, sustainedTemperatureCelsius = 90,
                sustainedDurationMilliseconds = 10000, load = true, openOfficialUi = false, serviceMaySaveOfficialProfileAndLogs = true, formalEligible = false };
            Guid baseline = Guid.NewGuid();
            Put("package", pkg + "/package.json", new { schemaVersion = 3, packageId = Id, status = "prepared", executed = false, inputKind = "field_diagnostic", files = inputs, scope });
            Put("baselinePackage", $".tools/gcu-pl1-control/packages/{baseline:N}/package.json", new { schemaVersion = 3, packageId = baseline, status = "prepared", executed = false, inputKind = "field_diagnostic", files = inputs, scope });
            string sha = Hash(Full(Paths["package"]));
            Put("launch", pkg + "/launch.once", 0); File.WriteAllText(Full(Paths["launch"]), Time(3));
            Put("completion", pkg + "/launch-completion.json", new { packageId = Id, status = "launch_failed", runPath = (string?)null });
            Put("stdout", launch + "/run.stdout.json", Read("completion"));
            Put("exit", launch + "/exit.json", new { exitCode = 1, atUtc = Time(4) });
            Put("launchIntent", launch + "/launch-intent.json", new { packageId = Id, sha256 = sha, atUtc = Time(2) });
            Put("verification", launch + "/verification.json", new { schemaVersion = 1, status = "verified", executed = false, packageId = Id, sha256 = sha, baselinePackageId = baseline, baselineSha256 = Hash(Full(Paths["baselinePackage"])), inputCount = inputs.Length });
            Put("stderr", launch + "/run.stderr.txt", 0); File.WriteAllText(Full(Paths["stderr"]), "");
            Put("scopeDocument", $"docs/fixture-{Id:N}-packages.md", new { purpose = "offline synthetic scope" });
            Put("authorizationDocument", $"docs/fixture-{Id:N}-scope.md", new { purpose = "offline synthetic scope" });
            Put("intent", run + "/run-intent.json", new { runId = Id, sha256 = sha, startedAtUtc = Time(0), ordinaryPermission = true, singleAttempt = true, scope = Paths["scopeDocument"] });
            Put("wrapperProcess", run + "/wrapper-process.json", new { runId = Id, wrapperPid = 100, launcherPid = 101, startedAtUtc = Time(1), ordinaryPermission = true, hidden = true });
            Put("wrapperExit", run + "/wrapper-exit.json", new { runId = Id, wrapperPid = 100, exitCode = 1, finishedAtUtc = Time(5) });
            foreach (string role in new[] { "wrapperStdout", "wrapperStderr" }) { Put(role, run + (role == "wrapperStdout" ? "/wrapper.stdout.txt" : "/wrapper.stderr.txt"), 0); File.WriteAllText(Full(Paths[role]), ""); }
            string old = Path.Combine(JsonStore.AllowedWorkspaceRoot, $".tools/gcu-matched-fan-package-20261207/acceptance/{power}w/Run-Once.ps1");
            string runner = File.ReadAllText(old);
            var oldRoles = JsonNode.Parse(File.ReadAllText(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-matched-fan-package-20261207/acceptance/runner-check.json")))!.AsArray().Single(n => n!["stage"]!.GetValue<string>() == $"{power}w")!;
            runner = runner.Replace(oldRoles["runId"]!.GetValue<string>(), Id.ToString("D"), StringComparison.Ordinal).Replace(oldRoles["sha256"]!.GetValue<string>(), sha, StringComparison.Ordinal)
                .Replace("docs/gcu-monster-60-75-matched-fan-packages-2026-12-07.md", Paths["scopeDocument"], StringComparison.Ordinal);
            Paths.Add("runner", run + "/Run-Once.ps1"); File.WriteAllText(Full(Paths["runner"]), runner, new UTF8Encoding(false));
            Put("runnerCheck", acceptance + "/runner-check.json", new[] { new { stage = $"{power}w", runId = Id, sha256 = sha, path = Paths["runner"], scriptSha256 = Hash(Full(Paths["runner"])), syntaxErrors = 0, gaming60 = power == 60, rootDepth = 4, singleCreateNewIntent = true } });
            string[] originals = ["package", "launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification", "intent", "wrapperExit", "wrapperProcess", "wrapperStderr", "wrapperStdout"];
            Put("originals", run + "/run-originals.json", new { runId = Id, recordedAtBeijing = Time(7), count = 13, files = originals.Select(Ref).ToArray() });
            Put("processCloseout", run + "/process-closeout.json", new { checkedAtBeijing = Time(6), count = 0, processes = Array.Empty<object>(), knownPids = new[] { 100, 101 }, noProcessTerminated = true });
            string[] roots = [".tools/gcu-pl1-control/packages", ".tools/gcu-pl1-control/results", ".tools/gcu-pl1-control/evidence", ".tools/gcu-pl1-control/recovery-packages", ".tools/gcu-pl1-control/recovery-checks", ".tools/blender/results", "outputs/cpu-gpu", ".tools/main-measurement-2026-11-20/gpu-calibration/results"];
            Put("runtimeBefore", acceptance + "/runtime-files-before.json", new { recordedAtBeijing = Time(-3), roots, count = 2, files = new[] { Ref("package"), Ref("baselinePackage") } });
            Put("runtimeAfter", acceptance + "/new-runtime-files.json", new { checkedAtBeijing = Time(8), priorCount = 2, currentCount = 9, newCount = 7,
                newFiles = new[] { "launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification" }.Select(Ref).ToArray(), missing = Array.Empty<object>(), priorLengthChanges = Array.Empty<object>(), unexpected = Array.Empty<object>() });
            Put("protectedBefore", acceptance + "/protected-before.json", new { recordedAtBeijing = Time(-3), count = 5, files = new[] { "package", "baselinePackage", "runner", "scopeDocument", "authorizationDocument" }.Select(Ref).ToArray(), allowedChanges = Array.Empty<string>() });
            var packages = new[] { new { role = "candidate" + power, id = Id, path = Paths["package"], sha256 = sha, applyPl1 = power, executionAllowed = true }, new { role = "baseline" + power, id = baseline, path = Paths["baselinePackage"], sha256 = Hash(Full(Paths["baselinePackage"])), applyPl1 = power, executionAllowed = false } };
            Put("authorization", acceptance + "/authorization.json", new { recordedAtBeijing = Time(-4), documents = new[] { Ref("scopeDocument"), Ref("authorizationDocument") }, packages, maxAttemptsPerCandidate = 1, retryAllowed = false });
            Put("protectionFinal", acceptance + "/protection-final.json", new { checkedAtBeijing = Time(9), count = 5, unchanged = 5, expectedChangedCount = 0, changed = Array.Empty<object>(), missing = Array.Empty<object>(), unexpected = Array.Empty<object>(), currentRunOriginalCount = 13, currentRunOriginalChanges = Array.Empty<object>(), packages, authorizedDocuments = new[] { Ref("scopeDocument"), Ref("authorizationDocument") } });
            if (s4) MakeS4(power, baseline, sha, acceptance);
            Refresh();
        }
        public void SyncOriginals() => Mutate("stageCloseout", n => n["originals"] = JsonSerializer.SerializeToNode(
            new[] { "package", "launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification", "intent", "wrapperExit" }.Select(Ref).ToArray()));
        private void MakeS4(int power, Guid baseline, string sha, string acceptance)
        {
            foreach (string role in new[] { "wrapperProcess", "wrapperStderr", "wrapperStdout", "originals", "processCloseout", "runtimeAfter", "runnerCheck", "protectedBefore" }) Paths.Remove(role);
            Paths["scopeDocument"] = "docs/gcu-monster-60-75-matched-fan-scope-2026-12-07.md";
            Paths["authorizationDocument"] = "docs/gcu-monster-60-75-matched-fan-packages-2026-12-08.md";
            foreach (string role in new[] { "scopeDocument", "authorizationDocument" }) Write(Full(Paths[role]), new { purpose = "offline synthetic scope" });
            string run = acceptance + $"/{power}w-foreground";
            var error = new { stage = "execute", category = "launch_failed", exceptionType = "System.Management.Automation.RuntimeException", scriptFile = "ConnectionIdentity.ps1", lineNumber = 37 };
            Write(Full(Paths["completion"]), new { packageId = Id, status = "launch_failed", runPath = (string?)null, launchError = error });
            Write(Full(Paths["stdout"]), Read("completion"));
            Paths["intent"] = run + "/run-intent.json";
            Write(Full(Paths["intent"]), new { runId = Id, sha256 = sha, startedAtBeijing = Time(0), ordinaryPermission = true, foregroundConsole = true, singleAttempt = true });
            Paths["wrapperExit"] = run + "/wrapper-exit.json";
            Write(Full(Paths["wrapperExit"]), new { runId = Id, exitCode = 1, finishedAtBeijing = Time(5), foregroundConsole = true });
            string actual = Path.Combine(JsonStore.AllowedWorkspaceRoot, $".tools/gcu-s4-deployment-20261208/acceptance/{power}w-foreground");
            var actualIntent = JsonNode.Parse(File.ReadAllText(Path.Combine(actual, "run-intent.json")))!;
            if (power == 60) Mutate("intent", n => n["replacesAborted"] = actualIntent["replacesAborted"]!.GetValue<string>());
            string template = File.ReadAllText(Path.Combine(actual, "Start-Foreground.ps1"))
                .Replace(actualIntent["runId"]!.GetValue<string>(), Id.ToString("D"), StringComparison.Ordinal)
                .Replace(actualIntent["sha256"]!.GetValue<string>(), sha, StringComparison.Ordinal);
            Paths["runner"] = run + "/Start-Foreground.ps1";
            File.WriteAllText(Full(Paths["runner"]), template, new UTF8Encoding(false));
            Put("stageCloseout", run + $"/stage{power}-closeout.json", new { recordedAtBeijing = Time(7), stage = power + "w", runId = Id,
                diagnosticKind = $"cpu_gaming{power}_monster_probe_v1", wrapperStartedAtBeijing = Time(0), launchOnceAtBeijing = Time(3), wrapperFinishedAtBeijing = Time(5),
                wrapperExitCode = 1, adminExitCode = 1, status = "launch_failed", runPath = (string?)null, launchError = error, runStdoutMatchesLaunchCompletion = true,
                staticBoundary = new { resultsDirAbsent = true, reachedSessionRunOrMqttOrPl1WriteOrWorker = false },
                absentControlArtifacts = new Dictionary<string, bool> { [$".tools/gcu-pl1-control/results/{Id:N}"] = true, [$"outputs/cpu-gpu/{Id:D}.json"] = true, [$"outputs/cpu-gpu/staging/{Id:N}"] = true },
                originals = Array.Empty<object>(), measurementDataProduced = false, retryOrRecoveryExecuted = false });
            SyncOriginals();
            Write(Full(Paths["runtimeBefore"]), new[] { new { path = Paths["package"], length = new FileInfo(Full(Paths["package"])).Length },
                new { path = $".tools/gcu-pl1-control/launch-failure-reviews/{Guid.NewGuid():N}/review.json", length = 100L },
                new { path = "outputs/prior-analysis.md", length = 100L } });
            var packages = new[] { new { role = $"monster{power}-candidate", id = Id, path = Paths["package"], sha256 = sha, applyPl1 = power, executionAllowed = true },
                new { role = $"monster{power}-baseline", id = baseline, path = Paths["baselinePackage"], sha256 = Hash(Full(Paths["baselinePackage"])), applyPl1 = power, executionAllowed = false },
                new { role = "app-baseline", id = Guid.NewGuid(), path = "fixture/unused-app.json", sha256 = new string('A', 64), applyPl1 = 75, executionAllowed = false },
                new { role = $"monster{(power == 60 ? 75 : 60)}-baseline", id = Guid.NewGuid(), path = "fixture/unused-monster.json", sha256 = new string('B', 64), applyPl1 = power == 60 ? 75 : 60, executionAllowed = false } };
            Write(Full(Paths["authorization"]), new { recordedAtBeijing = Time(-4), maxAttemptsPerCandidate = 1, retryAllowed = false,
                documents = new[] { Ref("scopeDocument"), Ref("authorizationDocument") }, packages });
            Write(Full(Paths["protectionFinal"]), new { checkedAtBeijing = Time(9), baselines = packages.Skip(1).Select(p => new { role = p.role, packageId = p.id, shaMatch = true, zeroTraces = true }).ToArray(),
                scopeAndAppendixDocsUnchanged = new[] { "scopeDocument", "authorizationDocument" }.Select(role => new { path = Paths[role], shaMatch = true, bytesMatch = true }).ToArray(),
                runtimeBeforeCount = 3, runtimeMissingCount = 0, runtimeLengthChangedCount = 0, runtimeMissing = Array.Empty<object>(), runtimeLengthChanged = Array.Empty<object>(),
                gitHeadUnchanged = true, gitHeadBefore = new string('A', 40), gitHeadNow = new string('A', 40) });
        }
        public void Refresh() => Write(Manifest, new { schemaVersion = 1, sourceRunId = Id, files = Paths.Where(p => File.Exists(Full(p.Value))).Select(p => new { role = p.Key, path = p.Value, bytes = new FileInfo(Full(p.Value)).Length, sha256 = Hash(Full(p.Value)) }).ToArray() });
        public async Task<(int? Code, JsonNode Value)> Command(bool record = false, string? digest = null)
        {
            var output = new StringWriter();
            string[] args = [record ? "--record-gcu-launch-failure" : "--check-gcu-launch-failure", Id.ToString("D"), Hash(Full(Paths["package"])), Manifest];
            if (record) args = [.. args, digest!];
            int? code = await BlenderGcuDiagnostic.RunHistoryCommandAsync(args, Root, output);
            return (code, string.IsNullOrWhiteSpace(output.ToString()) ? new JsonObject() : JsonNode.Parse(output.ToString())!);
        }
    }
}
