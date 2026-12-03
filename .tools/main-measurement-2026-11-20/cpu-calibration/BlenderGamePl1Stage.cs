using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

public static class BlenderGamePl1Stage
{
    internal static async Task<GamePl1Result> RunControlledAsync(Guid runId, Guid? captureId, IGamePl1Window window,
        Func<GamePlValues> readFirmware, Func<GamePl1SettingsEvidence,CancellationToken,Action<GamePl1Measurement?>,Task> work,
        Action<GamePl1Observation> record, CancellationToken token, TimeProvider? timeProvider = null)
    {
        var observations = new List<GamePl1Observation>();
        GamePl1SettingsEvidence? settings = null;
        GamePl1Measurement? measurement = null;
        var result = await new GamePl1Control(window,readFirmware,timeProvider).RunAsync(async t =>
        {
            settings = new(observations[0],observations.Last(o => o.Phase == "applied"));
            await work(settings,t,value=>measurement=value).ConfigureAwait(false);
            t.ThrowIfCancellationRequested();
            if (captureId.HasValue && (measurement is null || measurement.Status != "capture_completed"
                || measurement.Cancelled || measurement.Errors.Count != 0))
                throw new InvalidOperationException("Blender CPU 测量未完成；部分数据已保留。");
        }, entry => { observations.Add(entry); record(entry); },token).ConfigureAwait(false);
        if (settings is null && observations.LastOrDefault(o => o.Phase == "applied") is { } applied)
            settings = new(observations[0],applied);
        return result with { Record = new(runId,captureId,75,settings,observations.ToArray(),measurement,EvidencePath(runId,false)) };
    }

    internal static GamePl1Measurement Summarize(BlenderOpenDataCaptureTrace trace, string? manifest) =>
        new(trace.Status,trace.Cancelled,manifest,trace.Suites.Select(suite =>
            new GamePl1RoundMeasurement(suite.Phase,suite.Index,suite.Status,suite.TotalSamplesPerMinute,
                suite.AveragePackagePowerW,suite.MeanTemperatureCelsius,suite.MaximumTemperatureCelsius,
                suite.Scenes.Select(scene=>scene.Scene).Concat(suite.RenderWindows?.Select(window=>window.Scene)
                    .OfType<string>() ?? []).Distinct(StringComparer.Ordinal).Select(scene =>
                {
                    var score = suite.Scenes.FirstOrDefault(value=>value.Scene == scene);
                    var render = suite.RenderWindows?.FirstOrDefault(value=>value.Scene == scene);
                    return new GamePl1SceneMeasurement(scene,score?.SamplesPerMinute,render?.AveragePackagePowerW,render?.Status)
                        { ScoreTiming = score?.ScoreTiming };
                }).ToArray()) { ThermalStop = suite.ThermalStop }).ToArray(),
            trace.Status == "capture_completed" && !trace.Cancelled && trace.Errors.Count == 0
                ? trace.Summary?.SuiteTotals.MeanSamplesPerMinute : null,trace.Errors.ToArray())
        { ThermalPolicy = trace.ThermalPolicy };

    public static string EvidencePath(Guid runId, bool journal) => CheckedPath($"game-pl1-{runId:N}.{(journal ? "jsonl" : "json")}");
    private static string CheckedPath(string name) => BlenderPaths.Check(JsonStore.AllowedWorkspaceRoot,
        Path.Combine(BlenderPaths.CacheDirectory(JsonStore.AllowedWorkspaceRoot), "results", name), BlenderPaths.IsLink);

    public static async Task<GamePl1Result> RunAsync(Guid runId, bool withBlender, IGamePl1Window window,
        Func<GamePlValues> readFirmware, CancellationToken token)
    {
        GamePl1Result? result = null;
        bool enteredControl = false;
        try
        {
            token.ThrowIfCancellationRequested();
            var path = EvidencePath(runId, true);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var lease = new FileStream(CheckedPath("game-pl1-session.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);
            using var journal = new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read);
            void Log(object info) { JsonSerializer.Serialize(journal,info); journal.WriteByte(10); journal.Flush(true); }
            if (NativeHost.Read().Rejection is { } reason) throw new InvalidOperationException(reason);
            if (!CpuCalibrationEntry.OnAc()) throw new InvalidOperationException("需要交流供电，未调节功耗。");
            Guid? captureId = withBlender ? Guid.NewGuid() : null;
            Log(new {runId, mode="游戏模式 - Profile-1", withBlender, captureId, formalEligible=false});
            enteredControl = true;
            result = await RunControlledAsync(runId,captureId,window,readFirmware,async (settings,t,save) =>
            {
                if (captureId is not { } id) { await Task.Delay(TimeSpan.FromSeconds(30),t).ConfigureAwait(false); return; }
                int code = BlenderOpenDataCaptureEntry.RunGaming75(runId,id,settings,
                    (trace,manifest)=>save(Summarize(trace,manifest)),t);
                t.ThrowIfCancellationRequested();
                if (code != 0) throw new InvalidOperationException("Blender CPU 阶段未完成，详细结果已留在本次采集目录。");
            }, entry=>Log(entry),token).ConfigureAwait(false);
            Log(result);
            return result;
        }
        catch (OperationCanceledException) when (!enteredControl && token.IsCancellationRequested)
        { return new(false,true,false,new(RecoveryStatus.NotAttempted),null); }
        catch (Exception e) when (!enteredControl)
        { return new(false,token.IsCancellationRequested,false,new(RecoveryStatus.NotAttempted),e.Message); }
        // A journal flush or close must not erase an already observed recovery; an unknown result propagates to the parent.
        catch (Exception e) when (result != null)
        { return result with { Error=$"{result.Error} 保存收尾记录失败：{e.Message}".Trim() }; }
    }
}
