using System.Globalization;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using PerformanceTuner.Core;
using Windows.Foundation;

namespace PerformanceTuner.App;

public sealed partial class PerformanceChart : UserControl
{
    private RunReport? _report;
    private BenchmarkKind _kind;
    private Guid? _liveRunId;
    private OperatingMode? _liveMode;
    private IReadOnlyList<MeasurementPoint> _livePoints = Array.Empty<MeasurementPoint>();
    private string _scopeLabel = "历史";
    public PerformanceChart() => InitializeComponent();
    public void SetReport(RunReport? report, BenchmarkKind kind, bool isSessionReport = false)
    {
        _report = report; _kind = kind; _liveRunId = null; _liveMode = null; _livePoints = Array.Empty<MeasurementPoint>();
        _scopeLabel = isSessionReport ? "本次会话" : "历史";
        Heading.Text = $"{kind.ToString().ToUpperInvariant()} {_scopeLabel}扫描"; Draw();
    }
    public void SetLiveMeasurements(Guid runId, OperatingMode mode, BenchmarkKind kind, IReadOnlyList<MeasurementPoint> points)
    {
        _report = null; _kind = kind; _liveRunId = runId; _liveMode = mode; _livePoints = points;
        _scopeLabel = "本轮"; Heading.Text = $"{kind.ToString().ToUpperInvariant()} 本轮扫描"; Draw();
    }
    private void Plot_SizeChanged(object sender, SizeChangedEventArgs e) => Draw();
    private void Draw()
    {
        Plot.Children.Clear();
        Explanation.Text = "没有已加载的真实数据；空图不生成曲线。";
        var runId = _liveRunId ?? _report?.Request.RunId;
        var mode = _liveMode ?? _report?.Request.Mode;
        if (runId is null || mode is null || Plot.ActualWidth < 110) return;
        IReadOnlyList<IReadOnlyList<MeasurementPoint>> segments;
        try { segments = PresentationState.ChartSegments(runId.Value, mode.Value, _kind, _report?.Measurements ?? _livePoints); }
        catch (ArgumentException e) { Explanation.Text = $"未绘制：{e.Message}"; return; }
        var points = segments.SelectMany(s => s).ToArray();
        if (points.Length == 0) { Explanation.Text = "没有完整有效的实测点；无效/缺失实测值不补零。"; return; }
        var left = 48d; var right = Plot.ActualWidth - 12; var top = 20d; var bottom = 192d;
        var minW = points.Min(p => p.ActualAveragePowerW!.Value); var maxW = points.Max(p => p.ActualAveragePowerW!.Value);
        var minScore = points.Min(p => p.Score!.Value); var maxScore = points.Max(p => p.Score!.Value);
        double X(MeasurementPoint p) => minW == maxW ? (left + right) / 2
            : left + (p.ActualAveragePowerW!.Value - minW) / (maxW - minW) * (right - left);
        double Y(MeasurementPoint p) => minScore == maxScore ? (top + bottom) / 2
            : bottom - (p.Score!.Value - minScore) / (maxScore - minScore) * (bottom - top);
        var brush = new SolidColorBrush(Colors.SteelBlue);
        Plot.Children.Add(new Line { X1 = left, X2 = left, Y1 = top, Y2 = bottom, Stroke = new SolidColorBrush(Colors.Gray) });
        Plot.Children.Add(new Line { X1 = left, X2 = right, Y1 = bottom, Y2 = bottom, Stroke = new SolidColorBrush(Colors.Gray) });
        Label($"{Number(minW)} W", left, bottom + 5);
        Label($"{Number(maxW)} W", Math.Max(left, right - 72), bottom + 23);
        Label(Number(maxScore), 0, top);
        Label(Number(minScore), 0, bottom - 18);
        foreach (var segment in segments)
        {
            if (segment.Count > 1)
            {
                var line = new Polyline { Stroke = brush, StrokeThickness = 2 };
                foreach (var p in segment) line.Points.Add(new Point(X(p), Y(p)));
                Plot.Children.Add(line);
            }
        }
        var checkedRecommendation = _report is { } report ? PresentationState.CheckChartRecommendation(report, _kind)
            : new ChartRecommendation(null, Array.Empty<MeasurementPoint>(), "测算尚未完成，不提前推荐。");
        var recommendation = checkedRecommendation.Recommendation;
        foreach (var p in points)
        {
            var chosen = recommendation is not null && checkedRecommendation.ScanSupports.Contains(p);
            var text = $"{(chosen ? "推荐支持档；" : "有效点；")}实测 {Number(p.ActualAveragePowerW!.Value)} W，得分 {Number(p.Score!.Value)}，设置 {Number(p.Setpoint)}";
            var marker = new Button { Content = chosen ? "★" : "●", Padding = new Thickness(0), Width = 22, Height = 22,
                MinWidth = 0, MinHeight = 0, Foreground = new SolidColorBrush(Colors.Green),
                Background = new SolidColorBrush(Colors.Transparent) };
            AutomationProperties.SetName(marker, text);
            ToolTipService.SetToolTip(marker, text);
            Canvas.SetLeft(marker, X(p) - 11); Canvas.SetTop(marker, Y(p) - 11); Plot.Children.Add(marker);
        }
        Explanation.Text = recommendation is null ? $"{_scopeLabel}有效扫描点；推荐未展示：{checkedRecommendation.Reason} 无效档断线，复测/组合仅列于数据表。"
            : $"绿色为有效扫描点，★为{_scopeLabel}推荐支持档：设置 {Number(recommendation.Setpoint)} {(_kind == BenchmarkKind.Cpu ? "W 限制" : "MHz 目标锁频")}；推荐窗口实测 {Number(recommendation.ActualAveragePowerW ?? double.NaN)} W，得分 {Number(recommendation.Score ?? double.NaN)}。绿色支持档可用 Tab 聚焦查看；应用结果另行确认。";
    }
    private void Label(string text, double x, double y)
    {
        var label = new TextBlock { Text = text, FontSize = 11 };
        Canvas.SetLeft(label, x); Canvas.SetTop(label, y); Plot.Children.Add(label);
    }
    private static string Number(double n) => double.IsFinite(n) ? n.ToString("0.##", CultureInfo.InvariantCulture) : "未知";
}


