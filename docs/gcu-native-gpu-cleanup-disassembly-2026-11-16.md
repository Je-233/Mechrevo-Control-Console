# GPU 初始化/清理导出有界静态反汇编（2026-11-16）

## 结论与边界

本侧任务仅分析 `GPUInfoDLL.dll!_NvAPI_Unload` 与 `NVControlSetting.dll!InitNV`，再补这两个导出的五个直接调用目标的相邻/分支目标 runtime 分片。**没有调用官方 DLL、硬件或服务；没有核实可用的初始化、解锁或恢复契约。** 两个 DLL 的流程不能拼成同一初始化/清理配对。

共享 reader 的 `--scope cleanup` 退出 **0**；自有 first-range 调用列表 reader 退出 **0**；自有分片补充 reader 退出 **0**。三次 stderr 均为空，退出码及执行窗口分别保存在对应 run JSON。首轮输出只读保留，没有修改共享 reader 或重复主代理负责的锁频/偏移/其 wrapper。

重要修正：`.pdata` runtime 行不是完整逻辑函数的保证。首轮 `decodeComplete` 只说明所选范围字节及内部直接分支边界完整，**不是整个函数 CFG 已闭合**。本次补充 10 个固定可达分片后，所选五组中的普通直接非 call 分支目标和末尾 fallthrough 均落在已解码指令边界；不跟进 call、不解析间接调用目标、不建模异常转移，仍不能称完整行为或硬件验收。

## 输入身份与运行方式

- 工作区：`D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块`。
- Python：`C:\Users\Je\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe`，参数 `-I -B -X utf8`。
- `TEMP`/`TMP`：工程 `.tools/build-environment/temp`；仅导入工程 iced-x86 分析器，不加载官方目标。
- iced-x86 1.22.0，wheel SHA256：`0c038ffb32220488f264f44b321d0062536e1290629a01008756e86669eb856d`。已获授权的下载/RECORD 48 成员清单由共享校验函数再次核对；本侧任务不下载、不安装、不改 PATH。
- 共享 reader SHA256（所有读取前后保持）：`B9885DC6E6B2CE45D76D204DB1ECFA929CBABED9D81A775037EB1C599844A96C`。
- 共享 PE helper SHA256：`509D80946676006213FC48C104BE6894F1D7288507C08B28B157318948478246`。

| 固定官方磁盘目标 | SHA256，三个分析读取窗口前后相同 |
|---|---|
| `C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\GPUInfoDLL.dll` | `28B7C6889EB45E0D62C07B293958F145F794A060056C5D48D96E67087A320FB5` |
| `C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\NVControlSetting.dll` | `78F34095334469D5A1FCA117A271679872BFD4A0AA414D3650FE3D4F0B1AE22C` |

这些仅是磁盘文件身份，不证明运行版本、设备支持或驱动状态。最终回读哈希及交付文件清单在 `native-gpu-disasm-cleanup-verification-2026-11-16.json`。

## 解码范围和分片

地址均为 **RVA**，不是文件偏移或实际可调用地址。所有新增片段均对应固定、唯一的 runtime 起止行，单段和单组均不超过 4096 字节。

| DLL / 入口或直接目标 | 首轮范围 | 本次仅补的可达分片 | 全组字节数 |
|---|---|---|---:|
| GPUInfoDLL `_NvAPI_Unload` | `0x98B0–0x98C3` | 无 | 19 |
| NVControlSetting `InitNV` | `0x2B00–0x2B59` | 无 | 89 |
| GPUInfoDLL `0x2CC0` | `0x2CC0–0x2CD0`，末尾普通指令继续 | `0x2CD0–0x2EED`、`0x2EED–0x2F30` | 624 |
| NVControlSetting `0x1260` | `0x1260–0x12D6`，含 ret | 无 | 118 |
| NVControlSetting `0x1460` | `0x1460–0x147E`，末尾 jne `0x1511` | `0x147E–0x14C7`、`0x14C7–0x1511`、`0x1511–0x151D` | 189 |
| NVControlSetting `0x15E0` | `0x15E0–0x15FE`，末尾 jne `0x1691` | `0x15FE–0x1647`、`0x1647–0x1691`、`0x1691–0x169D` | 189 |
| NVControlSetting `0x1830` | `0x1830–0x1855`，末尾 jne `0x18DC` | `0x1855–0x18DC`、`0x18DC–0x18ED` | 189 |

范围均为左闭右开。首轮两导出 108 字节 / 36 指令；首轮五目标第一片 231 字节 / 57 指令；补充片段 1078 字节；累计 **1417 字节**，小于 16 KiB。保留原始结果的 first-range `decodeComplete`，不改写其历史含义。补充结果通过 `firstRangeEvidenceSha256` 引用首轮固定哈希，首轮字节没有重新解码。

## `_NvAPI_Unload` 的精确线索

1. `0x98B4: call 0x2CC0`；`0x98B9: test eax,eax`；`0x98BB: sete al`。能确认外层将内部 EAX 为零转换为 AL=1；不能把 AL 的判定扩写成原生 bool 完整 ABI、设备已卸载或锁频已恢复。
2. 三分片补充后能看到状态检查、计数样全局字段和间接调用：`0x2D58: mov ecx,0xD7C61344; 0x2D5D: call rdx`；备用分支 `0x2D67: mov ecx,0xD22BDD7E; 0x2D6C: call [0x2444C8]`，返回值成为稍后调用的指针。这两个整数尚未用独立官方契约对应到函数名，不凭熟悉编号猜测。
3. `0x2D9A: dec dword ptr [0x244520]`，`0x2DA0: dec eax`，`0x2DA2` 写回 `[0x2444A0]`。如果减后仍非零，`0x2DAC` 清标志后跳 `0x2ED8`，此路径保留 EBX=0，外层可能返回 AL=1，但没有进入后面的间接清理调用。**返回“零/真”不能等同真正卸载完成，更不能等同解除 GPU 锁频。** 字段真实业务含义仍未核实。
4. `0x2DB9: lock xadd [0x2444A4],eax` 及多个错误/回退分支可见；`0x2DE8: call rdi` 与 `0x2E08: call rsi` 是关键间接调用，真实目标未知。没有因此宣称线程安全、并发契约或硬件恢复已验证。
5. 特定零返回/计数条件路径中，`0x2E48–0x2E56` 清 `[0x2444C8/0x2444C0/0x2444B8]`，`0x2E5D: call [0x1BA810]` 后可见更多全局字段清零；`0x2E63–0x2E93` 传地址 `[0x244530]`、EDX=0、R8D=`0x16C0` 并 `call 0x1929A0`。不命名未核实的 IAT 槽/内部 helper，不追系统加载器，不读取这些地址指向的字符串或数据内容。
6. `0x2F23: mov eax,ebx; ... 0x2F2F: ret` 是跨片返回收尾。其他分支可见 `0xFFFFFFFD / 0xFFFFFFFC / 0xFFFFFF2F / 0xFFFFFFFF` 状态值，但其官方错误名、适用条件和安全后果不猜测。

新增普通直接 call 只记录不追：`0x2D04/0x2F11 -> 0x191494`、`0x2E93 -> 0x1929A0`。间接槽 `[0x1BA810/0x1BA820/0x1BA828/0x1BA830]` 和寄存器目标均未解析到可靠实际符号。

这些线索支持“存在受状态/计数条件约束的内部清理路径”的有限静态结论；**未确认任何锁频解除、旧偏移回写、厂家默认恢复、读回或官方档案/通知同步**。没有从当前缺口反推官方完全没有这些能力。

## `InitNV` 的精确线索

- `0x2B0A` 保存传入 RDX 到 RDI；`0x2B0D` 保存 RCX 到 RBX。
- `0x2B10 -> 0x1260`，EAX 非零到 `0x2B19: xor al,al` 返回失败。
- `0x2B26: mov rcx,rbx; 0x2B29 -> 0x1460`，EAX 非零同样失败。
- `0x2B32: mov rcx,[rbx]; 0x2B35 -> 0x15E0`，EAX 非零同样失败。
- `0x2B3E: mov rcx,[rbx]; 0x2B41: mov rdx,rdi; 0x2B44 -> 0x1830`；`0x2B4E: test eax,eax; 0x2B50: sete al`。

因此只能确认调用顺序、失败短路、第一入参地址在后两个步骤被解引用、第二入参被保留到最后一步。原生声明、指针有效性/对象布局、句柄类型、分配释放责任仍未知，不生成调用封装或猜参数。

直接目标的补充分片揭示三个 **不同的数值标识派发**：

| 目标 | 指针缓存读取 / 条件派发 | 实际目标调用形状，非 ABI 声明 |
|---|---|---|
| `0x1460` | `0x1483` 读 `[0x266B20]`；空则 `0x149B: ECX=0x0694D52E; 0x14A0: call rax`，RAX 来源 `[0x2659E8]` | `0x14E8: RCX=RDI; 0x14EB: call rbx` |
| `0x15E0` | `0x1603` 读 `[0x266B30]`；空则 `0x161B: ECX=0x375DBD6B; 0x1620: call rax`，同样来源 `[0x2659E8]` | `0x1668: RCX=RDI; 0x166B: call rbx` |
| `0x1830` | `0x185A` 读 `[0x266C20]`；空则 `0x1872: ECX=0xDA8466A0; 0x1877: call rax`，同样来源 `[0x2659E8]` | `0x18B0: RDX=RDI; 0x18B3: RCX=RSI; 0x18B6: call rbx` |

三个派发包装均可见可选 `[0x2659F8]` 前置调用和 `[0x265A00]` 后置调用，携带同一数值标识及返回状态。其命名、意义、来源及真实函数指针仍未知，不当作官方保存/通知链。

`0x1260` 在范围内有三个未知间接槽 `[0x1C67E8] / [0x1C6848] / [0x1C6840]`，以及 `0x12A2 -> 0x11E0`。其余三个目标也调用 `0x11E0`（`0x1471/0x15F1/0x1848`），都不继续展开。虽有标志/计数操作和返回零检查，**还不能确认驱动初始化入口或其清理配对**。新片段中的 `0xFFFFFFFD` 仅记数值，不命名错误。

## 停止条件与产品状态

关键间接函数/派发表和 `0x11E0` 未核实；本轮在授权一层 direct-call + 同组分片范围内停止。没有扩大到其它导出、任意字符串、系统加载器或主代理的 tuning 分片。

没有修改产品源码、UI、三项 Unavailable 适配器或 null store；124 个产品测试入口未运行。本侧任务不做测试/编译/GUI/进程或注册表查询/凭据读取/连接/安装/提交推送，不写工作区外。限定文件哈希回读不是对全宿主零写入的审计。

## 本侧任务 changed paths

均在工程内新增；根 `README.md` / `AGENTS.md` 由主代理同步，本侧任务不写它们。其它现有报告、共享 reader/helper、wheel 和首轮主代理 tuning 输出不改。

- `docs/gcu-native-gpu-cleanup-disassembly-2026-11-16.md`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-2026-11-16.json`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-run-2026-11-16.json`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-stdout-2026-11-16.txt`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-stderr-2026-11-16.txt`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-calls-reader-2026-11-16.py`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-calls-2026-11-16.json`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-calls-run-2026-11-16.json`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-calls-stdout-2026-11-16.txt`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-calls-stderr-2026-11-16.txt`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-fragments-reader-2026-11-16.py`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-fragments-2026-11-16.json`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-fragments-run-2026-11-16.json`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-fragments-stdout-2026-11-16.txt`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-fragments-stderr-2026-11-16.txt`
- `.tools/official-read-investigation/native-gpu-disasm-cleanup-verification-2026-11-16.json`

辅助文件名核对有一次 shell 退出 1：请求的旧 metadata 别名不存在；随后读取已有 `native-gpu-contract-metadata-2026-11-16.json`，没有重跑失败分析器、读取官方额外函数或改变以上三项 decoder 的退出记录。
