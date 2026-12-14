# 源码导航

[项目首页](../README.md) · [构建与验证](development.md) · [测量方法](measurement.md) · [开发进展](history/README.md)

| 目录 | 主要内容 |
| --- | --- |
| [桌面应用](../src/PerformanceTuner.App/) | WinUI 3 主窗口、模式卡片、曲线、测量入口和结果展示。 |
| [测算核心](../src/PerformanceTuner.Core/) | 扫描计划、计分、推荐筛选、记录保存和恢复核验。 |
| [Windows 控制宿主](../src/PerformanceTuner.CpuControl.Windows/) | 后台进程、固定输入包、阶段切换与恢复复核。 |
| [采集与诊断工具](../.tools/README.md) | CPU 与 GPU 采集源码、Blender 配套文件、离线分析和测试。 |
| [回归测试](../tests/PerformanceTuner.Core.Tests/) | 模拟设备、文件读写及阶段流程验证。部分用例依赖本地测量资料。 |
| [界面预览](previews/README.md) | 性能页示意图和对应的窗口布局源码。 |

项目的部分 C# 源码位于 `.tools/`，桌面应用和测试项目直接引用这些文件。请保留目录结构。
