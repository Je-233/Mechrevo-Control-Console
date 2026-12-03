# 真实三档切换：静态调用链与离线还原证据（2026-11-19）

目标是让电脑实际切换办公、游戏、狂飙。已核对既有文件，并经用户单独允许完成运行身份观察。本轮进一步只静态读取预安装包内托盘组件的 11 个指定方法及精确依赖的参数元数据，输入哈希与基线一致；未加载执行官方组件、连接通信端口、切档、修改系统设置、编译或改产品源码，也未提交推送。

## 已确认

| 项目 | 工程内证据 | 结论 |
| --- | --- | --- |
| 产品点击入口 | src/PerformanceTuner.App/MainWindow.xaml.cs 的 ModeCard_Click；MainViewModel.cs:49–68 | 只更新查看索引并刷新。 |
| 产品组合根 | MainViewModel.cs:35–43；HardwareContracts.cs:15–25 | 空存储与 Unavailable 保持；当前硬件契约没有纯切档请求。 |
| 模式事件处理 | ModeApplicationCoordinator.cs:184–206 | HandleModeChangedAsync 接收已经观察到的模式，不能把它当作官方切档发送入口。 |
| 历史连接结果 | .tools/official-read-investigation/passive-status-result-2026-11-16.json | 仅一次 CONNECT；connection_rejected，CONNACK=2，收到状态 0 条；未发送订阅、查询或切档。 |
| 应用层验证 | docs/official-server-validation-static-investigation-2026-11-16.md；gcu-control-chain-investigation-2026-11-16.md:66 | 应用入口未获得可靠指令流；通用 MQTT 库回调不能证明官方应用的接入规则。 |
| 第三方入口 | docs/gcu-plugin-entry-investigation-2026-11-16.md；gcu-control-chain-investigation-2026-11-16.md | 有 Plugin/SDK 类型线索，既有证据未确认可调用契约。 |

CONNACK=2 是历史记录中的客户端标识拒绝，不是本轮连接结果，也不能推断为密码错误。此前未核对的运行进程路径、对应磁盘版本/哈希及监听归属已由下节专项观察补充；当前实际模式仍没有可信读回。原始结果文件 SHA256：7974B6E8FD732E61FF4621F23F8AE2B92C4C5673CA418FFA3B37EE21E22EE617。

## 托盘客户端的静态切档线索

| 显示名称 | 发布主题 | 对象的 Action 属性 | 既有报告位置 |
| --- | --- | --- | --- |
| 办公 | Fan/Control | OPERATING_OFFICE_MODE | official-systray-read-protocol-2026-11-16.md:29 |
| 游戏 | Fan/Control | OPERATING_GAMING_MODE | 同报告:28 |
| 狂飙 | Fan/Control | OPERATING_TURBO_MODE | 同报告:30 |

同报告:32 记载的 topic、含 Action 的对象、retain=false 以及 Json.StringifyAsync → ASCII/GetBytes → MqttClient.Publish，本轮已补存指定方法的完整 IL。Json helper 调用单参数 JsonConvert.SerializeObject；这补齐静态序列化调用链，仍未捕获实际线上字节或验证服务接受性。

同报告:38–42 的字符串 0/1/2 只表示此托盘的办公/游戏/狂飙菜单状态解释，不是应发送的模式整数；狂飙还有 TurboModeSupport 能力门槛。:66–72 记载 Fan/Status、Tray/Status 的 OperatingMode 处理，以及连接后自动发布 GETSUPPORT、GETSTATUS 的副作用。普通“复用连接”不一定是被动接收。

此前只有报告中的点击方法记录；本轮已补存三个点击方法及四个发布相关方法的原始 IL，并新增四个 Json helper 方法。11 个方法均完整解码且分支目标有效；该核对不执行目标程序集，也不证明服务接受命令。

## 本轮补齐的静态调用与失败路径

- Json.StringifyAsync（06000180）的状态机通过 Task.Run 调用闭包；闭包 060001B7 仅取 value 并调用 JsonConvert.SerializeObject，没有显式 serializer settings。状态机 IL_0086–0089 的内部 catch 将结果置为 null；未执行 helper，也未核验全进程的默认 JSON 配置。
- PublishTopic（06000176）使用 AsyncVoidMethodBuilder，不向点击调用方返回可等待的执行结果。状态机仅在 client 非空且 IsConnected 时排队发布；发布闭包在调用 Publish 后 pop 丢弃返回值，并在 IL_0030–0031 捕获后直接离开。本函数没有硬件成功确认。
- 既有连接原始 IL:101–119 显示，Connect、Subscribe 调用后均 pop 丢弃返回值，随后设置 Connected=true 并触发事件。这个本地标志不能单独证明接入成功；不把它归因于当前 Dev 故障，Dev 本来就没有调用官方服务。
- 原始结果：[三档与发布 IL](../.tools/official-read-investigation/mode-publish-il-2026-11-19.txt)、[Json helper IL](../.tools/official-read-investigation/mode-serializer-il-2026-11-19.txt)、[范围与哈希核对](../.tools/official-read-investigation/mode-message-static-verification-2026-11-19.json)。输入组件 SHA256 为 7866EFFF1AEA9BF97E6A7385BEFD26A911871121B46EFBF0451EC9FD473831F2。
- 补读[托盘外部调用签名](../.tools/official-read-investigation/mode-client-call-signatures-2026-11-19.txt)及同包 [M2Mqtt.Net.dll 参数元数据](../.tools/official-read-investigation/mode-client-library-signature-2026-11-19.txt)：Connect 重载签名 2005050E0E0E0207，对应 string clientId、string username、string password、bool cleanSession、ushort keepAlivePeriod，返回 byte。结合既有 IL_0133/0134，可确认尾实参为 false、1；没有读取账号或密码值。
- 子代理只读核对旧探针：脚本:40–42 编码 MQTT 3.1.1、clean session=true、keep-alive 字段 60，无用户名/密码标志。与官方调用存在参数差异，但未证明哪项引发 CONNACK=2；托盘的实际 MQTT 协议版本也未由这两个重载签名确定，不据差异盲改字段重连。
- 静态读取未收集凭据或官方固定 ClientId，未重跑旧探针。现有材料仍未提供独立客户端的合法接入条件；不据此生成可发送适配器。

## 单纯切档尚缺的证据

1. 官方服务支持的独立客户端接入方式。运行进程路径、磁盘版本和监听归属已核对，但这不证明应用层接入规则、认证或命令接受性；不能复制固定官方客户端标识来试连。
2. 核对当前目标版本是否接受上述三档命令、服务拒绝/失败语义，以及本机狂飙支持情况。消息对象和序列化调用已有静态证据，尚无实际收发或执行结果；不能跨命名空间套用 JSON ModeN、M1/M2/M3 或界面索引。
3. 当前实际模式及切换后结果的可信读回，包括新鲜度、来源与变化顺序；本地 SelectedModeIndex 更新和 mode.applied 不能表示电脑切档成功。
4. 在用户“不进行宿主测试”的约束下，真实联调必须另行说明准确操作和影响后取得专项许可。当前未执行任何官方查询或切档写入。

本次只讨论官方模式切换，不扩大到偏移编辑、CPU 功耗、GPU 锁频、测算负载或推荐自动应用。偏移/档案同步原有 Task 6 门槛保持；并不把所有偏移字段的单位和 ProfileIndex 当作单纯切档的先决条件。

## 用户专项允许后的运行身份核对（已执行）

观察时间：2026-11-19 16:47:04（Asia/Shanghai）。用户在看到仅核对路径、版本和端口归属的范围后回复“好的”。本轮只执行该范围，没有重用历史连接授权。

| 进程 | 观察到的 PID | 对应路径的文件版本 | 路径 |
| --- | --- | --- | --- |
| GCUBridge.exe | 3580 | 1.0.1.10 | C:/Program Files/OEM/机械革命电竞控制台/UniwillService/GCUBridge.exe |
| GCUService.exe | 7344 | 1.0.2.70 | C:/Program Files/OEM/机械革命电竞控制台/UniwillService/MyControlCenter/GCUService.exe |
| SystrayComponent.exe | 13364 | 1.0.0.19 | C:/Program Files/WindowsApps/ControlCenter3_3.17.42.0_x64__qg9e98r30y5x0/Win32/SystrayComponent.exe |

- 13688 的 IPv4 0.0.0.0 和 IPv6 :: 两条监听记录均属于 PID 3580，归属同一 GCUBridge.exe；监听查询无错误。
- Bridge、Service 的 SHA256 分别与 server-static-verification-2026-11-16.json 中的既有样本一致；托盘 SHA256 与 official-systray-read-protocol-2026-11-16.md 的组件基线一致。具体哈希保存在原始观察文件中，不修改历史证据。
- 原始观察：[mode-runtime-identity-2026-11-19.json](../.tools/official-read-investigation/mode-runtime-identity-2026-11-19.json)。回读 SHA256：E2FCCFA0F7D259BC36E6FC43B891E664A41042B3137A7562DB466A432DACBCED。PID、监听和版本只描述此次观察，不当作以后仍在运行的保证。
- 未收集命令行/凭据或全机进程清单，未连接 13688、发送 MQTT/查询/控制帧、切换模式、改系统设置或官方文件；仅显式写入工程观察 JSON 和文档。

本轮补齐“已知样本对应路径的进程在运行，且 Bridge 拥有该端口”的证据。后续仍缺应用层合法接入方式、当前版本命令接受性与切换后新鲜状态确认；真实切档尚未接入，不宣称修复。本轮未构建或运行产品测试，232/232 仍是此前离线结果。

## 独立复核

只读子代理先复核既有托盘报告与元数据清单，本轮又独立复核新增原始 IL、输出哈希及 Connect 重载参数，未发现实质性错误。主线程已定点回读并核对证据哈希、读取器未改及文档链接。结论一致：静态命令线索可用于后续离线封装设计，当前证据不足以开放真实发送；连接、当前版本执行语义和新鲜状态确认是单纯切档的主要缺口。本轮仅复用成功的托盘元数据读取器，未重试失败的 Bridge 方法或服务连接；11/11 表示指定方法的静态解码核对，不是产品测试或硬件验收。

## GCUService 指定方法已离线恢复（2026-11-19 新增）

本节为新增结果，不覆盖既有原始失败证据。官方文件 GCUService.exe 大小 1,583,848 字节，SHA256 为 6D310D08F5BFE852C430A0562035591057950672BEFEFCB9FBF25CC8A8F18BCE。原始 UserSet_Mode1 头首字节为 B8，PEReader 不能把它当作合法方法头；这不是该程序集无实现的证明。

### 恢复方式与验证边界

- 模块初始化入口调用 token 06000007；其 745 字节 IL 中的反馈更新，可化简为 P[i] = C[i] XOR ((C[i-16] + 1035675673) mod 2^32)，仅适用于零基下标 i >= 16。两个 C 都取自原始密文。独立复核确认：指针递增时栈上仍保留旧地址，反馈读取刚写入的明文，故更新后的 key 等于旧密文加常量。
- 本样本代码区 RVA=8192、raw offset=1024、raw size=717312；指定方法均在该区前64字节之后。无需恢复初始 key，不实现完整解密器，不输出完整解密程序集。
- 共恢复17个指定方法：原五个模式/风扇方法、六个接收与档案应用方法、六个档案映射/异步与控制器方法。只对内存字节作补丁，再交给既有 PEReader/IL 解码器；原始官方文件不修改。三组 IL 均完整解码，STATIC_DECODE_FAILURES=0，所有分支目标均为有效指令边界。
- 恢复模块的10/10独立合成样本回归，以及全部17方法的重新恢复/逐字节比对，记录于 [本轮 verification.json](../.tools/official-read-investigation/gcu-offline-recovery-2026-11-19/verification.json)。这些离线检查不属于产品回归或硬件验收；此前232/232结果没有在本轮重跑。

### 已补齐的服务内调用链

1. App.Recieve 在 IL_0160 比较 Fan/Control，IL_016A 跳到 IL_0266，调用 MyFanCtrl.get_Instance().Receive(data)。控制器将数据委派给 m_Manager.Receive。该虚调用仍由运行时选择的具体管理器实现处理。
2. 本轮恢复的 RamFan1p5.Receive 异步状态机以 UTF-8 解码 JSON，读取 Action；其游戏、办公、狂飙字符串分别跳到 IL_04B3、IL_08EA、IL_0D21。其 IL_08BB、IL_0CF2、IL_1129 路径分别使用当前 GamingProfileIndex、OfficeProfileIndex 或 TurboProfileIndex，再经 TransferToName 生成内部档案标签。另有针对 ProfileIndex 的动态比较/转换，游戏分支包含转换值大于−1的条件；本轮不把字段缺失、null和负值视为等价，也未据此确认完整的外部输入契约。
3. TransferToName 将索引0至4分别映射为以下表格中的 P1至P5。随后 SetOperatingModeProfileIndexThread 的异步状态机受空参数退出和忙状态门控约束；忙时覆盖 LastCommand3 并返回，后续处理最后保留的命令，不能推断请求会立即、逐条执行。实际处理时调用 SetOperatingModeProfileIndex，后者保存所选档案索引并调用对应 UserSet_Mode 方法。发送端不需要假装自己已完成硬件切换；异步入口旁的 UpdateStatusToClient 也不能单独当作完成确认。

| 高层 Action | 内部档案标签 | 虚调用 | 本实现的 OperatingMode 赋值 |
| --- | --- | --- | --- |
| OPERATING_OFFICE_MODE | M2P1–M2P5 | UserSet_Mode2 | 0 |
| OPERATING_GAMING_MODE | M1P1–M1P5 | UserSet_Mode1 | m_nAppType==3 时为2，否则为1 |
| OPERATING_TURBO_MODE | M3P1–M3P5 | UserSet_Mode3 | 2 |

因此，Mode1/2/3 的方法名、上述内部值、托盘菜单的0/1/2与界面查看索引不是可直接互换的编号。TransferToName 的未知输入还保留默认 M1P1；本报告不将这一内部回退当作可用于外部输入的校验规则。

### 真实切档并不只写一个模式值

UserSet_Mode1/2/3 依次更新 m_Option.OperatingMode、RefreshCurrentProfile、SetUserProfile、WriteMainOptionToJson 和 NvramVariable.SetFwVars。SetUserProfile 先调用 SetFanMode，随后按能力和档案条件调整风扇表、CPU PL1/PL2/PL4、电压/温度项、GPU频率/显存偏移、TGP、Dynamic Boost、Whisper Mode，以及内存设置等；这些是方法中的分支调用，不代表每次切档全部执行，也不代表本机支持每个项目。

RamFan1p5.SetFanMode 向 MyEcCtrl.Write 传入地址1873（0x751）：参数1、0、2在 FanBoostEnable!=1 时分别传值0x00、0xA0、0x10；增强分支先构建 BitArray 并设索引6，再把 ConvertToByte 返回值传给 Write。ConvertToByte 未在本轮恢复，因此不把增强分支的最终数值当成已验证常量。GetFanMode 从同一地址读取低字节，调用 GetBitFromByte(...,4/7)；以两个 helper 返回整数 r4/r7 为条件，(0,1)返回1、(1,0)返回2，其余组合返回0。helper 未恢复，不能据此建立通用硬件位定义或直接把 setter/getter 编号互换。

这些底层路径只用于理解完整服务行为；本轮没有调用 EC、NVRAM 或驱动，也未复制这些写入到产品中。接入优先复用官方服务的高层切档流程，保留现有平台判断和档案处理。

### 尚未证明、未执行

- 此次恢复的是 RamFan1p5 分支；此机当前 m_Manager 的实际类型及 m_nAppType 含义尚未确认，不能把该分支常量套用到 RamFan1p5_NV 或其它平台。
- Bridge 的独立客户端接入规则仍未确认；不读取认证值、不复用官方固定 ClientId，也不把历史 CONNACK=2 归因于某个未经证实的原因。本轮没有连接端口或发送任何查询/切档消息。
- 状态消息的 OperatingMode 可能来自缓存/不同编号域，尚未证明其与实际硬件模式的可信对应。真实切档必须有适配器接入和切后读回验收，不能以 MQTT 发布返回、界面选中或某个内部方法名代替。
- 产品仍使用不可用适配器，当前 Dev 的三档点击仍只切换查看；未改产品源码、未启动官方代码/产品GUI、未做宿主/硬件测试，未提交推送。

本轮原始区域、三个完整IL文件、精确标签、恢复模块和可复现入口均在 [.tools/official-read-investigation/gcu-offline-recovery-2026-11-19/](../.tools/official-read-investigation/gcu-offline-recovery-2026-11-19/)。disk-mode1-diagnostic.json 与 initializer-il.txt 保留原始记录。
