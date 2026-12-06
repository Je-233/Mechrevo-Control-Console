# 独立恢复入口实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. Steps use checkbox syntax.

**Goal:** 接入已复现的轮询截止修正，并为旧6eba运行交付只查原值或一次条件80 W恢复的新CheckId工具。
**Architecture:** 复用现有连接、协议、完整档案比较和证据投影。入口一次核验旧原件，专用协议会话拒绝75，恢复流程用旧80整档比较，固定包仅准备而不现场运行。
**Tech Stack:** PowerShell 7.5+，现有内存假通信与文件测试。
**Spec:** docs/superpowers/specs/2026-12-04-gcu-independent-recovery-design.md

## Global Constraints
- 只写当前D盘主工程；不访问真实服务、当前设备/档案/凭据，不运行GUI/UAC/负载，不提交推送，不建工作树，不删旧文件。
- 含主代理最多3并发；开发与模拟执行已授权，实机未授权。
- 旧RunId 6eba6d12-7037-4f37-b131-64d72b4d8ccc及门控不变；新CheckId独立证据。
- 一次连接，最多4次GETSTATUS、2组档案/固件、0次75、最多一次80；Current原80时2次GETSTATUS、1组、零写。
- 取消仅本次cancel.request；80前取消零写，80已发固定读回清理；不自动重连重试。
- 用户已授权本主工程离线开发；技能的额外计划审批、提交、工作树、删除要求不适用。

## Review Focus
- 额外/积压帧中的PL1冲突须在发送前锁存。
- 新身份不能替换旧基线身份。
- 旧75不能作为原80完整档案比较的基线。
- 设置送出后错误/取消不得隐瞒尝试或再次设置。
- 模拟证据不得混入正式历史，也不能使旧门控解锁。

### Task 1: 通信修正与受限恢复操作
Files: PersistentMqtt.ps1、PersistentMqtt.Tests.ps1、PollingDeadline.Tests.ps1、RecoveryProtocol.Tests.ps1（均在.tools/gcu-pl1-control）。
Interfaces: Open-GcuRecoverySession与Open-GcuPersistentSession相同通信参数，另加-Source（PSTypeNames含Gcu.VerifiedRecoverySource，含runId/identity/baseline/applied/files）。返回专用会话。
Invoke-GcuIndependentRestore -Session -Current -BeforeSend；Current为PSTypeNames含Gcu.RecoveryCurrent、source引用同Source、classification='applied'、observation的内部对象。BeforeSend接收所有排空帧数组，返回bool；它负责再核身份/取消及已见状态。false或抛错必须在PUBLISH前停止。普通Apply/Restore保护不变，专用会话禁止它们，独立操作固定80最多一次，applyAttempted保持false。
- [x] 将候选定向测试移入正式测试，先验证正式红灯。
- [x] 接入CandidateFrame的两处最小剩余时间修正。
- [x] 编写受限会话/重复/冲突/取消/普通流程保护测试，先红后绿。
- [x] 为协议catch保留安全诊断（阶段/类别/异常类型/脚本文件名/行号，不记录Message/凭据/原始包）。
- [x] 运行定向与原协议测试，保存红绿日志、diff和报告。

### Task 2: 恢复流程与旧输入边界
Files: RecoverySource.ps1/Tests、RecoverySession.ps1/Tests、RecoveryEvidence.ps1/Tests。
Interfaces: Read-GcuRecoverySource无参数读取固定旧6eba文件，返回上述Gcu.VerifiedRecoverySource；以原Baseline80与Applied75、原始字节/摘要、旧package/launch/completion/request/worker/diagnostic交叉校验。
Invoke-GcuRecoverySession -Source -CheckId -Transport -ClientId -Username -Password -ReadIdentity -ReadSnapshot -ReadFirmware -InputKind offline_simulation|field_diagnostic。
- [x] 测试旧来源错配/缺清理拒绝以及三个当前状态分支。
- [x] 实现一次输入核验、Current与Restored完整观察、全字段/所有状态比较。
- [x] 恢复发送前身份/取消/排空状态复核；保留安全错误和各阶段。
- [x] 独立recovery-checks证据独占创建；完成失败也不改旧原件；模拟用隔离根。
- [x] 核验取消、关闭失败、写后未知无重试及输出隔离。

### Task 3: 固定包、入口与集成验证
Files: RecoveryPackage.ps1/Tests、Invoke-GcuIndependentRecovery.ps1、Verify.ps1、相关README/AGENTS。
- [x] 默认Help，Prepare纯文件，RunPrepared绑定CheckId/SHA/宿主/当前工具依赖/旧证据；launch.once独占、原件校验后真边界前消费。
- [x] 测试无参零副作用、篡改/重复包拒绝、运行时绑定和失败消费。
- [x] 跑全部允许的PS离线Verify、纯文件历史CLI，验证旧6eba仍阻止。
- [x] 独立复核并修实质问题，同步文档与保护清单。
- [x] Prepare新包、确认无launch，交付包ID/SHA/精确现场范围；不执行。

## Ledger
- Ruling: 依照既有授权直接实施，不再要求确认开发；在当前main保留所有既有未提交内容。
- Ruling: 使用本轮D盘证据目录保存计划进度与审阅材料，保留全部文件，覆盖技能临时目录清理要求。
- Task 1与Task 2共享上述明确Source/Current/BeforeSend接口，无写集重叠；Task 3消费两者。
- Task 1测试与固定80接口一致；Task 2以旧80比较并隔离证据；Task 3只离线Prepare，各自约束一致。

## 最终审查唯一修复波（2026-12-05）

历史更正：本轮复用当前修复代理，Euclid 已完成唯一一次限定独立复审；用户未禁止子代理。初次以 final-review-20261204.md 作为完整 findings，随后按该唯一复审新增的 ApplyPending0 Important 继续同一修复波，final-fix-base 不改，不提交/推送/删除/新工作树，不构建C#或执行现场。

- [x] FieldPackage 历史拒绝、允许及依赖固定先 RED；复用原纯文件 CLI，在 launch.once/Execute 之前执行。
- [x] 普通 Apply/Restore 真实 Fake-Transport 先 RED；全部 pending/buffered/drained 状态与身份接入 BeforeSend/Accept-Observation，冲突锁存，保留取消后条件恢复。
- [x] 正确取消 RED 单独记录；定向最终 10/10 与 39/39，完整24套362/362通过。
- [x] 新 CheckId `7d7ea64e-31eb-4db0-98dc-9a5da948c950` Prepare，SHA-256 `24D24E362B6FB38C1A8576B5C429AF7CF4E48BD7EBE77F21AA9F0281F09DEB6C`，48/48输入及CLI/.NET/Get-FileHash同字节一致，无 launch.once；旧包保留并 superseded。
- [x] 同步根/工具/接续说明、scope/spec/plan；保护核验和实际写集见最终报告。
- [x] Euclid 已完成唯一一次限定独立复审；发现 ApplyPending0 证据失败仍可发送75W，继续同一修复波，不安排第二次复审。

现场命令本轮未执行；针对新包的现场操作必须另行授权。旧6eba历史阻止不变。
## 唯一复审新增项收尾（2026-12-05）

- [x] Euclid已完成唯一一次限定独立复审；复用当前修复代理处理ApplyPending0新增Important，用户未禁止子代理，不安排第二次复审。
- [x] 按已审查代码保存60文件修改前快照及摘要，单独差异仅OfflineFlow一行与SessionRunner测试；原final-fix-base不改。
- [x] 正确RED：FieldPackage10/10，SessionRunner40通过1失败；匹配帧/证据失败仍发75一次、applyAttempted=true。
- [x] 最终GREEN：FieldPackage10/10，SessionRunner41/41，Apply零写/无尝试/证据不全/最终失败；Restore条件恢复对照通过。完整24套364/364，全部exit0。
- [x] 新包 `c4e156b0-1017-4529-a800-b9d9a0107f3a`，SHA-256 `9EBFB5494A6B3C80497B4585082EFF0BFF8750646E7F48597402034D8B6C5D87`，48/48、三方同字节摘要一致，无launch；旧7d/d952均保留并superseded/依赖失配。
- [x] final-fix-report-20261205.md、final-fix-protection.json、final-fix-write-set.json交付，全部Ruling及代价载入报告；所有当前文档引用闭合。

旧6eba历史仍拒绝；现场命令本轮未执行，针对新包须另行授权。此后交接不再请求第二次复审。