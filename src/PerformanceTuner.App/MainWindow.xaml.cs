using System.ComponentModel;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using PerformanceTuner.Core;
using PerformanceTuner.CpuControl.Windows;
using Windows.System;

namespace PerformanceTuner.App;

public sealed partial class MainWindow : Window
{
    private readonly MainViewModel _model;
    private readonly TrayLifetime _tray;
    private bool _allowClose, _dialogOpen, _exitInProgress;
    private bool _offsetInputFocused;
    private RunReport? _displayedReport;
    private bool _showingLiveChart;
    public MainWindow()
    {
        InitializeComponent();
        var temperatureDirectory = Path.Combine(AppContext.BaseDirectory, "cpu-temperature");
        var evidenceDirectory = Path.Combine(AppContext.BaseDirectory, "cpu-calibration");
        var hardware = new UnavailableHardwareSession();
        var runner = new UnavailableBenchmarkRunner();
        _model = new(DispatcherQueue, hardware, runner,
            new UnavailableRecoveryMonitor(), null, new UnavailableOfficialOffsetSession(),
            new CpuShortLoadRunner(temperatureDirectory, evidenceDirectory), gamePl1Run: GamePl1AppStage.RunAsync,
            readCurrentSource: token => CurrentSourceReader.ReadAsync(WindowsDeviceModels.Read, hardware, runner, GamePl1AppStage.CpuStageWorkloadId, token),
            cpuGpuRunner: new CpuGpuMeasurementRunner(CpuGpuStageHost.RunGcuCpuAsync, CpuGpuStageHost.RunGpuAsync,
                reviewCpu: CpuRecoveryReviewHost.ReviewAsync));
        if (App.DevDiagnosticsEnabled)
        {
            Title = _model.DevModeSwitchEnabled ? "性能测算 · Dev 档位联调" : Title + " · Dev";
            DevDiagnosticsPanel.Visibility = Visibility.Visible;
            if (App.DevLog is { } log) log.Failed += DevLogFailed;
            ContentRoot.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(DiagnosticPointerPressed), true);
            ContentRoot.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(DiagnosticKeyDown), true);
            UpdateDevLogStatus();
        }
        ContentRoot.DataContext = _model;
        _model.PropertyChanged += ModelChanged;
        _tray = new(() => Queue(ShowWindow), () => Queue(async () => await ExitAsync()),
            reason => Queue(() => { ShowWindow(); _model.ShowLifetimeMessage(reason); }));
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1200, 900));
        AppWindow.Closing += WindowClosing;
        Closed += (_, _) =>
        {
            App.DevLog?.Write("window.closed");
            if (App.DevLog is { } log) log.Failed -= DevLogFailed;
            _model.PropertyChanged -= ModelChanged;
            _tray.Dispose();
        };
        SynchronizeModeCards();
        UpdateCharts();
        ContentRoot.Loaded += ContentRoot_Loaded;
    }
    private async void ContentRoot_Loaded(object sender, RoutedEventArgs e)
    {
        ContentRoot.Loaded -= ContentRoot_Loaded;
        LogUiState("window.loaded");
        await _model.InitializeAsync();
        LogUiState("window.initialized");
    }
    private void ModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        App.DevLog?.Write("ui.model_changed", new { property = e.PropertyName });
        if (e.PropertyName == nameof(MainViewModel.IsOffsetEditing))
        {
            Queue(() =>
            {
                if (_offsetInputFocused && !_model.IsOffsetEditing) MoveFocusFromOffsetInput();
            });
            return;
        }
        if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != nameof(MainViewModel.DisplayReport)) return;
        Queue(() =>
        {
            if (string.IsNullOrEmpty(e.PropertyName)) SynchronizeModeCards();
            if (_model.IsLiveChart || _showingLiveChart != _model.IsLiveChart || !ReferenceEquals(_displayedReport, _model.DisplayReport)) UpdateCharts();
        });
    }
    private void UpdateCharts()
    {
        _displayedReport = _model.DisplayReport;
        _showingLiveChart = _model.IsLiveChart;
        if (_model.LiveRunId is Guid runId && _model.SelectedMode is OperatingMode mode)
        {
            var points = _model.LiveScanPoints;
            CpuChart.SetLiveMeasurements(runId, mode, BenchmarkKind.Cpu, points);
            GpuChart.SetLiveMeasurements(runId, mode, BenchmarkKind.Gpu, points);
        }
        else
        {
            CpuChart.SetReport(_displayedReport, BenchmarkKind.Cpu, _model.IsSessionReport);
            GpuChart.SetReport(_displayedReport, BenchmarkKind.Gpu, _model.IsSessionReport);
        }
    }
    private void ChartGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var narrow = e.NewSize.Width < 720;
        Grid.SetColumn(GpuChart, narrow ? 0 : 1); Grid.SetRow(GpuChart, narrow ? 1 : 0);
        ChartGrid.ColumnDefinitions[1].Width = narrow ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
    }
    private async void ModeCard_Click(object sender, RoutedEventArgs e)
    {
        if (_model is null) return;
        App.DevLog?.Write("mode.card_click", new
        {
            senderType = sender.GetType().FullName, card = (sender as FrameworkElement)?.Name,
            tag = (sender as ToggleButton)?.Tag as string, tagType = (sender as ToggleButton)?.Tag?.GetType().FullName
        });
        if (sender is ToggleButton card && int.TryParse(card.Tag as string, out var index) && index is >= 0 and <= 2)
        {
            if (!_model.CanSelectMode) { SynchronizeModeCards(); return; }
            // 先取消草案再移焦，避免切档触发旧草案提交。
            if (_model.DevModeSwitchEnabled) _model.CancelOffsetEdit();
            _model.SelectedModeIndex = index;
            SynchronizeModeCards();
            if (_model.SelectedModeIndex == index && card.FocusState == FocusState.Unfocused)
                card.Focus(FocusState.Pointer);
            await _model.SwitchSelectedModeAsync();
            LogUiState("mode.click_completed");
        }
        else App.DevLog?.Write("mode.card_tag_rejected");
    }
    private void SynchronizeModeCards()
    {
        SynchronizeModeCard(OfficeCard, OfficeSelectionText, nameof(MainViewModel.IsOfficeSelected), _model.IsOfficeSelected);
        SynchronizeModeCard(GamingCard, GamingSelectionText, nameof(MainViewModel.IsGamingSelected), _model.IsGamingSelected);
        SynchronizeModeCard(TurboCard, TurboSelectionText, nameof(MainViewModel.IsTurboSelected), _model.IsTurboSelected);
        LogUiState("ui.synchronized");
        if (App.DevLog is not null && !DispatcherQueue.TryEnqueue(() => LogUiState("ui.synchronized_deferred")))
            App.DevLog.Write("ui.snapshot_enqueue_rejected");
    }
    private void SynchronizeModeCard(ToggleButton card, TextBlock status, string property, bool selected)
    {
        // 重建同一 OneWay 绑定，避免控件自行切换的本地值遮蔽模型的唯一选中状态。
        card.SetBinding(ToggleButton.IsCheckedProperty, new Binding
        {
            Source = _model, Path = new PropertyPath(property), Mode = BindingMode.OneWay
        });
        status.Text = _model.DevModeSwitchEnabled
            ? selected ? "查看中 · 可再次点击切档" : "点击切换档位"
            : selected ? "查看中" : "仅查看";
        AutomationProperties.SetHelpText(card, _model.DevModeSwitchEnabled
            ? "点击后切换官方档位；选中状态仅表示正在查看，实际结果见下方读回信息。"
            : status.Text + "，不切换硬件");
    }
    private void ModeCardGrid_SizeChanged(object sender, SizeChangedEventArgs e) =>
        ArrangeThreeColumns(ModeCardGrid, e.NewSize.Width, OfficeCard, GamingCard, TurboCard);
    private void ParametersGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (ParametersGrid is null || CpuDraftLabel is null || GpuDraftLabel is null || OffsetDraftLabel is null ||
            CpuDraftInput is null || GpuDraftInput is null || OffsetDraftInput is null) return;
        var rowCount = ParameterGridLayout.GetCell(e.NewSize.Width, 2).InputRow + 1;
        while (ParametersGrid.RowDefinitions.Count < rowCount)
            ParametersGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        while (ParametersGrid.RowDefinitions.Count > rowCount)
            ParametersGrid.RowDefinitions.RemoveAt(ParametersGrid.RowDefinitions.Count - 1);
        var labels = new[] { CpuDraftLabel, GpuDraftLabel, OffsetDraftLabel };
        var inputs = new[] { CpuDraftInput, GpuDraftInput, OffsetDraftInput };
        for (var i = 0; i < inputs.Length; i++)
        {
            var cell = ParameterGridLayout.GetCell(e.NewSize.Width, i);
            Grid.SetColumn(labels[i], cell.Column); Grid.SetRow(labels[i], cell.HeaderRow);
            Grid.SetColumn(inputs[i], cell.Column); Grid.SetRow(inputs[i], cell.InputRow);
            ParametersGrid.ColumnDefinitions[i].Width = rowCount == 6 && i > 0 ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        }
    }
    private static void ArrangeThreeColumns(Grid grid, double width, FrameworkElement? first, FrameworkElement? second, FrameworkElement? third)
    {
        if (grid is null || first is null || second is null || third is null) return;
        var narrow = width < 600;
        var elements = new[] { first, second, third };
        for (var i = 0; i < elements.Length; i++)
        {
            Grid.SetColumn(elements[i], narrow ? 0 : i);
            Grid.SetRow(elements[i], narrow ? i : 0);
            grid.ColumnDefinitions[i].Width = narrow && i > 0 ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        }
    }
    private void OffsetDraftInput_GotFocus(object sender, RoutedEventArgs e)
    {
        if (_offsetInputFocused || OffsetDraftInput.FocusState == FocusState.Unfocused) return;
        _offsetInputFocused = true;
        _model.BeginOffsetEdit();
    }
    private void OffsetDraftInput_BeforeTextChanging(TextBox sender, TextBoxBeforeTextChangingEventArgs e)
    {
        // 在 BeforeTextChanging 同步收草案，不等 TextChanged；OneWay 回填与 VM 草案相同，不算用户输入。
        if (_model is null || e.NewText == _model.OffsetDraft) return;
        if (sender.FocusState == FocusState.Unfocused || !_model.IsOffsetEditing || !_model.CanEditOffset)
        {
            e.Cancel = true;
            return;
        }
        _model.UpdateOffsetDraft(e.NewText);
    }
    private async void OffsetDraftInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        await _model.CommitOffsetEditAsync();
    }
    private void OffsetDraftInput_LosingFocus(object sender, LosingFocusEventArgs e)
    {
        if (e.Direction is FocusNavigationDirection.Next or FocusNavigationDirection.Previous) return;
        var target = e.NewFocusedElement;
        if (target == BackgroundButton || target == ExitButton
            || target == OfficeCard && !_model.IsOfficeSelected
            || target == GamingCard && !_model.IsGamingSelected
            || target == TurboCard && !_model.IsTurboSelected)
            _model.CancelOffsetEdit();
    }
    private async void OffsetDraftInput_LostFocus(object sender, RoutedEventArgs e)
    {
        if (OffsetDraftInput.FocusState != FocusState.Unfocused) return;
        _offsetInputFocused = false;
        if (_model.IsOffsetEditing) await _model.CommitOffsetEditAsync();
    }
    private void MoveFocusFromOffsetInput()
    {
        if (OffsetDraftInput.FocusState != FocusState.Unfocused)
            FocusManager.TryMoveFocus(FocusNavigationDirection.Next, new FindNextElementOptions { SearchRoot = ContentRoot });
    }
    private void CancelOffsetAndLeaveInput()
    {
        _model.CancelOffsetEdit();
        MoveFocusFromOffsetInput();
    }
    private async void Start_Click(object sender, RoutedEventArgs e) => await _model.RequestStartAsync();
    private async void CpuShortLoad_Click(object sender, RoutedEventArgs e)
    {
        if (_dialogOpen || _exitInProgress) return;
        _dialogOpen = true;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = ContentRoot.XamlRoot,
                Title = "启动 CPU 短测？",
                Content = new TextBlock
                {
                    Text = "这会在当前档位产生约 1.25 秒 CPU 负载。需接交流电；启动温度高于 80°C 会拒绝，读数达到 85°C 会停止。不会修改 CPU/GPU 参数，也不会产生正式推荐。CPU 密集型后台任务会影响结果，包括 Codex 当前正在执行的任务。当前仅支持已验证的 Intel Core i5-11400H 单封装环境，需管理员权限并已安装 PawnIO。",
                    TextWrapping = TextWrapping.Wrap
                },
                PrimaryButtonText = "开始 CPU 短测",
                CloseButtonText = "取消",
                DefaultButton = ContentDialogButton.Close
            };
            var result = await dialog.ShowAsync();
            _dialogOpen = false;
            if (result == ContentDialogResult.Primary)
                await _model.RequestCpuShortLoadAsync();
        }
        catch (Exception error) { _model.ShowLifetimeMessage("无法启动 CPU 短测：" + error.Message); }
        finally { _dialogOpen = false; }
    }
    private async void StopCpuShortLoad_Click(object sender, RoutedEventArgs e) => await _model.StopCpuShortLoadAsync();
    private async void VerifyCpuStopRecovery_Click(object sender, RoutedEventArgs e) => await _model.RequestGamePl1Async(withBlender: false);
    private async void GamePl1Blender_Click(object sender, RoutedEventArgs e) => await _model.RequestGamePl1Async(withBlender: true);
    private async void CpuGpu_Click(object sender, RoutedEventArgs e) => await _model.RequestCpuGpuAsync();
    private async void LoadCpuGpu_Click(object sender, RoutedEventArgs e) => await _model.LoadCpuGpuAsync();
    private async void ReviewCpuRecovery_Click(object sender, RoutedEventArgs e) => await _model.ReviewCpuRecoveryAsync();
    private async void CheckReadiness_Click(object sender, RoutedEventArgs e) => await _model.RefreshReadinessAsync();
    private async void Stop_Click(object sender, RoutedEventArgs e) => await _model.StopRunAsync();
    private async void Apply_Click(object sender, RoutedEventArgs e) => await _model.ApplyAsync();
    private async void Disable_Click(object sender, RoutedEventArgs e) => await _model.DisableAsync();
    private async void LoadReport_Click(object sender, RoutedEventArgs e) => await _model.LoadReportAsync();
    private void Background_Click(object sender, RoutedEventArgs e) => GoBackground();
    private async void Exit_Click(object sender, RoutedEventArgs e) => await ExitAsync();
    private void WindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_allowClose) return;
        args.Cancel = true;
        if (!_dialogOpen && !_exitInProgress) Queue(async () => await AskCloseAsync());
    }
    private async Task AskCloseAsync()
    {
        if (_dialogOpen || _exitInProgress) return;
        _dialogOpen = true;
        try
        {
            CancelOffsetAndLeaveInput();
            ShowWindow();
            var dialog = new ContentDialog
            {
                XamlRoot = ContentRoot.XamlRoot,
                Title = "关闭窗口后的运行方式",
                Content = "后台运行会将窗口收起到通知区。完全退出会先停止当前任务，等待清理并核对恢复结果。",
                PrimaryButtonText = "后台运行", SecondaryButtonText = "完全退出", CloseButtonText = "取消",
                DefaultButton = ContentDialogButton.Close
            };
            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary) GoBackground();
            else if (result == ContentDialogResult.Secondary) await ExitAsync();
        }
        catch (Exception e) { ShowWindow(); _model.ShowLifetimeMessage("无法完成关闭选择，保留主窗口：" + e.Message); }
        finally { _dialogOpen = false; }
    }
    private void GoBackground()
    {
        if (_exitInProgress) return;
        try
        {
            CancelOffsetAndLeaveInput();
            if (!_tray.TryAddIcon(out var reason)) { ShowWindow(); _model.ShowLifetimeMessage(reason); return; }
            _model.ShowLifetimeMessage("已转后台；点击通知区图标可恢复窗口，右键可完全退出。不会自动发起新的切档请求。" );
            AppWindow.Hide();
        }
        catch (Exception e) { ShowWindow(); _model.ShowLifetimeMessage("后台操作失败，保留主窗口：" + e.Message); }
    }
    private void ShowWindow() { AppWindow.Show(); Activate(); }
    private async Task ExitAsync()
    {
        if (_exitInProgress) return;
        _exitInProgress = true;
        try
        {
            CancelOffsetAndLeaveInput();
            if (!await _model.StopForExitAsync(async reason =>
            {
                ShowWindow();
                var dialog = new ContentDialog
                {
                    XamlRoot = ContentRoot.XamlRoot,
                    Title = "恢复结果尚未确认",
                    Content = new TextBlock
                    {
                        Text = "当前任务已停止，但部分设置的恢复结果尚未确认。退出后不会继续尝试恢复，请在官方控制台核对设置。"
                            + Environment.NewLine + Environment.NewLine + reason,
                        TextWrapping = TextWrapping.Wrap
                    },
                    PrimaryButtonText = "仍然退出", CloseButtonText = "留在窗口",
                    DefaultButton = ContentDialogButton.Close
                };
                return await dialog.ShowAsync() == ContentDialogResult.Primary;
            })) { ShowWindow(); return; }
            var offsetNotice = _model.OffsetExitNotice;
            if (offsetNotice.Length > 0)
            {
                ShowWindow();
                var dialog = new ContentDialog
                {
                    XamlRoot = ContentRoot.XamlRoot,
                    Title = "核心偏移结果未确认",
                    Content = new TextBlock { Text = offsetNotice, TextWrapping = TextWrapping.Wrap },
                    PrimaryButtonText = "退出（结果未确认）", CloseButtonText = "留在窗口",
                    DefaultButton = ContentDialogButton.Close
                };
                if (await dialog.ShowAsync() != ContentDialogResult.Primary)
                {
                    _model.ShowLifetimeMessage($"已留在窗口；偏移同步和自动应用已停止，不会重试或撤销偏移操作。{Environment.NewLine}{offsetNotice}");
                    return;
                }
            }
            _tray.Dispose(); _allowClose = true; Close(); Application.Current.Exit();
        }
        catch (Exception e) { _allowClose = false; ShowWindow(); _model.ShowLifetimeMessage("退出失败，保留窗口：" + e.Message); }
        finally { _exitInProgress = false; }
    }
    private void DiagnosticPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(ContentRoot);
        App.DevLog?.Write("input.pointer_pressed", new
        {
            sourceType = e.OriginalSource?.GetType().FullName, sourceName = (e.OriginalSource as FrameworkElement)?.Name,
            handled = e.Handled, x = point.Position.X, y = point.Position.Y, state = _model.DiagnosticState
        });
        UpdateDevLogStatus();
    }
    private void DiagnosticKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key is VirtualKey.Tab or VirtualKey.Enter or VirtualKey.Space or VirtualKey.Left or VirtualKey.Right or VirtualKey.Up or VirtualKey.Down)
            App.DevLog?.Write("input.navigation_key", new
            {
                key = e.Key.ToString(), sourceType = e.OriginalSource?.GetType().FullName,
                sourceName = (e.OriginalSource as FrameworkElement)?.Name, handled = e.Handled
            });
    }
    private void GenerateDevLog_Click(object sender, RoutedEventArgs e)
    {
        LogUiState("diagnostics.snapshot");
        UpdateDevLogStatus();
    }
    private void LogUiState(string eventName)
    {
        if (App.DevLog is not { } log) return;
        log.Write(eventName, new
        {
            state = _model.DiagnosticState, boundTitle = SelectedModeTitle.Text,
            office = new { isChecked = OfficeCard.IsChecked, enabled = OfficeCard.IsEnabled, label = OfficeSelectionText.Text },
            gaming = new { isChecked = GamingCard.IsChecked, enabled = GamingCard.IsEnabled, label = GamingSelectionText.Text },
            turbo = new { isChecked = TurboCard.IsChecked, enabled = TurboCard.IsEnabled, label = TurboSelectionText.Text }
        });
        UpdateDevLogStatus();
    }
    private void DevLogFailed() => Queue(UpdateDevLogStatus);
    private void UpdateDevLogStatus()
    {
        if (!App.DevDiagnosticsEnabled) return;
        var error = App.DevLog?.Error ?? App.DevLogStartupError;
        DevLogStatus.Text = error is not null ? "日志保存失败：" + error
            : "日志实时保存于：" + App.DevLog?.FilePath + Environment.NewLine + "复现后可直接发送此 .log 文件；生成按钮会追加当前界面状态。";
    }
    private void Queue(Action action)
    {
        if (DispatcherQueue.HasThreadAccess) action();
        else DispatcherQueue.TryEnqueue(() => action());
    }
}

