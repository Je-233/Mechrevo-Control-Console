# Task 5 偏移编辑界面与离线验证

2026-11-19：界面接线和离线验证完成。GUI 启动已发起并枚举到窗口，自动交互访问被拒；未取得截图或成功交互，待用户手动验收。真实官方偏移同步没有启用。

## 本轮实现

- `MainViewModel` 组合 `UnavailableOfficialOffsetSession`、`OffsetSyncCoordinator`、模式应用协调器和测算控制器，启动异步读取三个逻辑模式。生产仍使用空存储和三个不可用的硬件相关适配器，读取失败显示未知，绝不填成 `0 MHz`。可信官方读回的零值正常显示。
- `OffsetEditorPresentation` 只管理当前编辑句柄和提交去重，输入校验、预期状态核对和保存仍由同步协调器负责。得焦开启编辑；修改文本只改草案；Enter 或普通失焦提交。同一草案不会因 Enter 后的 LostFocus 再次发送；非法输入留在编辑态，改正后可再提交。
- 输入使用 WinUI `BeforeTextChanging.NewText` 同步采集，不依赖异步 `TextChanged`。单向绑定的官方回填与 VM 当前草案一致时直接忽略，不作为用户输入。相关同步事件语义已对照工程现有 Windows App SDK 2.6.5 的本地 XML 文档；编译不替代实际输入验收。
- 切换查看模式先取消未提交草案，不切换官方模式。鼠标直接点击取消型控件沿用先取消再移焦；非 Tab 的直接焦点转移到其他模式、后台或退出按钮时，`LosingFocus` 先取消。Tab/Shift+Tab 离开按既定普通失焦规则提交：之后再激活模式卡不撤回已提交的旧档请求，旧草案不会写到新档。
- 官方变化使编辑失效后，VM 通知 `IsOffsetEditing`，窗口移开仍停留在输入框的焦点；用户实际离开后重新聚焦才能开始新一轮编辑。官方通知只经同步协调器通知测算控制器，App 不二次转发。图表仍按报告引用变化更新，无报告不画曲线。
- 官方确认值与草案分开显示；编辑中、同步中、保存未确认、生效未确认和失败原因分别展示。未知、无可信存储、测算中、提交中、恢复阻塞或停止状态不开放偏移写入口；硬件按钮门槛保持。v1 报告明确标注“历史报告，缺官方来源，不可应用”。
- 完全退出先禁新编辑、取消未提交草案，等待偏移同步停止并排空，再停止自动应用和测算。未确认的在途保存仍保留 `PendingVerification`，关窗前按档显示保存/生效状态，提供“退出（结果未确认）／留在窗口”；留窗后同步和自动应用已停止，不重试、不回滚。托盘隐藏只取消未提交编辑并保留订阅；恢复不重放草案。

主要文件：[编辑展示状态](../src/PerformanceTuner.Core/PresentationState.cs)、[VM](../src/PerformanceTuner.App/MainViewModel.cs)、[窗口](../src/PerformanceTuner.App/MainWindow.xaml.cs)、[XAML](../src/PerformanceTuner.App/MainWindow.xaml)、[档位摘要](../src/PerformanceTuner.App/ModeCardPresentation.cs)、[退出阻断区分](../src/PerformanceTuner.Core/ModeApplicationCoordinator.cs)。

## 独立审查后的修订

界面实现代理和独立只读审查代理返回结果后，主代理核对实际源码并处理：

1. 最后一位输入可能晚于提交：改为同步采集 `NewText`。程序回填不触发保存。
2. 直接聚焦取消型控件可能先失焦提交：`LosingFocus` 区分去向；普通 Tab 离开仍按批准的失焦提交规则处理。
3. 外部变化取消编辑后仍能留在输入框：补齐 `IsOffsetEditing` 通知，移焦结束本轮输入。
4. 退出可能吞掉保存未知状态：增加逐档未知结果提示，明确不重试/撤回。
5. 仅因未知外部模式锁住自动应用，不应被当作硬件恢复失败：单独记录 `ExitBlockReason`。该已核实的纯观察路径只锁自动应用；既有恢复、持久化、会话清理等其他故障仍保守阻断退出，后来的未知模式通知不能清除已有恢复阻断。
6. Enter 提交在协调器门口排队时切档，非法草案可能留在旧档 Editing：记录取消意图，提交收尾仍是可编辑草案时丢弃；已经发出的保存不撤回。

第 5、6 项补了真实协调器的离线回归，先观察到预期断言失败，再修复为通过。初始六项展示用例只声明当前编译和执行结果，不补称已有完整红绿过程。

## 实际执行结果

所有命令使用现有工程内隔离脚本、工程内 .NET SDK 和已装依赖，无 restore、下载或联网。

| 验证 | 结果 | 固定快照日志 |
| --- | --- | --- |
| `CompileOnly.ps1 -Project Tests -BuildOnly` | 退出 0，0 警告、0 错误 | [Tests 构建](../.tools/build-environment/logs/Tests-build-task5-final.log) |
| `CompileOnly.ps1 -Project App -BuildOnly` | 退出 0，0 警告、0 错误 | [App 构建](../.tools/build-environment/logs/App-build-task5-final.log) |
| `RunOfflineTests.ps1` | 退出 0，223/223 通过 | [全量离线回归](../.tools/build-environment/logs/Tests-offline-task5-final.log) |
| `SwitchDuringQueuedInvalidCommitDiscardsDraft` | 修复前 0/1，退出 1；修复后 1/1，退出 0 | [红灯](../.tools/build-environment/logs/Tests-offline-SwitchDuringQueuedInvalidCommitDiscardsDraft-task5-red.log) |
| `UnknownModeLocksApplicationWithoutBlockingExit` | 修复前 0/1，退出 1；修复后 1/1，退出 0 | [红灯](../.tools/build-environment/logs/Tests-offline-UnknownModeLocksApplicationWithoutBlockingExit-task5-red.log) |
| `StoppingDuringSavePreservesUnknownOutcome` | 1/1，退出 0；验证等待排空、状态未知、仅发送一次且无恢复写入 | [用例日志](../.tools/build-environment/logs/Tests-offline-StoppingDuringSavePreservesUnknownOutcome.log) |

Task 4 的 214 项加本项 9 项合计 223。测试实现位于 [PresentationStateTests](../tests/PerformanceTuner.Core.Tests/PresentationStateTests.cs)，继续由既有测试集合注册，不增加独立测试框架。构建和离线测试只能验证相应代码路径；窗口的焦点路由、XAML 回填及对话框仍需 GUI 交互验收。

## 本次 GUI 尝试与下一步门槛

- 主线程在已授权范围复用工程内 `.tools/ui-check/launch.json`，通过 `ProcessStartInfo` 启动当前 self-contained 产品 exe，PID 为 `27084`。`sky.list_windows` 两次枚举均得到窗口 `4787090`，标题为“性能测算 · 离线基础”。
- 首次 `get_window / activate_window / get_window_state` 及重新枚举后的只读捕获重试均返回精确错误 `Computer Use was not approved to use app`。未取得截图或成功 UI 交互，已停止控制，未通过其他通道绕过；用户授权验收不等于工具已许可。
- 主线程交接时已精确核对可执行文件路径且进程仍运行，保留给用户手动操作。上述结果来自主线程交接及工程内 [启动记录](../.tools/ui-check/task5-2026-11-19/launch.json)、[验收记录](../.tools/ui-check/task5-2026-11-19/verification.json)；本侧仅更新文档，未复查进程或窗口，未重跑构建或测试。

- 本次仅启动插件 GUI；未启动官方应用或服务，未访问真实硬件，未进行宿主联调；未提交或推送。子进程环境目录重定向不能作为全宿主零目录外写入审计证明。
- GUI 交互均未验收：三档实际切换及未知/禁用空态、快速输入/粘贴后 Enter、普通失焦、鼠标/Tab/辅助功能、官方变化后重新编辑、关闭选择与未知结果对话框、后台恢复及 v1 历史报告提示。当前不可用适配器只能覆盖可触发的未知/禁用空态与基本窗口交互；禁用输入链、真实通知及保存/生效仍不可验，未知结果弹窗和 v1 提示也无对应触发证据，不能用演示值或窗口存在宣称通过。
- Task 6 仍须官方协议证据和专项许可，尤其是逻辑模式/选用档案映射、身份权限、单位范围、原子预期状态、单字段保存或未知字段保全、保存/生效确认和通知顺序。现有取证没有补齐这些门槛，不新建可发送真实请求的适配器，不以改 JSON 或自动操作官方窗口替代。

工程功能仍为 WinUI 3 + C# 独立性能测算伴随插件。关键目录：`src/PerformanceTuner.Core/` 为离线契约、协调器与展示状态；`src/PerformanceTuner.App/` 为 WinUI 窗口与 VM；`tests/PerformanceTuner.Core.Tests/` 为离线控制台测试；`.tools/build-environment/` 为隔离入口与日志；`docs/` 为设计、计划及交付记录。
