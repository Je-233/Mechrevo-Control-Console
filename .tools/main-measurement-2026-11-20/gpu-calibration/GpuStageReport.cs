using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.GpuCalibration;

internal static class GpuStageReport
{
    internal static int Run(string[] args)
    {
        if (args is not [GpuStageContext.ReadFlag, "--result", var input, "--output", var output]
            || !Path.IsPathFullyQualified(input) || !Path.IsPathFullyQualified(output))
        {
            Console.Error.WriteLine($"GpuCalibration {GpuStageContext.ReadUsage}");
            return 2;
        }

        try
        {
            input = GpuStageRecord.CheckPath(input);
            output = GpuStageRecord.CheckPath(output);
            byte[] bytes = File.ReadAllBytes(input);
            var record = JsonSerializer.Deserialize<GpuStageRecord>(bytes, GpuStageRecord.JsonOptions)
                ?? throw new JsonException("缺少 GPU 阶段记录。");
            var measurement = ReadMeasurement(record, input);
            var report = Format(record, measurement, input, Convert.ToHexString(SHA256.HashData(bytes)));
            using (var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                file.Write(Encoding.UTF8.GetBytes(report));
                file.Flush(flushToDisk: true);
            }

            Console.WriteLine(output);
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or System.Security.SecurityException or JsonException)
        {
            Console.Error.WriteLine($"GPU 阶段报告导出失败。{error.Message}");
            return 1;
        }
    }

    internal static void Validate(GpuStageRecord record)
    {
        if (record.FormatVersion is not (1 or GpuStageRecord.CurrentFormatVersion))
            throw new JsonException($"不支持 GPU 阶段记录版本 {record.FormatVersion}。");

        var context = record.Context;
        if (record.CaptureId == Guid.Empty || context.RunId == Guid.Empty || !Enum.IsDefined(context.OperatingMode)
            || context.RequestedClockMHz is <= 0 || record.FormatVersion == 1 && context.RequestedClockMHz is null
            || context.MeasurementIndex <= 0 || !GpuStageContext.IsStage(context.Stage)
            || record.ControlVerified || record.FormalEligible || record.ActualAverageClockMHz is not null)
            throw new JsonException("GPU 阶段身份或测算资格字段无效。");

        var trace = record.Trace;
        if (trace.Status is not (CalibrationTrace.Completed or CalibrationTrace.Incomplete)
            || trace.CompletedBatches < 0 || trace.TimestampFrequency < 0 || trace.Errors.Any(string.IsNullOrWhiteSpace)
            || trace.Samples.Any(frame => frame?.Sensor is not { } sensor || frame.Phase is not ("baseline" or "load" or "cooldown")
                || frame.CompletedBatches < 0 || frame.CompletedBatches > trace.CompletedBatches
                || sensor.PowerW < 0 || !double.IsFinite(sensor.PowerW) || sensor.TimestampFrequency <= 0
                || sensor.TimestampFrequency != trace.TimestampFrequency || sensor.ReadStartedTimestamp > sensor.ReadCompletedTimestamp
                || sensor.ApproximatePowerAveragingPeriod != NvmlGpuTelemetryReader.PowerAveragingPeriod))
            throw new JsonException("GPU 阶段状态、错误或原始采样字段无效。");

        var window = trace.MeasurementWindow;
        if (trace.Status == CalibrationTrace.Incomplete)
        {
            if (window is not null)
                throw new JsonException("未完成的 GPU 阶段包含成绩窗口。");
            if (record.UnverifiedWindow is { } observed)
                ValidateWindow(trace, observed.Cpu, observed.Gpu, observed.CompletedBatches, observed.ScoredSeconds);
            return;
        }

        if (record.Cancelled || record.UnverifiedWindow is not null || trace.Errors.Count != 0 || !trace.LastBatchVerified || trace.NvmlShutdownSucceeded != true
            || trace.TimestampFrequency <= 0 || string.IsNullOrWhiteSpace(trace.WorkloadVersion) || string.IsNullOrWhiteSpace(trace.AdapterLuid)
            || trace.DriverSlowdownTemperatureC is not (> 10 and <= 150) || trace.StopTemperatureC != trace.DriverSlowdownTemperatureC - 10
            || trace.FirstBatchCallStarted is not long firstBatch || trace.LastBatchCompletionObserved is not long lastBatch
            || firstBatch > lastBatch || window is null || window.ScoreVersion != GpuScoredWindow.CurrentScoreVersion
            || window.CompletedBatches <= 0 || window.CompletedBatches >= trace.CompletedBatches
            || !trace.Samples.Any(frame => frame.Phase == "baseline")
            || !trace.Samples.Any(frame => frame.Phase == "load" && frame.CompletedBatches == trace.CompletedBatches && frame.Sensor == window.Gpu)
            || !trace.Samples.Any(frame => frame.Phase == "cooldown")
            || trace.Samples.Any(frame => frame.Sensor.TemperatureC == 0 || frame.Sensor.TemperatureC >= trace.StopTemperatureC))
            throw new JsonException("GPU 阶段完成状态和原始证据矛盾。");

        ValidateWindow(trace, window.Cpu, window.Gpu, window.CompletedBatches, window.ScoredSeconds);
        if (!double.IsFinite(window.BatchesPerSecond) || window.BatchesPerSecond != window.CompletedBatches / window.ScoredSeconds)
            throw new JsonException("GPU 成绩与窗口原始值不一致。");
    }

    private static void ValidateWindow(CalibrationTrace trace, EmiCpuPowerWindow cpu, NvmlGpuSample gpu,
        int completedBatches, double scoredSeconds)
    {
        if (trace.FirstBatchCallStarted is not long firstBatch || trace.LastBatchCompletionObserved is not long lastBatch
            || completedBatches <= 0 || completedBatches >= trace.CompletedBatches
            || !trace.Samples.Any(frame => frame.Phase == "load" && frame.CompletedBatches == trace.CompletedBatches && frame.Sensor == gpu)
            || trace.TimestampFrequency <= 0 || cpu.TimestampFrequency != trace.TimestampFrequency
            || cpu.AveragePowerW < 0 || !double.IsFinite(cpu.AveragePowerW)
            || firstBatch > cpu.Start.ReadStartedTimestamp || cpu.Start.ReadStartedTimestamp > cpu.Start.ReadCompletedTimestamp
            || cpu.Start.ReadCompletedTimestamp >= lastBatch || lastBatch > gpu.ReadStartedTimestamp
            || gpu.ReadCompletedTimestamp > cpu.End.ReadStartedTimestamp || cpu.End.ReadStartedTimestamp > cpu.End.ReadCompletedTimestamp
            || cpu.Start.DeviceTime100Ns >= cpu.End.DeviceTime100Ns || cpu.Start.EnergyPwh >= cpu.End.EnergyPwh
            || scoredSeconds <= 0 || !double.IsFinite(scoredSeconds))
            throw new JsonException("GPU 计分窗口与原始值不一致。");

        var scoredTicks = (double)((decimal)cpu.End.ReadStartedTimestamp - cpu.Start.ReadCompletedTimestamp)
            * ((double)TimeSpan.TicksPerSecond / trace.TimestampFrequency);
        if (Math.Abs(scoredSeconds * TimeSpan.TicksPerSecond - scoredTicks) >= 1.001)
            throw new JsonException("GPU 计分用时与窗口端点不一致。");
        var joules = (cpu.End.EnergyPwh - cpu.Start.EnergyPwh) * 3.6e-9;
        var seconds = (cpu.End.DeviceTime100Ns - cpu.Start.DeviceTime100Ns) * 1e-7;
        if (cpu.AveragePowerW != joules / seconds)
            throw new JsonException("CPU 平均功耗与原始能量和设备时间不一致。");
        var batchesBeforeScore = trace.Samples.Where(frame => frame.Sensor.ReadCompletedTimestamp <= cpu.Start.ReadCompletedTimestamp)
            .Select(frame => frame.CompletedBatches).DefaultIfEmpty(0).Max();
        if (completedBatches > trace.CompletedBatches - batchesBeforeScore)
            throw new JsonException("GPU 计分批数包含起点之前已经完成的批次。");
        var timingProblem = BenchmarkTelemetrySampler.TimingProblem(new RecordedTimeProvider(trace.TimestampFrequency),
            cpu, gpu, TimeSpan.FromMilliseconds(5));
        if (timingProblem is not null)
            throw new JsonException(timingProblem);
    }

    private sealed class RecordedTimeProvider(long frequency) : TimeProvider
    {
        public override long TimestampFrequency => frequency;
    }

    internal static GpuMeasurementResult ReadMeasurement(GpuStageRecord record, string path)
    {
        Validate(record);
        var trace = record.Trace;
        bool completed = trace.Status == CalibrationTrace.Completed;
        var window = completed ? trace.MeasurementWindow : null;
        return new(record.Context.RunId, record.CaptureId, path, completed, record.Cancelled,
            window?.BatchesPerSecond, window?.Gpu.PowerW, window?.Cpu.AveragePowerW,
            trace.Samples.Where(frame => frame.Sensor.TemperatureC > 0).Select(frame => (uint?)frame.Sensor.TemperatureC).Max(),
            window?.Gpu.GraphicsClockMHz, trace.WorkloadVersion, trace.Errors.ToArray())
        {
            ClockWindow = window is null ? null : new(window.Cpu.Start.ReadCompletedTimestamp,
                window.Cpu.End.ReadStartedTimestamp, trace.TimestampFrequency, trace.AdapterLuid!),
            ClockEvidence = completed && record.FormatVersion == 2 ? record.ClockEvidence : null
        };
    }

    private static string Format(GpuStageRecord record, GpuMeasurementResult measurement, string path, string hash)
    {
        var trace = record.Trace;
        var context = record.Context;
        var report = new StringBuilder();
        report.AppendLine("# Direct3D GPU 阶段");
        report.AppendLine().AppendLine($"- 结果格式版本 {record.FormatVersion}");
        report.AppendLine($"- 运行编号 {context.RunId:D}");
        report.AppendLine($"- 采集编号 {record.CaptureId:D}");
        report.AppendLine($"- 请求模式 {context.OperatingMode}，{(context.RequestedClockMHz is { } clock ? $"请求目标 {clock} MHz" : "当前设置（未请求目标频率）")}，阶段 {context.Stage}，测量序号 {context.MeasurementIndex}");
        report.AppendLine("- 模式与目标频率由调用者提供。ControlVerified=false；FormalEligible=false。");
        report.AppendLine(CultureInfo.InvariantCulture, $"- ActualAverageClockMHz={measurement.ActualAverageClockMHz?.ToString("G17", CultureInfo.InvariantCulture) ?? "null"}（MHz）。");
        if (measurement.ActualAverageClockMHz.HasValue && measurement.ClockEvidence is { } evidence)
        {
            report.AppendLine(CultureInfo.InvariantCulture, $"- 时钟窗口 QPC {evidence.WindowStartTimestamp} 至 {evidence.WindowEndTimestamp}；时基 {evidence.TimestampFrequency} Hz；最大间隔 {evidence.MaximumSampleInterval} 刻度；样本 {evidence.Samples!.Count}。");
            AppendEvidence($"来源 {evidence.ClockSource}；区间语义 {evidence.IntervalSemantics}；验证依据 {evidence.VerificationEvidence}");
        }
        else report.AppendLine("- 时钟同窗证据不足或更新语义未验证，实际平均频率为空；瞬时读数不参与均值。");
        report.AppendLine($"- 状态 {trace.Status}，取消 {YesNo(record.Cancelled)}");
        report.AppendLine($"- 末批校验 {YesNo(trace.LastBatchVerified)}，NVML 关闭 {YesNo(trace.NvmlShutdownSucceeded)}");
        report.AppendLine($"- 全部已完成批次 {trace.CompletedBatches}，原始 NVML 样本 {trace.Samples.Count}");
        report.AppendLine($"- 驱动降频阈值 {Degrees(trace.DriverSlowdownTemperatureC)}，本次停止阈值 {Degrees(trace.StopTemperatureC)}");
        report.AppendLine($"- 最高已采温度 {Degrees(trace.Samples.Where(frame => frame.Sensor.TemperatureC > 0).Select(frame => (uint?)frame.Sensor.TemperatureC).Max())}");

        report.AppendLine().AppendLine("## 计分与功耗").AppendLine();
        if (trace.MeasurementWindow is { } window)
        {
            report.AppendLine(CultureInfo.InvariantCulture, $"- 计分 {window.BatchesPerSecond:G17} 批次/秒，计分批次 {window.CompletedBatches}，窗口 {window.ScoredSeconds:G17} 秒。");
            report.AppendLine($"- 计分版本 {window.ScoreVersion}");
            report.AppendLine(CultureInfo.InvariantCulture, $"- 所选 NVML 帧的 GPU 约一秒平均功耗 {window.Gpu.PowerW:G17} W，瞬时图形频率 {window.Gpu.GraphicsClockMHz} MHz，温度 {window.Gpu.TemperatureC} °C。");
            report.AppendLine(CultureInfo.InvariantCulture, $"- CPU EMI 窗口平均封装功耗 {window.Cpu.AveragePowerW:G17} W，计分端点 QPC {window.Cpu.Start.ReadCompletedTimestamp} 至 {window.Cpu.End.ReadStartedTimestamp}，时基 {trace.TimestampFrequency} Hz。");
        }
        else
        {
            report.AppendLine("有效成绩为空。");
            if (record.UnverifiedWindow is { } observed)
            {
                report.AppendLine(CultureInfo.InvariantCulture, $"采集到但未确认的窗口包含 {observed.CompletedBatches} 批次，持续 {observed.ScoredSeconds:G17} 秒。");
                report.AppendLine(CultureInfo.InvariantCulture, $"该窗口 CPU EMI 平均封装功耗 {observed.Cpu.AveragePowerW:G17} W，GPU NVML 约一秒平均功耗 {observed.Gpu.PowerW:G17} W。");
            }
            if (trace.Samples.LastOrDefault()?.Sensor is { } last)
                report.AppendLine(CultureInfo.InvariantCulture, $"最后保存的 NVML 帧为 GPU 约一秒平均功耗 {last.PowerW:G17} W，瞬时图形频率 {last.GraphicsClockMHz} MHz，温度 {last.TemperatureC} °C。");
        }

        if (trace.Errors.Count != 0)
        {
            report.AppendLine().AppendLine("## 错误").AppendLine();
            foreach (var error in trace.Errors)
                AppendEvidence(error);
        }

        report.AppendLine().AppendLine("## 原始记录").AppendLine();
        AppendEvidence($"文件 {path}\nSHA-256 {hash}\n工作负载 {trace.WorkloadVersion ?? "未知"}\n适配器 LUID {trace.AdapterLuid ?? "未知"}");
        return report.ToString();

        void AppendEvidence(string value)
        {
            foreach (var line in value.ReplaceLineEndings("\n").Split('\n'))
                report.Append("    ").AppendLine(line);
        }

        static string Degrees(uint? value) => value is { } celsius ? $"{celsius} °C" : "未知";
        static string YesNo(bool? value) => value switch { true => "是", false => "否", null => "未知" };
    }
}
