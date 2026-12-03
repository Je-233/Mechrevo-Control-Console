# GPU只读采样组件与CPU指标核对（2026-11-20）

> 使用 executing-plans 与 test-driven-development；并行子代理仅做CPU静态证据。延续用户已授权的原始性能测算方案，工作区内实现，不创建工作树、不提交。已有一次实机GPU读取许可已消费，本阶段不调用硬件。

**Goal:** 把已验证的NVML只读流程转换为可测试的C#采样组件，为后续真实测量窗口提供单位明确的读数；补齐CPU指标及初始化的静态证据。
**Architecture:** 平台代码放App，核心保持不依赖硬件DLL。NvmlGpuTelemetryReader显式Open后Read，Close返回Shutdown状态并卸载；默认VM不自动打开它。测试链接同一源码并只注入INvmlApi替身。时间使用TimeProvider的单调计时，标记每轮读取跨度，不假装三项同步或判定安全/新鲜。
**Tech Stack:** 现有.NET 10/C#、NativeLibrary与Marshal，无新依赖。
**Spec:** ../specs/2026-11-15-performance-sweet-spot-design.md；本次NVML只读结果与工具目录来源。

## 选择与范围

直接C#调用已核NVML，免除产品依赖Python子进程；仅保留现有一次性Python探针作为历史证据。使用固定系统DLL SHA、唯一GPU和已核PCI身份。单位mW转W、GRAPHICS=0频率MHz、GPU=0温度℃；功耗约一秒平均。每次Read只调用各传感器一次，不重试；失败返回null采样及原函数/状态码。不能从本组件推导模式、偏移、温控安全、CPU数据或完整控制能力。

## Task 1: 实现最小正式读取组件

Files: src/PerformanceTuner.App/NvmlGpuTelemetryReader.cs；tests/PerformanceTuner.Core.Tests/NvmlGpuTelemetryTests.cs、Program.cs、PerformanceTuner.Core.Tests.csproj。
Interface: public sealed NvmlGpuTelemetryReader : IDisposable；public static HardwareResult<NvmlGpuTelemetryReader> Open()；Read()返回HardwareResult<NvmlGpuSample>；Close()返回ControlResult且幂等。内部Open(INvmlApi, TimeProvider)只供替身。NvmlGpuSample包括PowerW、GraphicsClockMHz、TemperatureC、ReadStartedTimestamp、ReadCompletedTimestamp、TimestampFrequency、PowerAveragingPeriod；不提供IsSafe/IsFresh断言。

- [x] 先注册单卡单位换算/时间、枚举及PCI不符、原生失败、结束失败、已关闭读取及PCI结构测试；用最小待实现入口观察预期失败。
- [x] 实现Reader和唯一动态库绑定；初始化失败不Shutdown，成功初始化之后均配对Shutdown；释放库不掩盖清理失败。
- [x] 工程内Tests BuildOnly+纯替身用例；对原生DLL不做加载测试。

## Task 2: 静态CPU后续核对（与Task1独立）

- [x] 子代理只读固定哈希Intel SDK的ClientMonitor/XtuMonitorData元数据及MonitoringLibrary指定方法IL，最多两层直接调用；单位/ID/缓存/初始化副作用分开报告。不执行目标。

## Task 3: 复核与交付

- [x] 独立代码审查；完整离线回归和App Dev BuildOnly（仅必要次数）；保留日志。
- [x] 同步根README/AGENTS、工具README及交付记录，明确真实采样窗口/负载/控制/恢复/监护仍缺，不解锁真实测算。

## Review Focus

- 固定库、唯一设备与PCI门槛必须在传感器读取前完成。
- 不支持或失败不能补零或复用前一帧；读数为0且status=0则保持真实0。
- 单调时间只证明调用区间，不宣称驱动缓存更新时间；功耗平均时间写明。
- 所有成功Initialize路径配对Shutdown，关闭失败不能伪装成功；构造不自动采集。
- 本次编译/替身测试不加载NVML、Intel或运行GUI/负载，旧Probe结果不能覆写。

## Progress

Plan recorded; no shared code interfaces with CPU static evidence task. Existing264-test baseline and known hashes retained. User scope takes precedence over skill commit/worktree defaults.

Task 1: complete — 13新用例，首个单位/时间用例RED→GREEN；全量277/277，Tests和App Dev BuildOnly均0警告0错误。独立静态审查无确定问题；Task2 CPU资源声明映射已核，实际值/服务端语义仍缺。

Task 2 scope clarification: first39-method/two-layer evidence已独立复核。为完成明确映射入口，继续定点读取已定位CreateClientMonitor、MonitorMetadataManager.Initialize/.ctor和MonitoringLibrary.cctor，以及其两层直接映射辅助；仅允许被点名资源，不扩展为全资源扫描，不运行目标。原静态证据保持。

Task 2: complete — 原39方法记录及新增21方法体，唯一点名资源中3项ID/单位声明已确认；主线程重解析与原证据一致，并独立比对方法原字节和资源记录。未运行目标，CPU实测不在本阶段。
Task 3: complete — 独立审查无确定问题，277/277纯替身，Tests/App Dev均0警告0错误，文档与验证JSON已同步。完整真实测算仍待负载、窗口标定、CPU服务语义及控制恢复监护接线。
