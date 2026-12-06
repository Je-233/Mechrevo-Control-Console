# 支架与满风扇条件下的一次CPU→GPU验收范围

2026-12-06。**离线准备稿，尚未执行新的现场操作。** 目标是在明确记录的条件下完成一次现有共同入口验收。当前证据不足以隔离物理根因，完整通过仍待实际结果。旧2a3b运行和许可已结束，不重复其包。

## 1. 已记录条件与待现场确认项

用户本次说明已保存在[条件记录](../.tools/gcu-controlled-scope-20261206/user-conditions.json)。这些是用户报告，不是助手的实时设备读取。

| 项目 | 本次准备时已知 | 下一次开跑时如何处理 |
| --- | --- | --- |
| 室温 | 用户不清楚，无测量值 | 有现成室温读数则记录数值、来源和时间；没有则仍写“未测”，不估造、不安装工具 |
| 放置 | 支架上 | 保持同一支架、摆放和通风位置，测量中不移动 |
| 风扇 | 用户已手动拉满 | 保持现有设置，不由助手再切换；没有实际RPM记录，不将设置等同转速 |
| 供电 | 用户报告已接通电源 | 保持交流供电，运行中原有供电检查继续执行 |
| 后台软件 | 少量软件运行；用户补充名称为“Magpie-Codex-Surge” | 保留记录，不默认占用很低；开跑前记录任务管理器可见的CPU/GPU总体占用及主要占用进程 |
| 当前实际模式 | 本轮未重新核实 | 用户在官方控制台确认游戏模式/Profile-1后关闭官方窗口；App“游戏”仅是查看页 |

开跑前的背景记录使用现有任务管理器界面，在不启动测量时读取两次，间隔约30秒，记录时间、可见的CPU/GPU总占用和主要占用软件；读不到的项写“未获取”。不用新采集器、不安装监控工具、不循环读取设备、不新增百分比门槛。助手不自行结束用户进程；若发现游戏、编译或其他明显持续负载，由用户先处理，再记录一次开始前状态。两次快照只描述开始前占用，不能证明整轮没有后台竞争。

若有现成官方界面可直接显示风扇RPM，可由用户在确认模式时一并提供；没有就保留未知，不为补RPM连接新设备接口。测量期间关闭官方窗口，不改变风扇、模式、档位、功率或频率。若实际条件与本表变化，先记录变化，不将它说成与前次环境完全一致。

室温、RPM未知不新增软件拒绝门槛，但限制根因分析能力。上次保存的风扇值本来也为100，用户本次“拉满”不能被当作已经证实提高了散热；两次第四套起温均77°C，多等降温不能保证避开95°C。

## 2. 输入与启动身份

采用现有gfd构建和未执行的输入基准，不重新构建、不刷新基准、不再生成新的输入基准包。本轮[文件核对](../.tools/gcu-controlled-scope-20261206/baseline-file-check.json)通过：

| 项目 | 固定值 |
| --- | --- |
| 输入基准PackageId | `b1daf7f9-986f-470f-9743-2a8cb04df1a1` |
| package.json SHA-256 | `4D463D940C9EF6BF2F438B518AE42A593616B97B8117BC9B4C63742DFF1E2CB8` |
| 大小与输入 | 1,360,767字节；6,524项，含746项App部署 |
| 基准原件 | [package.json](../.tools/gcu-pl1-control/packages/b1daf7f9986f470f97432a8cb04df1a1/package.json) |
| 独立固定记录 | [app-input-baseline.json](../.tools/gcu-pl1-control/app-input-baseline.json)，本轮未修改 |
| App | `.build/gfd/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.App.exe` |
| CPU/历史、固件组件 | `.build/gfd`、既有`.build/rr` |
| 控制宿主 | `C:\Program Files\PowerShell\7\pwsh.exe`，PowerShell7.6.9 / .NET10.0.14 / X64 |

“基准可继续作为输入参照”不等于可以直接执行它。实际仍由App生成新的RunId=PackageId和实际包，CPU/GPU各有独立CaptureId；编号、创建时间与包总SHA可不同，输入路径/顺序/SHA、runtime和scope必须一致。软件输入固定不表示当前设备状态固定。

一次现场确认后，先只文件检查输入和历史；不因失配而重建或修改基准。随后普通App仅启动一次、共同开始一次。App自动Prepare→普通权限VerifyPrepared→核对回执→检查取消→唯一一次UAC。后端RunPrepared仍在执行边界重验全部输入/历史并独占创建launch。任何拒绝、UAC取消或后续失败均结束此次尝试，不改编号重试。

保留实际RunId与prepare/verify/start原件，以及实际观察到的UAC过程；不将事后输入一致倒填为提权前成功，不推断未观察的批准人和时刻。App打开本身会读取历史、BIOS型号、CPUID/拓扑和NVML GPU身份，属于新的现场范围。

## 3. CPU与恢复范围保持

- 后台核对实际游戏模式1、索引0、Mode1_Profile1；服务前后、完整档案及固件功率应为原80/80/165 W，非PL1字段匹配。用户前置确认不绕过程序边界；条件不符即保留拒绝结果。
- 最多一次PL1=75 W，PL2/PL4保持80/165 W。Applied一致后执行4套预热＋3套计分，每套monster/junkshop/classroom，共21场景。
- 首套前>80°C拒绝（此检查在75 W应用后）；达到95°C瞬停，或单套内≥90°C持续10秒停止。目标50毫秒采样，既有间隔/样本年龄100毫秒限制、供电和时钟检查不变；不承诺硬实时。
- 先确认负载退出与资源清理，再按BeforeRestore完整条件决定是否最多一次恢复80 W及固定读回。冲突、连接失败或清理未知时可能不恢复；不承诺无条件恢复、不重连重发。协议调用发送/响应各25秒预算，取消可能要等调用让出。
- 整个PowerShell终态退出、七套成绩完整、清理和本轮原恢复确认、原件核验与共同CPU检查点可靠保存，且未取消，才进入GPU。失败或以后独立恢复不自动续GPU。

服务的requestCorrelated/serviceFreshnessConfirmed仍为false，固件功率不独立证明游戏模式。Profile按字段语义核对，MainOption按原字节摘要核对；历史MainOption全零的来源未证，本次不修配置、不加非零/JSON门槛。原有边界详见[此前范围的CPU/恢复说明](gcu-cpu-gpu-gfd-scope-2026-12-06.md)，其中旧现场许可和旧acceptance路径不沿用。

## 4. GPU与正常收尾范围保持

CPU完整成功后，在同App内执行一次当前设置GPU，无第二次UAC，不调频、不切档。D3D11负载`d3d11-uint-mix-v3`，固定GPU身份10DE:25A2:11401D05及LUID；负载前观察2秒，负载预算4秒（至少2秒预热、约1秒计分），停载后观察2秒并校验末批。初始化和清理另耗时。

现场读取NVML slowdown阈值（>10且≤150°C），停止线为阈值−10°C；GPU温度为0、达到停止线、读取失败或供电条件不满足即停。目标250毫秒采样，相关计分窗口/末批间隔限制保持，非硬实时。**GPU阶段不延续CPU的DTS 95/90°C温停策略**，读取GPU温度及CPU EMI能量。

GPU有效窗口、末批和NVML关闭均成功才给分；CPU为samples/min，GPU为批次/秒，瞬时图形频率不当作实际平均频率。正式推荐、多档扫描及GPU调频仍未开放。

需要停止时使用“停止并等待收尾”。窗口X的“后台运行”只是收起，负载会继续；“完全退出”请求停止并等待清理及整个PS结束，随后确认实际退出。不以Kill/Ctrl+C替代正常停止。意外退出不保证恢复，恢复未知须保留该RunId原件，不借旧运行证据解锁。

最终核对共同结果、CPU/GPU原件身份/摘要、CPU检查点先于GPU、进程退出及纯文件历史。恢复只使用本流程已经产生的观察，不追加设备读回。温停/失败仍可能是正确保护结果，但不是完整共同成功；本次不追加第二轮或主动故障测试。

## 5. 新一次现场的权限与输出

待用户确认的范围包含：用户官方模式/Profile-1确认及必要的用户自行选择、已有任务管理器界面的短时背景观察；一次普通App、一次共同开始和唯一一次UAC；既有固定来源、设备/驱动、服务/连接身份、必要内存凭据及Mode1_Profile1/MainOption读取；CPU七套与最多一次75 W及条件80 W恢复；CPU完整成功后的一次当前设置GPU；正常退出与文件收尾。

官方操作及后台调用可能由官方服务保存C盘整档和日志，此为需随本次范围确认的例外。凭据不输出，助手包装、环境与证据只在当前D盘工程。助手不代替用户切风扇/模式、不增设系统采集服务。

新现场资料目录为`.tools/gcu-controlled-scope-20261206/acceptance/`，本轮尚未创建或启动。App的TEMP/TMP、APPDATA/LOCALAPPDATA、USERPROFILE、DOTNET_CLI_HOME与XDG缓存指向该目录下`app-env/<变量名>`；DOTNET_ROOT指工程内`.tools/dotnet`，关闭遥测，清除进程级`PERFORMANCE_TUNER_DEV_LOG_DIRECTORY`，采用普通模式。

业务原件仍按新编号写入：`.tools/gcu-pl1-control/packages/<RunId:N>`、`results/<RunId:N>`、`.tools/blender/results/blender-cpu-stage-<CpuCaptureId:N>`、`outputs/cpu-gpu/staging/<RunId:N>`、`outputs/cpu-gpu/<RunId:D>.json`及GPU校准目录`results/gpu-stage-<GpuCaptureId:D>.json`。既有缓存`.tools/blender/r/`、`.tools/q/`不迁移。旧包、旧现场及旧说明原文保留。

## 6. 如何判定这次完成

只有共同completed、CPU七套21场景完整有效且清理/本轮observed_original恢复已确认、closed/evidenceComplete及PS完整终态正确、GPU独立CaptureId窗口/末批/关闭成功，才称完整CPU→GPU验收成功。错误应为空、sessionError为null，实际平均频率和正式标志不升级。

如只执行到温停或其他拒绝，保存失败、已执行动作与恢复事实，结束唯一尝试。一次成功也只覆盖本次正常路径；开始前快照及用户报告不能填补整轮实时风扇、室温或后台轨迹缺失，不能单凭成功/失败认定物理根因。

当前批准范围仍是离线准备。用户确认本文后，才可开始上述现场步骤；开始前需重新确认实际游戏Profile-1及条件未变化。这个确认来自用户全局AGENTS关于宿主测试需说明后请求的要求，不是新加产品门槛。
