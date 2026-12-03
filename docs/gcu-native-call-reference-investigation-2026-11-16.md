# 官方原生导入导出与调用引用调查（2026-11-16）

## 结论和授权范围

本轮完成了主 EXE/DLL 的有界 PE 元数据读取及导入引用字节候选清单，并由子代理独立完成两个显卡后端 DLL 的导出表读取。**新的实质线索是：GPUInfoDLL.dll 确实具有偏移读取/设置及明确名为 LockFrequency 的导出。**这只是名称与地址证据，不等于参数契约、硬件支持或官方同步已经验证。

仅执行工作区内的自写静态 reader；官方二进制只读，不加载/执行。不扫描任意用户字符串或解码凭据，不连接服务、查询进程/注册表、解壳、切换模式、调用硬件、安装、编译或运行产品测试。没有修改产品 src/tests、UI、三个 Unavailable 适配器或 null store。所有新增证据与文档均位于当前工作区。既有被动连接 attempt marker 保留，不再连接或猜身份。

## 1. 主程序的启动边界

固定读取已安装包目录：

C:\Program Files\WindowsApps\ControlCenter3_3.17.42.0_x64__qg9e98r30y5x0

- GamingCenter3_Cross.exe：22016 字节，AMD64/PE32+，没有 CLR 元数据目录；SHA256 03586D414F6C941D60ABD1E36E48073B62AFB735E38E0596B5905A517AB53649。
- GamingCenter3_Cross.dll：27214336 字节，AMD64/PE32+，没有 CLR 元数据目录；SHA256 1DFDEF17B561D6A461DCC5CDF79182878D725504714DE26417A082AAF6C035C4。

EXE 唯一静态导入为 GamingCenter3_Cross.dll!RHBinder__ShimExeMain；入口 RVA 0x8000 的 8 字节为 ff2502a0ffffcccc。入口处已知指令边界的前 6 字节构成间接跳转，目标为 RVA 0x2008 的该 IAT 槽；后面为两个 CC 字节。因此可以确认该 EXE 的入口是启动跳板，而不是从它的导出直接获取调参函数。

主 DLL 只有两个命名导出：

| 导出 | Ordinal | RVA |
|---|---:|---|
| DllGetClassObject | 1 | 0x01258F70 |
| RHBinder__ShimExeMain | 2 | 0x00E4A2F0 |

这些名称不提供 GCU 三档设置、偏移或锁频的公开契约。不能把启动/COM 入口当第三方调参 SDK。

DLL 有 196 个普通导入、0 个延迟导入，来自 14 个模块；包括 SharedLibrary.dll、mrt100_app.dll、kernel32.dll、ws2_32.dll、WinRT API 集合等。无直接名为 GPUInfoDLL.dll/NVControlSetting.dll 的静态导入。SharedLibrary 与 Rhp* 导入说明存在原生运行库依赖，但仅凭此及无 CLR 目录，不对具体编译技术作进一步认定。

## 2. 调用引用：只得到候选，不是调用链

reader 在可执行节中匹配 FF15/FF25 + disp32 指向已解析 IAT 的字节模式，最多保存每组 16 个样本；DLL 中有 194 组。读取到 65006 条 runtime function 范围，只用于关联候选所在地址范围，不是符号方法名或动态调用记录。

| 导入名 | IAT RVA | 候选 RVA | 候选数 |
|---|---|---|---:|
| WSAConnect | 0x00B753B0 | 0x0103E9E2 | 1 |
| WSASend | 0x00B753F8 | 0x01254F1A、0x0148AD9F | 2 |
| WSARecv | 0x00B75400 | 0x01255026、0x0148B60B | 2 |
| RoGetActivationFactory | 0x00B75468 | 0x0154FCCC | 1 |

**除前述已知 EXE 入口外，候选尚未核对指令边界。**不能据此说这些位置属于 GCU、MQTT、官方调参调用或第三方插件接口；不能以通用文件 API 推断命名管道。未见某个显式导入也不能证明不存在间接调用或动态加载。

完整导入/导出、节信息、候选及 RSDS 标识见 .tools/official-read-investigation/native-main-result-2026-11-16.json。RSDS 只记录 GUID 字节和 age，不输出 PDB 原路径。

## 3. 符号包补查：未完成

只读 PreinstallKit/GamingCenter3_Cross.UWP_3.17.42.0_x64.appxsym 的 ZIP 目录，唯一条目为 GamingCenter3_Cross.pdb，展开大小 152529920 字节、压缩大小 28339406 字节。读取在内存中进行，没有向官方目录或工作区外解压文件。

辅助 reader 在 MSF 目录映射检查处停止：ValueError: Multiblock directory map not supported，观察退出码为 1。它没有生成 native-symbol-result-2026-11-16.json，没有读取到 PDB identity/方法符号，也没有完成与主 DLL 的身份匹配或地址映射。

此为当前工具支持边界，不代表符号文件损坏。未取得可靠格式资料，不盲改跨块解析，不重复执行失败尝试。收尾静态审查另发现未执行的身份比较分支使用了整个字典相等，而 PE 记录带 kind 字段，后续若继续开发必须改为显式比较 GUID/age 并验证；本轮不使用该未验收分支作任何结论。辅助 reader 作为失败尝试保留，不是可用的通用 PDB 工具。

## 4. 显卡后端的新证据

独立子任务完整结果见 docs/gcu-native-backend-exports-2026-11-16.md。

GPUInfoDLL.dll 为 x64/PE32+，40 个命名/非零导出，0 个仅序号导出、0 个转发导出，全部落在可执行 .text；SHA256 28B7C6889EB45E0D62C07B293958F145F794A060056C5D48D96E67087A320FB5。

| 名称 | 目前可以说什么 | 不可以说什么 |
|---|---|---|
| GetNVCoreFreq、GetNVMemFreq | 存在读取频率命名导出 | 已获得实时值或单位已确认 |
| GetNVCoreFreqOffset、GetNVMemFreqOffset | 存在读取偏移命名导出 | 读取的是官方三档保存值 |
| SetNVCoreFreqOffset、SetNVMemFreqOffset | 存在设置偏移命名导出 | 设置后会更新官方档案/UI |
| SetNVCoreFreq、SetNVMemFreq | 存在普通频率设置命名导出 | 它们就是锁频接口 |
| SetNVGpuCoreLockFrequency | 明确锁核心频率命名，ordinal 20，RVA 0x86C0 | 已确认 ABI/初始化/解除/恢复或本机支持 |
| SetNVGpuMemoryLockFrequency | 明确锁显存频率命名，ordinal 23，RVA 0x8A80 | 已确认 ABI/初始化/解除/恢复或本机支持 |

既有 GCUService P/Invoke 清单中，GPUInfoDLL 的 18 条声明与此次导出名全部对应；NVControlSetting 的 2 条声明均对应同一个 SetNVCtrlPanel 导出。这是 module/entry 名称核对，不含参数、封送、返回值、调用约定或结构布局验证。偏移 getter、普通频率 setter 和两个 LockFrequency 入口不在该既有声明清单中，不能据此认定官方调用它们。

NVControlSetting.dll 为 x64/PE32+，仅 InitNV、SetNVCtrlPanel 两个命名导出；SHA256 78F34095334469D5A1FCA117A271679872BFD4A0AA414D3650FE3D4F0B1AE22C。未见功耗关键词命名导出，不证明内部没有功耗能力。GetGPUType 的跨词 tgp 首轮分类误报已纠正，保留原证据，不作为功耗接口。

## 5. 距离实际接入仍缺什么

- 锁频/偏移接口的参数个数、类型、ABI、单位、范围及设备句柄来源。
- 初始化顺序、成功/失败判定、硬件读回、解除锁频与原状态可靠恢复。
- 读到的偏移属于当前硬件还是某一保存档案，以及办公/游戏/狂飙映射。
- 官方 GCU 调用方与保存/通知路径；直接硬件设置不等于双向同步官方档案。
- CPU 功耗扫描的已核实安全接口、标定与恢复契约。

下一步有价值的静态调查对象是这些新导出的官方调用方、参数与初始化/解除链路，而不是再次试连接或直接加载 DLL。此处为后续建议，不是已实现功能或本轮硬件运行授权。

## 6. 回读验证与工程状态

收尾对既有基线做了新的只读哈希核对：34 个源码基线文件、15 个官方档案全部一致；上述 4 个官方 EXE/DLL 与分析记录一致。子代理 9 个交付文件的记录哈希全部匹配，另保留其 verification 文件并记录当前哈希。

主 reader 此前同轮两次执行退出 0；子任务两次静态解析退出 0，最终执行日志保留。PDB reader 是退出 1 的失败尝试，空 stdout 不当成功。本次收尾没有重新运行任何 reader/产品或测试，回读验证不能表述为构建、测试或硬件验收。124 个产品测试入口仍为未运行状态，真实读偏移/同步/锁频/CPU 调校仍未接通。

新增主报告与 native-main-verification-2026-11-16.json，并同步根 README.md、AGENTS.md 的当前阶段；产品和 UI 不改，不提交推送。

关键目录：src/ 和 tests/ 为原有产品与测试源码；docs/ 存静态调查报告；.tools/official-read-investigation/ 存只读 reader、解析结果、失败尝试与完整性记录。主文件集合为 native-main-*、native-symbol-*，子任务集合为 native-backend-*。
