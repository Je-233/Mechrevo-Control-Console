# 后台PL1核对与恢复模拟实施计划

> **For agentic workers:** Use test-driven-development and a bounded implementer/reviewer delegation. Steps use checkbox syntax. 用户已同意执行上一轮建议；沿用当前main与工程内目录，不提交、不建工作树。

**Goal:** 补齐三个服务只读字段、完整档案比较，并用离线边界验证一次75/有条件一次80的流程。

**Architecture:** 复用现有PowerShell只读通信和报告；新增独立 `.tools/gcu-pl1-control/` 纯数据核对与注入边界协调器。只公开文件比较入口，所有设置/固件/等待均只以测试回调验证，不提供真实写入或硬件边界。

**Tech Stack:** 已装PowerShell 7.5+（本轮7.6.9）、System.Text.Json、标准库SHA-256，无新增安装。

**Spec:** ../specs/2026-12-04-gcu-pl1-control-recovery-design.md

## Global Constraints

- 仅写当前D盘工程；不连接服务、不读取当前官方档案/固件/凭据、不运行GUI/UAC/负载，测试为内存和工程内合成文件。
- 不修改src/tests、旧结果或恢复凭据，不提交推送；含主代理最多3并发。
- 状态缓存不保证新鲜性/请求关联；正式能力、硬件验证和恢复凭据均不开放。
- 原始档案字节与摘要保留；比较全字段，重复属性及不能无损比较的数据拒绝，差异路径使用JSON Pointer。
- 请求只有Action/PL1两个字符串字段，75与80各最多一次；外部修改或来源变化不回写；证据失败不能跳过有条件收尾。

## Review Focus

- 老报告缺新增字段保持未知，不能臆造Name或内存Activated。
- JSON数值精度、对象顺序、数组顺序及布尔/数字区别会影响全档比较。
- 第一次应用失败后迟到75仍须检查恢复；冲突不能被后续改回清除。
- 日志失败、取消及关闭失败不能写出成功结果或跳过适当收尾。
- 只读CLI无参不读取文件；文件回放不触达系统设置；模拟成功不输出真实恢复成功。

## Task 1: 三个只读字段（子代理）

Files: `.tools/gcu-readonly-state/{MqttStatus,OffsetProbe,ReadOnlyState}.ps1`、相关Tests、archive-sources.json、README。

Interface: 在现有 `service.fields` 增加 `ProfileName`（字符串或null）、`CPU_AmdSPL` / `CPU_AmdSPPT`（严格十进制Int32或null）。旧fieldsComplete和退出语义保持，新增 `controlFieldsComplete` 单独表示三补充字段齐全，绝不表示可写。与设计中的目标值比较由下一任务负责。

- [x] 先写新回放/模拟查询/缺失错型回归并确认失败。
- [x] 扩展解析→查询投影→报告全链，不增通信动作；更新来源清单当前摘要并保留归档摘要。
- [x] 执行本目录Verify.ps1，保存红绿日志；最终73/73，独立规格/质量审查通过。

## Task 2: 全档快照与离线比较（主代理）

Files: `.tools/gcu-pl1-control/{ProfileSnapshot,ProfileSnapshot.Tests,Invoke-GcuProfileCompare,Entry.Tests,Verify}.ps1`、README、根.gitignore。

Interfaces: `ConvertFrom-GcuProfileBytes -ProfileBytes byte[] -MainOptionBytes byte[]` 返回含原字节、SHA256、已解析字段与完整语义映射的快照；`Compare-GcuProfileSnapshot -Baseline -Current -Phase Applied|Restored` 返回matched/differences，Applied仅允许CPU.PL1=75，Restored要求整档语义相同且MainOption摘要不变。

- [x] 写字节/摘要、80→75/80、顺序/数值精度、额外字段、重复/缺失/错类型、MainOption差异的失败测试。
- [x] 用System.Text.Json在输入边界解析一次，完整逐节点比较，数值无损规范化；无官方默认路径。
- [x] 提供显式四个文件路径加阶段的只读CLI，无参usage、异常固定错误、不改输入；14项快照及5项CLI通过。

## Task 3: 固定流程模拟（主代理）

Files: `.tools/gcu-pl1-control/{OfflineFlow,OfflineFlow.Tests}.ps1`，Verify与README。

Interfaces: `ConvertTo-GcuObservation -Before <只读报告> -After <只读报告> -Snapshot <快照> -Firmware <int[3]> -Identity string` 边界归一观察；`Invoke-GcuOfflineFlow -Boundary hashtable` 仅接注入的Observe/Send/Wait/Cancelled/Record/Close，无原生边界或真实入口。结果明确offline_simulation，FormalEligible/ConcurrencyVerified/hardwareVerified/recoveryConfirmed均false。

- [x] 先写正常75/80、基线拒绝、模式/AMD/档案/来源冲突、迟到75、原状态、发送异常/超时、取消、记录失败、关闭失败的失败测试。
- [x] 最小协调器按四组观察实现，等待回调固定30秒；任何已观察冲突保持，首次失败不改为成功；每次设置只调用一次，不重试。
- [x] 持续连接选帧仅纯数据模拟：首份非retained完整候选，不按期望值挑选，积压/跨边界/重复不充当新观察，明确requestCorrelated=false；真实适配器未实现。
- [x] 执行全部本轮离线套件；独立审查修复，更新根README/AGENTS及设计的实施状态；核验333项旧保护文件和src/tests保持。

## 决定与进度

用户已批准离线实现，直接执行，不重复询问方案或执行方式。项目约束优先于技能的自动提交/工作树步骤。纯PowerShell复用现有运行环境，避免新语言运行时。真实协议持续连接适配、启动包装/取消文件监听、固件边界及官方档案访问均留在后续现场准备阶段。

本轮实现决定：服务JSON用已装PowerShell7.5+的DateKind String保留所有字符串，入口门槛已同步；完整档案用标准库JsonDocument和十进制系数/指数规范化，拒绝CPU整数舍入。流程入口兼容报告JSON往返后的Int64；额外状态报告参与初始与恢复前核对，窗口外/等待冲突不清除。分阶段审查指出的Phase大小写问题已先红后修，14+5回归通过。Task3的28流程和5窗口用例通过；全轮73+52=125项通过，最终审查仍以收尾记录为准。

最终独立审查：Task1/2通过，Task3的等待输出后异常丢冲突、无效等待观察未保留失败两项问题均先红后修，并通过限定复核。当前全轮离线范围的规格与质量通过，无待修问题。最终52项模拟和73项只读验证、333项保护核验见工具README。真实适配不在本轮完成范围，下一步须按设计准备独立离线适配与证据落盘包装。
