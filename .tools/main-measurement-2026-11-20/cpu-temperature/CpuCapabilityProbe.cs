using System.Buffers.Binary;
using System.ComponentModel;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace PerformanceTuner.CpuTemperature;

internal readonly record struct ProcessorAddress(ushort Group, byte Number);

internal readonly record struct CpuidRegisters(uint Eax, uint Ebx, uint Ecx, uint Edx);

internal interface ICpuCapabilityPlatform
{
    HostIdentity ReadHost();
    IReadOnlyList<ProcessorAddress> EnumerateLogicalProcessors();
    IDisposable Pin(ProcessorAddress processor);
    CpuidRegisters ReadCpuid(uint leaf, uint subleaf);
}

internal sealed record CpuCapabilityCpuid(
    ProcessorAddress SampledOn,
    uint MaxBasicLeaf,
    CpuidRegisters Leaf6,
    CpuidRegisters? Leaf15,
    double? TscFrequencyHz,
    string? TscFrequencyUnavailableReason)
{
    public bool AperfMperfSupported => (Leaf6.Ecx & 1) != 0;
}

internal sealed class CpuCounterFrame
{
    public DtsCall? Aperf { get; set; }
    public DtsCall? Mperf { get; set; }
}

internal sealed class CpuProcessorCapture
{
    public required ProcessorAddress Processor { get; init; }
    public CpuCounterFrame? First { get; set; }
    public CpuCounterFrame? Second { get; set; }

    public ulong? AperfDelta => CounterDelta(First?.Aperf, Second?.Aperf);
    public ulong? MperfDelta => CounterDelta(First?.Mperf, Second?.Mperf);

    private static ulong? CounterDelta(DtsCall? first, DtsCall? second) =>
        IsSuccessful(first) && IsSuccessful(second)
            ? unchecked(second!.RawValue!.Value - first!.RawValue!.Value)
            : null;

    private static bool IsSuccessful(DtsCall? call) =>
        call is { NtStatus: 0, ReturnedCount: 1, RawValue: not null };
}

internal sealed record CpuCounterSweepTiming(
    double? FirstSweepStartSpreadMs,
    double? FirstSweepEndSpreadMs,
    double? SecondSweepStartSpreadMs,
    double? SecondSweepEndSpreadMs);

internal sealed class CpuCapabilityTrace
{
    public string Status { get; set; } = "capture_incomplete";
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset? EndedUtc { get; set; }
    public HostIdentity? Host { get; set; }
    public CpuCapabilityCpuid? Cpuid { get; set; }
    public List<ProcessorAddress> LogicalProcessors { get; } = [];
    public List<DtsCall> OpenAndModuleCalls { get; } = [];
    public List<DtsCall> PackageMsrReads { get; } = [];
    public List<CpuProcessorCapture> Processors { get; } = [];
    public List<string> Errors { get; } = [];
    public bool Cancelled { get; set; }
    public string? CounterSkipReason { get; set; }
    public CpuCounterSweepTiming? CounterSweepTiming { get; set; }

    public bool? PackagePowerLimitLockBit63
    {
        get
        {
            DtsCall? call = PackageMsrReads.FirstOrDefault(read => read.Msr == 0x610);
            return call is { NtStatus: 0, ReturnedCount: 1, RawValue: not null }
                ? (call.RawValue.Value & (1UL << 63)) != 0
                : null;
        }
    }
}

internal static class CpuCapabilityCapture
{
    private static readonly uint[] PackageMsrs = [0x606, 0x610, 0x614];
    private const uint MperfMsr = 0xE7;
    private const uint AperfMsr = 0xE8;
    private static readonly TimeSpan CounterSampleInterval = TimeSpan.FromMilliseconds(500);

    public static CpuCapabilityTrace Run(
        IPawnIoApi api,
        byte[] verifiedModule,
        ICpuCapabilityPlatform platform,
        TimeProvider time,
        Action<TimeSpan, CancellationToken> wait,
        CancellationToken token)
    {
        var trace = new CpuCapabilityTrace { StartedUtc = time.GetUtcNow() };
        nint handle = 0;
        try
        {
            token.ThrowIfCancellationRequested();
            trace.Host = platform.ReadHost();
            if (trace.Host.Rejection is { } rejection)
            {
                trace.Errors.Add(rejection);
                return Finish(trace, time);
            }

            IReadOnlyList<ProcessorAddress> processors = platform.EnumerateLogicalProcessors();
            if (processors.Count == 0 || processors.Distinct().Count() != processors.Count)
            {
                trace.Errors.Add("invalid_logical_processor_topology");
                return Finish(trace, time);
            }
            trace.LogicalProcessors.AddRange(processors);

            ProcessorAddress cpuidProcessor = processors[0];
            uint maxBasicLeaf;
            CpuidRegisters leaf6;
            CpuidRegisters? leaf15;
            using (platform.Pin(cpuidProcessor))
            {
                maxBasicLeaf = platform.ReadCpuid(0, 0).Eax;
                if (maxBasicLeaf < 6)
                {
                    trace.Errors.Add("cpuid_leaf_6_unavailable");
                    return Finish(trace, time);
                }
                leaf6 = platform.ReadCpuid(6, 0);
                leaf15 = maxBasicLeaf >= 0x15 ? platform.ReadCpuid(0x15, 0) : null;
            }

            (double? tscFrequencyHz, string? tscReason) = CalculateTscFrequency(maxBasicLeaf, leaf15);
            trace.Cpuid = new(cpuidProcessor, maxBasicLeaf, leaf6, leaf15, tscFrequencyHz, tscReason);

            token.ThrowIfCancellationRequested();
            DtsCall openCall = TimedCall(time, "open", () =>
            {
                int status = api.Open(out handle);
                return status;
            });
            trace.OpenAndModuleCalls.Add(openCall);
            if (openCall.NtStatus != 0 || handle == 0)
            {
                trace.Errors.Add(openCall.NtStatus != 0 ? "open_failed" : "open_returned_null_handle");
                return Finish(trace, time);
            }

            token.ThrowIfCancellationRequested();
            DtsCall loadCall = TimedCall(time, "load", () => api.Load(handle, verifiedModule));
            trace.OpenAndModuleCalls.Add(loadCall);
            if (loadCall.NtStatus != 0)
            {
                trace.Errors.Add("module_load_failed");
                return Finish(trace, time);
            }

            foreach (uint msr in PackageMsrs)
            {
                token.ThrowIfCancellationRequested();
                DtsCall call = ReadMsr(api, handle, msr, time);
                trace.PackageMsrReads.Add(call);
                AddReadError(trace, call);
            }

            if (!trace.Cpuid.AperfMperfSupported)
            {
                trace.CounterSkipReason = "aperf_mperf_not_advertised";
                return Finish(trace, time);
            }

            trace.Processors.AddRange(processors.Select(processor => new CpuProcessorCapture { Processor = processor }));
            foreach (CpuProcessorCapture processor in trace.Processors)
            {
                token.ThrowIfCancellationRequested();
                processor.First = new CpuCounterFrame();
                ReadCounterFrame(api, handle, platform, processor, processor.First, time, trace);
            }

            token.ThrowIfCancellationRequested();
            wait(CounterSampleInterval, token);
            foreach (CpuProcessorCapture processor in trace.Processors)
            {
                token.ThrowIfCancellationRequested();
                processor.Second = new CpuCounterFrame();
                ReadCounterFrame(api, handle, platform, processor, processor.Second, time, trace);
            }
        }
        catch (OperationCanceledException)
        {
            trace.Cancelled = true;
            trace.Errors.Add("capture_cancelled");
        }
        catch (Exception error)
        {
            trace.Errors.Add($"{error.GetType().Name}: {error.Message}");
        }
        finally
        {
            if (handle != 0)
            {
                try
                {
                    DtsCall closeCall = TimedCall(time, "close", () => api.Close(handle));
                    handle = 0;
                    trace.OpenAndModuleCalls.Add(closeCall);
                    if (closeCall.NtStatus != 0) trace.Errors.Add("close_failed");
                }
                catch (Exception error)
                {
                    trace.Errors.Add($"close_exception: {error.GetType().Name}: {error.Message}");
                }
            }
            Finish(trace, time);
        }
        return trace;
    }

    private static void ReadCounterFrame(
        IPawnIoApi api,
        nint handle,
        ICpuCapabilityPlatform platform,
        CpuProcessorCapture processor,
        CpuCounterFrame frame,
        TimeProvider time,
        CpuCapabilityTrace trace)
    {
        using (platform.Pin(processor.Processor))
        {
            frame.Aperf = ReadMsr(api, handle, AperfMsr, time);
            AddReadError(trace, frame.Aperf);
            frame.Mperf = ReadMsr(api, handle, MperfMsr, time);
            AddReadError(trace, frame.Mperf);
        }
    }

    private static DtsCall ReadMsr(IPawnIoApi api, nint handle, uint msr, TimeProvider time)
    {
        DateTimeOffset beforeUtc = time.GetUtcNow();
        long before = time.GetTimestamp();
        int status = api.ReadMsr(handle, msr, out ulong value, out nuint returnedCount);
        long after = time.GetTimestamp();
        DateTimeOffset afterUtc = time.GetUtcNow();
        return new("read_msr", status, before, after, time.TimestampFrequency,
            beforeUtc, afterUtc, msr, value, (ulong)returnedCount);
    }

    private static DtsCall TimedCall(TimeProvider time, string operation, Func<int> invoke)
    {
        DateTimeOffset beforeUtc = time.GetUtcNow();
        long before = time.GetTimestamp();
        int status = invoke();
        long after = time.GetTimestamp();
        DateTimeOffset afterUtc = time.GetUtcNow();
        return new(operation, status, before, after, time.TimestampFrequency, beforeUtc, afterUtc);
    }

    private static void AddReadError(CpuCapabilityTrace trace, DtsCall call)
    {
        if (call.NtStatus != 0) trace.Errors.Add($"msr_read_failed:0x{call.Msr:X}");
        else if (call.ReturnedCount != 1) trace.Errors.Add($"msr_return_count:0x{call.Msr:X}");
    }

    private static CpuCapabilityTrace Finish(CpuCapabilityTrace trace, TimeProvider time)
    {
        trace.EndedUtc ??= time.GetUtcNow();
        trace.CounterSweepTiming = GetCounterSweepTiming(trace.Processors);
        trace.Status = trace.Errors.Count == 0 && !trace.Cancelled ? "capture_completed" : "capture_incomplete";
        return trace;
    }

    private static CpuCounterSweepTiming? GetCounterSweepTiming(IReadOnlyList<CpuProcessorCapture> processors)
    {
        if (processors.Count == 0) return null;

        return new(
            Spread(processors.Select(processor => processor.First?.Aperf), call => call.BeforeTimestamp),
            Spread(processors.Select(processor => processor.First?.Mperf), call => call.AfterTimestamp),
            Spread(processors.Select(processor => processor.Second?.Aperf), call => call.BeforeTimestamp),
            Spread(processors.Select(processor => processor.Second?.Mperf), call => call.AfterTimestamp));
    }

    private static double? Spread(IEnumerable<DtsCall?> calls, Func<DtsCall, long> timestamp)
    {
        DtsCall?[] boundaries = calls.ToArray();
        if (boundaries.Length == 0 || boundaries.Any(call => call is null)) return null;

        long frequency = boundaries[0]!.TimestampFrequency;
        if (frequency <= 0 || boundaries.Any(call => call!.TimestampFrequency != frequency)) return null;

        long minimum = long.MaxValue;
        long maximum = long.MinValue;
        foreach (DtsCall? boundary in boundaries)
        {
            long value = timestamp(boundary!);
            minimum = Math.Min(minimum, value);
            maximum = Math.Max(maximum, value);
        }

        return ((double)maximum - minimum) * 1000d / frequency;
    }

    internal static (double? FrequencyHz, string? Reason) CalculateTscFrequency(
        uint maxBasicLeaf,
        CpuidRegisters? leaf15)
    {
        if (maxBasicLeaf < 0x15 || leaf15 is null)
            return (null, "cpuid_15h_unavailable");

        CpuidRegisters values = leaf15.Value;
        if (values.Eax == 0 || values.Ebx == 0 || values.Ecx == 0)
            return (null, "cpuid_15h_incomplete");

        double frequency = (double)values.Ecx * values.Ebx / values.Eax;
        return double.IsFinite(frequency) && frequency > 0
            ? (frequency, null)
            : (null, "cpuid_15h_incomplete");
    }
}

internal sealed class WindowsCpuCapabilityPlatform : ICpuCapabilityPlatform
{
    public HostIdentity ReadHost() => NativeHost.Read();

    public IReadOnlyList<ProcessorAddress> EnumerateLogicalProcessors()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("Windows x64 is required.");

        uint length = 0;
        if (GetLogicalProcessorInformationEx(4, 0, ref length))
            throw new InvalidDataException("Processor group query unexpectedly succeeded without a buffer.");
        int error = Marshal.GetLastWin32Error();
        if (error != 122 || length < 32 || length > int.MaxValue)
            throw new Win32Exception(error, "Cannot size processor group information.");

        nint buffer = Marshal.AllocHGlobal((nint)length);
        try
        {
            uint returnedLength = length;
            if (!GetLogicalProcessorInformationEx(4, buffer, ref returnedLength))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Cannot read processor group information.");
            if (returnedLength < 32 || returnedLength > length)
                throw new InvalidDataException("Invalid processor group information length.");

            var bytes = new byte[checked((int)returnedLength)];
            Marshal.Copy(buffer, bytes, 0, bytes.Length);
            return ParseActiveProcessors(bytes);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    internal static IReadOnlyList<ProcessorAddress> ParseActiveProcessors(ReadOnlySpan<byte> buffer)
    {
        const int recordHeaderSize = 8;
        const int groupRelationshipOffset = recordHeaderSize;
        const int groupInfoOffset = groupRelationshipOffset + 24;
        const int processorGroupInfoSize = 48;
        const int activeProcessorMaskOffset = 40;
        var processors = new List<ProcessorAddress>();
        var seen = new HashSet<ProcessorAddress>();
        bool foundGroupRecord = false;
        int offset = 0;

        while (offset < buffer.Length)
        {
            if (buffer.Length - offset < recordHeaderSize)
                throw new InvalidDataException("Truncated processor relationship header.");

            uint relationship = BinaryPrimitives.ReadUInt32LittleEndian(buffer[offset..]);
            uint recordSize = BinaryPrimitives.ReadUInt32LittleEndian(buffer[(offset + 4)..]);
            if (relationship != 4 || recordSize < groupInfoOffset || recordSize > buffer.Length - offset)
                throw new InvalidDataException("Invalid processor group relationship record.");
            if (foundGroupRecord)
                throw new InvalidDataException("Unexpected duplicate processor group relationship record.");
            foundGroupRecord = true;

            int size = checked((int)recordSize);
            ushort maximumGroupCount = BinaryPrimitives.ReadUInt16LittleEndian(buffer[(offset + groupRelationshipOffset)..]);
            ushort activeGroupCount = BinaryPrimitives.ReadUInt16LittleEndian(buffer[(offset + groupRelationshipOffset + 2)..]);
            if (activeGroupCount == 0 || activeGroupCount > maximumGroupCount)
                throw new InvalidDataException("Invalid active processor group count.");

            int expectedSize = checked(groupInfoOffset + activeGroupCount * processorGroupInfoSize);
            if (size != expectedSize)
                throw new InvalidDataException("Processor group information size does not match its active group count.");

            for (ushort group = 0; group < activeGroupCount; group++)
            {
                int groupOffset = checked(offset + groupInfoOffset + group * processorGroupInfoSize);
                int maximumProcessorCount = buffer[groupOffset];
                int activeProcessorCount = buffer[groupOffset + 1];
                ulong activeMask = BinaryPrimitives.ReadUInt64LittleEndian(
                    buffer[(groupOffset + activeProcessorMaskOffset)..]);
                if (maximumProcessorCount is 0 or > 64 ||
                    activeProcessorCount == 0 ||
                    activeProcessorCount > maximumProcessorCount ||
                    BitOperations.PopCount(activeMask) != activeProcessorCount)
                    throw new InvalidDataException("Processor group mask does not match its active processor count.");

                for (byte number = 0; number < 64; number++)
                {
                    if ((activeMask & (1UL << number)) == 0) continue;
                    var processor = new ProcessorAddress(group, number);
                    if (!seen.Add(processor))
                        throw new InvalidDataException("Duplicate active processor address.");
                    processors.Add(processor);
                }
            }
            offset += size;
        }

        if (!foundGroupRecord || processors.Count == 0)
            throw new InvalidDataException("No active logical processors were reported.");
        return processors;
    }

    public IDisposable Pin(ProcessorAddress processor) => new ThreadAffinityScope(processor);

    public CpuidRegisters ReadCpuid(uint leaf, uint subleaf)
    {
        if (!X86Base.IsSupported) throw new PlatformNotSupportedException("CPUID is unavailable.");
        var result = X86Base.CpuId(unchecked((int)leaf), unchecked((int)subleaf));
        return new((uint)result.Eax, (uint)result.Ebx, (uint)result.Ecx, (uint)result.Edx);
    }

    private sealed class ThreadAffinityScope : IDisposable
    {
        private readonly nint _thread;
        private readonly GroupAffinity _previous;
        private bool _disposed;

        public ThreadAffinityScope(ProcessorAddress processor)
        {
            if (processor.Number >= 64) throw new ArgumentOutOfRangeException(nameof(processor));
            _thread = GetCurrentThread();
            var target = new GroupAffinity
            {
                Mask = checked((nuint)(1UL << processor.Number)),
                Group = processor.Group
            };
            if (!SetThreadGroupAffinity(_thread, ref target, out _previous))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Cannot pin thread to logical processor.");
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            GroupAffinity previous = _previous;
            if (!SetThreadGroupAffinity(_thread, ref previous, out _))
                throw new InvalidOperationException("affinity_restore_failed",
                    new Win32Exception(Marshal.GetLastWin32Error()));
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GroupAffinity
    {
        public nuint Mask;
        public ushort Group;
        private ushort _reserved0;
        private ushort _reserved1;
        private ushort _reserved2;
    }

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLogicalProcessorInformationEx(
        uint relationshipType,
        nint buffer,
        ref uint returnedLength);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetCurrentThread();

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetThreadGroupAffinity(
        nint thread,
        ref GroupAffinity groupAffinity,
        out GroupAffinity previousGroupAffinity);
}
