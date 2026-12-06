using System.ComponentModel;
using System.Globalization;
using Microsoft.UI.Dispatching;
using PerformanceTuner.Core;

namespace PerformanceTuner.App;

public sealed partial class MainViewModel : INotifyPropertyChanged
{
    private sealed class Draft
    {
        public string Cpu = "";
        public string Gpu = "";
        public (ScanPlan? Plan, string? Reason) Parsed = ScanPlan.Parse("", "");
    }
    private readonly DispatcherQueue _dispatcher;
    private readonly DevModeSwitchClient? _devModeSwitch;
    private Task _modeSwitchTask = Task.CompletedTask;
    private bool _switchingMode;
    private DevModeSwitchResult? _modeSwitchResult;
    private OperatingMode? _requestedSwitchMode;
    private string _modeSwitchText = "尚未发送切档请求。";
    private readonly Dictionary<OperatingMode, Draft> _drafts = Enum.GetValues<OperatingMode>().ToDictionary(m => m, _ => new Draft());
    private readonly Dictionary<OperatingMode, RunReport> _reports = new();
    private readonly Func<CancellationToken, Task<HardwareResult<TrustedSource>>>? _readCurrentSource;
    private readonly string _workspaceRoot;
    private string? _sourceProblem;
    private readonly IHardwareSession _hardware;
    private readonly IBenchmarkRunner _runner;
    private readonly IRecoveryMonitor _monitor;
    private readonly ModeApplicationCoordinator _modes;
    private readonly RunController _runs;
    private readonly IOfficialOffsetSession _officialOffsets;
    private readonly OffsetSyncCoordinator _offsets;
    private readonly OffsetEditorPresentation _offsetEditor;
    private OperatingMode? _actualMode;
    private int _selectedModeIndex;
    private bool _loading, _exiting, _starting, _capabilitiesVerified;
    private CancellationTokenSource? _readinessCancellation;
    private Task _readinessTask = Task.CompletedTask;
    private bool _cpuShortLoadRunning;
    private string _availabilityReason = "测算条件尚未检查。";
    private string _cpuShortLoadText = "CPU 短测入口尚未接入。";
    private readonly ICpuShortLoadRunner? _cpuShortLoadRunner;
    private CancellationTokenSource? _cpuShortLoadCancellation;
    private Task _cpuShortLoadTask = Task.CompletedTask;
    private readonly Func<bool, CancellationToken, Task<GamePl1Result>>? _gamePl1Run;
    private CancellationTokenSource? _gamePl1Cancellation;
    private Task _gamePl1Task = Task.CompletedTask;
    private string? _gamePl1RecoveryText;
    private bool _gamePl1RecoveryBlocked;
    private int _recommendationOperations;
    private OfficialOffsetSnapshot? _readyOffset;
    private RunProgress? _progress;
    private readonly List<(RunPhase Phase, MeasurementPoint Point)> _livePoints = new();
    private readonly HashSet<Guid> _sessionRuns = new();
    private CancellationTokenSource? _runCancellation;
    private Task _measurementTask = Task.CompletedTask;
    private RecoveryResult? _actionRecovery;
    private string _actionText = "未运行；本次未应用推荐，持久化启用意图未知。";
    private string _reportId = "";
    private string _reportMessage = "尚未核对当前设备和版本。";

    public MainViewModel(DispatcherQueue dispatcher)
        : this(dispatcher, new UnavailableHardwareSession(), new UnavailableBenchmarkRunner(),
            new UnavailableRecoveryMonitor(), null, new UnavailableOfficialOffsetSession()) { }

    public MainViewModel(DispatcherQueue dispatcher, IHardwareSession hardware, IBenchmarkRunner runner,
        IRecoveryMonitor monitor, IPerformanceStore? store, IOfficialOffsetSession officialOffsets)
        : this(dispatcher, hardware, runner, monitor, store, officialOffsets, null) { }

    internal MainViewModel(DispatcherQueue dispatcher, IHardwareSession hardware, IBenchmarkRunner runner,
        IRecoveryMonitor monitor, IPerformanceStore? store, IOfficialOffsetSession officialOffsets,
        ICpuShortLoadRunner? cpuShortLoadRunner = null, Func<bool, CancellationToken, Task<GamePl1Result>>? gamePl1Run = null,
        Func<CancellationToken, Task<HardwareResult<TrustedSource>>>? readCurrentSource = null, string? workspaceRoot = null,
        ICpuGpuMeasurementRunner? cpuGpuRunner = null)
    {
        _dispatcher = dispatcher;
        _devModeSwitch = App.DevDiagnosticsEnabled ? DevModeSwitchClient.FromEnvironment() : null;
        _hardware = hardware; _runner = runner; _monitor = monitor;
        _readCurrentSource = readCurrentSource; _workspaceRoot = workspaceRoot ?? JsonStore.AllowedWorkspaceRoot;
        _cpuShortLoadRunner = cpuShortLoadRunner;
        _gamePl1Run = gamePl1Run;
        _cpuGpuRunner = cpuGpuRunner;
        _cpuGpuHistoryChecked = cpuGpuRunner is null;
        _cpuShortLoadText = cpuShortLoadRunner is null
            ? "CPU 短测入口尚未接入；正式 CPU/GPU 测算仍不可用。"
            : "当前入口仅支持已验证的 Intel Core i5-11400H 单封装环境；需要管理员权限、PawnIO 和交流供电。其他设备需逐机安装 PawnIO 并单独验证。";
        _officialOffsets = officialOffsets;
        _modes = new(hardware, monitor, store, _officialOffsets, _workspaceRoot);
        _offsets = new(_officialOffsets, _modes);
        _offsetEditor = new(_offsets);
        _runs = RunController.ForCurrentStore(hardware, runner, monitor, _modes, _offsets);
        _runs.ProgressChanged += OnRunProgress;
        _modes.ModeObserved += OnModeObserved;
        _offsets.StateChanged += OnOffsetStateChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public int SelectedModeIndex
    {
        get => _selectedModeIndex;
        set
        {
            App.DevLog?.Write("mode.requested", new { requestedIndex = value, state = DiagnosticState });
            if (!CanSelectMode || value == _selectedModeIndex || value is < -1 or > 2)
            {
                App.DevLog?.Write("mode.ignored", new
                {
                    requestedIndex = value,
                    reason = !CanSelectMode ? "selection_blocked" : value == _selectedModeIndex ? "already_selected" : "invalid_index",
                    state = DiagnosticState
                });
                return;
            }
            CancelOffsetEdit();
            _readyOffset = null;
            _selectedModeIndex = value;
            App.DevLog?.Write("mode.applied", new { state = DiagnosticState });
            Refresh();
        }
    }
    public OperatingMode? SelectedMode => _selectedModeIndex is >= 0 and <= 2 ? (OperatingMode)_selectedModeIndex : null;
    private Draft? CurrentDraft => SelectedMode is OperatingMode mode ? _drafts[mode] : null;
    public string OfficeCardSummary => DescribeDraft(OperatingMode.Office);
    public string GamingCardSummary => DescribeDraft(OperatingMode.Gaming);
    public string TurboCardSummary => DescribeDraft(OperatingMode.Turbo);
    public bool IsOfficeSelected => ModeCardPresentation.IsSelected(SelectedMode, OperatingMode.Office);
    public bool IsGamingSelected => ModeCardPresentation.IsSelected(SelectedMode, OperatingMode.Gaming);
    public bool IsTurboSelected => ModeCardPresentation.IsSelected(SelectedMode, OperatingMode.Turbo);
    public string SelectedModeName => ModeCardPresentation.DescribeMode(SelectedMode);
    private string DescribeDraft(OperatingMode mode)
    {
        var draft = _drafts[mode];
        var offset = _offsets.GetView(mode);
        return ModeCardPresentation.DescribeDraft(draft.Cpu, draft.Gpu,
            offset.Phase == OffsetSyncPhase.Editing ? offset.Draft : null,
            _readyOffset?.Evidence is { } baseline && baseline.Mode == mode ? baseline.CoreOffsetMHz : null);
    }
    private void DraftChanged(string property)
    {
        if (CurrentDraft is { } draft) draft.Parsed = ScanPlan.Parse(draft.Cpu, draft.Gpu);
        Changed(property);
        var summary = SelectedMode switch
        {
            OperatingMode.Office => nameof(OfficeCardSummary),
            OperatingMode.Gaming => nameof(GamingCardSummary),
            OperatingMode.Turbo => nameof(TurboCardSummary),
            _ => null
        };
        if (summary is not null) Changed(summary);
        Changed(nameof(ScanPlanText)); Changed(nameof(CanStart)); Changed(nameof(DisabledReason));
    }
    public string CpuDraft { get => CurrentDraft?.Cpu ?? ""; set { if (CanEditParameters && CurrentDraft is { } d) { d.Cpu = value; DraftChanged(nameof(CpuDraft)); } } }
    public string GpuDraft { get => CurrentDraft?.Gpu ?? ""; set { if (CanEditParameters && CurrentDraft is { } d) { d.Gpu = value; DraftChanged(nameof(GpuDraft)); } } }
    private OffsetSyncView? SelectedOffsetView => SelectedMode is OperatingMode mode ? _offsets.GetView(mode) : null;
    public string OffsetDraft => SelectedOffsetView?.Draft ?? "";
    public string OfficialOffsetText => _readyOffset?.Evidence is { } evidence && evidence.Mode == SelectedMode
        ? $"测算条件检查时的核心偏移：{evidence.CoreOffsetMHz} MHz（只读基线）。"
        : OffsetEditorPresentation.DescribeConfirmed(null);
    public string OffsetStatusText => "核心偏移编辑与官方双向同步暂缓接入；测算保持已核实的当前偏移。";
    public bool IsOffsetEditing => SelectedOffsetView?.Phase == OffsetSyncPhase.Editing;
    public bool CanEditOffset => false;
    public string ReportId { get => _reportId; set { _reportId = value; Changed(nameof(ReportId)); } }
    private bool HasEnabledIntent => SelectedMode is OperatingMode mode
        && _modes.Settings?.Modes.Any(c => c.Mode == mode && c.EnabledRunId.HasValue) == true;
    private (ScanPlan? Plan, string? Reason) ParsedPlan => CurrentDraft?.Parsed ?? (null, "请先选择查看模式。");
    private bool ReportEligible => SelectedMode is OperatingMode mode && _modes.CurrentStore?.Source is { } source
        && RecommendationEligibility.Validate(DisplayReport, mode, source.Identity, source.Versions, source.Revision).IsEligible;
    private PresentationState State => PresentationState.Create(SelectedMode, _actualMode, _capabilitiesVerified,
        _modes.CurrentStore?.Source is not null, ParsedPlan.Plan is not null && _readyOffset?.Evidence?.Mode == SelectedMode,
        ReportEligible, HasEnabledIntent, _runs.Phase, _actionRecovery, _modes.IsBlocked, _modes.IsStopped);
    private bool IsOperationIdle => !_loading && !_exiting && !_switchingMode && !_starting && !_cpuShortLoadRunning
        && _readinessCancellation is null && _gamePl1Cancellation is null && !State.CanStop
        && _cpuGpuCancellation is null && !_cpuGpuReading && _cpuRecoveryReviewCancellation is null;
    public bool CanSelectMode => IsOperationIdle && !_gamePl1RecoveryBlocked && !_cpuGpuRecoveryBlocked;
    public bool CanCheckReadiness => CanSelectMode && SelectedMode.HasValue && _recommendationOperations == 0;
    public bool CanRunCpuShortLoad => _cpuShortLoadRunner is not null && _cpuGpuHistoryChecked && CanSelectMode;
    public bool CanStopCpuShortLoad => !_exiting && _cpuShortLoadRunning;
    public bool IsCpuShortLoadRunning => _cpuShortLoadRunning;
    public string CpuShortLoadText => _cpuShortLoadText;
    public bool CanRunGamePl1 => _gamePl1Run is not null && _cpuGpuHistoryChecked && IsGamingSelected && CanSelectMode
        && _recommendationOperations == 0 && _runs.Phase != RunPhase.RecoveryBlocked && _modes.HistoryBlockReason is null;
    public bool CanStopGamePl1 => !_exiting && _gamePl1Cancellation is { IsCancellationRequested: false };
    public string GamePl1Text { get; private set; } = "尚未运行游戏档 CPU 功耗诊断。";
    public string ScanPlanText => ParsedPlan is { Plan: { } plan }
        ? $"扫描计划：CPU {plan.CpuPowerLimitsW.Count} 档，GPU {plan.GpuLockedClocksMHz.Count} 档；含复测和组合共 {plan.MinimumMeasurementCount}–{plan.MaximumMeasurementCount} 个测量窗口。参数范围仍需硬件核实。"
        : ParsedPlan.Reason ?? "请填写扫描计划。";
    public bool DevModeSwitchEnabled => _devModeSwitch is not null;
    public string ModeSelectionHint => DevModeSwitchEnabled
        ? "Dev：点击卡片切换官方档位，并读回服务与风扇模式。正式多档测算仍待接入。"
        : "仅查看模式，不切换官方硬件模式。正式测算需通过硬件条件检查。";
    public string ModeSwitchText => DevModeSwitchEnabled ? _modeSwitchText : "";
    internal object DiagnosticState => new
    {
        selectedModeIndex = _selectedModeIndex, selectedModeName = SelectedModeName,
        canSelectMode = CanSelectMode, loading = _loading, exiting = _exiting,
        runPhase = _runs.Phase.ToString(), canStop = CanStop,
        modesBlocked = _modes.IsBlocked, modesStopped = _modes.IsStopped,
        actualMode = _actualMode?.ToString(), offsetPhase = SelectedOffsetView?.Phase.ToString(),
        canEditOffset = CanEditOffset, modeSwitchEnabled = DevModeSwitchEnabled, switchingMode = _switchingMode,
        switchCode = _modeSwitchResult?.Code, serviceMode = _modeSwitchResult?.ServiceMode?.ToString(),
        firmwareMode = _modeSwitchResult?.FirmwareMode?.ToString()
    };
    public bool CanEditParameters => CanSelectMode && State.CanEditParameters;
    public bool CanStart => _cpuGpuHistoryChecked && CanSelectMode && State.CanStart;
    public bool CanStop => CanStopCpuGpu || CanStopGamePl1 || (!_exiting && (_starting || State.CanStop));
    public bool CanApply => _cpuGpuHistoryChecked && CanSelectMode && State.CanApply;
    public bool CanDisable => _cpuGpuHistoryChecked && CanSelectMode && State.CanDisable;
    public bool CanLoadReport => CanCheckReadiness;
    public string ActualModeText => _modeSwitchResult is { } result
        ? $"最近服务报告：{ModeCardPresentation.DescribeMode(result.ServiceMode)}；固件风扇读回：{ModeCardPresentation.DescribeMode(result.FirmwareMode)}。"
          + (_requestedSwitchMode is OperatingMode requested && result.IsVerifiedFor(requested)
              ? " 两者与请求一致；CPU/GPU完整配置未逐项验收。" : " 切档结果未确认。")
        : _actualMode switch
    {
        OperatingMode.Office => "当前真实模式：办公", OperatingMode.Gaming => "当前真实模式：游戏",
        OperatingMode.Turbo => "当前真实模式：狂飙", _ => "当前真实模式：未知（未核实模式映射/状态接口）"
    };
    public string DisabledReason => _modes.HistoryBlockReason is { } history ? history
        : _gamePl1RecoveryBlocked ? "CPU 功耗恢复尚未确认，请人工核对游戏档原设置。"
        : _gamePl1Cancellation is not null ? "游戏档 CPU 诊断进行中，请等待结束和恢复核对。"
        : _readinessCancellation is not null ? "正在核对测算条件。"
        : !_capabilitiesVerified ? _availabilityReason
        : State.DisabledReason.Length != 0 ? State.DisabledReason
        : ParsedPlan.Reason ?? (_readyOffset is null ? "请检查测算条件，读取本轮状态。" : "");
    public string ProgressText => _progress is not { } p || p.Mode != SelectedMode ? "尚未开始本轮测算。"
        : $"{PresentationState.DescribePhase(p.Phase)} · 已完成 {p.CompletedMeasurements} 个测量窗口"
            + (p.Kind is null ? "。" : $"；{p.Kind} 目标 {p.Setpoint:0.##} {(p.Kind == BenchmarkKind.Cpu ? "W" : "MHz")}。");
    public bool IsMeasuring => _starting || _cpuShortLoadRunning || _gamePl1Cancellation is not null || _cpuGpuCancellation is not null || State.CanStop;
    public bool IsLiveChart => _starting && _progress?.Mode == SelectedMode;
    public Guid? LiveRunId => IsLiveChart ? _progress?.RunId : null;
    public IReadOnlyList<MeasurementPoint> LiveScanPoints => _livePoints.Where(p => p.Phase is RunPhase.CpuScan or RunPhase.GpuScan).Select(p => p.Point).ToArray();
    public string PhaseText => _cpuGpuCancellation is not null ? "当前操作阶段：CPU 与 GPU 测量，详见上方结果。"
        : _gamePl1Cancellation is { } active
        ? (active.IsCancellationRequested ? "当前操作阶段：CPU 诊断停止中，等待恢复。" : "当前操作阶段：游戏档 CPU 诊断。")
        : _gamePl1RecoveryBlocked ? "当前操作阶段：CPU 功耗恢复待人工核对。" : $"当前操作阶段：{State.PhaseLabel}（非历史报告状态）";
    public string RecoveryText => _modes.HistoryBlockReason is { } history ? $"历史恢复状态：{history}"
        : _cpuGpuRecoveryText is { } cpuGpuRecovery ? $"CPU 与 GPU 测量恢复状态：{cpuGpuRecovery}"
        : _gamePl1Cancellation is not null ? "CPU 诊断恢复状态：等待原功耗设置的恢复结果。"
        : _gamePl1RecoveryText is { } recovery ? $"CPU 诊断恢复状态：{recovery}"
        : $"当前恢复状态：{State.RecoveryLabel}";
    public string ActionText => _actionText;
    public string ReportMessage => _reportMessage;
    public string IntentText => _modes.Settings is null ? "推荐启用意图：未知（未加载可信设置）；本次生效：未确认"
        : $"所选模式推荐意图：{(HasEnabledIntent ? "已启用" : "未启用")}；本次生效：{(_modes.EffectiveRunId is null ? "未确认" : "已核实")}";
    public RunReport? DisplayReport => SelectedMode is OperatingMode mode && _reports.TryGetValue(mode, out var report) ? report : null;
    public bool IsSessionReport => DisplayReport is { } report && _sessionRuns.Contains(report.Request.RunId);
    public string ReportSummary => DisplayReport is not { } report ? "暂无测算报告；完成后的结果会显示在这里。"
        : $"{(IsSessionReport ? "本次会话报告" : "历史报告")} {report.Request.RunId}；{DescribeRunStatus(report.Status)}；{PresentationState.DescribeRecovery(report.Recovery)}。"
            + (string.IsNullOrWhiteSpace(report.StatusReason) ? "" : $" 原因：{report.StatusReason}");
    private static string DescribeRunStatus(RunStatus status) => status switch
    {
        RunStatus.Completed => "测算完成", RunStatus.Stopped => "已停止", RunStatus.Aborted => "因状态变化中止",
        RunStatus.RecoveryFailed => "恢复失败", RunStatus.Failed => "测算失败", RunStatus.Running => "正在测算", _ => "未开始"
    };
    public string RecommendationText
    {
        get
        {
            if (DisplayReport is not { } report || !ReportEligible) return "暂无可应用的推荐；需要有效扫描、候选复测、组合验证和恢复结果。";
            string Describe(BenchmarkKind kind)
            {
                var single = (kind == BenchmarkKind.Cpu ? report.CpuRecommendation : report.GpuRecommendation)!;
                var combined = (kind == BenchmarkKind.Cpu ? report.CombinationValidation.CpuMeasurement : report.CombinationValidation.GpuMeasurement)!;
                var delta = (combined.Score!.Value / single.Score!.Value - 1) * 100;
                return $"{kind}：{single.Setpoint:0.##} {(kind == BenchmarkKind.Cpu ? "W 功耗限制" : "MHz 锁频")}，实测 {single.ActualAveragePowerW:0.##} W；组合得分变化 {delta:+0.##;-0.##;0}%。";
            }
            return "达到同模式同分项最高有效得分 95% 的最低实测功耗档位：" + Environment.NewLine
                + Describe(BenchmarkKind.Cpu) + Environment.NewLine + Describe(BenchmarkKind.Gpu)
                + Environment.NewLine + "本轮测算结束不自动启用新推荐；点击应用后另行确认生效。";
        }
    }
    public IReadOnlyList<MeasurementRow> Rows => IsLiveChart
        ? _livePoints.Select(p => new MeasurementRow(PresentationState.DescribePhase(p.Phase), p.Point)).ToArray()
        : DisplayReport is not { } report ? Array.Empty<MeasurementRow>()
        : report.Measurements.Select(p => new MeasurementRow("扫描", p))
            .Concat(report.Retests.Select(p => new MeasurementRow("复测", p)))
            .Concat(new[] { report.CombinationValidation.CpuMeasurement, report.CombinationValidation.GpuMeasurement }
                .OfType<MeasurementPoint>().Select(p => new MeasurementRow("组合", p))).ToArray();

    public Task InitializeAsync() => RefreshReadinessAsync();
    public Task RefreshReadinessAsync() => StartReadOnlyCheck(loadReport: false);
    public Task LoadReportAsync() => StartReadOnlyCheck(loadReport: true);
    private Task StartReadOnlyCheck(bool loadReport)
    {
        if (!CanSelectMode || _recommendationOperations != 0 || (loadReport && !SelectedMode.HasValue)) return Task.CompletedTask;
        var cancellation = new CancellationTokenSource();
        _readinessCancellation = cancellation;
        _loading = loadReport;
        if (!loadReport) { _capabilitiesVerified = false; _readyOffset = null; }
        _readinessTask = CheckReadinessAsync(cancellation, loadReport);
        if (!_readinessTask.IsCompleted) Refresh();
        return _readinessTask;
    }

    private async Task RefreshCurrentSourceAsync(CancellationToken token)
    {
        if (_readCurrentSource is null) return;
        var previous = _modes.CurrentStore;
        IPerformanceStore? next = null;
        string? problem = null;
        try
        {
            var result = await _readCurrentSource(token);
            token.ThrowIfCancellationRequested();
            if (result is { Status: ControlStatus.Success, Value: { } source } && string.IsNullOrWhiteSpace(result.Reason))
                next = source == previous?.Source ? previous : new JsonPerformanceStore(_workspaceRoot, source);
            else problem = result.Reason ?? "缺少当前设备或正式组件的版本。";
        }
        catch (Exception e) { problem = token.IsCancellationRequested ? "身份核对已取消。" : $"身份核对失败：{e.Message}"; }
        await UpdateSourceAsync(next, problem);
        token.ThrowIfCancellationRequested();
    }

    private async Task UpdateSourceAsync(IPerformanceStore? next, string? problem)
    {
        var previous = _modes.CurrentStore;
        if (!ReferenceEquals(previous, next))
        {
            await _modes.ReplaceStoreAsync(next, CancellationToken.None);
            _reports.Clear(); _sessionRuns.Clear(); _progress = null; _actualMode = null;
            _capabilitiesVerified = false; _readyOffset = null;
            _availabilityReason = "设备或版本已更新，请重新检查测算条件。";
            _reportMessage = "当前设备和版本已核对，可按运行编号查看匹配的历史报告。";
            if (previous is not null) _actionText = "设备或版本已变化，之前的推荐生效状态需要重新核对。";
        }
        _sourceProblem = problem;
        if (problem is not null) _availabilityReason = _reportMessage = problem;
    }

    private async Task CheckReadinessAsync(CancellationTokenSource cancellation, bool loadReport)
    {
        var token = cancellation.Token;
        try
        {
            await CheckCpuGpuRecoveryHistoryAsync(token);
            if (_cpuGpuRecoveryBlocked) { _availabilityReason = CpuGpuText; return; }
            await RefreshCurrentSourceAsync(token);
            var history = await _modes.CheckRecoveryHistoryAsync(token);
            token.ThrowIfCancellationRequested();
            if (loadReport && SelectedMode is { } selected) { await ReadReportAsync(selected, token); return; }
            if (history.Status != StorageStatus.Success) { _availabilityReason = _modes.HistoryBlockReason ?? "恢复记录未核实。"; return; }
            if (_sourceProblem is not null) { _availabilityReason = _sourceProblem; return; }
            if (SelectedMode is not OperatingMode mode) { _availabilityReason = "请先选择查看模式。"; return; }
            var result = await _hardware.GetCapabilitiesAsync(token);
            token.ThrowIfCancellationRequested();
            if (result.Status != ControlStatus.Success || result.Value is not { } capabilities || !string.IsNullOrWhiteSpace(result.Reason))
            { _availabilityReason = "测算尚不可用：CPU/GPU 调参、实际功耗采集或恢复监护还未完成验证。"; return; }
            if (_modes.CurrentStore?.Source is not { } source)
            { _availabilityReason = "测算尚不可用：缺少与当前硬件匹配的可信报告存储。"; return; }
            var conflict = RecommendationEligibility.SourceProblem(capabilities.Identity, source.Identity, capabilities.Versions, capabilities.Revision);
            if (conflict is not null) { await RejectConflictingSourceAsync(conflict, token); return; }
            if (!capabilities.ControlVerified || !capabilities.TelemetryVerified || !capabilities.RecoveryVerified
                || !capabilities.ModeMappingVerified || !capabilities.ConcurrencyVerified)
            { _availabilityReason = "测算尚不可用：CPU/GPU 调参、实际功耗采集或恢复监护还未完成验证。"; return; }
            var runner = await _runner.GetAvailabilityAsync(token);
            token.ThrowIfCancellationRequested();
            if (runner.Status == ControlStatus.Success && string.IsNullOrWhiteSpace(runner.Reason)
                && RecommendationEligibility.SourceProblem(source.Identity, source.Identity, runner.Value, source.Revision) is { } runnerConflict)
            { await RejectConflictingSourceAsync(runnerConflict, token); return; }
            var monitor = await _monitor.GetAvailabilityAsync(token);
            token.ThrowIfCancellationRequested();
            if (runner.Status != ControlStatus.Success || runner.Value != source.Versions || !string.IsNullOrWhiteSpace(runner.Reason)
                || monitor.Status != ControlStatus.Success || !string.IsNullOrWhiteSpace(monitor.Reason))
            { _availabilityReason = "测算尚不可用：测试负载或独立恢复监护未准备好。"; return; }
            var read = await _officialOffsets.ReadAsync(mode, token);
            token.ThrowIfCancellationRequested();
            var validation = OfficialOffsetGuard.Validate(read.Value, mode);
            if (read.Status != ControlStatus.Success || !string.IsNullOrWhiteSpace(read.Reason) || !validation.IsEligible)
            { _availabilityReason = "测算尚不可用：不能确认当前模式与本轮固定偏移。"; return; }
            var settings = await _modes.InitializeAsync(token);
            token.ThrowIfCancellationRequested();
            if (settings.Status != ControlStatus.Success)
            { _availabilityReason = $"设置未加载：{settings.Reason}"; return; }
            _readyOffset = read.Value; _actualMode = read.Value!.ActualMode; _capabilitiesVerified = true; _availabilityReason = "";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception e)
        {
            _availabilityReason = $"测算条件检查失败：{e.Message}";
            if (loadReport) _reportMessage = $"报告未加载：{e.Message}";
            App.DevLog?.Write("measurement.readiness_failed", new { exception = e.ToString() });
        }
        finally { _readinessCancellation = null; _loading = false; cancellation.Dispose(); Refresh(); }
    }

    private async Task RejectConflictingSourceAsync(string reason, CancellationToken token)
    {
        await UpdateSourceAsync(null, reason);
        await _modes.CheckRecoveryHistoryAsync(token);
    }

    public void BeginOffsetEdit()
    {
        if (CanEditOffset && SelectedMode is OperatingMode mode) _offsetEditor.Begin(mode);
    }

    public void UpdateOffsetDraft(string text)
    {
        if (CanEditOffset) _offsetEditor.Update(text);
    }

    public async Task CommitOffsetEditAsync()
    {
        if (!CanEditOffset) return;
        try
        {
            if (!await CheckHistoryBeforeWriteAsync(CancellationToken.None)) return;
            var commit = _offsetEditor.CommitAsync();
            if (!commit.IsCompleted) RefreshOffset();
            await commit;
        }
        catch (Exception e) { ReportError(e); }
        finally { RefreshOffset(); }
    }

    public void CancelOffsetEdit() => _offsetEditor.Cancel();

    public Task SwitchSelectedModeAsync()
    {
        if (_devModeSwitch is null || !_cpuGpuHistoryChecked || !CanSelectMode || _modes.HistoryBlockReason is not null || SelectedMode is not OperatingMode requested)
            return Task.CompletedTask;
        CancelOffsetEdit();
        _switchingMode = true;
        _readyOffset = null;
        _modeSwitchResult = null;
        _requestedSwitchMode = requested;
        _modeSwitchText = $"正在切换到{ModeCardPresentation.DescribeMode(requested)}，请等待读回结果。";
        App.DevLog?.Write("mode.switch_requested", new { requested = requested.ToString() });
        Refresh();
        _modeSwitchTask = SwitchModeCoreAsync(requested);
        return _modeSwitchTask;
    }

    private async Task SwitchModeCoreAsync(OperatingMode requested)
    {
        DevModeSwitchResult result;
        try
        {
            if (!await CheckHistoryBeforeWriteAsync(CancellationToken.None))
            {
                _switchingMode = false;
                _modeSwitchText = CpuGpuText;
                Refresh();
                return;
            }
            result = await _devModeSwitch!.SwitchAsync(requested);
        }
        catch { result = new(true, null, null, "unexpected_error"); }
        OnUi(() =>
        {
            _modeSwitchResult = result;
            _modeSwitchText = result.IsVerifiedFor(requested)
                ? $"已切换到{ModeCardPresentation.DescribeMode(requested)}，服务与固件风扇模式均已读回。"
                : result.Message;
            _switchingMode = false;
            App.DevLog?.Write("mode.switch_result", new
            {
                requested = requested.ToString(), result.Code, result.RequestSent,
                serviceMode = result.ServiceMode?.ToString(), firmwareMode = result.FirmwareMode?.ToString(),
                verified = result.IsVerifiedFor(requested)
            });
            Refresh();
        });
    }


    public Task RequestCpuShortLoadAsync()
    {
        if (!CanRunCpuShortLoad)
        {
            _cpuShortLoadText = _cpuShortLoadRunner is null
                ? "CPU 短测入口未配置。"
                : "当前有其他操作进行中，暂不能开始 CPU 短测。";
            Refresh();
            return Task.CompletedTask;
        }

        var cancellation = new CancellationTokenSource();
        _cpuShortLoadCancellation = cancellation;
        _cpuShortLoadRunning = true;
        _cpuShortLoadText = "正在运行 CPU 短测；达到温控条件、读取失败或请求停止时会结束。";
        Refresh();
        _cpuShortLoadTask = ExecuteCpuShortLoadAsync(cancellation);
        return _cpuShortLoadTask;
    }

    private async Task ExecuteCpuShortLoadAsync(CancellationTokenSource cancellation)
    {
        try
        {
            if (!await CheckHistoryBeforeWriteAsync(cancellation.Token)) return;
            var result = await _cpuShortLoadRunner!.RunAsync(cancellation.Token);
            OnUi(() =>
            {
                _cpuShortLoadText = DescribeCpuShortLoadResult(result);
                Refresh();
            });
        }
        catch (OperationCanceledException)
        {
            OnUi(() =>
            {
                _cpuShortLoadText = "CPU 短测已停止；已进入采集时会保留不完整证据。结果仅用于诊断。";
                Refresh();
            });
        }
        catch (Exception e)
        {
            OnUi(() =>
            {
                _cpuShortLoadText = $"CPU 短测未完成：{e.Message}。结果仅用于诊断。";
                Refresh();
            });
        }
        finally
        {
            OnUi(() =>
            {
                _cpuShortLoadRunning = false;
                _cpuShortLoadCancellation = null;
                Refresh();
            });
            cancellation.Dispose();
        }
    }

    public async Task StopCpuShortLoadAsync()
    {
        _cpuShortLoadCancellation?.Cancel();
        await _cpuShortLoadTask;
    }

    public Task RequestGamePl1Async(bool withBlender)
    {
        if (_gamePl1Cancellation is not null) return _gamePl1Task;
        if (!CanRunGamePl1) return Task.CompletedTask;

        var cancellation = new CancellationTokenSource();
        _gamePl1Cancellation = cancellation;
        _cpuGpuRecoveryText = null;
        var operation = withBlender ? "游戏档 75 W CPU 阶段" : "CPU 停止恢复验证";
        _actionText = GamePl1Text = $"正在运行{operation}。";
        _gamePl1Task = ExecuteGamePl1Async(withBlender, operation, cancellation);
        Refresh();
        return _gamePl1Task;
    }

    private async Task ExecuteGamePl1Async(bool withBlender, string operation, CancellationTokenSource cancellation)
    {
        // 先登记可等待的任务，再让诊断或界面回调有机会请求停止。
        await Task.Yield();
        try
        {
            if (!await CheckHistoryBeforeWriteAsync(cancellation.Token)) { GamePl1Text = CpuGpuText; return; }
            var result = await _gamePl1Run!(withBlender, cancellation.Token);
            var recovery = result.Recovery;
            var restored = recovery.Status == RecoveryStatus.Restored && string.IsNullOrWhiteSpace(recovery.Reason);
            var untouched = !result.WriteAttempted && recovery.Status == RecoveryStatus.NotAttempted;
            _gamePl1RecoveryBlocked = !restored && !untouched;
            _gamePl1RecoveryText = recovery.Status switch
            {
                _ when untouched => "本次未写入功耗设置，无需恢复",
                _ when restored => "原功耗设置恢复成功",
                RecoveryStatus.Failed or RecoveryStatus.Restored => "原功耗设置恢复未确认" +
                    (string.IsNullOrWhiteSpace(recovery.Reason) ? "" : $"。{recovery.Reason}"),
                _ => PresentationState.DescribeRecovery(recovery)
            };
            bool measurementComplete = result.Record?.Measurement is { Status: "capture_completed", Cancelled: false, Errors.Count: 0 };
            string status;
            if (result.WorkStarted)
                status = result.Cancelled ? (measurementComplete ? "已收到停止请求" : "已停止")
                    : restored && result.WriteAttempted && string.IsNullOrWhiteSpace(result.Error) ? "已完成" : "未完成";
            else if (result.WriteAttempted)
                status = "已尝试写入 PL1，" + (result.Cancelled ? "工作阶段开始前已取消" : "工作阶段未开始");
            else
                status = result.Cancelled ? "启动前已取消" : "未启动";
            GamePl1Text = $"{operation}{status}。{_gamePl1RecoveryText.TrimEnd('。')}。";
            if (!string.IsNullOrWhiteSpace(result.Error)) GamePl1Text += $" {result.Error.TrimEnd('。')}。";
            if (result.Record is { } record)
            {
                var setting = record.ControlVerified ? "EC 设置已确认" : "EC 设置未确认";
                GamePl1Text += $"\n长时功耗设置 {record.RequestedPowerLimitW.ToString("0.##",CultureInfo.InvariantCulture)} W：{setting}。设置值不代表持续实测功耗。";
                if (record.Measurement is { } measurement)
                {
                    GamePl1Text += measurementComplete ? "\n测量已完成，成绩已保留。" : "\n测量未完成；保留已有数据。";
                    if (measurement.ThermalPolicy is { } policy)
                    {
                        GamePl1Text += $"\n本次温度保护：首轮起温上限 {policy.MaximumStartingTemperatureCelsius}°C；达到 {policy.InstantStopTemperatureCelsius}°C 立即停止";
                        if (policy.SustainedTemperatureCelsius is int sustained && policy.SustainedDurationMilliseconds is int milliseconds)
                            GamePl1Text += $"；达到 {sustained}°C 连续 {(milliseconds/1000d).ToString("0.###",CultureInfo.InvariantCulture)} 秒停止";
                        GamePl1Text += "。";
                    }
                    else GamePl1Text += "\n本次温度保护：旧版/未记录。";
                    if (measurement.Rounds.Select(round=>round.ThermalStop).OfType<BlenderThermalStop>().LastOrDefault() is { } thermalStop)
                    {
                        string kind = thermalStop.Kind switch { "starting" => "起温超过门槛", "instant" => "即时温度触线", "sustained" => "持续高温触线", _ => thermalStop.Kind };
                        GamePl1Text += $"\n{kind}：{thermalStop.TemperatureCelsius}°C（阈值 {thermalStop.ThresholdCelsius}°C）";
                        if (thermalStop.ObservedDurationMilliseconds is double duration)
                            GamePl1Text += $"，已观测持续 {(duration/1000d).ToString("0.###",CultureInfo.InvariantCulture)} 秒";
                        GamePl1Text += "。";
                    }
                    double[] powers = measurement.Rounds.Select(round=>round.AveragePackagePowerW).OfType<double>().ToArray();
                    int[] temperatures = measurement.Rounds.Select(round=>round.MaximumTemperatureC).OfType<int>().ToArray();
                    var powerText = powers.Length == 0 ? "未记录" : powers.Min() == powers.Max()
                        ? powers[0].ToString("0.##",CultureInfo.InvariantCulture) + " W"
                        : powers.Min().ToString("0.##",CultureInfo.InvariantCulture) + "–" + powers.Max().ToString("0.##",CultureInfo.InvariantCulture) + " W";
                    GamePl1Text += $" 各轮套级平均功耗 {powerText}（含装载和场景切换）；最高温度 {(temperatures.Length == 0 ? "未记录" : temperatures.Max() + "°C")}。";
                    if (measurementComplete && measurement.MeanSamplesPerMinute is { } score)
                        GamePl1Text += $" 三轮总分均值 {score.ToString("0.###",CultureInfo.InvariantCulture)} 样本/分。";
                    if (!measurementComplete && measurement.Errors.FirstOrDefault() is { } error)
                        GamePl1Text += $" 停止或失败原因：{error.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()}";
                }
                GamePl1Text += $"\n运行编号：{record.RunId:D}\n记录：{record.ResultPath}";
            }
        }
        catch (Exception e)
        {
            _gamePl1RecoveryBlocked = true;
            _gamePl1RecoveryText = "未收到诊断恢复记录，原功耗设置尚未确认。";
            GamePl1Text = $"{operation}未返回恢复结果。{e.Message}";
        }
        finally
        {
            if (_gamePl1RecoveryBlocked)
            {
                GamePl1Text += " 请人工核对游戏档原功耗设置，后续写入已锁定。";
                _modes.Block(GamePl1Text);
            }
            _actionText = GamePl1Text;
            _gamePl1Cancellation = null;
            cancellation.Dispose();
            Refresh();
        }
    }

    private Task StopGamePl1Async()
    {
        var task = _gamePl1Task;
        if (_gamePl1Cancellation is { IsCancellationRequested: false } cancellation)
        {
            _actionText = GamePl1Text = "正在等待 CPU 诊断停止并核对原功耗设置的恢复结果。";
            cancellation.Cancel();
            Refresh();
        }
        return task;
    }

    private static string DescribeCpuShortLoadResult(CpuShortLoadResult result)
    {
        var details = new List<string>
        {
            result.Completed ? "CPU 短测完成" : result.Cancelled ? "CPU 短测已取消" : "CPU 短测未完成"
        };
        if (result.MaximumTemperatureC is int temperature) details.Add($"最高温度 {temperature} °C");
        if (result.HashesPerSecond is double score && double.IsFinite(score))
            details.Add($"校验摘要速度 {score.ToString("0.##", CultureInfo.InvariantCulture)} 次/秒");
        if (result.CpuPackagePowerW is double power && double.IsFinite(power))
            details.Add($"CPU 封装平均功耗 {power.ToString("0.##", CultureInfo.InvariantCulture)} W");
        if (result.Errors.Count > 0) details.Add(string.Join("；", result.Errors));
        details.Add("结果仅用于诊断，不构成正式推荐");
        details.Add($"原始证据：{result.EvidencePath}");
        return string.Join("；", details) + "。";
    }

    public Task RequestStartAsync()
    {
        if (_starting) return _measurementTask;
        if (!CanStart || SelectedMode is not OperatingMode mode || ParsedPlan.Plan is not { } plan || _readyOffset?.Evidence is not { } evidence)
        { _actionText = $"未启动：{DisabledReason}"; Refresh(); return Task.CompletedTask; }
        var request = new ScanRequest(Guid.NewGuid(), mode, plan.CpuPowerLimitsW, plan.GpuLockedClocksMHz, evidence.CoreOffsetMHz, evidence);
        _starting = true; _actionRecovery = null; _gamePl1RecoveryText = null; _cpuGpuRecoveryText = null; _reports.Remove(mode); _livePoints.Clear();
        _progress = new(request.RunId, mode, RunPhase.Checking, 0); _sessionRuns.Add(request.RunId);
        _runCancellation = new(); _actionText = "正在核对状态并开始测算；新推荐不会自动启用。"; Refresh();
        App.DevLog?.Write("measurement.start_requested", new { request.RunId, mode = request.Mode.ToString() });
        _measurementTask = ExecuteRunAsync(request, _runCancellation);
        return _measurementTask;
    }
    private async Task ExecuteRunAsync(ScanRequest request, CancellationTokenSource cancellation)
    {
        try
        {
            if (!await CheckHistoryBeforeWriteAsync(cancellation.Token)) return;
            var report = await Task.Run(() => _runs.StartAsync(request, cancellation.Token));
            OnUi(() =>
            {
                _reports[request.Mode] = report; _actionRecovery = report.Recovery; _reportId = report.Request.RunId.ToString();
                _actionText = report.Status == RunStatus.Completed ? "测算完成；已结束恢复流程，新推荐尚未启用。"
                    : $"{DescribeRunStatus(report.Status)}：{report.StatusReason ?? report.Recovery.Reason}";
                _reportMessage = "本轮结果已返回；报告保存失败会在状态中明确显示。";
                App.DevLog?.Write("measurement.finished", new { request.RunId, status = report.Status.ToString(), recovery = report.Recovery.Status.ToString(), report.StatusReason });
            });
        }
        catch (Exception e) { ReportError(e); }
        finally
        {
            OnUi(() => { _starting = false; _readyOffset = null; _runCancellation = null; Refresh(); });
            cancellation.Dispose();
        }
    }
    public async Task StopRunAsync()
    {
        try
        {
            if (_cpuGpuCancellation is not null)
            {
                await StopCpuGpuAsync();
                return;
            }
            if (_gamePl1Cancellation is not null || _gamePl1RecoveryBlocked)
            {
                await StopGamePl1Async();
                return;
            }
            _runCancellation?.Cancel();
            await _runs.StopAsync(); await _measurementTask;
            OnUi(() => { _actionText = "停止请求已处理；恢复结果见下方状态。"; Refresh(); });
        }
        catch (Exception e) { ReportError(e); }
    }
    public async Task ApplyAsync()
    {
        if (!CanApply || SelectedMode is not OperatingMode mode || DisplayReport is not { } report)
        { OnUi(() => { _actionText = $"未应用：{DisabledReason}"; Refresh(); }); return; }
        _recommendationOperations++; _gamePl1RecoveryText = null; Refresh();
        try
        {
            if (!await CheckHistoryBeforeWriteAsync(CancellationToken.None)) return;
            var result = await _modes.EnableForModeAsync(mode, report, CancellationToken.None);
            OnUi(() => { _actionText = PresentationState.DescribeControl(result, false); Refresh(); });
        }
        catch (Exception e) { ReportError(e); }
        finally { _recommendationOperations--; Refresh(); }
    }
    public async Task DisableAsync()
    {
        if (!CanDisable || SelectedMode is not OperatingMode mode)
        { OnUi(() => { _actionText = "未撤销：当前没有可核对的可信启用意图；不会猜测关闭或恢复。"; Refresh(); }); return; }
        _recommendationOperations++; _gamePl1RecoveryText = null; Refresh();
        try
        {
            if (!await CheckHistoryBeforeWriteAsync(CancellationToken.None)) return;
            var result = await _modes.DisableForModeAsync(mode, CancellationToken.None);
            OnUi(() => { _actionRecovery = result.Recovery; _actionText = PresentationState.DescribeControl(result, true); Refresh(); });
        }
        catch (Exception e) { ReportError(e); }
        finally { _recommendationOperations--; Refresh(); }
    }
    private async Task ReadReportAsync(OperatingMode mode, CancellationToken token)
    {
        _reports.Remove(mode);
        var store = _modes.CurrentStore;
        if (store?.Source is not { } source)
        { _reportMessage = _sourceProblem ?? "无法核实当前设备和版本，未读取报告。"; return; }
        if (!Guid.TryParse(ReportId, out var id) || id == Guid.Empty)
        { _reportMessage = "请输入非空报告 RunId（Guid），不接受文件路径。"; return; }
        var result = await store.LoadReportAsync(id, token);
        token.ThrowIfCancellationRequested();
        if (result.Status != StorageStatus.Success || result.Value is null || !string.IsNullOrWhiteSpace(result.Reason))
            _reportMessage = $"报告未加载：{result.Status} {result.Reason}";
        else if (result.Value.Request.RunId != id)
            _reportMessage = "报告编号与请求不一致，未展示。";
        else if (result.Value.Request.Mode != mode)
            _reportMessage = "报告模式与所选查看模式不一致，未展示。";
        else if (RecommendationEligibility.SourceProblem(result.Value.Identity, source.Identity, source.Versions, source.Revision) is { } mismatch)
            _reportMessage = $"报告未加载：{mismatch}";
        else
        {
            var eligibility = RecommendationEligibility.Validate(result.Value, mode, source.Identity, source.Versions, source.Revision);
            _reports[mode] = result.Value;
            _reportMessage = eligibility.IsEligible ? "历史报告与当前设备和版本匹配；本次未应用推荐。"
                : $"仅展示来源已核对的历史报告；推荐不可用：{eligibility.Reason}";
        }
    }

    public string OffsetExitNotice => string.Join(Environment.NewLine, Enum.GetValues<OperatingMode>()
        .Select(_offsets.GetView)
        .Where(view => view.Phase == OffsetSyncPhase.PendingVerification)
        .Select(view => $"{ModeCardPresentation.DescribeMode(view.Mode)}：{OffsetEditorPresentation.DescribeStatus(view)}"));

    public async Task<bool> StopForExitAsync(Func<string, Task<bool>>? confirmUnverifiedRecovery = null)
    {
        _exiting = true;
        _cpuRecoveryReviewCancellation?.Cancel();
        _readinessCancellation?.Cancel();
        _runCancellation?.Cancel();
        _cpuShortLoadCancellation?.Cancel();
        CancelOffsetEdit();
        Refresh();
        try
        {
            await _cpuRecoveryReviewTask;
            await StopCpuGpuAsync();
            await _cpuGpuReadTask;
            await StopGamePl1Async();
            await _readinessTask;
            if (!_modeSwitchTask.IsCompleted)
            {
                _actionText = "正在等待本次切档返回，再完成退出。";
                Refresh();
                await _modeSwitchTask;
            }
            await _offsets.StopAsync();
            // Freeze automatic reapplication while the run controller finishes its cleanup.
            await _modes.StopAsync();
            await _runs.StopAsync(); await _measurementTask;
            await _cpuShortLoadTask;
            var exitBlockReason = _cpuGpuRecoveryBlocked ? CpuGpuText : _gamePl1RecoveryBlocked ? GamePl1Text : _modes.ExitBlockReason;
            if (exitBlockReason is not null || _runs.Phase == RunPhase.RecoveryBlocked)
            {
                var reason = exitBlockReason ?? _modes.BlockReason ?? "原功耗设置的恢复结果尚未确认。";
                _actionText = $"需人工核对恢复：{reason}";
                Refresh();
                if (confirmUnverifiedRecovery is null || !await confirmUnverifiedRecovery(reason))
                { _exiting = false; Refresh(); return false; }
                App.DevLog?.Write("exit.unconfirmed_recovery_acknowledged", new { reason });
            }
            await _officialOffsets.DisposeAsync();
            _runs.ProgressChanged -= OnRunProgress;
            _offsets.StateChanged -= OnOffsetStateChanged;
            _modes.ModeObserved -= OnModeObserved;
            return true;
        }
        catch (Exception e) { _exiting = false; ReportError(e); return false; }
    }
    public void ShowLifetimeMessage(string message) => OnUi(() => { _actionText = message; Refresh(); });
    private void ReportError(Exception e)
    {
        App.DevLog?.Write("operation.failed", new { exception = e.ToString() });
        OnUi(() => { _actionText = $"操作失败：{e.Message}"; Refresh(); });
    }
    private void OnRunProgress(RunProgress progress) => OnUi(() =>
    {
        if (!_starting || _progress?.RunId != progress.RunId) return;
        _progress = progress;
        App.DevLog?.Write("measurement.progress", new { progress.RunId, phase = progress.Phase.ToString(), progress.CompletedMeasurements });
        if (progress.Measurement is { } point) _livePoints.Add((progress.Phase, point));
        Refresh();
    });
    private void OnModeObserved(OperatingMode? mode) => OnUi(() => { _actualMode = mode; Refresh(); });
    private void OnOffsetStateChanged() => OnUi(() => { _readyOffset = null; Refresh(); }, defer: true);
    private void RefreshOffset()
    {
        Changed(nameof(IsOffsetEditing));
        Changed(nameof(OffsetDraft));
        Changed(nameof(OfficialOffsetText));
        Changed(nameof(OffsetStatusText));
        Changed(nameof(CanEditOffset));
        Changed(nameof(OfficeCardSummary));
        Changed(nameof(GamingCardSummary));
        Changed(nameof(TurboCardSummary));
    }
    private void OnUi(Action action, bool defer = false)
    {
        if (!defer && _dispatcher.HasThreadAccess) action();
        else if (!_dispatcher.TryEnqueue(() => action()))
        {
            App.DevLog?.Write("vm.dispatcher_rejected");
            _modes.Block("UI DispatcherQueue 不再接受更新；停止自动应用。");
        }
    }
    private void Changed(string property) => PropertyChanged?.Invoke(this, new(property));
    private void Refresh()
    {
        App.DevLog?.Write("vm.refresh", new { state = DiagnosticState });
        PropertyChanged?.Invoke(this, new(""));
    }
}

public sealed class MeasurementRow(string stage, MeasurementPoint point)
{
    private static string Number(double? value) => value is double n && double.IsFinite(n) ? n.ToString("0.##", CultureInfo.InvariantCulture) : "未知/无效";
    public string Scope => $"{stage} / {point.BenchmarkKind}";
    public string Target => point.BenchmarkKind == BenchmarkKind.Cpu ? $"限制 {Number(point.Setpoint)} W" : $"目标锁频 {Number(point.Setpoint)} MHz";
    public string Actual => $"实测 {Number(point.ActualAveragePowerW)} W / {Number(point.ActualAverageClockMHz)} MHz";
    public string Score => $"得分 {Number(point.Score)}";
    public string Detail => $"温度 {Number(point.MaxTemperatureC)} °C；偏移 {point.CoreOffsetMHz} MHz；错误 {point.ErrorCount}；{point.Validity}；原因 {point.InvalidReason ?? "无记录"}；负载 {point.WorkloadVersion ?? "未知"}";
}

