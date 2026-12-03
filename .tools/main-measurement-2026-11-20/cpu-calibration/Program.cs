using System.Reflection;
using System.Text;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

Console.OutputEncoding = new UTF8Encoding(false);
if (args.Contains(BlenderCpuStage.ReadFlag, StringComparer.Ordinal))
    return BlenderCpuStageReport.Run(args);
if (EtwSessionClockQueryEntry.TryRun(args, Console.Out, Console.Error) is int queryExitCode)
    return queryExitCode;
string directory = BlenderPaths.Check(JsonStore.AllowedWorkspaceRoot,
    Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "CalibrationDirectory").Value!, BlenderPaths.IsLink);
string temperatureDirectory = Path.GetFullPath(Path.Combine(directory, "..", "cpu-temperature"));
if (args.Contains(BlenderCpuStage.CaptureFlag, StringComparer.Ordinal)
    || args.Contains(BlenderOpenDataCaptureEntry.TelemetryCheckFlag, StringComparer.Ordinal)
    || args.Contains("--capture-blender-cpu-reference", StringComparer.Ordinal))
    return BlenderOpenDataCaptureEntry.Run(args, directory);

if (args.SequenceEqual(["--capture-sustained-cpu"]))
    return CpuSustainedCaptureEntry.Run(args, directory,
        (trace, token) => CpuSustainedCaptureEntry.Collect(trace, temperatureDirectory, token));

return CpuCalibrationEntry.Run(args, directory,
    (trace, token) => CpuCalibrationEntry.Collect(trace, temperatureDirectory, token));
