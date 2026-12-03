using System;
using System.Runtime.InteropServices;

namespace PerformanceTuner.Diagnostics
{
    public sealed class EcPlCall
    {
        public bool Success { get; set; }
        public IntPtr Handle { get; set; }
        public uint RawValue { get; set; }
        public uint ReturnedBytes { get; set; }
        public int Error { get; set; }
    }

    public static class EcPlNative
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(string name, uint access, uint share,
            IntPtr security, uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeviceIoControl(IntPtr handle, uint code, ref uint input,
            uint inputSize, out uint output, uint outputSize, out uint returned, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        public static EcPlCall Open()
        {
            IntPtr handle = CreateFileW(@"\\.\ACPIDriver", 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            bool success = handle != new IntPtr(-1);
            int error = success ? 0 : Marshal.GetLastWin32Error();
            return new EcPlCall { Success = success, Handle = handle, Error = error };
        }

        public static EcPlCall Read(IntPtr handle, uint address)
        {
            if (address != 0x783 && address != 0x784 && address != 0x785)
                throw new ArgumentOutOfRangeException(nameof(address));
            uint raw, returned;
            bool success = DeviceIoControl(handle, 0x9C40A488, ref address, 4, out raw, 4, out returned, IntPtr.Zero);
            int error = success ? 0 : Marshal.GetLastWin32Error();
            return new EcPlCall { Success = success, RawValue = raw, ReturnedBytes = returned, Error = error };
        }

        public static EcPlCall Close(IntPtr handle)
        {
            bool success = CloseHandle(handle);
            int error = success ? 0 : Marshal.GetLastWin32Error();
            return new EcPlCall { Success = success, Error = error };
        }
    }
}
