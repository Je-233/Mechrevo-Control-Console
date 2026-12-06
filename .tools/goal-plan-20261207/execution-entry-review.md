# Goal 计划执行入口静态核对

2026-12-07。仅编制资料，未执行计划、测试、restore/build、业务CLI、Prepare、GUI/UAC或服务设备操作；未派代理。本报告是本次唯一文件输出。

结论：采用一次 Tests Restore/Build、下列24个精确 fake/纯文件用例即可。仅在修复明确缺陷后追加受影响构建。旧 Verify 可复制复用，但没有独立路径参数，不能原样运行；新构建只用于离线验证，不能宣称可用于现场。

## 1. 已核来源与 Plan 的 T3/T4

- 已读根 README 前12行、同目录 README、60 W实施目录的 README、Verify.ps1、Build.props、Deployment-Audit.ps1、verification-summary.json；先用 CodeGraph 定位C#，索引未覆盖的测试总入口与PS采用定点读取。最后对照根 Plan.md 的 T3/T4及路径约定。
- 汇总记录为历史95个C#、17组278项PS通过，History当时 allowed=true；本轮未复跑，不能当作当前通过证据，也不要求再跑全部。
- **T3执行前必须处理：** RunDir 是 `.tools/goal-offline-20261207/<RunKey>/`，比旧包装深一层。Verify 的两级父目录、Build.props 的两级相对导入原样复制后都会指错根。
- **T3路径例外：** 第113行明确允许既有测试临时根下新增唯一GUID目录。因此下列纯文件历史用例可以保留，但这不是重用或覆盖旧文件的许可；新目录必须记入新增清单。环境重定向不能改变这些C#硬编码路径。
- **History不能默认改指新构建：** T3只构建Tests，不产生独立 CpuCalibration.dll。优先用白名单中的 History 精确测试；若额外检查真实历史文件，只读调用既有g60 DLL并把日志放RunDir，记录其为旧实现检查。
- **T4一致：** 产品有实际修复、定向测试通过后才追加受影响CPU/Host/App构建。不改生产PS、部署绑定、历史、三个基准指针；不运行旧部署审计来证明新构建可现场执行。产品项目的复制目标是否仍写旧路径，本次未全面核实，届时先核；不能隔离就 deferred。

## 2. Verify副本的最小调整

以下均是后续T3的准备工作，本次未复制或改写脚本。沿用原 `-Step`、`-Project`、`-Cases` 接口即可，不需要增加通用参数框架。

| 副本位置 | 必须调整 |
| --- | --- |
| Verify.ps1 第5行 | `$taskRoot = [IO.DirectoryInfo]::new($PSScriptRoot).Parent.Parent.Parent.FullName`，仅适用于上述三层RunDir结构；入口核对它等于真实cwd |
| 副本环境根 | 取 `$runKey = Split-Path -Leaf $PSScriptRoot`；`$goalEnvRoot = Join-Path $taskRoot ('.build/goal-env-' + $runKey)`，替换第26行旧 `.build/g60e/` 的落点 |
| 副本构建根 | `$goalBuildRoot = Join-Path $taskRoot ('.build/goal-' + $runKey)`；第69行测试DLL改为 `Join-Path $goalBuildRoot 'bin/PerformanceTuner.Core.Tests/Release/net10.0/PerformanceTuner.Core.Tests.dll'` |
| 副本日志 | 第29行证据目录放 `$PSScriptRoot/logs/<Step>-<新时间戳>/`；后续 stdout/stderr/result.json 跟随它，不写旧交付目录 |
| 副本 Build.props | 导入工程根 `Directory.Build.props` 改为 `$(MSBuildThisFileDirectory)..\..\..\Directory.Build.props`；在导入之后把 BaseIntermediateOutputPath/MSBuildProjectExtensionsPath/BaseOutputPath 改到本轮 `.build/goal-<RunKey>/obj或bin/$(MSBuildProjectName)/` |
| 副本 History 第33行 | 默认保留**只读**旧 `.build/g60/bin/CpuCalibration/Release/net10.0/CpuCalibration.dll`；不把所有g60字样机械替换后调用不存在的新CPU DLL |

副本 Build.props 的构建根可直接写入本轮已保存的绝对路径，不必新增MSBuild参数。若选择参数方式，副本必须先显式接收并将参数传给MSBuild；原 Verify **不支持** `-BuildRoot`、`-EnvironmentRoot` 或类似开关。

进程环境沿用 Verify 第7–28行：工程内 `.tools/dotnet/dotnet.exe`、`.packages`；TEMP/TMP/APPDATA/LOCALAPPDATA/USERPROFILE/DOTNET_CLI_HOME/MSBuildUserExtensionsPath/MSBUILDDEBUGPATH/NUGET_HTTP_CACHE_PATH/NUGET_PLUGINS_CACHE_PATH/NUGET_SCRATCH 全部在新环境根。补齐 XDG_CACHE_HOME/XDG_CONFIG_HOME/XDG_DATA_HOME、PSModuleAnalysisCachePath，并关闭PowerShell遥测和更新检查。只设置进程环境，不改系统或用户配置；启动子pwsh前就完成重定向。

SDK、缓存及 `.tools/build-environment/NuGet.Offline.Config` 路径存在；离线配置清空包源，旧包装显式只用工程内 `.packages`。缺包记deferred，不联网补装、不覆盖既有缓存。PowerShell相关依赖含 `#Requires -Version 7.5`，不能用Windows PowerShell 5.1代替。

## 3. 后续可用命令

在真实工程cwd，取T0已经保存的RunKey，不另造第二个编号；先按上表准备副本。下列命令仅供后续执行，**现在未运行**。

```powershell
$workspace = (Get-Location).Path
$runDir = Join-Path $workspace ('.tools/goal-offline-20261207/' + $runKey)
$verify = Join-Path $runDir 'Verify.ps1'
$pwsh = Join-Path $PSHOME 'pwsh.exe'

& $pwsh -NoProfile -NonInteractive -File $verify -Step Restore -Project Tests
# 仅Restore成功后执行，失败时跳过依赖项。
& $pwsh -NoProfile -NonInteractive -File $verify -Step Build -Project Tests
```

底层已存在的命令形状如下；`$props`指副本Build.props，`$project`指实际Tests项目，`$dotnet`指工程内SDK：

```powershell
$project = Join-Path $workspace 'tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj'
$props = Join-Path $runDir 'Build.props'
$dotnet = Join-Path $workspace '.tools/dotnet/dotnet.exe'
$packages = Join-Path $workspace '.packages'
$common = @('-p:NuGetAudit=false','-p:UseSharedCompilation=false',
  '-p:BuildInParallel=false','-nodeReuse:false','-m:1','--tl:off',
  ('-p:DirectoryBuildPropsPath=' + $props))
& $dotnet restore $project --configfile (Join-Path $workspace '.tools/build-environment/NuGet.Offline.Config') --source $packages --packages $packages --disable-parallel -p:Configuration=Release @common
& $dotnet build $project --no-restore -c Release @common
```

上面底层命令是包装内容说明，**不要与包装重复执行**。Tests项目只引用Core项目，另以Compile Link编入需要测的App/CPU/Host源文件；一次Tests构建不等于构建了完整App/Host/CPU部署。

建议白名单24个，名称已在现有注册入口/源码中找到；每次启动只传一个精确名称：

```powershell
$cases = @(
  'GcuCpuReaderSeparatesCompleteAndSafe'
  'GcuCpuReaderExplainsRejectedMode'
  'GcuCpuRejectedHistoryShowsFactsWithoutRewriting'
  'GcuCpuRejectionDetailsRequireVerifiedStableMode'
  'GcuHistoryBlocksMissingCompletion'
  'GcuHistoryBlocksUnknownCleanup'
  'GcuHistoryBindsRunAndHashes'
  'GcuHistoryRejectsSimulationForFieldRun'
  'GcuHistoryReadsCompletedNoLoadV1'
  'GcuHistoryCliIsReadonlyAndRejectsInvalidArguments'
  'GcuRecoveryHistoryDoesNotReuseRevokedEvidence'
  'GcuRecoveryHistoryOnlyUnblocksItsSourceRun'
  'GcuJointRunsAfterCompleteSavedCpu'
  'GcuJointReadsV1AndV2WithoutMixing'
  'GcuJointRecoveryReviewIsTransient'
  'Monster60ManifestRequiresMatchingRequestedKind'
  'Monster60HistoryRejectsMixedPowerAndRecovery'
  'Monster60ProbeKeepsSingleSceneAndBudget'
  'Monster60ProbeKeepsGamingThermalPolicy'
  'MonsterProbeBeginBudgetNeverExtendsTotal'
  'MonsterProbeFirstStopReasonWins'
  'MonsterProbeEnergyFailureIsNotZero'
  'Monster60ProbeEntryKeepsIdentityOnEarlyFailure'
  'Monster60ProbeFakeCaptureSavesTypedManifest'
)
foreach ($case in $cases) {
  & $pwsh -NoProfile -NonInteractive -File $verify -Step Test -Cases $case
  # 每例立即记exitCode和日志；失败/超时不扩大过滤，继续独立用例。
}
```

底层是 `& $dotnet $testsDll --filter $case`。Program.cs 第14–25行只接受两个参数与精确相等名称；未知名称exit2。通过必须同时有exit0、`PASS <确切名称>`、`1/1 passed.`，旧Verify已有这项检查。普通进程返回/等待不等于通过，超时由Plan的运行管理处理，旧Verify自身没有测试超时控制。

这些用例通过假观测/假设备/假进程或临时文件验证：完整与安全分离、模式拒绝、原失败不改写、撤销证据、V1/V2和CPU→GPU顺序、60 W身份、不计分、预算和温控。它们不能证明实机行为。

**测试资料路径要单独登记：** `.build/gcie/history-tests/<新Guid>/`、`.build/grhe/recovery-history-tests/<新Guid>/`、`.build/gje/joint-tests/<新Guid>/`、`.build/gje/cpu-stage-reader-tests/<新Guid>/`、`.build/gfde/failure-details-tests/<新Guid>/`、`.build/g60e/probe-history/<新Guid>/`，以及 `.test-data/gmp/<新Guid短段>/`。这些是已有fixture路径约定，允许本轮新增；其中嵌套的 `results/packages` 属假工作区，不是工程根的真实生产目录。不能清空父目录或覆盖既有子目录；执行前若发现实际调用路径或副作用与此不符，跳过该例并记原因。不要为改这些路径而改变生产根绑定。

纯文件History可选命令：

```powershell
& $pwsh -NoProfile -NonInteractive -File $verify -Step History
```

对应底层仅 `& $dotnet <既有g60的CpuCalibration.dll> --check-measurement-history`，stdout/stderr保存到新RunDir。静态核到该入口只组合历史读取检查，参数多余返回2；没有采集入口调用。exit0/allowed=true仅表示所查文件通过，exit1及reasons原样记录，不改历史求通过；不能说明硬件恢复或新源码已通过。本轮不要求为此额外构建CPU。

## 4. 有限PS组与跳过项

最多选择下面四组；本轮没有PS修改且已有覆盖充分时，按T3可全记跳过，不为数量运行。

```powershell
foreach ($suite in @('ProfileSnapshot','OfflineFlow','PersistentMqtt','RecoveryProtocol')) {
  & $pwsh -NoProfile -NonInteractive -File $verify -Step Script -Cases $suite
}
```

静态入口分别是内存JSON/档案比较、注入Boundary的假流程、内存队列Fake-Transport协议、假Source与Fake-Transport恢复协议。未见这些测试入口创建业务资料目录；PersistentMqtt虽加载RunEvidence定义，其选定测试不调用生产记录写入。PSModuleAnalysisCache及日志仍须落新环境/RunDir。旧汇总分别记录14/31/30/18项；仅作历史参考，实际通过须exit0并检查结尾零失败。

| 默认跳过的PS组 | 已见路径/原因 |
| --- | --- |
| Monster60、Monster60Flow、Monster60Entry | 固定向旧 `.tools/gcu-monster-60w-implementation-20261206/ps/` 写 fixtures/flow/field/entry；入口组还创建假Prepare/run子进程包装，不纳入本轮最小集合 |
| CpuBaseline、MonsterProbe、CpuPackage | 固定向 `.tools/gcu-pl1-control/evidence/` 下 cpu-baseline/monster-probe/cpupackage 写测试资料；不改原组来迁就此次计划 |
| FieldSession、SessionRunner、RecoverySession、RunEvidence | 分别向同一生产工具目录的 evidence/field-session、sessionrunner、recovery-session或recovery-nested、session-adapter 写资料 |
| CpuWork | evidence/cpuwork写入，并固定引用旧 `.build/gci/.../CpuCalibration.dll` |
| MonsterProbeFlow | evidence/monster-flow写入，并固定引用旧 `.build/gmp/.../CpuCalibration.dll` |
| 其他未选PS组 | 不在本次保守集合；没有逐组完成边界核对，不从名字推断安全 |

不直接执行旧 Deployment-Audit.ps1：它固定读取g60，调用的Get-GcuCpuAppPackageFiles也绑定g60，并覆盖旧 `deployment-files.json`、`deployment-audit.json`。仅改脚本表面路径不足以检查新构建；T4不改生产绑定，故本轮不采用它作新部署验收。

## 5. 明确禁用与收尾

- 禁用无参数Tests DLL、无过滤总入口、通配/前缀过滤、`dotnet test`全量替代或失败后跑全量。`CpuCalibrationPairsScoreAndEnergy` 虽使用FakeEmiDevice，仍调用真实 `CpuHashLoad.RunBatch(2,2,...)`，明确排除；其余真实CPU/GPU/Blender/D3D负载同样排除。
- 不执行任何实际capture、QueryService、RunPrepared、Prepare、GUI/UAC/服务设备或当前官方文件读取；不刷新索引，不改固定包/基准/历史摘要与状态。
- 不原样运行旧Verify或旧部署审计；不覆盖g60/gmp/gfd/gb/gu/gj/grh/rr及旧环境、旧输出、旧fixture。旧缓存/固定输入只复用已有内容，不能通过补装或重绑绕过缺失。
- T4若追加受影响构建：仍使用副本 `-Step Restore -Project Cpu|Host|App`，成功后同项目 `-Step Build`；逐个实际选取，不原样把竖线文字当参数。先核对应项目复制目标的写入边界；未知就deferred。Tests仅随实际修复重建并跑新用例和直接受影响项，不重复本轮已通过全集。

工具与路径：`codegraph_explore`用于本工程C#定位/定点源读取；`exec_command`中的Get-Content、rg、Test-Path用于上述工程文件及全局AGENTS/RTK、技能说明的静态读取；`update_running_summary`仅更新任务标题；`apply_patch`仅写本文件。未生成测试、构建或业务运行产物，未修改Plan、AGENTS、README及生产脚本。

下一步：将本报告作为T3入口依据，后续明确启动Goal后才生成RunDir副本，先完成根路径与输出重定向，再进行一次Tests构建和这24个精确用例；当前保持计划未执行。
