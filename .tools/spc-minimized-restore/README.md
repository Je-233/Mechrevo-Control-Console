后续已用本目录中的两份窗口快照修复定位并完成离线回归。新版和日志在[独立的离线验证目录](../spc-detached-restore-20261203/README.md)，本目录保留上次补丁和实机记录。

12 月 3 日第三次新版补验发现 `watch-no-load.mjs` 把界面准备和 UAC 等待算进十分钟期限，导致触发前退出。现已将期限改为首次发现新控制日志后起算；等待新日志期间由本轮操作负责结束观察进程。原 5 秒动作有效期及开始恢复时拒绝保持不变。旧脚本副本、先失败后通过的 2 项模拟时钟用例及 9 项响应器回归在[signal-minimizer](../spc-detached-restore-20261203/signal-minimizer/README.md)，修正后未实机运行。旧验收原件保持不变。

补丁已应用，此前主程序及配套助手、测试工程 Release 构建均为 0 警告、0 错误，35/35 项定向回归通过。12 月 3 日两次无负载运行覆盖了不同的窗口状态：[保持展开时自动恢复成功](acceptance/README.md)；[已最小化时自动恢复失败，人工恢复后只确认官方页面](minimized-run/README.md)。

- `minimized-run/`：第二次无负载补验的启动环境和控制结果基线，`现场/` 保存最终窗口时间线、人工收尾和完整性核对。[现场记录](minimized-run/README.md)
- `before/`、`before-manifest.json`：八个补丁目标的应用前状态，包括六个已有文件副本及两项不存在记录。
- `spc-minimized-restore.patch`、`patch-applied.json`：补丁与应用核对结果。
- `Verify.ps1`、`Build.props`：复用已有离线构建脚本，仅改为本轮独立的 `.build/mr/` 输出和 `.build/mre/` 环境。
- `Restore-*`、`Build-*`、`Test-*`：本轮还原、构建、定向回归日志。
- `built-artifacts.json`：新版主程序与配套助手的摘要；主程序目录的助手与独立助手构建目录逐文件匹配。
- `acceptance/` 保存现场启动、官方页面、程序结果、退出记录、原始结果索引以及模拟回放输入和输出。
- `watch-no-load.mjs` 只读等待新无负载运行的两路 75 W 读数。`replay-watch.test.mjs` 用已有记录验证提示时机。用法见[现场记录](acceptance/README.md)。
