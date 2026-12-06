# gfd构建：一次正常完整CPU→GPU验收范围

日期：2026-12-06。状态：离线准备，待本范围的现场确认。此前c6已因模式不符结束，本次不复用其一次许可、不重跑其包。本文中的官方控制台、App、UAC、设备/服务、负载及功耗操作本轮均未执行。

## 1. 固定输入和新运行身份

| 项目 | 本次固定值 |
| --- | --- |
| 输入基准PackageId | `b1daf7f9-986f-470f-9743-2a8cb04df1a1` |
| 原始package.json SHA-256 | `4D463D940C9EF6BF2F438B518AE42A593616B97B8117BC9B4C63742DFF1E2CB8` |
| 大小 / 输入 | 1,360,767字节；6,524项，含746项App部署文件 |
| 原件 | [package.json](../.tools/gcu-pl1-control/packages/b1daf7f9986f470f97432a8cb04df1a1/package.json) |
| 独立固定记录 | [app-input-baseline.json](../.tools/gcu-pl1-control/app-input-baseline.json)，由本轮离线准备明确更新；App不自动刷新 |
| App | `.build/gfd/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.App.exe` |
| CPU及历史读取 | `.build/gfd`；固件读取仍使用既有`.build/rr`四个可信DLL |
| PowerShell宿主 | `C:\Program Files\PowerShell\7\pwsh.exe`，7.6.9 / .NET 10.0.14 / X64 |

输入基准只prepared，没有launch、results或共同结果。它不作为现场实际执行包。App点击开始后生成新的RunId=PackageId，CPU/GPU分别生成自己的CaptureId。实际包的编号、创建时间和整包摘要可以不同；完整输入路径、顺序、摘要、runtime和scope必须与本基准一致。

基准包scope描述CPU阶段，完整App与GPU部署也已纳入输入；本文件进一步限定CPU之后的GPU行为。旧9bf1/7e5等基准以及旧c6/918运行原件全部保留，不作为本次新构建输入依据。文件准备依据见[包核对](../.tools/gcu-gfd-package-20261206/package-verification.json)、[部署核对](../.tools/gcu-gfd-package-20261206/deployment-verification.json)、[历史文件核对](../.tools/gcu-gfd-package-20261206/history-verification.json)。历史允许不代表当前硬件状态。

## 2. 开始前条件与自动核验

1. 先获得针对本文的一次现场确认。由用户在官方控制台确认实际为游戏模式、Profile-1；若不是，先完成用户自己的模式/档位选择，再关闭官方窗口、让机器自然空闲降温。此项准备需在负载前完成并说明，助手不自行切模式或修写官方配置。官方选择可能应用该档案并由官方服务保存C盘配置/日志，须纳入现场范围的明确说明。
2. 在本文规定的普通启动环境下，程序里的“游戏”只是查看页，不能用它、档案Activated=true或相同PL1值代替实际模式。运行中的后台Baseline仍须核对Gaming=1、索引0、Mode1_Profile1以及服务前后、整档、固件一致；前置人工确认不绕过任何判据。
3. 保持交流供电，关闭其他主动负载；测试期间不再手动改模式、档位、功率或频率。自然降温不保证初温必通过；不新增温度探测，不放宽80°C门槛。若无法确认所需官方模式，则先停在开始前，不用一次负载尝试代替准备。
4. 开跑前只文件核对本基准、当前完整输入、gfd部署和历史。可用本轮[Verify-Baseline.ps1](../.tools/gcu-gfd-package-20261206/Verify-Baseline.ps1)核对固定记录/完整输入/基准未使用；文件核验失败停止，不重建或刷新基准追求通过。
5. 普通权限启动上述App一次，选择游戏查看页，点击“开始 CPU＋GPU 测量”一次。App依次执行Prepare→普通权限VerifyPrepared→检查退出码及绑定回执→检查取消→请求唯一一次UAC。核验失败不提权；核验中停止会等待核验进程完整退出。
6. 保留实际RunId、start.json、prepare/verify日志；verify回执须为verified、executed=false、inputCount=6524，并绑定实际包和本文基准。由App自身保证核验先于提权，不再依赖人工抢UAC空档。现场记录实际观察到的UAC及批准情况，不对未观察的操作者或时间作推断。
7. 后台RunPrepared仍在执行边界重算输入、检查全部历史、独占创建launch。任何拒绝、UAC取消或后续失败都结束本次尝试，保留原件，不重试、不改编号补跑。

App环境TEMP/TMP、APPDATA/LOCALAPPDATA、USERPROFILE、DOTNET_CLI_HOME及XDG缓存指向本工程`.tools/gcu-gfd-package-20261206/acceptance/app-env/<变量名>`；DOTNET_ROOT指向工程内`.tools/dotnet`，关闭遥测，清除进程级`PERFORMANCE_TUNER_DEV_LOG_DIRECTORY`。现场包装、截图、进程及收尾记录同放此acceptance目录。当前没有为它启动App。

## 3. CPU负载、温控和条件恢复

打开App本身会读历史、BIOS型号、CPUID/拓扑及NVML GPU身份，属于现场范围。普通App启动不因此连接GCU，后台测量时才按固定实现读取官方来源、设备/驱动及服务/连接身份、必要内存凭据和固定Mode1_Profile1/MainOption原件；凭据不输出到报告。

Baseline须由服务前后、完整档案和固件确认原80/80/165 W，且模式/档位及非PL1字段相符。最多一次PL1=75 W请求，PL2/PL4保持80/165；Applied核对一致后才启动CPU worker。执行4套预热＋3套计分，每套monster/junkshop/classroom，共21场景。

固件交叉核对的是功率值，不能独立证明游戏模式；服务查询仍保留requestCorrelated=false和serviceFreshnessConfirmed=false，不把多来源一致升级为服务数据新鲜度证明。完整Profile按JSON字段语义比较，恢复不要求JSON排版或文件原字节相同；MainOption则按原字节SHA比较。

首套前温度>80°C拒绝，检查发生在75 W应用之后；采样达到95°C停止，或单套内达到90°C持续10秒停止，高温计时按套重置。目标50毫秒采样、既有间隔/样本年龄上限100毫秒，保留供电、时钟及读取检查，非硬实时保证。

先确认负载退出和资源清理，再按BeforeRestore完整条件决定是否最多一次恢复80 W并固定读回；身份、模式、档位、非PL1字段或原档案冲突、连接失败、清理未知时可能不恢复，不能预先承诺无条件恢复。协议发送/响应各25秒预算，取消可能等当前调用让出；不重连、重发或自动重跑。

未发功耗请求时无需恢复。若已尝试应用、随后观测已在原值而没有恢复请求，沿用observed_original_without_restore并保留原失败；这类安全收尾不算CPU成功，也不进入GPU。

只有整个PS终态已写完并退出、CPU七套成绩完整、清理和本轮原恢复确认、原件校验及共同CPU检查点保存成功，且没有取消，才进入GPU。CPU失败或后续独立恢复不能自动续GPU。

MainOption的历史全零只证明当时保存的内容；其最初来源仍未知。没有把它作为本次模式失败根因或新增JSON/非零门槛，也不自动修复该文件。实际判断保持现有服务、档案、固件和原字节校验；[有限调查](../.tools/gcu-failure-details-20261206/mainoption-investigation.md)不替代当前运行证据。

## 4. 一次当前设置GPU阶段

GPU在App内运行，无第二次UAC，不调频或切档。固定D3D11 `d3d11-uint-mix-v3`，核对10DE:25A2:11401D05及LUID。

- 负载前观察2秒；负载预算4秒，含至少2秒预热和约1秒计分；停载后观察2秒并校验最后完成批次。初始化/释放另耗时，不承诺严格总时长。
- 现场读取NVML slowdown温度阈值，要求>10且≤150°C，停止线为阈值减10°C；GPU温度为0、达到停止线、读取失败或交流供电条件不满足即停。目标250毫秒采样，非硬实时；计分批次间隔或末批到CPU尾帧超250毫秒时拒绝窗口。
- GPU阶段采GPU温度与CPU EMI能量，不继续CPU阶段DTS的95°C/90°C持续温停策略。GPU功耗为选定NVML尾帧约一秒驱动平均，CPU同窗功耗为EMI能量差；图形频率仍是瞬时值。
- 有效窗口、末批校验和NVML关闭均成功才给分。CPU单位为samples/min，GPU为批次/秒，不能相加或称为游戏FPS。实际平均频率及正式推荐仍未开放。

## 5. 停止、退出与写入范围

正常停止用“停止并等待收尾”；CPU等待开始标记后才按既有流程发取消，继续等清理/条件恢复及整个PS退出。窗口X的“后台运行”仅收起，测量继续；结束应选择“完全退出”并确认实际退出。GPU在既有取消边界停止并释放D3D、EMI、NVML。

不以强杀、Ctrl+C替代停止。App意外终止时助手/PS可能继续独立收尾，不保证强杀后一定恢复，不自动续GPU。恢复未知时保留本RunId与原件，结束该次尝试，不借其他运行恢复凭据解锁。

后续现场确认需明确覆盖：上述用户官方模式准备；一次普通App、一次共同开始、唯一一次UAC；固定来源/服务/设备读取；CPU七套与最多一次75 W及条件80 W恢复；完整CPU之后一次当前设置GPU；官方服务自身C盘整档/日志保存副作用。助手包装、缓存与证据只写当前D盘工程。

输出为`.tools/gcu-pl1-control/packages/<RunId:N>`、`.tools/gcu-pl1-control/results/<RunId:N>`、`.tools/blender/results/blender-cpu-stage-<CpuCaptureId:N>`、`outputs/cpu-gpu/staging/<RunId:N>`、`outputs/cpu-gpu/<RunId:D>.json`及`.tools/main-measurement-2026-11-20/gpu-calibration/results/gpu-stage-<GpuCaptureId:D>.json`（失败可能pending）。既有Blender缓存为`.tools/blender/r/`和`.tools/q/`，不临时迁移或更改固定资源。

## 6. 成功判据与本次边界

本次只验正常完整路径，不主动追加停止、强杀、服务故障或第二轮。成功需共同completed、CPU七套21场景有效、清理及本轮observed_original恢复、closed/evidenceComplete与完整PS终态通过、错误为空且sessionError=null；GPU独立CaptureId、窗口/末批/关闭成功。保留自动核验先于提权、CPU检查点先于GPU的实际证据。

正常完全退出后核对进程退出、原件链/摘要和纯文件历史；使用流程已经产生的恢复观察，不追加设备读回。失败如实保存，不补造成功、不放宽条件、不升级正式能力。**本文是待确认的现场范围，不是执行记录；本轮仅完成离线准备。**
