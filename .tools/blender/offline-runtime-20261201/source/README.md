# 离线启动器源码

本目录保留 `3.3.0+b52.offline1` 所需的命令行入口、依赖和测试。[模块声明](go.mod) · [许可](LICENSE)

- `GetMetaData` 从程序所在目录读取 `metadata.json`，核对固定摘要后解析。缺失或不匹配时停止。
- `GetBlenderVersion`、`GetBenchmarkScript` 和 `GetScene` 检查本地缓存及文件匹配情况。原有下载命令在这个版本中只检查缓存。
- [测量入口](internal/cli/benchmark.go)保留场景选择、计分和渲染记录。这里的本地版本拒绝提交成绩。上游独立认证命令不属于离线测量流程。
