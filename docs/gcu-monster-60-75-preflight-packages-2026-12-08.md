# preflight新版60/75 W配对新包编号附件

2026-12-08。纯离线准备，两个候选尚未执行、没有现场许可。三个基准只对照、永不执行。本附件采用新pf部署，包含S1/S2/S4及preflightCode补强；旧范围和两份旧编号附件保持原字节。

| 用途 | PackageId（候选未来等于RunId） | SHA-256 | 字节 |
| --- | --- | --- | ---: |
| App基准 | `73dd1bde-84f4-414b-9d2d-b2cf69d6dc4b` | `3CFEB58A85FE66B109FA4B1CCCB02C4FB9E4CB369E02C3816F3AAAA2E497CBCB` | 1360354 |
| 75 W基准 | `ff229982-c8bd-4279-969c-eb3c77a48844` | `434257E7AC7C092E940D674B9B1865EF9206D531D0E4E11624679B723E5764DD` | 1360727 |
| 60 W基准 | `28efbf5a-a6e0-4cc4-877b-42f5d347e52b` | `8631853D062B6F16FD6BC272256809556B9976FBE186584149D69F2D03C24BE3` | 1360727 |
| 60 W候选 | `ceda00f0-ccf6-4fd3-90e8-875080c21998` | `A8452C6BB0EF46F6E30FFDA79D1881A8D2DBFC096237EB1341B80B11F8D69ED8` | 1360727 |
| 75 W候选 | `b0485097-ae4e-44f7-85f6-3ccf3981300e` | `4E84776AFEF10923D30817E1F0C8EBB79405C0CA2AEF226EA5CE4E39D262F9E1` | 1360727 |

包位于 `.tools/gcu-pl1-control/packages/<PackageId:N>/package.json`。五包各Prepare一次，完整输入数 6526，路径、顺序、SHA及runtime一致；monster两档仅kind/applyPl1不同。三指针已刷新且旧字节已备份。App基准按生产读取函数核验，两个候选普通权限Verify通过。

部署 `.build/pf`，环境与缓存 `.build/pfe`；App 746 个文件、22 项必需资源，四组DLL摘要匹配。PowerShell 7.6.9 / .NET 10.0.14 / X64。生产历史入口及底层原始JSON均exit0、allowed=true/reasons=[]。这仅证明文件条件。

## 未来现场范围（需要另行授权）

沿用[原配对范围](gcu-monster-60-75-matched-fan-scope-2026-12-07.md)中的负载、温控、恢复及比较条件，旧构建/编号/实现限制以本附件为准。先60 W一次，完整退出、清理和本轮80 W恢复有据、诊断可用、stopReason=begin_budget、历史通过、首条DTS≤70°C后，才考虑75 W一次。每档前至少10分钟空闲；第二档从第一档恢复且包装完整退出后计时，必须记录实际时间。两档首条有效DTS均≤70°C、差≤3°C才满足配对标准；程序未新增70°C或3°C自动门控。

条件为官方实际游戏/Profile-1、官方窗口关闭、同一满风扇设置/支架/交流电/后台环境；RPM及室温未测就明确记未测。保留一次monster预热及full尝试、BEGIN后5秒/总20秒先到请求停止，80/95/90°C保护和清理后条件恢复80 W，不扩展到GPU或七套。任一条件失败即结束，不补跑。

未来需要单独确认这两个编号、最多两次UAC、既有控制链及官方服务自身C盘整档/日志副作用。应由用户在前台普通PowerShell启动，避免此前助手隔离桌面导致UAC不可见；不从助手隔离桌面自动发起。以下仅为待许可命令，本轮没有执行。

60 W候选：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' -PackageId 'ceda00f0-ccf6-4fd3-90e8-875080c21998' -ExpectedSha256 'A8452C6BB0EF46F6E30FFDA79D1881A8D2DBFC096237EB1341B80B11F8D69ED8' -Gaming60
```

正常取消路径：`.tools/gcu-pl1-control/evidence/monster-launch/ceda00f0ccf64fd390e8875080c21998/cancel.request`。仅在已启动包装目录创建，等完整清理与恢复退出；不预建results，不以Kill/Ctrl+C替代收尾。取消即结束本组。

75 W候选：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' -PackageId 'b0485097-ae4e-44f7-85f6-3ccf3981300e' -ExpectedSha256 '4E84776AFEF10923D30817E1F0C8EBB79405C0CA2AEF226EA5CE4E39D262F9E1'
```

正常取消路径：`.tools/gcu-pl1-control/evidence/monster-launch/b0485097ae4e44f785f63ccf3981300e/cancel.request`。仅在已启动包装目录创建，等完整清理与恢复退出；不预建results，不以Kill/Ctrl+C替代收尾。取消即结束本组。

preflightCode只保留11项精确白名单码，不能补造b593a7ed的旧原因，也不保证未来预检成功。S4历史分类仅识别固化旧源码及五字段异常，不自动接纳新版或六字段失败；新失败必须保留证据后另行评估。S1/S2没有赋予本轮正式推荐或自动恢复许可，FormalEligible仍false。

文件验收、文档后Verify、原件保护与新旧指针见[本轮报告](../.tools/gcu-preflight-deployment-20261208/result-report.md)。没有创建现场启动脚本或执行Start/RunPrepared。
