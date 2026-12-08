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

# 性能测算模块

基于WinUI 3、C#和.NET 10的机械革命控制台增强配套模块，包含模式视图、CPU/GPU诊断、结果保存和历史核验。

## 满风扇60/75 W对照已停止：60 W后台启动失败

2026-12-07，本组60 W候选47369933-9eb4-4dbb-8a21-0c7d1434722c自动Verify通过6,526输入，唯一启动在18:19:13完整退出：管理员及包装exit1，launch_failed、runPath=null，未创建CPU结果目录/CaptureId。75 W候选未启动，本组按失败规则结束，不补跑。[执行报告](.tools/gcu-matched-fan-package-20261207/acceptance/result-report.md)与[本组记录](.tools/gcu-matched-fan-package-20261207/acceptance/README.md)保存事实。

当前纯文件历史allowed=false，原因是本run缺少runPath；相关测量进程检查为0。保留门禁和所有原件，不删除失败记录、不借旧恢复记录解锁。无温度/功耗或两档配对结果，不把没有测量原件说成已确认当前硬件状态。后续先离线查启动失败和错误保存路径，再决定处理范围。

用户本组授权与条件/UAC确认已记录；本组仅尝试60 W一次，75 W未用包保留但不自动续档。两个基准、全部固定输入和旧构建保持，没有新Prepare、产品修改、构建测试、commit/push或GUI操作。离线[范围](docs/gcu-monster-60-75-matched-fan-scope-2026-12-07.md)与[编号附件](docs/gcu-monster-60-75-matched-fan-packages-2026-12-07.md)保留授权时字节，其准备阶段的“未执行”说明以本组实际终态更新。

此前b996单档60 W有预算停止与恢复证据，不能替代本组失败记录；旧[60/75比较](.tools/gcu-monster-60-75-comparison-20261207/result-report.md)和[风扇补充](.tools/gcu-monster-60-75-comparison-20261207/fan-clarification-20261207/README.md)保留，物理温差因果仍未证实。

## 当前功能与边界

- 后台CPU七套流程、CPU→GPU共同入口、停止/退出等待收尾、独立恢复历史核验已实现。CPU完整成功、清理及本轮恢复确认并可靠保存后才允许进入GPU。
- 模式不符时显示服务报告的具体模式；确认未发功耗请求时显示“无需恢复”。程序里的“游戏”只是查看页，不能替代实际硬件模式。
- 60/75 W单场景monster短诊断已实现；5/20秒为停止请求预算，不产生七套成绩，也不自动运行GPU。
- 历史已有CPU完整运行与温停后恢复证据；此前60 W短诊断取得有效区间、预算停止、清理和条件恢复证据，完整CPU→GPU成功仍未完成验收。界面/服务模式差异、MainOption最初全零来源和物理温升原因仍未知。
- `FormalEligible=false`，实际平均频率仍为空。服务缓存、设置值、固件功率和真实成绩各有证据范围，不能互相代替。

## 已完成的离线 Goal

根[Plan.md](Plan.md)的T0–T8已完成。Tests离线Restore/Release Build成功，0警告/0错误，24个精确fake/纯文件用例全部通过；未发现需修改产品的新缺陷。根说明已完整归档并精简，目录导航及精确Git规则已整理。三条本地提交6ff8daad、9c01056d、e4a13320已获用户认可，暂不push；本次不调整这些提交。

本轮只构建Tests及其Core引用/编译链接源码，没有重建完整App/Host/CPU部署，没有刷新固定包或三个基准指针。新构建只用于离线验证，不能当作新的现场部署。

本地运行资料：`.tools/goal-offline-20261207/20261207-070235-a820651b/`。其中`progress.md`记录任务、`issues.md`登记问题、`test-verification.json`保存验证、`result-report.md`汇总交付；日志和现场证据默认留在本机。仓库当前没有remote，后续由用户配置实际远程并手动push。

## 模式选择页与服务对照已完成

2026-12-07新查询A/B均报告游戏Profile-1，18个字段相同；本次已进入官方“性能 → 模式选择”页，看到游戏行勾选、Profile-1活跃，办公和狂飙未勾选且下拉灰暗。正常关闭并确认主进程退出后才查询B，两次查询及包装均exit0，相关进程已退出。详见[执行报告](.tools/gcu-performance-page-20261207/acceptance/result-report.md)。

该结论仅为相邻时段的页面显示与服务缓存相符，A/B间隔约656秒；不证明硬件新鲜状态，也未解释早先办公报告。本次未选模式/Profile、未改功耗/风扇或运行负载；许可已用，不追加查询或直接续60 W。后续60 W候选已按新范围执行并收尾（见上节），本次与旧候选均不复跑。

## 目录入口

| 路径 | 内容 |
| --- | --- |
| [src](src/) | Core规则与历史读取、App界面、CpuControl.Windows后台启动适配 |
| [tests](tests/) | console精确离线用例；无过滤运行包含真实负载，禁止直接跑总入口 |
| [docs/project-map.md](docs/project-map.md) | 产品、设计、脚本、缓存、证据和归档导航 |
| [.tools/gcu-pl1-control](.tools/gcu-pl1-control/README.md) | 后台功耗诊断、恢复、包和历史检查脚本，部分命令有真实副作用 |
| [.tools/main-measurement-2026-11-20](.tools/main-measurement-2026-11-20/README.md) | CPU/GPU采集源码及编译链接依赖；不能整目录搬走 |
| outputs/ | 本地共同结果与恢复历史，默认不入Git |
| .build/、.packages/ | 本地构建、测试夹具、NuGet缓存；固定旧产物保留 |
| [docs/history/20261207-070235-a820651b](docs/history/20261207-070235-a820651b/README.md) | 本次精简前两份根说明完整原字节及摘要 |
| [恢复说明.md](恢复说明.md) | 旧工程迁移与Git恢复资料说明 |

## 离线验证入口

使用工程已有`.tools/dotnet`和`.packages`，空包源配置为`.tools/build-environment/NuGet.Offline.Config`，不联网补装。需要当前机器上的SDK/缓存及固定资产，不能承诺仅clone就能运行全部设备流程。

本轮已执行的隔离入口是`.tools/goal-offline-20261207/20261207-070235-a820651b/Verify.ps1`与同目录`Build.props`；使用前读[精确入口说明](.tools/goal-plan-20261207/execution-entry-review.md)。新一轮按Plan建立新编号和输出目录，不原样复用历史路径覆盖日志。

```powershell
# 在工程根目录；runDir取本轮已保存的实际运行目录。
$verify = Join-Path $runDir 'Verify.ps1'
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File $verify -Step Restore -Project Tests
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File $verify -Step Build -Project Tests
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File $verify -Step Test -Cases GcuCpuReaderExplainsRejectedMode
```

只在上一步成功后执行依赖步骤，每次测试必须精确指定一个名称。进程TEMP/APPDATA/USERPROFILE/DOTNET/XDG缓存须按Plan在启动前隔离至本工程；不运行无过滤Tests、产品App、UAC、Prepare、QueryService或RunPrepared。以上是已完成离线Goal的验证边界；后续具名A/UI/B已获准并结束，不能复用本次许可或旧记录继续测量。
