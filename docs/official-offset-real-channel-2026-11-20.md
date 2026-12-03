## 最新结果：一次获准GPU只读采集成功

用户在确认精确范围后回复“允许”。主线程核对入口/解析器与已审manifest哈希，确认新结果不存在且旧Probe哈希一致后，使用工程内TEMP/TMP和捆绑Python -I -B执行一次真实入口，退出0；未回退或重试。已生成[原始结果](../.tools/official-read-investigation/gcu-offset-access-2026-11-19/gpu-channel-probe-result.json)，SHA256为5DE5524C87E80426F092834C0E0D4AC80819C3BEE7730C837CDAF3009EC86B79。

枚举到1张物理GPU。初始化、枚举、GPUType、PCI、BusId、BusSlotId、一次GetPstates20 V3以及卸载状态均0。PCI device_id=0x25A210DE、subsystem_id=0x11401D05、revision_id=0xA1、ext_device_id=0x25A2；bus=1，slot=0。保留原始身份，没有凭型号推断官方目标。

| 驱动P-State | graphics偏移 | editable |
| --- | ---: | --- |
| P0 | +70MHz（70000kHz） | true |
| P3 | 0 | false |
| P5 | 0 | false |
| P8 | 0 | false |

本次证明读取实现能在本机成功查询驱动配置，不证明当前正在P0，不是办公/游戏/狂飙三档映射，也不是实时频率或物理生效确认。驱动返回的上下限仅原样保留，不能作为安全写入标定。旧GETSTATUS帧的150与本次70来自不同时间/来源，没有同步查询，不据此推断具体变化或故障。

新结果保持official_target_confirmed=false、hardware_application_verified=false。未连接GCU、切档、写参数、调用EC或读进程内存。原probe-result.json哈希保持4DBD886ED3A03EAB2804BB6F50961D7C73BD109DC29740E7EC2B75F9FF8B74F5。产品仍未接入完整三档偏移，非活动档保存与Expected写入能力仍待闭合。本次单次许可已使用；不重跑两个Probe。

本阶段独立审查和当前文件核对见[GPU实机读取verification](official-offset-gpu-read-2026-11-20-verification.json)。上阶段52/52工具测试仍是历史验证，本阶段未改产品、未构建或测试产品、未启动GUI。

以下原报告为本次许可前快照，保留原字节；其中“尚未运行/将申请”等不覆盖以上真实执行结果。

# 官方核心偏移真实通路：实现原理与读取入口

日期：2026-11-20。沿用已批准的完整三档方案。本轮交付静态证据及可审查的直接驱动只读入口，工具离线测试52/52通过；尚未执行真实读取，产品偏移尚未修复。

## 已确认的官方实现与局限

官方界面核心偏移事件构造Action与GpuCoreClockOffset请求。服务UserSet_Mode_Detail修改currentProfile.GPU.CoreClockOffset，再调用GpuFeatures，按活动模式刷新并保存当前档案。状态包中的偏移来自当前档案字段，不能作为GPU实际读回；旧唯一Probe中的150仅属于当帧Turbo当前档。

本轮新恢复GPUInfo.SetGpuCoreFreqOffsetValue（0x06000DE8）、GPUTypeClass.SetGpuCoreFreqOffsetValue（0x06000B13）及默认虚方法SetGpuCoreFreqOffset（0x06000B04）。默认实现丢弃NVIDIA数量查询的状态；若返回数量为0，可跳过所有setter并返回true。GpuFeatures在IL_003D丢弃下层写入结果。这些是条件性静态路径，没有在本机复现，不能据此断言本机写入已失败或成功。

原生SetNVCoreFreqOffset区间[0x8540,0x85E6)的166字节与当前固定哈希GPUInfoDLL.dll一致：输入整数乘1000，构造7416字节、version=0x21CF8的请求，经0x1E70调用并检查状态；它使用全局句柄，没有使用传入显卡index。旧核心getter则会覆盖最终查询状态，并固定取第一个P-State、第一个clock条目。这两条旧通路都不能直接作为完整读写契约。

## 档案与桥接补查

- WCF的SendToServer(topic,data)在BasicAuth通过后解析JSON、按ASCII编码并调用相同App::Recieve；System_ON/OFF只改变刷新标记。所查入口未增加目标档案、Expected比较或可靠保存应答。未连接运行端点，异步回调体不在本轮范围。
- Intel/QC的私有SetUserProfileRegistry分别只接受P/G/F及Intel额外DC字段；autosave=1才写对应注册表路径。它们属于其它实现分支，不能用作本机RamFan1p5通路，也没有将G解释成核心偏移。
- RamFan1p5.LoadMainOptionFromJson是内部默认对象/文件加载/反序列化方法，不能仅因它存在就声称有远程逐档读取接口。

9个新增托管方法由既有IL解码器完整解码，报告共828 IL字节、284指令，分支目标有效。主线程profile-channel-verify.mjs独立重新计算源region字节，并逐方法统计现有IL列表、核对报告计数与长度；它不独立重新解码IL。该脚本先前硬编码284的缺口已按独立审查修订。另逐字节重核原生setter166字节。

## UI补查结果

新增11个固定函数范围，共3969字节、1014指令。子代理重新解码比对，主线程独立核对源哈希、源字节、指令连续性与异常目录边界；没有扩大函数范围。

- 枚举9通过转换槽写入Action已见，但EETYPE、枚举字段常量和转换实现的身份关联仍不完整；不能把候选字符串写成已确认Action。
- Fan/Control字符串及相关函数引用候选已找到，但尚未证明它赋给实际发送实例字段+0x68。
- 发送/序列化候选链仍有动态绑定与未恢复回调，JSON设置、属性映射、编码及最终线包未闭合。

因此不能用这些候选拼装新的参数写请求。证据及准确剩余层见ui-channel-findings.json。

## 直接驱动只读入口

新增gpu-channel-probe.py与gpu-channel-parser.py，依据固定[NVIDIA SDK声明](https://github.com/NVIDIA/nvapi/blob/9296d671e71608d6d6b7749ed93989af4ada8858/nvapi.h)和[接口表](https://github.com/NVIDIA/nvapi/blob/9296d671e71608d6d6b7749ed93989af4ada8858/nvapi_interface.h)。静态GPU证据新增4个范围980字节、复用8个范围900字节；主线程核对全部12范围1880字节、484条列表指令及源哈希和异常目录边界。

- import不加载NVAPI。只有显式执行参数才从系统目录加载nvapi64.dll；本轮没有执行该入口。
- 初始化、枚举最多64个物理GPU。逐个有效handle分别查询GPU类型、PCI四字段、总线与槽位；枚举序号不等同官方目标显卡。
- 每个有效handle仅一次NvAPI_GPU_GetPstates20（ID 0x6FF81213），只请求V3 0x31CF8/7416字节；没有回退或重试，没有设置API或服务连接。
- NvAPI_Status为有符号32位整数，只在0时解析；失败保留原码与null，缺函数指针单独记错。成功但结构不合格保留原始0并记解析错误，不伪造错误码或零偏移。
- 按有效P-State/clock数量和graphics domain解析，保留P-State身份及有符号kHz偏移、上下限。P0..P15不对应办公/游戏/狂飙；驱动配置偏移不等于实测频率或硬件生效确认。
- 结果固定为本目录gpu-channel-probe-result.json；先验证解析后路径在本工程，再独占创建。已有结果时不加载DLL、不重复查询；旧probe-result.json不覆盖。

本入口没有解决官方显卡handle对应、三档档案映射、非活动档保存、原子预期状态或可信Source，不能直接替换产品UnavailableOfficialOffsetSession。

## 验证与审查

主线程使用捆绑Python -I -B独立执行以下纯离线测试，全部退出0：

| 范围 | 用例 |
| --- | ---: |
| 驱动入口纯替身（阻断真实DLL加载，假loader和内存输出） | 19/19 |
| Pstates20纯字节解析 | 16/16 |
| UI字节/元数据解析 | 13/13 |
| UI证据比较 | 4/4 |

共52/52。12份新增Python语法检查通过，无本目录pycache；6份profile-channel PowerShell脚本AST无错误。profile-channel-verify.mjs退出0。源字节核对、离线工具测试与独立静态审查结果见[本轮verification](official-offset-real-channel-2026-11-20-verification.json)。这些不是产品回归或硬件验收。gpu-channel-verification.json与原ui-channel-verification.json属于各自早阶段快照，后续入口/修订以本轮verification及所列当前文件哈希为准。

真实GPU入口另经独立只读代码审查，对照所给SDK记录未发现确定静态阻断；未验证真实驱动兼容性、载荷、官方目标对应或硬件生效。最终结论、输入哈希和边界记录于ui-channel-gpu-probe-review.json及本轮verification。产品MainViewModel、OfficialOffsetContracts、DevModeSwitchClient与旧Probe按基线哈希保留。未运行产品构建、GUI、真实helper、GCU、EC、驱动或进程内存查询。

## 产品接线与下一步

完整方案仍要求三档分别读取、非活动档只保存且不改实际模式/选用档案，活动档分别确认保存与GPU生效，并在写入边界核对预期状态。现有已核链尚不满足；不能用缓存、默认true或本地合成状态放开写入。

本轮将申请一次明确的驱动只读采集：初始化和枚举NVIDIA GPU，读取每卡身份、一次V3核心偏移及原始状态，卸载，结果只写本目录新文件。不切档、不写参数、不连GCU、不读进程内存或EC。宿主测试依用户AGENTS要求，未得到此范围专项许可前不得运行。获准后启动层须把TEMP/TMP设为本调查目录，并用捆绑Python -I -B执行gpu-channel-probe.py --execute-read-only；本轮没有执行这条命令。

计划：[2026-11-20-official-offset-real-channel.md](superpowers/plans/2026-11-20-official-offset-real-channel.md)。调查目录说明：[README](../.tools/official-read-investigation/gcu-offset-access-2026-11-19/README.md)。已有恢复/证据生成脚本会拒绝覆盖，不应重跑旧Probe或覆盖原始证据。未提交、推送或创建工作树。
