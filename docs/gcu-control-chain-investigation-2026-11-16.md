# GCU 官方控制链路研究（2026-11-16）

## 结论先行

用户提出通过GCU研究。新证据支持：GCU确实是官方实现的关键组成，但不是与MQTT二选一的另一套接口。GCUBridge磁盘文件含Windows服务、MQTT服务器、客户端分类；GCUService含WPF应用、模式档案、CPU调校及显卡偏移原生调用声明。MQTT是其中一条通信路径。当前没有证明可用的第三方GCU插件/SDK接入契约，不能因为方法或字段名存在就直接调用。

本轮仅静态读取安装脚本文本、包manifest、托盘元数据、GCUBridge/GCUService元数据及八个新入口方法体。未执行官方组件、运行安装脚本、连接服务、查正在运行进程/注册表、解码凭据、测试/编译、修改UI/产品源码或官方文件。子代理安装侧任务因提供方额度错误未产出；主代理随后完成相同有界只读检查，不宣称独立复核通过。

## 架构示意：角色与已确认边界

```text
官方UWP界面 / Win32托盘
    │ 包manifest：AppService + fullTrustProcess
    │ 托盘既有静态IL：本机MQTT
    ▼
GCUBridge.exe
    ├─ MQTT_SERVER.MQTTServer + MQTTnet依赖
    ├─ MQTTService.TimerService : ServiceBase
    ├─ 客户端分类：UWP / Keyboard / MyTray / Plugin
    └─ 存在GCUService进程管理字段（具体启动条件未读通）
    │
    │ GCUService引用M2Mqtt客户端库、具有消息接收入口
    │ 实际路由/注册/模式参数协议尚未读通
    ▼
MyControlCenter/GCUService.exe
    ├─ App : System.Windows.Application
    ├─ 模式/档案模型、LoadProfileAll、WriteProfileToJson
    ├─ GPUInfoDLL：SetNVCoreFreqOffset / SetNVMemFreqOffset声明
    ├─ IntelOverclockingSDK调校引用、ACPIDriverDll声明
    └─ 官方档案 UserPofiles/ModeN_ProfileM.json
```

此图是静态角色示意，含需要验证的推断边，**不是已验证的完整运行调用链**。GCUBridge和GCUService的文件名不等于二者都作为Windows服务安装；本地安装脚本明确安装的是GCUBridge，GCUService在元数据中是WPF Application。

## 1. 安装/启动证据

官方根目录为`C:/Program Files/OEM/机械革命电竞控制台/`。本轮只列根、UniwillService、MyControlCenter及DefaultTool/ZipFiles/PreinstallKit直属目录，未递归C盘。所列直属目录未发现README。

- `UniwillService/install.bat`：要求管理员，设置Framework64/v4.0.30319路径，执行`InstallUtil /i .\GCUBridge.exe`。
- `UniwillService/uninstall.bat`：执行`InstallUtil /u .\GCUBridge.exe`。均只读文本，未运行。
- `UniwillService/service.ini`：`[serviceinit] process=True`，不能据此认定宿主当前服务/进程正在运行。
- GCUBridge内`MQTTService.ProjectInstaller : System.Configuration.Install.Installer`、`MQTTService.TimerService : System.ServiceProcess.ServiceBase`，存在OnStart、OnStop、进程检查及GCUService字段。安装后的实际服务名、启动账户与运行状态未查注册表/SCM，仍未知。
- 直属目录没有GCUBridge.exe.config/GCUService.exe.config或另一个明显命名的GCU SDK文件；这不排除其他目录/嵌入资源或厂家单独提供的SDK。IntelOverclockingSDK是CPU调校依赖，不当作GCU第三方插件SDK。

## 2. 官方客户端与GCU通信

预安装包3.17.42.0的内层manifest声明：
- `windows.appService`：`SystrayExtensionService`；
- `windows.fullTrustProcess`：`Win32\SystrayComponent.exe`；
- `windows.startupTask`：相同Win32组件。

托盘元数据引用AppServiceConnection.OpenAsync/SendMessageAsync，并有MQTTDatsService。此前已完成该托盘MQTT本机连接及状态分发链静态核对。本轮没有发现名为GCU/SDK的独立package entry或额外相应托盘类型；包entry名称筛选范围不是全二进制语义分析。AppService并不自动等于公开的显卡偏移接口，未向其发消息。

GCUService明确引用`M2Mqtt.Net version=4.3.0.0`，有`MqttClientCtrl::SetClient`、Publish/PublishTopic、消息分发入口；Bridge明确引用`MQTTnet version=2.8.5.0`。因此“走GCU”与“走MQTT”不互斥。

## 3. 新发现的插件/SDK候选

- Bridge的`MQTT_SERVER.MQTTServer::_PluginClient`和客户端分类字段；
- Bridge的`MQTTService.ClientManager`有登录列表、ClientId→用户名、用户名→密码映射字段（只读名称，不读值）；
- Service的`Define.BridgeType`枚举有Standard、SDK；
- Service的`MyControlCenter.PluginInfo::sPluginPath`；
- Service的`App::LaunchAllPlugins`、静态`Recieve(string, byte[])`、静态`ServiceRecieve(byte[])`（原文拼写）。

这些是值得重点调查的正式初始化/桥接候选，**不是可用SDK的证明**。没有注册说明、调用约定、运行实例获取方式、参数schema或应答协议，不能用反射直接调用静态Recieve，也不能为复制身份而实例化官方组件。Public方法处于官方EXE内部，并不等于对外承诺的API。

八个新方法仅尝试静态解释：Bridge的InitialzeClient、ProjectInstaller.InitializeComponent、Program.Main方法体错误；TimerService.OnStart可取body但解码失败。Service的PluginInfo静态构造器、App.Recieve、App.ServiceRecieve方法体错误；App.LaunchAllPlugins可取body但解码失败。两组各4失败、shell退出1。没有可靠指令流，未解释字符串、路由、SDK实现或启动条件；不解壳或执行目标。此前已经失败的MQTT验证方法未重复解码。

## 4. 模式档案与硬件后端

Service的MyFanManager_RamFan1p5含档案加载/保存/选用、UpdateStatusToClient及模式方法；CPU/GPU字段及匿名状态元数据包含CPU_PL1/PL2、GPU_CoreClockOffset、Gaming/Office/TurboProfileIndex等。字段单位、档案编号对应及每档读取仍需协议证据。

本轮读取P/Invoke Import元数据得到：
- `GPUInfoDLL.dll!SetNVCoreFreqOffset`，声明者`MyControlCenter.GPUTypeClass`；
- `GPUInfoDLL.dll!SetNVMemFreqOffset`，同上；
- `GPUInfoDLL.dll!GetNVCoreFreq`、温度及使用率读取声明；
- `ACPIDriverDll.dll!SMAPCTable`；
- `NVControlSetting.dll!SetNVCtrlPanel`。

CPU部分还引用IntelOverclockingSDK.TuningLibrary及Tune。以上都是导入/成员声明，未调用DLL、未核ABI/单位/限制、未证明某个模式实际执行哪项后端。**显卡核心频率偏移不等于锁频目标，GetNVCoreFreq也只是读频率声明，不是锁频或偏移读回。**

用户要求偏移与官方界面/档案自动同步。仅直接调用GPUInfoDLL可能只改变硬件，不经过官方内存/持久化/通知；所以不能拿底层调用替代正式GCU设置流程，也不能直接写官方JSON。

## 5. 证据与完整性

证据目录`.tools/official-read-investigation/`：
- `gcu-topology-metadata-2026-11-16.ps1`：GCU元数据/精确入口IL及原生导入声明解析；
- `gcu-client-package-metadata-2026-11-16.ps1`：包manifest与托盘客户端元数据；
- `gcu-bridge-topology-inventory-2026-11-16.txt`、`gcu-service-topology-inventory-2026-11-16.txt`、`gcu-client-package-inventory-2026-11-16.txt`：静态清单；
- `gcu-bridge-entry-il-2026-11-16.txt`、`gcu-service-entry-il-2026-11-16.txt`：失败明确记录；
- `gcu-topology-verification-2026-11-16.json`：脚本哈希、退出/失败计数及完整性。

源码34项、官方档案15项哈希与既有基线一致；产品UI/三个Unavailable适配器/null store不变，124测试未运行。原单次被动连接仍为拒绝，无重试。哈希仅证明列出的基线文件，不是全宿主审计。

## 下一步建议

重点不再是猜匿名MQTT ClientId，而是找到GCU正式的Plugin/SDK注册与参数读写契约，再验证模式档案及应答语义。此次静态方法体无法正常解释，不能宣称已经接通；需要可读的客户端初始化实现或厂家接入说明补足证据。任何AppService/MQTT/SDK实际调用或启动都要先明确新范围，不扩大当前只读授权。
