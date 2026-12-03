# APERF/MPERF 工具采样区间语义复核

日期：2026-11-25

状态：基于 Intel SoC Watch、VTune 官方文档的离线审查；未运行工具、宿主采样或硬件探针，也未更改产品字段契约。

## 结论

`MeasurementPoint.ActualAverageClockMHz` 继续使用已批准定义：对工作负载声明的处理器集合 `S`，以覆盖同一个完整计分窗口的 APERF/MPERF 增量计算；缺项、重复、窗口不同或覆盖不完整时返回 `null`。SoC Watch 和 VTune 都提供有用的频率指标，但它们描述的是各自的采集区间或采样区间。公开资料没有证明这些区间与本项目的 `scoreStart` / `scoreEnd` 重合，也没有给出换算成计分窗口误差的可靠上界。

因此，现有证据可以支持另行定义“工具采集区间平均频率”或“事件采样区间频率”这类诊断指标；不能把它们直接填入当前产品字段。继续寻找其他公开工具接口已无明显收益。独立诊断记录格式已另行设计，见[APERF/MPERF 独立诊断记录格式](2026-11-25-aperf-mperf-diagnostic-record-format.md)；它不包括工具适配器或真实采集。

## SoC Watch

Intel Windows 发布说明区分了 `hw-cpu-pstate` 报告中的两类频率资料：P-state residency 是采样结果，以整个工具采集时间为分母；表中的 `Actual Avg` 则由 APERF/MPERF 寄存器得到，以活动 C0 时间为口径、排除 idle。发布说明还称 `hw-cpu-pstate` 已改为采样，并从 v2020.5 起按逻辑线程报告，而不是按物理核心合并。采样 residency 可能漏掉两次采样之间发生的状态变化；这不能与由 APERF/MPERF 得出的 `Actual Avg` 混为一谈。

Windows 用户指南把数据采集分为 traced、sampled 和 snapshot：snapshot 类指标通常在采集开始和结束时读取累计值；sampled 指标在采集期间重复读数，间隔缩短会提高状态变化捕获率并增加开销。用户指南未明确说明 `Actual Avg` 表的每个线程值是否确实以同一对 start/end snapshot 生成，也没有给出这些线程的原始 APERF/MPERF 值、各自读取时间戳或跨线程同步保证。因此，不能把指南对 snapshot 类的一般“高准确度”说明直接当成 `Actual Avg` 与应用计分端点对齐的保证。

工具可以围绕目标程序控制大致采集时段：默认在通过 `-p` 指定的程序启动后开始采集，`-s` 可延迟开始；采集会在计时到期、目标程序退出或 Ctrl+C 时结束，先到者为准。这定义的是 SoC Watch 的采集范围。目标程序的进程启动/退出和采集器开始/结束均不等于它内部的预热、`scoreStart`、`scoreEnd`；公开文档没有说明这些内部边界如何通知采集器，也没有给出采集边界到分数边界的最坏延迟。

所以，SoC Watch `Actual Avg` 是目前较有价值的**逐线程、APERF/MPERF 工具采集区间平均值候选**。若采集区间、线程集合及端点能够被额外证明与工作负载完全一致，它的计数口径可用于进一步评估；当前公开证据尚未证明这些条件。其 sampled P-state residency/Approximate Avg 更不能代替严格字段。

## VTune CPU Frequency

Intel VTune CPU Metrics Reference 将 `CPU Frequency` 定义为：在 `clockcycles` 事件采样时取得 APERF/MPERF，并计算两个样本之间的逻辑处理器平均频率。文档称采样间隔越小，指标越接近真实硬件频率。这说明该值属于**逐逻辑处理器的相邻事件样本区间平均值**，不是在应用打出计分边界标记时对 APERF/MPERF 做的硬件快照。

VTune 可以设置采样间隔，并可用 ITT Pause/Resume API 控制采集活动；官方 API 说明称约每秒一次是较合理的调用频率，明确不建议对短工作负载频繁调用。Frame API 用来标记重复代码段并把采样数据归入相应 frame；Intel 的说明指出 Frame 标记不会在 frame 外暂停采集。以上功能有助于定位目标区段，但都没有承诺在每个逻辑处理器的 `scoreStart` / `scoreEnd` 瞬间取得 APERF/MPERF 计数。

VTune 的采样间隔是采集设置，不是已公开保证的最大实际墙钟间隔。硬件事件采样依赖 PMU 溢出事件；VTune 文档还说明这类采样具有统计误差，目标运行时长估计会改变 event-based sampling 的倍率。文档没有给出 CPU Frequency 样本的最坏时间间隙、边界前后遗漏时长上限，或从样本误差换算成计分窗口频率误差的公式。起始/结束附近的样本区间也可能跨出计分窗口。

因此，VTune 可以形成有明确来源标记的**事件样本区间频率序列**；但只凭现有报告定义，不能声称该序列覆盖完整分数窗口，也不能建立产品可用的最大偏差。

## 误差边界判断

| 来源 | 能定义的区间 | 相对计分窗口的未解问题 | 已有公开误差上界 |
| --- | --- | --- | --- |
| SoC Watch `Actual Avg` | APERF/MPERF 得出的工具采集区间活动 C0 平均频率；`hw-cpu-pstate` 从 v2020.5 起按逻辑线程报告。 | 内部计分边界与工具进程/采集边界不等价；未公开每线程计数端点时间和跨线程端点偏差。 | 没有。指南对 snapshot 的一般描述未确认适用于该表的逐线程读数，也没有给出端点延迟上限。 |
| VTune `CPU Frequency` | 两个 `clockcycles` 事件样本之间的逐逻辑处理器平均频率。 | 文档未保证实际样本按固定墙钟间隔出现；端点区间可能越过计分窗口，也未保证所有线程都有覆盖完整计分区间的样本对。 | 没有。可配置的采样间隔不是文档承诺的最坏间隔，也没有频率误差换算界。 |

不能仅靠“采样间隔设得很短”得出误差阈值：这既不证明 start/end 与分数边界重合，也不限制实际样本间隔、跨线程错位或遗漏区段里的频率变化。要形成近似模型，至少需要另行规定并审查窗口覆盖率、实际最大边界偏移、各线程区间一致性、样本缺失处理和可接受误差；本轮没有这些规范或用户批准，故不新增任意阈值、插值或容差。

## 依据

- Intel：[SoC Watch for Windows User Guide](https://cdrdv2-public.intel.com/671133/intel-socwatch-user-guide-external-windows.pdf)；[Windows Release Notes 2.7](https://intel.com/content/dam/develop/external/us/en/documents/release-notes-socwatch-windows-2-7-797107.pdf)；[Windows Release Notes v2021.1（记录 v2020.5 `hw-cpu-pstate` 改按逻辑线程报告）](https://intel.com/content/dam/develop/external/us/en/documents/release_notes_socwatch_windows_v2021.1.pdf)；[SoC Watch command-line options](https://intel.com/content/www/us/en/docs/socwatch/user-guide/2020/intel-soc-watch-command-line-tool-options.html)。
- Intel：[VTune CPU Metrics Reference（当前版本）](https://intel.com/content/www/us/en/docs/vtune-profiler/user-guide/current/cpu-metrics-reference.html)；[Hardware Event-based Sampling Collection](https://intel.com/content/www/us/en/docs/vtune-profiler/user-guide/2026-1/hw-event-based-sampling-collection.html)；[Sample After Value](https://software.intel.com/content/www/us/en/develop/documentation/vtune-help/top/analyze-performance/custom-analysis/custom-analysis-options/sample-after-value.html)；[Sampling Interval](https://software.intel.com/content/www/us/en/develop/documentation/vtune-help/top/analyze-performance/control-data-collection/minimizing-collection-overhead.html)；[Managing Analysis Duration](https://software.intel.com/content/www/us/en/develop/documentation/vtune-help/top/command-line-interface/running-command-line-analysis/configuring-analysis-options-from-the-command-line/managing-analysis-duration-from-the-command-line.html)；[Collection Control API](https://software.intel.com/en-us/vtune-amplifier-help-collection-control-api)；[Frame API](https://www.intel.com/content/www/us/en/docs/vtune-profiler/user-guide/2023-0/frame-api.html)；[Intel 对 Pause/Resume 和 Frame API 区别的说明](https://community.intel.com/t5/Analyzers/Suppressing-ITT-messages/m-p/1294210)。
- 项目契约：[ActualAverageClockMHz 字段契约](2026-11-24-actual-average-clock-contract-design.md)；[APERF/MPERF 候选共同窗口来源审查](2026-11-25-aperf-mperf-source-audit.md)。

本轮只阅读工程内设计和公开文档，未安装或启动 SoC Watch/VTune，未运行宿主采样或硬件探针，未构建、测试或修改产品代码。
