# 完整 CPU 60/75 W：四包编号及后续范围

2026-12-11。本附件记录已授权的纯离线Prepare、两指针创建和只文件Verify，不构成候选的UAC、服务或硬件现场许可。使用已验收的pf三组部署，完整schema4包不能替代或继承旧schema2/Monster基准。

| 用途 | PackageId | package.json SHA-256 |
| --- | --- | --- |
| 60 W完整基准（不执行） | `9556dff2-f503-428b-b289-37ae15e75ee4` | `21B69A3FC3216CE9F58A4223BB274B873D0B8C8C0C9205FC84348EC2498D0363` |
| 60 W完整候选 | `bc690edf-4474-4db5-85ff-44c21b54a2ec` | `C6FCB6B2E270CF9723637A3E26012CFA88967D70E88F7C9B6D673EF2C22B4C3E` |
| 75 W完整基准（不执行） | `309c6e15-8162-4549-bbe6-a468f3e829a3` | `B3240018B1254C34368413CBDECE660E54358DED56F1577490C518D2EC83ADC6` |
| 75 W完整候选 | `4d054de3-94fd-4ffb-b500-b12e0d5c77ef` | `74BADEE2E8E9FAD0F1C55658138AE67A6059F77A6E8DEBEEC7C3270D71FC7476` |

包路径为`.tools/gcu-pl1-control/packages/<PackageId无连字符>/package.json`，每包1360827字节、6528项输入，四包各Prepare一次。相同功率的基准和候选完整scope/runtime/有序files一致，四包files/runtime相同；跨功率scope仅kind/applyPl1不同。runtime为PowerShell7.6.9/.NET10.0.14/X64。

完整kind为`cpu_gaming60_4w3s_v1`、`cpu_gaming75_4w3s_v1`。新指针`.tools/gcu-pl1-control/full60-input-baseline.json`、`full75-input-baseline.json`各使用schemaVersion1/packageId/sha256，分别指向本档基准，与候选编号不同。两个候选各一次普通权限`Invoke-GcuFullCpuMeasurement.ps1 -VerifyPrepared`返回verified、executed=false，全部当前输入匹配；没有运行候选，也没有CaptureId。

相比旧Monster包6526项，路径集合新增`Invoke-GcuFullCpuMeasurement.ps1`和`Start-GcuFullCpuMeasurement.ps1`两项。本轮使用真实全部输入，不以11个资源摘要引用冒充基准；包括生产App、CPU CLI、控制/历史脚本、工程内dotnet host/fxr/shared runtime、DTS依赖、固定Blender安装、场景和benchmark脚本。旧三指针和旧包/结果/回执均保留，旧输入失配不能通过新包消除。

## 拟议下一现场（本轮未执行）

只考虑上述60 W和75 W候选，各最多一次；两个基准永不执行。游戏Profile-1、operatingMode1/profileIndex0，仅PL1为80→60→80或80→75→80，PL2/PL4及其他字段保持，官方服务可能保存整份profile/log。它可能涉及官方程序C盘文件，本轮Prepare/Verify没有这些副作用，下一现场需明确覆盖。

每档4套外层预热+3套计分，每套依序monster/junkshop/classroom，共7套、21次场景full渲染。只统计3套scoring，保留全部原件及波动。普通权限前台Start-GcuFullCpuMeasurement.ps1先Verify后该档至多一次隐藏UAC，拒绝/未知/取消不重试、不自动续另一档或GPU。

保持同一满风扇设置、支架、交流电和后台条件；首档前连续空闲至少10分钟。先60 W完整成绩、清理、条件恢复、历史及包装退出全部验收，再从完整退出起连续空闲至少10分钟，才考虑75 W；辅助显示仍高时最多额外自然冷却20分钟，仍不符结束。两档首条有效原DTS均≤70°C、差≤3°C，是事后原件配对条件，程序没有写PL1前70°C门控，也没有自动等温控制。RPM/室温未测时如实未知。

首套温度>80°C拒绝、瞬时≥95°C或每套≥90°C连续10秒请求停止；DTS目标50ms、年龄/检查间隔100ms约束保持，软件不承诺硬实时物理停机。失败或取消结束本组，不补跑、不换号续跑。正常取消只写本档前台目录cancel.request并等待worker/负载/采样/连接清理和条件恢复，不能用关窗、Ctrl+C、Kill或宿主停止按钮替代。

现场分层验收成绩完整、恢复安全、配对条件及遥测可用性。恢复观察不升级hardwareVerified；真实EMI能量时间语义仍未证明，同窗功耗未知，formalEligible=false，不产生正式推荐或CPU→GPU验收。本附件没有提供直接现场执行命令。

准备结果及原始日志见[本轮报告](../.tools/gcu-full-cpu-packages-20261211/result-report.md)、[验证记录](../.tools/gcu-full-cpu-packages-20261211/verification.json)；规则见[完整配对设计](superpowers/specs/2026-12-11-gcu-cpu-60-75-full-pair-design.md)。
