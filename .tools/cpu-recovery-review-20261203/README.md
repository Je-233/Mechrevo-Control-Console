# CPU 原功耗的只读复核

共同测量保留原来的失败结果。新的“只读复核原功耗”按钮用于核对那次写入之前的设置是否已经恢复：输入共同运行编号，在官方 SPC 打开“游戏模式 - Profile-1”，保持页面可见。助手读一次页面、一次固件、再读一次页面；同一窗口和控件的两次页面读数及中间的固件读数，都必须等于旧原件记载的 PL1 80 W、PL2 80 W、PL4 165 W。

通过后，产品在 `outputs/cpu-gpu/recovery/<RunId>.json` 单独保存凭据；读取经过和失败说明位于 `outputs/cpu-gpu/recovery-attempts/<CheckId>/`。凭据关联原共同记录、CPU 原件及本次读取，不修改历史的恢复状态或成绩。已被阻止的会话仍须完全退出并重新打开，程序会重新检查全部历史记录。此入口不调整功耗、不展开窗口、不切档、不运行 Blender 或 Direct3D。

## 本次离线证据

- **最终验收：113/113 项通过**，包括 18 项复核专用测试和 95 项相关回归。Tests、CPU 控制助手、WinUI 主程序 Release 构建各为 0 警告、0 错误。七个主程序目录产物及测试程序集的摘要见[新版产物](release-artifacts.json)；55 项旧文件、旧产物均与固定清单一致，详见[保护核对](protected-after.json)。[最终验收摘要](verification.json)列出实际构建和测试批次。没有运行新版 GUI、提升权限、读取固件或启动 CPU/GPU 负载。
- [修正交接和红绿测试](task-1.md)：先用测试重现再次复核失败后当前窗口未锁住、原件改变后旧失败不可读等问题，再修正；定向 14/14，通过后纳入最终 113 项。
- [真实旧记录的文件预检](original-preflight.json)：用与产品相同的文件读取代码只读检查 `5d95466c-84cd-41df-ab86-bb9b0f723a09`；共同记录和 CPU 原件一致，保存的基线符合复核条件，现有历史仍报告该编号恢复未确认。未向产品安装硬件回调、未执行实际复核，磁盘里的旧读数不代表现在的固件状态。
- [独立审查](independent-review.md)和[进度](progress.md)：记录初版发现的实际问题及处理情况。`before/`、`source-before.json` 保存 109 份改前源码及其哈希；[源码差异](review.patch)按相对路径列出本轮产品和测试改动。
- `Verify.ps1`、`Build.props` 使用离线依赖和工程内 `.build/rr`、`.build/rre`。每批 `Build-*/`、`Test-*/` 目录均保留独立日志与退出状态；早期红测属于开发证据，不代表最终验收。
- [设计](../../docs/superpowers/specs/2026-12-03-cpu-recovery-review-design.md)及[实施计划](../../docs/superpowers/plans/2026-12-03-cpu-recovery-review.md)。原始失败的官方记录和 [Low power 下的独立读取](../pl1-mismatch-audit-20261203/recovery-read/README.md)都保留，后者不能代替 Profile-1 的核对。

## 后续实机结果（2026-12-04）

单次实机复核已完成：游戏 Profile-1 页面前后与固件均为 PL1 80 W、PL2 80 W、PL4 165 W。主程序完全退出并重开后，按旧编号加载仍显示上次失败及本次独立复核；两个测量入口可用，未启动测量。原始离线预检记录描述的是复核前的状态。详见[实机验收、只读凭据及重开读回证据](acceptance/README.md)。
