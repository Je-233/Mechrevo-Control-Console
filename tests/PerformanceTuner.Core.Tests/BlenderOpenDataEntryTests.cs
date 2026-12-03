using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderOpenDataEntryTests
{
    private const string CaptureFlag = "--capture-blender-cpu-reference";
    private const string TelemetryCheckFlag = "--capture-blender-cpu-telemetry-check";
    private const string ProfileFlag = "--confirmed-profile";
    private const string SuccessStatusLine = "采集状态: capture_completed";

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(BlenderGaming75EntryRecordsPolicyBeforePreparationFailure), BlenderGaming75EntryRecordsPolicyBeforePreparationFailure),
        (nameof(BlenderGaming75RequiresNineSceneTimingsBeforePublishingSuccess), BlenderGaming75RequiresNineSceneTimingsBeforePublishingSuccess),
        (nameof(BlenderGaming75EntryEarlyRejectionKeepsSelectedPolicy), BlenderGaming75EntryEarlyRejectionKeepsSelectedPolicy),
        (nameof(BlenderReferenceAndStageEntriesKeepLegacyPolicy), BlenderReferenceAndStageEntriesKeepLegacyPolicy),
        (nameof(BlenderCaptureEntryPersistsNestedCaptureException), BlenderCaptureEntryPersistsNestedCaptureException),
        (nameof(BlenderCaptureEntryRequiresExactArgumentsBeforeEffects), BlenderCaptureEntryRequiresExactArgumentsBeforeEffects),
        (nameof(BlenderCaptureEntryWritesUniqueWorkspaceEvidenceAndProfileMetadata), BlenderCaptureEntryWritesUniqueWorkspaceEvidenceAndProfileMetadata),
        (nameof(BlenderCaptureEntryCompletedManifestIncludesPinnedLauncherUrl), BlenderCaptureEntryCompletedManifestIncludesPinnedLauncherUrl),
        (nameof(BlenderCaptureEntryRetainsIncompleteEvidenceWithoutSummary), BlenderCaptureEntryRetainsIncompleteEvidenceWithoutSummary),
        (nameof(BlenderCaptureEntryManifestFailureDoesNotLeaveSuccessLog), BlenderCaptureEntryManifestFailureDoesNotLeaveSuccessLog),
        (nameof(BlenderCaptureEntryLogFlushFailureDoesNotPublishSuccess), BlenderCaptureEntryLogFlushFailureDoesNotPublishSuccess),
        (nameof(BlenderCaptureEntryReportsPerSuiteTemperatureSummaries), BlenderCaptureEntryReportsPerSuiteTemperatureSummaries),
        (nameof(BlenderCaptureEntryRejectsReparseResultsPathBeforeCapture), BlenderCaptureEntryRejectsReparseResultsPathBeforeCapture),
        (nameof(BlenderCaptureEntryRejectsLinkedCalibrationBeforeCreatingResults), BlenderCaptureEntryRejectsLinkedCalibrationBeforeCreatingResults),
        (nameof(BlenderCaptureEntryRejectsArchiveBeforeCreatingResults), BlenderCaptureEntryRejectsArchiveBeforeCreatingResults),
        (nameof(BlenderCaptureEntryDoesNotOverwriteManifestStagingCollision), BlenderCaptureEntryDoesNotOverwriteManifestStagingCollision),
        (nameof(BlenderCaptureEntryDoesNotOverwriteEvidenceOnLogCollision), BlenderCaptureEntryDoesNotOverwriteEvidenceOnLogCollision),
        (nameof(BlenderTelemetryCheckPublishesOneDiagnosticOnly), BlenderTelemetryCheckPublishesOneDiagnosticOnly),
        (nameof(BlenderTelemetryCheckKeepsPartialEvidence), BlenderTelemetryCheckKeepsPartialEvidence),
        (nameof(BlenderTelemetryCheckRejectsInvalidArgumentsBeforeEffects), BlenderTelemetryCheckRejectsInvalidArgumentsBeforeEffects)
    ];


    private static void BlenderGaming75EntryRecordsPolicyBeforePreparationFailure()
    {
        string calibration = Calibration(Workspace());
        Directory.CreateDirectory(calibration);
        BlenderOpenDataCaptureTrace? completed = null;
        string? manifestPath = null;
        BlenderThermalPolicy? policyAtCapture = null;
        var settings = new GamePl1SettingsEvidence(
            new("before", DateTimeOffset.UnixEpoch, new("game-profile-1", new(80, 80, 165)), new(80, 80, 165)),
            new("applied", DateTimeOffset.UnixEpoch, new("game-profile-1", new(75, 80, 165)), new(75, 80, 165)));
        int captures = 0;
        var runId = Guid.NewGuid();
        var captureId = Guid.NewGuid();
        int exit = BlenderOpenDataCaptureEntry.RunGaming75(runId, captureId, settings,
            (trace, path) => { completed = trace; manifestPath = path; }, CancellationToken.None, calibration,
            (trace, _, _, _) =>
            {
                captures++;
                policyAtCapture = trace.ThermalPolicy;
                TestAssert.Equal(OperatingMode.Gaming, trace.StageContext!.Mode);
                TestAssert.Equal(75d, trace.StageContext.RequestedPowerLimitW);
                TestAssert.Equal(settings, trace.StageContext.SettingsEvidence);
                throw new IOException("Synthetic preparation failure before temperature open.");
            }, _ => false);
        TestAssert.Equal(1, exit);
        TestAssert.Equal(1, captures);
        TestAssert.Equal("gaming75-sustained-v1", policyAtCapture?.Version);
        TestAssert.True(completed!.StageContext!.ScoreClock);
        TestAssert.Equal(BlenderCpuStage.ScoreClockWorkloadId, completed.StageContext.WorkloadId);
        TestAssert.Equal(runId, completed.StageContext.RunId);
        TestAssert.Equal(captureId, completed.CaptureId);
        TestAssert.True(completed!.TemperatureOpen is null && completed.Suites.Count == 0);
        TestAssert.True(completed.Errors.Any(e => e.Contains("Synthetic preparation failure", StringComparison.Ordinal)));
        TestAssert.Equal("gaming75-sustained-v1", completed.ThermalPolicy?.Version);
        using var json = JsonDocument.Parse(File.ReadAllText(manifestPath!));
        TestAssert.Equal("gaming75-sustained-v1", json.RootElement.GetProperty("captureTrace").GetProperty("thermalPolicy").GetProperty("version").GetString());
        TestAssert.True(completed.Summary is null);
    }

    private static void BlenderGaming75RequiresNineSceneTimingsBeforePublishingSuccess()
    {
        string calibration = Calibration(Workspace());
        Directory.CreateDirectory(calibration);
        var settings = new GamePl1SettingsEvidence(
            new("before", DateTimeOffset.UnixEpoch, new("profile-1", new(80,80,165)), new(80,80,165)),
            new("applied", DateTimeOffset.UnixEpoch, new("profile-1", new(75,80,165)), new(75,80,165)));
        BlenderOpenDataCaptureTrace? saved = null;
        string? manifest = null;
        int exit = BlenderOpenDataCaptureEntry.RunGaming75(Guid.NewGuid(), Guid.NewGuid(), settings,
            (trace, path) => (saved, manifest) = (trace, path), default, calibration,
            (trace, _, resultDir, _) =>
            {
                PopulateCompleteTrace(trace, resultDir);
                return Task.CompletedTask;
            }, _ => false);
        TestAssert.Equal(1, exit);
        TestAssert.Equal("capture_incomplete", saved!.Status);
        TestAssert.True(saved.Summary is null && saved.Suites.Count == 7);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(manifest!));
        var published = doc.RootElement.GetProperty("captureTrace");
        TestAssert.Equal(JsonValueKind.Null, published.GetProperty("summary").ValueKind);
        var errors = published.GetProperty("errors").EnumerateArray().Select(e => e.GetString()!).ToArray();
        foreach (int index in Enumerable.Range(1, 3))
            foreach (string scene in new[] { "monster", "junkshop", "classroom" })
                TestAssert.True(errors.Any(line => line.Contains($"scoring/{index}/{scene}", StringComparison.Ordinal)));
    }

    private static void BlenderGaming75EntryEarlyRejectionKeepsSelectedPolicy()
    {
        string calibration = Calibration(Workspace());
        Directory.CreateDirectory(calibration);
        BlenderOpenDataCaptureTrace? completed = null;
        int captures = 0;
        var settings = new GamePl1SettingsEvidence(
            new("before", DateTimeOffset.UnixEpoch, null, null),
            new("applied", DateTimeOffset.UnixEpoch, null, null));
        int exit = BlenderOpenDataCaptureEntry.RunGaming75(Guid.NewGuid(), Guid.NewGuid(), settings,
            (trace, _) => completed = trace, CancellationToken.None, calibration,
            (_, _, _, _) => { captures++; return Task.CompletedTask; }, path => path == calibration);
        TestAssert.Equal(1, exit);
        TestAssert.Equal(0, captures);
        TestAssert.Equal("gaming75-sustained-v1", completed!.ThermalPolicy?.Version);
        TestAssert.True(completed.Suites.Count == 0 && completed.Summary is null);
        TestAssert.True(!Directory.Exists(Path.Combine(Path.GetFullPath(Path.Combine(calibration, "..", "..", "..")), ".tools", "blender", "results")));
    }

    private static void BlenderReferenceAndStageEntriesKeepLegacyPolicy()
    {
        foreach (bool stage in new[] { false, true })
        {
            string calibration = Calibration(Workspace());
            Directory.CreateDirectory(calibration);
            BlenderOpenDataCaptureTrace? captured = null;
            string[] args = stage
                ? ["--capture-blender-cpu-stage", "--run-id", Guid.NewGuid().ToString("D"),
                    "--mode", "Gaming", "--cpu-power-w", "75", "--stage", "scan", "--measurement-index", "1"]
                : ValidArgs("游戏");
            int exit = BlenderOpenDataCaptureEntry.Run(args, calibration,
                (trace, _, _, _) => { captured = trace; throw new IOException("Synthetic stop before any hardware."); },
                Guid.NewGuid, _ => false);
            TestAssert.Equal(1, exit);
            TestAssert.Equal("legacy-instant-v1", captured!.ThermalPolicy?.Version);
            TestAssert.Equal(85, captured.ThermalPolicy!.InstantStopTemperatureCelsius);
            TestAssert.True(captured.ThermalPolicy.SustainedDurationMilliseconds is null);
        }
    }

    private static void BlenderCaptureEntryPersistsNestedCaptureException()
    {
        string calibration = Calibration(Workspace());
        Directory.CreateDirectory(calibration);
        string? resultDirectory = null;
        int status = BlenderOpenDataCaptureEntry.Run(ValidArgs(), calibration,
            (_, _, directory, _) =>
            {
                resultDirectory = directory;
                try { throw new System.Security.Authentication.AuthenticationException("Fixture inner TLS detail."); }
                catch (Exception inner) { throw new HttpRequestException("Fixture entry SSL failure.", inner); }
            }, Guid.NewGuid, _ => false);

        TestAssert.Equal(1, status);
        TestAssert.True(resultDirectory is not null);
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(resultDirectory!, BlenderOpenDataCaptureLog.ManifestFileName)));
        var trace = manifest.RootElement.GetProperty("captureTrace");
        TestAssert.Equal("capture_incomplete", trace.GetProperty("status").GetString());
        TestAssert.Equal(JsonValueKind.Null, trace.GetProperty("summary").ValueKind);
        string error = trace.GetProperty("errors").EnumerateArray().Select(item => item.GetString()!)
            .Single(item => item.Contains("Fixture entry SSL failure.", StringComparison.Ordinal));
        TestAssert.True(error.Contains("System.Security.Authentication.AuthenticationException: Fixture inner TLS detail.", StringComparison.Ordinal));
        TestAssert.True(error.Contains(nameof(BlenderCaptureEntryPersistsNestedCaptureException), StringComparison.Ordinal));
        TestAssert.True(error.Contains("BlenderOpenDataCaptureEntry.RunValidated", StringComparison.Ordinal));
        TestAssert.True(File.ReadAllText(Path.Combine(resultDirectory!, BlenderOpenDataCaptureLog.LogFileName)).Contains(error, StringComparison.Ordinal));
    }

    private static string[] ValidArgs(string profile = "Operator supplied mode") =>
        [CaptureFlag, ProfileFlag, profile];

    private static string Workspace() =>
        TestData.WorkspacePath(Path.Combine(".test-data", "blender-entry", Guid.NewGuid().ToString("N")));

    private static string Calibration(string workspace) =>
        Path.Combine(workspace, ".tools", "main-measurement-2026-11-20", "cpu-calibration");

    private static void BlenderCaptureEntryRejectsArchiveBeforeCreatingResults()
    {
        string workspace = Path.Combine(TestData.WorkspacePath("."), "Archive", Guid.NewGuid().ToString("N"));
        int exit = BlenderOpenDataCaptureEntry.Run(ValidArgs(), Calibration(workspace),
            (_, _, _, _) => throw new InvalidOperationException("Archive reached capture."),
            () => throw new InvalidOperationException("Archive requested an ID."),
            _ => throw new InvalidOperationException("Archive reached filesystem inspection."));
        TestAssert.Equal(1, exit);
        TestAssert.True(!Directory.Exists(workspace));
    }

    private static string TelemetryCheckCalibration() => Calibration(Workspace());

    private static string[] TelemetryCheckArgs(Guid runId) =>
        [TelemetryCheckFlag, "--run-id", runId.ToString("D"), ProfileFlag, "办公"];

    private static void BlenderTelemetryCheckPublishesOneDiagnosticOnly()
    {
        var id = Guid.NewGuid();
        string calibration = TelemetryCheckCalibration();
        Directory.CreateDirectory(calibration);
        string? result = null;
        int exit = BlenderOpenDataCaptureEntry.Run(TelemetryCheckArgs(id), calibration,
            (trace, workspace, directory, _) =>
            {
                TestAssert.Equal(Path.Combine(workspace, ".tools", "blender", "results", $"blender-cpu-telemetry-{id:N}"), directory);
                TestAssert.Equal("办公", trace.ConfirmedProfile);
                TestAssert.Equal(id, trace.TelemetryCheckRunId);
                result = directory;
                PopulateCompleteTrace(trace, directory, telemetryCheck: true, renderTelemetry: true);
                return Task.CompletedTask;
            }, () => throw new InvalidOperationException("The supplied ID must choose the directory."), _ => false);

        TestAssert.Equal(0, exit);
        var path = Path.Combine(result!, BlenderOpenDataCaptureLog.ManifestFileName);
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(path));
        var recorded = manifest.RootElement.GetProperty("captureTrace");
        TestAssert.Equal(id, recorded.GetProperty("telemetryCheckRunId").GetGuid());
        TestAssert.Equal("single_suite_diagnostic_completed", recorded.GetProperty("status").GetString());
        TestAssert.Equal(JsonValueKind.Null, recorded.GetProperty("summary").ValueKind);
        TestAssert.True(!recorded.TryGetProperty("stageContext", out _));
        TestAssert.Equal(6, manifest.RootElement.GetProperty("evidenceFiles").GetArrayLength());
        TestAssert.Equal("diagnostic", recorded.GetProperty("suites").EnumerateArray().Single().GetProperty("phase").GetString());
        TestAssert.True(File.ReadAllText(Path.Combine(result!, BlenderOpenDataCaptureLog.LogFileName))
            .Contains(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), StringComparison.Ordinal));

        var existing = File.ReadAllBytes(path);
        exit = BlenderOpenDataCaptureEntry.Run(TelemetryCheckArgs(id), calibration,
            (_, _, _, _) => throw new InvalidOperationException("Must not recapture into the same directory."), Guid.NewGuid, _ => false);
        TestAssert.Equal(1, exit);
        TestAssert.True(existing.SequenceEqual(File.ReadAllBytes(path)));
    }

    private static void BlenderTelemetryCheckKeepsPartialEvidence()
    {
        string calibration = TelemetryCheckCalibration();
        Directory.CreateDirectory(calibration);
        foreach (string problem in new[] { "missing-window", "missing-stream", "cancelled" })
        {
            var id = Guid.NewGuid();
            string? result = null;
            int exit = BlenderOpenDataCaptureEntry.Run(TelemetryCheckArgs(id), calibration,
                (trace, _, directory, _) =>
                {
                    TestAssert.Equal(id, trace.TelemetryCheckRunId);
                    result = directory;
                    PopulateCompleteTrace(trace, directory, telemetryCheck: true, renderTelemetry: true);
                    var suite = trace.Suites.Single();
                    if (problem == "missing-window") suite.RenderWindows!.RemoveAt(2);
                    else if (problem == "missing-stream") File.Delete(suite.StandardErrorPath);
                    else trace.Cancelled = true;
                    return Task.CompletedTask;
                }, Guid.NewGuid, _ => false);

            TestAssert.Equal(1, exit);
            using var manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(result!, BlenderOpenDataCaptureLog.ManifestFileName)));
            var recorded = manifest.RootElement.GetProperty("captureTrace");
            TestAssert.Equal(id, recorded.GetProperty("telemetryCheckRunId").GetGuid());
            TestAssert.Equal("capture_incomplete", recorded.GetProperty("status").GetString());
            TestAssert.Equal(JsonValueKind.Null, recorded.GetProperty("summary").ValueKind);
            TestAssert.Equal(problem == "missing-window" ? 2 : 3,
                recorded.GetProperty("suites")[0].GetProperty("renderWindows").GetArrayLength());
            TestAssert.Equal(6, manifest.RootElement.GetProperty("evidenceFiles").GetArrayLength());
        }
    }

    private static void BlenderTelemetryCheckRejectsInvalidArgumentsBeforeEffects()
    {
        string calibration = TelemetryCheckCalibration();
        var id = Guid.NewGuid();
        foreach (string[] args in new[]
        {
            TelemetryCheckArgs(Guid.Empty),
            new[] { TelemetryCheckFlag, "--run-id", id.ToString("N"), ProfileFlag, "办公" },
            new[] { TelemetryCheckFlag, "--run-id", id.ToString("D"), ProfileFlag, "游戏" },
            [.. TelemetryCheckArgs(id), CaptureFlag],
        })
        {
            int exit = BlenderOpenDataCaptureEntry.Run(args, calibration,
                (_, _, _, _) => throw new InvalidOperationException("Capture must not be called."),
                () => throw new InvalidOperationException("ID generator must not be called."),
                _ => throw new InvalidOperationException("Path must not be checked."));
            TestAssert.Equal(2, exit);
        }
    }

    private static void BlenderCaptureEntryRequiresExactArgumentsBeforeEffects()
    {
        var workspace = Workspace();
        var calibration = Calibration(workspace);
        string[][] invalid =
        [
            [],
            [CaptureFlag],
            [CaptureFlag, "Operator supplied mode"],
            [ProfileFlag, "Operator supplied mode", CaptureFlag],
            [CaptureFlag, ProfileFlag, ""],
            [CaptureFlag, ProfileFlag, "   "],
            [CaptureFlag, ProfileFlag, "Operator supplied mode", "extra"],
            [CaptureFlag, ProfileFlag, "Operator supplied mode", CaptureFlag],
            [CaptureFlag, ProfileFlag, "Operator supplied mode", ProfileFlag]
        ];
        int captures = 0, idRequests = 0, pathChecks = 0;

        foreach (string[] args in invalid)
        {
            int exitCode = BlenderOpenDataCaptureEntry.Run(args, calibration,
                (_, _, _, _) => { captures++; return Task.CompletedTask; },
                () => { idRequests++; return Guid.NewGuid(); },
                _ => { pathChecks++; return false; });
            TestAssert.Equal(2, exitCode);
        }

        TestAssert.Equal(0, captures);
        TestAssert.Equal(0, idRequests);
        TestAssert.Equal(0, pathChecks);
        TestAssert.True(!Directory.Exists(workspace));
    }

    private static void BlenderCaptureEntryWritesUniqueWorkspaceEvidenceAndProfileMetadata()
    {
        var workspace = Workspace();
        string calibration = Calibration(workspace);
        Directory.CreateDirectory(calibration);
        Guid[] ids =
        [
            Guid.Parse("00000001000200030000000000000001"),
            Guid.Parse("00000001000200030000000000000002")
        ];
        int nextId = 0;
        string? firstRun = null;
        string? secondRun = null;
        var labels = new[] { "OEM profile label A", "OEM profile label B" };

        for (int run = 0; run < ids.Length; run++)
        {
            string profile = labels[run];
            var status = BlenderOpenDataCaptureEntry.Run(ValidArgs(profile), calibration,
                (trace, actualWorkspace, resultDirectory, _) =>
                {
                    TestAssert.Equal(Path.GetFullPath(workspace), actualWorkspace);
                    TestAssert.Equal(profile, trace.ConfirmedProfile);
                    TestAssert.Equal(Path.Combine(workspace, ".tools", "blender", "results",
                        BlenderOpenDataCaptureEntry.ResultDirectoryName(ids[run])), resultDirectory);
                    PopulateCompleteTrace(trace, resultDirectory);
                    if (run == 0) firstRun = resultDirectory;
                    else secondRun = resultDirectory;
                    return Task.CompletedTask;
                },
                () => ids[nextId++],
                _ => false);
            TestAssert.Equal(0, status);
        }

        TestAssert.Equal(2, nextId);
        TestAssert.True(firstRun is not null && secondRun is not null && firstRun != secondRun);
        string resultsRoot = Path.Combine(workspace, ".tools", "blender", "results");
        TestAssert.True(Path.GetFullPath(firstRun!).StartsWith(Path.GetFullPath(resultsRoot) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        TestAssert.True(Path.GetFullPath(secondRun!).StartsWith(Path.GetFullPath(resultsRoot) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));

        foreach (string runDirectory in new[] { firstRun!, secondRun! })
        {
            string manifestPath = Path.Combine(runDirectory, BlenderOpenDataCaptureLog.ManifestFileName);
            string logPath = Path.Combine(runDirectory, BlenderOpenDataCaptureLog.LogFileName);
            TestAssert.True(File.Exists(manifestPath) && File.Exists(logPath));
            var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath)).RootElement;
            TestAssert.Equal(BlenderOpenDataCaptureLog.OfficialQueryUrl,
                manifest.GetProperty("officialQueryUrl").GetString());
            string profile = labels[runDirectory == firstRun ? 0 : 1];
            TestAssert.Equal("capture_completed", manifest.GetProperty("captureTrace").GetProperty("status").GetString());
            TestAssert.Equal(profile,
                manifest.GetProperty("captureTrace").GetProperty("confirmedProfile").GetString());
            string log = File.ReadAllText(logPath);
            TestAssert.True(log.Contains(profile, StringComparison.Ordinal));
            TestAssert.True(log.Contains("not independently verified", StringComparison.OrdinalIgnoreCase));
            TestAssert.True(log.Contains(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(manifestPath))), StringComparison.Ordinal));
            TestAssert.True(log.Contains("suite-scoring-1.stdout.json", StringComparison.Ordinal));
            TestAssert.True(log.Contains(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("stdout scoring 1\n"))), StringComparison.Ordinal));
            TestAssert.True(log.Contains("derived index; excluded from its own hash list", StringComparison.Ordinal));
        }

        TestAssert.Equal(2, Directory.EnumerateDirectories(resultsRoot).Count());
    }

    private static void BlenderCaptureEntryCompletedManifestIncludesPinnedLauncherUrl()
    {
        string workspace = Workspace();
        string calibration = Calibration(workspace);
        Directory.CreateDirectory(calibration);
        string? resultDirectory = null;

        int exitCode = BlenderOpenDataCaptureEntry.Run(ValidArgs(), calibration,
            (trace, _, directory, _) =>
            {
                resultDirectory = directory;
                PopulateCompleteTrace(trace, directory);
                return Task.CompletedTask;
            },
            () => Guid.Parse("00000001000200030000000000000005"),
            _ => false);

        TestAssert.Equal(0, exitCode);
        TestAssert.True(resultDirectory is not null);
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(resultDirectory!, BlenderOpenDataCaptureLog.ManifestFileName)));
        TestAssert.Equal("", manifest.RootElement.GetProperty("launcherUrl").GetString());
        TestAssert.Equal("3.3.0+b52.1", manifest.RootElement.GetProperty("captureTrace").GetProperty("launcher").GetProperty("version").GetString());
    }

    private static void BlenderCaptureEntryRetainsIncompleteEvidenceWithoutSummary()
    {
        var workspace = Workspace();
        string calibration = Calibration(workspace);
        Directory.CreateDirectory(calibration);
        BlenderOpenDataCaptureTrace? captured = null;
        string? rawPath = null;

        int exitCode = BlenderOpenDataCaptureEntry.Run(ValidArgs(), calibration,
            (trace, _, resultDirectory, _) =>
            {
                captured = trace;
                trace.StartedUtc = DateTimeOffset.UtcNow;
                trace.EndedUtc = trace.StartedUtc;
                trace.Status = "capture_incomplete";
                trace.Errors.Add("fixture_stop_before_suite_completion");
                var suite = new BlenderOpenDataSuiteTrace
                {
                    Phase = "warmup",
                    Index = 1,
                    Status = "incomplete",
                    StandardOutputPath = Path.Combine(resultDirectory, "suite-warmup-1.stdout.json"),
                    StandardErrorPath = Path.Combine(resultDirectory, "suite-warmup-1.stderr.txt")
                };
                rawPath = suite.StandardOutputPath;
                File.WriteAllBytes(suite.StandardOutputPath, "partial stdout\r\n"u8.ToArray());
                trace.Suites.Add(suite);
                return Task.CompletedTask;
            },
            () => Guid.Parse("00000001000200030000000000000003"),
            _ => false);

        TestAssert.Equal(1, exitCode);
        TestAssert.True(captured is not null && captured.Summary is null && captured.Status == "capture_incomplete");
        TestAssert.True(rawPath is not null && File.ReadAllBytes(rawPath).SequenceEqual("partial stdout\r\n"u8.ToArray()));
        string runDirectory = Path.GetDirectoryName(rawPath!)!;
        var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(runDirectory, BlenderOpenDataCaptureLog.ManifestFileName))).RootElement;
        TestAssert.Equal("capture_incomplete", manifest.GetProperty("captureTrace").GetProperty("status").GetString());
        string log = File.ReadAllText(Path.Combine(runDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(log.Contains("capture_incomplete", StringComparison.Ordinal));
        TestAssert.True(log.Contains("suite-warmup-1.stdout.json", StringComparison.Ordinal));
        TestAssert.True(log.Contains("suite-warmup-1.stderr.txt", StringComparison.Ordinal));
    }

    private static void BlenderCaptureEntryManifestFailureDoesNotLeaveSuccessLog()
    {
        string workspace = Workspace();
        string resultDirectory = Path.Combine(workspace, "results", "manifest-failure");
        Directory.CreateDirectory(resultDirectory);
        var trace = new BlenderOpenDataCaptureTrace();
        PopulateCompleteTrace(trace, resultDirectory);
        string manifestPath = Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.ManifestFileName);
        int manifestCreateAttempts = 0;
        bool written = BlenderOpenDataCaptureLog.Write(trace, resultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 0, 1, 1), path =>
            {
                if (path == manifestPath || path == manifestPath + ".pending")
                {
                    manifestCreateAttempts++;
                    throw new IOException("injected_manifest_create_failure");
                }
                return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            });

        TestAssert.Equal(1, manifestCreateAttempts);
        TestAssert.True(!written);
        TestAssert.True(trace.Status == "capture_incomplete" && trace.Summary is null);
        TestAssert.True(trace.Errors.Contains("manifest_write_failed: IOException: injected_manifest_create_failure"));
        TestAssert.True(!File.Exists(manifestPath));
        TestAssert.Equal("stdout warmup 1\n", File.ReadAllText(trace.Suites[0].StandardOutputPath));
        string logPath = Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.LogFileName);
        if (File.Exists(logPath) && File.ReadLines(logPath).Contains(SuccessStatusLine))
            throw new InvalidOperationException("Manifest creation failed, but the persisted log reports capture_completed.");
    }

    private static void BlenderCaptureEntryLogFlushFailureDoesNotPublishSuccess()
    {
        string resultDirectory = Path.Combine(Workspace(), "results", "log-flush-failure");
        Directory.CreateDirectory(resultDirectory);
        var trace = new BlenderOpenDataCaptureTrace();
        PopulateCompleteTrace(trace, resultDirectory);
        string manifestPath = Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.ManifestFileName);
        string logPath = Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.LogFileName);
        bool manifestVisibleAtFlush = false;
        string? logAtFlush = null;

        bool written = BlenderOpenDataCaptureLog.Write(trace, resultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 0, 1, 1), path => path == logPath
                ? new FailingLogFlushStream(path, () =>
                {
                    manifestVisibleAtFlush = File.Exists(manifestPath);
                    using var reader = new StreamReader(new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
                    logAtFlush = reader.ReadToEnd();
                })
                : new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read));

        TestAssert.True(!written);
        TestAssert.True(trace.Status == "capture_incomplete" && trace.Summary is null);
        TestAssert.True(trace.Errors.Contains("text_log_write_failed: IOException: injected_log_flush_failure"));
        TestAssert.True(!string.IsNullOrEmpty(logAtFlush));
        bool logClaimsSuccess = logAtFlush!.Contains(SuccessStatusLine, StringComparison.Ordinal);
        if (manifestVisibleAtFlush || logClaimsSuccess)
            throw new InvalidOperationException($"At log flush: canonical manifest visible = {manifestVisibleAtFlush}; log reports capture_completed = {logClaimsSuccess}.");
        TestAssert.True(!File.Exists(manifestPath));
        TestAssert.True(!File.Exists(logPath) || !File.ReadLines(logPath).Contains(SuccessStatusLine));
        TestAssert.Equal("stdout warmup 1\n", File.ReadAllText(trace.Suites[0].StandardOutputPath));
    }

    private sealed class FailingLogFlushStream(string path, Action beforeFailure)
        : FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)
    {
        public override void Flush(bool flushToDisk)
        {
            base.Flush(flushToDisk: false);
            if (!flushToDisk) return;
            beforeFailure();
            throw new IOException("injected_log_flush_failure");
        }
    }

    private static void BlenderCaptureEntryReportsPerSuiteTemperatureSummaries()
    {
        string workspace = Workspace();
        string resultDirectory = Path.Combine(workspace, "results", "temperature-summary");
        Directory.CreateDirectory(resultDirectory);
        var trace = new BlenderOpenDataCaptureTrace();
        PopulateCompleteTrace(trace, resultDirectory);

        foreach (var (suite, index) in trace.Suites.Select((suite, index) => (suite, index)))
        {
            suite.TemperatureChecks.Add(new(true, null, null, 100, 40, 60 + index));
            suite.TemperatureChecks.Add(new(true, null, null, 100, 30, 70 + index));
            suite.TemperatureChecks.Add(new(false, "ignored failed sample", null, 100, 1, 99));
            suite.TemperatureChecks.Add(new(true, null, null, 100, null, null));
        }

        bool written = BlenderOpenDataCaptureLog.Write(trace, resultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 0, 1, 1));

        TestAssert.True(written);
        string manifestPath = Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.ManifestFileName);
        var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath)).RootElement;
        var suites = manifest.GetProperty("captureTrace").GetProperty("suites").EnumerateArray().ToArray();
        string log = File.ReadAllText(Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        for (int index = 0; index < trace.Suites.Count; index++)
        {
            var suite = trace.Suites[index];
            TestAssert.Equal(4, suite.TemperatureChecks.Count);
            TestAssert.Equal(65d + index, suite.MeanTemperatureCelsius);
            TestAssert.Equal(70 + index, suite.MaximumTemperatureCelsius);
            TestAssert.Equal(65d + index, suites[index].GetProperty("meanTemperatureCelsius").GetDouble());
            TestAssert.Equal(70 + index, suites[index].GetProperty("maximumTemperatureCelsius").GetInt32());
            TestAssert.True(log.Contains(FormattableString.Invariant($"DTS 平均温度={65 + index:F2}°C; 最高温度={70 + index}°C"), StringComparison.Ordinal));
        }
    }

    private static void BlenderCaptureEntryRejectsReparseResultsPathBeforeCapture()
    {
        var workspace = Workspace();
        string calibration = Calibration(workspace);
        Directory.CreateDirectory(calibration);
        string resultsRoot = Path.Combine(workspace, ".tools", "blender", "results");
        int captures = 0, ids = 0;

        int exitCode = BlenderOpenDataCaptureEntry.Run(ValidArgs(), calibration,
            (_, _, _, _) => { captures++; return Task.CompletedTask; },
            () => { ids++; return Guid.NewGuid(); },
            path => string.Equals(Path.GetFullPath(path), Path.GetFullPath(resultsRoot), StringComparison.OrdinalIgnoreCase));

        TestAssert.Equal(1, exitCode);
        TestAssert.Equal(0, captures);
        TestAssert.Equal(0, ids);
        TestAssert.True(!Directory.Exists(resultsRoot));
    }

    private static void BlenderCaptureEntryRejectsLinkedCalibrationBeforeCreatingResults()
    {
        string workspace = Workspace();
        string calibration = Calibration(workspace);
        Directory.CreateDirectory(calibration);
        int exit = BlenderOpenDataCaptureEntry.Run(ValidArgs(), calibration,
            (_, _, _, _) => throw new InvalidOperationException("Linked calibration must not reach capture."),
            () => throw new InvalidOperationException("Linked calibration must not request an ID."),
            path => path == Path.GetDirectoryName(calibration));
        TestAssert.Equal(1, exit);
        TestAssert.True(!Directory.Exists(Path.Combine(workspace, ".tools", "blender", "results")));
    }

    private static void BlenderCaptureEntryDoesNotOverwriteEvidenceOnLogCollision()
    {
        var workspace = Workspace();
        string calibration = Calibration(workspace);
        Directory.CreateDirectory(calibration);
        var id = Guid.Parse("00000001000200030000000000000004");
        string runDirectory = Path.Combine(workspace, ".tools", "blender", "results", BlenderOpenDataCaptureEntry.ResultDirectoryName(id));
        BlenderOpenDataCaptureTrace? captured = null;
        string? rawPath = null;

        int exitCode = BlenderOpenDataCaptureEntry.Run(ValidArgs(), calibration,
            (trace, _, resultDirectory, _) =>
            {
                captured = trace;
                PopulateCompleteTrace(trace, resultDirectory);
                rawPath = trace.Suites.Single(suite => suite.Phase == "scoring" && suite.Index == 1).StandardOutputPath;
                File.WriteAllText(Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.LogFileName), "preexisting evidence");
                return Task.CompletedTask;
            },
            () => id,
            _ => false);

        TestAssert.Equal(1, exitCode);
        TestAssert.True(captured is not null && captured.Status == "capture_incomplete" && captured.Summary is null);
        TestAssert.True(Directory.Exists(runDirectory));
        TestAssert.Equal("preexisting evidence", File.ReadAllText(Path.Combine(runDirectory, BlenderOpenDataCaptureLog.LogFileName)));
        TestAssert.True(rawPath is not null && File.Exists(rawPath));
    }

    private static void BlenderCaptureEntryDoesNotOverwriteManifestStagingCollision()
    {
        string resultDirectory = Path.Combine(Workspace(), "results", "manifest-staging-collision");
        Directory.CreateDirectory(resultDirectory);
        var trace = new BlenderOpenDataCaptureTrace();
        PopulateCompleteTrace(trace, resultDirectory);
        string pendingPath = Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.ManifestFileName + ".pending");
        File.WriteAllText(pendingPath, "preexisting staging evidence");

        bool written = BlenderOpenDataCaptureLog.Write(trace, resultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 0, 1, 1));

        TestAssert.True(!written);
        TestAssert.True(trace.Status == "capture_incomplete" && trace.Summary is null);
        TestAssert.Equal("preexisting staging evidence", File.ReadAllText(pendingPath));
        TestAssert.True(!File.Exists(Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        TestAssert.True(!File.Exists(Path.Combine(resultDirectory, BlenderOpenDataCaptureLog.LogFileName)));
        TestAssert.Equal("stdout warmup 1\n", File.ReadAllText(trace.Suites[0].StandardOutputPath));
    }

    private static void PopulateCompleteTrace(BlenderOpenDataCaptureTrace trace, string resultDirectory, bool telemetryCheck = false, bool renderTelemetry = false)
    {
        trace.StartedUtc = DateTimeOffset.UtcNow;
        trace.EndedUtc = trace.StartedUtc;
        trace.Status = telemetryCheck ? "single_suite_diagnostic_completed" : "capture_completed";
        trace.Launcher = new("fixture-launcher.exe", "3.3.0+b52.1", new string('a', 64), Path.Combine(resultDirectory, "cache"));
        trace.Blender = new(Path.Combine(resultDirectory, "cache", "blender.exe"), new string('b', 64));
        trace.Summary = telemetryCheck ? null : new(
            new Dictionary<string, BlenderScoreRange>
            {
                ["monster"] = new(10, 9, 11, 2),
                ["junkshop"] = new(20, 19, 21, 2),
                ["classroom"] = new(30, 29, 31, 2)
            },
            new(60, 57, 63, 6));

        foreach (var stage in new[] { "blender_download", "scenes_download" })
        {
            string stdout = Path.Combine(resultDirectory, $"preparation-{stage}.stdout.txt");
            string stderr = Path.Combine(resultDirectory, $"preparation-{stage}.stderr.txt");
            trace.Preparation.Add(new BlenderPreparationAttempt(stage, [], stdout, stderr,
                trace.StartedUtc, trace.EndedUtc, 0, 0, 0, 0, null));
            File.WriteAllText(stdout, $"stdout {stage}\n", new UTF8Encoding(false));
            File.WriteAllText(stderr, $"stderr {stage}\n", new UTF8Encoding(false));
        }

        foreach (var (phase, count) in telemetryCheck ? new[] { ("diagnostic", 1) } : new[] { ("warmup", 4), ("scoring", 3) })
        {
            for (int index = 1; index <= count; index++)
            {
                string prefix = $"suite-{phase}-{index}";
                var suite = new BlenderOpenDataSuiteTrace
                {
                    Phase = phase,
                    Index = index,
                    Status = "complete",
                    ExitCode = 0,
                    ActiveProcessCount = 0,
                    StandardOutputPath = Path.Combine(resultDirectory, prefix + ".stdout.json"),
                    StandardErrorPath = Path.Combine(resultDirectory, prefix + ".stderr.txt"),
                    TotalSamplesPerMinute = phase == "scoring" ? 60 : null
                };
                trace.Suites.Add(suite);
                File.WriteAllText(suite.StandardOutputPath, $"stdout {phase} {index}\n", new UTF8Encoding(false));
                File.WriteAllText(suite.StandardErrorPath, $"stderr {phase} {index}\n", new UTF8Encoding(false));
            }
        }
        if (telemetryCheck)
        {
            if (renderTelemetry)
                trace.RenderTelemetry = new()
                {
                    Launcher = trace.Launcher,
                    Script = new("local-render-call-v1", "main.py", [])
                };
            var suite = trace.Suites.Single();
            suite.RenderWindows = [];
            foreach (var scene in new[] { "monster", "junkshop", "classroom" })
            {
                var checksum = new string(scene[0], 64);
                suite.Scenes.Add(new(scene, "5.2.0", "launcher", "CPU", checksum, "fixture-cpu", 12, 12, 15, 30, 32));
                suite.RenderWindows.Add(new() { Scene = scene, SceneCacheKey = checksum, ScenePath = scene + ".blend", Status = "complete" });
            }
        }
    }
}
