# Blender 内部 CPU 阶段逐场景计分验收

Dev 面板的“游戏档 75 W CPU 阶段”固定使用带计分标记的 Blender 5.2.0。通用 `--capture-blender-cpu-stage` 可在末尾加 `--score-clock` 选择同一负载版本。已有 `--read-blender-cpu-stage --manifest <绝对路径> --output <新的 Markdown 文件绝对路径>` 命令可以从保存的清单生成逐场景报告。

| 验收项 | 如何核对 |
| --- | --- |
| 成绩属于哪次调用 | 从已校验的官方资源清单取得场景名和文件校验值，再核对启动器记录的场景路径、每轮唯一的管道、管道客户端的进程号及其所在的 Windows 作业。管道名含运行编号、采集编号和轮次。官方样本数和计分秒数须与 Cycles 最终汇总一致。诊断构建的两次原生 QPC 夹读和渲染调用两端共同界定可接受的起止刻度。 |
| 哪条证据缺失或错配 | 启动器每次的单样本短预热单独处理。重复完整调用、缺标记、相邻轮次的日志、其他进程或其他采集的逐核读数都能定位到相应场景。运行清单保留原始 stdout、stderr 的路径与校验值。 |
| 逐核计数覆盖哪段时间 | 按采集器列出的逻辑处理器分别检查 APERF、MPERF 两次读取和各自的调用前后时间戳。所有起始读数都在计分开始前返回、所有结束读数都在计分结束后发起时，报告显示“采样覆盖了计分段”。若所有调用的前后戳恰好等于两个端点，报告单独记录 QPC 上的重合。正式平均频率另需负载声明参与处理器集合、硬件共同端点和可信参考频率。 |

## 已保存的两次测量

- 12 月 1 日七轮共 21 个完整场景。原始日志在 9 个计分场景均记录了官方成绩和 12 个逻辑处理器的采样。每个场景缺少真实计分起止。见[原始窗口审计](../../../.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/result-report.md)。
- 12 月 2 日的单帧日志能还原计分区间的起点 939482813441 和终点 939482869206，使用 10 MHz 时钟，用时 5.5765 毫秒。该帧缺逐核计数。见[同帧复核](../../../.tools/blender/cpu-score-boundary-20261202/clock-run-ri1an1a0/clock-replay.json)。

新版只读入口已生成[12 月 1 日的逐场景报告](../../../outputs/2026-12-02-blender-scoring-history.md)。12 个预热场景和 9 个计分场景逐项标明缺少计分起止。另在这 9 个计分场景的内存副本中加入模拟端点，并保留各自实测的逐核读数，全部得到“仅覆盖计分段”。历史清单与 14 份现场标准输出、错误输出，以及单帧的 3 份原件，SHA-256 均与既有记录一致。

如遇温控停止，清单可保留已连接场景的名称和外围测量。启动器在三场景全部成功后才输出整套的官方成绩。目前温控循环按既有的进程完成信号结束，这个信号包含读取日志的时间，因此负载退出后的最后一次检查仍可能把该套记录为未完成。

## 通用内部阶段的离线验收结果

- Release 测试工程和主程序均为 0 警告、0 错误。[测试工程构建记录](../../../.build/id/Build-20261202-074607513/result.json) · [主程序构建记录](../../../.build/id/Build-20261202-074631006/result.json)
- C# 指定离线用例 **732/732** 通过，含此前 689 项及本轮 43 项。用例覆盖场景名称互换、跨采集或进程错配、预热及重复标记、外层日志干扰、保存的 QPC 偏移一个刻度、部分结果保留和逐核采样覆盖判定。[逐项结果](../../../.build/id/Test-20261202-074631119/result.json)
- 场景脚本的 6 项 Python 用例、既有单帧验收器的 8 项 Python 用例和 7 种 PowerShell 收集器情形均通过。最终构建的只读入口重新生成了历史报告，两次输出的文件摘要一致。

## 固定 75 W 入口的离线验收结果

- 用同一次模拟采集落盘的清单生成报告，3 轮 × 3 场景的成绩、进程号、起止刻度和逐核覆盖结论全部读回。另一个用例记录“未覆盖完整计分段”。把第二轮的 classroom 记录放到第三轮、去掉计分标记或缺少一侧逐核读数时，收尾检查保留各场景成绩并撤下整次成功汇总。[模拟清单生成的九行报告](../../../.build/id/Test-20261202-095327513/offline-gaming-score-report.md)
- 模拟 95°C 即停、90°C 连续 10 秒停止和中途取消，均保留已完成的轮次，模拟页面和固件读回 80/80/165 W。计分已经完整、用户在收尾时点停止的用例验证了界面会显示收到停止请求、已保留成绩和实际恢复结果。[13 项定向结果](../../../.build/id/Test-20261202-095327513/result.json)
- 742 项指定 C# 离线用例通过（此前 732 项与新增 10 项），场景脚本 6 项 Python 用例通过。测试工程与主程序 Release 构建均为零警告、零错误。正式平均频率仍需取得所有参与逻辑处理器在同一对计分端点的计数。下一次实机采集单独记录。[完整回归](../../../.build/id/Test-20261202-095427341/result.json) · [脚本用例](../../../.build/id/PyScore-20261202-092904824/result.log) · [测试构建](../../../.build/id/Build-20261202-095426114/result.json) · [主程序构建](../../../.build/id/Build-20261202-093455986/result.json)

## 游戏档 75 W 单次实机验收范围

从指定 D 盘工程根目录的普通权限 PowerShell 7 启动本轮 Release 主程序。下面的命令打开 Dev 界面。接上交流电，在官方控制台打开“游戏模式 → Profile-1 → SPC”，确认长时、短时和 PL4 为 **80/80/165 W**。在测算程序选择游戏模式，点击一次“游戏档 75 W CPU 阶段”。Windows 会为 `PerformanceTuner.CpuControl.Windows.exe` 请求一次管理员权限，由用户确认。

```powershell
$root = (Get-Location).ProviderPath
$app = Get-Item -LiteralPath '.build/id/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.App.exe'
$runDir = Join-Path $root ('.tools/blender/results/dev-' + [guid]::NewGuid().ToString('N'))
$start = [Diagnostics.ProcessStartInfo]::new($app.FullName)
$start.UseShellExecute = $false
$start.WorkingDirectory = $app.DirectoryName
$start.Environment['PERFORMANCE_TUNER_DEV_LOG_DIRECTORY'] = Join-Path $runDir 'logs'
$start.Environment['DOTNET_ROOT'] = Join-Path $root '.tools/dotnet'
$start.Environment['DOTNET_CLI_TELEMETRY_OPTOUT'] = '1'
foreach ($key in 'TEMP','TMP','LOCALAPPDATA','APPDATA','USERPROFILE','DOTNET_CLI_HOME') {
    $start.Environment[$key] = [IO.Directory]::CreateDirectory((Join-Path $runDir $key)).FullName
}
foreach ($key in 'PERFORMANCE_TUNER_GCU_POWERSHELL','PERFORMANCE_TUNER_GCU_HELPER') { [void]$start.Environment.Remove($key) }
[void][Diagnostics.Process]::Start($start)
```

1. **计分。** 权限助手通过官方 SPC 将长时上限临时设为 75 W，确认页面和固件均为 75/80/165 W 后，调用本地启动器、诊断版 Blender 和 `score-stage-v1/main.py`。4 轮预热、3 轮计分，每轮跑 monster、junkshop、classroom。验收时从本次清单读回 9 行，每行列出官方成绩、所属调用、起止 QPC 和明确的逐核覆盖结论。“未覆盖”按实际结果保留。缺记录或错配时，清单指出轮次与场景并保留已有成绩。
2. **温控。** 首轮起温须 ≤80°C。每轮内读到 ≥95°C 立即停止，连续观测到 ≥90°C 满 10 秒也停止。正常运行记录最高温度和有无触发。中途可点“停止 CPU 诊断并等待恢复”。
3. **恢复。** 结束或停测时核对原设置。程序确认官方页面和固件都回到 80/80/165 W 才记作恢复成功。设置已被改动或读回失败时，按实际结果记录。一次授权对应一次运行。

项目原件在 `.tools/blender/results/`。`game-pl1-<RunId>.json` 和同名 `.jsonl` 保存控制与恢复记录。`blender-cpu-stage-<CaptureId>/blender-open-data-manifest.json` 及同目录的日志保存各轮采集。Dev 界面日志在命令生成的 `dev-<唯一编号>/logs/`。Windows 也可能记录 UAC 和驱动系统事件。12 月 1 日上一次完整七轮的采集时间约为 **17 分 40 秒**，建议预留 **20–25 分钟**。达到保护条件会提前结束。[上一次采集原件](../../../.tools/blender/pl1-confirmation-run-20261201/README.md)

采集结束后，把 `$manifest` 设为本次清单的绝对路径，将 `$report` 设为同一采集目录下一个新的 Markdown 文件绝对路径，执行已离线验证的读报告命令。

```powershell
& '.tools/dotnet/dotnet.exe' '.build/id/bin/CpuCalibration/Release/net10.0/CpuCalibration.dll' --read-blender-cpu-stage --manifest $manifest --output $report
```

## 2026-12-03 新版完整单次验收结果

游戏 Profile-1 固定 75 W 的本次内部入口验收通过：4 预热 + 3 计分、21 场景完整；9 项计分边界与调用身份一致，逐核原始计数均覆盖计分区间。三轮总分均值 78.036 样本/分，首套起温 71°C、最高 94°C，无温停，21,609 次已记录交流供电检查全部在线。使用 `.build/dr/` 配套 App、助手及报告入口。

页面与固件自动恢复 80/80/165 W，75/80 W 各写一次、Recovery=2；正常完全退出后相关进程为空。18 份原始日志摘要匹配；34 份旧控制记录与6个程序文件未变。未改产品、未重建、未自动重跑。正式平均频率仍缺共同硬件端点及参考频率，FormalEligible=false。

[本轮结论、授权与收尾证据](../../../.tools/blender/gaming75-acceptance-20261203/README.md) · [本轮逐场景计分报告](../../../.tools/blender/gaming75-acceptance-20261203/cpu-stage-report.md)。本次单次许可已使用，后续负载须另行确认。
