using System;
using System.Collections.Generic;
using System.Linq;

namespace CpuCoreDiagnostic;

internal static class ProcessorActivityTests
{
    private static readonly CoreBinding Processor = new(0, 3, 1);

    public static void Run()
    {
        GroupsShareOneWindow();
        ErrorsStayWithTheirCounters();
        MissingCountersKeepTheirErrors();
        InvalidValuesStayUnknown();
        BrokenWindowsDoNotBridgeGaps();
        QueryLifetime();
    }

    private static void GroupsShareOneWindow()
    {
        var other = new CoreBinding(1, 3, 12);
        var pdh = new FakePdh
        {
            Samples = [new(12.5, Status: 1), new(95), new(0x80000004u), new(0), new(100), new(0)]
        };
        using var activity = new ProcessorActivity([other, Processor], pdh, new FakeClock());
        string[] paths =
        [
            @"\Processor Information(1,3)\% Processor Time",
            @"\Processor Information(1,3)\% Performance Limit",
            @"\Processor Information(1,3)\Performance Limit Flags",
            @"\Processor Information(0,3)\% Processor Time",
            @"\Processor Information(0,3)\% Performance Limit",
            @"\Processor Information(0,3)\Performance Limit Flags"
        ];
        Check(pdh.Paths.SequenceEqual(paths), "Wrong instance or counter name.");
        var first = activity.Collect();
        Check(first.Start is null && !first.HasWindow && pdh.ReadCalls == 0 &&
            first.Readings.All(r => r.BusyPercent is null && r.LimitPercent is null && r.LimitFlags is null),
            "A single collection cannot supply a window.");

        var window = activity.Collect();
        Check(window.HasWindow && window.Start == first.End && pdh.CollectCalls == 2 && pdh.ReadCalls == 6 &&
            window.Start == new ProcessorActivityBoundary(10, 11, 100, null) &&
            window.End == new ProcessorActivityBoundary(12, 13, 101, null), "Incorrect shared time boundaries.");
        Check(window.Readings.Count == 2 &&
            window.Readings[0] == new ProcessorActivityReading(other, 12.5, 95, 0x80000004u, null, null, null) &&
            window.Readings[1] == new ProcessorActivityReading(Processor, 0, 100, 0, null, null, null),
            "Lost the group, core, zero reading, or high flag bit.");
        pdh.Samples[0] = new(100);
        var next = activity.Collect();
        Check(next.Start == window.End && next.Readings[0].BusyPercent == 100 && window.Readings[0].BusyPercent == 12.5,
            "Consecutive windows must share a boundary and keep their own values.");
    }

    private static void ErrorsStayWithTheirCounters()
    {
        var pdh = new FakePdh { Samples = [new(56), new(90, AddError: 17), new(8, Status: 19)] };
        using var activity = new ProcessorActivity([Processor], pdh, new FakeClock());
        Check(activity.Collect().Readings.Single().LimitError == 17, "Missing add error on the baseline.");
        var row = activity.Collect().Readings.Single();
        Check(row == new ProcessorActivityReading(Processor, 56, null, null, null, 17, 19) && pdh.ReadCalls == 2,
            "Counter failures affected another reading or a missing counter was read.");
        pdh.Samples[0] = new(56, ReadError: 23);
        pdh.Samples[2] = new(0);
        row = activity.Collect().Readings.Single();
        Check(row == new ProcessorActivityReading(Processor, null, null, 0, 23, 17, null),
            "Failed read reused old data or a recovered flag stayed missing.");
    }

    private static void MissingCountersKeepTheirErrors()
    {
        var pdh = new FakePdh
        {
            Samples = [new(0, AddError: 11), new(0, AddError: 12), new(0, AddError: 13)]
        };
        var activity = new ProcessorActivity([Processor], pdh, new FakeClock());
        using (activity)
        {
            activity.Collect();
            var window = activity.Collect();
            Check(!window.HasWindow && window.End.FileTime is null && pdh.CollectCalls == 0 && pdh.ReadCalls == 0,
                "A query with no counters cannot supply a window.");
            Check(window.Readings.Single() == new ProcessorActivityReading(Processor, null, null, null, 11, 12, 13),
                "Registration failures were lost or reported as zero.");
        }
        Check(pdh.CloseCalls == 1 && activity.CloseStatus == 0, "Empty query was not closed successfully.");
    }

    private static void InvalidValuesStayUnknown()
    {
        const uint invalid = 0xC0000BC6;
        var pdh = new FakePdh();
        using var activity = new ProcessorActivity([Processor], pdh, new FakeClock());
        activity.Collect();
        foreach (var (busy, limit, flags) in new[]
        {
            (double.NaN, double.PositiveInfinity, 0.5), (100.01, -1.0, 4294967296.0), (-1.0, double.NaN, -1.0)
        })
        {
            pdh.Samples = [new(busy), new(limit), new(flags)];
            Check(activity.Collect().Readings.Single() ==
                new ProcessorActivityReading(Processor, null, null, null, invalid, invalid, invalid),
                "Malformed values must not be clipped, truncated, or reported as zero.");
        }
    }

    private static void BrokenWindowsDoNotBridgeGaps()
    {
        var pdh = new FakePdh();
        var clock = new FakeClock();
        using var activity = new ProcessorActivity([Processor], pdh, clock);
        activity.Collect();
        pdh.CollectResult = 31;
        var failed = activity.Collect();
        Check(!failed.HasWindow && failed.End is { FileTime: null, QueryError: 31 } &&
            failed.Readings.Single().BusyError == 31, "Query failure lost its status.");
        pdh.CollectResult = 0;
        var restart = activity.Collect();
        Check(!restart.HasWindow && restart.Start == failed.End && pdh.ReadCalls == 0,
            "The next success must establish a new baseline.");
        Check(activity.Collect().HasWindow && pdh.ReadCalls == 3, "Sampling did not recover.");
        pdh.NextFileTime = 103;
        Check(!activity.Collect().HasWindow, "Repeated PDH time accepted.");
        clock.Next = 18;
        Check(!activity.Collect().HasWindow && pdh.ReadCalls == 3, "Overlapping QPC boundaries accepted.");
    }

    private static void QueryLifetime()
    {
        var unavailable = new FakePdh { OpenResult = 41 };
        var failed = new ProcessorActivity([Processor], unavailable, new FakeClock());
        Check(failed.OpenStatus == 41 && failed.Collect().End.QueryError == 41, "Open status lost.");
        failed.Dispose();
        Check(unavailable.Paths.Count == 0 && unavailable.CollectCalls == 0 && unavailable.CloseCalls == 0 &&
            failed.CloseStatus is null, "An unopened query was used or closed.");

        var pdh = new FakePdh { CloseResult = 43 };
        var activity = new ProcessorActivity([Processor], pdh, new FakeClock());
        activity.Dispose();
        activity.Dispose();
        Check(pdh.CloseCalls == 1 && activity.CloseStatus == 43, "Double close or lost close failure.");
        try
        {
            activity.Collect();
            throw new InvalidOperationException("Collection accepted after disposal.");
        }
        catch (ObjectDisposedException)
        {
            Check(pdh.CollectCalls == 0, "A closed query was used.");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class FakeClock : TimeProvider
    {
        public long Next = 10;
        public override long GetTimestamp() => Next++;
    }

    private readonly record struct Sample(double Value, uint AddError = 0, uint ReadError = 0, uint Status = 0);

    private sealed class FakePdh : ProcessorActivity.IPdh
    {
        public Sample[] Samples = [new(50), new(100), new(0)];
        public readonly List<string> Paths = [];
        public uint OpenResult, CollectResult, CloseResult;
        public int CollectCalls, ReadCalls, CloseCalls;
        public long NextFileTime = 100;

        public uint Open(out nint query)
        {
            query = 42;
            return OpenResult;
        }

        public uint Add(nint query, string path, out nint handle)
        {
            Check(query == 42, "Wrong query for registration.");
            Paths.Add(path);
            handle = Paths.Count;
            return Samples[Paths.Count - 1].AddError;
        }

        public uint Collect(nint query, out long fileTime)
        {
            Check(query == 42, "Wrong query for collection.");
            CollectCalls++;
            fileTime = NextFileTime++;
            return CollectResult;
        }

        public uint Read(nint handle, out ProcessorActivity.FormattedValue value)
        {
            ReadCalls++;
            var sample = Samples[(int)handle - 1];
            value = new() { Value = sample.Value, Status = sample.Status };
            return sample.ReadError;
        }

        public uint Close(nint query)
        {
            Check(query == 42, "Wrong query for closure.");
            CloseCalls++;
            return CloseResult;
        }
    }
}
