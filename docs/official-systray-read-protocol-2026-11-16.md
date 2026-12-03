# 官方预安装托盘：限定离线 IL 证据（2026-11-16）

## 结论与范围

**相关方法为可正常解码的 IL；无需解壳。** 可证实该版本托盘客户端的状态编号、模式名称命令和 MQTT 订阅/接收链；**不能证明托盘编号等于配置 JSON `ModeN`，不能据此开放真实接口。偏移/各档 profile 的读取证据为 Unknown。**

仅分析 `SystrayComponent.SystrayApplicationContext`、`UWP_Refactor.DataService.MQTTDatsService` 的相关方法及其编译器生成状态机/闭包。为解释调用 token 仅读取被引用成员/匿名类型的元数据名与签名，不执行其方法。未读 GCUService、配置 JSON 或既有协议文档；根 README/AGENTS 已读，按本侧任务要求不修改，由主代理维护。

使用系统 PowerShell 7 的 `ZipArchive` → `PEReader`/`MetadataReader` → 系统 `Reflection.Emit.OpCodes` 解析文件；两层 ZIP 与组件均仅在内存读取，未解压/落盘目标。**未使用 Assembly.Load/LoadFrom/LoadFile，未执行目标程序/库/服务，未联网、GUI、硬件、抓包、SDK、编译、安装、测试、派生或提交。** SHA256 为内容标识，不代替签名认证或证明安装中的运行版本相同。

## 输入与重现定位

- 源包：`C:\Program Files\OEM\机械革命电竞控制台\PreinstallKit\GamingCenter3_Cross.UWP_3.17.42.0_x64.msixbundle`
- 外层精确 entry：`GamingCenter3_Cross.UWP_3.17.42.0_x64.msix`
- 内层精确 entry：`Win32/SystrayComponent.exe`（1,185,792 字节，`PEReader.HasMetadata=True`）。
- 源包 SHA256：`42129E493891A6972061AE9214D8443769CB23E14D8F6A2E912F366447A5B087`
- 内组件 SHA256：`7866EFFF1AEA9BF97E6A7385BEFD26A911871121B46EFBF0451EC9FD473831F2`
- 主代理只读回查已安装托盘文件字节一致：专项只读审批后的 `Get-AppxPackage ControlCenter3` 返回 Name=`ControlCenter3`、Version=`3.17.42.0`、X64，InstallLocation=`C:\Program Files\WindowsApps\ControlCenter3_3.17.42.0_x64__qg9e98r30y5x0`；该目录 `Win32\SystrayComponent.exe` 长度 1,185,792、SHA256 与上述内组件相同。此为主代理提供的回查证据，本侧任务未重新执行查询；不证明当前运行进程/服务版本或实时接口已验证。
- 工程内辅助脚本：`.tools/official-read-investigation/systray-metadata-readonly-2026-11-16.ps1`。无第三方依赖，只输出选定方法，身份/认证构造及未放行字面量脱敏。不保存原始目标或完整 IL dump，无新邻证据目录。
- 本文 `IL_xxxx` 是各方法体内的十六进制偏移；RVA 为十进制。异步 wrapper 与 `MoveNext` 不混用偏移。

## 1. 模式名称调用与状态编号是两个证据域

`SystrayApplicationContext` 三个点击方法均为 28 字节 IL，完整解码：

| 方法 / token / RVA | 原文字面量与调用 |
|---|---|
| `GamingMode` / `06000019` / 11902 | `IL_0006 ldstr "Fan/Control"`（US `700002A9`）；`IL_000B ldstr "OPERATING_GAMING_MODE"`（US `700003F7`） |
| `OfficeMode` / `0600001A` / 11931 | 同 topic；`IL_000B ldstr "OPERATING_OFFICE_MODE"`（US `70000423`） |
| `TurboMode` / `0600001B` / 11960 | 同 topic；`IL_000B ldstr "OPERATING_TURBO_MODE"`（US `7000044F`） |

三者 `IL_0010 newobj` 为单字符串匿名类型构造（被引用元数据属性名 **`Action`**）；`IL_0015 ldc.i4.0`；`IL_0016 callvirt MQTTDatsService.PublishTopic`（`06000176`）。因此调用实参为 topic、带 `Action` 的对象、`retain=false`，**不是传入模式整数**。`<PublishTopic>d__32.MoveNext`（RVA 30672）`IL_0055` 调用 `Json.StringifyAsync`；对应闭包 `<PublishTopic>b__0`（RVA 30576）`IL_0011/001C` 使用 ASCII/GetBytes，`IL_0021` 常量 2、`IL_0023` retain、`IL_0028` 调用 `MqttClient.Publish`。这是静态发布链，序列化 helper 未执行/展开，不保证实际线上字节或命令执行成功。

`UpdateItemStatus`（`06000011`，RVA 11240，186 字节 IL）直接比较字符串并勾选菜单：

| 输入 | 比较/分支 | 被勾选菜单证据 |
|---|---|---|
| `"0"`（US `7000006F`） | `IL_0001`；`IL_000B → 002C` | `IL_0039 officeModeItem`，`IL_003E ldc.i4.1`，`IL_003F set_Checked` |
| `"1"`（US `700002D5`） | `IL_000E`；`IL_0018 → 005A` | `IL_005B gamingModeItem`，`IL_0060 ldc.i4.1`，`IL_0061 set_Checked` |
| `"2"`（US `700002D9`） | `IL_001B`；`IL_0025 → 0088` | `IL_00A1 bTurboModeSupport` 门槛；`IL_00A9 turboModeItem`，`IL_00AE ldc.i4.1`，`IL_00AF set_Checked` |

以上证明此客户端的 **0=办公、1=游戏、2=狂飙菜单状态解释**，不证明服务内部模式枚举、JSON 槽位编号或当前本机实际模式。未知字符串没有默认映射分支；方法有 catch，异常不能作为成功更新证据。

## 2. MQTT endpoint、topics、状态接收

- `ConnectTask`（`0600016A`，RVA 19956）`IL_0001` 调用 `ClientConnection`，`IL_000D` 取 `CheckConnection` 函数指针，`IL_0033 Task.Start`。不应直接复用为“纯读取启动”。
- `ClientConnection` 的 `<ClientConnection>d__25.MoveNext`（`0600019F`，RVA 29476，457 字节）：`IL_000A ldstr "localhost"`（US `70001D37`），`IL_0010 ldc.i4 13688`，随后 `IL_0080/0081` 载入两者，`IL_0086 newobj MqttClient`。`IL_0082` 构造布尔实参为 0；仅记静态参数，不替代连接/TLS/安全性验证。**存在客户端身份和账号/密码构造并传给 Connect；不记录值或生成规则。** `IL_0135 Connect`，`IL_0145 Subscribe`。
- `InitlizeTopics`（原文拼写，`0600016D`，RVA 20076，88 字节）：TopicList 的以下键依次加入，值来自 `IL_0000 ldc.i4.0`。连接状态机 `IL_005B–006B` 把 keys 转数组，`IL_006D–007D` 把 values 转数组，再传 `Subscribe`；即订阅参数字节均为 0。

| 原文 topic（字符串大小写保留） | `InitlizeTopics` offset / US token |
|---|---|
| `Fan/Status` | `IL_0008` / `7000195B` |
| `Languages/Info` | `IL_0019` / `70001971` |
| `Tray/Status` | `IL_002A` / `7000198F` |
| `Customize/SupportInfo` | `IL_003B` / `700019A7` |
| `Languages/Control` | `IL_004C` / `700019D3` |

- `GetMQTT_Topics`（`0600016E`，RVA 20176）`IL_0013 get_Keys`、`IL_0024 Enumerable.Where`、`IL_0029 ToList`；闭包 `<GetMQTT_Topics>b__0`（RVA 29462）`IL_0007 String.Contains(viewName)`。它是**已有键的子串过滤**，不是查询 broker、发现 schema 或验证权限。
- `Client_MqttMsgPublishReceived`（RVA 20556）为异步 wrapper；实际 `<Client_MqttMsgPublishReceived>d__31.MoveNext`（`060001A3`，RVA 30236）`IL_0011 Encoding.UTF8`、`IL_001C get_Message`、`IL_0021 GetString`、`IL_0026 Json.ToObjectAsync<object>`，`IL_00ED get_Topic`、`IL_00F3` 动态调用 `DataChange(topic, decodedObject)`。这里只证实解码和分发，不证明来源认证、结构校验或数据新鲜度。
- `Disconnect`（`06000177`，RVA 20699）`IL_0001 ldfld client`、`IL_0006 callvirt MqttClient.Disconnect`；此方法本身不等于完整任务停止/资源回收协议。

## 3. 状态字段与连接副作用

`SystrayApplicationContext.<Service_DataChange>d__22.MoveNext`（`06000181`，RVA 21164，4009 字节 IL）：

- `IL_0047 "Fan/Status"` → `IL_0051` 分支至 `0088`；经 Json helper 转为 `MyRamFan1p5`，`IL_0176/0184` 读取其 `OperatingMode`，`IL_0189` 写 `m_OperatingMode`，`IL_033C` 再取该字段、`IL_0341 UpdateItemStatus`。
- `IL_0054 "Tray/Status"` → `IL_005E` 分支至 `0351`；`IL_050C/0607 "OperatingMode"`（US `70001AED`）动态索引，`IL_0568 "ToString"`、`IL_05B1 ldtoken System.Convert`，`IL_061B` 保存转换结果；`IL_0816` 写 `m_OperatingMode`，`IL_096F` 载入结果、`IL_0971 UpdateItemStatus`。另见 `IL_06FE/07F9 "FanBoostEnable"`（US `70001B1B`）。
- `IL_0064 "Customize/SupportInfo"` → `0981`；`IL_0B26/0C75 "TurboModeSupport"`（US `70000393`）。语言分支只见 `IL_0E48/0F44 "Lang"`。
- `m_customid == 40` 存在风扇 boost 改托盘图标的特例：`IL_019F` 比较 40，`IL_01AC FanBoostEnable`、`IL_01B1 "1"` 时 `IL_01C4 "2"` → `GetTrayIcon`。**图标编号不能当作实际 OperatingMode。** 本机是否属于该特例为 Unknown，未追查 CustomId 来源。
- 这些分支包含 catch；Fan/Status 原字段为 null 时可跳过状态赋值，缺失/异常不能解释为已获取新鲜模式。

**连接后不只有订阅：** `Service_ClientConnectionEvent`（`0600000E`，RVA 9792）`IL_0001 brfalse` 退出；连接成功分支创建两条命令：`IL_0014 "Customize/SupportControl"` + `IL_0020 "GETSUPPORT"`，`IL_0040 "Fan/Control"` + `IL_004C "GETSTATUS"`，`IL_0068 SendNumbersTopicToServer`。其状态机（RVA 31060）`IL_00D0 Command.key`、`IL_00D6 Command.value`、`IL_00DB ldc.i4.0`、`IL_00DC PublishTopic`。所以“查询名字”仍走 Publish，不能盲连或自动发布。

## Unknown / 禁止外推

1. **托盘 0/1/2 ↔ JSON ModeN、M1/M2/M3：无法证明。** 本限定链没有配置槽位到上述 MQTT 状态或命令的明确转换/读回关系；没有补读 JSON 来猜编号。
2. **偏移/各档 profile：Unknown。** 已解码的相关状态/模式方法未见明确 CPU/GPU offset、每档 profile 读取/绑定；不代表整个产品或其他组件不存在。`OperatingMode`/`FanBoostEnable` 不能替代偏移、功耗/频率或实测遥测。
3. **可安全读取的完整协议：Unknown。** 托盘磁盘文件已由主代理只读回查与预安装包对齐；当前运行托盘进程及运行服务版本仍为 Unknown。缺少 broker 当前存在性、运行进程/服务版本一致性、服务端来源/权限、retained/缓存与新鲜度、快照一致性、模式变化顺序、查询副作用及故障语义证明；没有连接/Publish 实验，客户端 catch/Connected 字段也不是可信读回。
4. **控制、并发、恢复及硬件能力：Unknown。** 名称命令和 topics 只是离线客户端线索；本机校验、实际模式、硬件安全范围及恢复路径未核实。保持现有 Unavailable/安全门禁，不接真实实现。

已引用的方法均完整解码到方法体末尾，分支目标经指令边界核对；这仅是静态指令流检查，**不是完整 IL 类型/栈验证、运行验收或服务端/硬件验证**。不扩大范围，不解壳，不加载目标，不新增工具链。
辅助脚本 SHA256：`647074049D2352A7EA1CEB3820977BF66BFFA341DFCA63A3EDD62170178217A9`。

