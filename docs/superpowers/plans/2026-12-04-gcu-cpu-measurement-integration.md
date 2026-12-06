# 后台功耗接入 CPU 内部诊断 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在现有后台PL1流程中运行固定75 W Blender诊断，停止与清理有据后再条件恢复，全程无需官方窗口。

**Architecture:** PowerShell单线程拥有GCU连接，既有CPU校准器以独立工作进程执行Gaming75采集。新增后台诊断来源和清理结果，复用现有温控与只读历史判据；第一阶段不接自动GPU或正式推荐。

**Tech Stack:** PowerShell 7.5+、Windows x64、C#/.NET 10，现有Blender离线资源及Windows Job，无新依赖。

**Spec:** [完整设计](../specs/2026-12-04-gcu-cpu-measurement-integration-design.md)。

离线实现、R1—R4修复及限定独立复审已完成；133个不同C#精确用例、17套186项PS回归、3项跨语言模拟通过，三份Release构建均0警告错误。新包仅prepared、当前07a35393旧历史阻止保持。最终状态及实际日志见[交付报告](../../../.tools/gcu-cpu-integration-20261204/result-report.md)，未运行现场。

## Global Constraints

- 只写当前D盘主工程；main不提交推送、不新工作树、不删旧文件；含主代理最多3并发。
- 不打开/跳转官方控制台；仅固定游戏Profile索引0，75/80 W各最多一次。
- 4预热＋3计分、monster/junkshop/classroom；起温>80°C拒绝、≥95°C停、≥90°C连续10秒停。
- CONNECT keepalive=60秒；无出站包30秒发PINGREQ；25秒响应期限；父进程每步读预算总计≤100ms。
- 同步读取不可抢断；不保证硬实时、不增加清理超时强杀策略。
- 新来源不伪造Window，旧ControlVerified及全部正式标志保持原语义；后台诊断FormalEligible=false。
- 不运行当前设备、服务、凭据、固件、GUI/UAC或负载；仅模拟与离线构建。以实际获准范围另定现场包。

## Review Focus

- 长时间无状态消息或慢分片：仍检查取消和保活，超时不重连（任务1）。
- 工作进程非零退出但已清理，与退出0却缺清理证据：分别处理（任务2、3）。
- Applied后取消、等待收尾时冲突或记录失败：先清理，不丢失冲突，不无条件恢复（任务3）。
- 另一轮文件、旧成功回执、模拟标签不能解除本轮真实历史阻止（任务4）。
- 新工作进程和旧无负载包装误用同一准备包：拒绝运行，不把旧30秒许可升级成负载（任务5）。

## 文件责任

| 位置 | 计划改动 |
| --- | --- |
| .tools/gcu-pl1-control/PersistentMqtt.ps1、RunEvidence.ps1 | 单步收包、PING、trace白名单；保留旧协议路径 |
| 同目录OfflineFlow.ps1、SessionRunner.ps1、新CpuWork.ps1 | 可选工作阶段、工作进程适配、清理后的恢复门槛 |
| CPU校准器BlenderGcuDiagnostic.cs、Program.cs、BlenderOpenDataCaptureEntry.cs、BlenderCpuStage.cs | 显式仅采集分支、独立来源、请求及清理结果 |
| CPU校准器BlenderOpenDataCapture.cs、BlenderCpuStageReport.cs | 仅补必要清理事实与来源显示，保留采集策略 |
| src/PerformanceTuner.Core/CpuGpuHistoryReader.cs、GcuDiagnosticHistory.cs | 共享旧纯读取判据及新后台历史读取 |
| src/PerformanceTuner.App/CpuGpuMeasurementRunner.cs、CpuGpuRecoveryReview.cs、MainViewModel.cs/MainViewModel.CpuGpu.cs | 委托共享读取，启动/写前纳入新历史阻止 |
| .tools/gcu-pl1-control/CpuPackage.ps1、Invoke-GcuCpuDiagnostic.ps1 | 独立负载准备清单和默认help入口，旧包不变 |
| tests及.tools/gcu-pl1-control/*.Tests.ps1 | 新分支精确离线用例，复用旧回归 |
| .tools/gcu-cpu-integration-20261204/Verify.ps1、Build.props、README.md | 复用既有构建包装结构，新的构建/测试证据目录 |

表中计划文件现已实现；本文中的源码路径均相对工程根。下列接口描述保留原计划意图，当前签名和已执行步骤以源码、任务报告与最终证据为准。

## 任务1：长连接在负载期间持续收包和保活

**接口：** 新增Receive-GcuSessionStep($Session,[int]$PollMilliseconds=100)，返回0或多条已解析帧；由同一父线程调用。既有Open/Invoke/Close接口保留。每步保留分片，PING状态存session，返回状态帧继续沿用当前投影。

- [x] 在PersistentMqtt.Tests.ps1增加LongWorkKeepsAlive、FragmentedReadDoesNotStarveCancel、PingTimeoutFaultsWithoutReconnect、PingResponseInterleavesWithStatus、PendingPingBeforeQuery五个虚拟时钟用例。断言C0 00/D0 00、30/25秒阈值、100ms总步预算、无新增GETSTATUS/重发设置。
- [x] 运行这些新增用例观察失败，记录缺少接口/行为的准确失败。
- [x] 在PersistentMqtt.ps1实现上述接口及合法PINGRESP解析，接入旧等待和操作前的pending PING处理；扩展RunEvidence协议白名单，不改变QoS2包号与一次设置约束。
- [x] 执行现有Verify.ps1中的协议、证据和会话套件；新用例与旧30秒路径均通过。模拟无需真实等待60秒。

## 任务2：只运行CPU负载的工作进程

**接口：** 在校准器内新增RunGcuGaming75Diagnostic(Guid runId, Guid captureId, GcuDiagnosticSource source, Action<BlenderOpenDataCaptureTrace,string?> completed, CancellationToken stop)，返回int；调用现有RunValidated/CollectCoreAsync并显式传Gaming75。新增BlenderGcuDiagnostic.RunCommandAsync(string[] args)，非本命令返回null，匹配则返回Task<int?>。

**数据：** GcuDiagnosticSource(kind,RunId,evidenceRelativePath,evidenceSha256)为纯关联；请求/工作结果字段按设计文档。cpu-worker-result.json必须在外层清理后独占保存。CleanupConfirmed必须以资源实际启动/打开/结束/关闭事实推导。

- [x] 新增tests/PerformanceTuner.Core.Tests/BlenderGcuDiagnosticTests.cs并注册精确测试名：GcuCpuUsesGaming75WithoutWindow、GcuCpuRejectsRequestMismatch、GcuCpuCancellationWaitsForCleanup、GcuCpuCleanupDistinguishesNotOpenedAndUnknown、GcuCpuSourceDoesNotVerifyLegacyControl。
- [x] 以模拟capture、父退出/停止信号和资源关闭结果写失败测试：4+3、Gaming75、ScoreClock=true；SettingsEvidence=null；错误请求在采集回调前拒绝；未知清理不得确认。
- [x] 加入CLI分支和上述入口；只复制现有助手“父退出/命名事件→取消”这一小段接线，不调用OfficialGamePl1Window或GamePl1Control。
- [x] 如原trace不能区分资源未打开和关闭未知，在原资源拥有处加必要事实；不改现有终止/排空/关闭顺序。
- [x] 只读报告显示独立诊断来源和清理结果；缺新字段的旧manifest兼容，后台来源不能通过原UIA ControlVerified。
- [x] 离线构建Tests及校准器，精确运行新增用例与下列旧用例，不用无过滤入口：

```text
BlenderGaming75KeepsStartingTemperatureBoundary
BlenderGaming75StopsAt95InAllThreeChecks
BlenderGaming75Sustained90StopsAtTenSeconds
BlenderGaming75DoesNotCombineUnobservedSuiteGap
BlenderGaming75SafetyFailuresTakePriority
BlenderGaming75PreservesCleanupFailure
BlenderCaptureWaitsForInFlightReadBeforeClosingReaders
BlenderCaptureIssuesKillOnWorkerBeforeDrainAndOuterClose
BlenderCpuStageRequiresGaming75SettingsEvidence
BlenderCpuStageReportKeepsMissingSettingsEvidenceCompatible
```

## 任务3：工作阶段与条件恢复接线

**接口：** OfflineFlow边界可选Work([scriptblock]$ObserveDuringWork)。回调输入单条serviceOnly观察，返回是否允许继续；Work返回started、settled、cleanupConfirmed、measurementCompleted、cancelled、errors及本轮worker结果引用。未提供Work时沿用Wait30；入口只校验一次回调结构。

**负责文件：** OfflineFlow.ps1、SessionRunner.ps1、CpuWork.ps1、RunEvidence.ps1，以及CpuWork.Tests.ps1/SessionRunner.Tests.ps1。

- [x] 新增模拟用例WorkCleanupPrecedesRestore、CancelledWorkStillDrains、ExitedWithoutCleanupDoesNotRestore、StartUncertainDoesNotRestore、WorkConflictStopsAndLatches、Pl1DriftStopsWithoutReapply、EvidenceFailureStopsWork、SocketFailureCancelsWithoutReconnect。
- [x] 先运行失败测试，断言完整事件顺序Applied→Start→Stop/Finish→Cleanup→WorkerExit→BeforeRestore→Restore；清理不明、连接失效或锁存冲突时Restore调用数为0。仅测量失败或正常取消且清理已确认时，仍允许符合条件的一次恢复。
- [x] CpuWork.ps1按request路径和摘要启动校准器，创建停止事件，循环执行任务1单步泵并检查工作进程；读取器所有权留子进程。stdout/stderr直接落本轮D盘文件或持续排空，不能管道塞满阻塞退出。
- [x] 后台状态逐条交原冲突判断；无效消息/PL1偏离75/非PL1冲突/取消/日志失败触发停止，继续泵至工作进程收尾。会话faulted时不继续网络操作，但仍等工作进程清理。
- [x] 只在未启动明确或本轮退出且清理确认时进入原恢复判断；异常不能由finally无条件发80。
- [x] 保存cpu-diagnostic.json及关联摘要，统一最终成功条件；模拟来源不能产生真实完成标签。重跑旧无负载流程回归，保持其证据格式兼容。

## 任务4：新旧历史均阻止未知恢复，来源不混用

**接口：** 将现有纯文件读取/回执验证提取为Core.CpuGpuHistoryReader，提供ReadAsync(Guid,CancellationToken)与CheckAsync(CancellationToken)，由构造函数固定workspaceRoot；App原方法委托它，复核写操作仍在原App类。新增GcuDiagnosticHistory.CheckAsync(string workspaceRoot,CancellationToken)，只读新后台包/运行与原件。

**调用：** 校准器增加--check-measurement-history只读分支，组合共享旧CPU/GPU读取、JsonStore.CheckRecoveryHistoryWithoutSourceAsync与新后台历史，输出结构化阻止原因；父包装在建立真实连接前执行。App启动及每个写入入口在原历史检查旁纳入新检查，只读加载/复核保留。

- [x] 新增GcuDiagnosticHistoryTests.cs：GcuHistoryBlocksMissingCompletion、GcuHistoryBlocksUnknownCleanup、GcuHistoryBindsRunAndHashes、GcuHistoryRejectsSimulationForFieldRun、GcuHistoryReadsCompletedNoLoadV1、GcuHistoryPreservesLegacyReceiptRules。
- [x] 用工程内合成文件验证：新旧任一未确认均阻止；新成功不能替别轮解锁；未启动准备包与已消费launch标记区分；未知版本/损坏记录拒绝。任务4新增10项首次运行直接通过，未单独运行实现前红灯；不补造先失败的证据，实际时序见task-4-report.md。旧UI fixture的7项失败已通过隔离workspace修复并保留日志。
- [x] 提取时保留原严格JSON选项、路径/编号绑定、原CPU原件一致性、收据request/attempt摘要和UIA原值判据；不改旧失败文件。
- [x] 新后台读取按设计检查包launch/start、完成原件和引用摘要，支持现有无负载v1及新CPU格式；不能仅信任总结里的布尔值。
- [x] 运行原CpuGpuMeasurementTests、CpuRecoveryReviewTests、CpuGpuViewModelTests相关精确用例，以及新历史测试；模拟启动/写前阻止，新只读CLI对合成数据不触碰设备。
- [x] 审查启动及8类写入入口调用点，避免只在启动查一次而会话中新增失败仍可写；不修改正式IHardwareSession或旧恢复收据格式。

## 任务5：独立准备包、离线整体验证和交接

**接口：** Invoke-GcuCpuDiagnostic.ps1默认help；-Prepare仅固定工程内脚本/校准器/所需DLL/启动器与计分资源身份，包含scope=cpu_gaming75_4w3s及schemaVersion。显式运行以新包编号和摘要绑定；旧no-load包不能选到CPU分支。

- [x] 新增CpuPackage.Tests.ps1覆盖默认help零边界调用、准备模式零设备调用、旧包拒绝、摘要变化拒绝、重复启动拒绝、历史拒绝先于连接、失败结果保留。
- [x] CpuPackage.ps1复用现有独占包/launch标记与D盘环境规则；先查所有既有历史，通过后才创建本轮launch/运行中记录，再连接设置，避免自阻止，不提供跳过历史开关。CPU资源及完整Blender安装依赖/资源纳入新包，不改旧包及.build/rr。PS启动子进程隐藏窗口，不自动请求UAC、开官方UI或重试。
- [x] 在.tools/gcu-cpu-integration-20261204复用旧Verify.ps1/Build.props的离线构建与精确过滤方式，输出改为.build/gci、环境.build/gcie；新增包装只开放明确离线用例。不覆盖旧构建。
- [x] 使用工程内依赖构建Tests、校准器及App；分层模拟与跨语言集成覆盖长时间保活、取消、温停/AC替身、清理失败、冲突、恢复失败、记录失败和历史阻止。未运行真实负载/取消/重启验收。命令入口为：

```powershell
& .\.tools\gcu-cpu-integration-20261204\Verify.ps1 -Step Build -Project Tests
& .\.tools\gcu-cpu-integration-20261204\Verify.ps1 -Step Build -Project App
& .\.tools\gcu-cpu-integration-20261204\Verify.ps1 -Step Test -Cases GcuCpuUsesGaming75WithoutWindow
& .\.tools\gcu-pl1-control\Verify.ps1
```

- [x] 独立审查上述源码、结果边界与包范围；核对旧源码未授权区域、产物和历史原件，更新根AGENTS/README与工具README。实际测试名/数量/日志在最终验证清单中，本计划不充当通过证据。
- [x] 输出可审阅的新负载包范围与未验证事项；按随后获准的离线实施运行一次Prepare，新包6eba6d12固定5,587项输入，未执行现场分支。当前旧07a35393历史仍阻止，不新增无负载验收或沿用旧许可。

## 计划自查

设计的来源隔离、长连接、温控复用、先清理后恢复、历史门控和独立负载包分别对应任务1–5。取消、异常及新旧记录兼容已按实际用例验证；计划名称与最终测试名称可能不同，以verification-final.json的精确名称/日志为准。实施沿用main和子代理分工，未新建工作树、提交或推送。下一步仅建议离线追溯07a35393记录来源并形成可审阅处理方案。

