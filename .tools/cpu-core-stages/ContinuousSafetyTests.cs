using System;
using System.IO;

namespace CpuCoreStages;

internal static class ContinuousSafetyTests
{
    public static void Run()
    {
        RejectsInvalidReadingsAndPowerLoss();
        RequiresOrderedNonOverlappingReads();
        ChecksFirstReadAndIntervalsToTheTick();
        ChecksTailWithoutExtendingTheLastRead();
        CarriesHighTemperatureAcrossTransitions();
        CoolingRestartsTheTenSecondWindow();
    }

    private static ContinuousSafety Start()
    {
        var safety = new ContinuousSafety(1_000);
        safety.Observe(new(80, 0, 5), true);
        return safety;
    }

    private static void RejectsInvalidReadingsAndPowerLoss()
    {
        Reject(() => new ContinuousSafety(0), "zero frequency");
        Reject(() => new ContinuousSafety(-1), "negative frequency");
        Reject(() => new ContinuousSafety(1_000).Observe(new(81, 0, 0), true), "hot start");
        Reject(() => Start().Observe(null!, true), "missing reading");
        Reject(() => Start().Observe(new(-1, 50, 51), true), "invalid temperature");
        Reject(() => Start().Observe(new(80, 50, 51), false), "AC loss");

        ContinuousSafety safety = Start();
        safety.Observe(new(94, 50, 51), true);
        Reject(() => safety.Observe(new(95, 100, 101), true), "instant stop");
        Reject(() => safety.Observe(new(70, 110, 111), true), "cool sample after stop");
        Reject(() => safety.CoverThrough(120), "coverage after stop");
    }

    private static void RequiresOrderedNonOverlappingReads()
    {
        Reject(() => new ContinuousSafety(1_000).Observe(new(70, -1, 0), true), "negative QPC");
        Reject(() => Start().Observe(new(70, 50, 49), true), "decision before read");
        Reject(() => Start().Observe(new(70, 4, 10), true), "overlapping reads");
        ContinuousSafety safety = Start();
        safety.Observe(new(70, 5, 5), true);
        Reject(() => safety.Observe(new(70, 5, 6), true), "duplicate read start");
    }

    private static void ChecksFirstReadAndIntervalsToTheTick()
    {
        new ContinuousSafety(1_000).Observe(new(80, 10, 110), true);
        Reject(() => new ContinuousSafety(1_000).Observe(new(80, 10, 111), true), "stale first read");
        ContinuousSafety safety = Start();
        safety.Observe(new(85, 50, 100), true);
        safety.CoverThrough(120);
        Reject(() => safety.Observe(new(85, 140, 151), true), "101 ticks across phases");

        var fractional = new ContinuousSafety(1_009);
        fractional.Observe(new(80, 0, 100), true);
        Reject(() => fractional.Observe(new(80, 100, 101), true), "fractional tick limit rounded up");
    }

    private static void ChecksTailWithoutExtendingTheLastRead()
    {
        Reject(() => new ContinuousSafety(1_000).CoverThrough(0), "missing samples");
        Reject(() => Start().CoverThrough(4), "end before decision");
        ContinuousSafety safety = Start();
        safety.CoverThrough(5);
        safety.CoverThrough(100);
        Reject(() => safety.CoverThrough(101), "tail exceeds 100 ms");
        Reject(() => safety.Observe(new(70, 50, 51), true), "sample after failed coverage");
    }

    private static void CarriesHighTemperatureAcrossTransitions()
    {
        ContinuousSafety safety = Start();
        ObserveHotRange(safety, 100, 5_000);
        safety.CoverThrough(5_050);
        safety.Observe(new(94, 5_100, 5_100), true);
        safety.CoverThrough(5_150);
        ObserveHotRange(safety, 5_200, 10_000);
        safety.Observe(new(90, 10_099, 10_099), true);
        Reject(() => safety.Observe(new(90, 10_100, 10_100), true), "exactly 10 seconds across phases");
    }

    private static void CoolingRestartsTheTenSecondWindow()
    {
        ContinuousSafety safety = Start();
        ObserveHotRange(safety, 100, 10_000);
        safety.Observe(new(89, 10_050, 10_050), true);
        ObserveHotRange(safety, 10_100, 20_000);
        Reject(() => safety.Observe(new(90, 20_100, 20_100), true), "10 seconds after cooling");
    }

    private static void ObserveHotRange(ContinuousSafety safety, long start, long end)
    {
        for (long qpc = start; qpc <= end; qpc += 100)
            safety.Observe(new(90, qpc, qpc), true);
    }

    private static void Reject(Action action, string label)
    {
        try
        {
            action();
        }
        catch (InvalidDataException)
        {
            return;
        }
        throw new InvalidOperationException($"Expected continuous safety to reject {label}.");
    }
}
