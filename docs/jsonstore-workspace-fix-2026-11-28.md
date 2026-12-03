# JsonStore 当前工作目录修复（2026-11-28）

## 问题与改动范围

工程已改名，`JsonStore.AllowedWorkspaceRoot` 仍指向旧中文目录，导致当前工程下的存储实例被路径校验拒绝。修复只更新固定工程根，保留构造时和读写时的目录边界、重解析点拒绝及原有数据保护。

当前根为 `D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​`；两个末级目录名各包含两个 U+200B，源码用显式转义表示。此修复继续固定到当前工程，不实现任意目录配置或自动迁移历史报告。

测试使用独立于产品常量的当前根，验证当前目录内的保存、读取，以及相邻同前缀、父目录等越界路径的拒绝。只运行工程内离线测试；不运行 GUI、Blender、WPR、硬件探针或官方服务。

## 验证记录

- 失败验证：仅运行 `CurrentWorkspaceSettingsAndReportsRoundTrip`，退出码 1，0/1 通过；在 `JsonStore` 构造函数中明确因旧目录限制而失败，尚未创建测试目录。见 [RED 日志](../.tools/build-environment/logs/jsonstore-current-workspace-2026-11-28/red-current-workspace.log)。
- 修复后：同一回归退出码 0，1/1 通过；`ExternalAndReparsePathsAreRejected` 退出码 0，1/1 通过，覆盖盘符根、相邻同前缀、`..` 越界及符号链接拒绝。见 [读写日志](../.tools/build-environment/logs/jsonstore-current-workspace-2026-11-28/green-current-workspace.log)、[边界日志](../.tools/build-environment/logs/jsonstore-current-workspace-2026-11-28/green-path-boundary.log)。
- Core 与主测试项目的隔离 Release 构建通过，0 警告、0 错误。见 [构建日志](../.tools/build-environment/logs/jsonstore-current-workspace-2026-11-28/green-build.log)。
- 主离线全量回归退出码 0，455/455 通过，无 `FAIL` 记录。见 [全量日志](../.tools/build-environment/logs/jsonstore-current-workspace-2026-11-28/green-all-tests.log)。其中异常和用法文字来自预期失败场景；少量 SHA-256 内存计算为真实计算，设备、服务、ETW 和负载执行使用替身，未启动实机跑分。
- 新构建、临时目录、缓存和日志位于 [本轮验证目录](../.tools/build-environment/logs/jsonstore-current-workspace-2026-11-28/)；NuGet 源清空，复用工程内 SDK 和包缓存。
- 本轮开始时源码与根文档未被 Git 跟踪，因此使用该验证目录的 `baseline/` 文件比对本轮改动。
- 已核对产品源码只有允许根常量一行改变，解码后的常量与当前工作目录逐字符一致。独立代码审查通过，无 Critical、Important 或 Minor 问题。

本轮共使用三个子代理，分别补回归测试、只读核查全量离线执行范围及独立代码审查。主线程执行构建和测试。审查确认固定边界没有放宽，新增用例只清理当前工程内本次 GUID 子目录；GUI 接入、真实温控与正式测算不在本轮交付范围。

## 交付边界

这项修复针对存储层。主窗口目前仍向 `MainViewModel` 传入空存储及不可用的正式测算适配器；完成此修复不等于主界面报告功能或正式 CPU/GPU 测算已接通。

此前 Blender 离线收尾及 `preparation-verification.json` 中状态文档摘要保留为当时的核验快照，本次不重写历史运行包或授权记录。
