# GPU bool 返回 ABI 与偏移读回侧审（2026-11-16）

## 结论与范围

**目前不能安全生成或启用可调用 GPU 封装。**现有证据只支持“两个偏移 setter 在官方托管元数据中声明 bool 返回”和“六个原生导出在可见分支中写 AL=0/1”，不支持“原生 ABI 已确认、默认 bool 封送兼容、ret 时返回值已确认、返回真即获得有效读回”。

本轮只回读工程内两份既有 JSON 与两份相关报告，并只读 Microsoft Learn 文档。没有重跑反汇编器、元数据 reader、测试或编译，没有导入分析器/加载官方目标、查询进程/注册表/凭据、连接服务或硬件。没有研究 NVIDIA 公共头文件、单位或结构字段；这些留给主代理。根 README.md/AGENTS.md 已先读，进入 docs、.tools、.tools/official-read-investigation 前检查相应 README.md，均未发现。按专项写集，只新增本报告及配套 JSON，根文档由主代理整合。

## 1. 托管声明：能确认什么，不能确认什么

来源为现有 native-gpu-contract-metadata-2026-11-16.json 的 imports，而非本轮重新读取官方二进制。

| 声明 | 既有证据 | 本轮可确认 |
|---|---|---|
| SetNVCoreFreqOffset | signatureHex=000202091008，token=100666089 | 官方托管声明形状为 bool(uint index, ref int CoreclockOffset) |
| SetNVMemFreqOffset | signatureHex=000202091008，token=100666090 | 官方托管声明形状为 bool(uint index, ref int MemclockOffset) |
| 两个 setter 的实现/导入标志 | PreserveSig / CallingConventionStdCall（768） | 是这些托管声明记录的标志，不是原生 bool 宽度证明 |
| 两个 setter 的 parameters | 仅 sequence=1、2；attributes=None；marshalHex=null | 这些参数行未记录显式封送描述符，不能把它们当成返回位描述符 |

签名中 Boolean=02 是**托管返回类型**；它不编码原生端采用 1 字节 C-style bool 还是 4 字节 Win32 BOOL。该 JSON 没有两个 setter 的 sequence=0 返回行，也没有独立 returnMarshal 字段；本轮不读取 reader 或重新探测元数据，因此只能说“现有交付未记录显式返回封送”，不把参数 marshalHex=null 偷换成“已独立证明返回位没有 MarshalAs”。

GetNVCoreFreqOffset、GetNVMemFreqOffset、SetNVGpuCoreLockFrequency、SetNVGpuMemoryLockFrequency **没有出现在所选 imports 中**。这不是全程序集/所有消费者无声明的证明，更不能把两个 setter 的 bool 签名复制给它们。已有 GetNVCoreFreq/GetNVMemFreq 声明不是偏移 getter。

PreserveSig 与 HRESULT 签名转换/异常处理有关，不会把 bool 自动变成 I1，也不替应用校验读回。Microsoft 文档将该选项与 bool 的封送选择区分开来。[PreserveSig 官方说明](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.dllimportattribute.preservesig?view=net-10.0)

## 2. Microsoft 文档给出的兼容性边界

- 在普通、未禁用 runtime marshalling 的 P/Invoke 默认规则下，System.Boolean 对应 Win32 BOOL；UnmanagedType.Bool 是 4 字节、零为假、非零为真。这个条件不能无证据推广到禁用 runtime marshalling 或所有源生成互操作路径。[默认类型封送](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/type-marshalling)、[UnmanagedType 定义](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.unmanagedtype?view=net-10.0)
- UnmanagedType.I1 可用于 1 字节 C-style bool；MarshalAs 可作用于返回值。因而只有**先确认原生返回 ABI**，才有理由讨论返回位 I1 等表达。给声明增加“return: MarshalAs(UnmanagedType.I1)”不是本轮结论，也不是可以先试用的修复。[I1 定义](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.unmanagedtype?view=net-10.0)、[MarshalAs 返回值适用范围](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.marshalasattribute?view=net-10.0)
- Microsoft x64 ABI 使用 RAX 返回可容纳的标量，但返回类型不用的寄存器位是未定义的；RAX 又属于易失寄存器，跨 call 的保留需要额外可证明依据。若真实返回只占低 8 位，不能要求 EAX 的其余 24 位清零。[x64 Return values / Caller-callee saved registers](https://learn.microsoft.com/en-us/cpp/build/x64-calling-convention?view=msvc-170)
- x64 上编译器接受但忽略 __stdcall；托管声明的 StdCall 记录不能解决 bool 返回宽度差异，也不能证明特殊内部 helper 的寄存器保留约定。[__stdcall 官方说明](https://learn.microsoft.com/en-us/cpp/cpp/stdcall?view=msvc-170)

**推论而非本机实测：**把仅定义低 8 位的返回当成 32 位 BOOL 消费，存在把“低字节为 0”误判为真的风险。例如假设 EAX 为 0xFFFFFF00，则 AL=0，但 32 位值非零。这里的数值仅解释风险，不是实际失败码、现场寄存器值或已经复现的官方 bug。反过来，看到 mov al,1 也不能单独断言源码类型必定是 C++ bool，而不是 byte/其他返回约定。

## 3. 原生指令锚点：AL 赋值不等于 ret 处保证

以下均直接转录现有 tuning JSON；所有 RVA 属于该 JSON 记录的 GPUInfoDLL.dll，未重跑解码。0 的赋值字节是 32c0（xor al,al），1 的赋值字节是 b001（mov al,1）。

| 导出 | AL=0 RVA | AL=1 RVA | 随后 call 0x1915B0 的 RVA | ret RVA |
|---|---|---|---|---|
| SetNVGpuCoreLockFrequency | 0x8769 | 0x876D | 0x877A | 0x878F |
| SetNVGpuMemoryLockFrequency | 0x8B36 | 0x8B3A | 0x8B47 | 0x8B5C |
| GetNVCoreFreqOffset | 0x7464 | 0x745E | 0x7471 | 0x747E |
| GetNVMemFreqOffset | 0x8042 | 0x8059 | 0x8068 | 0x8075 |
| SetNVCoreFreqOffset | 0x85C7 | 0x85CB | 0x85D8 | 0x85E5 |
| SetNVMemFreqOffset | 0x92D4 | 0x92D8 | 0x92E5 | 0x92F2 |

重要新边界：**六个导出都在上述 AL 赋值之后、ret 之前调用 0x1915B0。**该目标不是这六个已选范围之一，现有 JSON 只记录其目标 runtime 区间，没有该目标的指令体；顶层还有 unfollowedDirectCalls=true。不能只按外形把它命名为某个已确认运行库 helper，更不能假定它保留 AL/EAX。依据 x64 的易失寄存器规则，当前“AL=0/1”应精确表述为**已见赋值点**，而不是已证明函数退出值。这里也没有证明 helper 确实改坏返回值。

此外，四个 setter 的失败分支及显存 getter 的失败分支在清 AL 前先 call 0x1310；该目标同样不在此 tuning 结果的函数体覆盖中。不能假设它返回的 EAX 为零或仅含低 8 位；xor al,al 只清低字节，不清完整 EAX。即便以后另有证据证明尾部 helper 保留返回值，这个失败路径的高位问题仍需单独核对。

部分成功路径先 test eax,eax 并按零分支执行 mov al,1，在该赋值点可以形成 EAX=1；这不等于所有返回路径均产生规范 32 位 BOOL。两 getter 在成功输出路径可见右移后的 EAX 再写 AL=1，也不能弥补失败路径和尾部调用缺口。

所有 selected ranges 的 decodeComplete=true 仅是既有有界解码结论，不能扩大为“所有 callee、副作用、异常流或完整 ABI 已验证”。本轮没有重跑、累计新的解码指令数。

## 4. 读回真实性是另一道独立门槛

### 核心偏移 getter

- 0x7427 调用 0x1DA0；0x742C 仅与数值 -9 比较，0x742F 在不等时直达 0x744B。这个分支不是“最终状态等于成功值”的完整检查。
- 回退分支 0x7446 再调 0x1DA0，随后 0x744B 即覆盖 EAX 并进入输出计算；两条最终查询路径都未见最终成功/失败门禁。
- 0x745E 写 AL=1，0x7460 的 8913 将 EDX 写入输出指针。**即使先假设 bool ABI 和尾部保留全部正确，也不能从这一真值推导最终查询成功。**不能把路径产出的零值、旧值或其他未核实输出接受为可信偏移。
- 提前失败分支 0x7464 写 AL=0，没有在可见分支中写输出指针。不能承诺失败后输出自动归零，也不能拿调用前预填的 0 当有效回读。

### 显存偏移 getter

- 0x802A 调 0x1DA0，0x802F 的 85c0 检查 EAX，0x8031 仅在零状态时去 0x8046 的输出路径；非零路径经 call 0x1310 后，0x8042 写 AL=0。
- 成功路径在 0x8059 写 AL=1，0x805B 将 EDX 写输出；可见非零失败分支跳过该输出写入。它比核心 getter 多了明确查询状态门禁，**但不是完整 ABI 或硬件读回验证通过**，返回宽度、未覆盖 helper 与实际查询含义仍未确认。

本节只讨论状态门禁与输出可信度，不认定任何单位、结构字段、设备/模式映射。setter 的可见返回路径也没有建立“写后可靠回读且值一致”的保证；返回真不能代替写后验证。

## 5. 为什么本轮必须停在报告，而不是生成封装

1. 托管 bool 只覆盖两个 setter；getter/锁频的匹配声明缺失，不能泛化。
2. 默认 4 字节 BOOL 与可见低 8 位赋值有兼容性风险；返回覆盖描述符/原生声明尚未独立确认，不能默认选 bool、int 或 byte。
3. AL 写入点之后还有未覆盖 call；ret 处保留尚无证据。失败 helper 的 EAX 高位也未知。
4. 核心 getter 的真分支没有最终查询成功门禁；修封送不能修这一数据有效性缺口。显存 getter 的额外门禁不能转嫁给核心 getter。
5. bool 是成败的压缩表达，不足以保留未核实的底层状态/诊断，也不能替代有效读回判定。

因此只交付静态侧审；不生成 P/Invoke/LibraryImport、试调用程序或可启用适配器，不把 I1 当自动修复，不在产品中假成功。主代理即便补齐其负责的公共 NVIDIA 文档，也仍须分别解决这里的返回 ABI 与读回门槛；本报告不扩大其当前授权或要求动态验证。

## 6. 文件完整性与交付

| 本轮限定原文件（绝对路径） | 字节 | 读取前 SHA256 | 读取后 |
|---|---:|---|---|
| D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/official-read-investigation/native-gpu-contract-metadata-2026-11-16.json | 177841 | `A042F3808DAEC2144E2404CB38E075B2DF9E8245D1465C3820FB5D08D96E0C9E` | 相同 |
| D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/official-read-investigation/native-gpu-disasm-tuning-2026-11-16.json | 61341 | `05509EB343C92F59806737A3F06F16CB4C87D80DCE9175680F179D57B9C6DD32` | 相同 |
| D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/docs/gcu-native-gpu-contract-2026-11-16.md | 7099 | `C44F7C5AC455BA90C45FE1EF2A37C257EFEA0109551E52B2F4D7664C918E152F` | 相同 |
| D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/docs/gcu-native-gpu-disassembly-2026-11-16.md | 9412 | `5EBCA22F6F8E05C98F454F797DAFE3ABB108F8421E31410525BBD66B3DFC0A9F` | 相同 |

两份 JSON 内记录的官方文件 SHA256 是**既有证据**，本轮没有重新打开官方目标来验证身份。原文件前后哈希仅证明本表四个工程内文件在限定检查时未变，不是硬件真值或全宿主零写入审计。

交付写集仅：
- D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/docs/gcu-native-gpu-abi-readback-review-2026-11-16.md
- D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/official-read-investigation/native-gpu-abi-readback-review-2026-11-16.json

配套 JSON 包含原文件前后哈希、六个导出锚点、读回分支、Microsoft 来源和未通过门槛；它记录本报告文件 SHA256，不记录自身哈希（避免循环）。两交付的最终 SHA256 由回读后在交接消息中给出。未改原报告、根文档、产品/UI、Unavailable/null store；未提交推送、新建工作树或追加其他分析文件。
