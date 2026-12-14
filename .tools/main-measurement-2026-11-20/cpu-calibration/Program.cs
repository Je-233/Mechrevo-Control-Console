using System.Reflection;
using System.Text;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

Console.OutputEncoding = new UTF8Encoding(false);
if (await BlenderGcuDiagnostic.RunPairReportCommandAsync(args, JsonStore.AllowedWorkspaceRoot, Console.Out) is int pairReportExitCode)
    return pairReportExitCode;
if (BlenderGcuDiagnostic.RunManifestCommand(args, JsonStore.AllowedWorkspaceRoot, Console.Out) is int manifestExitCode)
    return manifestExitCode;
if (await BlenderGcuDiagnostic.RunHistoryCommandAsync(args, JsonStore.AllowedWorkspaceRoot, Console.Out) is int historyExitCode)
    return historyExitCode;
if (await BlenderGcuDiagnostic.RunCommandAsync(args) is int gcuExitCode)
    return gcuExitCode;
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
