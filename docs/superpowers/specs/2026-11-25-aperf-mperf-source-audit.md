# APERF/MPERF 候选共同窗口来源离线审查

日期：2026-11-25

状态：只读工程源码、固件反编译结果与公开接口文档审查；仅补充本审查记录，未修改采集器或字段契约。

SoC Watch 与 VTune 的采样区间、计分边界和误差上界补充审查见[工具采样区间语义复核](2026-11-25-aperf-mperf-sampled-interval-semantics.md)。

## 审查标准

已批准的 CPU 字段契约要求：对工作负载声明的处理器集合 `S`，每个成员的 APERF 和 MPERF 增量都覆盖同一测量计分起止点。接口必须提供这些计数值及其时间边界；不能仅把邻近调用或估算时间戳标记成共同边界。

## 候选来源

| 来源 | 文档或实现所保证的内容 | 对严格同窗契约的判断 |
| --- | --- | --- |
| 当前 PawnIO `ioctl_read_msr` | 一次调用执行单个逻辑处理器的一个 MSR 读取；当前探针固定到一个处理器，先后读取 APERF 和 MPERF，并保留每次调用的前后时间戳。 | 不提供跨逻辑处理器快照；同一处理器上的 APERF/MPERF 也由两次独立调用读取。调用时间边界可描述各自读数范围，但不能证明它们共同覆盖相同的计分端点。见[实现评估](2026-11-25-aperf-mperf-common-window-feasibility.md)和[计分边界设计审查](2026-11-25-aperf-mperf-boundary-capture-design.md)。 |
| Windows PerfLib V2 `Processor Information` | `PerfQueryCounterData` 返回含样本级时间戳的 `PERF_DATA_HEADER`；微软示例以单个 `CpuPerfTimestamp` 对应一组逐 CPU 原始 `CpuPerfData`。`% Processor Performance` 是 `PERF_AVERAGE_BULK`，另有 `PERF_AVERAGE_BASE` 基值；微软对该通用计数类型的定义是两个样本的累计计数差除以累计操作基值差，未说明 Processor Information 字段的物理计数语义。性能计数器不适合每秒采集超过一次。 | 有 API 级共享样本时间戳的逐 CPU 原始字段，值得作为批量样本接口评估；但公开资料没有把 `ProcessorPerformance` 计数/基值定义为原始 `IA32_APERF`/`IA32_MPERF`，也没有承诺跨 CPU 硬件原子锁存或采样时刻与 `scoreStart`/`scoreEnd` 一致。它尚不能证明符合当前字段契约。固定提交的 `windows_exporter` 将第二原始值累计并命名为 `processorMPerf`，这是项目实现中的解释，不是微软对 MPERF 映射的保证。 |
| Windows `KeIpiGenericCall` | 系统向处理器发 IPI；各处理器到达屏障后，回调在 `IPI_LEVEL` 同步运行。微软文档说明回调同时运行，并列出高 IRQL 回调限制。 | 是最接近的“各处理器同时启动读取回调”方案，但不是 MSR 硬件快照。每个回调仍须分别读取本地 APERF、MPERF，实际读取时间存在差异；文档没有保证计数在共同计分边界锁存。因此不能满足当前严格契约，只可能成为未来经测量的有界偏差方案候选。 |
| Windows WPR/ETW PMU 采集 | 可在 ETW 事件发生时记录 PMC 值，或在 PMU 计数溢出时采样；事件、计数器映射及采样间隔受平台支持和配置影响。 | 文档没有说明它能在应用 `scoreStart`/`scoreEnd` 对每个 `S` 成员取得 APERF/MPERF 端点快照。现有资料不足以证明满足契约；不能把事件触发或周期采样等同于计分边界取数。 |
| `QueryThreadCycleTime` | 返回一个线程累计使用的 CPU 周期数，包含用户态和内核态；微软明确要求不要把它换算为经过时间。 | 不是逐逻辑处理器的 APERF/MPERF 计数，也不能替代字段要求的计数端点。 |
| 内核态 `__readmsr` / `RDMSR` | 微软说明 `__readmsr` 仅可用于内核模式；Intel 将 APERF 和 MPERF 定义为逐逻辑处理器 MSR。 | 内核驱动可以在当前处理器读取单个 MSR，但指令本身不提供跨处理器锁存。要读取多核仍需在各目标处理器执行代码；调用 IPI 不等于硬件同时取数。 |

## 扩展候选排查（2026-11-25）

- **直接清零 APERF/MPERF。** Intel 将 `IA32_APERF`、`IA32_MPERF` 定义为每逻辑处理器计数器，并允许分别写入；任一计数器自然溢出时两者会清零，但该溢出时刻不受短测计分边界控制。逐核分别写零会引入各自的起始时差，也没有跨处理器锁存保证。此做法还会改变其他软件可见的计数状态，属于硬件写入，不是只读取数方案；本轮没有写寄存器，也不建议仅为该字段引入清零。
- **Intel PMU 全局冻结。** `IA32_PERF_GLOBAL_CTRL` 控制通用性能监控计数器和固定功能计数器的启用位；架构定义的 APERF/MPERF 是独立 MSR，并不由这些使能位控制。因此停用 PMU 计数器或用 PMI 冻结 `PERF_GLOBAL_CTRL`，不能据此冻结 APERF/MPERF，也不能作为它们的共同锁存接口。
- **Intel PMT Telemetry Watcher。** Intel PMT 规范允许消费者选择遥测项、配置采样频率，并以全局时间戳描述 watcher；还定义阈值触发的动作（例如中断、流或快照）。规范明确指出样本不保证在同一准确时刻更新，软件不能假定所有样本在同一时刻冻结。通用规范和 Intel PMT 项目说明没有证明该笔记本暴露了 APERF/MPERF 遥测项，也没有说明可在应用的 `scoreStart` / `scoreEnd` 触发快照。工程内保存的 51 份反编译 DSL（48 份 BIOS 候选表、当前 DSDT、当前首张 SSDT 和一次额外的 Intel PerfTune 外部表对照输出）没有出现 `APERF`、`MPERF`、`APMT` 或 `PMT` 标识；现有 HWP 与 `_PSS` 对象不构成计数器快照证据。由于 BIOS 提取集合有已记录的完整性限制，字符串缺席仅说明这些反编译文本未提供线索，不证明固件中不存在未提取的接口。
- **Intel SoC Watch / VTune CPU Frequency。** SoC Watch 发布说明确认 `hw-cpu-pstate` 的 `Actual Avg` 来自 APERF/MPERF，按活动 C0 时间而非总收集时间统计；采样得到的 P-state residency 与此不同，且 v2020.5 起报告按逻辑线程而非物理核心合并。Windows 指南说明 snapshot 类一般在收集起止读取累计值、目标程序启动后开始采集并在程序退出/计时到期时结束，但没有明确证明 `Actual Avg` 表的逐线程计数端点或跨线程同步，也没有保证工具边界等于应用 `scoreStart` / `scoreEnd`。VTune 的 `CPU Frequency` 明确由 `clockcycles` 事件采到的 APERF/MPERF 计算，是相邻样本间的逻辑处理器平均频率；硬件事件采样具有统计误差，公开资料未给出其最坏墙钟采样间隔或相对计分边界的频率误差上界。暂停/恢复 API 对短工作负载不宜频繁使用，Frame API 标记区段但不停止区段外采样。两者适合另行定义工具区间/采样区间诊断指标，不能填当前严格契约字段；完整判断见[工具采样区间语义复核](2026-11-25-aperf-mperf-sampled-interval-semantics.md)。
- **Linux `perf_event_open` 的 MSR 事件组。** Linux 文档允许把同一 CPU 的多个事件组成一个调度单元；内核 MSR PMU 公开 APERF 与 MPERF 事件。这可让同一处理器上的事件在共同调度区间内比较，但每颗 CPU 仍是独立事件组，逐组启停或读取不是跨 CPU 原子边界，也不会自动绑定 Windows 短测的计分起止点。Linux `cpupower` 的 `mperf_monitor` 进一步选择在目标 CPU 上运行读取线程，以避免 MSR 读取引入的 IPI 延迟，并在该 CPU 上分别读取 APERF 与 MPERF；这保留的是每处理器自己的采样区间，而不是全 CPU 共同锁存。因此它既不是当前 Windows 产品路径的来源，也不满足严格的全集合共同端点契约；如果将来修订语义，可作为不同平台上“逐 CPU 共同计数区间”的研究方向。

## 结论

Windows PerfLib V2 `Processor Information` 能一次返回一组逐 CPU 原始性能计数，并带一个样本级时间戳；这证明它有批量采样结构。进一步核对微软的通用算法说明后，`PERF_AVERAGE_BULK` 只定义为两个样本间的计数差除以基值差（计数项/操作数）；Processor Information 的公开字段说明没有把这两项映射到 APERF/MPERF。微软资料也没有说明各处理器硬件值在共享时间戳对应的同一瞬间原子取得，或样本时间戳与短测计分边界对齐。性能计数器不适合每秒超过一次的采集。故该接口可支持按样本间隔研究 Windows 性能指标，但当前不能证明满足 `scoreStart`/`scoreEnd` 的严格 APERF/MPERF 契约。

`KeIpiGenericCall` 可同步广播回调并降低启动分散度，但微软没有承诺回调在同一时钟周期执行，也未定义 MSR 硬件锁存。每个回调仍分别执行 APERF、MPERF `RDMSR`，并且 workload 的用户态计分边界由独立流程记录。因此 IPI、QPC 时间戳、内存屏障或每核并发读取都不能单凭 API 保证严格端点重合；详见[计分边界采集设计](2026-11-25-aperf-mperf-boundary-capture-design.md)。WPR/ETW PMU 和线程周期时间接口也没有提供所需端点证据。

扩展排查仍没有找到同时满足以下条件的来源：架构或厂商保证的 APERF/MPERF 计数读取、覆盖工作负载集合 `S` 的跨处理器共同硬件端点、并与应用 `scoreStart` / `scoreEnd` 精确重合。此结论仅限于本次审阅的公开接口、51 份现有 ACPI 反编译文本和工程实现，不证明所有专用硬件或未来接口都不可能提供共同快照。PerfLib 没有字段映射或严格边界保证；PMT 没有本机 APERF/MPERF 映射或边界锁存证据；SoC Watch / VTune 提供可供单独定义的工具采集区间或相邻事件样本区间指标，但未提供计分端点保证，也没有给出相对计分窗口的误差上界；PMU 全局冻结不控制 APERF/MPERF；Linux 事件组仅限同一 CPU；直接清零是分处理器写入且不能作为只读快照。因此继续维持严格契约和 `ActualAverageClockMHz=null`。后续若要实现字段，需要发现具备硬件端点保证的新来源，或另行修订字段语义并事先定义可验证的时差/覆盖模型；任何驱动原型、构建、加载或硬件验证都需另行评估与授权。

## 依据

- Intel：[64 and IA-32 Architectures Software Developer's Manual, Volume 3B](https://cdrdv2-public.intel.com/929360/253669-093-sdm-vol-3b.pdf)，APERF/MPERF 定义：两者是逐逻辑处理器 MSR，仅目标处理器处于 C0 时计数。
- Intel：[64 and IA-32 Architectures Software Developer's Manual, Volume 3B](https://cdrdv2-public.intel.com/922488/253669-092-sdm-vol-3b.pdf) 与 [Volume 4](https://intel.com/content/dam/develop/external/us/en/documents/335592-sdm-vol-4.pdf)，定义 `IA32_APERF` / `IA32_MPERF` 的读/写清零属性，并说明任一计数器溢出时两者均清零。
- 同一 Intel Volume 4 的 `IA32_PERF_GLOBAL_CTRL` 项规定全局控制位仅使能通用/固定 PMU 计数器，可用于排除它作为 APERF/MPERF 冻结控制的候选。
- Intel：[Platform Monitoring Technology Technical Specification, Revision 3.4](https://cdrdv2-public.intel.com/710389/710389_Intel_Platform_Monitoring_Tech_TS_Rev_3_4.pdf) 与 [Intel-PMT 项目说明](https://github.com/intel/Intel-PMT)，说明 watcher 可配置遥测项、采样频率和全局时间戳；规范明确样本不保证同时更新，也不代表全局冻结；未给出本机 APERF/MPERF 映射或短测边界锁存保证。
- Intel：[SoC Watch for Windows User Guide](https://cdrdv2-public.intel.com/671133/intel-socwatch-user-guide-external-windows.pdf)、[Windows 发布说明](https://intel.com/content/www/us/en/developer/articles/release-notes/intel-soc-watch-release-notes.html)及[详细发布说明 PDF](https://intel.com/content/dam/develop/external/us/en/documents/release-notes-socwatch-windows-2-7-797107.pdf)，说明硬件累加器的起止快照、`hw-cpu-pstate` 的采样驻留率和 APERF/MPERF actual average frequency，以及以程序启动/退出控制 collection 的方法；文档未定义后者与程序内部计分边界的精确对应或跨核同步。
- Intel VTune：[CPU Metrics Reference](https://intel.com/content/www/us/en/docs/vtune-profiler/user-guide/2025-4/cpu-metrics-reference.html)，说明 CPU Frequency 用 `clockcycles` 事件采集 APERF/MPERF，并表示采样点之间的逻辑处理器平均频率。
- Linux：[perf_event_open(2)](https://kernel.org/doc/man-pages/online/pages/man2/perf_event_open.2.html)、[x86 MSR PMU 源码](https://github.com/torvalds/linux/blob/master/arch/x86/events/msr.c)与[`cpupower` mperf_monitor](https://github.com/torvalds/linux/blob/master/tools/power/cpupower/utils/idle_monitor/mperf_monitor.c)，说明事件组仅在单个 CPU 上作为调度单元、MSR PMU 含 APERF / MPERF 项，且 `cpupower` 将读取绑定在各自 CPU 以避免 IPI 延迟；这些实现没有提供跨 CPU 原子端点。
- Microsoft：[`KeIpiGenericCall`](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/nf-wdm-keipigenericcall) 与 [`KIPI_BROADCAST_WORKER`](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/nc-wdm-kipi_broadcast_worker)，说明处理器屏障、同时调用及 `IPI_LEVEL` 限制。
- Microsoft：[Using the PerfLib Functions to Consume Counter Data](https://learn.microsoft.com/en-us/windows/win32/perfctrs/using-the-perflib-functions-to-consume-counter-data)，展示 `Processor Information` 的逐 CPU 原始数据、样本级时间戳和 `PERF_AVERAGE_BULK` / `PERF_AVERAGE_BASE` 字段；同时说明性能计数器不适用于每秒一次以上的采集。
- Microsoft：[Calculating Counter Values](https://learn.microsoft.com/en-us/windows/win32/perfctrs/calculating-counter-values)，说明 `PERF_AVERAGE_BULK` 需要前后两个样本的计数值及基值来计算区间比率。
- Microsoft：[Counter Algorithm Counter Types](https://learn.microsoft.com/en-us/windows/win32/wmisdk/counter-algorithm-counter-types)，将 `PERF_AVERAGE_BULK` 定义为每次操作平均处理项数，强调其含义取决于具体计数项和基值；该通用定义本身没有规定 Processor Information 的硬件计数来源。
- `prometheus-community/windows_exporter` 固定提交 [`cpu.go`](https://github.com/prometheus-community/windows_exporter/blob/e08e78d9a45971941f029679594f868d1fe4dd7a/internal/collector/cpu/cpu.go) 与 [`types.go`](https://github.com/prometheus-community/windows_exporter/blob/e08e78d9a45971941f029679594f868d1fe4dd7a/internal/collector/cpu/types.go)，示例性地使用 PDH 原始模式，并把 `% Processor Performance` 的第二原始值累计命名为 `processorMPerf`；这只证明该项目的实现解释，不证明微软保证其等价于 MSR MPERF。
- Microsoft：[Recording Hardware Performance (PMU) Events](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/recording-pmu-events)，说明 WPR/ETW 事件触发记录和溢出采样方式。
- Microsoft：[`QueryThreadCycleTime`](https://learn.microsoft.com/en-us/windows/win32/api/realtimeapiset/nf-realtimeapiset-querythreadcycletime) 与 [`__readmsr`](https://learn.microsoft.com/en-us/cpp/intrinsics/readmsr)，说明线程周期计数的边界以及内核态 MSR 访问要求。

本轮只读取工作区源码、51 份现有 ACPI 反编译文本、公开源码及 Intel/Linux/Microsoft 文档，并补充本审查记录；未运行构建、测试、固件、硬件探针、PawnIO、MSR 或管理员操作，也未写寄存器。
