# CPU 优先测算就绪证据与契约（2026-11-22）

## Blender 专用测温线程（离线实现，2026-11-26）

每轮完整采集现由一个普通优先级专用线程执行：启动前/后检查、周期测温、失败时发起Job终止与本轮清理保持串行；外层等待线程退出后才关闭DTS/EMI或写证据。同步可取消等待沿用50ms目标节拍，合并漏拍并保留检查期间新到期拍；100ms检查/样本年龄、85°C停止线和四预热三计分不变。新文本日志使用“等待返回”，原始字段和取消时空值语义保留。

新增10项离线用例；最终438/438（62项Blender），Tests/CpuCalibration两项Release构建均0警告/0错误。主线程复核源码/产物匹配，31份实机证据、7份旧产物和5份外围接口文件未变。任务独立审查已通过，最终整体复审进行中。该版本尚未实机验证，不能据模拟测试认定上次延迟已经修复；正式CPU扫描仍为Unavailable。

本轮仅运行工程内dotnet的离线构建/替身测试，未启动Blender、负载、硬件或管理员进程；未提交/推送。下一步准备并披露新版的一次完整实机验证，取得新的单次许可后再运行。[实施计划](superpowers/plans/2026-11-26-blender-dedicated-safety-worker.md) · [核验记录](../.tools/build-environment/logs/blender-dedicated-safety-worker-2026-11-26/controller/verification.json) · [最终审查](../.superpowers/sdd/2026-11-26-blender-dedicated-safety-worker/final-review.md)。

## Blender 测温等待策略离线评估（2026-11-26）

已完成源码、本地 .NET API 说明和独立审查。推荐候选是每轮由一个普通优先级专用线程同步执行完整 RunSuite，使用可取消的同步等待；启动前/后检查、测温、失败时发起 Job 终止和 finally 保持同一执行流。外层确认线程退出后才能关闭 DTS/EMI 或写证据。50ms 目标节拍的起点、漏拍合并及读取在途取消的验收已明确。

该方案可移除逐次测温对异步计时/续体恢复的依赖，但尚未实施或证明能改善本机延迟，也没有确定上次空档的底层原因。100ms/85°C、四轮预热/三轮计分不变，CPU 正式扫描仍为 Unavailable；本轮仅文件阅读与文档更新，没有运行程序、构建/测试、硬件或新实机采集。下一步是按此边界做离线实现和模拟测试，再准备另行授权的实机验证。[方案与验收](../.tools/blender/temperature-gap-investigation-2026-11-26/wait-strategy-review.md) · [独立审查](../.tools/blender/temperature-gap-investigation-2026-11-26/wait-strategy-independent-review.md)。

## Blender 等待记录版实机结果（2026-11-26）

本次获准管理员采集于北京时间01:12:34.420–01:21:58.314结束，约563.894秒；3轮预热完成，第4轮检查间隔超限停止，计分0，capture_incomplete、summary=null。温度11164/11164有效，首条54°C、最高60°C、末条35°C；所有受控Job活动进程记录为0，DTS关闭成功、EMI无关闭错误。许可已消费，没有自动重跑。

新增记录确认触发时实际间隔103.0994ms，其中等待开始到await返回为103.0112ms，当前DTS调用0.0296ms、样本年龄0.0304ms。长空档位于等待/续体恢复区间，不能据此区分定时器、线程池、GC或Windows调度。11164条时序与读数/文本对应，12份raw streams及manifest/log摘要一致，20项获准输入未变；独立复核通过，未发现需修正的问题；31份受保护原始证据核对未变。

100ms/85°C与七轮规则未改，正式CPU扫描仍为Unavailable。下一步先离线评估怎样让温控检查更及时地恢复，再确定最小改动；没有新的实机许可。[本次结果](../.tools/blender/results/blender-cpu-reference-234036ae1657419fb7cfd258e58cc87d/README.md) · [时序分解](../.tools/blender/results/blender-cpu-reference-234036ae1657419fb7cfd258e58cc87d/timing-analysis.json) · [授权与退出](../.tools/blender/results/launch-8a6c1db51a034858915030623d6bb452/README.md)。


## Blender 温控等待记录（离线实现，2026-11-26）

已补齐等待开始、await返回及实际安全判定now的单调时间记录，并按1起始温度索引关联原始读数。初始/启动后检查没有等待时字段为空；取消等待或供电失败未到达的阶段也为空。原始记录保存在manifest，文本日志在采集结束后显示对应序号、时间和时钟频率。await返回是续体观察时间，不代表定时器真实触发点。

新增5项离线用例，覆盖实际挂起后正常周期再等待130ms、快速DTS读取下100ms允许/101ms拒绝（含读取与判定开销）、失败记录及JSON/文本输出。完整离线套件428/428（52项Blender），Tests/CpuCalibration两项Release构建均0警告/0错误；任务与最终独立审查均通过。100ms/85°C规则、四轮预热/三轮计分不变，未运行新实机负载或硬件，正式CPU扫描仍为Unavailable。

这一步补齐诊断证据，尚未定位或修复上次实机延迟，也未完成七轮验证。新的实机运行仍需披露并单独授权。[实施计划](superpowers/plans/2026-11-26-blender-temperature-wait-timing.md) · [核验记录](../.tools/build-environment/logs/blender-temperature-wait-timing-2026-11-26/controller/verification.json) · [调查与记录说明](../.tools/blender/temperature-gap-investigation-2026-11-26/README.md)。

## 最新实机状态：测温间隔保护停止

本次获准管理员运行约6分24秒，完成2轮预热，第三轮因温控检查间隔超限停止；计分0，capture_incomplete、summary=null。5.2.0 LTS实际JSON已成功解析。7430/7430条温度样本有效，首条49°C、最高59°C；最后两次读取起点差130.311ms，末次调用0.030ms、读数36°C。精确判定now未单独留档，延迟来源尚未确定。受控Job活动进程数归零，DTS/EMI清理无错误；10份原始流及统计经两方复核一致，15项获准输入摘要未变。许可已消费，没有自动重跑。 现有100ms/85°C门槛未改，正式CPU扫描仍为Unavailable；先离线审查采样调度。见[本次核验](../.tools/blender/results/blender-cpu-reference-651f0ba8aac6417194505827ba9bdec2/README.md)。

以下保留此前阶段记录。

## Blender 短路径实机结果与版本兼容修复（2026-11-25）

本次获准的管理员运行于北京时间 23:17:47.473–23:20:56.615 完成，约 189.142 秒。三个 CPU 场景已渲染并返回真实 JSON，官方 CLI 退出 0；采集器因实际版本为 5.2.0 LTS 而拒绝结果并退出 1。完整预热接受 0、计分 0、summary=null；单次许可已消费，没有自动重跑。版本兼容的最小离线修复已完成，真实 JSON 回放通过，423/423 离线测试及两项零警告/错误构建通过；任务与整体独立复审均通过。

温度 3,669/3,669 有效，首条 40°C、最高 48°C；整轮 EMI 平均约 14.770 W（包含加载和内部预热，不是仅渲染功耗）。受控活动进程记录归零，DTS/EMI 关闭无报错；六份原始流和 manifest/log 摘要经两方复核一致。官方 CLI 每场景另有内部预热，因此七轮为 21 条场景结果加内部预热，实际耗时超过 10.5 分钟。正式 CPU 扫描仍为 Unavailable。

[本次结果与边界](../.tools/blender/results/blender-cpu-reference-2ac1527bae5a4fca85967db493a8e012/README.md) · [离线修复计划](superpowers/plans/2026-11-25-blender-lts-result-version.md)。工程为 WinUI 3/C# 性能测算伴随模块；src/ 为产品、tests/ 为离线测试、.tools/ 为工具和证据、docs/ 为设计计划。


## Blender 短运行目录修复（离线完成，2026-11-25）

运行、缓存和新结果统一使用工程内 `.tools/blender/`，新结果位于 `.tools/blender/results/`；校准项目仍在原 cpu-calibration 目录。旧包、历史日志和 `.tools/b52` 副本保留。只改变路径与相关断言，温控、四轮预热/三轮计分、重解析保护、固定包校验和证据写入规则不变。

已复制并逐字节核对 6,686 个文件、1,583,934,694 字节。112 个已知程序集依赖路径最长由 275 缩为 221 字符；整个包仍有 45 条其他路径至少 260、最长 306，不能据此保证完整渲染通过。离线测试 **422/422**（46 项 Blender 用例），两项 Release 构建均为 0 警告/0 错误；主线程核对源码/产物及 17 个受保护历史文件摘要一致，任务复审和最终整体复审均通过，未发现新增问题。

上述离线路径修复阶段未运行真实 Blender 或硬件。其后已执行一次新获准尝试，结果与许可状态见顶部。正式 CPU 扫描仍为 `Unavailable`。

[新运行目录](../.tools/blender/README.md) · [实施计划](superpowers/plans/2026-11-25-blender-short-runtime-path.md) · [验证](../.tools/build-environment/logs/blender-short-runtime-path-2026-11-25/controller/verification.json) · [下一次运行清单](../.tools/blender/short-path-run-disclosure-2026-11-25.md)

[最终独立复审](../.superpowers/sdd/2026-11-25-blender-short-runtime-path/final-review.md)

以下为此前阶段记录，当前代码与许可状态以上述说明为准。

## Blender 短路径版本检查通过（2026-11-25）

另行获准的一次普通权限 .tools/b52/blender.exe --version 于北京时间 22:41:30.777–22:41:31.587 完成，约 0.811 秒，退出 0，正常输出 Blender 5.2.0 LTS；stdout 1365 字节、stderr 为空，未超时或重跑。许可已消费，未提权、渲染或调用项目硬件采集器。

原深目录版本检查以 STATUS_NAME_TOO_LONG 失败；完整短副本 6,525 个文件、944,682,178 字节已逐文件核对一致，本次 EXE 摘要复核一致。两次记录的参数、工作目录和四个重定向环境变量相同；完整继承环境未入档。缩短目录后版本入口可启动，支持路径过深是该启动失败的原因；具体失败加载步骤及完整跑分尚未验证。独立复核未发现记录问题，见[结果与对照证据](../.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/results/startup-short-version-143f353b67e243eabf1f3ccf5073c6d2/README.md)。

下一步修正独立跑分工具的运行/缓存路径并做离线回归，再披露和申请新的完整实机运行。当前未改产品或校准器源码，未运行构建/测试、提交或推送；正式 CPU 扫描仍为 Unavailable。

## Blender 详细日志版实机尝试（首轮未返回结果，2026-11-25）

获准的一次管理员诊断于北京时间 22:24:37.700–22:24:57.196 完成，约 19.496 秒，退出 1。依赖准备成功，但 monster 首轮预热仍未收到 Benchmark JSON；完整预热/计分均为 0，summary=null。详细日志已保存实际路径和参数，stdout 为空、无 Blender 自身输出，原生退出码及根因仍未知。103/103 温度样本有效，首条 38°C、最高 42°C；受控活动进程数归零，DTS/EMI 清理无错误。

许可已消费，没有重跑；档位标签为用户提供的“办公”。原始文件与摘要独立复核一致，直接依赖文件离线检查未发现明显缺失；下一步建议普通权限 `blender.exe --version` 获取原生退出码，该检查随后已另行获准执行，结果与新检查状态见顶部。正式 CPU 扫描仍为 `Unavailable`。见[本次结果与日志](../.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/results/blender-cpu-reference-3616de77ca5f4de1b1f899b5bee63333/README.md)。本轮未改产品代码、构建或重跑离线测试。

## Blender 详细日志补充（离线完成，2026-11-25）

现有 benchmark 命令已追加 `--verbosity 3`，请求官方启动器把 Blender 自身输出写入每轮独立的 `stderr.txt`，JSON 仍单独保存。非零退出的模拟用例验证原文、文件大小/SHA-256、未完成状态和无成绩摘要；失败后不自动重跑。温控和七轮流程不变。

本轮离线测试 **421/421**（含 45 项 Blender 用例），两项 Release 构建均为 0 警告/0 错误；独立复审未发现问题。旧工具、DLL、两次实机 manifest 与执行标记共 9 项摘要不变，6 份原始流仍匹配旧 manifest。未启动真实 Blender、硬件采集或提权；此前启动失败的原因尚未查明，正式 CPU 扫描仍为 `Unavailable`。见[本轮验证](../.tools/build-environment/logs/blender-verbose-diagnostics-2026-11-25/controller/verification.json)、[独立复审](../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/verbose-diagnostics/independent-review.md)和[下一次运行清单](../.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/verbose-run-disclosure-2026-11-25.md)；其后该清单已获准执行一次，结果和当前许可状态见顶部。

执行偏差：子代理首次读取需求误用默认 PowerShell；命令仅请求读文件，系统附带写入未审计。已纠正并记录于[实施报告](../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/verbose-diagnostics/implementation-report.md)。

## Blender 修复后管理员尝试（首轮未返回结果，2026-11-25）

用户在新版清单披露后允许一次管理员运行及 Windows 可能的工程外系统记录，档位标签为“办公”（用户提供、未经独立验证）。北京时间 22:00:50.364–22:01:01.545 采集约 11.181 秒后退出 1；启动器通过准备阶段，Blender/三个场景均被识别为本地可用。

官方 CLI 在 monster 首轮预热报错 `Did not receive Benchmark JSON Data`，stdout 为空；完整预热 0、计分 0、summary=null。76/76 温度样本有效，第一条 51°C、最高 58°C，未触发 85°C 停止线；受控 Job 内活动进程数归零、DTS 关闭成功、EMI 无关闭异常。根因尚不明确，也未证明完成有效渲染。

原始日志和摘要已独立复核并保留。许可已消费，没有自动重跑；随后已完成详细日志机制核对与离线补充，当前状态见顶部。正式 CPU 扫描仍为 Unavailable。本轮未改源码或重跑构建/离线测试。见[本次结果与证据](../.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/results/blender-cpu-reference-58a9de200d8d40cca6372c80e31f036d/README.md)。

## Blender 启动缓存修复（离线完成，2026-11-25）

已修复启动器准备顺序：先校验工程内保存的 CLI 3.3.0 ZIP，再比对/复用 EXE 与配套文件；有效缓存不请求启动器 ZIP。损坏缓存或路径异常报错并保留，缺少 ZIP 才进入原官方 HTTPS 分支。Capture/Entry 的错误保留完整异常链和堆栈，并写入 manifest 与文本日志。后续官方 CLI 的 Blender/场景检查仍可能联网，旧 SSL 底层原因未查明。

新增 7 项回归均有修复前失败、修复后通过的记录；主线程最终完整离线套件为 421/421（含 45 项 Blender 用例），CpuCalibration 与 Tests 两项 Release 构建均为 0 警告/0 错误。独立复审未发现 Critical/Important 问题；一项目录占位测试的异常断言改进记为后续待办，不影响当前实现。该离线修复阶段未联网、启动 Blender、提权或访问硬件；其后管理员尝试见顶部，单次实机许可已消费，正式 CPU 扫描仍为 Unavailable。 [验证记录](../.tools/build-environment/logs/blender-cache-repair-2026-11-25/controller/verification.json) · [下次运行清单](../.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/retry-run-disclosure-2026-11-25.md)。

## 首次 Blender 管理员尝试（连接失败，2026-11-25）

用户已明确允许一次管理员跑分及可能的 Windows 系统记录，档位标签为“办公”（用户提供，未经独立验证）。本次于北京时间 2026-11-25 21:32:08–21:32:09 启动并退出 1：CPU 身份与交流供电检查完成，但在重新下载官方启动器 ZIP 时出现 SSL 连接错误，尚未启动 launcher/Blender 子进程、打开 DTS/EMI 或运行负载。预热和计分均为 0，结果为 capture_incomplete、summary=null；这次许可已消费，没有自动重跑。 见[本次结果](../.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/results/blender-cpu-reference-2da4185d6a7643d4a8173fefe0660bfb/README.md)。

## Blender 依赖准备完成（2026-11-25）

此前普通权限依赖准备已完成：CLI 3.3.0 已识别 Blender 5.2.0 和 monster/junkshop/classroom 三个固定场景。四个压缩包均匹配官方大小/SHA-256；Blender 的 6,525 个解压文件已逐项比对，配套脚本 3.1.2 已下载。三个场景已使用获准的 Windows tar.exe 完成解压，共 135 个文件、610,904,619 字节，条目类型、路径和长度与归档清单一致；官方启动器退出 0，确认三个场景均在本地可用，没有重新下载。该依赖准备阶段没有运行 Blender 渲染、读取硬件或提权；后续管理员尝试见顶部，正式 CPU 扫描仍为 `Unavailable`。 见[准备记录](../.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/preparation/prepare-2026-11-25T12-41-57-126Z-85df8f6b/README.md)。

## 最新两次持续采集与 Blender 参考基准设计（2026-11-25）

用户指定采用的两份最新 `cpu-sustained-capture` 记录均完整完成 10 个预热窗和 3 个计分窗，最高温度均为 68°C。第一份三窗吞吐率均值为 `150,860.57` 次摘要/秒，窗间范围约为均值的 2.09%；第二份均值为 `145,384.98` 次摘要/秒，窗间范围约为均值的 3.91%，第二份比第一份低约 3.63%。较早约 19% 的数据按用户说明属于办公模式，已排除出当前基线。两份新日志未记录性能档位，因此不能证明档位一致；文件和摘要见[校准工具目录说明](../.tools/main-measurement-2026-11-20/cpu-calibration/README.md)。

用户已批准 [Blender Open Data CPU 参考基准设计](superpowers/specs/2026-11-25-blender-cpu-reference-benchmark-design.md)；实施计划见[计划](superpowers/plans/2026-11-25-blender-cpu-reference-benchmark.md)。独立校准 CLI 入口与审阅证据写入已实现：只接受精确参数，在 launcher 初始化/下载和任何子进程前检查工程缓存根及重定向 `LOCALAPPDATA/blender-benchmark-launcher/blender-versions` 的重解析链；结果写入工程内独占目录，manifest 保留固定 launcher `launcherUrl`、主机/工具/传感器/场景及 raw stream 校验信息。用户档位标签注明为未独立验证；缺少必需 raw stream 或证据写入失败时不保留最终摘要。该入口使用固定版本的 Cycles CPU 场景作独立参照，保留官方场景分数，不换算成 SHA-256 吞吐率，也不接入正式测算。修复后已完成一次获准管理员尝试：依赖准备成功，但首轮预热没有收到 Blender 结果；5.2.0 CLI 的实际 JSON 形状仍待取得有效输出后核实。此方案不解除 CPU 正式扫描 `Unavailable`。详见[校准工具说明](../.tools/main-measurement-2026-11-20/cpu-calibration/README.md)。

最后一轮独立复审确认上述缓存检查和固定 launcher 来源字段均已补齐，无新问题。两项 Release 构建为 0 警告/0 错误；最终完整离线测试 **414/414**（38 项 Blender 用例）通过，证据见[验证记录](../.tools/build-environment/logs/blender-cpu-reference-2026-11-25/controller-final-delivery/verification.json)。这不能验证真实 Windows 下载/进程行为或 Blender 5.2.0 JSON；首次真实尝试已另获许可并在下载阶段中止，新一次尝试仍需重新授权。

DTS 温度采集通过现有只读 PawnIO 路径读取 MSR `0x1A2`（温度目标）和 `0x1B1`（封装热状态）；禁止 MSR 写入或控制，也禁止 PL/EC 操作、官方服务控制、切换性能档位、登录或上传。批准设计/计划不等于真实运行授权。每次真实运行前，必须先告知用户 UAC 中的完整程序路径、CLI/Blender 工具路径、参数、输入、缓存/结果/日志位置、管理员权限、已知工作区外写入和这两项确切只读 MSR 读取，再取得本次单独明确授权。

## 持续测量评估器（离线，2026-11-25）

持续测量规则已由纯离线评估器实现，见 [`CpuSustainedMeasurement`](../src/PerformanceTuner.Core/CpuSustainedMeasurement.cs)、[设计](superpowers/specs/2026-11-25-cpu-sustained-measurement-design.md)和[实施计划](superpowers/plans/2026-11-25-cpu-sustained-measurement.md)。评估器要求 4–10 个连续 30 秒预热窗，最后 3 窗的封装平均功耗与平均温度稳定；之后检查 3 个连续 30 秒计分窗的成绩、功耗与平均温度波动。初始阈值为功耗 `max(2 W, 平均值的 5%)`、成绩 5%、温度范围 2°C，任一窗最高温度达到 85°C 返回安全停止，不发布摘要。

本轮通过 7 个合成数据聚焦用例、完整离线套件 367/367 和 0 警告/0 错误构建；没有运行真实持续负载，因此这些初始阈值仍未按本机校准，离线通过不能证明长期性能或热稳定性。评估器没有接入生产流程，现有约 1 秒短测入口与 UI 不变。CPU 控制、恢复和正式频率字段仍未就绪，正式 CPU 扫描继续为 `Unavailable`。

## 持续负载原始窗口采集入口（实现与首轮/中止复测历史，2026-11-25）

独立校准工具已新增 `--capture-sustained-cpu`。它复用本机已验证的 `cpu-sha256-64k-v1` 负载、DTS 温度和 EMI CPU 封装能耗读取，采集 10 个目标 30 秒预热窗与 3 个目标 30 秒计分窗。输出保存每窗真实时间边界、已完成摘要数、温度调用记录/最高温度，以及 EMI 能量与设备时间的原始起止帧。本地窗口计时在起始 EMI 读取完成后开始、结束 EMI 读取开始前结束；EMI 帧各自保留调用边界，因此两种窗口并非原子同界。窗口可以长于 30 秒目标，因为只能在完整负载批次结束后停止；结果仍保留实际时长。

入口不调用 `CpuSustainedMeasurement`，不生成稳定性或成绩通过结论，不改变评估器要求的精确 30 秒规则，也不接入产品扫描或 UI。只有完整采满 13 窗且清理无错才标记采集完成；任何准入、安全、取消、传感器或 EMI 错误都会保留已有数据并标记不完整。使用既有的已验证主机、交流供电、DTS 目标 100°C、开始不高于 80°C、85°C 停止线和 100 ms 检查/批次限制。该停止线是合作式的，不能保证观察到 85°C 时温度没有继续上升。

Release 工具构建 0 警告/0 错误，完整合成数据离线测试 375/375。之后用户另行批准的一次管理员持续采集已完成，13/13 窗完整、无错误、最高温度 56°C。预热末三窗功耗与平均温度的波动低于暂定范围；三个计分窗的吞吐率波动约 19.03%，超过暂定 5% 成绩判据，原因尚未查明。采集器未调用评估器，明确记录 `StabilityAssessment=not_assessed`、`ProductReady=false`；单次运行不能证明跨次重复性，也不能完成最终阈值校准。正式 CPU 测算、平均频率字段、控制和恢复仍未就绪，CPU 正式扫描继续为 `Unavailable`。原始文件与分析见[采集分析](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-sustained-capture-analysis-2026-11-25.md)；工具、设计和计划见[独立工具说明](../.tools/main-measurement-2026-11-20/cpu-calibration/README.md)、[设计](superpowers/specs/2026-11-25-cpu-sustained-capture-design.md)和[实施计划](superpowers/plans/2026-11-25-cpu-sustained-capture.md)。

## CPU 只读测量主线现状（2026-11-24）

- 现有独立 CPU 短测诊断通过 [EmiCpuPowerReader](../src/PerformanceTuner.App/EmiCpuPowerReader.cs) 读取 EMI V2 的 CPU 封装能耗，并由单独的温度诊断检查 DTS；这条路径只生成诊断记录，不写 CPU 参数、不作为正式测算结果。`BenchmarkTelemetrySampler` 已有 CPU/GPU 功耗窗口对齐逻辑和离线用例，但目前没有接入生产启动流程。
- 主窗口仍注入 `UnavailableHardwareSession`、`UnavailableBenchmarkRunner`、`UnavailableRecoveryMonitor`、`UnavailableOfficialOffsetSession` 和空可信存储。正式 `RunController` 需要受验证的控制/回读/恢复能力，并要求 CPU、GPU 两个测量计划；这些生产门禁没有因诊断能力存在而解除。
- 2026-11-22 的 APERF/MPERF 只读样本中，12 个逻辑处理器两轮 MPERF 调用起点的间隔为 492.297–616.149 ms；处理器间不一致。第二轮 APERF 调用起点跨度为 124.4824 ms，处理器 2 到 3 的相邻调用间隔为 109.78 ms，原因未知。2026-11-24 用户另行批准的一次只读重采样确认 `CounterSweepTiming` 已序列化到真实 JSON：第一轮 APERF 起点/MPERF 终点跨度为 27.1166/27.0246 ms，第二轮为 0.6483/0.6400 ms；从原始时间戳独立复算一致。两次各自的 APERF 窗口长度保守范围分别为 492.3182–616.1562 ms 与 501.7088–528.2170 ms；APERF/MPERF 全部 24 个处理器窗口的保守共同覆盖分别约 491.6558 ms 与 501.0557 ms。共同覆盖是边界上的交集，不是该交集内采得的计数增量。两份样本的跨度差异原因未知，后台活动未测量；因此只能作为描述性边界，不能定义频率窗口通过阈值或计算共同窗口频率。按已选决策继续保存逐逻辑处理器原始值和时间边界，不合成 `ActualAverageClockMHz`；正式候选资格当前要求该字段为正值，因此这些原始样本不能生成正式推荐。详见[跟进采样复核](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-followup-analysis-2026-11-24.md)和[两份窗口离线比较](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-window-comparison-2026-11-24.md)。
- 2026-11-24 已在独立能力探针中加入 `CounterSweepTiming`：分别记录第一、第二轮 APERF 调用起点跨度和 MPERF 调用终点跨度，单位为毫秒；所需边界不完整时对应字段为空。纯替身离线套件为 42/42，通过普通间隔、注入长暂停、不完整边界、不同 APERF 起点与 MPERF 终点跨度及命令 JSON 序列化用例。后续另行获批的实机采样没有改变采样行为：不设 skew 阈值、不因长间隔拒绝采集、不计算平均频率，也不解除生产 `Unavailable` 门禁。PawnIO 2.2.0 固定源码显示同一 VM handle 的解释器执行受 `FAST_MUTEX` 串行化，SDK 没有公开线程安全保证；因此同一 handle 并行提交不会并行运行 MSR 读取，暂不采用。多 handle/module 的实际并发未验证。Intel 手册规定的 APERF/MPERF–TSC 参考关系已核实；CPU 字段聚合基线现已批准，但现有产品窗口、共同窗口计数、重复性/稳态/温度策略，以及功耗控制、读回和冲突安全恢复证据仍未具备。相关边界见[频率参考审查](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-frequency-reference-review-2026-11-24.md)、[分阶段测量设计](superpowers/specs/2026-11-22-cpu-first-staged-measurement-design.md)、[频率与控制证据设计](superpowers/specs/2026-11-22-cpu-frequency-and-control-evidence-design.md)、[PawnIO 并发审查](../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-concurrency-review-2026-11-24.md)、[实施计划](superpowers/plans/2026-11-24-aperf-mperf-window-quality.md)及[主要测算流程](main-measurement-workflow-2026-11-20.md)。
- 多 PawnIO handle 的离线评估重算历史 12 处理器样本：48 次 MSR 调用平均约 0.0065 ms、最长约 0.0258 ms；两份顺序采样的第二轮 APERF 起点跨度分别为 124.4824 ms 和 0.6483 ms，原因未知。并行原型需每处理器独立 Open/Load/Close、专用固定线程、同步取消与全量清理；独立诊断只需保留原始计数；正式产品需要同窗聚合，但多句柄不能保证计数对齐计分端点，暂不实现并行原型。详见[多 handle 可行性评估](../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-multi-handle-feasibility-2026-11-24.md)。

设计批准状态（2026-11-22）：用户认可 CPU 优先的开发顺序、最终 CPU/GPU 数据必须在同一轮测量，并确认任何新增 CPU 扫描阶段结果只用于内部验证，不增加 CPU-only 扫描/推荐页面。现有独立 CPU 短测诊断页保持原样。2026-11-22 已完成一次限定只读能力核查和后续离线设计：用户选择保留逐逻辑处理器 APERF/MPERF 原始计数与各自时间边界，暂不汇总频率。`ActualAverageClockMHz` 暂空；生产控制和正式 CPU 测算仍不可用。以上历史设计批准状态由本页的 2026-11-24 现状节补充。

### APERF/MPERF 频率参考语义复核（2026-11-24）

- **TSC 参考语义已由 Intel 手册确认。** CPUID.06H:ECX[0] 描述 IA32_APERF/IA32_MPERF 相对 TSC 频率提供处理器已交付性能反馈；Intel 对 OS-visible C0 的有效频率关系为 `ΔAPERF / ΔMPERF × TSC frequency`。CPUID.15H 的 `806.4 MHz` 是 TSC 标度，不是瞬时核心频率，但可作为该比值的参考。CPUID.16H 的规格频率不与其他处理器计数器准确相关，手册明确限制其用途，因此不应用作换算输入，也不需要为此另行读取。两份保存的 JSON 都包含 CPUID.06H 能力位、完整 CPUID.15H 字段和每个逻辑处理器的两组计数；架构参考输入已有离线证据。详细核对见[频率参考审查](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-frequency-reference-review-2026-11-24.md)。
- **这只支持逐逻辑处理器各自窗口的频率候选。** 每处理器 APERF/MPERF 调用按序进行，起止窗口不完全相同；处理器之间的窗口也不统一。两份样本的 24 窗口保守交集分别为 491.6558 ms 和 501.0557 ms，但计数未在交集两端读取。这个交集不能产生共同区间的计数比值，也不构成全 CPU 单一平均值。
- **CPU 聚合口径已明确，实际采样证据仍缺。** 已批准规则要求工作负载明确声明处理器集合，对全体处理器的同窗计数增量按 `ΔMPERF` 加权；任何处理器缺样、重复或窗口不同，整体值留空。当前只有两次无受控负载样本，没有后台活动记录，也没有在共同窗口端点采得的计数增量，不能填入 `ActualAverageClockMHz`。GPU 数据源时段含义、完整窗口覆盖和报告证据追溯仍待核实，重复性与稳态门槛也未定义。
- **同窗计数采集可行性与来源审查（2026-11-25）。** 当前能力探针逐处理器顺序读取 APERF/MPERF，计分窗口另由短测批次起止定义；默认 `Parallel.For` worker 也没有固定到明确逻辑处理器。PawnIO/`RDMSR` 分别读取单个 MSR；`KeIpiGenericCall` 可同步广播回调但没有跨核硬件锁存保证。PerfLib V2 `Processor Information` 虽有逐 CPU 原始字段和样本级时间戳，但微软只定义 `% Processor Performance` 的通用 `PERF_AVERAGE_BULK` 计数/基值区间公式，没有 APERF/MPERF 硬件映射或 `scoreStart`/`scoreEnd` 对齐保证。故已审阅的软件接口都不能证明严格共同端点；`ActualAverageClockMHz` 继续留空，不加时差容忍或插值。若要继续实现字段，应找到具备硬件端点保证的新来源，或另行修订字段语义并批准读取时差模型。详见[同窗可行性评估](superpowers/specs/2026-11-25-aperf-mperf-common-window-feasibility.md)、[候选来源审查](superpowers/specs/2026-11-25-aperf-mperf-source-audit.md)和[计分边界采集设计](superpowers/specs/2026-11-25-aperf-mperf-boundary-capture-design.md)。
- **扩展来源排查仍无严格采集来源（2026-11-25）。** 额外核对 Intel PMT Watcher、SoC Watch、VTune CPU Frequency、可写清零 APERF/MPERF、PMU 全局冻结、Linux `perf_event_open` MSR 事件组，以及工作区已有 51 份 ACPI 反编译文本。PMT 明确不保证遥测样本同时更新或全局冻结，也没有本机 APERF/MPERF 映射；SoC Watch 报告由 APERF/MPERF 得出的 actual average frequency，但文档未给出精确读数边界或跨核同步保证，其 CPU P-state 驻留数据采用采样；VTune 以 `clockcycles` 事件采样并计算样点间平均值，二者都不保证样本与计分端点重合；PMU 全局冻结不控制 APERF/MPERF，独立写零会产生逐处理器边界且属于寄存器写入；Linux 事件组只在单个 CPU 上共同调度；已保存 DSL 中未出现 APERF/MPERF/APMT/PMT 标识符（固件候选集仍可能不完整）。没有发现满足全体处理器、同一硬件端点和计分起止点重合的来源，严格契约继续保留，`ActualAverageClockMHz=null`。本轮只读工程与公开资料，未写寄存器、构建或运行探针。详见[扩展来源审查](../docs/superpowers/specs/2026-11-25-aperf-mperf-source-audit.md)及[BIOS 离线目录说明](../bios/README.md)。
- **SoC Watch / VTune 采样区间语义补查（2026-11-25）。** SoC Watch `hw-cpu-pstate` 的采样驻留数据与 APERF/MPERF 得出的 `Actual Avg` 是不同指标；后者按活动 C0 时间统计，发布说明称报告按逻辑线程提供频率，但公开资料未证明它每线程读取的确切端点、同步方式或与应用 `scoreStart` / `scoreEnd` 的对齐。SoC Watch 通过目标程序启动/退出和采集延时控制的是工具采集区间。VTune `CPU Frequency` 是相邻 `clockcycles` 事件样本间的逐逻辑处理器平均频率；采集控制 API、可调采样间隔及 Frame 标记都不保证计分端点取数，且文档没有最大墙钟采样间隔或计分窗口误差上界。两者可另行形成工具区间/样本区间诊断指标，但不能代替现有严格字段。`ActualAverageClockMHz` 继续留空，不添加未经批准的容差或插值。详见[工具采样区间语义复核](superpowers/specs/2026-11-25-aperf-mperf-sampled-interval-semantics.md)。
- **独立诊断记录格式已设计（2026-11-25）。** 新格式将计分窗口、工具报告的采集窗口、逐逻辑处理器观测和时间时钟来源分开保存；端点或跨时钟映射未知时明确记为 `null` / `unknown`，并保留原始文件摘要。它只是离线设计，没有实现采集器、校验器或产品字段，也没有运行工具。详见[记录格式设计](superpowers/specs/2026-11-25-aperf-mperf-diagnostic-record-format.md)。
- **SoC Watch 报告结构单次试采已准备（2026-11-25）。** 计划只采集 10 秒 `hw-cpu-pstate` 摘要、不启动测试负载，查看逐逻辑处理器 `Actual Avg`、原始计数和时间字段是否导出；输出规划在 D 盘工程目录唯一尝试文件夹。Intel 指南要求管理员权限加载设备驱动，故实际运行前需先确认工具完整路径/版本、明确披露驱动影响和输出路径并重新取得本次授权；尚未查询安装状态或启动工具。详见[试采计划](superpowers/plans/2026-11-25-socwatch-report-shape-trial.md)。
- [CPU 纯计算器](../src/PerformanceTuner.Core/ActualClockAggregation.cs)已按[字段契约](superpowers/specs/2026-11-24-actual-average-clock-contract-design.md)和[实施计划](superpowers/plans/2026-11-24-actual-average-clock-aggregation.md)离线实现：工作负载声明集合 `S`，每个成员必须恰好提供一对起止点与已验证计分窗口完全一致的增量。公式为 `TSC_MHz × ΣΔAPERF_i / ΣΔMPERF_i`；缺项、重复、多余、无效或错窗时，整个结果为 `null`，不插值。它未接入生产采样、runner 或报告。正式测算仍另需受支持的功耗档位、写后读回、冲突安全恢复、温度策略及工作负载规则。

## EC 候选返回值判据离线收敛（2026-11-23）

已确认 `METHOD_BUFFERED` 失败时可保留请求地址，而驱动公共路径仍可能报告成功和四字节。后续独立诊断应同时检查完整无符号 DWORD 在 0–255，再记录候选字节；不先截低八位。固定驱动路径下，这能排除已发现的未复制/仅一字节覆盖形态，支持到达 ACPI 响应检查后的复制路径。未通过仅表示无法确认；合法单字节响应也可能被拒绝，不能据此断言 ACPI 失败。

另一工作区的 2026-11-09 历史 DSDT 已只读核对，ECRR 正常返回八位 MM08；当前 namespace、DataLength、EC/瓦数映射和 CPU 实际限制仍未验证。3,840 项纯内存组合与推导相符，另补全新旧驱动 helper 的精确范围解码；不是实机或产品测试。

本轮只保存研究证据和文档，没有改读取器/产品代码、重新读取硬件或运行负载。下一步为独立诊断器的最小离线修正与替身验证，随后才准备新的明确实机范围。正式控制仍为 `Unavailable`。[诊断判据、边界和后续步骤](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-response-criteria-2026-11-23.md)

以下为此前执行和准备阶段历史。

## 单次 EC 尝试因驱动文件不匹配而停止（2026-11-23）

用户确认提权后原启动已经退出，入口只调用一次、退出 1。北京时间 22:31:41.231–22:31:41.454，结果为 `rejected/driver_identity_mismatch`；唯一失败条件为系统路径中的驱动文件哈希与固定安装目录副本不符。两份文件的 Catalog 签名均有效，但代码段也不同，不能把它解释为单纯签名包装差异或驱动损坏。

`open=null`、`samples=[]`、`close=null`，源码在设备打开前拒绝，因此没有取得 EC 数值、没有自有句柄需要关闭。服务缓存 80/80/165 仍不能补作本次硬件证据。失败尝试已保存，不自动重试；生产控制保持 `Unavailable`。[本次分析与来源](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-analysis-2026-11-23.json)

随后已对新旧驱动共 14 个函数范围作完整静态解码，并核对 Microsoft WDF API 索引。两者的读失败分支都可进入固定以状态 0 完成的公共路径，报告长度来自调用者的 OutputBufferLength。因此现有“成功且 returnedBytes=4”只说明传输层结果，不能确立 ECRR 成功或复制了四字节有效值。先前所谓“16 位返回值”实际被代码用于复制长度，也不能当 EC 值。当前不直接更换驱动摘要或安排重读；需先设计可靠的读成功判据。旧 17/17 替身检查不覆盖真实驱动的这一行为。[完成路径静态证据](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/installed-driver-completion-audit-2026-11-23.json)

以下为启动等待及准备阶段历史，当前结果以上节为准。

## 单次 EC 读取已授权，等待原启动返回（2026-11-23）

用户已批准固定三地址读取及驱动身份核对，原启动会话 `98687` 已提交。22:26:53 的限定进程核对发现原包装器和同启动时刻出现的 Windows `consent.exe`，未发现独立读取子进程；可能等待提权确认，但窗口状态尚未核实。当时执行记录为空、读取结果不存在，不能判断硬件调用是否发生，也没有可用于比较的 EC 数值。

继续跟踪同一启动，不重新执行或删除尝试标记；用户的权限窗口状态答复待收取。正式控制保持 `Unavailable`。[启动等待记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-launch-pending-2026-11-23.json)。以下为准备阶段历史，当前授权状态以本节为准。

## 独立 EC 读回已准备，实际读取待许可（2026-11-23）

准备了 `Probe-CpuPlEc.ps1 -ReadOnly`：核对已有驱动身份后，使用固定读 IOCTL，依次对 `0x783/0x784/0x785` 各读取一次，保留完整原值、成功状态、长度、时间和关闭结果。失败后停止并保留部分证据；结果文件独占创建，不自动重试。仅在调用成功且返回 4 字节时取低字节，字节不自动转换为瓦数。

17/17 项离线检查已通过，没有执行新宿主查询或真实 EC 调用；现有产品和 Dev 读取器未改。拟议范围不包含 MQTT、PawnIO/MSR、调参或负载。后续一次快照只能证明该路径返回的 EC 数据，不能单独验证 CPU 实际限制、1 W 步进、最大瞬时功耗或安全恢复；正式控制仍不可用。[具体方案](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-readback-plan-2026-11-23.md)

两项独立静态审查未发现明确阻断；4 字节仍是需要在运行时满足的接受条件，未把它描述为已完整证明的驱动完成长度。[离线准备验证](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ec-preparation-verification-2026-11-23.json)

## CPU PL 服务范围已采集（2026-11-23）

已获批并完成一次单次 GETSTATUS，入口退出 0，状态 `completed/cached_status_received`，认证/握手完成且帧非 retained。北京时间 21:52:45.592 接收的官方服务状态为 Gaming（游戏），三档 ProfileIndex 均为 0；本次当前档案数值如下，显示单位 W：

| 项目 | 当前服务设置 | 服务下限 | 服务上限 |
| --- | ---: | ---: | ---: |
| PL1 | 80 | 10 | 80 |
| PL2 | 80 | 10 | 80 |
| PL4 | 165 | 10 | 165 |

这确认了当前服务公布的范围，不证明 CPU 已施加相应限制、支持 1 W 步进、其他模式值相同或 SKU/项目编号。`hardwareVerified=false`、`writable=false`；独立 EC/CPU 读回、单位映射、写入和安全恢复仍待验证，正式控制保持 `Unavailable`。

本次只执行所批状态查询及必要前置核对；没有直接读取 EC/MSR、修改参数、切档或运行负载。许可已用完，不自动再采集。原始记录 SHA256 为 `45CD068E39C0A9F8316B37D1F9455AB1AF84943A6CE9B29BD5D43732A6DC7D63`；[分析与原始来源](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-status-analysis-2026-11-23.json)。53/53 是准备阶段工具测试，本次未重跑测试或构建。

以下为准备阶段和此前调查历史，当前采集状态以上节为准。

## CPU PL 单次服务状态读取准备（2026-11-23）

现有记录没有 CPU PL 实时服务字段。本轮准备复用单次 GETSTATUS，读取当前模式、三档索引、PL1/PL2/PL4 档案值及六个上下限，并保留接收时间与握手状态。这一步用于确定服务给界面的范围；服务缓存不证明硬件当前限制、支持步进或瓦数换算。

入口显式要求 `-ReadOnly`，采用固定来源及身份检查、一次查询和新结果文件独占创建；不会直接读 EC/MSR、切档、改参数或启动负载。实际运行尚未授权或执行。普通 EC 读取组件虽检查返回状态/长度，但其当前地址白名单未扩展，EC 同址读回及 CPU 实际限制仍需后续独立验证。正式 CPU 控制维持 `Unavailable`。

[具体范围与待执行命令](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-status-probe-plan-2026-11-23.md)

工具离线验证 53/53 通过，产品构建/回归未重跑。另从固定服务 MethodDef 独立核对：`GetSku` 取 EC `0x7D3` 高半字节，`GetBiosProjctID` 取 `0x74C` 低半字节并转换编号；这只明确静态来源，未取得本机原始字节，也未扩大本次 GETSTATUS 范围。[准备与验证记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-status-readback-preparation-2026-11-23.json)

## 官方 PL 下限分支与配置表读取（2026-11-23）

- PL1/PL2/PL4 的六个范围字段通过 `MyRamFan1p5 → FanViewModel → MinValue/MaxValue` 绑定到三个滑块；服务状态上限来自 `_SmartApcTable`，下限来自三个 `CpuPL…Minimum` 字段，模板 `PL1(0-200)` 不是本机实际范围。
- 下限已定位：构造器先把三项设为 10；`LoadProfileAll` 随后调用 `RefreshCpuPLMinimumValue`，当 `GetSku()==3` 且 `GetBiosProjctID()==1` 时三项改为 30，否则为 10。界面以 W 显示，但本轮没有读取本机编号，未确定实际分支或硬件接受范围。
- 上限表按 `ApUseFlag` 选择驱动表或注册表缓存；另有 `DebugMode==1` 的 120/120/165 条件覆盖。驱动表从键 0–11 逐项取返回首字节，顺序结构的前三字段为 PL1/PL2/PL4。`GetSMAPCTable` 的已核主路径只调用 `GetTableByDriver`；存在其他命名读取方法不代表会使用它们。
- 表查询经 `\\.\ACPIDriver` 的 IOCTL `0x9C40A500` 发送 `[0xBB,key]`，驱动转为 ACPI `SMRW`。这与 PL 写入的 `0x9C40A48C/ECRW` 是不同路径。读失败只记日志，预填 `FFFFFFFF` 仍可向上传递，返回字节数不校验；上层对表中 255 值的清零也不是读取成功证明。GCU 输入声明 2 字节而驱动复制 4 字节的含义仍缺固件实现，不能据此断言实机失败。
- 步进仍未确认：系统 `Windows.UI.Xaml.winmd` 的 `ISlider` 方法顺序将 `put_StepFrequency` 放在 ABI 槽 9，与官方 `StepValue` 回调传入的接口字典和参数 9 相符；分发 helper 未进一步解析，不能据此认定实际步进值。模板及已核绑定没有明确 PL 赋值，对 setter RVA `0x17E9290` 的直接 E8/E9 引用扫描为 0，不排除间接绑定。整数请求不能单独证明 1 W 硬件步进。
- 已复核 11 个服务方法恢复字节、完整 IL/分支、构造器和刷新赋值，以及驱动分发/SMRW 函数范围。只做静态文件分析，未运行官方代码、查询服务/注册表或硬件、改产品代码、构建或运行产品测试；正式 CPU 功耗控制保持 `Unavailable`。
- [下限分支复核](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-minimum-refresh-verified-2026-11-23.json) · [上限表来源与失败处理](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-smart-apc-source-followup-2026-11-23.json) · [步进接口与当前边界](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-step-abi-followup-2026-11-23.json)。旧下限审计中的来源匹配标志与其哈希字段相矛盾，已保留并由新复核更正；当前副本与既有持久化恢复证据匹配，不推断二进制发生变化。
- 之前的符号勘误仍有效：`0xB6B020` 对应 PDB 名称 `__imp__#16904`，旧记录 `__imp__#18478` 有误；数字不是已解析的 DLL 导出序号，helper 返回文本仍未知。当前剩余关键项是实际范围/步进、瓦数换算、完整请求收件、可靠写入回读及冲突安全恢复。

以下保留此前调查过程；PL 范围、下限分支与符号解释以本节为准。

## 2026-11-22 离线频率与功耗控制设计

- Intel 定义 APERF/MPERF 为逐逻辑处理器反馈，且只在 C0 计数；2026-11-22 保存样本中，各逻辑处理器两轮 MPERF 调用起点间隔为 492.297–616.149 ms，彼此不一致。这一差值不是精确计数时长。本阶段保留原始计数、状态/数量和调用时间边界，不把逐处理器比值或累加计数汇总为正式平均频率。CPUID.15H 得出的 806.4 MHz 是 TSC 标度，不是核心频率。用户已选择此“暂不汇总”口径。详见 [频率与控制证据设计](superpowers/specs/2026-11-22-cpu-frequency-and-control-evidence-design.md)。
- 只读解码得 `0x606` 功率单位为 1/8 W；当前 `0x610` 的 PL1/PL2 编码各为 120 W、均启用、锁位清零；`0x614` 的热设计功率字段为 45 W，最小/最大功率字段在本次读取中为零。它们不能证明本机支持哪些控制值或安全范围，也不是实际功耗读数。
- 现有硬件写契约要求预期状态和 lease 在写入边界原子核对。分离的 MSR 读写调用无法证明对 OEM/其他控制者的原子冲突保护；恢复还要求回读及独立恢复监护。保持默认硬件适配器不可用，不新增写入口或 CPU 扫描实现。

## 官方 GCU CPU PL1/PL2/PL4 静态调查（2026-11-22）

- 已将 ControlCenter3 应用包（373 个文件）和 `C:\Program Files\OEM\机械革命电竞控制台` 安装目录（266 个文件）复制到 `.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/`。安装目录副本本轮逐文件 SHA256 核对 266/266 匹配；应用包 373/373 匹配为复制时核验记录，原路径当前不可重新读取。官方程序/服务均未启动。
- 性能页 XBF 可确认 `slider_CpuPL1/2/4`、W 显示单位和连接编号 58、59、60；静态解码已将三个滑块分支追到 `CheckIntelPLStatus`，并看到构造含 `Action`、`PL1`、`PL2`、`PL4` 的请求后调用五参数 `System.Action.Invoke`。匹配 PDB 确认页面字段 `FanControlTopic` 位于 `this+0x68`，类型为 `System::String` 引用；页面构造函数将静态字符串对象 `Fan/Control` 赋给该字段。后续 binder 名称、接收类和参数签名与 `FanViewModel.SendTopicToServer(String,Object,Boolean)` 相符。sender 将同一主题、请求对象和 `false` 传入 `0x16B90E0`；下游消息对象包含类型码 3、固定值 2、包标识符、topic、payload 和 retain 布尔值，字段组合与 MQTT PUBLISH QoS 2 相符，但最终序列化、网络发送和服务端收件未证实。sender 状态机还包含 `FanViewModel+0x530` pending holder 和延迟重派发路径；binder 未执行，不能当作已观察到的运行时队列行为。早期 PDB 只显示规范泛型占位；后续 PDB 地址与闭实例核对将 PL 请求四字段确定为 `String`，并把 Action 构造对象映射到 boxed `RamFanMode1p5`，其值 9 对应 `SET_OPERATING_MODE_DETAIL`。PDB 符号 `__imp__#16904`（RVA `0xB6B020`） 的 helper 实现和确切返回文本、最终序列化与服务端收件仍未确认。控件范围和步进也未知。控件模板的 `PL1(0-200)` 不能当成经验证的硬件限制。
- 服务 `LoadProfileAll` 会把 PL1/PL2/PL4 配置整数转成 `byte` 写入 SMAPC 结构。进一步恢复的方法体显示，交流供电刷新路径和 `SetPL124Tau` 均按 PL1/PL2/PL4 顺序调用三个 setter，最终分别将 8 位值送给 `MyECIO.MyEcCtrl::Write` 的 EC 地址 `0x783`、`0x784`、`0x785`。其下游使用 `\\.\ACPIDriver` 的写 IOCTL `0x9C40A48C`。随附的旧安装副本和当前系统 `UWACPIDriver.sys` 均已静态解码：写处理器把第二个 4 字节 ACPI 整数参数的最低字节初始化；当前 DSDT 的 `ECRW→MMRW` 路径再以 `Arg3 & 0xFF` 写入 8 位 `APL1/APL2/APL4`，所以在这条已分析 AML 路径上，高 3 字节不改变目标字节。此宽度吻合不证明 ACPI 调用成功。GCU 仍丢弃 IOCTL 返回值、返回字节数和输出缓冲区，不做 PL 地址写后读回；锁超时和异常会静默跳过/吞掉。通用 EC 读取使用另一 IOCTL `0x9C40A488`，未发现 PL setter 回读这些地址。UI 的 W 单位不能证明 EC 字节的功率换算；`GETSTATUS` 是服务缓存，不是硬件读回。当前系统驱动具体分析见[写处理器离线分析](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/system-driver-write-audit-2026-11-24/analysis-2026-11-24.md)。
- 更正同函数分支归属：RVA `0x17E4AAC` 是 AMD 面板下的混淆控件分支，不是 PL 或 GPU 核心偏移；GPU 分支是独立的 `slider_GpuCoreClockOffset` 分支。服务端 `Fan/Control` 的 `SET_OPERATING_MODE_DETAIL` 条件分支会更新当前内存档案并调用 PL setter。sender 的 `0x16B90E0` 下游链与此前固定相同 DLL 的 11 个静态函数范围摘要全部匹配；消息对象字段组合与 MQTT PUBLISH QoS 2 相符，但没有服务端收件、JSON/线缆字节或实际发布证据，handler 保存档案也未证实。详见[调查记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/README.md)、[早期结构化证据](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-control-analysis-2026-11-22.json)、[UI 请求补充记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-ui-request-followup-2026-11-22.json)、[PDB 类型补充记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-pdb-type-followup-2026-11-22.json)、[topic 绑定补充记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-topic-binding-followup-2026-11-23.json)、[sender 内层调用记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-sender-reentry-followup-2026-11-23.json)与[sender 下游链记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-send-chain-followup-2026-11-23.json)。
- 结论：静态证据支持 PL UI 将主题、请求对象和 retain 参数传入 sender，再到达 MQTT PUBLISH/QoS 2 形状的消息构造候选；最终序列化字节、网络发布与服务端收到同一请求仍未知。PDB 已识别 Action 的来源枚举和 String 字段类型，但 helper 的确切返回文本仍未闭合。另不知道 ECRW 成功响应是否保证提交，没有独立硬件读回；字节与瓦数的关系、受支持范围及冲突安全恢复也未证实。因此当前仍不能实现可用的 CPU PL 写入适配器，正式入口保持 `Unavailable`。本轮只做固定副本静态解码和文档更新，没有改产品源码、构建/测试、连接服务、查询硬件、写入功耗限制或运行负载。
- 2026-11-23 指令级扫描还找到 26 个位于其他 PDB 命名方法的 sender 直接调用，包括 WhisperMode、内存超频、风扇、GPU、CPU TCC 与模式选择；PL 请求构造函数内没有直接调用 sender，而是在 `0x1735248` 调用五参数委托。另一个 `Action=9` 的直接调用者是 `WhisperMode_UnChecked`，数值本身不能映射到 PL 服务动作。绝对地址和 RVA 扫描的其余结果仍不能排除间接/元数据/跨模块绑定。15 个配置档案样本保存 PL1/PL2=35、55、65、80，以及 PL4=145、165 的整数；这不证明单位换算、控件范围或步进。详情见[委托引用与档案样本补充记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-binding-and-profile-followup-2026-11-23.json)。正式控制仍保持 `Unavailable`。
- 2026-11-23 动态绑定追踪把 PL 委托目标静态闭合到 sender 方法签名：`CheckIntelPLStatus` 初始化 `Binder.InvokeMember("SendTopicToServer")`，PDB 调用点类型和 `FanViewModel.SendTopicToServer(String,Object,Boolean)` 相符；未运行 binder。新的下游核对确认 sender 把参数传至 `0x16B90E0`，且固定 DLL 下游 11 个函数摘要与先前记录全部匹配；消息对象字段与 MQTT PUBLISH/QoS 2 相符。sender 的 pending holder 与延迟调用说明内层同名 binder 属于待处理消息重派发候选，仍未在运行时观察。最终 JSON/线缆消息、服务端收到该 PL 请求，以及 `Action=9` 映射到服务端枚举仍未证明。证据见[动态绑定记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-runtime-binder-followup-2026-11-23.json)、[sender 内层调用记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-sender-reentry-followup-2026-11-23.json)与[sender 下游发送链记录](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-send-chain-followup-2026-11-23.json)。正式控制继续保持 `Unavailable`。

后续按 NativeFormat 读码器的句柄格式逐字节解码四个候选 backing field：它们分别是 `T0`、`T1`、`T2`、`T3`，其中 `Action=T0`。这确认了泛型参数位置，但没有确定 PL 调用点的具体类型参数，也没有把 EEType RVA `0x17000`、UI `Action=9` 与 `RamFanMode1p5::SET_OPERATING_MODE_DETAIL=9` 连起来。此前摘要中的部分 raw-handle 数值已更正；`TypeDefinition.Fields` 在格式中是 Map，旧本地解析器尚未完整重建其键值语义。详见[字段签名补查](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-native-field-signatures-followup-2026-11-23.json)和[句柄解码审计](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-native-format-handle-audit-followup-2026-11-23.json)。

进一步对固定 PL 方法反汇编表明：方法先以 EEType RVA `0x17000` 分配对象并在 `+8` 写入 9，再调用未识别函数槽 `0xB6B020`；其返回值作为 `Action/T0` 参数传入四字段泛型请求构造器。PL1/PL2/PL4 数值经另一个未识别函数槽 `0xB697C0` 处理后进入其余参数。当时尚未识别 `0x17000` 的具体类型。后续匹配 PDB 的段地址和类型记录已将其映射到 `Boxed_RamFanMode1p5`，并证明四字段闭实例是 String；helper 仍只知为PDB 符号 `__imp__#16904`（RVA `0xB6B020`），所以精确返回文本和服务端收件仍未确认。新旧证据及更正关系见[Action 构造补查](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-action-construction-followup-2026-11-23.json)和[Action 枚举与字符串类型补查](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-action-enum-and-string-type-followup-2026-11-23.json)。

2026-11-23 PDB 地址映射交叉核对：匹配 DLL 的 PDB 段地址表把 `??_7Boxed_RamFanMode1p5...` 映射到 EEType RVA `0x17000`；类的 `Int32 value__` 字段位于 `+8`，而同一 PDB 定义 `RamFanMode1p5::SET_OPERATING_MODE_DETAIL=9`。PL 请求类型映射到 `AnonymousType30<String,String,String,String>`，字段名和顺序为 `Action/PL1/PL2/PL4`；helper 返回值作为请求中的 String 类型 Action。该导入函数的名称/实现和确切输出值仍未解析，不能仅凭类型断言最终发出的动作字符串。此前只读查看了 manifest 指定的 .NET Native Runtime 2.2 x64 `mrt100_app.dll` 导出表；但该槽所属模块仍未解析，不能把 PDB 符号数字直接当作 Windows DLL 导出序号来排除目标，helper 仍未确认。完整哈希、类型记录、地址映射和边界见[本次补查](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-action-enum-and-string-type-followup-2026-11-23.json)。

## 当前证据

2026-11-23 进一步核对官方包内 M2Mqtt 元数据：`MqttMsgBase.MQTT_MSG_PUBLISH_TYPE=3`、`QOS_LEVEL_EXACTLY_ONCE=2`，base 实例字段顺序为 `type/dupFlag/qosLevel/retain/messageId`，`MqttMsgPublish` 追加 `topic/message`。这些常量和字段顺序与 sender 下游对象写入吻合，支持它是 M2Mqtt PUBLISH/QoS 2 路径；但 `0xD7230` 的运行时类型身份未直接映射，最终网络帧和服务端收到同一 PL 请求未验证。包内 Newtonsoft 类型存在，但未证明该 PL payload 使用其序列化器或 `StringEnumConverter`。完整记录见 [静态发送链补充](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/cpu-pl-send-chain-followup-2026-11-23.json)。

| 范围 | 已有证据 | 未证实或限制 |
| --- | --- | --- |
| CPU 功耗限制写入 | 固定 IntelMSR 模块源快照将 `MSR_PKG_POWER_LIMIT`（0x610）列入允许读写的寄存器；本机读取成功，锁位 bit 63 为 0。结合 `0x606` 的 1/8 W 单位，当前 `0x610` 的 PL1/PL2 字段各解码为 120 W 且启用。 | 当前值不是已验证的安全范围/扫描档位，也不证明 OEM 是否周期性覆盖或修改效果。读到锁定位为 0 不证明安全可写。正式 CPU 控制保持不可用。 |
| 实际值读回 | 本机读取 `0x606`、`0x610`、`0x614` 均为 NTSTATUS 0、返回数 1；原始值依次为 `0x00000000000A0E03`、`0x004283C000A183C0`、`0x0000000000000168`。 | 这是未写入前的当前寄存器读取，不是写入后的读回证据，也不能把限制字段当实际功耗。EMI 封装功耗是实际遥测，不是限制值读回。 |
| 原始状态和冲突检测 | `ControlSession` 先捕获快照，后续要求状态与当前预期一致；写入契约要求写入边界原子核对预期状态。 | 当前固定模块分别暴露 MSR 读、写操作；未发现将预期态比较、写入和验证做成与 OEM/其他控制者同步的原子事务的证据。仅先读再写无法证明符合现有契约。 |
| 恢复和独立监护 | 正式流程要求恢复后复读；恢复监护接口存在。 | 当前 WinUI 注入 `UnavailableRecoveryMonitor`；没有 CPU 限制冲突安全恢复及独立监护的实测链。正式控制保持不可用。 |
| CPU 封装功耗 | EMI V2 的 `RAPL_Package0_PKG` 提供累计能量和设备时间；已有约 2 秒只读采样与 CPU 短测窗口。C# 组件检查通道名称、单位、长度、能量和时间递增，并据能量差计算区间平均 W。 | 这是读数证据，不是功耗限制控制证据。正式扫描窗口的覆盖关系、生产校准和完整产品流程仍未验收。 |
| CPU 温度 | PawnIO/DTS 封装读数已在当前 i5-11400H 单封装设备上完成只读采集；WinUI 短测记录读数、检查有效期并按诊断规则停止。 | 当前路径未证明跨机适用。现有短测 80°C 开始和 85°C 停止值不能直接作为正式温控政策；生产采样有效期和温控规则仍待确认。 |
| 平均频率 | 本机 CPUID.06H:ECX[0] 为 1；12 个逻辑处理器的 `0xE8`/`0xE7` 两次读取全部成功。用户选择保留原始计数，并已批准对工作负载声明的处理器集合按同窗 `ΔMPERF` 加权。 | Intel 已定义 `ΔAPERF / ΔMPERF × TSC frequency` 作为逐处理器 OS-visible C0 有效频率关系，保存的 806.4 MHz 是 CPUID.15H TSC 标度。11 月 22 日样本中，各逻辑处理器两轮 MPERF 调用起点的间隔为 492.297–616.149 ms，不是精确的硬件计数时长。两份样本均未量化后台活动，也没有共同计分窗口两端的计数。聚合口径虽已确定，现有样本仍不满足输入要求；GPU 时钟采样窗口和来源语义仍待确定。正式测量点不得填入 `ActualAverageClockMHz`。 |
| 工作负载与分数 | 现有诊断负载为 `cpu-sha256-64k-v1`：12 个并行组，每组校验 32 个 64 KiB 缓冲区的 SHA-256，按计分窗口内已校验摘要数/秒计分。 | 它只是一项工作负载专属吞吐量候选，不代表一般 CPU 性能或应用性能。三次完成短测的后台活动未量化，不能据其制定重复性门槛或聚合规则。 |
| 最终报告流程 | `RunController` 要求 CPU 和 GPU 扫描计划齐全，在同一请求中运行两类扫描、候选复测、组合验证与恢复；`RecommendationEligibility` 要求两类测量和推荐、复测、组合验证及干净恢复。 | 不得把较早 CPU 临时结果与之后 GPU 数据拼接成正式结果。最终轮必须重新扫描 CPU 和 GPU 并使用同一 `RunId`。 |

## 结论

CPU 可读取 RAPL 封装寄存器和 APERF/MPERF 计数；对工作负载声明集合按同窗 `ΔMPERF` 加权的规则已获批准，频率计算器已离线实现。两份历史样本都没有共同计分窗口端点的计数，无法据此计算实测平均频率。持续测量也已有一套纯离线判定规则与评估器，但 30 秒窗口及波动阈值未经过本机持续负载校准，跨运行重复性仍缺证据。本机可接受的控制值、写后读回、冲突安全恢复及独立监护仍未验证；GPU 读数的更新时间含义、完整窗口覆盖和报告证据追溯也待确定。产品字段 `MeasurementPoint.ActualAverageClockMHz` 继续为空，CPU 正式测算仍为 `Unavailable`；`UnavailableHardwareSession`、`UnavailableBenchmarkRunner`、`UnavailableRecoveryMonitor`、`UnavailableOfficialOffsetSession` 和空可信存储继续作为生产默认值。

## 一次只读能力核查（2026-11-22）

用户批准一次读取后，诊断器在北京时间 2026-11-22 03:46:56.183–03:46:56.824 运行，退出码 0，`capture_completed`、`Errors=[]`、未取消。主机身份为 GenuineIntel i5-11400H / Family 6 / Model 0x8D / 单封装；Windows 返回逻辑处理器组 0 的 12 个活跃处理器。CPUID.06H:ECX[0] 置位，CPUID.15H 为 EAX=2、EBX=42、ECX=38,400,000，按比例公式得到 806,400,000 Hz 的 TSC 标度；它不是 CPU 核心频率。

封装 0x606、0x610、0x614 各读取一次，均返回状态 0、数量 1；0x610 bit 63 为 0。每个逻辑处理器上各读取两次 APERF 0xE8、MPERF 0xE7，全部返回状态 0、数量 1，计数增量均大于 0。每个处理器两轮 MPERF 调用起点间隔为 492.297–616.149 ms；这不是精确计数时长，处理器间也不同步，不能直接当作统一时间窗的全 CPU 平均频率。没有启动 CPU 负载、写 MSR、切档或改参数；后台活动未测量，不能判断计数比值代表空闲状态还是其他活动。

修正处理器组枚举：原实现仅从 `GetActiveProcessorCount` 推断编号连续；现用 `GetLogicalProcessorInformationEx(RelationGroup)` 返回的活跃掩码，还校验结构长度、活跃组数及掩码位数。离线 39/39 项通过，两项工具构建均为 0 警告、0 错误；产品回归未重跑。 [原始结果](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-result-639308872161798611.json) · [结构化分析](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-capture-analysis-2026-11-22.json)

## 离线证据补查（2026-11-22）

- 固定 IntelMSR 0.2.12 源快照中，`MSR_PKG_POWER_LIMIT`（0x610）同时在读取和写入白名单内，`MSR_RAPL_POWER_UNIT`（0x606）和 `MSR_PKG_POWER_INFO`（0x614）在读取白名单内。已有 C# `NativePawnIo` 只封装 `ioctl_read_msr`；尚无产品写接口。该源代码说明模块允许调用，不证明目标笔记本的有效范围或 OEM 行为。见 [固定公开源码快照](../.tools/main-measurement-2026-11-20/cpu-dts-public-source-snapshot-2026-11-21.json)。
- Intel SDM 对 RAPL package power limit 定义 PL1/PL2 功率字段、单位/时间字段及锁定状态；锁位一旦置位，限制会保持到下次复位。预检只读取锁位，未来控制代码不得设置该锁。手册还提示 RAPL 接口可能因型号而异。模块已有独立读/写命令，没有外部控制者共同遵守的原子 lease 或 compare-and-write 证据，因此仍不满足 `IHardwareSession.ApplyTemporaryAsync` 的原子预期态契约。
- Intel SDM 对 APERF/MPERF 说明了每逻辑处理器、C0 计数以及 CPUID 能力检查；两计数的比值配合 TSC 频率可构成逐逻辑处理器有效频率候选。项目现有身份检查没有读取这项 CPUID 能力，也没有满足统一工作窗口要求的生产频率采样。CPU 汇总规则已有批准基线，但产品窗口采集和 GPU 汇总证据仍未建立。
- 当时的离线补查只核对固定源文件、项目代码和 Intel 架构手册；那一阶段未读取本机 CPUID/MSR、安装或启动服务、写寄存器、启动负载、构建或运行测试。后续另行批准的一次只读核查见下一节。

### 后续门槛

本次读取授权已用完，不自动重复硬件核查。频率字段的当前处理方式和 RAPL 字段离线解码已记录在[频率与控制证据设计](superpowers/specs/2026-11-22-cpu-frequency-and-control-evidence-design.md)：先保留逐逻辑处理器原始计数，不生成平均值。可继续静态审查 OEM/GCU 控制路径是否提供满足现有契约的正式控制接口；如果没有，生产适配器继续保持不可用。写入后的读回、冲突安全恢复、OEM 覆盖行为及独立恢复监护仍未证实。任何实际 CPU 控制、重复硬件读取或负载验证都需要新的明确范围。

资料：

- [Intel Software Developer's Manual 当前版本索引](https://www.intel.com/content/www/us/en/developer/articles/technical/intel-sdm.html)
- [Intel SDM Volume 4，MSR 定义（2026-09-24 更新）](https://cdrdv2.intel.com/v1/dl/getContent/671098)
- [Intel SDM Volume 3B，RAPL 与 APERF/MPERF（2026-09-24 更新）](https://cdrdv2.intel.com/v1/dl/getContent/671427)

CPU 优先目前意味着先完成 CPU 需求、证据和组件设计，不意味着现在就能按 CPU 功耗档扫描。内部验证决定针对未来 CPU 扫描阶段，不改变现有短测诊断入口。

## 临时 CPU 结果契约提案

若后续确有必要保存 CPU 阶段数据，应使用与 `RunReport`、`IPerformanceStore` 和推荐设置分开的专用类型及内部验证存储。临时数据不得进入 `RecommendationEligibility`、模式推荐、应用设置或最终报告。

每个临时测量点应保留：

- 独立的 `RunId`、模式、设备/硬件身份、能力来源版本和记录时间。
- 工作负载名称/版本、分数定义与计分窗口起止；如使用 SHA-256，仅称为该负载的摘要吞吐量。
- 请求 CPU 功耗限制及单位；只有控制能力通过验证后，才记录实际读回值和档位来源。未执行控制时不得伪造档位扫描点。
- CPU 封装平均功耗、EMI 能量/设备时间边界与本地调用边界。
- 平均频率、单位、原始来源、采样边界和汇总规则；来源未验证时保留为空并使正式推荐候选不合格。
- 温度读数、时间/新鲜性信息、最高温度、供电与安全检查。
- `Valid`、`Invalid` 或 `Incomplete` 状态、错误/无效原因，以及状态恢复结果；没有发生硬件控制时恢复状态标为未尝试，而不是成功恢复。

这份数据形状只是待确认提案。CPU 控制和安全闭环未通过前，不实现写入或档位扫描。已有短测结果继续只是独立诊断证据。

## 尚待产品确认

- 工作负载是否采用 `cpu-sha256-64k-v1`，以及用户希望分数代表何种用途。
- CPU 功耗档位由何种可信能力提供，其真实单位、范围、步进和实际读回如何证明。
- CPU `ActualAverageClockMHz` 的公式、工作负载处理器集合及缺项/错窗即留空规则已有批准基线；共同窗口计数采集、重复性证据仍待验证。GPU 时钟来源的区间语义和覆盖规则也待确定。当前内部阶段继续保留原始计数，不填产品频率字段。
- 持续测量的预热、计分窗口和单次运行内聚合已有待校准初始规则；每个功耗档位的重复运行次数与跨运行统计方法仍待确认。
- 正式温度准入/停测规则、样本新鲜性和温控失效处理。
- 后台活动如何进入有效性判定；当前没有据此查询进程或后台负载。
- 用户已确认新增 CPU 扫描阶段结果先只用于内部验证，不增加 CPU-only 扫描/推荐 UI；现有短测诊断入口不变。

## 证据索引

- [正式 CPU 服务与 EMI 证据](main-measurement-cpu-service-2026-11-20.md)
- [Intel 遥测接口静态核对](main-measurement-intel-telemetry-2026-11-20.md)
- [Intel 指标映射](main-measurement-intel-mapping-2026-11-20.md)
- [CPU DTS 读取方案与限制](cpu-dts-read-plan-2026-11-21.md)
- [固定 IntelMSR 源快照](../.tools/main-measurement-2026-11-20/cpu-dts-public-source-snapshot-2026-11-21.json)
- [控制契约与恢复边界](../src/PerformanceTuner.Core/HardwareContracts.cs)
- [CPU 负载和 EMI 组件](../src/PerformanceTuner.App/EmiCpuPowerReader.cs)
- [CPU 短测入口](../src/PerformanceTuner.App/CpuShortLoadRunner.cs)
- [正式测量点与报告模型](../src/PerformanceTuner.Core/Models.cs)
- [正式流程实现](../src/PerformanceTuner.Core/RunController.cs)
- [推荐资格检查](../src/PerformanceTuner.Core/RecommendationEligibility.cs)
- [工具目录证据索引](../.tools/main-measurement-2026-11-20/README.md)

本轮修改了独立诊断器的处理器组掩码解析，运行其离线构建/测试，并执行了一次用户批准的只读能力核查；没有修改产品扫描代码、启动 CPU 负载、写寄存器或重跑产品回归。
