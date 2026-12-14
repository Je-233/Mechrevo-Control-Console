# CPU 性能观察

[观察器](Program.cs)记录 Windows 性能计数和处理器封装能量。[分析程序](analysis.py)把有效的相邻读数与渲染时段对齐，缺失项保留为空。系统报告的频率与限制标志不足以单独解释性能变化。

[命令入口](limit.py)默认显示帮助。`prepare` 需要本地工具链并生成一次性计划，只有 `record` 会启动采样。观察器不负责切换功耗或启动渲染。输出保存在本机的 `outputs/cpu-limit/sessions/`。

在仓库根目录用 Python 3.13 运行模拟测试，无需本机测量包。

```powershell
python -I -B -S -W error -X utf8 .\.tools\cpu-limit-diagnostic\test_limit.py
```
