# 完整游戏 60 W 与 75 W 测量交接 · 2026-12-13

**本组已结束。60 W 候选已执行一次，验收失败。75 W 未启动，不续跑。** [现场验收](../outputs/cpu-priority/full-20261213/acceptance-60w/result-report.md)和[离线回放](../outputs/cpu-priority/full-20261213/acceptance-60w/full-parser-replay.json)记录了结果。候选 d533acdb 的四套预热、三套计分和 21 次渲染全部完成。第 2 套计分的 classroom 结束标记前粘连了进度条后半段，程序漏读该标记，最终清单不完整，不能使用本次成绩。21,108 个温控间隔最长 65.4882 毫秒，没有超出 100 毫秒。单次许可已使用，原启动与取消命令仅供追溯。

[原授权](../outputs/cpu-priority/full-20261213/handoff-60w/authorization-60w.json)、[启动前交接原文](../outputs/cpu-priority/full-20261213/acceptance-60w/before/docs/gcu-full-cpu-highest-pair-2026-12-13.md)、[离线验收](../outputs/cpu-priority/full-20261213/result-report.md)和[候选核验回执](../outputs/cpu-priority/full-20261213/verify-results.json)保留各时点记录。下表基准仅供核对。

| 功耗档 | 用途 | 包编号 | SHA-256 文件摘要 |
| --- | --- | --- | --- |
| 60 W | 基准 | `738dd864-4a23-460e-88f3-69c7f81a613f` | `92B74BA1AB18B8DC72A65DFDF70AE54084B0023CB9718E455CD14A11FC69998E` |
| 60 W | 候选 | `d533acdb-8546-4f59-b9d9-d6fb963a9ad6` | `927955BDB729BB3037A43613A44864A5252497DE14A1B665D4C6745FA2DB5DA4` |
| 75 W | 基准 | `a6a4ae34-fccb-4bb2-ad2c-bcdbdd399485` | `1F14AEF0744F47A7E49C871A012B26487B30DB3B49335DADC409D59836A5C11C` |
| 75 W | 候选 | `73c74196-6b2d-48e8-a7f5-810810a07f98` | `D626365242F96E40970E1D5FF7FE74DA54D5CC504BCA1DF4E47F3B654D3D3E7D` |

四包均为第 4 版清单。每份包含相同的 6,528 个有序输入，运行环境相同。两档只在测量类型和目标功耗上有差异。序号、摘要和实际文件以[包清单](../outputs/cpu-priority/full-20261213/packages-summary.json)为准。修改运行程序或包输入后，当前核验结论不能沿用。

## 原定验收与配对条件（本组未满足）

- 每档均为四套预热、三套计分。每套按 monster、junkshop、classroom 的顺序运行，保留 12 线程渲染配置。清单、成绩、身份和全部 21 次场景都要完整。只用三套计分计算成绩。
- 首次检查和负载启动保持 `AboveNormal`。每套启动后至温控循环退出使用 `Highest`，随后恢复原值。核对每套清单 `captureTrace.suites[].safetyPriority` 的原值、设置读回、恢复读回和错误。目标间隔 50 毫秒，最大检查间隔及样本年龄仍为 100 毫秒。首套启动温度高于 80°C 拒绝，达到 95°C 或连续达到 90°C 满 10 秒停止。
- 验收还要看清理、恢复、历史检查和包装退出原件。配置回到原值只能证明控制记录与档案的观察结果。独立硬件恢复需要单独证据。
- 60 W 完整通过并退出后，从前台退出时间算起连续空闲至少 600 秒，再单独确认是否启动 75 W。两档首个有效处理器温度读数均需不高于 70°C，且差值不超过 3°C。这是配对验收条件，在应用设置之后才能核对。不会自动续档或启动显卡测量。

此前独立诊断 0e843b3c 的七套成绩只作为方案依据。不能把它并入本组，旧许可也不沿用。75 W 实际效果、同一计分时间段的功耗和有效频率仍需证据。正式推荐关闭。
