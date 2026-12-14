## 2026-12-13 游戏模式 CPU 计时修复与历史功耗调查完成，修复版尚未部署

[离线验收](../../../outputs/cpu-limit/review-20261213/result-report.md)已验证三段进度条中的结束标记和计分时钟精确换算。四轮原始日志共 84 个场景全部可读，其余 83 个场景的计时与成绩保持一致。85 项定向测试通过，四个发布目标均无警告与错误。两档 18 个计分场景都通过时钟匹配。设备能量的更新时间仍未证实，精确计分功耗保持未知。两次首温差 8°C，原配对未通过，历史终态不变。

[逐处理器复算](../../../outputs/cpu-limit/review-20261213/processor-ratios.svg)覆盖 217 次完整渲染。75 W 的 2、3 号持续偏低，另两次 60 W 的 0、1 号也出现过类似差异。18.27 W 那次则全部 12 个编号偏低。缺少写入前同负载的逐处理器记录，无法确认触发源。参见[历史调查](../../../outputs/cpu-limit/review-20261213/power/result-report.md)、[设备时钟核查](../../../outputs/cpu-limit/review-20261213/energy/result-report.md)和[后续对照方案](../../../docs/gcu-cpu-timing-and-power-review-2026-12-13.md)。本轮仅离线工作，没有新现场授权或新测量包，生产目录 `.build/pf/` 未变。

`BlenderSceneTiming` 只接受能够拼回合法进度条的相邻片段，保留调用身份、重复标记和后续样本检查。`BlenderScoreInterval.UniqueTick` 按采集器的整数纳秒转换规则还原唯一时钟计数，供日志、报告及能量核对共用。原温控目标和 100 毫秒保护保持。

以下保留此前记录。

## 2026-12-13 游戏模式 60 W 诊断完成，低功耗未重现

[本轮验收](../../../outputs/cpu-limit/watch-60w-20261213/acceptance-60w/result-report.md)完成 21 对标记和 9 个计分场景复算。四套预热、三套计分全部完成。21 次渲染的平均功耗为 59.57 W，三套计分平均总分为 97.5195 样本/分钟。上次平均 18.27 W 的低功耗未重现。首温 47°C，最高 92°C。20,707 个完整温控间隔最长 91.4664 毫秒，均在 100 毫秒上限内。七套温控线程均已恢复优先级。最长间隔位于第 3 套计分的 junkshop，其中温度读取返回至判定经过 46.5951 毫秒，原因未知。候选 `5dc29d6f` 和计划 `537052d9` 的单次许可已用，原启动命令已失效。75 W 尚未获许可，正式推荐关闭。

以下保留此前记录。

## 2026-12-13 修复版 60 W 完成七套，渲染平均功耗 18.27 W，75 W 待评估

[修复版 60 W 现场验收](../../../outputs/cpu-priority/markers-20261213/acceptance-60w/result-report.md)确认 21 对完整标记和 9 个计分场景均通过，平均总分 56.8892 样本/分钟。本轮结束标记均独立成行。拆行修复由[上一次日志回放](../../../outputs/cpu-priority/markers-20261213/result-report.md)验证。温控检查最长 65.5269 毫秒，七套提级均恢复。整套平均功耗为 14.59 W，渲染调用平均为 18.27 W，低功耗原因待查。计分时段精确功耗和有效频率未知。75 W 尚未启动。以下为历史记录。

## 2026-12-13 计分结束标记漏读已修复，原始日志 21 个场景回放通过

[BlenderSceneTiming.cs](BlenderSceneTiming.cs)在同一调用内检查相邻两行。仅当原进度文本可以完整拼合且中间的结果消息是有效 JSON 对象时，才按原规则处理后面的标记。身份、计时和样本校验保持。上次原始七套日志 21/21 个场景通过回放。旧回执保持失败。见[验收与回放](../../../outputs/cpu-priority/markers-20261213/result-report.md)。下方为此前进展。

## 2026-12-13 完整游戏 60 W 跑完七套，计分日志漏读导致验收失败，本组结束

候选 d533acdb 的四套预热、三套计分和 21 次渲染全部完成。第 2 套计分的 classroom 结束标记前粘连了进度条后半段，程序漏读该标记，最终清单不完整，不能使用本次成绩。21,108 个温控间隔最长 65.4882 毫秒，没有超出 100 毫秒。[现场日志](../../blender/results/blender-cpu-stage-eb03eaedb411493682fca10a9b7cf651/suites/scoring/02/stderr.txt)第 2541–2542 行的进度条被一条 Benchmark JSON Data 消息拆开。[BlenderSceneTiming.cs](BlenderSceneTiming.cs) 要求标记前只有完整的进度文本，因此跳过结束标记。[离线回放](../../../outputs/cpu-priority/full-20261213/acceptance-60w/full-parser-replay.json)与 21 次原始计时结果一致。仅在内存中重新拼合进度文本即可读出缺失的时间窗。保留原件与失败状态。以下为历史记录。

## 2026-12-13 完整游戏 60 W 和 75 W 已接入温控线程提级，两档待现场验证

[BlenderSafetyPriority.cs](BlenderSafetyPriority.cs)负责设置、读回和恢复。默认构建在 [BlenderOpenDataCapture.cs](BlenderOpenDataCapture.cs) 的完整游戏 60 W 与 75 W 路径使用该逻辑，要求档位与完整身份一致且有诊断来源。每套第一次读温和进程启动保持 AboveNormal。启动后的检查与等待使用 Highest，正常退出、取消和异常均先尝试恢复。设置或恢复失败会中止并保存错误。日志和 `captureTrace.suites[].safetyPriority` 记录读回。原温度规则、50 毫秒目标及 100 毫秒保护保持。旧清单可以继续读取。

[本地验收](../../../outputs/cpu-priority/full-20261213/result-report.md)已完成，两档现场待确认。下文为历史进展。

## 2026-12-13 独立 60 W 高优先级诊断完成七套，单次许可已使用

[独立现场验收](../../wd/29aa915b726c417eb73432322d86f2a8/acceptance/result-report.md)确认七套温控线程均记录 `aboveNormal → highest → aboveNormal`，21 次场景运行均使用 12 个渲染线程。21,252 个完整保护间隔最长 65.6348 毫秒。普通版此前第二套预热超限，未完成计分。本次诊断未改变默认构建行为。下文为历史进展。

## 2026-12-12 新增独立 60 W 温控线程优先级诊断构建

通过[独立构建入口](../../cpu-priority-diagnostic/README.md)启用 `GCU_PRIORITY_60` 时，`BlenderOpenDataCapture.cs` 只对完整游戏 60 W 诊断的启动后温控检查和循环请求 `Highest`。离开循环即尝试恢复原值，失败保留错误并停止。`BlenderOpenDataCaptureLog.cs` 和清单记录原值、请求、设置后读数、恢复后读数及错误。普通版没有这一诊断字段，原有计时、温度、取消和渲染规则保持。

[本轮离线报告](../../../outputs/cpu-priority/20261212/result-report.md)记录诊断版 26 项、普通版 3 项指定测试均通过。两个版本的编译产物在 `.build/pri60/`，现有 `.build/pf/` 生产程序保持。尚无本次提级的真实负载对照。以下保留历史记录。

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

## 当前状态：S1 实测平均频率已接通纯离线读取（2026-12-08）

GPU 新增时间加权纯计算器；CPU/GPU 阶段读取与报告只在具备本轮身份、完整计分同窗和已验证区间语义证据时产出实测平均频率。CPU 按场景使用原 APERF/MPERF 计算器，GPU 按左端值代表区间并限制采样缺口；旧 V1/V2、当前瞬时 NVML、证据不足和不完整阶段仍为 null。FormalEligible=false，ControlVerified 原语义保持，未接新硬件采集或正式推荐。

131 个精确离线用例通过，补充修正后的受影响回归 98/98、真实 V1/V2 文件历史读回 2/2 通过；Tests/GPU/CPU Host/App 独立 Release 均零警告零错误。工程为 WinUI3/C# 性能测算模块：src/产品与证据计算、tests/回归、docs/契约、outputs/历史、.tools/既有采集。S1 构建与验证在 .build/s1-build/，全部指定进程环境与独立包缓存在 .build/s1-env/。未启动 App/GUI/UAC/服务/硬件负载、Prepare，未 commit/push。下文是历史阶段记录，完整原字节保留。

## 当前状态：新版历史检查器已完成离线部署核验（2026-12-07）

生产历史CLI、CPU包的App文件收集、App/助手部署检查已统一至独立gld构建。Tests/CPU/Host/App离线Release均0警告0错误；27个精确C#用例最终通过（首轮1项3秒超时，构建结束后原样单项复跑通过），19项PS回归和8份AST通过。746份App文件、22项必需资源、四组DLL及6,526项输入核对通过。实际生产Test-GcuCpuHistory正常返回，native exit0且allowed=true；这只说明文件历史可继续，不证明当前硬件状态。

旧47369933处置回执及47项绑定原件保持，原launch_failed事实不改。三个固定指针仍与各自旧包一致，但当前输入均已失配；本轮未正式Prepare或刷新指针，不能直接运行旧包。没有App/GUI/UAC/服务设备/当前配置凭据/真实负载或commit/push。

工程仍为src产品、tests回归、docs设计、outputs历史和.tools后台采集。本轮资料为.tools/gcu-history-deployment-20261207，新构建/环境为.build/gld与.build/glde。下一步先离线准备新的配对验收基准包、候选和范围，再单独确认实机；旧许可不续用。下面的前阶段说明按其时点保留，完整旧字节不删改。

[本轮部署报告](../../gcu-history-deployment-20261207/result-report.md)。

## 当前状态：启动前失败处置已记录，新历史检查通过（2026-12-07）

用户已接受“生成一次处置回执并只读复核”的建议。重新check通过后，为47369933-9eb4-4dbb-8a21-0c7d1434722c保存一次pre_control_launch_failure回执，绑定47项证据；record exit0，新glh完整历史检查exit0、allowed=true、reasons=[]。原launch_failed/runPath=null及全部旧原件保持，未写恢复成功/清理成功/成绩；只说明该固定调用链未进入控制流程，不证明当前硬件状态。

生产MeasurementHistory.ps1仍绑定旧g60，未部署新历史检查器；因此不能据glh检查通过就声称旧现场入口已放行。没有新现场、Prepare、源代码/构建/固定指针改动或commit/push。本次授权仅用于文件处置和复核，不续跑旧候选。

工程仍为src产品、tests回归、docs设计、outputs历史、.tools后台/采集。新回执位于.tools/gcu-pl1-control/launch-failure-reviews/对应RunId目录；本次授权、三步输出、原件核对及保护报告在.tools/gcu-launch-disposition-20261207。下一步先离线准备新历史检查器的部署与输入绑定，再另定新的现场范围。以下保留上一阶段原字节。

## 当前状态：启动前失败分类与处置已离线实现（2026-12-07）

Core新增受支持旧monster启动失败分类、显式只文件记录及每次历史重验；固定22源/两种包装模板、47项证据绑定，原件/失败状态不改。23项精确离线测试通过，Tests/CPU新glh构建0警告0错误；一次限定审阅的问题已定向验证。

真实47369933新CLI只读检查eligible=true，说明该固定调用链未进入控制流程；本轮未写正式处置回执，全局history仍blocked。该结论不证明当前硬件状态/恢复成功，也不自动启动或续75 W。生产PS仍绑定旧g60，旧构建/包/指针保持，新功能尚未部署现场。

资料位于.tools/gcu-launch-history-20261207，包含result-report.md、verification.json、independent-review.md、review-followup.md及保护/写入清单；计划为docs/superpowers/plans/2026-12-07-gcu-launch-failure-history.md。工程仍为src产品、tests回归、docs设计、outputs历史、.tools后台/采集。没有现场/Prepare/commit/push。下一步先明确记录该失败处置，再做只文件历史重验；新现场仍另定范围。以下保留改前说明原字节。

## 本次60 W短诊断已结束：有效诊断、预算停止与原状态恢复有据（2026-12-07）

候选b996871b-cfdd-437b-8b4b-774079be2e15唯一执行已结束，16:28:57管理员PS及包装完整exit1。游戏Profile-1基线通过，服务前后/整档/固件PL1依次80→60→60→80 W，PL2/4=80/165；合法BEGIN后5.0109453秒请求停止、22.3528ms后负载退出，最高DTS87°C，未温停。19个有效full能量区间加权平均57.0456 W、覆盖4.87149秒，区间平均最高61.6390 W，不是瞬时峰值。

raw status=failed/capture_incomplete、cancelled=true保留，stopReason=begin_budget；diagnosticUsable/cleanupConfirmed=true，recovery=observed_original，正式清单exit0、纯文件历史allowed=true/reasons=[]，相关进程退出。完整测量/正式资格仍false、实际平均频率null，完整服务内存恢复unconfirmed。单次预算停止不证明所有故障路径或物理温升因果，不输出七套成绩/GPU。

用户已确认本次范围、现场条件并自述已批准UAC；助手未操作提权UI，精确批准时刻未观察。许可与launch已消费，不补跑、不追加读设备或直接续七套。新原件/派生分析/报告在.tools/gcu-monster-60w-renewal-20261207/acceptance；旧产品、基准、构建和原件保持，无新commit/push。固定控制链与官方C盘保存/日志在本次范围内，助手输出限工程。

工程为src产品、tests回归、docs范围、outputs历史、.tools控制及采集。以下完整保留前阶段说明原字节；当前终态以本次acceptance报告为准。下一步离线比较已有60/75 W同阶段数据，不自动开始新现场。
## 新60 W候选已离线准备，尚未执行（2026-12-07）

本次模式页A/UI/B显示与服务前后报告相符后，用户授权离线准备新的60 W短诊断。新候选`b996871b-cfdd-437b-8b4b-774079be2e15`仅Prepare一次，原包SHA为`7C9986BFA29A990CBD9CA8D4F44E28940F644CE494306460289BBBD940741B97`，schema3、1,361,477字节/6,526输入；复用原cc2f独立60 W基准，不刷新三个基准指针。正式Verify通过，746项g60部署及rr四组件文件匹配，纯文件历史allowed=true/reasons=[]。新候选和基准均无launch/results/包装运行目录/共同JSON，旧bdeca候选已消费，原件保持且不复跑。

新[一次范围](../../../docs/gcu-monster-60w-probe-scope-2026-12-07.md)和[准备报告](../../gcu-monster-60w-renewal-20261207/result-report.md)保留一次60 W、5/20秒请求停止预算、原温控与条件80 W恢复；本次只离线文件工作，没有App/GUI/UAC/服务设备/当前配置凭据/负载、构建测试或新commit/push。范围待现场确认，页面/缓存相符不证明硬件新鲜状态，也未解释旧办公报告。

本轮证据位于.tools/gcu-monster-60w-renewal-20261207；工程仍为src产品、tests回归、docs范围、outputs历史、.tools控制及采集。以下保留本文件改前全部原字节作为历史。
## 60 W候选现场已结束：服务报告办公模式，写功耗前拒绝（2026-12-07）

唯一候选bdeca850-f050-4826-a7da-3eb9c3888d8e已执行结束。北京时间00:28:39普通包装启动，00:29:02自动Verify通过6,526输入；00:29:35–36服务前后均报告OperatingMode=0、Mode2_Profile1，目标为游戏1/Mode1_Profile1；服务AMD35/35与目标档案55/55也不符。三路PL1/2/4同为80/80/165 W不能替代完整模式/档案匹配，基线valid=false而rejected。用户已确认界面条件，但与服务报告差异的原因未证，requestCorrelated/serviceFreshnessConfirmed仍false，不指认用户误操作或服务新鲜状态。

applyAttempted=false、restoreAttempted=false，未发60/80 W请求；无CPU request/worker/CaptureId/温度能量采集、无GPU或共同JSON。cleanupConfirmed=false为CPU未启动的原始投影，不是清理失败；本次无写入，无需恢复。closed/evidenceComplete=true、errors=[]、sessionError=null；00:29:38完整退出exit1，随后纯文件历史exit0/allowed=true/reasons=[]，相关测量进程为空。诊断数据目标未达到，60 W停止/恢复和温升原因仍未验证；本次launch及许可已消费，不补跑，基准cc2f仍未执行。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本次授权、条件确认、五份before、57,727项开工保护、16份原件摘要（含既有候选包）、历史/原件核对及[执行报告](../../gcu-monster-60w-package-20261206/acceptance/result-report.md)位于.tools/gcu-monster-60w-package-20261206/acceptance。助手自写仅本D盘工程，固定控制链读取及官方服务C盘副作用在已批准范围内；无额外设备读回、GUI截图/Windows输入、重试、产品/构建修改、Prepare、测试、提交推送、删除或新工作树。UAC批准人和准确时刻未观察，助手未操作UAC。

下一步先另定一次只读模式一致性核对，同步对照官方界面与服务报告，查清差异后再决定新60 W范围；不继续负载重跑、不放宽模式门槛。以下完整保留此前阶段原文。
## 固定60 W短诊断基准、候选与一次范围已离线准备（2026-12-06）

新独立基准cc2f1a88-fe15-49cf-917f-1961af89a338，原包SHA-256为9649C4F949A948A629170A06E2F67D90D1ED5A95080492E1BA5150F3501BA5C8；唯一候选bdeca850-f050-4826-a7da-3eb9c3888d8e，SHA-256为5479BCD729974AF90CDC00288F1393D7F4253666382F5537AF973EE7793A1E50。每包Prepare一次，各1,361,477字节/schema3/6,526输入，正式Gaming60 Verify已通过，runtime/scope/完整输入一致；746部署文件与上轮g60交付相同，rr四组件只文件摘要匹配。g60纯文件历史exit0/allowed=true/reasons=[]，不代表当前设备状态。两包仍prepared，均无launch/results/包装运行目录/共同JSON。

仅新增monster60-input-baseline.json绑定新60基准，旧共同app-input-baseline.json和75 W monster-input-baseline.json保持原字节。[一次范围](../../../docs/gcu-monster-60w-probe-scope-2026-12-06.md)明确：普通权限独立包装Gaming60自动Verify后唯一UAC；原80/80/165→最多一次60 W→清理确认后条件80 W，一次monster预热及full尝试，原80/95/90°C温控与5/20秒请求停止预算保持。60不是瞬时上限或已证安全值；不产七套成绩、不运行GPU，恢复未知继续阻止且不能借旧75回执。历史支架/满风扇/交流供电不是当前确认，获准现场后再核对；负载期间只读文件，避免设备操作动效干扰。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计与范围、outputs历史；后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](../../gcu-monster-60w-package-20261206/result-report.md)、四份before备份、57,677项开工保护、Prepare/Verify/部署/历史与一次独立范围核对位于.tools/gcu-monster-60w-package-20261206；独立核对未发现确切阻断，主代理已全文核对，代理已关闭。保留旧产品/构建/包/真实现场原件及四份说明原字节后缀。

本轮仅本D盘工程文件准备，无App/UAC/服务设备/当前官方档案凭据/真实负载，无产品修改、构建或重复测试、提交推送、删除或新工作树。新60现场许可尚未取得，acceptance未创建；60实机停止/恢复、物理升温原因和完整CPU→GPU成功仍未验证。下一步确认具名候选的一次范围后，再核对当前条件并执行唯一短诊断；以下完整保留此前阶段原文。
## 固定60 W monster短诊断已离线实现并核验（2026-12-06）

新增精确Gaming60选择及独立kind/workload，默认75保持；包、请求、worker、总结、清单必须是同一类型。已核验目标贯通一次60 W和条件80 W恢复，完整档案/服务/固件、清理与冲突规则保持；证据Request投影同步补齐60。原80/95/90°C温控、5/20秒请求停止预算及250ms目标EMI不变；60不是瞬时功率上限或已证安全值。

95个不同C#精确用例、17组278项PowerShell、15份PS AST及四项目Release通过，746部署文件/22必需项/4组DLL一致；新g60只文件旧历史exit0/allowed=true。一次独立限定审查0 Critical/0 Important/0 Minor，主代理已全文核对。新60真实类型假采集清单通过正式只文件入口，但无full BEGIN；60实机设置、停止/恢复、物理温升原因和完整CPU→GPU成功仍未验证。短诊断不产七套成绩/GPU，60恢复未知继续阻止，不能借旧75独立回执解锁。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/计划、outputs历史，后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](../../gcu-monster-60w-implementation-20261206/result-report.md)、219份before、红绿/构建/审查与43,589项保护资料位于.tools/gcu-monster-60w-implementation-20261206；43,563项未变、26项预期变化，零缺失/意外变化/新增生产原件，四份旧说明保留before全部原字节。

新构建.build/g60，环境.build/g60e；旧构建/包/基准/现场原件保留。只写本D盘工程，无App/UAC/服务设备/当前官方档案凭据或真实负载、正式Prepare/基准刷新、提交推送、删除或工作树；最多主代理加一人，代理均已关闭。monster60-input-baseline.json及正式60基准/候选尚未创建，旧指针不能代表g60输入。下一步先离线固定独立60 W基准、候选和一次具名现场范围，再确认真实短诊断；以下完整保留此前阶段原文。

## 固定60 W monster对照方案已离线制定（2026-12-06）

已制定[固定60 W设计](../../../docs/superpowers/specs/2026-12-06-monster-60w-comparison-design.md)：新增独立kind/workload，复用现有包装的精确Gaming60开关及短诊断采集；包schema3、请求/worker schema2保持字段形状，旧75和共同七套语义保持。最多一次60 W、条件80 W恢复，5/20秒预算、原80/95/90°C温控及250ms目标EMI不变。PL2=80/PL4=165保持，60 W不是瞬时功率上限或已证安全值；不预设温度下降。

源码核对确认目标75同时存在于协议、状态、档案和历史，后续需从已核验kind传递60/75，60档案数值沿用规范化number:6e1。普通会话内的条件60→80是必做接线；独立恢复Source当前仅适配两个旧编号及旧75版本，本设计不扩通用Source。若60正常恢复未知，保留阻止，按真实失败来源另定恢复方案，不借旧回执解锁。尚无60实现、构建、基准、候选或实机，完整CPU→GPU成功与物理温升原因仍未完成。

此前a10的75短诊断已有合法full BEGIN、5.006秒预算停止、退出清理和本轮80 W恢复证据；本轮仅据已有记录设计60对照，不重跑。工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史，后台.tools/gcu-pl1-control，CPU采集在.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](../../gcu-monster-60w-design-20261206/result-report.md)、C#/PS契约核对、独立方案检查、四份说明before及43,573项保护资料位于.tools/gcu-monster-60w-design-20261206。

助手只写本D盘工程的方案和说明，四份说明保留before完整旧字节；不改产品、温控、固定输入、包、构建或旧现场，不App/UAC/服务设备/当前官方档案凭据/负载、构建回归、Prepare或产品CLI、提交推送、删除或新工作树。最多主代理加一人。下一步按设计完成最小离线实施与必要定向验证，再固定60 W基准、候选和具名一次现场范围；本轮没有新现场许可。以下完整保留此前阶段原文。

## 固定monster短诊断已离线实现并完成核验（2026-12-06）

新增独立monster诊断：一次外层diagnostic/1、一次内部单样本预热及full尝试；CPU本地20秒总预算/合法BEGIN后5秒取先到，250ms目标EMI序列与DTS时间范围对应。原80/95/90°C温控、清理及PS条件80 W恢复保持。5/20秒仅为请求停止预算，不保证物理退出或全流程硬时限；缺口不补0 W、无END不造端点。新包schema3、请求/worker schema2，measurementCompleted恒false，不产生七套成绩或GPU阶段。

78个不同C#精确用例、10组92项PowerShell及四项目Release通过，746部署文件/22必需项/4组DLL一致；旧真实历史只文件CLI exit0/allowed=true。一次独立限定审查0 Critical/0 Important/0 Minor，主代理已全文核对，无第二轮审查。真实类型的假采集清单经正式只文件入口通过，但没有full BEGIN；有效BEGIN后整条真实采集、短诊断实机停止/恢复、物理升温原因和完整CPU→GPU成功仍未验证。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/计划、outputs历史；后台.tools/gcu-pl1-control，采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](../../gcu-monster-probe-20261206/result-report.md)及211份备份、20,124项保护、红绿/构建/审查资料位于.tools/gcu-monster-probe-20261206。20,105项未变、19项计划内变化，零缺失/意外变化/新生产原件；四份旧说明保留before全部原字节。

新构建.build/gmp、环境.build/gmpe、子任务临时构建.build/gmpa；旧gfd/gb/gu/gj/grh/rr及包/现场原件保留。只在当前D盘工程写，无本次App/UAC/服务设备/当前官方档案凭据或真实负载、正式Prepare、基准刷新、提交推送、删除或新工作树；最多主代理加一人，代理均已关闭。独立monster基准尚未创建，共同旧基准不代表本轮新输入。下一步先离线固定独立monster基准/候选包及一次现场范围，再确认真实短诊断；以下完整保留此前阶段原文。

## 后台CPU共同入口共享读取与新构建已完成（2026-12-05）

本目录报告/manifest CLI复用Core/CpuStageManifestReader，CPU和历史CLI使用.build/gj；App实际部署中的同组CPU/Core/Host/GPU DLL摘要已核对。共同后台接线48项C#、138项PS及四项目Release通过，见[实施报告](../../gcu-joint-entry-20261205/result-report.md)。QPC/逐核覆盖仍按既有诊断处理；采集/温控不改，旧grh/rr及原件保留。当前仅完成离线接线，旧11c单次CPU成功不代替新CPU→GPU现场验收。以下为历史进展。

## CPU清单共享读取已离线接入（2026-12-05）

报告和manifest校验CLI现在共享Core/CpuStageManifestReader的身份与完整性解析；计分QPC及逐核覆盖继续是原有诊断，不增加成绩门槛。定向10/10通过，Tests Release零警告错误，尚在实施共同入口。此前11c单次后台CPU完整成功见根README，旧6eba未恢复段落属于历史时点。当前新构建gj/gje，旧grh/rr及原件保留；没有新现场操作。

## 后台GCU的独立CPU工作进程（2026-12-04）

新增内部`--capture-gcu-gaming75 <cpu-request.json绝对路径> <SHA256>`分支，由后台PowerShell父进程在75 W证据确认后启动；不自行设置或恢复功耗，不打开官方窗口。复用Gaming75、4预热+3计分、三场景、计分时钟和原温控/AC策略。父退出或本轮命名事件只请求取消，沿用原负载终止、线程排空和资源关闭顺序。

请求/worker结果位于`.tools/gcu-pl1-control/results/<RunId无横线>/`，采集清单位于`.tools/blender/results/blender-cpu-stage-<CaptureId无横线>/`。worker在清理返回后独占写结果，分别报告measurementCompleted/cleanupConfirmed及错误；不能凭退出码推断清理成功。相对manifestPath按工程根解析，摘要绑定请求与采集原件。

来源为`gcu_service_diagnostic`，SettingsEvidence为空，旧ControlVerified不能被此来源满足；只读报告展示后台来源和清理事实，旧清单缺字段显示未知。`--check-measurement-history`是严格无其他参数的纯文件检查，在设备初始化前组合正式恢复、旧CPU/GPU及后台历史，输出allowed/reasons，退出0为允许、1为阻止、2为参数错误。

`--validate-gcu-cpu-manifest <绝对manifest路径> <SHA256> <RunId> <CaptureId> <Applied相对路径> <Applied-SHA256>`是另一个纯文件入口，复用既有报告的完整七轮判据，核对采集/来源身份及Applied摘要。输出identityMatched（true/false/null）、measurementCompleted与errors；退出0为通过、1为核对不通过、2为参数错误。父端先绑定worker的包/请求/来源，明确身份错配不采纳清理；仅测量证据不完整时，保留独立清理事实供条件恢复判断。旧UIA manifest读取路径保持兼容。

此前离线实现、修复及复审已完成，133个不同C#精确用例按当时最后结果通过；后台完整七轮尚未通过现场验收。07a35393模拟残留已获准迁档，随后6eba6d12单次现场在首套渲染前失败、恢复未确认。2026-12-04再次运行本入口纯文件历史检查，唯一阻止原因仍为6eba，见[当前核对](../../gcu-independent-recovery-20261204/continuation/history-check.json)。现有构建`.build/gci/`、环境`.build/gcie/`保留，本轮没有重建；测试只用精确名称，不能无过滤运行整个测试程序或无参数启动校准器。见[原实现报告](../../gcu-cpu-integration-20261204/result-report.md)。以下保留历史阶段说明及链接。

## 逐场景计分时间（2026-12-02）

在内部阶段命令的末尾加 `--score-clock` 可选择单独的诊断负载版本。这个入口核对诊断版 Blender、场景成绩和同进程时钟标记，在采集清单的 `suites[].scenes[].scoreTiming` 保存配对结果。已有 `--read-blender-cpu-stage` 入口能读取新旧清单，逐项显示缺标记、错配和计数覆盖范围。[诊断脚本](../../blender/score-stage-v1/README.md) · [离线验收](../../../docs/superpowers/plans/2026-12-02-blender-scene-score-timing.md)

固定 75 W 专用入口 `RunGaming75` 自动选择计分诊断版和游戏温控策略。采集完成后逐项检查 9 个计分场景，清单保留各场景的覆盖结论。缺项时记录轮次和场景，撤下成功汇总，随后执行原功耗恢复流程。

## CPU 阶段版本（2026-12-02）

标准 Blender 三场景 4 轮预热、3 轮计分的标识由 `BlenderCpuStage.WorkloadId` 提供，计分诊断版的阶段清单另存专用负载版本。正式测算由运行器独立确认当前负载版本。[正式入口身份核对](../../../docs/superpowers/plans/2026-12-02-formal-current-identity.md)

## 新版游戏75W Blender流程单次验收完成（2026-12-01）

本次capture_completed：4轮预热及3轮计分，每轮monster、junkshop、classroom全完成；最高温度94°C，未触发温停。75W游戏Profile-1设置确认，自动恢复80/80/165W，用户点击完全退出后进程全部结束。计分均值128.604样本/分，七轮平均封装功耗47.864–49.152W（含装载和切换）。75W是设置上限，不是持续实测功耗，FormalEligible=false。本次证据和温度、成绩、清理分析见[验收目录](../../blender/pl1-confirmation-run-20261201/README.md)。不是新产品改动或完整正式CPU/GPU测算结论。以下为历史状态。
## PL1限时确认已验证，无负载自然恢复通过（2026-12-01）

控制器一次写入后最多2秒、100ms间隔只读确认，写/UI/EC各有UTC与单调起止；BlenderGamePl1Stage工作及未工作路径均选最后applied，全部观察保留。新增22项回归、定向44/44、完整允许离线631/631通过；Tests/App Release零警告错误，独立审查通过。

一次授权无负载现场双路80/80/165→75/80/165→75/80/165→80/80/165W，调节与恢复各一次写、首次读回即匹配。自然等待30秒结束，恢复和完全退出成功；未点击停止，未触发实机重复读回，无Blender或CPU负载，不自动重跑。此现场不验证温控或完整4+3。3原件副本、33输入/旧结果摘要均一致，详见[本轮报告](../../pl1-confirmation-20261201/result-report.md)。新构建.build/pc/，旧tp保留。以下为历史状态。
## 新策略复验：写后UI/EC不一致，测量未启动（2026-12-01）

一次新版游戏Profile-1 75W复验已结束：写前两路80/80/165W，写后UI75/80/165W但EC80/80/165W，无读回异常；工作回调、Blender准备、温度/能耗采集及渲染均未开始。本轮不验证温度策略，无成绩。自动恢复未确认，助手通过官方页面恢复80/80/165W，未追加EC终值读取；退出警告确认后App/helper/Blender/launcher全部结束，无强杀。3原件副本一致、53项输入及旧结果未变，不重跑、不改产品或重建。详见[本次报告](../../blender/thermal-policy-cool-rerun-20261201/result-report.md)，下一步先核查写入与读回时序。下文为历史状态。
## 新温度策略首次实机：起温87°C拒绝，恢复及退出通过（2026-12-01）

一次游戏Profile-1 75W新版验收已结束；两项准备成功，首个温度87°C>80°C在基准启动前拒绝。95°C即时/90°C持续10秒已保存为本次策略，尚未触发或实测；无render和成绩。官方/EC自动恢复80/80/165W、完全退出正常。记录见[本次报告](../../blender/thermal-policy-check-20261201/result-report.md)，不自动重跑、不改产品或重建。以下为历史状态。
## 游戏75W温度保护已实现并通过离线验证（2026-12-01）

明确的游戏Profile-1固定75W Blender入口采用首套80°C门槛、95°C即时停止、90°C连续10秒停止；其他入口保持85°C即时策略。每套三个安全检查点共用单调计时，套内跨场景保持、套间无样本不合并。4预热+3计分、现有异常保护/清理/恢复沿用。策略及温停证据接入manifest、文字日志、逐轮报告和UI；旧字段缺失保持未知。609/609项允许离线测试通过，Tests/App Release零警告零错误，独立整合审查通过；本轮没有启动硬件。实施证据在[本轮目录](../../blender/thermal-policy-20261201/README.md)，构建.build/tp/、环境.build/tpe/。下文为历史执行状态。

## 离线版实机验收：首套温停，设置恢复成功（2026-12-01）

本次.build/of/新版已经执行一次游戏75W Blender流程；首套预热期间86°C触发原85°C保护，未完成任何场景，无有效成绩。两路读数80/80/165→75/80/165→75/80/165→80/80/165W、恢复成功，UI保留未完成与部分测量，完全退出正常。详见[本次报告](../../blender/offline-runtime-check-20261201/result-report.md)和同目录analysis.md；不把启动流程等同于实际render完成，本轮不改产品源码、不自动重跑。以下未运行表述为对应历史批次状态。
## 启动器已改为离线资源入口（2026-12-01）

`BlenderOpenDataRuntime` 的准备入口、`BlenderOpenDataCapture` 的每套渲染入口和 `BlenderRenderAssets` 清单已统一到 `.tools/blender/local-launcher-offline-v1/`（`3.3.0+b52.offline1`）。仅使用EXE同目录固定metadata及既有缓存；缺失或摘要不符直接报错，不联网补取。官方ZIP下载路径已移除，原rt1脚本、三场景、渲染/计分/温控/停止/恢复逻辑保持。

C#579/579离线回归和Go17项及43个子用例通过，Tests/App Release0警告错误。新版及助手在工程 `.build/of/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/`；本轮未启动产品、UAC、Blender或硬件，实际七套渲染仍待验收。源码/改前备份/构建/测试及审查见[本轮报告](../../blender/offline-runtime-20261201/result-report.md)。以下是对应历史批次状态。

## 新版整体流程现场：准备失败，恢复成功（2026-12-01）

新版已运行一次游戏75W入口；两路设置确认和恢复通过，但在线metadata TLS握手超时使准备失败，尚未渲染或打开温度/能耗读取器。新Record、manifest和UI正确区分设置已确认与测量未完成，完全退出正常。完整七套成绩仍待验收，未追加重跑；详见[现场记录](../../blender/cpu-run-record-check-20261201/result-report.md)。以下“未实机运行”为对应历史批次状态。

## 设置证据与测量结果已关联（2026-12-01）

BlenderGamePl1Stage在同一次控制流程中把before/applied双路读数传给BlenderCpuStageContext，并在恢复后将各轮/场景成绩、实测功耗、温度与完整/未完成状态返回到GamePl1Result.Record；原始manifest保留，最终结果仍包含独立Recovery。ControlVerified现在表示保存的官方界面/EC设置一致，不要求实测持续达到75W；旧CLI没有证据仍false，FormalEligible保持false。现有报告/日志同步该语义。完整离线581/581及最终文案3项通过，Tests/App Release0警告错误。隔离产物.build/cr/，本次[证据](../../cpu-run-record-20261201/result-report.md)已保存；新版未实机运行，85°C保护及4预热+3计分不改。以下为历史。
## 搬家后的工程位置（2026-12-01）

校准器与主程序均从工程根目录构建；启动器从 `.tools/q/` 读取场景和脚本。`.tools/blender/` 保留运行结果、启动器和 `rt1/`；`.tools/b52/` 是 Blender 的完整短路径副本。`Archive/` 不用于校准。[当前目录核对](../../../.recovery/flatten-root-20261201/README.md)只覆盖离线行为；以下是原实机与开发记录。

## 游戏档 PL1 受控内部阶段（2026-11-30）

2026-12-01后续：[正常结束](../../blender/gp1-stop-fixed-20261201/README.md)与[点击停止](../../blender/gp1-stop-click-20261201/README.md)两次各获批一次的无负载恢复均通过，四阶段官方界面和固件确认80/80/165→75/80/165→75/80/165→80/80/165 W；后一轮Cancelled=true、实际点击停止，无COM错误。完全退出在成功恢复后也已正常关闭进程。没有运行Blender或验证负载下功耗上限，不作为正式计分验收；下文为旧现场当时状态。

后续复验（2026-12-01）：当前根目录产物执行一次无负载检查，调低后固件读回报 COMException 0x80004005，未进入等待或点停止。用户手动恢复后的界面值已确认，固件终值未知；[本次记录](../../blender/gp1-stop-20261201/README.md)另存，不覆盖以下历史结果。随后[只读 WMI 诊断和修复](../../firmware-com-20261201/README.md)复现并修正动态实例属性的重复读取失败，修正版3/3查询及25项离线回归通过；尚未重新调节功耗或验证真实停止恢复。

`BlenderGamePl1Stage.cs` 将游戏 Profile-1 的 75 W 内部 CPU 阶段和无负载停止检查接到同一调节/恢复流程；`BlenderOpenDataCaptureEntry.RunGaming75` 接收同一取消令牌。无负载分支最多等待 30 秒，不调用 Blender。程序只对完整恢复结果作对应报告；保存收尾记录异常不能改写已经取得的恢复状态。

[本次实机原件及修复](../../blender/gp1/README.md)：仅验证了写前双路 80/80/165 和调节后独立界面 75/80/165；工作和停止均未开始。通过官方窗口单独恢复后，界面为 80/80/165，固件终值未知。修正版离线 19/19，七轮内部阶段本轮未现场运行，也不发布正式推荐。

## 最新状态：CPU渲染调用遥测已离线接通（2026-11-29）

按用户选择，整段bpy.ops.render.render调用（含同步）记录功耗及逐逻辑处理器原始计数，官方样本/分保持。正式CPU阶段已接新独立launcher/rt1脚本、PID/Job/场景绑定、两端能耗/APERF/MPERF、保存及只读报告；实际调用与采样边界分开，不把外延当精确同窗，平均MHz仍未知。旧参考入口保持，温控50ms目标/办公125ms及100ms样本年龄/80与85°C不改。

本批核心唯一全套535/535；随后新增ACK延迟读取1项定向通过，没有重跑536全套。两Release0警告/错误；计数14项、Go10顶层/21子用例、Python17项、只读CLI合成记录均通过。17源码/6校准产物及18资产已登记，旧源码/状态快照和失败日志保留；一次有限独立复核通过、确认问题0，26份审查源码匹配，详见本包review。未执行新Blender/硬件，双句柄并用与采样时序尚未现场验收。

控制读回有限核对确认完整DWORD候选筛查早已实现，无需重复改代码；真实功耗语义、写后确认、原状态恢复和监护仍缺依据。ControlVerified=false、FormalEligible=false、ActualAverageClockMHz=null，正式一键测算仍Unavailable。用户要求相关工作成批完成，本批同时交付遥测、保存展示与控制缺口核对，不重开文件事件审计、不开发GPU。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。.tools/blender/cpu-render-telemetry-2026-11-29保存设计、改前副本、隔离构建、验证、control/review、diff及closeout.md；rt1和local-launcher-render-v1保存独立新资产。没有新App/UAC/Blender/helper/WPR/硬件/官方服务/网络、提交推送或根Goal/Plan启动。

下一件事：准备小范围采样验证，核对调用和采样时间关系、双句柄并用及温控影响，具体现场另行授权；不重复已完成的字节筛查。以下保留历史。
## 最新状态：Blender正式CPU首批数据通道离线完成（2026-11-29）

用户已确定Blender CPU三场景作为正式负载，每个功耗档及候选复测均4轮预热＋3轮计分。本批已贯通新阶段CLI、逻辑RunId/模式/请求功耗/阶段/序号、既有七轮采集、证据保存及只读逐轮报告。采集GUID独立，取消或失败保留身份/部分记录，已取消记录不发布成功Summary；旧参考入口保持，历史成绩不绑定为新扫描。

两Release均0警告/错误，核心唯一全套511/511，关键定向6/6，真实只读CLI3/3符合预期；全部输入为合成替身数据，无新实机。独立规格/质量/整合审查PASS，代码问题0；一处文档26→27计数笔误已更正并保存映射，旧diff/审查证据保留。10份源码测试/6份产物与验证身份匹配，五份原状态快照和历史保留。

本批是CPU-first内部数据通道，未接自动功耗控制、共同计分窗口功耗/平均频率和恢复监护；ControlVerified=false、FormalEligible=false、频率null，正式CPU/GPU仍Unavailable。请求功耗是标签，套级功耗仍包含装载/切场景；未迁移RunReport或新增CPU-only正式界面。GPU不开发，最终共同RunId规则保持。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。.tools/blender/formal-cpu-stage-2026-11-29保存closeout.md、before-change/、build/隔离产物、verification/、review/及diff/；校准器新增BlenderCpuStage.cs和BlenderCpuStageReport.cs。设计与计划在docs/superpowers。无新App/UAC/WPR/Blender/helper/硬件/网络、提交推送或根Goal，不继续缓存审计。

下一件事：集中补齐Blender实际计分边界与同窗遥测、CPU可信控制读回与恢复，再接正式运行器及现有界面；新现场按具体范围授权，本轮未运行。以下保留历史。
## 最新状态：monster无人操作对照完成，未复现明显慢轮（2026-11-29）

本次已批准的1次额外monster预热＋3次诊断完成，采集234.6348秒（约3分55秒），用户确认期间没有操作电脑。后三次均为11样本，成绩20.466989/20.754982/20.194383样本/分，均值20.472118、极差0.560599（均值2.73836%），未复现旧第二套9.666721的明显低分。旧操作重合时段未确认且热身/场景顺序不同，本次不能单独证明历史因果；旧成绩和正式总分均值35.5121689023保持，本诊断Summary为空。

4610条温度最高66°C、4606个完整检查间隔最大76.8452ms、样本年龄最大0.2945ms，未触发现有保护；四轮EMI区间加权14.269727W。每轮最后判定至结束315.3808–635.0507ms没有连续测温记录，不能宣称全程连续125ms保护。办公/15W仍为用户报告，非限值读回；AboveNormal、50/125ms、样本100ms和80/85°C保持。

三层退出0，无timeout/kill/cancel；DTS关闭成功、EMI无关闭错误，两步准备及四轮Job末态0。12流、文本索引、155项记录资源、29固定输入及18份输出归属通过；14040缓存/93旧证据无变化，新增缓存0。动态q日志41305字节已另存，b52/q为6950/7092文件。8条HIP兼容警告保留，没有资源库/图像加载失败。两项独立结果复核均通过、未关闭问题0/0/0。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/monster-idle-2026-11-29保存output/、analysis.md、结果分析、两项独立复核、执行归属和收尾前10份快照；真实结果位于results\blender-monster-idle-42c8b94b725a4829b1249e172999f49c。本次许可已消费，没有自动重跑、WPR、提交推送或根Plan/Goal重启，CPU控制和产品整体仍Unavailable。

下一件事建议：离线整理正式测算前停止主动操作电脑的提示及逐轮成绩/波动展示，再衔接后续CPU测算；本次三轮不能作为精细收益判断或自动最优选择的充分依据，不据此新增现场运行。以下保留历史状态。

## 最新状态：monster单次无人操作对照已获准（2026-11-29）

用户本次“允许”批准按monster-idle-2026-11-29/run-disclosure.md执行一次UAC、1次额外monster预热＋3次诊断及结束后分析。办公/用户报告15W沿用最近确认，保护保持50ms目标、125ms完整间隔、100ms样本年龄、80/85°C和AboveNormal。批准前13份配置/状态副本已保存，29固定输入重绑仅涉及ProfileLabel，许可true/false；下一件事是通过唯一请求器消费许可并运行，不自动重试。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计；本包保存新产物、审批与后续output/，结果写固定的新blender-monster-idle目录。真实对照尚未完成，CPU产品整体仍Unavailable。以下为批准前历史状态。

## 最新状态：monster单场景诊断准备完成，待单次现场许可（2026-11-29）

固定1次额外monster预热＋3次诊断重复已实现；30秒配置和脚本内部预热保持，Summary为空，旧正式4＋3/三场景入口和旧成绩保留。沿用办公/用户报告15W、AboveNormal、50ms目标、125ms完整检查间隔、100ms样本年龄及80/85°C保护。此次对照用于观察无主动操作时是否仍有明显慢轮，不能单独证明旧第二套操作干扰的因果。

核心501/501、helper21/21、门禁75/75、分析56/56及CLI2/2、文件核验器4/4通过，历史对照定向及三条旧原始成绩核验通过；核心、分析与整包三项独立审查均通过，未关闭问题0/0/0；最终准备核验Passed=true、Issues为空，29固定输入、93旧证据、产物来源和审查摘要匹配；核验时文档副本保存在before-final-status/，原preparation-verification.json不回写。两个实际VerifyOnly入口各29固定/14040缓存匹配、退出0、Executed=false。许可false/false，批准字段与档位字段为空，无本包UAC标记/output/真实结果；没有新实机运行。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计；本轮.tools/blender/monster-idle-2026-11-29保存helper/、新calibration-bin/helper-bin、build/与分析/门禁验证、改前副本及运行清单。核心实现位于.tools/main-measurement-2026-11-20/cpu-calibration。原已完成CPU基准采集结论保留，CPU控制及产品整体仍Unavailable；无提交推送或根Plan/Goal重启。

下一件事：按本包run-disclosure.md批准一次UAC、约4–6分钟不操作电脑的monster对照。结束后比较本次三轮与旧monster，保留慢轮和因果限制；未获本次许可前不启动。以下保留历史状态。

## 最新验证：办公125ms正式4+3已完成（2026-11-29）

本版本新DLL在formal-seven-office125-2026-11-29完成一次正式七轮，21项场景和Summary、温控及执行归属均通过复核。最高68°C、最大已记录完整间隔90.6009ms、最大样本年龄11.2785ms；正式总分均值35.5122样本/分，重复性仍待评估。此结论仅为本次CPU基准采集，不等于连续全程温控、125ms因果证明、CPU控制或产品整体可用。原离线/旧失败记录保留；后续运行不复用已消费许可。下一项评估现有计分重复性。
## 当前修改：办公完整检查间隔125ms（2026-11-29）

按用户要求，BlenderOpenDataCapture的办公模式完整检查间隔现允许<=125ms，超过125ms停止，完整离线487/487、两构建0警告/错误；其他模式仍100ms。样本年龄100ms、目标50ms、80/85°C、AboveNormal、4+3及其他停止/清理保持。这里保存CPU校准源码，新DLL和离线测试在[office-interval-125](../../blender/office-interval-125-2026-11-29/README.md)。旧正式结果保留100ms规则和失败结论，不替换旧包DLL或重跑。以下为历史状态。

## 最新状态：classroom短路径资源加载已验证（2026-11-29）

用户批准后，一次普通权限无渲染检查已完成并消费许可。11个链接库全部加载（含此前失败的officeSupplies.blend），50张FILE图像全部实际解码通过；1张GENERATED及2张VIEWER按清单跳过。本次没有库或图像加载错误。执行段约2.35秒、退出0、两路日志完整，无超时或强杀。21行重复库ID/自动改名及旧Info兼容性警告保留，未保存场景文件。

运行后14051固定输入及96旧证据匹配；b52仍6950文件、q为7090文件（含README），没有新增缓存文件。14份现场相关证据摘要与9份更新前状态副本已保存，原准备记录和披露保留，不回写旧摘要。此次未渲染、未启动launcher/UAC/WPR或显式测温功耗。

classroom本次资源加载阻断已消除；直接加载检查不能替代正式渲染或证明精确路径上限/唯一根因。新校准器短路径接线已完成482/482离线回归，真实完整采集尚未用新DLL验收。下一项准备正式4轮预热+3轮计分，检验七套完整结果、场景日志与正式Summary；CPU仍Unavailable，AboveNormal、50/100ms、80/85°C保持。本次许可不扩展到新运行。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/scene-short-path-2026-11-29保存新校准器、检查包、output/真实结果和收尾报告；q为短缓存，旧r和旧执行包保留。无提交推送或根Plan/Goal重启。以下保留历史状态，旧未授权/未执行文字不代表当前状态。

[本次结果](../../blender/scene-short-path-2026-11-29/analysis.md) · [资源加载记录](../../blender/scene-short-path-2026-11-29/output/probe-result.json) · [独立复核](../../blender/scene-short-path-2026-11-29/execution-review.md) · [执行核验](../../blender/scene-short-path-2026-11-29/execution-verification.json)。

## 最新状态：场景短路径接线和检查包离线完成（2026-11-29）

已将校准器LOCALAPPDATA切到新q，三个场景校验值目录保持、入口子目录整体缩为s；素材字节和内部相对关系不变。新缓存7089项逐项匹配，场景最长280→259字符，报错库268→247，场景入口215，Python源最长244。旧r/b52和已执行记录保留，launcher/Blender本体未改。

定向行为RED后完整Core.Tests482/482，两个Release构建0警告/错误；85项构建输入、6份发布产物一致。新DLL纯文件调用核对三个入口及152项资源匹配。classroom无渲染检查包已准备，Python22/22、门禁25/25；代码与核心检查包独立审查均无遗留问题。14051运行输入固定，实际VerifyOnly通过且Executed=false。

授权仍false/false，没有attempt.marker或真实output。下一步只需按完整清单批准一次普通权限classroom加载与像素解码检查，无需重新确认档位；不渲染、不启动launcher/WPR/UAC、不显式测温功耗。真实库/23张图像是否恢复尚未验证，路径是已处理的优先线索，不能提前认定唯一根因。资源完整后再安排正式4+3；CPU仍Unavailable，AboveNormal、50/100ms和80/85°C保持。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮.tools/blender/scene-short-path-2026-11-29保存源码副本、构建/测试、calibration-bin、检查脚本和披露；q为新资源缓存。无新现场/网络动作，无提交推送或根Plan/Goal重启。以下保留历史状态。

[实施结果](../../blender/scene-short-path-2026-11-29/implementation-report.md) · [完整运行清单](../../blender/scene-short-path-2026-11-29/run-disclosure.md) · [代码审查](../../blender/scene-short-path-2026-11-29/code-review.md) · [检查包审查](../../blender/scene-short-path-2026-11-29/probe-review.md) · [最终准备核验](../../blender/scene-short-path-2026-11-29/preparation-verification.json)。

## 最新状态：AboveNormal本次未超限，下一项场景素材加载（2026-11-29）

本次用户批准的办公15W复测已结束并消费许可，monster/junkshop/classroom均返回采样统计，但classroom仍有素材加载错误，不能认定标准场景完整；4142次测温最高61°C，平均封装功耗14.8894W。采集约209.31秒，4141个完整保护间隔最大86.8901ms，未超过100ms，无未完成尾项。上一轮Normal为108.112ms并提前停止。733条原始/合并窗口事件对应，关键当前调度优先级9；Ready排队36.0694ms，对照上轮59.3297ms，单次差异不独自证明因果。本次单套结果支持保留提高一级的监测线程修改，不代表Windows调度永不超时或历史因果已全部证明。

8条现场命令全退出0，请求器/提升入口/helper均成功，无超时/kill/cancel；Job末态0、DTS关闭成功、EMI无关闭错误，WPR stop成功且准确实例最终空闲。14039项缓存资源及567旧证据无变化，36固定输入在文档更新前匹配；既有launcher日志更新为240588字节，文件数仍6950/7091。82份运行及分析记录摘要与9份收尾前文档副本已保存。

下一项先解决classroom素材库和23张图像加载失败：officeSupplies.blend实际存在且摘要匹配，路径268字符，长路径是优先线索但尚未证实唯一根因。场景完整后再做正式四轮预热加三轮计分；本次诊断Summary已清空，CPU仍Unavailable。50/100ms、80/85°C保持，15W为用户报告设置。单次许可不自动扩展为七轮，不重跑旧包。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本次.tools/blender/safety-priority-2026-11-29保存output/现场记录、analysis/窗口分析及收尾报告；没有进一步修改实现、提交推送或重启根Plan/Goal。以下保留历史快照，旧“待批准/未运行”文字不代表当前状态。

[本次分析](../../blender/safety-priority-2026-11-29/analysis.md) · [温度与场景复核](../../blender/safety-priority-2026-11-29/thermal-review.md) · [调度复核](../../blender/safety-priority-2026-11-29/scheduler-review.md) · [执行核验](../../blender/safety-priority-2026-11-29/execution-verification.json)。

## 最新状态：AboveNormal单次办公15W复测已获准（2026-11-29）

用户本次批准“允许-还是办公15w”，按完整清单执行一次及结束后离线分析，办公/15W为用户报告设置。本次仅采用新DLL的监测线程AboveNormal，原50/100ms、80/85°C和正式4+3保持。批准前副本已保存，唯一请求器即将消费许可并申请一次UAC；实际效果待本次结果，CPU仍Unavailable。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮包.tools/blender/safety-priority-2026-11-29含冻结新产物、单次入口及后续output/analysis，旧包不重跑，不提交推送或重启根Plan/Goal。以下保留历史状态。

## 最新状态：温控线程提高一级已实现，离线通过、待实机验证（2026-11-29）

校准器独立suite监测线程从Normal改为AboveNormal，实现和原实际线程测试断言各一行；启动、检查与该线程清理使用同一线程，进程及Blender优先级不改。50/100ms、80/85°C、办公15W和正式4+3保持。此举针对上一轮Ready后59.3297ms延迟，尚不能保证消除超限，CPU仍Unavailable。

旧实现下定向断言0/1失败，新实现Core.Tests476/476通过；Core.Tests/CpuCalibration Release均0警告/错误。新helper23、门禁89、WPR86、窗口45和入口2共245项通过；helper Release0警告/错误。独立审查规格/质量/整包接线通过，无遗留问题。新DLL在本包calibration-bin及helper-bin，旧包产物不替换。

36项运行输入固定，两实际VerifyOnly各36固定/14039缓存匹配、Executed=false；14份产物、567项保护文件及6份改前副本纳入准备核验。授权false/false、批准档位空，无output、结果或UAC标记；本轮没有新实机/网络。下一步按具体清单批准一次办公15W负载验证与结束后分析，旧许可不复用。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/safety-priority-2026-11-29/保存before-change、build、calibration-bin/helper-bin和新单次File包。没有提交推送、根Plan/Goal重启或继续扩大竞争线程调查。

[修改与验证](../../blender/safety-priority-2026-11-29/closeout.md) · [两行差异](../../blender/safety-priority-2026-11-29/task-1.diff) · [审查](../../blender/safety-priority-2026-11-29/review.md) · [运行清单](../../blender/safety-priority-2026-11-29/run-disclosure.md) · [准备核验](../../blender/safety-priority-2026-11-29/preparation-verification.json)。以下保留历史状态。

## 最新状态：办公诊断101.0956ms间隔超限已确认，三场景未完成（2026-11-28）

用户批准并确认办公15W后，本包单次运行已经结束，许可已消费、无自动重试。采集27.9095秒，459条温度原始值复算匹配，首54/最低49/最高59/末53°C；仅第459次保护间隔101.0956ms超100ms。请求等待42ms、调用实耗100.9915ms，读温0.0374ms；没有触发85°C或300秒取消。本轮无ETL，等待延长的调度/GC根因仍未证，保护阈值保持。

monster内部预热已完成1样本，实际CPU渲染得到阳性证据；正式阶段止于网格更新，junkshop/classroom未见加载，无完整场景成绩。封装区间平均功耗13.916962W，不是15W限值读回。受控进程末态0、DTS关闭成功、EMI无关闭错误；三层退出1，外层无超时或兜底kill。两位独立复核者已交付，渲染报告保留1项Important运行验收阻塞；CPU仍Unavailable。

运行后14039缓存资源、215保护文件变化0；27固定输入、24现场证据和39准备摘要映射通过，10份收尾前文档已备份。仅既有launcher日志1683→31349字节，资源/pyc未新增。15W仍是用户报告设置，助手未切档或改功耗/阈值，CPU仍Unavailable。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮结果在render-office-suite-check-2026-11-28/output/及新的blender-office-suite结果目录；[本次分析](../../blender/render-office-suite-check-2026-11-28/analysis.md) · [时序复核](../../blender/render-office-suite-check-2026-11-28/timing-review.md) · [渲染复核](../../blender/render-office-suite-check-2026-11-28/render-review.md) · [执行证据核验](../../blender/render-office-suite-check-2026-11-28/execution-verification.json)。下一项是[离线准备等待/调度证据方案](../../blender/render-office-suite-check-2026-11-28/next-investigation.md)，不是重跑旧许可。无新WPR/ETL、产品修改、提交推送或根Plan/Goal重启。以下保留执行前状态。

## 最新状态：办公15W单套诊断已获准，启动前核验中（2026-11-28）

用户“允许，确认是办公级 15w”已批准本包一次实际运行，档位规范记录为办公，15W仅为用户确认的设置。批准前authorization/config/prepared三份快照及10份状态文档已保存；当前进行启动前文件核验，随后只通过唯一请求器申请一次UAC，不自动重试。许可消费和实际结果以本包记录为准，尚无渲染完成结论。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本次单套monster/junkshop/classroom继续原50/100ms及80/85°C条件、300秒请求取消；正式4+3保持，CPU仍Unavailable，不切档/改功耗/阈值，不重启根Plan/Goal或提交推送。[批准记录](../../blender/render-office-suite-check-2026-11-28/approval-record.json) · [本包](../../blender/render-office-suite-check-2026-11-28/README.md) · [已批准清单](../../blender/render-office-suite-check-2026-11-28/run-disclosure.md)。以下保留批准前状态。

## 最新状态：办公单套诊断入口与运行包离线审查完成，待批准（2026-11-28）

新增固定单套诊断入口CollectSingleSuiteDiagnosticAsync，复用原初始化、三个场景、温控、EMI与Job清理；原CollectAsync五参数及正式4预热+3计分不变。单套完成保留场景记录、Summary为空，取消或清理失败不能标为完成。476/476离线回归、helper21/21和脚本70/70通过，Release均0警告/0错误，两项独立审查未关闭问题均0/0/0。

本轮新DLL独立保存在[办公诊断包](../../blender/render-office-suite-check-2026-11-28/README.md)的calibration-bin/，旧已执行产物不覆盖。27项运行输入已固定，两个-VerifyOnly及helper新入口纯反射核验通过；[最终完整性结果](../../blender/render-office-suite-check-2026-11-28/preparation-verification.json)。本轮未获实机许可，未启动真实Blender或硬件，CPU仍Unavailable。办公15W为用户报告的设置，助手不切档、不写功耗，不重启根Plan/Goal、不提交推送。修改前源码及本README副本在新包保留。以下为历史状态。

## 最新状态：限时诊断在87°C停止，真实渲染仍未验收（2026-11-28）

用户批准并确认游戏模式后，一次限时诊断已执行并结束，许可已消费、无自动重跑。新校准器实际使用b52和r中的短脚本参数，日志到monster场景读取；没有采样进度或完成统计，完整预热0、计分0。首轮末次87°C触发85°C停测线，60秒取消未触发，不能把本次当成完整渲染或取消分支的现场验收。

53次温度均有效且与原始MSR还原一致；最大完整判定间隔53.0763ms，未超过100ms。最后判定至首轮收尾24.8698ms，不能视为单独kill耗时。日志记录受控进程末态0，DTS关闭成功、EMI未报告关闭错误；温度异常的终止路径来自既有实现，本次没有单独的终止调用记录。请求器/helper退出0、外层无超时或兜底kill，意味着诊断证据写入，不表示Blender自然完成。此次无WPR/ETL，升温原因及历史>100ms根因仍未定位。

运行后、状态文档更新前：14039缓存、44保护文件和25固定输入匹配；r仅新增1683字节launcher日志，b52/pyc未变。7份待更新状态文档先保存在本包before-status-update；旧授权、披露、准备核验和输入清单保持历史，不回写。下一问题是首轮过早温度停止，先离线查现有证据，再提出具体对照；50/100ms、80°C首次起温、85°C停止、4+3与CPU Unavailable均保持。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本次结果保存在.tools/blender/render-short-check-2026-11-28/output/和.tools/blender/results/blender-render-short-536a3927ac7145b7962ba5c21a8f1182/；未修改产品代码、提交推送或重启根Plan/Goal。以下保留准备时及更早历史状态。

[本次分析](../../blender/render-short-check-2026-11-28/analysis.md) · [温控与阶段证据](../../blender/render-short-check-2026-11-28/execution-evidence.json) · [文件复核](../../blender/render-short-check-2026-11-28/file-review.md) · [下一问题](../../blender/render-short-check-2026-11-28/next-step.md)。

## 最新状态：限时温控渲染包准备完成，尚未执行（2026-11-28）

新的独立helper复用本轮冻结DLL及原采集/温控，60秒请求取消，结果强制标为诊断不完整。helper15/15、脚本56/56离线通过，独立审查无未关闭问题；25固定输入、14039缓存、44保护文件匹配。当前授权false/false、档位空，无现场运行。下一步按[完整清单](../../blender/render-short-check-2026-11-28/run-disclosure.md)另批一次，并确认当时档位；原4+3和温控不改，CPU仍Unavailable。详见[准备包](../../blender/render-short-check-2026-11-28/README.md)。以下保留历史快照。

## 最新状态：短脚本缓存已接入校准器，离线验证完成（2026-11-28）

四类子进程环境目录统一改为 `.tools/blender/r/<变量>`；两准备命令成功后、硬件前将唯一有效官方脚本目录规整为 `s`，实际入口与全部资源身份写入trace/manifest。原CacheRoot、结果位置、launcher/b52身份和温控50/100ms、80/85°C、4+3保持。多有效包、缺失/歧义入口或路径冲突会停止。

最终470/470离线回归、两项Release构建0警告/0错误；独立代码审查无未关闭问题。新产物在 `../../blender/short-script-integration-2026-11-28/build/green-final/bin/CpuCalibration/Release/net10.0/`。新缓存脚本入口236字符，旧缓存及已执行包保留。本轮未启动真实Blender或硬件；下一问题是带温控的实际渲染，CPU仍Unavailable。详见[本轮修复与验证](../../blender/short-script-integration-2026-11-28/README.md)和[后续验收](../../blender/short-script-integration-2026-11-28/next-step.md)。以下保留历史快照。

## 最新状态：独立短脚本检查成功到达CPU拒绝，校准器缓存待接线（2026-11-28）

相同本地launcher/helper在新lc2短缓存下已真实打开官方脚本并到达预期CPU名称拒绝；HIP后端警告保留，没有完整渲染或成绩。校准器CacheDirectory仍为.tools/blender，本次没有修改或重建它；下一步需将短脚本布局接入准备、实际运行及manifest。详见[结果与下一步](../../blender/launcher-script-short-check-2026-11-28/analysis.md)。本次许可已消费，不重跑旧包。以下为此前阶段快照。

## Blender短副本接线离线完成（2026-11-28）

新校准器默认使用独立本地launcher 3.3.0+b52.1，benchmark显式选择.tools/b52/blender.exe，固定身份/路径与manifest一致，异常时拒绝而不回退。Go8项顶层/15子用例、C#465/465通过，两项Release构建0警告/0错误；Go/C#独立审查均0/0/0。详见[实施与最终证据](../../blender/short-copy-integration-2026-11-28/implementation-report.md)。

新产物在.tools/blender/local-launcher-b52及short-copy-integration-2026-11-28/build/green/bin/CpuCalibration/Release/net10.0；旧已执行包未替换。本轮没有真实launcher/Blender、WPR、UAC或硬件运行，没有新成绩，历史温控根因未解，CPU仍Unavailable。50/100ms、85°C、4+3保留。下一问题为新的最小实机接线验证，须另行具体披露批准。以下保留历史快照。

## 短副本接入接口已查清（尚未实施，2026-11-28）

官方3.3.0源码没有自定义EXE参数；现有短副本不会被当前launcher自动采用。本轮仅完成接口调查和待实施补丁，原版launcher及校准器运行逻辑未改，未构建或测试。下一步需取得工程内Go工具链/依赖下载与离线构建许可后实施独立本地launcher入口，再接线校准器。详见[方案与证据](../../blender/short-copy-integration-2026-11-28/README.md)。没有新Blender/WPR/硬件运行，温控与4+3不变，CPU仍Unavailable。以下保留历史记录。

## 游戏模式单次诊断已结束（2026-11-28）

用户已批准并确认游戏模式。本次首轮预热测到 86°C，触发 85°C 停止；38 次测温有效，最大判定间隔 51.6744 ms，未复现 >100 ms，完整预热 0、计分 0。WPR 保存并停止成功，但新 ETL 仅有文件头/元数据可见，没有有效调度证据，仍需排查采集/读取链路。新校准器的旧目录阻断已排除，历史温控根因未定位，正式 CPU 测算仍为 Unavailable；许可已消费、不自动重跑。

[本次分析与证据](../../blender/scheduler-diagnostics-2026-11-27/blender-diag-dbc4580c-4248-4f84-8984-55a4f4340e1c/analysis.md)。启动器使用本地资源但仍联网获取官方元数据；本轮阈值和采集器源码未改。以下是批准前与历史快照。

## Blender + WPR 调度诊断运行结束（2026-11-27）

本次“办公”档位诊断已结束，单次管理员许可已消费。WPR 成功保存调度记录；Blender 在首轮预热中因隔离 `PATH` 找不到 Windows PowerShell，无法执行官方脚本的 CPU 拓扑查询。完整预热 0、计分 0，没有有效成绩。

287 次测温均有效，最高 62°C，最大检查间隔 77.4311 ms，未触发 100 ms / 85°C 保护。第 197 次检查中的线程就绪排队为 28.266 ms；第 199 次为 35.829 ms，是 277 组严格配对样本中最长的排队。本次没有复现此前约 122/130 ms 超限，正式 CPU 扫描仍为 `Unavailable`。

下一步先离线补齐诊断子进程的 Windows PowerShell 路径，并限制 ETL 导出范围；下次实机需另行披露和批准。温控门槛和四轮预热、三轮计分规则不变。

[本次分析](../../blender/scheduler-diagnostics-2026-11-26/blender-diag-ec5e272da687417a844bf52505438b5f/analysis.md) · [核验记录](../../blender/scheduler-diagnostics-2026-11-26/blender-diag-ec5e272da687417a844bf52505438b5f/verification.json) · [授权消费记录](../../blender/scheduler-diagnostics-2026-11-26/blender-diag-ec5e272da687417a844bf52505438b5f/authorization-consumption.json)

以下保留此前记录；各处的准备和批准状态是当时的快照。

## WPR 实际路径观察：容量受控方案已备好，待批准（2026-11-26）

上次观察在 WPR 启动前停止；没有取得实际临时路径。两份 ProcMon PML 当时共约 17.1 GiB，已按用户明确要求删除，删除前没有读取内容。新的一次观察材料已放在 D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\blender\wpr-path-check-2026-11-26\runs\observe-7313dc4e4c21483db22b74715bfca467。

新方案从 ProcMon 4.13 内嵌帮助中找到 128 MB 环形历史限制：采集期间不写命名 PML 文件，设置 `Drop Filtered Events`，只留 `.etl`/`.ETL` 文件事件和两个边界文件；停止后只导出一份 PML。静态帮助没有验证实际运行效果；最终文件仍会核对大小，128 MB 是内存事件历史上限，不是磁盘配额。若 WPR 用其他扩展名、边界缺失或历史被覆盖，结果记为不确定。

本次新 RunId=7313dc4e-4c21-483d-b22b-74715bfca467，唯一 instance=XRXquoGpCFj9rMO4u8meGqYFmYUuZZsfXd8RQOqa_2I。39 项外部和本地输入已固定摘要；当前没有授权文件或启动标记，PowerShell、ProcMon、WPR 和 UAC 均未启动。下一步是先取得对这份新清单的一次性明确批准，再做短观察；不运行 CPU 负载或硬件探针。

清单与参数：
[本次完整清单](../../blender/wpr-path-check-2026-11-26/runs/observe-7313dc4e4c21483db22b74715bfca467/run-disclosure.md) · [上次中止记录](../../blender/wpr-path-check-2026-11-26/runs/observe-46b5beaa359145d3a2cce5c59caf32b9/README.md)

以下保留上次中止结果与更早记录。

## WPR 实际路径观察准备（2026-11-26）

已找到工程内已有微软ProcMon 4.13，EXE与历史官方ZIP逐字节一致，无需下载。新的单次WPR脚本仅替换身份/输出目录；通过ProcMon现成可见界面保存WPR启动前至stop保存后的文件事件，准备与定向复核已通过，当前无未关闭问题。34项运行输入已固定，373项历史证据核对未变。

当前没有本次许可或启动标记，未运行任何程序、当前签名核验、宿主查询、构建/测试、WPR、硬件或新负载。ProcMon上次曾在退出后留下驱动/设置，需重启和专项清理；本次清单已明确系统写入、元数据采集及可能重启，旧许可不沿用。下一步按完整清单申请一次短观察，通常两次UAC。WPR实际路径和122ms原因均未确定，100ms/85°C及CPU Unavailable不变。

[本次准备与完整清单](../../blender/wpr-path-check-2026-11-26/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次新目录为.tools/blender/wpr-path-check-2026-11-26/。以下保留此前原文。

## WPR 实际路径取证方法核查（2026-11-26）

离线核查建议下一步优先准备微软Process Monitor，直接观察WPR从start到stop/保存结束的文件操作。当前getter空串/QueryXML不构成实际目录证据，已有调度profile没有启用FileIO；有限ETL字节搜索没有找到临时ETL路径字面量，但未做完整语义解码，不能据此排除其它元数据或工程外写入。

方法与边界已完成独立复核，无Critical/Important/Minor。本轮仅阅读文件、现有ETL原始字节和微软官方资料，没有下载程序、改代码、运行本机进程、构建/测试、WPR/COM、管理员或新负载/硬件。下一步先固定官方工具包、核对保存/退出/分析方式并准备完整清单，再单独申请现场短观察；当前没有新实机许可。100ms/85°C、50ms目标、四预热三计分及CPU Unavailable不变，122ms原因未定位。

[方法比较、证据及后续](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/path-evidence-audit/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次新增调查位于temporary-directory-check/path-evidence-audit/。以下保留此前阶段记录。

## WPR 直接接口实机观测：调用成功，目录仍为空（2026-11-26）

本次获准的一次管理员短观测已结束，许可已消费，无自动重跑。工程.NET10.0.15下直接IControlManager创建、两次目录getter、QueryXML和释放均成功；两次目录值都为空字符串，XML返回本次会话配置。类型库调用错误此次未再出现，但没有获得实际临时目录，不能把接口成功当作目录守卫通过。

两条准确会话的QPC查询成功。WPR原始status字节仍在中文路径前截短；一次start、一次stop，末尾同一instance明确未在记录。18份原始/派生输出一致，29项获准输入与331条历史保护记录在运行后核对未变，独立结果复核已通过，无Critical/Important/Minor。收尾仅为工具README追加实机说明，其余输入/保护记录未改。capture.etl保留未回放，没有等待/受控GC样本、Blender、硬件或官方服务访问。

下一步先离线核对能证明实际临时文件位置的证据途径；当前没有新实机许可。122ms原因未定位，100ms/85°C、50ms目标、四预热三计分及CPU正式扫描Unavailable不变。[结果、证据与后续](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-9ac4c7fcc1b74450b1a9bf3018e8c405/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次证据在temporary-directory-check/runs/。以下保留准备状态及更早历史。

## WPR 直接接口短观测准备完成（2026-11-26）

已为直接IControlManager版创建新的单次RunId/instance和独立工程输出目录，复用原短观测脚本，仅重绑身份/目录及新版DLL。29项运行输入已固定；新版DLL及配套文件匹配已测试产物，331条保护记录核对一致。独立准备审查通过（0 Critical/Important/Minor），没有本次授权或启动标记。

本轮只做文件准备和核对，未启动PowerShell、WPR、真实COM/QUERY、ETL回放、Blender或硬件，未重复构建/测试。未来PowerShell语法解析仍在获准执行后、UAC前完成；Windows工程外系统记录及WPR真实临时位置未知已列入清单。getter返回不证明物理写入位置，122ms原因未定位；100ms/85°C、50ms目标、四预热三计分与CPU正式扫描Unavailable不变。

[本次准备与核验](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-9ac4c7fcc1b74450b1a9bf3018e8c405/README.md) · [完整待批准清单](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-9ac4c7fcc1b74450b1a9bf3018e8c405/run-disclosure.md)。下一步按清单申请一次无负载管理员短观测。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次新增文件位于temporary-directory-check/runs/。[独立准备审查](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-9ac4c7fcc1b74450b1a9bf3018e8c405/preparation-review.md)已完成。以下保留此前记录及执行偏差。

## WPR 直接接口替换（离线实现，2026-11-26）

独立目录观测器已改为准确请求IControlManager，直接调用已核对的getter/QueryXML及Release；成功读取保留原始HRESULT，中文、空串与嵌入NUL按BSTR原文保存，失败仍保留部分结果并清理。命令和getter前→QueryXML(true)→getter后顺序不变，actualWriteLocationVerified始终false。

新增10项底层替身用例，独立工具完整离线套件17/17通过；工具与测试两个Release构建均0警告/0错误，任务与最终整体独立审查均通过（0 Critical/Important/Minor）。测试实际走生产虚表调用，但接口、初始化和工厂全部为替身；未运行真实WPR/COM、UAC、Blender或硬件。允许改动的工具源码及README之外，313条保护记录已核对未变，新产物存入本轮构建日志目录，未覆盖旧bin或执行快照。

真实接口成功、getter持久状态和物理目录仍待验证，122ms原因未定位；100ms/85°C、50ms目标、四预热三计分与CPU正式扫描Unavailable不变。下一步准备新版的一次短观测清单，披露后另行批准；旧许可不能复用。

[实施计划](../../../docs/superpowers/plans/2026-11-26-wpr-direct-interface.md) · [测试与实施](../../../.superpowers/sdd/2026-11-26-wpr-direct-interface/task-1-report.md) · [核验](../../../.superpowers/sdd/2026-11-26-wpr-direct-interface/controller-verification.json)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本轮只改temporary-directory-check/tool/及相关文档。

执行偏差：任务审查代理读取专用简报前误用4次工作区外PowerShell只读意图调用，含一次git status；已停止，附带系统/索引写入未审计。实现阶段仍仅工程dotnet离线验证，详见[偏差记录](../../../.superpowers/sdd/2026-11-26-wpr-direct-interface/execution-deviation.md)。

[最终整体审查](../../../.superpowers/sdd/2026-11-26-wpr-direct-interface/final-review.md)已完成；结论仅覆盖本轮离线替换。

以下保留此前记录。

## WPR 直接接口离线核查（2026-11-26）

已找到不依赖调用端IDispatch自动化分派的直接IControlManager路线。微软契约、两份第三方声明及本机DLL的IID映射→虚表→QueryXML标识/BSTR目录getter相互对应，目标槽14/18已有静态依据；未取得匹配版本官方头文件，不宣称全库或运行行为已验证。

本机getter正常路径复制当前对象字段；字段装载、QueryXML刷新与真实写入位置仍未知。下一步仅替换独立观测器调用层并做离线测试，再另批短观测。当前没有改源码、运行程序/COM/WPR或新现场许可，122ms原因未定位，100ms/85°C与CPU正式扫描Unavailable不变。

[接口核查、来源与边界](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/direct-interface-audit/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划。此次新材料位于temporary-directory-check/direct-interface-audit/。

[新增证据独立定向复核](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/direct-interface-audit/abi-followup-review.md)已通过，无未关闭问题；这不代表真实调用或目录验证通过。

以下保留此前记录。

## WPR 内部目录观测实机结果：类型库调用失败（2026-11-26）

本次获准的一次管理员短诊断已结束，许可已消费，无自动重跑。工程.NET10.0.15成功QUERY两条准确会话的QPC时钟；COM对象创建/释放成功，但两次目录读取和QueryXML均报0x8002801D TYPE_E_LIBNOTREGISTERED，未取得内部目录。原始status输出仍在首个中文字符前停止，不能据此判断真实写入位置。

一次start、一次stop成功，最终status不在记录；18份原始流与派生文本对应，29项批准输入和238项历史保护记录未变，capture.etl保留未回放。独立结果复核已完成，无Critical/Important；一项准备清单标题提示已补齐。本轮无等待/GC样本、Blender或硬件，没有注册系统组件、改源码或重跑构建/测试。下一步先离线评估无需类型库注册的最小接口调用，并核实准确ABI；当前没有新实机许可。100ms/85°C、50ms、四预热三计分和CPU正式扫描Unavailable不变，122ms原因未定位。

[本次结果与证据](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-600b31bb09214891b41106b0aa2757ce/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次材料位于temporary-directory-check/runs/。

以下保留运行前及更早记录。

## WPR 内部目录观测准备完成（2026-11-26）

独立工程.NET观测器已完成：标准IDispatch依次读取目录、QueryXML(true)、再读目录，保留原始值/调用边界/异常，actualWriteLocationVerified始终false；getter持久语义仍未知，不能作为目录守卫。7/7纯替身测试、工具/测试两项零警告/错误Release构建通过，完整独立审查无Critical/Important，两项文档/计数问题已校正。

新单次脚本保存stdout/stderr原始.bin及明确UTF8派生文本，只观察本次准确instance并清理，无等待/GC样本、ETL回放、Blender或硬件。29项运行输入已固定，238项历史保护记录和17项源码/产物摘要一致。当前未执行真实COM/WPR、PowerShell语法解析或UAC，没有新实机许可；下一步按完整清单申请一次无负载短诊断。100ms/85°C、50ms、四预热三计分与CPU正式扫描Unavailable不变，122ms原因仍未定位。

[准备、限制与运行清单](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；新工具位于.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/。

以下保留此前记录。

## WPR 临时目录差异：离线调查已缩小范围（2026-11-26）

完整目录进入标准ArgumentList；本工程未发现引号拼接、空格分割或正则截短。两次返回均止于首个中文字符前。旧PowerShell7.4+原生stdout直接重定向的契约、已核对程序身份和同一短路径，削弱了新StreamReader独自造成此现象的解释。本机WPR的Temp Folder格式串经窄字符vfprintf输出，是优先验证的字符转换线索；现场locale、内部目录值和物理写入位置仍未知，不能认定只是显示问题。

本次脚本静态调查已独立完成；主线程补充官方文档、匹配运行时源码和WPR文件字节证据，综合结论已通过独立定向复核，未发现需要修正的问题；这不代表故障已定位或修复。下一步先离线准备按准确instance读取WPR内部临时目录的最小检查，并保留原始输出字节；须先核清getter是否读取目标持久状态，再准备执行清单另批。当前没有实施改动或新的运行许可。

本轮仅文件/公开资料核对与文档更新，没有启动本机程序、构建/测试、WPR、QUERY、ETL重放、Blender、硬件或UAC。原脚本与实机证据保留；100ms/85°C、50ms目标、四预热三计分和CPU正式扫描Unavailable不变，122ms根因仍未定位。[调查结论与证据](../../blender/scheduler-diagnostics-2026-11-26/temporary-directory-audit/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本轮调查在temporary-directory-audit/。

以下保留此前阶段记录，当前范围以上述说明为准。

## 工程运行时调度检查结果：时钟通过，等待样本未执行（2026-11-26）

本次获准的一次无Blender、无硬件管理员诊断已经结束，许可已消费，没有自动重跑。工程.NET10.0.15成功读回本次系统/CLR两条会话的QPC时钟；WPR返回的Temp Folder仍仅到工程父目录，与指定临时目录不一致，因此按约定跳过15次等待及受控GC样本。真实写入位置和目录差异原因尚未证明，完整调度关联未验收。

本次会话stop成功、停止后状态明确未记录；ETL已导出15256条记录，文件摘要和计数一致，所存丢失报告为0。39项获准输入、162项历史证据核对未变。主线程核验及独立结果复核已完成，未发现重要问题；导出文字提示的中文路径乱码已如实注明，结构化参数与文件摘要正确。本轮未运行Blender或硬件，也未重复构建/测试。

下一步先离线查清WPR临时目录参数与返回语义，再决定后续验证。122ms根因仍未定位；100ms/85°C、50ms目标、四预热三计分和CPU正式扫描Unavailable不变。当前没有下一次实机许可。[本次结果、限制和证据](../../blender/scheduler-diagnostics-2026-11-26/runtime-check/runs/check-6f2117c621f44b3bb6e4afe8d029ac14/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次材料在runtime-check/runs/。

以下保留运行前及更早的历史记录，许可和执行状态以上述结果为准。

## 工程运行时调度工具链检查（离线准备与审查完成，2026-11-26）

已复用已有等待样本、WPR配置、只读时钟查询器和TraceEvent导出器，准备工程.NET10.0.15下的一次无Blender、无硬件检查。新增薄入口3/3纯替身测试通过，工具和测试两个Release构建均0警告/0错误。完整独立审查发现的1项请求器日志/子进程收尾问题已修正并通过定向复审，当前无未关闭的实现问题。

单次脚本使用唯一instance、准确返回的两条会话名称和只读QUERY；查询/时钟或临时目录不匹配时跳过样本，保留证据并清理本次已启动会话。39项运行输入、18项新源码/产物及162项历史证据已核对；本轮没有PowerShell/WPR、真实QUERY/等待/GC、新ETL回放、Blender、硬件或UAC。PowerShell实际语法解析及现场行为仍未执行，未来请求器会在UAC前先解析脚本。

当前没有新实机许可或启动标记；下一步申请一次按[完整清单](../../blender/scheduler-diagnostics-2026-11-26/runtime-check/runs/check-6f2117c621f44b3bb6e4afe8d029ac14/run-disclosure.md)执行的无负载管理员诊断，包含已披露的Windows系统记录可能性。122ms根因未定位，100ms/85°C、四预热三计分和正式CPU扫描Unavailable不变。已有454/454是上轮产品离线结果，本轮未重复运行。[最终核验](../../../.superpowers/sdd/2026-11-26-runtime-scheduler-check/controller-verification.json)。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划；新工具位于.tools/blender/scheduler-diagnostics-2026-11-26/runtime-check/。以下保留此前记录。

## 等待身份与会话时钟记录（离线实现与审查已完成，2026-11-26）

已补齐采集进程/runtime/单调时钟来源、每轮专用安全线程OS TID，以及实际WaitOne整数参数、调用前后时间、返回值和异常。未调用、提前取消、返回后取消分别保留真实空值/调用事实；manifest和结束后文本日志同步输出。

新增诊断专用 --query-etw-session-clocks 入口：按调用者提供的两条准确会话名只读QUERY，记录时钟原始值、身份、返回码和查询边界；失败缓冲区不解码，未知或非QPC不算通过，不自动重试或控制会话。后续包装器仍需提供刚启动的拥有会话名；查询工具本身不证明会话归属，也不代表现场返回能力已验证。

新增16项离线用例，最终完整套件454/454（69项Blender、9项ETW查询），Tests/CpuCalibration两个Release构建均0警告/0错误。两项任务及最终整体独立审查均通过，未发现需修正的实现问题。未运行真实会话查询、WPR、新ETL回放、Blender、硬件、负载或UAC。100ms/85°C、50ms目标、四预热三计分和CPU正式扫描Unavailable不变，122ms根因仍未定位。

执行偏差：Task1代理读取简报前有一次未经当次批准的工作区外cmd只读尝试，格式错误退出1；其后停止shell，构建/测试只用工程内dotnet。附带系统写入未审计，详情见实施记录。

[计划与当前进度](../../../docs/superpowers/plans/2026-11-26-blender-wait-identity-clock.md) · [源码/产物/历史核验](../../build-environment/logs/blender-wait-identity-clock-2026-11-26/controller/verification.json) · [最终独立审查](../../../.superpowers/sdd/2026-11-26-blender-wait-identity-clock/final-review.md) · [执行记录](../../../.superpowers/sdd/2026-11-26-blender-wait-identity-clock/task-1-report.md)。下一步准备工程运行时的无Blender、无硬件工具链检查清单，核实真实查询和记录关联；执行前仍需披露并另行批准。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。以下保留本轮之前记录。

### 只读会话时钟查询入口

独立校准CLI识别以下精确位置参数；这不是获准执行的命令清单：

```text
--query-etw-session-clocks --run-id <GUID> --system-session <本次完整系统会话名> --clr-session <本次完整CLR会话名>
```

仅向stdout输出两条查询JSON，错误参数退出2；查询失败、返回结构/名称异常或时钟不是明确QPC时退出1；两条均符合才退出0。查询使用ControlTraceW的QUERY，不枚举/启停会话、不重试、不进入跑分。包装器负责绑定本次拥有会话、捕获输出及工作目录/环境；该包装器尚待准备，现场原生查询也尚未验证。

## 调度日志语义复核（2026-11-26）

第8组原始状态字节为7，库名Unknown与微软旧CSwitch文档的DeferredReady命名不同；不能据此认定日志损坏，也未证明v5完整语义，原0.018ms仍保留未知。第3组CPU标签差异在旧投影中同样存在，原因未定。合并文件明确为QPC，原两个采集会话仍缺实际时钟读回。

下一步是给正式采集器补齐OS线程身份、实际WaitOne整数参数及调用边界，并给诊断包装器准备按准确会话名只读查询时钟；先离线实现和验证，再披露并申请现场工具链检查。本轮仅文件/公开资料核查与文档更新，没有改代码或运行程序、构建/测试、WPR、Blender、硬件或UAC。100ms/85°C、四预热三计分与CPU正式扫描Unavailable不变；旧单次许可已消费。

[调查结论、原始字节及下一步记录要求](../../blender/scheduler-diagnostics-2026-11-26/event-semantics-audit/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。以下保留此前记录。

## TraceEvent 旧日志导出完成，关联部分通过（2026-11-26）

独立只读导出器固定TraceEvent4.0.2，11/11离线测试和两个零警告/错误Release构建完成。一次普通权限旧ETL回放退出0，170400条事件完整导出，原文件摘要未变；121份受保护历史文件、13份源码/已测试产物核对一致。没有新采集、Blender、硬件或管理员操作。

15组已知等待均对应唯一CLR起止及同一运行时实例；14组CSwitch/Ready顺序可连续分段，进一步核对CPU标签后13组一致。第3组CPU标签与切换时序有疑点，第8组0.018ms保留未知；原collector时钟来源未独立证明，不能称整个诊断链通过或122ms故障已解决。下一步先离线核清事件/时钟语义，并准备正式测温线程的OS线程编号及实际等待参数记录，再披露有目的的现场诊断。100ms/85°C、四预热三计分及正式CPU扫描Unavailable不变。

独立整体复核通过，无Critical/Important；一项已有文件越界测试的覆盖改进作为非阻塞待办保留。

[回放结果、逐段证据与限制](../../blender/scheduler-diagnostics-2026-11-26/traceevent-exporter/results/replay-589d68d067474b1cbf51076f38a4a710/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。以下保留历史记录。

## 调度 ETL 解码方案评估（2026-11-26）

已完成微软 TraceEvent/PerfView 4.0.2 源码对照，推荐 TraceEvent 加极小只读入口，直接处理保存的 ETL。专用模板与本次 CSwitch v5、Thread v3、CLR 等待载荷长度相符；库会修正部分线程身份，必须保留精确整数时间并区别原始头与解码字段。源码/长度核对不等于实际解码通过。

下一步准备固定包及依赖、只读导出器和完整运行清单，预期普通权限验证旧日志，无需重跑 Blender。本轮只研究文件和官方资料，没有下载工具包、实现、构建/测试、启动程序、提权或新采集。历史 122ms 延迟仍未定位，WPR 实际临时路径等缺口仍保留；100ms/85°C、四预热三计分与正式 CPU 扫描 Unavailable 不变。[结论与证据](../../blender/scheduler-diagnostics-2026-11-26/decoder-evaluation/README.md)。

综合报告独立定向复核完成，未发现需修正的问题；原始证据与受保护源码摘要核对未变。

工程为 WinUI 3/C# 性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划。以下保留此前阶段记录。

## 调度工具链预检结果：部分通过（2026-11-26）

本次获准的一次无Blender、无硬件管理员预检已经结束，许可已消费，没有自动重跑。WPR会话关闭，记录未报告事件丢失；两份XML和NDJSON各170400条。独立结果复核完成，未发现Critical/Important问题；一项XML换行归一化说明已补齐并由主线程用原始字节核验。15次已知等待均对应到同OS线程的CLR事件头，受控GC阶段可读；但57691条CSwitch v5和44条CLR等待载荷仍为二进制，Thread v3生命周期4240条解析错误，完整调度分析链未通过。

现有ETL已保留，下一步先评估成熟解码工具读取这份文件，解决Waiting/Ready/Running关联；不先重跑Blender。PowerShell运行时10.0.14不代表工程10.0.15验证，原采集器OS线程身份与精确请求值仍待处理。WPR临时目录显示只到工程父目录，实际路径行为未确认，不宣称工程外零写入。100ms/85°C、四预热三计分与正式CPU扫描Unavailable不变。[结果与核验](../../blender/scheduler-diagnostics-2026-11-26/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。本轮运行已披露的预检及文件分析，未改产品/采集器源码，未提交或推送。

以下保留此前阶段记录。

## Blender 温控长等待调查（2026-11-26）

已复算末次正等待请求为28–42ms，记录的等待及恢复区间为122.3019ms，至少多出80.3019ms；这不是精确内核等待耗时。100ms来自2026-11-21的软件验收政策，未由本机最坏时序或完整热预算标定。Windows到期唤醒不保证线程立即运行，当前证据仍不足以区分等待、Ready排队、GC或DPC/ISR。

综合调查及独立复核已完成，未发现需修正的问题；这不代表延迟已定位或修复。现有100ms/85°C和七轮规则不变，正式CPU扫描仍Unavailable。下一步先准备系统调度诊断的采集与分析链，再披露并申请一次有目的的受控诊断；当前没有新的实机许可。本轮仅阅读源码/既有证据/官方资料、复算和更新文档，没有运行本机程序、构建/测试、硬件、负载或UAC。[详细结论与证据](../../blender/temperature-gap-investigation-2026-11-26/wait-contract-audit/README.md)。

工程为WinUI 3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划。以下保留此前阶段记录。

## Blender 专用测温线程版实机结果（2026-11-26）

本次获准管理员采集于北京时间02:42:50.277–02:45:14.233结束，约143.956612秒。第1轮预热因温控检查间隔122.4376ms超过100ms停止；完整预热0、计分0、capture_incomplete、summary=null。2798/2798温度样本有效，首55°C、末50°C、最高63°C。等待开始至返回122.3019ms，DTS调用0.0462ms；专用普通优先级线程仍出现超限等待，底层原因未确定，不能由单次运行比较新旧方案好坏。

受控Job活动进程数记录均为0，DTS关闭成功、EMI无关闭错误；许可已消费，没有自动重跑。6份原始流和manifest/log摘要一致，23项获准输入与31份此前实机证据未变；独立证据复核通过，未发现问题。100ms/85°C与七轮规则未改，正式CPU扫描仍Unavailable。只读核对现有等待计算未主动请求超过50ms；记录区间包含等待前后处理及恢复，底层原因仍未知。下一步先离线审查100ms要求的依据和Windows等待机制，再决定改动；当前无新实机许可。[结果与时序分析](../../blender/results/blender-cpu-reference-f8d55fa98a524f81a5e7d570016cf577/README.md) · [授权与退出](../../blender/results/launch-ae623042c1834668915c2b647b2870cc/README.md)。

工程为WinUI 3/C#性能测算伴随模块；src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。以下保留此前阶段记录。

# CPU 短负载与温控接线

## Blender 专用测温线程（离线实现，2026-11-26）

每轮完整采集现由一个普通优先级专用线程执行：启动前/后检查、周期测温、失败时发起Job终止与本轮清理保持串行；外层等待线程退出后才关闭DTS/EMI或写证据。同步可取消等待沿用50ms目标节拍，合并漏拍并保留检查期间新到期拍；100ms检查/样本年龄、85°C停止线和四预热三计分不变。新文本日志使用“等待返回”，原始字段和取消时空值语义保留。

新增10项离线用例；最终438/438（62项Blender），Tests/CpuCalibration两项Release构建均0警告/0错误。主线程复核源码/产物匹配，31份实机证据、7份旧产物和5份外围接口文件未变。任务与最终整体独立审查均通过，未发现需修正的问题。该版本尚未实机验证，不能据模拟测试认定上次延迟已经修复；正式CPU扫描仍为Unavailable。

本轮仅运行工程内dotnet的离线构建/替身测试，未启动Blender、负载、硬件或管理员进程；未提交/推送。新版[一次实机运行清单](../../blender/dedicated-worker-run-disclosure-2026-11-26.md)与[启动脚本/输入记录](../../blender/results/launch-ae623042c1834668915c2b647b2870cc/README.md)已准备，20项输入和两脚本核对一致；准备材料已通过独立复核，未发现问题，尚无新许可，未启动PowerShell/UAC或真实采集。拟沿用用户提供的“办公”标签，完整四预热三计分约20–25分钟（可能更长或提前保护停止）；审批前只做文件准备。[实施计划](../../../docs/superpowers/plans/2026-11-26-blender-dedicated-safety-worker.md) · [核验记录](../../build-environment/logs/blender-dedicated-safety-worker-2026-11-26/controller/verification.json) · [最终审查](../../../.superpowers/sdd/2026-11-26-blender-dedicated-safety-worker/final-review.md)。

## Blender 测温等待策略离线评估（2026-11-26）

已完成源码、本地 .NET API 说明和独立审查。推荐候选是每轮由一个普通优先级专用线程同步执行完整 RunSuite，使用可取消的同步等待；启动前/后检查、测温、失败时发起 Job 终止和 finally 保持同一执行流。外层确认线程退出后才能关闭 DTS/EMI 或写证据。50ms 目标节拍的起点、漏拍合并及读取在途取消的验收已明确。

该方案可移除逐次测温对异步计时/续体恢复的依赖，但尚未实施或证明能改善本机延迟，也没有确定上次空档的底层原因。100ms/85°C、四轮预热/三轮计分不变，CPU 正式扫描仍为 Unavailable；本轮仅文件阅读与文档更新，没有运行程序、构建/测试、硬件或新实机采集。下一步是按此边界做离线实现和模拟测试，再准备另行授权的实机验证。[方案与验收](../../blender/temperature-gap-investigation-2026-11-26/wait-strategy-review.md) · [独立审查](../../blender/temperature-gap-investigation-2026-11-26/wait-strategy-independent-review.md)。

## Blender 等待记录版实机结果（2026-11-26）

本次获准管理员采集于北京时间01:12:34.420–01:21:58.314结束，约563.894秒；3轮预热完成，第4轮检查间隔超限停止，计分0，capture_incomplete、summary=null。温度11164/11164有效，首条54°C、最高60°C、末条35°C；所有受控Job活动进程记录为0，DTS关闭成功、EMI无关闭错误。许可已消费，没有自动重跑。

新增记录确认触发时实际间隔103.0994ms，其中等待开始到await返回为103.0112ms，当前DTS调用0.0296ms、样本年龄0.0304ms。长空档位于等待/续体恢复区间，不能据此区分定时器、线程池、GC或Windows调度。11164条时序与读数/文本对应，12份raw streams及manifest/log摘要一致，20项获准输入未变；独立复核通过，未发现需修正的问题；31份受保护原始证据核对未变。

100ms/85°C与七轮规则未改，正式CPU扫描仍为Unavailable。下一步先离线评估怎样让温控检查更及时地恢复，再确定最小改动；没有新的实机许可。[本次结果](../../blender/results/blender-cpu-reference-234036ae1657419fb7cfd258e58cc87d/README.md) · [时序分解](../../blender/results/blender-cpu-reference-234036ae1657419fb7cfd258e58cc87d/timing-analysis.json) · [授权与退出](../../blender/results/launch-8a6c1db51a034858915030623d6bb452/README.md)。

## Blender 温控等待记录（离线实现，2026-11-26）

已补齐等待开始、await返回及实际安全判定now的单调时间记录，并按1起始温度索引关联原始读数。初始/启动后检查没有等待时字段为空；取消等待或供电失败未到达的阶段也为空。原始记录保存在manifest，文本日志在采集结束后显示对应序号、时间和时钟频率。await返回是续体观察时间，不代表定时器真实触发点。

新增5项离线用例，覆盖实际挂起后正常周期再等待130ms、快速DTS读取下100ms允许/101ms拒绝（含读取与判定开销）、失败记录及JSON/文本输出。完整离线套件428/428（52项Blender），Tests/CpuCalibration两项Release构建均0警告/0错误；任务与最终独立审查均通过。100ms/85°C规则、四轮预热/三轮计分不变，未运行新实机负载或硬件，正式CPU扫描仍为Unavailable。

这一步补齐诊断证据，尚未定位或修复上次实机延迟，也未完成七轮验证。新的实机运行仍需披露并单独授权。[实施计划](../../../docs/superpowers/plans/2026-11-26-blender-temperature-wait-timing.md) · [核验记录](../../build-environment/logs/blender-temperature-wait-timing-2026-11-26/controller/verification.json) · [调查与记录说明](../../blender/temperature-gap-investigation-2026-11-26/README.md)。

## 最新实机状态：测温间隔保护停止

本次获准管理员运行约6分24秒，完成2轮预热，第三轮因温控检查间隔超限停止；计分0，capture_incomplete、summary=null。5.2.0 LTS实际JSON已成功解析。7430/7430条温度样本有效，首条49°C、最高59°C；最后两次读取起点差130.311ms，末次调用0.030ms、读数36°C。精确判定now未单独留档，延迟来源尚未确定。受控Job活动进程数归零，DTS/EMI清理无错误；10份原始流及统计经两方复核一致，15项获准输入摘要未变。许可已消费，没有自动重跑。 现有100ms/85°C门槛未改，正式CPU扫描仍为Unavailable；先离线审查采样调度。见[本次核验](../../blender/results/blender-cpu-reference-651f0ba8aac6417194505827ba9bdec2/README.md)。

以下保留此前阶段记录。

## 最新短路径实机结果（2026-11-25）

已获准的一次管理员尝试得到 monster/junkshop/classroom 三场景 CPU JSON；实际版本为 5.2.0 LTS，解析器原只接受 5.2.0，故首轮被拒绝，完整预热接受0、计分0、summary=null。首温40°C、最高48°C，3,669条温度样本有效，整轮 EMI 平均14.770 W（含加载和CLI内部预热）；进程排空及DTS/EMI关闭记录无错。原始文件已由主线程和子代理独立复核，见[本次结果](../../blender/results/blender-cpu-reference-2ac1527bae5a4fca85967db493a8e012/README.md)。

许可已消费，不自动重跑；真实JSON离线兼容修复及423/423测试已通过，任务与整体独立复审均通过。正式CPU扫描继续Unavailable。七轮目标产生21条场景结果，官方CLI每个场景还执行内部预热，实际耗时超过21×30秒。


## Blender 短运行目录修复（离线完成，2026-11-25）

运行、缓存和新结果统一使用工程内 `.tools/blender/`，新结果位于 `.tools/blender/results/`；校准项目仍在原 cpu-calibration 目录。旧包、历史日志和 `.tools/b52` 副本保留。只改变路径与相关断言，温控、四轮预热/三轮计分、重解析保护、固定包校验和证据写入规则不变。

已复制并逐字节核对 6,686 个文件、1,583,934,694 字节。112 个已知程序集依赖路径最长由 275 缩为 221 字符；整个包仍有 45 条其他路径至少 260、最长 306，不能据此保证完整渲染通过。离线测试 **422/422**（46 项 Blender 用例），两项 Release 构建均为 0 警告/0 错误；主线程核对源码/产物及 17 个受保护历史文件摘要一致，任务复审和最终整体复审均通过，未发现新增问题。

以上离线路径修复阶段没有启动真实 Blender/launcher、硬件采集、提权或联网。其后完整清单已获准执行一次，结果和许可消费情况见顶部。正式 CPU 扫描仍为 `Unavailable`。

[新运行目录](../../blender/README.md) · [实施计划](../../../docs/superpowers/plans/2026-11-25-blender-short-runtime-path.md) · [验证](../../build-environment/logs/blender-short-runtime-path-2026-11-25/controller/verification.json) · [下一次运行清单](../../blender/short-path-run-disclosure-2026-11-25.md)

[最终独立复审](../../../.superpowers/sdd/2026-11-25-blender-short-runtime-path/final-review.md)

以下为此前阶段记录，当前代码与许可状态以上述说明为准。

## Blender 短路径版本检查通过（2026-11-25）

另行获准的一次普通权限 .tools/b52/blender.exe --version 于北京时间 22:41:30.777–22:41:31.587 完成，约 0.811 秒，退出 0，正常输出 Blender 5.2.0 LTS；stdout 1365 字节、stderr 为空，未超时或重跑。许可已消费，未提权、渲染或调用项目硬件采集器。

原深目录版本检查以 STATUS_NAME_TOO_LONG 失败；完整短副本 6,525 个文件、944,682,178 字节已逐文件核对一致，本次 EXE 摘要复核一致。两次记录的参数、工作目录和四个重定向环境变量相同；完整继承环境未入档。缩短目录后版本入口可启动，支持路径过深是该启动失败的原因；具体失败加载步骤及完整跑分尚未验证。独立复核未发现记录问题，见[结果与对照证据](blender-open-data/results/startup-short-version-143f353b67e243eabf1f3ccf5073c6d2/README.md)。

下一步修正独立跑分工具的运行/缓存路径并做离线回归，再披露和申请新的完整实机运行。当前未改产品或校准器源码，未运行构建/测试、提交或推送；正式 CPU 扫描仍为 Unavailable。

## Blender 详细日志版实机尝试（首轮未返回结果，2026-11-25）

获准的一次管理员诊断于北京时间 22:24:37.700–22:24:57.196 完成，约 19.496 秒，退出 1。依赖准备成功，但 monster 首轮预热仍未收到 Benchmark JSON；完整预热/计分均为 0，summary=null。详细日志已保存实际路径和参数，stdout 为空、无 Blender 自身输出，原生退出码及根因仍未知。103/103 温度样本有效，首条 38°C、最高 42°C；受控活动进程数归零，DTS/EMI 清理无错误。

许可已消费，没有重跑；档位标签为用户提供的“办公”。原始文件与摘要独立复核一致，直接依赖文件离线检查未发现明显缺失；下一步建议普通权限 `blender.exe --version` 获取原生退出码，该检查随后已另行获准执行，结果与新检查状态见顶部。正式 CPU 扫描仍为 `Unavailable`。见[本次结果与日志](blender-open-data/results/blender-cpu-reference-3616de77ca5f4de1b1f899b5bee63333/README.md)。本轮未改产品代码、构建或重跑离线测试。

## Blender 详细日志补充（离线完成，2026-11-25）

现有 benchmark 命令已追加 `--verbosity 3`，请求官方启动器把 Blender 自身输出写入每轮独立的 `stderr.txt`，JSON 仍单独保存。非零退出的模拟用例验证原文、文件大小/SHA-256、未完成状态和无成绩摘要；失败后不自动重跑。温控和七轮流程不变。

本轮离线测试 **421/421**（含 45 项 Blender 用例），两项 Release 构建均为 0 警告/0 错误；独立复审未发现问题。旧工具、DLL、两次实机 manifest 与执行标记共 9 项摘要不变，6 份原始流仍匹配旧 manifest。未启动真实 Blender、硬件采集或提权；此前启动失败的原因尚未查明，正式 CPU 扫描仍为 `Unavailable`。见[本轮验证](../../build-environment/logs/blender-verbose-diagnostics-2026-11-25/controller/verification.json)、[独立复审](../../../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/verbose-diagnostics/independent-review.md)和[下一次运行清单](blender-open-data/verbose-run-disclosure-2026-11-25.md)；其后该清单已获准执行一次，结果和当前许可状态见顶部。

执行偏差：子代理首次读取需求误用默认 PowerShell；命令仅请求读文件，系统附带写入未审计。已纠正并记录于[实施报告](../../../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/verbose-diagnostics/implementation-report.md)。

## Blender 修复后管理员尝试（首轮未返回结果，2026-11-25）

用户在新版清单披露后允许一次管理员运行及 Windows 可能的工程外系统记录，档位标签为“办公”（用户提供、未经独立验证）。北京时间 22:00:50.364–22:01:01.545 采集约 11.181 秒后退出 1；启动器通过准备阶段，Blender/三个场景均被识别为本地可用。

官方 CLI 在 monster 首轮预热报错 `Did not receive Benchmark JSON Data`，stdout 为空；完整预热 0、计分 0、summary=null。76/76 温度样本有效，第一条 51°C、最高 58°C，未触发 85°C 停止线；受控 Job 内活动进程数归零、DTS 关闭成功、EMI 无关闭异常。根因尚不明确，也未证明完成有效渲染。

原始日志和摘要已独立复核并保留。许可已消费，没有自动重跑；随后已完成详细日志机制核对与离线补充，当前状态见顶部。正式 CPU 扫描仍为 Unavailable。本轮未改源码或重跑构建/离线测试。见[本次结果与证据](blender-open-data/results/blender-cpu-reference-58a9de200d8d40cca6372c80e31f036d/README.md)。

## Blender 启动缓存修复（离线完成，2026-11-25）

已修复启动器准备顺序：先校验工程内保存的 CLI 3.3.0 ZIP，再比对/复用 EXE 与配套文件；有效缓存不请求启动器 ZIP。损坏缓存或路径异常报错并保留，缺少 ZIP 才进入原官方 HTTPS 分支。Capture/Entry 的错误保留完整异常链和堆栈，并写入 manifest 与文本日志。后续官方 CLI 的 Blender/场景检查仍可能联网，旧 SSL 底层原因未查明。

新增 7 项回归均有修复前失败、修复后通过的记录；主线程最终完整离线套件为 421/421（含 45 项 Blender 用例），CpuCalibration 与 Tests 两项 Release 构建均为 0 警告/0 错误。独立复审未发现 Critical/Important 问题；一项目录占位测试的异常断言改进记为后续待办，不影响当前实现。该离线修复阶段未联网、启动 Blender、提权或访问硬件；其后管理员尝试见顶部，单次实机许可已消费，正式 CPU 扫描仍为 Unavailable。 [验证记录](../../build-environment/logs/blender-cache-repair-2026-11-25/controller/verification.json) · [下次运行清单](blender-open-data/retry-run-disclosure-2026-11-25.md)。

## 首次 Blender 管理员尝试（连接失败，2026-11-25）

用户已明确允许一次管理员跑分及可能的 Windows 系统记录，档位标签为“办公”（用户提供，未经独立验证）。本次于北京时间 2026-11-25 21:32:08–21:32:09 启动并退出 1：CPU 身份与交流供电检查完成，但在重新下载官方启动器 ZIP 时出现 SSL 连接错误，尚未启动 launcher/Blender 子进程、打开 DTS/EMI 或运行负载。预热和计分均为 0，结果为 capture_incomplete、summary=null；这次许可已消费，没有自动重跑。 见[本次结果](blender-open-data/results/blender-cpu-reference-2da4185d6a7643d4a8173fefe0660bfb/README.md)。

## Blender 依赖准备完成，待实机验证（2026-11-25）

首次管理员运行的完整路径、命令、只读范围和输出位置见[运行清单](blender-open-data/first-run-disclosure-2026-11-25.md)，本次已按用户“办公”档位执行并中止，再次运行需新的许可。当前启动器已直接与 ZIP 比对一致；旧摘要记录更正见[补充](blender-open-data/launcher-identity-correction-2026-11-25.json)，原 JSON 不改写。

此前普通权限依赖准备已完成：CLI 3.3.0 已识别 Blender 5.2.0 和 monster/junkshop/classroom 三个固定场景。四个压缩包均匹配官方大小/SHA-256；Blender 的 6,525 个解压文件已逐项比对，配套脚本 3.1.2 已下载。三个场景已使用获准的 Windows tar.exe 完成解压，共 135 个文件、610,904,619 字节，条目类型、路径和长度与归档清单一致；官方启动器退出 0，确认三个场景均在本地可用，没有重新下载。该依赖准备阶段没有运行 Blender 渲染、读取硬件或提权；后续管理员尝试见顶部，正式 CPU 扫描仍为 `Unavailable`。 文件、实际程序路径及中止/续传记录见[本次准备记录](blender-open-data/preparation/prepare-2026-11-25T12-41-57-126Z-85df8f6b/README.md)。

## 最新两次持续采集（用户指定采用，2026-11-25）

用户指定只采用以下两份最新完整记录，较早约 19% 波动的办公模式结果不纳入当前对照：

| 记录 | 完整情况 | 最高温度 | 三个计分窗均值 | 窗间波动范围 |
| --- | --- | ---: | ---: | ---: |
| [16f16b740a1f4f3dbce8b698d957b017](cpu-sustained-capture-16f16b740a1f4f3dbce8b698d957b017.log) | 13/13 窗，0 错误 | 68°C | 150,860.57 次摘要/秒 | 均值的 2.09% |
| [62dcd4261abe4b6f9ca1cb5eab1883fc](cpu-sustained-capture-62dcd4261abe4b6f9ca1cb5eab1883fc.log) | 13/13 窗，0 错误 | 68°C | 145,384.98 次摘要/秒 | 均值的 3.91% |

两次运行的平均吞吐率相差约 3.63%。原始 JSON 的 SHA-256 分别为 `DFDF6044B97B04E54BB3185869E15A5E948E68CB048BFFDE477858B681D3059D` 和 `D08DBA32074FFDE381D550DF43510C0C1E5DF86C5C6FFEF95600B599656EA35C`。日志没有包含官方性能档位字段，因此不得声称档位已由证据确认一致；分析时只按用户指定保留这两次记录。它们提供重复性线索，但样本数仍不足以完成正式阈值校准。

用户已批准[Blender Open Data CPU 参考基准设计](../../../docs/superpowers/specs/2026-11-25-blender-cpu-reference-benchmark-design.md)，离线入口与证据写入已实现；[实施计划](../../../docs/superpowers/plans/2026-11-25-blender-cpu-reference-benchmark.md)记录固定方案。修复后已完成一次获准管理员尝试：依赖准备成功，但首轮预热没有收到 Blender 结果；5.2.0 CLI 的实际 JSON 形状仍待取得有效输出后核实。不改产品测算流程，正式 CPU 扫描仍为 `Unavailable`。

## Blender Open Data CPU 参考采集（已取得三场景原始结果，尚未完成七轮）

独立校准 CLI 只接受精确参数 `--capture-blender-cpu-reference --confirmed-profile <operator-label>`。参数错误在任何目录、工具、传感器或进程操作前返回退出码 2。操作者输入的档位标签会原样记录，并明确标注为用户提供、未独立验证。

当前新结果目录为工程根下 `.tools/blender/results/blender-cpu-reference-{GUID}/`；本目录 `blender-open-data/results/` 保留旧证据。在启动 launcher 或任何子进程前，入口会检查工程缓存根，以及重定向 `LOCALAPPDATA` 下 `blender-benchmark-launcher/blender-versions` 路径的完整重解析链；发现重解析点时停止。采集已写出的原始 stdout/stderr 会保留；成功或未完成的尝试都会尽可能生成 manifest 和可读文本索引，记录 UTC/单调时钟边界、主机及 Blender/launcher 身份、逐窗与传感器数据、场景结果、文件大小和 SHA-256。manifest 会记录固定的 launcher 下载源 `launcherUrl`，并提供官方 [Blender 5.2.0 查询页](https://opendata.blender.org/benchmarks/query/?blender_version=5.2.0&group_by=device_name)供手工对照。文本索引列出每个原始流与 manifest 的大小和 SHA-256；日志本身是派生索引，明确排除在自己的哈希清单之外。证据写入失败时，manifest 或文本索引可能缺失或不完整；只有已发布的 canonical manifest 才是权威记录，文本索引中的 manifest SHA-256 必须与该文件匹配，日志本身不单独声明成功。输出文件独占创建，缺少必要 raw stream 或证据写入失败时不保留最终成绩摘要。

该命令准备固定版本的 Blender Benchmark CLI 后运行 CPU 场景；已支持已有 ZIP 的校验复用，后续官方 Blender/场景检查仍可能联网。DTS 温度采集通过现有 PawnIO 只读读取 MSR `0x1A2`（温度目标）和 `0x1B1`（封装热状态），EMI 用于封装功耗证据；不会写入或控制 MSR，也不会操作 PL/EC、控制官方服务、切换性能档位、登录或上传，且不接入产品测算流程。早期尝试在下载/启动阶段失败；最新短路径尝试已取得首轮三个场景真实输出，因版本格式兼容停止，未完成七轮。新的真实运行需重新授权。

每次真实运行前，必须先向用户披露并取得本次单独明确授权：UAC 中的完整启动程序路径、实际 CLI/Blender 程序路径与参数、输入文件/场景、缓存/结果/日志位置、管理员权限、已知的工作区外写入（以及尚未核实的 Windows 系统级记录可能性）和确切的只读 MSR `0x1A2`/`0x1B1` 读取。未完成披露和授权前不得开始真实运行。任何 Blender 分数都不换算成 SHA-256 吞吐率，也不会解除正式 CPU 扫描的 `Unavailable`。

### 最后一轮离线修复与验证（2026-11-25）

独立复审要求补齐两处：检查已知的重定向 Blender 版本缓存重解析链，以及在 manifest 中记录固定的官方 launcher 下载地址。现在入口在 launcher 初始化、下载或任何子进程启动前检查该完整缓存路径；manifest 中的 `launcherUrl` 与源码固定值完全一致。新增合成数据用例覆盖两项行为，审查未发现新问题。CpuCalibration 与 Tests Release 构建均为 0 警告/0 错误，离线测试为 **414/414**，其中 38 项为 Blender 用例。构建和测试日志见[最终交付验证目录](../../build-environment/logs/blender-cpu-reference-2026-11-25/controller-final-delivery/)，复审材料见[修复报告](../../../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/final-review-fix-report.md)。这些都是离线证据；未下载/启动 Blender、运行主机探针或负载，真实运行门槛仍待单独说明并获得许可。

## 持续窗口原始采集（已实现；早期运行记录）

独立校准程序提供单独开关 `--capture-sustained-cpu`。它沿用已验证的 `cpu-sha256-64k-v1` 负载、交流供电检查、PawnIO DTS 温度和 EMI CPU 封装功耗读取，按顺序采集 10 个目标 30 秒预热窗和 3 个目标 30 秒计分窗。

每窗 JSON 保留目标时长、真实起止计时器值/实际时长、每批开始与结束时间、完成摘要数、DTS 读数及最高/平均温度、EMI 原始能量/设备时间起止帧和封装平均功耗。窗口计时在起始 EMI 读取完成后开始，在结束 EMI 读取开始前结束；EMI 帧保留各自的本地调用边界与设备时间，所以它与本地负载/温控窗口不是同一原子边界。窗口会在最后一个完整批次后结束，实际时长可超过 30 秒。取消、温度/EMI 错误或安全停止会留下已取得的部分记录，并将该窗和整个采集标记为不完整。超出已获证数据的稳定性、跨次重复性和正式成绩不会由此命令判断。

约束与短测一致：仅限已验证的 Windows x64 / Intel i5-11400H 单封装，必须接交流电，DTS 目标值须为 100°C，起始温度不高于 80°C，达到 85°C 停止后续负载；温度样本有效期、检查间隔和单批计算最长均为 100 ms。它们是合作式保护，系统调用或调度延迟可能使观察/停止晚于温度越线。命令不写 PL/MSR/EC、不切换档位、不启停官方服务，不运行 GPU 负载，也不调用 `CpuSustainedMeasurement`。

执行需要管理员权限，UAC 中启动程序是工程内 `.tools/dotnet/dotnet.exe`，输入 DLL 也在工程 `.build/bin/CpuCalibration/Release/net10.0/CpuCalibration.dll`。结果用 `FileMode.CreateNew` 独占创建于 `cpu-sustained-capture-{GUID}.json`，位于本目录。一次完整采集的目标负载为 390 秒，实际进程时间还包含采样与清理。原 `--run-short-cpu` 与 UI 诊断不变。

### 每次采集的审阅日志

持续采集入口在 CLI 专用的 [`CpuSustainedCaptureEntry.cs`](CpuSustainedCaptureEntry.cs)；`Program.cs` 仅在收到精确开关时转入该入口。App 链接的 [`CpuCalibrationEntry.cs`](CpuCalibrationEntry.cs) 只包含原短测路径，因此持续采集仍独立于 WinUI 和产品流程。校准工具、WinUI App 和测试项目 Release 构建均为 0 警告/0 错误，离线测试为 376/376；验证日志见[本轮日志](../../build-environment/logs/cpu-sustained-review-log-2026-11-25/)。没有运行真实采集或硬件探针。

`--capture-sustained-cpu` 在原始 JSON 完整写入并关闭后，再用同一 GUID 独占创建配对的 UTF-8 `cpu-sustained-capture-{GUID}.log`。日志按中文列出采集状态、UTC 起止时间与耗时、主机/温度/EMI 初始化状态、初温与最高温、全部预热窗和计分窗的时长/批次/摘要吞吐率/封装功耗/温度统计、错误，以及 JSON 的完整路径、字节数和流式 SHA-256。未完成窗口明确标为“不计作成绩”；日志不做稳定性判定，JSON 仍是原始证据。日志冲突或写入失败时不会覆盖现有文件或改变采集状态/退出码，程序会在标准错误输出日志失败原因；JSON 仍保留。短测 `--run-short-cpu` 不生成此日志。此前说明的两次手动复测已在后续完成，结果见本 README 顶部；任何新一轮都要有新的具体授权，工具本身不会自动重跑。

Release 工具构建 0 警告/0 错误，完整离线套件 376/376；本轮新增的审阅日志用例使用合成完整/超温中止 trace 和工程内临时目录，没有访问硬件或启动负载。构建及测试输出见[本轮日志](../../build-environment/logs/cpu-sustained-review-log-2026-11-25/)。此前用户另行批准的一次管理员运行于北京时间 2026-11-25 09:08:03–09:14:33 完成，进程退出 0，13 个窗口全部完成且无错误，最高温度 56°C。计分窗吞吐率波动约 19.03%，超过暂定 5% 成绩判据；采集器没有调用评估器或声称稳定通过。原始 JSON 为 110,508,655 字节，SHA-256 为 `7b3cbc640fb54960502359a03bb9fc399c5dcd05ab8c465eb5dee30653b763d8`，详细分析见[cpu-sustained-capture-analysis-2026-11-25.md](cpu-sustained-capture-analysis-2026-11-25.md)。单次数据不能证明跨次重复性，阈值仍待校准，CPU 正式扫描继续为 `Unavailable`。

用户批准的后续复测第一次有效启动于北京时间 2026-11-25 09:54:07.352–09:54:08.900，起始温度 67°C，DTS 目标 100°C，EMI 打开状态为 0。首个预热窗仅运行约 1.524 秒，完成 405 个批次/155,520 次摘要；810 次有效温度样本均值 78.19°C，最高读数 86°C，达到 85°C 停止线后中止。状态为 `capture_incomplete`，没有计分窗或稳定性结论。原始 JSON 为 573,587 字节，SHA-256 `19945eca9572609eb178fe30f4d16bc24ff0fd9662955ab820ac21f738b1b42c`；详见[复测分析](cpu-sustained-retest-analysis-2026-11-25.md)。未调整温控线。当时尚未启动第二次复测；之后的两份完整结果见本 README 顶部，旧状态不代表当前待办。

本次已执行一次的命令（记录供追溯，不代表可再次运行）：

```powershell
& 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\dotnet\dotnet.exe' 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.build\bin\CpuCalibration\Release\net10.0\CpuCalibration.dll' --capture-sustained-cpu
```

## 持续测量评估器（离线，2026-11-25）

持续测量规则已有纯离线实现 [`CpuSustainedMeasurement`](../../../src/PerformanceTuner.Core/CpuSustainedMeasurement.cs) 及合成数据用例 [`CpuSustainedMeasurementTests`](../../../tests/PerformanceTuner.Core.Tests/CpuSustainedMeasurementTests.cs)，规则见[设计](../../../docs/superpowers/specs/2026-11-25-cpu-sustained-measurement-design.md)和[计划](../../../docs/superpowers/plans/2026-11-25-cpu-sustained-measurement.md)。评估器要求 4–10 个连续 30 秒预热窗口，末尾 3 窗功耗与温度稳定；再检查 3 个连续 30 秒计分窗的成绩、功耗和温度。初始阈值为功耗 `max(2 W, 平均值的 5%)`、成绩 5%、平均温度 2°C，最高温度达到 85°C 时安全停止。

规则和评估器没有接入生产流程，阈值未经本机持续负载校准。当前目录的约 1 秒短测及其 UI 保持不变；本轮只运行合成数据离线测试，没有执行真实持续负载或其他硬件测试。CPU 正式扫描仍不可用。

本目录提供独立 CPU 短测实现，并由 WinUI 性能页提供一个需用户确认的诊断入口，复用已验证的 PawnIO DTS 温度读取和 Windows EMI 封装功耗读取。该入口只用于固定短时诊断；正式 CPU/GPU 扫描、默认硬件会话和正式推荐仍未接通。App 与 Tests 构建均为 0 警告、0 错误，355/355 项离线测试通过；该接线验证阶段未启动 App 或执行实机短测。之后一次获批的实际运行见下节。 [接线验证](cpu-short-app-integration-verification-2026-11-22.json) · [温控接线验证](thermal-integration-verification-2026-11-21.json)

当前 `cpu-sha256-64k-v1` 短测使用默认调度器的 12 个并行 lane，但没有把 lane 绑定到逻辑处理器 ID。因此不能从 lane 数推断正式频率契约所需的处理器集合 `S`。严格边界条件与已审阅软件接口的限制见[同窗评估](../../../docs/superpowers/specs/2026-11-25-aperf-mperf-common-window-feasibility.md)和[计分边界采集设计](../../../docs/superpowers/specs/2026-11-25-aperf-mperf-boundary-capture-design.md)。

2026-11-25 扩展来源审查没有找到可证明 APERF/MPERF 在所有工作负载处理器上与 `scoreStart`/`scoreEnd` 精确重合的来源。SoC Watch 报告由 APERF/MPERF 得出的 actual average frequency，但公开文档没有给出精确读数边界或跨核同步保证；VTune CPU Frequency 用 `clockcycles` 事件采 APERF/MPERF 并计算采样点之间的平均频率，两者都没有证明样本恰落在计分端点。直接清零两个计数器是分核写操作，Intel PMT 明确不保证遥测样本同时更新或全局冻结；Linux `perf_event_open` 事件组至多保证同一 CPU 的共同调度区间。严格同窗契约保持，`ActualAverageClockMHz` 留空，不实现近似窗口采集。证据见[扩展来源审查](../../../docs/superpowers/specs/2026-11-25-aperf-mperf-source-audit.md)。

## CPU 短测第三次完成诊断运行（2026-11-22）

用户提供的 WinUI 原始记录为 `capture_completed`、未取消。北京时间 2026-11-22 01:01:33.116–01:01:34.369，起温53°C、最低53°C、最高78°C，没有达到85°C停测线。1,182次温度读取全部返回成功；590/590个负载批次完整，每批384次，共226,560次已校验摘要。

计分窗口持续1.0003864秒，完成182,784次摘要校验，约182,713.40次/秒；窗口平均CPU封装功耗49.0942W。DTS关闭已尝试且成功，NTSTATUS为0；`Errors=[]`、`ProductReady=false`。EMI打开状态为0，但结果没有单独的EMI原生关闭返回状态。

与上一条成功样本相比，速度高约7.50%、平均功耗低约1.07%；与更早完成样本相比，速度高约8.07%、平均功耗高约7.02%。三次运行的负载设置相同，但后台活动没有量化，无法由这些样本判断长期重复性或解释差异。原始 App JSON 与本目录保留副本的SHA256均为 `C8A51D5DFA2677F645A7215AADA497FE4D9766326C74CC77103B9F4466E07D03`。本轮没有重新运行硬件测试、构建或离线测试。

[App 原始结果的保留副本](cpu-short-result-639308772931162132.json) · [结构化分析](cpu-short-app-run-analysis-639308772931162132.json)

## CPU 短测第二次诊断运行完成（2026-11-22）

用户明确批准并在 WinUI 确认一次运行。北京时间 2026-11-22 00:51:26.041–00:51:27.296，状态 `capture_completed`，未取消，起温 47°C、最高 79°C，低于 85°C 停测线。

1,098 次温度读取全部 NTSTATUS 0、返回数 1；548 个负载批次全部完整，每批384次，共210,432次校验摘要。计分窗口为1.0008867秒，完成170,112次，约169,961.30次/秒；CPU封装平均功耗49.6253W。DTS关闭NTSTATUS为0，`Errors=[]`，但 EMI 没有独立的原生关闭状态字段。

与上次完成的诊断相比，速度高约0.53%，封装平均功耗高约8.18%。只有两次短时样本，不能证明长期重复性、解释功耗差异或标记正式产品就绪；后台活动未量化。`ProductReady=false`，本次许可已消费，不自动重测。 [原始结果](cpu-short-result-639308766860411184.json) · [分析记录](cpu-short-app-run-analysis-639308766860411184.json)

## WinUI CPU 短测在 86°C 触发保护停止（2026-11-22）

用户在 WinUI 中确认并运行了一次。北京时间 2026-11-22 00:29:54.424–00:29:54.629，起始温度 67°C；116 次温度读取全部成功，最后一次从前一帧 83°C 升至 86°C，达到 85°C 停测线后结束。原始状态为 `capture_incomplete`，未取消。

停止前完成 58 个完整批次、共 22,272 次已校验摘要；`MeasurementWindow=null`，表示在 250 ms 预热阶段停止，没有计分结果。DTS 句柄关闭成功（NTSTATUS 0）。唯一异常是“CPU 温度 86 °C 已达到停测线”，对应既定保护分支，不是温度读取错误。EMI 打开状态为 0，但记录没有独立的 EMI 原生关闭结果。

后台活动未量化，不能判定升温原因或归因于 Codex；一次短测也不证明长期温度状态。`ProductReady=false`，本次许可已消费，不自动重跑。原始文件同时保留在 App 输出目录及本目录副本中，两者 SHA256 为 `F96089C3891AEB0D94642FAAE149A7628A803D1C641D93DC46DF6E6B7E257A19`。 [原始结果](cpu-short-result-639308753944225676.json) · [分析记录](cpu-short-app-run-analysis-2026-11-22.json)

## WinUI 诊断入口

性能页的“CPU 短测诊断”按钮先显示确认对话框，再调用已验证的固定短测流程。确认内容说明约 1.25 秒 CPU 负载、交流供电、开始温度不高于 80°C、85°C 停测、管理员权限、PawnIO 和当前主机限制，并提醒 Codex 等 CPU 密集型后台任务会影响结果。界面提供停止按钮；退出窗口时先取消本次任务并等待资源清理。

运行数据保存为应用目录下 `cpu-calibration/cpu-short-result-*.json`，界面会显示原始证据路径。完成、失败或取消时均通过固定采集入口序列化诊断记录；只有温度/功耗/清理条件全部满足时才显示短测成绩。此结果不进入正式报告或推荐，不写 CPU/GPU 参数，也不切换档位。

App 输出目录带有 `cpu-temperature/deps/PawnIOLib.dll` 与 `IntelMSR.bin`，摘要须与固定依赖一致。当前入口只支持已验证主机，其他设备仍须逐机安装 PawnIO 并独立适配验证。本轮只完成离线构建和测试，没有启动 GUI、读取 CPUID/MSR/温度或运行实机短测；离线哈希测试只执行少量计算。

## 本次复测完成（2026-11-21）

复测前用户确认测试时没有明显后台负载、散热正常。固定诊断 DLL 通过标准 RunAs 执行一次，退出码0，原始状态 `capture_completed`，无错误、未取消。北京时间22:51:44.414–22:51:45.722，本机 i5-11400H 单封装 package DTS 的温度从42°C升至最高67°C，1066/1066次温度读取有效，未触发85°C停止线。固定参数仍为实读 TjMax=100°C、开始≤80°C、停止≥85°C、250ms预热、1000ms目标计分及100ms合作式检查限制。

532个批次全部完整，共204,288次已校验摘要。计分窗口1.0016095秒内完成169,344次，约169,071.88次/秒；窗口平均CPU封装功耗45.8727W。封装读耗时0.0025–0.0233ms，前次读前至下一次读后最大跨度20.1693ms。DTS关闭NTSTATUS为0；EMI打开状态为0，但原始记录没有独立的EMI关闭返回状态。

本次结果 `ProductReady=false`，只说明这次短时诊断完成，不表示长期重复性、正式产品测算或温控硬实时上界已通过。此前同日首轮在66°C起温后，预热期间读到86°C并触发停止；原失败记录保持。两次单次运行不足以确定温差原因。当前复测许可已消费，不自动重跑或放宽停测线。

[复测预检](cpu-short-rerun-preflight-2026-11-21.json) · [执行记录](cpu-short-rerun-execution-2026-11-21.json) · [原始结果](cpu-short-result-639308695044120208.json) · [分析](cpu-short-rerun-analysis-2026-11-21.json)。原始结果SHA256为 `F0722B45507E942CA6B3C295B6E7D208B0082A9F14FB0E137CEE3D24B66BDB21`。

## 首次短负载结果（预热超温，2026-11-21）

用户对固定方案明确回复“允许”，主线程核对既有程序/依赖摘要及已安装PawnIO后，通过标准RunAs执行一次，退出1，原始状态保留 `capture_incomplete`。首帧66°C，77批之后的读数为86°C，按停测线结束。154次温度检查与77批一一对应，每批前后各一次；最后高温后没有继续提交批次。该轮许可已消费；之后另经用户明确批准一次复测，当前结果见上节。

首批开始至末批结束244.9563ms，每批完成384次摘要，共29,568次。结合温度检查顺序和未变的采集源码，判断在250ms预热内停止，未进入EMI计分窗口；原始JSON未单独记录阶段，该结论是日志与控制流推断。这些预热计数不是成绩，`MeasurementWindow=null`，没有有效平均CPU功耗。

单次读耗时0.0027–0.0768ms，前一次读前至下一次读后最大16.1874ms，单批2.4351–15.5355ms。所有温度返回状态0、元素数1，原值换算一致；DTS关闭有直接成功记录。EMI初始化成功，释放由using/finally路径执行；日志没有独立EMI关闭结果，不将代码路径当成额外实测返回值。

本次表明程序在观察到86°C后按约定停止后续工作，不能解读为保证温度不超过85°C。后台活动和散热未测，升温原因未知。完整CPU计分仍未通过；没有自动重跑、放宽停测线或改参数，该一次许可已使用。

[预检](cpu-short-preflight-2026-11-21.json) · [执行记录](cpu-short-execution-2026-11-21.json) · [原始结果](cpu-short-result-639308623376816342.json) · [分析与限制](cpu-short-analysis-2026-11-21.json)。原结果SHA256为 `A5E5F17A4F170CC860045E5B8C74480C2434581D6829FC8967C8FA77D2F5E049`。

## 文件

- `CpuHashLoad.cs`：`cpu-sha256-64k-v1` 固定负载，每批最多12个并行组、每组32次64KiB SHA-256，逐次校验摘要；短负载入口在每次 SHA 前后合作式检查取消和批次时限。
- `CpuCalibrationCapture.cs`：预热、完整批次计分、EMI首末帧对齐及温度检查。每批前后、EMI首帧前和返回成绩前检查；采集起点使用同一时钟的读前t0，实际缓存保留原时间。新读数不能掩盖两次检查之间的长空档。
- `CpuThermalRun.cs`：固定首轮参数，连接DTS、供电检查、EMI与负载；保留原始温度调用和每批时间，失败、取消或温度句柄关闭失败时不发布成绩。
- `CpuCalibrationEntry.cs` / `Program.cs`：只有精确 `--run-short-cpu` 才进入实际操作；检查已验证机型、固定SDK/模块摘要，保存独占创建的 `cpu-short-result-*.json`。
- `CpuCalibration.csproj`：链接相邻 `cpu-temperature/` 的原读取器/SDK绑定/身份检查以及工程内EMI组件，不复制或改写已采集的原始结果。
- `../../../tests/PerformanceTuner.Core.Tests/`：温控、能耗窗口和新接线的离线替身用例。实际构建通过项目隔离入口完成。
- `cpu-short-preflight/execution/analysis-2026-11-21.json`及上述独占原结果：分别为运行前核对、一次进程执行状态、事后分析和原始温度/批次记录。历史离线验收JSON未改写。

## 首次短负载的固定参数

| 条件 | 参数 |
| --- | --- |
| 目标设备 | 已验证的 i5-11400H、单封装、package DTS，温度参考实际读取必须仍为100°C |
| 开始条件 | 交流供电，首批前新读数不高于80°C；不满足就退出，不自动等待或重试 |
| 停测线 | 读数达到85°C即停止后续计算 |
| 样本有效期 | 同一TimeProvider的读前t0至检查时刻不超过100ms |
| 检查间隔 | 上一次成功检查的读前t0至本次检查完成时刻不超过100ms |
| 单批时限 | 100ms，SHA前后及批次返回前合作式检查 |
| 负载规模 | 每批12×32次64KiB SHA-256；预热目标250ms，计分目标1000ms，以完整批次结束 |
| 功耗对齐 | EMI首帧读取结束至尾帧读取开始，同一计时器；设备时差容差5ms |

85°C是首次短负载的保守工程限值，比已读取的TjMax低15°C，并考虑既有Intel资料的±5°C精度。80°C准入、100ms时序和5ms EMI容差都是本次方案参数，不是厂商保证或从静置最快读数推导的最坏上界。本轮没有证据按 `0x1A2` 的高字节推断TCC offset，也不据此改变温度换算参考。

这些是合作式停止条件，无法抢占正在执行的一次SHA、原生调用或操作系统调度；发现超限就停止后续工作并将本轮标为失败。成功成绩包含安全检查耗时，不扣除检查来提高分数；预热批次不计分。

EMI作用域退出后关闭本次DTS句柄，最后释放SDK DLL。部分采样、批次时间、错误和DTS关闭结果会保存；中断的批次没有完整已校验数量，不补成成绩。强制终止进程时，文件可能尚未写完。

## 已执行的一次实际运行范围

本次实际运行已获用户单独批准，执行入口如下。原目标为当前档位、交流供电下预热250ms和计分1000ms，发现停止条件便停止后续计算；实际在预热超温时结束。没有更改功耗/频率/档位或运行GPU负载。下面命令记录已执行入口，不代表可再次运行。

```powershell
& 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\dotnet\dotnet.exe' 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.build\bin\CpuCalibration\Release\net10.0\CpuCalibration.dll' --run-short-cpu
```

需要管理员权限连接已安装的PawnIO与EMI。退出0表示本次测量、检查和DTS关闭流程完成，退出1表示结果不完整，退出2表示缺少精确开关。系统调用和收尾时间使整个进程时间可能长于目标负载时间；该一次诊断不等于正式长期测算已验收。

如将此路径用于其他设备，每台设备仍需安装PawnIO；当前诊断器和EMI路径限定本机，不能仅复制程序就宣称其他设备受支持。后续采用为正式依赖前须继续按用户要求明确告知。
## 离线 Goal 收尾（2026-11-28）

本轮完成运行包、缓存、历史事件与有界 ETL 导出器的离线复核，并经一次只读独立复核；没有修改校准器源码、运行新采集或重导出历史 ETL。两个 requester 侧 `WaitForExit()` 仍无超时，`BlenderOpenDataProcess.cs` 的 `ResumeThread` 失败分支仍用 `uint.MaxValue` 等待，这些均未被证实为既有温控超限根因。历史 130.3110 / 122.4376 / 103.0994 ms 超限原因仍未定位，CPU 正式测算保持 `Unavailable`。详情见[收尾报告](../../../.superpowers/sdd/2026-11-27-blender-diagnostic-bounded-export/offline-goal-closeout.md)和[独立复核](../../../.superpowers/sdd/2026-11-27-blender-diagnostic-bounded-export/offline-goal-review.md)。

