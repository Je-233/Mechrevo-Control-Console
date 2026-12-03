using System.Runtime.InteropServices;
using System.Text.Json;
using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.GpuCalibration;

internal static class GpuCalibrationEntry
{
    internal static int Run(string[] args, string directory, Action<CalibrationTrace, bool, CancellationToken>? collect,
        CancellationToken token = default, GpuStageContext? contextOverride = null, Guid? captureIdOverride = null,
        Action<GpuStageRecord>? observeRecord = null)
    {
        if (args is [GpuStageContext.ReadFlag, ..])
            return GpuStageReport.Run(args);

        var measurement = args.SequenceEqual(["--run-measurement-window"]);
        var calibration = args.SequenceEqual(["--run-calibration"]);
        var context = contextOverride ?? GpuStageContext.Parse(args);
        if (!measurement && !calibration && context is null)
        {
            Console.Error.WriteLine($"GpuCalibration --run-calibration | --run-measurement-window | {GpuStageContext.CaptureUsage}");
            Console.Error.WriteLine($"GpuCalibration {GpuStageContext.ReadUsage}");
            return 2;
        }

        if (collect is null)
        {
            Console.Error.WriteLine("采集需要 Windows x64。");
            return 2;
        }

        var captureId = captureIdOverride ?? Guid.NewGuid();
        string? path = null;
        string? writePath = null;
        var trace = new CalibrationTrace();
        try
        {
            if (context is null)
            {
                var prefix = measurement ? "gpu-window-result" : "gpu-calibration-result";
                path = Path.Combine(directory, $"{prefix}-{DateTime.UtcNow.Ticks}.json");
            }
            else
            {
                path = GpuStageRecord.CheckPath(Path.Combine(directory, "results", $"gpu-stage-{captureId:D}.json"));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            }

            writePath = context is null ? path : path + ".pending";
            using (var file = new FileStream(writePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                bool cancelled = false;
                try
                {
                    token.ThrowIfCancellationRequested();
                    collect(trace, measurement || context is not null, token);
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                }
                catch (Exception error)
                {
                    trace.Errors.Add(error.Message);
                }

                cancelled |= token.IsCancellationRequested;
                if (cancelled)
                    trace.Errors.Add("已按 Ctrl+C 停止。");

                bool needsWindow = measurement || context is not null;
                trace.Status = CalibrationTrace.Incomplete;
                if (trace.LastBatchVerified && trace.NvmlShutdownSucceeded == true && trace.Errors.Count == 0)
                {
                    if (!needsWindow || trace.MeasurementWindow is not null)
                        trace.Status = CalibrationTrace.Completed;
                    else
                        trace.Errors.Add("未采齐 GPU 联合测量窗口。");
                }

                GpuUnverifiedWindow? unverifiedWindow = null;
                if (trace.Status != CalibrationTrace.Completed)
                {
                    if (context is not null && trace.MeasurementWindow is { } observed)
                        unverifiedWindow = new(observed.Cpu, observed.Gpu, observed.CompletedBatches, observed.ScoredSeconds);
                    trace.MeasurementWindow = null;
                }

                if (context is null)
                    JsonSerializer.Serialize(file, trace, GpuStageRecord.JsonOptions);
                else
                {
                    var record = new GpuStageRecord(GpuStageRecord.CurrentFormatVersion, captureId,
                        context, cancelled, trace, false, false, null, unverifiedWindow);
                    observeRecord?.Invoke(record);
                    JsonSerializer.Serialize(file, record, GpuStageRecord.JsonOptions);
                }
                file.Flush(flushToDisk: true);
            }

            if (context is not null)
                File.Move(writePath, path, overwrite: false);
            Console.WriteLine(path);
            return trace.Status == CalibrationTrace.Completed ? 0 : 1;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or System.Security.SecurityException or JsonException)
        {
            Console.Error.WriteLine($"GPU 采集记录保存失败。{writePath ?? path} {error.Message}");
            return 1;
        }
        finally
        {
            foreach (var error in trace.Errors)
                Console.Error.WriteLine(error);
        }
    }


    internal static void Collect(CalibrationTrace trace, bool measureWindow, CancellationToken token)
    {
        NvmlGpuTelemetryReader? reader = null;

        try
        {
            if (!OnAc()) throw new InvalidOperationException("请接通交流电源后运行。");
            var opened = NvmlGpuTelemetryReader.Open();
            if (opened.Status != ControlStatus.Success) throw new InvalidOperationException(opened.Reason);
            reader = opened.Value!;
            var threshold = reader.ReadSlowdownTemperature();
            if (threshold.Status != ControlStatus.Success) throw new InvalidOperationException(threshold.Reason);
            trace.DriverSlowdownTemperatureC = threshold.Value;
            const uint marginC = 10;
            if (threshold.Value <= marginC || threshold.Value > 150)
                throw new InvalidOperationException("GPU 降频阈值无法用于本次温度保护。");
            trace.StopTemperatureC = threshold.Value - marginC;

            using var cpuPower = measureWindow ? OpenCpu() : null;
            token.ThrowIfCancellationRequested();
            using var workload = Direct3DCalibrationLoad.Open();
            trace.WorkloadVersion = Direct3DCalibrationLoad.Version;
            trace.AdapterLuid = workload.AdapterLuid;
            NvmlGpuSample Read()
            {
                var sample = reader.Read();
                return sample.Status == ControlStatus.Success ? sample.Value!
                    : throw new InvalidOperationException(sample.Reason);
            }

            trace.MeasurementWindow = GpuCalibrationCapture.Capture(trace, TimeProvider.System, Thread.Sleep, Read, OnAc,
                trace.StopTemperatureC.Value, workload.ExecuteBatch, token, cpuPower);
            workload.VerifyLastBatch(token);
            token.ThrowIfCancellationRequested();
            trace.LastBatchVerified = true;
        }
        catch (Exception error)
        {
            trace.Errors.Add(error is OperationCanceledException ? "已按 Ctrl+C 停止。" : error.Message);
        }
        finally
        {
            if (reader is not null)
            {
                try
                {
                    var closed = reader.Close();
                    trace.NvmlShutdownSucceeded = closed.Status == ControlStatus.Success;
                    if (trace.NvmlShutdownSucceeded == false) trace.Errors.Add(closed.Reason ?? "NVML 关闭失败。");
                }
                catch (Exception error)
                {
                    trace.NvmlShutdownSucceeded = false;
                    trace.Errors.Add($"NVML 关闭失败。{error.Message}");
                }
            }
        }

    }

    private static EmiCpuPowerReader OpenCpu()
    {
        var opened = EmiCpuPowerReader.Open();
        return opened.Status == ControlStatus.Success ? opened.Value!
            : throw new InvalidOperationException(opened.Reason);
    }

    private static bool OnAc() => GetSystemPowerStatus(out var status) != 0 && status.AcLineStatus == 1;

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetSystemPowerStatus(out SystemPowerStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        internal byte AcLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        internal uint BatteryLifeTime, BatteryFullLifeTime;
    }
}
