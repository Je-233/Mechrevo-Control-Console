using System.Globalization;

namespace PerformanceTuner.Core;

public sealed record ScanPlan(IReadOnlyList<double> CpuPowerLimitsW, IReadOnlyList<int> GpuLockedClocksMHz)
{
    public int MinimumMeasurementCount => CpuPowerLimitsW.Count + GpuLockedClocksMHz.Count + 4;
    public int MaximumMeasurementCount => CpuPowerLimitsW.Count + GpuLockedClocksMHz.Count
        + Math.Min(2, CpuPowerLimitsW.Count) + Math.Min(2, GpuLockedClocksMHz.Count) + 2;

    public static (ScanPlan? Plan, string? Reason) Parse(string cpuText, string gpuText)
    {
        var cpuItems = cpuText.Replace('，', ',').Split(',');
        var powers = new double[cpuItems.Length];
        for (var i = 0; i < cpuItems.Length; i++)
        {
            if (!double.TryParse(cpuItems[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out powers[i])
                || !double.IsFinite(powers[i]) || powers[i] <= 0)
                return (null, $"CPU 第 {i + 1} 项请输入大于零的瓦数；用逗号分隔，不留空项。");
            if (i > 0 && powers[i] <= powers[i - 1])
                return (null, $"CPU 第 {i + 1} 项须大于前一项；扫描值按从小到大排列，不重复。");
        }
        var gpuItems = gpuText.Replace('，', ',').Split(',');
        var clocks = new int[gpuItems.Length];
        for (var i = 0; i < gpuItems.Length; i++)
        {
            if (!int.TryParse(gpuItems[i].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out clocks[i]) || clocks[i] <= 0)
                return (null, $"GPU 第 {i + 1} 项请输入大于零的整数 MHz；用逗号分隔，不留空项。");
            if (i > 0 && clocks[i] <= clocks[i - 1])
                return (null, $"GPU 第 {i + 1} 项须大于前一项；扫描值按从小到大排列，不重复。");
        }
        return (new(Array.AsReadOnly(powers), Array.AsReadOnly(clocks)), null);
    }
}
