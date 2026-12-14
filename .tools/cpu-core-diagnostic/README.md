## 2026-12-14 三阶段离线比较已补充

独立三阶段原型位于[`.tools/cpu-core-stages/`](../cpu-core-stages/README.md)。它只构造和验证 80 → 60/75 → 80 的阶段比较，不提供现场执行或功耗控制入口。隔离构建、自测、历史回放和合成活动回放结果见[本轮报告](../../outputs/cpu-core/stages-offline-20261214/result-report.md)。原五秒现场计划已使用，本轮没有再次采样。

三阶段历史数据仍缺同轮工作负载和调度归因；新的合成样例不补造这些证据。工具内传感器和工作量方法未在本轮调用或校准。

## 2026-12-14 五秒只读检查完成

[本次现场结果](../../outputs/cpu-core/acceptance-9be09b56/result-report.md)确认当前 0、1 号同核，2、3 号同属另一核心。六帧中，五个区间有四个覆盖所有编号的忙碌时间。第 4 个区间的 8 号读数无效，未作为零值。两项限制读数均完整。计划 `9be09b56` 已执行一次，原许可已用。三阶段对照仍仅完成离线验证。

以下为检查前的说明与离线用法。

# CPU 逐核心离线诊断

这套独立工具用于调查某些处理器编号的周期比为什么偏低。Windows 将每个可单独调度的执行位置称为逻辑处理器。物理核心可以包含多个逻辑处理器。程序使用 Windows 返回的组号和掩码建立对应关系，不假定相邻编号同属一核。物理核心编号只在当次映射内有效。

[验收报告](../../outputs/cpu-core/offline-20261213/result-report.md)记录了历史回放、三阶段模拟和只读检查的准备状态。迄今没有使用本工具查询本机。原有测量程序、硬件控制和温控流程没有接入此工具。

## 离线使用

在工程根目录用 PowerShell 执行。第一行指定工程自带的 Python。默认入口只显示帮助。最后两行分别读取已保存的模拟输入和历史原件，输出到终端。

```powershell
$corePython = '.\.tools\b52\5.2\python\bin\python.exe'
& $corePython -I -B -S -W error -X utf8 '.\.tools\cpu-core-diagnostic\check.py' simulate
& $corePython -I -B -S -W error -X utf8 '.\.tools\cpu-core-diagnostic\core.py' --input '.\outputs\cpu-core\offline-20261213\simulated-03.json'
& $corePython -I -B -S -W error -X utf8 '.\.tools\cpu-core-diagnostic\core.py' --history
```

[core.py](core.py) 可加 `--save 名称`，只在 `outputs/cpu-core/` 新建同名 JSON，拒绝覆盖。名称使用英文字母、数字、下划线或短横线，以字母或数字开头。[history.py](history.py) 固定核对[历史索引](../../outputs/cpu-limit/review-20261213/artifact-index.json)的 SHA-256 文件摘要，再读取对应清单并核对原始计数、运行和采集身份。历史不足以重建三阶段。三份旧调度摘要只覆盖第一套预热的计分片段，单独保留，不扩展到整轮。

## 三阶段数据

[模拟输入](../../outputs/cpu-core/offline-20261213/simulated-03.json)展示 `cpu-core-v1` 格式。[diagnose.py](diagnose.py) 接受 `simulation` 或 `offline_import`，都只供诊断。导入结果附原始文件摘要。文件内部的声明不能独立证明实际执行过工作、改过功耗或完成硬件恢复。

- 同一 `sessionId` 和目标档 `powerW` 贯穿三个阶段。`topology` 以组号、组内编号和核心编号表示映射。`qpcFrequency` 表示主机单调时钟每秒的计数。`control` 按起点、设置请求、观察到设置、恢复请求、观察到恢复、终点的先后顺序限定三个窗口。本轮沿用原配对的 80 W 初值与恢复值，目标 60 或 75 W。
- `phases` 按 `before`、`applied`、`restored` 排列。`work` 保存相同工作量的文件摘要、单位数和线程数。每段同时保留完成单位数、起止时刻、交流状态、首末温度和可选策略记录。只接受已完成、每个逻辑处理器对应一个工作线程的对照。首末温度不能替代持续监控。
- [CycleSampler.cs](CycleSampler.cs) 按处理器地址顺序读取实际周期计数 APERF 和参考周期计数 MPERF，保存各次调用边界。调用方提供已经核验并打开的读取接口。每个编号用两次增量相除。物理核心和全体均用实际增量之和除以参考增量之和。`extraMs` 表示读取区间多覆盖的时间。周期比只能说明相对变化，不能直接换成有效频率或功耗。
- [ProcessorActivity.cs](ProcessorActivity.cs) 读取 Windows 性能计数器。忙碌时间包括该编号上的所有任务。性能限制百分比和原始标志对应区间末次读数。缺失保留为空。可选的 `scheduling` 按同一时段的时钟计数分出目标工作、其他工作、空闲和未知。丢失事件时不使用调度占比，部分未知会进入缺失清单。工具不会启动系统跟踪。
- `belowPeers` 表示周期比低于当段中位数至少 1.0。`dropFromBefore` 比较设置后与设置前的同一编号。`stillLowerAfterRestore` 要求设置后、恢复后均比设置前低至少 1.0。该分界取自[历史分布](../../outputs/cpu-limit/review-20261213/processor-crosscheck.json)中两簇数据的空隙，只用于描述明显差异。报告还保留实际差值，以便检查较小变化。

## 五秒检查的范围

[本次计划](../../outputs/cpu-core/checks/9be09b5681d94716b445696b509904e8/plan.json)只检查拓扑和 Windows 性能计数器。`check.py prepare` 仅生成文件，本次已准备。`record` 留给用户另行确认的一次普通权限检查。它核对计划摘要及十个输入文件，在计划目录保留原始帧、退出信息和单次标记。前台默认不执行该操作。未获授权时不运行。

短检查调用 [ActivityCheck.cs](ActivityCheck.cs)，首次建立基线，约每秒再读一次，共六次。`jointBusyIntervals` 统计同时覆盖全部编号的忙碌区间。没有共同区间时保留报告并返回失败，只有部分区间时列出覆盖数。性能限制字段可以缺失。该检查不读取周期寄存器，不启动负载、调整功耗或更改系统设置。三阶段带载执行尚未接入。

## 构建与测试

[build_offline.py](build_offline.py) 使用工程的 .NET 工具和离线包源，输出及缓存都在 `.build/ccd/`。独立程序的 `--self-test` 是三组模拟自测，`--simulate` 生成三阶段样本，`--simulate-check` 生成五秒检查的模拟帧。以下两条命令用于从源码重新构建和验证。重新构建后须核对已绑定的文件摘要。

```powershell
& $corePython -I -B -S -W error -X utf8 '.\.tools\cpu-core-diagnostic\build_offline.py'
& $corePython -I -B -S -W error -X utf8 '.\.tools\cpu-core-diagnostic\test_core.py'
```
