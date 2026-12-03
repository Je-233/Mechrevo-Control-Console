namespace PerformanceTuner.Core
{
    public sealed record GamePlValues(int Pl1, int Pl2, int Pl4);
}

namespace PerformanceTuner.Diagnostics
{
    public sealed record EcPlCall(bool Success, IntPtr Handle, uint RawValue, uint ReturnedBytes, int Error);
    public static class EcPlNative
    {
        public static EcPlCall Open() => throw new InvalidOperationException("Native device access is disabled in this WMI-only probe.");
        public static EcPlCall Read(IntPtr handle, uint address) => throw new InvalidOperationException("Native device access is disabled in this WMI-only probe.");
        public static EcPlCall Close(IntPtr handle) => throw new InvalidOperationException("Native device access is disabled in this WMI-only probe.");
    }
}
