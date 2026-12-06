using System.Text.Json;
using PerformanceTuner.App;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuCpuGpuRunnerTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuJointDoesNotPublishRunningBeforeCpu), ControllerFixture.Case(GcuJointDoesNotPublishRunningBeforeCpu)),
        (nameof(GcuJointStartupFailurePathRoundTrips), ControllerFixture.Case(GcuJointStartupFailurePathRoundTrips)),
        (nameof(GcuJointSaveFailureKeepsEvidence), ControllerFixture.Case(GcuJointSaveFailureKeepsEvidence)),
        (nameof(GcuJointRestartReadsBackendWithoutResuming), ControllerFixture.Case(GcuJointRestartReadsBackendWithoutResuming))
    ];
    private static async Task GcuJointDoesNotPublishRunningBeforeCpu()
    {
        var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "gue", "ui-runner-tests", Guid.NewGuid().ToString("N")));
        f.Package(2); f.Complete(true); f.WriteCompleteManifest();
        var cpu = await GcuCpuGpuMeasurementTests.ReadCpu(f);
        var history = new CpuGpuHistoryReader(f.Root);
        var pending = new TaskCompletionSource<GcuCpuRunOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        int gpuCalls = 0;
        var runner = new CpuGpuMeasurementRunner((id, _, _) =>
        {
            TestAssert.Equal(f.Id, id);
            TestAssert.True(!File.Exists(history.ResultPath(id)));
            TestAssert.True(File.Exists(Path.Combine(f.Root, "outputs/cpu-gpu/staging", id.ToString("N"), "result.pending")));
            return pending.Task;
        }, async (_, _) =>
        {
            gpuCalls++;
            TestAssert.Equal("cpu_completed", (await history.ReadAsync(f.Id, CancellationToken.None)).Status);
            var gpu = GcuCpuGpuMeasurementTests.Gpu(f);
            return gpu with { ResultPath = Path.Combine(f.Root, $"gpu-stage-{gpu.CaptureId:D}.json") };
        }, f.Root);
        var run = runner.RunAsync(f.Id, _ => { }, CancellationToken.None);
        TestAssert.True(!run.IsCompleted && gpuCalls == 0 && !File.Exists(history.ResultPath(f.Id)));
        pending.SetResult(new(GcuCpuLaunchState.Launched, true, false, cpu, null));
        var result = await run;
        TestAssert.True(result.Completed && gpuCalls == 1);
        TestAssert.True((await runner.ReadAsync(f.Id)).Completed);
        string jointPath = Path.Combine(f.Root, "outputs", "cpu-gpu", $"{f.Id:D}.json");
        TestAssert.Equal(jointPath, runner.ResultPath(f.Id));
        TestAssert.True(File.Exists(jointPath));
        string startupPath = Path.Combine(f.Root, "outputs", "cpu-gpu", "staging", f.Id.ToString("N"), "startup-result.json");
        File.WriteAllText(startupPath, JsonSerializer.Serialize(new CpuGpuRunResult(new(f.Id, OperatingMode.Gaming), "failed", null, null, "old startup failure")));
        var restarted = new CpuGpuMeasurementRunner((_, _, _) => throw new Exception("must not start"), (_, _) => throw new Exception("must not resume"), f.Root);
        TestAssert.True((await restarted.ReadAsync(f.Id)).Completed);
        TestAssert.Equal(jointPath, restarted.ResultPath(f.Id));
    }
    private static async Task GcuJointStartupFailurePathRoundTrips()
    {
        foreach (bool cancelled in new[] { false, true })
        {
            string root = Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "gue", "ui-runner-tests", Guid.NewGuid().ToString("N"));
            Guid runId = Guid.NewGuid();
            string jointPath = Path.Combine(root, "outputs", "cpu-gpu", $"{runId:D}.json");
            string startupPath = Path.Combine(root, "outputs", "cpu-gpu", "staging", runId.ToString("N"), "startup-result.json");
            var runner = new CpuGpuMeasurementRunner((id, _, _) =>
            {
                TestAssert.Equal(runId, id);
                return Task.FromResult(new GcuCpuRunOutcome(GcuCpuLaunchState.NotStarted, true, cancelled, null, "offline startup failure"));
            }, (_, _) => throw new Exception("must not run GPU"), root);
            var result = await runner.RunAsync(runId, _ => { }, CancellationToken.None);
            TestAssert.Equal(cancelled ? "cancelled" : "failed", result.Status);
            TestAssert.True(File.Exists(startupPath) && !File.Exists(jointPath));
            string original = Hash(startupPath);
            var restarted = new CpuGpuMeasurementRunner((_, _, _) => throw new Exception("must not start"), (_, _) => throw new Exception("must not resume"), root);
            var read = await restarted.ReadAsync(runId);
            TestAssert.Equal(result, read);
            TestAssert.Equal(startupPath, restarted.ResultPath(runId));
            TestAssert.Equal(startupPath, runner.ResultPath(runId));
            string text = CpuGpuMeasurementText.Describe(read, restarted.ResultPath(runId));
            TestAssert.True(text.Contains(startupPath) && !text.Contains(jointPath));
            TestAssert.Equal(original, Hash(startupPath));
            TestAssert.True(!File.Exists(jointPath));
            string packageDirectory = Path.Combine(root, ".tools", "gcu-pl1-control", "packages", runId.ToString("N"));
            Directory.CreateDirectory(packageDirectory);
            File.WriteAllText(Path.Combine(packageDirectory, "launch.once"), DateTimeOffset.UtcNow.ToString("O"));
            TestAssert.Equal("running", (await restarted.ReadAsync(runId)).Status);
            TestAssert.Equal(jointPath, restarted.ResultPath(runId));
            TestAssert.Equal(original, Hash(startupPath));
        }
    }
    private static async Task GcuJointSaveFailureKeepsEvidence()
    {
        foreach (bool collision in new[] { true, false })
        {
            var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "gue", "ui-runner-tests", Guid.NewGuid().ToString("N")));
            f.Package(2); f.Complete(true); f.WriteCompleteManifest();
            var cpu = await GcuCpuGpuMeasurementTests.ReadCpu(f);
            var originals = Directory.GetFiles(f.Root, "*", SearchOption.AllDirectories).ToDictionary(p => p, Hash);
            string path = new CpuGpuHistoryReader(f.Root).ResultPath(f.Id);
            int gpuCalls = 0;
            var runner = new CpuGpuMeasurementRunner((_, _, _) =>
            {
                if (collision) File.WriteAllText(path, "existing owner");
                else Directory.CreateDirectory(path);
                return Task.FromResult(new GcuCpuRunOutcome(GcuCpuLaunchState.Launched, true, false, cpu, null));
            }, (_, _) => { gpuCalls++; throw new Exception("must not run"); }, f.Root);
            var result = await runner.RunAsync(f.Id, _ => { }, CancellationToken.None);
            TestAssert.True(result.Status == "failed" && result.GcuCpu == cpu.Stage && gpuCalls == 0);
            if (collision) TestAssert.Equal("existing owner", await File.ReadAllTextAsync(path));
            foreach (var original in originals) TestAssert.Equal(original.Value, Hash(original.Key));
        }
    }
    private static async Task GcuJointRestartReadsBackendWithoutResuming()
    {
        var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "gue", "ui-runner-tests", Guid.NewGuid().ToString("N")));
        f.Package(2); f.Complete(true); f.WriteCompleteManifest();
        string staging = Path.Combine(f.Root, "outputs/cpu-gpu/staging", f.Id.ToString("N")); Directory.CreateDirectory(staging);
        File.WriteAllText(Path.Combine(staging, "start.json"), JsonSerializer.Serialize(new { schemaVersion = 1, kind = "gcu_joint_start", runId = f.Id, packageSha256 = Hash(f.PackagePath) }));
        var originals = Directory.GetFiles(f.Root, "*", SearchOption.AllDirectories).ToDictionary(p => p, Hash);
        var runner = new CpuGpuMeasurementRunner((_, _, _) => throw new Exception("must not start"), (_, _) => throw new Exception("must not resume"), f.Root);
        var read = await runner.ReadAsync(f.Id);
        TestAssert.True(!read.Completed && read.GcuCpu is not null && read.GcuValidation!.RecoverySafe);
        TestAssert.True(read.Error!.Contains("共同记录未完成"));
        TestAssert.True(!File.Exists(runner.ResultPath(f.Id)));
        TestAssert.Equal(originals.Count, Directory.GetFiles(f.Root, "*", SearchOption.AllDirectories).Length);
        foreach (var original in originals) TestAssert.Equal(original.Value, Hash(original.Key));
    }
}
