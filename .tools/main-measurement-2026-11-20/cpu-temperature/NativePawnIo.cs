using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace PerformanceTuner.CpuTemperature;

internal sealed unsafe class NativePawnIo : IPawnIoApi, IDisposable
{
    internal const string ModuleSha256 = "30A5A302283DE1E080DFEE99E686ECA91D7E53E911095CB91A320FB961F1CE12";
    internal const string LibrarySha256 = "D71F62627D66983BB9F5B1C269F27BCD8C1B8A46E794377A6330F84C198F4443";
    private nint _library;
    private readonly OpenCall _open;
    private readonly LoadCall _load;
    private readonly ExecuteCall _execute;
    private readonly CloseCall _close;

    internal NativePawnIo(Func<string, nint> resolve)
    {
        _open = Marshal.GetDelegateForFunctionPointer<OpenCall>(resolve("pawnio_open_nt"));
        _load = Marshal.GetDelegateForFunctionPointer<LoadCall>(resolve("pawnio_load_nt"));
        _execute = Marshal.GetDelegateForFunctionPointer<ExecuteCall>(resolve("pawnio_execute_nt"));
        _close = Marshal.GetDelegateForFunctionPointer<CloseCall>(resolve("pawnio_close_nt"));
    }

    public static byte[] ReadVerifiedModule(string directory) =>
        ReadVerifiedFile(Path.Combine(directory, "deps", "IntelMSR.bin"), ModuleSha256);

    public static NativePawnIo LoadVerified(string directory)
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("Windows x64 is required.");
        string path = Path.GetFullPath(Path.Combine(directory, "deps", "PawnIOLib.dll"));
        ReadVerifiedFile(path, LibrarySha256);
        nint library = LoadLibraryExW(path, 0, 0x1100);
        if (library == 0) throw new Win32Exception(Marshal.GetLastWin32Error(), "Cannot load verified PawnIO SDK.");
        try
        {
            var api = new NativePawnIo(name => NativeLibrary.GetExport(library, name));
            api._library = library;
            return api;
        }
        catch
        {
            NativeLibrary.Free(library);
            throw;
        }
    }

    internal static byte[] ReadVerifiedFile(string path, string expected)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (!string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), expected, StringComparison.Ordinal))
            throw new InvalidDataException($"Unexpected file hash: {Path.GetFileName(path)}");
        return bytes;
    }

    public int Open(out nint handle) => _open(out handle);
    public int Load(nint handle, byte[] module)
    {
        fixed (byte* data = module) return _load(handle, data, (nuint)module.Length);
    }
    public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
    {
        ulong input = msr;
        ulong output = 0;
        nuint count = 0;
        ReadOnlySpan<byte> name = "ioctl_read_msr\0"u8;
        int status;
        fixed (byte* entry = name)
            status = _execute(handle, entry, &input, 1, &output, 1, &count);
        value = output;
        returnedCount = count;
        return status;
    }
    public int Close(nint handle) => _close(handle);
    public void Dispose()
    {
        if (_library == 0) return;
        NativeLibrary.Free(_library);
        _library = 0;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate int OpenCall(out nint handle);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate int LoadCall(nint handle, byte* blob, nuint length);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate int ExecuteCall(nint handle, byte* name, ulong* input, nuint inputCount,
        ulong* output, nuint outputCount, nuint* returnedCount);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate int CloseCall(nint handle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint LoadLibraryExW(string file, nint reserved, uint flags);
}
