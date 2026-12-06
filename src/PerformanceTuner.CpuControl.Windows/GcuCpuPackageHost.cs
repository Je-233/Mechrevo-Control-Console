using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuControl.Windows;

internal static class GcuCpuPackageHost
{
    internal static bool IsSha(string? text) => text is { Length: 64 } && text.All(Uri.IsHexDigit);
    internal static string SafePath(string path)
    {
        string full = JsonStore.NormalizeWritableWorkspacePath(path);
        if (Path.GetRelativePath(JsonStore.AllowedWorkspaceRoot, full).Contains(':')) throw new IOException("路径不能包含数据流。");
        for (string? part = full; part is not null; part = Path.GetDirectoryName(part))
        {
            try { if (File.GetAttributes(part).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("路径不能经过重解析点。"); }
            catch (FileNotFoundException) { } catch (DirectoryNotFoundException) { }
        }
        return full;
    }
    internal static string Staging(Guid id) => SafePath(Path.Combine(JsonStore.AllowedWorkspaceRoot, "outputs/cpu-gpu/staging", id.ToString("N")));
    internal static string PackagePath(Guid id) => SafePath(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-pl1-control/packages", id.ToString("N"), "package.json"));
    internal static void CheckDeployment()
    {
        string expected = SafePath(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build/g60/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64"));
        if (!string.Equals(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), expected, StringComparison.OrdinalIgnoreCase))
            throw new IOException("后台CPU须使用本次g60构建组的App和助手。");
    }
    internal static ProcessStartInfo PowerShell(Guid id)
    {
        const string executable = @"C:\Program Files\PowerShell\7\pwsh.exe";
        if (!File.Exists(executable)) throw new FileNotFoundException("固定PowerShell宿主不存在。");
        string staging = Staging(id);
        if (!Directory.Exists(staging)) throw new DirectoryNotFoundException("共同启动目录不存在。");
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = JsonStore.AllowedWorkspaceRoot
        };
        foreach (string name in new[] { "TEMP", "TMP", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "DOTNET_CLI_HOME", "XDG_CACHE_HOME", "XDG_CONFIG_HOME" })
            start.Environment[name] = Directory.CreateDirectory(SafePath(Path.Combine(staging, "env", name))).FullName;
        start.Environment["PSModuleAnalysisCachePath"] = SafePath(Path.Combine(staging, "env", "module.cache"));
        start.Environment["DOTNET_ROOT"] = SafePath(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/dotnet"));
        start.Environment["DOTNET_ROOT_X64"] = start.Environment["DOTNET_ROOT"];
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
        start.Environment["DOTNET_MULTILEVEL_LOOKUP"] = "0";
        start.Environment["POWERSHELL_TELEMETRY_OPTOUT"] = "1";
        start.Environment["POWERSHELL_UPDATECHECK"] = "Off";
        foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-File", SafePath(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-pl1-control/Invoke-GcuCpuDiagnostic.ps1")) })
            start.ArgumentList.Add(argument);
        return start;
    }
    internal static async Task<int?> RunCommandAsync(string[] args)
    {
        const string flag = "--gcu-cpu-package";
        if (!args.Contains(flag, StringComparer.Ordinal)) return null;
        if (args is not [flag, var idText, var hash] || !Guid.TryParseExact(idText, "N", out Guid id) || id == Guid.Empty || !IsSha(hash)) return 2;
        if (!OperatingSystem.IsWindows()) return 2;
        GcuCpuHostExit result = new(GcuCpuLaunchState.NotStarted, false, false, null);
        try
        {
            CheckDeployment();
            if (!Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(PackagePath(id)).ConfigureAwait(false))).Equals(hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("CPU包摘要不符。");
            using var stop = EventWaitHandle.OpenExisting(GcuCpuAppStage.StopName(id));
            if (stop.WaitOne(0)) result = result with { Cancelled = true, Error = "CPU启动前已停止。" };
            else
            {
                var start = PowerShell(id);
                start.ArgumentList.Add("-RunPrepared"); start.ArgumentList.Add(id.ToString("D")); start.ArgumentList.Add("-ExpectedSha256"); start.ArgumentList.Add(hash);
                result = result with { LaunchState = GcuCpuLaunchState.Unknown };
                string run = SafePath(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools/gcu-pl1-control/results", id.ToString("N")));
                _ = await RunPowerShellAsync(start, Staging(id), "run", exit => WaitAsync(exit, () => stop.WaitOne(0),
                    () => File.Exists(SafePath(Path.Combine(run, "started.once"))), () =>
                    {
                        using var file = new FileStream(SafePath(Path.Combine(run, "cancel.request")), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                        file.WriteByte(10); file.Flush(true);
                    }, TimeProvider.System)).ConfigureAwait(false);
                bool launched = File.Exists(SafePath(Path.Combine(Path.GetDirectoryName(PackagePath(id))!, "launch.once")));
                result = new(launched ? GcuCpuLaunchState.Launched : GcuCpuLaunchState.NotStarted, true, stop.WaitOne(0), launched ? null : "包或历史检查拒绝，CPU未启动。");
            }
        }
        catch (Exception error) { result = result with { Error = $"后台助手未完成（{error.GetType().Name}）。" }; }
        using (var output = new FileStream(SafePath(Path.Combine(Staging(id), "host-exit.json")), FileMode.CreateNew, FileAccess.Write, FileShare.Read))
        { JsonSerializer.Serialize(output, new { runId = id, packageSha256 = hash, result }); output.Flush(true); }
        return result.Error is null ? 0 : 1;
    }

    internal static async Task<int> RunPowerShellAsync(ProcessStartInfo start, string staging, string label, Func<Task<int>, Task<int>>? wait)
    {
        using var stdout = new FileStream(SafePath(Path.Combine(staging, label + ".stdout.log")), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var stderr = new FileStream(SafePath(Path.Combine(staging, label + ".stderr.log")), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var child = Process.Start(start) ?? throw new IOException("未启动PowerShell。");
        var outTask = child.StandardOutput.BaseStream.CopyToAsync(stdout);
        var errorTask = child.StandardError.BaseStream.CopyToAsync(stderr);
        async Task<int> Exit() { await child.WaitForExitAsync().ConfigureAwait(false); return child.ExitCode; }
        Task<int> exit = Exit();
        try { return await (wait is null ? exit : wait(exit)).ConfigureAwait(false); }
        finally
        {
            await exit.ConfigureAwait(false);
            await Task.WhenAll(outTask, errorTask).ConfigureAwait(false); stdout.Flush(true); stderr.Flush(true);
        }
    }

    internal static async Task<int> WaitAsync(Task<int> processExit, Func<bool> stopRequested, Func<bool> runStarted, Action requestStop, TimeProvider timeProvider)
    {
        bool stopped = false, sent = false;
        Exception? stopError = null;
        while (!processExit.IsCompleted)
        {
            try
            {
                stopped |= stopRequested();
                if (stopped && !sent && runStarted()) { sent = true; requestStop(); }
            }
            catch (Exception error) { stopError ??= error; }
            await Task.WhenAny(processExit, Task.Delay(TimeSpan.FromMilliseconds(100), timeProvider)).ConfigureAwait(false);
        }
        int code = await processExit.ConfigureAwait(false);
        if (stopError is not null) throw new IOException("停止请求未确认；已等待完整进程退出。", stopError);
        return code;
    }
}
