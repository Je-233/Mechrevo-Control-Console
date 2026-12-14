# CPU 温控等待离线分析

[analyze.py](analyze.py) 从已完成收尾的 60 W 运行记录中找出最长或首次超限的温控间隔。若有同一次采集的调度事件，还能分开计算线程阻塞和就绪后等待处理器的时间。程序只读取工程内的文件，不启动跟踪、测量、服务或设备，也不解析原始 ETL。

## 两次 60 W 记录的调度对照

[compare_scheduling.py](compare_scheduling.py) 固定读取 12 月 11 日的首次测量和 12 月 12 日的独立诊断。它复用 `analyze.py` 核对两次清单，并按[本次诊断索引](../wd/49ec55b3bc6d442688620058e508f0a2/acceptance/artifact-index.json)读取六个已导出的调度窗口。需要本机原件。在工程根目录执行以下命令可运行六项离线测试和复算。后者默认只显示结果，可追加 `--save 新名称` 将报告另存到 `outputs/cpu-wait/`。

```powershell
& .\.tools\b52\5.2\python\bin\python.exe -I -B -S -W error -X utf8 .\.tools\cpu-wait-analysis\test_compare_scheduling.py
& .\.tools\b52\5.2\python\bin\python.exe -I -B -S -W error -X utf8 .\.tools\cpu-wait-analysis\compare_scheduling.py
```

[本地对照报告](../../outputs/cpu-wait/scheduling-20261212.json)中的 `cadence` 描述能解释每套请求的节拍起点范围。`fixedResidualOnly` 单独替换每条已完成等待的请求长度，保留其余耗时，不能预测真实效果。`diagnosticWindows` 保留长等待及同一渲染进程、相同切换优先级的邻近对照，排队时间已计入等待。`excludedSamples` 列出无法按单次切出和切入配对的样本。首次故障的排队时间和成绩影响都未知。详见[方案比较](../../docs/superpowers/specs/2026-12-12-cpu-scheduling-options.md)。

## 在工程根目录运行

使用工程内的 Windows Python 3.13 和标准库。下面两条分析命令只把 JSON 打到终端。

```powershell
$python = '.\.tools\b52\5.2\python\bin\python.exe'
$analyzer = '.\.tools\cpu-wait-analysis\analyze.py'
& $python -I -B -S -X utf8 $analyzer --run bc690edf-4474-4db5-85ff-44c21b54a2ec
& $python -I -B -S -X utf8 $analyzer --archive
```

需要保存时，在命令末尾加 `--save 名称`，例如 `--save review-01`。名称限英文字母、数字、短横线和下划线，避开 Windows 保留名。程序在 `outputs/cpu-wait/` 新建 `review-01.json`，文件已存在时拒绝覆盖。报告保留在本地，Git 忽略该目录。

## 从哪里读取

- `--run` 接收完整游戏 60 W 包的运行编号。程序从 `.tools/gcu-pl1-control/results/<编号去掉短横线>/completion.json` 追溯工作进程结果、请求、包、采集清单和各套场景日志。`inputs` 列出实际读取的文件及 SHA-256。它不能代替原件验收或恢复核验。
- `--archive` 从[旧工程归档](../../Archive/README.md)读取 11 月 29 日两次办公模式的清单和已导出的事件，逐个核对 `inventory.ndjson` 中的文件大小和摘要。两个结果按普通优先级、提高一级优先级的顺序列在 `windows` 中。程序不解压到磁盘，也不执行归档脚本。
- `--events 目录` 仅配合 `--run` 使用。先查看不带该参数的结果，从 `target` 取得温控进程、线程、检查序号和起止刻度。只接受这个窗口的同轮定向导出。空载探针和其他轮次的数据不能补齐本轮缺失的事件。

事件目录沿用[诊断设计](../../docs/superpowers/specs/2026-12-12-gcu-cpu-wait-diagnostic-design.md)中的旧导出格式。每个角色 `system`、`clr`、`merged` 各有一份事件文件、导出摘要及覆盖统计。

```text
export-selection.json
output/session-clocks.stdout.txt
analysis/etl-inputs.json
analysis/export-<角色>/events.ndjson
analysis/export-<角色>/summary.json
analysis/coverage-<角色>/summary.json
```

新窗口的 `export-selection.json` 还需包含与 `--run` 结果一致的 `CaptureId` 和 `ManifestSha256`。`RunId`、`WprInstance`、进程和线程编号、请求时长、各时间边界及频率需与对应记录吻合。系统和运行时会话名分别为 `WPR_initiated_<实例名>_WPR System Collector`、`WPR_initiated_<实例名>_Codex Wait CLR`。每个输入文件最多 32 MiB，每份事件文件最多 25,000 行，首行为跟踪头。可在 `controls/1/` 和 `controls/2/` 按 `controls` 数组的顺序分别提供同结构的对照窗口。

## 怎样读报告

每套独立计算。`gapMs` 从上次温度读取开始算到本次判定，严格大于 100 毫秒才算超限。`target` 优先取首个超限，否则取最长的完整间隔，前后各扩 250 毫秒并裁到同套。未完成的末条记录保留在 `incompleteTail`。没有完整间隔时 `target` 为空。`controls` 最多列出此前两套同场景同阶段的等待，找不到唯一对照时对应项为空。

`waitMs` 是应用等待调用的总耗时，包含线程就绪后尚未取得处理器的时间。`scheduling.readyToRunMs` 只统计各次就绪到切入的时间之和，不能再加到 `waitMs` 上。各段使用同一高精度计数器的整数刻度相减后换算。

| `scheduling.status` | 结果含义 |
| --- | --- |
| `matched` | 同一 .NET 实例的等待起止和内核切出、就绪、切入顺序相符。每轮分别列在 `segments` 中。 |
| `kernel_only` | 仅观测到内核调度链，无法确认对应哪一次 .NET 等待。 |
| `insufficient` | 事件缺失、重复或顺序矛盾，排队耗时保留 `null`。 |
| `no_events` | 没有提供该窗口的事件，排队耗时未知。 |

线程生命周期只核对记录中的时间范围。只有匹配事件才能计算排队时间，单凭场景时间重叠不能判断延迟原因。输入身份、摘要、时钟、覆盖统计或原始与合并事件不一致时，程序报错退出。

## 本次离线核对

| 本地报告 | 等待耗时 | 就绪后等处理器 |
| --- | ---: | ---: |
| [60 W 第三套第 1,033 次](../../outputs/cpu-wait/field-60w-20261212.json) | 120.4858 ms | 未知 |
| [旧办公窗口一](../../outputs/cpu-wait/archive-20261212.json) | 107.9656 ms | 59.3297 ms |
| 旧办公窗口二 | 86.8047 ms | 36.0694 ms |

60 W 的 7,074 个完整间隔只有一个超限。旧窗口仅用于验证算法。运行 [test_analyze.py](test_analyze.py) 可核对边界、记录矛盾、旧数据回放和输出保护。测试在工具目录下临时创建模拟文件，缺少本地原件时会跳过相关用例。

```powershell
& $python -I -B -S -W error -X utf8 .\.tools\cpu-wait-analysis\test_analyze.py
```
