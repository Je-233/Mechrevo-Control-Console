using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.Json;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class EtwSessionClockQueryTests
{
    private const string SystemName = "WPR_owned_system_7";
    private const string ClrName = "WPR_owned_CLR_7";
    private const string RunId = "11111111-2222-4333-8444-555555555555";
    private const string ReturnedGuid = "00112233-4455-6677-8899-aabbccddeeff";

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(EtwClockEntryRoutesOnlyDiagnosticMentions), EtwClockEntryRoutesOnlyDiagnosticMentions),
        (nameof(EtwClockEntryRejectsInvalidArgumentsBeforeQuery), EtwClockEntryRejectsInvalidArgumentsBeforeQuery),
        (nameof(EtwClockQueryUsesX64ZeroedQueryBuffer), EtwClockQueryUsesX64ZeroedQueryBuffer),
        (nameof(EtwClockQueryPreservesNonzeroStatusesWithoutDecoding), EtwClockQueryPreservesNonzeroStatusesWithoutDecoding),
        (nameof(EtwClockQueryRetainsUnsupportedClockValues), EtwClockQueryRetainsUnsupportedClockValues),
        (nameof(EtwClockQueryRejectsMalformedStringBounds), EtwClockQueryRejectsMalformedStringBounds),
        (nameof(EtwClockQueryRejectsMismatchedIdentity), EtwClockQueryRejectsMismatchedIdentity),
        (nameof(EtwClockQueryRetainsBothRowsAfterNativeException), EtwClockQueryRetainsBothRowsAfterNativeException),
        (nameof(EtwClockQueryAcceptsCaseVariationAndOptionalFilename), EtwClockQueryAcceptsCaseVariationAndOptionalFilename)
    ];

    private static void EtwClockEntryRoutesOnlyDiagnosticMentions()
    {
        using var stdout = new StringWriter(CultureInfo.InvariantCulture);
        using var stderr = new StringWriter(CultureInfo.InvariantCulture);
        var names = new List<string>();
        EtwControlTraceQuery native = (handle, name, buffer, code) =>
        {
            TestAssert.Equal(0ul, handle);
            TestAssert.Equal(0u, code);
            names.Add(name);
            WriteResponse(buffer, name);
            return 0;
        };
        int? result = EtwSessionClockQueryEntry.TryRun(ValidArgs(), stdout, stderr, native, new QueryTime());
        TestAssert.Equal<int?>(0, result);
        TestAssert.True(names.SequenceEqual(new[] { SystemName, ClrName }));
        TestAssert.Equal(string.Empty, stderr.ToString());
        TestAssert.True(JsonDocument.Parse(stdout.ToString()).RootElement.GetProperty("ready").GetBoolean());
        names.Clear();
        stdout.GetStringBuilder().Clear();
        int? notDiagnostic = EtwSessionClockQueryEntry.TryRun(["--capture-sustained-cpu"], stdout, stderr, native, new QueryTime());
        TestAssert.Equal<int?>(null, notDiagnostic);
        TestAssert.Equal(0, names.Count);
        TestAssert.Equal(string.Empty, stdout.ToString());
        int? malformed = EtwSessionClockQueryEntry.TryRun(["--capture-blender-cpu-reference", "--query-etw-session-clocks"], stdout, stderr, native, new QueryTime());
        TestAssert.Equal<int?>(2, malformed);
        TestAssert.Equal(0, names.Count);
        TestAssert.True(stderr.ToString().Contains("Usage:", StringComparison.Ordinal));
    }

    private static void EtwClockEntryRejectsInvalidArgumentsBeforeQuery()
    {
        string[][] invalid =
        [
            [], ["--query-etw-session-clocks"],
            ["--query-etw-session-clocks", "--run-id", RunId, "--system-session", SystemName],
            [.. ValidArgs(), "extra"],
            ["--query-etw-session-clocks", "--system-session", SystemName, "--run-id", RunId, "--clr-session", ClrName],
            ["--query-etw-session-clocks", "--run-id", RunId, "--system-session", SystemName, "--unknown", ClrName],
            ["--query-etw-session-clocks", "--run-id", "not-a-guid", "--system-session", SystemName, "--clr-session", ClrName],
            ["--query-etw-session-clocks", "--run-id", Guid.Empty.ToString(), "--system-session", SystemName, "--clr-session", ClrName],
            ["--query-etw-session-clocks", "--run-id", "", "--system-session", SystemName, "--clr-session", ClrName],
            ValidArgs("", ClrName), ValidArgs(" \t", ClrName), ValidArgs("system\0tail", ClrName),
            ValidArgs(new string('s', 1025), ClrName), ValidArgs(SystemName, ""), ValidArgs(SystemName, "\t"),
            ValidArgs(SystemName, "clr\0tail"), ValidArgs(SystemName, new string('c', 1025)),
            ValidArgs(SystemName, SystemName.ToUpperInvariant())
        ];
        foreach (string[] args in invalid)
        {
            int calls = 0;
            var result = Run((_, _, _, _) => { calls++; return 0; }, args);
            TestAssert.Equal(2, result.Status);
            TestAssert.Equal(0, calls);
            TestAssert.Equal(string.Empty, result.Output);
            TestAssert.True(result.Error.Contains("Usage:", StringComparison.Ordinal));
        }
    }

    private static void EtwClockQueryUsesX64ZeroedQueryBuffer()
    {
        var names = new List<string>();
        var result = Run((handle, name, buffer, code) =>
        {
            TestAssert.Equal(0ul, handle);
            TestAssert.Equal(0u, code);
            var expected = new byte[4220];
            Write32(expected, 0, 4220);
            Write32(expected, 44, 0x00020000);
            Write32(expected, 112, 2170);
            Write32(expected, 116, 120);
            TestAssert.True(expected.AsSpan().SequenceEqual(buffer));
            names.Add(name);
            WriteResponse(buffer, name);
            return 0;
        });
        TestAssert.Equal(0, result.Status);
        TestAssert.True(names.SequenceEqual(new[] { SystemName, ClrName }));
        var json = Read(result.Output);
        TestAssert.Equal(RunId, json.GetProperty("runId").GetString());
        TestAssert.Equal(Environment.ProcessId, json.GetProperty("processId").GetInt32());
        TestAssert.Equal(Environment.Version.ToString(), json.GetProperty("runtimeVersion").GetString());
        TestAssert.Equal(1000L, json.GetProperty("timestampFrequency").GetInt64());
        TestAssert.Equal(typeof(QueryTime).FullName, json.GetProperty("timestampSource").GetString());
        var sessions = json.GetProperty("sessions").EnumerateArray().ToArray();
        TestAssert.Equal(2, sessions.Length);
        for (int index = 0; index < 2; index++)
        {
            var row = sessions[index];
            TestAssert.Equal(index == 0 ? "system" : "clr", row.GetProperty("role").GetString());
            TestAssert.Equal(index == 0 ? SystemName : ClrName, row.GetProperty("requestedName").GetString());
            TestAssert.Equal(row.GetProperty("requestedName").GetString(), row.GetProperty("sessionName").GetString());
            TestAssert.Equal(10L + index * 20, row.GetProperty("queryStartedTimestamp").GetInt64());
            TestAssert.Equal(20L + index * 20, row.GetProperty("queryReturnedTimestamp").GetInt64());
            TestAssert.Equal(0u, row.GetProperty("win32Result").GetUInt32());
            TestAssert.Equal(1u, row.GetProperty("clientContext").GetUInt32());
            TestAssert.Equal("qpc", row.GetProperty("clock").GetString());
            TestAssert.Equal(ReturnedGuid, row.GetProperty("sessionGuid").GetString());
            TestAssert.Equal("0xFEDCBA9876543210", row.GetProperty("historicalContext").GetString());
            TestAssert.Equal(0x01000100u, row.GetProperty("logFileMode").GetUInt32());
            TestAssert.Equal("D:\\owned\\session.etl", row.GetProperty("logFileName").GetString());
            TestAssert.True(row.GetProperty("ready").GetBoolean());
            TestAssert.Equal(JsonValueKind.Null, row.GetProperty("error").ValueKind);
        }
    }

    private static void EtwClockQueryPreservesNonzeroStatusesWithoutDecoding()
    {
        int calls = 0;
        var result = Run((_, name, buffer, _) =>
        {
            WriteResponse(buffer, name);
            return ++calls == 1 ? 5u : 234u;
        });
        TestAssert.Equal(1, result.Status);
        TestAssert.Equal(2, calls);
        var rows = Read(result.Output).GetProperty("sessions").EnumerateArray().ToArray();
        for (int index = 0; index < 2; index++)
        {
            TestAssert.Equal(index == 0 ? 5u : 234u, rows[index].GetProperty("win32Result").GetUInt32());
            foreach (string field in new[] { "clientContext", "clock", "sessionGuid", "historicalContext", "sessionName", "logFileMode", "logFileName" })
                TestAssert.Equal(JsonValueKind.Null, rows[index].GetProperty(field).ValueKind);
            TestAssert.True(!rows[index].GetProperty("ready").GetBoolean());
        }
    }

    private static void EtwClockQueryRetainsUnsupportedClockValues()
    {
        foreach (var (raw, label) in new[] { (0u, "unknown"), (2u, "system_time"), (3u, "cpu_cycle"), (4u, "unknown"), (uint.MaxValue, "unknown") })
        {
            int calls = 0;
            var result = Run((_, name, buffer, _) =>
            {
                calls++;
                WriteResponse(buffer, name, raw);
                return 0;
            });
            TestAssert.Equal(1, result.Status);
            TestAssert.Equal(2, calls);
            var json = Read(result.Output);
            TestAssert.True(!json.GetProperty("ready").GetBoolean());
            foreach (var row in json.GetProperty("sessions").EnumerateArray())
            {
                TestAssert.Equal(raw, row.GetProperty("clientContext").GetUInt32());
                TestAssert.Equal(label, row.GetProperty("clock").GetString());
                TestAssert.True(!row.GetProperty("ready").GetBoolean());
            }
        }
    }

    private static void EtwClockQueryRejectsMalformedStringBounds()
    {
        (string Name, Action<byte[]> Mutate)[] corruptions =
        [
            ("short header", buffer => Write32(buffer, 0, 119)),
            ("oversized structure", buffer => Write32(buffer, 0, 4221)),
            ("logger outside returned size", buffer => Write32(buffer, 0, 120)),
            ("missing logger", buffer => Write32(buffer, 116, 0)),
            ("logger in header", buffer => Write32(buffer, 116, 118)),
            ("misaligned logger", buffer => Write32(buffer, 116, 121)),
            ("logger beyond buffer", buffer => Write32(buffer, 116, 4220)),
            ("logger last odd byte", buffer => Write32(buffer, 116, 4219)),
            ("logger integer overflow", buffer => Write32(buffer, 116, uint.MaxValue)),
            ("unterminated logger", buffer => FillNonzeroUtf16(buffer, 120)),
            ("misaligned filename", buffer => Write32(buffer, 112, 2171)),
            ("filename in header", buffer => Write32(buffer, 112, 40)),
            ("filename beyond buffer", buffer => Write32(buffer, 112, 4220)),
            ("unterminated filename", buffer => FillNonzeroUtf16(buffer, 2170)),
            ("invalid logger UTF16", buffer => { buffer[120] = 0; buffer[121] = 0xd8; buffer[122] = 0; buffer[123] = 0; }),
            ("invalid filename UTF16", buffer => { buffer[2170] = 0; buffer[2171] = 0xdc; buffer[2172] = 0; buffer[2173] = 0; })
        ];
        foreach (var (name, mutate) in corruptions)
        {
            int calls = 0;
            var result = Run((_, session, buffer, _) =>
            {
                WriteResponse(buffer, session);
                if (++calls == 1) mutate(buffer);
                return 0;
            });
            if (result.Status != 1) throw new InvalidOperationException($"Malformed {name} was accepted: {result.Output}");
            TestAssert.Equal(2, calls);
            var rows = Read(result.Output).GetProperty("sessions").EnumerateArray().ToArray();
            TestAssert.True(!rows[0].GetProperty("ready").GetBoolean());
            TestAssert.True(!string.IsNullOrEmpty(rows[0].GetProperty("error").GetString()));
            TestAssert.True(rows[1].GetProperty("ready").GetBoolean());
        }
    }

    private static void EtwClockQueryRejectsMismatchedIdentity()
    {
        var result = Run((_, name, buffer, _) =>
        {
            WriteResponse(buffer, name == SystemName ? "another owned session" : name);
            return 0;
        });
        TestAssert.Equal(1, result.Status);
        var rows = Read(result.Output).GetProperty("sessions").EnumerateArray().ToArray();
        TestAssert.Equal("another owned session", rows[0].GetProperty("sessionName").GetString());
        TestAssert.Equal(1u, rows[0].GetProperty("clientContext").GetUInt32());
        TestAssert.Equal(ReturnedGuid, rows[0].GetProperty("sessionGuid").GetString());
        TestAssert.True(!rows[0].GetProperty("ready").GetBoolean());
        TestAssert.True(rows[1].GetProperty("ready").GetBoolean());
    }

    private static void EtwClockQueryRetainsBothRowsAfterNativeException()
    {
        int calls = 0;
        var result = Run((_, name, buffer, _) =>
        {
            if (++calls == 1) throw new InvalidOperationException("injected native query failure");
            WriteResponse(buffer, name);
            return 0;
        });
        TestAssert.Equal(1, result.Status);
        TestAssert.Equal(2, calls);
        var rows = Read(result.Output).GetProperty("sessions").EnumerateArray().ToArray();
        TestAssert.Equal(2, rows.Length);
        TestAssert.Equal(JsonValueKind.Null, rows[0].GetProperty("win32Result").ValueKind);
        TestAssert.Equal(JsonValueKind.Null, rows[0].GetProperty("clientContext").ValueKind);
        TestAssert.True(rows[0].GetProperty("error").GetString()!.Contains("InvalidOperationException: injected native query failure", StringComparison.Ordinal));
        TestAssert.Equal(10L, rows[0].GetProperty("queryStartedTimestamp").GetInt64());
        TestAssert.Equal(20L, rows[0].GetProperty("queryReturnedTimestamp").GetInt64());
        TestAssert.True(!rows[0].GetProperty("ready").GetBoolean());
        TestAssert.True(rows[1].GetProperty("ready").GetBoolean());
    }

    private static void EtwClockQueryAcceptsCaseVariationAndOptionalFilename()
    {
        string system = new('s', 1024);
        string clr = " WPR owned clr ";
        var names = new List<string>();
        var result = Run((_, name, buffer, _) =>
        {
            names.Add(name);
            WriteResponse(buffer, name.ToUpperInvariant());
            if (name == system) Write32(buffer, 112, 0);
            else { buffer[2170] = 0; buffer[2171] = 0; }
            return 0;
        }, ValidArgs(system, clr));
        TestAssert.Equal(0, result.Status);
        TestAssert.True(names.SequenceEqual(new[] { system, clr }));
        var rows = Read(result.Output).GetProperty("sessions").EnumerateArray().ToArray();
        TestAssert.Equal(system.ToUpperInvariant(), rows[0].GetProperty("sessionName").GetString());
        TestAssert.Equal(clr.ToUpperInvariant(), rows[1].GetProperty("sessionName").GetString());
        TestAssert.Equal(JsonValueKind.Null, rows[0].GetProperty("logFileName").ValueKind);
        TestAssert.Equal(JsonValueKind.Null, rows[1].GetProperty("logFileName").ValueKind);
    }

    private static string[] ValidArgs(string system = SystemName, string clr = ClrName)
        => ["--query-etw-session-clocks", "--run-id", RunId, "--system-session", system, "--clr-session", clr];

    private static (int Status, string Output, string Error) Run(EtwControlTraceQuery native, string[]? args = null)
    {
        using var stdout = new StringWriter(CultureInfo.InvariantCulture);
        using var stderr = new StringWriter(CultureInfo.InvariantCulture);
        int status = EtwSessionClockQueryEntry.Run(args ?? ValidArgs(), stdout, stderr, native, new QueryTime());
        return (status, stdout.ToString(), stderr.ToString());
    }

    private static JsonElement Read(string output)
    {
        using var document = JsonDocument.Parse(output);
        return document.RootElement.Clone();
    }

    private static void WriteResponse(byte[] buffer, string name, uint clock = 1)
    {
        Array.Clear(buffer);
        Write32(buffer, 0, 4220);
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(8), 0xfedcba9876543210ul);
        Guid.Parse(ReturnedGuid).TryWriteBytes(buffer.AsSpan(24, 16));
        Write32(buffer, 40, clock);
        Write32(buffer, 44, 0x00020000);
        Write32(buffer, 48, 64);
        Write32(buffer, 64, 0x01000100);
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(104), 0x1122334455667788ul);
        Write32(buffer, 112, 2170);
        Write32(buffer, 116, 120);
        Encoding.Unicode.GetBytes(name + '\0').CopyTo(buffer, 120);
        Encoding.Unicode.GetBytes("D:\\owned\\session.etl\0").CopyTo(buffer, 2170);
    }

    private static void Write32(byte[] buffer, int offset, uint value)
        => BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(offset), value);

    private static void FillNonzeroUtf16(byte[] buffer, int offset)
    {
        for (int index = offset; index + 1 < buffer.Length; index += 2)
        {
            buffer[index] = (byte)'A';
            buffer[index + 1] = 0;
        }
    }

    private sealed class QueryTime : TimeProvider
    {
        private long _timestamp;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => _timestamp += 10;
    }
}
