# LockFrequency 官方消费者、初始化与解除名称静态核对（2026-11-16）

## 结论

**导出名 ≠ ABI ≠ 实际硬件验证。** 本独立侧任务找到一个应保留的解除/清理名称线索：GPUInfoDLL 的完整导出表有 `_NvAPI_Unload`。它只是名称，不能证明它会解除核心/显存锁频、恢复旧参数或与官方保存同步。`InitNV` 属于另一个 DLL（NVControlSetting），也不能当作 GPUInfoDLL 锁频的初始化契约。

4 个明确限定的官方消费者 EXE 均有可读 CLR 元数据；完整扫描这四份元数据的 MethodDefinition 名、MemberReference 名及所有 P/Invoke 入口名，未命中核心/显存锁频 Get/Set、InitNV、限定 NvAPI 初始化/卸载或 GPU/NV 相关解除名称。没有获得新锁频消费者、参数签名、初始化顺序、解除值、支持检查或恢复路径，**到此停止**。不推断 ABI，不猜以 0/负数解除，不把卸载与解除锁频混为一谈。

## 1. 授权、分工与读取边界

- 工作区：`D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块`。
- 首先读取根 README.md、AGENTS.md 及既有 `docs/gcu-native-backend-exports-2026-11-16.md`；其功能与安全门禁作为本任务约束。根 README/AGENTS 的长输出存在显示截断，具体任务边界也由用户完整提供的指令约束；没有据此扩大权限。
- `.tools`、`.tools/official-read-investigation`、`docs` 未发现 README.md；官方目录有界遍历的 40 个目录也未发现 README.md。
- 主代理负责 GCUService 的 GPUTypeClass/NVControlSetting 参数签名与限定 wrapper。本任务**没有重新打开 GCUService EXE**，仅复用先前清单中的名称；不复查这些签名或任何 wrapper/失败方法体。主代理传来的偏移签名不是本任务独立结果，也不是锁频 ABI。
- 仅新增本报告与 `native-lock-consumers-*` 文件。不改 src/tests、UI、根文档、既有 reader、既有失败证据、官方文件或依赖；根文档由主代理统一同步。不创建工作树、不提交推送、不派生新任务。
- 未加载/执行官方 DLL/EXE，未做硬件调用、服务连接、GUI、注册表/进程查询、凭据值读取、任意用户字符串扫描、解壳、安装、网络、构建或产品测试。原 124 产品测试入口未运行，三个 Unavailable 适配器与 null store 不改。
- 文件全字节快照只用于 SHA256 和 PEReader/PE 表读取；语义读取仅结构化名称表、PE 头、导入/导出、CodeView 定位记录。未读 #US、常量表、方法体、自定义属性值或 PDB 内容。官方用户档案仅目录/文件名枚举，未读文件内容。

## 2. 优先复用既有名称证据

检索 7 个指定工作区 TXT inventory，共 3290 行（不同清单覆盖有重叠，不代表 3290 个独立方法）：

- defaulttool-inventory-2026-11-16.txt
- gcu-bridge-topology-inventory-2026-11-16.txt
- gcu-client-package-inventory-2026-11-16.txt
- gcu-service-topology-inventory-2026-11-16.txt
- server-bridge-inventory-2026-11-16.txt
- server-library-inventory-2026-11-16.txt
- server-service-inventory-2026-11-16.txt

只在 METHOD/HARDWARE_IMPORT/COMMUNICATION_REFERENCE/TYPE/MEMBER_REFERENCE/PINVOKE/IMPORT 格式行检索；每份清单 SHA256 与行数保存在 discovery JSON，前后哈希一致。名称精确匹配采用大小写敏感 token 边界：

```text
GetNVGpuCoreLockFrequency
GetNVGpuMemoryLockFrequency
SetNVGpuCoreLockFrequency
SetNVGpuMemoryLockFrequency
InitNV
_NvAPI_Unload
```

另外限定检查 NV/Gpu 与 Unlock、Uninit、Unload、Reset…Lock/Freq、Restore…Lock/Freq 同名组合；均未命中。既有 inventory 本身是此前有界筛选产物，负面结果**只适用于其已输出的名称行**，不能宣称 GCUService 或全部官方组件不存在对应实现。

discovery 首次日志汇总写出 `exact/name hits=1`，这是 PowerShell 数组成员枚举返回 null 后 `@(null).Count` 的展示误计；7 份 JSON 的 matches 数组均为空，实际命中为 **0**。保留原 reader/日志，不重跑或伪改原证据；verification 按 JSON 数组逐项计数核实。

## 3. 官方目录名与头文件/SDK/符号覆盖

在 `C:\Program Files\OEM\机械革命电竞控制台` 进行有界目录/文件名遍历：上限深度 6、128 目录、5000 文件，实际 40 目录、266 文件，0 重解析/深度跳过。记录全路径、文件长度，不读用户档案值，不解包 PreinstallKit/ZipFiles 中任何归档。

- 展开的目录中未找到 `.h`、`.hpp`、`.lib`、`.pdb` 或 `.md/.txt/.pdf/.chm/.html/.doc/.docx` 头文件/说明文件名称。
- 宽名称筛选仅命中 `System.Net.WebHeaderCollection.dll` 和 `IntelOverclockingSDK.dll`：前者因 Header 子串误入候选，不是厂商头文件；后者是 CPU SDK 名称，不属于本任务，不打开或进一步分析。
- 未找到同版本 GPUInfoDLL/NVControlSetting 厂商头文件、SDK 文档或 PDB 实体。该否定范围仅限安装目录已展开文件名，**不覆盖归档内部、其他安装位置或外部符号服务**；本任务没有网络访问。
- 目录中消费者 EXE 候选共 5 个。GCUService.exe 留给主代理，本任务选其余 **4 个**，未超过 8 文件限额；后端两个 DLL 只做 PE 表和 RSDS，不算消费者 EXE。

## 4. 四个消费者元数据扫描

共同目录前缀为 `C:\Program Files\OEM\机械革命电竞控制台\`，精确文件如下，均 HasMetadata=True；前三项 PE 头为 AMD64/PE32+，OutputDiskInfo.exe 为 I386/PE32（这里只报告磁盘 PE 头，不推断实际运行位数）：

| 相对官方根路径 | 程序集版本 | MethodDefinition | MemberReference | P/Invoke 声明数 | 目标命中 |
|---|---|---:|---:|---:|---:|
| DefaultTool/DefaultTool.exe | 3.0.0.11 | 1258 | 930 | 40 | 0 |
| UniwillService/GCUBridge.exe | 1.0.1.10 | 193 | 442 | 20 | 0 |
| UniwillService/MyControlCenter/OSDTpDetect.exe | 1.1.0.6 | 161 | 259 | 5 | 0 |
| UniwillService/MyControlCenter/OutputDiskInfo.exe | 1.0.0.1 | 28 | 53 | 1 | 0 |
| 合计 | — | 1640 | 1684 | 66 | 0 |

使用已安装 PowerShell 7 内置 .NET PEReader/MetadataReader，逐个读取上述两个名称表及全部 P/Invoke 的 entry 名。除第 2 节名称外，本次精确名称集合还含 `_NvAPI_Initialize`、`NvAPI_Initialize`、`NvAPI_Unload`。解除组合规则同第 2 节。没有输出无关 P/Invoke 参数或签名，没有解析任何方法体，先前 DefaultTool/GCUBridge 的失败方法体未重试。

这些阴性结果不是“官方无消费者”：未覆盖其他 DLL、包内其他组件、动态 GetProcAddress 名称、反射/委托构造、按序号调用、方法体内部调用或运行中的实际调用链。

## 5. 原生后端名字与 RSDS

仅复用已有经边界校验的 `native-backend-pe-exports-readonly-2026-11-16.py` 的 PE helper（SHA256 `509D80946676006213FC48C104BE6894F1D7288507C08B28B157318948478246`）。新 reader 用 runpy 的非 __main__ 名载入**自写分析模块**，未执行其 main，未加载任何官方模块；新增有界普通/延迟导入名称表读取，不自制指令猜参。完整导出表与既有导出 JSON 核对相同。

| 后端 | 命名导出 | 普通导入 | 延迟导入 | 相关名称 |
|---|---:|---:|---:|---|
| GPUInfoDLL.dll | 40 | 584 | 0 | SetNVGpuCoreLockFrequency、SetNVGpuMemoryLockFrequency、_NvAPI_Unload |
| NVControlSetting.dll | 2 | 575 | 0 | InitNV、SetNVCtrlPanel（后者仅既有全表名） |

- 核心锁频：ordinal 20、RVA `0x000086C0`；显存锁频：ordinal 23、RVA `0x00008A80`，与原证据相同。
- 新核对清理名称：`_NvAPI_Unload`，ordinal 40、RVA `0x000098B0`。**卸载名不等于解除锁频/恢复实现。** 两个 DLL 的完整命名导出未找到锁频 Get 名或 NV/Gpu 相关 Unlock/Uninit/Reset…Lock/Freq/Restore…Lock/Freq 名。不能据此否定某个 setter 的隐藏解除语义或内部方法存在，但也不能猜这些语义。
- `InitNV`：NVControlSetting ordinal 1、RVA `0x00002B00`。GPUInfoDLL 完整命名导出没有 InitNV、NvAPI_Initialize 或 _NvAPI_Initialize。不同 DLL 的名字不能串成已验证初始化顺序。
- 两者普通导入都仅指向同一组 15 个 Windows 系统模块；没找到上述锁频/初始化/解除入口的静态导入名称。两者有 `KERNEL32.dll!LoadLibraryW/LoadLibraryExW/GetProcAddress/FreeLibrary` 名称，不等于本任务调用了它们，也不证明它们用于 NVIDIA。未读取动态库名字/函数名字符串，静态导入缺席不能排除动态解析。

PEReader 读取 CodeView 后，静态回读其指针定位的 RSDS magic/GUID/age；只输出 PDB basename，不输出开发机完整路径，不打开 PDB：

| 后端 | RSDS PDB basename | GUID | age |
|---|---|---|---:|
| GPUInfoDLL.dll | GPUInfoDLL.pdb | 9a4b9c6c-c5e8-4c5f-aadf-8bdcbeda125b | 1 |
| NVControlSetting.dll | NVControlSetting.pdb | 9262b811-ffc6-4c1a-ba96-1c52779a8120 | 1 |

四个消费者的 CodeView 定位记录也保存在 metadata JSON（均 age=1）。**定位记录存在不等于找到或匹配同版本 PDB**。本任务未运行旧 native-symbol 失败 reader、未解 PDB、未反汇编；没有现成指令证据即不猜参数。

## 6. 实际运行、异常保留与哈希

- `native-lock-consumers-discovery-2026-11-16.ps1`：执行 1 次，退出 0；名称发现及源文件基线，日志汇总误计已在第 2 节说明。
- `native-lock-consumers-metadata-2026-11-16.ps1`：执行 1 次，退出 0；4 个消费者完整名称扫描、两个后端 CodeView，failures=0。
- `native-lock-consumers-backend-names-2026-11-16.py`：首次通过 WindowsApps `python.exe` 别名未启动，shell 报 StandardOutputEncoding/重定向异常；日志 exit_code 留空，**不能说 reader 退出 0 或解析失败**。保留原日志。随后通过 Codex 提供的已安装 bundled Python，用同一 reader `-I -B -X utf8` 执行 1 次，退出 0。没有安装 Python 或修改 PATH，未重跑旧失败 reader。
- `native-lock-consumers-verification-2026-11-16.py`：仅做交付 JSON/日志/原始 RSDS/固定来源哈希回读，不是产品测试。其实际退出记录及检查细节保存在 verification JSON/log。
- 34 个 src/tests 文件与 discovery 基线逐项回读；7 份旧 inventory、原导出 JSON、复用 helper 及 6 个官方二进制身份均记录前后哈希。首轮新证据哈希在 verification JSON 的 deliveryFiles；随后报告修正 OutputDiskInfo.exe 的 PE 头说明（I386/PE32，而非 AMD64/PE32+），原 verification/日志只读保留，原报告哈希明确作为历史。最终全部交付哈希和这项单文件文字修正记录在 native-lock-consumers-delivery-hashes-2026-11-16.json；该最终清单不含自哈希，也不宣称全宿主零写入审计。

消费者 SHA256：

```text
DefaultTool.exe  C045A8D498D3EA7F2F04904CAF1A7EE0FA47EFFE2E7ACEE34AABE71476E24EE0
GCUBridge.exe    CF40A0F56D0AA48D7C4FE667A701C7FC212D323BC67376D63AFB003D5FB872DD
OSDTpDetect.exe  E58DFC1C910926A8E5ED13E6766DA81390BE49CD8C9AA3AF9E348CCCE7F2F021
OutputDiskInfo.exe 44AE388847E9149BA40114EEDEEA7E97CC9D5C5D8B877CBFCC8F6023D708DE32
GPUInfoDLL.dll  28B7C6889EB45E0D62C07B293958F145F794A060056C5D48D96E67087A320FB5
NVControlSetting.dll 78F34095334469D5A1FCA117A271679872BFD4A0AA414D3650FE3D4F0B1AE22C
```

## 7. Changed paths（仅此写集）

以下相对于本报告第 1 节工作区；完整路径与最终 SHA256 保存在 native-lock-consumers-delivery-hashes-2026-11-16.json，未覆写其他任务文件：

```text
.tools/official-read-investigation/native-lock-consumers-discovery-2026-11-16.ps1
.tools/official-read-investigation/native-lock-consumers-discovery-2026-11-16.json
.tools/official-read-investigation/native-lock-consumers-discovery-run-2026-11-16.txt
.tools/official-read-investigation/native-lock-consumers-metadata-2026-11-16.ps1
.tools/official-read-investigation/native-lock-consumers-metadata-2026-11-16.json
.tools/official-read-investigation/native-lock-consumers-metadata-run-2026-11-16.txt
.tools/official-read-investigation/native-lock-consumers-backend-names-2026-11-16.py
.tools/official-read-investigation/native-lock-consumers-backend-names-2026-11-16.json
.tools/official-read-investigation/native-lock-consumers-backend-names-run-2026-11-16.txt
.tools/official-read-investigation/native-lock-consumers-backend-names-retry-run-2026-11-16.txt
.tools/official-read-investigation/native-lock-consumers-verification-2026-11-16.py
.tools/official-read-investigation/native-lock-consumers-verification-2026-11-16.json
.tools/official-read-investigation/native-lock-consumers-verification-run-2026-11-16.txt
.tools/official-read-investigation/native-lock-consumers-delivery-hashes-2026-11-16.json
docs/gcu-native-lock-consumers-2026-11-16.md
```

目前没有新 ABI/解除/初始化契约来源，不能启用锁频或同步。到此停止，不扩到 CPU，不做连接、试参或真实硬件探测。