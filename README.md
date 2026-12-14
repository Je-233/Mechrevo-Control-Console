## 2026-12-15 工作量校准与功耗控制联动模拟

[联动验收](outputs/cpu-core/calibration-flow-20261215/result-report.md)检查了两档各 30 个模拟场景。使用[离线工具](.tools/cpu-core-stages/README.md)的 `--simulate-calibration-flow 60 target-cancelled` 可查看目标工作中断后如何判断是否恢复 80 W。即使观察到原值，已取消或失败的校准也不会生成可采用的单位数。现场测量尚未接入。

本工程为 WinUI 3 / C# 性能测算模块。产品与测试分别在 `src/` 和 `tests/`，三阶段工具在 `.tools/cpu-core-stages/`，隔离构建在 `.build/cst/`，验收与原始输出在 `outputs/cpu-core/calibration-flow-20261215/`。下文为历史记录。

## 2026-12-14 固定工作量校准规则已完成纯离线模拟

[模拟验收](outputs/cpu-core/workload-calibration-20261214/result-report.md)覆盖 12,000 单位试跑换算、候选范围与取整、12 秒验收上限、15 秒硬停止、三次重复的 10% 极差门槛和跨重复段温控状态。此结果为合成数据，不是硬件校准。现场工作量和功耗切换仍未执行，正式推荐关闭。

新增 `--simulate-calibration [60|75]` 只输出确定性的模拟报告；`.tools/cpu-core-stages/` 保存工具，`.build/cst/` 为隔离构建，`outputs/cpu-core/workload-calibration-20261214/` 保存模拟验收。工程产品在 `src/`，测试在 `tests/`，设计在 `docs/`。

以下保留此前记录。

## 2026-12-14 逐核心三阶段模拟存档与回放

[工具说明](.tools/cpu-core-stages/README.md)提供 60 W 和 75 W 两档模拟存档的生成和回放用法。[新版验收](outputs/cpu-core/contract-implementation-20261214/result-report.md)已核对两档的完整结果、取消和失败记录。新存档使用格式 2，旧存档原样保存。查看回放时请同时检查 `flow.status` 和 `comparison`。只有完整通过的模拟才有比较结果。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`.tools/` 保存诊断工具，`docs/` 保存设计，`.build/cst/` 保存独立构建，`outputs/cpu-core/contract-implementation-20261214/v2/` 保存合成样例与回放。现场入口和工作量校准均未接入，模拟结果不能用于选档。

以下保留此前记录。

## 2026-12-14 三阶段执行与工作量校准设计完成

[新设计](docs/superpowers/specs/cpu-core-three-stage-execution-and-calibration-2026-12-14.md)说明未来怎样把三阶段工作接入现有单会话 PL1 控制、持续温控、一次恢复门禁，以及怎样按一个目标档校准固定负载。目前没有现场入口，也没有运行负载、功耗写入或硬件读取。

后续先实现和模拟状态流程，再准备独立校准范围；旧包和现场许可不沿用。本工程为 WinUI 3 / C# 性能测算模块，`src/` 为产品，`tests/` 为测试，`.tools/` 为工具，`docs/` 为设计，`.build/` 为隔离构建，`outputs/` 为核验资料。

以下保留此前记录。

## 2026-12-14 三阶段逐核心原型离线复核完成

[实现验收](outputs/cpu-core/stages-implementation-20261214/result-report.md)记录了隔离构建、模拟和复核修正。现在会对账三阶段处理器映射和原始温度，报告逐逻辑处理器与物理核心变化；状态测试覆盖读回未知和冲突。现场入口仍未实现，固定工作量未校准。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存回归，`.tools/` 保存测量和诊断工具，`docs/` 保存设计与交接，`.build/` 保存隔离构建，`outputs/` 保存可复核资料。

以下保留此前记录。

## 2026-12-14 逐处理器绑定和三阶段模拟通过离线验收

[本轮结果](outputs/cpu-core/stages-implementation-20261214/result-report.md)显示，12 个测试工作线程现在使用完整的处理器组和逻辑编号映射，并在各自线程退出时恢复亲和性。恢复异常会保留在失败报告中。新增的状态模型通过纯模拟验证 80 W → 单个目标档 → 80 W 顺序及取消、冲突和恢复不确定分支。

隔离构建、自测、分析回归和历史回放通过。模拟入口不连接硬件。现场执行流程尚未接入，CPU 工作量尚未校准，本轮没有设备、功耗或负载操作。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存产品测试，`.tools/` 保存诊断和现场流程，`docs/` 保存设计与交接，`.build/` 保存隔离构建，`outputs/` 保存验收资料。

以下保留此前记录。

## 2026-12-14 三阶段逐核心现场安全设计已完成，执行入口尚未实现

[设计稿](docs/superpowers/specs/cpu-core-three-stage-field-safety-2026-12-14.md)规定一次 80 W → 单个 60/75 W 档 → 80 W 对照的控制和恢复边界，包括 100 ms 温控保护、取消、清理确认和冲突时不覆盖外部状态。它是设计文件，不是现场许可或可运行命令。

在接入现场前还需校准工作量，并让 12 个工作线程固定绑定到当次处理器映射。现有三阶段比较器不执行功耗切换。本轮没有设备或负载操作。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`.tools/` 保存测量与诊断工具，`docs/` 保存方案与交接，`.build/` 保存隔离构建，`outputs/` 保存可复核资料。

以下保留此前记录。

## 2026-12-14 逐核心三阶段比较原型离线通过

[本轮验收](outputs/cpu-core/stages-offline-20261214/result-report.md)验证了 80 W 基线、60/75 W 应用后、恢复 80 W 的同工作量对照。结果保留每个逻辑处理器的周期增量、Windows 忙碌和性能限制读数，缺少的活动和调度数据保持未知。28 项分析测试、4 项历史活动回放、3 组 C# 自测和隔离 Release 构建通过。历史 217 个完整窗口的重放结果与旧报告完全一致。

三阶段样例为合成数据，不能说明本机实际限速原因。新原型位于 `.tools/cpu-core-stages/`，构建在 `.build/cst/`，验收记录在 `outputs/cpu-core/stages-offline-20261214/`。现场执行入口、功耗切换及调度跟踪仍未接入。本轮没有运行硬件、负载、官方服务或系统跟踪，也没有部署程序。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存产品测试，`.tools/` 保存诊断与现场流程，`docs/` 保存设计和交接，`.build/` 保存隔离构建，`outputs/` 保存可复核记录。

以下保留此前记录。

## 2026-12-14 逐核心五秒只读检查已结束，计划 9be09b56 已使用

[实机检查验收](outputs/cpu-core/acceptance-9be09b56/result-report.md)确认 Windows 当前报告 6 个物理核心、12 个逻辑处理器。0、1 号同属核心 0，2、3 号同属核心 1。旧测量缺少同期映射，无法回填或认定降速原因。六帧产生五个区间，其中四个有全部编号的忙碌时间。第 4 个区间 8 号的忙碌时间读数无效，错误码 `0x800007D6`，下一次读数正常。性能限制百分比和标志各 60 项，分别均为 100% 和 0。短检查无法判定带载限制。

[单次检查](outputs/cpu-core/acceptance-9be09b56/analysis.json)已按普通权限执行一次，关闭正常，两级退出码均为 0。无新负载、提权、功耗调整或系统跟踪。该计划不再使用。下一步可离线接入带当轮映射的三阶段对照。带载实测未获许可，正式推荐关闭。

工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存产品测试，`.tools/cpu-core-diagnostic/` 保存独立诊断工具，`outputs/cpu-core/checks/` 保存原始检查，`outputs/cpu-core/acceptance-9be09b56/` 保存复算、验收和旧文档快照。

以下保留此前记录。

## 2026-12-14 逐核心诊断工具已通过离线验收，五秒检查尚未启动

[独立工具](.tools/cpu-core-diagnostic/README.md)可以比较同一轮、相同工作量在设置前、应用后和恢复后的逐处理器周期比、忙碌时间及可用的任务占用记录。三个阶段只用模拟数据验证。[离线验收](outputs/cpu-core/offline-20261213/result-report.md)通过 28 项测试和三组 C# 自测，独立发布构建零警告、零错误。未部署、未改温控或启动实际测量。

[历史复算](outputs/cpu-core/history-20261213.json)核对 14 次运行的 217 个完整渲染窗口。46 个窗口的处理器间差异明显，分布在三次运行中。上轮 75 W 的 2、3 号与另外两轮 60 W 的 0、1 号偏低。18.27 W 那轮则全部编号偏低。尚无当时的物理核心映射或同轮三阶段可比数据。[能量更新时间](outputs/cpu-core/offline-20261213/energy-review.md)仍缺依据，实际原因、精确计分功耗和有效频率未知。原配对不通过，正式推荐关闭。

[只读计划 9be09b56](outputs/cpu-core/checks/9be09b5681d94716b445696b509904e8/plan.json)已完成[文件核对](outputs/cpu-core/offline-20261213/plan-review.json)，未授权、未执行。若另行确认，仅以普通权限读 Windows 核心映射和六帧逐编号性能计数器。短检查不读取驱动寄存器、不启动负载、不调整功耗。带载三阶段流程尚未接入。

工程是 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存产品测试，`.tools/cpu-core-diagnostic/` 保存独立工具及模拟测试，`.build/ccd/` 保存隔离构建，`outputs/cpu-core/` 保存回放、模拟、短检查计划和验收资料。`outputs/cpu-core/offline-20261213/before/` 保存上一版根文档和改动前快照。

以下保留此前记录。

## 2026-12-13 游戏模式 CPU 计时修复与历史功耗调查完成，修复版尚未部署

[离线验收](outputs/cpu-limit/review-20261213/result-report.md)已验证三段进度条中的结束标记和计分时钟精确换算。四轮原始日志共 84 个场景全部可读，其余 83 个场景的计时与成绩保持一致。85 项定向测试通过，四个发布目标均无警告与错误。两档 18 个计分场景都通过时钟匹配。设备能量的更新时间仍未证实，精确计分功耗保持未知。两次首温差 8°C，原配对未通过，历史终态不变。

[逐处理器复算](outputs/cpu-limit/review-20261213/processor-ratios.svg)覆盖 217 次完整渲染。75 W 的 2、3 号持续偏低，另两次 60 W 的 0、1 号也出现过类似差异。18.27 W 那次则全部 12 个编号偏低。缺少写入前同负载的逐处理器记录，无法确认触发源。参见[历史调查](outputs/cpu-limit/review-20261213/power/result-report.md)、[设备时钟核查](outputs/cpu-limit/review-20261213/energy/result-report.md)和[后续对照方案](docs/gcu-cpu-timing-and-power-review-2026-12-13.md)。本轮仅离线工作，没有新现场授权或新测量包，生产目录 `.build/pf/` 未变。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存回归用例，`.tools/main-measurement-2026-11-20/cpu-calibration/` 保存采集和解析代码，`docs/` 保存交接，`.build/ft/` 为本轮隔离构建，`outputs/cpu-limit/review-20261213/` 保存回放、比较、证据及原文快照。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 完成，两档起温差超出配对范围

[现场验收](outputs/cpu-limit/watch-75w-20261213/acceptance-75w/result-report.md)对应 75 W 候选 `19232282-7273-404e-9d27-80d010ac0e17`、采集 `f7630a99-697e-4e4f-aa47-2c4d2350b772` 和计划 `95d62b5f-e90d-411b-bc0b-948722ba27a5`。四套预热、三套计分全部完成。三套平均总分 97.0559 样本/分钟，21 次完整渲染平均功耗 53.42 W。起温 39°C，最高 81°C，20,845 个检查间隔最长 65.4575 毫秒，未超过 100 毫秒。观察器正常停止。用户报告退出后背光正常。前台和测量均以 0 退出，清理和事后历史通过，观察到 80 → 75 → 75 → 80 W 和档案字节恢复，硬件恢复未独立确认。两项单次许可已使用，原命令失效。

[配对报告](outputs/cpu-limit/watch-75w-20261213/acceptance-75w/pair.stdout.json)确认首档 `5dc29d6f` 起温 47°C，相差 8°C，超过 3°C。成绩完整，无法据此推荐档位。第 4 套预热 classroom 的结束标记被进度条拆分干扰，原件中可找到，9 个计分场景均完整。[计分能量核对](outputs/cpu-limit/watch-75w-20261213/acceptance-75w/score-energy-review.json)发现两档各 5 个计分场景因秒值换算末位不同被判为不匹配，其余各 4 个缺少设备时间映射证明。精确计分功耗未知，正式推荐关闭。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/gcu-pl1-control/` 和 `.tools/blender/results/` 保存现场原件，`.tools/cpu-limit-diagnostic/` 保存观察器，`outputs/cpu-limit/watch-75w-20261213/acceptance-75w/` 保存验收与比较资料。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 获单次许可，待用户前台启动

用户已确认[本轮范围和工况](docs/gcu-cpu-limit-watch-75w-2026-12-13.md)。[许可](outputs/cpu-limit/watch-75w-20261213/handoff-75w/authorization-75w.json)仅对应观察计划 `95d62b5f` 与候选 `19232282` 各一次。[6,528 项输入、13 个依赖](outputs/cpu-limit/watch-75w-20261213/handoff-75w/inputs.json)和[最新历史](outputs/cpu-limit/watch-75w-20261213/handoff-75w/history.stdout.json)已通过。交接时两者均未启动。工况来自用户确认，75 W 起温与灯效尚未观察。

用户在普通权限窗口一启动观察器。仅当提示已就绪且档位及编号相符，才在窗口二立即启动 75 W，用户处理一次管理员确认。等待两边收尾，失败或状态未知不重试。退出后核对原件、清理恢复、温控和历史，再与首档 `5dc29d6f` 配对。两档前台时间间隔至少 600 秒，第二档首温需在 44–50°C。未授权新 60 W、显卡或系统跟踪。正式推荐关闭。

本工程是 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/cpu-limit-diagnostic/` 保存观察器，`.tools/gcu-pl1-control/` 保存测量入口与原件，`outputs/cpu-limit/watch-75w-20261213/handoff-75w/` 保存本轮交接核验。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 观察计划已离线核验，现场待单独确认

[两档交接](docs/gcu-cpu-limit-watch-75w-2026-12-13.md)以首温 47°C、渲染平均功耗 59.57 W 的 `5dc29d6f` 为已完成的 60 W 首档。75 W 候选 `19232282` 与本档基准 `35c0591f` 通过核对。两档 6,528 项有序输入和运行环境相同。计划 `95d62b5f` 绑定 75 W 和 13 个观察器依赖。[离线验收](outputs/cpu-limit/watch-75w-20261213/result-report.md)通过 36 项测试、84 个历史渲染窗口回放和全局历史复核。候选和观察计划均未使用，未启动现场。

首档前台退出至第二档启动请求至少 600 秒，连续空闲、同满风扇、同支架与交流供电、相近后台须由用户确认。第二档首温需在 44–50°C 才能配对。保留 50 毫秒目标和 100 毫秒温控保护。75 W 无同档参考，观察器不计算跨档低功耗次数。实测表现、两档配对及此前低功耗原因均待确认。正式推荐关闭。

工程是 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/gcu-pl1-control/` 保存测量入口和原件，`.tools/cpu-limit-diagnostic/` 保存观察器，`.tools/cpu-wait-diagnostic/` 保存共用收尾核对，`outputs/cpu-limit/watch-75w-20261213/` 保存本轮验收。

以下保留此前记录。

## 2026-12-13 游戏模式 60 W 诊断完成，低功耗未重现

[本轮验收](outputs/cpu-limit/watch-60w-20261213/acceptance-60w/result-report.md)已复核 21 对起止标记和 9 个计分场景。四套预热、三套计分全部完成。21 次渲染的平均功耗为 59.57 W，三套计分平均总分为 97.5195 样本/分钟。上次平均 18.27 W 的低功耗未重现。首温 47°C，最高 92°C。20,707 个完整温控间隔最长 91.4664 毫秒，均在 100 毫秒上限内。七套温控线程均已恢复优先级。用户确认，本轮 60 W 测量结束后、重新打开官方控制台前，键盘背光正常变色。两轮官方配置记录相同，背光与低功耗的关系仍未知。候选 `5dc29d6f` 和计划 `537052d9` 的单次许可已用，原启动命令已失效。75 W 尚未获许可，正式推荐关闭。

本工程是 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/gcu-pl1-control/` 保存控制和测量原件，`.tools/cpu-limit-diagnostic/` 保存观察器，`outputs/cpu-limit/sessions/` 保存采样，`outputs/cpu-limit/watch-60w-20261213/acceptance-60w/` 保存验收资料。

以下保留此前记录。

## 2026-12-13 新 60 W 全程诊断获单次许可，待用户前台启动

[本次交接](docs/gcu-cpu-limit-watch-2026-12-13.md)只适用记录计划 `537052d9` 和候选 `5dc29d6f`。6,528 项输入、记录器依赖和历史复核通过。[许可记录](outputs/cpu-limit/watch-60w-20261213/handoff-60w/authorization-60w.json)只供本轮一次。先启动记录器，看到就绪提示后再启动测量。两边结束后验收。交接时尚未启动，75 W 仍暂缓。下文为此前状态。

## 2026-12-13 游戏模式 60 W 全程观察已准备，尚未启动

[新诊断包](docs/gcu-cpu-limit-watch-2026-12-13.md)绑定候选 `5dc29d6f` 和记录计划 `537052d9`，等待单独确认。它把官方配置变化与设置前、七套渲染和恢复后的处理器表现放在一起核对。[离线验收](outputs/cpu-limit/watch-60w-20261213/result-report.md)确认上次 21 个场景的功耗和渲染速度均低于同场景历史参考，具体原因未知。未启动新负载、75 W 或显卡测量。以下是此前进展。

## 2026-12-13 处理器接口检查通过，低功耗原因仍待带载核对

[五秒只读检查](outputs/cpu-limit/sessions/a06e3bde3b0a49268782604bf1b4fff8/acceptance/result-report.md)已用普通权限完成。六次读取形成五个有效区间，频率、忙碌时间、性能限制和能量均可读取。轻负载下平均功耗 8.84 W，限制标志均为零。仅凭这些读数无法判断上次渲染平均功耗为何只有 18.27 W。[诊断工具](.tools/cpu-limit-diagnostic/README.md)的本次计划已使用。未启动新的 60 W 或 75 W 测量。下文为此前记录。

## 2026-12-13 独立 CPU 限频诊断通过离线验证，五秒检查尚未运行

[独立工具](.tools/cpu-limit-diagnostic/README.md)用于排查上一次 60 W 设置下渲染平均功耗只有 18.27 W 的原因。先用[五秒只读计划](outputs/cpu-limit/sessions/a06e3bde3b0a49268782604bf1b4fff8/plan.json)检查 Windows 报告的频率、忙碌时间、性能限制标志和处理器封装能量是否可读。计划 `a06e3bde` 已生成，仅含记录器，没有启动任何实机采集或测量。 [离线回放和验收](outputs/cpu-limit/offline-20261213/result-report.md)已完成。实际运行需另行确认，75 W 仍未启动。以下为此前进展。

## 2026-12-13 修复版 60 W 完成七套，渲染平均功耗 18.27 W，75 W 待评估

[本轮验收](outputs/cpu-priority/markers-20261213/acceptance-60w/result-report.md)确认 60 W 候选 `3ffe5187` 已退出。七套共 21 个场景全部通过，三套计分平均 56.8892 样本/分钟。渲染期间的处理器平均功耗为 18.27 W，明显低于上次同场景。清理和配置恢复记录通过，[事后电源设置与日志](outputs/cpu-priority/markers-20261213/power-review-60w/result-report.md)未能确定低功耗原因。[后续对照](outputs/cpu-priority/markers-20261213/power-timeline-60w/result-report.md)确认用户报告启动后全程未操作电脑，首个预热样本已经偏慢。原许可已使用，75 W 未启动。以下为此前记录。

## 2026-12-13 计分修复版 60 W 已获单次许可，待用户前台启动

[计分标记修复后的完整测量](docs/gcu-full-cpu-score-markers-2026-12-13.md)已获用户确认，仅限 60 W 候选 `3ffe5187` 一次。输入与全局历史通过核对。[本次交接](outputs/cpu-priority/markers-20261213/handoff-60w/authorization-60w.json)由用户在普通权限前台启动，退出后核对七套渲染和计分日志。交接时尚未启动，75 W 待首档验收并另行确认。以下为此前记录。

## 2026-12-13 计分结束标记漏读已修复，原始日志 21 个场景回放通过

已修复进度条拦在场景结束标记前时的漏读。上次全部 21 个场景的原始日志已通过[离线回放](outputs/cpu-priority/markers-20261213/result-report.md)。此前失败记录保持原状。[新 60 W 和 75 W 配对包](docs/gcu-full-cpu-score-markers-2026-12-13.md)已准备并核验，尚未实测。下方为历史记录。

## 2026-12-13 完整游戏 60 W 跑完七套，计分日志漏读导致验收失败，本组结束

候选 d533acdb 的四套预热、三套计分和 21 次渲染全部完成。第 2 套计分的 classroom 结束标记前粘连了进度条后半段，程序漏读该标记，最终清单不完整，不能使用本次成绩。21,108 个温控间隔最长 65.4882 毫秒，没有超出 100 毫秒。清理和配置恢复记录齐全。[验收报告](outputs/cpu-priority/full-20261213/acceptance-60w/result-report.md)记录了现场原件和离线回放。原 60 W 启动命令已失效，本组 75 W 未启动。下文为历史记录。

## 2026-12-13 新版完整游戏 60 W 已获单次许可，待用户前台启动

[本次授权](outputs/cpu-priority/full-20261213/handoff-60w/authorization-60w.json)仅限 60 W 候选 d533acdb 一次。文件及全局历史核验通过，用户已确认工况。交接时两档都未启动。用户在普通权限前台运行并等待完整退出，再按[本组交接](docs/gcu-full-cpu-highest-pair-2026-12-13.md)核对原件。以下为历史记录。

## 2026-12-13 完整游戏 60 W 和 75 W 已接入温控线程提级，两档待现场验证

[本组两档测量](docs/gcu-full-cpu-highest-pair-2026-12-13.md)只在完整游戏模式下提高负责温度检查的线程优先级，退出循环时恢复原值。保留 100 毫秒保护和完整渲染设置。新版已在本地部署，60 W 候选 d533acdb 和 75 W 候选 73c74196 均通过文件核验，尚未实测。上次独立 60 W 的成绩只用作诊断参考。

[离线验收](outputs/cpu-priority/full-20261213/result-report.md)记录了构建、测试、原程序备份和两档基准。先确认新 60 W 单次现场范围，完整验收且退出冷却后再单独考虑 75 W。下文是历史记录。

## 2026-12-13 独立 60 W 高优先级诊断完成七套，单次许可已使用

[本轮实测验收](.tools/wd/29aa915b726c417eb73432322d86f2a8/acceptance/result-report.md)确认四套预热和三套计分完整通过，平均总分 92.4367 样本/分钟。21,252 个完整温控间隔最长 65.6348 毫秒，没有超过 100 毫秒。第二套预热 junkshop 渲染计时起点的排队为 0.0125 毫秒，普通版此前为 81.0058 毫秒。普通版未完成计分，无法比较两版成绩。独立诊断已结束，原启动命令失效。下方为此前进展。

## 2026-12-13 独立 60 W 高优先级诊断已获单次许可，待用户前台启动

[本轮独立候选](docs/gcu-cpu-highest-60-2026-12-13.md)已获用户单次确认。运行编号 0e843b3c，记录计划 29aa915b。交接时文件检查通过，现场尚未启动。待用户在普通权限前台执行一次，记录器最多运行 25 分钟，收尾另计。下方为此前记录。

## 2026-12-13 独立 60 W 高优先级诊断已通过离线验收，现场未启动

[本轮 60 W 诊断](docs/gcu-cpu-highest-60-2026-12-13.md)将验证温控线程提高优先级后的排队时间和七套测量完成情况。独立候选 0e843b3c 和记录计划 29aa915b 已绑定，保留 100 毫秒保护。15 项模拟测试、文件核验和历史检查通过，尚未进行本次实测。上次普通版没有正式计分成绩。

[本轮工具及只读命令](.tools/cpu-highest-60/README.md) · [本地验收报告](outputs/cpu-priority/solo-20261213/result-report.md)。以下为此前进展。

## 2026-12-13 普通版 60 W 已在第二套预热超限停止，本组结束

[普通版验收报告](.tools/wd/36450f122ce7576694a1ab6a3c72f4f6/acceptance/result-report.md)记录了第二套预热的保护停止。温控检查间隔 141.614 毫秒，线程就绪后等了 81.006 毫秒才重新运行。第一套预热完成，正式计分为零。跟踪已停止，清理完成，观察到配置恢复。普通版许可已使用，诊断版未启动，尚无两版成绩对照。下方为此前各阶段记录。

## 2026-12-12 普通版 60 W 单次现场交接

[普通版一次](docs/gcu-cpu-priority-trace-2026-12-12.md)已由用户确认，交接时尚未启动。运行编号 ae3ddc7f，记录计划 36450f12，记录上限 25 分钟，收尾时间另计。优先级诊断版不在本次许可中。下文为此前记录。

## 2026-12-12 两版 60 W 系统调度记录已离线准备

[记录工具](.tools/cpu-wait-diagnostic/README.md)为普通版和优先级诊断版分别绑定计划。按已完成的三套预热估算，七套加前置等待约需 18 分 52 秒。每版记录上限改为 25 分钟，启动前至少留出 7 GiB。原有 100 毫秒温控保护保持。

[两版只读核验和 43 项离线测试](outputs/cpu-priority/trace-20261212/result-report.md)均通过。尚未启动现场。下一次只考虑[普通版一次](docs/gcu-cpu-priority-trace-2026-12-12.md)，验收成功后再考虑诊断版。计分耗时、调度改善和成绩变化仍未知。以下为此前进展。

## 2026-12-12 两版 60 W 对照包已完成离线准备

[普通版与诊断版对照方案](docs/gcu-cpu-priority-pair-2026-12-12.md)列出四个包及各自的程序和文件指纹。两版均使用完整游戏 60 W。诊断版只在负载启动后的温控循环中提高线程优先级。两个候选的文件和历史核验均已通过，均未启动。

[工具说明](.tools/cpu-priority-diagnostic/README.md) · [本地验收报告](outputs/cpu-priority/pair-20261212/result-report.md)。本轮 16 项模拟测试通过，生产部署和原有五个基准指针保持。后续要用同等条件的系统调度记录比较等待时间，用两版完整的计分数据评价成绩影响。尚未进行新的现场测试。以下为此前进展。

## 2026-12-12 完整游戏 60 W 温控线程诊断版已通过离线验证

[独立构建和测试说明](.tools/cpu-priority-diagnostic/README.md)提供普通对照版和优先级诊断版。诊断版仅在完整 60 W 温控循环内提高线程优先级，退出时恢复。两版共 29 次指定模拟测试通过，保留 100 毫秒保护和完整渲染配置。真实负载下能缩短多少排队时间仍待测量。

[本轮报告](outputs/cpu-priority/20261212/result-report.md)记录构建、测试和基准差异。生产入口保持原版本，两份新构建尚未接入现场。下文保留历史进展。

## 2026-12-12 温控线程调度方案对照

[两轮 60 W 离线比较](docs/superpowers/specs/2026-12-12-cpu-scheduling-options.md)确认等待请求符合 50 毫秒节拍。第二轮有 6 次长等待，线程已经就绪，仍等了约 25 至 29 毫秒才获得处理器。首次 120.5619 毫秒超限的原因仍未知。下一步建议单独验证温控线程优先级，保留现有保护和完整渲染负载。

[工具与复算命令](.tools/cpu-wait-analysis/README.md) · [本地结果](outputs/cpu-wait/scheduling-20261212.json)。6 项新测试通过。两轮均未进入正式计分，本次只做离线分析，无新现场或产品改动。以下保留此前记录。

## 2026-12-12 独立 60 W 调度诊断已经结束

[本轮验收](.tools/wd/49ec55b3bc6d442688620058e508f0a2/acceptance/result-report.md)确认系统跟踪到达 10 分钟预算，前台在第 4 套预热取消。前三套完成，正式计分 0 套，清理完成并观察到配置恢复。10,097 个完整温控间隔最长 87.2972 毫秒，未复现上次超限。6 次较长等待中，温控线程就绪后还等了约 25 至 29 毫秒才运行。原许可已消费，以下历史命令不再使用。

## 2026-12-12 独立 60 W 诊断已获单次许可

用户已确认工况，待普通权限前台启动。[交接说明](docs/gcu-cpu-wait-60w-handoff-2026-12-12.md)列出本轮范围和启动命令，[工具说明](.tools/cpu-wait-diagnostic/README.md)列出正常取消与退出后分析方法。交接时未启动测量。以下保留离线准备记录。

## 2026-12-12 独立 60 W 调度诊断包

[工具说明](.tools/cpu-wait-diagnostic/README.md)提供只读文件检查、正常取消和事后分析方法。[本轮交接](docs/gcu-cpu-wait-60w-handoff-2026-12-12.md)列出独立候选、系统记录范围、时间和空间预算。单个 60 W 候选已通过 6,528 项输入核验，42 项离线测试通过。旧跟踪重新导出的 6 份事件文件都与归档一致。

尚未启动新跟踪或负载。上次 60 W 的等待延长仍缺同轮调度记录。新包只用于诊断，保留 100 毫秒保护，不自动续档。实际现场需单独确认。以下保留此前进展。

## 2026-12-12 温控等待离线分析与显卡锁频查询

使用[温控等待分析工具](.tools/cpu-wait-analysis/README.md)可以从已保存的测量记录找出超限检查。提供同一次运行导出的调度事件后，还能计算线程就绪后等了多久才再次运行。18 项离线测试全部通过。

[60 W 报告](outputs/cpu-wait/field-60w-20261212.json)显示，唯一一次超限的 120.5619 毫秒中有 120.4858 毫秒用在等待调用。该次缺少同轮调度事件，延迟原因仍未知。[旧办公模式报告](outputs/cpu-wait/archive-20261212.json)演示了有完整事件时的分段结果。这两份 JSON 随本地证据保存在工作区，未纳入 Git。100 毫秒保护保持不变。

[GPU 锁频接口核对](docs/gpu-core-lock-gap-2026-12-12.md)列出了 NVIDIA 支持查询的状态。CUPTI 只报告类别，无法据此恢复原来的频率范围。本机尚未验证，未开放锁频写入和正式推荐。

## 2026-12-12 性能测算进展

- [CPU 负载下的等待诊断方案](docs/superpowers/specs/2026-12-12-gcu-cpu-wait-diagnostic-design.md)对照了三套预热。第 3 套的 120.4858 毫秒等待跨过了 junkshop 内部预热起点。要确定线程何时就绪、何时获得处理器，仍需同一次运行的系统记录。[独立空载诊断](.tools/gcu-waitone-scheduler-diagnostic-20261212/result-report.md)已完成事件对齐，24 次都没复现延迟。
- [GPU 核心锁频缺口清单](docs/gpu-core-lock-gap-2026-12-12.md)区分实测频率、核心偏移和锁频约束。当前还无法确认原来是否锁频以及如何核实恢复，正式扫描与推荐保持关闭。

本轮只做离线分析和文档。60 W 本组已结束，未进入正式计分，未启动 75 W 或 GPU。游戏模式的 100 毫秒保护上限保持不变。下面按时间保留历史记录。

## 当前状态：60 W 首次完整测量失败，恢复/清理原件通过，本组结束（2026-12-11）

2026-12-12补充：针对48 ms `WaitOne` 实际约120 ms的现象，已完成一次独立短等待WPR采集，位置为`.tools/gcu-waitone-scheduler-diagnostic-20261212/runs/run-20261211-211134Z/`。24次等待均为47.7344–48.9348 ms，未复现约120 ms延长；ETL已成功保存，WPR已停止，原现场根因仍未查明。详见该目录`result-report.md`，一次性捕获标记已创建，不重复启动。

用户在已许可的普通权限前台执行60 W候选bc690edf-4474-4db5-85ff-44c21b54a2ec并报告退出；CaptureId为e339e93b-3c42-4bb1-a39a-f25b29802074。第3套预热温控检查间隔门禁120.5619ms>100ms停止，包装于23:03:27.501213+08:00退出，exit/nativeExit均1，原终态failed/capture_incomplete。2套预热完整、计分0套，六条预热场景成绩仅诊断保留，没有完整成绩/配对结果。请求等待48ms，记录WaitCall实际120.4858ms；底层延迟根因未证，不将其猜为过热/GC/EMI或系统调度问题。首原DTS42°C、已记录最高91°C；不推断采样空隙温度。

本次清理原件worker/采样join、管道关闭、EMI/DTS/计数器关闭、原生库释放及controller closed/evidenceComplete均通过，事后关联进程观察为0。恢复observed_original，控制链记录80/80/165→60/80/165→80/80/165W，恢复profile原字节与Baseline相同，MainOption和非PL1字段保持。仍非独立硬件恢复/新鲜读回，hardwareVerified/recoveryConfirmed=false。生产只文件历史exit0/allowed=true/reasons=[]，完整清单验证exit1/identityMatched=true/measurementCompleted=false/manifest:incomplete；历史通过不覆盖测量失败，也不授权续跑。

报告.tools/gcu-full-cpu-60w-acceptance-20261211/result-report.md，原始CLI、analysis.json和最终verification/artifact-index同目录。44项现场原件、24项关联摘要、10份附件及6528项当前运行输入保持。本组按失败规则结束：已用60 W候选不重试、不删标记、不换号，75 W候选4d054de3-94fd-4ffb-b500-b12e0d5c77ef未使用，不续75/GPU。现场许可只消费本档一次；下一步仅离线分析等待延迟来源，100ms保护保持。

离线复现补充（2026-12-12）：`BlenderCaptureRetainsDelayedWaitFailureInEvidence` 假时钟用例通过 1/1，验证超限拒绝和时间证据保留；不代表复现真实 Windows 等待延长，根因仍未知。首份验收报告已依据保留证据重建，非旧文逐字恢复；原索引快照及更新索引见 `.tools/gcu-full-cpu-60w-acceptance-20261211/`。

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

## 当前状态：pf 修正版部署与新配对包已最终核验（2026-12-11）

包含审计信任边界修正的新版已部署到 `.build/pf`，旧构建保留在 `.build/pf-before-pf-audit-20261210`。五目标 10 条离线 Restore/Release 记录通过，App 746 个文件及 22 项必需资源核对通过；C# 精确回归 103/103、九套 PowerShell 90/90、91 份脚本 AST 无错误。三基准指针和五包已核对，6,526 项输入匹配，两候选两轮普通权限 Verify 通过。

最终审计复核 381,223 份旧文件，6 项计划变化，0 缺失、0 意外修改；保护根内 4,059 项新增均在允许路径。本轮新候选未执行、未获现场许可；无设备、官方服务、GUI、UAC、负载、联网、commit 或 push。完整证据见 `.tools/gcu-pf-production-deployment-20261210/result-report.md`，编号与范围见 `docs/gcu-monster-60-75-preflight-packages-2026-12-10.md`。以下保留此前各阶段记录。

## 当前进展：pf 修正版部署与新配对包已离线完成（2026-12-10）

新版从 `.build/lpf` 部署到 `.build/pf`；旧生产构建保留在 `.build/pf-before-pf-audit-20261210`。五目标10条Restore/Release记录全部通过，App目录746个文件、22项必需资源及四组DLL摘要匹配。103条精确C#回归结果通过固定SHA256门槛；本轮重新运行的九套PowerShell测试90/90通过并绑定新版CPU DLL。生产历史函数和底层只文件CLI均为`allowed=true/reasons=[]`。

三指针已刷新，五个新基准/候选包各Prepare一次；6,526项输入比对、两轮候选普通权限Verify通过，本轮旧文件保护基线已创建，最终审计待执行。60/75 W新候选尚未执行；本轮无硬件/UAC/服务操作、联网、commit或push。编号见 `docs/gcu-monster-60-75-preflight-packages-2026-12-10.md`，报告见 `.tools/gcu-pf-production-deployment-20261210/result-report.md`。以下保留此前完整阶段记录。

## 当前进展：pf 审计信任边界收窄并复核完成（2026-12-10）

正式ceda处置回执写入后仍逐项重验46角色原件、固定审计脚本摘要和本run控制/恢复/采集反证；运行目录“旧快照+7项允许新增”的精确集合只在处置前Check/Record验证，不在后续历史读取重复锁定未来合法包。新增用例证明审计JSON声称`unexpectedAdditions=0`但目录实有未登记文件时仍拒绝，并证明处置后新增无关prepared包不会撤销历史放行。

Tests与CPU在.build/lpf离线Release均通过、0警告0错误；103个精确C#用例通过，包含g60/S4共存与pf两项边界。新版只文件Check仍exit0/eligible=true，全局History仍exit0/allowed=true/reasons=[]。生产继续使用.build/pf；未改正式回执、三指针或包，未部署现场、Prepare、运行候选、操作硬件/UAC/服务，也未commit/push。证据见.tools/gcu-launch-preflight-pf-20261210/result-report.md。

## 当前状态：ceda 启动前失败处置已记录，全局历史放行（2026-12-10）

基于 `.build/lpf` 完成一次只文件 Check、正式 Record 和只读全局 History：Check/Record 均 exit0、eligible=true；History exit0、allowed=true、reasons=[]。回执位于 `.tools/gcu-pl1-control/launch-failure-reviews/ceda00f0ccf64fd390e8875080c21998/review.json`，绑定 `pf-monster-pre-control-v1` 的46个角色，evidenceDigest 为 `4E1CF98F0281FCF5EE3996B1DCE637C79D4839ADA9135B06DEA67ECEF86DDA34`，回执SHA256为 `5F148FABEACC852CC9E9644FDDF752ABCBDE2371D93EB53515161AF82E3AD5A2`。两份旧回执及其47/40角色原件摘要匹配。

原 `launch_failed/runPath=null` 事实及失败原件保持；正式处置仅表示启动前失败证据经核对，不表示当前硬件状态或恢复成功。60 W本组失败已消费，75 W未运行，不续跑。生产仍使用 `.build/pf`，pf规则尚未统一部署；未刷新指针、Prepare新包、操作服务/设备/GUI/UAC或负载。本次没有联网、commit或push，`main`/HEAD仍为 `1538e59`。处置和复核证据见 `.tools/gcu-launch-preflight-pf-20261210/result-report.md`、`record-verification.json` 与 `history-after-record-verification.json`。

以下保留本轮处置前阶段说明原字节。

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
