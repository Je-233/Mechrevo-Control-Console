# 无需官方控制台界面的 CPU 功耗控制调查

最新实施：[离线档案比较与恢复模拟](../.tools/gcu-pl1-control/README.md)已按候选设计建立，仍没有真实设置/固件/持续连接适配或新实机验收；实施范围见[计划](superpowers/plans/2026-12-04-gcu-pl1-offline.md)。

随后已补[持续协议与证据的离线适配](superpowers/plans/2026-12-04-gcu-session-evidence.md)，使用内存Transport处理真实MQTT字节、保存工程内运行证据并验证取消。尚未连接真实socket、读取当前官方档案或固件；现场执行仍按[范围草案](gcu-pl1-field-package-scope-2026-12-04.md)另定。

后续进展：用户同意后，已完成[独立只读状态入口](../.tools/gcu-readonly-state/README.md)、59项离线验证及一次无官方窗口的真实GETSTATUS；仅取得服务缓存，固件未采集。随后完成[后台PL1设置与恢复候选方案](superpowers/specs/2026-12-04-gcu-pl1-control-recovery-design.md)，仍未实现或运行写入工具。新归档复核补齐两项参数校正（含无平台分支的AMD关系）、Name决定保存路径、GETSTATUS字段来源及完整内存不可观测边界。下一步先离线补三个只读字段和全档差异检查。下文保留最初调查时点的结论与后续步骤，不代表这些步骤都仍未开始；整档保存和正式原子控制权缺口仍未解决。

2026-12-04。用户要求滑过滑块仅用于当前测试，后续调节不打开或跳转官方控制台。本轮只梳理已有源码、归档和验收记录，没有构建、运行产品、连接服务、读取当前硬件或发出设置请求。本文是调查结论与候选步骤，不是已经实现或获准实机执行的方案。

## 结论

优先调查通过现有 GCU 后台服务设置、通过独立固件读取确认的路线。它不要求操作官方窗口，但仍依赖官方后台组件与驱动。当前已有相关通信与读取基础，尚不能把它称为可直接替换 UIA 的完整控制接口。

直接写驱动作为备选。已有静态地址和参数布局，但缺少与官方服务共同使用时的控制权、同步与恢复证据。窗口自动操作只保留为已完成测试的历史，不接入产品。

| 路线 | 已有依据 | 主要缺口 | 本轮判断 |
| --- | --- | --- | --- |
| 增强程序向 GCU 后台发请求，独立读固件确认 | 已有认证状态查询和 Dev 切档通信范式；服务对PL字段分别处理；产品已有独立固件读回 | 单项请求的完整验证、当前档案关联、控制权、整档保存副作用及写入/保存确认 | 优先补齐这些条件 |
| 增强程序直接调用官方驱动写 PL | 已定位单地址写入参数及固件字段 | 绕过服务后状态同步、外部改动处理与可靠恢复未验证 | 暂不作为首个实现 |

## 现有产品可复用什么

- [GamePlFirmware.Read](../src/PerformanceTuner.CpuControl.Windows/GamePlFirmware.cs)第13–71行独立核对 Windows x64、管理员身份、驱动文件及设备，然后读取三个固定设置字段，检查返回长度和范围，最终关闭句柄。它不依赖官方窗口。读到的是固件设置字段，不是持续实测功耗。
- [控制助手工程](../src/PerformanceTuner.CpuControl.Windows/PerformanceTuner.CpuControl.Windows.csproj)明确链接既有 `EcPlNative.cs`。实际读取入口只允许三个地址，使用官方 ACPIDriver 的读取请求；同名WMI探针里的禁用替身不是产品实现。
- [GamePl1Control.RunAsync](../src/PerformanceTuner.Core/GamePl1Control.cs)保留了写前基线、一次写入、有限时间只读确认、取消后收尾、恢复前冲突核对及逐阶段记录。这些行为可作为新路径的要求，但当前实现仍依赖 `GamePlWindowState`，不能凭空填一个窗口身份复用成功判断。
- 共同运行编号、原件保存、失败保持、恢复未确认时阻止后续操作等现有行为，应继续保留。[CpuGpuMeasurement.RecoveryConfirmed](../src/PerformanceTuner.Core/CpuGpuMeasurement.cs)第87–97行和[CpuRecoveryReview](../src/PerformanceTuner.Core/CpuRecoveryReview.cs)第18–52行都明确检查页面与固件，新路径必须提供自己可核实的状态证据，旧记录按原规则解释。

当前设置入口仍是 [OfficialGamePl1Window.SetPl1](../src/PerformanceTuner.CpuControl.Windows/OfficialGamePl1Window.cs)第37–72行的 UIA RangeValue。即使替换这里，[GamePl1AppStage](../src/PerformanceTuner.CpuControl.Windows/GamePl1AppStage.cs)第25行的启动前页面核对和恢复/历史判据也依赖窗口。因此改动不止更换 setter。

正式 [IHardwareSession](../src/PerformanceTuner.Core/HardwareContracts.cs)第17–29行要求在真实写入边界核对控制权与预期状态；当前生产实现仍是第78–88行的 `UnavailableHardwareSession`。本地锁和写前、写后各查询一次不等于服务端原子比较。后续单次诊断成功也不能自动开放正式扫描或推荐。

## 服务路线需要闭合的证据

现有资料支持候选链 `增强程序 → 127.0.0.1:13688 MQTT → Fan/Control → App::Recieve → RamFan1p5 接收器 → UserSet_Mode_Detail → CPU PL setter → 官方驱动`。既有客户端发布使用QoS2、retain=false；握手完成只能证明协议过程，不能证明硬件改变。服务协议与身份的历史入口见[Dev切档说明](dev-gcu-mode-switch-2026-11-19.md)和[GCU接入记录](gcu-live-access-2026-11-19.md)。这些旧时点记录不能证明今天仍可用，本轮也没有读取认证值或连接服务。

子代理定位后，主代理直接只读核对[Old.zip](../Archive/Old-20261201/Old.zip)中的已恢复IL原件，补齐了部分早期CPU报告未覆盖的正常收尾路径。

- 服务接收动作文本为 `SET_OPERATING_MODE_DETAIL`。官方UI的PL请求四字段 `Action/PL1/PL2/PL4`均为字符串，见[既有类型核对](cpu-first-measurement-readiness-2026-11-22.md)第246行。服务对三项分别判空并分别写setter，因此省略其他PL字段、只提供PL1有静态依据，但完整单项消息尚未运行验证。带齐三项会分别处理三项，不能等同于“只有PL1 setter被调用”。
- `UserSet_Mode_Detail`正常尾部调用 `RefreshCurrentProfile(OperatingMode,true)`，后者调用 `CheckInvalidParameter`和 `WriteProfileToJson`。保存函数设 `Activated=true`并序列化整档、调用 `File.WriteAllText`，异常仅记日志。**已证实存在保存尝试，未证明保存成功。** 服务内存中PL1大于PL2时还会把PL2提高到PL1；本次75/80与80/80不触发此项大小关系修正，但其他设置和保存影响仍需核对。
- 通过同一服务动作恢复PL1，也会走整档保存尝试。独立固件三值恢复不能单独证明官方档案完整恢复。官方档案路径在C盘的 `UserPofiles`，见[档案关联记录](official-offset-profile-correlation-2026-11-17.md)第18行；这也是后续设计须面对的实际工程外写入边界。本轮只读归档，没有触发该写入。
- WCF的 `SendToServer(topic,data)`仍进入同一接收器，没有因此获得目标非活动档案、预期状态原子比较或硬件成功回执；当前端点可用性未核实。因此不把换通信方式当成已经解决控制语义。
- 现成 `MqttMode.ps1`、`Preflight.ps1`在ZIP成员 `Old/.tools/ui-check/gcu-mode-switch/`，当前主工程对应目录不存在。它们可供复用协议和身份核对，不是现成PL写入客户端。本轮未恢复文件。既有身份流程要求官方主窗口关闭、核对现有客户端，使用不冲突的已登记身份，认证值仅从固定官方文件读入进程内存；没有已证的独立第三方登记入口。

归档定位清单如下，行号属于ZIP内部成员。

| ZIP成员 | 关键行号与内容 |
| --- | --- |
| `Old/.tools/ui-check/gcu-mode-switch/README.md` | 5–14，入口、协议、前置检查与身份限制 |
| `Old/.tools/official-read-investigation/gcu-offset-access-2026-11-19/service-profile-route-findings.txt` | 58、68，Action分支及UserSet_Mode_Detail调用 |
| 同目录 `offset-il.txt` | 118/123、199/205、359/365、519/525，各PL判空与setter；4436–4441，正常尾部刷新；4466–4474，整档保存；4492–4508，PL关系修正 |
| `Old/.tools/official-read-investigation/gcu-offline-recovery-2026-11-19/mode-dispatch-il.txt` | 386–394，校正及按true参数保存当前档案 |
| `Old/.tools/official-read-investigation/gcu-offset-access-2026-11-19/profile-channel-il.txt` | 25–40，WCF仍转入App::Recieve |

1. 对已经定位的Action文本和PL字段建立离线契约用例，验证单项请求与接收器分支一致，再考虑现场验证。不能直接把界面内部枚举数字9作为线上的请求值；现有静态字段证据也不是一次实际发布/收件记录。
2. 在无窗口情况下取得当前模式与 Profile 索引，并明确它们与当前设置的关系。[既有服务查询](official-offset-access-2026-11-20.md)记录过模式和三索引，但 `GETSTATUS` 是服务缓存，不是固件或保存成功应答。
3. 分开记录服务收到/处理请求、固件设置字段改变、官方档案是否保存。对已证的整档保存尝试及参数校正安排可核对的前后证据，不将恢复一个PL字段等同于整个档案恢复。
4. 用新的控制状态来源定义写前基线与恢复归属。只有当前模式、档案及相关设置仍属于本次操作，才恢复本轮保存的原值；发生外部改动或无法确认时保留失败证据。

## 直接驱动路线的已有依据和限制

[既有CPU PL调查](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/game-pl1-20261130/ui-auto/before-docs/investigation-README.md)第185–187行记录，官方写请求携带地址与数值两个Int32，发往 ACPIDriver；服务中的互斥是进程内 `Monitor.TryEnter`，未发现可供外部程序共同持有的控制权。服务未检查写调用返回状态，也没有该路径的写后读回。

[固件分析](../bios/analysis-2026-11-24.md)第13–25行把三个地址对应到8位APL1/APL2/APL4字段，支持参数映射；它不证明实际负载上限。直接写驱动没有已证的服务缓存/档案通知链，后续 `RefreshMode` 或 `SetPL124Tau` 又会写入三个PL字段。因此不能仅因单项地址已知，就认为直写能与服务稳定共存。

本轮引用的驱动绑定为[12月2日留存记录](../.tools/cpu-driver-identity-20261202/README.md)，不是本轮实时检查。12月4日[无负载验收](../.tools/pl1-pointer-check-20261204/README.md)证实的是官方页面请求后的设置读回及恢复，不是后台PL请求或直接驱动写入验收。

## 推荐的下一步

先从归档中恢复最少的只读通信基础，在离线数据上准备“不打开控制台的状态读取入口”，明确当前模式、Profile索引、服务缓存和独立固件设置各自的来源。准备实现和离线回归属于下一步，当前没有恢复脚本或新代码。

写入前需要另行确定两个实质问题，一是整档保存以及C盘官方档案修改的影响与恢复范围，二是服务缺少预期状态原子比较时能承诺的控制边界。现有正式会话的原子要求不放宽，也不把普通前后查询标为满足它。没有合适控制方案时，保持正式写入不可用。

上述条件明确后，才准备不弹官方窗口的单次无负载写入验证工具，保存服务状态、固件设置及会受影响的档案基线，再按新方案验证设置与恢复。沿用已有保护，不增加重写次数，不用直接编辑官方JSON或重套整档代替恢复。当前没有新实机运行。

## 本轮核验

主代理核对产品代码与真实工程引用，两名只读子代理分别检查服务通信和驱动/固件路线；主代理复核了上表所列归档关键IL。117项已跟踪源码及测试与本轮开始前的保护摘要一致。文档交付仅影响本报告和入口说明；没有产品改动、构建、测试、当前设备访问、服务连接、提交或推送。最终文件检查结果记录在交付回复中，旧验收不能代替后台写入验收。
