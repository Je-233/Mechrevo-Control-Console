# APERF/MPERF 独立诊断记录格式

日期：2026-11-25

状态：离线数据格式设计；未实现采集器、未运行 SoC Watch/VTune，也未改变产品测量字段。

## 目的

将三个容易混淆的时间范围分开保存：应用实际计分的时间、工具整体采集的时间、每个逻辑处理器的频率读数或计数区间。这个记录只供独立诊断和来源比较，不是 `MeasurementPoint` 或正式报告的数据结构。

时间戳只能在同一个已知时钟域内直接比较。若应用计分器和工具使用不同计时来源，必须保留各自来源；没有经过验证的时钟对应关系时，窗口关系记为 `unknown`，不能从墙上时钟近似拼成相同端点。

## 记录内容

每次诊断记录包含以下部分：

| 部分 | 保存内容 | 规则 |
| --- | --- | --- |
| `run` | 唯一运行标识、记录格式版本、设备身份。 | 每次运行独立编号；不复用其他运行的计数、窗口或工具输出。 |
| `workload` | 负载名称/版本、分数含义、实际参与的逻辑处理器集合。 | 处理器以 Windows 处理器组和组内编号表示；如果参与集合没有被负载明确报告，写 `null`，不得用机器全部处理器代替。 |
| `scoreWindow` | 计分器实际使用的起点、终点、时钟来源及刻度。 | 只抄录计分器边界；工具启动、进程启动或用户点击时间不能代填。边界取不到就写 `null`。 |
| `tool` | 工具名称、版本、采集模式、配置，以及工具报告的整体采集起止时间。 | 分开记录配置的计划时间与工具报告的实际时间；工具没有提供实际端点时保持 `null`。 |
| `processorObservations` | 按处理器保存的来源指标、值、单位、可能存在的采样/计数区间和原始证据引用。 | 每个逻辑处理器一条或多条观测；源报告没有提供字段时写 `null`，不得推算或复制其他处理器的时间。 |
| `clockCorrelation` | 不同时间戳来源之间是否有验证过的换算关系及其证据。 | 未验证时为 `unknown`；不得假设 UTC 时间戳与单调时钟精确对应。 |
| `windowAssessment` | 对各观测与计分窗口关系的审查结果和理由。 | 初始为 `unknown`。只有有可比较的边界证据时才标为完全相同、仅有交叠或不同；这个标签不自动改变产品字段资格。 |
| `evidenceFiles` | 工具原始导出、日志和审查文件的工程内相对路径及 SHA-256。 | 保留原始文件；摘要用于确认后续分析使用的是同一份证据。 |

## 建议 JSON 形状

下例展示字段结构，不是实测结果。处理器编号只是结构示例；`null` 表示工具或计分器没有提供可核实的值：

```json
{
  "schemaVersion": 1,
  "run": {
    "id": "",
    "recordedAtUtc": null,
    "device": {
      "processorModel": ""
    }
  },
  "workload": {
    "id": "",
    "version": "",
    "scoreDefinition": "",
    "logicalProcessorSet": null
  },
  "scoreWindow": {
    "clockDomain": null,
    "ticksPerSecond": null,
    "startTicks": null,
    "endTicks": null
  },
  "tool": {
    "name": "",
    "version": "",
    "mode": "",
    "configuration": {},
    "plannedWindow": null,
    "reportedCollectionWindow": null
  },
  "processorObservations": [
    {
      "processor": { "group": 0, "number": 0 },
      "metric": "socwatch_actual_avg",
      "value": null,
      "unit": "MHz",
      "metricInterval": null,
      "rawCounters": null,
      "sourceRecordRef": null
    }
  ],
  "clockCorrelation": {
    "status": "unknown",
    "method": null,
    "maximumUncertaintyNs": null,
    "evidenceRef": null
  },
  "windowAssessment": {
    "status": "unknown",
    "reason": "",
    "maximumBoundaryOffsetNs": null,
    "maximumFrequencyErrorMHz": null,
    "evidenceRefs": []
  },
  "evidenceFiles": []
}
```

`metricInterval` 记录 `{ "clockDomain", "startTicks", "endTicks", "basis" }`；`basis` 只能是 `tool_reported_interval`、`adjacent_event_samples` 或 `counter_delta_endpoints`。如果还保留原始计数，`rawCounters` 形状为 `{ "aperf": { "delta", "interval" }, "mperf": { "delta", "interval" } }`；两类计数分别保存端点，因为它们可能不是在同一时刻读取。若来源只报告一个平均频率却没有给出每处理器端点，就将 `metricInterval` 和 `rawCounters` 留空，并在 `windowAssessment.reason` 说明只有工具级范围或端点未公开。

`clockCorrelation.status` 只能是 `same_domain`、`verified_mapping` 或 `unknown`。只有时间戳来自同一时钟域或有可审计的精确映射时才比较区间；映射有无法消除的不确定度时，不能据此标成 `same_window`。

VTune 有多个采样区间时，每个处理器保存多条 `processorObservations`，并通过来源记录引用对应的事件样本对；不将采样点之间的数据汇总成覆盖整个计分窗口的值。SoC Watch 的 `Actual Avg` 按其报告的处理器维度保存，不能用工具采集起止时间伪造每个处理器的寄存器读取端点。

## 窗口审查标记

`windowAssessment.status` 使用以下值：

- `unknown`：边界缺失、时钟来源不同且没有验证过的换算，或来源语义不足。
- `same_window`：工作负载声明的每个处理器都恰好有一对有效计数增量；APERF 和 MPERF 各自的起止点都与计分窗口完全一致，且时间戳可以直接比较。缺项、重复项、额外处理器或任一端点不一致都不能标记为 `same_window`。
- `overlap_only`：证据只说明两个窗口有重叠，不能证明计数在相同端点取得。
- `different_window`：可比较的边界证据表明区间不同。

`maximumBoundaryOffsetNs` 以纳秒表示；`maximumFrequencyErrorMHz` 以 MHz 表示。两者默认保持 `null`，只有存在可复核的方法和证据时才填写；设置 VTune 采样间隔、SoC Watch 目标程序边界或人为容差本身不构成误差上界。

只有 `same_window` 且完整满足已批准的处理器集合、非零有效计数增量和 TSC 参考要求时，才可以把原始输入交给现有纯计算器评估。这个诊断记录本身不会填充 `ActualAverageClockMHz`，也不解除正式 CPU 测算的其他门槛。

## 尚未包含的工作

本设计没有创建 JSON Schema 校验器、采集器、工具适配器或真实运行记录；没有引入容差、插值、阈值或新的产品字段。若未来要运行 SoC Watch、VTune 或启动其他工作区外程序，需先说明程序路径、输入和输出位置并取得用户许可。

SoC Watch 的单次报告结构试采范围和执行前条件见[试采计划](../plans/2026-11-25-socwatch-report-shape-trial.md)；它尚未执行，也不包含管理员授权。
