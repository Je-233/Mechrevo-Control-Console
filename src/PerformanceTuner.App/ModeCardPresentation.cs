using PerformanceTuner.Core;

namespace PerformanceTuner.App;

public static class ModeCardPresentation
{
    public static string DescribeDraft(string? cpu, string? gpu, string? offset, int? confirmedOffsetMHz = null) =>
        $"CPU 限制草案（W）：{TextOrUnset(cpu)}\nGPU 目标锁频草案（MHz）：{TextOrUnset(gpu)}\n核心偏移草案（MHz）：{TextOrUnset(offset)}\n{OffsetEditorPresentation.DescribeConfirmed(confirmedOffsetMHz)}";

    public static string DescribeMode(OperatingMode? mode) => mode switch
    {
        OperatingMode.Office => "办公",
        OperatingMode.Gaming => "游戏",
        OperatingMode.Turbo => "狂飙",
        _ => "未知"
    };

    public static bool IsSelected(OperatingMode? selected, OperatingMode card) =>
        (card is OperatingMode.Office or OperatingMode.Gaming or OperatingMode.Turbo) && selected == card;

    private static string TextOrUnset(string? text) => string.IsNullOrWhiteSpace(text) ? "未设置" : text;
}
