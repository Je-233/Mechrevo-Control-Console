# CPU采样服务定位与当前缺口（2026-11-20）

本报告包含前一阶段CPU客户端/部署静态解析与本次用户明确允许的一次只读服务定位。查询成功，Registry64指定XTU3SERVICE注册项不存在，ImagePath为null；这是准确服务名的注册结果，不代表全部CPU数据源或其它服务均不存在。尚未取得CPU实测值，也未接通CPU采样窗口。

## 官方部署线索

固定输入 GCUService.exe：1583848字节，SHA256 6D310D08F5BFE852C430A0562035591057950672BEFEFCB9FBF25CC8A8F18BCE。复用已有静态恢复器，定点恢复6个方法、624字节IL、212条指令；分支和异常区边界通过。主线程另用原密文逐字计算反馈恢复，736字节完整方法区域与证据一致。没有加载/执行该程序集。

- XtuInstallSvc（0x06000FBF）指定相对文件 XTU\Drivers\XtuService.exe，参数-install。它会创建进程，不能作为只读探测调用。
- NetStartXtuSvc（0x06000FC1）包含 Net start Xtu3Service；由此得到准确的目标服务名。只读服务名不等于服务已注册或正在运行。
- XtuCLI_Command（0x06000FC2）指定 XTU\XtuCLI.exe，并设置工作目录为当前程序集所在目录；执行后还递归删除字面路径 C:\\XTU_xmlFiles。此官方helper违反本工程仅工作区写入的范围，未执行，也不用于接入。
- IsXtuCLISupport（0x06000FC3）按进程名XtuService计数；没有检查采样准备状态，不能用作遥测有效性证明。本轮没有运行此查询。
- XTUService静态构造器（0x06000FC5）只形成日志前缀。
- CPUInfo.GetCPUTemperature（0x06000DC5）读取PerformanceCounter并减273.2、转int，缺少counter时可返回0；这是温度路径，不是CPU package功耗来源，不能借来填实际功耗。

安装helper没有设置工作目录，所以其相对路径不单独证明最终绝对路径。本轮按官方组件目录定点检查MyControlCenter\XTU\Drivers\XtuService.exe和MyControlCenter\XTU\XtuCLI.exe，两者均不存在；C:\Program Files\Intel和C:\Program Files (x86)\Intel也不存在。按文件名检查常规安装目录未定位到服务程序；这不证明全机未安装，未访问目录和其他部署位置仍未知。

## 客户端生命周期补查

另见main-measurement-intel-lifecycle-2026-11-20.md。固定Intel SDK新增35个方法记录、27个方法体、1570字节IL和505条指令。主线程重新解析与保存JSON一致，并按PE节表及tiny/fat方法头独立比对27个方法体原字节，全部一致。

- Start/Stop传当前PID，但没有返回状态；不能据此推断只影响当前客户端。IsRunning在异常分支返回false，不能据false确认已停止。
- 三个监测类型中均无Disconnect，调参契约的同名方法不能借用；Connect失败分支也没有关闭代理/工厂。
- get_MonitorId仅返回后备字段，前轮映射尾链已补齐。GetValue仍没有时间戳或新鲜性保证。
- Log静态初始化只设置内存状态且初始日志级别0；显式Log.Initialize才请求注册表、目录和Trace文件监听器。已读监测初始化链没有调用它，不能据此推断实际运行时的所有监听器。

服务端仍未定位，不能用客户端的声明或PID参数替代真实采样和启停语义。后续可以考虑独立WCF客户端避开已知SDK单例/日志路径，但本轮没有实现该方案。

## 一次性查询已完成

用户明确回复“允许”后，主线程先核对已审脚本SHA256为10B0A8670A269D633CC368C66DBF8191846CF721EA4B653B070C556216105484，执行一次Read-XtuServiceLocation.ps1 -ExecuteReadOnly。退出码0，status=read_completed，keyExists=false，imagePath/imagePathKind均为null。

查询范围为Registry64的HKLM\SYSTEM\CurrentControlSet\Services\XTU3SERVICE及ImagePath；由于键不存在，没有取得安装路径。未枚举其他服务、启动/安装服务、连接XTU管道、读取硬件/EC/进程内存或修改注册表。结果只写工程内.tools/main-measurement-2026-11-20/xtu-service-location-result.json，SHA256 EB8E3CA079D6830C31C01645399795AB0BB0884620401FBDB912468B134E45EF；许可已消费，不重跑或覆盖。查询失败会是read_failed，本次结果不是权限失败。

该准确服务名没有注册，且此前已查官方部署路径无程序，所以本轮不能依靠这条已知XTU客户端路径接入实际CPU采样。不能自动安装驱动、扩大宿主查询或用CPU功率限制值代替实测功耗。后续先核对已有静态证据中的其它只读采样入口。

## 指定服务缺失后的替代方向

现有工程静态证据中，XTU仍是唯一具有明确package指标ID声明的路线。CPUInfo方法只提供温度线索；已核EC地址0x751是风扇模式，不能充当功耗。项目设计已记载目标i5-11400H，本轮没有新做CPU身份查询。

只读解析固定ACPIDriverDll.dll（4108176字节，SHA256 345CFF34994351E126C4A7EF9FFC8E09FDE005951F1A63AF50D1945F28961A33）导出表，共19个命名导出，包括ReadEC、ReadIO、ReadMEMB和TempRead1..3。没有明确命名的CPU功耗/能量导出；这不是全库不存在隐含功能的证明，也不能从通用读接口猜能量寄存器地址。

公开实现提供了另一条可评估路线：[LibreHardwareMonitor IntelCpu.cs](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/master/LibreHardwareMonitorLib/Hardware/Cpu/IntelCpu.cs)读取RAPL能量单位与package累计能量，再用能量差除时间差计算功耗；其TigerLake分支覆盖该算法。但它的[IntelMsr/PawnIO调用](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/master/LibreHardwareMonitorLib/PawnIo/IntelMsr.cs)需要驱动和IntelMSR模块，[PawnIO](https://pawnio.eu/)是系统内核驱动，不能把它当工程内便携库直接运行。已查两个常规文件位置不存在；未做其它注册表查询。

这条路线尚未选定或接入。当前公开PawnIo.Execute包装在设备不可用或调用失败时可能返回零数组，而IntelMsr.ReadMsr在未抛异常时返回true；直接复制该包装不满足本项目“失败不补零”的测量要求。替代接入须保留原始I/O状态与输出长度，以单调时钟计算实际能量窗口，明确回绕、单位和关闭行为，并完成硬件验收。完整来源及blob SHA在cpu-telemetry-alternatives.json。

本轮只完成候选可行性和代价说明，没有下载依赖、安装驱动、添加模拟适配器或放开测算。若以后采用驱动方案，需先固定具体来源/版本、准备可审查的安装与卸载步骤，并取得用户对系统目录写入和实机读取的专项许可。

## 产品状态与验证范围

本轮未修改产品源码、未构建或运行产品测试；277/277及App Dev构建通过属于上一阶段GPU读取组件的历史结果。默认Unavailable与空store保持。没有实机CPU/GPU采样、GUI/负载、GCU/XTU连接或硬件写入。旧一次NVML、GCU和NVAPI探针结果保留，未重复执行。

证据在.tools/main-measurement-2026-11-20/gcu-cpu-route-*.json、gcu-cpu-route-il.txt；恢复入口recover-gcu-cpu-route.mjs只支持新建证据，解码入口Read-GcuCpuRoute.ps1只在内存补入恢复字节。完整哈希与客户端后续结果见同名verification.json。


## GCU 功耗补查与 Windows 备选（2026-11-21）

用户要求优先使用 GCU 读取 CPU 封装功耗，确认 GCU 现有路径不可用后再考虑其他数据源。用户反馈本机没有 HWiNFO 和 AIDA64。

- `MySystemManager.GetCpuInfo` 消息包含使用率和温度。`MySystemManager_Intel.GetCpuInfo` 另带 `ProcessorHostClockFreq`。两条消息都没有 CPU 功耗或能量字段。`GetHwFuelGaugeInfo` 返回电池相关字段，其中 `GetVoltage` 的已查实现直接返回零字符串。见 [监测与电池路径](../.tools/main-measurement-2026-11-20/gcu-cpu-telemetry-il.txt) 和 [消息字符串](../.tools/main-measurement-2026-11-20/gcu-cpu-telemetry-literals.json)。
- `LoadProfileAll` 使用 SmartAPC 表的 PL1、PL2、PL4 配置档位。`GetSMAPCTable` 调用 `GetTableByDriver`，后者读取 12 个键并逐项取第一个字节，再转为表结构。该结构还声明温度目标和 GPU 功耗设置等字段。PCI/ACPI 包装存在丢弃驱动调用状态及截断返回值的路径，无法据此确认 CPU 功耗读数有效。所查方法和调用关系没有给出 CPU 封装能量来源。见 [底层方法](../.tools/main-measurement-2026-11-20/gcu-cpu-power-followup-il.txt)、[表读取](../.tools/main-measurement-2026-11-20/gcu-cpu-table-route-il.txt) 和 [表结构](../.tools/main-measurement-2026-11-20/gcu-cpu-table-layout.json)。
- 静态证据覆盖 21 个方法、5345 字节 IL 和 1746 条指令，三个解码记录均为零错误。监测组的 19 个字符串已对照原文件确认。结论限于已查的 GCU 版本和路径。CPU 实际采样仍待接入，本阶段为静态文件审查。

Windows 的 EMI 由现有驱动公开，提供累计能量和测量时刻，可计算采样区间的平均功耗。Windows 自带的 ACPI PMI 驱动则依赖固件提供功率计。Windows 的 E3 允许使用软件估算，PowerSnap 事件在亮屏时通常每 15 分钟汇报一次，因此不选这两项作为当前测算的短时采样来源。[Microsoft EMI](https://learn.microsoft.com/en-us/windows-hardware/drivers/powermeter/energy-meter-interface)、[ACPI 功率计](https://learn.microsoft.com/en-us/windows-hardware/drivers/powermeter/overview-of-the-acpi-4-0-power-metering-objects)、[E3 数据来源](https://learn.microsoft.com/en-us/windows-hardware/drivers/powermeter/rail_naming)、[PowerSnap 事件频率](https://learn.microsoft.com/en-us/windows/win32/power/powersnap)

用户在 PowerShell 中通过下列命令枚举现有设备。第二项的硬件 ID 筛选需 Windows 11 22H2 或更新版本。[PnPUtil 命令语法](https://learn.microsoft.com/en-us/windows-hardware/drivers/devtest/pnputil-command-syntax)

```powershell
pnputil.exe /enum-interfaces /enabled /class "{45BD8344-7ED6-49CF-A440-C276C933B053}"; pnputil.exe /enum-devices /connected /deviceid "ACPI\ACPI000D"
```

用户回报一个已启用的 EMI 接口，设备实例对应 Intel Core i5-11400H。`ACPI\ACPI000D` 的已连接设备筛选结果为零。

### 本机 EMI 只读诊断

探针用 `GENERIC_READ` 打开已报告的设备接口。按微软规范依次查询 EMI 版本、元数据长度和元数据，然后最多取 9 帧，间隔约 250 ms。V1 的元数据描述一个通道，V2 按每条描述的名称字节数遍历。每帧包含各通道的累计 pWh 和设备测量时刻（单位 100 ns）。区间平均功耗用相邻两帧的能量差与设备测量时间差换算成 W。输出的本地经过时间用于比较设备时间的更新节奏。[Microsoft EMI](https://learn.microsoft.com/en-us/windows-hardware/drivers/powermeter/energy-meter-interface) · [微软 `emi.h`](https://raw.githubusercontent.com/microsoft/win32metadata/main/generation/WinSDK/RecompiledIdlHeaders/shared/emi.h) · [测量时间单位](https://learn.microsoft.com/en-us/windows/win32/api/emi/ns-emi-emi_channel_measurement_data)

用户在本机 PowerShell 中手动运行了以下命令，探针将 JSON 输出到终端。

```powershell
& 'C:\Users\Je\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe' -I -B 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\main-measurement-2026-11-20\emi_power_probe.py' --read-only
```

`read_completed` 表示取样调用和解析完成。利用 `channels` 确定测量范围，再根据 `samples` 中的 `time_100ns` 和 `interval_state` 检查读数是否持续更新。首次采样、时间戳重复或计数器回退时，区间的 `average_w` 为空。`read_failed` 保留失败阶段、已完成的帧和可用的 Win32 状态码。

用户于 2026-11-21 手动完成只读采样，结果为 `read_completed`。EMI V2 返回 492 字节元数据、4 个通道和 9 帧，12 次 IOCTL 以及打开、关闭的 Win32 状态均为 0。原始 JSON 的 SHA256 为 `EA70DE7CE20B1B339CA84586EAE5E119D826FB95FD6DC6F59519D32A512F31B0`。[emi-power-result.json](../.tools/main-measurement-2026-11-20/emi-power-result.json)

CPU 封装功耗只取 `RAPL_Package0_PKG`。8 个设备时间间隔为 250.1783–250.4885 ms，合计 2003.0015 ms。各区间的平均功耗为 16.5626–22.5974 W，首末累计能量差除以首末设备时间差得 19.5315 W。DRAM 通道在这 9 帧的能量计数均为零，排除在计算之外。PP0、PP1 各属单独的 RAPL 电源域，作为独立读数记录。[Microsoft EMI 差值测量](https://learn.microsoft.com/en-us/windows-hardware/drivers/powermeter/energy-meter-interface) · [Intel SDM 卷 3B §17.10.2–17.10.5](https://cdrdv2-public.intel.com/874240/325462-090-sdm-vol-1-2abcd-3abcd-4.pdf)

本次验证了这台设备在约 2 秒的窗口内可连续读取 CPU 封装能量并换算功耗。更长时间和不同负载下的更新情况，以及完整测算流程，仍待验证。

3 项离线替身用例通过，覆盖 V1 单通道、V2 变长多通道、时间戳重复、计数器回退、短读和调用失败。控制代码和设备接口路径已对照 SDK 及用户枚举输出核对。

### C# CPU 功耗读取组件

`EmiCpuPowerReader` 在已验证的 Windows x64 设备接口上使用 EMI V2。打开时按通道名称确定唯一的 `RAPL_Package0_PKG` 及其索引，并核对 pWh 单位。调用方在同一读取会话中开始和结束测量窗口，每端各取一帧。组件用该通道的设备时间差计算平均瓦数，同时保留原始能量、设备测量时刻和本地单调调用区间。

失败的系统调用、短读、时间戳停滞或能量计数回退会使当前窗口失效。结束窗口后可开始一个新的窗口。调用方顺序使用会话，取消时通过 `Dispose` 释放设备。组件同步读取，区间功耗对应两帧的设备时间。接入负载时还需核对取样与负载窗口的覆盖关系。

8 项新 C# 离线用例覆盖通道重排、重复名称、单位、元数据边界、窗口换算、短读及关闭。全量回归 285/285 通过，App Dev 和 Tests 离线构建均为 0 警告、0 错误。产品实机联调还需把这条读取链路和 GPU、负载、调参读回以及恢复监护接入同一次测算。当前实机数据来自用户运行的 Python 探针。证据与日志见 [组件源码](../src/PerformanceTuner.App/EmiCpuPowerReader.cs)、[全量回归](../.tools/build-environment/logs/emi-cpu-power-all-tests.log) 和 [Dev 构建](../.tools/build-environment/logs/emi-cpu-power-app-dev-build.log)。
