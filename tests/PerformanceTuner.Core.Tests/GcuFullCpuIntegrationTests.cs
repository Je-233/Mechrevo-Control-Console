using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuFullCpuIntegrationTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(GcuFullCpuOfflineFlowKeepsBoundaries), () => GcuFullCpuOfflineFlowKeepsBoundaries().GetAwaiter().GetResult())
    };

    // Catches dropped raw streams, mixed full identities, optional energy promoted to verified,
    // recovery erasing a failed capture, and cancellation returning before resource cleanup.
    private static async Task GcuFullCpuOfflineFlowKeepsBoundaries()
    {
        var pair = new GcuFullCpuPairReportTests.Pair();
        var evidence = new JsonArray();
        foreach (var (files, power) in new[] { (pair.At60, 60), (pair.At75, 75) })
        {
            var trace = await CaptureRaw(files, power, cancel: false);
            TestAssert.Equal("capture_completed", trace.Status);
            TestAssert.Equal(7, trace.Suites.Count);
            TestAssert.Equal(21, trace.Suites.Sum(suite => suite.Scenes.Count));
            TestAssert.True(trace.Suites.All(suite => suite.WorkerJoined == true && suite.FullEnergy?.SamplingJoined == true));

            // Compose the existing score-clock fixture with the real sampler's offline output.
            // This is deliberately not a claim of one live native capture or real clock alignment.
            var manifest = Read(files.Manifest!);
            foreach (var suite in trace.Suites)
            {
                var saved = manifest["captureTrace"]!["suites"]!.AsArray().Single(item =>
                    item!["phase"]!.GetValue<string>() == suite.Phase && item["index"]!.GetValue<int>() == suite.Index)!;
                saved["fullEnergy"] = JsonSerializer.SerializeToNode(suite.FullEnergy, BlenderGcuDiagnostic.JsonOptions);
            }
            Write(files.Manifest!, manifest);
            pair.Save(files);
            var kind = power == 60 ? GcuFullCpuKind.Gaming60 : GcuFullCpuKind.Gaming75;
            var read = await GcuDiagnosticHistory.ReadFullCpuAsync(pair.Root, files.Id, Hash(files.PackagePath), kind, CancellationToken.None);
            TestAssert.True(read.Cpu.Validation.CpuComplete && read.Cpu.Validation.RecoverySafe);
            var scenes = read.Cpu.Stage.Measurement!.Rounds.Where(round => round.Phase == "scoring").SelectMany(round => round.Scenes).ToArray();
            TestAssert.Equal(9, scenes.Length);
            TestAssert.True(scenes.All(scene => scene.ScoreEnergy is { Status: "unknown_semantics", AcceptedIntervalCount: 0,
                AveragePackagePowerW: null, EnergyJ: null, SemanticsEvidenceId: null }));
            TestAssert.True(!(await GcuDiagnosticHistory.ReadCpuAsync(pair.Root, files.Id, Hash(files.PackagePath), CancellationToken.None)).Validation.CpuComplete);

            // One worker identity change must invalidate completion even when its hash references are rebound.
            files.Worker!["measurementKind"] = power == 60 ? "cpu_gaming75_4w3s_v1" : "cpu_gaming60_4w3s_v1";
            pair.Save(files);
            var rejected = await GcuDiagnosticHistory.ReadFullCpuAsync(pair.Root, files.Id, Hash(files.PackagePath), kind, CancellationToken.None);
            TestAssert.True(!rejected.Cpu.Validation.CpuComplete);
            files.Worker["measurementKind"] = $"cpu_gaming{power}_4w3s_v1";
            pair.Save(files);
            evidence.Add(new JsonObject { ["power"] = power, ["runId"] = files.Id, ["captureId"] = files.Capture,
                ["rawSuiteCount"] = 7, ["scoredSceneCount"] = 9, ["identityMutationRejected"] = true });
        }

        var report = await pair.Read();
        TestAssert.True(report.ScoresComplete && report.RecoverySafe && report.PairConditionsMatched);
        TestAssert.True(!report.ScoreEnergyAvailable && report.Scores.Count == 4);
        string conditions = Path.Combine(pair.Root, "conditions.json");
        Write(conditions, JsonSerializer.SerializeToNode(pair.Conditions, BlenderGcuDiagnostic.JsonOptions)!);
        var before = Directory.GetFiles(pair.Root, "*", SearchOption.AllDirectories).ToDictionary(path => path, Hash);
        using var output = new StringWriter();
        TestAssert.Equal<int?>(0, await BlenderGcuDiagnostic.RunPairReportCommandAsync(
            ["--read-gcu-full-cpu-pair", pair.At60.Id.ToString("D"), Hash(pair.At60.PackagePath), pair.At75.Id.ToString("D"), Hash(pair.At75.PackagePath), conditions], pair.Root, output));
        using var json = JsonDocument.Parse(output.ToString());
        TestAssert.True(json.RootElement.GetProperty("scoresComplete").GetBoolean());
        TestAssert.True(!json.RootElement.GetProperty("scoreEnergyAvailable").GetBoolean());
        var after = Directory.GetFiles(pair.Root, "*", SearchOption.AllDirectories).ToDictionary(path => path, Hash);
        TestAssert.True(before.Count == after.Count && before.All(entry => after[entry.Key] == entry.Value));

        foreach (int power in new[] { 60, 75 })
        {
            var failed = GcuFullCpuHistoryTests.Full(power, failed: true);
            var recovery = new GcuRecoveryHistoryTests.RecoveryFiles(failed, schema: 2);
            recovery.Complete();
            TestAssert.True(await failed.Check() is null);
            var read = await GcuDiagnosticHistory.ReadFullCpuAsync(failed.Root, failed.Id, Hash(failed.PackagePath),
                power == 60 ? GcuFullCpuKind.Gaming60 : GcuFullCpuKind.Gaming75, CancellationToken.None);
            TestAssert.True(read.Cpu.Validation.RecoverySafe && !read.Cpu.Validation.CpuComplete);
            TestAssert.Equal("failed", Read(failed.Run("completion.json"))["value"]!["status"]!.GetValue<string>());
            var cancelled = await CaptureRaw(failed, power, cancel: true);
            TestAssert.True(cancelled.Cancelled && cancelled.Status == "capture_incomplete" && cancelled.Summary is null);
            TestAssert.Equal(1, cancelled.Suites.Count);
            TestAssert.True(cancelled.Suites.All(suite => suite.WorkerJoined == true && suite.FullEnergy?.SamplingJoined == true
                && suite.ActiveProcessCount == 0 && suite.Cleanup?.SessionDisposed == true));
        }
        Write(Path.Combine(pair.Root, "integration-evidence.json"), new { implemented_offline = true, deployed = false, prepared = false,
            field_completed = false, hardwareEnergyTimeSemanticsProven = false, formalEligible = false,
            fixtureComposition = true, singleLiveNativeSession = false, runs = evidence });
    }

    private static async Task<BlenderOpenDataCaptureTrace> CaptureRaw(Files files, int power, bool cancel)
    {
        string root = BlenderFullCpuTests.Root();
        var type = typeof(BlenderOpenDataCaptureTests).GetNestedType("TestRun", BindingFlags.NonPublic)!;
        object fixture = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [null, root, false], null)!;
        type.GetProperty("FullCpu")!.SetValue(fixture, true);
        type.GetProperty("ConfirmedProfile")!.SetValue(fixture, "游戏");
        object clock = type.GetProperty("Clock")!.GetValue(fixture)!;
        clock.GetType().GetProperty("TimestampUnitsPerMillisecond")!.SetValue(clock, 10_000);
        object device = type.GetProperty("EmiDevice")!.GetValue(fixture)!;
        object pawn = type.GetProperty("Pawn")!.GetValue(fixture)!;
        object process = type.GetProperty("Process")!.GetValue(fixture)!;
        using var cancellation = new CancellationTokenSource();
        using var sampled = new ManualResetEventSlim();
        device.GetType().GetProperty("Observe")!.SetValue(device, (Action<string>)(step => { if (step == "emi-2") sampled.Set(); }));
        int starts = 0;
        process.GetType().GetProperty("Observe")!.SetValue(process, (Action<string>)(step =>
        {
            if (step == "start" && Interlocked.Increment(ref starts) == 1)
            {
                TestAssert.True(sampled.Wait(TimeSpan.FromSeconds(2)));
                if (cancel) cancellation.Cancel();
            }
        }));
        var context = new BlenderCpuStageContext(files.Id, OperatingMode.Gaming, power, BlenderCpuStagePhase.Scan, 1)
        {
            FullIdentity = GcuFullCpuContract.ForPower(power),
            DiagnosticSource = new("gcu_service_diagnostic", files.Id, files.Request!["appliedPath"]!.GetValue<string>(),
                files.Request["appliedSha256"]!.GetValue<string>())
        };
        var input = new BlenderOpenDataCaptureTrace { CaptureId = files.Capture, StageContext = context };
        var trace = await (Task<BlenderOpenDataCaptureTrace>)type.GetMethod("ExecuteAsync")!.Invoke(fixture,
            [cancellation.Token, false, false, input, null])!;
        TestAssert.Equal(1, (int)device.GetType().GetProperty("DisposeCount")!.GetValue(device)!);
        TestAssert.Equal(1, (int)pawn.GetType().GetProperty("CloseCount")!.GetValue(pawn)!);
        File.WriteAllText(Path.Combine(root, "integration-raw-trace.json"), JsonSerializer.Serialize(trace, BlenderGcuDiagnostic.JsonOptions));
        return trace;
    }
}
