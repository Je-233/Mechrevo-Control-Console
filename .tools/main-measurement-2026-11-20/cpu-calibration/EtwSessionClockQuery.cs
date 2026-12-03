using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace PerformanceTuner.CpuCalibration;

internal delegate uint EtwControlTraceQuery(ulong sessionHandle, string sessionName, byte[] properties, uint controlCode);

internal sealed class EtwSessionClockQueryRecord(string role, string requestedName)
{
    public string Role { get; } = role;
    public string RequestedName { get; } = requestedName;
    public long QueryStartedTimestamp { get; set; }
    public long QueryReturnedTimestamp { get; set; }
    public uint? Win32Result { get; set; }
    public uint? ClientContext { get; set; }
    public string? Clock { get; set; }
    public Guid? SessionGuid { get; set; }
    public string? HistoricalContext { get; set; }
    public string? SessionName { get; set; }
    public uint? LogFileMode { get; set; }
    public string? LogFileName { get; set; }
    public string? Error { get; set; }
    public bool Ready { get; set; }
}

internal static class EtwSessionClockQueryEntry
{
    private const string Flag = "--query-etw-session-clocks";
    private const int HeaderSize = 120;
    private const int StringCapacity = 1025 * sizeof(char);
    private static readonly Encoding Utf16 = new UnicodeEncoding(false, false, true);

    internal static int? TryRun(string[] args, TextWriter stdout, TextWriter stderr,
        EtwControlTraceQuery? native = null, TimeProvider? time = null)
        => args.Contains(Flag, StringComparer.Ordinal) ? Run(args, stdout, stderr, native, time) : null;

    internal static int Run(string[] args, TextWriter stdout, TextWriter stderr,
        EtwControlTraceQuery? native = null, TimeProvider? time = null)
    {
        if (args.Length != 7 || args[0] != Flag || args[1] != "--run-id"
            || !Guid.TryParse(args[2], out var runId) || runId == Guid.Empty
            || args[3] != "--system-session" || args[5] != "--clr-session"
            || string.IsNullOrWhiteSpace(args[4]) || args[4].Length > 1024 || args[4].Contains('\0')
            || string.IsNullOrWhiteSpace(args[6]) || args[6].Length > 1024 || args[6].Contains('\0')
            || string.Equals(args[4], args[6], StringComparison.OrdinalIgnoreCase))
        {
            stderr.WriteLine("Usage: CpuCalibration --query-etw-session-clocks --run-id <GUID> --system-session <complete-name> --clr-session <complete-name>");
            return 2;
        }

        native ??= QueryNative;
        time ??= TimeProvider.System;
        EtwSessionClockQueryRecord[] sessions =
        [
            Query("system", args[4], native, time),
            Query("clr", args[6], native, time)
        ];
        bool ready = sessions.All(session => session.Ready);
        stdout.WriteLine(JsonSerializer.Serialize(new
        {
            RunId = runId,
            ProcessId = Environment.ProcessId,
            RuntimeVersion = Environment.Version.ToString(),
            TimestampSource = ReferenceEquals(time, TimeProvider.System) ? "System.Diagnostics.Stopwatch" : time.GetType().FullName,
            TimestampFrequency = time.TimestampFrequency,
            Ready = ready,
            Sessions = sessions
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }));
        return ready ? 0 : 1;
    }

    internal static EtwSessionClockQueryRecord Query(string role, string name, EtwControlTraceQuery native, TimeProvider time)
    {
        var row = new EtwSessionClockQueryRecord(role, name);
        var buffer = new byte[HeaderSize + 2 * StringCapacity];
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, (uint)buffer.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(44), 0x00020000);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(112), HeaderSize + StringCapacity);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(116), HeaderSize);
        row.QueryStartedTimestamp = time.GetTimestamp();
        try { row.Win32Result = native(0, name, buffer, 0); }
        catch (Exception error) { row.Error = error.ToString(); }
        finally { row.QueryReturnedTimestamp = time.GetTimestamp(); }
        if (row.Error is not null) return row;
        if (row.Win32Result != 0)
        {
            row.Error = $"ControlTraceW returned Win32 {row.Win32Result}.";
            return row;
        }

        uint returnedSize = BinaryPrimitives.ReadUInt32LittleEndian(buffer);
        if (returnedSize < HeaderSize || returnedSize > buffer.Length)
        {
            row.Error = "invalid_properties_size";
            return row;
        }
        row.ClientContext = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(40));
        row.Clock = row.ClientContext switch { 1 => "qpc", 2 => "system_time", 3 => "cpu_cycle", _ => "unknown" };
        row.SessionGuid = new Guid(buffer.AsSpan(24, 16));
        row.HistoricalContext = $"0x{BinaryPrimitives.ReadUInt64LittleEndian(buffer.AsSpan(8)):X16}";
        row.LogFileMode = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(64));
        if (!TryReadString(buffer, BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(116)), (int)returnedSize, false, out var sessionName))
        {
            row.Error = "invalid_session_name";
            return row;
        }
        row.SessionName = sessionName;
        if (!TryReadString(buffer, BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(112)), (int)returnedSize, true, out var fileName))
        {
            row.Error = "invalid_log_file_name";
            return row;
        }
        row.LogFileName = fileName;
        if (!string.Equals(name, row.SessionName, StringComparison.OrdinalIgnoreCase)) row.Error = "session_name_mismatch";
        else if (row.ClientContext != 1) row.Error = "session_clock_is_not_qpc";
        else row.Ready = true;
        return row;
    }

    private static bool TryReadString(byte[] buffer, uint offset, int returnedSize, bool optional, out string? value)
    {
        value = null;
        if (offset == 0) return optional;
        if (offset < HeaderSize || offset % sizeof(char) != 0 || offset > returnedSize - sizeof(char)) return false;
        int start = (int)offset;
        for (int end = start; end + sizeof(char) <= returnedSize && end - start < StringCapacity; end += sizeof(char))
        {
            if (buffer[end] != 0 || buffer[end + 1] != 0) continue;
            try { value = Utf16.GetString(buffer, start, end - start); }
            catch (DecoderFallbackException) { return false; }
            if (optional && value.Length == 0) value = null;
            return true;
        }
        return false;
    }

    private static uint QueryNative(ulong sessionHandle, string sessionName, byte[] properties, uint controlCode)
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("ETW session clock queries require Windows x64.");
        return ControlTraceW(sessionHandle, sessionName, properties, controlCode);
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint ControlTraceW(ulong sessionHandle, string sessionName, [In, Out] byte[] properties, uint controlCode);
}
