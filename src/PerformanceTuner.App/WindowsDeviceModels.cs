using System.ComponentModel;
using System.Security;
using Microsoft.Win32;
using PerformanceTuner.Core;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.App;

internal static class WindowsDeviceModels
{
    internal static (string? Machine, string? Cpu, string? Gpu, string? Detail) Read(CancellationToken token) =>
        ReadCore(token, ReadSystemProduct, NativeHost.Read, NvmlGpuTelemetryReader.Open);

    internal static (string? Machine, string? Cpu, string? Gpu, string? Detail) ReadCore(CancellationToken token,
        Func<string?> readSystemProduct, Func<HostIdentity> readCpu, Func<HardwareResult<NvmlGpuTelemetryReader>> openGpu)
    {
        var problems = new List<string>(3);
        var machine = ReadModel("整机型号", readSystemProduct);
        var cpu = ReadModel("CPU 型号", () =>
        {
            var host = readCpu();
            if (host.PackageCount != 1)
                throw new InvalidDataException($"检测到 {host.PackageCount} 个物理 CPU 封装，无法用一个 CPUID 品牌串确认型号。");
            return host.Brand;
        });

        ControlResult? gpuClose = null;
        var gpu = ReadModel("GPU 型号", () =>
        {
            var opened = openGpu();
            if (opened.Status != ControlStatus.Success || opened.Value is not { } reader)
                throw new InvalidOperationException(opened.Reason ?? "无法确认测量目标 GPU 的 PCI 身份。");
            try
            {
                token.ThrowIfCancellationRequested();
                var name = reader.ReadDeviceName();
                if (name.Status != ControlStatus.Success)
                    throw new InvalidOperationException(name.Reason ?? "无法取得已核对 GPU 的型号。");
                return name.Value;
            }
            finally { gpuClose = reader.Close(); }
        });
        if (gpuClose is { Status: not ControlStatus.Success })
        {
            gpu = null;
            problems.Add($"GPU 型号：{gpuClose.Reason ?? "NVML 会话关闭失败。"}");
        }

        token.ThrowIfCancellationRequested();
        return (machine, cpu, gpu, problems.Count == 0 ? null : string.Join("；", problems));

        string? ReadModel(string field, Func<string?> read)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var value = read()?.Trim();
                if (!string.IsNullOrEmpty(value) && !value.Any(char.IsControl) && !value.Contains('\uFFFD') &&
                    value.ToUpperInvariant() is not ("UNKNOWN" or "NONE" or "N/A" or "NOT APPLICABLE" or "NOT SPECIFIED" or
                        "DEFAULT STRING" or "SYSTEM PRODUCT NAME" or "TO BE FILLED BY O.E.M." or "TO BE FILLED BY OEM"))
                    return value;
                problems.Add($"{field}：来源未提供有效型号。");
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or
                SecurityException or Win32Exception or NotSupportedException or InvalidOperationException or
                DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
                problems.Add($"{field}：{error.Message}");
            }
            return null;
        }
    }

    private static string? ReadSystemProduct()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("需要 Windows 系统产品信息。");
        using var bios = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS", writable: false);
        return bios?.GetValue("SystemProductName", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
    }
}
