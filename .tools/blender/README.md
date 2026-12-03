# Blender 处理器测量配套文件

[处理器测量工程](../main-measurement-2026-11-20/cpu-calibration/README.md)使用固定版本的启动器、场景和脚本。公开仓库包含以下构建与核验材料，Blender、场景缓存和启动器可执行文件需单独准备。

| 目录 | 用途 |
| --- | --- |
| [离线启动器](offline-runtime-20261201/README.md) | Go 源码、构建入口和固定的资源描述。 |
| [资源清单](local-launcher-offline-v1/README.md) | 核对启动器、元数据和渲染脚本。 |
| [渲染计时](rt1/README.md) | 标记完整渲染调用的起止时间。 |
| [场景计分](score-stage-v1/README.md) | 将渲染调用和计分记录关联到对应的场景与进程。 |
| [计分时钟](cpu-score-boundary-20261202/README.md) | 针对 Blender 5.2.0 的 Cycles 计时补丁与核验脚本。 |

[启动器源码许可](offline-runtime-20261201/source/LICENSE) · [离线启动器许可](local-launcher-offline-v1/LICENSE) · [渲染启动器许可](local-launcher-render-v1/LICENSE) · [渲染脚本许可](rt1/LICENSE)
