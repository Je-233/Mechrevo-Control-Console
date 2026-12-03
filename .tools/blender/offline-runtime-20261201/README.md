# Blender 离线启动器

这里保存基于 Blender Benchmark Launcher 3.3.0 的[命令行源码](source/README.md)、[元数据](metadata.json)和[构建脚本](go/Invoke-Go.ps1)。编译依赖本地 Go 工具链和模块缓存。

版本 `3.3.0+b52.offline1` 使用预先准备的 Blender、脚本、Monster、Junkshop 和 Classroom。缺少缓存时直接停止。[资源清单](../local-launcher-offline-v1/README.md)用于测量前校验，启动器不上传测量结果。
