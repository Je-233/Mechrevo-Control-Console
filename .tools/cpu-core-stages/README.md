# CPU 逐核心三阶段对照

[校准与控制联动验收](../../outputs/cpu-core/calibration-flow-20261215/result-report.md) · [两档场景与原始报告](../../outputs/cpu-core/calibration-flow-20261215/README.md)

这个离线工具用合成记录比较 80 W 基线、单个 60 W 或 75 W 目标档、恢复 80 W 时的处理器表现。所有命令都只处理模拟数据。没有连接现场控制、传感器或实际负载的命令。

[校准模拟验收](../../outputs/cpu-core/workload-calibration-20261214/result-report.md) · [三阶段存档验收](../../outputs/cpu-core/contract-implementation-20261214/result-report.md) · [60 W 存档](../../outputs/cpu-core/contract-implementation-20261214/v2/archive-60.json) · [75 W 存档](../../outputs/cpu-core/contract-implementation-20261214/v2/archive-75.json) · [执行与校准设计](../../docs/superpowers/specs/cpu-core-three-stage-execution-and-calibration-2026-12-14.md)

## 在工程根目录运行

需要重新构建时，用工程自带的 Python 运行 `build_offline.py`。它使用本地 .NET 和离线包源，把构建和缓存放在 `.build/cst/`。

```powershell
$corePython = '.\.tools\b52\5.2\python\bin\python.exe'
& $corePython -I -B -S -W error -X utf8 '.\.tools\cpu-core-stages\build_offline.py'
$coreDotnet = '.\.tools\dotnet\dotnet.exe'
$coreStages = '.\.build\cst\bin\CpuCoreStages\Release\net10.0\CpuCoreStages.dll'
& $coreDotnet $coreStages --self-test
& $coreDotnet $coreStages --simulate
& $coreDotnet $coreStages --simulate-evidence 60 | & $coreDotnet $coreStages --replay-simulation 60
& $coreDotnet $coreStages --simulate-calibration 60
& $coreDotnet $coreStages --simulate-calibration 75
& $coreDotnet $coreStages --simulate-calibration-flow 60 target-cancelled
& $coreDotnet $coreStages --simulate-calibration-flow 75 hot-cleanup-missing
Get-Content -Raw -LiteralPath '.\outputs\cpu-core\contract-implementation-20261214\v2\archive-75.json' | & $coreDotnet $coreStages --replay-simulation 75
```

| 命令 | 结果 |
| --- | --- |
| `--self-test` | 执行九组离线自测，含校准计算、连续温控、控制顺序和条件恢复。 |
| `--simulate` | 保留旧的 60 W 比较结果格式 `cpu-core-stages-result-v1`，供原调用方读取。 |
| `--simulate-evidence [60或75]` | 输出一份格式 2 的模拟存档，省略档位时默认 60。只写标准输出，保存时请用新文件名。 |
| `--simulate-calibration [60或75]` | 用固定合成输入演示 12,000 单位试跑、候选数计算及三阶段重复性判断，省略档位时默认 60。它不执行哈希工作、读取传感器或操作控制器。 |
| `--simulate-calibration-flow 60或75 场景名` | 两个参数必填。输出该档位单个场景的校准、控制、切档错误和温控停止记录。只用内置样例，见下表。 |
| `--replay-simulation 60或75` | 从标准输入读入格式 2 存档，对照指定档位的固定模拟计划重算结果。 |

退出码 0 表示命令处理成功。回放时，只有 `flow.status=completed` 且 `comparison` 非空才有完整对照。有效的中断记录也能读回，查看 `flow.status`、`stopReason`、`errors` 和 `flow.recovery`，此时 `comparison` 为空。回放拒绝无效输入时返回 1，标准错误给出原因，标准输出为空。参数不支持时返回 2。空参数只显示帮助。

## 校准和控制联动

[联动模拟](CalibrationFlow.cs)让[三阶段控制流程](ThreePhaseFlow.cs)按实际到达的步骤调用[校准计算](WorkloadCalibration.cs)。`--simulate-calibration` 仍输出原有格式。新命令的退出码 0 只表示生成了报告，模拟失败也会正常输出。档位和场景名必须精确匹配，不支持的参数返回 2。

| 场景名 | 模拟情况 |
| --- | --- |
| `success`、`response-lost` | 正常完成，或恢复响应丢失但读回完整匹配原值。 |
| `preflight-failed`、`start-hot`、`baseline-failed`、`before-apply-cancelled` | 预检拒绝、首温 81°C、基线超时、切档前取消。均不申请目标档。 |
| `apply-unknown`、`apply-gap`、`before-target-cancelled`、`idle-unknown` | 目标读回未知、切档漏采、目标工作前取消、取消后无法确认空闲。 |
| `target-failed`、`target-cancelled`、`target-hot`、`target-slow`、`target-unstable` | 目标档完成数不足、取消、持续高温、耗时过长或三次波动超限。 |
| `workers-unsettled`、`cleanup-missing`、`hot-workers-unsettled`、`hot-cleanup-missing` | 线程未退出或清理未确认，后两种还发生高温停止。均阻止恢复请求。 |
| `restore-conflict`、`restore-unknown`、`restore-original`、`readback-unknown` | 恢复前发生冲突、状态不明、已是原值，或发出恢复请求后无法确认结果。 |
| `restore-hot`、`restore-hot-unknown`、`restore-cancelled`、`restored-failed` | 恢复切档时持续高温且读回已知或未知、第三段前取消、第三段超时。 |
| `close-failed`、`evidence-failed`、`history-failed` | 九次验证后关闭、保存或历史检查失败。留下九次记录，拒绝采用单位数。 |

看 `flow.status` 判断整轮状态，`flow.recovery` 和 `flow.restore` 分别记录恢复结论、恢复前观察、是否请求及请求后读回。`flow.events` 按顺序列出控制步骤。`calibration.phases[].runs` 包含已经开始的重复，包括中断的那次。`safetyStop` 给出从模拟开始计的毫秒数和当时读数，缺样时读数为空。`transitionError` 单列切档期间的温控错误。校准中断即使观察到恢复也不会继续第三段。

## 读取校准模拟结果

查看 [60 W 示例](../../outputs/cpu-core/workload-calibration-20261214/calibration-60.json)或 [75 W 示例](../../outputs/cpu-core/workload-calibration-20261214/calibration-75.json)中的 `calibration`。`candidateUnits` 表示试跑推算的总量，`unitsPerThread` 是每个线程分到的单位数。只有 `status=completed` 才有 `acceptedUnits`。失败或停止时该字段为空，`stopReason` 说明原因，后续未开始的阶段标记为 `not_started`。校准输出只用于核对合成数据，不能作为三阶段回放命令的存档。

样例假设 12,000 单位用时 3 秒。按 4 秒目标推算得到 16,000，向下取到 12 的倍数后为 15,996，每个线程分到 1,333。两档使用相同的合成耗时。每个阶段分别计算三次耗时的极差，即最大值减最小值，再除以中位数得到波动比例。

## 存档与兼容性

`schemaVersion=2` 同时用于外层存档和各段结果。`kind=cpu_core_three_phase_v1` 标识固定模拟任务。`controlSha256` 是控制记录和切换期温控样本的 SHA-256 校验值。每段另有请求与结果校验值。读回时按工具的 JSON 字段顺序和序列化规则复算，并核对预期的阶段、采集编号、档位、工作量与处理器映射。校验值用于发现内容变化，不能证明真实设备状态或数据来源。

两份[旧版记录](../../outputs/cpu-core/contract-implementation-20261214/cli-review/cli-checks.json)缺少控制校验值，处理器读取时间也有重叠。带控制校验值但仍标为格式 1 的过渡样例同样按旧版处理。新版识别旧档后给出 `Legacy simulation archive v1` 提示，保留原件，需用 `--simulate-evidence` 重新生成独立样例。不要直接改旧档版本号。另一个[逐核心 Python 分析器](../cpu-core-diagnostic/README.md)使用 `cpu-core-v1` 输入，和此处的存档、比较结果分开使用。

## 比较内容

- 要求三个阶段使用同一运行编号、处理器映射、12 个工作线程、工作量摘要和完成单位数。目标档只接受 60 W 或 75 W，控制顺序按 80 → 目标档 → 80 检查。
- 使用 Windows 返回的处理器组和核心掩码映射物理核心，不依据处理器编号相邻关系猜测。核心编号只在该次映射内有效。
- 每个逻辑处理器以及每个物理核心分别按实际周期总增量除以参考周期总增量计算。周期比仅用于比较，不换算有效 MHz 或瓦数。
- 将 Windows 报告的忙碌时间、性能限制百分比和原始标志与相同阶段的周期比并列。忙碌百分比包含该处理器上的所有工作，不能据此区分测量线程与后台任务。缺少的值保留为空并列入 `missing`，错误码继续保留。
- 当前阶段入口没有采集系统调度事件，因此每阶段都明确列出 `scheduling` 缺项。工具不启动 WPR/ETW，不解释原始标志对应的具体硬件原因。

阶段验证还要求交流供电读数、温度样本、最高温度与检查间隔符合现有规则。50 毫秒目标、100 毫秒间隔上限、起始温度高于 80°C 拒绝、达到 95°C 或持续 90°C 满 10 秒停止均未放宽。报告固定 `formalEligible=false`，不提供计分功耗或硬件原因结论。

## 证据与范围

[阶段协议](PhaseEvidenceProtocol.cs)按顺序接受三段回执，已取消、失败或保存出错后就停止接收。中途停止必须有原因。单纯缺少后续记录会被拒绝。模拟状态流独立记录设置请求、状态观察、工作线程退出和清理，只有满足恢复条件时才模拟一次恢复请求。`originalConfirmed` 表示模拟中观察到原值，`recoveryConfirmed` 和 `hardwareVerified` 均为假。

[连续温控回放](ContinuousSafety.cs)从前次读取开始计到本次作出判断，切档期间不重置。`PhasePlan` 检查读取顺序、首末计数、温控样本及活动读数。活动窗口缺失不能生成格式 2 完整比较。单项读数缺失仍保留错误码和空值。回放使用同一模拟时钟，严格检查 100 毫秒及持续高温边界。

[工作量校准模拟](WorkloadCalibration.cs)按高精度计时器（QPC）的整数计数和频率计算。先检查原始估算是否在 12,000 至 480,000 之间，再向下取整。单次验证超过 12 秒且不超过 15 秒，判为验收失败。超过 15 秒、取消、触发温控、工作线程未退出、清理未确认或单位数不符时停止。极差不超过中位数的 10% 才通过。失败后不重试或缩减工作量。

模拟从试跑开始每 50 毫秒安排一次温控读数，同一监控状态跨越九次验证和两段各 100 毫秒的模拟切档间隔。[校准自测](WorkloadCalibrationTests.cs)还会注入缺样、断电和高温。模拟仅判读输入，不能证明实机能及时停止。[线程绑定](GuardedWork.cs)和[传感器](StageSensors.cs)仅用替身验证。实际工作量、切档和恢复仍待现场验证。

[设计阶段说明原文](../../outputs/cpu-core/contract-implementation-20261214/before/.tools/cpu-core-stages/README.md) · [原型验收](../../outputs/cpu-core/stages-implementation-20261214/result-report.md) · [安全与恢复设计](../../docs/superpowers/specs/cpu-core-three-stage-field-safety-2026-12-14.md)
