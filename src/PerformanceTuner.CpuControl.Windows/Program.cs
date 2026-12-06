using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuControl.Windows;

if (await GcuCpuPackageHost.RunCommandAsync(args) is int gcuExitCode)
    return gcuExitCode;

if (CpuDriverIdentity.RunCommand(args, CpuDriverWmi.Inspect, Console.Out) is int identityExitCode)
    return identityExitCode;

if (await CpuRecoveryReviewHost.RunCommandAsync(args) is int reviewExitCode)
    return reviewExitCode;

if (args is ["--inspect-game-window"])
{
    try { Console.WriteLine(JsonSerializer.Serialize(new OfficialGamePl1Window().Read())); return 0; }
    catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
}
if (args is not ["--game-pl1-stop-check" or "--game-pl1-blender", var run, var pid]
    || !Guid.TryParseExact(run,"N",out Guid runId) || runId == Guid.Empty
    || !int.TryParse(pid,NumberStyles.None,CultureInfo.InvariantCulture,out int parentId) || parentId <= 0) return 2;

try
{
    using var parent=Process.GetProcessById(parentId);
    using var stop=EventWaitHandle.OpenExisting(GamePl1AppStage.StopName(runId));
    using var cancellation=new CancellationTokenSource();
    parent.EnableRaisingEvents=true;
    parent.Exited+=(_,_)=>cancellation.Cancel();
    var wait=ThreadPool.RegisterWaitForSingleObject(stop,(_,_)=>cancellation.Cancel(),null,Timeout.Infinite,true);
    try
    {
        if (parent.HasExited || stop.WaitOne(0)) cancellation.Cancel();
        var result=await BlenderGamePl1Stage.RunAsync(runId,args[0]=="--game-pl1-blender",new OfficialGamePl1Window(),GamePlFirmware.Read,cancellation.Token);
        using var output=new FileStream(BlenderGamePl1Stage.EvidencePath(runId,false),FileMode.CreateNew,FileAccess.Write,FileShare.Read);
        JsonSerializer.Serialize(output,result);output.Flush(true);
        return GamePl1AppStage.ExitCode(result);
    }
    finally {wait.Unregister(null);}
}
catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
