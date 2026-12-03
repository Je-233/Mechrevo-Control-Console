namespace PerformanceTuner.Core;

// Presentation only; these flags never replace the controller's authorization checks.
public sealed record PresentationState(bool CanEditParameters, bool CanStart, bool CanStop,
    bool CanApply, bool CanDisable, bool HasRecoveryWarning, string DisabledReason,
    string PhaseLabel, string RecoveryLabel)
{
    public static PresentationState Create(OperatingMode? selectedMode, OperatingMode? actualMode,
        bool capabilitiesVerified, bool trustedSourceKnown, bool draftReady, bool reportEligible,
        bool enabledIntentKnown, RunPhase phase, RecoveryResult? recovery, bool blocked = false, bool stopped = false)
    {
        var selected = selectedMode is OperatingMode mode && Enum.IsDefined(mode);
        var busy = phase is RunPhase.Checking or RunPhase.Snapshotting or RunPhase.CpuScan
            or RunPhase.GpuScan or RunPhase.CandidateRetest or RunPhase.CombinedValidation or RunPhase.Restoring;
        var warning = phase == RunPhase.RecoveryBlocked || recovery is { Status: RecoveryStatus.Failed or RecoveryStatus.Conflict }
            || recovery is { Status: RecoveryStatus.Restored } && !string.IsNullOrWhiteSpace(recovery.Reason);
        var reason = !selected ? "请先选择查看模式。"
            : stopped ? "协调器已停止；不再自动应用。"
            : warning || blocked ? "恢复失败或控制已锁定；请核对原状态，不会强写。"
            : busy ? "执行中，参数已锁定。"
            : !capabilitiesVerified ? "硬件接口未核实；真实测算、应用和物理恢复不可用。"
            : !trustedSourceKnown ? "当前可信来源未知，不能加载报告或启用推荐。"
            : actualMode != selectedMode ? "所选查看模式与实际模式不一致；不会切换硬件模式。" : "";
        var ready = reason.Length == 0;
        // Closing a verified saved intent may be possible even when physical recovery is unavailable.
        return new(selected && !busy && !stopped, ready && draftReady, busy,
            ready && reportEligible, selected && trustedSourceKnown && enabledIntentKnown && !busy,
            warning, reason, DescribePhase(phase), DescribeRecovery(recovery));
    }

    public static string DescribePhase(RunPhase phase) => phase switch
    {
        RunPhase.Idle => "未运行", RunPhase.Checking => "检查能力", RunPhase.Snapshotting => "保存原状态",
        RunPhase.CpuScan => "CPU 扫描", RunPhase.GpuScan => "GPU 扫描", RunPhase.CandidateRetest => "候选复测",
        RunPhase.CombinedValidation => "组合复测", RunPhase.Restoring => "恢复中", RunPhase.Completed => "本轮完成",
        RunPhase.Stopped => "已停止", RunPhase.Failed => "失败", RunPhase.RecoveryBlocked => "恢复受阻，已锁定", _ => "未知"
    };
    public static string DescribeRecovery(RecoveryResult? recovery) => recovery is null ? "未尝试物理恢复" :
        (recovery.Status switch
        {
            RecoveryStatus.NotAttempted => "未尝试物理恢复", RecoveryStatus.Unavailable => "物理恢复不可用",
            RecoveryStatus.Restored when string.IsNullOrWhiteSpace(recovery.Reason) => "物理恢复成功（原状态，非出厂值）",
            RecoveryStatus.Restored or RecoveryStatus.Failed => "物理恢复失败",
            RecoveryStatus.Conflict => "物理恢复冲突，未覆盖外部状态", _ => "物理恢复状态未知"
        }) + (string.IsNullOrWhiteSpace(recovery.Reason) ? "" : $"：{recovery.Reason}");

    public static string DescribeControl(ControlResult result, bool isDisable) => isDisable
        ? $"推荐意图{(result.IntentDisabled ? "已确认关闭" : "未确认关闭")}；{DescribeRecovery(result.Recovery)}；{result.Status} {result.Reason}".TrimEnd()
        : $"当前操作：{result.Status} {result.Reason}".TrimEnd();

    public static ChartRecommendation CheckChartRecommendation(RunReport report, BenchmarkKind kind)
    {
        ArgumentNullException.ThrowIfNull(report);
        static ChartRecommendation Reject(string reason) => new(null, Array.Empty<MeasurementPoint>(), reason);
        if (!Enum.IsDefined(kind)) return Reject("推荐分项未知。");
        var recommendation = kind == BenchmarkKind.Cpu ? report.CpuRecommendation : report.GpuRecommendation;
        if (recommendation is null) return Reject("没有记录的推荐。");
        var request = report.Request;
        if (recommendation.RunId != request.RunId || recommendation.Mode != request.Mode || recommendation.BenchmarkKind != kind)
            return Reject("推荐轮次/模式/分项与图表作用域不一致。");
        var version = kind == BenchmarkKind.Cpu ? report.Identity.CpuWorkloadVersion : report.Identity.GpuWorkloadVersion;
        if (recommendation.CoreOffsetMHz != request.CoreOffsetMHz || recommendation.WorkloadVersion != version
            || (kind == BenchmarkKind.Cpu ? !request.CpuPowerLimitsW.Contains(recommendation.Setpoint)
                : !request.GpuLockedClocksMHz.Any(c => c == recommendation.Setpoint)))
            return Reject("推荐参数/负载版本与报告请求不一致。");
        bool SameParameters(MeasurementPoint p) => p.RunId == recommendation.RunId && p.Mode == recommendation.Mode
            && p.BenchmarkKind == recommendation.BenchmarkKind && p.Setpoint == recommendation.Setpoint
            && p.CoreOffsetMHz == recommendation.CoreOffsetMHz && p.WorkloadVersion == recommendation.WorkloadVersion;
        bool Valid(MeasurementPoint p) => SweetSpotSelector.Select(request.RunId, request.Mode, kind, new[] { p }) is not null;
        try
        {
            if (!Valid(recommendation)) return Reject("推荐测量无效或缺少必要实测值。");
            // Verify recorded selection without turning report identity into a trusted current source.
            var selected = SweetSpotSelector.Select(request.RunId, request.Mode, kind,
                report.Measurements.Concat(report.Retests).ToArray());
            if (selected != recommendation) return Reject("推荐不等于同作用域记录的有效选择。");
            var supports = report.Measurements.Where(p => SameParameters(p) && Valid(p)).ToArray();
            if (supports.Length == 0 || !report.Retests.Any(p => SameParameters(p) && Valid(p)))
                return Reject("推荐缺少同参数有效扫描/复测支持。");
            return new(recommendation, Array.AsReadOnly(supports));
        }
        catch (ArgumentException e) { return Reject("推荐核对拒绝：" + e.Message); }
    }
    public static IReadOnlyList<IReadOnlyList<MeasurementPoint>> ChartSegments(Guid runId, OperatingMode mode,
        BenchmarkKind kind, IReadOnlyList<MeasurementPoint> points)
    {
        // Reuse the selector's validation, including rejection of mixed workload versions.
        _ = SweetSpotSelector.Select(runId, mode, kind, points);
        var segments = new List<IReadOnlyList<MeasurementPoint>>();
        var segment = new List<MeasurementPoint>();
        void Flush()
        {
            if (segment.Count != 0)
                segments.Add(Array.AsReadOnly(segment.OrderBy(p => p.ActualAveragePowerW!.Value).ToArray()));
            segment.Clear();
        }
        foreach (var point in points.Where(p => p.RunId == runId && p.Mode == mode && p.BenchmarkKind == kind)
            .OrderBy(p => p.Setpoint))
        {
            if (SweetSpotSelector.Select(runId, mode, kind, new[] { point }) is null) Flush();
            else segment.Add(point);
        }
        Flush();
        return segments.AsReadOnly();
    }
}

// Local display evidence only; source authenticity and hardware application remain separate gates.
public sealed record ChartRecommendation(MeasurementPoint? Recommendation,
    IReadOnlyList<MeasurementPoint> ScanSupports, string? Reason = null);

// One edit handle for the focused field. The coordinator owns validation and saving.
public sealed class OffsetEditorPresentation(OffsetSyncCoordinator coordinator)
{
    private OffsetEdit? _edit;
    private string? _submittedDraft;
    private bool _discardRejectedDraft;

    public bool IsSubmitting { get; private set; }

    public static bool CanEdit(OffsetSyncView? view, bool controlsAvailable) =>
        controlsAvailable && view?.Phase is OffsetSyncPhase.Ready or OffsetSyncPhase.Editing or OffsetSyncPhase.Saved;

    public static string DescribeConfirmed(int? confirmedMHz) => confirmedMHz is int value
        ? FormattableString.Invariant($"官方核心偏移：{value} MHz") : "官方核心偏移：未知";

    public static string DescribeStatus(OffsetSyncView? view)
    {
        var status = view?.Phase switch
        {
            OffsetSyncPhase.Ready => "官方偏移已读取。",
            OffsetSyncPhase.Editing => "编辑中，按回车或离开输入框提交。",
            OffsetSyncPhase.Submitting => "正在同步核心偏移。",
            OffsetSyncPhase.Saved or OffsetSyncPhase.PendingVerification =>
                (view.Saved == OffsetConfirmation.Confirmed ? "官方保存已确认" : "官方保存未确认") + "，" +
                (view.Applied switch
                {
                    OffsetConfirmation.Confirmed => "生效已确认",
                    OffsetConfirmation.NotApplicable => "非活动模式，生效状态不适用",
                    _ => "生效未确认"
                }) + "。",
            OffsetSyncPhase.Conflict => "官方偏移发生变化，需重新核对。",
            OffsetSyncPhase.Failed => "无法确认官方偏移。",
            OffsetSyncPhase.Stopped => "偏移同步已停止。",
            _ => "正在等待官方偏移读值。"
        };
        return string.IsNullOrWhiteSpace(view?.Reason) ? status : $"{status} {view.Reason}";
    }

    public void Begin(OperatingMode mode)
    {
        if (IsSubmitting || coordinator.GetView(mode).Phase == OffsetSyncPhase.Editing) return;
        _edit = coordinator.BeginEdit(mode);
        _submittedDraft = null;
    }

    public void Update(string text)
    {
        if (!IsSubmitting && _edit is { } edit) coordinator.UpdateDraft(edit, text);
    }

    public async Task CommitAsync()
    {
        if (IsSubmitting || _edit is not { } edit) return;
        var mode = edit.Baseline.Evidence!.Mode;
        var view = coordinator.GetView(mode);
        if (view.Phase != OffsetSyncPhase.Editing || view.Draft == _submittedDraft) return;

        _submittedDraft = view.Draft;
        IsSubmitting = true;
        try { await coordinator.CommitAsync(edit, CancellationToken.None); }
        finally
        {
            if (coordinator.GetView(mode).Phase != OffsetSyncPhase.Editing) _edit = null;
            IsSubmitting = false;
            if (_discardRejectedDraft)
            {
                _discardRejectedDraft = false;
                Cancel();
            }
        }
    }

    public void Cancel()
    {
        if (_edit is not { } edit) return;
        if (IsSubmitting)
        {
            _discardRejectedDraft = true;
            return;
        }
        _edit = null;
        _submittedDraft = null;
        coordinator.CancelEdit(edit);
    }
}
