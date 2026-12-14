using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderFullCpuTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(GcuFullCpuRequestBindsAppliedAndKind), () => GcuFullCpuRequestBindsAppliedAndKind().GetAwaiter().GetResult()),
        (nameof(GcuFullCpuCaptureKeepsSevenSuites), () => GcuFullCpuCaptureKeepsSevenSuites().GetAwaiter().GetResult()),
        (nameof(GcuFullCpuCannotBorrowMonsterBudgetSuccess), GcuFullCpuCannotBorrowMonsterBudgetSuccess)
    };
    internal static string Root() => TestData.WorkspacePath(Path.Combine(".tools/gcu-full-cpu-implementation-20261211/fixtures/full", Guid.NewGuid().ToString("N")));
    internal static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    private static async Task GcuFullCpuRequestBindsAppliedAndKind()
    {
        foreach (int power in new[] { 60, 75 })
        foreach (string fault in new[] { "none", "power", "kind", "run", "capture", "packageHash", "appliedHash", "requestHash" })
        {
            string root = Root(); var run = Guid.NewGuid(); var capture = Guid.NewGuid();
            string directory = Path.Combine(root, ".tools/gcu-pl1-control/results", run.ToString("N")); Directory.CreateDirectory(directory);
            var package = GcuFullCpuContractTests.Package(run, power);
            string packagePath = Path.Combine(root, ".tools/gcu-pl1-control/packages", run.ToString("N"), "package.json");
            Directory.CreateDirectory(Path.GetDirectoryName(packagePath)!); File.WriteAllText(packagePath, package.ToJsonString());
            string appliedPath = Path.Combine(directory, "000003-Applied.json");
            File.WriteAllText(appliedPath, JsonSerializer.Serialize(new { runId = fault == "run" ? Guid.NewGuid() : run, stage = "Applied",
                value = new { valid = true, before = new { CPU_PL1 = fault == "power" ? 80 : power }, after = new { CPU_PL1 = power }, snapshot = new { pl1 = power }, firmware = new[] { power, 80, 165 } } }));
            var request = new JsonObject
            {
                ["schemaVersion"] = 3, ["runId"] = run.ToString("D"), ["captureId"] = (fault == "capture" ? run : capture).ToString("D"), ["parentPid"] = 42,
                ["inputKind"] = "offline_simulation", ["packageSha256"] = fault == "packageHash" ? new string('A', 64) : Hash(packagePath),
                ["appliedPath"] = Path.GetRelativePath(root, appliedPath), ["appliedSha256"] = fault == "appliedHash" ? new string('A', 64) : Hash(appliedPath),
                ["measurementKind"] = fault == "kind" ? "cpu_gaming75_4w3s" : $"cpu_gaming{power}_4w3s_v1"
            };
            string path = Path.Combine(directory, "cpu-request.json"); File.WriteAllText(path, request.ToJsonString());
            int calls = 0;
            int? exit = await BlenderGcuDiagnostic.RunCommandAsync(["--capture-gcu-full-cpu", path, fault == "requestHash" ? new string('B', 64) : Hash(path)], root,
                (r, _) => { calls++; TestAssert.Equal(run, r.RunId); TestAssert.Equal(capture, r.CaptureId);
                    return Task.FromResult(new GcuCpuCapture(1, new() { Cleanup = new() { CaptureReturned = true } }, null)); },
                (_, _, _) => new Watch());
            TestAssert.Equal(1, exit);
            TestAssert.Equal(fault == "none" ? 1 : 0, calls);
            if (fault == "none")
            {
                var saved = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, "cpu-worker-result.json")))!;
                TestAssert.Equal(3, saved["schemaVersion"]!.GetValue<int>());
                TestAssert.Equal(request["measurementKind"]!.GetValue<string>(), saved["measurementKind"]!.GetValue<string>());
            }
            else TestAssert.True(!File.Exists(Path.Combine(directory, "cpu-worker-started.once")));
        }
    }

    internal static async Task<BlenderOpenDataCaptureTrace> CaptureOffline(string root)
    {
        Type type = typeof(BlenderOpenDataCaptureTests).GetNestedType("TestRun", BindingFlags.NonPublic)!;
        object fixture = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [null, root, false], null)!;
        type.GetProperty("FullCpu")!.SetValue(fixture, true);
        type.GetProperty("ConfirmedProfile")!.SetValue(fixture, "游戏");
        return await (Task<BlenderOpenDataCaptureTrace>)type.GetMethod("ExecuteAsync")!.Invoke(fixture, [CancellationToken.None, false, false, null, null])!;
    }

    private static async Task GcuFullCpuCaptureKeepsSevenSuites()
    {
        foreach (int power in new[] { 60, 75 })
        {
            string root = Root(); string calibration = Path.Combine(root, ".tools/main-measurement-2026-11-20/cpu-calibration"); Directory.CreateDirectory(calibration);
            bool called = false; var id = Guid.NewGuid();
            _ = BlenderOpenDataCaptureEntry.RunGcuFullDiagnostic(id, Guid.NewGuid(), new("gcu_service_diagnostic", id, "applied.json", new string('A',64)),
                power == 60 ? GcuFullCpuKind.Gaming60 : GcuFullCpuKind.Gaming75, null, CancellationToken.None, calibration,
                (trace, _, _, _, mode) => { called = true; TestAssert.Equal(BlenderCaptureMode.GcuFull, mode);
                    TestAssert.Equal((double)power, trace.StageContext!.RequestedPowerLimitW);
                    TestAssert.Equal($"blender-cpu-5.2.0-full-{power}w-4w3s-v1", trace.StageContext.WorkloadId);
                    TestAssert.True(!trace.StageContext.ControlVerified && !trace.StageContext.FormalEligible); return Task.CompletedTask; });
            TestAssert.True(called);
            var captured = await CaptureOffline(Root());
            TestAssert.Equal(BlenderOpenDataCapture.Gaming75ThermalPolicy, captured.ThermalPolicy);
            TestAssert.Equal(7, captured.Suites.Count); TestAssert.Equal(21, captured.Suites.Sum(s => s.Scenes.Count));
            TestAssert.True(captured.Suites.Take(4).Select(s => s.Index).SequenceEqual(new[] { 1,2,3,4 }));
            TestAssert.True(captured.Suites.Take(4).All(s => s.Phase == "warmup") && captured.Suites.Skip(4).All(s => s.Phase == "scoring"));
            TestAssert.Equal(captured.Suites.Skip(4).Average(s => s.TotalSamplesPerMinute!.Value), captured.Summary!.SuiteTotals.MeanSamplesPerMinute);
        }
    }

    private static void GcuFullCpuCannotBorrowMonsterBudgetSuccess()
    {
        var id = Guid.NewGuid(); var capture = Guid.NewGuid();
        var valid = FullManifest(id, capture, 60);
        TestAssert.True(CpuStageManifestReader.ReadFull(JsonSerializer.SerializeToElement(valid), "fixture.json", GcuFullCpuKind.Gaming60).Complete);
        foreach (string fault in new[] { "budget", "cancel", "partial", "scene", "power", "kind" })
        {
            var data = valid.DeepClone(); var trace = data["captureTrace"]!;
            if (fault == "budget") trace["status"] = "monster_probe_completed";
            if (fault == "cancel") trace["cancelled"] = true;
            if (fault == "partial") trace["suites"]!.AsArray().RemoveAt(6);
            if (fault == "scene") trace["suites"]![6]!["scenes"]!.AsArray().RemoveAt(2);
            if (fault == "power") trace["stageContext"]!["requestedPowerLimitW"] = 75;
            if (fault == "kind") trace["stageContext"]!["measurementKind"] = "cpu_gaming75_4w3s_v1";
            bool complete = false;
            try { complete = CpuStageManifestReader.ReadFull(JsonSerializer.SerializeToElement(data), "fixture.json", GcuFullCpuKind.Gaming60).Complete; } catch (JsonException) { }
            TestAssert.True(!complete);
        }
    }

    internal static JsonObject FullManifest(Guid run, Guid capture, int power)
    {
        var range = new { meanSamplesPerMinute = 1, minimumSamplesPerMinute = 1, maximumSamplesPerMinute = 1, rangeSamplesPerMinute = 0 };
        return JsonSerializer.SerializeToNode(new { schemaVersion = 1, captureTrace = new {
            captureId = capture, stageContext = new { runId = run, mode = "gaming", requestedPowerLimitW = power, stage = "scan", measurementIndex = 1,
                measurementKind = $"cpu_gaming{power}_4w3s_v1", workloadId = $"blender-cpu-5.2.0-full-{power}w-4w3s-v1", scoreClock = true,
                profileLabel = "游戏", controlVerified = false, formalEligible = false, actualAverageClockMHz = (double?)null,
                diagnosticSource = new { kind = "gcu_service_diagnostic", runId = run, evidenceRelativePath = "applied.json", evidenceSha256 = new string('A',64) } },
            confirmedProfile = "游戏", status = "capture_completed", cancelled = false, errors = Array.Empty<string>(),
            cleanup = new BlenderCaptureCleanup { CaptureReturned = true }, temperatureOpen = (object?)null, temperatureClose = (object?)null, emiCloseError = (string?)null,
            preparation = Array.Empty<object>(), suites = Enumerable.Range(0,7).Select(i => new {
                phase = i < 4 ? "warmup" : "scoring", index = i < 4 ? i + 1 : i - 3, confirmedProfile = "游戏", status = "complete", exitCode = 0,
                activeProcessCount = 0, error = (string?)null, totalSamplesPerMinute = 3, averagePackagePowerW = 50,
                workerJoined = true, renderPipeStartAttempted = false, renderPipeClosed = false,
                cleanup = new BlenderProcessCleanup { StartAttempted = true, StartReturned = true, CompletionObserved = true, SessionDisposed = true },
                scenes = new[] { "monster","junkshop","classroom" }.Select(scene => new { scene, deviceType = "CPU", blenderVersion = "5.2.0", samplesPerMinute = 1 }) }),
            summary = new { sceneScores = new Dictionary<string,object> { ["monster"]=range,["junkshop"]=range,["classroom"]=range },
                suiteTotals = new { meanSamplesPerMinute = 3, minimumSamplesPerMinute = 3, maximumSamplesPerMinute = 3, rangeSamplesPerMinute = 0 } }
        } })!.AsObject();
    }
    private sealed class Watch : IDisposable { public void Dispose() { } }
}
