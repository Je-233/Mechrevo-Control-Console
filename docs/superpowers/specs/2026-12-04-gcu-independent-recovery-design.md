## 唯一限定复审新增项已修复并完成离线交接（2026-12-05）

按用户确认的历史，本轮复用当前修复代理，用户未禁止子代理；Euclid 已完成唯一一次限定独立复审。它新增的 Important 是：匹配排空帧的 ApplyPending0 保存失败后仍可发送75W。当前同一修复波已以真实 Fake-Transport 正确RED复现，并只为 Apply 增加 evidenceComplete 门槛；Restore 保留条件恢复，写后证据失败仍报告最终失败。不安排或请求第二次复审。

最终定向 FieldPackage 10/10、SessionRunner 41/41；完整24套364/364，所有exit 0。新恢复包 CheckId `c4e156b0-1017-4529-a800-b9d9a0107f3a`，SHA-256 `9EBFB5494A6B3C80497B4585082EFF0BFF8750646E7F48597402034D8B6C5D87`，48/48输入匹配（17脚本、4DLL、27旧来源），CLI/.NET/Get-FileHash对同一10241原始字节一致。prepared、executed=false，无launch.once或对应recovery-checks。旧7d包和d952包均保留并superseded：前者OfflineFlow一项失配，后者PersistentMqtt/OfflineFlow/RunEvidence三项失配；旧包JSON未改。

[最终修复报告](../../../.tools/gcu-independent-recovery-20261204/continuation/final-fix-report-20261205.md)已补齐，关联 final-fix-protection.json、final-fix-write-set.json、全部红绿与新包证据；progress全部Ruling及代价见报告。SHA事项已澄清为答复文本不一致：Euclid随后给出的原始Buffer值与本线程原件复算一致，首次答复错误值来源及原始计算原因未证，详见最终报告。当前设备功耗未知，旧6eba历史拒绝保持。

本工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；后台工具在.tools/gcu-pl1-control，continuation保存修复和保护材料。缓存只在本D盘工程；没有执行RunPrepared或现场命令，没有服务/设备/GUI/UAC/负载/C#构建、提交/推送/删除。现场须针对新包另行授权。以下旧包状态及验证数字为此前阶段历史，以本节和最终报告为当前结论。

# 6eba后台失败后的无负载核对与条件恢复设计

历史实施状态（2026-12-04，当前状态见下方2026-12-05更新）：实现已接入固定CLI，24套PS离线验证333/333通过；Source、Session/Evidence和Package限定审查通过。固定包已准备：CheckId `d95229d5-8c3b-43c7-b1b9-e6c00b03dde7`，SHA-256 `A3A9EB851E3DFB6A85C1124C100196984FB215B0337E7FD72DD2FD3CA16FD10D`。包未执行，未获实机许可；本文件限定行为与现场候选范围，不是运行命令。当前设备功耗未知。

## 最终审查两项修复已离线完成（2026-12-05）

普通无负载入口在 launch.once/Execute 前复用原纯文件历史检查，固定绑定 MeasurementHistory.ps1、dotnet、校准 CLI 及运行依赖，无跳过选项。普通 Apply/Restore 在发送前把全部 pending/buffered/drained 状态及身份交给原协调器，沿用 Accept-Observation 和冲突锁存；后来的匹配不能清除模式、索引、非PL1或相关状态冲突。Apply 前取消零写，Apply 后取消仍允许满足条件的 Restore。

定向 FieldPackage 10/10、SessionRunner 39/39，完整 PowerShell 24套362/362通过。当前独立恢复 CheckId `7d7ea64e-31eb-4db0-98dc-9a5da948c950`，SHA-256 `24D24E362B6FB38C1A8576B5C429AF7CF4E48BD7EBE77F21AA9F0281F09DEB6C`，48/48输入匹配（17脚本、4DLL、27旧来源），CLI/.NET/Get-FileHash 同一原始字节一致。PS7.6.9/.NET10.0.14/X64；prepared、executed=false，无 launch.once 或对应 recovery-checks。旧 d95229d5 包原件保留并标为 superseded，PersistentMqtt/OfflineFlow/RunEvidence 三项绑定依赖已不匹配。旧6eba失败及历史阻止保持，当前功耗未知。

工程为 WinUI 3/C# 性能测算；src 产品、tests 回归、docs 设计范围、outputs 历史；.tools/gcu-pl1-control 为后台工具，.tools/gcu-independent-recovery-20261204/continuation 保存本轮红绿、保护和包核验。最终报告为该目录的 final-fix-report-20261205.md。本轮仅工程内离线回归、纯文件检查和 Prepare；本轮复用修复代理；没有现场、C#构建、GUI/UAC/负载、提交推送、工作树或删除。现场命令本轮未执行，须针对新包另行授权。Euclid 已完成唯一一次限定独立复审，发现 ApplyPending0 证据失败漏项后继续修复；不安排第二次复审。以下保留历史记录，旧包“匹配/可候选”只描述当时状态。

## 依据与目标

旧RunId为6eba6d12-7037-4f37-b131-64d72b4d8ccc，包SHA-256为AF0848FFD51CD3C6FB4E5507D74D5C1F7F32FFE5A0BD8D6070261BAFBBE1389B。其Baseline为80/80/165 W，Applied为75/80/165 W，服务前后、完整档案和固件一致；工作进程已退出且清理确认，恢复前查询失败，没有发出80 W请求。最后成功观察不代表当前状态。旧结果和历史门控保持。

本轮在现有接收函数中复现了100毫秒轮询截止点被误作协议失败的缺陷；隔离副本已通过6个定向用例、24个原协议用例及1个完整模拟流程。固定包绑定源未改。现场底层异常未保存，不能认定此缺陷是该次失败的唯一原因。见[定位记录](../../../.tools/gcu-receive-audit-20261204/README.md)。

目标是单独确认当前状态，并且仅在仍与本次已确认75 W状态一致时，一次请求回到原80 W。不运行CPU/GPU负载，不重设75 W，不等待30秒，不切换模式，不打开官方窗口，不自动重连或重试。即使本次复核成功，旧失败和正式测算门控仍保持，不在本项中实现解锁或推荐。

## 方案取舍

推荐复用现有来源/连接身份、状态窗口、固件读取及完整档案比较，增加专用的恢复入口和新CheckId。旧入口先建立80 W基线再设置75 W，不适合恢复75 W状态；新会话Restore还要求applyAttempted=true，不能通过伪造该标志、再发75 W或跳过保护来借用。官方窗口操作不符合用户后续不跳转控制台的要求。

这是针对一个失败run的窄范围工具，不引入后台服务或通用恢复框架。初版只支持此游戏索引0、旧80→75状态和一次80请求；若来源、进程身份、档案或基线已变化，结束并报告，另定处理方式。

## 输入绑定与只做一次

入口边界一次核验：旧固定包/launch、Baseline/Applied及其原始profile/MainOption字节、completion、cpu-request、cpu-worker-result、cpu-diagnostic的编号、摘要和关联。确认旧记录为field_diagnostic、PL1确曾应用75 W、未发恢复、已settled且cleanupConfirmed；原件未变。旧记录不能因读回结果被覆盖。

新CheckId关联旧RunId和上述输入摘要；新工具、必要依赖、宿主版本及输入绑定后生成独立准备包。无参数仅显示用法，Prepare只处理工程文件，显式RunPrepared才进入现场；独占launch标记在身份和输入核验之后、真实边界之前创建。失败/取消也消费这一包，不修改包摘要重试。

新证据放在 `.tools/gcu-pl1-control/recovery-checks/<CheckId无横线>/`，使用新建文件独占写入。阶段为Current、BeforeRestoreRequest（若需要）、Restored（若请求过80）、Finished；另存协议元数据和profile/MainOption原字节。此目录不伪装成旧results中的Restored，证据不能自动成为旧UI恢复凭据。

## 当前状态的判定

连接时复用现有固定来源、注册表、服务进程实例和可用客户端身份检查；只排除本次精确连接对。新会话身份必须与旧Baseline一致，不能用新身份覆盖旧身份。官方主窗口须关闭，不并行手改档位/功耗。

Current观察顺序固定为：身份→服务前状态→完整profile/MainOption→固件→服务后状态→身份。固件读取器必须关闭成功。使用已有状态窗口规则排除已知积压/retained/重复等帧，同时保留所有已见状态。比较完整档案语义及MainOption原摘要，而不是只看三项功耗。

比较的基线始终是旧80快照：`Compare-GcuProfileSnapshot`的Restored表示原整档，Applied只允许CPU.PL1为75。服务各Profile索引、模式、Name、PL范围、AMD字段及其他已纳入字段须与旧基线一致；只允许本分支预期的PL1差别。除前后候选外，已见报告中的完整或已知字段也不能显示冲突，尤其不能忽略额外状态帧的不同PL1。缺项、未知值、身份变化和读回不一致均不能作为恢复许可。

| Current完整观察 | 唯一后续行为 |
| --- | --- |
| 与原80状态完全一致 | 零功耗请求，保存“本次观察到原值”。 |
| 与已确认的旧75状态完全一致，其他字段和身份保持 | 写前再次核身份、检查取消及已见状态冲突；满足条件才请求一次80 W，再做一组完整Restored观察。 |
| 其他状态或缺证据 | 停止，不发功耗请求。 |

发送前若排空了队列，排空所见状态也必须先交给同一比较规则，不能一边发现冲突一边继续发送。已经观察到的冲突不能被后来的匹配覆盖。此过程仍非原子控制权；身份和档案检查不能阻止检查后瞬时出现的第三方修改。

## 专用恢复操作

现有协议层禁止“新会话直接Restore”，这个保护保持。实现时为独立恢复入口提供显式的恢复会话类型/受限操作：只允许查询和一次固定80 W，必须持有入口已验证的旧证据和Current匹配结果；不开放Apply，不把applyAttempted设成true。共用现有编码、包号、握手和不重发PUBLISH规则，不复制一套任意功耗发送实现。

在先前发现的轮询修正通过正式回归后才使用相关公共接收函数。修正仅将轮询预算耗尽正常返回；严格查询预算、真实EOF/协议错帧及心跳期限仍故障关闭。应保存安全的错误阶段、固定错误类别、异常类型和代码位置，避免再次只剩通用观察错误；不落盘凭据、原始CONNECT或未经筛选的异常文本。

正常范围至多一次连接/订阅、4次GETSTATUS、2组档案/MainOption和固件读取、零次75请求、一次80请求。若Current已为80，仅2次GETSTATUS和1组档案/固件，零设置。无需额外轮询追求成功；写后不能证实原值就记录恢复未确认，不补写。

## 取消、失败与退出

正常取消仅本次CheckId目录的cancel.request。80请求前收到取消则停止并关闭；请求已发出后仍完成固定的读回/清理，记录取消和恢复结论。Ctrl+C、关闭窗口、强杀不承诺恢复。通信错误不重连，不把新的恢复许可用于重跑旧负载。

成功必须分别报告：当前状态核对、是否发80、写后状态是否与旧80一致、档案/固件读取器和连接是否清理。服务缓存仍不证明请求关联或新鲜性，档案恢复不证明全部服务内存恢复；FormalEligible/ConcurrencyVerified保持false。

## 离线实施与验收

1. 将审计副本的最小轮询修正接入正式脚本，并把3个原失败场景纳入定向测试；保留真正期限、EOF、分片、心跳、取消和单次设置测试。备份旧脚本，旧包仍不可重跑。
2. 实现旧证据输入校验、专用恢复会话、三个判定分支和新CheckId证据。只在边界检查一次，不层层重复验证内部对象。
3. 用假服务/档案/固件测试：原80零写；原75只写80且正确读回；模式/索引/Name/非PL1/完整档案/MainOption/身份变化及中间PL1冲突均零写；旧证据错配/缺清理拒绝；取消、写后未知/关闭失败不宣称恢复且不重试；输出与旧原件隔离。
4. 核对旧门控仍阻止6eba，准备新固定包，复核所有输入与三分支；完成独立审阅后呈现包ID、SHA和精确命令，再取得一次新现场许可。

## 现场许可边界

未来许可必须明确一次管理员/UAC、当前来源/身份与必要凭据读取、服务连接、固定官方档案及固件读取、条件80请求，以及官方服务可能保存C盘整档/日志。助手自己的环境、缓存和输出仍在当前D盘工程。现有6eba许可已消费，不能沿用。

设计阶段的历史结论：当时仅交付定位证据、隔离候选和本设计，尚无独立恢复入口。本设计随后已离线实施并准备固定包；包与审查记录见[实施计划](../plans/2026-12-04-gcu-independent-recovery.md)、[接续进度](../../../.tools/gcu-independent-recovery-20261204/continuation/README.md)和[现场范围](../../gcu-independent-recovery-scope-2026-12-04.md)。本设计仍不构成现场许可；本轮没有真正恢复当前设备。
