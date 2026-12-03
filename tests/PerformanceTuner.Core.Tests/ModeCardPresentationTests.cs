using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class ModeCardPresentationTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(EmptyDraftsDoNotInventValues), EmptyDraftsDoNotInventValues),
        (nameof(ZeroOffsetIsDraftNotOfficialValue), ZeroOffsetIsDraftNotOfficialValue),
        (nameof(UnvalidatedDraftTextIsPreserved), UnvalidatedDraftTextIsPreserved),
        (nameof(LongListsAreNotShortened), LongListsAreNotShortened),
        (nameof(NonemptyWhitespaceIsPreserved), NonemptyWhitespaceIsPreserved),
        (nameof(KnownModesHaveLogicalNames), KnownModesHaveLogicalNames),
        (nameof(UnknownModesHaveNoGuessedName), UnknownModesHaveNoGuessedName),
        (nameof(EachSelectionMatchesOnlyOneCard), EachSelectionMatchesOnlyOneCard),
        (nameof(UnknownSelectionsAndCardsNeverMatch), UnknownSelectionsAndCardsNeverMatch)
    };

    private static void EmptyDraftsDoNotInventValues()
    {
        var text = ModeCardPresentation.DescribeDraft(null, "", "   ");
        TestAssert.True(text == "CPU 限制草案（W）：未设置\nGPU 目标锁频草案（MHz）：未设置\n核心偏移草案（MHz）：未设置\n官方核心偏移：未知");
        TestAssert.True(ModeCardPresentation.DescribeDraft("   ", null, null) == text);
    }
    private static void ZeroOffsetIsDraftNotOfficialValue()
    {
        var text = ModeCardPresentation.DescribeDraft("", "", "0");
        TestAssert.True(text.Contains("核心偏移草案（MHz）：0"));
        TestAssert.True(text.Contains("官方核心偏移：未知"));
        TestAssert.True(!text.Contains("官方核心偏移：0"));
    }
    private static void UnvalidatedDraftTextIsPreserved()
    {
        var text = ModeCardPresentation.DescribeDraft("not-a-number", "-120", "-5?");
        TestAssert.True(text == "CPU 限制草案（W）：not-a-number\nGPU 目标锁频草案（MHz）：-120\n核心偏移草案（MHz）：-5?\n官方核心偏移：未知");
        TestAssert.True(!text.Contains("推荐") && !text.Contains("已应用"));
    }
    private static void LongListsAreNotShortened()
    {
        var cpu = string.Join(", ", Enumerable.Repeat("-17, 原文本", 100));
        var gpu = string.Join(",", Enumerable.Repeat("99999?", 100));
        var text = ModeCardPresentation.DescribeDraft(cpu, gpu, "0");
        TestAssert.True(text.Contains("CPU 限制草案（W）：" + cpu + "\n"));
        TestAssert.True(text.Contains("GPU 目标锁频草案（MHz）：" + gpu + "\n"));
        TestAssert.True(!text.Contains("推荐"));
    }
    private static void NonemptyWhitespaceIsPreserved()
    {
        var text = ModeCardPresentation.DescribeDraft(" 15, 25 ", " 800 ", " 0 ");
        TestAssert.True(text.Contains("CPU 限制草案（W）： 15, 25 \n"));
        TestAssert.True(text.Contains("GPU 目标锁频草案（MHz）： 800 \n"));
        TestAssert.True(text.Contains("核心偏移草案（MHz）： 0 \n"));
    }
    private static void KnownModesHaveLogicalNames()
    {
        TestAssert.True(ModeCardPresentation.DescribeMode(OperatingMode.Office) == "办公");
        TestAssert.True(ModeCardPresentation.DescribeMode(OperatingMode.Gaming) == "游戏");
        TestAssert.True(ModeCardPresentation.DescribeMode(OperatingMode.Turbo) == "狂飙");
    }
    private static void UnknownModesHaveNoGuessedName()
    {
        foreach (var mode in new OperatingMode?[] { null, (OperatingMode)(-1), (OperatingMode)3, (OperatingMode)int.MaxValue })
            TestAssert.True(ModeCardPresentation.DescribeMode(mode) == "未知");
    }
    private static void EachSelectionMatchesOnlyOneCard()
    {
        var modes = new[] { OperatingMode.Office, OperatingMode.Gaming, OperatingMode.Turbo };
        foreach (var selected in modes)
        {
            var count = 0;
            foreach (var card in modes)
            {
                var matches = ModeCardPresentation.IsSelected(selected, card);
                TestAssert.True(matches == (selected == card));
                if (matches) count++;
            }
            TestAssert.True(count == 1);
        }
    }
    private static void UnknownSelectionsAndCardsNeverMatch()
    {
        foreach (var selected in new OperatingMode?[] { null, (OperatingMode)(-1), (OperatingMode)3, (OperatingMode)int.MaxValue })
        {
            foreach (var card in new[] { OperatingMode.Office, OperatingMode.Gaming, OperatingMode.Turbo, (OperatingMode)(-1), (OperatingMode)3, (OperatingMode)int.MaxValue })
                TestAssert.True(!ModeCardPresentation.IsSelected(selected, card));
        }
        TestAssert.True(!ModeCardPresentation.IsSelected(OperatingMode.Office, (OperatingMode)3));
    }
}
