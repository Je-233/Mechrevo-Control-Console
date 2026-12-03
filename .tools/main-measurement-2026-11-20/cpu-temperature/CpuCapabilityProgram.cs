using System.Reflection;
using System.Text;
using System.Text.Json;

namespace PerformanceTuner.CpuTemperature;

internal static class CpuCapabilityProgram
{
    internal static int Dispatch(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        string directory = typeof(CpuCapabilityProgram).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "DiagnosticDirectory").Value!;
        return Run(args, directory, Collect);
    }

    internal static int Run(
        string[] args,
        string directory,
        Action<CpuCapabilityTrace, CancellationToken> collect)
    {
        if (!args.SequenceEqual(["--read-capabilities"]))
        {
            Console.Error.WriteLine("Usage: CpuTemperature --read-capabilities (CPU capabilities and raw MSR reads only)");
            return 2;
        }

        string path = Path.Combine(directory, $"cpu-capability-result-{DateTime.UtcNow.Ticks}.json");
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler stop = (_, args) => { args.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += stop;
        var trace = new CpuCapabilityTrace { StartedUtc = DateTimeOffset.UtcNow };
        try
        {
            collect(trace, cancellation.Token);
        }
        catch (Exception error)
        {
            trace.Status = "capture_incomplete";
            trace.Errors.Add($"{error.GetType().Name}: {error.Message}");
        }
        finally
        {
            Console.CancelKeyPress -= stop;
            trace.EndedUtc = DateTimeOffset.UtcNow;
            JsonSerializer.Serialize(output, trace, new JsonSerializerOptions { WriteIndented = true });
            output.WriteByte((byte)'\n');
        }
        Console.WriteLine(path);
        return trace.Status == "capture_completed" ? 0 : 1;
    }

    private static void Collect(CpuCapabilityTrace trace, CancellationToken token)
    {
        string directory = typeof(CpuCapabilityProgram).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "DiagnosticDirectory").Value!;
        byte[] module = NativePawnIo.ReadVerifiedModule(directory);
        using var api = NativePawnIo.LoadVerified(directory);
        Action<TimeSpan, CancellationToken> wait = (delay, ct) =>
        {
            if (ct.WaitHandle.WaitOne(delay)) ct.ThrowIfCancellationRequested();
        };

        CpuCapabilityTrace captured = CpuCapabilityCapture.Run(api, module,
            new WindowsCpuCapabilityPlatform(), TimeProvider.System, wait, token);
        trace.Status = captured.Status;
        trace.EndedUtc = captured.EndedUtc;
        trace.Host = captured.Host;
        trace.Cpuid = captured.Cpuid;
        trace.LogicalProcessors.AddRange(captured.LogicalProcessors);
        trace.OpenAndModuleCalls.AddRange(captured.OpenAndModuleCalls);
        trace.PackageMsrReads.AddRange(captured.PackageMsrReads);
        trace.Processors.AddRange(captured.Processors);
        trace.Errors.AddRange(captured.Errors);
        trace.Cancelled = captured.Cancelled;
        trace.CounterSkipReason = captured.CounterSkipReason;
        trace.CounterSweepTiming = captured.CounterSweepTiming;
    }
}
