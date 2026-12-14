# 逐核心运行状态

[核心映射](CoreTopology.cs)按系统报告的处理器组和掩码识别物理核心。[周期采样](CycleSampler.cs)比较实际周期与参考周期增量，[活动读数](ProcessorActivity.cs)记录每个逻辑处理器的忙碌时间与性能限制。忙碌时间包含其他进程，周期比不能直接换算成实际频率。

[控制台程序](Program.cs)的 `--self-test`、`--simulate`、`--simulate-check` 使用模拟输入。`check.py` 另有一次性 Windows 实机检查，需要本地计划。`history.py` 用于分析已有渲染记录，缺少同期映射时无法推断物理核心。

[三阶段模拟](../cpu-core-stages/README.md) · [工具目录](../README.md)
