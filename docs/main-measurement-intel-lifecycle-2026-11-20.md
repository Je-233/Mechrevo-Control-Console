# Intel CPU 监测客户端生命周期与日志静态证据（2026-11-20）

本轮补齐客户端生命周期与日志路径，尚不具备 CPU 实际采样的运行条件。Start/Stop 确实向服务端传入当前进程 ID，但 SDK 只有契约声明，无法判定服务端按客户端计数还是全局启停。MonitoringLibrary、IMonitoringLibrary、IXtuMonitoring 均没有 Disconnect；不能用调参契约的同名方法替代。

日志副作用需要分清两条路径：Log 静态构造器只建立内存状态；显式 Log.Initialize 会尝试打开注册表项、创建目录、安装文件 Trace 监听器并挂接未处理异常事件。已展开的监测初始化调用链没有调用 Log.Initialize。SDK 能确认一个监听器的创建路径，不能确认运行时实际安装了哪些监听器或其最终输出位置。

## 输入、范围与产物

- 唯一目标文件：C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\IntelOverclockingSDK.dll，735024 字节，程序集版本 6.4.1.24。
- 读取前后 SHA256：FD5BAD91B8ECA581E85C9B47355EC1E1255BBC1266457921CAD2C4BA7019FBA8。
- 新脚本复用已固定哈希 followup 脚本的 PEReader/MetadataReader 和 IL 解码代码；显式选取 19 个根，辅助调用最多 4 层，仅允许 IXtuMonitoring 的八个抽象声明和已定位 Log 类型内直接关联方法。完整根/辅助白名单、每条调用边及停止理由在 JSON。
- 35 个方法记录，其中 27 个有 IL，8 个为 RVA=0 的抽象接口声明；1570 IL 字节、505 条指令、0 解码失败。仅重新输出所选类型声明、直接引用字符串与元数据；不读取资源载荷、不打开依赖程序集。
- 声明级检索限于所选类型完整成员、准确方法名 Disconnect，以及 System.Diagnostics 下名称含 Trace 的 MemberRef。没有据此扫描全程序集方法体。未展开服务端或原生实现。
- 既有映射初始化及 CreateClientMonitor 沿用前两份证据；新脚本在 0x0600026B 的 IL_0000/000F/003B 明确停止，不重复展开。get_MonitorId 作为本次授权根单独补齐。
- 唯一新增写集合：.tools/main-measurement-2026-11-20/intel-monitoring-lifecycle.ps1、同名 .json、本报告。旧 followup/mapping 四个文件的前后哈希逐一一致，结果记入 JSON。根文档和目录 README 按本任务限制留给主线程维护。

## 生命周期与成功语义

下文 M = Intel.Overclocking.SDK.Monitoring.MonitoringLibrary（TypeDef 0x02000057），X = IronCity.Core.IXtuMonitoring（TypeDef 0x02000005）。所有行为均为静态分支结论，未运行或复现。

| 客户端方法 / token | 契约方法 / token / 签名 | 关键证据与限制 |
|---|---|---|
| M.Connect / 0x0600026D，private static | bool X.Connect(int processId) / 0x06000010 / 20010208 | IL_0009 创建 NetNamedPipeBinding；IL_0010 是 net.pipe://localhost/ExtremeTuningUtility/Monitoring；IL_0015 创建 ChannelFactory<IXtuMonitoring>，IL_0024 CreateChannel；IL_002B/0030 取得调用进程 ID，IL_0035 请求 Connect。true 分支 IL_003C–004E 返回代理；false 分支和 catch 分支最终返回 null。只证明 bool 被用作连接接受条件，不证明列表、采样、新鲜性或设置未变化。 |
| M.Start / 0x06000267 | void X.Start(int processId) / 0x06000012 / 20010108 | IL_0005/000A 取当前进程 ID，IL_000F 转发。没有本地计数、结果 bool、异常处理或成功读回。 |
| M.Stop / 0x06000268 | void X.Stop(int processId) / 0x06000013 / 20010108 | 同样在 IL_000F 转发当前进程 ID。没有异常处理、重试、Close/Abort 或本地状态复位。正常返回本身不证明服务端采集或硬件已经停止。 |
| M.IsRunning / 0x06000269 | bool X.IsRunning() / 0x06000014 / 200002 | IL_0005 转发；catch System.Exception 在 IL_000D–0020，日志后于 IL_0021 返回 false。false 混合了远端 false 与客户端异常，不能当作停止确认。无 PID 参数也不能反推全局语义，服务端可能使用通道上下文。 |
| M.GetValue / 0x06000265 | decimal X.GetValue(uint id) / 0x0600000E / 2001113509 | IL_0006 原样转发，未加时间戳、单位转换、错误哨兵解释或 fresh 判定；异常向外传播。 |
| M.MonitorIsReady / 0x06000266 | bool X.MonitorIsReady(uint id) / 0x0600000F / 20010209 | IL_0006 原样转发；没有检查该值对应哪次采样，也没有把 true 关联到 GetValue 的时间点。异常向外传播。 |
| M.Ping / 0x0600026E | void X.Ping() / 0x06000011 / 200001 | IL_0005 直接转发，无 PID、返回值或异常屏蔽。没有被当作自动重连或停止确认。 |
| M.Loadmonitors / 0x0600026B | List<XtuMonitorData> X.GetMonitorIds() / 0x0600000D / 2000151231011138 | IL_0020 获取列表，IL_003B/0040 转为 ClientMonitor 后加入静态列表；finally IL_0058 的 Dispose 只释放列表枚举器，不关闭通道。 |

X 及其八个操作分别带 ServiceContractAttribute / OperationContractAttribute；已读属性 blob 全为 01000000，没有显式命名参数。记录的是实际声明，不据此臆造自定义 Action、认证或序列化协议。八个声明均 abstract、RVA=0，无可用于判断服务器生命周期的方法体。

### Disconnect、关闭失败与本地状态

完整声明清单证实：M、IMonitoringLibrary（0x02000045）、X 都没有 Disconnect/Close/Abort/Dispose 方法。准确名称 Disconnect 的 MethodDef 检索只得到 IronCity.Core.IXtuTuning::Disconnect（0x0600001E，200001，RVA=0）；它属于调参契约，本轮只记声明，不展开、不调用、不作为监测关闭能力。

M.Connect 的 catch 只覆盖 [IL_002A, IL_0062)，工厂构造和 CreateChannel 在该范围之前。故通道创建异常不会被这个 catch 转成 null；远端 Connect 返回 false 或在该 try 内异常时，局部代理没有 Close/Abort，静态工厂也没有释放/清空路径。不能从返回 null 推断连接资源或远端登记已经撤销。

M.Stop 直接传播异常，SDK 没有提供“失败后关闭仍已完成”的证据。即使随后 M.IsRunning 返回 false，也可能只是该方法捕获了连接故障。SDK 未提供独立的远端停止成功标志、客户端注销结果、断链补偿或进程退出后的服务端清理证明。

M 的代理、工厂、指标列表、初始化标志都是静态字段 0x040002C7/C8/C9/CB/CE。同一类型的调用共享这些状态；get_Instance（0x06000260）只在取得单例时锁住创建过程，没有客户端引用计数。M..cctor（0x0600026F）只创建列表/锁对象、置空工厂及设置 false，未调日志、服务、文件或注册表。

Initialize（显式接口实现 0x06000261）和 InitializeCheck（0x06000262）都在 IL_0008 先置 initialized=true，再在 IL_000D 初始化。静态 Initialize（0x0600026A）先 Connect，代理非空时在 IL_0019 置 isConnectionSuccessful=true，IL_001E 才加载列表。失败没有清除 initialized，列表加载异常也不会把该连接标志复位。第二次 InitializeCheck 可跳到 IL_002D，最终返回 true；不能单靠它判定连接或列表有效。Stop 不复位这些状态。以上是具体已存在分支，不是本机故障复现。

GetNumberOfAvailableMonitors（0x06000263）仅读静态列表 Count，GetAvailableMonitors（0x06000264）直接返回静态列表；都不重新查询服务。

## 日志与 Trace 副作用

L = Intel.Overclocking.SDK.Common.Log（TypeDef 0x02000055，BeforeFieldInit）。

| 方法 / token | 静态证据 |
|---|---|
| L..cctor / 0x0600025E | IL_0000–0017 只建立锁、清空 immediateLogFile、置 loggingInitialized=false、loggingLevel=0；其余指令建立 DLL 名字字符串列表。没有 Assembly.Load、磁盘访问或注册表调用；列表中的 DLL 名称不是已加载依赖或实际文件存在的证据。 |
| L.get_LoggingLevel / 0x0600024A | 直接返回静态字段 0x040002BE。字段初值是 0；名为 DefaultLoggingLevel 的常量 3 不是这个字段的静态初值。 |
| L.LogError / 0x06000250 | IL_0006 在级别小于 1 时跳过输出；否则 IL_000F 调 LogBase。 |
| L.LogInformation / 0x06000257 | IL_0006 在级别不等于 4 时跳过输出；否则 IL_000F 调 LogBase。 |
| L.LogBase(string,string,object[]) / 0x0600025B | 构造时间/文本，在 IL_002F 调 Trace.WriteLine；[IL_0000,IL_0036) 内的异常被 catch System.Object 吞掉，没有输出成功状态。 |
| L.Initialize(string logName,string logDirectory) / 0x0600024B | 显式、有副作用的入口。IL_001A 设置 Trace.AutoFlush=true；IL_001F 获取日志级别；IL_002A Directory.CreateDirectory(logDirectory)；IL_0076 创建 TextWriterTraceListener；IL_007C/0082 加入共享 Trace.Listeners；IL_0098–00A9 挂接 AppDomain.UnhandledException；IL_00AF 才置 loggingInitialized=true。 |
| L.GetLoggingLevel / 0x0600025D | IL_0004 取 Registry.LocalMachine，IL_0009 字符串 SOFTWARE\Intel\XTU，IL_000E 传 true 到 IL_000F OpenSubKey，即请求可写打开；IL_001E/0033 读取 LoggingLevel。此方法没有 SetValue/CreateSubKey；这里的“可写打开请求”不能写成“已修改注册表”。默认/兜底为 3，超出 0..4 回到 3。未在宿主执行。 |
| L.OnUnhandledException / 0x0600025C | IL_0017 LogError，异常对象非空时 IL_0020 调 LogCritical(Exception)（0x0600024E）；再经 LogBase(Exception)（0x0600025A）进入上述 Trace 输出。此事件只在显式 Initialize 中挂接。 |

文件监听器路径由 logDirectory 与格式 logName.yyyyMMdd-HHmmssFFFF.log 组合得到，相关 IL_0039/0049/0071/0076。另一条 logName.IMMEDIATE.yyyyMMdd-HHmmssFFFF.log 路径仅在本次已读 Initialize 的 IL_006A 保存为 immediateLogFile；不能把存了路径误写成文件已经创建。没有调用或展开不在监测关联链上的 LogImmediate/CreateLogFile。

Log.Initialize 的 catch 范围为 [IL_001F,IL_00B6)，失败后尝试记录错误，IL_00DB 清空 immediateLogFile；没有移除已添加监听器或恢复 AutoFlush 的回滚指令。它没有返回成功 bool。AutoFlush 的设置早于此 catch，不能声称该方法任何失败都被吞掉。准确的文件打开时机和 Trace 框架内部行为未展开，因此结论为“存在创建目录及文件监听器的调用路径”，不声称本机已生成某个文件。

**普通监测路径与显式日志初始化分开：** 本次展开的 M 方法只引用 LogError/LogInformation，没有调用 L.Initialize；前轮 MonitorMetadataManager.Initialize 的已读错误分支也只引用 LogError。在未调用日志初始化、级别仍为静态初值 0 的条件下，这两类日志都在门槛处返回，不到达 Trace.WriteLine。不能将“调用 MonitoringLibrary 一定读取注册表/创建日志”作为结论，也不能扩大为“整个 SDK 的任何调用都不会输出”。

SDK 的 MemberRef 可确认 Trace.WriteLine、set_AutoFlush、TextWriterTraceListener(string)、get_Listeners、TraceListenerCollection.Add。它证明 SDK 能添加上述文件监听器，不能证明运行时确实调用过这个入口，或证明监听器只有这一个。logDirectory 的实际传入值、外部宿主/配置/框架附加监听器、输出是否成功均未知；未读取宿主配置或监听器集合。仅从 SDK 不能给出实际日志落盘位置。

## MonitorId 映射尾端补齐

MonitorMetadata.get_MonitorId（0x0600027A，200009，uint）只有三条指令：IL_0000 ldarg.0；IL_0001 ldfld 0x040002D4；IL_0006 ret。原始 IL 为 027BD40200042A。属性 0x1700008E 与 getter 0x0600027A / setter 0x0600027B 配对。它原样读取 MonitorId 后备字段，补齐前轮匹配谓词到数值 ID 的最后一段，没有额外换算、查询或副作用。

前轮资源的 1000/Package TDP/W、41/Core 0 Frequency/GHz、2701131778/CPU Die Temperature/°C 仍只提供指标标识和声明单位。本轮没有取得功率究竟是瞬时、平均、限制值或其他派生值的服务端证据；不据 PackageEnergy 名称或 W 单位推断物理语义。

## 最小接入建议与运行前缺口

当前最小动作是保持 CPU 真实入口不可用，补齐准确服务来源及必要服务端语义，不写猜测适配器。本线程没有扩大服务端、原生或安装路径调查。

待服务来源和运行范围明确后，可以考虑一个生命周期短、使用自己 PID 的独立 WCF 客户端，直接使用已经核实的 IXtuMonitoring 契约与 XtuMonitorData 数据类型，绕过 MonitoringLibrary 的单例初始化状态和 Log API。接口没有静态构造器，<Module>（0x02000001）也没有方法声明；当前显式调用图没有要求初始化 MonitoringLibrary 或 Log。**据此可提出“避开已定位 SDK 静态状态和 Trace 调用路径”的方案，但这不是已运行验证。** 单纯换成子进程再照调 MonitoringLibrary/Log.Initialize，仍会执行原有路径。

若需要完全不加载 SDK，则还须逐项复刻并核对 WCF 契约名称/命名空间、操作及 XtuMonitorData 序列化规则；现阶段不编造或实现。框架自身诊断和宿主配置也不在上述 SDK 证据里，不能许诺整个辅助进程绝对零文件副作用。

后续实现应保留 Connect 的原始 bool、每个读取/停止的异常及明确状态，不使用 InitializeCheck=true 或 IsRunning=false 代替验收。仅在 Start/Stop 的服务端影响得到确认后再决定是否发送它们；不能把带 PID 当成不会干扰别的客户端的保证。自己创建的通道与工厂应有显式本地关闭路径；关闭异常时的本地 Abort 与远端 Stop 结果分别记录。结束进程或关闭本地通道不能冒充远端已停止或已注销的证据。

仍然缺少：

1. 真实服务程序集/版本与对应实现、实际端点及权限。主线程提供的外部背景是常规安装根未发现服务文件；这仅为文件范围结果，不代表服务未注册或未运行。本线程未独立复查，也未查询 XTU3SERVICE、宿主服务、进程或注册表。
2. Connect 的登记/退出规则，Start/Stop 的按客户端或全局语义、重复调用及失联清理，以及是否修改硬件/配置。SDK 的抽象声明无法回答这些问题。
3. MonitorIsReady/IsRunning 的真实定义、GetValue 的缓存更新、失败值、时间基准、package 覆盖和功耗物理语义。没有服务端实现，不能证实。
4. 运行时 Trace 来源及输出路径。已知 SDK 文件监听器安装代码，不知宿主是否调用它或安装其他监听器。

## 静态核验与复核入口

正式生成退出 0，PowerShell AST 语法错误 0；结果为 35 方法记录 / 27 方法体 / 1570 IL 字节 / 505 指令，解析器核对所有分支和异常区间边界，解码错误 0。

另用独立的文件字节读取按 PE 节表定位 RVA、解析 tiny/fat 方法头，27 个方法体的全部 1570 字节与 JSON 的 ilHex/ilSha256 一致；指令记录连续覆盖这些字节。该核对不独立重解码每条 IL，也不代替运行测试。四个既有 script/json 文件 SHA256 逐一保持。

已有结果时默认入口拒绝覆盖；只读复核可在工程根使用：

~~~powershell
& '.tools/main-measurement-2026-11-20/intel-monitoring-lifecycle.ps1' -InspectOnly
~~~

入口将 TEMP/TMP/XDG_CACHE_HOME/DOTNET_CLI_HOME/NUGET_PACKAGES 设为自身工程目录。仅 PEReader/MetadataReader 与普通文件解析；未 Assembly.Load 目标、未调用 SDK/WCF/GCU/XTU/EC、未读进程内存、未查询宿主进程/服务/注册表、未启动目标程序或 CLI、未下载、未构建测试。写入只含上述三个文件，未改产品、共享根文档或旧证据，未提交推送。

脚本 SHA256：616AB3991F9BBCB49D69F9502DD62CC8704ACB621C8EDF1806AE1787847D8C01。
JSON SHA256：844B13A36D576429F9CBD5CB2ACE94CEED143CAB2D3ADB44CDFF4E1D89C69ACF。
