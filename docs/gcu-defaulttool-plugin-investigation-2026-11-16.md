# DefaultTool 与 GCU 插件/SDK 的限定静态核对（2026-11-16）

## 结论

**DefaultTool.exe 有明确的 GCU/桥接及 MQTT 客户端相关元数据；但本轮不能证明它是可供第三方使用的插件/SDK示例，也不能证明其正式插件注册契约。**

- PE/CLR、程序集引用及限定类型/方法清单可以正常读取。
- 它是带 `DefaultTool.App : System.Windows.Application` 的 WPF 可执行程序，声明引用 `M2Mqtt.Net 4.3.0.0`，同时含 RGB 键盘/灯条相关消息处理符号。根据这些名称，**更像官方功能客户端/辅助组件**，而不是仅凭文件名就能认定的通用 SDK 示例；这是静态角色推断，不是已验证的运行角色。
- 仅尝试一个明确初始化方法 `MyControlCenter.MqttClientCtrl.SetClient`：取得方法体信息后完整 IL 解码失败。首次失败即停止，未分析余下两个候选、未重试、未解壳或执行目标。
- 内部 `public` 方法、`GetCustomId` 名称或客户端事件不能当作第三方 API/身份注册说明。没有可用的注册流程、参数语义、消息契约或正式第三方调用约定证据。

## 授权和实际范围

唯一官方输入：`C:\Program Files\OEM\机械革命电竞控制台\DefaultTool\DefaultTool.exe`。

进入工作目录先读取根 README.md/AGENTS.md；创建 reader 前检查 `.tools`、`.tools/official-read-investigation` 和 `docs` 的 README.md，本轮这些位置均未发现 README.md。复用已有 `gcu-topology-metadata-2026-11-16.ps1` 的 PEReader、元数据 token 名称解析和 IL 解码部分，创建限定 DefaultTool 输入的新脚本，没有修改原 reader。

只读 PE/CLR 元数据、全部 AssemblyReferences、匹配 MQTT/GCU/Plugin/Bridge/AppService/管道的类型/成员名称，以及明确应用初始化候选的方法元数据。签名来自 metadata blob；不调用 `GetUserString`，不解析用户字符串、密码、客户端身份值或配置内容。`RegistryCtrl`/`RegistryBuilder` 等只作为元数据中的名称出现，**未读取注册表**。

未分析 UWP 包入口，也未加载或执行官方程序集。没有官方连接、进程/注册表/硬件查询、依赖安装、联网、派生、产品编译或测试。所有新增输出在当前 D 盘工程的限定写集中；根文档不改。

## 1. 文件身份与可读性

| 项目 | 观察值 |
| --- | --- |
| 大小 | 397544 字节 |
| SHA256 | `C045A8D498D3EA7F2F04904CAF1A7EE0FA47EFFE2E7ACEE34AABE71476E24EE0` |
| PE | AMD64 / PE32Plus / WindowsGui |
| CLR | HasMetadata=True；flags=ILOnly；metadata version=`v4.0.30319` |
| 程序集 | `DefaultTool`，版本 `3.0.0.11` |
| 元数据计数 | 295 个 TypeDefinitions；1258 个 MethodDefinitions；16 个 AssemblyReferences |
| 托管入口 | token `0x06000039`，`DefaultTool.App::Main` |

以上计数是表项数，不表示逐个方法都已分析。CLR 元数据版本不等于已核实的精确 TargetFramework/宿主运行时版本。清单读取与 IL 阶段读取输出的目标哈希相同，只证明这两次观察的内容一致，不是全宿主完整性审计。

## 2. 程序集依赖

完整 16 项 AssemblyReferences：

- `mscorlib`、`PresentationFramework`、`System`、`System.Drawing`、`System.Core`、`PresentationCore`、`System.Windows.Forms`、`System.Management`、`WindowsBase`、`System.Xml`、`Microsoft.CSharp`：各 `4.0.0.0`。
- `NAudio`：`1.8.5.0`。
- `Newtonsoft.Json`：`12.0.0.0`。
- `M2Mqtt.Net`：`4.3.0.0`。
- `SharpDX.RawInput`、`SharpDX`：各 `4.0.1.0`。

没有名称明确的 GCU 插件 SDK 程序集引用；不能据此排除内嵌实现、资源或其他位置的 SDK。依赖声明只说明磁盘程序的引用，不证明实际 broker 身份、运行状态或服务端支持的协议。

## 3. GCU、桥接与 MQTT 线索

### 桥接/插件相关方法元数据

| 符号 | token / 签名 | 可说明什么 |
| --- | --- | --- |
| `Utility.RegistryCtrl.GetBridgeType` | `0x0600008B` / `000008` | 静态无参、返回 Int32 的声明；实现和枚举对应未分析 |
| `Utility.RegistryCtrl.GetPluginPath` | `0x0600008C` / `00000E` | 静态无参、返回 String 的声明；未读取路径值或取值位置 |
| `Define.BridgeType` | 类型继承 `System.Enum` | 存在桥接分类类型；本轮不读取枚举字段值、不核实分类语义 |
| `Define.GCU2_Define` / 嵌套 `OperatingMode` | 类型声明 | 存在 GCU 命名的模式相关结构，不等于已核实模式 id 映射 |

这些是接入线索，不是注册契约：没有证明 DefaultTool 被何者发现/启动、是否作为插件登记、采用哪种 BridgeType、需要何种权限或 SDK 握手。

### 客户端与消息相关符号

- `MyControlCenter.MqttClientCtrl`：`get_Instance`、`Run`、`SetClient`、`Publish`、`Publish_ByUTF8`、`PublishTopic`、`Disconnect`；客户端消息/连接事件及接收回调。
- `SetClient` token=`0x0600030B`，签名=`2003010E0E0E`：实例 `void(string, string, string)` 的声明。**三个参数的语义未知**，不能猜作地址、身份或密码，更不能构造调用。
- `RegistryBuilder`、`GetCustomId`、`IntRegistryLoader`：只读方法名与签名，未解释实现、取值或注册规则；名称不证明它们就是 Windows 注册表访问或服务端注册。
- M2Mqtt 类型/成员引用：`MqttClient` 构造器、Settings、`Connect`、`Subscribe`、`Publish`、`Disconnect`，及收消息/订阅/发布/关闭事件。这些是引用表项，不是本轮读取到的初始化调用顺序。
- 相关匿名类型属性名包括 `MqttID`、`function`、`level`。仅有 schema 名称碎片，没有属性值、完整消息结构、topic、应答语义或可用协议。

### 功能客户端线索（仅名称推断）

存在 `MyRGBKeyboard.HIDRGBLightbar`、`MyRGBKeyboard.RGBKeyboard` 的 `OnMqttMessage` / `OnMqttDisconnection`，以及 `GCUService.MyRgbKeyboard.CheckAurora`、`GCUService.MyRgbKeyboard.HIDDeviceCommandControl` 类型。因此有与 RGB/外设功能相连的客户端线索，不能把这些名称变成已验证硬件调用或插件加载关系。

## 4. 有界初始化 IL 尝试与停止

从元数据确定最多三个精确候选：`MyControlCenter.MqttClientCtrl::SetClient`、`DefaultTool.App::Main`、`DefaultTool.App::Application_Startup`。脚本仅允许这三项，拒绝任意方法名；实际先对最直接的 MQTT 初始化入口 SetClient 做一次尝试。

| 实际尝试 | 结果 |
| --- | --- |
| `MyControlCenter.MqttClientCtrl::SetClient` | token=`0x0600030B`；RVA=`124524`；body ILBytes=`3`；MaxStack=`8`；ExceptionRegions=`0`；`IL DECODE FAILED type=RuntimeException` |
| reader 退出码 | `3`；`STATIC_DECODE_FAILURES=1` |
| 尝试次数 / 完整解码数 | `1 / 0` |
| 余下两候选 | **未尝试** |

解码失败时不输出半解码指令流，异常详情抑制，首次失败立即停止。没有可靠指令流，不能推断调用顺序、注册消息、参数含义或客户端身份。3 字节和 RuntimeException 是 reader 的观察结果，不足以证明混淆/加壳、保护机制或特定失败根因；本轮不诊断解壳或更换策略重复失败。

## 5. 能否证明注册契约

**不能。** 当前缺口包括：

1. 插件发现、注册/启动关系及第三方可调用入口的正式约定。
2. BridgeType 实际选用方式和消息路由/SDK握手。
3. 客户端标识/认证的参数语义与服务端规则；未读取任何身份或凭据值。
4. 读取/设置模式及 GPU 偏移的完整 schema、topic、应答、错误和版本约定。
5. 官方状态、持久化、冲突与恢复链路。

这些是尚未证实的能力，不是认定程序没有相应实现。不能因为文件位于 DefaultTool 目录、方法为 public、引用 M2Mqtt 或带 PluginPath 名称，就当作可用于第三方插件开发的 API。

## 6. 产物与验证边界

新增文件（全部位于本工程限定写集）：

- `.tools/official-read-investigation/defaulttool-metadata-readonly-2026-11-16.ps1`：复用 PEReader 的限定静态 reader。
- `.tools/official-read-investigation/defaulttool-inventory-2026-11-16.txt`：PE/CLR/引用与相关符号清单。
- `.tools/official-read-investigation/defaulttool-init-il-2026-11-16.txt`：唯一初始化 IL 失败及停止记录。
- `.tools/official-read-investigation/defaulttool-reader-result-2026-11-16.json`：reader 退出码、调用次数与不重试记录。
- `.tools/official-read-investigation/defaulttool-verification-2026-11-16.json`：脚本语法、安全边界静态核对、证据哈希和计数。
- `docs/gcu-defaulttool-plugin-investigation-2026-11-16.md`：本报告。

验证仅涉及自写 reader 的语法、输出和静态边界；不是产品编译、测试通过或硬件验收。源码、UI、根 README/AGENTS 及主代理 UWP 调查文件没有由本侧任务修改。无独立审查、提交或推送；不作全宿主零写入/运行状态审计结论。

