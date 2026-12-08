# S4 满风扇 60/75 W 短时对照：固定编号附件

2026-12-08。**离线准备已完成；两个新候选尚未执行，尚未获得本组现场许可。** 三份输入基准永不执行；旧现场许可和已消费包不复用。

本附件基于包含 S1 实测平均频率与 S2 独立恢复泛化的当前完整代码，统一部署至 `.build/s4`。2026-12-07 的[原范围](gcu-monster-60-75-matched-fan-scope-2026-12-07.md)和[原编号附件](gcu-monster-60-75-matched-fan-packages-2026-12-07.md)保留原字节，作为流程契约参考；其中旧构建、旧编号和旧实现限制属于历史时点，不作为本轮许可或当前实现证明。

| 用途 | PackageId（候选未来执行时等于 RunId） | package.json SHA-256 | 字节 |
| --- | --- | --- | ---: |
| 共同 App 输入基准（只对照、永不执行） | `d20722aa-3bc0-4d06-9c95-a83ed300b7d3` | `06F6A8D773DF49B79F5E6713C77641FC1DBF6B2CA1A37268D051242082D6B038` | 1360354 |
| 75 W monster 输入基准（只对照、永不执行） | `59c97af0-3ddb-4b6a-91e9-1eec21ab6bc2` | `32CCE455DFAB468BCEAADC3FA1311488429B163A1DF80B2EC403163FBDE6E916` | 1360727 |
| 60 W monster 输入基准（只对照、永不执行） | `562a82d8-3c8c-4458-858d-9503f2b3fbd7` | `51FF8612E0D3346C3B1126519B5D57B73C2E1A973C9B6F995C09F15A122F4D19` | 1360727 |
| 第一档：60 W 新候选 | `8be48f01-3766-475a-8125-b57cf784dad1` | `39B8F401E0D6C1761CB1604CA7E65D74D24B51A4C227A86CF1BF06A56C9D2583` | 1360727 |
| 第二档：75 W 新候选 | `b593a7ed-a2a5-46be-a2c9-d8282ca2ceef` | `464F7AE819FDD90A32634860148A3FC90B8A11DA6E3338FAD3424788F3823872` | 1360727 |

五包位于 `.tools/gcu-pl1-control/packages/<PackageId:N>/package.json`，每个新编号只 Prepare 一次。App 基准为 schema2，四个 monster 包为 schema3；均为 prepared、executed=false，完整输入数为 6526，路径、顺序和 SHA 与当前输入逐项一致。runtime 完全一致，60/75 W monster scope 只在 kind 与 applyPl1 上不同。

746 项 App 部署、22 项必需资源、四组 DLL 和五处 Core DLL 摘要核对通过。runtime 为 PowerShell 7.6.9 / .NET 10.0.14 / X64。固定 rr 四组件只核文件摘要，未加载或访问设备。三指针已同时更新，旧指针原字节备份和全部旧包保持。

两候选初次普通权限 Verify 均 exit0/verified；App 基准通过 Read-GcuPreparedCpuPackage 及完整当前输入比较。生产 Test-GcuCpuHistory 与单独底层 --check-measurement-history 均通过，底层原始 JSON 为 allowed=true、reasons=[]。文档写完后的再次 Verify、最终文件保护及详情见[本轮报告](../.tools/gcu-s4-deployment-20261208/result-report.md)。这些只证明文件条件，不证明当前设备状态或恢复成功。

## 未来范围获准后使用的普通权限命令

以下命令本轮仅记录，**没有执行授权，不要现在运行**。工作目录为本 D 盘工程，使用普通权限包装；包装内部以 Hidden 请求唯一一次 UAC。不能改为直接 RunPrepared，不能执行三份基准，不能无条件连续执行两条命令。

第一档：60 W 新候选：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' -PackageId '8be48f01-3766-475a-8125-b57cf784dad1' -ExpectedSha256 '39B8F401E0D6C1761CB1604CA7E65D74D24B51A4C227A86CF1BF06A56C9D2583' -Gaming60
```

本档正常取消路径：`.tools/gcu-pl1-control/evidence/monster-launch/8be48f013766475a8125b57cf784dad1/cancel.request`。只在已启动的包装目录创建此文件；包装在 results/started.once 后转交并等待完整收尾。不预建 results，不使用 Kill、Ctrl+C 或关闭宿主代替清理与恢复；取消任何一档即结束本组。

第二档：75 W 新候选：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' -PackageId 'b593a7ed-a2a5-46be-a2c9-d8282ca2ceef' -ExpectedSha256 '464F7AE819FDD90A32634860148A3FC90B8A11DA6E3338FAD3424788F3823872'
```

本档正常取消路径：`.tools/gcu-pl1-control/evidence/monster-launch/b593a7eda2a546bea2c9d8282ca2ceef/cancel.request`。只在已启动的包装目录创建此文件；包装在 results/started.once 后转交并等待完整收尾。不预建 results，不使用 Kill、Ctrl+C 或关闭宿主代替清理与恢复；取消任何一档即结束本组。

未来若单独批准现场：先确认官方实际游戏/Profile-1、官方窗口关闭、相同满风扇、支架、交流电和后台条件，首档至少空闲10分钟。先60 W一次；完整退出、清理与本轮80 W恢复有据、诊断可用、stopReason=begin_budget、历史通过且首条DTS≤70°C，才可在恢复退出后继续冷却至少10分钟，再75 W一次。两次原件首温均≤70°C且差≤3°C才构成相近起温配对；RPM未测则如实记录。任一条件不满足结束，不补跑。

保留 monster 一次内部预热和一次 full 尝试、BEGIN后5秒/总预算20秒先到请求停止、原80/95/90°C保护，以及清理确认后有条件的一次80 W恢复；无GPU、七套、调风扇或新设备接口。软件停止预算不代表硬时限。S2支持60/75 W合格来源的独立恢复不构成自动恢复或额外现场授权。S1仅在完整合格证据下产出平均频率，本次未产生任何测量证据，FormalEligible保持false。

未来现场需要另行明确本组编号、最多两次UAC、既有控制链以及官方服务自身C盘整档/日志副作用。助手产物限本工程。负载时只看保存文件，不截图或做Windows输入。每档运行原件按各自RunId/CaptureId保存；本轮未创建任何现场acceptance目录、launch.once、launch-completion、results或monster-launch目录。
