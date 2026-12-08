using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.UI.Dispatching;
using PerformanceTuner.App;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class GcuDiagnosticHistoryTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuHistoryBlocksMissingCompletion), ControllerFixture.Case(GcuHistoryBlocksMissingCompletion)),
        (nameof(GcuHistoryBlocksUnknownCleanup), ControllerFixture.Case(GcuHistoryBlocksUnknownCleanup)),
        (nameof(GcuHistoryBindsRunAndHashes), ControllerFixture.Case(GcuHistoryBindsRunAndHashes)),
        (nameof(GcuHistoryRejectsSimulationForFieldRun), ControllerFixture.Case(GcuHistoryRejectsSimulationForFieldRun)),
        (nameof(GcuHistoryReadsCompletedNoLoadV1), ControllerFixture.Case(GcuHistoryReadsCompletedNoLoadV1)),
        (nameof(GcuHistoryPreservesLegacyReceiptRules), ControllerFixture.Case(GcuHistoryPreservesLegacyReceiptRules)),
        (nameof(GcuHistoryAllowsRestoredWithoutWorker), ControllerFixture.Case(GcuHistoryAllowsRestoredWithoutWorker)),
        (nameof(GcuHistoryIgnoresUnlinkedSimulationButBlocksOrphanFieldRun), ControllerFixture.Case(GcuHistoryIgnoresUnlinkedSimulationButBlocksOrphanFieldRun)),
        (nameof(GcuHistoryRechecksBeforeAppWrites), ControllerFixture.Case(GcuHistoryRechecksBeforeAppWrites)),
        (nameof(GcuHistoryCliIsReadonlyAndRejectsInvalidArguments), ControllerFixture.Case(GcuHistoryCliIsReadonlyAndRejectsInvalidArguments)),
        (nameof(GcuHistoryAcceptsExcludedOldPowerButKeepsCandidateAndConflictChecks), ControllerFixture.Case(GcuHistoryAcceptsExcludedOldPowerButKeepsCandidateAndConflictChecks))
    ];

    private static async Task GcuHistoryAcceptsExcludedOldPowerButKeepsCandidateAndConflictChecks()
    {
        foreach (string fault in new[] { "none", "before", "after", "nonPl1", "mode", "workPower" })
        {
            var f = Files.Completed(cpu: false);
            var observation = f.Result["observations"]!["Applied"]!;
            var old = observation["before"]!.DeepClone();
            old["CPU_PL1"] = 80;
            if (fault == "nonPl1") old["CPU_PL2"] = 79;
            if (fault == "mode") old["OperatingMode"] = 2;
            observation["observedStates"]!.AsArray().Add(old);
            if (fault is "before" or "after") observation[fault]!["CPU_PL1"] = 80;
            f.WriteStage("Applied", observation);
            if (fault == "workPower")
            {
                var during = observation.DeepClone();
                during["serviceOnly"] = true;
                f.Result["observations"]!["Wait0"] = during;
                f.WriteStage("Wait0", during);
            }
            f.SaveCompletion();
            TestAssert.Equal(fault == "none", await f.Check() is null);
        }
    }

    private static async Task GcuHistoryBlocksMissingCompletion()
    {
        var f = new Files();
        f.Package(2, launch: false);
        TestAssert.True(await f.Check() is null);
        f.Launch();
        TestAssert.True(await f.Check() is not null);
        f.Start();
        TestAssert.True(await f.Check() is not null);
        f.Complete(cpu: true);
        TestAssert.True(await f.Check() is null);
        var second = new Files(f.Root);
        second.Package(2);
        TestAssert.True((await f.Check())?.Contains(second.Id.ToString("D")) == true);
    }

    private static async Task GcuHistoryCliIsReadonlyAndRejectsInvalidArguments()
    {
        var f = new Files();
        var output = new StringWriter();
        TestAssert.Equal<int?>(0, await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--check-measurement-history"], f.Root, output));
        TestAssert.True(JsonNode.Parse(output.ToString())!["allowed"]!.GetValue<bool>());
        TestAssert.True(!Directory.Exists(f.Root));
        f.Package(2);
        var originals = Directory.GetFiles(f.Root, "*", SearchOption.AllDirectories).ToDictionary(p => p, Hash);
        output = new StringWriter();
        TestAssert.Equal<int?>(1, await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--check-measurement-history"], f.Root, output));
        TestAssert.True(!JsonNode.Parse(output.ToString())!["allowed"]!.GetValue<bool>());
        TestAssert.True(originals.All(pair => Hash(pair.Key) == pair.Value));
        TestAssert.Equal<int?>(2, await BlenderGcuDiagnostic.RunHistoryCommandAsync(["--check-measurement-history", "unexpected"], f.Root, new StringWriter()));
        TestAssert.Equal<int?>(null, await BlenderGcuDiagnostic.RunHistoryCommandAsync([], f.Root, new StringWriter()));
    }

    private static async Task GcuHistoryBlocksUnknownCleanup()
    {
        foreach (string fault in new[] { "settled", "cleanup", "worker", "cleanup-errors", "started-missing", "hidden-start", "trace-cleanup" })
        {
            var f = Files.Completed();
            if (fault == "settled") f.Result["work"]!["settled"] = false;
            if (fault == "cleanup") f.Result["work"]!["cleanupConfirmed"] = false;
            if (fault == "worker") f.Result["work"]!["workerResult"] = null;
            if (fault == "started-missing") f.Result["work"]!.AsObject().Remove("started");
            if (fault == "hidden-start") { f.Result["work"] = null; f.Result["status"] = "failed"; }
            if (fault == "trace-cleanup")
            {
                var manifest = Read(f.Manifest!);
                manifest["captureTrace"]!["cleanup"]!["captureReturned"] = false;
                Write(f.Manifest!, manifest);
                f.Worker!["manifestSha256"] = Hash(f.Manifest!);
                f.WriteWorker();
            }
            if (fault == "cleanup-errors")
            {
                f.Worker!["cleanupErrors"] = new JsonArray("reader close unknown");
                f.WriteWorker();
            }
            f.SaveCompletion();
            TestAssert.True(await f.Check() is not null);
        }
    }

    private static async Task GcuHistoryBindsRunAndHashes()
    {
        foreach (string fault in new[] { "run", "capture", "package", "request", "applied", "manifest", "worker", "snapshot", "omitted", "version", "duplicate", "escape" })
        {
            var f = Files.Completed();
            if (fault == "run") { f.Result["work"]!["workerResult"]!["path"] = "other/cpu-worker-result.json"; f.SaveCompletion(); }
            if (fault == "capture") { f.Worker!["captureId"] = Guid.NewGuid().ToString("D"); f.WriteWorker(); f.SaveCompletion(); }
            if (fault == "package") { f.Request!["packageSha256"] = new string('0', 64); f.WriteRequest(); f.SaveCompletion(); }
            if (fault == "request") File.AppendAllText(f.Run("cpu-request.json"), " ");
            if (fault == "applied") File.AppendAllText(f.Run("000003-Applied.json"), " ");
            if (fault == "manifest") File.AppendAllText(f.Manifest!, " ");
            if (fault == "worker") File.AppendAllText(f.Run("cpu-worker-result.json"), " ");
            if (fault == "snapshot") File.AppendAllText(f.Run("Restored-profile.bin"), " ");
            if (fault == "omitted") { var n = Read(f.Run("cpu-diagnostic.json")); n["files"]!.AsArray().RemoveAt(0); Write(f.Run("cpu-diagnostic.json"), n); }
            if (fault == "version") { var n = Read(f.PackagePath); n["schemaVersion"] = 99; Write(f.PackagePath, n); }
            if (fault == "duplicate") File.WriteAllText(f.Run("completion.json"), "{\"runId\":\"x\",\"runId\":\"y\"}");
            if (fault == "escape") { f.Request!["appliedPath"] = "../outside.json"; f.WriteRequest(); f.SaveCompletion(); }
            TestAssert.True(await f.Check() is not null);
        }
    }

    private static async Task GcuHistoryRejectsSimulationForFieldRun()
    {
        foreach (bool cpu in new[] { false, true })
        {
            var f = Files.Completed(cpu);
            f.Result["inputKind"] = "offline_simulation";
            f.Result["status"] = "simulated_completed";
            f.SaveCompletion();
            TestAssert.True(await f.Check() is not null);
        }
    }

    private static async Task GcuHistoryReadsCompletedNoLoadV1()
    {
        var f = Files.Completed(cpu: false);
        var before = Directory.GetFiles(f.Root, "*", SearchOption.AllDirectories).ToDictionary(p => p, Hash);
        TestAssert.True(await f.Check() is null);
        TestAssert.True(before.All(pair => Hash(pair.Key) == pair.Value));
        var restored = f.Result["observations"]!["Restored"]!;
        restored["firmware"]![0] = 75;
        f.WriteStage("Restored", restored);
        f.SaveCompletion();
        TestAssert.True(await f.Check() is not null);
    }

    private static async Task GcuHistoryPreservesLegacyReceiptRules()
    {
        var old = await CpuRecoveryReviewTests.Fixture.Create();
        var f = new Files(old.Root);
        f.Package(2); f.Complete(cpu: true);
        var reader = new CpuGpuHistoryReader(old.Root);
        TestAssert.True(await f.Check() is null && await reader.CheckAsync(CancellationToken.None) is not null);
        string original = await File.ReadAllTextAsync(old.Runner.ResultPath(old.Id));
        var review = await old.Runner.ReviewRecoveryAsync(old.Id, CancellationToken.None);
        TestAssert.True(review.Passed && await reader.CheckAsync(CancellationToken.None) is null);
        var read = await reader.ReadAsync(old.Id, CancellationToken.None);
        TestAssert.True(read.RecoveryBlocked && read.RecoveryReview is not null && read.Status == "failed");
        await File.AppendAllTextAsync(old.AttemptPath(review.CheckId), " ");
        TestAssert.True(await reader.CheckAsync(CancellationToken.None) is not null);
        TestAssert.Equal(original, await File.ReadAllTextAsync(old.Runner.ResultPath(old.Id)));
    }

    private static async Task GcuHistoryAllowsRestoredWithoutWorker()
    {
        foreach (bool explicitWork in new[] { false, true })
        {
            var f = new Files();
            f.Package(2); f.Complete(cpu: true, started: false);
            f.Result["status"] = "cancelled";
            if (explicitWork) f.Result["work"] = JsonSerializer.SerializeToNode(new { started = false, settled = true, cleanupConfirmed = false, measurementCompleted = false, cancelled = true, errors = Array.Empty<string>(), workerResult = (object?)null });
            f.SaveCompletion();
            TestAssert.True(await f.Check() is null);
        }
    }

    private static async Task GcuHistoryIgnoresUnlinkedSimulationButBlocksOrphanFieldRun()
    {
        var f = new Files();
        f.Start();
        Write(f.Run("completion.json"), new { runId = f.Id, stage = "Finished", value = new { inputKind = "offline_simulation", status = "failed" } });
        TestAssert.True(await f.Check() is null);
        Write(f.Run("cpu-request.json"), new { inputKind = "field_diagnostic", runId = f.Id });
        TestAssert.True(await f.Check() is not null);
    }

    private static async Task GcuHistoryRechecksBeforeAppWrites()
    {
        foreach (bool afterStartup in new[] { false, true })
        foreach (bool combined in new[] { false, true })
        {
            var f = new Files();
            var fixture = new ControllerFixture();
            int calls = 0;
            var runner = new CpuGpuMeasurementRunner((_, _) => { calls++; throw new Exception("must not run CPU"); }, (_, _) => throw new Exception("must not run GPU"), f.Root);
            var vm = new MainViewModel(new DispatcherQueue(), fixture.Hardware, fixture.Runner, fixture.Monitor, fixture.Store, fixture.Official,
                gamePl1Run: (_, _) => { calls++; throw new Exception("must not write PL1"); }, workspaceRoot: f.Root, cpuGpuRunner: runner);
            vm.SelectedModeIndex = (int)OperatingMode.Gaming;
            if (!afterStartup) f.Package(2);
            await vm.InitializeAsync();
            if (afterStartup) f.Package(2);
            if (combined) await vm.RequestCpuGpuAsync(); else await vm.RequestGamePl1Async(true);
            TestAssert.Equal(0, calls);
            TestAssert.True(!vm.CanRunCpuGpu && !vm.CanRunGamePl1 && vm.CanLoadCpuGpu);
            TestAssert.True(vm.CpuGpuText.Contains(f.Id.ToString("D")));
        }
    }

    internal static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    internal static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;
    internal static void Write(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(value));
    }

    internal sealed class Files
    {
        internal readonly string Root;
        internal readonly Guid Id = Guid.NewGuid();
        internal readonly Guid Capture = Guid.NewGuid();
        internal JsonNode Result = null!;
        internal JsonNode? Request, Worker;
        internal string? Manifest;
        private int _version;
        private bool _recoveryUnconfirmed;
        internal string DirectoryPath => Path.Combine(Root, ".tools", "gcu-pl1-control", "results", Id.ToString("N"));
        internal string PackageDirectory => Path.Combine(Root, ".tools", "gcu-pl1-control", "packages", Id.ToString("N"));
        internal string PackagePath => Path.Combine(PackageDirectory, "package.json");
        internal string Run(string name) => Path.Combine(DirectoryPath, name);
        internal Files(string? root = null) => Root = root ?? Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "s2-build", "fixtures", "history-tests", Guid.NewGuid().ToString("N"));
        internal Task<string?> Check() => GcuDiagnosticHistory.CheckAsync(Root, CancellationToken.None);
        internal static Files Completed(bool cpu = true) { var f = new Files(); f.Package(cpu ? 2 : 1); f.Complete(cpu); return f; }
        internal void Package(int version, bool launch = true)
        {
            _version = version;
            var package = JsonSerializer.SerializeToNode(new { schemaVersion = version, packageId = Id, status = "prepared", executed = false,
                scope = new { operatingMode = 1, profileIndex = 0, applyPl1 = 75, restorePl1 = 80, load = version == 2, formalEligible = false },
                files = new[] { new { path = "historical-source.ps1", sha256 = new string('A', 64) } } })!;
            if (version == 2) { package["inputKind"] = "field_diagnostic"; package["scope"]!["kind"] = "cpu_gaming75_4w3s"; }
            Write(PackagePath, package);
            if (launch) Launch();
        }
        internal void Launch() { Directory.CreateDirectory(PackageDirectory); File.WriteAllText(Path.Combine(PackageDirectory, "launch.once"), DateTimeOffset.UtcNow.ToString("O")); }
        internal void Start() { Directory.CreateDirectory(DirectoryPath); File.WriteAllText(Run("started.once"), Id.ToString("D")); }
        internal void Complete(bool cpu, bool started = true, bool recoveryUnconfirmed = false)
        {
            _recoveryUnconfirmed = recoveryUnconfirmed;
            Start();
            var observations = new JsonObject();
            foreach (var (stage, pl1) in new[] { ("Baseline", 80), ("Applied", 75), ("BeforeRestore", 75), ("Restored", 80) })
            {
                if (recoveryUnconfirmed && stage is "BeforeRestore" or "Restored") continue;
                Write(Run(stage + "-profile.bin"), new { Activated = true, Name = "Mode1_Profile1", CPU = new { PL1 = pl1, PL2 = 80, PL4 = 165, AmdSPL = 55, AmdSPPT = 55 }, GPU = new { Offset = 100 } });
                Write(Run(stage + "-mainOption.bin"), new { OperatingMode = 1 });
                var state = new { OperatingMode = 1, ProfileName = "Mode1_Profile1", OfficeProfileIndex = 0, GamingProfileIndex = 0, TurboProfileIndex = 0,
                    CPU_PL1 = pl1, CPU_PL1Minimum = 10, CPU_PL1Maximum = 80, CPU_PL2 = 80, CPU_PL2Minimum = 10, CPU_PL2Maximum = 80,
                    CPU_PL4 = 165, CPU_PL4Minimum = 10, CPU_PL4Maximum = 165, CPU_AmdSPL = 55, CPU_AmdSPPT = 55 };
                var value = JsonSerializer.SerializeToNode(new { valid = true, identity = "fixture", identityBefore = "fixture", identityAfter = "fixture", before = state, after = state,
                    observedStates = new[] { state, state }, firmware = new[] { pl1, 80, 165 }, snapshot = new { profileSha256 = Hash(Run(stage + "-profile.bin")), mainOptionSha256 = Hash(Run(stage + "-mainOption.bin")),
                        profileFile = stage + "-profile.bin", mainOptionFile = stage + "-mainOption.bin", name = "Mode1_Profile1", activated = true, pl1, pl2 = 80, pl4 = 165, amdSpl = 55, amdSppt = 55 } })!;
                observations[stage] = value;
                WriteStage(stage, value);
            }
            if (recoveryUnconfirmed)
            {
                var missing = observations["Baseline"]!["before"]!.DeepClone().AsObject();
                foreach (string field in missing.Select(pair => pair.Key).ToArray()) missing[field] = null;
                var invalid = JsonSerializer.SerializeToNode(new { valid = false, identity = "fixture", identityBefore = "fixture", identityAfter = (string?)null,
                    requestCorrelated = false, serviceFreshnessConfirmed = false, before = missing, after = missing,
                    observedStates = new[] { missing, missing }, firmware = Array.Empty<int>(), snapshot = (object?)null,
                    timings = Array.Empty<object>() })!;
                observations["BeforeRestore"] = invalid;
                WriteStage("BeforeRestore", invalid);
            }
            WriteStage("BeforeApply", JsonSerializer.SerializeToNode(new { PL1 = "75" })!);
            if (!recoveryUnconfirmed) WriteStage("BeforeRestoreRequest", JsonSerializer.SerializeToNode(new { PL1 = "80" })!);
            WriteStage("Protocol", new JsonArray());
            Result = JsonSerializer.SerializeToNode(new { inputKind = "field_diagnostic", status = "diagnostic_completed", recovery = "observed_original", applyAttempted = true, restoreAttempted = true,
                evidenceComplete = true, closed = true, hardwareVerified = false, recoveryConfirmed = false, FormalEligible = false, ConcurrencyVerified = false, requestCorrelated = false, serviceFreshnessConfirmed = false,
                fullServiceMemoryRecovery = "unconfirmed", errors = Array.Empty<string>() })!;
            Result["observations"] = observations;
            if (recoveryUnconfirmed)
            {
                Result["status"] = "failed";
                Result["recovery"] = "unconfirmed";
                Result["restoreAttempted"] = false;
                Result["errors"] = new JsonArray("worker:observation_failed", "invalid:BeforeRestore");
            }
            if (cpu && started)
            {
                Request = JsonSerializer.SerializeToNode(new { schemaVersion = 1, runId = Id, captureId = Capture, parentPid = 123, packageSha256 = Hash(PackagePath),
                    appliedPath = Path.GetRelativePath(Root, Run("000003-Applied.json")), appliedSha256 = Hash(Run("000003-Applied.json")), inputKind = "field_diagnostic" });
                WriteRequest();
                Manifest = Path.Combine(Root, ".tools", "blender", "results", $"blender-cpu-stage-{Capture:N}", "blender-open-data-manifest.json");
                Write(Manifest, new { schemaVersion = 1, captureTrace = new { captureId = Capture,
                    stageContext = new { runId = Id, controlVerified = false, settingsEvidence = (object?)null, diagnosticSource = new { kind = "gcu_service_diagnostic", runId = Id,
                        evidenceRelativePath = Request!["appliedPath"]!.GetValue<string>(), evidenceSha256 = Request["appliedSha256"]!.GetValue<string>() } },
                    cleanup = new { captureReturned = true, nativeLibraryLoadAttempted = false, nativeLibraryReleased = false, temperatureOpenAttempted = false,
                        emiOpenAttempted = false, emiClosed = false, countersOpenAttempted = false }, temperatureOpen = (object?)null, temperatureClose = (object?)null,
                    emiCloseError = (string?)null, preparation = Array.Empty<object>(), suites = Array.Empty<object>() } });
                Worker = JsonSerializer.SerializeToNode(new { schemaVersion = 1, runId = Id, captureId = Capture, requestSha256 = Hash(Run("cpu-request.json")), measurementCompleted = !recoveryUnconfirmed,
                    packageSha256 = Hash(PackagePath), inputKind = "field_diagnostic", cancelled = recoveryUnconfirmed, cleanupConfirmed = true, cleanupErrors = Array.Empty<string>(), errors = Array.Empty<string>(),
                    manifestPath = Path.GetRelativePath(Root, Manifest), manifestSha256 = Hash(Manifest) });
                Write(Run("cpu-worker-started.once"), new { schemaVersion = 1, runId = Id, captureId = Capture, requestSha256 = Hash(Run("cpu-request.json")) });
                Result["work"] = JsonSerializer.SerializeToNode(new { started = true, settled = true, cleanupConfirmed = true, measurementCompleted = !recoveryUnconfirmed, cancelled = recoveryUnconfirmed, errors = Array.Empty<string>(), workerResult = (object?)null });
                WriteWorker();
            }
            else if (cpu) Result["status"] = "failed";
            SaveCompletion();
        }
        internal void WriteCompleteManifest(Action<JsonNode>? edit = null)
        {
            var originalTrace = Read(Manifest!)["captureTrace"]!;
            var manifest = CpuStageManifestReaderTests.CompleteManifest();
            var trace = manifest["captureTrace"]!;
            trace["captureId"] = Capture;
            var stage = trace["stageContext"]!;
            stage["runId"] = Id;
            stage["diagnosticSource"]!["runId"] = Id;
            stage["diagnosticSource"]!["evidenceRelativePath"] = Request!["appliedPath"]!.DeepClone();
            stage["diagnosticSource"]!["evidenceSha256"] = Request["appliedSha256"]!.DeepClone();
            foreach (string field in new[] { "cleanup", "temperatureOpen", "temperatureClose", "emiCloseError", "preparation" })
                trace[field] = originalTrace[field]?.DeepClone();
            foreach (var suite in trace["suites"]!.AsArray())
            {
                suite!["workerJoined"] = true;
                suite["renderPipeStartAttempted"] = true;
                suite["renderPipeClosed"] = true;
                suite["cleanup"] = JsonSerializer.SerializeToNode(new { startAttempted = true, startReturned = true,
                    completionObserved = true, terminationAttempted = false, terminationSucceeded = false, sessionDisposed = true });
                foreach (var scene in suite["scenes"]!.AsArray())
                {
                    scene!["scoreTiming"]!["call"]!["runId"] = Id;
                    scene["scoreTiming"]!["call"]!["captureId"] = Capture;
                }
                foreach (var window in suite["renderWindows"]!.AsArray())
                {
                    window!["call"]!["runId"] = Id;
                    window["call"]!["captureId"] = Capture;
                    foreach (string side in new[] { "start", "end" })
                    {
                        window[side]!["counters"]!["call"]!["runId"] = Id;
                        window[side]!["counters"]!["call"]!["captureId"] = Capture;
                    }
                }
            }
            edit?.Invoke(manifest);
            Write(Manifest!, manifest);
            Worker!["manifestSha256"] = Hash(Manifest!);
            WriteWorker();
            SaveCompletion();
        }
        internal void WriteRequest() => Write(Run("cpu-request.json"), Request!);
        internal void WriteWorker()
        {
            Write(Run("cpu-worker-result.json"), Worker!);
            Result["work"]!["workerResult"] = JsonSerializer.SerializeToNode(new { path = Path.GetRelativePath(Root, Run("cpu-worker-result.json")), sha256 = Hash(Run("cpu-worker-result.json")) });
        }
        internal void WriteStage(string stage, JsonNode value)
        {
            int n = stage switch { "Baseline" => 1, "BeforeApply" => 2, "Applied" => 3, "BeforeRestore" => 4, "BeforeRestoreRequest" => 5, "Restored" => 6, "Protocol" => 7, _ => 8 };
            if (_recoveryUnconfirmed && stage is "Protocol" or "Finished") n -= 2;
            Write(Run($"{n:D6}-{stage}.json"), new { runId = Id, stage, recordedAtUtc = DateTimeOffset.UtcNow, monotonicTick = n, value });
        }
        internal void SaveCompletion()
        {
            WriteStage("Finished", Result);
            Write(Run("completion.json"), Read(Run(_recoveryUnconfirmed ? "000006-Finished.json" : "000008-Finished.json")));
            Write(Path.Combine(PackageDirectory, "launch-completion.json"), new { packageId = Id, status = Result["status"]!.GetValue<string>(), runPath = DirectoryPath });
            if (_version != 2) return;
            var files = Directory.GetFiles(DirectoryPath).Where(p => Path.GetFileName(p) != "cpu-diagnostic.json" && (Path.GetExtension(p) is ".json" or ".bin" || Path.GetFileName(p) == "started.once"))
                .Select(p => new { path = Path.GetRelativePath(Root, p), sha256 = Hash(p) }).ToArray();
            Write(Run("cpu-diagnostic.json"), new { schemaVersion = 1, kind = "gcu_cpu_diagnostic", runId = Id, captureId = Request?["captureId"]?.GetValue<string>(), inputKind = Result["inputKind"]!.GetValue<string>(),
                packageSha256 = Hash(PackagePath), status = Result["status"]!.GetValue<string>(), recovery = Result["recovery"]!.GetValue<string>(), closed = Result["closed"]!.GetValue<bool>(), evidenceComplete = Result["evidenceComplete"]!.GetValue<bool>(),
                measurementCompleted = Result["work"]?["measurementCompleted"]?.GetValue<bool>() ?? false, cleanupConfirmed = Result["work"]?["cleanupConfirmed"]?.GetValue<bool>() ?? false, formalEligible = false, files });
        }
    }
}
