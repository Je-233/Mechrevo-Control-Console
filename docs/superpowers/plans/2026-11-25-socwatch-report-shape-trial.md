# SoC Watch 报告字段试采计划

日期：2026-11-25

状态：离线准备；未查找或启动本机 SoC Watch，未加载驱动，未运行采样或 CPU 负载。实际执行尚未获准。

## 目的

只确认目标 Windows 版本的 SoC Watch 能否生成 `hw-cpu-pstate` 报告、报告是否按逻辑处理器列出 `Actual Avg`，以及本次导出的文件是否包含每处理器 APERF/MPERF 端点或其他可用时间边界。

这次试采若获准，将是一次约 10 秒的报告结构核对，不启动 CPU 测试负载。因为本次没有计分窗口，即使报告给出每个处理器的频率和读数时间，也不填入正式成绩的 `ActualAverageClockMHz`。

## 执行前条件

1. 先以只读方式确认 SoC Watch 是否已安装、`socwatch.exe` 的完整路径和文件版本；不运行它来查询帮助，不下载或安装软件。
2. 对照该版本的 Intel 文档核实 `hw-cpu-pstate` 和下方参数。模板使用 `--skip-usage-collection` 跳过本次工具使用统计，不更改已保存的同意设置。如果未找到工具、版本或参数无法核实、指标不支持，或需要新装驱动，就停在这里；不自行下载、安装、更新、卸载或启动驱动服务。
3. 检查准备使用的工程输出目录尚不存在。只在本次运行得到许可后新建 `attempt-01`，将它设为工作目录，再启动采集，使控制台日志从一开始就有可写位置。若该目录已存在就停止，不覆盖或清理。
4. 启动前向用户明确说明 UAC 中显示的程序名、可执行文件完整路径、确切参数、输入、D 盘工程输出位置，以及 SoC Watch 需要管理员权限加载设备驱动的事实。获批范围只覆盖用户明确同意的这次只读采集。

## 单次范围

- 仅请求 `hw-cpu-pstate` 指标，采集时长 10 秒；不添加 `-m` 详细采样、其他指标、目标程序、CPU 负载、PL/EC 参数、档位切换或服务连接。
- 不设置或修改功耗、频率、固件或注册表；不主动安装、停止、删除或恢复驱动。若工具提示必须安装/改变驱动或需要重启，立即停止并报告，不继续。
- 工具命令必须使用预先确认的 `socwatch.exe` 完整路径，并用本次唯一输出基名。Intel 文档说明摘要默认生成 CSV，支持用 `-o` 指定输出基名、用 `-l` 指定控制台日志；同名旧结果可能被替换，因此仅在本次新建的空目录内采集。

执行命令模板（路径核实和用户许可前不得运行）：

```powershell
& '<已核实的 socwatch.exe 完整路径>' -t 10 -f hw-cpu-pstate --skip-usage-collection `
  -o 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\main-measurement-2026-11-20\socwatch-trial-2026-11-25\attempt-01\socwatch-run' `
  -l 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\main-measurement-2026-11-20\socwatch-trial-2026-11-25\attempt-01\socwatch-console.log'
```

如果该版本的参数帮助或实际返回与模板不符，不猜测替代参数；停止并重新向用户报告准确的命令及影响。命令只写明目标输出，不能据此保证驱动或 Windows 不会在其他位置写运行日志；授权时需单独披露这一点。

## 输出核对

只分析本次新建目录内的输出，不重跑采集。保存每个文件的相对路径、大小和 SHA-256，并记录工具退出状态、报告警告和报告版本信息。按处理器逐行核对：

- 是否存在逐逻辑处理器的频率行，以及处理器编号是否完整、重复或缺失。
- 是否明确出现 APERF/MPERF 推导的 `Actual Avg`，并与 P-state residency / Approximate Avg 分开。
- 是否有原始 APERF/MPERF 增量、单核样本起止时间、整体采集起止时间、时间戳来源及字段单位。
- 将每项可见数据填入[独立诊断记录格式](../specs/2026-11-25-aperf-mperf-diagnostic-record-format.md)；报告未提供的端点、计数或计分窗口一律保持 `null` / `unknown`。

报告结果只分为“报告可读性已确认”“仅有工具区间频率”“原始每处理器端点可用”或“采集失败/指标缺失”等事实状态；不设误差容忍值，不将报告数值解释为计分窗口频率。一次 10 秒采集也不证明重复性或后台负载稳定。

## 依据与边界

- Intel [SoC Watch for Windows User Guide 2020.4](https://cdrdv2-public.intel.com/671133/intel-socwatch-user-guide-external-windows.pdf)：Windows 采集需要管理员权限加载设备驱动；报告默认写 CSV，可用 `-o` 指定输出基名，可用 `-l` 指定控制台日志；同名结果可能被替换。`--skip-usage-collection` 表示本次不询问、不收集工具使用统计。
- Intel [Windows Release Notes 2.7](https://www.intel.com/content/dam/develop/external/us/en/documents/release-notes-socwatch-windows-2-7-797107.pdf)：`hw-cpu-pstate` 的 `Actual Avg` 来自 APERF/MPERF 并按活动 C0 时间计算，区别于以总采集时间为分母的采样 residency。
- Intel [Windows Release Notes v2021.3](https://www.intel.com/content/dam/develop/external/us/en/documents/release_notes_socwatch_windows_v2021.3.pdf)：从 v2020.5 起，`hw-cpu-pstate` 改为按逻辑线程报告，并修正此前部分平台的默认报告会缺少核心数据的问题；本次仍须核对实际版本和报告完整性。
- 现有字段契约和诊断数据结构分别见[平均频率字段契约](../specs/2026-11-24-actual-average-clock-contract-design.md)与[独立诊断记录格式](../specs/2026-11-25-aperf-mperf-diagnostic-record-format.md)。

本计划只定义将来的单次试采范围。它不构成管理员授权，不代表 SoC Watch 已安装，也没有运行任何本机程序或测试。
