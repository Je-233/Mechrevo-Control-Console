# CPU 温控等待分析

[分析入口](analyze.py)从本地测量记录重算温控间隔。`--run` 选择一轮记录，`--events` 可补充同次采集已导出的调度事件，`--archive` 读取旧归档。`--save` 将新报告写入 `outputs/cpu-wait/`，不会覆盖同名文件。
