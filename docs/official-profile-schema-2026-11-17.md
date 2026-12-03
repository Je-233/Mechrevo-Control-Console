# 官方 Profile 数据声明专项静态核对（2026-11-17）

## 结论与边界

本次仅使用系统 `PEReader` / `MetadataReader` 读取哈希锁定的 GCUService.exe 元数据，以及既有 topology inventory。得到 **2 个精确数据类型、20 个字段、1 个属性**；这些是类型/可见性声明，不是保存值、实时值、运行时选中档案或官方写入协议。

- `MyControlCenter.MyFan.ModeProfile` 的 `Activated` 是公开 `Boolean` 字段，`Name`、`CustomizeName` 是公开 `String` 字段；没有读取任何字符串值，也没有读取其关联的 CPU/GPU/FAN/MEM 对象内容。
- `MyControlCenter.MyFan.MainOption` 的 `GamingProfileIndex`、`OfficeProfileIndex`、`TurboProfileIndex` 是公开 `UInt32` 字段；`OperatingMode` 是 `UInt32` 属性，getter/setter 均公开，另有私有 `UInt32 _OperatingMode` 字段。
- 上述两类的基类均为 `System.Object`，不是明确枚举。以任务给定的精确简单名称 `Mode` 查找本组件 TypeDef，匹配 **0**；现有 inventory 中也没有记录 `Mode` 枚举身份。因此本次没有合格的模式枚举常量白名单，`GetDefaultValue` / 常量值读取次数均为 **0**。不能拿普通整数字段、构造函数、属性 setter、字符串内容推导或补齐模式编号。
- 这不证明不存在其他名称、外部组件或运行时提供的模式枚举；也不证明模式没有编号。本侧任务未扩散查找这些来源。

## 输入身份与定位方式

| 输入 | SHA256（读取前后相同） |
| --- | --- |
| `C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\GCUService.exe`（1,583,848 字节） | `6D310D08F5BFE852C430A0562035591057950672BEFEFCB9FBF25CC8A8F18BCE` |
| `D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\official-read-investigation\gcu-service-topology-inventory-2026-11-16.txt` | `5BA8D7F837D1E7E6F43FAB5D24DFC4C708551796C584BC4B3FE7C731A149099B` |

先在 inventory 定位唯一精确管理器 `MyControlCenter.MyFan.MyFanManager_RamFan1p5` 的两个既有声明锚点，而非全量导出：

1. `CreateMainOption`：inventory token `0x060013A5`，签名 `200101128D38`。
2. `CreateModeProfiles`：inventory token `0x060013A6`，签名 `200101128D3C`。

签名尾的压缩 TypeDefOrRef 编码分别为 `0xD38` / `0xD3C`，tag 为 TypeDef，行号分别为 `846` / `847`。据此定位并核对完整身份，固定白名单如下：

- 行 846，`0x0200034E`，`MyControlCenter.MyFan.MainOption`。
- 行 847，`0x0200034F`，`MyControlCenter.MyFan.ModeProfile`。

只读取这两类的字段/属性签名、声明可见性与属性访问器可见性。直接类型引用仅解析其身份，不展开成员。为了精确查找任务给定名称 `Mode`，对 TypeDef 名称做等值查找；不输出其他类型身份或成员，不扫描其他枚举的值。没有读取上述两个锚点的当前方法定义、RVA 或方法体；属性访问器仅读取声明的访问标志。

## ModeProfile 字段声明

本类为公开类，基类 `System.Object`；本类声明的 Property 行数为 0。下表均为公开字段，不是属性，也不包含字段实际值。

| 字段 | 类型 | Field token |
| --- | --- | --- |
| Activated | System.Boolean | 0x040017EF |
| Name | System.String | 0x040017F0 |
| CustomizeName | System.String | 0x040017F1 |
| CPU | MyControlCenter.MyFan.CPU | 0x040017F2 |
| GPU | MyControlCenter.MyFan.GPU | 0x040017F3 |
| FAN | MyControlCenter.MyFan.FanSettings | 0x040017F4 |
| MEM | MyControlCenter.MyFan.MemorySettings | 0x040017F5 |

## MainOption 字段与属性声明

本类为公开类，基类 `System.Object`。

| 字段 | 类型 | 可见性 | Field token |
| --- | --- | --- | --- |
| _OperatingMode | System.UInt32 | Private | 0x040017E2 |
| GamingProfileIndex | System.UInt32 | Public | 0x040017E3 |
| OfficeProfileIndex | System.UInt32 | Public | 0x040017E4 |
| TurboProfileIndex | System.UInt32 | Public | 0x040017E5 |
| FanBoostEnable | System.UInt32 | Public | 0x040017E6 |
| FanSafetyProtectNotify | System.UInt32 | Public | 0x040017E7 |
| DefaultNotify | System.UInt32 | Public | 0x040017E8 |
| BsodTimestampRestored | System.DateTime | Public | 0x040017E9 |
| WhisperModeSwitch | System.Int32 | Public | 0x040017EA |
| WhisperModeSetting | System.Int32 | Public | 0x040017EB |
| WhisperModeMinFps_QUIETER | System.Int32 | Public | 0x040017EC |
| WhisperModeMinFps_QUIET | System.Int32 | Public | 0x040017ED |
| WhisperModeMinFps_BALANCED | System.Int32 | Public | 0x040017EE |

唯一声明属性：`OperatingMode : System.UInt32`，Property token `0x170002FB`，getter/setter 均 `Public`。未读取访问器方法体，不能证明其行为只是对私有字段的直接访问。

## 执行记录与可复核材料

- 先完成两个无落盘的限定元数据定位：上述两个 TypeDef 行的声明定位，以及精确名称 `Mode` 查找；两次 shell 均退出 0，未读取方法体。最终 reader 包含相同的定位、白名单与签名校验，可独立复核。
- 新 `profile-schema-reader-2026-11-17.ps1` 仅执行一次，**reader / 外层 shell 退出 0**；stdout 记录白名单声明，stderr 文件为 **0 字节**。这是静态分析器运行结果，不是测试或编译通过。
- 输入在 reader 内读取前后哈希一致；交付收尾还会再次核对两输入和交付哈希。文件级哈希稳定不构成全宿主零写入审计。
- `TEMP` / `TMP` 仅设置为工程已有 `.tools/build-environment/temp`；运行 `pwsh` 使用 `-NoLogo -NoProfile -NonInteractive`，不修改永久环境、PATH 或系统配置。
- 系统类型名称与签名解析使用当前 PowerShell 自带平台能力，未加载/执行官方 assembly、EXE 或 DLL；未调用 `GetMethodBody`、`GetUserString`、`GetDefaultValue`、`GetConstant`，不读 custom attribute 内容、FieldRVA 数据、凭据或保存的字段值。
- 未 GUI、查询进程/注册表、连接服务或网络、触碰硬件、执行官方组件、运行测试/编译、安装依赖、提交推送或创建工作树；旧失败 IL / PDB / 服务连接均未重试。
- 未读取主代理本轮 Load / Write / Notify 方法体或其诊断证据；本侧任务没有评价其 PE 头、失败原因、加密或运行时行为。

新增文件均位于本工程，写集只有：

1. `.tools/official-read-investigation/profile-schema-reader-2026-11-17.ps1`
2. `.tools/official-read-investigation/profile-schema-result-2026-11-17.json`
3. `.tools/official-read-investigation/profile-schema-stdout-2026-11-17.txt`
4. `.tools/official-read-investigation/profile-schema-stderr-2026-11-17.txt`
5. `.tools/official-read-investigation/profile-schema-run-2026-11-17.json`
6. `docs/official-profile-schema-2026-11-17.md`

运行摘要含交付绝对路径和哈希；摘要自身哈希在最终交接列出。本侧任务按 disjoint 约束不修改根 README/AGENTS、主代理证据或产品文件，根文档阶段同步留给主代理。

## 仍然未知，不能据此实施

1. `Activated` 与三个 ProfileIndex 谁决定实际选中项、优先级及异常/冲突处理。
2. Index 是 0 起、1 起、编号还是其他标识，以及如何对应磁盘 `ModeN_ProfileN`、UI 名称和多 Profile。
3. `OperatingMode` 的取值范围和办公/游戏/狂飙映射，及任何可靠枚举身份与 DefaultValue 常量。
4. `Name` / `CustomizeName` 的实际内容、显示/选择语义、序列化约定，以及 `OperatingMode` getter/setter 行为。
5. 档案加载、写入、通知、官方同步、驱动生效与恢复链。

**字段名、字段类型与枚举声明（即便以后找到）只属于静态数据契约线索，不证明档案选择或安全写入链；本报告不生成模式写入映射，不硬编码截图偏移，不改变现有不可用适配器。**