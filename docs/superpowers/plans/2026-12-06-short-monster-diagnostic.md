# Short Monster Diagnostic Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans for the primary integration. Steps use checkbox syntax; a bounded capture implementation is delegated as required by project instructions, with one final independent review.

**Goal:** 完成可离线验证的固定monster短诊断入口，保留原温控、条件恢复和全部历史保护。

**Architecture:** PS继续独占75/80控制；C#固定诊断分支只采集一次monster，本地5/20秒取消和250ms EMI序列。新包schema3、请求/结果schema2、独立WorkloadId；恢复安全与诊断可用性分开，不能放行共同GPU。

**Tech Stack:** 既有.NET10/C#/PowerShell7/WinUI部署，Blender/EMI/DTS，不增加依赖。

**Spec:** [已确认设计](../specs/2026-12-06-short-monster-diagnostic-design.md)

## Global Constraints

- 本轮仅离线开发、精确回归、新目录构建及纯文件历史核对；不正式Prepare、实机或GPU负载。
- 主工作区原地开发，不提交推送、不删旧原件、不新工作树。技能中的提交/删工作目录/无过滤全测不适用。
- 新产物.build/gmp，环境.build/gmpe，子代理临时产物.build/gmpa；仅本D盘工程写入。
- 固定kind=cpu_gaming75_monster_probe_v1，WorkloadId=blender-cpu-5.2.0-monster-probe-5s-v1；schema3包/schema2请求结果；diagnostic阶段、measurementIndex1。
- 5000ms BEGIN后、20000ms负载启动前总预算取先到；250ms目标能量；80/95/90°C、90°C持续10000ms、50ms目标、100ms上限保持。
- 最多主代理+一子代理；最后一次独立限定审查，重要问题同波修复并定向验证。

## Review Focus

- EMI正在读取/持锁时温停：Job终止不能等待EMI，task1用受控阻塞读验证。
- BEGIN在总预算末端/错误场景：不能延长总预算或误启动5秒，task1假时钟/真实协议fixture验证。
- 短诊断被误读成共同CPU成功：task2历史/worker往返证明measurementCompleted恒false并拒绝共同读取。
- 新诊断清理字段漏验/原件篡改：task2磁盘fixture逐项修改并拒绝。
- 包/宿主/启动前取消：task3使用注入边界验证普通Verify先于提权、单次启动及取消等待，不执行真实runas。

## Task 1: 固定采集与停止（子代理）

Files: 修改BlenderOpenDataCapture.cs、BlenderRenderCapture.cs、BlenderOpenDataCaptureEntry.cs、BlenderCpuStage.cs；新增BlenderMonsterProbe.cs及BlenderMonsterProbeTests.cs。不改Core历史/PS/worker文件。

Interfaces: `RunGcuMonsterProbe(Guid runId, Guid captureId, GcuDiagnosticSource source, Action<BlenderOpenDataCaptureTrace,string?> completed, CancellationToken stop)`；trace可空`MonsterProbe`暂定字段见本轮interfaces.md。旧字段/枚举数字不变，新mode追加。

- [x] 完成行为用例：固定一次monster、5/20秒取先到、错误BEGIN不缩预算、EMI阻塞先停负载、取消/温停优先及采样线程关闭。红绿范围与测试自身修正逐项保留在交付报告，不把注册或fixture问题当作产品RED。
- [x] 最小实现：保留单样本内部预热和30秒full配置；collector/pipe均只monster；同实例EMI局部串行，周期线程不影响DTS/停载。
- [x] 精确GREEN＋旧Gaming75/单套/monster相关离线回归，记录命令及日志。

## Task 2: 新诊断manifest、worker与历史（主代理）

Files: 新Core/GcuMonsterProbeManifest.cs、测试GcuMonsterProbeHistoryTests.cs；修改GcuDiagnosticHistory.cs、BlenderGcuDiagnostic.cs及Tests Program/项目链接。

Interfaces: `GcuMonsterProbeManifest.Read(JsonElement manifest)`返回`GcuMonsterProbeResult(bool Usable,string? StopReason)`，同一边界验证固定身份/遥测，通用来源Applied仍由已有读取器检查；常量Kind/WorkloadId。新worker flag `--capture-gcu-monster-probe`；校验flag `--validate-gcu-monster-probe-manifest`参数沿用原manifest校验。

- [x] RED：新schema历史先被拒绝；旧七套入口不能接受probe；缺采样清理/错误kind/预算/摘要拒绝。
- [x] 新请求schema2严格9字段（原8＋diagnosticKind），新结果/summary schema2加diagnosticKind/diagnosticUsable/stopReason，measurementCompleted=false。
- [x] Core识别package3并复用清理/恢复校验；共同ReadCpuAsync明确拒绝probe；独立恢复采纳路径不弱化。
- [x] GREEN：新旧磁盘往返、请求/原件篡改、预期限时有用但非成绩、清理/恢复未知阻止。

## Task 3: 固定PS包、核验与启动包装（主代理）

Files: CpuPackage.ps1、CpuWork.ps1、MeasurementHistory.ps1、固定新Invoke-GcuMonsterProbe.ps1及MonsterProbe.Tests.ps1；必要普通权限包装采用新固定脚本，所有默认无参仅说明。

Interfaces: 包schema3 scope固定kind/scenes/count/budget/温控；独立`monster-input-baseline.json`指向准备包，不由App写入。既有New/Read/Verify/Invoke包函数新增受限Probe开关，旧默认语义保持；新PS入口只Prepare/VerifyPrepared/RunPrepared，包装Verify后一次隐藏runas。

- [x] RED：包完整固定输入/scope绑定、probe不能用旧基准、新请求/manifest校验、取消/启动顺序。
- [x] 实现新包和包装；复用FieldSession/OfflineFlow，计划停止仍可failed/cancelled，不伪造七套完成。
- [x] GREEN：新套和CpuPackage/CpuWork/CpuBaseline/FieldPackage等相关精确PS回归，无真实设备。

## Task 4: 集成、审查与交付

- [x] 新gmp绑定CPU/历史/App宿主；Tests/CPU/Host/App必要Release构建及部署摘要核对，旧目录不覆盖。
- [x] 纯文件历史CLI验证旧真实记录兼容，不读硬件；新旧精确回归最终通过。
- [x] 一次独立全变更检查：0 Critical / 0 Important / 0 Minor，没有新增修正或第二轮审查。
- [x] 更新根AGENTS/README和涉及目录README，保留旧字节；终核保护清单、实际写入清单与链接。

用户已授权整轮离线实施，执行方法由主代理整合+单独采集子任务确定，不因计划落盘再次请求许可。正式新包/基准和现场范围属后续交付，不在本轮执行。

交付状态（2026-12-06）：78个不同C#精确用例、10组92项PS及四项目Release通过；部署746/22/4组一致，旧真实历史纯文件检查allowed=true。20,124保护项仅19项计划内变化；完整依据及实机未验边界见[本轮报告](../../../.tools/gcu-monster-probe-20261206/result-report.md)。
