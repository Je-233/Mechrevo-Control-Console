# 显卡后端 DLL 原生导出静态核对（2026-11-16）

## 结论与边界

本子任务仅用 Python 标准库二进制 reader 读取两个固定磁盘 DLL 的 PE header / export directory，并与工作区既有 GCUService 声明清单做**入口名精确匹配**。两个文件均为 x64 / PE32+。

最重要的新线索：`GPUInfoDLL.dll` 同时包含偏移读取/设置、普通频率读取/设置，以及**名称明确含 LockFrequency 的核心/显存入口**。它们不是同一个概念；导出存在不证明可在本机调用，不证明设置成功、真实硬件支持、恢复能力或官方档案保存/通知同步。当前不能据此启用真实适配器。

- 固定目标：
  - `C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\GPUInfoDLL.dll`
  - `C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\NVControlSetting.dll`
- 已先读取根 README / AGENTS；`.tools`、`.tools/official-read-investigation`、`docs` 和上述目标目录均未发现 README.md。
- 不用 LoadLibrary、Assembly.Load、ctypes、第三方 PE 库、反汇编或目标执行；不解析导入表，不做任意/凭据字符串扫描。全文件读取仅用于 SHA256 和内存字节快照，语义解析仅限 PE 头、节表、导出表及这些表显式指向的名称；不读取导出函数体。
- 使用预装 Python，参数 `-I -B -X utf8`；未安装、编译、联网、运行产品/软件测试、操作硬件或派生代理。未修改根文档、主代理文件、产品源码、UI 或官方文件。

## 1. 文件身份与导出总计

| 文件 | 字节数 | Machine / 架构 | 可选头 | 地址表槽位 | 非零导出 | 命名导出 | 仅序号导出 | 转发导出 |
|---|---:|---|---|---:|---:|---:|---:|---:|
| GPUInfoDLL.dll | 2,540,264 | 0x8664 / x64 | PE32+ | 40 | 40 | 40 | 0 | 0 |
| NVControlSetting.dll | 2,766,736 | 0x8664 / x64 | PE32+ | 2 | 2 | 2 | 0 | 0 |

两者 COFF 的 DLL 标志均存在；ordinal base 均为 1，地址槽均非零。所有非零目标 RVA 均映射到标记为可执行的 `.text` 节；这里只核对映射，不解码指令，也不将节标记当作 ABI 证明。

SHA256（两个读取窗口前后均一致）：

```text
GPUInfoDLL.dll
28B7C6889EB45E0D62C07B293958F145F794A060056C5D48D96E67087A320FB5

NVControlSetting.dll
78F34095334469D5A1FCA117A271679872BFD4A0AA414D3650FE3D4F0B1AE22C
```

导出目录位置：

| 文件 | Export RVA（十进制） | Export size | 文件偏移（十进制） | Export DLL name |
|---|---:|---:|---:|---|
| GPUInfoDLL.dll | 2,329,648 | 1,292 | 2,325,040 | GPUInfoDLL.dll |
| NVControlSetting.dll | 2,470,384 | 104 | 2,466,800 | NVControlSetting.dll |

这些是磁盘文件身份，不是已加载模块、驱动或服务运行版本的证据。读取窗口哈希一致也不构成全宿主零写入审计。

## 2. 偏移、频率、锁频、温度相关导出

下列类别仅按导出名称区分，不宣称实际函数语义或单位。RVA 是映像相对地址，不是文件偏移或可直接调用的地址。

| 名称线索类别 | 导出名称 | Ordinal | RVA | 既有 GCUService 清单是否声明同名入口 |
|---|---|---:|---|---|
| 核心频率读取名 | GetNVCoreFreq | 2 | 0x000072D0 | 是，1172 行 |
| 核心偏移读取名 | GetNVCoreFreqOffset | 3 | 0x000073A0 | 否 |
| 显存频率读取名 | GetNVMemFreq | 11 | 0x00007F00 | 是，1173 行 |
| 显存偏移读取名 | GetNVMemFreqOffset | 12 | 0x00007FD0 | 否 |
| 温度读取名 | GetNVTemperature | 15 | 0x000081F0 | 是，1170 行 |
| 温度/热限制信息名 | GetNvGpuThermalLimitInfo | 16 | 0x000082D0 | 是，1177 行 |
| 普通核心频率设置名 | SetNVCoreFreq | 17 | 0x00008490 | 否 |
| 核心偏移设置名 | SetNVCoreFreqOffset | 18 | 0x00008540 | 是，1179 行 |
| 明确核心锁频名 | SetNVGpuCoreLockFrequency | 20 | 0x000086C0 | 否 |
| 明确显存锁频名 | SetNVGpuMemoryLockFrequency | 23 | 0x00008A80 | 否 |
| 热策略设置名 | SetNVGpuThermalPoliciesStatus | 26 | 0x00008CB0 | 是，1181 行 |
| 普通显存频率设置名 | SetNVMemFreq | 31 | 0x000091A0 | 否 |
| 显存偏移设置名 | SetNVMemFreqOffset | 32 | 0x00009250 | 是，1180 行 |

必须保留的区别：

1. **偏移 ≠ 锁频**：`SetNVCoreFreqOffset` / `SetNVMemFreqOffset` 的名字是 Offset，不可改称锁频接口。
2. **读频率 ≠ 读偏移**：`GetNVCoreFreq` 与 `GetNVCoreFreqOffset`、`GetNVMemFreq` 与 `GetNVMemFreqOffset` 是不同导出名。读取值是否实时、是否已生效、哪个设备/状态、单位和错误返回均未知。
3. **SetFreq ≠ 已证明锁频**：`SetNVCoreFreq` / `SetNVMemFreq` 没有 Lock 字样，不按名字推断固定频率行为。
4. **存在锁频名 ≠ 已验证锁频能力**：两个 LockFrequency 导出只是新的不同类静态证据，尚无参数数目/类型、初始化、支持检查、解除锁定、读回、并发与恢复契约。此次没有调用它们。
5. 当前清单中的偏移 setter 命中磁盘导出，但 getter 与 LockFrequency 的清单缺席，只能说明**这份清单没有对应 P/Invoke 声明**，不能说明官方所有组件不使用它们。

### 电压/百分比差值伴随线索

为避免遗漏 Delta 类命名，另列完整导出表中的相关电压/差值名称；这些不归为已确认的核心频率偏移、锁频或功耗测量：

| 导出名称 | Ordinal | RVA | 限定解释 |
|---|---:|---|---|
| GetNVGpuVoltage | 8 | 0x00007C30 | 电压读取名，不是功耗名 |
| SetNVGpuLockVoltage | 22 | 0x00008980 | 锁电压名，不是锁频名 |
| SetNVGpuOvPercentageDelta | 24 | 0x00008B60 | 百分比差值名；Ov 含义/尺度不猜测 |
| SetNVGpuOvVoltageDelta | 25 | 0x00008C00 | 电压差值名；不是频率偏移证明 |
| SetNVGpuVoltageDelta | 27 | 0x00008E70 | 电压差值名；不是功耗测量证明 |

### 功耗命名的有限否定结论

两个 DLL 的完整命名导出中，未找到含 `power` / `watt` / `dynamicboost`（不区分大小写）或大写缩写 `TGP` 的名称。不能因此认定内部不存在功耗、TGP 或 Dynamic Boost 能力：本任务未看函数体、数据结构、导入或其他组件，也不能把设定值伪装为实测功耗。

`_NvAPI_GPU_GetGPUType` 是 GPU 类型名称，**不是 TGP 导出**。首轮分类曾将整个名称小写后误命中跨词边界的 `tgp`；复核定位为分类规则误报，已保留首轮证据并修正缩写匹配。原始导出数量、名称、RVA 和文件哈希未受影响。最终直接关键词列表为 13 项，上述 Delta/电压伴随项另外列明。

## 3. NVControlSetting.dll

完整导出只有两项：

| 导出名称 | Ordinal | RVA |
|---|---:|---|
| InitNV | 1 | 0x00002B00 |
| SetNVCtrlPanel | 2 | 0x00002B60 |

该表没有明确含偏移、频率、锁频、功耗或温度关键词的名称。`InitNV` / `SetNVCtrlPanel` 不提供可从名称推导的参数、操作种类或持久化契约，不据此猜 NVIDIA 控制面板 setting ID。

## 4. 既有 GCUService P/Invoke 清单核对

只读来源：工作区 `.tools/official-read-investigation/gcu-service-topology-inventory-2026-11-16.txt`。

- 清单文件 SHA256：`5BA8D7F837D1E7E6F43FAB5D24DFC4C708551796C584BC4B3FE7C731A149099B`，本次前后读取一致。
- 清单首行记录的来源组件 SHA256：`6D310D08F5BFE852C430A0562035591057950672BEFEFCB9FBF25CC8A8F18BCE`，`component=Service`。这只是既有清单声明的来源，本任务未重新读取/加载 GCUService 二进制。
- 1169–1186 行：GPUInfoDLL 的 **18 条声明、18 个不同入口**，全部在本次 40 个命名导出中精确命中。
- 1187–1188 行：NVControlSetting 的 **2 条声明、1 个不同入口 SetNVCtrlPanel**，分别来自 `MyControlCenter.NVControlSetting` 和 `MyControlCenter.PowerOptionAPI`；均精确命中。不把两个调用方算作两个不同原生入口。

GPUInfoDLL 的 18 个已匹配入口：

```text
GetNVGpuCount
GetNVTemperature
GetNVGpuUsage
GetNVCoreFreq
GetNVMemFreq
GetNVPState
GetNVPhysicalRam
GetNVGpuInfo2
GetNvGpuThermalLimitInfo
SetNVPState
SetNVCoreFreqOffset
SetNVMemFreqOffset
SetNVGpuThermalPoliciesStatus
GetNVGpuWhisperMode2p0Support
SetNVGpuWhisperModeStatus
SetNVGpuWhisperModeSetting
SetNVGpuWhisperModeMinFps
GetNVHandle
```

此核对**仅限 module/entry 名称**；既有 HARDWARE_IMPORT 行没有参数签名和封送信息，本任务没有核对调用约定、ExactSpelling、参数类型/个数、返回值、设备句柄或结构布局。18/18 与 2/2 不能表述为调用兼容性或硬件验收通过。

## 5. 解析校验与实际执行记录

reader 对 DOS/PE 签名、e_lfanew、COFF/可选头与目录计数、节表、SizeOfHeaders/SizeOfImage、文件跨度、节 RVA/原始文件重叠、RVA 唯一文件映射、完整导出目录跨度、名称/地址/序号表长度、序号索引及溢出、命名重复/零地址、ASCII 名称长度与 NUL 终止、转发名范围进行边界校验。未知、虚拟无文件字节映射、歧义或越界均报错退出，不猜地址。读取名称有 4096 字节上限；超过上限失败，不截断伪造名称。

- 两次都只运行分析 reader，均退出 **0**。首轮是分类误报而非 PE 解析失败；第二轮修正规则后仍为 40/2 个导出，所有目标/清单哈希一致。
- 最终日志 `native-backend-reader-run-2026-11-16.txt` 记录 Python 参数、开始/结束时间、实际退出码和输出；不是软件/单测/编译结果。
- 最终 JSON 保存头/节信息、完整 42 个导出、相关名称、P/Invoke 行号/匹配以及读取窗口哈希。
- 静态回读/交付哈希记录在 `native-backend-verification-2026-11-16.json`。不宣称独立代理审查或动态验证；本任务未派生代理。
- 未对产品/UI 接口做任何实现；现有 Unavailable 适配器、null store、124 个未运行测试的状态不因本证据而改变。

## 6. 交付与 changed paths

本任务写集严格限制为以下新文件；首轮证据单独保留，根文档及主代理文件未由本任务写入。相对路径在此作为写集清单，主代理可统一同步根文档。

```text
.tools/official-read-investigation/native-backend-pe-exports-readonly-2026-11-16.py
.tools/official-read-investigation/native-backend-exports-2026-11-16.json
.tools/official-read-investigation/native-backend-exports-2026-11-16.txt
.tools/official-read-investigation/native-backend-reader-run-2026-11-16.txt
.tools/official-read-investigation/native-backend-verification-2026-11-16.json
.tools/official-read-investigation/native-backend-initial-reader-2026-11-16.py
.tools/official-read-investigation/native-backend-initial-exports-2026-11-16.json
.tools/official-read-investigation/native-backend-initial-exports-2026-11-16.txt
.tools/official-read-investigation/native-backend-initial-reader-run-2026-11-16.txt
docs/gcu-native-backend-exports-2026-11-16.md
```

完整导出列表见最终 TXT/JSON，不依赖以上名称类别过滤。此子任务到此停止，不继续尝试 ABI、加载 DLL、调用硬件或验证官方保存链路。
