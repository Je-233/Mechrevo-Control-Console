# 官方 GPU 调参入口有界反汇编（2026-11-16）

## 结论

本轮从导出名称推进到 x64 指令证据：锁频的指针读取、零/非零分支和句柄索引，偏移的1000倍换算及返回检查已定位。但这仍不是可调用的完整 ABI、单位/安全范围、解除恢复或官方三档同步契约，产品硬件能力继续禁用。

## 授权与工具

- 用户允许运行第三方静态分析器，不允许据此加载/执行官方目标。使用现有Python，参数 -I -B -X utf8，TEMP/TMP指向工程 .tools/build-environment/temp；不系统安装、不改PATH，不调用硬件。
- 固定wheel：iced_x86-1.22.0-cp311-abi3-win_amd64.whl，849660字节，SHA256：0C038FFB32220488F264F44B321D0062536E1290629A01008756E86669EB856D。只在 .tools/iced-x86 展开。ZIP路径、RECORD及48成员哈希/集合已核对。分析器自身被导入，官方DLL只读字节。
- 首次Python网络获取遇RemoteDisconnected、退出1，失败证据保留；随后PowerShell元数据/下载大小及哈希匹配，离线展开退出0。不虚构下载记录没有的exitCode字段。发布哈希匹配不是独立签名认证，发布页没有Trusted Publishing/provenance。
- 解码限已知导出所在PE runtime范围；主代理跟进5个direct-call包装根及普通非call分片，不追下级call、加载器、任意字符串或异常流。子代理分析不重叠的初始化/清理范围。
- decodeComplete只指所选范围字节和内部直接分支边界。runtime表会拆分逻辑函数，首轮41字节包装范围不能当完整函数；后续fragments补普通branch/fallthrough，间接目标仍未知。

## 官方文件

来源：C:/Program Files/OEM/机械革命电竞控制台/UniwillService/MyControlCenter。

| 文件 | 字节 | SHA256 |
|---|---:|---|
| GPUInfoDLL.dll | 2540264 | 28B7C6889EB45E0D62C07B293958F145F794A060056C5D48D96E67087A320FB5 |
| NVControlSetting.dll | 2766736 | 78F34095334469D5A1FCA117A271679872BFD4A0AA414D3650FE3D4F0B1AE22C |

## 六个调参导出

以下RVA均属于GPUInfoDLL.dll，右端不包含。共1147字节、256指令，无invalid指令/无效内部直接分支边界。

| 导出 | 区间 | 指令 |
|---|---|---:|
| SetNVGpuCoreLockFrequency | 0x86C0–0x8790 | 47 |
| SetNVGpuMemoryLockFrequency | 0x8A80–0x8B5D | 47 |
| GetNVCoreFreqOffset | 0x73A0–0x747F | 51 |
| GetNVMemFreqOffset | 0x7FD0–0x8076 | 39 |
| SetNVCoreFreqOffset | 0x8540–0x85E6 | 37 |
| SetNVMemFreqOffset | 0x9250–0x92F3 | 35 |

### 核心/显存锁频

- 核心0x86DF保存RDX，0x86F6读其指向32位值；0x86E2保存ECX用于全局句柄表索引。显存同形态。
- 结构头0x2030C。核心0x8713判断零值：零路径把[rsp+34h]/[rsp+4Ch]置零；非零路径将两字段置2，原输入写[rsp+3Ch]/[rsp+54h]，相伴字段置零。显存非零路径相伴字段为4，不能视为同一字段语义。
- 核心0x8748按index从0x244110表取句柄，0x8751调0x1B30；显存0x8B15/0x8B1E对应。范围内未见index越界、空指针或安全范围校验，也未见锁频输入乘1000，不能照搬偏移换算或认定MHz。
- 后端EAX==0时AL=1，否则经过另一个未展开call后AL=0。只是布尔样式返回，未确认原生bool宽度和完整ABI。
- **零值形成不同请求结构，不能推导它必然解除锁频、恢复旧状态或对当前RTX 3050 Laptop安全。** 字段尚无可信定义，不自行命名。

### 核心/显存偏移设置

- 0x8594/0x9286的imul eax,[rbx],0x3E8读第二参数所指32位值，乘1000写结构，再调0x1E70。核心头0x21CF8，显存0x11C94，仅记数值不猜版本兼容。
- 两setter都取全局[0x244110]首句柄，范围内未见使用传入ECX index，区别于锁频按index读取。不能仅凭托管index参数承诺多GPU选择。
- 后端状态零映射AL=1，否则AL=0。未见输入范围/乘法溢出检查。第二参数地址形态与上一轮bool(uint index, ref int offset)声明一致，但还不是完整原生ABI/单位/安全契约。

### 核心/显存偏移读取

- 两者将第二参数保存为指针，写32位结果；常量0x10624DD3乘法、算术右移6及符号修正是有符号除以1000的优化形态。尚未核对所读P-state/域和字段，不能正式认定MHz/kHz契约。
- 核心getter检查0x2BA0和0x14B0调用状态后，用首枚举句柄调0x1DA0；第一次查询返回数值-9则换头重查。0x744B之后直接换算、写结果、AL=1，**未见检查最终查询状态**。不能只凭返回真接受读数，尤其不能把错误路径零值/旧值当官方偏移。
- 显存getter用全局首句柄，0x802F明确检查查询EAX，非零失败，成功才换算/写结果。两getter不应视为同样可靠。

## 一层包装与分片

5根的13个不重复runtime区间共1067字节、267指令；首轮callee范围已包含，不重复计数。已见普通branch/fallthrough边覆盖，不包含间接目标、下级call及异常流。

| 根RVA | 区间 | 派发标识 | 缓存槽 |
|---|---|---|---|
| 0x1B30 | 0x1B30–0x1B59 / 0x1B59–0x1BE0 / 0x1BE0–0x1BF3 | 0x39442CFB | 0x2449E0 |
| 0x1DA0 | 0x1DA0–0x1DC9 / 0x1DC9–0x1E50 / 0x1E50–0x1E63 | 0x6FF81213 | 0x244A38 |
| 0x1E70 | 0x1E70–0x1E99 / 0x1E99–0x1F20 / 0x1F20–0x1F33 | 0x0F4DAE6B | 0x244A40 |
| 0x14B0 | 0x14B0–0x14D9 / 0x14D9–0x1560 / 0x1560–0x1573 | 0xE5AC921F | 0x244630 |
| 0x2BA0 | 0x2BA0–0x2CBF | 未命名初始化/计数样式 | 未生成ABI |

前四个包装调0x1280并检查状态；缓存空时通过[0x2444C8]间接调用取指针，再转发原输入call rbx（前三个调参包装为句柄/结构指针，枚举包装为输出缓冲/计数地址）；另有[0x2444D8]/[0x2444E0]可选前后调用，存在-3等返回。0x1280、实际指针和前后调用意义未核实，不命名为官方保存/通知链。

## 初始化/清理侧任务及公开表补充

侧报告：docs/gcu-native-gpu-cleanup-disassembly-2026-11-16.md。2导出+5直接目标+10新增分片，共1417字节、346指令；15交付及verification自身固定哈希已由主代理回读，范围不与tuning重复。
- _NvAPI_Unload调0x2CC0，外层EAX==0映射AL=1。包装递减计数后仍非零的分支可返回零而不进入间接清理；外层真不能证明已卸载，更不能证明解锁/恢复。
- NVControlSetting.dll的InitNV按0x1260、0x1460、0x15E0、0x1830调用，非零短路；0x11E0、实际指针、对象布局/资源生命周期未知，不能与另一DLL的unload拼成安全配对。

主代理随后只读NVIDIA官方nvapi_interface.h公开派发表（blob 2d1d252d222f1424c79e110958241361872a21cb），比对已见常量：

| 常量 | 当前公开表名称 |
|---|---|
| 0x6FF81213 | NvAPI_GPU_GetPstates20 |
| 0xE5AC921F | NvAPI_EnumPhysicalGPUs |
| 0xD22BDD7E | NvAPI_Unload |
| 0x0694D52E | NvAPI_DRS_CreateSession |
| 0x375DBD6B | NvAPI_DRS_LoadSettings |
| 0xDA8466A0 | NvAPI_DRS_GetBaseProfile |

InitNV后三个标识与NVIDIA DRS驱动配置接口相符，**不是锁频初始化或机械革命三档同步证据**。公开表名称匹配不证明本机间接指针身份/同版本行为。0x39442CFB/0x0F4DAE6B/0xD7C61344未获得权威名称，不依赖第三方私人API猜测。中间表在工具呈现中截断，未命中不当作全文件没有。
外部搜索入口HTTP404，另一次限定GitHub字段检索无结果，均未用于推断单位或能力不存在。

- [NVIDIA官方派发表](https://github.com/NVIDIA/nvapi/blob/main/nvapi_interface.h)
- [Microsoft x64调用约定](https://learn.microsoft.com/en-us/cpp/build/x64-calling-convention?view=msvc-170)
- [iced-x86发布页](https://pypi.org/project/iced-x86/1.22.0/)

## 真实功能的剩余条件

1. 锁频结构、单位、域、驱动/机型支持与范围。
2. 正确初始化、设备选择、并发约束及失败/取消/退出后的可验证恢复。
3. 区分保存值、驱动当前值与实际频率的可靠读回，不只依赖核心getter布尔值。
4. 官方办公/游戏/狂飙的保存、应用及UI通知链；设置驱动不等于三档同步。
5. CPU功耗接口与实际负载测量，未由GPU静态分析解决。

上述条件未核实前不接入产品，也不把0MHz草案当硬件解锁指令，不扩大动态连接/宿主测试。

## 执行与最终核对

6次静态decoder（tuning/callees/fragments、cleanup/calls/fragments）均退出0，离线展开退出0，首轮网络获取退出1。最终回读结果/日志与哈希，不运行产品测试；124入口仍未运行，没有构建/启动/连接/硬件调参/提交推送。
源码基线34、官方档案15、官方目标5及被动attempt marker已回读核对一致；包48项无额外文件。逐项见 .tools/official-read-investigation/native-gpu-disasm-verification-2026-11-16.json。文件级核对不等于全宿主零写入审计。UI/产品/三个Unavailable/null store不改。

关键新增结构：
- .tools/iced-x86/：原wheel、元数据、未修改unpacked分析包、README。
- .tools/official-read-investigation/native-gpu-disasm-*：获取/失败历史、自写有界reader、结果/分片、run/stdout/stderr、参考比对/verification。
- docs/gcu-native-gpu-disassembly-2026-11-16.md：主报告；docs/gcu-native-gpu-cleanup-disassembly-2026-11-16.md：不重叠侧报告，原交付不改。
- 根README.md/AGENTS.md同步实际阶段；前轮未下载结论保留为历史。
