using System.ComponentModel;
using System.Text.Json;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderRawCounterTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(BlenderRawCounterReadsSequentialProcessorsAndKeepsBoundaries), BlenderRawCounterReadsSequentialProcessorsAndKeepsBoundaries),
        (nameof(BlenderRawCounterKeepsSnapshotsIndependentWithoutReopening), BlenderRawCounterKeepsSnapshotsIndependentWithoutReopening),
        (nameof(BlenderRawCounterRejectsMissingCapabilitiesBeforeIo), BlenderRawCounterRejectsMissingCapabilitiesBeforeIo),
        (nameof(BlenderRawCounterRejectsInvalidHostAndTopologyBeforeIo), BlenderRawCounterRejectsInvalidHostAndTopologyBeforeIo),
        (nameof(BlenderRawCounterPreservesOpenAndLoadFailures), BlenderRawCounterPreservesOpenAndLoadFailures),
        (nameof(BlenderRawCounterPreservesShortAndFailedReturns), BlenderRawCounterPreservesShortAndFailedReturns),
        (nameof(BlenderRawCounterPreservesPartialSnapshotOnReadException), BlenderRawCounterPreservesPartialSnapshotOnReadException),
        (nameof(BlenderRawCounterStopsAfterAffinityFailure), BlenderRawCounterStopsAfterAffinityFailure),
        (nameof(BlenderRawCounterClosesOnceAndKeepsFailure), BlenderRawCounterClosesOnceAndKeepsFailure),
        (nameof(BlenderRawCounterKeepsCloseExceptionWithoutRetry), BlenderRawCounterKeepsCloseExceptionWithoutRetry),
        (nameof(BlenderRawCounterRejectsReadsOutsideOpenLifetime), BlenderRawCounterRejectsReadsOutsideOpenLifetime),
        (nameof(BlenderRawCounterRetainsOptionalCpuid15WithoutFrequency), BlenderRawCounterRetainsOptionalCpuid15WithoutFrequency),
        (nameof(BlenderRawCounterPreservesInitializationExceptionAndCleanup), BlenderRawCounterPreservesInitializationExceptionAndCleanup),
        (nameof(BlenderRawCounterSerializesRawFailureEvidence), BlenderRawCounterSerializesRawFailureEvidence)
    ];

    private static void BlenderRawCounterReadsSequentialProcessorsAndKeepsBoundaries()
    {
        var f = new Fixture();
        var trace = f.Reader.Open();
        Require(trace.Ok, "Opening with advertised counters must succeed.");
        Require(ReferenceEquals(trace, f.Reader.Trace), "Open must return the stored trace.");
        Require(trace.LogicalProcessors.SequenceEqual(new[] { new ProcessorAddress(1, 2), new ProcessorAddress(0, 5) }), "Preserve enumeration order.");
        Equal(new ProcessorAddress(1, 2), trace.Cpuid!.SampledOn);
        Equal(8L, trace.Calls[0].BeforeTimestamp);
        Equal(10L, trace.Calls[0].AfterTimestamp);
        Equal(10L, trace.Calls[1].BeforeTimestamp);
        Equal(13L, trace.Calls[1].AfterTimestamp);
        Equal(2L, trace.Calls[0].AfterTimestamp - trace.Calls[0].BeforeTimestamp);
        Equal(3L, trace.Calls[1].AfterTimestamp - trace.Calls[1].BeforeTimestamp);
        Require(f.Api.LoadedModule!.SequenceEqual(new byte[] { 1, 2, 3 }), "Load must receive the verified module.");
        f.Time.Now = 100;
        f.Events.Clear();
        f.Api.Returns.Enqueue((0, ulong.MaxValue - 7, 1));
        f.Api.Returns.Enqueue((0, 0, 1));
        f.Api.Returns.Enqueue((0, 1234, 1));
        f.Api.Returns.Enqueue((0, 4567, 1));

        var snapshot = f.Reader.ReadSnapshot();
        Require(snapshot.Ok && snapshot.Errors.Count == 0, "Complete reads must form a successful snapshot.");
        Equal("pin:1:2,read:E8:1:2,read:E7:1:2,unpin:1:2,pin:0:5,read:E8:0:5,read:E7:0:5,unpin:0:5", string.Join(',', f.Events));
        Equal(100L, snapshot.StartedTimestamp);
        Equal(152L, snapshot.EndedTimestamp);
        Equal(1000L, snapshot.TimestampFrequency);
        Equal(FakeTime.Origin.AddMilliseconds(100), snapshot.StartedUtc);
        Equal(FakeTime.Origin.AddMilliseconds(152), snapshot.EndedUtc);
        var first = snapshot.Processors[0].Frame;
        var second = snapshot.Processors[1].Frame;
        Equal(103L, first.Aperf!.BeforeTimestamp);
        Equal(110L, first.Aperf.AfterTimestamp);
        Equal(110L, first.Mperf!.BeforeTimestamp);
        Equal(121L, first.Mperf.AfterTimestamp);
        Equal(129L, second.Aperf!.BeforeTimestamp);
        Equal(136L, second.Aperf.AfterTimestamp);
        Equal(136L, second.Mperf!.BeforeTimestamp);
        Equal(147L, second.Mperf.AfterTimestamp);
        Equal(ulong.MaxValue - 7, first.Aperf.RawValue!.Value);
        Equal(0UL, first.Mperf.RawValue!.Value);
        Equal(1234UL, second.Aperf.RawValue!.Value);
        Equal(4567UL, second.Mperf.RawValue!.Value);
        foreach (var row in snapshot.Processors)
        {
            Require(row.Errors.Count == 0, "Successful rows have no error.");
            foreach (var call in new[] { row.Frame.Aperf!, row.Frame.Mperf! })
            {
                Equal(0, call.NtStatus);
                Equal(1UL, call.ReturnedCount!.Value);
                Equal(1000L, call.TimestampFrequency);
                Equal(FakeTime.Origin.AddMilliseconds(call.BeforeTimestamp), call.BeforeUtc);
                Equal(FakeTime.Origin.AddMilliseconds(call.AfterTimestamp), call.AfterUtc);
            }
        }
        Require(f.Reader.Close().Ok, "Successful close must be retained.");
    }

    private static void BlenderRawCounterKeepsSnapshotsIndependentWithoutReopening()
    {
        var f = new Fixture();
        var trace = f.Reader.Open();
        Require(ReferenceEquals(trace, f.Reader.Open()), "A second Open must return the original trace.");
        var first = f.Reader.ReadSnapshot();
        var second = f.Reader.ReadSnapshot();
        Require(first.Ok && second.Ok, "Each requested snapshot must complete.");
        Equal(1001UL, first.Processors[0].Frame.Aperf!.RawValue!.Value);
        Equal(1005UL, second.Processors[0].Frame.Aperf!.RawValue!.Value);
        Require(!ReferenceEquals(first.Processors[0].Frame, second.Processors[0].Frame), "Do not reuse mutable frames across snapshots.");
        Equal(1, f.Api.OpenCount);
        Equal(1, f.Api.LoadCount);
        Equal(1, f.Platform.EnumerationCount);
        f.Reader.Dispose();
        Require(ReferenceEquals(trace, f.Reader.Open()), "Closed readers must not reopen.");
        Equal(1, f.Api.OpenCount);
        Require(!f.Reader.ReadSnapshot().Ok, "Closed readers cannot sample.");
    }

    private static void BlenderRawCounterRejectsMissingCapabilitiesBeforeIo()
    {
        foreach (bool missingLeaf in new[] { true, false })
        {
            var f = new Fixture();
            f.Platform.MaxLeaf = missingLeaf ? 5U : 0x15U;
            f.Platform.Leaf6 = new(64, 7, 0, 9);
            var trace = f.Reader.Open();
            Require(!trace.Ok, "Missing CPUID support must reject sampling.");
            Require(trace.Errors.Contains(missingLeaf ? "cpuid_leaf_6_unavailable" : "aperf_mperf_not_advertised"), "Keep the specific capability error.");
            Equal(f.Platform.MaxLeaf, trace.MaxBasicLeaf!.Value);
            if (!missingLeaf) Equal(new CpuidRegisters(64, 7, 0, 9), trace.Cpuid!.Leaf6);
            Require(!f.Reader.ReadSnapshot().Ok, "Unsupported hardware must not produce a complete snapshot.");
            Equal(0, f.Api.OpenCount);
            Equal(0, f.Api.ReadCount);
            Equal(0, f.Api.CloseCount);
        }
    }

    private static void BlenderRawCounterRejectsInvalidHostAndTopologyBeforeIo()
    {
        foreach (int variant in new[] { 0, 1, 2, 3 })
        {
            var f = new Fixture();
            if (variant == 0) f.Platform.Host = new("OtherVendor", "other", 0, 0, 1);
            if (variant == 1) f.Platform.Processors = [];
            if (variant == 2) f.Platform.Processors = [new(0, 0), new(0, 0)];
            if (variant == 3) f.Platform.Processors = [new(0, 64)];
            var trace = f.Reader.Open();
            Require(!trace.Ok && trace.Errors.Count > 0, "Invalid host/topology must fail before native IO.");
            Require(ReferenceEquals(trace, f.Reader.Open()), "An unsuccessful initialization is also single attempt.");
            Equal(0, f.Api.OpenCount);
            Equal(0, f.Api.ReadCount);
        }
    }

    private static void BlenderRawCounterPreservesOpenAndLoadFailures()
    {
        foreach (int variant in new[] { 0, 1, 2, 3 })
        {
            var f = new Fixture();
            if (variant == 0) { f.Api.OpenStatus = -11; f.Api.OpenHandle = 0; }
            if (variant == 1) { f.Api.OpenStatus = -11; }
            if (variant == 2) f.Api.OpenHandle = 0;
            if (variant == 3) f.Api.LoadStatus = -12;
            var trace = f.Reader.Open();
            Require(!trace.Ok, "Native open/load failure must not become ready.");
            Equal(f.Api.OpenStatus, trace.Calls[0].NtStatus);
            Equal(variant == 3 ? 1 : 0, f.Api.LoadCount);
            if (variant == 3) Equal(-12, trace.Calls.Single(call => call.Operation == "load").NtStatus);
            Require(trace.CloseResult is not null, "Initialization failure must save cleanup.");
            Equal(variant is 1 or 3, trace.CloseResult!.Attempted);
            f.Reader.Open();
            f.Reader.Dispose();
            Equal(1, f.Api.OpenCount);
            Equal(variant is 1 or 3 ? 1 : 0, f.Api.CloseCount);
            Require(!f.Reader.ReadSnapshot().Ok, "Failed initialization must not allow reads.");
            Equal(0, f.Api.ReadCount);
        }
    }

    private static void BlenderRawCounterPreservesShortAndFailedReturns()
    {
        foreach (nuint count in new nuint[] { 0, 2 })
        {
            var f = new Fixture();
            f.Reader.Open();
            f.Api.Returns.Enqueue((0, ulong.MaxValue, count));
            f.Api.Returns.Enqueue((unchecked((int)0xC0000001), 0xABC, 1));
            var snapshot = f.Reader.ReadSnapshot();
            Require(!snapshot.Ok && snapshot.Errors.Count >= 2, "Both read failures must remain visible.");
            var row = snapshot.Processors[0];
            Require(row.Errors.Any(error => error.Contains("0xE8")) && row.Errors.Any(error => error.Contains("0xE7")), "Retain both register errors.");
            Equal(ulong.MaxValue, row.Frame.Aperf!.RawValue!.Value);
            Equal((ulong)count, row.Frame.Aperf.ReturnedCount!.Value);
            Equal(unchecked((int)0xC0000001), row.Frame.Mperf!.NtStatus);
            Equal(0xABCUL, row.Frame.Mperf.RawValue!.Value);
            Equal(1UL, row.Frame.Mperf.ReturnedCount!.Value);
            Require(snapshot.Processors[1].Frame.Mperf is not null && snapshot.Processors[1].Errors.Count == 0, "A returned failure must not discard other LP records.");
            Equal(4, f.Api.ReadCount);
            f.Reader.Close();
        }
    }

    private static void BlenderRawCounterPreservesPartialSnapshotOnReadException()
    {
        var f = new Fixture();
        f.Platform.Processors = [new(1, 2), new(0, 5), new(0, 7)];
        f.Reader.Open();
        f.Api.ThrowReadNumber = 4;
        var snapshot = f.Reader.ReadSnapshot();
        Require(!snapshot.Ok, "An interrupted sweep must be incomplete.");
        Equal(3, snapshot.Processors.Count);
        Require(snapshot.Processors[0].Frame.Mperf is not null, "Keep earlier complete LPs.");
        Require(snapshot.Processors[1].Frame.Aperf is not null && snapshot.Processors[1].Frame.Mperf is null, "Keep the completed APERF without fabricating MPERF.");
        Require(snapshot.Processors[1].Errors.Any(error => error.Contains("synthetic_read")), "Keep the read exception.");
        Require(snapshot.Processors[2].Frame.Aperf is null && snapshot.Processors[2].Errors.Contains("not_attempted"), "Explicitly retain unattempted LPs.");
        Require(snapshot.EndedTimestamp > snapshot.StartedTimestamp && f.Platform.Current is null, "Finish timing and restore affinity on exception.");
        Equal(4, f.Api.ReadCount);
        Require(!f.Reader.ReadSnapshot().Ok, "An exception faults the reader until close.");
        Equal(4, f.Api.ReadCount);
        f.Reader.Close();
    }

    private static void BlenderRawCounterStopsAfterAffinityFailure()
    {
        foreach (bool restoreFailure in new[] { false, true })
        {
            var f = new Fixture();
            f.Reader.Open();
            if (restoreFailure) f.Platform.FailRestore = true;
            else f.Platform.FailPin = new ProcessorAddress(0, 5);
            var snapshot = f.Reader.ReadSnapshot();
            Require(!snapshot.Ok, "Pin/restore failure must invalidate the snapshot.");
            Require(snapshot.Processors[0].Frame.Mperf is not null, "Completed raw calls survive affinity failure.");
            Require(snapshot.Errors.Any(error => error.Contains("Win32Exception") && error.Contains("5")), "Retain native affinity error code.");
            Require(snapshot.Processors[1].Frame.Aperf is null, "Do not read after affinity becomes uncertain.");
            Equal(2, f.Api.ReadCount);
            Require(!f.Reader.ReadSnapshot().Ok, "Do not retry a faulted sweep implicitly.");
            Equal(2, f.Api.ReadCount);
            f.Reader.Close();
        }
    }

    private static void BlenderRawCounterClosesOnceAndKeepsFailure()
    {
        var f = new Fixture();
        f.Reader.Open();
        f.Api.CloseStatus = -17;
        f.Time.Now = 200;
        var result = f.Reader.Close();
        Require(!result.Ok && result.Attempted, "Close failure must be explicit.");
        Equal(-17, result.Call!.NtStatus);
        Equal(200L, result.Call.BeforeTimestamp);
        Equal(217L, result.Call.AfterTimestamp);
        Equal(1000L, result.Call.TimestampFrequency);
        Require(ReferenceEquals(result, f.Reader.Trace.CloseResult) && ReferenceEquals(result, f.Reader.Close()), "Keep the original close outcome.");
        f.Reader.Dispose();
        Equal(1, f.Api.CloseCount);
        Require(!f.Reader.Trace.Ok && f.Reader.Trace.Errors.Contains("close_failed"), "Close failure must invalidate the lifecycle trace.");
        Equal(3, f.Reader.Trace.Calls.Count);
        Require(!f.Reader.ReadSnapshot().Ok, "Do not use a closed handle.");
    }

    private static void BlenderRawCounterKeepsCloseExceptionWithoutRetry()
    {
        var f = new Fixture();
        f.Reader.Open();
        f.Api.ThrowClose = true;
        var result = f.Reader.Close();
        Require(!result.Ok && result.Attempted && result.Call is null, "A thrown close has no native status to invent.");
        Require(f.Reader.Trace.Errors.Any(error => error.Contains("close_exception") && error.Contains("6")), "Keep the close exception and native code.");
        Require(!f.Reader.Trace.Ok, "Close exception must invalidate the trace.");
        Require(ReferenceEquals(result, f.Reader.Close()), "Never retry a close exception.");
        f.Reader.Dispose();
        Equal(1, f.Api.CloseCount);
    }

    private static void BlenderRawCounterRejectsReadsOutsideOpenLifetime()
    {
        var f = new Fixture();
        var before = f.Reader.ReadSnapshot();
        Require(!before.Ok && before.Errors.Contains("not_open"), "Never return an empty successful snapshot.");
        Equal(0, f.Api.ReadCount);
        var close = f.Reader.Close();
        Require(close.Ok && !close.Attempted && close.Call is null, "Closing an unused reader performs no native IO.");
        Require(!f.Reader.Open().Ok, "Close-before-open consumes the reader lifetime.");
        Equal(0, f.Api.OpenCount);
        Equal(0, f.Api.CloseCount);
        var active = new Fixture();
        active.Reader.Open();
        active.Reader.Close();
        var after = active.Reader.ReadSnapshot();
        Require(!after.Ok && after.Processors.All(row => row.Frame.Aperf is null && row.Errors.Contains("not_attempted")), "A closed snapshot retains processor identities without fabricated reads.");
    }

    private static void BlenderRawCounterRetainsOptionalCpuid15WithoutFrequency()
    {
        foreach (bool available in new[] { false, true })
        {
            var f = new Fixture();
            f.Platform.MaxLeaf = available ? 0x15U : 6U;
            f.Platform.Leaf15 = new(0, 0, 0, 77);
            var trace = f.Reader.Open();
            Require(trace.Ok, "CPUID15 is optional raw reference, not a readiness gate.");
            Equal(available, trace.Cpuid!.Leaf15.HasValue);
            if (available) Equal(new CpuidRegisters(0, 0, 0, 77), trace.Cpuid.Leaf15!.Value);
            Require(trace.Cpuid.TscFrequencyHz is null, "Do not calculate frequency from reference fields.");
            Equal(0, f.Api.ReadCount);
            f.Reader.Close();
        }
    }

    private static void BlenderRawCounterPreservesInitializationExceptionAndCleanup()
    {
        var cpuid = new Fixture();
        cpuid.Platform.ThrowCpuidLeaf = 0x15;
        var rejected = cpuid.Reader.Open();
        Require(!rejected.Ok && rejected.Cpuid!.AperfMperfSupported, "Retain CPUID06 when a later reference read throws.");
        Equal(0, cpuid.Api.OpenCount);
        var load = new Fixture();
        load.Api.ThrowLoad = true;
        load.Api.CloseStatus = -19;
        var trace = load.Reader.Open();
        Require(!trace.Ok && trace.Errors.Any(error => error.Contains("synthetic_load")), "Initialization exceptions must return a partial trace.");
        Equal(0, trace.Calls.Single(call => call.Operation == "open").NtStatus);
        Require(trace.CloseResult is { Ok: false, Attempted: true }, "Keep failed cleanup after initialization exception.");
        Equal(-19, trace.CloseResult!.Call!.NtStatus);
        load.Reader.Dispose();
        Equal(1, load.Api.CloseCount);
    }

    private static void BlenderRawCounterSerializesRawFailureEvidence()
    {
        var f = new Fixture();
        f.Reader.Open();
        f.Time.Now = 100;
        f.Api.Returns.Enqueue((-23, ulong.MaxValue, 0));
        var snapshot = f.Reader.ReadSnapshot();
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(snapshot));
        var root = json.RootElement;
        Require(!root.GetProperty("Ok").GetBoolean(), "Saved failure must remain failed.");
        Equal(100L, root.GetProperty("StartedTimestamp").GetInt64());
        var row = root.GetProperty("Processors")[0];
        Equal(1, row.GetProperty("Processor").GetProperty("Group").GetInt32());
        Equal(2, row.GetProperty("Processor").GetProperty("Number").GetInt32());
        var call = row.GetProperty("Frame").GetProperty("Aperf");
        Equal(-23, call.GetProperty("NtStatus").GetInt32());
        Equal(ulong.MaxValue, call.GetProperty("RawValue").GetUInt64());
        Equal(0UL, call.GetProperty("ReturnedCount").GetUInt64());
        Equal(103L, call.GetProperty("BeforeTimestamp").GetInt64());
        Equal(110L, call.GetProperty("AfterTimestamp").GetInt64());
        Require(row.GetProperty("Errors").GetArrayLength() > 0, "Save the LP error alongside its raw values.");
        f.Reader.Close();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Equal<T>(T expected, T actual) =>
        Require(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected {expected}; actual {actual}.");

    private sealed class Fixture
    {
        public FakeTime Time { get; } = new();
        public List<string> Events { get; } = [];
        public FakePlatform Platform { get; }
        public FakeApi Api { get; }
        public BlenderRawCounterReader Reader { get; }

        public Fixture()
        {
            Platform = new(Time, Events);
            Api = new(Time, Events, Platform);
            Reader = new(Api, [1, 2, 3], Platform, Time);
        }
    }

    private sealed class FakeTime : TimeProvider
    {
        public static readonly DateTimeOffset Origin = new(2026, 11, 29, 0, 0, 0, TimeSpan.Zero);
        public long Now { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Now;
        public override DateTimeOffset GetUtcNow() => Origin.AddMilliseconds(Now);
    }

    private sealed class FakePlatform(FakeTime time, List<string> events) : ICpuCapabilityPlatform
    {
        public HostIdentity Host { get; set; } = new("GenuineIntel", "Intel Core i5-11400H", 0x806D1, 64, 1);
        public IReadOnlyList<ProcessorAddress> Processors { get; set; } = [new(1, 2), new(0, 5)];
        public ProcessorAddress? Current { get; private set; }
        public ProcessorAddress? FailPin { get; set; }
        public bool FailRestore { get; set; }
        public uint MaxLeaf { get; set; } = 0x15;
        public uint? ThrowCpuidLeaf { get; set; }
        public CpuidRegisters Leaf6 { get; set; } = new(64, 7, 1, 9);
        public CpuidRegisters Leaf15 { get; set; } = new(2, 84, 19_200_000, 0);
        public int EnumerationCount { get; private set; }
        private readonly int _thread = Environment.CurrentManagedThreadId;
        public HostIdentity ReadHost() => Host;
        public IReadOnlyList<ProcessorAddress> EnumerateLogicalProcessors() { EnumerationCount++; return Processors; }
        public IDisposable Pin(ProcessorAddress processor)
        {
            Require(Environment.CurrentManagedThreadId == _thread && Current is null, "Pin on one thread, without overlapping LP scopes.");
            if (FailPin == processor) throw new Win32Exception(5, "synthetic_pin");
            Current = processor;
            time.Now += 3;
            events.Add($"pin:{processor.Group}:{processor.Number}");
            return new Scope(() =>
            {
                time.Now += 5;
                events.Add($"unpin:{processor.Group}:{processor.Number}");
                Current = null;
                if (FailRestore) throw new InvalidOperationException("affinity_restore_failed", new Win32Exception(5, "synthetic_restore"));
            });
        }
        public CpuidRegisters ReadCpuid(uint leaf, uint subleaf)
        {
            Require(Current == Processors[0] && subleaf == 0, "CPUID must use the first enumerated LP and subleaf zero.");
            if (ThrowCpuidLeaf == leaf) throw new InvalidOperationException("synthetic_cpuid");
            return leaf switch { 0 => new(MaxLeaf, 0, 0, 0), 6 => Leaf6, 0x15 => Leaf15, _ => throw new InvalidOperationException("Unexpected CPUID leaf.") };
        }
        private sealed class Scope(Action restore) : IDisposable
        {
            public void Dispose() => restore();
        }
    }

    private sealed class FakeApi(FakeTime time, List<string> events, FakePlatform platform) : IPawnIoApi
    {
        public int OpenCount { get; private set; }
        public int LoadCount { get; private set; }
        public int ReadCount { get; private set; }
        public int CloseCount { get; private set; }
        public int OpenStatus { get; set; }
        public int LoadStatus { get; set; }
        public int CloseStatus { get; set; }
        public nint OpenHandle { get; set; } = 42;
        public byte[]? LoadedModule { get; private set; }
        public int ThrowReadNumber { get; set; }
        public bool ThrowLoad { get; set; }
        public bool ThrowClose { get; set; }
        public Queue<(int Status, ulong Value, nuint Count)> Returns { get; } = new();
        private readonly int _thread = Environment.CurrentManagedThreadId;
        public int Open(out nint handle) { OpenCount++; time.Now += 2; handle = OpenHandle; return OpenStatus; }
        public int Load(nint handle, byte[] module)
        {
            Require(handle == OpenHandle, "Load only the independently opened handle.");
            LoadCount++; LoadedModule = module; time.Now += 3;
            if (ThrowLoad) throw new InvalidOperationException("synthetic_load");
            return LoadStatus;
        }
        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
        {
            Require(handle == OpenHandle && platform.Current is not null && Environment.CurrentManagedThreadId == _thread, "Read only the owned handle on the pinned caller thread.");
            Require(msr is 0xE8 or 0xE7, "No package or other MSR reads are permitted.");
            var processor = platform.Current!.Value;
            events.Add($"read:{msr:X}:{processor.Group}:{processor.Number}");
            ReadCount++; time.Now += msr == 0xE8 ? 7 : 11;
            if (ReadCount == ThrowReadNumber) throw new InvalidOperationException("synthetic_read");
            var result = Returns.Count == 0 ? (Status: 0, Value: 1000UL + (ulong)ReadCount, Count: (nuint)1) : Returns.Dequeue();
            value = result.Value; returnedCount = result.Count;
            return result.Status;
        }
        public int Close(nint handle)
        {
            Require(handle == OpenHandle, "Close only the owned handle.");
            CloseCount++; time.Now += 17;
            if (ThrowClose) throw new Win32Exception(6, "synthetic_close");
            return CloseStatus;
        }
    }
}
