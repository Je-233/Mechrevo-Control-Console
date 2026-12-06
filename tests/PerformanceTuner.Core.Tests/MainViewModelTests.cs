using Microsoft.UI.Dispatching;
using PerformanceTuner.App;
using PerformanceTuner.Core;
namespace PerformanceTuner.Core.Tests;
internal static class MainViewModelTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(MeasurementUiRunsAndDisplaysWithoutAutoApply), ControllerFixture.Case(MeasurementUiRunsAndDisplaysWithoutAutoApply)),
        (nameof(MeasurementUiUnavailableNeverWrites), ControllerFixture.Case(MeasurementUiUnavailableNeverWrites)),
        (nameof(StartupShowsPriorRecoveryBeforeCapabilitiesAndAllowsExit), ControllerFixture.Case(StartupShowsPriorRecoveryBeforeCapabilitiesAndAllowsExit)),
        (nameof(FullExitWaitsForStartupHistoryCheck), ControllerFixture.Case(FullExitWaitsForStartupHistoryCheck)),
        (nameof(FullExitCancelsReadinessOfficialRead), ControllerFixture.Case(FullExitCancelsReadinessOfficialRead)),
        (nameof(ReadyRunRechecksDiskHistoryBeforeWriting), ControllerFixture.Case(ReadyRunRechecksDiskHistoryBeforeWriting)),
        (nameof(MeasurementUiStopsAndRestores), ControllerFixture.Case(MeasurementUiStopsAndRestores)),
        (nameof(MeasurementUiDraftsStayIndependent), ControllerFixture.Case(MeasurementUiDraftsStayIndependent)),
        (nameof(MeasurementUiRejectsChangedBaseline), ControllerFixture.Case(MeasurementUiRejectsChangedBaseline)),
        (nameof(MeasurementUiFailureNeverOffersRecommendation), ControllerFixture.Case(MeasurementUiFailureNeverOffersRecommendation)),
        (nameof(MeasurementUiExitWaitsForRunCleanup), ControllerFixture.Case(MeasurementUiExitWaitsForRunCleanup)),
        (nameof(MeasurementUiExitCancelsBaselineRead), ControllerFixture.Case(MeasurementUiExitCancelsBaselineRead)),
        (nameof(MeasurementUiExternalChangeRefreshesIntent), ControllerFixture.Case(MeasurementUiExternalChangeRefreshesIntent)),
        (nameof(CpuShortLoadRequiresExplicitRequestAndStaysDiagnostic), ControllerFixture.Case(CpuShortLoadRequiresExplicitRequestAndStaysDiagnostic)),
        (nameof(CpuShortLoadCanBeCancelled), ControllerFixture.Case(CpuShortLoadCanBeCancelled)),
        (nameof(CpuShortLoadFailureDoesNotCreateFormalReport), ControllerFixture.Case(CpuShortLoadFailureDoesNotCreateFormalReport)),
        (nameof(CpuShortLoadExitWaitsForCleanup), ControllerFixture.Case(CpuShortLoadExitWaitsForCleanup))
    };
    private static MainViewModel Create(ControllerFixture f, ICpuShortLoadRunner? cpuShortLoadRunner = null) =>
        new(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, f.Official, cpuShortLoadRunner, workspaceRoot: f.WorkspaceRoot);
    private static async Task MeasurementUiRunsAndDisplaysWithoutAutoApply()
    {
        var f = new ControllerFixture(); var vm = Create(f);
        vm.CpuDraft = "45"; vm.GpuDraft = "1200";
        await vm.InitializeAsync();
        TestAssert.True(vm.CanStart);
        await vm.RequestStartAsync();
        TestAssert.Equal(RunStatus.Completed, vm.DisplayReport!.Status);
        TestAssert.Equal(6, vm.Rows.Count);
        TestAssert.True(vm.CanApply);
        TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
        TestAssert.Equal(1, f.Hardware.Restores);
        TestAssert.Equal(0, f.Official.Writes);
        await vm.ApplyAsync();
        TestAssert.Equal(vm.DisplayReport.Request.RunId, f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId!.Value);
    }
    private static async Task StartupShowsPriorRecoveryBeforeCapabilitiesAndAllowsExit()
    {
        var f = new ControllerFixture(); var old = Guid.NewGuid();
        f.Store.Recovery[old] = new(1, old, OperatingMode.Office, TestData.Identity, "original", "applied", new(RecoveryStatus.Failed, "readback failed"));
        f.Hardware.Capabilities = f.Hardware.Capabilities with { ControlVerified = false };
        var vm = Create(f); vm.SelectedModeIndex = -1;
        await vm.InitializeAsync();
        TestAssert.True(vm.DisabledReason.Contains(old.ToString()));
        vm.SelectedModeIndex = 1; await vm.RefreshReadinessAsync(); await vm.RequestStartAsync();
        TestAssert.True(vm.DisabledReason.Contains(old.ToString()) && !vm.CanStart);
        TestAssert.Equal(0, f.Hardware.CapabilityReads); TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Hardware.Restores);
        TestAssert.True(await vm.StopForExitAsync());
    }

    private static async Task FullExitWaitsForStartupHistoryCheck()
    {
        var f = new ControllerFixture();
        var official = new BlockingReadSession(f.Official);
        var historyStarted = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishHistory = ControllerFixture.Signal();
        f.Store.BeforeRecoveryHistoryCheck = token =>
        {
            historyStarted.SetResult(token);
            return finishHistory.Task;
        };
        var vm = new MainViewModel(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, official, workspaceRoot: f.WorkspaceRoot);
        var startup = vm.InitializeAsync();
        var historyToken = await historyStarted.Task;
        var exit = vm.StopForExitAsync();
        try
        {
            TestAssert.True(historyToken.IsCancellationRequested);
            TestAssert.True(!exit.IsCompleted);
            TestAssert.True(!official.Disposed);
        }
        finally { finishHistory.SetResult(); }

        await startup;
        TestAssert.True(await exit);
        TestAssert.True(official.Disposed);
        TestAssert.Equal(0, f.Hardware.CapabilityReads);
        TestAssert.Equal(0, official.Reads);
    }

    private static async Task FullExitCancelsReadinessOfficialRead()
    {
        var f = new ControllerFixture();
        var official = new BlockingReadSession(f.Official) { Block = true };
        var vm = new MainViewModel(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, official, workspaceRoot: f.WorkspaceRoot);
        var readiness = vm.RefreshReadinessAsync();
        await official.Entered.Task;
        TestAssert.True(await vm.StopForExitAsync());
        await readiness;
        TestAssert.True(official.Disposed);
    }

    private static async Task ReadyRunRechecksDiskHistoryBeforeWriting()
    {
        var root = TestData.WorkspacePath(Path.Combine(".test-data", "recovery-startup", Guid.NewGuid().ToString("N")));
        var f = new ControllerFixture(); var old = Guid.NewGuid();
        var store = new JsonPerformanceStore(root, f.Store.Source!);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveSettingsAsync(ModeSettings.CreateDefault(), default)).Status);
        TestAssert.Equal(StorageStatus.Success, (await store.SaveRecoveryAsync(new(1, old, OperatingMode.Office, TestData.Identity,
            "original", "applied", new(RecoveryStatus.Restored)), default)).Status);
        var vm = new MainViewModel(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, store, f.Official, workspaceRoot: root);
        vm.CpuDraft = "45"; vm.GpuDraft = "1200";
        await vm.InitializeAsync(); TestAssert.True(vm.CanStart);
        var path = Path.Combine(root, "outputs", "recovery", $"{old:D}.json");
        await File.WriteAllTextAsync(path, "{");
        await vm.RequestStartAsync();
        TestAssert.True(!vm.CanStart && !vm.CanApply && vm.RecoveryText.Contains(old.ToString()));
        TestAssert.Equal(0, f.Hardware.Acquisitions); TestAssert.Equal(0, f.Runner.Calls);
        TestAssert.Equal("{", await File.ReadAllTextAsync(path));
        TestAssert.True(!Directory.Exists(Path.Combine(root, "outputs", "reports")));
        TestAssert.True(await vm.StopForExitAsync());
    }

    private static async Task MeasurementUiUnavailableNeverWrites()
    {
        var f = new ControllerFixture(); f.Hardware.Capabilities = f.Hardware.Capabilities with { TelemetryVerified = false };
        var vm = Create(f); vm.CpuDraft = "45"; vm.GpuDraft = "1200";
        await vm.InitializeAsync(); await vm.RequestStartAsync();
        TestAssert.True(!vm.CanStart && vm.DisplayReport is null);
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Runner.Calls);
    }
    private static async Task MeasurementUiStopsAndRestores()
    {
        var f = new ControllerFixture(); var entered = ControllerFixture.Signal();
        f.Runner.Script = async (_, token) => { entered.TrySetResult(); await Task.Delay(Timeout.Infinite, token); return new(ControlStatus.Cancelled); };
        var vm = Create(f); vm.CpuDraft = "45"; vm.GpuDraft = "1200"; await vm.InitializeAsync();
        var running = vm.RequestStartAsync(); await entered.Task;
        TestAssert.True(vm.CanStop && !vm.CanSelectMode && !vm.CanEditParameters);
        await vm.StopRunAsync(); await running;
        TestAssert.Equal(RunStatus.Stopped, vm.DisplayReport!.Status);
        TestAssert.Equal(1, f.Hardware.Restores); TestAssert.True(!vm.CanApply);
    }
    private static async Task MeasurementUiDraftsStayIndependent()
    {
        var f = new ControllerFixture(); var vm = Create(f);
        vm.CpuDraft = "20,30"; vm.GpuDraft = "600,900";
        vm.SelectedModeIndex = 1; vm.CpuDraft = "35,45"; vm.GpuDraft = "900,1200";
        vm.SelectedModeIndex = 0; TestAssert.Equal("20,30", vm.CpuDraft); TestAssert.Equal("600,900", vm.GpuDraft);
        vm.CpuDraft = "30,,40"; await vm.InitializeAsync(); TestAssert.True(!vm.CanStart);
    }
    private static async Task MeasurementUiFailureNeverOffersRecommendation()
    {
        foreach (var reportFailure in new[] { false, true })
        {
            var f = new ControllerFixture(); f.Hardware.FailRestore = !reportFailure; f.Store.FailReport = reportFailure;
            var vm = Create(f); vm.CpuDraft = "45"; vm.GpuDraft = "1200"; await vm.InitializeAsync();
            await vm.RequestStartAsync();
            TestAssert.True(vm.DisplayReport!.Status != RunStatus.Completed && !vm.CanApply && !vm.CanStart);
            TestAssert.True(vm.DisplayReport.CpuRecommendation is null && vm.DisplayReport.GpuRecommendation is null);
            TestAssert.True(f.Store.Settings.Modes.All(m => m.EnabledRunId is null));
            TestAssert.True(vm.RecommendationText.StartsWith("暂无可应用的推荐"));
        }
    }
    private static async Task MeasurementUiExitWaitsForRunCleanup()
    {
        var f = new ControllerFixture(); var entered = ControllerFixture.Signal();
        f.Runner.Script = async (_, token) => { entered.TrySetResult(); await Task.Delay(Timeout.Infinite, token); return new(ControlStatus.Cancelled); };
        var vm = Create(f); vm.CpuDraft = "45"; vm.GpuDraft = "1200"; await vm.InitializeAsync();
        var running = vm.RequestStartAsync(); await entered.Task;
        var exited = await vm.StopForExitAsync(); await running;
        TestAssert.True(exited && !vm.CanStart && !vm.CanApply);
        TestAssert.Equal(1, f.Hardware.Restores); TestAssert.Equal(1, f.Hardware.Releases);
        TestAssert.True(vm.DisplayReport!.Status != RunStatus.Completed);
    }
    private sealed class BlockingReadSession(FakeOfficialOffsetSession inner) : IOfficialOffsetSession
    {
        internal bool Block;
        internal bool Disposed;
        internal int Reads;
        internal readonly TaskCompletionSource Entered = ControllerFixture.Signal();
        public event Action<OfficialOffsetChange>? Changed { add => inner.Changed += value; remove => inner.Changed -= value; }
        public async Task<HardwareResult<OfficialOffsetSnapshot>> ReadAsync(OperatingMode mode, CancellationToken token)
        {
            Reads++;
            if (Block) { Entered.TrySetResult(); await Task.Delay(Timeout.Infinite, token); }
            return await inner.ReadAsync(mode, token);
        }
        public Task<OfficialOffsetWriteResult> SaveAsync(OfficialOffsetWrite request, CancellationToken token) => inner.SaveAsync(request, token);
        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return inner.DisposeAsync();
        }
    }
    private static async Task MeasurementUiExitCancelsBaselineRead()
    {
        var f = new ControllerFixture(); var official = new BlockingReadSession(f.Official);
        var vm = new MainViewModel(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, official, workspaceRoot: f.WorkspaceRoot);
        vm.CpuDraft = "45"; vm.GpuDraft = "1200"; await vm.InitializeAsync(); official.Block = true;
        var running = vm.RequestStartAsync(); await official.Entered.Task;
        var exit = vm.StopForExitAsync(); await exit; await running;
        TestAssert.True(exit.Result); TestAssert.Equal(0, f.Hardware.Acquisitions); TestAssert.Equal(0, f.Runner.Calls);
    }
    private static async Task MeasurementUiExternalChangeRefreshesIntent()
    {
        var f = new ControllerFixture(); await f.Offsets.StopAsync(); var vm = Create(f); vm.CpuDraft = "45"; vm.GpuDraft = "1200";
        await vm.InitializeAsync();
        TestAssert.True(vm.OfficialOffsetText.Contains("0 MHz"));
        await vm.RequestStartAsync(); await vm.ApplyAsync(); await vm.RefreshReadinessAsync();
        var displayedIntent = vm.IntentText;
        vm.PropertyChanged += (_, change) =>
        {
            if (string.IsNullOrEmpty(change.PropertyName) || change.PropertyName == nameof(vm.IntentText)) displayedIntent = vm.IntentText;
        };
        var old = f.Official.Current.Evidence!;
        f.Official.Current = f.Official.Current with { Evidence = new(old.Mode, old.ProfileId, old.SourceId, old.ProtocolRevision, 10), StateToken = "fixture-external-state" };
        f.Official.Raise(new(OperatingMode.Office, f.Official.Current.SessionId, 1, OffsetChangeImpact.ActiveStateChanged));
        TestAssert.True(f.Store.Settings.Modes.Single(m => m.Mode == OperatingMode.Office).EnabledRunId is null);
        TestAssert.Equal("所选模式推荐意图：未启用；本次生效：未确认", displayedIntent);
        TestAssert.True(!vm.CanStart);
    }
    private static async Task MeasurementUiRejectsChangedBaseline()
    {
        var f = new ControllerFixture(); var vm = Create(f); vm.CpuDraft = "45"; vm.GpuDraft = "1200";
        await vm.InitializeAsync(); TestAssert.True(vm.CanStart);
        var old = f.Official.Current.Evidence!;
        f.Official.Current = f.Official.Current with { Evidence = new(old.Mode, old.ProfileId, old.SourceId, old.ProtocolRevision, old.CoreOffsetMHz + 1) };
        await vm.RequestStartAsync();
        TestAssert.Equal(0, f.Hardware.Writes); TestAssert.Equal(0, f.Runner.Calls);
        TestAssert.True(vm.DisplayReport!.Status != RunStatus.Completed && !vm.CanApply);
    }
    private static async Task CpuShortLoadRequiresExplicitRequestAndStaysDiagnostic()
    {
        var f = new ControllerFixture();
        var runner = new FakeCpuShortLoadRunner();
        var vm = Create(f, runner);

        TestAssert.True(vm.CanRunCpuShortLoad);
        TestAssert.Equal(0, runner.Calls);
        TestAssert.True(vm.DisplayReport is null && !vm.CanApply);

        await vm.RequestCpuShortLoadAsync();

        TestAssert.Equal(1, runner.Calls);
        TestAssert.True(vm.CpuShortLoadText.Contains("仅用于诊断", StringComparison.Ordinal));
        TestAssert.True(vm.DisplayReport is null && !vm.CanApply);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Runner.Calls);
    }
    private static async Task CpuShortLoadCanBeCancelled()
    {
        var f = new ControllerFixture();
        var entered = ControllerFixture.Signal();
        var runner = new FakeCpuShortLoadRunner(async token =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, token);
            return FakeCpuShortLoadRunner.Completed;
        });
        var vm = Create(f, runner);

        var run = vm.RequestCpuShortLoadAsync();
        await entered.Task;

        TestAssert.True(vm.IsCpuShortLoadRunning && vm.CanStopCpuShortLoad);
        TestAssert.True(!vm.CanSelectMode && !vm.CanRunCpuShortLoad);
        await vm.StopCpuShortLoadAsync();
        await run;

        TestAssert.True(runner.CapturedToken.IsCancellationRequested);
        TestAssert.True(!vm.IsCpuShortLoadRunning && vm.CanSelectMode);
        TestAssert.True(vm.DisplayReport is null);
        TestAssert.Equal(0, f.Hardware.Writes);
    }
    private static async Task CpuShortLoadFailureDoesNotCreateFormalReport()
    {
        var f = new ControllerFixture();
        var runner = new FakeCpuShortLoadRunner(_ => Task.FromResult(new CpuShortLoadResult(
            false, false, null, null, null, 85, "diagnostic.json", ["temperature read failed"])));
        var vm = Create(f, runner);

        await vm.RequestCpuShortLoadAsync();

        TestAssert.True(vm.CpuShortLoadText.Contains("temperature read failed", StringComparison.Ordinal));
        TestAssert.True(vm.DisplayReport is null && !vm.CanApply);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Runner.Calls);
    }
    private static async Task CpuShortLoadExitWaitsForCleanup()
    {
        var f = new ControllerFixture();
        var entered = ControllerFixture.Signal();
        var runner = new FakeCpuShortLoadRunner(async token =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, token);
            return FakeCpuShortLoadRunner.Completed;
        });
        var vm = Create(f, runner);
        var run = vm.RequestCpuShortLoadAsync();
        await entered.Task;

        TestAssert.True(await vm.StopForExitAsync());
        await run;

        TestAssert.True(runner.CapturedToken.IsCancellationRequested);
        TestAssert.True(!vm.CanRunCpuShortLoad && !vm.CanApply);
        TestAssert.True(vm.DisplayReport is null);
        TestAssert.Equal(0, f.Hardware.Writes);
    }

    private sealed class FakeCpuShortLoadRunner(
        Func<CancellationToken, Task<CpuShortLoadResult>>? run = null) : ICpuShortLoadRunner
    {
        internal static readonly CpuShortLoadResult Completed = new(
            true, false, 100, 100, 45, 67, "diagnostic.json", Array.Empty<string>());
        internal int Calls;
        internal CancellationToken CapturedToken;

        public Task<CpuShortLoadResult> RunAsync(CancellationToken token)
        {
            Calls++;
            CapturedToken = token;
            return (run ?? (_ => Task.FromResult(Completed)))(token);
        }
    }
}
