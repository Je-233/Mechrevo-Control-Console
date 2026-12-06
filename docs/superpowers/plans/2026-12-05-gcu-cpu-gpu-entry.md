# 后台CPU接入共同测量入口 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. 用户偏好子代理参与，按任务顺序实施，主代理整合；任何时刻最多主代理加一个子代理。用户禁止自动提交，因此每项以验证和差异记录收尾，不执行commit。

**Goal:** 将共同测量入口的CPU阶段接到已有后台GCU流程，完整清理、恢复并保存CPU检查点后才进入现有GPU阶段。

**Architecture:** PowerShell保留唯一功耗控制权，Windows助手负责一次提权和正常停止桥接。Core提供共享文件核验及独立后台结果，App延后首次共同JSON发布，保留旧窗口来源的格式和恢复规则。复用现有GPU采集、工程内离线构建包装与精确过滤测试。

**Tech Stack:** WinUI 3、C#/.NET 10、Windows x64、PowerShell 7.5+（当前7.6.9）、System.Text.Json、现有无第三方测试框架的控制台用例。

**Spec:** [2026-12-05-gcu-cpu-gpu-entry-design.md](../specs/2026-12-05-gcu-cpu-gpu-entry-design.md)。用户已确认设计并授权本轮离线实施；任务1–6已完成，48项C#、138项PS定向回归及四项目Release通过，见[交付报告](../../../.tools/gcu-joint-entry-20261205/result-report.md)。唯一独立审查两项Important已同波修复，未进行二次独立复审。四个模拟目录的来源、测试隔离修正及35个旧文件的基线缺口均单独记录。

## Global Constraints

- 只写当前D盘工程；不提交、推送、删旧原件或新建工作树。当前main/HEAD为bc43e23e91e3658210af1c9e55b96560517e5389，已有未提交改动必须保留。
- 游戏档索引0、75 W、4套预热+3套计分，每套monster/junkshop/classroom；原功耗80/80/165 W，CPU/GPU各自CaptureId，共用RunId=PackageId。
- 首套前>80°C拒绝，采样≥95°C停止，单套≥90°C持续10秒停止，不跨套累计；清理未知不进条件恢复。不得为接线修改这些既有规则。
- CPU必须完整PS收尾、清理和本轮observed_original恢复确认，检查点Flush成功且未取消，才进入GPU。正常停止等待，禁止Kill/Ctrl+C替代收尾。
- 新共同格式2与旧格式1分开；不伪造Window、ControlVerified，不升级FormalEligible，实际平均频率仍null。
- 全部历史检查保持；无忽略当前RunId、无搬移/删除/重标失败记录。独立恢复不把旧CPU失败转为成功，也不续GPU。
- 全部开发验证仅使用文件夹具、注入进程/协议、精确`--filter <TestName>`和离线Release构建；禁用默认校准器、无过滤测试、真实设备/服务/当前官方档案/凭据、GUI/UAC或CPU/GPU负载。
- 新产物`.build/gj`、环境`.build/gje`；旧`.build/grh`、`.build/rr`和11c等已消费包/原件保留。实施收尾不自动运行真实Prepare或RunPrepared；实际固定新包和现场范围留给后续任务。
- 下列构建/测试命令是将来实施时执行的命令，本计划编写阶段没有执行。

## Review Focus

1. UAC等待或started.once出现前收到停止：不能预建GCU results，不能丢失取消；任务4的GcuHostCancelBeforeAndAfterStarted覆盖。
2. worker已结束而PS仍在恢复/写盘：不能提前结束App任务或进入GPU；任务4的GcuHostWaitsForWholeProcess与任务6端到端用例覆盖。
3. 首次共同保存失败或同名文件出现：不覆盖原记录，不进入GPU，后台原件保留；任务5的GcuJointSaveFailureKeepsEvidence覆盖。
4. 失败后独立恢复成功、再撤销其证据：旧失败保持，两个历史读取结论一致，失效重新阻止；任务3的GcuJointRecoveryReviewIsTransient覆盖。
5. 新App/助手与旧Core/历史CLI混用：不能仅绑定源码或校准器DLL；任务4的PS依赖清单用例和任务6的GcuJointHistoryCliReadsV2覆盖。

---

## 文件结构、事实校正和任务依赖

路径均相对工程根。`Core/`、`App/`、`Host/`、`Tests/`、`Cal/`、`PS/`分别代表：

| 缩写 | 实际目录 | 责任 |
| --- | --- | --- |
| Core | src/PerformanceTuner.Core | 纯数据、顺序协调、共同/GCU历史读取 |
| App | src/PerformanceTuner.App | 保存、ViewModel、界面入口和展示 |
| Host | src/PerformanceTuner.CpuControl.Windows | 普通权限启动适配和提权助手 |
| Tests | tests/PerformanceTuner.Core.Tests | 现有精确过滤控制台回归 |
| Cal | .tools/main-measurement-2026-11-20/cpu-calibration | 既有CPU清单报告/CLI，保留采集实现 |
| PS | .tools/gcu-pl1-control | 固定包、运行/恢复及历史CLI绑定 |

事实校正：`CpuGpuHistoryReader.ResultPath`使用`outputs/cpu-gpu/<RunId:D>.json`，即带连字符；所有新共同记录继续调用该方法。只有后台package/results、staging目录用`<RunId:N>`。设计早期将共同文件写成N格式的笔误已同步纠正，不迁写旧记录。

事实细化：现有报告的`completeRecord`与计分QPC/逐核覆盖诊断不是同一判据。`AppendScoreTimings`保留问题说明，未知覆盖不自动使已有成绩无效。共享边界抽取影响身份、完整性和既有拒绝行为的解析；报告专用计分诊断继续保留，不为接线把诊断提升成新的成功条件或伪造平均频率。

按任务1→2→3→4→5→6执行。任务3和4有独立主体文件，但都涉及测试注册与共享接口，本轮不并行写同一工程；子代理完成一项后主代理核对再推进。每项同时更新根AGENTS与涉及目录README中的真实状态。旧说明只补当前状态，保留历史。

## 离线验证入口（任务1建立，后续复用）

新增`.tools/gcu-joint-entry-20261205/{README.md,Verify.ps1,Build.props}`，从`.tools/gcu-recovery-history-20261205/{Verify.ps1,Build.props}`复制最小构建包装，产物/环境改成gj/gje。保留工程内`.tools/dotnet/dotnet.exe`、`.packages`、NuGet.Offline.Config及现有禁止后台构建服务/遥测的环境设置；不修改旧包装。`-Step`必须显式指定，`Test/Script`必须提供非空Cases；Script白名单只接受明确离线套件。

```powershell
$verify = '.tools/gcu-joint-entry-20261205/Verify.ps1'
& $verify -Step Restore -Project Tests
& $verify -Step Build -Project Tests
& $verify -Step Test -Cases GcuCpuManifestProjectionKeepsSevenRounds
```

测试包装逐项调用新Tests DLL的`--filter <精确名称>`，仅exit0且日志同时有`PASS <名称>`和`1/1 passed.`算通过；无测试匹配的exit2不是红灯证据。编译红灯必须指向本项尚未实现的接口，不能掩盖其他编译失败。每次改变Tests链接源码后重建再跑有关用例。

## Task 1: 共享CPU清单读取和成绩投影

**Files:**
- Create: `Core/CpuStageManifestReader.cs`；`Tests/CpuStageManifestReaderTests.cs`；上述新离线构建包装及README。
- Modify: `Cal/BlenderCpuStageReport.cs`、`Cal/BlenderCpuStage.cs`、`Cal/BlenderGcuDiagnostic.cs`、`Core/CpuGpuMeasurement.cs`、`Tests/Program.cs`。
- Reuse: `Core/GamePl1RunRecord.cs`、`Tests/BlenderGcuDiagnosticTests.cs`、`Tests/BlenderSceneTimingReportTests.cs`；不移动整个capture trace或原生计数器模块。

**Interfaces:**
- Consumes: `JsonElement manifest`、`string manifestPath`；现有GamePl1Measurement/轮/场景及温控DTO。
- Produces: `public static CpuStageManifestRead CpuStageManifestReader.Read(JsonElement manifest, string manifestPath)`。
- `CpuStageManifestRead`成员：`Guid RunId, Guid? CaptureId, OperatingMode Mode, double RequestedPowerLimitW, string Stage, int MeasurementIndex, string ProfileLabel, string WorkloadId, bool ScoreClock, GamePl1SettingsEvidence? SettingsEvidence, CpuDiagnosticSource? DiagnosticSource, GamePl1Measurement Measurement, bool Complete`。
- `CpuDiagnosticSource`成员：`string Kind, Guid RunId, string EvidenceRelativePath, string EvidenceSha256`，是共享解析输出；旧内部GcuDiagnosticSource在采集序列化端可以保留，不改磁盘字段。
- reader拥有共享工作负载常量`WorkloadId="blender-cpu-5.2.0-three-scenes-4w3s-v1"`、`ScoreClockWorkloadId="blender-cpu-5.2.0-three-scenes-4w3s-score-clock-v1"`，旧BlenderCpuStage的同名公开值转发，避免出现两套标识规则。
- `public static string? CpuGpuMeasurement.MeasurementFailure(GamePl1Measurement? measurement)`：原CpuFailure中七轮三场景/正有限分数/完整渲染/温停条件就近提取；旧控制与恢复判据留在原方法。

- [x] **Step 1:** 建立工程内构建包装和本任务测试。新增GcuCpuManifestProjectionKeepsSevenRounds、GcuCpuManifestProjectionPreservesPartial、CpuManifestReaderMatchesExistingRejections并注册Program。复用现有manifest夹具，仅在测试中提供固定编号；断言核心如下（变量由该用例的既有夹具取得，不新增通用测试框架）：

```csharp
if (!read.Complete || read.Measurement.Rounds.Count != 7) throw new Exception("完整七轮丢失");
if (read.Measurement.Rounds.Count(r => r.Phase == "scoring") != 3) throw new Exception("计分轮数错误");
if (read.DiagnosticSource?.Kind != "gcu_service_diagnostic" || read.SettingsEvidence is not null) throw new Exception("来源混用");
if (partial.Complete || partial.Measurement.MeanSamplesPerMinute is not null) throw new Exception("部分成绩被补全");
```

- [x] **Step 2:** 用上述新包装Restore/Build Tests并精确运行三个新用例，记录缺接口或预期行为未实现的红灯。
- [x] **Step 3:** 将报告Format中schema、stage身份、来源互斥、顺序、场景、summary数值、温控/渲染身份等严格解析移入共享reader，返回纯DTO；保持原异常/不完整区别。旧CaptureId允许缺失的展示记录仍可读，新GCU边界在任务2要求真实编号。把报告中仍会抛错的遥测scope/clock/thermal字段检查纳入共享严格解析，报告只渲染这些已解析事实；计分QPC和逐核覆盖的非阻断诊断留在报告，不复制到Core。`--validate-gcu-cpu-manifest`使用同一reader的Complete，CLI参数/输出/退出语义保持。
- [x] **Step 4:** 精确运行三个新用例以及GcuCpuManifestReaderBindsIdentityAndCompletion、GcuCpuManifestCommandRejectsBadArgumentsWithoutCapture、SceneReportChecksScoreClockAndOuterBounds、SceneReportRechecksCachedCoverageAgainstRawReads、SceneReportRetainsPartialEvidenceAndMissingIdentities；预期逐项1/1。同时验证报告仍显示原诊断信息，Core无校准器反向引用。
- [x] **Step 5:** 保存本项差异和红绿记录，更新说明，不提交。

## Task 2: 统一后台CPU原件读取与恢复判定

**Files:**
- Create: `Core/GcuCpuStageResult.cs`、`Tests/GcuCpuStageReaderTests.cs`。
- Modify: `Core/GcuDiagnosticHistory.cs`、`Core/GcuDiagnosticHistory.Recovery.cs`、`Tests/Program.cs`；最小扩展现有GcuDiagnosticHistoryTests/GcuRecoveryHistoryTests夹具，使它能提供完整假七轮manifest。

**Interfaces:**
- Consumes: 任务1的`CpuStageManifestReader.Read`、`MeasurementFailure`及既有包/launch/阶段/恢复校验。
- Produces: `public static Task<GcuCpuReadResult> GcuDiagnosticHistory.ReadCpuAsync(string workspaceRoot, Guid runId, string packageSha256, CancellationToken token)`。
- 新类型集中在一个文件，字段约定如下；除标记为运行时外均可保存：

```csharp
public sealed record GcuFileReference(string RelativePath, string Sha256);
public sealed record GcuSessionError(string Stage, string Category, string ExceptionType, string? ScriptFile, int? LineNumber);
public sealed record GcuCpuStageResult(Guid RunId, string PackageSha256, Guid? CaptureId,
    string EvidenceState, string? DiagnosticStatus, string? OriginalRecovery,
    bool? CleanupConfirmed, bool? Cancelled, GamePl1Measurement? Measurement,
    IReadOnlyList<GcuFileReference> Files, GcuSessionError? SessionError, string? Error)
{
    public string Kind => "gcu_service_diagnostic";
    public bool FormalEligible => false;
    public double? ActualAverageClockMHz => null;
}
public sealed record GcuCpuValidation(bool CpuComplete, bool RecoverySafe,
    Guid? IndependentRecoveryCheckId, string? Reason);
public sealed record GcuCpuReadResult(GcuCpuStageResult Stage, GcuCpuValidation Validation);
```

`EvidenceState`只取verified/unverified。GcuCpuValidation是本次边界读取的结论，不能把它从共同JSON反序列化当凭据。Files为确定顺序的工程内引用，包含现有绑定链实际读取到的package、launch、completion/阶段、cpu-diagnostic、worker/manifest等；不虚构缺失项的摘要。未核实Stage只保留本次可信请求编号/包SHA、可明确绑定的引用及安全错误，其余不能填成功值。

verified表示包/原件绑定及既有安全事实可核实，不等于测量完整。若仅成绩解析失败而旧安全检查仍通过，Measurement=null、CpuComplete=false，保留RecoverySafe和清理事实；绑定/摘要/清理或恢复证据损坏仍阻止。Stage.Error只记录原运行或成绩读取的安全错误，不写入后来独立恢复的动态Reason，避免回执变化导致保存投影被错误判为篡改。

- [x] **Step 1:** 新增GcuCpuReaderSeparatesCompleteAndSafe、GcuCpuReaderRejectsForeignOrMissingEvidence、GcuCpuReaderUsesOriginalRecoveryEvidence。用同一fixture分别构造完整成功、测量失败但恢复安全、恢复未知、跨run/hash失配、独立恢复及撤销；关键断言：

```csharp
if (!complete.Validation.CpuComplete || !complete.Validation.RecoverySafe) throw new Exception("正常终态未识别");
if (failed.Validation.CpuComplete || !failed.Validation.RecoverySafe) throw new Exception("完整与安全混为一谈");
if (damaged.Stage.EvidenceState != "unverified" || damaged.Validation.RecoverySafe) throw new Exception("损坏原件被信任");
if (reviewed.Stage.OriginalRecovery != "unconfirmed" || reviewed.Validation.CpuComplete) throw new Exception("独立恢复改写原失败");
```

- [x] **Step 2:** Build Tests，精确运行这三个名字，记录红灯。
- [x] **Step 3:** 在现有所有者中让CheckCpu/CheckRun共享读取事实，检查全部原件后分别产生完整性与恢复安全结论。无效数据仍由边界拒绝；原件可信但恢复未确认是可表达的失败，不通过抛错丢掉已核实清理事实。全局CheckAsync继续遍历全部历史并从同一结论形成原阻止原因，v1无负载分支保持，不让ReadCpuAsync变成全局检查豁免。保留ReadRecoveryPackages/CheckIndependentRecovery对每个已启动恢复的规则。
- [x] **Step 4:** 在本次边界计算完整成功：本轮diagnostic_completed/observed_original、closed/evidenceComplete、started/settled/cleanupConfirmed/measurementCompleted、无取消/错误/sessionError，身份/清单及任务1成绩均通过。原来没有sessionError字段的旧终态按现有历史兼容读取，不能重写或强制补旧字段。仅显示安全五字段，不把worker堆栈作为UI错误。
- [x] **Step 5:** 跑新三项及GcuHistoryBlocksMissingCompletion、GcuHistoryBlocksUnknownCleanup、GcuHistoryBindsRunAndHashes、GcuHistoryReadsCompletedNoLoadV1、GcuRecoveryHistoryStillRequiresCpuCleanup、GcuRecoveryHistoryDoesNotReuseRevokedEvidence、GcuRecoveryHistoryOnlyUnblocksItsSourceRun、GcuRecoveryHistoryAllowsHistoricalScriptUpgrade；预期逐项1/1。保留旧完成/失败原件字节，记录差异。

## Task 3: 共同格式2、后台协调与历史兼容

**Files:**
- Modify: `Core/CpuGpuMeasurement.cs`、`Core/CpuGpuHistoryReader.cs`、`Core/GcuCpuStageResult.cs`。
- Create: `Tests/GcuCpuGpuMeasurementTests.cs`；Modify: `Tests/Program.cs`。

**Interfaces:**
- Consumes: `GcuCpuReadResult`、`GcuDiagnosticHistory.ReadCpuAsync`。
- 在现有CpuGpuRunResult内新增可空init属性`GcuCpuStageResult? GcuCpu`；新增`[JsonIgnore] GcuCpuValidation? GcuValidation`。保留原位置构造函数与旧Cpu字段，旧JSON不得因新增字段变成必填而无法读取。
- 新增`GcuCpuLaunchState { NotStarted, Launched, Unknown }`及`GcuCpuRunOutcome(GcuCpuLaunchState LaunchState, bool ProcessExited, bool Cancelled, GcuCpuReadResult? Evidence, string? Error)`。NotStarted允许Evidence=null；已启动或未知且已完成Prepare时必须返回本次包的已核实或unverified读结果，不能借null掩盖启动未知。
- 新增`public static Task<CpuGpuRunResult> CpuGpuMeasurement.RunGcuAsync(CpuGpuRunRequest request, Func<Guid, Action<string>, CancellationToken, Task<GcuCpuRunOutcome>> runCpu, Func<Guid, CancellationToken, Task<GpuMeasurementResult>> runGpu, Func<CpuGpuRunResult, Task> save, Action<string> progress, CancellationToken token)`；旧RunAsync保留，复用现有GPU成功判据与保存错误处理，不建泛型协调框架。
- `CpuGpuHistoryReader.ReadAsync(Guid,CancellationToken)`保持签名，版本2重读原件后赋运行时GcuValidation；版本1继续旧RecoveryReview。

- [x] **Step 1:** 新增GcuJointRunsAfterCompleteSavedCpu、GcuJointReadsV1AndV2WithoutMixing、GcuJointRecoveryReviewIsTransient。使用TaskCompletionSource和事件列表验证顺序、取消、GPU失败、历史重读；断言：

```csharp
if (!events.SequenceEqual(new[] { "cpu_terminal", "save_cpu", "gpu", "save_final" })) throw new Exception("顺序错误");
if (result.Cpu is not null || result.GcuCpu is null || result.FormalEligible) throw new Exception("来源或正式标记错误");
if (gpuCalls != 0) throw new Exception("不完整、未恢复、取消或保存失败后启动GPU");
if (reloaded.Status != "failed" || reloaded.GcuValidation?.CpuComplete != false) throw new Exception("恢复复核补成CPU成功");
```

- [x] **Step 2:** Build Tests并精确跑三个新用例取得红灯。
- [x] **Step 3:** 实现RunGcuAsync：NotStarted只返回启动失败/取消，不调用共同save；Launched或Unknown保留后台引用，Unknown/未退出/未核实一律不GPU。完整CPU先save检查点，再检查锁存取消，最后现有GPU。保存异常仍留在结果错误，不改后台原件；所有未完成分支保留事实。
- [x] **Step 4:** Reader支持版本1/2；v2只允许GcuCpu来源，v1不接受新来源混入。v2验证本次文件投影与重读结果匹配，当前GcuValidation不可由磁盘提供。RecoveryBlocked对v2取本次Validation；缺结论默认阻止。独立恢复仅提供运行时安全状态，原failed及OriginalRecovery保持；旧窗口ReadReviewRequestAsync明确拒绝后台来源。共同文件路径保持RunId:D。
- [x] **Step 5:** 跑新三项及CpuGpuRunsCpuBeforeGpuAndSavesCheckpoint、CpuGpuRejectsForeignStageIdentity、CpuGpuSaveFailureStopsBeforeNextStage、CpuGpuPendingGpuRecordRemainsReadable、CpuGpuReadRejectsSplicedOrContradictoryRecord、GcuRecoveryHistoryPreservesLegacyUiReceiptRules，预期逐项1/1，记录新旧往返差异。

## Task 4: Windows启动/停止适配及真实依赖清单

**Files:**
- Create: `Host/GcuCpuAppStage.cs`、`Host/GcuCpuPackageHost.cs`、`Tests/GcuCpuHostTests.cs`。
- Modify: `Host/Program.cs`、`Host/CpuGpuStageHost.cs`、`PS/MeasurementHistory.ps1`、`PS/CpuPackage.ps1`、`PS/CpuPackage.Tests.ps1`、`PS/FieldPackage.Tests.ps1`、`Tests/PerformanceTuner.Core.Tests.csproj`、`Tests/Program.cs`。
- 不改PersistentMqtt、OfflineFlow、CpuWork的控制/恢复/等待规则；不修改FileFirmwareBoundary的旧rr可信SHA/MVID。

**Interfaces:**
- Consumes: 任务2ReadCpuAsync和任务3GcuCpuRunOutcome。
- `public static Task<GcuCpuRunOutcome> GcuCpuAppStage.RunAsync(Guid runId, Action<string> progress, CancellationToken token)`，由`CpuGpuStageHost.RunGcuCpuAsync(Guid,Action<string>,CancellationToken)`转发。
- `internal static Task<int?> GcuCpuPackageHost.RunCommandAsync(string[] args)`：只识别`--gcu-cpu-package <RunId:N> <SHA256>`；不是该命令返回null，形状/编号/SHA无效返回2。在Program旧窗口分派前调用，不自动回退旧窗口入口。
- `internal static Task<int> GcuCpuPackageHost.WaitAsync(Task<int> processExit, Func<bool> stopRequested, Func<bool> runStarted, Action requestStop, TimeProvider timeProvider)`：最小可注入等待边界，原生边界另行提供真实委托；测试不创建真实进程或事件。
- App启动层的内部测试入口为`Task<GcuCpuRunOutcome> GcuCpuAppStage.RunCoreAsync(Guid runId, Action<string> progress, CancellationToken token, Func<Guid, Task<GcuPreparedCpuPackage>> prepare, Func<GcuPreparedCpuPackage, CancellationToken, Task<GcuCpuHostExit>> launch, Func<GcuPreparedCpuPackage, Task<GcuCpuReadResult>> read)`。两个Host内部数据类型为`GcuPreparedCpuPackage(Guid RunId, string Sha256)`和`GcuCpuHostExit(GcuCpuLaunchState LaunchState, bool ProcessExited, bool Cancelled, string? Error)`；真实RunAsync只装配固定边界，测试注入拒绝UAC/失败/延迟退出。launch收到token只发停止事件，必须等待实际退出后返回。
- 停止名固定`Local\PerformanceTuner.GcuApp.Stop.<RunId:N>`，区别于现有PS→worker事件。公开CLI不接受自定义命令、路径、父PID或停止名。
- PS新增`Get-GcuCpuAppPackageFiles`于CpuPackage.ps1，供现有Get-GcuCpuPackageFiles合并；现有Prepare/RunPrepared参数保持。

- [x] **Step 1:** 新增GcuHostCancelBeforeAndAfterStarted、GcuHostWaitsForWholeProcess、GcuHostRejectsLaunchAndUacWithoutRetry；扩展PS CpuPackage.Tests的真实枚举mock，新增“新助手/App/运行时改动在launch前拒绝”用例。断言：

```csharp
if (cancelWrites != 0 || resultsDirectoryCreated) throw new Exception("started前创建了取消原件");
if (afterStartedCancelWrites != 1 || completedBeforePsExit) throw new Exception("取消未锁存或提前返回");
if (launchAttempts != 1 || killCalls != 0) throw new Exception("启动重试或强杀");
```

- [x] **Step 2:** Tests项目按既有Compile Link方式纳入两个新Host文件；只测试注入边界，不链接/运行OfficialGamePl1Window。构建并精确跑新三项及扩展的PS套件取得红灯。
- [x] **Step 3:** 普通权限RunAsync用固定`C:\Program Files\PowerShell\7\pwsh.exe`做本次Prepare，验证返回的包编号/路径/SHA，并在prepare原生边界中把任务5预建的staging/start.json原子更新为真实包SHA；保存失败不提权。取消时等Prepare退出后不提权。固定路径是本工程当前宿主，缺失/版本不支持则明确失败，不搜索或下载替代宿主。创建停止事件后一次runas/Hidden启动本构建组助手，UAC拒绝不重试；ShellExecute不设置标准流重定向。App不因token取消而停止等待助手。
- [x] **Step 4:** 提权分支验证固定命令/本次包，打开已存在的停止事件；已停止则不启动PS。内部用参数数组、UseShellExecute=false启动固定PS，设置工程内环境并重定向到staging日志。WaitAsync最多100毫秒一次检查已锁存停止，started.once存在后才写一次cancel.request，等待processExit和日志排空，无token中断等待、无Kill。PS的worker parentPid保持PS自身；App被强杀时已启动助手/PS独立完成，不主动跟随退出。异常退出如不能确认PS终态返回Unknown，不能报安全成功。
- [x] **Step 5:** PS退出后才通过ReadCpuAsync取得阶段。记录启动/退出信息在App建立的staging目录，不在GCU results添加额外JSON，以免破坏既有cpu-diagnostic.files完整集合。helper返回码只作启动诊断，不能代替原件核验。Prepare和提升失败不预建GCU results。
- [x] **Step 6:** 统一新构建组：MeasurementHistory的校准器路径改`.build/gj/bin/<CPU项目名>/Release/net10.0/...dll`；App和启动助手使用`.build/gj/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64`中的同组副本。Get-GcuCpuAppPackageFiles固定枚举此App输出目录的执行/运行资源集合，至少包含App和Host的exe/dll、Core、CPU/GPU校准器与deps/runtimeconfig、所需.NET/WindowsAppSDK运行文件、PRI/XAML资源及cpu-temperature子目录；使用现有工程内路径/reparse约束，不只匹配四个DLL。排除本轮运行日志的办法是把日志放staging，不在构建目录写日志。既有CPU资产/.tools/dotnet运行依赖仍保留，固定PS宿主的版本/架构仍由包runtime核验。
- [x] **Step 7:** 新App调用前核对自身/助手确实来自上述固定输出组；其他构建副本不悄悄启动固定包。更新FieldPackage.Tests的grh路径期望及CpuPackage枚举mock；mock分别修改App、Host、Core、runtime和资源文件时必须在CheckHistory/launch/Execute之前拒绝，不需真实Prepare或设备操作。
- [x] **Step 8:** 用新包装Restore/Build Host、Cpu、App及Tests；跑新三项和PS的CpuPackage、FieldPackage、CpuWork、CpuFlow、CpuIntegration，预期全部exit0。依赖清单的生产只读枚举可作为文件核对，真正启动仍禁用。记录普通权限→提权的实际事件访问未现场验证，不能用模拟结论替代。

## Task 5: App保存顺序、来源展示和重启读取

**Files:**
- Modify: `App/CpuGpuMeasurementRunner.cs`、`App/CpuGpuRecoveryReview.cs`、`App/MainWindow.xaml.cs`、`App/MainViewModel.CpuGpu.cs`、`App/MainViewModel.cs`。
- Create: `Tests/GcuCpuGpuRunnerTests.cs`；Modify: `Tests/CpuGpuViewModelTests.cs`、`Tests/Program.cs`。

**Interfaces:**
- Consumes: RunGcuAsync、ReadCpuAsync及CpuGpuStageHost.RunGcuCpuAsync。
- 新增Runner构造重载：`CpuGpuMeasurementRunner(Func<Guid, Action<string>, CancellationToken, Task<GcuCpuRunOutcome>> runGcuCpu, Func<Guid, CancellationToken, Task<GpuMeasurementResult>> runGpu, string? workspaceRoot = null, Func<CpuRecoveryReviewRequest, CancellationToken, Task>? reviewCpu = null)`；旧构造函数保留，用于旧来源回归/读取支持。ICpuGpuMeasurementRunner既有公开方法保持。
- `ReadAsync(Guid runId)`在共同JSON不存在且有本次staging启动描述时，只读返回后台阶段视图；没有自动save或GPU。启动描述绑定schemaVersion=1、kind=gcu_joint_start、RunId及Prepare后的PackageSha256；未完成Prepare时包SHA为空，只能显示未启动/未知，不臆造CPU结果。结果不存在不等于可以忽略GCU历史。

- [x] **Step 1:** 新增GcuJointDoesNotPublishRunningBeforeCpu、GcuJointSaveFailureKeepsEvidence、GcuJointRestartReadsBackendWithoutResuming；补CpuGpuUiBackendStopWaitsAndNeverCallsWindowReview。断言：

```csharp
if (File.Exists(history.ResultPath(runId))) throw new Exception("CPU启动前发布了共同JSON");
if (gpuCalls != 0 || originalBytesChanged) throw new Exception("保存失败仍启动GPU或覆盖原件");
if (restartGpuCalls != 0 || restartWrites != 0) throw new Exception("只读重启续跑或补写");
if (windowReviewCalls != 0 || stopReturnedBeforePsExit) throw new Exception("后台来源错误复核或提前退出");
```

- [x] **Step 2:** Build Tests并精确跑新增用例取得红灯。
- [x] **Step 3:** 后台构造分支在CPU前以CreateNew预留`outputs/cpu-gpu/staging/<RunId:N>/result.pending`并Flush；独立`start.json`保留启动描述供重启只读定位，任务4的prepare边界在提权前更新真实包SHA。调用任务3后台协调。首次可信终态把pending写完整并Flush，再File.Move到ResultPath(runId)且overwrite=false；后续更新才用既有`.pending`原子替换。初次保存失败保留后台原件与pending，不GPU。不得移用旧结果或写根running。旧构造分支按原格式1行为保持。
- [x] **Step 4:** MainWindow仅把共同CPU委托换成RunGcuCpuAsync，GPU继续现有RunGpuAsync。启动/写前历史检查、UI互斥、Stop返回原任务和StopForExitAsync等待保持；新增后台错误/恢复提示与来源判断，旧窗口复核按钮只对旧来源且原条件满足时启用。
- [x] **Step 5:** 展示“准备CPU / CPU测量 / CPU清理与恢复 / 保存CPU / GPU测量 / 保存结果”。进度可从已出现的PS阶段原件作只读提示，不能以进度文件作安全凭据；最终仍由统一reader决定。分别显示清理/原恢复/独立复核、完整或部分成绩、单位和原件；后台失败不要求打开官方SPC窗口。已有staging但无共同JSON时，用户按RunId只读加载可看到“共同记录未完成”，无新导入按钮、无自动续跑。
- [x] **Step 6:** 跑新四项及CpuGpuUiWaitsForStopAndBlocksOtherRuns、CpuGpuUiExitWaitsForCleanup、CpuGpuUiRecoveryBlockAllowsReadWithoutClearingWarning、CpuGpuUiReadsSavedResultWithoutRunning、CpuRecoveryUiFailedRepeatRelocksWrites、CpuGpuFilesRejectOverwriteAndOutsideRoot；预期逐项1/1。同步AGENTS和App/根说明中的真实状态。

## Task 6: 跨层离线闭环、必要回归与交付

**Files:**
- Create: `Tests/GcuCpuGpuIntegrationTests.cs`；Modify: `Tests/Program.cs`。
- Update: `.tools/gcu-joint-entry-20261205/README.md`、根AGENTS/README、PS/README，以及本计划的实际完成状态。
- Evidence: `.tools/gcu-joint-entry-20261205/`保存源码改前副本、用例/构建日志、独立审查和最终保护清单；假PS原件必须在evidence/独立fixture目录，不混入正式packages/results。

**Interfaces:** 消费任务1–5已有接口，不再增加产品能力。新的集成用例仍通过注入进程、假协议及文件原件驱动实际协调/保存/历史reader。

- [x] **Step 1:** 新增GcuJointOfflineFlowKeepsAllBoundaries及GcuJointHistoryCliReadsV2。第一项分别覆盖完整假CPU→保存→假GPU、PS末尾未退出、清理未知、仅恢复安全、取消和保存失败；第二项用新版纯文件CLI分派函数读取临时格式2及格式1混合历史，确保普通PS历史调用与App一致。关键断言：

```csharp
if (successfulGpuCalls != 1 || failedGpuCalls != 0) throw new Exception("跨层阶段条件错误");
if (appHistoryAllowed != cliHistoryAllowed) throw new Exception("两处历史结论不同");
if (legacySourceBytesChanged || formalEligible || actualAverageClockMHz is not null) throw new Exception("旧原件或能力边界被改变");
```

- [x] **Step 2:** Build Tests并精确运行这两项；跨层启动失败读取取得行为红灯，CLI新旧混合用例首跑已通过，没有人为制造失败。随后审查修复三项磁盘往返用例均取得有效红灯并转绿。只修真实接线遗漏，不添加新选项/硬件保护策略。
- [x] **Step 3:** 精确跑本计划新增用例和各任务列出的相关旧用例；PS定向跑CpuPackage、FieldPackage、CpuWork、CpuFlow、CpuIntegration、PersistentMqtt、PollingDeadline、HeartbeatDeadline、RecoveryProtocol、RecoverySession。新包装扩展其离线白名单，禁止通过动态任意脚本名绕过。协议实现未改时不再额外反复全量Verify。
- [x] **Step 4:** 最终Restore/Build Tests、Cpu、Host、App到gj，每个工程Release要求0错误、0警告；只文件核对实际App部署中Host/Core/CPU/GPU依赖与固定清单一致。用新包装`-Step History`调用新DLL的`--check-measurement-history`，报告真实allowed/reasons；它仅读历史，不证明当前设备状态。
- [x] **Step 5:** 做一次独立限定代码审查，重点为首次发布时机、完整PS等待、已确认清理与测量失败分离、格式兼容/独立恢复撤销以及运行产物绑定。核对保护清单，允许变化只限本计划实现/用例/说明文件；旧现场、包、恢复原件及旧构建应保持。不为凑结论搬移历史。审查两项问题已修复；另记录两旧遗漏/两新增模拟目录并修正测试隔离，保留全部原件，不夸大基线覆盖。
- [x] **Step 6:** 更新实施报告、README/AGENTS和复选框，说明通过数量/实际构建/纯文件历史结果及仍未现场验证的边界。本计划完成标准是离线接线与必要验证通过；没有新正式Prepare/launch、UAC、真实CPU→GPU或恢复读回。下一步再审阅实现和具体新包范围。

## 计划编写时的自审与交接记录

本计划的自审由主代理完成，不把子代理文件核对当成计划批准。检查设计1–10节均有任务归属、各项接口与调用方名称一致、新用例已指定精确入口、五项Review Focus均落到测试，并确认计划不含自动提交/宿主测量。

拟采用用户偏好的子代理参与方式逐项实现，主代理整合，最多2并发；实施前阅读本计划与设计。计划编写阶段只修改文档，不勾选任何实现步骤。下一步建议审阅本计划后启动任务1–6的整轮离线实现与验证，现场操作单独处理。
