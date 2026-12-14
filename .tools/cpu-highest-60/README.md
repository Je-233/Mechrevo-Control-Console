## 2026-12-13 独立 60 W 高优先级诊断完成七套，单次许可已使用

本轮候选 `0e843b3c` 已使用。`review/` 已完成一次定向导出，`extra/` 保存两套预热的 junkshop 对照。[本轮报告](../wd/29aa915b726c417eb73432322d86f2a8/acceptance/result-report.md)与[逐套数据](../wd/29aa915b726c417eb73432322d86f2a8/acceptance/analysis.json)确认七套均设置并恢复了线程优先级，温控间隔无超限。默认未使用检查会拒绝已运行的候选。下方启动、取消和导出说明为历史交接，请直接读取已有资料。

## 2026-12-13 独立 60 W 高优先级诊断已获单次许可，待用户前台启动

[现场范围](../../docs/gcu-cpu-highest-60-2026-12-13.md)和[授权记录](../wd/29aa915b726c417eb73432322d86f2a8/authorization.json)仅对应独立候选 `0e843b3c`。交接时尚未启动。用户从工程根目录的普通权限 PowerShell 执行一次[启动命令](../wd/29aa915b726c417eb73432322d86f2a8/handoff/start.command.txt)。如需提前结束，在另一普通权限窗口使用[正常取消命令](../wd/29aa915b726c417eb73432322d86f2a8/handoff/cancel.command.txt)，拒绝尚未处理的提权提示，等待原窗口自然返回。失败或取消后保留原件，不重复执行。下方为离线准备时点的说明。

# 独立 60 W 高优先级诊断

2026 年 12 月 13 日完成离线准备。此目录只处理新候选 `0e843b3c` 和记录计划 `29aa915b`。基准 `2ddf5bc7` 只用于核对文件。尚未授权或启动现场。完整编号、使用条件和停止规则见[本轮现场说明](../../docs/gcu-cpu-highest-60-2026-12-13.md)。

## 只读检查

在工程根目录的普通权限 PowerShell 中执行下列命令。默认动作也是 `check`。命令使用工程内的 Python 读取本轮计划、包和输入文件，不调用系统记录器或测量程序。

```powershell
& '.\.tools\b52\5.2\python\bin\python.exe' -I -B -S -W error -X utf8 '.\.tools\cpu-highest-60\highest_trace.py' check
```

未使用时预期输出 `purpose=standalone_highest_60w`、`variant=diagnostic`、`executed=false`，包含 6,532 项测量输入、252 项记录依赖和 1,500 秒的记录预算。已使用的候选会被拒绝。文件核验不代表已获得现场许可。

## 文件和入口

- [包校验脚本](PriorityPackage.ps1)固定[编号清单](../../outputs/cpu-priority/solo-20261213/ids.json)、[构建校验记录](../../outputs/cpu-priority/20261212/verification.json)及封存程序目录 `.build/pri60/pair-20261212/diagnostic/`。程序只在每套负载启动后至温控循环退出期间把温控线程从 `AboveNormal` 提到 `Highest`，退出时恢复。原 50 毫秒目标和 100 毫秒保护保持。
- [准备脚本](Prepare-Priority60.ps1)已生成本批次基准包、候选包及[独立指针](../../outputs/cpu-priority/solo-20261213/diagnostic-baseline.json)。已有文件时拒绝覆盖。[测量前台](Invoke-Priority60.ps1)默认仅验证候选。测量前台和包校验脚本都属于本批次测量输入，修改后核验将失败。
- [记录入口](highest_trace.py)使用[本次计划](../wd/29aa915b726c417eb73432322d86f2a8/plan.json)，复用[记录、取消与收尾逻辑](../cpu-wait-diagnostic/priority_trace.py)。计划单独绑定新候选和采集程序。旧组普通版失败记录保留，旧组的诊断候选不得续跑。
- 经本轮单独确认后，普通权限前台才可请求[记录器](Start-PriorityRecorder.ps1)提权。测量前台在核对记录器就绪后才进入本版测量。两路记录需要各自的时钟和完整会话名。缺少授权、留有已使用标记或记录已停止时，不应继续启动。

## 正常取消和退出后检查

仅在这轮已获授权并正在运行时，如需提前停止，请在工程根目录另开一个普通权限 PowerShell 窗口执行下列命令。拒绝尚未处理的提权提示，保持原窗口打开，等待清理和自然退出。

```powershell
& '.\.tools\b52\5.2\python\bin\python.exe' -I -B -S -X utf8 '.\.tools\cpu-highest-60\highest_trace.py' cancel
```

退出后核对同一计划目录的 `closeout.json`、`recorder.json`、前台退出和原始采集清单。资料齐全时，`review` 动作只分析已保存的跟踪并独占写入 `review/`。首个超限或最长窗口不一定覆盖上次发生排队的 `junkshop` 同阶段。无相应事件时排队时长保持未知。发生失败、拒绝、取消或未知状态时保留原件，不重试。

## 离线测试

[PowerShell 测试](Highest.Tests.ps1)使用工程 `.test-data/` 的副本和模拟回执。[Python 测试](test_highest_trace.py)用模拟进程检查计划回读、旧授权拒绝、正常取消和迟到的启动记录。两者均无需真实测量。结果见[验收报告](../../outputs/cpu-priority/solo-20261213/result-report.md)。
