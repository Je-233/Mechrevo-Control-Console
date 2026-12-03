using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using PerformanceTuner.Core;

namespace PerformanceTuner.App;

public sealed record NvmlGpuSample(double PowerW, uint GraphicsClockMHz, uint TemperatureC,
    long ReadStartedTimestamp, long ReadCompletedTimestamp, long TimestampFrequency,
    TimeSpan ApproximatePowerAveragingPeriod);

[StructLayout(LayoutKind.Explicit, Size = 68)]
internal struct NvmlPciInfo
{
    [FieldOffset(16)] public uint Domain;
    [FieldOffset(20)] public uint Bus;
    [FieldOffset(24)] public uint Device;
    [FieldOffset(28)] public uint DeviceId;
    [FieldOffset(32)] public uint SubSystemId;
}

internal interface INvmlApi : IDisposable
{
    int Initialize();
    int Shutdown();
    int GetCount(out uint count);
    int GetHandle(uint index, out nint handle);
    int GetPciInfo(nint handle, out NvmlPciInfo pci);
    int GetName(nint handle, byte[] buffer) => 3; // NVML_ERROR_NOT_SUPPORTED
    int GetPower(nint handle, out uint powerMilliwatts);
    int GetClock(nint handle, int clockType, out uint mhz);
    int GetTemperature(nint handle, int sensorType, out uint celsius);
    int GetTemperatureThreshold(nint handle, int thresholdType, out uint celsius)
    {
        celsius = 0;
        return 3;
    }
}

public sealed class NvmlGpuTelemetryReader : IDisposable
{
    internal static readonly TimeSpan PowerAveragingPeriod = TimeSpan.FromSeconds(1);
    private const string LibraryPath = @"C:\Windows\System32\nvml.dll";
    private const string LibrarySha256 = "E1895CF4DC17C1516A092F4D612DC2401B78F5FD88F68E879A3C07056A0E4B16";
    private readonly INvmlApi _api;
    private readonly TimeProvider _time;
    private readonly nint _device;
    private ControlResult? _closeResult;

    private NvmlGpuTelemetryReader(INvmlApi api, TimeProvider time, nint device)
        => (_api, _time, _device) = (api, time, device);

    public static HardwareResult<NvmlGpuTelemetryReader> Open()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            return new(ControlStatus.Unavailable, Reason: "NVML采样仅支持已验证的Windows x64环境。");
        try
        {
            using var file = File.OpenRead(LibraryPath);
            if (Convert.ToHexString(SHA256.HashData(file)) != LibrarySha256)
                return new(ControlStatus.Unavailable, Reason: "NVML库版本变化，需要重新验证后才能采样。");
            var library = NativeLibrary.Load(LibraryPath, typeof(NvmlGpuTelemetryReader).Assembly, DllImportSearchPath.System32);
            return Open(new NvmlNativeApi(library), TimeProvider.System);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DllNotFoundException
            or BadImageFormatException or EntryPointNotFoundException)
        {
            return new(ControlStatus.Unavailable, Reason: $"NVML读取组件不可用：{error.Message}");
        }
    }

    internal static HardwareResult<NvmlGpuTelemetryReader> Open(INvmlApi api, TimeProvider time)
    {
        NvmlGpuTelemetryReader? reader = null;
        var initialized = false;
        int? shutdownStatus = null;
        string? problem;
        nint device = 0;
        try
        {
            var status = api.Initialize();
            initialized = status == 0;
            problem = Error("nvmlInit_v2", status);
            if (problem is null)
            {
                status = api.GetCount(out var count);
                problem = Error("nvmlDeviceGetCount_v2", status)
                    ?? (count == 1 ? null : $"需要唯一一张已验证GPU，当前枚举数量为{count}。");
            }
            if (problem is null)
            {
                status = api.GetHandle(0, out device);
                problem = Error("nvmlDeviceGetHandleByIndex_v2", status)
                    ?? (device != 0 ? null : "NVML返回了空设备句柄。");
            }
            if (problem is null)
            {
                status = api.GetPciInfo(device, out var pci);
                problem = Error("nvmlDeviceGetPciInfo_v3", status);
                if (problem is null && (pci.Domain, pci.Bus, pci.Device, pci.DeviceId, pci.SubSystemId)
                    != (0u, 1u, 0u, 0x25A210DEu, 0x11401D05u))
                    problem = "GPU的PCI身份与已验证设备不匹配。";
            }
            if (problem is null) reader = new(api, time, device);
        }
        finally
        {
            if (reader is null)
            {
                try { if (initialized) shutdownStatus = api.Shutdown(); }
                finally { api.Dispose(); }
            }
        }
        if (reader is not null) return new(ControlStatus.Success, reader);
        if (shutdownStatus is not null and not 0)
            return new(ControlStatus.Failed, Reason: $"{problem} {Error("nvmlShutdown", shutdownStatus.Value)}");
        return new(ControlStatus.Unavailable, Reason: problem);
    }

    public HardwareResult<NvmlGpuSample> Read()
    {
        if (_closeResult is not null) return new(ControlStatus.Unavailable, Reason: "NVML采样会话已关闭。");
        var start = _time.GetTimestamp();
        var powerStatus = _api.GetPower(_device, out var milliwatts);
        var clockStatus = _api.GetClock(_device, 0, out var mhz);
        var temperatureStatus = _api.GetTemperature(_device, 0, out var celsius);
        var end = _time.GetTimestamp();
        var problem = Error("nvmlDeviceGetPowerUsage", powerStatus)
            ?? Error("nvmlDeviceGetClockInfo", clockStatus)
            ?? Error("nvmlDeviceGetTemperature", temperatureStatus);
        if (problem is not null) return new(ControlStatus.Failed, Reason: problem);
        // 调用区间不等于驱动缓存更新时间；本机Ampere功耗是约一秒平均，三项并非同步采样。
        return new(ControlStatus.Success, new(milliwatts / 1000d, mhz, celsius, start, end,
            _time.TimestampFrequency, PowerAveragingPeriod));
    }

    internal HardwareResult<string> ReadDeviceName()
    {
        if (_closeResult is not null) return new(ControlStatus.Unavailable, Reason: "NVML采样会话已关闭。");
        var buffer = new byte[96]; // NVML_DEVICE_NAME_V2_BUFFER_SIZE
        var status = _api.GetName(_device, buffer);
        if (status != 0) return new(ControlStatus.Unavailable, Reason: Error("nvmlDeviceGetName", status));
        var end = Array.IndexOf(buffer, (byte)0);
        if (end <= 0) return new(ControlStatus.Unavailable, Reason: "nvmlDeviceGetName 未返回以零结尾的非空型号。");
        return new(ControlStatus.Success, Encoding.UTF8.GetString(buffer, 0, end));
    }

    internal HardwareResult<uint> ReadSlowdownTemperature()
    {
        if (_closeResult is not null) return new(ControlStatus.Unavailable, Reason: "NVML采样会话已关闭。");
        const int slowdownThreshold = 1;
        var status = _api.GetTemperatureThreshold(_device, slowdownThreshold, out var celsius);
        return status == 0 ? new(ControlStatus.Success, celsius)
            : new(ControlStatus.Unavailable, Reason: Error("nvmlDeviceGetTemperatureThreshold", status));
    }

    public ControlResult Close()
    {
        if (_closeResult is not null) return _closeResult;
        _closeResult = new(ControlStatus.Failed, "NVML关闭结果未确认。");
        try
        {
            var status = _api.Shutdown();
            _closeResult = new(status == 0 ? ControlStatus.Success : ControlStatus.Failed, Error("nvmlShutdown", status));
            return _closeResult;
        }
        finally { _api.Dispose(); }
    }
    public void Dispose() => Close();
    private static string? Error(string name, int status) => status == 0 ? null : $"{name}返回状态码{status}。";

    private sealed class NvmlNativeApi : INvmlApi
    {
        private nint _library;
        private readonly NoArguments _initialize, _shutdown;
        private readonly CountQuery _count;
        private readonly HandleQuery _handle;
        private readonly PciQuery _pci;
        private readonly NameQuery? _name;
        private readonly PowerQuery _power;
        private readonly TypedQuery _clock, _temperature;
        private readonly TypedQuery? _temperatureThreshold;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int NoArguments();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int CountQuery(out uint count);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int HandleQuery(uint index, out nint device);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int PciQuery(nint device, out NvmlPciInfo pci);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int NameQuery(nint device, [Out] byte[] buffer, uint length);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int PowerQuery(nint device, out uint value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int TypedQuery(nint device, int type, out uint value);

        internal NvmlNativeApi(nint library)
        {
            _library = library;
            try
            {
                _initialize = Bind<NoArguments>("nvmlInit_v2");
                _shutdown = Bind<NoArguments>("nvmlShutdown");
                _count = Bind<CountQuery>("nvmlDeviceGetCount_v2");
                _handle = Bind<HandleQuery>("nvmlDeviceGetHandleByIndex_v2");
                _pci = Bind<PciQuery>("nvmlDeviceGetPciInfo_v3");
                if (NativeLibrary.TryGetExport(library, "nvmlDeviceGetName", out var name))
                    _name = Marshal.GetDelegateForFunctionPointer<NameQuery>(name);
                _power = Bind<PowerQuery>("nvmlDeviceGetPowerUsage");
                _clock = Bind<TypedQuery>("nvmlDeviceGetClockInfo");
                _temperature = Bind<TypedQuery>("nvmlDeviceGetTemperature");
                if (NativeLibrary.TryGetExport(library, "nvmlDeviceGetTemperatureThreshold", out var threshold))
                    _temperatureThreshold = Marshal.GetDelegateForFunctionPointer<TypedQuery>(threshold);
            }
            catch { Dispose(); throw; }
        }
        private T Bind<T>(string name) where T : Delegate
            => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(_library, name));
        public int Initialize() => _initialize();
        public int Shutdown() => _shutdown();
        public int GetCount(out uint count) => _count(out count);
        public int GetHandle(uint index, out nint handle) => _handle(index, out handle);
        public int GetPciInfo(nint handle, out NvmlPciInfo pci) => _pci(handle, out pci);
        public int GetName(nint handle, byte[] buffer) => _name is null ? 3 : _name(handle, buffer, (uint)buffer.Length);
        public int GetPower(nint handle, out uint powerMilliwatts) => _power(handle, out powerMilliwatts);
        public int GetClock(nint handle, int clockType, out uint mhz) => _clock(handle, clockType, out mhz);
        public int GetTemperature(nint handle, int sensorType, out uint celsius) => _temperature(handle, sensorType, out celsius);
        public int GetTemperatureThreshold(nint handle, int thresholdType, out uint celsius)
        {
            if (_temperatureThreshold is not null) return _temperatureThreshold(handle, thresholdType, out celsius);
            celsius = 0;
            return 3;
        }
        public void Dispose()
        {
            if (_library == 0) return;
            var library = _library;
            _library = 0;
            NativeLibrary.Free(library);
        }
    }
}
