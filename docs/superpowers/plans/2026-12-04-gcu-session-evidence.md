# 持续通信与运行证据离线适配计划

> 用户已批准接续离线实现。使用既有设计、TDD和独立审查；当前main，不提交、不建工作树，含主代理最多3并发。

**Goal:** 将持续MQTT协议、取消标记与工程内证据保存接到已通过的固定流程，用内存通信完成一次完整验证。

**Spec:** ../specs/2026-12-04-gcu-pl1-control-recovery-design.md

## 范围与分工

- PowerShell7.5+，仅当前D盘工程可写。不连接当前服务、不读官方档案/凭据/固件、不运行GUI/UAC/负载，不提交推送。
- 不新增原生网络连接器或真实硬件入口。协议接收注入的字节通信边界，档案与固件仍由合成边界提供；现场包为范围/步骤草案，不提供可误启动的硬件命令。
- 复用现有MQTT字符串/包编码及只读JSON解析；旧单次只读工具不改变协议行为。
- 统一原件不覆盖；原始档案/MainOption字节与摘要、各阶段观察、固定请求尝试、协议收尾和最终报告存本轮目录。凭据与CONNECT原始字节不落盘。
- 同一连接，订阅包号1，后续操作递增非零包号，75/80各最多一次；每次协议操作共享25秒截止，异常不重连、不重新PUBLISH。PUBREC重复仅重发PUBREL。
- 接收窗口保留已见状态及跨边界信息，不能证明请求关联/服务新鲜性；等待时继续接收。取消只读取当前运行目录cancel.request并锁存，收尾不强杀。

## Task 1：运行证据（子代理，独立文件）

Files: `.tools/gcu-pl1-control/RunEvidence.ps1`、`RunEvidence.Tests.ps1`。

Interface: `New-GcuEvidenceRun -RunId Guid` 在固定 `.tools/gcu-pl1-control/results/<RunId:N>/`创建独占 `started.once`，已存在拒绝；返回Run对象（runId/path/sequence/cancelled）。`Write-GcuRunEvidence -Run -Stage string -Value object` 以顺序号新文件保存{runId,stage,recordedAtUtc,monotonicTick,value}，不覆盖；Value若含snapshot，另存profileBytes和mainOptionBytes的原字节快照，JSON保留摘要与文件名，避免nodes/byte[]膨胀。只接受流程已知阶段 Baseline/Applied/BeforeRestore/Restored/BeforeApply/BeforeRestoreRequest/Finished/WaitN/Protocol。`Test-GcuRunCancellation -Run`只检查本轮cancel.request，存在后锁存。`Complete-GcuEvidenceRun -Run -Result` CreateNew写completion.json，输入结果应仍offline_simulation，无成功升级。

- [x] 写先红测试：同RunId拒绝/不覆盖；二进制原样和摘要；阶段路径拒绝；取消锁存与别轮隔离；结果失败保持；文件写失败可见；不输出原始凭据。
- [x] 最小实现，目录固定并检查工程内路径/重解析点；不删除、移动、写C盘；日志环境置工程内。
- [x] 21项独立离线套件通过，报告红绿与改动清单；主代理复核集成。

## Task 2：持续协议（主代理）

Files: `PersistentMqtt.ps1`、`PersistentMqtt.Tests.ps1`。

Interface: `Open-GcuPersistentSession -Transport hashtable -ClientId -Username -Password`，Transport: Read(timeoutMs)->byte[]、Write(bytes,timeoutMs)、Clock()->Int64单调100ns刻度、Utc()->DateTimeOffset、Close()；只注入。`Invoke-GcuSessionOperation -Session -Operation Query|Apply|Restore`；`Receive-GcuSessionWait -Session -Seconds 30 -Cancelled scriptblock`逐条输出已解析状态窗口条目；`Close-GcuPersistentSession`。

- [x] 先红：CONNECT/SUBSCRIBE一次、各操作独立packet id；共享预算、分片、错误包号、PUBREC重复、保留/积压/跨界状态；写失败不重放、故障连接不能恢复设置；等待流式输出及取消。
- [x] 复用编码及只读解析；增量帧接收保存开始/结束刻度，校验64KiB与协议状态；只允许固定三种应用动作。trace只存协议类型/包号/时间/安全结果。
- [x] 17项纯内存双向通信测试通过；不创建TcpClient或读取凭据文件。

## Task 3：整合与交付（主代理）

Files: `SessionRunner.ps1`、`SessionRunner.Tests.ps1`、Verify、README/AGENTS、现场范围草案。

- [x] 用合成transport+profile+firmware，实际编码/解析协议消息，接既有Observe→Send→Wait→Record/Close流程，正常路径8次Query、2次设置；每组只读档案/固件各一次。
- [x] 取消标记在等待时生效，已观察冲突立即进入协调器；协议/落盘/关闭失败保持结果，不因日志故障跳过安全收尾。
- [x] 文件证据包含各组前后查询、档案原字节与固件值；标记仅为offline_simulation，不生成旧产品恢复凭据，不伪造Window。
- [x] 全套离线回归、独立审查、333项旧保护核验；同步README/AGENTS及真实剩余边界；不运行现场包。

## 进度与决定

本轮最终结果以验证与审查记录为准。旧125项回归保持；已有设计不重新讨论，实际实现若暴露冲突，以最小修正和回归闭合。仍缺当前身份/官方档案/固件的真实适配，完整现场启动必须另定C盘服务保存与非原子控制边界。

目前完整本目录105/105通过（14+5+31+5+17+21+12），既有只读73项所属脚本未变且5项来源摘要一致，未无故重复运行。协议审查两项P2已先红后修、复核通过。整合新增失败中途保存部分证据、返回身份恢复仍保持冲突、等待期间仅服务证据等修正。333项旧保护摘要一致，src/tests无Git差异；全轮最终审查仍待收尾。

最终审查已完成：初始化关闭失败被误报、Protocol保存失败与关闭失败混淆两项P2均先复现再修正；限定复核通过。初始化安全状态仅在内存传回，关闭失败不重试；协议日志通过独立Record阶段保存，明确区分closed和evidenceComplete。105项全部通过，最终日志与审查记录见工具README；本轮无剩余待修事项，真实边界仍按计划范围留待后续。
