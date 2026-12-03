using System;

namespace PerformanceTuner.CpuTemperature;

internal interface IPawnIoApi
{
    int Open(out nint handle);
    int Load(nint handle, byte[] module);
    int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount);
    int Close(nint handle);
}

internal sealed record DtsCall(
    string Operation,
    int NtStatus,
    long BeforeTimestamp,
    long AfterTimestamp,
    long TimestampFrequency,
    DateTimeOffset BeforeUtc,
    DateTimeOffset AfterUtc,
    uint? Msr = null,
    ulong? RawValue = null,
    ulong? ReturnedCount = null);

internal sealed record DtsCloseResult(bool Ok, bool Attempted, DtsCall? Call);

internal sealed record DtsOpenResult(
    bool Ok,
    string? Error,
    DtsCall? OpenCall,
    DtsCall? LoadCall,
    DtsCall? TargetCall,
    int? TargetCelsius,
    DtsCloseResult? Cleanup);

internal sealed record DtsReadResult(
    bool Ok,
    string? Error,
    DtsCall? Call,
    int? TargetCelsius,
    int? DeltaCelsius,
    int? TemperatureCelsius);

internal sealed class DtsReader
{
    private const uint TemperatureTargetMsr = 0x1A2;
    private const uint PackageThermalStatusMsr = 0x1B1;
    private readonly IPawnIoApi _api;
    private readonly byte[] _verifiedModule;
    private readonly TimeProvider _time;
    private nint _handle;
    private bool _openAttempted;
    private bool _ready;
    private int _targetCelsius;
    private DtsCloseResult? _closeResult;

    public DtsReader(IPawnIoApi api, byte[] verifiedModule, TimeProvider? timeProvider = null)
    {
        _api = api;
        _verifiedModule = verifiedModule;
        _time = timeProvider ?? TimeProvider.System;
    }

    public DtsOpenResult Open()
    {
        if (_openAttempted || _closeResult is not null)
            return new(false, "reader_already_used", null, null, null, null, null);

        _openAttempted = true;
        var beforeUtc = _time.GetUtcNow();
        long before = _time.GetTimestamp();
        int status = _api.Open(out _handle);
        long after = _time.GetTimestamp();
        var openCall = new DtsCall("open", status, before, after, _time.TimestampFrequency,
            beforeUtc, _time.GetUtcNow());
        if (status != 0 || _handle == 0)
            return new(false, status != 0 ? "open_failed" : "open_returned_null_handle",
                openCall, null, null, null, Close());

        beforeUtc = _time.GetUtcNow();
        before = _time.GetTimestamp();
        status = _api.Load(_handle, _verifiedModule);
        after = _time.GetTimestamp();
        var loadCall = new DtsCall("load", status, before, after, _time.TimestampFrequency,
            beforeUtc, _time.GetUtcNow());
        if (status != 0)
            return new(false, "module_load_failed", openCall, loadCall, null, null, Close());

        DtsCall targetCall = ReadFixedMsr(TemperatureTargetMsr);
        string? error = targetCall.NtStatus != 0 ? "target_read_failed"
            : targetCall.ReturnedCount != 1 ? "target_return_count"
            : null;
        if (error is not null)
            return new(false, error, openCall, loadCall, targetCall, null, Close());

        int target = (int)((targetCall.RawValue!.Value >> 16) & 0xFF);
        if (target == 0)
            return new(false, "target_zero", openCall, loadCall, targetCall, null, Close());

        _targetCelsius = target;
        _ready = true;
        return new(true, null, openCall, loadCall, targetCall, target, null);
    }

    public DtsReadResult Read()
    {
        if (!_ready)
            return new(false, "not_open", null, null, null, null);

        DtsCall call = ReadFixedMsr(PackageThermalStatusMsr);
        string? error = call.NtStatus != 0 ? "package_read_failed"
            : call.ReturnedCount != 1 ? "package_return_count"
            : null;
        if (error is not null)
            return new(false, error, call, _targetCelsius, null, null);

        ulong raw = call.RawValue!.Value;
        if ((raw & (1UL << 31)) == 0)
            return new(false, "package_reading_invalid", call, _targetCelsius, null, null);

        // Tiger Lake H 的已核对数字读数字段为 22:16，不能把未确认的 bit 23 截掉后当作低温。
        if ((raw & (1UL << 23)) != 0)
            return new(false, "package_delta_bit23_set", call, _targetCelsius, null, null);

        int delta = (int)((raw >> 16) & 0x7F);
        return new(true, null, call, _targetCelsius, delta, _targetCelsius - delta);
    }

    public DtsCloseResult Close()
    {
        _ready = false;
        if (_closeResult is not null)
            return _closeResult;
        if (_handle == 0)
            return _closeResult = new(true, false, null);

        nint handle = _handle;
        _handle = 0;
        var beforeUtc = _time.GetUtcNow();
        long before = _time.GetTimestamp();
        int status = _api.Close(handle);
        long after = _time.GetTimestamp();
        var call = new DtsCall("close", status, before, after, _time.TimestampFrequency,
            beforeUtc, _time.GetUtcNow());
        return _closeResult = new(status == 0, true, call);
    }

    private DtsCall ReadFixedMsr(uint msr)
    {
        var beforeUtc = _time.GetUtcNow();
        long before = _time.GetTimestamp();
        int status = _api.ReadMsr(_handle, msr, out ulong raw, out nuint returnedCount);
        long after = _time.GetTimestamp();
        return new("read_msr", status, before, after, _time.TimestampFrequency,
            beforeUtc, _time.GetUtcNow(), msr, raw, (ulong)returnedCount);
    }
}
