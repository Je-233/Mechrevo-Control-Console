# 游戏75W持续高温保护实施计划

状态：用户已批准方案A，实现及609项离线验证、Tests/App构建已完成；独立整合审查已通过，无待修问题。
依据：../specs/2026-12-01-cpu-thermal-policy-design.md。

## 范围与约束
仅指定D盘工程；不创建工作树、不提交推送、不运行App/UAC/Blender/硬件。首套≤80°C；≥95°C立即停止；≥90°C连续10秒停止、有效读数<90°C清零。按单调时钟，每套启动前/后/循环共享起点；同套跨场景不中断，套间无样本不合并、不推断降温。保留4+3、三场景、无效/陈旧/超时/供电/取消/清理/恢复，其他入口85°C即时策略不变。

## 任务1：保护执行（子代理）
改动Capture/Entry及其测试。显式RunGaming75选择新策略，报告trace保存ThermalPolicy、suite保存ThermalStop。复用既有假时钟/进程/硬件替身。先证明旧行为不满足现场温度前缀，再覆盖95、连续10秒、9.999秒、89清零、跨场景与跨套、三处检查、异常优先、旧入口隔离。测试编译只使用本轮Verify脚本；主线程与代理串行构建。

## 任务2：报告与界面（主线程）
添加Core策略/停止记录类型与可选报告字段，串联原始manifest、文字日志、GamePl1摘要及UI。旧报告缺失字段保持null/旧版未记录；保持原完成判定。游戏入口显示80/95/90/10及4+3，CPU短测85文案保留。添加保存/读取/摘要/UI行为测试，不测试源码字符串。

## 任务3：离线整合与审查（主线程＋独立审查）
保存17个改前文件和哈希；本轮证据.tools/blender/thermal-policy-20261201/，构建.build/tp/、环境.build/tpe/。Tests/App Release离线还原及构建；定向新测试后完整允许离线集合一次，排除CpuHashLoadCompletesSmallBatch、CpuCalibrationPairsScoreAndEnergy。独立审查最终文件差异与策略接线，修实质问题、定向复验。同步README/AGENTS、设计状态和本轮结果，保留全部证据。

## 接口与冲突表
| 所有者 | 写入文件 | 共享接口 |
| --- | --- | --- |
| 子代理 | BlenderOpenDataCapture.cs、BlenderOpenDataCaptureEntry.cs、BlenderOpenDataCaptureTests.cs、BlenderOpenDataEntryTests.cs | trace.ThermalPolicy；suite.ThermalStop |
| 主线程 | Core/BlenderThermalPolicy.cs、GamePl1RunRecord.cs、BlenderGamePl1Stage.cs、BlenderOpenDataCaptureLog.cs、MainViewModel.cs、MainWindow.xaml、GamePl1RecordTests.cs、文档及构建包 | public不可变策略/停止DTO |
构建写者仅一个；报告代理不创建；测试新增加入各自Cases，不新增裸跑入口。

