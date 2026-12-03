# GCU 插件入口补查：官方主程序与DefaultTool（2026-11-16）

## 目标与范围

用户同意继续研究GCU插件/SDK初始化。本轮不重复已有GCUBridge/GCUService失败方法；主代理只读预安装包二进制entry、manifest、UWP主程序PE/CLR头及已安装对应文件哈希，子代理独立只读DefaultTool元数据及一个初始化方法。没有执行官方程序、读凭据字面量、连接服务、查进程/注册表、安装新工具链、修改产品或运行测试/编译。

## 1. UWP实际主入口与静态可读性

包内应用manifest明确：Executable=`GamingCenter3_Cross.exe`，EntryPoint=`GamingCenter3_Cross.App`。包中有8个二进制entry：主EXE/主DLL、托盘及其M2Mqtt/Newtonsoft依赖、Canvas DLL/winmd和clrcompression.dll。没有名称直接标为GCU/SDK插件示例的独立entry；这只是名称清单，不排除嵌入功能。

| entry | 大小 | 架构 / CLR元数据 | SHA256 |
| --- | --- | --- | --- |
| GamingCenter3_Cross.exe | 22016 | AMD64，HasMetadata=False | 03586D414F6C941D60ABD1E36E48073B62AFB735E38E0596B5905A517AB53649 |
| GamingCenter3_Cross.dll | 27214336 | AMD64，HasMetadata=False | 1DFDEF17B561D6A461DCC5CDF79182878D725504714DE26417A082AAF6C035C4 |

已安装路径`C:/Program Files/WindowsApps/ControlCenter3_3.17.42.0_x64__qg9e98r30y5x0/`的同名两文件大小/哈希均与包内一致。只证明磁盘组件一致，不证明运行中的进程或完整依赖版本。

两文件没有CLR元数据，不能使用现有托管IL reader读取主界面的C#类型/方法。此观察不能进一步认定具体编译技术或所有原生分析均不可行。本轮只看PE头/节表，没有字符串扫描、原生反汇编、执行或安装工具。

## 2. DefaultTool候选

子代理产出`gcu-defaulttool-plugin-investigation-2026-11-16.md`，主代理回读报告、reader和IL输出，并核对5个交付文件哈希。

- DefaultTool是WPF程序集，版本3.0.0.11，有16项程序集引用，包含M2Mqtt.Net4.3.0.0。
- 相关元数据包括BridgeType、GetBridgeType、GetPluginPath、SetClient与RGB键盘/灯条消息处理符号；它像官方辅助客户端，但不能将角色推断当成运行验证，也不能认定是第三方SDK示例。
- 仅尝试SetClient一次，方法体3字节但解码失败，reader退出3；停止，未重试或解壳，未分析剩余候选。
- 未得到身份注册流程、参数/模式读取或偏移保存协议；内部public方法不构成公开API。

详见独立报告及`.tools/official-read-investigation/defaulttool-*`。主代理回读/哈希核对不是独立运行重测，不能称测试通过。

## 3. 当前结论

GCU是重要控制链路，但此安装版本仍没有被证据确认的可复用Plugin/SDK调用契约。主界面的托管分析路线因无CLR元数据不可用，辅助客户端明确初始化方法也未正常解码；这些是现有工具的静态分析边界，不证明不存在接口。

不再重复同类失败，不为拿到状态而试身份/密码、直接反射调用内部方法、执行插件或直接写JSON/调用显卡DLL。若推进接口研究，下一步需要不同来源：厂家SDK/注册说明，或另行明确范围的原生静态分析；不能把不断读取元数据当成偏移同步已接通。

## 4. 证据与完整性

`.tools/official-read-investigation/`：
- `gcu-plugin-package-index-2026-11-16.ps1/.txt`：包二进制清单、manifest主入口；
- `gcu-plugin-main-headers-2026-11-16.ps1/.txt`：主EXE/DLL头部及哈希；
- `gcu-plugin-entry-verification-2026-11-16.json`：两个reader退出0、已安装主文件比对、源码/档案完整性及子代理证据核对；
- `defaulttool-*`：子代理限定静态分析和失败结果。

34源码与15官方档案SHA256仍与已有基线一致；124产品测试入口未运行，无编译/启动/连接/硬件动作，UI/三个Unavailable适配器/null store保持。既有一次连接仍只留下CONNECT拒绝记录，attempt marker保留。所有新文件仅写D工程；完整性只覆盖列出的基线，不是全宿主审计。
