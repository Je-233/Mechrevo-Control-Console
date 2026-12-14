# 官方控制台状态读取

[预检](Preflight.ReadOnly.ps1)核对读取条件，[状态读取](ReadOnlyState.ps1)和[消息解析](MqttStatus.ps1)处理控制台报告的模式、配置和参数。[偏移检查](OffsetProbe.ps1)用于核对偏移字段。服务报告的值可能来自缓存，无法单独证明硬件已经应用设置。

[本地脚本初始化](../../docs/development.md#可选的控制脚本)只生成入口。真实读取依赖目标机上的官方服务，读取记录保留在本机。
