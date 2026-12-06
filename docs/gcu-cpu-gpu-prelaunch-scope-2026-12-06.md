# 提权前自动核验后的新一次共同测量范围

日期：2026-12-06。状态：离线实现、构建和基准准备完成，**待本次范围的新现场确认，尚未执行**。此前918尝试已因初温81°C拒绝负载并恢复，单次许可已消费。本文件不能用于重跑918或输入基准包。

## 固定版本和编号

| 项目 | 本次值 |
| --- | --- |
| 输入基准PackageId | `9bf1d10f-d1a3-4ba1-9de0-87c5bc202b76` |
| 基准SHA-256 | CEB77841C6E1D465A13E4E52302F7A4CF47011D4FBC84151DA122CD0E7278348 |
| 输入 | 1,360,017字节；6,524项，其中746项App部署文件 |
| 固定记录 | [.tools/gcu-pl1-control/app-input-baseline.json](../.tools/gcu-pl1-control/app-input-baseline.json) |
| 基准原件 | [package.json](../.tools/gcu-pl1-control/packages/9bf1d10fd1a34ba19de087c5bc202b76/package.json) |
| App目录 | `.build/gb/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64` |
| CPU及历史CLI | `.build/gb`；固件读取仍使用既有`.build/rr`四个可信DLL |
| PS宿主 | `C:\Program Files\PowerShell\7\pwsh.exe`，7.6.9 / .NET10.0.14 / X64 |

[离线报告](../.tools/gcu-prelaunch-gate-20261206/result-report.md)、[部署核对](../.tools/gcu-prelaunch-gate-20261206/deployment-audit.json)、[包核对](../.tools/gcu-prelaunch-gate-20261206/package-verification.json)为依据。基准仅prepared，尚无launch、results或共同结果。历史允许仅是文件结论，不是当前设备状态。

App点击开始后仍生成自己的新RunId=PackageId；CPU/GPU各有独立CaptureId。新包编号、创建时间和整包SHA可以不同，但全部输入路径/顺序/SHA、runtime和scope必须匹配固定基准。基准记录由离线准备明确写入，App不自动更新它。缺失或损坏时停止，不改固定输入追求通过。

## 一次启动与自动核验

1. 新现场确认后，保持交流供电，先让机器自然空闲降温，关闭官方控制台，期间不手动改模式、档位、功率或频率。没有增加独立温度探测；负载是否允许仍由既有首套温度检查决定，80°C门槛保持。
2. 启动前只做固定记录、基准完整输入、部署及历史的文件核对。不重建、不Prepare替代基准。普通权限从上述gb目录启动App一次，选择游戏查看页并点击“开始 CPU＋GPU 测量”一次。
3. App现在依次执行Prepare、普通权限`-VerifyPrepared`、检查核验退出码与回执、检查取消，再请求唯一一次UAC。核验期间停止会等待该核验进程完整退出；核验失败不请求提权，保留本次staging/startup-result.json。
4. 保存本次界面编号、start.json、prepare.stdout.log、verify.stdout.log和verify.stderr.log。核验回执须绑定实际编号/包SHA、上述基准编号/摘要，且status=verified、executed=false、inputCount=6524。已核验成功之后才可能出现UAC；不再把人工抢UAC空档作为保证顺序的步骤。
5. 若核验、UAC或后续阶段失败，保留原件并结束这一次尝试，不重试。后台RunPrepared仍会重验包和当前输入，检查全部恢复历史，然后独占写launch；不会拿预核验回执跳过执行边界。

App环境TEMP/TMP、APPDATA/LOCALAPPDATA、USERPROFILE、DOTNET_CLI_HOME和XDG缓存放在本工程`.tools/gcu-prelaunch-gate-20261206/acceptance/app-env/<变量名>`。DOTNET_ROOT指工程内`.tools/dotnet`，关闭遥测，清除进程级PERFORMANCE_TUNER_DEV_LOG_DIRECTORY。现场截图、包装、进程及收尾记录也放在此acceptance目录；目前尚未创建现场运行。

## CPU、GPU和恢复边界

CPU/GPU实现没有因本轮核验接线而改变，完整既有行为见[前次范围的CPU、GPU和退出说明](gcu-cpu-gpu-joint-scope-2026-12-06.md#3-cpu阶段与恢复)。前次范围的gu、7e5、人工UAC前比较及许可不适用于本次，版本和启动顺序以上文为准。

- 打开App本身会读历史、BIOS型号、CPUID/拓扑和NVML GPU身份；选择游戏只是查看页。不能把启动App称为零设备读取。
- CPU固定Gaming=1、索引0、Mode1_Profile1；服务前后、整档和固件确认80/80/165 W基线。最多一次PL1=75 W，Applied一致后才启动CPU worker；4套预热＋3套计分，每套monster/junkshop/classroom，共21场景。
- 首套前>80°C拒绝发生在75 W应用后；≥95°C停，或单套内≥90°C持续10秒停；目标50毫秒、既有间隔/样本年龄上限100毫秒，非硬实时。初温拒绝仍可能发生，不预先承诺成功或放宽门槛。
- 先确认负载退出和清理，再按完整条件最多一次80 W恢复及固定读回。冲突、断连或清理未知可能不恢复；停止等待整个PS收尾，不Kill/Ctrl+C、不重连、不重发。
- 只有整个PS已退出、CPU完整、清理及本轮原恢复确认、原件核验、共同CPU检查点保存成功且未取消，才进入一次当前设置GPU阶段；无第二次UAC。
- GPU为D3D11 `d3d11-uint-mix-v3`，固定10DE:25A2:11401D05/LUID。负载前2秒观察、负载预算4秒含至少2秒预热和约1秒计分、停载后2秒观察和末批校验；不承诺严格总时间，不调频或切档。
- GPU停止线为现场读取的NVML slowdown阈值减10°C；阈值需>10且≤150°C，温度0/到线/读失败停止。目标250毫秒，非硬实时；GPU阶段读GPU温度与CPU EMI能量，不继续CPU DTS的95/90°C温停策略。
- GPU有效窗口、末批校验和NVML关闭都成功才给分。CPU为samples/min、GPU为批次/秒；不是游戏FPS，两者不能相加，真实平均频率仍为空，正式推荐未开放。

## 写入许可、结束与成功判据

后续确认需覆盖一次普通App、一次共同开始、唯一UAC、上述CPU与GPU负载、最多一次75 W及条件80 W恢复；包含固定来源、设备/服务、必要内存凭据与官方Mode1_Profile1/MainOption的既有读取。官方服务可能在C盘保存整份档案和日志，这项副作用需随本次范围确认；助手自写、缓存和证据仍仅当前D盘工程，不在报告中输出凭据。

正常停止用“停止并等待收尾”。窗口X的“后台运行”仅收起，测量继续；本次结束选“完全退出”并确认实际退出。强杀可能留下独立PS继续收尾，不保证强杀恢复，不自动续GPU。出现恢复未知立即保留本RunId和原件，不借旧恢复证据解锁。

本次只验一条正常完整路径，不主动追加取消、强杀、服务故障或第二轮测试。成功需共同结果completed、CPU七套21场景完整、清理/原恢复observed_original、完整终态与错误字段正常，GPU窗口/末批/关闭成功。核验先于提权及CPU检查点先于GPU都需保留实际证据。正常完全退出后核对进程、原件链/摘要和纯文件历史，使用流程已生成的恢复观察，不额外探测设备。

输出沿用`packages/<RunId:N>`、`results/<RunId:N>`、`.tools/blender/results/blender-cpu-stage-<CpuCaptureId:N>`、`outputs/cpu-gpu`及GPU校准results目录；本次验收资料进入上述新acceptance目录。任何失败按实际状态记录，不补跑、不升级正式能力。**本文件尚不是现场执行记录。**
