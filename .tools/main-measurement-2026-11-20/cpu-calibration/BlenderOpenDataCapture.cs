using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.CpuCalibration;

internal sealed record BlenderAcCheck(bool OnAc, long Timestamp, DateTimeOffset Utc, string? Error = null);

internal sealed record BlenderPreparationAttempt(
    string Stage,
    IReadOnlyList<string> Arguments,
    string StandardOutputPath,
    string StandardErrorPath,
    DateTimeOffset StartedUtc,
    DateTimeOffset EndedUtc,
    long StartedTimestamp,
    long EndedTimestamp,
    int? ExitCode,
    int? ActiveProcessCount,
    string? Error)
{
    public BlenderProcessCleanup? Cleanup { get; init; }
}

internal sealed class BlenderProcessCleanup
{
    public bool StartAttempted { get; set; }
    public bool StartReturned { get; set; }
    public bool CompletionObserved { get; set; }
    public bool TerminationAttempted { get; set; }
    public bool TerminationSucceeded { get; set; }
    public bool SessionDisposed { get; set; }
}

internal sealed class BlenderCaptureCleanup
{
    public bool CaptureReturned { get; set; }
    public bool NativeLibraryLoadAttempted { get; set; }
    public bool NativeLibraryReleased { get; set; }
    public bool TemperatureOpenAttempted { get; set; }
    public bool EmiOpenAttempted { get; set; }
    public bool EmiClosed { get; set; }
    public bool CountersOpenAttempted { get; set; }
}

internal sealed record BlenderScoreRange(double MeanSamplesPerMinute, double MinimumSamplesPerMinute,
    double MaximumSamplesPerMinute, double RangeSamplesPerMinute);

internal sealed record BlenderOpenDataCaptureSummary(
    IReadOnlyDictionary<string, BlenderScoreRange> SceneScores,
    BlenderScoreRange SuiteTotals);

internal sealed class BlenderSafetyCheckTiming
{
    public long? WaitStartedTimestamp { get; set; }
    public long? WaitReturnedTimestamp { get; set; }
    public int? WaitRequestMilliseconds { get; set; }
    public long? WaitCallStartedTimestamp { get; set; }
    public long? WaitCallReturnedTimestamp { get; set; }
    public bool? WaitSignaled { get; set; }
    public string? WaitCallError { get; set; }
    public long? DecisionTimestamp { get; set; }
    public int? TemperatureCheckIndex { get; set; }
}

internal sealed class BlenderOpenDataSuiteTrace
{
    public BlenderProcessCleanup? Cleanup { get; set; }
    public bool? WorkerJoined { get; set; }
    public bool RenderPipeStartAttempted { get; set; }
    public bool RenderPipeClosed { get; set; }
    public string? RenderPipeName { get; set; }
    public string Phase { get; set; } = "warmup";
    public uint? SafetyWorkerOsThreadId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BlenderSafetyPriority? SafetyPriority { get; set; }
    public int Index { get; set; }
    public string Status { get; set; } = "incomplete";
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset EndedUtc { get; set; }
    public long StartedTimestamp { get; set; }
    public long EndedTimestamp { get; set; }
    public long TimestampFrequency { get; set; }
    public string ConfirmedProfile { get; set; } = "";
    public string LauncherPath { get; set; } = "";
    public string LauncherVersion { get; set; } = "";
    public string LauncherSha256 { get; set; } = "";
    public string? BlenderExecutablePath { get; set; }
    public string? BlenderSha256 { get; set; }
    public List<BlenderAcCheck> AcChecks { get; } = [];
    public List<DtsReadResult> TemperatureChecks { get; } = [];
    public BlenderThermalStop? ThermalStop { get; set; }
    public List<BlenderSafetyCheckTiming> SafetyCheckTimings { get; } = [];
    public double? MeanTemperatureCelsius
    {
        get
        {
            int[] readings = TemperatureChecks.Where(reading => reading.Ok && reading.TemperatureCelsius.HasValue)
                .Select(reading => reading.TemperatureCelsius!.Value).ToArray();
            return readings.Length == 0 ? null : readings.Average();
        }
    }
    public int? MaximumTemperatureCelsius
    {
        get
        {
            int[] readings = TemperatureChecks.Where(reading => reading.Ok && reading.TemperatureCelsius.HasValue)
                .Select(reading => reading.TemperatureCelsius!.Value).ToArray();
            return readings.Length == 0 ? null : readings.Max();
        }
    }
    public EmiCpuEnergyReading? EmiStart { get; set; }
    public EmiCpuEnergyReading? EmiEnd { get; set; }
    public double? AveragePackagePowerW { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CpuFullEnergyTrace? FullEnergy { get; set; }
    public string? EmiStartError { get; set; }
    public string? EmiEndError { get; set; }
    public string StandardOutputPath { get; set; } = "";
    public string StandardErrorPath { get; set; } = "";
    public int? ExitCode { get; set; }
    public int? ActiveProcessCount { get; set; }
    public List<BlenderSceneResult> Scenes { get; } = [];
    internal void RecordScores(IReadOnlyList<BlenderSceneResult> scores, double total, IReadOnlyDictionary<string,string>? sceneLabels)
    {
        if (sceneLabels is not null)
            foreach (var scene in scores)
                if (!sceneLabels.TryGetValue(scene.SceneChecksum, out string? name) || name != scene.Scene)
                    throw new InvalidDataException($"场景成绩标签与官方资源不符：{scene.SceneChecksum} 对应 {name ?? "未知场景"}，成绩标成 {scene.Scene}。");
        Scenes.AddRange(scores);
        TotalSamplesPerMinute = total;
    }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<BlenderRenderWindow>? RenderWindows { get; set; }
    public double? TotalSamplesPerMinute { get; set; }
    public string? Error { get; set; }
}

internal sealed class BlenderOpenDataCaptureTrace
{
    public BlenderCaptureCleanup? Cleanup { get; set; }
    public Guid? CaptureId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BlenderCpuStageContext? StageContext { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? TelemetryCheckRunId { get; init; }
    public string Status { get; set; } = "capture_incomplete";
    public int ProcessId { get; set; } = Environment.ProcessId;
    public string RuntimeVersion { get; set; } = Environment.Version.ToString();
    public string TimestampSource { get; set; } = "";
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset EndedUtc { get; set; }
    public HostIdentity? Host { get; set; }
    public string? ConfirmedProfile { get; set; }
    public BlenderThermalPolicy? ThermalPolicy { get; set; }
    public bool Cancelled { get; set; }
    public long TimestampFrequency { get; set; }
    public DtsOpenResult? TemperatureOpen { get; set; }
    public DtsCloseResult? TemperatureClose { get; set; }
    public List<BlenderAcCheck> PreflightAcChecks { get; } = [];
    public ControlStatus? EmiOpenStatus { get; set; }
    public string? EmiCloseError { get; set; }
    public BlenderRuntime? Launcher { get; set; }
    public BlenderArtifactIdentity? Blender { get; set; }
    public BlenderScriptIdentity? BenchmarkScript { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BlenderRenderCaptureTrace? RenderTelemetry { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BlenderMonsterProbeTrace? MonsterProbe { get; set; }
    public IReadOnlyList<BlenderSceneIdentity>? BenchmarkScenes { get; set; }
    public List<BlenderPreparationAttempt> Preparation { get; } = [];
    public List<BlenderOpenDataSuiteTrace> Suites { get; } = [];
    public BlenderOpenDataCaptureSummary? Summary { get; set; }
    public List<string> Errors { get; } = [];
}

internal enum BlenderCaptureMode { Reference, SingleSuiteDiagnostic, SingleSuiteTelemetryCheck, MonsterRepeatDiagnostic, Gaming75, Gaming75MonsterProbe, Gaming60MonsterProbe, GcuFull }

internal static class BlenderOpenDataCapture
{
    private const string BlenderVersion = "5.2.0";
    private const int WarmupSuites = 4;
    private const int ScoringSuites = 3;
    private const int TemperatureTargetCelsius = 100;
    internal static readonly BlenderThermalPolicy LegacyThermalPolicy =
        new("legacy-instant-v1", 80, 85, null, null, "per-suite-observed");
    internal static readonly BlenderThermalPolicy Gaming75ThermalPolicy =
        new("gaming75-sustained-v1", 80, 95, 90, 10000, "per-suite-observed");
    private static readonly TimeSpan MaximumTemperatureSampleAge = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan MaximumTemperatureCheckInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan TemperatureCheckInterval = TimeSpan.FromMilliseconds(50);
    private static readonly string[] Scenes = ["monster", "junkshop", "classroom"];
    private static readonly string[] MonsterScenes = ["monster"];

    public static Task ExecuteAsync(BlenderOpenDataCaptureTrace trace, DtsReader temperatureReader,
        TimeProvider time, Func<bool> onAc, Func<HardwareResult<EmiCpuPowerReader>> openPower,
        IBlenderBenchmarkProcess process, IBlenderOpenDataRuntime runtime, string confirmedProfile,
        string resultDirectory, CancellationToken token, bool singleSuiteDiagnostic = false)
        => ExecuteAsync(trace, temperatureReader, time, onAc, openPower, process, runtime, confirmedProfile,
            resultDirectory, token, singleSuiteDiagnostic ? BlenderCaptureMode.SingleSuiteDiagnostic : BlenderCaptureMode.Reference);

    internal static Task ExecuteAsync(BlenderOpenDataCaptureTrace trace, DtsReader temperatureReader,
        TimeProvider time, Func<bool> onAc, Func<HardwareResult<EmiCpuPowerReader>> openPower,
        IBlenderBenchmarkProcess process, IBlenderOpenDataRuntime runtime, string confirmedProfile,
        string resultDirectory, CancellationToken token, BlenderCaptureMode mode, BlenderRenderCapture? renderCapture = null)
    {
        trace.ThermalPolicy = mode is BlenderCaptureMode.Gaming75 or BlenderCaptureMode.GcuFull or BlenderCaptureMode.Gaming75MonsterProbe or BlenderCaptureMode.Gaming60MonsterProbe ? Gaming75ThermalPolicy : LegacyThermalPolicy;
        if (mode is BlenderCaptureMode.Gaming75MonsterProbe or BlenderCaptureMode.Gaming60MonsterProbe)
            trace.MonsterProbe ??= new() { Kind = mode == BlenderCaptureMode.Gaming60MonsterProbe ? GcuMonsterProbeManifest.Kind60 : GcuMonsterProbeManifest.Kind };
        trace.StartedUtc = time.GetUtcNow();
        trace.TimestampFrequency = time.TimestampFrequency;
        trace.TimestampSource = ReferenceEquals(time, TimeProvider.System)
            ? "TimeProvider.System (Stopwatch)" : time.GetType().FullName ?? time.GetType().Name;
        trace.ConfirmedProfile = confirmedProfile;
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var metadata = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Where(item => item.Key == "CalibrationDirectory").ToArray();
            if (metadata.Length != 1 || string.IsNullOrWhiteSpace(metadata[0].Value))
                throw new InvalidOperationException("CalibrationDirectory assembly metadata is missing or ambiguous.");
            string metadataDirectory = metadata[0].Value
                ?? throw new InvalidOperationException("CalibrationDirectory assembly metadata has no value.");
            string calibrationDirectory = BlenderPaths.Check(JsonStore.AllowedWorkspaceRoot, metadataDirectory, BlenderPaths.IsLink);
            string workspaceRoot = Path.GetFullPath(Path.Combine(calibrationDirectory, "..", "..", ".."));
            string expectedCalibrationDirectory = Path.GetFullPath(Path.Combine(workspaceRoot,
                ".tools", "main-measurement-2026-11-20", "cpu-calibration"));
            if (!calibrationDirectory.Equals(expectedCalibrationDirectory, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("CalibrationDirectory metadata does not identify the expected calibration project.");
            return ExecuteAsync(trace, temperatureReader, time, onAc, openPower, process, runtime,
                confirmedProfile, workspaceRoot, resultDirectory, token, mode, renderCapture: renderCapture);
        }
        catch (Exception error)
        {
            trace.Status = "capture_incomplete";
            trace.Errors.Add(error.ToString());
            trace.EndedUtc = time.GetUtcNow();
            return Task.CompletedTask;
        }
    }

    // Explicit workspace roots are only exposed to the linked offline test assembly.
    internal static Task ExecuteAsync(BlenderOpenDataCaptureTrace trace, DtsReader temperatureReader,
        TimeProvider time, Func<bool> onAc, Func<HardwareResult<EmiCpuPowerReader>> openPower,
        IBlenderBenchmarkProcess process, IBlenderOpenDataRuntime runtime, string confirmedProfile,
        string workspaceRoot, string resultDirectory, CancellationToken token,
        Func<string, bool>? isReparsePoint = null, Func<int, CancellationToken, bool>? wait = null,
        Func<uint>? getOsThreadId = null, bool singleSuiteDiagnostic = false)
        => ExecuteAsync(trace, temperatureReader, time, onAc, openPower, process, runtime, confirmedProfile,
            workspaceRoot, resultDirectory, token,
            singleSuiteDiagnostic ? BlenderCaptureMode.SingleSuiteDiagnostic : BlenderCaptureMode.Reference,
            isReparsePoint, wait, getOsThreadId);

    internal static async Task ExecuteAsync(BlenderOpenDataCaptureTrace trace, DtsReader temperatureReader,
        TimeProvider time, Func<bool> onAc, Func<HardwareResult<EmiCpuPowerReader>> openPower,
        IBlenderBenchmarkProcess process, IBlenderOpenDataRuntime runtime, string confirmedProfile,
        string workspaceRoot, string resultDirectory, CancellationToken token, BlenderCaptureMode mode,
        Func<string, bool>? isReparsePoint = null, Func<int, CancellationToken, bool>? wait = null,
        Func<uint>? getOsThreadId = null, BlenderRenderCapture? renderCapture = null)
    {
        ArgumentNullException.ThrowIfNull(trace);
        trace.Cleanup ??= new();
        trace.ThermalPolicy = mode is BlenderCaptureMode.Gaming75 or BlenderCaptureMode.GcuFull or BlenderCaptureMode.Gaming75MonsterProbe or BlenderCaptureMode.Gaming60MonsterProbe ? Gaming75ThermalPolicy : LegacyThermalPolicy;
        trace.StartedUtc = time.GetUtcNow();
        trace.TimestampFrequency = time.TimestampFrequency;
        trace.TimestampSource = ReferenceEquals(time, TimeProvider.System)
            ? "TimeProvider.System (Stopwatch)" : time.GetType().FullName ?? time.GetType().Name;
        trace.ConfirmedProfile = confirmedProfile;
        var isLink = isReparsePoint ?? BlenderPaths.IsLink;
        wait ??= static (milliseconds, cancellation) => cancellation.WaitHandle.WaitOne(milliseconds);
        getOsThreadId ??= GetCurrentThreadId;
        EmiCpuPowerReader? power = null;
        BlenderMonsterProbe? probe = null;
        trace.RenderTelemetry = renderCapture?.Trace;
        bool diagnosticCompleted = false;
        bool singleSuiteDiagnostic = mode == BlenderCaptureMode.SingleSuiteDiagnostic;
        bool telemetryCheck = mode == BlenderCaptureMode.SingleSuiteTelemetryCheck;
        bool monsterRepeatDiagnostic = mode == BlenderCaptureMode.MonsterRepeatDiagnostic;
        bool monsterProbe = mode is BlenderCaptureMode.Gaming75MonsterProbe or BlenderCaptureMode.Gaming60MonsterProbe;
        if (monsterProbe) trace.MonsterProbe ??= new() { Kind = mode == BlenderCaptureMode.Gaming60MonsterProbe ? GcuMonsterProbeManifest.Kind60 : GcuMonsterProbeManifest.Kind };
        bool oneSuite = singleSuiteDiagnostic || telemetryCheck || monsterProbe;
        bool diagnostic = oneSuite || monsterRepeatDiagnostic;
        string[] scenes = monsterRepeatDiagnostic || monsterProbe ? MonsterScenes : Scenes;
        int warmupSuites = monsterRepeatDiagnostic ? 1 : WarmupSuites;
        try
        {
            token.ThrowIfCancellationRequested();
            string root = ValidateWorkspaceRoot(workspaceRoot, isLink);
            string cacheRoot = BlenderPaths.Check(root,
                BlenderPaths.CacheDirectory(root),
                isLink);
            string local = BlenderPaths.EnvironmentDirectory(cacheRoot, "LOCALAPPDATA", isLink);
            _ = BlenderPaths.Check(local, Path.Combine(local, "blender-benchmark-launcher", "blender-versions"), isLink);
            _ = BlenderPaths.Check(root, runtime.ScoreClock ? BlenderPaths.ScoreBlenderExecutable(cacheRoot) : BlenderPaths.ShortBlenderExecutable(cacheRoot), isLink);
            string resultsRoot = BlenderPaths.Check(root, Path.Combine(cacheRoot, "results"), isLink);
            string results = BlenderPaths.Check(root, resultDirectory, isLink);
            if (!Within(results, resultsRoot)) throw new IOException("Result directory must remain under the Blender Open Data results directory.");
            if (string.IsNullOrWhiteSpace(confirmedProfile)) throw new ArgumentException("A confirmed performance profile label is required.", nameof(confirmedProfile));
            Directory.CreateDirectory(results);
            _ = BlenderPaths.Check(root, results, isLink);

            AddPreflightAc(trace, time, onAc);
            if (!trace.PreflightAcChecks[^1].OnAc) throw new InvalidOperationException("需要交流供电，未开始 Blender CPU 参考基准。");

            using var client = new HttpClient();
            token.ThrowIfCancellationRequested();
            trace.Launcher = await runtime.EnsureLauncherAsync(root, client, token).ConfigureAwait(false);
            ValidateLauncher(root, cacheRoot, trace.Launcher);

            if (!await RunPreparationAsync(trace, process, cacheRoot, results, "blender_download",
                    ["blender", "download", BlenderVersion], token, time).ConfigureAwait(false))
                return;
            if (!await RunPreparationAsync(trace, process, cacheRoot, results, "scenes_download",
                    ["scenes", "download", .. scenes, "--blender-version", BlenderVersion], token, time).ConfigureAwait(false))
                return;

            token.ThrowIfCancellationRequested();
            trace.BenchmarkScript = runtime.PrepareBenchmarkScript(cacheRoot);
            trace.BenchmarkScenes = runtime.PrepareBenchmarkScenes(cacheRoot);
            AddPreflightAc(trace, time, onAc);
            if (!trace.PreflightAcChecks[^1].OnAc) throw new InvalidOperationException("交流供电不可用，停止 Blender CPU 基准。");

            trace.Cleanup.TemperatureOpenAttempted = true;
            trace.TemperatureOpen = temperatureReader.Open();
            if (!trace.TemperatureOpen.Ok) throw new InvalidOperationException(trace.TemperatureOpen.Error ?? "CPU 温度读取器打开失败。");
            if (trace.TemperatureOpen.TargetCelsius != TemperatureTargetCelsius)
                throw new InvalidOperationException("CPU 温度参考不是已验证的 100°C，停止基准。");

            token.ThrowIfCancellationRequested();
            trace.Cleanup.EmiOpenAttempted = true;
            var opened = openPower();
            trace.EmiOpenStatus = opened.Status;
            if (opened.Status != ControlStatus.Success || opened.Value is null)
                throw new InvalidOperationException(opened.Reason ?? "CPU 封装能耗接口未打开。");
            power = opened.Value;
            if (monsterProbe) probe = new(trace, time, power, token);
            if (renderCapture is not null)
            {
                trace.Cleanup.CountersOpenAttempted = true;
                renderCapture.Open();
            }

            trace.Blender = ResolveBlender(cacheRoot, runtime);
            for (int suiteNumber = 0; suiteNumber < (oneSuite ? 1 : warmupSuites + ScoringSuites); suiteNumber++)
            {
                token.ThrowIfCancellationRequested();
                bool scoring = suiteNumber >= warmupSuites;
                int index = scoring ? suiteNumber - warmupSuites + 1 : suiteNumber + 1;
                var suite = new BlenderOpenDataSuiteTrace
                {
                    Cleanup = new(),
                    Phase = oneSuite ? "diagnostic"
                        : monsterRepeatDiagnostic ? scoring ? "diagnostic" : "diagnostic_warmup"
                        : scoring ? "scoring" : "warmup",
                    Index = index,
                    ConfirmedProfile = confirmedProfile,
                    LauncherPath = (renderCapture?.Trace.Launcher ?? trace.Launcher).LauncherPath,
                    LauncherVersion = (renderCapture?.Trace.Launcher ?? trace.Launcher).Version,
                    LauncherSha256 = (renderCapture?.Trace.Launcher ?? trace.Launcher).Sha256,
                    BlenderExecutablePath = trace.Blender.ExecutablePath,
                    BlenderSha256 = trace.Blender.Sha256,
                    TimestampFrequency = time.TimestampFrequency,
                    StartedUtc = time.GetUtcNow(),
                    StartedTimestamp = time.GetTimestamp()
                };
                if (mode == BlenderCaptureMode.GcuFull)
                {
                    if (BlenderSafetyPriority.AppliesTo(trace.StageContext))
                        suite.SafetyPriority = new();
                    suite.FullEnergy = new()
                    {
                        RunId = trace.StageContext?.RunId ?? trace.TelemetryCheckRunId ?? Guid.Empty,
                        CaptureId = trace.CaptureId ?? Guid.Empty, Phase = suite.Phase, Index = suite.Index,
                        SourceId = "emi-v2/RAPL_Package0_PKG", TimestampFrequency = time.TimestampFrequency,
                        TargetIntervalMilliseconds = 250
                    };
                }
                trace.Suites.Add(suite);
                if (!await RunSuiteAsync(trace, suite, time, onAc, temperatureReader, power,
                        process, runtime, cacheRoot, results, scenes, suiteNumber == 0, token, wait, getOsThreadId, renderCapture, probe).ConfigureAwait(false))
                    return;
            }

            token.ThrowIfCancellationRequested();
            if (diagnostic)
            {
                diagnosticCompleted = true;
                return;
            }
            if (trace.Errors.Count != 0 || trace.Suites.Count != WarmupSuites + ScoringSuites
                || trace.TemperatureClose is { Ok: false } || trace.EmiCloseError is not null)
                return;
            if (trace.Suites.Any(item => item.Status != "complete" || item.ActiveProcessCount != 0))
                throw new InvalidOperationException("All seven suites must complete with zero active processes before scoring.");
            trace.Summary = Summarize(trace.Suites.Skip(WarmupSuites).ToArray());
            trace.Status = "capture_completed";
        }
        catch (Exception error)
        {
            trace.Cancelled = error is OperationCanceledException && token.IsCancellationRequested;
            probe?.RequestStop(trace.Cancelled ? "manual_or_parent" : "telemetry_error");
            trace.Errors.Add(error.ToString());
        }
        finally
        {
            if (renderCapture is not null)
            {
                try { if (!renderCapture.Close()) trace.Errors.Add("render_counter_close_failed"); }
                catch (Exception error) { trace.Errors.Add("Render counter close failed: " + error); }
            }
            if (power is not null)
            {
                try
                {
                    if (probe is not null) probe.Dispose(); else power.Dispose();
                    trace.Cleanup.EmiClosed = true;
                }
                catch (Exception error)
                {
                    trace.EmiCloseError = error.ToString();
                    trace.Errors.Add("EMI close failed: " + trace.EmiCloseError);
                }
            }
            try
            {
                trace.TemperatureClose = temperatureReader.Close();
                if (trace.TemperatureClose is { Ok: false })
                    trace.Errors.Add("temperature_close_failed");
            }
            catch (Exception error)
            {
                trace.Errors.Add($"Temperature close failed: {error}");
            }
            if (trace.Errors.Count > 0 || token.IsCancellationRequested)
            {
                trace.Status = "capture_incomplete";
                trace.Summary = null;
            }
            else if (diagnostic && diagnosticCompleted)
                trace.Status = monsterProbe ? "monster_probe_completed"
                    : monsterRepeatDiagnostic ? "monster_repeat_diagnostic_completed" : "single_suite_diagnostic_completed";
            if (diagnostic) trace.Summary = null;
            if (token.IsCancellationRequested) trace.Cancelled = true;
            trace.EndedUtc = time.GetUtcNow();
            trace.Cleanup.CaptureReturned = true;
        }
    }

    private static string ValidateWorkspaceRoot(string workspaceRoot, Func<string, bool> isLink)
    {
        if (!Path.IsPathFullyQualified(workspaceRoot)) throw new ArgumentException("Workspace root must be an absolute path.", nameof(workspaceRoot));
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(workspaceRoot));
        string allowed = Path.TrimEndingDirectorySeparator(Path.GetFullPath(JsonStore.AllowedWorkspaceRoot));
        if (!Within(root, allowed)) throw new IOException("Workspace root is outside the permitted project directory.");
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Workspace root does not exist.");
        _ = BlenderPaths.Check(root, root, isLink);
        return root;
    }

    private static void AddPreflightAc(BlenderOpenDataCaptureTrace trace, TimeProvider time, Func<bool> onAc)
    {
        long timestamp = time.GetTimestamp();
        try
        {
            trace.PreflightAcChecks.Add(new(onAc(), timestamp, time.GetUtcNow()));
        }
        catch (Exception error)
        {
            trace.PreflightAcChecks.Add(new(false, timestamp, time.GetUtcNow(), $"{error}"));
            throw new InvalidOperationException("交流供电检查失败。", error);
        }
    }

    private static void ValidateLauncher(string root, string cacheRoot, BlenderRuntime launcher)
    {
        if (launcher.Version != BlenderOpenDataRuntime.LauncherVersion)
            throw new InvalidDataException("Unexpected benchmark launcher version.");
        string expectedCache = BlenderPaths.Check(root, cacheRoot, BlenderPaths.IsLink);
        if (!Path.GetFullPath(launcher.CacheRoot).Equals(expectedCache, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Benchmark launcher cache root does not match the redirected workspace cache.");
        string path = BlenderPaths.Check(expectedCache, launcher.LauncherPath, BlenderPaths.IsLink);
        if (!File.Exists(path) || !path.Equals(Path.Combine(expectedCache, "local-launcher-offline-v1", "benchmark-launcher-cli.exe"), StringComparison.OrdinalIgnoreCase)
            || !IsSha256(launcher.Sha256))
            throw new InvalidDataException("Benchmark launcher identity is incomplete or outside the verified cache.");
        if (!HashFile(path).Equals(launcher.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Benchmark launcher SHA-256 does not match the local executable.");
    }

    private static async Task<bool> RunPreparationAsync(BlenderOpenDataCaptureTrace trace,
        IBlenderBenchmarkProcess process, string cacheRoot, string results, string stage,
        IReadOnlyList<string> arguments, CancellationToken token, TimeProvider time)
    {
        var launcher = trace.Launcher!;
        string directory = Path.Combine(results, "preparation");
        Directory.CreateDirectory(directory);
        DateTimeOffset startedUtc = time.GetUtcNow();
        long startedTimestamp = time.GetTimestamp();
        var attempt = new BlenderPreparationAttempt(stage, arguments.ToArray(),
            Path.Combine(directory, stage + ".stdout.txt"), Path.Combine(directory, stage + ".stderr.txt"),
            startedUtc, startedUtc, startedTimestamp, startedTimestamp, null, null, null) { Cleanup = new() };
        trace.Preparation.Add(attempt);
        IBlenderBenchmarkSession? session = null;
        bool succeeded = false;
        try
        {
            token.ThrowIfCancellationRequested();
            attempt.Cleanup.StartAttempted = true;
            session = process.Start(new(launcher.LauncherPath, arguments, Path.GetDirectoryName(launcher.LauncherPath)!,
                cacheRoot, attempt.StandardOutputPath, attempt.StandardErrorPath));
            attempt.Cleanup.StartReturned = true;
            var result = await session.Completion.WaitAsync(token).ConfigureAwait(false);
            attempt.Cleanup.CompletionObserved = true;
            int? active = CheckProcessCount(result.ActiveProcessCount, session.ActiveProcessCount);
            attempt = attempt with { EndedUtc = time.GetUtcNow(), EndedTimestamp = time.GetTimestamp(),
                ExitCode = result.ExitCode, ActiveProcessCount = active };
            trace.Preparation[^1] = attempt;
            if (!File.Exists(attempt.StandardOutputPath) || !File.Exists(attempt.StandardErrorPath))
                throw new IOException("Preparation stdout/stderr evidence is missing.");
            if (active != 0 || result.ExitCode != 0)
                throw new InvalidOperationException($"Preparation stage {stage} failed (exit {result.ExitCode}, active processes {active?.ToString() ?? "unknown"}).");
            succeeded = true;
        }
        catch (Exception error)
        {
            bool cancelled = error is OperationCanceledException && token.IsCancellationRequested;
            string message = error.ToString();
            int? active = null;
            if (session is not null)
            {
                try
                {
                    attempt.Cleanup!.TerminationAttempted = true;
                    await session.TerminateAsync(CancellationToken.None).ConfigureAwait(false);
                    attempt.Cleanup.TerminationSucceeded = true;
                    attempt.Cleanup.CompletionObserved = session.Completion.IsCompletedSuccessfully;
                    active = session.ActiveProcessCount;
                    if (active != 0) message += $"; contained process count is {active?.ToString() ?? "unknown"}";
                }
                catch (Exception terminateError)
                {
                    message += $"; termination failed: {terminateError}";
                    try { active = session.ActiveProcessCount; }
                    catch (Exception countError) { message += $"; process count unavailable: {countError}"; }
                    if (active != 0) message += $"; contained process count is {active?.ToString() ?? "unknown"}";
                }
            }
            trace.Preparation[^1] = attempt with { EndedUtc = time.GetUtcNow(), EndedTimestamp = time.GetTimestamp(),
                ActiveProcessCount = active, Error = message };
            trace.Errors.Add($"{stage}: {message}");
            if (cancelled) trace.Cancelled = true;
        }
        finally
        {
            try { if (session is not null) { session.Dispose(); attempt.Cleanup!.SessionDisposed = true; } }
            catch (Exception error)
            {
                succeeded = false;
                string message = $"Preparation session close failed: {error}";
                trace.Errors.Add($"{stage}: {message}");
                trace.Preparation[^1] = trace.Preparation[^1] with { Error = message };
            }
        }
        return succeeded;
    }

    private static BlenderArtifactIdentity ResolveBlender(string cacheRoot, IBlenderOpenDataRuntime runtime)
    {
        var identity = runtime.InspectInstalledBlender(cacheRoot)
            ?? throw new InvalidDataException("Blender 5.2.0 executable could not be identified at the selected fixed path.");
        string expectedPath = runtime.ScoreClock ? BlenderPaths.ScoreBlenderExecutable(cacheRoot) : BlenderPaths.ShortBlenderExecutable(cacheRoot);
        string path = BlenderPaths.Check(Path.GetDirectoryName(expectedPath)!, identity.ExecutablePath, BlenderPaths.IsLink);
        if (!File.Exists(path) || !path.Equals(expectedPath, StringComparison.OrdinalIgnoreCase)
            || !IsSha256(identity.Sha256))
            throw new InvalidDataException("Blender executable identity is incomplete or does not match the selected fixed path.");
        string sha256 = HashFile(path);
        if (!sha256.Equals(identity.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Blender executable SHA-256 does not match the installed executable.");
        return identity with { ExecutablePath = path, Sha256 = sha256 };
    }

    private static async Task<bool> RunSuiteAsync(BlenderOpenDataCaptureTrace trace, BlenderOpenDataSuiteTrace suite,
        TimeProvider time, Func<bool> onAc, DtsReader temperatureReader, EmiCpuPowerReader power,
        IBlenderBenchmarkProcess process, IBlenderOpenDataRuntime runtime, string cacheRoot,
        string results, string[] scenes, bool firstSuite, CancellationToken token, Func<int, CancellationToken, bool> wait,
        Func<uint> getOsThreadId, BlenderRenderCapture? renderCapture, BlenderMonsterProbe? probe)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        suite.WorkerJoined = false;
        var worker = new Thread(() =>
        {
            try
            {
                completion.SetResult(RunSuite(trace, suite, time, onAc, temperatureReader, power,
                    process, runtime, cacheRoot, results, scenes, firstSuite, token, wait, getOsThreadId, renderCapture, probe));
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { Priority = ThreadPriority.AboveNormal };
        worker.Start();
        try { return await completion.Task.ConfigureAwait(false); }
        finally { worker.Join(); suite.WorkerJoined = true; }
    }

    private static bool RunSuite(BlenderOpenDataCaptureTrace trace, BlenderOpenDataSuiteTrace suite,
        TimeProvider time, Func<bool> onAc, DtsReader temperatureReader, EmiCpuPowerReader power,
        IBlenderBenchmarkProcess process, IBlenderOpenDataRuntime runtime, string cacheRoot,
        string results, string[] scenes, bool firstSuite, CancellationToken token, Func<int, CancellationToken, bool> wait,
        Func<uint> getOsThreadId, BlenderRenderCapture? renderCapture, BlenderMonsterProbe? probe)
    {
        if (probe is not null) token = probe.Token;
        string directory = Path.Combine(results, "suites", suite.Phase, suite.Index.ToString("D2"));
        Directory.CreateDirectory(directory);
        suite.StandardOutputPath = Path.Combine(directory, "stdout.json");
        suite.StandardErrorPath = Path.Combine(directory, "stderr.txt");
        suite.StartedUtc = time.GetUtcNow();
        suite.StartedTimestamp = time.GetTimestamp();
        IBlenderBenchmarkSession? session = null;
        BlenderRenderPipe? renderPipe = null;
        string? scoreLog = null;
        bool emiWindowStarted = false;
        bool terminationAttempted = false;
        string? failure = null;
        using var fullEnergySampler = suite.FullEnergy is { } energy ? new BlenderFullEnergySampler(power, time, energy) : null;
        try
        {
            token.ThrowIfCancellationRequested();
            suite.SafetyWorkerOsThreadId = getOsThreadId();
            EmiCpuEnergyReading? startReading;
            var begin = fullEnergySampler is not null ? fullEnergySampler.BeginWindow(out startReading)
                : probe is null ? power.BeginWindow(out startReading) : probe.BeginWindow(out startReading);
            if (begin.Status != ControlStatus.Success)
            {
                suite.EmiStartError = begin.Reason ?? "EMI window did not start.";
                throw new InvalidOperationException(suite.EmiStartError);
            }
            suite.EmiStart = startReading;
            emiWindowStarted = true;

            long? previousTemperatureRead = null;
            long? highSince = null;
            var initialTiming = new BlenderSafetyCheckTiming();
            suite.SafetyCheckTimings.Add(initialTiming);
            CheckSuiteSafety(trace, suite, time, onAc, temperatureReader, ref previousTemperatureRead,
                ref highSince, firstSuite, token, initialTiming);

            var arguments = new List<string> { "benchmark" };
            arguments.AddRange(scenes);
            arguments.AddRange(["--blender-version", BlenderVersion, "--device-type", "CPU",
                "--json", "--verbosity", "3", "--blender-executable", trace.Blender!.ExecutablePath]);
            if (renderCapture is not null)
            {
                suite.RenderWindows = [];
                suite.RenderPipeStartAttempted = true;
                renderPipe = renderCapture.StartSuite(power, trace.BenchmarkScenes!, suite.RenderWindows, token,
                    (trace.StageContext?.RunId ?? trace.TelemetryCheckRunId) is Guid run && trace.CaptureId is Guid capture
                        ? (run, capture, suite.Phase, suite.Index) : null, probe, fullEnergySampler);
                suite.RenderPipeName = renderPipe.Name;
                arguments.AddRange(["--benchmark-script", renderCapture.Trace.Script.EntryPoint]);
            }
            fullEnergySampler?.Start(token);
            probe?.StartEnergySampling();
            probe?.LoadStarting();
            suite.Cleanup!.StartAttempted = true;
            session = process.Start(new(suite.LauncherPath, arguments,
                Path.GetDirectoryName(suite.LauncherPath)!, cacheRoot,
                suite.StandardOutputPath, suite.StandardErrorPath) { RenderPipeName = renderPipe?.Name });
            suite.Cleanup.StartReturned = true;
            renderPipe?.Attach(session);

            long cadenceStarted = time.GetTimestamp();
            long nextTick = 1;
            try
            {
                suite.SafetyPriority?.Raise();
                // A post-launch observation closes the gap between the pre-load gate and process creation.
                var postLaunchTiming = new BlenderSafetyCheckTiming();
                suite.SafetyCheckTimings.Add(postLaunchTiming);
                CheckSuiteSafety(trace, suite, time, onAc, temperatureReader, ref previousTemperatureRead,
                    ref highSince, false, token, postLaunchTiming);
                while (true)
                {
                    var timing = new BlenderSafetyCheckTiming();
                    suite.SafetyCheckTimings.Add(timing);
                    timing.WaitStartedTimestamp = time.GetTimestamp();
                    token.ThrowIfCancellationRequested();
                    TimeSpan remaining = TemperatureCheckInterval * nextTick
                        - time.GetElapsedTime(cadenceStarted, timing.WaitStartedTimestamp.Value);
                    if (remaining > TimeSpan.Zero)
                    {
                        int milliseconds = (int)Math.Ceiling(remaining.TotalMilliseconds);
                        timing.WaitRequestMilliseconds = milliseconds;
                        timing.WaitCallStartedTimestamp = time.GetTimestamp();
                        bool signaled;
                        try { signaled = wait(milliseconds, token); }
                        catch (Exception error)
                        {
                            timing.WaitCallError = error.ToString();
                            throw;
                        }
                        timing.WaitCallReturnedTimestamp = time.GetTimestamp();
                        timing.WaitSignaled = signaled;
                        if (signaled) throw new OperationCanceledException(token);
                    }
                    token.ThrowIfCancellationRequested();
                    long returned = time.GetTimestamp();
                    timing.WaitReturnedTimestamp = returned;
                    nextTick = time.GetElapsedTime(cadenceStarted, returned).Ticks / TemperatureCheckInterval.Ticks + 1;
                    CheckSuiteSafety(trace, suite, time, onAc, temperatureReader, ref previousTemperatureRead,
                        ref highSince, false, token, timing);
                    if (renderPipe?.Completion.IsFaulted == true) renderPipe.Completion.GetAwaiter().GetResult();
                    if (session.Completion.IsCompleted) break;
                }
            }
            finally
            {
                suite.SafetyPriority?.Restore(trace.Errors);
            }
            if (suite.SafetyPriority?.RestoreError is not null)
                throw new InvalidOperationException("温控线程优先级恢复失败，停止本次测量。");

            var result = session.Completion.GetAwaiter().GetResult();
            suite.Cleanup.CompletionObserved = true;
            suite.ExitCode = result.ExitCode;
            suite.ActiveProcessCount = CheckProcessCount(result.ActiveProcessCount, session.ActiveProcessCount);
            if (suite.ActiveProcessCount == 0) probe?.WorkloadExited();
            if (!File.Exists(suite.StandardOutputPath) || !File.Exists(suite.StandardErrorPath))
                throw new IOException("Suite stdout/stderr evidence is missing.");
            if (suite.ActiveProcessCount != 0)
                throw new InvalidOperationException($"Suite active process count is {suite.ActiveProcessCount?.ToString() ?? "unknown"}.");
            if (result.ExitCode != 0) throw new InvalidOperationException($"Blender benchmark exited with code {result.ExitCode}.");

            var parsed = scenes.Length == 1
                ? BlenderOpenDataResultParser.ParseMonsterDiagnostic(result.StandardOutput)
                : BlenderOpenDataResultParser.Parse(result.StandardOutput, scenes);
            if (parsed.Error is not null || parsed.TotalSamplesPerMinute is not double total)
                throw new InvalidDataException("Blender result JSON rejected: " + (parsed.Error ?? "missing suite total"));
            suite.RecordScores(parsed.Scenes, total, renderCapture?.SceneLabels);
            if (renderPipe is not null)
            {
                renderPipe.Completion.WaitAsync(TimeSpan.FromSeconds(5), token).GetAwaiter().GetResult();
                if (suite.RenderWindows!.Count != parsed.Scenes.Count)
                    throw new InvalidDataException("Render telemetry is missing scene calls.");
                foreach (var scene in parsed.Scenes)
                {
                    var window = suite.RenderWindows.Single(item => item.SceneCacheKey.Equals(scene.SceneChecksum, StringComparison.OrdinalIgnoreCase));
                    if (window.Status != "complete") throw new InvalidDataException("Render telemetry is incomplete.");
                }
            }

            var currentIdentity = ResolveBlender(cacheRoot, runtime);
            if (trace.Blender is null)
                throw new InvalidDataException("Blender executable was not identified before the suite sequence.");
            if (!HashFile(suite.LauncherPath).Equals(suite.LauncherSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Benchmark launcher SHA-256 changed during the suite sequence.");
            var priorSuite = trace.Suites.FirstOrDefault(item => !ReferenceEquals(item, suite)
                && item.Scenes.Count == scenes.Length);
            if (priorSuite is not null && !parsed.Scenes.Select(item => item.SceneChecksum)
                    .SequenceEqual(priorSuite.Scenes.Select(item => item.SceneChecksum), StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("Downloaded scene checksums changed during the suite sequence.");
            if (!currentIdentity.ExecutablePath.Equals(trace.Blender.ExecutablePath, StringComparison.OrdinalIgnoreCase)
                || !currentIdentity.Sha256.Equals(trace.Blender.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Blender executable identity changed during the suite sequence.");
            if (renderPipe is not null) scoreLog = result.StandardError;
            suite.Status = "complete";
        }
        catch (Exception error)
        {
            bool cancelled = error is OperationCanceledException && token.IsCancellationRequested;
            probe?.RequestStop(suite.ThermalStop is not null ? "thermal" : cancelled ? "manual_or_parent" : "telemetry_error");
            failure = error.ToString();
            suite.Error = failure;
            trace.Errors.Add($"{suite.Phase} suite {suite.Index}: {failure}");
            if (cancelled) trace.Cancelled = true;
            if (session is not null)
            {
                terminationAttempted = true;
                try
                {
                    suite.Cleanup!.TerminationAttempted = true;
                    session.TerminateAsync(CancellationToken.None).GetAwaiter().GetResult();
                    suite.Cleanup.TerminationSucceeded = true;
                    suite.Cleanup.CompletionObserved = session.Completion.IsCompletedSuccessfully;
                    suite.ActiveProcessCount = session.ActiveProcessCount;
                    if (suite.Cleanup.CompletionObserved && suite.ActiveProcessCount == 0) probe?.WorkloadExited();
                    if (suite.ActiveProcessCount != 0)
                    {
                        string countError = $"Contained process count after termination is {suite.ActiveProcessCount?.ToString() ?? "unknown"}.";
                        suite.Error += " " + countError;
                        trace.Errors.Add(countError);
                    }
                }
                catch (Exception terminateError)
                {
                    string message = $"Termination failed: {terminateError}";
                    suite.Error += " " + message;
                    trace.Errors.Add(message);
                    try { suite.ActiveProcessCount = session.ActiveProcessCount; }
                    catch (Exception countError)
                    {
                        trace.Errors.Add($"Contained process count unavailable: {countError}");
                    }
                    if (suite.ActiveProcessCount != 0)
                        trace.Errors.Add($"Contained process count after failed termination is {suite.ActiveProcessCount?.ToString() ?? "unknown"}.");
                }
            }
            return false;
        }
        finally
        {
            probe?.JoinEnergySampling();
            if (fullEnergySampler is not null)
            {
                try { fullEnergySampler.StopAndDrain(); }
                catch (Exception error)
                {
                    suite.FullEnergy!.Issue = "sampler_join_failed: " + error;
                    suite.Status = "incomplete";
                    suite.Error = suite.FullEnergy.Issue;
                    trace.Errors.Add(suite.FullEnergy.Issue);
                }
            }
            renderPipe?.Dispose();
            if (renderPipe is not null) suite.RenderPipeClosed = true;
            if (renderPipe?.Error is { } renderError && failure is null)
            {
                suite.Status = "incomplete";
                suite.Error = renderError;
                trace.Errors.Add("Render telemetry failed: " + renderError);
            }
            if (emiWindowStarted)
            {
                try
                {
                    EmiCpuEnergyReading? endReading;
                    var end = fullEnergySampler is not null ? fullEnergySampler.EndWindow(out endReading)
                        : probe is null ? power.EndWindow(out endReading) : probe.EndWindow(out endReading);
                    suite.EmiEnd = endReading;
                    if (end.Status == ControlStatus.Success && end.Value is not null)
                        suite.AveragePackagePowerW = end.Value.AveragePowerW;
                    else
                    {
                        suite.EmiEndError = end.Reason ?? "EMI window did not complete.";
                        trace.Errors.Add($"{suite.Phase} suite {suite.Index} EMI end failed: {suite.EmiEndError}");
                        suite.Error = $"EMI end failed: {suite.EmiEndError}";
                        suite.Status = "incomplete";
                    }
                }
                catch (Exception error)
                {
                    suite.EmiEndError = error.ToString();
                    trace.Errors.Add($"{suite.Phase} suite {suite.Index} EMI end failed: {suite.EmiEndError}");
                    suite.Error = $"EMI end failed: {suite.EmiEndError}";
                    suite.Status = "incomplete";
                }
            }
            if (session is not null && suite.Status != "complete" && !terminationAttempted)
            {
                try
                {
                    suite.Cleanup!.TerminationAttempted = true;
                    session.TerminateAsync(CancellationToken.None).GetAwaiter().GetResult();
                    suite.Cleanup.TerminationSucceeded = true;
                    suite.Cleanup.CompletionObserved = session.Completion.IsCompletedSuccessfully;
                    suite.ActiveProcessCount = session.ActiveProcessCount;
                    if (suite.Cleanup.CompletionObserved && suite.ActiveProcessCount == 0) probe?.WorkloadExited();
                    terminationAttempted = true;
                    if (suite.ActiveProcessCount != 0)
                        trace.Errors.Add($"Contained process count after cleanup termination is {suite.ActiveProcessCount?.ToString() ?? "unknown"}.");
                }
                catch (Exception error)
                {
                    trace.Errors.Add($"Cleanup termination failed: {error}");
                }
            }
            suite.EndedUtc = time.GetUtcNow();
            suite.EndedTimestamp = time.GetTimestamp();
            try { if (session is not null) { session.Dispose(); suite.Cleanup!.SessionDisposed = true; } }
            catch (Exception error)
            {
                suite.Status = "incomplete";
                trace.Errors.Add($"Process session close failed: {error}");
            }
        }
        // Reading the score log must not lengthen the suite's measured energy interval.
        if (scoreLog is not null && suite.Status == "complete") BlenderSceneTiming.Attach(trace, suite, scoreLog);
        return failure is null && suite.Status == "complete";
    }

    private static void CheckSuiteSafety(BlenderOpenDataCaptureTrace trace, BlenderOpenDataSuiteTrace suite,
        TimeProvider time, Func<bool> onAc, DtsReader temperatureReader, ref long? previousReadStarted,
        ref long? highSince, bool startingCheck, CancellationToken token, BlenderSafetyCheckTiming timing)
    {
        token.ThrowIfCancellationRequested();
        long acTimestamp = time.GetTimestamp();
        bool ac;
        try { ac = onAc(); }
        catch (Exception error)
        {
            suite.AcChecks.Add(new(false, acTimestamp, time.GetUtcNow(), $"{error}"));
            throw new InvalidOperationException("交流供电状态读取失败，停止基准。", error);
        }
        suite.AcChecks.Add(new(ac, acTimestamp, time.GetUtcNow()));
        if (!ac) throw new InvalidOperationException("交流供电不可用，停止 Blender CPU 基准。");

        var reading = temperatureReader.Read();
        suite.TemperatureChecks.Add(reading);
        timing.TemperatureCheckIndex = suite.TemperatureChecks.Count;
        if (!reading.Ok || reading.TemperatureCelsius is not int celsius || reading.Call is null)
            throw new InvalidOperationException(reading.Error ?? "CPU 温度读取失败，停止基准。");
        if (reading.TargetCelsius != TemperatureTargetCelsius)
            throw new InvalidOperationException("CPU 温度参考不是 100°C，停止基准。");
        long sampleStarted = reading.Call.BeforeTimestamp;
        long now = time.GetTimestamp();
        timing.DecisionTimestamp = now;
        if (sampleStarted > now || time.GetElapsedTime(sampleStarted, now) > MaximumTemperatureSampleAge)
            throw new InvalidOperationException("CPU 温度样本已过期，停止基准。");
        TimeSpan maximumCheckInterval = suite.ConfirmedProfile == "办公"
            ? TimeSpan.FromMilliseconds(125) : MaximumTemperatureCheckInterval;
        if (previousReadStarted is long previous
            && time.GetElapsedTime(previous, now) > maximumCheckInterval)
            throw new InvalidOperationException("CPU 温控检查间隔超限，停止基准。");
        token.ThrowIfCancellationRequested();
        var policy = trace.ThermalPolicy!;
        if (startingCheck && celsius > policy.MaximumStartingTemperatureCelsius)
        {
            suite.ThermalStop = new("starting", celsius, policy.MaximumStartingTemperatureCelsius,
                null, sampleStarted, now, null);
            throw new InvalidOperationException($"CPU 初始温度 {celsius}°C 高于 {policy.MaximumStartingTemperatureCelsius}°C，未启动基准。");
        }
        double? observedMilliseconds = highSince is long since
            ? time.GetElapsedTime(since, sampleStarted).TotalMilliseconds : null;
        if (celsius >= policy.InstantStopTemperatureCelsius)
        {
            suite.ThermalStop = new("instant", celsius, policy.InstantStopTemperatureCelsius,
                observedMilliseconds, sampleStarted, now, highSince);
            throw new InvalidOperationException($"CPU 温度 {celsius}°C 已达到停测线 {policy.InstantStopTemperatureCelsius}°C，停止基准。");
        }
        if (policy.SustainedTemperatureCelsius is int sustainedTemperature)
        {
            if (celsius < sustainedTemperature) highSince = null;
            else
            {
                highSince ??= sampleStarted;
                observedMilliseconds = time.GetElapsedTime(highSince.Value, sampleStarted).TotalMilliseconds;
                if (observedMilliseconds >= policy.SustainedDurationMilliseconds!.Value)
                {
                    suite.ThermalStop = new("sustained", celsius, sustainedTemperature,
                        observedMilliseconds, sampleStarted, now, highSince);
                    throw new InvalidOperationException($"CPU 温度持续达到 {sustainedTemperature}°C 已观测 {observedMilliseconds:F0} ms，停止基准。");
                }
            }
        }
        previousReadStarted = sampleStarted;
    }

    private static int? CheckProcessCount(int? resultCount, int? sessionCount) =>
        resultCount is int result && sessionCount is int current && result == 0 && current == 0 ? 0
        : resultCount is null || sessionCount is null ? null
        : Math.Max(resultCount.Value, sessionCount.Value);

    private static BlenderScoreRange Range(IEnumerable<double> values)
    {
        double[] scores = values.ToArray();
        double min = scores.Min();
        double max = scores.Max();
        return new(scores.Average(), min, max, max - min);
    }

    internal static void CheckGaming75ScoreTimings(BlenderOpenDataCaptureTrace trace)
    {
        for (int index = 1; index <= ScoringSuites; index++)
        {
            var rounds = trace.Suites.Where(suite => suite.Phase == "scoring" && suite.Index == index).ToArray();
            foreach (string name in Scenes)
            {
                string reason = "缺少唯一的计分轮次或场景";
                if (rounds is [var round] && round.Scenes.Where(s => s.Scene == name).ToArray() is [var scene])
                {
                    var timing = scene.ScoreTiming;
                    reason = timing?.Issue ?? "缺少可配对的计分起止";
                    if (timing is { Call: { } call, Interval: not null, Issue: null })
                    {
                        var windows = round.RenderWindows?.Where(w => w.Scene == name).ToArray();
                        if (windows is [var window] && window.Call == call && call.ProcessId == window.ProcessId
                            && call.RunId == trace.StageContext?.RunId && call.CaptureId == trace.CaptureId
                            && call.Phase == round.Phase && call.Index == round.Index && call.Pipe == round.RenderPipeName
                            && call.SceneChecksum == scene.SceneChecksum)
                        {
                            if (timing.CounterCoverage is "score_window_covered_only" or "observed_exact_qpc_endpoints" or "score_window_not_covered") continue;
                            reason = $"逐核采样覆盖情况未知（{timing.CounterCoverage ?? "缺少读数"}）";
                        }
                        else
                        {
                            reason = $"计分起止与本轮场景的渲染调用错配，读到 {call}";
                            round.Scenes[round.Scenes.IndexOf(scene)] = scene with { ScoreTiming = new(call, null, null, reason) };
                        }
                    }
                }
                trace.Errors.Add($"scoring/{index}/{name} {reason}");
            }
        }
        if (trace.Errors.Count > 0)
        {
            trace.Status = "capture_incomplete";
            trace.Summary = null;
        }
    }

    private static BlenderOpenDataCaptureSummary Summarize(IReadOnlyList<BlenderOpenDataSuiteTrace> scoringSuites)
    {
        var sceneScores = Scenes.ToDictionary(scene => scene, scene => Range(scoringSuites
            .SelectMany(suite => suite.Scenes).Where(result => result.Scene == scene).Select(result => result.SamplesPerMinute)),
            StringComparer.Ordinal);
        return new(sceneScores, Range(scoringSuites.Select(suite => suite.TotalSamplesPerMinute!.Value)));
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetCurrentThreadId();

    private static bool IsSha256(string? value) => value is { Length: 64 }
        && value.All(character => character is >= '0' and <= '9' or >= 'A' and <= 'F' or >= 'a' and <= 'f');

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static bool Within(string path, string root) =>
        path.Equals(root, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
