# 官方显卡核心偏移双向同步实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 为三模式加入官方核心偏移读值、完整编辑后双向同步及测算/旧推荐防冲突；协议未验证时只交付离线逻辑，真实同步禁用。

**Architecture:** 官方服务为设置权威，新增窄偏移契约及同步协调器，复用现有三模式UI、模式应用暂停/串行和测算状态机。官方保存与活动档生效分开确认，运行时预期状态不来自报告。新报告记录偏移来源，旧报告只读；不能通过重写官方JSON或自动操作官方窗口替代协议。

**Tech Stack:** C# / .NET 10；WinUI 3 + XAML；Windows App SDK精确[2.6.5]；标准库console测试，无新增包。

**Spec:** `D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\docs\superpowers\specs\2026-11-16-official-core-offset-sync-design.md`（2026-11-16用户已批准）。

## Global Constraints

- 计划中所有相对路径均相对于唯一工程根`D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块`。只允许此目录直接写入；外部只读；进入目录先读已有README。
- 不提交/推送、不自动安装依赖、系统组件、自启或服务。Task 3 的工作区隔离离线编译与测试已获授权并完成；不含官方查询/写入或宿主联调许可。
- 优先子代理分任务；子代理不再派生。共享Models/HardwareContracts/Program/README/AGENTS的任务顺序实施，不能并发覆盖。主协调者合并每项文档和测试入口。
- 仅核心偏移：不改显存、电压、CPU功耗、锁频或风扇；不切官方模式/选用档案。0为真实零偏移，不作读取失败默认值。
- 完整合法输入按Enter或失焦自动提交；切换查看先取消草案。官方变更更新UI不回写；断连/超时/冲突不重放编辑、不盲目回滚。
- 官方保存成功后退出不撤回；测算临时恢复仍独立。测算期间所有同步编辑禁用，当前轮状态变化中止，明确非活动模式纯保存变化不中止。
- 本机仅GM5TGEO/i5-11400H/RTX3050 Laptop；未知单位/能力/映射/档案/并发不写。官方协议必须有证据，受保护程序集不执行解壳或盲调用。
- 每项改动同步README/AGENTS的功能、目录和实际状态；未执行测试只能记“源码覆盖待验证”，不称TDD通过。

## Review Focus

1. 编辑或应答在切换查看/选用档案后到达：不得写错档案或将过期应答标成功（Task 3、5）。
2. 同模式偏移改变后又变回：在途旧应用仍失效；已确认非活动模式保存不误伤当前轮（Task 3、4）。
3. v1启用引用在升级后失格：仍有安全“只关闭意图”路径，不能放松正常启用或覆盖损坏文件（Task 2）。
4. 请求已发后取消/退出：不能宣称未写或自动恢复旧设置；结果未知时只核对，禁止重放（Task 3、5、6）。
5. 官方仅提供完整档案覆盖：未知字段和并发无法保全时禁用真实适配器，而不是复用临时硬件写入（Task 0、6）。

## 文件责任与顺序

- Create Core/OfficialOffsetContracts.cs：偏移来源/运行时快照/写入结果/变更契约、Unavailable实现（Task 1）。
- Modify Core/Models.cs、RecommendationEligibility.cs及模型/资格夹具：v2来源、v1历史边界（Task 1）。
- Modify Core/JsonStore.cs、HardwareContracts.cs及文件存储测试：按类型读版本、窄关闭引用路径（Task 2）。
- Create Core/OffsetSyncCoordinator.cs；Modify Core/ModeApplicationCoordinator.cs：同步事务/模式失效互锁（Task 3）。
- Modify Core/RunController.cs及控制器测试：同步排空、来源核对和变更中止（Task 4）。
- Modify App/MainViewModel.cs、MainWindow.xaml/.cs、Core/PresentationState.cs及展示测试：用户编辑/状态/生命周期（Task 5）。
- Create Tests/FakeOfficialOffsetSession.cs、OfficialOffsetTests.cs、OffsetSyncTests.cs；扩展已有Store/Eligibility/ModeApplication/Controller/Presentation测试与Program注册。Fake只在Tests。
- Create docs/official-core-offset-protocol-evidence-2026-11-16.md：静态/专项验证证据表（Task 0）；真实适配器文件仅在证据与许可通过后创建（Task 6）。
- `.tools/build-environment/RunOfflineTests.ps1`仅在获运行授权时新增，沿用CompileOnly.ps1进程隔离；不得修改CompileOnly使其隐式运行测试。

下面Core/App/Tests均指`src/PerformanceTuner.Core`、`src/PerformanceTuner.App`、`tests/PerformanceTuner.Core.Tests`。所有Task结束均更新根README/AGENTS、勾选实际完成项，不提交。

---

### Task 0：只读协议证据与真实接入门槛

**Files:** Create docs/official-core-offset-protocol-evidence-2026-11-16.md；参考既有investigation文档，不重复已做全目录/二进制扫描。
**Produces:** 每项Verified/Unknown/Unsupported证据及准确来源，不生产可调用载荷。

- [ ] 将既有CoreClockOffset、100/70/150文件证据和受保护方法限制引用到表中；三组与逻辑模式、选用档案仍Unknown，不抄猜测映射。
- [ ] 从未查看的官方静态材料继续有限读取，分别核对当前读取/订阅、单字段保存、身份/权限、单位/范围、保存/活动生效、UI通知、原子预期状态、通知顺序。没有可解释证据就保留Unknown；不能通过发送未知MQTT请求探路。
- [ ] 记录每个真实操作潜在副作用（查询是否可能autosave、官方保存位置等）。全字段覆盖但不能保留未知字段/阻止并发覆盖，判Unsupported。
- [ ] 给出门槛：Task 1–5可离线开发且生产Unavailable；Task 6必须所有相关证据齐备、用户专项许可。静态不足时停止相应真实接入，列准确缺项，不重做已失败的保护方法分析。

### Task 1：窄偏移契约与报告来源

**Files:** Create Core/OfficialOffsetContracts.cs、Tests/FakeOfficialOffsetSession.cs、OfficialOffsetTests.cs；Modify Models.cs、RecommendationEligibility.cs、SweetSpotTests.cs、EligibilityTests.cs和共享TestData（仅实际受影响定义）、Program.cs。

**Interfaces（先冻结以下签名，再给后续任务）：**
- `OfficialOffsetEvidence(OperatingMode Mode, string ProfileId, string SourceId, string ProtocolRevision, int CoreOffsetMHz)`：验证、get-only与JSON构造。它是报告作用域，不含可重放权限。
- `OfficialOffsetSnapshot(OfficialOffsetEvidence? Evidence, OperatingMode? ActualMode, string? SessionId, string? StateToken, int? MinimumMHz, int? MaximumMHz, bool IsFresh, bool ConcurrencyVerified)`：运行时证据，token只在当前会话使用；未知不能算可写。
- `OffsetChangeImpact { NonActiveSavedOnly, ActiveStateChanged, Unknown }`。
- `OfficialOffsetChange(OperatingMode? Mode, string? SessionId, long Sequence, OffsetChangeImpact Impact)`：Sequence由已确认协议提供/适配器验证，不猜排序。
- `OfficialOffsetWrite(Guid OperationId, OfficialOffsetSnapshot Expected, int CoreOffsetMHz)`。
- `OffsetConfirmation { Unknown, Confirmed, NotApplicable }`；`OfficialOffsetWriteResult(ControlStatus Status, OffsetConfirmation Saved, OffsetConfirmation Applied, OfficialOffsetSnapshot? Readback, string? Reason)`。Saved不能NotApplicable；Applied只有确认未活动档才NotApplicable，状态/原因矛盾拒绝成功。
- `IOfficialOffsetSession : IAsyncDisposable`：`event Action<OfficialOffsetChange>? Changed; ReadAsync(OperatingMode mode,CancellationToken token): Task<HardwareResult<OfficialOffsetSnapshot>>; SaveAsync(OfficialOffsetWrite request,CancellationToken token): Task<OfficialOffsetWriteResult>`。首次Read须建立订阅再取得一致快照；断连立即Unknown通知。Save在同一可信官方控制边界原子核对Expected与保存/生效，做不到返回Unavailable。
- `OfficialOffsetGuard.Validate(snapshot,mode): EligibilityResult`，`Matches(report,current): EligibilityResult`：验证来源、模式、档案、单位已规范MHz、范围/新鲜度等；报告与当前比较来源/协议/档案/偏移，不比较历史SessionId/StateToken。
- ScanRequest构造末尾增加可空`OfficialOffsetEvidence? officialOffset=null`和get-only OfficialOffset属性；无来源只可历史/失败表达，不能启动真实写入。
- RunReport.CurrentFormatVersion=2；JSON可读1/2，1不可启用，2缺来源只能是未开始/失败且无推荐的记录，不提升资格。MeasurementPoint、ModeSettings/RecoveryRecord格式不改。

- [ ] 先写模型/契约用例，断言：`UnknownOffsetDoesNotBecomeZero`（无Evidence不可写），`ZeroIsKnownOnlyWithEvidence`，`EvidenceScopeRejectsWrongMode`，`V1ReadableButIneligible`，`V2RoundTripKeepsEvidence`，`SameOffsetDifferentProfileRejected`，`OldSessionCannotAuthorizeWrite`。v1数据用固定原格式JSON，不用新构造器偷偷生成v2。
- [ ] 按验证流程执行对应用例红灯（只有获许可后）；否则保留测试源码、不宣称红灯。
- [ ] 实现上述最小契约及Unavailable；Unknown读值不填0，Unavailable.Save无写入。现有资格函数保留所有结构/恢复/来源核对，v1直接拒绝启用；v2核对request与evidence偏移/模式一致。
- [ ] 更新原有效夹具为v2且具可信fixture证据；保留旧v1历史用例，所有构造调用方逐个检查，不统一替换全部数字1（settings/recovery仍1）。新增用例注册到console runner。
- [ ] 运行模型及原推荐测试绿灯或记录未授权；静态审查后交接冻结签名。

### Task 2：格式兼容与只减不增的关闭启用路径

**Files:** Modify Core/JsonStore.cs、HardwareContracts.cs、Tests/StoreTests.cs、FakeHardwareSession.cs的内存store及Program；契约使用Task 1。
**Produces:** `IPerformanceStore.ClearEnabledIntentAsync(OperatingMode mode, Guid? expectedRunId, CancellationToken token): Task<StoreResult<ModeSettings>>`；JsonStore及包装器/内存store同步实现。expectedRunId=null仅匹配当前已关闭，无条件关闭未知引用不允许。

- [ ] 先写用例：v1报告可读但正常启用拒绝；v2往返；未知报告版本不覆盖；settings/recovery版本仍1。断言旧有效v1启用引用不能应用，但可通过窄路径清除指定引用，`EnabledRunId=null`且其他参数/模式不变、历史报告不改。
- [ ] 补失败用例：目标run id变化→Conflict；当前文件或previous损坏/未知格式/身份错→失败且字节不变；旧引用失格不是文件结构损坏；正常SaveSettings仍拒绝失格引用。
- [ ] 改Deserialize按T支持版本，不把所有文件全局改2。报告保存/备份/取消/原恢复快照冻结/防reparse等既有保护保留。
- [ ] 实现ClearEnabledIntent：在既有store锁内从文件读取并验证结构/来源和备份；发布前后核对旧文件未变，仅指定EnabledRunId从预期值变null。允许旧引用因缺v2来源失格，不能增启用、改其他字段或放宽正常保存；返回更新设置可能仍含其他旧引用，调用方不能据此启用。损坏/冲突拒绝且不自动修复。
- [ ] 保留.previous.json及原子发布/读回失败语义；该路径可能已落盘但回查失败，不返回成功或盲回滚。跨进程TOCTOU保障仍须接入前核实，不能以同实例锁宣称解决。
- [ ] 按授权验证全Store/Eligibility回归，新增fixture只写工程内.test-data；缺运行授权只记录未运行。

### Task 3：同步事务与推荐失效

**Files:** Create Core/OffsetSyncCoordinator.cs、Tests/OffsetSyncTests.cs；Modify ModeApplicationCoordinator.cs、ModeApplicationTests.cs及Program。
**Consumes:** Task 1 IOfficialOffsetSession及Task 2 ClearEnabledIntentAsync。
**Produces:**
- ModeApplicationCoordinator构造末尾可注入`IOfficialOffsetSession? officialOffsets=null`，缺适配器实际Apply拒绝；新增`InvalidateRecommendationForModeAsync(OperatingMode mode,string reason,CancellationToken token): Task<ControlResult>`，只清意图，不物理恢复；`ObserveOfficialOffsetChange(OfficialOffsetChange change): void`在等待锁前立即锁存作用域失效。
- `OffsetEdit(Guid EditId, OfficialOffsetSnapshot Baseline)`，`OffsetSyncPhase { Unknown, Ready, Editing, Submitting, Saved, PendingVerification, Conflict, Failed, Stopped }`，`OffsetSyncView(OperatingMode Mode,int? ConfirmedMHz,string Draft,OffsetSyncPhase Phase,OffsetConfirmation Saved,OffsetConfirmation Applied,string? Reason)`。
- `OffsetSyncCoordinator(IOfficialOffsetSession official, ModeApplicationCoordinator modes)`；`event Action? StateChanged; event Action<OfficialOffsetChange>? OfficialChanged; GetView(mode): OffsetSyncView; RefreshAsync(mode,token): Task; BeginEdit(mode): OffsetEdit?; UpdateDraft(edit,text): void; CancelEdit(edit): void; CommitAsync(edit,token): Task<OfficialOffsetWriteResult>; SuspendForRunAsync(token): Task<IAsyncDisposable>; StopAsync(): Task`。
- SuspendForRun返回一次性拥有的暂停令牌，关闭同步入口并排空在途；Dispose只释放自己，不能恢复安全blocked/stopped。

- [x] 先写fake序列用例：已读三档值分别100/70/150仅用于fixture；初始化写次数0；同值写次数0；官方通知写次数0；空/负号/越界不提交；非活动保存不切档且Applied=NotApplicable。
- [x] 补作用域/失败断言：旧Edit在Cancel/切档/换档案/断连后Commit不能写；乱序与旧Session通知不降级新值；未知顺序先标未知重读；超时/取消请求已发送→PendingVerification、无重试；保存确认但未确认活动生效→不返回双重成功。
- [x] 同步事务锁只管理一次提交；Commit先持有sync gate，再暂停并排空modes，执行Invalidate关闭该模式旧启用意图并持久化，重读核对Expected才Save。关闭失败/来源不可信/协调器blocked禁止Save；最后只释放拥有的暂停。没有可信store时读显示可用，但同步编辑不可提交。
- [x] 官方通知先同步锁存取消编辑/失效，在途Save即使晚到也不标新状态成功；后台异步处理要捕获错误/释放资源。先立即锁存modes作用域失效并发出OfficialChanged给runs，再异步持久化；不得持sync锁等待RunController整轮结束。调用modes的作用域失效入口，再异步清意图；首次只读初始化无自动关闭/重启推荐，但应用仍需当前来源匹配。
- [x] 复用modes全局模式generation并增加每模式配置generation；同模式变走又变回仍取消原应用，非活动纯保存不误增当前操作generation。Apply/读回/成功发布边界检查两者和可信当前OfficialOffset；SameReport加入来源比较。不能借DisableForModeAsync恢复旧值。
- [x] 补回归断言：在途推荐+同模式外部变更→无生效成功/无旧值抢回；清意图保存失败→blocked且RestoreCalls=0；其余模式设置保持；历史相同偏移不同档案仍拒绝；普通重复通知不误中止。
- [x] 按验证流程完成离线编译/测试：204/204通过（1个既有CS0649警告）；独立只读复核无Critical/Important问题。源码审查核对锁顺序sync→modes、官方回调立即失效后排队处理。

### Task 4：测算固定来源、排空与外部变化

**Files:** Modify Core/RunController.cs、Tests/ControllerTests.cs、FakeHardwareSession.cs及Program。
**Interfaces:** RunController构造末尾`OffsetSyncCoordinator? offsets=null`；`StartAsync(ScanRequest,CancellationToken)`保持；缺offsets拒绝实际测算。新增`NotifyOfficialOffsetChanged(OfficialOffsetChange change): void`即时取消/锁存；RunController仅订阅OffsetSyncCoordinator.OfficialChanged一次，App只处理显示，不二次转发。

- [x] 先写`RunDrainsOffsetCommitBeforeSnapshot`：暂停fake Save再启动请求，断言Snapshot/Measure/Write计数0直到同步结束并重新核对；旧请求来源/偏移不符则无硬件写入。
- [x] Execute先取得offsets.SuspendForRunAsync，再modes.SuspendAsync，再核对官方当前来源与固定request；顺序与Task 3一致。首笔写入前核对模式/选用档案/偏移/来源及原安全门槛；后续临时硬件适配器的opaque预期状态也必须实际绑定该档案和偏移，读取后再检查不替代原子写前检查，做不到仍拒绝真实控制；不从报告补来源。
- [x] 当前轮模式/档案/偏移变化或Impact Unknown取消并锁存冲突；NonActiveSavedOnly且证明其他模式则只更新其UI。即使变化又变回也不解除取消。每档请求偏移不修改。
- [x] 在CPU/GPU扫描、组合末尾、恢复期间分别注入变更：断言无下一档抢回、无Completed/新推荐发布，物理恢复Conflict不覆盖外部状态；非活动纯保存正常完成。保留迟到完成不发布成功、失败清新推荐、finally恢复及清理令牌。
- [x] 新生成报告用RunReport.CurrentFormatVersion、来源原样保留；测算结束先清理、再释放自己拥有的暂停，退出/blocked不重新启用。未测试实际恢复时不宣称恢复验证。
- [x] 按授权运行全Controller/ModeApplication回归。

### Task 5：WinUI编辑结束提交与状态展示

**Files:** Modify App/MainViewModel.cs、MainWindow.xaml/.cs、Core/PresentationState.cs、Tests/PresentationStateTests.cs及Program；不动图表数据算法。
**Interfaces:** MainViewModel新增`BeginOffsetEdit(): void; UpdateOffsetDraft(string text): void; CommitOffsetEditAsync(): Task; CancelOffsetEdit(): void`，查询`OffsetStatusText`/`CanEditOffset`。XAML GotFocus/Enter/LostFocus调用这些入口，setter不直接Save；模式切换在改变SelectedMode之前Cancel，Enter+随后LostFocus只提交一次。

- [x] 先在纯展示/编辑状态测试断言Unknown不显示官方0、Ready显示官方确认值；Begin/Update无写；Enter/LostFocus触发同Edit只提交一次；切模式取消，不把旧草案写新模式。
- [x] MainViewModel组合UnavailableOfficialOffsetSession、modes和OffsetSyncCoordinator、runs；生产null store/其他Unavailable保持。启动异步读三模式失败显示未知，不用报告反填身份、不生成fake值。
- [x] 核心偏移独立显示官方确认值/编辑中/同步中/保存或生效未确认/失败原因，CPU/GPU限制草案文案仍非实测。未知/无可信store/测算/在途/blocked/stopped禁用偏移写入口。已有所有硬件按钮安全条件不得因同步UI而放宽。
- [x] 官方变更由OnUi显示；OffsetSyncCoordinator.OfficialChanged唯一通知Task 4，不让App二次转发；刷新值不触发编辑事件回写。图表仍只在报告引用变更更新，无报告空态不画曲线。v1展示“历史报告，缺官方来源，不可应用”。
- [x] 完全退出先禁新编辑、取消未提交草案、Stop offsets等待在途得到最终/未知状态，再停止runs/modes并释放订阅；已官方保存的偏移不恢复。请求无法确认结果时明确保留未知，后续启动只读核对，不重放。托盘仅隐藏窗口，保留订阅，恢复不重新提交草案。
- [x] 执行授权范围内展示用例和编译/GUI检查；当前无新的许可则只静态检查并记录。生产应仍未知/禁用，不能用演示数据验收真实同步。

验收记录（2026-11-19）：源码接线、Tests/App 离线构建与 223/223 离线回归已完成；勾选仅指已实现且在许可范围内核对，不代表 GUI/真实同步验收。两个审查修订有红绿日志，初始展示用例不补称完整 TDD 过程。主线程已获用户授权发起 GUI 尝试并枚举到窗口，自动交互访问受工具权限限制，未取得截图或成功交互，待手动验收；用户授权不等于工具已许可。详见 [Task 5 交付报告](../../official-offset-ui-task5-2026-11-19.md)。

- [ ] 完成 GUI 实际输入、焦点/辅助功能、后台与退出未知结果提示验收；2026-11-19 已授权尝试启动并枚举到窗口，但工具返回 `Computer Use was not approved to use app`，未取得截图或成功交互，待用户手动验收，不用离线替身替代。

### Task 6：有条件的官方适配器及专项真实验收

**Files:** 仅门槛通过后Create App/OfficialOffsetSession.cs（具体官方消息常量/结构必须依据Task 0证据），Modify MainViewModel组合根；测试协议解析fixture放Tests，不附个人完整配置。更新证据文档和README/AGENTS。
**Produces:** Task 1的真实IOfficialOffsetSession；没有门槛证据就不创建可发送的真实适配器。

- [ ] 先核对Task 0所有必需项有具体证据。缺认证/原子预期状态/选用档案/单位/保存与生效确认等任一项，则保留Unavailable并列缺项，不自行换直接JSON/UI/DLL写法。
- [ ] 有完整协议后先用脱敏官方样例做解析fixture：主题/版本/模式命名空间/选用档案/范围/顺序/响应匹配；无效输入明确Unavailable/Failed，不能将属性名相同作为协议确认。
- [ ] 实现单字段Save，其他字段保持；若仅整份档案协议，需原子保留未知字段及并发证据，否则不开放。首次读取与订阅一致、断连撤销可信状态，Session变化不重用预期token；超时后重读不重发。
- [ ] 单独向用户说明本次真实查询的副作用并取得许可；先只读核对三档实际映射/选用档案/偏移、范围与通知，不修改数值。官方自己保存可能写C盘，许可必须明确，不能宣称目录外零写入。
- [ ] 再取得逐次真实写入联调许可，告知准确模式/档案/旧值/目标值/保存位置和恢复方式；不猜安全测试值，不做压力负载。核对活动保存+生效+官方UI通知、非活动只保存不切档、退出后官方仍保留；复原也是参数写入，须纳入许可且冲突时不强写。
- [ ] 只有实测证据与离线/编译回归都达到门槛，才在组合根启用该适配器。单独偏移接口验证不开放CPU功耗、GPU锁频、测算负载或物理恢复接口。

## 每项的验证流程（命令为未来授权后使用，本计划未执行）

1. 先测试源码→获许后编译并运行红灯→最小实现→同用例绿灯→全部既有回归→静态/独立任务审查；缺运行许可停在源码，不宣称TDD或测试通过。
2. 编译命令在工程根：`& '.\.tools\build-environment\CompileOnly.ps1' -Project Core`、`-Project Tests`、`-Project App -BuildOnly`；无联网restore，失败先定位，不擅自下载/运行系统安装器。
3. 获离线测试专项许可后新增独立RunOfflineTests.ps1（`param([string]$Filter)`），复制现有进程环境隔离路径/开关，不直接执行CompileOnly。运行已build的`.build/bin/PerformanceTuner.Core.Tests/Release/net10.0/PerformanceTuner.Core.Tests.dll`经工程内.tools/dotnet/dotnet.exe；将测试过滤参数支持放Program（`--filter <TestName>`只选精确用例，空参数/未知参数/未匹配非零退出，不改变默认全跑）。保存日志到.tools/build-environment/logs，缓存/TEMP/用户路径均工程内，不永久设置环境。
4. `RunOfflineTests.ps1 -Filter '<TestName>'`红灯期待非零且对应断言失败，绿灯期待1/1 passed退出0；无Filter期待所有注册用例通过、失败数0退出0。单独编译不算执行；当前109入口是初始基线，新增数量从Program实际统计，不预报虚构通过数。
5. GUI/真实接口各自另许；截图与进程存在不替代交互结果/真实读回。日志空不等于系统无内部写入记录。

## 自审与执行交接

- 规格覆盖：启动/双向读写/结果确认Task 1、3、5、6；旧推荐失效Task 2、3；测算Task 4；协议与许可Task 0、6；持久化兼容Task 1、2。
- 五项Review Focus均有Task相应用例/禁用门槛，模型来源与运行时token分开，settings/recovery仍v1，调用签名在本计划定义。
- 顺序Task 0→1→2→3→4→5；Task 6条件执行，不能把其未完成当作真实同步已实现。无需新工程/新工作树，保留现有目录和未提交状态，不主动切换Git或写目录外。
- 用户已要求倾向子代理，执行时按此保留：一任务一个边界明确的子代理，主协调者负责文档/共享注册及集成，关键串行任务不并发；主协调者自己完成计划自审，不把计划自审外包。
- 本次仅写计划及文档，产品代码未变。请用户核对计划后再执行；构建/离线测试/官方联调仍各自需要明确运行许可。