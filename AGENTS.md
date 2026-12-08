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

## 当前状态：S1 实测平均频率已接通纯离线读取（2026-12-08）

GPU 新增时间加权纯计算器；CPU/GPU 阶段读取与报告只在具备本轮身份、完整计分同窗和已验证区间语义证据时产出实测平均频率。CPU 按场景使用原 APERF/MPERF 计算器，GPU 按左端值代表区间并限制采样缺口；旧 V1/V2、当前瞬时 NVML、证据不足和不完整阶段仍为 null。FormalEligible=false，ControlVerified 原语义保持，未接新硬件采集或正式推荐。

131 个精确离线用例通过，补充修正后的受影响回归 98/98、真实 V1/V2 文件历史读回 2/2 通过；Tests/GPU/CPU Host/App 独立 Release 均零警告零错误。工程为 WinUI3/C# 性能测算模块：src/产品与证据计算、tests/回归、docs/契约、outputs/历史、.tools/既有采集。S1 构建与验证在 .build/s1-build/，全部指定进程环境与独立包缓存在 .build/s1-env/。未启动 App/GUI/UAC/服务/硬件负载、Prepare，未 commit/push。下文是历史阶段记录，完整原字节保留。

## 当前状态：新版历史检查器已完成离线部署核验（2026-12-07）

生产历史CLI、CPU包的App文件收集、App/助手部署检查已统一至独立gld构建。Tests/CPU/Host/App离线Release均0警告0错误；27个精确C#用例最终通过（首轮1项3秒超时，构建结束后原样单项复跑通过），19项PS回归和8份AST通过。746份App文件、22项必需资源、四组DLL及6,526项输入核对通过。实际生产Test-GcuCpuHistory正常返回，native exit0且allowed=true；这只说明文件历史可继续，不证明当前硬件状态。

旧47369933处置回执及47项绑定原件保持，原launch_failed事实不改。三个固定指针仍与各自旧包一致，但当前输入均已失配；本轮未正式Prepare或刷新指针，不能直接运行旧包。没有App/GUI/UAC/服务设备/当前配置凭据/真实负载或commit/push。

工程仍为src产品、tests回归、docs设计、outputs历史和.tools后台采集。本轮资料为.tools/gcu-history-deployment-20261207，新构建/环境为.build/gld与.build/glde。下一步先离线准备新的配对验收基准包、候选和范围，再单独确认实机；旧许可不续用。下面的前阶段说明按其时点保留，完整旧字节不删改。

[本轮部署报告](.tools/gcu-history-deployment-20261207/result-report.md)。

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

22份历史脚本、13份原件及16项支撑关联已离线核对；具体异常仍未知，结论不代表当前硬件功耗或恢复成功。工程功能/结构不变，产品代码、旧包、构建、指针和现场原件保持。没有测试/构建/业务CLI/Prepare/设备或GUI操作，也未commit/push。见[设计](docs/superpowers/specs/2026-12-07-gcu-launch-failure-history-design.md)与[本轮资料](.tools/gcu-launch-history-design-20261207/README.md)。以下保留前阶段记录。

## 当前离线修正完成：CPU启动失败保留脱敏原因（2026-12-07）

已在CpuPackage执行异常处新增launchError五字段（阶段、分类、异常类型、脚本文件名、行号），不保存消息/堆栈/完整路径；成功结构、单次启动、输入校验和历史保护保持。先确认旧实现按预期失败，再通过29项定向模拟/纯文件回归及6份脚本语法检查。原47369933失败仍被历史检查阻止，现场根因未确定，75 W候选未续跑。

本轮只改一个生产PS、其测试及三份说明；没有新构建、正式Prepare、App/UAC/服务设备/负载或commit/push。旧包/原件/指针保留，但CpuPackage脚本改变后旧包与当前输入不再一致，不得复用。完整证据、限定审阅和保护结果见[本轮报告](.tools/gcu-launch-error-20261207/result-report.md)。工程结构和其余有效规则见下文；下列前阶段内容只保留其时点事实。

# 工程规则与当前状态

工程是WinUI3/C#性能测算模块：src/产品、tests/回归、docs/设计与导航、outputs/历史；.tools/gcu-pl1-control/为后台控制，.tools/main-measurement-2026-11-20/含真实编译依赖。见[project-map](docs/project-map.md)。

## 当前授权和状态

2026-12-07，本组“60 W→恢复并冷却→75 W，各一次”的现场范围已获用户明确许可，包含最多两次UAC与官方服务自身C盘整档/日志副作用。用户确认实际游戏/Profile-1、官方窗口关闭、满风扇/支架/交流供电、无明显高占用及至少10分钟空闲；温度/RPM未测。用户自述批准60 W唯一UAC，助手未操作提权UI，准确批准时刻未观察。

60 W候选47369933-9eb4-4dbb-8a21-0c7d1434722c：18:15:14普通包装启动，18:15:27自动Verify通过6,526输入，18:19:12创建launch.once，18:19:13管理员及包装完整exit1，launch_failed/runPath=null；无该run的results、CPU请求/CaptureId或测量原件。75 W候选9e5889e7-f563-4ea4-b06a-c59772968eac未启动，本组按首档失败规则结束，不续档或补跑。两个输入基准仍只对照，不能执行。

当前纯文件历史exit1、allowed=false，原因本run缺少runPath。相关测量进程检查0；保留全部失败原件与门禁，不删除/改写、不借旧成功或恢复回执解除，也不追加真实恢复/读回。无本组温度/功耗/配对结果；启动失败发生在结果目录创建前，服务/凭据是否曾读取须按静态边界如实限定，不能伪称当前设备已核验。

当前事实和后续收尾见[本组acceptance](.tools/gcu-matched-fan-package-20261207/acceptance/README.md)及其closeout/result-report。已批准的[范围](docs/gcu-monster-60-75-matched-fan-scope-2026-12-07.md)、[编号附件](docs/gcu-monster-60-75-matched-fan-packages-2026-12-07.md)保持原字节；其中“未执行/待许可”为准备阶段记录。本组唯一60 W尝试已消费，未用75 W包不能在本组失败后自动运行；后续先离线调查启动异常和错误记录路径。

本次助手只在当前D盘工程写，未做GUI/截图、App/GPU/七套、调风扇、额外设备读回、Prepare、产品修改、测试构建或commit/push。正式资格false、实际平均频率null保持。最多主代理加一个限定原件/静态核对者，禁止context-mode。根Plan的离线Goal已完成，三条commit保留，用户暂不push；以下旧Goal纪律及全局规则仍按明确授权解释，已结束现场不自动延伸。

## 已完成Goal的执行纪律（现场按后续具名许可）

- 只在当前工程写入；不App/GUI/UAC/官方服务/设备/负载/当前配置或凭据，不正式Prepare，不安装依赖或联网补包。
- 测试只用计划白名单的一个精确`--filter`；不以`dotnet test`或空过滤替代。日志/环境/独立构建均在工程内；旧fixture只能新增唯一Guid子目录。
- 旧包、现场原件、构建和固定引用路径不搬移；根说明已完整字节归档后精简。移动普通文件必须先核真实路径、依赖与摘要，不删除证据。
- 最多主代理加一人。CodeGraph先定位源码；有README先读。只修有复现的最小缺陷，最多三项/每项两轮；没有问题就不改产品。
- 供应商429/524等暂时错误按3、4、5分钟等待重试，最多三次额外重试；尊重更长Retry-After。等待时继续独立工作，不暂停Goal；权限/策略拒绝不绕过，未知写操作先核结果。
- 仅将归属明确、依赖完整、有验证依据的源码/必要脚本/文档分组提交。`git add --`明确路径，禁止全收、改旧历史、跳过hooks、禁签名或自动push。结果日志、凭据、固定现场包、缓存默认本地。

## 原工程仍生效的产品约束

以下规则从旧AGENTS原样保留，约束目标行为，不表示相应正式硬件能力已经实现或验收：

- 现有UI草案每模式默认0 MHz；新目标为读取官方各档偏移并双向同步（待实施），未知不冒充0、轮内固定；不因测完而自动应用推荐，不关闭安全保护。
- 推荐等只存工作目录 outputs/，不直接写官方 C 盘 JSON；应用须经已确认官方接口，组合复测完整、无计算/安全错误且来源匹配本机/模式/负载/已核实接口。组合降分本身不是计算错误。
- 用户已确认的运行边界：第一版仅插件运行/后台驻留、用户已启用该模式推荐时监听已确认模式状态并在模式切换后重应用；完全退出插件后不再自动应用，不加开机启动或新服务。
- 测算暂停所有自动重应用，开始快照实际模式/参数，结束按已核实、并发可控且无冲突的路径恢复；期间外部切换则中止、不争抢控制。
- 撤销单个模式须有原状态与已核实恢复路径；恢复必须检测冲突，不无条件写回旧值覆盖外部修改，撤销不等于厂家出厂值。
- 应用中模式变化、未知模式、写入/读回失败或不支持时报告状态并停止自动应用，不轮询强写；损坏或来源不匹配的持久化数据不可触发应用/猜测恢复。
- 官方 mode id 与显示名称、M1/M2/M3 与活动模式及读回协议仍为未通过门槛；不同命名空间的静态编号不可互套，不把接口线索当作控制已验证。
- 真实测算必须取得实际功耗，不能用 PL/TGP 设置值伪装实测；未核实控制/恢复/边界与并发能力时禁止硬件写入，技术机制未确认不假成功。

## 全局用户规则

以下保留本轮已读取的全局规则原文；与本轮明确授权冲突时以本轮具名范围为准。旧现场专项例外已结束。

<!-- magpie:begin · written by magpie from its Library -->
##底层遵守
1. 只允许在Codex设定的工作目录来进行读写，不允许往C盘和Codex设定的工作目录以外的地方进行写入，但是可以读取。不用进行宿主机器测试！如有特殊情况，可以进行说明，来请求运行。最终输出回答使用通俗易懂讲人话的中文回答。
2. 可以一次性处理多一点内容，尽量不要一直钻这一个东西不放，可以换位思考一下
3. 用到工具时，在最终答复中把工具名称和用途还有使用工具的路径及输出路径。
4. 在答复结尾给出一条具体的下一步建议。
1. **防过度防御**：几乎不会发生的边界/并发问题，讲清概率并经用户确认后再加，严禁为"理论上更稳"私自膨胀代码。
2. **入口单次校验**：外部数据只在边界校验一次，内部靠类型系统流转，禁止层层重复判断。
3. **拒绝提前抽象**：单次使用的逻辑就近内联，不随意提前拆分无意义的 helper。
4. **控制复杂度**：非必要不用 try/catch，能单函数清晰搞定的别硬拆。
##沟通规范
1. 遇到不确定的问题主动向用户提出，不要自行决定。
2. 不要主动提交推送代码或者文件。
3. 用户有疑问时，不能开始写代码，必须先回复用户疑问，直到用户没有问题。
##开发规范
5. 前端项目均使用pnpm作为包管理工具。
6. **重要:应该始终倾向于使用一个或多个子代理完成开发任务，以减少上下文窗口。
7. 进入某个目录后，若发现该目录中有README.md文件，必须先阅读速文件。
##文档规范
8. 始终维护项目根目录下的AGENTS.md文件(若没有此文件，则新建该文件)，每次对工程的改动都耍同步到该文件，需要你同步的信息:
-简要描述工程的功能；
-工程的关键目录结构；
9. 任何目录中如果有README.md文件，该文件必须真实的反映该目录中的实际情
况，若有差异，需要及时改动README.md的内容。
##工程纪律
1. 像"懒惰的高级工程师"工作：最好的代码是不写的代码；按序取第一个可行阶梯——是否需要存在 → 复用代码库已有实现 → 标准库/平台能力 → 已装依赖 → 一眼可懂的一行 → 最小可用代码。
2. 只做被要求的事：没人要求的功能/选项/灵活性一律跳过；模糊需求取能完成核心任务的最小版本；范围之外一概不做。
3. 对方案懒惰，对改动绝不懒惰：被破坏的调用方、单测、fixture、配置都要补齐；移动/合并的代码保留原有错误处理与校验；非平凡新逻辑（分支/循环/解析/安全）留一个小单测；Bug 修根因而非症状。
4. 只注释代码本身表达不了的 why，且只写一行；有已知代价的捷径标注 `shortcut: <局限>, <何时升级>`。
5. 不可裁剪：信任边界校验、防数据丢失的错误处理、安全、可访问性、真实硬件所需的标定，任何时候不得因"省代码"砍掉。

<!-- CODEGRAPH_START -->
## CodeGraph

In repositories indexed by CodeGraph (a `.codegraph/` directory exists at the repo root), reach for it BEFORE grep/find or reading files when you need to understand or locate code:

- **MCP tool** (when available): `codegraph_explore` answers most code questions in one call — the relevant symbols' verbatim source plus the call paths between them, including dynamic-dispatch hops grep can't follow. Name a file or symbol in the query to read its current line-numbered source. If it's listed but deferred, load it by name via tool search.
- **Shell** (always works): `codegraph explore "<symbol names or question>"` prints the same output.

If there is no `.codegraph/` directory, skip CodeGraph entirely — indexing is the user's decision.
<!-- CODEGRAPH_END -->

## Memory

What is known from earlier conversations with the user. Follow it unless the user says otherwise now. The project's own instruction files (AGENTS.md and the like) and docs come first: where a memory disagrees with them, follow the project's files and tell the user which memory is out of date. A rule or fact of one project belongs in that project's files; memory keeps what holds for the user across projects. This is a summary: more is remembered than it holds. When a memory_search tool is at hand (it may be listed only through your tool search), search it when you start a task, and before asking the user something they may have said before; save what they ask to be remembered with memory_save.

Preferences:
- 处理小问题时直接一步完成，不要反复询问确认。 (why: 用户在助手多次停下请求确认后，明确要求后续小问题直接一步完成、不用一直问。)
- 助手应务必遵循用户位于 ~\.codex\AGENTS.md 的全局提示词。 (why: 用户在指令中明确要求助手务必遵循该全局提示词文件。)
<!-- magpie:end -->

@C:\Users\Je\.codex\RTK.md

