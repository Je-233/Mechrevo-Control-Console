# 后台CPU→GPU共同入口：新构建与一次正常完整验收范围

日期：2026-12-06。当前编码与失败路径显示已完成离线修复；本文件描述供后续确认的一次新现场范围，本轮未打开App、UAC、连接服务或运行负载。此前555尝试已结束，不复用其单次许可。


本轮仅修复标准输出UTF-8、启动失败记录位置展示，并绑定独立gu构建；完整路径/编号/SHA和原控制恢复规则保持。15项C#与19项PowerShell定向回归、Tests/CPU/Host/App Release及746项部署核对通过，见[离线交付](../.tools/gcu-encoding-fix-20261206/result-report.md)。旧72和555包原字节保留，但固定输入已因脚本/构建更新而失配，不执行旧包。下面CPU/GPU范围沿用既有实现，没有增加负载轮数或调频功能。

## 1. 固定输入与运行编号

| 项目 | 本次值 |
| --- | --- |
| 离线输入基准PackageId | `7e5fdf4e-2404-4fbd-9900-fc5f76188d88` |
| 基准原件 | [package.json](../.tools/gcu-pl1-control/packages/7e5fdf4e24044fbd9900fc5f76188d88/package.json) |
| 原始字节SHA-256 | `C6F5B7EF45F37495318CCB47A02DBFC584140637926213D8C6E75274E9627535` |
| 大小 / 输入 | 1,360,017字节 / 6,524项，包括746项实际App部署文件 |
| 状态 | prepared、executed=false，无launch、results或共同记录 |
| 固定PS宿主 | `C:\Program Files\PowerShell\7\pwsh.exe`，7.6.9 / .NET 10.0.14 / X64 |
| 实际App目录 | `.build/gu/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64` |
| CPU/历史与固件读回 | 新gu构建；固件读回继续既有rr四个可信DLL |

[包核验](../.tools/gcu-encoding-fix-20261206/package-verification.json)、[部署核验](../.tools/gcu-encoding-fix-20261206/deployment-audit.json)和[纯文件历史](../.tools/gcu-encoding-fix-20261206/History-20261205-170310770/result.json)记录实际结果。历史allowed=true仅说明已有文件可继续，不是当前设备读回。

**现有App的开始按钮会新建RunId，并为它执行Prepare。** 基准包固定本次批准所依据的构建输入；它不是UI可选的预先运行编号。现场只允许一次新App操作，取得新的实际RunId=PackageId，CPU/GPU仍各自CaptureId。实际包的编号、创建时间和包本身SHA可不同，完整文件路径/顺序/SHA、runtime、scope必须与基准相同。

基准CPU包的scope是CPU阶段；本文件另外明确App随后GPU阶段。不能把直接运行基准包的CPU命令当作共同入口验收。本范围也不包含选择旧包、重新开始失败运行或另补一轮停止测试。

## 2. 启动前与提权前核对

1. 确认本文件的一次范围已获得新许可；保持交流供电，关闭官方控制台，不并行手动改模式、档位、功率或频率。
2. 对gu实际部署和基准6,524项输入重新做纯文件核验，确认基准仍未launch、原历史无阻止；不重建或修改固定输入追求通过。
3. 使用普通权限从固定目录启动`PerformanceTuner.App.exe`，启动环境的TEMP/TMP、APPDATA/LOCALAPPDATA、USERPROFILE、DOTNET_CLI_HOME及XDG缓存指向本工程`.tools/gcu-encoding-fix-20261206/acceptance/app-env/<变量名>`；设置工程内DOTNET_ROOT并关闭遥测，清除进程级PERFORMANCE_TUNER_DEV_LOG_DIRECTORY以使用普通模式。截图、进程记录和包装日志写入同一acceptance目录。App初始化的实际读取范围见下节；当前没有执行这个启动步骤。
4. 只点击共同CPU→GPU开始一次。记录界面共同编号，并与本次新staging/start.json及新package.json绑定。App先准备文件，再出现唯一UAC；保持UAC待确认。
5. 在批准该UAC前，用下面纯文件比较脚本传入**本次界面编号**。它核对新包与基准、当前全部输入、staging包SHA，以及无launch/results/共同JSON。仅通过时继续；失配则拒绝UAC并保留原件，不重试。检查时不按“最新目录”猜测编号。

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive `
  -File '.\.tools\gcu-encoding-fix-20261206\Verify-PreparedInputs.ps1' `
  -AppRunId $本次界面共同编号
```

此命令中的编号必须在现场从本次App取得；当前没有预造该编号或staging。脚本只检查文件，不批准UAC、不启动包。普通权限到提权的事件访问仍需本次现场观察；UAC拒绝或启动失败后不再发起第二次。

## 3. CPU阶段与恢复

固定后台流程核对来源、服务/连接身份，以及Gaming OperatingMode=1、索引0、Mode1_Profile1。Baseline必须由服务前后、完整官方档案和固件确认80/80/165 W；保持PL2/PL4=80/165 W，最多一次请求PL1=75 W。Applied一致后才启动固定Gaming75 CPU工作进程。

CPU为4套预热+3套计分，每套monster、junkshop、classroom，共21场景。首套前>80°C拒绝；采样发现≥95°C停止，或单套内≥90°C持续10秒停止；高温计时按套重置。目标温控周期50毫秒，既有间隔/样本年龄上限100毫秒，交流/读取/时钟及参考温度校验保持；不保证系统调度硬实时。首套检查发生在75 W应用之后，拒绝负载仍可能需要条件恢复。

CPU结束先等待负载退出并确认清理，再核对BeforeRestore完整条件；身份、模式、档位、非PL1字段和原档案符合且没有锁存冲突时，最多一次请求80 W并固定读回。清理未知、断连、冲突或核对失败可能不执行恢复；已为原值时零写，保留本轮实际失败状态。协议发送/响应各有既有25秒预算，取消可能等待当前协议调用让出；不重连、重发或自动重跑。

只有整个PS终态已写完并退出、CPU完整、清理/本轮原恢复确认、原件核验和共同CPU检查点保存均成功且未取消，才进入GPU。后台worker退出码或心跳成功不能替代这些条件。

## 4. App与GPU的实际现场读取范围

依据[只读运行范围核对](../.tools/gcu-joint-package-20261205/runtime-scope.md)，打开App时已读取工程历史、BIOS注册表型号、CPUID/封装拓扑和固定NVIDIA设备名称/身份，并打开后关闭NVML；因此打开App本身属于现场范围。普通启动当前注入Unavailable正式会话，不因此连接GCU；选择“游戏”只选择查看页，不替用户切换官方档位。标题中的“离线基础”不表示零设备访问。

GPU沿用当时当前设置，在App进程内运行，没有第二次UAC。具体范围如下：

| 项目 | 本次允许的既有行为 |
| --- | --- |
| 负载 | Direct3D11固定d3d11-uint-mix-v3，DXGI核对10DE:25A2:11401D05及LUID，运行时编译现有计算着色器；不锁频、偏移或切档 |
| 时序 | 负载前观察2秒；负载预算4秒，至少2秒预热后采约1秒计分窗口；停载后观察2秒，再校验最后完成批次。初始化/释放另耗时，不承诺严格总秒数 |
| GPU温停 | 现场读取NVML slowdown阈值，要求>10且≤150°C；停止线为该值−10°C，温度为0或≥停止线、读取失败均停。当前不预填实际阈值 |
| 采样与供电 | 目标250毫秒，检查交流供电；计分批次间隔或末批到CPU尾帧>250毫秒拒绝窗口。原生调用不是硬实时，250毫秒不是必达温停延迟 |
| 温控区别 | GPU阶段采GPU温度与CPU EMI能量，不继续执行CPU阶段的DTS 95°C/90°C持续温停策略 |
| 成绩与功耗 | GPU为批次/秒；GPU功耗来自选定NVML尾帧、约1秒驱动平均，CPU同窗功耗来自EMI封装能量差；GraphicsClockMHz为瞬时图形频率，真实平均频率仍为空 |
| 成功条件 | 有效联合窗口、末批校验、NVML关闭均成功且无错误才保留有效成绩；取消/失败保留已有原件和可能的pending/unverified_window |

GPU最高温度指已采样本的最高值，包含前后观察，不表示连续峰值。CPU/GPU为顺序配对，不是同时满载或组合最优验证；本次不开展GPU多轮聚合或多档扫描。

## 5. 正常停止、异常与退出

一次目标为正常完整路径，不主动注入故障或安排第二次中途取消测试。若需要停止，使用App现有停止或正常关闭；App取消只发停止请求并等待原任务。CPU端等待started.once出现后才写cancel.request，不提前创建GCU结果目录，继续等待清理和条件恢复以及整个PS退出。

GPU使用同一取消token，在采样/批次等待/校验边界观察并释放D3D、EMI、NVML。窗口X会提供“后台运行/完全退出/取消”；后台运行只收起到通知区，测量继续。本次正常完成后选择“完全退出”并核对实际退出；若提前完全退出，则按停止流程等待。

若App意外被强杀，已启动助手/PS可能独立继续收尾；没有自动续GPU，也不承诺强杀后一定恢复。不要用Kill、Ctrl+C或关闭控制台替代正常停止。出现恢复未知时保留本次RunId和全部原件，结束本轮，不借旧独立恢复凭据或旧许可重新运行。

## 6. 本次需明确覆盖的现场权限与写入

- 一次真实App共同操作、一次UAC及上述CPU负载、最多一次75 W和条件一次80 W恢复；完整CPU之后才允许一次现有GPU阶段。
- 按固定实现读取当前官方来源、设备/驱动身份、服务/连接、必要内存凭据，以及固定Mode1_Profile1.json/MainOption.json；不把凭据写入报告。
- 官方服务可能保存C盘整份档案与日志，这是本次需明确允许的副作用；助手包装、缓存、stdout/stderr、基线副本和原件只写当前D盘工程。
- 新实际包在`.tools/gcu-pl1-control/packages/<RunId:N>`；CPU控制原件在同工具的`results/<RunId:N>`；采集原件在`.tools/blender/results/blender-cpu-stage-<CpuCaptureId:N>`；App staging及共同结果在`outputs/cpu-gpu`。
- GPU原件在`.tools/main-measurement-2026-11-20/gpu-calibration/results/gpu-stage-<GpuCaptureId:D>.json`及可能的.pending；Blender缓存/日志使用`.tools/blender/r/`和`.tools/q/`。此前[目录核对](../.tools/gcu-joint-package-20261205/cache-layout.json)确认一个脚本和三个场景入口均已为s，不需要现场迁目录；包输入变化仍按既有规则停止，不临时改固定资源。

## 7. 成功判据与收尾

本次共同结果必须为completed，CPU来自本次后台包，7套21场景完整且成绩有效、清理确认、恢复为observed_original、closed/evidenceComplete及完整PS终态均通过；错误为空、sessionError=null。GPU使用不同CaptureId，其完整窗口/末批结果和关闭成功由现有读取器确认。CPU与GPU单位分别保留，不能相加或冒称游戏FPS。

记录普通权限→提权、CPU→保存→GPU的实际顺序与最终界面；正常退出后核对进程退出、原件链/摘要与纯文件历史，并保存本次具体RunId/包SHA/CaptureId。使用流程已经产生的恢复证据，不为收尾追加未限定的设备读取。任何失败都按真实状态保存，不补造共同成功、不续跑。

本轮不升级FormalEligible/ControlVerified等正式能力，不证明所有故障/主动停止/强杀场景，不新增真实平均频率或正式推荐。下一步只在本文件收尾并获得针对本范围的新确认后，执行一次正常完整共同测量。
