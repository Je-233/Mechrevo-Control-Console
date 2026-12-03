using PerformanceTuner.Core;
namespace PerformanceTuner.Core.Tests;
internal static class ScanPlanTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(ScanPlanPreservesExplicitValues), ScanPlanPreservesExplicitValues),
        (nameof(ScanPlanRejectsInvalidLists), ScanPlanRejectsInvalidLists),
        (nameof(ScanPlanDoesNotInventHardwareLimits), ScanPlanDoesNotInventHardwareLimits)
    };
    private static void ScanPlanPreservesExplicitValues()
    {
        var result = ScanPlan.Parse(" 12.5，20, 30 ", "600, 900，1200");
        TestAssert.True(result.Plan is not null && result.Reason is null);
        TestAssert.True(result.Plan!.CpuPowerLimitsW.SequenceEqual(new[] { 12.5, 20, 30 }));
        TestAssert.True(result.Plan.GpuLockedClocksMHz.SequenceEqual(new[] { 600, 900, 1200 }));
        TestAssert.Equal(10, result.Plan.MinimumMeasurementCount);
        TestAssert.Equal(12, result.Plan.MaximumMeasurementCount);
        TestAssert.Equal(6, ScanPlan.Parse("20", "800").Plan!.MinimumMeasurementCount);
        TestAssert.Equal(6, ScanPlan.Parse("20", "800").Plan!.MaximumMeasurementCount);
        TestAssert.Equal(8, ScanPlan.Parse("20,30", "800").Plan!.MaximumMeasurementCount);
    }
    private static void ScanPlanRejectsInvalidLists()
    {
        foreach (var text in new[] { "", " ", "20,,30", "20,", "20,20", "30,20", "0", "-1", "NaN", "Infinity", "1e309", "20 W" })
        {
            var result = ScanPlan.Parse(text, "900");
            TestAssert.True(result.Plan is null && result.Reason!.Contains("CPU"));
        }
        foreach (var text in new[] { "", "900,", "900,,1200", "900,900", "1200,900", "0", "-1", "900.5", "NaN", "2147483648" })
        {
            var result = ScanPlan.Parse("20", text);
            TestAssert.True(result.Plan is null && result.Reason!.Contains("GPU"));
        }
    }
    private static void ScanPlanDoesNotInventHardwareLimits()
    {
        var result = ScanPlan.Parse("0.125,500", "1,5000");
        TestAssert.True(result.Plan is not null);
        TestAssert.Equal(0.125, result.Plan!.CpuPowerLimitsW[0]);
    }
}
