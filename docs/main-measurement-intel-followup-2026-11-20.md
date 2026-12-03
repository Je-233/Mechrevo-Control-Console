# CPU 实际功耗来源：Intel 监测链静态补查（2026-11-20）

本次尚不能把 CPU package 功耗或能量可靠映射到具体数值 ID 和物理单位。已证实客户端对象有独立的 `Id`、`Name`、`Units` 字段；已定位取得服务器指标列表和构造客户端指标对象的调用位置。但具体映射方法位于本次两层调用边界之外，未读取其 IL 或资源，不能把 `PackageEnergy` 推断成 W，也不能把 `decimal` 频率推断成 MHz。

初始化的已读路径会建立 XTU 本机命名管道通道，调用带进程 ID 的远端 `Connect`，再加载指标列表；`Start/Stop` 转交给远端服务契约。已展开 IL 没有 CPU 调参调用，但服务端实现、隐式类型初始化及第三层指标初始化尚未展开，因此不能证明“只建立监测会话、不会修改设置”。本次没有运行这些路径。

## 输入、方法与边界

- 唯一目标文件：`C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\IntelOverclockingSDK.dll`。
- 文件长度：735024 字节；程序集版本：`6.4.1.24`。
- 读取前 SHA256：`FD5BAD91B8ECA581E85C9B47355EC1E1255BBC1266457921CAD2C4BA7019FBA8`。
- 读取后 SHA256：`FD5BAD91B8ECA581E85C9B47355EC1E1255BBC1266457921CAD2C4BA7019FBA8`。
- 使用 PowerShell 7.6.9 已有平台 `PEReader/MetadataReader`。token 解析与 IL 解码复用 `.tools/official-read-investigation/gcu-topology-metadata-2026-11-16.ps1` 的方式，在新脚本中限定入口与深度；没有执行旧调查入口。
- 根方法深度计为 0：`ClientMonitor` 的 14 个属性访问器及构造器、`XtuMonitorData` 的 6 个属性访问器，以及指定 MonitoringLibrary 的 7 个方法。只沿明确 `call/callvirt/newobj` 关联展开当前文件的 MethodDef，最多到深度 2。通用解码器也识别函数指针引用，本次结果中没有由此扩大范围。
- 共记录 39 个方法，其中 36 个有 IL、3 个为无方法体的接口声明；完整解码 750 字节、267 条指令。所有已读方法的分支与异常区间边界有效，解码失败为 0。原始签名、IL 十六进制、IL 哈希、调用边及停止原因保存在 JSON 中。
- 只读取所选方法直接引用的用户字符串及相关元数据。未遍历资源内容、未打开依赖程序集、未扫描其他程序集；未用 `Assembly.Load/LoadFrom` 加载目标，未编译或运行目标代码。

## 字段、属性与单位证据分开记录

以下 token 是 CLR 元数据标识，不是监测指标数值 ID。字段签名描述类型，不能用来认定物理单位。`0609` 为 `uint` 字段，`060E` 为 `string` 字段；`061135` 引用 `System.Decimal`（TypeRef `0x0100000D`）。对应属性签名分别为 `280009`、`28000E`、`28001135`。

`ClientMonitor`：TypeDef `0x02000046`，基类 `System.Object`。

| 属性 | Property token | 后备 FieldDef token | 字段签名 / CLR 类型 | getter / setter MethodDef |
|---|---|---|---|---|
| Id | `0x17000052` | `0x04000279` | `0609` / uint | `0x0600018B` / `0x0600018C` |
| Value | `0x17000053` | `0x0400027A` | `061135` / decimal | `0x0600018D` / `0x0600018E` |
| Name | `0x17000054` | `0x0400027B` | `060E` / string | `0x0600018F` / `0x06000190` |
| Units | `0x17000055` | `0x0400027C` | `060E` / string | `0x06000191` / `0x06000192` |
| FormatString | `0x17000056` | `0x0400027D` | `060E` / string | `0x06000193` / `0x06000194` |
| Minimum | `0x17000057` | `0x0400027E` | `061135` / decimal | `0x06000195` / `0x06000196` |
| Maximum | `0x17000058` | `0x0400027F` | `061135` / decimal | `0x06000197` / `0x06000198` |

全部属性访问器仅读写自己的后备字段。例如 `get_Units` 在 `IL_0001` 读取 `0x0400027C`，`set_Units` 在 `IL_0002` 写入该字段；其 IL 没有固定单位字符串、换算或按 ID 查表。构造器 `0x06000199`、签名 `200001` 只在 `IL_0001` 调用 `System.Object::.ctor`，没有指定 ID、名称或单位。属性未见单位声明类自定义属性；字段上的 `CompilerGeneratedAttribute` 不提供单位。

`XtuMonitorData`：TypeDef `0x0200000E`，基类 `System.ValueType`。

| 属性 | Property token | 后备 FieldDef token | 字段签名 / CLR 类型 | getter / setter MethodDef |
|---|---|---|---|---|
| Id | `0x1700001E` | `0x0400001A` | `0609` / uint | `0x0600005F` / `0x06000060` |
| Minimum | `0x1700001F` | `0x0400001B` | `061135` / decimal | `0x06000061` / `0x06000062` |
| Maximum | `0x17000020` | `0x0400001C` | `061135` / decimal | `0x06000063` / `0x06000064` |

该值类型未声明构造器 MethodDef；6 个属性访问器也仅读写后备字段。其声明没有 `Name`、`Units`、`Value` 字段或属性。不能因结构默认值为零就把零认作合法 CPU 指标 ID。

## 初始化和读取的已核 IL

下表中的 `M` 为 `Intel.Overclocking.SDK.Monitoring.MonitoringLibrary`（`0x02000057`），`X` 为 `IronCity.Core.IXtuMonitoring`（`0x02000005`）。

| 方法 | 签名 blob | 已核行为与 IL 引用 |
|---|---|---|
| `M.get_Instance` `0x06000260` | `000012815C` | `IL_0000` 读 `instanceLocker`；`IL_0007` 进入锁；实例为空时 `IL_0013` 调用私有构造器 `0x0600025F`，再存入静态实例字段。该构造器只调用 `Object::.ctor`。这只覆盖显式实例构造路径，未覆盖隐式 `.cctor`。 |
| `M.IMonitoringLibrary.Initialize` `0x06000261` | `200001` | `IL_0000` 读 `initialized`；尚未初始化时 `IL_0008` 先置 true，`IL_000D` 再调用静态 `M.Initialize` `0x0600026A`。 |
| `M.IMonitoringLibrary.InitializeCheck` `0x06000262` | `200002` | `IL_0008` 同样先置 true，`IL_000D` 调初始化；仅首次进入分支在 `IL_0012` 检查 `isConnectionSuccessful`。捕获异常后返回 false；已置 initialized 时直接转 `IL_002D`，经日志后返回 true。 |
| `M.GetAvailableMonitors` `0x06000264` | `200015123101128118` | `IL_0000` 返回静态 `monitors` 字段 `0x040002C7`。没有枚举硬件、重建列表或检查连接的调用。 |
| `M.GetValue` `0x06000265` | `2001113509` | `IL_0000` 取代理字段 `0x040002C8`；`IL_0006` 直接调用 `X.GetValue` `0x0600000E`（`decimal GetValue(uint id)`）。此包装层没有单位换算、时间戳或有效性检查。 |
| `M.Start` `0x06000267` | `200001` | `IL_0005/000A` 引用 `Process.GetCurrentProcess().Id`；`IL_000F` 调用 `X.Start` `0x06000012`。 |
| `M.Stop` `0x06000268` | `200001` | 同样的 `IL_0005/000A` 取得调用进程 ID；`IL_000F` 调用 `X.Stop` `0x06000013`。 |

`Start/Stop` 的接口签名均为 `20010108`，即 `void (int processId)`；参数名直接来自 Parameter 元数据。`X.GetValue/Start/Stop` 均为抽象方法、RVA 为 0，带 `OperationContractAttribute`，所属接口带 `ServiceContractAttribute`。没有在本 DLL 中取得这些接口的服务端方法体。这里对 `Process.GetCurrentProcess` 的描述来自 IL，调查脚本没有执行进程查询。

`InitializeCheck` 的返回值不能单独作为连接或指标可用证明：存在“第一次连接失败或抛异常但 initialized 已置 true，下一次进入已初始化分支”的静态条件路径；也可能先调用 `Initialize()` 后再出现这一行为。本次未调用它、未复现故障，也没有修改产品。

第一层 `M.Initialize`（静态，`0x0600026A`，签名 `000001`）在 `IL_0000` 调用 `Connect` 并保存代理。代理为空时将 `isConnectionSuccessful` 设 false 后返回；非空时在 `IL_0019` 先设 true，再于 `IL_001E` 调 `Loadmonitors`。连接成功标志也不等同于列表已完整加载。

第二层 `M.Connect`（`0x0600026D`，签名 `00001214`）：

- `IL_0009` 构造 `NetNamedPipeBinding`；`IL_0010` 的直接字符串为 `net.pipe://localhost/ExtremeTuningUtility/Monitoring`，`IL_0015` 构造 `ChannelFactory<IXtuMonitoring>`；`IL_0024` 创建通道。
- `IL_002B/0030` 引用调用进程 ID，`IL_0035` 调 `X.Connect` `0x06000010`。其声明签名为 `20010208`，即 `bool Connect(int processId)`，抽象且 RVA=0。
- bool 为 true 时记录日志并返回代理；false 或该调用 try 区间内的异常走日志及返回 null 路径。通道创建早于此 try 区间，不据此声称所有初始化失败都由此方法捕获。
- 这证明客户端准备并调用指定 WCF 端点，不证明本机该端点存在、对应服务名称、权限足够或连接已经成功；未查宿主服务、注册表、进程或管道。

第二层 `M.Loadmonitors`（`0x0600026B`，签名 `000001`）：

- `IL_0000` 构造 `MonitorMetadataManager`，目标构造器 `0x0600027F`、签名 `200001`；`IL_000F` 调其 `Initialize` `0x0600027E`、签名 `200001`。
- 代理非空时，`IL_0020` 调 `X.GetMonitorIds` `0x0600000D`，签名 `2000151231011138`，返回 `List<XtuMonitorData>`。
- 遍历列表，`IL_003B` 调 `M.CreateClientMonitor` `0x0600026C`、签名 `00011281181138`，即 `static ClientMonitor (XtuMonitorData)`，在 `IL_0040` 将其返回值加进静态列表。
- 上述第三层仅记录元数据声明与调用引用，没有读取方法体。已定位映射入口，但不能认定它如何分配 `Id/Name/Units`、是否读取资源、如何处理缺失项。

日志也存在可见副作用：第一层 `LogError` `0x06000250` / `LogInformation` `0x06000257` 根据日志级别调用第二层 `LogBase` `0x0600025B`；后者在 `IL_002F` 调 `System.Diagnostics.Trace.WriteLine`，其内部异常会被吞掉。Trace 监听器及输出位置未展开；不能将完整初始化称为“无写入、无副作用”。本次只是读取这些指令，没有写目标 SDK 的日志。

## 仍缺的必要证据与停止点

1. **package 指标的实际映射和物理量定义。** 需要 `CreateClientMonitor` 与 `MonitorMetadataManager.Initialize` 的定点实现/被明确引用的映射项，证明具体数字 ID、名称、Units 文本、缩放，以及它代表功率还是能量。现在只证实能承载这些信息的数据结构；没有得到 `PackageEnergy` 的数字 ID 或单位。若确为累计能量，还需要单位倍率、采样时间基准、计数器重置/回绕语义，才可能以能量差除时间计算平均功率。
2. **远端实现与调用的副作用。** `IXtuMonitoring.Connect/GetMonitorIds/GetValue/Start/Stop` 的服务端实现不在本次已读范围。仍需证明依赖服务/驱动、权限、Start/Stop 对其他客户端的影响、采集生命周期，以及是否存在设置或硬件写入。仅凭方法名和接口签名不能作结论。
3. **隐式类型初始化。** `M..cctor` `0x0600026F`、签名 `000001` 的声明存在，方法体未读；`Instance` 和静态字段访问可能涉及该初始化。日志类等隐式初始化也没有追踪。因此当前证据不构成运行 Instance/Initialize/Start 的安全验收。
4. **可用性和测量语义。** 未取得本机支持的指标清单、实际返回的单位及读值；未确定采样周期、缓存新旧、无效/失败值约定、时间戳或每 CPU package 的覆盖范围。`GetValue` 包装层不添加这些保证，`InitializeCheck=true` 也不提供这些保证。

严格停止于从根方法经过两条显式调用边可达的实现。未将 `CreateClientMonitor` / `MonitorMetadataManager.Initialize` / `.ctor` 提升为新根；未追入远端服务、资源、隐式静态构造器、`MonitorIsReady`、`IsRunning`、`Ping` 或 `GetCurrentCpuFrequency`。JSON 的 `callEdges` 保留第三层被拒绝展开的确切位置，`unexpandedStaticInitializer` 仅保存 `.cctor` 声明。

这些缺口是本轮证据的边界，不代表已获得继续扩大静态范围或实机采集的许可。

## 产物、静态命令与核验

本任务只新增以下三个文件，README/AGENTS 留给主线程维护：

- `.tools/main-measurement-2026-11-20/intel-monitoring-followup.ps1`：只解析文件的静态入口。正式输出已存在时拒绝覆盖，`-InspectOnly` 仅向标准输出写 JSON。
- `.tools/main-measurement-2026-11-20/intel-monitoring-followup.json`：字段、属性、签名、调用边、原始 IL、输入前后哈希与统计。
- `docs/main-measurement-intel-followup-2026-11-20.md`：本报告。

实际使用 PowerShell 执行的静态命令（在工程根目录；终端使用无 profile 模式）：

```powershell
$env:TEMP = Join-Path $PWD '.tools/main-measurement-2026-11-20'
$env:TMP = $env:TEMP
$env:XDG_CACHE_HOME = $env:TEMP
$env:DOTNET_CLI_HOME = $env:TEMP
$env:NUGET_PACKAGES = $env:TEMP
& '.tools/main-measurement-2026-11-20/intel-monitoring-followup.ps1' -InspectOnly
& '.tools/main-measurement-2026-11-20/intel-monitoring-followup.ps1'
```

`-InspectOnly` 在准备时用于核对输出，正式生成命令只成功执行一次；没有编译、下载、依赖安装或临时文件。环境重定向在脚本入口再次设为脚本所在的工程目录。正式生成命令退出 0：39 个方法记录、36 个 IL 方法体、750 字节、267 条指令、0 个解码失败；PowerShell AST 语法错误为 0。这属于文件解析核验，不是产品构建/测试或宿主硬件验收。

脚本 SHA256：`E83AF49D122781C9A55E70E4BC261645809BBFE82F6C4756F4E56FFCBE1CA93D`，亦记录在 JSON 的 `scriptSha256` 中。

交付前另以只读 PowerShell 命令直接解析原文件的 PE 节表、tiny/fat 方法头，将 36 个方法体逐字节与 JSON 的 IL/哈希比对；750 字节与 267 条指令覆盖一致。核对 28 个根方法及每个非根方法的直接调用父节点，最大深度为 2；确认第三层方法和隐式 `.cctor` 不在已读方法体集合。17 处关键报告 IL 引用核对通过。再次运行 `-InspectOnly` 得到的结构化结果与正式 JSON 完全一致，已有 JSON 未被修改；再次读取源 DLL 哈希仍与上述前后哈希一致。

JSON SHA256：`663F95F57ADA3CE177DCF0F8DE0413A3D9089CE7B938C84E8DB949529FF1177A`。上述额外核验命令仅在内存中比对文件，不生成第四个产物，不属于产品或宿主测试。

未加载/执行目标程序集，未启动目标软件，未查询宿主进程/服务/注册表，未连接 CPU/GPU/GCU/EC 或任何硬件，未跑探针或负载，未运行产品测试；未提交、推送或创建工作树。主线程的 GPU 开发及既有采集文件不属于本任务写集合。
