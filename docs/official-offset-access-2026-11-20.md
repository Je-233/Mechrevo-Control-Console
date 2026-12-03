# 官方核心偏移接入：一次只读 Probe 回包与接入缺口（2026-11-20）

用户在确认 Dev 三档实际切换正常后要求修复“参数偏移功能尚未接通”。最新授权的一次只读 Probe 已取得官方服务缓存回包，产品偏移仍未修复；本次仅同步文档，不新接线。

## 已授权的一次实际只读 Probe

根据用户最新“允许”，主线程已执行本次唯一一次只读 Probe，并回报退出 0。本侧只读取既有 [probe-result.json](../.tools/official-read-investigation/gcu-offset-access-2026-11-19/probe-result.json) 同步文档；退出码来源是主线程回报，结果文件本身未记录退出码。本次同步不再执行 Probe、测试、真实/宿主/服务查询。

许可范围为一次 GETSTATUS 及其前置核对：固定官方文件版本/哈希、13688 监听与已知客户端路径归属、Registry64 的 CustomizeTarget/AppType，以及固定官方 PE 中已登记且未冲突身份；认证只在内存使用。该次查询不发送设置或切档，不读取 EC、驱动状态或进程内存，不运行负载，不自动重试。主动输出限定在原探针目录；官方服务可能自行记录连接日志，不能据本次文档核对声称全宿主零写入。

| 证据字段 | 本次结果 |
|---|---|
| startedAt | 2026-11-20T00:14:23.40811+08:00 |
| finishedAt | 2026-11-20T00:14:25.6175185+08:00 |
| authenticated / queryAttempted / queryHandshakeCompleted | true / true / true |
| code | cached_status_received |
| OperatingMode | 原始数字 2；服务 Turbo（狂飙） |
| GamingProfileIndex / OfficeProfileIndex / TurboProfileIndex | 0 / 0 / 0 |
| GPU_CoreClockOffset | 150，仅本帧当前 Turbo/currentProfile |
| GPU_CoreClockOffsetMinimum / GPU_CoreClockOffsetMaximum | 0 / 200 |
| stateSource | official_service_cached_profile |
| hardwareVerified / writable | false / false |

服务编号映射为 0=Office、1=Gaming、2=Turbo，直接依据为 [Preflight.ps1 第97行](../.tools/ui-check/gcu-mode-switch/Preflight.ps1#L97)、[MqttMode.ps1 第98行](../.tools/ui-check/gcu-mode-switch/MqttMode.ps1#L98)，并由 [mode-label-correction.json 的 serviceOperatingMode](../.tools/official-read-investigation/gcu-auth-status-2026-11-19/mode-label-correction.json) 交叉核对。该 JSON 的历史拼写 Game 与 Dev 的 Gaming 对应同一服务编号 1。主线程已向用户更正此前“游戏”的口误；OperatingMode=2 等原始数字和原始文件保持不变。

三个 ProfileIndex 都为 0 只说明各自选择索引相同，不能推出三档偏移相同。150 只属于当前 Turbo 的 currentProfile，本帧没有办公/游戏各自的 GPU 偏移。stateSource、hardwareVerified 和 writable 仍按原证据保留：握手成功与缓存回包不构成磁盘保存、驱动实际生效、逐档完整读取或原子预期状态的确认。

## 已确认的根因

[MainViewModel.cs 第42行](../src/PerformanceTuner.App/MainViewModel.cs#L42) 仍为 _store=null，[第46行](../src/PerformanceTuner.App/MainViewModel.cs#L46) 仍组合 UnavailableOfficialOffsetSession；其 ReadAsync 返回 Unavailable，InitializeAsync 逐模式读取时产生 initialization.offset_failed。核心编辑器、同步协调器和保护机制已有离线实现，缺的是符合契约的真实官方适配器，以及生产组合所需的可信 Source / store。

[CanEditOffset 第114–116行](../src/PerformanceTuner.App/MainViewModel.cs#L114) 还要求 _store.Source、可编辑状态及现有恢复/运行门槛；[OffsetEditorPresentation.CanEdit 第121行](../src/PerformanceTuner.Core/PresentationState.cs#L121) 检查可用控件和同步阶段。[OffsetSyncCoordinator.ReadRequiredAsync 第534行](../src/PerformanceTuner.Core/OffsetSyncCoordinator.cs#L534) 会调用 [OfficialOffsetGuard.Validate 第99–114行](../src/PerformanceTuner.Core/OfficialOffsetContracts.cs#L99)，要求有效且属于目标模式的 Evidence、已知 ActualMode、IsFresh、ConcurrencyVerified、有效 SessionId/StateToken，以及包含偏移值的确认 MHz 范围。一次缓存回包不能补齐这些条件，不能仅替换一个类、伪造 fresh/session/token 或放宽 Guard 来开启编辑。

## 前阶段已确认的静态事实（本次未重新执行）

前阶段静态分析固定源为官方 GCUService.exe，SHA256 6D310D08F5BFE852C430A0562035591057950672BEFEFCB9FBF25CC8A8F18BCE。当时仅把文件当字节读取，不加载、执行程序集，不连接服务或读取进程内存；这段历史范围不覆盖上述已授权的一次服务查询。

复用已有恢复算法，限定恢复4个方法（全部成功解码，分支目标有效，STATIC_DECODE_FAILURES=0）：

| token | 方法 | IL字节 |
|---|---|---:|
| 0x0600139A | MyFanManager_RamFan1p5::UserSet_Mode_Detail | 14541 |
| 0x060013AA | MyFanManager_RamFan1p5::WriteProfileToJson | 90 |
| 0x060013AE | MyFanManager_RamFan1p5::CheckInvalidParameter | 133 |
| 0x0600086F | GpuFeatures::SetGpuCoreFreqOffsetValue | 120 |

1. SET_OPERATING_MODE_DETAIL 的接收分支使用动态方法名 token 0x70020A96；本次展开为 UserSet_Mode_Detail，闭合分发定位。输入键 GpuCoreClockOffset（token 0x700207C6）与状态字段 GPU_CoreClockOffset 拼写不同。
2. UserSet_Mode_Detail 检查对应输入字段，修改 currentProfile.GPU.CoreClockOffset，再调用 GpuFeatures::SetGpuCoreFreqOffsetValue，末尾按当前 m_Option.OperatingMode 调用 RefreshCurrentProfile(mode,true)。它不按我们的请求指定非活动档案，不提供本项目 Expected 原子比较。
3. GpuFeatures 包装层接受0至200，调用 GPUInfo::SetGpuCoreFreqOffsetValue 后丢弃返回值；异常和越界只日志记录。该0..200是固定官方实现范围，不能外推全部机型或推断实际硬件已接受。GPUInfo到原生层的完整链尚未在本轮恢复。
4. WriteProfileToJson 把指定ModeProfile.Activated置true，序列化整份档案并直接File.WriteAllText；异常被捕获后只记日志，不返回明确保存结果。CheckInvalidParameter仅修正PL1/PL2、AmdSPL/AmdSPPT关系，未在本处理体提供偏移写入事务或保存确认。
5. 既有 RefreshCurrentProfile 的IL按三模式及各自零基ProfileIndex 0..4选择Mode1/2/3_Profile1..5；文件Activated不能替代当前选择。
6. 既有 UpdateStatusToClient 中三个ProfileIndex、GPU核心偏移和上下限均Convert.ToString后进入JSON；GPU值来自currentProfile，边界为200/0常量。GETSTATUS是服务缓存，不是驱动采样、保存应答或带关联号的事务结果。

证据位于 .tools/official-read-investigation/gcu-offset-access-2026-11-19/ 的 offset-il.txt、offset-literals.json、offset-regions.json、offset-targets.json，以及相邻 gcu-offline-recovery / gcu-status-readback 既有IL。

## 前阶段实现与离线验证

现有单次 MQTT 查询已增加六个白名单字段的解析和返回，网络流程不改。OffsetProbe.ps1 / Probe.ps1 限制一次 GETSTATUS，检查固定官方来源、服务监听和活动身份，认证仅内存；不调用 EC、模式切换或设置命令。未收到字段保持 null，固定返回 stateSource=official_service_cached_profile、hardwareVerified=false、writable=false。

Probe.ps1 在同目录 probe-result.json 已存在时拒绝重复查询；该文件现已由上述唯一一次获准查询生成，不能据旧“待许可”文字再次运行。41 项离线用例是前阶段主线程独立重跑结果：状态解析 29/29、探针替身/内存集成 12/12，另有 6 份 PowerShell 语法零错误；这些结果及既有独立静态审查保留在 [verification.json](official-offset-access-2026-11-20-verification.json)。本次未重跑这 41 项用例或 App/Core 构建；本轮新增的两方法静态核对另见下一节。

主线程本次已回读原始 probe-result.json，确认 SHA256=4DBD886ED3A03EAB2804BB6F50961D7C73BD109DC29740E7EC2B75F9FF8B74F5，并独立核对原 verification.sourceHashes 8 项均匹配；本侧也核得 Probe 文件相同哈希。这些是文件回读与哈希核对，不是重跑离线用例。

## 本次补查的两个档案候选

独立复核先限定检查既有接收/保存/档案应用 IL，确认已核核心偏移路径不能提供非活动档案单字段保存、保存/生效确认或 Expected 原子比较；这不是对整个服务全部入口的否定。随后只恢复以下两个元数据已定位的候选，不加载或执行官方程序集：

| token | 方法 | IL 字节 | 结果 |
| --- | --- | ---: | --- |
| 0x06001397 | SetPairedProfileIndex | 681 | 完整解码，所有分支目标有效 |
| 0x060013A4 | RefreshMode | 516 | 完整解码，所有分支目标有效 |

- [paired-profile-il.txt 第4行](../.tools/official-read-investigation/gcu-offset-access-2026-11-19/paired-profile-il.txt#L4) 的 SetPairedProfileIndex：零参数分支 RefreshCurrentProfile(currentMode,false) 后调用 SetUserProfile(currentMode) 并发布状态；非零分支修改 GamingProfileIndex、WriteMainOptionToJson，再 RefreshCurrentProfile(1,false) 并 SetUserProfile(1)。这是选择/重应用路径，不能用来保持选用档案不变、仅保存另一个模式的核心偏移。
- [paired-profile-il.txt 第188行](../.tools/official-read-investigation/gcu-offset-access-2026-11-19/paired-profile-il.txt#L188) 的 RefreshMode：批量重设 Activated、名称、CPU 功耗、电压、GPU 核心/显存偏移、温度、风扇和其它字段；核心偏移被设为 0。该方法本身不提供单字段持久化或成功回执，不能拿来实现所需保存。
- 这两个方法没有闭合 Expected 原子核对、独立硬件生效或保存确认缺口；其它未调查入口仍属未知。新证据为本目录 paired-profile-regions.json / paired-profile-il.txt，新生成工具为 recover-paired-profile.mjs / Read-PairedProfileIL.ps1；原 Probe 与前阶段静态证据不改。

主线程独立读取固定哈希官方源文件，重新计算这两个方法的恢复区域并与新证据逐字节比较，2/2 一致；核对新 IL 有 2 条完整解码及 STATIC_DECODE_FAILURES=0。PowerShell AST 为 0 错误，Node --check 退出 0。这些是静态分析工具与文件核对，不是产品/硬件测试或再次服务查询。

## 仍缺的接入证据与后续

- 已取得当前 Turbo 的缓存模式、三个选择索引、当前核心偏移和上下限；未取得办公/游戏各自偏移，当前档案身份及数值单位与产品 MHz 契约仍需核实。
- 尚缺驱动实际读回、磁盘保存确认、通知与原子预期状态核对的等价保证；握手、非 retained 缓存或接收时间均不能替代这些保证。
- 尚缺可信 Source/store、满足 Guard 的 fresh/session/token/ConcurrencyVerified 快照及符合原契约的真实适配器。原设计要求非活动档只保存、活动档保存与生效分别确认，不能以当前 currentProfile 命令替代全部契约。

本次已完成上述一次获准 Probe、既有协议的独立只读复核和两个明确候选的静态补查；不再发起真实查询，不发送参数写入。产品偏移仍不可用，已有 Dev 三档切换及用户成功反馈保持为独立结论。未运行产品测试、构建、GUI、负载、EC/驱动或进程内存读取，未提交推送或创建工作树；其它证据保留。

## 用户已确认保留完整原方案

用户追问原方案也包含偏移编辑后，已确认继续保留三档各自读取、编辑，非活动档只保存且不改实际模式或选用档案；活动档的保存和实际生效分别确认。推荐失效、可信存储及预期状态核对要求继续适用。此前仅编辑当前活动档的 Dev 提议未采纳、未实施，不再作为等待用户选择的事项。

继续沿官方界面发送端、服务档案路由及 GPU 读回链做有界离线核对；取得足够契约证据后才接真实适配器。一次只读许可已经使用，没有新增参数写入或硬件查询许可。

## 官方界面核心偏移发送端（2026-11-20，离线）

本次读取同一固定哈希 GamingCenter3_Cross.dll，仅复用工程内 iced-x86/PE 读取器，不加载执行官方文件、重装 Java/Ghidra或访问服务。先限定定位核心偏移属性、滑块名和匿名对象格式的引用，再按 PE 异常目录边界完整解码 7 个函数，共 21403 字节、4437 条指令。引用定位只是固定指令形态的候选搜索，完整解码和原始字节比较确认所列位置，不声称穷尽全部引用。

- 属性 setter 0x1165350 只改字段 +0x140 并通知属性变化；所见直接 E8 调用方 0x1163FC0 批量填充显示字段，不能把该 setter 当作保存命令。
- 实际滑块分支在 0x17E49A0 函数内：0x17E5650 比较 slider_GpuCoreClockOffset，更新字段后在 0x17E56B1 把命令枚举装箱值设为 9；本阶段没有独立核对 9 的字符串映射，不据此猜命令名称。
- 0x17E56E0 创建类型 0x1BC8B8，0x17E56F9 调用 0x1079920 构造函数，只写入两个成员 +8/+0x10。该类型方法表指向 ToString 0xF1E360，其格式为 `{{ Action = {0}, GpuCoreClockOffset = {1} }}`。对象放入 r13，到达发送分支时交给含 SendTopicToServer 成员名的动态调用点及 0xF248C0 委派转发器；0x17E7B5F 仍可跳过发送，不据此宣称每次编辑都会发出命令。
- 这个请求对象没有目标模式、档案索引、预期旧值或版本成员，不能补足非活动档只保存和原子预期状态要求；结论仅限此发送链，不外推全服务没有其他入口。也没有在本轮确认磁盘保存或 GPU 实际生效。

证据位于 `.tools/official-read-investigation/gcu-offset-access-2026-11-19/ui-offset-send-*`。主线程独立核对 7/7 函数原始字节、代码 SHA256、完整指令覆盖、内部分支与精确异常目录范围，4 个字符串均匹配，源文件前后哈希同既有身份。独立只读审查已重新解码并核对7/7函数、4437条指令和同一payload转发关系，确定阻断0项；保留条件发送、枚举映射/真实主题/最终序列化未核局限。没有运行产品测试、构建或真实查询。

## 服务档案路径补查（2026-11-20，离线）

本轮独立侧任务复用完整顶层 App::Recieve 的 14 个主题及 RamFan1p5 的 17 个 Action，又恢复 14 个明确方法（9+5，共 7508 IL 字节），包括 ServiceRecieve 状态机、Customize/Control 接收体、档案读取/初始化/恢复和写主选项路径；其它子系统接收体尚未逐一调查。

- `LoadProfileFromJson`（0x060013A8，RVA 653300）是私有整档读取方法，指定 fileName 并调用文件读取器；已核方法体没有模式/选择赋值或硬件调用，但尚未找到已核消息能指定非活动目标档调用它。本轮未实际读取官方档案值。
- `CreateModeProfiles`（0x060013A6，RVA 652800）按 profile.Name 序列化并写整档，方法体不改模式/选择或调用硬件。它返回 void，写异常只记录；既未提供单字段/Expected 比较，也未证实可达消息入口。
- `UserRestore_Mode_Details → RestoreCurrentProfile` 重置档案并走硬件应用；`RefreshDefaultProfiles` 依 Activated 批量重设，Activated 不能当作当前活动模式；`LoadDefault` 改 OperatingMode、清零三档索引并保存 15 档。这些不能代替非活动档单字段保存。
- `LoadProfileAll` 有 GPU 查询、NVRAM/注册表写调用，不能为取得三档值而把它当作纯读取入口执行。

主线程独立重读固定哈希源，重算 14/14 恢复区域均逐字节匹配。新增恢复/解码及5份 PowerShell AST、2份 Node 语法结果见 `service-profile-route-verification.json`；这是静态证据，未执行这些官方方法。`service-profile-route-findings.txt` 逐项列出主题、Action、可达路径及未调查范围。本轮仍没有闭合非活动目标读写入口、保存/生效分别确认或写入边界 Expected 等价保证。

## Setting/Control 的限定补查（2026-11-20，离线）

最后一个明确候选只查4个方法：MySettingCtrl::.ctor（0x06000D0B）、Recieve（0x06000D0C）、MySettingManager::Receive（0x06000D18）及状态机 MoveNext（0x06000D72）。构造分支均创建同一Manager，接收链有49个Action，涉及显示、OSD、键盘、触控板、USB充电等通用设置。

`ICCPROFILESETING` 处理的是 ICC 显示色彩档案：在 IL_117C/1189/1196 调用 ColorProfileControl.UnInstallProfile / InstallProfile / SetMonitorProfile，不能当作性能 ModeProfile 保存。四方法体未显示目标性能档参数、核心偏移访问或性能档案读写调用；设置叶方法未展开，不外推全服务不存在其他能力。

4/4恢复区域共4901 IL字节、1445条指令均完整解码、分支有效；主线程独立重算字节一致，并重新核对这些4份PowerShell及2份Node脚本语法正常。详见 `service-settings-route-findings.txt` 和 `service-settings-route-verification.json`。本轮服务新增恢复合计18方法（14+4）；没有执行这些官方方法或真实查询。

## GPU 核心偏移读回的具体阻断（2026-11-20，离线）

固定 GPUInfoDLL.dll（SHA256 28B7C6889EB45E0D62C07B293958F145F794A060056C5D48D96E67087A320FB5）的 GetNVCoreFreqOffset 确实存在。本次仅补 4 段 380 字节、85 条指令，并核对6段旧证据，闭合先前未覆盖的返回尾链。

- 正常 `0x1915B0` cookie 检查返回不改 RAX，getter 随后仅还原栈/RBX，保留 AL；失败链包含异常/终止进程调用，不能把普通返回结论套到异常链。
- 关键问题在 getter `0x742C`：只检查 -9 来决定换结构版本。两条路径都在 `0x744B` 覆盖 EAX，随后写出数值并设 AL=1。下层已核派发不可用返回 -3 的路径，-3 会进入此成功出口。因此这是真实指令可达的条件性静态结论，不是实机复现；仅调整返回封送宽度也无法恢复已丢失的查询状态。
- 固定服务 EXE 的217个 P/Invoke 声明中，四个精确偏移入口名仅匹配两个 setter，无对应 getter 导入；两者无返回参数行/返回 FieldMarshal。不能据此给 getter 复制声明，也不能宣称其它程序集无 getter。此前有效条目数/域核对的缺口仍在。

独立侧任务的离线证据断言 16/16，PowerShell 语法0错误；主线程独立比较4段新增/6段旧范围的代码 SHA256、已列原始指令字节和固定源身份均一致。详见 `gpu-readback-abi-findings.json`、`gpu-readback-abi-native.txt` 与 `gpu-readback-abi-verification.json`。未调用该 getter、驱动或真实硬件，不能用这个封装的成功标志确认偏移生效。

本轮完成了上述有界离线调查和证据核对，未接通产品偏移编辑。完整原方案仍缺可达的非活动档案保存通路、可靠GPU读回、保存/生效分别确认及预期状态等价保证；已核路径不足以直接实现，未采用缩减方案。下一步需先形成满足这些要求的具体适配通路，才能实施真实接线。
