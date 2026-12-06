# 独立恢复历史采纳 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** 让共享纯文件历史检查验证并采纳独立恢复，保留旧失败和其他保护。

**Architecture:** 在GcuDiagnosticHistory增加独立恢复读取部分，共用路径、JSON、SHA和观察校验。旧CPU清理检查先于恢复采纳；每个已启动恢复逐一核对，未启动准备包跳过。

**Tech Stack:** C#/.NET 10、PowerShell 7.5+、现有精确过滤测试入口。

**Spec:** `docs/superpowers/specs/2026-12-05-gcu-recovery-history-design.md`

## Global Constraints

- 仅当前D盘工程写入，不提交/推送/删除旧文件，无宿主硬件测试。
- 禁止默认校准器和无过滤测试，全部用精确 `--filter <TestName>`。
- 保留旧失败、已消费包、现场证据、`.build/rr` 和 `.build/gci`。
- 当前产品为WinUI3/C#性能测算，src产品、tests回归、docs设计、outputs历史。

## Review Focus

- 其他run失败及旧UI凭据失效仍阻止，不因一个恢复成功全局放行。
- 恢复后新增失败/未完成检查或证据撤销仍阻止。
- 旧工作进程清理不明不能被新的功耗恢复覆盖。
- 原件摘要、来源集合、路径或编号错误不能只凭成功字符串通过。
- 读取全部只操作文件，不启动服务、负载或写设备。

## Task 1: 共享校验及调用方

**Files:** 修改 `src/PerformanceTuner.Core/GcuDiagnosticHistory.cs`；新增 `GcuDiagnosticHistory.Recovery.cs`；测试 `tests/PerformanceTuner.Core.Tests/GcuRecoveryHistoryTests.cs`，复用历史fixture并注册Program；修改 `.tools/gcu-pl1-control/MeasurementHistory.ps1` 的产物路径及对应路径测试。

**Interfaces:** 消费已有 `CheckAsync(string workspaceRoot, CancellationToken token)`，返回null代表全部历史允许，非null为阻止原因；不增加公共设置能力。

- [x] 测试代理准备独立文件和最小fixture变化，主代理用新构建入口验证正常恢复用例RED（因旧恢复未确认而失败）。
- [x] 主代理实现独立恢复的完整关联校验，旧恢复路径保持，旧CPU清理先检查。
- [x] 精确运行新用例、全部GcuDiagnosticHistory和相关旧恢复/App/CLI用例；PS路径包装定向验证。
- [x] Tests/CPU/App离线Release构建到 `.build/grh`，缓存 `.build/grhe`；实际纯文件CLI验证c4采纳，预期allowed=true。
- [x] 独立审查当前差异，修具体问题；核对旧保护摘要，更新README/AGENTS与报告，不提交。
