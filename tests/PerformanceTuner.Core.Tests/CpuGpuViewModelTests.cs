using Microsoft.UI.Dispatching;
using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class CpuGpuViewModelTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(CpuGpuUiRequiresGamingAndExplicitStart), ControllerFixture.Case(CpuGpuUiRequiresGamingAndExplicitStart)),
        (nameof(CpuGpuUiWaitsForStopAndBlocksOtherRuns), ControllerFixture.Case(CpuGpuUiWaitsForStopAndBlocksOtherRuns)),
        (nameof(CpuGpuUiExitWaitsForCleanup), ControllerFixture.Case(CpuGpuUiExitWaitsForCleanup)),
        (nameof(CpuGpuUiBackendStopWaitsAndNeverCallsWindowReview), ControllerFixture.Case(CpuGpuUiBackendStopWaitsAndNeverCallsWindowReview)),
        (nameof(CpuGpuUiRecoveryFailureRequiresExitAcknowledgement), ControllerFixture.Case(CpuGpuUiRecoveryFailureRequiresExitAcknowledgement)),
        (nameof(CpuGpuUiReadsSavedResultWithoutRunning), ControllerFixture.Case(CpuGpuUiReadsSavedResultWithoutRunning)),
        (nameof(CpuGpuUiLoadIsExclusiveAndExitWaits), ControllerFixture.Case(CpuGpuUiLoadIsExclusiveAndExitWaits)),
        (nameof(CpuGpuUiRequiresHistoryCheckBeforeWrites), ControllerFixture.Case(CpuGpuUiRequiresHistoryCheckBeforeWrites)),
        (nameof(CpuGpuUiRestartBlocksUnresolvedRecovery), ControllerFixture.Case(CpuGpuUiRestartBlocksUnresolvedRecovery)),
        (nameof(CpuGpuUiExitWaitsForHistoryCheck), ControllerFixture.Case(CpuGpuUiExitWaitsForHistoryCheck)),
        (nameof(CpuGpuUiRecoveryBlockAllowsReadWithoutClearingWarning), ControllerFixture.Case(CpuGpuUiRecoveryBlockAllowsReadWithoutClearingWarning)),
        (nameof(CpuRecoveryUiReviewIsExclusiveAndRequiresRestart), ControllerFixture.Case(CpuRecoveryUiReviewIsExclusiveAndRequiresRestart)),
        (nameof(CpuRecoveryUiExitWaitsForReadonlyHelper), ControllerFixture.Case(CpuRecoveryUiExitWaitsForReadonlyHelper)),
        (nameof(CpuRecoveryUiReopenedReviewedFailureDoesNotRelock), ControllerFixture.Case(CpuRecoveryUiReopenedReviewedFailureDoesNotRelock)),
        (nameof(CpuRecoveryUiFailedRepeatRelocksWrites), ControllerFixture.Case(CpuRecoveryUiFailedRepeatRelocksWrites)),
        (nameof(CpuRecoveryUiUnreadableHistoryAfterReviewExceptionBlocksWrites), ControllerFixture.Case(CpuRecoveryUiUnreadableHistoryAfterReviewExceptionBlocksWrites)),
        (nameof(CpuGpuUiRejectedBaselineKeepsPriorRecoveryWarning), ControllerFixture.Case(CpuGpuUiRejectedBaselineKeepsPriorRecoveryWarning))
    ];

    private static MainViewModel Create(ICpuGpuMeasurementRunner? runner, ControllerFixture? fixture = null,
        string? workspaceRoot = null)
    {
        var f = fixture ?? new ControllerFixture();
        return new(new DispatcherQueue(), f.Hardware, f.Runner, f.Monitor, f.Store, f.Official,
            gamePl1Run: (_, _) => throw new InvalidOperationException("must not start another CPU run"),
            workspaceRoot: workspaceRoot ?? f.WorkspaceRoot, cpuGpuRunner: runner);
    }

    private static async Task CpuGpuUiRejectedBaselineKeepsPriorRecoveryWarning()
    {
        var f = GcuCpuStageReaderTests.Rejected();
        var cpu = await GcuCpuGpuMeasurementTests.ReadCpu(f);
        var result = new CpuGpuRunResult(new(f.Id, OperatingMode.Gaming), "failed", null, null, cpu.Stage.Error)
            { GcuCpu = cpu.Stage, GcuValidation = cpu.Validation };
        foreach (bool priorWarning in new[] { false, true })
        {
            var priorId = Guid.NewGuid();
            var runner = new PendingRunner { History = Task.FromResult<string?>(priorWarning ? $"未确认恢复：{priorId:D}" : null) };
            var vm = Create(runner, workspaceRoot: f.Root);
            vm.SelectedModeIndex = (int)OperatingMode.Gaming;
            await vm.InitializeAsync();
            vm.CpuGpuRunId = f.Id.ToString("D"); runner.ReadResult.SetResult(result);
            await vm.LoadCpuGpuAsync();
            TestAssert.Equal(0, runner.Calls);
            TestAssert.Equal(1, runner.ReadCalls);
            if (priorWarning)
            {
                TestAssert.True(vm.RecoveryText.Contains(priorId.ToString("D")) && !vm.CanSelectMode);
                TestAssert.True(await vm.StopForExitAsync(reason => Task.FromResult(reason.Contains(priorId.ToString("D")))));
            }
            else
            {
                TestAssert.True(vm.RecoveryText.Contains("无需恢复") && vm.CanSelectMode);
                TestAssert.True(vm.CpuGpuText.Contains("办公模式") && !vm.CanReviewCpuRecovery);
                TestAssert.True(await vm.StopForExitAsync());
            }
        }
    }

    private static async Task CpuGpuUiRequiresGamingAndExplicitStart()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        TestAssert.True(!vm.CanRunCpuGpu);
        await vm.RequestCpuGpuAsync();
        TestAssert.Equal(0, runner.Calls);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.InitializeAsync();
        TestAssert.True(vm.CanRunCpuGpu);
        var unavailable = Create(null);
        unavailable.SelectedModeIndex = (int)OperatingMode.Gaming;
        TestAssert.True(!unavailable.CanRunCpuGpu);
        TestAssert.True(vm.DisplayReport is null && !vm.CanApply);
    }

    private static async Task CpuGpuUiWaitsForStopAndBlocksOtherRuns()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.InitializeAsync();
        var run = vm.RequestCpuGpuAsync();
        await runner.Started.Task;
        TestAssert.Equal(runner.RunId.ToString("D"), vm.CpuGpuRunId);
        TestAssert.True(vm.CanStop && vm.CanStopCpuGpu && !vm.CanSelectMode && !vm.CanRunGamePl1 && !vm.CanStart && !vm.CanApply);
        TestAssert.True(ReferenceEquals(run, vm.RequestCpuGpuAsync()));
        vm.SelectedModeIndex = (int)OperatingMode.Office;
        TestAssert.True(vm.IsGamingSelected);
        await vm.LoadCpuGpuAsync();
        TestAssert.Equal(0, runner.ReadCalls);
        var stop = vm.StopRunAsync();
        TestAssert.True(runner.Token.IsCancellationRequested && !stop.IsCompleted);
        TestAssert.True(vm.CpuGpuText.Contains("等待") && !vm.CanStopCpuGpu);
        runner.Result.SetResult(Stopped(runner.RunId));
        await Task.WhenAll(run, stop);
        TestAssert.Equal(1, runner.Calls);
        TestAssert.True(vm.CanRunCpuGpu && !vm.CanStop && vm.DisplayReport is null && !vm.CanApply);
    }

    private static async Task CpuGpuUiExitWaitsForCleanup()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.InitializeAsync();
        var run = vm.RequestCpuGpuAsync();
        await runner.Started.Task;
        var exit = vm.StopForExitAsync();
        TestAssert.True(runner.Token.IsCancellationRequested && !exit.IsCompleted);
        runner.Result.SetResult(Stopped(runner.RunId));
        TestAssert.True(await exit);
        await run;
        TestAssert.True(!vm.CanRunCpuGpu);
    }

    private static async Task CpuGpuUiBackendStopWaitsAndNeverCallsWindowReview()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.InitializeAsync();
        var run = vm.RequestCpuGpuAsync();
        await runner.Started.Task;
        var stop = vm.StopRunAsync();
        TestAssert.True(runner.Token.IsCancellationRequested && !run.IsCompleted && !stop.IsCompleted);
        TestAssert.True(ReferenceEquals(run, vm.RequestCpuGpuAsync()));
        TestAssert.True(vm.CpuGpuText.Contains("等待") && !vm.CanStopCpuGpu && !vm.CanRunCpuGpu);
        var exit = vm.StopForExitAsync();
        TestAssert.True(!exit.IsCompleted && !run.IsCompleted && !stop.IsCompleted);
        runner.Result.SetResult(new(new(runner.RunId, OperatingMode.Gaming), "cancelled", null, null, "GPU 未启动")
        {
            GcuCpu = new GcuCpuStageResult(runner.RunId, new string('A', 64), Guid.NewGuid(),
                "verified", "diagnostic_failed", "observed_original", true, true, null, [], null, "用户停止"),
            GcuValidation = new(false, true, null, null)
        });
        await Task.WhenAll(run, stop);
        TestAssert.True(await exit);
        TestAssert.Equal(1, runner.Calls);
        TestAssert.Equal(0, runner.ReviewCalls);
        TestAssert.True(!vm.CanRunCpuGpu && !vm.CanStopCpuGpu);
        TestAssert.True(vm.CpuGpuText.Contains("清理：已确认") && vm.CpuGpuText.Contains("原恢复：observed_original"));
        TestAssert.True(!vm.CpuGpuText.Contains("SPC", StringComparison.OrdinalIgnoreCase));

        var failedId = Guid.NewGuid();
        var reloadedRunner = new PendingRunner();
        var reloaded = Create(reloadedRunner);
        reloaded.SelectedModeIndex = (int)OperatingMode.Gaming;
        await reloaded.InitializeAsync();
        reloaded.CpuGpuRunId = failedId.ToString("D");
        reloadedRunner.ReadResult.SetResult(new(new(failedId, OperatingMode.Gaming), "failed", null, null, "GPU 未启动")
        {
            GcuCpu = new GcuCpuStageResult(failedId, new string('B', 64), Guid.NewGuid(),
                "verified", "diagnostic_failed", "unconfirmed", true, false, null, [], null, "原恢复未确认"),
            GcuValidation = new(false, false, null, "原恢复未确认")
        });
        await reloaded.LoadCpuGpuAsync();
        bool canReview = reloaded.CanReviewCpuRecovery;
        string backendText = reloaded.CpuGpuText;
        reloadedRunner.ReviewResult.SetResult(new(failedId, Guid.NewGuid(), false, false, "不应进入旧窗口复核", null));
        await reloaded.ReviewCpuRecoveryAsync();
        TestAssert.Equal(0, reloadedRunner.ReviewCalls);
        TestAssert.True(!canReview && !reloaded.CanReviewCpuRecovery);
        TestAssert.Equal(backendText, reloaded.CpuGpuText);
        TestAssert.True(backendText.Contains("后台") && backendText.Contains(failedId.ToString("D")));
        TestAssert.True(backendText.Contains("清理：已确认") && backendText.Contains("原恢复：unconfirmed"));
        TestAssert.True(!backendText.Contains("SPC", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(!reloaded.CanRunCpuGpu && !reloaded.CanRunGamePl1 && !reloaded.CanSelectMode && !reloaded.CanApply);
        TestAssert.Equal(1, reloadedRunner.ReadCalls);
        TestAssert.Equal(0, reloadedRunner.Calls);
    }

    private static async Task CpuGpuUiRecoveryFailureRequiresExitAcknowledgement()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.InitializeAsync();
        var run = vm.RequestCpuGpuAsync();
        await runner.Started.Task;
        var cpu = new GamePl1Result(false, false, true, new(RecoveryStatus.Failed, "firmware unresolved"), "CPU failed");
        runner.Result.SetResult(new(new(runner.RunId, OperatingMode.Gaming), "failed", cpu, null, "GPU 未启动"));
        await run;
        TestAssert.True(!vm.CanRunCpuGpu && !vm.CanRunGamePl1 && !vm.CanApply && !vm.CanSelectMode);
        TestAssert.True(vm.CpuGpuText.Contains("firmware unresolved"));
        var confirmations = 0;
        TestAssert.True(await vm.StopForExitAsync(message =>
        {
            confirmations++;
            TestAssert.True(message.Contains("firmware unresolved"));
            return Task.FromResult(true);
        }));
        TestAssert.Equal(1, confirmations);
    }

    private static async Task CpuGpuUiReadsSavedResultWithoutRunning()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.CpuGpuRunId = "not-an-id";
        await vm.LoadCpuGpuAsync();
        TestAssert.Equal(0, runner.ReadCalls);
        var id = Guid.NewGuid();
        vm.CpuGpuRunId = id.ToString("D");
        runner.ReadResult.SetResult(Stopped(id));
        await vm.LoadCpuGpuAsync();
        TestAssert.Equal(1, runner.ReadCalls);
        TestAssert.Equal(0, runner.Calls);
        TestAssert.True(vm.CpuGpuText.Contains(id.ToString("D")) && vm.CpuGpuText.Contains(runner.ResultPath(id)));
        TestAssert.True(vm.DisplayReport is null && !vm.CanApply);
    }

    private static async Task CpuGpuUiLoadIsExclusiveAndExitWaits()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        var id = Guid.NewGuid();
        vm.CpuGpuRunId = id.ToString("D");
        var load = vm.LoadCpuGpuAsync();
        await runner.ReadStarted.Task;
        TestAssert.True(!vm.CanRunCpuGpu && !vm.CanRunGamePl1 && !vm.CanSelectMode);
        var exit = vm.StopForExitAsync();
        TestAssert.True(!exit.IsCompleted);
        runner.ReadResult.SetResult(Stopped(id));
        await load;
        TestAssert.True(await exit);
    }

    private static async Task CpuGpuUiRequiresHistoryCheckBeforeWrites()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        TestAssert.True(!vm.CanRunCpuGpu && !vm.CanRunGamePl1);
        await vm.RequestCpuGpuAsync();
        TestAssert.Equal(0, runner.Calls);
        await vm.InitializeAsync();
        TestAssert.True(vm.CanRunCpuGpu && vm.CanRunGamePl1);
    }

    private static async Task CpuGpuUiRestartBlocksUnresolvedRecovery()
    {
        foreach (bool failed in new[] { false, true })
        {
            string root = TestData.WorkspacePath(Path.Combine(".test-data", "cpu-gpu-startup", Guid.NewGuid().ToString("N")));
            var runner = new CpuGpuMeasurementRunner((_, _) => throw new InvalidOperationException("must not run CPU"),
                (_, _) => throw new InvalidOperationException("must not run GPU"), root);
            var id = Guid.NewGuid();
            var result = new CpuGpuRunResult(new(id, OperatingMode.Gaming), failed ? "failed" : "running",
                failed ? new(false, false, true, new(RecoveryStatus.Failed, "unresolved firmware"), null) : null,
                null, failed ? "CPU failed" : null);
            Directory.CreateDirectory(Path.GetDirectoryName(runner.ResultPath(id))!);
            string original = System.Text.Json.JsonSerializer.Serialize(new { FormatVersion = 1, Result = result });
            await File.WriteAllTextAsync(runner.ResultPath(id), original);
            var f = new ControllerFixture();
            var vm = Create(runner, f, root);
            vm.SelectedModeIndex = (int)OperatingMode.Gaming;
            await vm.InitializeAsync();
            TestAssert.True(!vm.CanRunCpuGpu && !vm.CanRunGamePl1 && !vm.CanSelectMode && !vm.CanApply);
            TestAssert.True(vm.CpuGpuText.Contains(id.ToString("D")));
            await vm.RequestCpuGpuAsync();
            await vm.RequestGamePl1Async(true);
            TestAssert.Equal(0, f.Hardware.CapabilityReads);
            TestAssert.Equal(original, await File.ReadAllTextAsync(runner.ResultPath(id)));
            TestAssert.True(!await vm.StopForExitAsync());
            TestAssert.True(await vm.StopForExitAsync(_ => Task.FromResult(true)));
        }
    }

    private static async Task CpuGpuUiExitWaitsForHistoryCheck()
    {
        var history = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var runner = new PendingRunner { History = history.Task };
        var vm = Create(runner);
        var startup = vm.InitializeAsync();
        var exit = vm.StopForExitAsync();
        try { TestAssert.True(!startup.IsCompleted && !exit.IsCompleted && !vm.CanRunCpuGpu); }
        finally { history.SetResult(null); }
        await startup;
        TestAssert.True(await exit);
    }

    private static async Task CpuGpuUiRecoveryBlockAllowsReadWithoutClearingWarning()
    {
        var priorId = Guid.NewGuid();
        var readId = Guid.NewGuid();
        var runner = new PendingRunner { History = Task.FromResult<string?>($"未确认恢复：{priorId:D}") };
        var vm = Create(runner);
        await vm.InitializeAsync();
        TestAssert.True(vm.CanLoadCpuGpu && !vm.CanRunCpuGpu && !vm.CanSelectMode);
        vm.CpuGpuRunId = readId.ToString("D");
        runner.ReadResult.SetResult(Stopped(readId));
        await vm.LoadCpuGpuAsync();
        TestAssert.Equal(1, runner.ReadCalls);
        TestAssert.Equal(0, runner.Calls);
        TestAssert.True(vm.CpuGpuText.Contains(readId.ToString("D")) && vm.CpuGpuText.Contains(priorId.ToString("D")));
        TestAssert.True(!vm.CanRunGamePl1 && !vm.CanStart && !vm.CanApply && !vm.CanSelectMode);
        TestAssert.True(await vm.StopForExitAsync(reason => Task.FromResult(reason.Contains(priorId.ToString("D")))));
    }

    private static CpuGpuRunResult Stopped(Guid id) => new(new(id, OperatingMode.Gaming), "cancelled",
        new(false, true, false, new(RecoveryStatus.NotAttempted), null), null, "启动前停止");

    private static async Task CpuRecoveryUiReviewIsExclusiveAndRequiresRestart()
    {
        var id = Guid.NewGuid();
        var runner = new PendingRunner { History = Task.FromResult<string?>("old failure") };
        var vm = Create(runner);
        await vm.InitializeAsync();
        vm.CpuGpuRunId = id.ToString("D");
        TestAssert.True(vm.CanReviewCpuRecovery && !vm.CanRunCpuGpu);
        var review = vm.ReviewCpuRecoveryAsync();
        await runner.ReviewStarted.Task;
        TestAssert.True(!vm.CanReviewCpuRecovery && !vm.CanLoadCpuGpu && !vm.CanRunGamePl1 && !vm.CanSelectMode);
        TestAssert.True(ReferenceEquals(review, vm.ReviewCpuRecoveryAsync()));
        runner.ReviewResult.SetResult(new(id, Guid.NewGuid(), true, false, null, "receipt.json"));
        await review;
        TestAssert.True(vm.CpuGpuText.Contains("完全退出") && vm.CpuGpuText.Contains("重新打开") && !vm.CanRunCpuGpu);
        TestAssert.Equal(1, runner.ReviewCalls);
        TestAssert.Equal(0, runner.Calls);
    }

    private static async Task CpuRecoveryUiExitWaitsForReadonlyHelper()
    {
        var id = Guid.NewGuid();
        var runner = new PendingRunner { History = Task.FromResult<string?>("old failure") };
        var vm = Create(runner);
        await vm.InitializeAsync();
        vm.CpuGpuRunId = id.ToString("D");
        var review = vm.ReviewCpuRecoveryAsync();
        await runner.ReviewStarted.Task;
        var exit = vm.StopForExitAsync(_ => Task.FromResult(true));
        TestAssert.True(runner.ReviewToken.IsCancellationRequested && !exit.IsCompleted);
        runner.ReviewResult.SetResult(new(id, Guid.NewGuid(), false, true, "cancelled", null));
        await review;
        TestAssert.True(await exit);
    }

    private static async Task CpuRecoveryUiReopenedReviewedFailureDoesNotRelock()
    {
        var id = Guid.NewGuid();
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.InitializeAsync();
        var cpu = CpuGpuMeasurementTests.CompleteCpu(id) with { Recovery = new(RecoveryStatus.Failed, "old failure") };
        runner.ReadResult.SetResult(new(new(id, OperatingMode.Gaming), "failed", cpu, null, "old failure")
        {
            RecoveryReview = new(1, new(id, Guid.NewGuid(), new('A',64), new('B',64), new(80,80,165)), new('C',64), new('D',64), DateTimeOffset.UtcNow)
        });
        vm.CpuGpuRunId = id.ToString("D");
        await vm.LoadCpuGpuAsync();
        TestAssert.True(vm.CanRunCpuGpu && vm.CanRunGamePl1 && vm.CpuGpuText.Contains("上次失败") && vm.CpuGpuText.Contains("复核"));
    }

    private static async Task CpuRecoveryUiFailedRepeatRelocksWrites()
    {
        var f = await CpuRecoveryReviewTests.Fixture.Create();
        var first = await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None);
        TestAssert.True(first.Passed);
        var vm = Create(f.NewRunner(), workspaceRoot: f.Root);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.InitializeAsync();
        TestAssert.True(vm.CanRunCpuGpu && vm.CanRunGamePl1);

        vm.CpuGpuRunId = Guid.NewGuid().ToString("D");
        await vm.ReviewCpuRecoveryAsync();
        TestAssert.True(vm.CanRunCpuGpu && vm.CanRunGamePl1 && File.Exists(first.ReceiptPath));

        vm.CpuGpuRunId = f.Id.ToString("D");
        f.Review = (_, _) => throw new IOException("模拟助手读取失败");
        await vm.ReviewCpuRecoveryAsync();
        TestAssert.True(!File.Exists(first.ReceiptPath));
        TestAssert.True(!vm.CanRunCpuGpu && !vm.CanRunGamePl1);
        TestAssert.True(vm.CpuGpuText.Contains("模拟助手读取失败") && vm.CpuGpuText.Contains(f.Id.ToString("D")));
        TestAssert.True(!await vm.StopForExitAsync());
        TestAssert.True(await vm.StopForExitAsync(_ => Task.FromResult(true)));
    }

    private static async Task CpuRecoveryUiUnreadableHistoryAfterReviewExceptionBlocksWrites()
    {
        var runner = new PendingRunner();
        var vm = Create(runner);
        vm.SelectedModeIndex = (int)OperatingMode.Gaming;
        await vm.InitializeAsync();
        TestAssert.True(vm.CanRunCpuGpu && vm.CanRunGamePl1);
        vm.CpuGpuRunId = Guid.NewGuid().ToString("D");
        var review = vm.ReviewCpuRecoveryAsync();
        await runner.ReviewStarted.Task;
        runner.History = Task.FromException<string?>(new IOException("模拟共同历史不可读"));
        runner.ReviewResult.SetException(new IOException("模拟复核异常"));
        await review;
        TestAssert.True(!vm.CanRunCpuGpu && !vm.CanRunGamePl1);
        TestAssert.True(vm.CpuGpuText.Contains("模拟复核异常") && vm.CpuGpuText.Contains("模拟共同历史不可读"));
    }

    private sealed class PendingRunner : ICpuGpuMeasurementRunner
    {
        internal int Calls, ReadCalls;
        internal Guid RunId;
        internal CancellationToken Token;
        internal TaskCompletionSource Started = ControllerFixture.Signal();
        internal TaskCompletionSource ReadStarted = ControllerFixture.Signal();
        internal TaskCompletionSource<CpuGpuRunResult> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<CpuGpuRunResult> ReadResult = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal Task<string?> History = Task.FromResult<string?>(null);
        internal TaskCompletionSource ReviewStarted = ControllerFixture.Signal();
        internal TaskCompletionSource<CpuRecoveryReviewResult> ReviewResult = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal int ReviewCalls;
        internal CancellationToken ReviewToken;
        public bool CanReviewRecovery => true;
        public Task<CpuRecoveryReviewResult> ReviewRecoveryAsync(Guid runId, CancellationToken token)
        {
            ReviewCalls++; ReviewToken = token; ReviewStarted.TrySetResult(); return ReviewResult.Task;
        }
        public Task<string?> CheckRecoveryHistoryAsync(CancellationToken token) => History;
        public Task<CpuGpuRunResult> RunAsync(Guid runId, Action<string> progress, CancellationToken token)
        {
            Calls++; RunId = runId; Token = token;
            progress("正在测量 CPU");
            Started.TrySetResult();
            return Result.Task;
        }
        public Task<CpuGpuRunResult> ReadAsync(Guid runId) { ReadCalls++; ReadStarted.TrySetResult(); return ReadResult.Task; }
        public string ResultPath(Guid runId) => $"fixture-{runId:D}.json";
    }
}
