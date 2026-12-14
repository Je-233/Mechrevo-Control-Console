# direct75 新版 60/75 W 配对候选编号与执行范围

2026-12-11。本附件记录已授权的纯离线准备。三个基准永不执行；两个候选尚未运行，本附件不构成新编号的现场、UAC、服务或硬件许可。此前已消费的候选不复用，旧失败和现场证据保持。

| 用途 | PackageId | package.json 原字节 SHA-256 | 字节 |
| --- | --- | --- | ---: |
| App 输入基准 | `0d5f20ac-466c-4568-a442-0d3a14ccd31c` | `C021501375A3FA5B298720D44AB884332942B372EBF56DD778E1376EF1C854AD` | 1360354 |
| 75 W Monster 基准 | `f1e3041c-99aa-4aa3-8d14-895f77496cbe` | `BD5F440A36808C6746D29C9F07AB10063FA5546FE4788514B89AA55102868D07` | 1360727 |
| 60 W Monster 基准 | `ef7f860c-f212-4998-8b55-8a52af80e224` | `0CACB8703791879A6C03F092FCFB0538A6B73885B77E12AFA39A09B9E2B18DFA` | 1360727 |
| 60 W 新候选 | `3458a09e-167c-4135-8a56-6e9a9a11b4b2` | `5BFB4236B83F90CCFA68F467EBA5F69130B516D0A02F0D1CD7512E44025461C4` | 1360727 |
| 75 W 新候选 | `15df64ca-ef73-42fe-b4c4-7e3cfd96ff3d` | `320B8932928B22AF74A30A0D50B9DD51F6DEE8F0AA5C97ED6FA978ABF2CF9281` | 1360727 |

包路径为 `.tools/gcu-pl1-control/packages/<PackageId 无连字符>/package.json`。五包各 Prepare 一次，均绑定 6526 项输入；路径、顺序、SHA、runtime 与当前生产部署比对一致。60/75 W Monster scope 仅 `kind/applyPl1` 不同。App 基准为 CPU 4+3 类型，单独保留用于 App 输入核验，不能当作 Monster 候选执行。

三个指针分别绑定表中的 App / 75 W Monster / 60 W Monster 基准：`.tools/gcu-pl1-control/app-input-baseline.json`、`monster-input-baseline.json`、`monster60-input-baseline.json`。旧指针原字节保存在 `.tools/gcu-pf-paired-packages-20261211/before-pointers/`。两候选初次普通权限 Verify 已通过；最终 Verify、历史与文件保护结果见[本轮报告](../.tools/gcu-pf-paired-packages-20261211/result-report.md)。

## 本组固定范围

未来另行许可后，先 60 W，再按验收结果决定是否进入 75 W，每档最多一次。游戏模式/Profile-1，OperatingMode=1、profileIndex=0，原 PL1/PL2/PL4 为 80/80/165 W；仅 PL1 走 80→60→80 或 80→75→80，其他字段保持。各档只有 Monster 单场景、一个外层诊断，内部一次单样本预热与一次 full 尝试；BEGIN 后 5 秒或总计 20 秒先到时停止。250 ms 目标能量区间，50 ms DTS 目标采样，100 ms 年龄/间隔限制保持。程序仍在起温>80°C时拒绝，瞬时≥95°C或≥90°C持续10秒时停止。

两档须使用同一满风扇设置、支架摆放、交流供电与后台条件，无明显高占用。官方主程序应真正退出，不能只凭窗口消失或最小化判断；以后现场前再确认，本轮没有查询/操作当前官方进程、GUI、服务或配置。风扇RPM、室温未测，不能声称已经一致；不新增采集器或修改风扇策略。

首档前连续空闲至少10分钟；第二档从第一档**完整恢复且前台包装退出后**起算，连续冷却至少10分钟。按原[配对范围](gcu-monster-60-75-matched-fan-scope-2026-12-07.md)的自然冷却上限，辅助显示仍不达标时最多再等20分钟，仍不达标则取消。本附件的当前构建、五个新包和三指针取代旧范围中的准备编号/次数/构建说明，其他未变的验收边界继续适用。

只有60 W同时满足下列条件，才可考虑75 W：`stopReason=begin_budget`，`diagnosticUsable=true`、`diagnosticValidated=true`，CPU清理确认，`recovery=observed_original`，连接关闭、证据完整，身份/原件SHA核对通过，全局历史`allowed=true/reasons=[]`，管理员与包装均退出且无关联负载，首条有效原DTS≤70°C。预算停机保存成`failed/exit1`可能是正常形态，应按原件逐项验收，不能只看exitCode。

配对最终要求两档首条有效原DTS均≤70°C且差≤3°C；这是原件验收条件，程序没有自动实现等温门控。任何失败、取消或条件不符均结束本组，保留原件，不补跑、不换号续跑。短诊断仍`formalEligible=false`，不产生正式推荐或完整CPU/GPU测算验收。

## 仅供未来具名许可后的前台命令

现场须再确认两个新编号、上述当前条件、最多两次由用户处理的UAC，以及既有控制链和官方服务自身C盘整档/日志副作用。本轮准备未执行下列命令。由用户在前台**普通权限**PowerShell启动，助手不从隔离桌面提权，不自动连续启动两档。启动包装先文件Verify，再请求该档一次UAC。

先进入工程：

```powershell
Set-Location -LiteralPath 'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​'
```

60 W，唯一一次：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' -PackageId '3458a09e-167c-4135-8a56-6e9a9a11b4b2' -ExpectedSha256 '5BFB4236B83F90CCFA68F467EBA5F69130B516D0A02F0D1CD7512E44025461C4' -Gaming60
```

75 W，仅在首档全部验收并足时冷却后，唯一一次：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' -PackageId '15df64ca-ef73-42fe-b4c4-7e3cfd96ff3d' -ExpectedSha256 '320B8932928B22AF74A30A0D50B9DD51F6DEE8F0AA5C97ED6FA978ABF2CF9281'
```

对应包装已经启动后，如需取消，入口文件为：

- 60 W：`.tools/gcu-pl1-control/evidence/monster-launch/3458a09e167c41358a566e9a9a11b4b2/cancel.request`
- 75 W：`.tools/gcu-pl1-control/evidence/monster-launch/15df64caef7342feb4c47e3cfd96ff3d/cancel.request`

只在对应本轮包装启动后创建其取消文件，等待完整清理、恢复与退出；不预建results，不以关窗口、Ctrl+C、Kill或重复命令替代收尾。现场前须再次普通权限Verify，任何包摘要或输入变化都停止。

## 当前生产与历史依据

本轮沿用已部署`.build/pf/bin`的direct75分支，没有重建或重新部署产品。CPU DLL SHA-256为`42FD0B87A4F206CC67E9CC5355BB75453FBB14BFCF18708F5B25E120CA9E61CC`，六处Core为`9EC64337E9094231F1EEE079F815EE7FB854FBA83C4B5455DACAF7F582C55E22`。上一阶段113项精确回归证据摘要已核对，本轮未重复运行测试。

四份正式启动前失败处置回执及164个绑定角色保持，不重新Record；处置和文件历史放行不证明当前硬件状态、恢复成功或获得新的现场许可。部署依据见`.tools/gcu-pf-direct75-deployment-20261211/result-report.md`；本轮五包、指针、两轮Verify、原始History及保护证据统一在`.tools/gcu-pf-paired-packages-20261211/`。
