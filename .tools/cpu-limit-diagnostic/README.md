## 2026-12-13 游戏模式 75 W 完成，两档起温差超出配对范围

[本轮验收](../../outputs/cpu-limit/watch-75w-20261213/acceptance-75w/result-report.md)已结束。75 W 候选 `19232282` 和计划 `95d62b5f` 均已使用，旧命令失效。三套计分完整，用户报告退出后背光正常。与 60 W 首温相差 8°C，未通过同条件配对。[观察器复核](../../outputs/cpu-limit/watch-75w-20261213/acceptance-75w/observer-review.json)显示 1,170 帧形成 1,169 个有效区间。21 个渲染窗口的 662 个完整区间平均功耗为 53.80 W，原测量完整渲染调用平均为 53.42 W。精确计分时段的功耗未知。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 已获一次许可，交接时尚未启动

[授权与工况](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/authorization-75w.json)绑定观察计划 `95d62b5f` 和候选 `19232282`。已核对[本轮前台命令](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/commands.json)及[文件历史](../../outputs/cpu-limit/watch-75w-20261213/handoff-75w/history.stdout.json)。用户按[双窗口交接](../../docs/gcu-cpu-limit-watch-75w-2026-12-13.md)先启动观察器，看到匹配的就绪提示后再启动一次 75 W。若出现失败、超时或不确定，保留原件，不重试。观察器只读采样，完整测量另由用户启动。

以下保留此前记录。

## 2026-12-13 游戏模式 75 W 观察计划已离线核验，现场待单独确认

[本档交接](../../docs/gcu-cpu-limit-watch-75w-2026-12-13.md)使用已核验的完整 75 W 候选 `19232282`、基准 `35c0591f` 和独立观察计划 `95d62b5f`。首档取 `5dc29d6f`。当前仅完成[离线验收](../../outputs/cpu-limit/watch-75w-20261213/result-report.md)，75 W 未获现场许可。

[limit.py](limit.py) 的 `prepare --candidate` 支持完整游戏模式的 60 W 和 75 W。功耗从候选包取得，测量类型、独立基准、计划、就绪提示及验收必须为同一档。计划已生成，不需再次准备。`record` 仅供另行确认的现场。两个窗口独立运行，记录器本身不会启动测量。封存的 60 W 旧计划保持原样，只供回放。

[analysis.py](analysis.py) 的 `replay` 可复核已结束的两档。`--reference` 用于同功耗、同设置、同场景的对照。全程计划拒绝跨档参考。离线回放不同设置会标记 `different_settings`，不给出偏低次数。两档比较留给产品的配对报告。本轮独立观察器没有绑定同档参考。原有五秒检查及历史 60 W 的单次许可均已使用。

以下保留此前记录。

# CPU 低功耗与限频诊断

[全程观察验收](../../outputs/cpu-limit/watch-60w-20261213/acceptance-60w/result-report.md)确认渲染平均功耗为 59.57 W。观察器正常停止。1,180 帧形成 1,179 个有效区间。设置完成记录至首套开始的 1.495 秒内只有一帧，因此该阶段缺少完整区间。21 个渲染窗口均有读数。渲染内 659 个完整观察区间的平均功耗为 59.91 W。Windows 汇总频率一直为 806 MHz，无法据此判定实际频率。候选 `5dc29d6f` 和计划 `537052d9` 的单次许可已用，原启动命令已失效。75 W 尚未获许可，正式推荐关闭。

## 此前交接记录

这套工具用于调查 [60 W 下渲染平均功耗仅 18.27 W 的记录](../../outputs/cpu-priority/markers-20261213/acceptance-60w/result-report.md)。它单独观察 Windows 报告的处理器状态和封装能量。不会设置功耗、调用官方服务、启动 Blender、提权或更改电源方案。原始测量的成功、失败和恢复记录由原控制程序负责。

[本轮 60 W 交接](../../docs/gcu-cpu-limit-watch-2026-12-13.md)绑定新候选 `5dc29d6f` 与记录计划 `537052d9`。已完成[离线验收](../../outputs/cpu-limit/watch-60w-20261213/result-report.md)，用户已[授权一次](../../outputs/cpu-limit/watch-60w-20261213/handoff-60w/authorization-60w.json)，交接时尚未启动。先启动观察器，等就绪后由用户在另一个普通权限窗口启动本档测量。不要重复创建计划。上次退出后发现的背光异常只作观察记录，不作为处理器降速的判定条件。

## 离线使用

在工程根目录打开 PowerShell。以下命令只做离线构建、测试、显示说明及读取历史。历史回放需要本机保留的原件。

```powershell
$pythonPath = '.\.tools\b52\5.2\python\bin\python.exe'
& $pythonPath -I -B -S -W error -X utf8 '.\.tools\cpu-limit-diagnostic\build.py'
& $pythonPath -I -B -S -W error -X utf8 '.\.tools\cpu-limit-diagnostic\test_limit.py'
& $pythonPath -I -B -S -W error -X utf8 '.\.tools\cpu-limit-diagnostic\limit.py'
& $pythonPath -I -B -S -W error -X utf8 '.\.tools\cpu-limit-diagnostic\limit.py' replay '3ffe5187-0283-4b52-9b7e-079f02759aea' --reference '0e843b3c-ebdf-49e7-a22c-7ba83313bbbe'
```

[构建入口](build.py)仅用工程内 .NET、离线源和 [独立构建目录](../../.build/cld/)。[采样器](Program.cs)复用 [能量读取器](../../src/PerformanceTuner.App/EmiCpuPowerReader.cs)。[分析器](analysis.py)复用 [测量验收](../cpu-wait-diagnostic/closeout.py)核对包、工作进程、清单、收尾和恢复。旧记录缺少独立采样时显示 `no_observer`，渲染能量仍可按原件复算。

## 同场景对照

`replay` 和全程 `prepare --candidate` 可用 `--reference` 指定一轮已完整通过的 60 W 历史记录。计划固定该次清单摘要、四阶段服务设置、实际计分入口的文件清单及每个场景的参考值。`official.stages` 显示服务记录的模式、档案、长期功耗上限和配置摘要。`performanceComparison` 还要求处理器、渲染和启动程序、场景文件、线程数及场景时限相同。参考轮曾单独跟踪调度，环境差异仍可能影响结果。

每场功耗与渲染速度分别和参考轮同一场景七次各自的最低值比较。两者都低才计入 `jointLowCount`。`all_below_reference` 和 `some_below_reference` 分别表示全部或部分场景同时偏低，`firstJointLow` 给出首个位置。`no_joint_drop` 只表示没有场景同时低于两项参考值。相同运行、不同配置、不同负载和证据不足均不给出次数。缺计时标记时保留功耗和原始成绩，`usable=false` 和 `timingIssue` 说明原因。该对照只作事后诊断，不改变原始终态，也不把服务缓存、背光现象或单一功耗值当成硬件限频证据。

## 现场使用范围

2026-12-13 的[五秒只读计划](../../outputs/cpu-limit/offline-20261213/probe-plan.json)已执行一次并正常结束。[本机验收](../../outputs/cpu-limit/sessions/a06e3bde3b0a49268782604bf1b4fff8/acceptance/result-report.md)确认六次读取形成五个连续有效区间，所有计数器和封装能量可用。轻负载下平均功耗为 8.84 W，限制标志均为零，带载时的限制原因仍未知。该计划已使用，全程测量需另行确认。

计划目录为 `outputs/cpu-limit/sessions/<编号去掉横线>/`。`prepare` 只创建计划。`record` 要求计划编号和原始摘要，核对依赖后写下 `attempt.once`。命令参数可运行 `limit.py record --help` 查看。原件和一次性标记保留，诊断不会自动重试。

1. 短检查用普通权限读取六帧，间隔约一秒。第一帧建立基线。频率、忙碌时间占比和能量需至少有两个连续的共同有效区间才会报告 `coreSignalsAvailable=true`。性能限制标志可以缺失。这个结果只说明接口可用，无法诊断带载时的限速原因。
2. 全程模式的 `prepare --candidate` 只接受另行准备的、未使用的完整 60 W 新候选。它与五秒计划相互独立。全程记录限时 35 分钟，包含等待前台的时间。检查采样就绪后，按候选清单顺序读文件并核对 SHA-256。复查最近两个有效区间、最新读数不超过两秒且余量至少 30 分钟才提示就绪。获得单独许可后，在另一个普通权限窗口启动原测量前台。记录器须在提示后 120 秒内观察到启动标记，等待期间每秒和看到标记时检查最近读数。预留第三个窗口用于正常取消。测量程序自行执行原有功耗控制、温控保护和恢复。
3. 记录器看到前台退出后先核对原始终态、清理与恢复。通过后再按同一清单复核文件。文件读取耗时受缓存、磁盘和后台任务影响，仅供前后对照。两次文件核验与 Blender 渲染的工作量不同。失败或记录器提前结束时保留原件，测量窗口需等待自身恢复并退出。

## 读数和限制

- `samples.jsonl` 逐帧保存查询状态、系统时间、单调时钟、Windows 性能计数器读数和原始能量。`stderr.txt` 保留错误输出。正常结束后生成 `report.json`，全程模式还会保存文件核验时间和测量回执。
- [Windows 性能计数器](ProcessorCounters.cs)使用 `Processor Information(_Total)`。`frequencyMHz` 是 Windows 报告的频率。`busyPercent` 是处理器忙碌时间占比，`utilityPercent` 反映性能水平影响，可能超过 100%。两者均为系统整体读数。`limitPercent` 和 `limitFlags` 只保存系统给出的数值，十六进制标志不直接解释为某个硬件限速原因。缺失或错误的计数器保留为未知。
- 只把前后两次读取都落在同一阶段的区间计入该阶段。采样间隔超过两秒则排除。能量和设备时间必须递增，独立采样的设备时长与本地读取时长上下界相差均须在 5 毫秒内。这只能筛除明显不一致的时钟。渲染功耗是调用范围内的平均值，准确计分时段的功耗、有效平均频率和硬件限速原因仍可能未知。
- `recorded` 表示主要阶段都有共同有效读数，`partial` 表示有采样缺口或阶段缺失。`missingJointCoverage` 列出没有共同读数的阶段。设置后到首轮预热开始的时间较短，可能没有完整区间。请同时检查各阶段样本数和限制标志的覆盖情况。正式推荐保持关闭。

[离线验收报告](../../outputs/cpu-limit/offline-20261213/result-report.md)记录了模拟及真实历史回放的范围。
