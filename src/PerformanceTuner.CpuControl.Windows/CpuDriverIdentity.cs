using System.IO;
using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuControl.Windows;

internal sealed record CpuDriverEvidence(string DeviceInstanceId, string ServiceName, string InfName,
    string DriverVersion, string SystemImageSha256, string ComponentIdentity);

internal static class CpuDriverIdentity
{
    internal const string DriverName = "UWACPIDriver";
    private const string DriverSha256 = "5B4208D762DAD4FEC1CFC66ADCEA29DBB3644E917BA77944306C390B90CE2A20";

    internal delegate (int Count, IReadOnlyDictionary<string, object?>? First) QueryRows(string from, string[] fields);

    internal static CpuDriverEvidence Collect(QueryRows query, string systemImagePath, Func<string, string> hashFile)
    {
        var digest = ReadServiceImage(query, systemImagePath, hashFile);
        var device = ReadHealthyDevice(query, includeInstance: true);
        if (device["DeviceID"] is not string id || string.IsNullOrWhiteSpace(id))
            throw new InvalidOperationException("CPU 驱动设备缺少实例 ID，无法核对绑定。");

        var literal = id.Replace(@"\", @"\\").Replace("'", @"\'");
        var row = ReadSingle(query, $"Win32_PnPSignedDriver WHERE DeviceID = '{literal}'", "DeviceID", "InfName", "DriverVersion");
        var binding = new InstalledDriverBinding(row["DeviceID"] as string, row["InfName"] as string, row["DriverVersion"] as string);
        var component = InstalledDriverBinding.IdentifyComponent(id, DriverName, digest, [binding])
            ?? throw new InvalidOperationException("无法核实同一 CPU 设备实例的绑定 INF、驱动版本或系统文件摘要。");

        return new(id, DriverName, binding.InfName!, binding.DriverVersion!, digest, component);
    }

    internal static void VerifyFirmware(QueryRows query, string systemImagePath, Func<string, string> hashFile)
    {
        if (ReadServiceImage(query, systemImagePath, hashFile) != DriverSha256)
            throw new InvalidOperationException("CPU 固件驱动的文件摘要与实测版本不符。");
        ReadHealthyDevice(query, includeInstance: false);
    }

    private static IReadOnlyDictionary<string, object?> ReadSingle(QueryRows query, string from, params string[] fields)
    {
        var (count, first) = query(from, fields);
        if (count == 1 && first is not null) return first;
        throw new InvalidOperationException($"{from.Split(' ')[0]} 查询返回 {count} 条记录，无法唯一确认 CPU 驱动或设备。");
    }

    private static string ReadServiceImage(QueryRows query, string image, Func<string, string> hashFile)
    {
        var driver = ReadSingle(query, $"Win32_SystemDriver WHERE Name = '{DriverName}'", "Name", "State", "PathName");
        if (driver["Name"] as string != DriverName || driver["State"] as string != "Running")
            throw new InvalidOperationException("已验证的 CPU 固件驱动未运行。");

        string configured = Environment.ExpandEnvironmentVariables((driver["PathName"] as string ?? "").Trim('"'));
        if (configured.StartsWith(@"\??\", StringComparison.Ordinal)) configured = configured[4..];
        if (!string.Equals(configured, @"\SystemRoot\System32\drivers\" + DriverName + ".sys", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(configured, image, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("CPU 固件驱动的系统文件路径与实测记录不符。");

        return hashFile(image);
    }

    private static IReadOnlyDictionary<string, object?> ReadHealthyDevice(QueryRows query, bool includeInstance)
    {
        var device = ReadSingle(query, $"Win32_PnPEntity WHERE Service = '{DriverName}'", includeInstance
            ? ["Service", "ConfigManagerErrorCode", "HardwareID", "DeviceID"] : ["Service", "ConfigManagerErrorCode", "HardwareID"]);
        if (device["Service"] as string != DriverName || device["ConfigManagerErrorCode"] is not (0 or 0u)
            || device["HardwareID"] is not object[] hardwareIds
            || !Array.Exists(hardwareIds, id => string.Equals(id as string, @"ACPI\INOU0000", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("CPU 固件设备的服务、状态或硬件标识与实测记录不符。");
        return device;
    }

    internal static int? RunCommand(string[] args, Func<CpuDriverEvidence> collect, TextWriter output)
    {
        if (args is not ["--inspect-cpu-driver"]) return null;
        CpuDriverEvidence evidence;
        try { evidence = collect(); }
        catch (Exception error)
        {
            output.WriteLine(JsonSerializer.Serialize(new { Status = "Unavailable", Reason = error.Message }));
            return 1;
        }
        output.WriteLine(JsonSerializer.Serialize(new { Status = "Success", Value = evidence }));
        return 0;
    }
}
