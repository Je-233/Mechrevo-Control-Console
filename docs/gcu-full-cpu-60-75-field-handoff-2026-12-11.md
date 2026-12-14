## 当前状态：60 W 首次完整测量失败，恢复/清理原件通过，本组结束（2026-12-11）

用户在已许可的普通权限前台执行60 W候选bc690edf-4474-4db5-85ff-44c21b54a2ec并报告退出；CaptureId为e339e93b-3c42-4bb1-a39a-f25b29802074。第3套预热温控检查间隔门禁120.5619ms>100ms停止，包装于23:03:27.501213+08:00退出，exit/nativeExit均1，原终态failed/capture_incomplete。2套预热完整、计分0套，六条预热场景成绩仅诊断保留，没有完整成绩/配对结果。请求等待48ms，记录WaitCall实际120.4858ms；底层延迟根因未证，不将其猜为过热/GC/EMI或系统调度问题。首原DTS42°C、已记录最高91°C；不推断采样空隙温度。

本次清理原件worker/采样join、管道关闭、EMI/DTS/计数器关闭、原生库释放及controller closed/evidenceComplete均通过，事后关联进程观察为0。恢复observed_original，控制链记录80/80/165→60/80/165→80/80/165W，恢复profile原字节与Baseline相同，MainOption和非PL1字段保持。仍非独立硬件恢复/新鲜读回，hardwareVerified/recoveryConfirmed=false。生产只文件历史exit0/allowed=true/reasons=[]，完整清单验证exit1/identityMatched=true/measurementCompleted=false/manifest:incomplete；历史通过不覆盖测量失败，也不授权续跑。

报告.tools/gcu-full-cpu-60w-acceptance-20261211/result-report.md，原始CLI、analysis.json和最终verification/artifact-index同目录。44项现场原件、24项关联摘要、10份附件及6528项当前运行输入保持。本组按失败规则结束：已用60 W候选不重试、不删标记、不换号，75 W候选4d054de3-94fd-4ffb-b500-b12e0d5c77ef未使用，不续75/GPU。现场许可只消费本档一次；下一步仅离线分析等待延迟来源，100ms保护保持。

工程为WinUI3/C#性能测算模块：src产品、tests离线回归、docs范围/交接、outputs历史、.tools控制/原件/验收、.build/pf部署；implemented_offline=T1–T8、deployed=true、prepared=true、field60Attempted=true、candidateRunStarted=true、measurementCompleted=false、field_completed=false、pairFormed=false；同窗功耗未知、hardwareEnergyTimeSemanticsProven=false、formalEligible=false。助手本轮只读文件/进程、两条只文件检查及验收资料写入，无新负载/UAC/服务/设备、Prepare/候选Verify、产品修改、测试构建、联网或commit/push。以下完整保留先前正文原字节，旧阶段状态以时点理解。

## 现场许可已确认：仅60 W一次，待用户普通权限前台执行（2026-12-11）

用户对上一条具名范围与工况确认回复“允许”。记录为60 W候选bc690edf-4474-4db5-85ff-44c21b54a2ec单次前台执行许可，包括用户处理一次UAC及官方服务可能保存C盘profile/log的副作用；不自动扩展至75 W或GPU。风扇/支架/交流电/后台、游戏Profile-1及连续空闲至少10分钟按用户对合并问句的回复记为用户确认，非助手独立读取或测量；实际原DTS、RPM、室温仍未知，运行入口继续核验当时控制条件。

许可后已核对60 W包/独立完整基准、6528项当前输入和实际命令摘要；60/75 W均无launch.once、launch-completion、正式前台目录或results，尚未启动。已交付的start-60w.command.txt由用户普通权限PowerShell执行并处理本档UAC；助手本轮没有启动Start/RunPrepared或提权。执行后等待前台自然返回并告知“60 W 已退出”，再只读验收原件；失败/取消/未知不重试，75 W等待首档完整验收及冷却后另行交接。

当前许可见.tools/gcu-full-cpu-field-handoff-20261211/authorization-60w.json，最新核验见同目录authorization-verification.json和authorization-artifact-index.json；此前verification.json保留交接准备时点，不覆盖之后的许可。工程仍为WinUI3/C#性能测算模块，src产品、tests离线回归、docs范围交接、outputs历史、.tools控制/证据、.build/pf生产；deployed=true、prepared=true、candidateRunStarted=false、field_completed=false。硬件能量时间语义未证，同窗功耗未知、formalEligible=false。以下完整保留先前正文原字节。

# 完整 CPU：60 W 首次现场交接，75 W 待首档验收

2026-12-11。本轮已完成具名交接与只读运行前检查，**尚未请求或取得实际启动确认，没有执行候选**。前阶段四包/两完整指针及两次普通权限Verify保持；本附件提供可审阅的60 W执行范围及命令文本，不让准备阶段记录代替现场许可。

## 固定候选和执行范围

| 项目 | 本次60 W范围 | 后续75 W状态 |
| --- | --- | --- |
| 候选PackageId | `bc690edf-4474-4db5-85ff-44c21b54a2ec` | `4d054de3-94fd-4ffb-b500-b12e0d5c77ef`，不交付启动命令、不自动续跑 |
| 包SHA-256 | `C6FCB6B2E270CF9723637A3E26012CFA88967D70E88F7C9B6D673EF2C22B4C3E` | `74BADEE2E8E9FAD0F1C55658138AE67A6059F77A6E8DEBEEC7C3270D71FC7476` |
| 独立完整基准 | `9556dff2-f503-428b-b289-37ae15e75ee4`，基准不执行 | `309c6e15-8162-4549-bbe6-a468f3e829a3`，基准不执行 |
| 类型与负载 | schema4 / `cpu_gaming60_4w3s_v1`；4套外层预热+3套计分，每套依序monster/junkshop/classroom，共7套、21次full渲染 | 同结构的75 W，仅首档完整验收后再交接 |
| 模式和写入 | 游戏Profile-1，OperatingMode1/profileIndex0；PL1按80→60→80 W，PL2/PL4保持80/165 W，其他字段保持 | 未来80→75→80 W；本轮不执行 |
| 次数 | 当前候选最多一次。前台先文件Verify，再最多一次隐藏UAC，用户手动处理 | 不计入本次启动确认 |

需要明确覆盖的现场副作用：现有控制链与官方服务可能保存整份profile和日志，涉及其C盘官方文件；助手自有输出、缓存和采集仍留在工程内。条件恢复检测外部改动，遇到冲突停止，不用旧快照覆盖外部修改。本次不改官方模式/风扇、不增加服务、不做GPU测量或自动推荐。

## 运行前检查与待确认条件

本轮只读结果：四包原字节SHA、两个完整指针及6528项当前输入匹配；四包共24项未使用路径检查通过。生产pf CPU DLL的一次`--check-measurement-history`为exit0、`allowed=true/reasons=[]`、stderr为空，原始输出在交接证据目录。一次进程观察中官方主程序及关联测量/包装/负载为0；未查询或操作官方服务。上述结论仅对应检查时点，执行入口仍会按当前文件和历史重新检查。

启动前由用户确认：已经连续空闲至少10分钟；沿用同一满风扇设置、支架、交流电和后台条件；游戏Profile-1条件保持，官方主窗口关闭，无其他测量/负载。程序自己核验实际模式、起始档案与控制条件；本轮没有读取当前模式或温度，也没有独立测量RPM/室温，均不得填“已满足”。如辅助温度仍高，最多额外自然冷却20分钟，不满足则结束，不用负载加热配平。

原DTS在Applied之后取得。首条有效原DTS≤70°C是本档及后续配对的原件验收条件，程序没有写PL1前70°C自动门控。现有保护保持：首套前>80°C拒绝，瞬时≥95°C或每套≥90°C持续10秒请求停止，DTS目标50ms、最大年龄/检查间隔100ms；不承诺硬实时物理停机。

工况和现场确认目前均待用户提供。本轮没有预填起温、空闲起止时间、满风扇、模式、已授权或恢复成功，没有生成正式配对条件声明。

## 60 W 前台命令（本轮未执行，现场范围确认后使用）

用户在**普通权限**PowerShell执行。固定调用64位PowerShell7，不能直接管理员启动或改用Invoke的RunPrepared绕过前台。第一行路径末尾含原工程的不可见字符，应完整复制。命令只启动60 W一次，等待前台自然返回；拒绝、未知、失败或取消均保留原件并结束本组，不重试、不换号续跑。

```powershell
Set-Location -LiteralPath 'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​'
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -File '.\.tools\gcu-pl1-control\Start-GcuFullCpuMeasurement.ps1' -PackageId 'bc690edf-4474-4db5-85ff-44c21b54a2ec' -ExpectedSha256 'C6FCB6B2E270CF9723637A3E26012CFA88967D70E88F7C9B6D673EF2C22B4C3E' -AppliedPl1 60
```

同文原字节另存[启动命令文本](../.tools/gcu-full-cpu-field-handoff-20261211/start-60w.command.txt)，只做AST语法检查，没有执行。前台实际顺序为：写launch-intent→验证本档完整基准/当前输入→核对身份回执→检查取消→请求一次UAC→等待退出。因此只有intent不证明已经测量，`status=exited`也不证明成绩/恢复成功。

## 正常取消

需要取消时，在另一个普通权限PowerShell窗口发送以下请求，**原运行窗口保持打开并继续等待**。不要用Ctrl+C、关窗、Kill或宿主停止按钮替代。只写本档前台的cancel.request，不预建results。提权前取消会停止进入提权；已启动时前台在本档`started.once`出现后转交一次取消并等待worker、负载、采样、连接清理及条件恢复。

```powershell
Set-Location -LiteralPath 'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​'
$cancel60Root = Join-Path (Get-Location).Path '.tools/gcu-pl1-control/evidence/full-cpu-launch/bc690edf44744db585ff44c21b54a2ec'
if (-not (Test-Path -LiteralPath (Join-Path $cancel60Root 'launch-intent.json') -PathType Leaf)) { throw '未发现本档前台启动意图；不要预建取消目录。' }
if (Test-Path -LiteralPath (Join-Path $cancel60Root 'exit.json') -PathType Leaf) { throw '本档前台已经结束，请核对原件，不再发送取消。' }
[IO.File]::WriteAllText((Join-Path $cancel60Root 'cancel.request'), 'cancel', [Text.UTF8Encoding]::new($false))
Write-Output '取消请求已交给本档前台，请保留原运行窗口并等待清理、条件恢复和完整退出。'
```

同文另存[取消命令文本](../.tools/gcu-full-cpu-field-handoff-20261211/cancel-60w.command.txt)。本轮没有创建该launch目录、取消标记或运行结果。

## 完整退出后的收件与验收

用户待前台自然返回后告知“60 W 已退出”。不修改或补写现场原件；由助手只读核对实际结果，并记录用户确认的工况来源。需收集的路径均从工程根解析：

| 证据 | 路径/内容 |
| --- | --- |
| 包装 | `.tools/gcu-pl1-control/evidence/full-cpu-launch/bc690edf44744db585ff44c21b54a2ec/` 下launch-intent.json、verification.json、run.stdout.json、run.stderr.txt、exit.json；取消存在时保留cancel.request |
| 固定包执行结果 | `.tools/gcu-pl1-control/packages/bc690edf44744db585ff44c21b54a2ec/` 下package.json、launch.once、launch-completion.json |
| 运行和阶段原件 | `.tools/gcu-pl1-control/results/bc690edf44744db585ff44c21b54a2ec/` 的completion.json、cpu-request.json、cpu-worker-result.json、cpu-diagnostic.json及阶段/快照原件 |
| CPU采集 | 从实际cpu-request/worker/manifest引用读取CaptureId及采集路径；CaptureId不得用PackageId替代，当前未分配 |

完整CPU成绩必须7套齐全、4 warmup+3 scoring、每套三个full场景完成且身份/索引/正成绩/原件SHA通过；只汇总三套计分，保留逐场景和波动。完整模式的`begin_budget`、部分成绩或取消不能当完整成功。

恢复单独核对measurementCompleted、cleanupConfirmed、work.settled、closed、evidenceComplete及所有错误；Baseline/Applied/BeforeRestore/Restored支持80→60→80，非PL1字段及MainOption保持，恢复无冲突、未确认项不写成成功。观察恢复不升级为独立hardwareVerified或完整服务内存恢复证明。

包装exit.json需核status、exitCode、nativeExitCode、cancellationForwardingFailed、身份和精确atUtc；实际关联负载/worker/包装均退出。随后重新执行只文件历史检查要求allowed=true/reasons=[]。本轮历史放行不能预先证明本档结束后的历史仍放行。

## 75 W 的继续条件与指标边界

75 W保持待交接：60 W完整成绩、起温、清理/恢复、历史和包装退出全部验收通过，再从60 W包装exit.atUtc起连续空闲至少600秒，保留子秒；下一档launch-intent.atUtc不得早于边界。经过600秒与连续空闲是不同证据，工况保持由用户确认、未测RPM/室温仍未知。

两档首条有效原DTS都≤70°C且差≤3°C。75 W原DTS只能在实际启动后核对；若第二档运行后不配对，分别保存结果，不补跑、不改号或用负载调整温度。75 W本次没有启动命令，须首档验收后再交接；不自动续GPU。

真实EMI设备时间/更新/缓存语义仍未证明，`hardwareEnergyTimeSemanticsProven=false`、同窗功耗未知、`formalEligible=false`。完整成绩可以独立分层验收，PL1设置值不能冒充实测均功，原始能量也不能自动升级为有效同窗功耗或效率推荐。

当前核对入口：[交接报告](../.tools/gcu-full-cpu-field-handoff-20261211/result-report.md)、[实际检查](../.tools/gcu-full-cpu-field-handoff-20261211/preflight.json)、[最终验证](../.tools/gcu-full-cpu-field-handoff-20261211/verification.json)。先前包摘要见[四包附件](gcu-full-cpu-60-75-packages-2026-12-11.md)，合同以[完整配对设计](superpowers/specs/2026-12-11-gcu-cpu-60-75-full-pair-design.md)为准。
