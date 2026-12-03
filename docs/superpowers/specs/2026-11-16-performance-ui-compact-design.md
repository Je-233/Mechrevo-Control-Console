# 性能界面紧凑布局短设计

状态：用户已确认以下方案（2026-11-16）；先前源码/静态阶段已完成，当时未编译/启动。后续获“可以看一下”授权，主代理已编译并重启供查看，仅观察顶部显示，非完整验收。

## 目标与方案

让三档卡片和参数/测算区更紧凑，以减少空白而非整体缩放。采用原生XAML尺寸微调；不选Viewbox/RenderTransform整体缩放（字体可能发糊），不改Windows缩放、字体族或正文大小。

## 已批准数值

- 页面StackPanel：Padding 24→16，Spacing 16→10。
- ModeCardStyle/PanelStyle：Padding 16→10。
- 页面性能标题：FontSize 28→24。
- 三档及参数/测算卡片的20字号标题→18；既有18字号结果/明细标题保持。
- 双图间的区块ColumnSpacing/RowSpacing 16→10；其他10/12间距、正文和输入框字体保留。

## 保留项

三档结构、全部绑定/门禁/报告/提示/响应式600和720断点、窗口初始1200×900、图表/后台退出与PerMonitorV2清单不变，不改业务/硬件或依赖。只改MainWindow.xaml数值，不增加主题、开关或其他功能。静态实施阶段当时运行的DPI版与build产物不包含紧凑改动；当时不编译、测试、启动或操作窗口，该记录保留为历史，后续编译/启动授权与当前状态见下。

## 后续授权查看（2026-11-16）

主代理App -BuildOnly退出0、0错误/0警告、20.51s；32个src/tests哈希编译前后未变，EXE合并manifest仍PerMonitorV2，新MainWindow.xbf/App DLL已生成，EXE apphost哈希未变。旧PID28628完全退出，新PID27332唯一窗口id1052354供用户查看；仅观察折叠性能侧栏、三卡、办公参数与一键测算上部，新版未自动最大化。

证据在.tools/ui-check/compact-ui-2026-11-16/（build-evidence.json、App-build.log、startup.jpg、window-state.json、result.json、主代理report.md）。未点击模式、编辑、测算或滚动；118测试未运行，三个Unavailable+null store及工程功能/目录不变。字体清晰度和大小待用户确认，非完整交互/布局验收；进程环境/日志仅重定向工程D盘内，不宣称全宿主零写入审计。
