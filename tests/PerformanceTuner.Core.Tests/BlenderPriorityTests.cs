using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;
using PerformanceTuner.App;

namespace PerformanceTuner.Core.Tests;

internal static partial class BlenderOpenDataCaptureTests
{
    private static BlenderOpenDataCaptureTrace PriorityTrace(int power)
    {
        var id = Guid.NewGuid();
        return new()
        {
            CaptureId = Guid.NewGuid(),
            StageContext = new(id, OperatingMode.Gaming, power, BlenderCpuStagePhase.Scan, 1)
            {
                DiagnosticSource = new("gcu_service_diagnostic", id, "applied.json", new string('A', 64)),
                FullIdentity = GcuFullCpuContract.ForPower(power), ScoreClock = true
            }
        };
    }

#if GCU_PRIORITY_CONTROL
    private static readonly int[] RaisedPowers = [];
#elif GCU_PRIORITY_60
    private static readonly int[] RaisedPowers = [60];
#else
    private static readonly int[] RaisedPowers = [60, 75];
#endif

    private static async Task BlenderPriorityScopesFullGaming()
    {
        foreach (var scenario in new[] { "full60", "full75", "missingIdentity", "missingSource", "wrongPower",
            "office", "legacy75", "singleSuite" })
        {
            using var run = new TestRun
            {
                FullCpu = scenario is not ("singleSuite" or "legacy75"), Gaming75 = scenario == "legacy75",
                ConfirmedProfile = scenario == "office" ? "办公" : "游戏"
            };
            int power = scenario is "full75" or "legacy75" ? 75 : 60;
            var input = PriorityTrace(power);
            var stage = input.StageContext!;
            input = new BlenderOpenDataCaptureTrace
            {
                CaptureId = input.CaptureId,
                StageContext = scenario switch
                {
                    "missingIdentity" => stage with { FullIdentity = null },
                    "missingSource" => stage with { DiagnosticSource = null },
                    "wrongPower" => stage with { RequestedPowerLimitW = 75 },
                    "office" => stage with { Mode = OperatingMode.Office },
                    _ => stage
                }
            };
            bool raised = scenario is ("full60" or "full75") && RaisedPowers.Contains(power);
            var during = raised ? ThreadPriority.Highest : ThreadPriority.AboveNormal;
            var seen = new List<(string Stage, ThreadPriority Priority)>();
            run.Process.Observe = stage => seen.Add((stage, Thread.CurrentThread.Priority));
            run.Pawn.Observe = stage =>
            {
                if (stage.StartsWith("read-", StringComparison.Ordinal)) seen.Add(("read", Thread.CurrentThread.Priority));
            };
            run.Wait = (ms, token) =>
            {
                seen.Add(("wait", Thread.CurrentThread.Priority));
                return run.Clock.Wait(ms, token);
            };
            var trace = await run.ExecuteAsync(singleSuiteDiagnostic: scenario == "singleSuite", trace: input);
            TestAssert.Equal(scenario == "singleSuite" ? "single_suite_diagnostic_completed" : "capture_completed", trace.Status);
            TestAssert.Equal(scenario == "singleSuite" ? 1 : 7, trace.Suites.Count);
            TestAssert.Equal(trace.Suites.Count * 3, trace.Suites.Sum(s => s.Scenes.Count));
            TestAssert.True(trace.Suites.All(s => s.WorkerJoined == true && s.Cleanup!.SessionDisposed));
            TestAssert.True(run.Process.Requests.Where(r => r.Arguments[0] == "benchmark").All(r =>
                r.Arguments.Skip(1).Take(3).SequenceEqual(Scenes) && !r.Arguments.Contains("--threads")));
            (string, ThreadPriority)[] cycle = [("read", ThreadPriority.AboveNormal), ("start", ThreadPriority.AboveNormal),
                ("read", during), ("wait", during), ("read", during), ("session-dispose", ThreadPriority.AboveNormal)];
            TestAssert.True(seen.SequenceEqual(trace.Suites.SelectMany(_ => cycle)));
            if (!run.FullCpu) continue;
            TestAssert.Equal(90d, trace.Summary!.SuiteTotals.MeanSamplesPerMinute);
            TestAssert.True(BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
                new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency)));
            using var manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
            if (scenario is ("full60" or "full75") && input.StageContext?.FullIdentity is { } identity)
                TestAssert.True(CpuStageManifestReader.ReadFull(manifest.RootElement, "fixture.json", identity.Kind).Complete);
            foreach (var suite in manifest.RootElement.GetProperty("captureTrace").GetProperty("suites").EnumerateArray())
            {
                TestAssert.Equal(raised, suite.TryGetProperty("safetyPriority", out var priority));
                if (!raised) continue;
                TestAssert.Equal("aboveNormal", priority.GetProperty("original").GetString());
                TestAssert.Equal("highest", priority.GetProperty("requested").GetString());
                TestAssert.Equal("highest", priority.GetProperty("applied").GetString());
                TestAssert.Equal("aboveNormal", priority.GetProperty("restored").GetString());
            }
            string log = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
            TestAssert.Equal(raised, log.Contains("温控线程优先级 原值=AboveNormal 请求=Highest 设置后=Highest 恢复后=AboveNormal"));
        }
    }

    private static void BlenderPriorityEntryKeepsIdentityOnCancel()
    {
        foreach (var scenario in new[] { "full60", "full75", "monster60" })
        {
            using var run = new TestRun();
            using var cancel = new CancellationTokenSource();
            var id = Guid.NewGuid();
            var capture = Guid.NewGuid();
            var source = new GcuDiagnosticSource("gcu_service_diagnostic", id, "applied.json", new string('A', 64));
            var calibration = Directory.CreateDirectory(Path.Combine(run.Root, ".tools/main-measurement-2026-11-20/cpu-calibration"));
            string? manifestPath = null;
            ThreadPriority? during = null;
            void Saved(BlenderOpenDataCaptureTrace trace, string? path) => manifestPath = path;
            Task Collect(BlenderOpenDataCaptureTrace trace, string root, string path, CancellationToken token, BlenderCaptureMode mode)
                => BlenderOpenDataCapture.ExecuteAsync(trace, new DtsReader(run.Pawn, [1, 2, 3], run.Clock), run.Clock,
                    run.OnAc, () => EmiCpuPowerReader.Open(run.EmiDevice, run.Clock), run.Process, run.Runtime,
                    trace.ConfirmedProfile!, root, path, token, mode, wait: (_, _) =>
                    {
                        during = Thread.CurrentThread.Priority;
                        cancel.Cancel();
                        return true;
                    }, getOsThreadId: run.GetOsThreadId);
            var kind = scenario == "full75" ? GcuFullCpuKind.Gaming75 : GcuFullCpuKind.Gaming60;
            int exit = scenario == "monster60"
                ? BlenderOpenDataCaptureEntry.RunGcuMonsterProbe(id, capture, source, Saved, cancel.Token,
                    calibration.FullName, Collect, GcuMonsterProbeKind.Gaming60)
                : BlenderOpenDataCaptureEntry.RunGcuFullDiagnostic(id, capture, source, kind, Saved, cancel.Token,
                    calibration.FullName, Collect);
            TestAssert.Equal(1, exit);
            bool raised = scenario is ("full60" or "full75") && RaisedPowers.Contains(scenario == "full75" ? 75 : 60);
            TestAssert.Equal(raised ? ThreadPriority.Highest : ThreadPriority.AboveNormal, during);
            using var json = JsonDocument.Parse(File.ReadAllBytes(manifestPath!));
            var saved = json.RootElement.GetProperty("captureTrace");
            TestAssert.True(saved.GetProperty("cancelled").GetBoolean());
            TestAssert.Equal(raised, saved.GetProperty("suites")[0].TryGetProperty("safetyPriority", out _));
            if (scenario == "monster60") continue;
            var read = CpuStageManifestReader.ReadFull(json.RootElement, manifestPath!, kind);
            TestAssert.True(!read.Complete && read.RunId == id && read.CaptureId == capture);
        }
    }

#if !GCU_PRIORITY_CONTROL
    private static async Task BlenderPriorityRestoresOnCancelAndError()
    {
        foreach (int power in RaisedPowers)
        foreach (var fault in new[] { "cancel", "wait", "read" })
        {
            using var run = new TestRun { FullCpu = true, ConfirmedProfile = "游戏" };
            using var cancel = new CancellationTokenSource();
            var cleanup = new List<(string, ThreadPriority)>();
            run.Process.Observe = stage =>
            {
                if (stage != "start") cleanup.Add((stage, Thread.CurrentThread.Priority));
            };
            if (fault == "read") run.Pawn.FailPackageReadAt = 2;
            run.Wait = (_, _) =>
            {
                TestAssert.Equal(ThreadPriority.Highest, Thread.CurrentThread.Priority);
                if (fault == "wait") throw new IOException("synthetic wait fault");
                cancel.Cancel();
                return true;
            };
            var trace = await run.ExecuteAsync(cancel.Token, trace: PriorityTrace(power));
            AssertSingleSuiteStoppedAndCleaned(trace, run);
            TestAssert.True(cleanup.SequenceEqual([("terminate", ThreadPriority.AboveNormal), ("session-dispose", ThreadPriority.AboveNormal)]));
            TestAssert.Equal(fault == "cancel", trace.Cancelled);
            var suite = trace.Suites.Single();
            TestAssert.True(suite.WorkerJoined == true && suite.FullEnergy!.SamplingJoined == true);
            TestAssert.True(suite.SafetyPriority is { Applied: ThreadPriority.Highest, Restored: ThreadPriority.AboveNormal });
            var last = suite.SafetyCheckTimings.Last();
            TestAssert.True(last.DecisionTimestamp is null);
            if (fault == "cancel") TestAssert.True(last.WaitSignaled == true && last.WaitCallReturnedTimestamp.HasValue);
            if (fault == "wait") TestAssert.True(last.WaitCallError!.Contains("synthetic wait fault"));
            if (fault == "read") TestAssert.True(!suite.TemperatureChecks.Last().Ok && last.WaitStartedTimestamp is null);
            using var manifest = WriteSafetyEvidence(trace, run);
            var evidence = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyPriority");
            TestAssert.Equal("aboveNormal", evidence.GetProperty("restored").GetString());
        }
    }

    private static async Task BlenderPriorityKeepsSafetyLimits()
    {
        foreach (int power in RaisedPowers)
        foreach (var scenario in new[] { "start", "instant", "sustained", "stale", "atLimit", "overLimit" })
        {
            using var run = new TestRun { FullCpu = true, ConfirmedProfile = "游戏" };
            run.Pawn.TemperatureAtRead = i => scenario switch
            {
                "start" => 81,
                "instant" when i == 2 => 95,
                "sustained" when i >= 2 => 90,
                _ => 80
            };
            run.Pawn.AdvanceOnRead = i => scenario == "stale" && i == 3 ? 101 : 0;
            run.Clock.TimestampUnitsPerMillisecond = 10_000;
            run.Process.CompleteBenchmarkOnDelay = scenario != "sustained";
            run.Wait = (ms, token) =>
            {
                TestAssert.Equal(ThreadPriority.Highest, Thread.CurrentThread.Priority);
                TestAssert.Equal(50, ms);
                if (scenario == "overLimit") run.Clock.AdvanceFractionalTicks(1);
                if (run.Pawn.PackageReadCount > 202) throw new InvalidOperationException("Missing sustained stop.");
                return run.Clock.Wait(scenario is "atLimit" or "overLimit" ? 100 : ms, token);
            };
            var trace = await run.ExecuteAsync(trace: PriorityTrace(power));
            var suite = trace.Suites[0];
            TestAssert.True(suite.WorkerJoined == true);
            if (scenario == "start")
            {
                AssertIncomplete(trace, run, 1);
                TestAssert.Equal("starting", suite.ThermalStop?.Kind);
                TestAssert.True(suite.SafetyPriority!.Original is null && !suite.Cleanup!.StartAttempted);
                continue;
            }
            TestAssert.True(suite.SafetyPriority is { Applied: ThreadPriority.Highest, Restored: ThreadPriority.AboveNormal });
            if (scenario is "atLimit" or "overLimit")
                TestAssert.Equal(scenario == "atLimit" ? 1_000_000L : 1_000_001L,
                    suite.SafetyCheckTimings[2].DecisionTimestamp!.Value - suite.TemperatureChecks[1].Call!.BeforeTimestamp);
            if (scenario == "atLimit")
            {
                TestAssert.Equal("capture_completed", trace.Status);
                continue;
            }
            AssertSingleSuiteStoppedAndCleaned(trace, run);
            if (scenario == "instant") TestAssert.Equal("instant", suite.ThermalStop?.Kind);
            if (scenario == "sustained") TestAssert.True(suite.ThermalStop is { Kind: "sustained", ObservedDurationMilliseconds: 10000 });
            if (scenario == "stale") TestAssert.True(suite.Error!.Contains("样本已过期"));
            if (scenario == "overLimit") TestAssert.True(suite.Error!.Contains("温控检查间隔超限"));
        }
    }

    private static async Task BlenderPriorityReportsChangeFailures()
    {
        foreach (int power in RaisedPowers)
        foreach (var fault in new[] { "set", "readback", "restore", "restoreAndCancel" })
        {
            using var run = new TestRun { FullCpu = true, ConfirmedProfile = "游戏" };
            using var cancel = new CancellationTokenSource();
            run.Process.Observe = stage =>
            {
                if (stage != "start") return;
                run.Trace!.Suites.Single().SafetyPriority!.SetPriority = value =>
                {
                    if (value == ThreadPriority.Highest && fault == "readback") return;
                    Thread.CurrentThread.Priority = value;
                    if (value == ThreadPriority.Highest && fault == "set") throw new IOException("synthetic set failure");
                    if (value == ThreadPriority.AboveNormal && fault.StartsWith("restore", StringComparison.Ordinal))
                        throw new IOException("synthetic restore failure");
                };
            };
            if (fault == "restoreAndCancel") run.Wait = (_, _) => { cancel.Cancel(); return true; };
            var trace = await run.ExecuteAsync(cancel.Token, trace: PriorityTrace(power));
            AssertSingleSuiteStoppedAndCleaned(trace, run);
            var suite = trace.Suites.Single();
            TestAssert.True(suite.WorkerJoined == true && suite.FullEnergy!.SamplingJoined == true);
            var priority = suite.SafetyPriority!;
            if (fault is "set" or "readback")
            {
                TestAssert.True(priority.ApplyError is not null && priority.Restored == ThreadPriority.AboveNormal);
                TestAssert.Equal(1, suite.TemperatureChecks.Count);
                if (fault == "readback") TestAssert.Equal(ThreadPriority.AboveNormal, priority.Applied);
            }
            else
            {
                TestAssert.True(priority.RestoreError!.Contains("synthetic restore failure") && priority.Restored is null);
                TestAssert.True(trace.Errors.Any(error => error.Contains("synthetic restore failure")));
                TestAssert.Equal(fault == "restoreAndCancel", trace.Cancelled);
                if (trace.Cancelled) TestAssert.True(suite.Error!.Contains(nameof(OperationCanceledException)));
            }
        }
    }
#endif
}
