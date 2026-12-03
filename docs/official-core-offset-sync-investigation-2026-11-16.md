# 官方显卡核心偏移双向同步：只读调查

日期：2026-11-16。状态：用户已确认期望行为，已选择官方服务接口路线，具体设计已批准、实施计划待执行；未实现偏移读取、保存或监听，不表示真实控制可用。

## 新确认需求

- 打开增强版，读取官方办公/游戏/狂飙各自当前选用档案中的显卡核心偏移，不统一覆盖为0。
- 在增强版编辑对应档位，自动同步官方；活动档位与官方直接修改一样立即生效，官方保存对应档位设置。
- 官方修改时增强版更新显示；三档独立，不能为修改非活动档位而强切模式。
- 测算轮内偏移固定；外部改变本轮状态不能悄悄替换请求或强写抢回。
- 该需求更新此前“所有偏移只是本地内存草案、每档默认0”的产品目标；目前源码仍为原草案实现。

## 当前证据

官方目录：`C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter`。

`UserPofiles`（官方实际拼写）含每组5个ModeN_ProfileM.json。以下文件JSON成功解析，字段为GPU.CoreClockOffset；GPU.MemoryClockOffset也是独立字段，本需求不修改显存偏移。

| 文件 | Activated | 核心偏移保存值 | 显存偏移保存值 | SHA256 |
| --- | --- | --- | --- | --- |
| Mode1_Profile1.json | true | 100 | 410 | 85F94286E2F3D4A2862DB11E9AC74282062D046C31E5E0B6BAF6388129D17D84 |
| Mode2_Profile1.json | true | 70 | 350 | F2260DB90223C94B13FB63E9FE7D4C61BA15409AFDD749A568FD0EB15D25AA0D |
| Mode3_Profile1.json | true | 150 | 650 | B2AFA19BE4C2ADCA760519FDDAD7C8DA72FD861A1411ED44ED1DC47789F00D09 |

这三个数值只能标为命名档案保存值；字段单位、三组与办公/游戏/狂飙的对应、实际活动档案及生效值未核实，不能按文件名顺序自动映射。其余12个档案Activated=false、上述两个偏移字段均为0，但不能据此猜官方当前选择。

MainOption.json长414字节，全部为零，SHA256 E77BB87374BD3A9B3CCDF932D260091A3FFEB1D1AD9D236B54F0F6797585EBD7；不是可用JSON，不修复或写回。

使用.NET系统PEReader/MetadataReader只读取GCUService.exe的元数据和方法体，不加载目标程序集执行：
- MyControlCenter.MyFan.GPU存在CoreClockOffset、MemoryClockOffset字段。
- 匿名状态类型含GamingProfileIndex、OfficeProfileIndex、TurboProfileIndex、GPU_CoreClockOffset、GPU_CoreClockOffsetMaximum/Minimum；名称只证明有字段，不证明已获取运行时能力。
- MyControlCenter.MyFan.MyFanManager_RamFan1p5含UpdateStatusToClient(autosave,cpuusage,cputemp,updateOperationMode)、UserSet_Mode_Detail(data)、LoadProfileAll()、WriteProfileToJson(profile)、SetUserProfile(mode)、SetOperatingModeProfileIndex等方法名。
- MyControlCenter.App.M_MQTTService_ClientMessage(topic,e)及ClientMessage1(topic,e)方法体header无效；UserSet_Mode_Detail、LoadProfileAll、WriteProfileToJson同样不能解释为正常IL。部分可取得body的字节也非可信正常IL，不反汇编推测参数、不执行解壳或盲调用。
- GCUService/GCUBridge中Fan/Control、Fan/Status与MQTT名称仍只是静态线索，不构成确认消息格式、认证、完成应答或并发控制证据。

只读窗口检查发现官方窗口已打开但最小化，接口无法读取其当前页面。本轮未激活、点击、切档、编辑或启动官方程序。

## 已选择接入方式（2026-11-16更新）

1. 用户已选择：复用官方服务/桥接的设置与通知接口，由官方处理保存和当前档生效。需先核实完整协议、选用档案、单位、范围、读回及并发；不能凭元数据名称上线。
2. 不推荐：自动操作官方窗口。依赖窗口可见及布局，难以稳定满足后台同步与非活动档位保存，仍可能带来硬件写入副作用。
3. 不采用：直接改官方JSON。违反不写官方目录约束，且文件、服务内存、UI与GPU状态可能不一致。

## 最小实现边界提议（未批准实施）

- 复用MainViewModel三模式容器及OnUi；偏移独立表达未知/已读取/编辑中/等待确认/保存失败，收到官方通知不反向触发回写循环。
- 自动提交仅在完整合法输入并结束编辑后进行，不逐字符写硬件；时机在设计阶段确认。
- 保存非活动档位不切档；活动档位区分官方保存确认与实际生效确认，超时/部分成功不假成功或盲目回滚。
- ScanRequest.CoreOffsetMHz仍不可变；测算前核对已确认值，期间锁编辑，活动模式外部偏移变化中止并走现有冲突保护。
- 当前真实偏移与历史推荐偏移不符时，不重应用旧偏移覆盖新设置；旧报告保留历史用途。启用意图调整须与现有协调器串行及持久化边界一致，不能借撤销恢复旧值。
- 单独的窄偏移读/存/通知契约，不复用临时写整组CPU/GPU目标的接口冒充官方保存。

## 权限及未执行项

仅工作目录内文档写入，官方目录只读；未修改src/tests、依赖、官方文件、注册表或硬件，不运行构建/测试/压力负载/安装器，不提交推送。109离线测试仍未运行。

用户确认的是最终产品行为，不是本轮宿主联调许可。以后真实接口验证前须说明具体动作；官方自己保存设置可能写C盘官方数据，这与当前直接文件写入限制不同，但也不能在本轮静态调查中擅自触发。

后续设计：docs/superpowers/specs/2026-11-16-official-core-offset-sync-design.md（待用户确认）。调查证据不变，路线同意不是硬件调用/联调许可。


2026-11-16更新：用户已批准同步设计细则，计划已写于docs/superpowers/plans/2026-11-16-official-core-offset-sync-plan.md。协议证据/未验证项不变，真实适配器/运行联调未获本轮许可。

## 再次只读核实结果（2026-11-16，UI确认后）

- 15个档案重新解析，100/70/150核心偏移与410/350/650显存偏移保存值未变，三个档案CPU PL1/PL2均80但Enabled=false，不是实测或当前已启用限制。GPU保存字段未发现明确锁定目标频率字段，CoreClockOffset不是锁频。MainOption仍414字节全零；不修复。快照见docs/official-read-snapshot-2026-11-16.json。
- 从现有预安装UWP 3.17.42.0包仅内存读取托盘组件，正常IL证实客户端状态字符串0/1/2解释为办公/游戏/狂飙；这是托盘状态命名空间，仍不能映射JSON Mode1/2/3。详见docs/official-systray-read-protocol-2026-11-16.md。
- 托盘静态通信指向localhost:13688，订阅Fan/Status及Tray/Status等；接收链读取OperatingMode。模式切换使用Fan/Control及名称命令。连接后还发布GETSTATUS/GETSUPPORT，不能直接复用官方连接初始化当作被动读取。认证只记录存在，不保存值。
- 已安装ControlCenter3包版本3.17.42.0，托盘磁盘组件长度/哈希与预安装组件一致；不证明正在运行的服务/进程一致。当前模式、各档选用档案、偏移单位/范围和实际生效值、数据新鲜度及完整读回仍Unknown。
- 本轮未连接broker、未发布任何消息、未启动或操作官方程序/服务、未切模式/写官方文件/硬件。src/tests共34文件前后哈希相同；124测试仍未运行。本轮证据不实现真实同步，三个Unavailable适配器及null store保留。后续动态状态订阅须单独说明并授权，不借GETSTATUS名字推定无副作用。


## 后续一次被动状态连接（2026-11-16）

用户另行授权后，临时标准库探针一次连接localhost对应127.0.0.1:13688，CONNACK返回2，未获接受；实际仅发CONNECT，未订阅、查询或写入，未收状态，连接关闭且未重试。此前静态判断保留历史，不当实时验证。返回2按标准是ClientId拒绝，不能推定认证失败；此次随机标识含下划线这一可选字符可能相关，根因未验证。本次34源码/15档案哈希不变。详见`official-passive-status-probe-2026-11-16.md`；真实偏移同步、三档映射和硬件仍不可用。


## 拒绝后的ClientId静态核对（2026-11-16）

官方托盘限定生成链为固定前缀＋常量10，总12字节且同样含下划线；只记录聚合形状，凭据不读。所以上次标识拒绝不能简单归因下划线，尚未证明服务端固定格式/身份校验原因；未重连、未复制官方标识，未加载目标。详见`official-clientid-static-investigation-2026-11-16.md`。产品34源码未变，测试/编译未运行，偏移实时读取与同步仍不可用。


## 服务端验证静态调查（2026-11-16）

Bridge磁盘元数据明确引用MQTTnet2.8.5.0，独立库的ValidateConnection可正常解析，仅返回应用ConnectionValidator设置的ReturnCode，未展示本机拒绝条件。Bridge五个关联方法共3次body错误/2次IL解码失败，无法确认注册与验证分支；不解壳、不猜凭据、不试连。详见`official-server-validation-static-investigation-2026-11-16.md`。本次34源码未变，124测试未运行，生产Unavailable与同步缺口不变。


## GCU职责与插件候选（2026-11-16）

转向GCU整体架构调查：Bridge含Windows服务、MQTT服务器和_PluginClient，Service含WPF App、PluginInfo、BridgeType.SDK以及Recieve/ServiceRecieve候选；未证明可用插件契约，八个新入口均未正常解码。GPU后端明确有GPUInfoDLL的SetNVCoreFreqOffset/SetNVMemFreqOffset原生导入声明，未执行，不将偏移当锁频、硬件调用当官方保存。安装文本只安装GCUBridge；详见`gcu-control-chain-investigation-2026-11-16.md`。本轮产品34源码、15档案哈希不变，测试/编译/连接未运行，UI不改。


## GCU插件候选补查（2026-11-16）

UWP包主EXE/DLL均无CLR元数据，现有IL方法解析不能使用；已安装对应文件哈希一致。DefaultTool虽有桥接/插件命名结构，但一个明确SetClient初始化方法也未正常解码，未证明SDK示例/注册规则。详见`gcu-plugin-entry-investigation-2026-11-16.md`与`gcu-defaulttool-plugin-investigation-2026-11-16.md`。未重连/执行目标/硬件、产品源码和15档案不改，停止重复同类失败；偏移实时读取/双向同步仍未实现。
