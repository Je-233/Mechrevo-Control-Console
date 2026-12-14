# 性能测量工程

桌面应用、命令行工具和测试共享这里的 C# 源码。目录中的日期用于保留原有引用路径。

| 目录 | 主要职责 |
| --- | --- |
| [处理器测量](cpu-calibration/README.md) | 组织 Blender 预热和计分，检查输入、温度、时间和结果完整性。 |
| [处理器测温](cpu-temperature/README.md) | 检查处理器支持情况，读取温度，记录每次调用的时间范围。 |
| [显卡测量](gpu-calibration/README.md) | 运行 Direct3D 计算任务，记录成绩和传感器读数。 |

各工程含真实负载或硬件入口。查看流程可以从[开发指南的离线模拟](../../docs/development.md)开始。
