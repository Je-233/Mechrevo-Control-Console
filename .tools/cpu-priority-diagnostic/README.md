## 2026-12-13 完整游戏 60 W 和 75 W 已接入温控线程提级，两档待现场验证

生产代码现位于 [BlenderSafetyPriority.cs](../main-measurement-2026-11-20/cpu-calibration/BlenderSafetyPriority.cs)。默认构建在完整游戏 60 W 与 75 W 启用提级。本目录的 `Build.props` 只用于复核旧对照方式。普通对照版使用 `GCU_PRIORITY_CONTROL`，两档都不提级。独立诊断版使用 `GCU_PRIORITY_60`，仅 60 W 提级。两种旧构建在独立目录合计通过 29 项模拟用例。原封存程序、原候选及现场记录保留。[新版双档验收](../../outputs/cpu-priority/full-20261213/result-report.md)另列。下文为此前进展和本目录专用构建说明。

## 2026-12-13 独立 60 W 高优先级诊断完成七套，单次许可已使用

[独立现场验收](../wd/29aa915b726c417eb73432322d86f2a8/acceptance/result-report.md)确认本构建在七套中均成功提高并恢复温控线程优先级，最长保护间隔 65.6348 毫秒。使用的是独立候选 0e843b3c，原组诊断候选 a4979697 未使用。普通版未完成计分，尚无两版完整成绩对照。下文为此前记录。

## 2026-12-13 独立 60 W 高优先级诊断已通过离线验收，现场未启动

[独立诊断入口](../cpu-highest-60/README.md)复用这里已验证的高优先级构建，使用新基准和候选 0e843b3c。旧组的候选、基准和执行限制保留。新计划尚未获现场许可。[本次文件验收](../../outputs/cpu-priority/solo-20261213/result-report.md)列出了与旧诊断包的输入差异。下方为旧对照组记录。

## 2026-12-13 普通版 60 W 已在第二套预热超限停止，本组结束

[普通版现场验收](../wd/36450f122ce7576694a1ab6a3c72f4f6/acceptance/result-report.md)确认 `control` 候选 `ae3ddc7f` 已使用。第二套预热时温控线程就绪后排队 81.0058 毫秒，检查间隔超过 100 毫秒。没有正式成绩。`diagnostic` 候选 `a4979697` 未启动，不能在本组继续执行。下文是本组准备时点的说明，普通版未使用检查不再适用。

## 2026-12-12 两组独立基准和候选已准备

[对照方案](../../docs/gcu-cpu-priority-pair-2026-12-12.md)提供完整包编号及摘要。[本地验收](../../outputs/cpu-priority/pair-20261212/result-report.md)覆盖普通版 `control` 和诊断版 `diagnostic`。两版均为完整游戏 60 W，尚未启动。下方构建说明描述此前的独立编译过程。重新编译目录不会自动替换封存文件。

- [准备入口](Prepare-Priority60.ps1)按指定版本写入独立基准、候选和指针。本批次已经生成，已有编号或回执会拒绝再次准备。[版本绑定](PriorityPackage.ps1)读取 `outputs/cpu-priority/pair-20261212/ids.json` 和上次构建记录。两版的运行目录分别位于 `.build/pri60/pair-20261212/control/` 和 `.build/pri60/pair-20261212/diagnostic/`。两份专用运行脚本也属于包输入，修改后会失配。
- [核验入口](Invoke-Priority60.ps1)默认只读文件。可从工程根目录用下面的命令复核一个未使用候选。切换版本只需把 `$variant` 改为 `diagnostic`。现场流程另行确认，旧跟踪入口和旧许可均不能复用。

```powershell
$variant = 'control'
$record = Get-Content -LiteralPath "outputs/cpu-priority/pair-20261212/$variant-prepared.json" -Raw | ConvertFrom-Json
& '.\.tools\cpu-priority-diagnostic\Invoke-Priority60.ps1' -Variant $variant -PackageId $record.candidate.packageId -ExpectedSha256 $record.candidate.sha256
```

预期 `status=verified`、`executed=false`、`applyPl1=60`，并核对版本、程序路径、摘要和基准编号。候选文件验证与全局历史检查是两步。模拟测试可在独立 PowerShell 7.5 以上进程运行 `pwsh -NoProfile -NonInteractive -File .\.tools\cpu-priority-diagnostic\PriorityPackage.Tests.ps1`，使用 `.test-data/priority-<随机编号>/` 下的副本。测试不会启动实际测量。第 4 版完整包如出现启动标记但没有有效运行目录，应停止并保留原件。旧短测回执不能用于这种情况。

# 完整游戏 60 W 温控线程优先级诊断

本目录用于离线生成两份 CPU 采集程序，验证[调度方案](../../docs/superpowers/specs/2026-12-12-cpu-scheduling-options.md)中的优先级选项。普通构建保持原优先级。诊断构建只对游戏模式、完整 60 W 身份且有诊断来源的测量启用新逻辑。现有生产入口仍使用 `.build/pf/bin/`。

## 离线构建和测试

在工程根目录用 PowerShell 7 的独立进程运行。脚本使用工程内的 `.tools/dotnet/dotnet.exe`、`.packages/` 和清空远程源的配置。命令只编译和运行指定的模拟测试。

```powershell
pwsh -NoProfile -NonInteractive -File .\.tools\cpu-priority-diagnostic\Build-Offline.ps1
```

[构建脚本](Build-Offline.ps1)用[项目配置](Build.props)将编译中间文件、依赖和缓存放在 `.build/pri60/`。核心库从 `shared/` 编译。两个专用版本和默认构建共用[温控优先级实现](../main-measurement-2026-11-20/cpu-calibration/BlenderSafetyPriority.cs)。只有独立诊断版使用 `Gaming60-Highest-v1` 标识。

| 产物 | 相对工程根目录的位置 |
| --- | --- |
| 普通对照版 | `.build/pri60/control/bin/CpuCalibration/Release/net10.0/` |
| 优先级诊断版 | `.build/pri60/diagnostic/bin/CpuCalibration/Release/net10.0/` |
| 编译和测试日志 | `.build/pri60/logs/<本次编号>/`，其中 `results.json` 列出每次测试的版本、名称和退出码 |

脚本按测试名逐项执行 `--filter`。测试复用工程的假时钟、模拟进程和模拟设备，测试文件位于 `.test-data/`。测试线程实际设置并读取 .NET 的 `Thread.Priority`，未启动渲染程序或采集系统调度记录。重复构建会更新两版编译目录，每次使用新的日志目录。

## 应观察到的行为

每套的首次温度检查与负载启动保持 `AboveNormal`。负载启动后，先记录原有节拍起点，再请求 `Highest`。从启动后检查到同步等待、后续温控判定都在该优先级下执行。离开循环后，无论正常结束、取消还是出错，都会先尝试恢复原优先级，再解析成绩或清理。设置失败停止采集，恢复失败也会保留失败状态。已有取消或温控异常与恢复错误同时发生时，两者分别记录。

诊断版每套在采集清单的 `captureTrace.suites[].safetyPriority` 以及文本日志中记录原值、请求、设置后读数、恢复后读数和错误。预期记录为 `aboveNormal → highest → aboveNormal`。尚未执行的读回为空，`requested` 仅表示意图。读数反映 .NET 线程属性，无法据此还原 Windows 每次切换时的动态优先级或排队耗时。普通版、完整 75 W 和短测路径省略该字段。

[采集循环](../main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCapture.cs)保留 50 毫秒目标、原可取消等待和 100 毫秒保护。没有减少渲染线程、限制可用处理器、调整进程优先级或更改计分规则。

## 2026-12-12 验证结果

[新增测试](../../tests/PerformanceTuner.Core.Tests/BlenderPriorityTests.cs)覆盖完整身份和版本隔离、七套模拟采集、读回清单、取消退出、读温和等待异常、设置与恢复失败、热保护和间隔边界。最终诊断版 26 项、普通版 3 项通过，包含两版共同执行的用例。模拟取消日志中的 `OperationCanceledException` 对应预期的取消分支。测试末行与退出码共同决定结果。

[本轮报告](../../outputs/cpu-priority/20261212/result-report.md)和[校验记录](../../outputs/cpu-priority/20261212/verification.json)保留在本地。真实负载下的排队改善和成绩影响仍待验证。后续若准备现场对照，需要让基准核验和实际执行指向同一份具名构建，参见[现有路径选择](../gcu-pl1-control/MeasurementHistory.ps1)。旧包和旧许可均不可用于新构建。
