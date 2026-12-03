# Dev diagnostics Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans.

**Goal:** 让用户通过 Dev 日志定位三档查看点击无反应的位置。
**Architecture:** opt-in 本地 JSONL 日志，加窗口/VM 边界埋点与手动快照；不改档位语义。
**Tech Stack:** C#/.NET 10、WinUI 3、PowerShell；无新依赖。
**Spec:** [设计](../../dev-diagnostics-2026-11-19.md)。

## Global Constraints
- 只写当前工程；不提交推送，不进行宿主/硬件测试，不自动上传。
- 日志路径只经工程内 Dev 启动入口显式传入；默认关闭，无 C 盘兜底。

## Review Focus
- 默认关闭不能落盘；逐行写入可读取；独立会话不覆盖。
- 目录不可写或写入失败不能使 UI 崩溃，且用户能看到失败。
- 未进入 Click、门禁拒绝、VM 更新后未刷新应可区分。
- 日志不记录参数正文或官方配置；Dev 开关不解锁硬件按钮。
- 旧 GUI 未退出时，新 Dev 构建仍使用独立输出；不自动终止进程。

### Task 1: 日志落盘与离线用例（子代理）
- [x] 新增 src/PerformanceTuner.App/DevDiagnosticLog.cs；在现有测试工程链接源码并注册 DevDiagnosticLogTests。
- [x] 先观察有效日志用例失败，再实现最小逐行写入；覆盖默认关闭、独立会话、路径/写入故障，保存红绿日志。

### Task 2: Dev 接线与交付（主线程）
- [x] 修改 App.xaml.cs、MainWindow.xaml/.cs、MainViewModel.cs：启动、异常、输入、选择门禁、刷新、快照与路径状态。
- [x] CompileOnly.ps1 增加仅 App 的 DevOutput；新增 .tools/ui-check/Start-Dev.ps1 与 README，使用工程内路径。
- [x] Tests/App 工程内离线构建、全量回归及独立静态审查；核对隐私边界与无行为变更。
- [x] 更新根 README/AGENTS、设计交付证据；给用户一行启动命令和日志目录，不宣称 GUI 或切档已修好。

## 执行记录（2026-11-19）

- Task 1 complete：9 项日志用例有红绿证据；主线程 Tests 构建退出 0，全量 232/232。
- Task 2 complete：App/窗口/VM 接线、生成按钮、DevOutput、工程内启动入口和文档完成；App Dev 构建退出 0，0 警告、0 错误。独立静态审查 P2 已修复并复核；新 GUI 未启动，用户手动复现待办。
- Ruling：增加首次日志失败通知事件，统一派发界面错误提示，以覆盖按键/后台/绑定等所有写入入口；不改选择语义或硬件门禁。
- Ruling：Dev 输出参数强制 string[]，修正 PowerShell 单元素展开；首次失败日志保留。未改历史验收记录，不提交推送，不启动产品/官方服务/硬件。
