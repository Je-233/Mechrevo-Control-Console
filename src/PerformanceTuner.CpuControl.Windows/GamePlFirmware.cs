using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using PerformanceTuner.Core;
using PerformanceTuner.Diagnostics;

namespace PerformanceTuner.CpuControl.Windows;

public static class GamePlFirmware
{
    public static GamePlValues Read()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("CPU 固件读回需要 Windows x64 进程。");

        using var identity = WindowsIdentity.GetCurrent();
        if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            throw new UnauthorizedAccessException("CPU 固件读回不可用，当前进程没有管理员权限。");

        try { VerifyDriver(); }
        catch (COMException error) when (error.HResult == unchecked((int)0x80041003)) // WBEM_E_ACCESS_DENIED
        {
            throw new UnauthorizedAccessException("CPU 固件读回不可用，WMI 拒绝查询驱动或设备身份。", error);
        }
        var opened = EcPlNative.Open();
        if (!opened.Success) throw DeviceError("打开设备", opened.Error);

        Exception? readError = null;
        try
        {
            return new GamePlValues(
                Pl1: ReadByte(opened.Handle, 0x783),
                Pl2: ReadByte(opened.Handle, 0x784),
                Pl4: ReadByte(opened.Handle, 0x785));
        }
        catch (Exception error)
        {
            readError = error;
            throw;
        }
        finally
        {
            var closed = EcPlNative.Close(opened.Handle);
            if (!closed.Success)
            {
                var closeError = DeviceError("关闭设备", closed.Error);
                if (readError != null) throw new AggregateException("CPU 固件读取和关闭设备均失败。", readError, closeError);
                throw closeError;
            }
        }
    }

    private static int ReadByte(IntPtr handle, uint address)
    {
        var reply = EcPlNative.Read(handle, address);
        if (!reply.Success) throw DeviceError($"读取 0x{address:X}", reply.Error);
        if (reply.ReturnedBytes != sizeof(uint) || reply.RawValue > byte.MaxValue)
            throw new InvalidDataException($"固件 0x{address:X} 返回 {reply.ReturnedBytes} 字节、原值 0x{reply.RawValue:X8}，无法确认为有效设置值。");
        return (int)reply.RawValue;
    }

    private static Exception DeviceError(string operation, int code)
    {
        var cause = new Win32Exception(code);
        string message = $"CPU 固件读回不可用，{operation}失败（Win32 {code}）。";
        return code == 5 ? new UnauthorizedAccessException(message, cause) : new IOException(message, cause);
    }

    private static void VerifyDriver() => CpuDriverWmi.VerifyFirmware();
}
