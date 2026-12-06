using Microsoft.UI.Dispatching;
using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class GamePl1ViewModelTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(GamePl1RequiresGamingAndConfiguredStage), ControllerFixture.Case(GamePl1RequiresGamingAndConfiguredStage)),
        (nameof(GamePl1DisplaysEcSettingAndActualMeasurementSeparately), ControllerFixture.Case(GamePl1DisplaysEcSettingAndActualMeasurementSeparately)),
        (nameof(GamePl1DisplaysThermalPartialWithoutSuccessOrZero), ControllerFixture.Case(GamePl1DisplaysThermalPartialWithoutSuccessOrZero)),
        (nameof(GamePl1DisplaysSavedThermalPolicyAndStop), ControllerFixture.Case(GamePl1DisplaysSavedThermalPolicyAndStop)),
        (nameof(GamePl1DisplaysLegacyPolicyAsUnknown), ControllerFixture.Case(GamePl1DisplaysLegacyPolicyAsUnknown)),
        (nameof(GamePl1BlenderCompletionStaysDiagnostic), ControllerFixture.Case(GamePl1BlenderCompletionStaysDiagnostic)),
        (nameof(GamePl1LateStopKeepsPublishedScoreAndRecoveryVisible), ControllerFixture.Case(GamePl1LateStopKeepsPublishedScoreAndRecoveryVisible)),
        (nameof(GamePl1StopWaitsForRecovery), ControllerFixture.Case(GamePl1StopWaitsForRecovery)),
        (nameof(GamePl1ExitWaitsForRecovery), ControllerFixture.Case(GamePl1ExitWaitsForRecovery)),
        (nameof(GamePl1ExitAcceptsUnconfirmedWriteBeforeWork), ControllerFixture.Case(GamePl1ExitAcceptsUnconfirmedWriteBeforeWork)),
        (nameof(GamePl1ExitCanRetryConfirmationWithoutNewWrites), ControllerFixture.Case(GamePl1ExitCanRetryConfirmationWithoutNewWrites)),
        (nameof(GamePl1ExitConfirmsOnlyAfterActiveStageCleanup), ControllerFixture.Case(GamePl1ExitConfirmsOnlyAfterActiveStageCleanup)),
        (nameof(GamePl1RecoveredExitDoesNotAskForConfirmation), ControllerFixture.Case(GamePl1RecoveredExitDoesNotAskForConfirmation)),
        (nameof(GamePl1ConflictSurvivesStopExitAndRetry), ControllerFixture.Case(GamePl1ConflictSurvivesStopExitAndRetry)),
        (nameof(GamePl1UnconfirmedRecoveryLocksWrites), ControllerFixture.Case(GamePl1UnconfirmedRecoveryLocksWrites)),
        (nameof(GamePl1ReportsFailureSeparatelyFromRecovery), ControllerFixture.Case(GamePl1ReportsFailureSeparatelyFromRecovery)),
        (nameof(GamePl1CannotStartDuringShortLoad), ControllerFixture.Case(GamePl1CannotStartDuringShortLoad)),
        (nameof(GamePl1AndRecommendationCannotWriteTogether), ControllerFixture.Case(GamePl1AndRecommendationCannotWriteTogether))
    };

    private static MainViewModel Create(ControllerFixture f, Func<bool, CancellationToken, Task<GamePl1Result>>? stage = null,
        ICpuShortLoadRunner? shortLoad = null) =>
        new(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, f.Official, shortLoad, gamePl1Run: stage, workspaceRoot: f.WorkspaceRoot);

    private static GamePl1RunRecord RecordFixture(GamePl1Measurement measurement)
    {
        var before = new GamePl1Observation("before", DateTimeOffset.UtcNow, new("game1",new(80,80,165)),new(80,80,165));
        var applied = before with { Phase="applied",Window=new("game1",new(75,80,165)),Firmware=new(75,80,165) };
        return new(Guid.NewGuid(),Guid.NewGuid(),75,new(before,applied),[before,applied],measurement,"fixture-result.json");
    }
    private static async Task GamePl1DisplaysEcSettingAndActualMeasurementSeparately()
    {
        var record=RecordFixture(GamePl1RecordTests.Measurement());
        var vm=Create(new ControllerFixture(),(_,_)=>Task.FromResult(new GamePl1Result(true,false,true,new(RecoveryStatus.Restored),null) { Record=record }));
        vm.SelectedModeIndex=(int)OperatingMode.Gaming;
        await vm.RequestGamePl1Async(true);
        TestAssert.True(vm.GamePl1Text.Contains("EC 设置已确认") && vm.GamePl1Text.Contains("75 W"));
        TestAssert.True(vm.GamePl1Text.Contains("42.5 W") && vm.GamePl1Text.Contains("70°C"));
        TestAssert.True(vm.GamePl1Text.Contains(record.RunId.ToString("D")) && vm.GamePl1Text.Contains("fixture-result.json"));
        TestAssert.True(!vm.CanApply && vm.DisplayReport is null);
    }
    private static async Task GamePl1DisplaysThermalPartialWithoutSuccessOrZero()
    {
        var record=RecordFixture(new("capture_incomplete",false,"fixture-manifest.json",[],null,["CPU 温度 86°C 停测"]));
        var vm=Create(new ControllerFixture(),(_,_)=>Task.FromResult(new GamePl1Result(true,false,true,new(RecoveryStatus.Restored),"测量未完成") { Record=record }));
        vm.SelectedModeIndex=(int)OperatingMode.Gaming;
        await vm.RequestGamePl1Async(true);
        TestAssert.True(vm.GamePl1Text.Contains("EC 设置已确认") && vm.GamePl1Text.Contains("测量未完成") && vm.GamePl1Text.Contains("恢复成功"));
        TestAssert.True(vm.GamePl1Text.Contains("未记录") && !vm.GamePl1Text.Contains("平均功耗 0 W"));
        TestAssert.True(vm.GamePl1Text.Contains("86°C 停测"));
    }

    private static async Task GamePl1DisplaysSavedThermalPolicyAndStop()
    {
        var round = GamePl1RecordTests.Measurement().Rounds.Single() with
        {
            ThermalStop=new("sustained",91,90,10050,12000,12001,1950)
        };
        var measurement = GamePl1RecordTests.Measurement("capture_incomplete") with
        {
            Rounds=[round],Errors=["持续高温停止"],
            ThermalPolicy=new("saved-policy",79,94,89,8500,"per-suite-observed")
        };
        var vm = Create(new ControllerFixture(),(_,_)=>Task.FromResult(new GamePl1Result(true,false,true,new(RecoveryStatus.Restored),"测量未完成")
            { Record=RecordFixture(measurement) }));
        vm.SelectedModeIndex=(int)OperatingMode.Gaming;
        await vm.RequestGamePl1Async(true);
        TestAssert.True(vm.GamePl1Text.Contains("79°C") && vm.GamePl1Text.Contains("94°C") && vm.GamePl1Text.Contains("89°C") && vm.GamePl1Text.Contains("8.5 秒"));
        TestAssert.True(vm.GamePl1Text.Contains("持续高温触线") && vm.GamePl1Text.Contains("91°C") && vm.GamePl1Text.Contains("10.05 秒"));
        TestAssert.True(vm.GamePl1Text.Contains("测量未完成") && vm.GamePl1Text.Contains("恢复成功"));
    }

    private static async Task GamePl1DisplaysLegacyPolicyAsUnknown()
    {
        var vm = Create(new ControllerFixture(),(_,_)=>Task.FromResult(new GamePl1Result(true,false,true,new(RecoveryStatus.Restored),"测量未完成")
            { Record=RecordFixture(GamePl1RecordTests.Measurement("capture_incomplete")) }));
        vm.SelectedModeIndex=(int)OperatingMode.Gaming;
        await vm.RequestGamePl1Async(true);
        TestAssert.True(vm.GamePl1Text.Contains("旧版/未记录"));
        TestAssert.True(!vm.GamePl1Text.Contains("95°C") && !vm.GamePl1Text.Contains("90°C"));
        TestAssert.True(vm.GamePl1Text.Contains("CPU 86 °C 停测"));
    }

    private sealed class PendingStage
    {
        public readonly TaskCompletionSource<bool> Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource<GamePl1Result> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken Token;
        public int Calls;

        public Task<GamePl1Result> RunAsync(bool withBlender, CancellationToken token)
        {
            Calls++;
            Token = token;
            Started.TrySetResult(withBlender);
            return Result.Task;
        }
    }

    private sealed class TrackingOfficialSession(FakeOfficialOffsetSession inner) : IOfficialOffsetSession
    {
        public int DisposeCalls;
        public event Action<OfficialOffsetChange>? Changed { add => inner.Changed += value; remove => inner.Changed -= value; }
        public Task<HardwareResult<OfficialOffsetSnapshot>> ReadAsync(OperatingMode mode, CancellationToken token) => inner.ReadAsync(mode, token);
        public Task<OfficialOffsetWriteResult> SaveAsync(OfficialOffsetWrite request, CancellationToken token) => inner.SaveAsync(request, token);
        public ValueTask DisposeAsync()
        {
            DisposeCalls++;
            return inner.DisposeAsync();
        }
    }

    private sealed class PendingShortLoad : ICpuShortLoadRunner
    {
        public readonly TaskCompletionSource<CpuShortLoadResult> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Calls;

        public Task<CpuShortLoadResult> RunAsync(CancellationToken token)
        {
            Calls++;
            return Result.Task;
        }
    }

    private static async Task GamePl1RequiresGamingAndConfiguredStage()
    {
        var f = new ControllerFixture();
        var stage = new PendingStage();
        var vm = Create(f, stage.RunAsync);
        foreach (int index in new[] { (int)OperatingMode.Office, (int)OperatingMode.Turbo, -1 })
        {
            vm.SelectedModeIndex = index;
            TestAssert.True(!vm.CanRunGamePl1);
            await vm.RequestGamePl1Async(false);
            await vm.RequestGamePl1Async(true);
            TestAssert.Equal(index, vm.SelectedModeIndex);
        }
        TestAssert.Equal(0, stage.Calls);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        TestAssert.True(vm.CanRunGamePl1 && !vm.CanStart);
        TestAssert.Equal(OperatingMode.Office, f.Hardware.Current.Mode);

        var unconfigured = Create(f);
        unconfigured.SelectedModeIndex = (int)OperatingMode.Gaming;
        TestAssert.True(!unconfigured.CanRunGamePl1);
        await unconfigured.RequestGamePl1Async(true);
        TestAssert.True(!unconfigured.CanStop);
    }

    private static async Task GamePl1BlenderCompletionStaysDiagnostic()
    {
        var f = new ControllerFixture();
        f.Runner.Available = false;
        var stage = new PendingStage();
        var vm = Create(f, stage.RunAsync);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        vm.CpuDraft = "75";
        vm.GpuDraft = "1200";
        await vm.InitializeAsync();
        TestAssert.True(!vm.CanStart && vm.CanRunGamePl1);
        var run = vm.RequestGamePl1Async(true);
        TestAssert.True(await stage.Started.Task);
        stage.Result.SetResult(new(true, false, true, new(RecoveryStatus.Restored), null));
        await run;

        TestAssert.True(vm.GamePl1Text.Contains("已完成") && vm.GamePl1Text.Contains("恢复成功"));
        TestAssert.True(vm.CanRunGamePl1 && !vm.CanStart && !vm.CanApply && vm.DisplayReport is null);
        TestAssert.Equal(0, vm.Rows.Count);
        TestAssert.Equal(0, f.Store.Reports.Count);
        TestAssert.Equal(0, f.Runner.Calls);
        TestAssert.Equal(0, f.Hardware.Writes);
    }

    private static async Task GamePl1LateStopKeepsPublishedScoreAndRecoveryVisible()
    {
        var stage = new PendingStage();
        var vm = Create(new ControllerFixture(), stage.RunAsync);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        var run = vm.RequestGamePl1Async(true);
        TestAssert.True(await stage.Started.Task);
        var stop = vm.StopRunAsync();
        TestAssert.True(stage.Token.IsCancellationRequested && !stop.IsCompleted);
        stage.Result.SetResult(new(true, true, true, new(RecoveryStatus.Restored), null)
            { Record = RecordFixture(GamePl1RecordTests.Measurement()) });
        await Task.WhenAll(run, stop);
        TestAssert.True(vm.GamePl1Text.Contains("已收到停止请求") && !vm.GamePl1Text.Contains("已停止"));
        TestAssert.True(vm.GamePl1Text.Contains("测量已完成") && vm.GamePl1Text.Contains("三轮总分均值 90") && vm.GamePl1Text.Contains("恢复成功"));
    }

    private static async Task GamePl1StopWaitsForRecovery()
    {
        var stage = new PendingStage();
        var shortLoad = new PendingShortLoad();
        var vm = Create(new ControllerFixture(), stage.RunAsync, shortLoad);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        var run = vm.RequestGamePl1Async(false);
        TestAssert.True(!await stage.Started.Task);
        TestAssert.True(vm.CanStop && vm.CanStopGamePl1 && !vm.CanSelectMode && !vm.CanRunCpuShortLoad);
        var duplicate = vm.RequestGamePl1Async(true);
        TestAssert.True(ReferenceEquals(run, duplicate));
        await vm.RequestCpuShortLoadAsync();
        vm.SelectedModeIndex = (int)OperatingMode.Office;
        TestAssert.True(vm.IsGamingSelected);

        var stop = vm.StopRunAsync();
        var secondStop = vm.StopRunAsync();
        TestAssert.True(stage.Token.IsCancellationRequested && !stop.IsCompleted && !secondStop.IsCompleted);
        TestAssert.True(vm.GamePl1Text.Contains("等待") && vm.GamePl1Text.Contains("恢复"));
        TestAssert.True(!vm.CanStopGamePl1 && vm.RecoveryText.Contains("等待"));
        TestAssert.True(!vm.CanRunGamePl1 && !vm.CanSelectMode && !vm.CanStart && !vm.CanApply);
        stage.Result.SetResult(new(true, true, true, new(RecoveryStatus.Restored), null));
        await Task.WhenAll(run, duplicate, stop, secondStop);

        TestAssert.True(vm.GamePl1Text.Contains("已停止") && vm.GamePl1Text.Contains("恢复成功"));
        TestAssert.True(vm.RecoveryText.Contains("恢复成功"));
        TestAssert.True(vm.CanRunGamePl1 && vm.CanRunCpuShortLoad && !vm.CanStop);
        TestAssert.Equal(1, stage.Calls);
        TestAssert.Equal(0, shortLoad.Calls);
    }

    private static async Task GamePl1ExitWaitsForRecovery()
    {
        var stage = new PendingStage();
        var vm = Create(new ControllerFixture(), stage.RunAsync);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        var run = vm.RequestGamePl1Async(true);
        TestAssert.True(await stage.Started.Task);
        var exit = vm.StopForExitAsync();
        TestAssert.True(stage.Token.IsCancellationRequested && !exit.IsCompleted && !vm.CanSelectMode);
        TestAssert.True(vm.GamePl1Text.Contains("等待") && vm.GamePl1Text.Contains("恢复"));
        stage.Result.SetResult(new(true, true, true, new(RecoveryStatus.Restored), null));
        TestAssert.True(await exit);
        await run;
        TestAssert.True(!vm.CanRunGamePl1 && !vm.CanApply && vm.DisplayReport is null);
    }

    private static async Task GamePl1ExitAcceptsUnconfirmedWriteBeforeWork()
    {
        const string reason = "fixture firmware readback unconfirmed";
        var f = new ControllerFixture();
        var official = new TrackingOfficialSession(f.Official);
        var result = new GamePl1Result(WorkStarted: false, Cancelled: false, WriteAttempted: true,
            Recovery: new(RecoveryStatus.Failed, reason), Error: "fixture firmware read failure");
        var vm = new MainViewModel(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, official,
            gamePl1Run: (_, _) => Task.FromResult(result), workspaceRoot: f.WorkspaceRoot);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.RequestGamePl1Async(false);
        var diagnostic = vm.GamePl1Text;
        var recovery = vm.RecoveryText;
        var blockedReason = vm.DisabledReason;
        TestAssert.True(diagnostic.Contains(reason) && diagnostic.Contains(result.Error!) && !vm.CanRunGamePl1);

        var shown = ControllerFixture.Signal();
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirmations = 0;
        var exit = vm.StopForExitAsync(confirmUnverifiedRecovery: message =>
        {
            confirmations++;
            TestAssert.True(message.Contains(reason));
            shown.TrySetResult();
            return decision.Task;
        });
        await Task.WhenAny(exit, shown.Task);
        TestAssert.Equal(1, confirmations);
        TestAssert.True(!exit.IsCompleted);
        TestAssert.Equal(0, official.DisposeCalls);
        decision.SetResult(true);

        TestAssert.True(await exit);
        TestAssert.Equal(1, official.DisposeCalls);
        TestAssert.Equal(diagnostic, vm.GamePl1Text);
        TestAssert.Equal(recovery, vm.RecoveryText);
        TestAssert.Equal(blockedReason, vm.DisabledReason);
        TestAssert.True(!vm.CanRunGamePl1 && !vm.CanSelectMode && !vm.CanStart && !vm.CanApply && !vm.CanDisable);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Hardware.Restores);
    }

    private static async Task GamePl1ExitCanRetryConfirmationWithoutNewWrites()
    {
        var f = new ControllerFixture();
        var official = new TrackingOfficialSession(f.Official);
        var stage = new PendingStage();
        var shortLoad = new PendingShortLoad();
        var vm = new MainViewModel(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, official,
            shortLoad, stage.RunAsync, workspaceRoot: f.WorkspaceRoot);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        var run = vm.RequestGamePl1Async(false);
        await stage.Started.Task;
        stage.Result.SetResult(new(WorkStarted: false, Cancelled: false, WriteAttempted: true,
            Recovery: new(RecoveryStatus.Failed, "fixture recovery unconfirmed"), Error: "fixture firmware read failure"));
        await run;
        var diagnostic = vm.GamePl1Text;
        var recovery = vm.RecoveryText;
        var blockedReason = vm.DisabledReason;
        var confirmations = 0;

        TestAssert.True(!await vm.StopForExitAsync(confirmUnverifiedRecovery: _ =>
        {
            confirmations++;
            return Task.FromResult(false);
        }));
        TestAssert.Equal(1, confirmations);
        TestAssert.Equal(0, official.DisposeCalls);
        TestAssert.True(!vm.CanRunGamePl1 && !vm.CanRunCpuShortLoad && !vm.CanSelectMode && !vm.CanStart && !vm.CanApply && !vm.CanDisable);
        TestAssert.Equal(diagnostic, vm.GamePl1Text);
        TestAssert.Equal(recovery, vm.RecoveryText);
        TestAssert.Equal(blockedReason, vm.DisabledReason);
        await vm.RequestGamePl1Async(true);
        await vm.RequestCpuShortLoadAsync();
        await vm.RequestStartAsync();
        await vm.ApplyAsync();
        await vm.DisableAsync();

        TestAssert.True(await vm.StopForExitAsync(confirmUnverifiedRecovery: _ =>
        {
            confirmations++;
            return Task.FromResult(true);
        }));
        TestAssert.Equal(2, confirmations);
        TestAssert.Equal(1, official.DisposeCalls);
        TestAssert.Equal(diagnostic, vm.GamePl1Text);
        TestAssert.Equal(recovery, vm.RecoveryText);
        TestAssert.Equal(blockedReason, vm.DisabledReason);
        TestAssert.True(!vm.CanRunGamePl1 && !vm.CanRunCpuShortLoad && !vm.CanApply && !vm.CanDisable);
        TestAssert.Equal(1, stage.Calls);
        TestAssert.Equal(0, shortLoad.Calls);
        TestAssert.Equal(0, f.Runner.Calls);
        TestAssert.Equal(0, f.Hardware.Writes);
        TestAssert.Equal(0, f.Hardware.Restores);
        TestAssert.Equal(0, f.Official.Writes);
    }

    private static async Task GamePl1ExitConfirmsOnlyAfterActiveStageCleanup()
    {
        const string reason = "fixture cleanup recovery failed";
        var f = new ControllerFixture();
        var official = new TrackingOfficialSession(f.Official);
        var stage = new PendingStage();
        var vm = new MainViewModel(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, official,
            gamePl1Run: stage.RunAsync, workspaceRoot: f.WorkspaceRoot);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        var run = vm.RequestGamePl1Async(true);
        await stage.Started.Task;
        var confirmations = 0;
        var exit = vm.StopForExitAsync(confirmUnverifiedRecovery: message =>
        {
            confirmations++;
            TestAssert.True(stage.Token.IsCancellationRequested && run.IsCompletedSuccessfully && !vm.IsMeasuring);
            TestAssert.True(message.Contains(reason) && vm.GamePl1Text.Contains(reason) && vm.RecoveryText.Contains(reason));
            TestAssert.Equal(0, official.DisposeCalls);
            return Task.FromResult(true);
        });
        TestAssert.True(stage.Token.IsCancellationRequested && !exit.IsCompleted);
        TestAssert.Equal(0, confirmations);
        TestAssert.Equal(0, official.DisposeCalls);
        stage.Result.SetResult(new(true, true, true, new(RecoveryStatus.Failed, reason), null));

        TestAssert.True(await exit);
        await run;
        TestAssert.Equal(1, confirmations);
        TestAssert.Equal(1, official.DisposeCalls);
        TestAssert.Equal(1, stage.Calls);
        TestAssert.True(vm.GamePl1Text.Contains(reason) && vm.RecoveryText.Contains(reason) && !vm.CanRunGamePl1);
    }

    private static async Task GamePl1RecoveredExitDoesNotAskForConfirmation()
    {
        foreach (var result in new GamePl1Result[] {
            new(true, false, true, new(RecoveryStatus.Restored), null),
            new(false, false, false, new(RecoveryStatus.NotAttempted), "fixture stopped before write") })
        {
            var vm = Create(new ControllerFixture(), (_, _) => Task.FromResult(result));
            vm.SelectedModeIndex = (int)OperatingMode.Gaming;
            await vm.RequestGamePl1Async(false);
            var confirmations = 0;
            TestAssert.True(await vm.StopForExitAsync(confirmUnverifiedRecovery: _ =>
            {
                confirmations++;
                return Task.FromResult(false);
            }));
            TestAssert.Equal(0, confirmations);
        }
    }

    private static async Task GamePl1ConflictSurvivesStopExitAndRetry()
    {
        var stage = new PendingStage();
        var vm = Create(new ControllerFixture(), stage.RunAsync, new PendingShortLoad());
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        var run = vm.RequestGamePl1Async(false);
        await stage.Started.Task;
        var stop = vm.StopRunAsync();
        var exit = vm.StopForExitAsync();
        TestAssert.True(!stop.IsCompleted && !exit.IsCompleted);
        stage.Result.SetResult(new(true, true, true, new(RecoveryStatus.Conflict, "外部修改了 PL1"), null));
        await Task.WhenAll(run, stop);
        TestAssert.True(!await exit);
        var conflict = vm.GamePl1Text;
        TestAssert.True(conflict.Contains("冲突") && conflict.Contains("外部修改了 PL1") && !conflict.Contains("恢复成功"));
        TestAssert.True(!vm.CanRunGamePl1 && !vm.CanRunCpuShortLoad && !vm.CanSelectMode && !vm.CanApply && !vm.CanDisable);
        await vm.StopRunAsync();
        await vm.RequestGamePl1Async(true);
        TestAssert.True(!await vm.StopForExitAsync());
        TestAssert.Equal(conflict, vm.GamePl1Text);
        TestAssert.True(vm.ActionText.Contains("外部修改了 PL1") && vm.RecoveryText.Contains("冲突"));
        TestAssert.Equal(1, stage.Calls);
    }

    private static async Task GamePl1UnconfirmedRecoveryLocksWrites()
    {
        foreach (var recovery in new RecoveryResult[] { new(RecoveryStatus.NotAttempted), new(RecoveryStatus.Unavailable),
            new(RecoveryStatus.Failed), new(RecoveryStatus.Restored, "读回不匹配") })
        {
            var vm = Create(new ControllerFixture(), (_, _) => Task.FromResult(new GamePl1Result(false, false, true, recovery, null)));
            vm.SelectedModeIndex = (int)OperatingMode.Gaming;
            await vm.RequestGamePl1Async(false);
            TestAssert.True(!vm.CanRunGamePl1 && !vm.CanSelectMode && !vm.GamePl1Text.Contains("恢复成功"));
            TestAssert.True(!await vm.StopForExitAsync());
        }
        var missing = Create(new ControllerFixture(), (_, _) => throw new OperationCanceledException("结果未返回"));
        missing.SelectedModeIndex = (int)OperatingMode.Gaming;
        await missing.RequestGamePl1Async(false);
        TestAssert.True(!missing.CanRunGamePl1 && !missing.GamePl1Text.Contains("恢复成功"));
        TestAssert.True(!await missing.StopForExitAsync());
    }

    private static async Task GamePl1ReportsFailureSeparatelyFromRecovery()
    {
        foreach (var result in new GamePl1Result[] {
            new(false, false, false, new(RecoveryStatus.NotAttempted), "实际档位不匹配"),
            new(false, false, true, new(RecoveryStatus.Restored), "启动前检查失败"),
            new(true, false, true, new(RecoveryStatus.Restored), "渲染失败") })
        {
            var vm = Create(new ControllerFixture(), (_, _) => Task.FromResult(result));
            vm.SelectedModeIndex = (int)OperatingMode.Gaming;
            await vm.RequestGamePl1Async(true);
            TestAssert.True(vm.GamePl1Text.Contains(result.Error!) && !vm.GamePl1Text.Contains("已完成"));
            TestAssert.True(vm.CanRunGamePl1 && !vm.CanApply && vm.DisplayReport is null);
            TestAssert.True(await vm.StopForExitAsync());
        }

        const string reason = "调节结果不明，请核对官方界面；未强制写回。";
        var attempted = new GamePl1Result(WorkStarted: false, Cancelled: false, WriteAttempted: true,
            Recovery: new(RecoveryStatus.Failed, reason), Error: "未指定的错误");
        var noLoad = Create(new ControllerFixture(), (_, _) => Task.FromResult(attempted));
        noLoad.SelectedModeIndex = (int)OperatingMode.Gaming;
        await noLoad.RequestGamePl1Async(false);
        TestAssert.Equal($"CPU 停止恢复验证已尝试写入 PL1，工作阶段未开始。原功耗设置恢复未确认。{reason} " +
            "未指定的错误。 请人工核对游戏档原功耗设置，后续写入已锁定。", noLoad.GamePl1Text);
        TestAssert.True(!noLoad.CanRunGamePl1);
    }

    private static async Task GamePl1CannotStartDuringShortLoad()
    {
        var stage = new PendingStage();
        var shortLoad = new PendingShortLoad();
        var vm = Create(new ControllerFixture(), stage.RunAsync, shortLoad);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        var run = vm.RequestCpuShortLoadAsync();
        TestAssert.True(vm.CanStopCpuShortLoad && !vm.CanRunGamePl1);
        await vm.RequestGamePl1Async(false);
        await vm.RequestGamePl1Async(true);
        TestAssert.Equal(0, stage.Calls);
        shortLoad.Result.SetResult(new(true, false, 100, 100, 45, 67, "fixture.json", Array.Empty<string>()));
        await run;
        TestAssert.True(vm.CanRunGamePl1);
    }

    private static async Task GamePl1AndRecommendationCannotWriteTogether()
    {
        var f = new ControllerFixture();
        var report = TestData.Report(OperatingMode.Gaming);
        f.Store.Seed(report);
        f.Hardware.Current = new(OperatingMode.Gaming, FakeHardwareSession.Original(OperatingMode.Gaming));
        f.Official.Current = OfficialOffsetTests.Snapshot(OperatingMode.Gaming) with { Evidence = report.Request.OfficialOffset };
        var stage = new PendingStage();
        var vm = Create(f, stage.RunAsync);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        vm.CpuDraft = "45";
        vm.GpuDraft = "1200";
        vm.ReportId = report.Request.RunId.ToString();
        await vm.InitializeAsync();
        await vm.LoadReportAsync();
        TestAssert.True(vm.CanStart && vm.CanApply && vm.CanRunGamePl1);

        var run = vm.RequestGamePl1Async(false);
        await stage.Started.Task;
        TestAssert.True(!vm.CanStart && !vm.CanApply);
        await vm.RequestStartAsync();
        await vm.ApplyAsync();
        TestAssert.Equal(0, f.Hardware.Writes);
        stage.Result.SetResult(new(true, false, true, new(RecoveryStatus.Restored), null));
        await run;
        TestAssert.True(vm.CanApply && ReferenceEquals(report, vm.DisplayReport));

        f.Hardware.ApplyEntered = ControllerFixture.Signal();
        f.Hardware.ApplyRelease = ControllerFixture.Signal();
        var apply = vm.ApplyAsync();
        await f.Hardware.ApplyEntered.Task;
        TestAssert.True(!vm.CanRunGamePl1);
        await vm.RequestGamePl1Async(true);
        f.Hardware.ApplyRelease.SetResult();
        await apply;
        TestAssert.Equal(1, stage.Calls);
        TestAssert.Equal(1, f.Hardware.Writes);
    }
}
