# pf 审计修正版 60/75 W 配对候选包编号

2026-12-10。本附件记录本次纯离线准备结果。60 W 和 75 W 候选均未执行；本附件不构成新的现场许可。三个基准仅作文件比较，永不执行。

| 用途 | PackageId（未来运行号） | SHA-256 | 字节 |
| --- | --- | --- | ---: |
| App 基准 | `1e1ca7a0-839f-4b9f-bad4-535a65a01d4d` | `84BB885249F5DAA91F9DB52CD94DD0839C8C3A24B5AF9AE4FD85484912342501` | 1,360,354 |
| 75 W 基准 | `8e170878-50c2-4dd4-9c5b-fffa46b5447a` | `CC91189B476B98162E4414E7EA2CBA6ECE2844F5EC8DEE2C8AE56BAE180BD1BD` | 1,360,727 |
| 60 W 基准 | `bb60c8b4-4883-4c9d-a31c-ac8cb7ff7612` | `1B1AE09C8F952FCFA6248C9E75EE80751D829C0CE273D39BF615D5344E685E59` | 1,360,727 |
| 60 W 候选 | `1009b751-4e6f-4483-b08e-45dfd5518b09` | `6D5FB3BA0BD166AA521C48EE9BDC32A3512A9ECC7C14F2C1E7C318AE558E0BD9` | 1,360,727 |
| 75 W 候选 | `db7f654a-9016-40ca-9390-73fd29c69e1b` | `0C706D6AB1299FC630943AA0C9068D0D367DA291997B5EE2957C99A8F3B912DB` | 1,360,727 |

包位于 `.tools/gcu-pl1-control/packages/<PackageId 无连字符>/package.json`。每包绑定 6,526 项输入；路径、顺序、SHA、runtime 和生产部署清单比对通过。三指针已刷新，旧指针字节保存在 `.tools/gcu-pf-production-deployment-20261210/before-pointers/`。App 基准读取和当前输入核验通过；两个候选普通权限 Verify 均通过两轮。新生产历史函数和底层文件 CLI 均 exit 0、`allowed=true/reasons=[]`。

## 候选固定范围

两档都使用 Monster 单场景，一次预热与一次完整尝试，BEGIN 后 5 秒或总计 20 秒先到时停止；起始温度上限 80°C，持续温度停止线 90°C，瞬时停止线 95°C，恢复目标 PL1 为 80 W。档案为游戏模式/Profile-1，对应 profileIndex 0；官方窗口关闭。包中的 `formalEligible` 为 false。官方服务可能自行保存整档与日志。

如之后另行许可现场运行，沿用[原配对范围及验收条件](gcu-monster-60-75-matched-fan-scope-2026-12-07.md)：由用户在前台普通 PowerShell 启动 60 W 一次；只有运行、清理、80 W 恢复、诊断、温度和历史条件全部通过后，才考虑 75 W 一次。两档前分别空闲至少 10 分钟；第二档冷却从第一档完整恢复及包装退出后计时。配对验收要求两档首条有效 DTS 均不高于 70°C，且相差不超过 3°C；这是验收条件，不是新加的程序自动门控。失败或取消即结束该组，不补跑。

当前不授权这两个新编号的现场运行或 UAC。未来启动必须再明确确认候选编号、现场条件、最多两次 UAC及官方服务自身 C 盘整档/日志副作用。用户前台启动可以避免助手隔离桌面导致 UAC 不可见；助手不会从隔离桌面自动提权。新的 pf 历史规则只处理指定启动前失败证据，不证明当前硬件状态或恢复成功。

若未来另行许可，普通用户前台命令如下；本轮未运行：

60 W：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' -PackageId '1009b751-4e6f-4483-b08e-45dfd5518b09' -ExpectedSha256 '6D5FB3BA0BD166AA521C48EE9BDC32A3512A9ECC7C14F2C1E7C318AE558E0BD9' -Gaming60
```

75 W：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' -PackageId 'db7f654a-9016-40ca-9390-73fd29c69e1b' -ExpectedSha256 '0C706D6AB1299FC630943AA0C9068D0D367DA291997B5EE2957C99A8F3B912DB'
```

取消文件仅能在对应包装已启动后按程序说明创建；等待完整清理和恢复退出，不以 Kill、Ctrl+C 或关窗口替代收尾。包摘要和当前状态应在现场前再次普通权限 Verify。

新版从 `.build/lpf` 部署到 `.build/pf`；旧生产构建保留于 `.build/pf-before-pf-audit-20261210/`。本轮 103 个精确 C# 结果按固定 SHA256 核对，九套 PowerShell 测试 90/90 通过并绑定新版 CPU DLL。构建、历史、指针、包比较、Verify 与保护记录见 `.tools/gcu-pf-production-deployment-20261210/result-report.md`。
