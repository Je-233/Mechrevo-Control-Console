using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using PerformanceTuner.Core;

namespace PerformanceTuner.App;

public readonly record struct EmiCpuEnergyReading(ulong EnergyPwh, ulong DeviceTime100Ns,
    long ReadStartedTimestamp, long ReadCompletedTimestamp);

public sealed record EmiCpuPowerWindow(EmiCpuEnergyReading Start, EmiCpuEnergyReading End,
    long TimestampFrequency, double AveragePowerW)
{
    internal bool MatchesLocalDuration(TimeProvider time, TimeSpan tolerance)
    {
        var deviceTicks = (decimal)(End.DeviceTime100Ns - Start.DeviceTime100Ns);
        var shortest = time.GetElapsedTime(Start.ReadCompletedTimestamp, End.ReadStartedTimestamp).Ticks;
        var longest = time.GetElapsedTime(Start.ReadStartedTimestamp, End.ReadCompletedTimestamp).Ticks;
        return Math.Max(deviceTicks - shortest, longest - deviceTicks) <= tolerance.Ticks;
    }
}

internal interface IEmiReadDevice : IDisposable
{
    bool TryRead(uint request, byte[] output, out uint bytesReturned, out int win32Error);
}

public sealed class EmiCpuPowerReader : IDisposable
{
    private const string DevicePath = @"\\?\ACPI#GenuineIntel_-_Intel64_Family_6_Model_141_-_11th_Gen_Intel(R)_Core(TM)_i5-11400H_@_2.70GHz#_0#{45bd8344-7ed6-49cf-a440-c276c933b053}";
    private const string PackageChannel = "RAPL_Package0_PKG";
    private const uint GetVersion = 0x224000, GetMetadataSize = 0x224004, GetMetadata = 0x224008, GetMeasurement = 0x22400C;
    private const int MetadataHeaderSize = 68, ChannelHeaderSize = 6, MeasurementSize = 16;
    private readonly IEmiReadDevice _device;
    private readonly TimeProvider _time;
    private readonly int _packageOffset;
    private readonly byte[] _output;
    private EmiCpuEnergyReading? _windowStart;
    private bool _disposed;

    private EmiCpuPowerReader(IEmiReadDevice device, TimeProvider time, int channelCount, int packageIndex)
    {
        _device = device;
        _time = time;
        _output = new byte[channelCount * MeasurementSize];
        _packageOffset = packageIndex * MeasurementSize;
    }

    public static HardwareResult<EmiCpuPowerReader> Open()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            return new(ControlStatus.Unavailable, Reason: "EMI 读取组件适用于已验证的 Windows x64 环境。");

        const uint genericRead = 0x80000000;
        var handle = CreateFileW(DevicePath, genericRead, FileShare.Read | FileShare.Write, 0, FileMode.Open, 0, 0);
        if (handle.IsInvalid)
        {
            var error = Marshal.GetLastPInvokeError();
            handle.Dispose();
            return new(ControlStatus.Unavailable, Reason: $"打开 CPU 能耗接口失败（Win32 {error}）。");
        }
        return Open(new NativeEmiReadDevice(handle), TimeProvider.System);
    }

    internal static HardwareResult<EmiCpuPowerReader> Open(IEmiReadDevice device, TimeProvider time)
    {
        EmiCpuPowerReader? reader = null;
        try
        {
            var version = new byte[sizeof(ushort)];
            var problem = ReadProblem(device, GetVersion, version);
            if (problem is not null) return new(ControlStatus.Unavailable, Reason: problem);
            if (BinaryPrimitives.ReadUInt16LittleEndian(version) != 2)
                return new(ControlStatus.Unavailable, Reason: "CPU 能耗接口需要已验证的 EMI V2 格式。");

            var size = new byte[sizeof(uint)];
            problem = ReadProblem(device, GetMetadataSize, size);
            if (problem is not null) return new(ControlStatus.Unavailable, Reason: problem);
            var metadataSize = BinaryPrimitives.ReadUInt32LittleEndian(size);
            if (metadataSize < MetadataHeaderSize || metadataSize > 1024 * 1024)
                return new(ControlStatus.Unavailable, Reason: "CPU 能耗通道元数据长度超出范围。");

            var metadata = new byte[metadataSize];
            problem = ReadProblem(device, GetMetadata, metadata);
            if (problem is not null) return new(ControlStatus.Unavailable, Reason: problem);

            var channelCount = BinaryPrimitives.ReadUInt16LittleEndian(metadata.AsSpan(MetadataHeaderSize - sizeof(ushort)));
            var remaining = metadata.AsSpan(MetadataHeaderSize);
            if (channelCount == 0 || channelCount > remaining.Length / (ChannelHeaderSize + sizeof(char)))
                return new(ControlStatus.Unavailable, Reason: "CPU 能耗接口通道数无效。");

            var packageIndex = -1;
            for (var i = 0; i < channelCount; i++)
            {
                if (remaining.Length < ChannelHeaderSize)
                    return new(ControlStatus.Unavailable, Reason: "CPU 能耗通道描述缺少数据。");
                var nameSize = BinaryPrimitives.ReadUInt16LittleEndian(remaining[sizeof(uint)..]);
                var unit = BinaryPrimitives.ReadUInt32LittleEndian(remaining);
                remaining = remaining[ChannelHeaderSize..];
                if (nameSize < sizeof(char) || nameSize % sizeof(char) != 0 || nameSize > remaining.Length
                    || BinaryPrimitives.ReadUInt16LittleEndian(remaining[(nameSize - sizeof(char))..]) != 0)
                    return new(ControlStatus.Unavailable, Reason: "CPU 能耗通道名称格式无效。");
                var name = Encoding.Unicode.GetString(remaining[..nameSize]);
                remaining = remaining[nameSize..];

                if (!name.AsSpan(0, name.IndexOf('\0')).SequenceEqual(PackageChannel)) continue;
                if (packageIndex >= 0 || unit != 0)
                    return new(ControlStatus.Unavailable, Reason: "CPU 封装能耗通道重复或计量单位无效。");
                packageIndex = i;
            }
            if (packageIndex < 0)
                return new(ControlStatus.Unavailable, Reason: $"缺少 CPU 封装通道 {PackageChannel}。");

            reader = new(device, time, channelCount, packageIndex);
            return new(ControlStatus.Success, reader);
        }
        finally
        {
            if (reader is null) device.Dispose();
        }
    }

    public ControlResult BeginWindow()
        => BeginWindow(out _);

    internal ControlResult BeginWindow(out EmiCpuEnergyReading? startReading)
    {
        startReading = null;
        if (_disposed) return new(ControlStatus.Unavailable, "CPU 功耗读取会话已关闭。");
        if (_windowStart.HasValue) return new(ControlStatus.Conflict, "CPU 功耗测量窗口已开始。");
        var problem = ReadEnergy(out var reading);
        if (problem is not null) return new(ControlStatus.Failed, problem);
        _windowStart = reading;
        startReading = reading;
        return new(ControlStatus.Success);
    }

    public HardwareResult<EmiCpuPowerWindow> EndWindow()
        => EndWindow(out _);

    internal HardwareResult<EmiCpuEnergyReading> ReadSnapshot()
    {
        if (_disposed) return new(ControlStatus.Unavailable, Reason: "CPU 功耗读取会话已关闭。");
        var problem = ReadEnergy(out var reading);
        return problem is null ? new(ControlStatus.Success, reading) : new(ControlStatus.Failed, Reason: problem);
    }

    internal HardwareResult<EmiCpuPowerWindow> EndWindow(out EmiCpuEnergyReading? endReading)
    {
        endReading = null;
        if (_windowStart is not { } start)
            return new(ControlStatus.Unavailable, Reason: "CPU 功耗测量窗口尚未开始。");
        _windowStart = null;
        var problem = ReadEnergy(out var end);
        if (problem is not null) return new(ControlStatus.Failed, Reason: problem);
        endReading = end;
        if (end.EnergyPwh <= start.EnergyPwh || end.DeviceTime100Ns <= start.DeviceTime100Ns)
            return new(ControlStatus.Failed, Reason: "CPU 封装能量或设备测量时间未递增。");

        var joules = (end.EnergyPwh - start.EnergyPwh) * 3.6e-9;
        var seconds = (end.DeviceTime100Ns - start.DeviceTime100Ns) * 1e-7;
        return new(ControlStatus.Success, new(start, end, _time.TimestampFrequency, joules / seconds));
    }

    private string? ReadEnergy(out EmiCpuEnergyReading reading)
    {
        var start = _time.GetTimestamp();
        var problem = ReadProblem(_device, GetMeasurement, _output);
        var end = _time.GetTimestamp();
        if (problem is not null)
        {
            reading = default;
            return problem;
        }
        var package = _output.AsSpan(_packageOffset, MeasurementSize);
        reading = new(BinaryPrimitives.ReadUInt64LittleEndian(package),
            BinaryPrimitives.ReadUInt64LittleEndian(package[sizeof(ulong)..]), start, end);
        return null;
    }

    private static string? ReadProblem(IEmiReadDevice device, uint request, byte[] output)
    {
        if (!device.TryRead(request, output, out var returned, out var error))
            return $"EMI 读取 0x{request:X} 失败（Win32 {error}）。";
        return returned == output.Length ? null : $"EMI 读取 0x{request:X} 返回 {returned} 字节，需要 {output.Length} 字节。";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _windowStart = null;
        _device.Dispose();
    }

    private sealed class NativeEmiReadDevice(SafeFileHandle handle) : IEmiReadDevice
    {
        public bool TryRead(uint request, byte[] output, out uint bytesReturned, out int win32Error)
        {
            var success = DeviceIoControl(handle, request, 0, 0, output, (uint)output.Length, out bytesReturned, 0);
            win32Error = success ? 0 : Marshal.GetLastPInvokeError();
            return success;
        }

        public void Dispose() => handle.Dispose();
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern SafeFileHandle CreateFileW(string path, uint desiredAccess, FileShare share,
        nint securityAttributes, FileMode creationDisposition, uint flags, nint templateFile);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle handle, uint request, nint input, uint inputSize,
        [Out] byte[] output, uint outputSize, out uint bytesReturned, nint overlapped);
}
