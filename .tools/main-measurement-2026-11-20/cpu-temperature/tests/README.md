# CPU 温度诊断器离线测试

本项目只运行合成数据、假时钟和接口替身。编译链接诊断器源码，但不调用真实 CPU 标识、原生库加载、PawnIO、驱动或任何采集入口。

读取流程用例来自上级 `DtsReaderTests.cs`；入口、时间预算、部分输出、身份解析、绑定参数及能力探针用例由本目录维护。能力探针的处理器组解析测试使用合成记录覆盖跨组编号空洞和错误掩码。所有临时数据写入工程 `.test-data/`。

当前 42/42 项通过（温度读取器 20 项、原温度入口及绑定 11 项、能力探针 11 项），构建 0 警告、0 错误。能力探针假时钟用例验证两轮 APERF 起点与 MPERF 终点跨度、两类跨度数值可区分、长暂停只记录而不拒绝、不完整轮次留空，并通过命令入口生成的 JSON 核对四个汇总字段；全部为纯替身数据。使用 `.tools/build-environment/CompileOnly.ps1 -Project CpuTemperatureTests` 构建，再用 `.tools/dotnet/dotnet.exe .build/bin/CpuTemperature.Tests/Release/net10.0/CpuTemperature.Tests.dll` 运行；不运行真实 `CpuTemperature.dll --read-only` 或 `--read-capabilities`。本轮结果见上级 [offline-tests-cpu-capability-final-2026-11-24-distinct-boundaries.txt](../offline-tests-cpu-capability-final-2026-11-24-distinct-boundaries.txt)；较早测试结果和 2026-11-22 采集分析保持历史记录。
