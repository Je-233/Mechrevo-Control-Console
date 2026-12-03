using System.Diagnostics;
using System.Text;
using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.App;

public sealed record DevModeSwitchResult(bool RequestSent, OperatingMode? ServiceMode, OperatingMode? FirmwareMode, string Code)
{
    public bool IsVerifiedFor(OperatingMode requested) =>
        Code == "verified" && RequestSent &&
        requested is OperatingMode.Office or OperatingMode.Gaming or OperatingMode.Turbo &&
        ServiceMode == requested && FirmwareMode == requested;

    public string Message
    {
        get
        {
            if (ServiceMode is OperatingMode mode && IsVerifiedFor(mode))
                return "服务与固件风扇模式均已读回确认。";
            var reason = Code switch
            {
                "unconfigured" => "Dev 切档入口未配置或配置无效。",
                "requires_admin" => "需要管理员权限。",
                "official_ui_open" => "请先关闭官方控制台窗口。",
                "client_conflict" => "存在活动客户端冲突。",
                "source_mismatch" => "官方组件版本或来源不匹配。",
                "branch_mismatch" => "本机分支不受支持。",
                "service_unavailable" => "官方服务不可用。",
                "authentication_failed" => "官方服务认证失败。",
                "protocol_error" => "返回结果不符合约定。",
                "timeout" => "等待切档结果超时。",
                "hardware_read_failed" => "无法读回固件风扇模式。",
                "state_mismatch" => "请求、服务状态或固件风扇模式未同时确认目标档位。",
                _ => "切档过程出现异常。"
            };
            return (RequestSent ? "切档结果未确认：" : "未发送切档请求：") + reason;
        }
    }
}

public sealed class DevModeSwitchClient(string powerShellPath, string helperPath)
{
    public static DevModeSwitchClient? FromEnvironment()
    {
        var powerShell = Environment.GetEnvironmentVariable("PERFORMANCE_TUNER_GCU_POWERSHELL");
        var helper = Environment.GetEnvironmentVariable("PERFORMANCE_TUNER_GCU_HELPER");
        return powerShell is null && helper is null ? null : new(powerShell ?? "", helper ?? "");
    }

    public async Task<DevModeSwitchResult> SwitchAsync(OperatingMode mode)
    {
        var startInfo = CreateStartInfo(mode);
        if (startInfo is null || !File.Exists(startInfo.FileName) || !File.Exists(startInfo.ArgumentList[4]))
            return new(false, null, null, "unconfigured");

        using var process = new Process { StartInfo = startInfo };
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var started = false;
        try
        {
            started = process.Start();
            if (!started) return new(false, null, null, "unexpected_error");
            var stdout = process.StandardOutput.ReadToEndAsync(deadline.Token);
            var stderr = process.StandardError.ReadToEndAsync(deadline.Token);
            await Task.WhenAll(stdout, stderr, process.WaitForExitAsync(deadline.Token))
                .WaitAsync(deadline.Token).ConfigureAwait(false);
            return ParseResult(await stdout.ConfigureAwait(false), process.ExitCode, mode);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            // helper 可能已经发送请求；超时不能推断硬件没有变化。
            return new(true, null, null, "timeout");
        }
        catch
        {
            return new(started, null, null, "unexpected_error");
        }
        finally
        {
            if (started)
            {
                try { if (!process.HasExited) process.Kill(); }
                catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
            }
        }
    }

    internal ProcessStartInfo? CreateStartInfo(OperatingMode mode)
    {
        var modeArgument = mode switch
        {
            OperatingMode.Office => "Office",
            OperatingMode.Gaming => "Gaming",
            OperatingMode.Turbo => "Turbo",
            _ => null
        };
        if (modeArgument is null || string.IsNullOrWhiteSpace(powerShellPath) || string.IsNullOrWhiteSpace(helperPath))
            return null;
        try
        {
            if (!Path.IsPathFullyQualified(powerShellPath) || !Path.IsPathFullyQualified(helperPath)) return null;
            var executable = Path.GetFullPath(powerShellPath);
            var helper = Path.GetFullPath(helperPath);
            var directory = new DirectoryInfo(Path.GetDirectoryName(helper)!);
            var root = directory.Parent?.Parent?.Parent;
            if (root is null ||
                !string.Equals(directory.Name, "gcu-mode-switch", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(directory.Parent!.Name, "ui-check", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(directory.Parent.Parent!.Name, ".tools", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetExtension(executable), ".exe", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetExtension(helper), ".ps1", StringComparison.OrdinalIgnoreCase))
                return null;
            var info = new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = root.FullName,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            foreach (var argument in new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-File", helper, "-Mode", modeArgument })
                info.ArgumentList.Add(argument);
            return info;
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    internal static DevModeSwitchResult ParseResult(string stdout, int exitCode, OperatingMode requestedMode)
    {
        var invalid = new DevModeSwitchResult(true, null, null, "protocol_error");
        if (stdout.EndsWith('\n'))
        {
            stdout = stdout[..^1];
            if (stdout.EndsWith('\r')) stdout = stdout[..^1];
        }
        if (stdout.Contains('\r') || stdout.Contains('\n')) return invalid;
        try
        {
            using var document = JsonDocument.Parse(stdout);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return invalid;
            var fields = new HashSet<string>(StringComparer.Ordinal);
            string? code = null;
            var requestSent = false;
            OperatingMode? serviceMode = null;
            OperatingMode? firmwareMode = null;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!fields.Add(property.Name)) return invalid;
                var value = property.Value;
                switch (property.Name)
                {
                    case "schemaVersion":
                        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var version) || version != 1)
                            return invalid;
                        break;
                    case "code":
                        if (value.ValueKind != JsonValueKind.String) return invalid;
                        code = value.GetString();
                        if (code is not ("verified" or "unconfigured" or "requires_admin" or "official_ui_open" or
                            "client_conflict" or "source_mismatch" or "branch_mismatch" or "service_unavailable" or
                            "authentication_failed" or "protocol_error" or "timeout" or "hardware_read_failed" or
                            "state_mismatch" or "unexpected_error")) return invalid;
                        break;
                    case "requestSent":
                        if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return invalid;
                        requestSent = value.GetBoolean();
                        break;
                    case "serviceMode":
                    case "firmwareMode":
                        OperatingMode? mode = null;
                        if (value.ValueKind != JsonValueKind.Null)
                        {
                            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number is < 0 or > 2)
                                return invalid;
                            mode = (OperatingMode)number;
                        }
                        if (property.Name == "serviceMode") serviceMode = mode;
                        else firmwareMode = mode;
                        break;
                    default:
                        return invalid;
                }
            }
            if (fields.Count != 5 || (code == "verified" && exitCode != 0)) return invalid;
            var result = new DevModeSwitchResult(requestSent, serviceMode, firmwareMode, code!);
            return code == "verified" && !result.IsVerifiedFor(requestedMode)
                ? result with { Code = "state_mismatch" } : result;
        }
        catch (JsonException)
        {
            return invalid;
        }
    }
}
