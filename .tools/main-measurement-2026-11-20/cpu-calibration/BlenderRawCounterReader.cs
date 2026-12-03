using System.ComponentModel;
using PerformanceTuner.Core;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal sealed class BlenderRawCounterTrace
{
    public bool Ok { get; internal set; }
    public List<string> Errors { get; } = [];
    public List<DtsCall> Calls { get; } = [];
    public HostIdentity? Host { get; internal set; }
    public uint? MaxBasicLeaf { get; internal set; }
    public CpuCapabilityCpuid? Cpuid { get; internal set; }
    public List<ProcessorAddress> LogicalProcessors { get; } = [];
    public DtsCloseResult? CloseResult { get; internal set; }
}

internal sealed record BlenderRawCounterSnapshot(
    bool Ok,
    IReadOnlyList<string> Errors,
    long StartedTimestamp,
    long EndedTimestamp,
    long TimestampFrequency,
    DateTimeOffset StartedUtc,
    DateTimeOffset EndedUtc,
    IReadOnlyList<BlenderRawProcessorCounter> Processors)
{
    public BlenderScoreCall? Call { get; init; }
}

internal sealed record BlenderRawProcessorCounter(
    ProcessorAddress Processor,
    CpuCounterFrame Frame,
    IReadOnlyList<string> Errors);

internal sealed class BlenderRawCounterReader : IDisposable
{
    private readonly IPawnIoApi _api;
    private readonly byte[] _verifiedModule;
    private readonly ICpuCapabilityPlatform _platform;
    private readonly TimeProvider _time;
    private nint _handle;
    private bool _openAttempted;
    private bool _ready;

    public BlenderRawCounterReader(IPawnIoApi api, byte[] verifiedModule,
        ICpuCapabilityPlatform platform, TimeProvider time)
    {
        _api = api;
        _verifiedModule = verifiedModule;
        _platform = platform;
        _time = time;
    }

    public BlenderRawCounterTrace Trace { get; } = new();

    public BlenderRawCounterTrace Open()
    {
        if (_openAttempted) return Trace;
        _openAttempted = true;
        if (Trace.CloseResult is not null)
        {
            Trace.Errors.Add("reader_already_closed");
            return Trace;
        }

        try
        {
            Trace.Host = _platform.ReadHost();
            if (Trace.Host.Rejection is { } rejection)
            {
                Trace.Errors.Add(rejection);
                return Trace;
            }

            Trace.LogicalProcessors.AddRange(_platform.EnumerateLogicalProcessors());
            if (Trace.LogicalProcessors.Count == 0 ||
                Trace.LogicalProcessors.Distinct().Count() != Trace.LogicalProcessors.Count ||
                Trace.LogicalProcessors.Any(processor => processor.Number >= 64))
            {
                Trace.Errors.Add("invalid_logical_processor_topology");
                return Trace;
            }

            ProcessorAddress sampledOn = Trace.LogicalProcessors[0];
            using (_platform.Pin(sampledOn))
            {
                uint maxLeaf = _platform.ReadCpuid(0, 0).Eax;
                Trace.MaxBasicLeaf = maxLeaf;
                if (maxLeaf < 6)
                {
                    Trace.Errors.Add("cpuid_leaf_6_unavailable");
                    return Trace;
                }

                CpuidRegisters leaf6 = _platform.ReadCpuid(6, 0);
                Trace.Cpuid = new(sampledOn, maxLeaf, leaf6, null, null, "raw_reference_only_not_calculated");
                if (maxLeaf >= 0x15)
                    Trace.Cpuid = Trace.Cpuid with { Leaf15 = _platform.ReadCpuid(0x15, 0) };
            }

            if (!Trace.Cpuid.AperfMperfSupported)
            {
                Trace.Errors.Add("aperf_mperf_not_advertised");
                return Trace;
            }

            DtsCall open = TimedCall("open", () => _api.Open(out _handle));
            Trace.Calls.Add(open);
            if (open.NtStatus != 0 || _handle == 0)
            {
                Trace.Errors.Add(open.NtStatus != 0 ? "open_failed" : "open_returned_null_handle");
                return Trace;
            }

            DtsCall load = TimedCall("load", () => _api.Load(_handle, _verifiedModule));
            Trace.Calls.Add(load);
            if (load.NtStatus != 0)
            {
                Trace.Errors.Add("module_load_failed");
                return Trace;
            }

            _ready = true;
            Trace.Ok = true;
        }
        catch (Exception error)
        {
            Trace.Errors.Add($"open_exception: {Describe(error)}");
        }
        finally
        {
            if (!_ready) Close();
        }
        return Trace;
    }

    public BlenderRawCounterSnapshot ReadSnapshot()
    {
        DateTimeOffset startedUtc = _time.GetUtcNow();
        long started = _time.GetTimestamp();
        var errors = new List<string>();
        BlenderRawProcessorCounter[] processors = Trace.LogicalProcessors
            .Select(processor => new BlenderRawProcessorCounter(processor, new(), new[] { "not_attempted" }))
            .ToArray();
        if (!_ready)
        {
            errors.Add("not_open");
        }
        else
        {
            for (int index = 0; index < processors.Length; index++)
            {
                ProcessorAddress processor = processors[index].Processor;
                CpuCounterFrame frame = processors[index].Frame;
                var processorErrors = new List<string>();
                processors[index] = new(processor, frame, processorErrors);
                try
                {
                    using (_platform.Pin(processor))
                    {
                        frame.Aperf = ReadCounter(0xE8);
                        AddReadError(frame.Aperf, processorErrors);
                        frame.Mperf = ReadCounter(0xE7);
                        AddReadError(frame.Mperf, processorErrors);
                    }
                }
                catch (Exception error)
                {
                    processorErrors.Add($"snapshot_exception: {Describe(error)}");
                    // Pin/restore can throw; stop this sweep before any further processor reads.
                    _ready = false;
                }

                errors.AddRange(processorErrors.Select(error => $"processor:{processor.Group}:{processor.Number}:{error}"));
                if (!_ready) break;
            }
        }

        long ended = _time.GetTimestamp();
        return new(errors.Count == 0, errors, started, ended, _time.TimestampFrequency,
            startedUtc, _time.GetUtcNow(), processors);
    }

    public DtsCloseResult Close()
    {
        _ready = false;
        if (Trace.CloseResult is not null) return Trace.CloseResult;
        if (_handle == 0) return Trace.CloseResult = new(true, false, null);

        nint handle = _handle;
        _handle = 0;
        try
        {
            DtsCall call = TimedCall("close", () => _api.Close(handle));
            Trace.Calls.Add(call);
            Trace.CloseResult = new(call.NtStatus == 0, true, call);
            if (!Trace.CloseResult.Ok)
            {
                Trace.Ok = false;
                Trace.Errors.Add("close_failed");
            }
        }
        catch (Exception error)
        {
            Trace.Ok = false;
            Trace.Errors.Add($"close_exception: {Describe(error)}");
            Trace.CloseResult = new(false, true, null);
        }
        return Trace.CloseResult;
    }

    public void Dispose() => Close();

    private DtsCall ReadCounter(uint msr)
    {
        DateTimeOffset beforeUtc = _time.GetUtcNow();
        long before = _time.GetTimestamp();
        int status = _api.ReadMsr(_handle, msr, out ulong value, out nuint count);
        long after = _time.GetTimestamp();
        return new("read_msr", status, before, after, _time.TimestampFrequency,
            beforeUtc, _time.GetUtcNow(), msr, value, (ulong)count);
    }

    private DtsCall TimedCall(string operation, Func<int> invoke)
    {
        DateTimeOffset beforeUtc = _time.GetUtcNow();
        long before = _time.GetTimestamp();
        int status = invoke();
        long after = _time.GetTimestamp();
        return new(operation, status, before, after, _time.TimestampFrequency,
            beforeUtc, _time.GetUtcNow());
    }

    private static void AddReadError(DtsCall call, List<string> errors)
    {
        if (call.NtStatus != 0) errors.Add($"msr_read_failed:0x{call.Msr:X}");
        if (call.ReturnedCount != 1) errors.Add($"msr_return_count:0x{call.Msr:X}");
    }

    private static string Describe(Exception error)
    {
        Exception cause = error.GetBaseException();
        string nativeCode = cause is Win32Exception native ? $"; NativeErrorCode={native.NativeErrorCode}" : "";
        return $"{error}{nativeCode}";
    }
}
