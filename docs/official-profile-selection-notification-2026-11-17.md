# 官方 Profile 选择与保存通知：限定静态调查（2026-11-17）

## 结论

本轮**没有核实可用的 Profile 选择、保存或通知接口**。从既有元数据清单定位到 `MyControlCenter.MyFan.MyFanManager_RamFan1p5` 的档案读取、写入、客户端状态通知方法；首次检查这三个准确目标的文件方法头及一个 tiny 候选指令结构后，均不能得到可靠调用链。本轮没有再次运行先前失败的 App/GCU 注册、MQTT 验证、GPU wrapper 或 PDB 方法解析。

这不是“厂家没有接口”，也不能证明文件损坏、具体加密/保护机制或运行时会如何处理这些内容；只说明本轮列出的磁盘目标不能按普通 CLI 方法结构可靠解释。方法名称与可见数据声明不是对第三方的调用承诺。

## 精确目标与平台规则对照

输入仅为 `C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\GCUService.exe`，1,583,848 字节；SHA256 为 `6D310D08F5BFE852C430A0562035591057950672BEFEFCB9FBF25CC8A8F18BCE`，脚本读前后身份相同。借助系统 PEReader/MetadataReader 定位以下方法的 token、RVA、声明签名，再按 PE 节映射到文件偏移；不加载或执行官方程序集。

| 方法 | token | RVA / 文件偏移 | 结构检查结果 |
|---|---|---|---|
| LoadProfileFromJson | 0x060013A8 | 653300 / 646132 | 首字节0x00，低2位为0；不是参考平台实现接受的 tiny/fat 格式，未调用方法体解码 |
| WriteProfileToJson | 0x060013AA | 654060 / 646892 | 首字节0xFB，低2位为3；第二字节高4位表示fat头5 DWORD，而参考实现要求3，未调用方法体解码 |
| UpdateStatusToClient | 0x06001387 | 628828 / 621660 | 首字节0x9A为tiny头，声明IL长度38；系统方法体reader首次且仅一次可读取头，但按系统OpCodes表核对第一条指令即unknown_opcode，停止，不输出或解释部分指令流 |

三个RVA均映射至VirtualAddress=8192的同一个节，文件头读取均在raw/file范围内；节名含不可打印字符，不用名称猜保护方案。最初只读观察过这三处头；随后持久reader重读头并只对tiny候选进行一次结构检查。不是三个方法都执行过完整IL解码。

核对依据：[dotnet/runtime 的 MethodBodyBlock.cs](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Reflection.Metadata/src/System/Reflection/Metadata/IL/MethodBodyBlock.cs)。GitHub工具返回内容blob SHA为 `0d9c72f377cc927aa91fffaf442c4588d0828175`：tiny格式低2位=2、长度=headByte>>2；fat格式低2位=3、第二字节高4位必须=3。不把main分支来源当成与本机库逐字节相同。本机reader声明为 `System.Reflection.Metadata, Version=10.0.0.0`；实际仅对tiny候选调用GetMethodBody，另外两项为有界文件头与来源规则对照。未下载依赖、未生成或执行官方代码。通用web搜索工具本轮返回404，随后通过已有GitHub连接读取上述公开源码；不访问官方本机服务。

## 证据目录与结果

- `.tools/official-read-investigation/profile-notification-static-reader-2026-11-17.ps1`：精确三方法白名单、哈希/类型/token/RVA/签名锚点、PE范围检查、参考头规则、tiny候选指令长度与分支边界检查；复用既有元数据/opcode读取方式，不读UserString或凭据。
- `profile-notification-static-result-2026-11-17.json`：每项身份、映射、状态及停止原因；本轮reader运行1次，退出3，stderr为空。退出3明确表示不能完成所选目标可靠解析，不是运行或产品测试通过。
- `profile-notification-static-run-2026-11-17.json` / `profile-notification-static-stderr-2026-11-17.txt`：退出码、输出身份及空stderr。
- `profile-selection-notification-before-2026-11-17.json`：主代理运行reader前新核对的34项产品源码、15个官方档案、原被动连接marker及复用reader源码身份。
- `profile-selection-notification-verification-2026-11-17.json`：收尾文件级核对及交付身份。
- `docs/official-profile-schema-2026-11-17.md` 与 `profile-schema-*2026-11-17*`：独立子代理只读数据声明与模式枚举常量的侧证据；不重复本轮方法体检查。

## 独立数据声明核对

子代理读通了两个精确类型，共20个字段和1个属性：ModeProfile.Activated为公开Boolean字段，Name/CustomizeName为公开String字段；MainOption.GamingProfileIndex、OfficeProfileIndex、TurboProfileIndex均为公开UInt32字段，OperatingMode为UInt32属性且getter/setter公开。没有读取字段值或访问器方法体。

这表明三个模式确有分别存储Profile索引的声明，但索引起点、索引与档案编号的关系，以及Activated和索引谁优先仍未知。两类都不是枚举；本组件精确名称Mode的TypeDef匹配0，本轮未读任何模式常量，不排除其他名称或外部枚举。独立reader运行1次，退出0，stderr为空；这是元数据读取完成，不是同步实现验收。

## 下一阶段所缺证据

1. 实际使用哪个FanManager实现，以及模式/多Profile索引到档案的选择逻辑。
2. 保存请求schema、正式入口/权限、保存后应用顺序与客户端通知/应答格式。
3. 超时、失败、并发外部修改与恢复的行为；不能以直接JSON写入或底层GPU setter代替完整官方流程。

本轮停止上述静态方法路线；后续需要不同来源的官方SDK/接入说明或明确范围的动态证据，不能继续轮换同类方法重试，也不能自行升级到官方目标执行、身份尝试或写入。

## 产品与操作边界

UI及产品源码保持；三个Unavailable适配器和null store仍在，真实读取显示/锁频/CPU测算/官方双向同步未接入。124个产品测试入口未运行，没有编译、GUI、切档、进程/注册表/凭据读取、服务连接、硬件调用、安装、提交推送或新工作树。只在工程D盘新增报告/静态分析记录并同步根README.md/AGENTS.md，不写官方配置或工程外。文件哈希核对不是全宿主零写入审计。
