# GCU 本机分支、服务接入与模式读回（2026-11-19）

## 当前结果

编号更正：此前主线程把办公与游戏的标签解释反了。直接官方调用链显示OPERATING_OFFICE_MODE选择OfficeProfileIndex并调用UserSet_Mode2，该方法设置OperatingMode=0、传SetUserProfile(0)，再原样传SetFanMode(0)写EC0xA0。故服务0及此前EC0xA0都对应办公档；硬件getter值1也应解释为Office。原始读值没有改变，已纠正下面的文字结论；证据见查询目录mode-label-correction.json。

- 本机实时EC支持位=1、项目号16，与Registry64 CustomizeTarget=17结合，依官方构造选择表对应RamFan1p5；注册表ProjectID=16、RamFan1p5Support=1与实时值一致，未直接检查运行进程的管理器堆对象。
- 当前 GCUBridge PID3580、GCUService PID7344 的运行路径与已核官方文件一致。13688 的 ::/0.0.0.0 两个监听均归属3580。提升核对已成功，之前CIM权限失败/自动审批服务502保留为历史。
- 用户关闭官方主窗口后，仅剩GCUService7344、SystrayComponent13364、OSDTpDetect8736三个现有客户端。20:21查询前核对路径、哈希及ClientId并选出不冲突的已登记身份；20:22查询后原三客户端PID及端点保持不变，没有额外已建立连接。
- 已完成单次GCU认证状态查询：CONNACK=0，GETSTATUS的QoS2握手完成，收到非retained状态OperatingMode=0（Office办公档）、FanBoostEnable=false，与此前EC0x751=0xA0的固件风扇模式一致。查询后已断开；产品适配器未改，Dev自动真实切档尚未实现。

## 分支证据

MyFanCtrl构造按EC支持位、EC项目号是否Commercial及CustomizeTarget选择管理器；BridgeType不改变最终选择。支持=true、项目号16（非Commercial）、定制号17（非42）时选RamFan1p5。

新增七方法证明ProjectID的官方写入链来自EC getter；RefreshItemSupportReg把IsSuportRamFan1p5结果转成0/1并写入ItemSupport/RamFan1p5Support。主线程已独立复算七方法区域，与固定哈希官方源的2975字节一致。这证明来源与选择逻辑，不等于当前堆内类型或实时EC采样。

证据：../.tools/official-read-investigation/gcu-runtime-branch-2026-11-19/README.md及branch-methods-il.txt、followup-methods-il.txt。

## 服务鉴权

LocalHostNetwork要求ClientId存在于c_u、Username与映射一致，再核对u_psw。身份不符返回2，密码不符返回4。匿名自建ID不能通过；改cleanSession/keepalive不能解决登记条件。

四类各20组和六组固定身份由官方预生成，不能仅凭编号数量声称可自由领取。当前未找到正式独立客户端登记入口。用户已批准从官方组件文件读取ClientId、Username、Password，仅在工具执行进程内存使用，不扫描运行进程内存、不转储，实际值不显示、不保存、不交子代理。前一阶段仅比较四个组件的ClientId，确认DefaultTool与GCUService相同，与OSD、托盘不同，因此未使用该冲突身份。用户关闭主窗口后，主线程核对三个剩余客户端并选择与它们均不同的已登记身份，仅在工具进程内存读取该条ClientId、Username和Password，完成一次获准查询；实际值未显示、落盘或交子代理。

证据：../.tools/official-read-investigation/gcu-bridge-access-2026-11-19/findings.md。

## 档位来源

最小状态查询是Fan/Control上的{"Action":"GETSTATUS"}，QoS2、retain=false。四个已核RamFan1p5系分支初始化完成后发布已有内存状态，GETSTATUS不触发EC读回；公共接收日志可能写盘。

OperatingMode getter06001378只读取内存字段040017E2。Fan/Status或Tray/Status只能记为ServiceReportedMode；即使是查询后新收到的消息，也不能当成独立硬件模式采样。此前仅靠该状态路径时硬件值未知；本轮随后通过下述独立驱动读取取得固件模式。

证据：../.tools/official-read-investigation/gcu-status-readback-2026-11-19/report.md。

## 验证与边界

主线程已重新只读官方源并复算16个Bridge、11个选型、13个状态及7个跟进方法区域；分组可能与历史方法重叠，不累计宣称全新方法数。Bridge12项证据检查及状态13方法完整解码为离线检查，不是硬件验收。

本轮已执行获准的只读注册表、进程身份、端口归属、三个固定EC地址读取，以及一次GCU认证连接、状态订阅和GETSTATUS发布。没有切档、官方程序集执行、GUI自动操作、重装工具或提交推送；查询后原三个客户端端点保持不变。历史232项产品回归与23项查询辅助函数内存用例未在本次查询阶段重跑。详细观察保存在同名verification.json。

用户已关闭官方主窗口；主线程完成身份占用核对和已获准的单次查询，函数返回后连接已关闭。服务缓存报告与较早取得的独立固件风扇模式一致，并非同一时刻的两次硬件读回。完整CPU/GPU配置未逐项核对；工程src、tests及生产Unavailable适配器/空存储保持未改。

## 已执行的独立硬件读取（北京时间2026-11-19 19:16:02）

主线程在逐字节核对11个叶链方法（837字节）后，获准用系统kernel32接口打开已有\.ACPIDriver，仅发送官方读取IOCTL 0x9C40A488，依次查询0x78E、0x740、0x751。设备接口需要读写句柄权限；本轮没有发送写设置IOCTL，没有执行会写注册表/日志的官方构造，也没有安装或启动驱动。自有Python调用使用-I -B，不生成模块缓存。

三个调用均返回成功、bytesReturned=4、win32Error=0，最终CloseHandle成功。原始读值分别108/16/160（0x6C/0x10/0xA0）。支持位为1、项目号为16，加当前CustomizeTarget=17，按构造表对应RamFan1p5；未直接检查服务堆对象。

模式解释依据官方setter输出与getter位提取，而非混用OperatingMode编号：bit4/bit7为00=Game、01=Office、10=Turbo；11及调用失败均为Unknown。本次0xA0为01，因此实际固件风扇模式为Office（办公档）。这不表示已逐项验证CPU/GPU功耗参数或完成Dev切档实现。

重要纠正：旧ClientConnection固定后缀10来自SystrayComponent.exe，虽然类型命名含UWP_Refactor；托盘最近一次检查仍在线，不能据主界面是否打开就认定该身份空闲。身份读取与查询已获准，但仍须核实全部现有连接的占用，不盲占固定ID。

证据：同名verification.json中的hardwareReadback原始返回、branch输入和mode解码；限定原始IL见../.tools/official-read-investigation/gcu-status-readback-2026-11-19/hardware-il.txt；身份补查见../.tools/official-read-investigation/gcu-bridge-access-2026-11-19/plugin-id-allocation-findings.md。

## 已登记身份比较与连接门禁（2026-11-19）

主线程在北京时间19:56核对固定哈希官方文件，仅在工具进程内存比较四个ClientId，输出和落盘均只有布尔结论。Service与OSD的静态构造链已补齐，OSD常量2不参与ClientId拼接；实际认证值未交给执行静态分析的子代理。

北京时间19:58曾发现官方主界面也连接Bridge；其身份无法从现有静态链确定，当时在选择查询身份、读取用户名密码或创建socket之前停止。该历史门禁未建立MQTT连接、订阅或发布GETSTATUS。随后用户关闭主窗口，20:21重新核对通过并完成下述单次查询。

单次查询辅助函数MqttStatus.ps1及纯内存用例已由主线程独立审阅并重跑，23/23通过；这仅验证字节、握手解析和白名单输出，不是网络或服务验收。函数只连接127.0.0.1:13688，订阅Fan/Status后发送一次GETSTATUS，总时限25秒，不重连、不切档；即使返回非retained状态，仍只能记为服务缓存报告。

脱敏证据：../.tools/official-read-investigation/gcu-auth-status-2026-11-19/main-thread-review.json、session-gate.json及README.md；静态身份定位与独立核对见../.tools/official-read-investigation/gcu-bridge-access-2026-11-19/active-client-verification.json。

## 已完成的单次服务查询（北京时间2026-11-19 20:21:35）

连接前重新核对监听归属及全部三个客户端的进程路径、官方源SHA256和ClientId构造，且在读取查询凭据前再次核对会话端点未变。从Bridge六组固定映射中选择第一条与三者均不同的已登记身份，只进行一次连接，不试号或重连。DefaultTool/Service的共用身份未被使用。

CONNECT返回合法CONNACK=0；Fan/Status的QoS0订阅成功后，发布一次Fan/Control、{"Action":"GETSTATUS"}，完成QoS2的PUBREC/PUBREL/PUBCOMP交换。20:21:35.597收到非retained状态：OperatingMode=0，FanBoostEnable=false。按已恢复的官方调用链，0=Office、1=Game、2=Turbo；固件getter编号另为0=Game、1=Office、2=Turbo，不能直接套用。

函数返回时关闭socket，20:22:13复查仅存原GCUService7344（端口62129）、OSDTpDetect8736（64284）、SystrayComponent13364（56408）三连接，PID、路径和端点与查询前一致，监听仍属Bridge3580。该证据支持查询未替换这些现有连接；本轮未发送切档/写设置消息。

GETSTATUS发布的是服务已有缓存；即使本帧retain=false，也没有请求关联号或新的EC采样保证。服务报告办公档与19:16独立固件风扇读回一致，本次未重复硬件读取，也不表示Dev切档已实现。

证据：../.tools/official-read-investigation/gcu-auth-status-2026-11-19/session-gate-after-close.json（连接前核对）、query-result.json（白名单状态及单次尝试）、post-query-connections.json（查询后连接复查）。认证实值仅在工具进程内存中使用，不保存、不显示、不交子代理；内联执行命令未另存为runner脚本。
