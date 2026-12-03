using System.Globalization;
using System.IO;

namespace PerformanceTuner.CpuControl.Windows;

internal static class OfficialSpcPage
{
    internal static void RequireHeader(string? precedingText)
    {
        if (precedingText != "SPC设置") throw new InvalidDataException("SPC 页头未明确显示游戏模式 Profile-1。");
    }

    internal static int ReadWatts(string title, string? label, string? displayed, string? unit, object? rangeValue)
    {
        if (label != title || unit != "W" || !int.TryParse(displayed, NumberStyles.None, CultureInfo.InvariantCulture, out int watts) ||
            watts <= 0 || rangeValue is not double value || value != watts)
            throw new InvalidDataException($"{title}的控件、W 单位、显示值和 RangeValue 未能相互确认。");
        return watts;
    }
}
