using PerformanceTuner.Core;
using PerformanceTuner.GpuCalibration;

namespace PerformanceTuner.CpuControl.Windows;

public static class CpuGpuStageHost
{
    public static Task<GcuCpuRunOutcome> RunGcuCpuAsync(Guid runId, Action<string> progress, CancellationToken token) =>
        GcuCpuAppStage.RunAsync(runId, progress, token);

    public static Task<GamePl1Result> RunCpuAsync(Guid runId, CancellationToken token) =>
        GamePl1AppStage.RunAsync(runId, true, token);

    public static Task<GpuMeasurementResult> RunGpuAsync(Guid runId, CancellationToken token) =>
        GpuAppStage.RunAsync(runId, token);
}
