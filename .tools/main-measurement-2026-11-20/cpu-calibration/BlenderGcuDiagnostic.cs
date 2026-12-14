using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal sealed record GcuDiagnosticSource(string Kind, Guid RunId, string EvidenceRelativePath, string EvidenceSha256);
internal sealed record GcuCpuRequest(int SchemaVersion, Guid RunId, Guid CaptureId, int ParentPid,
    string PackageSha256, string AppliedPath, string AppliedSha256, string InputKind)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DiagnosticKind { get; init; }
    [JsonIgnore]
    public GcuMonsterProbeKind? ProbeKind { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MeasurementKind { get; init; }
    [JsonIgnore]
    public GcuFullCpuKind? FullKind { get; init; }
}
internal sealed record GcuCpuCapture(int ExitCode, BlenderOpenDataCaptureTrace? Trace, string? ManifestPath);

internal static class BlenderGcuDiagnostic
{
    internal const string CaptureFlag = "--capture-gcu-gaming75";
    internal const string MonsterCaptureFlag = "--capture-gcu-monster-probe";
    internal const string FullCaptureFlag = "--capture-gcu-full-cpu";
    internal static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
    internal static async Task<int?> RunPairReportCommandAsync(string[] args, string workspace, TextWriter output)
    {
        const string flag = "--read-gcu-full-cpu-pair";
        if (!args.Contains(flag, StringComparer.Ordinal)) return null;
        try
        {
            if (args is not [flag, var run60, var sha60, var run75, var sha75, var conditionsPath]
                || !Guid.TryParseExact(run60, "D", out var id60) || id60 == Guid.Empty
                || !Guid.TryParseExact(run75, "D", out var id75) || id75 == Guid.Empty || id60 == id75
                || !IsSha256(sha60) || !IsSha256(sha75))
                throw new JsonException("需要60/75 W编号、包SHA及条件JSON路径。");
            string path = BlenderPaths.Check(workspace, Path.GetFullPath(conditionsPath, workspace), BlenderPaths.IsLink);
            byte[] bytes = await File.ReadAllBytesAsync(path).ConfigureAwait(false);
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var conditions = document.RootElement.Deserialize<GcuFullCpuPairConditions>(JsonOptions)
                ?? throw new JsonException("缺少配对条件。");
            var report = await GcuFullCpuPairReport.ReadAsync(workspace, id60, sha60.ToUpperInvariant(), id75, sha75.ToUpperInvariant(),
                conditions, CancellationToken.None).ConfigureAwait(false);
            var files = report.Files.Concat(new[] { new GcuFileReference(Path.GetRelativePath(workspace, path).Replace('\\', '/'),
                Convert.ToHexString(SHA256.HashData(bytes))) }).ToArray();
            await output.WriteLineAsync(JsonSerializer.Serialize(report with { Files = files }, JsonOptions)).ConfigureAwait(false);
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
            or KeyNotFoundException or FormatException or ArgumentException or OverflowException)
        {
            await output.WriteLineAsync(JsonSerializer.Serialize(new { error = "配对报告输入未通过核验。" }, JsonOptions)).ConfigureAwait(false);
            return 2;
        }
    }
    internal static int? RunManifestCommand(string[] args, string workspace, TextWriter output)
    {
        bool probe = args.Contains("--validate-gcu-monster-probe-manifest", StringComparer.Ordinal);
        bool full = args.Contains("--validate-gcu-full-cpu-manifest", StringComparer.Ordinal);
        string flag = full ? "--validate-gcu-full-cpu-manifest" : probe ? "--validate-gcu-monster-probe-manifest" : "--validate-gcu-cpu-manifest";
        if (!args.Any(arg => arg.StartsWith(flag, StringComparison.Ordinal))) return null;
        bool? identityMatched = null;
        bool complete = false;
        GcuMonsterProbeResult? diagnostic = null;
        var errors = new List<string>();
        var probeKind = GcuMonsterProbeKind.Gaming75;
        GcuFullCpuIdentity? fullIdentity = null;
        if (full && args is [_, _, _, _, _, _, _, "--measurement-kind", var fullKind]
            && fullKind is "cpu_gaming60_4w3s_v1" or "cpu_gaming75_4w3s_v1")
        { fullIdentity = GcuFullCpuContract.Identify(fullKind); args = args[..7]; }
        if (probe && args is [_, _, _, _, _, _, _, "--diagnostic-kind", GcuMonsterProbeManifest.Kind60])
        {
            probeKind = GcuMonsterProbeKind.Gaming60;
            args = args[..7];
        }
        if (args is not [var requestedFlag, var path, var hash, var runText, var captureText, var applied, var appliedHash] || requestedFlag != flag
            || !Path.IsPathFullyQualified(path) || !IsSha256(hash) || !IsSha256(appliedHash)
            || !Guid.TryParse(runText, out var runId) || runId == Guid.Empty
            || !Guid.TryParse(captureText, out var captureId) || captureId == Guid.Empty || captureId == runId
            || string.IsNullOrWhiteSpace(applied) || Path.IsPathRooted(applied) || full && fullIdentity is null)
        {
            output.WriteLine(JsonSerializer.Serialize(new { identityMatched, measurementCompleted = false, errors = new[] { "manifest:invalid_arguments" } }, JsonOptions));
            return 2;
        }
        try
        {
            path = BlenderPaths.Check(workspace, path, BlenderPaths.IsLink);
            byte[] bytes = File.ReadAllBytes(path);
            if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Manifest SHA256 mismatch.");
            using var document = JsonDocument.Parse(bytes);
            var trace = document.RootElement.GetProperty("captureTrace");
            var stage = trace.GetProperty("stageContext");
            var source = stage.GetProperty("diagnosticSource");
            identityMatched = trace.GetProperty("captureId").GetGuid() == captureId
                && stage.GetProperty("runId").GetGuid() == runId
                && source.GetProperty("kind").GetString() == "gcu_service_diagnostic"
                && source.GetProperty("runId").GetGuid() == runId
                && source.GetProperty("evidenceRelativePath").GetString() == applied
                && string.Equals(source.GetProperty("evidenceSha256").GetString(), appliedHash, StringComparison.OrdinalIgnoreCase);
            if (identityMatched == false) errors.Add("manifest:identity_mismatch");
            else
            {
                if (probe) diagnostic = GcuMonsterProbeManifest.Read(document.RootElement, probeKind);
                else
                {
                    complete = (full ? CpuStageManifestReader.ReadFull(document.RootElement, path, fullIdentity!.Kind)
                        : CpuStageManifestReader.Read(document.RootElement, path)).Complete;
                    if (!complete) errors.Add("manifest:incomplete");
                }
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or System.Security.SecurityException or JsonException
            or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException)
        {
            complete = false;
            errors.Add("manifest:unreadable_or_invalid");
        }
        if (probe) output.WriteLine(JsonSerializer.Serialize(new { identityMatched, measurementCompleted = false,
            diagnosticValidated = diagnostic is not null, diagnosticUsable = diagnostic?.Usable ?? false, stopReason = diagnostic?.StopReason,
            energyIntervals = diagnostic?.EnergyIntervals, errors }, JsonOptions));
        else output.WriteLine(JsonSerializer.Serialize(new { identityMatched, measurementCompleted = complete, errors }, JsonOptions));
        return (probe ? diagnostic is not null : complete) ? 0 : 1;
    }
    internal static async Task<int?> RunHistoryCommandAsync(string[] args, string workspace, TextWriter output)
    {
        if (args.Any(a => a is "--check-gcu-launch-failure" or "--record-gcu-launch-failure"))
        {
            bool record = args.Length > 0 && args[0] == "--record-gcu-launch-failure";
            if (args.Length != (record ? 5 : 4) || args[0] is not ("--check-gcu-launch-failure" or "--record-gcu-launch-failure")
                || !Guid.TryParseExact(args[1], "D", out Guid id) || id == Guid.Empty || args[2].Length != 64
                || !args[2].All(char.IsAsciiHexDigitUpper) || string.IsNullOrWhiteSpace(args[3])
                || (record && (args[4].Length != 64 || !args[4].All(char.IsAsciiHexDigitUpper))))
            {
                await output.WriteLineAsync(JsonSerializer.Serialize(new { eligible = false, classification = "blocked", reason = "需要RunId、包SHA、证据定位清单；记录另需检查结果的证据摘要。" }, JsonOptions));
                return 2;
            }
            var check = record
                ? await GcuDiagnosticHistory.RecordLaunchFailureAsync(workspace, id, args[2], args[3], args[4], CancellationToken.None).ConfigureAwait(false)
                : await GcuDiagnosticHistory.CheckLaunchFailureAsync(workspace, id, args[2], args[3], CancellationToken.None).ConfigureAwait(false);
            await output.WriteLineAsync(JsonSerializer.Serialize(check, JsonOptions));
            return check.Eligible ? 0 : 1;
        }
        const string flag = "--check-measurement-history";
        if (!args.Contains(flag, StringComparer.Ordinal)) return null;
        if (args is not [flag])
        {
            await output.WriteLineAsync(JsonSerializer.Serialize(new { allowed = false, reasons = new[] { "历史检查不接受其他参数。" } }, JsonOptions));
            return 2;
        }
        var reasons = new List<string>();
        var formal = await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(workspace).ConfigureAwait(false);
        if (formal.Status != StorageStatus.Success) reasons.Add(formal.Reason ?? "正式恢复历史不可确认。");
        if (await new CpuGpuHistoryReader(workspace).CheckAsync(CancellationToken.None).ConfigureAwait(false) is { } combined) reasons.Add(combined);
        if (await GcuDiagnosticHistory.CheckAsync(workspace, CancellationToken.None).ConfigureAwait(false) is { } diagnostic) reasons.Add(diagnostic);
        await output.WriteLineAsync(JsonSerializer.Serialize(new { allowed = reasons.Count == 0, reasons }, JsonOptions));
        return reasons.Count == 0 ? 0 : 1;
    }
    internal static Task<int?> RunCommandAsync(string[] args) => RunCommandAsync(args, JsonStore.AllowedWorkspaceRoot,
        (request, token) => Task.Run(() =>
        {
            BlenderOpenDataCaptureTrace? trace = null;
            string? manifest = null;
            var source = new GcuDiagnosticSource("gcu_service_diagnostic", request.RunId, request.AppliedPath, request.AppliedSha256);
            void Completed(BlenderOpenDataCaptureTrace captured, string? path) { trace = captured; manifest = path; }
            int exit = request.FullKind is { } fullKind
                ? BlenderOpenDataCaptureEntry.RunGcuFullDiagnostic(request.RunId, request.CaptureId, source, fullKind, Completed, token)
                : request.ProbeKind is { } kind
                ? BlenderOpenDataCaptureEntry.RunGcuMonsterProbe(request.RunId, request.CaptureId, source, Completed, token, kind)
                : BlenderOpenDataCaptureEntry.RunGcuGaming75Diagnostic(request.RunId, request.CaptureId, source, Completed, token);
            return new GcuCpuCapture(exit, trace, manifest);
        }), (pid, name, stop) => new StopWatch(pid, name, stop), allowSimulation: false);

    internal static async Task<int?> RunCommandAsync(string[] args, string workspace,
        Func<GcuCpuRequest, CancellationToken, Task<GcuCpuCapture>> capture,
        Func<int, string, Action, IDisposable> watch, bool allowSimulation = true)
    {
        bool probe = args.Contains(MonsterCaptureFlag, StringComparer.Ordinal);
        bool full = args.Contains(FullCaptureFlag, StringComparer.Ordinal);
        if (!probe && !full && !args.Contains(CaptureFlag, StringComparer.Ordinal)) return null;
        try
        {
            if (args is not [var flag, var requestPath, var expectedHash] || flag != (full ? FullCaptureFlag : probe ? MonsterCaptureFlag : CaptureFlag) || !IsSha256(expectedHash))
                throw new InvalidDataException("Expected --capture-gcu-gaming75 <absolute cpu-request.json> <SHA256>.");
            string path = BlenderPaths.Check(workspace, requestPath, BlenderPaths.IsLink);
            byte[] bytes = File.ReadAllBytes(path);
            string requestHash = Convert.ToHexString(SHA256.HashData(bytes));
            if (!requestHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("CPU request SHA256 mismatch.");
            using var document = JsonDocument.Parse(bytes);
            string[] fields = ["schemaVersion", "runId", "captureId", "parentPid", "packageSha256", "appliedPath", "appliedSha256", "inputKind"];
            if (probe) fields = [.. fields, "diagnosticKind"];
            if (full) fields = [.. fields, "measurementKind"];
            var names = document.RootElement.EnumerateObject().Select(property => property.Name).ToArray();
            if (names.Length != fields.Length || !names.ToHashSet(StringComparer.Ordinal).SetEquals(fields))
                throw new InvalidDataException("CPU request fields are missing, duplicated or unknown.");
            var request = document.RootElement.Deserialize<GcuCpuRequest>(JsonOptions)!;
            if (probe) request = request with { ProbeKind = GcuMonsterProbeManifest.ParseKind(request.DiagnosticKind!) };
            GcuFullCpuIdentity? fullIdentity = full ? GcuFullCpuContract.Identify(request.MeasurementKind!) : null;
            if (full) request = request with { FullKind = fullIdentity!.Kind };
            if (request.SchemaVersion != (full ? 3 : probe ? 2 : 1) || request.RunId == Guid.Empty || request.CaptureId == Guid.Empty
                || request.CaptureId == request.RunId || request.ParentPid <= 0 || !IsSha256(request.PackageSha256)
                || !IsSha256(request.AppliedSha256) || string.IsNullOrWhiteSpace(request.AppliedPath)
                || Path.IsPathRooted(request.AppliedPath)
                || request.InputKind != "field_diagnostic" && !(allowSimulation && request.InputKind == "offline_simulation"))
                throw new InvalidDataException("Invalid CPU request identity or inputKind.");
            string runDirectory = BlenderPaths.Check(workspace,
                Path.Combine(workspace, ".tools/gcu-pl1-control/results", request.RunId.ToString("N")), BlenderPaths.IsLink);
            if (!path.Equals(Path.Combine(runDirectory, "cpu-request.json"), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("CPU request path does not match RunId.");
            string applied = BlenderPaths.Check(runDirectory, Path.GetFullPath(request.AppliedPath, workspace), BlenderPaths.IsLink);
            byte[] appliedBytes = File.ReadAllBytes(applied);
            if (!Convert.ToHexString(SHA256.HashData(appliedBytes)).Equals(request.AppliedSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Applied evidence SHA256 mismatch.");
            using var appliedDocument = JsonDocument.Parse(appliedBytes);
            var evidence = appliedDocument.RootElement;
            if (evidence.GetProperty("runId").GetGuid() != request.RunId || evidence.GetProperty("stage").GetString() != "Applied")
                throw new InvalidDataException("Applied evidence does not identify this run and stage.");
            if (full)
            {
                string packagePath = BlenderPaths.Check(workspace, Path.Combine(workspace, ".tools/gcu-pl1-control/packages", request.RunId.ToString("N"), "package.json"), BlenderPaths.IsLink);
                byte[] packageBytes = File.ReadAllBytes(packagePath);
                if (!Convert.ToHexString(SHA256.HashData(packageBytes)).Equals(request.PackageSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Full CPU package SHA256 mismatch.");
                using var packageDocument = JsonDocument.Parse(packageBytes);
                if (GcuFullCpuContract.ReadPackage(packageDocument.RootElement, request.RunId) != fullIdentity)
                    throw new InvalidDataException("Full CPU request kind differs from package.");
                var value = evidence.GetProperty("value");
                if (!value.GetProperty("valid").GetBoolean() || value.GetProperty("before").GetProperty("CPU_PL1").GetInt32() != fullIdentity!.Power
                    || value.GetProperty("after").GetProperty("CPU_PL1").GetInt32() != fullIdentity.Power
                    || value.GetProperty("snapshot").GetProperty("pl1").GetInt32() != fullIdentity.Power
                    || !value.GetProperty("firmware").EnumerateArray().Select(v => v.GetInt32()).SequenceEqual(new[] { fullIdentity.Power, 80, 165 }))
                    throw new InvalidDataException("Full CPU Applied power differs from package.");
            }
            string resultPath = BlenderPaths.Check(workspace, Path.Combine(runDirectory, "cpu-worker-result.json"), BlenderPaths.IsLink);
            string captureDirectory = BlenderPaths.Check(workspace,
                Path.Combine(workspace, ".tools/blender/results", $"blender-cpu-stage-{request.CaptureId:N}"), BlenderPaths.IsLink);
            if (Path.Exists(resultPath) || Path.Exists(captureDirectory))
                throw new IOException("CPU result or capture identifier already exists.");
            // Claim the worker before opening its watcher so a repeated launch cannot collect twice.
            using (var claim = new FileStream(Path.Combine(runDirectory, "cpu-worker-started.once"), FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                JsonSerializer.Serialize(claim, new { schemaVersion = 1, runId = request.RunId, captureId = request.CaptureId, requestSha256 = requestHash }, JsonOptions);
                claim.Flush(true);
            }

            using var cancellation = new CancellationTokenSource();
            GcuCpuCapture result = new(1, new() { Cleanup = new() { CaptureReturned = true } }, null);
            var errors = new List<string>();
            try
            {
                using var watcher = watch(request.ParentPid, $"Local\\PerformanceTuner.GcuCpu.Stop.{request.RunId:N}", cancellation.Cancel);
                result = new(1, null, null);
                result = await capture(request, cancellation.Token).ConfigureAwait(false);
            }
            catch (Exception error) { errors.Add(error.ToString()); }
            if (result.Trace is not null) errors.AddRange(result.Trace.Errors);
            var cleanupErrors = CleanupErrors(result.Trace);
            bool cancelled = cancellation.IsCancellationRequested || result.Trace?.Cancelled == true;
            bool measurementCompleted = !probe && result.ExitCode == 0 && result.Trace is { Status: "capture_completed", Summary: not null }
                && !cancelled && errors.Count == 0;
            string? manifestPath = null, manifestHash = null;
            GcuMonsterProbeResult? diagnostic = null;
            if (result.ManifestPath is not null)
            {
                try
                {
                    string manifest = BlenderPaths.Check(captureDirectory, result.ManifestPath, BlenderPaths.IsLink);
                    if (!manifest.Equals(Path.Combine(captureDirectory, BlenderOpenDataCaptureLog.ManifestFileName), StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("CPU manifest path does not match CaptureId.");
                    manifestHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(manifest)));
                    manifestPath = Path.GetRelativePath(workspace, manifest).Replace('\\', '/');
                    if (probe)
                    {
                        using var saved = JsonDocument.Parse(File.ReadAllBytes(manifest));
                        diagnostic = GcuMonsterProbeManifest.Read(saved.RootElement, request.ProbeKind!.Value);
                    }
                    if (full)
                    {
                        using var saved = JsonDocument.Parse(File.ReadAllBytes(manifest));
                        measurementCompleted &= CpuStageManifestReader.ReadFull(saved.RootElement, manifest, fullIdentity!.Kind).Complete;
                    }
                }
                catch (Exception error) { errors.Add(error.ToString()); measurementCompleted = false; }
            }
            if (full && manifestPath is null) measurementCompleted = false;
            using var output = new FileStream(resultPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            var record = JsonSerializer.SerializeToNode(new
            {
                schemaVersion = 1, runId = request.RunId, captureId = request.CaptureId, requestSha256 = requestHash,
                packageSha256 = request.PackageSha256, inputKind = request.InputKind, measurementCompleted, cancelled,
                cleanupConfirmed = cleanupErrors.Count == 0, cleanupErrors, errors, manifestPath, manifestSha256 = manifestHash
            }, JsonOptions)!;
            if (probe)
            {
                record["schemaVersion"] = 2; record["diagnosticKind"] = request.DiagnosticKind;
                record["diagnosticUsable"] = diagnostic?.Usable ?? false; record["stopReason"] = diagnostic?.StopReason;
            }
            if (full) { record["schemaVersion"] = 3; record["measurementKind"] = request.MeasurementKind; }
            JsonSerializer.Serialize(output, record, JsonOptions);
            output.Flush(true);
            return (probe ? diagnostic?.Usable == true : measurementCompleted) && cleanupErrors.Count == 0 ? 0 : 1;
        }
        catch (Exception error) { Console.Error.WriteLine($"GCU CPU worker: {error.Message}"); return 1; }
    }

    internal static bool IsSha256(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);

    internal static IReadOnlyList<string> CleanupErrors(BlenderOpenDataCaptureTrace? trace)
    {
        if (trace?.Cleanup is not { } facts) return ["capture_cleanup_unknown"];
        var errors = new List<string>();
        if (!facts.CaptureReturned) errors.Add("capture_not_returned");
        if (facts.NativeLibraryLoadAttempted && !facts.NativeLibraryReleased) errors.Add("native_library_release_unknown");
        if (facts.TemperatureOpenAttempted && trace.TemperatureClose is not { Ok: true }) errors.Add("temperature_close_unconfirmed");
        if (trace.TemperatureClose is { Ok: false } || trace.TemperatureOpen?.Cleanup is { Ok: false }) errors.Add("temperature_close_failed");
        if (facts.EmiOpenAttempted && !facts.EmiClosed || trace.EmiCloseError is not null) errors.Add("emi_close_unconfirmed");
        if (facts.CountersOpenAttempted && trace.RenderTelemetry?.Counters?.CloseResult is not { Ok: true }) errors.Add("counter_close_unconfirmed");
        if (trace.RenderTelemetry?.Counters?.CloseResult is { Ok: false }) errors.Add("counter_close_failed");
        if (trace.MonsterProbe is { EnergySamplingStarted: true } probe)
        {
            if (!probe.EnergySamplingJoined) errors.Add("monster_energy_sampler_not_joined");
            if (!probe.EnergyReaderReleased) errors.Add("monster_energy_reader_not_released");
        }
        foreach (var preparation in trace.Preparation) CheckSession(preparation.Cleanup, preparation.ActiveProcessCount, preparation.Stage);
        foreach (var suite in trace.Suites)
        {
            string label = $"{suite.Phase}_{suite.Index}";
            if (suite.WorkerJoined != true) errors.Add(label + ":worker_not_joined");
            if (suite.RenderPipeStartAttempted && !suite.RenderPipeClosed) errors.Add(label + ":render_pipe_close_unknown");
            CheckSession(suite.Cleanup, suite.ActiveProcessCount, label);
        }
        return errors;

        void CheckSession(BlenderProcessCleanup? session, int? active, string label)
        {
            if (session is null) { errors.Add(label + ":session_cleanup_unknown"); return; }
            if (!session.StartAttempted) return;
            if (!session.StartReturned) errors.Add(label + ":session_start_unknown");
            else
            {
                if (!session.CompletionObserved) errors.Add(label + ":completion_unconfirmed");
                if (active != 0) errors.Add(label + ":active_processes_not_zero");
                if (session.TerminationAttempted && !session.TerminationSucceeded) errors.Add(label + ":termination_failed");
                if (!session.SessionDisposed) errors.Add(label + ":session_dispose_unconfirmed");
            }
        }
    }

    private sealed class StopWatch : IDisposable
    {
        private readonly Process parent;
        private readonly EventWaitHandle stop;
        private readonly RegisteredWaitHandle wait;
        private readonly EventHandler exited;
        internal StopWatch(int pid, string name, Action cancel)
        {
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The GCU CPU worker requires Windows.");
            parent = Process.GetProcessById(pid);
            try
            {
                stop = EventWaitHandle.OpenExisting(name);
                exited = (_, _) => cancel();
                parent.EnableRaisingEvents = true;
                parent.Exited += exited;
                wait = ThreadPool.RegisterWaitForSingleObject(stop, (_, _) => cancel(), null, Timeout.Infinite, true);
                if (parent.HasExited || stop.WaitOne(0)) cancel();
            }
            catch { wait?.Unregister(null); stop?.Dispose(); parent.Dispose(); throw; }
        }
        public void Dispose()
        {
            wait.Unregister(null);
            parent.Exited -= exited;
            stop.Dispose();
            parent.Dispose();
        }
    }
}
