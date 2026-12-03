# WinUI 3 三模式性能测算：离线基础实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 建立真实测算所需的 WinUI 3 界面、模式隔离数据、推荐计算、安全状态机与持久化基础；未核实硬件接口前，真实控制保持明确不可用。

**Architecture:** App 展示和交互，Core 不依赖界面与硬件，Tests 使用独立夹具验证 Core。真实硬件、负载工作进程与恢复监护为后续独立接入阶段，不用测试夹具代替产品实测。

**Tech Stack:** C# / XAML / .NET 10；Windows App SDK 2.6.5 稳定版；win-x64、非 MSIX、自包含目录发布；System.Text.Json、WinUI Canvas/Polyline 原生图表；标准库断言测试程序，不引入图表、前端或测试框架依赖。

**Spec:** D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\docs\superpowers\specs\2026-11-15-performance-sweet-spot-design.md

## 当前落实状态（2026-11-15）

- Task 1–3：模型、存储、资格核对与安全控制契约/状态机源码已写入，逐任务静态审查及重要问题复审已有记录。
- Task 4：WinUI 3 页面、图表、生命周期与展示模型源码已写入；I1/I2 已修复并经限定静态复审。全工程终审发现 F1/F2/M1 已修正并经限定静态复审，未发现修复引入的新重要问题。
- 109入口源码已注册且全部未运行；经后续仅编译授权，Core单独构建0错误/0警告，Tests构建0错误/1警告。App此前离线缺包；后续获官方NuGet下载许可后已实际编译0错误/0警告，未启动。下方完整运行验收项仍不可打勾当作通过，编译记录见.tools/build-environment/logs。
- 阶段 B 真实控制、负载、遥测、模式监听和独立恢复监护尚未实施；当前生产动作保持禁用。

## Global Constraints

- 只写 D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块，绝不写 C 盘/官方安装目录；不提交、不推送。
- 本计划只涵盖离线基础，不等于实现完整测算；宿主测试、真实负载、硬件读写、目标程序集执行及工具安装均不得擅自进行。
- 仅本机 GM5TGEO / i5-11400H / RTX 3050 Laptop；办公/游戏/狂飙分别保存参数/报告/推荐/启用状态。
- GPU 核心偏移每模式默认0 MHz，轮前可调、轮内固定；硬件支持范围未知时不提交为可执行参数。
- 模式内同轮同分项最高有效得分的95%，选择实际平均功耗最低档；分项测算后组合复测；不承诺五分钟/游戏性能/长期稳定。
- 完成先恢复；手动应用只启用所选模式；插件运行/后台驻留时按已确认状态重应用，完全退出不再自动应用；不增加开机启动或Windows服务。
- 真实接口、实际功耗、状态读回、恢复、并发和安全边界未确认时禁止真实测算/应用，不假成功，不假数据。
- 每任务同步根 README/AGENTS 的实际功能、目录和验证状态；无SDK/未运行测试时明确记录，不写“通过”。

## Review Focus

1. 外部切换/改写与插件竞争：中止测算，暂停自动应用，冲突时不强切回或覆盖用户设置。
2. 实测功耗缺失、设置值替代实测、数据陈旧：排除无效数据，不能输出伪甜点。
3. 停止/异常/恢复失败：停止幂等，原状态保留，恢复失败锁定，未恢复不能宣称成功。
4. 报告/启用状态损坏或混模式/版本：隔离数据、验证来源、禁止自动应用，不覆盖原文件。
5. UI关闭/完全退出/模式选择：显示模式选择不是硬件切换，后台与退出区分，退出后不再重应用。

## 分阶段交付与工具门槛

阶段A（本计划）：可审查的源码、测试源码和WinUI项目；有工具及获授权后才构建/运行离线测试。产品启动时空曲线、必要硬件状态未知、真实动作禁用；可以查看真实已保存报告，不注入演示成绩。

阶段B（后续计划）：先完成接口/标定说明，再实现内置CPU/GPU负载、硬件适配和独立恢复监护，最后专项授权本机验证。CPU/GPU负载算法、计时/预热/重复窗口和硬件扫描档位不在阶段A猜定；阶段B的计划必须明确后才能实现。阶段A不能宣称已完成整款测算插件。

开发工具目前未在PATH/标准位置发现.NET SDK、MSBuild或Windows SDK。不得自动安装Visual Studio/SDK。开发需要实际C# WinUI构建工具链，Windows App SDK版本以Microsoft官方稳定发布为依据。设置net10.0-windows10.0.19041.0、SupportedOSPlatformVersion=10.0.19041.0；WindowsAppSDKSelfContained=true、WindowsPackageType=None、SelfContained=true、RuntimeIdentifier=win-x64、PublishSingleFile=false，避免单文件解包向系统TEMP落盘。不启用裁剪/NativeAOT。

若需准备工具，先说明需求取得授权；包恢复和工具缓存使用工作目录.tools/、.packages/、.build/下路径并关闭CLI首次体验/遥测，不运行会修改C盘的默认安装器。项目全局重定向obj/bin至.build/且按项目隔离。运行依赖仍可能有系统级写入，故当前不得启动WinUI应用来“试试看”。

## 文件结构与交接接口

所有相对路径均相对上述D盘根目录；README/AGENTS随每项更新。

```text
src/PerformanceTuner.Core/       数据、推荐、持久化与状态机
src/PerformanceTuner.App/        WinUI3窗口、三模式选择和报告展示
 tests/PerformanceTuner.Core.Tests/  标准库离线断言测试与测试专用夹具
 docs/superpowers/specs/         需求设计
 docs/superpowers/plans/         实施计划
 outputs/                       运行期报告、设置与恢复记录（不预生成）
```

只用本机逻辑模式 enum OperatingMode { Office, Gaming, Turbo }；外部未知模式用nullable/明确Unknown结果表达，不将枚举整数传给官方API。官方编号映射留给阶段B证据。

最小共享契约：
- ScanRequest(Guid RunId, OperatingMode Mode, IReadOnlyList<double> CpuPowerLimitsW, IReadOnlyList<int> GpuLockedClocksMHz, int CoreOffsetMHz)。构造时复制列表；不绑定尚未核实的硬件范围；能表达扫描计划但不使其可执行。
- MeasurementPoint：RunId、Mode、BenchmarkKind、Setpoint、CoreOffsetMHz、Score、ActualAveragePowerW、ActualAverageClockMHz、MaxTemperatureC、ErrorCount、Validity、InvalidReason及负载版本。必要实测缺失以null/无效表达，不补0。
- RunReport：格式版本1、来源身份/官方驱动及负载版本、本轮请求、逐档测量/复测、状态、CPU/GPU推荐、组合验证和恢复结果。
- SweetSpotSelector.Select(Guid runId, OperatingMode mode, BenchmarkKind kind, IReadOnlyList<MeasurementPoint> points) -> MeasurementPoint?；只处理明确所属的同轮同模式同负载版本聚合点。
- IHardwareSession：GetCapabilitiesAsync(CancellationToken)、CaptureAsync(CancellationToken)、ApplyTemporaryAsync(ScanRequest, BenchmarkKind, double setpoint, CancellationToken)、ReadTelemetryAsync(CancellationToken)、TryRestoreAsync(HardwareSnapshot, CancellationToken)。返回结构化成功/不可用/冲突/失败，不用bool隐藏原因。
- IBenchmarkRunner.MeasureAsync(BenchmarkKind, CancellationToken) -> BenchmarkWindowResult，真实实现阶段B；IRecoveryMonitor为已确认监护能力契约；缺任何门槛时控制器不启动任务。
- RunController.StartAsync(ScanRequest, CancellationToken) -> RunReport；StopAsync() -> Task。依赖硬件会话、负载、监护与自动应用协调器；不让UI直接调用DLL。
- ModeApplicationCoordinator：EnableForModeAsync(OperatingMode, RunReport, CancellationToken)、DisableForModeAsync(OperatingMode, CancellationToken)、HandleModeChangedAsync(OperatingMode?, CancellationToken)、SuspendAsync(CancellationToken)、ResumeAsync(CancellationToken)。Suspend等待在途应用结束；退出先暂停不接受新应用。
- JsonStore：LoadSettingsAsync(CancellationToken)、SaveSettingsAsync(ModeSettings, CancellationToken)、SaveReportAsync(RunReport, CancellationToken)。只允许固定outputs根，不接受报告提供的任意文件路径。

具体结构化返回类型由对应任务同文件声明；所有后续任务用这一份契约，不各自复制。测试适配器只存在Tests，无生产“模拟模式”。

### Task 1：模式数据与推荐计算

**Files:** src/PerformanceTuner.Core/{PerformanceTuner.Core.csproj,Models.cs,SweetSpotSelector.cs}；tests/PerformanceTuner.Core.Tests/{PerformanceTuner.Core.Tests.csproj,Program.cs,SweetSpotTests.cs}；根Directory.Build.props、.gitignore和文档。

**Produces:** 上述OperatingMode、ScanRequest、MeasurementPoint、RunReport契约和Select方法；Tests是独立console断言程序，失败退出非零。

- [ ] 建立最小Core和Tests项目，不执行dotnet new/restore，先写断言测试源码。
- [ ] 精确断言：最高分100，功耗候选94.999/10W、95/20W、100/30W，选95/20W；0功耗/null/NaN/Infinity/非正分数/有错误/不完整点不参与；无有效点返回null。
- [ ] 测试较高狂飙分不抬高办公门槛，不混CPU/GPU、不混RunId、负载版本。混版本输入明确拒绝并记录原因，不挑恰好最高版本。
- [ ] 测试非单调曲线按实际功耗选择；相同功耗选高分，再按低设置值，仍相同保持输入顺序；设置45W实测30W按30W排序。
- [ ] 实现契约与最小推荐纯函数，格式版本固定1；配置数值在边界校验有限/合理基础类型，硬件安全范围由能力门槛负责。
- [ ] 若有工具及用户授权离线测试，先记录预期失败，再实现后复跑；否则只做源码/项目XML检查，记录“未运行”，不假称TDD通过。

### Task 2：逐模式持久化与应用资格

**Files:** src/PerformanceTuner.Core/{ModeSettings.cs,JsonStore.cs,RecommendationEligibility.cs}；tests/PerformanceTuner.Core.Tests/{StoreTests.cs,EligibilityTests.cs}。

**Consumes:** Task1模型。**Produces:** 每模式扫描参数、启用推荐引用和恢复记录；固定格式版本1的存储；Validate(report, mode, currentIdentity, benchmarkVersion, capabilityRevision) -> 原因明确的资格结果。

- [ ] 写测试：三模式互不覆盖、每模式偏移默认0；中断/组合未完成/有计算或安全错误/恢复未成功/来源不匹配禁止启用；组合性能降低本身不判失败。
- [ ] 使用System.Text.Json；settings.json保存三模式设置，reports/<RunId>.json保存报告，recovery记录单独保存。RunId来自程序Guid，不接受用户文件名或外部路径。
- [ ] 同目录临时文件完整写入后发布；设置替换保留上一完整文件，报告不覆盖旧文件；权限/磁盘/序列化失败保留原数据并返回错误。所有路径验证在固定outputs根，无重解析点穿越。
- [ ] 写入前后验证格式和来源；未知版本/损坏设置不自动重建覆盖，加载失败时保持所有自动应用关闭，展示错误。记录中不能保存未知字段的猜值。
- [ ] 文件类测试夹具仅获授权后写当前工作目录测试子目录；不使用系统TEMP。测试写入中断/旧版本/损坏/外部路径输入/同名报告/恢复记录损坏。
- [ ] 输出存储协议与失败恢复说明，确认不触碰官方UserPofiles或MainOption.json。

### Task 3：测算与模式应用协调器

**Files:** src/PerformanceTuner.Core/{HardwareContracts.cs,RunController.cs,ModeApplicationCoordinator.cs}；tests/PerformanceTuner.Core.Tests/{FakeHardwareSession.cs,FakeBenchmarkRunner.cs,ControllerTests.cs,ModeApplicationTests.cs}。

**Consumes:** Task1模型与Task2存储/资格。**Produces:** 异步状态机、幂等停止、应用协调及恢复结果；生产UnavailableHardwareSession只返回明确不可用，不启动硬件/负载、不虚构设备信息。

- [ ] 写测试：门槛缺失无写入/无负载；同一轮不可重复启动；参数快照轮内不可改；请求取消时只恢复一次、恢复使用独立清理token不沿用已取消token。
- [ ] 状态顺序：Idle -> Checking -> Snapshotting -> CpuScan -> GpuScan -> CandidateRetest -> CombinedValidation -> Restoring -> Completed；异常/用户停止仍进入Restoring，存在外部冲突则RecoveryBlocked；失败/中断报告不能发布新推荐。
- [ ] 测算取得单一控制租约，暂停自动应用且等待在途完成，再捕获实际状态；未确认模式或快照/监护不可用则拒绝，不做第一次调参。
- [ ] 遥测窗口、实际控制档和计分由阶段B经核实策略注入；阶段A仅验证可脚本化时序和数据传递，不暗设“固定等待就稳定”的算法。
- [ ] 第一版仅允许为所选且当前实际活动的模式点击应用；所选非活动模式按钮禁用并说明需先在官方控制台切换，不保存待应用意图、不强切模式。区分持久化启用意图与本次实际生效状态，只有资格验证/快照持久化、应用和读回成功才首次标已启用；失败保留恢复信息，其他模式不受影响。模式变化事件按确认后的模式处理，未知/冲突/失败时暂停，不无限重试。
- [ ] 写测试：当前选择与实际模式不同拒绝应用；未启用模式不写；重复同模式事件不无意义强写；测算/恢复期间不重应用；外部切换中止、不强切回；手动撤销不恢复出厂、不覆盖外部改写。
- [ ] 写测试：主流程/负载/传感器失效、写入回读错误、恢复失败锁定、关机/断电事件、迟到完成通知、报告存储失败、恢复监护不可用。独立监护尚未实现时真实能力永远不通过。
- [ ] 全部Fake只测试使用，App只能接不可用生产适配器；禁止“降级运行并当作实测”。

### Task 4：WinUI 3 页面、后台驻留与真实状态展示

**Files:** src/PerformanceTuner.App/{PerformanceTuner.App.csproj,App.xaml,App.xaml.cs,MainWindow.xaml,MainWindow.xaml.cs,MainViewModel.cs,PerformanceChart.xaml,PerformanceChart.xaml.cs,TrayLifetime.cs}；tests/PerformanceTuner.Core.Tests/PresentationStateTests.cs。

**Consumes:** Task1-3；只绑定Core公开契约。**Produces:** 空态/报告/禁用原因完整的原生UI源码。

- [ ] 使用Microsoft.WindowsAppSDK 2.6.5稳定版，项目目标/发布属性按工具门槛固定；不引入WebView、Electron、pnpm工程或第三方图表库。
- [ ] 界面含办公/游戏/狂飙选择、当前真实模式单独显示、CPU/GPU档位和偏移、开始/停止/应用/撤销、阶段与恢复状态；页内模式选择只是查看对象，不隐式切硬件模式。
- [ ] 双图横轴实测平均W、纵轴同负载得分；表格区别限制值/目标锁频与实测值，列温度/错误/有效原因；空数据不造曲线。绿色甜点同时提供文本/键盘可访问说明。
- [ ] 重绘用原生Canvas/Polyline，按实测W排序，排除无效点且不跨无效档连成正常线；窄窗口上下排列，运行更新经DispatcherQueue回UI线程。
- [ ] 测算、应用、撤销需要完整能力和数据资格；当前显示“硬件接口未核实”，按钮明确禁用，不出现“应用成功”或虚构本机实时参数。
- [ ] 窗口关闭提供“后台运行”和“退出”两个明确动作；后台通过Shell_NotifyIcon保留恢复/退出入口，通知区图标不可用则不隐藏唯一窗口。完全退出暂停重应用；如果未来有控制会话先做已核实清理/恢复，失败不无声退出。当前不可用适配器不实施硬件恢复。
- [ ] 显示离线报告与当前动作状态严格区分；未运行不显示旧成绩为本轮结果。设置持久化只写outputs，不调用系统LocalSettings默认目录。
- [ ] 测试展示状态模型：未知能力禁用、未选模式禁用、执行中锁参数、恢复失败警告；UI启动/截图检查须用户单独授权，未获授权只审查XAML/绑定/事件。
- [ ] 更新文档实际项目结构和“可构建/未构建/未运行”的证据，禁止宣称找到真实甜点。

## 验证命令与授权边界

以下命令仅在工具齐备、依赖恢复/离线测试获用户许可且缓存重定向后执行；不属于本轮授权：

- .tools/dotnet/dotnet.exe restore tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj --packages .packages
- .tools/dotnet/dotnet.exe run --project tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj --no-restore -c Release
- .tools/dotnet/dotnet.exe build src/PerformanceTuner.App/PerformanceTuner.App.csproj -c Release -p:Platform=x64

离线测试应列每个断言并以0退出；构建应0错误。构建不是启动UI，不是硬件验证；没有SDK或未经授权不运行，文档记录明确阻塞。UI构建工具不满足时不得改成网页交付。

## 阶段B必须先解决的真实接口门槛

1. 官方活动模式的命名空间/编号映射、读回、变化通知和稳定时序，不将M1/M2/M3文件名猜成模式编号。
2. CPU PL1/PL2关系、单位、边界、临时下发/实际功耗/频率/温度；GPU锁频和偏移 ABI、读回、解除与原状态恢复。
3. 传感器更新时间、平均窗口、缺失含义、温控阈值，以及模式改变时风扇/共享功耗策略，范围依据本机标定。
4. 官方服务并发协调、外部修改检测、完整快照、独立监护及停止/崩溃/掉电后的恢复上限。
5. 内置负载具体算法、正确性校验、预热/重复/复测定值及计分版本，在专项授权下评估真实性与GPU驱动超时风险。

静态材料不够时向用户列明所需资料/专项验证，不执行解壳、不加载目标程序集、不盲调参。本阶段不承诺下一次对话就完成硬件能力。

## 官方资料依据（2026-11-15核实）

- Windows App SDK稳定渠道与版本：https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/release-channels
- 自包含/非打包部署：https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/deploy-overview
- GPU计时可靠性校验：https://learn.microsoft.com/en-us/windows/win32/api/d3d11/ns-d3d11-d3d11_query_data_timestamp_disjoint
- NVIDIA控制能力/不支持/权限错误：https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceCommands.html

以上依据用于开发方案，不证明本机接口已支持；发布版本和依赖必须锁定，变更需同步计划与文档。






