# Dev 诊断日志设计（2026-11-19）

## 用户手动复现日志回读（2026-11-19）

- 日志位于 .tools/ui-check/dev-logs/，文件名为 dev-diagnostics-20261119-082729-aaebb543d3a24c3bb6d6ecfcdff97d73.log；189 条全部可解析。北京时间 16:27:29.6506853—16:27:39.8686133，构建标识 86d1b1b2-22ce-4739-aafd-a98248effa18，基目录为 .build/dev/PerformanceTuner.App/。
- 本次读取 SHA256：7405A91C13C14B1D1410B59DD7A38ABE807A1AB09B011797167F25B7A2096686。只代表读取时内容，不修改原日志；运行中的程序以后可能继续追加。
- mode.card_click、mode.requested、mode.applied、mode.click_completed 各 12 次，mode.ignored 为 0。点击后 12 次完成读回及 24 次队列后读回中，所选索引、标题、单一选中卡片和“查看中”标签一致；无绑定失败或未处理异常事件。手动 diagnostics.snapshot 未出现，自动记录已可核对这次点击链。
- 启动早期一次 deferred 标题为空，随后 window.loaded 及所有点击后读回均已更新；同步栈内短暂旧标题不等于最终刷新失败。属性读回不能证明屏幕实际渲染。
- 三个 initialization.offset_failed 均报：Verified official offset protocol and profile mapping are unavailable. 即已验证的官方偏移协议及档案映射不可用，由 UnavailableOfficialOffsetSession.ReadAsync 明确返回。状态快照的 actualMode 均为 null。
- 源码调用链：MainWindow.xaml.cs 的 ModeCard_Click 设置 MainViewModel.SelectedModeIndex；该 setter 只取消未提交编辑、更新查看索引及 Refresh，不调用真实切档。构造函数仍使用 UnavailableHardwareSession、UnavailableOfficialOffsetSession 和空存储，XAML 明示“仅查看模式，不切换官方硬件模式”。mode.applied 仅代表查看选择已接受。
- 用户已确认反馈的是电脑实际档位未变化。结合点击调用链只更新查看索引及不可用适配器，已确认此反馈对应真实切档接入缺失。未宣称切档修复，实际接入仍需已验证协议、模式/档案映射及原计划专项验收条件。主线程源码核对与独立子代理日志复核结论一致。
- 本轮仅分析既有日志和源码、更新文档；未改产品代码、重建、重跑测试、启动或控制 GUI、访问官方服务或真实硬件，未提交推送。232/232 是日志功能开发阶段历史结果。

## 以下为日志功能开发阶段记录


用户报告点击办公、游戏、狂飙未见反应，要求本 Dev 版生成可回传日志。本轮增加诊断能力，尚不把静态假设当作已定位或已修复。

- 使用现有 C# 与 System.Text.Json，无新依赖。仅由 Start-Dev.ps1 设置 PERFORMANCE_TUNER_DEV_LOG_DIRECTORY 后启用；默认启动不生成日志。
- 每次启动独立 .log（逐行 JSON），每条立即落盘，可在程序运行时复制。固定目录为工程内 .tools/ui-check/dev-logs，不使用 C 盘默认路径，不自动上传。
- 记录启动构建标识、界面加载、指针/键盘来源、档位 Click 和 Tag 类型、VM 接受/拒绝及门禁、属性通知和界面同步、绑定错误与未处理异常。只记录诊断字段，不读配置文件、硬件、注册表或系统进程清单，不记录参数输入正文。
- Dev 窗口显示日志路径并提供“生成诊断日志”按钮，追加即时状态快照；点击按钮失灵时仍有自动日志。日志打开/写入失败明确显示，不使主功能崩溃、不回退写其他目录。
- Dev 构建输出到 .build/dev/PerformanceTuner.App，避免覆盖仍运行的旧 GUI。保留原构建入口与生产不可用适配器、空存储和切档行为。
- 只做工程内离线红绿用例、构建和回归；本轮不启动新 GUI、不做宿主或硬件测试，不提交推送。GUI 收集日志由用户手动完成。

## 使用方式

先通过窗口“完全退出”关闭旧版。然后在 PowerShell 执行这一行：

~~~powershell
& 'D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/ui-check/Start-Dev.ps1'
~~~

确认标题包含 Dev，依次点击办公、游戏、狂飙，再点“生成诊断日志”。发送界面显示的 .log；即使按钮没反应，dev-logs 内最近的 .log 也能发送。日志不会自动上传，用户可先查看内容。

## 实现与离线验证

- DevDiagnosticLog 使用 System.Text.Json 与平台文件 API，无新依赖。每条记录打开追加并关闭，便于运行中复制；小锁避免异常线程与 UI 日志交织。目录由 opt-in 环境变量传入，只接受绝对路径；固定入口只传工程内目录。故障后保存 Error，停止继续写该实例，不写备用路径。
- App 记录构建 MVID、版本和基目录，监听绑定失败与未处理异常，不标记异常已处理。窗口记录指针、限定导航键、卡片 Click/Tag，VM 记录接受或拒绝原因；同步后及排队后读回卡片/标签/标题，按钮追加 diagnostics.snapshot。没有记录参数正文。
- Start-Dev.ps1 仅启动固定独立输出，不构建或结束旧进程；TEMP/TMP、APPDATA/LOCALAPPDATA、USERPROFILE/HOME 只对子进程指向工程内。这是路径重定向，不是全宿主强制隔离或零 C 盘写入审计。本轮没有实际执行入口。
- Tests/App Dev BuildOnly 退出 0、0 警告、0 错误；主线程全量 232/232 通过。日志共新增 9 项：首批 8 项中 stub 阶段 7 项按预期失败；审查追加的首次失败通知用例先因 Expected 1; actual 0 失败，修订后通过。覆盖默认关闭、逐行 JSON 与换行转义/立即读取复制、会话不覆盖、相对/非法/不可写路径、写入失败后停止、并发写入。不可写路径用文件占位，写失败用独占锁；未模拟 ACL 拒绝或磁盘满。
- 首次 Dev 构建参数被 PowerShell 单元素展开成字符串，MSBuild 拒绝；已保留 attempt1 日志，通过 [string[]] 类型固定参数数组后重建通过。构建未启动产品。
- 固定日志位于 .tools/build-environment/logs/DevDiagnostics-* 与 DevDiagnosticLog-task1-*；本轮验证 JSON 独立记录新源码/构建哈希，不改写 Task 5 历史验收。
- 尚未在 GUI 中复现，不声称切档已修好；不接官方服务、不做硬件测试，不提交推送。

## 独立审查收尾

独立静态审查发现：键盘或普通属性通知首次写日志失败时，界面可能仍显示实时保存。已补 Failed 事件：首次错误在锁内保存，离锁后只通知一次；窗口复用现有 UI 队列更新提示，关闭时退订。新增 DevLogWriteFailureNotifiesOnce 红绿用例覆盖回调能读到错误、成功写不通知及重复失败不再通知。修订后 App Dev 与 Tests 再次离线构建退出 0、0 警告、0 错误，全量 232/232 通过；独立复核未发现剩余重要问题。复核只检查源码，不代表 GUI 实际表现已通过。
