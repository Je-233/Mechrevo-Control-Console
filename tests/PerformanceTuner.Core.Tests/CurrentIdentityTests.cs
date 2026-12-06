using Microsoft.UI.Dispatching;
using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class CurrentIdentityTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(SourceProblemsNameMissingAndChangedFields), SourceProblemsNameMissingAndChangedFields),
        (nameof(CurrentReaderUsesIndependentModelsAndComponentVersions), ControllerFixture.Case(CurrentReaderUsesIndependentModelsAndComponentVersions)),
        (nameof(CurrentReaderRejectsDifferentHardwareOrWorkload), ControllerFixture.Case(CurrentReaderRejectsDifferentHardwareOrWorkload)),
        (nameof(CurrentReaderIdentifiesUnconnectedComponents), ControllerFixture.Case(CurrentReaderIdentifiesUnconnectedComponents)),
        (nameof(CurrentSourceLoadsMatchingHistoryWithoutControl), ControllerFixture.Case(CurrentSourceLoadsMatchingHistoryWithoutControl)),
        (nameof(CurrentVersionChangeRejectsCachedReportAndRecovery), ControllerFixture.Case(CurrentVersionChangeRejectsCachedReportAndRecovery)),
        (nameof(CurrentDriverChangeClearsPriorEnabledIntentFromView), ControllerFixture.Case(CurrentDriverChangeClearsPriorEnabledIntentFromView)),
        (nameof(ConflictingSecondReadRevokesHistoricalIntent), ControllerFixture.Case(ConflictingSecondReadRevokesHistoricalIntent)),
        (nameof(LostIdentityDoesNotShowOldOffset), ControllerFixture.Case(LostIdentityDoesNotShowOldOffset)),
        (nameof(ForeignFixedStoreReportIsNotDisplayed), ControllerFixture.Case(ForeignFixedStoreReportIsNotDisplayed)),
        (nameof(FailedSourceReadKeepsRecoveryVisible), ControllerFixture.Case(FailedSourceReadKeepsRecoveryVisible)),
        (nameof(ExitCancelsCurrentSourceRead), ControllerFixture.Case(ExitCancelsCurrentSourceRead))
    };

    private static void SourceProblemsNameMissingAndChangedFields()
    {
        var id = TestData.Identity;
        var missing = id with { MachineModel = "unknown", OfficialDriverVersion = null, GpuWorkloadVersion = " " };
        var message = RecommendationEligibility.SourceProblem(missing, missing, TestData.Versions, id.HardwareInterfaceVersion)!;
        foreach (var field in new[] { "整机型号", "官方驱动版本", "GPU 负载版本" }) TestAssert.True(message.Contains(field));
        var changed = RecommendationEligibility.SourceProblem(id, id with { CpuWorkloadVersion = "v2" }, TestData.Versions with { Cpu = "v2" }, id.HardwareInterfaceVersion)!;
        TestAssert.True(changed.Contains("CPU 负载版本"));
    }

    private static (string? Machine, string? Cpu, string? Gpu, string? Detail) Models(CancellationToken _) =>
        (TestData.Identity.MachineModel, TestData.Identity.CpuModel, TestData.Identity.GpuModel, null);

    private static async Task CurrentReaderUsesIndependentModelsAndComponentVersions()
    {
        var f = new ControllerFixture();
        f.Hardware.Capabilities = f.Hardware.Capabilities with { ControlVerified = false, RecoveryVerified = false };
        var read = await CurrentSourceReader.ReadAsync(Models, f.Hardware, f.Runner, BlenderCpuStage.WorkloadId, default);
        TestAssert.Equal(ControlStatus.Success, read.Status); TestAssert.Equal(TestData.Identity, read.Value!.Identity);
        TestAssert.Equal(0, f.Hardware.Acquisitions); TestAssert.Equal(0, f.Runner.Calls);
    }

    private static async Task CurrentReaderRejectsDifferentHardwareOrWorkload()
    {
        var f = new ControllerFixture();
        var other = TestData.Identity with { CpuWorkloadVersion = "other", GpuModel = "other-card" };
        f.Hardware.Capabilities = f.Hardware.Capabilities with { Identity = other, Versions = TestData.Versions with { Gpu = "other-GPU-version" } };
        var read = await CurrentSourceReader.ReadAsync(Models, f.Hardware, f.Runner, BlenderCpuStage.WorkloadId, default);
        TestAssert.True(read.Value is null && read.Reason!.Contains("GPU 型号") && read.Reason.Contains("CPU 负载版本"));
        f.Hardware.Capabilities = f.Hardware.Capabilities with { Identity = TestData.Identity };
        read = await CurrentSourceReader.ReadAsync(Models, f.Hardware, f.Runner, BlenderCpuStage.WorkloadId, default);
        TestAssert.True(read.Value is null && read.Reason!.Contains("GPU 负载版本"));
    }

    private static async Task CurrentReaderIdentifiesUnconnectedComponents()
    {
        var read = await CurrentSourceReader.ReadAsync(Models, new UnavailableHardwareSession(), new UnavailableBenchmarkRunner(), BlenderCpuStage.WorkloadId, default);
        var stage = new BlenderCpuStageContext(Guid.NewGuid(), OperatingMode.Office, 45, BlenderCpuStagePhase.Scan, 1);
        TestAssert.True(read.Value is null && read.Status == ControlStatus.Unavailable);
        foreach (var field in new[] { "官方驱动版本", "控制接口版本", "CPU 负载版本", "GPU 负载版本", stage.WorkloadId })
            TestAssert.True(read.Reason!.Contains(field));
        var f = new ControllerFixture();
        var ambiguous = await CurrentSourceReader.ReadAsync(_ => (Models(default).Machine, Models(default).Cpu, null, "存在两块候选显卡"), f.Hardware, f.Runner, BlenderCpuStage.WorkloadId, default);
        TestAssert.True(ambiguous.Value is null && ambiguous.Reason!.Contains("GPU 型号") && ambiguous.Reason.Contains("两块候选"));
    }

    private sealed class Fixture
    {
        internal readonly ControllerFixture Hardware = new();
        internal readonly string Root = TestData.WorkspacePath(Path.Combine(".test-data", "current-identity", Guid.NewGuid().ToString("N")));
        internal TrustedSource Current = new(TestData.Identity, TestData.Versions, TestData.Identity.HardwareInterfaceVersion!);
        internal Func<CancellationToken, Task<HardwareResult<TrustedSource>>> Read;
        internal readonly MainViewModel Model;
        internal readonly RunReport Report = TestData.Report();
        internal Fixture(IBenchmarkRunner? runner = null)
        {
            Hardware.Hardware.Capabilities = Hardware.Hardware.Capabilities with { ControlVerified = false };
            Read = _ => Task.FromResult(new HardwareResult<TrustedSource>(ControlStatus.Success, Current));
            Model = new(new DispatcherQueue(), Hardware.Hardware, runner ?? Hardware.Runner, Hardware.Monitor, null, Hardware.Official,
                readCurrentSource: t => Read(t), workspaceRoot: Root);
            Model.ReportId = Report.Request.RunId.ToString();
        }
        internal string RecoveryPath => Path.Combine(Root, "outputs", "recovery", Report.Request.RunId.ToString("D") + ".json");
        internal async Task SeedAsync()
        {
            var store = new JsonPerformanceStore(Root, Current);
            TestAssert.Equal(StorageStatus.Success, (await store.SaveReportAsync(Report, default)).Status);
            TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(new(1, Report.Request.RunId, Report.Request.Mode,
                Current.Identity, "original", null, new(RecoveryStatus.Restored)), default)).Status);
        }
        internal void AssertNoControl()
        {
            TestAssert.True(!Model.CanStart && !Model.CanApply);
            TestAssert.Equal(0, Hardware.Hardware.Acquisitions); TestAssert.Equal(0, Hardware.Hardware.Writes);
            TestAssert.Equal(0, Hardware.Runner.Calls); TestAssert.Equal(0, Hardware.Official.Writes);
        }
    }

    private static async Task CurrentSourceLoadsMatchingHistoryWithoutControl()
    {
        var f = new Fixture(); await f.SeedAsync(); var before = File.ReadAllBytes(f.RecoveryPath);
        await f.Model.InitializeAsync(); await f.Model.LoadReportAsync();
        TestAssert.Equal(f.Report.Request.RunId, f.Model.DisplayReport!.Request.RunId);
        TestAssert.True(!f.Model.RecoveryText.Contains(f.Report.Request.RunId.ToString())); f.AssertNoControl();
        TestAssert.True(before.SequenceEqual(File.ReadAllBytes(f.RecoveryPath)));
    }

    private static async Task CurrentVersionChangeRejectsCachedReportAndRecovery()
    {
        var f = new Fixture(); await f.SeedAsync(); var before = File.ReadAllBytes(f.RecoveryPath);
        await f.Model.InitializeAsync(); await f.Model.LoadReportAsync(); TestAssert.True(f.Model.DisplayReport is not null);
        f.Current = f.Current with { Identity = f.Current.Identity with { CpuWorkloadVersion = "v2" }, Versions = f.Current.Versions with { Cpu = "v2" } };
        await f.Model.LoadReportAsync();
        TestAssert.True(f.Model.DisplayReport is null && f.Model.ReportMessage.Contains("CPU 负载版本"));
        TestAssert.True(f.Model.RecoveryText.Contains(f.Report.Request.RunId.ToString()) && f.Model.RecoveryText.Contains("CPU 负载版本"));
        TestAssert.True(before.SequenceEqual(File.ReadAllBytes(f.RecoveryPath))); f.AssertNoControl();
        TestAssert.True(await f.Model.StopForExitAsync());
    }

    private static async Task FailedSourceReadKeepsRecoveryVisible()
    {
        var f = new Fixture(); await f.SeedAsync(); await f.Model.InitializeAsync(); await f.Model.LoadReportAsync();
        TestAssert.True(f.Model.DisplayReport is not null);
        f.Read = _ => throw new IOException("fixture identity reader failed");
        await f.Model.RefreshReadinessAsync();
        TestAssert.True(f.Model.DisplayReport is null && f.Model.ReportMessage.Contains("fixture identity reader failed"));
        TestAssert.True(f.Model.RecoveryText.Contains(f.Report.Request.RunId.ToString())); f.AssertNoControl();
        f.Read = _ => Task.FromResult(new HardwareResult<TrustedSource>(ControlStatus.Unavailable, f.Current, "缺少官方驱动版本"));
        await f.Model.LoadReportAsync();
        TestAssert.True(f.Model.DisplayReport is null && f.Model.ReportMessage.Contains("官方驱动版本"));
        TestAssert.True(await f.Model.StopForExitAsync());
    }

    private static async Task CurrentDriverChangeClearsPriorEnabledIntentFromView()
    {
        var f = new Fixture(); var (settings, saved) = await SeedEnabledAsync(f);
        f.Current = f.Current with { Identity = f.Current.Identity with { OfficialDriverVersion = "fixture-driver-v2" } };
        await f.Model.RefreshReadinessAsync();
        TestAssert.True(!f.Model.CanDisable && f.Model.IntentText.Contains("未知") && f.Model.RecoveryText.Contains("官方驱动版本"));
        TestAssert.True(saved.SequenceEqual(File.ReadAllBytes(settings))); f.AssertNoControl();
    }

    private static async Task<(string Path, byte[] Bytes)> SeedEnabledAsync(Fixture f)
    {
        await f.SeedAsync(); var request = f.Report.Request;
        var store = new JsonPerformanceStore(f.Root, f.Current);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(new(1, request.RunId, request.Mode,
            f.Current.Identity, "original", "applied", new(RecoveryStatus.NotAttempted)), default)).Status);
        var enabled = ModeSettings.CreateDefault().WithMode(new(request.Mode, request.CpuPowerLimitsW, request.GpuLockedClocksMHz, request.CoreOffsetMHz, request.RunId));
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(enabled, default)).Status);
        f.Hardware.Hardware.Capabilities = f.Hardware.Hardware.Capabilities with { ControlVerified = true };
        await f.Model.InitializeAsync(); TestAssert.True(f.Model.CanDisable && f.Model.IntentText.Contains("已启用"));
        var settings = Path.Combine(f.Root, "outputs", "settings.json"); return (settings, File.ReadAllBytes(settings));
    }

    private sealed class VersionOnlyRunner : IBenchmarkRunner
    {
        internal BenchmarkVersions Versions = TestData.Versions;
        public Task<HardwareResult<BenchmarkVersions>> GetAvailabilityAsync(CancellationToken token) =>
            Task.FromResult(new HardwareResult<BenchmarkVersions>(ControlStatus.Success, Versions));
        public Task<HardwareResult<MeasurementPoint>> MeasureAsync(BenchmarkRequest request, CancellationToken token) => throw new InvalidOperationException("Identity check started measurement.");
    }

    private static async Task ConflictingSecondReadRevokesHistoricalIntent()
    {
        foreach (var field in new[] { "官方驱动版本", "GPU 负载版本" })
        {
            var runner = new VersionOnlyRunner(); var f = new Fixture(runner); var (path, before) = await SeedEnabledAsync(f);
            await f.Model.LoadReportAsync(); TestAssert.True(f.Model.DisplayReport is not null);
            if (field == "官方驱动版本") f.Hardware.Hardware.Capabilities = f.Hardware.Hardware.Capabilities with
                { ControlVerified = false, Identity = TestData.Identity with { OfficialDriverVersion = "other-driver" } };
            else runner.Versions = TestData.Versions with { Gpu = "other-workload" };
            await f.Model.RefreshReadinessAsync();
            TestAssert.True(f.Model.DisplayReport is null && !f.Model.CanDisable && f.Model.ReportMessage.Contains(field));
            TestAssert.True(f.Model.RecoveryText.Contains(f.Report.Request.RunId.ToString()));
            await f.Model.DisableAsync(); TestAssert.True(before.SequenceEqual(File.ReadAllBytes(path))); f.AssertNoControl();
        }
    }

    private static async Task LostIdentityDoesNotShowOldOffset()
    {
        var f = new Fixture(); var store = new JsonPerformanceStore(f.Root, f.Current);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(ModeSettings.CreateDefault(), default)).Status);
        f.Hardware.Hardware.Store = null; f.Hardware.Hardware.Capabilities = f.Hardware.Hardware.Capabilities with { ControlVerified = true };
        f.Model.CpuDraft = "45"; f.Model.GpuDraft = "1200"; await f.Model.InitializeAsync();
        TestAssert.True(f.Model.CanStart && f.Model.OfficialOffsetText.Contains("0 MHz"));
        await f.Model.RequestStartAsync(); TestAssert.True(f.Model.DisplayReport?.Status == RunStatus.Completed);
        f.Read = _ => Task.FromResult(new HardwareResult<TrustedSource>(ControlStatus.Unavailable, Reason: "设备身份读取失败"));
        await f.Model.RefreshReadinessAsync();
        TestAssert.True(f.Model.OfficialOffsetText.Contains("未知") && !f.Model.OfficeCardSummary.Contains("0 MHz"));
    }

    private static async Task ForeignFixedStoreReportIsNotDisplayed()
    {
        var f = new ControllerFixture(); var report = TestData.Report();
        f.Store.Reports[report.Request.RunId] = TestData.Copy(report, identity: report.Identity with { OfficialDriverVersion = "foreign" });
        var model = new MainViewModel(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, f.Official, workspaceRoot: f.WorkspaceRoot);
        model.ReportId = report.Request.RunId.ToString(); await model.LoadReportAsync();
        TestAssert.True(model.DisplayReport is null && !model.CanApply && model.ReportMessage.Contains("官方驱动版本"));
    }

    private static async Task ExitCancelsCurrentSourceRead()
    {
        var f = new Fixture(); var entered = ControllerFixture.Signal(); var cancelled = ControllerFixture.Signal(); var release = ControllerFixture.Signal();
        f.Read = async t =>
        {
            using var registration = t.Register(() => cancelled.TrySetResult()); entered.TrySetResult();
            await release.Task; return new(ControlStatus.Success, f.Current);
        };
        var load = f.Model.LoadReportAsync(); await entered.Task;
        var exit = f.Model.StopForExitAsync(); await cancelled.Task; TestAssert.True(!exit.IsCompleted);
        release.TrySetResult(); await load; TestAssert.True(await exit);
        TestAssert.True(f.Model.DisplayReport is null && !Directory.Exists(Path.Combine(f.Root, "outputs"))); f.AssertNoControl();
    }
}
