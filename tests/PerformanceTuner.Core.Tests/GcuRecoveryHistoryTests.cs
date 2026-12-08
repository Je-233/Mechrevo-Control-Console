using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.UI.Dispatching;
using PerformanceTuner.App;
using PerformanceTuner.CpuCalibration;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuRecoveryHistoryTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuRecoveryHistoryAcceptsRestoredAndPreservesFailedSource), Case(GcuRecoveryHistoryAcceptsRestoredAndPreservesFailedSource)),
        (nameof(GcuRecoveryHistoryAcceptsOriginalWithoutRestore), Case(GcuRecoveryHistoryAcceptsOriginalWithoutRestore)),
        (nameof(GcuRecoveryHistoryAcceptsSchema2ForEverySourceKind), Case(GcuRecoveryHistoryAcceptsSchema2ForEverySourceKind)),
        (nameof(GcuRecoveryHistoryAcceptsSchema2ZeroWrite), Case(GcuRecoveryHistoryAcceptsSchema2ZeroWrite)),
        (nameof(GcuRecoveryHistoryAcceptsActualFailedObservationSet), Case(GcuRecoveryHistoryAcceptsActualFailedObservationSet)),
        (nameof(GcuRecoveryHistoryBindsAppliedPowerAndSchema), Case(GcuRecoveryHistoryBindsAppliedPowerAndSchema)),
        (nameof(GcuRecoveryHistoryRejectsOtherPowerObservations), Case(GcuRecoveryHistoryRejectsOtherPowerObservations)),
        (nameof(GcuRecoveryHistoryRejectsIneligibleOriginals), Case(GcuRecoveryHistoryRejectsIneligibleOriginals)),
        (nameof(GcuRecoveryHistoryRequiresBeforeApplyAndAllSourceStages), Case(GcuRecoveryHistoryRequiresBeforeApplyAndAllSourceStages)),
        (nameof(GcuRecoveryHistory60StillRequiresCleanupAndOriginals), Case(GcuRecoveryHistory60StillRequiresCleanupAndOriginals)),
        (nameof(GcuRecoveryHistoryRejectsExtraWrongPowerStates), Case(GcuRecoveryHistoryRejectsExtraWrongPowerStates)),
        (nameof(GcuRecoveryHistoryBindsNestedOriginalFiles), Case(GcuRecoveryHistoryBindsNestedOriginalFiles)),
        (nameof(GcuRecoveryHistoryBindsFailedAuxiliaryObservations), Case(GcuRecoveryHistoryBindsFailedAuxiliaryObservations)),
        (nameof(GcuRecoveryHistoryRejectsOriginalExtraWrongPower), Case(GcuRecoveryHistoryRejectsOriginalExtraWrongPower)),
        (nameof(GcuRecoveryHistoryWorkspaceReadonly), Case(GcuRecoveryHistoryWorkspaceReadonly)),
        (nameof(GcuRecoveryHistoryIgnoresUnlaunchedPackages), Case(GcuRecoveryHistoryIgnoresUnlaunchedPackages)),
        (nameof(GcuRecoveryHistoryBindsCheckAndSourceIdentifiers), Case(GcuRecoveryHistoryBindsCheckAndSourceIdentifiers)),
        (nameof(GcuRecoveryHistoryRequiresPreparedPackageAndLaunch), Case(GcuRecoveryHistoryRequiresPreparedPackageAndLaunch)),
        (nameof(GcuRecoveryHistoryRejectsOutOfScopePackages), Case(GcuRecoveryHistoryRejectsOutOfScopePackages)),
        (nameof(GcuRecoveryHistoryRequiresCompleteSourceSet), Case(GcuRecoveryHistoryRequiresCompleteSourceSet)),
        (nameof(GcuRecoveryHistoryBindsSourceHashesToPackage), Case(GcuRecoveryHistoryBindsSourceHashesToPackage)),
        (nameof(GcuRecoveryHistoryRechecksOriginalBytes), Case(GcuRecoveryHistoryRechecksOriginalBytes)),
        (nameof(GcuRecoveryHistoryAllowsHistoricalScriptUpgrade), Case(GcuRecoveryHistoryAllowsHistoricalScriptUpgrade)),
        (nameof(GcuRecoveryHistoryRequiresOriginalProfileBytes), Case(GcuRecoveryHistoryRequiresOriginalProfileBytes)),
        (nameof(GcuRecoveryHistoryRequiresConsistentObservations), Case(GcuRecoveryHistoryRequiresConsistentObservations)),
        (nameof(GcuRecoveryHistoryRequiresMatchingStageSummaries), Case(GcuRecoveryHistoryRequiresMatchingStageSummaries)),
        (nameof(GcuRecoveryHistoryRejectsFailedOrIncompleteChecks), Case(GcuRecoveryHistoryRejectsFailedOrIncompleteChecks)),
        (nameof(GcuRecoveryHistoryRequiresMatchingRestoreRequest), Case(GcuRecoveryHistoryRequiresMatchingRestoreRequest)),
        (nameof(GcuRecoveryHistoryRequiresZeroWriteAtOriginalPower), Case(GcuRecoveryHistoryRequiresZeroWriteAtOriginalPower)),
        (nameof(GcuRecoveryHistoryRequiresProtocolRequestCounts), Case(GcuRecoveryHistoryRequiresProtocolRequestCounts)),
        (nameof(GcuRecoveryHistoryDoesNotReuseRevokedEvidence), Case(GcuRecoveryHistoryDoesNotReuseRevokedEvidence)),
        (nameof(GcuRecoveryHistoryChecksEveryLaunchedRecovery), Case(GcuRecoveryHistoryChecksEveryLaunchedRecovery)),
        (nameof(GcuRecoveryHistoryOnlyUnblocksItsSourceRun), Case(GcuRecoveryHistoryOnlyUnblocksItsSourceRun)),
        (nameof(GcuRecoveryHistoryStillRequiresCpuCleanup), Case(GcuRecoveryHistoryStillRequiresCpuCleanup)),
        (nameof(GcuRecoveryHistoryStillRequiresTrustedBaselineAndApplied), Case(GcuRecoveryHistoryStillRequiresTrustedBaselineAndApplied)),
        (nameof(GcuRecoveryHistoryPreservesLegacyUiReceiptRules), Case(GcuRecoveryHistoryPreservesLegacyUiReceiptRules)),
        (nameof(GcuRecoveryHistoryCliRemainsReadonly), Case(GcuRecoveryHistoryCliRemainsReadonly)),
        (nameof(GcuRecoveryHistoryRechecksAfterAppStartup), Case(GcuRecoveryHistoryRechecksAfterAppStartup))
    ];

    private static async Task GcuRecoveryHistoryAcceptsRestoredAndPreservesFailedSource()
    {
        foreach (bool cpu in new[] { true, false })
        {
            var old = Failed(cpu: cpu);
            await Blocked(old, "unconfirmed source without independent recovery");
            var originals = Hashes(old.Root);
            var recovery = new RecoveryFiles(old);
            recovery.Complete();
            var all = Hashes(old.Root);
            await Allowed(old);
            Unchanged(old.Root, all);
            foreach (var pair in originals) TestAssert.Equal(pair.Value, Hash(pair.Key));
            TestAssert.Equal("failed", Read(old.Run("completion.json"))["value"]!["status"]!.GetValue<string>());
            TestAssert.Equal("unconfirmed", Read(old.Run("completion.json"))["value"]!["recovery"]!.GetValue<string>());
            TestAssert.True(!Read(old.Run("completion.json"))["value"]!["restoreAttempted"]!.GetValue<bool>());
        }
    }

    private static async Task GcuRecoveryHistoryAcceptsOriginalWithoutRestore()
    {
        var old = Failed();
        var recovery = new RecoveryFiles(old, restore: false);
        recovery.Complete();
        var originals = Hashes(old.Root);
        await Allowed(old);
        Unchanged(old.Root, originals);
        TestAssert.Equal("observed_original", recovery.Result["recovery"]!.GetValue<string>());
        TestAssert.True(!recovery.Result["restoreAttempted"]!.GetValue<bool>());
        TestAssert.True(!File.Exists(recovery.Stage("BeforeRestoreRequest")) && !File.Exists(recovery.Stage("Restored")));
    }

    private static async Task GcuRecoveryHistoryAcceptsSchema2ForEverySourceKind()
    {
        foreach (var old in new[] { Failed(cpu: false), Failed(), GcuMonsterProbeHistoryTests.Probe(75, true), GcuMonsterProbeHistoryTests.Probe(60, true) })
        {
            await Blocked(old, "unconfirmed source");
            var before = Hashes(old.Root);
            new RecoveryFiles(old, schema: 2).Complete();
            await Allowed(old);
            foreach (var pair in before) TestAssert.Equal(pair.Value, Hash(pair.Key));
            TestAssert.Equal("failed", Read(old.Run("completion.json"))["value"]!["status"]!.GetValue<string>());
            TestAssert.Equal("unconfirmed", Read(old.Run("completion.json"))["value"]!["recovery"]!.GetValue<string>());
        }
    }

    private static async Task GcuRecoveryHistoryAcceptsSchema2ZeroWrite()
    {
        foreach (int power in new[] { 60, 75 })
        {
            var old = GcuMonsterProbeHistoryTests.Probe(power, true);
            var r = new RecoveryFiles(old, restore: false, schema: 2);
            r.Complete();
            await Allowed(old);
            TestAssert.Equal("observed_original_without_restore", r.Result["recovery"]!.GetValue<string>());
            TestAssert.True(!File.Exists(r.Stage("BeforeRestoreRequest")) && !File.Exists(r.Stage("Restored")));
            r.Result["recovery"] = "observed_original";
            r.SaveCompletion();
            await Blocked(old, "new zero-write result must say without_restore");
        }
    }

    private static async Task GcuRecoveryHistoryAcceptsActualFailedObservationSet()
    {
        foreach (int power in new[] { 60, 75 })
        foreach (bool beforeRestore in new[] { false, true })
        {
            var old = GcuMonsterProbeHistoryTests.Probe(power, true);
            if (!beforeRestore)
            {
                old.Result["observations"]!.AsObject().Remove("BeforeRestore");
                Revoke(old.Run("000004-BeforeRestore.json"));
            }
            var wait = old.Result["observations"]!["Applied"]!.DeepClone();
            wait["serviceOnly"] = true;
            old.Result["observations"]!["Wait0"] = wait;
            old.WriteStage("Wait0", wait);
            GcuMonsterProbeHistoryTests.Save(old);
            new RecoveryFiles(old, schema: 2).Complete();
            await Allowed(old);
        }
    }

    private static async Task GcuRecoveryHistoryBindsAppliedPowerAndSchema()
    {
        foreach (int power in new[] { 60, 75 })
        foreach (string fault in new[] { "package-power", "source-power", "package-missing-power", "source-missing-power", "source-version", "baseline", "legacy-source", "legacy-package", "source-schema1-with-power", "package-schema1-with-power" })
        {
            var r = new RecoveryFiles(GcuMonsterProbeHistoryTests.Probe(power, true), schema: 2);
            r.Complete();
            await Allowed(r.Old);
            if (fault == "package-power") r.Package["appliedPl1"] = power == 60 ? 75 : 60;
            if (fault == "source-power") r.Source["appliedPl1"] = power == 60 ? 75 : 60;
            if (fault == "package-missing-power") r.Package.AsObject().Remove("appliedPl1");
            if (fault == "source-missing-power") r.Source.AsObject().Remove("appliedPl1");
            if (fault == "source-version") r.Source["schemaVersion"] = 99;
            if (fault == "baseline") r.Source["baselinePl1"] = 75;
            if (fault == "legacy-source") { r.Source.AsObject().Remove("schemaVersion"); r.Source.AsObject().Remove("appliedPl1"); }
            if (fault == "legacy-package") { r.Package["schemaVersion"] = 1; r.Package.AsObject().Remove("appliedPl1"); }
            if (fault == "source-schema1-with-power") r.Source["schemaVersion"] = 1;
            if (fault == "package-schema1-with-power") r.Package["schemaVersion"] = 1;
            Write(r.PackagePath, r.Package);
            Write(r.FilePath("source.json"), r.Source);
            if (fault is "source-schema1-with-power" or "package-schema1-with-power" || power == 75 && fault is "legacy-source" or "legacy-package") await Allowed(r.Old);
            else await Blocked(r.Old, power + " " + fault);
        }
        foreach (string field in new[] { "package", "source" })
        {
            var r = Recovered(cpu: false);
            if (field == "package") Edit(r.PackagePath, n => n["appliedPl1"] = 60);
            else Edit(r.FilePath("source.json"), n => n["appliedPl1"] = 60);
            await Blocked(r.Old, "legacy schema with explicit mismatching " + field + " power");
        }
    }

    private static async Task GcuRecoveryHistoryRejectsOtherPowerObservations()
    {
        foreach (int power in new[] { 60, 75 })
        foreach (string stage in new[] { "Current", "BeforeRestoreRequest", "Restored" })
        {
            var r = new RecoveryFiles(GcuMonsterProbeHistoryTests.Probe(power, true), schema: 2);
            r.Complete();
            await Allowed(r.Old);
            int other = power == 60 ? 75 : 60;
            if (stage == "BeforeRestoreRequest")
                Edit(r.Stage(stage), n => { var state = r.Result["observations"]!["Current"]!["before"]!.DeepClone(); state["CPU_PL1"] = other; n["value"]!["observedStates"]!.AsArray().Add(state); });
            else r.EditObservation(stage, n =>
            {
                n["before"]!["CPU_PL1"] = other; n["after"]!["CPU_PL1"] = other; n["firmware"]![0] = other;
                foreach (var state in n["observedStates"]!.AsArray()) state!["CPU_PL1"] = other;
                string profile = r.FilePath(n["snapshot"]!["profileFile"]!.GetValue<string>());
                Edit(profile, p => p["CPU"]!["PL1"] = other);
                n["snapshot"]!["pl1"] = other; n["snapshot"]!["profileSha256"] = Hash(profile);
            });
            await Blocked(r.Old, "wrong power in " + stage);
        }
    }

    private static async Task GcuRecoveryHistoryRejectsIneligibleOriginals()
    {
        foreach (string fault in new[] { "not-applied", "restored", "observed-original", "observed-without-restore", "not-failed", "closed", "evidenceComplete", "FormalEligible" })
        {
            var old = Failed(cpu: false);
            if (fault == "not-applied") { old.Result["applyAttempted"] = false; Revoke(old.Run("000002-BeforeApply.json")); }
            if (fault == "restored") { old.Result["restoreAttempted"] = true; old.WriteStage("BeforeRestoreRequest", new JsonObject { ["PL1"] = "80" }); }
            if (fault == "observed-original") old.Result["recovery"] = "observed_original";
            if (fault == "observed-without-restore") old.Result["recovery"] = "observed_original_without_restore";
            if (fault == "not-failed") old.Result["status"] = "cancelled";
            if (fault is "closed" or "evidenceComplete") old.Result[fault] = false;
            if (fault == "FormalEligible") old.Result[fault] = true;
            old.SaveCompletion();
            new RecoveryFiles(old, schema: 2).Complete();
            await Blocked(old, "ineligible original " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryRequiresBeforeApplyAndAllSourceStages()
    {
        foreach (string fault in new[] { "before-apply", "unlisted-wait", "unbacked-wait", "unknown-observation", "hidden-restored", "unknown-stage", "invalid-wait-name" })
        {
            var old = Failed(cpu: false);
            if (fault == "before-apply") old.WriteStage("BeforeApply", new JsonObject { ["PL1"] = "60" });
            else
            {
                var wait = old.Result["observations"]!["Applied"]!.DeepClone(); wait["serviceOnly"] = true;
                string stage = fault switch { "unknown-observation" or "unknown-stage" => "UnexpectedObservation", "hidden-restored" => "Restored", "invalid-wait-name" => "WaitUnknown", _ => "Wait0" };
                if (fault is not ("unlisted-wait" or "hidden-restored" or "unknown-stage")) old.Result["observations"]![stage] = wait;
                if (fault != "unbacked-wait") old.WriteStage(stage, wait);
            }
            old.SaveCompletion();
            new RecoveryFiles(old).Complete();
            await Blocked(old, "original stages " + fault);
        }
    }

    private static async Task GcuRecoveryHistory60StillRequiresCleanupAndOriginals()
    {
        foreach (string fault in new[] { "cleanup", "sampler", "manifest-missing", "source-hash", "different-run", "formal" })
        {
            var old = GcuMonsterProbeHistoryTests.Probe(60, true);
            var r = new RecoveryFiles(old, schema: 2); r.Complete();
            await Allowed(old);
            if (fault == "cleanup") { old.Worker!["cleanupConfirmed"] = false; old.Result["work"]!["cleanupConfirmed"] = false; }
            if (fault == "sampler") Edit(old.Manifest!, n => n["captureTrace"]!["monsterProbe"]!["energySamplingJoined"] = false);
            if (fault is "cleanup" or "sampler") { GcuMonsterProbeHistoryTests.Save(old); r.BindSources(); }
            if (fault == "manifest-missing") Revoke(old.Manifest!);
            if (fault == "source-hash") File.AppendAllText(old.Run("Applied-profile.bin"), " ");
            if (fault == "different-run") Edit(r.FilePath("source.json"), n => n["sourceRunId"] = Guid.NewGuid());
            if (fault == "formal") { r.Result["FormalEligible"] = true; r.SaveCompletion(); }
            await Blocked(old, "60 W " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryRejectsExtraWrongPowerStates()
    {
        foreach (int power in new[] { 60, 75 })
        foreach (bool restore in new[] { false, true })
        foreach (string stage in restore ? new[] { "Current", "BeforeRestoreRequest", "Restored" } : new[] { "Current" })
        {
            var r = new RecoveryFiles(GcuMonsterProbeHistoryTests.Probe(power, true), restore, schema: 2); r.Complete();
            await Allowed(r.Old);
            var extra = r.Result["observations"]!["Current"]!["before"]!.DeepClone();
            extra["CPU_PL1"] = power == 60 ? 75 : 60;
            if (stage == "BeforeRestoreRequest") Edit(r.Stage(stage), n => n["value"]!["observedStates"]!.AsArray().Add(extra));
            else r.EditObservation(stage, n => n["observedStates"]!.AsArray().Add(extra));
            await Blocked(r.Old, "extra wrong-power state in " + stage);
        }
    }

    private static async Task GcuRecoveryHistoryBindsNestedOriginalFiles()
    {
        var old = Failed(cpu: false);
        string evidence = old.Run("details/original.log");
        Directory.CreateDirectory(Path.GetDirectoryName(evidence)!);
        File.WriteAllText(evidence, "original detail");
        var r = new RecoveryFiles(old, schema: 2); r.Complete();
        await Allowed(old);
        File.AppendAllText(evidence, "changed");
        await Blocked(old, "nested original bytes changed");
    }

    private static async Task GcuRecoveryHistoryBindsFailedAuxiliaryObservations()
    {
        foreach (string stage in new[] { "ApplyPending0", "RestorePending1", "ApplyIdentity", "RestoreIdentity", "BeforeRestore" })
        foreach (bool invalid in new[] { false, true })
        {
            var old = Failed(cpu: false);
            var value = old.Result["observations"]![stage.StartsWith("Apply", StringComparison.Ordinal) ? "Baseline" : "Applied"]!.DeepClone();
            value["valid"] = !invalid;
            if (stage.EndsWith("Identity", StringComparison.Ordinal))
            {
                value["serviceOnly"] = true; value["identity"] = "changed-service-instance";
                value["observedStates"] = new JsonArray(); value["snapshot"] = null;
            }
            old.Result["observations"]![stage] = value;
            old.WriteStage(stage, value); old.SaveCompletion();
            var r = new RecoveryFiles(old, schema: 2); r.Complete();
            await Allowed(old);
            if (value["snapshot"] is not null)
            {
                value["snapshot"]!["profileSha256"] = new string('0', 64);
                old.WriteStage(stage, value); old.SaveCompletion(); r.BindSources();
                await Blocked(old, "auxiliary snapshot hash " + stage);
            }
        }
    }

    private static async Task GcuRecoveryHistoryRejectsOriginalExtraWrongPower()
    {
        foreach (string stage in new[] { "Baseline", "Applied" })
        {
            var old = Failed(cpu: false);
            var r = new RecoveryFiles(old); r.Complete();
            await Allowed(old);
            var value = old.Result["observations"]![stage]!;
            var extra = value["before"]!.DeepClone(); extra["CPU_PL1"] = 60;
            value["observedStates"]!.AsArray().Add(extra);
            old.WriteStage(stage, value); old.SaveCompletion();
            r.BindSources();
            await Blocked(old, "original extra wrong-power state " + stage);
        }
    }

    private static async Task GcuRecoveryHistoryWorkspaceReadonly()
    {
        string? reason = await GcuDiagnosticHistory.CheckAsync(JsonStore.AllowedWorkspaceRoot, CancellationToken.None);
        Console.WriteLine(JsonSerializer.Serialize(new { allowed = reason is null, reasons = reason is null ? Array.Empty<string>() : new[] { reason } }));
        TestAssert.True(reason is not null && reason.Contains("00000000-0000-4000-8000-000000000008", StringComparison.Ordinal)
            && reason.Contains("缺少字段：runPath", StringComparison.Ordinal));
    }

    private static async Task GcuRecoveryHistoryIgnoresUnlaunchedPackages()
    {
        var old = Failed();
        var prepared = new RecoveryFiles(old);
        await Blocked(old, "prepared recovery is not an executed observation");
        new RecoveryFiles(old).Complete();
        await Allowed(old);
        TestAssert.True(!Directory.Exists(prepared.DirectoryPath));
        TestAssert.True(!File.Exists(Path.Combine(prepared.PackageDirectory, "launch.once")));
    }

    private static async Task GcuRecoveryHistoryBindsCheckAndSourceIdentifiers()
    {
        foreach (var (file, field) in new[]
        {
            ("package", "checkId"), ("package", "sourceRunId"), ("package", "sourceIdentity"),
            ("source", "checkId"), ("source", "sourceRunId"), ("launch", "checkId"), ("launch", "sourceRunId"),
            ("Current", "checkId"), ("Current", "sourceRunId"), ("BeforeRestoreRequest", "checkId"), ("BeforeRestoreRequest", "sourceRunId"),
            ("Restored", "checkId"), ("Restored", "sourceRunId"), ("Protocol", "checkId"), ("Protocol", "sourceRunId"),
            ("Finished", "checkId"), ("Finished", "sourceRunId"), ("completion", "checkId"), ("completion", "sourceRunId")
        })
        {
            var r = Recovered();
            await Allowed(r.Old);
            string path = file switch
            {
                "package" => r.PackagePath,
                "source" => r.FilePath("source.json"),
                "launch" => Path.Combine(r.PackageDirectory, "launch-completion.json"),
                "completion" => r.FilePath("completion.json"),
                _ => r.Stage(file)
            };
            Edit(path, json => json[field] = Guid.NewGuid().ToString("D"));
            await Blocked(r.Old, file + ":" + field);
        }
        var started = Recovered();
        await Allowed(started.Old);
        File.WriteAllText(started.FilePath("started.once"), started.Old.Id.ToString("D"));
        await Blocked(started.Old, "started.once uses RunId instead of CheckId");
    }

    private static async Task GcuRecoveryHistoryRequiresPreparedPackageAndLaunch()
    {
        foreach (string fault in new[] { "version", "kind", "status", "executed", "package-missing", "launch-missing", "launch-malformed", "launch-completion-missing", "launch-path", "launch-status", "launch-error" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            switch (fault)
            {
                case "version": Edit(r.PackagePath, n => n["schemaVersion"] = 99); break;
                case "kind": Edit(r.PackagePath, n => n["kind"] = "offline_simulation"); break;
                case "status": Edit(r.PackagePath, n => n["status"] = "completed"); break;
                case "executed": Edit(r.PackagePath, n => n["executed"] = true); break;
                case "package-missing": Revoke(r.PackagePath); break;
                case "launch-missing": Revoke(Path.Combine(r.PackageDirectory, "launch.once")); break;
                case "launch-malformed": File.WriteAllText(Path.Combine(r.PackageDirectory, "launch.once"), "not a timestamp"); break;
                case "launch-completion-missing": Revoke(Path.Combine(r.PackageDirectory, "launch-completion.json")); break;
                case "launch-path": Edit(Path.Combine(r.PackageDirectory, "launch-completion.json"), n => n["path"] = r.Old.DirectoryPath); break;
                case "launch-status": Edit(Path.Combine(r.PackageDirectory, "launch-completion.json"), n => n["status"] = "failed"); break;
                case "launch-error": Edit(Path.Combine(r.PackageDirectory, "launch-completion.json"), n => n["error"] = "close failed"); break;
            }
            await Blocked(r.Old, fault);
        }
    }

    private static async Task GcuRecoveryHistoryRejectsOutOfScopePackages()
    {
        foreach (var (field, value) in new (string, object)[]
        {
            ("operatingMode", 2), ("profileIndex", 1), ("profileName", "Mode1_Profile2"), ("applyRequests", 1),
            ("restorePl1", 75), ("maxRestoreRequests", 2), ("maxGetStatus", 5), ("maxObservationGroups", 3),
            ("load", true), ("openOfficialUi", true), ("waitSeconds", 30), ("reconnect", true),
            ("atomicOwnership", true), ("formalEligible", true), ("unlocksHistory", true)
        })
        {
            var r = Recovered();
            await Allowed(r.Old);
            Edit(r.PackagePath, n => n["scope"]![field] = JsonSerializer.SerializeToNode(value));
            await Blocked(r.Old, "package scope " + field);
        }
    }

    private static async Task GcuRecoveryHistoryRequiresCompleteSourceSet()
    {
        foreach (string fault in new[] { "control-json", "control-log", "package", "launch", "capture", "nested-capture", "duplicate", "extra", "escape", "new-source-file" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            var files = r.Source["files"]!.AsArray();
            if (fault is "control-json" or "control-log" or "package" or "launch" or "capture" or "nested-capture")
            {
                string suffix = fault switch
                {
                    "control-json" => "/000001-Baseline.json", "control-log" => "/cpu-stdout.log", "package" => "/package.json",
                    "launch" => "/launch-completion.json", "capture" => "/blender-open-data-manifest.json", _ => "/preparation/scenes_download.stdout.txt"
                };
                files.Remove(files.Single(n => n!["path"]!.GetValue<string>().EndsWith(suffix, StringComparison.Ordinal)));
            }
            if (fault == "duplicate") files.Add(files[0]!.DeepClone());
            if (fault == "escape") files[0]!["path"] = "../outside-source.json";
            if (fault == "extra")
            {
                string extra = Path.Combine(r.Old.Root, "unrelated.json");
                Write(extra, new { unrelated = true });
                files.Add(JsonSerializer.SerializeToNode(new { path = "unrelated.json", sha256 = Hash(extra) }));
            }
            if (fault == "new-source-file") File.WriteAllText(r.Old.Run("later-source.log"), "not bound at recovery time");
            r.SaveSourceLists();
            await Blocked(r.Old, "source set " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryBindsSourceHashesToPackage()
    {
        foreach (string fault in new[] { "source-hash", "package-hash", "package-omitted", "package-duplicate" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            string path = r.Source["files"]![0]!["path"]!.GetValue<string>();
            if (fault == "source-hash")
            {
                r.Source["files"]![0]!["sha256"] = new string('0', 64);
                r.SaveSourceLists();
            }
            else
            {
                var list = r.Package["files"]!.AsArray();
                var item = list.Single(n => n!["path"]!.GetValue<string>() == path)!;
                if (fault == "package-hash") item["sha256"] = new string('0', 64);
                if (fault == "package-omitted") list.Remove(item);
                if (fault == "package-duplicate") list.Add(item.DeepClone());
                Write(r.PackagePath, r.Package);
            }
            await Blocked(r.Old, fault);
        }
    }

    private static async Task GcuRecoveryHistoryRechecksOriginalBytes()
    {
        foreach (string fault in new[] { "control", "control-log", "package", "launch", "manifest", "nested-capture" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            string path = fault switch
            {
                "control" => r.Old.Run("completion.json"), "control-log" => r.Old.Run("cpu-stdout.log"),
                "package" => r.Old.PackagePath, "launch" => Path.Combine(r.Old.PackageDirectory, "launch.once"),
                "manifest" => r.Old.Manifest!, _ => Path.Combine(Path.GetDirectoryName(r.Old.Manifest!)!, "preparation", "scenes_download.stdout.txt")
            };
            File.AppendAllText(path, " ");
            await Blocked(r.Old, "changed source bytes: " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryAllowsHistoricalScriptUpgrade()
    {
        var r = Recovered();
        await Allowed(r.Old);
        File.WriteAllText(Path.Combine(r.Old.Root, ".tools", "gcu-pl1-control", "historical-recovery.ps1"), "# upgraded script, never executed");
        File.WriteAllText(Path.Combine(r.Old.Root, "historical-source.ps1"), "# upgraded legacy script, never executed");
        await Allowed(r.Old);
    }

    private static async Task GcuRecoveryHistoryRequiresOriginalProfileBytes()
    {
        foreach (string stage in new[] { "Current", "Restored" })
        foreach (string fault in new[] { "gpu", "activated", "name", "cpu", "main-option", "raw-whitespace", "snapshot-hash", "snapshot-path" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            r.EditObservation(stage, value =>
            {
                var snapshot = value["snapshot"]!;
                string kind = fault == "main-option" ? "mainOption" : "profile";
                string path = r.FilePath(snapshot[kind + "File"]!.GetValue<string>());
                if (fault == "snapshot-hash") { snapshot["profileSha256"] = new string('0', 64); return; }
                if (fault == "snapshot-path") { snapshot["profileFile"] = "../other-check/profile.bin"; return; }
                if (fault == "raw-whitespace") File.AppendAllText(path, " ");
                else Edit(path, n =>
                {
                    if (fault == "gpu") n["GPU"]!["Offset"] = 200;
                    if (fault == "activated") { n["Activated"] = false; snapshot["activated"] = false; }
                    if (fault == "name") { n["Name"] = "Mode1_Profile2"; snapshot["name"] = "Mode1_Profile2"; }
                    if (fault == "cpu") { n["CPU"]!["AmdSPL"] = 54; snapshot["amdSpl"] = 54; }
                    if (fault == "main-option") n["OperatingMode"] = 2;
                });
                snapshot[kind + "Sha256"] = Hash(path);
            });
            await Blocked(r.Old, stage + " " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryRequiresConsistentObservations()
    {
        foreach (string stage in new[] { "Current", "Restored" })
        foreach (string fault in new[] { "valid", "identity", "identityBefore", "identityAfter", "before", "after", "observed-conflict", "firmware", "firmwareClosed", "comparison", "phase", "differences", "serviceOnly" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            r.EditObservation(stage, n =>
            {
                if (fault == "valid") n["valid"] = false;
                if (fault is "identity" or "identityBefore" or "identityAfter") n[fault] = "different-service-instance";
                if (fault is "before" or "after") n[fault]!["CPU_PL1"] = 79;
                if (fault == "observed-conflict") n["observedStates"]![0]!["CPU_AmdSPPT"] = 54;
                if (fault == "firmware") n["firmware"]![0] = 79;
                if (fault == "firmwareClosed") n["firmwareClosed"] = false;
                if (fault == "comparison") n["comparison"]!["matched"] = false;
                if (fault == "phase") n["comparison"]!["phase"] = stage == "Current" ? "Restored" : "Applied";
                if (fault == "differences") n["comparison"]!["differences"]!.AsArray().Add("GPU.Offset");
                if (fault == "serviceOnly") n["serviceOnly"] = true;
            });
            await Blocked(r.Old, stage + " " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryRequiresMatchingStageSummaries()
    {
        foreach (string fault in new[] { "stage-only", "completion-only", "missing-summary", "duplicate-stage", "unknown-stage", "stage-name", "duplicate-json" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            switch (fault)
            {
                case "stage-only": Edit(r.Stage("Current"), n => n["value"]!["identity"] = "other"); break;
                case "completion-only": Edit(r.FilePath("completion.json"), n => n["value"]!["closed"] = false); break;
                case "missing-summary": r.Result["observations"]!.AsObject().Remove("Restored"); r.SaveCompletion(); break;
                case "duplicate-stage": File.Copy(r.Stage("Current"), r.FilePath("000009-Current.json")); break;
                case "unknown-stage": Write(r.FilePath("000009-Unknown.json"), new { checkId = r.Id, sourceRunId = r.Old.Id, stage = "Unknown", value = new { } }); break;
                case "stage-name": Edit(r.Stage("Current"), n => n["stage"] = "Restored"); break;
                case "duplicate-json":
                    string json = File.ReadAllText(r.FilePath("completion.json"));
                    File.WriteAllText(r.FilePath("completion.json"), json[..^1] + ",\"checkId\":\"" + r.Id + "\"}");
                    break;
            }
            await Blocked(r.Old, fault);
        }
    }

    private static async Task GcuRecoveryHistoryRejectsFailedOrIncompleteChecks()
    {
        foreach (string fault in new[] { "failed", "cancelled-status", "cancelled-flag", "cancel-marker", "unconfirmed", "closed", "evidenceComplete", "errors", "simulation",
            "hardwareVerified", "recoveryConfirmed", "FormalEligible", "ConcurrencyVerified", "requestCorrelated", "serviceFreshnessConfirmed",
            "source-missing", "started-missing", "Current-missing", "Restored-missing", "Protocol-missing", "Finished-missing", "completion-missing" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            switch (fault)
            {
                case "failed": r.Result["status"] = "failed"; break;
                case "cancelled-status": r.Result["status"] = "cancelled"; break;
                case "cancelled-flag": r.Result["cancelled"] = true; break;
                case "cancel-marker": break;
                case "unconfirmed": r.Result["recovery"] = "unconfirmed"; break;
                case "closed": r.Result["closed"] = false; break;
                case "evidenceComplete": r.Result["evidenceComplete"] = false; break;
                case "errors": r.Result["errors"]!.AsArray().Add("firmware close failed"); break;
                case "simulation": r.Result["inputKind"] = "offline_simulation"; break;
                default: if (!fault.EndsWith("-missing", StringComparison.Ordinal)) r.Result[fault] = true; break;
            }
            r.SaveCompletion();
            if (fault == "cancel-marker") File.WriteAllText(r.FilePath("cancel.request"), "cancel");
            if (fault.EndsWith("-missing", StringComparison.Ordinal))
            {
                string name = fault[..^8];
                string path = name switch { "source" => r.FilePath("source.json"), "started" => r.FilePath("started.once"), "completion" => r.FilePath("completion.json"), _ => r.Stage(name) };
                Revoke(path);
            }
            await Blocked(r.Old, fault);
        }
    }

    private static async Task GcuRecoveryHistoryRequiresMatchingRestoreRequest()
    {
        foreach (string fault in new[] { "power", "identity", "matched", "cancelled", "pending-conflict", "request-missing", "attempt-flag", "second-request" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            if (fault == "request-missing") Revoke(r.Stage("BeforeRestoreRequest"));
            else if (fault == "attempt-flag") { r.Result["restoreAttempted"] = false; r.SaveCompletion(); }
            else if (fault == "second-request") File.Copy(r.Stage("BeforeRestoreRequest"), r.FilePath("000009-BeforeRestoreRequest.json"));
            else Edit(r.Stage("BeforeRestoreRequest"), n =>
            {
                var value = n["value"]!;
                if (fault == "power") value["PL1"] = "75";
                if (fault == "identity") value["identity"] = "other-service";
                if (fault == "matched") value["matched"] = false;
                if (fault == "cancelled") value["cancelled"] = true;
                if (fault == "pending-conflict")
                {
                    var state = r.Result["observations"]!["Current"]!["before"]!.DeepClone();
                    state["CPU_PL2"] = 79;
                    value["observedStates"]!.AsArray().Add(state);
                    value["observedStates"]!.AsArray().Add(r.Result["observations"]!["Current"]!["before"]!.DeepClone());
                }
            });
            await Blocked(r.Old, fault);
        }
    }

    private static async Task GcuRecoveryHistoryRequiresZeroWriteAtOriginalPower()
    {
        foreach (string fault in new[] { "attempt-flag", "request", "phase" })
        {
            var r = Recovered(restore: false);
            await Allowed(r.Old);
            if (fault == "attempt-flag") { r.Result["restoreAttempted"] = true; r.SaveCompletion(); }
            if (fault == "request") r.WriteStage("BeforeRestoreRequest", JsonSerializer.SerializeToNode(new { PL1 = "80", identity = "fixture", matched = true, cancelled = false, observedStates = Array.Empty<object>() })!);
            if (fault == "phase") r.EditObservation("Current", n => n["comparison"]!["phase"] = "Applied");
            await Blocked(r.Old, "zero-write " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryDoesNotReuseRevokedEvidence()
    {
        var r = Recovered();
        await Allowed(r.Old);
        Revoke(r.FilePath("completion.json"));
        await Blocked(r.Old, "completion revoked after successful read");
        await Blocked(r.Old, "second read must not reuse cached approval");
    }

    private static async Task GcuRecoveryHistoryRequiresProtocolRequestCounts()
    {
        foreach (bool restore in new[] { false, true })
        foreach (string fault in new[] { "empty", "missing-connect", "extra-connect", "missing-subscribe", "extra-subscribe", "missing-publish", "extra-publish" })
        {
            var r = Recovered(restore: restore);
            await Allowed(r.Old);
            Edit(r.Stage("Protocol"), n =>
            {
                if (fault == "empty") { n["value"] = new JsonArray(); return; }
                var events = n["value"]!.AsArray();
                string kind = fault[(fault.IndexOf('-') + 1)..];
                var item = events.First(entry => entry!["kind"]!.GetValue<string>() == kind)!;
                if (fault.StartsWith("missing-", StringComparison.Ordinal)) events.Remove(item);
                else events.Add(item.DeepClone());
            });
            await Blocked(r.Old, (restore ? "restore " : "zero-write ") + fault);
        }
    }

    private static async Task GcuRecoveryHistoryChecksEveryLaunchedRecovery()
    {
        foreach (string fault in new[] { "unfinished-later", "failed-later", "failed-earlier", "orphan-source" })
        {
            var first = Recovered();
            await Allowed(first.Old);
            var second = new RecoveryFiles(first.Old);
            if (fault == "unfinished-later") second.Launch();
            else
            {
                second.Complete();
                await Allowed(first.Old);
                if (fault == "orphan-source") Edit(second.PackagePath, n => n["sourceRunId"] = Guid.NewGuid().ToString("D"));
                else
                {
                    var failed = fault == "failed-earlier" ? first : second;
                    failed.Result["status"] = "failed";
                    failed.Result["errors"]!.AsArray().Add("later connection close failed");
                    failed.SaveCompletion();
                }
            }
            await Blocked(first.Old, fault);
        }
    }

    private static async Task GcuRecoveryHistoryOnlyUnblocksItsSourceRun()
    {
        var r = Recovered();
        await Allowed(r.Old);
        var other = Failed(r.Old.Root);
        await Blocked(r.Old, "different RunId remains unconfirmed");
        new RecoveryFiles(other).Complete();
        await Allowed(r.Old);
    }

    private static async Task GcuRecoveryHistoryStillRequiresCpuCleanup()
    {
        foreach (string fault in new[] { "settled", "cleanup", "worker", "worker-cleanup", "cleanup-errors", "trace-cleanup" })
        {
            var r = Recovered();
            await Allowed(r.Old);
            var old = r.Old;
            if (fault == "settled") old.Result["work"]!["settled"] = false;
            if (fault == "cleanup") old.Result["work"]!["cleanupConfirmed"] = false;
            if (fault == "worker") old.Result["work"]!["workerResult"] = null;
            if (fault == "worker-cleanup") { old.Worker!["cleanupConfirmed"] = false; old.WriteWorker(); }
            if (fault == "cleanup-errors") { old.Worker!["cleanupErrors"] = new JsonArray("reader close unknown"); old.WriteWorker(); }
            if (fault == "trace-cleanup")
            {
                Edit(old.Manifest!, n => n["captureTrace"]!["cleanup"]!["captureReturned"] = false);
                old.Worker!["manifestSha256"] = Hash(old.Manifest!);
                old.WriteWorker();
            }
            old.SaveCompletion();
            r.BindSources();
            await Blocked(old, "power recovery cannot replace CPU cleanup: " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryStillRequiresTrustedBaselineAndApplied()
    {
        foreach (string stage in new[] { "Baseline", "Applied" })
        foreach (string fault in new[] { "invalid", "firmware", "identity", "field", "serviceOnly" })
        {
            var r = Recovered(cpu: false);
            await Allowed(r.Old);
            var value = r.Old.Result["observations"]![stage]!;
            if (fault == "invalid") value["valid"] = false;
            if (fault == "firmware") value["firmware"]![0] = 79;
            if (fault == "identity") value["identityAfter"] = "other-instance";
            if (fault == "field") value["observedStates"]![0]!["CPU_PL2"] = 79;
            if (fault == "serviceOnly") value["serviceOnly"] = true;
            r.Old.WriteStage(stage, value);
            r.Old.SaveCompletion();
            r.BindSources();
            await Blocked(r.Old, "original " + stage + " " + fault);
        }
    }

    private static async Task GcuRecoveryHistoryPreservesLegacyUiReceiptRules()
    {
        var ui = await CpuRecoveryReviewTests.Fixture.Create();
        var old = Failed(ui.Root);
        new RecoveryFiles(old).Complete();
        await Allowed(old);
        var reader = new CpuGpuHistoryReader(ui.Root);
        TestAssert.True(await reader.CheckAsync(CancellationToken.None) is not null);
        TestAssert.Equal<int?>(1, await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--check-measurement-history"], ui.Root, new StringWriter()));
        var review = await ui.Runner.ReviewRecoveryAsync(ui.Id, CancellationToken.None);
        TestAssert.True(review.Passed);
        TestAssert.Equal<int?>(0, await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--check-measurement-history"], ui.Root, new StringWriter()));
        File.AppendAllText(ui.AttemptPath(review.CheckId), " ");
        TestAssert.Equal<int?>(1, await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--check-measurement-history"], ui.Root, new StringWriter()));
        await Allowed(old);
    }

    private static async Task GcuRecoveryHistoryCliRemainsReadonly()
    {
        var r = Recovered();
        foreach (bool revoked in new[] { false, true })
        {
            if (revoked) Revoke(r.FilePath("completion.json"));
            var before = Hashes(r.Old.Root);
            var output = new StringWriter();
            TestAssert.Equal<int?>(revoked ? 1 : 0, await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--check-measurement-history"], r.Old.Root, output));
            TestAssert.Equal(!revoked, JsonNode.Parse(output.ToString())!["allowed"]!.GetValue<bool>());
            Unchanged(r.Old.Root, before);
        }
    }

    private static async Task GcuRecoveryHistoryRechecksAfterAppStartup()
    {
        foreach (bool combined in new[] { false, true })
        {
            var r = Recovered();
            await Allowed(r.Old);
            var fixture = new ControllerFixture();
            int writes = 0;
            var runner = new CpuGpuMeasurementRunner((_, _) => { writes++; throw new Exception("must not run CPU"); },
                (_, _) => throw new Exception("must not run GPU"), r.Old.Root);
            var vm = new MainViewModel(new DispatcherQueue(), fixture.Hardware, fixture.Runner, fixture.Monitor, fixture.Store, fixture.Official,
                gamePl1Run: (_, _) => { writes++; throw new Exception("must not write PL1"); }, workspaceRoot: r.Old.Root, cpuGpuRunner: runner);
            vm.SelectedModeIndex = (int)OperatingMode.Gaming;
            await vm.InitializeAsync();
            Revoke(r.FilePath("completion.json"));
            if (combined) await vm.RequestCpuGpuAsync(); else await vm.RequestGamePl1Async(true);
            TestAssert.Equal(0, writes);
            TestAssert.True(!vm.CanRunCpuGpu && !vm.CanRunGamePl1 && vm.CanLoadCpuGpu);
            TestAssert.True(vm.CpuGpuText.Contains(r.Old.Id.ToString("D")) || vm.CpuGpuText.Contains(r.Id.ToString("D")));
        }
    }

    internal static Files Failed(string? root = null, bool cpu = true)
    {
        var old = new Files(root ?? Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "s2-build", "fixtures", "recovery-history-tests", Guid.NewGuid().ToString("N")));
        old.Package(cpu ? 2 : 1);
        old.Complete(cpu, recoveryUnconfirmed: true);
        File.WriteAllText(old.Run("cpu-stdout.log"), "historical output\n");
        if (old.Manifest is not null)
        {
            string preparation = Path.Combine(Path.GetDirectoryName(old.Manifest)!, "preparation");
            Directory.CreateDirectory(preparation);
            File.WriteAllText(Path.Combine(preparation, "scenes_download.stdout.txt"), "historical preparation\n");
        }
        return old;
    }

    private static RecoveryFiles Recovered(bool restore = true, bool cpu = true)
    {
        var r = new RecoveryFiles(Failed(cpu: cpu), restore);
        r.Complete();
        return r;
    }

    private static void Edit(string path, Action<JsonNode> change)
    {
        var value = Read(path);
        change(value);
        Write(path, value);
    }

    // 每个入口包含多组真实文件原件校验，沿用3秒单场景预算会截断回归。
    private static Action Case(Func<Task> body) => () => body().WaitAsync(TimeSpan.FromSeconds(30)).GetAwaiter().GetResult();

    private static void Revoke(string path) => File.Move(path, path + ".revoked");

    private static async Task Allowed(Files old)
    {
        string? reason = await GcuDiagnosticHistory.CheckAsync(old.Root, CancellationToken.None);
        if (reason is not null) throw new Exception("Valid independent recovery was blocked: " + reason);
    }

    private static async Task Blocked(Files old, string fault)
    {
        string? reason = await GcuDiagnosticHistory.CheckAsync(old.Root, CancellationToken.None);
        if (reason is null) throw new Exception("History allowed invalid evidence: " + fault);
    }

    private static Dictionary<string, string> Hashes(string root) =>
        Directory.GetFiles(root, "*", SearchOption.AllDirectories).ToDictionary(path => path, Hash);

    private static void Unchanged(string root, Dictionary<string, string> before)
    {
        var after = Hashes(root);
        TestAssert.Equal(before.Count, after.Count);
        foreach (var pair in before) TestAssert.Equal(pair.Value, after[pair.Key]);
    }

    internal sealed class RecoveryFiles
    {
        internal readonly Files Old;
        internal readonly Guid Id = Guid.NewGuid();
        internal readonly bool Restore;
        internal JsonNode Package;
        internal JsonNode Source;
        internal JsonNode Result = null!;
        internal string DirectoryPath => Path.Combine(Old.Root, ".tools", "gcu-pl1-control", "recovery-checks", Id.ToString("N"));
        internal string PackageDirectory => Path.Combine(Old.Root, ".tools", "gcu-pl1-control", "recovery-packages", Id.ToString("N"));
        internal string PackagePath => Path.Combine(PackageDirectory, "package.json");
        internal string FilePath(string name) => Path.Combine(DirectoryPath, name);
        internal string Stage(string name) => FilePath(name switch
        {
            "Current" => "000001-Current.json",
            "BeforeRestoreRequest" => "000002-BeforeRestoreRequest.json",
            "Restored" => "000003-Restored.json",
            "Protocol" => Restore ? "000004-Protocol.json" : "000002-Protocol.json",
            "Finished" => Restore ? "000005-Finished.json" : "000003-Finished.json",
            _ => throw new ArgumentException(name)
        });

        internal RecoveryFiles(Files old, bool restore = true, int schema = 1)
        {
            Old = old;
            Restore = restore;
            Source = JsonSerializer.SerializeToNode(new { checkId = Id, sourceRunId = old.Id, files = Array.Empty<object>() })!;
            Package = JsonSerializer.SerializeToNode(new { schemaVersion = 1, kind = "independent_recovery", checkId = Id, status = "prepared", executed = false,
                sourceRunId = old.Id, sourceIdentity = "fixture", createdAtUtc = DateTimeOffset.UtcNow,
                runtime = new { processArchitecture = "X64", powershellVersion = "7.6.9", framework = ".NET 10.0.14" },
                scope = new { operatingMode = 1, profileIndex = 0, profileName = "Mode1_Profile1", applyRequests = 0, restorePl1 = 80,
                    maxRestoreRequests = 1, maxGetStatus = 4, maxObservationGroups = 2, load = false, openOfficialUi = false, waitSeconds = 0,
                    reconnect = false, serviceMaySaveOfficialProfileAndLogs = true, atomicOwnership = false, formalEligible = false, unlocksHistory = false },
                files = Array.Empty<object>() })!;
            if (schema == 2)
            {
                int power = Read(old.PackagePath)["scope"]!["applyPl1"]!.GetValue<int>();
                Package["schemaVersion"] = 2; Package["appliedPl1"] = power;
                Source["schemaVersion"] = 2; Source["appliedPl1"] = power; Source["baselinePl1"] = 80;
            }
            BindSources();
        }

        internal void BindSources()
        {
            var paths = Directory.GetFiles(Old.DirectoryPath, "*", SearchOption.AllDirectories)
                .Concat(new[] { Old.PackagePath, Path.Combine(Old.PackageDirectory, "launch.once"), Path.Combine(Old.PackageDirectory, "launch-completion.json") });
            if (Old.Manifest is not null) paths = paths.Concat(Directory.GetFiles(Path.GetDirectoryName(Old.Manifest)!, "*", SearchOption.AllDirectories));
            Source["files"] = JsonSerializer.SerializeToNode(paths.Select(path => new { path = Path.GetRelativePath(Old.Root, path).Replace('\\', '/'), sha256 = Hash(path) }).ToArray());
            Package["files"] = Source["files"]!.DeepClone();
            Package["files"]!.AsArray().Insert(0, JsonSerializer.SerializeToNode(new { path = ".tools/gcu-pl1-control/historical-recovery.ps1", sha256 = new string('A', 64) }));
            Write(PackagePath, Package);
            if (Directory.Exists(DirectoryPath)) Write(FilePath("source.json"), Source);
        }

        internal void Launch()
        {
            File.WriteAllText(Path.Combine(PackageDirectory, "launch.once"), DateTimeOffset.UtcNow.ToString("O"));
        }

        internal void SaveSourceLists()
        {
            Package["files"] = Source["files"]!.DeepClone();
            Package["files"]!.AsArray().Insert(0, JsonSerializer.SerializeToNode(new { path = ".tools/gcu-pl1-control/historical-recovery.ps1", sha256 = new string('A', 64) }));
            Write(PackagePath, Package);
            Write(FilePath("source.json"), Source);
        }

        internal void EditObservation(string stage, Action<JsonNode> change)
        {
            var value = Result["observations"]![stage]!;
            change(value);
            WriteStage(stage, value);
            SaveCompletion();
        }

        internal void Complete()
        {
            Launch();
            Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(FilePath("started.once"), Id.ToString("D"));
            Write(FilePath("source.json"), Source);
            var observations = new JsonObject { ["Current"] = Observation("Current", Restore ? "Applied" : "Baseline", Restore ? "Applied" : "Restored") };
            WriteStage("Current", observations["Current"]!);
            if (Restore)
            {
                WriteStage("BeforeRestoreRequest", JsonSerializer.SerializeToNode(new { PL1 = "80", identity = "fixture", matched = true,
                    cancelled = false, observedStates = Array.Empty<object>() })!);
                observations["Restored"] = Observation("Restored", "Baseline", "Restored");
                WriteStage("Restored", observations["Restored"]!);
            }
            Result = JsonSerializer.SerializeToNode(new { inputKind = "field_diagnostic", status = "diagnostic_completed", recovery = "observed_original",
                restoreAttempted = Restore, cancelled = false, closed = true, evidenceComplete = true, hardwareVerified = false, recoveryConfirmed = false,
                FormalEligible = false, ConcurrencyVerified = false, requestCorrelated = false, serviceFreshnessConfirmed = false,
                fullServiceMemoryRecovery = "unconfirmed", errors = Array.Empty<string>() })!;
            Result["observations"] = observations;
            if (!Restore && Package["schemaVersion"]!.GetValue<int>() == 2) Result["recovery"] = "observed_original_without_restore";
            WriteStage("Protocol", Protocol());
            SaveCompletion();
        }

        private JsonNode Observation(string stage, string original, string phase)
        {
            var value = Old.Result["observations"]![original]!.DeepClone();
            string prefix = stage == "Current" ? "000001-Current-0001" : "000003-Restored-0002";
            foreach (string kind in new[] { "profile", "mainOption" })
            {
                string filename = prefix + "-" + kind + ".bin";
                File.Copy(Old.Run(value["snapshot"]![kind + "File"]!.GetValue<string>()), FilePath(filename));
                value["snapshot"]![kind + "File"] = filename;
            }
            value["requestCorrelated"] = false;
            value["serviceFreshnessConfirmed"] = false;
            value["firmwareClosed"] = true;
            value["comparison"] = JsonSerializer.SerializeToNode(new { matched = true, phase, differences = Array.Empty<string>() });
            value["timings"] = JsonSerializer.SerializeToNode(new[] { "identity_before", "query_before", "profile", "firmware", "query_after", "identity_after" }
                .Select((kind, i) => new { kind, startedTick = 100L + i * 10, completedTick = 105L + i * 10,
                    startedAtUtc = DateTimeOffset.UtcNow, completedAtUtc = DateTimeOffset.UtcNow }).ToArray());
            return value;
        }

        private JsonNode Protocol()
        {
            var records = new JsonArray();
            long tick = 1;
            void Add(string kind, int packetId)
            {
                var entry = JsonSerializer.SerializeToNode(new { kind, packetId, startedTick = tick++, completedTick = tick++ })!;
                if (kind.StartsWith("receive_", StringComparison.Ordinal)) entry["receivedAtUtc"] = DateTimeOffset.UtcNow;
                else { entry["startedAtUtc"] = DateTimeOffset.UtcNow; entry["completedAtUtc"] = DateTimeOffset.UtcNow; }
                records.Add(entry);
            }
            Add("connect", 0); Add("receive_Connack", 0); Add("subscribe", 1); Add("receive_Suback", 1);
            for (int packet = 2; packet <= (Restore ? 6 : 3); packet++)
            {
                Add("publish", packet); Add("receive_Pubrec", packet); Add("pubrel", packet);
                if (!Restore || packet != 4) Add("receive_Status", 0);
                Add("receive_Pubcomp", packet);
            }
            return records;
        }

        internal void WriteStage(string name, JsonNode value) => Write(Stage(name), new { checkId = Id, sourceRunId = Old.Id,
            stage = name, recordedAtUtc = DateTimeOffset.UtcNow, value });

        internal void SaveCompletion()
        {
            WriteStage("Finished", Result);
            Write(FilePath("completion.json"), Read(Stage("Finished")));
            Write(Path.Combine(PackageDirectory, "launch-completion.json"), new { checkId = Id, sourceRunId = Old.Id,
                status = Result["status"]!.GetValue<string>(), path = DirectoryPath, error = (string?)null });
        }
    }
}
