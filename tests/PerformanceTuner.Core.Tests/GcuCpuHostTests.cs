using System.ComponentModel;
using PerformanceTuner.CpuControl.Windows;

namespace PerformanceTuner.Core.Tests;

internal static class GcuCpuHostTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private const string Sha256 = "0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF";

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(GcuHostCancelBeforeAndAfterStarted), () => GcuHostCancelBeforeAndAfterStarted().GetAwaiter().GetResult()),
        (nameof(GcuHostWaitsForWholeProcess), () => GcuHostWaitsForWholeProcess().GetAwaiter().GetResult()),
        (nameof(GcuHostRejectsLaunchAndUacWithoutRetry), () => GcuHostRejectsLaunchAndUacWithoutRetry().GetAwaiter().GetResult()),
        (nameof(GcuHostRequiresVerificationBeforeLaunch), () => GcuHostRequiresVerificationBeforeLaunch().GetAwaiter().GetResult())
    ];

    private static async Task GcuHostCancelBeforeAndAfterStarted()
    {
        foreach (bool cancelBeforeStarted in new[] { true, false })
        {
            int started = cancelBeforeStarted ? 0 : 1;
            int stop = cancelBeforeStarted ? 1 : 0;
            int cancelWrites = 0, prematureWrites = 0, resultsDirectoryCreated = 0;
            var processExit = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var firstObservation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var cancelWritten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<int> waiting = GcuCpuPackageHost.WaitAsync(processExit.Task, () =>
            {
                if (!cancelBeforeStarted) firstObservation.TrySetResult();
                return Volatile.Read(ref stop) != 0;
            }, () =>
            {
                bool value = Volatile.Read(ref started) != 0;
                if (!value) firstObservation.TrySetResult();
                return value;
            }, () =>
            {
                if (Volatile.Read(ref started) == 0) Interlocked.Increment(ref prematureWrites);
                Interlocked.Exchange(ref resultsDirectoryCreated, 1);
                Interlocked.Increment(ref cancelWrites);
                cancelWritten.TrySetResult();
            }, TimeProvider.System);

            try
            {
                await firstObservation.Task.WaitAsync(Timeout);
                await StillWaiting(waiting, "停止请求或started检查不应代替PS退出。");
                if (Volatile.Read(ref cancelWrites) != 0 || Volatile.Read(ref resultsDirectoryCreated) != 0)
                    throw new Exception("started前或没有停止请求时创建了取消原件。");

                if (cancelBeforeStarted) Volatile.Write(ref started, 1);
                else Volatile.Write(ref stop, 1);
                await cancelWritten.Task.WaitAsync(Timeout);
                await StillWaiting(waiting, "写入取消请求后提前结束了PS等待。");
                await StillWaiting(waiting, "持续停止信号不应结束等待或重复写入。");
                if (Volatile.Read(ref prematureWrites) != 0 || Volatile.Read(ref cancelWrites) != 1)
                    throw new Exception("取消请求未锁存、提前写入或重复写入。");

                processExit.SetResult(17);
                if (await waiting.WaitAsync(Timeout) != 17 || Volatile.Read(ref cancelWrites) != 1)
                    throw new Exception("没有保留完整PS退出码，或退出时重复写取消。");
            }
            finally { processExit.TrySetResult(17); }
        }
    }

    private static async Task GcuHostWaitsForWholeProcess()
    {
        foreach (bool cancel in new[] { false, true })
        {
            Guid runId = Guid.NewGuid();
            var package = new GcuPreparedCpuPackage(runId, Sha256);
            var evidence = new GcuCpuReadResult(
                new(runId, Sha256, null, "verified", "diagnostic_failed", "observed_original",
                    true, cancel, null, [], null, "fixture: CPU incomplete"),
                new(false, true, null, "fixture: CPU incomplete"));
            using var cancellation = new CancellationTokenSource();
            int prepareAttempts = 0, launchAttempts = 0, readAttempts = 0;
            var launchEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var hostExit = new TaskCompletionSource<GcuCpuHostExit>(TaskCreationOptions.RunContinuationsAsynchronously);
            var readEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var readFinished = new TaskCompletionSource<GcuCpuReadResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<GcuCpuRunOutcome> run = GcuCpuAppStage.RunCoreAsync(runId, _ => { }, cancellation.Token,
                id =>
                {
                    Interlocked.Increment(ref prepareAttempts);
                    if (id != runId) throw new Exception("Prepare收到错误的RunId。");
                    return Task.FromResult(package);
                }, _ => Task.FromResult(true), (prepared, token) =>
                {
                    Interlocked.Increment(ref launchAttempts);
                    if (prepared != package || token != cancellation.Token)
                        throw new Exception("启动未沿用本次包或停止token。");
                    launchEntered.TrySetResult();
                    return hostExit.Task;
                }, prepared =>
                {
                    Interlocked.Increment(ref readAttempts);
                    if (prepared != package || !hostExit.Task.IsCompletedSuccessfully)
                        throw new Exception("读取了其他包或尚未退出的原件。");
                    readEntered.TrySetResult();
                    return readFinished.Task;
                });

            try
            {
                await launchEntered.Task.WaitAsync(Timeout);
                if (cancel) cancellation.Cancel();
                // Worker output may already exist while the enclosing PS is still restoring and flushing.
                await StillWaiting(run, "助手完整退出前App已返回，取消不得中断退出等待。");
                if (Volatile.Read(ref readAttempts) != 0)
                    throw new Exception("助手完整退出前读取了CPU原件。");

                hostExit.SetResult(new(GcuCpuLaunchState.Launched, true, cancel, null));
                await readEntered.Task.WaitAsync(Timeout);
                await StillWaiting(run, "原件核验未结束便把助手退出当成CPU成功。");
                readFinished.SetResult(evidence);
                GcuCpuRunOutcome result = await run.WaitAsync(Timeout);
                if (result.LaunchState != GcuCpuLaunchState.Launched || !result.ProcessExited
                    || result.Cancelled != cancel || result.Evidence != evidence)
                    throw new Exception("助手退出、取消或读取到的CPU不完整事实未被保留。");
                if (prepareAttempts != 1 || launchAttempts != 1 || readAttempts != 1)
                    throw new Exception("Prepare、启动或原件读取被重复执行。");
            }
            finally
            {
                hostExit.TrySetResult(new(GcuCpuLaunchState.Launched, true, cancel, null));
                readFinished.TrySetResult(evidence);
            }
        }
    }

    private static async Task GcuHostRejectsLaunchAndUacWithoutRetry()
    {
        foreach (string[] unrelated in new string[][] { [], ["--unrelated"] })
            if (await GcuCpuPackageHost.RunCommandAsync(unrelated).WaitAsync(Timeout) is not null)
                throw new Exception("后台CPU助手抢占了无关命令。");

        string idText = Guid.NewGuid().ToString("N");
        string[][] invalidCommands =
        [
            ["--gcu-cpu-package"],
            ["--gcu-cpu-package", idText],
            ["--gcu-cpu-package", idText, Sha256, "extra"],
            ["--gcu-cpu-package", "not-a-guid", Sha256],
            ["--gcu-cpu-package", Guid.Empty.ToString("N"), Sha256],
            ["--gcu-cpu-package", Guid.Parse(idText).ToString("D"), Sha256],
            ["--gcu-cpu-package", idText, ""],
            ["--gcu-cpu-package", idText, Sha256[..63]],
            ["--gcu-cpu-package", idText, Sha256 + "0"],
            ["--gcu-cpu-package", idText, new string('Z', 64)]
        ];
        foreach (string[] args in invalidCommands)
            if (await GcuCpuPackageHost.RunCommandAsync(args).WaitAsync(Timeout) != 2)
                throw new Exception("非法助手参数没有在启动前被拒绝。");

        foreach (string fault in new[] { "pre-cancel", "prepare-cancel", "prepare", "uac", "reject", "launch-unknown", "unknown", "read" })
        {
            Guid runId = Guid.NewGuid();
            var package = new GcuPreparedCpuPackage(runId, Sha256);
            using var cancellation = new CancellationTokenSource();
            int prepareAttempts = 0, launchAttempts = 0, readAttempts = 0;
            var prepareEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var prepareFinished = new TaskCompletionSource<GcuPreparedCpuPackage>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (fault == "pre-cancel") cancellation.Cancel();
            Task<GcuCpuRunOutcome> run = GcuCpuAppStage.RunCoreAsync(runId, _ => { }, cancellation.Token,
                id =>
                {
                    Interlocked.Increment(ref prepareAttempts);
                    if (id != runId) throw new Exception("Prepare收到错误的RunId。");
                    prepareEntered.TrySetResult();
                    if (fault == "prepare") throw new IOException("fixture: prepare failed");
                    return fault == "prepare-cancel" ? prepareFinished.Task : Task.FromResult(package);
                }, _ => Task.FromResult(true), (prepared, token) =>
                {
                    Interlocked.Increment(ref launchAttempts);
                    if (prepared != package || token != cancellation.Token)
                        throw new Exception("启动未使用本次包或停止token。");
                    if (fault == "uac") throw new Win32Exception(1223);
                    if (fault == "launch-unknown")
                        return Task.FromException<GcuCpuHostExit>(new IOException("fixture: lost host exit"));
                    return Task.FromResult(fault switch
                    {
                        "reject" => new GcuCpuHostExit(GcuCpuLaunchState.NotStarted, false, false, "fixture: launch rejected"),
                        "unknown" => new GcuCpuHostExit(GcuCpuLaunchState.Unknown, false, false, "fixture: PS exit unknown"),
                        _ => new GcuCpuHostExit(GcuCpuLaunchState.Launched, true, false, null)
                    });
                }, prepared =>
                {
                    Interlocked.Increment(ref readAttempts);
                    if (prepared != package) throw new Exception("读取了其他包。");
                    return Task.FromException<GcuCpuReadResult>(new InvalidDataException("fixture: evidence unavailable"));
                });

            try
            {
                if (fault == "prepare-cancel")
                {
                    await prepareEntered.Task.WaitAsync(Timeout);
                    cancellation.Cancel();
                    await StillWaiting(run, "取消时未等待Prepare退出。");
                    if (launchAttempts != 0) throw new Exception("Prepare尚未结束便尝试提权。");
                    prepareFinished.SetResult(package);
                }

                GcuCpuRunOutcome result = await run.WaitAsync(Timeout);
                bool cancelled = fault is "pre-cancel" or "prepare-cancel";
                bool noLaunch = cancelled || fault == "prepare";
                if (prepareAttempts != (fault == "pre-cancel" ? 0 : 1)
                    || launchAttempts != (noLaunch ? 0 : 1) || readAttempts != (fault == "read" ? 1 : 0))
                    throw new Exception($"{fault}: 出现启动重试、提前取消仍执行或未知退出仍读取原件。");
                if (fault is "launch-unknown" or "unknown" or "read")
                {
                    if (result.Evidence is not { } evidence || evidence.Stage.RunId != runId
                        || evidence.Stage.PackageSha256 != Sha256 || evidence.Stage.EvidenceState != "unverified"
                        || evidence.Validation.CpuComplete || evidence.Validation.RecoverySafe)
                        throw new Exception($"{fault}: 未保留本次包的未核实证据，或错误地报告测量/恢复成功。");
                }
                else if (result.Evidence is not null)
                    throw new Exception($"{fault}: 未启动却生成了CPU阶段证据。");
                if (!cancelled && string.IsNullOrWhiteSpace(result.Error))
                    throw new Exception($"{fault}: 启动或原件失败的错误事实丢失。");
                if (cancelled && !result.Cancelled)
                    throw new Exception($"{fault}: 提前取消事实丢失。");
                GcuCpuLaunchState expectedState = fault switch
                {
                    "launch-unknown" or "unknown" => GcuCpuLaunchState.Unknown,
                    "read" => GcuCpuLaunchState.Launched,
                    _ => GcuCpuLaunchState.NotStarted
                };
                if (result.LaunchState != expectedState)
                    throw new Exception($"{fault}: 丢失未启动、已启动或启动未知的区别。");
                if ((fault is "launch-unknown" or "unknown") && result.ProcessExited)
                    throw new Exception($"{fault}: 没有完整退出证据却报告退出成功。");
                if (fault == "read" && !result.ProcessExited)
                    throw new Exception("原件读取失败不应抹掉已确认的助手退出事实。");
            }
            finally { prepareFinished.TrySetResult(package); }
        }
    }

    private static async Task GcuHostRequiresVerificationBeforeLaunch()
    {
        foreach (string scenario in new[] { "success", "false", "exception", "cancel-before", "cancel-during" })
        {
            Guid id = Guid.NewGuid();
            var package = new GcuPreparedCpuPackage(id, Sha256);
            using var cancellation = new CancellationTokenSource();
            var verified = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var events = new List<string>();
            Task<GcuCpuRunOutcome> run = GcuCpuAppStage.RunCoreAsync(id, _ => { }, cancellation.Token,
                actualId =>
                {
                    TestAssert.Equal(id, actualId); events.Add("prepare");
                    if (scenario == "cancel-before") cancellation.Cancel();
                    return Task.FromResult(package);
                }, actual =>
                {
                    TestAssert.Equal(package, actual); events.Add("verify");
                    return verified.Task;
                }, (actual, token) =>
                {
                    TestAssert.Equal(package, actual); TestAssert.Equal(cancellation.Token, token); events.Add("launch");
                    return Task.FromResult(new GcuCpuHostExit(GcuCpuLaunchState.Launched, true, false, null));
                }, actual =>
                {
                    TestAssert.Equal(package, actual); events.Add("read");
                    return Task.FromResult(GcuCpuReadResult.Unverified(id, Sha256));
                });
            try
            {
                if (scenario != "cancel-before")
                {
                    TestAssert.Equal("prepare,verify", string.Join(',', events));
                    if (scenario == "cancel-during") cancellation.Cancel();
                    await StillWaiting(run, "核验未结束却已返回或请求提权。");
                    TestAssert.Equal("prepare,verify", string.Join(',', events));
                    if (scenario == "exception") verified.SetException(new IOException("fixture verification failed"));
                    else verified.SetResult(scenario != "false");
                }
                var outcome = await run.WaitAsync(Timeout);
                if (scenario == "success")
                {
                    TestAssert.Equal("prepare,verify,launch,read", string.Join(',', events));
                    TestAssert.True(outcome.LaunchState == GcuCpuLaunchState.Launched && outcome.ProcessExited);
                }
                else
                {
                    TestAssert.Equal(scenario == "cancel-before" ? "prepare" : "prepare,verify", string.Join(',', events));
                    TestAssert.True(outcome.LaunchState == GcuCpuLaunchState.NotStarted && outcome.Evidence is null && !outcome.ProcessExited);
                    TestAssert.Equal(scenario.StartsWith("cancel-", StringComparison.Ordinal), outcome.Cancelled);
                    TestAssert.True(!string.IsNullOrWhiteSpace(outcome.Error));
                }
            }
            finally { verified.TrySetResult(false); }
        }
    }

    private static async Task StillWaiting(Task task, string reason)
    {
        Task elapsed = Task.Delay(TimeSpan.FromMilliseconds(100), TimeProvider.System);
        if (await Task.WhenAny(task, elapsed) == task || task.IsCompleted)
            throw new Exception(reason);
    }
}
