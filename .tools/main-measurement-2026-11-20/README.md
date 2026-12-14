## 2026-12-13 游戏模式 CPU 计时修复与历史功耗调查完成，修复版尚未部署

[离线验收](../../outputs/cpu-limit/review-20261213/result-report.md)已验证三段进度条中的结束标记和计分时钟精确换算。四轮原始日志共 84 个场景全部可读，其余 83 个场景的计时与成绩保持一致。85 项定向测试通过，四个发布目标均无警告与错误。两档 18 个计分场景都通过时钟匹配。设备能量的更新时间仍未证实，精确计分功耗保持未知。两次首温差 8°C，原配对未通过，历史终态不变。

[逐处理器复算](../../outputs/cpu-limit/review-20261213/processor-ratios.svg)覆盖 217 次完整渲染。75 W 的 2、3 号持续偏低，另两次 60 W 的 0、1 号也出现过类似差异。18.27 W 那次则全部 12 个编号偏低。缺少写入前同负载的逐处理器记录，无法确认触发源。参见[历史调查](../../outputs/cpu-limit/review-20261213/power/result-report.md)、[设备时钟核查](../../outputs/cpu-limit/review-20261213/energy/result-report.md)和[后续对照方案](../../docs/gcu-cpu-timing-and-power-review-2026-12-13.md)。本轮仅离线工作，没有新现场授权或新测量包，生产目录 `.build/pf/` 未变。

`BlenderSceneTiming` 只接受能够拼回合法进度条的相邻片段，保留调用身份、重复标记和后续样本检查。`BlenderScoreInterval.UniqueTick` 按采集器的整数纳秒转换规则还原唯一时钟计数，供日志、报告及能量核对共用。原温控目标和 100 毫秒保护保持。

以下保留此前记录。

## 2026-12-13 游戏模式 60 W 诊断完成，低功耗未重现

[现场验收](../../outputs/cpu-limit/watch-60w-20261213/acceptance-60w/result-report.md)已核对 21 对计时标记。四套预热、三套计分全部完成。21 次渲染的平均功耗为 59.57 W，三套计分平均总分为 97.5195 样本/分钟。上次平均 18.27 W 的低功耗未重现。候选 `5dc29d6f` 和计划 `537052d9` 的单次许可已用，原启动命令已失效。75 W 尚未获许可，正式推荐关闭。

以下保留此前记录。

## 2026-12-13 修复版 60 W 完成七套，渲染平均功耗 18.27 W，75 W 待评估

[本次现场记录](../../outputs/cpu-priority/markers-20261213/acceptance-60w/result-report.md)确认完整游戏 60 W 的 21 个渲染场景和 9 个计分场景全部通过。渲染期间的平均功耗偏低，待核查原因。75 W 尚未启动。下文为历史进展。

## 2026-12-13 计分结束标记漏读已修复，原始日志 21 个场景回放通过

[CPU 采集](cpu-calibration/README.md)已修复进度条被 Blender 结果消息分开时的结束标记识别。新两档程序已部署并通过文件核验，现场待确认。详见[修复报告](../../outputs/cpu-priority/markers-20261213/result-report.md)。以下为历史记录。

## 2026-12-13 完整游戏 60 W 和 75 W 已接入温控线程提级，两档待现场验证

[CPU 采集](cpu-calibration/README.md)已在完整游戏 60 W 和 75 W 启用温控线程提级。只提高负载启动后温控循环的优先级，退出时恢复。两个新候选均只完成文件核验。详见[本组交接](../../docs/gcu-full-cpu-highest-pair-2026-12-13.md)。以下为历史进展。

## 当前状态：S1 实测平均频率已接通纯离线读取（2026-12-08）

GPU 新增时间加权纯计算器；CPU/GPU 阶段读取与报告只在具备本轮身份、完整计分同窗和已验证区间语义证据时产出实测平均频率。CPU 按场景使用原 APERF/MPERF 计算器，GPU 按左端值代表区间并限制采样缺口；旧 V1/V2、当前瞬时 NVML、证据不足和不完整阶段仍为 null。FormalEligible=false，ControlVerified 原语义保持，未接新硬件采集或正式推荐。

131 个精确离线用例通过，补充修正后的受影响回归 98/98、真实 V1/V2 文件历史读回 2/2 通过；Tests/GPU/CPU Host/App 独立 Release 均零警告零错误。工程为 WinUI3/C# 性能测算模块：src/产品与证据计算、tests/回归、docs/契约、outputs/历史、.tools/既有采集。S1 构建与验证在 .build/s1-build/，全部指定进程环境与独立包缓存在 .build/s1-env/。未启动 App/GUI/UAC/服务/硬件负载、Prepare，未 commit/push。下文是历史阶段记录，完整原字节保留。

## Direct3D GPU 内部测量阶段已完成离线接入（2026-12-03）

`gpu-calibration/` 已接通阶段运行编号、模式/频率请求、计分、功耗和原始数据保存及只读报告，失败窗口保留而无有效得分。11 项新增及 50 项相关离线用例共 61/61，Tests/GPU/App Release 均 0 警告、0 错误，真实只读 CLI 合成数据 6/6。保护及采集窗口保持，独立审查的两项重要问题已修复并通过回归；本轮未运行真实设备或负载。[GPU 接入记录](../gpu-measurement-20261203/README.md) · [使用说明](gpu-calibration/README.md)。此前“GPU 不开发”是旧批次范围，已由本次选择取代；正式 CPU/GPU 自动扫描、锁频和推荐仍待完整接入。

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

cpu-calibration/BlenderOpenDataCapture.cs已按用户要求仅把办公完整检查间隔上限改为125ms，完整离线487/487、两构建0警告/错误；其他模式100ms、样本年龄100ms、目标50ms、80/85°C、AboveNormal和4+3保持。本目录保留CPU/GPU遥测校准工具，相关离线验证与新产物放在[本轮目录](../blender/office-interval-125-2026-11-29/README.md)，旧已执行包保留。没有新实机许可或运行。以下为历史状态。

## 最新状态：限时诊断在87°C停止，真实渲染仍未验收（2026-11-28）

用户批准并确认游戏模式后，一次限时诊断已执行并结束，许可已消费、无自动重跑。新校准器实际使用b52和r中的短脚本参数，日志到monster场景读取；没有采样进度或完成统计，完整预热0、计分0。首轮末次87°C触发85°C停测线，60秒取消未触发，不能把本次当成完整渲染或取消分支的现场验收。

53次温度均有效且与原始MSR还原一致；最大完整判定间隔53.0763ms，未超过100ms。最后判定至首轮收尾24.8698ms，不能视为单独kill耗时。日志记录受控进程末态0，DTS关闭成功、EMI未报告关闭错误；温度异常的终止路径来自既有实现，本次没有单独的终止调用记录。请求器/helper退出0、外层无超时或兜底kill，意味着诊断证据写入，不表示Blender自然完成。此次无WPR/ETL，升温原因及历史>100ms根因仍未定位。

运行后、状态文档更新前：14039缓存、44保护文件和25固定输入匹配；r仅新增1683字节launcher日志，b52/pyc未变。7份待更新状态文档先保存在本包before-status-update；旧授权、披露、准备核验和输入清单保持历史，不回写。下一问题是首轮过早温度停止，先离线查现有证据，再提出具体对照；50/100ms、80°C首次起温、85°C停止、4+3与CPU Unavailable均保持。

工程为WinUI 3/C#性能测算模块：src/产品、tests/离线测试、.tools/工具与证据、docs/设计。本次结果保存在.tools/blender/render-short-check-2026-11-28/output/和.tools/blender/results/blender-render-short-536a3927ac7145b7962ba5c21a8f1182/；未修改产品代码、提交推送或重启根Plan/Goal。以下保留准备时及更早历史状态。

[本次分析](../blender/render-short-check-2026-11-28/analysis.md) · [温控与阶段证据](../blender/render-short-check-2026-11-28/execution-evidence.json) · [文件复核](../blender/render-short-check-2026-11-28/file-review.md) · [下一问题](../blender/render-short-check-2026-11-28/next-step.md)。

## Blender短副本接线离线完成（2026-11-28）

新校准器默认使用独立本地launcher 3.3.0+b52.1，benchmark显式选择.tools/b52/blender.exe，固定身份/路径与manifest一致，异常时拒绝而不回退。Go8项顶层/15子用例、C#465/465通过，两项Release构建0警告/0错误；Go/C#独立审查均0/0/0。详见[实施与最终证据](../blender/short-copy-integration-2026-11-28/implementation-report.md)。

新产物在.tools/blender/local-launcher-b52及short-copy-integration-2026-11-28/build/green/bin/CpuCalibration/Release/net10.0；旧已执行包未替换。本轮没有真实launcher/Blender、WPR、UAC或硬件运行，没有新成绩，历史温控根因未解，CPU仍Unavailable。50/100ms、85°C、4+3保留。下一问题为新的最小实机接线验证，须另行具体披露批准。以下保留历史快照。

## 短副本接入接口已查清（尚未实施，2026-11-28）

官方3.3.0源码没有自定义EXE参数；现有短副本不会被当前launcher自动采用。本轮仅完成接口调查和待实施补丁，原版launcher及校准器运行逻辑未改，未构建或测试。下一步需取得工程内Go工具链/依赖下载与离线构建许可后实施独立本地launcher入口，再接线校准器。详见[方案与证据](../blender/short-copy-integration-2026-11-28/README.md)。没有新Blender/WPR/硬件运行，温控与4+3不变，CPU仍Unavailable。以下保留历史记录。

# 主测算遥测工具

## Blender 短运行目录修复（离线完成，2026-11-25）

运行、缓存和新结果统一使用工程内 `.tools/blender/`，新结果位于 `.tools/blender/results/`；校准项目仍在原 cpu-calibration 目录。旧包、历史日志和 `.tools/b52` 副本保留。只改变路径与相关断言，温控、四轮预热/三轮计分、重解析保护、固定包校验和证据写入规则不变。

已复制并逐字节核对 6,686 个文件、1,583,934,694 字节。112 个已知程序集依赖路径最长由 275 缩为 221 字符；整个包仍有 45 条其他路径至少 260、最长 306，不能据此保证完整渲染通过。离线测试 **422/422**（46 项 Blender 用例），两项 Release 构建均为 0 警告/0 错误；主线程核对源码/产物及 17 个受保护历史文件摘要一致，任务复审和最终整体复审均通过，未发现新增问题。

本轮没有启动真实 Blender/launcher、硬件采集、提权或联网，也没有提交/推送。此前单次实机许可已消费；下一步按新清单申请一次完整跑分；本次实机许可尚未取得。正式 CPU 扫描仍为 `Unavailable`。

[新运行目录](../blender/README.md) · [实施计划](../../docs/superpowers/plans/2026-11-25-blender-short-runtime-path.md) · [验证](../build-environment/logs/blender-short-runtime-path-2026-11-25/controller/verification.json) · [下一次运行清单](../blender/short-path-run-disclosure-2026-11-25.md)

[最终独立复审](../../.superpowers/sdd/2026-11-25-blender-short-runtime-path/final-review.md)

以下为此前阶段记录，当前代码与许可状态以上述说明为准。

## Blender 短路径版本检查通过（2026-11-25）

另行获准的一次普通权限 .tools/b52/blender.exe --version 于北京时间 22:41:30.777–22:41:31.587 完成，约 0.811 秒，退出 0，正常输出 Blender 5.2.0 LTS；stdout 1365 字节、stderr 为空，未超时或重跑。许可已消费，未提权、渲染或调用项目硬件采集器。

原深目录版本检查以 STATUS_NAME_TOO_LONG 失败；完整短副本 6,525 个文件、944,682,178 字节已逐文件核对一致，本次 EXE 摘要复核一致。两次记录的参数、工作目录和四个重定向环境变量相同；完整继承环境未入档。缩短目录后版本入口可启动，支持路径过深是该启动失败的原因；具体失败加载步骤及完整跑分尚未验证。独立复核未发现记录问题，见[结果与对照证据](cpu-calibration/blender-open-data/results/startup-short-version-143f353b67e243eabf1f3ccf5073c6d2/README.md)。

下一步修正独立跑分工具的运行/缓存路径并做离线回归，再披露和申请新的完整实机运行。当前未改产品或校准器源码，未运行构建/测试、提交或推送；正式 CPU 扫描仍为 Unavailable。

## Blender 详细日志版实机尝试（首轮未返回结果，2026-11-25）

获准的一次管理员诊断于北京时间 22:24:37.700–22:24:57.196 完成，约 19.496 秒，退出 1。依赖准备成功，但 monster 首轮预热仍未收到 Benchmark JSON；完整预热/计分均为 0，summary=null。详细日志已保存实际路径和参数，stdout 为空、无 Blender 自身输出，原生退出码及根因仍未知。103/103 温度样本有效，首条 38°C、最高 42°C；受控活动进程数归零，DTS/EMI 清理无错误。

许可已消费，没有重跑；档位标签为用户提供的“办公”。原始文件与摘要独立复核一致，直接依赖文件离线检查未发现明显缺失；下一步建议普通权限 `blender.exe --version` 获取原生退出码，该检查随后已另行获准执行，结果与新检查状态见顶部。正式 CPU 扫描仍为 `Unavailable`。见[本次结果与日志](cpu-calibration/blender-open-data/results/blender-cpu-reference-3616de77ca5f4de1b1f899b5bee63333/README.md)。本轮未改产品代码、构建或重跑离线测试。

## Blender 详细日志补充（离线完成，2026-11-25）

现有 benchmark 命令已追加 `--verbosity 3`，请求官方启动器把 Blender 自身输出写入每轮独立的 `stderr.txt`，JSON 仍单独保存。非零退出的模拟用例验证原文、文件大小/SHA-256、未完成状态和无成绩摘要；失败后不自动重跑。温控和七轮流程不变。

本轮离线测试 **421/421**（含 45 项 Blender 用例），两项 Release 构建均为 0 警告/0 错误；独立复审未发现问题。旧工具、DLL、两次实机 manifest 与执行标记共 9 项摘要不变，6 份原始流仍匹配旧 manifest。未启动真实 Blender、硬件采集或提权；此前启动失败的原因尚未查明，正式 CPU 扫描仍为 `Unavailable`。见[本轮验证](../build-environment/logs/blender-verbose-diagnostics-2026-11-25/controller/verification.json)、[独立复审](../../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/verbose-diagnostics/independent-review.md)和[下一次运行清单](cpu-calibration/blender-open-data/verbose-run-disclosure-2026-11-25.md)；其后该清单已获准执行一次，结果和当前许可状态见顶部。

执行偏差：子代理首次读取需求误用默认 PowerShell；命令仅请求读文件，系统附带写入未审计。已纠正并记录于[实施报告](../../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/verbose-diagnostics/implementation-report.md)。

## Blender 修复后管理员尝试（首轮未返回结果，2026-11-25）

用户在新版清单披露后允许一次管理员运行及 Windows 可能的工程外系统记录，档位标签为“办公”（用户提供、未经独立验证）。北京时间 22:00:50.364–22:01:01.545 采集约 11.181 秒后退出 1；启动器通过准备阶段，Blender/三个场景均被识别为本地可用。

官方 CLI 在 monster 首轮预热报错 `Did not receive Benchmark JSON Data`，stdout 为空；完整预热 0、计分 0、summary=null。76/76 温度样本有效，第一条 51°C、最高 58°C，未触发 85°C 停止线；受控 Job 内活动进程数归零、DTS 关闭成功、EMI 无关闭异常。根因尚不明确，也未证明完成有效渲染。

原始日志和摘要已独立复核并保留。许可已消费，没有自动重跑；随后已完成详细日志机制核对与离线补充，当前状态见顶部。正式 CPU 扫描仍为 Unavailable。本轮未改源码或重跑构建/离线测试。见[本次结果与证据](cpu-calibration/blender-open-data/results/blender-cpu-reference-58a9de200d8d40cca6372c80e31f036d/README.md)。

## Blender 启动缓存修复（离线完成，2026-11-25）

已修复启动器准备顺序：先校验工程内保存的 CLI 3.3.0 ZIP，再比对/复用 EXE 与配套文件；有效缓存不请求启动器 ZIP。损坏缓存或路径异常报错并保留，缺少 ZIP 才进入原官方 HTTPS 分支。Capture/Entry 的错误保留完整异常链和堆栈，并写入 manifest 与文本日志。后续官方 CLI 的 Blender/场景检查仍可能联网，旧 SSL 底层原因未查明。

新增 7 项回归均有修复前失败、修复后通过的记录；主线程最终完整离线套件为 421/421（含 45 项 Blender 用例），CpuCalibration 与 Tests 两项 Release 构建均为 0 警告/0 错误。独立复审未发现 Critical/Important 问题；一项目录占位测试的异常断言改进记为后续待办，不影响当前实现。该离线修复阶段未联网、启动 Blender、提权或访问硬件；其后管理员尝试见顶部，单次实机许可已消费，正式 CPU 扫描仍为 Unavailable。 [验证记录](../build-environment/logs/blender-cache-repair-2026-11-25/controller/verification.json) · [下次运行清单](cpu-calibration/blender-open-data/retry-run-disclosure-2026-11-25.md)。

## 首次 Blender 管理员尝试（连接失败，2026-11-25）

用户已明确允许一次管理员跑分及可能的 Windows 系统记录，档位标签为“办公”（用户提供，未经独立验证）。本次于北京时间 2026-11-25 21:32:08–21:32:09 启动并退出 1：CPU 身份与交流供电检查完成，但在重新下载官方启动器 ZIP 时出现 SSL 连接错误，尚未启动 launcher/Blender 子进程、打开 DTS/EMI 或运行负载。预热和计分均为 0，结果为 capture_incomplete、summary=null；这次许可已消费，没有自动重跑。 见[本次结果](cpu-calibration/blender-open-data/results/blender-cpu-reference-2da4185d6a7643d4a8173fefe0660bfb/README.md)。

## Blender 依赖准备完成（2026-11-25）

此前普通权限依赖准备已完成：CLI 3.3.0 已识别 Blender 5.2.0 和 monster/junkshop/classroom 三个固定场景。四个压缩包均匹配官方大小/SHA-256；Blender 的 6,525 个解压文件已逐项比对，配套脚本 3.1.2 已下载。三个场景已使用获准的 Windows tar.exe 完成解压，共 135 个文件、610,904,619 字节，条目类型、路径和长度与归档清单一致；官方启动器退出 0，确认三个场景均在本地可用，没有重新下载。该依赖准备阶段没有运行 Blender 渲染、读取硬件或提权；后续管理员尝试见顶部，正式 CPU 扫描仍为 `Unavailable`。 见[准备记录](cpu-calibration/blender-open-data/preparation/prepare-2026-11-25T12-41-57-126Z-85df8f6b/README.md)。

## CPU 能力只读核查完成（2026-11-22）

用户明确批准的一次 CPUID/MSR 只读核查已完成，退出码 0，结果 `capture_completed`。主机为 i5-11400H、单封装、12 个逻辑处理器；CPUID.06H:ECX[0] 置位。0x606、0x610、0x614 及每个逻辑处理器两轮 0xE8/0xE7 计数均返回状态 0、数量 1；0x610 bit 63 为 0。未写寄存器、切档或运行 CPU 负载。

APERF/MPERF 计数窗口为 492.297–616.149 ms，处理器间不同步；CPUID.15H 算出的 TSC 标度是 806.4 MHz，不是核心频率。后台活动未测量，所以本次只证明本机读取通道可用，不证明正式平均频率、功耗控制或恢复安全。39/39 项独立工具离线测试通过，两个项目构建均 0 警告、0 错误；正式 CPU+GPU 扫描继续不可用。 [原始结果](cpu-temperature/cpu-capability-result-639308872161798611.json) · [分析](cpu-temperature/cpu-capability-capture-analysis-2026-11-22.json) · [工具说明](cpu-temperature/README.md)

## APERF/MPERF 窗口跟进只读采样（2026-11-24）

用户另行批准的一次管理员只读采样已完成，入口状态为 `capture_completed`，12 个逻辑处理器的 48 次计数读取均成功，打开、加载和关闭 NTSTATUS 均为 0。第一轮 APERF 起点/MPERF 终点跨度为 27.1166/27.0246 ms，第二轮为 0.6483/0.6400 ms；基于原始单调时间戳独立复算一致。两份样本的保守共同覆盖分别为 491.6558/501.0557 ms，但没有在共同覆盖边界上读取计数，仍不能生成共同窗口频率或选择通过门槛。原始文件为 [新采样](cpu-temperature/cpu-capability-result-639311178688502203.json)，摘要见[跟进分析](cpu-temperature/cpu-capability-followup-analysis-2026-11-24.md)，原始边界对照见[窗口比较](cpu-temperature/cpu-capability-window-comparison-2026-11-24.md)。入口使用的 `.tools/dotnet/dotnet.exe`、输入程序集和结果均在 D 盘工程目录，没有使用 C 盘 Python。没有计算平均频率或启动负载，正式 CPU 测算仍不可用。

## CPU 短测第三次完成诊断运行（2026-11-22）

用户提供的 WinUI 原始结果为 `capture_completed`、未取消。北京时间01:01:33.116–01:01:34.369，起温53°C、最高78°C；1,182次温度读取成功，590个负载批次完整。计分窗口完成182,784次摘要，约182,713.40次/秒，平均CPU封装功耗49.0942W。DTS以NTSTATUS 0关闭，`Errors=[]`、`ProductReady=false`。 [原始结果副本](cpu-calibration/cpu-short-result-639308772931162132.json) · [分析](cpu-calibration/cpu-short-app-run-analysis-639308772931162132.json)

与上一条完成样本相比，速度高约7.50%、功耗低约1.07%；与更早完成样本相比，速度高约8.07%、功耗高约7.02%。后台活动未量化，不能据三次短测确认重复性或解释差异。此次仅分析用户提供的记录，没有运行硬件、构建或测试；不自动重测。

## CPU 短测第二次诊断运行完成（2026-11-22）

WinUI 短测本次 `capture_completed`，起温47°C、最高79°C；1,098次温度读取成功，548个批次完整，1.0008867秒计分窗口完成170,112次校验摘要，约169,961.30次/秒，CPU封装平均功耗49.6253W。DTS关闭状态0，`Errors=[]`，`ProductReady=false`。 [原始结果](cpu-calibration/cpu-short-result-639308766860411184.json) · [分析](cpu-calibration/cpu-short-app-run-analysis-639308766860411184.json)

与上次完成的诊断相比，速度高约0.53%、平均功耗高约8.18%；两次结果不足以判断长期重复性，且后台活动未量化。本次许可已消费，不自动重测；原始文件哈希为 `EC911F4FDEB7E09ECCEC81286A31C85BA8A16832C9A5575BB3C916C1E33DFC4F`。

## CPU 短测在 86°C 触发保护停止（2026-11-22）

WinUI 内确认并运行了一次。起始温度 67°C，116 次温度读取全部成功；达到 85°C 停测线时读到 86°C，程序停止。此前 58 个完整批次共完成 22,272 次校验摘要，但 `MeasurementWindow=null`，未进入计分阶段。DTS 句柄以 NTSTATUS 0 关闭；异常文本是预期停测原因，不是温度读取失败。

原始 JSON 位于 `cpu-calibration/cpu-short-result-639308753944225676.json`，SHA256 为 `F96089C3891AEB0D94642FAAE149A7628A803D1C641D93DC46DF6E6B7E257A19`；App 输出目录中的原文件保持不变。后台活动未量化，升温原因未知，`ProductReady=false`；本次授权已消费，不重试。 [分析记录](cpu-calibration/cpu-short-app-run-analysis-2026-11-22.json)

## WinUI CPU 短测诊断入口已接入（2026-11-22）

性能页现在提供独立的“CPU 短测诊断”入口，启动前需用户确认。界面说明约 1.25 秒 CPU 负载、交流供电、起始温度不高于80°C、85°C停测、管理员权限、PawnIO 和当前已验证主机范围，并提醒 Codex 等 CPU 密集型后台任务会影响结果。运行时可停止；完全退出时会取消本次采集并等待清理。

诊断原始 JSON 写入应用目录的 `cpu-calibration/`，界面显示证据路径。短测不会改 CPU/GPU 参数或档位，也不会生成正式报告/推荐；正式扫描和默认硬件会话仍未接通。App 与 Tests 构建均为0警告、0错误，355/355离线测试通过，App输出目录的 PawnIO SDK 和 IntelMSR 模块摘要匹配固定依赖。该接线验证阶段没有启动 GUI 或执行实机短测；之后的实际运行见上节。离线套件含少量哈希测试。 [本阶段接线验证](cpu-calibration/cpu-short-app-integration-verification-2026-11-22.json)

其他设备使用 PawnIO 读取路径时仍须逐机安装驱动并独立验证。

## CPU 短负载复测完成一次（2026-11-21）

用户批准一次 `--run-short-cpu` 复测，并确认测试时没有明显后台负载、散热正常。复测退出0，原始状态 `capture_completed`，无错误且未取消。北京时间22:51:44.414–22:51:45.722，温度从42°C升至最高67°C，没有触发85°C停测线；1066次温度读取全部有效。 [原始结果](cpu-calibration/cpu-short-result-639308695044120208.json) · [执行](cpu-calibration/cpu-short-rerun-execution-2026-11-21.json) · [分析](cpu-calibration/cpu-short-rerun-analysis-2026-11-21.json)

532个批次全部完整，每批384次已校验摘要；1.0016095秒计分窗口内完成169,344次，约169,071.88次/秒，平均CPU封装功耗45.8727W。DTS关闭NTSTATUS为0。该一次诊断得分不等于正式产品标定，原始 `ProductReady=false`，正式CPU/GPU扫描仍未接入；独立短测诊断入口于2026-11-22接入WinUI。本次许可已用完，没有自动重试、切档、调参或GPU负载。

此前同日一轮从66°C开始、在预热阶段达到86°C并触发既定停止线，旧记录保持不变。两次起温和结束状态不同，不能由此确定差异原因或证明长期稳定。两轮原始文件和离线验证记录均保留；348/348离线测试仍为前阶段结果，未重跑。

以下为本次复测前一轮在预热阶段触发温控停止的原始记录。

## 首次 CPU 短负载在预热阶段触发温控停止（2026-11-21）

用户批准的一次 `--run-short-cpu` 已执行，退出1。开始读数66°C，预热第77批后86°C达到85°C停测线；首批起至末批尾244.9563ms，154次温度读取有效，DTS关闭成功。没有正式计分或有效平均功耗，29,568个摘要只属于预热工作。 [原始结果](cpu-calibration/cpu-short-result-639308623376816342.json) · [执行](cpu-calibration/cpu-short-execution-2026-11-21.json) · [分析](cpu-calibration/cpu-short-analysis-2026-11-21.json)

该轮确认了观察到超温后的停测路径；EMI释放仅有源码路径依据，没有单独关闭结果。后续另经明确许可执行了一次复测，详见上节。旧失败状态和日志保持，348/348离线结果未重跑。

## CPU 短负载温控接线离线完成（2026-11-21）

`cpu-calibration/`已接入原DTS读取器、SHA256负载和EMI窗口，只有显式 `--run-short-cpu` 才进入真实操作。首轮方案为<=80°C开始、>=85°C停止，读数年龄/检查间隔/合作式单批时限均100ms，250ms预热+1000ms计分；保持当前档位、交流供电，无GPU负载或参数写入。全部限值和硬实时限制见 [工具说明](cpu-calibration/README.md)。

CpuCalibration与Tests构建均0警告/0错误，348/348离线用例通过（本轮新增21项）；独立静态审查无阻断。实际CPU负载尚未运行，正式界面未接通本硬件路径，下一步仅为待用户批准的一次具体短负载。 [验收记录](cpu-calibration/thermal-integration-verification-2026-11-21.json)

以下为此前无测试负载采集及安装记录，当前接线状态以上节为准。

## CPU DTS 首次实际读取已完成（2026-11-21）

用户同意安装后的下一步，已完成一次约30秒、当前档位且没有测试负载的直接温度采集。60/60帧成功，打开/模块加载/初始化/读取/关闭状态均0；原结果保存在 `cpu-temperature/cpu-dts-result-639308607362266080.json`。温度65–95°C、平均70.85°C，单次读耗时0.0113–0.0803ms；第41帧95°C，用户不确定当时后台活动，不能视为纯空闲常态。 [执行记录](cpu-temperature/cpu-dts-execution-2026-11-21.json) · [分析](cpu-temperature/cpu-dts-idle-analysis-2026-11-21.json)

本轮确认本机直接读温度和关闭流程可用，未接入产品或启动负载；停测温度、样本有效期及批次检查间隔仍待确定。主线程及子代理离线核对一致，未重跑历史用例。以下安装和准备段落保留原阶段含义。

## PawnIO 官方安装已完成（2026-11-21）

用户批准先安装 PawnIO。已验签的 2.2.0 Official 安装器通过标准 RunAs 执行一次，退出 0，未要求重启；安装后驱动文件版本 2.2.0、签名有效，服务 Running，设备 `ROOT\PAWNIO\0000` 状态 OK、问题码 0。安装前原有驱动文件和停止服务，无关联设备或卸载项，本次已完成安装。 [执行记录](cpu-temperature/pawnio-install-execution-2026-11-21.json) · [安装核对](cpu-temperature/pawnio-install-verification-2026-11-21.json)

本次未运行 CPU 温度采集或负载，未加载诊断 SDK/模块，产品未接入。后续若其他设备使用正式功能也需依赖 PawnIO，须按用户要求明确告知逐机安装驱动；现有诊断器仍限定 i5-11400H。 [工具与待执行范围](cpu-temperature/README.md)

以下为安装前的离线验证和方案历史，当前安装状态以上节为准。

## CPU DTS 独立读取器离线完成（2026-11-21）

`cpu-temperature/` 提供固定 PawnIO SDK 的独立 C# 入口与测试项目。最终构建均 0 警告/0 错误，31/31 项纯替身用例通过；真实 DLL、CPUID、MSR 与驱动均未执行。入口只读 `0x1A2`/`0x1B1`，按已知机型和单封装验入，保存原状态/数量/时间，最多 60 帧、约 30 秒发起预算。实际系统调用没有硬超时。

`cpu-temperature/deps/` 保存从本目录已验签安装包及 ZIP 静态取得的 x64 PawnIOLib.dll 和 IntelMSR.bin，两个哈希固定，DLL 签名有效。没有执行安装程序或改变系统。构建脚本新增 `CpuTemperature`、`CpuTemperatureTests`，旧产品和 PDH 工具回归未重跑。 [工具、实际命令及待许可范围](cpu-temperature/README.md) · [离线验收摘要](cpu-temperature/offline-verification-2026-11-21.json)

以下方案段落记录实现前的调查，当前实现状态以上节为准。

## CPU DTS 方案来源核对（2026-11-21）

当前只完成独立 CPU 温度读取方案，没有实现新读取器或进行实机操作。候选固定为 PawnIO 2.2.0 Official + 官方 IntelMSR 0.2.12，使用保留 NTSTATUS 的 SDK；初始化读取 `0x1A2` 后逐帧只读 `0x1B1`。读取失败不补零，不以默认 100°C 替代温度参考。 [完整方案与安装影响](../../docs/cpu-dts-read-plan-2026-11-21.md)

- `cpu-dts-public-source-snapshot-2026-11-21.json`：固定源码摘录、blob SHA、发布资产元数据、作者卸载说明与安装包 Authenticode 检查结果。
- `cpu-dts-pawnio-wiki-excerpts-2026-11-21.json`：官方 Wiki 固定修订中的安装目录、许可区别与分发建议原文。
- `cpu-dts-source-review-2026-11-21.json`：主线程与子代理结论、文件摘要、时间语义、已验证和待验证范围。
- `intel-631121-tgl-volume1-rev012.pdf` 与 `intel-631121-dts-page-76.png` / `intel-631121-dts-page-77.png`：覆盖 Tiger Lake H 的官方资料及已目视核对的温度章节，区分 MSR 瞬时值与 PECI 256 ms 平均值。
- `PawnIO-setup-2.2.0.exe`、`PawnIO-modules-0.2.12.zip`：从官方 release 保存到本目录的静态检查文件，哈希与发布元数据一致；安装包签名 Valid。没有执行、安装、加载或解包到系统目录，不能因文件已存在就视为安装获准。

SDK/驱动本身有写能力，拟定入口仅暴露固定读取。每次真实读取用同一单调时钟的读前时间参与软件年龄检查，不冒充内部传感器时间；同值不等于旧帧。正式短负载仍待读取器离线验证、依赖文件核对和按范围批准的本机验收。本轮未重跑产品或 PDH 工具测试，历史 327/327、23/23 保持各自原阶段含义。

## PDH 与 WMI 温度对照工具（2026-11-21）

用户批准的一次只读采集已执行：PDH 60 帧，WMI 59 帧且无采样错误。汇总入口解码中文路径失败，原结果保留 `capture_incomplete`；独立 WMI JSON 已保存，现已离线核对时间并恢复比较。共同覆盖内 57 对中 55 对同值，两路均有约 7 秒重复段，尚不能确认底层温度最大延迟。工具无需 HWiNFO，不与旧 CSV 跨时段配对，也不启动 CPU/GPU 测试负载。 [本次结果与限制](../../docs/main-measurement-workflow-2026-11-20.md#pdh-与-wmi-本次采集和离线恢复)

- `pdh-wmi-thermal-result-1795259526968325300.json`：沙箱内首次添加计数器失败，`0xC0000BC8`，0 帧且未启动 WMI。
- `pdh-wmi-thermal-result-1795259624500776500.json`：经正常审批在沙箱外完成 60 帧 PDH，WMI 子进程退出 0，汇总编码失败；原状态和错误保持。
- `windows-thermal-comparison-639308564249014710.json`：同一时段独立保存的 59 帧 WMI，`capture_completed`。
- `pdh-wmi-thermal-analysis-2026-11-21.json`：原文件哈希、运行时间关联、状态核对、57 组近邻配对及限制；不把离线恢复当成原入口成功。

- `pdh_thermal_reader.py`：复用一个 PDH 查询，固定添加 `\Thermal Zone Information(\_SB.ECTZ)\Temperature` 与 `\Thermal Zone Information(\_TZ.TZ00)\Temperature`。通过 PdhAddEnglishCounterW 使用英文名称；名称或实例不存在即报告失败，不枚举其他对象或尝试其他路径。仅在 open 时加载系统 PDH，导入无硬件操作。
- `pdh_wmi_thermal_probe.py`：显式 `--read-only` 才运行，先检查原 WMI 脚本 SHA256，再隐藏启动一个 PowerShell 子进程运行原脚本，同时读取 PDH。编码修正版通过 `-Command` 明确控制台 UTF-8 并转义脚本路径；父进程先保留 stdout/stderr 的 Base64 原字节，再严格 UTF-8 解码。解码失败标记不完整，不替换乱码后继续解析路径。计划每 500 ms 一组，最多 60 组、30 秒发起预算；系统调用没有硬超时，结束可能晚于 30 秒。慢调用后不补发密集采样。
- PDH 保存查询前后 UTC/单调时间、原始 FILETIME、raw/formatted 状态、计数器 CStatus、类型和原始数据。格式值使用 DOUBLE | NOSCALE | NOCAP100，Temperature 单位为 K，摄氏度按 K−273.15；后续与 WMI 的 Temperature 同单位比较。WMI HighPrecisionTemperature 仅另行保留，不能直接混入该项对照。
- 正常完成保存新的 `pdh-wmi-thermal-result-*.json`，其中包含 WMI 新结果的路径、哈希和原始内容；原脚本另存 `windows-thermal-comparison-*.json`。结果文件使用独占创建，不覆盖旧日志。`pdh-wmi-temp/` 仅用于本次 PowerShell 的 TEMP/TMP 和模块分析缓存。
- 错误和 Ctrl+C 会停止后续采样、关闭 PDH，并停止本入口创建且尚未退出的子进程，保存已得到的 PDH 结果和错误。若 WMI 子进程在原脚本写文件前结束，该部分数据可能尚未落盘；不会伪造 WMI 成功。PDH 关闭失败也使本次结果不完整。

准备阶段的 20/20 项替身结果及版本摘要保留于 [原测试日志](pdh-wmi-offline-tests-2026-11-21.txt) 与 [准备快照](pdh-wmi-preparation-verification-2026-11-21.json)。编码修复增加 3 项回归，主线程 23/23 通过；[主线程新日志](pdh-wmi-encoding-main-tests-2026-11-21.txt)为本轮直接输出，[修复前后记录](pdh-wmi-encoding-offline-tests-2026-11-21.txt)为实现代理转录。独立静态审查未发现阻断问题。修正版只做离线测试，未实机复跑；产品代码和历史 327/327 产品测试保持。摘要见 [执行与修复记录](pdh-wmi-execution-verification-2026-11-21.json)。采集成功仍不等于底层温度刚刷新，输出中的 `sensor_freshness_verified` 与 `cpu_short_load_ready` 始终为 false。

本次用过的单行入口如下，采集已完成，无需再次运行。下方文件现为编码修正版，尚未实机复跑：

```powershell
& 'C:\Users\Je\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe' -I -B 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\main-measurement-2026-11-20\pdh_wmi_thermal_probe.py' --read-only
```

退出码 0 只表示本次两路采集及退出流程完成，1 表示结果不完整，2 表示参数、环境或结果文件冲突；终端给出汇总 JSON 路径。该工具不修改固件、注册表、功耗、频率或档位，不启动服务或安装驱动。Windows 查询是否触发 `_TMP` 及其条件性内部标志变化仍由系统/固件决定；这不是可绕过底层缓存的直接 CPU 传感器通道。

PDH 官方依据：[添加英文计数器](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhaddenglishcounterw) · [带时间收集](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhcollectquerydatawithtime) · [原始结构](https://learn.microsoft.com/en-us/windows/win32/api/pdh/ns-pdh-pdh_raw_counter) · [格式值与标志](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhgetformattedcountervalue)。

## Windows 热区更新机制核对（2026-11-21）

`windows-thermal-refresh-review-2026-11-21.json` 保存官方资料、已有脚本哈希、历史 DSDT/BIOS SSDT 行号及文件哈希。应用查询、PDH 收集、Windows 热策略和 EC/固件温度更新属于不同环节；500 ms 查询间隔不能代表传感器每 500 ms 更新。两个热区的普通路径可共用 EC `XHPP`，TZ00 的另一分支读取 PNVS 中的 `\_SB.PDTS`，其后台更新时间仍未找到。当前不能据此确定样本最大年龄。

微软 WMI 性能脚本示例使用 refresher，现有入口逐次 Get-CimInstance；这一差异没有被证明是当前重复读数的原因。后续直接 PDH 对照也出现约 7 秒同值段，尚无证据归因于 WMI；直接 PDH 不能单独证明 EC 温度有多新。上面的工具段落为最新状态。机制核对阶段只读文件和官方资料，原始日志保留。 [完整结论](../../docs/main-measurement-workflow-2026-11-20.md#windows-热区更新机制核对)

## CPU 温度对照采集（2026-11-21）

以下为已完成采集的步骤记录，不表示需要立即重跑。保持当前档位，静置约 30 秒。HWiNFO 便携版记录 Intel DTS 的 `CPU Package` 温度作为参考，Windows 脚本同时记录 `\_SB.ECTZ` 和 `\_TZ.TZ00`。原 CSV 实际同时包含 DTS 与 Enhanced，后续已补充 Enhanced 对照。正式测算按程序自行采集设计，CPU 功耗使用 Windows EMI。

1. 下载稳定版 **Portable**，解压运行 `HWiNFO64.exe`，选择 **Sensors-only**。遇到 EC 提示时选择 **Disable this sensor**。便携版运行时会加载驱动，保持 **Persistent Driver** 关闭。 [HWiNFO 官网下载](https://www.hwinfo.com/download/) · [EC 传感器说明](https://www.hwinfo.com/forum/threads/ec-sensor-warning.8770/) · [便携版驱动说明](https://www.hwinfo.com/forum/threads/is-the-portable-version-really-portable.372/)
2. 在传感器设置的 **General** 页将 **Polling Period** 设为 `500 ms`。在 **Customize** 页通过 **Logged** 只选 Intel `DTS` 分组下的 **CPU Package** 温度，CSV 保留日期和时间。 [日志字段设置](https://www.hwinfo.com/forum/threads/why-is-one-of-my-cores-hidden.8804/) · [DTS 字段说明](https://www.hwinfo.com/forum/threads/hwinfo-cpu-temperature.5962/)
3. 点 **Start Logging**，把 CSV 保存到本目录。开始记录后在 PowerShell 粘贴这一行。 [日志保存说明](https://www.hwinfo.com/forum/threads/no-log-found.5225/)

   ```powershell
   & 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -File 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\main-measurement-2026-11-20\Read-WindowsThermalComparison.ps1' -ReadOnly
   ```

4. 等脚本结束，再停止 CSV 记录并正常退出 HWiNFO。提供 CSV 与终端打印的 `windows-thermal-comparison-*.json` 路径。若终端报错，一并提供报错内容。

脚本以 500 ms 为目标间隔，最多查询 60 次。JSON 保存两个目标热区中可用的原始读数、每次查询前后的 UTC 和单调时钟、提供程序时间字段。查询失败或两个热区均缺失时，脚本保存已取得的数据和错误。实际采样间隔按两份日志核对。查询时间与 CSV 时间用于对齐读数，传感器更新时间仍需通过读数变化评估。 [温控检查说明](../../docs/main-measurement-workflow-2026-11-20.md#cpu-计分温控检查) · [HWiNFO 采样间隔说明](https://www.hwinfo.com/forum/threads/inconsistent-polling-period-logging.7948/)

`read-windows-thermal-comparison.tests.ps1` 的 4 项替身用例已通过，覆盖显式入口、采样上限与字段、错误时的部分输出及热区缺失。用户现已完成配对采集，原始文件为 `1.CSV` 和 `windows-thermal-comparison-639308530224318173.json`；首轮未开启 HWiNFO 记录的 JSON 仍保留，不参与配对。CSV 末行标识传感器分组，第 97 列是 DTS CPU 封装，第 123 列是 Enhanced 同名项。

本次 CSV 86 帧、间隔 485–516 ms；Windows 59 帧、错误 0，两个热区逐帧一致。DTS 温度组连续 32 帧、15.502 秒完全相同，而同段 Enhanced 封装仍变化。已保存 `thermal-comparison-2026-11-21-analysis.json`，包含源哈希、列映射、时间换算和 59 组近邻配对。读数差不能直接解释为延迟，温控所需的传感器新鲜性仍未验收。 [对照结果与限制](../../docs/main-measurement-workflow-2026-11-20.md#cpu-温度对照日志2026-11-21)

`hwinfo-dts-settings-review-2026-11-21.json` 记录后续只读设置核对：找到的本地 INI 为 500 ms，HKCU 限定范围未找到明确采样覆盖项，官方论坛正文返回 403。用户已提供常规和安全页截图，未看到明确解释 DTS 重复的选项；用户观察 DTS 约 5 秒变化一次，但数值变化间隔不能当作采样周期。

按 Enhanced CPU 封装项悬停指引提供的提示说明为 CPU 计算的封装内 DTS 最高温度的 256 ms 平均值，HWiNFO 推荐用于观察 CPU 温度。新增 `thermal-comparison-enhanced-2026-11-21-analysis.json`，对原 CSV 第 123 列独立配对，原 DTS 分析保留。59 组近邻的 Windows 减 Enhanced 为 −4.95 至 +7.05°C，平均绝对差 1.827966°C。Windows 查询首尾范围内的 59 帧 Enhanced 为 65–77°C；近邻集合另含查询结束后的第 77 行（64°C），所以范围为 64–77°C。256 ms 是平均区间，不是整条链路的延迟上限；温控新鲜性仍待确认。本次未改配置、产品代码或再次采集。 [补充对照与限制](../../docs/main-measurement-workflow-2026-11-20.md#enhanced-封装说明与补充对照)

## CPU 基准负载与功耗对齐（2026-11-21）

`cpu-calibration/` 提供固定多线程 CPU 计算、EMI 功耗窗口和温控检查。按窗口内摘要校验通过的 SHA-256 次数除以实际经过的秒数计分。带功耗的入口需要温度样本的时间、有效期和停测线。超温、读取失败、读数无效或过期时退出并关闭 EMI。327/327 项离线回归通过，实机入口等待温度来源和读数更新延迟的对照结果。 [温控检查说明](../../docs/main-measurement-workflow-2026-11-20.md#cpu-计分温控检查) [本机只读采样](../../docs/main-measurement-workflow-2026-11-20.md#cpu-温度和频率本机只读结果)

`gcu-cpu-temperature-init-il.txt` 保存 GCU 初始化热区计数器和选择实例的两个方法。报告对照了以前保存的 DSDT 和 BIOS SSDT 模板。 [GCU 温度来源](../../docs/main-measurement-workflow-2026-11-20.md#gcu-温度数据来源)

## GPU 短负载功耗标定（2026-11-21）

`gpu-calibration/` 提供独立的 Windows x64 命令行入口。它在已验证的 RTX 3050 Laptop 上记录约 2 秒负载前基线、4 秒分批计算和 2 秒停载观察。v3 已通过本机复测，负载后段功耗约 50 W，末批输出逐值校验通过。下面是旧采集功能的调用方式，新的硬件运行仍需具体授权；从当前主工程根目录执行。 [v3 实测结果](../../docs/main-measurement-workflow-2026-11-20.md#v3-本机复测)

```powershell
& '.tools/dotnet/dotnet.exe' '.build/gm/bin/GpuCalibration/Release/net10.0/GpuCalibration.dll' --run-calibration
```

程序定期采集 GPU 功耗、图形频率和温度，每批提交前都检查交流供电。达到驱动降频温度减 10 °C 的停测线或无法确认交流供电时停止提交，还可以按 `Ctrl+C` 停止。结束后终端打印 `gpu-calibration-result-*.json` 的绝对路径，文件保存在 `gpu-calibration/`。退出码 `0` 表示采集、末批计算读回和 NVML 关闭均成功。退出码 `1` 时请提供终端输出，采集阶段的错误和已完成读数会一并写入结果。

构建入口为 `.tools/build-environment/CompileOnly.ps1 -Project GpuCalibration`。`d3d11-uint-mix-v3` 已离线构建，全量 309/309 通过。 [标定说明](../../docs/main-measurement-workflow-2026-11-20.md#v3-读回与采样修正)

## GPU 计分与功耗联合采样（2026-11-21）

`--run-measurement-window` 使用当前档位，先让 GPU 预热 2 秒，再读取 CPU 封装能量首帧并开始计批。计满至少 1 秒后读 GPU 功耗与 CPU 能量尾帧。供电和温度保护、取消、冷却观察及末批读回沿用短负载标定的流程。通过校验后把原始读数和每秒完成批数写入独立的 `gpu-window-result-*.json`。离线回归 311/311 通过。首次打开 CPU 能耗接口被拒绝，授权后在沙箱外用管理员令牌复测成功，计分窗口约 1.001 秒，CPU 封装平均 21.85 W、GPU 50.29 W、成绩 7,155.10 批/秒。 [本机试跑](../../docs/main-measurement-workflow-2026-11-20.md#联合窗口本机试跑) · [窗口计算](../../docs/main-measurement-workflow-2026-11-20.md#gpu-计分与功耗联合采样)

```powershell
& '.tools/dotnet/dotnet.exe' '.build/gm/bin/GpuCalibration/Release/net10.0/GpuCalibration.dll' --run-measurement-window
```

## CPU 和 GPU 时间对照采集（2026-11-21）

`telemetry_timing_probe.py` 复用现有的 EMI 元数据解析和 NVML 绑定。它读取 9 帧 CPU 累计能量和设备时间，在相邻 CPU 读数之间读取 8 帧 GPU 功耗、图形频率和温度。`nvml_power_field.py` 补充读取带时间戳的平均功耗字段，并保留函数状态和字段状态。采集约 2 秒，具体耗时随驱动响应变化。

首次本机运行在读取前因 `QueryInterruptTimePrecise` 绑定失败而停止。静态核对本机系统文件后，已将计时函数绑定到导出它们的 `KernelBase.dll`。模拟本机导出表的用例在修正前复现错误，修正后通过。 [首次采集日志](telemetry-timing-result-1795199734644743600.json)

修正版已完成一次手动复测，9 帧 CPU 和 8 帧 GPU 全部读齐。CPU 封装在 2.009 秒内平均 17.93 W。8 帧 NVML 常规功耗和字段 185 读数逐帧一致，字段时间戳均落在各自读取的 UTC 边界内。 [复测原始日志](telemetry-timing-result-1795200040803159700.json) · [时间对照结果](../../docs/main-measurement-workflow-2026-11-20.md#手动复测结果)

需要另行采集时，保持当前档位，在 PowerShell 运行这一行。

```powershell
& 'C:\Users\Je\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe' -I -B 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\main-measurement-2026-11-20\telemetry_timing_probe.py' --read-only
```

将终端打印的 `telemetry-timing-result-*.json` 文件发回即可。每次手动采集使用独立文件名。`telemetry_timing_probe_tests.py` 的 7 项和 `nvml_power_field_tests.py` 的 8 项离线测试通过，涵盖采集顺序、时钟单位、NVML 字段结构、错误状态和结果文件保护。时间字段和待验收条件见 [主测算流程](../../docs/main-measurement-workflow-2026-11-20.md#cpu-和-gpu-时间对照诊断2026-11-21)。

如需单独验证累计能耗，可在原命令的 `--read-only` 后追加 `--compare-gpu-energy`。这个模式在各 GPU 帧补充毫焦耳读数、原始状态和查询时间，另存为 `telemetry-energy-result-*.json`。可选查询首次失败后停止该项，常规采集继续。本机能否返回有效累计能耗仍待验证。 [NVIDIA 累计能耗接口](https://docs.nvidia.com/deploy/archive/R550/nvml-api/group__nvmlDeviceQueries.html)

## GPU 功耗单次读取（2026-11-20）

2026-11-20：经用户授权，主线程已完成一次 NVML 只读采集，功耗、图形频率、温度各读一次，退出码 0。本次授权已消费，不得覆写已有结果或重跑探针。

- nvml_power_probe.py：仅显式 --execute-read-only 才加载固定 SHA256 的系统 nvml.dll，只接受一张卡且 PCI 标识符合已知本机，保留每个原始状态码。无设置函数、循环采样、重试或回退；脚本未改。
- nvml_power_probe_tests.py：仅内存函数替身和工程内临时输出，不加载 GPU 库；原 9 项离线测试为历史记录，本次文档更新未重跑。
- nvml-power-result.json：本次授权执行已独占生成，已有结果必须保留；入口在结果已存在时拒绝再次加载。
- sources-and-verification.json：官方来源、固定输入及本次采集记录。

采集结果：1 张 GPU，PCI domain=0、bus=1、device=0，pciDeviceId=631378142（0x25A210DE），pciSubSystemId=289414405（0x11401D05）。功耗 15831 mW（15.831 W）、图形频率 1740 MHz、温度 49℃；init/count/handle/pci/power/clock/temperature/shutdown 八项状态码均为 0，hardware_control_verified=false。

原始结果 SHA256：6C1DDB453EB360B2B9E251968F3F9E33470F8EBA040D13969C8FA1ED37E05AD1。
探针脚本 SHA256：342D27778E2174D4C0772D0FDD80B895D1639312DB7B3570253C2BF1EFC6C50C。

只读范围：NVML 初始化/枚举、单卡 PCI 信息、nvmlDeviceGetPowerUsage、nvmlDeviceGetClockInfo(GRAPHICS)、nvmlDeviceGetTemperature(GPU)，最后 Shutdown。不查进程列表/显存正文/序列号，不连接 GCU，不改频率/功耗/偏移，不执行压力负载。

功耗为 GPU 及附属电路读数，RTX 3050 所属 Ampere 在 NVML 该接口为约 1 秒平均值，不能当作 CPU 功耗或瞬时同步整机功耗。本次仅证明接口数据源可读，不代表完整测量窗口、调参、恢复或真实测算已可用，也未完成扫描标定。

来源：
- https://docs.nvidia.com/deploy/archive/R550/nvml-api/group__nvmlDeviceQueries.html （三个只读函数与单位）
- https://docs.nvidia.com/deploy/nvml-api/latest/api/structnvmlPciInfo__t.html （68 字节 PCI 结构）
- https://docs.nvidia.com/deploy/nvml-api/620/nvml-api-reference.html （DCH 库在 System32）

固定输入 C:\Windows\System32\nvml.dll，文件版本 8.17.15.9186，1344744 字节，SHA256 E1895CF4DC17C1516A092F4D612DC2401B78F5FD88F68E879A3C07056A0E4B16；主线程已在本次授权采集中加载并调用。

## 后续C#读取组件

正式组件见../../src/PerformanceTuner.App/NvmlGpuTelemetryReader.cs，报告见../../docs/gpu-telemetry-reader-2026-11-20.md。本阶段仅以替身验证，未再次调用NVML；这里的一次性原始结果继续保留。当前 C# 联合采样组件已通过离线回归，独立 GPU 短负载和计分已通过本机试跑，产品扫描的硬件接线仍待完成。

## Intel指标静态证据

- intel-monitoring-followup.ps1/json：只读固定SDK的ClientMonitor/XtuMonitorData和监测入口，39方法记录、36方法体；已独立核对750字节IL。
- intel-monitoring-mapping.ps1/json：复用固定哈希解析器，定点读取21方法体及唯一被点名的MonitorMetadata.xml资源；已独立核对1028字节IL及3记录。资源声明PackageEnergy为1000/Package TDP/W、CpuCoreFrequency0为41/GHz、CpuDieTemperature为2701131778/°C。GHz转MHz乘1000，格式字符串不是倍率。
- 两个脚本的-InspectOnly仅重新解析文件并输出结果，默认生成已有证据时拒绝覆盖；不能用其结论代替实际CPU采样。Initialize/Start会走XTU远端契约，服务端影响、实际返回和更新时间尚未核实，本阶段未执行。详见../../docs/main-measurement-intel-followup-2026-11-20.md及../../docs/main-measurement-intel-mapping-2026-11-20.md。

## CPU服务定位（一次查询已完成）

新增recover-gcu-cpu-route.mjs、Read-GcuCpuRoute.ps1与gcu-cpu-route-regions.json/il.txt/literals.json：只读固定GCU文件，静态核对6方法624字节IL及服务部署字符串。官方相对路径XTU\Drivers\XtuService.exe在已查组件目录下不存在，未据此判定全机未安装。

Read-XtuServiceLocation.ps1在用户本次明确许可后已执行一次，退出0；xtu-service-location-result.json显示read_completed、keyExists=false、imagePath=null。只查指定XTU3SERVICE安装路径，没有启动服务/调用硬件或修改注册表。原结果SHA256 EB8E3CA079D6830C31C01645399795AB0BB0884620401FBDB912468B134E45EF，本次许可已消费，不覆盖、不重跑。脚本的CreateNew继续防止重复查询。详见../../docs/main-measurement-cpu-service-2026-11-20.md。

intel-monitoring-lifecycle.ps1/json补齐35方法记录、27方法体的客户端启停/失败/日志证据及get_MonitorId；主线程-InspectOnly重解析一致，并独立比对1570字节IL。Start/Stop影响仍需服务端实现证据，未执行SDK。详见../../docs/main-measurement-intel-lifecycle-2026-11-20.md。

cpu-telemetry-alternatives.json记录本轮19项ACPIDriverDll命名导出静态检查和公开RAPL/PawnIO候选来源。候选需要系统驱动，尚未选定、下载、安装或运行；不能将公开包装的零数组当成功读数。没有修改产品或开放CPU测算。


## GCU 功耗补查（2026-11-21）

- `Read-GcuCpuTelemetry.ps1` 和 `gcu-cpu-telemetry-*` 保存 CPU 监测与电池路径的 13 方法静态证据。已核对的 CPU 消息提供使用率、温度，部分实现另有主机时钟频率。
- `gcu-cpu-power-followup-*`、`gcu-cpu-table-route-*` 和 `gcu-cpu-table-layout.json` 保存其余 8 方法与 SmartAPC 表结构证据。已知消费路径用于档位参数，未找到可接入的 CPU 封装功耗读数。
- 用户手动枚举到一个已启用的 i5-11400H EMI 接口。`ACPI\ACPI000D` 筛选结果为零。

## Windows EMI 只读诊断（2026-11-21）

- `emi_power_probe.py` 只打开用户报出的接口，读取版本和通道信息，最多读取 9 帧能量数据，相邻读取间等待 250 ms。终端 JSON 包含调用状态、返回长度、各通道原始数据和区间平均功耗。
- `emi_power_probe_tests.py` 的 3 项离线替身用例通过，覆盖 V1、V2、区间换算、短读和错误码。
- 已保存用户手动采样的原始 JSON。EMI V2 返回 492 字节元数据、4 个通道和 9 帧，12 次 IOCTL 以及打开、关闭的 Win32 状态均为 0。文件 SHA256 为 `EA70DE7CE20B1B339CA84586EAE5E119D826FB95FD6DC6F59519D32A512F31B0`。[emi-power-result.json](emi-power-result.json)
- `RAPL_Package0_PKG` 的 8 个设备时间间隔为 250.1783–250.4885 ms，合计 2003.0015 ms。各区间平均功耗为 16.5626–22.5974 W，首末能量差除以首末时间差得 19.5315 W。这是本机在该短窗口内可读出 CPU 封装功耗的证据。通道取舍、运行命令和依据见 [CPU 采样服务定位](../../docs/main-measurement-cpu-service-2026-11-20.md#本机-emi-只读诊断)。
