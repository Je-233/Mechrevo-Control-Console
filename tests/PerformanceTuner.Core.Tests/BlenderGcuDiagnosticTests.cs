using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderGcuDiagnosticTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuCpuUsesGaming75WithoutWindow), GcuCpuUsesGaming75WithoutWindow),
        (nameof(GcuCpuRejectsRequestMismatch), GcuCpuRejectsRequestMismatch),
        (nameof(GcuCpuCancellationWaitsForCleanup), GcuCpuCancellationWaitsForCleanup),
        (nameof(GcuCpuCleanupDistinguishesNotOpenedAndUnknown), GcuCpuCleanupDistinguishesNotOpenedAndUnknown),
        (nameof(GcuCpuSourceDoesNotVerifyLegacyControl), GcuCpuSourceDoesNotVerifyLegacyControl),
        (nameof(GcuCpuManifestReaderBindsIdentityAndCompletion), GcuCpuManifestReaderBindsIdentityAndCompletion),
        (nameof(GcuCpuManifestCommandRejectsBadArgumentsWithoutCapture), GcuCpuManifestCommandRejectsBadArgumentsWithoutCapture)
    ];

    private static void GcuCpuUsesGaming75WithoutWindow()
    {
        var fixture = new RequestFixture();
        string calibration = Path.Combine(fixture.Root, ".tools/main-measurement-2026-11-20/cpu-calibration");
        Directory.CreateDirectory(calibration);
        BlenderOpenDataCaptureTrace? seen = null;
        var source = new GcuDiagnosticSource("gcu_service_diagnostic", fixture.Request.RunId,
            fixture.Request.AppliedPath, fixture.Request.AppliedSha256);
        int calls = 0;
        int exit = BlenderOpenDataCaptureEntry.RunGcuGaming75Diagnostic(fixture.Request.RunId,
            fixture.Request.CaptureId, source, (trace, manifest) =>
            {
                seen = trace;
                TestAssert.True(manifest is not null && File.Exists(manifest));
            }, CancellationToken.None, calibration, async (trace, root, directory, token, mode) =>
            {
                calls++;
                TestAssert.Equal(BlenderCaptureMode.Gaming75, mode);
                TestAssert.Equal(BlenderOpenDataCapture.Gaming75ThermalPolicy, trace.ThermalPolicy);
                TestAssert.Equal(fixture.Request.RunId, trace.StageContext!.RunId);
                TestAssert.Equal(fixture.Request.CaptureId, trace.CaptureId);
                TestAssert.True(trace.StageContext.SettingsEvidence is null && trace.StageContext.ScoreClock);
                TestAssert.Equal("blender-cpu-5.2.0-three-scenes-4w3s-score-clock-v1", trace.StageContext.WorkloadId);
                TestAssert.Equal(source, trace.StageContext.DiagnosticSource);
                await SyntheticCapture(trace, root, directory, token, mode);
            });
        TestAssert.Equal(1, calls);
        TestAssert.Equal(1, exit);
        TestAssert.True(seen?.Cleanup is { CaptureReturned: true });
        TestAssert.True(!seen!.StageContext!.ControlVerified && !seen.StageContext.FormalEligible);
        TestAssert.Equal(4, seen.Suites.Count(s => s.Phase == "warmup"));
        TestAssert.Equal(3, seen.Suites.Count(s => s.Phase == "scoring"));
        TestAssert.True(seen.Suites.All(s => s.Scenes.Select(scene => scene.Scene).SequenceEqual(new[] { "monster", "junkshop", "classroom" })));
        TestAssert.Equal(0, BlenderGcuDiagnostic.CleanupErrors(seen).Count);
        string manifestPath = Path.Combine(fixture.Root, ".tools/blender/results", $"blender-cpu-stage-{fixture.Request.CaptureId:N}", BlenderOpenDataCaptureLog.ManifestFileName);
        using var saved = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        string report = BlenderCpuStageReport.Format(saved.RootElement, manifestPath, Hash(manifestPath));
        TestAssert.True(report.Contains("gcu_service_diagnostic") && report.Contains("清理确认：已确认") && report.Contains("ControlVerified=false"));
    }

    private static void GcuCpuRejectsRequestMismatch()
    {
        foreach (string problem in new[] { "hash", "run", "capture", "schema", "parent", "package", "appliedHash",
            "appliedRun", "appliedStage", "outside", "rootedApplied", "kind", "duplicate", "case", "result", "captureExists", "filename" })
        {
            var f = new RequestFixture();
            var request = JsonSerializer.SerializeToNode(f.Request, BlenderGcuDiagnostic.JsonOptions)!.AsObject();
            if (problem == "run") request["runId"] = Guid.NewGuid();
            if (problem == "capture") request["captureId"] = f.Request.RunId;
            if (problem == "schema") request["schemaVersion"] = 2;
            if (problem == "parent") request["parentPid"] = 0;
            if (problem == "package") request["packageSha256"] = "wrong";
            if (problem == "appliedHash") request["appliedSha256"] = new string('0', 64);
            if (problem is "appliedRun" or "appliedStage")
            {
                File.WriteAllText(f.Applied, JsonSerializer.Serialize(new { runId = problem == "appliedRun" ? Guid.NewGuid() : f.Request.RunId,
                    stage = problem == "appliedStage" ? "Baseline" : "Applied" }));
                request["appliedSha256"] = Hash(f.Applied);
            }
            if (problem == "outside") request["appliedPath"] = "../elsewhere.json";
            if (problem == "rootedApplied") request["appliedPath"] = f.Applied;
            if (problem == "kind") request["inputKind"] = "field";
            if (problem == "case") { request["RunId"] = request["runId"]!.DeepClone(); request.Remove("runId"); }
            File.WriteAllText(f.Path, request.ToJsonString());
            if (problem == "duplicate") File.AppendAllText(f.Path, "{}");
            if (problem == "result") File.WriteAllText(f.Result, "keep-result");
            if (problem == "captureExists") Directory.CreateDirectory(System.IO.Path.Combine(f.Root, ".tools/blender/results", $"blender-cpu-stage-{f.Request.CaptureId:N}"));
            string path = f.Path;
            if (problem == "filename") { path += ".wrong"; File.Copy(f.Path, path); }
            int calls = 0, watches = 0;
            int? exit = BlenderGcuDiagnostic.RunCommandAsync([BlenderGcuDiagnostic.CaptureFlag, path,
                problem == "hash" ? new string('0', 64) : Hash(path)], f.Root,
                (_, _) => { calls++; return Task.FromResult(new GcuCpuCapture(0, Clean(), null)); },
                (_, _, _) => { watches++; return new Watch(); }).GetAwaiter().GetResult();
            TestAssert.Equal(1, exit);
            TestAssert.Equal(0, calls);
            TestAssert.Equal(0, watches);
            if (problem == "result") TestAssert.Equal("keep-result", File.ReadAllText(f.Result));
            else TestAssert.True(!File.Exists(f.Result));
        }
    }

    private static void GcuCpuCancellationWaitsForCleanup() => CancellationAsync().GetAwaiter().GetResult();

    private static async Task CancellationAsync()
    {
        foreach (string signal in new[] { "stop", "parent" })
        {
            var f = new RequestFixture();
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var draining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Action? cancel = null;
            var watch = new Watch();
            Task<int?> task = BlenderGcuDiagnostic.RunCommandAsync([BlenderGcuDiagnostic.CaptureFlag, f.Path, Hash(f.Path)], f.Root,
                async (_, token) =>
                {
                    entered.SetResult();
                    try { await Task.Delay(Timeout.Infinite, token); }
                    catch (OperationCanceledException) { draining.SetResult(); }
                    await release.Task;
                    return new(1, withCancelled(), null);
                }, (pid, name, onStop) =>
                {
                    TestAssert.Equal(42, pid);
                    TestAssert.Equal($"Local\\PerformanceTuner.GcuCpu.Stop.{f.Request.RunId:N}", name);
                    cancel = onStop;
                    return watch;
                });
            TestAssert.True(await Task.WhenAny(task, entered.Task) == entered.Task);
            await entered.Task;
            // Both parent-exit and event watchers feed this same cancellation callback.
            _ = signal;
            cancel!();
            await draining.Task;
            TestAssert.True(!task.IsCompleted && !File.Exists(f.Result));
            release.SetResult();
            TestAssert.Equal(1, await task);
            TestAssert.True(watch.Disposed);
            using var saved = JsonDocument.Parse(File.ReadAllBytes(f.Result));
            var value = saved.RootElement;
            TestAssert.True(value.GetProperty("cancelled").GetBoolean() && value.GetProperty("cleanupConfirmed").GetBoolean());
            TestAssert.Equal(Hash(f.Path), value.GetProperty("requestSha256").GetString());
            TestAssert.Equal(JsonValueKind.Null, value.GetProperty("manifestPath").ValueKind);
            TestAssert.Equal(0, value.GetProperty("cleanupErrors").GetArrayLength());
        }
        static BlenderOpenDataCaptureTrace withCancelled() { var trace = Clean(); trace.Cancelled = true; return trace; }
    }

    private static void GcuCpuCleanupDistinguishesNotOpenedAndUnknown()
    {
        TestAssert.True(BlenderGcuDiagnostic.CleanupErrors(new()).Count > 0);
        TestAssert.Equal(0, BlenderGcuDiagnostic.CleanupErrors(Clean()).Count);
        foreach (Action<BlenderOpenDataCaptureTrace> corrupt in new Action<BlenderOpenDataCaptureTrace>[]
        {
            trace => trace.Cleanup!.CaptureReturned = false,
            trace => trace.Cleanup!.NativeLibraryLoadAttempted = true,
            trace => trace.Cleanup!.TemperatureOpenAttempted = true,
            trace => trace.Cleanup!.EmiOpenAttempted = true,
            trace => trace.Cleanup!.CountersOpenAttempted = true,
            trace => trace.Suites.Add(new() { Cleanup = new() { StartAttempted = true }, WorkerJoined = true }),
            trace => trace.Suites.Add(new() { Cleanup = new() { StartAttempted = true, StartReturned = true, SessionDisposed = true }, WorkerJoined = true, ActiveProcessCount = 0 }),
            trace => trace.Suites.Add(new() { Cleanup = new(), WorkerJoined = false }),
            trace => trace.Suites.Add(new() { Cleanup = new(), WorkerJoined = true, RenderPipeStartAttempted = true })
        })
        {
            var trace = Clean(); corrupt(trace);
            TestAssert.True(BlenderGcuDiagnostic.CleanupErrors(trace).Count > 0);
        }
        var closed = Clean();
        closed.Cleanup!.TemperatureOpenAttempted = true;
        closed.TemperatureClose = new(true, false, null);
        closed.Cleanup.EmiOpenAttempted = true;
        closed.Cleanup.EmiClosed = true;
        closed.Suites.Add(new() { WorkerJoined = true, ActiveProcessCount = 0,
            Cleanup = new() { StartAttempted = true, StartReturned = true, CompletionObserved = true, SessionDisposed = true } });
        TestAssert.Equal(0, BlenderGcuDiagnostic.CleanupErrors(closed).Count);
        closed.Suites[0].Cleanup!.TerminationAttempted = true;
        TestAssert.True(BlenderGcuDiagnostic.CleanupErrors(closed).Count > 0);
        closed.Suites[0].Cleanup!.TerminationSucceeded = true;
        TestAssert.Equal(0, BlenderGcuDiagnostic.CleanupErrors(closed).Count);
        closed.EmiCloseError = "close failed";
        TestAssert.True(BlenderGcuDiagnostic.CleanupErrors(closed).Count > 0);
    }

    private static void GcuCpuSourceDoesNotVerifyLegacyControl()
    {
        var source = new GcuDiagnosticSource("gcu_service_diagnostic", Guid.NewGuid(), "applied.json", new string('a', 64));
        var stage = new BlenderCpuStageContext(source.RunId, OperatingMode.Gaming, 75, BlenderCpuStagePhase.Scan, 1)
        {
            DiagnosticSource = source,
            SettingsEvidence = new(new("before", DateTimeOffset.UnixEpoch, new("test-window", new(80,80,165)), new(80,80,165)),
                new("applied", DateTimeOffset.UnixEpoch.AddSeconds(1), new("test-window", new(75,80,165)), new(75,80,165)))
        };
        TestAssert.True(stage.SettingsEvidence.Verified);
        TestAssert.True(!stage.ControlVerified && !stage.FormalEligible && stage.ActualAverageClockMHz is null);
    }

    private static void GcuCpuManifestReaderBindsIdentityAndCompletion()
    {
        var f = new RequestFixture();
        string path = Path.Combine(f.Root, "manifest.json");
        var context = new BlenderCpuStageContext(f.Request.RunId, OperatingMode.Gaming, 75, BlenderCpuStagePhase.Scan, 1)
        {
            ScoreClock = true,
            DiagnosticSource = new("gcu_service_diagnostic", f.Request.RunId, f.Request.AppliedPath, f.Request.AppliedSha256)
        };
        var options = new JsonSerializerOptions(BlenderGcuDiagnostic.JsonOptions)
        { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };
        var range = new BlenderScoreRange(1, 1, 1, 0);
        var complete = JsonSerializer.SerializeToNode(new
        {
            schemaVersion = 1,
            captureTrace = new
            {
                captureId = f.Request.CaptureId, stageContext = context, confirmedProfile = context.ProfileLabel,
                status = "capture_completed", cancelled = false, errors = Array.Empty<string>(),
                cleanup = new BlenderCaptureCleanup { CaptureReturned = true }, temperatureOpen = (object?)null,
                temperatureClose = (object?)null, emiCloseError = (string?)null, preparation = Array.Empty<object>(),
                suites = Enumerable.Range(0, 7).Select(i => new
                {
                    phase = i < 4 ? "warmup" : "scoring", index = i < 4 ? i + 1 : i - 3,
                    confirmedProfile = context.ProfileLabel, status = "complete", exitCode = 0, activeProcessCount = 0,
                    error = (string?)null, totalSamplesPerMinute = 3, averagePackagePowerW = 50,
                    workerJoined = true, renderPipeStartAttempted = false, renderPipeClosed = false,
                    cleanup = new BlenderProcessCleanup { StartAttempted = true, StartReturned = true, CompletionObserved = true, SessionDisposed = true },
                    scenes = new[] { "monster", "junkshop", "classroom" }.Select(scene => new
                    { scene, deviceType = "CPU", blenderVersion = "5.2.0", samplesPerMinute = 1 })
                }),
                summary = new BlenderOpenDataCaptureSummary(new[] { "monster", "junkshop", "classroom" }.ToDictionary(s => s, _ => range), new(3,3,3,0))
            }
        }, options)!;
        File.WriteAllText(Path.Combine(f.Root, "manifest-complete.json"), complete.ToJsonString(options));
        Console.WriteLine("Complete manifest fixture: " + Path.Combine(f.Root, "manifest-complete.json"));
        foreach (string problem in new[] { "none", "empty", "missing", "partial", "scene", "summary", "cancelled", "error", "hash",
            "run", "capture", "source", "sourceRun", "applied", "appliedHash" })
        {
            var data = complete.DeepClone();
            var trace = data["captureTrace"]!;
            var stage = trace["stageContext"]!;
            if (problem == "empty") data = new JsonObject();
            if (problem == "missing") trace.AsObject().Remove("suites");
            if (problem == "partial") trace["suites"]!.AsArray().RemoveAt(6);
            if (problem == "scene") trace["suites"]![6]!["scenes"]!.AsArray().RemoveAt(2);
            if (problem == "summary") trace["summary"] = null;
            if (problem == "cancelled") trace["cancelled"] = true;
            if (problem == "error") trace["errors"]!.AsArray().Add("synthetic_failure");
            if (problem == "run") stage["runId"] = Guid.NewGuid();
            if (problem == "capture") trace["captureId"] = Guid.NewGuid();
            if (problem == "source") stage["diagnosticSource"]!["kind"] = "official_window";
            if (problem == "sourceRun") stage["diagnosticSource"]!["runId"] = Guid.NewGuid();
            if (problem == "applied") stage["diagnosticSource"]!["evidenceRelativePath"] = "another.json";
            if (problem == "appliedHash") stage["diagnosticSource"]!["evidenceSha256"] = new string('B',64);
            File.WriteAllText(path, data.ToJsonString());
            using var output = new StringWriter();
            int? exit = InvokeManifestCommand(["--validate-gcu-cpu-manifest", path, problem == "hash" ? new string('0',64) : Hash(path),
                f.Request.RunId.ToString("D"), f.Request.CaptureId.ToString("D"), f.Request.AppliedPath, f.Request.AppliedSha256], f.Root, output);
            TestAssert.Equal(problem == "none" ? 0 : 1, exit);
            using var result = JsonDocument.Parse(output.ToString());
            TestAssert.Equal(problem == "none", result.RootElement.GetProperty("measurementCompleted").GetBoolean());
            if (problem is "run" or "capture" or "source" or "sourceRun" or "applied" or "appliedHash")
                TestAssert.Equal(JsonValueKind.False, result.RootElement.GetProperty("identityMatched").ValueKind);
            if (problem is "empty" or "hash")
                TestAssert.Equal(JsonValueKind.Null, result.RootElement.GetProperty("identityMatched").ValueKind);
            if (problem is "none" or "partial" or "scene" or "summary" or "cancelled" or "error" or "missing")
                TestAssert.Equal(JsonValueKind.True, result.RootElement.GetProperty("identityMatched").ValueKind);
        }
        TestAssert.True(!File.Exists(f.Result));
    }

    private static void GcuCpuManifestCommandRejectsBadArgumentsWithoutCapture()
    {
        var f = new RequestFixture();
        foreach (string[] args in new string[][]
        {
            ["--validate-gcu-cpu-manifest"], ["--validate-gcu-cpu-manifest=wrong"],
            ["--validate-gcu-cpu-manifest", BlenderGcuDiagnostic.CaptureFlag],
            ["--validate-gcu-cpu-manifest", f.Applied, Hash(f.Applied), "bad-guid", f.Request.CaptureId.ToString("D"), f.Request.AppliedPath, f.Request.AppliedSha256]
        })
        {
            using var output = new StringWriter();
            TestAssert.Equal(2, InvokeManifestCommand(args, f.Root, output));
        }
        using var ignored = new StringWriter();
        TestAssert.True(InvokeManifestCommand([], f.Root, ignored) is null);
        TestAssert.True(!File.Exists(f.Result) && !File.Exists(Path.Combine(Path.GetDirectoryName(f.Path)!, "cpu-worker-started.once")));
    }

    private static int? InvokeManifestCommand(string[] args, string workspace, TextWriter output)
    {
        var method = typeof(BlenderGcuDiagnostic).GetMethod("RunManifestCommand", BindingFlags.Static | BindingFlags.NonPublic);
        if (method is null) throw new InvalidOperationException("Missing read-only manifest validation command.");
        return (int?)method!.Invoke(null, [args, workspace, output]);
    }

    private static BlenderOpenDataCaptureTrace Clean() => new() { Cleanup = new() { CaptureReturned = true } };
    private static async Task SyntheticCapture(BlenderOpenDataCaptureTrace trace, string root, string directory,
        CancellationToken token, BlenderCaptureMode mode)
    {
        // Reuse the existing private offline fixture without expanding this task's write scope or copying its fake devices.
        Type type = typeof(BlenderOpenDataCaptureTests).GetNestedType("TestRun", BindingFlags.NonPublic)!;
        object run = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [null, root, false], null)!;
        type.GetProperty("Gaming75")!.SetValue(run, mode == BlenderCaptureMode.Gaming75);
        type.GetProperty("ResultDirectory")!.SetValue(run, directory);
        type.GetProperty("ConfirmedProfile")!.SetValue(run, trace.ConfirmedProfile);
        await (Task<BlenderOpenDataCaptureTrace>)type.GetMethod("ExecuteAsync")!.Invoke(run, [token, false, false, trace, null])!;
    }
    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    private sealed class Watch : IDisposable { public bool Disposed; public void Dispose() => Disposed = true; }
    private sealed class RequestFixture
    {
        public string Root { get; } = TestData.WorkspacePath(System.IO.Path.Combine(".test-data", "gci", Guid.NewGuid().ToString("N")));
        public GcuCpuRequest Request { get; }
        public string Path { get; }
        public string Applied { get; }
        public string Result => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!, "cpu-worker-result.json");
        public RequestFixture()
        {
            Guid run = Guid.NewGuid();
            string directory = System.IO.Path.Combine(Root, ".tools/gcu-pl1-control/results", run.ToString("N"));
            Directory.CreateDirectory(directory);
            Path = System.IO.Path.Combine(directory, "cpu-request.json");
            Applied = System.IO.Path.Combine(directory, "0004-Applied.json");
            File.WriteAllText(Applied, JsonSerializer.Serialize(new { runId = run, stage = "Applied", value = new { valid = true } }));
            Request = new(1, run, Guid.NewGuid(), 42, new string('a', 64),
                System.IO.Path.GetRelativePath(Root, Applied), Hash(Applied), "offline_simulation");
            File.WriteAllText(Path, JsonSerializer.Serialize(Request, BlenderGcuDiagnostic.JsonOptions));
        }
    }
}
