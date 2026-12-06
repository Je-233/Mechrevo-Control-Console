using System.Text.Json;
using PerformanceTuner.App;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuControl.Windows;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuCpuGpuIntegrationTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuJointOfflineFlowKeepsAllBoundaries), ControllerFixture.Case(GcuJointOfflineFlowKeepsAllBoundaries)),
        (nameof(GcuJointHistoryCliReadsV2), ControllerFixture.Case(GcuJointHistoryCliReadsV2)),
        (nameof(GcuJointUnverifiedFailureReloadsWithoutResuming), ControllerFixture.Case(GcuJointUnverifiedFailureReloadsWithoutResuming)),
        (nameof(GcuJointUnverifiedHistoryRejectsInventedFacts), ControllerFixture.Case(GcuJointUnverifiedHistoryRejectsInventedFacts)),
        (nameof(GcuJointStartupFailureYieldsToActualLaunch), ControllerFixture.Case(GcuJointStartupFailureYieldsToActualLaunch))
    ];
    private static async Task GcuJointOfflineFlowKeepsAllBoundaries()
    {
        foreach (string fault in new[] { "none", "cleanup", "partial", "cancel", "save", "uac", "baseline" })
        {
            var f = fault is "uac" or "baseline"
                ? new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/gje/joint-tests", Guid.NewGuid().ToString("N")))
                : GcuCpuGpuMeasurementTests.Complete();
            if (fault is "uac" or "baseline") f.Package(2, launch: false);
            if (fault == "cleanup") f.WriteCompleteManifest(m => m["captureTrace"]!["cleanup"]!["captureReturned"] = false);
            if (fault == "partial") { f.Result["status"] = "failed"; f.Result["work"]!["measurementCompleted"] = false; f.SaveCompletion(); }
            var original = Directory.GetFiles(f.Root, "*", SearchOption.AllDirectories).ToDictionary(p => p, Hash);
            var hostExited = new TaskCompletionSource<GcuCpuHostExit>(TaskCreationOptions.RunContinuationsAsynchronously);
            int gpuCalls = 0; using var cancellation = new CancellationTokenSource();
            var runner = new CpuGpuMeasurementRunner((id, progress, token) => GcuCpuAppStage.RunCoreAsync(id, progress, token,
                _ =>
                {
                    string descriptor = Path.Combine(f.Root, "outputs/cpu-gpu/staging", id.ToString("N"), "start.json");
                    File.WriteAllText(descriptor, JsonSerializer.Serialize(new { schemaVersion = 1, kind = "gcu_joint_start", runId = id, packageSha256 = Hash(f.PackagePath) }));
                    return Task.FromResult(new GcuPreparedCpuPackage(id, Hash(f.PackagePath)));
                }, _ => Task.FromResult(fault != "baseline"), (_, _) => hostExited.Task, _ => GcuCpuGpuMeasurementTests.ReadCpu(f)), (_, _) =>
                {
                    gpuCalls++; var gpu = GcuCpuGpuMeasurementTests.Gpu(f);
                    return Task.FromResult(gpu with { ResultPath = Path.Combine(f.Root, $"gpu-stage-{gpu.CaptureId:D}.json") });
                }, f.Root);
            var run = runner.RunAsync(f.Id, _ => { }, cancellation.Token);
            if (fault != "baseline") TestAssert.True(!run.IsCompleted && !File.Exists(runner.ResultPath(f.Id)) && gpuCalls == 0);
            if (fault == "cancel") cancellation.Cancel();
            if (fault == "save") File.WriteAllText(runner.ResultPath(f.Id), "other owner");
            hostExited.SetResult(new(fault == "uac" ? GcuCpuLaunchState.NotStarted : GcuCpuLaunchState.Launched, true, fault == "uac", fault == "uac" ? "UAC拒绝" : null));
            var result = await run;
            TestAssert.Equal(fault == "none" ? 1 : 0, gpuCalls);
            TestAssert.True(result.Completed == (fault == "none") && !result.FormalEligible);
            foreach (var item in original) TestAssert.Equal(item.Value, Hash(item.Key));
            if (fault is "uac" or "baseline")
            {
                TestAssert.True(!File.Exists(new CpuGpuHistoryReader(f.Root).ResultPath(f.Id)));
                TestAssert.Equal(Path.GetFullPath(Path.Combine(f.Root, "outputs/cpu-gpu/staging", f.Id.ToString("N"), "startup-result.json")), runner.ResultPath(f.Id));
                TestAssert.True(File.Exists(runner.ResultPath(f.Id)));
                var reloaded = await runner.ReadAsync(f.Id);
                TestAssert.True(reloaded.GcuCpu is null && reloaded.Status == (fault == "baseline" ? "failed" : "cancelled") && !reloaded.RecoveryBlocked);
                TestAssert.True(await runner.CheckRecoveryHistoryAsync(CancellationToken.None) is null);
            }
        }
    }
    private static async Task GcuJointUnverifiedFailureReloadsWithoutResuming()
    {
        var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/gje/joint-tests", Guid.NewGuid().ToString("N")));
        f.Package(2);
        int gpuCalls = 0;
        var runner = new CpuGpuMeasurementRunner((id, progress, token) => GcuCpuAppStage.RunCoreAsync(id, progress, token,
            _ => Task.FromResult(new GcuPreparedCpuPackage(id, Hash(f.PackagePath))),
            _ => Task.FromResult(true),
            (_, _) => Task.FromResult(new GcuCpuHostExit(GcuCpuLaunchState.Unknown, false, false, "fixture: exit unknown")),
            _ => throw new Exception("尚未退出不能读取成功")), (_, _) => { gpuCalls++; throw new Exception("不能续GPU"); }, f.Root);
        var result = await runner.RunAsync(f.Id, _ => { }, CancellationToken.None);
        TestAssert.True(result.Status == "failed" && result.RecoveryBlocked && gpuCalls == 0);
        string saved = await File.ReadAllTextAsync(runner.ResultPath(f.Id));
        var read = await runner.ReadAsync(f.Id);
        TestAssert.True(read.Status == "failed" && read.RecoveryBlocked && read.GcuCpu?.EvidenceState == "unverified");
        f.Complete(true); f.WriteCompleteManifest();
        read = await runner.ReadAsync(f.Id);
        TestAssert.True(read.Status == "failed" && !read.Completed && !read.RecoveryBlocked && read.GcuCpu?.EvidenceState == "verified");
        TestAssert.Equal(result.Error, read.Error);
        TestAssert.True(await runner.CheckRecoveryHistoryAsync(CancellationToken.None) is null);
        File.AppendAllText(f.Run("cpu-worker-result.json"), " ");
        read = await runner.ReadAsync(f.Id);
        TestAssert.True(read.Status == "failed" && read.RecoveryBlocked && read.GcuCpu?.EvidenceState == "unverified");
        TestAssert.True(await runner.CheckRecoveryHistoryAsync(CancellationToken.None) is not null);
        TestAssert.Equal(saved, await File.ReadAllTextAsync(runner.ResultPath(f.Id)));
        TestAssert.Equal(0, gpuCalls);
    }
    private static async Task GcuJointUnverifiedHistoryRejectsInventedFacts()
    {
        var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/gje/joint-tests", Guid.NewGuid().ToString("N")));
        f.Package(2);
        var unknown = await GcuCpuGpuMeasurementTests.ReadCpu(f);
        f.Complete(true); f.WriteCompleteManifest();
        var complete = await GcuCpuGpuMeasurementTests.ReadCpu(f);
        var history = new CpuGpuHistoryReader(f.Root);
        var saved = new CpuGpuRunResult(new(f.Id, OperatingMode.Gaming), "failed", null, null, "original failure") { GcuCpu = unknown.Stage };
        foreach (var invalid in new[]
        {
            saved with { Status = "cpu_completed" },
            saved with { GcuCpu = unknown.Stage with { RunId = Guid.NewGuid() } },
            saved with { GcuCpu = unknown.Stage with { PackageSha256 = "invalid" } },
            saved with { GcuCpu = unknown.Stage with { CaptureId = f.Capture } },
            saved with { GcuCpu = unknown.Stage with { CleanupConfirmed = true } },
            saved with { GcuCpu = unknown.Stage with { Measurement = complete.Stage.Measurement } },
            saved with { GcuCpu = unknown.Stage with { DiagnosticStatus = "diagnostic_completed" } },
            saved with { GcuCpu = unknown.Stage with { Files = complete.Stage.Files } },
            saved with { Gpu = GcuCpuGpuMeasurementTests.Gpu(f) }
        })
        {
            GcuCpuGpuMeasurementTests.Save(f, invalid);
            bool rejected = false;
            try { await history.ReadAsync(f.Id, CancellationToken.None); }
            catch (JsonException) { rejected = true; }
            if (!rejected) throw new Exception("未核实记录不能携带成功事实或错误身份。");
        }
        GcuCpuGpuMeasurementTests.Save(f, saved with { GcuCpu = unknown.Stage with { PackageSha256 = new string('0', 64) } });
        if (!(await history.ReadAsync(f.Id, CancellationToken.None)).RecoveryBlocked) throw new Exception("错误包摘要不能采纳真实终态。");
    }
    private static async Task GcuJointStartupFailureYieldsToActualLaunch()
    {
        var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/gje/joint-tests", Guid.NewGuid().ToString("N")));
        f.Package(2, launch: false);
        int gpuCalls = 0;
        string staging = Path.Combine(f.Root, "outputs/cpu-gpu/staging", f.Id.ToString("N"));
        var runner = new CpuGpuMeasurementRunner((id, progress, token) => GcuCpuAppStage.RunCoreAsync(id, progress, token,
            _ =>
            {
                File.WriteAllText(Path.Combine(staging, "start.json"), JsonSerializer.Serialize(new { schemaVersion = 1, kind = "gcu_joint_start", runId = id, packageSha256 = Hash(f.PackagePath) }));
                return Task.FromResult(new GcuPreparedCpuPackage(id, Hash(f.PackagePath)));
            }, _ => Task.FromResult(true), (_, _) => Task.FromResult(new GcuCpuHostExit(GcuCpuLaunchState.NotStarted, false, true, "fixture UAC拒绝")),
            _ => throw new Exception("未启动不能读取CPU")), (_, _) => { gpuCalls++; throw new Exception("不能续GPU"); }, f.Root);
        await runner.RunAsync(f.Id, _ => { }, CancellationToken.None);
        string original = await File.ReadAllTextAsync(Path.Combine(staging, "startup-result.json"));
        var read = await runner.ReadAsync(f.Id);
        TestAssert.True(read.Status == "cancelled" && read.GcuCpu is null && !read.RecoveryBlocked && !Directory.Exists(f.DirectoryPath));
        f.Launch();
        read = await runner.ReadAsync(f.Id);
        if (read.GcuCpu?.EvidenceState != "unverified" || !read.RecoveryBlocked) throw new Exception("真实launch不能被旧启动失败掩盖。");
        f.Complete(true); f.WriteCompleteManifest();
        read = await runner.ReadAsync(f.Id);
        TestAssert.True(read.GcuCpu?.EvidenceState == "verified" && !read.RecoveryBlocked && !read.Completed);
        File.WriteAllText(Path.Combine(staging, "start.json"), JsonSerializer.Serialize(new { schemaVersion = 1, kind = "gcu_joint_start", runId = f.Id, packageSha256 = (string?)null }));
        if (!(await runner.ReadAsync(f.Id)).RecoveryBlocked) throw new Exception("launch已有但准备摘要缺失时不能采用未启动结论。");
        TestAssert.Equal(original, await File.ReadAllTextAsync(Path.Combine(staging, "startup-result.json")));
        TestAssert.True(!File.Exists(runner.ResultPath(f.Id)) && gpuCalls == 0);
    }
    private static async Task GcuJointHistoryCliReadsV2()
    {
        var f = GcuCpuGpuMeasurementTests.Complete(); var cpu = await GcuCpuGpuMeasurementTests.ReadCpu(f);
        GcuCpuGpuMeasurementTests.Save(f, new(new(f.Id, OperatingMode.Gaming), "cpu_completed", null, null, null) { GcuCpu = cpu.Stage, GcuValidation = cpu.Validation });
        Guid legacy = Guid.NewGuid();
        string path = new CpuGpuHistoryReader(f.Root).ResultPath(legacy);
        string old = JsonSerializer.Serialize(new { FormatVersion = 1, Result = new CpuGpuRunResult(new(legacy, OperatingMode.Gaming), "cancelled", null, null, null) });
        File.WriteAllText(path, old);
        foreach (bool corrupt in new[] { false, true })
        {
            if (corrupt) File.AppendAllText(f.Run("cpu-worker-result.json"), " ");
            var runner = new CpuGpuMeasurementRunner((_, _, _) => throw new Exception("read only"), (_, _) => throw new Exception("read only"), f.Root);
            bool appAllowed = await runner.CheckRecoveryHistoryAsync(CancellationToken.None) is null && await GcuDiagnosticHistory.CheckAsync(f.Root, CancellationToken.None) is null;
            var output = new StringWriter();
            int? code = await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--check-measurement-history"], f.Root, output);
            using var document = JsonDocument.Parse(output.ToString());
            TestAssert.Equal(!corrupt, appAllowed);
            TestAssert.Equal(appAllowed, document.RootElement.GetProperty("allowed").GetBoolean());
            TestAssert.Equal<int?>(corrupt ? 1 : 0, code);
            TestAssert.Equal(old, await File.ReadAllTextAsync(path));
        }
    }
}
