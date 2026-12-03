# 处理器温度与计数器

[主机检查](HostEligibility.cs)判断目标处理器是否适用。[温度读取](DtsReader.cs)记录数字温度传感器的读数、状态和调用起止时间。[能力检查](CpuCapabilityProbe.cs)用于核对处理器集合和周期计数器。

硬件读取依赖目标机单独安装的 PawnIO 驱动。[配套库与模块](deps/README.md)只提供读取接口。设备不适用或样本不可用时，不能拿旧温度补齐本次保护判断。

[测试说明](tests/README.md) · [上级目录](../README.md)
