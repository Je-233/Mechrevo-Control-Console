# 固定60 W monster短诊断 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans for the main implementation; one explicitly authorized sidecar owns the disjoint PowerShell change set. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** 在原75 W短诊断旁新增固定60 W类型，贯通控制、身份、历史与条件80 W恢复，保留旧行为。

**Architecture:** PS从固定kind派生目标并传入既有会话；C#用受限诊断类型选择已有采集分支和清单验证。包schema3/request-worker-summary schema2保持，旧默认75，60不能进入共同成绩/GPU或借用旧独立恢复回执。

**Tech Stack:** PowerShell 7、C#/.NET 10、现有WinUI3部署和离线测试执行器。

**Spec:** [已确认设计](../specs/2026-12-06-monster-60w-comparison-design.md)。用户当前授权覆盖计划与离线实施，不再为普通步骤询问；现场单独准备。

## Global Constraints

- 公共kind为`cpu_gaming60_monster_probe_v1`，workload为`blender-cpu-5.2.0-monster-probe-60w-5s-v1`，新基准名`monster60-input-baseline.json`，精确开关`-Gaming60`。
- 基线/恢复80，60分支Applied60；PL2/PL4=80/165及全部非PL1字段保持；75旧分支保持。
- 5/20秒请求预算、80/95/90°C温控、50/100ms和250ms目标EMI保持；无GPU/七套成绩。
- 仅本D盘工作区写；不提交/推送/删除/建工作树，不运行真实设备、服务、GUI、UAC或负载，不正式Prepare或刷新基准。
- 构建g60、环境g60e全新；不得改旧产物。所有C#测试必须精确`--filter <Name>`，不运行默认总入口。
- 原独立恢复Source/Package不扩类型；60独立回执明确拒绝。

## Review Focus

1. 包kind60但scope75、request60但worker/manifest75应拒绝，不能仅各自属于合法集合（任务1/3）。
2. 不带Gaming60的旧入口和旧包语义必须75；60开关须穿过Verify和提权转交（任务2）。
3. 60档案规范表示为number:6e1；当前75不能当作60的Applied以恢复（任务2/3）。
4. 60提前错误trace也必须保持诊断kind和原游戏温控，不能回落旧85策略/三场景（任务1）。
5. 60恢复未知及拼接旧独立恢复回执仍阻止；共同ReadCpuAsync仍只收schema2（任务3）。

## Task 1: C#固定身份与采集接线（主代理）

**Files:** Core/GcuMonsterProbeManifest.cs；CPU校准目录的BlenderGcuDiagnostic.cs、BlenderOpenDataCaptureEntry.cs、BlenderOpenDataCapture.cs、BlenderCpuStage.cs、BlenderMonsterProbe.cs；tests的GcuMonsterProbeHistoryTests.cs、BlenderMonsterProbeTests.cs。

**Interfaces:** Core增加`GcuMonsterProbeKind { Gaming75, Gaming60 }`，`ParseKind(string)`及`Identity(kind)`返回固定kind/power/workload，`Read(JsonElement, kind=Gaming75)`按预期类型验证。RunGcuMonsterProbe可接收该受限类型；现有worker命令读取request.kind。manifest旧7参固定75，新9参尾部严格`--diagnostic-kind cpu_gaming60_monster_probe_v1`。

- [x] 写60清单CLI、worker请求、假采集mode/context行为用例；用现有API与字面新kind先产生语义失败，不以编译错误代替RED。
- [x] 新g60仅Restore/Build Tests并精确运行，保存RED输出。
- [x] 实施固定映射、追加Gaming60MonsterProbe（原数值5保持），贯通trace早期身份/温控和单monster分支，共用计时采样。
- [x] 精确运行新用例和既有monster/worker回归，确认GREEN。

## Task 2: PS固定入口与控制链（子代理，独占PS写范围）

**Files:** .tools/gcu-pl1-control中的Start-GcuMonsterProbe.ps1、Invoke-GcuMonsterProbe.ps1、CpuPackage.ps1、CpuWork.ps1、FieldSession.ps1、SessionRunner.ps1、OfflineFlow.ps1、ProfileSnapshot.ps1、PersistentMqtt.ps1及必要*.Tests.ps1。CpuPackage的活动构建绑定改g60；不改MeasurementHistory（主代理负责）。

**Interfaces:** `-Gaming60`贯穿Prepare/Verify/Run和普通包装；基准路由固定新名。内部参数取明确受限60/75，默认75；session Apply绑定该值，Restore始终80。CpuWork对60 manifest CLI追加上述两个尾参数，默认75不改。

- [x] 写假服务/档案/worker的固定60测试并运行RED，输出本轮ps/目录。
- [x] 贯通scope/请求/summary目标及kind，控制范围/完整档案比较/协议一次性操作不削弱；复用规范化接受60。
- [x] 覆盖80→60→60→80、已原80零写、清理未知不恢复、75冲突、开关与基准混搭拒绝；旧75/恢复用例回归。
- [x] 交付改动路径和红绿证据；不真实Prepare、不碰生产results，不调用C#测试或共用构建。

## Task 3: Core历史与共同入口隔离（主代理）

**Files:** src/PerformanceTuner.Core/GcuDiagnosticHistory.cs；tests/GcuMonsterProbeHistoryTests.cs。Recovery.cs保持原支持，仅在上游拒绝60独立采纳。

**Interfaces:** CheckPackage返回本包已验证的版本/ApplyPl1/可空ProbeKind，CheckRun/CheckCpu/CheckRecovery使用该事实；旧schema1/2仍75，schema3只允许两个固定身份。共同ReadCpuAsync保持version==2。

- [x] 合成磁盘原件fixture构造安全60、60/75混搭、未恢复60及旧回执，运行RED。
- [x] 最小传递内部已验证范围；BeforeApply与Applied/BeforeRestore核对本目标，基线/Restored80；summary/request/worker/manifest同kind。
- [x] 新旧历史定向GREEN，确认诊断不输出共同成绩/GPU，记录原件不迁写。

## Task 4: 集成、审查与交付（主代理）

**Files:** .tools/gcu-pl1-control/MeasurementHistory.ps1、src/PerformanceTuner.CpuControl.Windows/GcuCpuPackageHost.cs的活动g60绑定；本轮Verify.ps1/Build.props/Deployment-Audit.ps1及四说明。

- [x] 顺序Restore/Build Tests、CPU、Host、App Release，全部工程输出到g60，不并行构建共享obj。
- [x] 执行相关精确C#/PS用例，PS AST检查；实际部署22必需项、同组四DLL及文件清单；新reader纯文件旧历史检查。
- [x] PS代理结束后派新的独立限定审查代理；重要问题同轮修复并针对RED→GREEN，不无限复审。
- [x] 核对保护/新增产物/基准及包不变，四说明前置当前状态且保留before；交付报告与链接清单。

验证命令统一使用本轮Verify.ps1：`-Step Restore/Build -Project Tests/Cpu/Host/App`、`-Step Test -Cases <精确名称数组>`、`-Step Script -Cases <批准的离线组>`、`-Step History`。测试应返回每项1/1，构建应零错误警告；不能以只编译代替行为验证。

本计划已按设计自查：两个任务的接口契约为kind字符串、60专用manifest尾参数及新g60路径；PS/C#写范围不重叠。用户禁止提交/新工作树/删除覆盖技能默认流程；授权已包括本轮实现，因此不中途增加计划批准环节。

实施补充：Task2另需RunEvidence.ps1的固定Request集合支持60。两项完整会话/Field串联先因record:BeforeApply失败，主代理补一行后11/11通过。所有详细验证见本轮integration-followup.md，Task4唯一独立审查0 Critical/0 Important/0 Minor，已全文核对；验证、保护和说明交付完成。
