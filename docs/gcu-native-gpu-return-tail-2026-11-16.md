# GPU 返回尾链与锁频公开契约补查（2026-11-16）

## 范围与结论

本轮只补解码之前已定位的GPUInfoDLL.dll!0x1915B0直接调用目标；另读既有元数据reader/result判断返回行是否被过滤。子代理独立查公开锁频契约，不研究本辅助函数。没有运行官方目标/硬件/产品测试、读取凭据、连接服务、查进程或注册表，也不生成产品封装。

新证据关闭的是“辅助函数正常ret路径是否改写AL”的疑点，不是整个返回ABI、锁频单位或恢复功能验收。前轮报告中的未覆盖call结论保留为历史，本报告补上该有限范围。

## 单个辅助函数的精确指令

原官方文件SHA256仍为28B7C6889EB45E0D62C07B293958F145F794A060056C5D48D96E67087A320FB5；固定范围来自既有六个导出directCalls.targetRuntimeRange，共33字节、8指令。复用原iced-x86验证/PE映射/解码，不改共享reader。

| RVA | 指令 |
|---|---|
| 0x1915B0 | cmp rcx,[0x23E9A8] |
| 0x1915B7 | bnd jne 0x1915CC |
| 0x1915BA | rol rcx,16 |
| 0x1915BE | test cx,0xFFFF |
| 0x1915C3 | bnd jne 0x1915C8 |
| 0x1915C6 | bnd ret |
| 0x1915C8 | ror rcx,16 |
| 0x1915CC | jmp 0x191C64 |

条件检查通过的路径只比较、旋转RCX并检查低位，再ret；没有写RAX/EAX/AX/AL、没有下级call。因此该**正常返回路径保留调用前的AL**。六导出赋值后的其余已解码收尾也未改RAX；这不保证条件失败后会如何。0x191C64越出本次范围，不跟进，不称其终止/异常/不返回。

比较同一全局值、结合原调用方保存/XOR栈值的形态类似cookie检查，但未匹配函数符号，不把它正式命名为__security_check_cookie。只读全局地址的指令引用，不读取该地址所指数据。

| 导出 | call本helper的RVA |
|---|---|
| SetNVGpuCoreLockFrequency | 0x877A |
| SetNVGpuMemoryLockFrequency | 0x8B47 |
| GetNVCoreFreqOffset | 0x7471 |
| GetNVMemFreqOffset | 0x8068 |
| SetNVCoreFreqOffset | 0x85D8 |
| SetNVMemFreqOffset | 0x92E5 |

## 返回封送行：补读现有reader而非再次执行元数据工具

既有native-gpu-contract-metadata-2026-11-16.ps1 36–41行对MethodDefinition.GetParameters()完整foreach，记录SequenceNumber及GetMarshallingDescriptor，没有按sequence过滤。Microsoft元数据定义明确序号0代表返回类型，参数从1开始。

现有JSON中两个偏移setter只有sequence1/2，均无marshal blob。结合reader未过滤的代码，可在这份提取范围内确认：这两个方法没有对应的sequence0返回参数行，也就没有挂在该行的返回FieldMarshal描述符。这比“JSON没有单独returnMarshal字段”更具体；不是根据参数marshalHex=null来偷推返回描述符。

本轮没有重新打开程序集读取元数据、没有重跑reader；结论依赖已核对的既有reader/result及官方源文件身份。不能推广到锁频/getter的未知托管声明、其他程序集或实际运行时策略。

默认运行时P/Invoke bool按4字节BOOL处理，而已见原生分支只明确赋值AL低8位。正常helper不改AL也不自动把EAX高位清零，仍有兼容性风险；不能由此正式确认源码类型为C++ bool，或不经核实就选I1/byte/int作为产品ABI。示例高位非零仅说明风险，不是已复现硬件/官方bug。

## 锁频公开定义侧任务

详见docs/gcu-native-lock-public-contract-review-2026-11-16.md。主代理已回读两交付及所读本地输入哈希；子代理完整读取已核对nvapi.h及固定提交51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e的nvapi_interface.h，后者blob 2d1d252d222f1424c79e110958241361872a21cb、31781字节、524候选项全部解析且无遗漏/重复id，0x39442CFB匹配0条。两头文件未找到可靠关联的锁频结构声明，不凭0x2030C字面量缺失排除宏生成版本，也不凭0x30C大小猜身份。结论仅限这两个内容版本，不说厂家没有API。锁频单位/字段/零值解除/恢复仍未核实，按当前范围停止。

## 验证与产品状态

本轮单个静态decoder退出0，stderr为空；范围字节/内部直接分支边界完整，但一个外部branch未覆盖。这不是测试、编译或完整控制流/ABI验证。复用分析包48项保持，不系统安装/改PATH。TEMP/TMP指向工程已有.tools/build-environment/temp，使用现有Python -I -B -X utf8；仅导入第三方分析器，不加载官方DLL。

源码34/官方档案15/官方目标5、旧分析证据及一次attempt marker最终fresh核对见native-gpu-return-tail-verification-2026-11-16.json。不重连、不提交推送、不新工作树；产品/UI/三个Unavailable/null store不改，124产品测试仍未运行。列出文件哈希一致不等于全宿主零写入审计。

新增目录结构：

- .tools/official-read-investigation/native-gpu-return-tail-*：一个最小reader、原始结果、run/stdout/stderr、追加findings和最终verification。
- .tools/official-read-investigation/native-lock-public-contract-review-*：子代理公开定义比对证据。
- docs/gcu-native-gpu-return-tail-2026-11-16.md：本报告；docs/gcu-native-lock-public-contract-review-2026-11-16.md：独立侧报告。
- 根README.md/AGENTS.md由主代理同步最新功能边界，既有报告/源码/分析器不改。

## 官方参考

- [元数据序号0代表返回类型](https://learn.microsoft.com/en-us/dotnet/api/system.reflection.metadata.ecma335.metadatabuilder.addparameter?view=net-10.0)
- [dotnet/runtime MethodDefinition.GetParameters实现](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Reflection.Metadata/src/System/Reflection/Metadata/TypeSystem/MethodDefinition.cs)
- [Microsoft bool类型封送](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/type-marshalling)
- [Microsoft x64返回值规则](https://learn.microsoft.com/en-us/cpp/build/x64-calling-convention?view=msvc-170)

剩余门槛仍为锁频结构/单位及安全范围、设备初始化与并发、可信按域读回、取消/异常/退出后的恢复，以及官方三档保存/通知同步。只解决一个正常helper返回路径不会自动消除这些门槛。
