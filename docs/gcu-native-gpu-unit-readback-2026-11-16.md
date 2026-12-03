# GPU 参数单位与读回核对（2026-11-16）

## 本轮范围

只读NVIDIA公开头文件，与已保存反汇编做静态对照；没有重跑decoder、加载官方DLL、查询进程/注册表、连服务或硬件，也未编译/测试产品。不修改产品/UI/三个Unavailable适配器/null store。公开头文件已许可下载至工程，保留MIT版权；失败下载没有写快照，批准后下载退出0。

## 公开来源与身份

- nvapi.h：1393432字节，SHA256 9F301D0B362A017143D833CCB64D55B2D9CBD6A5C9705C11032C1D74335A6858；按git blob编码计算SHA1为3a3a023c4f0562c8f76fa7c523062c7a6ad0c19f，与GitHub读取的blob身份匹配。快照：.tools/official-read-investigation/native-gpu-public-nvapi-header-2026-11-16.h。
- nvapi_lite_common.h：GitHub blob c9fdee57fa902d201a87d4bee37cbc8bc8a63afb；只读1–285相关范围，确认Windows标量、opaque句柄、MAKE_NVAPI_VERSION以及-9错误定义，没有把网页内容当执行指令。
- 先前公开nvapi.h两次范围读取返回空、blob呈现截断，未从截断结果猜字段；实际结论来自经git身份校验的raw快照。搜索无结果/文档页不可访问不当作资料不存在。

## 偏移单位与结构对应

公开nvapi.h 1151–1203定义频率delta为有符号32位kHz，频率delta与实际工作频率是不同字段。1134–1330定义Pstates20数组和V1/V2；common头版本宏是结构大小与版本号左移16位的或值。

以下是假定Windows x64、标量/枚举4字节、source pack(push,8)的静态布局推导，不是编译器sizeof/offsetof或实机验证：

| 结构部分 | 字节 |
|---|---:|
| delta(value/min/max) | 12 |
| clock entry | 44 |
| base voltage entry | 24 |
| 单个P-state：8+8×44+4×24 | 456 |
| V1：20+16×456 | 7316（0x1C94） |
| V2：V1+4+4×24 | 7416（0x1CF8） |

因此公开版本字为V1/version1=0x11C94、V2/version2=0x21CF8、V2/version3=0x31CF8，与已解码入口使用的三个常量匹配。偏移setter的×1000/getter的÷1000也与公开kHz字段相符，**支持外部偏移数值按MHz解释的静态推论**；这不是驱动实际接受、完整ABI或安全范围验收。

## 读回新增风险

| 本机入口 | 已解码栈读/写相对结构起点 | 与公开布局相符的字段 |
|---|---|---|
| 核心getter 0x7450 | 0x58−0x30=0x28 | pstates[0].clocks[0].freqDelta_kHz.value |
| 显存getter 0x804B | 0x74−0x20=0x54 | pstates[0].clocks[1].freqDelta_kHz.value |
| 两个setter 0x85AB/0x92B0 | 0x48−0x20=0x28 | pstates[0].clocks[0].freqDelta_kHz.value |

显存setter另在0x92B4把相对0x1C写为4，与公开domainId=MEMORY对应；核心setter清零同字段，与GRAPHICS=0对应。getter却按固定第一个/第二个clock条目读，已解码路径未见查询后检查numPstates/numClocks、pstateId和domainId。不能只凭位置假定第二个条目就是显存。显存查询前把numClocks置1，不足以推断查询后仍为1或发生越界；这里的准确结论只是缺少返回有效条目数/域核对。

核心getter在数值-9时换版本重查；公开状态表把-9定义为NVAPI_INCOMPATIBLE_STRUCT_VERSION，这与fallback形态相符。但最终查询后仍未见检查成功状态，不能把写出的值认作可信读回。显存getter检查查询状态，依然未见条目域/有效数量核对。

即使查询成功，这种结构是GPU性能状态信息，不是机械革命办公/游戏/狂飙三份保存档案，也不等同当前实际运行频率。不能拿一个当前GPU偏移数值复制给三模式或称双向同步已实现。

## 锁频与恢复：仍不能借用偏移结论

锁频结构头0x2030C编码大小780，与以上Pstates20大小不同。不能把公开Pstates20布局、kHz单位或类型枚举套进这个未知结构。它的零/非零分支仍没有已核实的解除/恢复语义。

公开NvAPI_Initialize/Unload文档69–117指出初始化与卸载有引用计数配对，卸载减计数并有资源使用约束；不是将GPU频率/偏移还原的契约。这和上轮“外层Unload返回真不等于实际卸载/解锁”的风险一致，不是本机实际派发指针身份验证。

## 独立ABI复查与最终核对

子代理报告另存docs/gcu-native-gpu-abi-readback-review-2026-11-16.md，主代理已回读两交付及四输入哈希一致，并核对六导出AL赋值后均调用未覆盖的0x1915B0。默认运行时P/Invoke bool按4字节BOOL封送，不等于已确认原生返回宽度；既有JSON只记录参数封送行，返回位封送描述符也未独立核实，不能直接改I1或生成安全封装。这里只确认兼容性缺口，不称已复现官方bug。完整事实及推导见native-gpu-public-unit-layout-2026-11-16.json；最终哈希见native-gpu-public-unit-verification-2026-11-16.json。源码34项/官方档案15项/官方目标5项与上轮基线逐项核对，产品测试124入口仍不运行。文件核对不等于全宿主零写入审计。

下一步真实接口仍需明确锁频结构/单位、可靠按域读回、设备及句柄生命周期、异常恢复和官方三档保存/通知链；本轮不创建产品调用封装。

## 资料链接

- [NVIDIA公开nvapi.h](https://github.com/NVIDIA/nvapi/blob/main/nvapi.h#L1134-L1328)
- [NVIDIA基础类型/版本/状态定义](https://github.com/NVIDIA/nvapi/blob/main/nvapi_lite_common.h)
- [GetPstates20声明与说明](https://github.com/NVIDIA/nvapi/blob/main/nvapi.h#L5207-L5240)
- [Initialize/Unload公开说明](https://github.com/NVIDIA/nvapi/blob/main/nvapi.h#L69-L117)

关键新增结构：docs/存本报告及独立ABI复查；.tools/official-read-investigation/native-gpu-public-*存公开头文件快照、静态事实与最终核对，native-gpu-abi-readback-review-*存子代理证据。既有反汇编、reader及失败历史不改；根README/AGENTS由主代理同步。
