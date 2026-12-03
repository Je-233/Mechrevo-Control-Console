using PerformanceTuner.Core;

namespace PerformanceTuner.App;

public sealed partial class MainViewModel
{
    private readonly ICpuGpuMeasurementRunner? _cpuGpuRunner;
    private CancellationTokenSource? _cpuGpuCancellation;
    private Task _cpuGpuTask = Task.CompletedTask;
    private Task _cpuGpuReadTask = Task.CompletedTask;
    private CancellationTokenSource? _cpuRecoveryReviewCancellation;
    private Task _cpuRecoveryReviewTask = Task.CompletedTask;
    private bool _cpuGpuReading, _cpuGpuRecoveryBlocked, _cpuGpuHistoryChecked;
    private string? _cpuGpuRecoveryText;
    private string? _cpuGpuRecoveryWarning;
    private string _cpuGpuRunId = "";
    public bool CanRunCpuGpu => _cpuGpuRunner is not null && _cpuGpuHistoryChecked && IsGamingSelected && CanSelectMode
        && _recommendationOperations == 0 && _runs.Phase != RunPhase.RecoveryBlocked && _modes.HistoryBlockReason is null;
    public bool CanLoadCpuGpu => _cpuGpuRunner is not null && IsOperationIdle && _recommendationOperations == 0;
    public bool CanStopCpuGpu => !_exiting && _cpuGpuCancellation is { IsCancellationRequested: false };
    public bool CanReviewCpuRecovery => _cpuGpuRunner?.CanReviewRecovery == true && _cpuGpuHistoryChecked
        && IsOperationIdle && _recommendationOperations == 0;
    public Task ReviewCpuRecoveryAsync()
    {
        if (_cpuRecoveryReviewCancellation is not null) return _cpuRecoveryReviewTask;
        if (!CanReviewCpuRecovery) return Task.CompletedTask;
        if (!Guid.TryParseExact(_cpuGpuRunId.Trim(), "D", out var runId) || runId == Guid.Empty)
        {
            CpuGpuText = "请填写需要复核的共同运行编号。";
            Refresh();
            return Task.CompletedTask;
        }
        var cancellation = new CancellationTokenSource();
        _cpuRecoveryReviewCancellation = cancellation;
        CpuGpuText = "正在只读复核游戏 Profile-1 原功耗；请保持 SPC 页面可见，等待页面与固件读取完成。";
        _cpuRecoveryReviewTask = ExecuteRecoveryReviewAsync(runId, cancellation);
        Refresh();
        return _cpuRecoveryReviewTask;
    }

    private async Task ExecuteRecoveryReviewAsync(Guid runId, CancellationTokenSource cancellation)
    {
        await Task.Yield();
        bool passed = false;
        string message;
        try
        {
            var result = await _cpuGpuRunner!.ReviewRecoveryAsync(runId, cancellation.Token);
            passed = result.Passed;
            message = passed
                ? $"上次失败记录保持。当前原值 80/80/165 W 已核对，复核编号 {result.CheckId:D}。请完全退出后重新打开程序，再检查所有历史记录。收据：{result.ReceiptPath}"
                : $"只读复核未通过。复核编号 {result.CheckId:D}。{result.Error}";
        }
        catch (Exception error) { message = $"只读复核未完成：{error.Message}"; }
        try
        {
            if (!passed) await CheckCpuGpuRecoveryHistoryAsync(CancellationToken.None);
        }
        finally
        {
            CpuGpuText = message;
            _actionText = CpuGpuText;
            _cpuRecoveryReviewCancellation = null;
            cancellation.Dispose();
            Refresh();
        }
    }
    public string CpuGpuRunId
    {
        get => _cpuGpuRunId;
        set { if (CanLoadCpuGpu) { _cpuGpuRunId = value; Changed(nameof(CpuGpuRunId)); } }
    }
    private string _cpuGpuText = "尚未进行 CPU 与 GPU 测量。";
    public string CpuGpuText
    {
        get => _cpuGpuRecoveryWarning is { } warning ? $"{_cpuGpuText}{Environment.NewLine}{warning}" : _cpuGpuText;
        private set => _cpuGpuText = value;
    }

    private async Task CheckCpuGpuRecoveryHistoryAsync(CancellationToken token)
    {
        if (_cpuGpuRunner is null) return;
        _cpuGpuHistoryChecked = false;
        string? reason;
        try { reason = await _cpuGpuRunner.CheckRecoveryHistoryAsync(token); }
        catch (Exception error) when (!token.IsCancellationRequested)
        {
            reason = $"共同测量历史无法确认恢复，请先人工核对。{error.Message}";
        }
        token.ThrowIfCancellationRequested();
        _cpuGpuHistoryChecked = true;
        if (reason is null) return;
        _cpuGpuRecoveryBlocked = true;
        _cpuGpuRecoveryText = "上次共同测量的恢复尚未确认，请人工核对原功耗设置。";
        _cpuGpuRecoveryWarning ??= reason;
        CpuGpuText = _cpuGpuRecoveryText;
        _modes.Block(CpuGpuText);
    }

    public Task RequestCpuGpuAsync()
    {
        if (_cpuGpuCancellation is not null) return _cpuGpuTask;
        if (!CanRunCpuGpu) return Task.CompletedTask;
        var runId = Guid.NewGuid();
        _cpuGpuRunId = runId.ToString("D");
        var cancellation = new CancellationTokenSource();
        _cpuGpuCancellation = cancellation;
        _cpuGpuRecoveryText = "等待本次 CPU 测量结束和恢复核对。";
        _readyOffset = null;
        _reports.Remove(OperatingMode.Gaming);
        CpuGpuText = "正在准备 CPU 与 GPU 测量。";
        _cpuGpuTask = ExecuteCpuGpuAsync(runId, cancellation);
        Refresh();
        return _cpuGpuTask;
    }

    private async Task ExecuteCpuGpuAsync(Guid runId, CancellationTokenSource cancellation)
    {
        await Task.Yield();
        try
        {
            var result = await _cpuGpuRunner!.RunAsync(runId, message => OnUi(() =>
            {
                CpuGpuText = message;
                Refresh();
            }), cancellation.Token);
            ShowCpuGpuResult(result, _cpuGpuRunner.ResultPath(runId));
        }
        catch (Exception error)
        {
            _cpuGpuRecoveryBlocked = true;
            _cpuGpuRecoveryText = "未取得完整的恢复结果，请人工核对原功耗设置。";
            _cpuGpuRecoveryWarning ??= $"共同测量 {runId:D}：{_cpuGpuRecoveryText}";
            CpuGpuText = $"CPU 与 GPU 测量未完成：{error.Message}。{_cpuGpuRecoveryText}";
            _modes.Block(CpuGpuText);
        }
        finally
        {
            _actionText = CpuGpuText;
            _cpuGpuCancellation = null;
            cancellation.Dispose();
            Refresh();
        }
    }

    private void ShowCpuGpuResult(CpuGpuRunResult result, string path)
    {
        CpuGpuText = CpuGpuMeasurementText.Describe(result, path);
        bool unresolved = result.RecoveryBlocked && result.RecoveryReview is null;
        _cpuGpuRecoveryBlocked |= unresolved;
        if (unresolved)
            _cpuGpuRecoveryWarning ??= $"共同测量 {result.Request.RunId:D} 的恢复尚未确认，请人工核对原功耗设置。{result.Cpu?.Recovery.Reason ?? result.Error}";
        _cpuGpuRecoveryText = _cpuGpuRecoveryBlocked ? _cpuGpuRecoveryWarning
            : result.RecoveryReview is not null ? "上次失败保持，当前原功耗已经独立复核。"
            : result.Cpu is not { } cpu ? "未取得 CPU 恢复结果。"
            : !cpu.WriteAttempted && cpu.Recovery.Status == RecoveryStatus.NotAttempted ? "本次未调节 CPU 功耗，无需恢复。"
            : PresentationState.DescribeRecovery(cpu.Recovery);
        if (_cpuGpuRecoveryBlocked) _modes.Block(CpuGpuText);
    }

    private Task StopCpuGpuAsync()
    {
        var task = _cpuGpuTask;
        if (_cpuGpuCancellation is { IsCancellationRequested: false } cancellation)
        {
            CpuGpuText = "已请求停止，正在等待当前阶段收尾和 CPU 恢复结果。";
            _actionText = CpuGpuText;
            cancellation.Cancel();
            Refresh();
        }
        return task;
    }

    public Task LoadCpuGpuAsync()
    {
        if (!CanLoadCpuGpu) return Task.CompletedTask;
        if (!Guid.TryParseExact(_cpuGpuRunId.Trim(), "D", out var id) || id == Guid.Empty)
        {
            CpuGpuText = "请填写有效的共同运行编号。";
            Refresh();
            return Task.CompletedTask;
        }
        _cpuGpuReading = true;
        _cpuGpuReadTask = ReadCpuGpuAsync(id);
        Refresh();
        return _cpuGpuReadTask;
    }

    private async Task ReadCpuGpuAsync(Guid id)
    {
        await Task.Yield();
        try
        {
            var result = await _cpuGpuRunner!.ReadAsync(id);
            ShowCpuGpuResult(result, _cpuGpuRunner.ResultPath(id));
        }
        catch (Exception error) { CpuGpuText = $"读取共同测量结果失败：{error.Message}"; }
        finally { _cpuGpuReading = false; Refresh(); }
    }
}
