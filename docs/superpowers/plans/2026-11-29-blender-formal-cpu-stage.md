# Blender CPU阶段数据通道 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** 把显式运行/设置点身份贯通现有七轮采集、证据保存和读回逐轮展示，交付真实可调用的内部CPU阶段通道。

**Architecture:** 复用校准器现有采集与CreateNew发布链；新增最小阶段上下文和离线读回报告。不给缺实际频率/控制的记录创建有效MeasurementPoint，不修改正式RunReport或WinUI入口。

**Spec:** [设计](../specs/2026-11-29-blender-formal-cpu-stage-design.md)。用户已经选Blender正式CPU负载、每档及候选复测4+3；本实施只完成首批内部数据通道。

## Global Constraints

- 只工程内写；全部临时、构建、NuGet、obj/bin在工程内，用已安装.NET和离线包。
- 不运行真实采集、App、UAC、WPR、Blender/helper、硬件或网络，不提交推送、不做GPU或根Goal。
- 复用三场景4+3及既有温控，旧参考/诊断保持。请求功耗不能当实际控制，套级功耗不能当计分功耗，平均频率保持null，FormalEligible=false。
- 不回写旧证据/冻结产物；无有效HEAD，以本包before-change及diff作为审查基线。
- 一项完整实现任务集中交付，不另建通用schema、无生产者遥测接口或Unavailable转发类。子代理不派下级，根状态文档由主线程更新。

## Task 1: 阶段入口、证据身份与读回报告

**Files:**
- Create `.tools/main-measurement-2026-11-20/cpu-calibration/BlenderCpuStage.cs`（上下文及严格参数入口，保持小且CPU专用）。
- Create `.tools/main-measurement-2026-11-20/cpu-calibration/BlenderCpuStageReport.cs`（保存后manifest读取和Markdown导出）。
- Modify 同目录 `Program.cs`、`BlenderOpenDataCaptureEntry.cs`、`BlenderOpenDataCapture.cs`、`BlenderOpenDataCaptureLog.cs`。
- Create `tests/PerformanceTuner.Core.Tests/BlenderCpuStageTests.cs`；Modify 测试csproj与Program登记。
- 仅如直接复用需要才修改现有Blender测试fixture；不修改Core正式模型/控制器/App。

**Interfaces:**
- `internal enum BlenderCpuStagePhase { Scan, CandidateRetest, CombinedValidation }`。
- `internal sealed record BlenderCpuStageContext(Guid RunId, OperatingMode Mode, double RequestedPowerLimitW, BlenderCpuStagePhase Stage, int MeasurementIndex)`；固定工作负载标识 `blender-cpu-5.2.0-three-scenes-4w3s-v1`。字段不可在采集时换绑。
- 新采集命令固定形状：`--capture-blender-cpu-stage --run-id <guid> --mode <Office|Gaming|Turbo> --cpu-power-w <W> --stage <scan|candidate-retest|combined-validation> --measurement-index <positive-int>`。精确参数个数/顺序；GUID非空，功耗正有限，用InvariantCulture，序号正整数。模式映射既有中文档位标签，仅是调用者声明。
- 新读回命令：`--read-blender-cpu-stage --manifest <absolute-path> --output <absolute-markdown-path>`。只读已有manifest，输出工程内CreateNew。读回成功0、错误1、参数错误2；读取成功不表示正式可用。
- 在现有 `BlenderOpenDataCaptureEntry` 增加接收已校验context的stage路径，实测委托仍调用现有CollectCoreAsync/Reference。复用RunValidated主体，可增加可选context参数及目录前缀选择，不复制整个主体。新目录 `blender-cpu-stage-{captureGuid:N}`；context.RunId不能作为替代目录GUID。
- Trace新增可空StageContext，旧参考为空且序列化忽略null。新manifest保留当前schemaVersion与原始trace/流结构，额外上下文包含固定版本、请求身份及明确 `ControlVerified=false`、`FormalEligible=false`、`ActualAverageClockMHz=null`（可为context计算属性或manifest固定字段）。新增文本索引对应说明，旧路径无上下文时旧含义保持。
- 离线报告不接受无阶段上下文的旧参考记录。入口校验JSON版本/必要字段和类型、上下文及轮次形状后映射成报告；不建立第二套流/温控验收器。报告包含输入绝对路径和SHA256、运行/阶段/序号/请求功耗、全部预热/计分行、三场景原值、套级功耗和缺失频率说明、捕获状态/错误。只在完整4+3、三场景成功且原summary存在时显示已记录的后三轮统计；缺轮/取消/失败显示不完整，不补0，不把展示称正式验收。未知/冲突的轮次、非有限成绩明确拒绝或保留为无效，不能误报完整。

**Steps:**

- [x] 保存所有待改既有文件的改前副本，记录新文件清单；工程内建立单一隔离构建环境。
- [x] 添加最小RED用例，先证明旧入口拒绝新合法命令且不调用capture，再实现新入口；新成员出现后扩展具体行为用例。不得仅凭编译失败当RED。
- [x] 验证有效stage命令实际把context传给采集并写入manifest/文本；不同逻辑RunId/功耗/scan和retest不能互相替换；采集GUID独立；无效参数不创建目录/调用负载。
- [x] 复用既有完整trace及进程替身；验证实际生产入口仍调用Reference七轮，保留4预热/3计分及三场景。验证取消/异常的部分trace保留context、Summary不可误发布；保存冲突不覆盖、不报成功。
- [x] 实现新读回命令，从刚保存文件生成Markdown；测试完整报告单位/预热分离/慢轮保留、部分失败显示、旧参考拒绝、未知schema/身份拒绝、输出已存在/越界拒绝。仅边界一次校验，避免复制分析器。
- [x] 用工程内dotnet离线restore/build测试项目及校准器Release；定向GREEN后一次全套核心回归。已有Program只支持精确单测过滤，不改测试运行器接口。不运行任何真实采集命令。
- [x] 一次真实已构建校准器CLI读回合成stage manifest，并验证旧参考/坏参数不误启动capture；输入替身/合成证据明确标记，不能绑定历史真实成绩为新扫描。
- [x] 保存日志、改前/改后差异、变更清单和自查报告；交独立规格/质量审查。主线程同步相关README与AGENTS，保留历史，统一交付。

## 验证命令原则

使用`.tools/dotnet/dotnet.exe`和`.tools/build-environment/NuGet.Offline.Config`；隔离props导入根Directory.Build.props后覆写obj/bin，禁共享编译和遥测。Release构建加`--no-restore -p:UseSharedCompilation=false -p:BuildInParallel=false -nodeReuse:false -m:1`。测试运行已构建`PerformanceTuner.Core.Tests.dll --filter <精确名称>`；最终无参数一次全套。CLI只调用新只读报告入口，不运行采集入口。

## Review Focus

- 逻辑RunId与目录GUID被误换、扫描/复测与预热/计分混淆：身份贯通用例。
- 只新增模型但真实Program没有分发/现有capture不接context：入口与真实CLI读回用例。
- 取消后Summary或报告仍显示完整：部分失败/取消用例。
- 显示请求功耗/套级功耗/空频率为正式测量：报告字段和固定不可用声明用例。
- 新报告覆盖旧证据或接受缺身份历史：CreateNew/路径/旧格式用例。

下一批是实际计分边界遥测与可信控制恢复；本计划不扩展硬件或新现场，不自动解禁正式测算。
