# CPU 恢复只读复核 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. Steps use checkbox syntax.
**Goal:** 保留原失败，补齐只读复核与正常历史恢复检查。
**Architecture:** 现有UIA/固件读取→独立尝试结果→绑定原件摘要的成功收据→历史检查采纳；当前会话成功提示重开。
**Tech Stack:** C#/.NET10/WinUI3、现有离线测试器。
**Spec:** docs/superpowers/specs/2026-12-03-cpu-recovery-review-design.md

## Global Constraints
只写授权D盘主工程；不启动硬件/GUI/UAC/负载，不提交推送。最多3代理含主代理；实现代理不再派生代理。
保留旧原件及.build/cg；新构建.build/rr，环境.build/rre。复用现有校验，不改变75/80W控制、2秒确认、温控或推荐。
成功后重开重新检查；不增加ModeApplicationCoordinator通用解除方法。

## Review Focus
- 原记录或CPU原件变化，旧收据不得沿用。
- 单个成功复核不得解除其他失败或running记录。
- 按编号读取旧失败不得覆盖复核事实，也不得因未复核输入解锁。
- UAC取消、保存失败和退出中取消都等待读取结束并保持保护。
- 只读助手调用链不得包含SetPl1/负载/切档。

## Task 1: 只读复核入口、存储与界面
**Files:** 新增Core只读复核模型/判定、CpuControl.Windows只读助手/父调用；修改Program.cs、CpuGpuMeasurementRunner.cs、MainViewModel.CpuGpu.cs、MainViewModel.cs、MainWindow.xaml/.cs及必要测试工程引用；新增tests/PerformanceTuner.Core.Tests/CpuRecoveryReviewTests.cs及相关VM/存储用例。
**Consumes:** GamePlWindowState、GamePlValues、OfficialGamePl1Window.Read、GamePlFirmware.Read、CpuGpuMeasurementRunner.ReadAsync/CheckRecoveryHistoryAsync及现有RunId文本框。
**Produces:** 窄只读助手命令、受测判定与绑定原件的复核收据、主界面按钮/状态；具体类型/方法名由实现代理就近决定并记录，不抽象通用恢复框架。
- [x] 先写代表性行为用例：恢复未知→新读数匹配→成功复核收据→新runner历史通过但原JSON不变；在旧实现得到预期失败并保存日志。
- [x] 完成最小实现与其他错误路径用例。
- [x] 精确筛选新用例及相关CPU/GPU历史、VM、GamePl1回归，不运行全套硬件用例。最终 113/113 通过。
- [x] 构建Tests、Host和App Release，均为 0 警告、0 错误；新目录 `.build/rr`。
- [x] 整理改前备份、diff和实现报告，交独立审查；修复实质问题，完成定向复审。
- [x] 主代理核验报告与产物、更新README/AGENTS与文档；不进行新实机尝试。见[验收摘要](../../../.tools/cpu-recovery-review-20261203/verification.json)。

无需创建Git工作树/提交：主工程已获用户明确写入授权且不使用Git，使用本轮before备份与文件diff替代技能Git步骤。
