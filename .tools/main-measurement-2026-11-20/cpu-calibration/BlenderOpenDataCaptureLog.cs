using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PerformanceTuner.CpuCalibration;

internal sealed record BlenderOpenDataCaptureBounds(DateTimeOffset StartedUtc, DateTimeOffset EndedUtc,
    long StartedTimestamp, long EndedTimestamp, long TimestampFrequency);

internal sealed record BlenderOpenDataEvidenceFile(string Role, string Path, bool Exists,
    long? SizeBytes, string? Sha256, string? Error);

internal static class BlenderOpenDataCaptureLog
{
    internal const string ManifestFileName = "blender-open-data-manifest.json";
    internal const string LogFileName = "blender-open-data-capture.log";
    internal const string OfficialQueryUrl = "https://opendata.blender.org/benchmarks/query/?blender_version=5.2.0&group_by=device_name";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    internal static bool Write(BlenderOpenDataCaptureTrace trace, string resultDirectory,
        BlenderOpenDataCaptureBounds bounds, Func<string, FileStream>? createExclusive = null)
    {
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(resultDirectory));
        string manifestPath = Path.Combine(root, ManifestFileName);
        string manifestPendingPath = manifestPath + ".pending";
        string logPath = Path.Combine(root, LogFileName);
        var files = CollectEvidenceFiles(trace, root);
        bool requiredRawFilesExist = files.All(file => file.Exists && file.Error is null);
        bool completeShape = trace.TelemetryCheckRunId.HasValue
            ? trace.Status == "single_suite_diagnostic_completed" && trace.StageContext is null && trace.Summary is null
                && trace.RenderTelemetry is not null
                && trace.Suites is [{ Phase: "diagnostic", Index: 1, Scenes.Count: 3, RenderWindows: { Count: 3 } windows }]
                && windows.All(window => window.Status == "complete")
            : trace.Status == "capture_completed" && trace.Summary is not null && trace.Suites.Count == 7;
        bool structurallyComplete = completeShape && !trace.Cancelled && trace.Preparation.Count == 2
            && trace.Preparation.All(attempt => attempt.ExitCode == 0 && attempt.ActiveProcessCount == 0 && attempt.Error is null)
            && trace.Suites.All(suite => suite.Status == "complete" && suite.ExitCode == 0
                && suite.ActiveProcessCount == 0 && suite.Error is null);
        bool manifestCollision = ExistsAny(manifestPath);
        bool manifestPendingCollision = ExistsAny(manifestPendingPath);
        bool logCollision = ExistsAny(logPath);
        if (!requiredRawFilesExist) AddError(trace, "required_raw_stream_missing_or_invalid");
        if (!structurallyComplete) AddError(trace, "capture_trace_not_complete");
        if (manifestCollision) AddError(trace, "manifest_path_already_exists");
        if (manifestPendingCollision) AddError(trace, "manifest_staging_path_already_exists");
        if (logCollision) AddError(trace, "text_log_path_already_exists");
        if (!requiredRawFilesExist || !structurallyComplete || trace.Errors.Count != 0
            || manifestCollision || manifestPendingCollision || logCollision)
        {
            trace.Status = "capture_incomplete";
            trace.Summary = null;
        }

        if (manifestCollision || manifestPendingCollision) return false;

        byte[] manifestBytes = ManifestBytes(trace, bounds, files);
        string manifestHash = Convert.ToHexString(SHA256.HashData(manifestBytes));
        bool manifestPendingCreated = false;
        try
        {
            using var manifest = CreateExclusive(manifestPendingPath, createExclusive);
            manifestPendingCreated = true;
            manifest.Write(manifestBytes);
            manifest.Flush(flushToDisk: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            trace.Status = "capture_incomplete";
            trace.Summary = null;
            AddError(trace, $"manifest_write_failed: {error.GetType().Name}: {error.Message}");
            DeleteCreatedFile(manifestPendingPath, manifestPendingCreated, trace, "manifest_cleanup_failed");
            return false;
        }

        if (!logCollision)
        {
            byte[] logBytes = Encoding.UTF8.GetBytes(FormatLog(trace, bounds, root, files,
                manifestBytes.LongLength, manifestHash));
            bool logCreated = false;
            try
            {
                using var log = CreateExclusive(logPath, createExclusive);
                logCreated = true;
                log.Write(logBytes);
                log.Flush(flushToDisk: true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                trace.Status = "capture_incomplete";
                trace.Summary = null;
                AddError(trace, $"text_log_write_failed: {error.GetType().Name}: {error.Message}");
                DeleteCreatedFile(logPath, logCreated, trace, "text_log_cleanup_failed");
                DeleteCreatedFile(manifestPendingPath, manifestPendingCreated, trace, "manifest_cleanup_failed");
                return false;
            }
        }

        try
        {
            File.Move(manifestPendingPath, manifestPath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            trace.Status = "capture_incomplete";
            trace.Summary = null;
            AddError(trace, $"manifest_publish_failed: {error.GetType().Name}: {error.Message}");
            DeleteCreatedFile(manifestPendingPath, manifestPendingCreated, trace, "manifest_cleanup_failed");
            return false;
        }

        return trace.Status is "capture_completed" or "single_suite_diagnostic_completed";
    }

    private static byte[] ManifestBytes(BlenderOpenDataCaptureTrace trace,
        BlenderOpenDataCaptureBounds bounds, IReadOnlyList<BlenderOpenDataEvidenceFile> files)
    {
        var manifest = new
        {
            schemaVersion = 1,
            launcherUrl = BlenderOpenDataRuntime.LauncherUrl,
            officialQueryUrl = OfficialQueryUrl,
            confirmedProfileNotice = trace.StageContext?.ControlVerified == true
                ? "Official window and EC setting readbacks agree; this does not establish measured or sustained power."
                : "User-supplied profile label; not independently verified.",
            captureBounds = bounds,
            captureTrace = trace,
            evidenceFiles = files
        };
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(manifest, JsonOptions);
        return [.. json, (byte)'\n'];
    }

    private static IReadOnlyList<BlenderOpenDataEvidenceFile> CollectEvidenceFiles(
        BlenderOpenDataCaptureTrace trace, string root)
    {
        var requested = new List<(string Role, string Path)>();
        foreach (var attempt in trace.Preparation)
        {
            requested.Add(($"preparation:{attempt.Stage}:stdout", attempt.StandardOutputPath));
            requested.Add(($"preparation:{attempt.Stage}:stderr", attempt.StandardErrorPath));
        }
        foreach (var suite in trace.Suites)
        {
            requested.Add(($"suite:{suite.Phase}:{suite.Index}:stdout", suite.StandardOutputPath));
            requested.Add(($"suite:{suite.Phase}:{suite.Index}:stderr", suite.StandardErrorPath));
        }

        var entries = new List<BlenderOpenDataEvidenceFile>(requested.Count);
        foreach (var (role, requestedPath) in requested)
        {
            string relative;
            string full;
            try
            {
                full = Path.GetFullPath(requestedPath);
                if (!Within(full, root)) throw new IOException("Raw stream path escapes the result directory.");
                foreach (string ancestor in Ancestors(full))
                    if (BlenderPaths.IsLink(ancestor)) throw new IOException("Raw stream path traverses a reparse point.");
                relative = Path.GetRelativePath(root, full);
                if (!File.Exists(full))
                {
                    entries.Add(new(role, relative, false, null, null, "file_missing"));
                    continue;
                }

                var info = new FileInfo(full);
                using var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
                entries.Add(new(role, relative, true, info.Length,
                    Convert.ToHexString(SHA256.HashData(stream)), null));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException
                or ArgumentException or NotSupportedException)
            {
                string displayPath = string.IsNullOrWhiteSpace(requestedPath) ? "<missing-path>" : requestedPath;
                entries.Add(new(role, displayPath, false, null, null,
                    $"{error.GetType().Name}: {error.Message}"));
            }
        }
        return entries;
    }

    private static string FormatLog(BlenderOpenDataCaptureTrace trace, BlenderOpenDataCaptureBounds bounds,
        string root, IReadOnlyList<BlenderOpenDataEvidenceFile> files, long manifestBytes, string manifestHash)
    {
        var text = new StringBuilder();
        text.AppendLine(trace.TelemetryCheckRunId.HasValue ? "Blender CPU 单套遥测诊断证据索引"
            : trace.StageContext is null ? "Blender Open Data CPU 参考采集证据索引" : "Blender 内部 CPU 阶段采集证据索引");
        if (trace.TelemetryCheckRunId is Guid id)
            text.AppendLine($"诊断 RunId={id:D}；无正式 Summary，平均 CPU 频率未知。");
        if (trace.StageContext is { } context)
        {
            text.AppendLine($"阶段身份: RunId={context.RunId:D}; Stage={context.Stage}; MeasurementIndex={context.MeasurementIndex}; WorkloadId={context.WorkloadId}");
            text.AppendLine($"请求功耗设置: {context.RequestedPowerLimitW.ToString("R", CultureInfo.InvariantCulture)} W；{(context.ControlVerified ? "官方界面与 EC 设置读回一致" : "未确认设置读回")}。");
            text.AppendLine($"ControlVerified={context.ControlVerified.ToString().ToLowerInvariant()}; FormalEligible=false; ActualAverageClockMHz=null（未知）。EMI W为套级平均封装功耗，不是计分窗口功耗。");
            text.AppendLine("EC 设置确认不等于实测功耗，不要求负载持续达到设置值。");
        }
        text.AppendLine(trace.Status == "capture_incomplete"
            ? "采集状态: capture_incomplete"
            : "采集状态: 仅以本日志中 SHA-256 匹配的已发布 JSON manifest 为准；此文本日志不单独声明成功");
        text.AppendLine($"UTC 起止: {Utc(bounds.StartedUtc)} — {Utc(bounds.EndedUtc)}");
        text.AppendLine($"单调时钟边界: start={bounds.StartedTimestamp}; end={bounds.EndedTimestamp}; frequency={bounds.TimestampFrequency}");
        text.AppendLine($"采集身份: PID={trace.ProcessId}; runtime={trace.RuntimeVersion}; timestampSource={trace.TimestampSource}; frequency={trace.TimestampFrequency}");
        text.AppendLine($"用户确认档位标签: {trace.ConfirmedProfile ?? "未记录"}");
        if (trace.ThermalPolicy is { } policy)
        {
            text.AppendLine($"温度策略: {policy.Version}; 首套起温上限={policy.MaximumStartingTemperatureCelsius}°C; 即时停止≥{policy.InstantStopTemperatureCelsius}°C; " +
                $"持续高温线={policy.SustainedTemperatureCelsius?.ToString(CultureInfo.InvariantCulture) ?? "未启用"}°C; " +
                $"持续时长={policy.SustainedDurationMilliseconds?.ToString(CultureInfo.InvariantCulture) ?? "未启用"} ms; 监测范围={policy.MonitoringScope}");
            if (policy.MonitoringScope == "per-suite-observed")
                text.AppendLine("每套连续观测段内计时；套间无测温区间未知，不合并高温时间，也不推断已降温。");
        }
        else text.AppendLine("温度策略: 旧版/未记录");
        text.AppendLine(trace.StageContext?.ControlVerified == true
            ? "档位标签来源: 本次游戏档上下文；官方界面与 EC 设置读回一致"
            : "档位标签来源: user-supplied; not independently verified");
        text.AppendLine($"启动器: {trace.Launcher?.LauncherPath ?? "未记录"}; version={trace.Launcher?.Version ?? "未记录"}; SHA-256={trace.Launcher?.Sha256 ?? "未记录"}");
        text.AppendLine($"Blender: {trace.Blender?.ExecutablePath ?? "未记录"}; SHA-256={trace.Blender?.Sha256 ?? "未记录"}");
        text.AppendLine($"官方 5.2.0 查询: {OfficialQueryUrl}");
        text.AppendLine($"交流供电初始检查: {trace.PreflightAcChecks.FirstOrDefault()?.OnAc.ToString() ?? "未记录"}");
        text.AppendLine($"DTS 打开/关闭: {trace.TemperatureOpen?.Ok.ToString() ?? "未尝试"}/{trace.TemperatureClose?.Ok.ToString() ?? "未尝试"}");
        text.AppendLine($"EMI 打开状态/关闭错误: {trace.EmiOpenStatus?.ToString() ?? "未尝试"}/{trace.EmiCloseError ?? "无"}");
        text.AppendLine($"预热窗: {trace.Suites.Count(suite => suite.Phase == "warmup")}; 计分窗: {trace.Suites.Count(suite => suite.Phase == "scoring")}");
        foreach (var preparation in trace.Preparation)
            text.AppendLine($"准备阶段 {preparation.Stage}: UTC={Utc(preparation.StartedUtc)} — {Utc(preparation.EndedUtc)}; " +
                $"单调时钟={preparation.StartedTimestamp}..{preparation.EndedTimestamp}; exit={preparation.ExitCode?.ToString(CultureInfo.InvariantCulture) ?? "未记录"}; " +
                $"活动进程={preparation.ActiveProcessCount?.ToString(CultureInfo.InvariantCulture) ?? "未知"}");
        text.AppendLine("温控 等待返回是同步等待结束后的观察时间，并非内核超时精确到期点。");
        foreach (var suite in trace.Suites)
        {
            text.AppendLine($"窗口 {suite.Phase}-{suite.Index}: 状态={suite.Status}; UTC={Utc(suite.StartedUtc)} — {Utc(suite.EndedUtc)}; " +
                $"单调时钟={suite.StartedTimestamp}..{suite.EndedTimestamp}; exit={suite.ExitCode?.ToString(CultureInfo.InvariantCulture) ?? "未记录"}; " +
                $"活动进程={suite.ActiveProcessCount?.ToString(CultureInfo.InvariantCulture) ?? "未知"}; " +
                $"EMI W={suite.AveragePackagePowerW?.ToString("F3", CultureInfo.InvariantCulture) ?? "未记录"}; " +
                $"DTS 平均温度={suite.MeanTemperatureCelsius?.ToString("F2", CultureInfo.InvariantCulture) ?? "未记录"}°C; " +
                $"最高温度={suite.MaximumTemperatureCelsius?.ToString(CultureInfo.InvariantCulture) ?? "未记录"}°C; " +
                $"安全线程 OS TID={suite.SafetyWorkerOsThreadId?.ToString(CultureInfo.InvariantCulture) ?? "未记录"}");
            if (suite.SafetyPriority is { } priority)
                text.AppendLine($"温控线程优先级 原值={priority.Original} 请求={priority.Requested} " +
                    $"设置后={priority.Applied} 恢复后={priority.Restored} 设置错误={priority.ApplyError} 恢复错误={priority.RestoreError}");
            if (suite.ThermalStop is { } stop)
            {
                string kind = stop.Kind switch { "starting" => "起温超过门槛", "instant" => "即时温度触线", "sustained" => "持续高温触线", _ => stop.Kind };
                text.AppendLine($"温停: {kind}; 实测={stop.TemperatureCelsius}°C; 阈值={stop.ThresholdCelsius}°C; " +
                    $"已观测持续时间={stop.ObservedDurationMilliseconds?.ToString("0.###",CultureInfo.InvariantCulture) ?? "未记录"} ms; " +
                    $"sample={stop.SampleTimestamp}; decision={stop.DecisionTimestamp}; highSince={stop.SustainedSinceTimestamp?.ToString(CultureInfo.InvariantCulture) ?? "未记录"}");
            }
            for (int index = 0; index < suite.SafetyCheckTimings.Count; index++)
            {
                var timing = suite.SafetyCheckTimings[index];
                text.AppendLine($"温控检查 {suite.Phase}-{suite.Index}/{index + 1}: " +
                    $"等待开始={timing.WaitStartedTimestamp?.ToString(CultureInfo.InvariantCulture) ?? "未发生"}; " +
                    $"等待返回={timing.WaitReturnedTimestamp?.ToString(CultureInfo.InvariantCulture) ?? "未发生"}; " +
                    $"判定now={timing.DecisionTimestamp?.ToString(CultureInfo.InvariantCulture) ?? "未发生"}; " +
                    $"温度索引={timing.TemperatureCheckIndex?.ToString(CultureInfo.InvariantCulture) ?? "未发生"}; " +
                    $"frequency={suite.TimestampFrequency.ToString(CultureInfo.InvariantCulture)}; " +
                    $"WaitOne 请求ms={timing.WaitRequestMilliseconds?.ToString(CultureInfo.InvariantCulture) ?? "未发生"}; " +
                    $"调用开始={timing.WaitCallStartedTimestamp?.ToString(CultureInfo.InvariantCulture) ?? "未发生"}; " +
                    $"调用返回={timing.WaitCallReturnedTimestamp?.ToString(CultureInfo.InvariantCulture) ?? "未发生"}; " +
                    $"signaled={timing.WaitSignaled?.ToString() ?? "未发生"}; " +
                    $"调用错误={timing.WaitCallError ?? "无"}");
            }
        }
        text.AppendLine();
        text.AppendLine("原始 stdout/stderr 证据（路径相对于结果目录）:");
        if (files.Count == 0) text.AppendLine("  无");
        foreach (var file in files)
        {
            string hash = file.Sha256 ?? "未生成";
            string size = file.SizeBytes?.ToString(CultureInfo.InvariantCulture) ?? "未生成";
            text.AppendLine($"  {file.Role} | {file.Path} | 存在={file.Exists} | {size} 字节 | SHA-256={hash}" +
                (file.Error is null ? "" : $" | 错误={file.Error}"));
        }
        text.AppendLine();
        text.AppendLine($"JSON manifest: {Path.GetFullPath(Path.Combine(root, ManifestFileName))}");
        text.AppendLine($"JSON manifest 大小: {manifestBytes.ToString(CultureInfo.InvariantCulture)} 字节");
        text.AppendLine($"JSON manifest SHA-256: {manifestHash}");
        text.AppendLine("文本日志说明: derived index; excluded from its own hash list");
        if (trace.Errors.Count > 0)
        {
            text.AppendLine();
            text.AppendLine($"错误 ({trace.Errors.Count}):");
            foreach (string error in trace.Errors) text.AppendLine($"  - {error}");
        }
        return text.ToString();
    }

    private static IEnumerable<string> Ancestors(string path)
    {
        for (string? current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
            yield return current;
    }

    private static bool Within(string path, string root) =>
        path.Equals(root, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);

    private static bool ExistsAny(string path)
    {
        try { _ = File.GetAttributes(path); return true; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }

    private static void AddError(BlenderOpenDataCaptureTrace trace, string error)
    {
        if (!trace.Errors.Contains(error, StringComparer.Ordinal)) trace.Errors.Add(error);
    }

    private static FileStream CreateExclusive(string path, Func<string, FileStream>? createExclusive) =>
        createExclusive is null
            ? new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)
            : createExclusive(path);

    private static void DeleteCreatedFile(string path, bool created, BlenderOpenDataCaptureTrace trace, string errorPrefix)
    {
        if (!created) return;
        try { File.Delete(path); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            AddError(trace, $"{errorPrefix}: {error.GetType().Name}: {error.Message}");
        }
    }

    private static string Utc(DateTimeOffset time) => time.ToUniversalTime()
        .ToString("yyyy-MM-dd HH:mm:ss.fff 'UTC'", CultureInfo.InvariantCulture);
}
