# 完整渲染计时脚本

[render.py](render.py) 在完整渲染调用前后通过 [render_telemetry.py](render_telemetry.py) 与采集器通信。内部预热跳过这一步。开启记录时，每个场景通过 Windows 命名管道交换开始与结束消息，使用高精度计时器记录渲染区间。

场景路径与运行标识属于本地记录。计分时段另见[场景计分入口](../score-stage-v1/README.md)。

[上游脚本用法](USAGE.md) · [许可](LICENSE) · [资源清单](asset-manifest.json)
