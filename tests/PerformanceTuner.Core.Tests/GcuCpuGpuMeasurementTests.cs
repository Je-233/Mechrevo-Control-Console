using System.Text.Json;
using PerformanceTuner.App;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuCpuGpuMeasurementTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuJointRunsAfterCompleteSavedCpu), ControllerFixture.Case(GcuJointRunsAfterCompleteSavedCpu)),
        (nameof(GcuJointReadsV1AndV2WithoutMixing), ControllerFixture.Case(GcuJointReadsV1AndV2WithoutMixing)),
        (nameof(GcuJointRecoveryReviewIsTransient), ControllerFixture.Case(GcuJointRecoveryReviewIsTransient))
    ];
    internal static Files Complete()
    {
        var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/gje/joint-tests", Guid.NewGuid().ToString("N")));
        f.Package(2); f.Complete(true); f.WriteCompleteManifest(); return f;
    }
    internal static Task<GcuCpuReadResult> ReadCpu(Files f) => GcuDiagnosticHistory.ReadCpuAsync(f.Root, f.Id, Hash(f.PackagePath), CancellationToken.None);
    internal static GpuMeasurementResult Gpu(Files f) => new(f.Id, Guid.NewGuid(), "placeholder", true, false, 12, 20, 5, 60, 1500, "fixture", []);
    internal static void Save(Files f, CpuGpuRunResult result, int version = 2)
    {
        var path = new CpuGpuHistoryReader(f.Root).ResultPath(f.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(new { FormatVersion = version, Result = result }));
    }
    private static async Task GcuJointRunsAfterCompleteSavedCpu()
    {
        var f = Complete(); var cpu = await ReadCpu(f);
        foreach (string fault in new[] { "none", "partial", "recovery", "unknown", "not-exited", "not-started", "cancel", "save", "gpu", "foreign" })
        {
            var events = new List<string>(); using var cancellation = new CancellationTokenSource();
            var evidence = fault == "partial" ? cpu with { Validation = cpu.Validation with { CpuComplete = false } }
                : fault == "recovery" ? cpu with { Validation = cpu.Validation with { RecoverySafe = false } }
                : fault == "foreign" ? cpu with { Stage = cpu.Stage with { RunId = Guid.NewGuid() } } : cpu;
            var outcome = new GcuCpuRunOutcome(fault == "unknown" ? GcuCpuLaunchState.Unknown : fault == "not-started" ? GcuCpuLaunchState.NotStarted : GcuCpuLaunchState.Launched,
                fault != "not-exited", false, evidence, null);
            var operation = CpuGpuMeasurement.RunGcuAsync(new(f.Id, OperatingMode.Gaming), (_, _, _) =>
            {
                events.Add("cpu_terminal"); if (fault == "cancel") cancellation.Cancel(); return Task.FromResult(outcome);
            }, (_, _) => { events.Add("gpu"); if (fault == "gpu") throw new IOException("fixture"); return Task.FromResult(Gpu(f)); }, result =>
            {
                events.Add(result.Status == "cpu_completed" ? "save_cpu" : "save_final");
                if (fault == "save") throw new IOException("fixture"); return Task.CompletedTask;
            }, _ => { }, cancellation.Token);
            if (fault == "foreign")
            {
                await Reject(() => operation);
                TestAssert.True(events.SequenceEqual(["cpu_terminal"]));
                continue;
            }
            var result = await operation;
            if (fault == "none") TestAssert.True(events.SequenceEqual(["cpu_terminal", "save_cpu", "gpu", "save_final"]));
            else if (fault != "gpu") TestAssert.True(!events.Contains("gpu"));
            if (fault == "not-started") TestAssert.Equal(1, events.Count);
            if (fault is "none" or "gpu") TestAssert.True(result.GcuCpu is not null && result.Cpu is null && !result.FormalEligible);
            if (fault == "gpu") TestAssert.True(result.Status == "failed" && result.GcuCpu == cpu.Stage);
        }
    }
    private static async Task GcuJointReadsV1AndV2WithoutMixing()
    {
        var f = Complete(); var cpu = await ReadCpu(f);
        var result = new CpuGpuRunResult(new(f.Id, OperatingMode.Gaming), "cpu_completed", null, null, null) { GcuCpu = cpu.Stage, GcuValidation = cpu.Validation };
        Save(f, result);
        var reader = new CpuGpuHistoryReader(f.Root);
        var read = await reader.ReadAsync(f.Id, CancellationToken.None);
        TestAssert.True(!read.Completed && !read.RecoveryBlocked && read.GcuValidation!.CpuComplete);
        var clockGpu = GpuStageTests.VerifiedClockResult(f.Id);
        Save(f, result with { Status = "completed", Gpu = clockGpu });
        var withClock = await reader.ReadAsync(f.Id, CancellationToken.None);
        TestAssert.Equal<double?>(1750, withClock.Gpu!.ActualAverageClockMHz);
        TestAssert.True(withClock.Completed && !withClock.FormalEligible && !withClock.Gpu.FormalEligible);
        foreach (var invalid in new[] { result with { GcuCpu = cpu.Stage with { CaptureId = Guid.NewGuid() } },
            result with { Cpu = new(false, false, false, new(RecoveryStatus.NotAttempted), null) }, result with { GcuCpu = null } })
        {
            Save(f, invalid); await Reject(() => reader.ReadAsync(f.Id, CancellationToken.None));
        }
        Save(f, result, 1); await Reject(() => reader.ReadAsync(f.Id, CancellationToken.None));
        Save(f, new(new(f.Id, OperatingMode.Gaming), "cancelled", null, null, null), 1);
        TestAssert.True((await reader.ReadAsync(f.Id, CancellationToken.None)).GcuCpu is null);
    }
    private static async Task GcuJointRecoveryReviewIsTransient()
    {
        var f = GcuRecoveryHistoryTests.Failed(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/gje/joint-tests", Guid.NewGuid().ToString("N")));
        f.WriteCompleteManifest(); var cpu = await ReadCpu(f);
        Save(f, new(new(f.Id, OperatingMode.Gaming), "failed", null, null, "原失败") { GcuCpu = cpu.Stage, GcuValidation = cpu.Validation });
        var reader = new CpuGpuHistoryReader(f.Root);
        string original = await File.ReadAllTextAsync(reader.ResultPath(f.Id));
        TestAssert.True((await reader.ReadAsync(f.Id, CancellationToken.None)).RecoveryBlocked);
        var recovery = new GcuRecoveryHistoryTests.RecoveryFiles(f); recovery.Complete();
        var read = await reader.ReadAsync(f.Id, CancellationToken.None);
        TestAssert.True(!read.RecoveryBlocked && read.Status == "failed" && !read.GcuValidation!.CpuComplete);
        TestAssert.Equal<Guid?>(recovery.Id, read.GcuValidation!.IndependentRecoveryCheckId);
        await Reject(() => reader.ReadReviewRequestAsync(f.Id, Guid.NewGuid(), CancellationToken.None));
        File.AppendAllText(recovery.FilePath("completion.json"), " ");
        // The recovery package hashes source evidence, while the final stage must equal completion.
        var changed = Read(recovery.FilePath("completion.json")); changed["value"]!["closed"] = false; Write(recovery.FilePath("completion.json"), changed);
        TestAssert.True((await reader.ReadAsync(f.Id, CancellationToken.None)).RecoveryBlocked);
        TestAssert.Equal(original, await File.ReadAllTextAsync(reader.ResultPath(f.Id)));
    }
    private static async Task Reject(Func<Task> action)
    {
        try { await action(); } catch (Exception e) when (e is JsonException or InvalidDataException) { return; }
        throw new Exception("应拒绝混合或矛盾来源。");
    }
}
