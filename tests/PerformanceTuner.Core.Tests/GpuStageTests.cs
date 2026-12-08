using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.GpuCalibration;
using static PerformanceTuner.Core.Tests.GpuCalibrationCaptureTests;

namespace PerformanceTuner.Core.Tests;

internal static class GpuStageTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GpuStageCaptureAndReportRoundTrip), GpuStageCaptureAndReportRoundTrip),
        (nameof(GpuStageInvalidArgumentsNeverCollect), GpuStageInvalidArgumentsNeverCollect),
        (nameof(GpuStageRecordsCompleteWindowFromCaptureLoop), GpuStageRecordsCompleteWindowFromCaptureLoop),
        (nameof(GpuStageKeepsPartialSamplesAfterCaptureFailure), GpuStageKeepsPartialSamplesAfterCaptureFailure),
        (nameof(GpuStageKeepsRawWindowAfterVerificationAndShutdownFailures), GpuStageKeepsRawWindowAfterVerificationAndShutdownFailures),
        (nameof(GpuStageReportRejectsInvalidRecords), GpuStageReportRejectsInvalidRecords),
        (nameof(GpuStageReportRejectsContradictoryRawWindows), GpuStageReportRejectsContradictoryRawWindows),
        (nameof(GpuStageReportRejectsContradictoryMeasurements), GpuStageReportRejectsContradictoryMeasurements),
        (nameof(GpuStageSaveFailureKeepsDiagnosticsAndPendingFile), GpuStageSaveFailureKeepsDiagnosticsAndPendingFile),
        (nameof(GpuStageFilesNeverOverwriteOrEscape), GpuStageFilesNeverOverwriteOrEscape),
        (nameof(GpuStageLegacyCommandsKeepOriginalFormat), GpuStageLegacyCommandsKeepOriginalFormat),
        (nameof(GpuAppCurrentSettingsRecordsNullClockAndSameRun), GpuAppCurrentSettingsRecordsNullClockAndSameRun),
        (nameof(GpuStageVersionOneRequiresPositiveClockAndVersionTwoAllowsNull), GpuStageVersionOneRequiresPositiveClockAndVersionTwoAllowsNull),
        (nameof(GpuAppIncompleteAndCancelledNeverExposeScore), GpuAppIncompleteAndCancelledNeverExposeScore),
        (nameof(GpuAppRejectsInvalidCompletionEvidence), GpuAppRejectsInvalidCompletionEvidence),
        (nameof(GpuAppSaveFailureSkipsCollection), GpuAppSaveFailureSkipsCollection),
        (nameof(GpuClockReportUsesVerifiedWindowEvidence), GpuClockReportUsesVerifiedWindowEvidence),
        (nameof(GpuClockReportKeepsUnverifiedAndLegacyNull), GpuClockReportKeepsUnverifiedAndLegacyNull),
        (nameof(GpuClockReadMeasurementBindsWindowAndCompletion), GpuClockReadMeasurementBindsWindowAndCompletion)
    ];

    private static readonly Guid RunId = Guid.Parse("d100702b-be79-450b-b542-07edd46d103a");

    private static void GpuStageCaptureAndReportRoundTrip()
    {
        var directory = NewDirectory();
        var calls = 0;
        var exit = Run(CaptureArgs(), directory, (_, measure, _) =>
        {
            calls++;
            TestAssert.True(measure);
            throw new InvalidOperationException("simulated failure");
        });
        TestAssert.Equal(1, exit);
        TestAssert.Equal(1, calls);
        var path = ResultPath(directory);
        var record = Read(path);
        TestAssert.Equal(2, record.FormatVersion);
        TestAssert.Equal(RunId, record.Context.RunId);
        TestAssert.Equal("simulated failure", record.Trace.Errors.Single());
        var report = Report(path, Path.Combine(directory, "report.md"));
        TestAssert.True(report.Contains("simulated failure", StringComparison.Ordinal));
    }

    private static void GpuStageInvalidArgumentsNeverCollect()
    {
        var directory = NewDirectory();
        var invalid = new List<string[]> { CaptureArgs()[..^1], CaptureArgs().Concat(["--stage", "scan"]).ToArray() };
        foreach (var (index, value) in new[]
        {
            (2, Guid.Empty.ToString()), (2, "bad-run-id"), (3, "--stage"), (4, "gaming"), (4, "1"),
            (6, "0"), (6, "2147483648"), (6, "+1600"), (8, "combinedValidation"), (10, "-1")
        })
        {
            var args = CaptureArgs();
            args[index] = value;
            invalid.Add(args);
        }

        var calls = 0;
        foreach (var args in invalid)
            TestAssert.Equal(2, Run(args, directory, (_, _, _) => calls++));
        TestAssert.Equal(2, Run(["--read-gpu-stage", "--result", "relative.json", "--output", "relative.md"], directory,
            (_, _, _) => calls++));
        TestAssert.Equal(0, calls);
        TestAssert.True(!Directory.Exists(Path.Combine(directory, "results")));
    }

    private static void GpuStageRecordsCompleteWindowFromCaptureLoop()
    {
        var directory = NewDirectory();
        CalibrationTrace? captured = null;
        TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, measure, token) =>
        {
            TestAssert.True(measure);
            Complete(trace, token);
            captured = trace;
        }));

        var path = ResultPath(directory);
        var record = Read(path);
        TestAssert.Equal(new GpuStageContext(RunId, OperatingMode.Gaming, 1600, "scan", 1), record.Context);
        TestAssert.True(record.CaptureId != Guid.Empty && record.CaptureId != record.Context.RunId);
        TestAssert.Equal($"gpu-stage-{record.CaptureId:D}.json", Path.GetFileName(path));
        TestAssert.True(!record.ControlVerified && !record.FormalEligible && record.ActualAverageClockMHz is null && !record.Cancelled);
        TestAssert.Equal("capture_completed", record.Trace.Status);
        TestAssert.True(record.Trace.Samples.SequenceEqual(captured!.Samples));
        TestAssert.Equal(38, record.Trace.CompletedBatches);
        var window = record.Trace.MeasurementWindow!;
        TestAssert.Equal(captured!.MeasurementWindow!, window);
        TestAssert.Equal(13, window.CompletedBatches);
        var elapsed = new Clock().GetElapsedTime(window.Cpu.Start.ReadCompletedTimestamp, window.Cpu.End.ReadStartedTimestamp).TotalSeconds;
        TestAssert.Equal(elapsed, window.ScoredSeconds);
        TestAssert.Equal(13 / elapsed, window.BatchesPerSecond);
        TestAssert.Equal(17d, window.Gpu.PowerW);
        TestAssert.Equal(1740u, window.Gpu.GraphicsClockMHz);
        var report = Report(path, Path.Combine(directory, "report.md"));
        TestAssert.True(report.Contains($"{window.BatchesPerSecond.ToString("G17", CultureInfo.InvariantCulture)} 批次/秒", StringComparison.Ordinal));
        TestAssert.True(report.Contains("CPU EMI 窗口平均封装功耗", StringComparison.Ordinal));
        TestAssert.True(report.Contains("瞬时图形频率 1740 MHz", StringComparison.Ordinal));
        TestAssert.True(report.Contains($"最高已采温度 {record.Trace.Samples.Max(frame => frame.Sensor.TemperatureC)} °C", StringComparison.Ordinal));

        var nextArgs = CaptureArgs();
        nextArgs[4] = "Turbo";
        nextArgs[8] = "combined-validation";
        nextArgs[10] = "2";
        TestAssert.Equal(0, Run(nextArgs, directory, (trace, _, token) => Complete(trace, token)));
        var next = Directory.GetFiles(Path.GetDirectoryName(path)!).Select(Read).Single(item => item.CaptureId != record.CaptureId);
        TestAssert.Equal(new GpuStageContext(RunId, OperatingMode.Turbo, 1600, "combined-validation", 2), next.Context);
    }

    private static void GpuStageKeepsPartialSamplesAfterCaptureFailure()
    {
        foreach (var failure in new[] { "temperature", "ac", "sampling", "cancelled" })
        {
            var directory = NewDirectory();
            using var cancellation = new CancellationTokenSource();
            TestAssert.Equal(1, Run(CaptureArgs(), directory, (trace, _, token) =>
            {
                Seed(trace);
                var time = new Clock();
                var device = new CpuReadDevice(time, endDeviceTimeSkewMs: 0);
                try
                {
                    trace.MeasurementWindow = CaptureWithCpu(trace, time, device, token,
                        onAc: () => failure != "ac" || time.GetTimestamp() < 2300,
                        read: () =>
                        {
                            if (time.GetTimestamp() < 2300) return Frame(time);
                            if (failure == "sampling") throw new InvalidOperationException("NVML read failed");
                            if (failure == "cancelled") cancellation.Cancel();
                            return failure == "temperature" ? Frame(time) with { TemperatureC = 75 } : Frame(time);
                        });
                }
                finally
                {
                    trace.NvmlShutdownSucceeded = true;
                }
            }, cancellation.Token));

            var path = ResultPath(directory);
            var record = Read(path);
            TestAssert.Equal("capture_incomplete", record.Trace.Status);
            TestAssert.Equal(failure == "cancelled", record.Cancelled);
            TestAssert.Equal(RunId, record.Context.RunId);
            TestAssert.True(record.Trace.CompletedBatches > 0 && record.Trace.Samples.Count > 0);
            TestAssert.True(record.Trace.MeasurementWindow is null && record.Trace.Errors.Count == 1);
            if (failure == "temperature")
                TestAssert.Equal(75u, record.Trace.Samples.Last().Sensor.TemperatureC);
            TestAssert.True(Report(path, Path.Combine(directory, "report.md")).Contains("有效成绩为空", StringComparison.Ordinal));
        }
    }

    private static void GpuStageKeepsRawWindowAfterVerificationAndShutdownFailures()
    {
        foreach (var failure in new[] { "末批校验失败", "NVML 关闭失败", "取消" })
        {
            var directory = NewDirectory();
            using var cancellation = new CancellationTokenSource();
            GpuScoredWindow? saved = null;
            TestAssert.Equal(1, Run(CaptureArgs(), directory, (trace, _, token) =>
            {
                Complete(trace, token);
                saved = trace.MeasurementWindow;
                trace.Status = CalibrationTrace.Completed;
                if (failure == "取消")
                {
                    cancellation.Cancel();
                    return;
                }
                if (failure == "末批校验失败")
                {
                    trace.LastBatchVerified = false;
                    throw new InvalidOperationException(failure);
                }
                trace.NvmlShutdownSucceeded = false;
                trace.Errors.Add(failure);
            }, cancellation.Token));

            var path = ResultPath(directory);
            var record = Read(path);
            TestAssert.Equal("capture_incomplete", record.Trace.Status);
            TestAssert.True(record.Trace.MeasurementWindow is null && record.Trace.Errors.Count != 0);
            var raw = JsonNode.Parse(File.ReadAllText(path))!["unverified_window"]!;
            TestAssert.True(raw is not null);
            TestAssert.True(raw!["batches_per_second"] is null);
            TestAssert.Equal(saved!.ScoredSeconds, raw["scored_seconds"]!.GetValue<double>());
            TestAssert.Equal(saved.Cpu.AveragePowerW, raw["cpu"]!["average_power_w"]!.GetValue<double>());
            TestAssert.True(Report(path, Path.Combine(directory, "report.md")).Contains("有效成绩为空", StringComparison.Ordinal));
        }
    }

    private static void GpuStageReportRejectsInvalidRecords()
    {
        var directory = NewDirectory();
        TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, _, token) => Complete(trace, token)));
        var original = File.ReadAllText(ResultPath(directory));
        var path = Path.Combine(directory, "bad.json");
        var output = Path.Combine(directory, "report.md");
        var bad = new Action<JsonObject>[]
        {
            record => record["format_version"] = 99,
            record => record["capture_id"] = Guid.Empty,
            record => record["context"]!["stage"] = "something-else",
            record => record["context"]!["operating_mode"] = 1,
            record => record["control_verified"] = true,
            record => record["formal_eligible"] = true,
            record => record["actual_average_clock_m_hz"] = 1740,
            record => record["cancelled"] = true,
            record => record.Remove("actual_average_clock_m_hz"),
            record => record["trace"]!["nvml_shutdown_succeeded"] = false,
            record => record["trace"]!["last_batch_verified"] = false,
            record => record["trace"]!["errors"] = new JsonArray("unexpected failure"),
            record => record["trace"]!["samples"] = new JsonArray(),
            record => record["trace"]!["samples"] = new JsonArray((JsonNode?)null),
            record => record["trace"]!["status"] = "capture_incomplete",
            record => record["trace"]!.AsObject().Remove("status"),
            record => record["trace"]!.AsObject().Remove("errors"),
            record => record["trace"]!.AsObject().Remove("samples"),
            record => record["trace"]!.AsObject().Remove("measurement_window"),
            record => record["trace"]!["measurement_window"]!["batches_per_second"] = 99,
            record => record["trace"]!["measurement_window"]!["cpu"]!["average_power_w"] = 999,
            record => record["trace"]!["measurement_window"]!["cpu"]!["start"]!.AsObject().Remove("read_started_timestamp")
        };

        foreach (var change in bad)
        {
            var node = JsonNode.Parse(original)!.AsObject();
            change(node);
            File.WriteAllText(path, node.ToJsonString());
            TestAssert.Equal(1, ReportExit(path, output));
            TestAssert.True(!File.Exists(output));
        }

        foreach (string malformed in new[]
        {
            "{}", "{", "null", original.Replace("\"format_version\": 2,", "\"format_version\": 2,\"format_version\": 2,", StringComparison.Ordinal),
            JsonNode.Parse(original)!["trace"]!.ToJsonString()
        })
        {
            File.WriteAllText(path, malformed);
            TestAssert.Equal(1, ReportExit(path, output));
            TestAssert.True(!File.Exists(output));
        }
    }

    private static void GpuStageReportRejectsContradictoryRawWindows()
    {
        var directory = NewDirectory();
        TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, _, token) => Complete(trace, token)));
        var original = File.ReadAllText(ResultPath(directory));
        var path = Path.Combine(directory, "raw-window.json");
        var output = Path.Combine(directory, "raw-report.md");
        foreach (var failure in new[] { "completed", "seconds", "power", "sample", "frequency" })
        {
            var node = JsonNode.Parse(original)!.AsObject();
            var trace = node["trace"]!;
            var raw = trace["measurement_window"]!.DeepClone().AsObject();
            raw.Remove("score_version");
            raw.Remove("batches_per_second");
            node["unverified_window"] = raw;
            if (failure != "completed")
            {
                trace["status"] = "capture_incomplete";
                trace.AsObject().Remove("measurement_window");
                trace["errors"] = new JsonArray("simulated shutdown failure");
            }
            if (failure == "seconds") raw["scored_seconds"] = 99;
            if (failure == "power") raw["cpu"]!["average_power_w"] = 999;
            if (failure == "sample") raw["gpu"]!["power_w"] = 999;
            if (failure == "frequency") trace["timestamp_frequency"] = 0;
            File.WriteAllText(path, node.ToJsonString());
            TestAssert.Equal(1, ReportExit(path, output));
            TestAssert.True(!File.Exists(output));
        }
    }

    private static void GpuStageReportRejectsContradictoryMeasurements()
    {
        foreach (var failure in new[] { "warmup-batches", "averaging-period", "device-time", "short-window" })
        {
            var directory = NewDirectory();
            TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, _, token) => Complete(trace, token)));
            var path = ResultPath(directory);
            var node = JsonNode.Parse(File.ReadAllText(path))!;
            var trace = node["trace"]!;
            var window = trace["measurement_window"]!;
            if (failure == "warmup-batches")
            {
                window["completed_batches"] = trace["completed_batches"]!.GetValue<int>() - 1;
                window["batches_per_second"] = window["completed_batches"]!.GetValue<int>() / window["scored_seconds"]!.GetValue<double>();
            }
            if (failure == "averaging-period")
            {
                var originalGpu = window["gpu"]!.DeepClone();
                var matchingFrame = trace["samples"]!.AsArray().Single(frame => frame!["phase"]!.GetValue<string>() == "load"
                    && JsonNode.DeepEquals(frame["sensor"], originalGpu));
                window["gpu"]!["approximate_power_averaging_period"] = "00:00:05";
                matchingFrame!["sensor"]!["approximate_power_averaging_period"] = "00:00:05";
            }
            var cpu = window["cpu"]!;
            if (failure == "device-time")
                cpu["end"]!["device_time100_ns"] = cpu["end"]!["device_time100_ns"]!.GetValue<ulong>() + 100_000;
            if (failure == "short-window")
            {
                cpu["start"]!["read_started_timestamp"] = 4800;
                cpu["start"]!["read_completed_timestamp"] = 4801;
                window["scored_seconds"] = (cpu["end"]!["read_started_timestamp"]!.GetValue<long>() - 4801) / 1000d;
                window["batches_per_second"] = window["completed_batches"]!.GetValue<int>() / window["scored_seconds"]!.GetValue<double>();
                cpu["end"]!["device_time100_ns"] = cpu["start"]!["device_time100_ns"]!.GetValue<ulong>()
                    + (ulong)(window["scored_seconds"]!.GetValue<double>() * 10_000_000);
            }
            if (failure is "device-time" or "short-window")
            {
                var joules = (cpu["end"]!["energy_pwh"]!.GetValue<ulong>() - cpu["start"]!["energy_pwh"]!.GetValue<ulong>()) * 3.6e-9;
                var seconds = (cpu["end"]!["device_time100_ns"]!.GetValue<ulong>() - cpu["start"]!["device_time100_ns"]!.GetValue<ulong>()) * 1e-7;
                cpu["average_power_w"] = joules / seconds;
            }
            File.WriteAllText(path, node.ToJsonString());
            var output = Path.Combine(directory, "bad-report.md");
            TestAssert.Equal(1, ReportExit(path, output));
            TestAssert.True(!File.Exists(output));
        }
    }

    private static void GpuStageSaveFailureKeepsDiagnosticsAndPendingFile()
    {
        var directory = NewDirectory();
        var previousError = Console.Error;
        using var errors = new StringWriter();
        try
        {
            Console.SetError(errors);
            TestAssert.Equal(1, Run(CaptureArgs(), directory, (trace, _, token) =>
            {
                Complete(trace, token);
                trace.NvmlShutdownSucceeded = false;
                trace.Errors.Add("simulated NVML shutdown failure");
                trace.Samples[0] = trace.Samples[0] with { Sensor = trace.Samples[0].Sensor with { PowerW = double.NaN } };
            }));
        }
        finally
        {
            Console.SetError(previousError);
        }
        TestAssert.True(errors.ToString().Contains("simulated NVML shutdown failure", StringComparison.Ordinal));
        TestAssert.True(errors.ToString().Contains("GPU 采集记录保存失败", StringComparison.Ordinal));
        TestAssert.Equal(0, Directory.GetFiles(Path.Combine(directory, "results"), "*.json").Length);
        TestAssert.Equal(1, Directory.GetFiles(Path.Combine(directory, "results"), "*.pending").Length);
    }

    private static void GpuStageFilesNeverOverwriteOrEscape()
    {
        var directory = NewDirectory();
        TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, _, token) => Complete(trace, token)));
        var path = ResultPath(directory);
        var original = File.ReadAllText(path);
        TestAssert.Equal(1, ReportExit(path, path));
        TestAssert.Equal(original, File.ReadAllText(path));

        var existing = Path.Combine(directory, "existing.md");
        File.WriteAllText(existing, "keep");
        TestAssert.Equal(1, ReportExit(path, existing));
        TestAssert.Equal("keep", File.ReadAllText(existing));

        var outside = Path.Combine(Path.GetDirectoryName(JsonStore.AllowedWorkspaceRoot)!, "outside-stage");
        var output = Path.Combine(directory, "escaped.md");
        TestAssert.Equal(1, ReportExit(Path.Combine(outside, "stage.json"), output));
        TestAssert.Equal(1, ReportExit(path, Path.Combine(outside, "report.md")));
        TestAssert.Equal(1, ReportExit(path, path + ":report.md"));
        TestAssert.True(!File.Exists(output));

        var target = NewDirectory();
        var redirected = Path.Combine(target, "redirected");
        Directory.CreateSymbolicLink(redirected, directory);
        TestAssert.Equal(1, ReportExit(path, Path.Combine(redirected, "escaped.md")));
        TestAssert.Equal(1, ReportExit(Path.Combine(redirected, "results", Path.GetFileName(path)), output));
        TestAssert.True(!File.Exists(output));

        var blocked = NewDirectory();
        var results = Path.Combine(blocked, "results");
        File.WriteAllText(results, "keep");
        var calls = 0;
        TestAssert.Equal(1, Run(CaptureArgs(), blocked, (_, _, _) => calls++));
        TestAssert.Equal(1, Run(CaptureArgs(), redirected, (_, _, _) => calls++));
        TestAssert.Equal(0, calls);
        TestAssert.Equal("keep", File.ReadAllText(results));
    }

    private static void GpuStageLegacyCommandsKeepOriginalFormat()
    {
        foreach (var (flag, prefix, measure) in new[]
        {
            ("--run-calibration", "gpu-calibration-result-", false), ("--run-measurement-window", "gpu-window-result-", true)
        })
        {
            var directory = NewDirectory();
            TestAssert.Equal(0, Run([flag], directory, (trace, measured, token) =>
            {
                TestAssert.Equal(measure, measured);
                Complete(trace, token);
                if (!measure) trace.MeasurementWindow = null;
            }));
            var path = Directory.GetFiles(directory, prefix + "*.json").Single();
            var record = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            TestAssert.Equal("capture_completed", record["status"]!.GetValue<string>());
            TestAssert.Equal(measure, record.ContainsKey("measurement_window"));
            TestAssert.True(!record.ContainsKey("format_version") && record.ContainsKey("last_batch_verified"));
            TestAssert.Equal(1, ReportExit(path, Path.Combine(directory, "report.md")));
        }
    }

    private static void Seed(CalibrationTrace trace)
    {
        trace.WorkloadVersion = Direct3DCalibrationLoad.Version;
        trace.AdapterLuid = "00000000:00001234";
        trace.DriverSlowdownTemperatureC = 85;
        trace.StopTemperatureC = 75;
    }

    private static void GpuAppCurrentSettingsRecordsNullClockAndSameRun()
    {
        var directory = NewDirectory();
        var result = GpuAppStage.Run(RunId, directory, (trace, measure, token) =>
        {
            TestAssert.True(measure);
            Complete(trace, token);
        }, CancellationToken.None);
        TestAssert.True(result.Completed && !result.FormalEligible && result.ActualAverageClockMHz is null);
        TestAssert.Equal(RunId, result.RunId);
        var record = Read(result.ResultPath);
        TestAssert.Equal(2, record.FormatVersion);
        TestAssert.True(record.Context.RequestedClockMHz is null);
        TestAssert.Equal("paired-measurement", record.Context.Stage);
        TestAssert.Equal(record.CaptureId, result.CaptureId);
        TestAssert.Equal(record.Trace.MeasurementWindow!.BatchesPerSecond, result.BatchesPerSecond!.Value);
        TestAssert.Equal(17d, result.GpuPowerW!.Value);
        TestAssert.True(Report(result.ResultPath, Path.Combine(directory, "current.md")).Contains("当前设置"));
    }

    private static void GpuStageVersionOneRequiresPositiveClockAndVersionTwoAllowsNull()
    {
        var directory = NewDirectory();
        TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, _, token) => Complete(trace, token)));
        var path = ResultPath(directory);
        var original = JsonNode.Parse(File.ReadAllText(path))!;
        foreach (var (version, clock, exit) in new (int Version, int? Clock, int Exit)[] { (1, 1600, 0), (1, null, 1), (2, null, 0), (2, 0, 1) })
        {
            var changed = original.DeepClone();
            changed["format_version"] = version;
            changed["context"]!["requested_clock_m_hz"] = clock;
            File.WriteAllText(path, changed.ToJsonString());
            TestAssert.Equal(exit, ReportExit(path, Path.Combine(directory, $"v{version}-{clock?.ToString() ?? "null"}.md")));
        }
    }

    private static void GpuAppIncompleteAndCancelledNeverExposeScore()
    {
        foreach (var cancel in new[] { false, true })
        {
            var directory = NewDirectory();
            using var stop = new CancellationTokenSource();
            var result = GpuAppStage.Run(RunId, directory, (trace, _, token) =>
            {
                Complete(trace, token);
                if (cancel) stop.Cancel();
                else trace.NvmlShutdownSucceeded = false;
            }, stop.Token);
            TestAssert.True(!result.Completed && result.BatchesPerSecond is null && result.Errors.Count > 0);
            TestAssert.True(result.Cancelled == cancel && result.MaximumTemperatureC is > 0);
            TestAssert.True(Read(result.ResultPath).UnverifiedWindow is not null);
        }
    }

    private static void GpuAppRejectsInvalidCompletionEvidence()
    {
        var result = GpuAppStage.Run(RunId, NewDirectory(), (trace, _, token) =>
        {
            Complete(trace, token);
            trace.MeasurementWindow = trace.MeasurementWindow! with { BatchesPerSecond = 999 };
        }, CancellationToken.None);
        TestAssert.True(!result.Completed && result.BatchesPerSecond is null && result.Errors.Count > 0);
        TestAssert.True(File.Exists(result.ResultPath));
    }

    private static void GpuAppSaveFailureSkipsCollection()
    {
        var directory = NewDirectory();
        File.WriteAllText(Path.Combine(directory, "results"), "keep");
        var calls = 0;
        var result = GpuAppStage.Run(RunId, directory, (_, _, _) => calls++, CancellationToken.None);
        TestAssert.True(!result.Completed && result.BatchesPerSecond is null && result.Errors.Count > 0 && calls == 0);
        TestAssert.Equal("keep", File.ReadAllText(Path.Combine(directory, "results")));
    }

    private static void GpuClockReportUsesVerifiedWindowEvidence()
    {
        var directory = NewDirectory();
        TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, _, token) => Complete(trace, token)));
        var path = ResultPath(directory);
        var original = JsonNode.Parse(File.ReadAllText(path))!;
        AddClockEvidence(original);
        File.WriteAllText(path, original.ToJsonString());
        string report = Report(path, Path.Combine(directory, "clock.md"));
        TestAssert.True(report.Contains("ActualAverageClockMHz=1750") && report.Contains("synthetic-interval-proof"));
        TestAssert.Equal<double?>(1750, GpuStageReport.ReadMeasurement(Read(path), path).ActualAverageClockMHz);
        TestAssert.True(!Read(path).ControlVerified && !Read(path).FormalEligible);
    }

    private static void GpuClockReportKeepsUnverifiedAndLegacyNull()
    {
        foreach (string fault in new[] { "legacy", "v1", "semantics", "proof", "missing", "null-samples", "instantaneous", "single", "gap", "boundary", "foreign", "adapter", "workload", "qpf" })
        {
            var directory = NewDirectory();
            TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, _, token) => Complete(trace, token)));
            var path = ResultPath(directory);
            var record = JsonNode.Parse(File.ReadAllText(path))!;
            AddClockEvidence(record);
            var evidence = record["clock_evidence"]!;
            switch (fault)
            {
                case "legacy": record.AsObject().Remove("clock_evidence"); break;
                case "v1": record["format_version"] = 1; break;
                case "semantics": evidence["update_semantics_verified"] = false; break;
                case "proof": evidence["verification_evidence"] = ""; break;
                case "missing": evidence.AsObject().Remove("update_semantics_verified"); break;
                case "null-samples": evidence["samples"] = null; break;
                case "instantaneous": evidence["interval_semantics"] = "nvml-instantaneous"; break;
                case "single": evidence["samples"]!.AsArray().RemoveAt(2); evidence["samples"]!.AsArray().RemoveAt(1); break;
                case "gap": evidence["maximum_sample_interval"] = 1; break;
                case "boundary": evidence["samples"]![0]!["timestamp"] = evidence["window_start_timestamp"]!.GetValue<long>() + 1; break;
                case "foreign": evidence["capture_id"] = Guid.NewGuid(); break;
                case "adapter": evidence["adapter_luid"] = "foreign"; break;
                case "workload": evidence["workload_version"] = "foreign"; break;
                case "qpf": evidence["timestamp_frequency"] = 1; break;
            }
            File.WriteAllText(path, record.ToJsonString());
            string report = Report(path, Path.Combine(directory, "clock.md"));
            TestAssert.True(report.Contains("ActualAverageClockMHz=null") && !report.Contains("ActualAverageClockMHz=1750"));
            TestAssert.True(!Read(path).FormalEligible && !Read(path).ControlVerified);
            TestAssert.Equal<double?>(null, GpuStageReport.ReadMeasurement(Read(path), path).ActualAverageClockMHz);
        }
    }

    private static void GpuClockReadMeasurementBindsWindowAndCompletion()
    {
        var result = VerifiedClockResult(Guid.NewGuid());
        TestAssert.Equal<double?>(1750, result.ActualAverageClockMHz);
        TestAssert.True(!result.FormalEligible);
        foreach (var invalid in new[] { result with { Completed = false }, result with { Cancelled = true },
            result with { Errors = ["incomplete"] }, result with { RunId = Guid.NewGuid() },
            result with { ClockWindow = result.ClockWindow! with { StartTimestamp = result.ClockWindow.StartTimestamp + 1 } } })
            TestAssert.Equal<double?>(null, invalid.ActualAverageClockMHz);
    }

    internal static GpuMeasurementResult VerifiedClockResult(Guid runId)
    {
        var directory = NewDirectory();
        TestAssert.Equal(0, Run(CaptureArgs(), directory, (trace, _, token) => Complete(trace, token)));
        var path = ResultPath(directory);
        var record = JsonNode.Parse(File.ReadAllText(path))!;
        record["context"]!["run_id"] = runId;
        AddClockEvidence(record);
        File.WriteAllText(path, record.ToJsonString());
        return GpuStageReport.ReadMeasurement(Read(path), path);
    }

    private static void AddClockEvidence(JsonNode record)
    {
        var trace = record["trace"]!;
        var window = trace["measurement_window"]!["cpu"]!;
        long start = window["start"]!["read_completed_timestamp"]!.GetValue<long>();
        long end = window["end"]!["read_started_timestamp"]!.GetValue<long>();
        record["clock_evidence"] = JsonSerializer.SerializeToNode(new
        {
            run_id = record["context"]!["run_id"]!.GetValue<Guid>(), capture_id = record["capture_id"]!.GetValue<Guid>(),
            workload_version = trace["workload_version"]!.GetValue<string>(), adapter_luid = trace["adapter_luid"]!.GetValue<string>(),
            window_start_timestamp = start, window_end_timestamp = end, timestamp_frequency = trace["timestamp_frequency"]!.GetValue<long>(),
            clock_source = "synthetic-held-clock", interval_semantics = "left-held-interval-v1", update_semantics_verified = true,
            verification_evidence = "synthetic-interval-proof", maximum_sample_interval = end - start,
            samples = new[] { new { timestamp = start, clock_m_hz = 1000d }, new { timestamp = start + (end - start) / 4, clock_m_hz = 2000d }, new { timestamp = end, clock_m_hz = 3000d } }
        });
    }

    private static void Complete(CalibrationTrace trace, CancellationToken token)
    {
        Seed(trace);
        var time = new Clock();
        trace.MeasurementWindow = CaptureWithCpu(trace, time, new CpuReadDevice(time, endDeviceTimeSkewMs: 5), token);
        trace.LastBatchVerified = true;
        trace.NvmlShutdownSucceeded = true;
    }

    private static string[] CaptureArgs() =>
    [
        "--capture-gpu-stage", "--run-id", RunId.ToString("D"), "--mode", "Gaming", "--gpu-clock-mhz", "1600",
        "--stage", "scan", "--measurement-index", "1"
    ];

    private static string NewDirectory() => Directory.CreateDirectory(Path.Combine(JsonStore.AllowedWorkspaceRoot,
        ".build", "cge", "stage-tests", Guid.NewGuid().ToString("N"))).FullName;

    private static string ResultPath(string directory) =>
        Directory.GetFiles(Path.Combine(directory, "results"), "gpu-stage-*.json").Single();

    private static GpuStageRecord Read(string path) =>
        JsonSerializer.Deserialize<GpuStageRecord>(File.ReadAllText(path), GpuStageRecord.JsonOptions)!;

    private static string Report(string input, string output)
    {
        TestAssert.Equal(0, ReportExit(input, output));
        return File.ReadAllText(output);
    }

    private static int ReportExit(string input, string output) =>
        Run(["--read-gpu-stage", "--result", input, "--output", output], Path.GetDirectoryName(input)!,
            (_, _, _) => throw new InvalidOperationException("report must not collect"));

    private static int Run(string[] args, string directory, Action<CalibrationTrace, bool, CancellationToken> collect,
        CancellationToken token = default) => GpuCalibrationEntry.Run(args, directory, collect, token);
}
