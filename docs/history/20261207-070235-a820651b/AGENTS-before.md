## Goal计划已明确允许按内容创建多条本地commit（2026-12-07）

用户补充“commit 可以多条记录”已写入[Plan.md](Plan.md)的执行说明和T7：按可独立审阅的完整变更分组，功能、独立修复和目录/文档整理可分别提交；代码与对应测试同组，依赖完整，不要求合成一条，也不为数量拆碎。最终逐条列hash、主题、文件和验证依据，提醒用户手动push。当前仅修订计划，没有启动Goal或执行commit/push。

工程仍为WinUI3/C#性能测算，src为产品、tests为回归、docs为说明、outputs为历史、.tools为后台及离线资料；本次[修订记录](.tools/goal-plan-20261207/revision-03/README.md)保存于.tools/goal-plan-20261207/revision-03。以下原说明完整保留。
## 无人值守Goal计划新增文件整理、本地提交与供应商延迟重试（2026-12-07）

用户补充要求已写入根[Plan.md](Plan.md)：未来Goal执行T0–T8，新增文件/文件夹清点归位、项目导航及根说明完整归档后精简，并按真实依赖把归属明确且验证过的工作区改动整理为本地Git提交。最终报告列明整理路径、commit及未提交项，提醒用户手动push；不自动push、添加remote或重写原有commit。此项用户新授权替代初稿“不提交”的未来执行限制，当前只修订计划，没有执行commit或push。

供应商429/524等暂时错误按3、4、5分钟延迟重试，尊重更长Retry-After；等待期间继续独立任务，不暂停Goal。未知写操作先核结果，不盲重复。持续不可用则登记侧项并完成其余工作；不把供应商重试加到硬件流程。现场A/UI/B、App、UAC、服务设备及负载继续搁置。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/目录导航、outputs历史，后台.tools/gcu-pl1-control；计划资料.tools/goal-plan-20261207，未来运行资料.tools/goal-offline-20261207/<RunKey>。编制时本地main两条提交、无remote/upstream、25个已跟踪改动和140个未跟踪文件；执行时重查，不据此改写历史。第二版[核对记录](.tools/goal-plan-20261207/revision-02/README.md)保存修订前字节、只读Git观察及交付核验。当前仅Plan和说明变动，未实际搬文件、测试构建或启动Goal；以下保留初稿与历史记录。
## 当前转向无人值守离线Goal计划，现场模式对照暂时搁置（2026-12-07）

用户要求编写根目录[Plan.md](Plan.md)，后续用于Goal模式无人值守执行。计划覆盖有限功能/证据清点、固定指针只文件核对、读取与失败展示检查、精确离线回归、已复现问题的最小修复、复核及一次最终汇报。遇到问题先登记并继续独立任务，不逐项提问；需要现场/提权/新权限或改变硬件策略的事项留到最终待办，不绕过边界。平台中断后依工程进度续接。

本次仅编写计划及[编制资料](.tools/goal-plan-20261207/README.md)，未启动Goal、测试构建或修复。后续产物按Plan进入.tools/goal-offline-20261207/<RunKey>及独立.build目录；不覆盖旧构建/包/现场原件，不改功耗、温控、恢复、模式门槛或正式能力，不提交推送、不建工作树。旧“下一步现场对照”的建议已暂时搁置，不自动继续A/UI/B或60 W。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；后台.tools/gcu-pl1-control、只读工具.tools/gcu-readonly-state。Plan.md为本轮离线执行合同，实际运行进度、问题和报告将放到新的RunDir。当前根AGENTS/README仅增加本段，完整保留编制前字节。以下为历史阶段记录。
## 性能页显示与导航已离线核对，新一次仅查看范围已准备（2026-12-07）

已从旧归档定点提取八份静态来源，长度/SHA全部与inventory一致；PRI四资源给出“性能 → 模式选择”结构和文字线索。模式页候选绑定准确为自定义CHECK的Checked → 同行下拉IsEnabled、OneWay；两个IsChecked=False属于另一处折叠区域。三行可同时显示Profile-1，边框主题相同，故需一起观察勾选和下拉外观，不能把档位文字当硬件当前模式。

真实导航/初始化/关闭handler、Checked赋值来源及刷新时机仍未知，旧资源未核当前安装，不能保证官方内部没有自动设置/保存。[新一次范围](docs/gcu-performance-page-readonly-scope-2026-12-07.md)采用新A → 用户手动打开 → 最多一次“性能”和一次“模式选择”明确导航 → 观察 → 正常关闭且主进程退出 → 新B；各一次GETSTATUS、最多两次UAC，失败不重试。明确官方自身潜在自动设置/保存及C盘副作用；不点模式/Profile/风扇/SPC/滑块，不接着跑60 W。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、只读入口.tools/gcu-readonly-state。本轮[交付报告](.tools/gcu-performance-page-20261207/result-report.md)、八份sources、四份before、57,910项保护及导航/模式证据在.tools/gcu-performance-page-20261207。唯一子代理限定核对已完成，主代理全文阅读后关闭；不是新增产品审查或现场验证。

本轮只写本D盘调查资料、新范围及四份说明前缀，旧说明全部原字节保留。无产品/脚本/构建/包/旧现场改动，无测试构建/Prepare/业务CLI、GUI/UAC/服务连接/当前官方配置凭据/设备或负载，无提交推送、删除或工作树。acceptance未创建，没有新现场许可；早先办公报告根因、60 W实机和完整CPU→GPU成功仍未解决。下一步确认本次具体范围后再做仅查看对照，不补旧查询或负载。以下完整保留此前阶段原文。
## 新一次模式对照已结束：服务A/B一致，默认页没有当前模式（2026-12-07）

用户确认手动打开的一次范围后，新查询A北京时间04:44:53、B04:50:45均取得完整服务缓存：游戏1、Mode1_Profile1、索引0、PL1/2/4=80/80/165 W、AMD55/55。18个模式/档位/功率及范围字段相同，两次入口/包装exit0、stderr空。A/B接收间隔351.795秒，非同步；requestCorrelated/hardwareFreshnessConfirmed仍false，不作硬件新鲜读回或恢复确认。

用户手动打开后04:48:14默认导航页只显示功能入口，没有明确当前模式/Profile，UIA为null；未进入性能/SPC。04:49:41一次正常X关闭，04:50:08确认主进程退出才B，未见保存确认。不能声称界面与服务一致，早先办公报告根因仍未知。两个查询进程与官方主进程均退出，前后原监听/Established保持，仅TIME_WAIT；初次进程筛选误计核对shell自身，原记录保留，排除自身复核无残留。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、只读入口.tools/gcu-readonly-state。[执行报告](.tools/gcu-mode-manual-open-20261207/acceptance/result-report.md)、授权、五份before、57,856项开工保护、28份原件摘要和比较记录位于.tools/gcu-mode-manual-open-20261207/acceptance。助手自写仅本D盘，官方程序自身C盘副作用属本次许可。两次UAC请求已消费，助手未操作批准，批准人/精确时刻未观察。

未切模式/Profile/功耗/风扇，无负载或额外固件/传感器读取；旧产品/脚本/构建/包/现场保持，未测试构建/Prepare/追加查询/提交推送/删除/工作树。本次结束不自动补第三次或重跑60 W。下一步先离线确认官方性能页当前模式的显示依据及导航是否发设置，再明确只查看该页的新范围。以下完整保留此前阶段原文。
## 手动打开官方窗口的新一次对照范围已修订（2026-12-07）

新[一次范围](docs/gcu-mode-consistency-manual-open-scope-2026-12-07.md)改为：新查询A完整退出后，提示用户用平时的方法手动打开一次官方控制台，等待实际反馈并归还控制，助手只观察默认页；正常关闭并确认主进程退出后才新查询B。现在不要求用户打开窗口。A/B各最多一次GETSTATUS、最多两次UAC请求；失败不重试，旧A和旧一次性包装不复用。

上次A报告游戏Profile-1，随后工具启动官方窗口失败，没有B；启动原因与更早办公/游戏报告差异仍未知。新范围保留缓存非硬件新鲜读回、Profile-1/SPC标题不足以确定当前模式、官方程序自身可能C盘保存和日志副作用的边界；打开失败、设置确认或仅托盘隐藏均停止，不切模式/Profile/功耗/风扇，不接着运行60 W。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、既有只读入口.tools/gcu-readonly-state。本轮[交付报告](.tools/gcu-mode-manual-open-20261207/result-report.md)、四份before、57,842项开工连续性保护和新范围资料位于.tools/gcu-mode-manual-open-20261207。旧scope与上一现场目录保持原字节。

本轮仅本D盘工程离线文件准备，四份说明前置更新并保留before完整旧字节；产品/生产脚本/构建/固定输入/基准/包/现场原件未改。无新现场许可，acceptance尚未创建，未GUI/UAC/服务设备/当前官方档案凭据/负载、测试构建/Prepare/业务CLI、提交推送、删除或新工作树。下一步确认本份具名范围后才新一次A/UI/B；以下完整保留此前阶段原文。
## 一次模式对照已结束：查询A成功，官方窗口启动失败（2026-12-07）

本次按已确认A/UI/B范围执行。北京时间03:07:16仅一次GETSTATUS取得完整服务缓存：游戏1、Mode1_Profile1、索引0、PL1/2/4=80/80/165 W、AMD55/55；入口和包装exit0、stderr空。原监听/已建立连接前后保持，新增一条正常TIME_WAIT。requestCorrelated/hardwareFreshnessConfirmed仍false，不是固件模式或恢复证据，也不能解释此前60 W拒绝时办公报告的来源。

官方应用清单未暴露目标，按注册包manifest查到exe存在；03:17:00通过computer-use仅一次启动返回ShellExecuteW错误2，随后未见目标窗口。未截图/输入、未重试、未查询B；03:24:46相关查询及官方主进程均无残留。本次是部分完成后停止，完整A/UI/B及差异根因仍未知，一次尝试已结束。未切模式/档位/风扇、未发功耗请求、未跑CPU/GPU或追加固件读取。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、只读入口.tools/gcu-readonly-state。[执行报告](.tools/gcu-mode-consistency-20261207/acceptance/result-report.md)、授权、五份before、57,803项开工保护、15份运行原件摘要及收尾位于.tools/gcu-mode-consistency-20261207/acceptance。助手输出仅本D盘工程，固定组件/身份读取与官方服务可能的C盘日志属已确认范围；UAC批准人和准确时刻未观察，助手未操作UAC。

产品/生产脚本/构建/基准/旧包和既有现场原件保持，五份说明前置更新且保留before全部原字节。未测试重建、Prepare、重跑历史CLI、提交推送、删除或新工作树。下一步建议把新一次范围改为查询A后由用户手动打开官方窗口，再完成默认页观察和查询B；本次A不能补入下次，不直接重跑60 W负载。以下完整保留此前阶段原文。
## 官方界面与服务模式只读对照已离线准备（2026-12-07）

已核对五个现有只读查询脚本，复用GETSTATUS，不改产品或生产脚本。既有门禁要求官方主进程关闭，因此[一次范围](docs/gcu-mode-consistency-readonly-scope-2026-12-07.md)采用查询A→只观察一次官方默认页→正常关闭并确认主进程退出→查询B，最多两次独立GETSTATUS/两次UAC请求，失败不重试。这是前后对照，不能称严格同步或硬件新鲜读回；不额外导航、选模式/Profile、动滑块/风扇或启动负载。

限定UI证据核对发现历史三个模式下拉可同时显示Profile-1；单看文字、SPC页头或保存Activated不能确定当前模式。官方首页绑定/刷新和打开/关闭自动设置或保存行为未完全查明，范围已明确此限制及官方程序自身C盘副作用。只看默认页面，缺当前模式信息就记未知；不把差异归咎于用户、缓存或自动切档，不放宽原模式门槛。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control、既有只读入口.tools/gcu-readonly-state。本轮[交付报告](.tools/gcu-mode-consistency-20261207/result-report.md)、四份before、57,786项开工连续性保护、五脚本摘要、服务契约和限定UI报告位于.tools/gcu-mode-consistency-20261207。唯一子代理报告已完整落盘并由主代理全文阅读，代理已关闭；不是新增代码审查。

本轮仅本D盘工程文件与文档准备，四份旧说明保留before全部原字节；产品/固定输入/构建/基准/旧包/现场原件不改。未App/UAC/服务连接/当前官方配置凭据/设备或负载，无测试构建、Prepare、业务CLI、提交推送、删除或工作树。acceptance尚未创建，无新现场许可。上一轮60 W候选已消费，根因和60 W负载/恢复仍未验证；下一步确认本份A/UI/B具体范围后再做一次现场，不接着重跑负载。以下完整保留此前阶段原文。
## 60 W候选现场已结束：服务报告办公模式，写功耗前拒绝（2026-12-07）

唯一候选bdeca850-f050-4826-a7da-3eb9c3888d8e已执行结束。北京时间00:28:39普通包装启动，00:29:02自动Verify通过6,526输入；00:29:35–36服务前后均报告OperatingMode=0、Mode2_Profile1，目标为游戏1/Mode1_Profile1；服务AMD35/35与目标档案55/55也不符。三路PL1/2/4同为80/80/165 W不能替代完整模式/档案匹配，基线valid=false而rejected。用户已确认界面条件，但与服务报告差异的原因未证，requestCorrelated/serviceFreshnessConfirmed仍false，不指认用户误操作或服务新鲜状态。

applyAttempted=false、restoreAttempted=false，未发60/80 W请求；无CPU request/worker/CaptureId/温度能量采集、无GPU或共同JSON。cleanupConfirmed=false为CPU未启动的原始投影，不是清理失败；本次无写入，无需恢复。closed/evidenceComplete=true、errors=[]、sessionError=null；00:29:38完整退出exit1，随后纯文件历史exit0/allowed=true/reasons=[]，相关测量进程为空。诊断数据目标未达到，60 W停止/恢复和温升原因仍未验证；本次launch及许可已消费，不补跑，基准cc2f仍未执行。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本次授权、条件确认、五份before、57,727项开工保护、16份原件摘要（含既有候选包）、历史/原件核对及[执行报告](.tools/gcu-monster-60w-package-20261206/acceptance/result-report.md)位于.tools/gcu-monster-60w-package-20261206/acceptance。助手自写仅本D盘工程，固定控制链读取及官方服务C盘副作用在已批准范围内；无额外设备读回、GUI截图/Windows输入、重试、产品/构建修改、Prepare、测试、提交推送、删除或新工作树。UAC批准人和准确时刻未观察，助手未操作UAC。

下一步先另定一次只读模式一致性核对，同步对照官方界面与服务报告，查清差异后再决定新60 W范围；不继续负载重跑、不放宽模式门槛。以下完整保留此前阶段原文。
## 固定60 W短诊断基准、候选与一次范围已离线准备（2026-12-06）

新独立基准cc2f1a88-fe15-49cf-917f-1961af89a338，原包SHA-256为9649C4F949A948A629170A06E2F67D90D1ED5A95080492E1BA5150F3501BA5C8；唯一候选bdeca850-f050-4826-a7da-3eb9c3888d8e，SHA-256为5479BCD729974AF90CDC00288F1393D7F4253666382F5537AF973EE7793A1E50。每包Prepare一次，各1,361,477字节/schema3/6,526输入，正式Gaming60 Verify已通过，runtime/scope/完整输入一致；746部署文件与上轮g60交付相同，rr四组件只文件摘要匹配。g60纯文件历史exit0/allowed=true/reasons=[]，不代表当前设备状态。两包仍prepared，均无launch/results/包装运行目录/共同JSON。

仅新增monster60-input-baseline.json绑定新60基准，旧共同app-input-baseline.json和75 W monster-input-baseline.json保持原字节。[一次范围](docs/gcu-monster-60w-probe-scope-2026-12-06.md)明确：普通权限独立包装Gaming60自动Verify后唯一UAC；原80/80/165→最多一次60 W→清理确认后条件80 W，一次monster预热及full尝试，原80/95/90°C温控与5/20秒请求停止预算保持。60不是瞬时上限或已证安全值；不产七套成绩、不运行GPU，恢复未知继续阻止且不能借旧75回执。历史支架/满风扇/交流供电不是当前确认，获准现场后再核对；负载期间只读文件，避免设备操作动效干扰。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计与范围、outputs历史；后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](.tools/gcu-monster-60w-package-20261206/result-report.md)、四份before备份、57,677项开工保护、Prepare/Verify/部署/历史与一次独立范围核对位于.tools/gcu-monster-60w-package-20261206；独立核对未发现确切阻断，主代理已全文核对，代理已关闭。保留旧产品/构建/包/真实现场原件及四份说明原字节后缀。

本轮仅本D盘工程文件准备，无App/UAC/服务设备/当前官方档案凭据/真实负载，无产品修改、构建或重复测试、提交推送、删除或新工作树。新60现场许可尚未取得，acceptance未创建；60实机停止/恢复、物理升温原因和完整CPU→GPU成功仍未验证。下一步确认具名候选的一次范围后，再核对当前条件并执行唯一短诊断；以下完整保留此前阶段原文。
## 固定60 W monster短诊断已离线实现并核验（2026-12-06）

新增精确Gaming60选择及独立kind/workload，默认75保持；包、请求、worker、总结、清单必须是同一类型。已核验目标贯通一次60 W和条件80 W恢复，完整档案/服务/固件、清理与冲突规则保持；证据Request投影同步补齐60。原80/95/90°C温控、5/20秒请求停止预算及250ms目标EMI不变；60不是瞬时功率上限或已证安全值。

95个不同C#精确用例、17组278项PowerShell、15份PS AST及四项目Release通过，746部署文件/22必需项/4组DLL一致；新g60只文件旧历史exit0/allowed=true。一次独立限定审查0 Critical/0 Important/0 Minor，主代理已全文核对。新60真实类型假采集清单通过正式只文件入口，但无full BEGIN；60实机设置、停止/恢复、物理温升原因和完整CPU→GPU成功仍未验证。短诊断不产七套成绩/GPU，60恢复未知继续阻止，不能借旧75独立回执解锁。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/计划、outputs历史，后台.tools/gcu-pl1-control，CPU采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](.tools/gcu-monster-60w-implementation-20261206/result-report.md)、219份before、红绿/构建/审查与43,589项保护资料位于.tools/gcu-monster-60w-implementation-20261206；43,563项未变、26项预期变化，零缺失/意外变化/新增生产原件，四份旧说明保留before全部原字节。

新构建.build/g60，环境.build/g60e；旧构建/包/基准/现场原件保留。只写本D盘工程，无App/UAC/服务设备/当前官方档案凭据或真实负载、正式Prepare/基准刷新、提交推送、删除或工作树；最多主代理加一人，代理均已关闭。monster60-input-baseline.json及正式60基准/候选尚未创建，旧指针不能代表g60输入。下一步先离线固定独立60 W基准、候选和一次具名现场范围，再确认真实短诊断；以下完整保留此前阶段原文。

## 固定60 W monster对照方案已离线制定（2026-12-06）

已制定[固定60 W设计](docs/superpowers/specs/2026-12-06-monster-60w-comparison-design.md)：新增独立kind/workload，复用现有包装的精确Gaming60开关及短诊断采集；包schema3、请求/worker schema2保持字段形状，旧75和共同七套语义保持。最多一次60 W、条件80 W恢复，5/20秒预算、原80/95/90°C温控及250ms目标EMI不变。PL2=80/PL4=165保持，60 W不是瞬时功率上限或已证安全值；不预设温度下降。

源码核对确认目标75同时存在于协议、状态、档案和历史，后续需从已核验kind传递60/75，60档案数值沿用规范化number:6e1。普通会话内的条件60→80是必做接线；独立恢复Source当前仅适配两个旧编号及旧75版本，本设计不扩通用Source。若60正常恢复未知，保留阻止，按真实失败来源另定恢复方案，不借旧回执解锁。尚无60实现、构建、基准、候选或实机，完整CPU→GPU成功与物理温升原因仍未完成。

此前a10的75短诊断已有合法full BEGIN、5.006秒预算停止、退出清理和本轮80 W恢复证据；本轮仅据已有记录设计60对照，不重跑。工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史，后台.tools/gcu-pl1-control，CPU采集在.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](.tools/gcu-monster-60w-design-20261206/result-report.md)、C#/PS契约核对、独立方案检查、四份说明before及43,573项保护资料位于.tools/gcu-monster-60w-design-20261206。

助手只写本D盘工程的方案和说明，四份说明保留before完整旧字节；不改产品、温控、固定输入、包、构建或旧现场，不App/UAC/服务设备/当前官方档案凭据/负载、构建回归、Prepare或产品CLI、提交推送、删除或新工作树。最多主代理加一人。下一步按设计完成最小离线实施与必要定向验证，再固定60 W基准、候选和具名一次现场范围；本轮没有新现场许可。以下完整保留此前阶段原文。

## 两次monster阶段与高温功耗窗口已离线对齐（2026-12-06）

966温停与a10短诊断的内部预热附近已分别达到94°C、93°C；两次均有预热升温、切换回落、full再升温。新诊断在full BEGIN后5.006秒请求停止，旧运行继续到8.626秒到95°C，不能由短诊断未温停推断延长运行安全。相同前5秒温度最高旧94/新91°C，样本均值旧87.50/新88.98°C，不能只比较最高值就判断整体更凉。

699条DTS原始值、59个新EMI区间及16项PowerShell独立数值复算一致；唯一子代理核对23个选定负载资产及参数相同，未发现重复full、场景配错或时钟矛盾。旧、新full开始侧至套末能量窗口平均60.82/47.59 W，但跨度8.647/5.031秒不同，不能视为同段功耗对比；旧无周期EMI，不补造温峰或同样前5秒功耗。物理升温原因仍未证，完整CPU→GPU成功仍未完成。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史，后台.tools/gcu-pl1-control。[本轮报告](.tools/gcu-monster-phase-comparison-20261206/result-report.md)、CSV、曲线、独立语义核对、三说明before及43,539项保护资料位于.tools/gcu-monster-phase-comparison-20261206。仅本D盘工程分析与说明前置更新，旧说明原字节完整保留；产品、温控、固定输入、构建、包和既有现场不改。无App/UAC/服务设备/当前官方档案凭据/负载、构建回归、Prepare或产品CLI、提交推送、删除或新工作树；最多主代理加一人，代理已关闭。

下一步建议先离线制定固定60 W、沿用5/20秒预算及原80/95/90°C保护的单场景对照方案，再明确一次现场范围。60 W仅为拟议试验值，并非已证安全值；本轮未实施或授权新现场。以下完整保留此前阶段原文。

## 单次monster短诊断已结束：预算停止，资料可用，已恢复（2026-12-06）

实际RunId=a10f12e8-34a9-4fe8-a2c1-1fa2eb066466，CaptureId=faf42259-ff7f-484f-80ad-5cd23b213c0a。普通包装北京时间19:30:41唯一启动，19:30:56自动Verify通过6,526输入；本轮游戏Profile-1四组服务前后/整档/固件80→75→75→80 W，PL2/4=80/165。合法full BEGIN后5.006324秒预算停止，27.2916毫秒后记录负载退出；清理/settled/closed/evidenceComplete及本轮observed_original恢复有据。19:31:42包装与管理员入口exit1，原failed/cancelled及measurementCompleted=false保留；只文件manifest与历史均exit0，diagnosticUsable=true、history.allowed=true，没有GPU或七套成绩。

306条DTS原始值和59个EMI区间独立复算匹配：起温77°C、已采最高93°C在内部预热阶段附近，full BEGIN后最高91°C，无温停；BEGIN后19个完整区间覆盖约4.85秒，能量合并平均47.57 W。区间功耗不是瞬时峰值，缺full END不补造计分窗口，物理升温原因仍未证。运行期间没有截图或Windows输入；助手没有操作UAC，批准人及准确时刻未观察。候选launch和本次许可已消费，不重跑；b7基准仍未执行，共同基准保持旧绑定。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。43,458项开工保护、四说明before、授权/唯一包装/39份新增运行原件清单、只文件验证、CSV及[执行报告](.tools/gcu-monster-package-20261206/acceptance/result-report.md)在.tools/gcu-monster-package-20261206/acceptance；固定实现/构建/包与旧现场保持。助手自写仅本D盘，官方服务C盘副作用属本次许可，无重建回归、Prepare、提交推送、删除或工作树。下一步先离线对齐本次与上次monster的初始化/内部预热/full时序和功耗窗口，保持阈值，不直接重跑75 W整轮；完整CPU→GPU成功仍未完成。以下完整保留此前阶段原文。

## 独立monster包已离线准备，中断后检查已补齐收尾（2026-12-06）

基准b7ad275a-6825-4dee-bf4d-2393ec1cc02e与候选a10f12e8-34a9-4fe8-a2c1-1fa2eb066466各Prepare一次，均schema3、6,526输入、1,361,477字节。独立monster-input-baseline.json已明确指向基准；候选Verify与基准/当前输入一致，746部署文件与已验证gmp相同，rr四组件摘要保持。基准仅作对照；两个包均无launch/results/共同JSON，候选没有实际运行。共同app-input-baseline.json未刷新，不能用于本次gmp共同入口。

中断后检查确认原两次Prepare、Verify及纯文件历史均exit0且stderr为空；再次仅运行Verify通过6,526输入。包原字节、指针、回执及文档摘要一致，没有修改摘要或重新Prepare；上一段“需要修正摘要”的进展说法撤回。发现三处报告相对链接错误、工程说明未同步和最终保护资料未生成，现已补齐。上轮辅助审计的四路径拼接问题在中断前已修正，本次逐路径核对没有运行事实。原历史allowed=true/reasons=[]属于文件结论，不代表当前硬件。

本次范围核对子代理429限流未产出，主代理完成只读范围核对，不称新增独立审查通过。新[单次范围](docs/gcu-monster-probe-scope-2026-12-06.md)仅为候选的一次普通包装→Verify→唯一UAC→75 W短monster→清理/条件80 W；5/20秒是停止请求预算，原80/95/90°C保护不变，不能保证硬时限。无GPU/七套成绩/正式推荐。真实短诊断、物理升温原因和完整CPU→GPU成功仍未验证；现场尚待针对该范围确认。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。本轮资料.tools/gcu-monster-package-20261206含三份说明before、23,442项开工保护、两包准备/核验/历史及[交付报告](.tools/gcu-monster-package-20261206/result-report.md)；中断后35份检查备份和证据在其continuity-check-20261206。构建沿用.build/gmp，产品、生产PS、旧包/现场/构建保持，旧说明保留before全部原字节。助手写入仅当前D盘工程，无新构建/回归、真实App/UAC/服务设备/当前官方档案凭据/负载、提交推送、删除或新工作树。下一步审阅并确认一次范围后才真实短诊断；以下完整保留此前阶段原文。

## 固定monster短诊断已离线实现并完成核验（2026-12-06）

新增独立monster诊断：一次外层diagnostic/1、一次内部单样本预热及full尝试；CPU本地20秒总预算/合法BEGIN后5秒取先到，250ms目标EMI序列与DTS时间范围对应。原80/95/90°C温控、清理及PS条件80 W恢复保持。5/20秒仅为请求停止预算，不保证物理退出或全流程硬时限；缺口不补0 W、无END不造端点。新包schema3、请求/worker schema2，measurementCompleted恒false，不产生七套成绩或GPU阶段。

78个不同C#精确用例、10组92项PowerShell及四项目Release通过，746部署文件/22必需项/4组DLL一致；旧真实历史只文件CLI exit0/allowed=true。一次独立限定审查0 Critical/0 Important/0 Minor，主代理已全文核对，无第二轮审查。真实类型的假采集清单经正式只文件入口通过，但没有full BEGIN；有效BEGIN后整条真实采集、短诊断实机停止/恢复、物理升温原因和完整CPU→GPU成功仍未验证。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/计划、outputs历史；后台.tools/gcu-pl1-control，采集.tools/main-measurement-2026-11-20/cpu-calibration。本轮[交付报告](.tools/gcu-monster-probe-20261206/result-report.md)及211份备份、20,124项保护、红绿/构建/审查资料位于.tools/gcu-monster-probe-20261206。20,105项未变、19项计划内变化，零缺失/意外变化/新生产原件；四份旧说明保留before全部原字节。

新构建.build/gmp、环境.build/gmpe、子任务临时构建.build/gmpa；旧gfd/gb/gu/gj/grh/rr及包/现场原件保留。只在当前D盘工程写，无本次App/UAC/服务设备/当前官方档案凭据或真实负载、正式Prepare、基准刷新、提交推送、删除或新工作树；最多主代理加一人，代理均已关闭。独立monster基准尚未创建，共同旧基准不代表本轮新输入。下一步先离线固定独立monster基准/候选包及一次现场范围，再确认真实短诊断；以下完整保留此前阶段原文。

## 短时单场景monster诊断方案已离线完成（2026-12-06）

已制定[固定短诊断设计](docs/superpowers/specs/2026-12-06-short-monster-diagnostic-design.md)：一次内部单样本预热及一次monster full尝试，BEGIN接收后5秒/负载session启动前20秒总预算取先到，CPU本地请求停止；75 W、条件80 W及80/95/90°C/50ms目标/100ms上限保持。复用EMI ReadSnapshot增加250ms目标区间能量记录，保留原render边界核验，同实例访问仅在诊断内串行；DTS和负载停止不等待EMI。5/20秒不是物理退出或整个恢复流程硬保证。

有限源码核对没有可靠现成风扇RPM来源，设定100/服务缓存/模式位不作RPM，首版记未知、不装工具或猜EC地址。新方案需要独立负载身份、包schema3/请求schema2、诊断数据与清理字段及历史分支，measurementCompleted保持false、无GPU/正式成绩。原七套与旧历史规则保留，新包/基准须后续单独准备；未实现这些能力，旧b1/966包及许可不复用。

工程src产品、tests回归、docs设计、outputs历史，后台.tools/gcu-pl1-control；[本轮报告](.tools/gcu-monster-diagnostic-design-20261206/result-report.md)、入口/遥测核对、独立方案检查及20,106项保护资料在.tools/gcu-monster-diagnostic-design-20261206。仅本D盘工程文档和纯文件交付核对，三份说明保留before全部原字节；未改产品/温控/输入/构建/包/原件，未App/UAC/服务设备/当前官方档案凭据/负载、构建测试、Prepare/业务CLI、提交推送、删除或新工作树。能力代理和独立方案检查顺序进行，最多主代理加一人。完整CPU→GPU成功与物理升温原因仍未解决。下一步按本设计完成离线实施和必要验证，再固定新包及单次现场范围。以下完整保留此前阶段原文。

## 首套monster温停前的离线核对已完成（2026-12-06）

对966463a6-088b-4bbc-aa1f-35d36a51f9cc/Capture ff7236d3-d34f-4b46-b7f1-c0c941023a72已有原件逐项复算：393个DTS原始值全部匹配，393条安全计时连续对应；最大前样本至判断72.5547 ms，未超过100 ms。末尾125样连续≥90°C，首末经过6.0993085秒，首次95°C按instant触发，与既定规则重放完全一致；没有把6.1秒误作95°C持续时间，停止后的峰值/时长未知。

BEGIN接收到95°C读前为8.6259624秒，内部计分前锚点到该读前为7.8309944秒，均不能当作完整渲染或计分用时。唯一子代理核对两次monster启动分别是内部单样本预热与full尝试，未发现重复full/场景配错；缺END不补造计分边界。未完成套EMI平均47.6794293 W不是瞬时功耗。限定范围未发现明确软件异常，物理升温原因仍未证；用户关于Codex操作动效的说明保留，不以操作时GPU快照归因。

工程src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。本轮[报告](.tools/gcu-monster-stop-analysis-20261206/result-report.md)、393行CSV/图表、8项PowerShell独立数值复算、独立时序报告及20,078项保护资料位于.tools/gcu-monster-stop-analysis-20261206。仅本D盘工程分析和三份说明前置更新，保留before全部旧字节；产品、温控、固定输入、构建、基准和全部既有现场原件保持。未App/UAC/服务设备/当前官方档案凭据/负载、构建测试、Prepare/业务CLI、提交推送、删除或新工作树，最多主代理加一人且已关闭。完整CPU→GPU成功仍未完成。下一步先离线制定短时单场景monster诊断方案，明确可复用的同步功耗/温度与风扇证据，保持门槛，不继续75 W整轮重跑。以下完整保留此前阶段原文。

## 单次共同验收已结束：首套95°C温停并恢复（2026-12-06）

实际RunId=966463a6-088b-4bbc-aa1f-35d36a51f9cc，CPU CaptureId=ff7236d3-d34f-4b46-b7f1-c0c941023a72。普通App于北京时间16:18:23唯一启动，16:22:19唯一共同开始；16:22:49自动Verify通过6,524输入/746部署。四组服务前后、整档及固件80/80/165→75/80/165→75/80/165→80/80/165 W匹配，75/80各一次；模式为游戏Profile-1。

首套393温度样本，起温71°C，约19.414秒后95°C瞬停，发生在monster BEGIN约8.626秒后，前一样94°C；连续≥90°C约6.099秒未到10秒。0完整预热/0计分、无有效CPU成绩、GPU未启动；未完成套47.679 W不是停温瞬时功率。CPU清理/settled及closed/evidenceComplete确认，本轮observed_original恢复和原档案摘要确认，sessionError=null；共同failed、RecoveryBlocked=false保留，正式标志不升级。16:24:58正常完全退出exit0，16:26:40纯文件历史exit0/allowed=true，无相关测量进程或窗口，没有追加设备读回。

用户确认支架、满风扇、交流供电，室温/RPM未知。开始前任务管理器GPU69%–71%、桌面窗口管理器可见约59%；用户说明Codex设备操作动效会使GPU占用升高，已记录，不将操作时截图当静止桌面基线，也不据此归因温停。唯一共同开始至CPU终态前未继续截图/Windows输入，主要读保存文件；不保证整轮GPU零占用。助手没有批准UAC，批准人及准确时刻未观察。一次许可及实际launch已消费，不重跑，b1基准自身仍未执行。

工程src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；本轮19,970开工保护、44业务原件/2PS缓存、授权/观察/历史/独立核对及[执行报告](.tools/gcu-controlled-scope-20261206/acceptance/result-report.md)在.tools/gcu-controlled-scope-20261206/acceptance。只更新说明和执行证据，固定产品/温控/构建/输入/基准及旧现场不改，不测试重建、补跑、提交推送、删除或建工作树，最多主代理加一原件核对代理。助手自写只本D盘，官方服务C盘保存属本次许可。完整CPU→GPU成功仍未完成；下一步暂停75 W整轮重跑，先离线核对本次monster约8.6秒温度与计时窗口，再决定诊断范围，门槛保持。以下完整保留此前阶段原文。

## 固定现场条件后的新一次共同范围已准备（2026-12-06）

已记录用户自述：室温不清楚、支架放置、风扇已手动拉满、交流供电、少量软件及补充名称。实际RPM和CPU/GPU占用未测，不把风扇设置当转速或少量软件当低占用。[新一次范围](docs/gcu-cpu-gpu-controlled-scope-2026-12-06.md)约定保持条件，在获准现场的开始前用任务管理器两次短时快照记录背景占用，并重新确认官方实际游戏Profile-1；没有数据就标记未知，不加采集功能或新百分比门槛。

本轮当前19,956项文件与前轮交付相符；固定b1daf7f9-986f-470f-9743-2a8cb04df1a1的6,524输入摘要、实际746部署路径及运行时匹配，基准未执行，可继续作输入参照，不新建Prepare或修改app-input-baseline。新实际RunId仍由App生成，自动普通权限Verify后唯一UAC；不执行基准或旧2a3b包、不复用旧许可。75 W、条件80 W恢复及80/95/90°C规则保持，完整CPU清理/原恢复/保存后才GPU。本轮未重跑历史业务CLI，未来现场开跑前仍必经历史检查。

工程src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；条件、三份说明备份、保护/基准核对、独立范围核对及[报告](.tools/gcu-controlled-scope-20261206/result-report.md)在.tools/gcu-controlled-scope-20261206。助手仅本D盘工程文件与文档操作，无App/UAC/官方界面/设备服务/当前配置/负载、构建测试、产品改动、基准刷新、提交推送/删除或工作树。现场acceptance尚未创建或使用；完整CPU→GPU成功仍未完成。下一步确认本份具体范围后才一次现场，含官方服务C盘档案/日志例外，助手写入仍限工程。以下保留此前原文。

## 两次75 W CPU运行的离线比较已完成（2026-12-06）

成功11c与温停2a3b的前三套完整预热对比：平均温度84.24→85.43°C（+1.18°C），render窗口EMI平均功耗52.86→50.18 W（−2.68 W），预热均分82.1901→73.1409 samples/min（−11.01%，不是正式成绩回退证明）。窗口内温差仅+0.16°C，窗口外+3.24°C；窗口外含加载/切换/清理，不能称纯空闲。第四套两次起温均77°C，本次junkshop开始附近首次95°C触发既定瞬停；原始0x88050803复算一致，停止后无后续温度，不能断言只持续一帧或已知实际峰值。

33,026个样本、11套温度/EMI复算一致，PowerShell与Python分别复算前三套关键指标一致。独立条件核对28份原件摘要通过：完整Profile、保存风扇值、负载资产和温控相同，3份PS/2个DLL及App入口不同；实时风扇、室温、背景负载缺失，物理原因仍未证。95/90/80°C规则保持，不把全零MainOption相同当作内容有效，不将预热差异归因为散热故障、App开销或传感器错误。

工程src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；本轮19,928项保护、分析脚本、CSV、曲线、独立条件核对及[比较报告](.tools/gcu-thermal-comparison-20261206/result-report.md)位于.tools/gcu-thermal-comparison-20261206。仅本D盘工程已有文件分析与说明同步，未改产品/固定输入/基准，未App/UAC/服务设备/当前档案/负载/构建/测试/Prepare或业务CLI，不提交推送/删除/建工作树。完整CPU→GPU成功验收仍待完成。下一步先固定并记录散热、环境和背景占用等条件，保持阈值，再明确新一次现场范围；没有新增现场许可。以下完整保留此前阶段原文。

## gfd单次共同验收已结束：第四套预热95°C温停并恢复（2026-12-06）

实际RunId=2a3b9e21-0fcf-479c-b83d-04680c536ddf，CPU CaptureId=58b1a6fa-0bbe-4086-9cca-02b851aafc8f。用户已确认实际游戏Profile-1与降温准备；App于北京时间15:15:29唯一启动，15:18:02唯一有效开始，15:18:33自动Verify通过后进入后台。6,524输入/746部署与b1固定基准匹配；服务前后、整档和固件四组80/80/165→75/80/165→75/80/165→80/80/165 W。前三套预热完整，第四套瞬时95°C触发既定温停，零计分套、无有效CPU均分，GPU未启动。

CPU清理/settled、closed/evidenceComplete确认，本轮原恢复observed_original，sessionError=null；共同failed、RecoveryBlocked=false保留。15:30:17正常完全退出exit0，15:30:43纯文件历史exit0/allowed=true/reasons=[]，无测量进程或窗口；未追加设备读回。助手没有批准UAC，批准人及准确时刻未观察；首次坐标点击因滚动未稳落在状态文本，复核未运行后按钮才产生唯一RunId，两条过程记录保留。本次许可和launch已消费，不补跑；输入基准b1自身仍未执行。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。本轮19,815项开工保护、50份业务原件摘要和2份正常PowerShell缓存、授权/UI/输入/历史/独立核对及[验收报告](.tools/gcu-gfd-package-20261206/acceptance/result-report.md)在.tools/gcu-gfd-package-20261206/acceptance。助手成功写入仅本D盘工程；官方服务C盘副作用属于本次许可。固定实现、构建、基准及旧现场不改，不重建/回归、提交推送、删除或建工作树，最多主代理加一人。

温停与条件恢复路径已实际执行，完整CPU→GPU成功仍未完成，正式能力不升级。下一步先离线对比本轮与上次成功CPU运行的温度及功耗记录，再决定下一次验收准备，保持温控阈值不变。以下保留此前阶段原文。

## gfd新输入基准与单次共同验收范围已离线准备（2026-12-06）

已唯一一次Prepare新输入基准b1daf7f9-986f-470f-9743-2a8cb04df1a1，package.json原始SHA-256为4D463D940C9EF6BF2F438B518AE42A593616B97B8117BC9B4C63742DFF1E2CB8，1,360,767字节、6,524项输入匹配。746项gfd部署文件与上轮最终清单相同，rr四可信组件仅文件摘要核验一致。独立app-input-baseline.json已明确改绑本基准，旧9bf1指针原字节备份、旧包原件保持；App不自动刷新基准。纯文件历史exit0/allowed=true/reasons=[]，最终只文件核验exit0；基准仍prepared，无launch/results/staging/共同JSON，不代表当前设备状态。

[新一次范围](docs/gcu-cpu-gpu-gfd-scope-2026-12-06.md)已写明：后续范围确认后由用户先确认官方实际游戏Profile-1，必要的官方操作及C盘副作用纳入范围，关闭官方窗口并自然降温；普通App游戏页不切模式。App另生成实际RunId，自动Prepare与普通权限VerifyPrepared通过后才唯一UAC，不执行基准自身、不靠人工抢UAC空档。75 W后初温检查及全部温控/条件恢复保持，CPU完整退出、清理与本轮原恢复确认、检查点保存后才GPU。MainOption最初写零来源仍未证，不加门槛、不修官方配置；完整共同成功仍待新现场。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control；本轮19,779项保护、四份before备份、一次Prepare、输入/部署/历史/范围核对及[交付报告](.tools/gcu-gfd-package-20261206/result-report.md)在.tools/gcu-gfd-package-20261206。只允许三份说明和独立基准指针更新，新构建沿用gfd/gfde，旧构建/包/现场原件保持。含主代理最多两并发，限定范围核对已完成并关闭。

本轮仅D盘工程内离线准备，未改产品/生产PS、重建或重复回归，未真实App/UAC/官方控制台/服务/设备/当前档案凭据/CPU或GPU负载，不提交推送、删除原件或建工作树。下一步针对本份新范围确认一次现场后，先完成实际模式确认与自然降温，再进行一次完整CPU→GPU验收；本轮没有执行新现场。以下保留此前阶段原文。

## MainOption有限调查及模式拒绝提示已离线完成（2026-12-06）

新读取器在原件核验后解释当次模式拒绝，并在界面原件列表前显示“办公模式、要求游戏Profile-1、程序内游戏仅切换查看页”。未发功耗请求时说明无需恢复，未测量时不显示75 W成绩说明；普通错误及保存组合错误去重，另外的保存/取消错误保留。新信息仅为每次重读的暂态Validation，旧Stage/泛化Error、共同格式1/2、恢复判据和警告锁存保持。真实c6失败记录已用新Core只文件重读通过，原字节不变，不代表当前设备状态。

MainOption有限历史6次真实运行17份副本均414字节全零，最早结构化证据为北京时间11月17日00:59:21；既有官方离线代码按JSON文本使用，当前读取/克隆/保存链非零往返10/10通过。最初写零来源仍未证，不能把全零定为本次模式拒绝根因，也未加新运行门槛。

4个新行为用例红转绿，最终19个不同C#精确回归、30项PowerShell及四项目Release通过；一次独立审查0 Critical/0 Important/1 Minor，唯一重复展示问题已同轮红绿修复，无第二次独立复审。工程src产品、tests回归、docs设计、outputs历史，后台.tools/gcu-pl1-control；183份备份、18,129项保护清单、调查/构建/审查及[交付报告](.tools/gcu-failure-details-20261206/result-report.md)在.tools/gcu-failure-details-20261206。两份本轮清单漏列的旧staging PS缓存与上轮收尾摘要一致，单独记录来源，不补造开工证明。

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

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/范围、outputs历史；后台.tools/gcu-pl1-control。本轮13份before备份、16,637项保护清单、红绿、审查和[交付报告](.tools/gcu-prelaunch-gate-20261206/result-report.md)在.tools/gcu-prelaunch-gate-20261206，新构建/环境为.build/gb和.build/gbe，旧gu/gj/grh/rr及7e5/918等包和现场原件保留。Windows实施代理401无产出由主代理接手，收尾独立审查代理正常完成并关闭。

本轮仅D盘工程内离线代码/测试/构建/基准准备，未真实App/UAC/设备/服务/当前官方档案/凭据/负载，不提交推送、删除原件或创建工作树。下一步按[新一次范围](docs/gcu-cpu-gpu-prelaunch-scope-2026-12-06.md)确认后，让机器自然空闲降温，再进行一次真实共同CPU→GPU验收，80°C门槛不变；旧918许可已消费。本轮尚未执行新现场。以下保留此前阶段原文。

## 修复后的真实App单次验收已结束：初温拒绝并恢复（2026-12-06）

实际RunId=91843c4b-588b-4f39-8330-e5f081e43bc9，CPU CaptureId=61d4c619-7eb5-4245-bf29-75fb92103613。普通App于01:24:46启动、01:26:04仅开始一次；Prepare完整保留四个U+200B，路径/编号/SHA校验成功。服务前后/整档/固件80→75→75→80 W，PL2/4保持80/165；75应用后首套初温81°C超过80°C门槛，未启动场景测量，GPU未运行。清理及本轮原恢复observed_original已确认，profile/MainOption恢复原字节；共同结果failed、无成绩，正式能力不升级。01:28:08正常完全退出exit0，01:29:07纯文件历史exit0/allowed=true，无相关测量进程或窗口。

本次UAC前人工比对没有完成：脚本结束时已有launch，退出1；助手未观察或操作UAC批准，原因/操作者未知。事后6,524项输入/runtime/scope与7e5基准匹配，不能倒填启动前成功。一次尝试和launch已消费，不重跑；基准7e5本身未执行。下一步先离线将实际包与基准比对设为提权前必经步骤，再定降温后的新验收范围，80°C门槛保持。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control。本轮16,308项开工保护、42份运行原件摘要、输入/历史/退出及报告在.tools/gcu-encoding-fix-20261206/acceptance。原件核对代理被HTTP403拒绝并关闭，主代理核对，不称独立复审通过。助手仅当前D盘工程写入，官方服务C盘副作用属本次许可；无改实现/构建/复测/补跑/提交推送/删除原件。以下保留此前阶段。

## 中断后交付检查已完成（2026-12-06）

上一轮编码修复的15项C#、19项PowerShell和4个Release成功日志均有据；746项部署、14,920项交付文件在检查时全部匹配，零缺失或意外变化。原纯文件核验再次通过6,524项输入，新包仍未launch/results。初期摘要文本差异经同进程比较及实际运行核对，未形成文件或脚本缺陷，详情见[本次检查](.tools/gcu-encoding-fix-20261206/continuity-check-20261206/result-report.md)。

工程src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control，检查资料在.tools/gcu-encoding-fix-20261206/continuity-check-20261206。本次仅文件核对及说明同步，原核验脚本刷新文件核验报告；未改代码/包、重建/Prepare或执行App/UAC/设备/服务/负载。现场仍需按已准备范围另行确认。以下保留此前阶段结论。

## 共同入口编码修复已完成，新输入基准仅prepared（2026-12-06）

本轮用真实隐藏PowerShell子进程复现默认代码页936使工程路径四个U+200B丢失，CPU入口一行固定无BOM UTF-8；路径/编号/摘要校验保持。启动失败显示已保存且经读取校验的startup-result位置，共同结果写入目标和旧历史规则不变。15项不同C#、19项PowerShell定向回归通过；Tests/CPU/Host/App Release零警告错误，746项部署文件、22必需项及4组DLL一致。限定独立审查报告已落盘、主代理已全文核对；审查后仅规范化一处跨层测试期望路径并通过单项验证，不称二次独立复审。

新输入基准包7e5fdf4e-2404-4fbd-9900-fc5f76188d88，SHA-256为C6F5B7EF45F37495318CCB47A02DBFC584140637926213D8C6E75274E9627535；1,360,017字节、6,524输入匹配，rr四可信组件摘要保持。Prepare仅一次，prepared、executed=false、无launch/results/共同JSON；新gu纯文件历史exit0、allowed=true、reasons=[]。这只说明文件准备完成，不代表当前硬件状态。App未来仍生成自己的新RunId=PackageId，唯一UAC批准前用本轮Verify-PreparedInputs.ps1核对完整输入/runtime/scope及staging；不运行基准包或旧72/555包。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史；后台.tools/gcu-pl1-control。本轮备份、14,920项保护基线、红绿、审查和[交付报告](.tools/gcu-encoding-fix-20261206/result-report.md)在.tools/gcu-encoding-fix-20261206，新产物/obj为.build/gu、构建环境为.build/gue；旧gj/grh/rr及所有现场原件保持。只写本D盘工程，无真实App/GUI/UAC、设备/服务/当前官方档案/凭据或CPU/GPU负载，不提交推送、删除旧原件或创建工作树，含主代理最多两并发。下一步针对[新一次范围](docs/gcu-cpu-gpu-joint-scope-2026-12-06.md)确认后进行一次真实App CPU→GPU完整验收；本轮没有新现场许可。以下为此前阶段历史。

## 真实App共同测量在UAC前失败，已正常退出（2026-12-06）

用户确认一次现场范围后，本轮普通App PID4628于00:14:35启动，00:18:28仅点击开始一次，实际RunId=5556306e-b849-4f58-ac93-502f4e06db0f。新包Prepare成功、6,524项输入与72基准一致；包SHA-256为DFF2550B3A668D1E8565C078E6F82828B5C1B8AD6FDAB73D9E4CAF7B95E2378F。prepare.stdout.log把工程路径四个U+200B写成字面U+003F，App完整路径校验以InvalidDataException拒绝；staging start.json包SHA仍null，startup-result保留failed。无UAC、launch/results、CPU/GPU采集或75/80 W请求；没有恢复流程或共同成功，基准包未执行。

00:20:28通过窗口“完全退出”正常exit0，相关测量窗口/进程为空；00:21:53纯文件历史exit0/allowed=true、reasons=[]、stderr空。App初始化读取BIOS/CPUID/NVML身份已发生，不能称全轮零设备读取；当前功耗未新读，官方服务C盘保存例外本次未使用。已定位标准输出丢字符及拒绝边界，具体默认代码页/宿主成因尚待离线子进程复现。界面显示预计共同JSON路径，但实际仅保存staging/startup-result.json，该展示差异也保留证据。

工程为WinUI3/C#性能测算：src产品、tests回归、docs范围、outputs历史，后台.tools/gcu-pl1-control，沿用.build/gj。授权、14,867项开工保护、UI/退出/历史、字节核对、独立文件核对及[报告](.tools/gcu-joint-package-20261205/acceptance/result-report.md)在.tools/gcu-joint-package-20261205/acceptance。助手仅写本D盘工程，无实现修改/构建/复测/重试、提交推送、删除原件或新工作树，最多主代理加一原件核对代理。本次尝试已结束，不补跑；下一步离线修复标准输出编码并加真实子进程回归，保留路径校验、纠正失败保存位置显示，重建新基准后再定现场范围。以下为此前阶段历史。

## 共同CPU→GPU输入基准包与单次范围已离线准备（2026-12-05）

本轮只调用既有Prepare一次，生成输入基准包72effea8-95a1-4dd4-a567-4b59729bd1d9，原始SHA-256为E55427092873783CB21241C74E251A56D980B941A2801EC40664C84AF19AE66A；1,360,017字节、6,524项输入（含746项实际App部署文件）全部匹配，rr四个可信组件摘要一致。新gj纯文件历史exit0、allowed=true、reasons=[]。包仅prepared，未launch，无本包results或共同记录；不代表当前设备状态。

现有App开始时会生成自己的新RunId=PackageId，本基准不是UI可选运行编号。未来一次共同验收须在该App唯一UAC批准前，按本次界面编号用Verify-PreparedInputs.ps1核对新包完整输入/runtime/scope及staging绑定；不同则拒绝、不重试。基准包本身不执行，不能用直接CPU RunPrepared冒充共同入口。具体CPU七套/条件恢复、GPU当前设置/温停、停止退出和官方服务C盘档案/日志例外见[一次范围](docs/gcu-cpu-gpu-joint-scope-2026-12-05.md)，本轮未获现场许可。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/范围、outputs历史，后台.tools/gcu-pl1-control；本轮备份、14,846项保护基线、包/部署/历史核对、只读范围核对及[交付报告](.tools/gcu-joint-package-20261205/result-report.md)在.tools/gcu-joint-package-20261205。四个已知模拟目录70文件纳入本轮保护，不补证前轮35文件缺口。仅本D盘工程文件写入；未改实现、重建或重复回归，未App/GUI/UAC/RunPrepared、服务/当前设备/官方档案/凭据或真实负载，不提交推送、删除旧原件或新建工作树，含主代理最多2并发。下一步确认具体范围后进行一次真实App CPU→GPU完整验收。以下为此前阶段历史。

## 后台CPU共同入口已完成整轮离线实现（2026-12-05）

已完成六项接线：共享CPU清单、后台原件读取、共同格式2/旧格式1兼容、Windows启动与停止等待、App保存展示、跨层验证。PS继续独占功耗控制；CPU完整退出、清理与原恢复确认、检查点保存成功后才GPU。CPU前只有staging，保留全部历史检查。未核实失败可按同包后来原件重读但原失败字节不变，旧startup-result不能遮蔽真实launch；不自动续GPU。

最终48个C#精确用例、10组138个PS用例通过；Tests/CPU/Host/App Release零警告错误，746项部署输入、22必需项和4组DLL一致，新纯文件历史exit0/allowed=true。唯一独立代码审查提出两项Important，主代理同波修复并完成红绿，不称二次独立复审通过。另修正CpuIntegration嵌套导入后落盘位置，后续只写evidence测试目录；四个已有模拟results原件保留，其中两旧目录35文件漏收于开工基线，两本轮目录新增35文件，来源核对及70项事后快照单独记载，不补造开工证明。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计计划、outputs历史，后台.tools/gcu-pl1-control；[本轮交付报告](.tools/gcu-joint-entry-20261205/result-report.md)及备份/红绿/审查/保护资料位于.tools/gcu-joint-entry-20261205，构建.build/gj、缓存.build/gje。旧grh/rr、包和现场原件保留。没有新正式Prepare/RunPrepared、UAC/GUI、服务/设备/当前官方档案/凭据或真实负载，不提交推送、删旧文件或新建工作树。新共同链路尚未现场验证，多档扫描、GPU调频、真实平均频率、正式推荐未开放。下一步离线固定新构建包并制定一次共同CPU→GPU现场范围，现场另行确认；以下保留历史进展。

## 后台CPU共同入口正在修复收尾审查问题（2026-12-05）

整轮接线、45项C#与138项PS定向回归及四项目Release已完成首轮验证。唯一独立审查确认Unknown失败记录重读、旧启动失败遮蔽后来同包launch两项Important，正在补磁盘往返回归并同波修复，不安排第二次独立复审。另对保护基线外四个results目录仅文件追溯，不移动/删除/重标。src产品、tests回归、docs计划、outputs历史；本轮资料.tools/gcu-joint-entry-20261205，产物gj/缓存gje。当前尚未宣称整轮完成，无新现场或正式Prepare/RunPrepared。以下为此前进展。

## 后台CPU共同入口已接线，正在离线总验证（2026-12-05）

任务1–5已实现：共享CPU清单、后台独立结果和共同格式2、旧历史兼容、Windows固定包启动/停止等待、CPU后首次共同保存及来源展示。新增/相关定向回归已分项通过，Task6正在执行总验证与一次独立限定审查，尚未宣称整轮完成。PS历史/CPU产物和App部署绑定gj，旧grh/rr及全部现场原件保留。src产品、tests回归、docs计划、outputs历史；本轮资料.tools/gcu-joint-entry-20261205，缓存.build/gje。无设备/服务/UAC/GUI/真实负载或正式Prepare/RunPrepared，不提交推送或删除。以下为此前阶段记录。

## 共同入口实施进展：共享CPU读取已通过（2026-12-05）

六项离线接线实施中：任务1共享清单读取已实现，缺接口编译红灯后Tests Release零警告错误，10项精确用例通过；任务2后台原件读取进行中，其余任务尚未完成。src产品、tests回归、docs设计计划、outputs历史；本轮记录.tools/gcu-joint-entry-20261205，产物.build/gj，环境.build/gje。无服务/设备/UAC/真实负载或正式Prepare，不提交推送、删除旧原件。以下为此前状态。

## 后台CPU共同入口正在离线实施（2026-12-05）

用户已确认六项实施计划，本轮进行共享清单读取、后台原件核验、共同格式2、Windows启动停止适配、App保存展示和跨层离线验证。当前已备份291份源码/说明并记录12534项保护基线，尚未完成实现。工程为WinUI3/C#性能测算：src产品、tests回归、docs设计计划、outputs历史，后台工具在.tools/gcu-pl1-control；本轮资料在.tools/gcu-joint-entry-20261205，新构建及缓存使用.build/gj与.build/gje。只写本D盘工程，无设备/服务/GUI/UAC/真实负载或正式Prepare，不提交推送、删除旧原件或创建工作树；最多主代理加一子代理。以下保留此前阶段历史。

## 后台CPU共同入口实施计划已编写（2026-12-05）

用户确认上一轮设计后，本轮仅制定[离线实施计划](docs/superpowers/plans/2026-12-05-gcu-cpu-gpu-entry.md)，分六项：共享CPU清单读取、后台原件/恢复核验、共同格式2与历史兼容、Windows启动停止和新产物绑定、App保存展示、跨层离线闭环。计划明确RunId=PackageId、完整PS终态和CPU检查点后才GPU；新产物拟用gj/gje，当前未创建，旧grh/rr及原件保持。

已按源码纠正设计中的共同文件名为RunId:D（后台目录仍N），并明确QPC/逐核覆盖中的非阻断诊断不升级为新成绩条件。任务各有接口、文件、精确用例和停止条件；计划尚未实施。子代理核对请求被服务端content_filter拒绝，已关闭且不重试；主代理完成只读核对和计划自审，不声称本轮独立审查通过。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计/计划、outputs历史，后台工具在.tools/gcu-pl1-control；本轮备份、12534项保护基线、入口核对、自审与交付记录在.tools/gcu-joint-plan-20261205。仅本D盘工程文档写入，不改实现、不构建/测试/业务CLI/Prepare，不访问服务/设备/官方当前档案/凭据、GUI/UAC/负载或设置，不提交推送、删旧原件或新建工作树，最多主代理加一子代理。下一步审阅计划后完成整轮离线实现与必要验证，任何现场运行另定新包和一次范围。以下为此前阶段历史。

## 后台CPU接入共同入口的离线设计稿（2026-12-05）

本轮按用户接受的下一步完成后台CPU→现有GPU共同入口的离线设计稿，见[设计文档](docs/superpowers/specs/2026-12-05-gcu-cpu-gpu-entry-design.md)。推荐PS保留唯一功耗控制权，C#负责一次隐藏提权、正常停止等待、共同保存和展示；RunId=PackageId，CPU/GPU各自CaptureId。CPU全流程退出、清理与恢复确认后才发布共同CPU检查点，保存成功再GPU；CPU前仅预留staging，避免共同running文件触发PS历史自锁，全部历史检查保持。

设计新增后台独立结果与共同格式2，旧格式1/窗口恢复规则保留；共享既有GCU原件校验和纯CPU清单解析，测量完整、清理、恢复分别判断。后续独立恢复只影响历史安全，不改旧失败、不续GPU。当前仅设计，新增接口、助手分支、格式和共享解析均未实现，尚无新实施或现场验收结论。

工程为WinUI3/C#性能测算：src产品、tests回归、docs设计、outputs历史；后台工具在.tools/gcu-pl1-control。本轮说明备份、12522项保护清单、前后台契约及独立方案检查在.tools/gcu-joint-design-20261205。只写本D盘工程，不改实现、不运行构建/测试/Prepare/历史CLI，不访问服务/设备/官方当前档案/凭据、GUI/UAC/负载，不提交推送或删除旧原件；含主代理最多2并发。11c包及一次许可已消费。下一步审阅本设计并制定离线实施计划；以下为此前阶段历史。

## 心跳修正CPU包单次验证通过，原80 W恢复已确认（2026-12-05）

用户授权的11c2870c-9725-4ebf-800d-a05661f8062a包已于北京时间03:12:28–03:31:12单次执行。服务前后/整档/固件四组为80/80/165→75/80/165→75/80/165→80/80/165 W，75/80各一次；恢复整档和MainOption原字节等于本轮基线。CPU CaptureId 64c424cb-26a9-413b-ba67-16004fbeb373，4预热+3计分共7套21场景完整，三套总分均值83.805790 samples/min，极差/均值3.1735%。21989温度样本起温77°C、最高94°C，未触发温停；测量、清理、退出均确认。

结果diagnostic_completed/observed_original，closed/evidenceComplete/measurementCompleted/cleanupConfirmed/settled=true，errors空且sessionError=null。一次连接/订阅、36次心跳均有响应、8次查询和75/80各一次；包装9928、入口16412、CPU15724及相关负载退出。03:32:16纯文件历史CLI exit0、allowed=true、reasons=[]。末组固定读回已结束，无追加设备读取；成功只证明本次正常完整路径，正式能力标志不升级，实际平均频率仍为空。许可和launch已消费，package中的prepared字段仅保留原准备字节，不可复跑。

工程仍为WinUI3/C#性能测算：src产品、tests回归、docs设计/范围、outputs历史；后台工具.tools/gcu-pl1-control，results同编号为控制原件，.tools/blender/results下本CaptureId为采集原件，acceptance同编号保存授权/包装/保护/收尾及[执行报告](.tools/gcu-pl1-control/acceptance-11c2870c97254ebf800da05661f8062a/result-report.md)。5778固定输入加包/包装/引导共5781项摘要全部不变；助手只写本D盘，官方服务C盘保存属此次例外。未改实现、构建、追加回归、提交推送或删除旧原件，最多主代理加一个原件核对代理。下一步建议以本次完整证据为基础，离线设计后台CPU链路与现有CPU→GPU共同入口的接线。以下保留此前历史。
## 心跳预算与首错记录已离线修正，新CPU包仅prepared（2026-12-05）

用户批准后，PersistentMqtt仅把PINGREQ发送预算与100毫秒普通轮询分开，严格发送25秒/响应25秒保持；SessionRunner/RunEvidence将首个安全sessionError五字段写入Finished和completion，正常null，不带消息、堆栈、完整路径或凭据。完整两心跳假CPU流程清理并恢复假80 W，9组134项不同定向回归通过，独立限定审查无具体缺陷；077现场唯一根因仍未证。没有改C#、温控、恢复或历史判据。

新CPU包11c2870c-9725-4ebf-800d-a05661f8062a，SHA-256为3696B5C13F262488300BA6C48B930A8DE90E74C0F8FD3AE458C687EEF04FB431，5778输入全部匹配；相比已消费077仅三份生产脚本变化。prepared且无launch/results，未获新实机许可。现有.build/grh纯文件历史CLI exit0、allowed=true、reasons=[]，737恢复继续被采纳、旧077失败原件保持。

工程仍为WinUI3/C#性能测算：src产品、tests回归、docs设计和范围、outputs历史；后台工具.tools/gcu-pl1-control，本轮备份/红绿/审查/保护和[交付报告](.tools/gcu-heartbeat-fix-20261205/result-report.md)位于.tools/gcu-heartbeat-fix-20261205。新[单次范围](docs/gcu-cpu-heartbeat-scope-2026-12-05.md)已写具体包、温控和条件恢复。助手仅本D盘工程写，最多主代理加一并发，不访问设备/服务/官方档案/凭据、GUI/UAC/负载/功耗，不构建C#、提交推送、删除或创建新工作树。下一步审阅新范围后另行确认一次正常完整CPU现场验证；本轮没有执行现场命令。以下为此前阶段记录。

## 077独立恢复单次成功，历史检查已采纳（2026-12-05）

用户同意7376436f-c643-461d-94a7-7a0a896e1809固定包范围后，北京时间02:40:15–02:40:26完成一次隐藏管理员包装。Current服务前后/整档/固件均75/80/165 W，身份及恢复前条件一致，只请求一次80 W；Restored三路均80/80/165 W，比较匹配且读取器关闭。diagnostic_completed、observed_original、closed/evidenceComplete=true、errors空；入口exit0。一次连接/订阅、四查询与一次80请求，无75请求、CPU/GPU负载、重连或重跑。

02:41:23现有.build/grh纯文件历史CLI exit0、allowed=true、reasons=[]，077原failed/unconfirmed未改；本次独立恢复按077 RunId被严格采纳。包JSON的prepared/executed=false仍是原准备字节，launch.once已消费，不能复跑。包装24888及相关进程已退出，前后6条连接保持，仅新增TIME_WAIT。此后未追加服务/档案/固件读取，不把末组观察当作未来状态保证，正式验证标志保持false。

工程仍为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；后台工具.tools/gcu-pl1-control，recovery-checks/737同编号保存恢复原件，acceptance-737同编号保存许可、包装、输入、进程/连接及[执行报告](.tools/gcu-pl1-control/acceptance-7376436fc643461d94a77a0a896e1809/result-report.md)。助手只写本D盘工程，官方服务C盘整档/日志副作用属本次许可。未改固定脚本/产品、构建、追加回归、提交推送或删除，含主代理最多两并发。下一步只做心跳发送预算与安全错误落盘的离线修正，再决定后续CPU验证。以下保留此前阶段。

## 077独立恢复包已离线准备，心跳发送截止点候选已复现（2026-12-05）

新恢复CheckId为7376436f-c643-461d-94a7-7a0a896e1809，SHA-256为70C03EE9D178852F88093475DCF241FDF231C53BDB1A08BFB2A255C3F330523F；50输入含077的29来源原件全部匹配。prepared、executed=false，无launch或对应恢复观察，当前功耗未新读回。现有纯文件历史CLI仍exit1、allowed=false，唯一077写后恢复未确认；旧6eba/c4及077失败原件保持。

恢复工具仅新增显式固定SourceRunId选择（默认仍6eba），运行来源由包绑定不可覆盖；077额外核验中止预热的worker/管道/进程/计数器关闭及套输出摘要。新旧来源、包装和整合定向125/125，既有协议30/30与读取截止点6/6通过。两组完整假CPU对照证明：第二次心跳在普通100ms轮询末尾写出后，严格预算可能在读取响应前faulted并导致假75未恢复；现场未保存底层异常，不能认定唯一根因。正式PersistentMqtt及CPU流程本轮未改，恢复包不走CPU轮询。

工程仍为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；.tools/gcu-pl1-control保存后台工具/包/原件，.tools/gcu-heartbeat-recovery-20261205保存本轮备份、红绿、模拟与保护。[新现场范围](docs/gcu-independent-recovery-scope-2026-12-05.md)已具体到本包，任何新设备读回/条件80 W及服务C盘保存须另获一次许可。本轮仅D盘工程内离线工作，不连接服务/当前设备/凭据/档案，不UAC/GUI/负载/构建/提交推送/删除。含主代理最多2并发，实施及限定审阅顺序进行。以下保留此前阶段。

## 077CPU包单次失败，恢复未确认（2026-12-05）

用户明确按上一轮建议执行后，077ce1b9-3a45-41c6-ab57-8522815742b7包已于北京时间02:06:17–02:07:44执行一次UAC。Baseline与Applied的服务前后/整档/固件均80/80/165→75/80/165 W；75请求一次。CPU CaptureId=9f2db202-161d-4106-95c7-219e38a231e8，monster渲染已完成，junkshop内部预热时取消，首套未完成、无有效总分；worker:observation_failed触发既有取消清理。起温79°C、1170样本最高93°C，thermalStop=null。协议一连接/订阅、5个PUBLISH、两次pingreq而仅一已记Pingresp，第二次心跳后无响应记录，底层异常未保留，不能认定心跳超时/服务断连或旧缺陷复发。

work.settled/cleanupConfirmed、closed/evidenceComplete=true；BeforeRestore invalid、restoreAttempted=false、recovery=unconfirmed。最后成功观察为75/80/165 W，不是退出后新读回。包装19812/入口27084/CPU26356和相关负载均退出；六条原监听/连接保持。02:09:44现有--check-measurement-history exit1、allowed=false，唯一原因为本次077写后恢复未确认；旧6eba/c4不改、不能借旧恢复解锁新RunId。

本轮只新增执行证据与同步说明，固定5,778输入加包/包装共5,780项摘要一致；没有改实现、构建、复测、重连/负载重跑或追加固件/设置，不提交推送/删除。官方服务C盘整档/日志例外仅本次，助手自写在当前D盘工程；含主代理2并发，子代理只读包装和收尾。WinUI3/C#工程src产品、tests回归、docs范围、outputs历史；acceptance-077ce1b93a4541c6ab578522815742b7保存授权/包装/摘要/报告，results同编号和上述CPU Capture目录保留26份原件。许可和launch已消费。下一步优先离线核对第二次心跳附近的接收路径，并准备本次RunId的新无负载独立恢复包；新现场读写须另获针对新包的许可。以下保留历史。

## 新CPU固定包和单次范围已离线准备（2026-12-05）

用户批准下一步后，仅调用现有Prepare一次，生成077ce1b9-3a45-41c6-ab57-8522815742b7。包SHA-256为28C95795B5EB853877508DF7745BBE33F9D33E818A577F7400B4938593BEA288，1,182,752字节；5,778项完整输入清单、宿主和范围匹配，无launch.once、launch-completion或本包results。CPU/历史绑定.build/grh；.build/rr四DLL经纯文件SHA/MVID核验匹配。PS宿主7.6.9/.NET10.0.14/X64，独立CPU dotnet本地Microsoft.NETCore.App为10.0.15，其依赖已绑定。新包较6eba新增历史脚本及190项运行依赖，grh四项替代gci四项，另七脚本为此前修正；本轮均未改动。

本轮精确--check-measurement-history exit0、allowed=true、reasons=[]、stderr空；这是历史文件结论，不是当前设备读回。旧6eba仍failed/unconfirmed，c4恢复及旧包保留。一个子代理完成温控/停止/恢复范围核对，无新增源码阻断。首套前>80°C拒绝发生于75 W之后；>=95°C或>=90°C满10秒停，计时按套；清理未知不进恢复，正常取消只用本包cancel.request并等待。详细范围和成功判据见docs/gcu-cpu-diagnostic-scope-2026-12-05.md。

工程仍为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；.tools/gcu-pl1-control保留后台包/原件，.tools/gcu-cpu-package-20261205保存本轮说明备份、摘要、纯文件CLI与独立核对。只写当前D盘工程；未改产品/工具实现、不构建或重复测试、不连接服务/读当前档案凭据设备、不GUI/UAC/负载/功耗设置，不提交推送或删除，含主代理2并发。当前只完成离线准备；下一步针对本包一次UAC、真实CPU负载和官方服务C盘档案/日志例外取得明确许可，再运行固定命令。以下保留历史阶段状态。

## 独立恢复已接入共享历史检查（2026-12-05）

用户批准的离线历史采纳已完成。GcuDiagnosticHistory直接核对独立恢复包、CheckId/旧RunId、完整来源SHA、服务/固件/原档案字节、关闭与协议请求记录；每个已启动恢复都须成功。旧CPU退出/清理、其他run和旧UI恢复凭据继续检查，App写前重检保持。真实c4恢复现在被认可，最终纯文件CLI exit0、allowed=true、reasons=[]，生产PS包装亦通过；旧6eba原件仍failed/unconfirmed，未改成成功。

71个C#精确用例、29项PS包装回归通过，Tests/CPU/App Release均0警告错误；一次独立只读审查无缺陷。5084旧文件和c4的48输入摘要一致，旧.build/gci/.build/rr及已消费包保留。工程为WinUI3/C#性能测算：src产品、tests回归、docs设计、outputs历史；本轮备份/报告在.tools/gcu-recovery-history-20261205，新产物.build/grh、缓存.build/grhe，MeasurementHistory公共路径已同步。

只写本D盘工程，未连接服务、读取当前设备/官方档案/凭据、GUI/UAC/功耗或真实负载，不运行无过滤测试，不提交推送或删除旧原件。通过历史检查不构成新实机许可。下一步先离线准备新CPU诊断固定包并审阅温控/停止/恢复范围；当前完整结论见[交付报告](.tools/gcu-recovery-history-20261205/result-report.md)。以下保留此前历史阶段状态。

## c4 单次独立恢复已观察到原80 W，旧历史限制保持（2026-12-05）

用户同意后，固定c4e156b0-1017-4529-a800-b9d9a0107f3a包于北京时间01:09:02–01:09:10执行一次。Current服务前后/整档/固件均75/80/165 W；发送前身份与全部条件匹配，只请求一次80 W，Restored三路均80/80/165 W，profile/MainOption原字节与旧Baseline相同。入口PID10776退出0，diagnostic_completed、observed_original、closed/evidenceComplete=true、errors空，两次固件读取器关闭成功。一次连接/订阅、四查询、一次80请求，零75请求、无负载或重跑。

48输入、27旧来源及既有2430保护文件摘要匹配。旧6eba失败/launch不改，现有纯文件历史CLI仍exit1、allowed=false；本次独立证据尚未接入历史采纳，正式标志保持false。本包launch与单次许可已消费；package.json中prepared/executed=false仅为原始准备记录。收尾未追加服务或设备读取，没有第二次独立代码复审。

工程仍为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；后台工具.tools/gcu-pl1-control，recovery-checks/c4同编号保存原件，acceptance-c4同编号保存[执行报告](.tools/gcu-pl1-control/acceptance-c4e156b010174529a800b9d9a0107f3a/README.md)、摘要和历史/进程收尾。助手只写当前D盘工程，服务C盘整档/日志副作用属此次许可；未改源码、构建、追加测试、提交推送或删除。下一步先离线接入严格绑定的独立恢复证据采纳，再准备新CPU包。以下为此前阶段历史。

## 唯一限定复审新增项已修复并完成离线交接（2026-12-05）

按用户确认的历史，本轮复用当前修复代理，用户未禁止子代理；Euclid 已完成唯一一次限定独立复审。它新增的 Important 是：匹配排空帧的 ApplyPending0 保存失败后仍可发送75W。当前同一修复波已以真实 Fake-Transport 正确RED复现，并只为 Apply 增加 evidenceComplete 门槛；Restore 保留条件恢复，写后证据失败仍报告最终失败。不安排或请求第二次复审。

最终定向 FieldPackage 10/10、SessionRunner 41/41；完整24套364/364，所有exit 0。新恢复包 CheckId `c4e156b0-1017-4529-a800-b9d9a0107f3a`，SHA-256 `9EBFB5494A6B3C80497B4585082EFF0BFF8750646E7F48597402034D8B6C5D87`，48/48输入匹配（17脚本、4DLL、27旧来源），CLI/.NET/Get-FileHash对同一10241原始字节一致。prepared、executed=false，无launch.once或对应recovery-checks。旧7d包和d952包均保留并superseded：前者OfflineFlow一项失配，后者PersistentMqtt/OfflineFlow/RunEvidence三项失配；旧包JSON未改。

[最终修复报告](.tools/gcu-independent-recovery-20261204/continuation/final-fix-report-20261205.md)已补齐，关联 final-fix-protection.json、final-fix-write-set.json、全部红绿与新包证据；progress全部Ruling及代价见报告。SHA事项已澄清为答复文本不一致：Euclid随后给出的原始Buffer值与本线程原件复算一致，首次答复错误值来源及原始计算原因未证，详见最终报告。当前设备功耗未知，旧6eba历史拒绝保持。

本工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；后台工具在.tools/gcu-pl1-control，continuation保存修复和保护材料。缓存只在本D盘工程；没有执行RunPrepared或现场命令，没有服务/设备/GUI/UAC/负载/C#构建、提交/推送/删除。现场须针对新包另行授权。以下旧包状态及验证数字为此前阶段历史，以本节和最终报告为当前结论。

## 最终审查两项修复已离线完成（2026-12-05）

普通无负载入口在 launch.once/Execute 前复用原纯文件历史检查，固定绑定 MeasurementHistory.ps1、dotnet、校准 CLI 及运行依赖，无跳过选项。普通 Apply/Restore 在发送前把全部 pending/buffered/drained 状态及身份交给原协调器，沿用 Accept-Observation 和冲突锁存；后来的匹配不能清除模式、索引、非PL1或相关状态冲突。Apply 前取消零写，Apply 后取消仍允许满足条件的 Restore。

定向 FieldPackage 10/10、SessionRunner 39/39，完整 PowerShell 24套362/362通过。当前独立恢复 CheckId `7d7ea64e-31eb-4db0-98dc-9a5da948c950`，SHA-256 `24D24E362B6FB38C1A8576B5C429AF7CF4E48BD7EBE77F21AA9F0281F09DEB6C`，48/48输入匹配（17脚本、4DLL、27旧来源），CLI/.NET/Get-FileHash 同一原始字节一致。PS7.6.9/.NET10.0.14/X64；prepared、executed=false，无 launch.once 或对应 recovery-checks。旧 d95229d5 包原件保留并标为 superseded，PersistentMqtt/OfflineFlow/RunEvidence 三项绑定依赖已不匹配。旧6eba失败及历史阻止保持，当前功耗未知。

工程为 WinUI 3/C# 性能测算；src 产品、tests 回归、docs 设计范围、outputs 历史；.tools/gcu-pl1-control 为后台工具，.tools/gcu-independent-recovery-20261204/continuation 保存本轮红绿、保护和包核验。最终报告为该目录的 final-fix-report-20261205.md。本轮仅工程内离线回归、纯文件检查和 Prepare；本轮复用修复代理；没有现场、C#构建、GUI/UAC/负载、提交推送、工作树或删除。现场命令本轮未执行，须针对新包另行授权。Euclid 已完成唯一一次限定独立复审，发现 ApplyPending0 证据失败漏项后继续修复；不安排第二次复审。以下保留历史记录，旧包“匹配/可候选”只描述当时状态。

## 6eba独立恢复工具与固定包已离线完成（2026-12-04）

固定恢复包 CheckId 为 `d95229d5-8c3b-43c7-b1b9-e6c00b03dde7`，SHA-256 为 `A3A9EB851E3DFB6A85C1124C100196984FB215B0337E7FD72DD2FD3CA16FD10D`，位于 `.tools/gcu-pl1-control/recovery-packages/d95229d58c3b43c7b1b9e6c00b03dde7/package.json`。它绑定 17 份脚本、4 个固定 DLL 和 27 份旧来源原件；48 项输入摘要均匹配。PowerShell 7.6.9 / .NET 10.0.14 / x64；`status=prepared`、`executed=false`，无 `launch.once` 或新恢复观察。不得把准备包视为现场许可。

固定工具流程为当前完整状态等于旧 80 W 时零写；仅当状态完全等于旧 75 W 且其他身份/字段一致时，才允许最多一次 80 W 请求及固定读回；其他情况停止。零次 75 W 请求、无负载、无重连/重试；新观察不改旧 6eba 失败或历史门控。24 套 PowerShell 离线验证 333/333 通过，2430 份既有原件摘要保持。纯文件历史检查仍因旧运行 `recovery=unconfirmed` 阻止新写入。当前设备功耗未知，现场许可未提供。

工程为 WinUI 3/C# 性能测算：`src/` 产品、`tests/` 回归、`docs/` 设计与范围、`outputs/` 历史结果；后台工具在 `.tools/gcu-pl1-control/`，实施、保护、验证与审查材料在 `.tools/gcu-independent-recovery-20261204/continuation/`。本轮只写 D 盘工程；仅执行 `-Prepare` 和工程内文件核验，没有服务/设备/官方档案/凭据/GUI/UAC/负载/C# 构建操作，不提交推送、不删除旧文件。以下为此前阶段记录。

## 后台接收失败已离线定位候选，独立恢复方案已准备（2026-12-04）

用户同意后，本轮仅离线定位6eba后台观察失败并准备恢复方案。Read-GcuSessionFrame在YieldAtDeadline的守卫后及读取超时计算前两处重新读时钟，100毫秒普通轮询剩余1 tick→0会被Get-GcuSessionBudget当严格期限抛错并faulted。确定时钟序列复现原3/6回归失败，完整假流程为worker:observation_failed、BeforeRestore无效、未恢复且假75 W；审计目录CandidateFrame最小候选6/6、原协议24/24、完整假流程通过并恢复假80 W。真实时钟短跑未自然复现，现场异常被通用catch覆盖，不能认定候选为唯一现场根因。

正式PersistentMqtt及全部旧包输入未改；候选只在.tools/gcu-receive-audit-20261204中导入，未接产品或硬件。docs/superpowers/specs/2026-12-04-gcu-independent-recovery-design.md定义新CheckId独立恢复：当前完整状态全等原80则零写；全等原Applied75且身份/所有其他字段不变才候选一次80及固定读回；任何不确定停止。不重设75，不伪造applyAttempted，不使用原普通流程，不删除或改6eba失败/launch，成功新复核也不在本项解除旧门控。新入口/固定包尚未实现，本轮不具备新实机许可。

工程仍为WinUI3/C#性能测算：src产品、tests回归、docs设计、outputs历史，后台脚本在.tools/gcu-pl1-control；本轮源码备份、时钟复现、红/绿灯、原协议及完整模拟、独立审阅、保护清单在.tools/gcu-receive-audit-20261204。只写本D盘工程，不构建C#、不运行默认校准器/无过滤测试、不连接服务或读当前设备/官方档案/凭据，不GUI/UAC/负载/设置、不提交推送，含主代理2并发。下一步按设计离线接入修正并实现恢复工具，再固定新包审阅现场范围。

## 固定CPU包单次现场失败，恢复未确认（2026-12-04）

用户明确许可的一次6eba6d12-7037-4f37-b131-64d72b4d8ccc验收已于北京时间18:57:15–18:57:41执行。一次UAC、75 W一次请求，Baseline与Applied的服务前后/整档/固件分别80/80/165与75/80/165 W，valid=true。随后worker:observation_failed触发正常停止；CPU CaptureId=9f7f42f7-9736-4b21-a619-c7426fe8d916，suites=0、无成绩、cleanupConfirmed=true、settled=true。BeforeRestore首次查询失败，未读恢复固件或档案，restoreAttempted=false，recovery=unconfirmed；最后成功观察75/80/165 W，不是当前新读回。

包装/入口/CPU进程16728/24520/25976均退出，相关负载/启动器进程为空，温度读取器关闭成功、两条前置交流true，无套内温度样本；监听和原已建立连接保持，仅多本次TIME_WAIT。18:59:35现有--check-measurement-history纯文件CLI返回exit1、allowed=false，唯一原因是本轮写后恢复未确认。通用错误未保留底层异常，不能认定断连、超时或解析根因；协议未到心跳。原件/失败/门控不改，不重连重跑、不追加硬件查询或写入。

工程仍为WinUI3/C#性能测算：src产品、tests回归、docs设计、outputs历史，后台工具.tools/gcu-pl1-control。授权、包装、保护、进程/连接与收尾在.tools/gcu-pl1-control/acceptance-6eba6d1270374f37b13164d72b4d8ccc；控制原件在results同编号，CPU采集在.tools/blender/results/blender-cpu-stage-9f7f42f797364b21a619c7426fe8d916。包5,587输入保持，本轮仅新增运行证据与文档，不改固定源码、不构建提交推送，含主代理最多2并发。服务C盘档案/日志例外仅本次，助手自写仅当前D盘；许可与launch已消费。下一步优先离线定位接收失败并准备无负载核对/条件恢复范围，不能当恢复已成功或用旧许可继续。

## 固定CPU包单次负载范围已完成离线审阅（2026-12-04）

用户同意审阅后，已核对6eba6d12-7037-4f37-b131-64d72b4d8ccc包SHA-256为AF0848FFD51CD3C6FB4E5507D74D5C1F7F32FFE5A0BD8D6070261BAFBBE1389B，5,587项输入与PowerShell 7.6.9/.NET 10.0.14/X64匹配，prepared且无launch.once或本包results。独立只读限定审阅未发现阻断一次正常完整CPU负载及条件恢复的源码问题。温控口径已明确：首套前>80°C拒绝，采样发现>=95°C停止，>=90°C持续10秒按每套重置、不跨七套累计。

docs/gcu-cpu-diagnostic-scope-2026-12-04.md给出固定命令和一次75 W、4预热+3计分/21场景、清理确认后有条件一次80 W的范围；正常取消仅本包cancel.request，关闭窗口/Ctrl+C/强杀不承诺恢复。连接失效、冲突或清理未知可能不恢复。需新许可明确管理员/UAC、当前设备读取、真实CPU负载以及官方服务可能保存C盘整档/日志；工具自身仍只写D盘工程，不打开官方UI，不接GPU、不升级FormalEligible。本轮未获或消耗该许可。

工程为WinUI3/C#性能测算模块，src产品、tests回归、docs设计、outputs历史，后台工具在.tools/gcu-pl1-control；.tools/gcu-cpu-field-review-20261204保存包摘要、范围审查及保护核验。本轮只改文档和审阅资料，不改固定输入、不构建测试、不Prepare/RunPrepared、不连接服务或操作设备/GUI/UAC/负载，不提交推送；main仍bc43e23，含主代理2并发。下一步只在上述范围获明确许可后执行固定包一次，既往许可不复用。

## 07测试原件已获准迁档，纯文件历史检查通过（2026-12-04）

用户明确“好的，执行你的建议”后，按archive-proposal.json将仅07a35393c2d24340b7798a83a5d9d529目录完整迁至.tools/gcu-pl1-control/evidence/legacy-test-artifacts/同编号。18文件名/长度/SHA全部一致，原字节、RunId、field_diagnostic标签保持，未删原件或补造包/恢复凭据。固定源/目标均核实在工程内且无reparse祖先，目标迁档前不存在；仅执行原生PowerShell Move-Item一次。

随后现有--check-measurement-history纯文件CLI返回exit0、allowed=true、reasons=[]、stderr空；当前129完成记录为128 offline与1真实field（9f）。产品代码和门控未改，历史此前07阻止已随已证测试产物迁档解除，不是新的硬件恢复证明。6eba准备包未launch，未获新的实机许可。

工程为WinUI3/C#性能测算模块：src产品、tests回归、docs设计、outputs历史；迁档原件在上述evidence目录，授权/前后摘要/CLI/最终保护在.tools/gcu-orphan-history-20261204/archive-execution。main仍bc43e23，不提交推送；本轮无构建测试、GUI/UAC、服务、当前设备/凭据/档案或负载操作，含主代理2并发。以下按时间保留调查与旧门控结论；当前状态见[执行记录](.tools/gcu-orphan-history-20261204/archive-execution/README.md)。下一步审阅固定CPU包及单次负载范围，实际运行另定许可。

## 07孤立field记录已证实为旧模拟测试残留（2026-12-04）

用户同意离线追查后，核实07a35393-c2d2-4340-b779-8a83a5d9d529来自此前主代理15:29:58–15:30:05北京的SessionRunner.Tests首项来源标签测试。该项使用Fake-Transport、固定身份/档案及内存固件回调，但当时输出仍在results；15:33:31才改为evidence/sessionrunner-GUID。5份旧源码摘要、8份原始档案字节、绿色日志与13条有序结果相互印证，独立只读核对一致；不能泛化为按synthetic-instance放行。

本轮只调查并准备精确迁档方案，18原件未改/未移动，门控未变。现有纯文件CLI仍exit1、唯一07缺已启动包；当前130完成记录为128 offline+2 field，早期124为历史时点。推荐后续将仅07完整迁入.tools/gcu-pl1-control/evidence/legacy-test-artifacts/同编号，保留所有字节/编号/标签，单独记来源和迁档清单，再纯读检查；不加产品白名单或补造恢复凭据。当前没有执行该迁档，也没有实机许可。

工程仍为WinUI3/C#性能测算模块，src产品、tests回归、docs设计、outputs历史结构保持；.tools/gcu-orphan-history-20261204保存来源摘录、摘要、独立复核、archive-proposal.json和报告。新包6eba仍未launch，旧9f现场原件及源码/产物保持。本轮仅工程内文档和离线文件核对，不构建/跑测试/服务/设备/GUI/UAC/负载、不提交推送，含主代理2并发。下一步建议按[调查报告](.tools/gcu-orphan-history-20261204/result-report.md)审阅并执行完整迁档方案。

## 后台功耗接入CPU诊断已完成离线实现与验证（2026-12-04）

用户批准方案后的离线实现已完成：PS唯一拥有GCU设置/恢复权，独立CPU工作进程复用Gaming75，长连接保活，先退出并确认清理再条件恢复，App和包装同步检查新旧历史。后台来源不伪造Window，不升级旧ControlVerified或正式IHardwareSession。133个不同C#精确用例按最后结果全部通过，17套186项PS回归和3项跨语言模拟通过，Tests/CPU/App最终Release均0警告错误；R1输入依赖、R2父端身份/manifest、R3清单互通、R4旧PL1队列误判均修复并独立复审通过。

独立CPU包6eba6d12-7037-4f37-b131-64d72b4d8ccc仅prepared，5,587项输入匹配且无launch；SHA-256为AF0848FFD51CD3C6FB4E5507D74D5C1F7F32FFE5A0BD8D6070261BAFBBE1389B。当前实际纯读CLI仍因07a35393孤立field记录缺包而阻止，不能删、移动、重标或凭synthetic-instance放过。下一步先离线追溯其来源及可审阅处理方案；没有新现场许可，旧无负载许可已消费。

工程仍为WinUI3/C#性能测算模块：src产品、tests回归、.tools/gcu-pl1-control后台工具、.tools/gcu-cpu-integration-20261204改前副本/审查/最终报告、docs设计/范围、outputs历史原件；新产物.build/gci、环境.build/gcie。333项旧保护清单中316不变、17项为授权源码/fixture/校准说明变化；旧8产物、18现场原件、旧包和166份改前副本保留。本轮仅工程内开发、模拟及离线构建，未连接真实服务或操作设备/GUI/UAC/负载，不提交推送、不删旧文件、不新工作树，含主代理最多3。当前结论见[最终报告](.tools/gcu-cpu-integration-20261204/result-report.md)，以下为各阶段历史。

## 后台功耗接入CPU测量的离线方案（2026-12-04）

用户选择下一步先制定离线方案，已写docs/superpowers/specs/2026-12-04-gcu-cpu-measurement-integration-design.md及同名plans实施计划，尚未实现。推荐保留PowerShell唯一GCU控制权，由CPU校准器独立工作进程复用Gaming75采集；现有60秒keepalive须补心跳/单步收包，取消后先证明负载退出及资源清理再条件恢复。后台来源独立关联，不能填造Window或升级旧ControlVerified/正式标记。第一阶段固定75 W、4+3三场景，不自动GPU；历史读取与App写前阻止的计划接线是现场前置条件。

本工程仍为WinUI3/C#性能测算模块，src产品、tests回归、.tools校准和诊断、docs方案、outputs历史结构不变。本轮仅设计/计划及README/AGENTS，独立源码核对与方案审查完成，无重要未决问题；333旧文件、22固定输入及18现场原件摘要一致。未改实现、构建测试、运行GUI/UAC/负载、连接服务或读取当前设备/官方档案/凭据，不提交推送、不新工作树；仅写获准D盘，含主代理最多3。下一步按计划离线实现并验证，任何真实负载及服务C盘写入另定一次许可。

## 无官方窗口后台PL1单次现场已完成（2026-12-04）

用户明确同意后，固定包9f498f86-63c2-4145-a375-7ce5ed7596fc于北京时间16:02:01–16:02:46执行一次，一次UAC。四组服务前后缓存、固定档案和固件均80/80/165→75/80/165→75/80/165→80/80/165，身份一致，确认后30秒无负载；入口exit0、diagnostic_completed、recovery=observed_original、evidenceComplete/closed=true、errors空。只有一次连接/订阅、10次应用PUBLISH（8查询和75/80各一次），8份状态；不重连、不重跑、不追加固件读取。官方窗口全程未打开，正常退出后wrapper及诊断进程为空；原后台连接保持，仅本次TIME_WAIT。

本轮.tools/gcu-pl1-control/acceptance-9f498f8663c24145a3757ce5ed7596fc/保存许可、包装、连接、摘要及收尾，results同编号保留四组原字节与阶段/完成原件，packages同编号保留启动标记。333旧文件与22本轮输入摘要一致，src/tests未改、不构建或提交推送；WinUI3/C#工程src产品、tests回归、docs方案、outputs历史结构保持。助手仅授权D盘工程写，官方服务C盘档案/日志写入属本轮例外许可；含主代理最多3并发。成功仅说明本次固定诊断路径，正式能力/旧恢复凭据/ConcurrencyVerified仍保持，不证明服务内存全恢复或原子控制权。单次许可已执行，不能自动复跑。以下为此前准备记录。

## 固定后台PL1包单次现场已授权（2026-12-04）

用户明确“同意”一次游戏索引0、80→75→80 W、确认后30秒无负载验证，允许官方服务保存C盘档案/日志。固定包9f498f86-63c2-4145-a375-7ce5ed7596fc和20输入摘要仍一致，333旧文件不变。一次性Run-Once包装及许可/输入在.tools/gcu-pl1-control/acceptance-9f498f8663c24145a3757ce5ed7596fc/，候选原件输出results同编号；当前正准备一次UAC启动，最终以本轮completion/收尾为准。WinUI3/C#工程src产品、tests回归、docs方案、outputs历史结构保持；未改产品或固定包，不提交推送、不重跑，不打开控制台或运行负载，助手仅工程内写，含主代理最多3并发。

## 后台PL1真实边界与启动包装离线完成（2026-12-04）

收尾：独立审查修后107/107复核通过，无剩余具体缺陷；统一13组148/148。准备包9f498f86-63c2-4145-a375-7ce5ed7596fc固定16脚本与4DLL，摘要FFA90C67D67FD67EE021509F7E1787ABEEB727C9338DB9E90BD98913187F2E6F；仅prepared，未创建launch.once或运行该包。完成记录为.tools/gcu-pl1-control/evidence/native-adapter/completion.json，现场范围在docs/gcu-pl1-field-package-scope-2026-12-04.md。下一步先审阅固定包及范围，再决定一次现场许可，不自动执行。

用户同意后按docs/superpowers/plans/2026-12-04-gcu-native-boundaries.md接续。ConnectionIdentity复用固定预检和身份选择，仅排除本次精确连接对，核对原连接/进程启动时间，异常锁存；SocketTransport延迟打开同一loopback连接，不重连。FileFirmwareBoundary仅读两个固定官方路径，Name变化保留整档交协调器；以旧可信SHA/MVID核验.build/rr四DLL，复用GamePlFirmware.Read原驱动检查和关闭。FieldSession/FieldPackage/Invoke-GcuPl1Diagnostic组成默认Help、工程内Prepare与显式一次候选包装。现场结果标field_diagnostic，不伪作offline_simulation，不开放正式能力/旧恢复凭据。

本轮148/148离线回归通过，证据.tools/gcu-pl1-control/evidence/native-adapter/和evidence/verify-41b027f1ddc7430ab6384b3c1374e35e/；修复局部函数加载下GetNewClosure隔离函数及动态变量遮蔽，新增嵌套启动回归。333旧文件/5只读来源摘要一致，src/tests无改动，main仍bc43e23。工具代码/用例在.tools/gcu-pl1-control，packages固定包、results候选原件、evidence模拟/审查均Git忽略；WinUI3/C#工程src产品、tests回归、docs方案、outputs历史结构不变。仅工程内写，含主代理最多3并发，不提交推送、不删除、不构建、无GUI/UAC/真实服务或当前档案/凭据/固件访问。现场C盘服务整档保存/日志、非原子竞争和取消边界仍需针对具体包另获许可，不复用旧许可。

## 持续协议与运行证据离线适配（2026-12-04）

用户同意接续离线实现，计划 `docs/superpowers/plans/2026-12-04-gcu-session-evidence.md`。`.tools/gcu-pl1-control/PersistentMqtt.ps1`复用编码/只读解析，注入字节Transport，连接/订阅一次、操作独立包号、每次25秒共享预算含排空；仅固定Query/Apply/Restore，错误使连接失效，不重连/重放。RunEvidence保存独占results/<RunId>/、原字节快照与摘要、阶段和完成记录；白名单不存凭据或CONNECT原报文。SessionRunner接固定流程，cancel.request锁存，等待仅服务状态标serviceOnly，中途错误保留部分证据及时间。

本轮105/105离线测试通过；协议排空deadline/合并帧时间、初始化关闭状态与协议日志失败两组审查问题均先红后修并复核通过。关闭失败不重试，closed与evidenceComplete分别记录；异常中的session仅内存传递，证据不存凭据。333项旧保护摘要及5项只读来源当前摘要一致、src/tests无改动，main仍bc43e23，未提交。收尾在.tools/gcu-pl1-control/evidence/session-adapter/。下一步先离线接入真实身份/固定档案/固件边界与默认不执行的启动包装，现场动作仍另定。

本工程仍为WinUI3/C#性能测算模块；src产品、tests产品回归、docs计划/范围、outputs旧原件结构不变。本轮新增代码/用例在.tools/gcu-pl1-control，results/evidence为本地忽略原件；docs/gcu-pl1-field-package-scope-2026-12-04.md是现场范围草案，不是可执行许可。没有真实socket/身份/档案/固件适配或硬件启动入口，不打开控制台，不运行GUI/UAC/负载、不读当前官方档案/凭据/固件、不连接服务，不提交推送、不新工作树，仅写授权D盘，含主代理最多3并发。旧实机许可均不复用，模拟成功不生成产品恢复凭据。

## 后台PL1离线核对与模拟实现（2026-12-04）

用户同意后按 `docs/superpowers/plans/2026-12-04-gcu-pl1-offline.md` 实施，`.tools/gcu-pl1-control/` 新增完整JSON字节快照、无损语义比较、显式文件只读CLI、状态窗口选择及注入边界的固定75/80流程。Applied仅允许CPU.PL1变化，Restored要求整档语义一致且MainOption摘要不变；模式/索引/AMD等非PL1字段跨阶段核对，等待期间和窗口外已观察冲突保持。保留日志失败后的条件收尾与取消行为。模拟结果固定offline_simulation，不生成真实恢复凭据，不开放正式会话。

只读工具补齐ProfileName/CPU_AmdSPL/CPU_AmdSPPT全链投影，旧fieldsComplete/退出语义保持，独立controlFieldsComplete只表示新增字段存在；缺失为null、不臆造Name或内存Activated。日期形式字符串保持，解析器与入口要求PowerShell7.5+（本轮7.6.9）。离线验证73项只读工具与52项新核对/模拟通过；新增完整报告JSON往返、Phase大小写、窗口外/等待期间冲突回归。历史archive-sources摘要不改，新增当前摘要说明，改前脚本备份保留。

独立审查发现的Phase分支及两项等待处理问题均已先红后修并复核通过；等待逐条保留已知冲突，无效观察保留失败。最终125项离线验证、333项保护摘要一致、src/tests无变化，main基线bc43e23未变。下一步准备持续协议适配与运行证据包装的离线实现，真实写入仍未开放。

工程仍为WinUI3/C#性能测算模块，src产品、tests产品回归、docs设计/计划、outputs原件结构不变；`.tools/gcu-readonly-state/`为既有只读入口，`.tools/gcu-pl1-control/`为本轮数据核对/模拟，evidence保存备份、红绿与审查日志并由Git忽略。本轮仅工程内离线开发，未构建产品、运行GUI/UAC/负载、连接服务、读取当前官方档案/固件/凭据或写功耗；不提交推送、不新工作树，含主代理最多3并发。真实协议适配、证据落盘包装与cancel.request监听仍未实现，不沿用已消费实机许可。以下为此前阶段记录。

## 无官方窗口后台PL1设置与恢复方案（2026-12-04）

用户同意后已完成离线候选设计，见 `docs/superpowers/specs/2026-12-04-gcu-pl1-control-recovery-design.md`。范围为游戏档索引0、80→75→80 W、确认后30秒无负载，独立记录服务缓存、固件设置与整档语义比较；设置各最多一次。恢复前已观察到模式、索引、其他字段或MainOption变化时不自动回写。仅为方案，未创建写入工具、未改变正式IHardwareSession或旧恢复判据。

归档复核确认保存路径由内存Name决定、保存会置内存Activated并尝试整档落盘；CheckInvalidParameter还会校正AmdSPL>AmdSPPT，且无平台分支。GETSTATUS的ProfileName取Name，可补CPU_AmdSPL/CPU_AmdSPPT，但缺内存Activated等字段。磁盘完整恢复不证明完整服务内存恢复，前后查询不提供原子控制权。未来现场须另定服务保存C盘档案/日志及非原子竞争边界，既往单次许可不复用。

方案还明确持续连接只能排除已知积压/重复状态帧，不能关联查询或保证服务缓存新鲜性；AMD等已纳入报告的非PL1字段须跨阶段不变，已观察冲突保持。候选正常取消仅由D盘本轮cancel.request触发有条件收尾，Ctrl+C/停止管线/关窗口不承诺恢复；这些行为均须后续离线实现验证。

本工程仍为WinUI3/C#性能测算模块，src产品、tests回归、docs设计、outputs原件结构不变；本轮只改设计与相关说明，未构建测试、运行GUI/UAC/负载、连接服务、读当前固件或写功耗，不提交推送，含主代理最多3并发，仅写获准D盘工程。下一步先离线补上述三个只读字段及全档差异检查，真实设置入口保持未实现。以下保留此前阶段记录。

## 无官方窗口单次GETSTATUS查询通过（2026-12-04）

用户同意后，一次只读后台查询已执行。官方主窗口正常关闭，一次UAC，固定QueryService返回cached_status_received、退出0；游戏模式OperatingMode=1、当前Profile索引0，三档索引均0，PL1/PL2/PL4缓存80/80/165 W，服务范围10–80/10–80/10–165。认证及握手完成、非retained，不代表独立固件或持久化成功。firmware仍not_collected，不生成恢复凭据。

WinUI3/C#性能测算工程src产品、tests回归、docs设计和outputs原件结构不变；.tools/gcu-readonly-state/acceptance-57affffd30b7439a8daccce1c1e79317/保存一次性包装、范围/输入摘要、报告、前后连接与收尾。333项旧源码/结果/产物、5项查询脚本摘要相同；包装已退出，原已建立连接及监听保持，仅留下本次TIME_WAIT。未读固件、写功耗、切档或运行负载，未改产品/构建/提交推送；服务自身可能追加日志。单次许可已执行，不自动重跑；下一步离线制定整档保存影响、控制权冲突及恢复方案。含主代理最多3并发，仅写获准D盘工程。

## 无官方窗口只读状态入口的离线实现（2026-12-04）

用户同意后，`.tools/gcu-readonly-state/` 新增独立PowerShell诊断入口、归档只读基础和离线回归。无参数只显示用法；ReplayStatus解析文件，QueryService显式执行一次GETSTATUS。来源、客户端身份和端点检查保留；抽取的原生边界不含切档或EC。报告区分回放和服务缓存，模式对应各自Profile索引，固件固定not_collected、值为空，不生成恢复凭据，不开放正式写入。

WinUI3/C#性能测算产品仍在src、回归在tests、设计/计划在docs/superpowers、原件在outputs；本轮工具说明及59项离线验证在.tools/gcu-readonly-state，Git保留脚本与来源清单，忽略evidence/runtime。未修改src/tests，未构建产品、运行GUI/UAC/负载、连接服务或读取当前硬件/凭据，不提交推送，含主代理最多3并发。下一步另定一次只读现场查询范围；服务自身日志及整档保存/控制权问题仍按真实边界处理。

## 无官方窗口的CPU功耗控制离线调查（2026-12-04）

已核对当前产品和归档接收器，推荐优先调查现有GCU后台MQTT路线，独立固件读取可复用，窗口输入不接入产品。服务分别处理PL字段，正常尾部会RefreshCurrentProfile并尝试保存整档及设置Activated；保存成功和硬件成功均需另证。服务未见lease+expected原子比较，当前正式IHardwareSession仍Unavailable。直接驱动写入缺少服务状态同步依据，暂列备选。现成只读/切档通信脚本位于Archive/Old-20261201/Old.zip，未恢复或运行。

本工程仍为WinUI3/C#性能测算模块，src产品、tests回归、docs设计/调查、outputs结果结构不变；新增 `docs/direct-cpu-power-control-audit-2026-12-04.md` 汇总证据和候选步骤。本轮仅文档，未改产品、构建测试、访问当前设备、连接服务或写功耗，不提交推送，含主代理最多3并发。下一步先准备无窗口的只读状态入口，写入前另定整档保存（含C盘官方档案）和冲突恢复边界；不放宽既有正式保护，也不沿用已消费的实机许可。

## Profile-1 指针移动后的单次无负载验证通过（2026-12-04）

用户确认“已滑过”长时功耗滑块后，沿用 `.build/rr/` 正常无负载入口完成一次验证，RunId `d41e86bb-b795-4390-8a5a-0a6652adc49f`。同一窗口和控件的页面/固件均为80/80/165→75/80/165→75/80/165→80/80/165 W，75/80 W各写一次，确认后自然等待约30秒，Recovery=2、Error=null、Measurement/CaptureId为空。主程序显示恢复成功，完全退出后相关进程为空，官方页面仍为Profile-1的80/80/165 W，未追加固件读取。333项原源码、测试、脚本、结果、恢复凭据和产物摘要一致。

本工程仍为WinUI3/C#性能测算模块，`src/` 产品、`tests/` 回归、`docs/` 设计、`outputs/` 结果结构不变。`.tools/pl1-pointer-check-20261204/` 保存许可、D盘环境、用户指针确认、界面、保护摘要和收尾，原件在 `.tools/blender/results/`。无Blender或GPU负载，未改产品或重建，不提交推送，含主代理最多3并发。一次成功支持该输入方式本次有效，不证明旧失败唯一根因；单次许可已消费，不自动重跑。

用户随后明确：当前只是测试阶段，无按键指针移动不接入产品；后续调整功耗不打开或跳转官方控制台。此前“接入指针移动”的建议撤回。随后已完成上述离线调查，下一步先准备无窗口只读状态入口；当前未实现直接控制能力，也未获新的实机运行许可。

## 本地 Git 基线（2026-12-04）

本工程使用本地 `main` 管理 WinUI 3/C# 性能测算模块。`src/` 存放产品源码，`tests/` 存放回归与固定夹具，`docs/` 存放设计和验收文档。`.tools/` 内纳入版本管理的配套工程、脚本、清单和小型依赖见根目录的 `.gitignore`。构建缓存、测量结果、运行日志和历史备份保留在原目录，由 Git 忽略。

## 恢复复核入口已通过单次实机验收

2026-12-04：WinUI 性能测算主程序已在共同运行编号旁接入“只读复核原功耗”。仅复核有原始双路基线的已结束失败/取消运行；同一 Profile-1 页面在固件读取前后必须与原基线一致。`outputs/cpu-gpu/recovery/` 保存按 RunId 关联的成功凭据，`recovery-attempts/` 保存按 CheckId 关联的尝试；原结果、原失败及其他运行的保护保持。已受阻的会话复核成功后完全退出重开，重新检查全部历史。

`src/` 为主程序、Core 和 Windows 助手，`tests/` 为回归，`docs/superpowers/` 为设计与计划。[离线证据](.tools/cpu-recovery-review-20261203/README.md)含源码备份、最终差异、独立复审与 113/113 项相关回归；三个 Release 工程均 0 警告、0 错误，新产物 `.build/rr/`，临时文件 `.build/rre/`。旧 `.build/cg/` 保留。

12 月 4 日通过主程序完成一次 Profile-1 只读实机复核，独立编号 `ce1bbaff-c492-4a8b-b212-afbf033480bf`。页面→固件→页面均为 PL1 80 W、PL2 80 W、PL4 165 W；重开、按原编号读回后两个测量入口可用。旧运行原件仍为 `Recovery.Status=4`，不改历史状态；55 项旧输入与 8 项本版产物未变。`outputs/cpu-gpu/recovery/` 与 `outputs/cpu-gpu/recovery-attempts/` 存放产品证据，[验收目录](.tools/cpu-recovery-review-20261203/acceptance/README.md)存放启动、界面、进程和核对结果。该次许可已执行，不自动追加固件读取、功耗写入或负载。含主代理最多 3 并发，仅写获准 D 盘目录，不提交推送。

## 当前功耗只读复核已结束

2026-12-03 用户授权一次只读页面/固件核对。当前“游戏模式 - Low power”页面查询前后及固件均80/80/165W；现有GamePlFirmware.Read读取和关闭成功，独立读取进程正常退出，无负载、无设置写入。74项旧原件/源码/产物摘要一致，旧RecoveryBlocked=true保持；本次不能作为Profile-1自动恢复成功或解锁依据。主工程仍为WinUI3/C#性能测算，src产品、tests回归、docs设计、outputs原件结构不变；.tools/pl1-mismatch-audit-20261203/recovery-read/新增一次性只读包装、许可/启动/页面/固件/退出和保护核验，env仅在授权D盘内。单次读取许可已消费，无自动重跑、不提交推送，含主代理最多3并发。

## 75 W 未确认的离线定位

2026-12-03仅离线排查，.tools/pl1-mismatch-audit-20261203/保存三轮时序对照、官方DLL/PDB关键字节、日志范围查询、22项模拟回归和保护摘要。发现OCSliderUserControl的sliderFoucs(+0x60)控制ValueChanged转发，PointerMoved/ManipulationStarted设置该标志；产品仅RangeValuePattern.SetValue，未保证前提。本次失败时标志未记录，不能认定唯一现场根因。没有修改src/tests或构建，未启动GUI/UAC/负载/EC；共同失败记录及恢复锁保持。下一步先获得独立恢复基线证据，再准备获准的定向无负载输入验证，不能删记录或绕过门禁。工程src产品、tests回归、docs设计、outputs共同原件结构不变；含主代理最多3并发，仅写授权D盘、不提交推送。

## 第二次 CPU→GPU 复验已收尾

2026-12-03 用户冷却并切回Profile-1后，单次共同入口复验已执行。RunId 5d95466c-84cd-41df-ab86-bb9b0f723a09；初始UI/固件80/80/165W，一次75W请求后七次读数均为UI75W、固件80W，2秒内未确认，CPU/GPU负载均未启动，未到温度检查。Recovery=4、RecoveryBlocked=true，失败共同JSON与CPU原件一致、界面只读加载与警告保持通过。主代理把官方页面调回80/80/165W，未追加固件读回；原失败记录及写入锁定不改。确认退出告警后正常退出，无强杀；39旧结果、7产物、20源码/工程文件摘要一致。

工程仍为WinUI3/C#性能测算模块，src/为产品、tests/为离线回归、docs/为设计，outputs/cpu-gpu/存共同记录；.tools/cpu-gpu-measurement-20261203/acceptance-2/保存completion.json、独立复核、UI收尾、正常退出及66项摘要。.build/cg产物和产品代码未改，单次许可已消费、不自动重跑、不放宽保护。后续先离线调查提交和确认链路，不能删除失败原件解锁。仍限授权D盘、含主代理最多3并发、不提交推送。

## CPU→GPU 单次实机验收

2026-12-03 获准的单次共同入口验收已结束：RunId de9f610f-8d3e-4f0e-947e-0ccd8cf63a05，CPU初温84°C超过80°C门槛，在Blender渲染前停止，GPU未启动，完整共同测量未通过。页面与固件80/80/165→75/80/165→80/80/165W，75/80W各写一次、Recovery=2；失败JSON保存/界面读回与完全退出通过，无强杀。36份旧结果、7个产物和20个源码/工程文件未变。WinUI3/C#产品src/、tests/、docs/不改；.tools/cpu-gpu-measurement-20261203/acceptance/保存许可、D盘环境、completion.json、摘要、只读审计和退出证据，.build/cg为本次程序。GPU普通权限EMI仍未实测；不把旧或不完整成绩拼成本次成功。单次许可已消费，待机器降温并另获授权才可再验，不修改80°C起温保护。含主代理最多3并发，不提交推送。

## CPU 与 GPU 共同测量入口

2026-12-03 已完成用户许可的 CPU/GPU 同一入口、统一保存和展示。本工程为 WinUI3/C# 性能测算模块；src/PerformanceTuner.Core/CpuGpuMeasurement.cs 提供共同结果和顺序协调，src/PerformanceTuner.App/ 的 runner 与 partial ViewModel 接保存、启动历史核对、开始/停止/只读加载和退出等待，CpuControl.Windows 复用 CPU 提升/恢复与 GPU 窄包装，既有 gpu-calibration 保留负载。outputs/cpu-gpu/<RunId>.json 保存共同记录；docs/superpowers 保存设计/计划，.tools/cpu-gpu-measurement-20261203 保存备份、差异、审查、verification.json 和精确离线用例，产物 .build/cg，环境 .build/cge。

游戏档 75 W CPU 完整七轮三场景且双路恢复确认后，才运行当前设置 GPU；同一 RunId、独立 CaptureId。失败/取消保留已取得记录；外轮 GPU 不污染本轮 CPU；恢复未知会在重启后继续锁定写入，仍允许只读查看且持续显示警告。修后相关离线回归 188/188、合成数据只读 CLI 6/6；Tests/GPU/CPU 助手/App Release 均 0 警告错误。独立审查 2 项重要与 1 项路径关联问题已修复并复核，读回按钮副作用由主代理补回归修复。8 项保护文件及旧产物、16 份改前备份摘要匹配。正式扫描/锁频/平均频率/推荐未开放；本轮仅离线，未运行硬件/负载/GUI/UAC、未联网或提交推送。真实连续测量须另获授权，不能拼接旧成绩当新验收。已授权 D 盘主工程可写，含主代理最多 3 并发。

## Direct3D GPU 测量阶段接入

2026-12-03 已按用户选择接通 Direct3D GPU 内部阶段的计分、采集、保存和读回。本工程为 WinUI 3/C# CPU/GPU 性能测算模块；产品在 `src/`，离线测试在 `tests/`，设计/计划在 `docs/superpowers/`，GPU 采集及阶段 CLI 在 `.tools/main-measurement-2026-11-20/gpu-calibration/`，新增 GpuStage/GpuCalibrationEntry/GpuStageReport。备份、隔离构建、测试和审查记录在 `.tools/gpu-measurement-20261203/`，新产物 `.build/gm/`、环境 `.build/gme/`。11 项新增 + 50 项相关离线用例 61/61，Tests/GPU/App Release 均 0 警告、0 错误，合成数据真实只读 CLI 6/6。独立审查的两项重要问题已修复并通过回归；一项低影响的重复停止提示暂缓。失败保留原始窗口而无有效成绩，复用既有单窗口和保护；不新增重复/稳态策略，不改变 CPU 或正式推荐资格。未实机；正式扫描、锁频、平均频率和推荐仍待接入。本轮仅写获准 D 盘工程，不调用硬件、不联网、不提交推送，含主代理最多 3 个并发代理。

## Blender 构建与成绩可比性

已完成两版成绩的离线对比：旧版 128.604、新版 78.036 样本/分，降幅 39.32%；42 个完整场景的公式和原始输出均一致。旧运行使用 Embree，诊断版实际使用 BVH2，原因是 Lite 预设关闭 Embree，构建脚本只恢复 Cycles。诊断版为 Release/AVX2。该构建差异使两次结果不能直接衡量机器性能变化，尚未量化 Embree 对全部降幅的贡献。 `.tools/blender/score-build-comparison-20261203/` 保存报告、comparison.json（42 行原值、源配置行号及摘要）和 verification.json（28 份原始日志匹配、30 个输入未变）。本轮仅分析和文档，不修改 WinUI 3/C# 产品、Blender 源码或构建；`src/`、`tests/`、`docs/` 职责不变。不得把这两种后端的成绩混作同负载曲线；正式平均频率仍为空。

## 游戏档 75 W 完整 Blender 及官方窗口恢复

本轮游戏 Profile-1 固定 75 W Blender 内部入口验收已完成：4 预热 + 3 计分、21 个场景完整，9 项计分边界与逐核覆盖通过；三轮总分均值 78.036 样本/分，最高 94°C，无温停，所有已记录交流供电检查均在线。页面和固件最终恢复 80/80/165 W，75/80 W 各写一次，Recovery=2；程序完全退出，相关进程为空。34 份旧控制文件和 6 个程序文件未变，本轮未改产品或重建。 WinUI 3/C# 工程的 `src/`、`tests/`、`docs/` 职责不变；`.tools/blender/gaming75-acceptance-20261203/` 保存本轮授权、启动环境、报告、completion、摘要与退出证据，原件在 `.tools/blender/results/`。含主代理同时最多 3 个代理，不自动重跑、不提交推送。正式平均频率和 CPU/GPU 推荐仍未开放。

以下保留先前阶段记录；本轮最终结论以以上及本轮目录为准。

`.tools/blender/ac-failure-audit-20261203/` 保存随后只读核查的旧失败清单与系统电源事件：12 月 2 日 21:51:24.081 北京时间交流离线、约 1.013 秒后在线；程序约 9.835 ms 后记录 false 并停测。16 份旧采集证据摘要匹配，未查询当前电源或改代码。系统可见供电变化已证，物理原因未证；完整三场景 4+3 Blender 验收仍需新授权和供电连接检查，不修改保护规则。

`.tools/spc-detached-restore-20261203/acceptance-4/` 保存第四次新版单次无负载实机通过记录：原官方外框真实最小化约 29.95 秒并在恢复期间自行展开，两路最终 80、80、165 W，75 W 与 80 W 各写一次。固件经三次只读恢复核对（75、75、80 W）确认，Recovery=2，无错误。全部相关进程退出，32 份旧控制文件未变。产品源码和 `.build/dr/` 不变，本次不含 Blender。此前授权已消费，不自动重跑；接续只读排查旧交流供电失败。以下为历史记录。

第三次新版单次补验已结束，原件位于 `.tools/spc-detached-restore-20261203/acceptance-3/`。一次性脚本确实已启动并读取原窗口身份，但依赖的 Node 观察器在触发前因十分钟超时退出，没有发出最小化。页面和固件均恢复到 80、80、165 W，程序和观察器已退出，30 份旧控制文件未变。后续离线修正 `.tools/spc-minimized-restore/watch-no-load.mjs`：首次发现新控制日志后才开始十分钟计时。`signal-minimizer/deadline.test.mjs` 的 2 项用例及原 9 项脚本回归通过；修正后未实机运行。此前授权已消费，不自动重跑。

`.tools/spc-detached-restore-20261203/signal-minimizer/` 保存独立的一次性信号响应脚本、离线测试、旧观察器副本和 `review.md` 审查记录：复用原观察器，在同一本地进程中请求最小化原外框，不再依赖模型回合切换。此前 9/9 和静态审查未覆盖长时间准备导致的到期，后续补了 2 项模拟时钟回归。真实最小化仍未执行。产品源码和 `.build/dr/` 不变。以下为此前各轮记录。

用户再次授权的新版无负载补验已结束，目录为 `.tools/spc-detached-restore-20261203/acceptance-2/`。操作子代理也错过 30 秒窗口，没有发出最小化，故仍只证明展开状态两路恢复通过；测算程序、助手及观察器已全部退出。原有 28 份控制结果未变。含主代理最多 3 个代理同时运行，不再自动重跑；一次性验收工具已完成离线准备，待新授权。

用户授权的新版单次无负载运行已完成，记录在 `.tools/spc-detached-restore-20261203/acceptance/`。展开状态下官方页面与固件确认 80 → 75 → 80 W，程序正常退出。主代理错过最小化时机，未发出最小化，故新版最小化恢复仍未完成实机验收；不自动重跑。含主代理最多 3 个代理同时运行。

本轮新版在 `.build/dr/`，构建环境为 `.build/dre/`。[离线验证目录](.tools/spc-detached-restore-20261203/README.md)保存旧规则复现、38/38 项定向回归、App/助手/Tests 的 Release 日志及文件核对。`src/PerformanceTuner.CpuControl.Windows/` 分别核实本次绑定的原内容与原外框身份；内容未挂回时不能读页面或写回 PL1。`tests/PerformanceTuner.Core.Tests/Fixtures/OfficialSpc/` 保存两份现场快照的原样副本。本轮没有实机复验，历史失败证据保留。

`.tools/spc-minimized-restore/minimized-run/` 保存已结束的单次无负载最小化验收；`现场/` 为动作、窗口状态、收尾和退出证据。实测双路确认 75 W 后原窗口最小化，恢复时报未找到原窗口，仅一次自动写入 75 W。人工恢复后官方页面确认为 80、80、165 W，未复读固件，程序已完全退出。[验收原件与边界](.tools/spc-minimized-restore/minimized-run/README.md)

此前的补丁已应用到本工程。上次实机使用的主程序及配套助手在 `.build/mr/`，当时的构建环境在 `.build/mre/`。当时 App 和 Tests 的 Release 构建均为 0 警告、0 错误，35/35 项定向回归通过。`.tools/spc-minimized-restore/` 保存补丁、备份、构建日志和只读观察脚本。`acceptance/` 保存第一次无负载运行与观察脚本回放：官方窗口保持展开，界面与固件均确认 PL1 自动恢复到 80 W。该结果与上述最小化验收分别保留。用户已授权本轮写入本工程，整个会话同时运行的代理最多 3 个，包含主代理。

本工程是 WinUI 3/C# 性能测算模块。`src/PerformanceTuner.Core/GamePl1Control.cs` 仅在本次 75 W 写入已获双路确认时使用专用恢复读数。`src/PerformanceTuner.CpuControl.Windows/` 核对原窗口身份，请求展示最小化的 frame，并等候 SPC 页头、滑块和单位可读。`tests/PerformanceTuner.Core.Tests/GamePl1ControlTests.cs` 使用模拟窗口和时钟覆盖中断、设置冲突、异步展示和超时。

## Blender 逐场景计分记录（2026-12-02）

本工程是 WinUI 3/C# 的 CPU/GPU 性能测算模块。内部 CPU 阶段的逐场景配对、QPC 换算、逐核采样范围判定和 Markdown 报告在 `.tools/main-measurement-2026-11-20/cpu-calibration/`。显式诊断入口的 Blender 脚本在 `.tools/blender/score-stage-v1/`，游戏测算结果的逐场景数据类型在 `src/PerformanceTuner.Core/`，离线回归在 `tests/PerformanceTuner.Core.Tests/`。同一轮的成绩、计分端点和逐核计数各自保留来源，正式频率须满足共同端点与参考频率契约。见[验收记录](docs/superpowers/plans/2026-12-02-blender-scene-score-timing.md)。

固定 75 W 专用入口在上述校准目录的 `BlenderOpenDataCaptureEntry.RunGaming75`，使用计分诊断版和游戏温控策略。专用入口核对三个计分轮次各自的 monster、junkshop、classroom。缺证据、温停或取消时保留部分记录，功耗恢复由既有 `GamePl1Control` 处理。控制原件和采集清单在 `.tools/blender/results/`。

## 当前设备身份与正式测算（2026-12-02）

在 `src/PerformanceTuner.CpuControl.Windows/` 中，`CpuDriverWmi.cs` 只读查询 Windows 并计算已核实路径的文件摘要；`CpuDriverIdentity.cs` 关联单个 CPU 设备的绑定记录。独立命令 `--inspect-cpu-driver` 返回诊断证据，不能用它开启正式测算、恢复或写入设置。旧固件读取仍须通过原固定摘要；查绑定不调用固件。对应的模拟查询用例在 `tests/PerformanceTuner.Core.Tests/CpuDriverIdentityTests.cs`，实际验收范围见[只查 CPU 驱动身份](docs/superpowers/plans/2026-12-02-formal-current-identity.md#只查-cpu-驱动身份)。

2026 年 12 月 2 日，已用普通权限执行一次该命令。`.tools/cpu-driver-identity-20261202/` 保存当前 CPU 绑定、调用及归档文件比对。该次实测绑定为 `oem45.inf`、版本 `17.53.43.609`。[本机查询记录](.tools/cpu-driver-identity-20261202/README.md)

WinUI 3/C# 性能测算模块：`src/` 放产品，`tests/` 放离线回归，`docs/` 放设计和验收，`outputs/` 放正式报告、设置和恢复记录。主窗口从当前设备及已接入的组件核对身份。`UWACPIDriver` 只在游戏档 CPU 固件读回路径有直接证据；不得用安装包或历史版本代填正式驱动身份。接口版本由正式 `IHardwareSession` 发布，不能用控制台包、遥测格式或偏移协议版本代填。驱动身份和接口修订号仍缺，历史恢复核对和完全退出不写硬件。见[组件证据与换版判据](docs/superpowers/plans/2026-12-02-formal-current-identity.md#驱动与接口的取值依据)；`.build/id/` 保存身份核对相关的离线构建和回归结果。

`src/PerformanceTuner.Core/InstalledDriverBinding.cs` 只根据已给证据识别单个组件，不访问 Windows，也不发布正式整机身份。`tests/PerformanceTuner.Core.Tests/DriverBindingTests.cs` 使用归档原件的摘要与模拟绑定验证同版本更换驱动、缺少或错误绑定及接口修订不符。见[用例与离线回归](docs/superpowers/plans/2026-12-02-formal-current-identity.md#驱动绑定的离线验收)。以下为历史状态。

## 正式测算：恢复检查与扫描基准（2026-12-02）

本工程是 WinUI 3/C# 性能测算模块。`src/` 为产品；`tests/` 为离线回归；`docs/` 为设计及验收说明；正式恢复记录在 `outputs/recovery/`，Blender 诊断原件另存 `.tools/blender/results/`。本次离线构建和验证记录在 `.build/rh/`。

启动及正式写入前核对既有恢复记录：缺证据时提示运行编号、阻止新的测算，不自动回滚。单项测量及复测从控制会话原始快照取得另一项的确认设置，不用首个计划档位或瞬时遥测代替。正式入口仍保持禁用。[实施及验证](docs/superpowers/plans/2026-12-02-formal-recovery-and-baselines.md)。`.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/` 存放从 12 月 1 日记录复算的 21 个窗口、原始计数和计分组汇总。后续核对实际频率时应保留每个逻辑处理器的读数边界，并区分样本计分、外围渲染和整轮时长。[窗口报告](.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/result-report.md)

`.tools/blender/cpu-score-boundary-20261202/` 保存 Blender 5.2.0 的计分起止补丁、Windows QPC 夹读补丁及验收脚本。`.build/cb/` 保存固定提交的源码、Windows 依赖和当时用于单帧诊断的构建。`verification.json` 记录 12 月 1 日的 21 个旧场景。`clock-run-ri1an1a0/` 保存 12 月 2 日普通权限渲染的 1 帧及两份首次失败报告，修正换算后的 `--replay` 从原件复得 55,765 个计分刻度。正式平均频率仍需计分端点处全体逻辑处理器的计数。[单帧原件](.tools/blender/cpu-score-boundary-20261202/clock-run-ri1an1a0/) · [离线复算命令](.tools/blender/cpu-score-boundary-20261202/README.md#离线复算)

## 新版75W Blender验收完成，恢复及完全退出通过（2026-12-01）

用户明确许可的一次新版游戏Profile-1固定75W Blender验收已完成：4轮预热+3轮计分，每轮monster、junkshop、classroom全完成，状态capture_completed。保护策略为起温≤80°C、95°C立即停止、90°C连续10秒停止；最高94°C，未触发温停。调节及恢复的官方界面/固件证据为80/80/165→75/80/165→75/80/165→80/80/165W，Recovery=Restored。三轮均值128.604样本/分，七轮封装平均功耗47.864–49.152W（含加载和切换）。75W设置不是实际持续功耗，FormalEligible=false。用户点击完全退出后测算程序和相关助手、Blender、启动器进程全部结束，无强杀。原始文件摘要匹配；详情见[验收报告](.tools/blender/pl1-confirmation-run-20261201/result-report.md)。

工程为WinUI3/C#性能测算模块，src/产品、tests/验证、docs/设计；本次单次授权、现场分析和摘要副本在.tools/blender/pl1-confirmation-run-20261201/，真实结果仍在.tools/blender/results/。本轮使用此前离线验证的.build/pc/，未改产品代码、温控策略或自动重跑。以下为历史记录。## 新版75W Blender单次验收已授权，准备启动（2026-12-01）

用户在PL1限时确认实现、631项离线测试及一次无负载恢复通过后，明确同意继续一次游戏Profile-1固定75W Blender验收。沿用.build/pc/配套程序、三场景4预热+3计分、80°C起温上限、95°C即时/90°C连续10秒停止；不改代码或阈值，不自动重跑。WinUI3/C#工程src/产品、tests/验证、docs/设计职责不变。本轮输入/启动/现场证据在.tools/blender/pl1-confirmation-run-20261201/；当前尚未请求本次UAC或运行负载，最终以该目录completion.json与result-report.md为准。以下为历史状态。
## PL1限时确认已实现，无负载自然恢复与退出通过（2026-12-01）

写入75W与恢复80W各只调用一次设置，写后最多2秒、100ms间隔只读确认，写/UI/EC各自记录UTC及单调起止；取消和迟到匹配仅安全收尾，设置证据取最后applied。同步调用不可抢断，不作2秒硬实时保证。新增22项回归，定向44/44、完整允许离线631/631通过；Tests/App Release零警告错误，独立规格/质量审查通过。

用户授权的一次无负载检查已完成（RunId 3e88303d-712d-4919-b1b8-ac5b37f85201）：两路80/80/165→75/80/165→75/80/165→80/80/165W；调节/恢复各1次写且首次读回匹配，写返回至确认分别196.344ms/247.054ms。自然等待约30秒后自动恢复成功、Error=null、无测量数据；没有点击停止、没有触发真实重复读回、不自动重跑。完全退出后全部相关进程结束，无强杀，官方终值仍80/80/165W。此现场不代表本版点停止、多次读回、Blender或温控已实机通过。

WinUI3/C#工程src/产品、tests/验证、docs/设计结构不变；设计计划在docs/superpowers/，备份/diff/离线/审查/现场在.tools/pl1-confirmation-20261201/。新版在.build/pc/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/，配套助手同目录，构建环境.build/pce/。3原件副本一致，5源码+6新版产物+6旧tp产物+16旧结果共33项摘要未变。不运行Blender、不改温控、不新工作树或提交推送。详见[本轮报告](.tools/pl1-confirmation-20261201/result-report.md)。以下为历史状态。
## 官方PL1提交时序已静态核对，待补完成确认（2026-12-01）

当前官方DLL与历史固定副本相同，四个关键函数摘要、441行发送函数指令字节全部匹配。PL1走ValueChanged→CheckIntelPLStatus→异步发送；发送函数有暂存消息分支，正常调用发送helper后才进入500ms参数等待，不能把它当成所有设置固定等待500ms。产品SetValue后只读回一次，前次成功与最新失败的六产物相同，但官方进程不同。503/460ms只是两次观察开始的间隔，未证明本次根因。

WinUI3/C#性能测算工程src/产品、tests/验证、docs/设计职责不变。证据在.tools/official-read-investigation/pl1-submit-timing-20261201/，8份归档提取件与清单一致，55项输入及结果未变。建议下一步先补有上限的只读确认及时序记录、离线验证，再另定一次无负载验收；当前未改产品、构建或运行硬件。详见[静态核对报告](.tools/official-read-investigation/pl1-submit-timing-20261201/result-report.md)。以下为历史状态。
## 新策略复验：写后读数不一致，页面已恢复，退出通过（2026-12-01）

本次用户授权的一次新版游戏Profile-1固定75W复验已经结束。写前官方界面/EC均为80/80/165W；写后界面75/80/165W、EC仍80/80/165W，两次读取均无异常。程序拒绝进入工作阶段，未启动Blender准备、测温或渲染，无本轮成绩；自动恢复未确认。助手随后通过同一官方SPC页面恢复80/80/165W，退出后页面仍一致，未追加固件读回。点击完全退出及“仍然退出”后全部相关进程结束、无强杀；原失败记录保持不变。

WinUI3/C#性能测算工程src/产品、tests/验证、docs/设计职责不变。本轮证据在.tools/blender/thermal-policy-cool-rerun-20261201/，产品原件在.tools/blender/results/；3个原件副本摘要一致，39项输入和14个旧结果共53项均未变。没有修改产品、重建或自动重跑，温控策略和完整4+3仍待实机验收。下一步先排查官方写入完成与EC确认的时序；详见[本次报告](.tools/blender/thermal-policy-cool-rerun-20261201/result-report.md)。以下为历史状态。
## 新温度策略实机验收：起温拒绝，恢复与完全退出通过（2026-12-01）

用户授权的一次.build/tp/新版游戏Profile-1固定75W Blender流程已结束。记录策略为gaming75-sustained-v1；两项离线准备通过，首个温度87°C高于80°C起温门槛，基准渲染未启动，无场景成绩。官方界面/EC四阶段80/80/165→75/80/165→75/80/165→80/80/165W，恢复成功；点击完全退出后所有相关进程结束，无强杀。退出后官方截图再次确认80/80/165W。

本轮没有自动重试、修改产品或重建；95°C即时线、90°C连续10秒及完整4+3仍待后续实机验收。WinUI3/C#工程src/产品、tests/验证、docs/设计职责不变；本次现场与分析在.tools/blender/thermal-policy-check-20261201/，原件在.tools/blender/results/。8个原件副本已核对、51项输入与旧结果未变，详见[本次报告](.tools/blender/thermal-policy-check-20261201/result-report.md)。建议先空闲降温后另定一次验收；下文为历史状态。
## 游戏75W持续高温保护已实现，离线验证通过（2026-12-01）

用户已批准A，新版仅对显式游戏Profile-1固定75W Blender入口采用首套≤80°C、≥95°C立即停止、≥90°C连续10秒停止，有效低于90°C清零。每套三处检查共用单调计时，同套跨场景保持、套间无样本不合并。4预热+3计分、异常保护和清理恢复沿用；CPU短测和其他旧入口保留85°C。策略与温停证据已接入记录、日志、逐轮报告和界面；旧记录缺字段保持未知。

本轮新增25项测试，完整允许离线集合609/609通过；Tests/App Release均0警告错误。独立整合审查通过，无待修问题。新程序及助手在.build/tp/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/，隔离环境.build/tpe/；尚未启动新版、UAC、Blender或硬件，完整七套实机仍待另行验收。

工程为WinUI3/C#性能测算，src/产品、tests/验证、docs/设计；校准器在.tools/main-measurement-2026-11-20/cpu-calibration/，本轮备份、构建测试和审查在.tools/blender/thermal-policy-20261201/。详见[实施报告](.tools/blender/thermal-policy-20261201/result-report.md)。按用户要求使用D盘根目录，不另建工作树、不提交推送；下文为历史状态。

## 游戏75W Blender温度保护候选方案已完成，待确认（2026-12-01）

用户认为启动约0.41秒即按85°C停止没有给风扇响应时间，并明确选择“先设计方案，确认后再改”。本轮只读现有代码/日志及Intel官方资料，编写候选方案；不修改产品、不构建、不运行硬件。当前候选A为95°C单样本立即停止、90°C持续10秒停止，候选B保留85°C作为持续10秒线；均尚未获批，现有产品仍是原85°C即时停止。候选沿用每套已有连续监测段，套内跨场景共享计时，套间无样本不合并高温时长、不视为降温；不扩大为跨套持续测温改造。官方i5-11400H标称Tjunction100°C不等于这些候选阈值已获厂家认证；本机风扇时序尚无读数证据。

WinUI3/C#性能测算工程src/产品、tests/验证、docs/设计职责不变。候选设计位于docs/superpowers/specs/2026-12-01-cpu-thermal-policy-design.md，现场依据位于.tools/blender/offline-runtime-check-20261201/。确认前只完成文档；先前单次实机许可已消费，不重跑、不提交推送。下文保留历史执行状态。
## 离线版实机温停，恢复与完全退出成功（2026-12-01）

用户本轮同意的一次新版游戏Profile-1 75W Blender验收已执行并结束。首套预热流程读到86°C触发原85°C保护，未完成场景、无有效成绩；官方界面和固件四阶段80/80/165→75/80/165→75/80/165→80/80/165W，ControlVerified=true、Recovery=Restored。UI正确显示未完成和部分数据；点击完全退出后App/helper/Blender/launcher全部结束，无强杀。关闭后的官方SPC截图再次确认80/80/165W。

本轮证据与分析在.tools/blender/offline-runtime-check-20261201/，原件在.tools/blender/results/；36项输入及旧结果未变，10个现场原件副本已校验。WinUI3/C#性能测算工程src/产品、tests/验证、docs/设计职责不变；使用.build/of/已构建产物，未改产品代码、重建或自动重跑。首轮启动与实际render调用的区别、完整温度时序见[本次报告](.tools/blender/offline-runtime-check-20261201/result-report.md)及analysis.md；完整七套仍未通过。本次单次许可已执行，不自行改变保护阈值或重跑。下文为历史批次状态。
## Blender离线启动已修复并通过离线验证（2026-12-01）

工程仍为WinUI3/C#性能测算，`src/` 产品、`tests/` 验证、`docs/` 设计。准备阶段与每套渲染已统一使用 `.tools/blender/local-launcher-offline-v1/`（`3.3.0+b52.offline1`）；EXE同目录固定metadata及18项资源清单均参与校验。缺metadata或缓存立即报错，不回退联网、不删除或下载缓存。C#官方ZIP下载路径已移除，已有渲染、计分、温控、停止和恢复保持。

本轮授权为源码修复、构建和离线测试：Go17项及43个子用例通过，C#579/579通过，Tests/App Release均0警告错误；未启动App、UAC、Blender或硬件，不能将离线通过写成实机验收或正式成绩。新版及配套helper位于 `.build/of/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/`，构建环境 `.build/oe/`；后续使用新版时须明确这个目录，旧 `.build/cr/`、`.build/bin/` 和旧现场原件未覆盖。

`.tools/blender/offline-runtime-20261201/` 保存Go恢复源码、来源登记、C#及Go改前备份、红绿测试与构建证据；`.tools/go/` 为从只读Archive恢复的工具链，离线Go依赖与环境在本修复包 `go/`。详见[本轮报告](.tools/blender/offline-runtime-20261201/result-report.md)。只在指定D盘工程写入，不新建工作树、不提交推送。下文均为历次操作当时状态，旧单次实机许可不得作为自动重跑许可。

## 新版Blender整体流程：准备失败，设置恢复和退出通过（2026-12-01）

用户授权的一次游戏Profile-1 75W验收已执行。界面及EC均80/80/165→75/80/165→75/80/165→80/80/165，设置确认与恢复成功；Blender启动器请求在线metadata时TLS握手超时，准备阶段退出1、Job进程数0，尚未开启温度/能耗或渲染。新版记录与UI正确保留未完成、空功耗/温度/成绩及同次RunId/CaptureId；完全退出正常，所有相关进程结束。本次不重跑，完整七套成功测量仍未通过。

工程仍为WinUI3/C#性能测算，src/产品、tests/验证、docs/设计；现场证据在.tools/blender/cpu-run-record-check-20261201/，原始采集在.tools/blender/results/。六产物、15源码、21固定资源和9个旧控制结果摘要均不变，无产品改动或新构建。详见[现场报告](.tools/blender/cpu-run-record-check-20261201/result-report.md)。联网阻塞已定位：现有launcher每套也请求在线metadata，没有可直接使用的离线入口。必要源码和历史官方metadata已在Old.zip中定位；下一步实现仅用本地资源模式并离线验证，本轮尚未改产品代码。

## CPU设置、实测与恢复记录已离线接通（2026-12-01）

按用户确认，75W为EC长时功耗设置，不要求CPU持续达到75W。每次运行现依据同一次官方界面/EC读数记录设置确认，关联Blender成绩、实际功耗、温度、部分失败数据和最终恢复；UI分别展示，缺测不补零、温停不当完成，FormalEligible仍false。WinUI3/C#工程src/产品、tests/验证、docs/设计职责不变，本轮证据在.tools/cpu-run-record-20261201/。

新增18项测试，完整允许离线集合581/581通过；最终文案改动后相关3项再通过。Tests/App最终Release均0警告/错误，独立整合审查无待修项。新版及配套helper在.build/cr/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/，临时环境.build/cre/；旧.build/bin未覆盖。详见[本轮完成记录](.tools/cpu-run-record-20261201/result-report.md)。本轮没有UAC、GUI、EC/温度访问或负载，实际Blender整体流程待后续验收。
## 75 W短负载重测已温停并恢复（2026-12-01）

用户授权的重测已执行：起温73°C，约39.176ms后86°C触发85°C保护；官方界面与固件均80/80/165→75/80/165→75/80/165→80/80/165，全部进程退出。50ms快照仍仅取得1条能耗、0个功耗区间，不能判定75W生效。前次63.83ms温停和本次原始记录均保留。

工程为WinUI3/C#性能测算模块，src/产品、tests/测试、docs/设计；本次工具/结果在.tools/game-pl1-load-rerun-20261201/，构建/环境在.build/gpr/和.build/gre/。产品源码未改；离线20/20、构建0警告/错误、444输入现场后匹配。详见该包result-report.md。下一步建议先核对温度读数与启动瞬间行为，本轮不再追加负载。

## 75 W负载触发温停，恢复成功；已授权重测（2026-12-01）

前次实际负载约63.83ms后86°C触发85°C保护，两路自动恢复80/80/165W；只有1条能耗记录，未得到功耗区间。用户要求重新进行，本次新包.tools/game-pl1-load-rerun-20261201/准备将原始能耗快照间隔改50ms，其余负载与保护沿用。WinUI3/C#性能测算工程src/产品、tests/测试、docs/设计职责不变，产品源码未改；旧包和结果完整保留。

## 75 W短时负载检查等待管理员确认（2026-12-01）

本次独立检查包离线准备完成：采集/保护10项、既有控制恢复10项通过，分析5项通过，Release0警告/错误；两项证据处理缺陷已复现修正并独立复核关闭。444项实际输入一致。用户已同意这次约30秒检查，唯一请求器已创建attempt.marker并请求UAC；最后核对尚未提升或启动负载，不能重新运行请求器。WinUI3/C#工程的src/产品、tests/验证、docs/设计职责不变；本次包和待完成现场保存在.tools/game-pl1-load-20261201/，产品源码未改。

## 75 W短时负载效果检查准备中（2026-12-01）

用户同意验证75 W在短时CPU负载中的实际效果，按约30秒（5秒预热、25秒观测）准备一次检查。沿用80/85°C和100ms保护、游戏档双路读回及恢复；本次尚未运行。WinUI3/C#性能测算模块仍由src/产品、tests/测试、docs/设计组成；一次性采集、离线验证和现场证据将放在.tools/game-pl1-load-20261201/，产品入口不变。

## 游戏档点停止恢复和退出验收（2026-12-01）

用户对追加单次无负载点停止验证回答“好的”，本次已执行，许可已消费，不自动重复。RunId `1e480054-13be-4c39-907b-ce655f1086a7`，四阶段两路80/80/165→75/80/165→75/80/165→80/80/165，身份相同、ReadError均空。实际点击“停止 CPU 诊断并等待恢复”，WorkStarted=true、Cancelled=true、Recovery=Restored、Error=null；无人工恢复。14:29:15再点“完全退出”正常关闭，PID11708和助手均不存在，无强杀。

当前WinUI3/C#模块目录职责：`src/`产品、`tests/`离线验证、`docs/`设计、`.tools/`工具与证据。本轮`.tools/blender/gp1-stop-click-20261201/`保存按钮证据、结果副本、过程和退出状态；六产物及七旧结果摘要不变，无源码/构建/提交/推送。前一轮523d0719仍是正常结束，不回写成点停止。两种无负载恢复已通过，负载实际限功耗与正式测算未验；恢复失败退出弹窗仅沿用离线验证，本次只实测恢复成功后的完全退出。以下保留历史状态。

## 修复后正常结束恢复验证（2026-12-01）

当前WinUI3/C#性能工程目录职责：`src/`产品、`tests/`验证、`docs/`设计、`.tools/`工具及现场。`.tools/blender/gp1-stop-fixed-20261201/`保存本次获批一次无负载检查；RunId `523d0719-41c0-449e-9e69-16ab331d4840`，四阶段两路80/80/165→75/80/165→75/80/165→80/80/165，ReadError全部为空。`WorkStarted=true`、`Cancelled=false`、`Recovery=Restored`，未点停止，不能说点停止恢复通过。控制助手已退出，主窗口保留；六产物与启动前相符，旧结果未改。没有Blender/负载/正式成绩。

这次单次许可已执行，没有自动重试；主线程已请求用户追加一次专门点停止的验证，回复前不得再次启动。追加结果另存，不回写此次正常结束为取消。根因修复和退出修正源码保持，无新编译或提交推送。

## 固件 WMI/COM 修复范围（2026-12-01）

当前 WinUI 3/C# 工程中 `src/` 为产品、`tests/` 为离线验证、`docs/` 为设计。`.tools/firmware-com-20261201/` 保存 COM 取证、改前备份和修复结果；`.build/fw/` 与 `.build/fwe/` 为隔离构建及临时环境。本次获批只读 WMI 诊断实际执行原版3次、修正版3次，许可已用完，不扩成硬件读回或功耗调节许可。

原版第一次成功、第二和第三次在 `GamePlFirmware.cs:82` 的动态 WMI 属性读取失败；修正版通过固定属性集合读取六字段，3/3成功。驱动和设备身份保护未削弱，无查询重试或身份缓存；底层 DISPID 缓存原因未独立证明。探针原生设备接口为抛异常的禁用实现，未访问固件寄存器或修改功耗。25项相关离线回归通过，两 Release 0警告/错误，主程序和助手已更新原 `.build/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/` 并逐文件匹配最终构建，新版未启动。实际固件双路读回和停止恢复仍未复验，下一次实机范围须另定。部署详情见本次 README 与 `app-update-result.json`。

## 完全退出修复与验证范围（2026-12-01）

当前工程为 WinUI 3/C# 性能测算模块，`src/` 产品、`tests/` 离线验证、`docs/` 设计、`.tools/` 工具与证据。`MainViewModel.StopForExitAsync` 在停止清理结束后，对恢复未确认调用可选确认回调；无回调或拒绝继续留在窗口，接受才释放剩余资源。`MainWindow.ExitAsync` 提供默认“留在窗口”的原生弹窗。不得把用户确认退出当成恢复成功，不得清除失败记录或解除写锁。

本轮 4 项新用例完成失败到通过验证，相关 9 项及完整允许离线执行的 563 项通过，两 Release 构建 0 警告/错误，独立代码审查未发现待修问题。未运行 2 项实际 CPU 基准、功耗调节或新的 GUI 验收。改前副本和验证位于 `.tools/exit-recovery-20261201/`；`.build/x/` 是隔离构建，`.build/xe/` 为工程内构建环境。已核实旧程序任务停止、辅助进程不存在，保存日志后结束旧进程 PID 12336；修正版已更新到 `.build/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/`，全部构建文件匹配，新版未启动。更新详情见本次 `app-update-result.json`；以下实机记录均保留其当时状态，不复用旧现场许可，固件读回与自动恢复故障仍待解决。

## 当前工程与读写范围（2026-12-01）

本文件所在目录就是 WinUI 3/C# 性能测算模块的工程根目录。2026-12-01 核实根目录已有 Git，`master` 指向空初始提交 `f4d961ecbea78454fb3ddd8779afb20b4b94e6c4`；产品源码尚未纳入该提交。`src/` 是产品，`tests/` 是离线测试，`docs/` 是设计，`.tools/` 存放本地 SDK、校准器和 Blender，`.recovery/` 保存原 Git 仓库备份、恢复及验证记录。存储与校准以当前根为边界；`.tools/q/` 是启动器缓存，`.tools/blender/` 保存启动器、遥测脚本和结果。

`.worktrees/46b1/` 是从 C 盘自动工作树迁来的 Git 链接工作树，Git 登记和 Codex 附件均已指向此 D 盘路径。它基于空提交，仅有 Git 关联文件和本次说明，不包含 `src/`、`tests/` 或构建资源，不得当作完整开发副本。`.worktrees/` 在本机 `.git/info/exclude` 中排除；迁移前记录为 `.worktrees/migration-46b1-before.json`。C 盘旧 `.git` 文件已由用户手动删除，并经只读核对确认；旧位置现为空目录。当前聊天默认目录尚未切换，命令必须显式使用 D 盘路径。本次不创建提交或推送，不运行编译、测试或硬件。

`New/` 不再存在，`Old/` 已移除。根目录中的 [Archive](Archive/README.md) 是只读历史资料，不用作构建源、运行目录、写入或清理目标。以[当前迁移说明](.recovery/flatten-root-20261201/README.md)区分当前路径与下文历史记录；读旧证据时不要复用原现场许可，新的实机负载另行授权。

设计用的 HTML 样图在 [docs/previews](docs/previews/README.md)；下文旧记录中的 `previews/` 指迁移前的位置。`.build/obj/`、`.build/e/` 可由构建流程重新生成；`.build/bin/` 中主程序及同目录的控制助手要配套保留。`.packages/` 是离线还原的包源，`.tools/q/` 是实际渲染资源，均不作临时缓存清理。

## 游戏档停止恢复复验（2026-12-01）

`.tools/blender/gp1-stop-20261201/` 保存本次一次无负载复验及手动恢复核对。当前 `.build/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/` 的配套产物已核实包含修复及根路径迁移。写前两路 80/80/165；调低后和清理前界面 75/80/165，固件均报 COMException 0x80004005。WorkStarted=false、Cancelled=false、Recovery=Failed，未点击停止。用户手动恢复后同一官方窗口读到 80/80/165；最终固件未知，不能记为自动恢复成功。助手已退出，主程序锁定后续写入并保留窗口。

本次许可已执行，不自动重试。先定位 `src/PerformanceTuner.CpuControl.Windows/GamePlFirmware.cs` 中 WMI/COM 身份检查的具体失败调用，再修复和另行复验；现有日志不足以确定具体 COM 操作。产品与目录职责不变：`src/` 为产品、`tests/` 为离线测试、`.tools/` 为工具与证据、`docs/` 为设计；本轮未改产品源码、编译或运行 Blender。

## 搬家前恢复目录的状态（2026-11-30）

`new` 为独立的本机 Git 仓库，初始分支名为 `main`。不要整目录排除 `.tools/`：四个配套工程、链接到产品的 `EcPlNative.cs`、`cpu-temperature/deps/` 下的两个编译依赖，以及固定哈希的 `rt1/` 脚本需要保留。SDK、包缓存、固件镜像、Blender 可执行文件和 `.recovery/` 不入库。提交和推送须按用户指示执行。

本目录是 WinUI 3/C# 性能测算模块的恢复副本：`src/` 为产品、`tests/` 为离线测试、`.tools/` 为工具和已找回的资源、`.recovery/` 为恢复及验证记录。`JsonStore.AllowedWorkspaceRoot` 指向 `D:\Tools\Codex\Codex Project\new`；原工程不可作存储或校准输出目录。[迁移验证](.recovery/workspace-root-migration/report.md)的 12 项和[补齐文件后的 168 项](.recovery/direct-168/report.md)均在该版本直接通过。另 379 项是迁移前的直接验证结果；2 项 CPU 基准用例未运行。旧实机记录不代表恢复目录经过实机测试。

## 游戏档 CPU PL1 停止检查：现场未到停止阶段（2026-11-30）

本机游戏 Profile-1 写前界面与固件均为 80/80/165 W；测算程序调低后同一官方窗口读到 75/80/165 W，但辅助程序没有保存 `applied` 的双路证据，未开始工作或点停止。后经同一官方滑块单独恢复，界面读回 80/80/165 W，终值无固件读回，不得写成自动恢复成功。旧测试窗口因未确认而锁定写入，未强制关闭。无 Blender、GPU 或正式成绩。

`src/PerformanceTuner.CpuControl.Windows/` 是官方窗口和只读固件适配器，`src/PerformanceTuner.Core/GamePl1Control.cs` 管停止和恢复；`tests/` 为验证、`docs/` 为设计，[.tools/blender/gp1](.tools/blender/gp1/README.md) 分别保留现场及修正后的构建。离线 19/19、Release 0 警告/错误；原始异常的底层来源未知，修正版不补造读数。下一件事仅为新许可下的一次游戏档无负载点停止验证；先确认固件原值，不能自动再跑或转入七轮。

## CPU 功耗上限读回与恢复核对（2026-11-30）

`src/` 是 WinUI 3/C# 性能测算产品，`tests/` 是离线验证，`.tools/` 保存工具和实测原件，`docs/` 保存设计及本次[读回与恢复核对](docs/cpu-power-readback-and-restore-2026-11-30.md)。本次同一游戏档的一次实测确认：官方界面长时 80 → 75 → 80 W，固件候选 80 → 75 → 80，封装寄存器三次保持 PL1/PL2=120/120 W。设置读回、有效负载上限与产品异常停止恢复应分别判定。

核心控制会话仅在适配器明确保证当前写入未提交时保留前次确认状态。普通中止的结果与恢复结果分别记录，发布成功报告遇中止仍保留禁用保护。三处修复、4 份源文件原件、Release 构建和 86 个相关替身用例见[离线验证包](.tools/blender/cpu-control-stop-20261130/README.md)。

按用户确认，办公模式不能调 CPU PL，游戏和狂飙可以调。办公档按原设置测量。[本次自动对照](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/game-pl1-20261130/ui-auto/README.md)仅动游戏 Profile-1 的长时功耗，用可见界面实际数值协调三次硬件采集；短时/PL4 均保持 80/165，三次关闭正常，一次提权、退出 0，无服务缓存或负载。旧服务/人工入口未运行。下一件事是接入测算程序的写后读回和停止恢复，另验实际负载上限；正式控制保持不可用。

## 最新状态：三个场景的 CPU 采样时间已复核（2026-11-30）

已用保存的诊断数据补齐三个场景的 12 个计数采样时间差。每个场景两端都读到了 12 个逻辑处理器，末次扫描在渲染结束后约 6 到 13 毫秒开始。逐处理器读取时间不同，CPU 平均频率继续留空。六个采样边界附近温控均未超限，整套已记录的实际保护间隔最长为 93.48 毫秒，低于办公档 125 毫秒门槛。此次没有重跑 Blender 或访问硬件。

本工程是 WinUI 3/C# 性能测算模块：`src/` 产品、`tests/` 验证、`docs/` 设计、`.tools/` 工具及证据。[采样对照表和逐处理器明细](.tools/blender/cpu-sampling-quality-20261130/README.md)区分渲染、能耗和计数窗口。下一件事是确认 CPU 功耗设置可独立读回、原值能保存，并在正常结束或中途停止后验证恢复。

## 最新状态：本次 CPU 渲染遥测诊断已完成（2026-11-30）

第一次运行包的 UAC 确认被取消，许可已消费；该包没有提升或启动 helper，旧记录保留。按用户要求重新准备了新包、新 RunId `5329e987-7d11-46bf-b585-1699ed9642bf`。新包离线门禁7/7通过，请求器与提升入口 VerifyOnly 各匹配46项固定文件和14,040项缓存，`Executed=false`。新 UAC 请求通过，requester、elevated runner、helper 均退出0，没有重试。

单套 `monster`、`junkshop`、`classroom` Blender CPU 诊断完成。原始分析报告因分析器未适配现场manifest结构返回incomplete/退出2并保留；新包修正场景映射、Int64温控索引及嵌套APERF/MPERF读取后，独立新报告complete、0 issues。三个渲染窗口的功耗复算与记录相符，分别14.954465W、14.955235W、14.954489W；每窗保留12个逻辑处理器原始计数，平均MHz仍未知。3,830次温控检查最高63°C，样本年龄最大0.674ms、判定间隔最大93.446ms，均低于既有100/125ms界限。DTS/计数器/EMI和Job清理均有成功记录。

运行后14,040项缓存与46项保护输入无变化；新增4个Python bytecode文件及动态launcher日志保留在工程内。该运行未使用WPR，不能据此断言Blender全部工程外写入为零。15W仍是用户报告标签；没有功耗控制/恢复、正式Summary、GPU或产品推荐。

工程为WinUI3/C#性能测算模块：`src/` 产品、`tests/` 离线验证、`.tools/` 工具与证据、`docs/` 设计；本轮完整原始结果、分析、门禁和快照见 `.tools/blender/cpu-telemetry-check-rerun-20261130/`，第一次取消包留在 `.tools/blender/cpu-telemetry-check-2026-11-30/`。

下一件事：依据本次三个场景的调用/采样时间外延和12处理器原始计数，安排有限采样质量复核；正式功耗控制与恢复仍需单独完成，GPU暂不开发。

---## 最新状态：CPU渲染调用遥测已离线接通（2026-11-29）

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
## 最新状态：CPU测算五项整体检查完成，正式接入缺口已列明（2026-11-29）

已一次检查正式接入、缓存路径、停止清理、保存读取与展示。缓存复用、清理及保存展示的有限源码检查未发现需要小修的明确缺陷；产品/测试改动0，无新构建或测试，不把旧501项通过当成本轮结果。Blender程序、场景和配置缓存仍按工程内路径使用，零工程外写入审计保持Incomplete/NotAssessed，按用户要求收口，不再钻Opcode84或阻断其他离线工作。

主要未完成项是正式CPU接入：入口仍为三个Unavailable适配器及空store，缺可信控制读回/恢复、共同窗口遥测与正式逐轮数据生产者。独立参考采集成功不等于正式一键测算可用。沿用Blender独立参考定位、CPU/GPU共同RunId及既有温控条件，不修改正式负载或每档政策；GPU暂不开发。

工程为WinUI3/C#性能测算模块，src/产品、tests/测试、.tools/工具证据、docs/设计。本轮.tools/blender/cpu-integration-sweep-2026-11-29保存analysis.md整体结论、integration.md接入缺口、cache-cleanup/与save-display/检查、review/独立审查、verification.json文档核对及before-status/三份状态副本。源码检查不代表实际App验收，无新App/UAC/Blender/helper/硬件/WPR/网络、提交推送或根Goal。

下一件事：回到CPU正式接入，先确定正式CPU负载与每档轮次规则，再把真实采集、控制恢复、保存和展示一批接通。以下保留历史。
## 最新状态：剩余事件与进程归属缺口已限定核对（2026-11-29）

仅用已保存summary/NDJSON与本地TraceEvent4.0.2定义完成调查。146条Opcode84均完整40字节，但44处FileIO注册/模板无对应定义，不能猜字段；本轮有限本地来源不足，保留Unknown。全局进程解码警告对应87条Defunct op39/v5与41条未识别op11/v2；目标2进程13线程实际均有正常起止，不把全局标记误说成目标生命周期缺失。

43条RootPidUnbound全在root Stop后0.1063–5.6624ms，21 Cleanup/22 Close、没有Write；31条孤立OperationEnd仍缺请求/路径证据，不能把ExtraInfo当写入字节。主线程5项保存输出核对通过，归属结论独立复核无问题；Opcode84调查完成并交叉核对。本轮没有新ETL扫描、构建测试、网络、现场/UAC/WPR/helper/Blender/硬件/GPU或规则放宽，旧分析器/结果不变，未提交推送或启动根Goal。

工程为WinUI3/C#性能测算模块：src/产品、tests/测试、.tools/证据、docs/设计；本轮remaining-event-gaps-2026-11-29保存opcode84/本地定义、attribution/逐条分类、两项报告、归属独立复核和analysis.md。旧Incomplete/NotAssessed及晚到NTFS名称边界保持，不能宣称Blender工程外零写入。

下一件事：准备仅从已存ETL定向导出128条进程原事件与31条完成的全流请求关系；先验证导出器，不重新跑Blender。Opcode84分支在取得匹配经典身份/版本的可信定义前保留未知，不继续猜测。以下保留历史。
## 最新状态：目录与目标名称补证完成，恢复晚到NTFS线索（2026-11-29）

独立副本补齐DirEnum/DirNotify解析、目标名称/history选择及成功完成区间并集。主逻辑65/65、目录31/31、CLI4/4、最终Release0警告/错误，实现规格/质量独立审查PASS；限定结果独立复核一致、无阻断，报告由主线程按代理实际返回保存。18源码/11产物/7依赖冻结，Audit/Boundary/Mapping保持，旧证据不回写。

只对已保存同一ETL分析一次，退出2且无failure；两遍各246586事件、报告丢失0、输入摘要保持。3321目录解码，14/153788相关名称完整保存，七通道和目标history无截断。五已知文件局部支持5/5，结束marker覆盖140、操作总量280；39原Write Finding逐项不变，独立名称为20 SupportedAtWrite/19 Unknown。6旧孤立OperationEnd已配入目录请求，原完成字段保留。

两剩余对象19次/147456完成字节有晚到同Key FileRundown：D:\$LogFile（17次/139264）和D:\$Mft（2次/8192）。它们为NTFS元数据线索，名字在写入之后，之间各有138条未知Opcode84；缺Create与连续名称关系，仍不能倒填写入路径或把旧Location改Inside。原“整个ETL缺名”初步假设已撤回；初稿核验13/15保留，修正集合计数与晚到名称解释后15/15，未改原输出或重跑分析。

整体Capture/NameFunction/Unnamed均Incomplete，FileWriteAuditNotAssessed；146未知事件及原进程/归属缺口保留，确认工程外0不等于零外写。工程为WinUI3/C#性能测算模块：src/产品、tests/测试、.tools/证据、docs/设计。本轮file-name-mapping-offline-2026-11-29保存新分析器、目标清单、一次analysis-result、review、analysis.md和状态副本。无新现场/UAC/WPR/helper/Blender/硬件/GPU、产品/校准器/温控改动、提交推送或根Goal。

下一件事：限定核对剩余Opcode84与进程/归属缺口的本地解析依据，明确现有ETL证据上限；不自动重跑Blender。应用缓存路径与文件系统元数据分别说明，正式测算接入仍等待写入范围验收。以下保留历史。
## 最新状态：目录事件与目标名称离线补证实施中（2026-11-29）

用户同意只用既有ETL补齐目录事件与名称明细；新独立包已复制25来源文件，33旧保护来源固定，目标清单为8 FileKey/12 FileObject/39 Write。TraceReader未接入已有FileIODirEnum类型，使3321目录事件未解码；全局名称/history因无关名称触顶。另发现结束marker的140+140重叠完成不应按请求4096或简单相加计覆盖，已保存60项中7项RED。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/证据、docs/设计。本轮.tools/blender/file-name-mapping-offline-2026-11-29含design/implementation-plan、analysis-tool副本、target-set、build/review与before-status；代理负责目录schema，主线程负责相关键筛选与完成区间。原Audit/Boundary、旧包与产品/校准器/温控保持；无网络、现场/UAC/WPR/Blender/硬件/GPU、提交推送或根Goal启动。

下一件事：完成定向RED/GREEN与独立审查，再用新工具对同一ETL运行一次；Opcode84等未支持事件保持未知，不为通过放宽判据。以下保留历史。
## 最新状态：名称验证一次完成，4/5局部名称成立，整体仍不完整（2026-11-29）

本次许可已消费，唯一UAC/WPR/无渲染helper运行正常结束，约7.33秒，10命令退出0、5文件写入/刷新/关闭成功，载荷7015577字节。准确WPR实例停止且空闲，无timeout/kill/cancel；18固定输入、8旧保护项、35原输出匹配，原片及44现场/分析文件身份保留。执行独立复核矛盾0，所有代理已结束，没有自动重试。

新ETL只分析一次，两遍各246586事件，保存的丢事件/缓冲计数0、摘要前后一致。4/5已知文件有请求前直接名称，含最后small-result和真正RootStop覆盖。结束marker名称已采到，但中间8条未解码Key的DirEnum触发现有全局歧义规则，写入成功而名称支持未通过；不能称缺名或已证名称冲突。

6额外对象共31成功完成/7167025字节：4个有前置同Key名称及连续字节线索，2个共19次/147456字节仍缺名，全部保留NoCreateObserved及未证路径。名称153788条仅保存25000，history也触顶；3467未知载荷已保存但语义未解。原CaptureIncomplete/NamePartial/UnnamedIncomplete、FileWriteAuditNotAssessed不变，确认工程外0不是零外写证明。名称独立复核一致，17引用身份保持。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本次file-name-mapping-probe-2026-11-29含output/、analysis-result/、analysis.md、两项结果review、result-identities及状态副本。README只同步状态并保留审阅版本，生产源码/产物、产品/校准器/温控未改，无GPU、提交推送或根Goal启动。

下一件事：离线处理已定位的目录事件解析与名称截断，用本次ETL限定复核，不重跑Blender或新增现场；正式测算接入仍等待文件写入范围验收。本轮未自动开始下一项实现。以下保留历史状态。
## 最新状态：名称映射单次现场已结束，初步结果部分通过（2026-11-29）

本次许可已消费，唯一运行正常退出；请求器/提升/helper均0，10条命令0，无超时/强杀/取消，WPR准确实例已停止并空闲。五个文件全部写入/刷新/关闭，ETL已保存；运行后18固定输入、8旧保护项匹配，35输出文件已登记。没有自动重试。

新ETL只分析一次，两遍各246586事件，输入前后摘要一致。五文件中4项有写入前可信直接名称，包括末步small-result；helper-end.marker未获同等证据。名称153788条仅保存25000条，history上限和未知事件使Capture=Incomplete、NameFunction=Partial、UnnamedObject=Incomplete；工程外确认数0不能当零外写验收。两项独立结果复核进行中。

工程为WinUI3/C#性能测算模块，src/产品、tests/离线测试、.tools/证据、docs/设计；本包file-name-mapping-probe-2026-11-29含output/真实现场、analysis-result/只读分析及after-run-before-status/七份状态副本。无Blender/传感器/GPU负载，产品/校准器/温控未改，无提交推送或根Goal启动。

下一件事：限定核对已保存明细中的结束marker和六个额外对象，再完成真实结果收尾；不重跑现场。以下保留批准前状态。
## 最新状态：名称映射无渲染验证已获单次许可，即将执行（2026-11-29）

用户本次“允许”批准run-disclosure.md中的一次UAC、WPR和五步无渲染文件验证，以及结束后只分析这一次结果。批准前246项准备身份及18份文档摘要匹配，19份批准前文件副本保留；18执行输入未修改。许可已记为true/false，即将由唯一请求器消费，失败或取消不重试。尚无真实名称结论。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本次file-name-mapping-probe-2026-11-29保存批准记录、helper/analysis-tool和后续output；最多7023487字节测试载荷，包含末步4807字节和真实进程退出，无Blender/温度功耗/GPU负载。旧证据、产品/校准器/温控保持，无提交推送或根Goal启动。

下一件事：启动唯一请求器、跟踪至退出，再核对采集、五文件名称与额外无名对象三项结果。以下保留批准前历史。
## 最新状态：无渲染名称映射验证包离线完成，待本包一次许可（2026-11-29）

helper、采集入口和独立分析器已完成，采集/分析独立规格与质量审查均PASS、遗留0/0/0。helper 23/23、采集替身36/36、门禁31/31、配置7/7与变更5/5；分析48/48、CLI4/4，Release均0警告/错误。18项执行输入固定，两个实际VerifyOnly各18/18、Executed=false。分析25源码/配置/依赖+12来源+11产物匹配，测试与CLI DLL等同正式DLL；没有重跑旧87项或解析旧真实ETL。

新包许可false/false，无本包UAC/WPR/生产helper/Blender/硬件。五步载荷最多7023487字节（约6.70MiB），只增加Filename关键字，完整观察包含结束阶段marker后的4807字节及真正ProcessStop。采集、五文件名称、额外无名对象三轴分开；未观察/晚到/冲突/未知/丢失/截断不提升为证明，不能回填旧16条或宣称Blender零外写。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/file-name-mapping-probe-2026-11-29保存helper/与helper-bin/、采集脚本、analysis-tool/、tests/build/review、before-status/和before-closeout-status/。8旧保护输入保持；产品/校准器/温控/GPU未改，无提交推送或根Goal启动。closeout.md与preparation-verification.json给出最终身份及未执行证据；旧准备/失败记录保留。

下一件事：按run-disclosure.md请求本包一次UAC、WPR和约6.70MiB无渲染文件验证；获准后只执行一次并分析，不自动重试或转入Blender。正式测算接入仍等待文件写入范围验收。以下保留历史状态。
## 最新状态：名称映射验证包离线实施中（2026-11-29）

用户已同意离线实现。五步无渲染helper完成23/23检查、Release 0警告/错误；采集替身36/36、门禁31/31、配置7/7与变更5/5通过。正式只读入口与采集配置规范化路径/身份/时间预算一致。独立采集审查及直接名称分析器实施进行中，尚未固定最终执行输入；新许可false/false，无本包UAC/WPR/生产helper输出。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/file-name-mapping-probe-2026-11-29保存helper/、helper-bin/、采集脚本、analysis-tool/、tests/build/review及before-status/。本轮不重扫旧ETL、不改产品/校准器/温控，不做GPU、提交推送或根Goal启动。旧Unknown/Incomplete及缓存验收边界保持。

下一件事：完成分析器、两项独立审查和最终身份绑定，再展示一次无渲染现场的具体清单并请求新许可。以下保留历史状态。
## 最新状态：名称映射最小方案已形成，尚未实施或现场验证（2026-11-29）

离线核对确认旧WPR配置只有ProcessThread/Loader/FileIO/FileIOInit，没有显式Filename；本地Microsoft文档和schema支持Filename名称记录。此配置缺口不等于16条未知写入的唯一根因。现有分析器仍要求同FileObject成功打开，单加关键字不会自动解决路径判定；方案先独立保存直接Key/Name与时序证据，原resolver及旧Unknown/Incomplete不改。

建议下一阶段准备无Blender/硬件负载的小验证包：新一次WPR仅增加Filename，复现两marker及三种保存大小的5步CreateNew/Write/Flush(true)/Close，测试载荷上限7023487字节（约6.70MiB）。完整窗口包括最后4807字节及进程Stop；新建名称通过不代表预存对象已覆盖，晚到/冲突/缺失名称继续未证，不能跨运行用旧指针回填16次。采集正常、名称功能、无名对象解释三项分开，不能升级为Blender零外写验收。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/file-name-mapping-plan-2026-11-29保存design.md、source-evidence.md/json、review/和before-status/；仅文档/已有来源核对，无采集程序或新现场、产品/校准器改动、GPU、提交推送及根Goal启动。11份来源身份已记录，3份改前状态保留。旧现场许可已消费，本设计不构成新许可。

下一件事：按方案完成独立无渲染验证包的离线实现与检查，再展示具体命令/时长/副作用并申请新一次现场；当前正式测算接入仍等待文件写入范围验收。以下保留历史状态。
## 最新状态：27次未定路径写入已限定复核，16次仍无法定名（2026-11-29）

11次与工程内manifest.pending、capture.log、helper-outcome.json有强关联：同保存阶段FileKey、连续offset、成功完成字节分别5855521/1154967/4807，与现存文件长度一致，并全部位于同线程对应Flush窗口。目标对象与具名打开对象不同，原Confirmed/Unknown和候选名保留，不提升为唯一物理路径证明。

另16次共106496字节，涉及两个无名对象；全ETL可解码匹配分别292条Write及6457条Write/9条Read，无名称/Create/Close。16次都落在开始/结束marker或三份结果的Flush窗口内，但时间重合不能定名或定盘符。一次原ETL补读2048643事件、16036行无截断；54条完整请求/完成与原finding相等，输入摘要不变。全事件62种schema计数中已识别名称事件为0，未知FileIO语义及ProcessDecodeIncomplete仍保留；不得把零名称扩大为任何未知payload都不可能含名称。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/file-write-audit-unresolved-2026-11-29保存target输入、focused-export/限定提取器、export/、review/、analysis.md/json与before-status/。新工具离线构建0警告/错误、10/10选择检查及9/9提取保真核验通过；原现场/ETL/正式分析器/产品/校准器不改，无新Blender/WPR/UAC/硬件、GPU、提交推送或根Goal启动。

缓存配置与既有缓存清单仍在工程内，但全运行零工程外写入验收仍未通过，整体Incomplete。下一件事：先明确文件名称映射缺口的最小取证方案，再决定是否另批新一次现场；本轮不继续重扫或重跑，正式测算接入继续等待文件写入范围验收。以下保留历史状态。
## 最新状态：旧文件名误报已修正并用原ETL复核（2026-11-29）

新独立分析器补同FileObject成功Create/未Close/名称一致门槛，保留成功操作和候选名称，未证路径标Unknown。原7条成功写入不再作为确认工程外写入，也未自动改为Inside。RED76/87后GREEN87/87、Release0警告/错误；规格/质量/整合独立审查PASS、遗留0/0/0。33项源码/产物身份匹配，旧包代码、产物和记录不回写。

只对已保存同一ETL分析一次，两遍各2048643事件、462034目标行/26进程、进程树及marker保持，输入摘要不变。8/8复核确认7条完整Event/Completion原字段不变、Result=Confirmed/Location=Unknown。新OutsideRequests190、ConfirmedOutside0；2452条未证明细全部保存，含27次成功Write（11缺可信打开、16缺路径），都来自helper6212。整体仍Incomplete，不能据零确认数宣称零外写，原全量明细截断/未知操作等限制保留。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。新.tools/blender/file-write-audit-path-fix-2026-11-29含analysis-tool/修正版、before-change/、analysis-result/、review/及analysis.md；原审计包继续保存现场ETL和历史误报。首次核对的时区文本转换误判已单独修正，旧失败证据保留；无新Blender/WPR/UAC/硬件、产品/校准器/温控改动、GPU、提交推送或根Plan/Goal启动。

下一件事：用现有记录限定核对27条成功但路径未知写入的对象/标识与保存阶段关系；不因解析问题重跑Blender。正式测算接入仍等待文件写入范围验收。以下保留历史状态。
## 最新状态：文件写入审计已结束，工程外零写入尚未证实（2026-11-29）

本次获准CPU三场景＋WPR文件跟踪已执行一次并消费许可，无重试。三场景完成，10条命令退出0，WPR准确实例停止且空闲，Job/DTS/EMI清理正常。4471条温度最高64°C，完整检查间隔最大77.9997ms，样本年龄最大0.2997ms；退出尾段352.1796ms没有后续测温记录，不扩大为全程连续保护。办公/15W为用户报告，125ms间隔等既有保护条件保持。

14040固定缓存未变；36执行输入及21历史保护项显式匹配，动态launcher日志222243字节留副本，程序/场景缓存仍在工程内b52/q。原ETL两遍各2048643事件，报告丢失0；原详细输出截断后，仅在同一ETL补出197条工程外候选：184失败、6打开已有、7写成功但路径冲突。7条原标C盘DLL，独立复核发现旧对象名称与新FileKey冲突，支持工程内manifest写回关联，不能当确认写C。未知路径/操作和System代写范围仍不完整，故既不宣称工程外写入已证，也不宣称零外写。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本次file-write-audit-2026-11-29含output/原ETL、analysis-result/原分析、analysis-outside/聚焦明细、focused-export/、path-evidence/及两项review，analysis.md和path-adjudication.json说明真实边界。7份收尾前状态副本保留；原分析器/采集器和旧证据不回写。本次只新增离线补导出与报告，产品/校准器未改，无GPU、提交推送或根Plan/Goal重启。

下一件事：修正分析器派生FileName的生命周期可信度，再用已保存ETL复核路径未知/冲突；当前“所有写入在工程内”验收未通过，正式测算接入暂后置，不需为解析问题再跑Blender。以下保留先前状态。
## 最新状态：Blender文件写入审计已获单次许可，即将执行（2026-11-29）

用户本次“允许”批准本包一次UAC、CPU三场景及WPR文件跟踪和结束后离线分析。批准前13份许可/状态/固定清单副本保留，执行文件和分析产物与最终准备摘要匹配。即将通过唯一请求器消费许可；尚未产生真实文件写入结论，失败不重试。沿用办公/用户报告15W和原125ms温控条件，非限值读回，不切档或改功耗。

工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本次file-write-audit-2026-11-29保存批准记录、单次采集、analysis-tool及后续output。无GPU工作、提交推送或根Plan/Goal重启。下一件事是持续跟踪这一进程至退出，再分析实际工程外写入。以下保留批准前历史。
## 最新状态：Blender文件写入审计离线完成，待一次现场许可（2026-11-29）

已完成工程内缓存配置核对、新单套CPU三场景WPR File审计包及只读分析器，采集/分析独立复核均通过，遗留问题0/0/0。helper28/28、WPR替身34/34、门禁89/89、静态7/7与XSD通过；两入口VerifyOnly各36固定/14040缓存匹配且Executed=false。分析器最终74/74，初审12项CLI通过、修复后正式构建与一次入口核验通过；两项P2已修复，RED/初审/旧证据保留。

这些仅证明离线准备，不能证明真实运行没有工程外写入。现有路径配置均工程内，但旧七轮/monster没有完整文件事件记录；新一次需跟踪实际进程树、操作与完成状态。未知路径、缺生命周期/事件、Rename目的路径或SetInfo等语义缺口保留Incomplete，不声明System代写/内存映射写回或全系统C盘零写入。

本包许可false/false，无UAC/WPR/Blender/硬件新运行，旧许可不复用；办公/用户报告15W、现有125ms及温控条件保持，GPU仅了解不实施。工程为WinUI3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/file-write-audit-2026-11-29保存采集入口/helper、analysis-tool/、审查、改前快照和离线证据；产品/校准器未改，无提交推送或根Plan/Goal重启，CPU控制/完整产品仍Unavailable。

下一件事：按本包run-disclosure.md批准一次UAC、约3–5分钟CPU三场景负载及WPR文件跟踪（另加保存时间），随后只分析这一次结果，不自动重试。以下保留历史状态。
## 最新状态：Blender工程外文件写入审计，离线准备中（2026-11-29）

用户要求先核对Blender运行期间是否有工程外文件写入；GPU仅作了解，当前不接GPU，CPU正式接线暂后置。静态确认launcher缓存q、Blender r/appdata与r/temp/tmp、运行包的Blender专用用户目录均配置在工程内；旧七轮/monster的缓存前后核对不能替代文件事件跟踪，当前不能宣称工程外写入为零。

旧ProcMon记录不覆盖Blender，并有驱动/注册表残留历史。本轮在新包准备Windows内置WPR File文件事件记录、单套CPU三场景及TraceEvent离线分析；所有现场操作尚未获本包许可，未启动UAC/WPR/Blender/硬件。办公/用户报告15W、现有125ms保护和其他温控条件保持；旧许可不复用，不重跑七轮。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/file-write-audit-2026-11-29保存范围、计划、来源记录、before-status/及后续采集脚本/helper和analysis-tool/。产品/校准器源码未改，CPU控制/完整产品仍Unavailable，无提交推送或根Plan/Goal重启。

下一件事：完成新包离线准备与审查，展示实际运行时长、命令及系统记录副作用，再请求一次具体宿主检查许可。以下保留历史状态。
## 最新状态：正式逐轮接线缺口已核对，待确定Blender负载定位（2026-11-29）

用户同意继续上一项后，已核对真实采集、正式接口、报告保存和明细路径，并由一位只读子代理核对既有规则。Blender参考采集已有轮次原值，但现有IBenchmarkRunner/MeasurementPoint仅有设置点汇总；正式数据还缺共同窗口频率、可信控制读回与恢复证据。旧设计把Blender定位为独立参考，参考4＋3没有自动定义每档扫描及候选复测规则。

已向用户提出具体选择：先补内部数据接线并保留Blender参考定位，或明确将Blender作为正式CPU负载并调整接入方案。尚未收到此选择，未将默认预选当成答复。下一件事是根据选择确定真实生产者、逐档政策及旧报告兼容，再实施对应接线；正式CPU/GPU仍同一RunId，CPU内部阶段，不导入历史参考成绩充当新扫描结果。

本轮仅源码/文档只读核对及记录，无产品/校准器/schema变更、构建测试或新App/UAC/Blender/硬件/WPR/网络，没有提交推送。上一项提示与离线工具42/42、2/2及独立审查结论保持；CPU控制和完整产品仍Unavailable。工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计；本轮.tools/blender/formal-rounds-readiness-2026-11-29保存接线清单、来源摘要和状态副本。以下保留历史状态。
[本次接线核对](.tools/blender/formal-rounds-readiness-2026-11-29/findings.md)

## 最新状态：测算提示与逐轮离线报告已完成（2026-11-29）

正式开始/停止按钮前已加入可换行的“不操作电脑”提示，唯一产品改动为MainWindow.xaml一行。7项XML结构核对通过，App离线Release构建0警告/0错误，46项登记构建输入匹配。没有启动App，真实界面显示尚未验收。

独立Write-RoundOverview.ps1已实现：正式4预热＋3计分与monster诊断1预热＋3诊断分开呈现，预热单列、慢轮保留，缺轮/失败显示不完整，不补0；仅将原分析统计映射到新Markdown并计算极差占均值比例。最终42/42合成、2/2真实CLI通过。初审发现的诊断正式发布标记冲突已最小修复，原审查者复核关闭；两项规格/质量审查最终未关闭问题0/0/0，原38项和新增4项RED证据保留。

两份旧分析输入及6项保护源保持，新版正常报告与初版逐字节一致。正式monster第二次9.666721保留，总成绩均值35.512169、极差比例12.97%；独立诊断均值20.472118、比例2.74%，不据此建立稳定性合格线或改写旧成绩。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/measurement-guidance-2026-11-29保存工具、改前副本、build/隔离构建、verification/合成及真实文件证据、初审/复审及closeout.md。正式运行器和RunReport格式保持，真实逐轮UI尚未接通；CPU控制及完整CPU/GPU产品仍Unavailable。本次无新实机、UAC、Blender、硬件、WPR或网络，无提交推送或根Plan/Goal重启。

下一件事：回到正式测算接线，先补齐真实运行器的逐轮数据来源，再接入现有明细界面；CPU/GPU仍同一RunId，CPU为内部阶段。以下保留历史状态。
[本次交付](.tools/blender/measurement-guidance-2026-11-29/closeout.md)

## 最新状态：测算前提示已实现，逐轮报告工具实施中（2026-11-29）

用户“好的，可以”已批准本次实施。MainWindow.xaml在正式开始/停止按钮前加入可换行的“不操作电脑”提示，7项XML结构核对通过；App离线Release构建0警告、0错误，46份构建输入匹配。没有启动App，实际界面显示尚未验收。独立界面审查和离线逐轮报告工具实施正在进行，下一件事是完成工具合成/真实文件验证及独立审查。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/measurement-guidance-2026-11-29保存改前副本、界面差异、隔离构建、报告工具及验证记录；设计和实施计划仍在docs/superpowers。此次没有新实机、UAC、Blender、硬件、WPR或网络，没有提交推送；CPU控制与完整CPU/GPU产品仍Unavailable。以下保留历史状态。
## 最新状态：测算提示与逐轮明细离线接入准备完成（2026-11-29）

已完成正式测算前“不操作电脑”提示、逐轮成绩/波动展示的设计和实施步骤，独立设计复核无重要缺口。近期最小实现为开始按钮前静态提示＋复用既有分析结果的独立Markdown逐轮明细；原Measurements/Retests是扫描点与候选复测，不能当成同一设置内的重复轮。正式CPU/GPU仍同RunId，CPU阶段内部先行；真实逐轮UI随正式生产者接通，当前不新增CPU-only页面或报告格式迁移。

正式三场景分别列三次计分及均值/最小/最大/极差，四次预热单列；monster诊断独立标记，慢轮保留、不补0、不新增稳定性合格线或自动重跑。既有数据示例已经生成，旧总分及原始结果不改；文件Passed不等于统计稳定或产品可用。

本轮仅文档、现有源码/证据只读定位和展示示例，没有修改产品/校准器、构建测试、新实机/UAC/Blender/硬件/WPR或网络。16份来源文件保持，3份状态文档改前副本保存；CPU控制及产品整体仍Unavailable。没有提交推送或根Plan/Goal重启。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。设计与实施步骤位于docs/superpowers/specs/2026-11-29-measurement-guidance-and-rounds-design.md和plans/2026-11-29-measurement-guidance-and-rounds.md；.tools/blender/measurement-guidance-plan-2026-11-29保存rounds-preview.md、数据接点/独立复核、来源及改前副本。

下一件事：按具体计划实现一段XAML提示和只读离线逐轮报告，完成对应离线验证；不据此启动新实机或提前启用正式测算。以下保留历史状态。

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

## 最新状态：无人操作的monster最小对照方案已准备（2026-11-29）

基于用户补充第二套可能同时使用电脑，已准备1次额外monster预热＋3次诊断重复的方案，保留30秒配置和脚本内部预热，沿用办公/用户报告15W、50ms目标、125ms完整间隔、100ms样本年龄及80/85°C保护。预计4–6分钟（不含UAC等待），只观察此次无主动操作时是否复现明显慢轮；旧第二套不是受控操作组，新结果不能单独证明历史因果，原成绩和Summary保留。

只读检查发现校准器参数/循环和解析器均固定三场景，单monster入口尚未实现。本轮仅文档与源码只读定位，无构建测试、新实机、UAC、Blender、WPR、网络或阈值变更。下一件事是实现固定单场景诊断与离线验证，准备新单次执行清单后再安排现场；不复用旧许可。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。方案保存在.tools/blender/monster-idle-plan-2026-11-29/，包含plan.md、独立设计建议、来源摘要与改前状态副本。以下保留历史状态。

## 最新状态：三套计分波动已量化，精细基准适用性未证（2026-11-29）

基于本次既有七轮数据，monster正式第1/2/3套为10/5/10样本、31.481523/31.034308/30.860840秒；第二套聚合秒/样本约为另外两套两倍，算分和Summary无误。其首批及后续批次都慢，不能仅归为最后批次跨过30秒边界。第二套另两场景最快，抵消约66.15%的monster下跌；总分极差/均值12.97%掩盖了各场景较大波动。

monster慢窗口按launcher启动至结束对齐温度48–51°C，边界±1秒最高不变，没有80/85°C保护触发。仅套级EMI，缺少逐场景频率、功耗、进程CPU时间/占用和调度记录，底层原因未定；用户随后补充“因为第二套可能我在使用电脑 导致效率变低”；这是可能存在操作干扰的线索，具体软件和重合时段未确认，不能单凭回忆认定因果。n=3不足以可靠给出误差范围，5–10个渲染样本也不是独立整套重复。

本次数据可用于采集链路证据与粗略历史成绩，尚不足支撑几个百分点档位收益判断或自动最优选择；保留三套及原均值35.5122，不删除第二套、不新增统计拒绝线。前轮CPU基准采集验收通过保持，CPU控制/全产品仍Unavailable。本轮只离线读文件，未新跑宿主/UAC/Blender/WPR/网络，也未改产品、校准器或保护阈值。

工程为WinUI 3/C#性能测算模块：src/产品、tests/测试、.tools/工具证据、docs/设计。本轮scoring-repeatability-2026-11-29保存scene-details.json、analysis.md/json、独立统计/计时说明和核验快照。下一件事是优先准备运行期间不操作电脑的最小monster对照，先控制操作干扰；若仍明显波动，再进一步排查CPU时间/占用、实际频率和封装功耗。本次仅补充背景，不执行新实机。以下保留历史状态。
## 最新状态：办公125ms正式七轮采集通过（2026-11-29）

本次一次UAC的4预热+3计分已完成，实际采集1692.1496287秒（约28分12秒）；三层退出0，无timeout/kill/cancel。21项场景、18份流及Summary复算匹配，两项独立复核均通过，数据矛盾/阻塞0。正式总分36.0968/32.9174/37.5223，均值35.5122样本/分，极差4.6049（均值12.97%）；monster第2套偏低，重复性仍需评估。

33923条温度最高68°C，33916个完整检查间隔最大90.6009ms，最大样本年龄11.2785ms；>100和>125均0，因此不能证明调大到125ms导致成功。七套EMI窗口加权功耗12.9521W，15W沿用用户报告，非限值读回。DTS关闭成功、EMI无关闭错误，两步准备及七套Job末态0。各套最后判定至结束276.8631–1094.289ms没有后续温控记录，不宣称连续全程保护。

25固定输入和155项记录资源身份在文档更新前匹配，14040缓存及73旧证据无变化、新缓存0；b52/q为6950/7092文件，既有launcher日志219636字节并留副本。336条兼容警告保留，无资源库/图像加载失败。原始结果位于results/blender-cpu-reference-5b722f82c85a4e8ebd7f81f488ca0e25；准备清单和旧100ms失败结论不回写。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计；formal-seven-office125-2026-11-29保存新包、output/、自动分析、运行绑定、两项复核和收尾快照。仅CPU基准采集链路通过，CPU控制/自动扫描/整体产品仍未验收，产品CPU状态仍Unavailable。许可已消费，不自动重试，无WPR、提交推送或根Plan/Goal重启。

下一件事：先评估后三套计分的重复性，尤其monster第2套差异，决定该办公15W基准如何用于后续测算；不自动新增现场运行。以下保留历史状态。
## 最新状态：办公125ms正式七轮已请求一次UAC（2026-11-29）

本次唯一requester已启动，会话3424；PermissionConsumed=true，uac-requested.marker存在，继续跟踪同一次执行，不自动重试。入口80/80、分析48/48及两项独立审查通过，两实际VerifyOnly各25固定/14040缓存匹配；最终准备核验通过。提升启动和渲染进度以本包marker/output为准，尚无最终成绩。

工程为WinUI 3/C#性能测算模块：src/产品、tests/测试、.tools/工具证据、docs/设计。新包formal-seven-office125-2026-11-29保存运行入口、审查、启动前快照及后续output/；原结果写results/新GUID。办公完整间隔125ms、样本100ms、目标50ms、80/85°C、AboveNormal保持，15W沿用用户报告，无WPR。下一步跟踪至退出并验收本次结果；以下保留历史记录。
## 最新状态：办公125ms正式七轮已获准，接线核验中（2026-11-29）

用户本次“允许”授权接入已通过487项测试的新DLL、同步办公125ms分析判据并执行一次4预热+3计分及一次UAC。新包formal-seven-office125-2026-11-29已建立独立身份与许可，尚未消费或启动；沿用用户报告办公15W，样本年龄100ms、目标50ms、80/85°C及AboveNormal保持，无新增WPR。旧formal-seven包与100ms失败证据保留。

工程为WinUI 3/C#性能测算模块，src/产品、tests/测试、.tools/工具证据、docs/设计；新包保存运行入口、清单、analysis-tests/和后续output/，新结果将位于results/新GUID目录。下一步完成入口及分析核验后执行本次一次运行，不自动重试、不提交推送或重启根Plan/Goal。以下为历史状态。
## 最新状态：办公完整检查间隔125ms已离线通过（2026-11-29）

用户明确要求办公模式超过100ms的停止上限改为125ms，本轮按该授权做离线最小改动。只调整完整检查间隔：办公<=125ms继续、>125ms停止，其他模式仍100ms；目标50ms、样本年龄100ms、80/85°C、AboveNormal和正式4+3保持。新产物及验证在.tools/blender/office-interval-125-2026-11-29；旧正式运行与分析结果保留100ms历史规则，许可已消费，不重跑。完整离线487/487，两Release构建0警告/错误；85源输入/6新产物匹配，65旧证据及旧DLL不变。独立规格/质量审查通过，无遗留问题，没有新实机运行，CPU仍Unavailable。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具和证据、docs/设计；校准器源码在.tools/main-measurement-2026-11-20/cpu-calibration。本轮不提交推送或启动根Plan/Goal。以下为历史状态。

## 最新状态：正式七轮在第三套预热触发104.2364ms保护（2026-11-29）

本次已授权运行结束并消费许可，没有自动重跑。采集约549.315秒，前两套预热的monster/junkshop/classroom均返回成绩；第三套monster中途因第1002次检查的完整间隔104.2364ms超过100ms停止，第四套预热及三套计分未开始，Summary为空，CPU仍Unavailable。10908条温度记录最高67°C、停止时51°C，样本年龄最大10.7735ms；停止条目没有WaitOne调用，104.0928ms空档位于前次判定至下一等待边界之间。本次无WPR，调度/GC原因未证。AboveNormal、50/100ms及80/85°C保持。

请求器/提升入口/校准器退出1，外层无超时或强制终止，两路流完整；两步准备及三套Job末态均0，DTS关闭成功、EMI无关闭错误。结果GUID、PID、时间、档位、严格CLI及154项记录资源身份与本次固定清单对应。15W沿用用户报告，非功耗限值读回。

14039项缓存资源及8份旧证据不变，25项固定输入在状态更新前匹配；q增加1个已披露的info.cpython-313.pyc，launcher日志为35557字节，b52/q为6950/7092文件。新增缓存和动态日志已留副本，准备记录不回写。7份准备文档摘要通过启动前快照对应，7份收尾前状态副本保留。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/formal-seven-2026-11-29保存output/、结果分析、执行绑定、运行后核对与快照；原始结果在results/blender-cpu-reference-38d5afa09c094e6ca17a7655191f6341。两项独立复核数据矛盾0，正式七轮未完成的运行阻断保留。下一问题是解释AboveNormal下两次检查之间的104.0928ms空档；本轮未改产品/校准器或阈值，无提交推送、根Plan/Goal重启或新现场运行。以下保留历史状态。

## 最新状态：正式七轮一次UAC已通过，执行中（2026-11-29）

沿用原会话已批准的正式4预热+3计分及一次UAC。唯一请求器已启动，PermissionConsumed=true、UAC及提升启动标记存在；已进入本次正式流程，尚无最终成绩，不自动重试。运行包审查与分析器独立复核通过；分析器38/38合成及2/2 CLI文件核验通过，修正旧功耗分析系数36000→0.036，校准器未改。25固定/14039缓存的提升入口VerifyOnly及最终准备核验通过。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮formal-seven-2026-11-29保留审查、接续/启动前快照和后续output/；单次请求会话23125。仍为办公/用户报告15W，AboveNormal、50/100ms、80/85°C保持，无WPR、提交推送或根Plan/Goal重启；CPU整体可用性仍未验收。以下为历史快照。

## 最新状态：正式七轮CPU测算已获准，准备中（2026-11-29）

运行包整包审查已通过，规格/质量均无遗留问题；本会话实际提升入口VerifyOnly核对25固定/14039缓存匹配、Executed=false。分析器仍在收尾，正式七轮未启动。

本会话已接续旧会话6并继续既有许可。当前25项固定输入再次匹配，许可true/false，无UAC/提升标记或output；正在补齐中断的整包审查和分析器离线验证。接续前副本及进度保存在本包resume-before-status和progress.md，不重启根Plan/Goal。

用户已批准一次正式4轮预热+3轮计分及一次UAC。复用scene-short-path中已验证的新校准器正式CLI，不新增C# helper；沿用最近用户报告办公15W。AboveNormal、50/100ms、80/85°C保持。正在适配并审查单次执行包，尚未消费许可或启动实机；预计约25分钟，校准器外层45分钟，无新增WPR。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮新增.tools/blender/formal-seven-2026-11-29保存执行脚本、固定输入、审查和后续output/。CPU整体可用性仍未验收，无提交推送或根Plan/Goal重启。以下保留历史快照。
## 最新状态：classroom短路径资源加载已验证（2026-11-29）

用户批准后，一次普通权限无渲染检查已完成并消费许可。11个链接库全部加载（含此前失败的officeSupplies.blend），50张FILE图像全部实际解码通过；1张GENERATED及2张VIEWER按清单跳过。本次没有库或图像加载错误。执行段约2.35秒、退出0、两路日志完整，无超时或强杀。21行重复库ID/自动改名及旧Info兼容性警告保留，未保存场景文件。

运行后14051固定输入及96旧证据匹配；b52仍6950文件、q为7090文件（含README），没有新增缓存文件。14份现场相关证据摘要与9份更新前状态副本已保存，原准备记录和披露保留，不回写旧摘要。此次未渲染、未启动launcher/UAC/WPR或显式测温功耗。

classroom本次资源加载阻断已消除；直接加载检查不能替代正式渲染或证明精确路径上限/唯一根因。新校准器短路径接线已完成482/482离线回归，真实完整采集尚未用新DLL验收。下一项准备正式4轮预热+3轮计分，检验七套完整结果、场景日志与正式Summary；CPU仍Unavailable，AboveNormal、50/100ms、80/85°C保持。本次许可不扩展到新运行。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/scene-short-path-2026-11-29保存新校准器、检查包、output/真实结果和收尾报告；q为短缓存，旧r和旧执行包保留。无提交推送或根Plan/Goal重启。以下保留历史状态，旧未授权/未执行文字不代表当前状态。

[本次结果](.tools/blender/scene-short-path-2026-11-29/analysis.md) · [资源加载记录](.tools/blender/scene-short-path-2026-11-29/output/probe-result.json) · [独立复核](.tools/blender/scene-short-path-2026-11-29/execution-review.md) · [执行核验](.tools/blender/scene-short-path-2026-11-29/execution-verification.json)。

## 最新状态：场景短路径接线和检查包离线完成（2026-11-29）

已将校准器LOCALAPPDATA切到新q，三个场景校验值目录保持、入口子目录整体缩为s；素材字节和内部相对关系不变。新缓存7089项逐项匹配，场景最长280→259字符，报错库268→247，场景入口215，Python源最长244。旧r/b52和已执行记录保留，launcher/Blender本体未改。

定向行为RED后完整Core.Tests482/482，两个Release构建0警告/错误；85项构建输入、6份发布产物一致。新DLL纯文件调用核对三个入口及152项资源匹配。classroom无渲染检查包已准备，Python22/22、门禁25/25；代码与核心检查包独立审查均无遗留问题。14051运行输入固定，实际VerifyOnly通过且Executed=false。

授权仍false/false，没有attempt.marker或真实output。下一步只需按完整清单批准一次普通权限classroom加载与像素解码检查，无需重新确认档位；不渲染、不启动launcher/WPR/UAC、不显式测温功耗。真实库/23张图像是否恢复尚未验证，路径是已处理的优先线索，不能提前认定唯一根因。资源完整后再安排正式4+3；CPU仍Unavailable，AboveNormal、50/100ms和80/85°C保持。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮.tools/blender/scene-short-path-2026-11-29保存源码副本、构建/测试、calibration-bin、检查脚本和披露；q为新资源缓存。无新现场/网络动作，无提交推送或根Plan/Goal重启。以下保留历史状态。

[实施结果](.tools/blender/scene-short-path-2026-11-29/implementation-report.md) · [完整运行清单](.tools/blender/scene-short-path-2026-11-29/run-disclosure.md) · [代码审查](.tools/blender/scene-short-path-2026-11-29/code-review.md) · [检查包审查](.tools/blender/scene-short-path-2026-11-29/probe-review.md) · [最终准备核验](.tools/blender/scene-short-path-2026-11-29/preparation-verification.json)。

## 最新状态：AboveNormal本次未超限，下一项场景素材加载（2026-11-29）

本次用户批准的办公15W复测已结束并消费许可，monster/junkshop/classroom均返回采样统计，但classroom仍有素材加载错误，不能认定标准场景完整；4142次测温最高61°C，平均封装功耗14.8894W。采集约209.31秒，4141个完整保护间隔最大86.8901ms，未超过100ms，无未完成尾项。上一轮Normal为108.112ms并提前停止。733条原始/合并窗口事件对应，关键当前调度优先级9；Ready排队36.0694ms，对照上轮59.3297ms，单次差异不独自证明因果。本次单套结果支持保留提高一级的监测线程修改，不代表Windows调度永不超时或历史因果已全部证明。

8条现场命令全退出0，请求器/提升入口/helper均成功，无超时/kill/cancel；Job末态0、DTS关闭成功、EMI无关闭错误，WPR stop成功且准确实例最终空闲。14039项缓存资源及567旧证据无变化，36固定输入在文档更新前匹配；既有launcher日志更新为240588字节，文件数仍6950/7091。82份运行及分析记录摘要与9份收尾前文档副本已保存。

下一项先解决classroom素材库和23张图像加载失败：officeSupplies.blend实际存在且摘要匹配，路径268字符，长路径是优先线索但尚未证实唯一根因。场景完整后再做正式四轮预热加三轮计分；本次诊断Summary已清空，CPU仍Unavailable。50/100ms、80/85°C保持，15W为用户报告设置。单次许可不自动扩展为七轮，不重跑旧包。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本次.tools/blender/safety-priority-2026-11-29保存output/现场记录、analysis/窗口分析及收尾报告；没有进一步修改实现、提交推送或重启根Plan/Goal。以下保留历史快照，旧“待批准/未运行”文字不代表当前状态。

[本次分析](.tools/blender/safety-priority-2026-11-29/analysis.md) · [温度与场景复核](.tools/blender/safety-priority-2026-11-29/thermal-review.md) · [调度复核](.tools/blender/safety-priority-2026-11-29/scheduler-review.md) · [执行核验](.tools/blender/safety-priority-2026-11-29/execution-verification.json)。

## 最新状态：AboveNormal单次办公15W复测已获准（2026-11-29）

用户本次批准“允许-还是办公15w”，按完整清单执行一次及结束后离线分析，办公/15W为用户报告设置。本次仅采用新DLL的监测线程AboveNormal，原50/100ms、80/85°C和正式4+3保持。批准前副本已保存，唯一请求器即将消费许可并申请一次UAC；实际效果待本次结果，CPU仍Unavailable。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮包.tools/blender/safety-priority-2026-11-29含冻结新产物、单次入口及后续output/analysis，旧包不重跑，不提交推送或重启根Plan/Goal。以下保留历史状态。

## 最新状态：温控线程提高一级已实现，离线通过、待实机验证（2026-11-29）

校准器独立suite监测线程从Normal改为AboveNormal，实现和原实际线程测试断言各一行；启动、检查与该线程清理使用同一线程，进程及Blender优先级不改。50/100ms、80/85°C、办公15W和正式4+3保持。此举针对上一轮Ready后59.3297ms延迟，尚不能保证消除超限，CPU仍Unavailable。

旧实现下定向断言0/1失败，新实现Core.Tests476/476通过；Core.Tests/CpuCalibration Release均0警告/错误。新helper23、门禁89、WPR86、窗口45和入口2共245项通过；helper Release0警告/错误。独立审查规格/质量/整包接线通过，无遗留问题。新DLL在本包calibration-bin及helper-bin，旧包产物不替换。

36项运行输入固定，两实际VerifyOnly各36固定/14039缓存匹配、Executed=false；14份产物、567项保护文件及6份改前副本纳入准备核验。授权false/false、批准档位空，无output、结果或UAC标记；本轮没有新实机/网络。下一步按具体清单批准一次办公15W负载验证与结束后分析，旧许可不复用。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/safety-priority-2026-11-29/保存before-change、build、calibration-bin/helper-bin和新单次File包。没有提交推送、根Plan/Goal重启或继续扩大竞争线程调查。

[修改与验证](.tools/blender/safety-priority-2026-11-29/closeout.md) · [两行差异](.tools/blender/safety-priority-2026-11-29/task-1.diff) · [审查](.tools/blender/safety-priority-2026-11-29/review.md) · [运行清单](.tools/blender/safety-priority-2026-11-29/run-disclosure.md) · [准备核验](.tools/blender/safety-priority-2026-11-29/preparation-verification.json)。以下保留历史状态。

## 最新状态：File记录覆盖已验证，超限定位到59.3297ms就绪等待（2026-11-29）

用户批准的一次办公15W File诊断已执行结束，许可已消费、无自动重试。第2355次完整温控检查间隔108.112ms触发100ms保护；2355条温度原值复算一致，最高62°C、末48°C。monster完成、junkshop未完成、classroom无启动证据；正式4+3及有效整套成绩未验收，CPU仍Unavailable。

本次延长阶段已定位：WaitOne请求48ms、实际107.9656ms，约48.6271ms后已Ready，随后59.3297ms才再次获得CPU，切入至返回0.0088ms。目标线程关键优先级8，不能据边界线程或DPC标志判断整段竞争者；更深调度原因、完整生命周期和历史超限根因仍待补证。

File/QPC/实际新短ETL路径现场确认，WPR stop成功、准确instance最终空闲；受控进程末态0、DTS关闭成功、EMI无关闭错误，无外层timeout/kill/cancel。系统记录覆盖目标窗口，4份ETL的8次离线扫描/导出摘要一致；913条非header原始/合并窗口事件逐字段及重复次数相等，未截断。三份独立报告均可引用，仍保留运行未完成与因果证据局限。

14039资源和516旧保护文件变化0，36项运行时固定输入匹配；b52/r仍6950/7091文件，仅既有launcher日志237922→107307字节。保存45项原始证据、21份批准前快照和9份收尾前文档，旧授权/清单/准备核验不回写。下一步建议利用已有ETL离线补齐竞争线程与生命周期；本轮未新建提取器或重新采集。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/render-wait-filemode-2026-11-29/含output/现场证据、analysis/离线范围和窗口结果、三份独立报告；原始ETL在.tools/wpr-short-04。未改产品/校准器、温控阈值、优先级、档位或功耗，无提交推送或根Plan/Goal重启。

[本次分析](.tools/blender/render-wait-filemode-2026-11-29/analysis.md) · [调度复核](.tools/blender/render-wait-filemode-2026-11-29/scheduler-evidence-review.md) · [执行核验](.tools/blender/render-wait-filemode-2026-11-29/execution-verification.json) · [下一问题](.tools/blender/render-wait-filemode-2026-11-29/next-investigation.md)。以下保留历史状态。

## 最新状态：办公15W的File模式单次诊断已获准，启动前核验中（2026-11-29）

用户“允许还是办公 15w”已批准本包一次运行及清单内结束后分析，档位记录办公，15W为用户报告设置。批准前三份授权相关文件和18份文档已经保存；仅更新许可、配置档位及对应固定摘要。接下来唯一请求器消费许可并最多申请一次UAC，无自动重试。真实File记录与等待根因尚未验收，CPU仍Unavailable。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮包.tools/blender/render-wait-filemode-2026-11-29复用冻结校准器、单套三场景及原50/100ms、80/85°C保护，不改档位或功耗。以下保留批准前历史状态；本次许可状态以approval-record.json及消费记录为准。

## 最新状态：File模式单次调度包离线准备完成，待批准（2026-11-29）

新包显式File模式，启动前2GiB空间、精确两个QPC会话的顺序File标志与新短目录实际ETL路径门禁已实现。复用同一冻结校准器/单套helper，50/100ms、80/85°C、300秒取消及正式4+3保持。File记录范围与历史等待根因尚未现场验证，CPU仍Unavailable。

245项替身通过：helper23、门禁89、WPR86、窗口45、实际入口纯文件2；Release0警告/错误。分析初审发现compact结果RunId残留，已修正一行、保留真实RED/GREEN并由原审查者关闭，两项审查未关闭问题均0。36项执行输入已固定，两入口实际VerifyOnly各36固定/14039缓存匹配、Executed=false。516旧保护文件/3备份及文档摘要由本包最终核验记录。

RunId d55e5373-de04-4925-9c24-a69850db8b89，instance Fwait_3aa1105d056c43dfb68f1a73377c682c；授权false/false、档位空，无实际output/results/短ETL目录或消费标记。下一步按[完整清单](.tools/blender/render-wait-filemode-2026-11-29/run-disclosure.md)另批本次一次运行与结束后离线分析并确认当时办公15W，旧许可不复用。没有新UAC/WPR/Blender/硬件/网络、提交推送或根Plan/Goal重启。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本轮.tools/blender/render-wait-filemode-2026-11-29/含helper/、冻结helper-bin/calibration-bin、单次脚本、analysis-tools/及替身证据；未来短目录.tools/wpr-short-04。[收尾](.tools/blender/render-wait-filemode-2026-11-29/closeout.md) · [准备核验](.tools/blender/render-wait-filemode-2026-11-29/preparation-verification.json) · [整包审查](.tools/blender/render-wait-filemode-2026-11-29/package-review.md)。以下保留历史状态。

## 最新状态：系统调度记录保留缺口已查明，File配置待现场验证（2026-11-28）

离线扫描5份既有ETL确认：系统CSwitch/Ready/DPC/ISR观察跨度仅末尾约41.26秒，最早记录比选中窗口结束晚88.60秒，CLR仍保留窗口。实际Memory模式与循环缓冲资料支持保留不足；缺口已在原始系统文件中，不能靠重新筛选恢复。未知PID/TID不能解释成线程没运行，min/max不证明连续完整。

新增FileOnly汇总器25/25合成测试、Release0警告/错误；5份扫描和45项统计对照通过，11项产物冻结。代码独立审查通过，结果复核及完整性以本轮报告为准。File候选profile通过9项XSD/结构校验，尚非可执行单次包，无新现场许可或运行。历史>100ms根因、正式4+3和CPU Unavailable仍保持，温控/档位/功耗不改。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计；本轮.tools/blender/scheduler-retention-audit-2026-11-28/保存scanner/、build/、scanner-bin/、coverage/、candidate/与状态副本。无新WPR/Blender/硬件/网络、提交推送或根Plan/Goal重启。[本轮分析](.tools/blender/scheduler-retention-audit-2026-11-28/analysis.md) · [收尾](.tools/blender/scheduler-retention-audit-2026-11-28/closeout.md) · [下一问题](.tools/blender/scheduler-retention-audit-2026-11-28/next-step.md)。以下保留历史状态。

## 最新状态：办公15W三场景单套已完成，等待超限未复现（2026-11-28）

本次获批运行已经结束并消费许可，未重试。实际采集193.7518秒，monster/junkshop/classroom三个诊断场景全部完成；3784条温度记录最高64°C，最大完整保护间隔90.2087ms，未触发100ms或85°C。选中等待请求50ms、实际90.1127ms；区间平均封装功耗14.20248W，15W仍只是用户确认设置。正式4+3尚未验收，Summary为空，CPU仍Unavailable，历史超限根因未解决。

8条现场命令退出0，helper/提升/请求器成功，受控进程末态0、DTS关闭成功、EMI无关闭错误，准确WPR instance最终空闲；无超时/kill/cancel。保留4份原始ETL和44302336字节合并文件，5份590.2087ms窗口导出全部完成且未截断。窗口有25条CLR非header事件，系统文件没有该窗口匹配调度事件，因此暂不能计算就绪排队或定位延长原因；Memory覆盖仅为可能解释。主线程已完成逐样本和CLR窗口复算；11对完整等待匹配，另有1条FinalizersStart不能证明GC暂停。本轮结果独立复核未交付，不冒称独立通过。

14039缓存资源和306旧保护文件变化0，b52/r文件数未增，仅既有launcher日志31349→237922字节；36项批准后固定输入在状态更新前匹配。44项原始证据、3份批准前文件、19份准备文档和7份收尾前状态副本均已保存。工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具证据、docs/设计。本次证据在.tools/blender/render-wait-scheduler-2026-11-28/output与analysis、.tools/wpr-short-03和本次results目录。没有修改产品/校准器、阈值、档位或功耗，没有新许可重试或根Plan/Goal重启。
[本次结果](.tools/blender/render-wait-scheduler-2026-11-28/analysis.md) · [文件复核](.tools/blender/render-wait-scheduler-2026-11-28/file-review.md) · [下一问题](.tools/blender/render-wait-scheduler-2026-11-28/next-investigation.md)。以下保留历史状态。

## 最新状态：办公15W等待调度诊断已获本次许可，启动前核验中（2026-11-28）

用户“允许，还是办公 15w”已批准本包一次实机诊断及清单内有界ETL分析，档位记录办公、15W为用户报告设置。批准前三份授权相关文件与19份状态文档已备份；仅更新本次授权、配置档位及对应固定摘要。接下来唯一请求器先消费许可、最多申请一次UAC，无自动重试。真实运行结果尚未产生，CPU仍Unavailable，根因未定位。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/诊断与证据、docs/设计。本轮包为.tools/blender/render-wait-scheduler-2026-11-28/，使用冻结校准器、独立WPR实例及新短临时目录03，50/100ms、80/85°C和正式4+3保持。以下保留批准前历史状态，旧未授权文字以本次approval-record.json和消费记录为准。

## 最新状态：等待超限的WPR调度诊断包离线准备完成，待单次批准（2026-11-28）

已准备新的办公/用户报告15W单套渲染与WPR联合诊断：复用同一冻结校准器，helper仅重绑身份；使用独立instance和新的.tools/wpr-short-03短临时目录，先核对两session的QPC，再启动单套，失败也有限保存/清理。目标是解释上一轮42ms请求等待实际100.9915ms返回；尚无本次现场结果，调度根因仍未知，CPU仍Unavailable。原50/100ms、80/85°C、正式4+3、线程优先级和功耗保持。

helper23/23、门禁80/80、WPR流程54/54、分析45/45替身通过，共202项；Release 0警告/0错误。分析初审发现无WaitOne和未完成尾记录误拒，两项已修复并由原审查者关闭，原失败/初审保留；helper/脚本与分析分别独立审查。合法无等待明确标记，尾项未知不解释为整次未超限。

36项运行输入已固定，两个实际-VerifyOnly各核对36固定/14039缓存匹配、Executed=false；306项旧文件保护、3份状态备份、11项导出器历史摘要保持。当前新授权false/false、档位空，无真实output/results/ETL/UAC标记；最终完整性以本包preparation-verification.json为准。下一步按完整清单新批一次并确认当时办公15W，旧许可不复用。WPR可能影响调度、Memory可覆盖早期事件，QPC通过不能保证目标CLR载荷或因果结论。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮.tools/blender/render-wait-scheduler-2026-11-28/包含helper/、冻结helper-bin/calibration-bin、单次WPR脚本、analysis-tools文件选择器及离线证据；主动写均工程内，真实执行的Windows系统记录和launcher可能联网范围见清单。未改产品/原校准器、运行新实机/网络、提交推送或重启根Plan/Goal。以下保留历史状态。
[本轮说明](.tools/blender/render-wait-scheduler-2026-11-28/README.md) · [完整清单](.tools/blender/render-wait-scheduler-2026-11-28/run-disclosure.md) · [最终核验](.tools/blender/render-wait-scheduler-2026-11-28/preparation-verification.json) · [独立复审](.tools/blender/render-wait-scheduler-2026-11-28/helper-analysis-review-followup.md)。

## 最新状态：办公诊断101.0956ms间隔超限已确认，三场景未完成（2026-11-28）

用户批准并确认办公15W后，本包单次运行已经结束，许可已消费、无自动重试。采集27.9095秒，459条温度原始值复算匹配，首54/最低49/最高59/末53°C；仅第459次保护间隔101.0956ms超100ms。请求等待42ms、调用实耗100.9915ms，读温0.0374ms；没有触发85°C或300秒取消。本轮无ETL，等待延长的调度/GC根因仍未证，保护阈值保持。

monster内部预热已完成1样本，实际CPU渲染得到阳性证据；正式阶段止于网格更新，junkshop/classroom未见加载，无完整场景成绩。封装区间平均功耗13.916962W，不是15W限值读回。受控进程末态0、DTS关闭成功、EMI无关闭错误；三层退出1，外层无超时或兜底kill。两位独立复核者已交付，渲染报告保留1项Important运行验收阻塞；CPU仍Unavailable。

运行后14039缓存资源、215保护文件变化0；27固定输入、24现场证据和39准备摘要映射通过，10份收尾前文档已备份。仅既有launcher日志1683→31349字节，资源/pyc未新增。15W仍是用户报告设置，助手未切档或改功耗/阈值，CPU仍Unavailable。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮结果在render-office-suite-check-2026-11-28/output/及新的blender-office-suite结果目录；[本次分析](.tools/blender/render-office-suite-check-2026-11-28/analysis.md) · [时序复核](.tools/blender/render-office-suite-check-2026-11-28/timing-review.md) · [渲染复核](.tools/blender/render-office-suite-check-2026-11-28/render-review.md) · [执行证据核验](.tools/blender/render-office-suite-check-2026-11-28/execution-verification.json)。下一项是[离线准备等待/调度证据方案](.tools/blender/render-office-suite-check-2026-11-28/next-investigation.md)，不是重跑旧许可。无新WPR/ETL、产品修改、提交推送或根Plan/Goal重启。以下保留执行前状态。

## 最新状态：办公15W单套诊断已获准，启动前核验中（2026-11-28）

用户“允许，确认是办公级 15w”已批准本包一次实际运行，档位规范记录为办公，15W仅为用户确认的设置。批准前authorization/config/prepared三份快照及10份状态文档已保存；当前进行启动前文件核验，随后只通过唯一请求器申请一次UAC，不自动重试。许可消费和实际结果以本包记录为准，尚无渲染完成结论。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本次单套monster/junkshop/classroom继续原50/100ms及80/85°C条件、300秒请求取消；正式4+3保持，CPU仍Unavailable，不切档/改功耗/阈值，不重启根Plan/Goal或提交推送。[批准记录](.tools/blender/render-office-suite-check-2026-11-28/approval-record.json) · [本包](.tools/blender/render-office-suite-check-2026-11-28/README.md) · [已批准清单](.tools/blender/render-office-suite-check-2026-11-28/run-disclosure.md)。以下保留批准前状态。

## 最新状态：办公15W单套渲染诊断实现及离线审查完成，待批准（2026-11-28）

已实现固定一套monster/junkshop/classroom的诊断入口与独立运行包；复用既有温控、能耗记录、Job及清理，正式4预热+3计分保持。主离线回归476/476、helper21/21、脚本70/70，Release构建0警告/0错误。代码/helper与整包两项独立审查未关闭问题均0/0/0；办公字段不一致已修复，420秒超时披露已更正并复核关闭。15W是用户确认的办公模式设置，不是限值读回，助手不改功耗或档位；未获此包实机许可，CPU仍Unavailable。

14039项现有缓存及136项历史保护记录核对一致；修改前源码和四份状态文档已备份，新保护清单215项。27项运行输入已固定，两个实际-VerifyOnly入口匹配且Executed=false；helper纯反射核验新入口通过。授权false/false、档位空，无现场output/results/UAC标记。准备期间无真实Blender、launcher、UAC、硬件或网络，不重启根Plan/Goal，不提交推送。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮新目录[render-office-suite-check-2026-11-28](.tools/blender/render-office-suite-check-2026-11-28/README.md)保存helper/、calibration-bin/、helper-bin/、运行脚本和证据；[交付记录](.tools/blender/render-office-suite-check-2026-11-28/closeout.md)、[最终核验](.tools/blender/render-office-suite-check-2026-11-28/preparation-verification.json)、[完整待批准清单](.tools/blender/render-office-suite-check-2026-11-28/run-disclosure.md)。下一项为一次办公档位三场景真实诊断，完整七套和现场温控仍未验收。以下保留历史状态。


## 最新状态：模式功耗差异已确认，下一项为渲染链路验证（2026-11-28）

用户批准“允许，还是办公”后，新包单次运行已结束，许可已消费。修复版得到198条温度、229条等待，原始结果424183字节；上轮办公为136180条等待、48016743字节。本次大量重复等待现象未复现：同一到期点最多2次，旧轮最多2866次；31条正亚毫秒请求均返回。独立复核Critical/Important/Minor均0，原始结果摘要不变。

首54°C、最低51°C、最高61°C、末51°C，198条原始温度复算一致；最大保护间隔52.2419ms，预算10001.1207ms，尾部9.9793ms，没有80/85°C或100ms条件触发。199次AC检查通过，DTS关闭成功；helper/提升/请求器均退出0，无超时或强杀，错误流为空。helper执行段约10.2秒；外层约269.4秒包含UAC等待，不是连续测温时长。

运行后16项固定输入、136项旧证据匹配，原始结果未改。批准前3份快照仅config档位对应固定摘要变化；状态更新前8份文档已备份并核对准备摘要。原始结果/授权/披露/脚本/DLL及准备记录保持，不复用许可。

用户随后确认：游戏模式按满功耗运行、未设置功耗限制，办公模式限制15W。此前优先追查游戏/办公温差的建议遗漏了该设置，现改为优先准备办公15W条件下的受温控保护Blender实际渲染/成绩链路验证，不再为确认已知模式差异重复基线。15W是用户确认的设置，本次测温没有功耗读回。等待修复的实测结论保持，CPU仍Unavailable；完整渲染/七轮成绩及历史>100ms检查延迟仍未完成。此次补充只修改文档，无新运行、功耗/档位/阈值修改或提交推送，根Plan/Goal未启动。

[用户补充及更正](.tools/blender/temperature-baseline-wait-check-2026-11-28/power-mode-clarification.md)。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本次输出在.tools/blender/temperature-baseline-wait-check-2026-11-28/output/，派生分析、许可快照、after-run-before-status/及执行核验在同包。以下保留准备及历史状态。

[本次分析](.tools/blender/temperature-baseline-wait-check-2026-11-28/analysis.md) · [逐样本复算](.tools/blender/temperature-baseline-wait-check-2026-11-28/execution-analysis.json) · [独立等待复核](.tools/blender/temperature-baseline-wait-check-2026-11-28/wait-review.md) · [执行核验](.tools/blender/temperature-baseline-wait-check-2026-11-28/execution-verification.json) · [下一问题](.tools/blender/temperature-baseline-wait-check-2026-11-28/next-step.md)。

## 最新状态：等待修复版10秒观察包离线准备完成，待批准（2026-11-28）

新包采用独立RunId fe80a170-7945-4ed8-934d-3f2538633660及新输出目录，已把等待取整修复重绑到新的helper和单次脚本。Program、采样循环及温控逻辑与修复版保持，50ms/10秒/200上限、80/85°C及100ms条件不变；旧执行包与修复证据不覆盖。

helper 71/71、脚本54/54替身测试通过，Release 0警告/0错误；helper与整包独立审查未关闭Critical/Important/Minor均0。16项运行输入已固定，两个脚本-VerifyOnly均匹配且Executed=false，helper文件核验NativeExecuted=false。136项旧证据、11项构建输入、4项产物和3份状态备份已独立核对，最终摘要/语法/链接记录见本轮preparation-verification.json。

当前新授权仍false/false，批准档位为空，无现场output/UAC标记。办公仅为建议对照档位；旧单次许可已消费，下一项须按完整清单取得本次一次许可并确认当时档位，再观察等待次数和实际间隔。此次未实机测温、读取AC/CPUID、UAC、Blender、WPR或联网；CPU仍Unavailable，真实渲染及历史温控根因未验收。根Plan/Goal未启动，无提交推送。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。新目录.tools/blender/temperature-baseline-wait-check-2026-11-28/的helper/保存重绑源码，build/与script-tests/保存离线证据，helper-bin/保存冻结产物，单次入口与完整披露在本包。以下保留历史状态。

[本轮收尾](.tools/blender/temperature-baseline-wait-check-2026-11-28/closeout.md) · [完整运行清单](.tools/blender/temperature-baseline-wait-check-2026-11-28/run-disclosure.md) · [准备核验](.tools/blender/temperature-baseline-wait-check-2026-11-28/preparation-verification.json) · [整包审查](.tools/blender/temperature-baseline-wait-check-2026-11-28/package-review.md) · [下一项](.tools/blender/temperature-baseline-wait-check-2026-11-28/next-step.md)。

## 最新状态：温度基线密集等待已离线修复（2026-11-28）

新副本在等待边界把正余量向上取整到整毫秒，再调用WaitOne(int)，避免正亚毫秒请求变为零超时。采样循环、50ms/10秒、80/85°C和100ms条件及关闭流程保持。完整71项替身测试通过，Release 0警告/0错误；同一整数毫秒模型等待记录19800→200、零超时19600→0，修复前8项失败与修复后记录均保留。这些是离线模型结果，不是实机复测。

独立代码审查Critical/Important/Minor均0。11项构建输入、4项发布产物与快照一致，旧包92项文件摘要未变，三份状态文档已备份；最终完整性见本轮verification.json。本地运行库身份已固定，但精确TimeSpan转换实现尚未直接证实，不能声称旧现场每次内部零超时已录制，更不能据此定位历史Blender温控根因。

新目录仅有离线验证产物，没有新的现场授权、配置或UAC入口；旧硬编码身份保留作来源，不能替换进已消费包运行。下一项先准备新身份/目录的同档位短观察包，另获一次实机许可后验证实际等待次数和间隔。本轮没有真实测温、UAC、Blender、WPR或网络，正式CPU测算仍Unavailable；根Plan/Goal未启动，无提交推送。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮新增.tools/blender/temperature-baseline-wait-fix-2026-11-28/，helper/为独立源码副本，build/为RED/GREEN记录，helper-bin/为离线产物，runtime-evidence/为本地库身份与证据边界。以下保留此前状态。

[修复记录](.tools/blender/temperature-baseline-wait-fix-2026-11-28/implementation-report.md) · [独立审查](.tools/blender/temperature-baseline-wait-fix-2026-11-28/code-review.md) · [最终核验](.tools/blender/temperature-baseline-wait-fix-2026-11-28/verification.json) · [下一项](.tools/blender/temperature-baseline-wait-fix-2026-11-28/next-step.md)。

## 最新状态：办公档位10秒温度观察完成，发现等待记录过密（2026-11-28）

用户批准并确认办公档位后，10秒无launcher/Blender基线已执行一次并停止，许可已消费，无重试。199条温度原始值复算匹配，首58°C、最低49°C、最高59°C、末49°C；最大保护检查间隔64.4567ms、预算10000.8061ms、尾部46.9014ms，无温度或100ms保护触发。DTS关闭成功，helper及提升程序退出0，无超时/强杀，错误流为空。

本轮产生136180条等待记录，原始JSON48016743字节。独立调查确认99.801733%请求余量不足1ms、同一到期点最多反复等待2866次；运行库精确取整机制尚未直接证实，不能把该新程序问题当作历史根因。存在程序自身开销的限制，不能称为低干扰或系统空闲证明。本次办公与历史三轮游戏模式不同，不能以49–59°C认定先前升温或历史>100ms根因已修复。真实渲染/完整成绩仍未验收，正式CPU测算仍Unavailable。

运行前保存3份批准前快照，仅更新config的办公档位及对应固定摘要；运行后16项固定输入、29项保护文件匹配，原始结果未改，状态更新前另保存7份文档副本。已执行helper/旧产物/披露/准备记录不覆盖，根Plan/Goal未启动，无提交推送。下一项先离线处理密集等待，不自动重跑或启动Blender。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本次结果在.tools/blender/temperature-baseline-2026-11-28/output/，同目录保留许可消费、执行分析和审查。以下为历史状态；旧“待批准”不代表许可尚可使用。

[本次分析](.tools/blender/temperature-baseline-2026-11-28/analysis.md) · [复算记录](.tools/blender/temperature-baseline-2026-11-28/execution-analysis.json) · [等待调查](.tools/blender/temperature-baseline-2026-11-28/wait-analysis.md) · [独立结果复核](.tools/blender/temperature-baseline-2026-11-28/execution-review.md) · [执行核验](.tools/blender/temperature-baseline-2026-11-28/execution-verification.json)。

## 最新状态：10秒温度基线包实现及离线审查完成，待批准（2026-11-28）

已准备不启动launcher/Blender的独立10秒DTS基线包，复用原读取器源码；50ms目标节拍、最多200条，首温>80°C、后续>=85°C及100ms年龄/检查间隔条件保持。预算末尾超限也记不完整。原校准器、DTS工具和产品代码未改，CPU正式测算仍Unavailable。

helper最终59/59、脚本54/54替身测试通过，Release 0警告/0错误；11项源码、4项产物摘要匹配。独立审查发现UAC取消后可直接复用提升入口的一项问题，已用一行拒绝检查修复，保存修复前失败及修复后通过证据，并经原审查者定向关闭；两项审查未关闭Critical/Important/Minor均0。关闭过程中取消的结果记录也已通过回归。

16项运行输入已固定，两个脚本入口-VerifyOnly均匹配、Executed=false。RunId为11bbbe85-20e3-4174-900e-957f0106c0e0；授权仍false/false，批准档位为空，无真实output或UAC标记。最终29项旧文件/3份状态备份、脚本语法和文档链接见准备核验。当前未运行硬件、UAC、Blender、WPR或网络；下一步须按完整清单取得本次一次许可并确认当时档位，不复用旧许可。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮目录.tools/blender/temperature-baseline-2026-11-28/含helper/源码、build/替身验证、helper-bin/冻结产物及单次脚本。真实温度基线、渲染及温控根因仍未验收；基线不是冷机/系统空闲证明。根Plan/Goal未启动，无提交推送。以下保留历史状态。

[本轮收尾](.tools/blender/temperature-baseline-2026-11-28/closeout.md) · [完整运行清单](.tools/blender/temperature-baseline-2026-11-28/run-disclosure.md) · [准备核验](.tools/blender/temperature-baseline-2026-11-28/preparation-verification.json) · [独立审查](.tools/blender/temperature-baseline-2026-11-28/helper-review.md) · [脚本定向复核](.tools/blender/temperature-baseline-2026-11-28/script-review-followup.md)。

## 最新状态：首轮升温离线对比完成，需补无负载基线（2026-11-28）

对比已有游戏模式三轮共139次温度记录：首次73/64/71°C，最高86/80/87°C；全部原始值还原一致，没有100ms保护间隔超限。按源码实际“本次判定−前次读取起点”口径，最大51.6744/51.0122/53.0964ms；上一轮53.0763ms是两次判定之差，旧记录保留，本轮补充区分。

旧86°C轮在Blender启动消息所属秒之前已记录到83°C；固定官方源码确认消息使用UTC整秒且早于cmd.Start。此为阶段线索，不能归因到具体进程，同秒不能排序。三轮首次温度均在准备命令结束后才取得，缺少准备前基线。EMI复算35.00/24.21/25.48W均匹配，但只是整段封装平均值，无法解释瞬时温升；没有发现可证的换算或阈值判断错误。

下一项是准备沿用DTS/50ms及原80/85°C、100ms条件的不启动launcher/Blender的10秒基线观察；现成500ms工具不能当作相同节拍对照。当前只完成离线证据对比，没有基线运行包或新硬件许可，根因与真实渲染仍未验收，CPU仍Unavailable。未改源码或阈值、未实机/联网/构建测试、未重跑旧包或重启Plan/Goal。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮新增.tools/blender/thermal-onset-audit-2026-11-28/，保存比较脚本、原始输入摘要、独立功耗复核和报告；旧运行证据/授权保持，三份更新前状态文档已保存并与上一轮收尾摘要核对。以下保留历史状态。

[本轮分析](.tools/blender/thermal-onset-audit-2026-11-28/analysis.md) · [三轮逐样本对比](.tools/blender/thermal-onset-audit-2026-11-28/comparison.json) · [功耗独立复核](.tools/blender/thermal-onset-audit-2026-11-28/power-review.md)。

## 最新状态：限时诊断在87°C停止，真实渲染仍未验收（2026-11-28）

用户批准并确认游戏模式后，一次限时诊断已执行并结束，许可已消费、无自动重跑。新校准器实际使用b52和r中的短脚本参数，日志到monster场景读取；没有采样进度或完成统计，完整预热0、计分0。首轮末次87°C触发85°C停测线，60秒取消未触发，不能把本次当成完整渲染或取消分支的现场验收。

53次温度均有效且与原始MSR还原一致；最大完整判定间隔53.0763ms，未超过100ms。最后判定至首轮收尾24.8698ms，不能视为单独kill耗时。日志记录受控进程末态0，DTS关闭成功、EMI未报告关闭错误；温度异常的终止路径来自既有实现，本次没有单独的终止调用记录。请求器/helper退出0、外层无超时或兜底kill，意味着诊断证据写入，不表示Blender自然完成。此次无WPR/ETL，升温原因及历史>100ms根因仍未定位。

运行后、状态文档更新前：14039缓存、44保护文件和25固定输入匹配；r仅新增1683字节launcher日志，b52/pyc未变。7份待更新状态文档先保存在本包before-status-update；旧授权、披露、准备核验和输入清单保持历史，不回写。下一问题是首轮过早温度停止，先离线查现有证据，再提出具体对照；50/100ms、80°C首次起温、85°C停止、4+3与CPU Unavailable均保持。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本次结果保存在.tools/blender/render-short-check-2026-11-28/output/和.tools/blender/results/blender-render-short-536a3927ac7145b7962ba5c21a8f1182/；未修改产品代码、提交推送或重启根Plan/Goal。以下保留准备时及更早历史状态。

[本次分析](.tools/blender/render-short-check-2026-11-28/analysis.md) · [温控与阶段证据](.tools/blender/render-short-check-2026-11-28/execution-evidence.json) · [文件复核](.tools/blender/render-short-check-2026-11-28/file-review.md) · [下一问题](.tools/blender/render-short-check-2026-11-28/next-step.md)。

## 最新状态：限时温控渲染诊断包准备完成，待批准（2026-11-28）

新包复用已冻结的短脚本校准器，通过独立helper调用原CollectAsync，整次采集60秒请求取消，外层90秒等待及有限退出/标准流收尾。原50/100ms、80°C首次起温、85°C停止和4+3保持；可能进入多个场景，不能称单场景或完整成绩。无WPR，本轮没有UAC、真实Blender、硬件或网络运行。

helper替身15/15、脚本替身56/56通过，helper Release构建0警告/0错误、准确反射接口核对通过。独立审查未关闭Critical/Important/Minor均0；25项固定输入、14039缓存、44保护文件与2份冻结DLL核对一致。当前授权false/false、档位空，无启动标记或结果目录；下一步按完整清单取得一次实机许可与当时档位，不能复用旧许可。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本轮新增 `.tools/blender/render-short-check-2026-11-28/` 保存helper、脚本、运行披露及准备证据。实际取消/清理/渲染仍未验证，CPU正式测算仍Unavailable，历史温控根因未解。根Plan/Goal未重启，无提交推送。以下保留历史快照。

[完整待批准清单](.tools/blender/render-short-check-2026-11-28/run-disclosure.md) · [准备核验](.tools/blender/render-short-check-2026-11-28/preparation-verification.json) · [独立审查](.tools/blender/render-short-check-2026-11-28/preparation-review.md)。

## 最新状态：校准器短脚本缓存接线离线完成（2026-11-28）

校准器已统一使用新的 `.tools/blender/r/` 子进程缓存；两条官方准备命令成功后、硬件打开前将唯一有效脚本入口缩为 `s/main.py`，实际路径、缓存键及全部资源摘要写入manifest。CacheRoot/结果位置保持，旧runtime、lc1/lc2、b52及已执行包不覆盖。多个有效包、入口歧义、目标冲突或重解析点会在硬件前拒绝。

最终离线回归470/470，Core.Tests与CpuCalibration Release均0警告/0错误；3项有效失败回归在修复后通过。独立代码审查Critical/Important/Minor均0，构建身份12/12匹配。新缓存7089文件逐项匹配，入口236字符、10个Python源文件最长257；原b52的6950文件与425个pyc保持，28条保护记录对应27个不同文件均匹配。

新DLL在 `.tools/blender/short-script-integration-2026-11-28/build/green-final/bin/CpuCalibration/Release/net10.0/`。本轮没有真实launcher/Blender/WPR/硬件运行；新接线的实际渲染与温控行为仍待验证，没有新CPU成绩，历史延迟根因未解，正式CPU测算仍Unavailable。50/100ms、80°C首次起温、85°C停止及4+3不变；launcher仍可能在线查询/下载。下一问题是准备带原温控的单次真实渲染验证并另批运行，不重跑旧许可。

工程为WinUI 3/C#性能测算模块：`src/`产品、`tests/`离线测试、`.tools/`工具/缓存/证据、`docs/`设计。本轮新增 `.tools/blender/short-script-integration-2026-11-28/` 与 `.tools/blender/r/`；根Plan/Goal未重启，未提交推送。以下保留历史快照。

[本轮修复与验证](.tools/blender/short-script-integration-2026-11-28/README.md) · [独立代码审查](.tools/blender/short-script-integration-2026-11-28/code-review.md) · [下一问题](.tools/blender/short-script-integration-2026-11-28/next-step.md)。

## 最新状态：短脚本真实检查已达预期拒绝，待接入校准器（2026-11-28）

用户批准后，一次短脚本检查已结束并消费许可。新launcher启动b52读取monster，238字符的官方main.py实际执行，设备枚举后达到本轮CPU名称拒绝；上轮文件打不开未再出现。本次验证了独立包的脚本打开与CPU检查目标，保留一条HIP动态库初始化警告，不代表所有后端正常、完整渲染或正式成绩。

外层约15.6秒、执行段3.4秒，helper/请求器退出0、launcher因预期拒绝退出1；未超时、未请求终止/kill，Job归零。收尾文档更新前16项固定输入、6973项原缓存及21项旧证据保护文件摘要一致；b52新增一个14956字节的shlex.pyc，现6950文件，已保留。

校准器源码仍使用旧.tools/blender脚本缓存，本轮没有改产品或重建校准器。下一步先离线接入已验证的短脚本布局，再准备带温控的实际渲染；50/100ms、80°C首次起温、85°C停止和4+3不变，CPU仍Unavailable，历史温控根因未解。

工程为WinUI 3/C#性能测算模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计。本次结果在.tools/blender/launcher-script-short-check-2026-11-28/及.tools/lc2/output/。不重启根Plan/Goal，不自动重跑。以下保留历史快照。

[本次结果](.tools/blender/launcher-script-short-check-2026-11-28/analysis.md) · [执行复核](.tools/blender/launcher-script-short-check-2026-11-28/execution-review.md) · [下一问题](.tools/blender/launcher-script-short-check-2026-11-28/next-step.md)。

## 最新状态：官方脚本短路径新包准备完成，待批准（2026-11-28）

已在新的.tools/lc2将官方脚本包子目录缩为s：main.py从267降至238字符，10个Python源文件最长259；所有内容摘要保持一致。复用已验证launcher/helper/DLL，不重编译或改产品。16项固定输入、6973项缓存匹配，授权/路径16/16通过；b52清单包含原6525项及已产生的424项pyc。上一轮18份运行证据核对未变。

新包默认授权false/false，未启动launcher/Blender、WPR、UAC或硬件，独立准备审查完成，Critical/Important/Minor均0。未来仍会加载场景、枚举设备、读官方元数据，并可能新增/更新Python缓存；这不是严格单变量实验。只有实际运行后才能判断脚本打开阻断是否排除，CPU仍Unavailable，无新成绩、温控根因未解。

工程为WinUI 3/C#性能测算模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计。本轮新增.tools/blender/launcher-script-short-check-2026-11-28/和.tools/lc2/，不重启根Plan/Goal，不提交推送。以下保留历史状态。

[新运行清单](.tools/blender/launcher-script-short-check-2026-11-28/run-disclosure.md) · [准备报告](.tools/blender/launcher-script-short-check-2026-11-28/preparation-report.md)。

## 最新状态：新launcher已启动b52，官方脚本路径仍阻断（2026-11-28）

用户批准后单次检查已执行并结束，许可已消费。新launcher读取官方元数据成功，实际b52已读取monster；随后267字符路径的main.py报无法打开，未出现预期设备拒绝，检查未通过。脚本存在可读且摘要正确，路径过长为优先线索，尚未证实唯一根因。外层约15.3秒、执行段6.4秒，未超时/强杀，Job归零，无新CPU成绩。

16项固定输入、6549项原缓存条目及5项保护文件在运行后摘要一致；但b52新增424个pyc约9.9MB，已保留，不能称全目录未变。下一步拟在新的独立缓存中使用更短的官方脚本目录，使main.py降至238字符；这轮仅离线计算，未修改脚本或重跑。50/100ms、80°C首次起温、85°C停止和4+3不变，CPU正式测算仍Unavailable，历史温控根因未解。

工程为WinUI 3/C#性能测算模块：src/产品，tests/离线测试，.tools/诊断工具与证据，docs/设计。本次证据在.tools/blender/launcher-short-check-2026-11-28/及.tools/lc1/output/。无产品源码修改，不重启根Plan/Goal。以下保留准备时及更早历史快照；旧授权文件的未消费字段不代表可以再次执行。

[本次结果](.tools/blender/launcher-short-check-2026-11-28/analysis.md) · [执行复核](.tools/blender/launcher-short-check-2026-11-28/execution-review.md) · [下一问题](.tools/blender/launcher-short-check-2026-11-28/next-step.md)。

## 最新状态：新 launcher 最小真实接线检查准备完成，待批准（2026-11-28）

已选定一次普通权限的预期设备拒绝检查：新launcher显式启动.tools/b52，加载官方monster/CYCLES/脚本，指定诊断设备名，使固定官方CPU分支在渲染前退出。新包在.tools/blender/launcher-short-check-2026-11-28/，独立短缓存.tools/lc1避免launcher截断旧共享日志。授权/路径16/16、helper替身13/13、官方脚本替身3/3通过，helper Release构建0警告/0错误；16项固定输入和6549项缓存核验匹配。独立审查无Critical/Important，一处cwd文案已修正。[完整清单](.tools/blender/launcher-short-check-2026-11-28/run-disclosure.md) · [准备报告](.tools/blender/launcher-short-check-2026-11-28/preparation-report.md)。此检查仍会枚举CPU/GPU，场景autoexec回调未审计；实际运行需按新清单另批一次，当前未授权、未执行。

工程为WinUI 3/C#性能测算模块：src/产品，tests/离线测试，.tools/诊断与工具，docs/设计。本轮仅新增诊断包和缓存副本，未改产品、原launcher或校准器；不重启根Plan/Goal。CPU仍Unavailable，无有效新成绩，历史温控根因未解。以下为此前状态快照。

## 最新状态：Blender 短副本接线离线完成（2026-11-28）

已构建独立本地launcher 3.3.0+b52.1，新校准器每轮显式选择工程.tools/b52/blender.exe，运行时、命令和manifest身份一致；本地launcher/b52缺失、摘要变化或路径异常时拒绝，不回退深层Blender。官方场景、脚本、Job隔离与温控50/100ms、85°C和4+3保持。新launcher明确标注本地身份并禁止成绩上传，不冒充官方发布。

最终主离线回归465/465，Go8项顶层测试及15个子用例通过；Core.Tests/CpuCalibration隔离Release构建0警告/0错误。独立Go与C#审查均无未关闭Critical/Important/Minor。收尾发现并修正Go官方基线摘要转写错误，使用历史元数据建立正确失败回归后重新构建/测试；最终EXE、源码pin、DLL内嵌pin和身份清单均一致，原版launcher与b52 EXE未修改。

[实施报告](.tools/blender/short-copy-integration-2026-11-28/implementation-report.md) · [最终核验](.tools/blender/short-copy-integration-2026-11-28/final-verification.json) · [Go审查](.tools/blender/short-copy-integration-2026-11-28/go-code-review.md) · [C#审查](.tools/blender/short-copy-integration-2026-11-28/csharp-code-review.md) · [下一问题](.tools/blender/short-copy-integration-2026-11-28/next-step.md)。

新EXE在.tools/blender/local-launcher-b52/，新DLL在本轮build/green/bin/CpuCalibration/Release/net10.0/；旧已执行包的冻结DLL未替换，未来运行须明确采用新产物。本次未启动实际launcher/Blender、WPR、UAC或硬件；未证明完整渲染/七轮成绩或温控根因解决，CPU正式测算仍Unavailable。下一步准备新的最小实机接线验证，另行披露批准，不直接七轮。

工程为WinUI 3/C#性能测算模块：src/产品，tests/离线测试，.tools/工具和证据，docs/设计。本轮新增.tools/go便携构建工具、local-launcher-b52独立产物及short-copy-integration-2026-11-28源码/测试/审查证据；根Plan/Goal未重启，无提交或推送。以下保留实施中和更早历史状态。

## 最新状态：短副本接线构建已获准，实施中（2026-11-28）

用户已按[完整构建清单](.tools/blender/short-copy-integration-2026-11-28/build-disclosure.md)批准工程内便携Go、锁定依赖、独立launcher构建及C#接线/离线测试。Go1.27.4归档大小与官方摘要匹配，固定launcher源码关键文件和go.mod/go.sum核对一致。新参数、路径选择及禁止上传的失败回归已记录，完整实现/测试/审查仍在进行，不能当成已交付。

完整源码进一步确认launcher按自身EXE摘要匹配官方元数据；本地修改版将明确使用3.3.0+b52.1和实际摘要，不冒充官方原版，不上传成绩。具体分工与证据见[实施进度](.tools/blender/short-copy-integration-2026-11-28/implementation-progress.md)。工程仍为WinUI 3/C#性能测算模块：src/产品，tests/离线测试，.tools/诊断与构建，docs/设计。本轮新增.tools/go便携编译器、.tools/blender/local-launcher-b52新产物目录。

本次许可不含真实launcher/Blender、WPR、UAC、硬件或七轮运行；50/100ms、85°C、4+3和CPU Unavailable不变。以下为批准前历史快照，不代表当前构建尚未授权。

## 最新状态：短副本接入接口已查清，运行接线尚未完成（2026-11-28）

官方launcher 3.3.0固定源码确认：benchmark和根命令没有自定义EXE参数，缓存按版本摘要选择唯一的*/blender.exe；不能只加一个猜测参数或改manifest来接入.tools/b52。现有路径的Windows短名查询也返回原长路径。本轮已保存[接口调查](.tools/blender/short-copy-integration-2026-11-28/README.md)、七份官方源码及摘要、[待实施方案与提议补丁](.tools/blender/short-copy-integration-2026-11-28/integration-design.md)。

用户已允许只读获取官方源码；未授权下载/运行新的Go工具链。PATH及三个常见位置未找到Go。提议仅在独立本地launcher增加EXE入口，保留官方场景/脚本流程；尚未应用、构建或测试，校准器接线未改，原版launcher保持不变。上轮短副本16/16初始化通过及已消费许可仍是历史结果，不代表接回跑分成功。50/100ms、85°C、4+3不变，无新现场运行或有效CPU成绩，正式CPU测算仍Unavailable；根Plan/Goal未重启。

工程为WinUI 3/C#性能测算模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划。本轮新增short-copy-integration-2026-11-28保存接口证据、待实施补丁与未执行的离线验证脚本；以下保留历史状态。

## 最新状态：短目录 Blender 初始化验证通过（2026-11-28）

一次获准的普通权限无渲染检查已完成，许可已消费，无重试。三个模块均从 `.tools/b52` 加载，CYCLES与12字体检查通过，共16/16；Blender和请求器均退出0，错误流为空，无超时或强杀。请求器约10.110秒，记录执行段约2.623秒。6525项短副本文件运行后全部未变，无新增文件。

[本次结果](.tools/blender/startup-short-check-2026-11-28/analysis.md) · [许可消费](.tools/blender/startup-short-check-2026-11-28/authorization-consumption.json) · [执行复核](.tools/blender/startup-short-check-2026-11-28/execution-review.md) · [最终核验](.tools/blender/startup-short-check-2026-11-28/verification.json)。该短副本可用于后续接入，但现有launcher/校准器仍用深层runtime，接线尚未修改。下一问题是离线确认执行文件选择/缓存布局并接入短副本；本次不能重跑或扩展为七轮benchmark。工厂设置和环境也有差别，不能据此证明长路径唯一根因。无渲染、无温度/功耗成绩，历史温控根因未解，正式CPU测算仍Unavailable。

工程仍为WinUI 3/C#性能测算模块：`src/`产品、`tests/`离线测试、`.tools/`诊断证据、`docs/`设计计划；本次新增实际结果在startup-short-check-2026-11-28/output/，未改产品代码。以下保留启动前与更早快照，旧授权文字不代表本次尚未消费。

## 最新状态：Blender 短目录最小初始化验证包离线准备完成（2026-11-28）

现有短副本6525/6525项大小与SHA-256匹配，无额外文件或重解析点，最长路径240字符；Python检查11/11纯替身用例、许可/路径判断15/15用例及PowerShell语法检查通过。独立审查无Critical/Important，一项JSON保留范围文案已修正；进程退出、超时和真实初始化尚未现场验证。本次授权仍false/false，无启动标记或现场输出。

[准备包](.tools/blender/startup-short-check-2026-11-28/README.md) · [完整单次清单](.tools/blender/startup-short-check-2026-11-28/run-disclosure.md) · [独立审查](.tools/blender/startup-short-check-2026-11-28/preparation-review.md) · [最终准备核验](.tools/blender/startup-short-check-2026-11-28/preparation-verification.json)。下一步另获许可后一次普通权限无渲染验证3模块、CYCLES和12字体；不直接重复七轮。此包未证明初始化修复、长路径唯一根因或历史温控问题解决，正式CPU测算仍Unavailable。工程为WinUI 3/C#性能测算模块：`src/`产品、`tests/`离线测试、`.tools/`诊断证据、`docs/`设计计划；本次工具仅在startup-short-check-2026-11-28及其设计/小计划中。根Plan/Goal与旧运行证据保持历史状态。

以下保留此前已完成诊断与历史记录。

## 最新状态：Blender 单次诊断已执行，初始化错误成为当前阻断（2026-11-28）

用户“允许”并另确认游戏模式后，新短WPR诊断已执行一次并停止，许可已消费。8命令中仅Blender采集退出1；WPR start/stop及两会话QPC成功，无超时/强杀、零cancel，最后准确instance未记录。短目录保留4份原始ETL，合并文件14,155,776字节。

本次最高温度80°C，最大完整检查间隔51.0122 ms，未触发85°C或100ms保护。实际Blender日志报多个ModuleNotFoundError及CYCLES engine not found；完整预热0、计分0，无有效成绩。窗口内原始/合并505条非header事件对应且未截断，4次完整等待成功关联；最大间隔的Ready排队0.0053 ms。本次取得有效调度证据，但没有定位历史>100ms根因。

[本次结果与分析](.tools/blender/thermal-followup-2026-11-28/analysis.md) · [许可消费](.tools/blender/thermal-followup-2026-11-28/authorization-consumption.json) · [下一问题核查](.tools/blender/thermal-followup-2026-11-28/startup-failure-audit.md) · [独立执行复核](.tools/blender/thermal-followup-2026-11-28/execution-review.md) · [执行后核验](.tools/blender/thermal-followup-2026-11-28/verification.json)。报错相关20项文件均存在且匹配历史摘要，现有 `.tools/b52` 的17项关键文件也匹配；路径过长是优先验证线索，尚未证实根因。下一步离线准备短目录的最小初始化验证，再另批启动，不直接重复七轮跑分。CPU正式测算仍Unavailable，50ms/100ms/85°C及4+3不变；本轮未修改产品代码，不重启根Plan或Goal。

工程为WinUI 3/C#性能测算模块：`src/`产品、`tests/`离线测试、`.tools/`诊断证据、`docs/`设计计划。本次证据在 `.tools/blender/thermal-followup-2026-11-28/`、`.tools/wpr-short-02/` 和新Blender结果目录。以下保留执行前及历史快照。

## 最新状态：Blender 温控离线复核与新短路径诊断准备（2026-11-28）

上轮游戏模式38次温度记录与原始值一致，末次86°C触发85°C保护；最大完整判定间隔51.6744 ms，无>100 ms。末次判定到预热窗口收尾35.8968 ms、末态受控进程数零；该差值不是独立kill耗时。准备前没有测温，日志不能确认已经开始实际渲染，历史超限根因仍未定位。

已准备[新单次包](.tools/blender/thermal-followup-2026-11-28/README.md)：复用校准器和温控规则，WPR使用新的空短目录 `.tools/wpr-short-02/`、保留原始ETL并记录停止前状态。30项固定输入、两脚本语法及profile XSD检查通过；默认授权false/false、当前档位空、未执行。独立准备复核和空档位修复定向复核已通过，无未关闭问题。下次实机须按[完整披露](.tools/blender/thermal-followup-2026-11-28/run-disclosure.md)另获单次许可；CPU正式测算仍Unavailable，不重启根Plan或Goal。

工程为WinUI 3/C#性能测算模块：`src/`产品、`tests/`离线测试、`.tools/`诊断证据、`docs/`设计计划；本轮新增 `.tools/blender/thermal-followup-2026-11-28/`。新包已修复空档位相等可放行的授权校验缺口，纯内存回归10/10通过；没有产品源码修改、产品构建/测试重跑或新现场操作。以下保留历史快照。

## 最新状态：WPR 短临时路径恢复有效调度采集（2026-11-28）

一次获准短路径对照已执行并停止，许可已消费；8条命令全退出0、15次等待完成，一次start/stop、零cancel。短目录保留系统、CLR、Rundown和内部collector原始ETL；合并文件34,340,864字节，读到740,371条事件。

选定窗口内，原始系统/CLR的3,970条非header事件与合并结果逐字段且按重复次数一致，无导出截断；15/15轮等待完成严格身份/时序关联，诊断链路本次已可用。只缩短WPR临时目录，profile与等待流程保持；此结果支持路径因素，未证明具体长度阈值或温控根因。tracerpt的CLR文件总数相符，但仍有二进制/错误载荷与动态GC编号差异，不能宣称所有schema完整解码。

[本次分析](.tools/blender/etl-content-followup-2026-11-28/runs/check-3478627d33d94c889a180afc3d7f7a20/analysis.md) · [原始/合并对比](.tools/blender/etl-content-followup-2026-11-28/runs/check-3478627d33d94c889a180afc3d7f7a20/raw-merged-comparison.json) · [关联复核](.tools/blender/etl-content-followup-2026-11-28/runs/check-3478627d33d94c889a180afc3d7f7a20/wait-correlation-review.md)。下一问题是Blender首轮85°C保护停止及历史>100ms温控检查延迟，尚无有效CPU成绩，正式测算仍Unavailable；本次未运行Blender或硬件，不放宽阈值，不复用单次许可。

工程为WinUI 3/C#性能测算模块：`src/`产品、`tests/`离线测试、`.tools/`诊断证据、`docs/`设计计划；本次新增`.tools/wpr-short-01/`保存已执行实例的原始ETL，运行与分析保存在`etl-content-followup-2026-11-28/runs/`。以下保留历史快照。

## 最新状态：WPR 短验证已执行，仍缺系统/CLR 原始记录（2026-11-28）

本次单次许可已消费：15 次短等待和本进程 GC 完成，两会话 QPC 通过；8 条命令全退出 0，一次 start、一次 stop、零 cancel，最终准确 instance 未记录。没有 Blender、硬件读取或档位操作。

实际得到 capture.etl（393,216 字节，18 条元数据）和额外 .etl（262,144 字节，5 条事件）。TraceEvent/tracerpt 各自计数一致；额外文件头属于本 instance 的 WPR 内部收尾 collector，其 3 条 Mark 在合并结果各精确重复 4 次。environment/temp 为空，系统/CLR 原始文件未取得，无法完成原始与合并对照；这提供保存/命名或合并输入异常线索，尚未定位或修复根因。正式 CPU 测算仍 Unavailable，温控阈值未改。

[本次运行分析](.tools/blender/etl-content-followup-2026-11-28/runs/check-8c2abd096a60468587a95920ae07cdae/analysis.md) · [消费记录](.tools/blender/etl-content-followup-2026-11-28/runs/check-8c2abd096a60468587a95920ae07cdae/authorization-consumption.json) · [独立复核](.tools/blender/etl-content-followup-2026-11-28/runs/check-8c2abd096a60468587a95920ae07cdae/execution-review.md)。离线核查显示原始文件路径按历史规则预计269/275/288字符；已准备[短路径对照包](.tools/blender/etl-content-followup-2026-11-28/runs/check-3478627d33d94c889a180afc3d7f7a20/README.md)，预计降至181/187/200，尚未授权或执行。该差异不是根因证明，不自动重跑；启动前授权及准备记录保留为历史快照。

工程功能与目录：WinUI 3/C# 性能测算模块，`src/` 产品、`tests/` 离线测试、`.tools/` 诊断证据、`docs/` 设计计划；本次证据位于 `etl-content-followup-2026-11-28/runs/`。以下保留历史记录。

## 最新状态：ETL 离线核对和新短验证包准备完成（2026-11-28）

系统 tracerpt 与工程 TraceEvent 对上一轮 262,144 字节（256 KiB）ETL 均只见 75 条头/元数据，9 组事件类型计数一致，未见调度事件；原文件前后摘要不变。tracerpt 的 57 条 BinaryEventData 和 17 条 ProcessingErrorData 表明载荷没有全部解码，退出 0 不等于完整读取。原始 FILETIME 区间 3.4419 ms 位于 stop 阶段，已排除选择器或 TraceEvent 独有读取行为作为唯一解释；共享 Windows 读取层、原采集、保存与合并仍待区分。

无 Blender、无硬件读取的新单次包已准备并通过独立静态审查：复用 15 次短等待和一次本进程 GC，加 5 秒静置，新增停止前状态；profile 设置 DeletePreMergedTraceFiles=false、SkipMerge=false，请求正常合并且保留原 collector。两份脚本语法、XSD 和 30 项输入核对通过，移除新增配置块后与原 profile 一致。授权仍 false/false，没有新 UAC、WPR 或执行结果；外层等待无总超时、原文件实际保留和物理路径仍未验证。下一步须按新清单另获一次明确许可。

[离线核对与独立复核](.tools/blender/etl-content-followup-2026-11-28/README.md) · [新包和完整待批准清单](.tools/blender/etl-content-followup-2026-11-28/runs/check-8c2abd096a60468587a95920ae07cdae/README.md) · [本次小计划](docs/superpowers/plans/2026-11-28-wpr-retained-collector-check.md)。

工程仍为 WinUI 3/C# 性能测算模块：`src/` 产品、`tests/` 离线测试、`.tools/` 诊断与证据、`docs/` 设计；本轮新增 `etl-content-followup-2026-11-28/` 保存交叉读取结果，其中 `runs/` 保存短验证包。正式 CPU 测算仍为 `Unavailable`，历史温控超限根因未修复。以下保留历史快照。

## 最新状态：游戏模式诊断温度保护停止（2026-11-28）

本次获准的一次诊断已执行，许可已消费，不自动重跑。首轮预热测到 86°C，触发 85°C 停止线；38 次测温有效，最大完整检查间隔 51.6744 ms，未复现 >100 ms。完整预热 0、计分 0，没有有效成绩。新校准器已能进入采集，冻结旧目录阻断已排除；历史温控延迟根因仍未定位。

WPR start/stop 成功，两会话 QPC 核验通过，最终本 instance 明确未记录；但保存的 262,144 字节 ETL 经有界导出仅观察到 75 条文件头/元数据，没有有效调度证据。无截断、丢失报告 0 不能证明采集完整，下一步先排查采集/读取链路。Blender/场景使用本地缓存，启动器仍联网读取官方元数据。50/100 ms、85°C、四预热三计分未变，正式 CPU 测算仍为 `Unavailable`。

[本次分析](.tools/blender/scheduler-diagnostics-2026-11-27/blender-diag-dbc4580c-4248-4f84-8984-55a4f4340e1c/analysis.md) · [许可消费](.tools/blender/scheduler-diagnostics-2026-11-27/blender-diag-dbc4580c-4248-4f84-8984-55a4f4340e1c/authorization-consumption.json)。工程为 WinUI 3/C# 性能测算模块，`src/` 为产品、`tests/` 为离线测试、`.tools/` 为工具与证据、`docs/` 为设计与交付记录。以下保留批准前和更早的历史快照；启动前授权文件不代表许可尚未消费。

## 最新状态：温控延迟离线补查（2026-11-28）

已复核三次历史超限的原始时序：130.3110 ms 是读取起点差，完整判定间隔至少 130.3410 ms；103.0994 和 122.4376 ms 是完整判定间隔。已有证据不足以确定同次底层根因，采集器、线程优先级和 100 ms/85°C 门槛未改。

对已有 811,353 条事件流进行只读筛选后，补齐旧 WPR 记录中第 197/199 次检查在 CPU 3 的连续线程调度区间，排队分别为 28.266/35.829 ms；这轮没有超过 100 ms，区间不等于纯 CPU 执行时间，进程名称仍未知。原 NDJSON 读取前后摘要与历史记录一致。

更新前新诊断包 29 项固定输入及 6,686 项历史缓存清单重新核对匹配，但进一步发现冻结校准器仍内嵌旧目录。现已离线重建 Core/校准器（Release 0 警告、0 错误），核对新元数据绑定当前目录，并更新未执行包及温度依赖固定清单为 30 项。授权仍为 false、档位未确认，没有新实机采集；这是诊断包旧路径阻断修复，温控根因仍未解决。

详见[本轮证据与边界](.tools/blender/temperature-gap-followup-2026-11-28/README.md)。新时间线及刷新后的诊断包均已独立复核；包审查的一项等待时长文案已修正。现有有界导出可关联目标线程等待/Ready/GC，但会过滤其他线程间的 CSwitch，不足以还原完整竞争时间线。旧已执行包、旧产物及更新前清单保留。

工程仍为 WinUI 3/C# 性能测算模块：`src/` 产品、`tests/` 离线测试、`.tools/` 诊断与证据、`docs/` 设计与交付记录。本轮新增 `.tools/blender/temperature-gap-followup-2026-11-28/` 保存小型离线分析脚本与结果；正式 CPU 测算仍为 `Unavailable`。

## 报告存储路径已修复（2026-11-28）

`JsonStore` 的固定允许根已从旧中文目录改为当前工程目录，目录名中的四个 U+200B 在源码中显式转义。原有工程内路径限制、重解析点拒绝和数据保护保持。新增独立于产品常量的回归用例，已实际验证旧代码拒绝当前目录，修复后设置和报告保存、新实例读回通过；越界与符号链接拒绝用例也通过。Core 与主测试项目的隔离 Release 构建为 0 警告、0 错误，主离线全量回归 455/455 通过；独立代码审查无 Critical、Important 或 Minor 问题。

此项完成的是存储层修复；主窗口仍未接入存储，正式 CPU/GPU 测算与温控根因问题未解决。工程为 WinUI 3/C# 性能测算模块：`src/` 是产品代码，`tests/` 是离线测试，`.tools/` 是工具与验证证据，`docs/` 是设计与交付记录。

[本轮修复与验证](docs/jsonstore-workspace-fix-2026-11-28.md)。此前 Blender 运行包的状态文档摘要保留为当时核验快照，本次不重写历史证据或授权记录。

## Blender + WPR 离线 Goal 收尾完成（2026-11-28）

固定运行包 29 项输入均重新核对匹配；Blender 缓存的 6,686 项历史清单条目均匹配，Launcher ZIP 摘要与历史清单和源码预期一致。缓存未全部纳入固定输入，缺失时仍可能下载，不能保证未来运行离线。导出器身份筛选用例 1/1、完整合成套件 17/17 通过，隔离 Release 测试构建 0 警告、0 错误；合成测试没有验证真实 ETL 解码。

运行包 RunId 为 `dbc4580c-4248-4f84-8984-55a4f4340e1c`，当前授权仍为 false，没有现场输出。它不是 CPU 成绩，也没有证明温控超时根因或修复实机问题；正式 CPU 测算仍为 `Unavailable`。之后若要运行，仍需单独明确批准并确认当时档位。50 ms 目标、100 ms 上限、85°C 停止线和 4 轮预热 + 3 轮计分保持不变。

上次 Blender 运行的 WPR 状态文本在中文目录名处截断；另一 ProcMon 运行只证明了它自己的临时文件路径，不能证明本包未来运行的全部中间 ETL 路径。requester 仍有两个无超时等待。此前温控超限根因没有定位；本轮未改校准器源码或阈值。

[离线收尾报告](.superpowers/sdd/2026-11-27-blender-diagnostic-bounded-export/offline-goal-closeout.md) · [独立复核](.superpowers/sdd/2026-11-27-blender-diagnostic-bounded-export/offline-goal-review.md) · [本次运行包](.tools/blender/scheduler-diagnostics-2026-11-27/blender-diag-dbc4580c-4248-4f84-8984-55a4f4340e1c/README.md) · [完整运行披露](.tools/blender/scheduler-diagnostics-2026-11-27/blender-diag-dbc4580c-4248-4f84-8984-55a4f4340e1c/run-disclosure.md) · [最终静态复审](.superpowers/sdd/2026-11-27-blender-diagnostic-bounded-export/final-review.md)

无人值守离线 Goal 已收尾；[Plan.md](Plan.md)、[收尾报告](.superpowers/sdd/2026-11-27-blender-diagnostic-bounded-export/offline-goal-closeout.md) 和[独立复核](.superpowers/sdd/2026-11-27-blender-diagnostic-bounded-export/offline-goal-review.md)汇总静态审计、离线测试、已知限制和人工门槛。新运行、档位确认、UAC、新 ETL 和实机复测仍需用户另行明确批准。

历史记录中的旧绝对路径保留为当时记录；本包和本次新增文件已绑定到当前改名后的工程根目录。

工程功能与关键目录结构说明保留在下文。

## Blender + WPR 温控延迟诊断已执行（2026-11-27）

本次“办公”档位诊断已结束，单次管理员许可已消费。WPR 成功保存调度记录；Blender 在首轮预热中因隔离 `PATH` 找不到 Windows PowerShell，无法执行官方脚本的 CPU 拓扑查询。完整预热 0、计分 0，没有有效成绩。

287 次测温均有效，最高 62°C，最大检查间隔 77.4311 ms，未触发 100 ms / 85°C 保护。第 197 次检查中的线程就绪排队为 28.266 ms；第 199 次为 35.829 ms，是 277 组严格配对样本中最长的排队。本次没有复现此前约 122/130 ms 超限，正式 CPU 扫描仍为 `Unavailable`。

下一步先离线补齐诊断子进程的 Windows PowerShell 路径，并限制 ETL 导出范围；下次实机需另行披露和批准。温控门槛和四轮预热、三轮计分规则不变。

[本次分析](.tools/blender/scheduler-diagnostics-2026-11-26/blender-diag-ec5e272da687417a844bf52505438b5f/analysis.md) · [核验记录](.tools/blender/scheduler-diagnostics-2026-11-26/blender-diag-ec5e272da687417a844bf52505438b5f/verification.json) · [授权消费记录](.tools/blender/scheduler-diagnostics-2026-11-26/blender-diag-ec5e272da687417a844bf52505438b5f/authorization-consumption.json)

工程是 WinUI 3/C# 性能测算模块：`src/` 是产品代码，`tests/` 是离线测试，`.tools/` 存放诊断工具与证据，`docs/` 存放设计与计划。

以下保留此前记录；各处的准备和批准状态是当时的快照。

## WPR 临时路径已实机核实：确实写在工程目录内（2026-11-26）

RunId `4d972c61-29e3-4167-ae92-dd9bac768513`（instance `CodexWpr_ef3e0f74086e904608650989e6992a76`）的受控短观察已完成，ProcMon 已保存日志并退出（`procmon-wpr-short-observation.PML`，1076299 字节）。

ProcMon 记录确认：虽然 `wpr -status` 文本在中文目录前显示截短为 `D:\Tools\Codex\Codex Project\`，但 WPR 实际的预合并和 Rundown `.etl` 文件（`_Codex Wait CLR.etl`、`_WPR System Collector.etl`、`_WPR System Collector_Rundown_339c.etl`）全部写在了指定的工程 `environment\temp` 目录内，随后合并为 `capture.etl`（15204352 字节），合并后 `environment\temp` 已自动清空。本轮未在工程外发现该 WPR 实例的 `.etl` 写入，两条 `session-clocks` 查询也均为 QPC。

历史旧 PML 保持未触碰；本次单次许可已消费。下一步可以设计并申请一次“带 WPR 调度采集的 Blender 温控延迟诊断”，直接定位 122 毫秒卡顿根因；当前 CPU 正式扫描仍为 `Unavailable`。

[路径核实记录](.tools/blender/wpr-path-check-2026-11-26/runs/observe-nofilter-4d972c6129e34167ae92dd9bac768513/path-verification.json) · [执行结果](.tools/blender/wpr-path-check-2026-11-26/runs/observe-nofilter-4d972c6129e34167ae92dd9bac768513/execution-outcome.json)

以下保留此前记录。

## WPR 路径观察新方案已准备（待批准，2026-11-26）

已按方案一准备全新短观察运行包（RunId `4d972c61-29e3-4167-ae92-dd9bac768513`，WPR instance `CodexWpr_ef3e0f74086e904608650989e6992a76`），修正了上轮采集前中止的两项问题：明确规定**必须通过 `pwsh.exe` 运行 `procmon-launch.ps1` 启动 ProcMon**（严禁直接从桌面工具启动 EXE），并在参数中加入 `/NoFilter`（ProcMon 内嵌帮助说明为启动时清空筛选器）与 `/PagingFile /RingBuffer /RingBufferSize 128`。

39 项输入文件大小与 SHA-256 已固定并核验匹配；当前 `authorization.json` 中 `PermissionGranted` 为 `false`，没有启动任何程序、UAC、WPR 或负载。下一步需由用户批准这份新清单后，才执行这一次短观察。

[本次运行说明](.tools/blender/wpr-path-check-2026-11-26/runs/observe-nofilter-4d972c6129e34167ae92dd9bac768513/README.md) · [完整待批准清单](.tools/blender/wpr-path-check-2026-11-26/runs/observe-nofilter-4d972c6129e34167ae92dd9bac768513/run-disclosure.md)

以下保留此前运行记录。

## WPR 临时路径观察：本轮采集前中止，ProcMon 已退出（2026-11-26）

用户回复“好的”后，我尝试启动一次 ProcMon；本次只观察 WPR 文件路径的尝试随后中止。ProcMon 被桌面控制工具按工程内程序路径直接打开，未走清单中的 PowerShell 启动器，故预期命令行参数（包括 `/PagingFile`）没有传入，也没有生成启动标记。界面显示采集关闭、Backing 为虚拟内存、环形历史 128 MB；筛选弹窗恢复了上次保存的规则（含进程名排除项），不符合本次采集范围，且桌面控制器无法聚焦该弹窗，故没有继续。用户已确认通过 File → Exit 退出；本轮没有开始 ProcMon 采集、没有写边界文件、没有请求 WPR、没有导出 PML 或生成 ETL。没有观察到 UAC 提示，权限级别未由本轮确认。

授权快照 `authorization.json` 未被启动器消费，仍为 `PermissionGranted=false`；这是启动前文件，不能当作本轮未启动的证明。用户的对话回复“好的”及本次启动偏差另见下方执行记录。本次实际偏差与界面观察详见 [执行记录](.tools/blender/wpr-path-check-2026-11-26/runs/observe-pagingfile-1d0043921da94adf9341888d053b59ec/execution-deviation-before-capture.json)。39 项固定输入在启动前匹配；旧 PML 文件未打开、读取或删除。此次尝试已关闭，不在同一许可下重启；如还要继续，需准备新的运行包和清单，再单独取得明确批准。

## WPR 短观察：已确认退出，新清单改用 /PagingFile（待批准，2026-11-26）

用户已确认 ProcMon（进程号 17096）通过 File → Exit 退出；本次 WPR 未启动，原单次许可已消费。旧 backing 文件仍保留，原因未知：此前只读属性为 134,217,728 字节（2026-11-26T11:36:47.442Z），退出后只读属性为 2,574,110 字节（2026-11-26T14:39:57.238Z）。文件内容未读取、未散列、未复制、未删除；不能宣称文件未变化。

新运行包 RunId 1d004392-1da9-4adf-9341-888d053b59ec 已准备，参数包含 /PagingFile。该开关在已核验 ProcMon 可执行文件内的帮助文字为 “Save events in the virtual memory”；只是静态依据，不保证运行时已解绑旧对象。因此，清单要求在开始采集前确认旧 PML 不在活动 Backing Files 列表；开始后立即再确认标题/状态栏和列表无旧或其他命名 PML。任一检查未通过就停止、正常退出，不写边界标记、不启动 WPR。39 项固定输入重新计算后匹配；当前授权为拒绝状态、没有启动标记，没有启动 PowerShell、ProcMon、WPR 或 UAC。

[本次清单与准备核验](.tools/blender/wpr-path-check-2026-11-26/runs/observe-pagingfile-1d0043921da94adf9341888d053b59ec/README.md) · [完整待批准清单](.tools/blender/wpr-path-check-2026-11-26/runs/observe-pagingfile-1d0043921da94adf9341888d053b59ec/run-disclosure.md)。主动输出定向到新运行目录；ProcMon 驱动/服务及 Windows 系统记录可能写到工程外。需对这份新清单单独批准一次，最多两次 UAC；本次尚未获批。

以下保留之前各次观察记录。

## WPR 路径观察：本轮在 WPR 前中止，发现旧 backing 对象仍附着（2026-11-26）

RunId `87c7631c-3122-406d-90a2-56a4a7a0691d` 的 39 项固定输入大小和 SHA-256 全部匹配，按用户授权启动了一次工程内 ProcMon（（PID 17096））。采集开始后，ProcMon 标题/状态栏指向上轮的命名文件；用户停止后界面显示 `capture disabled`。

用户按要求打开 `File → Backing Files`。截图确认 **Use virtual memory 确实已选中**；我此前把这点判断错了。同时，对话框上方仍把上轮的 `D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\blender\wpr-path-check-2026-11-26\runs\observe-46b5beaa359145d3a2cce5c59caf32b9\wpr-files-backing.pml` 列为正在用于存事件的 backing file object，因此当前会话仍附着该命名对象。不能只凭已选中的单选项断言现有会话已改为干净的内存 backing。采集保持停止；没有写入边界文件，没有请求 WPR，没有生成 ETL 或本轮 PML，也没有取得临时路径。

旧路径文件重新出现，元数据长度为 134,217,728 字节（128 MiB）；没有读取、散列、复制、导出或删除其内容。39 项本轮固定输入复核匹配。ProcMon 单次启动额度已消费；本次不再开始采集。后续若需再启动 ProcMon，须另备清洁运行方案并重新取得一次授权。

下一步先只读调查 ProcMon 的 backing object 生命周期和安全解绑方式，再准备一份新清单；在证明不会继续写旧文件前不启动 WPR。CPU负载、Blender、DTS/EMI和硬件探针均未运行，WPR临时路径仍未知。

[本次运行结果](.tools/blender/wpr-path-check-2026-11-26/runs/observe-87c7631c3122406d90a256a4a7a0691d/run-attempt-outcome.json) · [完整运行清单](.tools/blender/wpr-path-check-2026-11-26/runs/observe-87c7631c3122406d90a256a4a7a0691d/run-disclosure.md) · [旧大文件删除记录](.tools/blender/wpr-path-check-2026-11-26/runs/observe-46b5beaa359145d3a2cce5c59caf32b9/approved-pml-deletion.json)

以下保留此前准备与历史记录。

工程功能与关键目录结构未变：WinUI3/C# 性能测算模块；`src/` 为产品，`tests/` 为离线测试，`.tools/` 为工具与证据，`docs/` 为设计与计划。


工程功能与关键目录结构未变：WinUI3/C# 性能测算模块；`src/` 为产品，`tests/` 为离线测试，`.tools/` 为工具与证据，`docs/` 为设计与计划。


工程功能与关键目录结构未变：WinUI3/C# 性能测算模块；`src/` 为产品，`tests/` 为离线测试，`.tools/` 为工具与证据，`docs/` 为设计与计划。


## WPR 实际路径观察准备（2026-11-26）

已找到工程内已有微软ProcMon 4.13，EXE与历史官方ZIP逐字节一致，无需下载。新的单次WPR脚本仅替换身份/输出目录；通过ProcMon现成可见界面保存WPR启动前至stop保存后的文件事件，准备与定向复核已通过，当前无未关闭问题。34项运行输入已固定，373项历史证据核对未变。

当前没有本次许可或启动标记，未运行任何程序、当前签名核验、宿主查询、构建/测试、WPR、硬件或新负载。ProcMon上次曾在退出后留下驱动/设置，需重启和专项清理；本次清单已明确系统写入、元数据采集及可能重启，旧许可不沿用。下一步按完整清单申请一次短观察，通常两次UAC。WPR实际路径和122ms原因均未确定，100ms/85°C及CPU Unavailable不变。

[本次准备与完整清单](.tools/blender/wpr-path-check-2026-11-26/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次新目录为.tools/blender/wpr-path-check-2026-11-26/。以下保留此前原文。

## WPR 实际路径取证方法核查（2026-11-26）

离线核查建议下一步优先准备微软Process Monitor，直接观察WPR从start到stop/保存结束的文件操作。当前getter空串/QueryXML不构成实际目录证据，已有调度profile没有启用FileIO；有限ETL字节搜索没有找到临时ETL路径字面量，但未做完整语义解码，不能据此排除其它元数据或工程外写入。

方法与边界已完成独立复核，无Critical/Important/Minor。本轮仅阅读文件、现有ETL原始字节和微软官方资料，没有下载程序、改代码、运行本机进程、构建/测试、WPR/COM、管理员或新负载/硬件。下一步先固定官方工具包、核对保存/退出/分析方式并准备完整清单，再单独申请现场短观察；当前没有新实机许可。100ms/85°C、50ms目标、四预热三计分及CPU Unavailable不变，122ms原因未定位。

[方法比较、证据及后续](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/path-evidence-audit/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次新增调查位于temporary-directory-check/path-evidence-audit/。以下保留此前阶段记录。

## WPR 直接接口实机观测：调用成功，目录仍为空（2026-11-26）

本次获准的一次管理员短观测已结束，许可已消费，无自动重跑。工程.NET10.0.15下直接IControlManager创建、两次目录getter、QueryXML和释放均成功；两次目录值都为空字符串，XML返回本次会话配置。类型库调用错误此次未再出现，但没有获得实际临时目录，不能把接口成功当作目录守卫通过。

两条准确会话的QPC查询成功。WPR原始status字节仍在中文路径前截短；一次start、一次stop，末尾同一instance明确未在记录。18份原始/派生输出一致，29项获准输入与331条历史保护记录在运行后核对未变，独立结果复核已通过，无Critical/Important/Minor。收尾仅为工具README追加实机说明，其余输入/保护记录未改。capture.etl保留未回放，没有等待/受控GC样本、Blender、硬件或官方服务访问。

下一步先离线核对能证明实际临时文件位置的证据途径；当前没有新实机许可。122ms原因未定位，100ms/85°C、50ms目标、四预热三计分及CPU正式扫描Unavailable不变。[结果、证据与后续](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-9ac4c7fcc1b74450b1a9bf3018e8c405/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次证据在temporary-directory-check/runs/。以下保留准备状态及更早历史。

## WPR 直接接口短观测准备完成（2026-11-26）

已为直接IControlManager版创建新的单次RunId/instance和独立工程输出目录，复用原短观测脚本，仅重绑身份/目录及新版DLL。29项运行输入已固定；新版DLL及配套文件匹配已测试产物，331条保护记录核对一致。独立准备审查通过（0 Critical/Important/Minor），没有本次授权或启动标记。

本轮只做文件准备和核对，未启动PowerShell、WPR、真实COM/QUERY、ETL回放、Blender或硬件，未重复构建/测试。未来PowerShell语法解析仍在获准执行后、UAC前完成；Windows工程外系统记录及WPR真实临时位置未知已列入清单。getter返回不证明物理写入位置，122ms原因未定位；100ms/85°C、50ms目标、四预热三计分与CPU正式扫描Unavailable不变。

[本次准备与核验](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-9ac4c7fcc1b74450b1a9bf3018e8c405/README.md) · [完整待批准清单](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-9ac4c7fcc1b74450b1a9bf3018e8c405/run-disclosure.md)。下一步按清单申请一次无负载管理员短观测。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次新增文件位于temporary-directory-check/runs/。[独立准备审查](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-9ac4c7fcc1b74450b1a9bf3018e8c405/preparation-review.md)已完成。以下保留此前记录及执行偏差。

## WPR 直接接口替换（离线实现，2026-11-26）

独立目录观测器已改为准确请求IControlManager，直接调用已核对的getter/QueryXML及Release；成功读取保留原始HRESULT，中文、空串与嵌入NUL按BSTR原文保存，失败仍保留部分结果并清理。命令和getter前→QueryXML(true)→getter后顺序不变，actualWriteLocationVerified始终false。

新增10项底层替身用例，独立工具完整离线套件17/17通过；工具与测试两个Release构建均0警告/0错误，任务与最终整体独立审查均通过（0 Critical/Important/Minor）。测试实际走生产虚表调用，但接口、初始化和工厂全部为替身；未运行真实WPR/COM、UAC、Blender或硬件。允许改动的工具源码及README之外，313条保护记录已核对未变，新产物存入本轮构建日志目录，未覆盖旧bin或执行快照。

真实接口成功、getter持久状态和物理目录仍待验证，122ms原因未定位；100ms/85°C、50ms目标、四预热三计分与CPU正式扫描Unavailable不变。下一步准备新版的一次短观测清单，披露后另行批准；旧许可不能复用。

[实施计划](docs/superpowers/plans/2026-11-26-wpr-direct-interface.md) · [测试与实施](.superpowers/sdd/2026-11-26-wpr-direct-interface/task-1-report.md) · [核验](.superpowers/sdd/2026-11-26-wpr-direct-interface/controller-verification.json)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本轮只改temporary-directory-check/tool/及相关文档。

执行偏差：任务审查代理读取专用简报前误用4次工作区外PowerShell只读意图调用，含一次git status；已停止，附带系统/索引写入未审计。实现阶段仍仅工程dotnet离线验证，详见[偏差记录](.superpowers/sdd/2026-11-26-wpr-direct-interface/execution-deviation.md)。

[最终整体审查](.superpowers/sdd/2026-11-26-wpr-direct-interface/final-review.md)已完成；结论仅覆盖本轮离线替换。

以下保留此前记录。

## WPR 直接接口离线核查（2026-11-26）

已找到不依赖调用端IDispatch自动化分派的直接IControlManager路线。微软契约、两份第三方声明及本机DLL的IID映射→虚表→QueryXML标识/BSTR目录getter相互对应，目标槽14/18已有静态依据；未取得匹配版本官方头文件，不宣称全库或运行行为已验证。

本机getter正常路径复制当前对象字段；字段装载、QueryXML刷新与真实写入位置仍未知。下一步仅替换独立观测器调用层并做离线测试，再另批短观测。当前没有改源码、运行程序/COM/WPR或新现场许可，122ms原因未定位，100ms/85°C与CPU正式扫描Unavailable不变。

[接口核查、来源与边界](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/direct-interface-audit/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划。此次新材料位于temporary-directory-check/direct-interface-audit/。

[新增证据独立定向复核](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/direct-interface-audit/abi-followup-review.md)已通过，无未关闭问题；这不代表真实调用或目录验证通过。

以下保留此前记录。

## WPR 内部目录观测实机结果：类型库调用失败（2026-11-26）

本次获准的一次管理员短诊断已结束，许可已消费，无自动重跑。工程.NET10.0.15成功QUERY两条准确会话的QPC时钟；COM对象创建/释放成功，但两次目录读取和QueryXML均报0x8002801D TYPE_E_LIBNOTREGISTERED，未取得内部目录。原始status输出仍在首个中文字符前停止，不能据此判断真实写入位置。

一次start、一次stop成功，最终status不在记录；18份原始流与派生文本对应，29项批准输入和238项历史保护记录未变，capture.etl保留未回放。独立结果复核已完成，无Critical/Important；一项准备清单标题提示已补齐。本轮无等待/GC样本、Blender或硬件，没有注册系统组件、改源码或重跑构建/测试。下一步先离线评估无需类型库注册的最小接口调用，并核实准确ABI；当前没有新实机许可。100ms/85°C、50ms、四预热三计分和CPU正式扫描Unavailable不变，122ms原因未定位。

[本次结果与证据](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/runs/check-600b31bb09214891b41106b0aa2757ce/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次材料位于temporary-directory-check/runs/。

以下保留运行前及更早记录。

## WPR 内部目录观测准备完成（2026-11-26）

独立工程.NET观测器已完成：标准IDispatch依次读取目录、QueryXML(true)、再读目录，保留原始值/调用边界/异常，actualWriteLocationVerified始终false；getter持久语义仍未知，不能作为目录守卫。7/7纯替身测试、工具/测试两项零警告/错误Release构建通过，完整独立审查无Critical/Important，两项文档/计数问题已校正。

新单次脚本保存stdout/stderr原始.bin及明确UTF8派生文本，只观察本次准确instance并清理，无等待/GC样本、ETL回放、Blender或硬件。29项运行输入已固定，238项历史保护记录和17项源码/产物摘要一致。当前未执行真实COM/WPR、PowerShell语法解析或UAC，没有新实机许可；下一步按完整清单申请一次无负载短诊断。100ms/85°C、50ms、四预热三计分与CPU正式扫描Unavailable不变，122ms原因仍未定位。

[准备、限制与运行清单](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；新工具位于.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/。

以下保留此前记录。

## WPR 临时目录差异：离线调查已缩小范围（2026-11-26）

完整目录进入标准ArgumentList；本工程未发现引号拼接、空格分割或正则截短。两次返回均止于首个中文字符前。旧PowerShell7.4+原生stdout直接重定向的契约、已核对程序身份和同一短路径，削弱了新StreamReader独自造成此现象的解释。本机WPR的Temp Folder格式串经窄字符vfprintf输出，是优先验证的字符转换线索；现场locale、内部目录值和物理写入位置仍未知，不能认定只是显示问题。

本次脚本静态调查已独立完成；主线程补充官方文档、匹配运行时源码和WPR文件字节证据，综合结论已通过独立定向复核，未发现需要修正的问题；这不代表故障已定位或修复。下一步先离线准备按准确instance读取WPR内部临时目录的最小检查，并保留原始输出字节；须先核清getter是否读取目标持久状态，再准备执行清单另批。当前没有实施改动或新的运行许可。

本轮仅文件/公开资料核对与文档更新，没有启动本机程序、构建/测试、WPR、QUERY、ETL重放、Blender、硬件或UAC。原脚本与实机证据保留；100ms/85°C、50ms目标、四预热三计分和CPU正式扫描Unavailable不变，122ms根因仍未定位。[调查结论与证据](.tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-audit/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本轮调查在temporary-directory-audit/。

以下保留此前阶段记录，当前范围以上述说明为准。

## 工程运行时调度检查结果：时钟通过，等待样本未执行（2026-11-26）

本次获准的一次无Blender、无硬件管理员诊断已经结束，许可已消费，没有自动重跑。工程.NET10.0.15成功读回本次系统/CLR两条会话的QPC时钟；WPR返回的Temp Folder仍仅到工程父目录，与指定临时目录不一致，因此按约定跳过15次等待及受控GC样本。真实写入位置和目录差异原因尚未证明，完整调度关联未验收。

本次会话stop成功、停止后状态明确未记录；ETL已导出15256条记录，文件摘要和计数一致，所存丢失报告为0。39项获准输入、162项历史证据核对未变。主线程核验及独立结果复核已完成，未发现重要问题；导出文字提示的中文路径乱码已如实注明，结构化参数与文件摘要正确。本轮未运行Blender或硬件，也未重复构建/测试。

下一步先离线查清WPR临时目录参数与返回语义，再决定后续验证。122ms根因仍未定位；100ms/85°C、50ms目标、四预热三计分和CPU正式扫描Unavailable不变。当前没有下一次实机许可。[本次结果、限制和证据](.tools/blender/scheduler-diagnostics-2026-11-26/runtime-check/runs/check-6f2117c621f44b3bb6e4afe8d029ac14/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划；本次材料在runtime-check/runs/。

以下保留运行前及更早的历史记录，许可和执行状态以上述结果为准。

## 工程运行时调度工具链检查（离线准备与审查完成，2026-11-26）

已复用已有等待样本、WPR配置、只读时钟查询器和TraceEvent导出器，准备工程.NET10.0.15下的一次无Blender、无硬件检查。新增薄入口3/3纯替身测试通过，工具和测试两个Release构建均0警告/0错误。完整独立审查发现的1项请求器日志/子进程收尾问题已修正并通过定向复审，当前无未关闭的实现问题。

单次脚本使用唯一instance、准确返回的两条会话名称和只读QUERY；查询/时钟或临时目录不匹配时跳过样本，保留证据并清理本次已启动会话。39项运行输入、18项新源码/产物及162项历史证据已核对；本轮没有PowerShell/WPR、真实QUERY/等待/GC、新ETL回放、Blender、硬件或UAC。PowerShell实际语法解析及现场行为仍未执行，未来请求器会在UAC前先解析脚本。

当前没有新实机许可或启动标记；下一步申请一次按[完整清单](.tools/blender/scheduler-diagnostics-2026-11-26/runtime-check/runs/check-6f2117c621f44b3bb6e4afe8d029ac14/run-disclosure.md)执行的无负载管理员诊断，包含已披露的Windows系统记录可能性。122ms根因未定位，100ms/85°C、四预热三计分和正式CPU扫描Unavailable不变。已有454/454是上轮产品离线结果，本轮未重复运行。[最终核验](.superpowers/sdd/2026-11-26-runtime-scheduler-check/controller-verification.json)。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划；新工具位于.tools/blender/scheduler-diagnostics-2026-11-26/runtime-check/。以下保留此前记录。

## 等待身份与会话时钟记录（离线实现与审查已完成，2026-11-26）

已补齐采集进程/runtime/单调时钟来源、每轮专用安全线程OS TID，以及实际WaitOne整数参数、调用前后时间、返回值和异常。未调用、提前取消、返回后取消分别保留真实空值/调用事实；manifest和结束后文本日志同步输出。

新增诊断专用 --query-etw-session-clocks 入口：按调用者提供的两条准确会话名只读QUERY，记录时钟原始值、身份、返回码和查询边界；失败缓冲区不解码，未知或非QPC不算通过，不自动重试或控制会话。后续包装器仍需提供刚启动的拥有会话名；查询工具本身不证明会话归属，也不代表现场返回能力已验证。

新增16项离线用例，最终完整套件454/454（69项Blender、9项ETW查询），Tests/CpuCalibration两个Release构建均0警告/0错误。两项任务及最终整体独立审查均通过，未发现需修正的实现问题。未运行真实会话查询、WPR、新ETL回放、Blender、硬件、负载或UAC。100ms/85°C、50ms目标、四预热三计分和CPU正式扫描Unavailable不变，122ms根因仍未定位。

执行偏差：Task1代理读取简报前有一次未经当次批准的工作区外cmd只读尝试，格式错误退出1；其后停止shell，构建/测试只用工程内dotnet。附带系统写入未审计，详情见实施记录。

[计划与当前进度](docs/superpowers/plans/2026-11-26-blender-wait-identity-clock.md) · [源码/产物/历史核验](.tools/build-environment/logs/blender-wait-identity-clock-2026-11-26/controller/verification.json) · [最终独立审查](.superpowers/sdd/2026-11-26-blender-wait-identity-clock/final-review.md) · [执行记录](.superpowers/sdd/2026-11-26-blender-wait-identity-clock/task-1-report.md)。下一步准备工程运行时的无Blender、无硬件工具链检查清单，核实真实查询和记录关联；执行前仍需披露并另行批准。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。以下保留本轮之前记录。

## 调度日志语义复核（2026-11-26）

第8组原始状态字节为7，库名Unknown与微软旧CSwitch文档的DeferredReady命名不同；不能据此认定日志损坏，也未证明v5完整语义，原0.018ms仍保留未知。第3组CPU标签差异在旧投影中同样存在，原因未定。合并文件明确为QPC，原两个采集会话仍缺实际时钟读回。

下一步是给正式采集器补齐OS线程身份、实际WaitOne整数参数及调用边界，并给诊断包装器准备按准确会话名只读查询时钟；先离线实现和验证，再披露并申请现场工具链检查。本轮仅文件/公开资料核查与文档更新，没有改代码或运行程序、构建/测试、WPR、Blender、硬件或UAC。100ms/85°C、四预热三计分与CPU正式扫描Unavailable不变；旧单次许可已消费。

[调查结论、原始字节及下一步记录要求](.tools/blender/scheduler-diagnostics-2026-11-26/event-semantics-audit/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。以下保留此前记录。

## TraceEvent 旧日志导出完成，关联部分通过（2026-11-26）

独立只读导出器固定TraceEvent4.0.2，11/11离线测试和两个零警告/错误Release构建完成。一次普通权限旧ETL回放退出0，170400条事件完整导出，原文件摘要未变；121份受保护历史文件、13份源码/已测试产物核对一致。没有新采集、Blender、硬件或管理员操作。

15组已知等待均对应唯一CLR起止及同一运行时实例；14组CSwitch/Ready顺序可连续分段，进一步核对CPU标签后13组一致。第3组CPU标签与切换时序有疑点，第8组0.018ms保留未知；原collector时钟来源未独立证明，不能称整个诊断链通过或122ms故障已解决。下一步先离线核清事件/时钟语义，并准备正式测温线程的OS线程编号及实际等待参数记录，再披露有目的的现场诊断。100ms/85°C、四预热三计分及正式CPU扫描Unavailable不变。

独立整体复核通过，无Critical/Important；一项已有文件越界测试的覆盖改进作为非阻塞待办保留。

[回放结果、逐段证据与限制](.tools/blender/scheduler-diagnostics-2026-11-26/traceevent-exporter/results/replay-589d68d067474b1cbf51076f38a4a710/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。以下保留历史记录。

## 调度 ETL 解码方案评估（2026-11-26）

已完成微软 TraceEvent/PerfView 4.0.2 源码对照，推荐 TraceEvent 加极小只读入口，直接处理保存的 ETL。专用模板与本次 CSwitch v5、Thread v3、CLR 等待载荷长度相符；库会修正部分线程身份，必须保留精确整数时间并区别原始头与解码字段。源码/长度核对不等于实际解码通过。

下一步准备固定包及依赖、只读导出器和完整运行清单，预期普通权限验证旧日志，无需重跑 Blender。本轮只研究文件和官方资料，没有下载工具包、实现、构建/测试、启动程序、提权或新采集。历史 122ms 延迟仍未定位，WPR 实际临时路径等缺口仍保留；100ms/85°C、四预热三计分与正式 CPU 扫描 Unavailable 不变。[结论与证据](.tools/blender/scheduler-diagnostics-2026-11-26/decoder-evaluation/README.md)。

综合报告独立定向复核完成，未发现需修正的问题；原始证据与受保护源码摘要核对未变。

工程为 WinUI 3/C# 性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划。以下保留此前阶段记录。

## 调度工具链预检结果：部分通过（2026-11-26）

本次获准的一次无Blender、无硬件管理员预检已经结束，许可已消费，没有自动重跑。WPR会话关闭，记录未报告事件丢失；两份XML和NDJSON各170400条。独立结果复核完成，未发现Critical/Important问题；一项XML换行归一化说明已补齐并由主线程用原始字节核验。15次已知等待均对应到同OS线程的CLR事件头，受控GC阶段可读；但57691条CSwitch v5和44条CLR等待载荷仍为二进制，Thread v3生命周期4240条解析错误，完整调度分析链未通过。

现有ETL已保留，下一步先评估成熟解码工具读取这份文件，解决Waiting/Ready/Running关联；不先重跑Blender。PowerShell运行时10.0.14不代表工程10.0.15验证，原采集器OS线程身份与精确请求值仍待处理。WPR临时目录显示只到工程父目录，实际路径行为未确认，不宣称工程外零写入。100ms/85°C、四预热三计分与正式CPU扫描Unavailable不变。[结果与核验](.tools/blender/scheduler-diagnostics-2026-11-26/README.md)。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。本轮运行已披露的预检及文件分析，未改产品/采集器源码，未提交或推送。

以下保留此前阶段记录。

## Blender 温控长等待调查（2026-11-26）

已复算末次正等待请求为28–42ms，记录的等待及恢复区间为122.3019ms，至少多出80.3019ms；这不是精确内核等待耗时。100ms来自2026-11-21的软件验收政策，未由本机最坏时序或完整热预算标定。Windows到期唤醒不保证线程立即运行，当前证据仍不足以区分等待、Ready排队、GC或DPC/ISR。

综合调查及独立复核已完成，未发现需修正的问题；这不代表延迟已定位或修复。现有100ms/85°C和七轮规则不变，正式CPU扫描仍Unavailable。下一步先准备系统调度诊断的采集与分析链，再披露并申请一次有目的的受控诊断；当前没有新的实机许可。本轮仅阅读源码/既有证据/官方资料、复算和更新文档，没有运行本机程序、构建/测试、硬件、负载或UAC。[详细结论与证据](.tools/blender/temperature-gap-investigation-2026-11-26/wait-contract-audit/README.md)。

工程为WinUI 3/C#性能测算伴随模块：src/产品，tests/离线测试，.tools/工具与证据，docs/设计计划。以下保留此前阶段记录。

## Blender 专用测温线程版实机结果（2026-11-26）

本次获准管理员采集于北京时间02:42:50.277–02:45:14.233结束，约143.956612秒。第1轮预热因温控检查间隔122.4376ms超过100ms停止；完整预热0、计分0、capture_incomplete、summary=null。2798/2798温度样本有效，首55°C、末50°C、最高63°C。等待开始至返回122.3019ms，DTS调用0.0462ms；专用普通优先级线程仍出现超限等待，底层原因未确定，不能由单次运行比较新旧方案好坏。

受控Job活动进程数记录均为0，DTS关闭成功、EMI无关闭错误；许可已消费，没有自动重跑。6份原始流和manifest/log摘要一致，23项获准输入与31份此前实机证据未变；独立证据复核通过，未发现问题。100ms/85°C与七轮规则未改，正式CPU扫描仍Unavailable。只读核对现有等待计算未主动请求超过50ms；记录区间包含等待前后处理及恢复，底层原因仍未知。下一步先离线审查100ms要求的依据和Windows等待机制，再决定改动；当前无新实机许可。[结果与时序分析](.tools/blender/results/blender-cpu-reference-f8d55fa98a524f81a5e7d570016cf577/README.md) · [授权与退出](.tools/blender/results/launch-ae623042c1834668915c2b647b2870cc/README.md)。

工程为WinUI 3/C#性能测算伴随模块；src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。以下保留此前阶段记录。

## Blender 专用测温线程（离线实现，2026-11-26）

每轮完整采集现由一个普通优先级专用线程执行：启动前/后检查、周期测温、失败时发起Job终止与本轮清理保持串行；外层等待线程退出后才关闭DTS/EMI或写证据。同步可取消等待沿用50ms目标节拍，合并漏拍并保留检查期间新到期拍；100ms检查/样本年龄、85°C停止线和四预热三计分不变。新文本日志使用“等待返回”，原始字段和取消时空值语义保留。

新增10项离线用例；最终438/438（62项Blender），Tests/CpuCalibration两项Release构建均0警告/0错误。主线程复核源码/产物匹配，31份实机证据、7份旧产物和5份外围接口文件未变。任务与最终整体独立审查均通过，未发现需修正的问题。该版本尚未实机验证，不能据模拟测试认定上次延迟已经修复；正式CPU扫描仍为Unavailable。

本轮仅运行工程内dotnet的离线构建/替身测试，未启动Blender、负载、硬件或管理员进程；未提交/推送。新版[一次实机运行清单](.tools/blender/dedicated-worker-run-disclosure-2026-11-26.md)与[启动脚本/输入记录](.tools/blender/results/launch-ae623042c1834668915c2b647b2870cc/README.md)已准备，20项输入和两脚本核对一致；准备材料已通过独立复核，未发现问题，尚无新许可，未启动PowerShell/UAC或真实采集。拟沿用用户提供的“办公”标签，完整四预热三计分约20–25分钟（可能更长或提前保护停止）；审批前只做文件准备。[实施计划](docs/superpowers/plans/2026-11-26-blender-dedicated-safety-worker.md) · [核验记录](.tools/build-environment/logs/blender-dedicated-safety-worker-2026-11-26/controller/verification.json) · [最终审查](.superpowers/sdd/2026-11-26-blender-dedicated-safety-worker/final-review.md)。

工程为WinUI 3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。

以下保留此前阶段记录。

## Blender 测温等待策略离线评估（2026-11-26）

已完成源码、本地 .NET API 说明和独立审查。推荐候选是每轮由一个普通优先级专用线程同步执行完整 RunSuite，使用可取消的同步等待；启动前/后检查、测温、失败时发起 Job 终止和 finally 保持同一执行流。外层确认线程退出后才能关闭 DTS/EMI 或写证据。50ms 目标节拍的起点、漏拍合并及读取在途取消的验收已明确。

该方案可移除逐次测温对异步计时/续体恢复的依赖，但尚未实施或证明能改善本机延迟，也没有确定上次空档的底层原因。100ms/85°C、四轮预热/三轮计分不变，CPU 正式扫描仍为 Unavailable；本轮仅文件阅读与文档更新，没有运行程序、构建/测试、硬件或新实机采集。下一步是按此边界做离线实现和模拟测试，再准备另行授权的实机验证。[方案与验收](.tools/blender/temperature-gap-investigation-2026-11-26/wait-strategy-review.md) · [独立审查](.tools/blender/temperature-gap-investigation-2026-11-26/wait-strategy-independent-review.md)。

工程为 WinUI 3/C# 性能测算伴随模块：src/ 为产品，tests/ 为离线测试，.tools/ 为工具与证据，docs/ 为设计计划。

以下保留此前阶段记录。

## Blender 等待记录版实机结果（2026-11-26）

本次获准管理员采集于北京时间01:12:34.420–01:21:58.314结束，约563.894秒；3轮预热完成，第4轮检查间隔超限停止，计分0，capture_incomplete、summary=null。温度11164/11164有效，首条54°C、最高60°C、末条35°C；所有受控Job活动进程记录为0，DTS关闭成功、EMI无关闭错误。许可已消费，没有自动重跑。

新增记录确认触发时实际间隔103.0994ms，其中等待开始到await返回为103.0112ms，当前DTS调用0.0296ms、样本年龄0.0304ms。长空档位于等待/续体恢复区间，不能据此区分定时器、线程池、GC或Windows调度。11164条时序与读数/文本对应，12份raw streams及manifest/log摘要一致，20项获准输入未变；独立复核通过，未发现需修正的问题；31份受保护原始证据核对未变。

100ms/85°C与七轮规则未改，正式CPU扫描仍为Unavailable。下一步先离线评估怎样让温控检查更及时地恢复，再确定最小改动；没有新的实机许可。[本次结果](.tools/blender/results/blender-cpu-reference-234036ae1657419fb7cfd258e58cc87d/README.md) · [时序分解](.tools/blender/results/blender-cpu-reference-234036ae1657419fb7cfd258e58cc87d/timing-analysis.json) · [授权与退出](.tools/blender/results/launch-8a6c1db51a034858915030623d6bb452/README.md)。

本轮仅执行获准的单次实机采集并审查/同步证据，没有修改产品或采集器源码、构建或离线测试，也未提交/推送。工程为WinUI3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。

以下为此前阶段记录。

## Blender 温控等待记录（离线实现，2026-11-26）

已补齐等待开始、await返回及实际安全判定now的单调时间记录，并按1起始温度索引关联原始读数。初始/启动后检查没有等待时字段为空；取消等待或供电失败未到达的阶段也为空。原始记录保存在manifest，文本日志在采集结束后显示对应序号、时间和时钟频率。await返回是续体观察时间，不代表定时器真实触发点。

新增5项离线用例，覆盖实际挂起后正常周期再等待130ms、快速DTS读取下100ms允许/101ms拒绝（含读取与判定开销）、失败记录及JSON/文本输出。完整离线套件428/428（52项Blender），Tests/CpuCalibration两项Release构建均0警告/0错误；任务与最终独立审查均通过。100ms/85°C规则、四轮预热/三轮计分不变，未运行新实机负载或硬件，正式CPU扫描仍为Unavailable。

这一步补齐诊断证据，尚未定位或修复上次实机延迟，也未完成七轮验证。新的实机运行仍需披露并单独授权。[实施计划](docs/superpowers/plans/2026-11-26-blender-temperature-wait-timing.md) · [核验记录](.tools/build-environment/logs/blender-temperature-wait-timing-2026-11-26/controller/verification.json) · [调查与记录说明](.tools/blender/temperature-gap-investigation-2026-11-26/README.md)。

执行偏差：实施代理在读取专用约束前作了4次未经本轮批准的显式PowerShell只读调用，随后停止该路径；附带系统写入未审计，见[记录](.superpowers/sdd/2026-11-26-blender-temperature-wait-timing/execution-deviation.md)。工程为WinUI 3/C#性能测算伴随模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计计划。

以下为此前阶段记录。

## Blender 修复版实机结果：测温间隔保护停止

本次获准管理员运行约6分24秒，完成2轮预热，第三轮因温控检查间隔超限停止；计分0，capture_incomplete、summary=null。5.2.0 LTS实际JSON已成功解析。7430/7430条温度样本有效，首条49°C、最高59°C；最后两次读取起点差130.311ms，末次调用0.030ms、读数36°C。精确判定now未单独留档，延迟来源尚未确定。受控Job活动进程数归零，DTS/EMI清理无错误；10份原始流及统计经两方复核一致，15项获准输入摘要未变。许可已消费，没有自动重跑。

[本次结果与证据](.tools/blender/results/blender-cpu-reference-651f0ba8aac6417194505827ba9bdec2/README.md) · [授权与退出](.tools/blender/results/launch-6101aa1988354de3a5021544f933d831/README.md)。下一步离线审查测温调度与诊断，保留现有100ms检查要求和85°C停止线；完整七轮及重复性未验证，正式CPU扫描仍为Unavailable。本轮未改源码、构建/测试、提交或推送。工程为WinUI 3/C#性能测算伴随模块：src/为产品，tests/为离线用例，.tools/为工具与证据，docs/为设计计划。

## Blender 短路径实机结果与版本兼容修复（2026-11-25）

本次获准的管理员运行于北京时间 23:17:47.473–23:20:56.615 完成，约 189.142 秒。三个 CPU 场景已渲染并返回真实 JSON，官方 CLI 退出 0；采集器因实际版本为 5.2.0 LTS 而拒绝结果并退出 1。完整预热接受 0、计分 0、summary=null；单次许可已消费，没有自动重跑。版本兼容的最小离线修复已完成，真实 JSON 回放通过，423/423 离线测试及两项零警告/错误构建通过；任务与整体独立复审均通过。

温度 3,669/3,669 有效，首条 40°C、最高 48°C；整轮 EMI 平均约 14.770 W（包含加载和内部预热，不是仅渲染功耗）。受控活动进程记录归零，DTS/EMI 关闭无报错；六份原始流和 manifest/log 摘要经两方复核一致。官方 CLI 每场景另有内部预热，因此七轮为 21 条场景结果加内部预热，实际耗时超过 10.5 分钟。正式 CPU 扫描仍为 Unavailable。

[本次结果与边界](.tools/blender/results/blender-cpu-reference-2ac1527bae5a4fca85967db493a8e012/README.md) · [离线修复计划](docs/superpowers/plans/2026-11-25-blender-lts-result-version.md) · [下一次完整运行清单](.tools/blender/lts-result-run-disclosure-2026-11-25.md)（本次已获准；执行状态见顶部）。工程为 WinUI 3/C# 性能测算伴随模块；src/ 为产品、tests/ 为离线测试、.tools/ 为工具和证据、docs/ 为设计计划。

## Blender 短运行目录修复（离线完成，2026-11-25）

运行、缓存和新结果统一使用工程内 `.tools/blender/`，新结果位于 `.tools/blender/results/`；校准项目仍在原 cpu-calibration 目录。旧包、历史日志和 `.tools/b52` 副本保留。只改变路径与相关断言，温控、四轮预热/三轮计分、重解析保护、固定包校验和证据写入规则不变。

已复制并逐字节核对 6,686 个文件、1,583,934,694 字节。112 个已知程序集依赖路径最长由 275 缩为 221 字符；整个包仍有 45 条其他路径至少 260、最长 306，不能据此保证完整渲染通过。离线测试 **422/422**（46 项 Blender 用例），两项 Release 构建均为 0 警告/0 错误；主线程核对源码/产物及 17 个受保护历史文件摘要一致，任务复审和最终整体复审均通过，未发现新增问题。

上述离线路径修复阶段没有启动真实 Blender/launcher、硬件采集、提权或联网，也没有提交/推送。其后新清单已获准执行一次，真实结果和本次许可已消费状态见顶部。正式 CPU 扫描仍为 `Unavailable`。

[新运行目录](.tools/blender/README.md) · [实施计划](docs/superpowers/plans/2026-11-25-blender-short-runtime-path.md) · [验证](.tools/build-environment/logs/blender-short-runtime-path-2026-11-25/controller/verification.json) · [下一次运行清单](.tools/blender/short-path-run-disclosure-2026-11-25.md)

[最终独立复审](.superpowers/sdd/2026-11-25-blender-short-runtime-path/final-review.md)

以下为此前阶段记录，当前代码与许可状态以上述说明为准。

## Blender 短路径版本检查通过（2026-11-25）

另行获准的一次普通权限 .tools/b52/blender.exe --version 于北京时间 22:41:30.777–22:41:31.587 完成，约 0.811 秒，退出 0，正常输出 Blender 5.2.0 LTS；stdout 1365 字节、stderr 为空，未超时或重跑。许可已消费，未提权、渲染或调用项目硬件采集器。

原深目录版本检查以 STATUS_NAME_TOO_LONG 失败；完整短副本 6,525 个文件、944,682,178 字节已逐文件核对一致，本次 EXE 摘要复核一致。两次记录的参数、工作目录和四个重定向环境变量相同；完整继承环境未入档。缩短目录后版本入口可启动，支持路径过深是该启动失败的原因；具体失败加载步骤及完整跑分尚未验证。独立复核未发现记录问题，见[结果与对照证据](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/results/startup-short-version-143f353b67e243eabf1f3ccf5073c6d2/README.md)。

下一步修正独立跑分工具的运行/缓存路径并做离线回归，再披露和申请新的完整实机运行。当前未改产品或校准器源码，未运行构建/测试、提交或推送；正式 CPU 扫描仍为 Unavailable。

工程为 WinUI 3/C# 性能测算伴随模块：src/ 为产品，tests/ 为离线用例，.tools/ 为校准工具与证据（.tools/b52/ 为本次已验证版本入口的短路径副本），docs/ 为设计计划。

## Blender 详细日志版实机尝试（首轮未返回结果，2026-11-25）

获准的一次管理员诊断于北京时间 22:24:37.700–22:24:57.196 完成，约 19.496 秒，退出 1。依赖准备成功，但 monster 首轮预热仍未收到 Benchmark JSON；完整预热/计分均为 0，summary=null。详细日志已保存实际路径和参数，stdout 为空、无 Blender 自身输出，原生退出码及根因仍未知。103/103 温度样本有效，首条 38°C、最高 42°C；受控活动进程数归零，DTS/EMI 清理无错误。

许可已消费，没有重跑；档位标签为用户提供的“办公”。原始文件与摘要独立复核一致，直接依赖文件离线检查未发现明显缺失；下一步建议普通权限 `blender.exe --version` 获取原生退出码，该检查随后已另行获准执行，结果与新检查状态见顶部。正式 CPU 扫描仍为 `Unavailable`。见[本次结果与日志](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/results/blender-cpu-reference-3616de77ca5f4de1b1f899b5bee63333/README.md)。本轮未改产品代码、构建或重跑离线测试。

工程为 WinUI 3/C# 性能测算伴随模块：`src/` 为产品，`tests/` 为离线用例，`.tools/` 为校准器与证据，`docs/` 为设计计划。

## Blender 详细日志补充（离线完成，2026-11-25）

现有 benchmark 命令已追加 `--verbosity 3`，请求官方启动器把 Blender 自身输出写入每轮独立的 `stderr.txt`，JSON 仍单独保存。非零退出的模拟用例验证原文、文件大小/SHA-256、未完成状态和无成绩摘要；失败后不自动重跑。温控和七轮流程不变。

本轮离线测试 **421/421**（含 45 项 Blender 用例），两项 Release 构建均为 0 警告/0 错误；独立复审未发现问题。旧工具、DLL、两次实机 manifest 与执行标记共 9 项摘要不变，6 份原始流仍匹配旧 manifest。未启动真实 Blender、硬件采集或提权；此前启动失败的原因尚未查明，正式 CPU 扫描仍为 `Unavailable`。见[本轮验证](.tools/build-environment/logs/blender-verbose-diagnostics-2026-11-25/controller/verification.json)、[独立复审](.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/verbose-diagnostics/independent-review.md)和[下一次运行清单](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/verbose-run-disclosure-2026-11-25.md)；其后该清单已获准执行一次，结果和当前许可状态见顶部。

执行偏差：子代理首次读取需求误用默认 PowerShell；命令仅请求读文件，系统附带写入未审计。已纠正并记录于[实施报告](.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/verbose-diagnostics/implementation-report.md)。

工程为 WinUI 3/C# 性能测算伴随模块：`src/` 为产品，`tests/` 为离线用例，`.tools/` 为校准器与证据，`docs/` 为设计计划。

## Blender 修复后管理员尝试（首轮未返回结果，2026-11-25）

用户在新版清单披露后允许一次管理员运行及 Windows 可能的工程外系统记录，档位标签为“办公”（用户提供、未经独立验证）。北京时间 22:00:50.364–22:01:01.545 采集约 11.181 秒后退出 1；启动器通过准备阶段，Blender/三个场景均被识别为本地可用。

官方 CLI 在 monster 首轮预热报错 `Did not receive Benchmark JSON Data`，stdout 为空；完整预热 0、计分 0、summary=null。76/76 温度样本有效，第一条 51°C、最高 58°C，未触发 85°C 停止线；受控 Job 内活动进程数归零、DTS 关闭成功、EMI 无关闭异常。根因尚不明确，也未证明完成有效渲染。

原始日志和摘要已独立复核并保留。许可已消费，没有自动重跑；随后已完成详细日志机制核对与离线补充，当前状态见顶部。正式 CPU 扫描仍为 Unavailable。本轮未改源码或重跑构建/离线测试。见[本次结果与证据](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/results/blender-cpu-reference-58a9de200d8d40cca6372c80e31f036d/README.md)。

## Blender 启动缓存修复（离线完成，2026-11-25）

- 已修复启动器准备顺序：先校验工程内保存的 CLI 3.3.0 ZIP，再比对/复用 EXE 与配套文件；有效缓存不请求启动器 ZIP。损坏缓存或路径异常报错并保留，缺少 ZIP 才进入原官方 HTTPS 分支。Capture/Entry 的错误保留完整异常链和堆栈，并写入 manifest 与文本日志。后续官方 CLI 的 Blender/场景检查仍可能联网，旧 SSL 底层原因未查明。
- 新增 7 项回归均有修复前失败、修复后通过的记录；主线程最终完整离线套件为 421/421（含 45 项 Blender 用例），CpuCalibration 与 Tests 两项 Release 构建均为 0 警告/0 错误。独立复审未发现 Critical/Important 问题；一项目录占位测试的异常断言改进记为后续待办，不影响当前实现。该离线修复阶段未联网、启动 Blender、提权或访问硬件；其后管理员尝试见顶部，单次实机许可已消费，正式 CPU 扫描仍为 Unavailable。 见[验证记录](.tools/build-environment/logs/blender-cache-repair-2026-11-25/controller/verification.json)和[下次运行清单](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/retry-run-disclosure-2026-11-25.md)。
- 工程为 WinUI 3/C# 性能测算伴随模块：src/ 为产品，tests/ 为离线用例，.tools/ 为校准器及证据，docs/ 为设计和计划。

## Blender Open Data CPU 参考基准（首次运行因连接失败中止，2026-11-25）

- 用户已明确允许一次管理员跑分及可能的 Windows 系统记录，档位标签为“办公”（用户提供，未经独立验证）。本次于北京时间 2026-11-25 21:32:08–21:32:09 启动并退出 1：CPU 身份与交流供电检查完成，但在重新下载官方启动器 ZIP 时出现 SSL 连接错误，尚未启动 launcher/Blender 子进程、打开 DTS/EMI 或运行负载。预热和计分均为 0，结果为 capture_incomplete、summary=null；这次许可已消费，没有自动重跑。 原始记录与离线定位见[本次结果](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/results/blender-cpu-reference-2da4185d6a7643d4a8173fefe0660bfb/README.md)。

- 首次真实运行的程序、参数、输入输出、管理员权限、EMI/DTS 只读范围及可能的 Windows 系统记录已整理为[运行清单](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/first-run-disclosure-2026-11-25.md)，本次许可已执行，用户档位为“办公”；再次运行需新的明确许可。运行前直接比对确认现有启动器与官方 ZIP 条目逐字节一致，并匹配官方元数据；旧记录的 EXE 摘要字段有误，已补[身份更正](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/launcher-identity-correction-2026-11-25.json)，原始 JSON 保留。

- 此前普通权限依赖准备已完成：CLI 3.3.0 已识别 Blender 5.2.0 和 monster/junkshop/classroom 三个固定场景。四个压缩包均匹配官方大小/SHA-256；Blender 的 6,525 个解压文件已逐项比对，配套脚本 3.1.2 已下载。三个场景已使用获准的 Windows tar.exe 完成解压，共 135 个文件、610,904,619 字节，条目类型、路径和长度与归档清单一致；官方启动器退出 0，确认三个场景均在本地可用，没有重新下载。该依赖准备阶段没有运行 Blender 渲染、读取硬件或提权；后续管理员尝试见顶部，正式 CPU 扫描仍为 `Unavailable`。 见[本次准备记录](.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/preparation/prepare-2026-11-25T12-41-57-126Z-85df8f6b/README.md)。

- 用户已批准离线设计；实施计划见 `docs/superpowers/plans/2026-11-25-blender-cpu-reference-benchmark.md`。独立校准 CLI 入口、manifest 与日志 writer 已实现。方案固定 Blender Open Data Windows CLI 3.3.0、Blender 5.2.0 LTS、`monster`/`junkshop`/`classroom` 三场景和 CPU 模式；四轮预热、三轮计分，结果只保存在工程内、不上传。
- 用户指定采用的两份最新自有持续采集均完整完成 13 窗，最高 68°C；各自计分窗波动约 2.09%/3.91%，两次均值相差约 3.63%。较早办公模式约 19% 的记录按用户要求排除。新日志没有记录性能档位，不能推断档位相同。
- DTS 温度采集通过现有只读 PawnIO 路径读取 MSR `0x1A2`（温度目标）和 `0x1B1`（封装热状态）；禁止 MSR 写入或控制，也禁止 PL/EC 操作、官方服务控制、切换性能档位、登录或上传，且不接入产品测算流程。批准设计/计划不等于真实运行授权。每次真实运行前，必须先告知用户 UAC 中的完整程序路径、CLI/Blender 工具路径、参数、输入、缓存/结果/日志位置、管理员权限、已知工作区外写入和这两项确切只读 MSR 读取，再取得本次单独明确授权。
- 修复后已完成一次获准管理员尝试：依赖准备成功，但首轮预热没有收到 Blender 结果；5.2.0 CLI 的实际 JSON 形状仍待取得有效输出后核实。入口只接受精确命令参数，并在 launcher 初始化/下载和任何子进程前检查工程缓存根及重定向 `LOCALAPPDATA/blender-benchmark-launcher/blender-versions` 的重解析链；成功 manifest 记录固定的 launcher `launcherUrl`。结果与 raw streams 限定在工程内，记录档位标签时标明用户提供、未经独立验证；缺少 raw streams 或证据写入失败时不保留最终成绩摘要。官方查询地址只作为人工比较数据，不上传、不登录、不切档、不访问 PL/EC 控制或官方服务。外部基准分数与自有 SHA-256 吞吐率不可直接比较，正式 CPU 测算继续为 `Unavailable`。
- 此次缓存复用修复前的独立复审确认缓存重解析检查位于下载器或子进程启动前，manifest 会记录固定 `launcherUrl`，没有发现新问题。重新执行的两项 Release 构建均为 0 警告/0 错误，完整离线测试为 **414/414**（含 38 项 Blender 用例）；最新证据见[验证记录](.tools/build-environment/logs/blender-cpu-reference-2026-11-25/controller-final-delivery/verification.json)。上述离线验证阶段未启动 Blender、访问硬件或运行 CPU 负载；后续尝试见顶部，5.2.0 渲染时的实际 JSON、额外缓存写入和 Windows 进程树行为仍待单独批准后的真实核验，正式 CPU 扫描仍为 `Unavailable`。

## CPU 持续测量评估器（离线，2026-11-25）

- 已在 `src/PerformanceTuner.Core/CpuSustainedMeasurement.cs` 实现纯离线评估器，合成数据测试位于 `tests/PerformanceTuner.Core.Tests/CpuSustainedMeasurementTests.cs`。规则要求 4–10 个连续 30 秒预热窗口，末尾 3 窗稳定后再检查 3 个连续 30 秒计分窗。初始判据为功耗波动 `max(2 W, 平均值的 5%)`、成绩 5%、平均温度 2°C；最高温度达到 85°C 时返回安全停止且不提供成绩摘要。
- 这些阈值仍待本机持续负载校准。评估器未接入生产流程；现有约 1 秒 CPU 短测和 UI 保持不变。本轮只运行工程内合成数据离线测试，没有访问本机硬件、启动负载或操作服务。APERF/MPERF 同窗契约和 `ActualAverageClockMHz` 门槛未改，CPU 正式扫描仍为 `Unavailable`。
- 规则和边界见[持续测量设计](docs/superpowers/specs/2026-11-25-cpu-sustained-measurement-design.md)和[实施计划](docs/superpowers/plans/2026-11-25-cpu-sustained-measurement.md)。

## CPU 持续窗口原始采集入口（早期采集记录，2026-11-25；后续状态见本文顶部）

- 独立校准工具新增精确开关 `--capture-sustained-cpu`：按 10 个目标 30 秒预热窗和 3 个目标 30 秒计分窗采集；每窗保留真实起止时间/时长、完成摘要数、EMI 能量原始起止帧、DTS 温度读数和最高温度。窗口计时与 EMI 帧调用边界分开记录，不是原子同一时间边界。它不调用持续测量评估器、不计算“稳定通过”，也不进入产品扫描、推荐或 UI。原 `--run-short-cpu` 路径与 JSON 结构保持不变。
- 复用已验证主机检查、交流供电、封装 DTS 目标 100°C、启动温度不高于 80°C、85°C 停止线以及 100 ms 温度有效期/检查间隔/单批上限。达到停止条件后只停止后续负载；这些是合作式停止，不能保证传感器发现时温度尚未越过限值。
- 执行需管理员权限；UAC 中启动程序是工程内 `.tools/dotnet/dotnet.exe`，输入 DLL 也在工程目录。独占创建结果于 `.tools/main-measurement-2026-11-20/cpu-calibration/cpu-sustained-capture-{GUID}.json`。390 秒是 13 个窗口的目标负载时间总和；整次运行还会包含采样、批次收尾和清理时间。日志与测试输出留在工程目录。
- 独立工具 Release 构建为 0 警告/0 错误，纯离线测试为 376/376；本轮审阅日志测试使用合成完整/超温中止 trace 和工程内临时目录，没有访问硬件或启动负载。首轮持续采集已完成；用户批准的复测于 2026-11-25 09:54:07 +08 启动，起始温度 67°C，在首个预热窗中约 1.52 秒内升至读数 86°C 后按 85°C 停止线中止；810 次 DTS 样本有效，未进入计分窗，不能形成成绩或重复性结论。原始结果保留在 `.tools/main-measurement-2026-11-20/cpu-calibration/cpu-sustained-capture-a90f24f433804c70aaf065331989bd26.json`，SHA-256 为 `19945ECA9572609EB178FE30F4D16BC24FF0FD9662955AB820AC21F738B1B42C`。没有改温度线、参数、档位或服务；当时尚未开始第二次复测，后续两份指定记录见本文顶部。持续稳定阈值仍未校准，CPU 正式扫描继续为 `Unavailable`。方案见[设计](docs/superpowers/specs/2026-11-25-cpu-sustained-capture-design.md)、[实施计划](docs/superpowers/plans/2026-11-25-cpu-sustained-capture.md)、[工具说明](.tools/main-measurement-2026-11-20/cpu-calibration/README.md)和[复测记录](.tools/main-measurement-2026-11-20/cpu-calibration/cpu-sustained-retest-analysis-2026-11-25.md)。

## CPU 持续采集审阅日志（已实现，2026-11-25）

- `--capture-sustained-cpu` 每次采集结束后先关闭原始 JSON，再在同目录用同一 GUID 的文件名独占创建 UTF-8 `.log` 摘要。日志含采集状态、UTC 起止/耗时、主机/温度/EMI 初始化状态、初温与最高温、逐个预热/计分窗的实际时长、完整批次、摘要数和吞吐率、封装平均功耗与有效温度统计、错误，以及 JSON 的字节数和流式 SHA-256。中止窗明确标为未完成且不计作成绩；不做稳定性判断或正式 CPU 成绩。
- `.log` 冲突或写入失败会打印错误，保留原始 JSON，且不改变采集状态或退出码；短测 `--run-short-cpu` 不生成日志，JSON 结构、持续负载、窗口、温控、EMI 和产品流程均未改变。完整验证与手动命令见[校准工具说明](.tools/main-measurement-2026-11-20/cpu-calibration/README.md)。用户手动复测前仍需确认温度状态安全；本轮没有启动真实负载或访问硬件。
- 持续采集由 CLI 专用 `CpuSustainedCaptureEntry.cs` 处理；App 链接的 `CpuCalibrationEntry.cs` 只保留短测路径，避免把持续采集类型带入 WinUI。校准工具、App、Tests Release 构建均为 0 警告/0 错误，离线测试 376/376；验证日志见 `.tools/build-environment/logs/cpu-sustained-review-log-2026-11-25/`。本轮没有运行真实负载或硬件探针。

## 当前系统驱动写处理器离线解码完成（2026-11-24）

- 当前系统驱动分发器将 `0x9C40A48C` 路由到 `[0x25B8,0x2819)` 写处理器。它构造 `ECRW` 请求，第二参数槽 4 字节中只显式初始化最低字节；当前 DSDT 的 `ECRW→MMRW` 只将该值的低 8 位写到 `APL1/APL2/APL4`，所以高 3 字节在已分析路径上不影响写值。驱动将负状态折叠为 `0xC000009A`，服务忽略 IOCTL 状态/输出且不做写后读回，CPU 功耗控制仍为 `Unavailable`。
- 一次获准的普通权限 Python 解码已生成 JSON/TXT。进程以退出码 1 结束，原因是写完文件后最终摘要打印引用未定义变量；独立核验确认 10 个函数、720 条指令完整且 JSON/TXT 相符。Python 在 C 盘，脚本、快照和结果都在工程目录。执行/分析见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/system-driver-write-audit-2026-11-24/`。这次许可已消费；今后任何新的工作区外程序启动前，仍需先说明程序路径、输入与输出位置并取得用户许可。

## CPU 只读测量主线状态（2026-11-24）

- 独立 CPU 短测诊断已有 EMI 封装能耗读取和 DTS 温度保护；功耗窗口对齐器有离线用例，但未接入正式生产流程。
- APERF/MPERF 保留逐逻辑处理器原始计数和调用时间界；探针记录两轮 APERF 起点与 MPERF 终点跨度，边界缺失时相应字段为空。42/42 项纯替身测试在本次硬件采样前通过，覆盖两类边界差异、长间隔、不完整边界及 JSON 序列化。用户另行批准的一次管理员只读采样于 2026-11-24 完成：12 个逻辑处理器的 48 次计数读取均成功，第一轮 APERF 起点/MPERF 终点跨度为 27.1166/27.0246 ms，第二轮为 0.6483/0.6400 ms；原始时间戳独立复算与 JSON 一致。两份样本的保守共同覆盖分别为 491.6558/501.0557 ms，但每核完整窗口跨度仍不一致，且没有在共同覆盖边界上读取计数，不能据此生成共同窗口频率或通过门槛；跨度变化原因未知，后台活动未测量。所用 `.tools/dotnet/dotnet.exe`、输入程序集和结果均在 D 盘工程目录，没有使用 C 盘 Python。无 skew 阈值或长间隔失败分类；尚无基于共同窗口硬件计数的聚合，CPU 纯计算器已离线实现但尚未接入生产测算。正式候选仍缺可比频率窗口及必需指标，生产控制、runner、恢复监护和可信存储保持不可用。详情见 [独立探针说明](.tools/main-measurement-2026-11-20/cpu-temperature/README.md)、[跟进采样分析](.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-followup-analysis-2026-11-24.md)、[窗口对照](.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-window-comparison-2026-11-24.md)、[离线设计](docs/superpowers/specs/2026-11-22-cpu-frequency-and-control-evidence-design.md)及[实施计划](docs/superpowers/plans/2026-11-24-aperf-mperf-window-quality.md)。
- Intel 手册离线核对确认 APERF/MPERF 的有效频率关系以 TSC 频率为参考，CPUID.16H 的规格频率不应作计数器换算输入；两份样本已有 CPUID.15H 的 806.4 MHz TSC 标度。`ActualAverageClockMHz` 的 CPU 规则已批准：按工作负载声明的处理器集合，对同窗 APERF/MPERF 增量以 `ΔMPERF` 加权；缺项、重复项或窗口不一致时，整体值留空。现有样本未在共同窗口端点采得计数，且重复性证据不足，因此产品频率字段仍为空，CPU 正式测算仍为 `Unavailable`。详情见 [频率参考审查](.tools/main-measurement-2026-11-20/cpu-temperature/cpu-frequency-reference-review-2026-11-24.md)与[就绪记录](docs/cpu-first-measurement-readiness-2026-11-22.md)。
- PawnIO 2.2.0 固定源码显示同一文件对象的 Execute 请求会在 VM `FAST_MUTEX` 下串行执行。12 处理器样本中的单次 MSR 调用平均约 0.0065 ms、最长约 0.0258 ms；11 月 22 日与 11 月 24 日两份顺序采样的第二轮 APERF 起点跨度分别为 124.4824 ms 和 0.6483 ms，原因未知。多 handle 要每个处理器独立 Open/Load/Close、固定线程亲和性、同步取消与全量清理，SDK 也未承诺并发线程安全。独立诊断只保留原始计数，无需按共同窗口聚合；正式频率字段有同窗要求，多句柄不能保证这一点，暂不做并行原型。详见 `.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-concurrency-review-2026-11-24.md` 和 `.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-multi-handle-feasibility-2026-11-24.md`。
- 2026-11-25 同窗采集离线审查：诊断探针依次读取各逻辑处理器的 APERF 和 MPERF，与短测计分分开。短测的 12 个并行任务没有声明逻辑处理器集合；已审阅的 PawnIO 接口也没有在计分两端同时取得各处理器计数的保证。保留严格同窗契约与 `ActualAverageClockMHz=null`，不加时间容差或插值；详见[同窗采集可行性评估](docs/superpowers/specs/2026-11-25-aperf-mperf-common-window-feasibility.md)。
- 2026-11-25 计分边界采集审查：当前短测的 12 个 `Parallel.For` lane 未绑定逻辑处理器；PawnIO/`RDMSR` 分别读取单个 APERF 或 MPERF，`KeIpiGenericCall` 只能同步广播回调，不能锁存硬件计数。已审阅的 Windows 软件接口都未证明计数值在相同 `scoreStart`/`scoreEnd` 端点取得，PerfLib 也未证明原始字段等价于 APERF/MPERF。严格契约与 `ActualAverageClockMHz=null` 保持；如果继续实现，需要硬件端点保证的新来源，或另行批准读取时差语义。详见[边界设计](docs/superpowers/specs/2026-11-25-aperf-mperf-boundary-capture-design.md)、[来源审查](docs/superpowers/specs/2026-11-25-aperf-mperf-source-audit.md)和[同窗评估](docs/superpowers/specs/2026-11-25-aperf-mperf-common-window-feasibility.md)。
- 2026-11-25 扩展来源排查仍未找到严格共同端点来源：Intel PMT 不保证样本同时更新/全局冻结，且没有本机 APERF/MPERF 映射；SoC Watch 报告由 APERF/MPERF 得出的 actual average frequency，但公开资料未说明精确边界或跨核同步；VTune CPU Frequency 按 APERF/MPERF 采样点计算，两者均未保证与计分端点重合；Intel PMU 全局冻结不控制 APERF/MPERF，直接清零是逐处理器寄存器写入，Linux `perf_event_open` 事件组只覆盖单 CPU；工作区现有 51 份 ACPI 反编译文本未出现 APERF/MPERF/APMT/PMT 标识符（固件候选表可能不完整）。不更改严格契约，`ActualAverageClockMHz` 继续为空。详见[扩展来源审查](docs/superpowers/specs/2026-11-25-aperf-mperf-source-audit.md)与[BIOS 离线目录说明](bios/README.md)。
- 2026-11-25 SoC Watch / VTune 采样区间语义复查：SoC Watch 将 P-state 采样驻留与基于 APERF/MPERF、按活动 C0 时间统计的 `Actual Avg` 区分；v2020.5 起频率报告按逻辑线程提供，但没有每线程端点时间、跨线程同步或计分边界误差上界。VTune `CPU Frequency` 是相邻 `clockcycles` 样本间的逐逻辑处理器平均频率，可控制采样与标记区段，却没有计分端点快照或最大采样间隔保证。两者可定义为独立工具区间/样本区间诊断值；当前严格 `ActualAverageClockMHz` 契约不变，字段继续留空。详见[语义复核](docs/superpowers/specs/2026-11-25-aperf-mperf-sampled-interval-semantics.md)。
- 已设计独立 APERF/MPERF 诊断记录格式，分别保存短测计分区间、工具整体采集区间、逐逻辑处理器读数区间和时钟来源；未知时间边界显式留空，不生成频率容差或代填产品字段。仅完成离线格式说明，未实现采集器或运行工具。见[记录格式设计](docs/superpowers/specs/2026-11-25-aperf-mperf-diagnostic-record-format.md)。
- SoC Watch 的[试采计划](docs/superpowers/plans/2026-11-25-socwatch-report-shape-trial.md)只看 10 秒 `hw-cpu-pstate` 报告里的逐线程频率和读数时间，不计分。命令模板跳过本次工具使用统计，报告和控制台日志指向 D 盘工程的新目录。尚未查找或启动工具；需核实版本、程序路径和参数，并说明管理员加载驱动、可能产生工程外日志等影响，取得本次许可后才能运行。

## `ActualAverageClockMHz` 字段契约与离线实现（2026-11-25）

- 源码审查确认该字段目前只有模型、候选资格检查、界面显示和报告序列化，没有生产频率计算入口；默认 `BenchmarkRunner` 不可用。当前 CPU 诊断仍只保留逐逻辑处理器 APERF/MPERF 原始值。
- [CPU 纯计算器](src/PerformanceTuner.Core/ActualClockAggregation.cs)已离线实现。工作负载声明处理器集合 `S`；每个成员必须恰好提供一对覆盖测量点完整计分窗口的有效增量，计算 `TSC_MHz × ΣΔAPERF_i / ΣΔMPERF_i`。缺项、重复、多余、无效或窗口起止点不匹配时，整体返回 `null`。
- 两份硬件样本均缺少共同窗口端点计数，不能靠插值补齐。计算器未接入生产采样、runner 或报告，不填充 `MeasurementPoint.ActualAverageClockMHz`；CPU 正式测算仍为 `Unavailable`。GPU 时间平均尚未实现，数据源更新时间含义、完整窗口覆盖与报告证据追溯仍待确定。见[字段契约](docs/superpowers/specs/2026-11-24-actual-average-clock-contract-design.md)与[实施计划](docs/superpowers/plans/2026-11-24-actual-average-clock-aggregation.md)。

## CPU PL 写路径、错误处理与恢复离线审查（2026-11-24）

- GCUService 固定副本将 PL1/PL2/PL4 单字节写到 `0x783`/`0x784`/`0x785`；服务侧忽略 `DeviceIoControl` 结果、返回长度和输出缓冲区，不做写后读回。锁不可得会跳过，异常被忽略；没有已证实的写前硬件快照、冲突检测或恢复路径。
- 当前系统快照的写处理器已另行解码，不能沿用旧副本结论。ACPI 返回缓冲处理 helper 的返回值未检查，负状态被统一映射为 `0xC000009A`；当前 DSDT 对 `ECRW` 第二参数只消费低 8 位，因此其余未初始化字节不影响此 AML 路径的目标值。服务侧仍不校验状态、返回长度或数据，也无写后读回；没有已证实的写前硬件快照、冲突检测或恢复路径。
- 详情见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-write-path-error-recovery-audit-2026-11-24.md`。本轮未运行宿主、服务、驱动、硬件或测试，CPU 控制保持 `Unavailable`。

## BIOS ACPI 表离线提取与反编译（2026-11-24）

- 用户指出工程内有 `bios/new.fd`。UEFIExtract NE A76 从 32 MiB 镜像中筛出 1 份 DSDT、47 份 SSDT；CPD 压缩分区有元数据警告，但候选表签名、声明长度、校验和及 SHA-256 均通过独立核验。Intel 官方 Windows ACPI 工具包 20260408 的包摘要匹配，已反编译 48 张 BIOS 候选表及当前系统 DSDT/首张 SSDT。
- 当前 DSDT 把 `0x783`/`0x784`/`0x785` 映射到 8 位 `APL1/APL2/APL4` 字段，ECRW/MMRW 写入原始字节而不换算；当前 DSDT 另有独立 `CPWR` PL1 区，未发现 APL 字段接入该区的静态链路。完整证据见 `bios/analysis-2026-11-24.md`。BIOS SSDT 是候选集，不等于当前加载集合。
- 本轮只做工程内静态处理和文档同步，没有执行 AML、访问宿主硬件、写入参数、切档或运行负载；未改产品代码或运行产品构建/测试。CPU 控制保持 `Unavailable`。

## 当前 DSDT 直接读取已完成（只读，2026-11-24）

- 用户明确允许一次管理员运行后，以 `C:\Program Files\PowerShell\7\pwsh.exe` 直接调用 Windows `GetSystemFirmwareTable` 读取 `ACPI/DSDT`，入口退出码 0；北京时间 06:28:50.814–06:28:50.885 返回 345,645 字节。
- 原始 DSDT SHA-256 为 `D4F26D480890F68893E440F9641638639C1C3D179FCFC7DF546BC61368DC33CF`，与工程内 11 月 9 日保存的历史 DSDT 一致；表头、长度与校验和独立复核通过。后续反编译确认三个地址对应 8 位 `APL1/APL2/APL4`，ECRW/MMRW 不做瓦数换算；物理单位、CPU 限功耗效果和其余 SSDT 的当前加载状态仍未知。
- 原始数据位于 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/current-dsdt-direct-read-2026-11-24/attempt-01/`，PowerShell 安装在 C 盘但结果写入工程 D 盘目录。本次无服务连接、EC/MSR 访问、AML 执行、切档或负载；一次性管理员许可已消费。CPU 功耗控制仍为 `Unavailable`。详见 `analysis-2026-11-24.md`。

## CPU PL 同时间窗关联采集已完成（只读，2026-11-24）

- 用户一次性明确许可后，以管理员权限运行 `C:\Program Files\PowerShell\7\pwsh.exe` 一次，退出码 0；北京时间 06:09:10.243–06:09:12.346，服务缓存 GETSTATUS → EC `0x783`/`0x784`/`0x785` → PawnIO MSR `0x606`/`0x610` 顺序采集，总窗口约 2.101 秒。
- 服务缓存 PL1/PL2/PL4 与 EC 候选字节均为 `80/80/165`；MSR `0x606` 功率单位为 `0.125 W`，`0x610` 的 PL1/PL2 为 `120/120 W`、均启用、锁定位为 0。`0x610` 不含 PL4。来源间数值不同不证明 EC 字节的瓦数映射或 CPU 限功耗效果，且读取不是原子快照。
- 探针输出及缓存定向到工程目录快照及 `runtime/`。官方服务可能把连接日志写到自身位置，具体路径未核实；用户明确允许了本次可能的工程外连接日志。PowerShell 程序位于 C 盘不代表探针输出写入 C 盘。
- 原始结果 SHA-256 为 `86E21C1FED91A1428FB33309300E7B319183FD36DAE0ED10A019FB7E64FBE197`；读数及边界见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/same-window-pl-readback-2026-11-24/README.md`、`analysis-2026-11-24.md` 和原始 JSON。结果固定 `cpuLimitVerified=false`、`unitMappingVerified=false`、`writable=false`，CPU 功耗控制仍为 `Unavailable`；本次一次性许可已消费，不得自动重跑。离线替身 15/15 为准备阶段记录，本轮未重跑产品构建/测试。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 是产品代码，`tests/` 是产品离线测试，`.tools/official-read-investigation/` 保存调查工具和证据，`docs/` 保存设计记录。

## 当前 ACPI 固件表只读采集完成（部分）（2026-11-24）

- 用户要求重试后，使用管理员权限运行一次 Windows ACPI 固件表只读采集器，退出码 0。北京时间 02:37:11.560–02:37:11.565（UTC 18:37:11.560–18:37:11.565）。
- Windows API 枚举到 27 个表项、18 个不同签名，成功取回 18 个表文件；所有文件的 SHA-256、ACPI 声明长度和校验和均通过复核。清单为 `partial`：10 个 SSDT 同签名，API 仅能按签名取回首个实例；枚举列表未包含 DSDT。
- 唯一可取回的 SSDT 是 `CpuRef/CpuSsdt`，9,565 字节。原始字节初查的 `PL1`/`PL2` 命中属于 `PL10`–`PL12`、`PL20`–`PL22` 名称。该表及之后直接读取的当前 DSDT均已反编译；三地址到 `APL1/APL2/APL4` 的字节映射已确认，但其余 9 个 SSDT 仍未由 Windows API 取回，BIOS 中 47 张 SSDT 是候选表而非加载证明。
- 未执行 AML，也未读写 EC/MSR/PL、切档、运行负载或操作官方服务。CPU 功耗控制仍为 `Unavailable`。本次清单、原始表及边界说明见 [采集分析](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/current-acpi-tables-2026-11-24/analysis-2026-11-24.md)。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为产品离线用例，`.tools/official-read-investigation/` 为诊断器和证据，`docs/` 为设计记录。

## CPU PL 三地址候选读取完成（2026-11-24）

- 用户回复“允许”后已执行一次标准管理员启动，子进程 6584 退出 0；新结果 `cpu-pl-ec-candidate-result-2026-11-24.json` 状态为 `completed`，`error=null`。北京时间 00:15:20.1336097–00:15:20.4057229，共 272.1132 ms，包含身份预检和流程开销，不等于纯硬件调用时间。
- 单句柄对固定地址 `0x783`、`0x784`、`0x785` 各调用一次读 IOCTL；原始 DWORD 分别为 `0x00000050`、`0x00000050`、`0x000000A5`，候选字节为 80/80/165。三条均 BOOL 成功、返回 4 字节、Win32 错误 0；打开与关闭成功且错误码 0。三个调用时间边界分别为 3.4933/0.2656/0.2366 ms，顺序读取不是原子快照。
- 驱动文件与准备固定摘要匹配，关联 PnP 预检通过；文件身份仍不证明已加载内存逐字节一致。结果原始摘要为 `E17347B15AC027FFCF1584AC7FC8B7B06F15229147FE24E2545C75642E12F856`。独立只读复核未发现字段、时间或关闭状态矛盾。
- 与 11 月 23 日 21:52:45 的服务缓存 80/80/165 仅数值相符，不称为同步一致、已证瓦数映射或生效功耗限制。`cpuLimitVerified=false`、`writable=false`，正式 CPU 控制仍为 `Unavailable`；完整复制、当前固件映射、写入回读和冲突安全恢复仍未证明。
- 本次具体许可已消费，禁止重复启动或删除新旧结果/执行标记。没有 MQTT/GETSTATUS、MSR/PawnIO、其他 EC 地址、参数写入、服务控制、切档或负载。四份准备源码、父目录四份源码、8 份历史证据及 60 份产品文件摘要保持；本轮未重跑离线测试、产品构建/回归。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为产品离线用例，`.tools/official-read-investigation/` 为独立诊断和证据，`docs/` 为设计记录。当前原始结果、启动 JSONL 和分析都在 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/ec-candidate-readback-2026-11-24/`。[执行说明](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/ec-candidate-readback-2026-11-24/README.md)

## CPU PL 候选单位与 RAPL 关系离线核对（2026-11-24）

- GCU 界面把 PL1/PL2/PL4 标为 W，静态写入链将相同整数截为字节写入 `0x783`/`0x784`/`0x785`；当前 DSDT 已将这些偏移对应到 `APL1/APL2/APL4` 8 位字段，ECRW/MMRW 不做换算。物理单位和 CPU 限功耗效果仍未证明。
- EC 候选 80/80/165 与不同时间的服务缓存数值相同；历史 MSR `0x610` 在约 44.5 小时前显示 PL1/PL2 各 120 W。时间、来源都不同，且 `0x610` 不含 PL4，因此不能据此判定当前值或写入结果。
- Intel 手册和反编译 DSDT 显示另有独立 `CPWR` PL1 区，但没有发现 APL 字段到该区的静态链路；本轮未执行 AML、访问宿主硬件、改代码、构建或测试。完整边界见[分析记录](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-unit-and-rapl-relation-2026-11-24.md)与 `bios/analysis-2026-11-24.md`。
- 工程为 WinUI 3/C# 性能测算伴随插件：`src/` 为产品代码，`tests/` 为产品离线用例，`.tools/official-read-investigation/` 为诊断工具和证据，`docs/` 为设计记录。

以下为此前准备与研究历史，实际执行状态以上节为准。

## CPU PL 三地址固件消费者原始字节初查（后由反编译补充）

- 当时只按 AML 原始字节搜索，没有看到整数常量形式的三个偏移；后续反编译确认当前 DSDT 用 `Field Offset` 将其映射到 `APL1/APL2/APL4`，ECRW/MMRW 不换算地写入一个字节。没有发现 APL 字段到独立 CPWR PL1 区的静态连接。详见固件消费者审计和 `bios/analysis-2026-11-24.md`。正式 CPU 控制保持 `Unavailable`。

## CPU PL 新一次候选读取离线准备（2026-11-24）

- 已在 `ec-candidate-readback-2026-11-24/` 新建四文件诊断快照，位于 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/` 下。新读取器仅替换固定驱动摘要为系统副本 `5B4208D762DAD4FEC1CFC66ADCEA29DBB3644E917BA77944306C390B90CE2A20`；native 完全复用，新 wrapper 仅将结果文件名改为 `cpu-pl-ec-candidate-result-2026-11-24.json`。父目录四份源码和旧拒绝/执行/等待记录不得改作新一次结果。
- 完整离线套件 22/22 通过，保留 21 组候选规则和生命周期用例，新增旧驱动身份经文件入口被拒绝、零 Open/Read/Close 的用例。红阶段 5 通过/17 失败，是新假身份仍面对旧 pin；改新快照的固定摘要后通过。仅替身/工程文件与声明编译，无真实设备调用或当前宿主查询。
- 未来一次范围固定为 Windows x64/管理员检查、UWACPIDriver 的服务/文件摘要/PnP 身份核对、单句柄依次读取 `0x783`、`0x784`、`0x785` 各最多一次，IOCTL `0x9C40A488`，保存原始 DWORD、BOOL、长度、错误、时间和关闭结果。预检前独占创建新结果；任何错误或 `candidate_value_unconfirmed` 停止后续地址，禁止自动重试或删除标记。
- 本轮只完成离线准备，未执行新实机入口，真实结果文件不存在，新一次具体实机范围尚未获许可；用户本会话 AGENTS 指令禁止默认宿主测试，此前一次性许可已经结束。待用户明确授权后才进行一次标准管理员启动；不扩展为 MQTT/GETSTATUS、MSR/PawnIO、其他 EC 地址、调参、切档或负载。
- 候选不证明完整四字节复制、当前固件映射、数值新鲜性、瓦数换算或 CPU 限功耗；正式控制仍为 `Unavailable`。工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为产品离线用例，`.tools/official-read-investigation/` 为诊断快照、工具测试和证据，`docs/` 为设计记录。产品源码/用例未改，产品构建/回归未运行。[本次固定范围及命令](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/ec-candidate-readback-2026-11-24/README.md)

以下为此前离线修正与研究历史，当前准备状态以上节为准。

## CPU PL EC 候选筛查离线修正（2026-11-24）

- 已完成原会话的下一步：`EcPlReadback.ps1` 在 Success 和返回长度检查之后检查完整 uint DWORD；仅 `Success=true && ReturnedBytes==4 && RawValue<=255` 生成 `ecByte` 候选，不再 `&255`。高位非零保留全部原始字段，`state=incomplete`、`error=candidate_value_unconfirmed`，停止后续地址并沿用 finally 关闭。
- 独立工具完整离线套件 21/21 通过；修正前新增/改正的 5 组规则用例失败，其余 16 组通过。覆盖三地址回显、单字节覆盖、256/uint 最大值、0/255、前序候选保留、关闭错误与独占结果。仅替身/工程内文件及原生声明编译、无效地址前置拒绝；无真实 native 调用、宿主查询、负载或产品构建/回归。
- 原始拒绝结果、执行/等待记录、旧验证记录、原实机入口和 native 源码保留；变更前的两个脚本另存 `.before` 副本。固定旧驱动摘要与旧结果路径未改，已有结果文件仍阻止重跑。本轮不构成新实机授权；如后续准备新读取，需独立确定已审查驱动身份、新的独占结果文件和具体授权范围。
- 候选值不证明完整四字节复制、当前 ACPI/物理 EC 映射、瓦数换算或限功耗生效；未通过不判定 ACPI 必然失败，0/255 不作功率合法性判断。正式 CPU 控制保持 `Unavailable`。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为产品离线用例，`.tools/official-read-investigation/` 为独立诊断器、工具测试和调查证据，`docs/` 为设计记录。本轮审计目录为 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/ec-candidate-fix-2026-11-23/`。[修正记录](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/ec-candidate-fix-2026-11-23/README.md)

以下为研究及此前执行阶段历史，当前实现状态以上节为准。

## CPU PL EC 返回值候选判据（2026-11-23）

- 本轮完成离线研究，未修改读取器或产品源码。下一步可在独立诊断器边界使用 `BOOL=true && returnedBytes==4 && rawDWORD<=255` 筛选候选字节；必须先检查完整值，不能先 `&255`。
- METHOD_BUFFERED 的输入输出共享缓冲区。固定三地址未被覆盖时仍为 1923/1924/1925，低八位投影会误成 131/132/133；仅复制一字节仍保留第二字节 `0x07`。新旧驱动 `0x281C..0x2863` 各 18 条完整解码证明 helper 不写目标缓冲区。
- 在固定驱动及正常缓冲区契约下，范围内值支持已进入非负 ACPI 状态、正确响应签名和整数 Type 检查后的复制路径；不证明四字节完整复制。合法单字节响应也可能被拒绝，故未通过应记“无法确认候选值”，不能判定底层 ACPI 必然失败。0/255 保留为候选原值，不自动解释为有效功率。
- 已只读核对并复制另一工作区 2026-11-09 历史 DSDT：ECRR 正常返回 MM08 八位值。历史表不证明当前 namespace、物理 EC 映射、新鲜性、响应 DataLength 或瓦数换算；微软 EVAL_METHOD_EX 示例的八字节不能套用当前驱动。3,840 项纯内存组合符合推导，不是实机或产品测试。
- 原始拒绝结果、等待快照和四份探针源码摘要保持；此前一次性许可已结束。本轮没有宿主查询、AML 执行、设备调用、调参、切档或负载，也没有重跑产品构建/测试。先做最小离线诊断修正，再准备具体的新一次读取范围；禁止删除旧记录或直接重跑入口。正式控制保持 `Unavailable`。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为离线用例，`.tools/official-read-investigation/` 为调查工具和证据，`docs/` 为设计记录。[判据研究](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-response-criteria-2026-11-23.md) · [结构化分析](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-response-criteria-analysis-2026-11-23.json)

以下为此前阶段历史，最新研究结论以上节为准。

## CPU PL 单次 EC 读取在驱动校验处停止（2026-11-23）

- 用户确认 Windows 提权后，原会话 `98687` 已退出；入口只调用一次，子进程退出 1，原始状态 `rejected/driver_identity_mismatch`。实际预检区间为北京时间 22:31:41.231–22:31:41.454；先前约 15 分钟启动等待不能称为硬件读取耗时。
- 独立复核确认唯一失败条件为文件哈希。系统驱动路径中的 43,776 字节文件与旧安装目录 42,152 字节副本不同，两者 Catalog 签名均 Valid；代码段也不同。当前文件身份不证明加载内存内容，不推断安装时间、损坏或签名异常，不直接放宽固定摘要。
- `open=null`、`samples=[]`、`close=null`；源码在身份不符时不进入 Open 分支，因此本入口没有打开设备、读取三地址或留下自有句柄。原始失败记录不得删除、覆盖或用旧服务 80/80/165 补齐。此次一次性启动已结束，不自动重试；任何新实机读取须再次明确具体范围。
- 已保留系统驱动的工程内只读副本 `UWACPIDriver-system-snapshot-2026-11-23.sys` 和[本次分析](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-analysis-2026-11-23.json)。四份探针源码摘要仍匹配准备记录，未改产品或探针源码、调参、切档、运行负载或重跑构建/测试；正式控制仍为 `Unavailable`。
- 主线程对新旧副本共 14 个精确运行时函数范围完整解码，并核对 Microsoft WDF 头文件：`0x3484` 调用索引 275（SetInformation），`0x3370` 调用索引 263（Complete）。读处理器失败也跳至 `0x3066`，由调用者 OutputBufferLength 设置 Information，随后显式传状态 0；没有向上转交局部错误。因此返回成功和 4 字节不保证真实读取成功，不能直接改固定哈希后重读。
- 更正旧报告中的“16 位响应值”解释：读路径取出的 WORD 被用作复制长度，源数据从 ACPI 输出偏移 `0x10` 开始；它不是 EC 值本身。复制 helper 的返回值也未在调用点检查。固件实际返回值/长度未知；本次未触发该路径。旧准备 17/17 测试及旧静态报告保留为历史，不能据此声称新通道已经就绪。详见 [完成路径证据](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/installed-driver-completion-audit-2026-11-23.json) 和其引用的 Microsoft 源码摘录。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为离线用例，`.tools/official-read-investigation/` 为工具和证据，`docs/` 为设计记录。

以下为启动等待及准备阶段历史，当前结果以上节为准。

## CPU PL 单次 EC 读取已授权，启动仍在等待（2026-11-23）

- 用户已明确回复“允许”，覆盖已有 UWACPIDriver 身份核对及 `0x783/0x784/0x785` 各一次读 IOCTL `0x9C40A488`。原启动会话 `98687` 已提交，不再次启动，不删除执行/结果标记；不得把本次许可扩成写参数、切档、负载、PawnIO/MSR 或重复 MQTT 查询。
- 22:26:53 限定进程核对发现原包装器 PID 18832 和同启动时刻出现的 `consent.exe` PID 24008，未发现独立读取子进程；执行记录仍为 0 字节、结果文件不存在。可能等待 Windows 提权确认，尚未确认窗口或硬件调用状态；用户窗口状态问题待答。不得据空文件宣称已读或未读硬件。
- 已保留[启动等待记录](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-launch-pending-2026-11-23.json)，四份源文件哈希仍匹配准备记录；只读进程诊断已完成，没有重跑产品构建/测试或修改产品代码。正式 CPU 控制仍为 `Unavailable`。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为离线用例，`.tools/official-read-investigation/` 为工具和证据，`docs/` 为设计记录。继续跟踪原会话；退出后按实际结果分析，不自动重试。

以下为准备阶段记录，当前授权和执行状态以上节为准。

## CPU PL 独立 EC 读回准备（2026-11-23）

- 已准备独立诊断入口 `Probe-CpuPlEc.ps1 -ReadOnly`，仅计划通过现有 ACPIDriver 对 PL1/PL2/PL4 地址 `0x783/0x784/0x785` 各读取一次。固定地址和读 IOCTL，单句柄、失败停止、关闭状态保留；结果独占创建 `cpu-pl-ec-result-2026-11-23.json`，存在即禁止重试。
- 保存原始 DWORD、成功状态、返回长度、Win32 错误、读前后时间及关闭结果；仅成功且返回 4 字节后取低字节。禁止把低字节直接当瓦数、把读成功当 CPU 限功耗生效，或拼接旧服务快照宣称同一时刻一致。正式 CPU 控制仍为 `Unavailable`。
- 未来一次范围还含 Windows x64/管理员身份、`UWACPIDriver` 系统驱动服务/路径/固定文件摘要和关联 PnP 设备检查；不启动/停止服务、安装驱动、连接 MQTT、使用 PawnIO、读 MSR、切档、写参数或运行负载。具体实机范围尚未授权；此前 GETSTATUS 和其他一次性许可已消费。
- 17/17 项离线检查通过，原生声明只离线编译，固定无效地址用例在调用 native 前拒绝；没有真实设备调用或宿主查询。产品代码、既有 Dev EC 白名单和状态查询组件未修改；未运行产品构建/回归。
- 两项独立静态审查未发现明确阻断。固定驱动 ECRR handler 的 16 位响应需保留完整 DWORD 输出；公共完成路径的返回长度未完整闭合，运行时只接受 4 字节，其他长度保留原始值但不生成低字节。见[离线准备验证](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-preparation-verification-2026-11-23.json)。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为离线用例，`.tools/official-read-investigation/` 为调查工具与证据，`docs/` 为设计记录。[具体方案与待许可命令](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-readback-plan-2026-11-23.md)

## CPU PL 单次服务状态读取完成（2026-11-23）

- 用户明确批准后，核对 8 份入口/依赖脚本摘要，通过标准管理员启动执行一次固定只读入口。北京时间 21:52:43.776–21:52:45.632，状态 `completed/cached_status_received`，退出码 0，认证和查询握手完成，返回帧为非 retained；未重试。
- 官方服务返回当前模式 `1=Gaming`（游戏），三档 ProfileIndex 都为 0；当前档案 PL1=80、PL2=80、PL4=165，界面单位 W。服务公布的范围分别为 10–80、10–80、10–165，当前三项均等于各自上限。不能从三个索引均为 0 推断三个模式 PL 相同，不能反推 SKU/BIOS 项目编号或 DebugMode。
- 本次为服务缓存证据；没有独立 EC/MSR 读回，1 W 步进、瓦数映射、实际限功耗和冲突安全恢复未确认，`hardwareVerified=false`、`writable=false`，正式 CPU 控制继续为 `Unavailable`。
- 原始结果 SHA256 为 `45CD068E39C0A9F8316B37D1F9455AB1AF84943A6CE9B29BD5D43732A6DC7D63`，旧 GPU 原始记录未变。本次宿主查询许可已消费；后续新查询、硬件读回或写入须按具体范围另获许可，不重复入口或删除结果后重试。未启动/停止服务、启动官方应用、写参数、切档或运行负载；53/53 为准备阶段离线结果，本轮未重跑构建/测试。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为离线用例，`.tools/official-read-investigation/` 保存诊断和原始证据，`docs/` 为设计记录。[本次原始结果](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-status-result-2026-11-23.json) · [分析及边界](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-status-analysis-2026-11-23.json)

以下为准备阶段历史，执行状态以上节为准。

## CPU PL 单次服务状态读取准备（2026-11-23）

- 现有 GPU 状态原始记录没有保留 CPU PL 字段，配置样本也不能确定当前服务范围。本轮复用既有 GETSTATUS 通道，准备一次 PL1/PL2/PL4 当前档案值及六个上下限读取；保留档位、三档索引、接收时间和握手信息，结果始终标记服务缓存、未验证硬件、不可写。
- 新入口 `Probe-CpuPlStatus.ps1 -ReadOnly` 只发送一次 GETSTATUS；结果独占写入新文件，缺失值不补默认、不重试。沿用固定官方来源、活动客户端和两项注册表分支核对；凭据只在内存，不直接调用 EC/MSR、切档、改 PL 或运行负载。旧 GPU 原始结果和入口保持。
- 本轮只准备诊断代码及离线验证，尚未执行入口、连接服务或进行宿主查询。实际采集需要新的明确许可；此前一次性许可不延长。用户本会话提供的 AGENTS 指令禁止默认宿主测试和工程外写入；本次准备不构成该例外许可。正式 CPU 控制仍为 `Unavailable`。
- 本轮工具离线测试 53/53 通过（解析器 31、共享协调器 17、文件入口 5），独立静态审查未发现阻断；未运行产品构建或产品回归。MethodDef 核对：`GetSku` 的 RVA 为 196392，读 `0x7D3 & 0xF0`；`GetBiosProjctID` 的 RVA 为 196244，读 `0x74C & 0x0F`，后者原始 0–9 映射到编号 1–10。两个 getter 初步口头摘要中的名称/地址被独立解码更正，以新记录为准；没有读取本机编号。[准备与验证记录](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-status-readback-preparation-2026-11-23.json)
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为产品离线用例，`.tools/official-read-investigation/` 保存诊断组件、官方副本与调查证据，`docs/` 为设计记录。本次只修改调查工具和文档。
- [具体范围与待执行命令](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-status-probe-plan-2026-11-23.md) · [调查说明](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/README.md)

以下为此前静态调查记录；实际服务采集尚未执行。

## 官方 PL 下限分支与配置表读取（2026-11-23）

- PL1/PL2/PL4 的六个范围字段通过 `MyRamFan1p5 → FanViewModel → MinValue/MaxValue` 绑定到三个滑块；服务状态上限来自 `_SmartApcTable`，下限来自三个 `CpuPL…Minimum` 字段，模板 `PL1(0-200)` 不是本机实际范围。
- 下限已定位：构造器先把三项设为 10；`LoadProfileAll` 随后调用 `RefreshCpuPLMinimumValue`，当 `GetSku()==3` 且 `GetBiosProjctID()==1` 时三项改为 30，否则为 10。界面以 W 显示，但本轮没有读取本机编号，未确定实际分支或硬件接受范围。
- 上限表按 `ApUseFlag` 选择驱动表或注册表缓存；另有 `DebugMode==1` 的 120/120/165 条件覆盖。驱动表从键 0–11 逐项取返回首字节，顺序结构的前三字段为 PL1/PL2/PL4。`GetSMAPCTable` 的已核主路径只调用 `GetTableByDriver`；存在其他命名读取方法不代表会使用它们。
- 表查询经 `\\.\ACPIDriver` 的 IOCTL `0x9C40A500` 发送 `[0xBB,key]`，驱动转为 ACPI `SMRW`。这与 PL 写入的 `0x9C40A48C/ECRW` 是不同路径。读失败只记日志，预填 `FFFFFFFF` 仍可向上传递，返回字节数不校验；上层对表中 255 值的清零也不是读取成功证明。GCU 输入声明 2 字节而驱动复制 4 字节的含义仍缺固件实现，不能据此断言实机失败。
- 步进仍未确认：系统 `Windows.UI.Xaml.winmd` 的 `ISlider` 方法顺序将 `put_StepFrequency` 放在 ABI 槽 9，与官方 `StepValue` 回调传入的接口字典和参数 9 相符；分发 helper 未进一步解析，不能据此认定实际步进值。模板及已核绑定没有明确 PL 赋值，对 setter RVA `0x17E9290` 的直接 E8/E9 引用扫描为 0，不排除间接绑定。整数请求不能单独证明 1 W 硬件步进。
- 已复核 11 个服务方法恢复字节、完整 IL/分支、构造器和刷新赋值，以及驱动分发/SMRW 函数范围。只做静态文件分析，未运行官方代码、查询服务/注册表或硬件、改产品代码、构建或运行产品测试；正式 CPU 功耗控制保持 `Unavailable`。
- [下限分支复核](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-minimum-refresh-verified-2026-11-23.json) · [上限表来源与失败处理](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-smart-apc-source-followup-2026-11-23.json) · [步进接口与当前边界](.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-step-abi-followup-2026-11-23.json)。旧下限审计中的来源匹配标志与其哈希字段相矛盾，已保留并由新复核更正；当前副本与既有持久化恢复证据匹配，不推断二进制发生变化。
- 之前的符号勘误仍有效：`0xB6B020` 对应 PDB 名称 `__imp__#16904`，旧记录 `__imp__#18478` 有误；数字不是已解析的 DLL 导出序号，helper 返回文本仍未知。当前剩余关键项是实际范围/步进、瓦数换算、完整请求收件、可靠写入回读及冲突安全恢复。
- 工程为 WinUI 3/C# 性能测算伴随插件；`src/` 为产品代码，`tests/` 为离线用例，`.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/` 为官方副本与静态证据，`docs/` 为设计和验证记录。

以下为此前各阶段记录；PL 范围、下限分支与符号解释以本节为准。

## CPU 频率与功耗控制离线设计（2026-11-22）

- 用户选择暂不汇总 APERF/MPERF 频率：保留每个逻辑处理器的原始计数与读取时间边界，`ActualAverageClockMHz` 暂空。这份样本中，各逻辑处理器两轮 MPERF 调用起点的间隔为 492.297–616.149 ms；806.4 MHz 是 TSC 标度，不是核心频率。
- 只读解码 `0x610` 当前 PL1/PL2 各 120 W 且启用、锁位未置位；`0x614` 热设计功率字段为 45 W。这些不能证明受支持的安全档位或实际功耗。缺少原子写入冲突检测、读回、冲突安全恢复和独立监护，生产 CPU 控制仍不可用。
- 本轮只完成离线资料/源码核对及文档整理；没有写 MSR、启动 CPU 负载、改产品代码或重复硬件读取。设计见 `docs/superpowers/specs/2026-11-22-cpu-frequency-and-control-evidence-design.md`。任何未来硬件写入或负载仍需新的明确许可。

## 官方控制台 CPU PL1/PL2/PL4 静态调查（2026-11-22）

- 已将 ControlCenter3 应用包与 OEM 安装目录复制到 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/`；安装目录 266/266 文件哈希匹配，应用包复制时 373/373 匹配。官方程序/服务未启动。
- 页面 XBF 证实 PL1/2/4 控件名称、W 显示单位与连接编号；静态解码进一步追到 ViewModel 与含 `Action/PL1/PL2/PL4` 的匿名请求。匹配 PDB 及构造函数解码证实 `FanControlTopic` 是 `System::String` 引用，位于页面对象 `this+0x68`，构造时初始化为 `Fan/Control`。PL 分支的 binder 名称、接收类型和参数签名与 `FanViewModel.SendTopicToServer(String,Object,Boolean)` 相符。该 sender 的异步状态机构造 `topic/data/retain` 封套后，又动态调用同名方法，静态接收对象仍为 `FanViewModel`，属于同方法重入候选；最终 JSON 序列化、MQTT 发布及服务端收件仍未证实。后续匹配 PDB 将 PL 构造的 `0x17000` 映射到 `Boxed_RamFanMode1p5`，其值 9 对应 `SET_OPERATING_MODE_DETAIL`，闭合 PL 请求四字段均为 String；PDB 符号 `__imp__#16904`（RVA `0xB6B020`） 的 helper 返回文本及最终序列化/服务端收件仍未证明。服务端候选路径会更新内存档案并调用 PL setter；范围、步进和档案落盘仍未确认。GCU setter 按顺序把三值送至 EC 地址 `0x783/0x784/0x785`，每个值经 `conv.u1` 截为 8 位；随后通过 `\\.\ACPIDriver` 发 IOCTL `0x9C40A48C`，不检查返回状态、返回字节数或 PL 写后读回。W 标签不证明 EC 字节与瓦数的换算，GCU 缓存也不是硬件读回。
- UI 共享分发器中的 AMD 面板分支、GPU 偏移分支和 PL 分支已区分；PL 的 UI 请求与服务端条件处理路径尚未闭合为同一消息。正式 CPU 控制保持 `Unavailable`。补充证据见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ui-request-followup-2026-11-22.json`、`.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-pdb-type-followup-2026-11-22.json`和 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-topic-binding-followup-2026-11-23.json`。
- 2026-11-23 指令级控制流扫描在其他 PDB 命名方法中找到 26 个到 `SendTopicToServer` 的直接调用，涉及 WhisperMode、内存超频、风扇、GPU、CPU TCC 和模式选择；PL 请求构造方法内没有直接调用，而是在 `0x1735248` 经五参数委托发送，因此委托目标仍未证明。另一 `Action=9` 调用者名为 `WhisperMode_UnChecked`，数值不能映射到 PL 服务动作。绝对地址扫描命中 0，32 位 RVA 命中位于未识别 `.rdata` 项和 sender 自身 `.pdata` 记录；未发现可执行节对该 `.rdata` 页的 RIP-relative 引用。副本档案样本包含 PL1/PL2 的 35、55、65、80 与 PL4 的 145、165，但这些值不确立滑块边界/步进或瓦数到 EC 字节映射。详见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-binding-and-profile-followup-2026-11-23.json`；官方控制程序/服务及硬件仍未运行或查询。
- 2026-11-23 动态绑定与发送路径补充：PL 分支的动态调用名、接收类型及参数形状与 `FanViewModel.SendTopicToServer(String,Object,Boolean)` 相符。sender 将主题、PL 请求对象和 `false` 传给 `0x16B90E0`；下游消息对象写入类型码 3、值 2、包标识符、topic、payload 和 retain 布尔值，字段组合与 MQTT PUBLISH QoS 2 相符，但最终序列化字节、socket 发布和服务端收件仍未证实。sender 状态机另有 `FanViewModel+0x530` pending holder 与延迟重派发调用，动态 binder 未运行，不能描述成已观察的递归或队列行为。`Action=9` 到服务端字符串的映射、功率值/EC 字节换算、写入回读及冲突安全恢复仍未知；正式 CPU 控制保持 `Unavailable`。固定 DLL 下游旧静态链 11 个方法摘要本轮复核 11/11 匹配。详见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-send-chain-followup-2026-11-23.json`。
- 2026-11-23 M2Mqtt 元数据核对：官方包中 `MqttMsgBase` 的 PUBLISH 类型码 3、ExactlyOnce QoS 值 2、base 字段顺序及 `MqttMsgPublish.topic/message` 与当前下游构造代码匹配；这是强静态 M2Mqtt Publish 路径证据，但 `0xD7230` 运行时类型身份、最终网络帧和服务端回执未确认。`Newtonsoft.Json` 字符串没有证明该 PL payload 实际使用相应序列化器。CPU 功耗控制仍为 `Unavailable`；详见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-send-chain-followup-2026-11-23.json`。
- 通用 EC 读入口使用 IOCTL `0x9C40A488`，未发现 PL setter 调用它。当前系统驱动的写请求转成 `ECRW` ACPI 方法调用；第二个 4 字节整数参数仅显式复制低 1 字节，而 BIOS/当前 DSDT 的 `ECRW→MMRW` 对该参数执行 `&0xFF`，故未初始化的高位不影响已分析 AML 路径中的目标字节。驱动仍会折叠负状态，GCU 忽略 IOCTL 结果且无 PL 写后读回。锁超时和异常也会被静默忽略；物理瓦数映射、CPU 限功耗效果、独立读回及冲突安全恢复仍未证实，正式 CPU 控制保持 `Unavailable`。本轮只做静态解码及文档更新；未连接服务、查询硬件、写参数、运行负载、修改产品源码或官方文件，也未构建/测试。完整范围见调查目录 README、驱动静态记录和结构化 JSON。

## 官方控制台 PL 请求字段补查（2026-11-23）

- 固定 DLL 的 NativeFormat 签名把四个候选 backing field 解为泛型参数 `T0`–`T3`，其中 `Action=T0`。具体调用点类型参数、RVA `0x17000` 的 EEType 身份，以及 `Action=9` 到服务端枚举/动作字符串的映射仍未确认；数值相同不证明语义相同。旧 raw-handle 摘要已由逐字节解码记录更正。正式 CPU 控制保持 `Unavailable`。详情见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-native-format-handle-audit-followup-2026-11-23.json`。
- 固定 PL 方法还显示：数值 9 写入 EEType `0x17000` 的 Int32 元素数据，再由未识别 helper 结果进入 `Action=T0`；PL 值也经未识别 helper 后进入请求构造器。EEType 对枚举使用底层数值类型，故这没有证明具体 Action 枚举或服务端动作字符串。详情见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-action-construction-followup-2026-11-23.json`；正式 CPU 控制仍为 `Unavailable`。

## 官方控制台 PL Action 类型映射补查（2026-11-23）

- 匹配 DLL 的 PDB 段地址映射把 `??_7Boxed_RamFanMode1p5...` 符号落到 EEType RVA `0x17000`；boxed 类型的 `Int32 value__` 位于对象 `+8`，固定 PL 方法正是在此处写入 9。同一 PDB 的 `RamFanMode1p5` 枚举把值 9 命名为 `SET_OPERATING_MODE_DETAIL`。PL 请求闭合实例为 `AnonymousType30<String,String,String,String>`，四个字段 `Action/PL1/PL2/PL4` 全是 String。
- 因此 Action 的来源枚举和请求字段类型已经确认；构造代码先经PDB 符号 `__imp__#16904`（RVA `0xB6B020`） 的 helper，再把结果作为 String Action 传入请求。该 helper 的具体实现和返回文本仍未确认，最终序列化、网络发送与服务端收到同一请求也未证明。此前只读查看过 .NET Native Runtime 2.2 x64 `mrt100_app.dll` 的导出表；但 PDB 未给出该槽所属模块，符号数字也未被解析成 Windows 导出序号，不能据此排除或认定目标 DLL。正式 CPU 控制保持 `Unavailable`。详情见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-action-enum-and-string-type-followup-2026-11-23.json`。本轮未运行官方程序/服务、访问硬件、改产品源码或运行产品构建和项目测试；另做了来源哈希、JSON 结构和证据断言复核。

## CPU 能力只读核查完成（2026-11-22）

- 用户批准的一次本机只读核查已完成：i5-11400H、单封装、12 个逻辑处理器；CPUID.06H:ECX[0] 宣告 APERF/MPERF 可用。0x606、0x610、0x614 及每个逻辑处理器两组 0xE8/0xE7 读数均返回成功。
- 三个封装 MSR 原始值分别为 `0x00000000000A0E03`、`0x004283C000A183C0`、`0x0000000000000168`；0x610 的 bit 63 为 0。所有 12 个逻辑处理器的两组计数均有正增量，两轮 MPERF 调用起点的间隔按处理器计为 492.297–616.149 ms，不能确定精确取数时刻；比例和原始计数仅作为候选遥测证据，不代表正式全 CPU 平均频率。
- CPUID.15H 的完整字段按公式算出 TSC 标度 806.4 MHz；它不是 CPU 核心频率。没有启动 CPU 负载，后台活动未量化；未写 MSR、切档或改参数。读取通道可用不证明功耗限制可安全写入、读回和恢复。
- 原始数据和分析记录见 [只读核查结果](.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-result-639308872161798611.json) 与 [结构化核对](.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-capture-analysis-2026-11-22.json)。拓扑解析修复后 39/39 项独立工具离线测试通过，两项构建均为 0 警告、0 错误；产品回归未重跑，正式 CPU+GPU 测算仍未放行。

## CPU 优先的分阶段测算方向（2026-11-22）

- 用户认可先推进 CPU 测算路径，最终仍须完成 CPU+GPU 扫描、候选复测、组合验证及安全恢复；CPU 阶段结果不得单独通过正式推荐资格。
- 初版最终测算不拼接不同轮次的 CPU/GPU 数据，而在同一轮完成两类测量。
- CPU 负载、功耗档位、重复/稳态规则、生产温控和控制/恢复接口仍待证据及具体设计确认；默认正式硬件、负载和恢复适配器继续保持 `Unavailable`。
- CPU 接口和指标证据矩阵已整理；用户已确认新增 CPU 扫描阶段结果先限于内部验证，现有短测诊断入口保持不变。一次只读核查确认本机 RAPL 封装寄存器和 APERF/MPERF 可读取，但控制读回、原子冲突安全恢复和正式全 CPU 平均频率仍未验证。
- 前序阶段只查阅官方架构资料和静态项目源码；之后用户另行批准并完成一次限定只读 CPUID/MSR 核查。未改产品代码或执行 CPU 负载；不重复本次硬件读取。 [CPU 证据与契约](docs/cpu-first-measurement-readiness-2026-11-22.md) · [分阶段设计](docs/superpowers/specs/2026-11-22-cpu-first-staged-measurement-design.md) · [就绪计划](docs/superpowers/plans/2026-11-22-cpu-first-measurement-readiness.md)

## CPU 短测第三次完成诊断运行（2026-11-22）

- 用户提供的 WinUI 原始记录显示本次 `capture_completed`、未取消。北京时间 2026-11-22 01:01:33.116–01:01:34.369，起温 53°C、最高 78°C，未达到 85°C 停测线。
- 1,182 次温度读取全部成功，590 个批次全部完整，每批 384 次，共 226,560 次摘要校验。1.0003864 秒计分窗口完成 182,784 次，约 182,713.40 次/秒；CPU 封装平均功耗 49.0942 W。DTS 关闭 NTSTATUS 为 0，`Errors=[]`，`ProductReady=false`。
- 与上一条完成样本相比，速度高约 7.50%，平均功耗低约 1.07%；与更早完成样本相比，速度高约 8.07%，平均功耗高约 7.02%。三次样本使用相同负载配置，但后台活动未量化，不能据此判断长期重复性或解释差异。
- App 原始记录与证据副本 SHA256 均为 `C8A51D5DFA2677F645A7215AADA497FE4D9766326C74CC77103B9F4466E07D03`。 [原始结果](.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308772931162132.json) · [分析记录](.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-run-analysis-639308772931162132.json)
- 本轮只读取和分析用户提供的结果，没有启动 App、进行硬件读取或运行 CPU 负载，也没有重跑构建或测试；`355/355` 仍是此前接线阶段的离线测试结果。没有自动安排下一次短测。
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 保存流程与契约，`src/PerformanceTuner.App/` 保存界面和采样组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/cpu-calibration/` 保存短测实现和证据，`.tools/main-measurement-2026-11-20/cpu-temperature/` 保存温度读取依赖和工具，`docs/` 保存设计和验证记录。其他设备使用 PawnIO 路径仍需逐机安装并单独验证。

## CPU 短测完成第二次诊断运行（2026-11-22）

- 用户明确批准并在 WinUI 确认一次短测。北京时间 2026-11-22 00:51:26.041–00:51:27.296，原始状态 `capture_completed`、未取消；起温 47°C，最高 79°C，未达到 85°C 停测线。
- 1,098 次温度读取全部成功，548 个批次均完整。总计完成 210,432 次摘要校验，其中 1.0008867 秒计分窗口完成 170,112 次，约 169,961.30 次/秒；窗口 CPU 封装平均功耗 49.6253 W。DTS 关闭 NTSTATUS 为 0，错误数组为空。
- 与上次完成的短测相比，摘要速度高约 0.53%，平均封装功耗高约 8.18%。仅两次诊断样本不能确认长期重复性或正式产品就绪；后台活动没有量化，不能归因温度或功耗差异。`ProductReady=false`，本次授权已消费，不自动重测。
- App 原始结果及证据副本 SHA256 均为 `EC911F4FDEB7E09ECCEC81286A31C85BA8A16832C9A5575BB3C916C1E33DFC4F`。 [原始结果](.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308766860411184.json) · [本次分析](.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-run-analysis-639308766860411184.json)
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 保存流程与契约，`src/PerformanceTuner.App/` 保存界面和采样组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/cpu-calibration/` 保存短测实现与证据，`.tools/main-measurement-2026-11-20/cpu-temperature/` 保存温度读取依赖和工具，`docs/` 保存设计和验证记录。其他设备使用 PawnIO 路径仍需逐机安装并单独验证。

## CPU 短测在 86°C 触发保护停止（2026-11-22）

- 用户在 WinUI 中确认并运行了一次 CPU 短测。北京时间 2026-11-22 00:29:54.424–00:29:54.629，起始温度 67°C，温度从 83°C 升至 86°C；116 次温度读取全部返回成功，达到 85°C 停测线后停止。
- 停止前完成 58 个完整批次、共 22,272 次已校验摘要，但 `MeasurementWindow=null`，仍在 250 ms 预热阶段，没有形成计分或正式成绩。DTS 句柄关闭成功；唯一错误文本是温控停止提示，不是温度读取失败。
- 本次结果 `ProductReady=false`。测试期间后台活动未量化，不能判断升温原因或归因于 Codex；本次授权已用完，不会自动重试。没有改代码、重跑构建或离线测试；355/355 是此前 App 接线阶段的离线结果。
- App 原始结果和保留副本的 SHA256 均为 `F96089C3891AEB0D94642FAAE149A7628A803D1C641D93DC46DF6E6B7E257A19`。 [原始结果](.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308753944225676.json) · [本次分析](.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-run-analysis-2026-11-22.json)
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 保存流程与契约，`src/PerformanceTuner.App/` 保存界面和采样组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/cpu-calibration/` 保存短测实现与证据，`.tools/main-measurement-2026-11-20/cpu-temperature/` 保存温度读取依赖和工具，`docs/` 保存设计和验证记录。其他设备使用 PawnIO 路径仍需逐机安装并单独验证。

## CPU 短测诊断入口已接入 WinUI（2026-11-22）

- 性能页现提供独立“CPU 短测诊断”入口。启动前会明确提示约 1.25 秒 CPU 负载、交流供电、起始温度不高于 80°C、85°C 停测、管理员权限、PawnIO 和当前已验证主机限制；也会提醒 Codex 等 CPU 密集型后台任务会影响结果。运行期间可停止，退出时会取消并等待清理。
- 诊断结果保存在应用目录的 `cpu-calibration/`，界面显示原始证据路径。该入口不会改 CPU/GPU 参数或档位，也不会生成正式报告/推荐；正式 CPU/GPU 扫描和默认硬件会话仍不可用。
- App 与 Tests 构建均为 0 警告、0 错误，355/355 项离线测试通过；App 输出目录内的 PawnIO SDK 与 IntelMSR 模块摘要和固定依赖一致。该接线验证阶段未启动 App 或执行实机短测；之后获批的实际运行见上节。离线套件含少量哈希测试。 [本阶段验证记录](.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-integration-verification-2026-11-22.json)
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 保存流程与契约，`src/PerformanceTuner.App/` 保存界面和采样组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/cpu-calibration/` 保存短测实现与验证证据，`.tools/main-measurement-2026-11-20/cpu-temperature/` 保存温度读取依赖和工具，`docs/` 保存设计和验证记录。若在其他设备使用 PawnIO 路径，仍需逐机安装 PawnIO 并单独验证。

## CPU 短负载复测完成一次，正式产品仍未验收（2026-11-21）

- 用户明确批准一次相同范围的短负载复测，并确认测试时没有明显后台负载、散热正常。主线程复核固定诊断 DLL SHA256 `07BE9729A37B07205629AA5418C9E8DAE43BE04D2EB02B9D014CA2A530051D59` 及 PawnIO 依赖摘要后，通过 Windows 标准 RunAs 执行一次 `CpuCalibration.dll --run-short-cpu`；不切档、不写参数、不运行 GPU 负载。
- 北京时间 22:51:44.414–22:51:45.722，退出0，原始状态 `capture_completed`，无错误、未取消。本机身份仍为 i5-11400H / Family 6 / Model 0x8D / 单封装，TjMax=100°C；温度从42°C至最高67°C，没有达到85°C停测线。
- 1066次温度读取全部有效，NTSTATUS 0、返回数1、MSR 0x1B1；封装读取耗时0.0025–0.0233ms，前次读前到本次读后最大间隔20.1693ms。532个批次全部完整，每批384次摘要、共204,288次；其中计分窗口1.0016095秒，完成169,344次校验摘要，约169,071.88次/秒，平均CPU封装功耗45.8727W。
- DTS句柄关闭有直接记录，NTSTATUS=0；EMI打开状态为0，但其关闭没有独立native结果字段。诊断结果可用于此轮对比，原始 `ProductReady=false`；这不证明长期重复性、正式产品标定或85°C硬上限。本次许可已消费，不会自动重跑。
- 原始结果 `cpu-short-result-639308695044120208.json` SHA256 `F0722B45507E942CA6B3C295B6E7D208B0082A9F14FB0E137CEE3D24B66BDB21`。复测预检、执行与分析见 `cpu-short-rerun-preflight-2026-11-21.json`、`cpu-short-rerun-execution-2026-11-21.json`、`cpu-short-rerun-analysis-2026-11-21.json`。本轮未改程序、重跑构建或离线测试；348/348仍是前阶段结果。
- 此前同日一次短负载从66°C开始，在预热阶段读到86°C并按线停止，原失败记录保留。两次单次运行起温不同，不足以归因温度差或证明长期稳定。工程为WinUI 3+C#性能测算伴随插件；`src/PerformanceTuner.Core/`为流程/契约，`src/PerformanceTuner.App/`为界面/采样，`tests/`为离线用例，`.tools/main-measurement-2026-11-20/cpu-calibration/`为短负载证据，`cpu-temperature/`为温度通道，`docs/`为设计/验证。正式界面未接通；其他设备PawnIO依赖告知要求保持。

以下为运行前的接线及离线记录，当前实机状态以上节为准。

## CPU 短负载保护已接线并通过348项离线回归（2026-11-21）

- 用户同意下一步温控接线；主线程已说明本轮先离线实现/验证与具体方案，未将“好的”扩成CPU负载许可。新增独立 `CpuCalibration.csproj`、`CpuThermalRun.cs`、`CpuCalibrationEntry.cs` 和显式 `--run-short-cpu` 入口，链接原DtsReader/固定SDK/身份检查及EMI组件。正式界面的默认硬件会话和Unavailable保持，未改src产品文件。
- `CpuCalibrationCapture`新增必填MaximumCheckInterval，采集时间采用同一TimeProvider的读前t0；从上一次成功读前时间至本次检查完成的间隔纳入判断，批次前后、EMI首帧前及成绩返回前均检查。`CpuHashLoad.RunBoundedBatch`在每次SHA前后和返回前合作式检查取消/时限，原负载尺寸、摘要和版本保持；不增加监测线程或硬件写入。
- 首次待批准方案固定：单封装i5-11400H/package DTS，实际TjMax必须仍为100°C；交流供电且首批前温度<=80°C，读数>=85°C停测；样本年龄、检查间隔、单批合作式时限各100ms。每批12×32次64KiB SHA256，250ms预热+1000ms计分，EMI容差5ms。85°C是考虑资料±5°C精度后的保守工程策略，不声称绝不越线；未按0x1A2高字节猜测TCC offset。原生调用/SHA/OS调度不可抢占，时长不是硬实时保证。
- 成绩只在EMI采集作用域结束、DTS关闭成功且无失败/取消后发布；保留原始温度检查和批次时间，读取失败不补零，部分批次不补完整计数。新11项接线用例覆盖起始80边界、85批后停止、读前t0/101ms过期、新读但长空档、供电、取消含清理期间、DTS关闭失败、EMI打开失败及入口部分JSON；另10项覆盖核心检查/批次时限。
- 主线程CpuCalibration与Tests离线构建均0警告0错误，348/348全量通过；测试仅使用替身及既有少量SHA摘要向量，没有调用真实SDK/CPUID/MSR/EMI、执行完整CPU负载或查询服务。独立静态审查无确定阻断。此前温度原始结果哈希仍为 `0C89C788044185BB8FC1D08AC23FA27DFA70D76A62D7D7EE6B520516016CFFEB`；旧31项温度工具用例与GPU实测均未重跑。
- 待执行命令和一次实机范围见cpu-calibration README；执行前仍需用户批准具体CPU负载，之前温度采集许可不覆盖。本轮再次明确告知用户：这条路径仍依赖逐机安装PawnIO，当前仅支持已验证本机，后续正式采用/其他设备运行前须继续说明依赖及适配限制。
- 工程为WinUI 3+C#性能测算伴随插件；`src/PerformanceTuner.Core/`为流程/契约，`src/PerformanceTuner.App/`为界面/采样，`tests/`为离线用例，`.tools/main-measurement-2026-11-20/cpu-calibration/`为独立短负载/温控/本轮证据，`cpu-temperature/`为原读取器与原始采集，`docs/`为设计/验证。 [本轮验证](.tools/main-measurement-2026-11-20/cpu-calibration/thermal-integration-verification-2026-11-21.json)

以下为此前实读和安装记录，当前接线状态以上节为准。

## CPU DTS 一次静置采集已完成，温控接线仍待处理（2026-11-21）

- 安装完成后用户说“好的，进行下一步”，主线程明确下一步为一次约 30 秒、当前档位、无测试负载或参数变更的温度读取。核对既有源码/依赖/构建产物摘要未变后，通过标准 RunAs 执行一次固定 `CpuTemperature.dll --read-only`，退出 0。该次采集已完成，不延伸为重复采集、CPU 负载或调参授权。
- 原结果 `cpu-dts-result-639308607362266080.json` 为 capture_completed，60/60 帧、Errors=[]、未取消；i5-11400H / Family6 / Model0x8D / 单封装身份通过，`0x1A2=0x05640000` 取 TjMax=100°C。所有 MSR 返回数为1，封装 bit31 有效且 bit23 清零，换算与原值一致；打开/加载/初始化/采样/关闭状态均0，确实关闭句柄。原结果 SHA256 `0C89C788044185BB8FC1D08AC23FA27DFA70D76A62D7D7EE6B520516016CFFEB`。
- 北京时间 20:25:36–20:26:06，采样 29.628 秒。温度65–95°C、平均70.85、中位69；第39–42帧83→91→95→79°C，峰值为20:25:56.392第41帧。用户答复“不确定当时的后台活动”；没有查询进程负载，不能认定95°C为机器纯空闲常态或推断根因。
- 封装读耗时0.0113–0.0803ms，采集起点间隔497.6129–513.3808ms；温度变化52次，最长同值为68°C的3帧、首尾跨度1.0122秒。主线程与子代理独立核对一致。软件调用时长不是内部传感器延迟，同值的新RDMSR不等于缓存；本次证据确认直接读取流程可用，未据此宣称负载下最坏时序或完整温控验收。
- 新证据位于独立工具目录：`cpu-dts-execution-2026-11-21.json`、上述原结果、`cpu-dts-idle-analysis-2026-11-21.json`。执行记录的 `LoadExecuted=false` 指没有测试负载；PawnIO 模块确已加载，由 Open.LoadCall 记录。未改产品/温控参数、重跑构建或测试，SensorFreshnessVerified/CpuShortLoadReady 保持false；停测线、有效期及最长批次检查间隔仍待确定。跨设备PawnIO依赖告知要求保持。
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 为流程与契约，`src/PerformanceTuner.App/` 为界面和采样，`tests/` 为产品离线用例，`.tools/main-measurement-2026-11-20/cpu-temperature/` 为读取器/原始采集/分析，`docs/` 为设计和验证记录。 [当前工具说明](.tools/main-measurement-2026-11-20/cpu-temperature/README.md)

以下为此前安装和离线记录，当前状态以上节为准。

## PawnIO 2.2.0 Official 已安装，仅安装范围已完成（2026-11-21）

- 用户明确要求“那你先安装，如果后续在其他设备上还需要依赖PawnIO，你跟我说”。本次授权覆盖官方驱动安装及必要安装状态核对，不扩展成温度采集、负载、调参或其他设备操作；后续若产品确定依赖 PawnIO，或准备在其他设备运行该依赖功能，须明确告知逐机安装驱动的要求。当前诊断器仅支持限定的 i5-11400H 配置，正式跨机支持未确认。
- 安装前已存在同版本驱动文件与停止的 PawnIO 服务，但无关联 PnP 设备，Registry64/Registry32 均无标准卸载项。沙箱 CIM 查询不可访问，经正常审批在沙箱外完成只读核对。首次安装调用在管理员令牌检查处停止，安装器未执行；随后通过标准 Windows Shell RunAs 实际执行一次 `-install -silent`，官方安装包 SHA256 与既有固定值一致且签名 Valid。
- 实际安装退出码 0，未要求或执行重启。安装后 PawnIO 服务 Running / Manual / OK，`ROOT\PAWNIO\0000` 为 OK、ConfigManagerErrorCode=0；对应驱动文件版本 2.2.0、签名 Valid（Microsoft Windows Hardware Compatibility Publisher），SHA256 `FCA6E7D58B0CF38DBB913A2B9E532F48629145D395F454B16A9F58E97B8D3940`。系统安装目录为 `C:\Program Files\PawnIO`，注册表安装项已出现。
- 新证据为独立工具目录内 `pawnio-install-preflight-2026-11-21.json`、`pawnio-install-execution-2026-11-21.json`、`pawnio-install-verification-2026-11-21.json`。本轮未加载诊断 SDK/IntelMSR 模块、执行 CPUID/MSR/温度采集或测试负载，未改产品、重跑离线用例或构建。历史 31/31 和离线记录保留原阶段含义；安装正常不等于温度新鲜性或 CPU 短负载验收。
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 为流程与契约，`src/PerformanceTuner.App/` 为界面和采样，`tests/` 为产品离线用例，`.tools/main-measurement-2026-11-20/cpu-temperature/` 为独立读取器及安装证据，`docs/` 为设计和验证记录。 [当前工具说明](.tools/main-measurement-2026-11-20/cpu-temperature/README.md)

以下为安装前的离线记录，当前状态以上节为准。

## CPU DTS 独立工具离线完成，安装及实机读取待许可（2026-11-21）

- 用户同意继续准备独立读取器和离线测试。新增 `.tools/main-measurement-2026-11-20/cpu-temperature/`，包含 DtsReader、固定官方 SDK 绑定、CPU 身份/单封装检查、30 秒/最多 60 帧采集入口和独立测试项目；只有精确 `--read-only` 才进入真实采集。原始状态、数量、MSR、UTC/单调调用区间与清理保留，失败不补零、不回退目标温度，未确认的温差 bit 23 置位时拒绝换算，0 温差仍为有效热值。
- 固定 SDK 从已验签的官方 2.2.0 安装包以 PE资源/Zstd/CAB 纯文件方式提取，未执行安装器。`deps/PawnIOLib.dll` 为 AMD64、版本 2.2.0、四个 NTSTATUS 导出齐全、Authenticode=Valid，SHA256 `D71F62627D66983BB9F5B1C269F27BCD8C1B8A46E794377A6330F84C198F4443`；IntelMSR.bin 哈希为 `30A5A302283DE1E080DFEE99E686ECA91D7E53E911095CB91A320FB961F1CE12`。加载入口核对这两个摘要，驱动/SDK仍有通用写能力，实际工具仅固定读取调用。
- `CompileOnly.ps1` 增加 CpuTemperature / CpuTemperatureTests 两个目标；使用原隔离环境和离线源，两项最终构建 0 警告、0 错误。主线程 31/31 替身用例通过（reader 20 + 入口/预算/身份/序列化/原生委托参数 11），原生参数测试使用托管委托，没有加载 DLL。独立静态审查无确定阻断，日志及摘要见工具内 `offline-verification-2026-11-21.json`。产品源码、温控限值和历史 327/327 产品回归未改或重跑，PDH 工具23/23未重跑。
- 本轮未执行真实 CPUID、拓扑、MSR、SDK/模块加载、驱动安装、服务/注册表查询或负载。测试临时输出只在工程 `.test-data/`，已经清理。实际读取命令已备好，但不得把本次“好的”扩成安装/实机许可；下一步需按本会话工程外禁写与宿主测试规则，明确允许官方驱动安装、限定只读安装核对及一次静置温度采集。
- 安装会写 Program Files、DriverStore、Root\\PawnIO、驱动服务和对应 HKLM，可能需重启；不自动重启或扩大设备权限，退出工具只关闭自己句柄。工具固定 SDK/模块，实际驱动版本需安装阶段另行核对，不能用 SDK 的 version API 代替。读取时间只代表采集边界，不等于内部转换时间；`SensorFreshnessVerified=false` 和 `CpuShortLoadReady=false` 保持，CPU 负载仍未放行。
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 为流程与契约，`src/PerformanceTuner.App/` 为界面和采样，`tests/` 为产品离线用例，`.tools/main-measurement-2026-11-20/cpu-temperature/` 为固定温度诊断、依赖、替身测试，`docs/` 为设计和验证记录。 [工具和待许可范围](.tools/main-measurement-2026-11-20/cpu-temperature/README.md)

以下为先前方案及采集记录，当前实现状态以上节为准。

## CPU DTS 最小方案核对完成，仅资料及文件检查（2026-11-21）

- 用户同意先确定独立 CPU 温度方案。已审 PawnIO 2.2.0（源码 commit `5cdf470831fdfff3f7f1d06363ca6b230f3bf35a`）及官方模块 0.2.12（`40a95f0c812b09f78e05b2d5aa4614cbcef67b0a`）。最小候选使用官方 SDK 的 open/load/execute/close NTSTATUS 接口，函数固定 `ioctl_read_msr`；初始化只读 `0x1A2`，随后只读 package `0x1B1`，返回数须为一个 64 位元素。所查初始化/读取路径无硬件写入，但驱动与模块另有写能力，不能称为只读驱动或开放通用调用。
- Intel 631121-012 第 76–77 页明确 MSR 为瞬时 DTS、PECI 为 256 ms 平均；没有给出数值化内部最坏延迟。后续接现有温控时，同一 TimeProvider 的读前 t0 作为采集起点，读耗时计入年龄；明确其不是芯片内部采样时间戳。真实缓存保留旧时间，新次 RDMSR 同值不代表缓存。当前未改 CpuTemperatureSample、限值或计分逻辑。
- Intel PCM 与 LHM 用封装 bit 31 判有效、bits 22:16 取温差；Linux 当前用 8 位温差，来源差异已保留。温差 0 有效，等于达到 TjMax；读目标失败不得回退 100°C。未取得完整正式 MSR 表，SDM 汇总网页被拒绝后未绕过。诊断器仅针对已知 Tiger Lake H 目标，运行时身份/能力/单封装及实际响应仍需验证，未放行 CPU 负载。
- 官方安装包与模块 ZIP 仅下载到工程做静态文件检查，哈希匹配 release digest；安装包 Authenticode=Valid，签名者 namazso.eu。未运行安装器、加载 DLL/模块、安装驱动、执行 CPUID/MSR或查询服务/注册表。安装将涉及 Program Files、DriverStore、Root\\PawnIO、内核服务与 HKLM；当前授权不含系统安装。安装包签名有效不等于内含 SYS/CAT/模块、本机兼容或卸载已验收。
- 新证据为 `cpu-dts-public-source-snapshot-2026-11-21.json`、`cpu-dts-source-review-2026-11-21.json`、Intel PDF/核对页及未执行的官方发布文件，方案为 `docs/cpu-dts-read-plan-2026-11-21.md`。读取器尚未实现；下一阶段为固定范围离线工具与替身用例，完成后再处理具体安装及一次静置诊断。历史 PDH 工具 23/23 与产品 327/327 均未重跑，原始采集结果保持。
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 为流程与契约，`src/PerformanceTuner.App/` 为界面和采样，`tests/` 为产品离线用例，`.tools/main-measurement-2026-11-20/` 为诊断和来源证据，`docs/` 为设计及验证记录。 [本轮方案](docs/cpu-dts-read-plan-2026-11-21.md)

以下为此前采集和修复记录，当前方案状态以上节为准。

## PDH/WMI 一次采集已执行，汇总编码修复通过离线验证（2026-11-21）

- 用户已批准并完成本次约 30 秒两路只读对照，无需再次请求相同许可或重采。首次沙箱内 AddEnglishCounter 返回 `0xC0000BC8`，0 帧且未启动 WMI；说明后经正常审批在沙箱外运行同一已审脚本，PDH 60 帧的 API/CStatus 均为 0，WMI 59 帧、0 帧错误、子进程退出 0，PDH 查询关闭成功。
- Python 后台读取子进程输出时出现 UTF-8 解码错误，随后中文路径解析遇到 stdout=null。原父报告 `pdh-wmi-thermal-result-1795259624500776500.json` 保留 `capture_incomplete`，终端退出码 1；独立 `windows-thermal-comparison-639308564249014710.json` 已落盘。依据运行时间包容关系核对后另存 `pdh-wmi-thermal-analysis-2026-11-21.json`，这是离线关联恢复，不是原汇总流程成功；三份原结果哈希均已保存。
- 仅比较双方 Temperature（K），按共同覆盖内的 WMI 查询中点找最近 PDH 收集中点：57 对中 55 对同值，PDH−WMI 为 −2 至 +3 K，时间距离 3.2359–134.7225 ms；末两帧超出 PDH 中点覆盖，排除。两路各变化 13 次，最长同值段分别 7.0079456/7.0635849 秒。PDH 时间戳递增仍不等于传感器新样本；未证明 WMI 特有滞后或底层最大样本年龄，`sensor_freshness_verified=false`、`cpu_short_load_ready=false`。
- 编码修复只改协调入口及替身测试：PowerShell 明确 UTF-8，父进程使用 binary pipes，先保存 Base64 原字节再严格解码，失败保留帧/字节并拒绝解析路径。主线程 23/23 纯替身测试通过（原 20 + 3 项编码回归），测试期间阻止真实 DLL 加载和子进程创建；独立静态审查无确定阻断。新日志及文件摘要见 `pdh-wmi-execution-verification-2026-11-21.json`；准备阶段 20/20 与版本摘要保留，不覆盖。修正版未实机复跑，产品代码未改，历史 327/327 产品测试未重跑。
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 为流程与契约，`src/PerformanceTuner.App/` 为界面和采样，`tests/` 为产品离线用例，`.tools/main-measurement-2026-11-20/` 为独立工具、替身测试及原始证据，`docs/` 为设计和验证记录。 [本次结果](docs/main-measurement-workflow-2026-11-20.md#pdh-与-wmi-本次采集和离线恢复)

以下为工具准备阶段及更早记录，其中待许可或未执行均指当时状态，不覆盖以上进展。

## PDH 与 WMI 温度对照工具准备阶段离线验证（2026-11-21）

- 新增 `.tools/main-measurement-2026-11-20/pdh_thermal_reader.py`，仅显式 open 加载系统 PDH。固定两热区的英文 Temperature 路径，保留 collect/raw/formatted API 状态、各计数器 CStatus、64 位 FILETIME、原始值及 K/°C 换算。持续复用一个查询；任一失败不沿用旧温度，退出关闭查询且保留关闭失败。
- `pdh_wmi_thermal_probe.py --read-only` 先核对旧 WMI 脚本哈希，再隐藏启动一个归自己所有的 PowerShell 子进程运行旧脚本，同期采 PDH。每路最多 60 组、目标 500 ms、30 秒发起预算；同步系统调用没有硬超时，实际结束可更晚。取消/失败停止自建子进程并保存已有 PDH 帧与子进程输出，WMI 部分样本可能尚未落盘；正常输出包含新 WMI 日志路径/哈希和数据。只在工程内新建结果及临时缓存；不控制服务、硬件、档位或参数。
- 准备阶段主线程 20/20 纯替身用例通过（模块 10 + 协调入口 10），包括真实模块接假 API 的组合用例；独立审查与禁止真实 WinDLL 的替身复跑同样通过，没有阻断问题。当时没有新硬件查询或产品构建/测试，327/327 仍是产品历史结果。测试日志为 `pdh-wmi-offline-tests-2026-11-21.txt`，摘要与范围见 `pdh-wmi-preparation-verification-2026-11-21.json`。该准备快照中的待许可状态属于历史，后续已获准的一次采集见顶部最新记录。
- 本轮对照使用双方的 Temperature（K），WMI 的 HighPrecisionTemperature 另保留，不能混用不同单位或把量化差当温差误差。新工具无需 HWiNFO，也不与旧 CSV 跨时段混配；PDH/WMI 时间戳仍是收集时间，`sensor_freshness_verified` 和 `cpu_short_load_ready` 保持 false。
- 工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 为流程与契约，`src/PerformanceTuner.App/` 为界面和采样，`tests/` 为产品离线用例，`.tools/main-measurement-2026-11-20/` 为本轮独立采集工具及替身测试，`docs/` 为设计和验证记录。 [工具说明](.tools/main-measurement-2026-11-20/README.md#pdh-与-wmi-温度对照工具2026-11-21)

以下为此前机制核对记录，工具准备状态以上节为准。

## Windows 热区读取路径已核对，温度新鲜性待验收（2026-11-21）

- 官方 WmiPerfInst 文档确认其为 PDH 与 WMI 性能类之间的桥接。脚本每 500 ms 调用 Get-CimInstance，只限定应用查询节奏；PDH 收集时间、热策略 `_TSP`、ETW Thermal-Polling 的 1/5 秒周期均不能当成本机传感器最大样本年龄。
- 已保存 DSDT 的 ECTZ 普通 `_TMP` 分支读 EC `XHPP`；TZ00 模板还可能读 `\_SB.PDTS`。后者已定位到 CPU SSDT 的 PNVS SystemMemory 字段，不是 OEM GPS 返回缓冲区的同名 PDTS。限定既有 DSL 搜索未找到其后台生产者/周期，不能按模板地址访问内存或断言当前活动分支。
- 记录见 `.tools/main-measurement-2026-11-20/windows-thermal-refresh-review-2026-11-21.json`。当前没有足够依据把 Windows 热区作为 CPU 短负载的唯一停测来源；也未证明它损坏。持续 PDH 查询可作为后续采集层对照候选，但工具尚未准备/运行，不能凭计数器成功状态或时间戳宣称新鲜性通过。
- 本轮仅文件/官方文档读取及报告更新，没有硬件、服务、注册表查询、跟踪会话、GUI 或负载，也未重跑产品测试。工程为 WinUI 3 + C# 性能测算伴随插件；`src/PerformanceTuner.Core/` 为流程与契约，`src/PerformanceTuner.App/` 为界面和采样，`tests/` 为离线用例，`.tools/main-measurement-2026-11-20/` 为证据与诊断，`docs/` 为设计和验证记录。 [更新机制核对](docs/main-measurement-workflow-2026-11-20.md#windows-热区更新机制核对)

以下为温度对照阶段记录，当前待办以上节为准。

## CPU 温度对照已采集，DTS 更新行为待核（2026-11-21）

- 已只读分析用户生成的 `1.CSV`（86 帧）和 `windows-thermal-comparison-639308530224318173.json`（59 帧、无错误）。CSV 末行的分组信息确认第 97 列为 DTS CPU 封装，第 123 列为 Enhanced 同名项；不能按名称合并或替换。
- DTS 的 16 个温度字段在 CSV 第 32–63 行连续相同，跨度 15.502 秒，其中有派生字段；同段 Enhanced 封装变化 22 次。Windows 两热区逐帧一致，但提供程序时间字段仍为空。近邻最大差约 13°C 仅是日志读数差，不足以归因或估计延迟；温控来源与新鲜性仍待验收，未启动 CPU 负载。
- 后续只读检查找到本地 HWiNFO 8.50-6020 及 `SensorInterval=500` 的 INI，并限定检查 HKCU HWiNFO64 采样相关项，未找到明确覆盖项；不能据此确认全部默认值或 CSV 的程序来源。两个官方论坛页面返回 403；用户随后提供常规、安全页截图，未发现明确根因。用户报告 DTS 约 5 秒变化一次，这不等于已证明采样周期为 5 秒。证据保存于 `.tools/main-measurement-2026-11-20/hwinfo-dts-settings-review-2026-11-21.json`，Codex 未启动 HWiNFO、读取传感器或改设置。
- 用户按 Enhanced CPU 封装项悬停指引提供的提示说明为 CPU 计算的封装内 DTS 最高温度的 256 ms 平均值，HWiNFO 推荐用于观察 CPU 温度；截图本身未显示分组，归属依赖本次操作上下文。据此补充原日志第 123 列的独立对照，不覆盖 DTS 分析。59 对的 Windows 减 Enhanced 为 −4.95 至 +7.05°C，平均绝对差 1.827966°C；最后近邻帧晚于 Windows 查询结束，范围与方法详见 `thermal-comparison-enhanced-2026-11-21-analysis.json`。平均区间和读数差均不能证明最大延迟，CPU 短负载仍未放行。
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 为流程与契约，`src/PerformanceTuner.App/` 为界面和采样，`tests/` 为离线用例，`.tools/main-measurement-2026-11-20/` 保存原始日志及 `thermal-comparison-2026-11-21-analysis.json`，`docs/` 保存设计和结果。本次仅分析已有文件并更新说明，327/327 是此前离线结果，未重跑测试或进行宿主采集。 [对照记录](docs/main-measurement-workflow-2026-11-20.md#cpu-温度对照日志2026-11-21)

以下为此前准备阶段记录，采集状态以上节为准。

## CPU 温度对照采集已准备（2026-11-21）

- 用户同意手动用 HWiNFO 便携版做一次温度对照。以 Intel DTS 的 `CPU Package` 为参考，保持当前档位静置，同时记录 Windows 的 `\_SB.ECTZ` 和 `\_TZ.TZ00`。正式测算按程序自行采集设计，CPU 功耗使用 Windows EMI。
- `Read-WindowsThermalComparison.ps1 -ReadOnly` 以 500 ms 为目标间隔采集约 30 秒，最多 60 次。结果保存原始读数、查询时间边界、提供程序时间字段和错误。4/4 项替身用例通过，配对的 CSV 和 JSON 待实机采集。 [手动采集步骤](.tools/main-measurement-2026-11-20/README.md#cpu-温度对照采集2026-11-21)
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 保存流程与契约，`src/PerformanceTuner.App/` 保存界面和采样组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/` 保存本次诊断入口及替身用例，`docs/` 保存设计与验证记录。

## CPU 带功耗计分的温控保护已通过离线验证（2026-11-21）

- 带功耗的 CPU 计分要求调用方提供温度读数、同一单调时钟上的样本时间、停测温度和样本有效期。预热及计分每批前、读取 EMI 首帧前、返回成绩前检查。超温、读取失败、读数无效或过期时结束采集并关闭 EMI 句柄。
- Tests 和 App Dev 离线构建均为 0 警告、0 错误，327/327 回归通过。4 项新增替身用例涵盖启动前拒绝、批间过期、成绩返回前超温及配置校验。CPU 实机短负载待核对温度来源和读数更新延迟，再按次授权。
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 保存扫描及恢复契约，`src/PerformanceTuner.App/` 保存界面和采样组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/cpu-calibration/` 保存 CPU 负载、计分及温控检查，`docs/` 保存设计与验证记录。 [温控检查说明](docs/main-measurement-workflow-2026-11-20.md#cpu-计分温控检查)

## CPU 基准负载与功耗对齐通过离线验证（2026-11-21）

- `cpu-sha256-64k-v1` 每批最多 12 组同时执行，每组 32 次 SHA-256，逐次核对 32 字节摘要。计分窗口边界取 EMI 首帧结束和尾帧开始，预热批次单独处理。安全检查或取消会结束采集，采集作用域内关闭 EMI 会话。
- Tests 与 App Dev 离线构建均为 0 警告、0 错误。323/323 离线回归通过，新增 12 项涵盖摘要、完整批次、停止、能耗对齐和失败时释放句柄。已在当前档位完成 5 组 Windows 只读采样：两个热区约 67–68 °C，频率字段均为 `806`，提供程序时间戳未返回。未证实热区对应 CPU 或读数延迟满足停测要求，未启动 CPU 负载、未切档或调参。 [原始记录与结论](docs/main-measurement-workflow-2026-11-20.md#cpu-温度和频率本机只读结果)
- 已离线恢复 GCU 的两个温度初始化方法。GCU 按 Windows 的枚举结果选热区，两个固件热区均有读取同一个 EC 字段的路径。OEM SSDT 的 CPU 温度分支也返回该字段，具体传感器、实际所选实例和读数延迟待核。新证据位于 `.tools/main-measurement-2026-11-20/gcu-cpu-temperature-init-il.txt`。 [溯源记录](docs/main-measurement-workflow-2026-11-20.md#gcu-温度数据来源)
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 保存扫描及恢复契约，`src/PerformanceTuner.App/` 保存界面和采样组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/cpu-calibration/` 保存 CPU 负载与计分组件，`docs/` 保存设计及验证记录。 [CPU 基准说明](docs/main-measurement-workflow-2026-11-20.md#cpu-基准负载与功耗对齐)

## GPU 计分与功耗联合采样通过本机试跑（2026-11-21）

- 标定工具新增 `--run-measurement-window`。复用 `d3d11-uint-mix-v3`、EMI 和 NVML，只在 2 秒预热后的 CPU 能量首末帧之间统计已完成的 GPU 批数。GPU 名义平均区间和 CPU 设备时差复用现有窗口校验。供电、温度、取消、末批读回和 NVML 关闭均参与结果判断。
- 首次执行在打开 EMI 时返回 `Win32 5`，GPU 负载尚未启动。经专项审批在沙箱外用管理员令牌复测同一 DLL，退出码 0。计分窗口 1.0006852 秒完成 7,160 批，CPU 封装平均功耗 21.852 W，GPU 功耗 50.288 W，最高 59 °C，末批校验及 NVML 关闭成功。 [联合窗口本机试跑](docs/main-measurement-workflow-2026-11-20.md#联合窗口本机试跑)
- 独立工具使用 4 秒提交预算、5 ms CPU 计时容差和 250 ms 批次间隔上限。Tests、标定工具和 App Dev 离线构建均为 0 警告、0 错误，311/311 回归通过。正式测算仍需确定稳态及重复性、调参读回和恢复监护。
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 保存流程和契约，`src/PerformanceTuner.App/` 保存界面与遥测组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/gpu-calibration/` 保存独立采集入口，`docs/` 保存设计及验收记录。 [测量流程说明](docs/main-measurement-workflow-2026-11-20.md#gpu-计分与功耗联合采样)

## GPU 标定工具 v3 已通过本机复测（2026-11-21）

- 用户授权直接运行一次 `d3d11-uint-mix-v3`。退出码 0，约 4 秒完成 28,486 批，末批逐项读回校验通过，NVML 正常关闭。9 帧基线、15 帧负载、8 帧冷却，常规静置帧间隔 250.13–251.57 ms。基线平均 16.80 W，负载开始约 1.50 秒后的样本平均 50.09 W，最高 59 °C。停载约 1.76 秒后的最后一帧为 22.27 W。 [本机复测](docs/main-measurement-workflow-2026-11-20.md#v3-本机复测)
- v2 实测记录约 4 秒内的 28,349 次批次完成事件。负载后段功耗约 50 W，最高 60 °C。末批暂存区 `Map` 返回 `0x887A000A`，NVML 正常关闭，本轮结果为 `capture_incomplete`。v1 和 v2 原始结果见测算报告。
- `d3d11-uint-mix-v3` 显式提交末批暂存区复制，仅遇缓冲区忙时在同一个 2 秒期限内重查 `Map`。等待支持取消，映射后继续逐值复算。基线和冷却阶段常规采样至少间隔 250 ms。Tests 与 GpuCalibration 离线构建均为 0 警告、0 错误，全量 309/309 通过。
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 保存流程与契约，`src/PerformanceTuner.App/` 保存界面和遥测组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/` 保存实测原始证据和独立标定入口，`docs/` 保存设计和验证。 [标定实现与验证](docs/main-measurement-workflow-2026-11-20.md#gpu-短负载功耗标定2026-11-21)

## CPU 和 GPU 联合只读采集已完成实机复测（2026-11-21）

- 首次探针在时钟绑定处停止。移到本机导出这些函数的 `KernelBase.dll` 后，联合采集与 NVML 字段离线测试共 15/15 通过。修正版经用户手动复测，9 帧 EMI 和 8 帧 NVML 均读齐，打开、查询和关闭状态均为 0。 [首次采集日志](.tools/main-measurement-2026-11-20/telemetry-timing-result-1795199734644743600.json) · [复测原始日志](.tools/main-measurement-2026-11-20/telemetry-timing-result-1795200040803159700.json)
- EMI V2 的 `RAPL_Package0_PKG` 在 2.0091295 秒内平均 17.9277 W，9 个设备时间均落在各自调用的两种中断时钟边界内。NVML 常规功耗与字段 185 逐帧一致，8 个字段时间戳均落在各自调用的 UTC 边界内，3 对相邻功耗值相同。 [时间对照与计算](docs/main-measurement-workflow-2026-11-20.md#手动复测结果)
- C# 采样窗口待实机验收。正式测算需标定 GPU 实际平均功耗区间和计分区间，并接通独立负载、调参读回、恢复监护和可信存储。
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 保存流程和契约，`src/PerformanceTuner.App/` 保存界面及采样组件，`tests/` 保存产品离线用例，`.tools/main-measurement-2026-11-20/` 保存手动诊断和替身用例，`docs/` 保存测算设计和验证说明。

## CPU 和 GPU 采样窗口已通过离线回归（2026-11-21）

- `BenchmarkTelemetrySampler` 把 Windows EMI 首末帧和中间的 NVML 读取接到同一次采集。核对负载连续稳态、本地读取时差和 CPU 设备时差，以及 GPU 名义平均区间的覆盖。正式测算仍需标定驱动读数与计分的对齐关系。
- Tests 与 App Dev 离线构建均为 0 警告、0 错误，296/296 回归通过。新增 11 项替身用例，覆盖时间边界、负载失稳、读取失败、取消和关闭失败。C# 联合采样与独立负载尚待实机验收，正式测算还需要调参读回、恢复监护和可信存储。
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 保存流程与契约，`src/PerformanceTuner.App/` 保存界面和采样组件，`tests/` 保存离线用例，`.tools/build-environment/` 保存构建入口与日志，`docs/` 保存设计及验证记录。详见 [本次采样说明](docs/main-measurement-workflow-2026-11-20.md#cpu-和-gpu-采样组件2026-11-21)。

## CPU 封装功耗读取已通过本机探针验证（2026-11-21）

- 用户要求优先使用 GCU。固定版本的 CPU 监测消息提供使用率和温度，另一 Intel 实现另带主机时钟频率。复核的 PL1、PL2、PL4 用于档位功耗配置，电压和电流候选来自电池路径。所查 GCU 路径未提供可用于测算的 CPU 封装功耗。
- 用户手动枚举到一个已启用的 i5-11400H Windows 能耗计量接口（EMI）。`ACPI\ACPI000D` 筛选结果为零。用户反馈本机没有 HWiNFO 和 AIDA64。
- 用户手动验证 EMI V2 的 `RAPL_Package0_PKG`。9 帧采样的设备时间持续增加，8 个区间均约 250 ms，约 2 秒的窗口平均功耗为 19.53 W。原始输出保存于 `.tools/main-measurement-2026-11-20/emi-power-result.json`。
- 新增 `EmiCpuPowerReader`，用窗口首末的累计能量和设备时间计算 CPU 封装平均功耗。App Dev 和 Tests 离线构建均为 0 警告、0 错误，285/285 离线回归通过。C# 路径的实机验收与完整测算接线仍待完成。
- 工程为 WinUI 3 + C# 性能测算伴随插件。`src/PerformanceTuner.Core/` 保存流程与契约，`src/PerformanceTuner.App/` 保存界面及 CPU、GPU 读取组件，`tests/` 保存离线用例，`.tools/main-measurement-2026-11-20/` 保存调查和实测证据，`docs/` 保存报告。[CPU 采样服务定位](docs/main-measurement-cpu-service-2026-11-20.md#c-cpu-功耗读取组件)

以下为此前阶段记录。

## CPU采样：指定XTU服务未注册，一次查询已完成（2026-11-20）

- 用户本次明确允许一次只读安装路径查询。主线程核对已审脚本哈希后执行一次，退出0；Registry64的HKLM\SYSTEM\CurrentControlSet\Services\XTU3SERVICE不存在，结果为read_completed/keyExists=false，ImagePath为null。不是查询失败，也不外推其它服务或全部CPU数据源不存在。
- 原结果.tools/main-measurement-2026-11-20/xtu-service-location-result.json已保留，SHA256 EB8E3CA079D6830C31C01645399795AB0BB0884620401FBDB912468B134E45EF；本次许可已消费，不覆盖或重跑。未启动/安装服务、连接XTU/GCU、读取硬件或修改注册表。
- 前阶段6个GCU部署/温度方法及35个Intel客户端方法记录均已静态核对；客户端没有给出足够的功耗新鲜性与启停确认。CPU实际采样仍未接通，默认Unavailable和空store保持，核心偏移继续暂放。GPU组件277/277与构建通过是历史结果，本次未修改产品或重跑构建/产品测试。
- 指定服务缺失后的候选调查已记录：厂商ACPI封装19项命名导出未给出明确CPU功耗入口；公开RAPL/PawnIO方案有实际能量读数路径，但涉及系统驱动且公开包装的失败语义需修正。候选尚未选定/安装/运行，详见工具目录cpu-telemetry-alternatives.json。
- 工程为WinUI 3+C#性能测算伴随插件；src/PerformanceTuner.Core为流程/契约，src/PerformanceTuner.App为界面和GPU读取组件，tests为离线用例，.tools/main-measurement-2026-11-20保存CPU静态证据及一次性定位结果，docs保存报告/验证。详情见docs/main-measurement-cpu-service-2026-11-20.md及同名verification.json。未提交推送或创建工作树。

以下原文保留为历史，旧阶段状态不覆盖以上进展。

## GPU正式读取组件已完成离线验证，真实测算仍待接入（2026-11-20）

- 工程为WinUI 3+C#性能测算伴随插件。已把验证过的GPU功耗/图形频率/温度接口整理为C#正式读取组件，固定系统库哈希、唯一GPU和PCI身份；显式打开、每轮各读一次、关闭返回状态。错误不补零、不沿用旧帧，单调调用区间不等于驱动新鲜性或温控安全。
- 新增13项纯替身测试，首个单位/时间测试先失败再通过；主线程全量277/277通过，Tests及App Dev BuildOnly均0警告0错误。独立静态代码审查无确定问题；CPU静态资源声明已核：PackageEnergy为ID1000/Package TDP/W，核心0频率ID41/GHz，温度ID2701131778/°C。主线程独立复核方法原始字节与目标资源记录；服务端副作用、实际读值及新鲜性未验证。最终结果见docs/gpu-telemetry-reader-2026-11-20.md及同名verification.json。
- 本次未调用真实硬件/服务、未启动GUI/负载或读取进程内存；旧一次NVML采集仅作为能力证据且许可已消费。组件尚未组装成生产硬件会话/负载，默认Unavailable和空store保持；真实采样窗口、CPU通道、调参恢复、监护仍待完成。核心偏移编辑继续暂缓。
- 关键目录：src/PerformanceTuner.Core保存流程/契约/存储；src/PerformanceTuner.App新增NvmlGpuTelemetryReader；tests新增NvmlGpuTelemetryTests；.tools/build-environment保存离线构建回归日志；.tools/main-measurement-2026-11-20保存原始只读证据与静态CPU调查；docs保存计划与报告。未提交推送，未创建工作树。

以下原文保留为历史，旧阶段状态不覆盖以上进展。

## 主要测算流程：离线流程已接通，GPU只读数据源已验证（2026-11-20）

- 用户要求暂放核心偏移问题、优先原始性能测算；本轮暂停界面偏移编辑和启动时三档偏移同步请求，保留已有契约与未知值校验，没有采用此前未批准的本地偏移预设方案。
- 新增 ScanPlan 解析 CPU/GPU 逗号列表及测量窗口数；MainViewModel 的开始按钮改为调用 RunController，接通条件检查、逐点进度、实时曲线/明细、停止恢复、最终报告与手动应用；完成后不自动启用推荐，三档草案隔离。
- RunController 新增阶段/有效测量进度通知，原扫描、95%筛选、候选复测、组合验证、恢复及发布保护保持。界面可注入已验证的契约依赖，但默认生产硬件、负载、恢复监护仍为 Unavailable，store 仍为 null；不能据此声称本机已可真实测算。
- 前阶段主线程纯替身回归264/264通过（新增16项），Tests与App Dev离线BuildOnly均0警告、0错误；退出取消顺序、外部变更通知及基线显示已修复并复审。本次仅执行单独获准的一次NVML只读采集，未运行GUI、负载、GCU、EC或读取进程内存，未重跑构建/测试或旧Probe。结果见 docs/main-measurement-workflow-2026-11-20.md。
- 用户批准后的NVML只读采集退出0，单卡PCI匹配，8项状态均0；GPU功耗15.831W、图形频率1740MHz、温度49℃。原始结果保存在.tools/main-measurement-2026-11-20/nvml-power-result.json，本次一次许可已消费，不覆盖或重跑。仅确认数据源可读，未验证采样窗口、控制或恢复。Intel指标ID/单位与初始化依赖仍缺，证据见docs/main-measurement-intel-telemetry-2026-11-20.md。
- 工程为WinUI 3+C#性能测算伴随插件。src/PerformanceTuner.Core为计划解析、流程、筛选与存储；src/PerformanceTuner.App为测算界面、曲线及Dev客户端；tests含真实VM的离线替身测试；.tools/build-environment为隔离构建回归；.tools/ui-check为Dev入口和日志；docs为设计及交付记录。未提交推送，未创建工作树。

以下原文保留为历史；旧“产品未改/只有偏移调查”等描述不覆盖本节。

## 偏移写入方案核对：已知接口不满足完整契约，替代方案未采纳（2026-11-20）

- 本阶段复核已有静态IL和产品契约：已知参数入口修改currentProfile、调用GPU，再按活动模式保存；内部RefreshCurrentProfile的mode参数不等于外部目标档案协议。本地锁/先读后写不能补出服务端原子Expected校验。结论只限已核路径，不宣称全官方软件无其它接口。
- 已准备docs/official-offset-write-decision-2026-11-20.md，说明“增强版独立保存三档预设”的具体行为与代价，尚未由用户选择、尚未实施。原完整官方双向同步设计继续有效，未放宽Guard或替换Unavailable适配器。
- 本阶段无新反编译范围、服务/GPU查询、硬件操作或产品构建测试；两份原始只读结果及产品源码保持。前阶段P0 +70MHz读取成功仅证明驱动配置可读，不证明三档写入完成。
- 工程仍为WinUI 3+C#性能测算伴随插件。src/PerformanceTuner.Core为契约/协调器，src/PerformanceTuner.App为窗口/Dev客户端，tests为离线用例，.tools/ui-check为切档与日志，.tools/official-read-investigation/gcu-offset-access-2026-11-19为证据和新增contract-feasibility-review.json，docs为设计与本次方案核对。未提交推送，未创建工作树。

以下原文原字节保留为历史，不覆盖以上当前决策状态。

## GPU核心偏移：本机只读查询成功，完整写入尚未接通（2026-11-20）

- 用户已明确批准一次限定NVAPI只读采集；主线程按上一阶段已审入口核对哈希后执行一次，退出0。TEMP/TMP设在工程调查目录，使用捆绑Python -I -B；未回退或重试，未连接GCU、切档、写参数或读取EC/进程内存。
- 枚举到1张NVIDIA物理GPU，初始化、枚举、GPU类型/PCI/总线/槽位、一次GetPstates20 V3及卸载均返回0。P0 graphics偏移70000kHz（+70MHz），P3/P5/P8为0。P0不是官方模式编号，也未查询当前活动P-State；这些是驱动配置偏移，不能外推为实时频率、物理生效或三档各自档案值。
- 原始gpu-channel-probe-result.json已独占生成，SHA256为5DE5524C87E80426F092834C0E0D4AC80819C3BEE7730C837CDAF3009EC86B79；原唯一GETSTATUS的probe-result.json哈希4DBD886ED3A03EAB2804BB6F50961D7C73BD109DC29740E7EC2B75F9FF8B74F5保持。本次+70与旧帧150不是同步快照，不推断差异原因，不追加查询。
- 本机直接驱动只读查询已验证；官方目标handle对应、三档档案映射、非活动档保存和写入预期状态仍未闭合。产品MainViewModel的UnavailableOfficialOffsetSession与空store保持，尚未接通完整偏移编辑。上阶段52/52为工具离线结果，本阶段未改产品、未运行产品测试或GUI。
- 工程仍为WinUI 3+C#性能测算伴随插件。src/PerformanceTuner.Core为离线契约/协调器，src/PerformanceTuner.App为窗口/Dev客户端，tests为离线用例，.tools/ui-check为切档和日志，.tools/official-read-investigation/gcu-offset-access-2026-11-19保存本次驱动只读结果和审查，docs保存计划与分阶段验证。仅工作区写入，未提交、推送或创建工作树。
- 本次核对见docs/official-offset-gpu-read-2026-11-20-verification.json及docs/official-offset-real-channel-2026-11-20.md最新段。一次采集许可已使用，不重跑旧或新Probe。

以下为执行前的原文，保留原字节；其中“尚未实机运行/待许可”等只描述此前阶段。

## 核心偏移：直接驱动只读入口就绪，待专项实机许可（2026-11-20）

- 沿用完整办公/游戏/狂飙三档方案；非活动档只保存且不改实际模式或选用档案，活动档保存与GPU生效分别确认。产品偏移尚未修复，MainViewModel的UnavailableOfficialOffsetSession与空store保持。
- 新补查服务/WCF/旧分支共9个托管方法（828 IL字节、284条列表指令），重核原生setter166字节。数量为0可跳过写入返回true、上层丢弃GPU返回值均为条件性静态路径，未在本机复现；WCF所查入口仍转相同接收器，旧Intel/QC保存helper不能用于本机RamFan1p5。
- UI新增11个固定函数范围，Action字符串映射、实际主题赋值与最终序列化仍未闭合，不按候选拼写请求。GPU静态证据核对12范围1880字节；新gpu-channel-probe.py保留signed NvAPI_Status、逐卡身份和有效graphics/P-State条目，每卡只请求一次GetPstates20 V3，无回退、重试、设置API或服务连接。
- 主线程独立工具离线验证52/52通过（入口替身19、GPU纯解析16、UI解析13、证据比较4），12份Python语法无错。profile校验已改为统计实际IL列表并明确不独立重解码IL。代码审查和最终哈希见本轮verification；这些结果不是产品回归或硬件验收。
- 真实只读入口尚未运行，gpu-channel-probe-result.json未生成；旧唯一GETSTATUS的probe-result.json保持SHA256 4DBD886ED3A03EAB2804BB6F50961D7C73BD109DC29740E7EC2B75F9FF8B74F5。未连接GCU、读取GPU/EC/进程内存或写参数；完整三档写入仍缺非活动档保存和写入预期状态能力，不放宽Guard。
- 工程为WinUI 3+C#性能测算伴随插件。src/PerformanceTuner.Core为离线契约/协调器，src/PerformanceTuner.App为窗口/Dev客户端，tests为离线用例，.tools/ui-check为切档和日志，.tools/official-read-investigation/gcu-offset-access-2026-11-19为新profile/ui/gpu-channel工具与证据，docs为计划和核对报告。写入仅本工程，未提交、推送或创建工作树。
- 详情见docs/official-offset-real-channel-2026-11-20.md及同名verification.json。下一步须依用户AGENTS规则，取得限定驱动只读范围许可后再采集。

以下旧正文保留原字节，历史“本轮”等表述不覆盖本节。

## 核心偏移接入：保留完整三档方案，发送与读回缺口已定位（2026-11-20）

- 用户已再次确认完整原方案：办公/游戏/狂飙各自读取、编辑；非活动档只保存且不改实际模式或选用档案；活动档保存与实际生效分别确认，保留推荐失效、可信存储及预期状态核对。仅活动档 Dev 提议未采纳、未实施。
- 本轮从固定哈希官方界面 DLL 恢复7个原生函数，定位核心偏移滑块实际发送分支；该分支构造 Action 与 GpuCoreClockOffset 两字段对象，到达发送分支时交给 SendTopicToServer 动态调用点，没有目标模式/档案/Expected 成员。枚举9的字符串映射、实际主题及最终序列化未在此链独立验证；不外推全部服务能力。
- 服务补查18个明确方法（档案/路由14个，Setting路由4个），复核顶层14主题、RamFan1p5的17个Action及Setting的49个Action。私有整档读写helper已定位，尚未证实能通过消息保持模式/选择不变地保存非活动档单字段；恢复/默认化路径会重设字段或应用硬件，不能借用。
- GPU读回尾链补齐4段，核心getter会覆盖最终查询状态，已核下层-3失败路径可进入返回成功的出口；这是条件性静态证据，未实机复现。该接口不能用作实际生效确认，不能只调整返回封送或伪造成功快照。
- 主线程独立比对界面7函数、服务18方法、GPU新增4段/旧6段的源字节和哈希。GPU侧16项离线证据断言通过；新脚本仅做静态解析/语法核对，前阶段41项用例属于历史，本轮未运行产品构建/测试或宿主联调。
- 原唯一一次获准 GETSTATUS 的 probe-result.json 原始字节保留（SHA256 4DBD886ED3A03EAB2804BB6F50961D7C73BD109DC29740E7EC2B75F9FF8B74F5）。OperatingMode=2为Turbo狂飙，150仅属当帧当前档，非三档共同值。本轮没有再查询、写参数或读取硬件/进程内存。
- MainViewModel仍使用UnavailableOfficialOffsetSession和空store，偏移编辑尚未修复；完整原契约未满足，不放宽Guard。已有Dev三档切换与用户确认保持独立，不代表全部CPU/GPU配置验收。
- 工程为WinUI 3+C#性能测算伴随插件。src/PerformanceTuner.Core为离线契约/协调器，src/PerformanceTuner.App为窗口/Dev客户端，tests为离线用例，.tools/ui-check为切档和日志，.tools/official-read-investigation/gcu-offset-access-2026-11-19为本轮静态工具/证据，docs为计划和核对结果。
- 写入仅工程内工具、证据和文档；未提交、推送或创建工作树。详情见docs/official-offset-access-2026-11-20.md及同名verification.json。

以下为本次查询前的全部原文，按原字节保留为历史；旧阶段状态不覆盖以上进展。

## 核心偏移接入：静态保存链已定位，只读探针待许可（2026-11-20）

- 用户已确认 Dev 三档实际切换正常；已核对4份日志，最新会话游戏/办公/狂飙3次均 verified，服务、固件风扇模式及界面一致。仅见既知偏移 Unavailable 初始化失败，未见新增切档异常；不外推CPU/GPU全部参数已验收。
- 用户要求接通参数偏移。根因是 MainViewModel 仍使用 UnavailableOfficialOffsetSession，且可信 Source/store 未接入。本阶段只补协议证据和一次只读采集工具，产品偏移尚未修复，不隐藏已有错误或放开写入口。
- 固定哈希官方服务的4个指定方法已离线恢复并完整解码：UserSet_Mode_Detail 使用 GpuCoreClockOffset 修改当前档案；GpuFeatures 包装层范围0..200并丢弃GPU返回值；WriteProfileToJson直接写档案且只记录保存异常。现有缓存回包不能作为保存/实际生效或原子预期状态的确认。
- 主线程已独立重跑状态解析29/29、探针替身/内存集成12/12，6份PowerShell语法零错误；独立静态审查无确定阻断。相邻鉴权查询组件新增三档ProfileIndex及核心偏移/上下限白名单；只读Probe只准备一次GETSTATUS，固定来源/会话检查，认证仅内存，不发送切档或参数写入，不调用EC。真实探针和宿主联调尚未执行，须按用户规则明确范围再许可。
- 工程为WinUI 3+C#性能测算伴随插件。src/PerformanceTuner.Core为离线核心，src/PerformanceTuner.App为窗口/Dev客户端；tests为离线用例；.tools/ui-check为切档和日志；.tools/official-read-investigation/gcu-offset-access-2026-11-19为新增静态证据/只读探针；docs保存计划和核对结果。已有Dev切档源码与产品接线保持，未提交推送或创建工程外工作树。
- 详情见 docs/official-offset-access-2026-11-20.md 与同名verification.json；最新离线测试数和审查结论以该记录为准。

以下为前阶段原文，保留历史证据，不覆盖本节。

## Dev 切档接入已完成离线验证，待手动验收（2026-11-19）

- Dev 三档按钮已接通本机官方 GCU 的一次目标 Action、一次 GETSTATUS，以及独立固件风扇模式读回。服务和风扇模式都与目标一致才显示读回确认；普通启动仍仅查看，Dev 启动本身不连接服务，不解锁测算。
- C# 全量离线回归248/248通过（本轮16项过程边界用例），MQTT纯内存51/51通过，本机检查/入口/只读EC的纯数据和替身用例52/52通过。App Dev与Tests离线BuildOnly均0警告、0错误。主线程已独立重跑上述三组测试；PowerShell语法与XAML结构检查通过。协议、本机检查、C#客户端与启动入口的独立只读审查已完成，未发现确定阻断；UI已完成早前独立审查。
- 本轮未运行新版GUI、真实helper、GCU连接、宿主进程/端口/注册表查询或真实驱动调用。真实切档、GUI交互和实际进程超时回收仍待用户手动验收；服务/风扇模式确认不表示CPU/GPU完整配置已逐项验证。
- 仅固定官方版本与RamFan1p5：核对版本/哈希、监听归属、活动客户端和分支，选择不同于现有客户端的已登记身份，认证值只在helper内存使用。官方主界面在线或未知客户端时拒绝；请求最多发送一次，不重试、不回滚；可能已发送的异常/超时显示结果未确认。
- 工程为WinUI 3+C#性能测算伴随插件。src/PerformanceTuner.Core为离线核心；src/PerformanceTuner.App为窗口、Dev过程边界与日志；tests为离线用例；.tools/ui-check/gcu-mode-switch为协议、本机检查、只读EC和纯替身测试；.tools/build-environment为工程内构建/测试；docs为证据与计划。现有测算、偏移及存储Unavailable接线保持。
- 手动入口：.tools/ui-check/Start-Dev.ps1；日志：.tools/ui-check/dev-logs/；独立Dev输出：.build/dev/PerformanceTuner.App/。详见docs/dev-gcu-mode-switch-2026-11-19.md及同名verification.json。仅当前工作区写入，未创建工程外工作树，未提交推送；历史编号更正与原始证据保留。

以下原正文为历史记录，不覆盖本节。

## Dev 诊断日志已完成离线构建，待手动复现（2026-11-19）

- 用户反馈档位点击无反应，本轮只增加诊断能力；尚未复现、定位或修复切档根因。三档仍仅切换查看，生产不可用适配器和空存储不变。
- 通过 .tools/ui-check/Start-Dev.ps1 显式开启日志；普通启动默认关闭。Dev 窗口提供日志路径和“生成诊断日志”按钮，自动记录点击、Tag、选择门禁、属性通知、界面读回、绑定及异常。每次会话独立 .log，实时写入 .tools/ui-check/dev-logs，不自动上传，不主动采集配置、硬件或系统进程清单，不记录参数输入正文。
- App Dev 与 Tests 工程内离线 BuildOnly 均退出 0，0 警告、0 错误；主线程全量回归 232/232（新增 9 项日志用例）。GUI 接线由编译与静态检查覆盖，未启动新版 GUI、官方服务或真实硬件；用户手动复现尚待完成。构建和日志用例结果不表示 GUI 故障已修复。
- 工程为 WinUI 3 + C# 的独立性能测算伴随插件。关键目录：src/PerformanceTuner.Core/ 为离线核心；src/PerformanceTuner.App/ 为窗口、VM 和 DevDiagnosticLog；tests/PerformanceTuner.Core.Tests/ 为离线用例；.tools/build-environment/ 为隔离构建及日志；.tools/ui-check/ 为 Dev 入口与运行日志；.build/dev/PerformanceTuner.App/ 为独立 Dev 输出；docs/ 为设计、计划和验证记录。
- 详情见 [Dev 日志说明](docs/dev-diagnostics-2026-11-19.md) 与 [本轮验证](docs/dev-diagnostics-2026-11-19-verification.json)。未提交推送；历史 GUI/工具记录仅描述当时状态。

以下原正文保留为历史。

## Task 5 GUI 启动已发起并枚举到窗口，自动交互访问被拒，待手动验收（2026-11-19）

- 主线程复用 `.tools/ui-check/launch.json`，通过 `ProcessStartInfo` 启动工程内当前 self-contained 产品，PID 为 `27084`；两次窗口枚举均得到窗口 `4787090`，标题为“性能测算 · 离线基础”。
- 首次访问及重新枚举后的只读捕获重试均返回 `Computer Use was not approved to use app`。未取得截图或成功 UI 交互，已停止控制且未绕过；用户授权验收不等于工具已许可，GUI 交互仍待手动验收。
- 主线程交接时已精确核对进程路径且进程仍运行，保留给用户手动操作；本侧仅核对工程内证据并更新文档，未复查进程或窗口。证据见 [启动记录](.tools/ui-check/task5-2026-11-19/launch.json) 与 [验收记录](.tools/ui-check/task5-2026-11-19/verification.json)。
- 既有 223/223 离线结果保留；生产仍为不可用适配器与空存储，未接通官方服务或真实硬件。Task 6 的协议证据与专项许可门槛不变。
- 工程仍为 WinUI 3 + C# 独立性能测算伴随插件。关键目录：`src/PerformanceTuner.Core/` 为离线契约、协调器与展示状态；`src/PerformanceTuner.App/` 为窗口与 VM；`tests/PerformanceTuner.Core.Tests/` 为离线用例；`.tools/build-environment/` 为隔离入口与日志；`.tools/ui-check/` 为 GUI 启动配置和验收证据；`docs/` 为设计、计划及交付记录。

以下原正文按原字节完整保留为历史；其中“未启动 GUI”等仅描述当时阶段，不覆盖以上状态。

## Task 5 界面接线与离线验证完成，GUI 待验收（2026-11-19）

- 已接通核心偏移草案、官方确认值和同步状态。输入只改草案，Enter/普通失焦提交并去重，切换查看先取消未提交草案；未知不显示为零。
- 完成独立静态审查后的输入顺序、外部变化结束编辑、排队非法草案取消，以及退出未知结果提示修订。未知外部模式只锁自动应用，已有恢复/清理故障仍阻断退出。
- Tests 和 App 的工程内离线 BuildOnly 均退出 0，0 警告、0 错误；全量回归 223/223 通过（Task 4 的 214 项加本项 9 项）。两个修订用例先失败再通过；固定日志和验证边界见 [Task 5 交付报告](docs/official-offset-ui-task5-2026-11-19.md)。
- 本轮未启动 GUI、官方应用/服务或真实硬件，GUI 的焦点、辅助功能、后台与退出交互尚未验收。生产仍使用 UnavailableOfficialOffsetSession、三个不可用硬件相关适配器和空存储，真实同步未接通；Task 6 仍须协议证据与专项许可。
- 工程仍为 WinUI 3 + C# 的独立性能测算伴随插件。关键目录：src/PerformanceTuner.Core/ 为离线契约/协调器/展示状态；src/PerformanceTuner.App/ 为界面与 VM；tests/PerformanceTuner.Core.Tests/ 为离线用例；.tools/build-environment/ 为隔离入口与日志；docs/ 为设计、计划及交付记录。改动留在工作区，未提交推送。

以下正文原字节保留为历史；旧阶段待办和通过数不覆盖本节，也不构成 GUI 或真实接入许可。

## Task 4 测算保护已通过离线验收（2026-11-19）

- 测算先等待在途偏移保存结束，再暂停模式自动应用。开始采样前核对本轮固定的模式、选用档案、来源、协议版本和偏移。活动状态变化或影响不明时中断本轮。确认同一会话的其他档仅保存设置时，本轮继续。
- 报告提交前发现取消时，停止发布完成报告。提交后发现取消时，保留历史，返回无新推荐的中断结果，并在恢复记录中写明阻断启用的原因。写入和恢复时的预期状态核对由测试替身验证。真实接入须证明适配器能原子核对模式、档案与偏移。
- 离线编译和全量回归均以退出码 0 结束，编译 0 警告、0 错误，214/214 用例通过。回归包括排空保存、写入前拒绝、写入后冲突、无通知时读回发现变化，以及报告提交前后取消。日志位于 `.tools/build-environment/logs/`。[Task 4 交付报告](docs/official-enabled-intent-task4-2026-11-19.md)
- 工程是 WinUI 3 + C# 的独立性能测算伴随插件。核心流程在 `src/PerformanceTuner.Core/`，界面在 `src/PerformanceTuner.App/`，离线用例在 `tests/PerformanceTuner.Core.Tests/`，交付记录在 `docs/`。Task 5 的界面接线待办。Task 6 需要官方协议证据与专项验收授权。

以下内容为各阶段的历史记录。

## 最新状态：Task 3 偏移同步与离线测试完成（2026-11-19）

- Task 3 已完成离线编译与回归验证。修复编译期名称冲突、异步比较跨 await 使用 Span，以及测试枚举/假设不匹配；字节核对先异步读文件再断言，存储发布只在 expectedPrevious 存在时校验备份。
- 新增 .tools/build-environment/RunOfflineTests.ps1 与 Program 精确用例筛选（--filter）；使用工作区内 .NET SDK，并把 CLI/user/temp/cache 路径限制在工程目录。测试夹具数据写入工程内 .test-data/task2。
- .NET SDK 10.0.404；CompileOnly.ps1 -Project Tests -BuildOnly 成功，0 错误、0 警告（最终重建）；指定用例 1/1，通过全量回归 204/204；未知筛选返回非零。日志在 .tools/build-environment/logs/。
- 首次直接 dotnet run 时仅隔离了 DOTNET_CLI_HOME，未重定向 TEMP/TMP，并出现 ASP.NET Core 开发证书提示；未运行证书信任命令。不能据此声称首次尝试无工作区外写入；后续构建与测试通过隔离入口重跑。
- 本轮未启动产品程序/官方应用或服务，未调用真实硬件、未查询宿主、未联网；生产官方适配器仍 Unavailable，Task 4/5、UI 接线与真实同步未做。
- 工程仍为 WinUI 3 + C# 的独立性能测算伴随插件。关键目录：src/PerformanceTuner.Core/ 为离线契约与协调器；tests/PerformanceTuner.Core.Tests/ 为控制台测试；.tools/build-environment/ 保存隔离构建/测试入口与日志；docs/ 保存 Task 报告及静态记录。Task 1/2 和历史清理记录保持原文。

以下旧正文原字节保留；Task 2 等历史状态仅描述各自阶段，不覆盖本节，也不构成运行、构建或宿主联调授权。

## 最新状态：Task 2 安全关闭启用引用源码与静态复核完成，未编译/运行（2026-11-18）

- 已为 IPerformanceStore、JsonStore、JsonPerformanceStore 和测试内存存储增加按预期 RunId 精确清除指定模式 EnabledRunId 的路径。null 只匹配已关闭；只清除所选引用，不改参数、其他档或历史报告。旧报告/恢复证据仍需结构、来源、模式、参数及恢复一致性；普通读取、待写设置和当前文件仍严格验资格，只有结构与关联已验证的历史备份可放宽推荐资格检查以完成轮换。
- 原子发布沿用临时文件和 .previous.json，清理按最初读取字节比较并核对发布后 current/backup；清理后普通有效设置可以轮换结构和来源有效、但仅 Eligibility 失效的历史备份。此范围不提供跨进程 CAS，不代表可安全接入实时同步。
- StoreTests 新增 21 项源码，当前9类测试文本注册合计174，重复0，声明与注册相符。独立只读审查未发现明确实现错误；但未用故障注入覆盖原子替换提交后读回失败。仅作源码/注册/括号/指定 git 空白差异静态核对，未编译、未运行测试或产品程序。
- 工程仍为 WinUI 3 + C# 的独立性能测算伴随插件。关键目录：src/PerformanceTuner.Core/ 为离线契约与存储；tests/PerformanceTuner.Core.Tests/ 为控制台测试源码；src/PerformanceTuner.App/ 本项未改；docs/official-enabled-intent-task2-2026-11-18.md 和同名 verification.json 为本项交付与静态核对记录。Task 1 与工具清理历史保持原文。

以下旧正文原字节保留；旧阶段状态不构成本轮测试或扩大范围许可。

- 工程仍为 WinUI 3 + C# + XAML 的独立性能测算伴随插件；三个 Unavailable 适配器及 null store 不变，真实测算与官方双向同步未接入，124 个产品测试未运行。
- 第三次手动运行的脚本执行/项目保存已获日志核对；结果为 `no_candidates_in_limited_scope`，扫描 11825152 字节，候选/verifiedXrefs/函数均 0，stopReasons 为空。零候选正常提前 return，未进入 .pdata/函数反汇编/反编译；pdataEntries=0 不是 DLL 无异常表的证明。
- 零候选不是失败，也不证明无引用/绑定；仍无 handler、Profile 选择索引或官方同步契约。26/18/11 仅为旧候选连接编号，不是选择索引；不扩大扫描或重跑。
- 用户报告正常退出 GUI、手动精确名 CIM 查询无输出，并按已核固定哈希计划执行 14 项删除。主代理 `manual-cleanup-final-verification.json` 独立文件核对确认 14 目标不存在、7 保留文件 SHA 同前、Gpr/Rep 存在（仅元数据）；助手提升进程查询未执行，退出不是助手 fresh 进程核对结论。仅指定工具清理完成，不称全宿主无 C 盘写入或系统残留全清。
- 工具、英文临时副本及 session inputs 已删除；保留证据、历史脚本和分析项目。现有入口已退役、不能运行，本轮不重建缓存，不重试/重跑；输入已删，不建议现在运行依赖输入的静态 tests。isolation.json 原字节保留，Applied=false 仅历史准备快照。新报告见 `docs/ghidra-ui-xrefs-result-and-cleanup-2026-11-18.md`；本轮仅文件核对及文档/证据收尾，主代理已独立回读核对（DocumentsReviewPending=false）。

### 当前关键目录
- `src/PerformanceTuner.Core/`、`src/PerformanceTuner.App/`、`tests/PerformanceTuner.Core.Tests/`：离线契约、原生界面与产品测试源码；本轮未改。
- `docs/`：报告；`.tools/official-read-investigation/ghidra-ui-xrefs-2026-11-18/`：三次运行证据、成果、历史脚本，inputs 已删。
- `ghidra-projects/ui-name-xrefs-2026-11-18/`：保留的 UiNameXrefs.gpr/rep 分析项目，不是工具运行目录或数据库完整性验收。
- `.tools/ghidra-12.2-preparation-2026-11-18/`、`.tools/ghidra-java-2026-11-18/`、`.tools/ghidra-session-config-2026-11-18/`：保留来源/配置/日志等历史证据，相关工具包、解压文件和指定运行目录已删除。

以下旧正文原字节保留为历史；旧“当前/下一步/待重跑/工具保留/清理未完成”仅描述当时阶段，不覆盖以上状态，不构成新的运行授权。

## 最新状态：导入成功，名称校验已修待重跑（2026-11-18）
- 工程仍为独立性能测算伴随插件，三个Unavailable/null及真实测算/官方同步未接入保持；docs/保存报告，.tools/保存输入、脚本与证据，ghidra-projects/保留分析项目。
- 据主代理交接：第二次手动run-analysis.ps1返回0，headless.log确认Import succeeded/Save succeeded，UiNameXrefs.gpr/rep已创建，脚本已编译执行；但results/results.json为status=stop，stopReason=ASCII+NUL mismatch at OfficeCombox，scannedExecutableBytes=0；导入成功不等于分析成功，证据为manual-run-2-import-script-stop.json。
- 三名称原始ASCII字节符合，下一字节Office/Game为0x1C、Turbo为0x18，零结尾假设无根据；主代理仅将expected改为名称本身的US_ASCII字节，保留完整SHA/AMD64/ASCII数组等号校验，不改scanner，不从邻接字节推断metadata/handler。
- logs/attempt-2保留旧成果、脚本与日志；已准备run-existing-project.ps1对同一项目使用-process GamingCenter3_Cross.dll -noanalysis及后置脚本、results/attempt-3新空输出，不重新import，并检查results状态而非仅信exit0；target-name.static.tests.ps1已由主代理检查：旧脚本按预期失败、新脚本pass，仅源码/字节静态检查，见target-name-static-verification.json。尚未第三次运行，无refs/Connect/handler/索引结果，无产品测试或清理；以下旧正文仅作历史。

## 最新状态：手动运行路径故障已定位，入口修正已落盘，尚未重试（2026-11-18）
- 工程仍为独立性能测算伴随插件，三个Unavailable/null及真实测算/官方同步未接入保持；docs/保存报告，.tools/保存研究输入、脚本与证据，ghidra-projects/保留分析项目。
- 用户手动运行run-analysis.ps1报告退出1；主代理回读headless.log确认Headless startup complete后，ProjectLocator.checkLocalAbsolutePath报Path element starting with '.' is not permitted，原项目父路径含.tools；原session的projects/及results/为空，分析脚本未编译/运行，DLL未导入。
- 主代理已仅修入口的项目Parent及存在guard到工程内ghidra-projects/ui-name-xrefs-2026-11-18，项目名仍UiNameXrefs；新目录及README已创建，不等于已建Ghidra项目。输入/scripts/logs/results仍在原.tools session，-noanalysis、禁止外部库及七字节三名称范围不变。
- 主代理确认修正入口AST无语法错误；manual-run-1-failure.json及logs/attempt-1/原字节快照已保存，日志逐文件SHA256一致。project-path.static.tests.ps1已由主代理做静态回归：原字节旧入口按预期拒绝点目录、新入口输出pass；只读文件核对、不启动进程，结果存project-path-static-verification.json；用户尚未重试，不称映射取得、测试通过或清理完成；以下旧正文仅作历史。

## 最新状态：三控件分析已授权，自动审批服务失败，尚未执行（2026-11-18）
- 工程仍为独立性能测算伴随插件，三个Unavailable/null及真实测算/官方同步未接入保持；docs/保存报告，.tools/保存研究输入、脚本与证据。
- 用户已允许工程内建项目、导入准确GamingCenter3_Cross.dll并限定追踪三控件代码引用。官方文件复制前后及工程副本SHA256均为1DFDEF17B561D6A461DCC5CDF79182878D725504714DE26417A082AAF6C035C4，27214336字节、AMD64；输入复制已完成，不是目标导入或执行。
- .tools/official-read-investigation/ghidra-ui-xrefs-2026-11-18/已准备run-analysis.ps1、scripts/UiNameXrefs.java、输入核对及清理计划；固定Headless命令禁整DLL自动分析/外部库加载，仅筛特定七字节RIP LEA/MOV指向三名称，再限定候选函数核对。脚本未编译/运行，不是测试通过或已取得映射。
- require_escalated运行请求因自动审批接口HTTP403/额度不足未完成审查，工具明确未执行；这是审批服务失败，不是判定动作不安全。不绕过审批，不改用默认沙箱执行；run-approval-failure.json记录失败。Headless未运行、未建分析项目或取得引用/handler，无产品/硬件测试。
- 先前GUI启动成功是历史独立事实；本轮正常关闭按钮geometry unavailable、AltF4后窗口仍可见。未用完或退出，Java/Ghidra与英文副本尚未清理；成果/源码/必要证据保留，不提前删工具。恢复审批服务或用户指导后再继续，旧正文按历史理解。

## 最新状态：首次 GUI 启动成功，暂无活动项目（2026-11-18）
- 工程仍为官方控制台的独立性能测算伴随插件；三个 Unavailable 适配器及 null store、真实测算与官方双向同步仍未接入；docs/ 保存报告，.tools/ 保存证据及运行工具。
- 用户本轮报告“已经点了我同意”；主代理 fresh CUA 见主窗口 920598（Ghidra: NO ACTIVE PROJECT）及 Help 窗口 396406。主代理在 fresh AX 点 Tip of the Day 关闭按钮 11 后，提示消失；截图可见项目管理界面、NO ACTIVE PROJECT、Running Tools INACTIVE 和 Ghidra startup complete；此前捕获前景 ChatGPT 的截图不作验收。
- 主代理 fresh stdout 确认 Class search complete、User Je started Ghidra、Ghidra startup complete 及工程内 settings/temp/cache 目录；不记录毫秒数字，不从 SSL 初始化或 CA 加载推断已联网/已断网。
- 仅确认首次 GUI 启动成功，非目标分析、隔离或硬件验收；未重启工具、建项目、导入或执行 DLL、测试或清理，工具保持运行供下一阶段；目标导入/限定分析须明确范围许可，用完删除本次工具、临时副本/运行数据，保留成果、证据和源码。
- 新证据由主代理维护于 .tools/official-read-investigation/ghidra-gui-ready-2026-11-18.json，本侧不改该 JSON；以下旧正文原字节保留为历史，旧等待协议状态不再代表当前状态。

## 本轮停止点：首次使用协议待用户手动确认（2026-11-18，Java 保持运行，主界面未初始化，清理未完成）

工程仍为官方控制台的独立性能测算伴随插件；三个 Unavailable 适配器/null store、真实测算及官方双向同步未接入保持。

- 主代理获专项提升审批，对唯一工程 Java PID 10436 仅用工程 jcmd 做一次 Thread.print，退出 0。线程快照 .tools/official-read-investigation/ghidra-ascii-thread-snapshot-2026-11-18.txt 已由本侧限定只读回读：应用初始化停在 GhidraApplicationConfiguration.showUserAgreement，AWT 事件线程位于对应协议显示路径及 DockingDialog.setVisible，表明正等待首次使用协议，不是新日志解析错误；此前中文日志初始化故障已解除的限定结论保持。
- CUA 仅能观察父窗口 789522：disabled pane、截图 out-of-monitor、Raise 失效；未取得可读、可点击的协议界面或可用主界面证明。不能盲按同意，也不能改偏好绕过协议，协议尚未由用户确认。
- 当前唯一用户步骤：在已打开的 Ghidra User Agreement 中自行查看协议并手动点 I Agree 后回报；助手不代同意。用户不必重启或重新下载，不重新启动、重复采样或导入分析。主代理本轮停止在等待用户交互，Java/执行会话 91452 保持运行，不把停止调查写成已退出或清理完成。
- 主界面尚未初始化，未创建项目、导入目标、执行官方 DLL/目标分析、运行产品代码或 124 产品测试、提交推送或硬件操作；清理未完成。用后清理本次工具、临时副本/运行数据并保留工程结果、证据与源码的范围不变；无全宿主零 C 盘写入或强制断网保证。
- 关键目录：docs/ghidra-first-launch-2026-11-18.md 前置本轮停止点；.tools/official-read-investigation/ 保存线程快照及由主代理追加的结果证据；.tools/ghidra-session-config-2026-11-18/ 保存入口、配置及运行数据。主代理另行同步三个工具 README 和结果 JSON，本侧不改这些文件、不运行 jcmd 或宿主查询，只写既有三文档。
- DocReviewPending=false，主代理已独立回读本轮最新文档段及关联证据；仅表示文档/证据收尾，不表示协议已同意、主界面初始化、分析或清理验收。

以下原正文原字节保留为历史；此前“界面阻塞原因待核/继续排查”等属于之前阶段，当前停止点明确为等待用户手动确认首次协议，不自动触发新工具操作。

## 第4次中文日志初始化故障已解除（2026-11-18，GUI 可用仍待核，排查继续）

工程仍为官方控制台的独立性能测算伴随插件；三个 Unavailable 适配器/null store、真实测算及官方双向同步未接入保持。

- 据主代理最新交接，第4次日志已成功从真实 ASCII 副本 Generic.jar 加载 generic.log4j.xml；工程内 settings/ 下 application.log、preferences、script.log 已创建，stdout 出现 INFO Loading user preferences。此前中文路径导致的日志初始化故障在本次观察中已解除；这一限定进展不等于整体初始化或启动成功。
- 日志还有两条 FileChooser.homeFolderIcon WARN，不据这些警告推断主界面已经可用，也不把它们认定为界面阻塞根因。新窗口 789522 的 CUA 返回 disabled pane，截图 outside captured monitor；fresh AX 提供 Raise，但调用返回 no cached secondary actions，不能据此声称窗口已激活或主界面可用。
- GUI 可用仍待核，主代理正在进一步排查界面阻塞，当前阶段尚未结束。未创建项目、导入目标、执行官方 DLL/分析、运行产品代码或 124 产品测试、提交推送或硬件操作；清理仍未完成，不因日志初始化恢复提前结束或预写清理成功。
- 关键目录：docs/ghidra-first-launch-2026-11-18.md 前置本次日志与 GUI 边界；.tools/ghidra-session-config-2026-11-18/settings/ 保存已创建的运行设置/日志，入口与证据仍由主代理维护。以上新日志/UI 状态来自本轮交接，本侧不重读日志、核对窗口或运行任何工具，仅写既有三文档；最新内容待主代理回读，DocReviewPending=true。
- 无全宿主零 C 盘写入或强制断网保证。用后清理本次工具、临时副本/运行数据并保留工程结果、证据与源码的边界不变，最终运行和清理结果仍须另行确认。

以下原正文原字节保留为历史；其中中文日志初始化问题“未解决/尚待核”等描述仅属于之前阶段，不覆盖以上限定新进展；GUI 可用和清理仍未通过验收。

## 第4次授权启动已发起（2026-11-18，真实 ASCII 副本已核，主界面待核，清理未完成）

工程仍为官方控制台的独立性能测算伴随插件；三个 Unavailable 适配器/null store、真实测算及官方双向同步未接入保持。

- 主代理经明确审批，精确匹配工程内 JDK 路径后仅终止失败 Java PID 10156；旧执行会话 42102 退出 -1、6457 退出 1，fresh 提升核对 X: 已撤销。这是对应失败进程/会话及映射的限定结果，不是全部工具清理完成，也不是第4次 Ghidra 的退出码。
- 已实际建立并核对真实 ASCII 临时运行副本，实际根为 D:\Tools\Codex\ghidra-runtime-2026-11-18，内部直接包含 support/，不带 ghidra_12.2_PUBLIC 子目录；复制时 5324 文件逐项 SHA256 与工程 vendor 一致。入口已指向该根下 support\launch.bat，主代理静态回归通过；本侧不改入口、原配置、vendor 或证据，不运行回归。
- 经明确第4次启动审批已启动；按本轮交接执行会话 91452 仍持续，主界面尚待核。进程/会话启动与副本文件匹配不证明主界面可用、初始化成功或中文 URI 问题已解决，不预写成功。
- 主代理证据 .tools/official-read-investigation/ghidra-ascii-launch-2026-11-18.json 已由本侧只读回读，记录副本根、5324 文件匹配、PID 10156 已退出、两旧会话退出码、X: 不存在、入口静态检查及 ProjectCreated/TargetImported/CleanupCompleted=false；会话 91452 持续状态来自本轮交接，不是本侧宿主核查。报告最新段及后续 UI 结果仍待主代理回读，DocReviewPending=true。
- 未创建项目或导入目标，未执行官方 DLL/目标分析、产品代码、124 产品测试或硬件操作，不提交推送；清理未完成。用户用后清理本次工具、临时副本/运行数据，保留工程结果、证据与源码；X: 已撤销、失败 PID 已退出不能代替最终清理验收。无全宿主零 C 盘写入或断网保证。
- 关键目录：docs/ghidra-first-launch-2026-11-18.md 前置本次实际进展；.tools/ghidra-session-config-2026-11-18/ 保存入口、配置、静态回归与日志；.tools/official-read-investigation/ 保存主代理证据；工程外 ASCII 副本仅由主代理在专项授权范围处理，本侧只写既有三文档。

以下旧正文原字节保留为历史；旧副本未创建/未审批、错误子目录路径、入口拟修改、X: 待核及未初始化成功均属之前阶段，不覆盖以上最新交接，也不自动授权新动作。

## 首次实际启动尝试进行中（2026-11-18，未初始化成功，清理未完成）

工程仍是配合官方控制台使用的独立性能测算伴随插件；三个 Unavailable 适配器/null store、真实测算及官方双向同步未接入保持。

- 用户明确要求实际使用工具并用后清理。主代理首次 require_escalated 审批已明确说明工具可能发生必要 C 盘/系统写入、网络没有强制阻断；这是本次运行的专项许可，不是全宿主零 C 盘写入或断网保证。本侧只编辑本节及新报告，不执行工具、测试、联网或宿主查询。
- 第一次 cmd 入口退出 1，launcher-stderr.log 为 GBK 16 字节“此时不应有 <。”，stdout 为 0。主代理移除 cmd 字串内重定向，改为 ProcessStartInfo 标准流重定向、关闭 stdin、两路 CopyToAsync 并发追加日志；静态回归旧稿红/新稿绿不是实际启动、产品或硬件测试。vendor 未改、首次失败日志保留，均按主代理交接记录。
- 第二次已实际启动 Java；CUA 观察窗口 1180890，但 AX pane disabled、截图 outside monitor，不能证明可用主界面。日志 generic.log4j.xml 的 XInclude 报 Opaque part invalid character: 机，资源为含中文工程路径的 jar:file: URI。Alt+F4 未退出、AX 关闭按钮 geometry unavailable；经明确审批仅终止本次路径匹配的 Java PID 21964，不据此宣称全部工具或残留已清理。
- 第三次用临时 X: 映射工程启动，仍出现同中文 jar URI 错误，尚未初始化成功；运行器设置退出时由 finally 撤销映射，实际退出及撤销结果待主代理最终证据。主代理准备申请真实 ASCII 临时副本 D:\Tools\Codex\ghidra-runtime-2026-11-18\ghidra_12.2_PUBLIC，未确认复制或启动成功；入口当前临时 X: 路径后续拟在批准后改用真实 ASCII 副本，配置/vendor 原文件保留，不预写已完成。
- 未创建项目、导入或执行官方 DLL、开展目标分析、运行产品代码或 124 测试，未提交推送或做硬件操作。用后清理对象为本次工具、临时副本/运行数据，保留工程结果、证据与源码；清理未完成，最终范围及结果不能用尝试记录代替。
- 关键目录：docs/ghidra-first-launch-2026-11-18.md 保存本次阶段报告；.tools/ghidra-session-config-2026-11-18/ 保存入口、静态回归脚本、配置及运行日志；.tools/official-read-investigation/ 的新运行/清理证据由主代理提供，本侧不新增证据文件。最新实际结果及报告待主代理回读，DocReviewPending=true；本节仅交接，不是启动成功、清理或全宿主审计验收。

以下原正文按原字节保留为历史；旧“未启动/当前/下一步”均按所属阶段理解，不覆盖以上新状态，也不自动成为新动作。

## 运行隔离方案已只读核查（2026-11-18，当前阶段，未配置/启动）

工程仍是配合官方控制台使用的独立性能测算伴随插件；三个Unavailable/null、真实测算及官方双向同步未接入保持。

- 用户只允许隔离方案核查。现有入口仅调整子进程环境/路径，不是强制资源隔离；未确认当前存在可直接运行且同时满足指定工程外禁写与目标断网的环境，不把缺口说成所有方案不可行。
- 五个精确本地路径中WindowsSandbox.exe/WindowsSandboxClient.exe/vmconnect.exe/Hyper-V模块未找到，NetSecurity模块目录存在；不是Windows版本/可选功能/虚拟化或全机库存核验，也不是防火墙已阻断证明。不启用或安装任何功能。
- 微软文档确认Windows Sandbox可配禁网/共享目录权限，但底层存储和系统活动未核；AppContainer须真实profile/token/资源授权且状态路径未核，普通环境变量不等同它；防火墙仅阻网络、规则配置是系统改动，不提供写入隔离。未建立这些机制，不运行任何工具。
- docs/ghidra-isolation-feasibility-2026-11-18.md保存资料、推断和停止条件；.tools/official-read-investigation/ghidra-isolation-feasibility-verification-2026-11-18.json保存精确本机观察、来源、失败及限定哈希核对。根README/AGENTS仅前置交接，旧正文保留，现有入口/配置不改。
- 本轮无入口/Java/Ghidra/版本命令、测试编译、下载/安装、官方安装DLL/进程/服务/硬件调查、防火墙/ACL/注册表/系统PATH改动、旧分析重跑、Procmon复查、提交推送或新工作树；仅联网读取公开微软资料，显式写入只有工程内报告/JSON和根文档。124产品测试未运行，非全宿主零C盘写入审计。
- 保持不启动。新隔离环境或任何必要系统改动、首次运行、项目创建及目标分析均须由用户另行选择授权，不从本轮只读许可推导，不擅自放宽工程外禁写约束。

以下正文保留为历史；旧“当前/下一步”不自动成为新动作。

## 受控启动入口已准备（2026-11-18，当前阶段，未执行/启动）

工程仍为官方控制台的独立性能测算伴随插件；真实测算及官方双向同步未接入，三个Unavailable适配器与null store保持。

- 用户仅允许准备入口、不执行。新增 .tools/ghidra-session-config-2026-11-18/start-controlled.ps1：普通调用先停止；未来明确运行许可与显式开关缺一不可，开关本身不产生授权。入口只接受既有清单固定哈希；isolation.json原字节/Applied=false保持。
- 未来仅设置子进程的工程内目录、JDK PATH前缀、JAVA_HOME与Java参数，遇未核继承选项停止、不清空或打印内容。使用原版launch.bat的fg GUI，无目标、项目或任意参数透传，不自动导入或分析。stdout/stderr追加工程logs，原版自身NUL输出无法恢复；headless日志参数不用于GUI。
- projects目录只是预留，不能约束GUI后续选址；未创建或打开项目。网络未阻断、Java/原生注册表/所有系统写入与中文路径/JDK选择未运行核验，不保证零写C盘。
- docs/ghidra-controlled-entry-2026-11-18.md保存设计/计划/静态审查范围；.tools/official-read-investigation/ghidra-controlled-entry-ast-2026-11-18.json与ghidra-controlled-entry-verification-2026-11-18.json记录语法/文件核对。配置目录与两工具准备README已同步，旧正文保留。
- 本轮仅准备文件与只读AST/内容核对，未执行入口（含普通调用/dry-run）、Java/Ghidra/版本命令、测试编译、下载联网或官方安装DLL/进程/硬件调查，不重跑旧失败分析、不复查Procmon、不改系统PATH/注册表或vendor、不提交推送或建工作树；124产品测试未运行，限定文件核对非全宿主零写入审计。首次运行、项目创建、目标分析仍须另行许可，请先勿执行入口。

以下旧正文逐字保留；历史“当前/下一步”均不自动作为本轮待办。

## 工程内隔离配置清单已准备（2026-11-18，当前阶段，未应用/启动）

工程仍为官方控制台的独立性能测算伴随插件，真实测算及官方双向同步未接入。

- 用户仅允许配置准备、不启动或读官方DLL。本轮创建.tools/ghidra-session-config-2026-11-18/isolation.json、README及8类空目录，包含设置/缓存/临时/Java用户目录/应用数据/项目/日志位置；JSON不是脚本、官方工具不会自动读取，Applied=false，没有自动启动入口或vendor修改。
- 原版launch.bat先探测Java/运行LaunchSupport再读取配置；未来须由调用方在bootstrap前主动应用工程内环境和参数。主代理仅核对官方Java25文档的JDK_JAVA_OPTIONS引用规则/错误日志回退，未进行本机解析或运行测试，不擅自清空继承环境选项。
- docs/ghidra-isolation-config-2026-11-18.md保存本地日志/项目文档旁支及配置说明；.tools/official-read-investigation/ghidra-isolation-config-verification-2026-11-18.json记录路径/文本/文件哈希静态核对。两工具准备目录README已补后续状态，根旧正文保留。
- 配置未应用，网络未阻断，Java/原生注册表行为、全部写入隔离、中文路径运行兼容与继承选项优先级未核。目录/参数清单不能保证零写C盘；当前不具备可直接启动的保证。
- 未运行下载程序/版本命令、不读官方DLL/进程/硬件、不编译测试、不重跑IL/PDB/XBF或复查Procmon、不改系统PATH/注册表、不提交推送或建工作树；三个Unavailable/null、124测试未运行保持，限定核对非全宿主零写入审计。启动流程接入/首次运行/目标分析均需另获明确许可，请先勿双击原版入口。

以下旧正文逐字保留；历史阶段待办不自动执行。

## Ghidra与Java文件已准备（2026-11-18，当前阶段，未启动/配置）

工程仍为官方控制台的独立性能测算伴随插件，真实测算及官方双向同步未接入。

- 用户允许官方固定版本核对、下载并工程内解压；不含系统安装/PATH修改、首次运行或目标分析。Ghidra12.2 ZIP569712708字节、Temurin25.0.5+8-LTS Windows x64 JDK ZIP141285173字节，主代理独立回读均同官方SHA256；完整保留ZIP。
- Ghidra固定文档及application.properties要求Java25；JDK release版本/架构符合，实际兼容未运行验证。Ghidra原版文档/launch.properties与固定源码blob吻合，vendor文件未改；尚无启动器/隔离配置。
- .tools/ghidra-12.2-preparation-2026-11-18/expanded/ghidra_12.2_PUBLIC/为5324解压文件；.tools/ghidra-java-2026-11-18/extracted/jdk-25.0.5+8/为431解压文件。各目录README与来源/下载/解压记录保留；docs/ghidra-portable-preparation-2026-11-18.md及.tools/official-read-investigation/ghidra-portable-preparation-verification-2026-11-18.json保存汇总结论。
- 沙箱域名解析失败后获批同官方URL重试，失败不抹除；不换镜像。未启动下载程序/版本命令、不读官方DLL/进程/硬件、不测试编译、不重跑IL/PDB/XBF或复查Procmon、不提交推送或建工作树；三个Unavailable/null、124测试未运行保持。限定文件核对不是全宿主零写入审计。
- 本轮停止在文件准备。先别双击启动；工程内设置/缓存/临时/日志/项目库及Java用户目录/网络隔离须另获许可核对配置，首次运行与目标分析不能从本轮许可自动推导。

以下旧正文逐字保留；历史待办/旧当前阶段不自动执行。

## Ghidra工程内只读准备核对（2026-11-18，当前阶段，工具环境未就绪）

工程功能仍为官方控制台的独立性能测算伴随插件；真实测算/官方同步未接入。

- 用户仅允许检查工程内现有工具和写入隔离条件。按常见名称枚举1880个目录、9584个文件名，跳过.git、不跟随重解析链接；未发现Ghidra启动文件、java.exe/javac.exe或符合筛选规则的工具包。不代表非标准命名资源或工程外/全宿主均不存在，未运行版本命令。
- 没有本地Ghidra/JDK可核发布版本和启动配置；上轮master的目录覆盖项只说明候选能力，不是已配置或验证隔离。项目库、设置、缓存、临时/日志及Java用户目录须在未来选定版本逐项限定工程，网络/写入保证仍未核。
- docs/ghidra-local-readiness-2026-11-18.md保存库存与隔离缺口；.tools/official-read-investigation/ghidra-local-readiness-verification-2026-11-18.json保存枚举范围和文件核对。根README/AGENTS同步，旧正文保留。
- 本轮不联网、下载、安装、配置或启动工具，不读取官方DLL、不测试宿主/产品、不重跑IL/PDB/XBF、不复查Procmon、不提交推送或建工作树。三个Unavailable/null、124测试未运行保持；历史清理完成不变，限定核对非全宿主零写入审计。
- 本轮在环境缺口处停止。若继续，固定版本工具/JDK的下载与工程内解压、配置、首次运行及目标静态分析是不同范围，均不能从本轮许可自动推导。

以下原正文逐字保留，历史待办不自动执行。

## 原生静态工具公开资料复核（2026-11-18，当前阶段，仅资料，尚未运行）

工程仍是配合官方控制台使用的独立性能测算伴随插件；真实测算及官方双向同步未接入。

- 用户仅批准公开资料核查。Ghidra 官方资料与 x86 源码支持 PE/AMD64、反汇编、交叉引用、本地 C 风格反编译及 RIP-relative 地址处理；可作为下一阶段候选，不代表目标引用、Connect/handler、Profile 索引或同步已核实，也不能据无 CLR metadata 就确认某种编译器。
- IDA Free 官方页说明反编译为 cloud only，本轮不选它做禁止外传条件下的反编译；云端不保留数据不等于没有传出。本地反汇编的完整离线条件仍未核。
- Ghidra 默认设置/缓存/临时目录可能在工程外；公开 launch.properties 有绝对路径覆盖项，未来须按选定发布版本核对 Java 与全部写入目录。master README 当前列 JDK25，未选发行版、未查本机环境、未配置或验证隔离/禁联网，不能声称解压工具即满足不写C盘。
- 本轮不下载工具、不安装/运行分析器，不重读官方DLL，不做宿主/产品测试，不重跑 IL/PDB/XBF、不复查Procmon。三个Unavailable/null及124产品测试未运行保持；历史清理完成不变，不提交推送、不建工作树。
- 关键目录：docs/native-ui-static-tool-review-2026-11-18.md 保存资料结论与拟议停止条件；.tools/official-read-investigation/native-ui-static-tool-review-verification-2026-11-18.json 保存来源、失败、文档及限定文件哈希核对。仅上述新增资料/证据与根README/AGENTS同步，旧正文保留；限定文件核对不是全宿主零写入审计。
- 后续仅拟议先只读检查工程内已有工具/JDK及选定版本的写入隔离条件；下载、启动、读取目标做指令分析须另经用户确认。不自动广泛分析整DLL或猜扫11/18/26；可靠证据链不足即停，不将“没有识别出xref”解释为“没有引用”。

以下原正文逐字保留；旧“当前阶段/下一步”均为所属历史阶段，不自动成为本轮动作。

## 控件连接代码侧限定核对（2026-11-18，当前阶段，映射仍未取得）

工程仍是配合官方控制台使用的独立性能测算伴随插件；真实测算及官方双向同步未接入。

- 本轮已授权只读 code-side mapping 调查，不保证取得映射。主代理两份候选记录及两份 run JSON 均已由本侧回读，名称读者和直接字面引用读者退出码均为 0；本侧不重读官方 DLL、不运行读者。
- 准确 GamingCenter3_Cross.dll 为 27214336 字节，两次 SHA256 `1DFDEF17B561D6A461DCC5CDF79182878D725504714DE26417A082AAF6C035C4` 稳定且同旧；AMD64/无 CLR metadata 属先前已核身份，本侧不重核。三控件 UTF-8 各命中 1 次于 .rdata，RVA：OfficeCombox 8437690、GameCombox 8437664、TurboCombox 8437639；UTF-16LE 各 0。这是目标名称定位进展，不是生成 Connect 或 handler 映射。
- 三字符串起点的 literal64VA/literal32RVA 共六种直接形式均 0；未覆盖 RIP-relative/压缩元数据，不能称无引用或未绑定。没有可靠 Connect 入口，未全码段猜扫 11/18/26、反汇编、IL/PDB 重试或 XBF 重解析；通用 Connect/SelectionChanged 子串不能配出特定事件。
- 本轮一手资料按四次公开地址尝试封顶，仅一份 UWP Connect 正文；这轮未取得 fixed compiler 正文，不否定工程此前已有 compiler 资料复核。没有 handler、索引起点、保存通知或官方同步；不新增来源/方法、不再联网、不派生代理、不测试编译或执行官方目标。
- 目录说明：`docs/` 保存限定报告（本轮 `ui-code-connection-mapping-2026-11-18.md`，旧 XBF 报告仅追加）；`.tools/official-read-investigation/` 保存本轮 primaryJSON、两份候选 JSON、两份运行记录及主代理 verification。读者脚本、候选 JSON 和旧证据不改。
- 主代理告知 fresh verification 已保存：34 源码同前、官方 client 哈希稳定、原 XBF 结果/分析器/运行证据未变；本侧未代做这些核验。`DocReviewPending=false`，主代理已独立回读本轮四文档及证据；仅文档/证据收尾完成，不是映射验收。三个 Unavailable/null、124 测试未运行及 Procmon 已清理历史保持，不复查宿主、不提交推送；非全宿主零写入审计。

以下原正文逐字保留；其中旧“当前阶段/下一步/待办”按所属历史阶段理解，不自动成为本轮动作。

# 工程说明与协作约束

## 功能与当前状态

### XBF单次离线诊断已返回（2026-11-18，当前阶段，代码侧契约仍未核）

- 用户已批准固定核心库下载、现有SDK离线编译及两个精确资源各一次尝试。工程SDK10.0.404/runtime10.0.15可用；固定提交dbeadcd75f30fb8dea3109039e0082854cb9a89d的16核心文件及上游README/License共18文件Git blob逐项匹配，原文未改。首次沙箱下载域名解析失败，获批联网后完成，失败记录保留；不带入上游CLI/GUI/提取器。
- 离线空源restore/build均退出0，零警告/错误；仅编译分析器与核心库，未编译/运行产品或124测试。两个输入从既有工程PRI转储提取，大小/哈希同旧；各仅调用一次DisassembleRootNodeSection，不连调ReadRootNodeSection。模式资源4255字节返回412条诊断、区段0～4及8个命名快照；超频资源8142字节返回756条、区段0/1及26个命名快照，两进程均退出0。
- 模式页objname诊断同一对象栈顶部给出ComboBox：OfficeCombox/26、GameCombox/18、TurboCombox/11，并与connect原字节的小端数值一致；这些是候选解析器解释的连接编号，**不是Profile选择索引或模式编号**。Checked→IsEnabled及AliasName→Text仅是控件使能/模板显示线索，未取得handler、选择索引起点、保存通知或官方消息契约，不从诊断名称缺失推断未绑定。
- 报告：docs/xbf-offline-parse-2026-11-18.md；新目录.tools/official-read-investigation/xbf-offline-2026-11-18含不可改的vendor原文、两个inputs、analyzer源码/输出、results、logs、attempts及verification。源码34文件fresh哈希同前、18上游输入哈希未变、既有PRI转储哈希未变。根对象读取入口最终验证未运行，诊断快照不是完整对象树，也不是完整格式/安全或硬件验收。
- 所有显式写入/CLI缓存和临时目录均限定工程；本轮不读官方安装文件、设置、进程/注册表/服务/硬件，不重新采集、切档或复查Procmon。历史清理完成不变；三个Unavailable/null及真实测算/官方双向同步未接入保持，不提交推送、不建工作树，非全宿主零写入审计。后续代码侧映射调查需另获许可。主代理已独立回读七份本轮文档及复核JSON，verification.json的DocReviewPending=false（仅文档/证据收尾）。

### XBF候选工具资料复核已完成（2026-11-18，历史资料阶段，仅头部与源码，未解析实测）

- 只引用研究JSON：两资源前20字节均为XBF2.1，大小/哈希同旧，节点未解码。XbfTools仅研究用途、v2不完整；库对象保留ConnectionID，普通CLI输出不写该专用字段，不能只靠恢复XAML研究事件。
- 仅条件性推荐固定XbfFormat库保留对象ID及节点诊断（非原生机器码反汇编），仍需代码侧映射，非handler/索引/官方消息契约验收；当前无下载/编译/运行批准，后续须另询问，缺环境或失败即停。
- 详见docs/xbf-parser-tool-review-2026-11-18.md。主代理已回读三研究JSON、核范围及fresh 34源码哈希同上轮，非工具实测/完整安全审计。本侧仅改4文档、不复查宿主；主代理已独立回读四文档，DocReviewPending=false（仅文档/证据核对）。Procmon清理完成、三个Unavailable/null、124测试未运行、真实测算/官方同步未接入保持。

### 官方UI资源限定检查已完成（2026-11-18，绑定与选择契约未核）

- 只引用主代理既有JSON：准确主msix有372条目，独立资源候选仅resources.pri，不等于没有XBF。SDK生成完整PRI转储，助手仅审查模式选择/超频设置两个内嵌资源；6796个资源名、145个markup键，声明numScopes=95而XML子树元素94，差异原因未核。
- OfficeCombox/GameCombox/TurboCombox及页面名仅为资源字符串线索；未解码XBF节点流、未取得可靠事件绑定，不推断SelectionChanged未绑定，也不证明handler、当前索引、索引起点、模式号或服务消息契约。
- 详见docs/official-ui-profile-resources-2026-11-18.md。主代理记录包/PRI哈希稳定、主DLL身份与34源码同前；未重核16官方档案/UI/Profile/硬件或Procmon/注册表，上一轮清理完成状态不变。三个Unavailable/null、124测试未运行保持。本侧仅同步四文档、不读详细XML正文；主代理已独立回读四文档，DocReviewPending=false（仅文档/证据核对，不是绑定或硬件验收），小检查止步，后续路线需另议。

### Procmon专项清理已完成（2026-11-18，当前阶段，仅已授权新增残留）

依据同session（`.tools/official-read-investigation/procmon-session-2026-11-17/`）的`procmon-post-reboot-before-2026-11-18.json`、`procmon-post-reboot-cleanup-2026-11-18.json`、`procmon-post-reboot-final-2026-11-18.json`及原基线`before.json`，只引用主代理记录，不复查宿主。

- 用户报告已重启；主代理获批fresh核对Procmon进程0、`fltmc filters`退出0且PROCMON匹配0，两处新增键仍在。删除前再次核对进程/过滤/服务（SC1060）、原基线和键元数据并解析精确目标，获批仅用`Remove-Item`删除`HKLM\SYSTEM\CurrentControlSet\Services\PROCMON25`与`HKCU\Software\Sysinternals\Process Monitor`。独立final确认进程0、过滤匹配0、指定Windows/Drivers目录PROCMON*.sys0、两键不存在，原Sysinternals父键存在，`NewResidueCleanupCompleted=true`。
- final记录34产品源码fresh哈希同前，CSV9328字节且哈希同前；PML1892172字节，仅元数据确认存在，正文未读/解析/上传，**未核验PML字节完整性**。重启后未重核16官方文件或Profile/UI/硬件状态，旧官方文件哈希结果仅属历史。
- 36条动态分析及选择索引/保存通知/官方硬件同步未核的结论不变；三个Unavailable适配器/null store不改，124测试未运行。本轮主代理无新采集/切档/启动工具、强制卸载/强杀、自动重启、删文件或系统日志，仅已授权两键清理，非全宿主零写入审计。本侧仅同步指定5文档，不执行宿主核对或清理。
- **当前无退出、重启或采集待办**；已授权清理范围完成，证据保留，其他调查路线由用户决定。

以下11月17日阶段均为历史；其中“当前”“本轮”“下一步”仅指当时，不再作为当前动作。

### Procmon进程已退出，正常卸载受阻（2026-11-17，历史，当时清理未完成）

依据同session的`procmon-cleanup-before-2026-11-17.json`及`procmon-cleanup-final-2026-11-17.json`（原基线`before.json`）：用户报告已退出，主代理核对Procmon相关进程0。仅1次正常`fltmc unload PROCMON25`返回退出1、`0x801F0010`（`ERROR_FLT_DO_NOT_DETACH`）；失败后PROCMON25仍加载（0实例、Altitude385200）。CIM驱动查询0、SC query退出1060及指定Windows/Drivers目录的PROCMON*.sys0，均不能替代过滤驱动卸载核验。

HKLM服务残留`PROCMON25`与HKCU `Sysinternals\Process Monitor`设置仍在，原Sysinternals父键保留；未删键/文件、强制卸载或强杀、重开工具、重启或清系统日志，官方未改。主代理最终记录34源码、16官方文件及CSV哈希不变，PML和CSV保留、PML正文未读/解析/上传；仅限定核对，非全宿主零写入审计。原36条动态分析及选择索引/通知/硬件同步未核的结论不变。

用户不必再退出工具。本轮停止，不再尝试卸载或删键；仅在用户愿意、方便时自行保存工作并正常重启后，由主代理再专项核对过滤驱动和已授权残留，不保证重启本身清除设置，不自动重启、不新采集。本侧仅同步5文档，不执行宿主清理或复查。

### 36条过滤事件已分析，选择契约仍未核（2026-11-17，历史，当时退出待办已结束、清理未完成）

已分析 reviewed 中边界通过的36/36条事件：均为GCUService.exe（PID7376）访问MainOption.json；CreateFile/ReadFile/CloseFile各12次，SUCCESS30、END OF FILE6，未见Write/Flush/Rename/Delete或Mode3_Profile1/2访问。12次打开均为读取已有文件，ShareMode的Write/Delete不是写删；EOF不能称保存失败。没有用户切档时间标记，不将事件时序对应Profile-2/1，不据动态读取推断选择索引、字节内容、写入通知或硬件生效。

报告已生成：docs/official-profile-dynamic-trace-2026-11-17.md。范围仅三PID、七操作及UserPofiles目录；未捕获API/IPC、其他目录或通知，无事件不证明系统范围无访问。原PML完全未读/解析/上传，过滤外进程附加元数据不审查。stopped既有16文件两次哈希稳定同采前、34源码不变；主代理追加profile-switch-analysis-verification-2026-11-17.json确认CSV哈希未变、36/36通过、16文件/34源码fresh同采前。本侧只引用证据，不重复核对；这些只是已列文件状态，非全宿主零写入审计。三个Unavailable/null不变，真实索引/保存通知/同步仍未核。

当时的收尾安排（历史，现不再要求Exit）：清理未完成，保留原PML、CSV及净化/核对证据。用户下一步仅正常File→Exit关闭Procmon，官方不动、不重启、不手动删驱动注册表；主代理下一轮再专项只读核对，对照before.json在既有授权内仅清本次新增残留，不能删原有Sysinternals父键。本侧只写5文档、不执行工具或清理，不称已退出/卸载成功；不新增采集/切档/重试/调参建议，另选路线必须用户决定。

### 用户报告采集停止，过滤事件待导出（2026-11-17，先前阶段，导出待办现已完成）

用户原话“已停止采集，已回到Profile-1，底部显示36”，非fresh GUI或完整硬件恢复。已回读`manual-capture-stopped-2026-11-17.json`：工程`profile-switch.pml`存在、134217728字节，仅Get-Item元数据，未读/解析/上传正文；大小不证明事件条数或范围。15档案+MainOption共16文件两次哈希稳定且同采前，34源码不变，当时`profile-switch-events.csv`尚不存在，现已导出并生成reviewed证据（见当前阶段）。

当时下一步（现已完成）为用户导出当前过滤后显示事件至同session CSV；保持停止，不清空/关闭/重采，不覆盖或上传PML。主代理之后仅读CSV三授权PID/UserPofiles七文件操作元数据，不读无关命令行或settings.dat/LOG正文。主代理曾联网核对说明；本侧仅改四文档，不联网/切档/采集/输入/宿主查询/测试编译。清理未完成，真实索引/保存通知/硬件同步未验证，三个Unavailable/null不变，非全宿主零写入审计。

### 手动过滤预检已记录（2026-11-17，先前阶段，未采集／等待用户手动步骤）

用户手动核对过滤：IMG-001～004记录PID3616/7376/40520、7操作WriteFile/CreateFile/ReadFile/CloseFile/FlushBuffersFile/SetRenameInformationFile/SetDispositionInformationFile及精确`C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\`目录begins with Include；默认EventClass排除Registry/Network/Process/IPC/Profiling保留。

Architecture空规则仅指导取消勾选后用户回主窗口，未单独截图复核复选框。IMG-005显示`No events (capture disabled)`/`Backed by virtual memory`，不是fresh CUA或PML写入证明。Drop Filtered Events已勾、Backing Files的Use file named及完整工程profile-switch.pml路径均为用户确认。

用户明确回复“允许”短时本地PML可能含进程路径/命令行/用户名等附加元数据；不上传原始PML，不看无关进程命令行、settings.dat或日志正文。主代理普通CIM失败后获批提升，仅fresh只读核对4个已知PID的编号/名称/路径，三官方进程及Procmon35856身份均匹配旧记录，未读命令行/内存。

主代理已生成并回读`.tools/official-read-investigation/procmon-session-2026-11-17/manual-capture-preflight-2026-11-17.json`：15官方档案+MainOption共16文件两次哈希稳定，34产品源码匹配旧基线，PML不存在。本侧仅回读此证据，不重复宿主核对。

当前Profile未fresh核实。下一步用户先确认狂飙Profile1，若不同则停下回报，不自行切回；确认后只启动一次采集，手动1→2→1、每步短暂停留，最后停采集、保留事件并回报最终Profile/事件数；助手仅观察分析，不代操作、不改参数、不压力测试或反复切档。清理未完成，非全宿主/所有组件零写入审计；三个Unavailable/null不变，真实同步/索引未验证，未编译/测试/提交。

### 指定会话已接续，窗口最小化（2026-11-17，先前阶段，未开始该轮采集）

旧会话用户已取消截图层，随后补齐三PID、UserPofiles路径及文件操作过滤并应用；历史动作见`resume-latest-minimized-2026-11-17.json`，不代表当前最终状态。本轮主代理对Procmon4000162/官方3149474各一次fresh CUA读取均报最小化，无可用激活API、不绕行；无输入、采集、切档或开停工具。新证据`resume-current-window-check-2026-11-17.json`记录34源码哈希匹配、PML不存在。仅工程文档/证据改动，无编译测试提交，清理未完成，非全宿主零写入审计。下一步仅还原已有两窗口，不必再取消截图层或重开工具，不改参数/切档/采集，再核最终过滤、事件类别、丢弃过滤事件及记录路径。正式采集前仍需澄清PML额外进程元数据范围，既有许可不自动涵盖，本轮不问许可。

### 两窗口已还原，过滤补录受截图层中断（2026-11-17，先前阶段，未采集）

以下记录主代理实况；子代理仅同步文档，不复测宿主或GUI。主代理已生成并回读`.tools/official-read-investigation/procmon-session-2026-11-17/restored-filter-interruption-2026-11-17.json`：34产品源码哈希匹配先前观察、PML不存在；非采集或完整卸载验证。

- 用户已还原两个窗口；fresh CUA窗口仍为官方3149474、Procmon4000162。官方截图显示狂飙勾选/Profile-1，AX不可用；Procmon截图显示`No events (capture disabled)`/`Backed by virtual memory`，不据此称实际PML写入已确认。
- 普通CIM失败后按流程获批提升只读核对四个精确已知进程：Bridge3616、GCUService7376、Procmon35856、UI40520，路径与上轮一致；不读命令行/进程内存，不把普通CIM失败当作进程不存在。
- 已有PID7376/WriteFile及default excludes保留。setValue选PID并填3616后，Add AX点击误报目标位于dialog而非主窗口，Raise同类错误；改用fresh dialog screenshot-1坐标Add，列表新增`PID3616 Include`，仅对话框新增，未Apply/OK。
- UI40520仅填输入栏：setValue后报not settable，改坐标文本输入成功；两次Alt+a未添加。随后fresh截图见微信截图覆盖层，定向Procmon的Escape未关闭；不重复快捷键、不控制无关微信、不保存截图。覆盖层原因不能完全排除宿主输入，不认定微信数据被读取或保存。
- 未采集/切档、开或停工具、改官方参数，过滤未最终就绪。下一步仅由用户手动取消截图层（不保存），主代理再核界面并用坐标完成；不要求再还原窗口或打开控制台。
- C盘工具设置例外历史已批准，但主代理本轮无显式C盘写入或清理，系统自行写入未全审计；清理仍未完成，未查驱动/服务/注册表，仅可清本次新增残留、不误删原有项、不清系统日志、不擅自重启。产品/三个Unavailable/null不变，124测试未运行，无新编译/网络下载/提交/工作树。本侧仅写指定四文档，不执行工具或其他宿主操作。

### 指定会话交接已读取，窗口最小化待恢复（2026-11-17，先前阶段，未开始该轮采集）

已读取会话`01a1e7e4-88b7-75b1-976f-ffaea093d733`交接及根README/AGENTS。旧会话最后有效记录已确认用户打开官方模式页、狂飙Profile-1，并在`official-ui-ready-2026-11-17.json`保存三组件身份；随后在补进程过滤时因请求图片超过50张中断，后续“继续”未执行。此前“请打开官方控制台”已完成，不再沿用为当前待办。

本轮CUA fresh窗口清单找到官方控制台3149474与工程Procmon4000162，但两次目标界面读取均返回窗口最小化；当前工具API未提供该错误提示要求的激活方法，不绕行其他UI技术。助手输入0、未启动或停止采集、未切档、未重开工具；当前Profile/采集状态未重新核实，过滤仍未完成。下一步仅请用户还原这两个已有窗口，保留狂飙Profile-1、不改参数、不开始采集，再核实时界面并补过滤。清理仍未完成，本轮不复查驱动/服务/注册表，不称已清理。

证据`.tools/official-read-investigation/procmon-session-2026-11-17/resume-window-blocker-2026-11-17.json`保存交接来源、两窗口错误、PML存在性及34产品源码哈希核对；源码全部匹配先前观察。子代理因额度限流无交付、已关闭。本轮仅新增工程内JSON及同步四文档，未改产品/Unavailable/null、未编译测试、硬件操作或提交推送，不写工程外；非全宿主零写入审计。


### Procmon已可见停止，过滤未就绪（2026-11-17，先前阶段，未采集、当时待清理）

用户可见许可已获。主代理仅在隔离核对原PID28320精确工程exe后执行一次自带`/Terminate`；记录生成发生PowerShell `true`代替`$true`错误，随后fresh枚举确认实例0，不称完整正常收尾或驱动卸载。以`/NoConnect /AcceptEula /BackingFile`（完整路径引号齐全）及`WindowStyle Normal`重开PID35856；sky唯一可见窗口4000162，底部`No events (capture disabled)`。

已核`Drop Filtered Events`勾选，添加并OK应用`PID is 7376 Include`（fresh精确GCUService：`C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\GCUService.exe`）及`Operation is WriteFile Include`；默认排除保留，含Profiling/IPC/Process。网络按钮状态未核，官方UI/Bridge PID及其他操作白名单未补，非最终就绪。Backing Files中`Use file named`已选、完整工程`profile-switch.pml`路径可见，列表空、0 pending；主状态仍`Backed by virtual memory`，只确认目标配置，未确认实际PML写入。

未采集、未请用户切档。下一步仅请用户打开官方控制台并停在狂飙Profile1、不改参数，由主代理核UI+PID并完善过滤后再采集。session目录保留退出/可见启动JSON及工具截图/AX；fresh `visible-preparation-verification-2026-11-17.json`记录PML false、PROCMON*.sys 0、服务键0、工具设置键true，34产品源码全匹配基线。清理未完成，无强杀/重启/系统日志删除；产品UI/三个Unavailable适配器及null store不变，124测试未运行。本侧仅同步指定四文档，不改证据、不执行工具或写工程外。

### Procmon已发起隐藏启动（2026-11-17，先前阶段，未采集、当时待清理）

用户已允许临时Procmon必要的C盘驱动/工具设置写入；仅清本次新增残留，不误删原有项、不清系统日志、不擅自重启。Microsoft ZIP已获批准下载至工程，4.13签名Valid由主代理核实。主代理获准隐藏提升启动/NoConnect；最后仍找到工程exe的PID28320、Session1、窗口句柄0，sky无可见窗口，界面不可访问/未核。未发起采集或用户切档，不重复启动；可见交互窗口仍需用户明确同意，尚未显示。工具未确认退出/清理；产品UI/Unavailable/null不变，本侧仅同步四文档，不运行工具、不写C盘。

### 受控动态跟踪准备（2026-11-17，先前阶段，尚未采集）

用户已允许一次由用户手动狂飙Profile1→2→1、助手仅监测的动态跟踪。本轮仅检查工具帮助、两项ETW provider、可见窗口及已知进程名，未找到目标；不代表所有组件均未运行。logman的-pf为provider清单而非PID过滤；ETW通用PID过滤不能直接当内核文件/注册表事件的发起进程过滤。Procmon未在PATH及三处候选找到，运行其驱动可能写C盘，尚无该例外许可。因此未开跟踪、未请求切档、未安装或启动官方程序；实际索引仍未核，UI/Unavailable/null不变，仅工程内证据及文档改动。

### 官方主DLL索引名称检索完成（2026-11-17，先前阶段，实际索引未核）

已读取指定旧会话记录并在当前会话继续；此前未执行的同一路线只读检索现已成功。三索引名各命中UTF-8子串5次、UTF-16LE子串1次，get_/set_片段各1次且已包含在5次中；OperatingMode命中3/1，MainOption命中0/0。名称及PE区段定位不证明当前值、索引起点、存储或通知契约。主DLL两次读取哈希稳定，34源码与既有观察一致；子代理独立复核既有声明。只新增证据并同步文档，UI/Unavailable/null不变；未读settings.dat、凭据、注册表或进程内存，未测试编译、GUI、服务硬件、安装、提交推送或新工作树，不写工程外。

### 用户澄清与索引证据复核（2026-11-17，先前阶段，索引未核）

用户确认Whisper Mode为手动修改且截图不全，不归因切档副作用、不自动改回。已有枚举仅见主选项及15档、官方包两状态目录空；设置目录仅列名未读内容，未证存索引。四管理器与三项公开UInt32索引均仅声明，不代表已核实实现，实际值、当前管理器、映射及通知未核；桥接声明中的当前档案属防火墙，已排除。官方主DLL五名称Node动作上轮及本轮唯一重试均因高峰审批流断开未执行，非安全拒绝；不换工具或再试，待审批恢复再继续。本轮只同步三文档，产品UI/Unavailable/null不变；未编译测试、GUI、服务硬件、注册表、凭据、联网、提交推送或工作树。

### 用户切回狂飙Profile-1观察（2026-11-17，先前阶段，仅UI返回）

用户截图显示已回狂飙Profile-1，偏移150/650 MHz、短时CPU80W、PL4 165W；最上CPU栏80W但标题裁切，不单凭截图认定长时。两JSON记录51项两次哈希稳定，较Profile-2阶段仅Mode3_Profile1哈希变化，34源码不变，MainOption414字节全零及marker不变。Profile1/2仍同时Activated=true，Profile2的Activated变化未恢复。Profile1的GPU.WhisperModeSwitch由0变1；主代理仅在内存对当前完整字节唯一替换1→0，候选SHA256精确匹配前轮整文件，隔离该整文件差异，未写官方。原因及驱动效果未知，只确认UI/偏移显示返回，不称完整设置或硬件恢复；产品Unavailable/null不变。下一步先问用户切回时是否改过Whisper Mode（显卡静音），确认后再考虑不同来源的只读选择索引/通知调查；不要求继续切档、不视为其他操作许可，助手不自动改回。

### 用户临时选择狂飙Profile-2观察（2026-11-17，先前阶段，未观察恢复）

用户获许可自行临时选择狂飙Profile-2后提供SPC截图，显示CPU长时/短时65W、PL4 145W、GPU核心/显存0/0 MHz；非助手实时GUI，助手未操作。新JSON仅Mode3_Profile2档案哈希变化，已比较字段中仅Activated由false变true，未比较完整旧正文；Mode3_Profile1哈希不变，仍Activated=true、偏移150/650。现有4份Activated=true，同一模式也可有多个，不能据此唯一选择当前Profile，不猜语义或模式映射。49项（15档/34源码）两次哈希稳定，MainOption414字节全零不变、marker不变。已读CPU/GPU保存数值与截图吻合，选择规则/保存通知/驱动生效仍未核；产品仍Unavailable/null，同步未接入。未观察恢复，下一步请用户自行切回狂飙Profile-1并提供截图/回复，再由主代理只读核对；本侧仅同步文档。

### 狂飙Profile下拉列表观察（2026-11-17，先前阶段，列表观察完成）

用户仅展开狂飙Profile下拉。主代理JSON记录列表Profile-1～5、Profile-1高亮，页头仍为狂飙模式Profile-1；助手0输入，未切档。15官方档案/34源码哈希与上一阶段一致，MainOption414字节全零且哈希不变，marker不变。列表观察完成，选择规则/保存通知/驱动生效未核，同步未接入。下一步待询问用户是否愿意自行临时选择狂飙Profile-2（可能应用已有功耗/风扇/GPU参数），再观察SPC及档案变化；尚未获本轮切档许可，未切换或恢复，助手不代操作。本侧只读新JSON，仅同步三文档。

### 模式选择控件观察（2026-11-17，先前阶段，未完成）

用户仅打开模式选择页。主代理JSON记录页头狂飙模式Profile-1，仅狂飙勾选，办公/游戏未勾选；三行Profile下拉均显示Profile-1，办公/游戏视觉灰暗、狂飙活跃。上方配置Profile-1文本框及确定按钮用途未知，未点击。AX无文本，助手0输入/无切档；15档案/34源码哈希、marker不变，MainOption414字节全零。下一步仅请用户展开狂飙行下拉，不选任何Profile、不点上方确定/极致冷却，尚未执行；选择规则、驱动生效仍未知，同步未实现。本侧只读新JSON，仅同步三文档。

### 官方SPC可见基线（2026-11-17，先前阶段，未完成）

依据主代理fresh list_windows/get_window_state记录，无遮挡SPC界面直接显示狂飙模式Profile-1、核心150 MHz/显存650 MHz，仅与Activated=true的Mode3_Profile1数值匹配。JSON记录15档案/34产品源码哈希同先前基线、MainOption414字节全零、marker不变。无助手输入/activate/切档/改参数，未请求或观察用户Profile切换。下一步仅请用户打开模式选择页面观察Profile控件，不选其他模式/Profile；选择规则、驱动生效及同步仍未核实。本侧仅同步三文档。

### 官方Profile手动观察准备（2026-11-17，先前阶段，未完成）

用户专项允许一次由用户操作官方界面、助手仅观察界面与档案变化；助手不代切档、不改Profile或偏移。主代理sky fresh list_windows/get_window_state找到官方已打开唯一窗口，但截图被另一窗口遮挡、AX无文本，当前模式/Profile不可辨认；未点击或activate，尚未请用户开始切换，未取得有效UI基线、未核实Profile选择。准备请用户仅将官方窗口放到前台/SPC页、不改参数，待用户完成后继续。15档案基线StableAcrossRead=true，三个Activated=true仍为Profile1，核心/显存保存值依次100/410、70/350、150/650；MainOption414字节全零，无可读索引，不能当作界面选择或生效证据。

新增报告：`docs/official-profile-observation-2026-11-17.md`；主代理基线：`.tools/official-read-investigation/profile-observation-baseline-2026-11-17.json`（本侧任务只读）。本次仅同步三份文档，历史正文保留，不复制含不相关内容的遮挡截图；不执行脚本、重读官方文件或GUI/联网/服务/硬件/测试编译/提交推送/工作树，不新增源码、工具或依赖，写入仅限工程D盘。手动观察尚未完成，真实测算及官方同步仍未接入。

### 官方SDK资料与社区来源区分（2026-11-17，先前阶段）

用户要求实际继续操作后，本轮执行本地SDK/接入说明补查与公开厂家资料检索，不重复先前失败IL/PDB方法。安装树40目录/266文件筛出63文本候选和15归档，无直接SDK命名；准确主msix372条目中文档/SDK关键词命中4，唯一593字节HtmlHelper正文为Zendesk客服widget，未执行远程脚本。现有通用库XML/配置/安装文件不能当作GCU契约，其他内包未本轮展开。

子代理6组15表达式公开查询、7次页面回读（2超时），未取得厂家插件SDK/注册/三档保存通知文档；取得机械革命及Uniwill官方服务/联系入口但未联系厂家，不称全网没有SDK。主代理另核对新线索xteamlyer/open-revo公开社区仓库、根README及docs/README：有自身C#/WinUI3/C-ABI SDK导航，明确非厂家、定位为独立替代控制系统，不等于官方同步接口；SDK目录README读取connector失败，无重试，未读实现/下载或集成。

新增docs/gcu-sdk-local-document-sources-2026-11-17.md、docs/gcu-official-sdk-public-sources-2026-11-17.md及.tools/official-read-investigation/sdk-local-candidates/package-documents-2026-11-17.json、sdk-public-search-2026-11-17.json、sdk-community-reference-2026-11-17.json、sdk-sources-before/verification-2026-11-17.json，分别保存本地分类/包正文身份、公开查询/失败、社区身份区分和收尾核对。本轮只新增文档证据并同步根文件，UI/34产品源码/三个Unavailable+null store保持，124测试未运行，未编译/GUI/切档/官方目标执行/硬件/服务连接/凭据进程注册表读取/安装/提交推送/工作树，不写工程外。真实测算及官方双向同步仍未接入，文件级核对不是全宿主零写入审计。

### Profile选择与保存通知静态核对（2026-11-17，先前阶段）

用户同意限定核实Profile选择/保存通知。本轮新定位RamFan1p5的LoadProfileFromJson、WriteProfileToJson、UpdateStatusToClient三方法，复用系统PE元数据/opcode读取方式检查文件头：读取入口低2位0，写入入口fat头大小5（参考dotnet源码要求3），通知入口tiny头声明38字节但第一指令unknown_opcode；持久reader运行1次退出3、stderr空，不称完整IL或协议核实，不重试此前GCU/MQTT/PDB/GPU失败方法。公开平台源码通过已有GitHub连接只读获取，web搜索404；未下载依赖或执行官方目标。

独立子代理只读MainOption/ModeProfile两精确类型，20字段/1属性，reader1次退出0、stderr空。三档Gaming/Office/TurboProfileIndex为公开UInt32字段，OperatingMode为UInt32属性；Activated为公开Boolean字段。它们不是枚举，精确Mode TypeDef匹配0，没有读DefaultValue/字段值/访问器body。声明不能证明索引起点、Activated优先级、当前使用的实现、模式映射或保存通知契约，真实读取显示与双向同步仍未接入。

新增docs/official-profile-selection-notification-2026-11-17.md、docs/official-profile-schema-2026-11-17.md及.tools/official-read-investigation/profile-notification-static-*、profile-schema-*、profile-selection-notification-before/verification-2026-11-17.json，保存主/子静态工具、结果、运行和文件核对；不复制官方组件或凭据。UI/34产品源码/三个Unavailable+null store保持，124产品测试未运行，不编译/GUI/切档/服务连接/硬件/进程注册表查询/安装/提交推送/新工作树，不写工程外。停止本轮方法路线，下一阶段需不同来源的SDK接入说明或另行明确范围的动态证据；文件级哈希不是全宿主零写入审计。

### 三档偏移界面与保存档案对照（2026-11-17，先前阶段）

仅记录用户办公/狂飙截图和前轮游戏窗口观察交接，并重新只读核对已有快照中的15个官方档案。办公Profile-1显示核心/显存+70/+350 MHz，游戏+100/+410 MHz，狂飙+150/+650 MHz；数值分别唯一匹配Activated=true的Mode2_Profile1、Mode1_Profile1、Mode3_Profile1。15个档案本轮读取前后哈希稳定、与11月16日快照一致；这只是保存值来源的数值相关性，不是模式编号/多Profile选择契约、驱动生效值或官方保存通知验证，不能按此生成写入映射或硬编码截图值。

新增docs/official-offset-ui-evidence-2026-11-17.md（两张截图身份与证据层级）、docs/official-offset-profile-correlation-2026-11-17.md（对照及未知项）、.tools/official-read-investigation/official-offset-profile-correlation-2026-11-17.json及official-offset-profile-correlation-verification-2026-11-17.json（本轮读取及收尾核对）。仅同步文档/分析记录，产品/UI/三个Unavailable适配器及null store不改；124个产品测试入口未运行，未编译/GUI/切档/官方目标执行/硬件/服务连接/网络/依赖安装/提交推送/新工作树，不写工程外。上次被拒绝的MQTT连接不重试。真实读取显示、锁频和双向同步仍未接入；本轮文件级哈希核对不是全宿主零写入审计。

### GPU 返回尾链与锁频公开契约（2026-11-16，先前阶段）

复用已核对iced-x86/PE helper，仅新增读取GPUInfoDLL.dll!0x1915B0–0x1915D1已定位runtime范围（33字节/8指令），静态decoder退出0、stderr为空、范围字节/内部边界完整；正常ret路径只改RCX/flags、不写RAX及无下级call，保留六导出此前AL赋值。失败分支jmp0x191C64在范围外未追，不称全控制流/异常终止或完整ABI验收。另回读原metadata reader36–41完整GetParameters循环无序号过滤；两偏移setter结果只有sequence1/2没有返回sequence0行，在该提取范围内无挂在返回行的FieldMarshal描述符，未重新运行metadata工具。默认bool封送与原生宽度/失败高位仍不能安全匹配，不启用I1/产品封装。

子代理完整核对已验证nvapi.h和固定提交51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e的公开nvapi_interface.h（blob2d1d252d222f1424c79e110958241361872a21cb、31781字节），524派发表项全部解析无遗漏/重复，目标0x39442CFB匹配0；两文件未找到可靠对应的锁频结构。0x2030C字面量缺失不能排除宏生成版本，不按大小猜身份，不宣称厂家没有API。锁频单位/字段/零值解除/恢复及官方三档同步仍未知，停止本轮限定范围。

新增.tools/official-read-investigation/native-gpu-return-tail-*（一个reader、结果/run/stdout/stderr、findings/verification）和native-lock-public-contract-review-*侧证据；docs/gcu-native-gpu-return-tail-2026-11-16.md及docs/gcu-native-lock-public-contract-review-2026-11-16.md存两报告。主代理回读两子交付哈希一致，源码34/官方档案15/官方目标5/旧证据56项基线核对；包48项及attempt marker不变，详见native-gpu-return-tail-verification-2026-11-16.json。只导入分析器不执行官方DLL、不查进程/注册表/凭据或连服务/硬件，UI/产品/三Unavailable/null store保持，124测试未运行，不编译/GUI/提交推送/新工作树/工程外写入；哈希不是全宿主零写入审计。

### GPU 参数单位与读回核对（2026-11-16，先前阶段）

只读NVIDIA公开nvapi.h快照（1393432字节，SHA256 9F301D0B362A017143D833CCB64D55B2D9CBD6A5C9705C11032C1D74335A6858，git blob 3a3a023c4f0562c8f76fa7c523062c7a6ad0c19f匹配）及common头相关范围。公开Pstates20频率delta单位为kHz；按Windows x64 4字节标量/枚举、pack8静态推导V1/V2为7316/7416字节，版本0x11C94/0x21CF8/0x31CF8与本机偏移入口对应，支持偏移外部MHz、内部乘1000的条件性静态推论，非编译器布局或硬件验收。锁频0x2030C结构不匹配，不能套用单位或零值恢复语义。

核心/显存getter分别读相对结构0x28/0x54固定clock槽，已解码路径未见查询后域/有效条目数核对；核心getter也未检查最终查询状态。查询GPU性能状态不等于读取官方三档保存值，不复制一份值到三个模式，不称同步完成。公开Unload只说明引用计数/资源生命周期，不是频率或偏移恢复契约。子代理两交付及四输入哈希回读一致，主代理复核六导出AL赋值后均调未覆盖0x1915B0；默认bool封送与完整原生返回位/描述符未核实，不直接选I1或生成封装。

新增docs/gcu-native-gpu-unit-readback-2026-11-16.md、docs/gcu-native-gpu-abi-readback-review-2026-11-16.md与.tools/official-read-investigation/native-gpu-public-*（公开头快照/单位布局事实/最终验证）、native-gpu-abi-readback-review-*证据。源码34/官方档案15/官方目标5及旧证据51项哈希回读一致；最终逐项见native-gpu-public-unit-verification-2026-11-16.json。原沙箱公开下载套接字失败退出1，批准后工作区下载退出0；未系统安装、执行官方目标、连服务/硬件或新增编译测试。产品/UI/三个Unavailable/null store保持，124测试入口未运行，不提交推送/新工作树，不写工程外；文件核对不是全宿主零写入审计。

### GPU 有界可靠反汇编（2026-11-16，先前阶段）

已授权的iced-x86 1.22.0 wheel已下载并仅在工程.tools/iced-x86展开，849660字节/发布SHA256及48成员RECORD/哈希/无额外包文件核对；已导入分析器但未加载执行官方DLL。初稿Python网络获取失败退出1，保留历史；后续PowerShell下载大小/哈希匹配，离线展开退出0。6次静态decoder均退出0：主代理6调参导出（1147字节/256指令）及5一层包装根的13区间（1067字节/267指令）；子代理2初始化/清理导出、5直接目标及10新增分片（1417字节/346指令）。首轮callee与补片不可重复计数；decodeComplete只指范围字节/内部边界，普通branch/fallthrough补齐不包含间接目标、下级call或异常流。

锁频读取第二参数所指32位值，零/非零构造不同结构并按index取全局句柄；偏移setter乘1000但该范围用首句柄未见使用index，getter呈除1000形态。核心getter未见最终查询状态检查，不能仅凭返回真接受读数；零锁频值不是安全解除/恢复契约。公开NVIDIA派发表匹配GetPstates20/EnumPhysicalGPUs/Unload及InitNV后三步DRS CreateSession/LoadSettings/GetBaseProfile常量；实际间接指针、单位/结构/安全边界仍未核实，不把DRS配置当锁频初始化或官方三档同步。

fresh回读源码34/官方档案15/官方目标5/被动attempt marker一致，子代理15交付及verification自身固定哈希匹配，分析包48项无额外文件。详见docs/gcu-native-gpu-disassembly-2026-11-16.md、docs/gcu-native-gpu-cleanup-disassembly-2026-11-16.md和.tools/official-read-investigation/native-gpu-disasm-verification-2026-11-16.json。新增.tools/iced-x86及native-gpu-disasm-* reader/结果/日志/参考/验证；UI/产品/124未运行测试/三个Unavailable+null store不改。未系统安装/改PATH、官方目标执行/硬件/连接/编译/GUI/提交推送，不写工程外；文件级哈希不等于全宿主零写入审计，真实锁频和官方偏移同步仍未接入。

### GPU 可靠静态来源补查（2026-11-16，先前阶段）

本轮未重跑失败IL/PDB。PATH与已知Git/bundled runtime位置未找到可用反汇编器，只限已查位置；成功获取LLVM llvm-objdump、Microsoft x64 ABI和iced-x86发布者文档。已确定约849.7kB Windows wheel候选，记录发布页SHA256及无provenance状态，尚未下载/安装/导入使用，需用户同意工作区限定工具获取后才做可靠反汇编，不自行写字节解码猜参。子代理只读3个磁盘归档＋1个准确内包的395中央目录条目，GPU来源名0；主msix内包无.h/.hpp/.lib/.pdb，其他13包/通用依赖内部及条目正文未覆盖，不宣称官方无SDK。两个reader各退出0，主代理回读v2交付9项哈希匹配，首轮/快照保留；详见docs/gcu-native-gpu-tool-sources-2026-11-16.md、docs/gcu-native-gpu-archive-sources-2026-11-16.md，.tools/official-read-investigation/native-gpu-tool-*、native-gpu-archive-*保存来源/reader/结果/运行/验证。产品源码34/官方档案15基线哈希一致，UI/三个Unavailable/null store不改，124测试未运行；未编译/目标执行/硬件/连接/凭据读取/安装/提交，所有新增写入限工作区。

### 显卡原生参数与调用方核对（2026-11-16，先前阶段）

静态元数据读取成功：GCUService 的 GPUTypeClass 18 条 GPUInfoDLL P/Invoke、NVControlSetting 类型 1 条声明；核心/显存偏移 setter 托管签名均为 bool(uint index, ref int offset)，GPU 导入声明 StdCall/PreserveSig，参数无显式 marshal descriptor，不代表原生 ABI/单位/范围/读回核实。对一个此前未探测的 SetGpuCoreFreqOffset wrapper 仅一次 body-header 读取失败（BadImageFormatException、退出 3），不继续同类重试；参数 reader 退出 0，不当硬件验证。子代理限定 4 个 EXE 的 1640 方法名/1684 引用名/66 PInvoke 检索命中 0，7 旧清单命中 0；40 目录/266 文件名未找到 GPU 头文件/说明/PDB 实体，未覆盖归档/所有 DLL/动态调用。_NvAPI_Unload 只是清理命名线索，非锁频解除契约，InitNV 属另一 DLL；锁频参数、初始化/解除及官方保存通知链仍未知。详见 docs/gcu-native-gpu-contract-2026-11-16.md 与 docs/gcu-native-lock-consumers-2026-11-16.md；.tools/official-read-investigation/native-gpu-contract-*、native-lock-consumers-* 存 reader、结果、失败/运行/哈希记录。主代理核对子任务最终 14 交付哈希一致，源码基线34、官方档案15及读取官方文件哈希一致，attempt marker保留不重连。产品/UI/三个Unavailable/null store不改，124测试未运行；不执行官方目标/硬件/连接/凭据/安装/编译。首次仅查当前分析shell自身PID取得PowerShell路径，已记录并改用PSHOME，不查询官方进程。只写工作区，不提交推送。

### 原生导入导出与调用引用（2026-11-16，先前阶段）

已完成主 EXE/DLL 的静态 PE 导入/导出及 IAT 引用字节候选读取。EXE 唯一导入并在已知入口跳转到 GamingCenter3_Cross.dll!RHBinder__ShimExeMain；主 DLL 196 个普通导入、0 延迟导入、2 个启动/COM 命名导出，不是已证实调参 SDK。194 组引用只是字节候选，不是核实指令边界或 GCU 调用链。子代理完整导出表发现 GPUInfoDLL 的读/设偏移及明确 SetNVGpuCoreLockFrequency/SetNVGpuMemoryLockFrequency；名称存在不等于 ABI、单位、解除/恢复、官方保存同步或硬件支持已经核实。PDB 辅助读取因跨块目录超出支持退出 1，未读 identity/方法符号，未完成匹配/定位；失败 reader 未验收、不重复运行。详见 docs/gcu-native-call-reference-investigation-2026-11-16.md 和 docs/gcu-native-backend-exports-2026-11-16.md；.tools/official-read-investigation/ 下 native-main-*、native-symbol-*、native-backend-* 保存 reader/结果/失败证据，新增 native-main-verification-2026-11-16.json。收尾回读 34 源码基线、15 官方档案、4 官方二进制哈希一致，子任务 9 交付哈希匹配；仅文档/静态工具改动，UI、三个 Unavailable 与 null store 保留，124 测试未运行，未编译/安装/执行目标/连接/硬件/凭据读取，attempt marker 保留。实时偏移/同步/锁频/CPU 调校仍未接通。

### GCU 插件初始化补查（2026-11-16，先前阶段）

已补查此前未分析的UWP主入口与DefaultTool候选，不重复失败GCU方法。包manifest指向GamingCenter3_Cross.exe/App，主EXE及27MB主DLL均HasMetadata=False，现有托管IL路线不适用；安装目录同名文件哈希与包内一致，不当运行状态。子代理DefaultTool元数据可读（WPF3.0.0.11/M2Mqtt4.3.0.0），有GetBridgeType/GetPluginPath/SetClient，但仅一次SetClient解码失败退出3，未证明是第三方SDK示例或注册契约。主代理回读5项交付哈希一致，不称运行重测。报告`docs/gcu-plugin-entry-investigation-2026-11-16.md`及`docs/gcu-defaulttool-plugin-investigation-2026-11-16.md`，证据/两个新reader在`.tools/official-read-investigation/gcu-plugin-*`和defaulttool-*。34源码/15档案哈希不变，UI/三个Unavailable+null store不改，124测试未运行；不执行目标/连接/凭据读取/安装。实时读取/同步仍未接通，停止重复同类元数据失败，需不同来源的SDK说明或另行明确范围的原生静态分析。

### GCU 控制链路调查（2026-11-16，先前阶段）

用户建议通过GCU研究，本轮静态确认GCUBridge的服务/MQTT及客户端分类结构、GCUService的WPF/档案/硬件后端声明。新线索有Bridge._PluginClient、Service.PluginInfo.sPluginPath、BridgeType.Standard/SDK、App.Recieve/ServiceRecieve和LaunchAllPlugins；不能当作已可用SDK。GCUService P/Invoke声明GPUInfoDLL.SetNVCoreFreqOffset/SetNVMemFreqOffset及CPU Intel调校引用，偏移不是锁频，直接硬件调用不保证官方保存/通知。新八入口方法两组各4次静态失败，未读通注册/参数契约。包manifest仅证实AppService/托盘fullTrustProcess；安装脚本文本安装GCUBridge，不能称GCUService也是Windows服务。子代理额度故障未产出，主代理完成有界安装检查，不宣称独立审查。详细报告`docs/gcu-control-chain-investigation-2026-11-16.md`，新增两静态脚本及清单/IL/verification在`.tools/official-read-investigation/gcu-*`。34源码/15官方档案哈希不变，UI/三个Unavailable+null store不改，124测试未运行；未执行目标/安装脚本、查注册表/进程、读取凭据内容、联网或重连。

### 服务端客户端标识校验静态调查（2026-11-16，先前阶段）

独立静态复核确认未执行目标或解码凭据值，不把磁盘依赖当运行broker身份。本轮限定只读发现Bridge声明引用MQTTnet2.8.5.0，独立MQTTnet.dll的ValidateConnection完整解码（26指令/1分支）：无验证回调返回0，否则调用应用验证回调后返回context.ReturnCode。它不提供本机拒绝条件；Bridge真正ValidatingMqttClients/本机与远端校验三项方法体读错，启动与验证闭包两项IL解码失败，共5项，最终非零退出（shell观察1），没有猜参数/解壳/执行目标。详见`docs/official-server-validation-static-investigation-2026-11-16.md`，`.tools/official-read-investigation/server-*`含限定脚本、inventory、IL及verification。未读取字面量或凭据内容、未连接/重试、未改官方文件或UI/产品源码；34源文件哈希不变，三个Unavailable+null store保留，124测试未运行。拒绝根因、实时偏移与同步仍未核实，本次静态调查停止，不以试标识/密码或查询绕过缺口。

### 官方客户端标识静态核对（2026-11-16，先前阶段）

独立静态复核未发现前缀/密码原文输出或连接执行路径；已收紧异常日志，最终解析退出0。用户同意拒绝后的只读静态核对，已完成限定托盘ClientConnection方法解析：ClientId是固定前缀＋常量10，前缀10字节含1个下划线，最终12字节（未输出原文）。官方标识也含下划线，不能简单把上次拒绝归因于下划线；固定格式/身份关联等原因尚未证明。仅在包/组件哈希及指令锚点匹配后读取唯一非秘密ClientId前缀并记录形状，其余字面量/凭据内容不读，未加载/执行官方组件或连接服务。辅助脚本生成曾有语法错误，修正后静态解析退出0、145指令/8分支边界核对；不是测试通过。证据在`.tools/official-read-investigation/clientid-*`，详见`docs/official-clientid-static-investigation-2026-11-16.md`。不复制官方固定标识，避免挤掉既有客户端；原attempt marker/result保留不重跑，34产品源文件未改，UI/三个Unavailable+null store不变，124测试未运行。

### 官方状态被动接收（2026-11-16，先前联调阶段）

用户专项允许的一次本机被动联调已执行并停止：127.0.0.1:13688收到MQTT CONNACK返回码2（客户端标识被拒绝），11ms后socket关闭；实际仅发CONNECT，没有订阅、查询/PUBLISH、设置、切档、凭据读取或重试，收到状态0条。根因未明，不能据此认定需要官方密码；本次随机标识含下划线，标准不要求所有服务端接受该字符，是可能因素但未验证。产品/UI与三个Unavailable适配器+null store不变，34源文件及15官方档案接收前后哈希一致，124测试未运行，无编译/GUI/硬件。证据目录`.tools/official-read-investigation/`含临时脚本、永久attempt marker、result与verification；语法检查退出0，不是测试。详细结果见`docs/official-passive-status-probe-2026-11-16.md`。本次授权已消耗，拒绝后不重试；不宣称完整官方目录或全宿主零写入审计，broker可能自行记连接日志。

### 官方读取接口再次只读核实（2026-11-16，先前静态阶段）

用户确认UI没有问题，界面不再调整。本轮用户同意先核实官方三档参数/显卡核心偏移读取接口，只解析官方配置及预安装包，不连接服务、不切模式、不写官方文件或硬件、不实施同步。15个档案重新解析，三个Activated=true档案保存的核心偏移仍为100/70/150、显存偏移410/350/650；这是未核单位/模式映射的文件保存值，不是实时生效值。对应PL1/PL2均80但Enabled=false，不能冒充CPU当前功耗；MainOption仍414字节全零不可解析。只读快照在docs/official-read-snapshot-2026-11-16.json。新发现预安装UWP包3.17.42.0内有SystrayExtensionService及可读元数据的托盘组件，已完成限定静态IL核对：托盘状态0/1/2对应办公/游戏/狂飙，不能互套JSON编号；通信指向localhost:13688及Fan/Status、Tray/Status，连接初始化还发送GETSTATUS/GETSUPPORT，未连接或发布。已安装托盘磁盘文件与包内组件哈希一致，服务运行版本/实时状态及各档偏移协议仍未验证。详见docs/official-systray-read-protocol-2026-11-16.md，不将其当完整可用接口。生产仍三个Unavailable适配器+null store，124测试未运行。

### 侧栏新版已发起启动（2026-11-16）

用户运行软件许可后，已通过Start-Process启动工程内新版，返回PID34216；产物哈希与成功编译证据匹配，程序环境缓存及启动日志定向本工程。启动记录为.tools/ui-check/adaptive-sidebar-2026-11-16/launch.json。随后窗口枚举被用户中断，未取得窗口截图、未确认前台或完成显示验收；停止电脑操作，没有重试。用户后续表示好的，不当作完整验收。未调整参数、运行测试、硬件/官方接口或再编译；124测试入口仍未运行。

### 侧栏App授权重编译成功（2026-11-16，编译阶段记录）

- 用户完全退出程序后，主代理重试仅App -BuildOnly，App/Core成功：退出0、0警告/0错误、22.28s；34源文件前后哈希相同，源码未改。
- 当前编译产物已包含原生侧栏改动，EXE/DLL/XBF已核对齐全及哈希，EXE保留PerMonitorV2；不是先前失败时的部分更新状态。未启动或显示验收，124测试入口均未运行；不编译Tests、不restore、不联网，不做硬件/官方接口验证，三个Unavailable适配器+null store不变。
- 成功证据及摘要：.superpowers/sdd/adaptive-sidebar/compile-retry-2026-11-16/；首轮占用失败及compile-only-2026-11-16/原证据保留历史，不改源码、脚本或产物。

### 侧栏App授权编译失败（2026-11-16，首轮历史）

- 用户“开始编译”专项授权后，主代理仅执行本地App -BuildOnly，不编译Tests、不restore。Core输出成功，但App因目标PerformanceTuner.App.exe被另一个进程占用，在10次复制重试后报MSB3027/MSB3021；退出1，10警告/2错误，用时39.88s。
- 编译未成功，目录可能已有部分更新，不作为完整新版产物：EXE和App DLL的SHA256与编译前相同，但输出MainWindow.xbf已变为6FA8AFE3F4425721EB1B3175DAB5E37FB560C6CD660E66FDF1015237E54BB43D；不能笼统称整套输出仍旧版，也不能据此宣称可启动。34个src/tests文件的前后哈希相同，源码未改。
- 新证据目录：.superpowers/sdd/adaptive-sidebar/compile-only-2026-11-16/，含App-build.log、exit-code.txt、build-evidence.json、artifacts-before.json、source-before.json、source-after.json及本次摘要report.md；原日志/证据只读保留。
- 本次未关闭或杀进程、未GUI/启动/重启、未运行124个测试入口、未调用硬件/官方接口、未联网；真实测算仍为三个Unavailable适配器+null store。下一步须请用户完全退出程序（不是缩到托盘），再重编译；本次没有执行该步骤，也不需要因此改源码。先前静态完成、等高编译及启动章节仅保留历史，不是本次侧栏产物或运行验收。

### 原生侧栏实施（2026-11-16，先前源码/静态阶段历史）

用户已确认自适应侧栏样图。本轮仅修改 `src/PerformanceTuner.App/MainWindow.xaml` 的NavigationView声明及性能导航项：Auto、0/800逻辑宽度断点、64紧凑/180展开宽度、原生菜单按钮，以及SymbolIcon Manage、性能辅助名称和提示。不新增导航入口或宽度微调，不改右侧布局、绑定、业务、安全门禁、DPI或托盘。样图继续作为参考；原生开合及手动状态交给WinUI，非逐像素复制或WebView方案。源码静态核对完成：34源文件仅侧栏XAML变化，右侧原文不变；独立静态审查无产品重要问题，预览README阶段指代已修正，未编译/启动/重启或运行测试、硬件/官方接口；当前二进制仍为先前等高版，124测试入口均未运行。

### 先前侧栏样图阶段（2026-11-16）

用户要求先查看侧栏样图，本轮仅新增 `previews/adaptive-sidebar.html` 并同步预览及根文档。样图分“图标与名称”和“仅图标”两态，展示约180展开栏与64紧凑栏、性能图标、选中态及菜单开合；右侧保留办公/游戏/狂飙和等高参数的离线占位。它是对话设计参考，不是原生WinUI截图或产品改动；800逻辑宽度自动展开方案仍待用户确认，原生侧栏尚未修改。本轮只静态回读，不运行浏览器、软件、测试、编译或硬件接口，不提交推送。现有124测试入口仍未运行，真实测算与官方偏移同步仍不可用。

以下为先前等高输入阶段状态（2026-11-16）：用户确认等高输入样图后，所选档三输入栏源码已改为独立完整Wrap标题及共同输入行，Height40/NoWrap单行、Padding10,9,6,9及LabeledBy关联，600断点在2/6个Auto行切换；保持原值绑定/门禁、正文、模式卡片和业务代码。新增ParameterGridLayout纯网格映射和6个未运行测试入口，现共124个入口均未运行。依据主代理“尝试编译”专项证据，等高App已用原CompileOnly.ps1仅App -BuildOnly成功编译：退出0、0错误/0警告、25.47s，.build已包含等高改动；依据主代理“运行一下”专项证据，新版已启动且观察顶部输入对齐，非完整布局/交互验收。此前编译未编译Tests（App仅引用Core），124测试入口均未运行；本轮仅同步文档，未新编译或修改源码，无硬件测算。PerMonitorV2/三Unavailable适配器/null store不变，真实硬件和官方偏移同步未实现。之前启动许可下已发起PID43628，但电脑操作审批故障未取得窗口观察；用户截图仅为旧输入布局参考，不当新版验收。

以下三卡编译/启动与DPI记录为紧凑改动前历史：

本工程拟开发 WinUI 3 + C# + XAML 性能测算伴随插件，针对本机 i5-11400H / RTX 3050 Laptop，按官方办公/游戏/狂飙三个模式独立扫描 CPU 功耗与 GPU 锁频。各模式独立保存扫描参数、核心偏移（默认 0 MHz）、报告和推荐，以模式内同轮同分项负载最高有效分的 95% 找低功耗档位，再做该模式组合复测。用户手动点击仅启用当前所选模式推荐，此后切换对应模式继续生效，不是测完自动应用、不一次启用三套。

当前已有 Task 1 模型/推荐算法、Task 2 逐模式持久化/资格核对、Task 3 离线测算控制器/模式应用协调器及最小硬件契约、Task 4 原生 WinUI 3 离线 UI/展示纯函数和标准库 console 测试源码；Core/Tests 为 net10.0，无第三方包引用。工程内 .tools/dotnet 已准备官方 SDK 10.0.404。2026-11-16 三档卡片改版源码与静态审查完成，新版 Tests/App 已按专项许可仅编译通过：Tests 退出0、0错误/1个 CS0649 警告，App 退出0、0错误/0警告并成功引用Core；新版本次已由主代理启动并显示顶部视图，尚未完整运行/交互验收，118个测试入口全部未运行。历史旧布局在2026-11-15曾编译并完成基本界面启动检查（Core 0错0警告、Tests 0错1警告、App 0错0警告），该历史检查不是新版验收。生产仍为三个 Unavailable 适配器与 null store，真实硬件测算、模式映射/读回、官方偏移同步、并发与恢复接口尚未核实；F1/F2/M1 限定静态复审均为 ADDRESSED，不代表运行测试或硬件验收通过。

当前 DPI 修复状态（2026-11-16）：src/PerformanceTuner.App/app.manifest 已新增标准 asm.v3 application/windowsSettings，内仅含 2016 命名空间 dpiAwareness=PerMonitorV2；源码目录结构不变。依据主代理提供的证据，App -BuildOnly 退出0、0错误/0警告，源清单与新EXE合并清单均已确认该声明。上述界面启动记录属于此次 DPI 改动前历史；当前DPI声明补齐且0错0警重新编译/重启显示，字体清晰度待用户确认。依据主代理最终证据，旧PID22740已通过GUI完全退出，新PID28628的唯一窗口已取得顶部画面/辅助功能树并置前台；官方未读取、真实接口禁用不变。本次GUI完全退出仅用于重启，不代表托盘完整验收。118测试仍未运行，真实硬件功能仍不可用。

## 关键目录

- docs/xbf-parser-tool-review-2026-11-18.md / .tools/official-read-investigation/xbf-*review*2026-11-18.json：固定公开工具/微软源码身份、两资源2.1头部、ConnectionID输出缺口及条件性候选；主代理已核研究JSON，文档待核，不是解码成功、安全或硬件验收。
- docs/official-ui-profile-resources-2026-11-18.md / .tools/official-read-investigation/ui-profile-*2026-11-18*：官方静态PRI资源身份、可读字符串与绑定未核的边界报告/证据；含完整SDK转储，不是同步实现，主代理已回读；非绑定或硬件验收。
- .tools/procmon-2026-11-17/：保留64位临时Procmon工具、Eula.txt及README.md，不是产品依赖；2026-11-18主代理独立核对进程/过滤匹配0、两处新增键已清、原Sysinternals父键保留，已授权清理范围完成，无退出/重启/采集待办。
- .tools/official-read-investigation/procmon-session-2026-11-17/：保留全部历史证据及PML/CSV，reviewed含36/36净化事件。procmon-post-reboot-before/cleanup/final-2026-11-18.json对照before.json记录重启后专项核对、两键清理与独立完成验证；34源码/CSV哈希同前，PML仅元数据存在、未核验字节完整性。16官方文件哈希仅为11-17历史，重启后官方文件/Profile/UI/硬件未重核；索引/通知/同步仍未核，非全宿主审计。

- .tools/official-read-investigation/：profile-index-file-candidates-2026-11-17.json（既有命名位置枚举）、profile-index-existing-evidence-review-2026-11-17.json（既有声明复核）、profile-index-client-read-retry-2026-11-17.json（旧轮重试未执行）、profile-index-client-names-completed-2026-11-17.json（本轮名称检索完成）；均非实际索引/通知验证。过程见docs/official-profile-observation-2026-11-17.md，独立复核见docs/official-profile-index-evidence-audit-2026-11-17.md。 动态准备证据：profile-dynamic-trace-preparation-2026-11-17.json（未开始采集）。
- src/PerformanceTuner.Core/：Task 1 Models.cs/SweetSpotSelector.cs 保持原样；Task 2 ModeSettings.cs（逐模式设置及 opaque 恢复记录）、JsonStore.cs（结构化存储结果）、RecommendationEligibility.cs（离线资格核对）；Task 3 HardwareContracts.cs（异步契约、JsonStore 包装与不可用适配器）、RunController.cs、ModeApplicationCoordinator.cs；Task 4 唯一新增 PresentationState.cs（展示状态/图表分段纯函数）；Core 项目。
- tests/PerformanceTuner.Core.Tests/：既有118个console入口及新ParameterGridLayoutTests（6）；共124个均未运行。csproj Compile Link复用App两项纯辅助，不引用WinUI；Program注册新增组。既有各组源码未变。
- src/PerformanceTuner.App/：WinUI App/MainWindow/MainViewModel、ModeCardPresentation、ParameterGridLayout、PerformanceChart、TrayLifetime及manifest/csproj；等高参数网格与600断点、原生Auto侧栏与0/800/64/180设置已写入源码，原业务/模式卡片/安全门禁不变。侧栏App授权重编译已成功（0警告/0错误、22.28s），产物已含侧栏改动，未启动或显示验收；先前等高App编译成功及顶部输入对齐观察仅为历史。
- docs/superpowers/specs/2026-11-16-adaptive-sidebar-design.md / plans/2026-11-16-adaptive-sidebar-plan.md：确认设计、原生侧栏最小实施及先前静态验证边界；计划保留首轮失败并追加用户退出后的App重编译成功记录，未运行验收。
- previews/adaptive-sidebar.html：自适应侧栏两态对话样图，自身仍为HTML参考；原生侧栏已独立写入MainWindow.xaml源码，App重编译已成功，HTML样图仍不是原生产物或运行验收。
- previews/：windows-settings-performance.html为旧设置卡片预览，performance-mode-cards.html为三档模式布局预览，uniform-input-height.html为新等高输入样图；README.md说明用途/安全边界。样图无提交/保存，布局预览仅本地查看/折叠，均无硬件连接，不是WinUI源码或同步实现。
- Directory.Build.props：obj/bin重定向至工作目录.build/逐项目隔离，包路径.packages/；本次仅App -BuildOnly，Tests未重新编译、assets沿用，App/Core重编译成功。当前App产物已含侧栏改动，EXE/DLL/XBF哈希及PerMonitorV2核对见compile-retry-2026-11-16/；未启动或运行测试。.packages/保留此前授权下载的20个包目录。
- .superpowers/sdd/adaptive-sidebar/：侧栏基线、静态核对与审查记录；compile-only-2026-11-16/保留首轮占用失败历史，compile-retry-2026-11-16/保存本次成功重编译日志、退出码、源码/产物证据及report.md。原证据不改，编译成功不等于运行验收。
- .superpowers/sdd/offline-foundation/：任务 brief 与交接记录；Task 1/2/3 精确需求来源为各自 brief，交接为 task-1-report.md 至 task-4-report.md；保留原终审 final-review.md，本轮契约/未运行覆盖为 final-fix-report.md。
- .superpowers/sdd/performance-ui-redesign/：改版基线/差异、任务报告、进度与静态审查记录；本次 compile-only-report.md、compile-only-evidence.json 由主代理维护。
- .superpowers/sdd/performance-ui-compact/：紧凑改动前XAML/源码/产物基线、属性静态核对与独立审查记录；progress.md/report.md保留静态历史并追加本次编译/顶部显示状态，实际证据在.tools/ui-check/compact-ui-2026-11-16/。
- .superpowers/sdd/mode-cards-compact/：本轮顶部三卡尺寸修改基线、静态核对与审查/交接记录；compile-only-2026-11-16/保留先前App -BuildOnly文件占用失败证据（历史，目录不改）；compile-retry-2026-11-16/保存本次成功重试证据（App-build.log、build-evidence.json、exit-code.txt），编译报告由主代理并行维护；未GUI/启动/重启或显示验收。
- .superpowers/sdd/uniform-input-height/：参数网格与回调基线、静态核对、独立审查及交接记录；compile-only-2026-11-16/保存等高App成功编译证据及主代理report.md；最新启动观察证据在.tools/ui-check/uniform-input-height-2026-11-16/，新版已启动且观察顶部输入对齐，非完整布局/交互验收。
- docs/official-systray-read-protocol-2026-11-16.md / .tools/official-read-investigation/：托盘限定静态IL报告及系统元数据解析脚本；无目标执行/服务连接或协议凭据落盘。
- docs/official-profile-observation-2026-11-17.md / docs/official-profile-dynamic-trace-2026-11-17.md：前者保留手动观察/SPC及过滤导出历史，最新同步36条分析；后者为已生成的限定动态报告，仅GCUService读取MainOption事件，不对应切档时刻、不证选择索引/通知/硬件生效。既有profile-observation-visible-2026-11-17.json及同名.jpg保留；真实同步未接入。
- .tools/official-read-investigation/profile-mode-selection-2026-11-17.json及同名.jpg：模式选择页控件观察记录与截图身份（图片路径以JSON的ScreenshotPath为准），供下一步仅展开狂飙Profile下拉观察；本侧只读JSON，选择规则未知，未实现同步。
- .tools/official-read-investigation/profile-dropdown-expanded-2026-11-17.json：狂飙Profile下拉列表观察及截图身份，列表观察完成但未切档；后续临时选择Profile-2仍需先询问用户，本侧只读JSON，选择/保存通知/驱动生效未核。
- .tools/official-read-investigation/profile2-switch-observation-2026-11-17.json：用户获许可临时选择狂飙Profile-2后的截图身份、已比较字段及文件核对记录；同模式多个Activated=true不能唯一选当前Profile，恢复尚未观察；本侧只读JSON。
- .tools/official-read-investigation/profile1-return-observation-2026-11-17.json及profile1-return-whisper-difference-2026-11-17.json：用户UI返回、51项稳定性及WhisperModeSwitch整文件差异的内存隔离证据；原因待问用户，不代表完整设置/硬件恢复。
- docs/official-read-snapshot-2026-11-16.json：本轮15个官方命名档案保存值、MainOption及二进制身份的只读快照；不含已验证实时模式映射。
- docs/superpowers/specs/：性能、同步、三卡/紧凑、输入等高与自适应侧栏设计；最新2026-11-16-adaptive-sidebar-design.md。
- docs/superpowers/plans/：离线/同步及历次界面计划；最新2026-11-16-adaptive-sidebar-plan.md保留侧栏源码/静态阶段并记录首轮App编译失败与本次成功重试；等高计划/成功编译记录保留历史，未作为侧栏运行验收。
- README.md：工程简介与当前状态。
- Plan.md：本轮 Blender + WPR 诊断的离线工作清单和人工门槛；当前无人值守离线 Goal 已完成，不授予实机操作许可。
- AGENTS.md：工程结构、状态与协作约束。
- outputs/：拟议报告、推荐、逐模式启用状态、日志与恢复记录目录，当前未创建。

## 必须遵守

- 默认仅可在当前 D 盘工作目录写入，不写 C 盘、官方安装目录或其他目录；外部文件可只读。本次用户已专项允许临时Procmon必要的C盘驱动/工具设置写入及仅本次新增残留清理，不扩大官方文件、硬件或其他权限；本侧文档任务仍只写工作区。
- 不启动官方程序/服务/驱动，不做宿主硬件测试；特殊验证须先说明并获用户授权。上述Procmon专项例外仅限获准工具及其必要驱动/设置，不授权其他服务、驱动或硬件操作。
- 不主动提交或推送；不擅自安装依赖。
- 用户有问题先答疑；高影响未知需询问，不猜硬件参数/接口。
- 倾向通过子代理完成边界清晰的工作；进入目录发现 README.md 必须先阅读。
- 若以后引入前端包管理，使用 pnpm；当前为拟议原生 WinUI 项目，无前端包管理配置。
- 每次工程改动同步本文件的功能/关键目录/状态；README 必须反映真实情况。
- 最小必要实现，优先复用官方已确认能力；保留校验、恢复、安全、可访问性与真实标定；非平凡逻辑需单测。
- 现有UI草案每模式默认0 MHz；新目标为读取官方各档偏移并双向同步（待实施），未知不冒充0、轮内固定；不因测完而自动应用推荐，不关闭安全保护。
- 推荐等只存工作目录 outputs/，不直接写官方 C 盘 JSON；应用须经已确认官方接口，组合复测完整、无计算/安全错误且来源匹配本机/模式/负载/已核实接口。组合降分本身不是计算错误。
- 用户已确认的运行边界：第一版仅插件运行/后台驻留、用户已启用该模式推荐时监听已确认模式状态并在模式切换后重应用；完全退出插件后不再自动应用，不加开机启动或新服务。
- 测算暂停所有自动重应用，开始快照实际模式/参数，结束按已核实、并发可控且无冲突的路径恢复；期间外部切换则中止、不争抢控制。
- 撤销单个模式须有原状态与已核实恢复路径；恢复必须检测冲突，不无条件写回旧值覆盖外部修改，撤销不等于厂家出厂值。
- 应用中模式变化、未知模式、写入/读回失败或不支持时报告状态并停止自动应用，不轮询强写；损坏或来源不匹配的持久化数据不可触发应用/猜测恢复。
- 官方 mode id 与显示名称、M1/M2/M3 与活动模式及读回协议仍为未通过门槛；不同命名空间的静态编号不可互套，不把接口线索当作控制已验证。
- 真实测算必须取得实际功耗，不能用 PL/TGP 设置值伪装实测；未核实控制/恢复/边界与并发能力时禁止硬件写入，技术机制未确认不假成功。

## Task 1 交接边界

> 以下分任务/分阶段交接保留当时历史；旧轮的入口数、未编译/未启动、待复审和产物状态不作为当前结论。当前新版状态以顶部“侧栏App授权重编译成功”为准；整体紧凑版“授权编译与启动查看”保留为历史。

- 本次按用户专项要求仅内联实现 Task 1：测试源码先写、不派生代理、不构建/运行/安装，不实现其他任务；未读完整计划或会话历史。已有 .gitignore 保持原样。
- MeasurementPoint/RunReport 使用显式 JSON 构造、get-only 属性；ScanRequest/RunReport 输入列表复制后只读保存，选择器也复制输入。缺失实测为 null；非有限测量以 JSON 命名字符串保留但不可参与推荐，Validity 默认 Unknown。
- 选择器按同 RunId/Mode/BenchmarkKind 隔离；该作用域内混非空负载版本先拒绝，ArgumentException.Message 包含原因与版本，交后续控制器记录。95% 为精确门槛，不加容差；依次按实测功耗、得分、设置值和输入顺序择优。
- RunReport 格式固定 1，包含来源身份与官方驱动/接口/分项负载版本、逐档与复测、CPU/GPU 推荐、组合验证和恢复状态/原因。Completed 不等于可应用；组合降分不自动视为计算错误；身份字符串不是已验证接口证据。
- 当前基础类型校验不代替后续来源匹配、状态一致性、真实硬件安全范围、并发与恢复校验。Directory.Build.props 不保证未来 CLI 无系统写入；测试/构建仍须授权并隔离缓存与首次体验等路径。
## Task 2 交接边界

- 仅按 task-2-brief.md 和用户专项要求内联实现指定文件，先写测试源码，未运行测试/构建/dotnet/安装/硬件/子代理，未提交、未写 C 盘；Task 1 模型、算法和 SweetSpotTests 的前后 SHA256 一致。仅做静态自审，不宣称编译、测试或 TDD 通过。
- ModeSettings/ModeConfiguration/RecoveryRecord 使用 get-only 与显式 JsonConstructor；格式固定 1，三模式独立，默认偏移 0。恢复只声明可空 opaque OriginalState/AppliedState，无硬件猜值或实际恢复能力。
- JsonStore(workspaceRoot, currentIdentity, BenchmarkVersions, capabilityRevision) 固定使用工作目录 outputs；根必须是本工程或其测试子目录。报告/恢复方法仅接受 Guid，操作前后检查祖先/子项 reparse；报告不覆盖，设置/恢复保留上一份 *.previous.json。
- StorageStatus + StoreResult/StoreResult<T> 区分损坏/不存在/失败等情况。缺文件不自动重建；损坏、未知版本、无效引用不自动覆盖/恢复；加载失败不提供可启用 Value，调用方必须全关自动应用。保存非 Success 不得算成功；发布后读回失败也不得启用，文件可能已经发布，需人工核对备份而非自动回滚。
- 启用引用须核对报告资格、扫描参数与同模式原始/应用 opaque 恢复记录。opaque 非空不代表硬件验证，Task 3 必须核实其真实含义与冲突恢复；损坏记录不得猜恢复。
- Validate(report, mode, currentIdentity, BenchmarkVersions benchmarkVersion, string capabilityRevision) 返回 EligibilityResult。可信当前身份全部字段已知且精确匹配；benchmarkVersion 分别给 CPU/GPU 版本；目前 capabilityRevision 核对报告 HardwareInterfaceVersion，不能映射独立未知编号。
- 推荐复用原选择器核对 Measurements + Retests 的有效选择，保留聚合窗口语义、不造平均权重；推荐须有同参数扫描/复测支持，所有点范围/负载/参数一致、请求扫描完整、组合完整有效且恢复成功。组合单纯降分不是错误；全体记录的来源/范围/参数与非零 ErrorCount 仍阻断，普通无效点只排除候选，不单独否决整轮。不解析 InvalidReason 来猜安全错误；推荐、同参数有效扫描/复测与组合必须有效，整轮结构化错误/恢复状态门槛不变。实时遥测失败通常中止，本项仅兼容符合门槛的离线历史报告。
- 字符串匹配与离线资格不是硬件授权或报告真实性认证；可信身份不可从待验证报告自身回填。Task 2 交接时未实现控制器/协调器；当前 Task 3 已有离线源码，真实接口、标定或 UI 仍未实现。
- 未验证 JSON 实际往返、文件替换/故障与 reparse 测试。路径级检查无法保证抵御检查后恶意并发替换目录；SemaphoreSlim 仅串行化同实例，不能宣称多进程安全。真实硬件接入前仍须解决安全边界。
- 当前未生成 outputs/、.test-data/ 或实测数据。文件测试需后续专项授权，符号链接用例依赖 Windows 权限；取消/半写残留测试源码不等于已验证进程崩溃或断电恢复。

### Task 2 round 1 修复

- 仅修复 task-2-review.md 两个重要问题：全体记录来源/范围/明确 ErrorCount 与候选有效性分开；同轮首次非空 OriginalState 冻结。旧状态改值或清空在现有旧记录核对/发布前流程返回 Conflict，当前文件与备份不动；null 可以补入真实快照，AppliedState/Result 正常更新不冻结。
- EligibilityTests/StoreTests 各新增 2 个入口并调整既有有效支持断言，共 40 个测试入口，全部未运行。共享 Models.cs、ModeSettings.cs、SweetSpotSelector.cs、SweetSpotTests.cs 及公共存储/资格签名不变。只静态自审，未运行/安装/dotnet/硬件/子代理/提交，未写 C 盘；未增加其他 Task。

## Task 3 交接边界

- 本次仅指定 Task 3 三个生产文件、四个测试文件、Program 注册及 README/AGENTS/本任务报告；测试源码先写。未运行测试/编译/构建/dotnet/安装/硬件/服务/子代理/提交，不写 C 盘。Task 1/2 模型、算法、存储、资格及原测试文件 SHA256 前后不变；只做静态自审，不宣称 TDD/测试/编译通过。
- 实际流程为 Checking → Snapshotting → CpuScan → GpuScan → CandidateRetest → CombinedValidation → Restoring → Completed；失败、取消也经过 Restoring，恢复失败/外部模式冲突锁定为 RecoveryBlocked。原模型状态不改，失败/中断返回清空新推荐。
- Suspend 先禁新应用并等待在途完成；RunController 只管理本轮 Stop，完全退出还必须调用 ModeApplicationCoordinator.StopAsync。Resume 仅释放匹配暂停，不自动写、不解锁冲突/失败。调用方不能替其他操作释放暂停。
- 开始前单一租约、实际快照/监护和可信能力/请求检查；原快照保存成功后才第一次写。租约适配器必须原子核对预期模式/状态并读回全部目标与偏移，失败写入视为不确定，不能猜当前值恢复。未知真实适配器永远 Unavailable。
- 仅 Tests 的 scripted runner 给聚合窗口；复测最高有效分档/甜点并按原选择器重算，最终选择无同档有效复测时保守失败，不加重试/热稳定/二维搜索。组合负载及窗口策略需后续核实；组合单纯降分不否决。
- 清理/恢复使用独立 10 秒期限 token，非稳定算法；停止等待当前任务，迟到负载/报告通知不改成成功。关机通知仅中止/锁定的离线钩子，不代表断电监护或进程崩溃恢复已实现。
- 启用只操作实际活动的所选模式；冻结原状态必须匹配当前 original/applied 证据，资格/存储/快照/写入/读回全通过才启用。重复事件核对而非强写，恢复期间不重应用；撤销先关闭该模式持久化意图，冲突不覆盖外部改值、不恢复厂家值，失败保留记录并锁定。
- 持久化接口在本 Task 文件适配 JsonStore，不修改 Task 2。可信身份未知不保存报告/恢复、不伪造身份；加载失败/缺设置不重建。保存失败可能已发布，不能猜成功或自动回滚。
- 报告发布中断若已有完整文件，不覆盖报告；返回失败/中断且不提供推荐，恢复记录写入失败原因以阻断引用，协调器锁定。记录保存本身也失败则保持锁定并人工核对，不宣称跨文件原子或多进程安全。
- Task 3 初次新增 27 个入口，round 1 另增 5 个，Task 3 交接时总计 72 个（Task 4 round 1 新增后现为 94 个），全部未运行。Task 4 完整公共签名在 task-3-report.md，UI 用 UnavailableHardwareSession/UnavailableBenchmarkRunner/UnavailableRecoveryMonitor 与 null store 即可，不注入测试 Fake。尚无 outputs、.test-data 或实测/构建产物。

## Task 3 限定静态审查

- 审查报告：.superpowers/sdd/offline-foundation/task-3-review.md。初次结论未通过，发现 2 个 P1：撤销关闭持久化意图的顺序、带原因 Restored 未锁定测算恢复失败；本次仅完成两项 round 1 源码修复，待复审，不更改原审查报告。未运行/编译/构建/安装/硬件/派生/提交，不宣称测试通过。

### Task 3 fix round 1 边界

- 仅修 task-3-review.md 两个 P1；先追加测试源码，再修改 HardwareContracts.cs/RunController.cs/ModeApplicationCoordinator.cs；FakeHardwareSession 增加 scripted 恢复返回和读回计数。未增加框架、真实适配器、任务或依赖，Task 1/2 共享文件及原测试 SHA256 不变。
- Disable 先核对可信设置/引用并保存本模式 EnabledRunId=null，成功后清其生效标记，再检查硬件/监护/模式/租约。暂停/锁定/停止允许取消持久化意图但不尝试硬件恢复。保存失败返回 IntentDisabled=false、NotAttempted，不继续恢复；失败可能已发布仍不能猜成功。恢复未尝试则不改原始/应用/结果证据，其他模式配置不变。
- ControlResult 增加可选 bool IntentDisabled=false、RecoveryResult? Recovery=null，仅撤销填入明确的意图关闭与恢复结果；方法仍返回 Task<ControlResult>。IntentDisabled=true 与恢复成功是两件事，Unavailable/Conflict/Failed 不伪装全部成功；重复撤销明确 NotAttempted。
- 现有 ControlGuard 共用 IsCleanRecovery/NormalizeRecovery；Restored 且 Reason 为空白才干净成功，否则转 Failed 保留原因。ControlSession、RunController、撤销及应用失败清理共用判定。测算恢复失败进入 RecoveryFailed/RecoveryBlocked/Block，不调用 Resume；锁定/停止协调器的 Resume 本身也不释放暂停。
- 新增 Controller 1、ModeApplication 4 个入口，共 72 个全部未运行；Program 已有两测试集注册无需重复改动。只静态核对，不运行测试/编译/dotnet/SDK/构建/安装/硬件/服务/子代理/提交，不写 C 盘；修复交接见 task-3-report.md 追加节，待静态复审。

### Task 3 round 1 scoped 复审

- 两项原 P1 均 ADDRESSED；修复范围内未发现新的重要/关键问题，限定静态复审通过。证据追加在 .superpowers/sdd/offline-foundation/task-3-review.md，原审查保留。仅更新审查/根文档，功能和目录结构不变；源码、测试未改，未运行/构建/安装/硬件/派生/提交，不代表编译或 72 个测试通过。

## Task 4 交接边界

- 本次仅指定 App 九文件、Core 唯一新增 PresentationState.cs、PresentationStateTests.cs 与 Program 注册、根 README/AGENTS、task-4-report.md。先写 13 个测试入口再写实现；其他 17 个既有 Core/Tests 文件（含项目，排除 Program）的聚合 SHA256 前后相同。不改 Task 1-3 控制、模型、算法、存储、资格或原测试。
- 生产组合严格为三个 Unavailable 适配器 + null store，真实模式/启用意图/本次生效证据显示未知或未确认。三模式仅查看，独立内存草案列表为空、偏移 0；不解析为可执行参数、不持久化未经可信门槛的设置。初始所有真实动作禁用，开始只说明不可用，不接未验证真实流程。
- 精确 NuGet [2.6.5]、.NET10 Windows 19041、x64 非 MSIX 自包含目录配置；singlefile/裁剪/AOT 禁用，App 引用 Core，无图库/WebView/前端工程。配置不是包可用/编译成功证据；未核实版本可用性，不自动换版。
- 报告入口只接受 Guid，经现有 JsonPerformanceStore/严格 JsonStore 固定 outputs 与来源门槛；当前 Source 未知，在读取前明确拒绝，不用报告身份补齐 Source，不增加可信导入机制。历史数据不是本轮/当前应用证据；无真实数据保持空图空表。
- 展示纯函数复用选择器检验图点与混版本，按设置档无效点分段后按实测 W 排序；绿色有效点、★历史推荐支持档和文本/Tab/辅助名称；表格区分限制/目标、实测、温度/错误/有效原因及扫描/复测/组合。窄窗口双图上下排列；运行结果/模式通知经 DispatcherQueue 更新，未增加真实监听或轮询。
- WinUI Window 通过 AppWindow 管理窗口、ContentRoot 设 DataContext、ContentDialog 显式 XamlRoot；后台先 Shell_NotifyIcon 成功才隐藏唯一主窗口。托盘消息窗口含显示/退出与 Explorer 重建失败回到主窗口，原生调用仅此生命周期。没有硬件、开机启动、服务、LocalSettings 或安装目录写入。
- 完全退出先 ModeApplicationCoordinator.StopAsync 再 RunController.StopAsync；恢复锁定/清理异常保留窗口说明。当前无真实会话，不伪造物理恢复。撤销显示按 round 1 的 IntentDisabled 与 Recovery 分别判断；可信意图关闭可独立于物理恢复，不把整体 Success/await 完成当恢复成功。
- 13 个纯展示测试源码覆盖未知能力/未选模式/实际模式不符/执行锁参/恢复失败或带原因 Restored/撤销意图分离、空图/实测排序/无效档断线/作用域隔离/混版本/缺实测；Program 共 85 个入口全部未运行。不测试 UI 宿主。
- 仅静态自审及 XML 良构解析，不代表 C#/XAML 编译、异步/布局/辅助功能/托盘实际验证。未运行测试、构建、dotnet、SDK/依赖安装、GUI、硬件、服务、子代理或提交/推送；未联网，全部显式文件写入仅在本 D 盘工作目录。outputs/.test-data/.build/.packages 未创建。Task 4 不代表完整性能测算产品或未来真实流程已实现。


## 集成记录（2026-11-15）

- 当前工程功能为阶段 A 离线基础源码，包含 Core / App / Tests；真实测算仍不可用，85 个测试入口全部未运行。
- docs/superpowers/specs 与 plans 已同步源码实施状态；.superpowers/sdd/offline-foundation 保存未提交任务交接及审查记录，必须保留供后续工具验证。
- 本轮仅做 XML 良构、引用路径、事件名称及生产 Fake 名称静态核对；Task 4 独立规格/质量审查通过，无遗留问题，不等同编译或测试通过。


## Task 4 round 1 修复边界（待限定复审）

- 仅 I1/I2，新增唯一 App/app.manifest、修改 csproj/PerformanceChart.xaml.cs/PresentationState.cs/PresentationStateTests.cs，同步根 README/AGENTS 并追加 task-4-report.md。主协调者上方集成记录原文保留（85 个为集成时的历史数字）；不修改原审查报告、ledger、设计/计划、Task1–3 Core 或原测试、Program 与其他 App 文件，不处理 Minor M1。
- manifest 用最小兼容性元素，supportedOS={8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}、maxversiontested=10.0.19041.0，ApplicationManifest 显式引用。仅声明既定 Windows 19041 进程兼容目标，不暗示真实测试或保证 EXE 已嵌入。
- 在既有 PresentationState.cs 增加 ChartRecommendation/CheckChartRecommendation：完整作用域及请求参数/负载版本检查，选择器核对推荐实测有效性、同轮同模式同分项 Measurements+Retests 的选中记录与同参数有效扫描/复测支持；拒绝时推荐为 null、支持列表为空且有原因。不使用报告来源反填当前可信 Source，不替代整体报告来源/应用资格门槛。
- 图表 ★ 和推荐窗口文本只使用核对结果；核对失败仍可查看有效原始扫描数据、显示拒绝原因，不输出假推荐标题/支持档。合格复测聚合窗口可作为推荐，扫描支持点与复测值分开。
- 先补 9 个纯展示测试入口再写修复，展示测试由 13 增至 22，Program 已注册原测试集无需再改，工程总计 94 个入口全部未运行。17 个原 Core/Tests 文件聚合 SHA256 与修复前相同；仅静态 XML/源码/计数/哈希核对，不宣称编译、测试或复审通过。
- 本轮只读核对微软已指定运行时 manifest 文档，不执行安装/恢复包；未测试、构建、dotnet、GUI、硬件、服务、子代理或提交/推送，不写本 D 盘工作目录外。真实控制仍三个 Unavailable + null store，未放开动作或接入硬件。

## Task 4 静态复审交接

- task-4-review.md 已追加 round1 I1/I2 均 ADDRESSED，修复范围无新重要问题；原审查记录保留。当前总94测试入口全部未运行。App新增 app.manifest 并显式引用，Core展示推荐核对增加9覆盖测试源码。
- 当前本轮集成核对为8个XML文件、App引用和8页面事件名称；不等同编译/测试。全工程终审中，仍不安装或运行；保留源码和分支，无提交/推送。


## 全工程终审唯一修复波交接（2026-11-15，待限定静态复审）

- 仅 F1/F2/M1：指定 ModeApplicationCoordinator.cs、ModeApplicationTests.cs、覆盖必需的 FakeHardwareSession.cs、App/MainWindow.xaml.cs 及根文档/新 final-fix-report.md。先补 15 个测试入口再写实现，不重构，不改原 final-review.md、Task1/2、RunController、ControllerTests、FakeBenchmarkRunner、Program、项目/依赖或其他 App 文件；历史交接原文保留。
- F1：LoadAsync 不再因缓存非空跳过；Initialize、Enable、Disable 与每可执行自动事件均重新加载/核对最新设置与全部启用报告/参数/恢复证据。失败不保留可消费设置、清生效并由入口锁定，关闭/换引用清旧生效；关闭意图的事件不写硬件、不恢复/重建，手动启用/撤销保留其他模式最新配置。撤销仍须先确认保存关闭意图再进入原安全恢复路径；失败仍不能猜 IntentDisabled=true。
- F2：短观察锁串行保护已确认观察及 generation，重复同模式不增加 generation。Apply 的实际租约快照可建立首个确认基线，先核对 generation，不覆盖真实变化；未知/非法/不同模式仍中止，离开再回来也不清除失效。写前/写后读回、预期 opaque 状态、独立清理 token 和原恢复阻断保留，安全性不由同模式通知证明。
- M1：MainWindow 对命名无关属性直接忽略，DisplayReport/空属性整体刷新在 UI 队列内比较报告引用，改变才重设图表；保留首次设置、查看模式换报告、Plot_SizeChanged 与 ChartGrid_SizeChanged、辅助名称/Tab，无框架/宿主测试。只静态核对，不宣称焦点问题已实际验证。
- ModeApplicationTests 16 → 31，总入口 109（18/11/11/16/31/22）全部未运行；包括初始化后加载失败/关闭/更换/引用核验、启用/撤销缓存同类风险、暂停 Apply 的重复通知成功及失败清理、真实变化/未知/非法/返回负例、外部参数与读回冲突。Fake 只增加暂停后预期状态复核，非真实硬件并发保证。
- 静态哈希确认 4 个指定源码文件改变，其余 26 个 src/tests 文件不变。未测试/构建/编译/dotnet/GUI/安装/硬件/服务/子代理/提交/推送，无本 D 盘工作目录外显式写入；outputs/.test-data/.build/.packages 均未创建，不宣称 TDD/测试/编译/终审通过。详细契约与后续验证缺口见 .superpowers/sdd/offline-foundation/final-fix-report.md；当前仍三个 Unavailable + null store。

## 阶段 A 最终交接

- 当前工程功能/关键目录仍为Core、WinUI3 App、Tests及docs；生产三个Unavailable适配器/null store，真实测算禁用。Task1–4源码已写入，重要审查发现经修复与限定静态复审关闭；109个测试入口未运行，未构建或启动。
- 最终仅静态核对8个XML良构、2项目引用、8事件名称及生产禁用/夹具边界，无报告或构建缓存产物。根README与设计/计划已同步实际状态，历史交接保留。
- 不满足finishing流程的测试绿色前提，不提供合并/推送或删除记录的收尾动作；源码原位保留在codex/offline-foundation，全部未提交，后续工具/硬件验证需专项授权。


## SDK 准备专项交接（2026-11-15）

- 用户仅允许下载/校验/解压 .NET 10 win-x64 SDK 到本工作目录；不扩大为执行 dotnet、恢复包、构建、运行109入口、GUI/硬件或系统安装授权。
- 新目录 .tools/dotnet/ 包含未执行的 SDK 10.0.404；.tools/downloads/ 包含微软官方10.0 releases元数据和303,618,098字节ZIP。现有.gitignore已忽略.tools，不新增提交。
- 官方ZIP SHA-512为330ddd2665b43cd2e428216a0d8ea1ac7bb19b5434fdc530e62010dc3b52823a620bf95489d628e1ed6f5122401793ee4887cca4a019122361a1231497f632ee，实际匹配。5578解压文件存在/长度一致；dotnet.exe/MSBuild.dll/csc.dll与ZIP内容SHA-256一致。未启动这些文件。
- 目录操作均限本工作目录，解压前核对目标绝对路径及reparse、ZIP条目越界/链接，目标已存在则拒绝覆盖。首次沙箱网络访问失败，改用明确联网审批后下载；不以其他工具绕过审批。
- 未写C盘或目录外、不改系统PATH/设置、不运行SDK安装器、编译/测试/服务/驱动，不提交推送。准备完成不表示WinUI构建组件齐全或109测试通过。后续执行前须单独核实并隔离CLI/临时/NuGet等缓存。

## JsonStore 限定编译修正交接（2026-11-15）

- 最新状态：主协调者已有真实编译失败日志 .tools/build-environment/logs/Tests-build-first-failure.log，Core JsonStore.cs 原 219/230 行为 CS4007；前文未执行 SDK/构建的记载保留为此前阶段历史。
- 仅修改 JsonStore.cs 两处：先 await File.ReadAllBytesAsync 到 byte[] 局部，再比较 SequenceEqual。发布前保留 token、previous 与当前内容冲突判断及原消息；发布后保留 CancellationToken.None、bytes 与发布内容冲突判断及原消息。原校验、原子发布/备份、提交点及 finally 清理不变。
- 功能仍为阶段 A 离线基础；Core/App/Tests 与 docs 结构不变，真实适配器仍 Unavailable/null store；不改算法、安全门槛、测试或依赖。新增 .tools/build-environment/compile-fix-report.md，列出本次四个变更路径与保留语义，既有失败日志不改。
- 仍待复编译、109测试未运行。此 worker 不执行构建/测试/SDK/GUI/硬件/联网、不派生、不写工作目录外、不提交推送；本轮仅编译不运行的验证工作由主协调者承担，不重复，不宣称编译/测试/TDD 通过。

## 第二轮 StoreTests 限定编译修正交接（2026-11-15）

- 最新编译证据 .tools/build-environment/logs/Tests-build-second-failure.log：主协调者已生成 Core DLL，Tests 在 StoreTests.cs 原 139/140 行报 CS4007，另有一个 BadReadback 的 CS0649 警告；前轮“仍待复编译”保留为历史，当前 Tests 仍待复编译、109测试未运行，不表示 App 已编译或程序已运行。
- 本轮源码仅修改 StoreTests.cs 两处：依次先 await 目标文件/备份文件读取到 byte[] 局部，再作原内容一致断言；保留断言顺序、循环全部冲突场景、状态/原因/OriginalState 断言和既有覆盖。不改 JsonStore.cs/Core 修复，不处理 FakeHardwareSession.BadReadback 警告，不增依赖、不改算法/安全门槛。
- 工程功能与关键目录 Core/App/Tests、docs 不变；README.md、AGENTS.md 与 .tools/build-environment/compile-fix-report.md 仅追加第二轮交接，既有记录及编译日志保留。
- 仅静态扫描和文本/哈希核对；主协调者继续负责构建。本 worker 不执行构建/SDK/测试/GUI/硬件/联网、不派生、不写外目录、不提交推送，不宣称编译/测试/TDD 通过。

## 仅编译验证最新交接（2026-11-15）

- 本轮用户允许隔离缓存后仅编译；主协调者执行离线restore/build，Core单独0错0警告，Tests0错1个BadReadback字段CS0649警告。109入口未运行、WinUI/硬件未启动；不再用历史“从未构建”作为当前状态。
- JsonStore与StoreTests共四处SequenceEqual(await...)先await读入数组再比较；保留文件冲突/发布/备份与断言，未添加或删减用例。独立限定审查无Important，详见.tools/build-environment/compile-fix-review.md。未改其他src/tests文件或发布策略。
- 关键新增目录：.tools/build-environment保存进程隔离CompileOnly.ps1、无包源NuGet.Offline.Config、CLI/临时/NuGet/MSBuild隔离目录与logs；.build/bin/逐项目Release/net10.0包含Core DLL、Tests DLL/EXE（未运行），.build/obj含assets和失败App还原记录；既有.gitignore忽略.tools/.build/.packages。
- App离线restore返回NU1100，缺WindowsAppSDK[2.6.5]、Windows.SDK.NET.Ref10.0.19041.57、三个10.0.15win-x64运行时包；未联网获取，App未编译。空源错误不证明包版本不存在或XAML有错，后续包下载/系统安装仍需单独许可。
- 进程环境隔离覆盖CLI/用户/临时/缓存/用户扩展；关闭遥测/证书/更新通知、共享编译/节点复用/用户wildcard导入。NuGetAudit关闭只用于离线，不代表审计通过。日志和assets核对不能证明全系统外写审计；未永久改PATH、系统设置/安装器，无提交推送。

## WinUI 编译成功最新交接（2026-11-15）

- 用户只授权NuGet下载到工程目录并编译，不运行App/Tests/硬件/系统安装。NuGet.Online.Config官方单源、fallback清空；CompileOnly.ps1支持单独OnlineSources/RestoreOnly/BuildOnly。网络沙箱拒绝后通过明确联网审批restore，App包还原完成，BuildOnly在默认沙箱内执行。
- .packages/现有20包目录，精确WindowsAppSDK2.6.5及BuildTools/SDK.NET.Ref/运行时等官方传递包；WebView2/AI由WindowsAppSDK传递，不代表新增功能。未改App项目/源文件/版本或安全门槛，无系统安装/自启/服务。
- App Release/win-x64实际0错0警告；日志.tools/build-environment/logs/App-build.log、App-restore.log，旧离线NU1100存App-restore-offline-failure.log。Core此前0错0警告，Tests此前0错1警告；109入口从未执行。
- .build/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64含EXE及523个目录依赖文件(243268004字节)，未启动也未publish/验收。不得称为完整真实性能测算产品。关键目录仍Core/App/Tests/docs，包/输出/工具均由.gitignore忽略，未提交。
- 源码编译sidecar仅只读，未发现具体编译阻断；实际App-build退出0为编译证据，不以sidecar替代。targets只读检查manifest/XAML工具不涉及本次系统安装，未运行App/测试/官方服务/驱动。
- outputs/.test-data不存在；真实测算/参数应用/恢复仍禁用。界面或离线测试运行仍需另行明确许可。配置路径可见核对不是全系统外写审计，勿声称已验证目录外零写入。


## 基本界面启动检查（2026-11-15，旧布局历史记录）

- 用户本轮仅授权启动自研界面检查。启动前核对生产仍为三个 Unavailable 适配器和 null store；未调用官方控制、服务或驱动，未执行 CPU/GPU 负载与109个离线测试。
- 从 `.build/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.App.exe` 实际启动并观察 WinUI 窗口，深色页面可显示/滚动；未出现安装或包注册提示。包内 defaults 在本自包含/非MSIX配置下不启用 DeploymentManager/Bootstrap 自动初始化，仅使用注册无关的本地运行时加载；这是静态配置证据，不是全系统写入审计。
- 办公/游戏/狂飙均可选择查看，真实模式始终未知；三个模式核心偏移均为0 MHz。以办公CPU草案15,20、游戏CPU25,30/GPU1500,1650、狂飙CPU35,40核对内存草案隔离，回到办公/游戏保留各自值。上述数值仅临时UI输入，不是安全范围、推荐或实测结果；完全退出后不持久化。
- 开始/停止测算、应用/撤销推荐按钮均禁用；CPU/GPU空图没有生成曲线或成绩。点击加载报告显示“不可加载：当前可信 Source 未知；未读取文件，不从报告反填身份。”
- 点窗口关闭显示后台/完全退出/取消选项；取消后主窗口保留，再选择完全退出后窗口消失，目标PID37924已不存在。未测试后台托盘、窄窗布局、长时运行、真实恢复或部署；不把正常无负载退出等同于恢复安全验证。
- 新增 `.tools/ui-check/`：运行用户/临时路径子目录、`launch.json`、`logs/App-stdout.log`与`App-stderr.log`、`ui-check-report.md`；两个进程输出日志均为空，outputs/和.test-data/仍不存在。临时环境仅针对启动进程，未永久改变系统环境；可见路径核对不保证Windows内部不会产生系统记录。
- 本轮不改src/tests、算法或依赖；仅维护根README/AGENTS和检查记录，无提交或推送。构建产物仍非真实测算成品，后续离线测试/硬件接入须各自明确授权。
## 官方核心偏移双向同步需求更新（2026-11-16）

- 用户确认增强版启动读取官方三档各自偏移，增强版编辑自动同步并由官方保存，当前活动档立即生效，官方编辑增强版更新。此前默认0/仅内存草案为现有实现而非新目标；源码本轮未修改，接口仍不可用。
- 只读发现UserPofiles/Mode1_Profile1、Mode2_Profile1、Mode3_Profile1的GPU.CoreClockOffset保存值分别100/70/150；不能映射为办公/游戏/狂飙或认定当前生效，MainOption.json仍414字节全零。关键服务消息/写档方法受保护，协议、映射、选用档案、读回和并发仍未确认，不盲调用/直接改JSON。
- 新增docs/official-core-offset-sync-investigation-2026-11-16.md，记录只读文件/元数据证据、接入方式权衡与最小边界提议；不是已批准实施设计或接口验收。现有Core/App/Tests结构不变。
- 本轮仅调查及文档；未运行程序/测试/构建/联网/负载/官方控制，官方最小化窗口只检查可读状态未激活。未来真实联调须另行明确具体许可；不以最终产品行为确认代替本轮宿主测试授权。无提交推送、工作目录外写入。
## 官方偏移同步路线确定与设计草案（2026-11-16）

- 用户已选择官方服务/桥接接口路线；直接改官方JSON、自动操作官方UI不作为产品接入方式。路线选择不等于协议已验证或真实联调获准。
- 新增docs/superpowers/specs/2026-11-16-official-core-offset-sync-design.md（待用户确认）：启动只读获取三档选用档案偏移，完整编辑结束后自动提交，官方保存/活动生效分别确认，外部变化不回写循环，当前轮变化中止、旧推荐不抢回新偏移。提交时机、失效策略等细则目前为提议。
- 官方偏移保存是用户设置，成功后由官方保留，退出增强版不撤回；测算的临时参数清理和增强版退出停止自动推荐重应用仍是独立边界。
- 本轮仅文档；关键目录仍Core/App/Tests、docs/superpowers/specs（原设计和新同步设计）、docs/official-core-offset-sync-investigation-2026-11-16.md（只读证据）。生产同步未实现，src/tests未变，109测试未运行，不构建/联网/官方调用/硬件操作，不提交推送。

设计可规划性只读检查（2026-11-16）：独立子代理返回 nothing important left，仅表示未提出必须补答的规划问题；本设计仍待用户确认，官方协议/硬件能力未验证，无测试通过或真实同步安全验收结论。

## 官方偏移同步设计批准与实施计划（2026-11-16，最新）

- 用户已批准同步细则：启动读官方三档偏移，Enter/失焦提交（切查看先取消），活动档保存/生效、非活动只保存，官方变更无回声，偏移变更旧推荐失效、轮内变化中止，退出不撤回已保存的官方设置。
- 新增docs/superpowers/plans/2026-11-16-official-core-offset-sync-plan.md；Task 0协议证据→Task 1来源/窄契约→Task 2格式/安全关闭启用引用→Task 3同步/协调互锁→Task 4测算→Task 5WinUI。Task 6真实适配器仅证据和专项许可通过后执行；当前尚未实施。
- 计划确定未来新报告v2含官方档案来源，旧v1只读且不可启用；settings/recovery仍v1。现有源码/产物仍原格式1，未实现迁移或同步，不把未来计划说成当前能力。
- 关键目录仍src/Core/App与tests，docs/superpowers/specs含已批准同步设计，docs/superpowers/plans含离线基础计划及新同步计划；官方只读证据在docs根。主协调者完成计划规格覆盖/签名一致性/回归/范围自审，非运行测试证据。
- 本轮仅文档写入，未修改src/tests、依赖/编译产物或官方文件，未运行构建、109测试、程序、联网、官方查询/写入或压力负载，不提交推送。设计同意不代替宿主测试授权；执行前需用户核对计划，运行许可另取。
## 设置风格界面预览（2026-11-16，原预览阶段历史）

- 用户同意先看布局：左侧仅“性能”导航，右侧以 Windows 设置风格分组卡片放办公/游戏/狂飙模式查看、参数草案、测算操作、空态图表与历史明细。
- 新增 previews/windows-settings-performance.html 与 previews/README.md；预览明确未连接硬件，官方偏移为“未读取”，不填假成绩，不复制参考截图个人信息，不新增未要求的功能入口。
- 本轮仅预览和文档，生产 src/tests、依赖、既有编译产物不变；偏移同步实施计划仍未执行。布局尚待用户确认，不能把预览同意当成正式改版或硬件联调授权；不运行 WinUI、109 测试或硬件操作，不提交推送。

主协调者补充：已启动仅监听本机的临时预览服务，页面转换未报告错误；浏览器工具不可用，原生浏览器读取也失败，因此未完成实际渲染/交互验收。临时服务已停止，最终在对话中展示预览；未运行 WinUI、测试或硬件操作。

## 三档模式卡片布局确认与预览迭代（2026-11-16）

- 用户确认参考增强控制台截图，但顶部只保留办公/游戏/狂飙三张卡片；左侧仅性能，右侧模式卡片→所选档参数→统一测算面板，蓝色边框表示查看中的卡片，不表示真实活动模式。
- 新增 previews/performance-mode-cards.html；保留旧预览，测算进度未开始、图表及数据空态，偏移未读取，应用/测算操作禁用。不新增五档模式、额外导航或模拟成绩。
- 本轮仅预览和根/预览README、AGENTS文档维护；未改src/tests、依赖、编译产物或偏移同步，不运行程序/服务/浏览器/测试/硬件，不提交推送。静态回读不等于实际渲染验收；具体布局仍待查看反馈，正式实施另行确认。

本次静态核对：新预览三张模式卡片且初始仅办公被选中，四个真实操作按钮禁用；脚本仅解析语法未执行，src/tests 30 个文件 SHA256 前后一致。无渲染、交互或测试通过结论。

## 原生界面改版设计（2026-11-16，原设计阶段历史）

- 用户确认三档卡片预览布局、大小/间距及统一测算面板位置。本轮写成 docs/superpowers/specs/2026-11-16-performance-ui-redesign-design.md；视觉确认不假称正式源码已改，也不代替实施范围/专项运行许可。
- 复用 WinUI 原生导航/卡片与现有 MainViewModel、PerformanceChart；保留全部 Can* 门禁、三档内存草案与历史严格加载、全阶段明细、错误/恢复诊断及关闭询问/后台/退出。官方偏移仍未读取，草案默认 0 不能冒充官方值；不因预览全禁用而删去现有可编辑草案。
- 关键目录仍 src/Core/App、tests、previews（已确认视觉草图）、docs/superpowers/specs（新增短设计）；官方偏移同步计划尚未实施。本轮仅文档，不改源码/依赖/编译产物，不构建、运行测试/WinUI/浏览器或硬件负载，不提交推送。

## 原生界面改版实施计划（2026-11-16，原计划阶段历史）

- 用户已批准正式界面改版范围；新增 docs/superpowers/plans/2026-11-16-performance-ui-redesign-plan.md，仍需计划核对后执行，当前不改产品源码。采用用户要求的子代理实现方式。
- 计划限定 MainWindow 布局/尺寸与查看选择、MainViewModel 摘要/选中绑定/通知；拟新增 App/ModeCardPresentation.cs 纯函数及 Tests/ModeCardPresentationTests.cs，通过既有 console Tests 的 Compile Link 接入，不新增草案仓库/WinUI测试运行时或包。纯函数测试不代表真实通知接线/模式隔离已验证。
- 文档已批准状态同步至 specs 与 README；当前关键目录新增的实际文件仅计划，Core/App/Tests 源码与旧构建产物不变。无初始提交且用户禁止目录外写/主动提交，计划原地工作，不创建工作树、不跑基线。
- 本轮只计划/文档与静态核对，不运行构建、测试、WinUI、浏览器、联网、官方接口或负载，不提交推送。未来运行需要分别授权；偏移同步计划仍未实施。

## 原生界面计划执行中（2026-11-16，当时进度历史）

- 用户确认执行计划，Task 1 由单一子代理改 MainWindow.xaml/.cs、MainViewModel.cs，新增 ModeCardPresentation.cs/ModeCardPresentationTests.cs 并调整现有 Tests.csproj/Program.cs 接入；主协调者维护文档与静态核对，无并行共享文件编辑。
- .superpowers/sdd/performance-ui-redesign/ 保存本轮任务brief、baseline.json、进度/报告与差异检查；不覆盖其他计划记录。既有Core/PerformanceChart/TrayLifetime/真实适配器与其他测试保持不变。
- 原地工作，不提交/推送、不建工作树；测试源码先写但不运行。本轮不构建/测试/启动WinUI/浏览器、不联网/官方接口/负载，新版产物尚未生成。

## 三档卡片界面源码已写入（2026-11-16，当时待静态审查的历史记录）

- Task 1 的7文件写集已完成源码修改/自审；三张原生ToggleButton卡片+NavigationView、各档草案摘要、所选参数与统一测算面板，保留原始报告严格加载、全扫描/复测/组合Rows和生命周期处理。
- 主协调者XML良构解析、旧Click绑定及保护文件哈希核对已完成；MainViewModel 从RequestStart起与MainWindow从Start_Click起原文一致，Core/PerformanceChart/TrayLifetime及旧测试文件未变。新辅助仅纯展示，并保留官方未读取与草案0的区别。
- 新9个辅助测试先写源码，全部118入口未运行；其覆盖不证明VM通知或实际模式隔离。独立规格/质量审查中，尚未编译、启动或验证实际布局/键盘/主题/托盘。既有.build产物仍是旧布局，不当成新版产物。

## 界面改版源码最终交接（2026-11-16，仅源码/静态阶段历史，早于本次编译）

- 独立Task1及整体集成静态审查未发现本轮产品Critical/Important/Minor问题；终审指出的三组文档状态漂移已更新根README/AGENTS、界面spec与previews/README，历史旧版验证与当前源码明确区分。
- 新辅助9入口加既有109共118均未运行；本轮没有编译、新EXE、GUI/键盘/主题/托盘验收或硬件接入，旧.build不得说成新版。Core/图表/托盘/旧测试等21个保护文件哈希不变；5既有源码/测试文件改变、2新增。
- .superpowers/sdd/performance-ui-redesign/保留baseline/brief/报告/diff与静态证据，不因无提交历史而删除唯一改版记录；无提交或推送。

## 三档卡片新版仅编译交接（2026-11-16，启动前历史记录）

- 主代理专项许可下使用已有 PowerShell 7.6.9（pwsh7）执行工程内 CompileOnly.ps1 -Project Tests/App -BuildOnly。Tests 退出0、0错误/1个CS0649警告（FakeHardwareSession.BadReadback）、3.63s；App 退出0、0错误/0警告、23.42s，引用Core成功。新版PerformanceTuner.App.exe/dll/MainWindow.xbf时间分别为2026-11-16 02:39:46/46/39 +08，属于build而非publish/部署验收。
- 首次旧 powershell.exe 解析 UTF-8 无 BOM 脚本失败；改用已有 pwsh7.6.9 后成功，无需修改脚本。主代理确认本次未改src/tests或脚本，未运行118测试、GUI/硬件/官方接口，未联网或restore。当前新版仅编译通过、UI未启动，真实测算/控制/恢复及官方偏移同步仍不可用。
- 上方旧轮“未编译/未生成新EXE/旧.build”保留为当时历史状态；本节为启动前编译状态；当前状态以顶部“侧栏App授权重编译成功”为准，末尾启动记录为先前等高版历史，不把旧布局启动检查归到新版。不宣称测试/TDD/运行稳定性或全系统目录外零写入审计通过。
- 工程功能/源码结构不变；.build为工程内本次新版输出。主代理负责 .superpowers/sdd/performance-ui-redesign/compile-only-report.md 与 compile-only-evidence.json；本worker仅同步指定七份文档，不写这两个报告，不编译/测试/启动/派生/提交/推送。

## 三档卡片新版启动显示交接（2026-11-16）

依据主代理本次提供的观察证据，新版已编译且本次启动显示顶部视图，尚未完整运行/交互验收。用户说“可以运行一下”后，主代理用 Start-Process 启动新版 PerformanceTuner.App.exe（PID 22740），通过 @oai/sky 观察唯一窗口“性能测算 · 离线基础”：左侧“性能”、办公/游戏/狂飙卡片、所选办公参数与一键测算面板正常显示；官方偏移未读取，开始/停止/应用/撤销均 disabled。

本次仅启动/前台查看，未点击模式、编辑参数、滚动、测算、托盘或退出；不能声称完整图表布局可见、三档点击或所有控件功能通过。118测试未运行，完整交互、主题、窄窗、稳定性及退出未验证，未运行硬件/官方接口、联网或下载安装。生产仍为三个 Unavailable 适配器与 null store，真实测算及官方偏移同步仍不可用。

主代理最终再次观察同一窗口及新截图，并只读核对 PID 22740 的路径精确匹配新版 EXE；最终核对时窗口仍打开，保持供用户查看。本次显示观察不代表完整交互或稳定性验收。

工程功能与源码目录不变；主代理在 .tools/ui-check/ui-redesign-2026-11-16 已保存 launch.json、startup.jpg 与 window-state.json，以及 ui-check-report.md 与 result.json，启动进程的 APPDATA/LOCALAPPDATA/USERPROFILE/HOME/TEMP/TMP/DOTNET_CLI_HOME 仅进程重定向至该工程内目录，不是全系统目录外零写入审计。本worker仅维护根README/AGENTS、改版spec/plan、previews/README与改版progress/final-review七份文档；不改源码、脚本或主代理运行目录/报告，不构建/测试/启动/GUI/派生/提交/推送。上方仅编译交接保留当时历史事实。


## DPI 字体模糊最小修复记录（2026-11-16，重启显示，字体清晰度待确认）

- 本轮唯一产品改动为 src/PerformanceTuner.App/app.manifest：新增标准 asm.v3 application/windowsSettings，内仅含 2016 命名空间 dpiAwareness=PerMonitorV2；原 compatibility/maxversiontested/supportedOS 及注释保留，不添加旧 dpiAware 回退或运行时API。32个src/tests文件哈希核对仅manifest改变，目录结构不变。
- 依据主代理提供的编译与清单证据，App -BuildOnly 退出0、0错误/0警告、用时22.45s；源manifest和新EXE合并清单中的2016 DPI节点均确认为PerMonitorV2。build-evidence.json与App-build.log保存在工程内 .tools/ui-check/dpi-fix-2026-11-16/；不把编译或静态清单核对当作字体实际改善证明。
- 依据主代理最终启动证据，旧PID22740已通过GUI完全退出并经宿主只读核对确认不存在；Start-Process启动新PID28628，唯一窗口id333418“性能测算 · 离线基础”。get_window_state已实际取得顶部画面/辅助功能树（AX）并将窗口置前台，主代理已保存window-state.json/startup.jpg/launch.json至工程内 .tools/ui-check/dpi-fix-2026-11-16/。当前DPI声明补齐且0错0警重新编译/重启显示，字体清晰度待用户实际确认，不宣称已清晰。页面实际尺寸/导航折叠有变化，本次不额外改窗口尺寸；官方未读取、真实接口禁用不变。此前启动无交互历史原文保留；本次GUI完全退出仅用于重启，不算托盘完整验收，也不代表完整布局/交互或稳定性验证。
- 118个测试入口均未运行；本轮未改字体、系统缩放、依赖或硬件相关代码/设置，未运行测算或硬件调用，生产仍为三个Unavailable适配器与null store。
- 本限定文档任务只更新根README.md/AGENTS.md，不改七份历史文档、不新增计划，不编译/测试/启动程序、不派生或提交推送。主代理负责 .tools/ui-check/dpi-fix-2026-11-16/report.md，本worker不写该目录。

## 性能界面紧凑布局（2026-11-16，当前最新）

用户已确认紧凑短设计：页面Padding24→16/Spacing16→10；ModeCardStyle与PanelStyle Padding16→10；页面标题28→24，5个20字号卡片标题→18；双图ColumnSpacing/RowSpacing16→10。只改MainWindow.xaml的12个数值属性/10行；正文及输入框字体、其他10/12间距、控件/绑定/事件/Can门禁/报告/三档结构/窗口大小/DPI和其余31个src/tests文件不变。

先前紧凑静态阶段（历史）：源码XML良构、节点及数值之外内容一致，当时App.exe/dll哈希未变；当时未编译、运行测试或重启/操作窗口，.build与窗口仍为紧凑改动前DPI版，暂无紧凑版新产物。该静态结论不代表实际布局验收，不再作为当前产物/窗口状态。设计/计划见docs/superpowers/specs/2026-11-16-performance-ui-compact-design.md与plans/2026-11-16-performance-ui-compact-plan.md；静态记录保存在.superpowers/sdd/performance-ui-compact/。

### 授权编译与启动查看（2026-11-16，最新记录）

- 用户“可以看一下”授权后，主代理执行 App -BuildOnly（无还原、无测试）：build-evidence.json/App-build.log显示退出0、0错误/0警告、20.51s；32个src/tests文件哈希编译前后未变，EXE合并manifest仍为PerMonitorV2。新MainWindow.xbf与App DLL已生成；EXE apphost哈希与旧版相同，不称全部产物哈希改变。
- 旧PID28628经GUI“完全退出”并经宿主只读确认不存在；新PID27332的唯一窗口id1052354、标题“性能测算 · 离线基础”。主代理sky activate/get_window_state实际观察顶部：性能侧栏折叠，办公/游戏/狂飙三卡、所选办公参数、一键测算上部可见；新版未自动最大化，窗口保留供用户查看。宿主只读最终核对确认PID27332仍运行，EXE路径精确匹配工程产物、标题一致。
- 编译、启动及显示证据保存于.tools/ui-check/compact-ui-2026-11-16/，包括build-evidence.json、App-build.log、launch.json、startup.jpg、window-state.json、result.json和主代理report.md；stdout.log/stderr.log均0字节。进程环境及日志重定向在本工程D盘内，不是全宿主零写入审计。

仅界面启动/顶部显示观察，未点击模式、编辑参数、测算或滚动，不代表完整交互/布局验收；字体清晰度和大小待用户确认。118测试未运行，硬件/官方同步仍为三个Unavailable适配器+null store。工程功能与目录结构不变；本次限定维护仅编辑六份文档，不改源码或.tools/ui-check，不编译/测试/运行/GUI/联网/提交/推送/建工作树/派生子代理。

## 顶部三档卡片进一步紧凑（2026-11-16，最新源码记录）

用户确认仅缩小办公/游戏/狂飙三个卡片。MainWindow.xaml仅变更七个尺寸属性：ModeCardStyle的Padding10→6，三个内部StackPanel的Spacing10→4，三个模式名称FontSize18→16。保留完整摘要、正文与输入框字体、三列/窄窗响应式、辅助功能、绑定/事件/门禁，下方参数/测算区和PerMonitorV2不变。

设计与计划见docs/superpowers/specs/2026-11-16-mode-cards-compact-design.md及plans/2026-11-16-mode-cards-compact-plan.md；源码与产物基线、静态核对和审查记录位于.superpowers/sdd/mode-cards-compact/。

先前七数值源码/静态阶段（历史）：本轮只做源码与静态检查，不编译/重启、运行测试、GUI或硬件/官方接口，不联网安装、不提交推送。现有运行产物是上次整体紧凑版，尚不含本轮改动；上次编译与顶部显示证据属于历史，不是本轮卡片显示验收。

### 授权编译尝试（2026-11-16，先前失败，历史）

- 用户当时回复“可以编译”后，主代理仅执行App -BuildOnly：退出1，耗时27.81s，10警告/2错误（MSB3027、MSB3021）。目标PerformanceTuner.App.exe被另一进程使用，10次复制重试后失败，不能称完整编译成功。
- 32个src/tests源码文件编译前后未变；EXE/DLL哈希仍与上次版本一致，但MainWindow.xbf已变化，当时.build/存在部分输出更新，不能称全部产物未变或纯上次产物。
- 主代理没有主动关闭或重启程序，未运行118测试或硬件测算，真实界面大小未验收。该次文档同步没有新增源码功能，生产仍为三个Unavailable适配器+null store，PerMonitorV2不变。
- 证据位于.superpowers/sdd/mode-cards-compact/compile-only-2026-11-16/：App-build.log、build-evidence.json、exit-code.txt、source-before.json；本次同步只读这些证据，不修改该证据目录或主代理在其中维护的报告。

### 授权编译重试成功（2026-11-16，最新记录）

- 用户陈述“已退出”后，主代理重试App -BuildOnly，已成功完整编译：退出0，耗时28.22s，0错误/0警告。“已退出”仅为用户陈述，本次不冒称已通过宿主核对退出。
- 32个src/tests源码文件编译前后未变；七处尺寸（ModeCardStyle Padding6、三卡内部Spacing4、模式名称FontSize16）确认，EXE合并manifest中的PerMonitorV2保留。
- 最新App DLL SHA256：6E121F1AE41ACDD2264D0E41EA84777C55AB91005B4B8073483838214E193BC1；MainWindow.xbf SHA256：35F9EA3CBF420022156F5FEE102BFE4AA2D18845EB8A37AA3009C46C8830925F。EXE apphost哈希仍相同；文件时间可沿用增量阶段，不声称所有产物时间全新或所有哈希改变。当前.build/为本次成功完整编译输出，不再以前次失败时的部分输出更新作为最新状态。
- 本轮没有GUI、启动或重启，没有运行118测试或硬件测算，真实界面大小尚未验收；本次文档同步没有新增源码功能，生产仍为三个Unavailable适配器+null store，真实硬件/官方偏移同步仍不可用。
- 本次成功证据位于.superpowers/sdd/mode-cards-compact/compile-retry-2026-11-16/：App-build.log、build-evidence.json、exit-code.txt。主代理在新证据目录并行维护编译报告；本次仅只读上述证据，不修改新证据目录或先前失败目录。

本次仅同步指定六份文档，不改源码、脚本、产物或证据，不编译/测试/GUI/启动/重启/硬件/联网/安装/提交/推送/建工作树/派生；不新增方案。
## 输入栏等高样图（2026-11-16，方案待确认）

用户要求先看样图，仅新增previews/uniform-input-height.html：所选档参数卡片将完整标题放在共享自动高度行，三个输入区域在下一行统一40px高并上下对齐；窄屏按标题/输入成组堆叠。仅界面草图，无硬件或官方接口、提交/保存行为；不改WinUI源码/依赖/构建产物，不代表软件中已实现或渲染验收。

工程功能不变；previews/仍为可丢弃布局参考，新增等高输入样图，目录用途由previews/README.md同步。当前运行/编译状态仍以上轮证据为准，本次不编译、测试、GUI操作或运行测算，不提交推送。
## 参数三输入栏等高（2026-11-16，先前源码/静态阶段历史）

用户确认previews/uniform-input-height.html方案后，参数标题改为独立Wrap标签，共用Auto行；三个原生TextBox为Height40、NoWrap、AcceptsReturnFalse、原生Padding10,9,6,9（视觉居中仍待验收），共用下一Auto行，保留完整文本绑定/编辑门禁/占位及LabeledBy标签关联。宽度600以上三列，600以下按标题/输入成组纵排，动态2/6个Auto行避免空白行。

本轮六源码写集为App/MainWindow.xaml、MainWindow.xaml.cs、新ParameterGridLayout.cs及Tests/ParameterGridLayoutTests.cs、Program.cs、Tests.csproj。新6个映射/边界/非法索引测试入口已注册，124入口均未运行；不称TDD或已通过。Grid回调外代码、参数网格外XAML和现有EXE/DLL/XBF保持，真实硬件及官方偏移同步仍不可用。

本轮仅源码和静态审查，不编译/测试、GUI/启动或重启/硬件测算，不联网安装、提交推送或工作树。原高度不一致截图是此前运行软件参考；新实际显示、键盘长文本导航/读屏、缩放和窄窗仍待专项验收。previews样图保持设计参考，不是运行结果。

### 等高App授权编译成功（2026-11-16，最新状态）

- 依据主代理“尝试编译”专项证据，等高App已用原CompileOnly.ps1仅App -BuildOnly成功编译：退出0、0错误/0警告、25.47s，.build已包含等高改动，但未显示验收。本次未编译Tests（App仅引用Core），124测试入口均未运行；未GUI、关闭、启动/重启或硬件测算。
- 编译前后34个src/tests文件哈希不变，无新增产品源码。新App DLL SHA256：4B16D0FF1708BFA4999DE0A8AFE8066B3F16003F3CFA3E268F0FB6F07BE07F90；MainWindow.xbf SHA256：D44F262648C492D320C921E27A5E44FEF105BDDD32F1E48FC65F881E5207E9A8。EXE apphost哈希仍相同，合并PerMonitorV2保留，不称所有哈希/时间都改变。
- 证据：.superpowers/sdd/uniform-input-height/compile-only-2026-11-16/的App-build.log、build-evidence.json、exit-code.txt；该目录report.md由主代理维护，本次只读。先前等高静态阶段及I1修复/初审历史保留，不改static-check/review或旧编译记录。
- 原生Padding路径的视觉居中、长文本导航、键盘/读屏、窄窗、高DPI及系统文字放大仍待运行验收；真实硬件/官方偏移同步仍为三个Unavailable适配器+null store。本次仅同步指定七文档，不改源码、脚本、证据或产物，不执行编译/测试/GUI/启动/硬件/联网/安装/提交/工作树/派生，不新增方案。


### 等高新版授权启动观察（2026-11-16，最新记录）

- 依据主代理“运行一下”专项证据：启动前宿主只读确认无同名进程，Start-Process成功启动PID36316；sky观察到唯一窗口3544166，标题“性能测算 · 离线基础”，已置前台并取得截图/AX，窗口保留供查看。
- 顶部三卡及办公参数三个输入栏边框上下对齐可见，GPU两行标题未挤压输入栏；未改模式/参数，未点击测算或滚动，非完整布局/交互验收。源码设Height40，不宣称截图实测40像素；AX标签可见不是读屏实测，视觉居中、清晰度、窄窗及高缩放仍未全面验收。
- 证据：.tools/ui-check/uniform-input-height-2026-11-16/下launch.json、startup.jpg、window-state.json、result.json。环境日志位于工程D盘内，不构成全宿主零写入审计。
- 本轮仅同步根README.md/AGENTS.md，未新编译或修改源码；此前编译0错误/0警告、25.47s保留，124测试入口均未运行，无硬件测算。旧静态、编译及DPI历史不改；本次文档同步不执行测试、GUI/启动、联网、提交或派生。

## 当前 ACPI 表只读采集：首次普通权限失败，后续管理员部分采集成功（2026-11-24）

- 首次普通权限下，`EnumSystemFirmwareTables` 大小查询返回 Win32 错误 `5`，没有取得表字节；这不表示系统没有 ACPI 表。之后用户授权的一次管理员采集成功，枚举 27 项/18 个签名并取回 18 张表，均通过完整性检查；10 个 SSDT 重复签名只能取回首份，清单状态为 `partial`。首次失败和后续结果均保留，详见 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/current-acpi-tables-2026-11-24/README.md`。
- 当时曾被自动审批审查拒绝的重试请求没有执行；后来用户另行授权并完成一次管理员采集。Windows API 限制仍在：重复签名只能按签名取回首个实例，不能据此声称当前完整 AML 集合。当前 DSDT 与 BIOS 候选表后续已离线反编译，CPU 功耗控制仍为 `Unavailable`。
- 没有执行 AML、写入 EC/MSR/参数、服务控制、切档或负载。已有采集结果保留；任何新宿主读取仍需明确范围与授权。


## Blender + WPR 调度诊断包离线准备（2026-11-27）

新诊断包已放在 `.tools/blender/scheduler-diagnostics-2026-11-27/`，目前只完成离线准备，尚未获准实机运行。它不代表 CPU 成绩，也没有解决实机根因。将来运行前须重新取得用户明确批准，并确认当时的性能档位。50 ms 目标节拍、100 ms 样本/间隔上限、85°C 停止线和 4 轮预热 + 3 轮计分规则保持不变。上次实际 Blender 运行的 WPR 状态文本在中文目录名前被截断；另一次 ProcMon 只能证明它自己的中间 ETL 写入位置，不能证明下一轮所有中间文件的实际路径。



