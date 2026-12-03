using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace PerformanceTuner.CpuTemperature.Tests;

internal static class TestProgram
{
    private static readonly string Workspace = Path.GetFullPath(typeof(TestProgram).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "TestWorkspace").Value!);

    private static int Main()
    {
        var cases = DtsReaderTests.Cases.Concat(CpuCapabilityProbeTests.Cases).Concat(Cases()).ToArray();
        int failures = 0;
        foreach (var (name, body) in cases)
        {
            try { body(); Console.WriteLine($"PASS {name}"); }
            catch (Exception error) { failures++; Console.Error.WriteLine($"FAIL {name}: {error}"); }
        }
        Console.WriteLine($"{cases.Length - failures}/{cases.Length} passed. Pure fake inputs; no native DLL or CPU query.");
        return failures == 0 ? 0 : 1;
    }

    private static IEnumerable<(string Name, Action Body)> Cases()
    {
        yield return ("Capture keeps 60 separately timed equal readings and closes once", CaptureCompletes);
        yield return ("Capture stops at submission budget after slow calls without catch-up", SlowCapture);
        yield return ("Capture retains a failed frame and close failure", FailedCapture);
        yield return ("Capture cancellation preserves frames and closes", CancelledCapture);
        yield return ("Capture closes after an unexpected injected read exception", ThrowingCapture);
        yield return ("Explicit switch rejects invocation before any collection or output", MissingSwitch);
        yield return ("Entry saves serializable partial raw output and returns failure", SavedFailure);
        yield return ("Fixed file digest rejects tampered dependency", DependencyHash);
        yield return ("Identity rejects wrong model brand capability and multiple packages", IdentityCheck);
        yield return ("Package topology parser handles variable records and rejects truncation", Topology);
        yield return ("SDK binding preserves NTSTATUS u64 length and fixed read function", NativeBinding);
    }

    private static void CaptureCompletes()
    {
        var clock = new Clock();
        var api = new Api(clock);
        var trace = new TemperatureTrace();
        TemperatureCapture.Run(trace, new DtsReader(api, [1], clock), clock, clock.Wait, default);
        Equal("capture_completed", trace.Status);
        Equal(60, trace.Samples.Count);
        Equal(1, api.Closes);
        Equal(29500d, trace.SamplingElapsedMs);
        Check(trace.Samples.All(s => s.Ok && s.TemperatureCelsius == 70));
        Check(trace.Samples.Zip(trace.Samples.Skip(1)).All(pair =>
            pair.First.Call!.BeforeTimestamp < pair.Second.Call!.BeforeTimestamp));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(trace));
        Equal(1UL, doc.RootElement.GetProperty("Open").GetProperty("TargetCall").GetProperty("ReturnedCount").GetUInt64());
    }

    private static void SlowCapture()
    {
        var clock = new Clock();
        var api = new Api(clock) { ReadDurationMs = 2000 };
        var trace = new TemperatureTrace();
        TemperatureCapture.Run(trace, new DtsReader(api, [1], clock), clock, clock.Wait, default);
        Equal(15, trace.Samples.Count);
        Equal(30000d, trace.SamplingElapsedMs);
        Equal(0, clock.Waits);
        Check(trace.Samples.All(s => s.Call!.AfterTimestamp - s.Call.BeforeTimestamp == 2000));
    }

    private static void FailedCapture()
    {
        var clock = new Clock();
        var api = new Api(clock) { FailRead = 3, CloseStatus = unchecked((int)0xC0000008) };
        var trace = new TemperatureTrace();
        TemperatureCapture.Run(trace, new DtsReader(api, [1], clock), clock, clock.Wait, default);
        Equal("capture_incomplete", trace.Status);
        Equal(3, trace.Samples.Count);
        Check(!trace.Samples[^1].Ok && trace.Samples[^1].TemperatureCelsius is null);
        Check(trace.Errors.Contains("package_read_failed") && trace.Errors.Contains("close_failed"));
        Equal(1, api.Closes);
    }

    private static void CancelledCapture()
    {
        var clock = new Clock();
        var api = new Api(clock);
        var trace = new TemperatureTrace();
        using var cancel = new CancellationTokenSource();
        TemperatureCapture.Run(trace, new DtsReader(api, [1], clock), clock, (delay, ct) =>
        {
            clock.Wait(delay, ct);
            if (api.PackageReads == 2) cancel.Cancel();
        }, cancel.Token);
        Equal(2, trace.Samples.Count);
        Check(trace.Cancelled && trace.Errors.Contains("capture_cancelled"));
        Equal("capture_incomplete", trace.Status);
        Equal(1, api.Closes);
    }

    private static void ThrowingCapture()
    {
        var clock = new Clock();
        var api = new Api(clock) { ThrowRead = 2 };
        var trace = new TemperatureTrace();
        Throws<InvalidOperationException>(() => TemperatureCapture.Run(trace,
            new DtsReader(api, [1], clock), clock, clock.Wait, default));
        Equal(1, trace.Samples.Count);
        Equal(1, api.Closes);
    }

    private static void MissingSwitch()
    {
        using var directory = new TestDirectory();
        bool called = false;
        Equal(2, Program.Run([], directory.Path, (_, _) => called = true));
        Equal(2, Program.Run(["--read-only", "extra"], directory.Path, (_, _) => called = true));
        Check(!called && Directory.GetFiles(directory.Path).Length == 0);
    }

    private static void SavedFailure()
    {
        using var directory = new TestDirectory();
        var clock = new Clock();
        var api = new Api(clock) { FailRead = 2 };
        Equal(1, Program.Run(["--read-only"], directory.Path, (trace, token) =>
        {
            TemperatureCapture.Run(trace, new DtsReader(api, [1], clock), clock, clock.Wait, token);
        }));
        string file = Directory.GetFiles(directory.Path).Single();
        byte[] original = File.ReadAllBytes(file);
        using var doc = JsonDocument.Parse(original);
        Equal("capture_incomplete", doc.RootElement.GetProperty("Status").GetString());
        Equal(2, doc.RootElement.GetProperty("Samples").GetArrayLength());
        Check(doc.RootElement.GetProperty("Close").GetProperty("Ok").GetBoolean());
        Throws<IOException>(() => { using var conflict = new FileStream(file, FileMode.CreateNew); });
        Check(original.SequenceEqual(File.ReadAllBytes(file)));
    }

    private static void DependencyHash()
    {
        using var directory = new TestDirectory();
        string path = System.IO.Path.Combine(directory.Path, "fake.dll");
        File.WriteAllBytes(path, [1, 2, 3]);
        string hash = Convert.ToHexString(SHA256.HashData(new byte[] { 1, 2, 3 }));
        Check(NativePawnIo.ReadVerifiedFile(path, hash).SequenceEqual(new byte[] { 1, 2, 3 }));
        File.WriteAllBytes(path, [1, 2, 4]);
        Throws<InvalidDataException>(() => NativePawnIo.ReadVerifiedFile(path, hash));
    }

    private static void IdentityCheck()
    {
        var valid = new HostIdentity("GenuineIntel", "11th Gen Intel(R) Core(TM) i5-11400H @ 2.70GHz", 0x806D1, 64, 1);
        Check(valid.Rejection is null && valid.Family == 6 && valid.Model == 0x8D);
        Check((valid with { Vendor = "Other" }).Rejection is not null);
        Check((valid with { Brand = "i7-11800H" }).Rejection is not null);
        Check((valid with { Leaf1Eax = 0x806C1 }).Rejection is not null);
        Equal("package_dts_not_supported", (valid with { Leaf6Eax = 0 }).Rejection);
        Equal("expected_single_cpu_package", (valid with { PackageCount = 2 }).Rejection);
    }

    private static void Topology()
    {
        byte[] record = new byte[48];
        BinaryPrimitives.WriteUInt32LittleEndian(record, 3);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), 48);
        Equal(1, NativeHost.CountPackages(record));
        Equal(2, NativeHost.CountPackages(record.Concat(record).ToArray()));
        Throws<InvalidDataException>(() => NativeHost.CountPackages(record.AsSpan(0, 7)));
        Throws<InvalidDataException>(() => NativeHost.CountPackages(record.AsSpan(0, 24)));
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), 0);
        Throws<InvalidDataException>(() => NativeHost.CountPackages(record));
    }

    private static unsafe void NativeBinding()
    {
        var requested = new List<string>();
        NativePawnIo.OpenCall open = (out nint handle) => { handle = unchecked((nint)0x1234567887654321); return 0; };
        NativePawnIo.LoadCall load = (handle, blob, length) =>
        {
            Equal(unchecked((nint)0x1234567887654321), handle); Equal((nuint)3, length);
            Check(blob[0] == 10 && blob[2] == 30); return 0;
        };
        NativePawnIo.ExecuteCall execute = (handle, name, input, inputCount, output, outputCount, returned) =>
        {
            Equal("ioctl_read_msr", Marshal.PtrToStringAnsi((nint)name));
            Equal((nuint)1, inputCount); Equal((nuint)1, outputCount); Equal(0x1B1UL, *input);
            *output = 0xFEDCBA98801E0000; *returned = 1;
            return unchecked((int)0xC0000022);
        };
        NativePawnIo.CloseCall close = handle => { Equal(unchecked((nint)0x1234567887654321), handle); return 0; };
        Dictionary<string, Delegate> exports = new()
        {
            ["pawnio_open_nt"] = open, ["pawnio_load_nt"] = load,
            ["pawnio_execute_nt"] = execute, ["pawnio_close_nt"] = close
        };
        using var api = new NativePawnIo(name =>
        {
            requested.Add(name);
            return Marshal.GetFunctionPointerForDelegate(exports[name]);
        });
        Equal(0, api.Open(out nint handle));
        Equal(0, api.Load(handle, [10, 20, 30]));
        Equal(unchecked((int)0xC0000022), api.ReadMsr(handle, 0x1B1, out ulong raw, out nuint count));
        Equal(0xFEDCBA98801E0000UL, raw); Equal((nuint)1, count);
        Equal(0, api.Close(handle));
        Equal(4, requested.Count);
        GC.KeepAlive(exports);
    }

    private sealed class Clock : TimeProvider
    {
        public long Milliseconds;
        public int Waits;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(Milliseconds);
        public void Wait(TimeSpan delay, CancellationToken token)
        {
            token.ThrowIfCancellationRequested(); Waits++; Milliseconds += (long)delay.TotalMilliseconds;
        }
    }

    private sealed class Api(Clock clock) : IPawnIoApi
    {
        public int PackageReads, Closes;
        public int FailRead, ThrowRead, CloseStatus;
        public long ReadDurationMs;
        public int Open(out nint handle) { handle = 1; return 0; }
        public int Load(nint handle, byte[] module) => 0;
        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint count)
        {
            count = 1;
            if (msr == 0x1A2) { value = 100UL << 16; return 0; }
            Equal(0x1B1U, msr);
            PackageReads++;
            if (PackageReads == ThrowRead) throw new InvalidOperationException("injected read failure");
            clock.Milliseconds += ReadDurationMs;
            value = 0x801E0000;
            return PackageReads == FailRead ? unchecked((int)0xC0000022) : 0;
        }
        public int Close(nint handle) { Closes++; return CloseStatus; }
    }

    private sealed class TestDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.GetFullPath(System.IO.Path.Combine(Workspace,
            ".test-data", "cpu-temperature-" + Guid.NewGuid().ToString("N")));
        public TestDirectory() => Directory.CreateDirectory(Path);
        public void Dispose()
        {
            string expectedRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(Workspace, ".test-data")) + System.IO.Path.DirectorySeparatorChar;
            if (!Path.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Test path escaped workspace.");
            Directory.Delete(Path, true);
        }
    }

    private static void Check(bool condition) { if (!condition) throw new InvalidOperationException("Assertion failed."); }
    private static void Equal<T>(T expected, T actual) => Check(EqualityComparer<T>.Default.Equals(expected, actual));
    private static void Throws<T>(Action body) where T : Exception
    {
        try { body(); } catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
