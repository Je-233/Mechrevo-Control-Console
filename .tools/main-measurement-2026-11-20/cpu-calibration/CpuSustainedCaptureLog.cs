using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal static class CpuSustainedCaptureLog
{
    internal static string Write(CpuSustainedCaptureTrace trace, string jsonPath)
    {
        var jsonFile = new FileInfo(jsonPath);
        string sha256;
        using (var json = new FileStream(jsonPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            sha256 = Convert.ToHexString(SHA256.HashData(json));

        string logPath = Path.ChangeExtension(jsonPath, ".log");
        string text = Format(trace, Path.GetFullPath(jsonPath), jsonFile.Length, sha256);
        using var output = new FileStream(logPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(text);
        return logPath;
    }

    private static string Format(CpuSustainedCaptureTrace trace, string jsonPath, long jsonBytes, string sha256)
    {
        var text = new StringBuilder();
        text.AppendLine("CPU 持续采集审阅日志");
        text.AppendLine($"采集状态: {trace.Status}");
        text.AppendLine($"开始时间 (UTC): {FormatTime(trace.StartedUtc)}");
        text.AppendLine($"结束时间 (UTC): {FormatTime(trace.EndedUtc)}");
        text.AppendLine($"总耗时: {(trace.EndedUtc - trace.StartedUtc).TotalSeconds.ToString("F3", CultureInfo.InvariantCulture)} 秒");
        text.AppendLine($"主机检查: {FormatHost(trace)}");
        text.AppendLine($"温度初始化: {FormatTemperatureOpen(trace)}");
        text.AppendLine($"温度清理: {FormatTemperatureClose(trace)}");
        text.AppendLine($"EMI 初始化: {trace.EmiOpenStatus?.ToString() ?? "未尝试"}");
        text.AppendLine($"起始温度: {FormatTemperature(trace.InitialTemperatureCheck)}");
        text.AppendLine($"最高温度: {FormatMaximumTemperature(trace)}");
        text.AppendLine();
        AppendWindows(text, "预热窗口", trace.WarmupWindows);
        text.AppendLine();
        AppendWindows(text, "计分窗口", trace.ScoringWindows);
        text.AppendLine();
        text.AppendLine($"错误 ({trace.Errors.Count}):");
        if (trace.Errors.Count == 0)
            text.AppendLine("  无");
        else
            foreach (string error in trace.Errors) text.AppendLine($"  - {error}");
        text.AppendLine();
        text.AppendLine($"原始 JSON: {jsonPath}");
        text.AppendLine($"原始 JSON 大小: {jsonBytes} 字节");
        text.AppendLine($"原始 JSON SHA-256: {sha256}");
        return text.ToString();
    }

    private static void AppendWindows(StringBuilder text, string heading,
        IReadOnlyList<CpuSustainedCaptureWindowTrace> windows)
    {
        text.AppendLine($"{heading}（共 {windows.Count} 个）:");
        if (windows.Count == 0)
        {
            text.AppendLine("  无");
            return;
        }

        foreach (var window in windows)
        {
            text.AppendLine($"  第 {window.Index} 窗 | 状态: {window.Status}");
            text.AppendLine($"    实际时长: {FormatNumber(window.ActualSeconds, "F3")} 秒 / 目标 {window.TargetDurationSeconds} 秒");
            text.AppendLine($"    完整批次: {window.CompletedBatchCount}；校验摘要: {window.CompletedHashes}");
            string partial = window.Status == "complete" ? string.Empty : "（未完成；不计作成绩）";
            double? hashesPerSecond = window.ActualSeconds is > 0
                ? window.CompletedHashes / window.ActualSeconds.Value
                : null;
            text.AppendLine($"    吞吐率: {FormatNumber(hashesPerSecond, "F2")} 次摘要/秒 {partial}");
            text.AppendLine($"    CPU 封装平均功耗: {FormatNumber(window.AveragePackagePowerW, "F2")} W");
            text.AppendLine($"    有效温度样本: {window.TemperatureSampleCount}；平均: {FormatNumber(window.MeanTemperatureCelsius, "F1")} °C；最高: {FormatNumber(window.MaximumTemperatureCelsius, "F1")} °C");
        }
    }

    private static string FormatHost(CpuSustainedCaptureTrace trace) => trace.Host switch
    {
        null => "未读取",
        { Rejection: { } rejection } => $"未通过: {rejection}",
        _ => "已通过"
    };

    private static string FormatTemperatureOpen(CpuSustainedCaptureTrace trace) => trace.TemperatureOpen switch
    {
        null => "未尝试",
        { Ok: true } opened => $"成功，参考温度 {opened.TargetCelsius} °C",
        { Error: { } error } => $"失败: {error}",
        _ => "失败"
    };

    private static string FormatTemperatureClose(CpuSustainedCaptureTrace trace) => trace.TemperatureClose switch
    {
        null => "未尝试",
        { Ok: true } => "成功",
        _ => "失败"
    };

    private static string FormatTemperature(DtsReadResult? reading) => reading switch
    {
        { Ok: true, TemperatureCelsius: { } temperature } => $"{temperature} °C",
        { Error: { } error } => $"读取失败: {error}",
        null => "未记录",
        _ => "读取失败"
    };

    private static string FormatMaximumTemperature(CpuSustainedCaptureTrace trace)
    {
        int? maximum = trace.InitialTemperatureCheck is { Ok: true } initial
            ? initial.TemperatureCelsius
            : null;
        foreach (var window in trace.WarmupWindows.Concat(trace.ScoringWindows))
        {
            if (window.MaximumTemperatureCelsius is int temperature && (maximum is null || temperature > maximum))
                maximum = temperature;
        }
        return maximum is int maximumCelsius
            ? $"{maximumCelsius.ToString(CultureInfo.InvariantCulture)} °C"
            : "未记录";
    }

    private static string FormatNumber(double? value, string format) =>
        value?.ToString(format, CultureInfo.InvariantCulture) ?? "未记录";

    private static string FormatTime(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss.fff 'UTC'", CultureInfo.InvariantCulture);
}
