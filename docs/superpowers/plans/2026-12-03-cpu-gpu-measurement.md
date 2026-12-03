# CPU GPU 共同测量入口 Implementation Plan
> REQUIRED SUB-SKILL: subagent-driven-development / executing-plans; 用户已批准执行，连续完成。
**Goal:** 一个可调用且接入主界面的顺序 CPU+GPU 测量、统一结果及读回。
**Architecture:** Core 共同类型与协调器，沿用 CPU 提升助手与 GPU 采集主体，App runner 保存共同结果，VM/UI 展示。
**Tech Stack:** C#/.NET10/WinUI3；无新依赖。
**Spec:** ../specs/2026-12-03-cpu-gpu-measurement-design.md

## Global Constraints
仅本工程 D 盘写入；无硬件、负载、GUI、UAC、联网、提交推送。最多3代理。新 .build/cg 与 .build/cge，不覆盖 .build/gm。保留正式推荐门禁。
## Review Focus
- WorkStarted/退出码不是完成判据，缺三场景七轮或恢复证据拒绝 GPU。
- CPU 已结束但保存失败/用户停止不继续 GPU。
- 同一 RunId、独立 CaptureId，拒绝读回拼接记录。
- VM 停止/退出等待恢复，未知恢复锁定后续写入。
- 旧 GPU 阶段记录可读，新当前设置结果不伪造目标频率。

## Task 1 数据通道（子代理）
新增 Core/CpuGpuMeasurement.cs（类型/顺序门槛），App/CpuGpuMeasurementRunner.cs（保存/读回/展示），GPU/GpuAppStage.cs（公开窄适配），CpuControl.Windows/CpuGpuStageHost.cs（公开主程序适配）。修改 GamePl1AppStage 增加 RunId 重载；GPU record 版本2允许 RequestedClockMHz=null，版本1仍读且只允许正目标，旧CLI正数保持。
接口：
- public sealed record CpuGpuRunRequest(Guid RunId, OperatingMode Mode); 仅Gaming。
- public sealed record GpuMeasurementResult(Guid RunId, Guid CaptureId, string ResultPath, bool Completed, bool Cancelled, double? BatchesPerSecond, double? GpuPowerW, double? CpuPowerW, uint? MaximumTemperatureC, uint? GraphicsClockMHz, string? WorkloadVersion, IReadOnlyList<string> Errors); 正式资格=false、实际平均频率=null。
- public sealed record CpuGpuRunResult(CpuGpuRunRequest Request, string Status, GamePl1Result? Cpu, GpuMeasurementResult? Gpu, string? Error); bool RecoveryBlocked，bool Completed，FormalEligible=false（只读计算）。
- App internal interface ICpuGpuMeasurementRunner { Task<CpuGpuRunResult> RunAsync(Guid runId, Action<string> progress, CancellationToken token); Task<CpuGpuRunResult> ReadAsync(Guid runId); string ResultPath(Guid runId); }
- App internal sealed class CpuGpuMeasurementRunner 实现上接口；构造注入 CPU/GPU 委托和工程根用于替身；生产 main window 用 CpuGpuStageHost.RunCpuAsync / RunGpuAsync。
- App internal static class CpuGpuMeasurementText { static string Describe(CpuGpuRunResult result, string path); } VM用此显示真实分列摘要。
- Host public RunCpuAsync(Guid,CancellationToken)→Task<GamePl1Result>；RunGpuAsync→Task<GpuMeasurementResult>。GPU引用放Host工程并屏蔽向App传递重复遥测类型。
- [x] 先最小可编译骨架与失败用例，RED；实现再GREEN。
- [x] 数据通道、原入口兼容、结果文件与读取边界；新增 CpuGpuMeasurementTests.cs。
- [x] GPU 当前设置包装及版本兼容；扩展 GpuStageTests；注入假采集贯通。
- [x] 离线 Tests/GPU/Host 构建，精确新用例；写 task-1.md。
Task1 不修改 MainViewModel/MainWindow；测试csproj/Program 由子代理统一注册包括稍后主代理新增 VM 测试。不修改根文档或 Verify.ps1。

## Task 2 界面（主代理，与Task1独立文件）
MainViewModel 增加 optional ICpuGpuMeasurementRunner? cpuGpuRunner=null（参数末尾）、状态/停止/读回/互斥；MainWindow组装runner及主面板按钮和结果文本。复用退出恢复确认，不开放推荐。
- [x] CpuGpuViewModelTests 写RED；实现运行/停止/退出等待/加载测试GREEN。
- [x] 主程序Release，精确筛选旧回归；独立审查一次与实质修复。
- [x] 更新README/AGENTS/目录说明/计划，保存差异/验证记录；明确未实机。

## 完成记录

2026-12-03，离线实现完成。独立审查发现的启动历史门槛、外轮GPU污染共同记录、原件路径关联均已修复；只读复核确认，并补修恢复锁定时的查看入口。修后188/188相关用例、6/6合成数据只读CLI；Tests/App Release零警告错误，App引用链同时构建CPU助手/GPU。详见../../../.tools/cpu-gpu-measurement-20261203/README.md。未运行真实设备、连续负载、GUI或UAC，正式多档扫描/锁频/平均频率/推荐不在本批完成范围。

