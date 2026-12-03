# Direct3D GPU 测量阶段 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans. Steps use checkbox syntax.

**Goal:** 接通真实 Direct3D 单次测量、阶段身份、保存和只读报告。
**Architecture:** 共用现有采集主体，新命令包裹版本化阶段记录；旧标定结构保持，报告从文件解析。
**Tech Stack:** 现有 C#/.NET 10、Direct3D 11、NVML、EMI，不加依赖。
**Spec:** ../specs/2026-12-03-direct3d-gpu-stage-design.md

## Global Constraints
- 用户授权沿用 Direct3D，CPU 不修改；不写锁频、不冒充正式扫描或推荐。
- 保留现有时间窗口、温控、供电、校验、清理和评分算法。每次阶段调用只采现有一个窗口，不新增重复策略。
- 新记录始终 ControlVerified=false、FormalEligible=false、ActualAverageClockMHz=null；模式和目标 MHz 是请求标签。
- 写入仅 D 盘主工程；不做宿主硬件测试、真实负载、GUI、UAC，不联网，不提交推送。
- 同时最多 3 个代理含主代理；实施者不得再派子代理。
- 新构建 .build/gm、环境 .build/gme；不覆盖旧验收产物。
- 新报告只从已保存记录读取，文件冲突拒绝覆盖，越界/重解析路径拒绝；未完成保留原值。

## Review Focus
- 完成状态与取消、清理、末批验证、计分窗口互相一致。
- getter-only 的 Samples/Errors 读回时必须保留；JSON 缺必需数据不能默认为成功。
- 预热批数不进入成绩；窗口时间和得分不发生重新定义。
- 写文件失败必须明确失败，不能完成硬件后丢掉错误或覆盖旧结果。
- 只读与非法 CLI 分支在打开硬件之前分发。

## Task 1: GPU 阶段生产、存储和报告
**Files**
- 新建 gpu-calibration/GpuStage.cs：上下文、版本化记录、严格 CLI 参数解析。
- 新建 gpu-calibration/GpuCalibrationEntry.cs：从 Program 提取共享真实采集与运行保存。
- 新建 gpu-calibration/GpuStageReport.cs：阶段 JSON 输入边界及可读报告。
- 修改 gpu-calibration/Program.cs：保持旧两命令并分发新两命令。
- CalibrationTrace 只在确需序列化读回支持时最小修改，原采集算法不改变。
- 新建 tests/PerformanceTuner.Core.Tests/GpuStageTests.cs，修改测试 csproj/Program 注册。
- 更新/新建 GPU 目录 README；根 README/AGENTS 及父工具 README 由主代理统一维护。
以上 gpu-calibration 均位于 .tools/main-measurement-2026-11-20/。

**Interfaces**
- GpuStageContext 包含 RunId、OperatingMode、RequestedClockMHz、Stage、MeasurementIndex。
- GpuStageRecord 包含 FormatVersion=1、CaptureId、Context、Cancelled、Trace 及固定的资格/控制/平均频率字段；旧 CalibrationTrace 保持 snake_case JSON。
- GpuCalibrationEntry 提供可测试的 Run(string[] args, ...) 分发，测试注入采集 Action<CalibrationTrace,bool,CancellationToken>，生产默认调用当前真实主体。具体可选参数由实施者作最小安排。
- 新命令参数严格匹配设计；生产结果默认放当前校准目录 results/ 下，文件名 gpu-stage-<CaptureId>.json，CreateNew。
- Report 在参数与文件边界验证一次并生成 Markdown；不用通用提供者框架，不重复实现采集循环。

- [x] 先添加可运行的失败用例：新参数→采集→落盘→读回；非法参数不调用采集或创建结果。
- [x] 实现共用真实采集主体、新上下文/记录和分发，保留旧功能。
- [x] 实现报告并覆盖旧/缺失/不支持版本/矛盾完成数据、文件冲突/路径越界。
- [x] 使用现有假时钟/EMI/NVML 跑真实 GpuCalibrationCapture 循环，验证窗口及计分原值贯通，不使用真实硬件。
- [x] 验证取消/温停/断电/采样/校验/关闭失败保留部分数据而无成功成绩。
- [x] 跑新增用例与已审阅的 50 项相关替身回归；构建 Tests 与 GpuCalibration Release。
- [x] 自查改动并写 .tools/gpu-measurement-20261203/implementation.md，含 RED/GREEN 命令与日志路径。

## Task 2: 整合验收与交付
由主代理执行，复用 Task 1 的落盘记录和程序入口。
- [x] 检查真实 CLI 对合成文件的只读导出，以及非法参数拒绝路径。
- [x] 构建 App Release，确认未破坏原工程；不开程序。
- [x] 独立审查代码、数据含义及入口，修复实质问题并定向重验。
- [x] 同步 README/AGENTS/验证说明，保存差异与本轮结果，明确实机未验与剩余正式接入缺口。
