# 满风扇60/75 W短时对照：固定编号附件

2026-12-07。离线准备已完成；本附件与[完整范围](gcu-monster-60-75-matched-fan-scope-2026-12-07.md)共同界定未来的两档现场。**两候选尚未执行，尚未获本组现场许可。** 旧单次现场许可与已消费包不复用。

## 固定输入、包与基准

| 用途 | PackageId（候选执行时等于RunId） | package.json原字节SHA-256 | 字节 |
| --- | --- | --- | ---: |
| 60 W输入基准（只对照，不执行） | `cc2f1a88-fe15-49cf-917f-1961af89a338` | `9649C4F949A948A629170A06E2F67D90D1ED5A95080492E1BA5150F3501BA5C8` | 1361477 |
| 新75 W输入基准（只对照，不执行） | `89182c93-30bf-4542-b328-0c45c3df9212` | `537B7CB66E7346BC6C525BAE8CD117EA1CCE6A7104F6678F420E442F4BACD5CA` | 1361477 |
| 第一档：60 W唯一候选 | `47369933-9eb4-4dbb-8a21-0c7d1434722c` | `1EEA5B6AF1DADD2021DD12F86C2666B6FED4AA3013690F98E19DBA4E08A48BDE` | 1361477 |
| 第二档：75 W唯一候选 | `9e5889e7-f563-4ea4-b06a-c59772968eac` | `7FDA8BEC6FFCB71D4367DB1CA5C99F44C199E52CEED279B7D296DBD1039FC92C` | 1361477 |

四包均schema3、6,526项输入，路径/顺序/SHA及runtime逐项相同；均prepared、executed=false。两档scope仅kind与applyPl1不同。使用同一g60构建，PowerShell 7.6.9 / .NET 10.0.14 / X64。746项App部署与既有g60交付一致、22必需项齐全、四组DLL一致；rr四可信组件仅核文件摘要，未读固件。本范围不启动App。

本轮恰好三次Prepare：新的75 W基准、60 W候选、75 W候选各一次；60 W原基准未重建。75 W基准指针已从旧gmp的`b7ad275a-6825-4dee-bf4d-2393ec1cc02e`切到`89182c93-30bf-4542-b328-0c45c3df9212`，旧指针字节已备份，旧包保留。共同App及60 W两个指针未变。依据：[包比较](../.tools/gcu-matched-fan-package-20261207/package-comparison.json)、[指针变更](../.tools/gcu-matched-fan-package-20261207/pointer-update.json)、[预检](../.tools/gcu-matched-fan-package-20261207/Preflight.stdout.json)。

新60/75候选的正式Verify各执行一次，均exit0/verified、6,526输入匹配；纯文件历史exit0、allowed=true、reasons=[]，stderr为空。这些只证明当时文件条件，不是当前硬件状态。四包目前都没有launch.once、launch-completion、results、monster-launch或共同JSON，两个基准不得运行。

## 未来两档现场的具体顺序

1. 确认实际游戏模式/Profile-1，官方窗口关闭，满风扇、支架、交流供电和后台软件条件固定。首档前至少10分钟空闲；已有温度/RPM界面可以提供准备末段数值，未知则如实未测，不安装监控或额外接硬件。
2. 先运行下列60 W普通权限包装一次；它会重新Verify全部当前输入和取消标记，通过后才请求本档唯一UAC。进入服务基线后最多一次60 W请求，monster内部预热一次、full尝试一次，BEGIN后5秒或总预算20秒先到请求停止，保留原80/95/90°C保护。
3. 等待完整PS退出、退出/清理/本轮observed_original恢复80 W有据、清单与历史通过、诊断可用且stopReason=begin_budget；首条有效DTS≤70°C。全部满足才继续第二档；否则本组结束，不补跑。
4. 从首档恢复与退出后至少空闲10分钟，风扇与其他条件不变。若已有辅助温度显示仍不符合目标，最多额外自然冷却20分钟；仍不满足结束本组。满足后仅执行下列75 W包装一次，最多第二次UAC。
5. 两次原件首条有效DTS均≤70°C、差≤3°C才作起温配对。该条件是原件事后验收，程序没有新增自动等温或写前70°C门控；第二档已执行但不配对则记录未配对，不增加第三次。所有停止、恢复与解释边界以完整范围为准。

## 仅在现场范围获准后使用的命令

工作目录固定为本D盘工程；普通权限运行现有包装，后台启动须Hidden。不能改为直接RunPrepared，不能执行两个输入基准，也不能把两条命令不加判断地连续运行。第一档收尾和冷却条件未满足，不执行第二条。

第一档60 W：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive `
  -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' `
  -PackageId '47369933-9eb4-4dbb-8a21-0c7d1434722c' `
  -ExpectedSha256 '1EEA5B6AF1DADD2021DD12F86C2666B6FED4AA3013690F98E19DBA4E08A48BDE' `
  -Gaming60
```

本档正常取消标记：`.tools/gcu-pl1-control/evidence/monster-launch/473699339eb44dbb8a210c7d1434722c/cancel.request`。只在已启动的包装目录创建，既有包装等待results/started.once后转交；不预建results，不Kill/Ctrl+C或关闭宿主代替收尾。取消任一档即结束本组。

第二档75 W（仅首档继续条件满足后）：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive `
  -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' `
  -PackageId '9e5889e7-f563-4ea4-b06a-c59772968eac' `
  -ExpectedSha256 '7FDA8BEC6FFCB71D4367DB1CA5C99F44C199E52CEED279B7D296DBD1039FC92C'
```

本档正常取消标记：`.tools/gcu-pl1-control/evidence/monster-launch/9e5889e7f5634ea4b06ac59772968eac/cancel.request`。只在已启动的包装目录创建，既有包装等待results/started.once后转交；不预建results，不Kill/Ctrl+C或关闭宿主代替收尾。取消任一档即结束本组。

## 许可、输出与终态

本组最多两个UAC、两次独立负载session，各档最多一次60/75 W请求和满足完整条件时一次80 W恢复。任一失败/温停/取消/身份或历史问题不自动重试、不换编号补跑。冲突、清理未知或服务故障可能不恢复；保留门禁，不追加独立恢复或读回。60 W恢复未知不可借旧75 W恢复回执解锁。预算与温停是软件停止请求，不是同步设备调用、退出或恢复硬时限。

现场会通过既有控制链读取服务身份/凭据、当前官方档案、固件与CPU遥测，并包含官方服务自身在C盘保存整档和日志的副作用；助手不另复制/展示凭据或修改风扇/服务/系统设置。助手环境、缓存和日志仅本工程。负载期间只读已保存文件，不做截图/Windows输入，避免Codex设备动效成为额外GUI活动；不声称后台GPU占用为零。

原件按本档RunId保存到packages、evidence/monster-launch、results；CPU另生成CaptureId，采集在`.tools/blender/results/blender-cpu-stage-<CaptureId:N>/`。未来本组授权、条件、进程及收尾汇总放`.tools/gcu-matched-fan-package-20261207/acceptance/`，本轮尚未创建；两档分开标记。使用原缓存`.tools/blender/r/`、`.tools/q/`，不搬移旧原件。

原failed/cancelled或exit1与diagnosticUsable、cleanup、recovery和history.allowed分别判断，不改原件使状态好看。无GPU、七套成绩或正式推荐；正式资格false、实际平均频率null保持。相同风扇设置而RPM未测、同样起温而热状态可能不同、固定先后顺序和每档仅一次，都限制因果/长期安全解释。

本附件完成后，下一步是确认覆盖以上两档及官方C盘副作用的一次现场范围；随后才核对当时条件并启动第一档。当前离线准备不消耗现场启动次数。
