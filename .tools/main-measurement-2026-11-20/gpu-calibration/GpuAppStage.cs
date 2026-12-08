using PerformanceTuner.Core;
using System.Text.Json;

namespace PerformanceTuner.GpuCalibration;

public static class GpuAppStage
{
    public static Task<GpuMeasurementResult> RunAsync(Guid runId, CancellationToken token) => Task.Run(() => Run(runId,
        Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools", "main-measurement-2026-11-20", "gpu-calibration"),
        GpuCalibrationEntry.Collect, token));
    internal static GpuMeasurementResult Run(Guid runId, string directory,
        Action<CalibrationTrace, bool, CancellationToken> collect, CancellationToken token)
    {
        if (runId == Guid.Empty) throw new ArgumentException("GPU 阶段运行编号不能为空。", nameof(runId));
        var captureId = Guid.NewGuid();
        string path = GpuStageRecord.CheckPath(Path.Combine(directory, "results", $"gpu-stage-{captureId:D}.json"));
        GpuStageRecord? record = null;
        int exit = GpuCalibrationEntry.Run([], directory, collect, token,
            new(runId, OperatingMode.Gaming, null, "paired-measurement", 1), captureId, value => record = value);
        var errors = new List<string>();
        GpuMeasurementResult? measurement = null;
        bool validated = false;
        try
        {
            if (!File.Exists(path)) throw new IOException("GPU 阶段原件未成功保存。");
            record = JsonSerializer.Deserialize<GpuStageRecord>(File.ReadAllBytes(path), GpuStageRecord.JsonOptions)
                ?? throw new JsonException("缺少 GPU 阶段原件。");
            measurement = GpuStageReport.ReadMeasurement(record, path);
            if (record.Context.RunId != runId || record.CaptureId != captureId)
                throw new JsonException("GPU 原件与本轮身份不一致。");
            validated = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            errors.Add(error.Message);
        }
        if (record is not null) errors.AddRange(record.Trace.Errors);
        bool completed = validated && exit == 0 && record!.Trace.Status == CalibrationTrace.Completed;
        if (!completed && errors.Count == 0) errors.Add("GPU 窗口、末批校验或资源关闭未全部完成。");
        var window = completed ? record!.Trace.MeasurementWindow : null;
        return new(runId, captureId, !File.Exists(path) && File.Exists(path + ".pending") ? path + ".pending" : path,
            completed, record?.Cancelled == true || token.IsCancellationRequested,
            window?.BatchesPerSecond, window?.Gpu.PowerW, window?.Cpu.AveragePowerW,
            record?.Trace.Samples.Where(frame => frame.Sensor.TemperatureC > 0).Select(frame => (uint?)frame.Sensor.TemperatureC).Max(),
            window?.Gpu.GraphicsClockMHz, record?.Trace.WorkloadVersion, errors.ToArray())
        {
            ClockWindow = completed ? measurement?.ClockWindow : null,
            ClockEvidence = completed ? measurement?.ClockEvidence : null
        };
    }
}
