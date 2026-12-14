using System.Runtime.InteropServices;

internal sealed class ProcessorCounters : IDisposable
{
    internal static readonly Dictionary<string, string> Names = new()
    {
        ["frequencyMHz"] = "Processor Frequency",
        ["busyPercent"] = "% Processor Time",
        ["performancePercent"] = "% Processor Performance",
        ["utilityPercent"] = "% Processor Utility",
        ["limitPercent"] = "% Performance Limit",
        ["limitFlags"] = "Performance Limit Flags"
    };
    internal const string Prefix = @"\Processor Information(_Total)\";
    private nint query;
    private readonly Dictionary<string, nint> handles = new();
    internal Dictionary<string, uint> OpenErrors { get; } = new();
    internal uint CloseStatus { get; private set; }

    internal void Open()
    {
        uint status = PdhOpenQueryW(null, 0, out query);
        if (status != 0)
        {
            query = 0;
            OpenErrors["query"] = status;
            return;
        }
        foreach (var (key, name) in Names)
        {
            status = PdhAddEnglishCounterW(query, Prefix + name, 0, out var handle);
            if (status == 0) handles.Add(key, handle);
            else OpenErrors[key] = status;
        }
    }

    internal record Sample(long? FileTime, Dictionary<string, double> Values, Dictionary<string, uint> Errors);

    internal Sample Collect(bool initial)
    {
        var values = new Dictionary<string, double>();
        var errors = new Dictionary<string, uint>();
        if (handles.Count == 0) return new(null, values, errors);
        uint status = PdhCollectQueryDataWithTime(query, out long fileTime);
        if (status != 0) return new(null, values, new() { ["query"] = status });
        // Rate counters need a preceding collection. Keep the first frame as a baseline only.
        if (!initial)
        {
            foreach (var (key, handle) in handles)
            {
                const uint doubleUncapped = 0x00000200 | 0x00008000; // PDH_FMT_DOUBLE | PDH_FMT_NOCAP100
                status = PdhGetFormattedCounterValue(handle, doubleUncapped, 0, out var reading);
                if (status != 0 || reading.Status > 1) errors[key] = status != 0 ? status : reading.Status;
                else if (double.IsFinite(reading.Value) && reading.Value >= 0) values[key] = reading.Value;
                else errors[key] = 0xC0000BC6; // PDH_INVALID_DATA
            }
        }
        return new(fileTime, values, errors);
    }

    public void Dispose()
    {
        if (query != 0) CloseStatus = PdhCloseQuery(query);
        query = 0;
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    private struct FormattedValue
    {
        [FieldOffset(0)] public uint Status;
        [FieldOffset(8)] public double Value;
    }

    [DllImport("pdh.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhOpenQueryW(string? source, nuint userData, out nint handle);
    [DllImport("pdh.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhAddEnglishCounterW(nint query, string path, nuint userData, out nint handle);
    [DllImport("pdh.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhCollectQueryDataWithTime(nint query, out long time);
    [DllImport("pdh.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhGetFormattedCounterValue(nint counter, uint format, nint type, out FormattedValue value);
    [DllImport("pdh.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhCloseQuery(nint query);
}
