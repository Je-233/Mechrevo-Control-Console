# 后台功耗控制接入 CPU 测量：离线设计

日期：2026-12-04。状态：用户确认后的离线实现、定向验证和R1—R4修复复审已完成。新包仅prepared，当前旧07a35393历史阻止保持；最终实现与证据见[最终报告](../../../.tools/gcu-cpu-integration-20261204/result-report.md)。下文保留设计时依据；本文不包含新的现场运行许可。

## 目标与范围

在不打开或跳转官方控制台的前提下，把现有后台 GCU 75 W 设置和条件恢复接到既有 Blender CPU 测量。第一阶段交付独立内部诊断入口：游戏模式、Profile 索引0、80/80/165 → 75/80/165 → 80/80/165 W，4轮预热＋3轮计分，每轮 monster、junkshop、classroom。正常取消必须先结束负载和资源清理，再判断能否恢复。

本阶段不接主窗口的自动启动按钮、不自动转 GPU、不做多档扫描或推荐；正式 IHardwareSession 仍不可用。保留原 UIA 入口与旧记录的判定，不把后台状态伪造成 Window。仅计划后续必要的历史阻止逻辑接线。

当前工程是 WinUI3/C# 性能测算模块：src 为产品，tests 为回归，.tools 为校准与诊断工具，docs 为设计，outputs 为既有产品原件。所有自写文件、临时目录和子进程环境限当前 D 盘工程，main 上不提交、不推送、不删除或迁走旧文件。

## 已知依据

- [最近一次无负载报告](../../../.tools/gcu-pl1-control/acceptance-9f498f8663c24145a3757ce5ed7596fc/README.md)：四组服务前后缓存、固定档案、固件分别观察到80→75→75→80，75/80各一次，正常退出。固定Wait为30秒；观察组间时间含额外查询，不等于纯Wait精确时长。该包与单次许可均已消耗。
- [后台工具](../../../.tools/gcu-pl1-control/README.md)已有持续连接、完整档案比较、身份核对、单次发送、条件恢复和证据保存。OfflineFlow.ps1:112目前固定调用Wait 30，尚未接负载。
- gcu-readonly-state/MqttStatus.ps1:18的CONNECT声明keepalive=60秒；gcu-pl1-control/PersistentMqtt.ps1当前不处理PINGREQ/PINGRESP，只在30秒等待中收消息。不能把同步长负载塞进Wait。
- [现有设置证据](../../../src/PerformanceTuner.Core/GamePl1SettingsEvidence.cs)和[CPU→GPU判定](../../../src/PerformanceTuner.Core/CpuGpuMeasurement.cs)依赖真实Window身份。后台结果不能直接成为GamePl1Result或旧恢复凭据。
- [Blender入口](../../../.tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCaptureEntry.cs)的RunGaming75复用RunValidated和CollectCoreAsync。普通--capture-blender-cpu-stage即使指定Gaming/75/score-clock仍不是Gaming75专用策略。
- [现有进程管理](../../../.tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataProcess.cs)等待根进程和Job活动进程数归零；[采集器](../../../.tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCapture.cs)负责停止、清理及读取器关闭。尚无独立CleanupConfirmed输出，不能只凭exit code推断清理。

这些是源码和保存证据的离线核对，不表示本轮已验证当前硬件。

## 接法选择

| 接法 | 代价与边界 | 本方案选择 |
| --- | --- | --- |
| 保留PowerShell后台协调器，现有CPU校准器新增无界面、仅采集分支 | 复用已验收通信和采集；需明确进程间请求、取消、清理结果 | 推荐，作为本方案的工程选择 |
| 把全部GCU通信和档案比较移植到C#产品会话 | 需重新实现和验证协议、完整数值比较、来源和恢复，当前收益不足 | 留待产品化另议 |
| 在PowerShell同线程直接阻塞调用整轮采集 | 长时间不能收消息、保活或响应停止，现有60秒keepalive无法满足 | 不采用 |

选择理由是最大程度复用既有实现。用户已明确不通过官方窗口调节；技术承载方式由本方案提出，尚未称作用户逐项批准。

## 组件和接口

1. PowerShell仍唯一拥有GCU连接和75/80设置权；CPU工作进程不连接GCU、不切档、不写功耗、不运行GPU。
2. 在现有CPU校准器Program.cs增加固定参数分支，调用新增的RunGcuGaming75Diagnostic；与RunGaming75共用RunValidated → CollectCoreAsync(Gaming75)，不用普通Reference入口。复用已经固定的离线启动器、计分诊断版BVH2、三场景资源及摘要校验。
3. 新增BlenderGcuDiagnostic.cs承载请求、来源关联、工作进程结果及CLI。只增加实际需要的接口，不新增插件框架或通用任务调度器。
4. 后台协调器扩展可选Work回调，旧无负载Wait仍按30秒工作。Work接收逐条观察回调；观察无效、冲突、取消或记录失败时立即要求停止工作进程。回调结束后返回独立清理结论，不能在异常路径直接越过负载进入恢复。

拟定工作进程命令：

```text
--capture-gcu-gaming75 <request.json绝对路径> <requestSha256>
```

request.json仅在本轮results/<RunId:N>/内，包含schemaVersion=1、RunId、独立CaptureId、parentPid、固定package摘要、Applied阶段文件相对路径及摘要、InputKind。固定Gaming/75/ScoreClock来自代码，不暴露可任填的模式/功耗选项。父进程先建立按RunId命名的停止事件，再启动子进程；子进程沿用现有助手的父进程退出与停止事件转CancellationToken模式。命令分支在任何采集或传感器初始化前校验请求及目录；缺失、重复编号、根外路径、摘要不符均拒绝。

BlenderCpuStageContext新增可选DiagnosticSource，仅保存kind=gcu_service_diagnostic、RunId及Applied证据路径/摘要。SettingsEvidence=null，旧ControlVerified=false、FormalEligible=false、ActualAverageClockMHz=null保持。来源关联不代表服务缓存新鲜性或全程75W连续读回。旧记录缺新字段仍可读取，后台诊断来源不能满足旧UIA验证条件。

## 正常流程与取消

```mermaid
flowchart TD
  A[核对固定包与全部恢复历史] --> B[保存启动记录与本轮基线]
  B --> C[一次设置75 W并取得Applied组]
  C --> D[启动CPU工作进程]
  D --> E[父进程收状态和保活 子进程采集及温控]
  E --> F[正常完成或请求停止]
  F --> G[负载退出与读取器清理有据]
  G --> H[BeforeRestore重新观察]
  H --> I[满足条件才一次恢复80 W]
  I --> J[Restored观察 关闭连接 保存最终结果]
```

- 基线、Applied的组内顺序沿用identityBefore → 服务查询 → 两个固定档案快照 → 固件读取及关闭 → 服务查询 → identityAfter。基线为80/80/165、Applied为75/80/165且其他字段稳定才启动CPU。
- CPU期间只收服务消息，不增加周期性固件读取或GETSTATUS；收到的报告标serviceOnly，不能冒充新的档案/固件观察。非PL1变化按旧规则锁存；完整有效报告中PL1不为75也停止CPU并保留原因，仍由恢复前完整观察决定恢复，不自动补发75。
- 本轮cancel.request锁存后父进程发停止事件，继续收消息/保活和等待；子进程先停止负载并完成清理。已收到的冲突不会因后来消息恢复正常而消失。恢复阶段不再次接受取消来跳过收尾。
- CPU工作进程尚未启动且父进程已明确确认没有创建它，可以直接进入条件恢复。启动已经发生、启动结果不明、工作进程未退出或清理不明时，均不能发80 W。
- 断线或保活失败时先通知工作进程停止；连接标faulted，不重连、不补发设置、不借新连接恢复。保存失败与清理/恢复分别报告。
- Ctrl+C、关闭包装窗口、强杀或断电不承诺恢复。工作进程观察到父进程退出后仍请求自身清理；缺收尾记录在下一次启动继续阻止设置。

## 长时间连接

CONNECT继续声明60秒。父进程唯一收发socket，工作进程独立运行；不在两个线程上抢读同一个连接。

新增单步收包逻辑：一个步骤总读预算最多100ms，分片可保留到下一步，不能每收一片重新给100ms而无限拖延；每步检查工作进程状态、取消和心跳。长负载不调用一次整轮阻塞Wait。

距最近一次出站MQTT控制包30秒时发一次PINGREQ（C0 00），等待PINGRESP（D0 00）的单调期限为25秒；期间照常收状态和响应取消，不重复发PING。状态消息不能代替PINGRESP。超时、EOF、畸形响应或通信错误使会话faulted。已挂起PING在进入下一次Query/Apply/Restore前由同一泵处理完；不能让PINGRESP被误认作设置确认或“意外尾帧”。

PING不消耗应用包号、不增加GETSTATUS/设置次数，trace白名单增加pingreq/receive_Pingresp。保活时间从实际出站包记录，与墙钟无关。软件调度和同步驱动读取不提供硬实时保证；阶段间阻塞导致断线仍按失败收尾，不宣称持续缓存新鲜性。

## 温控与清理

直接沿用Gaming75策略：4预热＋3计分，每套三个场景；首套起温>80°C拒绝，≥95°C立即停，≥90°C持续10秒停。目标检查50ms，样本年龄和游戏档检查间隔上限100ms。套内连续观察可跨场景，套间无样本不拼接。AC离线、未知或读取失败均停止。

准备和套间不是连续测温覆盖；同步读取必须返回后才能关闭读取器，不能承诺任何时刻都能100ms退出。不复制或改写一份温控循环，也不修改原阈值。

工作进程结果单独保存measurementCompleted、cancelled、cleanupConfirmed、cleanupErrors、manifestPath及摘要；测量失败也可能cleanupConfirmed=true。判定至少包括：

- 所有尝试启动的准备/渲染会话均有明确启动结论；已启动会话的Job活动进程数为0，Completion、终止和会话Dispose没有遗留清理错误。
- 采集线程已结束；已打开的DTS、EMI、原始计数器均有成功关闭记录。没有打开的资源用明确的“未打开”事实，不用缺少字段推断成功。
- 回调写工作进程结果发生在上述finally收尾之后。父进程还必须观察到这个工作进程确实退出，并检查结果的RunId/CaptureId、路径、摘要与本轮一致。
- 缺结果、字段未知、强杀、清理错误或非零Job数均不允许自动恢复。未结束时继续显示等待清理，不新加超时强杀策略。

按现有记录能够表达的实际启动/关闭事实计算清理；若某一打开/Dispose事实现在没有记录，只在拥有资源的现有位置补这一项证据，不建立第二套资源管理框架。

## 恢复判定

负载清理明确后才做BeforeRestore组，随后复用完整档案语义比较、MainOption摘要、身份和已观察冲突。

| 结果 | 动作 |
| --- | --- |
| 本轮未尝试75 W且无工作进程 | 不恢复，保存未写入结论 |
| BeforeRestore仍为75/80/165，完整非PL1状态与基线一致，无锁存冲突 | 最多发一次80 W，取得Restored完整组 |
| 已观察回到原80/80/165且无其他冲突 | 不再写80，标observed_original_without_restore；本轮仍未完整成功 |
| 模式/索引/Name/AMD/其他档案字段/MainOption或身份已变化 | 保留当前设置，不回写 |
| 清理、连接、档案或固件结果不明 | 不回写，保存未确认及阻止原因 |

整档恢复只证明已观察的磁盘语义与设置一致；服务可能整档保存并改内存Activated，GETSTATUS不能覆盖整个服务内存。无原子lease+expected，读前后检查不能消除最后一次读取到设置之间的竞争。本阶段不编辑官方JSON，不停止服务，不通过切档解决冲突。

## 证据、成绩和重启阻止

后台控制原件继续位于.tools/gcu-pl1-control/results/<RunId:N>/；Blender原件仍在.tools/blender/results/blender-cpu-stage-<CaptureId:N>/。新增cpu-request.json、cpu-worker-result.json、cpu-diagnostic.json，均独占创建；请求、Applied、manifest、工作结果、后台completion之间保存编号与SHA-256关联。部分失败原件保留；摘要不合则不能采纳。

cpu-diagnostic.json的schemaVersion=1、kind=gcu_cpu_diagnostic，包含InputKind、RunId/CaptureId、测量状态、清理结论、后台恢复观察和证据文件清单。仅完整七轮三场景、清理明确、后台恢复观察到原值、连接关闭及记录保存成功，才显示“内部CPU诊断完成”；这不生成GamePl1Result、旧CpuRecoveryReviewReceipt或正式推荐资格。

包装先检查所有既有历史；通过后才消耗本轮launch标记、独占创建并落盘“运行中”记录，再连接与设置。历史检查不能把自己刚创建的记录误当旧失败，也不提供通用跳过编号选项。App的并行读侧仍会把这条运行中记录视为阻止写入。实施时增加两个读侧衔接，作为第一场负载验收的必要条件：

1. 从当前CpuGpuMeasurementRunner/CpuGpuRecoveryReview提取纯文件历史读取到Core，保持原UIA判据和原回执逐run/摘要校验；现有App与新校准器只读历史分支复用同一实现。正式outputs/recovery仍用JsonStore.CheckRecoveryHistoryWithoutSourceAsync原入口。新诊断不能绕过任何未解决的旧历史。
2. 新后台历史读取器检查固定包launch/start记录、完成记录和关联证据；字段缺失、不可读、未收尾、清理不明或写后恢复不明均阻止下一次设置。既有无负载v1现场包按其原格式识别，只接受证据完整且恢复已观察的终态；offline_simulation不得凭自报标签解除真实运行门控。新App在启动及各个写入入口前也纳入新后台历史检查；正常的旧记录读取和只读复核仍可用。

新后台成功只解除其自身运行造成的阻止，不解除任何别的旧失败。v1/v2识别与纯读取校验写定向测试，拒绝未知格式。新工具不新增“忽略历史”选项，也不在本阶段实现后台失败解锁按钮；发生未确认后先保留证据，另定只读复核范围。

## 分步验收

先做纯数据/内存通信/模拟工作进程离线实现，步骤见[实施计划](../plans/2026-12-04-gcu-cpu-measurement-integration.md)。重点覆盖：长于60秒的虚拟负载持续保活、分片与心跳交错、取消后先清理再恢复、清理失败禁止恢复、状态冲突停止负载、结果串号/篡改/缺件、旧回执保持及新历史重启阻止。

离线测试仅使用注入的时钟、Transport、工作进程和采集替身；不执行真实CPU测试、不调用默认无过滤测试入口。构建输出使用新工程内目录，保留.build/rr和全部现场固定输入。

下一次现场必须另行固定包、确认单次4+3负载和温控、收尾/取消方式，以及官方服务可能保存C盘档案/日志的范围。此前无负载许可不继承；也不因为离线通过自动安排无负载或完整负载重跑。后续GPU接入要等本阶段证据和正式来源契约另行设计。

## 本轮文档核验

独立代理核对Blender复用链路，另一名独立代理完成设计及计划审查，结论为无影响实施的重要未决问题。审查覆盖后台来源隔离、长期收包/心跳、失败与清理分离、条件恢复和新旧历史关联；不是实现验收。主代理补明普通失败但清理成功仍可恢复，以及历史检查先于本轮启动记录的顺序。

两份新文档的9条相对链接均可解析。333项旧文件、22项固定输入及18项现场原件按既有清单重新核对，摘要全部一致；main仍为bc43e23e91e3658210af1c9e55b96560517e5389，src/tests没有Git差异。工具为CodeGraph符号核对、PowerShell/rg/Git只读检查、apply_patch文档写入及两个先后运行的子代理；输出仅本设计、实施计划、根README/AGENTS及后台工具README。本轮未构建或运行测试、GUI/UAC、硬件、服务或负载。

