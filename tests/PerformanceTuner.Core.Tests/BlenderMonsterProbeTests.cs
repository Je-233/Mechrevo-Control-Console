using System.Collections;
using System.IO.Pipes;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderMonsterProbeTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(MonsterProbeRunsOneMonsterWithoutScore), () => MonsterProbeRunsOneMonsterWithoutScore().GetAwaiter().GetResult()),
        (nameof(MonsterProbeKeepsGamingThermalPolicy), () => MonsterProbeKeepsGamingThermalPolicy().GetAwaiter().GetResult()),
        (nameof(MonsterProbeStopsAtTotalBudgetWithoutBegin), () => MonsterProbeStopsAtTotalBudgetWithoutBegin().GetAwaiter().GetResult()),
        (nameof(MonsterProbeBeginBudgetNeverExtendsTotal), MonsterProbeBeginBudgetNeverExtendsTotal),
        (nameof(MonsterProbeFirstStopReasonWins), MonsterProbeFirstStopReasonWins),
        (nameof(MonsterProbeRejectsWrongBeginBeforeBudget), () => MonsterProbeRejectsWrongBeginBeforeBudget().GetAwaiter().GetResult()),
        (nameof(MonsterProbeStopsJobBeforeBlockedEnergyJoin), () => BlockedEnergy(false).GetAwaiter().GetResult()),
        (nameof(MonsterProbeCancellationStopsJobBeforeEnergyJoin), () => BlockedEnergy(true).GetAwaiter().GetResult()),
        (nameof(MonsterProbeEnergyFailureIsNotZero), () => MonsterProbeEnergyFailureIsNotZero().GetAwaiter().GetResult()),
        (nameof(MonsterProbeOldTraceOmitsNullDiagnostic), MonsterProbeOldTraceOmitsNullDiagnostic),
        (nameof(MonsterProbeEntryUsesIndependentIdentity), MonsterProbeEntryUsesIndependentIdentity),
        (nameof(MonsterProbeValidBeginPrecedesTelemetryAndAck), () => MonsterProbeValidBeginPrecedesTelemetryAndAck().GetAwaiter().GetResult()),
        (nameof(MonsterProbeSerializesEnergyAndSkipsCatchUp), () => MonsterProbeSerializesEnergyAndSkipsCatchUp().GetAwaiter().GetResult()),
        (nameof(MonsterProbeSustainedStopKeepsGamingWindow), () => MonsterProbeSustainedStopKeepsGamingWindow().GetAwaiter().GetResult()),
        (nameof(MonsterProbeDisposeFailureKeepsReaderUnreleased), () => MonsterProbeDisposeFailureKeepsReaderUnreleased().GetAwaiter().GetResult()),
        (nameof(MonsterProbeFakeCaptureSavesTypedManifest), MonsterProbeFakeCaptureSavesTypedManifest),
        (nameof(Monster60ProbeKeepsSingleSceneAndBudget), () => Monster60ProbeKeepsSingleSceneAndBudget().GetAwaiter().GetResult()),
        (nameof(Monster60ProbeKeepsGamingThermalPolicy), () => Monster60ProbeKeepsGamingThermalPolicy().GetAwaiter().GetResult()),
        (nameof(Monster60ProbeEntryKeepsIdentityOnEarlyFailure), Monster60ProbeEntryKeepsIdentityOnEarlyFailure),
        (nameof(Monster60ProbeFakeCaptureSavesTypedManifest), () => FakeCaptureSavesTypedManifest(GcuMonsterProbeKind.Gaming60))
    ];

    private static JsonNode Node(object value) => JsonSerializer.SerializeToNode(value, new JsonSerializerOptions
    { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } })!;
    private static JsonNode Probe(BlenderOpenDataCaptureTrace trace)
    {
        var node = Node(trace)["monsterProbe"];
        TestAssert.True(node is not null);
        return node!;
    }
    private static object Get(object value, string property) => value.GetType().GetProperty(property)!.GetValue(value)!;
    private static void Set(object value, string property, object? content) => value.GetType().GetProperty(property)!.SetValue(value, content);
    private static object? Call(object value, string name, params object?[] args) => value.GetType()
        .GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(value, args);

    private static async Task MonsterProbeRunsOneMonsterWithoutScore()
    {
        var f = new Fixture();
        f.OnWait = (_, _) => Call(((IList)Get(f.Process, "Sessions"))[^1]!, "Complete");
        await f.Run();
        TestAssert.Equal(1, f.Trace.Suites.Count);
        var suite = f.Trace.Suites.Single();
        TestAssert.Equal("diagnostic", suite.Phase);
        TestAssert.Equal(1, suite.Index);
        var requests = (IEnumerable<BlenderProcessRequest>)Get(f.Process, "Requests");
        TestAssert.True(requests.Single(r => r.Arguments[0] == "benchmark").Arguments.Skip(1).TakeWhile(a => !a.StartsWith("--")).SequenceEqual(new[] { "monster" }));
        TestAssert.True(f.Trace.Summary is null && suite.Scenes.Single().Scene == "monster");
        var probe = Probe(f.Trace);
        TestAssert.Equal("process_exit", probe["stopReason"]!.GetValue<string>());
        TestAssert.True(probe["energySamplingJoined"]!.GetValue<bool>() && probe["energyReaderReleased"]!.GetValue<bool>());
        TestAssert.Equal(suite.EmiStart!.Value, probe["energySamples"]![0]!["reading"]!.Deserialize<EmiCpuEnergyReading>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));
    }

    private static async Task MonsterProbeKeepsGamingThermalPolicy()
    {
        foreach (int temperature in new[] { 81, 95 })
        {
            var f = new Fixture();
            Set(f.Pawn, "TemperatureAtRead", (Func<int, int>)(n => temperature == 81 || n > 1 ? temperature : 65));
            await f.Run();
            TestAssert.Equal(BlenderOpenDataCapture.Gaming75ThermalPolicy, f.Trace.ThermalPolicy);
            TestAssert.Equal(temperature == 81 ? "starting" : "instant", f.Trace.Suites.Single().ThermalStop!.Kind);
            TestAssert.Equal("thermal", Probe(f.Trace)["stopReason"]!.GetValue<string>());
            TestAssert.True(f.Trace.Summary is null);
        }
    }

    private static async Task MonsterProbeStopsAtTotalBudgetWithoutBegin()
    {
        var f = new Fixture();
        await f.Run();
        var probe = Probe(f.Trace);
        TestAssert.Equal("total_budget", probe["stopReason"]!.GetValue<string>());
        TestAssert.Equal(20000L, probe["stopRequestedTimestamp"]!.GetValue<long>() - probe["loadStartedTimestamp"]!.GetValue<long>());
        TestAssert.True(probe["beginReceivedTimestamp"] is null && probe["workloadExitedTimestamp"] is not null);
        TestAssert.Equal(1, Get(((IList)Get(f.Process, "Sessions"))[^1]!, "TerminateCount"));
    }

    private static async Task Monster60ProbeKeepsSingleSceneAndBudget()
    {
        var f = new Fixture();
        await f.Run(mode: (BlenderCaptureMode)6);
        var probe = Probe(f.Trace);
        TestAssert.Equal(GcuMonsterProbeHistoryTests.Kind60, probe["kind"]!.GetValue<string>());
        TestAssert.Equal("total_budget", probe["stopReason"]!.GetValue<string>());
        long stoppedAfter = probe["stopRequestedTimestamp"]!.GetValue<long>() - probe["loadStartedTimestamp"]!.GetValue<long>();
        // 假EMI线程也推进时钟，观察停止时允许落在同一个50ms监测步内。
        TestAssert.True(stoppedAfter >= 20000 && stoppedAfter <= 20050);
        TestAssert.True(f.Trace.Summary is null && f.Trace.Suites.Single().Phase == "diagnostic");
        var requests = (IEnumerable<BlenderProcessRequest>)Get(f.Process, "Requests");
        TestAssert.True(requests.Single(r => r.Arguments[0] == "benchmark").Arguments.Skip(1).TakeWhile(a => !a.StartsWith("--")).SequenceEqual(new[] { "monster" }));
        TestAssert.True(f.Trace.MonsterProbe is { EnergySamplingJoined: true, EnergyReaderReleased: true });
    }

    private static async Task Monster60ProbeKeepsGamingThermalPolicy()
    {
        foreach (int temperature in new[] { 81, 95, 90 })
        {
            var f = new Fixture();
            Set(f.Pawn, "TemperatureAtRead", (Func<int, int>)(n => temperature == 81 || n > 1 ? temperature : 65));
            await f.Run(mode: (BlenderCaptureMode)6);
            TestAssert.Equal(BlenderOpenDataCapture.Gaming75ThermalPolicy, f.Trace.ThermalPolicy);
            TestAssert.Equal(temperature == 81 ? "starting" : temperature == 95 ? "instant" : "sustained", f.Trace.Suites.Single().ThermalStop!.Kind);
            TestAssert.Equal(GcuMonsterProbeHistoryTests.Kind60, Probe(f.Trace)["kind"]!.GetValue<string>());
            TestAssert.True(f.Trace.Summary is null);
        }
    }

    private static object Controller(Fixture f, CancellationToken parent = default)
    {
        var type = typeof(BlenderOpenDataCapture).Assembly.GetType("PerformanceTuner.CpuCalibration.BlenderMonsterProbe");
        TestAssert.True(type is not null);
        return Activator.CreateInstance(type!, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [f.Trace, f.Clock, f.OpenPower().Value!, parent], null)!;
    }

    private static void MonsterProbeBeginBudgetNeverExtendsTotal()
    {
        foreach (int beginAt in new[] { 1000, 19000 })
        {
            var f = new Fixture();
            using var controller = (IDisposable)Controller(f);
            Call(controller, "LoadStarting");
            f.Clock.Advance(beginAt);
            Call(controller, "BeginReceived", f.Clock.GetTimestamp());
            int remaining = Math.Min(5000, 20000 - beginAt);
            f.Clock.Advance(remaining - 1);
            TestAssert.True(Probe(f.Trace)["stopReason"] is null);
            f.Clock.Advance(1);
            TestAssert.Equal(beginAt == 1000 ? "begin_budget" : "total_budget", Probe(f.Trace)["stopReason"]!.GetValue<string>());
        }
    }

    private static void MonsterProbeFirstStopReasonWins()
    {
        foreach (string first in new[] { "thermal", "manual_or_parent", "telemetry_error" })
        {
            var f = new Fixture();
            using var parent = new CancellationTokenSource();
            using var controller = (IDisposable)Controller(f, parent.Token);
            Call(controller, "LoadStarting");
            long when = f.Clock.GetTimestamp();
            if (first == "manual_or_parent") parent.Cancel(); else Call(controller, "RequestStop", first);
            f.Clock.Advance(22000);
            Call(controller, "RequestStop", "telemetry_error");
            var probe = Probe(f.Trace);
            TestAssert.Equal(first, probe["stopReason"]!.GetValue<string>());
            TestAssert.Equal(when, probe["stopRequestedTimestamp"]!.GetValue<long>());
        }
    }

    private static async Task MonsterProbeRejectsWrongBeginBeforeBudget()
    {
        var f = new Fixture();
        using var controller = (IDisposable)Controller(f);
        Call(controller, "LoadStarting");
        var scene = new BlenderSceneIdentity("monster-key", Path.Combine(f.Root, "monster.blend"), []);
        var constructor = typeof(BlenderRenderPipe).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
        TestAssert.True(constructor.GetParameters().Length == 8);
        using var pipe = (BlenderRenderPipe)constructor.Invoke(new object?[] { new[] { scene }, new List<BlenderRenderWindow>(), f.Clock,
            (Func<bool, BlenderRenderSample>)(_ => throw new Exception("Invalid BEGIN sampled telemetry.")), CancellationToken.None, null, null,
            (Action<long>)(received => Call(controller, "BeginReceived", received)) });
        pipe.Attach(new PeerSession());
        using var client = new NamedPipeClientStream(".", pipe.Name, PipeDirection.InOut, PipeOptions.Asynchronous);
        await client.ConnectAsync(5000);
        await client.WriteAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { kind = "begin", pid = Environment.ProcessId,
            scenePath = Path.Combine(f.Root, "junkshop.blend"), frequency = f.Clock.TimestampFrequency }) + "\n"));
        bool rejected = false;
        try { await pipe.Completion.WaitAsync(TimeSpan.FromSeconds(5)); } catch (InvalidDataException) { rejected = true; }
        TestAssert.True(rejected);
        f.Clock.Advance(5000);
        TestAssert.True(Probe(f.Trace)["beginReceivedTimestamp"] is null && Probe(f.Trace)["stopReason"] is null);
    }

    private static Task MonsterProbeStopsJobBeforeBlockedEnergyJoin() => BlockedEnergy(false);
    private static Task MonsterProbeCancellationStopsJobBeforeEnergyJoin() => BlockedEnergy(true);
    private static async Task BlockedEnergy(bool manual)
    {
        var f = new Fixture();
        using var parent = new CancellationTokenSource();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var terminated = new ManualResetEventSlim();
        Set(f.Device, "Observe", (Action<string>)(operation => { if (operation == "emi-2") { entered.Set(); release.Wait(TimeSpan.FromSeconds(10)); } }));
        Set(f.Process, "Observe", (Action<string>)(operation => { if (operation == "terminate") terminated.Set(); }));
        Set(f.Pawn, "TemperatureAtRead", (Func<int, int>)(_ => !manual && entered.IsSet ? 95 : 65));
        f.OnWait = (_, _) =>
        {
            if (f.Clock.GetTimestamp() < 1251) return;
            TestAssert.True(entered.Wait(TimeSpan.FromSeconds(3)));
            if (manual) parent.Cancel();
        };
        Task capture = f.Run(parent.Token);
        try
        {
            TestAssert.True(await Task.Run(() => terminated.Wait(TimeSpan.FromSeconds(5))));
            TestAssert.True(!capture.IsCompleted && !Probe(f.Trace)["energySamplingJoined"]!.GetValue<bool>());
        }
        finally { release.Set(); }
        await capture.WaitAsync(TimeSpan.FromSeconds(5));
        var probe = Probe(f.Trace);
        TestAssert.Equal(manual ? "manual_or_parent" : "thermal", probe["stopReason"]!.GetValue<string>());
        TestAssert.True(probe["energySamplingJoined"]!.GetValue<bool>() && probe["energyReaderReleased"]!.GetValue<bool>());
        string frozen = probe.ToJsonString();
        f.Clock.Advance(1000);
        TestAssert.Equal(frozen, Probe(f.Trace).ToJsonString());
    }

    private static async Task MonsterProbeEnergyFailureIsNotZero()
    {
        var f = new Fixture();
        Set(f.Device, "FailMeasurementAt", 2);
        bool waited = false;
        f.OnWait = (_, _) => { if (!waited && f.Clock.GetTimestamp() >= 1251) { waited = true; SpinWait.SpinUntil(() => (int)Get(f.Device, "MeasurementCount") >= 2, 3000); } };
        await f.Run();
        var probe = Probe(f.Trace);
        TestAssert.Equal("telemetry_error", probe["stopReason"]!.GetValue<string>());
        var failed = probe["energySamples"]!.AsArray().Single(s => s!["error"] is not null)!;
        TestAssert.True(failed["reading"] is null);
        TestAssert.Equal(1, failed["index"]!.GetValue<int>());
    }

    private static void MonsterProbeOldTraceOmitsNullDiagnostic()
    {
        TestAssert.True(!Node(new BlenderOpenDataCaptureTrace()).AsObject().ContainsKey("monsterProbe"));
        TestAssert.Equal(4, (int)BlenderCaptureMode.Gaming75);
        TestAssert.Equal(2, (int)BlenderCpuStagePhase.CombinedValidation);
        TestAssert.Equal("Gaming75MonsterProbe", Enum.GetName(typeof(BlenderCaptureMode), 5));
    }

    private static void MonsterProbeEntryUsesIndependentIdentity()
    {
        var f = new Fixture();
        string calibration = Path.Combine(f.Root, ".tools/main-measurement-2026-11-20/cpu-calibration");
        Directory.CreateDirectory(calibration);
        var method = typeof(BlenderOpenDataCaptureEntry).GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
            .SingleOrDefault(m => m.Name == "RunGcuMonsterProbe" && m.GetParameters().Length == 8);
        TestAssert.True(method is not null);
        Guid run = Guid.NewGuid(), capture = Guid.NewGuid();
        var source = new GcuDiagnosticSource("gcu_service_diagnostic", run, Path.Combine(f.Root, "applied.json"), new string('a', 64));
        bool called = false;
        method!.Invoke(null, new object?[] { run, capture, source, (Action<BlenderOpenDataCaptureTrace, string?>)((_, _) => { }), CancellationToken.None, calibration,
            (Func<BlenderOpenDataCaptureTrace, string, string, CancellationToken, BlenderCaptureMode, Task>)((trace, _, _, _, mode) =>
            {
                called = true;
                TestAssert.Equal(5, (int)mode);
                var stage = Node(trace.StageContext!);
                TestAssert.Equal("diagnostic", stage["stage"]!.GetValue<string>());
                TestAssert.Equal("blender-cpu-5.2.0-monster-probe-5s-v1", stage["workloadId"]!.GetValue<string>());
                TestAssert.Equal(1, stage["measurementIndex"]!.GetValue<int>());
                TestAssert.True(!stage["formalEligible"]!.GetValue<bool>() && !stage["controlVerified"]!.GetValue<bool>());
                TestAssert.Equal(source, trace.StageContext!.DiagnosticSource);
                TestAssert.Equal(BlenderOpenDataCapture.Gaming75ThermalPolicy, trace.ThermalPolicy);
                return Task.CompletedTask;
            }), GcuMonsterProbeKind.Gaming75 });
        TestAssert.True(called);
    }

    private static async Task MonsterProbeValidBeginPrecedesTelemetryAndAck()
    {
        var f = new Fixture();
        using var controller = (BlenderMonsterProbe)Controller(f);
        controller.LoadStarting();
        var scene = new BlenderSceneIdentity("monster", Path.Combine(f.Root, "monster.blend"), []);
        using var sampled = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var pipe = new BlenderRenderPipe([scene], [], f.Clock, _ =>
        {
            sampled.Set();
            release.Wait(TimeSpan.FromSeconds(5));
            long now = f.Clock.GetTimestamp();
            return new(new(100, 100, now, now), null,
                new(true, [], now, now, f.Clock.TimestampFrequency, f.Clock.GetUtcNow(), f.Clock.GetUtcNow(), []));
        }, controller.Token, beginReceived: controller.BeginReceived);
        pipe.Attach(new PeerSession());
        using var client = new NamedPipeClientStream(".", pipe.Name, PipeDirection.InOut, PipeOptions.Asynchronous);
        await client.ConnectAsync(5000);
        await client.WriteAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { kind = "begin", pid = Environment.ProcessId,
            scenePath = scene.EntryPoint, frequency = f.Clock.TimestampFrequency }) + "\n"));
        try
        {
            TestAssert.True(await Task.Run(() => sampled.Wait(TimeSpan.FromSeconds(3))));
            TestAssert.Equal(f.Clock.GetTimestamp(), f.Trace.MonsterProbe!.BeginReceivedTimestamp);
            f.Clock.Advance(5000);
            TestAssert.Equal("begin_budget", f.Trace.MonsterProbe.StopReason);
            TestAssert.True(controller.Token.IsCancellationRequested);
        }
        finally { release.Set(); }
    }

    private static async Task MonsterProbeSerializesEnergyAndSkipsCatchUp()
    {
        var f = new Fixture();
        using var controller = (BlenderMonsterProbe)Controller(f);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var boundaryAttempt = new ManualResetEventSlim();
        Set(f.Device, "Observe", (Action<string>)(s => { if (s == "emi-2") { entered.Set(); release.Wait(TimeSpan.FromSeconds(5)); } }));
        controller.BeginWindow(out var first);
        controller.StartEnergySampling();
        controller.LoadStarting();
        f.Clock.Advance(250);
        TestAssert.True(await Task.Run(() => entered.Wait(TimeSpan.FromSeconds(3))));
        Task<HardwareResult<EmiCpuEnergyReading>> boundary = Task.Run(() => { boundaryAttempt.Set(); return controller.ReadRenderSnapshot(); });
        try
        {
            TestAssert.True(boundaryAttempt.Wait(TimeSpan.FromSeconds(3)));
            f.Clock.Advance(1000);
            await Task.WhenAny(boundary, Task.Delay(50));
            TestAssert.True(!boundary.IsCompleted);
            TestAssert.Equal(2, Get(f.Device, "MeasurementCount"));
        }
        finally { release.Set(); }
        TestAssert.Equal(ControlStatus.Success, (await boundary).Status);
        TestAssert.True(SpinWait.SpinUntil(() => f.Trace.MonsterProbe!.EnergySamples.Count == 2, 3000));
        f.Clock.Advance((int)(f.Trace.MonsterProbe!.EnergySamples[1].AttemptCompletedTimestamp + 249 - f.Clock.GetTimestamp()));
        TestAssert.Equal(3, Get(f.Device, "MeasurementCount"));
        controller.WorkloadExited();
        controller.JoinEnergySampling();
        controller.EndWindow(out _);
        var frames = f.Trace.MonsterProbe!.EnergySamples;
        TestAssert.Equal(first, frames[0].Reading);
        TestAssert.True(frames.All(frame => frame.AttemptStartedTimestamp <= frame.LockAcquiredTimestamp
            && frame.LockAcquiredTimestamp <= frame.Reading!.Value.ReadStartedTimestamp
            && frame.Reading.Value.ReadStartedTimestamp <= frame.Reading.Value.ReadCompletedTimestamp
            && frame.Reading.Value.ReadCompletedTimestamp <= frame.AttemptCompletedTimestamp));
        TestAssert.True(frames[1].AttemptCompletedTimestamp - frames[1].AttemptStartedTimestamp >= 1000);
    }

    private static async Task MonsterProbeSustainedStopKeepsGamingWindow()
    {
        var f = new Fixture();
        Set(f.Pawn, "TemperatureAtRead", (Func<int, int>)(n => n == 1 ? 65 : 90));
        await f.Run();
        var stop = f.Trace.Suites.Single().ThermalStop!;
        TestAssert.Equal("sustained", stop.Kind);
        TestAssert.Equal("thermal", f.Trace.MonsterProbe!.StopReason);
        TestAssert.True(f.Trace.MonsterProbe.StopRequestedTimestamp - f.Trace.MonsterProbe.LoadStartedTimestamp >= 10000);
    }

    private static async Task MonsterProbeDisposeFailureKeepsReaderUnreleased()
    {
        var f = new Fixture();
        Set(f.Device, "ThrowOnDispose", true);
        Set(f.Pawn, "TemperatureAtRead", (Func<int, int>)(n => n == 1 ? 65 : 95));
        await f.Run();
        TestAssert.True(f.Trace.MonsterProbe is { EnergySamplingJoined: true, EnergyReaderReleased: false });
        TestAssert.True(f.Trace.EmiCloseError is not null && f.Trace.Summary is null);
    }

    private static void Monster60ProbeEntryKeepsIdentityOnEarlyFailure()
    {
        var f = new Fixture();
        Guid run = Guid.NewGuid(), capture = Guid.NewGuid();
        BlenderOpenDataCaptureTrace? saved = null;
        int calls = 0;
        TestAssert.Equal(1, BlenderOpenDataCaptureEntry.RunGcuMonsterProbe(run, capture,
            new("gcu_service_diagnostic", run, "applied.json", new string('a', 64)), (trace, _) => saved = trace,
            CancellationToken.None, Path.Combine(f.Root, "missing-calibration"),
            (_, _, _, _, _) => { calls++; return Task.CompletedTask; }, GcuMonsterProbeKind.Gaming60));
        TestAssert.Equal(0, calls);
        TestAssert.True(saved is not null && saved.Summary is null);
        TestAssert.Equal(60d, saved!.StageContext!.RequestedPowerLimitW);
        TestAssert.Equal(GcuMonsterProbeManifest.WorkloadId60, saved.StageContext.WorkloadId);
        TestAssert.Equal(GcuMonsterProbeHistoryTests.Kind60, saved.MonsterProbe!.Kind);
        TestAssert.Equal(BlenderOpenDataCapture.Gaming75ThermalPolicy, saved.ThermalPolicy);
    }

    private static void MonsterProbeFakeCaptureSavesTypedManifest() => FakeCaptureSavesTypedManifest(GcuMonsterProbeKind.Gaming75);
    private static void Monster60ProbeFakeCaptureSavesTypedManifest() => FakeCaptureSavesTypedManifest(GcuMonsterProbeKind.Gaming60);
    private static void FakeCaptureSavesTypedManifest(GcuMonsterProbeKind kind)
    {
        var f = new Fixture();
        string calibration = Path.Combine(f.Root, ".tools/main-measurement-2026-11-20/cpu-calibration");
        Directory.CreateDirectory(calibration);
        Guid runId = Guid.NewGuid(), captureId = Guid.NewGuid();
        string? saved = null;
        f.OnWait = (_, _) =>
        {
            if (f.Clock.GetTimestamp() < 1251) return;
            SpinWait.SpinUntil(() => (int)Get(f.Device, "MeasurementCount") >= 2, 3000);
            Call(((IList)Get(f.Process, "Sessions"))[^1]!, "Complete");
        };
        int exit = BlenderOpenDataCaptureEntry.RunGcuMonsterProbe(runId, captureId,
            new("gcu_service_diagnostic", runId, "applied.json", new string('a', 64)),
            (_, manifest) => saved = manifest, CancellationToken.None, calibration,
            (trace, _, path, token, mode) => BlenderOpenDataCapture.ExecuteAsync(trace,
                new DtsReader((IPawnIoApi)f.Pawn, [1, 2, 3], f.Clock), f.Clock, () => true, f.OpenPower,
                (IBlenderBenchmarkProcess)f.Process, f.Runtime, "游戏", f.Root, path, token, mode, _ => false,
                (milliseconds, stop) => { f.Clock.Advance(milliseconds); f.OnWait(milliseconds, stop); return stop.IsCancellationRequested; }, () => 4242), kind);
        TestAssert.Equal(1, exit);
        TestAssert.True(saved is not null && File.Exists(saved));
        using var document = JsonDocument.Parse(File.ReadAllBytes(saved!));
        var evidence = document.RootElement.GetProperty("captureTrace");
        TestAssert.True(evidence.GetProperty("summary").ValueKind == JsonValueKind.Null);
        TestAssert.True(evidence.GetProperty("monsterProbe").GetProperty("energySamples").GetArrayLength() >= 2);
        var result = GcuMonsterProbeManifest.Read(document.RootElement, kind);
        TestAssert.True(!result.Usable && result.StopReason == "process_exit");
        var output = new StringWriter();
        string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(saved!)));
        string[] args = ["--validate-gcu-monster-probe-manifest", saved!, hash, runId.ToString("D"), captureId.ToString("D"), "applied.json", new string('a', 64)];
        if (kind == GcuMonsterProbeKind.Gaming60) args = [..args, "--diagnostic-kind", GcuMonsterProbeHistoryTests.Kind60];
        TestAssert.Equal<int?>(0, BlenderGcuDiagnostic.RunManifestCommand(args, f.Root, output));
        TestAssert.True(JsonNode.Parse(output.ToString())!["diagnosticValidated"]!.GetValue<bool>());
        Console.WriteLine("Fake capture manifest: " + saved);
    }

    private sealed class Fixture
    {
        public string Root { get; } = TestData.WorkspacePath(Path.Combine(".test-data", "gmp", Guid.NewGuid().ToString("N")[..10]));
        public object Pawn { get; }
        public object Device { get; }
        public object Process { get; }
        public IBlenderOpenDataRuntime Runtime { get; }
        public ProbeClock Clock { get; }
        public BlenderOpenDataCaptureTrace Trace { get; } = new();
        public Action<int, CancellationToken>? OnWait { get; set; }
        public Fixture()
        {
            var type = typeof(BlenderOpenDataCaptureTests).GetNestedType("TestRun", BindingFlags.NonPublic)!;
            object run = Activator.CreateInstance(type, [null, Root, false])!;
            Clock = new(Get(run, "Clock")); Pawn = Get(run, "Pawn"); Device = Get(run, "EmiDevice");
            Process = Get(run, "Process"); Runtime = (IBlenderOpenDataRuntime)Get(run, "Runtime");
            Set(Process, "CompleteBenchmarkOnDelay", false);
        }
        public HardwareResult<EmiCpuPowerReader> OpenPower() => EmiCpuPowerReader.Open((IEmiReadDevice)Device, Clock);
        public Task Run(CancellationToken token = default, BlenderCaptureMode mode = (BlenderCaptureMode)5) => BlenderOpenDataCapture.ExecuteAsync(Trace,
            new DtsReader((IPawnIoApi)Pawn, [1, 2, 3], Clock), Clock, () => true, OpenPower,
            (IBlenderBenchmarkProcess)Process, Runtime, "游戏", Root, Path.Combine(Root, ".tools/blender/results/probe"), token,
            mode, _ => false, (milliseconds, stop) =>
            {
                Clock.Advance(milliseconds);
                OnWait?.Invoke(milliseconds, stop);
                if (Clock.GetTimestamp() >= 23000) Call(((IList)Get(Process, "Sessions"))[^1]!, "Complete");
                return stop.IsCancellationRequested;
            }, () => 4242);
    }

    private sealed class ProbeClock(object existing) : TimeProvider
    {
        private readonly List<Timer> _timers = [];
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => (long)Get(existing, "Milliseconds");
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(GetTimestamp());
        public void Advance(int milliseconds)
        {
            long target = GetTimestamp() + milliseconds;
            while (true)
            {
                Timer? due;
                lock (_timers) due = _timers.Where(t => t.Due <= target).OrderBy(t => t.Due).FirstOrDefault();
                if (due is null) break;
                Call(existing, "Advance", (int)Math.Max(0, due.Due - GetTimestamp()));
                due.Fire();
            }
            Call(existing, "Advance", (int)Math.Max(0, target - GetTimestamp()));
        }
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new Timer(this, callback, state);
            lock (_timers) _timers.Add(timer);
            timer.Change(dueTime, period);
            return timer;
        }
        private sealed class Timer(ProbeClock clock, TimerCallback callback, object? state) : ITimer
        {
            public long Due { get; private set; } = long.MaxValue;
            private TimeSpan _period;
            public bool Change(TimeSpan due, TimeSpan period)
            {
                lock (clock._timers) { Due = due < TimeSpan.Zero ? long.MaxValue : clock.GetTimestamp() + (long)due.TotalMilliseconds; _period = period; }
                return true;
            }
            public void Fire() { lock (clock._timers) Due = _period < TimeSpan.Zero ? long.MaxValue : Due + (long)_period.TotalMilliseconds; callback(state); }
            public void Dispose() { lock (clock._timers) Due = long.MaxValue; }
            public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
        }
    }

    private sealed class PeerSession : IBlenderBenchmarkSession
    {
        public Task<BlenderProcessResult> Completion => Task.FromResult(new BlenderProcessResult(0, "", "", 0));
        public int? ActiveProcessCount => 0;
        public bool ContainsProcess(int pid) => pid == Environment.ProcessId;
        public Task TerminateAsync(CancellationToken token) => Task.CompletedTask;
        public void Dispose() { }
    }
}
