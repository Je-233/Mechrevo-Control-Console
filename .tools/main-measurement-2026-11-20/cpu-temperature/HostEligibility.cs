using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text;

namespace PerformanceTuner.CpuTemperature;

internal sealed record HostIdentity(string Vendor, string Brand, uint Leaf1Eax, uint Leaf6Eax, int PackageCount)
{
    public int Family => (int)((Leaf1Eax >> 8) & 15) == 15
        ? 15 + (int)((Leaf1Eax >> 20) & 255) : (int)((Leaf1Eax >> 8) & 15);
    public int Model => (int)((Leaf1Eax >> 4) & 15)
        | (Family is 6 or 15 ? (int)((Leaf1Eax >> 12) & 240) : 0);
    public bool HasPackageDts => (Leaf6Eax & 64) != 0;

    public string? Rejection => Vendor != "GenuineIntel" || Family != 6 || Model != 0x8D
        || !Brand.Contains("i5-11400H", StringComparison.Ordinal) ? "unexpected_cpu_identity"
        : !HasPackageDts ? "package_dts_not_supported"
        : PackageCount != 1 ? "expected_single_cpu_package" : null;
}

internal static class NativeHost
{
    public static unsafe HostIdentity Read()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64
            || !X86Base.IsSupported)
            throw new PlatformNotSupportedException("Windows x64 is required.");

        var id = X86Base.CpuId(0, 0);
        Span<byte> vendor = stackalloc byte[12];
        BinaryPrimitives.WriteInt32LittleEndian(vendor, id.Ebx);
        BinaryPrimitives.WriteInt32LittleEndian(vendor[4..], id.Edx);
        BinaryPrimitives.WriteInt32LittleEndian(vendor[8..], id.Ecx);
        if (id.Eax < 6 || (uint)X86Base.CpuId(unchecked((int)0x80000000), 0).Eax < 0x80000004)
            throw new InvalidOperationException("CPU identification leaves are unavailable.");
        Span<byte> brand = stackalloc byte[48];
        for (int i = 0; i < 3; i++)
        {
            var part = X86Base.CpuId(unchecked((int)0x80000002) + i, 0);
            BinaryPrimitives.WriteInt32LittleEndian(brand[(i * 16)..], part.Eax);
            BinaryPrimitives.WriteInt32LittleEndian(brand[(i * 16 + 4)..], part.Ebx);
            BinaryPrimitives.WriteInt32LittleEndian(brand[(i * 16 + 8)..], part.Ecx);
            BinaryPrimitives.WriteInt32LittleEndian(brand[(i * 16 + 12)..], part.Edx);
        }

        uint length = 0;
        bool first = GetLogicalProcessorInformationEx(3, null, ref length);
        int error = Marshal.GetLastWin32Error();
        if (first || error != 122 || length == 0)
            throw new Win32Exception(error, "Cannot size processor package topology.");
        byte[] topology = new byte[checked((int)length)];
        fixed (byte* buffer = topology)
            if (!GetLogicalProcessorInformationEx(3, buffer, ref length))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Cannot read processor package topology.");
        return new(Encoding.ASCII.GetString(vendor), Encoding.ASCII.GetString(brand).Trim('\0', ' '),
            (uint)X86Base.CpuId(1, 0).Eax, (uint)X86Base.CpuId(6, 0).Eax,
            CountPackages(topology.AsSpan(0, checked((int)length))));
    }

    internal static int CountPackages(ReadOnlySpan<byte> data)
    {
        int count = 0;
        while (!data.IsEmpty)
        {
            if (data.Length < 8) throw new InvalidDataException("Truncated topology header.");
            uint relation = BinaryPrimitives.ReadUInt32LittleEndian(data);
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
            if (relation != 3 || size < 8 || size > data.Length)
                throw new InvalidDataException("Invalid processor package record.");
            count++;
            data = data[(int)size..];
        }
        return count;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern unsafe bool GetLogicalProcessorInformationEx(int relationship, byte* buffer, ref uint length);
}
