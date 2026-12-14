using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreDiagnostic;

internal sealed record CoreBinding(int Group, int Number, int Core);

internal static class CoreTopology
{
    private const uint RelationProcessorCore = 0;
    private const int ErrorInsufficientBuffer = 122;

    // A Windows x64 core has one GROUP_AFFINITY after the 8-byte header and 24-byte processor prefix.
    private const int CoreRecordSize = 48;

    public static CoreBinding[] Read(IReadOnlyList<ProcessorAddress> active)
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("Windows x64 is required.");

        uint length = 0;
        if (GetLogicalProcessorInformationEx(RelationProcessorCore, null, ref length))
            throw new InvalidDataException("Processor core query unexpectedly succeeded without a buffer.");
        int error = Marshal.GetLastWin32Error();
        if (error != ErrorInsufficientBuffer)
            throw new Win32Exception(error, "Cannot size processor core information.");
        if (length < CoreRecordSize || length > Array.MaxLength)
            throw new InvalidDataException("Invalid processor core buffer size.");

        var buffer = new byte[(int)length];
        if (!GetLogicalProcessorInformationEx(RelationProcessorCore, buffer, ref length))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Cannot read processor core information.");
        if (length > buffer.Length)
            throw new InvalidDataException("Processor core information exceeds the supplied buffer.");
        return Parse(buffer.AsSpan(0, (int)length), active);
    }

    public static CoreBinding[] Parse(ReadOnlySpan<byte> bytes, IReadOnlyList<ProcessorAddress> active)
    {
        if (active.Count == 0)
            throw new InvalidDataException("No active logical processors.");

        var remaining = new Dictionary<ProcessorAddress, int>(active.Count);
        for (int index = 0; index < active.Count; index++)
        {
            ProcessorAddress address = active[index];
            if (address.Number >= 64 || !remaining.TryAdd(address, index))
                throw new InvalidDataException($"Invalid or duplicate active processor {address.Group}:{address.Number}.");
        }

        var bindings = new CoreBinding[active.Count];
        int core = 0;
        while (!bytes.IsEmpty)
        {
            if (bytes.Length < CoreRecordSize)
                throw new InvalidDataException("Truncated processor core record.");
            uint relationship = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(bytes[4..]);
            ushort groupCount = BinaryPrimitives.ReadUInt16LittleEndian(bytes[30..]);
            if (relationship != RelationProcessorCore || size != CoreRecordSize || groupCount != 1)
                throw new InvalidDataException("Invalid processor core relationship, size or group count.");

            ulong mask = BinaryPrimitives.ReadUInt64LittleEndian(bytes[32..]);
            ushort group = BinaryPrimitives.ReadUInt16LittleEndian(bytes[40..]);
            if (mask == 0)
                throw new InvalidDataException($"Empty processor mask for core {core}.");

            for (byte number = 0; number < 64; number++)
            {
                if ((mask & (1UL << number)) == 0) continue;
                var address = new ProcessorAddress(group, number);
                if (!remaining.Remove(address, out int index))
                    throw new InvalidDataException($"Inactive or repeated processor {group}:{number} in core {core}.");
                bindings[index] = new CoreBinding(group, number, core);
            }
            core++;
            bytes = bytes[CoreRecordSize..];
        }

        if (remaining.Count != 0)
            throw new InvalidDataException($"Core topology is missing {remaining.Count} active processors.");
        return bindings;
    }

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLogicalProcessorInformationEx(
        uint relationshipType, [Out] byte[]? buffer, ref uint returnedLength);
}
