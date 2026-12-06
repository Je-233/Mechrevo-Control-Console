using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.App;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;
using static PerformanceTuner.Core.Tests.GcuRecoveryHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuCpuStageReaderTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuCpuReaderSeparatesCompleteAndSafe), ControllerFixture.Case(GcuCpuReaderSeparatesCompleteAndSafe)),
        (nameof(GcuCpuReaderRejectsForeignOrMissingEvidence), ControllerFixture.Case(GcuCpuReaderRejectsForeignOrMissingEvidence)),
        (nameof(GcuCpuReaderUsesOriginalRecoveryEvidence), ControllerFixture.Case(GcuCpuReaderUsesOriginalRecoveryEvidence)),
        (nameof(GcuCpuReaderExplainsRejectedMode), ControllerFixture.Case(GcuCpuReaderExplainsRejectedMode)),
        (nameof(GcuCpuRejectedHistoryShowsFactsWithoutRewriting), ControllerFixture.Case(GcuCpuRejectedHistoryShowsFactsWithoutRewriting)),
        (nameof(GcuCpuRejectionDetailsRequireVerifiedStableMode), ControllerFixture.Case(GcuCpuRejectionDetailsRequireVerifiedStableMode))
    ];

    internal static Files Rejected(int? beforeMode = 0, int? afterMode = 0)
    {
        var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/gfde/failure-details-tests", Guid.NewGuid().ToString("N")));
        f.Package(2); f.Start();
        var baseline = JsonSerializer.SerializeToNode(new { valid = false,
            before = new { OperatingMode = beforeMode }, after = new { OperatingMode = afterMode } })!;
        f.WriteStage("Baseline", baseline);
        f.WriteStage("Protocol", new JsonArray());
        f.Result = JsonSerializer.SerializeToNode(new { inputKind = "field_diagnostic", status = "rejected", recovery = "not_attempted",
            applyAttempted = false, restoreAttempted = false, evidenceComplete = true, closed = true,
            hardwareVerified = false, recoveryConfirmed = false, FormalEligible = false, ConcurrencyVerified = false,
            requestCorrelated = false, serviceFreshnessConfirmed = false, fullServiceMemoryRecovery = "unconfirmed", errors = Array.Empty<string>(),
            observations = new { Baseline = baseline } })!;
        f.SaveCompletion();
        return f;
    }

    private static async Task GcuCpuReaderExplainsRejectedMode()
    {
        var f = Rejected();
        var read = await ReadCpu(f);
        TestAssert.Equal("verified", read.Stage.EvidenceState);
        TestAssert.True(!read.Validation.CpuComplete && read.Validation.RecoverySafe);
        TestAssert.Equal("后台CPU阶段未完整成功，原始记录已保留。", read.Stage.Error);
        TestAssert.True(read.Stage.Measurement is null && read.Stage.CaptureId is null);
        TestAssert.True(read.Validation.Reason!.Contains("办公模式") && read.Validation.Reason.Contains("游戏模式 Profile-1"));
        TestAssert.True(read.Validation.Reason.Contains("只切换查看页"));
    }

    private static async Task GcuCpuRejectedHistoryShowsFactsWithoutRewriting()
    {
        var f = Rejected();
        var cpu = await ReadCpu(f);
        var saved = new CpuGpuRunResult(new(f.Id, OperatingMode.Gaming), "failed", null, null, cpu.Stage.Error) { GcuCpu = cpu.Stage };
        GcuCpuGpuMeasurementTests.Save(f, saved);
        var originals = Directory.GetFiles(f.Root, "*", SearchOption.AllDirectories).ToDictionary(path => path, Hash);
        var runner = new CpuGpuMeasurementRunner((_, _, _) => throw new Exception("must not start"), (_, _) => throw new Exception("must not resume"), f.Root);
        var read = await runner.ReadAsync(f.Id);
        TestAssert.True(!read.Completed && !read.RecoveryBlocked && read.Gpu is null);
        TestAssert.Equal(JsonSerializer.Serialize(saved.GcuCpu), JsonSerializer.Serialize(read.GcuCpu));
        string text = CpuGpuMeasurementText.Describe(read, runner.ResultPath(f.Id));
        TestAssert.True(text.Contains("办公模式") && text.Contains("游戏模式 Profile-1"));
        TestAssert.True(text.IndexOf("办公模式", StringComparison.Ordinal) < text.IndexOf("CPU原件：", StringComparison.Ordinal));
        TestAssert.True(text.Contains("未尝试修改CPU功耗，无需恢复") && text.Contains("CPU测量未启动"));
        TestAssert.True(!text.Contains("75 W") && !text.Contains("CPU清理：未知"));
        TestAssert.Equal(1, text.Split("CPU基线条件未通过").Length - 1);
        TestAssert.True(!text.Contains(cpu.Stage.Error!));
        TestAssert.True(CpuGpuMeasurementText.Describe(read with { Error = "保存失败：fixture" }, "fixture").Contains("保存失败：fixture"));
        var saveFailed = await CpuGpuMeasurement.RunGcuAsync(saved.Request,
            (_, _, _) => Task.FromResult(new GcuCpuRunOutcome(GcuCpuLaunchState.Launched, true, false, cpu, null)),
            (_, _) => throw new Exception("must not start GPU"), _ => throw new IOException("fixture"), _ => { }, CancellationToken.None);
        string saveText = CpuGpuMeasurementText.Describe(saveFailed, "fixture");
        TestAssert.True(saveText.Contains("共同结果保存失败：fixture"));
        TestAssert.Equal(1, saveText.Split("CPU基线条件未通过").Length - 1);
        TestAssert.True(saveFailed.Error!.Contains("CPU基线条件未通过"));
        foreach (var original in originals) TestAssert.Equal(original.Value, Hash(original.Key));
        TestAssert.True(await runner.CheckRecoveryHistoryAsync(CancellationToken.None) is null);
    }

    private static async Task GcuCpuRejectionDetailsRequireVerifiedStableMode()
    {
        foreach (var modes in new[] { (Before: (int?)0, After: (int?)1), (Before: (int?)null, After: (int?)0), (Before: (int?)1, After: (int?)1) })
        {
            var f = Rejected(modes.Before, modes.After);
            var read = await ReadCpu(f);
            TestAssert.Equal("verified", read.Stage.EvidenceState);
            TestAssert.True(read.Validation.RecoverySafe && read.Validation.Reason!.Contains("CPU基线条件未通过"));
            TestAssert.True(!read.Validation.Reason!.Contains("办公模式"));
        }
        var sparse = Rejected();
        sparse.WriteStage("Baseline", new JsonObject { ["valid"] = false }); sparse.SaveCompletion();
        TestAssert.True((await ReadCpu(sparse)).Validation.RecoverySafe);

        var differentSummary = Rejected();
        differentSummary.Result["observations"]!["Baseline"]!["before"]!["OperatingMode"] = 1;
        differentSummary.Result["observations"]!["Baseline"]!["after"]!["OperatingMode"] = 1;
        differentSummary.SaveCompletion();
        TestAssert.True((await ReadCpu(differentSummary)).Validation.Reason!.Contains("办公模式"));

        File.AppendAllText(differentSummary.Run("000001-Baseline.json"), " ");
        var invalid = await ReadCpu(differentSummary);
        TestAssert.Equal("unverified", invalid.Stage.EvidenceState);
        TestAssert.True(!invalid.Validation.RecoverySafe);
        var result = new CpuGpuRunResult(new(differentSummary.Id, OperatingMode.Gaming), "failed", null, null, invalid.Stage.Error)
            { GcuCpu = invalid.Stage, GcuValidation = invalid.Validation };
        string text = CpuGpuMeasurementText.Describe(result, "fixture");
        TestAssert.True(!text.Contains("办公模式") && !text.Contains("无需恢复"));
    }

    private static async Task GcuCpuReaderSeparatesCompleteAndSafe()
    {
        var f = Complete();
        var complete = await ReadCpu(f);
        TestAssert.True(complete.Validation.CpuComplete && complete.Validation.RecoverySafe);
        TestAssert.True(complete.Validation.IndependentRecoveryCheckId is null);
        TestAssert.Equal(f.Id, complete.Stage.RunId);
        TestAssert.Equal(Hash(f.PackagePath), complete.Stage.PackageSha256);
        TestAssert.Equal<Guid?>(f.Capture, complete.Stage.CaptureId);
        TestAssert.Equal("verified", complete.Stage.EvidenceState);
        TestAssert.Equal("diagnostic_completed", complete.Stage.DiagnosticStatus);
        TestAssert.Equal("observed_original", complete.Stage.OriginalRecovery);
        TestAssert.Equal<bool?>(true, complete.Stage.CleanupConfirmed);
        TestAssert.Equal("gcu_service_diagnostic", complete.Stage.Kind);
        TestAssert.True(!complete.Stage.FormalEligible && complete.Stage.ActualAverageClockMHz is null);
        TestAssert.True(complete.Stage.SessionError is null && complete.Stage.Error is null);
        TestAssert.Equal(7, complete.Stage.Measurement!.Rounds.Count);
        TestAssert.Equal(3, complete.Stage.Measurement.Rounds.Count(round => round.Phase == "scoring"));
        TestAssert.Equal<double?>(540, complete.Stage.Measurement.MeanSamplesPerMinute);
        foreach (string path in new[] { f.PackagePath, Path.Combine(f.PackageDirectory, "launch.once"),
            Path.Combine(f.PackageDirectory, "launch-completion.json"), f.Run("completion.json"),
            f.Run("000003-Applied.json"), f.Run("cpu-diagnostic.json"), f.Run("cpu-worker-result.json"), f.Manifest! })
        {
            var reference = complete.Stage.Files.Single(item =>
                Path.GetFullPath(Path.Combine(f.Root, item.RelativePath)) == Path.GetFullPath(path));
            TestAssert.Equal(Hash(path), reference.Sha256);
        }
        string originalProjection = JsonSerializer.Serialize(complete.Stage);
        TestAssert.Equal(originalProjection, JsonSerializer.Serialize((await ReadCpu(f)).Stage));

        var failed = Complete();
        failed.Result["status"] = "failed";
        failed.Result["cancelled"] = true;
        failed.Result["errors"] = new JsonArray("worker:measurement_incomplete");
        failed.Result["work"]!["measurementCompleted"] = false;
        failed.Result["work"]!["cancelled"] = true;
        failed.Worker!["measurementCompleted"] = false;
        failed.Worker["cancelled"] = true;
        failed.WriteCompleteManifest(manifest =>
        {
            var trace = manifest["captureTrace"]!;
            trace["status"] = "capture_incomplete";
            trace["cancelled"] = true;
            trace["errors"] = new JsonArray("fixture cancelled");
            trace["summary"] = null;
            trace["suites"]!.AsArray().RemoveAt(6);
        });
        var partial = await ReadCpu(failed);
        TestAssert.True(!partial.Validation.CpuComplete && partial.Validation.RecoverySafe);
        TestAssert.Equal("verified", partial.Stage.EvidenceState);
        TestAssert.Equal("failed", partial.Stage.DiagnosticStatus);
        TestAssert.Equal("observed_original", partial.Stage.OriginalRecovery);
        TestAssert.Equal<bool?>(true, partial.Stage.CleanupConfirmed);
        TestAssert.Equal<bool?>(true, partial.Stage.Cancelled);
        TestAssert.True(partial.Stage.Measurement is { Cancelled: true, MeanSamplesPerMinute: null });
        TestAssert.Equal(6, partial.Stage.Measurement!.Rounds.Count);

        var unsafeRun = Failed(NewRoot());
        unsafeRun.WriteCompleteManifest();
        var unsafeRead = await ReadCpu(unsafeRun);
        TestAssert.True(!unsafeRead.Validation.CpuComplete && !unsafeRead.Validation.RecoverySafe);
        TestAssert.Equal("verified", unsafeRead.Stage.EvidenceState);
        TestAssert.Equal("unconfirmed", unsafeRead.Stage.OriginalRecovery);
        TestAssert.Equal<bool?>(true, unsafeRead.Stage.CleanupConfirmed);
        TestAssert.True(!string.IsNullOrWhiteSpace(unsafeRead.Validation.Reason));

        var badScore = Complete();
        badScore.WriteCompleteManifest(manifest =>
            manifest["captureTrace"]!["summary"]!["suiteTotals"]!["meanSamplesPerMinute"] = -1);
        var scoreRead = await ReadCpu(badScore);
        TestAssert.True(!scoreRead.Validation.CpuComplete && scoreRead.Validation.RecoverySafe);
        TestAssert.Equal("verified", scoreRead.Stage.EvidenceState);
        TestAssert.Equal<bool?>(true, scoreRead.Stage.CleanupConfirmed);
        TestAssert.Equal("observed_original", scoreRead.Stage.OriginalRecovery);
        TestAssert.True(scoreRead.Stage.Measurement is null && !string.IsNullOrWhiteSpace(scoreRead.Stage.Error));
        TestAssert.True(await badScore.Check() is null);
    }

    private static async Task GcuCpuReaderRejectsForeignOrMissingEvidence()
    {
        foreach (string fault in new[] { "package-hash", "foreign-run", "foreign-capture", "foreign-source",
            "manifest-hash", "worker-hash", "missing-completion", "missing-manifest", "cleanup" })
        {
            var f = Complete();
            Guid requestedRun = f.Id;
            string requestedHash = Hash(f.PackagePath);
            switch (fault)
            {
                case "package-hash": requestedHash = new string('0', 64); break;
                case "foreign-run": requestedRun = Guid.NewGuid(); break;
                case "foreign-capture":
                    f.Worker!["captureId"] = Guid.NewGuid();
                    f.WriteWorker(); f.SaveCompletion();
                    break;
                case "foreign-source":
                    f.WriteCompleteManifest(manifest => manifest["captureTrace"]!["stageContext"]!["diagnosticSource"]!["runId"] = Guid.NewGuid());
                    break;
                case "manifest-hash": File.AppendAllText(f.Manifest!, " "); break;
                case "worker-hash": File.AppendAllText(f.Run("cpu-worker-result.json"), " "); break;
                case "missing-completion": File.Move(f.Run("completion.json"), f.Run("completion.withheld")); break;
                case "missing-manifest": File.Move(f.Manifest!, f.Manifest! + ".withheld"); break;
                case "cleanup":
                    f.WriteCompleteManifest(manifest => manifest["captureTrace"]!["suites"]![6]!["workerJoined"] = false);
                    break;
            }
            var read = await GcuDiagnosticHistory.ReadCpuAsync(f.Root, requestedRun, requestedHash, CancellationToken.None);
            TestAssert.Equal(requestedRun, read.Stage.RunId);
            TestAssert.Equal(requestedHash, read.Stage.PackageSha256);
            TestAssert.Equal("unverified", read.Stage.EvidenceState);
            TestAssert.True(!read.Validation.CpuComplete && !read.Validation.RecoverySafe);
            TestAssert.True(read.Stage.Measurement is null && read.Stage.CleanupConfirmed != true);
            TestAssert.True(!string.IsNullOrWhiteSpace(read.Validation.Reason));
            foreach (var reference in read.Stage.Files)
            {
                string path = Path.Combine(f.Root, reference.RelativePath);
                TestAssert.True(File.Exists(path));
                TestAssert.Equal(Hash(path), reference.Sha256);
            }
        }
    }

    private static async Task GcuCpuReaderUsesOriginalRecoveryEvidence()
    {
        var old = Failed(NewRoot());
        old.WriteCompleteManifest();
        var before = await ReadCpu(old);
        TestAssert.True(!before.Validation.CpuComplete && !before.Validation.RecoverySafe);
        TestAssert.Equal("verified", before.Stage.EvidenceState);
        string originalStage = JsonSerializer.Serialize(before.Stage);
        var originalFiles = Directory.GetFiles(old.Root, "*", SearchOption.AllDirectories).ToDictionary(path => path, Hash);

        var recovery = new RecoveryFiles(old);
        recovery.Complete();
        var reviewed = await ReadCpu(old);
        TestAssert.True(!reviewed.Validation.CpuComplete && reviewed.Validation.RecoverySafe);
        TestAssert.Equal<Guid?>(recovery.Id, reviewed.Validation.IndependentRecoveryCheckId);
        TestAssert.Equal("failed", reviewed.Stage.DiagnosticStatus);
        TestAssert.Equal("unconfirmed", reviewed.Stage.OriginalRecovery);
        TestAssert.Equal(originalStage, JsonSerializer.Serialize(reviewed.Stage));
        TestAssert.True(await old.Check() is null);

        string recoveryProfile = recovery.Result["observations"]!["Restored"]!["snapshot"]!["profileFile"]!.GetValue<string>();
        File.AppendAllText(recovery.FilePath(recoveryProfile), " ");
        var revoked = await ReadCpu(old);
        TestAssert.True(!revoked.Validation.CpuComplete && !revoked.Validation.RecoverySafe);
        TestAssert.True(revoked.Validation.IndependentRecoveryCheckId is null);
        TestAssert.True(!string.IsNullOrWhiteSpace(revoked.Validation.Reason));
        TestAssert.Equal(originalStage, JsonSerializer.Serialize(revoked.Stage));
        TestAssert.True(await old.Check() is not null);
        foreach (var original in originalFiles) TestAssert.Equal(original.Value, Hash(original.Key));
    }

    private static string NewRoot() => Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "gje", "cpu-stage-reader-tests", Guid.NewGuid().ToString("N"));

    private static Files Complete()
    {
        var f = new Files(NewRoot());
        f.Package(2);
        f.Complete(cpu: true);
        f.Result["cancelled"] = false;
        f.WriteCompleteManifest();
        return f;
    }

    private static Task<GcuCpuReadResult> ReadCpu(Files files) =>
        GcuDiagnosticHistory.ReadCpuAsync(files.Root, files.Id, Hash(files.PackagePath), CancellationToken.None);
}
