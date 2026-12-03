using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderScoreCounterCoverageTests
{
    private const long Qpf = 1_000;
    private static readonly ProcessorAddress[] Expected = [new(0, 3), new(1, 3)];

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(RejectsMissingScoreCounterEvidence), RejectsMissingScoreCounterEvidence),
        (nameof(RejectsInvalidScoreCounterReads), RejectsInvalidScoreCounterReads),
        (nameof(RejectsInvalidCounterCallBounds), RejectsInvalidCounterCallBounds),
        (nameof(RejectsScoreCounterFrequencyMismatch), RejectsScoreCounterFrequencyMismatch),
        (nameof(RequiresTheDeclaredProcessorSetOnBothSides), RequiresTheDeclaredProcessorSetOnBothSides),
        (nameof(RequiresCoverageOfBothScoreEndpoints), RequiresCoverageOfBothScoreEndpoints),
        (nameof(SequentialCounterReadsOnlyCoverTheScoreWindow), SequentialCounterReadsOnlyCoverTheScoreWindow),
        (nameof(OneTickOnEitherSidePreventsExactEndpoints), OneTickOnEitherSidePreventsExactEndpoints),
        (nameof(ObservesAllCallBoundsAtBothScoreEndpoints), ObservesAllCallBoundsAtBothScoreEndpoints)
    ];

    private static void RejectsMissingScoreCounterEvidence()
    {
        const string missing = "missing_or_invalid_counter_evidence";
        var start = Snapshot(100);
        var end = Snapshot(200);
        Expect(missing, null, end);
        Expect(missing, start, null);
        Expect(missing, start with { Ok = false }, end);
        Expect(missing, start, end with { Errors = ["snapshot_error"] });
        var row = end.Processors[1] with { Errors = ["not_attempted"] };
        Expect(missing, start, end with { Processors = [end.Processors[0], row] });
        end.Processors[1].Frame.Mperf = null;
        Expect(missing, start, end);
        start.Processors[0].Frame.Aperf = null;
        Expect(missing, start, Snapshot(200));
    }

    private static void RejectsInvalidScoreCounterReads()
    {
        const string missing = "missing_or_invalid_counter_evidence";
        var start = Snapshot(100);
        var end = Snapshot(200);
        var frame = end.Processors[1].Frame;
        var valid = frame.Mperf!;
        foreach (var invalid in new[] { valid with { NtStatus = -1 }, valid with { ReturnedCount = 0 },
            valid with { ReturnedCount = 2 }, valid with { RawValue = null },
            valid with { Msr = 0xE8 }, valid with { Operation = "open" } })
        {
            frame.Mperf = invalid;
            Expect(missing, start, end);
        }
        start.Processors[0].Frame.Aperf = start.Processors[0].Frame.Aperf! with { Msr = 0xE7 };
        Expect(missing, start, Snapshot(200));
    }

    private static void RejectsInvalidCounterCallBounds()
    {
        const string missing = "missing_or_invalid_counter_evidence";
        var start = Snapshot(100);
        var end = Snapshot(200);
        var frame = start.Processors[0].Frame;
        var valid = frame.Aperf!;
        frame.Aperf = valid with { BeforeTimestamp = 101 };
        Expect(missing, start, end);
        frame.Aperf = valid with { BeforeTimestamp = 89 };
        Expect(missing, start, end);
        frame.Aperf = valid;
        Expect(missing, start, end with { EndedTimestamp = 199 });
        frame.Mperf = frame.Mperf! with { BeforeTimestamp = 99 };
        Expect(missing, start, end);
        var outOfOrder = Snapshot(100) with { Processors = [
            Row(Expected[0], 91, 92, 96, 98), Row(Expected[1], 95, 96, 99, 100)] };
        Expect(missing, outOfOrder, end);
    }

    private static void RejectsScoreCounterFrequencyMismatch()
    {
        const string mismatch = "qpc_frequency_mismatch";
        var start = Snapshot(100);
        var end = Snapshot(200);
        Expect(mismatch, Snapshot(100, 0), Snapshot(200, 0), qpf: 0);
        Expect(mismatch, Snapshot(100, -1), Snapshot(200, -1), qpf: -1);
        Expect(mismatch, start with { TimestampFrequency = Qpf + 1 }, end);
        Expect(mismatch, start, end with { TimestampFrequency = Qpf - 1 });
        start.Processors[1].Frame.Mperf = start.Processors[1].Frame.Mperf! with { TimestampFrequency = 0 };
        Expect(mismatch, start, end);
        end.Processors[1].Frame.Aperf = end.Processors[1].Frame.Aperf! with { TimestampFrequency = Qpf + 1 };
        Expect(mismatch, Snapshot(100), end);
    }

    private static void RequiresTheDeclaredProcessorSetOnBothSides()
    {
        const string mismatch = "processor_set_mismatch";
        var start = Snapshot(100);
        var end = Snapshot(200);
        var (a, b) = (end.Processors[0], end.Processors[1]);
        Expect(mismatch, start with { Processors = [] }, end with { Processors = [] }, expected: []);
        Expect(mismatch, start with { Processors = [start.Processors[0]] }, end with { Processors = [a] },
            expected: [Expected[0], Expected[0]]);
        Expect(mismatch, start with { Processors = [start.Processors[1]] }, end);
        Expect(mismatch, start, end with { Processors = [a, a] });
        Expect(mismatch, start, end with { Processors = [a, b with { Processor = new(2, 3) }] });
        Expect(mismatch, start, end with { Processors = [a, b, b with { Processor = new(2, 3) }] });
        ProcessorAddress invalid = new(1, 64);
        Expect(mismatch, start with { Processors = [start.Processors[0] with { Processor = invalid }] },
            end with { Processors = [b with { Processor = invalid }] }, expected: [invalid]);
    }

    private static void RequiresCoverageOfBothScoreEndpoints()
    {
        const string uncovered = "score_window_not_covered";
        var start = Snapshot(100);
        var end = Snapshot(200);
        Expect(uncovered, start, end, scoreStart: 150, scoreEnd: 150);
        Expect(uncovered, start, end, scoreStart: 160, scoreEnd: 150);
        var lateStart = start with { Processors = [
            Row(Expected[0], 90, 91, 92, 93), Row(Expected[1], 97, 98, 99, 101)] };
        Expect(uncovered, lateStart, end);
        var first = end.Processors[0].Frame;
        first.Aperf = first.Aperf! with { BeforeTimestamp = 199, AfterTimestamp = 200 };
        Expect(uncovered, start, end);
    }

    private static void SequentialCounterReadsOnlyCoverTheScoreWindow()
    {
        var start = Snapshot(100) with { Processors = [
            Row(Expected[0], 90, 91, 92, 93), Row(Expected[1], 96, 97, 98, 100)] };
        var end = Snapshot(200) with { Processors = [
            Row(Expected[1], 200, 201, 202, 203), Row(Expected[0], 205, 206, 208, 210)] };
        Expect("score_window_covered_only", start, end);
        Expect("score_window_covered_only", start, end, scoreStart: 101, scoreEnd: 199);
    }

    private static void OneTickOnEitherSidePreventsExactEndpoints()
    {
        const string covered = "score_window_covered_only";
        var start = Snapshot(100);
        var end = Snapshot(200);
        var first = start.Processors[0].Frame;
        first.Aperf = first.Aperf! with { BeforeTimestamp = 99 };
        Expect(covered, start, end);
        first.Aperf = first.Aperf! with { AfterTimestamp = 99 };
        Expect(covered, start, end);
        var last = end.Processors[1].Frame;
        last.Mperf = last.Mperf! with { AfterTimestamp = 201 };
        Expect(covered, Snapshot(100), end);
        last.Mperf = last.Mperf! with { BeforeTimestamp = 201 };
        Expect(covered, Snapshot(100), end);
    }

    private static void ObservesAllCallBoundsAtBothScoreEndpoints()
    {
        var end = Snapshot(200);
        Expect("observed_exact_qpc_endpoints", Snapshot(100), end with { Processors = [end.Processors[1], end.Processors[0]] });
    }

    private static BlenderRawCounterSnapshot Snapshot(long tick, long qpf = Qpf) =>
        new(true, [], tick - 10, tick + 10, qpf, default, default,
            Expected.Select(p => Row(p, tick, tick, tick, tick, qpf)).ToArray());

    private static BlenderRawProcessorCounter Row(ProcessorAddress processor, long aBefore, long aAfter,
        long mBefore, long mAfter, long qpf = Qpf) => new(processor, new CpuCounterFrame
        {
            Aperf = new("read_msr", 0, aBefore, aAfter, qpf, default, default, 0xE8, 0, 1),
            Mperf = new("read_msr", 0, mBefore, mAfter, qpf, default, default, 0xE7, 0, 1)
        }, []);

    private static void Expect(string status, BlenderRawCounterSnapshot? start, BlenderRawCounterSnapshot? end,
        IReadOnlyList<ProcessorAddress>? expected = null, long qpf = Qpf, long scoreStart = 100, long scoreEnd = 200) =>
        TestAssert.Equal(status, BlenderScoreCounterCoverage.Assess(start, end, expected ?? Expected, qpf, scoreStart, scoreEnd));
}
