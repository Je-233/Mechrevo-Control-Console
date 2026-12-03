using PerformanceTuner.App;

namespace PerformanceTuner.Core.Tests;

internal static class ParameterGridLayoutTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(WideLayoutSharesHeaderAndInputRows), WideLayoutSharesHeaderAndInputRows),
        (nameof(NarrowLayoutStacksAllThreeGroups), NarrowLayoutStacksAllThreeGroups),
        (nameof(Width599UsesNarrowLayout), Width599UsesNarrowLayout),
        (nameof(Width600UsesWideLayout), Width600UsesWideLayout),
        (nameof(NegativeFieldIndexIsRejected), NegativeFieldIndexIsRejected),
        (nameof(FieldIndexAboveTwoIsRejected), FieldIndexAboveTwoIsRejected)
    };

    private static void WideLayoutSharesHeaderAndInputRows()
    {
        TestAssert.Equal((0, 0, 1), ParameterGridLayout.GetCell(900, 0));
        TestAssert.Equal((1, 0, 1), ParameterGridLayout.GetCell(900, 1));
        TestAssert.Equal((2, 0, 1), ParameterGridLayout.GetCell(900, 2));
    }
    private static void NarrowLayoutStacksAllThreeGroups()
    {
        TestAssert.Equal((0, 0, 1), ParameterGridLayout.GetCell(480, 0));
        TestAssert.Equal((0, 2, 3), ParameterGridLayout.GetCell(480, 1));
        TestAssert.Equal((0, 4, 5), ParameterGridLayout.GetCell(480, 2));
    }
    private static void Width599UsesNarrowLayout()
    {
        TestAssert.Equal((0, 0, 1), ParameterGridLayout.GetCell(599, 0));
        TestAssert.Equal((0, 2, 3), ParameterGridLayout.GetCell(599, 1));
        TestAssert.Equal((0, 4, 5), ParameterGridLayout.GetCell(599, 2));
    }
    private static void Width600UsesWideLayout()
    {
        TestAssert.Equal((0, 0, 1), ParameterGridLayout.GetCell(600, 0));
        TestAssert.Equal((1, 0, 1), ParameterGridLayout.GetCell(600, 1));
        TestAssert.Equal((2, 0, 1), ParameterGridLayout.GetCell(600, 2));
    }
    private static void NegativeFieldIndexIsRejected()
    {
        foreach (var width in new[] { 599d, 600d })
            foreach (var index in new[] { -1, int.MinValue })
                TestAssert.Throws<ArgumentOutOfRangeException>(() => ParameterGridLayout.GetCell(width, index));
    }
    private static void FieldIndexAboveTwoIsRejected()
    {
        foreach (var width in new[] { 599d, 600d })
            foreach (var index in new[] { 3, int.MaxValue })
                TestAssert.Throws<ArgumentOutOfRangeException>(() => ParameterGridLayout.GetCell(width, index));
    }
}
