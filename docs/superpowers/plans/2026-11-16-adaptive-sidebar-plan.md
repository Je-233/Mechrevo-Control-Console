# 自适应侧栏 Implementation Plan

## 侧栏App授权重编译成功（2026-11-16，最新状态）

- 用户完全退出程序后，主代理重试仅App -BuildOnly，App/Core成功：退出0、0警告/0错误、22.28s；34源文件前后哈希相同，源码未改。
- 当前编译产物已包含原生侧栏改动，EXE/DLL/XBF已核对齐全及哈希，EXE保留PerMonitorV2；不是先前失败时的部分更新状态。未启动或显示验收，124测试入口均未运行；不编译Tests、不restore、不联网，不做硬件/官方接口验证，三个Unavailable适配器+null store不变。
- 成功证据及摘要：.superpowers/sdd/adaptive-sidebar/compile-retry-2026-11-16/；首轮占用失败及compile-only-2026-11-16/原证据保留历史，不改源码、脚本或产物。

## 侧栏App授权编译失败（2026-11-16，首轮历史）

- 用户“开始编译”专项授权后，主代理仅执行本地App -BuildOnly，不编译Tests、不restore。Core输出成功，但App因目标PerformanceTuner.App.exe被另一个进程占用，在10次复制重试后报MSB3027/MSB3021；退出1，10警告/2错误，用时39.88s。
- 编译未成功，目录可能已有部分更新，不作为完整新版产物：EXE和App DLL的SHA256与编译前相同，但输出MainWindow.xbf已变为6FA8AFE3F4425721EB1B3175DAB5E37FB560C6CD660E66FDF1015237E54BB43D；不能笼统称整套输出仍旧版，也不能据此宣称可启动。34个src/tests文件的前后哈希相同，源码未改。
- 新证据目录：.superpowers/sdd/adaptive-sidebar/compile-only-2026-11-16/，含App-build.log、exit-code.txt、build-evidence.json、artifacts-before.json、source-before.json、source-after.json及本次摘要report.md；原日志/证据只读保留。
- 本次未关闭或杀进程、未GUI/启动/重启、未运行124个测试入口、未调用硬件/官方接口、未联网；真实测算仍为三个Unavailable适配器+null store。下一步须请用户完全退出程序（不是缩到托盘），再重编译；本次没有执行该步骤，也不需要因此改源码。先前静态完成、等高编译及启动章节仅保留历史，不是本次侧栏产物或运行验收。

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development.

**Goal:** 将用户确认的两态侧栏落实到现有原生WinUI导航，不改右侧布局。
**Architecture:** 只修改NavigationView属性及性能项原生图标/名称/提示；所有开合及宽度状态交给平台。
**Tech Stack:** WinUI 3 / C# / XAML，已有本地WindowsAppSDK 2.6.5包，不加依赖。
**Spec:** D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\docs\superpowers\specs\2026-11-16-adaptive-sidebar-design.md

## Global Constraints（先前源码/静态阶段边界）
所有写入限当前D盘工程；不编译/测试/启动/联网/硬件/提交/推送，不新建工作树；不修改右侧或现有业务。124测试入口仍未运行。后续用户“开始编译”仅授权主代理App -BuildOnly，不扩展为Tests、restore或运行授权；首轮失败与后续成功重试见顶部及末尾追加记录。

## Review Focus
窄态保留图标与可访问名称；宽态名称可见；菜单仍可用；使用现有WinUI支持的属性；右侧/绑定/安全门禁与DPI原样。运行行为待用户专项授权。

## Task 1: 原生侧栏与文档（先前源码/静态阶段，已完成）
**Files:** 修改src/PerformanceTuner.App/MainWindow.xaml（仅NavigationView声明及MenuItems）、根README.md/AGENTS.md和[预览说明](../../previews/README.md)；新增本设计与本计划。
- [x] 保存src/tests全部文件哈希及MainWindow.xaml原文基线（主代理）。
- [x] 由限定写集子代理将Auto导航属性改为0/800/64/180并保留菜单，性能项增加SymbolIcon Manage与名称/提示；不改其他节点。
- [x] 主代理同步文档最新状态和关键目录，旧预览/等高编译启动记录保留为历史。
- [x] 解析XAML、核对上述属性和图标，比较其他XML/源码及右侧原文无变化；不运行测试或SDK，不宣称TDD通过。
- [x] 独立审查图标、原生Auto、菜单及范围，必要时在相同写集中修正。
- [x] 交付源码状态，说明尚未编译/重启；不自动进入硬件功能开发。

## 静态交接结果（先前源码/静态阶段历史）
src/tests共34文件，仅MainWindow.xaml变化；侧栏块之外原文和右侧ScrollViewer完整原文一致，其余33源文件哈希相同。XML良构且8导航属性、性能名称/提示及Manage图标匹配。本地WinUI文档支持。独立静态审查0 Critical/0 Important，1 Minor为预览README“本轮”指代，已改为先前样图阶段。未编译/运行测试/启动或调用硬件；界面缩放、菜单、提示及读屏仍待专项验收。本计划完成仅指本轮源码与静态交接，不代表功能运行通过。

## 后续授权编译尝试（2026-11-16，首轮失败历史）

- [x] 主代理按用户“开始编译”许可执行仅App -BuildOnly；Core输出成功，App因EXE被占用，10次复制重试后以MSB3027/MSB3021失败：退出1、10警告/2错误、39.88s。
- [x] 只读核对本次日志末段、exit-code及build-evidence，与artifacts-before/source-before/source-after交叉核对；34源文件哈希相同，EXE/App DLL未变而MainWindow.xbf已更新，目录可能部分更新，不能当完整新版产物或宣称可启动。
- [x] 仅同步根README/AGENTS、previews README、本计划及新证据目录report.md；源码、构建脚本、产物及旧/新原始证据不改。
- [ ] 用户完全退出程序（不是缩到托盘）后再重编译；本次未关闭/杀进程，未自行重试，也不改源码处理占用。

本次未编译Tests、不restore、不运行124测试入口，不做GUI/启动/重启/硬件/官方接口/联网/git操作，不派生代理。先前源码/静态交接仍有效，但不能据本次失败或旧等高版观察宣称侧栏运行通过。

## 授权重编译成功（2026-11-16）

用户完全退出后，主代理session43926重试App -BuildOnly：App/Core成功，退出0、0警告/0错误、22.28s；34源哈希不变。当前产物已包含侧栏改动，EXE/DLL/XBF及PerMonitorV2已核对，证据见compile-retry-2026-11-16/。首轮失败原证据保留；本次未启动、不编译Tests、不restore、不运行124测试/硬件/联网，不改源码。
