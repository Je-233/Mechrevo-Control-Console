using System.Reflection;
using System.Text;
using System.Text.Json;

namespace PerformanceTuner.CpuTemperature;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.SequenceEqual(["--read-capabilities"]))
            return CpuCapabilityProgram.Dispatch(args);
        string directory = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "DiagnosticDirectory").Value!;
        return Run(args, directory, Collect);
    }

    internal static int Run(string[] args, string directory, Action<TemperatureTrace, CancellationToken> collect)
    {
        if (!args.SequenceEqual(["--read-only"]))
        {
            Console.Error.WriteLine("Usage: CpuTemperature --read-only (idle temperature reads only)");
            return 2;
        }

        string path = Path.Combine(directory, $"cpu-dts-result-{DateTime.UtcNow.Ticks}.json");
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler stop = (_, args) => { args.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += stop;
        var trace = new TemperatureTrace { StartedUtc = DateTimeOffset.UtcNow };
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

    private static void Collect(TemperatureTrace trace, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        trace.Host = NativeHost.Read();
        if (trace.Host.Rejection is { } reason) throw new InvalidOperationException(reason);
        string directory = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "DiagnosticDirectory").Value!;
        byte[] module = NativePawnIo.ReadVerifiedModule(directory);
        token.ThrowIfCancellationRequested();
        using var api = NativePawnIo.LoadVerified(directory);
        var time = TimeProvider.System;
        var reader = new DtsReader(api, module, time);
        TemperatureCapture.Run(trace, reader, time, (delay, ct) =>
        {
            if (ct.WaitHandle.WaitOne(delay)) ct.ThrowIfCancellationRequested();
        }, token);
    }
}
