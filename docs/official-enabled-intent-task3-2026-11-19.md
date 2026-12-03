# Task 3：偏移同步事务与推荐失效互锁

日期：2026-11-19  
范围：实施计划 Task 3 的 Core/测试源码、离线编译与回归验证、文档收尾；Task 4/5 未执行。对照：`docs/superpowers/plans/2026-11-16-official-core-offset-sync-plan.md` Task 3 及已批准设计。未推进 Task 4/5。

## 完成的源码工作

- 新增 `src/PerformanceTuner.Core/OffsetSyncCoordinator.cs`：三模式官方快照只读刷新、单活动草案、完整整数范围检查、同值零写、串行保存、取消/已发送请求失败后的 PendingVerification、不自动重试；支持测算暂停与一次性所有权令牌。提交成功前显式核验 Saved=Confirmed，且 Applied 与确认快照中的活动模式相符。
- 修改 `src/PerformanceTuner.Core/ModeApplicationCoordinator.cs`：官方来源/模式/偏移核对贯穿推荐 Apply；使用全局与每模式 generation 拒绝过期结果；添加按模式精确持久化清理启用意图的路径，不物理恢复官方设置。清理失败维持安全阻塞。即使应用协调器已 blocked，也可只清除启用意图；Stop 后仍拒绝。
- 有效官方变化在同步回调中先使对应状态和编辑失效，再排队清除对应模式的持久化启用引用并读回。新会话通知需先由官方快照读回确认；会话不匹配保持 Unknown，不发布旧值、不清除当前设置。此会话确认顺序避免把迟到旧会话误认作新会话。
- Apply 失败恢复前，在与通知观察共用的锁内重新核验 generation 并立即发起恢复；恢复结果仍依赖硬件适配器的预期物理状态检查。本次未启用真实硬件适配器，也未验证其原子行为。

## 回归测试源码

- `tests/PerformanceTuner.Core.Tests/OffsetSyncTests.cs` 新增覆盖外部变化后清推荐、应用阻塞后仍可关闭启用意图、旧会话通知、未验证会话保持未知，以及失败保存确认与目标偏移或活动模式读回矛盾时降为未知。
- `tests/PerformanceTuner.Core.Tests/ModeApplicationTests.cs` 新增同一模式偏移变走后变回仍取消在途 Apply，以及 blocked 期间仅清意图的用例。
- `tests/PerformanceTuner.Core.Tests/Program.cs` 已包含 OffsetSync 与 ModeApplication 用例注册。静态文本核对发现 OffsetSync 的14个注册名称、ModeApplication 的48个注册名称均唯一且有对应声明。

## 离线编译与回归验证

- 使用工程内 .tools/build-environment/CompileOnly.ps1 -Project Tests -BuildOnly 编译 Core 与测试入口，.NET SDK 10.0.404；0 错误、0 警告（最终重建；较早增量构建曾显示 CS0649）。
- 新增 .tools/build-environment/RunOfflineTests.ps1，隔离 CLI、用户目录、TEMP/TMP 与 NuGet 缓存到工程内；Program 支持精确 --filter，未知用例非零退出。
- 过滤回归用例 1/1；完整测试套件 204/204 通过。构建和测试日志保存在 .tools/build-environment/logs/。
- 测试发现并修复 C# 编译问题：同方法局部变量名称冲突、多个 async 中 await 与 Span 比较、测试使用不存在的 VerificationStatus.NotAttempted。另将存储备份比对限制在 expectedPrevious 非空路径，修正测试字节比较；更新负偏移越界及官方假数据前提。

## 静态核对与限制

已对相关源码/测试做只读文本静态核对：括号/分隔符平衡；没有发现字面反斜线转义的 CRLF 混入；测试名称与声明及 Program 注册匹配。详见 docs/official-enabled-intent-task3-2026-11-19.verification.json。

测试仅使用工程内 fake/session 与工程内 .test-data，没有启动产品程序/官方应用/服务，没有真实硬件调用、宿主查询或网络访问。首次直接 dotnet run 只重定向 CLI home，TEMP/TMP 未隔离且输出开发证书提示；未运行证书信任命令，无法证明首次尝试没有工作区外副作用。后续正式编译/回归使用工程内隔离脚本。生产官方适配器仍 Unavailable；Task 4/5、真实同步及 UI 接线未做。

## 独立只读复核

独立审查指出失败恢复与通知 generation 检查存在调用前空隙。现已在通知共用锁内再次检查 generation，并在释放锁前启动恢复；审查复看确认本地检查与通知登记间的空隙已关闭。独立审查还发现失败保存响应携带的 Saved/Applied 与读回可能矛盾，现已在返回前核对保存确认、读回目标偏移及活动模式；不一致时仅返回未知确认并保持待核验，并新增对应回归测试源码，覆盖保存确认与旧偏移读回、生效确认与目标模式非活动两种矛盾，并保留非活动档有效的 NotApplicable 部分确认；NotApplicable 与活动模式矛盾由结果契约既有回归用例覆盖。仍未证明官方配置变化与硬件恢复跨边界原子协调，需实际适配器提供预期状态原子核验并另行验证。另补“同模式变走又变回”源码测试。
