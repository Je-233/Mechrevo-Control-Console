# 显卡偏移参数与调用方静态核对（2026-11-16）

## 1. 实际结论

本轮从官方 GCUService.exe 的 CLR 元数据读到了偏移设置 P/Invoke 的参数声明：**核心/显存偏移设置均为托管 bool(uint index, ref int offset)，并非之前只知道的函数名。**没有获得锁频接口签名，不能照搬偏移 setter 的签名给 LockFrequency 使用，也没有确认单位、安全范围、读回、解除/恢复或官方档案同步。

产品/UI 不改；三个 Unavailable 适配器和 null store 保留。124 个产品测试入口仍未运行。没有运行官方程序、加载官方 DLL、硬件调用、连接服务、安装、编译或产品测试；所有写入只在本工程。

## 2. 来源与覆盖

来源 C:/Program Files/OEM/机械革命电竞控制台/UniwillService/MyControlCenter/GCUService.exe，1583848 字节。

SHA256：6D310D08F5BFE852C430A0562035591057950672BEFEFCB9FBF25CC8A8F18BCE。

使用平台 System.Reflection.Metadata/PEReader，在内存中读取固定类型 MyControlCenter.GPUTypeClass 与 MyControlCenter.NVControlSetting 的方法/签名、P/Invoke ImportAttributes、Parameter 元数据及 marshal blob。记录 GPUInfoDLL 的 18 条声明与 NVControlSetting 的 1 条声明；这不是整个程序集的所有导入（既有清单另有 PowerOptionAPI 的同名 SetNVCtrlPanel，不在本次类型写集）。

为了保留 class 签名的可解释性，结果包含 TypeDef/TypeRef 的名称/token 字典，不读取用户字符串堆、任意资源、常量或凭据字面量。没有运行目标的初始化器或反射调用目标方法。

## 3. 参数声明证据

下表为**官方托管声明的可读转写，不是新增可调用 C# 封装，也不是已验证的原生头文件**。

| 原生入口名 | 官方托管声明形状 | 签名 blob |
|---|---|---|
| SetNVCoreFreqOffset | bool(uint index, ref int CoreclockOffset) | 000202091008 |
| SetNVMemFreqOffset | bool(uint index, ref int MemclockOffset) | 000202091008 |
| GetNVCoreFreq | bool(uint index, ref uint clock) | 000202091009 |
| GetNVMemFreq | bool(uint index, ref uint clock) | 000202091009 |
| GetNVGpuCount | bool(ref uint count) | 0001021009 |
| GetNVHandle | void() | 000001 |
| SetNVCtrlPanel（NVControlSetting 类型） | void(byte Status) | 00010105 |

解释依据为原始签名及当前平台 SignatureTypeCode：Void=01、Boolean=02、Byte=05、Int32=08、UInt32=09、ByReference=10；方法头 00 为这些静态声明，下一项为参数个数。SetNVCoreFreqOffset 的 00 02 02 09 10 08 分别对应方法头、两参数、bool 返回、uint 第一参数、ref int 第二参数。

GPUInfoDLL 的全部 18 条声明均记录 CallingConventionStdCall（数值 768）和 PreserveSig。所选 19 条声明的参数均没有显式 marshal descriptor，ParameterAttributes=None；偏移第二参数为 ByReference，并未标记 Out。没有显式声明不能自动推出原生 bool 宽度、结构布局、失败码语义或实际 x64 ABI 兼容性。

重要限制：
- ref int 表明是有符号 32 位整数的引用；可能被被调函数修改，不能当普通 int 或只写 out 参数。是否真的改值仍未知。
- index 是 uint，并未确认有效范围或哪一个编号对应用户的独显；不能固定为 0。
- GetNVCoreFreq/GetNVMemFreq 是频率读取命名声明，不是偏移读回；同一 DLL 中存在的偏移 getter 没有在这些托管声明中出现。
- GetNVHandle 在这里是 void()，不能猜它返回可传入锁频函数的设备句柄。
- SetNVCtrlPanel 的 byte 参数只说明声明类型，不推断 setting ID 或操作语义。
- 函数/参数名称没有提供 MHz 单位换算证据、合法范围或 0 的“解除/恢复”语义。

## 4. 调用方探测的停止边界

元数据同时记录了 GPUTypeClass 的 SetGpuCoreFreqOffset、SetGpuMemFreqOffset、SetGpuCoreFreqOffsetValue、SetGpuMemFreqOffsetValue、GetNvGpuHandle、GetGpuHandle、.ctor/.cctor 等方法。名称存在不证明相互调用或初始化顺序。

仅对此前未尝试的精确方法 MyControlCenter.GPUTypeClass::SetGpuCoreFreqOffset 做 **1 次** body-header 探测，固定 token 0x06000B04、RVA 360508、签名 20010208。PEReader.GetMethodBody 返回 MethodInvocationException / BadImageFormatException，状态 body_header_unreadable_stop_without_retry，分析程序退出 3。

未得到可靠 IL，不读取字符串或解码指令，未继续探测同组件其他 wrapper/构造器、未重跑此前 GCU 方法或符号文件失败路线。不能由此断言源文件损坏、具体保护方式或真实执行逻辑；可确认的只是此静态工具不能正常读取该方法体。

已有清单存在 MyFanManager_RamFan1p5 的 WriteProfileToJson、RestoreCurrentProfile、UpdateStatusToClient 等方法名，但无法把它们和偏移 wrapper 连成可信调用链。因此不会直接改官方 JSON，也不会把硬件 setter 冒充三档同步接口。

## 5. 锁频消费者独立调查

子代理已完成 4 个指定消费者 EXE（DefaultTool、GCUBridge、OSDTpDetect、OutputDiskInfo）的 1640 个方法名、1684 个成员引用名及 66 条 P/Invoke 的限定检索，目标命中 0、读取失败 0。7 份旧清单的限定名称检索也无命中。展开检查 40 个目录、266 个文件名未找到 GPU 厂商头文件/SDK说明/PDB 实体；未查看归档内部或所有 DLL，不能推断全官方程序没有消费者。

GPUInfoDLL 存在 _NvAPI_Unload（ordinal 40、RVA 0x98B0），只能称清理名称线索，不等于解除锁频；另一个 DLL 的 InitNV 也不能拼成锁频初始化流程。两个后端 RSDS 标识可读，但没有匹配同版本 PDB。完整范围/异常与停止记录见 docs/gcu-native-lock-consumers-2026-11-16.md。主代理回读最终交付清单的 14 项文件哈希全部一致，没有重跑子任务 reader，也没有启用产品接口。

## 6. 执行与边界记录

- native-gpu-contract-metadata-2026-11-16.ps1：本轮运行一次，退出 0；解析结果 JSON 与空 stderr、run JSON 留存。
- native-gpu-contract-wrapper-probe-2026-11-16.ps1：本轮运行一次，退出 3；失败结果与 run JSON 留存，不称成功调用链。
- 两个 reader 的官方源文件前后哈希相同。收尾完整性记录见 native-gpu-contract-verification-2026-11-16.json。
- 首次启动分析 shell 时，为取得当前 PowerShell 路径使用了一次 Get-Process -Id $PID，只查询当前分析 shell 自身，未查询官方进程；这不是二进制静态读取范围内的必要动作，后续改用 $PSHOME，不再查询进程。没有通过该动作启动/停止官方程序。
- 哈希只能证明列出的文件未变，不是全宿主写入审计；静态 reader 的退出码不代表编译、测试或硬件验收。

关键目录与新增文件：src/、tests/ 为原产品；docs/ 存报告；.tools/official-read-investigation/native-gpu-contract-* 存两个 reader、参数/失败结果、实际运行及完整性记录。根 README.md/AGENTS.md 同步当前阶段，不提交推送。
