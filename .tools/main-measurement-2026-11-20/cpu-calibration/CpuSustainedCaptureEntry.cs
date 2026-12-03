using System.Text.Json;
using PerformanceTuner.App;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal static class CpuSustainedCaptureEntry
{
    internal static int Run(string[] args, string directory,
        Action<CpuSustainedCaptureTrace, CancellationToken> collect)
    {
        if (!args.SequenceEqual(["--capture-sustained-cpu"]))
        {
            Console.Error.WriteLine("Usage: CpuCalibration --capture-sustained-cpu (explicitly authorized sustained CPU workload)");
            return 2;
        }

        string fullDirectory = Path.GetFullPath(directory);
        Directory.CreateDirectory(fullDirectory);
        string path = Path.Combine(fullDirectory, $"cpu-sustained-capture-{Guid.NewGuid():N}.json");
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler stop = (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += stop;
        CpuSustainedCaptureTrace trace;
        try
        {
            trace = Capture(collect, cancellation.Token);
        }
        finally
        {
            Console.CancelKeyPress -= stop;
        }
        JsonSerializer.Serialize(output, trace, new JsonSerializerOptions { WriteIndented = true });
        output.WriteByte((byte)'\n');
        output.Dispose();
        Console.WriteLine(path);
        try
        {
            Console.WriteLine(CpuSustainedCaptureLog.Write(trace, path));
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"审阅日志生成失败：{error.GetType().Name}: {error.Message}");
        }
        foreach (string error in trace.Errors) Console.Error.WriteLine(error);
        return trace.Status == "capture_completed" ? 0 : 1;
    }

    internal static CpuSustainedCaptureTrace Capture(
        Action<CpuSustainedCaptureTrace, CancellationToken> collect,
        CancellationToken token)
    {
        var trace = new CpuSustainedCaptureTrace { StartedUtc = DateTimeOffset.UtcNow };
        try
        {
            collect(trace, token);
            token.ThrowIfCancellationRequested();
        }
        catch (Exception error)
        {
            trace.Status = "capture_incomplete";
            trace.Cancelled = error is OperationCanceledException && token.IsCancellationRequested;
            trace.Errors.Add($"{error.GetType().Name}: {error.Message}");
        }
        finally { trace.EndedUtc = DateTimeOffset.UtcNow; }
        return trace;
    }

    internal static void Collect(CpuSustainedCaptureTrace trace, string temperatureDirectory,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        trace.Host = NativeHost.Read();
        if (trace.Host.Rejection is { } reason) throw new InvalidOperationException(reason);
        byte[] module = NativePawnIo.ReadVerifiedModule(temperatureDirectory);
        using var api = NativePawnIo.LoadVerified(temperatureDirectory);
        var time = TimeProvider.System;
        var reader = new DtsReader(api, module, time);
        CpuSustainedCapture.Execute(trace, reader, time, CpuCalibrationEntry.OnAc, EmiCpuPowerReader.Open,
            cancellation => CpuHashLoad.RunBoundedBatch(time,
                TimeSpan.FromMilliseconds(trace.MaximumBatchDurationMilliseconds), cancellation), token);
    }
}
