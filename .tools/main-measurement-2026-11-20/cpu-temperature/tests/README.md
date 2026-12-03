# 测温与处理器能力测试

[测试项目](CpuTemperature.Tests.csproj)使用替身验证[温度读取](../DtsReaderTests.cs)与[能力检查](CpuCapabilityProbeTests.cs)，覆盖调用顺序、异常返回和读数有效性。测试结果用于检查程序处理逻辑，实际传感器的更新速度需要在适配机型上独立核实。

[测温工具说明](../README.md)
