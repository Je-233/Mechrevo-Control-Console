# 原生性能界面改版实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. 步骤使用复选框；用户已要求倾向子代理。实施范围与本计划均已获用户确认；原源码实施轮按限定写集执行、不运行构建/测试；其后2026-11-16专项编译已完成，新版Tests/App通过，新版本次启动显示顶部视图；118测试未运行，尚未完整运行/交互验收。

**Goal:** 把已确认三档卡片布局实现为原生 WinUI 界面，同时保留离线基础的全部功能与安全门禁。

**Architecture:** 重排 MainWindow 的原生导航、三张查看模式卡片、参数区与统一测算面板；复用 MainViewModel、PerformanceChart 和全部既有控制入口。只将纯展示格式提取成一个无 WinUI 依赖的 App 辅助文件供既有 console 测试源码链接；不新增草案仓库、硬件适配器、官方编号或依赖。纯辅助测试只覆盖格式/选择纯函数，不证明 MainViewModel 通知接线或真实草案隔离；后两者必须另做静态核对及授权后的 GUI 验证。

**Tech Stack:** C# / XAML / WinUI 3 / .NET 10，Microsoft.WindowsAppSDK 精确版本 [2.6.5]，既有标准库 console 测试。

**Spec:** docs/superpowers/specs/2026-11-16-performance-ui-redesign-design.md（视觉布局与正式改版范围已获用户批准）。

## Global Constraints

- 仅在当前 D 盘工作目录写入；不写 C 盘/官方文件，不提交或推送，不创建新工作区，不安装/下载包。
- 原源码实施轮只能写源码/测试源码及文档和做静态核对；当时不能运行构建、测试、WinUI、浏览器、负载或官方接口。后续BuildOnly授权仅允许工程内编译；本次另获启动/前台查看许可，不扩大为交互验收、测试/硬件/官方接口或联网/restore。测试先写但不运行，不宣称 TDD 红绿通过。
- Core、PerformanceChart 实现、TrayLifetime、真实适配器、算法/存储/恢复契约与官方偏移同步设计/计划保持不变。
- 保留原生 WinUI 3，不引入 WebView、新导航、五模式、账号/搜索/Logo、自启或服务。
- 三档只查看不切硬件；草案默认 0 不是官方偏移，官方值仍未读取；不造百分比、成绩、曲线、推荐或成功状态。
- 分支已有未提交工程且无初始提交；按用户只在当前工作目录写入要求原地工作，不创建 worktree/提交基线，不运行基线测试。

## Review Focus

1. 点击已选卡或选择被锁定时，不能把唯一选中项取消或绕过 CanSelectMode；未知查看模式不能猜办公。
2. 空、长文本或未验证参数编辑，卡片摘要必须与各档草案即时一致，不能解析成硬件安全范围或串档。
3. 新导航挤窄内容时，卡片/参数/双图依实际右侧宽度堆叠；长错误不裁切，高对比度和键盘选择不能只靠颜色。
4. 历史报告有无效/复测/组合/unknown 行时，仍完整展示、保留严格来源检查；历史推荐不是当前已应用。
5. 草案通知不能重建图表或破坏编辑焦点；关闭取消、托盘失败回窗、停止受阻仍必须保留窗口。

---

### Task 1: 原生界面及最小展示测试接缝（一个紧耦合实现单元）

**Files:**
- Create: src/PerformanceTuner.App/ModeCardPresentation.cs（只做纯展示格式，不保存草案）。
- Modify: src/PerformanceTuner.App/MainViewModel.cs（必要摘要/选中属性与通知）。
- Modify: src/PerformanceTuner.App/MainWindow.xaml、MainWindow.xaml.cs（布局与查看模式/尺寸适配）。
- Test: tests/PerformanceTuner.Core.Tests/ModeCardPresentationTests.cs（只含 App 辅助的测试，命名空间沿用 runner）。
- Modify: tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj（Compile Link 该辅助文件）、Program.cs（接入新 Cases）。

**Interfaces:**
- Consumes: 既有 SelectedModeIndex（-1 或 0..2）/CanSelectMode；CpuDraft/GpuDraft/OffsetDraft 和各档私有 Draft；全部 Can*、报告/状态属性与现有 Click 处理方法。
- Produces: 纯静态 ModeCardPresentation.DescribeDraft(string? cpu, string? gpu, string? offset) -> string、DescribeMode(OperatingMode? mode) -> string、IsSelected(OperatingMode? selected, OperatingMode card) -> bool。
- Produces: MainViewModel 的 OfficeCardSummary/GamingCardSummary/TurboCardSummary、IsOfficeSelected/IsGamingSelected/IsTurboSelected、SelectedModeName，只为绑定，不改变资格/状态契约。模式卡摘要含CPU/GPU/偏移草案及官方未读取，而非实际控制值。

- [x] 先写 ModeCardPresentationTests.Cases：空 CPU/GPU 为未设置；0 偏移明确带草案而官方仍未读取；非数字/负数/长列表保持原文本而不算推荐；Office/Gaming/Turbo 为逻辑名称，null/未知为未知；三档逐一选择仅匹配项 true，null/未知全部 false。
- [x] 编写纯辅助并 source-link 到现有 Tests，接入 Cases。DescribeDraft 每行标草案及单位，空值不补数值，固定说明官方核心偏移未读取；DescribeMode 对 null/未知不猜映射；IsSelected 须仅对已定义逻辑模式返回 true。不得引入 WinUI 引用、fake Dispatcher、重复草案模型或新包。
- [x] MainViewModel 摘要从既有三档 Draft 格式化；CPU/GPU/Offset setters 保留 CanEditParameters，更新对应档摘要的必要 PropertyChanged，避免发全量通知导致无关图表检查；选择沿用原 setter 与全量刷新。其余 Can*/报告加载/退出方法、Rows 构造不改。
- [x] MainWindow.xaml 用 NavigationView（只性能，IsSettingsVisible=false）承载右侧 ScrollViewer；上部三张原生 ToggleButton 卡片绑定摘要/选中、CanSelectMode，标仅查看。下部参数沿用三项 TextBox/CanEditParameters、声明只内存草案；官方未读取独立可见。
- [x] 三卡 Click 经 Tag 0/1/2 的边界解析后设置 SelectedModeIndex；不调用硬件。必须在点击后按模型真实选择重同步三个 IsChecked（覆盖点击已选项、门禁拒绝及无效 Tag），不依赖 Checked 事件递归或强改 VM 门禁。屏读 checked + 查看中、平台焦点与键盘行为保留。
- [x] 统一测算面板保留 Start/Stop/Apply/Disable 的 Can* 与处理方法；可见 ActualModeText、IntentText、DisabledReason、PhaseText、RecoveryText、ActionText；用阶段状态代替假百分比。ReportSummary 与现有图表推荐说明标历史，本次不另算甜点。
- [x] 保留 ChartGrid/CpuChart/GpuChart 与现有 SetReport/DisplayReport 引用过滤，完整 Rows/ItemsControl 留于同面板下部，不解析 Scope 分类；全部 Scope/Target/Actual/Score/Detail 可读。历史 Expander 中保留 RunId、CanLoadReport、LoadReport_Click、ReportMessage，错误/恢复提示不隐藏。
- [x] 布局以右侧实际宽度适配：卡片与参数内容宽小于 600 堆叠，双图内容宽小于 720 沿用堆叠；初始窗口最小调整到 1200×900、侧栏约 180 以普通桌面尽量双列，不固定图宽/窗口最小宽。导航平台自动收起，所有新增表面使用 ThemeResource/平台状态，兼容深浅/高对比度。
- [x] 保留 ContentRoot.DataContext、ContentDialog.XamlRoot、Background/Exit 入口和全部关闭/托盘/退出方法；仅追加查看卡片与尺寸处理，不改生命周期失败路径。关闭/状态通知不能触发未经确认恢复。
- [x] 静态核对上述接口/测试断言/XAML名称/事件/绑定，不运行测试或构建；提交给只读规格与质量审查。修正范围内重要问题后同步根 README/AGENTS 功能/目录/未运行状态。

### Task 2: 集成静态验收与交付

**Files:** 上述写集及根 README.md、AGENTS.md；本计划复选框与状态记录。

- [x] 核对 Task 1 新增测试入口数量、Compile Link 指向唯一辅助源码；不把“可编译预期”当编译成功。
- [x] 用只读 XML 解析 MainWindow.xaml 与 Tests.csproj，核对三档名/数量、所有旧绑定与事件、平台资源键来源；只做源文本/结构检查，不启动 XAML/测试运行时。
- [x] 对 Core、PerformanceChart、TrayLifetime、官方同步文档与既有测试保存前后 SHA256；Program/csproj 只新增案例接入；报告加载/退出原方法逐段核对保持不变。
- [x] 检查三档点击（含重点击/禁用/unknown）、草案通知、长文本窄窗、报告全阶段与图表无关通知、关闭受阻的静态路径；这些 UI 行为尚未实际运行验证，不声称验收通过。
- [x] 原源码/静态交付时根文档记录源码已改、测试源码已写但未运行、构建产物仍旧版、真实接口仍不可用（此为当时历史状态，后续仅编译见下节）；不更新旧预览文件为产品或硬件成功。
- [x] 交付修改范围与未验证项目。后续如用户许可，再分别仅编译、离线测试、基础 GUI 检查；硬件联调不包含在其中，不自动执行任何运行命令。

## 授权后验收（原源码轮不执行；后续编译与本次启动/顶部查看已有证据）

- 仅编译：后续已获专项许可，以已有pwsh7.6.9复用 .tools/build-environment/CompileOnly.ps1 的工程内环境隔离，Tests/App -BuildOnly均退出0，App引用Core成功；未联网/restore/修复依赖或启动程序。
- 离线测试：获单独许可后执行工程内 console Tests，全套既有 109 加新增入口；非 TDD 红绿证据不能补称历史 TDD 通过。
- GUI：本次仅获启动/前台查看许可，已观察顶部视图；三档编辑/卡片联动、重复选择、来源拒绝/空图、宽窄布局/主题/键盘、关闭取消/后台/退出仍未验证，进一步交互需单独许可；仍不测真实负载/偏移同步/硬件恢复。

## 主协调者计划自审

- 规格覆盖：卡片/参数/统一面板、门禁与所有旧入口、未知与历史、主题/可访问性/响应式、生命周期及测试/运行限制均落到 Task 1/2。
- 接口一致：辅助文件无状态，Tests 仅 source-link；草案仍唯一存于 MainViewModel，图表实现/Core 不改；先测试源码后实现，不运行不提交。
- 执行状态：用户已确认本计划，Task 1源码与Task 2静态核对完成，整体静态审查与文档同步核对完成（未运行验收）；专项构建/测试/启动不随计划批准而获得；其后已单独授权编译及本次启动/顶部查看，新版已实际显示；118测试未运行，尚未完整运行/交互验收。

## 2026-11-16 源码实施/静态核对记录（早于本次编译的历史状态）

上列复选框仅表示源码和静态步骤完成，不代表编译、测试或GUI验收。Task 1独立规格/质量审查未发现需修复问题；9新增测试共118入口均未运行，.build仍旧布局。实际ToggleButton重绑定时序/窄窗/高对比度/屏读/后台退出须后续明确授权验证。

## 2026-11-16 后续专项仅编译（启动前历史记录）

- 依据主代理证据，pwsh7 -NoProfile -File .tools/build-environment/CompileOnly.ps1 -Project Tests -BuildOnly退出0，0错误/1个CS0649警告（FakeHardwareSession.BadReadback），3.63s；同脚本-Project App -BuildOnly退出0，0错误/0警告，23.42s，引用Core成功。新版产物已生成，PerformanceTuner.App.exe/dll/MainWindow.xbf时间分别为2026-11-16 02:39:46/46/39 +08。
- 首次旧powershell.exe解析UTF-8无BOM失败，改用已有pwsh7.6.9后成功，脚本无需修改。本次不改src/tests或脚本，不运行118测试/GUI/硬件/官方接口，不联网/restore。仅编译不是TDD、运行绑定/布局/托盘、publish或部署验收；硬件与官方同步仍不可用。
- 原实施轮复选框和未编译/旧产物叙述仅记录当时源码/静态步骤，保留历史，不据本次编译补称旧轮运行通过。主代理维护 .superpowers/sdd/performance-ui-redesign/compile-only-report.md 与 compile-only-evidence.json；不宣称全系统目录外零写入审计完成。

## 2026-11-16 本次启动/顶部显示记录

依据主代理本次提供的观察证据，新版已编译且本次启动显示顶部视图，尚未完整运行/交互验收。用户说“可以运行一下”后，主代理用 Start-Process 启动新版 PerformanceTuner.App.exe（PID 22740），通过 @oai/sky 观察唯一窗口“性能测算 · 离线基础”：左侧“性能”、办公/游戏/狂飙卡片、所选办公参数与一键测算面板正常显示；官方偏移未读取，开始/停止/应用/撤销均 disabled。

本次仅启动/前台查看，未点击模式、编辑参数、滚动、测算、托盘或退出；不能声称完整图表布局可见、三档点击或所有控件功能通过。118测试未运行，完整交互、主题、窄窗、稳定性及退出未验证，未运行硬件/官方接口、联网或下载安装。生产仍为三个 Unavailable 适配器与 null store，真实测算及官方偏移同步仍不可用。

主代理最终再次观察同一窗口及新截图，并只读核对 PID 22740 的路径精确匹配新版 EXE；最终核对时窗口仍打开，保持供用户查看。本次显示观察不代表完整交互或稳定性验收。

上列已勾选步骤仍仅代表源码/静态实施；本次有限显示观察不补称完整GUI验收、离线测试通过或全项目完成。
