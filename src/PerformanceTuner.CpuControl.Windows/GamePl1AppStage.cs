using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.CpuControl.Windows;

public static class GamePl1AppStage
{
    public static string CpuStageWorkloadId => BlenderCpuStage.WorkloadId;
    internal static string StopName(Guid id) => $@"Local\PerformanceTuner.GamePl1.{id:N}";

    public static Task<GamePl1Result> RunAsync(bool withBlender, CancellationToken token) => RunAsync(Guid.NewGuid(), withBlender, token);

    public static Task<GamePl1Result> RunAsync(Guid id, bool withBlender, CancellationToken token) => Task.Run(async () =>
    {
        bool launched = false;
        try
        {
            token.ThrowIfCancellationRequested();
            if (id == Guid.Empty) throw new ArgumentException("CPU 运行编号不能为空。", nameof(id));
            var ui = new OfficialGamePl1Window().Read();
            if (ui.Values != new GamePlValues(80,80,165)) throw new InvalidOperationException("游戏档当前不是 80/80/165 W，未调节。");
            string resultPath = BlenderGamePl1Stage.EvidencePath(id,false);
            using var stop = new EventWaitHandle(false,EventResetMode.ManualReset,StopName(id),out bool created);
            if (!created || File.Exists(resultPath)) throw new IOException("本次检查标识已存在。");
            using var signalStop = token.Register(() => stop.Set());
            var start = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"PerformanceTuner.CpuControl.Windows.exe"))
                { UseShellExecute=true, Verb="runas", WindowStyle=ProcessWindowStyle.Hidden, WorkingDirectory=AppContext.BaseDirectory };
            start.ArgumentList.Add(withBlender ? "--game-pl1-blender" : "--game-pl1-stop-check");
            start.ArgumentList.Add(id.ToString("N")); start.ArgumentList.Add(Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            token.ThrowIfCancellationRequested();
            using var child = Process.Start(start) ?? throw new IOException("未启动 CPU 调节进程。");
            launched = true;
            await child.WaitForExitAsync().ConfigureAwait(false);
            var result = JsonSerializer.Deserialize<GamePl1Result>(await File.ReadAllTextAsync(resultPath).ConfigureAwait(false));
            if (result == null || child.ExitCode != ExitCode(result)) throw new IOException("CPU 调节进程未留下与退出状态相符的恢复结果。");
            if (result.Record is { } record && (record.RunId != id || record.RequestedPowerLimitW != 75
                || record.CaptureId.HasValue != withBlender || record.ResultPath != resultPath))
                throw new IOException("CPU 测量记录与当前运行不一致。");
            return result;
        }
        catch (Win32Exception e) when (!launched && e.NativeErrorCode == 1223) { return new(false,true,false,new(RecoveryStatus.NotAttempted),"管理员确认已取消，未调节。"); }
        catch (OperationCanceledException) when (!launched && token.IsCancellationRequested) { return new(false,true,false,new(RecoveryStatus.NotAttempted),null); }
        catch (Exception e) {return new(false,token.IsCancellationRequested,launched,
            launched ? new(RecoveryStatus.Failed,"未收到完整的恢复记录，请核对官方界面。") : new(RecoveryStatus.NotAttempted), e.Message);}
    });

    internal static int ExitCode(GamePl1Result result) => result.Recovery.Status switch
    {
        RecoveryStatus.Restored => result.Error != null ? 12 : result.Cancelled ? 10 : 0,
        RecoveryStatus.NotAttempted when !result.WriteAttempted => 11,
        RecoveryStatus.Conflict => 14, _ => 15
    };
}
