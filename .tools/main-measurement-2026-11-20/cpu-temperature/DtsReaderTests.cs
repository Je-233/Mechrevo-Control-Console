using System;
using System.Collections.Generic;

namespace PerformanceTuner.CpuTemperature;

internal static class DtsReaderTests
{
    private const int AccessDenied = unchecked((int)0xC0000022);
    private const int InvalidHandle = unchecked((int)0xC0000008);
    private static readonly byte[] TestModule = [0x01, 0x02, 0x03];

    public static IEnumerable<(string Name, Action Body)> Cases
    {
        get
        {
            yield return ("DTS computes temperature from measured target and preserves raw values", CalculatesTemperature);
            yield return ("DTS accepts zero delta as a valid hot reading", AcceptsZeroDelta);
            yield return ("DTS read failure never returns the previous temperature", DoesNotReuseFailedFrame);
            yield return ("DTS rejects nonzero informational read status", RejectsNonzeroStatus);
            yield return ("DTS rejects short package output", RejectsShortPackageOutput);
            yield return ("DTS rejects oversized package output", RejectsOversizedPackageOutput);
            yield return ("DTS rejects package data without its valid bit", RejectsMissingValidBit);
            yield return ("DTS rejects unconfirmed delta bit 23", RejectsBit23);
            yield return ("DTS target failure has no fallback and closes", TargetFailureCloses);
            yield return ("DTS short target output has no fallback and closes", ShortTargetCloses);
            yield return ("DTS zero target has no fallback and closes", ZeroTargetCloses);
            yield return ("DTS load failure preserves its close failure", LoadFailurePreservesCleanup);
            yield return ("DTS failed open with no handle does not close", FailedOpenHasNoHandle);
            yield return ("DTS partial open closes the returned handle", PartialOpenCloses);
            yield return ("DTS successful open with a null handle is rejected", NullHandleRejected);
            yield return ("DTS repeated close retains the first failure without retry", CloseFailureIsStable);
            yield return ("DTS equal values have separate acquisition times", EqualValuesHaveNewTimes);
            yield return ("DTS records the entire long read interval", LongReadPreservesTiming);
            yield return ("DTS prevents reads outside an open session", LifecyclePreventsReads);
            yield return ("DTS opens its single session at most once", OpenIsSingleUse);
        }
    }

    private static void CalculatesTemperature()
    {
        var time = new ManualTime();
        var api = new FakeApi(time,
            new ReadStep(0x1A2, 0, 0xABCD000000690000UL, 1, TimeSpan.Zero),
            new ReadStep(0x1B1, 0, 0x8000000080190000UL, 1, TimeSpan.FromMilliseconds(2)));
        var reader = new DtsReader(api, TestModule, time);
        DtsOpenResult opened = reader.Open();
        Check(opened.Ok, "Expected successful open.");
        Equal<int?>(105, opened.TargetCelsius);
        Equal<ulong?>(0xABCD000000690000UL, opened.TargetCall!.RawValue);
        Check(ReferenceEquals(TestModule, api.LoadedModule), "The supplied verified module must be loaded.");

        DtsReadResult read = reader.Read();
        Check(read.Ok, "Expected valid package temperature.");
        Equal<int?>(25, read.DeltaCelsius);
        Equal<int?>(80, read.TemperatureCelsius);
        Equal<ulong?>(0x8000000080190000UL, read.Call!.RawValue);
        Equal<ulong?>(1, read.Call.ReturnedCount);
        Equal(0, read.Call.NtStatus);
        Equal<uint?>(0x1B1, read.Call.Msr);
        Check(reader.Close().Ok, "Close should succeed.");
        Equal(1, api.OpenCalls);
        Equal(1, api.LoadCalls);
        Equal(1, api.CloseCalls);
        Equal(2, api.ReadAddresses.Count);
        Equal(0x1A2U, api.ReadAddresses[0]);
        Equal(0x1B1U, api.ReadAddresses[1]);
    }

    private static void AcceptsZeroDelta()
    {
        var (reader, _, _) = OpenReady(new ReadStep(0x1B1, 0, 0x80000000, 1, TimeSpan.Zero));
        DtsReadResult result = reader.Read();
        Check(result.Ok, "Zero delta must not be treated as missing data.");
        Equal<int?>(0, result.DeltaCelsius);
        Equal<int?>(100, result.TemperatureCelsius);
        reader.Close();
    }

    private static void DoesNotReuseFailedFrame()
    {
        var (reader, _, _) = OpenReady(
            new ReadStep(0x1B1, 0, 0x801E0000, 1, TimeSpan.Zero),
            new ReadStep(0x1B1, AccessDenied, 0x80000000, 1, TimeSpan.Zero));
        Equal<int?>(70, reader.Read().TemperatureCelsius);
        DtsReadResult failed = reader.Read();
        FailedWithoutTemperature(failed, "package_read_failed");
        Equal(AccessDenied, failed.Call!.NtStatus);
        Equal<ulong?>(0x80000000, failed.Call.RawValue);
        Equal<ulong?>(1, failed.Call.ReturnedCount);
        reader.Close();
    }

    private static void RejectsNonzeroStatus()
    {
        var (reader, _, _) = OpenReady(new ReadStep(0x1B1, 0x103, 0x80000000, 1, TimeSpan.Zero));
        DtsReadResult failed = reader.Read();
        FailedWithoutTemperature(failed, "package_read_failed");
        Equal(0x103, failed.Call!.NtStatus);
        reader.Close();
    }

    private static void RejectsShortPackageOutput()
    {
        var (reader, _, _) = OpenReady(new ReadStep(0x1B1, 0, 0x80000000, 0, TimeSpan.Zero));
        FailedWithoutTemperature(reader.Read(), "package_return_count");
        reader.Close();
    }

    private static void RejectsOversizedPackageOutput()
    {
        var (reader, _, _) = OpenReady(new ReadStep(0x1B1, 0, 0x80000000, 2, TimeSpan.Zero));
        FailedWithoutTemperature(reader.Read(), "package_return_count");
        reader.Close();
    }

    private static void RejectsMissingValidBit()
    {
        var (reader, _, _) = OpenReady(new ReadStep(0x1B1, 0, 0x001E0000, 1, TimeSpan.Zero));
        FailedWithoutTemperature(reader.Read(), "package_reading_invalid");
        reader.Close();
    }

    private static void RejectsBit23()
    {
        var (reader, _, _) = OpenReady(new ReadStep(0x1B1, 0, 0x80810000, 1, TimeSpan.Zero));
        DtsReadResult failed = reader.Read();
        FailedWithoutTemperature(failed, "package_delta_bit23_set");
        Equal<ulong?>(0x80810000, failed.Call!.RawValue);
        reader.Close();
    }

    private static void TargetFailureCloses()
    {
        var time = new ManualTime();
        var api = new FakeApi(time, new ReadStep(0x1A2, AccessDenied, 0x00640000, 1, TimeSpan.Zero));
        var reader = new DtsReader(api, TestModule, time);
        DtsOpenResult result = reader.Open();
        FailedOpen(result, "target_read_failed");
        Equal(AccessDenied, result.TargetCall!.NtStatus);
        Check(result.Cleanup!.Attempted && result.Cleanup.Ok, "Target failure must close.");
        Equal(1, api.CloseCalls);
        Check(!reader.Read().Ok, "Target failure must not enable reading.");
        Equal(1, api.ReadAddresses.Count);
        reader.Close();
        Equal(1, api.CloseCalls);
    }

    private static void ShortTargetCloses()
    {
        var time = new ManualTime();
        var api = new FakeApi(time, new ReadStep(0x1A2, 0, 0x00640000, 0, TimeSpan.Zero));
        var reader = new DtsReader(api, TestModule, time);
        DtsOpenResult result = reader.Open();
        FailedOpen(result, "target_return_count");
        Equal<ulong?>(0, result.TargetCall!.ReturnedCount);
        Equal(1, api.CloseCalls);
    }

    private static void ZeroTargetCloses()
    {
        var time = new ManualTime();
        var api = new FakeApi(time, new ReadStep(0x1A2, 0, 0xFFFFFFFFFF00FFFFUL, 1, TimeSpan.Zero));
        var reader = new DtsReader(api, TestModule, time);
        DtsOpenResult result = reader.Open();
        FailedOpen(result, "target_zero");
        Equal(1, api.ReadAddresses.Count);
        Equal(1, api.CloseCalls);
        Check(!reader.Read().Ok, "A missing target must not fall back to 100 C.");
    }

    private static void LoadFailurePreservesCleanup()
    {
        var time = new ManualTime();
        var api = new FakeApi(time) { LoadStatus = AccessDenied, CloseStatus = InvalidHandle };
        var reader = new DtsReader(api, TestModule, time);
        DtsOpenResult result = reader.Open();
        FailedOpen(result, "module_load_failed");
        Equal(AccessDenied, result.LoadCall!.NtStatus);
        Check(result.Cleanup!.Attempted && !result.Cleanup.Ok, "Cleanup failure must remain visible.");
        Equal(InvalidHandle, result.Cleanup.Call!.NtStatus);
        Check(ReferenceEquals(result.Cleanup, reader.Close()), "Later close must preserve the failed cleanup.");
        Equal(1, api.CloseCalls);
        Equal(0, api.ReadAddresses.Count);
    }

    private static void FailedOpenHasNoHandle()
    {
        var time = new ManualTime();
        var api = new FakeApi(time) { OpenStatus = AccessDenied, OpenHandle = 0 };
        var reader = new DtsReader(api, TestModule, time);
        DtsOpenResult result = reader.Open();
        FailedOpen(result, "open_failed");
        Equal(AccessDenied, result.OpenCall!.NtStatus);
        Check(!result.Cleanup!.Attempted, "No native close is possible without a handle.");
        Equal(0, api.LoadCalls);
        Equal(0, api.CloseCalls);
    }

    private static void PartialOpenCloses()
    {
        var time = new ManualTime();
        var api = new FakeApi(time) { OpenStatus = AccessDenied };
        var reader = new DtsReader(api, TestModule, time);
        DtsOpenResult result = reader.Open();
        FailedOpen(result, "open_failed");
        Check(result.Cleanup!.Attempted, "A returned partial handle must be closed.");
        Equal(1, api.CloseCalls);
        Equal(api.OpenHandle, api.ClosedHandle);
        Equal(0, api.LoadCalls);
    }

    private static void NullHandleRejected()
    {
        var time = new ManualTime();
        var api = new FakeApi(time) { OpenHandle = 0 };
        var reader = new DtsReader(api, TestModule, time);
        FailedOpen(reader.Open(), "open_returned_null_handle");
        Equal(0, api.LoadCalls);
        Equal(0, api.CloseCalls);
    }

    private static void CloseFailureIsStable()
    {
        var (reader, api, _) = OpenReady();
        api.CloseStatus = InvalidHandle;
        DtsCloseResult first = reader.Close();
        Check(!first.Ok && first.Attempted, "Close failure must be reported.");
        Equal(InvalidHandle, first.Call!.NtStatus);
        Check(ReferenceEquals(first, reader.Close()), "Repeated close must retain the first result.");
        Equal(1, api.CloseCalls);
        Check(!reader.Read().Ok, "A failed close must not allow further reads on the handle.");
        Equal(1, api.ReadAddresses.Count);
    }

    private static void EqualValuesHaveNewTimes()
    {
        var (reader, api, time) = OpenReady(
            new ReadStep(0x1B1, 0, 0x80140000, 1, TimeSpan.FromMilliseconds(2)),
            new ReadStep(0x1B1, 0, 0x80140000, 1, TimeSpan.FromMilliseconds(2)));
        DtsReadResult first = reader.Read();
        time.Advance(TimeSpan.FromMilliseconds(500));
        DtsReadResult second = reader.Read();
        Check(first.Ok && second.Ok, "Equal values are independently valid.");
        Equal(first.TemperatureCelsius, second.TemperatureCelsius);
        Check(second.Call!.BeforeTimestamp > first.Call!.AfterTimestamp, "Each call needs a new start time.");
        Check(second.Call.BeforeUtc > first.Call.AfterUtc, "Each call needs a new UTC boundary.");
        Equal(3, api.ReadAddresses.Count);
        reader.Close();
    }

    private static void LongReadPreservesTiming()
    {
        var duration = TimeSpan.FromSeconds(8);
        var (reader, _, time) = OpenReady(new ReadStep(0x1B1, 0, 0x80140000, 1, duration));
        long expectedStart = time.GetTimestamp();
        DateTimeOffset expectedUtc = time.GetUtcNow();
        DtsReadResult result = reader.Read();
        Check(result.Ok, "The core records duration without inventing an unapproved timeout.");
        DtsCall call = result.Call!;
        Equal(expectedStart, call.BeforeTimestamp);
        Equal(expectedUtc, call.BeforeUtc);
        Equal(duration, time.GetElapsedTime(call.BeforeTimestamp, call.AfterTimestamp));
        Equal(duration, call.AfterUtc - call.BeforeUtc);
        Equal(time.TimestampFrequency, call.TimestampFrequency);
        reader.Close();
    }

    private static void LifecyclePreventsReads()
    {
        var time = new ManualTime();
        var api = new FakeApi(time);
        var reader = new DtsReader(api, TestModule, time);
        FailedWithoutTemperature(reader.Read(), "not_open");
        DtsCloseResult closed = reader.Close();
        Check(closed.Ok && !closed.Attempted, "Closing an unused reader must not touch the API.");
        Check(!reader.Open().Ok, "A closed reader is a finished single session.");
        FailedWithoutTemperature(reader.Read(), "not_open");
        Equal(0, api.OpenCalls);
        Equal(0, api.ReadAddresses.Count);
        Equal(0, api.CloseCalls);
    }

    private static void OpenIsSingleUse()
    {
        var (reader, api, _) = OpenReady(new ReadStep(0x1B1, 0, 0x80140000, 1, TimeSpan.Zero));
        Check(!reader.Open().Ok, "Repeated open must not create a second handle.");
        Check(reader.Read().Ok, "Rejected repeated open must not damage the existing session.");
        reader.Close();
        Check(!reader.Open().Ok, "A completed session cannot reopen implicitly.");
        Equal(1, api.OpenCalls);
        Equal(1, api.LoadCalls);
        Equal(1, api.CloseCalls);
    }

    private static (DtsReader Reader, FakeApi Api, ManualTime Time) OpenReady(params ReadStep[] packageReads)
    {
        var time = new ManualTime();
        var reads = new List<ReadStep> { new ReadStep(0x1A2, 0, 0x00640000, 1, TimeSpan.Zero) };
        reads.AddRange(packageReads);
        var api = new FakeApi(time, reads.ToArray());
        var reader = new DtsReader(api, TestModule, time);
        Check(reader.Open().Ok, "Fixture target open must succeed.");
        return (reader, api, time);
    }

    private static void FailedWithoutTemperature(DtsReadResult result, string error)
    {
        Check(!result.Ok, "Expected failed read.");
        Equal(error, result.Error);
        Check(result.TemperatureCelsius is null && result.DeltaCelsius is null,
            "A failed read must not contain a calculated or previous temperature.");
    }

    private static void FailedOpen(DtsOpenResult result, string error)
    {
        Check(!result.Ok, "Expected failed open.");
        Equal(error, result.Error);
        Check(result.TargetCelsius is null, "Failed target acquisition must not produce a fallback.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}; actual {actual}.");
    }

    private readonly record struct ReadStep(uint Msr, int Status, ulong Raw, nuint Count, TimeSpan Duration);

    private sealed class FakeApi(ManualTime time, params ReadStep[] reads) : IPawnIoApi
    {
        private readonly Queue<ReadStep> _reads = new(reads);
        public int OpenStatus { get; set; }
        public int LoadStatus { get; set; }
        public int CloseStatus { get; set; }
        public nint OpenHandle { get; set; } = 123;
        public nint ClosedHandle { get; private set; }
        public byte[]? LoadedModule { get; private set; }
        public int OpenCalls { get; private set; }
        public int LoadCalls { get; private set; }
        public int CloseCalls { get; private set; }
        public List<uint> ReadAddresses { get; } = [];

        public int Open(out nint handle)
        {
            OpenCalls++;
            handle = OpenHandle;
            return OpenStatus;
        }

        public int Load(nint handle, byte[] module)
        {
            Equal(OpenHandle, handle);
            LoadCalls++;
            LoadedModule = module;
            return LoadStatus;
        }

        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
        {
            Equal(OpenHandle, handle);
            ReadAddresses.Add(msr);
            ReadStep next = _reads.Dequeue();
            Equal(next.Msr, msr);
            time.Advance(next.Duration);
            value = next.Raw;
            returnedCount = next.Count;
            return next.Status;
        }

        public int Close(nint handle)
        {
            ClosedHandle = handle;
            CloseCalls++;
            return CloseStatus;
        }
    }

    private sealed class ManualTime : TimeProvider
    {
        private long _timestamp = 1_000_000;
        private DateTimeOffset _utc = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
        public override long TimestampFrequency => 1_000_000;
        public override long GetTimestamp() => _timestamp;
        public override DateTimeOffset GetUtcNow() => _utc;

        public void Advance(TimeSpan duration)
        {
            _timestamp += duration.Ticks / 10;
            _utc += duration;
        }
    }
}
