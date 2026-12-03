# APERF/MPERF 计分边界采集可行性

日期：2026-11-25

状态：离线接口与产品路径审查；没有改动产品采集器、频率字段契约或硬件。

## 问题

已批准的 `ActualAverageClockMHz` 契约要求工作负载声明处理器集合 `S`，并要求每个成员的 APERF、MPERF 增量都覆盖完全相同的 `scoreStart` 至 `scoreEnd`。本记录判断在当前 Windows/PawnIO 采集路径中，能否把实际 MSR 读数严格绑定到这两个计分边界。

## 当前产品路径

- `CpuCalibrationCapture.Capture` 在第一批计分负载前设置 `scoreStart`，在最后一批完成后设置 `scoreEnd`。负载 `CpuHashLoad` 使用 12 个 `Parallel.For` lane，但没有把 lane 固定或映射到逻辑处理器，因此当前流程没有可靠的 `S`。见 [`CpuCalibrationCapture.cs`](../../../.tools/main-measurement-2026-11-20/cpu-calibration/CpuCalibrationCapture.cs) 和 [`CpuHashLoad.cs`](../../../.tools/main-measurement-2026-11-20/cpu-calibration/CpuHashLoad.cs)。
- 能力诊断按逻辑处理器固定采样线程，但每个处理器先后通过独立的 PawnIO 调用读取 APERF 和 MPERF；两次读取各有自己的调用边界。它是计分窗口外的诊断，不能填补计分端点。见 [`CpuCapabilityProbe.cs`](../../../.tools/main-measurement-2026-11-20/cpu-temperature/CpuCapabilityProbe.cs)。
- 离线计算器只接受每处理器一个 `StartTimestamp` 和 `EndTimestamp`，并要求其与计分窗口完全相等；它不能证明实际硬件读取发生在被填入的时刻。见 [`ActualClockAggregation.cs`](../../../src/PerformanceTuner.Core/ActualClockAggregation.cs)。

## 软件同步方案的边界

- **顺序 PawnIO 或直接 `RDMSR`：** 每次读取一个 MSR；每个处理器的 APERF 和 MPERF 也分别读取。时间戳可以界定每次调用，但读数时刻不同，因此两种计数不会因共享变量或同一外围时间戳而变成同一硬件端点。
- **每处理器独立线程 / handle 加同步屏障：** 可减少调度错开并测量实际偏差，但每个处理器仍要执行独立的 APERF、MPERF 读取。屏障同步的是软件流程，不会锁存 MSR。它不能证明严格相同的全局起止点；当前 SDK 的多 handle 并发安全也未获保证。
- **Windows `KeIpiGenericCall`：** IPI 屏障可使所有目标处理器进入广播回调并等待回调完成，是收紧回调开始分散程度的办法。回调仍在各核分别执行 MSR 读取；微软没有承诺这些回调在同一时钟周期执行，也没有定义 IPI 触发的 APERF/MPERF 硬件快照。即使在回调里记录每核时间戳，也只是得到可审计的偏差，不是共同锁存端点。
- **内存屏障或 QPC：** `KeMemoryBarrier` 约束内存操作的排序，不冻结处理器计数器。QPC 可为读取调用记时，不会触发或锁存 MSR 值。它们都不能补上硬件端点证据。
- **PerfLib V2 `Processor Information`：** 提供批次时间戳和逐 CPU 性能计数，但微软没有把字段映射到原始 APERF/MPERF，也没有说明样本时间戳等于应用的计分起止点；性能计数器不适合每秒超过一次的采集。详见[候选来源审查](2026-11-25-aperf-mperf-source-audit.md)。

## 结论与建议

在本次审查的公开接口及工程实现中，没有找到能同时证明以下事项的来源：读取 APERF 与 MPERF 的实际硬件端点、跨处理器共同端点，以及这些端点与 `scoreStart` / `scoreEnd` 完全重合。IPI 或并行读取可以降低和记录软件读取偏差，但不能据此把近似窗口标成严格窗口。

继续保持严格契约时，`ActualAverageClockMHz` 应留空，正式 CPU 测算保持 `Unavailable`，现有计算器继续作为离线规则实现，不接入生产采样。若未来决定接受读数时差，需要另行修订字段语义，记录 APERF/MPERF 各自及逐处理器的真实时间边界，并建立经批准的误差模型；不能把它伪装成当前严格字段。若要保留严格语义，则需要找到有架构或厂商保证的硬件计数器锁存接口，目前没有此类证据。

本轮没有实现内核驱动、运行构建或测试、加载驱动、运行硬件探针、使用管理员权限或修改产品代码。

## 依据

- Microsoft：[`KeIpiGenericCall`](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/nf-wdm-keipigenericcall) 和 [`KIPI_BROADCAST_WORKER`](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/nc-wdm-kipi_broadcast_worker)，说明广播屏障、回调与 IPI_LEVEL 约束。
- Microsoft：[`KeMemoryBarrier`](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/nf-wdm-kememorybarrier)，说明内存操作排序语义；[`KeQueryPerformanceCounter`](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/nf-wdm-kequeryperformancecounter) 及[高分辨率时间戳说明](https://learn.microsoft.com/en-us/windows/win32/sysinfo/acquiring-high-resolution-time-stamps)，说明 QPC 用于计时。
- Microsoft：[`__readmsr`](https://learn.microsoft.com/en-us/cpp/intrinsics/readmsr)，说明该 intrinsic 读取一个指定 MSR 且只能用于内核模式。
- Intel：[64 and IA-32 Architectures Software Developer's Manual, Volume 3B](https://cdrdv2-public.intel.com/929360/253669-093-sdm-vol-3b.pdf) 与 [Volume 4](https://cdrdv2.intel.com/v1/dl/getContent/671098)，定义逐逻辑处理器 APERF/MPERF MSR，并分别说明通过 `RDMSR` 读取；没有给出跨核心共同锁存保证。

