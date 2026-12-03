# Blender 温控等待时间记录 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task.

**Goal:** 给现有温控检查补可关联的等待开始、await返回和实际判定now，证明快读取/慢等待分支与100ms边界，保持原安全要求。

**Architecture:** 在现有 suite trace 中追加轻量时间记录；沿用 TimeProvider 与结束后的 manifest/log writer。可控假定时器只存在于离线测试，生产仍使用 PeriodicTimer。

**Tech Stack:** C# / .NET / 现有控制台离线测试套件。

**Spec:** 用户批准的最小范围及 .tools/blender/temperature-gap-investigation-2026-11-26/README.md 的“下一步最小范围”。

## Global Constraints

- 只在当前工程内写入；不提交、不推送；不改写或删除历史实机证据和旧 DLL。
- 本轮只做离线改动和合成数据验证，不运行 Blender、launcher、CPU 负载、硬件探针、UAC 或联网。
- 保持 MaximumTemperatureSampleAge=100ms、MaximumTemperatureCheckInterval=100ms、TemperatureCheckInterval=50ms、StopTemperatureCelsius=85；四轮预热/三轮计分及清理流程不变。
- 间隔仍比较上一 DTS BeforeTimestamp 到当前判定 now；正好100ms允许，超过100ms停止。
- 新记录使用现有 TimeProvider 单调时钟与 TimestampFrequency，await 返回表示续体观察时间，不是实际定时器触发点；没有发生的阶段必须为 null。
- 正式 CPU 扫描仍为 Unavailable，当前没有新的实机许可。

## Review Focus

- 失败时的 now 和等待边界丢失：用真正挂起后的长等待用例及最终 JSON/log 断言。
- 把读取慢误当等待慢：断言 DTS调用快速、年龄有效及明确间隔错误。
- 100ms端点算错：包含两次调用成本，100允许/101拒绝。
- 初始/启动后没有await却伪造时间：断言等待字段为空，保留有效判定。
- 测试在CreateTimer内同步完成导致假覆盖：显式挂起后推进，连续触发周期。

---

### Task 1: 温控等待和判定时间记录及离线测试

**Files:**
- Modify: .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCapture.cs
- Modify: .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCaptureLog.cs
- Test: tests/PerformanceTuner.Core.Tests/BlenderOpenDataCaptureTests.cs
- 可在 tests/PerformanceTuner.Core.Tests/BlenderOpenDataEntryTests.cs 补最终输出断言（如果采集测试已覆盖真实 writer，则无需改该文件）。
- 控制器负责根 README/AGENTS、校准器/Blender/调查 README、CPU 就绪记录及此计划收尾，实施代理不得并发修改这些文档。

**Interfaces:**
- 在 capture 文件内新增简单记录类 BlenderSafetyCheckTiming，包含 long? WaitStartedTimestamp、long? WaitReturnedTimestamp、long? DecisionTimestamp、int? TemperatureCheckIndex。TemperatureCheckIndex 为对应 suite.TemperatureChecks 的1起始序号；未读取时为空。suite.SafetyCheckTimings 为 List<BlenderSafetyCheckTiming>。
- 两个非等待检查也留记录，但两个等待字段均为空。周期检查在 await 前把记录加入列表并记录 WaitStartedTimestamp，await 成功返回后立即记录 WaitReturnedTimestamp；取消/未到达阶段保持 null，不伪造边界。
- CheckSuiteSafety 复用同一条记录，实际读到温度后设置索引；保持原判断顺序，在现有 now 取得处赋 DecisionTimestamp，然后做原样的年龄/间隔/温度判断。失败记录也必须保留。不要额外读硬件或重复读取时钟替代实际 now。
- manifest 通过现有 writer 输出所有记录；文本日志结束后按 suite+记录序号显示等待开始/返回/判定和温度索引，缺值写“未发生”。不在采样期间写文件，不另加运行时调度/GC/ETW事件或调度修改。

- [x] Step 1: TDD，先补最终 writer 的缺字段 RED 断言，可通过 JsonDocument 访问新字段以让旧源码仍编译。保存有效失败原因。
- [x] Step 2: 增加可控假时钟/周期触发，只在测试显式推进时触发 callback；从 ExecuteAsync 返回未完成 Task 后才触发 tick，不能在 CreateTimer 内推进来冒充周期等待。默认旧替身行为保持兼容。
- [x] Step 3: 覆盖快速读取但延迟等待（至少一个正常周期后延迟130ms）、真实比较恰好100ms、刚超过100ms（假时钟最小步长1ms）以及非等待/null字段。每次DTS仍快速，错误必须为检查间隔而非样本过期；失败后无摘要、无计分/后续轮次、恰好一次终止并完成DTS/EMI清理，不能自动重跑。100ms边界包含前次读取时长和本次读取/判定开销，测试用字面期望而非重复生产公式。
- [x] Step 4: 实现最小记录和文本输出，聚焦用例 GREEN；最终 JSON 与文本须可关联到触发失败的读数/时钟频率。
- [x] Step 5: 使用工程 .tools/dotnet/dotnet.exe 与账本 build-environment.json，--no-restore，分别构建 Tests 与 CpuCalibration Release，输出到本轮日志目录新位置；运行全部离线测试一次，保留 stdout/stderr/退出码/源码及产物摘要。不运行 CpuCalibration.dll 的采集入口。
- [ ] Step 6: 自审，写 task-1-report.md。控制器核验后进行任务复审、文档同步与一次最终整体复审。

## 验证状态

本轮新增5项均通过；完整离线428/428（52项Blender）。Tests/CpuCalibration两项Release构建0警告/0错误。独立审查待完成；新记录没有实机验证。执行偏差见本轮账本execution-deviation.md。
