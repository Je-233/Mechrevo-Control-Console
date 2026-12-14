using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.Core;
using static PerformanceTuner.Core.Tests.GcuDiagnosticHistoryTests;

namespace PerformanceTuner.Core.Tests;

internal static class GcuFullCpuHistoryTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(GcuFullCpuHistoryBindsV4WithoutChangingLegacyReader), () => GcuFullCpuHistoryBindsV4WithoutChangingLegacyReader().GetAwaiter().GetResult()),
        (nameof(GcuFullCpuHistoryRejectsMixedOrIncompleteEvidence), () => GcuFullCpuHistoryRejectsMixedOrIncompleteEvidence().GetAwaiter().GetResult()),
        (nameof(GcuFullCpuRecoveryKeepsOriginalFailure), () => GcuFullCpuRecoveryKeepsOriginalFailure().GetAwaiter().GetResult())
    };

    internal static Files Full(int power, bool failed = false, string? root = null)
    {
        var f = GcuMonsterProbeHistoryTests.Probe(power, failed, root);
        var package = GcuFullCpuContractTests.Package(f.Id, power);
        package["files"] = new JsonArray(new JsonObject { ["path"] = "historical-source.ps1", ["sha256"] = new string('A',64) });
        package["runtime"] = new JsonObject { ["powershellVersion"] = "7.5.4", ["framework"] = ".NET 10.0.0", ["processArchitecture"] = "X64" };
        Write(f.PackagePath, package);
        f.Request!["schemaVersion"] = 3; f.Request.AsObject().Remove("diagnosticKind"); f.Request["measurementKind"] = $"cpu_gaming{power}_4w3s_v1";
        f.Request["packageSha256"] = Hash(f.PackagePath); f.WriteRequest();
        Write(f.Run("cpu-worker-started.once"), new { schemaVersion=1, runId=f.Id, captureId=f.Capture, requestSha256=Hash(f.Run("cpu-request.json")) });
        f.Worker!["schemaVersion"] = 3; f.Worker.AsObject().Remove("diagnosticKind"); f.Worker.AsObject().Remove("diagnosticUsable"); f.Worker.AsObject().Remove("stopReason");
        f.Worker["measurementKind"] = $"cpu_gaming{power}_4w3s_v1"; f.Worker["packageSha256"] = Hash(f.PackagePath); f.Worker["requestSha256"] = Hash(f.Run("cpu-request.json"));
        f.Worker["measurementCompleted"] = !failed; f.Worker["cancelled"] = failed;
        f.Result["status"] = failed ? "failed" : "diagnostic_completed";
        f.Result["work"]!["measurementCompleted"] = !failed; f.Result["work"]!["cancelled"] = failed;
        f.Result["work"]!.AsObject().Remove("diagnosticUsable"); f.Result["work"]!.AsObject().Remove("stopReason");
        f.WriteCompleteManifest(m => {
            var trace=m["captureTrace"]!; var stage=trace["stageContext"]!;
            stage["measurementKind"]=$"cpu_gaming{power}_4w3s_v1"; stage["workloadId"]=$"blender-cpu-5.2.0-full-{power}w-4w3s-v1";
            stage["requestedPowerLimitW"]=power;
            if(failed) { trace["status"]="capture_incomplete"; trace["summary"]=null; trace["cancelled"]=true; }
        });
        Save(f);
        return f;
    }
    internal static void Save(Files f)
    {
        f.Worker!["manifestSha256"] = Hash(f.Manifest!); f.WriteWorker(); f.SaveCompletion();
        var summary=Read(f.Run("cpu-diagnostic.json"));summary["schemaVersion"]=3;summary["measurementKind"]=f.Request!["measurementKind"]!.DeepClone();
        Write(f.Run("cpu-diagnostic.json"),summary);
    }
    private static Task<GcuFullCpuReadResult> ReadFull(Files f, int power) => GcuDiagnosticHistory.ReadFullCpuAsync(f.Root,f.Id,Hash(f.PackagePath),
        power==60?GcuFullCpuKind.Gaming60:GcuFullCpuKind.Gaming75,CancellationToken.None);

    private static async Task GcuFullCpuHistoryBindsV4WithoutChangingLegacyReader()
    {
        string? fingerprint=null;
        foreach(int power in new[]{60,75})
        {
            var f=Full(power);
            TestAssert.True(await f.Check() is null);
            var read=await ReadFull(f,power);
            TestAssert.True(read.Cpu.Validation.CpuComplete && read.Cpu.Validation.RecoverySafe);
            TestAssert.Equal(power,read.Identity.Power);TestAssert.Equal(64,read.InputFingerprint.Length);
            if(fingerprint is not null) TestAssert.Equal(fingerprint,read.InputFingerprint);
            fingerprint=read.InputFingerprint;
            TestAssert.True(!(await GcuDiagnosticHistory.ReadCpuAsync(f.Root,f.Id,Hash(f.PackagePath),CancellationToken.None)).Validation.CpuComplete);
            TestAssert.True(!(await ReadFull(f,power==60?75:60)).Cpu.Validation.CpuComplete);
        }
        var old=Files.Completed();old.WriteCompleteManifest();
        TestAssert.True((await GcuDiagnosticHistory.ReadCpuAsync(old.Root,old.Id,Hash(old.PackagePath),CancellationToken.None)).Validation.CpuComplete);
    }
    private static async Task GcuFullCpuHistoryRejectsMixedOrIncompleteEvidence()
    {
        foreach(string fault in new[]{"workerKind","summaryKind","requestPower","partial","cleanup","manifestHash","workerVersion"})
        {
            var f=Full(60); TestAssert.True((await ReadFull(f,60)).Cpu.Validation.CpuComplete);
            if(fault=="workerKind")f.Worker!["measurementKind"]="cpu_gaming75_4w3s_v1";
            if(fault=="workerVersion")f.Worker!["schemaVersion"]=1;
            if(fault is "requestPower" or "partial" or "cleanup")
            {
                var m=Read(f.Manifest!);var trace=m["captureTrace"]!;
                if(fault=="requestPower")trace["stageContext"]!["requestedPowerLimitW"]=75;
                if(fault=="partial")trace["suites"]!.AsArray().RemoveAt(6);
                if(fault=="cleanup")trace["cleanup"]!["captureReturned"]=false;
                Write(f.Manifest!,m);
            }
            Save(f);
            if(fault=="manifestHash")File.AppendAllText(f.Manifest!," ");
            if(fault=="summaryKind"){var s=Read(f.Run("cpu-diagnostic.json"));s["measurementKind"]="cpu_gaming75_4w3s_v1";Write(f.Run("cpu-diagnostic.json"),s);}
            TestAssert.True(!(await ReadFull(f,60)).Cpu.Validation.CpuComplete);
        }
    }
    private static async Task GcuFullCpuRecoveryKeepsOriginalFailure()
    {
        var exports=new JsonArray();
        foreach(int power in new[]{60,75})
        {
            var f=Full(power,true);TestAssert.True(await f.Check() is not null);
            // Export the failed, not-yet-recovered source for PowerShell's raw-byte parser.
            exports.Add(new JsonObject{["root"]=f.Root,["runId"]=f.Id.ToString("D"),["power"]=power});
            var r=new GcuRecoveryHistoryTests.RecoveryFiles(f,schema:2);r.Complete();
            TestAssert.True(await f.Check() is null);
            var read=await ReadFull(f,power);
            TestAssert.True(read.Cpu.Validation.RecoverySafe && !read.Cpu.Validation.CpuComplete);
            TestAssert.Equal("failed",Read(f.Run("completion.json"))["value"]!["status"]!.GetValue<string>());
            TestAssert.Equal("unconfirmed",read.Cpu.Stage.OriginalRecovery);
        }
        string path=TestData.WorkspacePath(".tools/gcu-full-cpu-implementation-20261211/recovery-fixtures.json");
        File.WriteAllText(path,exports.ToJsonString());
    }
}
