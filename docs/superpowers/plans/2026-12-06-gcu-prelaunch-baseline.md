# 提权前固定输入核验 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans with one bounded Windows worker. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 实际包与固定输入基准核验成功前，App绝不请求提权。

**Architecture:** PS拥有文件边界、输入收集和比较，C#拥有Prepare→Verify→Launch顺序与取消等待。基准记录独立于包输入以避免自引用，App不自动更新。

**Tech Stack:** C#/.NET 10、WinUI3、PowerShell 7.6.9。

**Spec:** ../specs/2026-12-06-gcu-prelaunch-baseline-design.md

## Global Constraints

- 仅当前D盘工程写；不真实App/UAC/设备/服务/负载，不提交推送、删除旧原件或新建工作树。
- 新产物.build/gb与环境.build/gbe；原gu/gj/grh/rr、温控/恢复/历史规则保持。
- 含主代理最多2并发。主代理PS，Windows worker只改指定C#文件。
- 测试先行；只精确过滤C#和已知离线PS套件，不运行无过滤C#测试。

## Review Focus

- 基准缺失或摘要错误不能自动采用本次候选：PS拒绝用例。
- 对象键序不同但值相同必须通过：PS等价scope用例。
- 核验还在运行或取消时不能提前提权：Host等待与取消用例。
- 共享校验重排不能绕过原历史与launch一次性：原CpuPackage套件。
- gb实际部署、CPU/历史CLI和基准不能混组：部署审核和全输入核验。

### Task 1: PS纯文件核验（主代理）

**Files:** CpuPackage.ps1、Invoke-GcuCpuDiagnostic.ps1、新CpuBaseline.Tests.ps1、既有Verify.ps1；均在.tools/gcu-pl1-control。

**Interfaces:** Test-GcuCpuAppBaseline([Guid] PackageId,[string] ExpectedSha256)返回设计定义的verified回执。入口-VerifyPrepared与-RunPrepared使用互斥参数集。固定记录为app-input-baseline.json，测试只重定向到evidence隔离目录。

- [x] 先写有效纯文件比较及拒绝分支测试，运行新套件确认RED。
- [x] 提取原包读取/输入比较中的真正共用部分，接入VerifyPrepared；RunPrepared继续历史→launch→execute。
- [x] 新套件、CpuPackage、FieldPackage、CpuEntryEncoding、CpuIntegration定向GREEN（13+7+10+2+4）。

### Task 2: App顺序与等待（Windows worker）

**Files:** src/PerformanceTuner.CpuControl.Windows/GcuCpuAppStage.cs、GcuCpuPackageHost.cs；tests/PerformanceTuner.Core.Tests/GcuCpuHostTests.cs、GcuCpuGpuIntegrationTests.cs。

**Interfaces:** RunCoreAsync新增必须的Func<GcuPreparedCpuPackage,Task<bool>> verify参数，置于prepare和launch之间。生产VerifyAsync调用固定PS -VerifyPrepared/-ExpectedSha256并用RunPowerShellAsync等待完整退出；label=verify；核对schema/status/executed/id/SHA/基准身份。原测试显式传只在测试使用的核验成功委托，不能增加生产默认绕过。

- [x] 先补等待、false/异常、取消和通过后仅一次launch的用例，记录RED（必需接口缺失的CS1501编译失败）。
- [x] 实现核验接线和gb部署检查，补齐所有调用方。
- [x] Tests Release及全部Host、跨层9项精确用例GREEN，保留原等待和失败状态行为。Windows worker因401未产出，主代理接手。

### Task 3: 集成与交付（主代理）

**Files:** CPU包App输入、MeasurementHistory及其路径测试；本轮资料.tools/gcu-prelaunch-gate-20261206；根AGENTS/README和工具README。

- [x] 同步gb绑定，Tests/CPU/Host/App Release和部署核验；只运行必要定向回归。
- [x] 一次限定独立审查，未发现Important/Critical；无新增修复或第二次复审。
- [x] 最终输入稳定后单次Prepare新基准，以CreateNew写固定基准记录；6,524全输入与纯文件历史核对通过。
- [x] 同步文档，核对保护清单和新原件：16,624旧项不变、13预期变化，零缺失/意外变化；三说明原字节后缀保持。具体结果见[交付报告](../../../.tools/gcu-prelaunch-gate-20261206/result-report.md)，新范围尚未执行，不复用旧现场许可。
