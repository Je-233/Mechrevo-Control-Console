# 6eba独立恢复包的单次无负载范围

2026-12-05执行终态：用户同意后，以下c4固定包已于北京时间01:09:02–01:09:10执行一次。完整观察75/80/165 W后只请求一次80 W，服务前后/整档/固件均确认80/80/165 W，连接与读取器关闭成功、证据完整、错误为空。旧6eba失败及历史CLI拒绝保持，单次许可与launch已消费，不得复跑。详见[执行报告](../.tools/gcu-pl1-control/acceptance-c4e156b010174529a800b9d9a0107f3a/README.md)。下文保留这一次的固定范围。

- CheckId：`c4e156b0-1017-4529-a800-b9d9a0107f3a`
- 包 SHA-256：`9EBFB5494A6B3C80497B4585082EFF0BFF8750646E7F48597402034D8B6C5D87`
- 包原件：`.tools/gcu-pl1-control/recovery-packages/c4e156b010174529a800b9d9a0107f3a/package.json`
- 输入：48 项（17 份 PowerShell、4 个固定 DLL、27 份旧来源原件）；所有输入 SHA-256 匹配。宿主为 PowerShell 7.6.9 / .NET 10.0.14 / x64。
- 包JSON仍为原始 `prepared`、`executed=false` 字节；实际已创建 `launch.once`、成功 `launch-completion.json` 和该 CheckId 的 `recovery-checks` 观察目录，不能再次启动。

旧来源输入、包摘要和范围均固定到此 CheckId。本次末组实际观察为80/80/165 W，此后没有追加设备读取；旧现场75 W记录保持原样。

旧包 `d95229d5-8c3b-43c7-b1b9-e6c00b03dde7` 原件保留并 superseded；PersistentMqtt.ps1、OfflineFlow.ps1、RunEvidence.ps1 三项绑定依赖不匹配。新包10241原始字节的 CLI/.NET/Get-FileHash SHA一致；完整24套364/364仅为离线证据。

## 固定来源与目的

只处理旧RunId `6eba6d12-7037-4f37-b131-64d72b4d8ccc`。其历史原件确认Baseline为80/80/165 W、Applied为75/80/165 W，工作已退出且清理确认，原流程未发恢复请求。最后成功观察75 W不表示当前仍为75 W。

新工具用独立CheckId保存来源摘要、当前完整观察、条件恢复请求、固定读回和清理结果。旧失败、旧launch和所有原件保持；新结果即使成功，也不解除产品历史限制、不生成旧UI恢复凭据、不启动测量。

## 允许的一个流程

| 当前完整观察 | 后续行为 |
| --- | --- |
| 身份、服务前后状态、完整档案/MainOption、固件都与旧80状态一致 | 零设置，记录本次观察到原值，正常关闭。 |
| 完全符合旧75状态，所有非PL1字段和身份保持 | 发送前再核身份、取消和全部排空状态；满足才请求一次80 W，再固定读回一组。 |
| 缺证据、身份变化或任何已观察冲突 | 停止并保存失败或冲突，不补读补写追求成功。 |

至多一次连接/订阅、四次GETSTATUS、两组固定档案/MainOption与固件读取；当前已80时只有两次GETSTATUS和一组读取。75请求为零，80请求最多一次；无CPU/GPU负载、无30秒等待、无切档、无官方窗口操作、无重连或重跑。

旧基线身份不能用当前新进程身份替换。服务重启或来源变化可能直接停止；停止后的处理另定，不放宽这一包。服务缓存不能证明消息与查询一一关联或绝对新鲜，整档恢复不能证明服务所有内存已恢复；FormalEligible与ConcurrencyVerified保持false。

## 本次许可涵盖的实际操作

针对最终固定包一次管理员/UAC，读取当前服务来源、进程/连接身份及必要客户端凭据，连接既有本地服务，读取两个固定官方档案和固件，满足条件时一次请求80 W。官方服务可能因此保存C盘整档及日志，该副作用属于本次许可范围。助手的缓存和证据只写当前D盘工程。

官方主窗口应保持关闭，期间不并行手改模式、档案或功耗。检查不提供原子控制权，已知冲突停止，不能保证阻止检查后第三方瞬时修改。

## 启动、取消和收尾

无参数入口仅显示Help，`-Prepare`仅核对工程内文件。实际运行必须使用最终CheckId和包SHA-256的`-RunPrepared`命令；运行前复核宿主、源码、依赖和27份旧原件，随后独占创建launch.once，再进入真实边界。失败或取消也消费包，不复用该包。

以下是本次已执行命令的存档。**c4单次许可与launch均已消费，不得再次执行。**

```powershell
pwsh -NoProfile -File .\.tools\gcu-pl1-control\Invoke-GcuIndependentRecovery.ps1 -RunPrepared c4e156b0-1017-4529-a800-b9d9a0107f3a -ExpectedSha256 9EBFB5494A6B3C80497B4585082EFF0BFF8750646E7F48597402034D8B6C5D87
```

正常取消只在本次`recovery-checks/<CheckId无横线>/cancel.request`创建普通空文件。80请求前取消则零写；已请求80则完成既定读回和清理。关闭窗口、Ctrl+C或强杀不能代替正常取消，也不承诺恢复。

收尾分别核对：是否发送80、服务/档案/固件是否匹配原值、固件读取器关闭事实、连接关闭事实、证据是否完整；任何阶段保存失败不报告整轮完成。保留安全错误类别与代码位置，不保存凭据、原始CONNECT或异常Message。随后只读取已有历史文件，旧6eba门控仍应阻止。

设计见[独立恢复设计](superpowers/specs/2026-12-04-gcu-independent-recovery-design.md)，实施证据见[接续目录](../.tools/gcu-independent-recovery-20261204/continuation/README.md)。

2026-12-05启动前离线记录：Euclid唯一一次限定复审发现ApplyPending0证据失败门槛漏项；同一修复波仅收紧普通Apply，Restore保持条件恢复，定向10/10与41/41通过。旧7d包完整保留但因OfflineFlow依赖变化而superseded，无launch。不安排第二次复审。完整离线交付见[最终修复报告](../.tools/gcu-independent-recovery-20261204/continuation/final-fix-report-20261205.md)；c4已执行的终态见本文件首段。
