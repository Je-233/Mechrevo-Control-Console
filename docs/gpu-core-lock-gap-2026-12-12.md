# GPU 核心锁频还缺哪些证据（2026-12-12）

**NVIDIA 有只读接口能报告显卡是否显式锁频，但这台 RTX 3050 Laptop 的原始状态仍未知。** CUDA 13.4 起的 CUPTI 可以查询锁定类别。它不返回目标频率或上下限，本机能否调用也尚未验证。现阶段可以测量当前设置下的表现，仍不开放锁频写入、逐档扫描或正式推荐。

锁频规定显卡核心允许使用的频率或范围。偏移是在原有频率基础上增减的数值。以下用 MHz（兆赫）表示频率。NVML 是 NVIDIA 的管理与监测库，NVAPI 是其显卡驱动接口。

## 已实测和已接线的部分

| 项目 | 现有证据及含义 |
| --- | --- |
| 瞬时图形频率 | 11 月 21 日[独立 Direct3D 试跑](main-measurement-workflow-2026-11-20.md#联合窗口本机试跑)约 7,155 批次/秒。所选 NVML 帧记录约一秒平均功耗 50.288 W、瞬时频率 1965 MHz。一次读数不能证明整个窗口都锁在该频率。 |
| 请求标签 | [游戏模式共同入口](../src/PerformanceTuner.Core/CpuGpuMeasurement.cs)在 CPU 完整退出、清理与恢复核验通过、检查点保存成功且未取消后，才进入 [GPU 阶段](../.tools/main-measurement-2026-11-20/gpu-calibration/GpuAppStage.cs)。这里的 `RequestedClockMHz` 为空，表示没请求目标，原先是否锁频仍未知。独立阶段即使有目标也只记标签。[采集端](../.tools/main-measurement-2026-11-20/gpu-calibration/GpuCalibrationEntry.cs)写入 `ControlVerified=false`、`FormalEligible=false`。 |
| 核心偏移 | 11 月 20 日 [NVAPI 只读记录](official-offset-real-channel-2026-11-20.md)中，P0 图形域配置为 +70 MHz。这是相对调整量，不能推断当时处于 P0、实际频率或锁频目标。旧 GCU 档案值来自另一时点，不能据此判断两边同步。 |
| 核心锁频 | [正式扫描](../src/PerformanceTuner.Core/RunController.cs)在开始前要求原锁频读回为正值。[主窗口](../src/PerformanceTuner.App/MainWindow.xaml.cs)仍将正式硬件会话、恢复监护和官方偏移会话设为不可用。独立试跑不能验收整条 CPU→GPU 流程。 |

[平均频率计算](../src/PerformanceTuner.Core/StageClockEvidence.cs)已接入[报告读取](../.tools/main-measurement-2026-11-20/gpu-calibration/GpuStageReport.cs)。只有同轮、同卡、同负载的样本覆盖整个计分窗，且已验证每个读数代表的时间区间和采样间隔，才可按时间加权。当前采集缺少这份证据，`ActualAverageClockMHz` 保持 `null`。即使以后算出均频，也仍需单独读回锁频设置。

## 两条途径分别能证明什么

- **机械革命官方控制台（GCU）**。[既有原生记录](gcu-native-gpu-disassembly-2026-11-16.md)发现核心和显存各有锁频导出。[调用方核查](gcu-native-lock-consumers-2026-11-16.md)和[厂家资料检索](gcu-official-sdk-public-sources-2026-11-17.md)未确认可用的核心锁频接口。[返回值复核](gcu-native-gpu-return-tail-2026-11-16.md)只解释了正常返回路径，不能证明写入成功。[当前档案的偏移保存](official-offset-write-decision-2026-11-20.md)也不能证明驱动已应用，或其他模式已同步。
- **NVIDIA 驱动**。[NVML 读取器](../src/PerformanceTuner.App/NvmlGpuTelemetryReader.cs)只接遥测和身份查询。NVAPI 曾读到偏移，但[两份公开头文件核查](gcu-native-lock-public-contract-review-2026-11-16.md)未能对应 GCU 的锁频结构和派发目标。[偏移的单位和读回规则](gcu-native-gpu-unit-readback-2026-11-16.md)不能套给锁频。这些结果仅限已查版本，驱动直连能否独立支持本机仍未知，也不能据此承诺官方三档同步。

## NVIDIA 官方接口核查（2026-12-12）

### 哪个接口能报告未锁

NVIDIA 的 CUDA 性能分析接口 CUPTI 从 [CUDA 13.4](https://docs.nvidia.com/cupti/13.4.0/api/group__CUPTI__CLOCK__CONTROL__API.html) 起提供 [`cuptiClockControlGetStatus`](https://docs.nvidia.com/cupti/13.5.1/api/group__CUPTI__CLOCK__CONTROL__API.html)。它要求目标显卡上已有有效的 CUDA 上下文，查询驱动可见的整卡状态，可以反映其他工具建立的锁。查询本身不创建、接管或解除锁，也不报告锁的所有者。只有调用成功才能解释返回的枚举。

| CUPTI 返回值（省略 `CUPTI_CLOCK_CONTROL_STATUS_`） | 可以确认的内容 | 仍缺什么 |
| --- | --- | --- |
| `UNLOCKED` | 查询时驱动没有报告显式锁 | 频率仍可动态变化，不能推断偏移为零或所有设置均为默认值 |
| `LOCKED` | 驱动报告锁在固定档位 | 未给出核心域和目标 MHz |
| `LOCKED_TO_FLOOR` | 驱动报告锁定下限 | 未给出下限数值或完整区间 |
| `BOOST_ENABLED`、`BOOST_DISABLED` | 时钟控制中的 Boost 开关状态 | 保留原枚举，不能据此还原核心锁频范围 |
| 不支持、访问受限、其他失败或未知值 | 原状态未知 | 失败时输出参数保持原值，不能沿用上次结果 |

公开说明没有给出任意双边区间或仅设上限时对应哪个枚举。即使两次都读到 `LOCKED`，也无法判断目标 MHz 是否相同。CUPTI 的解除操作只针对本进程通过 CUPTI 建立的锁，不能据此恢复外部原锁。

### 哪些数值容易被误认成原锁频

核对了 [NVML R620 更新记录](https://docs.nvidia.com/deploy/nvml-api/620/change-log.html)以及 [2026-12-07 发布的 CUDA 13.5.1 清单](https://developer.download.nvidia.com/compute/cuda/redist/redistrib_13.5.1.json)。按清单核验 Windows x64 的 [NVML 13.5.79](https://developer.download.nvidia.com/compute/cuda/redist/cuda_nvml_dev/windows-x86_64/cuda_nvml_dev-windows-x86_64-13.5.79-archive.zip) 和 [CUPTI 13.5.76](https://developer.download.nvidia.com/compute/cuda/redist/cuda_cupti/windows-x86_64/cuda_cupti-windows-x86_64-13.5.76-archive.zip) 压缩包 SHA-256，仅在内存中读取头文件。所查 `nvml.h`、查询列表和字段表中未找到 `nvmlDeviceGetGpuLockedClocks` 或能同时区分未锁、读出原锁频上下限的等价接口。结论限于所查公开版本。

| 公开入口 | 返回内容和限制 |
| --- | --- |
| [NVML 频率查询](https://docs.nvidia.com/deploy/nvml-api/620/api/group__nvmlDeviceQueries.html)与[时钟枚举](https://docs.nvidia.com/deploy/nvml-api/620/api/group__nvmlDeviceEnums.html) | `nvmlDeviceGetClockInfo` 读当前 MHz。`nvmlDeviceGetClock` 可选当前值、已弃用的应用时钟目标与默认值、厂商 Boost 上限。`nvmlDeviceGetSupportedGraphicsClocks` 列出给定显存时钟下可选的图形频率，不能说明选中了哪一项。 |
| [NVML 性能档和偏移](https://docs.nvidia.com/deploy/nvml-api/620/api/group__nvmlDeviceQueries.html#nvmlDeviceGetCurrentClockFreqs__nvmlDevice_t.nvmlDeviceCurrentClockFreqs_tP) | `nvmlDeviceGetCurrentClockFreqs` 和 `nvmlDeviceGetPerformanceModes` 的 `nvclockmin/max` 属于性能档，包含偏移影响。`nvmlDeviceGetMinMaxClockOfPState` 查指定性能状态的范围。`nvmlDeviceGetClockOffsets` 查该状态和时钟域的当前及最小、最大偏移量（MHz）。这些上下限都没有被定义为用户锁频请求。 |
| [NVML 状态和事件](https://docs.nvidia.com/deploy/nvml-api/620/api/group__nvmlClocksEventReasons.html) | `nvmlDeviceGetAdaptiveClockInfoStatus` 查自适应时钟开关，`nvmlDeviceGetClkMonStatus` 查频率监视器故障，后者要求特权。`nvmlDeviceGetCurrentClocksEventReasons` 查限制频率的原因。旧 `UserDefinedClocks` 是已弃用的应用时钟原因别名，原因未触发不能证明未锁。 |
| [NVML 字段表](https://docs.nvidia.com/deploy/nvml-api/620/api/group__nvmlFieldValueEnums.html)与[批量读取](https://docs.nvidia.com/deploy/nvml-api/620/api/group__nvmlFieldValueQueries.html) | Windows `nvml.h` 中 `NVML_FI_MAX=311` 是编号上界。80、81 是应用及基础时钟策略计数，74、76、269–271 是时钟事件累计时间，272 是功率同步平衡用的频率累计值，298、299 描述显存时钟切换。均不提供核心锁频上下限。`nvmlDeviceGetFieldValues` 总体成功仍需逐项检查 `nvmlReturn`。 |
| [nvidia-smi 手册](https://docs.nvidia.com/deploy/nvidia-smi/index.html)（更新记录至 v620） | `Clocks`、`Applications Clocks`、`Max Clocks`、`Supported Clocks` 和 `Clock Policy` 分别描述当前、应用、最大、可选频率和自动调频策略。锁定模式和目标范围见设置说明，显存锁定能力信息只描述显存。手册将 `clocks` 子命令的细节留给本地帮助，本轮未调用。`N/A`、不支持或无权限均不能解释为未锁。 |
| [NVAPI 公开头文件](https://github.com/NVIDIA/nvapi/blob/51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e/nvapi.h#L5471-L5603)及[接口表](https://github.com/NVIDIA/nvapi/blob/51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e/nvapi_interface.h#L126-L132) | `NvAPI_GPU_GetAllClockFrequencies` 返回当前、基础或 Boost 频率（kHz）。[`NvAPI_GPU_GetPstates20`](https://github.com/NVIDIA/nvapi/blob/51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e/nvapi.h#L1170-L1200) 描述性能档频率与偏移。R595 起的 `NvAPI_GPU_GetOverclockStatus` 只报告是否检测到用户超频。未见返回原核心锁定区间的公开声明。 |
| CUPTI 包内的 NVPerf | `include/nvperf_target.h` 第 41、391–433 行将 `NVPW_*` 标为弃用。`NVPW_Device_GetClockStatus` 的结构只有状态和档位枚举描述时钟，未提供 MHz 上下限。现行 CUPTI 查询声明见 `include/cupti_profiler_target.h` 第 688–747 行。 |

[NVML 设备控制](https://docs.nvidia.com/deploy/nvml-api/620/api/group__nvmlDeviceCommands.html)中的 `nvmlDeviceSetGpuLockedClocks` 接收最小、最大 MHz 或一对符号限值。`nvmlDeviceResetGpuLockedClocks` 恢复默认设置，不能找回未知的原约束。两者都属于需要管理员权限的写操作，适用条件是 Volta 或更新且获完整支持的设备。`nvmlDeviceGetAPIRestriction` 的公开枚举仅覆盖应用时钟和自动 Boost 的设置权限，无法预判核心锁频权限。

### 本机身份和适用条件

11 月 20 日的 [NVML 记录](main-measurement-workflow-2026-11-20-verification.json)和 [NVAPI 记录](official-offset-gpu-read-2026-11-20-verification.json)各枚举到一张卡。NVML 记录 `0000:01:00`，两边总线、设备号、设备 ID `0x25A210DE` 和子系统 ID `0x11401D05` 相符。已在内存中核对[旧工程归档](../Archive/README.md)的 `nvml-power-result.json`、`gpu-channel-probe-result.json`、`sources-and-verification.json`，三份 SHA-256 均与归档清单相符。

[当时的 NVML 库](../.tools/main-measurement-2026-11-20/README.md#gpu-功耗单次读取2026-11-20)文件版本为 `8.17.15.9186`，摘要与读取器固定值一致。旧记录引用的 `13.4.92` 是头文件版本。两者都不能代替本次的[显示驱动版本和 NVML 运行库版本](https://docs.nvidia.com/deploy/nvml-api/620/api/group__nvmlSystemQueries.html)。本轮仅查资料，未确认当前显卡实例、驱动、CUPTI 安装情况、调用权限或锁频状态。

- [RTX 3050 Laptop 属于 Ampere](https://www.nvidia.com/en-us/geforce/laptops/30-series/)，满足 Volta 及以后这一代际条件。[NVML 支持范围](https://docs.nvidia.com/deploy/nvml-api/620/nvml-api-reference.html)对 GeForce 仅承诺有限支持，不能据架构或曾读到遥测推定锁频功能可用。
- [CUPTI 平台说明](https://docs.nvidia.com/cupti/13.5.1/main/main.html#reproducibility-fixed-clock)列出配有独显的 Windows 和 Linux 桌面平台。列明排除的移动平台有 L4T、QNX、Android，不能仅凭型号含 Laptop 就排除 Windows 笔记本，也没有本型号逐项支持保证。查询可能受访问限制，文档未保证普通用户必能读取。BOOST 锁定通常需提权是写入条件。
- [CUPTI 兼容性要求](https://docs.nvidia.com/cupti/13.5.1/main/main.html#cupti-compatibility-and-requirements)和 [CUDA 驱动分支表](https://docs.nvidia.com/cuda/cuda-toolkit-release-notes/index.html#cuda-driver)将 CUDA 13.4、13.5 分别对应到 R615、R620。分支对应关系和 CUDA 13.x 通用兼容下限都不足以确定该查询在本机的最低可用驱动版本。

## 缺口与拒绝条件

| 环节 | 需要的证据及处理 |
| --- | --- |
| 机型与通道 | [首版范围](superpowers/specs/2026-11-15-performance-sweet-spot-design.md)限机械革命 Z3 Air GM5TGEO、i5-11400H、RTX 3050 Laptop。现有 NVML 核对 Windows x64、库摘要、唯一设备及 PCI 身份，[Direct3D](../.tools/main-measurement-2026-11-20/gpu-calibration/Direct3DCalibrationLoad.cs)核对适配器和 LUID。还须确认所选控制通道适用的[驱动和接口版本](superpowers/plans/2026-12-02-formal-current-identity.md)、权限、目标显卡和实际模式。任一不明就拒绝写入，不能按枚举顺序猜卡。 |
| 写前与设置 | 先区分原本未锁、已锁及其目标或范围、状态未知。现有扫描无法用正值表示未锁，不能拿瞬时值补位。缺少原状态、核心域、单位、有效范围与步进、安全标定、固定偏移来源或独立恢复能力时，不开始扫描。 |
| 写后读回 | 需从同一显卡独立读回实际锁定状态和目标，确认偏移、显存及其他非目标项保持。仅返回成功、档案已保存或频率碰巧接近均不够。读回不符、遥测失效、温控或供电异常时停止负载，进入[带冲突检查的恢复流程](../src/PerformanceTuner.Core/HardwareContracts.cs)。 |
| 解除与恢复 | 原先未锁要确认已解除，原先已锁要恢复原约束并复读。不能把归零、恢复默认、[卸载库](gcu-native-gpu-cleanup-disassembly-2026-11-16.md)或进程退出当作恢复。正常结束、取消和异常均需核验。外部切档或改参时停止，不覆盖他人修改。恢复未确认则保留证据，拒绝后续写入和[正式推荐](../src/PerformanceTuner.Core/RecommendationEligibility.cs)。 |

## 如何判断原状态能否恢复

[硬件快照](../src/PerformanceTuner.Core/HardwareContracts.cs)用可为空的单个整数保存 `GpuLockedClockMHz`。[扫描入口](../src/PerformanceTuner.Core/RunController.cs)第 175–177 行拒绝空值和非正数。即使将来接口能报告未锁或上下限，现有入口也缺少对应的表达方式。这会影响恢复，核对时要分别记录以下结果。

| 厂家接口的只读答复 | 结束后需要验证的状态 |
| --- | --- |
| 明确未锁 | 确认已解除本轮约束，原偏移保持 |
| 明确已锁，返回目标或上下限 | 逐项恢复原约束并核对，不能只执行解除 |
| 只返回锁定类别，缺少目标或完整范围 | 记录已知类别，无法重建原设置，维持禁写 |
| 只返回瞬时频率、可选频率列表，或读回不可用 | 原状态未知，维持禁写 |

下一步若单独安排只读实机验证，先核对同卡身份、驱动和 CUPTI 版本、普通权限及 CUDA 上下文，再记录一次 `cuptiClockControlGetStatus` 的返回码和有效枚举。该验证只能回答本机能否读取状态类别。没有独立的目标值读回证据时，继续保留当前设置下的测量，不用试写或重置推断原状态。
