# 处理器测量

[采集流程](BlenderOpenDataCapture.cs)负责场景顺序、温度保护、取消和资源清理。[场景计时](BlenderSceneTiming.cs)将每次调用与计分标记配对。[运行环境](BlenderOpenDataRuntime.cs)校验所用程序与资源。

完整游戏模式先预热四套，再计分三套。只有计分场景的时间、成绩和来源均可核对，才能用于后续分析。保留失败和取消时已经生成的记录。

[Blender 配套文件](../../blender/README.md) · [测量与温控规则](../../../docs/measurement.md)
