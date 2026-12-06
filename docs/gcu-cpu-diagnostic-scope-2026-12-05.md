> 执行终态（2026-12-05）：用户已明确授权，本包已于北京时间02:06:17–02:07:44执行一次并失败。75 W经服务/档案/固件确认；第一套预热因后台观察失败取消，无完整成绩。清理确认，恢复前查询无效、未请求80 W，恢复unconfirmed，历史写入检查已阻止。一次许可和launch已消费，禁止再次执行下文命令。详见[本次原件与收尾](../.tools/gcu-pl1-control/acceptance-077ce1b93a4541c6ab578522815742b7/README.md)。以下完整保留准备时范围；其原字节备份在本次acceptance/before/docs中，与授权摘要匹配。

# 新 CPU 固定包的单次现场候选范围

日期：2026-12-05，北京时间。本次仅完成离线准备和范围核对，没有取得或消耗新实机许可，没有执行下文的现场命令。

## 固定包及当前前置状态

| 项目 | 本次值 |
|---|---|
| PackageId / 未来 RunId | `077ce1b9-3a45-41c6-ab57-8522815742b7` |
| 包原件 | [package.json](../.tools/gcu-pl1-control/packages/077ce1b93a4541c6ab578522815742b7/package.json) |
| 原始字节数 | 1,182,752 |
| SHA-256 | `28C95795B5EB853877508DF7745BBE33F9D33E818A577F7400B4938593BEA288` |
| 固定输入 | 5,778 项，完整重算清单的路径、顺序和 SHA-256 全部匹配 |
| 准备状态 | `prepared`、`executed=false`；无 `launch.once`、`launch-completion.json` 或本包 results 目录 |
| CPU 与历史读取产物 | `.build/grh` 的既有 Release 产物 |
| 固件读取组件 | `.build/rr` 的既有四个 DLL，可信 SHA-256 和 MVID 均匹配，仅检查文件和 PE 元数据 |
| PowerShell 宿主 | PowerShell 7.6.9 / .NET 10.0.14 / X64 |
| CPU 的独立 dotnet | 工程内 `.tools/dotnet/dotnet.exe`，本地 Microsoft.NETCore.App 10.0.15；运行依赖已纳入固定清单 |

包摘要由 Prepare 返回值、.NET SHA256 原字节计算和 Get-FileHash 三者交叉核对。[本轮包核验](../.tools/gcu-cpu-package-20261205/package-verification.json)、[固件文件核验](../.tools/gcu-cpu-package-20261205/firmware-files.json)及[独立范围核对](../.tools/gcu-cpu-package-20261205/scope-review.md)均保存在工程内。

当前新 CPU 产物执行精确 `--check-measurement-history` 返回 exit0、`allowed=true`、`reasons=[]`、stderr 空。共享历史已采纳 c4 独立恢复；旧 6eba 失败原件仍为 `failed/unconfirmed`，没有被改写为成功。这是本地历史证据核验，不是当前设备读回，也不是新现场许可。实际启动前由现有入口再次检查全部输入、宿主和历史。

相比已消费的旧 6eba 包，新清单用 grh 的四项产物替代 gci 的四项，新增绑定 MeasurementHistory.ps1 和 190 项本地 dotnet 运行依赖，另有七份脚本绑定此前已经完成的修正；因此从 5,587 项变为 5,778 项。本轮没有修改这些脚本或产物；[差异清单](../.tools/gcu-cpu-package-20261205/differences-from-6eba.json)中的 removed 仅指不再被新包引用，磁盘旧文件保留。

## 固定流程与温控

1. 只使用本包，不再次 Prepare。运行入口重新核对原字节摘要、固定宿主、完整输入和共享历史，然后独占消耗 `launch.once`。不重连、重跑或自动重试。
2. 官方主窗口保持关闭，工具不打开或跳转官方控制台。先核对来源、服务实例和连接身份，在游戏模式 OperatingMode=1、Profile 索引0、Name=Mode1_Profile1，取得服务前后状态、完整档案及固件的 80/80/165 W 基线。
3. PL1 最多请求一次 75 W，PL2/PL4 保持 80/165 W。确认 Applied 的服务前后状态、档案和固件一致，再启动独立 CPU 工作进程。
4. 固定运行 Gaming75：4 套预热、3 套计分，每套 monster、junkshop、classroom，共21个场景。首套负载启动前初温严格大于80°C拒绝；采样温度达到95°C停止，或连续观测达到90°C满10秒停止。高温计时每套重置，套内跨三个场景保持，低于90°C的样本清零；套间没有测温的区间不累计，也不视为已降温。
5. 初温检查位于75 W应用之后，起温拒绝仍可能需要条件恢复。目标检查周期50 ms，游戏入口的检查间隔和样本年龄上限均100 ms；交流离线或读取失败、温度读取失败、参考温度不是100°C、样本时间异常、样本过期或检查间隔超限均停测。这是采样检查，同步调用和系统调度不保证硬实时。
6. 父端持续收取后台状态并保活。工作期间的状态观察是 `serviceOnly`，不代表持续读取固件和完整档案。取消、状态冲突、PL1偏离75 W、观察或记录失败会请求 CPU 停止并等待收尾。

## 正常停止与条件恢复

正常取消只使用本包运行目录中的普通空文件：

```text
.tools/gcu-pl1-control/results/077ce1b93a4541c6ab578522815742b7/cancel.request
```

运行目录建立后才创建此文件，并保持父进程运行、等待收尾。取消一经观察便锁存；删除文件不会撤销取消。Ctrl+C、关窗口和强杀不属于正常取消。父端通过命名事件请求 CPU 停止，并等待退出及结果；没有等待超时后强杀的兜底。CPU能观察父退出，但父进程已退出时不能承诺功耗恢复。

只有工作进程退出且清理确认，或明确工作未启动，才进入 BeforeRestore；清理未知时不会查询或请求恢复。重新核对身份、服务前后状态、档案/MainOption及固件，仍符合原 Applied 的75/80/165 W且没有锁存冲突，才最多请求一次80 W并固定读回。取消或测量失败本身不禁止满足条件的恢复。若恢复前已观察到原80 W，则零写、记录 `observed_original_without_restore`，本轮仍按失败保存。

身份、模式、索引、非PL1字段，以及实际观察到的整档/MainOption冲突会锁存，后来的匹配不能清除；Apply/Restore发送前还检查排空状态和身份。工作期间单独观察到PL1偏离75 W会锁存测量失败并停测，该分支本身不设置冲突锁存；清理后重新满足条件时仍可能恢复。发送前积压帧中的PL1不符会锁存冲突。

有条件恢复由PowerShell主动请求80 W，并非硬件自动复原。断连、身份或设置冲突、退出或清理不明可能导致无法恢复。失败保留原件及后续写入限制，不追加写入、不删除或重标失败记录来解锁。

## 待确认的一次现场范围

建议仅验本包的正常完整CPU负载及正常结束后的条件恢复；不主动注入取消、父退出或故障，不自动接GPU，不升级正式能力。预检失败即保留原因，不修改环境追求成功，不自动重跑。

本次许可需要明确包含：

- 一次管理员/UAC启动；读取官方来源、服务实例、现有连接、注册表身份和必要凭据，凭据只在内存；沿用固定驱动检查与只读固件调用。
- 读取固定官方 `C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\Mode1_Profile1.json` 和同目录 `MainOption.json`。
- 上述最多一次75 W请求、4预热+3计分真实CPU负载，以及清理与条件核对通过后最多一次80 W请求和读回。
- 官方服务自身可能保存C盘完整档案及日志的本次例外。工具自身的临时目录、输出和证据仍只写当前D盘工程。

期间保持交流供电，不并行手工改模式、档位或功耗；入口不自动提权或重启服务。管理员启动前把 TEMP/TMP、APPDATA/LOCALAPPDATA/USERPROFILE、DOTNET_CLI_HOME、XDG_CACHE_HOME/XDG_CONFIG_HOME 和 PSModuleAnalysisCachePath 置于本轮工程目录，关闭遥测；启动器采用隐藏窗口并在D盘保存标准输出、错误和退出记录。若需要关闭已有官方窗口，只正常关闭，不强杀服务。

下列固定命令仅供许可后使用；本轮未执行：

```powershell
& .\.tools\gcu-pl1-control\Invoke-GcuCpuDiagnostic.ps1 `
  -RunPrepared '077ce1b9-3a45-41c6-ab57-8522815742b7' `
  -ExpectedSha256 '28C95795B5EB853877508DF7745BBE33F9D33E818A577F7400B4938593BEA288'
```

从当前工程根目录、在上表固定PowerShell宿主运行一次。若包、输入或宿主变化，先返回离线核对，不能换摘要后继续现场。旧6eba、9f及c4许可和启动标记已消费，均不复用。

## 分项成功判据与输出

- 本包新 RunId 和独立 CaptureId 正确关联，包/请求/manifest摘要一致；七套、21场景及计分数据通过现有完整性判据，`measurementCompleted=true`，不得用旧成绩补齐。
- 工作进程和负载退出、工作线程结束、读取器、管道及原生库清理有据，`settled=true`、`cleanupConfirmed=true`；不能只看退出码。
- 条件恢复的服务前后、固件和整档比较通过，`recovery=observed_original`；同时要求 `status=diagnostic_completed`、`closed=true`、`evidenceComplete=true`、错误为空，75/80 W各最多一次请求。
- 控制原件与 `cpu-diagnostic.json` 存在 `.tools/gcu-pl1-control/results/077ce1b93a4541c6ab578522815742b7/`；采集原件在 `.tools/blender/results/blender-cpu-stage-<CaptureId无横线>/`，按编号和摘要关联。完成最终进程退出与既有原件保护核验，再运行纯文件历史检查。

测量完整、资源清理与功耗恢复分别记录。该入口来源为 `gcu_service_diagnostic`，不填造Window，`ControlVerified=false`、`FormalEligible=false`、真实平均频率为空；计分允许明确记录 `score_window_not_covered`，完整成绩不等于逐核计数覆盖完整。缓存观察不证明查询新鲜性、全程保持75 W、原子控制权或完整服务内存恢复。一次正常成功也不等于真实取消、父退出及全部故障路径均已验收。

本轮资料见[离线准备目录](../.tools/gcu-cpu-package-20261205/README.md)。下一步是针对本包及上述一次实机范围取得明确许可，再按固定命令及D盘隐藏启动要求执行一次；本轮未创建或消耗现场启动标记。
