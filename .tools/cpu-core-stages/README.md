# CPU 逐核心三阶段模拟

用同一份合成工作量比较 80 W 基线、60 W 或 75 W 目标档、恢复后的 80 W。全部命令只处理模拟数据。按[开发指南](../../docs/development.md)构建一次后，在仓库根目录执行。

```powershell
$project = '.\.tools\cpu-core-stages\CpuCoreStages.csproj'
dotnet run --project $project -c Release --no-build -- --simulate-calibration-flow 60 target-cancelled
dotnet run --project $project -c Release --no-build -- --simulate-evidence 75 | dotnet run --project $project -c Release --no-build -- --replay-simulation 75
```

| 命令 | 结果 |
| --- | --- |
| `--self-test` | 执行九组离线自测，含校准计算、连续温控、控制顺序和条件恢复。 |
| `--simulate` | 保留旧的 60 W 比较结果格式 `cpu-core-stages-result-v1`，供原调用方读取。 |
| `--simulate-evidence [60或75]` | 输出一份格式 2 的模拟存档，省略档位时默认 60。只写标准输出，保存时请用新文件名。 |
| `--simulate-calibration [60或75]` | 用固定合成输入演示 12,000 单位试跑、候选数计算及三阶段重复性判断，省略档位时默认 60。它不执行哈希工作、读取传感器或操作控制器。 |
| `--simulate-calibration-flow 60或75 场景名` | 两个参数必填。输出该档位单个场景的校准、控制、切档错误和温控停止记录。只用内置样例，见下表。 |
| `--replay-simulation 60或75` | 从标准输入读入格式 2 存档，对照指定档位的固定模拟计划重算结果。 |

退出码 0 表示命令处理成功。回放时，只有 `flow.status=completed` 且 `comparison` 非空才有完整对照。有效的中断记录也能读回，查## 如何读结果

`flow.status` 记录完成或中断，`flow.restore` 记录恢复请求和读回，`flow.recovery` 给出恢复结论。`originalConfirmed` 只表示模拟中观察到原值。`safetyStop` 记录温控停止，`transitionError` 记录切档期间的错误。工作线程尚未退出或清理未确认时不会发出恢复请求。

[校准计算](WorkloadCalibration.cs)以 12,000 单位用时 3 秒为例，按 4 秒估算得到 16,000 单位，再向下取为 12 的倍数 15,996，每线程 1,333。每阶段重复三次，耗时极差不能超过中位数的 10%。只有校准成功才会给出 `calibration.acceptedUnits`。

[三阶段存档](PhaseEvidenceProtocol.cs)使用格式 2。校准报告的独立读回仍在开发。实际工作量、连续温控和硬件恢复需要另行实测。
