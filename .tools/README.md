# 采集与诊断工具

[项目首页](../README.md) · [开发指南](../docs/development.md) · [测量方法](../docs/measurement.md)

想看一次完整的停止与恢复过程，可先运行[逐核心三阶段模拟](cpu-core-stages/README.md)。它使用合成数据，能演示成功、过热、取消和无法确认恢复等情况。

| 工具 | 负责什么 |
| --- | --- |
| [主测量工程](main-measurement-2026-11-20/README.md) | 处理器渲染、温度保护和显卡计算负载。部分源码直接参与桌面应用和测试的编译。 |
| [Blender 配套文件](blender/README.md) | 离线启动器源码、场景计时、资源清单和上游许可。 |
| [逐核心诊断](cpu-core-diagnostic/README.md) | 核对逻辑处理器与物理核心的对应关系，比较忙碌时间与周期计数。 |
| [CPU 性能观察](cpu-limit-diagnostic/README.md) | 将 Windows 性能读数、能量变化和渲染时段对齐。 |
| [温控等待分析](cpu-wait-analysis/README.md) | 从已有记录计算检查间隔和线程排队时间。 |
| [结束记录复核](cpu-wait-diagnostic/README.md) | 检查同一次测量的结果、清理与配置恢复记录。 |
| [控制台状态读取](gcu-readonly-state/README.md) | 核对官方控制台报告的运行模式和参数。 |
| [处理器功耗控制](gcu-pl1-control/README.md) | 校验测量包，管理设置、取消、清理与恢复。 |

目前的硬件适配以[项目首页列出的机型](../README.md#适配范围)为准。控制入口使用本机生成的脚本和单独核验的输入。仓库只包含模板、源码和可公开的测试材料。
