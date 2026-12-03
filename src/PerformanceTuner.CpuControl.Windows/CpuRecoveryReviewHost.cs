using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuControl.Windows;

public static class CpuRecoveryReviewHost
{
    internal const string Command = "--review-game-pl1-recovery";
    internal static string StopName(Guid checkId) => $@"Local\PerformanceTuner.RecoveryReview.{checkId:N}";
    private static readonly JsonSerializerOptions Options = new() { RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true, AllowDuplicateProperties = false,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow };

    private static string DirectoryPath(Guid checkId)
    {
        if (checkId == Guid.Empty) throw new ArgumentException("复核编号不能为空。");
        string path = JsonStore.NormalizeWritableWorkspacePath(Path.Combine(JsonStore.AllowedWorkspaceRoot,
            "outputs", "cpu-gpu", "recovery-attempts", checkId.ToString("D")));
        for (string? current = path; current is not null; current = Path.GetDirectoryName(current))
            if ((Directory.Exists(current) || File.Exists(current)) && File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("复核路径不能经过重解析点。");
        return path;
    }

    public static Task ReviewAsync(CpuRecoveryReviewRequest request, CancellationToken token) => Task.Run(async () =>
    {
        string directory = DirectoryPath(request.CheckId);
        string requestPath = Path.Combine(directory, "request.json"), resultPath = Path.Combine(directory, "result.json");
        byte[] input = await File.ReadAllBytesAsync(requestPath).ConfigureAwait(false);
        if (JsonSerializer.Deserialize<CpuRecoveryReviewRequest>(input, Options) != request || File.Exists(resultPath))
            throw new InvalidDataException("复核请求与本次编号不一致或结果已存在。");
        string inputHash = Convert.ToHexString(SHA256.HashData(input));
        string helperPath = Path.Combine(AppContext.BaseDirectory, "PerformanceTuner.CpuControl.Windows.exe");
        string helperDll = Path.Combine(AppContext.BaseDirectory, "PerformanceTuner.CpuControl.Windows.dll");
        string exeHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(helperPath).ConfigureAwait(false)));
        string dllHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(helperDll).ConfigureAwait(false)));
        using var stop = new EventWaitHandle(false, EventResetMode.ManualReset, StopName(request.CheckId), out bool created);
        if (!created) throw new IOException("复核编号已被使用。");
        using var signal = token.Register(() => stop.Set());
        token.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo(helperPath) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = AppContext.BaseDirectory };
        foreach (var argument in new[] { Command, request.CheckId.ToString("N"), Environment.ProcessId.ToString(CultureInfo.InvariantCulture) }) start.ArgumentList.Add(argument);
        using var child = Process.Start(start) ?? throw new IOException("未启动只读复核助手。");
        await child.WaitForExitAsync().ConfigureAwait(false);
        if (inputHash != Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(requestPath).ConfigureAwait(false)))
            || exeHash != Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(helperPath).ConfigureAwait(false)))
            || dllHash != Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(helperDll).ConfigureAwait(false))))
            throw new IOException("复核期间请求或助手产物已改变。");
        var result = JsonSerializer.Deserialize<CpuRecoveryReviewAttempt>(await File.ReadAllBytesAsync(resultPath).ConfigureAwait(false), Options);
        if (result is null || result.Request != request || child.ExitCode != (CpuRecoveryReview.Passed(result) ? 0 : result.Cancelled ? 10 : 1))
            throw new IOException("只读助手结果与本次请求或退出状态不一致。");
        token.ThrowIfCancellationRequested();
    });

    internal static async Task<int?> RunCommandAsync(string[] args)
    {
        if (args.Length == 0 || args[0] != Command) return null;
        if (args is not [Command, var check, var parent]
            || !Guid.TryParseExact(check, "N", out var checkId) || checkId == Guid.Empty
            || !int.TryParse(parent, NumberStyles.None, CultureInfo.InvariantCulture, out int parentId) || parentId <= 0) return 2;
        try
        {
            string directory = DirectoryPath(checkId);
            var request = JsonSerializer.Deserialize<CpuRecoveryReviewRequest>(await File.ReadAllBytesAsync(Path.Combine(directory, "request.json")), Options)
                ?? throw new JsonException("复核请求为空。");
            if (request.CheckId != checkId || request.RunId == Guid.Empty || request.Baseline != new GamePlValues(80, 80, 165)
                || request.CombinedSha256.Length != 64 || request.CpuSha256.Length != 64) throw new JsonException("复核请求无效。");
            using var parentProcess = Process.GetProcessById(parentId);
            using var stop = EventWaitHandle.OpenExisting(StopName(checkId));
            using var cancellation = new CancellationTokenSource();
            parentProcess.EnableRaisingEvents = true;
            parentProcess.Exited += (_, _) => cancellation.Cancel();
            var wait = ThreadPool.RegisterWaitForSingleObject(stop, (_, _) => cancellation.Cancel(), null, Timeout.Infinite, true);
            try
            {
                if (parentProcess.HasExited || stop.WaitOne(0)) cancellation.Cancel();
                var window = new OfficialGamePl1Window();
                var result = CpuRecoveryReview.Capture(request, window.Read, GamePlFirmware.Read, cancellation.Token);
                using var output = new FileStream(Path.Combine(directory, "result.json"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                JsonSerializer.Serialize(output, result, Options); output.Flush(true);
                return CpuRecoveryReview.Passed(result) ? 0 : result.Cancelled ? 10 : 1;
            }
            finally { wait.Unregister(null); }
        }
        catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
    }
}
