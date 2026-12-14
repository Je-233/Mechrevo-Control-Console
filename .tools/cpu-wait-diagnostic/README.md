## 2026-12-13 游戏模式 75 W 完成，两档起温差超出配对范围

[本轮验收](../../outputs/cpu-limit/watch-75w-20261213/acceptance-75w/result-report.md)已结束。75 W 候选 `19232282` 和计划 `95d62b5f` 均已使用，旧命令失效。三套计分完整，用户报告退出后背光正常。与 60 W 首温相差 8°C，未通过同条件配对。本次调用共用收尾检查，未新增调度跟踪。七套温控优先级均已恢复，最长检查间隔 65.4575 毫秒。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 已获一次许可，交接时尚未启动

[授权与工况](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/authorization-75w.json)绑定观察计划 `95d62b5f` 和候选 `19232282`。已核对[本轮前台命令](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/commands.json)及[文件历史](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/history.stdout.json)。用户按[双窗口交接](../../docs/gcu-cpu-limit-watch-75w-2026-12-13.md)先启动观察器，看到匹配的就绪提示后再启动一次 75 W。若出现失败、超时或不确定，保留原件，不重试。本目录只复用原件收尾核对，未授权调度跟踪。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 观察计划已离线核验，现场待单独确认

[closeout.py](closeout.py) 供两档完整测量共用。原调度诊断调用仍默认只验 60 W。独立观察器显式传入候选档位后，核对相同功耗的前台、工作程序、采集清单及控制记录，恢复目标保持 80 W。[15 项收尾测试](../../outputs/cpu-limit/watch-75w-20261213/tests-closeout.log)通过。[本档交接](../../docs/gcu-cpu-limit-watch-75w-2026-12-13.md)使用已核验的完整 75 W 候选 `19232282`、基准 `35c0591f` 和独立观察计划 `95d62b5f`。首档取 `5dc29d6f`。当前仅完成[离线验收](../../outputs/cpu-limit/watch-75w-20261213/result-report.md)，75 W 未获现场许可。本次不涉及新的调度跟踪。

以下保留此前记录。

## 2026-12-13 独立 60 W 高优先级诊断完成七套，单次许可已使用

[本轮验收](../wd/29aa915b726c417eb73432322d86f2a8/acceptance/result-report.md)已完成。记录计划 29aa915b 已正常停止并确认空闲。使用原始和合并记录核对了[最长温控间隔](../wd/29aa915b726c417eb73432322d86f2a8/review/report.json)、[同阶段窗口](../wd/29aa915b726c417eb73432322d86f2a8/acceptance/contrast.json)以及[逐套排队分布](../wd/29aa915b726c417eb73432322d86f2a8/acceptance/scheduling.json)。普通版和高优先级版的单次许可均已使用。以下为历史说明。

## 2026-12-13 独立 60 W 高优先级诊断已通过离线验收，现场未启动

[本次独立入口](../cpu-highest-60/README.md)使用新计划 29aa915b 和候选 0e843b3c，复用本目录的记录、正常取消、收尾及定向导出逻辑。现场尚未授权。下方旧组命令只对应历史计划。详见[独立诊断范围](../../docs/gcu-cpu-highest-60-2026-12-13.md)。

## 2026-12-13 普通版 60 W 已在第二套预热超限停止，本组结束

[本次验收](../wd/36450f122ce7576694a1ab6a3c72f4f6/acceptance/result-report.md)对应记录计划 `36450f12` 和普通版候选 `ae3ddc7f`。现场已退出，记录器正常停止。第 2 套预热因检查间隔 141.614 毫秒停止。`review/` 已完成定向导出，`extra/` 补充了四个同阶段窗口，`acceptance/` 保存六个窗口及处理器复算。请直接读取已有记录。普通版单次许可已使用，诊断版前置条件未满足。下文为历史交接，启动和取消命令不再适用。

## 2026-12-12 普通版单次交接

用户已确认[普通版现场范围](../../docs/gcu-cpu-priority-trace-2026-12-12.md)。[授权](../wd/36450f122ce7576694a1ab6a3c72f4f6/authorization.json)仅适用于 `control` 的记录计划 36450f12。普通权限前台由用户执行一次，启动和正常取消命令分别存放在[交接目录](../wd/36450f122ce7576694a1ab6a3c72f4f6/handoff/)。交接时尚未启动。退出后保留全部记录，先验收再判断后续。以下为准备阶段和历史记录。

## 2026-12-12 两版 60 W 独立记录计划

[两版入口](priority_trace.py)复用本目录的记录器、时钟核对、正常取消、原件复核和定向导出。两版分别调用[专用 60 W 前台](../cpu-priority-diagnostic/Invoke-Priority60.ps1)，不使用下方旧现场命令。两份计划已准备，均未获现场授权。参见[现场范围和编号](../../docs/gcu-cpu-priority-trace-2026-12-12.md)和[离线验收](../../outputs/cpu-priority/trace-20261212/result-report.md)。

从工程根目录运行以下两条文件检查。省略动作默认也是 `check`。输出中的 `executed=false` 表示检查没有执行测量。实际运行前还会核对用户确认和文件历史。

```powershell
$python = '.\.tools\b52\5.2\python\bin\python.exe'
$trace = '.\.tools\cpu-wait-diagnostic\priority_trace.py'
& $python -I -B -S -W error -X utf8 $trace check --variant control
& $python -I -B -S -W error -X utf8 $trace check --variant diagnostic
```

- [普通版计划](../wd/36450f122ce7576694a1ab6a3c72f4f6/plan.json)与[诊断版计划](../wd/41fc55aaccf654c9af40e62aa6870615/plan.json)各用一个 `.tools/wd/<记录编号>/` 目录。每版最多记录 1,500 秒，原始上限 3 GiB，收尾保留 4 GiB。工作进程提前返回时可结束记录。文件合并和验收另计时间。
- 仅经当次确认后，普通权限前台才会通过 [Start-PriorityRecorder.ps1](Start-PriorityRecorder.ps1) 请求记录器提权。系统和 .NET 两路都就绪才进入测量核验。普通版完整通过且冷却达到 10 分钟后，诊断版仍需独立确认。不自动启动第二版。
- 仅在已获准的运行期间需要提前停止时，在另一个普通权限 PowerShell 窗口从根目录设置上面的两个变量，使用 `& $python -I -B -S -X utf8 $trace cancel --variant control`。若当次运行的是诊断版则改用 `diagnostic`。拒绝仍待处理的提权提示，保持原窗口打开直到自然退出。
- 退出后先看 `closeout.json` 与 `recorder.json`，核对清理、恢复和记录器空闲。`completed` 是本版完成状态。诊断版另列 `initialTemperaturesComparable` 判断两版首温是否可比。若资料齐全，可用 `review --variant control` 或 `review --variant diagnostic` 作为入口参数做一次定向导出。`review/` 不覆盖旧结果。选定窗口不能代表全程排队分布。
- [新模拟测试](test_priority_trace.py)需要上次现场跟踪、本轮封存包和工程 Python。测试只读历史原件，模拟记录器、提权和测量进程，临时目录位于工程 `.test-data/`。完整测试命令见下方离线验证。

以下为已结束的旧单次记录说明，旧许可已使用。

## 2026-12-12 本次运行与分析已结束

[验收记录](../wd/49ec55b3bc6d442688620058e508f0a2/acceptance/result-report.md)确认记录器按时停止，测量在第 4 套预热取消。当前编号已消费，默认检查会拒绝已使用的候选。[定向分析](../wd/49ec55b3bc6d442688620058e508f0a2/review/report.json)已经生成，[同阶段对照](../wd/49ec55b3bc6d442688620058e508f0a2/compare/report.json)和[六次较长等待](../wd/49ec55b3bc6d442688620058e508f0a2/extra/summary.json)是仅使用已有跟踪的补充分析。请直接读取结果，保留原件和单次标记。下方流程及命令为当时的准备与交接说明。

## 2026-12-12 单次现场交接

本轮 [60 W 诊断](../../docs/gcu-cpu-wait-60w-handoff-2026-12-12.md)已获用户许可，交接时等待用户在普通权限前台启动。[授权记录](../wd/49ec55b3bc6d442688620058e508f0a2/authorization.json)只适用于这次运行。下文的离线准备状态为此前时点。

# 60 W 温控等待诊断

这套工具用于核对温控线程的一次长等待，判断时间花在等待就绪还是等处理器上。每次测量必须使用自己的系统记录。当前仅完成[独立诊断包的离线准备](../../docs/gcu-cpu-wait-60w-handoff-2026-12-12.md)，未获新现场许可。

## 现在可以做的文件检查

在工程根目录用 PowerShell 执行。`check` 只读取本机准备的文件，不调用记录器或产品。省略动作也会进入 `check`。

```powershell
$python = '.\.tools\b52\5.2\python\bin\python.exe'
$entry = '.\.tools\cpu-wait-diagnostic\diagnostic.py'
& $python -I -B -S -X utf8 $entry check
```

[本地诊断目录](../wd/49ec55b3bc6d442688620058e508f0a2/)中的 `plan.json` 固定本轮编号、包和独立基准的 SHA-256 文件摘要、记录预算和诊断依赖。`offline/` 保存文件准备、历史检查、原件核对和测试记录。`check` 校验清单、依赖和未使用状态。测量包全部输入由原 60 W 前台重新验证。

## 现场流程

1. [diagnostic.py](diagnostic.py) 的 `run` 只接收已确认的清单摘要和本轮授权记录。普通权限前台先检查可用空间、一次性状态和测量历史。授权只适用于这次诊断。发生失败后保留全部文件，不删除标记重试。
2. [Start-Recorder.ps1](Start-Recorder.ps1) 请求一次管理员权限，仅运行记录器。记录器先核对 Windows 性能记录器（WPR）空闲和[配置](Wait60.wprp)，使用独立实例顺序写入文件。它要求系统和 .NET 两条会话都使用高精度计数器（QPC），会话名称、频率、文件模式及路径均需匹配。运行期间约每 5 秒核对两个采集器的状态及事件丢失计数。无法识别本机状态文本时按未确认处理。
3. 普通权限前台核对 `ready.json` 和时钟文件后才调用 [60 W 单档入口](../gcu-pl1-control/Start-GcuFullCpuMeasurement.ps1)。后者核对完整基准、请求一次测量提权并等待原控制流程退出。记录器和测量各自负责收尾。记录器不改功耗设置。
4. 记录预算自 WPR 启动成功起算。到时、原始记录达到预算、磁盘余量不足、跟踪失效或用户正常取消时，协调程序请求停止本次记录，并在本轮前台写下启动意图后仅向对应目录写 `cancel.request`。测量前台负责将请求转交工作进程。若此时尚有提权提示，请拒绝。前台退出或工作进程已返回结果时，跟踪可以提前结束。
5. 记录器只对本次实例执行正常停止。停止失败且仍能核对两个采集器的完整名称时，仅对本实例请求一次取消，再查空闲状态。不能确认归属时保留异常，取消操作不把原失败改成成功。`recorder.json` 记录实际收尾状态。`analysis/etl-inputs.json` 仅在跟踪收尾通过并取得原始与合并文件时生成。
6. 前台等记录器和原测量包装都退出。由 [closeout.py](closeout.py) 独立复核启动、退出、采集身份、负载清理和配置恢复，再检查全局历史。结果写入 `closeout.json`。原测量失败时，即使清理和恢复记录相符，仍保留失败。出现未确认项时保留原件核对。

## 正常停止和事后分析

仅在已获授权的本轮运行期间，需要提前结束时，在工程根目录另开普通权限 PowerShell 执行下行，保持原窗口打开直到自然退出。不要用关窗或强制终止替代正常停止。

```powershell
& .\.tools\b52\5.2\python\bin\python.exe -I -B -S -X utf8 .\.tools\cpu-wait-diagnostic\diagnostic.py cancel
```

确认前台和记录器都已退出并保留回执后，再运行下行。执行一次只文件分析，写入全新的 `review/`。已有目录不会被覆盖。即使温控超限导致测量失败，只要本轮采集、退出和跟踪证据完整，仍可复核。

```powershell
& .\.tools\b52\5.2\python\bin\python.exe -I -B -S -X utf8 .\.tools\cpu-wait-diagnostic\diagnostic.py review
```

[export_wait.py](export_wait.py) 使用 `.build/wde/bin/` 下的 EtlExport 与 EtlCoverage 读取 Windows 跟踪文件（ETL）。13 个依赖取自[旧归档](../../Archive/README.md)，先对照归档清单核验。每次只选择温控进程和该套工作线程，窗口向前后各扩 250 毫秒，限制在同一套内。每份事件导出限 25,000 行、32 MiB。此限制只约束导出文件。

`review/report.json` 给出主窗口与最多两个同场景对照。主窗口优先选第一个超过 100 毫秒的完整间隔，否则选择最长完整间隔。`matched` 表示运行时和内核事件对应，`kernel_only` 只能说明该线程在窗口内的调度情况。`insufficient` 时排队耗时为 `null`。详见[离线分析字段](../cpu-wait-analysis/README.md)。

## 离线验证

```powershell
& .\.tools\b52\5.2\python\bin\python.exe -I -B -S -W error -X utf8 -m unittest discover -v -s .tools\cpu-wait-diagnostic -p 'test_*.py'
```

测试用模拟进程检查启动、取消和退出，另用已结束的 60 W 原件检查恢复，用两组旧 ETL 重新定向导出。临时文件只放在本工具目录和 `.build/wde/`。缺少本地原件时部分用例会跳过。测试不启动 WPR、负载、提权或设备操作。
