# GPU正式读取组件（2026-11-20）

## 本次完成

新增src/PerformanceTuner.App/NvmlGpuTelemetryReader.cs，把已核NVML只读流程转换为C#组件。保持核心项目不依赖硬件DLL，不新增依赖；MainViewModel默认构造和Unavailable硬件/负载/恢复监护接线保持。

公开Open显式加载已验证的C:\Windows\System32\nvml.dll，仅Windows x64且SHA256匹配时继续；使用System32查找标志。初始化后要求唯一GPU及完整PCI身份(0,1,0,0x25A210DE,0x11401D05)匹配，Open本身不读功耗/频率/温度。没有自动启动或后台采样。

Read每次分别调用功耗、GRAPHICS频率、GPU温度一次；功耗mW转W，频率MHz，温度℃。保留单调时间起止及其频率、约一秒功耗平均语义；不标记IsSafe/IsFresh，不把三项称为同步采样。任一失败返回null样本及函数/原始状态码，不用0或上一帧补值；status=0的真实0保留。

Close返回Shutdown状态，保留首次关闭结果并卸载库，重复关闭不重试。初始化失败不Shutdown；成功初始化但设备校验失败时Shutdown并释放，关闭失败追加报告。调用者须顺序拥有会话并检查Close结果；组件不提供线程间共享或自动重试。

## 离线验证

先编写13项测试及待实现入口，NvmlReadsRealUnitsAndCallInterval明确失败：Expected Success; actual Unavailable。实现后主线程完整回归277/277通过（原264+13）；Tests及App Dev的BuildOnly均0警告0错误。测试链接产品源码并仅注入INvmlApi与TimeProvider替身，没有调用无参Open或加载原生库。

日志：
- .tools/build-environment/logs/gpu-telemetry-tests-red-build.log
- .tools/build-environment/logs/gpu-telemetry-red-test.log
- .tools/build-environment/logs/gpu-telemetry-tests-build.log
- .tools/build-environment/logs/gpu-telemetry-all-tests.log
- .tools/build-environment/logs/gpu-telemetry-app-dev-build.log

独立静态代码审查已完成，未发现确定问题；覆盖固定库与设备门槛、ABI、读数语义、资源释放和测试注册。未进行C#原生实机验收；详见同名verification.json。

## 与真实测算的关系

本次交付读取组件，尚未把它组装为生产IHardwareSession或IBenchmarkRunner。采样周期、预热/稳定、窗口聚合、负载、CPU通道、控制/恢复/独立监护和可信存储仍缺证据或实现；组件通过离线测试不解锁测算按钮，不表示已执行C#实机验收。

旧一次GPU读取已经消费许可，本次没有新增GPU/CPU/GCU/EC调用、宿主查询或压力负载。原始nvml-power-result.json（15.831W/1740MHz/49℃）仅为历史能力证据，不作为当前读数、不覆盖、不重跑。

CPU第一阶段已确认指标含Id/Name/Units独立字段，Initialize/GetValue/Start/Stop转交XTU命名管道；InitializeCheck存在失败后再次调用可能直接返回true的条件静态路径，不能当作数据可用证明。主线程已重新静态解析并独立比对36个方法体、750字节IL；原始证据未改。进一步定点映射已完成：唯一点名XML资源声明PackageEnergy→1000/Package TDP/W、CpuDieTemperature→2701131778/°C、CpuCoreFrequency0→41/GHz。已读客户端路径没有数值缩放；归一化频率需GHz×1000→MHz。主线程独立核对新增21个方法体的1028字节IL、资源哈希和3条原始记录，静态重跑与保存JSON一致。此处仅确认文件声明，不代表本机服务实际返回、功率的时间语义或Initialize/Start全部副作用已验证；get_MonitorId仅确认属性/签名，方法体未读。未加载目标或调用Initialize/Start。详细证据见main-measurement-intel-followup-2026-11-20.md和main-measurement-intel-mapping-2026-11-20.md。
