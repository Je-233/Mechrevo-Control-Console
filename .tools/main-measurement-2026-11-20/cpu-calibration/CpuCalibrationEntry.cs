using System.Runtime.InteropServices;
using System.Text.Json;
using PerformanceTuner.App;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal static class CpuCalibrationEntry
{
    internal static int Run(string[] args, string directory,
        Action<CpuThermalTrace, CancellationToken> collect)
    {
        if (!args.SequenceEqual(["--run-short-cpu"]))
        {
            Console.Error.WriteLine("Usage: CpuCalibration --run-short-cpu (explicitly authorized short CPU workload)");
            return 2;
        }

        string path = Path.Combine(directory, $"cpu-short-result-{DateTime.UtcNow.Ticks}.json");
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler stop = (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += stop;
        CpuThermalTrace trace;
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
        Console.WriteLine(path);
        foreach (string error in trace.Errors) Console.Error.WriteLine(error);
        return trace.Status == "capture_completed" ? 0 : 1;
    }

    internal static CpuThermalTrace Capture(Action<CpuThermalTrace, CancellationToken> collect,
        CancellationToken token)
    {
        var trace = new CpuThermalTrace { StartedUtc = DateTimeOffset.UtcNow };
        try
        {
            collect(trace, token);
            token.ThrowIfCancellationRequested();
        }
        catch (Exception error)
        {
            trace.Status = "capture_incomplete";
            trace.MeasurementWindow = null;
            trace.Cancelled = error is OperationCanceledException && token.IsCancellationRequested;
            trace.Errors.Add($"{error.GetType().Name}: {error.Message}");
        }
        finally { trace.EndedUtc = DateTimeOffset.UtcNow; }
        return trace;
    }

    internal static void Collect(CpuThermalTrace trace, string temperatureDirectory, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        trace.Host = NativeHost.Read();
        if (trace.Host.Rejection is { } reason) throw new InvalidOperationException(reason);
        byte[] module = NativePawnIo.ReadVerifiedModule(temperatureDirectory);
        using var api = NativePawnIo.LoadVerified(temperatureDirectory);
        var time = TimeProvider.System;
        var reader = new DtsReader(api, module, time);
        CpuThermalRun.Execute(trace, reader, time, OnAc, EmiCpuPowerReader.Open,
            cancellation => CpuHashLoad.RunBoundedBatch(time,
                TimeSpan.FromMilliseconds(trace.MaximumBatchDurationMs), cancellation), token);
    }

    internal static bool OnAc() => GetSystemPowerStatus(out var status) != 0 && status.AcLineStatus == 1;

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
