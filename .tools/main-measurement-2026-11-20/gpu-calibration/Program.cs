using System.Reflection;
using System.Runtime.InteropServices;

namespace PerformanceTuner.GpuCalibration;

internal static class Program
{
    private static int Main(string[] args)
    {
        var directory = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(entry => entry.Key == "CalibrationDirectory").Value!;
        var collect = OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.X64
            ? (Action<CalibrationTrace, bool, CancellationToken>)GpuCalibrationEntry.Collect : null;
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler stop = (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += stop;
        try
        {
            return GpuCalibrationEntry.Run(args, directory, collect, cancellation.Token);
        }
        finally
        {
            Console.CancelKeyPress -= stop;
        }
    }
}
