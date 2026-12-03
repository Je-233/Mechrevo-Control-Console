# Measurement Guidance and Round Overview Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox syntax.

**Goal:** 添加正式测算前固定提示，复用已完成分析报告生成清楚的逐轮离线明细。
**Architecture:** XAML就近放静态文案；一个PowerShell文件在输入边界识别两种既有报告，直接映射为Markdown。旧分析器/RunReport/存储/运行器不变，不新建C#展示抽象。
**Tech Stack:** 现有WinUI 3 XAML、PowerShell 7，已有工程构建工具。
**Spec:** ../specs/2026-11-29-measurement-guidance-and-rounds-design.md

状态：用户已批准实施，两项任务均完成。Task1结构/离线构建和独立审查通过；Task2最终42/42合成、2/2真实CLI及独立审查通过，R1已修复关闭。子代理方式沿用用户工程要求；无提交推送、工作树或宿主测试步骤。若HEAD仍不存在，使用新工具包隔离输出与改前副本。

## Global Constraints

- 只写当前工作区；环境/临时/编译输出重定向工作区。不上网补依赖，不启动App/负载/UAC/硬件。
- 文案准确使用spec中的一句话；不增加确认步骤、活动检测、强制空闲或自动重跑。
- 正式CPU＋GPU仍同RunId；CPU阶段内部、无新增CPU-only扫描页，正式runner和CPU产品状态仍Unavailable。
- 仅Blender CPU样本/分的这两种报告；不混合GPU/SHA256、不同场景、不同运行或预热与计分。
- 均值等直接呈现已有分析结果，仅新增range/mean百分比；不新增统计合格线，旧数据不改。

## Review Focus

- 将逐档扫描点误当重复轮：Task1保持Rows/MeasurementRow，Task2直接用Phase/Index。
- 旧慢轮或预热被丢弃/纳入平均：Task2保留行，三次统计来自对应已存在的summary。
- 诊断误标正式成绩或其他负载误用单位：Task2两种显式结构及类型文案验收。
- 部分/旧报告缺字段显示0或错误“通过”：Task2缺失显示与不完整用例。
- 新导出覆盖既有证据：Task2输出CreateNew，输入摘要前后相同。

### Task 1: 正式开始前提示

**Files:** 修改src/PerformanceTuner.App/MainWindow.xaml；同步根README.md/AGENTS.md与新.tools/blender/measurement-guidance-2026-11-29/README.md；包内保存改前副本及差异。
**Interfaces:** 原DisabledReason/CanStart/Start_Click/停止路径保持；无需新增属性或类型。

- [x] 在“一键测算”区DisabledReason之后、按钮Grid之前放TextBlock，TextWrapping=Wrap，文案逐字取spec。
- [x] 核对只涉及这段XAML和状态文档；不为静态文本新增镜像单测。用XML解析核对元素位置、可换行及按钮绑定保持。
- [x] 使用现有工程内dotnet/已装依赖进行一次Release构建，所有环境与输出工程内；若依赖不足如实报告，不能联网或启动App替代。只需构建受改动的App，不重跑501个无关校准器用例。

### Task 2: 离线逐轮概览

**Files:** 新.tools/blender/measurement-guidance-2026-11-29/Write-RoundOverview.ps1、Test-RoundOverview.ps1、README.md；验证输出放该包verification/。
**Interface:** `pwsh -NoProfile -File <包>/Write-RoundOverview.ps1 -AnalysisJson <绝对输入文件> -OutputMarkdown <工程内新文件>`，成功退出0，明确格式错误/覆盖退出1。一个脚本内就近完成边界识别、行映射和文件输出，不增加通用统计库。

- [x] 先写最少合成行为用例：正式4＋3/三场景与诊断1＋3两种成功；预热分开且旧第二轮低分保留；缺一轮/Passed=false不生成三次汇总；旧报告无RoundSummaries提示无记录；非正均值不除法；未知/冲突结构拒绝；输出已存在拒绝且输入不改。捕获当前“尚无入口”的真实RED，零命中不算RED。
- [x] 实现输入边界一次检查和spec字段映射，完整情况下呈现既有mean/min/max/range；百分比100×range/mean。缺失显示未取得，保留原Phase/Index顺序，不补0。
- [x] 运行这些合成用例及实际CLI文件调用，全部通过后停止扩测试；不重跑旧分析器。用formal-seven-office125与monster-idle两份已完成analysis-result.json各生成新Markdown，对照本准备包rounds-preview.md数字及标签；源SHA256前后相同。
- [x] 独立复核输入边界、格式、预热/诊断隔离和不覆盖；同步README/AGENTS，保存源码/输入/输出摘要与结论。不修改任何旧运行包文件。

## 后续正式UI接线

本计划不实现：RunReport格式迁移、CPU/GPU runner、硬件验证或正式逐轮列表绑定。真实生产者就绪后，用同RunId/同设置/同工作负载的重复数据接到现有逐档明细；届时连同来源、部分结果和旧报告兼容一起实现，不从本次历史报告伪造生产数据。
