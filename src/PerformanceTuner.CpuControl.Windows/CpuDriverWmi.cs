using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace PerformanceTuner.CpuControl.Windows;

internal sealed class CpuDriverWmi : IDisposable
{
    private readonly object _wmi = Marshal.BindToMoniker(@"winmgmts:\\.\root\cimv2");
    private static string ImagePath => Path.Combine(Environment.SystemDirectory, "drivers", CpuDriverIdentity.DriverName + ".sys");

    internal static CpuDriverEvidence Inspect()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("CPU 驱动身份查询需要 Windows x64 进程。");
        using var wmi = new CpuDriverWmi();
        return CpuDriverIdentity.Collect(wmi.Query, ImagePath, HashFile);
    }

    internal static void VerifyFirmware()
    {
        using var wmi = new CpuDriverWmi();
        CpuDriverIdentity.VerifyFirmware(wmi.Query, ImagePath, HashFile);
    }

    private static string HashFile(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file));
    }

    private (int Count, IReadOnlyDictionary<string, object?>? First) Query(string from, string[] fields)
    {
        dynamic rows = ((dynamic)_wmi).ExecQuery($"SELECT {string.Join(", ", fields)} FROM {from}", "WQL", 0);
        try
        {
            int count = (int)rows.Count;
            if (count != 1) return (count, null);
            object row = rows.ItemIndex(0);
            try { return (count, fields.ToDictionary(field => field, field => ReadProperty(row, field))); }
            finally { Marshal.ReleaseComObject(row); }
        }
        finally { Marshal.ReleaseComObject((object)rows); }
    }

    private static object? ReadProperty(object row, string name)
    {
        // Dynamic WMI instance properties previously failed on the second query; read through the property collection.
        dynamic properties = ((dynamic)row).Properties_;
        try
        {
            dynamic property = properties.Item(name, 0);
            try { return (object?)property.Value; }
            finally { Marshal.ReleaseComObject((object)property); }
        }
        finally { Marshal.ReleaseComObject((object)properties); }
    }

    public void Dispose() => Marshal.ReleaseComObject(_wmi);
}
