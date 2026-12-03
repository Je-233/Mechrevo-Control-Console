# APERF/MPERF 同窗采集可行性评估

日期：2026-11-25

状态：只读工程文件评估；未修改采集器或硬件采样契约。

## 问题

已批准的 [CPU 实测平均频率契约](2026-11-24-actual-average-clock-contract-design.md)要求工作负载声明逻辑处理器集合 `S`。对 `S` 中每个成员，APERF 和 MPERF 的增量都必须从计分开始计到计分结束。任何成员缺项、错窗或数据无效，整个 `ActualAverageClockMHz` 都留空。本评估检查当前能力探针和 CPU 短测能否共同提供这些输入。

## 当前实现证据

- 能力探针依次读完所有逻辑处理器，按设定等待 500 ms，再依次读第二轮。每到一个处理器，先固定采样线程，再用两次独立的 PawnIO `ioctl_read_msr` 调用先读 APERF、后读 MPERF。时间戳取在每个调用前后，只能界定实际读数发生的区间。这两轮采样独立于短测计分。见 [`CpuCapabilityProbe.cs`](../../../.tools/main-measurement-2026-11-20/cpu-temperature/CpuCapabilityProbe.cs)（第 95、180–195、236–252 行）和 [`NativePawnIo.cs`](../../../.tools/main-measurement-2026-11-20/cpu-temperature/NativePawnIo.cs)（第 62–73 行）。
- 短测在第一个计分批次之前记录 `scoreStart`，在最后一个计分批次之后记录 `scoreEnd`。默认调度器执行 12 个 `Parallel.For` 迭代，最大并行度为 12；迭代没有绑定或声明逻辑处理器 ID，不能用迭代数推断集合 `S`。见 [`CpuCalibrationCapture.cs`](../../../.tools/main-measurement-2026-11-20/cpu-calibration/CpuCalibrationCapture.cs)（第 83–92 行）和 [`CpuHashLoad.cs`](../../../.tools/main-measurement-2026-11-20/cpu-calibration/CpuHashLoad.cs)（第 8、24、40–57 行）。
- 纯计算器检查每条记录的 `StartTimestamp` 和 `EndTimestamp` 是否与传入的测量窗口完全相等；任一不等即返回 `null`。它只检查传入的数据，无法验证计数是否真的在所填时刻取得。见 [`ActualClockAggregation.cs`](../../../src/PerformanceTuner.Core/ActualClockAggregation.cs)（第 34–43 行）。
- 已审查的 PawnIO 接口一次只返回一个处理器的一个计数值。固定版本源码显示，同一句柄的 VM 执行区串行；独立句柄可能减少排队，但 SDK 没有承诺通用并发安全，调度延迟也仍然存在。这是源码结论，未验证运行中二进制的并发表现。见[并发审查](../../../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-concurrency-review-2026-11-24.md)和[多句柄可行性评估](../../../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-multi-handle-feasibility-2026-11-24.md)。

## 结论

当前路径不能提供 `S` 中所有处理器严格对齐计分起止点的计数增量。并行工作线程或同步屏障可能让各次调用靠得更近，但已审查的接口没有在共同计分边界上记录两种计数的保证。给各条读数填入相同的 `scoreStart` 和 `scoreEnd` 也不能补上这项证据。

这项结论限定于当前审阅的 PawnIO/MSR 实现与采样结构，不证明所有可能的硬件或内核接口都没有共同快照能力。现有两份实机样本只给出了处理器调用边界的保守共同覆盖范围，未在共同起止点读取计数，不能补作此类证据；详见[两份样本的窗口比较](../../../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-window-comparison-2026-11-24.md)。

## 可选方向

1. **保留严格同窗契约（推荐）。** 继续让产品频率字段为空，除非找到并验证能在共同边界取得计数的采集源。优点是保留字段表示“同一测量窗口”的含义；代价是当前 PawnIO 读数不能生成该字段。
2. **修改字段契约以接受有界时差或不同的逐核窗口语义。** 这需要单独定义时间误差如何影响聚合值、证明可接受边界并更新测试与报告证据。当前没有经批准的误差限值或误差模型，不能自行加入阈值，也不能以插值补齐计数。
3. **尝试每核独立 handle 与屏障并行读。** 这可能改变用户态跨度，但不能保证严格相同的 MSR 采样时刻；另需处理 SDK 并发未知、线程固定、取消和所有 handle 清理。因此它不是当前严格契约的充分方案，不建议现在实现或运行宿主实验。

## 建议的下一步

保留严格同窗契约和 `ActualAverageClockMHz=null`。Windows PerfLib V2 `Processor Information` 提供逐 CPU 原始性能计数和样本级时间戳，但微软只给出 `% Processor Performance` 通用的 `PERF_AVERAGE_BULK` 计数/基值区间公式；没有 APERF/MPERF 硬件映射或严格计分边界保证。因此该接口暂不能作为当前字段的数据源。更进一步，PawnIO/`RDMSR` 分别读取单个 MSR；`KeIpiGenericCall` 能同步广播回调，却没有硬件原子锁存保证，无法证明 APERF/MPERF 和跨核样本都精确覆盖 `scoreStart`/`scoreEnd`。详细证据见[候选来源审查](2026-11-25-aperf-mperf-source-audit.md)和[计分边界采集设计](2026-11-25-aperf-mperf-boundary-capture-design.md)。因此保持频率字段为空。若要继续实现字段，需要新发现具备硬件端点保证的来源，或另行修订字段语义接受有明确模型的读取时差；任何内核驱动原型或真实硬件验证都要单独评估与授权。本轮未构建、运行测试、读取硬件或使用管理员权限。
