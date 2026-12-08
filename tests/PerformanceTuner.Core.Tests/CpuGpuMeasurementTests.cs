using PerformanceTuner.App;
using System.Text.Json.Nodes;

namespace PerformanceTuner.Core.Tests;

internal static class CpuGpuMeasurementTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(CpuGpuRunsCpuBeforeGpuAndSavesCheckpoint), ControllerFixture.Case(CpuGpuRunsCpuBeforeGpuAndSavesCheckpoint)),
        (nameof(CpuGpuRejectsIncompleteOrUnrestoredCpu), ControllerFixture.Case(CpuGpuRejectsIncompleteOrUnrestoredCpu)),
        (nameof(CpuGpuCancellationBetweenStagesKeepsCpu), ControllerFixture.Case(CpuGpuCancellationBetweenStagesKeepsCpu)),
        (nameof(CpuGpuGpuFailureKeepsCpuAndErrors), ControllerFixture.Case(CpuGpuGpuFailureKeepsCpuAndErrors)),
        (nameof(CpuGpuSaveFailureStopsBeforeNextStage), ControllerFixture.Case(CpuGpuSaveFailureStopsBeforeNextStage)),
        (nameof(CpuGpuRejectsForeignStageIdentity), ControllerFixture.Case(CpuGpuRejectsForeignStageIdentity)),
        (nameof(CpuGpuPathsBindRunAndCaptureIds), ControllerFixture.Case(CpuGpuPathsBindRunAndCaptureIds)),
        (nameof(CpuGpuReadsProductionStageManifestPath), ControllerFixture.Case(CpuGpuReadsProductionStageManifestPath)),
        (nameof(CpuGpuPendingGpuRecordRemainsReadable), ControllerFixture.Case(CpuGpuPendingGpuRecordRemainsReadable)),
        (nameof(CpuGpuRecoveryHistoryBlocksUnresolvedOrUnreadableRecords), ControllerFixture.Case(CpuGpuRecoveryHistoryBlocksUnresolvedOrUnreadableRecords)),
        (nameof(CpuGpuRecoveryHistoryAllowsRecoveredAndNeverStartedRecords), ControllerFixture.Case(CpuGpuRecoveryHistoryAllowsRecoveredAndNeverStartedRecords)),
        (nameof(CpuGpuRecoveryHistoryHonorsCancellation), ControllerFixture.Case(CpuGpuRecoveryHistoryHonorsCancellation)),
        (nameof(CpuGpuReadRejectsSplicedOrContradictoryRecord), ControllerFixture.Case(CpuGpuReadRejectsSplicedOrContradictoryRecord)),
        (nameof(CpuGpuFilesRejectOverwriteAndOutsideRoot), ControllerFixture.Case(CpuGpuFilesRejectOverwriteAndOutsideRoot)),
        (nameof(CpuGpuTextKeepsMetricsAndRecoverySeparate), CpuGpuTextKeepsMetricsAndRecoverySeparate),
        (nameof(CpuGpuPreservesVerifiedClocksWithoutEligibility), ControllerFixture.Case(CpuGpuPreservesVerifiedClocksWithoutEligibility))
    ];

    private static async Task CpuGpuRunsCpuBeforeGpuAndSavesCheckpoint()
    {
        var id = Guid.NewGuid();
        var directory = Directory.CreateDirectory(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "cge", "combined-tests", id.ToString("N"))).FullName;
        var order = new List<string>();
        CpuGpuMeasurementRunner? runner = null;
        runner = new((runId, _) =>
        {
            TestAssert.Equal(id, runId);
            order.Add("cpu");
            return Task.FromResult(CompleteCpu(id));
        }, async (runId, _) =>
        {
            TestAssert.Equal(id, runId);
            var checkpoint = await runner!.ReadAsync(id);
            TestAssert.Equal("cpu_completed", checkpoint.Status);
            TestAssert.True(checkpoint.Cpu?.Record?.Measurement is not null && checkpoint.Gpu is null);
            order.Add("gpu");
            return CompleteGpu(id);
        }, directory);
        var result = await runner.RunAsync(id, _ => { }, CancellationToken.None);
        TestAssert.True(result.Completed && !result.RecoveryBlocked && !result.FormalEligible);
        TestAssert.True(order.SequenceEqual(["cpu", "gpu"]));
        var saved = await runner.ReadAsync(id);
        TestAssert.True(saved.Completed && saved.Gpu?.RunId == id && saved.Cpu?.Record?.RunId == id);
        TestAssert.True(saved.Cpu!.Record!.CaptureId != saved.Gpu!.CaptureId);
    }

    private static async Task CpuGpuRejectsIncompleteOrUnrestoredCpu()
    {
        foreach (var fault in new[] { "work-only", "missing-round", "missing-scene", "duplicate-round", "bad-score", "cancelled", "error", "control", "restore", "recovery-reason", "readback", "missing-record" })
        {
            var id = Guid.NewGuid();
            var cpu = CompleteCpu(id);
            var record = cpu.Record!;
            var measurement = record.Measurement!;
            cpu = fault switch
            {
                "work-only" => cpu with { Record = record with { Measurement = null } },
                "missing-round" => cpu with { Record = record with { Measurement = measurement with { Rounds = measurement.Rounds.Take(6).ToArray() } } },
                "missing-scene" => cpu with { Record = record with { Measurement = measurement with { Rounds = measurement.Rounds.Select((r, i) => i == 6 ? r with { Scenes = r.Scenes.Take(2).ToArray() } : r).ToArray() } } },
                "duplicate-round" => cpu with { Record = record with { Measurement = measurement with { Rounds = measurement.Rounds.Select((r, i) => i == 6 ? measurement.Rounds[5] : r).ToArray() } } },
                "bad-score" => cpu with { Record = record with { Measurement = measurement with { MeanSamplesPerMinute = 0 } } },
                "cancelled" => cpu with { Cancelled = true },
                "error" => cpu with { Error = "CPU failed" },
                "control" => cpu with { Record = record with { SettingsEvidence = null } },
                "restore" => cpu with { Recovery = new(RecoveryStatus.Failed, "restore failed") },
                "recovery-reason" => cpu with { Recovery = new(RecoveryStatus.Restored, "unresolved reason") },
                "readback" => cpu with { Record = record with { Observations = record.Observations.Take(2).ToArray() } },
                _ => cpu with { Record = null }
            };
            var runner = NewRunner(id, (_, _) => Task.FromResult(cpu), (_, _) => throw new InvalidOperationException("GPU must not start"));
            var result = await runner.RunAsync(id, _ => { }, CancellationToken.None);
            TestAssert.True(!result.Completed && result.Cpu is not null && result.Gpu is null);
            TestAssert.True(!string.IsNullOrWhiteSpace(result.Error));
            TestAssert.True(result.RecoveryBlocked == (fault is "restore" or "recovery-reason" or "readback" or "missing-record"));
            TestAssert.True((await runner.ReadAsync(id)).Cpu is not null);
        }
    }

    private static async Task CpuGpuCancellationBetweenStagesKeepsCpu()
    {
        var id = Guid.NewGuid();
        using var stop = new CancellationTokenSource();
        var runner = NewRunner(id, (_, _) => Task.FromResult(CompleteCpu(id)), (_, _) => throw new InvalidOperationException("GPU must not start"));
        var result = await runner.RunAsync(id, text => { if (text.Contains("GPU")) stop.Cancel(); }, stop.Token);
        TestAssert.Equal("cancelled", result.Status);
        TestAssert.True(result.Cpu is not null && result.Gpu is null && !result.RecoveryBlocked);
        TestAssert.Equal("cancelled", (await runner.ReadAsync(id)).Status);
    }

    private static async Task CpuGpuGpuFailureKeepsCpuAndErrors()
    {
        var id = Guid.NewGuid();
        var runner = NewRunner(id, (_, _) => Task.FromResult(CompleteCpu(id)), (_, _) => Task.FromResult(
            CompleteGpu(id) with { Completed = false, BatchesPerSecond = null, Errors = ["last batch failed"] }));
        var result = await runner.RunAsync(id, _ => { }, CancellationToken.None);
        TestAssert.Equal("failed", result.Status);
        TestAssert.True(result.Cpu?.Record?.Measurement?.MeanSamplesPerMinute == 60 && result.Gpu is not null);
        TestAssert.True(result.Error!.Contains("last batch failed"));
        TestAssert.True((await runner.ReadAsync(id)).Gpu!.Errors.Contains("last batch failed"));
    }

    private static async Task CpuGpuSaveFailureStopsBeforeNextStage()
    {
        foreach (var checkpoint in new[] { false, true })
        {
            var id = Guid.NewGuid();
            var calls = 0;
            CpuGpuMeasurementRunner? runner = null;
            runner = NewRunner(id, (_, _) =>
            {
                calls++;
                Directory.CreateDirectory(runner!.ResultPath(id) + ".pending");
                return Task.FromResult(CompleteCpu(id));
            }, (_, _) => throw new InvalidOperationException("GPU must not start"));
            if (!checkpoint) Directory.CreateDirectory(runner.ResultPath(id));
            var result = await runner.RunAsync(id, _ => { }, CancellationToken.None);
            TestAssert.Equal("failed", result.Status);
            TestAssert.True(result.Error!.Contains("保存"));
            TestAssert.Equal(checkpoint ? 1 : 0, calls);
            TestAssert.True((result.Cpu is not null) == checkpoint);
            if (checkpoint) TestAssert.True((await runner.ReadAsync(id)).RecoveryBlocked);
        }
    }

    private static async Task CpuGpuRejectsForeignStageIdentity()
    {
        foreach (var cpuForeign in new[] { true, false })
        {
            var id = Guid.NewGuid();
            var runner = NewRunner(id, (_, _) => Task.FromResult(CompleteCpu(cpuForeign ? Guid.NewGuid() : id)),
                (_, _) => cpuForeign ? throw new InvalidOperationException("GPU must not start") : Task.FromResult(CompleteGpu(Guid.NewGuid())));
            var result = await runner.RunAsync(id, _ => { }, CancellationToken.None);
            TestAssert.Equal("failed", result.Status);
            TestAssert.True(!result.Completed && result.Error!.Contains("身份"));
            if (!cpuForeign)
            {
                TestAssert.True(result.Gpu is null && result.Cpu?.Record?.RunId == id && !result.RecoveryBlocked);
                var saved = await runner.ReadAsync(id);
                TestAssert.True(saved.Gpu is null && saved.Cpu?.Record?.Measurement?.MeanSamplesPerMinute == 60);
                TestAssert.Equal(result.Error, saved.Error);
            }
        }
    }

    private static async Task CpuGpuPathsBindRunAndCaptureIds()
    {
        var id = Guid.NewGuid();
        var runner = NewRunner(id, (_, _) => Task.FromResult(CompleteCpu(id)), (_, _) => Task.FromResult(CompleteGpu(id)));
        await runner.RunAsync(id, _ => { }, CancellationToken.None);
        var path = runner.ResultPath(id);
        var original = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
        foreach (var part in new[] { "cpu", "gpu", "manifest" })
        {
            var changed = original.DeepClone();
            if (part == "cpu") changed["Result"]!["Cpu"]!["Record"]!["ResultPath"] = CompleteCpu(Guid.NewGuid()).Record!.ResultPath;
            if (part == "gpu") changed["Result"]!["Gpu"]!["ResultPath"] = CompleteGpu(id).ResultPath;
            if (part == "manifest") changed["Result"]!["Cpu"]!["Record"]!["Measurement"]!["ManifestPath"] = CompleteCpu(id).Record!.Measurement!.ManifestPath;
            await File.WriteAllTextAsync(path, changed.ToJsonString());
            Exception? rejected = null;
            try { await runner.ReadAsync(id); } catch (Exception error) { rejected = error; }
            TestAssert.True(rejected is System.Text.Json.JsonException);
        }
    }

    private static async Task CpuGpuPendingGpuRecordRemainsReadable()
    {
        var id = Guid.NewGuid();
        var gpu = CompleteGpu(id);
        gpu = gpu with { ResultPath = gpu.ResultPath + ".pending", Completed = false, BatchesPerSecond = null, Errors = ["保存失败"] };
        var runner = NewRunner(id, (_, _) => Task.FromResult(CompleteCpu(id)), (_, _) => Task.FromResult(gpu));
        await runner.RunAsync(id, _ => { }, CancellationToken.None);
        var saved = await runner.ReadAsync(id);
        TestAssert.True(saved.Status == "failed" && saved.Gpu?.ResultPath == gpu.ResultPath && !saved.RecoveryBlocked);
    }

    private static async Task CpuGpuReadsProductionStageManifestPath()
    {
        var id = Guid.NewGuid();
        var cpu = CompleteCpu(id);
        string manifest = Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "cge",
            $"blender-cpu-stage-{cpu.Record!.CaptureId:N}", "blender-open-data-manifest.json");
        cpu = cpu with { Record = cpu.Record with { Measurement = cpu.Record.Measurement! with { ManifestPath = manifest } } };
        var runner = NewRunner(id, (_, _) => Task.FromResult(cpu), (_, _) => Task.FromResult(CompleteGpu(id)));
        await runner.RunAsync(id, _ => { }, CancellationToken.None);
        var saved = await runner.ReadAsync(id);
        TestAssert.True(saved.Completed && saved.Cpu?.Record?.Measurement?.ManifestPath == manifest);
        TestAssert.True(await runner.CheckRecoveryHistoryAsync(CancellationToken.None) is null);
    }

    private static async Task CpuGpuRecoveryHistoryBlocksUnresolvedOrUnreadableRecords()
    {
        foreach (var fault in new[] { "running", "recovery", "corrupt", "identity", "filename", "locked" })
        {
            var id = Guid.NewGuid();
            var cpu = CompleteCpu(id) with { Recovery = new(RecoveryStatus.Failed, "restore unresolved") };
            var runner = NewRunner(id, (_, _) => Task.FromResult(cpu), (_, _) => throw new Exception("GPU must not start"));
            var path = runner.ResultPath(id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (fault == "running")
                await File.WriteAllTextAsync(path, new JsonObject
                {
                    ["FormatVersion"] = 1,
                    ["Result"] = new JsonObject { ["Request"] = new JsonObject { ["RunId"] = id, ["Mode"] = 1 },
                        ["Status"] = "running", ["Cpu"] = null, ["Gpu"] = null, ["Error"] = null }
                }.ToJsonString());
            else if (fault is "corrupt" or "filename" or "locked")
                await File.WriteAllTextAsync(path, "{");
            else
            {
                await runner.RunAsync(id, _ => { }, CancellationToken.None);
                if (fault == "identity")
                {
                    var saved = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
                    saved["Result"]!["Request"]!["RunId"] = Guid.NewGuid();
                    await File.WriteAllTextAsync(path, saved.ToJsonString());
                }
            }
            if (fault == "filename")
            {
                var renamed = Path.Combine(Path.GetDirectoryName(path)!, "unknown-run.json");
                File.Move(path, renamed);
                path = renamed;
            }
            using var locked = fault == "locked" ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None) : null;
            string original = locked is null ? await File.ReadAllTextAsync(path) : "{";
            var reason = await runner.CheckRecoveryHistoryAsync(CancellationToken.None);
            TestAssert.True(reason is not null && reason.Contains(Path.GetFileNameWithoutExtension(path)));
            if (locked is null) TestAssert.Equal(original, await File.ReadAllTextAsync(path));
        }
    }

    private static async Task CpuGpuRecoveryHistoryAllowsRecoveredAndNeverStartedRecords()
    {
        foreach (var stopped in new[] { true, false })
        {
            var id = Guid.NewGuid();
            var cpu = stopped ? new GamePl1Result(false, true, false, new(RecoveryStatus.NotAttempted), null) : CompleteCpu(id);
            var runner = NewRunner(id, (_, _) => Task.FromResult(cpu), (_, _) => Task.FromResult(CompleteGpu(id)));
            TestAssert.True(await runner.CheckRecoveryHistoryAsync(CancellationToken.None) is null);
            await runner.RunAsync(id, _ => { }, CancellationToken.None);
            TestAssert.True(await runner.CheckRecoveryHistoryAsync(CancellationToken.None) is null);
        }
    }

    private static async Task CpuGpuRecoveryHistoryHonorsCancellation()
    {
        var id = Guid.NewGuid();
        var runner = NewRunner(id, (_, _) => throw new Exception(), (_, _) => throw new Exception());
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        Exception? cancelled = null;
        try { await runner.CheckRecoveryHistoryAsync(stop.Token); } catch (Exception error) { cancelled = error; }
        TestAssert.True(cancelled is OperationCanceledException);
    }

    private static async Task CpuGpuReadRejectsSplicedOrContradictoryRecord()
    {
        var id = Guid.NewGuid();
        var runner = NewRunner(id, (_, _) => Task.FromResult(CompleteCpu(id)), (_, _) => Task.FromResult(CompleteGpu(id)));
        await runner.RunAsync(id, _ => { }, CancellationToken.None);
        var path = runner.ResultPath(id);
        var original = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
        foreach (var fault in new[] { "run", "capture", "version", "completed", "null-list", "outside-path" })
        {
            var changed = original.DeepClone();
            var result = changed["Result"]!;
            if (fault == "run") result["Gpu"]!["RunId"] = Guid.NewGuid();
            if (fault == "capture") result["Gpu"]!["CaptureId"] = result["Cpu"]!["Record"]!["CaptureId"]!.DeepClone();
            if (fault == "version") changed["FormatVersion"] = 99;
            if (fault == "completed") result["Cpu"]!["Record"]!["Measurement"]!["Rounds"]!.AsArray().RemoveAt(0);
            if (fault == "null-list") result["Gpu"]!["Errors"] = new JsonArray((JsonNode?)null);
            if (fault == "outside-path") result["Gpu"]!["ResultPath"] = "C:\\outside.json";
            await File.WriteAllTextAsync(path, changed.ToJsonString());
            Exception? rejected = null;
            try { await runner.ReadAsync(id); } catch (Exception error) { rejected = error; }
            TestAssert.True(rejected is System.Text.Json.JsonException or IOException);
        }
    }

    private static async Task CpuGpuFilesRejectOverwriteAndOutsideRoot()
    {
        var id = Guid.NewGuid();
        var calls = 0;
        var runner = NewRunner(id, (_, _) => { calls++; return Task.FromResult(CompleteCpu(id)); }, (_, _) => Task.FromResult(CompleteGpu(id)));
        await runner.RunAsync(id, _ => { }, CancellationToken.None);
        var original = await File.ReadAllTextAsync(runner.ResultPath(id));
        var retry = await runner.RunAsync(id, _ => { }, CancellationToken.None);
        TestAssert.True(!retry.Completed && calls == 1);
        TestAssert.Equal(original, await File.ReadAllTextAsync(runner.ResultPath(id)));
        TestAssert.Throws<IOException>(() => new CpuGpuMeasurementRunner((_, _) => throw new Exception(), (_, _) => throw new Exception(), "C:\\outside"));
    }

    private static async Task CpuGpuPreservesVerifiedClocksWithoutEligibility()
    {
        using var manifest = System.Text.Json.JsonDocument.Parse(CpuStageManifestReaderTests.ClockManifest().ToJsonString());
        var read = CpuStageManifestReader.Read(manifest.RootElement, "fixture.json");
        var cpu = CompleteCpu(read.RunId);
        var directory = Directory.CreateDirectory(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "s1-env", "joint-clock-tests", Guid.NewGuid().ToString("N"))).FullName;
        string manifestPath = Path.Combine(directory, $"blender-cpu-stage-{read.CaptureId:N}", "blender-open-data-manifest.json");
        cpu = cpu with { Record = cpu.Record! with { CaptureId = read.CaptureId, Measurement = read.Measurement with { ManifestPath = manifestPath } } };
        var gpu = GpuStageTests.VerifiedClockResult(read.RunId);
        var runner = new CpuGpuMeasurementRunner((_, _) => Task.FromResult(cpu), (_, _) => Task.FromResult(gpu), directory);
        await runner.RunAsync(read.RunId, _ => { }, CancellationToken.None);
        var restored = await runner.ReadAsync(read.RunId);
        TestAssert.True(restored.Completed && !restored.FormalEligible && !restored.Gpu!.FormalEligible);
        TestAssert.Equal<double?>(1750, restored.Gpu!.ActualAverageClockMHz);
        TestAssert.Equal<double?>(750, restored.Cpu!.Record!.Measurement!.Rounds[4].Scenes[0].ActualAverageClockMHz);
        TestAssert.Equal(cpu.Record.ControlVerified, restored.Cpu.Record.ControlVerified);
        string text = CpuGpuMeasurementText.Describe(restored, "fixture.json");
        TestAssert.True(text.Contains("实测平均频率 1750") && text.Contains("实测平均频率 750") && text.Contains("正式推荐未开放"));
        var saved = JsonNode.Parse(await File.ReadAllTextAsync(runner.ResultPath(read.RunId)))!;
        foreach (string field in new[] { "RunId", "CaptureId", "Phase", "Index" })
        {
            var changed = saved.DeepClone();
            var scene = changed["Result"]!["Cpu"]!["Record"]!["Measurement"]!["Rounds"]![4]!["Scenes"]![0]!;
            JsonNode replacement = field == "Phase" ? JsonValue.Create("warmup")! : field == "Index" ? JsonValue.Create(2)! : JsonValue.Create(Guid.NewGuid())!;
            scene["ClockEvidence"]!["Call"]![field] = replacement.DeepClone();
            scene["ScoreTiming"]!["Call"]![field] = replacement.DeepClone();
            await File.WriteAllTextAsync(runner.ResultPath(read.RunId), changed.ToJsonString());
            var mismatched = await runner.ReadAsync(read.RunId);
            TestAssert.Equal<double?>(null, mismatched.Cpu!.Record!.Measurement!.Rounds[4].Scenes[0].ActualAverageClockMHz);
            TestAssert.True(!mismatched.FormalEligible && mismatched.Cpu.Record.ControlVerified == cpu.Record.ControlVerified);
        }
        var legacy = CompleteGpu(read.RunId);
        TestAssert.True(legacy.ActualAverageClockMHz is null && !legacy.FormalEligible);
        var forged = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(legacy))!;
        forged["ActualAverageClockMHz"] = 9999;
        TestAssert.Equal<double?>(null, System.Text.Json.JsonSerializer.Deserialize<GpuMeasurementResult>(forged.ToJsonString())!.ActualAverageClockMHz);
    }

    private static void CpuGpuTextKeepsMetricsAndRecoverySeparate()
    {
        var id = Guid.NewGuid();
        var cpu = CompleteCpu(id) with { Recovery = new(RecoveryStatus.Failed, "firmware unresolved") };
        var text = CpuGpuMeasurementText.Describe(new(new(id, OperatingMode.Gaming), "failed", cpu, CompleteGpu(id), "stopped"), "saved.json");
        foreach (var value in new[] { id.ToString("D"), "saved.json", "firmware unresolved", "60", "样本/分", "15", "批次/秒", "套级", "约一秒", "70", "65", "设置值", "含装载和场景切换", "预热", "计分", "恢复失败" })
            TestAssert.True(text.Contains(value));
    }

    private static CpuGpuMeasurementRunner NewRunner(Guid id, Func<Guid, CancellationToken, Task<GamePl1Result>> cpu,
        Func<Guid, CancellationToken, Task<GpuMeasurementResult>> gpu) => new(cpu, gpu,
            Directory.CreateDirectory(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "cge", "combined-tests", id.ToString("N"))).FullName);

    internal static GamePl1Result CompleteCpu(Guid id)
    {
        var capture = Guid.NewGuid();
        var before = new GamePl1Observation("before", DateTimeOffset.UtcNow, new("window", new(80, 80, 165)), new(80, 80, 165));
        var applied = before with { Phase = "applied", Window = new("window", new(75, 80, 165)), Firmware = new(75, 80, 165) };
        var restored = before with { Phase = "restored" };
        var rounds = new List<GamePl1RoundMeasurement>();
        foreach (var (phase, count) in new[] { ("warmup", 4), ("scoring", 3) })
            for (var index = 1; index <= count; index++)
                rounds.Add(new(phase, index, "complete", 60, 50, 60, 70,
                    new[] { "monster", "junkshop", "classroom" }.Select(scene => new GamePl1SceneMeasurement(scene, 20, 50, "complete")).ToArray()));
        return new(true, false, true, new(RecoveryStatus.Restored), null)
        {
            Record = new(id, capture, 75, new(before, applied), [before, applied, restored],
                new("capture_completed", false, Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "cge", $"blender-cpu-stage-{capture:N}", "blender-open-data-manifest.json"), rounds, 60, []),
                Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "cge", $"game-pl1-{id:N}.json"))
        };
    }

    internal static GpuMeasurementResult CompleteGpu(Guid id)
    {
        var capture = Guid.NewGuid();
        return new(id, capture, Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "cge", $"gpu-stage-{capture:D}.json"),
            true, false, 15, 30, 8, 65, 1700, "test-load-v1", []);
    }
}
