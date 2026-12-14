# 完整CPU 60/75 W配对测量 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. 本工程最多主线程加一名限定代理；建议主线程按顺序实现、限定代理审阅，不为每个步骤启动新代理。

**Goal:** 以新的固定60/75 W完整类型运行单档CPU的4预热+3计分，保留完整成绩、原始能量和独立功率报告，为未来具名配对现场提供已离线验证的入口。

**Architecture:** 复用既有服务控制、条件恢复、score-clock三场景和历史原件校验。在包/worker/历史边界识别新完整类型，CPU专用前台只启动一档；周期EMI与现有套级/管道读取串行，功率证据独立于S1频率。设备时间语义未证时保存原始区间、同窗功耗未知，成绩和恢复分别验收。

**Tech Stack:** C#/.NET 10、Windows x64、WinUI3现有工程、PowerShell 7.5+、现有Blender 5.2.0 score-clock资产、EMI/DTS；不增加包、驱动或服务。

**Spec:** [已审阅设计](../specs/2026-12-11-gcu-cpu-60-75-full-pair-design.md)。本计划制定于2026-12-11；当前T1–T8已完成离线实现和交接。T8最终静态审阅Critical/Important/Minor均0；C#首轮154/158，四项原时限超时在代码和时限不变时复跑4/4，逐项最终均有通过证据，根因未定。PS94/94、九份AST及四目标隔离Release通过。分支codex/full-cpu-60-75-offline，HEAD仍为1538e59aadffab3aa0679fa2939d090f41a6b536；保留全部前阶段未提交依赖，不reset、commit或push。

当前实施证据：.tools/gcu-full-cpu-implementation-20261211/下的T8-result-report.md、T8-verification.json、T8-deployment-handoff.md及progress.md；T1–T7原报告和验证保留。勾选只覆盖对应离线实现/fixture验证，未部署、未正式Prepare、未新现场。

## Global Constraints

- 仅当前D盘工程写；旧包、现场原件、部署、指针、基准、固定引用路径原样保留。当前只制定计划；未来实施也只做模拟/fixture和独立构建，不部署、Prepare或进入现场。
- 新档位只接受60/75，游戏OperatingMode=1、索引0、Mode1_Profile1，基线/恢复80 W，PL2/PL4保持80/165 W。复用冲突检查，不争抢外部改动。
- 每档4套warmup+3套scoring，固定monster/junkshop/classroom；7套21次full，仅3套scoring进入summary。内部单样本预热另记，不算外层预热。
- 沿用首套前>80°C拒绝、瞬时≥95°C停止请求、每套≥90°C持续10秒停止请求；DTS目标50ms、最大年龄/间隔100ms。不新增70°C自动硬件门控或硬实时停机承诺。
- 拟议配对先60再75，各一次；首档完整验收/恢复/退出后连续空闲≥10分钟，必要时额外自然冷却≤20分钟；首原DTS均≤70°C且差≤3°C属于未来配对原件标准。失败/取消结束、不补跑。
- formalEligible=false；不启动GPU、不自动应用/推荐、不新加利用率或限制原因采集。有效MHz必须符合既有S1，否则null，不能用QPF/品牌名代替。
- 不重解释旧schema1/2/3、旧请求1/2、旧Monster类型或回执。新包和旧输入的摘要变化是预期失配，不偷偷刷新旧指针让其重新可运行。
- 测试一个进程只给一个精确`--filter <TestName>`，必须有`PASS <TestName>`和`1/1 passed.`；禁止无过滤、dotnet test、真实负载入口。所有环境/日志/fixture/缓存和构建在本工程，新fixture用唯一Guid。
- 不commit/push；技能中的默认提交步骤由当前用户规则覆盖。实施时沿用主线程加一名限定审阅者，无须新增执行方式选择流程。

## Review Focus

1. 新60类型被旧75入口、旧基准或旧CPU→GPU历史误接纳：T1/T3测试必须拒绝，不能因数值正好为75就跨类型。
2. 包、Applied、请求、manifest或恢复来源档位/身份混搭：T2/T3以单字段篡改证明在控制/投影前拒绝，未知恢复保持门禁。
3. EMI调用落窗但设备更新/缓存/时间映射没有证据：T6只能输出原始区间、同窗功耗null，不擦除本来完整的成绩。
4. 周期读与套/管道快照竞争，或取消后采样还读已关闭句柄：T5证明最大并发读取为1，先停采并排空、再关闭；清理未知不得记完整成功。
5. 前台取消/UAC拒绝或部分计分被当作完整配对并续档：T4/T7证明至多一次提权、首档失败不续、7套完整规则与指标缺失分开判。

## 文件职责和固定接口

以下为本计划作出的实施决定，不是当前已有符号。

| 单元 | 新增/修改文件 | 职责 |
| --- | --- | --- |
| 固定类型和包 | 新增src/PerformanceTuner.Core/GcuFullCpuContract.cs；修改.tools/gcu-pl1-control/CpuPackage.ps1 | 包v4的两个固定kind、scope与独立基准；保留旧默认入口 |
| 完整采集 | 修改.tools/gcu-pl1-control/CpuWork.ps1；.tools/main-measurement-2026-11-20/cpu-calibration/下BlenderGcuDiagnostic.cs、BlenderOpenDataCaptureEntry.cs、BlenderOpenDataCapture.cs | 请求/结果/总结v3，完整60/75分支、原计分及安全规则 |
| 原件和恢复 | 修改src/PerformanceTuner.Core/GcuDiagnosticHistory.cs、.Recovery.cs（仅确有新来源字段需要时）；.tools/gcu-pl1-control/RecoverySource.ps1；新增Core/GcuFullCpuReadResult.cs | 全局历史接纳新类型，新完整读取与旧75读取分开；新完整失败可被明确核验 |
| 单档前台 | 新增.tools/gcu-pl1-control/Invoke-GcuFullCpuMeasurement.ps1、Start-GcuFullCpuMeasurement.ps1 | 普通权限Verify、一次隐藏UAC、取消转交、等待完整退出；无第二档循环 |
| 能量与独立投影 | T5/T6指定的采样/纯计算文件，修改采集trace、清单读取和报告接线 | 原始序列、语义状态、覆盖和功率，与旧ClockEvidence属性分开 |
| 配对报告 | 新增src/PerformanceTuner.Core/GcuFullCpuPairReport.cs；修改BlenderGcuDiagnostic.cs的只文件命令分派 | 对两档原件分层验收、逐场景/总分差值和指标未知说明 |
| 离线验证 | 新增.tools/gcu-full-cpu-implementation-20261211/的Environment.ps1、Build.ps1、Run-Tests.ps1、TestIsolation.targets、README.md；新测试见各任务 | 隔离环境/fixtures、精确白名单、独立Release和交付证据；执行时创建 |

Core固定类型：`enum GcuFullCpuKind { Gaming60, Gaming75 }`；`record GcuFullCpuIdentity(GcuFullCpuKind Kind, string KindName, int Power, string Workload)`；`GcuFullCpuContract.Identify(string kind)`、`ForPower(int power)`和`ReadPackage(JsonElement package, Guid expectedPackageId)`返回该identity。边界校验一次，内部传类型，禁止每层重新猜档位。

| 项目 | 新60 | 新75 |
| --- | --- | --- |
| 包schema/kind | 4 / cpu_gaming60_4w3s_v1 | 4 / cpu_gaming75_4w3s_v1 |
| workload | blender-cpu-5.2.0-full-60w-4w3s-v1 | blender-cpu-5.2.0-full-75w-4w3s-v1 |
| 独立基准指针（将来准备时创建） | full60-input-baseline.json | full75-input-baseline.json |
| CPU请求/worker/总结 | schemaVersion=3，measurementKind=对应kind；其他原身份/摘要/清理字段保留 | 同左 |
| worker/清单验证flag | --capture-gcu-full-cpu / --validate-gcu-full-cpu-manifest，验证参数尾部--measurement-kind KIND | 同左 |

新包scope固定kind、operatingMode=1、profileIndex=0、applyPl1=60/75、restorePl1=80、warmups=4、scoring=3、scenes三项固定顺序、energyIntervalMilliseconds=250、load=true、openOfficialUi=false、serviceMaySaveOfficialProfileAndLogs=true、formalEligible=false。沿用当前温控策略，不引入Monster的5/20秒预算。包输入清单须包含两个新前台脚本及新生产依赖；PS参数`-FullMeasurement`与`-MonsterProbe`互斥，`-Gaming60`只能与其中一种组合，原75默认行为保持。

清单顶层schema1保持，新增可选完整测量身份及能量子对象各自版本化；旧数据缺新对象表示未知。请求/结果/总结的v3全部绑定measurementKind；控制completion本体和worker-started.once沿用旧schema/语义，不把所有版本一律加1。恢复包/source继续schema2并显式appliedPl1，来源解析显式接受包v4和CPU v3，不放宽旧来源。

## 执行与验证约定

执行期工作目录使用当前原路径，含不可见字符。`.build/fcp/Build.props`独立导入根Directory.Build.props并覆盖obj/bin/extensions路径；`.build/fcpe/`保存Environment.ps1重定向的TEMP/TMP/APPDATA/LOCALAPPDATA/USERPROFILE/DOTNET_CLI_HOME/NUGET与XDG等环境。复用d75已验证的离线构建形状，改为fcp/fcpe，不重写旧构建。

`Build.ps1 -Target Tests|Cpu|Host|App -Label LABEL`仅离线restore（.tools/build-environment/NuGet.Offline.Config及.packages，不联网）后Release build。`Run-Tests.ps1 -Label LABEL -Names NAME1,NAME2`从本计划白名单逐项调用工程dotnet和`.build/fcp/bin/PerformanceTuner.Core.Tests/Release/net10.0/PerformanceTuner.Core.Tests.dll --filter NAME`，检查exit0及两条成功文本。缺缓存报具体缺项，不联网补包。新采样源码需在Tests.csproj显式Compile Include；新Cases须接入Program.cs。

旧测试可能硬编码fixture根；执行前按TestIsolation.targets既有模式将**本次确实要运行的**旧类复制到任务目录isolated-tests，仅改其fixture根为任务fixtures/唯一Guid并核对差分，不改生产测试语义、不复用旧输出。新测试使用注入时钟、模拟session/reader/提权delegate；不调用真实Open、Start、服务、设备或UAC。

各任务通用循环：先写指定断言的失败用例，构建并用精确过滤记录预期失败；最小实现后同过滤通过，再运行该任务列出的相邻回归；每步记录日志和摘要。不存在的生产类型可先加最小签名以便用例编译，不能把编译失败当成行为红灯。本轮文档阶段没有执行这些步骤。

执行期通用命令（先在T1创建相应脚本；当前计划编制不运行）：

```powershell
. ./.tools/gcu-full-cpu-implementation-20261211/Environment.ps1
& ./.tools/gcu-full-cpu-implementation-20261211/Build.ps1 -Target Tests -Label T1-red
& ./.tools/gcu-full-cpu-implementation-20261211/Run-Tests.ps1 -Label T1-red -Names GcuFullCpuContractPinsTwoKinds
# 实现后，同一条精确Names命令改Label为T1-green；多用例由脚本逐个进程执行。
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -NonInteractive -File ./.tools/gcu-pl1-control/FullCpuPackage.Tests.ps1
```

Build预期exit0、0错误/0警告；红灯应是该用例断言失败，绿灯为exit0、PASS和1/1。PowerShell每套返回exit0且其Check断言无失败，不能只看脚本“已启动”。旧PS套如含固定fixture根，先在执行期副本只改fixture根并核源diff再以该副本路径执行，保留其相对生产源码引用。

### T1：固定完整类型、包与独立基准边界

**Files:** GcuFullCpuContract.cs、CpuPackage.ps1；新tests/PerformanceTuner.Core.Tests/GcuFullCpuContractTests.cs及.tools/gcu-pl1-control/FullCpuPackage.Tests.ps1。离线环境/白名单/Program.cs注册并入本任务。

**Interfaces:** 产出上述GcuFullCpuIdentity和三个方法；新增`Get-GcuFullCpuScope([ValidateSet(60,75)][int]$Pl1)`。现有New/Read/Test/Invoke-GcuPreparedCpuPackage追加`[switch]$FullMeasurement`，kind/power由选定类型固定；Test-GcuCpuAppBaseline为新类型选择两个新基准，不回落旧指针。

- [x] 写并注册`GcuFullCpuContractPinsTwoKinds`（60/75映射及全部scope常量），`GcuFullCpuContractRejectsMixedLegacyAndPower`（65/旧schema改60/未知kind/额外错误scope拒绝），精确运行记录红灯。
- [x] 实现Core合同及PS新包分支、runtime/有序files原字节摘要核对；FullCpuPackage.Tests.ps1模拟Get-GcuCpuPackageFiles和基准，只在任务fixtures建包，证明新60/75均可Prepare/Verify且不执行控制；错基准、相同candidate/baseline ID、错运行时和输入摘要拒绝。
- [x] 将两个新生产前台脚本和新依赖加入files收集，PS测试可先用固定占位字节作为fixture；后续实现替换为实脚本。不创建正式基准或candidate，不更新旧指针。
- [x] 精确两例及FullCpuPackage.Tests.ps1通过；复跑CpuPackage.Tests.ps1、CpuBaseline.Tests.ps1模拟用例。记录新包在旧默认读取中拒绝、旧75/Monster路径仍保持原义。

### T2：请求、worker、完整60/75采集贯通

**Files:** CpuWork.ps1、CpuPackage.ps1中的Invoke-GcuNativeCpuPackage/Complete-GcuCpuDiagnostic；BlenderGcuDiagnostic.cs、BlenderOpenDataCaptureEntry.cs、BlenderOpenDataCapture.cs、BlenderCpuStage.cs；新增tests/PerformanceTuner.Core.Tests/BlenderFullCpuTests.cs和.tools/gcu-pl1-control/FullCpuWorker.Tests.ps1。

**Interfaces:** `GcuCpuRequest`新增可序列化`string? MeasurementKind`及内部已解析`GcuFullCpuKind? FullKind`。新增`RunGcuFullDiagnostic(Guid runId, Guid captureId, GcuDiagnosticSource source, GcuFullCpuKind kind, Action<BlenderOpenDataCaptureTrace,string?>? completed, CancellationToken token) : int`，采用旧入口已有的模拟runtime/session注入方式。`BlenderCaptureMode.GcuFull`复用7套循环；旧Gaming75/Monster分支不改负载身份。

- [x] 新用例`GcuFullCpuRequestBindsAppliedAndKind`（60/75正例；Applied/请求/包/Run/Capture/hash任一错拒绝）、`GcuFullCpuCaptureKeepsSevenSuites`（7套phase/index、21个full、summary仅3计分）、`GcuFullCpuCannotBorrowMonsterBudgetSuccess`（begin_budget、取消或少场景不完整）先精确红灯。
- [x] 接schema3/measurementKind及新capture flag；Read-GcuCpuWorkerResult用新validate flag及kind核对，不借旧75验证器。Invoke-GcuNativeCpuPackage从已验证scope选择power并传FullMeasurement，复用既有session/condition restore。
- [x] 新stageContext仍scan、source=gcu_service_diagnostic、ControlVerified=false，RequestedPowerLimitW和workload来自identity；保留score-clock资产/时界、DTS、安全阈值和完整成绩规则。新summary3绑定kind，不升级hardwareVerified等标志。
- [x] 三例及FullCpuWorker.Tests.ps1精确/模拟通过；按白名单复跑既有GcuCpuManifestReaderBindsIdentityAndCompletion、SceneTimingPairsRepeatedCallsAndPreservesTheOfficialScore、ScoreClockChecksBracketsAndRenderBounds。停止时保留部分trace、清理/恢复，不把begin_budget视为完整成功。

### T3：全局历史、新完整读取和恢复来源

**Files:** GcuDiagnosticHistory.cs、Core/GcuFullCpuReadResult.cs；RecoverySource.ps1及其必要调用处；新增GcuFullCpuHistoryTests.cs、FullCpuRecovery.Tests.ps1。GcuDiagnosticHistory.Recovery.cs仅在实测fixture表明读取新字段必需时改，恢复包/source原schema2无需升级。

**Interfaces:** `record GcuFullCpuReadResult(GcuFullCpuIdentity Identity, string InputFingerprint, GcuCpuReadResult Cpu)`；`ReadFullCpuAsync(string root, Guid runId, string packageSha256, GcuFullCpuKind expectedKind, CancellationToken token) : Task<GcuFullCpuReadResult>`。复用内部核验核心，但现有ReadCpuAsync依旧只接旧完整75/schema2；新schema4不能进入原App CPU→GPU读取。输入指纹只取已验证有序(path,sha)及runtime三个按名称排序的字段；不含包ID/时间/power，也不按JSON字段排列比较。

- [x] 精确红灯`GcuFullCpuHistoryBindsV4WithoutChangingLegacyReader`（新两档通过新读取；旧读取拒绝v4；旧v2仍通过），`GcuFullCpuHistoryRejectsMixedOrIncompleteEvidence`（worker/summary3、kind/power/清单hash、部分成绩/cleanup未确认拒绝完整），`GcuFullCpuRecoveryKeepsOriginalFailure`（新失败只能安全恢复解除安全阻止，原failed/不完整成绩保持）。
- [x] 全局CheckPackage显式解析v4；CheckRun/CheckCpu贯穿FullKind与v3，核对新manifest工作负载、请求Applied和全原件摘要。未完整成绩但已安全恢复可保存失败；安全历史与成绩完整分开，不为功率未知增加安全门禁。
- [x] RecoverySource.ps1显式接受v4完整60/75、CPU3；既有未尝试恢复/写入后failed-unconfirmed/关闭和证据完整/80基线及Applied三路一致规则不变。FullCpuRecovery.Tests.ps1证明当前80零写、当前与Applied一致最多一次80、冲突零写、旧75回执不能代用；不发真实恢复。
- [x] 三例和PS恢复用例通过，再复跑GcuHistoryReadsCompletedNoLoadV1、GcuRecoveryHistoryAcceptsSchema2ForEverySourceKind、GcuRecoveryHistoryBindsAppliedPowerAndSchema；引用文件和旧失败保持。新完整读取无论频率/功率可用与否都不重标原件。

### T4：CPU单档前台与取消

**Files:** 新Invoke-GcuFullCpuMeasurement.ps1、Start-GcuFullCpuMeasurement.ps1和FullCpuEntry.Tests.ps1；CpuPackage.ps1补实文件收集。复用Start-GcuMonsterProbe的核验/隐藏RunAs/取消转交/完整WaitForExit形状，不扩成多档调度器。

**Interfaces:** Invoke入口Help默认零动作；Prepare/VerifyPrepared/RunPrepared参数集均需`-AppliedPl1 60|75`，Verify/Run绑定ExpectedSha256。Start需PackageId/ExpectedSha256/AppliedPl1，普通权限，写evidence/full-cpu-launch/<RunId:N>/的launch-intent.json、verification.json、exit.json；这些记录均绑定ID/hash/power/measurementKind及时点。

`Invoke-GcuFullCpuLaunch([Guid]$Id,[string]$Hash,[int]$AppliedPl1,[scriptblock]$Verify,[scriptblock]$Cancelled,[scriptblock]$Elevate)`便于纯模拟。cancel.request先在本次launch目录，results/started.once存在后至多转交一次，不预建results；正常等待后台清理/恢复退出，不能Kill/自动重试/自动续档。

- [x] FullCpuEntry.Tests.ps1注入delegates记录顺序，先红灯：Verify失败/UAC前取消时Elevate=0；成功时Verify→Elevate一次且传同ID/hash/kind；UAC拒绝/启动未知不重试；取消只写对应请求并等退出；不存在GPU或第二档调用。
- [x] 实现单档入口，Start-Process带`-WindowStyle Hidden`；Invoke的Run分支复用单次launch.once与历史前置，未用Run权限代替普通Verify。所有环境/日志重定向工程内，固定准确退出回执。
- [x] 精确PS模拟通过，AST解析两个入口无错误，默认Help用静态/注入方式证明不进入服务/设备；旧包装回归限定Monster60Entry.Tests.ps1（仅shim路径、fixture改为本任务唯一Guid）。README写明普通权限、一次UAC、正常取消和不得强杀。

### T5：完整模式原始能量采样

**Files:** 新Core/CpuScoreEnergyEvidence.cs、cpu-calibration/BlenderFullEnergySampler.cs、tests/PerformanceTuner.Core.Tests/BlenderFullEnergySamplerTests.cs；修改BlenderOpenDataCapture.cs、BlenderRenderCapture.cs和Tests.csproj/Program.cs。采样类不拥有EMI句柄；只在新GcuFull分支使用，旧Gaming75/Monster不改变。

**Interfaces:** `record CpuEnergySample(long Sequence, ulong? EnergyPwh, ulong? DeviceTime100Ns, long ReadStartedTimestamp, long ReadCompletedTimestamp, string? Error)`。同文件`CpuFullEnergyTrace`类的init字段为SchemaVersion=1、RunId/CaptureId(Guid)、Phase(string)/Index(int)、SourceId=`emi-v2/RAPL_Package0_PKG`、TimestampFrequency(long)、TargetIntervalMilliseconds=250、Samples(List<CpuEnergySample>)；可写SamplingStartedTimestamp/StoppedTimestamp(long?)、SamplingJoined(bool)、Issue(string?)。SourceId只是通道标识，不是时间语义证据。

`BlenderFullEnergySampler(EmiCpuPowerReader power, TimeProvider time, CpuFullEnergyTrace trace)`提供`ControlResult BeginWindow(out EmiCpuEnergyReading? reading)`、`HardwareResult<EmiCpuEnergyReading> ReadSnapshot()`、`HardwareResult<EmiCpuPowerWindow> EndWindow(out EmiCpuEnergyReading? reading)`、`void Start(CancellationToken token)`、`void StopAndDrain()`。只有周期读追加Samples；套/render端点留原位置。`BlenderOpenDataSuiteTrace.FullEnergy`可空；StartSuite在既有probe参数后追加`BlenderFullEnergySampler? fullEnergy=null`。

- [x] 红灯精确用例`FullEnergySamplerSerializesSuiteRenderAndPeriodicReads`（挂住一次周期读取再请求render/EndWindow，放行后maxActiveReads=1；推进模拟时间>20秒不触发Monster预算）、`FullEnergySamplerDrainsBeforeCloseAndKeepsCleanupFailureFatal`（排空前不Close，已进入读调用结束后才Joined并仅关闭一次；关闭抛错保持原清理门禁）、`FullEnergyReadFailureKeepsCompleteScoresAndRawSequence`（7套21场景端点正常、仅周期读失败→原样本空计数+错误码保留，完整成绩/summary仍通过，不能把新增周期错误写入trace.Errors）。
- [x] 实现一个顺序等待/读取任务；三个reader包装和周期调用共用一把门锁，只锁同步reader调用，不锁DTS检查/整场渲染。每样本保留实际QPC、能量、设备时间；失败只保留持锁后调用前后外包络和空计数/短错误码，不伪造reader内部时间。Sequence照常递增，不跨失败样本桥接。不另开reader/日志框架，不带入Monster停机预算。
- [x] 新完整套BeginWindow、render快照、EndWindow都经同一sampler；finally先禁新周期读、取消等待并排空，不能持门锁等任务；随后处理render pipe和EndWindow，最后捕获层Close。新增周期失败只使该能量流不完整，原端点/ACK/DTS/落盘/清理失败按既有硬失败处理，保留场景原成绩但不发布完整成功。沿用现有套超时和生命周期，不新增任意样本数上限。
- [x] 三例绿灯后复用现有ManifestBytes→pending/CreateNew→Flush→Move发布，FullEnergy只在suite内嵌一次，旧null字段不输出，文字索引不展开序列。新增序列化断言覆盖原样本、字段一次出现和旧缺字段读取；记录fixture新增字节数，不把估算当成生产性能。T8再核最大真实开销，当前不运行负载。

### T6：独立功率证据与语义降级

**Files:** 修改Core/CpuScoreEnergyEvidence.cs、CpuStageManifestReader.cs、GamePl1RunRecord.cs；新增Core/CpuScoreEnergyProjection.cs及tests/PerformanceTuner.Core.Tests/CpuScoreEnergyProjectionTests.cs；修改BlenderCpuStageReport.cs和Program.cs。与T3的来源校验共用已解析类型，不再另造来源解析器。

**Interfaces:** `CpuEnergyMappedInterval(long StartSequence, long EndSequence, long StartQpc, long EndQpc)`；`CpuScoreEnergyEvidence(BlenderScoreCall Call, BlenderScoreInterval ScoreWindow, string Status, string? Issue, int CandidateIntervalCount, int AcceptedIntervalCount, double? EnergyJ, double? DeviceSeconds, double? CoveredHostSeconds, double? HostEnvelopeSeconds, double? GapSeconds, double? CoverageRatio, double? AveragePackagePowerW, string? SemanticsEvidenceId)`两个record。

纯函数`CpuScoreEnergyProjection.Calculate(CpuFullEnergyTrace stream, BlenderScoreCall expectedCall, BlenderSceneScoreTiming? timing, IReadOnlyList<CpuEnergyMappedInterval>? mappedIntervals, string? semanticsEvidenceId) : CpuScoreEnergyEvidence?`。本次**生产调用固定传null映射/null语义ID**；仅纯fixture传显式已知映射及`fixture-not-device-proof`标签验证数学。禁止从manifest的true、路径存在、说明字符串或读取落窗生成可信映射，不创建通用认证插件/开关。没有已核score interval时返回null；有score而无语义时返回unknown_semantics。

- [x] 红灯精确用例`ScoreEnergyUnknownSemanticsRejectsFlagsAndKeepsScores`（调用落窗/主机设备秒相等/JSON宣称verified均不能启用生产功率，完整成绩保持）、`ScoreEnergyProjectionWeightsCoverageWithoutClippingOrBridging`（5秒窗，两段设备/映射秒1和2，ΔpWh=10000000000/40000000000→36/144J，总180J/3秒=60W，覆盖0.6、gap2秒；非分段36W/72W平均54W）、`ScoreEnergyProjectionWorksWithNullClockAndRejectsIdentityMismatch`（纯fixture有60W而ClockEvidence/MHz及旧功率属性null；错Run/Capture/phase/index/scene/pipe/PID/QPF只使新关联不可用，旧成绩不擦除）。
- [x] manifest边界一次验证新增stream局部结构、Sequence递增、Run/Capture/phase/index/QPF及已核score身份；缺新字段→ScoreEnergy=null，新增可选字段损坏→能量invalid、保留独立完整成绩。原必需来源/摘要、安全、清理损坏仍硬拒绝；只读方重新计算，不能信任另存瓦数或认证字段。
- [x] 只取相邻、Sequence连续、双方成功、能量和设备时间严格递增、读取before≤after且顺序正常的对。读取包络和映射的实际能量区间均完整落score窗；映射未知只计CandidateIntervalCount，Accepted=0且J/设备覆盖/均功null。跨界不裁剪/插值、不跨失败桥接；映射重复/倒序/重叠拒绝，共端点可用。J=ΔpWh×3.6e-9，设备秒=Δ100ns×1e-7，W=ΣJ/Σ设备秒；覆盖主机秒取映射并集，gap=score秒−覆盖秒，不拿设备秒冒充主机覆盖。
- [x] 场景增加`CpuScoreEnergyEvidence? ScoreEnergy { get; init; }`（null不序列化）；新增投影不改旧ScoreWindowAveragePackagePowerW及S1语义。状态限定unknown_semantics/invalid/no_coverage/partial/covered，数值无效为null，部分覆盖只称“计分窗内已覆盖区间均功”，不算整场J/样本。BlenderCpuStageReport在频率if外报告功率和未知/覆盖；跨场景汇总先加J/设备秒、warmup不混入scoring。三例绿灯及旧GameRecordTimingRoundTripsAndLegacyStaysUnknown、GameScoreClockSevenRoundsKeepNineScoredScenesAndRestore定向回归通过，生产同fixture仍未知。

权威时间语义核验作为本任务的文档子项：仅查已在工程的接口资料/实现，精确列出更新/缓存/时间映射缺项。当前没有来源，生产保持null映射；将来真实来源的身份、版本和可核关系必须另行审阅后才能接入，纯fixture不是硬件证明。新增ScoreEnergy为null时必须省略，且旧保存的严格JSON投影对比保持不变，防止旧CPU→GPU记录因新属性出现而重载失配。

实施记录（2026-12-11）：T5–T6 八项新增用例及必要相邻回归最终 63/63；四目标隔离构建全过。投影就近保留在 CpuScoreEnergyEvidence.cs，未另建重复文件。当前报告只输出逐场景证据；跨场景配对汇总在 T7 按总 J/设备秒计算且排除预热。限定审阅两项报告缺陷均已修复、主线程回归通过。实际资料见 .tools/gcu-full-cpu-implementation-20261211/T56-result-report.md 与 T56-verification.json；生产时间语义仍未证明，空映射/空语义固定。

### T7：只文件配对报告与分层验收

**Files:** 新Core/GcuFullCpuPairReport.cs、tests/PerformanceTuner.Core.Tests/GcuFullCpuPairReportTests.cs；BlenderGcuDiagnostic.cs增加只文件flag，不增加自动控制/现场状态机。

**Interfaces:** `record GcuFullCpuPairConditions(bool? SameFan, bool? SamePowerSupplyAndStand, bool? SameBackground, bool? ContinuousIdleConfirmed, string Source, DateTimeOffset RecordedAt)`；`GcuFullCpuPairReport.ReadAsync(string root, Guid run60, string sha60, Guid run75, string sha75, GcuFullCpuPairConditions conditions, CancellationToken token) : Task<GcuFullCpuPairReport>`。只文件命令`--read-gcu-full-cpu-pair RUN60 SHA60 RUN75 SHA75 CONDITIONS_JSON`输出JSON，conditions文件含四项声明及来源/记录时间，不能把缺失条件当true；调用边界读取/校验一次。

同文件定义`GcuFullCpuScoreDistribution(IReadOnlyList<double> Values, double Mean, double Min, double Max, double Range)`及`GcuFullCpuScoreComparison(string Label, GcuFullCpuScoreDistribution At60, GcuFullCpuScoreDistribution At75, double Difference, double RelativeChangePercent)`两个record。报告记录`GcuFullCpuPairReport(bool ScoresComplete, bool RecoverySafe, bool PairConditionsMatched, bool ScoreEnergyAvailable, IReadOnlyList<GcuFullCpuScoreComparison> Scores, IReadOnlyList<string> Issues, IReadOnlyList<GcuFileReference> Files)`，Scores标签固定monster/junkshop/classroom/total，只有各档完整成绩时才生成比较项；指标细节引用两份已核原件及T6读取结果，不重复构造第二套功率证据。

报告公开ScoresComplete/RecoverySafe/PairConditionsMatched/ScoreEnergyAvailable四项及Issues；源码和序列/时界证明属于各自原件，不从用户声明推导硬件温度/RPM。读取原DTS首有效值、两档wrapper精确时间和InputFingerprint，保存证据引用；完整exit回执与控制/worker收尾共同核对，时间统一DateTimeOffset、不丢子秒。

- [x] 精确红灯`GcuFullCpuPairSeparatesScoresConditionsAndEnergy`（两档完整成绩/起温51/52且≥600秒、条件齐→配对成绩通过；未知能量语义→功耗unknown），`GcuFullCpuPairRejectsPartialOrMismatchedRuns`（缺一场/错误输入指纹/起温差4/少于600秒/连续空闲未知均不称完整配对），`GcuFullCpuPairReportsScoringDistributionOnly`（单场60档[90,100,110]、75档[99,110,121]→mean100/110、range20/22、差10/+10%；预热大分数不进入统计，套总分先加三场景再汇总三套）。
- [x] 实现读取/纯汇总，报告逐场景和三套总分均值、计分温度/覆盖J/设备秒/均功的独立状态；未知不填0。覆盖不完整时不计算全场景J/样本，旧套级指标仍标其范围，不算正式能效或显著性。
- [x] 三例和一项CLI纯fixture验证通过；证明只读两档和条件文件、不修改旧结果、不产生恢复/处置回执、不调用Start或GPU。首档失败的真实组是否继续由前台具名范围和验收决定，报告不能启动第二档。

T7执行记录：四项行为用例RED 0/4→GREEN 4/4；另补独立能量聚合数学用例，连同必要相邻回归最终19/19。总J/设备秒汇总只取scoring，36J/1秒和144J/2秒合为180J/3秒=60W；未知场景不补零、不混预热或旧套级均功。可选RunFacts从已解析原件提取，原DTS/时间缺失只使配对条件不明，不抹完整成绩。Tests/Cpu/Host/App四目标隔离Release零警告零错误；唯一限定只读审阅Critical/Important均0。资料见T7-result-report.md、T7-independent-review.md、T7-verification.json；T8各项保持待实施。

### T8：离线集成、独立构建及部署前交接

**Files:** 新GcuFullCpuIntegrationTests.cs；执行期目录的README.md、精确test-catalog.json、验证日志、文件清单和result-report；同步根AGENTS.md、README.md及控制/采集目录README的实际状态，旧正文原字节保留。

**Interfaces:** `GcuFullCpuOfflineFlowKeepsBoundaries`为单一精确入口，调用前面已有模拟/fixture合同；不建立真实用户组、不调用正式Prepare或生产History。交付状态必须区分implemented_offline、deployed、prepared、field_completed，后3项此阶段均false。

- [x] 补集成用例及身份/取消负例：两档独立模拟包/请求/7套/历史/恢复→原始能量及语义未知降级→纯报告；单档前台另由既有PS shim覆盖。改一个身份字段即拒绝；取消后采样/worker/连接都需结束。复用各任务fixture，不再造一套解析器；既有功能首次行为即通过，不制造产品红灯。
- [x] 精确`--filter GcuFullCpuOfflineFlowKeepsBoundaries`通过；158项白名单首轮154通过、4超时，未改代码或时限只复跑四项且4/4通过，保留两轮日志和未定根因。PS九套94/94、九份原受影响脚本AST零错误。
- [x] Tests/Cpu/Host/App四目标独立Release的restore/build全部exit0，构建零警告零错误，只构建不启动。最终Tests使用T8-integration标签、其余使用T8-final-目标标签，实际参数及日志在T8-build-proof.json；新增采样源码同时进入Cpu项目和Tests链接。生产路径未改。
- [x] 唯一限定审阅者检查最终T1–T8产品差分、5类Review Focus及集成范围，静态发现0。旧schema/回执和指针保护按改前快照核验；原件和部署未改。最终运行、保护及交接证据由主线程完成，静态审阅不代替这些检查或现场。
- [x] T8-deployment-file-list.json列出三组1162个构建文件及拟部署目标摘要、31份工作区脚本与11个资源引用，T8-deployment-handoff.md说明独立完整60/75基准及候选准备要求。部署、Prepare次数、指针创建、新候选编号/范围和前台现场仍留待下一阶段具名处理。

T8执行记录：新增集成首次编译的测试访问错误已修正，首次行为1/1通过，最终白名单含该例。C#组成fixture记录`fixtureComposition=true`、`singleLiveNativeSession=false`，不声称一个原生端到端会话。同窗功耗仍未知、formalEligible=false；资料见T8-result-report.md、T8-issues.md、T8-independent-review.md和T8-verification.json。

## 实施依赖与交接

T1→T2→T3→T4贯通CPU路径；T5可在T2采集接线确定后进行，T6依赖T5原始格式，T7依赖T3/T4/T6，T8收口。主线程连续实现，限定代理在接口固定后审阅一个已完成交付，避免对同一文件并发编辑。

EMI语义证据来源核验并入T6：先查本工程现有权威资料/源代码；若没有，记录缺少的确切协议语义和资料来源要求。当前范围不联网、不加载设备或运行采样去“验证”。没有证据仍可完成采样和未知降级功能，但部署前报告必须写`hardwareEnergyTimeSemanticsProven=false`及同窗功耗未知；以后若要研究/现场核验另给具体范围，不阻断其余离线实现。

制定计划时只交付文档、任务依据、白名单草案和保护核验；现已完成T1–T8离线实现与部署前交接。最新白名单首轮154/158加四项复跑4/4、PS94/94、四目标构建及保护核验见T8资料。下一阶段应按具名范围处理仅文件部署，再独立处理完整基准/候选和现场；目前deployed=false、prepared=false、field_completed=false，任务勾选不替代现场授权。
