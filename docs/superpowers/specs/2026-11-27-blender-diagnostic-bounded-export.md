# Blender 调度诊断的有界 ETL 导出与隔离 PATH 修正

## 目的

下一次获批的 Blender + WPR 温控诊断应能启动官方脚本需要的 Windows PowerShell，同时在事后只导出与测温线程及选定延迟时间窗有关的 ETL 事件，避免再次产生数百 MB 的全量 NDJSON。此改动只准备诊断工具和一个未授权运行包；不启动真实采集。

## 范围与约束

- 旧的六参数 ETL 命令保持全量导出，输出行为不变。
- 新的 `--scheduler-window <pid> <tid> <from-qpc> <to-qpc>` 模式采用闭区间时间窗。
- 定向模式保留时间窗内的目标线程 CLR WaitHandle、相关 Thread 生命周期、目标线程参与的 CSwitch、目标 PID/TID 的 ReadyThread、目标进程 CLR GC 阶段、所有 CPU 上的 DPC/ISR；ETW header 总是保留，以保留时钟证据。其它事件按筛选丢弃。
- 定向模式的 `events.ndjson` 硬上限为 25,000 行和 32 MiB；达到任一上限后停止写行但继续读完整 ETL、统计剩余匹配数并核验输入摘要。摘要必须明确报告筛选数、因上限省略数、实际字节数及是否截断；截断不能伪装成完整的定向数据。
- PID/TID 必须为正整数，QPC 起止必须为非负 Int64 且起点不大于终点。匹配 CSwitch 时要用线程号及相应库解释的进程号关联；不把库字段说成原始 ETW 字节。
- 不改旧运行目录、原始 ETL、旧全量导出文件或温控阈值。Windows PowerShell 目录只追加到下一运行包的子进程 PATH；不改机器 PATH。
- 新运行包 `authorization.json` 保持 `PermissionGranted=false`，未获新的明确许可前不得运行任何脚本、WPR、Blender 或 ETL 回放。

## 方案

- 保留旧默认并新增定向模式：最兼容，能在不生成全量文件的情况下覆盖下一次分析，选用此方案。
- 把默认导出改成定向模式：会改变现有命令并可能漏掉后续需要的事件，不采用。
- 先完整导出，再用脚本裁剪：仍先制造 764 MB 级文件，不能解决容量问题，不采用。

## 验收

离线测试覆盖旧模式仍全量、窗口边界、目标 PID/TID 事件归属、目标 CSwitch/Ready、必要的 DPC/ISR 与 GC、非法参数拒绝、事件数/字节上限及截断摘要。工程内 Release 构建与导出器完整离线套件通过。新运行包列明系统 Windows PowerShell 的完整路径与只读 CIM 查询、WPR/Blender/校准器、输入输出、预期时间和工程外系统记录可能性；所有准备输入摘要匹配且授权为 false。不得将离线通过描述为新一轮实机完成或 122 ms 根因已定位。