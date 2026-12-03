using System.Text.Json;
using System.Text;
using System.Text.Json.Nodes;
using System.IO.Pipes;
using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderRenderTelemetryTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(RenderMarkersRequireMatchingIdentityAndRealBounds), RenderMarkersRequireMatchingIdentityAndRealBounds),
        ("RenderWindowKeepsCallAndSampleBoundsDistinct", () => Window(false).GetAwaiter().GetResult()),
        (nameof(RenderWindowRejectsFailureOrMissingCoverage), RenderWindowRejectsFailureOrMissingCoverage),
        (nameof(RenderMarkerReadRejectsMissingAndOversizedMessages), RenderMarkerReadRejectsMissingAndOversizedMessages),
        (nameof(RenderReportReadsSavedTelemetryWithoutInventingFrequency), RenderReportReadsSavedTelemetryWithoutInventingFrequency),
        (nameof(RenderPipePairsThreeCallsWithItsSession), () => RenderPipePairsThreeCallsWithItsSession().GetAwaiter().GetResult()),
        (nameof(RenderPipeRejectsUncontainedClientAndStopsPendingWait), () => RenderPipeRejectsUncontainedClientAndStopsPendingWait().GetAwaiter().GetResult()),
        (nameof(RenderAssetsMatchPinnedManifest), RenderAssetsMatchPinnedManifest),
        (nameof(RenderAssetsRejectExternalRootBeforeOpeningManifest), RenderAssetsRejectExternalRootBeforeOpeningManifest),
        (nameof(RenderPipeKeepsEndAckUntilClientCloses), () => RenderPipeKeepsEndAckUntilClientCloses().GetAwaiter().GetResult())
    ];

    private static void RenderMarkersRequireMatchingIdentityAndRealBounds()
    {
        string scene = Path.Combine(JsonStore.AllowedWorkspaceRoot, "scene.blend");
        string Json(string kind = "end", int pid = 17, long frequency = 1000, long start = 100, long end = 800,
            string? path = null) => JsonSerializer.Serialize(new { kind, pid, frequency, scenePath = path ?? scene,
                startedTimestamp = start, endedTimestamp = end, succeeded = true });
        var marker = BlenderRenderProtocol.Parse(Json(), "end", 17, 1000, [scene]);
        TestAssert.Equal(100L, marker.StartedTimestamp!.Value);
        TestAssert.Equal(800L, marker.EndedTimestamp!.Value);
        foreach (string invalid in new[] { Json(pid: 18), Json(frequency: 999), Json(start: 0), Json(end: 100),
            Json(path: Path.Combine(JsonStore.AllowedWorkspaceRoot, "other.blend")), Json(kind: "begin"), "{}" })
        {
            bool rejected = false;
            try { BlenderRenderProtocol.Parse(invalid, "end", 17, 1000, [scene]); }
            catch (Exception error) when (error is InvalidDataException or KeyNotFoundException) { rejected = true; }
            TestAssert.True(rejected);
        }
    }

    private static async Task Window(bool reject, string problem = "")
    {
        string scene = Path.Combine(JsonStore.AllowedWorkspaceRoot, "scene.blend");
        var window = new BlenderRenderWindow { SceneCacheKey = "key", ScenePath = scene, ProcessId = 17,
            TimestampFrequency = 1000, BeginReceivedTimestamp = 10 };
        var end = new { kind = "end", pid = 17, scenePath = scene, frequency = 1000,
            startedTimestamp = problem == "coverage" ? 25 : 50, endedTimestamp = 1050, succeeded = problem != "render" };
        using var stream = new DuplexStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(end) + "\n"));
        var before = new BlenderRenderSample(new EmiCpuEnergyReading(100, 100, 30, 40), null, Counters(11, 29));
        var after = new BlenderRenderSample(new EmiCpuEnergyReading(5000000100, 10000100, 1110, 1120),
            problem == "energy" ? "short_read" : null, Counters(1130, 1150));
        bool rejected = false;
        try
        {
            await BlenderRenderPipe.CompleteWindowAsync(stream, window, new FixedTime(), start => start ? before : after, CancellationToken.None);
        }
        catch (InvalidDataException) { rejected = true; }
        TestAssert.Equal(reject, rejected);
        TestAssert.Equal(1050L, window.EndedTimestamp!.Value);
        TestAssert.Equal(1110L, window.End!.Energy!.Value.ReadStartedTimestamp);
        TestAssert.True(window.ActualAverageClockMHz is null);
        if (reject)
        {
            TestAssert.Equal("incomplete", window.Status);
            TestAssert.True(window.AveragePackagePowerW is null);
        }
        else
        {
            TestAssert.Equal("complete", window.Status);
            TestAssert.Equal(18d, window.AveragePackagePowerW!.Value);
            TestAssert.Equal("{\"ok\":true}\n{\"ok\":true}\n", Encoding.UTF8.GetString(stream.Output.ToArray()));
            using var saved = JsonDocument.Parse(JsonSerializer.Serialize(window));
            TestAssert.Equal("render-call-with-synchronization", saved.RootElement.GetProperty("Scope").GetString());
            TestAssert.Equal(30L, saved.RootElement.GetProperty("Start").GetProperty("Energy").GetProperty("ReadStartedTimestamp").GetInt64());
        }
    }

    private static void RenderWindowRejectsFailureOrMissingCoverage()
    {
        foreach (string problem in new[] { "coverage", "render", "energy" }) Window(true, problem).GetAwaiter().GetResult();
    }
    private static void RenderMarkerReadRejectsMissingAndOversizedMessages()
    {
        foreach (var bytes in new[] { Encoding.UTF8.GetBytes("{}"), Enumerable.Repeat((byte)'x', 4096).ToArray() })
        {
            using var stream = new MemoryStream(bytes);
            bool rejected = false;
            try { BlenderRenderPipe.ReadLineAsync(stream, CancellationToken.None).GetAwaiter().GetResult(); }
            catch (Exception error) when (error is IOException or InvalidDataException) { rejected = true; }
            TestAssert.True(rejected);
        }
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        using var empty = new MemoryStream();
        bool stopped = false;
        try { BlenderRenderPipe.ReadLineAsync(empty, cancelled.Token).GetAwaiter().GetResult(); }
        catch (OperationCanceledException) { stopped = true; }
        TestAssert.True(stopped);
    }
    private static BlenderRawCounterSnapshot Counters(long start, long end) => new(true, [], start, end, 1000,
        DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, []);
    private static void RenderReportReadsSavedTelemetryWithoutInventingFrequency()
    {
        string workspace = TestData.WorkspacePath(Path.Combine(".test-data", "blender-render", Guid.NewGuid().ToString("N")));
        var capture = BlenderOpenDataCaptureTests.CaptureStageFixture(workspace,
            ["--capture-blender-cpu-stage", "--run-id", Guid.NewGuid().ToString("D"), "--mode", "Office",
                "--cpu-power-w", "15", "--stage", "scan", "--measurement-index", "1"], Guid.NewGuid());
        TestAssert.Equal(0, capture.ExitCode);
        var manifest = JsonNode.Parse(File.ReadAllText(capture.Manifest))!;
        var trace = manifest["captureTrace"]!;
        trace["renderTelemetry"] = new JsonObject { ["scope"] = "render-call-with-synchronization",
            ["counters"] = new JsonObject { ["closeResult"] = new JsonObject { ["ok"] = true } } };
        var window = new BlenderRenderWindow { Scene = "monster", SceneCacheKey = "a", ScenePath = "synthetic",
            ProcessId = 17, TimestampFrequency = 1000, StartedTimestamp = 50, EndedTimestamp = 1050,
            RenderSucceeded = true, AveragePackagePowerW = 18, Status = "complete",
            Start = new(new EmiCpuEnergyReading(100, 100, 30, 40), null, Counters(10, 20)),
            End = new(new EmiCpuEnergyReading(5000000100, 10000100, 1110, 1120), null, Counters(1130, 1150)) };
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        trace["suites"]![0]!["renderWindows"] = new JsonArray(JsonSerializer.SerializeToNode(window, options));
        string input = Path.Combine(workspace, "render-fixture.json"), output = Path.Combine(workspace, "render-report.md");
        File.WriteAllText(input, manifest.ToJsonString());
        byte[] before = File.ReadAllBytes(input);
        TestAssert.Equal(0, BlenderCpuStageReport.Run([BlenderCpuStage.ReadFlag, "--manifest", input, "--output", output]));
        string report = File.ReadAllText(output);
        foreach (string expected in new[] { "整段渲染调用遥测", "包含通信与采样外延", "| warmup/1 | monster | 1 | 1 | 18 | 0/0 | 未知 | complete |",
            "句柄关闭：成功", "FormalEligible=false" }) TestAssert.True(report.Contains(expected, StringComparison.Ordinal));
        TestAssert.True(before.SequenceEqual(File.ReadAllBytes(input)));
        trace["suites"]![0]!["renderWindows"]![0]!["actualAverageClockMHz"] = 2700;
        File.WriteAllText(input, manifest.ToJsonString());
        TestAssert.Equal(1, BlenderCpuStageReport.Run([BlenderCpuStage.ReadFlag, "--manifest", input, "--output", Path.Combine(workspace, "bad.md")]));
    }
    private sealed class FixedTime : TimeProvider
    {
        public override long GetTimestamp() => 1100;
        public override long TimestampFrequency => 1000;
    }
    private static async Task RenderPipePairsThreeCallsWithItsSession()
    {
        var time = TimeProvider.System;
        string fixtures = TestData.WorkspacePath(Path.Combine(".test-data", "blender-render", Guid.NewGuid().ToString("N")));
        string sceneRoot = Path.Combine(fixtures, ".tools", "q", "blender-benchmark-launcher", "scenes");
        var scenes = new[] { "monster", "junkshop", "classroom" }.Select(name => new BlenderSceneIdentity(name,
            Path.Combine(sceneRoot, name, "s", "main.blend"), [])).ToArray();
        var windows = new List<BlenderRenderWindow>();
        Guid run = Guid.NewGuid(), capture = Guid.NewGuid();
        using var pipe = new BlenderRenderPipe(scenes, windows, time, start =>
        {
            long before = time.GetTimestamp();
            long after = time.GetTimestamp();
            var counters = new BlenderRawCounterSnapshot(true, [], before, after, time.TimestampFrequency,
                time.GetUtcNow(), time.GetUtcNow(), []);
            if (start) return new(new(100, 100, after, after), null, counters);
            return new(new(200, 200, before, before), null, counters);
        }, CancellationToken.None, (run, capture, "scoring", 2), scenes.ToDictionary(s => s.CacheKey, s => "mapped-" + s.CacheKey));
        pipe.Attach(new PipeSession(true));
        foreach (var scene in scenes)
        {
            using var client = new NamedPipeClientStream(".", pipe.Name, PipeDirection.InOut, PipeOptions.Asynchronous);
            await client.ConnectAsync(5000);
            await SendAsync(client, new { kind = "begin", pid = Environment.ProcessId, scenePath = scene.EntryPoint, frequency = time.TimestampFrequency });
            TestAssert.Equal("{\"ok\":true}", await BlenderRenderPipe.ReadLineAsync(client, CancellationToken.None));
            long start = time.GetTimestamp();
            await SendAsync(client, new { kind = "end", pid = Environment.ProcessId, scenePath = scene.EntryPoint, frequency = time.TimestampFrequency,
                startedTimestamp = start, endedTimestamp = start + 1, succeeded = true });
            TestAssert.Equal("{\"ok\":true}", await BlenderRenderPipe.ReadLineAsync(client, CancellationToken.None));
        }
        await pipe.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        TestAssert.Equal(3, windows.Count);
        TestAssert.True(windows.All(window => window.Status == "complete" && window.ProcessId == Environment.ProcessId));
        TestAssert.True(windows.Select(window => window.SceneCacheKey).SequenceEqual(scenes.Select(scene => scene.CacheKey)));
        TestAssert.True(windows.Select(window => window.ScenePath).SequenceEqual(scenes.Select(scene => scene.EntryPoint)));
        foreach (var window in windows)
        {
            TestAssert.Equal("mapped-" + window.SceneCacheKey, window.Scene);
            var id = new BlenderScoreCall(run, capture, "scoring", 2, pipe.Name, window.SceneCacheKey, Environment.ProcessId);
            TestAssert.Equal(id, window.Call);
            TestAssert.Equal(id, window.Start!.Counters.Call);
            TestAssert.Equal(id, window.End!.Counters.Call);
        }
    }
    private static void RenderAssetsMatchPinnedManifest()
    {
        var assets = BlenderRenderAssets.Load(JsonStore.AllowedWorkspaceRoot);
        TestAssert.Equal("3.3.0+b52.offline1", assets.Launcher.Version);
        string cache = TestData.WorkspacePath(Path.Combine(".tools", "blender"));
        TestAssert.Equal(Path.Combine("local-launcher-offline-v1", "benchmark-launcher-cli.exe"), Path.GetRelativePath(cache, assets.Launcher.LauncherPath));
        TestAssert.Equal(Path.Combine("rt1", "main.py"), Path.GetRelativePath(cache, assets.Script.EntryPoint));
        TestAssert.True(assets.Script.Files.Count > 0);
        TestAssert.True(assets.Script.Files.Any(file => Path.GetFileName(file.Path) == "render_telemetry.py"));
        TestAssert.True(assets.Script.Files.Any(file => Path.GetFileName(file.Path) == "metadata.json"));
    }
    private static void RenderAssetsRejectExternalRootBeforeOpeningManifest()
    {
        string outside = Path.Combine(TestData.WorkspacePath("."), "..", "unused-render-" + Guid.NewGuid().ToString("N"));
        try { BlenderRenderAssets.Load(outside); }
        catch (IOException error) when (error.Message.Contains("escapes", StringComparison.Ordinal)) { return; }
        throw new InvalidOperationException("Expected rejection before opening an external asset manifest.");
    }
    private static async Task RenderPipeRejectsUncontainedClientAndStopsPendingWait()
    {
        var scene = new BlenderSceneIdentity("key", Path.Combine(JsonStore.AllowedWorkspaceRoot, "scene.blend"), []);
        using (var pipe = new BlenderRenderPipe([scene], [], TimeProvider.System, _ => throw new InvalidOperationException("Must not sample"), CancellationToken.None))
        {
            pipe.Attach(new PipeSession(false));
            using var client = new NamedPipeClientStream(".", pipe.Name, PipeDirection.InOut, PipeOptions.Asynchronous);
            await client.ConnectAsync(5000);
            bool rejected = false;
            try { await pipe.Completion.WaitAsync(TimeSpan.FromSeconds(5)); }
            catch (InvalidDataException) { rejected = true; }
            TestAssert.True(rejected);
        }
        var pending = new BlenderRenderPipe([scene], [], TimeProvider.System, _ => throw new InvalidOperationException("Must not sample"), CancellationToken.None);
        pending.Dispose();
        TestAssert.True(pending.Completion.IsCanceled);
    }
    private static async Task RenderPipeKeepsEndAckUntilClientCloses()
    {
        var time = TimeProvider.System;
        var scene = new BlenderSceneIdentity("key", Path.Combine(JsonStore.AllowedWorkspaceRoot, "scene.blend"), []);
        var windows = new List<BlenderRenderWindow>();
        using var pipe = new BlenderRenderPipe([scene], windows, time, start =>
        {
            long now = time.GetTimestamp();
            return new(new(start ? 100UL : 200UL, start ? 100UL : 200UL, now, now), null,
                new(true, [], now, now, time.TimestampFrequency, time.GetUtcNow(), time.GetUtcNow(), []));
        }, CancellationToken.None);
        pipe.Attach(new PipeSession(true));
        using (var client = new NamedPipeClientStream(".", pipe.Name, PipeDirection.InOut, PipeOptions.Asynchronous))
        {
            await client.ConnectAsync(5000);
            await SendAsync(client, new { kind = "begin", pid = Environment.ProcessId, scenePath = scene.EntryPoint, frequency = time.TimestampFrequency });
            await BlenderRenderPipe.ReadLineAsync(client, CancellationToken.None);
            long start = time.GetTimestamp();
            await SendAsync(client, new { kind = "end", pid = Environment.ProcessId, scenePath = scene.EntryPoint, frequency = time.TimestampFrequency,
                startedTimestamp = start, endedTimestamp = start + 1, succeeded = true });
            await Task.Delay(75);
            TestAssert.True(!pipe.Completion.IsCompleted);
            TestAssert.Equal("{\"ok\":true}", await BlenderRenderPipe.ReadLineAsync(client, CancellationToken.None));
        }
        await pipe.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        TestAssert.Equal("complete", windows.Single().Status);
    }
    private static async Task SendAsync(Stream stream, object value)
    {
        await stream.WriteAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value) + "\n"));
        await stream.FlushAsync();
    }
    private sealed class PipeSession(bool belongs) : IBlenderBenchmarkSession
    {
        public Task<BlenderProcessResult> Completion => Task.FromResult(new BlenderProcessResult(0, "", "", 0));
        public int? ActiveProcessCount => 0;
        public bool ContainsProcess(int processId) => belongs && processId == Environment.ProcessId;
        public Task TerminateAsync(CancellationToken token) => Task.CompletedTask;
        public void Dispose() { }
    }
    private sealed class DuplexStream(byte[] input) : Stream
    {
        private readonly MemoryStream _input = new(input);
        public MemoryStream Output { get; } = new();
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => _input.Read(buffer, offset, count);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default) => _input.ReadAsync(buffer, token);
        public override void Write(byte[] buffer, int offset, int count) => Output.Write(buffer, offset, count);
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken token = default) => Output.WriteAsync(buffer, token);
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
