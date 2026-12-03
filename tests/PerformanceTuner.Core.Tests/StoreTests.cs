using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class StoreTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
        new (string, Action)[]
        {
            (nameof(CurrentWorkspaceSettingsAndReportsRoundTrip), () => CurrentWorkspaceSettingsAndReportsRoundTrip().GetAwaiter().GetResult()),
            (nameof(RecoveryHistoryFindsUnreferencedRun), () => RecoveryHistoryFindsUnreferencedRun().GetAwaiter().GetResult()),
            (nameof(RecoveryHistoryWithoutSourceRequiresEmptyHistory), () => RecoveryHistoryWithoutSourceRequiresEmptyHistory().GetAwaiter().GetResult()),
            (nameof(RecoveryHistoryChecksRestoredAndNoWriteEvidence), () => RecoveryHistoryChecksRestoredAndNoWriteEvidence().GetAwaiter().GetResult()),
            (nameof(ReportInvalidationDoesNotBlockRestoredHistory), () => ReportInvalidationDoesNotBlockRestoredHistory().GetAwaiter().GetResult()),
            (nameof(RecoveryHistoryChecksLegacyTerminalReports), () => RecoveryHistoryChecksLegacyTerminalReports().GetAwaiter().GetResult()),
            (nameof(RecoveryHistoryChecksEnabledReferences), () => RecoveryHistoryChecksEnabledReferences().GetAwaiter().GetResult()),
            (nameof(RecoveryHistoryChecksCurrentFilesAndOrphanBackups), () => RecoveryHistoryChecksCurrentFilesAndOrphanBackups().GetAwaiter().GetResult()),
            (nameof(LegacyEnabledIntentStillFailsOrdinaryLoadAndSave), () => LegacyEnabledIntentStillFailsOrdinaryLoadAndSave().GetAwaiter().GetResult()),
            (nameof(ClearLegacyIntentPreservesParametersAndEvidenceBytes), () => ClearLegacyIntentPreservesParametersAndEvidenceBytes().GetAwaiter().GetResult()),
            (nameof(ClearOnlyRemovesTheSpecifiedLegacyMode), () => ClearOnlyRemovesTheSpecifiedLegacyMode().GetAwaiter().GetResult()),
            (nameof(ClearNullExactlyMatchesClosedWithoutWriting), () => ClearNullExactlyMatchesClosedWithoutWriting().GetAwaiter().GetResult()),
            (nameof(ClearMismatchedRunIdsNeverWrite), () => ClearMismatchedRunIdsNeverWrite().GetAwaiter().GetResult()),
            (nameof(ClearMissingAndPreCancelledNeverWrite), () => ClearMissingAndPreCancelledNeverWrite().GetAwaiter().GetResult()),
            (nameof(ClearRejectsInvalidArgumentsAndUnavailableSource), () => ClearRejectsInvalidArgumentsAndUnavailableSource().GetAwaiter().GetResult()),
            (nameof(ClearRejectsDamagedCurrentAndPreviousSettings), () => ClearRejectsDamagedCurrentAndPreviousSettings().GetAwaiter().GetResult()),
            (nameof(ClearClosedStillValidatesLegacyPreviousReferences), () => ClearClosedStillValidatesLegacyPreviousReferences().GetAwaiter().GetResult()),
            (nameof(ClearRejectsReportIdentityScopeAndMissingEvidence), () => ClearRejectsReportIdentityScopeAndMissingEvidence().GetAwaiter().GetResult()),
            (nameof(ClearRejectsParameterMismatches), () => ClearRejectsParameterMismatches().GetAwaiter().GetResult()),
            (nameof(ClearRejectsRecoveryIdentityScopeAndMissingEvidence), () => ClearRejectsRecoveryIdentityScopeAndMissingEvidence().GetAwaiter().GetResult()),
            (nameof(ClearRejectsDamagedOrUnknownReferencedDocuments), () => ClearRejectsDamagedOrUnknownReferencedDocuments().GetAwaiter().GetResult()),
            (nameof(ClearRejectsUnsafeRecoveryEvidence), () => ClearRejectsUnsafeRecoveryEvidence().GetAwaiter().GetResult()),
            (nameof(ClearValidatesOtherModesBeforeRemovingIntent), () => ClearValidatesOtherModesBeforeRemovingIntent().GetAwaiter().GetResult()),
            (nameof(ClearAllowsIneligibleV2WithoutRelaxingOrdinarySettings), () => ClearAllowsIneligibleV2WithoutRelaxingOrdinarySettings().GetAwaiter().GetResult()),
            (nameof(ClearObservesAChangedRunAsConflict), () => ClearObservesAChangedRunAsConflict().GetAwaiter().GetResult()),
            (nameof(ClearLockedSettingsIsNotSuccess), () => ClearLockedSettingsIsNotSuccess().GetAwaiter().GetResult()),
            (nameof(JsonPerformanceStoreForwardsClearIntent), () => JsonPerformanceStoreForwardsClearIntent().GetAwaiter().GetResult()),
            (nameof(MemoryClearPreservesFieldsAndExactlyMatchesExpected), () => MemoryClearPreservesFieldsAndExactlyMatchesExpected().GetAwaiter().GetResult()),
            (nameof(MemoryClearRespectsFailureCancellationAndSource), () => MemoryClearRespectsFailureCancellationAndSource().GetAwaiter().GetResult()),
            (nameof(ReportV1AndV2RemainReadableAndImmutable), () => ReportV1AndV2RemainReadableAndImmutable().GetAwaiter().GetResult()),
            (nameof(UnknownReportVersionsAreRejectedWithoutOverwrite), () => UnknownReportVersionsAreRejectedWithoutOverwrite().GetAwaiter().GetResult()),
            (nameof(SettingsAndRecoveryVersionTwoAreRejectedWithoutOverwrite), () => SettingsAndRecoveryVersionTwoAreRejectedWithoutOverwrite().GetAwaiter().GetResult()),
            (nameof(V2CompletedReportWithoutEvidenceIsCorrupt), () => V2CompletedReportWithoutEvidenceIsCorrupt().GetAwaiter().GetResult()),
            (nameof(ThreeModesRoundTripWithoutOverwriting), () => ThreeModesRoundTripWithoutOverwriting().GetAwaiter().GetResult()),
            (nameof(CorruptAndUnknownSettingsArePreserved), () => CorruptAndUnknownSettingsArePreserved().GetAwaiter().GetResult()),
            (nameof(InterruptedWriteKeepsOriginalAndBackup), () => InterruptedWriteKeepsOriginalAndBackup().GetAwaiter().GetResult()),
            (nameof(ReportIsImmutableAndJsonRoundTrips), () => ReportIsImmutableAndJsonRoundTrips().GetAwaiter().GetResult()),
            (nameof(RecoveryOriginalStateCannotBeChangedOrCleared), () => RecoveryOriginalStateCannotBeChangedOrCleared().GetAwaiter().GetResult()),
            (nameof(RecoveryUpdatesPreserveFirstOriginalState), () => RecoveryUpdatesPreserveFirstOriginalState().GetAwaiter().GetResult()),
            (nameof(RecoveryCorruptionDisablesReferences), () => RecoveryCorruptionDisablesReferences().GetAwaiter().GetResult()),
            (nameof(EnableRequiresEligibleReportAndRecovery), () => EnableRequiresEligibleReportAndRecovery().GetAwaiter().GetResult()),
            (nameof(WriteFailureIsNotEnableSuccess), () => WriteFailureIsNotEnableSuccess().GetAwaiter().GetResult()),
            (nameof(ExternalAndReparsePathsAreRejected), () => ExternalAndReparsePathsAreRejected().GetAwaiter().GetResult()),
            (nameof(MissingFieldsDuplicatesAndWrongSourcesAreRejected), () => MissingFieldsDuplicatesAndWrongSourcesAreRejected().GetAwaiter().GetResult())
        };

    private static (JsonStore Store, string Outputs) Workspace()
    {
        var root = TestData.WorkspacePath(Path.Combine(".test-data", "task2", Guid.NewGuid().ToString("N")));
        var store = new JsonStore(root, TestData.Identity, TestData.Versions, "fixture-interface-v1");
        Directory.CreateDirectory(root);
        return (store, Path.Combine(root, "outputs"));
    }

    private static async Task CurrentWorkspaceSettingsAndReportsRoundTrip()
    {
        TestAssert.Equal(TestData.WorkspacePath("."), JsonStore.AllowedWorkspaceRoot);
        var (store, outputs) = Workspace();
        var root = Path.GetDirectoryName(outputs)!;
        try
        {
            var settings = ModeSettings.CreateDefault().WithMode(Config(OperatingMode.Office, offset: 17));
            var report = TestData.Report();
            TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(settings)).Status);
            TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(report)).Status);
            TestAssert.True(File.Exists(Path.Combine(outputs, "settings.json")));
            TestAssert.True(File.Exists(Path.Combine(outputs, "reports", $"{report.Request.RunId:D}.json")));

            var reopened = new JsonStore(root, TestData.Identity, TestData.Versions, "fixture-interface-v1");
            var loadedSettings = await reopened.LoadSettingsAsync();
            TestAssert.Equal(StorageStatus.Success, loadedSettings.Status);
            TestAssert.Equal(3, loadedSettings.Value!.Modes.Count);
            var office = loadedSettings.Value.Modes.Single(mode => mode.Mode == OperatingMode.Office);
            TestAssert.Equal(17, office.CoreOffsetMHz);
            TestAssert.True(office.CpuPowerLimitsW.SequenceEqual(new[] { 45d }));
            TestAssert.True(office.GpuLockedClocksMHz.SequenceEqual(new[] { 1200 }));
            var loadedReport = await reopened.LoadReportAsync(report.Request.RunId);
            TestAssert.Equal(StorageStatus.Success, loadedReport.Status);
            TestAssert.Equal(report.Request.RunId, loadedReport.Value!.Request.RunId);
            TestAssert.Equal(OperatingMode.Office, loadedReport.Value.Request.Mode);
            TestAssert.Equal(RunStatus.Completed, loadedReport.Value.Status);
            TestAssert.Equal(report.CpuRecommendation, loadedReport.Value.CpuRecommendation);
            TestAssert.Equal(report.GpuRecommendation, loadedReport.Value.GpuRecommendation);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task AssertBytesEqualAsync(byte[] expected, string path)
    {
        var actual = await File.ReadAllBytesAsync(path);
        TestAssert.True(expected.SequenceEqual(actual));
    }

    private static async Task RecoveryHistoryFindsUnreferencedRun()
    {
        var (store, outputs) = Workspace();
        var enabled = TestData.Report();
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(enabled)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(Recovery(enabled))).Status);
        var settings = ModeSettings.CreateDefault().WithMode(Config(enabled.Request.Mode, enabled: enabled.Request.RunId));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(settings)).Status);

        TestAssert.Equal(StorageStatus.Success, (await store.CheckRecoveryHistoryAsync()).Status);

        var pendingId = Guid.NewGuid();
        var pending = new RecoveryRecord(1, pendingId, OperatingMode.Gaming, TestData.Identity,
            "original", null, new(RecoveryStatus.NotAttempted));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(pending)).Status);
        var before = OutputBytes(outputs);
        var result = await store.CheckRecoveryHistoryAsync();
        TestAssert.True(result.Status != StorageStatus.Success && result.Reason?.Contains(pendingId.ToString("D")) == true);
        AssertOutputBytes(outputs, before);
    }

    private static void AssertHistoryBlocked(StoreResult result, string file)
    {
        TestAssert.True(result.Status != StorageStatus.Success && result.Reason?.Contains(file, StringComparison.OrdinalIgnoreCase) == true);
        TestAssert.True(result.Reason!.Any(c => c is >= '\u4e00' and <= '\u9fff'));
    }

    private static async Task RecoveryHistoryWithoutSourceRequiresEmptyHistory()
    {
        var (store, outputs) = Workspace();
        var root = Path.GetDirectoryName(outputs)!;
        TestAssert.Equal(StorageStatus.Success, (await store.CheckRecoveryHistoryAsync()).Status);
        TestAssert.Equal(StorageStatus.Success, (await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(root)).Status);
        TestAssert.True(!Directory.Exists(outputs));
        var cancelled = new CancellationToken(true);
        TestAssert.Equal(StorageStatus.Cancelled, (await store.CheckRecoveryHistoryAsync(cancelled)).Status);
        TestAssert.Equal(StorageStatus.Cancelled, (await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(root, cancelled)).Status);
        TestAssert.Equal(StorageStatus.InvalidPath, (await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(".")).Status);
        TestAssert.True(!Directory.Exists(outputs));
        await File.WriteAllTextAsync(outputs, "occupied");
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), "outputs");
        AssertHistoryBlocked(await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(root), "outputs");
        TestAssert.Equal("occupied", await File.ReadAllTextAsync(outputs));
        File.Delete(outputs);

        var id = Guid.NewGuid();
        var record = new RecoveryRecord(1, id, OperatingMode.Office, TestData.Identity, "original", null, new(RecoveryStatus.Restored));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(record)).Status);
        var before = OutputBytes(outputs);
        var result = await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(root);
        AssertHistoryBlocked(result, id.ToString("D"));
        TestAssert.Equal(StorageStatus.SourceMismatch, result.Status);
        AssertOutputBytes(outputs, before);
    }

    private static async Task RecoveryHistoryChecksRestoredAndNoWriteEvidence()
    {
        var (store, outputs) = Workspace();
        var id = Guid.NewGuid();
        var clean = new RecoveryRecord(1, id, OperatingMode.Gaming, TestData.Identity, "original", null, new(RecoveryStatus.Restored));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(clean)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.CheckRecoveryHistoryAsync()).Status);
        var noWrite = new RecoveryRecord(1, id, clean.Mode, clean.Identity, clean.OriginalState, null,
            new(RecoveryStatus.NotAttempted), confirmedNoWrite: true, reportInvalidReason: "报告未能发布");
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(noWrite)).Status);
        TestAssert.True((await store.LoadRecoveryAsync(id)).Value!.ConfirmedNoWrite);
        TestAssert.Equal(StorageStatus.Success, (await store.CheckRecoveryHistoryAsync()).Status);

        var path = Path.Combine(outputs, "recovery", $"{id:D}.json");
        foreach (var (flag, original, applied, status, reason) in new (bool Flag, string? Original, string? Applied, RecoveryStatus Status, string? Reason)[]
        {
            (false, " ", null, RecoveryStatus.Restored, null), (false, "original", null, RecoveryStatus.Restored, "cleanup failed"),
            (false, "original", null, RecoveryStatus.Failed, "write error"), (false, "original", null, RecoveryStatus.Conflict, null),
            (false, "original", null, RecoveryStatus.Unavailable, null), (true, "original", null, RecoveryStatus.Restored, null),
            (true, "original", "applied", RecoveryStatus.NotAttempted, null), (true, "original", null, RecoveryStatus.NotAttempted, "uncertain")
        })
        {
            var raw = JsonSerializer.SerializeToNode(new RecoveryRecord(1, id, clean.Mode, clean.Identity, original, applied, new(status, reason)))!;
            raw["ConfirmedNoWrite"] = flag;
            await File.WriteAllTextAsync(path, raw.ToJsonString());
            var before = OutputBytes(outputs);
            AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
            AssertOutputBytes(outputs, before);
        }
    }

    private static async Task ReportInvalidationDoesNotBlockRestoredHistory()
    {
        var (store, outputs) = Workspace();
        var report = TestData.Report();
        var active = Recovery(report);
        var enabled = ModeSettings.CreateDefault().WithMode(Config(active.Mode, enabled: active.RunId));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(report)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(active)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(enabled)).Status);

        const string reason = "报告发布失败";
        RecoveryRecord InvalidReport(RecoveryStatus status) => new(1, active.RunId, active.Mode, active.Identity,
            active.OriginalState, active.AppliedState, new(status), reportInvalidReason: reason);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(InvalidReport(RecoveryStatus.NotAttempted))).Status);
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), active.RunId.ToString("D"));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(InvalidReport(RecoveryStatus.Restored))).Status);

        var reopened = new JsonStore(Path.GetDirectoryName(outputs)!, TestData.Identity, TestData.Versions, "fixture-interface-v1");
        var saved = (await reopened.LoadRecoveryAsync(active.RunId)).Value!;
        TestAssert.Equal(reason, saved.ReportInvalidReason);
        TestAssert.Equal(new RecoveryResult(RecoveryStatus.Restored), saved.Result);
        TestAssert.Equal(StorageStatus.Success, (await reopened.CheckRecoveryHistoryAsync()).Status);
        TestAssert.Equal(StorageStatus.InvalidReference, (await reopened.LoadSettingsAsync()).Status);
        TestAssert.Equal(StorageStatus.InvalidReference, (await reopened.SaveSettingsAsync(enabled)).Status);
    }

    private static async Task RecoveryHistoryChecksLegacyTerminalReports()
    {
        var (store, outputs) = Workspace();
        var request = TestData.Report().Request;
        var id = request.RunId;
        var record = new RecoveryRecord(1, id, request.Mode, TestData.Identity, "original", null, new(RecoveryStatus.NotAttempted));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(record)).Status);
        var current = Path.Combine(outputs, "recovery", $"{id:D}.json");
        var firstSnapshot = await File.ReadAllBytesAsync(current);
        using var legacy = JsonDocument.Parse(firstSnapshot);
        TestAssert.True(!legacy.RootElement.TryGetProperty(nameof(RecoveryRecord.ConfirmedNoWrite), out _));
        TestAssert.True(!legacy.RootElement.TryGetProperty(nameof(RecoveryRecord.ReportInvalidReason), out _));
        var backup = Path.Combine(outputs, "recovery", $"{id:D}.previous.json");
        Directory.CreateDirectory(Path.Combine(outputs, "reports"));
        var path = Path.Combine(outputs, "reports", $"{id:D}.json");
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));

        var report = new RunReport(1, TestData.Identity, request, [], [], RunStatus.Stopped, VerificationStatus.NotRun,
            null, null, new(VerificationStatus.NotRun, null, null), new(RecoveryStatus.NotAttempted), "stopped before writing");
        var retry = TestData.Copy(report, status: RunStatus.Aborted, statusReason: "Run ID has existing or unreadable recovery evidence.");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(retry));
        TestAssert.True(!File.Exists(backup));
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        File.Delete(path);

        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(record)).Status);
        await AssertBytesEqualAsync(firstSnapshot, backup);
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        foreach (var status in new[] { RunStatus.Stopped, RunStatus.Failed, RunStatus.Aborted })
        {
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(TestData.Copy(report, status: status, statusReason: "before write")));
            var before = OutputBytes(outputs);
            TestAssert.Equal(StorageStatus.Success, (await store.CheckRecoveryHistoryAsync()).Status);
            AssertOutputBytes(outputs, before);
        }

        var point = TestData.Point(id, BenchmarkKind.Cpu);
        foreach (var wrong in new[]
        {
            TestData.Copy(report, identity: TestData.Identity with { MachineModel = "other" }),
            TestData.Copy(report, request: TestData.Report().Request),
            TestData.Copy(report, request: new(id, OperatingMode.Turbo, [], [])),
            TestData.Copy(report, status: RunStatus.Running), TestData.Copy(report, status: RunStatus.RecoveryFailed),
            TestData.Copy(report, recovery: new(RecoveryStatus.NotAttempted, "uncertain")),
            TestData.Copy(report, recovery: new(RecoveryStatus.Restored)), TestData.Copy(report, measurements: [point]),
            TestData.Copy(report, retests: [point]), TestData.Copy(report, retestStatus: VerificationStatus.Incomplete),
            TestData.Copy(report, retestReason: "failed"), TestData.Copy(report, cpu: point),
            TestData.Copy(report, combination: new(VerificationStatus.Incomplete, null, null)),
            TestData.Copy(report, combination: new(VerificationStatus.NotRun, point, null)),
            TestData.Copy(report, combination: new(VerificationStatus.NotRun, null, null, "failed"))
        })
        {
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(wrong));
            AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        }

        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(report));
        foreach (var (field, value) in new (string, object)[]
        {
            ("RunId", Guid.NewGuid()), ("Mode", OperatingMode.Turbo), ("Identity", record.Identity with { CpuModel = "other" }),
            ("OriginalState", "other"), ("AppliedState", "applied"), ("Result", new RecoveryResult(RecoveryStatus.Restored)),
            ("Result", new RecoveryResult(RecoveryStatus.NotAttempted, "uncertain")), ("ConfirmedNoWrite", true),
            ("ReportInvalidReason", "报告未能发布")
        })
        {
            var snapshot = JsonSerializer.SerializeToNode(record)!;
            snapshot[field] = JsonSerializer.SerializeToNode(value);
            await File.WriteAllTextAsync(backup, snapshot.ToJsonString());
            AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        }
        await File.WriteAllTextAsync(backup, "{");
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        await File.WriteAllBytesAsync(backup, firstSnapshot);
        await File.WriteAllTextAsync(current, "{");
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        File.Delete(current);
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
    }

    private static async Task RecoveryHistoryChecksEnabledReferences()
    {
        var (store, outputs) = Workspace();
        var report = TestData.Report();
        var id = report.Request.RunId;
        var enabled = ModeSettings.CreateDefault().WithMode(Config(report.Request.Mode, enabled: id));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(report)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(Recovery(report))).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(enabled)).Status);
        var path = Path.Combine(outputs, "settings.json");
        File.Copy(path, Path.Combine(outputs, "settings.previous.json"));
        foreach (var raw in new[] { "{", JsonSerializer.Serialize(ModeSettings.CreateDefault()),
            JsonSerializer.Serialize(enabled.WithMode(Config(report.Request.Mode, 1, id))),
            JsonSerializer.Serialize(ModeSettings.CreateDefault().WithMode(Config(OperatingMode.Gaming, enabled: id))) })
        {
            await File.WriteAllTextAsync(path, raw);
            AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        }
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(enabled));
        var reportPath = Path.Combine(outputs, "reports", $"{id:D}.json");
        foreach (var raw in new[] { "{", JsonSerializer.Serialize(TestData.Copy(report, status: RunStatus.Failed)),
            JsonSerializer.Serialize(TestData.Copy(report, identity: TestData.Identity with { CpuModel = "other" })) })
        {
            await File.WriteAllTextAsync(reportPath, raw);
            AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        }
    }

    private static async Task RecoveryHistoryChecksCurrentFilesAndOrphanBackups()
    {
        var (store, outputs) = Workspace();
        var root = Path.GetDirectoryName(outputs)!;
        var id = Guid.NewGuid();
        var record = new RecoveryRecord(1, id, OperatingMode.Office, TestData.Identity, "original", null, new(RecoveryStatus.NotAttempted));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(record)).Status);
        var resolved = new RecoveryRecord(1, id, record.Mode, record.Identity, record.OriginalState, null, new(RecoveryStatus.Restored));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(resolved)).Status);
        var dir = Path.Combine(outputs, "recovery");
        var path = Path.Combine(dir, $"{id:D}.json");
        var backup = Path.Combine(dir, $"{id:D}.previous.json");
        TestAssert.True(File.Exists(backup));
        TestAssert.Equal(StorageStatus.Success, (await store.CheckRecoveryHistoryAsync()).Status);
        File.Copy(path, backup, overwrite: true);
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        foreach (var raw in new[] { "{", "{\"FormatVersion\":99}", JsonSerializer.Serialize(new RecoveryRecord(1, Guid.NewGuid(),
            record.Mode, record.Identity, "original", null, new(RecoveryStatus.Restored))), JsonSerializer.Serialize(new RecoveryRecord(1,
            id, record.Mode, record.Identity with { MachineModel = "other" }, "original", null, new(RecoveryStatus.Restored))) })
        {
            await File.WriteAllTextAsync(path, raw);
            var before = OutputBytes(outputs);
            AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
            AssertOutputBytes(outputs, before);
        }
        File.Delete(path);
        var orphan = OutputBytes(outputs);
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), id.ToString("D"));
        AssertHistoryBlocked(await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(root), id.ToString("D"));
        AssertOutputBytes(outputs, orphan);
        File.Move(backup, Path.Combine(dir, "bad-name.json"));
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), "bad-name.json");
        AssertHistoryBlocked(await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(root), "bad-name.json");
    }

    private static ModeConfiguration Config(OperatingMode mode, int offset = 0, Guid? enabled = null) =>
        new(mode, new double[] { 45 }, new[] { 1200 }, offset, enabled);

    private static RecoveryRecord Recovery(RunReport report) =>
        new(1, report.Request.RunId, report.Request.Mode, TestData.Identity,
            "fixture-only-original-token", "fixture-only-applied-token", new(RecoveryStatus.NotAttempted));

    private static async Task<RunReport> WriteLegacyReference(string outputs, OperatingMode mode, Guid runId)
    {
        var json = OfficialOffsetTests.LegacyV1Json
            .Replace("11111111-1111-1111-1111-111111111111", runId.ToString("D"))
            .Replace("\"Mode\":0", $"\"Mode\":{(int)mode}");
        var report = JsonSerializer.Deserialize<RunReport>(json)!;
        Directory.CreateDirectory(Path.Combine(outputs, "reports"));
        Directory.CreateDirectory(Path.Combine(outputs, "recovery"));
        await File.WriteAllTextAsync(Path.Combine(outputs, "reports", $"{runId:D}.json"), json);
        await File.WriteAllTextAsync(Path.Combine(outputs, "recovery", $"{runId:D}.json"), JsonSerializer.Serialize(Recovery(report)));
        return report;
    }

    private static async Task<(JsonStore Store, string Outputs, RunReport Report, ModeSettings Settings)> ClearWorkspace()
    {
        var (store, outputs) = Workspace();
        var report = await WriteLegacyReference(outputs, OperatingMode.Office, Guid.NewGuid());
        var settings = ModeSettings.CreateDefault()
            .WithMode(Config(OperatingMode.Office, enabled: report.Request.RunId))
            .WithMode(new(OperatingMode.Gaming, new[] { 55d, 65d }, new[] { 1400, 1500 }, 17))
            .WithMode(new(OperatingMode.Turbo, new[] { 75d }, new[] { 1600 }, -12));
        await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), "\n  " + JsonSerializer.Serialize(settings) + "\n");
        return (store, outputs, report, settings);
    }

    private static Dictionary<string, byte[]> OutputBytes(string outputs) =>
        Directory.Exists(outputs)
            ? Directory.GetFiles(outputs, "*", SearchOption.AllDirectories).ToDictionary(path => path, File.ReadAllBytes)
            : new();

    private static void AssertOutputBytes(string outputs, Dictionary<string, byte[]> before)
    {
        var after = OutputBytes(outputs);
        TestAssert.Equal(before.Count, after.Count);
        foreach (var (path, bytes) in before)
            TestAssert.True(after.TryGetValue(path, out var current) && bytes.SequenceEqual(current));
    }

    private static void AssertOnlyIntentCleared(ModeSettings before, ModeSettings after, OperatingMode mode)
    {
        TestAssert.Equal(before.FormatVersion, after.FormatVersion);
        TestAssert.Equal(before.Modes.Count, after.Modes.Count);
        for (var index = 0; index < before.Modes.Count; index++)
        {
            var old = before.Modes[index];
            var current = after.Modes[index];
            TestAssert.Equal(old.Mode, current.Mode);
            TestAssert.Equal(old.CoreOffsetMHz, current.CoreOffsetMHz);
            TestAssert.True(old.CpuPowerLimitsW.SequenceEqual(current.CpuPowerLimitsW));
            TestAssert.True(old.GpuLockedClocksMHz.SequenceEqual(current.GpuLockedClocksMHz));
            TestAssert.Equal<Guid?>(old.Mode == mode ? null : old.EnabledRunId, current.EnabledRunId);
        }
    }

    private static async Task LegacyEnabledIntentStillFailsOrdinaryLoadAndSave()
    {
        var (store, outputs, _, settings) = await ClearWorkspace();
        var before = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.LoadSettingsAsync()).Status);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(settings)).Status);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
        AssertOutputBytes(outputs, before);
    }

    private static async Task ClearLegacyIntentPreservesParametersAndEvidenceBytes()
    {
        var (store, outputs, report, settings) = await ClearWorkspace();
        var path = Path.Combine(outputs, "settings.json");
        var before = OutputBytes(outputs);
        var result = await store.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId);
        TestAssert.Equal(StorageStatus.Success, result.Status);
        AssertOnlyIntentCleared(settings, result.Value!, OperatingMode.Office);
        AssertOnlyIntentCleared(settings, (await store.LoadSettingsAsync()).Value!, OperatingMode.Office);
        var backup = Path.Combine(outputs, "settings.previous.json");
        await AssertBytesEqualAsync(before[path], backup);
        var after = OutputBytes(outputs);
        TestAssert.Equal(before.Count + 1, after.Count);
        foreach (var (file, bytes) in before.Where(pair => pair.Key != path))
            TestAssert.True(bytes.SequenceEqual(after[file]));
    }

    private static async Task ClearOnlyRemovesTheSpecifiedLegacyMode()
    {
        var (store, outputs, office, settings) = await ClearWorkspace();
        var gaming = await WriteLegacyReference(outputs, OperatingMode.Gaming, Guid.NewGuid());
        var turbo = await WriteLegacyReference(outputs, OperatingMode.Turbo, Guid.NewGuid());
        settings = settings.WithMode(Config(OperatingMode.Gaming, enabled: gaming.Request.RunId))
            .WithMode(Config(OperatingMode.Turbo, enabled: turbo.Request.RunId));
        var path = Path.Combine(outputs, "settings.json");
        var backup = Path.Combine(outputs, "settings.previous.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(settings));
        var before = OutputBytes(outputs);
        var result = await store.ClearEnabledIntentAsync(OperatingMode.Gaming, gaming.Request.RunId);
        TestAssert.Equal(StorageStatus.Success, result.Status);
        AssertOnlyIntentCleared(settings, result.Value!, OperatingMode.Gaming);
        await AssertBytesEqualAsync(before[path], backup);
        foreach (var (file, bytes) in before.Where(pair => pair.Key != path))
            await AssertBytesEqualAsync(bytes, file);
        var published = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.LoadSettingsAsync()).Status);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(result.Value!)).Status);
        TestAssert.True(!RecommendationEligibility.Validate(gaming, OperatingMode.Gaming,
            TestData.Identity, TestData.Versions, "fixture-interface-v1").IsEligible);
        AssertOutputBytes(outputs, published);
        var closed = await store.ClearEnabledIntentAsync(OperatingMode.Gaming, null);
        TestAssert.Equal(StorageStatus.Success, closed.Status);
        AssertOnlyIntentCleared(result.Value!, closed.Value!, OperatingMode.Gaming);
        AssertOutputBytes(outputs, published);

        var next = await store.ClearEnabledIntentAsync(OperatingMode.Office, office.Request.RunId);
        TestAssert.Equal(StorageStatus.Success, next.Status);
        AssertOnlyIntentCleared(result.Value!, next.Value!, OperatingMode.Office);
        await AssertBytesEqualAsync(published[path], backup);
        var after = OutputBytes(outputs);
        TestAssert.Equal(published.Count, after.Count);
        foreach (var (file, bytes) in published.Where(pair => pair.Key != path && pair.Key != backup))
            TestAssert.True(bytes.SequenceEqual(after[file]));
    }

    private static async Task ClearNullExactlyMatchesClosedWithoutWriting()
    {
        var (store, outputs) = Workspace();
        await store.SaveSettingsAsync(ModeSettings.CreateDefault());
        var before = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.Success, (await store.ClearEnabledIntentAsync(OperatingMode.Office, null)).Status);
        AssertOutputBytes(outputs, before);
        TestAssert.True(!File.Exists(Path.Combine(outputs, "settings.previous.json")));
        var changed = ModeSettings.CreateDefault().WithMode(Config(OperatingMode.Office, 13));
        await store.SaveSettingsAsync(changed);
        before = OutputBytes(outputs);
        var result = await store.ClearEnabledIntentAsync(OperatingMode.Office, null);
        TestAssert.Equal(StorageStatus.Success, result.Status);
        AssertOnlyIntentCleared(changed, result.Value!, OperatingMode.Office);
        AssertOutputBytes(outputs, before);
    }

    private static async Task ClearMismatchedRunIdsNeverWrite()
    {
        var (store, outputs, report, settings) = await ClearWorkspace();
        var before = OutputBytes(outputs);
        foreach (var expected in new Guid?[] { null, Guid.NewGuid() })
        {
            var result = await store.ClearEnabledIntentAsync(OperatingMode.Office, expected);
            TestAssert.Equal(StorageStatus.Conflict, result.Status);
            TestAssert.True(result.Value is null);
            AssertOutputBytes(outputs, before);
        }
        await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(
            settings.WithMode(Config(OperatingMode.Office))));
        before = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.Conflict, (await store.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId)).Status);
        AssertOutputBytes(outputs, before);
    }

    private static async Task ClearMissingAndPreCancelledNeverWrite()
    {
        var (missing, missingOutputs) = Workspace();
        foreach (var expected in new Guid?[] { null, Guid.NewGuid() })
            TestAssert.Equal(StorageStatus.NotFound, (await missing.ClearEnabledIntentAsync(OperatingMode.Office, expected)).Status);
        TestAssert.True(!Directory.Exists(missingOutputs));
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        TestAssert.Equal(StorageStatus.Cancelled, (await missing.ClearEnabledIntentAsync(OperatingMode.Office, null, cancelled.Token)).Status);
        TestAssert.True(!Directory.Exists(missingOutputs));
        var (store, outputs, report, _) = await ClearWorkspace();
        var before = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.Cancelled, (await store.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId, cancelled.Token)).Status);
        AssertOutputBytes(outputs, before);
    }

    private static async Task ClearRejectsInvalidArgumentsAndUnavailableSource()
    {
        var (store, outputs, report, _) = await ClearWorkspace();
        var before = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.InvalidPath, (await store.ClearEnabledIntentAsync((OperatingMode)99, report.Request.RunId)).Status);
        TestAssert.Equal(StorageStatus.InvalidPath, (await store.ClearEnabledIntentAsync(OperatingMode.Office, Guid.Empty)).Status);
        AssertOutputBytes(outputs, before);
        var unknown = new JsonStore(Path.GetDirectoryName(outputs)!,
            TestData.Identity with { OfficialDriverVersion = "unknown" }, TestData.Versions, "fixture-interface-v1");
        TestAssert.Equal(StorageStatus.SourceMismatch, (await unknown.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId)).Status);
        AssertOutputBytes(outputs, before);
        var (closedStore, closedOutputs) = Workspace();
        await closedStore.SaveSettingsAsync(ModeSettings.CreateDefault());
        before = OutputBytes(closedOutputs);
        var closedUnknown = new JsonStore(Path.GetDirectoryName(closedOutputs)!, TestData.Identity,
            new("unknown", TestData.Versions.Gpu), "fixture-interface-v1");
        TestAssert.Equal(StorageStatus.SourceMismatch, (await closedUnknown.ClearEnabledIntentAsync(OperatingMode.Office, null)).Status);
        AssertOutputBytes(closedOutputs, before);
    }

    private static async Task ClearRejectsDamagedCurrentAndPreviousSettings()
    {
        foreach (var previous in new[] { false, true })
        foreach (var closed in new[] { false, true })
        foreach (var damage in new[] { "broken", "{\"FormatVersion\":99}", "{\"FormatVersion\":1}",
            "{\"FormatVersion\":1,\"FormatVersion\":1,\"Modes\":[]}" })
        {
            var (store, outputs, report, settings) = await ClearWorkspace();
            if (closed)
                await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings.WithMode(Config(OperatingMode.Office))));
            await File.WriteAllTextAsync(Path.Combine(outputs, previous ? "settings.previous.json" : "settings.json"), damage);
            var before = OutputBytes(outputs);
            var expected = closed ? (Guid?)null : report.Request.RunId;
            var result = await store.ClearEnabledIntentAsync(OperatingMode.Office, expected);
            TestAssert.Equal(damage.Contains(":99") ? StorageStatus.UnsupportedVersion : StorageStatus.Corrupt, result.Status);
            TestAssert.True(result.Value is null);
            AssertOutputBytes(outputs, before);
            TestAssert.Equal(previous && !closed ? StorageStatus.InvalidReference : result.Status,
                (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
            AssertOutputBytes(outputs, before);
        }
    }

    private static async Task ClearClosedStillValidatesLegacyPreviousReferences()
    {
        var (store, outputs, report, settings) = await ClearWorkspace();
        var current = Path.Combine(outputs, "settings.json");
        var previous = Path.Combine(outputs, "settings.previous.json");
        await File.WriteAllBytesAsync(previous, await File.ReadAllBytesAsync(current));
        var closed = settings.WithMode(Config(OperatingMode.Office));
        await File.WriteAllTextAsync(current, JsonSerializer.Serialize(closed));
        var before = OutputBytes(outputs);
        var result = await store.ClearEnabledIntentAsync(OperatingMode.Office, null);
        TestAssert.Equal(StorageStatus.Success, result.Status);
        AssertOnlyIntentCleared(closed, result.Value!, OperatingMode.Office);
        AssertOutputBytes(outputs, before);
        await File.WriteAllTextAsync(Path.Combine(outputs, "recovery", $"{report.Request.RunId:D}.json"), "broken recovery");
        before = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.ClearEnabledIntentAsync(OperatingMode.Office, null)).Status);
        AssertOutputBytes(outputs, before);
    }

    private static async Task ClearRejectsReportIdentityScopeAndMissingEvidence()
    {
        foreach (var previous in new[] { false, true })
        foreach (var fault in new[] { "missing", "identity", "run", "mode" })
        {
            var (store, outputs, report, settings) = await ClearWorkspace();
            if (previous)
            {
                await File.WriteAllBytesAsync(Path.Combine(outputs, "settings.previous.json"), await File.ReadAllBytesAsync(Path.Combine(outputs, "settings.json")));
                await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings.WithMode(Config(OperatingMode.Office))));
            }
            var path = Path.Combine(outputs, "reports", $"{report.Request.RunId:D}.json");
            var json = await File.ReadAllTextAsync(path);
            if (fault == "missing") File.Delete(path);
            else await File.WriteAllTextAsync(path, fault switch
            {
                "identity" => json.Replace("fixture-driver-v1", "other-driver"),
                "run" => json.Replace(report.Request.RunId.ToString("D"), Guid.NewGuid().ToString("D")),
                _ => json.Replace("\"Mode\":0", "\"Mode\":1")
            });
            var before = OutputBytes(outputs);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.ClearEnabledIntentAsync(OperatingMode.Office, previous ? null : report.Request.RunId)).Status);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
            AssertOutputBytes(outputs, before);
        }
    }

    private static async Task ClearRejectsParameterMismatches()
    {
        foreach (var previous in new[] { false, true })
        foreach (var parameters in new[]
        {
            new ModeConfiguration(OperatingMode.Office, new[] { 46d }, new[] { 1200 }),
            new ModeConfiguration(OperatingMode.Office, new[] { 45d }, new[] { 1201 }),
            new ModeConfiguration(OperatingMode.Office, new[] { 45d }, new[] { 1200 }, 1)
        })
        {
            var (store, outputs, report, settings) = await ClearWorkspace();
            var mismatched = settings.WithMode(new(OperatingMode.Office, parameters.CpuPowerLimitsW,
                parameters.GpuLockedClocksMHz, parameters.CoreOffsetMHz, report.Request.RunId));
            await File.WriteAllTextAsync(Path.Combine(outputs, previous ? "settings.previous.json" : "settings.json"), JsonSerializer.Serialize(mismatched));
            if (previous)
                await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings.WithMode(Config(OperatingMode.Office))));
            var before = OutputBytes(outputs);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.ClearEnabledIntentAsync(OperatingMode.Office, previous ? null : report.Request.RunId)).Status);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
            AssertOutputBytes(outputs, before);
        }
    }

    private static async Task ClearRejectsRecoveryIdentityScopeAndMissingEvidence()
    {
        foreach (var previous in new[] { false, true })
        foreach (var fault in new[] { "missing", "identity", "run", "mode" })
        {
            var (store, outputs, report, settings) = await ClearWorkspace();
            if (previous)
            {
                await File.WriteAllBytesAsync(Path.Combine(outputs, "settings.previous.json"), await File.ReadAllBytesAsync(Path.Combine(outputs, "settings.json")));
                await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings.WithMode(Config(OperatingMode.Office))));
            }
            var path = Path.Combine(outputs, "recovery", $"{report.Request.RunId:D}.json");
            var json = await File.ReadAllTextAsync(path);
            if (fault == "missing") File.Delete(path);
            else await File.WriteAllTextAsync(path, fault switch
            {
                "identity" => json.Replace("fixture-machine", "other-machine"),
                "run" => json.Replace(report.Request.RunId.ToString("D"), Guid.NewGuid().ToString("D")),
                _ => json.Replace("\"Mode\":0", "\"Mode\":1")
            });
            var before = OutputBytes(outputs);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.ClearEnabledIntentAsync(OperatingMode.Office, previous ? null : report.Request.RunId)).Status);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
            AssertOutputBytes(outputs, before);
        }
    }

    private static async Task ClearRejectsDamagedOrUnknownReferencedDocuments()
    {
        foreach (var folder in new[] { "reports", "recovery" })
        foreach (var previous in new[] { false, true })
        foreach (var damage in new[] { "broken", "{\"FormatVersion\":99}", "{\"FormatVersion\":1}",
            "{\"FormatVersion\":1,\"FormatVersion\":1}" })
        {
            var (store, outputs, report, settings) = await ClearWorkspace();
            if (previous)
            {
                await File.WriteAllBytesAsync(Path.Combine(outputs, "settings.previous.json"), await File.ReadAllBytesAsync(Path.Combine(outputs, "settings.json")));
                await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings.WithMode(Config(OperatingMode.Office))));
            }
            await File.WriteAllTextAsync(Path.Combine(outputs, folder, $"{report.Request.RunId:D}.json"), damage);
            var before = OutputBytes(outputs);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.ClearEnabledIntentAsync(OperatingMode.Office, previous ? null : report.Request.RunId)).Status);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
            AssertOutputBytes(outputs, before);
        }
    }

    private static async Task ClearRejectsUnsafeRecoveryEvidence()
    {
        foreach (var previous in new[] { false, true })
        foreach (var fault in new[] { "original-null", "original-empty", "applied-null", "applied-empty",
            "unavailable", "conflict", "failed", "reason" })
        {
            var (store, outputs, report, settings) = await ClearWorkspace();
            if (previous)
            {
                await File.WriteAllBytesAsync(Path.Combine(outputs, "settings.previous.json"), await File.ReadAllBytesAsync(Path.Combine(outputs, "settings.json")));
                await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings.WithMode(Config(OperatingMode.Office))));
            }
            var original = fault == "original-null" ? null : fault == "original-empty" ? " " : "fixture-only-original-token";
            var applied = fault == "applied-null" ? null : fault == "applied-empty" ? " " : "fixture-only-applied-token";
            var status = fault switch
            {
                "unavailable" => RecoveryStatus.Unavailable,
                "conflict" => RecoveryStatus.Conflict,
                "failed" => RecoveryStatus.Failed,
                _ => RecoveryStatus.Restored
            };
            var record = new RecoveryRecord(1, report.Request.RunId, report.Request.Mode, report.Identity,
                original, applied, new(status, fault == "reason" ? "uncertain recovery" : null));
            await File.WriteAllTextAsync(Path.Combine(outputs, "recovery", $"{report.Request.RunId:D}.json"), JsonSerializer.Serialize(record));
            var before = OutputBytes(outputs);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.ClearEnabledIntentAsync(OperatingMode.Office, previous ? null : report.Request.RunId)).Status);
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
            AssertOutputBytes(outputs, before);
        }
    }

    private static async Task ClearValidatesOtherModesBeforeRemovingIntent()
    {
        var (store, outputs, report, settings) = await ClearWorkspace();
        var gaming = await WriteLegacyReference(outputs, OperatingMode.Gaming, Guid.NewGuid());
        settings = settings.WithMode(Config(OperatingMode.Gaming, enabled: gaming.Request.RunId));
        await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings));
        await File.WriteAllTextAsync(Path.Combine(outputs, "recovery", $"{gaming.Request.RunId:D}.json"), "broken unrelated mode recovery");
        var before = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId)).Status);
        AssertOutputBytes(outputs, before);
    }

    private static async Task ClearAllowsIneligibleV2WithoutRelaxingOrdinarySettings()
    {
        var report = TestData.Report();
        foreach (var ineligible in new[]
        {
            TestData.Copy(report, status: RunStatus.Aborted),
            TestData.Copy(report, retestStatus: VerificationStatus.NotRun),
            TestData.Copy(report, combination: new(VerificationStatus.NotRun, null, null)),
            TestData.Copy(report, recovery: new(RecoveryStatus.Failed, "report recovery failed"))
        })
        {
            var (store, outputs) = Workspace();
            TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(ineligible)).Status);
            TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(Recovery(ineligible))).Status);
            var settings = ModeSettings.CreateDefault().WithMode(Config(OperatingMode.Office, enabled: report.Request.RunId));
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(settings)).Status);
            await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings));
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.LoadSettingsAsync()).Status);
            var before = OutputBytes(outputs);
            var result = await store.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId);
            TestAssert.Equal(StorageStatus.Success, result.Status);
            AssertOnlyIntentCleared(settings, result.Value!, OperatingMode.Office);
            var loaded = await store.LoadSettingsAsync();
            TestAssert.Equal(StorageStatus.Success, loaded.Status);
            AssertOnlyIntentCleared(settings, loaded.Value!, OperatingMode.Office);
            var published = OutputBytes(outputs);
            await AssertBytesEqualAsync(before[Path.Combine(outputs, "settings.json")], Path.Combine(outputs, "settings.previous.json"));
            TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(settings)).Status);
            AssertOutputBytes(outputs, published);
            TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(result.Value!)).Status);
            var saved = OutputBytes(outputs);
            await AssertBytesEqualAsync(published[Path.Combine(outputs, "settings.json")], Path.Combine(outputs, "settings.previous.json"));
            foreach (var (file, bytes) in published.Where(pair => Path.GetFileName(pair.Key) is not ("settings.json" or "settings.previous.json")))
                TestAssert.True(bytes.SequenceEqual(saved[file]));
            AssertOutputBytes(outputs, saved);
        }
    }

    private static async Task ClearObservesAChangedRunAsConflict()
    {
        var (store, outputs, report, settings) = await ClearWorkspace();
        var changed = await WriteLegacyReference(outputs, OperatingMode.Office, Guid.NewGuid());
        settings = settings.WithMode(Config(OperatingMode.Office, enabled: changed.Request.RunId));
        await File.WriteAllTextAsync(Path.Combine(outputs, "settings.json"), JsonSerializer.Serialize(settings));
        var before = OutputBytes(outputs);
        TestAssert.Equal(StorageStatus.Conflict, (await store.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId)).Status);
        AssertOutputBytes(outputs, before);
    }

    private static async Task ClearLockedSettingsIsNotSuccess()
    {
        var (store, outputs, report, _) = await ClearWorkspace();
        var before = OutputBytes(outputs);
        using (var locked = new FileStream(Path.Combine(outputs, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var result = await store.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId);
            TestAssert.Equal(StorageStatus.Failed, result.Status);
            TestAssert.True(result.Value is null);
        }
        AssertOutputBytes(outputs, before);
    }

    private static async Task JsonPerformanceStoreForwardsClearIntent()
    {
        var (_, outputs, report, settings) = await ClearWorkspace();
        IPerformanceStore wrapper = new JsonPerformanceStore(Path.GetDirectoryName(outputs)!,
            new(TestData.Identity, TestData.Versions, "fixture-interface-v1"));
        var result = await wrapper.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId, CancellationToken.None);
        TestAssert.Equal(StorageStatus.Success, result.Status);
        AssertOnlyIntentCleared(settings, result.Value!, OperatingMode.Office);
        var before = OutputBytes(outputs);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        TestAssert.Equal(StorageStatus.Cancelled, (await wrapper.ClearEnabledIntentAsync(OperatingMode.Office, null, cancelled.Token)).Status);
        AssertOutputBytes(outputs, before);
    }

    private static async Task MemoryClearPreservesFieldsAndExactlyMatchesExpected()
    {
        var store = new MemoryPerformanceStore();
        var office = TestData.Report();
        var gaming = TestData.Report(OperatingMode.Gaming);
        store.Seed(office); store.Seed(gaming);
        store.Settings = ModeSettings.CreateDefault()
            .WithMode(new(OperatingMode.Office, new[] { 45d, 60d }, new[] { 1200, 1400 }, 15, office.Request.RunId))
            .WithMode(Config(OperatingMode.Gaming, enabled: gaming.Request.RunId));
        var before = store.Settings;
        var reports = store.Reports.ToArray();
        var recovery = store.Recovery.ToArray();
        IPerformanceStore boundary = store;
        foreach (var expected in new Guid?[] { null, Guid.NewGuid() })
            TestAssert.Equal(StorageStatus.Conflict, (await boundary.ClearEnabledIntentAsync(OperatingMode.Office, expected, CancellationToken.None)).Status);
        TestAssert.True(ReferenceEquals(before, store.Settings));
        TestAssert.Equal(0, store.Saves);
        var result = await boundary.ClearEnabledIntentAsync(OperatingMode.Office, office.Request.RunId, CancellationToken.None);
        TestAssert.Equal(StorageStatus.Success, result.Status);
        AssertOnlyIntentCleared(before, result.Value!, OperatingMode.Office);
        TestAssert.True(ReferenceEquals(result.Value, store.Settings));
        TestAssert.True(reports.SequenceEqual(store.Reports));
        TestAssert.True(recovery.SequenceEqual(store.Recovery));
        TestAssert.Equal(1, store.Saves);
        var closed = store.Settings;
        TestAssert.Equal(StorageStatus.Conflict, (await boundary.ClearEnabledIntentAsync(OperatingMode.Office, office.Request.RunId, CancellationToken.None)).Status);
        TestAssert.Equal(StorageStatus.Success, (await boundary.ClearEnabledIntentAsync(OperatingMode.Office, null, CancellationToken.None)).Status);
        TestAssert.True(ReferenceEquals(closed, store.Settings));
        TestAssert.Equal(1, store.Saves);
    }

    private static async Task MemoryClearRespectsFailureCancellationAndSource()
    {
        var report = TestData.Report();
        foreach (var status in new[] { StorageStatus.NotFound, StorageStatus.Corrupt, StorageStatus.UnsupportedVersion,
            StorageStatus.SourceMismatch, StorageStatus.InvalidReference, StorageStatus.Failed })
        {
            var store = new MemoryPerformanceStore { LoadStatus = status };
            store.Settings = store.Settings.WithMode(Config(OperatingMode.Office, enabled: report.Request.RunId));
            var before = store.Settings;
            TestAssert.Equal(status, (await store.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId, CancellationToken.None)).Status);
            TestAssert.True(ReferenceEquals(before, store.Settings));
            TestAssert.Equal(0, store.Saves);
        }
        var memory = new MemoryPerformanceStore { FailSettings = true };
        memory.Settings = memory.Settings.WithMode(Config(OperatingMode.Office, enabled: report.Request.RunId));
        var settings = memory.Settings;
        TestAssert.Equal(StorageStatus.Failed, (await memory.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId, CancellationToken.None)).Status);
        TestAssert.True(ReferenceEquals(settings, memory.Settings));
        TestAssert.Equal(1, memory.Saves);
        memory.FailSettings = false;
        var saves = memory.Saves;
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        TestAssert.Equal(StorageStatus.Cancelled, (await memory.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId, cancelled.Token)).Status);
        TestAssert.Equal(StorageStatus.InvalidPath, (await memory.ClearEnabledIntentAsync((OperatingMode)99, report.Request.RunId, CancellationToken.None)).Status);
        TestAssert.Equal(StorageStatus.InvalidPath, (await memory.ClearEnabledIntentAsync(OperatingMode.Office, Guid.Empty, CancellationToken.None)).Status);
        memory.Source = null;
        TestAssert.Equal(StorageStatus.SourceMismatch, (await memory.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId, CancellationToken.None)).Status);
        foreach (var source in new[]
        {
            new TrustedSource(TestData.Identity with { OfficialDriverVersion = "unknown" }, TestData.Versions, "fixture-interface-v1"),
            new TrustedSource(TestData.Identity, new("unknown", TestData.Versions.Gpu), "fixture-interface-v1"),
            new TrustedSource(TestData.Identity, TestData.Versions, "other-interface")
        })
        {
            memory.Source = source;
            TestAssert.Equal(StorageStatus.SourceMismatch, (await memory.ClearEnabledIntentAsync(OperatingMode.Office, report.Request.RunId, CancellationToken.None)).Status);
        }
        TestAssert.True(ReferenceEquals(settings, memory.Settings));
        TestAssert.Equal(saves, memory.Saves);
    }

    private static async Task ReportV1AndV2RemainReadableAndImmutable()
    {
        var (store, outputs) = Workspace();
        var report = TestData.Report();
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(report)).Status);
        var current = (await store.LoadReportAsync(report.Request.RunId)).Value!;
        TestAssert.Equal(2, current.FormatVersion);
        TestAssert.Equal(report.Request.OfficialOffset, current.Request.OfficialOffset);
        var old = JsonSerializer.Deserialize<RunReport>(OfficialOffsetTests.LegacyV1Json)!;
        var oldPath = Path.Combine(outputs, "reports", $"{old.Request.RunId:D}.json");
        await File.WriteAllTextAsync(oldPath, OfficialOffsetTests.LegacyV1Json);
        var before = await File.ReadAllBytesAsync(oldPath);
        var loaded = await store.LoadReportAsync(old.Request.RunId);
        TestAssert.Equal(StorageStatus.Success, loaded.Status);
        TestAssert.Equal(1, loaded.Value!.FormatVersion);
        TestAssert.True(loaded.Value.Request.OfficialOffset is null);
        TestAssert.True(!RecommendationEligibility.Validate(loaded.Value, OperatingMode.Office,
            TestData.Identity, TestData.Versions, "fixture-interface-v1").IsEligible);
        TestAssert.Equal(StorageStatus.AlreadyExists, (await store.SaveReportAsync(old)).Status);
        await AssertBytesEqualAsync(before, oldPath);
        TestAssert.Equal(StorageStatus.AlreadyExists, (await store.SaveReportAsync(report)).Status);
        var (historyStore, historyOutputs) = Workspace();
        TestAssert.Equal(StorageStatus.UnsupportedVersion, (await historyStore.SaveReportAsync(old)).Status);
        TestAssert.Equal(StorageStatus.NotFound, (await historyStore.LoadReportAsync(old.Request.RunId)).Status);
        TestAssert.True(!File.Exists(Path.Combine(historyOutputs, "reports", $"{old.Request.RunId:D}.json")));
    }

    private static async Task UnknownReportVersionsAreRejectedWithoutOverwrite()
    {
        var (store, outputs) = Workspace();
        var old = JsonSerializer.Deserialize<RunReport>(OfficialOffsetTests.LegacyV1Json)!;
        var directory = Path.Combine(outputs, "reports");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{old.Request.RunId:D}.json");
        foreach (var version in new[] { -1, 0, 3, 99 })
        {
            var text = OfficialOffsetTests.LegacyV1Json.Replace("\"FormatVersion\":1", $"\"FormatVersion\":{version}");
            await File.WriteAllTextAsync(path, text);
            var before = await File.ReadAllBytesAsync(path);
            var result = await store.LoadReportAsync(old.Request.RunId);
            TestAssert.Equal(StorageStatus.UnsupportedVersion, result.Status);
            TestAssert.True(result.Value is null);
            TestAssert.Equal(StorageStatus.AlreadyExists, (await store.SaveReportAsync(old)).Status);
            await AssertBytesEqualAsync(before, path);
        }
    }

    private static async Task SettingsAndRecoveryVersionTwoAreRejectedWithoutOverwrite()
    {
        var (store, outputs) = Workspace();
        Directory.CreateDirectory(outputs);
        var settings = ModeSettings.CreateDefault();
        TestAssert.Equal(1, settings.FormatVersion);
        var settingsPath = Path.Combine(outputs, "settings.json");
        var settingsText = JsonSerializer.Serialize(settings).Replace("\"FormatVersion\":1", "\"FormatVersion\":2");
        await File.WriteAllTextAsync(settingsPath, settingsText);
        var settingsBytes = await File.ReadAllBytesAsync(settingsPath);
        TestAssert.Equal(StorageStatus.UnsupportedVersion, (await store.LoadSettingsAsync()).Status);
        TestAssert.Equal(StorageStatus.UnsupportedVersion, (await store.SaveSettingsAsync(settings)).Status);
        await AssertBytesEqualAsync(settingsBytes, settingsPath);
        var recovery = Recovery(TestData.Report());
        TestAssert.Equal(1, recovery.FormatVersion);
        var recoveryDirectory = Path.Combine(outputs, "recovery");
        Directory.CreateDirectory(recoveryDirectory);
        var recoveryPath = Path.Combine(recoveryDirectory, $"{recovery.RunId:D}.json");
        var recoveryText = JsonSerializer.Serialize(recovery).Replace("\"FormatVersion\":1", "\"FormatVersion\":2");
        await File.WriteAllTextAsync(recoveryPath, recoveryText);
        var recoveryBytes = await File.ReadAllBytesAsync(recoveryPath);
        TestAssert.Equal(StorageStatus.UnsupportedVersion, (await store.LoadRecoveryAsync(recovery.RunId)).Status);
        TestAssert.Equal(StorageStatus.UnsupportedVersion, (await store.SaveRecoveryAsync(recovery)).Status);
        await AssertBytesEqualAsync(recoveryBytes, recoveryPath);
    }

    private static async Task V2CompletedReportWithoutEvidenceIsCorrupt()
    {
        var (store, outputs) = Workspace();
        var old = JsonSerializer.Deserialize<RunReport>(OfficialOffsetTests.LegacyV1Json)!;
        var directory = Path.Combine(outputs, "reports");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{old.Request.RunId:D}.json");
        var text = OfficialOffsetTests.LegacyV1Json.Replace("\"FormatVersion\":1", "\"FormatVersion\":2");
        await File.WriteAllTextAsync(path, text);
        var before = await File.ReadAllBytesAsync(path);
        var loaded = await store.LoadReportAsync(old.Request.RunId);
        TestAssert.Equal(StorageStatus.Corrupt, loaded.Status);
        TestAssert.True(loaded.Value is null);
        TestAssert.Equal(StorageStatus.AlreadyExists, (await store.SaveReportAsync(old)).Status);
        await AssertBytesEqualAsync(before, path);
    }

    private static async Task ThreeModesRoundTripWithoutOverwriting()
    {
        var (store, _) = Workspace();
        TestAssert.Equal(StorageStatus.NotFound, (await store.LoadSettingsAsync()).Status);
        var settings = ModeSettings.CreateDefault();
        TestAssert.True(settings.Modes.All(mode => mode.CoreOffsetMHz == 0 && mode.EnabledRunId is null));
        foreach (var mode in Enum.GetValues<OperatingMode>())
            settings = settings.WithMode(Config(mode, (int)mode * 10));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(settings)).Status);
        var loaded = (await store.LoadSettingsAsync()).Value!;
        foreach (var mode in Enum.GetValues<OperatingMode>())
            TestAssert.Equal((int)mode * 10, loaded.Modes.Single(m => m.Mode == mode).CoreOffsetMHz);
        var copy = JsonSerializer.Deserialize<ModeSettings>(JsonSerializer.Serialize(settings))!;
        TestAssert.Equal(3, copy.Modes.Count);
        TestAssert.Equal(20, copy.Modes.Single(m => m.Mode == OperatingMode.Turbo).CoreOffsetMHz);
        var powers = new double[] { 45 };
        var config = new ModeConfiguration(OperatingMode.Office, powers, new[] { 1200 });
        powers[0] = 1;
        TestAssert.Equal(45d, config.CpuPowerLimitsW[0]);
        TestAssert.Throws<ArgumentException>(() => new ModeSettings(1, new[] { config, config, config }));
    }

    private static async Task CorruptAndUnknownSettingsArePreserved()
    {
        var (store, outputs) = Workspace();
        Directory.CreateDirectory(outputs);
        var path = Path.Combine(outputs, "settings.json");
        foreach (var (text, status) in new[] { ("broken", StorageStatus.Corrupt), ("{\"FormatVersion\":99}", StorageStatus.UnsupportedVersion) })
        {
            await File.WriteAllTextAsync(path, text);
            var loaded = await store.LoadSettingsAsync();
            TestAssert.Equal(status, loaded.Status);
            TestAssert.True(loaded.Value is null);
            TestAssert.Equal(status, (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
            TestAssert.Equal(text, await File.ReadAllTextAsync(path));
        }
    }

    private static async Task InterruptedWriteKeepsOriginalAndBackup()
    {
        var (store, outputs) = Workspace();
        var first = ModeSettings.CreateDefault();
        var second = first.WithMode(Config(OperatingMode.Office, 10));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(first)).Status);
        var path = Path.Combine(outputs, "settings.json");
        var original = await File.ReadAllTextAsync(path);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        TestAssert.Equal(StorageStatus.Cancelled, (await store.SaveSettingsAsync(second, cancelled.Token)).Status);
        TestAssert.Equal(original, await File.ReadAllTextAsync(path));
        await File.WriteAllTextAsync(Path.Combine(outputs, ".interrupted.tmp"), "partial");
        TestAssert.Equal(StorageStatus.Success, (await store.LoadSettingsAsync()).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(second)).Status);
        TestAssert.Equal(original, await File.ReadAllTextAsync(Path.Combine(outputs, "settings.previous.json")));
        await File.WriteAllTextAsync(Path.Combine(outputs, "settings.previous.json"), "broken backup");
        var intact = await File.ReadAllTextAsync(path);
        TestAssert.Equal(StorageStatus.Corrupt, (await store.SaveSettingsAsync(first)).Status);
        TestAssert.Equal(intact, await File.ReadAllTextAsync(path));
    }

    private static async Task ReportIsImmutableAndJsonRoundTrips()
    {
        var (store, outputs) = Workspace();
        var report = TestData.Report();
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(report)).Status);
        var path = Path.Combine(outputs, "reports", $"{report.Request.RunId:D}.json");
        var original = await File.ReadAllTextAsync(path);
        TestAssert.Equal(StorageStatus.AlreadyExists, (await store.SaveReportAsync(report)).Status);
        TestAssert.Equal(original, await File.ReadAllTextAsync(path));
        var loaded = await store.LoadReportAsync(report.Request.RunId);
        TestAssert.Equal(StorageStatus.Success, loaded.Status);
        TestAssert.Equal(report.CpuRecommendation, loaded.Value!.CpuRecommendation);
        TestAssert.True(RecommendationEligibility.Validate(loaded.Value, OperatingMode.Office,
            TestData.Identity, TestData.Versions, "fixture-interface-v1").IsEligible);
        TestAssert.Equal(StorageStatus.NotFound, (await store.LoadReportAsync(Guid.NewGuid())).Status);
        await File.WriteAllTextAsync(path, "broken report");
        TestAssert.Equal(StorageStatus.Corrupt, (await store.LoadReportAsync(report.Request.RunId)).Status);
        TestAssert.Equal(StorageStatus.AlreadyExists, (await store.SaveReportAsync(report)).Status);
        TestAssert.Equal("broken report", await File.ReadAllTextAsync(path));
    }

    private static async Task RecoveryOriginalStateCannotBeChangedOrCleared()
    {
        var (store, outputs) = Workspace();
        var report = TestData.Report();
        var original = Recovery(report);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(original)).Status);
        var updated = new RecoveryRecord(1, original.RunId, original.Mode, original.Identity,
            original.OriginalState, "fixture-applied-update", new(RecoveryStatus.Restored));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(updated)).Status);
        var path = Path.Combine(outputs, "recovery", $"{original.RunId:D}.json");
        var backup = Path.Combine(outputs, "recovery", $"{original.RunId:D}.previous.json");
        var currentBytes = await File.ReadAllBytesAsync(path);
        var backupBytes = await File.ReadAllBytesAsync(backup);
        foreach (var changed in new string?[] { "fixture-replacement-B", "fixture-replacement-B", null, "" })
        {
            var replacement = new RecoveryRecord(1, original.RunId, original.Mode, original.Identity,
                changed, "fixture-other-applied", new(RecoveryStatus.Restored));
            var result = await store.SaveRecoveryAsync(replacement);
            TestAssert.Equal(StorageStatus.Conflict, result.Status);
            TestAssert.True(!string.IsNullOrWhiteSpace(result.Reason));
            var currentBytesAfterConflict = await File.ReadAllBytesAsync(path);
            TestAssert.True(currentBytes.SequenceEqual(currentBytesAfterConflict));
            var backupBytesAfterConflict = await File.ReadAllBytesAsync(backup);
            TestAssert.True(backupBytes.SequenceEqual(backupBytesAfterConflict));
            TestAssert.Equal(original.OriginalState, (await store.LoadRecoveryAsync(original.RunId)).Value!.OriginalState);
        }
    }

    private static async Task RecoveryUpdatesPreserveFirstOriginalState()
    {
        var (store, outputs) = Workspace();
        var report = TestData.Report();
        var unknown = new RecoveryRecord(1, report.Request.RunId, report.Request.Mode, TestData.Identity,
            null, null, new(RecoveryStatus.NotAttempted));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(unknown)).Status);
        foreach (var applied in new[] { "fixture-applied-A", "fixture-applied-B", "fixture-applied-C" })
        {
            var update = new RecoveryRecord(1, unknown.RunId, unknown.Mode, unknown.Identity,
                "fixture-first-original-A", applied, new(RecoveryStatus.Restored, "fixture-result-update"));
            TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(update)).Status);
            var loaded = (await store.LoadRecoveryAsync(unknown.RunId)).Value!;
            TestAssert.Equal("fixture-first-original-A", loaded.OriginalState);
            TestAssert.Equal(applied, loaded.AppliedState);
            TestAssert.Equal(RecoveryStatus.Restored, loaded.Result.Status);
            TestAssert.Equal("fixture-result-update", loaded.Result.Reason);
        }
        var backupPath = Path.Combine(outputs, "recovery", $"{unknown.RunId:D}.previous.json");
        var backup = JsonSerializer.Deserialize<RecoveryRecord>(await File.ReadAllTextAsync(backupPath))!;
        TestAssert.Equal("fixture-first-original-A", backup.OriginalState);
        TestAssert.Equal("fixture-applied-B", backup.AppliedState);
    }
    private static async Task RecoveryCorruptionDisablesReferences()
    {
        var (store, outputs) = Workspace();
        var report = TestData.Report();
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(report)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(Recovery(report))).Status);
        var recovery = await store.LoadRecoveryAsync(report.Request.RunId);
        TestAssert.Equal("fixture-only-original-token", recovery.Value!.OriginalState);
        var enabled = ModeSettings.CreateDefault().WithMode(Config(OperatingMode.Office, enabled: report.Request.RunId));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(enabled)).Status);
        var path = Path.Combine(outputs, "recovery", $"{report.Request.RunId:D}.json");
        await File.WriteAllTextAsync(path, "broken recovery");
        TestAssert.Equal(StorageStatus.Corrupt, (await store.LoadRecoveryAsync(report.Request.RunId)).Status);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.LoadSettingsAsync()).Status);
        TestAssert.True((await store.LoadSettingsAsync()).Value is null);
        TestAssert.Equal(StorageStatus.Corrupt, (await store.SaveRecoveryAsync(Recovery(report))).Status);
        TestAssert.Equal("broken recovery", await File.ReadAllTextAsync(path));
    }

    private static async Task EnableRequiresEligibleReportAndRecovery()
    {
        var (store, _) = Workspace();
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(ModeSettings.CreateDefault())).Status);
        var report = TestData.Report();
        var enabled = ModeSettings.CreateDefault().WithMode(Config(OperatingMode.Office, enabled: report.Request.RunId));
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(enabled)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(report)).Status);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(enabled)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(Recovery(report))).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(enabled)).Status);
        TestAssert.Equal<Guid?>(report.Request.RunId, (await store.LoadSettingsAsync()).Value!.Modes[0].EnabledRunId);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(enabled.WithMode(Config(OperatingMode.Office, 1, report.Request.RunId)))).Status);
        var other = ModeSettings.CreateDefault().WithMode(Config(OperatingMode.Gaming, enabled: report.Request.RunId));
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(other)).Status);
        var failed = TestData.Copy(TestData.Report(), status: RunStatus.Aborted);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(failed)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(Recovery(failed))).Status);
        TestAssert.Equal(StorageStatus.InvalidReference, (await store.SaveSettingsAsync(
            ModeSettings.CreateDefault().WithMode(Config(OperatingMode.Office, enabled: failed.Request.RunId)))).Status);
    }

    private static async Task WriteFailureIsNotEnableSuccess()
    {
        var (store, outputs) = Workspace();
        var settings = ModeSettings.CreateDefault();
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(settings)).Status);
        var report = TestData.Report();
        TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(report)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(Recovery(report))).Status);
        var path = Path.Combine(outputs, "settings.json");
        var original = await File.ReadAllTextAsync(path);
        using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            TestAssert.Equal(StorageStatus.Failed, (await store.SaveSettingsAsync(settings.WithMode(
                Config(OperatingMode.Office, enabled: report.Request.RunId)))).Status);
        }
        TestAssert.Equal(original, await File.ReadAllTextAsync(path));
    }

    private static async Task ExternalAndReparsePathsAreRejected()
    {
        string root = TestData.WorkspacePath(".");
        string parent = Path.GetDirectoryName(root)!;
        foreach (string outside in new[] { Path.Combine(parent, "unrelated-project", "src"), parent, Path.Combine(root, "Archive"),
            Path.Combine(root, ".test-data", "..", "aRCHive", "old-run"),
            Path.GetPathRoot(root)!, root + "-outside", Path.Combine(root, "..", "outside"), "." })
            TestAssert.Throws<ArgumentException>(() => new JsonStore(outside,
                TestData.Identity, TestData.Versions, "fixture-interface-v1"));
        _ = new JsonStore(Path.Combine(root, "Archive-copy"), TestData.Identity, TestData.Versions, "fixture-interface-v1");
        var (store, outputs) = Workspace();
        Directory.CreateDirectory(outputs);
        var localTarget = Path.Combine(Path.GetDirectoryName(outputs)!, "link-target");
        Directory.CreateDirectory(localTarget);
        var link = Path.Combine(outputs, "reports");
        Directory.CreateSymbolicLink(link, localTarget);
        TestAssert.Equal(StorageStatus.InvalidPath, (await store.SaveReportAsync(TestData.Report())).Status);
        TestAssert.Equal(StorageStatus.InvalidPath, (await store.LoadSettingsAsync()).Status);
        TestAssert.Equal(StorageStatus.InvalidPath, (await store.ClearEnabledIntentAsync(OperatingMode.Office, null)).Status);
        AssertHistoryBlocked(await store.CheckRecoveryHistoryAsync(), "reports");
        AssertHistoryBlocked(await JsonStore.CheckRecoveryHistoryWithoutSourceAsync(Path.GetDirectoryName(outputs)!), "reports");
        TestAssert.Throws<ArgumentException>(() => new JsonStore(link, TestData.Identity,
            TestData.Versions, "fixture-interface-v1"));
        TestAssert.Equal(0, Directory.GetFiles(localTarget).Length);
    }

    private static async Task MissingFieldsDuplicatesAndWrongSourcesAreRejected()
    {
        var (store, outputs) = Workspace();
        Directory.CreateDirectory(outputs);
        var path = Path.Combine(outputs, "settings.json");
        var json = JsonSerializer.Serialize(ModeSettings.CreateDefault());
        foreach (var broken in new[]
        {
            "{\"FormatVersion\":1}", "{\"FormatVersion\":\"bad\"}", json.Replace("\"Mode\":0,", ""),
            json.Replace("\"FormatVersion\":1", "\"FormatVersion\":1,\"FormatVersion\":1"),
            json.Replace("\"FormatVersion\":1", "\"FormatVersion\":1,\"UnknownSafetyClaim\":true")
        })
        {
            await File.WriteAllTextAsync(path, broken);
            TestAssert.Equal(StorageStatus.Corrupt, (await store.LoadSettingsAsync()).Status);
        }
        var report = TestData.Copy(TestData.Report(), identity: TestData.Identity with { MachineModel = "other" });
        TestAssert.Equal(StorageStatus.SourceMismatch, (await store.SaveReportAsync(report)).Status);
        TestAssert.Equal(StorageStatus.InvalidPath, (await store.LoadReportAsync(Guid.Empty)).Status);
    }
}

internal static class TestAssert
{
    internal static void True(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Assertion failed.");
    }

    internal static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}; actual {actual}.");
    }

    internal static void Throws<T>(Action body) where T : Exception
    {
        try { body(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
