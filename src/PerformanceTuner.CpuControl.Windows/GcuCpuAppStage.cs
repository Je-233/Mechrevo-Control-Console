using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuControl.Windows;

internal sealed record GcuPreparedCpuPackage(Guid RunId, string Sha256);
internal sealed record GcuCpuHostExit(GcuCpuLaunchState LaunchState, bool ProcessExited, bool Cancelled, string? Error);

public static class GcuCpuAppStage
{
    internal static string StopName(Guid id) => $@"Local\PerformanceTuner.GcuApp.Stop.{id:N}";
    public static Task<GcuCpuRunOutcome> RunAsync(Guid runId, Action<string> progress, CancellationToken token) => Task.Run(() =>
        RunCoreAsync(runId, progress, token, PrepareAsync, VerifyAsync, LaunchAsync,
            package => GcuDiagnosticHistory.ReadCpuAsync(JsonStore.AllowedWorkspaceRoot, package.RunId, package.Sha256, CancellationToken.None)));

    internal static async Task<GcuCpuRunOutcome> RunCoreAsync(Guid runId, Action<string> progress, CancellationToken token,
        Func<Guid, Task<GcuPreparedCpuPackage>> prepare,
        Func<GcuPreparedCpuPackage, Task<bool>> verify,
        Func<GcuPreparedCpuPackage, CancellationToken, Task<GcuCpuHostExit>> launch,
        Func<GcuPreparedCpuPackage, Task<GcuCpuReadResult>> read)
    {
        GcuPreparedCpuPackage? package = null;
        var state = GcuCpuLaunchState.NotStarted;
        bool exited = false;
        try
        {
            if (runId == Guid.Empty) throw new ArgumentException("CPU运行编号不能为空。");
            token.ThrowIfCancellationRequested();
            progress("正在准备CPU固定包。");
            package = await prepare(runId).ConfigureAwait(false);
            if (package.RunId != runId || !GcuCpuPackageHost.IsSha(package.Sha256)) throw new InvalidDataException("准备包身份无效。");
            token.ThrowIfCancellationRequested();
            progress("正在核对已固定的测量输入；核验通过后才请求管理员确认。");
            bool verified = await verify(package).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (!verified) return Failure("固定输入核验未通过，后台CPU未启动，请保留本轮核验记录。");
            progress("正在启动后台CPU测量；停止后将等待清理与恢复。");
            state = GcuCpuLaunchState.Unknown;
            var host = await launch(package, token).ConfigureAwait(false);
            state = host.LaunchState; exited = host.ProcessExited;
            if (state == GcuCpuLaunchState.NotStarted) return new(state, exited, host.Cancelled || token.IsCancellationRequested, null, host.Error);
            if (!exited) return Failure(host.Error ?? "后台进程退出未确认。", host.Cancelled);
            progress("CPU清理与恢复进程已退出，正在核验原件。");
            var evidence = await read(package).ConfigureAwait(false);
            return new(state, exited, host.Cancelled || token.IsCancellationRequested, evidence, host.Error);
        }
        catch (Win32Exception error) when (error.NativeErrorCode == 1223)
        { return new(GcuCpuLaunchState.NotStarted, false, true, null, "管理员确认已取消，后台CPU未启动。"); }
        catch (OperationCanceledException) when (state == GcuCpuLaunchState.NotStarted && token.IsCancellationRequested)
        { return new(state, false, true, null, "CPU启动前已停止。"); }
        catch (Exception error)
        { return Failure($"后台CPU启动或读取失败（{error.GetType().Name}），请保留本轮原件。"); }

        GcuCpuRunOutcome Failure(string reason, bool cancelled = false)
        {
            GcuCpuReadResult? evidence = state != GcuCpuLaunchState.NotStarted && package is not null
                ? GcuCpuReadResult.Unverified(runId, package.Sha256) : null;
            return new(state, exited, cancelled || token.IsCancellationRequested, evidence, reason);
        }
    }

    private static async Task<GcuPreparedCpuPackage> PrepareAsync(Guid id)
    {
        GcuCpuPackageHost.CheckDeployment();
        string staging = GcuCpuPackageHost.Staging(id);
        var start = GcuCpuPackageHost.PowerShell(id);
        start.ArgumentList.Add("-Prepare"); start.ArgumentList.Add("-PackageId"); start.ArgumentList.Add(id.ToString("D"));
        int code = await GcuCpuPackageHost.RunPowerShellAsync(start, staging, "prepare", null).ConfigureAwait(false);
        if (code != 0) throw new IOException("CPU固定包准备失败。");
        using var response = JsonDocument.Parse(await File.ReadAllTextAsync(GcuCpuPackageHost.SafePath(Path.Combine(staging, "prepare.stdout.log"))).ConfigureAwait(false));
        var prepared = response.RootElement;
        string expectedPath = GcuCpuPackageHost.PackagePath(id);
        if (prepared.GetProperty("status").GetString() != "prepared" || prepared.GetProperty("executed").GetBoolean()
            || prepared.GetProperty("packageId").GetGuid() != id || !string.Equals(Path.GetFullPath(prepared.GetProperty("path").GetString()!), expectedPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("准备包响应身份无效。");
        string hash = prepared.GetProperty("sha256").GetString()!;
        if (!GcuCpuPackageHost.IsSha(hash) || Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(expectedPath).ConfigureAwait(false))) != hash)
            throw new InvalidDataException("准备包摘要不符。");
        string descriptor = GcuCpuPackageHost.SafePath(Path.Combine(staging, "start.json"));
        using var original = JsonDocument.Parse(await File.ReadAllBytesAsync(descriptor).ConfigureAwait(false));
        if (original.RootElement.GetProperty("schemaVersion").GetInt32() != 1 || original.RootElement.GetProperty("kind").GetString() != "gcu_joint_start"
            || original.RootElement.GetProperty("runId").GetGuid() != id) throw new InvalidDataException("共同启动描述不属于本轮。");
        string pending = GcuCpuPackageHost.SafePath(descriptor + ".pending");
        using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(file, new { schemaVersion = 1, kind = "gcu_joint_start", runId = id, packageSha256 = hash }); file.Flush(true);
        }
        File.Move(pending, descriptor, overwrite: true);
        return new(id, hash);
    }

    private static async Task<bool> VerifyAsync(GcuPreparedCpuPackage package)
    {
        string staging = GcuCpuPackageHost.Staging(package.RunId);
        var start = GcuCpuPackageHost.PowerShell(package.RunId);
        start.ArgumentList.Add("-VerifyPrepared"); start.ArgumentList.Add(package.RunId.ToString("D"));
        start.ArgumentList.Add("-ExpectedSha256"); start.ArgumentList.Add(package.Sha256);
        int code = await GcuCpuPackageHost.RunPowerShellAsync(start, staging, "verify", null).ConfigureAwait(false);
        if (code != 0) return false;
        using var response = JsonDocument.Parse(await File.ReadAllBytesAsync(GcuCpuPackageHost.SafePath(Path.Combine(staging, "verify.stdout.log"))).ConfigureAwait(false));
        var receipt = response.RootElement;
        Guid baselineId = receipt.GetProperty("baselinePackageId").GetGuid();
        return receipt.GetProperty("schemaVersion").GetInt32() == 1 && receipt.GetProperty("status").GetString() == "verified"
            && !receipt.GetProperty("executed").GetBoolean() && receipt.GetProperty("packageId").GetGuid() == package.RunId
            && string.Equals(receipt.GetProperty("sha256").GetString(), package.Sha256, StringComparison.OrdinalIgnoreCase)
            && baselineId != Guid.Empty && baselineId != package.RunId
            && GcuCpuPackageHost.IsSha(receipt.GetProperty("baselineSha256").GetString()) && receipt.GetProperty("inputCount").GetInt32() > 0;
    }

    private static async Task<GcuCpuHostExit> LaunchAsync(GcuPreparedCpuPackage package, CancellationToken token)
    {
        using var stop = new EventWaitHandle(false, EventResetMode.ManualReset, StopName(package.RunId), out bool created);
        if (!created) return new(GcuCpuLaunchState.NotStarted, false, false, "本次停止事件已存在。");
        using var registration = token.Register(() => stop.Set());
        if (token.IsCancellationRequested) return new(GcuCpuLaunchState.NotStarted, false, true, "CPU启动前已停止。");
        var start = new ProcessStartInfo(GcuCpuPackageHost.SafePath(Path.Combine(AppContext.BaseDirectory, "PerformanceTuner.CpuControl.Windows.exe")))
            { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = AppContext.BaseDirectory };
        start.ArgumentList.Add("--gcu-cpu-package"); start.ArgumentList.Add(package.RunId.ToString("N")); start.ArgumentList.Add(package.Sha256);
        using var child = Process.Start(start);
        if (child is null) return new(GcuCpuLaunchState.NotStarted, false, token.IsCancellationRequested, "后台助手未启动。");
        await child.WaitForExitAsync().ConfigureAwait(false);
        string path = GcuCpuPackageHost.SafePath(Path.Combine(GcuCpuPackageHost.Staging(package.RunId), "host-exit.json"));
        using var document = JsonDocument.Parse(await File.ReadAllBytesAsync(path).ConfigureAwait(false));
        var root = document.RootElement;
        if (root.GetProperty("runId").GetGuid() != package.RunId || root.GetProperty("packageSha256").GetString() != package.Sha256)
            throw new InvalidDataException("助手退出记录不属于本次包。");
        return root.GetProperty("result").Deserialize<GcuCpuHostExit>() ?? throw new JsonException("缺少助手退出记录。");
    }
}
