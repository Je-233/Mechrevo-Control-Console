# CPU 温控等待分析

[分析入口](analyze.py)从本地测量记录重算温控间隔。`--run` 选择一轮记录，`--events` 可补充同次采集已导出的调度事件，`--archive` 读取旧归档。`--save` 将新报告写入 `outputs/cpu-wait/`，不会覆盖同名文件。

程序只读已有记录，不解析原始系统跟踪文件，也不会启动跟踪。没有完整的切出、就绪和切入事件时，线程排队耗时保持未知。

在仓库根目录用 Python 3.13 运行测试。需要本地原件的用例在缺少数据时跳过。

```powershell
python -I -B -S -W error -X utf8 .\.tools\cpu-wait-analysis\test_analyze.py
```
