# 性能测算模块：无人值守离线修复、文件整理与本地提交计划

> **给 Goal 执行代理：** 按 `magpie-skills:executing-plans` 逐任务执行；允许一个子代理做独立侧项。以本计划的无人值守、文件范围和异常处理规则为准，不要求用户逐批确认。允许按T7按内容分组创建多条本地Git提交，禁止自动push或重写原有历史，不建工作树。使用下面的复选框及运行目录中的进度记录续接工作。

**Goal：** 完成现有测量结果读取、历史兼容和失败展示的有限离线核验与必要修复，整理可安全整理的文件和目录，将归属明确、依赖完整且已验证的工作区改动整理为本地Git提交；其余问题留有记录，最后统一汇报路径变更、提交清单和push提醒。

**Architecture：** 复用现有C#读取器、PowerShell验证包装和假设备测试。先核事实与调用链，再运行一组有针对性的离线回归；没有明确缺陷就不改产品。通过目录索引、根说明精简和少量有依据的归位整理工程，固定输入/现场原件保持原位置与字节；最后按真实依赖组织本地提交，不伪造历史开发顺序。

**Tech Stack：** 现有.NET 10 / C# / WinUI 3项目、PowerShell 7、工程内SDK及NuGet缓存、CodeGraph。没有新增依赖、服务或后台调度器。

**Spec：** 用户2026-12-07要求：“现在先放一边……写个 Plan.md 计划，用于 goal模式……全程无人值守……如果出现问题可以单独记录，等计划跑完再告诉我。”随后补充文件/文件夹整理、整个项目的Git commit整理、最后提醒push并报告整理路径；供应商429/524等错误等待3–5分钟再重试，不暂停计划。用户进一步明确“commit 可以多条记录”。本文件同时定义任务范围和验收条件。

**当前状态：** 计划已编写，尚未开始执行。编写本文件不等于启动Goal。后续明确要求“按Plan.md启动Goal”时，再创建或接续目标；不自行设置用户未指定的token预算。

## 1. 无人值守执行约定

1. 开始后不通过问答、权限请求、人工审核或等待用户来推进本计划。不因一个子任务失败而结束整轮；记录原因，跳过依赖它的步骤，继续独立任务。
2. 需要现场、提权、当前官方配置/凭据、额外权限、新依赖或用户产品决定的事项，直接记入`issues.md`，状态为`deferred`；不得猜测授权、改安全门槛或假装完成。
3. 已有行为契约明确的普通实现细节由执行代理决定。结果可能改变功耗、模式、温控、恢复或正式成绩语义时，不自动作决定，留到最终汇报。
4. 非阻塞进度提示可以简短发送，不夹带问题，不用中间final回复交还任务。问题和决策需求集中到最终报告；用户主动取消或改变要求时遵循最新指令。
5. 只做下面这轮有限任务，不自行扩成全项目重构、全部功能开发或无止境逆向。没有发现明确问题也是有效结果，不为“有产出”制造修改。
6. 同一代码问题最多两轮有证据的修复尝试；仍失败则保留日志和补丁，撤销仅本轮未通过的改动后记录待办。全轮最多处理三个独立缺陷；其余列入后续清单。供应商暂时故障按下节延迟重试，不占代码修复次数；明确权限拒绝、策略阻断、无效参数或认证失败记录后跳过，不用重试绕过。
7. 每完成一步更新进度。平台中断、上下文压缩或自动续接后，读取已有状态继续；不能承诺平台不会中断，但不得重新执行已完成的步骤或把部分结果说成完整成功。

### 上游供应商暂时故障

- 适用可识别的429限流、524超时、同类明确可重试的供应商服务暂时不可用或临时连接中断。不把代码测试失败、403策略拒绝或本地程序错误当供应商故障。
- 每次失败把时间、工具/代理、状态码、尝试次数、任务、结果是否未知、下一次可重试时间记入`RunDir/provider-retries.jsonl`。默认首轮等3分钟，第二轮等4分钟，后续等5分钟；有效`Retry-After`在3–5分钟内则采用它，若要求更长则尊重更长时间，不提前冲击供应商。
- 等待期间做不依赖该供应商的本地任务；没有独立任务时按不超过60秒的短轮询等待，到达记录的时间才重试。不得因单次429/524把Goal设为paused、向用户提问、提前发final或改用循环高速请求。
- 每个请求最多三次延迟重试（首次调用之外）；第三次重试仍失败则保留日志，将该侧项记为`failed_logged/deferred`，继续整轮。后面有可用本地替代时采用替代，不无限等待，也不在结尾偷偷补一轮。
- 重试只读请求可以直接重发。超时发生在创建代理、编辑、移动或commit等操作后，先核文件、Git HEAD或已返回的代理编号，确认是否已完成；未知结果不盲目重复写入或生成第二个代理/提交。能接续已有代理就接续，不能确认则登记并继续其他任务。
- 如果故障使当前模型/整个平台根本不能再运行任何工具，先前持久化的`progress.md`和重试时间是续接依据；这是平台限制，不冒称已经等待、重试或完成。本计划不创建外部定时器/自动化来绕过限制。

## 2. 固定边界

- 工作根：`D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​`；最后两级各含两个U+200B，使用实际cwd，不手抄替换路径。写入只限此工程。
- 现场模式对照已搁置。本轮不打开官方窗口或测算App，不使用GUI工具，不连接官方服务，不请求UAC，不读当前官方配置/凭据/设备，不执行CPU/GPU负载、固件读回或恢复。
- 不运行`-QueryService`、`-RunPrepared`、正式`-Prepare`、任何捕获/测量入口，不复用旧许可、已消费包或历史`Run-Once.ps1`。官方页导航和自动保存行为不继续调查。
- 不改80/95/90°C温控、50ms目标/100ms限制、60/75/80 W目标、5/20秒短诊断预算、模式匹配、信任边界、完整退出/清理/恢复条件、GPU启动顺序或正式能力开关。不在产品/硬件流程增加新的阈值、重试、自动切档或恢复方式；供应商工具请求按上一节单独处理。
- 产品修复只限本计划列出的读取/展示/兼容问题；另允许T5的文档、目录和必要`.gitignore`整理及T7本地提交。不引入新结果格式、硬件后端、真正平均频率、推荐、多档扫描或新UI功能。
- 旧包、指针、构建、现场原件、验收报告和被包/清单固定引用的路径保持原位置与字节；不“修正”历史SHA、失败状态或恢复回执。固定`g60/gmp/gfd/gb/gu/gj/grh/rr`及其既有文件不覆盖。根README/AGENTS按T5归档完整旧版后可精简，这是文档整理的具名例外。
- 禁止无过滤C#测试总入口；该入口包含真实负载。每次只传一个经核实的精确`--filter <TestName>`；用例不存在就记录，不能改为全量运行。
- 不下载/安装依赖，不改系统环境，不自动push，不重写执行前的commit、不强推，不建工作树，不重建CodeGraph索引。T7允许本地commit，覆盖此前“本计划不提交”的限制；不会自动添加remote。不开`git clean`、`reset --hard`或递归删目录；T5允许已核路径的可追溯归位，不以清理为由丢弃数据。工作区已有改动不回滚。
- 开始读全局AGENTS/RTK及根README最新状态；目录有README先读。代码定位先CodeGraph，未覆盖部分再定点`rg`。不重新读巨大的历史说明或整份归档。
- 最多主代理＋一个子代理同时工作，写入范围分离；关闭已完成代理。子代理不可用时主代理继续，不因此等待用户。

## 3. 文件、状态与异常记录

启动时生成一个`RunKey`（北京时间到秒＋Guid短段），保存后全程复用：

| 位置 | 用途 |
| --- | --- |
| `.tools/goal-offline-20261207/<RunKey>/` | 本轮唯一资料根，下文简称`RunDir` |
| `RunDir/README.md`、`progress.md` | 目标、运行编号、任务状态、完成证据、下一步 |
| `RunDir/issues.md` | 问题、跳过原因、影响、原始日志、后续人工事项 |
| `RunDir/provider-retries.jsonl` | 供应商故障与等待/重试记录，区分未知结果 |
| `RunDir/before/`、`protected-before.json` | 实际开工字节及修改前备份 |
| `RunDir/feature-status.md`、`findings.md` | 当前功能矩阵和有限源码核对 |
| `RunDir/file-organization.json`、`file-organization.md` | 整理前后路径、动作、摘要、引用检查、保留原因 |
| `RunDir/git-before.json`、`commit-plan.md`、`commits.json`、`git-summary.md` | Git起点、依赖分组、实际本地提交、剩余改动与push提示 |
| `docs/project-map.md`、`docs/history/<RunKey>/` | 精简的项目导航及根说明完整旧版，T5创建前检查冲突 |
| `RunDir/Verify.ps1`、`Build.props`、`logs/` | 现有包装的本轮副本和验证日志 |
| `.build/goal-<RunKey>/`、`.build/goal-env-<RunKey>/` | 独立验证构建及进程环境，不作为现场部署 |
| `RunDir/verification.json`、`protection-final.json`、`result-report.md` | 验证、保护结果和最终报告 |

状态只用`pending / running / retry_wait / done / failed_logged / deferred`。`retry_wait`是请求的等待重试状态，不是暂停Goal。每项记录开始/结束时间、输入及命令、退出码、证据路径；`failed_logged/deferred`不写成测试通过或功能完成。没有发生的步骤明确写“未执行”，不造日志。

`issues.md`每条至少包含：编号、所属任务、现象、已证事实、影响、尝试次数、为何不再继续、后续需要的条件。一般问题登记后继续；发现保护文件有意外变化时停止相关写入，不自动覆盖现场或他人改动，转做可安全完成的只读核对和最终收尾。

每次工具操作先保存必要的进度。恢复时核当前工作区及上一条运行状态：只接管本轮可识别的构建/测试进程，不重复启动同一作业。构建/测试正常等待以短轮询进行；达到明确超时后，只结束本轮启动且已确认不含设备操作的离线子进程，保留日志。测试单例建议120秒、构建单项目10分钟；不是测量流程的超时规则。

## 4. Review Focus

本轮优先检查以下实际已存在的契约，使用已有测试，只有明确缺口才补一个小行为测试：

1. 未发功耗请求的基线拒绝，应显示具体原因及“无需恢复”，不能伪装成清理失败或仍显示本次已设75 W。
2. 旧V1/V2共同记录重读，不改原件、不自动续GPU；独立恢复可以解除对应历史阻止，但不能把旧失败改成成功。
3. 原件缺失、身份/摘要矛盾或恢复回执撤销，仍应拒绝或保持阻止；不能为通过回归而放松检查。
4. 60/75 W短诊断不能成为七套成绩，部分温度/功耗窗口不能补零或编造成完整计分。
5. CPU完整成功且清理/本轮恢复确认并保存检查点后才能GPU；保存失败、取消、未完成收尾必须保留事实。

## 5. 执行任务

### T0：建立本轮状态和保护

- [ ] 读取本计划、当前指令、根说明最新状态；确认本轮是离线Goal，没有继承现场待批准步骤。
- [ ] 创建唯一`RunDir`及README、progress、issues。原目录存在且属于未结束的同一运行时续接，不另起一套。
- [ ] 记录实际Git分支/HEAD、local refs、remote名称、upstream、staged/unstaged/untracked及ignore规则到`git-before.json`，不联网fetch、checkout/reset或改配置。2026-12-07计划编制时只有两条commit、25个已跟踪改动、140个未跟踪文件，无remote/upstream且暂存区空；这只是历史快照，执行时重新核实。不写出URL中的认证信息。
- [ ] 保护范围为拟读写的src/tests/项目文件、生产PS、三个基准指针、所用旧报告/原件清单及固定构建入口；复用最近清单作参考，但以开工实际字节记录，不重hash整个Archive或所有旧构建。纳入拟整理路径，区分不可移动原件和可整理文档。
- [ ] 备份根AGENTS/README及每个拟修改文件。未备份的旧文件不得写入；新文件记入写入清单。验证所有输出位置均在工程内。

**产出：** 可以断点续接的运行目录、实际基线、空问题登记。T0失败时记录具体原因，继续能够只读完成的T1/T2，最后汇报；不开始无法安全保存的修复。

### T1：整理当前功能和剩余缺口

- [ ] 有限阅读以下既有报告及其引用的终态/摘要，避免重新做已经完成的温度全量分析：
  - [失败提示修正](.tools/gcu-failure-details-20261206/result-report.md)
  - [共同运行95°C温停](.tools/gcu-controlled-scope-20261206/acceptance/result-report.md)
  - [75 W短诊断](.tools/gcu-monster-package-20261206/acceptance/result-report.md)
  - [60 W写入前拒绝](.tools/gcu-monster-60w-package-20261206/acceptance/result-report.md)
  - [已结束的模式A/B对照](.tools/gcu-mode-manual-open-20261207/acceptance/result-report.md)
  - [最近离线验证汇总](.tools/gcu-monster-60w-implementation-20261206/verification-summary.json)
- [ ] 在`feature-status.md`逐项区分：源码实现、离线验证、真实成功、真实失败/保护路径、尚未验证。每项链接现有证据；不把服务缓存当硬件新鲜读回，不把短诊断当共同成绩。
- [ ] 只文件核对`app-input-baseline.json`、`monster-input-baseline.json`、`monster60-input-baseline.json`三个固定指针所引用的包是否存在、编号/原包摘要是否匹配，列明它们对应的构建与用途。旧共同基准不能因新60实现存在就被视为已更新；不修改指针、不运行包核验CLI或重新Prepare，不重复全量输入哈希。
- [ ] 把办公/游戏报告差异、MainOption最初全零来源、物理温升原因、60 W真实负载/恢复、完整CPU→GPU成功等尚待现场的问题登记为deferred。只记录，不继续逆向或启动现场。

**产出：** 一份可读的功能/证据矩阵。资料缺失只影响对应行，其他行继续。

### T2：有限核对结果读取与显示

**允许调查及必要最小修改的所有者：**

`src/PerformanceTuner.Core/GcuCpuStageResult.cs`、`GcuDiagnosticHistory.cs`、`GcuDiagnosticHistory.Recovery.cs`、`CpuStageManifestReader.cs`、`CpuGpuHistoryReader.cs`、`CpuGpuMeasurement.cs`；`src/PerformanceTuner.App/CpuGpuMeasurementRunner.cs`、`MainViewModel.CpuGpu.cs`；对应`tests/PerformanceTuner.Core.Tests/`用例。

- [ ] 先CodeGraph核调用路径，按五项Review Focus对照当前代码与已有测试，不漫游其他子系统。
- [ ] 明确旧持久化投影的完整序列化比较仍保留；新增显示信息不能污染旧Stage或改变磁盘记录。确认读取失败不会变成“允许继续”。
- [ ] 把发现写入`findings.md`：具体输入、当前行为、期望契约、文件/符号、最小复现方法。没有证据的猜测只进issues，不据此加校验或重构。
- [ ] 选出最多三个能用纯文件或fake对象复现的问题进入T4；没有明确缺陷就保持产品不变。

**产出：** 有限结论及可复现候选。真实硬件控制实现和生产PS只读，不改执行策略。

### T3：一次代表性离线回归

- [ ] 先读[入口核对](.tools/goal-plan-20261207/execution-entry-review.md)及现有包装。复制`.tools/gcu-monster-60w-implementation-20261206/Verify.ps1`和`Build.props`到`RunDir`，只调整本轮资料根、构建根、环境根及相对根解析；不要执行旧包装来把日志写回旧交付目录。
- [ ] 注意RunDir比原包装深一层：Verify取工程根需三级父目录，Build.props导入根配置需`..\..\..\Directory.Build.props`；不能把所有g60字样机械替换。Tests构建不产生独立CpuCalibration.dll，默认只跑白名单中的历史测试，不额外执行History CLI，也不把旧DLL检查称为新源码验证。
- [ ] 使用工程内`.tools/dotnet`和`.packages`、离线NuGet配置。TEMP/TMP/USERPROFILE/APPDATA/LOCALAPPDATA/DOTNET_CLI_HOME/XDG等进程目录指向本轮D盘环境，关闭遥测；不改系统环境。依赖缺失记deferred，不联网补装。
- [ ] 新目录只Restore/Build一次Tests。逐一核对入口报告的精确测试白名单及fake/纯文件边界，再用包装`-Step Test -Cases <精确名称数组>`逐进程运行；底层必须是一个`--filter`，不空值、不通配。
- [ ] 代表性覆盖读取完整/安全区分、模式拒绝提示、旧历史不改写、V1/V2隔离、撤销恢复证据、CPU检查点与GPU顺序、短诊断身份/不计分。复用已有测试，不重复全部95项C#及278项PS。
- [ ] 测试内部若使用既有`.build/.../<新Guid>`或`.test-data/gmp/<新Guid短段>`临时根，只能新增唯一fixture子目录，必须核实不覆盖旧文件并列入新增清单；会写真实生产results/packages或调用未知副作用的用例跳过并记录。
- [ ] PowerShell仅选入口报告中已核实的纯离线组；对路径硬编码、会改生产模拟目录或不能隔离的组不运行。普通AST解析可以只解析不执行。既有测试完全覆盖且本轮无PS改动时，不为凑数量重复PS回归。
- [ ] 分别记录通过、失败、超时、跳过。失败进入T4，其他独立用例继续。没有源码变化或新的失败依据，不重复已经通过的测试。

**产出：** 本轮精确回归日志和验证摘要。构建失败不触发宿主试验，功能清点、可行文件整理、只读Git评估和最终收尾仍继续；不能为了提交绕过失败。

T3命令形状如下，`$runKey`必须取T0已保存的值；准备好隔离副本和进程环境后才执行。每条命令完成后记录退出码，Restore/Build失败就跳过其依赖的执行，不无条件连跑：

```powershell
$pwsh = 'C:\Program Files\PowerShell\7\pwsh.exe'
$runDir = Join-Path $PWD ('.tools/goal-offline-20261207/' + $runKey)
$verify = Join-Path $runDir 'Verify.ps1'
& $pwsh -NoProfile -NonInteractive -File $verify -Step Restore -Project Tests
& $pwsh -NoProfile -NonInteractive -File $verify -Step Build -Project Tests
```

白名单固定24项；执行前核当前源码仍为fake/纯文件。逐项调用`& $pwsh -NoProfile -NonInteractive -File $verify -Step Test -Cases $case`。通过必须同时有exit0、`PASS <确切名称>`和`1/1 passed.`：

```powershell
$cases = @(
  'GcuCpuReaderSeparatesCompleteAndSafe', 'GcuCpuReaderExplainsRejectedMode',
  'GcuCpuRejectedHistoryShowsFactsWithoutRewriting', 'GcuCpuRejectionDetailsRequireVerifiedStableMode',
  'GcuHistoryBlocksMissingCompletion', 'GcuHistoryBlocksUnknownCleanup',
  'GcuHistoryBindsRunAndHashes', 'GcuHistoryRejectsSimulationForFieldRun',
  'GcuHistoryReadsCompletedNoLoadV1', 'GcuHistoryCliIsReadonlyAndRejectsInvalidArguments',
  'GcuRecoveryHistoryDoesNotReuseRevokedEvidence', 'GcuRecoveryHistoryOnlyUnblocksItsSourceRun',
  'GcuJointRunsAfterCompleteSavedCpu', 'GcuJointReadsV1AndV2WithoutMixing',
  'GcuJointRecoveryReviewIsTransient', 'Monster60ManifestRequiresMatchingRequestedKind',
  'Monster60HistoryRejectsMixedPowerAndRecovery', 'Monster60ProbeKeepsSingleSceneAndBudget',
  'Monster60ProbeKeepsGamingThermalPolicy', 'MonsterProbeBeginBudgetNeverExtendsTotal',
  'MonsterProbeFirstStopReasonWins', 'MonsterProbeEnergyFailureIsNotZero',
  'Monster60ProbeEntryKeepsIdentityOnEarlyFailure', 'Monster60ProbeFakeCaptureSavesTypedManifest'
)
```

PS可选组仅`ProfileSnapshot / OfflineFlow / PersistentMqtt / RecoveryProtocol`，单组调用副本`-Step Script -Cases <组名>`。入口报告列出的其他组会写旧交付或生产工具的测试目录，默认跳过。旧Deployment-Audit会写回旧g60审计文件，本轮不调用。

### T4：只修复已经复现的离线问题

- [ ] 对T2/T3的确认缺陷，先保存能体现用户行为的失败测试；失败应来自错误行为，不能只记录编译失败。
- [ ] 就近最小修改，只触及T2所有者及相关测试。保留错误处理、边界校验、旧格式、原恢复门槛和正式能力状态；不新增通用框架。
- [ ] 运行新测试及直接受影响的已有精确回归，确认红→绿。一个缺陷的修复未通过时，保存补丁/差异和日志，再恢复该缺陷本轮修改前的字节；不得连带还原用户或其他已通过改动。
- [ ] 仅当产品源码实际变化且测试通过时，先静态核对受影响项目及复制目标的输出范围，再按依赖顺序构建CPU/Host/App；用副本分别`-Step Restore -Project Cpu`和`-Step Build -Project Cpu`，Host/App同理，按实际受影响项目选择。输出不能隔离则deferred，不擅改生产路径迁就验证；不覆盖g60等旧产物，不更改`CpuPackage.ps1`、`MeasurementHistory.ps1`、Host部署绑定或三个基准指针。
- [ ] 新独立构建只用于验证，不能称为新的可现场执行部署。记录“新源码/构建与旧固定包的关系尚未重新绑定”；不自动Prepare、刷新基准或安排现场。

**产出：** 经过必要验证的小补丁，或有复现证据的未解决问题。没有缺陷则本任务标记done/no-change，不强造测试或代码。

### T5：整理文件、文件夹与项目导航

**文件范围：** 根README/AGENTS、`docs/project-map.md`、`docs/history/<RunKey>/`、`.gitignore`、本轮资料目录，以及静态确认不被构建/包/历史清单固定引用的普通文档或零散文件。产品代码的结构重组不属于整理目标。

- [ ] 一次性列出顶层及相关二级目录的用途、Git跟踪/忽略状态、是否为构建依赖或运行原件，形成目录清单。只对候选归位文件核引用；不全盘扫描/解压大归档，不对所有缓存做重复摘要计算。
- [ ] 创建`docs/project-map.md`，按产品源码、测试、设计/计划、运维脚本、工具依赖、构建缓存、测量证据和历史归档给出导航。`.tools`虽然有大量资料，也包含实际编译/运行依赖，不能整目录搬走或一律删除。
- [ ] 优先整理根README和AGENTS：将执行前完整原字节分别归档到`docs/history/<RunKey>/README-before.md`和`AGENTS-before.md`，保存摘要；核查两份根文件是否属于固定输入，属于则保持该文件不变，只在project-map提供导航。否则把根README改成当前功能/状态/目录/构建测试入口，把AGENTS改成仍生效的工程规则/目录/本轮工作状态，历史阶段长记录放归档链接。完整保留所有仍生效的用户规则，不靠历史段落中的旧“当前/下一步”恢复已搁置任务；分不清的规则原样保留。更新仍在使用的文档链接；归档原字节不改写，其相对链接按原工程根解释，用同目录README注明来源位置并提供导航，不为修链接改变历史副本摘要。
- [ ] 对确认需要归位且不影响固定输入的普通文件，先在`file-organization.json`登记原路径→目标路径、理由及所有引用；同一PowerShell中解析绝对路径并确认源/目标均在工程内，再使用`Move-Item -LiteralPath`或等价平台文件API，无覆盖、不跨盘、不合并既有目录、不跟随未知重解析点。目标使用具体最终路径，不能把工作区根本身或其含U+200B的名称纳入归位。更新所有调用/链接并核摘要；前置条件不满足就保留原位、记原因，继续下一个候选。
- [ ] 只因内容摘要相同不能删除“重复文件”；可能分别承担证据或依赖角色。历史报告、受保护原件及旧交付目录默认原位保留，用索引解决难找问题。来源不明的`rtk`等零散目录先识别再决定，不能凭名字当垃圾。
- [ ] 核`.gitignore`是否把必要的自有源码/脚本错误忽略，或把缓存/日志/实测数据当源码。必要时用最小精确规则修正，并用`git check-ignore -v`与`git status`核效果；不得直接`git add -f`或`git rm --cached`批量掩盖问题。现有已跟踪依赖或二进制不自动移出版本库。
- [ ] 输出整理清单：新增、归位/重命名、精简、归档副本、保留未动分别列出，给出完整旧→新路径、数量、原因与验证结果。没有安全可移动文件时如实写“未移动”，仍完成索引和能做的根说明整理；不是为凑数量搬目录。

**产出：** 易读的项目入口、完整历史归档和逐文件/逐目录清单。固定输入与现场证据保持原位；后续保护检查按已批准映射核对移动后的同一字节，不将合法归位误报为丢失，也不漏掉文件丢失。

### T6：一次限定复核与文档同步

- [ ] 有代码修改时安排一个新子代理只审本轮差异、回归证据及五项Review Focus；与主代理整理报告并行。没有代码修改时只核功能矩阵与证据，不另开全项目审查。
- [ ] 审阅工具遇到供应商暂时错误先按3–5分钟规则重试，仍不可用再记明未做独立审查，由主代理按同一范围自查并继续。最多一次独立审阅；明确重要问题在已有修复额度内处理并定向验证，不无限复审。
- [ ] 核T5归位引用、完整旧版归档及精简后仍生效规则，再更新根AGENTS/README当前状态和实际改动目录的README。不再把全部历史逐次复制到根说明；写清本轮做了什么、没有验证什么、哪些旧包保持旧绑定。
- [ ] 不把所有报告复制进根说明。以`RunDir/result-report.md`为本轮详细入口，Plan保留为执行合同，进度写在RunDir中。

**产出：** 一次有限审阅或明确的自查说明，以及准确的项目状态。

### T7：整理项目Git改动并形成可审阅的本地提交

本任务评估整个工作区的已跟踪/未跟踪改动，包括之前已经实现但未提交的工作，不只看这轮新增文件。用户明确允许多条本地commit：优先按可独立审阅的完整变更分组提交，不要求压成一条；条数由实际内容和依赖决定，不为凑数量拆碎。没有自动push、添加remote或重写既有历史的许可。现有两条基线提交不需要为了整齐而改写。

- [ ] 对照T0重新核分支/HEAD/index和改动清单。若用户或其他工具同时改变HEAD/暂存区，保留其状态并把冲突部分登记，不reset、不抢占。开工已有staged且归属/意图不明确时，不混进本轮提交，记录该限制并继续可做的只读分组和其他收尾。
- [ ] 根据源码依赖、测试、脚本、构建配置、README及`.gitignore`制定`commit-plan.md`，列出各条提交的主题、明确路径和依赖顺序。现有测量链路整合、独立缺陷修复、目录/文档整理可分别提交；代码与验证该行为的测试放在同组，实际相互依赖的改动优先放一起，不强行拆出无法构建的“历史小提交”，不改作者/日期伪造早期开发过程。
- [ ] 核准备提交的自有源码和必需脚本是否全部纳入Git，包括`.tools`下Compile Link/运行入口。生产结果、凭据、日志、缓存、大型归档、固定现场包和新编译二进制默认留本地。发现已有受跟踪依赖不擅自移除；不能安全辨明的文件记入剩余清单。没有明确依据时，不把用户其他无关改动混入本轮commit。
- [ ] 检查工作区构建通过是否依赖被忽略但未提交的自有文件；必要时精确补入其源码规则并重新检查依赖。Plan及当前开发说明引用的必要执行说明、Verify/Build.props也应随对应提交纳入，不能只提交入口而遗漏受忽略的执行依赖；纯现场证据链接注明本地资料，不为消除链接提示上传整包证据。机器专用固定路径/运行资产限制如实写入Git总结，不声称刚clone即可完整实机运行。不对每条commit重复整套构建；每组内部的相互依赖改动合为一条完整提交，不同独立组可形成多条提交。逐条说明适用的验证依据，若验证只覆盖最终组合状态就明确注明，不冒称每个中间提交均已单独构建或测试。
- [ ] 每批`git add -- <明确文件列表>`，禁止`git add .`/`-A`全收和未经核对的强制加入。核`git diff --cached --name-status`、`--stat`、`--check`及关键内容，确认暂存树恰好是本批，附已有定向测试/构建依据。未通过的修复和未知归属文件不提交；允许其余独立且已验证的批次继续。
- [ ] 使用当前仓库已配置的作者与提交策略，在当前分支创建本地提交，清楚描述最终行为。commit正文通过工程内临时文件和`git commit -F <文件>`传入。不得amend/rebase/reset/cherry-pick改写执行前历史，不自动stash，不force push，不自动更改身份、签名或hooks。先核本地hook/签名是否需交互或有工程外/现场副作用，不能满足无人值守范围就记deferred；commit失败保存输出，不用`--no-verify`、关闭签名或伪造身份绕过。
- [ ] 每次提交后记录hash、subject、实际文件列表、验证依据和结果到`commits.json`。工具超时先检查HEAD/日志/index确认是否已经生成commit，再决定重试；不能生成重复提交。所有批次后核新增历史、剩余staged/unstaged/untracked，说明哪些留本地是正常忽略、哪些尚未处理。
- [ ] 本轮最终报告保留在RunDir即可，不为了“报告记录了自身commit hash”反复新增收尾commit。需要版本化的简明目录/当前状态在提交前定稿，运行日志不硬塞Git。
- [ ] 生成`git-summary.md`：执行前/后HEAD、分支、remote/upstream、提交数及hash、未提交内容、能否push和理由。无remote时仍可形成本地commit，但最后只提醒“尚未配置远程地址，配置后再push”，不编造仓库URL；有upstream时只依据本地refs报告ahead/behind并注明未fetch，给出与实际分支匹配的手动push命令。零新commit时说明原因，不能声称已可push。

**产出：** 能可靠整理的本地提交，以及完整提交/残留改动清单；不可提交的部分有原因和后续条件。Git任务受阻不会阻止整轮报告，不会为得到干净status丢弃文件。

### T8：保护核验与最终一次汇报

- [ ] 核对开工保护清单：允许变动仅本轮已记录的代码/测试/说明、`.gitignore`和T5归位；固定包、基准、构建原件和现场证据保持。根说明完整旧版摘要与归档相符，移动文件按原→新路径核对字节和引用。摘要显示有疑点时同一进程比较实际字节，不按聊天中的摘要字符串改原件。
- [ ] 核对新增文件、报告链接、测试退出码与日志；保存`verification.json`、`protection-final.json`和写入清单。对未跑/失败项目如实计数，不把“有日志”当通过。
- [ ] 确认本轮启动的离线进程已结束，关闭子代理；不删除失败证据、旧原件或为清空目录做额外操作。核供应商等待/重试是否都有终态，不把请求未知结果当成功。
- [ ] 所有任务均已有done/failed_logged/deferred终态、问题已登记、可独立推进的工作已处理、报告和必要核验完成后，才结束本轮Goal。目标是完成本计划的离线交付，不是宣称所有产品问题解决；若交付本身未完成，不能仅因耗时或预算将Goal标为complete。
- [ ] 最终用中文一次汇报：完成/修复项，验证通过/失败/跳过，整理了哪些文件和文件夹（旧→新路径及保留原因），逐条列出本地commit的hash、主题、实际文件和验证依据，并说明剩余改动，上游错误等待/重试结果，未解决事项，工具用途/路径。明确提醒用户手动push；按remote实际状态说明先配置远程还是可直接推送，不自动push。结尾给出一条具体下一步，不自动开启现场或新Goal。

## 6. 启动文本

后续在Goal模式使用以下目标描述即可；本段是交接文本，不是现在执行的命令：

> 按工程根Plan.md启动无人值守离线Goal，完成T0–T8及最终报告。现场模式对照继续搁置。执行期间不等待我确认；问题写入RunDir/issues.md，跳过有阻断的依赖并继续独立任务。供应商429/524等暂时错误等待3–5分钟后按计划重试，不暂停整轮。完成计划允许的离线核验、已复现问题的最小修复、文件/文件夹整理和本地Git提交；不开App/UAC/服务设备或负载，不改功耗/温控/恢复规则，不重写原有commit、不自动push。保存进度以便中断后续接，最后一次性报告整理路径、提交与未解决事项，并提醒我手动push。
