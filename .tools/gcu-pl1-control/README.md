## 2026-12-14 三阶段诊断接入设计，未改控制实现

[设计稿](../../docs/superpowers/specs/cpu-core-three-stage-execution-and-calibration-2026-12-14.md)规划复用 `Invoke-GcuFieldSession` 与 `Invoke-GcuOfflineFlow` 的单会话、写前观察、冲突门禁、worker settled 检查和最多一次恢复。当前完整 CPU 包及入口均未改变；没有创建三阶段包或现场命令。

## 2026-12-13 游戏模式 75 W 完成，两档起温差超出配对范围

[本轮验收](../../outputs/cpu-limit/watch-75w-20261213/acceptance-75w/result-report.md)已结束。75 W 候选 `19232282` 和计划 `95d62b5f` 均已使用，旧命令失效。三套计分完整，用户报告退出后背光正常。与 60 W 首温相差 8°C，未通过同条件配对。[收尾核对](../../outputs/cpu-limit/watch-75w-20261213/acceptance-75w/control.json)确认清理完成，控制记录为 80 → 75 → 75 → 80 W，配置文件恢复原字节，硬件恢复未独立证实。事后全局历史放行。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 已获一次许可，交接时尚未启动

[授权与工况](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/authorization-75w.json)绑定观察计划 `95d62b5f` 和候选 `19232282`。已核对[本轮前台命令](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/commands.json)及[文件历史](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/history.stdout.json)。用户按[双窗口交接](../../docs/gcu-cpu-limit-watch-75w-2026-12-13.md)先启动观察器，看到匹配的就绪提示后再启动一次 75 W。若出现失败、超时或不确定，保留原件，不重试。由用户处理一次管理员确认，等待条件恢复及完整退出。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 观察计划已离线核验，现场待单独确认

[本档交接](../../docs/gcu-cpu-limit-watch-75w-2026-12-13.md)使用已核验的完整 75 W 候选 `19232282`、基准 `35c0591f` 和独立观察计划 `95d62b5f`。首档取 `5dc29d6f`。当前仅完成[离线验收](../../outputs/cpu-limit/watch-75w-20261213/result-report.md)，75 W 未获现场许可。前台和取消文本均已核对，未执行。不得复用首档命令。需先确认本次现场工况及单次范围，再由用户在观察器就绪后启动 75 W。

以下保留此前记录。

## 2026-12-13 游戏模式 60 W 诊断完成，低功耗未重现

[本轮验收](../../outputs/cpu-limit/watch-60w-20261213/acceptance-60w/result-report.md)核对了 20 份控制和运行附件及 18 份采集附件。前台及测量退出码均为 0，清理、清单及事后历史检查通过。控制记录为 80 → 60 → 60 → 80 W，配置档案恢复至初始字节，硬件恢复未独立确认。候选 `5dc29d6f` 和计划 `537052d9` 的单次许可已用，原启动命令已失效。75 W 尚未获许可，正式推荐关闭。

以下保留此前记录。

## 2026-12-13 候选 `5dc29d6f` 已获一次前台许可，尚未启动

[交接说明](../../docs/gcu-cpu-limit-watch-2026-12-13.md)要求用户先启动记录计划 `537052d9`。记录器就绪后立即在普通权限窗口二启动此候选，处理一次管理员确认。取消用[本轮取消文本](../../outputs/cpu-limit/watch-60w-20261213/cancel-60w.command.txt)，按实际阶段等待清理和恢复。失败不重试，不续 75 W 或显卡。以下为此前记录。

## 2026-12-13 新 60 W 候选仅完成文件核验

[本次候选](packages/5dc29d6f512b4aa8928c7c47b9a48b4f/package.json) `5dc29d6f` 与 `full60-input-baseline.json` 所指 `384663f5` 的 6,528 项输入相同。[文件验收](../../outputs/cpu-limit/watch-60w-20261213/result-report.md)和历史复核通过。[现场说明](../../docs/gcu-cpu-limit-watch-2026-12-13.md)要求获单独确认后，先运行独立观察器并看到就绪提示，再由用户从另一个普通权限窗口启动本档前台，保留第三个窗口用于正常取消。当前未授权、未启动。旧命令不复用，不续 75 W、显卡或系统跟踪。下文为此前记录。

## 2026-12-13 修复版 60 W 完成七套，渲染平均功耗 18.27 W，75 W 待评估

[60 W 验收记录](../../outputs/cpu-priority/markers-20261213/acceptance-60w/result-report.md)确认 `3ffe5187` 的前台及测量退出码均为 0，清理及事后历史通过，控制记录为 80→60→80 W。恢复后的配置文件与初始文件逐字节相同，硬件恢复未独立确认。测得的渲染功耗偏低，现有控制记录无法判定原因。原启动和取消命令已失效，不重试。75 W 候选 `19232282` 未启动，未获许可。下方为此前记录。

## 2026-12-13 计分修复版 60 W 已获单次许可，待用户前台启动

[本次许可](../../outputs/cpu-priority/markers-20261213/handoff-60w/authorization-60w.json)绑定 60 W 候选 `3ffe5187` 和独立基准 `384663f5`。由用户按[本组说明](../../docs/gcu-full-cpu-score-markers-2026-12-13.md)在普通权限前台启动一次。若需取消，使用[本档取消文本](../../outputs/cpu-priority/markers-20261213/handoff-60w/cancel-60w.command.txt)，保留原窗口直到退出。交接时没有启动记录。75 W 候选 `19232282` 未获许可。以下为此前记录。

## 2026-12-13 计分结束标记漏读已修复，原始日志 21 个场景回放通过

[新四包](../../docs/gcu-full-cpu-score-markers-2026-12-13.md)对应 60 W 基准 384663f5、候选 3ffe5187，75 W 基准 35c0591f、候选 19232282。两个完整指针已刷新，候选核验通过，均未授权或运行。旧 60 W 候选 d533acdb 已使用，75 W 候选 73c74196 不续跑。原应用及短测基准保持原值，不能用于当前构建。见[验收结果](../../outputs/cpu-priority/markers-20261213/result-report.md)。下方为历史记录。

## 2026-12-13 完整游戏 60 W 跑完七套，计分日志漏读导致验收失败，本组结束

[现场验收](../../outputs/cpu-priority/full-20261213/acceptance-60w/result-report.md)对应候选 d533acdb。前台与测量程序退出码均为 1。原始计分日志有一处结束标记未被识别。工作程序及控制会话已清理，控制记录显示 80→60→80 W，配置档案恢复后字节一致，硬件恢复未独立确认。全局历史放行。原许可已使用，保留现场文件和一次性标记。本组 75 W 候选 73c74196 未启动。以下为历史记录。

## 2026-12-13 新版完整游戏 60 W 已获单次许可，待用户前台启动

[本次现场许可](../../outputs/cpu-priority/full-20261213/handoff-60w/authorization-60w.json)绑定候选 d533acdb 和完整基准 738dd864。前台入口为 [Start-GcuFullCpuMeasurement.ps1](Start-GcuFullCpuMeasurement.ps1)。用户自行启动，交接时尚未执行。75 W 候选 73c74196 未获许可。以下为此前状态。

## 2026-12-13 完整游戏 60 W 和 75 W 已接入温控线程提级，两档待现场验证

[新四包与候选摘要](../../docs/gcu-full-cpu-highest-pair-2026-12-13.md)对应生产目录 `.build/pf/bin/`。`full60-input-baseline.json` 指向 738dd864，`full75-input-baseline.json` 指向 a6a4ae34。候选 d533acdb、73c74196 均已核对 6,528 项输入，未启动。基准仅作核对。原应用和两种短测基准保留，程序摘要不匹配，不可复用。全局历史通过不等于现场许可。见[离线验收](../../outputs/cpu-priority/full-20261213/result-report.md)。以下为历史记录。

## 2026-12-13 独立 60 W 高优先级诊断完成七套，单次许可已使用

[本次验收](../wd/29aa915b726c417eb73432322d86f2a8/acceptance/result-report.md)对应独立候选 0e843b3c。测量和记录器退出码均为 0，七套完成，清理通过。控制记录显示 80→60→80 W，恢复后档案与原件逐字节相同。硬件恢复未独立确认。前后文件历史检查均放行。本次基准只用于核对，单次许可已使用。以下为历史交接。

## 2026-12-13 独立 60 W 高优先级诊断已通过离线验收，现场未启动

`packages/` 新增独立 60 W 基准 2ddf5bc7 和候选 0e843b3c，均未执行。[本轮独立入口](../cpu-highest-60/README.md)使用独立基准指针。生产入口、原五个指针和旧组状态保持。当前文件历史放行，尚无本次现场许可。见[验收报告](../../outputs/cpu-priority/solo-20261213/result-report.md)。下文为此前记录。

## 2026-12-13 普通版 60 W 已在第二套预热超限停止，本组结束

[普通版验收](../wd/36450f122ce7576694a1ab6a3c72f4f6/acceptance/result-report.md)对应 `packages/` 中的候选 `ae3ddc7f`。测量因温控检查间隔超限停止，状态为 `failed`。采集清理完成，观察到控制记录回到 80 W，恢复后档案与原件逐字节一致，未独立确认硬件恢复。前后文件历史检查均放行。保留本轮启动和收尾记录。诊断版 `a4979697` 未启动，旧许可已使用。以下为历史交接。

## 2026-12-12 完整游戏 60 W 另有两版独立对照包

`packages/` 新增普通版和优先级诊断版各一个基准和一个候选，均未执行。完整编号见[对照方案](../../docs/gcu-cpu-priority-pair-2026-12-12.md)。两版通过[专用入口](../cpu-priority-diagnostic/README.md)选择各自的采集程序和独立基准。此目录原五个基准指针和生产入口保持原样。两版文件核验与全局历史检查均通过，见[本地验收](../../outputs/cpu-priority/pair-20261212/result-report.md)。旧启动许可与旧短测处置回执不适用于本组，现场尚未授权。以下为此前记录。

## 当前状态：60 W 首次完整测量失败，恢复/清理原件通过，本组结束（2026-12-11）

用户在已许可的普通权限前台执行60 W候选bc690edf-4474-4db5-85ff-44c21b54a2ec并报告退出；CaptureId为e339e93b-3c42-4bb1-a39a-f25b29802074。第3套预热温控检查间隔门禁120.5619ms>100ms停止，包装于23:03:27.501213+08:00退出，exit/nativeExit均1，原终态failed/capture_incomplete。2套预热完整、计分0套，六条预热场景成绩仅诊断保留，没有完整成绩/配对结果。请求等待48ms，记录WaitCall实际120.4858ms；底层延迟根因未证，不将其猜为过热/GC/EMI或系统调度问题。首原DTS42°C、已记录最高91°C；不推断采样空隙温度。

本次清理原件worker/采样join、管道关闭、EMI/DTS/计数器关闭、原生库释放及controller closed/evidenceComplete均通过，事后关联进程观察为0。恢复observed_original，控制链记录80/80/165→60/80/165→80/80/165W，恢复profile原字节与Baseline相同，MainOption和非PL1字段保持。仍非独立硬件恢复/新鲜读回，hardwareVerified/recoveryConfirmed=false。生产只文件历史exit0/allowed=true/reasons=[]，完整清单验证exit1/identityMatched=true/measurementCompleted=false/manifest:incomplete；历史通过不覆盖测量失败，也不授权续跑。

报告.tools/gcu-full-cpu-60w-acceptance-20261211/result-report.md，原始CLI、analysis.json和最终verification/artifact-index同目录。44项现场原件、24项关联摘要、10份附件及6528项当前运行输入保持。本组按失败规则结束：已用60 W候选不重试、不删标记、不换号，75 W候选4d054de3-94fd-4ffb-b500-b12e0d5c77ef未使用，不续75/GPU。现场许可只消费本档一次；下一步仅离线分析等待延迟来源，100ms保护保持。

工程为WinUI3/C#性能测算模块：src产品、tests离线回归、docs范围/交接、outputs历史、.tools控制/原件/验收、.build/pf部署；implemented_offline=T1–T8、deployed=true、prepared=true、field60Attempted=true、candidateRunStarted=true、measurementCompleted=false、field_completed=false、pairFormed=false；同窗功耗未知、hardwareEnergyTimeSemanticsProven=false、formalEligible=false。助手本轮只读文件/进程、两条只文件检查及验收资料写入，无新负载/UAC/服务/设备、Prepare/候选Verify、产品修改、测试构建、联网或commit/push。以下完整保留先前正文原字节，旧阶段状态以时点理解。

## 现场许可已确认：仅60 W一次，待用户普通权限前台执行（2026-12-11）

用户对上一条具名范围与工况确认回复“允许”。记录为60 W候选bc690edf-4474-4db5-85ff-44c21b54a2ec单次前台执行许可，包括用户处理一次UAC及官方服务可能保存C盘profile/log的副作用；不自动扩展至75 W或GPU。风扇/支架/交流电/后台、游戏Profile-1及连续空闲至少10分钟按用户对合并问句的回复记为用户确认，非助手独立读取或测量；实际原DTS、RPM、室温仍未知，运行入口继续核验当时控制条件。

许可后已核对60 W包/独立完整基准、6528项当前输入和实际命令摘要；60/75 W均无launch.once、launch-completion、正式前台目录或results，尚未启动。已交付的start-60w.command.txt由用户普通权限PowerShell执行并处理本档UAC；助手本轮没有启动Start/RunPrepared或提权。执行后等待前台自然返回并告知“60 W 已退出”，再只读验收原件；失败/取消/未知不重试，75 W等待首档完整验收及冷却后另行交接。

当前许可见.tools/gcu-full-cpu-field-handoff-20261211/authorization-60w.json，最新核验见同目录authorization-verification.json和authorization-artifact-index.json；此前verification.json保留交接准备时点，不覆盖之后的许可。工程仍为WinUI3/C#性能测算模块，src产品、tests离线回归、docs范围交接、outputs历史、.tools控制/证据、.build/pf生产；deployed=true、prepared=true、candidateRunStarted=false、field_completed=false。硬件能量时间语义未证，同窗功耗未知、formalEligible=false。以下完整保留先前正文原字节。

## 当前状态：完整 CPU 60 W 现场交接与只读检查已完成，候选尚未启动（2026-12-11）

已为固定60 W候选bc690edf-4474-4db5-85ff-44c21b54a2ec完成具名现场交接，正文docs/gcu-full-cpu-60-75-field-handoff-2026-12-11.md，证据.tools/gcu-full-cpu-field-handoff-20261211/。60 W启动/正常取消命令只保存为文本并做AST检查，未执行；75 W的4d054de3-94fd-4ffb-b500-b12e0d5c77ef保持待60 W完整验收后交接，没有75 W启动命令。

本轮四包/两完整指针及6528项当前输入匹配、24项未使用路径通过；一次普通权限pf CPU DLL只文件历史检查exit0、allowed=true/reasons=[]，原始stdout/stderr与调用摘要保留。一次只读进程观察官方主程序和关联测量/包装/负载均0，不等于当前模式、连续空闲或硬件读回。风扇/支架/供电/后台、连续空闲和现场范围待用户确认，原DTS未测，RPM/室温未知；没有预填工况或配对条件声明。

下一实际现场需明确仅该60 W一次、用户普通权限前台处理一次UAC及官方服务可能保存C盘profile/log的副作用；失败/取消/未知不重试。七套/21次full完整成绩、清理/恢复/历史及包装退出全通过后，再从精确exit时间起连续空闲至少600秒才考虑75 W，两档首原DTS≤70且差≤3为事后验收条件；不自动续档/GPU。完整模式begin_budget不能作为成功。

工程仍为WinUI3/C#性能测算模块，src产品/合同、tests离线回归、docs设计/交接、outputs历史、.tools控制采集/证据；.build/fcp构建与.build/pf部署不变。当前implemented_offline=T1–T8、deployed=true、prepared=true、candidateRunStarted=false、field_completed=false；hardwareEnergyTimeSemanticsProven=false，同窗功耗未知，formalEligible=false。本轮仅交接资料、只读文件/进程和文件历史检查，无重复Prepare/Verify、Start/RunPrepared/UAC/服务/设备/负载、产品测试源码改动、构建/测试、联网或commit/push。以下完整保留此前正文原字节。

## 当前状态：完整 CPU 60/75 四包与两个独立完整指针已准备，现场未执行（2026-12-11）

已为验收后的pf三组部署创建四个全新schema4包：60/75 W各一个基准与一个候选，每包Prepare一次、6528项真实输入；同档scope/runtime/有序files一致。新增full60-input-baseline.json、full75-input-baseline.json仅指对应完整基准，基准与候选编号不同。两个候选各一次普通权限生产Verify均exit0/status=verified、executed=false，当前输入逐项匹配。新增两项输入为Invoke/Start-GcuFullCpuMeasurement.ps1。编号和原字节SHA见docs/gcu-full-cpu-60-75-packages-2026-12-11.md，证据在.tools/gcu-full-cpu-packages-20261211/。

候选未启动、没有CaptureId或现场输出。旧三指针、旧包/结果/回执及pf生产1390文件保持；不把Prepare/Verify当作历史放行或恢复证明。基准不执行，下一步建议仅为已固定两个候选整理具名现场检查与用户前台交接，先60验收和完整退出、连续冷却至少10分钟后再考虑75；现场另行处理，不自动续档或GPU。

工程仍为WinUI3/C#性能测算模块，src产品、tests离线回归、docs设计范围、outputs历史、.tools控制采集与证据；.build/fcp构建、.build/pf生产部署不变。当前implemented_offline=T1–T8、deployed=true（仅文件）、prepared=true（四包/两指针已核）、field_completed=false。hardwareEnergyTimeSemanticsProven=false，同窗功耗未知，formalEligible=false。本阶段仅Prepare/只文件Verify和资料/新指针写入，无产品源码更改、构建/测试、History/Record、UAC/GUI/App/设备/服务/真实负载、联网或commit/push。以下完整保留此前阶段正文，旧时点以对应报告理解。

## 当前状态：完整 CPU 60/75 三组已仅文件部署，基准与现场待完成（2026-12-11）

已按T8清单从.build/fcp/bin部署到.build/pf/bin：CPU6/Host410/App746共1162项核验一致，实际更新4/8/10共22项。旧pf完整1390文件、487779855字节已备份至.tools/gcu-full-cpu-deployment-20261211/before-production并逐项核摘要；22项回退清单已保存。生产文件集合不变，无新增/删除，其余1368项摘要未变；App22项必需资源和三组对应DLL一致，31份脚本及11份固定资源保持。独立旧GPU/Core组保留，不称整个pf所有独立组均已升级。

旧三基准指针及包SHA不变，每个旧包至少12项本次更新的运行输入失配，旧包不能复用；64项受保护旧包/结果/回执保持。两个新完整基准指针尚不存在。当前验收见.tools/gcu-full-cpu-deployment-20261211/result-report.md、verification.json、artifact-index.json及deployment-audit.json；T8原索引/验证保留部署前时点，计划内变化由当前验证逐项列出。

工程仍为WinUI3/C#性能测算模块：src产品与合同、tests离线回归、docs设计计划、outputs历史、.tools控制采集与证据。当前implemented_offline=T1–T8、deployed=true（仅文件）、prepared=false、field_completed=false。hardwareEnergyTimeSemanticsProven=false，同窗功耗未知，formalEligible=false。本阶段未改产品/测试源码、未重跑构建测试，未Prepare/Verify或创建候选、History/Record、启动App/GUI/UAC/设备服务/真实负载、联网或commit/push。下一步建议具名离线准备完整60/75各基准与候选共四包，建立两个完整指针并只文件Verify，现场后续单独处理。以下保留此前正文原字节。

## 当前状态：完整 CPU 60/75 的 T1–T8 已离线完成及交接，尚未部署（2026-12-11）

T8复用既有fixture串接两档七套采集、历史/恢复、原始能量未知降级和配对报告；身份单字段篡改拒绝、取消后采样/worker/负载与模拟句柄收尾。C#是组成fixture（fixtureComposition=true、singleLiveNativeSession=false），前台/服务边界另由PS shim覆盖，不是一个原生端到端会话。

本阶段C#白名单首轮154/158，四项旧回执测试在原3秒/10秒时限超时；代码及时限未变，仅复跑四项且4/4通过，根因未定，保留两轮日志。PS九套94/94、九份受影响脚本AST零错误；Tests/Cpu/Host/App四目标隔离Release的restore/build全exit0，build零警告零错误。最终限定静态审阅Critical/Important/Minor均0，未决0。当前证据见.tools/gcu-full-cpu-implementation-20261211/T8-result-report.md、T8-issues.md、T8-verification.json和artifact-index.json。

交接清单T8-deployment-file-list.json列出三组1162个构建文件、31份工作区脚本和11个固定资源引用；T8-deployment-handoff.md区分下一阶段仅文件部署、新完整60/75独立基准/候选及另行具名现场。生产仍指旧pf部署，两个完整基准指针不存在。hardwareEnergyTimeSemanticsProven=false，同窗功耗未知，formalEligible=false。

当前工程为WinUI3/C#性能测算模块；src为产品与合同、tests为离线回归、docs为设计计划、outputs为历史、.tools为控制采集与证据。构建.build/fcp，环境/缓存.build/fcpe。保留codex/full-cpu-60-75-offline和已有未提交依赖；未部署、正式Prepare/刷新指针/创建新候选、生产History/Record、设备/服务/UAC/GUI/真实负载、联网或commit/push。implemented_offline=T1–T8，deployed=false、prepared=false、field_completed=false。以下原字节保留此前正文，历史状态以本段和对应证据为准。

## 当前状态：完整 CPU 60/75 的 T1–T7 已离线实现，T8 待实施（2026-12-11）

T7 已接通只文件配对报告：成绩完整、恢复安全、配对条件匹配、计分能量可用分别输出；只统计三套 scoring，不混预热。按已核输入指纹、首原 DTS 和完整包装时间链核对配对，起温均≤70°C且差≤3°C，60 W 包装退出至 75 W intent 至少600秒，保留子秒。条件声明缺失不当作通过，也不把声明当硬件证明；能量按覆盖区间总J/总设备秒汇总，未知不填零。生产时间语义仍未证明，hardwareEnergyTimeSemanticsProven=false，同窗功耗未知，formalEligible=false。

本阶段最终19/19 C#精确离线用例通过（5项T7、14项相邻），Tests/Cpu/Host/App四目标隔离Release零警告零错误；一名限定只读审阅者Critical/Important均0、未决0。T5–T6的63/63、T1–T4的PS94/94和9份AST为此前历史结果，本阶段未重跑。当前报告及保护结论见.tools/gcu-full-cpu-implementation-20261211/T7-result-report.md、T7-independent-review.md、T7-verification.json和artifact-index.json。

工程仍为WinUI3/C#性能测算模块：src产品/合同、tests离线回归、docs设计与计划、outputs历史、.tools控制采集与证据。构建.build/fcp，环境/缓存.build/fcpe；保留codex/full-cpu-60-75-offline和已有未提交依赖。本阶段未部署、正式Prepare/刷新指针/创建新候选、运行生产History/Record、操作设备/服务/UAC/GUI/真实负载、联网或commit/push。下一步建议T8离线集成及部署前交接；没有新增现场许可。以下完整保留此前正文原字节，历史状态以本段及对应证据为准。

## 当前状态：完整 CPU 60/75 的 T1–T6 已离线实现，T7–T8 待实施（2026-12-11）

新增 T5–T6：仅新 GcuFull 在每套保存一次串行周期原能量，套/render 端点共享读门，结束排空后再关闭；周期读失败只影响能量流，原端点/温控/ACK/worker/清理失败仍按原门禁处理。ReadFull 独立校验并重算 ScoreEnergy；可选新字段损坏保留独立成绩，旧记录 null 不新增字段。生产固定空映射/空语义 ID，unknown_semantics、接受区间为 0、计分窗均功/J/设备覆盖未知，hardwareEnergyTimeSemanticsProven=false、formalEligible=false。

最终 63/63 C# 精确回归通过，Tests/Cpu/Host/App 四目标隔离 Release 的 restore/build 全 exit0、零警告零错误。唯一只读审阅发现两项报告缺陷：清理检查重读损坏可选能量、重建 context 丢失完整身份；均已由主线程修复并回归，未冒称代理二次复核。T1–T4 的 94 项 PS/9 份 AST 历史结果沿用，本阶段未重跑。资料见 .tools/gcu-full-cpu-implementation-20261211/T56-result-report.md、T56-independent-review.md、T56-energy-time-semantics.md、T56-verification.json。

当前仍是 WinUI3/C# 性能测算模块：src 产品/合同、tests 离线回归、docs 设计计划、outputs 历史、.tools 控制采集和证据。构建 .build/fcp，环境/缓存 .build/fcpe。保留 codex/full-cpu-60-75-offline 和原有未提交依赖；本阶段未部署、正式 Prepare/刷新指针/建候选、运行生产 History/Record、服务设备/UAC/GUI/真实负载、联网或 commit/push。T7 配对报告和 T8 集成待实施，没有新增现场许可。以下旧正文完整保留，历史状态以本段及验证记录为准。

## 当前状态：完整CPU60/75的T1–T4已实现，离线检查通过，独立审阅中（2026-12-11）

本轮仅实施已授权的T1–T4：新完整60/75包schema4双kind及独立完整基准边界；请求/worker/summary3；复用4预热+3计分、每套三个场景的新GcuFull采集；独立历史读取与恢复来源；普通权限Verify后单次隐藏UAC的CPU单档前台。取消保留在本档launch目录，started.once之后转交一次并等待清理/条件恢复和完整退出。未知/拒绝不重试，不续第二档或GPU。旧75/Monster与App CPU→GPU保留原义，恢复安全不抹原failed或不完整成绩。

Tests/Cpu/Host/App四项目独立离线Release均0警告0错误；最终34/34 C#精确过滤用例、九套94/94 PS模拟/相邻回归、九份AST通过。只有任务fixture校验及模拟提权/负载边界，未运行实机。隔离构建.build/fcp，环境/缓存.build/fcpe；资料.tools/gcu-full-cpu-implementation-20261211/result-report.md、progress.md。最终保护与审阅结论待本轮verification.json及independent-review.md收口，当前不作完整计划完成声明。

分支codex/full-cpu-60-75-offline，HEAD仍1538e59aadffab3aa0679fa2939d090f41a6b536，前阶段未提交依赖完整保留。本轮未部署、正式Prepare/刷新指针/创建候选、真实业务History/Record、服务设备/GUI/UAC/Blender负载或commit/push。T5–T8尚未实施，同窗功耗与有效频率没有新增生产证明，formalEligible=false，没有新现场许可。

工程仍为WinUI3/C#性能测算模块：src产品/合同、tests离线回归、docs设计与计划、outputs历史、.tools控制采集及证据。下一步建议先离线实现T5–T6串行原始能量和独立功率证据，再接配对报告与集成。以下完整保留此前正文原字节。

## 当前状态：完整CPU60/75离线实施计划已形成，待实施（2026-12-11）

已按用户同意的下一步将审阅设计转成docs/superpowers/plans/2026-12-11-gcu-cpu-60-75-full-pair.md：8项任务、31个未执行步骤，固定完整包schema4双kind、CPU请求/worker/总结3，独立完整基准、新CPU单档前台、历史与恢复来源、串行原能量、独立功率、分层配对报告及离线集成。旧75/Monster/schema1–3及App CPU→GPU保留原义，新入口不续GPU或第二档。

18个拟新增精确用例、4套拟新增PS模拟测试、8个现有精确回归名已列；本轮没有实现或运行。生产EMI时间映射在本计划中固定null，设备更新/缓存/时间语义仍未证明，同窗功耗未知；成绩单独验收。原始能量串行排空、旧S1和ScoreEnergy=null省略规则已写明；不新增任意容量阈值。唯一限定代理最终审阅无重要未决。

资料为.tools/gcu-cpu-pair-implementation-plan-20261211/；本轮只写计划/资料及三份状态段，无产品源码、测试实现、构建、业务CLI、正式Prepare/基准指针/新候选、设备服务/GUI/UAC/负载、联网或commit/push。旧短诊断两个候选已消费、本组结束，没有新现场许可。建议下一步主线程按序实施T1–T4纯离线路径，再接能量和报告；部署与现场另按具名范围处理。

工程仍是WinUI3/C#性能测算模块：src产品/合同、tests离线回归、docs设计与计划、outputs历史、.tools控制/采集与证据。最终保护及索引见本轮verification.json和artifact-index.json。以下完整保留此前正文原字节。
## 当前状态：完整CPU60/75配对最小方案已形成，尚未实现（2026-12-11）

已完成用户同意的纯离线入口/证据核对与最小方案。主方案为docs/superpowers/specs/2026-12-11-gcu-cpu-60-75-full-pair-design.md；资料在.tools/gcu-cpu-pair-plan-20261211。当前完整包/worker/采集/历史与恢复来源固定75 W，60 W仅Monster短诊断，必须贯穿新完整类型，不能手改旧包。底层60/75控制与条件恢复可复用；新前台拟仅运行单档CPU，不自动续第二档或GPU。

完整75源码可复用4预热+3计分、每套3场景及实际Cycles计分时界；每档21次full、只汇总3套计分。当前完整模式只有套级和渲染管道外围EMI起止，无周期原能量或真实计分端点能量，250ms循环仅Monster。最小方案建议补完整模式串行原始采样和独立功率读取；现有功率属性依赖有效MHz，不能借伪造S1显示功率。完整原计数器两端扫描不生成生产S1语义证据，MHz仍null；占用和限制原因不作为成绩硬门槛。

EMI更新/缓存/设备时间与主机计分窗映射需独立核证，调用落窗或时长接近不够；未证只留原件、实际同窗功耗未知，完整成绩单独验收。未来建议先60 W完整验收/恢复/退出再连续冷却≥10分钟进入75 W；首原DTS均≤70°C且差≤3°C为配对原件标准，不是新自动温控线。沿用既有80/95/90持续10秒等保护，失败取消结束、不补跑；旧两候选已消费、本组结束，新现场须新编号与具体范围。formalEligible=false。

本轮仅方案/资料与三份状态段，主线程14个控制源码锚点、证据侧6项矩阵/24组来源、9组文档覆盖及EMI语义检查，唯一子代理复核重要问题已解决。没有产品/控制行为改动、业务CLI/Prepare/Verify/History/Record/Start/RunPrepared、构建测试、当前设备/服务读写/GUI/UAC/负载、联网或commit/push。工程仍为WinUI3/C#性能测算模块，src产品/契约、tests回归、docs方案、outputs历史、.tools控制采集/证据。最终保护/索引以本轮verification.json及artifact-index.json为准。以下完整保留此前正文原字节。
## 当前状态：两档均功接近的离线分析已完成，限制根因仍未唯一确定（2026-12-11）

已对结束的60 W Run3458a09e-167c-4135-8a56-6e9a9a11b4b2与75 W Run15df64ca-ef73-42fe-b4c4-7e3cfd96ff3d作纯离线分析。约56.61/56.49 W是BEGIN后混合准备/爬升的短窗均功，不是持续稳态；0–2秒约50.26/50.30 W，2–5秒约60.57/60.35 W，后段均约61 W。两档均进入CPU full渲染；BEGIN比实际计分早约0.76秒，计分开始后约4.24秒即发停止请求，没有完整场景成绩/外层预热计分套。共同目标裁窗改变细小差值，不能据约0.13 W排序性能。

两包请求及阶段服务/档案/EC记录明确区分60与75 W；EC设置值不等于同计分窗有效硅片限制。已有12处理器起始APERF/MPERF而无结束，有效频率仍null；缺实际CPU占用和已解释的限制活动原因，不能确定负载需求、功率/电流/温度约束中哪个导致后段接近。AMD55/55档案字段、83°C峰温与95°C软件停止线都不能单独锁定或排除硬件原因。没有完整性能/效率或推荐结论。

资料在.tools/gcu-direct75-power-analysis-20261211/result-report.md、evidence-matrix.json、window-sensitivity.json、workload-evidence.json、control-evidence.json及next-observations.md。本轮18组窗口数学、原件身份/时界与摘要离线复核；既有两档10/10、33项配对验收索引和原件保持。两候选已各消费一次，本组结束，不补跑。下一步只建议离线形成完整CPU配对测量最小方案，先明确完整成绩/同窗功耗、占用、有效频率和限制原因的现成能力与缺项，再另定新的现场。

本轮没有产品/控制行为改动，formalEligible仍false；无业务CLI/Prepare/Verify/History/Record/Start/RunPrepared、构建测试、设备服务/GUI/UAC/新负载、联网、commit/push。工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制和证据。以下完整保留此前正文原字节。

## 当前状态：75 W已退出并完成两档短诊断文件复核（2026-12-11）

60 W候选3458a09e-167c-4135-8a56-6e9a9a11b4b2与75 W候选15df64ca-ef73-42fe-b4c4-7e3cfd96ff3d均已由用户前台各运行一次，原件均保留failed/exit1、begin_budget；75 W正式文件CLI身份/诊断验证/可用均true、errors=[]，全局历史allowed=true/reasons=[]。75 W既定条件10/10，60 W既有10/10及交接索引保持；40项诊断原件摘要通过。服务/档案观察80→60→80及80→75→80，非PL1字段、MainOption与两档基线匹配；这不扩大为独立硬件恢复证明，hardwareVerified/recoveryConfirmed仍false，fullServiceMemoryRecovery仍unconfirmed。

两档首条原DTS为51/52°C，差1°C；满足本轮短诊断配对条件。两档输入/runtime一致，scope只kind/applyPl1不同，启动间隔1114.1903018秒；连续空闲/满风扇等条件来源于用户确认。两候选单次机会均已消费，本组结束、不补跑、不换号续跑；formalEligible=false，没有完整CPU/GPU测量或推荐结论。

最新资料为.tools/gcu-direct75-pair-review-20261211/result-report.md、acceptance.json、pair-comparison.json和verification.json；以前“尚未启动/待冷却”的段落是历史时点。工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制与证据。本阶段仅原件分析、两个文件CLI、只读进程及工程内文档，无Prepare/Record/服务设备控制/GUI/UAC/新负载/构建测试/commit/push。以下完整保留此前说明原字节。

## 当前状态：75 W冷却条件已确认，一次前台入口待用户启动（2026-12-11）

用户对上一条具体条件确认回复“好的”，本轮据此记录60 W完整退出后连续空闲至少10分钟、同一满风扇/支架/交流电/后台条件保持；来源为用户确认，未冒充硬件起温读回。原两候选各一次的许可继续有效。60 W既有10/10验收保留；75 W候选15df64ca-ef73-42fe-b4c4-7e3cfd96ff3d、包SHA为320B8932928B22AF74A30A0D50B9DD51F6DEE8F0AA5C97ED6FA978ABF2CF9281，当前6,526项输入普通权限Verify为exit0/verified，全局文件History为exit0/allowed=true/reasons=[]。文件CLI自然退出后的官方主程序/关联测量包装均0；75 W无启动痕迹。

75 W前台一次命令已按实际包摘要生成，待用户在普通权限PowerShell启动并处理本档UAC，助手没有Start、RunPrepared、设备或负载动作。两档最终首条原DTS须均≤70°C且差≤3°C，本次75 W为48–54°C；温度尚未独立测量，程序无自动等温门控。失败或取消结束本组，不重跑、不换号。

最新交接资料在`.tools/gcu-direct75-60-review-20261211/`的75w-conditions-confirmed.json、handoff-75w.json、start-75w-command.txt及handoff-75w-report.md；先前等待条件文件是此前时点快照。工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制及证据。本阶段仅文件Verify/History、只读进程和工程内交接资料；无Prepare/Record/GUI/UAC/设备服务控制/负载/构建测试/commit/push。以下完整保留此前说明原字节。

## 当前状态：新配对60 W文件验收通过，75 W待冷却条件确认（2026-12-11）

用户已前台完成60 W候选3458a09e-167c-4135-8a56-6e9a9a11b4b2，Capture为2bae2b9a-ffed-4412-a9da-3b539e7426f5。原件仍为failed/exit1、begin_budget；本轮正式文件验证identityMatched/diagnosticValidated/diagnosticUsable均true、errors=[]，全局历史allowed=true/reasons=[]。20项诊断原件摘要匹配，既有10项继续条件通过。服务/文件原件观察80→60→80、PL2/PL4为80/165，非PL1字段及MainOption匹配；hardwareVerified/recoveryConfirmed仍false，fullServiceMemoryRecovery仍unconfirmed，不扩充为独立硬件恢复证明。

完整包装退出为2026-12-11T05:03:17.3165219+08:00，连续冷却至少10分钟的最早边界为2026-12-11T05:13:17.3165219+08:00（北京时间）。首条有效DTS为51°C，75 W首温按两档≤70°C且差≤3°C验收，应为48–54°C；无自动等温门控。已获准75 W候选15df64ca-ef73-42fe-b4c4-7e3cfd96ff3d仍未运行；须在连续空闲及同一满风扇/支架/交流电/后台条件满足后，由用户前台启动。时间经过不替代实际空闲；失败或取消结束本组，无补跑或换号。

本轮结果为`.tools/gcu-direct75-60-review-20261211/result-report.md`及`acceptance.json`，现场授权保持在`.tools/gcu-direct75-pair-field-20261211/authorization.json`。只有纯文件CLI、只读进程检查和工程内资料更新；无Prepare/Record/设备服务控制/GUI/UAC/负载/构建测试/commit/push。工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制和证据。以下完整保留此前时点说明原字节。

## 当前状态：新配对现场范围获准，60 W待用户前台启动（2026-12-11）

用户已明确回复“允许”，确认上一条具名60/75 W候选各最多一次、最多两次用户前台UAC及官方服务自身C盘整档/日志副作用范围，并确认当前游戏/Profile-1、官方主程序退出、满风扇/支架/交流供电/后台条件和首档连续空闲至少10分钟。上述现场条件来源是用户确认，未冒充独立硬件读回；RPM、室温和首条DTS仍未测。

两个候选仍为60 W的3458a09e-167c-4135-8a56-6e9a9a11b4b2、75 W的15df64ca-ef73-42fe-b4c4-7e3cfd96ff3d；新核对五包原字节摘要及无启动痕迹通过，当前官方主程序/关联测量进程均0。60 W命令已从实际包摘要生成并通过AST解析，待用户在前台普通权限PowerShell启动；助手没有Start、RunPrepared、UAC或负载动作。75 W尚未交付，须等首档全部验收、完整恢复且包装退出后连续冷却至少10分钟；任何失败或取消结束本组，不补跑。

本轮最新依据为`.tools/gcu-direct75-pair-field-20261211/authorization.json`、`conditions-confirmed.json`、`handoff.json`及`start-60w-command.txt`。早先pending文件是软件预检当时快照，保留不改。工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制和证据。未改产品、构建、包或指针，无Prepare/Record/设备服务控制/GUI/commit/push；以下完整保留此前时点说明原字节。

## 当前状态：新配对候选软件预检通过，待现场条件确认（2026-12-11）

已按用户同意推进的下一步，重新核对新60 W候选3458a09e与新75 W候选15df64ca：五包/三指针对应保持，两次普通权限Verify均exit0/verified；一次生产CPU DLL纯文件History为allowed=true/reasons=[]。当前只读进程检查官方主程序0、关联测量/包装0；两个新候选尚未启动。

本阶段只做软件文件/进程核验和工程内资料更新。当前游戏/Profile-1、满风扇/支架/交流供电/后台条件、首档连续空闲至少10分钟，以及本轮最多两次用户前台UAC和官方服务自身C盘副作用范围，仍待当时具名确认；不把同意推进记成这些实际条件已满足。75 W须等首档全部验收、完整恢复退出后连续冷却至少10分钟；失败或取消即结束，不补跑。没有Prepare、刷新指针、Record、Start/RunPrepared、设备/服务/GUI/UAC/负载、构建测试或commit/push。

本轮资料为`.tools/gcu-direct75-pair-field-20261211/`的result-report.md、preflight-result.json及conditions-pending.json。工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制和证据。以下完整保留此前说明原字节。

## 当前状态：direct75 新版三基准与新配对候选已离线准备（2026-12-11）

沿用已部署的 `.build/pf/bin`，三个新基准和60/75 W两个新候选各 Prepare 一次，6,526项输入路径/顺序/SHA/runtime比对一致；三指针已刷新，App基准核验与两候选初次普通权限Verify通过。两档Monster scope仅kind/applyPl1不同，三个基准永不执行，新候选尚未运行、没有现场许可。

本轮不改产品或构建，不重跑已完成的113项精确回归，不重新Record；四份回执与164绑定角色、旧包及现场原件保留。最终Verify、文件历史与保护以 `.tools/gcu-pf-paired-packages-20261211/result-report.md` / `verification.json` 为准；新编号与未来范围在 `docs/gcu-monster-60-75-preflight-packages-2026-12-11.md`。无设备、服务、GUI、UAC或负载操作，无联网、commit或push。

工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制和证据。以下完整保留此前各阶段说明原字节。

## 当前状态：75 W启动前失败已正式处置，生产历史放行（2026-12-11）

已将验证过的direct75分支同步至生产`.build/pf/bin`：沿用已验证Tests/CPU，补齐GPU/Windows Host/App离线Release；CPU/Core摘要不变，六处Core一致。旧生产1,390文件完整备份在`.tools/gcu-pf-direct75-deployment-20261211/before-production`，1,178份运行文件与验证构建一致，仅32份DLL/PDB更新，固定目录未搬移。

生产Check、唯一一次正式Record及原始History均exit0；db7f654a-9016-40ca-9390-73fd29c69e1b回执绑定原31项证据。History为allowed=true/reasons=[]，生产Test-GcuCpuHistory亦正常返回并解析allowed=true。原launch_failed/official_ui_open事实保留；处置只认定未进入控制流程，不代表当前硬件状态或恢复成功。本组60 W短诊断证据保持，75 W仍无测量数据、无两档对照。

三份输入基准指针和旧候选不刷新；生产DLL已变化，旧输入基准不再匹配新版，历史放行不能使已消费的单次候选复用。本轮没有Prepare/新候选/重跑、App/GUI/UAC/服务设备/负载或commit/push。原113项精确回归沿用已验证记录，本轮未重复运行。

工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制及证据。本轮部署、原始CLI、保护与结果入口：`.tools/gcu-pf-direct75-deployment-20261211/README.md`、`result-report.md`、`verification.json`。以下完整保留此前各阶段历史字节。

## 当前状态：75 W直接启动前失败分支已离线实现，真实Check通过（2026-12-11）

已按批准设计实现pf固定源码的31项直接75 W证据布局：8份启动原件＋对应基准包＋22份源码；catalog保持唯一，旧pf60/g60/S4约束保留。新增意图ID/SHA、exit1和时间链检查；历史读回按原生exit.atUtc校验时点，仍逐次检查同Run控制/恢复/采集反证。

隔离Tests/CpuCalibration Release无警告错误；既有102项＋新增11项精确文件回归113/113。真实db7f候选只文件Check一次exit0，eligible=true、pre_control_launch_failure、pf-monster-pre-control-v1、31角色。一次全局History仍exit1/allowed=false，唯一db7f缺runPath；真实Record未执行，生产.build/pf及基准指针未部署刷新，本组无新增候选/现场。未提交推送。

完整过程与原始输出：`.tools/gcu-pf-direct75-implementation-20261211/README.md`、`result-report.md`、`verification.json`。本组60 W仍为既有短诊断通过，75 W启动前拒绝；没有配对成绩或新硬件恢复结论。正式Record留待本轮结果审阅后。

## 当前状态：75 W直接调用处置评估完成，保留历史门禁（2026-12-11）

已完成db7f654a-9016-40ca-9390-73fd29c69e1b的纯离线证据/规则评估，未实施新规则或正式Record。22份控制源码与唯一pf登记完全一致；24份PS统计另含2份工具脚本。建议复用该源版本，为75 W/direct/official_ui_open增加31项核心布局（8启动原件+基准+22源码），13项背景材料仅供评审；旧pf46模板/审计、g60/S4保持。新分支须核原生意图ID/SHA及时间链，同Run反证在首次检查和读取回执时均执行，回执时间下界用原生管理员子进程exit.atUtc，不补造旧runner/stage记录。

评估当前限定扫描2,843份路径/1,893份文本候选未发现本RunId反证；不是事前全目录快照。262份既有保护输入及三份旧回执133项引用已核；完整结果和后续最小设计见 `.tools/gcu-pf-direct75-assessment-20261211/result-report.md`、`implementation-scope.md`。最新已保存history仍是收尾的allowed=false，本轮未重跑CLI；75 W没有测量数据，本组结束且两候选单次机会已消费，不从本设计推导新现场许可。

本轮只在工程新增评估/源码副本并更新三份状态说明，不改产品/catalog/测试源码、不Record/Prepare/部署或刷新指针，无构建测试、进程/设备/服务/GUI/UAC/负载、commit/push。工程仍为WinUI3/C#性能测算模块，src为产品、tests为回归、docs为范围、outputs为历史、.tools为控制采集/评估。以下完整保留此前说明原字节。
## 当前状态：pf 本组结束，60 W 通过、75 W 启动前被拦截（2026-12-11）

用户前台执行75 W候选 `db7f654a-9016-40ca-9390-73fd29c69e1b` 后，02:36:38.794（北京时间）包装记录exit1，`launch_failed/runPath=null`；六字段错误为ConnectionIdentity.ps1:46、`preflightCode=official_ui_open`。普通Verify已通过6,526项输入，包/75 W基准摘要相符。`launch.once`已存在，本组尝试结束，不重跑/补跑或自动新建包。源码与包绑定匹配；异常在创建results、测量MQTT连接、PL1请求和CPU worker前，没有75 W采集或功耗/温度数据，不构成60/75 W配对。

事后只文件全局history exit1、`allowed=false`，唯一原因为本run缺runPath；保留失败原件和历史门禁，未写新的正式处置回执。事后进程检查没有GamingCenter3_Cross.exe或关联测量/包装进程，GCUBridge/GCUService仍在；这不能反证事发时的official_ui_open，也不证明当前硬件状态。60 W既有10项短诊断验收与44°C首温/69°C峰温/43.88 W窗口均功证据保留。现有pf规则只覆盖此前固定60 W模板，本次75 W直接调用不在其范围，先做纯离线处置适配评估。

工程仍为WinUI3/C#性能测算模块：src产品、tests回归、docs范围、outputs历史、.tools控制/采集。本次仅工程内收尾资料/三份说明更新、一次文件history及文件/进程只读核对；没有新增负载/UAC、服务设备/GUI操作、Prepare、产品改动、测试构建、commit或push。证据见 `.tools/gcu-pf-pair-closeout-20261211/result-report.md`；以下完整保留此前说明原字节。
## 当前状态：pf 60 W 短诊断收尾通过，75 W 未运行（2026-12-11）

60 W 候选 `1009b751-4e6f-4483-b08e-45dfd5518b09` 已由用户前台执行一次，2026-12-11 01:34:57.705（北京时间）完整退出。原始 `failed/exit 1` 与 `begin_budget` 是本次短诊断按 BEGIN+5 秒停止的保存状态；本轮正式只文件清单验证 exit0，`identityMatched/diagnosticValidated/diagnosticUsable=true`、`errors=[]`，全局历史 exit0、`allowed=true/reasons=[]`。20 份诊断原件摘要匹配，现有 10 项继续条件全部通过。

本次记录显示游戏/Profile-1、80→60→80 W，非PL1字段保持，Baseline/Restored 整档原字节一致；连接关闭、证据保存和资源清理确认，当前关联负载/包装进程为0。首条 DTS 为44°C、全套峰温69°C，BEGIN后0–5秒100个样本均温65.12°C；18个完整、时间对齐的有效能量区间合并均功43.88 W（覆盖约0.160–4.849秒），全套58个有效区间合并29.53 W。合并值以总能量/总设备时间计算，取代此前43.92 W简单区间平均。正式资格、hardwareVerified/recoveryConfirmed 等原标志仍为false，fullServiceMemoryRecovery仍unconfirmed，不据此声称当前硬件或完整服务内存已独立核验。

75 W 候选 `db7f654a-9016-40ca-9390-73fd29c69e1b` 未运行、无launch.once；可按后续已确认的两档具名范围及继续条件推进，准备阶段附件的“未获许可”不覆盖之后的授权。本轮没有启动它。最低冷却边界是01:44:57.705，但时间经过不能替代连续空闲及条件确认；两档最终首条DTS须均≤70°C且差≤3°C，本次44°C对应第二档41–47°C。RPM/室温未测，满风扇/支架/交流电/后台条件和至少10分钟连续空闲须在第二档前保持并确认。

工程仍为WinUI3/C#性能测算模块：`src/`产品、`tests/`回归、`docs/`范围、`outputs/`历史、`.tools/`控制及采集。本轮仅纯文件CLI、文件/进程只读核验和本工程报告/状态说明写入；未新增负载、UAC、设备/服务操作、Prepare、构建测试、联网、commit或push。报告及原始CLI输出见 `.tools/gcu-pf-field-review-20261211/result-report.md`；以下保留此前说明原字节。

## 当前状态：pf 修正版部署与新配对候选已最终核验（2026-12-11）

`.build/pf` 已部署 pf 审计信任边界修正，旧版完整保存在 `.build/pf-before-pf-audit-20261210`。五目标 10 条 Restore/Release、103 个精确 C# 用例和九套 90 项 PowerShell 回归通过；91 份 PowerShell 脚本 AST 无错误。App 部署 746 文件/22 必需项及 DLL 摘要核对通过。生产历史函数与只文件 CLI 均 `allowed=true/reasons=[]`。

三个基准指针已刷新，五包各 Prepare 一次，6,526 项输入/runtime/scope匹配；60/75 W 候选两轮普通权限 Verify 通过但未执行。最终保护、三回执和绑定原件均通过。完整证据见 `../gcu-pf-production-deployment-20261210/result-report.md`，新编号与范围见 `../../docs/gcu-monster-60-75-preflight-packages-2026-12-10.md`。新候选无现场许可；未操作硬件、官方服务、GUI、UAC或负载，也未联网、commit或push。以下保留此前阶段说明。

## 当前进展：pf 修正版与五个配对包已准备（2026-12-10）

生产 `.build/pf` 已从通过五目标离线Release及当前103条C#、九套90项PS验证的 `.build/lpf` 更新；旧构建完整保存在 `.build/pf-before-pf-audit-20261210`。新版生产历史函数与底层文件CLI均返回`allowed=true/reasons=[]`。三基准指针已刷新，App与75/60 W基准以及新60/75 W候选各Prepare一次；两候选文档前后普通权限Verify均通过，仍未执行。旧文件保护基线已创建，最终审计待完成。硬件/服务/GUI/UAC均未操作。编号见 `../../docs/gcu-monster-60-75-preflight-packages-2026-12-10.md`，构建、包和保护证据见 `../gcu-pf-production-deployment-20261210/`。

## 当前进展：pf 审计信任边界收窄并复核完成（2026-12-10）

正式ceda处置回执写入后仍逐项重验46角色原件、固定审计脚本摘要和本run控制/恢复/采集反证；运行目录精确集合只在处置前Check/Record验证，不会因后续合法新增包而撤销历史放行。103个精确C#用例及Tests/CPU离线Release通过，真实Check eligible=true、全局History allowed=true/reasons=[]。生产仍使用.build/pf，未部署现场、刷新指针、Prepare或执行候选。详见`../gcu-launch-preflight-pf-20261210/result-report.md`。

## 当前状态：ceda 启动前失败处置已记录，全局历史放行（2026-12-10）

基于 `.build/lpf` 完成一次只文件 Check、正式 Record 和只读全局 History：Check/Record 均exit0、eligible=true；History exit0、allowed=true、reasons=[]。新回执位于`launch-failure-reviews/ceda00f0ccf64fd390e8875080c21998/review.json`，绑定`pf-monster-pre-control-v1`的46个角色；evidenceDigest为`4E1CF98F0281FCF5EE3996B1DCE637C79D4839ADA9135B06DEA67ECEF86DDA34`，回执SHA256为`5F148FABEACC852CC9E9644FDDF752ABCBDE2371D93EB53515161AF82E3AD5A2`。两份旧回执摘要保持匹配。

原`launch_failed/runPath=null`及失败原件保持；该处置仅核对启动前失败证据，不表示当前硬件状态或恢复成功。60 W本组失败已消费，75 W未运行。生产仍使用`.build/pf`，pf规则尚未统一部署；未刷新指针、Prepare新包或执行现场操作。完整交付及CLI原始日志见`../gcu-launch-preflight-pf-20261210/`。

以下保留处置前阶段说明原字节。

## 历史状态：pf 60 W 启动前失败规则已离线补强，ceda只读分类通过（2026-12-10）

新增pf-monster-pre-control-v1，仅支持固定22份pf源码、既有60 W前台模板和六字段official_ui_open；按真实授权、bytes清单、11份原件/7份新增及stage.closedAtUtc校验，复用包/基准/files/scope/runtime关联。旧g60/S4规则保持。回执读取新增pf时间分支，每次重验原件并拒绝当前同run控制/恢复/采集反证；不补造缺失的历史恢复目录快照。

Tests/CPU新建.build/lpf离线Release均0警告0错误，环境与缓存为.build/lpfe。100个精确C#用例最终通过（含17个pf入口），真实工作区预期同步为ceda未处置阻止。一次独立审阅的收尾historyAllowed遗漏已由负例复现，并以一条判断修复、定向及完整回归验证；首次夹具构造错误保留且不计产品RED。

真实ceda00f0只读check exit0/eligible=true，绑定46角色；未Record的全局history仍exit1/allowed=false，唯一原因为ceda缺runPath。276,942份旧文件0变更/缺失/意外新增，两份旧回执及87角色保持。生产仍使用.build/pf，三基准指针和所有原包保持；新规则尚未部署现场。本组60 W失败及75 W未运行保持，不续跑。

工程为WinUI3/C#性能测算模块：src产品、tests回归、docs契约、outputs历史、.tools控制/采集。本轮资料.tools/gcu-launch-preflight-pf-20261210，见result-report.md与verification.json。仅本工程源码/测试/资料写入和离线构建、文件CLI；无正式处置、Prepare、服务设备/GUI/UAC/负载、联网或commit/push，main/HEAD保持1538e59。以下完整保留本轮改前历史正文原字节。

## 当前状态：官方主程序已正常退出，ceda 启动前失败离线评估完成（2026-12-08）

用户接受正常退出与离线评估建议后，助手恢复最小化的既有官方窗口并点击右上角X；18:59:58与19:02:51北京时间只读确认GamingCenter3_Cross.exe为0。没有强杀、重开官方程序或操作模式/功耗/风扇/UAC/服务，不把界面显示和进程退出当作当前硬件恢复证明。

ceda00f0的22份包绑定源码已归档，40角色文件定位完成。pf只文件check exit1/eligible=false，源码未被固化规则支持；history仍exit1/allowed=false，唯一原因为ceda缺runPath。234份本次保护输入保持，未改产品、写正式处置或解锁。后续建议仅新增pf 60 W现有模板/六字段official_ui_open规则，按真实授权、bytes清单、11份原件及收尾时间结构验证；部分恢复目录缺开跑前快照，当前未见关联本run矛盾，不补造历史覆盖。

工程为WinUI3/C#性能测算模块：src产品、tests回归、docs契约、outputs历史、.tools控制采集。本轮资料.tools/gcu-pf-launch-assessment-20261208，见result-report.md与implementation-scope.md。本轮仅正常关闭和文件评估，无新负载、设备读取、构建测试、Prepare、Record或commit/push；main/HEAD保持1538e59。原60 W失败、75 W未执行和本组结束保持。以下保留此前全部说明原字节。

## 当前状态：pf 本组已结束，60 W 预检 official_ui_open 拒绝，75 W 未运行（2026-12-08）

用户前台60 W候选ceda00f0-ccf6-4fd3-90e8-875080c21998于18:39:15.59启动，普通Verify通过6,526输入；18:40:14.44写launch.once，18:40:15.59/15.62管理员入口与前台包装均exit1。原始结果launch_failed/runPath=null，脱敏launchError为ConnectionIdentity.ps1:46，preflightCode=official_ui_open。没有本轮results/CPU请求/CaptureId或测量数据；没有恢复记录，不证明当前硬件状态。具体判据和限度见本轮failure-cause-review.md。

按已确认的首档失败规则，本组结束；75 W候选b0485097-ae4e-44f7-85f6-3ccf3981300e未运行，不续档、不补跑。事后pf纯文件历史exit1/allowed=false，唯一原因为ceda00f0缺runPath；保留门禁与失败原件，未记录新正式失败处置。S4旧规则不自动覆盖本次pf六字段失败。

本轮26,647份既有运行文件、6,526项绑定输入、五包/三指针和两份旧处置回执保持；87角色绑定原件匹配，相关测量进程检查为0。工程为WinUI3/C#性能测算模块：src产品、tests回归、docs契约、outputs历史、.tools控制和采集。本轮授权、原件核对和收尾在.tools/gcu-preflight-field-20261208。助手本阶段仅只读文件/进程与本工程报告写入，无额外服务/设备/GUI/UAC/负载，无产品更改、构建测试、Prepare或commit/push；HEAD仍1538e59。以下完整保留收尾前历史字节，其中待启动说明是早先时点。

## 当前状态：pf 两档现场范围获准，60 W 前台入口待用户启动（2026-12-08）

用户已明确允许新60 W候选ceda00f0-ccf6-4fd3-90e8-875080c21998及75 W候选b0485097-ae4e-44f7-85f6-3ccf3981300e各一次、最多两次用户处理UAC及官方服务自身C盘整档/日志副作用；自述游戏/Profile-1、官方窗口关闭、满风扇/同一支架/交流供电、无明显高占用及首档前空闲至少10分钟全部满足。当前条件来源为用户确认，RPM/室温未测，不代表设备已独立核验。

本轮五包/三指针匹配、两个普通Verify exit0、pf文件历史allowed=true/reasons=[]，保存26,647份既有运行文件摘要。60 W前台一次入口已准备并通过AST/编号核验，尚未执行；75 W须等待首档诊断、清理、恢复、历史、起温验收通过，并从完整恢复退出起至少冷却10分钟。失败或取消即结束，不补跑。前台启动由用户完成，助手不从隔离桌面发起UAC。

工程为WinUI3/C#性能测算模块：src产品、tests回归、docs契约、outputs历史、.tools控制和采集。本轮授权、预检、前台入口及后续验收在.tools/gcu-preflight-field-20261208。产品脚本、构建、五包、三指针、两回执及旧现场保持；本阶段仅文件核验/本工程资料写入，无服务设备/负载/GUI/UAC、commit/push。以下保留本阶段改前完整历史字节。

## 当前状态：b593a7ed正式处置完成，pf新版与三基准、60/75 W新包已离线准备（2026-12-08）

slf重新check、一次record及全局history均exit0，b593a7ed正式启动前失败处置绑定40角色原件，旧47369933回执保持。原launch_failed事实不改，不证明当前硬件状态或恢复成功。

包含S1/S2/S4与preflightCode的五目标已统一离线构建至.build/pf，环境/缓存为.build/pfe；Release均0警告0错误，143个精确C#与9套PS通过。三处生产路径切换到pf；仅真实工作区历史测试改为处置后放行，并因两次30秒超时、实际CLI约35秒将该例等待改90秒。产品算法和安全规则未变。

App 746文件/22必需项及DLL摘要通过。三个新基准和两个候选各Prepare一次，6526输入/顺序/SHA/runtime一致；三指针已刷新，旧字节备份保存。两候选普通权限Verify及pf生产/原始历史检查通过。新编号与待许可前台命令见docs/gcu-monster-60-75-preflight-packages-2026-12-08.md；文档后复核和最终保护以本轮报告为准。

工程为WinUI3/C#性能测算模块：src产品、tests回归、docs契约、outputs历史、.tools控制与采集。本轮资料.tools/gcu-preflight-deployment-20261208。三个基准永不执行，两候选未执行且无现场许可；无App/GUI/UAC/服务设备/当前官方配置凭据/负载、联网或commit/push，HEAD保持1538e59。以下保留本轮改前全部历史原字节。

## 当前状态：启动预检码与 S4 启动前失败规则已完成纯离线补强（2026-12-08）

连接预检现保留白名单拒绝码；CPU 包仅在严格匹配 11 项枚举时保存脱敏 preflightCode，普通失败仍为原五字段。历史检查新增 s4-monster-pre-control-v1，固定 S4 的 22 份源码、60/75 W 前台模板和 ConnectionIdentity.ps1:37 五字段异常位置；旧 g60 规则与 47369933 回执保持兼容。

Tests/CPU 的全新 .build/slf 离线 Release 均 0 警告 0 错误，进程环境为 .build/slfe。PowerShell 8 套 80 项、C# 五类定向用例最终通过，RED 与修后定向复核均有原始日志。真实 b593a7ed 只读检查 exit0、eligible=true、classification=pre_control_launch_failure；全局历史 exit1、allowed=false，唯一原因仍为该 run 缺 runPath。未写正式处置回执、未解除门禁，不证明当前硬件状态，也不能补回历史未保存的具体预检码。

工程为 WinUI3/C# 性能测算模块：src/ 产品与历史检查、tests/ 定向回归、docs/ 契约、outputs/ 既有历史、.tools/ 控制与采集。本轮归档、备份、日志、证据定位清单与交付保护记录统一在 .tools/gcu-launch-preflight-s4-20261208/。233,463 份受保护文件零变更/缺失，旧构建、包、原件、指针、MeasurementHistory.ps1 及旧回执保持。没有联网、App/GUI/UAC、服务设备/当前官方配置凭据/真实负载、正式 Prepare/RunPrepared 或 commit/push。以下完整保留本文件此前全部原始字节。

## 当前状态：S4 满风扇 60/75 W 两档实机已结束（60 W 通过，75 W 启动前失败）（2026-12-08）

2026-12-08，用户明确授权基于 `.build/s4` 的满风扇两档实机范围（含最多两次 UAC 与官方服务自身 C 盘整档/日志副作用）并确认游戏/Profile-1、官方窗口关闭、满风扇/支架/交流电、无明显高占用及首档前空闲 ≥10 分钟。原 60 W 候选 `8be48f01-3766-475a-8125-b57cf784dad1` 在助手隐藏隔离桌面（`WinSta0\exebox-*`）下因 `PromptOnSecureDesktop=0` 导致 UAC 不可见，经用户授权终止未提权包装，零硬件触碰且历史保持 `allowed=true`。

随后离线新备并普通权限 Verify 的替代 60 W 候选 `efde0299-888e-4323-943b-45d9bd056056`（绑定 60 W 基准 `562a82d8`，6,526 输入）由用户在前台普通 PowerShell 启动并批准 UAC，`14:32:59.68` 完整退出（`exitCode=1` 预算停机正常形态）。全部 10 项继续条件通过：`stopReason=begin_budget`、`diagnosticUsable=true`、`diagnosticValidated=true`、清理确认、`recovery=observed_original`（Baseline/Restored 原字节一致，80→60→80 W）、20 份诊断原件 0 失配、历史 `allowed=true/reasons=[]`、首条有效 DTS `60 °C`（≤70°C）、全套峰温 `88 °C`、`BEGIN` 后 `0–5 s` 均温 `80.03 °C` / 峰温 `86 °C`、`BEGIN` 后 19 个完整有效 EMI 区间合并均功 `55.86 W`（全套 `36.91 W`）。

第二档 75 W 候选 `b593a7ed-a2a5-46be-a2c9-d8282ca2ceef` 由用户在前台于 `14:39:34.68` 启动（距首档退出 6 分 35.0 秒，未满 10 分钟最低冷却间隔；用户自述条件未变），自动 Verify 通过后于 `14:40:19.60` 写 `launch.once`，`14:40:20.72/20.76` 管理员与包装均 `exit 1`，返回 `launch_failed`、`runPath=null`，脱敏 `launchError` 精准定位至 `ConnectionIdentity.ps1` 第 37 行（`New-GcuConnectionContext` 连接预检拒绝，早于 `results/` 创建、MQTT 建连、PL1 写入与负载启动；具体 `$reply.code` 未保存）。无 75 W 测量数据，未形成 60/75 W 配对对照；当前纯文件历史 `exit 1 / allowed=false`（`b593a7ed` 缺 `runPath`），保留全部原件与历史门禁，不补跑、不自动恢复，结论不证明当前硬件状态。

本组验收与保护资料位于 `.tools/gcu-s4-deployment-20261208/acceptance/`（见 `result-report.md`、`closeout.json`、`protection-final.json`）。工程仍为 WinUI3/C# 性能测算模块：`src/` 产品及历史检查、`tests/` 回归、`docs/` 契约与编号、`outputs/` 历史、`.tools/` 控制与采集。三份基准包、三指针、原范围与编号附件及 26,624 项既有运行文件均保持，无产品/脚本改动，无 commit/push；以下完整保留本文件全部历史正文原字节。

## 当前状态：S4 统一部署与三基准、60/75 W 配对新包已纯离线准备（2026-12-08）

包含 S1 实测平均频率和 S2 独立恢复泛化的当前完整代码已统一部署至全新 .build/s4，独立环境及 NuGet 缓存为 .build/s4e。Tests、CPU、GPU、Host、App 五目标离线 Restore/Release 均0警告0错误；139个精确C#用例和11套164项PowerShell最终通过。启动失败矛盾测试的20组文件断言耗时约3.95秒，原3秒等待两次超时；仅该用例等待改为10秒后定向通过，产品算法、历史分类、恢复判据、包格式均未改变。

746份App部署、22必需资源、四组DLL及五处Core摘要一致。三个旧指针已按原字节备份，三个新输入基准与60/75 W两个新候选各Prepare一次，五包输入/顺序/SHA/runtime一致。三指针同步刷新；两候选普通权限Verify及生产历史检查通过，底层原始JSON为allowed=true/reasons=[]。文档后再次Verify与最终文件保护结果见本轮交付报告；原launch_failed历史和处置回执保持，不证明当前硬件状态。

本轮交付资料位于.tools/gcu-s4-deployment-20261208/，实际编号、SHA和未来普通权限命令见docs/gcu-monster-60-75-matched-fan-packages-2026-12-08.md。三个基准永不执行；两个候选尚未执行、尚未获现场许可。未启动App/GUI/UAC/官方服务/设备/驱动/负载，未调用Start或RunPrepared，无commit/push。

工程为WinUI3/C#性能测算模块：src/产品及历史检查、tests/精确回归、docs/契约与编号、outputs/历史、.tools/控制和采集。旧构建/旧包/结果/恢复记录/处置回执及2026-12-07原范围和附件保持；以下完整保留本文件全部历史正文原字节。

## 当前状态：S2 独立恢复与历史检查已完成纯离线泛化（2026-12-08）

独立恢复现接受任意符合条件的非空 RunId，覆盖75 W无负载v1、CPU v2、monster及60 W monster v3。来源必须是已写入、未尝试恢复的failed/unconfirmed，连接关闭、证据完整，Baseline80 W与Applied60/75 W三路一致，CPU清理与清单原件完整。动态核对本运行阶段及快照、原包和CaptureId目录；未写入、启动前失败、已恢复、错档、缺件及路径越界拒绝。新package/source使用schemaVersion=2并显式绑定appliedPl1；旧schema1无该字段仅兼容75 W，6eba/077和c4/737原件保持。

当前80 W全匹配时零写并记录observed_original_without_restore；当前仅与来源appliedPl1全匹配时，发包前复核后最多一次80 W并固定读回，其他状态冲突零写。旧失败不改，独立恢复不替代CPU清理或升级正式标志。71个精确C#离线用例、11套258项PowerShell通过；62份工具脚本与2份本轮验证脚本AST零错误，Tests及CpuControl.Windows独立Release均0警告0错误。真实工作区一次只读CheckAsync无阻止原因，投影allowed=true/reasons=[]；不证明当前硬件状态。

工程为WinUI3/C#性能测算模块：src/产品与历史检查，tests/回归，docs/契约，outputs/历史，.tools/控制与采集。本轮结果与构建在.build/s2-build/，隔离环境和包缓存为.build/s2-env/，见该目录result-report.md与verification.json。旧构建、历史原件和三个基准指针保持，三个说明文件的历史正文完整原字节保留。未真实Prepare/RunPrepared、App/GUI/UAC/服务/设备/负载，无commit/push。后续输入基准刷新留给S4；以下为历史阶段记录。

## 当前状态：新版历史检查器已完成离线部署核验（2026-12-07）

生产历史CLI、CPU包的App文件收集、App/助手部署检查已统一至独立gld构建。Tests/CPU/Host/App离线Release均0警告0错误；27个精确C#用例最终通过（首轮1项3秒超时，构建结束后原样单项复跑通过），19项PS回归和8份AST通过。746份App文件、22项必需资源、四组DLL及6,526项输入核对通过。实际生产Test-GcuCpuHistory正常返回，native exit0且allowed=true；这只说明文件历史可继续，不证明当前硬件状态。

旧47369933处置回执及47项绑定原件保持，原launch_failed事实不改。三个固定指针仍与各自旧包一致，但当前输入均已失配；本轮未正式Prepare或刷新指针，不能直接运行旧包。没有App/GUI/UAC/服务设备/当前配置凭据/真实负载或commit/push。

工程仍为src产品、tests回归、docs设计、outputs历史和.tools后台采集。本轮资料为.tools/gcu-history-deployment-20261207，新构建/环境为.build/gld与.build/glde。下一步先离线准备新的配对验收基准包、候选和范围，再单独确认实机；旧许可不续用。下面的前阶段说明按其时点保留，完整旧字节不删改。

[本轮部署报告](../gcu-history-deployment-20261207/result-report.md)。

## 当前状态：启动前失败处置已记录，新历史检查通过（2026-12-07）

用户已接受“生成一次处置回执并只读复核”的建议。重新check通过后，为47369933-9eb4-4dbb-8a21-0c7d1434722c保存一次pre_control_launch_failure回执，绑定47项证据；record exit0，新glh完整历史检查exit0、allowed=true、reasons=[]。原launch_failed/runPath=null及全部旧原件保持，未写恢复成功/清理成功/成绩；只说明该固定调用链未进入控制流程，不证明当前硬件状态。

生产MeasurementHistory.ps1仍绑定旧g60，未部署新历史检查器；因此不能据glh检查通过就声称旧现场入口已放行。没有新现场、Prepare、源代码/构建/固定指针改动或commit/push。本次授权仅用于文件处置和复核，不续跑旧候选。

工程仍为src产品、tests回归、docs设计、outputs历史、.tools后台/采集。新回执位于.tools/gcu-pl1-control/launch-failure-reviews/对应RunId目录；本次授权、三步输出、原件核对及保护报告在.tools/gcu-launch-disposition-20261207。下一步先离线准备新历史检查器的部署与输入绑定，再另定新的现场范围。以下保留上一阶段原字节。

## 当前状态：启动前失败分类与处置已离线实现（2026-12-07）

Core新增受支持旧monster启动失败分类、显式只文件记录及每次历史重验；固定22源/两种包装模板、47项证据绑定，原件/失败状态不改。23项精确离线测试通过，Tests/CPU新glh构建0警告0错误；一次限定审阅的问题已定向验证。

真实47369933新CLI只读检查eligible=true，说明该固定调用链未进入控制流程；本轮未写正式处置回执，全局history仍blocked。该结论不证明当前硬件状态/恢复成功，也不自动启动或续75 W。生产PS仍绑定旧g60，旧构建/包/指针保持，新功能尚未部署现场。

资料位于.tools/gcu-launch-history-20261207，包含result-report.md、verification.json、independent-review.md、review-followup.md及保护/写入清单；计划为docs/superpowers/plans/2026-12-07-gcu-launch-failure-history.md。工程仍为src产品、tests回归、docs设计、outputs历史、.tools后台/采集。没有现场/Prepare/commit/push。下一步先明确记录该失败处置，再做只文件历史重验；新现场仍另定范围。以下保留改前说明原字节。

## 当前进展：启动前失败历史处置的离线设计（2026-12-07）

本轮明确47369933失败的处置条件：拟以受支持的历史源码版本、完整启动/退出原件和目录保护证据进行只文件分类；核对通过并显式保存独立处置记录后，才可仅消除该run的阻止，原失败不改。设计尚未实施，本轮没有生成回执或解除历史门禁。

22份历史脚本、13份原件及16项支撑关联已离线核对；具体异常仍未知，结论不代表当前硬件功耗或恢复成功。工程功能/结构不变，产品代码、旧包、构建、指针和现场原件保持。没有测试/构建/业务CLI/Prepare/设备或GUI操作，也未commit/push。见[设计](../../docs/superpowers/specs/2026-12-07-gcu-launch-failure-history-design.md)与[本轮资料](../gcu-launch-history-design-20261207/README.md)。以下保留前阶段记录。

## 当前离线修正完成：CPU启动失败保留脱敏原因（2026-12-07）

已在CpuPackage执行异常处新增launchError五字段（阶段、分类、异常类型、脚本文件名、行号），不保存消息/堆栈/完整路径；成功结构、单次启动、输入校验和历史保护保持。先确认旧实现按预期失败，再通过29项定向模拟/纯文件回归及6份脚本语法检查。原47369933失败仍被历史检查阻止，现场根因未确定，75 W候选未续跑。

本轮只改一个生产PS、其测试及三份说明；没有新构建、正式Prepare、App/UAC/服务设备/负载或commit/push。旧包/原件/指针保留，但CpuPackage脚本改变后旧包与当前输入不再一致，不得复用。完整证据、限定审阅和保护结果见[本轮报告](../gcu-launch-error-20261207/result-report.md)。工程结构和其余有效规则见下文；下列前阶段内容只保留其时点事实。

## 本组60/75 W现场已停止：首档启动失败（2026-12-07）

用户已许可本组并确认条件/UAC，60 W候选47369933-9eb4-4dbb-8a21-0c7d1434722c自动Verify通过后唯一启动，18:19:13管理员及普通包装均exit1，launch_failed/runPath=null。未创建该run的CPU结果目录或CaptureId。75 W未启动，本组按失败规则结束，不续档、不补跑。

当前纯文件历史allowed=false，指明缺少runPath；相关测量进程检查0。原失败/门禁保留，不删改记录或另行恢复。基准/包/固定输入保持，无新Prepare、产品/构建测试、commit/push、GUI或额外设备操作。实际终态与来源见gcu-matched-fan-package-20261207/acceptance；后续先离线查明启动异常及错误未保存的问题。以下完整保留本组之前的离线准备说明，其“待许可”或旧成功不代表本组状态。

## 同g60满风扇60/75 W对照包已离线准备（2026-12-07）

本轮新75 W输入基准89182c93-30bf-4542-b328-0c45c3df9212、60 W候选47369933-9eb4-4dbb-8a21-0c7d1434722c、75 W候选9e5889e7-f563-4ea4-b06a-c59772968eac各Prepare一次；原cc2f 60 W基准保留。四包6,526输入/运行时一致，746部署与22必需项、四组DLL和rr四可信组件文件匹配；两候选正式Verify及纯文件历史通过。仅monster-input-baseline.json改为新g60基准，旧gmp包和指针字节备份保留，其他两个指针未变。

实际包SHA、命令、取消路径及两档继续条件见[编号附件](../../docs/gcu-monster-60-75-matched-fan-packages-2026-12-07.md)和[准备报告](../gcu-matched-fan-package-20261207/result-report.md)。两基准仅对照、两候选未运行；没有本组现场许可，不因准备成功启动包装/UAC。未来按60→恢复→至少10分钟冷却→75各一次，首档未满足全部继续条件即结束；原温控/恢复不变，无GPU或七套。

工程结构和既有生产实现不变；只新增包/资料并更新75指针与说明，没有产品/脚本实现、构建测试、服务设备、GUI/UAC/负载、当前官方配置读取或commit/push。以下完整保留前阶段说明原字节，旧许可已消费。

## 本次60 W短诊断已结束：有效诊断、预算停止与原状态恢复有据（2026-12-07）

候选b996871b-cfdd-437b-8b4b-774079be2e15唯一执行已结束，16:28:57管理员PS及包装完整exit1。游戏Profile-1基线通过，服务前后/整档/固件PL1依次80→60→60→80 W，PL2/4=80/165；合法BEGIN后5.0109453秒请求停止、22.3528ms后负载退出，最高DTS87°C，未温停。19个有效full能量区间加权平均57.0456 W、覆盖4.87149秒，区间平均最高61.6390 W，不是瞬时峰值。

raw status=failed/capture_incomplete、cancelled=true保留，stopReason=begin_budget；diagnosticUsable/cleanupConfirmed=true，recovery=observed_original，正式清单exit0、纯文件历史allowed=true/reasons=[]，相关进程退出。完整测量/正式资格仍false、实际平均频率null，完整服务内存恢复unconfirmed。单次预算停止不证明所有故障路径或物理温升因果，不输出七套成绩/GPU。

用户已确认本次范围、现场条件并自述已批准UAC；助手未操作提权UI，精确批准时刻未观察。许可与launch已消费，不补跑、不追加读设备或直接续七套。新原件/派生分析/报告在.tools/gcu-monster-60w-renewal-20261207/acceptance；旧产品、基准、构建和原件保持，无新commit/push。固定控制链与官方C盘保存/日志在本次范围内，助手输出限工程。

工程为src产品、tests回归、docs范围、outputs历史、.tools控制及采集。以下完整保留前阶段说明原字节；当前终态以本次acceptance报告为准。下一步离线比较已有60/75 W同阶段数据，不自动开始新现场。
## 新60 W候选已离线准备，尚未执行（2026-12-07）

本次模式页A/UI/B显示与服务前后报告相符后，用户授权离线准备新的60 W短诊断。新候选`b996871b-cfdd-437b-8b4b-774079be2e15`仅Prepare一次，原包SHA为`7C9986BFA29A990CBD9CA8D4F44E28940F644CE494306460289BBBD940741B97`，schema3、1,361,477字节/6,526输入；复用原cc2f独立60 W基准，不刷新三个基准指针。正式Verify通过，746项g60部署及rr四组件文件匹配，纯文件历史allowed=true/reasons=[]。新候选和基准均无launch/results/包装运行目录/共同JSON，旧bdeca候选已消费，原件保持且不复跑。

新[一次范围](../../docs/gcu-monster-60w-probe-scope-2026-12-07.md)和[准备报告](../gcu-monster-60w-renewal-20261207/result-report.md)保留一次60 W、5/20秒请求停止预算、原温控与条件80 W恢复；本次只离线文件工作，没有App/GUI/UAC/服务设备/当前配置凭据/负载、构建测试或新commit/push。范围待现场确认，页面/缓存相符不证明硬件新鲜状态，也未解释旧办公报告。

本轮证据位于.tools/gcu-monster-60w-renewal-20261207；工程仍为src产品、tests回归、docs范围、outputs历史、.tools控制及采集。以下保留本文件改前全部原字节作为历史。
## 性能页显示与导航已离线核对，新一次仅查看范围已准备（2026-12-07）

已从旧归档定点提取八份静态来源，长度/SHA全部与inventory一致；PRI四资源给出“性能 → 模式选择”结构和文字线索。模式页候选绑定准确为自定义CHECK的Checked → 同行下拉IsEnabled、OneWay；两个IsChecked=False属于另一处折叠区域。三行可同时显示Profile-1，边框主题相同，故需一起观察勾选和下拉外观，不能把档位文字当硬件当前模式。

真实导航/初始化/关闭handler、Checked赋值来源及刷新时机仍未知，旧资源未核当前安装，不能保证官方内部没有自动设置/保存。[新一次范围](../../docs/gcu-performance-page-readonly-scope-2026-12-07.md)采用新A → 用户手动打开 → 最多一次“性能”和一次“模式选择”明确导航 → 观察 → 正常关闭且主进程退出 → 新B；各一次GETSTATUS、最多两次UAC，失败不重试。明确官方自身潜在自动设置/保存及C盘副作用；不点模式/Profile/风扇/SPC/滑块，不接着跑60 W。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、只读入口.tools/gcu-readonly-state。本轮[交付报告](../gcu-performance-page-20261207/result-report.md)、八份sources、四份before、57,910项保护及导航/模式证据在.tools/gcu-performance-page-20261207。唯一子代理限定核对已完成，主代理全文阅读后关闭；不是新增产品审查或现场验证。

本轮只写本D盘调查资料、新范围及四份说明前缀，旧说明全部原字节保留。无产品/脚本/构建/包/旧现场改动，无测试构建/Prepare/业务CLI、GUI/UAC/服务连接/当前官方配置凭据/设备或负载，无提交推送、删除或工作树。acceptance未创建，没有新现场许可；早先办公报告根因、60 W实机和完整CPU→GPU成功仍未解决。下一步确认本次具体范围后再做仅查看对照，不补旧查询或负载。以下完整保留此前阶段原文。
## 新一次模式对照已结束：服务A/B一致，默认页没有当前模式（2026-12-07）

用户确认手动打开的一次范围后，新查询A北京时间04:44:53、B04:50:45均取得完整服务缓存：游戏1、Mode1_Profile1、索引0、PL1/2/4=80/80/165 W、AMD55/55。18个模式/档位/功率及范围字段相同，两次入口/包装exit0、stderr空。A/B接收间隔351.795秒，非同步；requestCorrelated/hardwareFreshnessConfirmed仍false，不作硬件新鲜读回或恢复确认。

用户手动打开后04:48:14默认导航页只显示功能入口，没有明确当前模式/Profile，UIA为null；未进入性能/SPC。04:49:41一次正常X关闭，04:50:08确认主进程退出才B，未见保存确认。不能声称界面与服务一致，早先办公报告根因仍未知。两个查询进程与官方主进程均退出，前后原监听/Established保持，仅TIME_WAIT；初次进程筛选误计核对shell自身，原记录保留，排除自身复核无残留。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、只读入口.tools/gcu-readonly-state。[执行报告](../gcu-mode-manual-open-20261207/acceptance/result-report.md)、授权、五份before、57,856项开工保护、28份原件摘要和比较记录位于.tools/gcu-mode-manual-open-20261207/acceptance。助手自写仅本D盘，官方程序自身C盘副作用属本次许可。两次UAC请求已消费，助手未操作批准，批准人/精确时刻未观察。

未切模式/Profile/功耗/风扇，无负载或额外固件/传感器读取；旧产品/脚本/构建/包/现场保持，未测试构建/Prepare/追加查询/提交推送/删除/工作树。本次结束不自动补第三次或重跑60 W。下一步先离线确认官方性能页当前模式的显示依据及导航是否发设置，再明确只查看该页的新范围。以下完整保留此前阶段原文。
## 手动打开官方窗口的新一次对照范围已修订（2026-12-07）

新[一次范围](../../docs/gcu-mode-consistency-manual-open-scope-2026-12-07.md)改为：新查询A完整退出后，提示用户用平时的方法手动打开一次官方控制台，等待实际反馈并归还控制，助手只观察默认页；正常关闭并确认主进程退出后才新查询B。现在不要求用户打开窗口。A/B各最多一次GETSTATUS、最多两次UAC请求；失败不重试，旧A和旧一次性包装不复用。

上次A报告游戏Profile-1，随后工具启动官方窗口失败，没有B；启动原因与更早办公/游戏报告差异仍未知。新范围保留缓存非硬件新鲜读回、Profile-1/SPC标题不足以确定当前模式、官方程序自身可能C盘保存和日志副作用的边界；打开失败、设置确认或仅托盘隐藏均停止，不切模式/Profile/功耗/风扇，不接着运行60 W。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、既有只读入口.tools/gcu-readonly-state。本轮[交付报告](../gcu-mode-manual-open-20261207/result-report.md)、四份before、57,842项开工连续性保护和新范围资料位于.tools/gcu-mode-manual-open-20261207。旧scope与上一现场目录保持原字节。

本轮仅本D盘工程离线文件准备，四份说明前置更新并保留before完整旧字节；产品/生产脚本/构建/固定输入/基准/包/现场原件未改。无新现场许可，acceptance尚未创建，未GUI/UAC/服务设备/当前官方档案凭据/负载、测试构建/Prepare/业务CLI、提交推送、删除或新工作树。下一步确认本份具名范围后才新一次A/UI/B；以下完整保留此前阶段原文。
## 一次模式对照已结束：查询A成功，官方窗口启动失败（2026-12-07）

本次按已确认A/UI/B范围执行。北京时间03:07:16仅一次GETSTATUS取得完整服务缓存：游戏1、Mode1_Profile1、索引0、PL1/2/4=80/80/165 W、AMD55/55；入口和包装exit0、stderr空。原监听/已建立连接前后保持，新增一条正常TIME_WAIT。requestCorrelated/hardwareFreshnessConfirmed仍false，不是固件模式或恢复证据，也不能解释此前60 W拒绝时办公报告的来源。

官方应用清单未暴露目标，按注册包manifest查到exe存在；03:17:00通过computer-use仅一次启动返回ShellExecuteW错误2，随后未见目标窗口。未截图/输入、未重试、未查询B；03:24:46相关查询及官方主进程均无残留。本次是部分完成后停止，完整A/UI/B及差异根因仍未知，一次尝试已结束。未切模式/档位/风扇、未发功耗请求、未跑CPU/GPU或追加固件读取。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、只读入口.tools/gcu-readonly-state。[执行报告](../gcu-mode-consistency-20261207/acceptance/result-report.md)、授权、五份before、57,803项开工保护、15份运行原件摘要及收尾位于.tools/gcu-mode-consistency-20261207/acceptance。助手输出仅本D盘工程，固定组件/身份读取与官方服务可能的C盘日志属已确认范围；UAC批准人和准确时刻未观察，助手未操作UAC。

产品/生产脚本/构建/基准/旧包和既有现场原件保持，五份说明前置更新且保留before全部原字节。未测试重建、Prepare、重跑历史CLI、提交推送、删除或新工作树。下一步建议把新一次范围改为查询A后由用户手动打开官方窗口，再完成默认页观察和查询B；本次A不能补入下次，不直接重跑60 W负载。以下完整保留此前阶段原文。
## 官方界面与服务模式只读对照已离线准备（2026-12-07）

已核对五个现有只读查询脚本，复用GETSTATUS，不改产品或生产脚本。既有门禁要求官方主进程关闭，因此[一次范围](../../docs/gcu-mode-consistency-readonly-scope-2026-12-07.md)采用查询A→只观察一次官方默认页→正常关闭并确认主进程退出→查询B，最多两次独立GETSTATUS/两次UAC请求，失败不重试。这是前后对照，不能称严格同步或硬件新鲜读回；不额外导航、选模式/Profile、动滑块/风扇或启动负载。

限定UI证据核对发现历史三个模式下拉可同时显示Profile-1；单看文字、SPC页头或保存Activated不能确定当前模式。官方首页绑定/刷新和打开/关闭自动设置或保存行为未完全查明，范围已明确此限制及官方程序自身C盘副作用。只看默认页面，缺当前模式信息就记未知；不把差异归咎于用户、缓存或自动切档，不放宽原模式门槛。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、既有只读入口.tools/gcu-readonly-state。本轮[交付报告](../gcu-mode-consistency-20261207/result-report.md)、四份before、57,786项开工连续性保护、五脚本摘要、服务契约和限定UI报告位于.tools/gcu-mode-consistency-20261207。唯一子代理报告已完整落盘并由主代理全文阅读，代理已关闭；不是新增代码审查。

本轮仅本D盘工程文件与文档准备，四份旧说明保留before全部原字节；产品/固定输入/构建/基准/旧包/现场原件不改。未App/UAC/服务连接/当前官方配置凭据/设备或负载，无测试构建、Prepare、业务CLI、提交推送、删除或工作树。acceptance尚未创建，无新现场许可。上一轮60 W候选已消费，根因和60 W负载/恢复仍未验证；下一步确认本份A/UI/B具体范围后再做一次现场，不接着重跑负载。以下完整保留此前阶段原文。
## 60 W候选现场已结束：服务报告办公模式，写功耗前拒绝（2026-12-07）

唯一候选bdeca850-f050-4826-a7da-3eb9c3888d8e已执行结束。北京时间00:28:39普通包装启动，00:29:02自动Verify通过6,526输入；00:29:35–36服务前后均报告OperatingMode=0、Mode2_Profile1，目标为游戏1/Mode1_Profile1；服务AMD35/35与目标档案55/55也不符。三路PL1/2/4同为80/80/165 W不能替代完整模式/档案匹配，基线valid=false而rejected。用户已确认界面条件，但与服务报告差异的原因未证，requestCorrelated/serviceFreshnessConfirmed仍false，不指认用户误操作或服务新鲜状态。

applyAttempted=false、restoreAttempted=false，未发60/80 W请求；无CPU request/worker/CaptureId/温度能量采集、无GPU或共同JSON。cleanupConfirmed=false为CPU未启动的原始投影，不是清理失败；本次无写入，无需恢复。closed/evidenceComplete=true、errors=[]、sessionError=null；00:29:38完整退出exit1，随后纯文件历史exit0/allowed=true/reasons=[]，相关测量进程为空。诊断数据目标未达到，60 W停止/恢复和温升原因仍未验证；本次launch及许可已消费，不补跑，基准cc2f仍未执行。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本次授权、条件确认、五份before、57,727项开工保护、16份原件摘要（含既有候选包）、历史/原件核对及[执行报告](../gcu-monster-60w-package-20261206/acceptance/result-report.md)位于.tools/gcu-monster-60w-package-20261206/acceptance。助手自写仅本D盘工程，固定控制链读取及官方服务C盘副作用在已批准范围内；无额外设备读回、GUI截图/Windows输入、重试、产品/构建修改、Prepare、测试、提交推送、删除或新工作树。UAC批准人和准确时刻未观察，助手未操作UAC。

下一步先另定一次只读模式一致性核对，同步对照官方界面与服务报告，查清差异后再决定新60 W范围；不继续负载重跑、不放宽模式门槛。以下完整保留此前阶段原文。
## 固定60 W短诊断基准、候选与一次范围已离线准备（2026-12-06）

新独立基准cc2f1a88-fe15-49cf-917f-1961af89a338，原包SHA-256为9649C4F949A948A629170A06E2F67D90D1ED5A95080492E1BA5150F3501BA5C8；唯一候选bdeca850-f050-4826-a7da-3eb9c3888d8e，SHA-256为5479BCD729974AF90CDC00288F1393D7F4253666382F5537AF973EE7793A1E50。每包Prepare一次，各1,361,477字节/schema3/6,526输入，正式Gaming60 Verify已通过，runtime/scope/完整输入一致；746部署文件与上轮g60交付相同，rr四组件只文件摘要匹配。g60纯文件历史exit0/allowed=true/reasons=[]，不代表当前设备状态。两包仍prepared，均无launch/results/包装运行目录/共同JSON。

仅新增monster60-input-baseline.json绑定新60基准，旧共同app-input-baseline.json和75 W monster-input-baseline.json保持原字节。[一次范围](../../docs/gcu-monster-60w-probe-scope-2026-12-06.md)明确：普通权限独立包装Gaming60自动Verify后唯一UAC；原80/80/165→最多一次60 W→清理确认后条件80 W，一次monster预热及full尝试，原80/95/90°C温控与5/20秒请求停止预算保持。60不是瞬时上限或已证安全值；不产七套成绩、不运行GPU，恢复未知继续阻止且不能借旧75回执。历史支架/满风扇/交流供电不是当前确认，获准现场后再核对；负载期间只读文件，避免设备操作动效干扰。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计与范围、outputs历史；后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](../gcu-monster-60w-package-20261206/result-report.md)、四份before备份、57,677项开工保护、Prepare/Verify/部署/历史与一次独立范围核对位于.tools/gcu-monster-60w-package-20261206；独立核对未发现确切阻断，主代理已全文核对，代理已关闭。保留旧产品/构建/包/真实现场原件及四份说明原字节后缀。

本轮仅本D盘工程文件准备，无App/UAC/服务设备/当前官方档案凭据/真实负载，无产品修改、构建或重复测试、提交推送、删除或新工作树。新60现场许可尚未取得，acceptance未创建；60实机停止/恢复、物理升温原因和完整CPU→GPU成功仍未验证。下一步确认具名候选的一次范围后，再核对当前条件并执行唯一短诊断；以下完整保留此前阶段原文。
## 固定60 W monster短诊断已离线实现并核验（2026-12-06）

新增精确Gaming60选择及独立kind/workload，默认75保持；包、请求、worker、总结、清单必须是同一类型。已核验目标贯通一次60 W和条件80 W恢复，完整档案/服务/固件、清理与冲突规则保持；证据Request投影同步补齐60。原80/95/90°C温控、5/20秒请求停止预算及250ms目标EMI不变；60不是瞬时功率上限或已证安全值。

95个不同C#精确用例、17组278项PowerShell、15份PS AST及四项目Release通过，746部署文件/22必需项/4组DLL一致；新g60只文件旧历史exit0/allowed=true。一次独立限定审查0 Critical/0 Important/0 Minor，主代理已全文核对。新60真实类型假采集清单通过正式只文件入口，但无full BEGIN；60实机设置、停止/恢复、物理温升原因和完整CPU→GPU成功仍未验证。短诊断不产七套成绩/GPU，60恢复未知继续阻止，不能借旧75独立回执解锁。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/计划、outputs历史，后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](../gcu-monster-60w-implementation-20261206/result-report.md)、219份before、红绿/构建/审查与43,589项保护资料位于.tools/gcu-monster-60w-implementation-20261206；43,563项未变、26项预期变化，零缺失/意外变化/新增生产原件，四份旧说明保留before全部原字节。

新构建.build/g60，环境.build/g60e；旧构建/包/基准/现场原件保留。只写本D盘工程，无App/UAC/服务设备/当前官方档案凭据或真实负载、正式Prepare/基准刷新、提交推送、删除或工作树；最多主代理加一人，代理均已关闭。monster60-input-baseline.json及正式60基准/候选尚未创建，旧指针不能代表g60输入。下一步先离线固定独立60 W基准、候选和一次具名现场范围，再确认真实短诊断；以下完整保留此前阶段原文。

## 固定60 W monster对照方案已离线制定（2026-12-06）

已制定[固定60 W设计](../../docs/superpowers/specs/2026-12-06-monster-60w-comparison-design.md)：新增独立kind/workload，复用现有包装的精确Gaming60开关及短诊断采集；包schema3、请求/worker schema2保持字段形状，旧75和共同七套语义保持。最多一次60 W、条件80 W恢复，5/20秒预算、原80/95/90°C温控及250ms目标EMI不变。PL2=80/PL4=165保持，60 W不是瞬时功率上限或已证安全值；不预设温度下降。

源码核对确认目标75同时存在于协议、状态、档案和历史，后续需从已核验kind传递60/75，60档案数值沿用规范化number:6e1。普通会话内的条件60→80是必做接线；独立恢复Source当前仅适配两个旧编号及旧75版本，本设计不扩通用Source。若60正常恢复未知，保留阻止，按真实失败来源另定恢复方案，不借旧回执解锁。尚无60实现、构建、基准、候选或实机，完整CPU→GPU成功与物理温升原因仍未完成。

此前a10的75短诊断已有合法full BEGIN、5.006秒预算停止、退出清理和本轮80 W恢复证据；本轮仅据已有记录设计60对照，不重跑。工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史，后台.tools/gcu-pl1-control，CPU采集在.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](../gcu-monster-60w-design-20261206/result-report.md)、C#/PS契约核对、独立方案检查、四份说明before及43,573项保护资料位于.tools/gcu-monster-60w-design-20261206。

助手只写本D盘工程的方案和说明，四份说明保留before完整旧字节；不改产品、温控、固定输入、包、构建或旧现场，不App/UAC/服务设备/当前官方档案凭据/负载、构建回归、Prepare或产品CLI、提交推送、删除或新工作树。最多主代理加一人。下一步按设计完成最小离线实施与必要定向验证，再固定60 W基准、候选和具名一次现场范围；本轮没有新现场许可。以下完整保留此前阶段原文。

## 两次monster阶段与高温功耗窗口已离线对齐（2026-12-06）

966温停与a10短诊断的内部预热附近已分别达到94°C、93°C；两次均有预热升温、切换回落、full再升温。新诊断在full BEGIN后5.006秒请求停止，旧运行继续到8.626秒到95°C，不能由短诊断未温停推断延长运行安全。相同前5秒温度最高旧94/新91°C，样本均值旧87.50/新88.98°C，不能只比较最高值就判断整体更凉。

699条DTS原始值、59个新EMI区间及16项PowerShell独立数值复算一致；唯一子代理核对23个选定负载资产及参数相同，未发现重复full、场景配错或时钟矛盾。旧、新full开始侧至套末能量窗口平均60.82/47.59 W，但跨度8.647/5.031秒不同，不能视为同段功耗对比；旧无周期EMI，不补造温峰或同样前5秒功耗。物理升温原因仍未证，完整CPU→GPU成功仍未完成。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史，后台.tools/gcu-pl1-control。[本轮报告](../gcu-monster-phase-comparison-20261206/result-report.md)、CSV、曲线、独立语义核对、三说明before及43,539项保护资料位于.tools/gcu-monster-phase-comparison-20261206。仅本D盘工程分析与说明前置更新，旧说明原字节完整保留；产品、温控、固定输入、构建、包和既有现场不改。无App/UAC/服务设备/当前官方档案凭据/负载、构建回归、Prepare或产品CLI、提交推送、删除或新工作树；最多主代理加一人，代理已关闭。

下一步建议先离线制定固定60 W、沿用5/20秒预算及原80/95/90°C保护的单场景对照方案，再明确一次现场范围。60 W仅为拟议试验值，并非已证安全值；本轮未实施或授权新现场。以下完整保留此前阶段原文。

## 单次monster短诊断已结束：预算停止，资料可用，已恢复（2026-12-06）

实际RunId=a10f12e8-34a9-4fe8-a2c1-1fa2eb066466，CaptureId=faf42259-ff7f-484f-80ad-5cd23b213c0a。普通包装北京时间19:30:41唯一启动，19:30:56自动Verify通过6,526输入；本轮游戏Profile-1四组服务前后/整档/固件80→75→75→80 W，PL2/4=80/165。合法full BEGIN后5.006324秒预算停止，27.2916毫秒后记录负载退出；清理/settled/closed/evidenceComplete及本轮observed_original恢复有据。19:31:42包装与管理员入口exit1，原failed/cancelled及measurementCompleted=false保留；只文件manifest与历史均exit0，diagnosticUsable=true、history.allowed=true，没有GPU或七套成绩。

306条DTS原始值和59个EMI区间独立复算匹配：起温77°C、已采最高93°C在内部预热阶段附近，full BEGIN后最高91°C，无温停；BEGIN后19个完整区间覆盖约4.85秒，能量合并平均47.57 W。区间功耗不是瞬时峰值，缺full END不补造计分窗口，物理升温原因仍未证。运行期间没有截图或Windows输入；助手没有操作UAC，批准人及准确时刻未观察。候选launch和本次许可已消费，不重跑；b7基准仍未执行，共同基准保持旧绑定。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。43,458项开工保护、四说明before、授权/唯一包装/39份新增运行原件清单、只文件验证、CSV及[执行报告](../gcu-monster-package-20261206/acceptance/result-report.md)在.tools/gcu-monster-package-20261206/acceptance；固定实现/构建/包与旧现场保持。助手自写仅本D盘，官方服务C盘副作用属本次许可，无重建回归、Prepare、提交推送、删除或工作树。下一步先离线对齐本次与上次monster的初始化/内部预热/full时序和功耗窗口，保持阈值，不直接重跑75 W整轮；完整CPU→GPU成功仍未完成。以下完整保留此前阶段原文。

## 独立monster包已离线准备，中断后检查已补齐收尾（2026-12-06）

基准b7ad275a-6825-4dee-bf4d-2393ec1cc02e与候选a10f12e8-34a9-4fe8-a2c1-1fa2eb066466各Prepare一次，均schema3、6,526输入、1,361,477字节。独立monster-input-baseline.json已明确指向基准；候选Verify与基准/当前输入一致，746部署文件与已验证gmp相同，rr四组件摘要保持。基准仅作对照；两个包均无launch/results/共同JSON，候选没有实际运行。共同app-input-baseline.json未刷新，不能用于本次gmp共同入口。

中断后检查确认原两次Prepare、Verify及纯文件历史均exit0且stderr为空；再次仅运行Verify通过6,526输入。包原字节、指针、回执及文档摘要一致，没有修改摘要或重新Prepare；上一段“需要修正摘要”的进展说法撤回。发现三处报告相对链接错误、工程说明未同步和最终保护资料未生成，现已补齐。上轮辅助审计的四路径拼接问题在中断前已修正，本次逐路径核对没有运行事实。原历史allowed=true/reasons=[]属于文件结论，不代表当前硬件。

本次范围核对子代理429限流未产出，主代理完成只读范围核对，不称新增独立审查通过。新[单次范围](../../docs/gcu-monster-probe-scope-2026-12-06.md)仅为候选的一次普通包装→Verify→唯一UAC→75 W短monster→清理/条件80 W；5/20秒是停止请求预算，原80/95/90°C保护不变，不能保证硬时限。无GPU/七套成绩/正式推荐。真实短诊断、物理升温原因和完整CPU→GPU成功仍未验证；现场尚待针对该范围确认。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。本轮资料.tools/gcu-monster-package-20261206含三份说明before、23,442项开工保护、两包准备/核验/历史及[交付报告](../gcu-monster-package-20261206/result-report.md)；中断后35份检查备份和证据在其continuity-check-20261206。构建沿用.build/gmp，产品、生产PS、旧包/现场/构建保持，旧说明保留before全部原字节。助手写入仅当前D盘工程，无新构建/回归、真实App/UAC/服务设备/当前官方档案凭据/负载、提交推送、删除或新工作树。下一步审阅并确认一次范围后才真实短诊断；以下完整保留此前阶段原文。

## 固定monster短诊断已离线实现并完成核验（2026-12-06）

新增独立monster诊断：一次外层diagnostic/1、一次内部单样本预热及full尝试；CPU本地20秒总预算/合法BEGIN后5秒取先到，250ms目标EMI序列与DTS时间范围对应。原80/95/90°C温控、清理及PS条件80 W恢复保持。5/20秒仅为请求停止预算，不保证物理退出或全流程硬时限；缺口不补0 W、无END不造端点。新包schema3、请求/worker schema2，measurementCompleted恒false，不产生七套成绩或GPU阶段。

78个不同C#精确用例、10组92项PowerShell及四项目Release通过，746部署文件/22必需项/4组DLL一致；旧真实历史只文件CLI exit0/allowed=true。一次独立限定审查0 Critical/0 Important/0 Minor，主代理已全文核对，无第二轮审查。真实类型的假采集清单经正式只文件入口通过，但没有full BEGIN；有效BEGIN后整条真实采集、短诊断实机停止/恢复、物理升温原因和完整CPU→GPU成功仍未验证。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/计划、outputs历史；后台.tools/gcu-pl1-control，采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](../gcu-monster-probe-20261206/result-report.md)及211份备份、20,124项保护、红绿/构建/审查资料位于.tools/gcu-monster-probe-20261206。20,105项未变、19项计划内变化，零缺失/意外变化/新生产原件；四份旧说明保留before全部原字节。

新构建.build/gmp、环境.build/gmpe、子任务临时构建.build/gmpa；旧gfd/gb/gu/gj/grh/rr及包/现场原件保留。只在当前D盘工程写，无本次App/UAC/服务设备/当前官方档案凭据或真实负载、正式Prepare、基准刷新、提交推送、删除或新工作树；最多主代理加一人，代理均已关闭。独立monster基准尚未创建，共同旧基准不代表本轮新输入。下一步先离线固定独立monster基准/候选包及一次现场范围，再确认真实短诊断；以下完整保留此前阶段原文。

## 短时单场景monster诊断方案已离线完成（2026-12-06）

已制定[固定短诊断设计](../../docs/superpowers/specs/2026-12-06-short-monster-diagnostic-design.md)：一次内部单样本预热及一次monster full尝试，BEGIN接收后5秒/负载session启动前20秒总预算取先到，CPU本地请求停止；75 W、条件80 W及80/95/90°C/50ms目标/100ms上限保持。复用EMI ReadSnapshot增加250ms目标区间能量记录，保留原render边界核验，同实例访问仅在诊断内串行；DTS和负载停止不等待EMI。5/20秒不是物理退出或整个恢复流程硬保证。

有限源码核对没有可靠现成风扇RPM来源，设定100/服务缓存/模式位不作RPM，首版记未知、不装工具或猜EC地址。新方案需要独立负载身份、包schema3/请求schema2、诊断数据与清理字段及历史分支，measurementCompleted保持false、无GPU/正式成绩。原七套与旧历史规则保留，新包/基准须后续单独准备；未实现这些能力，旧b1/966包及许可不复用。

工程src产品、tests回归、docs设计、outputs历史，后台.tools/gcu-pl1-control；[本轮报告](../gcu-monster-diagnostic-design-20261206/result-report.md)、入口/遥测核对、独立方案检查及20,106项保护资料在.tools/gcu-monster-diagnostic-design-20261206。仅本D盘工程文档和纯文件交付核对，三份说明保留before全部原字节；未改产品/温控/输入/构建/包/原件，未App/UAC/服务设备/当前官方档案凭据/负载、构建测试、Prepare/业务CLI、提交推送、删除或新工作树。能力代理和独立方案检查顺序进行，最多主代理加一人。完整CPU→GPU成功与物理升温原因仍未解决。下一步按本设计完成离线实施和必要验证，再固定新包及单次现场范围。以下完整保留此前阶段原文。

## 首套monster温停前的离线核对已完成（2026-12-06）

对966463a6-088b-4bbc-aa1f-35d36a51f9cc/Capture ff7236d3-d34f-4b46-b7f1-c0c941023a72已有原件逐项复算：393个DTS原始值全部匹配，393条安全计时连续对应；最大前样本至判断72.5547 ms，未超过100 ms。末尾125样连续≥90°C，首末经过6.0993085秒，首次95°C按instant触发，与既定规则重放完全一致；没有把6.1秒误作95°C持续时间，停止后的峰值/时长未知。

BEGIN接收到95°C读前为8.6259624秒，内部计分前锚点到该读前为7.8309944秒，均不能当作完整渲染或计分用时。唯一子代理核对两次monster启动分别是内部单样本预热与full尝试，未发现重复full/场景配错；缺END不补造计分边界。未完成套EMI平均47.6794293 W不是瞬时功耗。限定范围未发现明确软件异常，物理升温原因仍未证；用户关于Codex操作动效的说明保留，不以操作时GPU快照归因。

工程src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。本轮[报告](../gcu-monster-stop-analysis-20261206/result-report.md)、393行CSV/图表、8项PowerShell独立数值复算、独立时序报告及20,078项保护资料位于.tools/gcu-monster-stop-analysis-20261206。仅本D盘工程分析和三份说明前置更新，保留before全部旧字节；产品、温控、固定输入、构建、基准和全部既有现场原件保持。未App/UAC/服务设备/当前官方档案凭据/负载、构建测试、Prepare/业务CLI、提交推送、删除或新工作树，最多主代理加一人且已关闭。完整CPU→GPU成功仍未完成。下一步先离线制定短时单场景monster诊断方案，明确可复用的同步功耗/温度与风扇证据，保持门槛，不继续75 W整轮重跑。以下完整保留此前阶段原文。

## 单次共同验收已结束：首套95°C温停并恢复（2026-12-06）

实际RunId=966463a6-088b-4bbc-aa1f-35d36a51f9cc，CPU CaptureId=ff7236d3-d34f-4b46-b7f1-c0c941023a72。普通App于北京时间16:18:23唯一启动，16:22:19唯一共同开始；16:22:49自动Verify通过6,524输入/746部署。四组服务前后、整档及固件80/80/165→75/80/165→75/80/165→80/80/165 W匹配，75/80各一次；模式为游戏Profile-1。

首套393温度样本，起温71°C，约19.414秒后95°C瞬停，发生在monster BEGIN约8.626秒后，前一样94°C；连续≥90°C约6.099秒未到10秒。0完整预热/0计分、无有效CPU成绩、GPU未启动；未完成套47.679 W不是停温瞬时功率。CPU清理/settled及closed/evidenceComplete确认，本轮observed_original恢复和原档案摘要确认，sessionError=null；共同failed、RecoveryBlocked=false保留，正式标志不升级。16:24:58正常完全退出exit0，16:26:40纯文件历史exit0/allowed=true，无相关测量进程或窗口，没有追加设备读回。

用户确认支架、满风扇、交流供电，室温/RPM未知。开始前任务管理器GPU69%–71%、桌面窗口管理器可见约59%；用户说明Codex设备操作动效会使GPU占用升高，已记录，不将操作时截图当静止桌面基线，也不据此归因温停。唯一共同开始至CPU终态前未继续截图/Windows输入，主要读保存文件；不保证整轮GPU零占用。助手没有批准UAC，批准人及准确时刻未观察。一次许可及实际launch已消费，不重跑，b1基准自身仍未执行。

工程src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；本轮19,970开工保护、44业务原件/2PS缓存、授权/观察/历史/独立核对及[执行报告](../gcu-controlled-scope-20261206/acceptance/result-report.md)在.tools/gcu-controlled-scope-20261206/acceptance。只更新说明和执行证据，固定产品/温控/构建/输入/基准及旧现场不改，不测试重建、补跑、提交推送、删除或建工作树，最多主代理加一原件核对代理。助手自写只本D盘，官方服务C盘保存属本次许可。完整CPU→GPU成功仍未完成；下一步暂停75 W整轮重跑，先离线核对本次monster约8.6秒温度与计时窗口，再决定诊断范围，门槛保持。以下完整保留此前阶段原文。

## 固定现场条件后的新一次共同范围已准备（2026-12-06）

已记录用户自述：室温不清楚、支架放置、风扇已手动拉满、交流供电、少量软件及补充名称。实际RPM和CPU/GPU占用未测，不把风扇设置当转速或少量软件当低占用。[新一次范围](../../docs/gcu-cpu-gpu-controlled-scope-2026-12-06.md)约定保持条件，在获准现场的开始前用任务管理器两次短时快照记录背景占用，并重新确认官方实际游戏Profile-1；没有数据就标记未知，不加采集功能或新百分比门槛。

本轮当前19,956项文件与前轮交付相符；固定b1daf7f9-986f-470f-9743-2a8cb04df1a1的6,524输入摘要、实际746部署路径及运行时匹配，基准未执行，可继续作输入参照，不新建Prepare或修改app-input-baseline。新实际RunId仍由App生成，自动普通权限Verify后唯一UAC；不执行基准或旧2a3b包、不复用旧许可。75 W、条件80 W恢复及80/95/90°C规则保持，完整CPU清理/原恢复/保存后才GPU。本轮未重跑历史业务CLI，未来现场开跑前仍必经历史检查。

工程src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；条件、三份说明备份、保护/基准核对、独立范围核对及[报告](../gcu-controlled-scope-20261206/result-report.md)在.tools/gcu-controlled-scope-20261206。助手仅本D盘工程文件与文档操作，无App/UAC/官方界面/设备服务/当前配置/负载、构建测试、产品改动、基准刷新、提交推送/删除或工作树。现场acceptance尚未创建或使用；完整CPU→GPU成功仍未完成。下一步确认本份具体范围后才一次现场，含官方服务C盘档案/日志例外，助手写入仍限工程。以下保留此前原文。

## 两次75 W CPU运行的离线比较已完成（2026-12-06）

成功11c与温停2a3b的前三套完整预热对比：平均温度84.24→85.43°C（+1.18°C），render窗口EMI平均功耗52.86→50.18 W（−2.68 W），预热均分82.1901→73.1409 samples/min（−11.01%，不是正式成绩回退证明）。窗口内温差仅+0.16°C，窗口外+3.24°C；窗口外含加载/切换/清理，不能称纯空闲。第四套两次起温均77°C，本次junkshop开始附近首次95°C触发既定瞬停；原始0x88050803复算一致，停止后无后续温度，不能断言只持续一帧或已知实际峰值。

33,026个样本、11套温度/EMI复算一致，PowerShell与Python分别复算前三套关键指标一致。独立条件核对28份原件摘要通过：完整Profile、保存风扇值、负载资产和温控相同，3份PS/2个DLL及App入口不同；实时风扇、室温、背景负载缺失，物理原因仍未证。95/90/80°C规则保持，不把全零MainOption相同当作内容有效，不将预热差异归因为散热故障、App开销或传感器错误。

工程src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；本轮19,928项保护、分析脚本、CSV、曲线、独立条件核对及[比较报告](../gcu-thermal-comparison-20261206/result-report.md)位于.tools/gcu-thermal-comparison-20261206。仅本D盘工程已有文件分析与说明同步，未改产品/固定输入/基准，未App/UAC/服务设备/当前档案/负载/构建/测试/Prepare或业务CLI，不提交推送/删除/建工作树。完整CPU→GPU成功验收仍待完成。下一步先固定并记录散热、环境和背景占用等条件，保持阈值，再明确新一次现场范围；没有新增现场许可。以下完整保留此前阶段原文。

## gfd单次共同验收已结束：第四套预热95°C温停并恢复（2026-12-06）

实际RunId=2a3b9e21-0fcf-479c-b83d-04680c536ddf，CPU CaptureId=58b1a6fa-0bbe-4086-9cca-02b851aafc8f。用户已确认实际游戏Profile-1与降温准备；App于北京时间15:15:29唯一启动，15:18:02唯一有效开始，15:18:33自动Verify通过后进入后台。6,524输入/746部署与b1固定基准匹配；服务前后、整档和固件四组80/80/165→75/80/165→75/80/165→80/80/165 W。前三套预热完整，第四套瞬时95°C触发既定温停，零计分套、无有效CPU均分，GPU未启动。

CPU清理/settled、closed/evidenceComplete确认，本轮原恢复observed_original，sessionError=null；共同failed、RecoveryBlocked=false保留。15:30:17正常完全退出exit0，15:30:43纯文件历史exit0/allowed=true/reasons=[]，无测量进程或窗口；未追加设备读回。助手没有批准UAC，批准人及准确时刻未观察；首次坐标点击因滚动未稳落在状态文本，复核未运行后按钮才产生唯一RunId，两条过程记录保留。本次许可和launch已消费，不补跑；输入基准b1自身仍未执行。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。本轮19,815项开工保护、50份业务原件摘要和2份正常PowerShell缓存、授权/UI/输入/历史/独立核对及[验收报告](../gcu-gfd-package-20261206/acceptance/result-report.md)在.tools/gcu-gfd-package-20261206/acceptance。助手成功写入仅本D盘工程；官方服务C盘副作用属于本次许可。固定实现、构建、基准及旧现场不改，不重建/回归、提交推送、删除或建工作树，最多主代理加一人。

温停与条件恢复路径已实际执行，完整CPU→GPU成功仍未完成，正式能力不升级。下一步先离线对比本轮与上次成功CPU运行的温度及功耗记录，再决定下一次验收准备，保持温控阈值不变。以下保留此前阶段原文。

## gfd新输入基准与单次共同验收范围已离线准备（2026-12-06）

已唯一一次Prepare新输入基准b1daf7f9-986f-470f-9743-2a8cb04df1a1，package.json原始SHA-256为4D463D940C9EF6BF2F438B518AE42A593616B97B8117BC9B4C63742DFF1E2CB8，1,360,767字节、6,524项输入匹配。746项gfd部署文件与上轮最终清单相同，rr四可信组件仅文件摘要核验一致。独立app-input-baseline.json已明确改绑本基准，旧9bf1指针原字节备份、旧包原件保持；App不自动刷新基准。纯文件历史exit0/allowed=true/reasons=[]，最终只文件核验exit0；基准仍prepared，无launch/results/staging/共同JSON，不代表当前设备状态。

[新一次范围](../../docs/gcu-cpu-gpu-gfd-scope-2026-12-06.md)已写明：后续范围确认后由用户先确认官方实际游戏Profile-1，必要的官方操作及C盘副作用纳入范围，关闭官方窗口并自然降温；普通App游戏页不切模式。App另生成实际RunId，自动Prepare与普通权限VerifyPrepared通过后才唯一UAC，不执行基准自身、不靠人工抢UAC空档。75 W后初温检查及全部温控/条件恢复保持，CPU完整退出、清理与本轮原恢复确认、检查点保存后才GPU。MainOption最初写零来源仍未证，不加门槛、不修官方配置；完整共同成功仍待新现场。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；本轮19,779项保护、四份before备份、一次Prepare、输入/部署/历史/范围核对及[交付报告](../gcu-gfd-package-20261206/result-report.md)在.tools/gcu-gfd-package-20261206。只允许三份说明和独立基准指针更新，新构建沿用gfd/gfde，旧构建/包/现场原件保持。含主代理最多两并发，限定范围核对已完成并关闭。

本轮仅D盘工程内离线准备，未改产品/生产PS、重建或重复回归，未真实App/UAC/官方控制台/服务/设备/当前档案凭据/CPU或GPU负载，不提交推送、删除原件或建工作树。下一步针对本份新范围确认一次现场后，先完成实际模式确认与自然降温，再进行一次完整CPU→GPU验收；本轮没有执行新现场。以下保留此前阶段原文。

## MainOption有限调查及模式拒绝提示已离线完成（2026-12-06）

新读取器在原件核验后解释当次模式拒绝，并在界面原件列表前显示“办公模式、要求游戏Profile-1、程序内游戏仅切换查看页”。未发功耗请求时说明无需恢复，未测量时不显示75 W成绩说明；普通错误及保存组合错误去重，另外的保存/取消错误保留。新信息仅为每次重读的暂态Validation，旧Stage/泛化Error、共同格式1/2、恢复判据和警告锁存保持。真实c6失败记录已用新Core只文件重读通过，原字节不变，不代表当前设备状态。

MainOption有限历史6次真实运行17份副本均414字节全零，最早结构化证据为北京时间11月17日00:59:21；既有官方离线代码按JSON文本使用，当前读取/克隆/保存链非零往返10/10通过。最初写零来源仍未证，不能把全零定为本次模式拒绝根因，也未加新运行门槛。

4个新行为用例红转绿，最终19个不同C#精确回归、30项PowerShell及四项目Release通过；一次独立审查0 Critical/0 Important/1 Minor，唯一重复展示问题已同轮红绿修复，无第二次独立复审。工程src产品、tests回归、docs设计、outputs历史，后台.tools/gcu-pl1-control；183份备份、18,129项保护清单、调查/构建/审查及[交付报告](../gcu-failure-details-20261206/result-report.md)在.tools/gcu-failure-details-20261206。两份本轮清单漏列的旧staging PS缓存与上轮收尾摘要一致，单独记录来源，不补造开工证明。

新产物/环境为.build/gfd和.build/gfde，旧gb/gu/gj/grh/rr及包/现场原件保留；部署746文件、22必需项、4组DLL一致，新纯文件历史exit0/allowed=true。旧app-input-baseline.json仍绑定9bf1，未自动刷新，不能代表本轮新输入。只写本D盘工程，无真实App/UAC/服务/设备/当前官方档案凭据或CPU/GPU负载，无新正式Prepare、提交推送、删除或工作树；最多主代理加一人。下一步先离线固定gfd新基准和新一次范围，实际游戏Profile-1与降温在现场前确认，完整CPU→GPU仍待验收。以下保留此前阶段原文。

## 单次共同验收已结束：模式不符在写功耗前拒绝（2026-12-06）

实际RunId=c6e83218-c42c-4cab-a18c-fd00eedaa324。App仅启动和开始一次；普通权限自动Verify于北京时间04:53:20完成，6,524输入与固定9bf1基准匹配，随后才出现后台运行日志和launch。04:54:04–04:54:05官方服务前后均报告OperatingMode=0、Mode2_Profile1，与要求游戏1、Mode1_Profile1不符，Baseline无效而rejected；服务/固件当组PL1/2/4为80/80/165 W，不能用功率相同或档案Activated=true代替当前模式匹配。

applyAttempted=false、restoreAttempted=false、closed/evidenceComplete=true，无CPU worker/CaptureId、无GPU、无成绩。没有75 W或80 W修改请求，无需恢复；共同failed和RecoveryBlocked=false均保留。App于04:58:02正常完全退出exit0，04:59:30纯文件历史exit0/allowed=true、reasons=[]，无相关测量进程或窗口。自动核验与模式不符拦截已实际验证，完整CPU→GPU仍未验成。本次许可和launch已消费，不补跑，固定基准本身未执行。

对话中断后的“等待UAC”是过时交接状态：后台04:54:06已返回，助手没有批准UAC，批准人及准确时刻未记录。04:53:38人工检查只能证明当时还没有launch/results，不能证明尚未提权；程序自动Verify回执才是本次核验顺序的依据。UI固定“75 W”和“CPU清理未知”等表述不能代表本次写入或清理失败，已在验收报告记录显示问题，本轮不改实现。

独立原件核对已完成：本次MainOption副本为414个零字节，旧918四份副本同样全零且SHA相同，早于本次中断。主代理确认其与原件清单和Baseline摘要一致；现有实现只比较MainOption原始字节，不解析配置内容，故摘要闭合不等于配置内容有效。详见acceptance/mainoption-content-check.json；本轮不读当前官方档案、不改实现。另有两份正常PowerShell运行缓存，新增运行文件共22份，其中20份为业务原件。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；授权、18,065项开工保护、20份运行原件摘要、输入/历史/正常退出及收尾报告在.tools/gcu-prelaunch-gate-20261206/acceptance。助手仅本D盘工程写入，官方服务C盘副作用属本次已确认范围；不改固定实现、重建、复测、重试、提交推送或删除原件。后续先离线厘清MainOption全零副本与失败展示，再确认官方实际游戏Profile-1并安排新范围；当前不切模式、不追加设备读取。以下保留此前阶段原文。
## 提权前固定输入核验已离线完成（2026-12-06）

App现按Prepare→普通权限VerifyPrepared→检查取消→runas执行，核验失败不提权，取消等待核验完整退出。PS核对独立固定基准、候选包和当前全部输入，JSON键序不影响等价；app-input-baseline.json不属于包输入，不由App自动刷新。原RunPrepared重验、全部历史、一次性launch、温控/条件恢复及CPU检查点后GPU规则保留。

9项C#精确用例、5组36项PowerShell回归通过，Tests/CPU/Host/App Release零警告错误；746部署文件、22必需项、四组DLL一致。一次限定独立审查无Important/Critical。新基准9bf1d10f-d1a3-4ba1-9de0-87c5bc202b76，原始SHA-256为CEB77841C6E1D465A13E4E52302F7A4CF47011D4FBC84151DA122CD0E7278348，1,360,017字节、6,524输入全部匹配，只Prepare一次，固定记录已写，无launch/results/共同记录。新gb纯文件历史exit0、allowed=true、reasons=[]；不代表当前设备状态。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/范围、outputs历史；后台.tools/gcu-pl1-control。本轮13份before备份、16,637项保护清单、红绿、审查和[交付报告](../gcu-prelaunch-gate-20261206/result-report.md)在.tools/gcu-prelaunch-gate-20261206，新构建/环境为.build/gb和.build/gbe，旧gu/gj/grh/rr及7e5/918等包和现场原件保留。Windows实施代理401无产出由主代理接手，收尾独立审查代理正常完成并关闭。

本轮仅D盘工程内离线代码/测试/构建/基准准备，未真实App/UAC/设备/服务/当前官方档案/凭据/负载，不提交推送、删除原件或创建工作树。下一步按[新一次范围](../../docs/gcu-cpu-gpu-prelaunch-scope-2026-12-06.md)确认后，让机器自然空闲降温，再进行一次真实共同CPU→GPU验收，80°C门槛不变；旧918许可已消费。本轮尚未执行新现场。以下保留此前阶段原文。

## 修复后的真实App单次验收已结束：初温拒绝并恢复（2026-12-06）

实际RunId=91843c4b-588b-4f39-8330-e5f081e43bc9，CPU CaptureId=61d4c619-7eb5-4245-bf29-75fb92103613。普通App于01:24:46启动、01:26:04仅开始一次；Prepare完整保留四个U+200B，路径/编号/SHA校验成功。服务前后/整档/固件80→75→75→80 W，PL2/4保持80/165；75应用后首套初温81°C超过80°C门槛，未启动场景测量，GPU未运行。清理及本轮原恢复observed_original已确认，profile/MainOption恢复原字节；共同结果failed、无成绩，正式能力不升级。01:28:08正常完全退出exit0，01:29:07纯文件历史exit0/allowed=true，无相关测量进程或窗口。

本次UAC前人工比对没有完成：脚本结束时已有launch，退出1；助手未观察或操作UAC批准，原因/操作者未知。事后6,524项输入/runtime/scope与7e5基准匹配，不能倒填启动前成功。一次尝试和launch已消费，不重跑；基准7e5本身未执行。下一步先离线将实际包与基准比对设为提权前必经步骤，再定降温后的新验收范围，80°C门槛保持。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。本轮16,308项开工保护、42份运行原件摘要、输入/历史/退出及报告在.tools/gcu-encoding-fix-20261206/acceptance。原件核对代理被HTTP403拒绝并关闭，主代理核对，不称独立复审通过。助手仅当前D盘工程写入，官方服务C盘副作用属本次许可；无改实现/构建/复测/补跑/提交推送/删除原件。以下保留此前阶段。

## 中断后交付检查已完成（2026-12-06）

上一轮编码修复的15项C#、19项PowerShell和4个Release成功日志均有据；746项部署、14,920项交付文件在检查时全部匹配，零缺失或意外变化。原纯文件核验再次通过6,524项输入，新包仍未launch/results。初期摘要文本差异经同进程比较及实际运行核对，未形成文件或脚本缺陷，详情见[本次检查](../gcu-encoding-fix-20261206/continuity-check-20261206/result-report.md)。

工程src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control，检查资料在.tools/gcu-encoding-fix-20261206/continuity-check-20261206。本次仅文件核对及说明同步，原核验脚本刷新文件核验报告；未改代码/包、重建/Prepare或执行App/UAC/设备/服务/负载。现场仍需按已准备范围另行确认。以下保留此前阶段结论。

## 共同入口编码修复已完成，新输入基准仅prepared（2026-12-06）

本轮用真实隐藏PowerShell子进程复现默认代码页936使工程路径四个U+200B丢失，CPU入口一行固定无BOM UTF-8；路径/编号/摘要校验保持。启动失败显示已保存且经读取校验的startup-result位置，共同结果写入目标和旧历史规则不变。15项不同C#、19项PowerShell定向回归通过；Tests/CPU/Host/App Release零警告错误，746项部署文件、22必需项及4组DLL一致。限定独立审查报告已落盘、主代理已全文核对；审查后仅规范化一处跨层测试期望路径并通过单项验证，不称二次独立复审。

新输入基准包7e5fdf4e-2404-4fbd-9900-fc5f76188d88，SHA-256为C6F5B7EF45F37495318CCB47A02DBFC584140637926213D8C6E75274E9627535；1,360,017字节、6,524输入匹配，rr四可信组件摘要保持。Prepare仅一次，prepared、executed=false、无launch/results/共同JSON；新gu纯文件历史exit0、allowed=true、reasons=[]。这只说明文件准备完成，不代表当前硬件状态。App未来仍生成自己的新RunId=PackageId，唯一UAC批准前用本轮Verify-PreparedInputs.ps1核对完整输入/runtime/scope及staging；不运行基准包或旧72/555包。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control。本轮备份、14,920项保护基线、红绿、审查和[交付报告](../gcu-encoding-fix-20261206/result-report.md)在.tools/gcu-encoding-fix-20261206，新产物/obj为.build/gu、构建环境为.build/gue；旧gj/grh/rr及所有现场原件保持。只写本D盘工程，无真实App/GUI/UAC、设备/服务/当前官方档案/凭据或CPU/GPU负载，不提交推送、删除旧原件或创建工作树，含主代理最多两并发。下一步针对[新一次范围](../../docs/gcu-cpu-gpu-joint-scope-2026-12-06.md)确认后进行一次真实App CPU→GPU完整验收；本轮没有新现场许可。以下为此前阶段历史。

## App单次Prepare成功，提权前路径校验拒绝（2026-12-06）

真实App本轮生成packages/5556306eb8494f58ac93502f4e06db0f/package.json，SHA-256为DFF2550B3A668D1E8565C078E6F82828B5C1B8AD6FDAB73D9E4CAF7B95E2378F，6,524项输入及runtime/scope与72输入基准一致。prepare标准输出中的工程路径四个U+200B成为问号，App拒绝该响应；没有launch.once、launch-completion或results，没有执行RunPrepared/75/80 W或CPU/GPU负载。新包和基准均保留，不能自动重跑。

失败原件在outputs/cpu-gpu/staging/本编号，App正常完全退出、纯文件历史allowed=true。[本次报告](../gcu-joint-package-20261205/acceptance/result-report.md)记录字节差异、截图、退出与独立核对。工具目录仍为脚本/Tests/Verify及packages/results/recovery/evidence；工程src产品、tests回归、docs范围、outputs历史。本轮未改生产脚本/构建，官方服务未因本次准备被写入，助手只写当前D盘。下一步离线固定标准输出编码并回归Unicode路径，再准备新构建输入。以下为此前阶段记录。

## 共同入口输入基准包已准备，尚未现场运行（2026-12-05）

本目录packages新增72effea895a14dd4a5674b59729bd1d9/package.json，SHA-256为E55427092873783CB21241C74E251A56D980B941A2801EC40664C84AF19AE66A；6,524输入包括746项gj实际App部署文件，摘要全部匹配。Prepare只调用一次，prepared、executed=false，无launch、results或共同记录；纯文件历史allowed=true。脚本、既有包和原件未改。

该包供固定审阅输入。真实App开始会生成新的RunId=PackageId并Prepare，须在唯一UAC批准前用[纯文件比较脚本](../gcu-joint-package-20261205/Verify-PreparedInputs.ps1)核对新包/staging与基准；失配拒绝，不重试。不直接运行基准包冒充CPU→GPU验收。一次CPU七套、条件恢复与随后现有GPU的范围见[现场范围](../../docs/gcu-cpu-gpu-joint-scope-2026-12-05.md)，尚需新的范围确认。

本目录继续保存脚本、Tests/Verify、packages/results/recovery-packages/recovery-checks/evidence；工程src产品、tests回归、docs范围、outputs历史。本轮备份、14,846项文件基线、核验/范围报告及[交付报告](../gcu-joint-package-20261205/result-report.md)在相邻gcu-joint-package-20261205。四个模拟目录70文件本轮已受保护，前轮缺口仍如实保留。只写D盘工程，未改实现/构建/重复回归、App/GUI/UAC/RunPrepared、服务/当前设备/官方档案/凭据或真实负载，不提交推送或删除。以下为此前阶段记录。

## 共同CPU→GPU接线已完成离线验证（2026-12-05）

本目录CPU/历史DLL绑定.build/gj，CPU包输入新增同组App实际部署文件；PS控制/恢复/温控及全部历史规则保持。App经固定助手接入，CPU完整退出及清理恢复确认后才发布共同检查点，再GPU。48项C#、138项PS回归及四项目Release通过，[交付报告](../gcu-joint-entry-20261205/result-report.md)保存审查修复与部署核对。

CpuIntegration的嵌套导入曾把模拟输出重设到results，已在该用例导入后重设evidence隔离目录并用运行断言验证。四个已有模拟目录保留，分为两旧遗漏/两本轮新增，详见[来源核对](../gcu-joint-entry-20261205/results-origin-audit.md)；没有移动、删除、重标或改变历史放行规则。现有packages/results/recovery-checks/evidence结构保持，旧现场包/许可不复用。本轮未正式Prepare/RunPrepared或访问设备、服务、GUI/UAC、真实负载。以下为此前阶段记录。

## 后台CPU共同入口已接线，正在离线总验证（2026-12-05）

任务1–5已实现：共享CPU清单、后台独立结果和共同格式2、旧历史兼容、Windows固定包启动/停止等待、CPU后首次共同保存及来源展示。新增/相关定向回归已分项通过，Task6正在执行总验证与一次独立限定审查，尚未宣称整轮完成。PS历史/CPU产物和App部署绑定gj，旧grh/rr及全部现场原件保留。src产品、tests回归、docs计划、outputs历史；本轮资料.tools/gcu-joint-entry-20261205，缓存.build/gje。无设备/服务/UAC/GUI/真实负载或正式Prepare/RunPrepared，不提交推送或删除。以下为此前阶段记录。

## 共同CPU→GPU入口的实施计划已编写（2026-12-05）

[实施计划](../../docs/superpowers/plans/2026-12-05-gcu-cpu-gpu-entry.md)已按用户确认的设计细化。后续复用本目录Prepare/RunPrepared的既有顺序，不增加当前RunId豁免；计划新增Windows停止桥接与App部署输入绑定，历史/CPU产物改用新的gj构建组，旧rr固件组件保持。CPU完整收尾后发布共同检查点，再GPU。

本轮只写计划和说明，尚未改本目录脚本、固定包或产物，也未执行Prepare、业务CLI、测试或现场动作。当前目录仍包含脚本/Tests/Verify及packages/results/recovery-checks/evidence；工程src产品、tests回归、docs设计/计划、outputs历史结构保持。[本轮资料](../gcu-joint-plan-20261205/README.md)记录真实入口核对、主代理自审和文件保护。以下为此前阶段历史。

## 与共同CPU→GPU入口的接线设计稿（2026-12-05）

[离线设计](../../docs/superpowers/specs/2026-12-05-gcu-cpu-gpu-entry-design.md)计划复用本目录CPU包、全部历史检查、停止、清理和条件恢复，PS继续独占功耗控制。共同RunId直接作为已有Prepare的PackageId，C#等待整个PS退出后核验原件、保存CPU检查点，再运行现有GPU。不会在CPU启动前预建results或共同running文件，也不增加跳过当前RunId的历史选项。

本轮只写设计和说明，未改本目录实现、未Prepare或执行新包。后续接线需绑定支持共同格式2的新CPU/历史DLL与启动助手，旧grh/rr、全部包和原件保留；11c已消费不可复跑。当前目录仍为脚本/Tests/Verify及packages/results/recovery-checks/evidence；工程src产品、tests回归、docs设计、outputs历史结构不变。[本轮资料](../gcu-joint-design-20261205/README.md)保存契约核对和独立检查。以下为此前离线与现场记录。

## 11c2870c CPU单次现场已通过并恢复原值（2026-12-05）

本包在北京时间03:12:28–03:31:12完成一次运行，CPU CaptureId 64c424cb-26a9-413b-ba67-16004fbeb373。7套21场景完整，3套计分均值83.805790 samples/min；温度21989样本，77°C起温、94°C最高、无温停。四组服务前后/整档/固件80→75→75→80 W，PL2/4为80/165 W；恢复原档案和MainOption字节相同。36 PINGREQ/36 PINGRESP、一次连接/订阅、10 PUBLISH（8查询和75/80各一次）。

measurementCompleted/settled/cleanupConfirmed/closed/evidenceComplete=true，diagnostic_completed/observed_original，errors为空且sessionError=null。进程退出、原六条监听/连接保持，仅本次TIME_WAIT；纯文件历史CLI允许继续。控制原件results/11c2870c97254ebf800da05661f8062a，包装/许可及[报告](acceptance-11c2870c97254ebf800da05661f8062a/result-report.md)在acceptance同编号。固定输入不变；本包launch与许可已经消费，prepared只属存档字段，禁止复跑。此次成功未开放FormalEligible/ControlVerified或证明全部故障路径。以下为此前离线和现场记录。
## 心跳发送预算与普通诊断首错记录已修正（2026-12-05）

PersistentMqtt现在为PINGREQ发送使用独立25秒严格期限，普通100毫秒轮询结束正常让出，发送后响应25秒不刷新；真实故障仍失效且不重连。SessionRunner/RunEvidence在Finished及completion保存同一首个sessionError，仅stage/category/exceptionType/scriptFile/lineNumber，正常null，不记录正文或凭据。

新增HeartbeatDeadline.Tests已注册Verify；9组134项不同定向回归和独立限定审查通过。完整假CPU第二心跳跨轮询截止点仍清理并恢复假80 W，现场唯一根因未证。[本轮报告](../gcu-heartbeat-fix-20261205/result-report.md)保存红绿、差异和保护记录。

新CPU包11c2870c-9725-4ebf-800d-a05661f8062a仅prepared，SHA-256为3696B5C13F262488300BA6C48B930A8DE90E74C0F8FD3AE458C687EEF04FB431，5778输入匹配，无launch/results。新范围见[单次候选](../../docs/gcu-cpu-heartbeat-scope-2026-12-05.md)。纯文件历史allowed=true，旧077/737原件保留。当前目录含脚本、Tests及Verify，packages固定包、results现场原件、recovery-checks恢复原件、evidence隔离假测试；本轮无设备/服务/GUI/UAC/负载或功耗、无C#构建/提交推送，未来实机须另定许可。以下旧阶段状态以当时记录为准。

## 737恢复包已单次执行并恢复原值（2026-12-05）

CheckId7376436f-c643-461d-94a7-7a0a896e1809在北京时间02:40:15–02:40:26完成一次：Current三路75/80/165 W，满足原077身份和全部条件后单次80 W；Restored服务/整档/固件均80/80/165 W，关闭与证据完整、错误为空。四查询、一次80请求、零75/负载/重连/重跑。包与50输入保持；launch.once已消费，prepared字段仅为旧准备记录。

现有.build/grh历史CLI已采纳此次独立恢复，allowed=true、reasons=[]；原077 failed/unconfirmed及全部原件不改。包装与相关进程退出，原6连接保持加一TIME_WAIT；未追加硬件查询。[执行报告](acceptance-7376436fc643461d94a77a0a896e1809/result-report.md)保存许可和收尾，recovery-checks/737同编号为原件。本轮无固定实现改动、构建/回归或提交推送；下一步离线修正心跳与错误记录。下面“尚未执行/恢复未确认”为历史阶段。

## 077独立恢复包已固定，尚未执行（2026-12-05）

CheckId7376436f-c643-461d-94a7-7a0a896e1809，SHA-256为70C03EE9D178852F88093475DCF241FDF231C53BDB1A08BFB2A255C3F330523F，50输入/29来源匹配，prepared且没有launch或对应recovery-checks。范围及一次命令见[新现场范围](../../docs/gcu-independent-recovery-scope-2026-12-05.md)。当前功耗未新读回，077历史保护仍阻止；旧c4不能替代本次恢复。

Invoke-GcuIndependentRecovery.ps1的Prepare现可显式传-SourceRunId 077ce1b9-3a45-41c6-ab57-8522815742b7；默认仍6eba，其他来源拒绝。RunPrepared仅使用包内来源，不能覆盖。077核验中止预热、workerJoined/renderPipeClosed、进程清理、计数器关闭和六份manifest输出；旧来源校验保持。新增RecoverySource077.Tests.ps1已加入Verify，定向来源/包装/整合125/125、既有协议/截止点36/36通过。

正式PersistentMqtt没有修改。假时钟已复现心跳写出后普通轮询到期导致读取前faulted，现场唯一根因仍未证；恢复不走CPU轮询。资料见[本轮审计](../gcu-heartbeat-recovery-20261205/README.md)。本轮只离线Prepare和文件核验，不连接服务、读当前设备/档案/凭据、UAC/GUI/负载/写功耗或提交推送。所有旧包/失败原件保持，下面均为历史阶段记录。

## 077CPU包已单次执行并失败（2026-12-05）

077ce1b9-3a45-41c6-ab57-8522815742b7已消费本次许可和launch。80→75 W得到服务/档案/固件确认，第一套预热期间后台观察失败并正常取消；清理确认，但BeforeRestore无效，未发80 W，recovery=unconfirmed。当前历史文件检查因本次新RunId阻止写入。最后成功观察75/80/165 W，不是当前新读回，不能复用旧c4恢复。

第一心跳收到响应，第二心跳只有发送记录，底层原因未证；本轮不修改固定实现、不追加设备操作或重跑。结果、进程退出、输入保护及后续建议见[本次执行报告](acceptance-077ce1b93a4541c6ab578522815742b7/result-report.md)。工程仍为WinUI3/C#性能测算，后台原件在本目录results/acceptance，产品src、回归tests、设计docs、历史outputs结构不变。以下prepare和allowed=true为执行前状态，不代表本包仍可启动。

## 新CPU负载候选包已固定（2026-12-05）

新包077ce1b9-3a45-41c6-ab57-8522815742b7已Prepare一次，SHA-256为28C95795B5EB853877508DF7745BBE33F9D33E818A577F7400B4938593BEA288，5,778输入匹配；CPU与历史使用.build/grh，固定固件读取组件仍为.build/rr。没有launch.once、launch-completion或本包results。PS宿主7.6.9/.NET10.0.14/X64，CPU独立dotnet使用本地10.0.15运行依赖，全部列入包。

当前纯文件历史检查允许继续，旧6eba失败及c4恢复原件保持。温控、正常cancel.request、等待退出/清理和最多一次条件80 W恢复已按源码核对，见[新范围](../../docs/gcu-cpu-diagnostic-scope-2026-12-05.md)及[准备资料](../gcu-cpu-package-20261205/README.md)。本轮不改脚本、不构建复测、不执行RunPrepared，不触碰服务/设备/GUI/UAC/负载或功耗，不提交推送。仍须新单次实机许可；以下旧包和旧历史状态仅为阶段记录。

## 独立恢复已被共享历史检查采纳（2026-12-05）

c4独立恢复与旧6eba运行经完整原件关联核验，最终纯文件历史CLI为allowed=true；旧失败和所有原件不改。MeasurementHistory.ps1的公共校准器入口已切至.build/grh，普通包/CPU包/CPU工作进程共用该路径；旧gci和rr保留。源代码实现位于src/PerformanceTuner.Core/GcuDiagnosticHistory两文件。

新旧C#精确回归71/71、包装PS29/29、Tests/CPU/App Release与一次独立审查通过；5084旧文件、c4的48输入摘要一致。过程和限制见[本轮报告](../gcu-recovery-history-20261205/result-report.md)。没有新现场许可或设备操作，不重跑已消费包。以下“历史仍拒绝”为此前阶段记录。

## c4 独立恢复包已单次执行（2026-12-05）

北京时间01:09:02–01:09:10，c4e156b0-1017-4529-a800-b9d9a0107f3a按新许可核对75/80/165 W，单次请求80 W后，服务/整档/固件均确认80/80/165 W。结果diagnostic_completed、observed_original，读取器与连接关闭、证据完整、错误为空；一次连接/订阅、四查询、一次80请求，零75请求、无负载或重跑。恢复整档/MainOption原字节匹配旧Baseline。

48输入与27旧来源保持；旧6eba失败和历史拒绝保持，新的独立观察尚未被现有历史检查采纳。c4的launch.once已经存在，包JSON仍保持原准备字节，不能按其prepared字段误判为未启动。原件在recovery-checks/c4同编号，详细证据见[执行报告](acceptance-c4e156b010174529a800b9d9a0107f3a/README.md)。本轮不改脚本或产品，不构建/追加测试/提交推送，不追加代码复审。以下为各离线阶段历史，以本节为当前运行状态。

## 唯一限定复审新增项已修复并完成离线交接（2026-12-05）

按用户确认的历史，本轮复用当前修复代理，用户未禁止子代理；Euclid 已完成唯一一次限定独立复审。它新增的 Important 是：匹配排空帧的 ApplyPending0 保存失败后仍可发送75W。当前同一修复波已以真实 Fake-Transport 正确RED复现，并只为 Apply 增加 evidenceComplete 门槛；Restore 保留条件恢复，写后证据失败仍报告最终失败。不安排或请求第二次复审。

最终定向 FieldPackage 10/10、SessionRunner 41/41；完整24套364/364，所有exit 0。新恢复包 CheckId `c4e156b0-1017-4529-a800-b9d9a0107f3a`，SHA-256 `9EBFB5494A6B3C80497B4585082EFF0BFF8750646E7F48597402034D8B6C5D87`，48/48输入匹配（17脚本、4DLL、27旧来源），CLI/.NET/Get-FileHash对同一10241原始字节一致。prepared、executed=false，无launch.once或对应recovery-checks。旧7d包和d952包均保留并superseded：前者OfflineFlow一项失配，后者PersistentMqtt/OfflineFlow/RunEvidence三项失配；旧包JSON未改。

[最终修复报告](../gcu-independent-recovery-20261204/continuation/final-fix-report-20261205.md)已补齐，关联 final-fix-protection.json、final-fix-write-set.json、全部红绿与新包证据；progress全部Ruling及代价见报告。SHA事项已澄清为答复文本不一致：Euclid随后给出的原始Buffer值与本线程原件复算一致，首次答复错误值来源及原始计算原因未证，详见最终报告。当前设备功耗未知，旧6eba历史拒绝保持。

本工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；后台工具在.tools/gcu-pl1-control，continuation保存修复和保护材料。缓存只在本D盘工程；没有执行RunPrepared或现场命令，没有服务/设备/GUI/UAC/负载/C#构建、提交/推送/删除。现场须针对新包另行授权。以下旧包状态及验证数字为此前阶段历史，以本节和最终报告为当前结论。

## 最终审查两项修复已离线完成（2026-12-05）

普通无负载入口在 launch.once/Execute 前复用原纯文件历史检查，固定绑定 MeasurementHistory.ps1、dotnet、校准 CLI 及运行依赖，无跳过选项。普通 Apply/Restore 在发送前把全部 pending/buffered/drained 状态及身份交给原协调器，沿用 Accept-Observation 和冲突锁存；后来的匹配不能清除模式、索引、非PL1或相关状态冲突。Apply 前取消零写，Apply 后取消仍允许满足条件的 Restore。

定向 FieldPackage 10/10、SessionRunner 39/39，完整 PowerShell 24套362/362通过。当前独立恢复 CheckId `7d7ea64e-31eb-4db0-98dc-9a5da948c950`，SHA-256 `24D24E362B6FB38C1A8576B5C429AF7CF4E48BD7EBE77F21AA9F0281F09DEB6C`，48/48输入匹配（17脚本、4DLL、27旧来源），CLI/.NET/Get-FileHash 同一原始字节一致。PS7.6.9/.NET10.0.14/X64；prepared、executed=false，无 launch.once 或对应 recovery-checks。旧 d95229d5 包原件保留并标为 superseded，PersistentMqtt/OfflineFlow/RunEvidence 三项绑定依赖已不匹配。旧6eba失败及历史阻止保持，当前功耗未知。

工程为 WinUI 3/C# 性能测算；src 产品、tests 回归、docs 设计范围、outputs 历史；.tools/gcu-pl1-control 为后台工具，.tools/gcu-independent-recovery-20261204/continuation 保存本轮红绿、保护和包核验。最终报告为该目录的 final-fix-report-20261205.md。本轮仅工程内离线回归、纯文件检查和 Prepare；本轮复用修复代理；没有现场、C#构建、GUI/UAC/负载、提交推送、工作树或删除。现场命令本轮未执行，须针对新包另行授权。Euclid 已完成唯一一次限定独立复审，发现 ApplyPending0 证据失败漏项后继续修复；不安排第二次复审。以下保留历史记录，旧包“匹配/可候选”只描述当时状态。

# 后台PL1诊断候选与离线验证

## 6eba独立恢复包已准备（2026-12-04）

`Invoke-GcuIndependentRecovery.ps1` 默认仅显示范围；`-Prepare`只读核对工程内旧来源并创建固定包。CheckId 为 `d95229d5-8c3b-43c7-b1b9-e6c00b03dde7`，SHA-256 为 `A3A9EB851E3DFB6A85C1124C100196984FB215B0337E7FD72DD2FD3CA16FD10D`，包文件见[`recovery-packages/d95229d58c3b43c7b1b9e6c00b03dde7/package.json`](recovery-packages/d95229d58c3b43c7b1b9e6c00b03dde7/package.json)。清单固定 48 项：17 份 PowerShell、4 个固件 DLL、27 份旧来源原件；输入摘要、包摘要和宿主版本核对均通过。运行时为 PowerShell 7.6.9 / .NET 10.0.14 / x64。

包保持 `status=prepared`、`executed=false`；没有 `launch.once`，也没有生成新恢复观察目录。24 套 PowerShell 离线验证 333/333 通过，2430 份既有源码/测试/结果/包/验收原件摘要保持。历史检查仍因旧 6eba `recovery=unconfirmed` 阻止新写入；旧失败、launch 和门控不变，当前设备功耗未知。现场执行需要对此固定包另行明确许可；本轮没有运行 `-RunPrepared`，也未连接服务、读取当前设备/档案/凭据、运行 GUI/UAC/负载或构建 C#。过程见[实施与复核记录](../gcu-independent-recovery-20261204/continuation/README.md)和[固定现场范围](../../docs/gcu-independent-recovery-scope-2026-12-04.md)。以下为历史阶段记录。

## 后台接收截止点缺陷的离线定位（2026-12-04）

普通100毫秒轮询在两次时钟检查之间到期，会误触严格协议期限并使会话faulted。隔离候选6定向+24原协议+完整假流程通过，正式脚本/包未改；现场未保存底层异常，不能认定唯一根因。见[离线定位](../gcu-receive-audit-20261204/README.md)。[独立恢复设计](../../docs/superpowers/specs/2026-12-04-gcu-independent-recovery-design.md)已准备，现有入口不能直接用于新会话恢复，工具尚未实现；6eba原件与门控保持，当前仍恢复未确认。本轮无现场操作。

## 固定CPU包单次现场未通过，恢复未确认（2026-12-04）

6eba6d12已按新许可执行一次，75 W由服务/档案/固件确认后，工作阶段观察失败；首套渲染未开始，清理与进程退出确认。恢复前查询失败、未发80 W请求，最后成功观察75/80/165 W，recovery=unconfirmed。现有历史检查阻止新写入，单次许可和launch已消费。详见[本次失败与收尾](acceptance-6eba6d1270374f37b13164d72b4d8ccc/README.md)。下一步先离线定位并准备无负载核对/条件恢复范围；以下保留各阶段历史。

## 固定CPU包范围已完成离线审阅（2026-12-04）

6eba6d12包5,587项输入、宿主及摘要匹配，未消耗launch。一次75 W、完整4预热+3计分三场景、清理后条件恢复80 W的[具体范围与固定命令](../../docs/gcu-cpu-diagnostic-scope-2026-12-04.md)已审阅；温控的90°C持续10秒按每套计时，连接失效/冲突/清理未知可能不恢复。本轮没有执行现场，新的管理员、负载及服务C盘档案/日志许可仍待用户决定。[审阅证据](../gcu-cpu-field-review-20261204/README.md)在同工程，包绑定代码/资产保持不变。

## 旧07测试记录已完整迁档（2026-12-04）

07a35393已证实为早期SessionRunner标签模拟在输出隔离前留下的记录；用户批准后，18原件已完整迁到evidence/legacy-test-artifacts同编号，字节/编号/标签不变且全部摘要匹配。现有纯文件历史CLI已返回exit0、allowed=true、reasons=[]；产品门控未改，新CPU包仍未启动。见[执行记录](../gcu-orphan-history-20261204/archive-execution/README.md)与[来源调查](../gcu-orphan-history-20261204/result-report.md)。下方各阶段“来源待查/仍阻止”为当时状态，本轮未实机。

## CPU测量接入的离线实现（2026-12-04）

[设计](../../docs/superpowers/specs/2026-12-04-gcu-cpu-measurement-integration-design.md)和[计划](../../docs/superpowers/plans/2026-12-04-gcu-cpu-measurement-integration.md)已完成离线实现与限定独立复审。独立CPU入口复用原采集和条件恢复，旧无负载入口继续保持30秒流程；17套186项脚本、133个不同C#用例及3项跨语言模拟通过。完整证据见[最终报告](../gcu-cpu-integration-20261204/result-report.md)。没有新的现场执行，下方历史段落描述各阶段当时状态。

- `Invoke-GcuCpuDiagnostic.ps1`默认只显示用法；`-Prepare`仅固定工程内输入，产生schemaVersion=2、scope=cpu_gaming75_4w3s的新包。旧schemaVersion=1无负载包不能启动CPU分支。显式运行须先通过三类历史检查，再消耗launch.once，不能复用包或跳过检查。
- `CpuWork.ps1`由唯一PS控制线程启动工程dotnet加校准器DLL；后台请求和恢复仍归PS，工作进程只采集。请求、停止事件和结果绑定RunId/独立CaptureId及请求摘要，输出流落本轮D盘文件。
- `PersistentMqtt.ps1`在工作期间每步最多100ms总读取预算、保留分片；无出站30秒发PINGREQ，25秒内要求PINGRESP，状态帧不能替代。故障不重连；同步边界不是硬实时。
- `OfflineFlow.ps1`区分测量完整与清理完成。取消、PL1漂移、其他状态冲突或证据失败请求停止，继续等子进程退出。清理不明不进入恢复查询；只有明确未启动或退出且清理有据，才应用原条件恢复逻辑。
- `cpu-diagnostic.json`关联控制、请求、worker和采集清单；后台来源不填Window，不生成旧恢复凭据，全部正式标志保持false。App和CPU包装读取新旧历史，未知收尾阻止下一次写入。

准备包固定完整Blender安装依赖/资源及场景、脚本、校准器、dotnet与固件依赖；新包6eba6d12的5,587项摘要已核对，未消耗launch。父端额外调用纯读manifest检查，匹配包/请求/来源与完整七轮；测量证据不完整不抹去已绑定的清理事实，明确身份错配则不采纳清理。07已证测试原件获准完整迁档后，现有纯文件历史检查通过，见[执行核验](../gcu-orphan-history-20261204/archive-execution/README.md)；[原阻止记录](../gcu-cpu-integration-20261204/current-history-block.md)保留当时状态，实际启动前仍重新检查全部历史。

```powershell
# 默认help；不连接服务或启动采集。
& .\.tools\gcu-pl1-control\Invoke-GcuCpuDiagnostic.ps1
# 仅工程内输入摘要与准备包；不执行现场。
& .\.tools\gcu-pl1-control\Invoke-GcuCpuDiagnostic.ps1 -Prepare
```

正常停止仍用本轮`results/<RunId无横线>/cancel.request`并等待。真实运行的负载、服务C盘档案/日志及非原子竞争范围见[下一次候选范围](../../docs/gcu-cpu-diagnostic-scope-2026-12-04.md)，须另获一次许可。旧无负载许可不包含本入口。

## 单次现场结果（2026-12-04）

用户明确授权后，准备包9f498f86-63c2-4145-a375-7ce5ed7596fc完成一次无窗口、无负载诊断。服务前后、档案、固件四组均80→75→75→80 W，PL2/4为80/165，30秒等待后恢复；结果diagnostic_completed、observed_original，errors空、evidenceComplete/closed=true，入口exit0。一次CONNECT/订阅，8次查询、75/80各一次，正常退出。333旧文件/22输入摘要不变，详情见[现场报告](acceptance-9f498f8663c24145a3757ce5ed7596fc/README.md)。

本包launch.once已消耗，不重跑或复用许可。当前仍为独立诊断，不开正式控制能力或旧产品恢复凭据；原子控制权、缓存新鲜性和完整服务内存恢复不因本次成功变为已证明。以下“尚未执行”是准备时记录，以本节为准。

## 当前边界与启动包装（2026-12-04）

已按[边界接线计划](../../docs/superpowers/plans/2026-12-04-gcu-native-boundaries.md)接入延迟执行的身份、socket、固定档案与固件读取。当前仅通过离线验证，未连接服务、读取当前官方档案/凭据/固件或设置真实功耗。

- `ConnectionIdentity.ps1`复用只读预检的固定来源、注册表分支和可用客户端身份；持续会话只排除本次精确连接对，并比较服务进程启动时间及原连接摘要。已观察身份异常锁存，设置前再核身份。这不是原子控制权。
- `SocketTransport.ps1`只在首次Write打开127.0.0.1:13688，同一连接使用到底；失败不重连。时钟为单调100ns刻度；同步读写预算不保证硬实时。
- `FileFirmwareBoundary.ps1`只读固定UserPofiles下的Mode1_Profile1.json/MainOption.json。档名变化仍保留完整快照供冲突判断，不由Name拼路径。固件使用`.build/rr/`四个既有DLL的可信SHA-256/MVID核验和GamePlFirmware.Read；Windows x64、.NET 10宿主，保留驱动核验和finally关闭。不启动助手Main、不打开控制台。
- `FieldSession.ps1`组装真实边界；`SessionRunner.ps1`共用固定流程。模拟标`offline_simulation/simulated_completed`；现场候选标`field_diagnostic/diagnostic_completed`。全部正式能力、请求关联、新鲜性和产品恢复凭据标志仍为false，不解除旧门控。
- `FieldPackage.ps1`固定工具源码与四DLL摘要，独占packages/<编号>/package.json；显式运行前复核整份清单、包摘要与宿主版本，launch.once防止同包重跑。它不自动提权或重启服务。

```powershell
# 默认只显示范围，无设备/服务操作。
& .\.tools\gcu-pl1-control\Invoke-GcuPl1Diagnostic.ps1

# 只读取工程内文件并保存准备包，不启动现场。
& .\.tools\gcu-pl1-control\Invoke-GcuPl1Diagnostic.ps1 -Prepare

# 全部测试使用合成对象、内存通信、工程内文件或注入边界。
& .\.tools\gcu-pl1-control\Verify.ps1
```

现场命令由包编号和摘要共同指定，需针对该包另行获得许可；本轮不执行`-RunPrepared`真实分支。运行前应从已设置工程内环境的PowerShell 7.5+ x64/.NET 10启动；包装不请求UAC。每个包只允许一次启动尝试；失败包不重试，旧证据不覆盖。正常取消在本轮`results/<编号无横线>/cancel.request`创建普通空文件，结果未完成前保持进程运行。Ctrl+C、关窗口、强杀或断电不保证恢复。

流程为新取80/80/165基线、一次75、确认后30秒无负载、有条件一次80；正常四组、8次GETSTATUS、档案/固件各4次，不重复请求追求成功。服务可能保存C盘整档/日志；缓存不能证明查询关联或新鲜性，整档相同不能证明整个服务内存恢复，额外档案变化只报告。详见[具体现场范围](../../docs/gcu-pl1-field-package-scope-2026-12-04.md)。

148/148项离线回归及AST检查通过，见[统一验证](evidence/verify-41b027f1ddc7430ab6384b3c1374e35e/verification.json)。333项旧文件与5项只读来源摘要不变，见[保护核对](evidence/native-adapter/protection.json)。新增嵌套启动回归覆盖真实包装的局部函数加载层次；Name变化回归保证已观察冲突不丢失。审查记录在[evidence/native-adapter/review.md](evidence/native-adapter/review.md)。本轮src/tests不改、无构建或实机，不提交推送。

独立审查及修后107项复核通过，无剩余具体缺陷。已生成[固定准备包](packages/9f498f8663c24145a3757ce5ed7596fc/package.json)，20个输入摘要匹配，尚无启动标记；包摘要和现场许可边界见[现场范围](../../docs/gcu-pl1-field-package-scope-2026-12-04.md)。

代码/回归在本目录，packages为准备包，results为候选原件（旧阶段模拟记录按原路径保留），evidence为当前模拟与审查；后三者均在工程内且Git忽略。以下保留前阶段记录，尚未接入等表述仅描述当时状态。

## 持续协议与证据保存（2026-12-04）

本轮按[实施计划](../../docs/superpowers/plans/2026-12-04-gcu-session-evidence.md)新增持续MQTT协议、运行证据和端到端模拟；所有通信、档案和固件输入仍由测试注入，没有真实socket连接器或硬件启动入口。

- `PersistentMqtt.ps1`：复用原字符串/包编码和只读状态解析，同一字节通信边界完成CONNECT、订阅、查询及固定75/80应用消息。订阅包号1，后续操作递增；每操作25秒共享截止覆盖排空/分片/握手，错误后会话失效，不重连、不重发PUBLISH。重复PUBREC只补PUBREL。
- `RunEvidence.ps1`：固定 `results/<RunId:N>/`，独占started.once、顺序阶段JSON、原始profile/MainOption二进制、completion.json；新文件不覆盖，原字节校验摘要。只投影已知字段，CONNECT原报文和凭据不落盘。cancel.request仅影响本轮且锁存，不因文件随后消失撤销。
- `SessionRunner.ps1`：`Invoke-GcuSessionSimulation`把以上组件接到已有协调器。正常路径4组、8次GETSTATUS、2次PL1消息、档案/固件各4次；等候中的服务消息单独标为serviceOnly，不伪装成新增固件或档案读取。每组保存前后服务身份和各调用起止；中途异常保留已取得的缓存/档案/时间，仍做有条件收尾。
- `ProtocolTestSupport.ps1`仅为内存测试对端。完整模拟不实际等待30秒，取消可由工程内本轮标记文件验证；流水接收使后来的异常不丢掉已观察冲突。

当前实际可运行入口仍只有下方文件比较和 `Verify.ps1`。`Invoke-GcuSessionSimulation`必须显式注入Transport与合成ReadIdentity/ReadSnapshot/ReadFirmware，不能作为现场启动命令。Transport的Clock为单调100ns刻度，Read返回byte[]（空数组表示在本次等待内无数据，null表示结束），Write/Read必须遵守传入timeout；这些同步调用无法被工具硬抢断。

[现场包范围草案](../../docs/gcu-pl1-field-package-scope-2026-12-04.md)列出真实接线与最后确认事项；本轮未运行它。正式硬件标记、请求关联与缓存新鲜性仍为false，旧恢复凭据和产品门控不改变。

本轮完整离线验证105/105通过：快照14、文件CLI 5、流程31、窗口5、持续协议17、证据21、整合12，见[完整记录](evidence/verify-5b9e87e8af514659a7dd365631dc0395/verification.json)。333项旧源码/产物/结果摘要未变，5项既有只读来源当前摘要一致，见[核对汇总](evidence/session-adapter/verification-summary.json)。协议侧两项及最终集成侧两项问题均已修正并通过独立复核，见[审查收尾](evidence/session-adapter/review-final.md)。连接关闭结果与协议日志保存结果分别记录，初始化失败保留实际关闭状态及安全trace，不存原始凭据。

本目录按[设计](../../docs/superpowers/specs/2026-12-04-gcu-pl1-control-recovery-design.md)准备纯数据档案比较和注入边界的恢复模拟。不包含真实设置、固件、服务连接或官方档案默认路径；无参数入口仅显示用法。测试与临时文件位于本目录evidence，保留在磁盘并由Git忽略。

实施记录见[计划](../../docs/superpowers/plans/2026-12-04-gcu-pl1-offline.md)。当前包含：

- `ProfileSnapshot.ps1`：从给定字节解析完整JSON，保留原字节和SHA-256；比较全部字段及MainOption摘要。Applied仅允许CPU.PL1从80变75，Restored要求回到原整档。对象顺序/排版不影响比较，数组顺序/类型/字段有无参与比较；数值无损规范化，重复属性与错型拒绝。
- `Invoke-GcuProfileCompare.ps1`：只读取显式传入的四个文件，输出差异路径与摘要；无默认官方路径、无写文件。无参显示用法，匹配退出0、差异退出1、输入错误退出2。Phase大小写均按同一规则处理。
- `OfflineFlow.ps1`：归一只读报告、档案快照与合成固件值，协调注入边界的75/80请求、30秒等待和条件恢复。只接受Observe/Send/Wait/Cancelled/Record/Close脚本回调，**没有任何原生/网络/固件边界，也没有设置CLI**。仅测试使用，不应把Send回调连接到真实硬件。
- `StatusWindow.ps1`：纯数据选择器，输入单调接收刻度/完整与重传标志，以及已解析只读报告。保留首份候选和所有已见报告；积压、跨边界、保留及重复帧不能冒充新查询结果，多份候选标为未确认。它不解析或收发实际网络字节。
- `*.Tests.ps1` / `TestSupport.ps1` / `Verify.ps1`：合成数据、内存回调、工程内文件和只读CLI回归。

## 离线使用

从主工程根目录使用PowerShell 7.5+（本轮7.6.9）：

```powershell
# 无参数不会读取档案。
& .\.tools\gcu-pl1-control\Invoke-GcuProfileCompare.ps1

# 明确给出工程内副本路径，不自动读取当前官方档案。
& .\.tools\gcu-pl1-control\Invoke-GcuProfileCompare.ps1 `
  -BaselineProfile <原档案副本> -CurrentProfile <待比较副本> `
  -BaselineMainOption <原MainOption副本> -CurrentMainOption <待比较MainOption副本> `
  -Phase Applied

# 只运行合成数据及工程内文件测试。
& .\.tools\gcu-pl1-control\Verify.ps1
```

`ConvertTo-GcuObservation`接收前后两份只读报告、档案快照、三项整数固件值、关闭是否成功及一个合成来源标识；可接两次`Select-GcuStatusWindow`结果，将窗口外报告一起参与冲突判断。`Invoke-GcuOfflineFlow`的Wait回调接收30秒参数，可返回期间已取得的归一观察，模拟中不实际等待30秒。已知非PL1修改在本轮保持冲突，不因后来改回而清除。取消回调只能要求有条件收尾，恢复期间不再次取消；本轮RunEvidence与SessionRunner已接工程内cancel.request检查，真实硬件启动包装仍未实现。

结果固定 `inputKind=offline_simulation`，成功也只叫 `simulated_completed`。`FormalEligible`、`ConcurrencyVerified`、`hardwareVerified`、`recoveryConfirmed`、`requestCorrelated`、`serviceFreshnessConfirmed`均false；不生成任何真实恢复凭据。模型只核对已提供的证据，不证明当前设备状态或控制权。

## 验证与剩余边界

快照14、CLI 5、流程28、状态窗口5，共52项离线测试通过，最终日志在 [verification.json](evidence/verify-510b9b084b664521916cca6f59cfe5b5/verification.json)。红绿记录同样保留在evidence。测试发现并修正了JSON读回整数类型兼容、Phase大小写分支及等待/窗口外冲突没有接入协调器的问题。流程测试已通过实际扩展只读报告的解析与投影，并拒绝基线阶段窗口外已出现的非PL1冲突。

原只读工具73项也通过，合计125项。333份旧源码/结果/产物与原摘要一致，src/tests无Git差异，main及原提交不变，见[完成保护核验](evidence/final-protection.json)。只读脚本的本轮预期改动另有改前备份和当前摘要，不能沿用历史单次查询的旧脚本摘要来启动。

独立规格与质量审查通过。Phase大小写及两项等待处理缺陷已补复现并修正：逐条锁存已收到的冲突，不因随后异常丢失；无效等待观察保留失败，允许符合条件的恢复但不报告整轮成功。收尾见[审查记录](evidence/review-status.json)。

上述125项为上一阶段记录。当前持续协议的包号/预算和证据落盘、cancel.request已离线实现；真实socket连接、当前服务/官方档案身份读取、固件调用及硬件启动包装仍未接入。现有只读查询工具继续保持只读。不能把本轮模拟称为后台写入验收；任何现场仍须按设计另定范围。
