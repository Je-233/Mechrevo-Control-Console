## 2026-12-15 校准已接入三阶段离线控制模拟

[联动验收](outputs/cpu-core/calibration-flow-20261215/result-report.md)覆盖 60 W、75 W 各 30 个场景。目标档中断只在工作已退出、清理已确认且仍观察到本次目标档时模拟一次恢复。若目标工作尚未开始，则需明确确认空闲。已修正高温掩盖线程未退出或清理未确认的问题。停止原因、恢复观察和重复记录分开保存。9 组自测通过，模拟结果不作为实机校准或硬件恢复证明。未部署或启动现场。

本工程是 WinUI 3 / C# 性能测算模块。`src/`、`tests/` 保存产品与测试，`.tools/cpu-core-stages/` 保存校准和控制模拟，`docs/superpowers/specs/` 保存设计，`.build/cst/` 保存隔离构建，`outputs/cpu-core/calibration-flow-20261215/` 保存验收和快照。下文为历史记录。

## 2026-12-14 固定工作量校准规则已完成纯离线模拟

[校准模拟报告](outputs/cpu-core/workload-calibration-20261214/result-report.md)记录固定单位数换算、重复性门槛和停止条件的合成测试。候选范围在向下取整前检查，按 QPC 整数计算；12 秒为单次验收上限，15 秒硬停止保持。重复段由同一温控监控状态覆盖。模拟不启动实际哈希负载、传感器或控制器，最终单位数仍未做现场校准。

工具与结果位于 `.tools/cpu-core-stages/` 和 `outputs/cpu-core/workload-calibration-20261214/`，构建仍隔离在 `.build/cst/`。本工程是 WinUI 3 / C# 性能测算模块，`src/` 为产品，`tests/` 为测试，`.tools/` 为诊断和离线工具，`docs/` 为设计，`.build/` 为隔离构建，`outputs/` 为可复核资料。现场流程、功耗切换及硬件恢复验证未接入。

以下保留此前记录。

## 2026-12-14 三阶段模拟存档已升级至格式 2，离线回放验收通过

[验收报告](outputs/cpu-core/contract-implementation-20261214/result-report.md)和[回放核对](outputs/cpu-core/contract-implementation-20261214/v2/replay-checks.json)记录了两档模拟结果。60 W、75 W 新存档和每段回执均使用 `schemaVersion=2`。程序先识别格式，再核对控制记录、切档温控、各段摘要和固定请求。旧格式 1 只保留原件与当时的回放结果。禁止靠改版本号、补算旧控制摘要或改采样时刻升级证据。原 `--simulate` 的比较结果格式保持不变。

构建零警告、零错误，7 组 C# 自测通过。20 个无效输入被拒绝，8 个明确中断的样例均保留停止状态，`comparison` 为空。回放返回 0 只表示读回成功。此轮没有现场授权、负载、硬件访问、功耗切换、部署或提交。50 毫秒温控目标、100 毫秒上限与起温和停测规则保持不变。工作量仍待单独校准，正式推荐关闭。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 为产品，`tests/` 为回归，`.tools/cpu-core-stages/` 为三阶段离线工具，`.build/cst/` 为隔离构建，`docs/superpowers/specs/` 保存设计，`outputs/cpu-core/contract-implementation-20261214/` 保存本轮核验和历史原件。`cli-review/` 是旧档，`v2/` 是新版存档及回放。

以下保留此前记录。

## 2026-12-14 三阶段执行和工作量校准安全设计已完成，未实现现场流程

[设计与验收](outputs/cpu-core/execution-design-20261214/result-report.md)明确后续三阶段流程应复用既有 `Invoke-GcuFieldSession` / `Invoke-GcuOfflineFlow` 单会话控制，基线失败不写功耗，目标阶段结束并确认 settled 后最多恢复一次，再运行恢复阶段。温控检查要跨功耗切换持续，PDH 忙碌/限制读取留在普通权限观察器。工作量校准按一个目标档独立建立流程，不能由 80 W 试跑推断 60/75 W。

本轮只读代码、整理设计并更新文档，没有实现或运行校准计划，没有设备、服务、功耗写入、UAC、CPU 负载或系统跟踪。原 50 毫秒目标、100 毫秒保护及温度停止条件不变。后续应先实现纯模拟控制契约，再单独准备具名校准计划和现场范围。本工程为 WinUI 3 / C# 性能测算模块：`src/` 保存产品，`tests/` 保存回归，`.tools/` 保存控制与诊断，`docs/` 保存设计，`.build/` 保存隔离构建，`outputs/` 保存可复核资料。

以下保留此前记录。

## 2026-12-14 三阶段离线原型复核修正完成，现场入口仍未接入

[最终验收](outputs/cpu-core/stages-implementation-20261214/result-report.md)记录了隔离 Release 构建、四组 C# 自测、28 项分析测试和 4 项历史活动回放。复核后，比较器会拒绝三阶段物理核心映射不一致、原始温度与汇总不符、负温控间隔及触发停止门槛的数据，并输出逐物理核心周期比。三阶段流程新增了未确认读回与冲突路径测试。首次取消测试失败和后续修正记录均保留。

这仍是离线原型，没有调用实际传感器、线程亲和性 API、负载、功耗服务或系统跟踪。固定工作量未校准，没有同期调度和逐计分能量映射，不用于硬件原因判断或档位推荐。原 50 毫秒目标、100 毫秒保护与温度门槛不变。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存回归，`.tools/cpu-core-stages/` 保存三阶段原型，`.tools/cpu-core-diagnostic/` 保存逐核心读取与历史分析，`docs/` 保存设计和交接，`.build/cst/` 保存隔离构建，`outputs/cpu-core/stages-implementation-20261214/` 保存本轮验证与原文快照。

以下保留此前记录。

## 2026-12-14 逐处理器线程绑定与三阶段流程模拟已离线通过

[本轮验收](outputs/cpu-core/stages-implementation-20261214/result-report.md)完成两项改动。CPU 测试工作者在各自的 LongRunning 线程中，按已核验的组号和逻辑处理器编号固定运行，作用域退出时恢复原亲和性；恢复失败现在保留在失败结果中。新增的三阶段状态模型只处理合成结果，覆盖 80 W 基线、单一目标档、恢复 80 W、取消、未收敛线程、冲突及未知恢复，不调用功耗控制。

隔离 Release 构建零警告、零错误；4 组 C# 自测、28 项离线分析测试和 4 项历史活动回放通过。没有运行传感器读取、CPU 负载、功耗写入、官方服务或系统跟踪。线程绑定和状态模拟尚未连接现场入口；固定负载仍未在本机校准，正式资格关闭。

工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存产品回归，`.tools/cpu-core-diagnostic/` 保存只读分析，`.tools/cpu-core-stages/` 保存逐处理器和三阶段离线原型，`.tools/gcu-pl1-control/` 保存既有控制链，`docs/superpowers/specs/` 保存设计，`.build/cst/` 为隔离构建，`outputs/cpu-core/stages-implementation-20261214/` 保存本轮结果与快照。

以下保留此前记录。

## 2026-12-14 三阶段逐核心现场安全与恢复设计已完成，尚未实现

[设计稿](docs/superpowers/specs/cpu-core-three-stage-field-safety-2026-12-14.md)规定未来单次 80 W → 60 W 或 75 W → 80 W 诊断的门槛、取消、恢复和留证。只有当前工作完全退出并确认清理、控制身份未冲突时，才允许发出一次恢复请求。恢复读回和档案匹配不等于已独立证明硬件恢复。60/75 W 分属不同新包和许可，不续用旧候选。

该设计尚未转成代码。当前固定 CPU 工作量未校准，工作线程也未绑定到各逻辑处理器；三阶段现场入口不存在。之后需先离线实现这些约束、补模拟覆盖并复核新包。没有现场许可。本轮仅新增设计和项目状态文档，没有运行服务、硬件、功耗写入或负载。

本工程为 WinUI 3 / C# 性能测算模块。`src/` 为产品，`tests/` 为回归测试，`.tools/cpu-core-diagnostic/` 为逐核心只读与历史分析，`.tools/cpu-core-stages/` 为三阶段离线比较原型，`.tools/gcu-pl1-control/` 为现有控制与恢复来源，`docs/superpowers/specs/` 保存设计，`outputs/cpu-core/stages-offline-20261214/design/` 保存本轮快照与核验。

以下保留此前记录。

## 2026-12-14 逐核心三阶段对照完成离线验收，现场入口未接入

[验收报告](outputs/cpu-core/stages-offline-20261214/result-report.md)覆盖同一工作在 80 W 基线、60/75 W 设置后、恢复 80 W 的逐逻辑处理器周期比、Windows 忙碌与性能限制读数。三阶段要求相同处理器映射、工作量和 12 个线程。模拟只构造 60 W 一例，显示合成的 2、3 号同核变化在恢复后回到基线；60/75 W 校验均通过。历史 37 次请求、14 次完整运行、217 个渲染窗口的重放与原 JSON 完全一致。28 项 Python 测试、4 项历史活动回放、3 组 C# 自测和隔离 Release 构建均通过。

新工具位于 `.tools/cpu-core-stages/`，隔离产物在 `.build/cst/`，本轮记录在 `outputs/cpu-core/stages-offline-20261214/`。忙碌百分比包含该处理器上的全部任务。当前三阶段模型没有同期调度事件，`missing` 会标出该缺项；没有由这些数据推断硬件原因、有效频率或计分功耗。

这仍是离线原型。三阶段现场流程和功耗切换尚未接入，内含的传感器接口与 12 线程测试工作量本轮没有调用或校准。没有启动硬件、负载、官方服务或 WPR/ETW，也没有改生产部署。此前 50 毫秒目标、100 毫秒保护与温度停止规则不变。下一步应先补齐三阶段执行流程的独立安全设计，再考虑单独确认任何现场操作。

本工程是 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存产品测试，`.tools/cpu-core-diagnostic/` 保存五秒只读与历史分析，`.tools/cpu-core-stages/` 保存三阶段离线原型，`.build/cst/` 是隔离构建，`outputs/cpu-core/stages-offline-20261214/` 保存模拟与验收资料。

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

[现场验收](outputs/cpu-limit/watch-60w-20261213/acceptance-60w/result-report.md)对应运行 `5dc29d6f-512b-4aa8-928c-7c47b9a48b4f`、采集 `b9e21044-932d-4c1c-9133-94a33afb8ba5` 和计划 `537052d9-fb3f-4c8c-9289-8ed4c28a51cd`。四套预热、三套计分全部完成。21 次渲染的平均功耗为 59.57 W，三套计分平均总分为 97.5195 样本/分钟。上次平均 18.27 W 的低功耗未重现。首温 47°C，最高 92°C。20,707 个完整温控间隔最长 91.4664 毫秒，均在 100 毫秒上限内。七套温控线程均已恢复优先级。

观察器正常停止。1,180 帧形成 1,179 个有效区间。设置完成记录至首套开始的 1.495 秒内只有一帧，因此该阶段缺少完整区间。21 个渲染窗口均有读数。前台及测量退出码均为 0，清理、清单及事后历史检查通过。控制记录为 80 → 60 → 60 → 80 W，配置档案恢复至初始字节，硬件恢复未独立确认。用户确认，本轮 60 W 测量结束后、重新打开官方控制台前，键盘背光正常变色。两轮控制档案相同，旧低功耗原因及其与背光的关系仍待查。候选 `5dc29d6f` 和计划 `537052d9` 的单次许可已用，原启动命令已失效。75 W 尚未获许可，正式推荐关闭。

本工程是 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/gcu-pl1-control/` 保存控制和测量原件，`.tools/cpu-limit-diagnostic/` 保存观察器，`outputs/cpu-limit/sessions/` 保存采样，`outputs/cpu-limit/watch-60w-20261213/acceptance-60w/` 保存验收资料。

以下保留此前记录。

## 2026-12-13 游戏模式 60 W 全程诊断获单次许可，待用户启动

[授权原文及范围](outputs/cpu-limit/watch-60w-20261213/handoff-60w/authorization-60w.json)仅适用记录计划 `537052d9-fb3f-4c8c-9289-8ed4c28a51cd` 和候选 `5dc29d6f-512b-4aa8-928c-7c47b9a48b4f`，各一次。用户对本轮工况及范围的合并询问回复“允许”。交接时[输入核验](outputs/cpu-limit/watch-60w-20261213/handoff-60w/inputs.json)和[全局历史](outputs/cpu-limit/watch-60w-20261213/handoff-60w/history.stdout.json)通过，计划与候选均未启动。工况来自用户确认，未独立读取现场硬件或背光。

依照[双窗口说明](docs/gcu-cpu-limit-watch-2026-12-13.md)，用户在普通权限窗口一先启动记录器，看到就绪提示后立即在窗口二启动 60 W 并处理一次管理员确认。记录器最多 35 分钟，须在就绪后 120 秒内看到前台启动标记。失败、超时或不确定时不重试。已运行的测量前台等待其恢复退出。两边退出后验收原始回执、配置恢复、七套渲染、温控和历史，再按时间对齐功耗与速度。背光只作可选观察。未授权 75 W、显卡或系统跟踪。

工程为 WinUI 3 / C# 性能测算模块。`src/` 是产品，`tests/` 是回归测试，`docs/` 是交接，`.tools/cpu-limit-diagnostic/` 是独立观察器，`.tools/gcu-pl1-control/` 是测量入口，`outputs/cpu-limit/` 保存计划和复核资料。以下是此前记录。

## 2026-12-13 新 60 W 全程观察包已离线核验，待单独许可

[本轮验收](outputs/cpu-limit/watch-60w-20261213/result-report.md)对应新候选 `5dc29d6f-512b-4aa8-928c-7c47b9a48b4f`、记录计划 `537052d9-fb3f-4c8c-9289-8ed4c28a51cd`。输入基准仍为 `384663f5`。6,528 个输入、13 个记录器依赖和全局历史检查通过。新候选与计划都未使用。未授权新现场，旧单次许可已用，不重试旧包，不续 75 W 或 GPU。正式推荐关闭。

[全程观察与交接](docs/gcu-cpu-limit-watch-2026-12-13.md)将官方服务的配置记录、前后文件核对和渲染表现按阶段对照。采用成功诊断 `0e843b3c` 作历史参考。旧低功耗轮 `3ffe5187` 全部 21 次功耗和速度都低于对照中同场景的最低值。用户在测量结束后发现控制台仍显示变色、实际背光不变色，切换档位或开关后恢复。发生时刻、是否同因及实际硬件限频均未知。旧失败轮保留失败。20 项测试和 1,513 帧模拟通过。未改变原温控保护或生产程序。

工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/gcu-pl1-control/` 保存控制入口及包，`.tools/cpu-limit-diagnostic/` 保存独立记录和对照工具，`outputs/cpu-limit/` 保存计划、旧数据回放与本轮核验。下文为此前状态。

## 2026-12-13 五秒只读检查已完成，处理器主要读数可用

[本次验收](outputs/cpu-limit/sessions/a06e3bde3b0a49268782604bf1b4fff8/acceptance/result-report.md)对应计划 `a06e3bde`。普通权限下读取六次，第一帧作为基线，五个区间均有频率、忙碌时间、性能限制和封装能量。系统报告频率均为 806 MHz，忙碌时间占比 2.60% 至 9.77%，平均功耗 8.84 W，限制标志均为零。正常关闭，退出码 0。3,988 项受保护文件一致，18 处预留路径仍未使用。

这次只确认短时读取能力，无法判定[此前 60 W 渲染平均 18.27 W](outputs/cpu-priority/markers-20261213/power-timeline-60w/result-report.md)的原因。现场只读计划已用，不重试。没有调整功耗、运行渲染或启动 75 W。下一步可离线准备新的 60 W 全程观察，从应用功耗设置前记录至恢复后。新现场需单独确认。

工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/cpu-limit-diagnostic/` 保存独立读取与分析工具，`outputs/cpu-limit/sessions/` 保存计划、采样和验收资料。下文为此前各阶段记录。

## 2026-12-13 独立 CPU 限频诊断通过离线验证，五秒检查尚未运行

[独立工具](.tools/cpu-limit-diagnostic/README.md)用于排查上一次 60 W 设置下渲染平均功耗只有 18.27 W 的原因。先用[五秒只读计划](outputs/cpu-limit/sessions/a06e3bde3b0a49268782604bf1b4fff8/plan.json)检查 Windows 报告的频率、忙碌时间、性能限制标志和处理器封装能量是否可读。计划 `a06e3bde` 已生成，仅含记录器，没有启动任何实机采集或测量。

[离线验收](outputs/cpu-limit/offline-20261213/result-report.md)通过 14 项测试和模拟短检查、全程记录及正常停止。两次历史的 42 个场景功耗复算一致，故障记录仍为失败。本机可用性和具体限频原因未知。全程记录仅考虑单独确认的新 60 W 候选，在设置前和观察到恢复后按相同清单各校验一次文件。两个旧候选均已使用，75 W 未启动。没有新的现场许可、硬件操作、负载、系统跟踪或正式推荐。

工程为 WinUI 3 / C# 性能测算模块。`src/` 为产品，`tests/` 为产品测试，`docs/` 为交接，`.tools/cpu-limit-diagnostic/` 为独立观察与离线测试，`.build/cld/` 为隔离构建，`outputs/cpu-limit/` 保存计划、回放和验收。本次更新前的根文档与忽略规则保存在 `outputs/cpu-limit/offline-20261213/before/`。下文是此前记录。

## 2026-12-13 修复版 60 W 完成七套，渲染平均功耗 18.27 W，75 W 待评估

[修复版现场验收](outputs/cpu-priority/markers-20261213/acceptance-60w/result-report.md)对应候选 `3ffe5187-0283-4b52-9b7e-079f02759aea`、采集 `ce255433-cb6d-44a0-930f-6d324e5eedcf`。四套预热、三套计分、21 个场景全部完成，9 个计分场景计时合格，三套总分平均 56.8892 样本/分钟。所有结束标记均独立成行，进度拆行的处理仍由上次原件回放验证。七套温控线程提级和恢复正常。26,113 个完整检查间隔最长 65.5269 毫秒，无超限。起温 29°C，最高 40°C。前台和测量退出码均为 0，清理、清单及事后历史通过。控制记录显示 80→60→80 W，恢复后档案与启动前字节一致，硬件恢复未独立确认。

[两轮数据对照](outputs/cpu-priority/markers-20261213/acceptance-60w/power-comparison.json)显示本次 21 个渲染调用平均功耗为 17.76–18.84 W，上次同场景为 57.82–62.51 W。第一套预热就存在差异。实际计分时段的功耗、有效频率及低功耗原因未知，正式推荐关闭。单次许可已使用，不重跑。75 W 候选 `19232282` 未启动、未授权。[事后只读核对](outputs/cpu-priority/markers-20261213/power-review-60w/result-report.md)显示当前电源方案最大处理器状态为 100%，未指定频率上限，提升模式为高性能，无法还原运行时限速原因。用户确认没有手动更改，启动后全程未操作电脑。[两轮启动和预热对照](outputs/cpu-priority/markers-20261213/power-timeline-60w/result-report.md)显示 21 个单样本预热本次均较慢。采集期间控制通道只有 43 对保活消息。写入 60 W 前的文件核验也较慢，但没有同期处理器数据，尚不能定位降速时点。后续优先补齐设置前后可比负载下的频率、利用率和限速原因。原配对使用本次首温时，第二档首温需在 26–32°C，前台退出后连续空闲至少 600 秒仍需确认。

工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/gcu-pl1-control/` 保存控制与恢复记录，`.tools/blender/results/` 保存渲染记录，`outputs/cpu-priority/markers-20261213/acceptance-60w/` 保存本次验收资料。下文是历史进展。

## 2026-12-13 计分修复版 60 W 已获单次许可，待用户前台启动

[本次许可](outputs/cpu-priority/markers-20261213/handoff-60w/authorization-60w.json)仅限完整游戏模式 60 W 候选 `3ffe5187-0283-4b52-9b7e-079f02759aea` 一次，基准 `384663f5` 只供核对。用户已确认[本轮范围和工况](docs/gcu-full-cpu-score-markers-2026-12-13.md)，由用户在普通权限 PowerShell 前台启动并自行处理一次管理员确认。官方服务可能在系统盘保存档案和日志。已核对 6,528 份输入、四包、两个完整基准指针和 24 处未使用路径。全局历史检查通过。交接时尚未读取起温或启动测量。

前台返回后先核对原件，特别检查四套预热和三套计分共 21 次渲染的起止标记、9 个计分场景、逐套温控优先级设置和恢复、100 毫秒保护、清理、配置恢复、清单、退出码及事后历史。拒绝、失败、取消或不明确即停。不重试，不续 75 W、显卡或系统跟踪。

工程为 WinUI 3 / C# 性能测算模块。`src/` 保存产品，`tests/` 保存测试，`docs/` 保存交接，`.tools/gcu-pl1-control/` 保存测量入口和包，`outputs/cpu-priority/markers-20261213/handoff-60w/` 保存本次许可、取消文本与核验资料。以下为此前记录。

## 2026-12-13 计分结束标记漏读已修复，原始日志 21 个场景回放通过

[离线验收](outputs/cpu-priority/markers-20261213/result-report.md)确认修复后直接读取上次七套日志，21/21 个场景计时通过，9 个计分场景完整。旧版漏读的第 2 套 classroom 已识别，原有 20 项结果一致。真实缺失、进程号错配和重复标记仍被拒绝。215 项 C# 测试和 94 项 PowerShell 模拟通过。四个发布构建零警告零错误，生产程序已备份并替换 22 个文件。保留 50 毫秒目标、100 毫秒保护和原有温控优先级。上次 52 份现场原件未变，原终态仍为失败，旧许可已使用。

[新配对交接](docs/gcu-full-cpu-score-markers-2026-12-13.md)对应 60 W 基准 384663f5、候选 3ffe5187，75 W 基准 35c0591f、候选 19232282。四包每包 6,528 项输入相同，两个候选文件核验通过，历史放行。两档均未授权或启动。下一步先单独确认新 60 W 一次。首档成功验收并退出后连续空闲至少 600 秒，再单独考虑 75 W。拒绝、失败、取消或状态未知即停，不自动续档或启动显卡测量。正式推荐关闭。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存回归测试，docs/ 保存交接，.tools/main-measurement-2026-11-20/cpu-calibration/ 保存 CPU 解析器，.tools/gcu-pl1-control/ 保存测量包与前台入口，.build/sp/ 为隔离构建，.build/pf/ 为本地程序，outputs/cpu-priority/markers-20261213/ 为回放、备份与核验资料。下文为此前进展。

## 2026-12-13 完整游戏 60 W 跑完七套，计分日志漏读导致验收失败，本组结束

[60 W 现场验收](outputs/cpu-priority/full-20261213/acceptance-60w/result-report.md)对应运行 d533acdb-8546-4f59-b9d9-d6fb963a9ad6、采集 eb03eaed-b411-4936-82fc-a10a9b7cf651。候选 d533acdb 的四套预热、三套计分和 21 次渲染全部完成。第 2 套计分的 classroom 结束标记前粘连了进度条后半段，程序漏读该标记，最终清单不完整，不能使用本次成绩。21,108 个温控间隔最长 65.4882 毫秒，没有超出 100 毫秒。七套温控线程都从 AboveNormal 提至 Highest 后恢复，首温 50°C，最高 93°C。前台和测量退出码均为 1。清理通过，控制记录显示 80→60→80 W，恢复后档案与启动前逐字节一致。未独立证实硬件恢复。事后历史检查放行，原终态保持 failed。

[原版解析器离线回放](outputs/cpu-priority/full-20261213/acceptance-60w/full-parser-replay.json)复现了该错误。只在内存中接回被 Benchmark JSON Data 分开的进度文本，即可识别结束标记。真实缺失、重复和进程号错配仍被拒绝。现场原件保留，产品未改。60 W 单次许可已使用，不重跑，不续本组 75 W 或显卡测量。下一步可用本次日志离线修复 BlenderSceneTiming 的识别规则。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存测试，docs/ 保存交接，.tools/gcu-pl1-control/ 保存控制与退出原件，.tools/blender/results/ 保存渲染日志和清单，outputs/cpu-priority/full-20261213/acceptance-60w/ 保存本轮离线验收、回放和文档快照。以下为历史记录。

## 2026-12-13 新版完整游戏 60 W 已获单次许可，待用户前台启动

用户已确认[本组现场范围及工况](docs/gcu-full-cpu-highest-pair-2026-12-13.md)。[单次授权](outputs/cpu-priority/full-20261213/handoff-60w/authorization-60w.json)仅适用于完整 60 W 候选 d533acdb-8546-4f59-b9d9-d6fb963a9ad6。用户在普通权限 PowerShell 前台启动并处理一次管理员确认，允许现有功耗调整、条件恢复及官方服务在系统盘保存档案与日志。交接时 6,528 项输入、四包及两档指针、24 处未使用路径和全局历史都通过核对。工况由用户确认，尚未读取起温或启动测量。

前台退出后先核对本档原始终态、四套预热和三套计分、21 次场景、逐套优先级设置与恢复、100 毫秒温控保护、清理、配置恢复、历史与包装退出。拒绝、失败、取消或未知即停，不重试。本次不含 75 W、显卡或系统跟踪。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存测试，docs/ 保存交接，.tools/gcu-pl1-control/ 保存控制入口与现场记录，outputs/cpu-priority/full-20261213/handoff-60w/ 保存本轮授权和文件核验。下文保留此前记录。

## 2026-12-13 完整游戏 60 W 和 75 W 已接入温控线程提级，两档待现场验证

[本组交接](docs/gcu-full-cpu-highest-pair-2026-12-13.md)绑定 60 W 基准 738dd864、候选 d533acdb，75 W 基准 a6a4ae34、候选 73c74196。两档均为四套预热、三套计分，每套三个场景。温控专用线程在负载启动后由 AboveNormal 提至 Highest，退出循环时恢复。设置或恢复失败会停止采集。50 毫秒目标、100 毫秒保护、温度规则和 12 线程渲染配置保持。短测、旧 75 W 入口、办公模式不提级。

[离线验收](outputs/cpu-priority/full-20261213/result-report.md)通过默认版 184 项、旧版兼容性 29 项和 PowerShell 模拟 94 项。四目标发布构建零警告零错误。原生产目录 1,390 个文件全部备份，替换 22 个文件。只刷新两个完整测量指针。四包每包 6,528 项有序输入一致，两个候选只文件核验通过，未使用。新版全局历史放行。旧应用和短测基准与当前程序失配，不复用。上次现场索引中受影响文档的原字节保存在本轮 before/ 下。

现场未授权、未启动。上一轮独立诊断已结束，旧许可和成绩不能并入本组。下一步先确认仅 60 W 候选一次的现场范围和工况。60 W 完整成功、清理恢复并退出后连续空闲至少 600 秒，才单独考虑 75 W。两档首个有效原温度均需 ≤70°C 且差 ≤3°C。失败、拒绝、取消、未知即停。未实测新版两档，未做新系统跟踪或显卡测量。同窗功耗和有效频率仍待证实，正式推荐关闭。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存模拟测试，docs/ 保存交接，.tools/main-measurement-2026-11-20/cpu-calibration/ 保存 CPU 采集，.tools/gcu-pl1-control/ 保存入口与包，.build/hp/ 为隔离构建，.build/pf/ 为本地生产程序，outputs/cpu-priority/full-20261213/ 为验收与回退资料。下文为此前记录。

## 2026-12-13 独立 60 W 高优先级诊断完成七套，单次许可已使用

独立候选 0e843b3c、记录计划 29aa915b、采集 741b494e 已结束。[本轮验收](.tools/wd/29aa915b726c417eb73432322d86f2a8/acceptance/result-report.md)确认四套预热和三套计分共 21 次场景全部完成，均使用 12 个渲染线程。七套温控线程均从 AboveNormal 提至 Highest 并恢复原值。21,252 个完整检查间隔最长 65.6348 毫秒，无超限。首温 43°C，最高 89°C。三套计分平均总分 92.4367 样本/分钟。

[同阶段对照](.tools/wd/29aa915b726c417eb73432322d86f2a8/acceptance/contrast.json)显示，第二套预热 junkshop 渲染计时起点的就绪后排队从普通版 81.0058 毫秒降至本轮 0.0125 毫秒，温控间隔从 141.6140 毫秒降至 45.0664 毫秒。共同阶段的排队中位数接近，长排队减少。两轮独立运行，普通版无计分成绩，不能据此计算性能变化。记录器已停止，清理通过。控制记录显示 80→60→80 W，配置档案恢复原字节，未独立确认硬件恢复。前后文件历史均放行。本次未修改生产版本和 100 毫秒保护，正式推荐关闭。原许可已使用，不重跑、不续 75 W 或 GPU。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存测试，docs/ 保存方案和交接，.tools/cpu-highest-60/ 保存本轮独立入口，.tools/cpu-wait-diagnostic/ 和 .tools/cpu-wait-analysis/ 保存记录与分析工具。本轮 .tools/wd/ 目录中的 review/、extra/、acceptance/ 分别保存最长间隔、同阶段窗口和验收资料。以下为历史记录。

## 2026-12-13 独立 60 W 高优先级诊断已获单次许可，待用户前台启动

用户已确认[本次范围和工况](docs/gcu-cpu-highest-60-2026-12-13.md)。[单次许可](.tools/wd/29aa915b726c417eb73432322d86f2a8/authorization.json)只绑定独立候选 0e843b3c-ebdf-49e7-a22c-7ba83313bbbe 和记录计划 29aa915b-726c-417e-b734-32322d86f2a8。用户在普通权限前台启动并处理最多两次管理员确认，允许本轮系统调度和 .NET 事件记录、既有控制链调整和条件恢复，以及官方服务可能在系统盘保存档案与日志。记录上限 25 分钟，保留 100 毫秒保护。交接时 6,532 项测量输入、252 项记录依赖及 12 处未使用路径通过核对。工况由用户确认。尚未启动记录器或测量。

前台退出后先核对原始终态、记录器停止、清理、恢复、历史与计分完整性，逐套核对温控线程提级和恢复，再对齐第二套预热 junkshop 的渲染计时起点。失败、拒绝、取消或状态未知时不重试，不续旧组、75 W 或 GPU。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存测试，docs/ 保存交接范围，.tools/cpu-highest-60/ 是本轮独立入口，.tools/wd/ 保存计划、单次授权和现场记录，outputs/cpu-priority/ 保存离线验收资料。以下为此前进展。

## 2026-12-13 独立 60 W 高优先级诊断已通过离线验收，现场未启动

[独立诊断](docs/gcu-cpu-highest-60-2026-12-13.md)使用基准 2ddf5bc7、候选 0e843b3c 和记录计划 29aa915b。上一组普通版因检查间隔 141.614 毫秒超限停止，旧组诊断候选 a4979697 保持未使用。新候选复用已验证的诊断构建，仅在负载启动后的温控循环使用 Highest，退出时恢复。保持 12 个渲染线程、50 毫秒目标、100 毫秒保护和原温度规则。记录上限 1,500 秒，启动前至少需要 7 GiB 可用空间。

[离线验收](outputs/cpu-priority/solo-20261213/result-report.md)已核对 6,532 项测量输入和 252 项记录依赖。8 项 PowerShell 和 7 项 Python 模拟测试通过，文件历史检查放行。本轮尚未获得现场许可，未启动测量或跟踪。后续若获单次确认，使用[独立入口](.tools/cpu-highest-60/README.md)，失败或取消即停。排队改善与七套能否完成仍未知，上次普通版无计分成绩可供性能对比。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存产品测试，docs/ 保存现场范围，.tools/cpu-highest-60/ 保存本轮入口和模拟用例，.tools/cpu-wait-diagnostic/ 保存复用的记录与收尾逻辑，.tools/gcu-pl1-control/packages/ 保存基准和候选，.tools/wd/ 保存记录计划与后续证据，outputs/cpu-priority/solo-20261213/ 保存验收资料。下文为此前记录。

## 2026-12-13 普通版 60 W 已在第二套预热超限停止，本组结束

普通版候选 ae3ddc7f，记录计划 36450f12，采集 3532ce9d。12 月 12 日现场在第二套预热的 junkshop 渲染计时起点触发 100 毫秒间隔保护。共 4,262 个完整间隔，超限一次。第 1,293 次检查间隔 141.6140 毫秒，等待请求 49 毫秒，实际等待 141.5498 毫秒，其中温控线程就绪后排队 81.0058 毫秒。该段 12 个逻辑处理器未见空闲，渲染进程占合计调度时间 99.16%。第一套同阶段渲染占比 99.88%，排队 25.5848 毫秒。现有记录不能唯一解释排队差异，也不能证明优先级诊断版效果或此前 120.5619 毫秒超限的原因。

[现场验收与原件](.tools/wd/36450f122ce7576694a1ab6a3c72f4f6/acceptance/result-report.md)确认一套预热完成，计分零套，终态 failed。记录约 319.65 秒，未到 1,500 秒预算。记录器已正常停止，采集和负载清理完成，观察到 80→60→80 W 及档案恢复，未独立确认硬件恢复。前后文件历史放行。本组单次许可已使用，不重试普通版，不续诊断版 a4979697、75 W 或 GPU。保留 50 毫秒目标和 100 毫秒保护，正式推荐关闭。

工程为 WinUI 3 / C# 性能测算模块。src/ 是产品，tests/ 是测试，docs/ 是方案与交接，.tools/cpu-priority-diagnostic/ 是两版测量入口，.tools/cpu-wait-diagnostic/ 是跟踪入口，.tools/cpu-wait-analysis/ 是离线分析，.tools/wd/ 中的 review/、extra/、acceptance/ 保存各轮分析和验收资料。下方交接为历史记录。

## 2026-12-12 普通版 60 W 已获一次现场许可，待用户在前台启动

用户已确认[现场范围与工况](docs/gcu-cpu-priority-trace-2026-12-12.md)。[授权记录](.tools/wd/36450f122ce7576694a1ab6a3c72f4f6/authorization.json)仅适用普通版候选 ae3ddc7f-78ca-4027-b70a-ab41c159e9c2 和记录计划 36450f12-2ce7-5766-94a1-ab6a3c72f4f6。交接时 6,532 项测量输入、252 项记录依赖及未使用状态通过。用户以普通权限前台启动，处理最多两次管理员确认。允许本轮系统和 .NET 调度记录及官方服务的系统盘档案、日志副作用。记录上限 25 分钟，100 毫秒保护保持。未启动实机或系统跟踪。失败或取消不重试，不自动续诊断版、75 W 或 GPU。

本工程为 WinUI 3 / C# 性能测算模块。src/ 为产品，tests/ 为测试，docs/ 为交接，.tools/cpu-wait-diagnostic/ 为调度记录，.tools/cpu-priority-diagnostic/ 为测量入口，.tools/wd/ 为授权与现场证据，outputs/cpu-priority/ 为离线验收资料。前台返回后先核对原始终态、时钟、记录器停止、清理与恢复、历史和成绩。下文为此前进展。

## 2026-12-12 两版 60 W 调度记录计划已离线验收，均未启动

[记录工具](.tools/cpu-wait-diagnostic/README.md)和[现场范围](docs/gcu-cpu-priority-trace-2026-12-12.md)为普通版候选 ae3ddc7f 绑定记录计划 36450f12，为诊断版候选 a4979697 绑定记录计划 41fc55aa。每版只读核对 6,532 项测量输入和 252 项记录依赖通过。两版均未授权或启动。上次 600 秒的现场许可已经使用，不沿用。

[离线验收](outputs/cpu-priority/trace-20261212/result-report.md)共 43 项测试通过。按三套完整预热估算，七套加前置等待约 18 分 52 秒，计分阶段尚无实测耗时。每版记录预算 1,500 秒，原始文件上限 3 GiB，另留 4 GiB，启动至少需要 7 GiB。保留 50 毫秒目标、100 毫秒保护、原温度规则和 12 线程配置。普通版先做独立现场确认，完整成功、清理及恢复观察、跟踪收尾、历史和首温条件通过，退出至少 600 秒后才考虑单独确认诊断版。失败或取消停止，不自动续跑。旧超限原因和提级效果仍未知。

工程是 WinUI 3 / C# 性能测算模块。src/ 为产品，tests/ 为产品测试，docs/ 为设计和交接，.tools/cpu-priority-diagnostic/ 为两版测量入口，.tools/cpu-wait-diagnostic/ 为调度记录与离线测试，.tools/wd/ 为各次独立清单和证据，outputs/cpu-priority/trace-20261212/ 为预算、验收和原件快照。以下保留此前记录。

## 2026-12-12 两版完整游戏 60 W 对照包已分别核验，尚未启动

[对照方案](docs/gcu-cpu-priority-pair-2026-12-12.md)固定普通版基准 bca87b6d、候选 ae3ddc7f，诊断版基准 a626872d、候选 a4979697。两版均为 60 W，基准只作核对。专用入口将前台核验、工作程序、结果读取与历史检查绑定到同版程序，默认只验文件。已修正原前台脚本加载时的参数覆盖和回执字段类型误判。

[离线验收](outputs/cpu-priority/pair-20261212/result-report.md)通过 16 项模拟测试和四份脚本语法检查。四包每份 6,532 项输入，同版有序清单相同，两版按各自运行目录对应后只有采集程序内容不同。两个候选均 verified、executed=false，两版文件历史均放行。24 处使用路径均不存在。原生产文件、五个原基准指针和旧包、旧结果保持。未新增现场许可、系统跟踪、测量或成绩。旧许可已消费。

现场对照还需准备各自独立的同条件调度记录计划。保留 50 毫秒节拍、100 毫秒温控保护和完整渲染配置。若第 4 版完整包写下 launch.once 后未形成有效运行目录，保留原件并停止，不能套用第 3 版短测回执。旧 120.5619 毫秒超限原因与真实改善仍未知，正式推荐关闭。

本工程是 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存模拟用例，docs/ 保存设计与交接，.tools/cpu-priority-diagnostic/ 保存诊断入口，.tools/gcu-pl1-control/packages/ 保存包清单，.build/pri60/pair-20261212/ 封存两版程序，outputs/cpu-priority/pair-20261212/ 保存独立指针与验收资料。以下为此前各阶段记录。

## 2026-12-12 完整游戏 60 W 温控线程优先级诊断已完成离线验证

[诊断工具](.tools/cpu-priority-diagnostic/README.md)单独编译普通对照版和诊断版。诊断版只在完整游戏 60 W 的负载启动后至温控循环结束间，将专用线程从 AboveNormal 提到 Highest。正常退出、取消和异常都先尝试恢复原值，再计分或清理。设置或恢复失败会停止本次采集并保留证据。默认构建、完整 75 W 和短测保持原优先级。50 毫秒目标、100 毫秒保护、温度阈值与渲染并行配置保持。

[离线验收](outputs/cpu-priority/20261212/result-report.md)记录两版 CPU 和测试项目四次编译均零警告零错误。诊断版 26 项、普通版 3 项指定模拟测试通过。[验证记录](outputs/cpu-priority/20261212/verification.json)核对了 3,809 个受保护文件。两版共用相同核心库，但和现有生产基准的采集程序、核心库摘要有差异，详见[基准对照](outputs/cpu-priority/20261212/baseline-comparison.json)。未部署、未准备候选、未进行现场测量或跟踪，旧许可已消费。改善幅度、首次超限原因和真实成绩影响仍未知。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，.tools/main-measurement-2026-11-20/cpu-calibration/ 保存 CPU 采集代码，.tools/cpu-priority-diagnostic/ 保存本次诊断逻辑和离线构建入口，tests/ 保存模拟用例，docs/ 保存设计，.build/pri60/ 保存两版构建和日志，outputs/cpu-priority/ 保存本地验收材料。以下为此前状态。

## 2026-12-12 两轮 60 W 调度方案已完成离线对照

[方案比较](docs/superpowers/specs/2026-12-12-cpu-scheduling-options.md)与[本地报告](outputs/cpu-wait/scheduling-20261212.json)复算 17,171 个完整间隔。两轮的等待请求均符合 50 毫秒节拍。首次有一次 120.5619 毫秒超限，缺同轮调度事件。独立诊断最长 87.2972 毫秒，6 次长等待就绪后排队 25.0434 至 29.0655 毫秒，同一渲染进程和相同切换优先级的 22 次相邻对照为 0.0051 至 0.1067 毫秒。只能确认本次存在明显排队，旧故障根因和优化效果仍未知。

新增[离线对照工具](.tools/cpu-wait-analysis/README.md)及 6 项测试，全部通过。优先建议在隔离诊断中验证只提高温控循环的线程优先级。尚未改动产品、50 毫秒目标、100 毫秒保护或 12 线程渲染配置。两轮均只到预热，许可已消费，无新测量、跟踪、75 W 或 GPU 操作，正式推荐仍关闭。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存产品测试，docs/superpowers/specs/ 保存方案，.tools/cpu-wait-analysis/ 保存离线计算和测试，.tools/wd/ 保存本地诊断原件，outputs/cpu-wait/ 保存报告。上次验收索引中的两份根文档更新前原件在 outputs/cpu-wait/scheduling-20261212/before/，旧索引保留。以下为此前进展。

## 2026-12-12 独立 60 W 调度诊断已结束，记录器到时取消，未复现超限

[验收报告](.tools/wd/49ec55b3bc6d442688620058e508f0a2/acceptance/result-report.md)对应运行 95f00a6c-57f7-4313-b616-3210541e4511，采集 71ac4fad-acd9-40d9-9c6c-593692a9b92d。记录器达到 600 秒后触发正常取消，跟踪保存并确认空闲。3 套预热完整，第 4 套取消，计分 0 套。测量保持 failed，清理完成，观察到 80→60→80 W 和档案恢复，未独立证明硬件恢复。历史放行，清单身份相符且成绩不完整。单次许可已消费，不重跑、不续 75 W 或 GPU。

10,097 个完整检查间隔均未超过 100 毫秒。最长 87.2972 毫秒，线程就绪后排队 29.0636 毫秒。与旧故障同一阶段的第 3 套 junkshop 内部预热等待 60.3073 毫秒，排队 0.0148 毫秒。6 次比请求多等至少 30 毫秒的调用，排队 25.0434 至 29.0655 毫秒。原始与合并跟踪的逐处理器结果一致，支持本轮渲染负载下有 CPU 争用，旧 120.4858 毫秒等待的根因仍未知。最高读数 94°C，连续读数达到 90°C 的最长跨度 9.9029209 秒。温控保护未修改。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品，tests/ 保存回归测试，docs/ 保存交接，.tools/cpu-wait-diagnostic/ 保存诊断工具，.tools/wd/ 保存原件和离线分析，outputs/ 保存历史。以下为先前时点的原文，旧启动命令已失效。

## 2026-12-12 单次 60 W 调度诊断获准，待用户前台启动

用户已确认[本轮范围](docs/gcu-cpu-wait-60w-handoff-2026-12-12.md)及工况。[授权记录](.tools/wd/49ec55b3bc6d442688620058e508f0a2/authorization.json)只绑定诊断 49ec55b3-bc6d-4426-8862-0058e508f0a2 和 60 W 候选 95f00a6c-57f7-4313-b616-3210541e4511。游戏 Profile-1、官方窗口关闭、满风扇、同一支架、交流供电、无明显高占用和连续空闲至少 10 分钟均由用户确认。只读复核 6,528 项测量输入、240 项诊断文件及未使用状态通过。用户从普通权限前台运行一次，自行处理最多两次管理员确认，包含系统调度记录和官方服务可能保存系统盘档案、日志。此交接时未启动记录器或负载。

记录预算 600 秒，正常取消后等待退出。失败、拒绝、取消或无法确认均不重试，不续 75 W 或 GPU。前台退出后先核对本轮启动、记录器、清理和配置恢复回执，资料齐全时再执行一次离线分析。保持 100 毫秒保护。工程为 WinUI 3 / C# 性能测算模块，src/ 为产品，tests/ 为测试，docs/ 为交接，.tools/cpu-wait-diagnostic/ 为诊断工具，.tools/wd/ 为本地凭据及跟踪资料，outputs/ 为历史。以下保留各阶段原文。

## 2026-12-12 独立 60 W 调度诊断已离线准备，现场未启动

[交接说明](docs/gcu-cpu-wait-60w-handoff-2026-12-12.md)固定诊断编号 49ec55b3-bc6d-4426-8862-0058e508f0a2 和单个 60 W 候选 95f00a6c-57f7-4313-b616-3210541e4511。仅文件 Prepare、Verify 各一次，6,528 项输入与现有完整基准一致，executed=false。只读历史 allowed=true。独立清单核对 240 个文件。42 项离线测试通过，含两组旧跟踪重新导出、旧 60 W 清理及恢复观察复查。未实机验证新记录器或重现等待延长，原 120.4858 毫秒等待的原因仍未知。

[诊断入口](.tools/cpu-wait-diagnostic/README.md)默认只查文件。未来现场只考虑这个独立诊断一次，普通权限前台，用户处理最多两次提权，系统范围跟踪与官方服务档案副作用、实际工况需另行确认。没有现场授权、启动或新采集。600 秒记录预算含启动与提权等待。保留原 100 毫秒保护，正常取消后等待清理和条件恢复。旧 60 W 组和空载探针已结束，不重跑或续 75 W、GPU。正式推荐仍关闭。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品与测量规则，tests/ 保存产品测试，docs/ 保存设计和交接，.tools/cpu-wait-diagnostic/ 保存诊断代码和离线测试，.tools/wd/ 保存本地清单和证据，.build/wde/ 保存只读导出工具，outputs/ 保存历史，Archive/ 保存旧工程。以下为此前记录。

## 2026-12-12 CPU 等待分析工具已通过离线验证，GPU 原锁频范围仍未知

[分析工具](.tools/cpu-wait-analysis/README.md)已完成[离线计划](docs/superpowers/plans/2026-12-12-cpu-wait-analysis.md)。18 项测试全通过，44 份原件的大小和摘要保持一致。[60 W 报告](outputs/cpu-wait/field-60w-20261212.json)复算出 7,074 个完整间隔，只有第 3 套第 1,033 次检查超限。完整间隔 120.5619 毫秒，其中等待调用 120.4858 毫秒。缺同轮调度记录，线程就绪后等了多久仍未知。[旧办公模式回放](outputs/cpu-wait/archive-20261212.json)只验证分段算法。工具只读已有导出，不采集或直接解析 ETL。

[显卡接口核对](docs/gpu-core-lock-gap-2026-12-12.md)确认 CUPTI 可查驱动报告的锁定类别，未找到完整原锁频范围读回。本机适用性未验证。正式推荐与锁频写入仍关闭。100 毫秒保护不变，原 60 W 组已结束，未重跑、启动 75 W 或 GPU，也没有新跟踪或现场许可。

工程为 WinUI 3 / C# 性能测算模块。src/ 保存产品和测算规则，tests/ 保存回归用例，docs/ 保存方案与核对记录，.tools/ 保存控制、采集和离线工具，outputs/cpu-wait/ 保存本地报告，Archive/ 保存旧工程。以下保留此前各阶段原文。

## 2026-12-12 离线诊断设计与显卡锁频核对

已完成 [CPU 负载等待诊断设计](docs/superpowers/specs/2026-12-12-gcu-cpu-wait-diagnostic-design.md)和 [GPU 核心锁频缺口清单](docs/gpu-core-lock-gap-2026-12-12.md)。本轮只做离线核对与文档。60 W 三套预热有 7,074 个完整温控间隔，仅第 3 套第 1,033 次检查超过 100 毫秒。等待跨过 junkshop 内部预热起点，现场缺同轮系统调度事件，根因未知。独立空载跟踪的 24 次等待已完成事件对齐，未复现。两个旧办公模式窗口仅作方法对照。

游戏模式 100 毫秒上限不变。本组已结束，不重启空载探针，不重跑、换号续跑或启动 75 W、GPU。文档中 10 分钟为未来跟踪预算建议，未实现或授权新现场。GPU 采样和偏移读数不能证明原锁频约束，尚未开放锁频或正式推荐。

工程为 WinUI 3 / C# 性能测算模块。`src/` 是产品与测量规则，`tests/` 是测试，`docs/` 是设计和核对记录，`.tools/` 含控制、采集与本地原件，`outputs/` 保存历史，`Archive/` 保存旧工程。以下为此前各阶段原文。

## 当前状态：60 W 首次完整测量失败，恢复/清理原件通过，本组结束（2026-12-11）

2026-12-12补充：针对48 ms `WaitOne` 实际约120 ms的现象，已使用独立短等待探针和限定内核事件的WPR profile完成一次获准采集，位置为`.tools/gcu-waitone-scheduler-diagnostic-20261212/runs/run-20261211-211134Z/`。24次等待均约48 ms、没有超过100 ms，ETL已保存，WPR已停止；这次无负载探针未复现现场延迟，原现场根因仍未查明。`capture.started.once`表示一次性入口已消费，不得重复运行；后续如需继续，只能使用等效ETW解析器对齐现有ETL。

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

## 当前状态：pf 审计修正版部署与新配对包已纯离线完成（2026-12-11）

pf 信任边界修正已从 `.build/lpf` 部署到 `.build/pf`，旧构建保留在 `.build/pf-before-pf-audit-20261210`。五目标共 10 条离线 Restore/Release 记录全部通过，Release 为 0 warnings、0 errors；App 部署有 746 个文件、22 项必需资源，四组 DLL 摘要一致。C# 精确回归 103/103，结果摘要 SHA-256 `28599F3D47D508A7DE6668A343A9E4C1DC7FCD740C3CD7C389792011B532647A`；九套 PowerShell 回归 90/90。

ceda 启动前失败的正式回执保持原样，生产历史函数和只文件 CLI 均 `allowed=true/reasons=[]`。三基准指针已刷新，五包各 Prepare 一次、6,526 项输入/runtime/scope 比对通过；60/75 W 新候选两轮普通权限 Verify 均通过，但候选未运行、未获现场许可。最终审计复核 381,223 份旧文件，6 项计划变化、0 缺失、0 意外修改；保护根内 4,059 项新增全部命中允许路径，三回执和 133 个绑定角色原件匹配，91 份脚本 AST 无错误。

工程仍是 WinUI 3/C# 性能测算模块：`src/` 产品、`tests/` 回归、`docs/` 设计与范围、`outputs/` 历史、`.tools/` 控制及采集。本轮完整报告和证据在 `.tools/gcu-pf-production-deployment-20261210/`，新编号与范围见 `docs/gcu-monster-60-75-preflight-packages-2026-12-10.md`。分支 `main`、HEAD `1538e59aadffab3aa0679fa2939d090f41a6b536` 保持；未操作设备、官方服务、GUI、UAC或负载，未联网、commit或push。以下保留此前阶段说明原字节。

## 当前进展：pf 修正版部署与新配对包已离线完成（2026-12-10）

新版从 `.build/lpf` 部署到 `.build/pf`；旧生产构建保留在 `.build/pf-before-pf-audit-20261210`。五目标10条Restore/Release记录全部通过，App目录746个文件、22项必需资源及四组DLL摘要匹配。103条精确C#回归结果通过固定SHA256门槛；本轮重新运行的九套PowerShell测试90/90通过并绑定新版CPU DLL。生产历史函数和底层只文件CLI均为`allowed=true/reasons=[]`。

三指针已刷新，五个新基准/候选包各Prepare一次；6,526项输入比对、两轮候选普通权限Verify通过，本轮旧文件保护基线已创建，最终审计待执行。60/75 W新候选尚未执行；本轮无硬件/UAC/服务操作、联网、commit或push。编号见 `docs/gcu-monster-60-75-preflight-packages-2026-12-10.md`，报告见 `.tools/gcu-pf-production-deployment-20261210/result-report.md`。以下保留此前完整阶段记录。

## 当前进展：pf 审计信任边界收窄并复核完成（2026-12-10）

正式ceda处置回执写入后仍逐项重验46角色原件、固定审计脚本摘要和本run控制/恢复/采集反证；运行目录“旧快照+7项允许新增”的精确集合只在处置前Check/Record验证，不在后续历史读取重复锁定未来合法包。新增用例证明审计JSON声称`unexpectedAdditions=0`但目录实有未登记文件时仍拒绝，并证明处置后新增无关prepared包不会撤销历史放行。

Tests与CPU在.build/lpf离线Release均通过、0警告0错误；103个精确C#用例通过，包含g60/S4共存与pf两项边界。新版只文件Check仍exit0/eligible=true，全局History仍exit0/allowed=true/reasons=[]。生产继续使用.build/pf；未改正式回执、三指针或包，未部署现场、Prepare、运行候选、操作硬件/UAC/服务，也未commit/push。证据和本次尝试日志见.tools/gcu-launch-preflight-pf-20261210/result-report.md的后续核验附记及logs/audit-trust-boundary-verified-*/、logs/audit-trust-boundary-rebuilt-cpu-*/。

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

