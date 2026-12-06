using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.CpuCalibration;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuMonsterProbeHistoryTests
{
    internal const string Kind = "cpu_gaming75_monster_probe_v1";
    internal const string Kind60 = "cpu_gaming60_monster_probe_v1";
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(MonsterHistoryAcceptsSafeProbeButNotJointScore), ControllerFixture.Case(MonsterHistoryAcceptsSafeProbeButNotJointScore)),
        (nameof(MonsterHistoryRejectsMissingSamplerCleanupAndBadIdentity), ControllerFixture.Case(MonsterHistoryRejectsMissingSamplerCleanupAndBadIdentity)),
        (nameof(MonsterManifestRecognizesExpectedPartialWindow), MonsterManifestRecognizesExpectedPartialWindow),
        (nameof(MonsterEnergyGapsNeverBecomeZeroPower), MonsterEnergyGapsNeverBecomeZeroPower),
        (nameof(MonsterWorkerRequestCannotUseSevenSuiteEntry), ControllerFixture.Case(MonsterWorkerRequestCannotUseSevenSuiteEntry)),
        (nameof(MonsterUsableRequiresTemperatureAndAlignedEnergy), MonsterUsableRequiresTemperatureAndAlignedEnergy),
        (nameof(MonsterWorkerCleanupIncludesEnergySampler), MonsterWorkerCleanupIncludesEnergySampler),
        (nameof(MonsterInitialEnergyFailureDoesNotInventRunningSampler), MonsterInitialEnergyFailureDoesNotInventRunningSampler),
        (nameof(Monster60ManifestRequiresMatchingRequestedKind), Monster60ManifestRequiresMatchingRequestedKind),
        (nameof(Monster60HistoryAcceptsSafeProbeButNotJointScore), ControllerFixture.Case(Monster60HistoryAcceptsSafeProbeButNotJointScore)),
        (nameof(Monster60HistoryRejectsMixedPowerAndRecovery), ControllerFixture.Case(Monster60HistoryRejectsMixedPowerAndRecovery)),
        (nameof(Monster60WorkerCarriesRequestKind), ControllerFixture.Case(Monster60WorkerCarriesRequestKind)),
        (nameof(Monster60HistoryRejectsIndependentRecovery), ControllerFixture.Case(Monster60HistoryRejectsIndependentRecovery)),
        (nameof(Monster60HistoryChecksServiceOnlyWaitPower), ControllerFixture.Case(Monster60HistoryChecksServiceOnlyWaitPower))
    ];

    internal static Files Probe(int power = 75, bool recoveryUnconfirmed = false)
    {
        string kind = power == 60 ? Kind60 : Kind;
        var f = new Files(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/g60e/probe-history", Guid.NewGuid().ToString("N")));
        f.Package(2); f.Complete(cpu: true, recoveryUnconfirmed: recoveryUnconfirmed);
        if (power == 60)
        {
            foreach (string stage in recoveryUnconfirmed ? new[] { "Applied" } : new[] { "Applied", "BeforeRestore" })
            {
                var profile = Read(f.Run(stage + "-profile.bin")); profile["CPU"]!["PL1"] = power;
                Write(f.Run(stage + "-profile.bin"), profile);
                var observation = f.Result["observations"]![stage]!;
                observation["snapshot"]!["pl1"] = power; observation["snapshot"]!["profileSha256"] = Hash(f.Run(stage + "-profile.bin"));
                observation["before"]!["CPU_PL1"] = power; observation["after"]!["CPU_PL1"] = power;
                foreach (var state in observation["observedStates"]!.AsArray()) state!["CPU_PL1"] = power;
                observation["firmware"]![0] = power;
                f.WriteStage(stage, observation);
            }
            f.WriteStage("BeforeApply", JsonSerializer.SerializeToNode(new { PL1 = "60" })!);
            f.Request!["appliedSha256"] = Hash(f.Run("000003-Applied.json"));
        }
        var package = Read(f.PackagePath);
        package["schemaVersion"] = 3;
        package["scope"] = JsonSerializer.SerializeToNode(new { kind, operatingMode = 1, profileIndex = 0, applyPl1 = power, restorePl1 = 80,
            scenes = new[] { "monster" }, outerSuites = 1, internalWarmups = 1, fullAttempts = 1, afterBeginMilliseconds = 5000, totalMilliseconds = 20000,
            energyIntervalMilliseconds = 250, maximumStartingTemperatureCelsius = 80, instantStopTemperatureCelsius = 95, sustainedTemperatureCelsius = 90,
            sustainedDurationMilliseconds = 10000, load = true, openOfficialUi = false, serviceMaySaveOfficialProfileAndLogs = true, formalEligible = false });
        Write(f.PackagePath, package);
        f.Request!["schemaVersion"] = 2; f.Request["diagnosticKind"] = kind; f.Request["packageSha256"] = Hash(f.PackagePath); f.WriteRequest();
        Write(f.Run("cpu-worker-started.once"), new { schemaVersion = 1, runId = f.Id, captureId = f.Capture, requestSha256 = Hash(f.Run("cpu-request.json")) });
        var manifest = Read(f.Manifest!); var trace = manifest["captureTrace"]!;
        trace["stageContext"]!["stage"] = "diagnostic";
        trace["stageContext"]!["mode"] = "gaming";
        trace["stageContext"]!["requestedPowerLimitW"] = power;
        trace["stageContext"]!["diagnosticSource"]!["evidenceSha256"] = f.Request["appliedSha256"]!.DeepClone();
        trace["stageContext"]!["actualAverageClockMHz"] = null;
        trace["stageContext"]!["measurementIndex"] = 1;
        trace["stageContext"]!["workloadId"] = power == 60 ? "blender-cpu-5.2.0-monster-probe-60w-5s-v1" : "blender-cpu-5.2.0-monster-probe-5s-v1";
        trace["stageContext"]!["formalEligible"] = false;
        trace["summary"] = null;
        trace["timestampFrequency"] = 1000;
        trace["suites"] = JsonSerializer.SerializeToNode(new[] { new { phase = "diagnostic", index = 1, workerJoined = true,
            renderPipeStartAttempted = false, renderPipeClosed = false, cleanup = new { startAttempted = false }, activeProcessCount = 0,
            scenes = Array.Empty<object>(), renderWindows = Array.Empty<object>(), temperatureChecks = new[] { new { ok = true, temperatureCelsius = 75,
                call = new { beforeTimestamp = 425L, afterTimestamp = 426L, timestampFrequency = 1000L } } } } });
        trace["monsterProbe"] = JsonSerializer.SerializeToNode(new { kind, afterBeginMilliseconds = 5000, totalMilliseconds = 20000, energyIntervalMilliseconds = 250,
            loadStartedTimestamp = 100L, beginReceivedTimestamp = 200L, stopRequestedTimestamp = 5200L, workloadExitedTimestamp = 5250L, stopReason = "begin_budget",
            energySamplingStarted = true, energySamplingJoined = true, energyReaderReleased = true,
            energySamples = new[] { Sample(0, 300), Sample(1, 550) } });
        Write(f.Manifest!, manifest);
        f.Worker!["schemaVersion"] = 2; f.Worker["diagnosticKind"] = kind; f.Worker["diagnosticUsable"] = true; f.Worker["stopReason"] = "begin_budget";
        f.Worker["packageSha256"] = Hash(f.PackagePath); f.Worker["requestSha256"] = Hash(f.Run("cpu-request.json"));
        f.Worker["measurementCompleted"] = false; f.Worker["cancelled"] = true;
        f.Result["status"] = recoveryUnconfirmed ? "failed" : "cancelled"; f.Result["work"]!["measurementCompleted"] = false; f.Result["work"]!["cancelled"] = true;
        f.Result["work"]!["diagnosticUsable"] = true; f.Result["work"]!["stopReason"] = "begin_budget";
        Save(f);
        return f;
    }

    private static object Sample(int index, long tick) => new { index, attemptStartedTimestamp = tick, lockAcquiredTimestamp = tick,
        attemptCompletedTimestamp = tick + 1, reading = new { energyPwh = (ulong)(100 + index * 100), deviceTime100Ns = (ulong)(1000 + index * 2500000),
            readStartedTimestamp = tick, readCompletedTimestamp = tick + 1 }, error = (string?)null };

    internal static void Save(Files f)
    {
        f.Worker!["manifestSha256"] = Hash(f.Manifest!); f.WriteWorker(); f.SaveCompletion();
        var summary = Read(f.Run("cpu-diagnostic.json")); summary["schemaVersion"] = 2; summary["diagnosticKind"] = f.Request!["diagnosticKind"]!.DeepClone();
        summary["diagnosticUsable"] = f.Worker["diagnosticUsable"]!.DeepClone(); summary["stopReason"] = f.Worker["stopReason"]?.DeepClone();
        Write(f.Run("cpu-diagnostic.json"), summary);
    }

    private static async Task MonsterHistoryAcceptsSafeProbeButNotJointScore()
    {
        var f = Probe();
        TestAssert.True(await f.Check() is null);
        var read = await GcuDiagnosticHistory.ReadCpuAsync(f.Root, f.Id, Hash(f.PackagePath), CancellationToken.None);
        TestAssert.True(!read.Validation.CpuComplete);
        TestAssert.True(read.Stage.Measurement is null);
    }

    private static async Task MonsterHistoryRejectsMissingSamplerCleanupAndBadIdentity()
    {
        foreach (string fault in new[] { "joined", "released", "budget", "kind", "measurement", "hash", "restore" })
        {
            var f = Probe(); var m = Read(f.Manifest!);
            if (fault == "joined") m["captureTrace"]!["monsterProbe"]!["energySamplingJoined"] = false;
            if (fault == "released") m["captureTrace"]!["monsterProbe"]!["energyReaderReleased"] = false;
            if (fault == "budget") m["captureTrace"]!["monsterProbe"]!["afterBeginMilliseconds"] = 30000;
            if (fault == "kind") m["captureTrace"]!["monsterProbe"]!["kind"] = "cpu_gaming75_4w3s";
            if (fault == "measurement") f.Worker!["measurementCompleted"] = true;
            if (fault == "restore") f.Result["recovery"] = "unconfirmed";
            Write(f.Manifest!, m); Save(f);
            if (fault == "hash") File.AppendAllText(f.Manifest!, " ");
            TestAssert.True(await f.Check() is not null);
        }
    }

    private static void MonsterManifestRecognizesExpectedPartialWindow()
    {
        var f = Probe(); var output = new StringWriter();
        string[] args = ["--validate-gcu-monster-probe-manifest", f.Manifest!, Hash(f.Manifest!), f.Id.ToString("D"), f.Capture.ToString("D"),
            f.Request!["appliedPath"]!.GetValue<string>(), f.Request["appliedSha256"]!.GetValue<string>()];
        TestAssert.Equal<int?>(0, BlenderGcuDiagnostic.RunManifestCommand(args, f.Root, output));
        var value = JsonNode.Parse(output.ToString())!;
        TestAssert.True(value["identityMatched"]!.GetValue<bool>() && value["diagnosticUsable"]!.GetValue<bool>());
        TestAssert.True(!value["measurementCompleted"]!.GetValue<bool>());
        args[0] = "--validate-gcu-cpu-manifest";
        TestAssert.Equal<int?>(1, BlenderGcuDiagnostic.RunManifestCommand(args, f.Root, new StringWriter()));
    }

    private static void MonsterEnergyGapsNeverBecomeZeroPower()
    {
        foreach (string fault in new[] { "none", "energy", "time", "gap" })
        {
            var f = Probe(); var manifest = Read(f.Manifest!); var frames = manifest["captureTrace"]!["monsterProbe"]!["energySamples"]!;
            if (fault == "energy") frames[1]!["reading"]!["energyPwh"] = 99;
            if (fault == "time") frames[1]!["reading"]!["deviceTime100Ns"] = 1000;
            if (fault == "gap") { frames[1]!["reading"] = null; frames[1]!["error"] = "injected read failure"; }
            var value = GcuMonsterProbeManifest.Read(JsonSerializer.SerializeToElement(manifest));
            TestAssert.Equal(fault == "none", value.Usable);
            TestAssert.Equal(1, value.EnergyIntervals.Count);
            if (fault == "none") TestAssert.Equal(100 * 0.036 / 2500000, value.EnergyIntervals[0].AveragePowerW!.Value);
            else TestAssert.True(value.EnergyIntervals[0].AveragePowerW is null && value.EnergyIntervals[0].UnavailableReason is not null);
        }
    }

    private static Task MonsterWorkerRequestCannotUseSevenSuiteEntry() => WorkerRequest(Kind);
    private static Task Monster60WorkerCarriesRequestKind() => WorkerRequest(Kind60);
    private static async Task WorkerRequest(string kind)
    {
        foreach (string fault in new[] { "none", "kind", "version", "extra", "oldEntry", "hash" })
        {
            string root = Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/g60e/probe-worker", Guid.NewGuid().ToString("N"));
            Guid id = Guid.NewGuid(), captureId = Guid.NewGuid();
            string directory = Path.Combine(root, ".tools/gcu-pl1-control/results", id.ToString("N"));
            string applied = Path.Combine(directory, "000003-Applied.json"), path = Path.Combine(directory, "cpu-request.json");
            Write(applied, new { runId = id, stage = "Applied" });
            var request = JsonSerializer.SerializeToNode(new { schemaVersion = 2, diagnosticKind = kind, runId = id, captureId, parentPid = 123,
                packageSha256 = new string('A', 64), appliedPath = Path.GetRelativePath(root, applied), appliedSha256 = Hash(applied), inputKind = "offline_simulation" })!;
            if (fault == "kind") request["diagnosticKind"] = "other";
            if (fault == "version") request["schemaVersion"] = 1;
            if (fault == "extra") request["extra"] = true;
            Write(path, request);
            int calls = 0;
            string flag = fault == "oldEntry" ? "--capture-gcu-gaming75" : "--capture-gcu-monster-probe";
            int? exit = await BlenderGcuDiagnostic.RunCommandAsync([flag, path, fault == "hash" ? new string('B', 64) : Hash(path)], root,
                (received, _) => { calls++; TestAssert.Equal(kind, received.DiagnosticKind); return Task.FromResult(new GcuCpuCapture(1, new() { Cleanup = new() { CaptureReturned = true } }, null)); },
                (_, _, _) => new EmptyWatch());
            TestAssert.Equal<int?>(1, exit);
            TestAssert.Equal(fault == "none" ? 1 : 0, calls);
            string result = Path.Combine(directory, "cpu-worker-result.json");
            TestAssert.Equal(fault == "none", File.Exists(result));
            if (fault == "none")
            {
                var value = Read(result);
                TestAssert.Equal(2, value["schemaVersion"]!.GetValue<int>());
                TestAssert.Equal(kind, value["diagnosticKind"]!.GetValue<string>());
                TestAssert.True(!value["measurementCompleted"]!.GetValue<bool>() && !value["diagnosticUsable"]!.GetValue<bool>());
            }
        }
    }
    private sealed class EmptyWatch : IDisposable { public void Dispose() { } }

    private static void Monster60ManifestRequiresMatchingRequestedKind()
    {
        var f = Probe(60);
        string[] args = ["--validate-gcu-monster-probe-manifest", f.Manifest!, Hash(f.Manifest!), f.Id.ToString("D"), f.Capture.ToString("D"),
            f.Request!["appliedPath"]!.GetValue<string>(), f.Request["appliedSha256"]!.GetValue<string>(), "--diagnostic-kind", Kind60];
        TestAssert.Equal<int?>(0, BlenderGcuDiagnostic.RunManifestCommand(args, f.Root, new StringWriter()));
        TestAssert.Equal<int?>(1, BlenderGcuDiagnostic.RunManifestCommand(args[..7], f.Root, new StringWriter()));
        var original = Read(f.Manifest!);
        foreach (string fault in new[] { "kind", "power", "workload" })
        {
            var m = original.DeepClone();
            if (fault == "kind") m["captureTrace"]!["monsterProbe"]!["kind"] = Kind;
            if (fault == "power") m["captureTrace"]!["stageContext"]!["requestedPowerLimitW"] = 75;
            if (fault == "workload") m["captureTrace"]!["stageContext"]!["workloadId"] = "blender-cpu-5.2.0-monster-probe-5s-v1";
            Write(f.Manifest!, m); args[2] = Hash(f.Manifest!);
            TestAssert.Equal<int?>(1, BlenderGcuDiagnostic.RunManifestCommand(args, f.Root, new StringWriter()));
        }
        args[8] = "other";
        TestAssert.Equal<int?>(2, BlenderGcuDiagnostic.RunManifestCommand(args, f.Root, new StringWriter()));
        args[8] = Kind60; args[0] = "--validate-gcu-cpu-manifest";
        TestAssert.Equal<int?>(2, BlenderGcuDiagnostic.RunManifestCommand(args, f.Root, new StringWriter()));
    }

    private static async Task Monster60HistoryAcceptsSafeProbeButNotJointScore()
    {
        var f = Probe(60);
        TestAssert.True(await f.Check() is null);
        var read = await GcuDiagnosticHistory.ReadCpuAsync(f.Root, f.Id, Hash(f.PackagePath), CancellationToken.None);
        TestAssert.True(!read.Validation.CpuComplete && read.Stage.Measurement is null);
    }

    private static async Task Monster60HistoryRejectsMixedPowerAndRecovery()
    {
        TestAssert.True(await Probe(60).Check() is null);
        foreach (string fault in new[] { "scope", "summary", "request", "worker", "manifest", "beforeApply", "beforeRestore", "cleanup", "recovery" })
        {
            var f = Probe(60, recoveryUnconfirmed: fault == "recovery");
            if (fault == "scope") { var p = Read(f.PackagePath); p["scope"]!["applyPl1"] = 75; Write(f.PackagePath, p); }
            if (fault == "request") f.Request!["diagnosticKind"] = Kind;
            if (fault == "worker") f.Worker!["diagnosticKind"] = Kind;
            if (fault == "manifest") { var m = Read(f.Manifest!); m["captureTrace"]!["monsterProbe"]!["kind"] = Kind; Write(f.Manifest!, m); }
            if (fault == "beforeApply") f.WriteStage("BeforeApply", JsonSerializer.SerializeToNode(new { PL1 = "75" })!);
            if (fault == "beforeRestore")
            {
                var observation = f.Result["observations"]!["BeforeRestore"]!;
                observation["before"]!["CPU_PL1"] = 75; observation["after"]!["CPU_PL1"] = 75;
                foreach (var state in observation["observedStates"]!.AsArray()) state!["CPU_PL1"] = 75;
                f.WriteStage("BeforeRestore", observation);
            }
            if (fault == "cleanup") { f.Worker!["cleanupConfirmed"] = false; f.Result["work"]!["cleanupConfirmed"] = false; }
            f.Request!["packageSha256"] = Hash(f.PackagePath); f.WriteRequest();
            f.Worker!["packageSha256"] = Hash(f.PackagePath); f.Worker["requestSha256"] = Hash(f.Run("cpu-request.json"));
            Write(f.Run("cpu-worker-started.once"), new { schemaVersion = 1, runId = f.Id, captureId = f.Capture, requestSha256 = Hash(f.Run("cpu-request.json")) });
            Save(f);
            if (fault is "summary" or "request") { var s = Read(f.Run("cpu-diagnostic.json")); s["diagnosticKind"] = fault == "summary" ? Kind : Kind60; Write(f.Run("cpu-diagnostic.json"), s); }
            TestAssert.True(await f.Check() is not null);
        }
    }

    private static async Task Monster60HistoryRejectsIndependentRecovery()
    {
        var f = Probe(60, recoveryUnconfirmed: true);
        new GcuRecoveryHistoryTests.RecoveryFiles(f).Complete();
        string? reason = await f.Check();
        TestAssert.True(reason?.Contains("60 W短诊断尚不支持独立恢复回执", StringComparison.Ordinal) == true);
    }

    private static async Task Monster60HistoryChecksServiceOnlyWaitPower()
    {
        var f = Probe(60);
        var wait = f.Result["observations"]!["Applied"]!.DeepClone(); wait["serviceOnly"] = true;
        f.Result["observations"]!["Wait01"] = wait; f.WriteStage("Wait01", wait); Save(f);
        TestAssert.True(await f.Check() is null);
        foreach (var state in wait["observedStates"]!.AsArray()) state!["CPU_PL1"] = 75;
        f.WriteStage("Wait01", wait); Save(f);
        TestAssert.True(await f.Check() is not null);
    }

    private static void MonsterUsableRequiresTemperatureAndAlignedEnergy()
    {
        foreach (string fault in new[] { "noDts", "deviceSpan", "noSuite", "preBegin" })
        {
            var f = Probe(); var manifest = Read(f.Manifest!); var trace = manifest["captureTrace"]!;
            if (fault == "noDts") trace["suites"]![0]!["temperatureChecks"] = new JsonArray();
            if (fault == "deviceSpan") trace["monsterProbe"]!["energySamples"]![1]!["reading"]!["deviceTime100Ns"] = 2000;
            if (fault == "noSuite") trace["suites"] = new JsonArray();
            if (fault == "preBegin") trace["monsterProbe"]!["beginReceivedTimestamp"] = 600;
            TestAssert.True(!GcuMonsterProbeManifest.Read(JsonSerializer.SerializeToElement(manifest)).Usable);
        }
    }
    private static void MonsterWorkerCleanupIncludesEnergySampler()
    {
        var trace = new BlenderOpenDataCaptureTrace { Cleanup = new() { CaptureReturned = true },
            MonsterProbe = new() { EnergySamplingStarted = true } };
        TestAssert.Equal(2, BlenderGcuDiagnostic.CleanupErrors(trace).Count);
        trace.MonsterProbe.EnergySamplingJoined = true;
        TestAssert.Equal(1, BlenderGcuDiagnostic.CleanupErrors(trace).Count);
        trace.MonsterProbe.EnergyReaderReleased = true;
        TestAssert.Equal(0, BlenderGcuDiagnostic.CleanupErrors(trace).Count);
    }
    private static void MonsterInitialEnergyFailureDoesNotInventRunningSampler()
    {
        var f = Probe(); var m = Read(f.Manifest!); var probe = m["captureTrace"]!["monsterProbe"]!;
        probe["energySamplingStarted"] = false; probe["energySamplingJoined"] = false; probe["energyReaderReleased"] = true;
        foreach (string field in new[] { "loadStartedTimestamp", "beginReceivedTimestamp", "stopRequestedTimestamp", "workloadExitedTimestamp", "stopReason" }) probe[field] = null;
        probe["energySamples"] = new JsonArray(JsonSerializer.SerializeToNode(new { index = 0, attemptStartedTimestamp = 100L,
            lockAcquiredTimestamp = 100L, attemptCompletedTimestamp = 101L, reading = (object?)null, error = "injected initial read failure" }));
        var value = GcuMonsterProbeManifest.Read(JsonSerializer.SerializeToElement(m));
        TestAssert.True(!value.Usable && value.EnergyIntervals.Count == 0);
    }
}
