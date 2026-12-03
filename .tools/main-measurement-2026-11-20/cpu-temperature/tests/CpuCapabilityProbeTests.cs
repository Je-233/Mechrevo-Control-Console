using System.Buffers.Binary;
using System.Reflection;
using System.Text.Json;

namespace PerformanceTuner.CpuTemperature.Tests;

internal static class CpuCapabilityProbeTests
{
    private const int AccessDenied = unchecked((int)0xC0000022);

    public static IEnumerable<(string Name, Action Body)> Cases
    {
        get
        {
            yield return ("Capability probe reads only its fixed MSR list on every logical processor", ReadsFixedWhitelistTwice);
            yield return ("Capability probe leaves incomplete CPUID.15H frequency unavailable", MissingTscInputsStayUnavailable);
            yield return ("Capability probe skips APERF/MPERF reads when CPUID does not advertise them", MissingCounterCapabilitySkipsReads);
            yield return ("Capability probe retains failed counter output and does not derive a delta", FailedCounterHasNoDelta);
            yield return ("Capability probe rejects an unexpected host before opening PawnIO", RejectsHostBeforeOpen);
            yield return ("Capability probe restores affinity and closes PawnIO after sampling failure", SamplingFailureCleansUp);
            yield return ("Capability command rejects other arguments and serializes one injected result", CapabilityCommandContract);
            yield return ("Processor topology follows active masks across groups with numbering gaps", ActiveMaskTopology);
            yield return ("Capability probe records start and end spreads for both counter sweeps", CounterSweepTimingIsRecorded);
            yield return ("Capability probe uses APERF start and MPERF end boundaries", CounterSweepUsesDistinctBoundaries);
            yield return ("Capability probe records a long second-sweep pause without rejecting capture", LongSecondSweepPauseIsRecorded);
        }
    }

    private static void ReadsFixedWhitelistTwice()
    {
        var time = new ManualTime();
        var platform = new FakePlatform(
            [new ProcessorAddress(0, 0), new ProcessorAddress(1, 2)]);
        var api = new FakeApi(platform, time);
        CpuCapabilityTrace result = CpuCapabilityCapture.Run(api, [1, 2, 3], platform, time, time.Wait, default);

        Equal("capture_completed", result.Status);
        Equal(new uint[] { 0x606, 0x610, 0x614, 0xE8, 0xE7, 0xE8, 0xE7, 0xE8, 0xE7, 0xE8, 0xE7 },
            api.Reads.Select(read => read.Msr).ToArray());
        Check(api.Reads.All(read => read.Status == 0 && read.Count == 1));
        Equal(1, api.OpenCalls);
        Equal(1, api.LoadCalls);
        Equal(1, api.CloseCalls);
        Equal(1, time.Waits);
        Equal(500, time.LastWaitMs);
        Check(platform.Scopes.All(scope => scope.Disposed));
        Equal<bool?>(true, result.PackagePowerLimitLockBit63);
        Equal(true, result.Cpuid!.AperfMperfSupported);
        Equal<double?>(32_000_000d, result.Cpuid.TscFrequencyHz);
        Equal(2, result.Processors.Count);
        Check(result.Processors.All(processor => processor.AperfDelta is > 0 && processor.MperfDelta is > 0));
    }

    private static void MissingTscInputsStayUnavailable()
    {
        var time = new ManualTime();
        var platform = new FakePlatform([new ProcessorAddress(0, 0)])
        {
            Leaf15 = new(0, 4, 24_000_000, 0)
        };
        var result = CpuCapabilityCapture.Run(new FakeApi(platform, time), [1], platform, time, time.Wait, default);
        Check(result.Cpuid!.Leaf15 is not null);
        Equal<double?>(null, result.Cpuid.TscFrequencyHz);
        Equal("cpuid_15h_incomplete", result.Cpuid.TscFrequencyUnavailableReason);
    }

    private static void MissingCounterCapabilitySkipsReads()
    {
        var time = new ManualTime();
        var platform = new FakePlatform([new ProcessorAddress(0, 0)])
        {
            Leaf6 = new(0, 0, 0, 0)
        };
        var api = new FakeApi(platform, time);
        var result = CpuCapabilityCapture.Run(api, [1], platform, time, time.Wait, default);

        Equal("capture_completed", result.Status);
        Equal("aperf_mperf_not_advertised", result.CounterSkipReason);
        Equal(new uint[] { 0x606, 0x610, 0x614 }, api.Reads.Select(read => read.Msr).ToArray());
        Equal(0, result.Processors.Count);
    }

    private static void FailedCounterHasNoDelta()
    {
        var time = new ManualTime();
        var processor = new ProcessorAddress(0, 0);
        var platform = new FakePlatform([processor]);
        var api = new FakeApi(platform, time) { FailMsr = 0xE8, FailOnReadNumber = 2 };
        var result = CpuCapabilityCapture.Run(api, [1], platform, time, time.Wait, default);

        Equal("capture_incomplete", result.Status);
        var second = result.Processors[0].Second!;
        Equal(AccessDenied, second.Aperf!.NtStatus);
        Equal<ulong?>(0xA500000000000002, second.Aperf.RawValue);
        Equal<ulong?>(null, result.Processors[0].AperfDelta);
        Check(result.Errors.Contains("msr_read_failed:0xE8"));
        Equal(1, api.CloseCalls);
    }

    private static void RejectsHostBeforeOpen()
    {
        var time = new ManualTime();
        var platform = new FakePlatform([new ProcessorAddress(0, 0)])
        {
            Identity = new HostIdentity("Other", "Other CPU", 0, 0, 1)
        };
        var api = new FakeApi(platform, time);
        var result = CpuCapabilityCapture.Run(api, [1], platform, time, time.Wait, default);

        Equal("capture_incomplete", result.Status);
        Equal(0, api.OpenCalls);
        Equal(0, api.Reads.Count);
        Check(result.Errors.Contains("unexpected_cpu_identity"));
    }

    private static void SamplingFailureCleansUp()
    {
        var time = new ManualTime();
        var platform = new FakePlatform([new ProcessorAddress(0, 0)]);
        var api = new FakeApi(platform, time);
        platform.ThrowOnScopeDispose = 2;
        var result = CpuCapabilityCapture.Run(api, [1], platform, time, time.Wait, default);

        Equal("capture_incomplete", result.Status);
        Equal(1, api.CloseCalls);
        Check(platform.Scopes[1].Disposed);
        Check(result.Errors.Any(error => error.Contains("affinity_restore_failed", StringComparison.Ordinal)));
        JsonElement timing = ReadSerializedCounterSweepTiming(result);
        Equal(0d, timing.GetProperty("FirstSweepStartSpreadMs").GetDouble());
        Equal(0d, timing.GetProperty("FirstSweepEndSpreadMs").GetDouble());
        Equal(JsonValueKind.Null, timing.GetProperty("SecondSweepStartSpreadMs").ValueKind);
        Equal(JsonValueKind.Null, timing.GetProperty("SecondSweepEndSpreadMs").ValueKind);
    }

    private static void CapabilityCommandContract()
    {
        using var directory = new TemporaryDirectory();
        bool called = false;
        Equal(2, CpuCapabilityProgram.Run([], directory.Path, (_, _) => called = true));
        Equal(2, CpuCapabilityProgram.Run(["--read-capabilities", "extra"], directory.Path,
            (_, _) => called = true));
        Check(!called && Directory.GetFiles(directory.Path).Length == 0);

        Equal(0, CpuCapabilityProgram.Run(["--read-capabilities"], directory.Path, (trace, _) =>
        {
            called = true;
            trace.Status = "capture_completed";
            trace.CounterSweepTiming = new CpuCounterSweepTiming(1.25, 2.5, 3.75, 5d);
        }));
        using var document = JsonDocument.Parse(File.ReadAllBytes(Directory.GetFiles(directory.Path).Single()));
        Equal("capture_completed", document.RootElement.GetProperty("Status").GetString());
        JsonElement timing = document.RootElement.GetProperty("CounterSweepTiming");
        Equal(1.25, timing.GetProperty("FirstSweepStartSpreadMs").GetDouble());
        Equal(2.5, timing.GetProperty("FirstSweepEndSpreadMs").GetDouble());
        Equal(3.75, timing.GetProperty("SecondSweepStartSpreadMs").GetDouble());
        Equal(5d, timing.GetProperty("SecondSweepEndSpreadMs").GetDouble());
    }

    private static void ActiveMaskTopology()
    {
        byte[] record = new byte[128];
        BinaryPrimitives.WriteUInt32LittleEndian(record, 4);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), 128);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), 2);
        record[32] = 4;
        record[33] = 2;
        BinaryPrimitives.WriteUInt64LittleEndian(record.AsSpan(72), (1UL << 0) | (1UL << 3));
        record[80] = 6;
        record[81] = 1;
        BinaryPrimitives.WriteUInt64LittleEndian(record.AsSpan(120), 1UL << 5);

        Equal(new[] { new ProcessorAddress(0, 0), new ProcessorAddress(0, 3), new ProcessorAddress(1, 5) },
            WindowsCpuCapabilityPlatform.ParseActiveProcessors(record).ToArray());
        Throws<InvalidDataException>(() =>
            WindowsCpuCapabilityPlatform.ParseActiveProcessors(record.AsSpan(0, record.Length - 1)));

        BinaryPrimitives.WriteUInt64LittleEndian(record.AsSpan(72), 1UL << 1);
        Throws<InvalidDataException>(() => WindowsCpuCapabilityPlatform.ParseActiveProcessors(record));
    }

    private static void CounterSweepTimingIsRecorded()
    {
        var time = new ManualTime();
        var platform = new FakePlatform([new ProcessorAddress(0, 0), new ProcessorAddress(1, 2)]);
        var result = CpuCapabilityCapture.Run(new FakeApi(platform, time), [1], platform, time, time.Wait, default);

        Equal("capture_completed", result.Status);
        JsonElement timing = ReadSerializedCounterSweepTiming(result);
        Equal(2d, timing.GetProperty("FirstSweepStartSpreadMs").GetDouble());
        Equal(2d, timing.GetProperty("FirstSweepEndSpreadMs").GetDouble());
        Equal(2d, timing.GetProperty("SecondSweepStartSpreadMs").GetDouble());
        Equal(2d, timing.GetProperty("SecondSweepEndSpreadMs").GetDouble());
        Check(result.Processors.All(processor => processor.First?.Aperf is not null &&
            processor.First.Mperf is not null && processor.Second?.Aperf is not null && processor.Second.Mperf is not null));
    }

    private static void LongSecondSweepPauseIsRecorded()
    {
        var time = new ManualTime();
        var platform = new FakePlatform([new ProcessorAddress(0, 0), new ProcessorAddress(1, 2)])
        {
            PinStarting = pinNumber =>
            {
                if (pinNumber == 5) time.Advance(123);
            }
        };
        var result = CpuCapabilityCapture.Run(new FakeApi(platform, time), [1], platform, time, time.Wait, default);

        Equal("capture_completed", result.Status);
        JsonElement timing = ReadSerializedCounterSweepTiming(result);
        Equal(2d, timing.GetProperty("FirstSweepStartSpreadMs").GetDouble());
        Equal(2d, timing.GetProperty("FirstSweepEndSpreadMs").GetDouble());
        Equal(125d, timing.GetProperty("SecondSweepStartSpreadMs").GetDouble());
        Equal(125d, timing.GetProperty("SecondSweepEndSpreadMs").GetDouble());
        Check(result.Errors.Count == 0);
    }

    private static void CounterSweepUsesDistinctBoundaries()
    {
        var time = new ManualTime();
        var platform = new FakePlatform([new ProcessorAddress(0, 0), new ProcessorAddress(0, 1)]);
        var api = new FakeApi(platform, time)
        {
            AdditionalReadDelayMs = (processor, msr, readNumber) =>
                processor.Number != 1 ? 0 : (msr, readNumber) switch
                {
                    (0xE8, 2) => 3,
                    (0xE7, 2) => 5,
                    (0xE8, 4) => 7,
                    (0xE7, 4) => 11,
                    _ => 0
                }
        };
        CpuCapabilityTrace result = CpuCapabilityCapture.Run(api, [1], platform, time, time.Wait, default);

        Equal("capture_completed", result.Status);
        JsonElement timing = ReadSerializedCounterSweepTiming(result);
        Equal(2d, timing.GetProperty("FirstSweepStartSpreadMs").GetDouble());
        Equal(10d, timing.GetProperty("FirstSweepEndSpreadMs").GetDouble());
        Equal(2d, timing.GetProperty("SecondSweepStartSpreadMs").GetDouble());
        Equal(20d, timing.GetProperty("SecondSweepEndSpreadMs").GetDouble());
    }

    private static JsonElement ReadSerializedCounterSweepTiming(CpuCapabilityTrace result)
    {
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(result));
        return document.RootElement.GetProperty("CounterSweepTiming").Clone();
    }

    private sealed class FakePlatform(IReadOnlyList<ProcessorAddress> processors)
        : ICpuCapabilityPlatform
    {
        public HostIdentity Identity { get; set; } =
            new("GenuineIntel", "11th Gen Intel(R) Core(TM) i5-11400H @ 2.70GHz", 0x806D1, 64, 1);
        public CpuidRegisters Leaf6 { get; set; } = new(0, 0, 1, 0);
        public CpuidRegisters Leaf15 { get; set; } = new(3, 4, 24_000_000, 0);
        public List<FakeScope> Scopes { get; } = [];
        public int ThrowOnScopeDispose { get; set; }
        public Action<int>? PinStarting { get; set; }
        public ProcessorAddress? CurrentProcessor { get; private set; }

        public HostIdentity ReadHost() => Identity;
        public IReadOnlyList<ProcessorAddress> EnumerateLogicalProcessors() => processors;
        public CpuidRegisters ReadCpuid(uint leaf, uint subleaf) => leaf switch
        {
            0 => new(0x15, 0, 0, 0),
            6 => Leaf6,
            0x15 => Leaf15,
            _ => throw new InvalidOperationException($"Unexpected CPUID leaf 0x{leaf:X}.")
        };
        public IDisposable Pin(ProcessorAddress processor)
        {
            ProcessorAddress? previous = CurrentProcessor;
            CurrentProcessor = processor;
            int pinNumber = Scopes.Count + 1;
            PinStarting?.Invoke(pinNumber);
            var scope = new FakeScope(() => CurrentProcessor = previous, pinNumber == ThrowOnScopeDispose);
            Scopes.Add(scope);
            return scope;
        }

        internal sealed class FakeScope(Action restore, bool failRestore) : IDisposable
        {
            public bool Disposed { get; private set; }
            public void Dispose()
            {
                Disposed = true;
                restore();
                if (failRestore) throw new InvalidOperationException("affinity_restore_failed");
            }
        }
    }

    private sealed class FakeApi(FakePlatform platform, ManualTime time) : IPawnIoApi
    {
        public readonly record struct Read(uint Msr, int Status, ulong? Count);
        public List<Read> Reads { get; } = [];
        public int OpenCalls, LoadCalls, CloseCalls;
        public uint FailMsr;
        public int FailOnReadNumber;
        public Func<ProcessorAddress, uint, int, int>? AdditionalReadDelayMs { get; init; }

        public int Open(out nint handle) { OpenCalls++; handle = 1; return 0; }
        public int Load(nint handle, byte[] module) { LoadCalls++; return 0; }
        public int Close(nint handle) { CloseCalls++; return 0; }
        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
        {
            int sameRegisterRead = Reads.Count(read => read.Msr == msr) + 1;
            int status = msr == FailMsr && sameRegisterRead == FailOnReadNumber ? AccessDenied : 0;
            int processorIndex = platform.CurrentProcessor is { } processor ? processor.Number : 0;
            value = msr switch
            {
                0x606 => 0x000A0F06,
                0x610 => 1UL << 63 | 0x1234,
                0x614 => 0x1122334455667788,
                0xE8 => 0xA500000000000000UL + (ulong)processorIndex * 0x100 + (ulong)sameRegisterRead,
                0xE7 => 0xB600000000000000UL + (ulong)processorIndex * 0x100 + (ulong)sameRegisterRead,
                _ => throw new InvalidOperationException($"Unexpected MSR 0x{msr:X}.")
            };
            returnedCount = 1;
            Reads.Add(new(msr, status, (ulong)returnedCount));
            int additionalDelayMs = AdditionalReadDelayMs?.Invoke(platform.CurrentProcessor ?? default,
                msr, sameRegisterRead) ?? 0;
            time.Advance(1 + additionalDelayMs);
            return status;
        }
    }

    private sealed class ManualTime : TimeProvider
    {
        private long _milliseconds;
        public int Waits { get; private set; }
        public int LastWaitMs { get; private set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => _milliseconds;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(_milliseconds);
        public void Advance(int milliseconds) => _milliseconds += milliseconds;
        public void Wait(TimeSpan delay, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Waits++;
            LastWaitMs = (int)delay.TotalMilliseconds;
            Advance(LastWaitMs);
        }
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        private static readonly string Workspace = System.IO.Path.GetFullPath(
            typeof(TestProgram).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Single(attribute => attribute.Key == "TestWorkspace").Value!);
        public string Path { get; } = System.IO.Path.GetFullPath(System.IO.Path.Combine(Workspace,
            ".test-data", "cpu-capability-" + Guid.NewGuid().ToString("N")));
        public TemporaryDirectory() => Directory.CreateDirectory(Path);
        public void Dispose()
        {
            string expectedRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(Workspace, ".test-data"))
                + System.IO.Path.DirectorySeparatorChar;
            if (!Path.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Test path escaped workspace.");
            Directory.Delete(Path, true);
        }
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Assertion failed.");
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (expected is Array expectedArray && actual is Array actualArray)
        {
            Check(expectedArray.Cast<object>().SequenceEqual(actualArray.Cast<object>()));
            return;
        }
        Check(EqualityComparer<T>.Default.Equals(expected, actual));
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
