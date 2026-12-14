using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PerformanceTuner.Core.Tests;

internal static partial class GcuLaunchFailureTests
{
    private static IReadOnlyList<(string Name, Action Body)> PfCases =>
    [
        (nameof(PfLaunchFailureCheckRecordAndHistoryRevalidate), PfCase(PfLaunchFailureCheckRecordAndHistoryRevalidate)),
        (nameof(PfLaunchFailureReviewsCoexistWithG60AndS4), PfCase(PfLaunchFailureReviewsCoexistWithG60AndS4)),
        (nameof(PfLaunchFailureRejectsEveryArchivedSourceMutation), PfCase(PfLaunchFailureRejectsEveryArchivedSourceMutation)),
        (nameof(PfLaunchFailureRejectsChangedAuditScript), PfCase(PfLaunchFailureRejectsChangedAuditScript)),
        (nameof(PfLaunchFailureAllowsUnrelatedPreparedPackageAfterReview), PfCase(PfLaunchFailureAllowsUnrelatedPreparedPackageAfterReview)),
        (nameof(PfLaunchFailureRejectsForegroundTemplateOrLayout), PfCase(PfLaunchFailureRejectsForegroundTemplateOrLayout)),
        (nameof(PfLaunchFailureRejectsMissingExtraOrWrongErrorFields), PfCase(PfLaunchFailureRejectsMissingExtraOrWrongErrorFields)),
        (nameof(PfLaunchFailureRejectsAuthorizationAndConditionContradictions), PfCase(PfLaunchFailureRejectsAuthorizationAndConditionContradictions)),
        (nameof(PfLaunchFailureRejectsTimestampContradictions), PfCase(PfLaunchFailureRejectsTimestampContradictions)),
        (nameof(PfLaunchFailureRejectsBaselineInputRuntimeOrPowerMismatch), PfCase(PfLaunchFailureRejectsBaselineInputRuntimeOrPowerMismatch)),
        (nameof(PfLaunchFailureRejectsPackageAndPreflightCrossReferences), PfCase(PfLaunchFailureRejectsPackageAndPreflightCrossReferences)),
        (nameof(PfLaunchFailureRejectsRuntimeSnapshotAndAdditions), PfCase(PfLaunchFailureRejectsRuntimeSnapshotAndAdditions)),
        (nameof(PfLaunchFailureRejectsUnlistedRuntimeFile), PfCase(PfLaunchFailureRejectsUnlistedRuntimeFile)),
        (nameof(PfLaunchFailureRejectsOriginalAndManifestContradictions), PfCase(PfLaunchFailureRejectsOriginalAndManifestContradictions)),
        (nameof(PfLaunchFailureRejectsStageSafetyContradictions), PfCase(PfLaunchFailureRejectsStageSafetyContradictions)),
        (nameof(PfLaunchFailureRejectsDuplicateRecordAndWrongDigest), PfCase(PfLaunchFailureRejectsDuplicateRecordAndWrongDigest)),
        (nameof(PfLaunchFailureReviewUsesStageClosedAtUtc), PfCase(PfLaunchFailureReviewUsesStageClosedAtUtc)),
        (nameof(PfLaunchFailureRevokesChangedOrWithdrawnEvidence), PfCase(PfLaunchFailureRevokesChangedOrWithdrawnEvidence)),
        (nameof(PfLaunchFailureRejectsControlRecoveryOrCaptureEvidence), PfCase(PfLaunchFailureRejectsControlRecoveryOrCaptureEvidence)),
        (nameof(PfLaunchFailureNeverMasksOtherWrittenFailure), PfCase(PfLaunchFailureNeverMasksOtherWrittenFailure)),
        (nameof(PfDirect75CheckRecordAndHistoryRevalidate), PfCase(PfDirect75CheckRecordAndHistoryRevalidate)),
        (nameof(PfDirect75RejectsNativeIntentExitAndTimes), PfCase(PfDirect75RejectsNativeIntentExitAndTimes)),
        (nameof(PfDirect75RejectsExactRoleAndOriginalMismatches), PfCase(PfDirect75RejectsExactRoleAndOriginalMismatches)),
        (nameof(PfDirect75RejectsEverySourceMutation), PfCase(PfDirect75RejectsEverySourceMutation)),
        (nameof(PfDirect75RejectsErrorAndBaselineMismatches), PfCase(PfDirect75RejectsErrorAndBaselineMismatches)),
        (nameof(PfDirect75RejectsOld60ReducedTo31Roles), PfCase(PfDirect75RejectsOld60ReducedTo31Roles)),
        (nameof(PfDirect75RejectsSameRunCounterevidence), PfCase(PfDirect75RejectsSameRunCounterevidence)),
        (nameof(PfDirect75AllowsUnrelatedPackageWithoutMaskingOtherFailure), PfCase(PfDirect75AllowsUnrelatedPackageWithoutMaskingOtherFailure)),
        (nameof(PfDirect75RejectsWrongDigestAndDuplicateRecord), PfCase(PfDirect75RejectsWrongDigestAndDuplicateRecord)),
        (nameof(PfDirect75ReviewUsesNativeExitAtUtc), PfCase(PfDirect75ReviewUsesNativeExitAtUtc)),
        (nameof(PfDirect75RevokesChangedOrWithdrawnEvidence), PfCase(PfDirect75RevokesChangedOrWithdrawnEvidence))
    ];

    private static Action PfCase(Func<Task> body) => () => body().WaitAsync(TimeSpan.FromSeconds(60)).GetAwaiter().GetResult();

    private static async Task PfLaunchFailureCheckRecordAndHistoryRevalidate()
    {
        var f = new PfFixture();
        var before = f.Paths.Values.ToDictionary(path => path, path => Hash(f.Full(path)));
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException(check.Reason);
        TestAssert.Equal("pf-monster-pre-control-v1", check.SourceRuleVersion);
        TestAssert.Equal("pre_control_launch_failure", check.Classification);
        TestAssert.Equal(f.Id, check.SourceRunId);
        TestAssert.Equal(46, check.Files.Count);
        TestAssert.True(!File.Exists(f.Review));
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        var recorded = await f.Record(check.EvidenceDigest!);
        if (!recorded.Eligible) throw new InvalidOperationException(recorded.Reason);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
        foreach (var pair in before) TestAssert.Equal(pair.Value, Hash(f.Full(pair.Key)));
        var receipt = JsonNode.Parse(File.ReadAllText(f.Review))!;
        TestAssert.Equal("pf-monster-pre-control-v1", receipt["sourceRuleVersion"]!.GetValue<string>());
        TestAssert.True(DateTimeOffset.Parse(receipt["reviewedAtUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture)
            >= DateTimeOffset.Parse(f.Read("stageCloseout")["closedAtUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture));
        TestAssert.True(f.Read("protectionFinal")["checkedAtBeijing"] is null);
        TestAssert.True(f.Read("intent")["replacesAborted"] is null);
        TestAssert.Equal("launch_failed", f.Read("completion")["status"]!.GetValue<string>());
        TestAssert.True(f.Read("completion")["runPath"] is null);
        TestAssert.True(!receipt.AsObject().ContainsKey("recoveryConfirmed") && !receipt.AsObject().ContainsKey("cleanupConfirmed"));
    }

    private static async Task PfLaunchFailureReviewsCoexistWithG60AndS4()
    {
        string root = Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-launch-preflight-pf-20261210/fixtures", Guid.NewGuid().ToString("N"));
        var g60 = new Fixture(60, root);
        var oldCheck = await g60.Command();
        TestAssert.Equal<int?>(0, oldCheck.Code);
        TestAssert.Equal<int?>(0, (await g60.Command(true, oldCheck.Value["evidenceDigest"]!.GetValue<string>())).Code);
        var s4 = new Fixture(75, root, s4: true);
        var s4Check = await s4.Command();
        TestAssert.Equal<int?>(0, s4Check.Code);
        TestAssert.Equal<int?>(0, (await s4.Command(true, s4Check.Value["evidenceDigest"]!.GetValue<string>())).Code);
        string g60Hash = Hash(g60.Review), s4Hash = Hash(s4.Review);
        var pf = new PfFixture(root);
        var check = await pf.Check();
        if (!check.Eligible) throw new InvalidOperationException(check.Reason);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(root, default) is not null);
        TestAssert.True((await pf.Record(check.EvidenceDigest!)).Eligible);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(root, default) is null);
        TestAssert.Equal(g60Hash, Hash(g60.Review));
        TestAssert.Equal(s4Hash, Hash(s4.Review));
        TestAssert.Equal("g60-monster-pre-control-v1", JsonNode.Parse(File.ReadAllText(g60.Review))!["sourceRuleVersion"]!.GetValue<string>());
        TestAssert.Equal("s4-monster-pre-control-v1", JsonNode.Parse(File.ReadAllText(s4.Review))!["sourceRuleVersion"]!.GetValue<string>());
    }

    private static async Task PfLaunchFailureRejectsEveryArchivedSourceMutation()
    {
        string[] inputs = ["ConnectionIdentity.ps1", "CpuPackage.ps1", "CpuWork.ps1", "FieldPackage.ps1", "FieldSession.ps1", "FileFirmwareBoundary.ps1",
            "Invoke-GcuCpuDiagnostic.ps1", "Invoke-GcuMonsterProbe.ps1", "Invoke-GcuPl1Diagnostic.ps1", "MeasurementHistory.ps1", "OfflineFlow.ps1",
            "PersistentMqtt.ps1", "ProfileSnapshot.ps1", "RunEvidence.ps1", "SessionRunner.ps1", "SocketTransport.ps1", "Start-GcuMonsterProbe.ps1", "StatusWindow.ps1",
            "../gcu-readonly-state/MqttStatus.ps1", "../gcu-readonly-state/OffsetProbe.ps1", "../gcu-readonly-state/Preflight.ReadOnly.ps1", "../gcu-readonly-state/ReadOnlyState.ps1"];
        foreach (string input in inputs)
            await PfReject(input, f =>
            {
                string path = input.StartsWith("../", StringComparison.Ordinal) ? ".tools/" + input[3..] : ".tools/gcu-pl1-control/" + input;
                File.AppendAllText(f.Full(f.Paths["source:" + path]), "\n# synthetic source drift\n");
                foreach (string role in new[] { "package", "baselinePackage" })
                {
                    f.Mutate(role, n => n["files"]!.AsArray().Single(v => v!["path"]!.GetValue<string>() == path)!["sha256"] = Hash(f.Full(f.Paths["source:" + path])));
                    f.RebindPackage(role);
                }
            });
    }

    private static async Task PfLaunchFailureRejectsChangedAuditScript()
    {
        var f = new PfFixture();
        var before = await f.Check();
        if (!before.Eligible) throw new InvalidOperationException("pf positive setup: " + before.Reason);
        string script = f.Full(".tools/gcu-preflight-field-20261208/Audit-Failed60.ps1");
        byte[] bytes = await File.ReadAllBytesAsync(script);
        bytes[bytes.Length / 2] ^= 1;
        await File.WriteAllBytesAsync(script, bytes);
        var rejected = await f.Check();
        TestAssert.True(!rejected.Eligible);
        TestAssert.True(rejected.Reason.Contains("原件SHA-256不一致", StringComparison.Ordinal));
    }

    private static async Task PfLaunchFailureAllowsUnrelatedPreparedPackageAfterReview()
    {
        var f = new PfFixture();
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException("pf positive setup: " + check.Reason);
        var recorded = await f.Record(check.EvidenceDigest!);
        if (!recorded.Eligible) throw new InvalidOperationException("pf record setup: " + recorded.Reason);

        Guid futureId = Guid.NewGuid();
        var package = JsonNode.Parse(File.ReadAllText(f.Full(f.Paths["baselinePackage"])))!;
        package["packageId"] = futureId.ToString("D");
        string path = f.Full($".tools/gcu-pl1-control/packages/{futureId:N}/package.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, package.ToJsonString());

        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
    }

    private static async Task PfLaunchFailureRejectsForegroundTemplateOrLayout()
    {
        foreach (string fault in new[] { "changed-template", "four-parent-root", "acceptance-layout" })
            await PfReject(fault, f =>
            {
                string runner = File.ReadAllText(f.Full(f.Paths["runner"]));
                if (fault == "changed-template") runner += "\n# synthetic template drift\n";
                if (fault == "four-parent-root") runner = runner.Replace(".Parent.Parent.Parent.FullName", ".Parent.Parent.Parent.Parent.FullName", StringComparison.Ordinal);
                if (fault == "acceptance-layout") f.Paths["runner"] = ".tools/gcu-preflight-field-20261208/acceptance/60w-foreground/Start-Foreground.ps1";
                Directory.CreateDirectory(Path.GetDirectoryName(f.Full(f.Paths["runner"]))!);
                File.WriteAllText(f.Full(f.Paths["runner"]), runner, new UTF8Encoding(false));
                f.SyncOriginals();
            });
    }

    private static async Task PfLaunchFailureRejectsMissingExtraOrWrongErrorFields()
    {
        foreach (string field in new[] { "stage", "category", "exceptionType", "scriptFile", "lineNumber", "preflightCode" })
            await PfReject("missing-" + field, f => f.ChangeError(error => error.AsObject().Remove(field)));
        await PfReject("missing-launchError", f =>
        {
            f.Mutate("completion", n => n.AsObject().Remove("launchError"));
            Write(f.Full(f.Paths["stdout"]), f.Read("completion"));
            f.Mutate("stageCloseout", n => n.AsObject().Remove("launchError"));
            f.SyncOriginals();
        });
        foreach (var pair in new[]
        {
            ("stage", "prepare"), ("category", "failed"), ("exceptionType", "System.InvalidOperationException"),
            ("scriptFile", "FieldSession.ps1"), ("preflightCode", "requires_admin"), ("preflightCode", "unknown"), ("preflightCode", "OFFICIAL_UI_OPEN")
        }) await PfReject("wrong-" + pair.Item1 + "-" + pair.Item2, f => f.ChangeError(error => error[pair.Item1] = pair.Item2));
        await PfReject("s4-line-37", f => f.ChangeError(error => error["lineNumber"] = 37));
        await PfReject("string-line-number", f => f.ChangeError(error => error["lineNumber"] = "46"));
        await PfReject("extra-message", f => f.ChangeError(error => error["message"] = "synthetic extra field"));
    }

    private static async Task PfLaunchFailureRejectsAuthorizationAndConditionContradictions()
    {
        foreach (string flag in new[] { "noRetry", "foregroundByUser", "serviceOwnCDriveProfileAndLogWritesAllowed" })
            await PfReject("authorization-" + flag, f => f.Mutate("authorization", n => n[flag] = false));
        await PfReject("two-attempts", f => f.Mutate("authorization", n => n["maxAttemptsEach"] = 2));
        await PfReject("missing-60-authorization", f => f.Mutate("authorization", n => n["candidates"]!.AsArray().RemoveAt(0)));
        await PfReject("duplicate-authorization", f => f.Mutate("authorization", n => n["candidates"]!.AsArray().Add(n["candidates"]![0]!.DeepClone())));
        await PfReject("wrong-authorization-id", f => f.Mutate("authorization", n => n["candidates"]![0]!["packageId"] = Guid.NewGuid().ToString("D")));
        await PfReject("wrong-authorization-sha", f => f.Mutate("authorization", n => n["candidates"]![0]!["sha256"] = new string('F', 64)));
        await PfReject("conditions-not-user-confirmation", f => f.Mutate("conditions", n => n["source"] = "hardware_readback"));
        await PfReject("conditions-not-satisfied", f => f.Mutate("conditions", n => n["officialWindowClosed"] = false));
        await PfReject("conditions-upgrade-hardware", f => f.Mutate("conditions", n => n["hardwareFreshStateVerified"] = true));
    }

    private static async Task PfLaunchFailureRejectsTimestampContradictions()
    {
        foreach (string role in new[] { "authorization", "conditions" })
            await PfReject(role + "-after-start", f => f.Mutate(role, n => n["recordedAtUtc"] = f.At("intent", "startedAtBeijing", 1)));
        await PfReject("preflight-after-start", f => f.Mutate("preflight", n => n["checkedAtUtc"] = f.At("intent", "startedAtBeijing", 1)));
        await PfReject("admin-intent-before-wrapper", f => { f.Mutate("launchIntent", n => n["atUtc"] = f.At("intent", "startedAtBeijing", -1)); f.SyncOriginals(); });
        await PfReject("launch-before-admin-intent", f =>
        {
            string time = f.At("launchIntent", "atUtc", -1);
            File.WriteAllText(f.Full(f.Paths["launch"]), time);
            f.Mutate("stageCloseout", n => n["launchOnceUtc"] = time);
            f.SyncOriginals();
        });
        await PfReject("admin-exit-before-launch", f => { f.Mutate("exit", n => n["atUtc"] = f.At("stageCloseout", "launchOnceUtc", -1)); f.SyncOriginals(); });
        await PfReject("wrapper-exit-before-admin", f =>
        {
            string time = f.At("exit", "atUtc", -1);
            f.Mutate("wrapperExit", n => n["finishedAtBeijing"] = time);
            f.Mutate("stageCloseout", n => n["finishedAtBeijing"] = time);
            f.SyncOriginals();
        });
        await PfReject("closeout-before-finish", f => f.Mutate("stageCloseout", n => n["closedAtUtc"] = f.At("wrapperExit", "finishedAtBeijing", -1)));
        foreach (string field in new[] { "startedAtBeijing", "launchOnceUtc", "finishedAtBeijing" })
            await PfReject("stage-disagrees-" + field, f => f.Mutate("stageCloseout", n => n[field] = f.At("stageCloseout", field, 1)));
    }

    private static async Task PfLaunchFailureRejectsBaselineInputRuntimeOrPowerMismatch()
    {
        foreach (string fault in new[] { "runtime", "source-sha", "input-order", "scope" })
            await PfReject("baseline-" + fault, f =>
            {
                f.Mutate("baselinePackage", n =>
                {
                    if (fault == "runtime") n["runtime"]!["framework"] = ".NET incompatible";
                    if (fault == "source-sha") n["files"]![0]!["sha256"] = new string('F', 64);
                    if (fault == "scope") { n["scope"]!["kind"] = "cpu_gaming75_monster_probe_v1"; n["scope"]!["applyPl1"] = 75; }
                    if (fault == "input-order") { var files = n["files"]!.AsArray(); var first = files[0]!.DeepClone(); files.RemoveAt(0); files.Add(first); }
                });
                f.RebindPackage("baselinePackage");
            });
        await PfReject("pf-is-60w-only", f =>
        {
            foreach (string role in new[] { "package", "baselinePackage" })
            {
                f.Mutate(role, n => { n["scope"]!["kind"] = "cpu_gaming75_monster_probe_v1"; n["scope"]!["applyPl1"] = 75; });
                f.RebindPackage(role);
            }
        });
    }

    private static async Task PfLaunchFailureRejectsPackageAndPreflightCrossReferences()
    {
        await PfReject("missing-package-role", f => f.Mutate("packages", n => n.AsArray().RemoveAt(0)));
        await PfReject("duplicate-package-role", f => f.Mutate("packages", n => n[0]!["role"] = n[1]!["role"]!.DeepClone()));
        await PfReject("swapped-baseline-id", f => f.Mutate("packages", n => n[2]!["packageId"] = n[1]!["packageId"]!.DeepClone()));
        foreach (string role in new[] { "packages", "preflight", "stageCloseout" })
            await PfReject(role + "-wrong-sha", f => f.Mutate(role, n =>
            {
                var list = role == "packages" ? n.AsArray() : n["packages"]!.AsArray();
                list.Single(v => v!["role"]!.GetValue<string>() == "monster60-baseline")!["sha256"] = new string('F', 64);
            }));
        await PfReject("preflight-duplicate-role", f => f.Mutate("preflight", n => n["packages"]![0]!["role"] = n["packages"]![1]!["role"]!.DeepClone()));
        await PfReject("preflight-candidate-started", f => f.Mutate("preflight", n => n["packages"]![3]!["unstarted"] = false));
        await PfReject("preflight-failed", f => f.Mutate("preflight", n => n["passed"] = false));
        await PfReject("preflight-verify-wrong-baseline", f => f.Mutate("preflight", n => n["verification"]![0]!["receipt"]!["baselinePackageId"] = Guid.NewGuid().ToString("D")));
        await PfReject("preflight-verify-wrong-input-count", f => f.Mutate("preflight", n => n["verification"]![0]!["receipt"]!["inputCount"] = 21));
        await PfReject("stage-75-started", f => f.Mutate("stageCloseout", n => n["packages"]![4]!["started"] = true));
        await PfReject("stage-60-not-started", f => f.Mutate("stageCloseout", n => n["packages"]![3]!["started"] = false));
        await PfReject("auto-verify-wrong-baseline-sha", f => { f.Mutate("verification", n => n["baselineSha256"] = new string('F', 64)); f.SyncOriginals(); });
        await PfReject("swapped-document-roles", f =>
        {
            (f.Paths["scopeDocument"], f.Paths["authorizationDocument"]) = (f.Paths["authorizationDocument"], f.Paths["scopeDocument"]);
        });
    }

    private static async Task PfLaunchFailureRejectsRuntimeSnapshotAndAdditions()
    {
        foreach (string role in new[] { "package", "baselinePackage" })
            foreach (string fault in new[] { "missing", "bytes", "sha" })
                await PfReject("old-" + role + "-" + fault, f => f.Mutate("runtimeBefore", n =>
                {
                    var entry = n.AsArray().Single(v => v!["path"]!.GetValue<string>() == f.Paths[role])!;
                    if (fault == "missing") n.AsArray().Remove(entry);
                    if (fault == "bytes") entry["bytes"] = entry["bytes"]!.GetValue<long>() + 1;
                    if (fault == "sha") entry["sha256"] = new string('F', 64);
                }));
        await PfReject("old-length-instead-of-bytes", f => f.Mutate("runtimeBefore", n => { n[0]!["length"] = n[0]!["bytes"]!.DeepClone(); n[0]!.AsObject().Remove("bytes"); }));
        await PfReject("old-launched-candidate", f => f.Mutate("runtimeBefore", n => n.AsArray().Add(JsonSerializer.SerializeToNode(new
            { path = f.Paths["launch"], bytes = new FileInfo(f.Full(f.Paths["launch"])).Length, sha256 = Hash(f.Full(f.Paths["launch"])) }))));
        foreach (var pair in new[] { ("preflight", "runtimeFilesBeforeCount"), ("stageCloseout", "protectedOldRuntimeFiles"), ("protectionFinal", "count"), ("protectionFinal", "unchanged") })
            await PfReject("count-" + pair.Item1 + "-" + pair.Item2, f => f.Mutate(pair.Item1, n => n[pair.Item2] = n[pair.Item2]!.GetValue<int>() + 1));
        foreach (string fault in new[] { "missing", "duplicate", "sha", "not-allowed", "unexpected-control" })
            await PfReject("additions-" + fault, f => f.Mutate("runtimeAdditions", n =>
            {
                if (fault == "missing") n.AsArray().RemoveAt(0);
                if (fault == "duplicate") n.AsArray().Add(n[0]!.DeepClone());
                if (fault == "sha") n[0]!["sha256"] = new string('F', 64);
                if (fault == "not-allowed") n[0]!["allowed"] = false;
                if (fault == "unexpected-control") n[0]!["path"] = $".tools/gcu-pl1-control/results/{f.Id:N}/started.once";
            }));
        await PfReject("protection-mismatch", f => f.Mutate("protectionFinal", n => n["mismatches"]!.AsArray().Add(new JsonObject { ["path"] = f.Paths["package"] })));
        await PfReject("audit-new-file-count", f => f.Mutate("failureAudit", n => n["newRuntimeFiles"] = 6));
        await PfReject("audit-bound-input-count", f => f.Mutate("failureAudit", n => n["boundInputCount"] = 21));
    }

    private static async Task PfLaunchFailureRejectsUnlistedRuntimeFile()
    {
        var f = new PfFixture();
        var before = await f.Check();
        if (!before.Eligible) throw new InvalidOperationException("pf positive setup: " + before.Reason);
        TestAssert.Equal(0, f.Read("failureAudit")["unexpectedAdditions"]!.GetValue<int>());
        string path = ".tools/gcu-pl1-control/results/unexpected-after-snapshot.txt";
        Directory.CreateDirectory(Path.GetDirectoryName(f.Full(path))!);
        File.WriteAllText(f.Full(path), "unlisted runtime file");
        TestAssert.True(File.Exists(f.Full(path)));
        TestAssert.Equal(0, f.Read("failureAudit")["unexpectedAdditions"]!.GetValue<int>());
        var rejected = await f.Check();
        TestAssert.True(!rejected.Eligible);
        TestAssert.Equal("pf运行目录存在未列明文件。", rejected.Reason);
    }

    private static async Task PfLaunchFailureRejectsOriginalAndManifestContradictions()
    {
        foreach (string fault in new[] { "missing-runner", "duplicate", "sha", "bytes", "escape" })
            await PfReject("originals-" + fault, f => f.Mutate("originals", n =>
            {
                if (fault == "missing-runner") n.AsArray().Remove(n.AsArray().Single(v => v!["path"]!.GetValue<string>() == f.Paths["runner"]));
                if (fault == "duplicate") n.AsArray().Add(n[0]!.DeepClone());
                if (fault == "sha") n[0]!["sha256"] = new string('F', 64);
                if (fault == "bytes") n[0]!["bytes"] = n[0]!["bytes"]!.GetValue<long>() + 1;
                if (fault == "escape") n[0]!["path"] = "../outside.json";
            }));
        foreach (string fault in new[] { "missing-role", "duplicate-role", "unknown-role", "escape-path", "cross-run", "duplicate-json-property" })
            await PfReject("manifest-" + fault, f =>
            {
                var manifest = JsonNode.Parse(File.ReadAllText(f.Manifest))!;
                var files = manifest["files"]!.AsArray();
                if (fault == "missing-role") files.Remove(files.Single(n => n!["role"]!.GetValue<string>() == "conditions"));
                if (fault == "duplicate-role") files.Add(files[0]!.DeepClone());
                if (fault == "unknown-role") files[0]!["role"] = "unchecked";
                if (fault == "escape-path") files[0]!["path"] = "../outside.json";
                if (fault == "cross-run") manifest["sourceRunId"] = Guid.NewGuid().ToString("D");
                Write(f.Manifest, manifest);
                if (fault == "duplicate-json-property")
                    File.WriteAllText(f.Manifest, "{\"schemaVersion\":1," + File.ReadAllText(f.Manifest)[1..]);
            }, refresh: false);
        await PfReject("missing-original-file", f => File.Move(f.Full(f.Paths["exit"]), f.Full("fixture/missing-exit.json")), refresh: false);
        await PfReject("changed-original-file", f => File.AppendAllText(f.Full(f.Paths["stderr"]), "unexpected stderr"), refresh: false);
    }

    private static async Task PfLaunchFailureRejectsStageSafetyContradictions()
    {
        foreach (string flag in new[] { "measurementDataAvailable", "recoveryVerified", "currentHardwareStateVerified", "historyAllowed", "continue75", "formalFailureDispositionRecorded" })
            await PfReject("stage-" + flag, f => f.Mutate("stageCloseout", n => n[flag] = true));
        await PfReject("group-not-ended", f => f.Mutate("stageCloseout", n => n["groupEnded"] = false));
        await PfReject("stage-missing-absent-path", f => f.Mutate("stageCloseout", n => n["absentRunPaths"]!.AsArray().RemoveAt(0)));
        await PfReject("stage-has-capture", f => f.Mutate("stageCloseout", n => n["firstDts"] = 60));
        await PfReject("stage-original-count", f => f.Mutate("stageCloseout", n => n["originalFileCount"] = 10));
        await PfReject("successful-admin-exit", f => { f.Mutate("exit", n => n["exitCode"] = 0); f.Mutate("stageCloseout", n => n["adminExitCode"] = 0); f.SyncOriginals(); });
        await PfReject("successful-wrapper-exit", f => { f.Mutate("wrapperExit", n => n["exitCode"] = 0); f.Mutate("stageCloseout", n => n["wrapperExitCode"] = 0); f.SyncOriginals(); });
    }

    private static async Task PfLaunchFailureRejectsDuplicateRecordAndWrongDigest()
    {
        var f = new PfFixture();
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException(check.Reason);
        TestAssert.True(!(await f.Record(new string('F', 64))).Eligible);
        TestAssert.True(!File.Exists(f.Review));
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
        string hash = Hash(f.Review);
        TestAssert.True(!(await f.Record(check.EvidenceDigest!)).Eligible);
        TestAssert.Equal(hash, Hash(f.Review));
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
    }

    private static async Task PfLaunchFailureReviewUsesStageClosedAtUtc()
    {
        var f = new PfFixture();
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException(check.Reason);
        TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
        var receipt = JsonNode.Parse(File.ReadAllText(f.Review))!;
        receipt["reviewedAtUtc"] = DateTimeOffset.Parse(f.Read("stageCloseout")["closedAtUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture).ToUniversalTime().ToString("O");
        Write(f.Review, receipt);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
        receipt["reviewedAtUtc"] = f.At("stageCloseout", "closedAtUtc", -1);
        Write(f.Review, receipt);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
    }

    private static async Task PfLaunchFailureRevokesChangedOrWithdrawnEvidence()
    {
        foreach (string fault in new[] { "runner", "conditions", "originals", "runtimeAdditions", "preflight", "packages", "failureAudit", "receipt-id", "withdrawn" })
        {
            var f = new PfFixture();
            var check = await f.Check();
            if (!check.Eligible) throw new InvalidOperationException(check.Reason);
            TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
            if (fault == "withdrawn") File.Move(f.Review, f.Full("fixture/withdrawn-review.json"));
            else if (fault == "receipt-id")
            {
                var receipt = JsonNode.Parse(File.ReadAllText(f.Review))!;
                receipt["sourceRunId"] = Guid.NewGuid().ToString("D");
                Write(f.Review, receipt);
            }
            else
            {
                File.AppendAllText(f.Full(f.Paths[fault]), "\n ");
                f.Refresh();
            }
            if (await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null) throw new InvalidOperationException("pf review survived changed evidence: " + fault);
        }
    }

    private static async Task PfLaunchFailureRejectsControlRecoveryOrCaptureEvidence()
    {
        foreach (bool recorded in new[] { false, true })
            foreach (string fault in new[] { "results", "staging", "common", "recovery-package-path", "recovery-check-path", "recovery-package-json", "recovery-check-json", "cpu-capture-json", "gpu-capture-json" })
            {
                var f = new PfFixture();
                var check = await f.Check();
                if (!check.Eligible) throw new InvalidOperationException(check.Reason);
                if (recorded) TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
                string path = fault switch
                {
                    "results" => $".tools/gcu-pl1-control/results/{f.Id:N}",
                    "staging" => $"outputs/cpu-gpu/staging/{f.Id:N}",
                    "common" => $"outputs/cpu-gpu/{f.Id:D}.json",
                    "recovery-package-path" => $".tools/gcu-pl1-control/recovery-packages/{f.Id:N}",
                    "recovery-check-path" => $".tools/gcu-pl1-control/recovery-checks/{f.Id:N}",
                    "recovery-package-json" => $".tools/gcu-pl1-control/recovery-packages/{Guid.NewGuid():N}/package.json",
                    "recovery-check-json" => $".tools/gcu-pl1-control/recovery-checks/{Guid.NewGuid():N}/completion.json",
                    "cpu-capture-json" => $".tools/blender/results/{Guid.NewGuid():N}/worker-result.json",
                    _ => $".tools/main-measurement-2026-11-20/gpu-calibration/results/{Guid.NewGuid():N}/result.json"
                };
                if (fault is "results" or "staging" or "recovery-package-path" or "recovery-check-path") Directory.CreateDirectory(f.Full(path));
                else Write(f.Full(path), new { schemaVersion = 1, runId = f.Id, sourceRunId = f.Id, captureId = Guid.NewGuid(), applyAttempted = true });
                if ((await f.Check()).Eligible) throw new InvalidOperationException("pf accepted contradictory evidence: " + fault);
                TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
                if (!recorded) TestAssert.True(!File.Exists(f.Review));
            }
    }

    private static async Task PfLaunchFailureNeverMasksOtherWrittenFailure()
    {
        var f = new PfFixture();
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException(check.Reason);
        TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
        var other = new GcuDiagnosticHistoryTests.Files(f.Root);
        other.Package(2);
        other.Complete(cpu: true, recoveryUnconfirmed: true);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        TestAssert.True((await GcuDiagnosticHistory.ReadCpuAsync(f.Root, other.Id, Hash(other.PackagePath), default)).Validation.RecoverySafe == false);
    }

    private static async Task PfDirect75CheckRecordAndHistoryRevalidate()
    {
        var f = PfDirect75Fixture();
        TestAssert.Equal(31, f.Paths.Count);
        TestAssert.Equal(22, f.Read("verification")["inputCount"]!.GetValue<int>());
        TestAssert.Equal("cpu_gaming75_monster_probe_v1", f.Read("package")["scope"]!["kind"]!.GetValue<string>());
        TestAssert.Equal(75, f.Read("package")["scope"]!["applyPl1"]!.GetValue<int>());
        foreach (string field in new[] { "files", "scope", "runtime" })
            TestAssert.True(JsonNode.DeepEquals(f.Read("package")[field], f.Read("baselinePackage")[field]));
        TestAssert.Equal(Hash(f.Full(f.Paths["package"])), f.Read("launchIntent")["sha256"]!.GetValue<string>());
        TestAssert.Equal(Hash(f.Full(f.Paths["baselinePackage"])), f.Read("verification")["baselineSha256"]!.GetValue<string>());
        File.Move(f.Full(".tools/gcu-preflight-field-20261208/Audit-Failed60.ps1"), f.Full("fixture/unused-pf60-audit.ps1"));
        var before = f.Paths.Values.ToDictionary(path => path, path => Hash(f.Full(path)));
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException("direct75 positive setup: " + check.Reason);
        TestAssert.Equal("pf-monster-pre-control-v1", check.SourceRuleVersion);
        TestAssert.Equal("pre_control_launch_failure", check.Classification);
        TestAssert.Equal(f.Id, check.SourceRunId);
        TestAssert.Equal(31, check.Files.Count);
        TestAssert.True(!File.Exists(f.Review));
        var recorded = await f.Record(check.EvidenceDigest!);
        if (!recorded.Eligible) throw new InvalidOperationException("direct75 synthetic record: " + recorded.Reason);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
        foreach (var pair in before) TestAssert.Equal(pair.Value, Hash(f.Full(pair.Key)));
        var receipt = JsonNode.Parse(File.ReadAllText(f.Review))!;
        TestAssert.Equal("pf-monster-pre-control-v1", receipt["sourceRuleVersion"]!.GetValue<string>());
        TestAssert.Equal(31, receipt["files"]!.AsArray().Count);
        TestAssert.True(DateTimeOffset.Parse(receipt["reviewedAtUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture)
            >= DateTimeOffset.Parse(f.Read("exit")["atUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture));
        TestAssert.True(!f.Paths.ContainsKey("wrapperExit") && !f.Paths.ContainsKey("stageCloseout"));
        TestAssert.Equal("launch_failed", f.Read("completion")["status"]!.GetValue<string>());
        TestAssert.True(f.Read("completion")["runPath"] is null);
        TestAssert.True(!receipt.AsObject().ContainsKey("recoveryConfirmed") && !receipt.AsObject().ContainsKey("cleanupConfirmed"));
    }

    private static async Task PfDirect75RejectsNativeIntentExitAndTimes()
    {
        foreach (string fault in new[] { "intent-id", "intent-sha", "exit-code", "intent-after-launch", "exit-before-launch", "invalid-intent-time", "invalid-exit-time", "invalid-marker-time" })
            await PfDirect75Reject(fault, f =>
            {
                if (fault == "intent-id") f.Mutate("launchIntent", n => n["packageId"] = Guid.NewGuid().ToString("D"));
                if (fault == "intent-sha") f.Mutate("launchIntent", n => n["sha256"] = new string('F', 64));
                if (fault == "exit-code") f.Mutate("exit", n => n["exitCode"] = 0);
                if (fault is "intent-after-launch" or "exit-before-launch")
                {
                    var launched = DateTimeOffset.Parse(File.ReadAllText(f.Full(f.Paths["launch"])), CultureInfo.InvariantCulture);
                    if (fault == "intent-after-launch") f.Mutate("launchIntent", n => n["atUtc"] = launched.AddSeconds(1).ToString("O"));
                    else f.Mutate("exit", n => n["atUtc"] = launched.AddSeconds(-1).ToString("O"));
                }
                if (fault == "invalid-intent-time") f.Mutate("launchIntent", n => n["atUtc"] = "not-a-time");
                if (fault == "invalid-exit-time") f.Mutate("exit", n => n["atUtc"] = "not-a-time");
                if (fault == "invalid-marker-time") File.WriteAllText(f.Full(f.Paths["launch"]), "not-a-time");
            });
    }

    private static async Task PfDirect75RejectsExactRoleAndOriginalMismatches()
    {
        foreach (string fault in new[] { "missing-role", "missing-source-role", "duplicate-role", "mixed-legacy-role", "duplicate-path", "sha", "bytes", "escape" })
            await PfDirect75Reject(fault, f =>
            {
                var manifest = JsonNode.Parse(File.ReadAllText(f.Manifest))!;
                var files = manifest["files"]!.AsArray();
                if (fault == "missing-role") files.Remove(files.Single(n => n!["role"]!.GetValue<string>() == "baselinePackage"));
                if (fault == "missing-source-role") files.Remove(files.First(n => n!["role"]!.GetValue<string>().StartsWith("source:", StringComparison.Ordinal)));
                if (fault == "duplicate-role") files.Add(files[0]!.DeepClone());
                if (fault == "mixed-legacy-role") files.Single(n => n!["role"]!.GetValue<string>() == "verification")!["role"] = "stageCloseout";
                if (fault == "duplicate-path") files[1]!["path"] = files[0]!["path"]!.DeepClone();
                if (fault == "sha") files[0]!["sha256"] = new string('F', 64);
                if (fault == "bytes") files[0]!["bytes"] = files[0]!["bytes"]!.GetValue<long>() + 1;
                if (fault == "escape") files[0]!["path"] = "../outside.json";
                Write(f.Manifest, manifest);
            }, refresh: false);
        await PfDirect75Reject("missing-exit", f => File.Move(f.Full(f.Paths["exit"]), f.Full("fixture/missing-direct-exit.json")), refresh: false);
        await PfDirect75Reject("changed-original", f => File.AppendAllText(f.Full(f.Paths["stderr"]), "unexpected stderr"), refresh: false);
        await PfDirect75Reject("unlisted-package-file", f => File.WriteAllText(f.Full(Path.GetDirectoryName(f.Paths["package"])! + "/unexpected.json"), "{}"));
        await PfDirect75Reject("unlisted-launch-file", f => File.WriteAllText(f.Full(Path.GetDirectoryName(f.Paths["exit"])! + "/unexpected.json"), "{}"));
        await PfDirect75Reject("unlisted-environment-file", f => File.WriteAllText(f.Full(Path.GetDirectoryName(f.Paths["exit"])! + "/TEMP/unlisted.txt"), "unexpected"));
    }

    private static async Task PfDirect75RejectsEverySourceMutation()
    {
        var setup = PfDirect75Fixture();
        string[] roles = setup.Paths.Keys.Where(role => role.StartsWith("source:", StringComparison.Ordinal)).ToArray();
        TestAssert.Equal(22, roles.Length);
        foreach (string role in roles)
            await PfDirect75Reject(role, f =>
            {
                string input = role[7..], path = f.Full(f.Paths[role]);
                byte[] bytes = File.ReadAllBytes(path);
                bytes[bytes.Length / 2] ^= 1;
                File.WriteAllBytes(path, bytes);
                foreach (string packageRole in new[] { "package", "baselinePackage" })
                    f.Mutate(packageRole, n => n["files"]!.AsArray().Single(v => v!["path"]!.GetValue<string>() == input)!["sha256"] = Hash(path));
                f.Mutate("verification", n =>
                {
                    n["sha256"] = Hash(f.Full(f.Paths["package"]));
                    n["baselineSha256"] = Hash(f.Full(f.Paths["baselinePackage"]));
                });
                f.Mutate("launchIntent", n => n["sha256"] = Hash(f.Full(f.Paths["package"])));
            });
    }

    private static async Task PfDirect75RejectsErrorAndBaselineMismatches()
    {
        foreach (string field in new[] { "stage", "category", "exceptionType", "scriptFile", "lineNumber", "preflightCode" })
            await PfDirect75Reject("missing-error-" + field, f =>
            {
                f.Mutate("completion", n => n["launchError"]!.AsObject().Remove(field));
                Write(f.Full(f.Paths["stdout"]), f.Read("completion"));
            });
        foreach (string fault in new[] { "wrong-code", "wrong-line", "extra-error-field", "missing-error", "nonnull-runPath", "stdout-disagrees", "stderr" })
            await PfDirect75Reject(fault, f =>
            {
                if (fault == "stdout-disagrees") { f.Mutate("stdout", n => n["status"] = "complete"); return; }
                if (fault == "stderr") { File.WriteAllText(f.Full(f.Paths["stderr"]), "unexpected error"); return; }
                f.Mutate("completion", n =>
                {
                    if (fault == "wrong-code") n["launchError"]!["preflightCode"] = "client_conflict";
                    if (fault == "wrong-line") n["launchError"]!["lineNumber"] = 37;
                    if (fault == "extra-error-field") n["launchError"]!["message"] = "synthetic extra field";
                    if (fault == "missing-error") n.AsObject().Remove("launchError");
                    if (fault == "nonnull-runPath") n["runPath"] = ".tools/gcu-pl1-control/results/" + f.Id.ToString("N");
                });
                Write(f.Full(f.Paths["stdout"]), f.Read("completion"));
            });
        foreach (string fault in new[] { "scope", "runtime", "input-sha", "input-order" })
            await PfDirect75Reject("baseline-" + fault, f =>
            {
                f.Mutate("baselinePackage", n =>
                {
                    if (fault == "scope") { n["scope"]!["kind"] = "cpu_gaming60_monster_probe_v1"; n["scope"]!["applyPl1"] = 60; }
                    if (fault == "runtime") n["runtime"]!["framework"] = "synthetic other runtime";
                    if (fault == "input-sha") n["files"]![0]!["sha256"] = new string('F', 64);
                    if (fault == "input-order") { var inputs = n["files"]!.AsArray(); var first = inputs[0]!.DeepClone(); inputs.RemoveAt(0); inputs.Add(first); }
                });
                f.Mutate("verification", n => n["baselineSha256"] = Hash(f.Full(f.Paths["baselinePackage"])));
            });
    }

    private static async Task PfDirect75RejectsOld60ReducedTo31Roles()
    {
        var f = new PfFixture();
        var before = await f.Check();
        if (!before.Eligible) throw new InvalidOperationException("pf60 positive setup: " + before.Reason);
        PfDirect75Layout(f);
        TestAssert.Equal(31, f.Paths.Count);
        TestAssert.Equal(60, f.Read("package")["scope"]!["applyPl1"]!.GetValue<int>());
        var rejected = await f.Check();
        TestAssert.True(!rejected.Eligible);
        TestAssert.Equal("blocked", rejected.Classification);
        TestAssert.True(!File.Exists(f.Review));
    }

    private static async Task PfDirect75RejectsSameRunCounterevidence()
    {
        foreach (bool recorded in new[] { false, true })
            foreach (string fault in new[] { "results", "staging", "common", "recovery-package-path", "recovery-check-path", "recovery-package-json", "recovery-check-json", "cpu-capture-json", "gpu-capture-json" })
            {
                var f = PfDirect75Fixture();
                var check = await f.Check();
                if (!check.Eligible) throw new InvalidOperationException("direct75 counterevidence setup: " + check.Reason);
                if (recorded)
                {
                    TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
                    TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
                }
                string path = fault switch
                {
                    "results" => $".tools/gcu-pl1-control/results/{f.Id:N}",
                    "staging" => $"outputs/cpu-gpu/staging/{f.Id:N}",
                    "common" => $"outputs/cpu-gpu/{f.Id:D}.json",
                    "recovery-package-path" => $".tools/gcu-pl1-control/recovery-packages/{f.Id:N}",
                    "recovery-check-path" => $".tools/gcu-pl1-control/recovery-checks/{f.Id:N}",
                    "recovery-package-json" => $".tools/gcu-pl1-control/recovery-packages/{Guid.NewGuid():N}/package.json",
                    "recovery-check-json" => $".tools/gcu-pl1-control/recovery-checks/{Guid.NewGuid():N}/completion.json",
                    "cpu-capture-json" => $".tools/blender/results/{Guid.NewGuid():N}/worker-result.json",
                    _ => $".tools/main-measurement-2026-11-20/gpu-calibration/results/{Guid.NewGuid():N}/result.json"
                };
                if (fault is "results" or "staging" or "recovery-package-path" or "recovery-check-path") Directory.CreateDirectory(f.Full(path));
                else Write(f.Full(path), new { schemaVersion = 1, runId = f.Id, sourceRunId = f.Id, captureId = Guid.NewGuid(), applyAttempted = true });
                if ((await f.Check()).Eligible) throw new InvalidOperationException("direct75 accepted contradictory evidence: " + fault);
                if (await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null)
                    throw new InvalidOperationException("direct75 history accepted contradictory evidence: " + fault);
                if (!recorded) TestAssert.True(!File.Exists(f.Review));
            }
    }

    private static async Task PfDirect75AllowsUnrelatedPackageWithoutMaskingOtherFailure()
    {
        var f = PfDirect75Fixture();
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException("direct75 positive setup: " + check.Reason);
        TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
        Guid futureId = Guid.NewGuid();
        var package = f.Read("baselinePackage");
        package["packageId"] = futureId.ToString("D");
        Write(f.Full($".tools/gcu-pl1-control/packages/{futureId:N}/package.json"), package);
        TestAssert.True((await f.Check()).Eligible);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
        var other = new GcuDiagnosticHistoryTests.Files(f.Root);
        other.Package(2);
        other.Complete(cpu: true, recoveryUnconfirmed: true);
        TestAssert.True((await f.Check()).Eligible);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        TestAssert.True((await GcuDiagnosticHistory.ReadCpuAsync(f.Root, other.Id, Hash(other.PackagePath), default)).Validation.RecoverySafe == false);
    }

    private static async Task PfDirect75RejectsWrongDigestAndDuplicateRecord()
    {
        var f = PfDirect75Fixture();
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException("direct75 positive setup: " + check.Reason);
        TestAssert.True(!(await f.Record(new string('F', 64))).Eligible);
        TestAssert.True(!File.Exists(f.Review));
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
        TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
        string receiptSha = Hash(f.Review);
        TestAssert.True(!(await f.Record(check.EvidenceDigest!)).Eligible);
        TestAssert.Equal(receiptSha, Hash(f.Review));
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
    }

    private static async Task PfDirect75ReviewUsesNativeExitAtUtc()
    {
        var f = PfDirect75Fixture();
        var check = await f.Check();
        if (!check.Eligible) throw new InvalidOperationException("direct75 positive setup: " + check.Reason);
        TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
        var receipt = JsonNode.Parse(File.ReadAllText(f.Review))!;
        var exited = DateTimeOffset.Parse(f.Read("exit")["atUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture);
        receipt["reviewedAtUtc"] = exited.ToOffset(TimeSpan.FromHours(8)).ToString("O");
        Write(f.Review, receipt);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
        receipt["reviewedAtUtc"] = exited.AddTicks(-1).ToString("O");
        Write(f.Review, receipt);
        TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is not null);
    }

    private static async Task PfDirect75RevokesChangedOrWithdrawnEvidence()
    {
        foreach (string fault in new[] { "package", "launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification", "baselinePackage", "source", "receipt-id", "receipt-digest", "withdrawn" })
        {
            var f = PfDirect75Fixture();
            var check = await f.Check();
            if (!check.Eligible) throw new InvalidOperationException("direct75 revocation setup: " + check.Reason);
            TestAssert.True((await f.Record(check.EvidenceDigest!)).Eligible);
            TestAssert.True(await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null);
            if (fault == "withdrawn") File.Move(f.Review, f.Full("fixture/withdrawn-direct-review.json"));
            else if (fault is "receipt-id" or "receipt-digest")
            {
                var receipt = JsonNode.Parse(File.ReadAllText(f.Review))!;
                if (fault == "receipt-id") receipt["sourceRunId"] = Guid.NewGuid().ToString("D");
                else receipt["evidenceDigest"] = new string('F', 64);
                Write(f.Review, receipt);
            }
            else
            {
                string role = fault == "source" ? f.Paths.Keys.First(role => role.StartsWith("source:", StringComparison.Ordinal)) : fault;
                File.AppendAllText(f.Full(f.Paths[role]), "\n ");
                f.Refresh();
            }
            if (await GcuDiagnosticHistory.CheckAsync(f.Root, default) is null)
                throw new InvalidOperationException("direct75 history survived changed evidence: " + fault);
        }
    }

    private static async Task PfDirect75Reject(string fault, Action<PfFixture> mutate, bool refresh = true)
    {
        var f = PfDirect75Fixture();
        var before = await f.Check();
        if (!before.Eligible) throw new InvalidOperationException("direct75 positive setup for " + fault + ": " + before.Reason);
        mutate(f);
        if (refresh) f.Refresh();
        var check = await f.Check();
        if (check.Eligible) throw new InvalidOperationException("direct75 accepted " + fault);
        TestAssert.Equal("blocked", check.Classification);
        TestAssert.True(!File.Exists(f.Review));
    }

    private static PfFixture PfDirect75Fixture()
    {
        var f = new PfFixture();
        foreach (string role in new[] { "package", "baselinePackage" })
        {
            f.Mutate(role, n => { n["scope"]!["kind"] = "cpu_gaming75_monster_probe_v1"; n["scope"]!["applyPl1"] = 75; });
            f.RebindPackage(role);
        }
        PfDirect75Layout(f);
        return f;
    }

    private static void PfDirect75Layout(PfFixture f)
    {
        string[] core = ["package", "launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification", "baselinePackage"];
        foreach (string role in f.Paths.Keys.Where(role => !core.Contains(role) && !role.StartsWith("source:", StringComparison.Ordinal)).ToArray())
            f.Paths.Remove(role);
        f.Refresh();
    }

    private static async Task PfReject(string fault, Action<PfFixture> mutate, bool refresh = true)
    {
        var f = new PfFixture();
        var before = await f.Check();
        if (!before.Eligible) throw new InvalidOperationException("pf positive setup for " + fault + ": " + before.Reason);
        mutate(f);
        if (refresh) f.Refresh();
        var check = await f.Check();
        if (check.Eligible) throw new InvalidOperationException("pf accepted " + fault);
        TestAssert.Equal("blocked", check.Classification);
        TestAssert.True(!File.Exists(f.Review));
    }

    private sealed class PfFixture
    {
        private const string Field = ".tools/gcu-preflight-field-20261208";
        private const string Assessment = ".tools/gcu-pf-launch-assessment-20261208";
        private static readonly string[] Originals = ["intent", "wrapperExit", "runner", "package", "launch", "completion", "exit", "launchIntent", "stderr", "stdout", "verification"];
        private static readonly string[] Additions = ["completion", "launch", "exit", "launchIntent", "stderr", "stdout", "verification"];
        private readonly Dictionary<string, string> substitutions = new(StringComparer.Ordinal);
        private readonly TimeSpan timeShift = DateTimeOffset.UtcNow.AddDays(-1)
            - DateTimeOffset.Parse(Template(Field + "/authorization.json")["recordedAtUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture);
        public readonly Guid Id;
        public readonly string Root;
        public readonly Dictionary<string, string> Paths = new(StringComparer.Ordinal);
        public string Manifest => Full($"fixture/{Id:N}/manifest.json");
        public string Review => Full($".tools/gcu-pl1-control/launch-failure-reviews/{Id:N}/review.json");
        public string Full(string path) => Path.Combine(Root, path);
        public JsonNode Read(string role) => JsonNode.Parse(File.ReadAllText(Full(Paths[role])))!;
        public void Mutate(string role, Action<JsonNode> change) { var value = Read(role); change(value); Write(Full(Paths[role]), value); }
        public Task<GcuLaunchFailureCheck> Check() => GcuDiagnosticHistory.CheckLaunchFailureAsync(Root, Id, Hash(Full(Paths["package"])), Manifest, default);
        public Task<GcuLaunchFailureCheck> Record(string digest) => GcuDiagnosticHistory.RecordLaunchFailureAsync(Root, Id, Hash(Full(Paths["package"])), Manifest, digest, default);
        public string At(string role, string field, int seconds) => DateTimeOffset.Parse(Read(role)[field]!.GetValue<string>(), CultureInfo.InvariantCulture).AddSeconds(seconds).ToString("O");
        public void ChangeError(Action<JsonNode> change)
        {
            Mutate("completion", n => change(n["launchError"]!));
            Write(Full(Paths["stdout"]), Read("completion"));
            Mutate("stageCloseout", n => n["launchError"] = Read("completion")["launchError"]!.DeepClone());
            SyncOriginals();
        }
        public void RebindPackage(string role)
        {
            string oldHash = Read("verification")[role == "package" ? "sha256" : "baselineSha256"]!.GetValue<string>();
            string newHash = Hash(Full(Paths[role]));
            foreach (var pair in Paths.Where(p => !p.Key.StartsWith("source:", StringComparison.Ordinal) && p.Key is not ("package" or "baselinePackage")))
                File.WriteAllText(Full(pair.Value), File.ReadAllText(Full(pair.Value)).Replace(oldHash, newHash, StringComparison.Ordinal), new UTF8Encoding(false));
            foreach (var pointer in Read("stageCloseout")["pointers"]!.AsArray())
            {
                string path = Full(pointer!["path"]!.GetValue<string>());
                File.WriteAllText(path, File.ReadAllText(path).Replace(oldHash, newHash, StringComparison.Ordinal), new UTF8Encoding(false));
            }
            foreach (string referenceRole in new[] { "authorization", "packages", "runtimeBefore", "failureAudit" }) Mutate(referenceRole, BindReferences);
            SyncOriginals();
        }

        public PfFixture(string? root = null)
        {
            Root = root ?? Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-launch-preflight-pf-20261210/fixtures", Guid.NewGuid().ToString("N"));
            var manifest = Template(Assessment + "/ceda-evidence-manifest.json");
            var packages = Template(Field + "/packages.json").AsArray();
            foreach (var package in packages)
            {
                Guid oldId = Guid.Parse(package!["packageId"]!.GetValue<string>()), newId = Guid.NewGuid();
                substitutions.Add(oldId.ToString("D"), newId.ToString("D"));
                substitutions.Add(oldId.ToString("N"), newId.ToString("N"));
            }
            const string auditPath = ".tools/gcu-preflight-field-20261208/Audit-Failed60.ps1";
            Directory.CreateDirectory(Path.GetDirectoryName(Full(auditPath))!);
            File.Copy(Path.Combine(JsonStore.AllowedWorkspaceRoot, auditPath), Full(auditPath));
            Id = Guid.Parse(substitutions[packages.Single(n => n!["role"]!.GetValue<string>() == "monster60-candidate")!["packageId"]!.GetValue<string>()]);
            var sourceFiles = manifest["files"]!.AsArray().Where(n => n!["role"]!.GetValue<string>().StartsWith("source:", StringComparison.Ordinal)).ToArray();
            foreach (var source in sourceFiles)
            {
                string path = source!["path"]!.GetValue<string>();
                Directory.CreateDirectory(Path.GetDirectoryName(Full(path))!);
                File.Copy(Path.Combine(JsonStore.AllowedWorkspaceRoot, path), Full(path));
                Paths.Add(source["role"]!.GetValue<string>(), path);
            }
            foreach (var package in packages)
            {
                string oldPath = package!["path"]!.GetValue<string>(), path = Replace(oldPath).Replace('\\', '/');
                var value = Template(oldPath);
                value["packageId"] = substitutions[package["packageId"]!.GetValue<string>()];
                value["createdAtUtc"] = Shift(value["createdAtUtc"]!.GetValue<string>());
                // Keep the real schema and runtime, with just the 22 archived execution inputs in this synthetic workspace.
                value["files"] = JsonSerializer.SerializeToNode(sourceFiles.Select(n => new
                {
                    path = n!["role"]!.GetValue<string>()[7..], sha256 = Hash(Full(n["path"]!.GetValue<string>()))
                }).ToArray());
                Write(Full(path), value);
                substitutions.Add(package["sha256"]!.GetValue<string>(), Hash(Full(path)));
            }
            foreach (var item in manifest["files"]!.AsArray())
            {
                string role = item!["role"]!.GetValue<string>();
                if (role.StartsWith("source:", StringComparison.Ordinal)) continue;
                string oldPath = item["path"]!.GetValue<string>(), path = Replace(oldPath).Replace('\\', '/');
                Paths.Add(role, path);
                if (role is "package" or "baselinePackage" or "runtimeBefore" or "protectionFinal") continue;
                Directory.CreateDirectory(Path.GetDirectoryName(Full(path))!);
                if (role is "runner" or "scopeDocument" or "authorizationDocument" or "stderr" or "launch")
                {
                    if (role == "scopeDocument" && File.Exists(Full(path))) continue;
                    string text = Replace(File.ReadAllText(Path.Combine(JsonStore.AllowedWorkspaceRoot, oldPath)));
                    File.WriteAllText(Full(path), role == "launch" ? Shift(text.Trim()) : text, new UTF8Encoding(false));
                }
                else Write(Full(path), Rebase(Template(oldPath)));
            }
            foreach (var pair in new[]
            {
                ("originals", "60w-foreground/original-files.json"), ("runtimeAdditions", "runtime-additions.json"),
                ("preflight", "preflight.json"), ("packages", "packages.json"), ("failureAudit", "failure-audit.json"), ("conditions", "conditions-confirmed.json")
            })
            {
                string path = Field + "/" + pair.Item2;
                Paths.Add(pair.Item1, path);
                Write(Full(path), Rebase(Template(path)));
            }
            foreach (string name in new[] { "TEMP", "TMP", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "DOTNET_CLI_HOME", "XDG_CACHE_HOME", "XDG_CONFIG_HOME" })
                Directory.CreateDirectory(Full($".tools/gcu-pl1-control/evidence/monster-launch/{Id:N}/" + name));
            Directory.CreateDirectory(Full($".tools/gcu-pl1-control/evidence/monster-launch/{Id:N}/LOCALAPPDATA/Microsoft/Windows/Caches"));
            foreach (var pointer in Read("stageCloseout")["pointers"]!.AsArray())
            {
                string path = pointer!["path"]!.GetValue<string>();
                Write(Full(path), Rebase(Template(path)));
            }
            Mutate("verification", n => n["inputCount"] = 22);
            Mutate("preflight", n => { foreach (var v in n["verification"]!.AsArray()) v!["receipt"]!["inputCount"] = 22; });
            Mutate("stageCloseout", n => n["ordinaryVerifyInputCount"] = 22);
            Mutate("failureAudit", n =>
            {
                n["boundInputCount"] = 22;
                string reviews = Full(".tools/gcu-pl1-control/launch-failure-reviews");
                n["priorReceipts"] = Directory.Exists(reviews)
                    ? JsonSerializer.SerializeToNode(Directory.GetFiles(reviews, "review.json", SearchOption.AllDirectories).Select(path => new
                    {
                        path = Path.GetRelativePath(Root, path).Replace('\\', '/'), sha256 = Hash(path),
                        boundRoles = JsonNode.Parse(File.ReadAllText(path))!["files"]!.AsArray().Count, matched = true
                    }).ToArray()) : new JsonArray();
            });
            foreach (string role in new[] { "authorization", "packages", "failureAudit" }) Mutate(role, BindReferences);
            string[] roots = [".tools/gcu-pl1-control/packages", ".tools/gcu-pl1-control/results", ".tools/gcu-pl1-control/launch-failure-reviews",
                ".tools/gcu-pl1-control/evidence", ".tools/blender/results", "outputs"];
            var additions = Additions.Select(role => Paths[role]).ToHashSet(StringComparer.OrdinalIgnoreCase);
            string[] priorFiles = roots.Select(Full).Where(Directory.Exists).SelectMany(path => Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                .Select(path => Path.GetRelativePath(Root, path).Replace('\\', '/')).Where(path => !additions.Contains(path)).ToArray();
            Write(Full(Paths["runtimeBefore"]), priorFiles.Select(Reference).ToArray());
            Write(Full(Paths["protectionFinal"]), new { count = priorFiles.Length, unchanged = priorFiles.Length, mismatches = Array.Empty<object>(), passed = true });
            Mutate("preflight", n => n["runtimeFilesBeforeCount"] = priorFiles.Length);
            Mutate("stageCloseout", n => n["protectedOldRuntimeFiles"] = priorFiles.Length);
            SyncOriginals();
            Refresh();
        }

        private static JsonNode Template(string path) => JsonNode.Parse(File.ReadAllText(Path.Combine(JsonStore.AllowedWorkspaceRoot, path)))!;
        private string Replace(string text)
        {
            foreach (var pair in substitutions) text = text.Replace(pair.Key, pair.Value, StringComparison.Ordinal);
            return text.Replace(JsonStore.AllowedWorkspaceRoot, Root, StringComparison.Ordinal);
        }
        private string Shift(string text) => (DateTimeOffset.Parse(text, CultureInfo.InvariantCulture) + timeShift).ToString("O");
        private JsonNode Rebase(JsonNode value)
        {
            if (value is JsonValue scalar && scalar.TryGetValue<string>(out string? text))
                return JsonValue.Create(text.Length > 19 && text[4] == '-' && text[10] == 'T'
                    && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _) ? Shift(text) : Replace(text))!;
            if (value is JsonObject obj)
                foreach (string key in obj.Select(p => p.Key).ToArray())
                    if (obj[key] is { } child) { var rebased = Rebase(child); if (!ReferenceEquals(child, rebased)) obj[key] = rebased; }
            if (value is JsonArray array)
                for (int i = 0; i < array.Count; i++)
                    if (array[i] is { } child) { var rebased = Rebase(child); if (!ReferenceEquals(child, rebased)) array[i] = rebased; }
            return value;
        }
        private object Reference(string path) => new { path, bytes = new FileInfo(Full(path)).Length, sha256 = Hash(Full(path)) };
        private void BindReferences(JsonNode value)
        {
            if (value is JsonObject obj)
            {
                if (obj["path"] is { } pathNode && File.Exists(Full(pathNode.GetValue<string>())))
                {
                    string path = Full(pathNode.GetValue<string>());
                    if (obj.ContainsKey("bytes")) obj["bytes"] = new FileInfo(path).Length;
                    if (obj.ContainsKey("sha256")) obj["sha256"] = Hash(path);
                }
                foreach (var pair in obj) { if (pair.Value is { } child) BindReferences(child); }
            }
            if (value is JsonArray array) foreach (var child in array) { if (child is not null) BindReferences(child); }
        }
        public void SyncOriginals()
        {
            Write(Full(Paths["originals"]), Originals.Select(role => Reference(Paths[role])).ToArray());
            Write(Full(Paths["runtimeAdditions"]), Additions.Select(role => new
            {
                path = Paths[role], bytes = new FileInfo(Full(Paths[role])).Length, sha256 = Hash(Full(Paths[role])), allowed = true
            }).ToArray());
        }
        public void Refresh() => Write(Manifest, new { schemaVersion = 1, sourceRunId = Id,
            files = Paths.Select(p => new { role = p.Key, path = p.Value, bytes = new FileInfo(Full(p.Value)).Length, sha256 = Hash(Full(p.Value)) }).ToArray() });
    }
}
