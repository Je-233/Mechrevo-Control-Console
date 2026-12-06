## 本包已经执行，单次许可与启动标记已消费

2026-12-05用户明确同意后，7376436f-c643-461d-94a7-7a0a896e1809于北京时间02:40:15–02:40:26完成一次无负载独立恢复。Current服务前后/整档/固件均75/80/165 W；身份及其他字段符合077来源，单次请求80 W后Restored三路80/80/165 W，读取器与连接关闭、证据完整、错误为空。随后纯文件历史CLI allowed=true，原077失败记录保持不改。详细结果见[执行报告](../.tools/gcu-pl1-control/acceptance-7376436fc643461d94a77a0a896e1809/result-report.md)。

以下内容完整保留当时获准的范围与命令，已经消费，不得再次执行。本包prepared/executed=false仅为不改写的准备记录；实际launch.once和恢复原件均存在。本轮没有负载、75请求、重连、重跑或额外硬件读回。下一步先做心跳与错误记录的离线修正。

# 077失败运行的单次无负载独立恢复范围

2026-12-05。当前仅获准离线排查和Prepare，本文件不代表实机许可。原CPU包077及旧c4恢复的单次许可均已消费。

- 新CheckId：`7376436f-c643-461d-94a7-7a0a896e1809`。
- 包SHA-256：`70C03EE9D178852F88093475DCF241FDF231C53BDB1A08BFB2A255C3F330523F`；原字节10,680。
- [固定包原件](../.tools/gcu-pl1-control/recovery-packages/7376436fc643461d94a77a0a896e1809/package.json)。50输入（17脚本、4DLL、29来源原件）摘要匹配。
- PowerShell 7.6.9 / .NET 10.0.14 / X64。prepared、executed=false，无launch.once、launch-completion或对应recovery-checks。
- [离线包核验](../.tools/gcu-heartbeat-recovery-20261205/package-verification.json)；[历史检查](../.tools/gcu-heartbeat-recovery-20261205/history-after.json)仍为exit1、allowed=false，唯一原因是077写后恢复未观察原值。

## 来源与目的

只处理RunId `077ce1b9-3a45-41c6-ab57-8522815742b7`，CPU CaptureId `9f2db202-161d-4106-95c7-219e38a231e8`。原CPU包SHA-256为 `28C95795B5EB853877508DF7745BBE33F9D33E818A577F7400B4938593BEA288`。

原件记录完整80/80/165 W基线和75/80/165 W应用观察；第一套预热中后台观察失败，工作退出和清理确认，但恢复前查询失败，未请求80 W。本次来源验证需覆盖18份控制原件、3份已消费CPU包记录、8份CPU采集原件，共29份。077中的中止预热、workerJoined、renderPipeClosed、进程清理、性能计数器关闭及六份manifest输出分别校验，不能套用旧6eba“零套/未打开计数器”的假设。

最后一次成功观察为75 W，不是当前新读回；本次Prepare也不证明硬件已经恢复。旧6eba的c4恢复只属于旧RunId，不可用于本次077。

## 唯一允许的流程

| 当前完整观察 | 后续动作 |
| --- | --- |
| 服务身份、服务前后状态、整档/MainOption、固件全部匹配077原80状态 | 零设置，记录观察到原值并正常关闭。 |
| 完全符合077原75状态，身份及所有其他字段保持 | 发送前核身份、取消和所有排空状态；条件全部满足才发一次80 W，再固定读回一组。 |
| 缺证据、读取失败、身份变化、取消或任何已观察冲突 | 停止，保留失败/冲突原件，不额外重连、补读补写追求成功。 |

最多一次连接/订阅、四次GETSTATUS、两组固定档案/MainOption和固件读取。当前已80时为两次GETSTATUS、一组读取。75 W请求为零；80 W请求最多一次。无CPU/GPU负载、无30秒等待、无切档、无官方控制台窗口操作、无重连或重复运行。

独立恢复不进入CPU工作轮询，因此不经过本轮复现的心跳发送截止点路径。正式PersistentMqtt没有在本轮修改；本次准备不能作为CPU重试依据。

## 后续现场许可必须明确的范围

需要针对最终包允许一次管理员/UAC，读取当前服务来源、进程/连接身份及必要客户端凭据，连接现有本地服务，读取两个固定官方档案与固件；仅满足上述条件时请求一次80 W。官方服务可能因此保存C盘整档和日志。这超出用户“仅D盘工程写入、无需宿主测试”的当前规则，必须取得本次例外许可。助手的环境、缓存和证据仍全部写当前D盘工程。

期间官方主窗口保持关闭，不并行手改模式、档案或功耗。来源身份不能用新的服务实例替换；服务已经重启时可能直接停止。查询前后核对不提供原子控制权，缓存不保证消息一一关联或绝对新鲜；整档相等也不等于服务所有内存已恢复。FormalEligible和ConcurrencyVerified保持false。

## 启动与收尾

入口无参数只显示Help。Prepare只核对工程内文件；RunPrepared必须绑定本次CheckId与包SHA，并再次复核全部来源/脚本/DLL及宿主。一次launch尝试即消费包，失败或取消也不可复用。

以下为新许可之后才可执行的一次命令；本轮未执行。调用前使用工程内环境并核对完整输入及上述宿主，管理员包装只能在获得本包现场许可后启动。

```powershell
pwsh -NoProfile -File .\.tools\gcu-pl1-control\Invoke-GcuIndependentRecovery.ps1 -RunPrepared 7376436f-c643-461d-94a7-7a0a896e1809 -ExpectedSha256 70C03EE9D178852F88093475DCF241FDF231C53BDB1A08BFB2A255C3F330523F
```

正常取消使用本CheckId的 `recovery-checks/<CheckId无横线>/cancel.request`。80 W请求前取消为零写；已发送80 W则完成固定读回和清理。关闭窗口、Ctrl+C、强杀不能代替正常取消，也不承诺恢复。

收尾分别报告80 W是否发送、三路是否匹配原值、固件读取器/连接关闭及证据完整性。安全错误保存类别、类型和代码位置，不保存凭据、CONNECT原报文或异常Message。保留全部原失败和旧包；新的成功观察由现有纯文件历史检查独立核验，不手工改原结果或门控。即使历史允许，也不自动继续CPU负载。

调查与准备资料见[本轮目录](../.tools/gcu-heartbeat-recovery-20261205/README.md)，心跳证据边界见[离线调查](../.tools/gcu-heartbeat-recovery-20261205/heartbeat-findings.md)。
