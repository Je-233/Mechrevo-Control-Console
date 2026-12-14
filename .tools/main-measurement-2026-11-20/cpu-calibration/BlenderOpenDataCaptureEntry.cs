using System.Globalization;
using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal static class BlenderOpenDataCaptureEntry
{
    private const string CaptureFlag = "--capture-blender-cpu-reference";
    internal const string TelemetryCheckFlag = "--capture-blender-cpu-telemetry-check";
    private const string ProfileFlag = "--confirmed-profile";
    private const string CalibrationRelativePath = ".tools/main-measurement-2026-11-20/cpu-calibration";

    internal static int Run(string[] args, string calibrationDirectory)
    {
        if (args.Contains(TelemetryCheckFlag, StringComparer.Ordinal))
        {
            if (args is not [TelemetryCheckFlag, "--run-id", var id, ProfileFlag, "办公"]
                || !Guid.TryParseExact(id, "D", out Guid runId) || runId == Guid.Empty)
                return InvalidArguments();
            return RunValidated(calibrationDirectory, "办公",
                (trace, _, resultDirectory, token) => trace.TelemetryCheckRunId.HasValue
                    ? CollectCoreAsync(trace, calibrationDirectory, resultDirectory, "办公", token,
                        BlenderCaptureMode.SingleSuiteTelemetryCheck)
                    : CollectAsync(trace, calibrationDirectory, resultDirectory, "办公", token),
                Guid.NewGuid, BlenderPaths.IsLink, telemetryCheckRunId: runId);
        }

        return Run(args, calibrationDirectory,
            (trace, _, resultDirectory, token) => trace.TelemetryCheckRunId.HasValue
                ? CollectSingleSuiteDiagnosticAsync(trace, calibrationDirectory, resultDirectory, trace.ConfirmedProfile!, token)
                : CollectAsync(trace, calibrationDirectory, resultDirectory, trace.ConfirmedProfile!, token),
            Guid.NewGuid, BlenderPaths.IsLink);
    }

    internal static int Run(string[] args, string calibrationDirectory,
        Func<BlenderOpenDataCaptureTrace, string, string, CancellationToken, Task> capture,
        Func<Guid> createRunId, Func<string, bool> isReparsePoint)
    {
        if (args.Contains(TelemetryCheckFlag, StringComparer.Ordinal))
        {
            if (args is not [TelemetryCheckFlag, "--run-id", var id, ProfileFlag, "办公"]
                || !Guid.TryParseExact(id, "D", out Guid runId) || runId == Guid.Empty)
                return InvalidArguments();
            ArgumentNullException.ThrowIfNull(capture);
            ArgumentNullException.ThrowIfNull(isReparsePoint);
            return RunValidated(calibrationDirectory, "办公", capture, createRunId, isReparsePoint,
                telemetryCheckRunId: runId);
        }
        if (args.Contains(BlenderCpuStage.CaptureFlag, StringComparer.Ordinal))
        {
            if (!BlenderCpuStage.TryParse(args, out var context)) return InvalidArguments();
            return RunValidated(calibrationDirectory, context!.ProfileLabel, capture, createRunId, isReparsePoint, context);
        }
        if (!TryGetProfile(args, out string profile)) return InvalidArguments();
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(createRunId);
        ArgumentNullException.ThrowIfNull(isReparsePoint);
        return RunValidated(calibrationDirectory, profile, capture, createRunId, isReparsePoint);
    }

    internal static string ResultDirectoryName(Guid id) => $"blender-cpu-reference-{id:N}";

    internal static int RunGcuFullDiagnostic(Guid runId, Guid captureId, GcuDiagnosticSource source, GcuFullCpuKind kind,
        Action<BlenderOpenDataCaptureTrace,string?>? completed, CancellationToken stop)
    {
        string calibration = Path.Combine(JsonStore.AllowedWorkspaceRoot, CalibrationRelativePath);
        return RunGcuFullDiagnostic(runId, captureId, source, kind, completed, stop, calibration,
            (trace, _, path, token, mode) => CollectCoreAsync(trace, calibration, path, trace.ConfirmedProfile!, token, mode));
    }

    internal static int RunGcuFullDiagnostic(Guid runId, Guid captureId, GcuDiagnosticSource source, GcuFullCpuKind kind,
        Action<BlenderOpenDataCaptureTrace,string?>? completed, CancellationToken stop, string calibrationDirectory,
        Func<BlenderOpenDataCaptureTrace, string, string, CancellationToken, BlenderCaptureMode, Task> capture)
    {
        var identity = GcuFullCpuContract.ForPower(kind switch
        { GcuFullCpuKind.Gaming60 => 60, GcuFullCpuKind.Gaming75 => 75, _ => throw new ArgumentOutOfRangeException(nameof(kind)) });
        var stage = new BlenderCpuStageContext(runId, OperatingMode.Gaming, identity.Power, BlenderCpuStagePhase.Scan, 1)
            { DiagnosticSource = source, ScoreClock = true, FullIdentity = identity };
        return RunValidated(calibrationDirectory, stage.ProfileLabel,
            (trace, root, path, token) => capture(trace, root, path, token, BlenderCaptureMode.GcuFull),
            () => captureId, BlenderPaths.IsLink, stage, externalStop: stop, completed: completed, mode: BlenderCaptureMode.GcuFull);
    }

    internal static int RunGcuMonsterProbe(Guid runId, Guid captureId, GcuDiagnosticSource source,
        Action<BlenderOpenDataCaptureTrace,string?> completed, CancellationToken stop, GcuMonsterProbeKind kind = GcuMonsterProbeKind.Gaming75)
    {
        string calibration = Path.Combine(JsonStore.AllowedWorkspaceRoot, CalibrationRelativePath);
        return RunGcuMonsterProbe(runId, captureId, source, completed, stop, calibration,
            (trace, _, path, token, mode) => CollectCoreAsync(trace, calibration, path, trace.ConfirmedProfile!, token, mode), kind);
    }

    internal static int RunGcuMonsterProbe(Guid runId, Guid captureId, GcuDiagnosticSource source,
        Action<BlenderOpenDataCaptureTrace,string?> completed, CancellationToken stop, string calibrationDirectory,
        Func<BlenderOpenDataCaptureTrace, string, string, CancellationToken, BlenderCaptureMode, Task> capture,
        GcuMonsterProbeKind kind = GcuMonsterProbeKind.Gaming75)
    {
        var identity = GcuMonsterProbeManifest.Identity(kind);
        var mode = kind == GcuMonsterProbeKind.Gaming60 ? BlenderCaptureMode.Gaming60MonsterProbe : BlenderCaptureMode.Gaming75MonsterProbe;
        var stage = new BlenderCpuStageContext(runId, OperatingMode.Gaming, identity.Power, BlenderCpuStagePhase.Diagnostic, 1)
            { DiagnosticSource = source, ScoreClock = true };
        return RunValidated(calibrationDirectory, stage.ProfileLabel,
            (trace, root, path, token) => capture(trace, root, path, token, mode),
            () => captureId, BlenderPaths.IsLink, stage, externalStop: stop, completed: completed,
            mode: mode);
    }

    internal static int RunGcuGaming75Diagnostic(Guid runId, Guid captureId, GcuDiagnosticSource source,
        Action<BlenderOpenDataCaptureTrace,string?> completed, CancellationToken stop)
    {
        string calibration = Path.Combine(JsonStore.AllowedWorkspaceRoot, CalibrationRelativePath);
        return RunGcuGaming75Diagnostic(runId, captureId, source, completed, stop, calibration,
            (trace, _, path, token, mode) => CollectCoreAsync(trace, calibration, path, trace.ConfirmedProfile!, token, mode));
    }

    internal static int RunGcuGaming75Diagnostic(Guid runId, Guid captureId, GcuDiagnosticSource source,
        Action<BlenderOpenDataCaptureTrace,string?> completed, CancellationToken stop, string calibrationDirectory,
        Func<BlenderOpenDataCaptureTrace, string, string, CancellationToken, BlenderCaptureMode, Task> capture)
    {
        var stage = new BlenderCpuStageContext(runId, OperatingMode.Gaming, 75, BlenderCpuStagePhase.Scan, 1)
            { DiagnosticSource = source, ScoreClock = true };
        return RunValidated(calibrationDirectory, stage.ProfileLabel,
            (trace, root, path, token) => capture(trace, root, path, token, BlenderCaptureMode.Gaming75),
            () => captureId, BlenderPaths.IsLink, stage, externalStop: stop, completed: completed,
            mode: BlenderCaptureMode.Gaming75);
    }

    internal static int RunGaming75(Guid runId, Guid captureId, GamePl1SettingsEvidence settings,
        Action<BlenderOpenDataCaptureTrace,string?> completed, CancellationToken stop)
    {
        string calibration = Path.Combine(JsonStore.AllowedWorkspaceRoot, CalibrationRelativePath);
        return RunGaming75(runId, captureId, settings, completed, stop, calibration,
            (trace, _, path, token) => CollectCoreAsync(trace, calibration, path, trace.ConfirmedProfile!, token,
                BlenderCaptureMode.Gaming75), BlenderPaths.IsLink);
    }

    internal static int RunGaming75(Guid runId, Guid captureId, GamePl1SettingsEvidence settings,
        Action<BlenderOpenDataCaptureTrace,string?> completed, CancellationToken stop, string calibrationDirectory,
        Func<BlenderOpenDataCaptureTrace, string, string, CancellationToken, Task> capture,
        Func<string, bool> isReparsePoint)
    {
        var stage = new BlenderCpuStageContext(runId, OperatingMode.Gaming, 75, BlenderCpuStagePhase.Scan, 1)
            { SettingsEvidence = settings, ScoreClock = true };
        return RunValidated(calibrationDirectory, stage.ProfileLabel, capture,
            () => captureId, isReparsePoint, stage, externalStop: stop, completed: completed,
            mode: BlenderCaptureMode.Gaming75);
    }

    private static bool TryGetProfile(string[] args, out string profile)
    {
        profile = "";
        if (args is not { Length: 3 } || args[0] != CaptureFlag || args[1] != ProfileFlag
            || string.IsNullOrWhiteSpace(args[2]) || args[2] is CaptureFlag or ProfileFlag)
            return false;
        profile = args[2];
        return true;
    }

    private static int InvalidArguments()
    {
        Console.Error.WriteLine("Usage: CpuCalibration --capture-blender-cpu-reference --confirmed-profile <operator-label>");
        Console.Error.WriteLine("   or: CpuCalibration --capture-blender-cpu-stage --run-id <guid> --mode <Office|Gaming|Turbo> --cpu-power-w <W> --stage <scan|candidate-retest|combined-validation> --measurement-index <positive-int> [--score-clock]");
        Console.Error.WriteLine("   or: CpuCalibration --capture-blender-cpu-telemetry-check --run-id <guid> --confirmed-profile 办公");
        return 2;
    }

    private static int RunValidated(string calibrationDirectory, string profile,
        Func<BlenderOpenDataCaptureTrace, string, string, CancellationToken, Task> capture,
        Func<Guid> createRunId, Func<string, bool> isReparsePoint, BlenderCpuStageContext? stageContext = null,
        Guid? telemetryCheckRunId = null, CancellationToken? externalStop = null,
        Action<BlenderOpenDataCaptureTrace,string?>? completed = null, BlenderCaptureMode mode = BlenderCaptureMode.Reference)
    {
        string? resultDirectory = null;
        bool createdRunDirectory = false;
        var trace = new BlenderOpenDataCaptureTrace
        {
            Cleanup = new(),
            ConfirmedProfile = profile, StageContext = stageContext, TelemetryCheckRunId = telemetryCheckRunId,
            ThermalPolicy = mode is BlenderCaptureMode.Gaming75 or BlenderCaptureMode.GcuFull or BlenderCaptureMode.Gaming75MonsterProbe or BlenderCaptureMode.Gaming60MonsterProbe
                ? BlenderOpenDataCapture.Gaming75ThermalPolicy : BlenderOpenDataCapture.LegacyThermalPolicy,
            MonsterProbe = mode is BlenderCaptureMode.Gaming75MonsterProbe or BlenderCaptureMode.Gaming60MonsterProbe
                ? new() { Kind = mode == BlenderCaptureMode.Gaming60MonsterProbe ? GcuMonsterProbeManifest.Kind60 : GcuMonsterProbeManifest.Kind } : null
        };
        var time = TimeProvider.System;
        DateTimeOffset startedUtc = time.GetUtcNow();
        long startedTimestamp = time.GetTimestamp();
        long timestampFrequency = time.TimestampFrequency;

        try
        {
            string workspaceRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(@"..\..\..", calibrationDirectory));
            if (!Within(workspaceRoot, JsonStore.AllowedWorkspaceRoot))
                throw new IOException("Calibration workspace is outside the permitted project directory.");
            string calibration = BlenderPaths.Check(workspaceRoot, calibrationDirectory, isReparsePoint);
            if (!calibration.Equals(Path.GetFullPath(CalibrationRelativePath, workspaceRoot), StringComparison.OrdinalIgnoreCase))
                throw new IOException("CalibrationDirectory does not identify the expected workspace calibration directory.");
            if (!Directory.Exists(calibration))
                throw new DirectoryNotFoundException("Calibration directory does not exist.");

            string cacheRoot = BlenderPaths.CacheDirectory(workspaceRoot);
            string resultsRoot = Path.GetFullPath(Path.Combine(cacheRoot, "results"));
            if (!Within(resultsRoot, cacheRoot))
                throw new IOException("Results directory escapes the Blender cache.");
            RejectReparseChain(resultsRoot, isReparsePoint);
            Directory.CreateDirectory(resultsRoot);
            RejectReparseChain(resultsRoot, isReparsePoint);

            Guid id = telemetryCheckRunId ?? createRunId();
            if (id == Guid.Empty) throw new IOException("A non-empty result identifier is required.");
            if (stageContext is not null || telemetryCheckRunId.HasValue) trace.CaptureId = id;
            resultDirectory = Path.GetFullPath(Path.Combine(resultsRoot,
                telemetryCheckRunId.HasValue ? $"blender-cpu-telemetry-{id:N}"
                : stageContext is null ? ResultDirectoryName(id) : $"blender-cpu-stage-{id:N}"));
            if (!Within(resultDirectory, resultsRoot))
                throw new IOException("Result directory escapes the Blender Open Data results directory.");
            RejectReparseChain(resultDirectory, isReparsePoint);
            if (ExistsAny(resultDirectory)) throw new IOException("The result directory already exists; existing evidence will not be replaced.");
            Directory.CreateDirectory(resultDirectory);
            createdRunDirectory = true;
            RejectReparseChain(resultDirectory, isReparsePoint);

            trace.StartedUtc = startedUtc;
            trace.TimestampFrequency = timestampFrequency;
            using var cancellation = externalStop.HasValue ? CancellationTokenSource.CreateLinkedTokenSource(externalStop.Value) : new CancellationTokenSource();
            if (telemetryCheckRunId.HasValue) cancellation.CancelAfter(TimeSpan.FromSeconds(360));
            ConsoleCancelEventHandler stop = (_, eventArgs) =>
            {
                eventArgs.Cancel = true;
                cancellation.Cancel();
            };
            if (!externalStop.HasValue) Console.CancelKeyPress += stop;
            try
            {
                capture(trace, workspaceRoot, resultDirectory, cancellation.Token).GetAwaiter().GetResult();
                if (mode is (BlenderCaptureMode.Gaming75 or BlenderCaptureMode.GcuFull) && trace.Status == "capture_completed" && !cancellation.IsCancellationRequested)
                    BlenderOpenDataCapture.CheckGaming75ScoreTimings(trace);
            }
            catch (Exception error)
            {
                trace.Status = "capture_incomplete";
                trace.Summary = null;
                trace.Cancelled = error is OperationCanceledException && cancellation.IsCancellationRequested;
                trace.Errors.Add(error.ToString());
            }
            finally
            {
                trace.Cleanup.CaptureReturned = true;
                if (!externalStop.HasValue) Console.CancelKeyPress -= stop;
                trace.EndedUtc = time.GetUtcNow();
                if (trace.Status != "capture_completed") trace.Summary = null;
                if (cancellation.IsCancellationRequested) trace.Cancelled = true;
            }

            var bounds = new BlenderOpenDataCaptureBounds(startedUtc, trace.EndedUtc,
                startedTimestamp, time.GetTimestamp(), timestampFrequency);
            bool complete = WriteEvidence(trace, resultDirectory, bounds, isReparsePoint);
            foreach (string error in trace.Errors) Console.Error.WriteLine(error);
            Console.WriteLine(Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.ManifestFileName));
            Console.WriteLine(Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.LogFileName));
            return complete ? 0 : 1;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or System.Security.SecurityException)
        {
            trace.Status = "capture_incomplete";
            trace.Summary = null;
            trace.EndedUtc = time.GetUtcNow();
            trace.Errors.Add(error.ToString());
            Console.Error.WriteLine($"Blender Open Data capture entry failed: {error}");
            trace.Cleanup.CaptureReturned = true;

            if (createdRunDirectory && resultDirectory is not null && Directory.Exists(resultDirectory))
            {
                var bounds = new BlenderOpenDataCaptureBounds(startedUtc, trace.EndedUtc,
                    startedTimestamp, time.GetTimestamp(), timestampFrequency);
                _ = WriteEvidence(trace, resultDirectory, bounds, isReparsePoint);
            }
            return 1;
        }
        finally
        {
            var manifest = resultDirectory is null ? null : Path.Combine(resultDirectory,BlenderOpenDataCaptureLog.ManifestFileName);
            completed?.Invoke(trace,manifest is not null && File.Exists(manifest) ? manifest : null);
        }
    }

    private static bool WriteEvidence(BlenderOpenDataCaptureTrace trace, string resultDirectory,
        BlenderOpenDataCaptureBounds bounds, Func<string, bool> isReparsePoint)
    {
        try
        {
            RejectReparseChain(resultDirectory, isReparsePoint);
            return BlenderOpenDataCaptureLog.Write(trace, resultDirectory, bounds);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or System.Security.SecurityException or System.Text.Json.JsonException)
        {
            trace.Status = "capture_incomplete";
            trace.Summary = null;
            string failure = $"evidence_write_failed: {error}";
            if (!trace.Errors.Contains(failure, StringComparer.Ordinal)) trace.Errors.Add(failure);
            Console.Error.WriteLine(failure);
            return false;
        }
    }

    private static Task CollectAsync(BlenderOpenDataCaptureTrace trace, string calibrationDirectory,
        string resultDirectory, string profile, CancellationToken token)
        => CollectCoreAsync(trace, calibrationDirectory, resultDirectory, profile, token, BlenderCaptureMode.Reference);

    private static Task CollectSingleSuiteDiagnosticAsync(BlenderOpenDataCaptureTrace trace, string calibrationDirectory,
        string resultDirectory, string profile, CancellationToken token)
        => CollectCoreAsync(trace, calibrationDirectory, resultDirectory, profile, token, BlenderCaptureMode.SingleSuiteDiagnostic);

    private static Task CollectMonsterRepeatDiagnosticAsync(BlenderOpenDataCaptureTrace trace, string calibrationDirectory,
        string resultDirectory, string profile, CancellationToken token)
        => CollectCoreAsync(trace, calibrationDirectory, resultDirectory, profile, token, BlenderCaptureMode.MonsterRepeatDiagnostic);

    private static async Task CollectCoreAsync(BlenderOpenDataCaptureTrace trace, string calibrationDirectory,
        string resultDirectory, string profile, CancellationToken token, BlenderCaptureMode mode)
    {
        token.ThrowIfCancellationRequested();
        string workspaceRoot = Path.GetFullPath(Path.Combine(calibrationDirectory, "..", "..", ".."));
        bool scoreClock = trace.StageContext?.ScoreClock == true;
        var renderAssets = trace.StageContext is not null || trace.TelemetryCheckRunId.HasValue
            ? BlenderRenderAssets.Load(workspaceRoot, scoreClock) : null;
        trace.Host = NativeHost.Read();
        if (trace.Host.Rejection is { } rejection) throw new InvalidOperationException(rejection);

        string temperatureDirectory = Path.GetFullPath(Path.Combine(calibrationDirectory, "..", "cpu-temperature"));
        byte[] module = NativePawnIo.ReadVerifiedModule(temperatureDirectory);
        trace.Cleanup!.NativeLibraryLoadAttempted = true;
        var api = NativePawnIo.LoadVerified(temperatureDirectory);
        try
        {
            var time = TimeProvider.System;
            var temperatureReader = new DtsReader(api, module, time);
            var renderCapture = renderAssets is null ? null : new BlenderRenderCapture(renderAssets,
                new BlenderRawCounterReader(api, module, new WindowsCpuCapabilityPlatform(), time), time);
            await BlenderOpenDataCapture.ExecuteAsync(trace, temperatureReader, time, CpuCalibrationEntry.OnAc,
                EmiCpuPowerReader.Open, new BlenderOpenDataProcess(), new BlenderOpenDataRuntime(scoreClock), profile,
                resultDirectory, token, mode, renderCapture).ConfigureAwait(false);
        }
        finally
        {
            api.Dispose();
            trace.Cleanup.NativeLibraryReleased = true;
        }
    }

    private static void RejectReparseChain(string path, Func<string, bool> isReparsePoint)
    {
        for (string? current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
            if (isReparsePoint(current)) throw new IOException($"Reparse path is not allowed: {current}");
    }

    private static bool ExistsAny(string path)
    {
        try
        {
            _ = File.GetAttributes(path);
            return true;
        }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }

    private static bool Within(string path, string root)
    {
        string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        string parent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        return full.Equals(parent, StringComparison.OrdinalIgnoreCase)
            || full.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
