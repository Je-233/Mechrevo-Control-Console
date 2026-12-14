# 计分标记修复后的完整游戏测量交接 · 2026-12-13

两档已完成[本地部署和离线验收](../outputs/cpu-priority/markers-20261213/result-report.md)。[本次单次许可](../outputs/cpu-priority/markers-20261213/handoff-60w/authorization-60w.json)只覆盖 60 W 候选 `3ffe5187`，该许可已使用。75 W 候选 `19232282` 未启动、未获许可。上次候选 d533acdb 的许可已使用，原 75 W 候选 73c74196 不续跑。此前[失败记录](../outputs/cpu-priority/full-20261213/acceptance-60w/result-report.md)保留原状。

| 功耗档 | 用途 | 包编号 | SHA-256 文件摘要 |
| --- | --- | --- | --- |
| 60 W | 基准 | `384663f5-5ce4-4c7c-ae17-1e839a41dc03` | `86A3D0E9312C2B9AAECED10E4E243701D7009876E7A7F44B68560995B45A0DDA` |
| 60 W | 候选 | `3ffe5187-0283-4b52-9b7e-079f02759aea` | `3A58C53DC837A0692F4964901928C8A97BA7D909EACD11EDE43B4B16368C2F68` |
| 75 W | 基准 | `35c0591f-e0da-411c-bfb0-85f39977a8af` | `0496DA6751B0C31C95B8953756D5E7D140FDB5B12F95AC8E3FA515D76A8F04F4` |
| 75 W | 候选 | `19232282-7273-404e-9d27-80d010ac0e17` | `98B494CB602FD68FC177C188AEA0386EE559A510CB79A191296E19B5D9DB3910` |

基准仅供核对。四份清单的 6,528 项输入和运行环境相同。两档测量范围仅目标功耗和测量类型不同。[候选核验回执](../outputs/cpu-priority/markers-20261213/verify-results.json)记录了各自独立的基准。

## 首档 60 W 已完成

[现场验收](../outputs/cpu-priority/markers-20261213/acceptance-60w/result-report.md)确认四套预热和三套计分通过，21 个场景的标记完整。三套总分平均 56.8892 样本/分钟。清理完成，控制记录显示原 80 W 配置已恢复，未独立核实硬件恢复。[清单](../outputs/cpu-priority/markers-20261213/acceptance-60w/manifest-validation.stdout.json)和[历史](../outputs/cpu-priority/markers-20261213/acceptance-60w/history.stdout.json)已通过。前台于北京时间 2026-12-13 06:21:48.1559806 退出，原启动和取消命令均不再使用。

本次首温 29°C，最高 40°C。21 次渲染的平均功耗为 18.27 W，较上次有明显差异，见[原始能量对照](../outputs/cpu-priority/markers-20261213/acceptance-60w/power-comparison.json)。60 W 是设定上限。[事后电源设置及系统日志](../outputs/cpu-priority/markers-20261213/power-review-60w/result-report.md)未发现当前方案设置了明确的处理器频率上限，仍缺少运行时限速原因。用户确认没有手动更改，脚本启动后全程未操作电脑。[后续对照](../outputs/cpu-priority/markers-20261213/power-timeline-60w/result-report.md)显示第一套内部预热已偏慢。后续建议先核对写入功耗上限前后的处理器状态，再决定配对。若仍按本组原条件安排，连续空闲须由用户确认，第二档首温需在 26–32°C。未授权 75 W、显卡或跟踪。

## 验收与后续配对

每档四套预热、三套计分，每套按 monster、junkshop、classroom 顺序渲染。保留 12 线程配置，核对 21 次场景身份、成绩与计时，尤其关注计分时段的开始与结束标记。每套启动后温控线程提高优先级，退出循环后恢复原值。50 毫秒检查目标、100 毫秒保护、首套起温高于 80°C 拒绝、达到 95°C 或持续达到 90°C 满 10 秒停止的规则均保持。

60 W 的完整成绩、清理、恢复观察、历史和前台退出均通过后，从实际退出时间起连续空闲至少 600 秒，才单独考虑 75 W。两档首个有效温度均需不高于 70°C，且差不超过 3°C。该项在应用功耗设置后核对。没有自动续档或显卡测量。正式推荐仍关闭。
