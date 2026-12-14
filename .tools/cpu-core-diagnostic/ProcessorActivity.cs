using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace CpuCoreDiagnostic;

internal sealed record ProcessorActivityBoundary(long StartQpc, long EndQpc, long? FileTime, uint? QueryError);

// BusyPercent covers all work on this logical processor. PDH does not identify the scheduled process or thread.
internal sealed record ProcessorActivityReading(
    CoreBinding Binding, double? BusyPercent, double? LimitPercent, uint? LimitFlags,
    uint? BusyError, uint? LimitError, uint? FlagsError);

internal sealed record ProcessorActivityWindow(
    ProcessorActivityBoundary? Start, ProcessorActivityBoundary End, bool HasWindow,
    IReadOnlyList<ProcessorActivityReading> Readings);

internal sealed class ProcessorActivity : IDisposable
{
    private const uint InvalidData = 0xC0000BC6; // PDH_INVALID_DATA
    private readonly record struct Counter(nint Handle, uint AddError);
    private sealed record Counters(CoreBinding Binding, Counter Busy, Counter Limit, Counter Flags);

    private readonly IPdh pdh;
    private readonly TimeProvider clock;
    private readonly nint query;
    private readonly Counters[] counters;
    private bool hasCounters;
    private bool disposed;
    private ProcessorActivityBoundary? previous;

    public uint OpenStatus { get; }
    public uint? CloseStatus { get; private set; }

    public ProcessorActivity(IReadOnlyList<CoreBinding> bindings)
        : this(bindings, new WindowsPdh(), TimeProvider.System) { }

    internal ProcessorActivity(IReadOnlyList<CoreBinding> bindings, IPdh pdh, TimeProvider clock)
    {
        if (bindings.Count == 0) throw new ArgumentException("No logical processors.", nameof(bindings));
        var addresses = new HashSet<(int Group, int Number)>();
        foreach (var binding in bindings)
        {
            if (binding.Group is < 0 or > ushort.MaxValue || binding.Number is < 0 or >= 64 ||
                !addresses.Add((binding.Group, binding.Number)))
                throw new ArgumentException("Invalid or duplicate logical processor.", nameof(bindings));
        }

        this.pdh = pdh;
        this.clock = clock;
        counters = new Counters[bindings.Count];
        OpenStatus = pdh.Open(out query);
        try
        {
            for (int i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                string prefix = FormattableString.Invariant($@"\Processor Information({binding.Group},{binding.Number})\");
                counters[i] = new(binding, Add(prefix + "% Processor Time"),
                    Add(prefix + "% Performance Limit"), Add(prefix + "Performance Limit Flags"));
            }
        }
        catch
        {
            Dispose();
            throw;
        }

        Counter Add(string path)
        {
            if (OpenStatus != 0) return new(0, OpenStatus);
            uint status = pdh.Add(query, path, out nint handle);
            hasCounters |= status == 0;
            return new(handle, status);
        }
    }

    public ProcessorActivityWindow Collect()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        long fileTime = 0;
        long before = clock.GetTimestamp();
        uint status = hasCounters ? pdh.Collect(query, out fileTime) : OpenStatus;
        long after = clock.GetTimestamp();
        var end = new ProcessorActivityBoundary(before, after,
            hasCounters && status == 0 ? fileTime : null, status == 0 ? null : status);
        var start = previous;
        // Advance even on failure so a rate never spans a missing collection.
        previous = end;
        bool hasWindow = start is { FileTime: > 0 } && end.FileTime > start.FileTime &&
            start.StartQpc <= start.EndQpc && start.EndQpc < end.StartQpc && end.StartQpc <= end.EndQpc;

        var readings = new ProcessorActivityReading[counters.Length];
        for (int i = 0; i < counters.Length; i++)
        {
            var row = counters[i];
            var busy = Read(row.Busy);
            var limit = Read(row.Limit);
            var flags = Read(row.Flags);
            if (busy.Value > 100) busy = (null, InvalidData);
            if (flags.Value is double bits && (bits > uint.MaxValue || bits != Math.Truncate(bits)))
                flags = (null, InvalidData);

            // The limit and raw flags are PDH readings at the end of the pair, with no inferred cause.
            readings[i] = new(row.Binding, busy.Value, limit.Value, (uint?)flags.Value,
                busy.Error, limit.Error, flags.Error);
        }
        return new(start, end, hasWindow, readings);

        (double? Value, uint? Error) Read(Counter counter)
        {
            if (counter.AddError != 0) return (null, counter.AddError);
            if (!hasWindow) return (null, end.QueryError ?? start?.QueryError);
            uint result = pdh.Read(counter.Handle, out var value);
            if (result != 0) return (null, result);
            if (value.Status > 1) return (null, value.Status);
            if (!double.IsFinite(value.Value) || value.Value < 0) return (null, InvalidData);
            return (value.Value, null);
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (OpenStatus == 0) CloseStatus = pdh.Close(query);
    }

    internal interface IPdh
    {
        uint Open(out nint query);
        uint Add(nint query, string path, out nint handle);
        uint Collect(nint query, out long fileTime);
        uint Read(nint handle, out FormattedValue value);
        uint Close(nint query);
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    internal struct FormattedValue
    {
        [FieldOffset(0)] public uint Status;
        [FieldOffset(8)] public double Value;
    }

    private sealed class WindowsPdh : IPdh
    {
        private const uint DoubleUncapped = 0x00000200 | 0x00008000; // PDH_FMT_DOUBLE | PDH_FMT_NOCAP100

        public uint Open(out nint query) => PdhOpenQueryW(null, 0, out query);
        public uint Add(nint query, string path, out nint handle) => PdhAddEnglishCounterW(query, path, 0, out handle);
        public uint Collect(nint query, out long fileTime) => PdhCollectQueryDataWithTime(query, out fileTime);
        public uint Read(nint handle, out FormattedValue value) => PdhGetFormattedCounterValue(handle, DoubleUncapped, 0, out value);
        public uint Close(nint query) => PdhCloseQuery(query);

        [DllImport("pdh.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern uint PdhOpenQueryW(string? source, nuint userData, out nint query);

        [DllImport("pdh.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern uint PdhAddEnglishCounterW(nint query, string path, nuint userData, out nint handle);

        [DllImport("pdh.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern uint PdhCollectQueryDataWithTime(nint query, out long fileTime);

        [DllImport("pdh.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern uint PdhGetFormattedCounterValue(nint handle, uint format, nint type, out FormattedValue value);

        [DllImport("pdh.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern uint PdhCloseQuery(nint query);
    }
}
