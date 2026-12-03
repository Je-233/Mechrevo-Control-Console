# 独立 CPU 温度诊断器

## 一次 CPU 能力只读核查（2026-11-22）

用户另行批准并完成一次 `CpuTemperature.dll --read-capabilities`。核查限定为处理器身份/拓扑、CPUID.06H:ECX[0]、可用的 CPUID.15H、封装 MSR `0x606`/`0x610`/`0x614`，以及每个逻辑处理器各两次 `IA32_APERF`/`IA32_MPERF` 读取。没有 MSR 写入、CPU 负载、切档或参数修改；结束时 PawnIO 句柄关闭状态为 0。

本机身份为 i5-11400H、单封装、12 个逻辑处理器。CPUID 宣告 APERF/MPERF 可用；所有封装读数和两轮计数读取均成功，返回数量为 1。封装 MSR 原始值依次为 `0x00000000000A0E03`、`0x004283C000A183C0`、`0x0000000000000168`；`0x610` bit 63 为 0。CPUID.15H 字段完整，程序算出的 806.4 MHz 是 TSC 标度，不是核心频率。

各逻辑处理器两次 MPERF 调用起点的时间差为 492.297–616.149 ms；实际计数发生在各自调用边界之间，因此这不是精确的计数窗口长度。APERF/MPERF 比率只表示这次短窗口的观察值。未测量后台活动，也没有 CPU 负载，因此不能用来定义频率聚合、平均频率或扫描性能。`0x610` 可读且锁定位为 0，不代表已证明本机接受安全控制值、写后读回、冲突检测或恢复。正式 CPU 及 CPU+GPU 测算仍不可用。

## PawnIO 并发契约离线审查（2026-11-24）

PawnIO 2.2.0 固定源码中，同一个文件对象的 Execute 请求进入同一 VM context，驱动以 `FAST_MUTEX` 串行化共享 AMX 执行；SDK 公共头文件没有承诺同一 handle 的并发线程安全。因此多个线程共用一个 handle 提交请求，不会使 VM 内的 APERF/MPERF 读取并行；请求排队是否能缩短调用间隔尚未测量。不同 worker 各自打开并加载会创建不同文件对象和 VM context，但多 handle/module 同时使用尚未验证。当前没有证据支撑替换顺序采样。完整源码依据及限制见[并发审查记录](pawnio-concurrency-review-2026-11-24.md)。本轮只审阅固定公开源码，未加载 DLL/模块、运行探针、构建或访问硬件。

后续离线可行性评估显示，历史 12 处理器样本中的 48 次 MSR 调用平均约 0.0065 ms，最长约 0.0258 ms；124.4824 ms 的第二轮 APERF 起点跨度主要体现在调用之间的长间隔，原因未知。独立诊断仍只保留原始计数，无需共同窗口聚合；正式产品字段则已要求同窗，但多 handle 不能保证共同端点，暂不做原型。完整多 handle 评估见[多 handle 可行性记录](pawnio-multi-handle-feasibility-2026-11-24.md)，公开采集源审查见[候选来源审查](../../../docs/superpowers/specs/2026-11-25-aperf-mperf-source-audit.md)。本次只读本地源码与历史样本，没有运行 PawnIO、硬件探针、构建或测试。

## APERF/MPERF 调用窗口摘要（2026-11-24）

`CpuCapabilityProbe.cs` 现在把两轮逐处理器调用边界汇总为 `CounterSweepTiming`：`FirstSweepStartSpreadMs` / `SecondSweepStartSpreadMs` 是该轮各处理器 APERF 调用起点的 max-minus-min；`FirstSweepEndSpreadMs` / `SecondSweepEndSpreadMs` 是该轮各处理器 MPERF 调用终点的 max-minus-min。数值依据单调时钟频率转换为毫秒；若相应边界缺失则保留 `null`。该摘要仅记录采样分散程度，没有阈值或通过/失败分类，原始值与每次调用时间边界继续保留。没有计算 `ActualAverageClockMHz`。

实现阶段的离线套件 42/42 通过，使用假时钟覆盖普通间隔、第二轮注入长暂停、未完成第二轮、JSON 序列化，以及 APERF 起点跨度和 MPERF 终点跨度分别不同的边界用例；长暂停只记录，不拒绝采集。其后用户另行批准了一次真实 `--read-capabilities` 只读采样，结果与边界复核见[跟进分析](cpu-capability-followup-analysis-2026-11-24.md)。测试输出见 [2026-11-24 离线测试记录](offline-tests-cpu-capability-final-2026-11-24-distinct-boundaries.txt)。

## APERF/MPERF 窗口跟进只读采样（2026-11-24）

一次用户另行批准的管理员只读采样于北京时间 19:51:08.856207–19:51:09.4186613 完成，`capture_completed`、12 个逻辑处理器、`Errors=[]`、未取消。打开 PawnIO、加载模块、关闭句柄均返回 NTSTATUS 0；三次封装 MSR 读取和 48 次 APERF/MPERF 读取全部返回 NTSTATUS 0，其中每次 MSR 读取的返回数量为 1。

真实采样的 `CounterSweepTiming` 为第一轮 APERF 起点/MPERF 终点跨度 27.1166/27.0246 ms，第二轮为 0.6483/0.6400 ms。以每秒 10,000,000 tick 从原始调用边界独立复算，四值均与 JSON 一致。原始文件 SHA-256 为 `E699DF882157A92C38CABAE81F79410F433D3A8DAA565ABD4DF00CB9158B64E0`，大小 27,680 字节。第一轮跨度比第二轮大，原因未知；未记录后台活动。之后对 11 月 22 日和 11 月 24 日两份原始边界作了离线对照：两次都存在约 492/501 ms 的保守共同覆盖，但各处理器的窗口长度不同、长跨度出现在不同轮次，尚不足以定出频率窗口阈值。详见[窗口比较记录](cpu-capability-window-comparison-2026-11-24.md)。

运行入口、输入程序集与结果文件均位于 D 盘工程目录：使用 `.tools/dotnet/dotnet.exe` 读取 `.build/bin/CpuTemperature/Release/net10.0/CpuTemperature.dll --read-capabilities`，结果为 [原始 JSON](cpu-capability-result-639311178688502203.json)。没有使用 C 盘 Python；未启动 CPU 负载、写 MSR、读取 EC、连接官方服务、切档或修改参数。该采样只验证调用窗口记录，没有设置跨度阈值或计算平均频率；正式 CPU 测算和控制仍不可用。

[2026-11-22 原始记录](cpu-capability-result-639308872161798611.json) · [2026-11-22 结构化分析](cpu-capability-capture-analysis-2026-11-22.json) · [2026-11-24 跟进原始记录](cpu-capability-result-639311178688502203.json) · [2026-11-24 跟进分析](cpu-capability-followup-analysis-2026-11-24.md) · [2026-11-24 两份窗口比较](cpu-capability-window-comparison-2026-11-24.md) · [最终离线测试](offline-tests-cpu-capability-final-2026-11-22.txt) · [能力探针构建日志](cpu-capability-probe-build-2026-11-22.log) · [测试项目构建日志](cpu-capability-tests-build-2026-11-22.log)

## 正式频率测算证据缺口（2026-11-24）

Intel 手册确认 APERF/MPERF 的已交付性能反馈以 TSC 频率为参考，OS-visible C0 的有效频率关系为 `ΔAPERF / ΔMPERF × TSC frequency`。两份样本已记录 CPUID.06H 能力位和 CPUID.15H 的 806.4 MHz TSC 标度；CPUID.16H 的规格频率不应拿来换算计数器。架构参考语义及保存输入已确认，但两轮读取窗口只支持逐处理器候选值，不构成共同区间或全 CPU 平均值。当前仍按已选方案保留原始计数、不计算 `ActualAverageClockMHz`；产品字段的处理器范围和跨处理器汇总语义、工作负载重复性、可比时间窗口仍未定义。详见[频率参考审查](cpu-frequency-reference-review-2026-11-24.md)与[CPU 就绪记录](../../../docs/cpu-first-measurement-readiness-2026-11-22.md)。

独立诊断器与测试项目已完成离线构建，均为 0 警告、0 错误；31/31 项纯替身测试通过。用户随后批准安装 PawnIO 2.2.0 Official，并同意进行下一步一次静置温度读取；安装及60帧实际读取均已完成，正式产品尚未接入。此独立入口仅采集温度，后续短负载情况见下段。

后续已将本目录原读取器以源码链接方式接入相邻 [CPU短负载工具](../cpu-calibration/README.md)，读取器/固定SDK文件和原始采集未修改。348项离线回归及两项构建通过后，用户另行批准的一次实际短负载已执行，在预热时由86°C读数触发85°C停测线，没有正式成绩；本目录下面的60帧仍是此前独立温度采集，不与新负载日志混配。

目标为 Windows x64、项目已知 Tiger Lake H 单封装设备。固定使用官方 PawnIO 2.2.0 SDK 和官方 IntelMSR 0.2.12：初始化读取温度参考 0x1A2，随后只读封装温度 0x1B1，保留原状态、返回数量和采集时间。没有硬件设置或服务控制入口。

## 文件与范围

- `DtsReader.cs` / `DtsReaderTests.cs`：固定寄存器读取流程与 20 项替身用例，记录原始 NTSTATUS、返回元素数、64 位值和读前后时间。目标读取失败不回退 100°C，温差 0 为有效的达到 TjMax；bit 23 语义尚未确认时明确拒绝该位，不截掉后换算。
- `NativePawnIo.cs`：绑定四个官方 `*_nt` 导出，读取函数名固定为 `ioctl_read_msr`，核对 SDK/模块 SHA256 后加载。SDK 版本为 2.2.0，加载时只搜索 DLL 所在目录与 System32；没有安装、服务控制或写 MSR 入口。
- `HostEligibility.cs`：实际入口确认 Windows x64、GenuineIntel、Family 6 / Model 0x8D、i5-11400H、封装 DTS 能力和单封装。单封装约束让目标寄存器归属明确；不做逐核心轮询。首次实际采集已通过该身份及拓扑核对，不能外推其他设备。
- `TemperatureCapture.cs` / `Program.cs`：仅精确 `--read-only` 进入采集；500 ms 目标间隔，最多 60 帧，30 秒发起预算。慢调用不补发密集帧；Ctrl+C/失败停止后续读取并关闭 executor，部分结果独占保存为 `cpu-dts-result-*.json`。原生调用没有硬超时，实际结束可晚于 30 秒；强制终止进程前未写完的结果不保证完整。
- `CpuCapabilityProbe.cs` / `CpuCapabilityProgram.cs`：本次明确授权的 `--read-capabilities` 调用已完成；入口每次仅固定读取 0x606、0x610、0x614 和每个活跃逻辑处理器两次 0xE8/0xE7，记录 CPUID、原始返回及时间。处理器编号从组活跃掩码解析，并核验结构长度、组数和掩码位数；不写寄存器或启动负载。
- `tests/`：31 项既有温度读取器/入口用例，加 11 项能力探针用例，共 42/42 通过；假时钟用例覆盖两轮起点/终点跨度、不同调用耗时下的边界区分、长间隔记录、不完整边界和序列化。全部使用替身，不加载真实 DLL 或读取硬件。本轮输出见 [2026-11-24 测试记录](offline-tests-cpu-capability-final-2026-11-24-distinct-boundaries.txt)；较早测试结果和 2026-11-22 采集分析保持为历史记录。
- `deps/`：从已核对的官方安装包/ZIP 静态提取 `PawnIOLib.dll` 与 `IntelMSR.bin`；DLL 的 AMD64 格式、必要导出、2.2.0 版本、固定哈希及 Authenticode=Valid 已核对。详情见 [依赖来源](deps/README.md)，来源检查及驱动安装不表示完成真实温度读取。
- `pawnio-install-preflight-2026-11-21.json`、`pawnio-install-execution-2026-11-21.json`、`pawnio-install-verification-2026-11-21.json`：分别记录安装前限定注册表检查、实际安装退出状态和安装后驱动/设备状态。此前离线验收记录保留安装前的原始事实及摘要。
- `cpu-dts-execution-2026-11-21.json`、`cpu-dts-result-639308607362266080.json`、`cpu-dts-idle-analysis-2026-11-21.json`：一次实际启动记录、原始60帧结果及离线核对。执行记录 `LoadExecuted=false` 指没有测试负载，不是未加载 PawnIO 模块。

本工具的采集时间为软件取得当前 MSR 值的时间边界；同值不等于旧帧。结果始终保留 `SensorFreshnessVerified=false`、`CpuShortLoadReady=false`。它只为后续温控验收提供证据，不执行 CPU 负载，不设置停测线，也没有修改现有产品温控契约。

## 温度读取器阶段离线验证（2026-11-21）

使用工程隔离构建入口：`CompileOnly.ps1 -Project CpuTemperature` 与 `-Project CpuTemperatureTests`，依赖从本地框架恢复，未加 NuGet 包。生成目录分别为 `.build/bin/CpuTemperature/Release/net10.0/` 和 `.build/bin/CpuTemperature.Tests/Release/net10.0/`。

[当时的最终测试输出](offline-tests-2026-11-21.txt)为 31/31，`offline-tests-initial-2026-11-21.txt` 保留首轮结果；两次均只用替身。最后构建已修正测试中的 64 位常量告警。独立静态审查未发现确定阻断。文件摘要、构建和边界记录见 [温度读取器阶段离线验收记录](offline-verification-2026-11-21.json)。产品历史 327/327 和此前 PDH 23/23 未重跑。它是 2026-11-21 的阶段结果；当前包含能力探针的最新 42 项测试见本文顶部。

## 已完成的官方安装

用户明确批准“先安装”。已通过标准 Windows Shell RunAs 执行本目录上级已验签的 `PawnIO-setup-2.2.0.exe -install -silent`，普通 Official edition，退出码 0，未要求或执行重启。安装位置为 `C:\Program Files\PawnIO`；对应 DriverStore 驱动文件版本 2.2.0、签名 Valid，服务 Running / Manual，`ROOT\PAWNIO\0000` 状态 OK、问题码 0。安装前已有同版本驱动文件及停止服务，但无关联设备和标准卸载项。

安装阶段只安装并核对状态，没有执行温度采集；之后另获用户同意进行下节的一次读取。驱动版本依据服务对应文件核对，未使用 SDK 的 `pawnio_version_nt` 代替。 [安装执行](pawnio-install-execution-2026-11-21.json) · [安装核对](pawnio-install-verification-2026-11-21.json)

用户要求：如果后续正式程序在其他设备也需要依赖 PawnIO，必须明确告知逐机安装驱动。当前正式产品尚未接入，诊断器仍限定 i5-11400H 配置，不能仅凭安装驱动就宣称其他 CPU 受支持。

## 一次静置读取已完成

安装完成后，用户同意“进行下一步”。已通过标准 Windows RunAs 以管理员权限执行一次下面的固定命令，在当前档位读取CPU身份/拓扑，打开PawnIO设备、加载固定模块、读温度并关闭；没有启动测试负载、写功耗/频率或控制服务。该命令为本次已执行入口，不表示可重复运行。

```powershell
& 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\dotnet\dotnet.exe' 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.build\bin\CpuTemperature\Release\net10.0\CpuTemperature.dll' --read-only
```

本次退出0，`capture_completed`，60/60帧成功，Errors为空且未取消。打开/模块加载/温度参考/采样/关闭状态均0，所有MSR返回元素数为1；`0x1A2=0x05640000`取TjMax=100°C，封装原值的bit31/bit23和转换逐帧核对通过，关闭确实执行。主线程及子代理独立分析一致。

北京时间20:25:36–20:26:06，采样29.628秒。温度65–95°C，平均70.85°C、中位69°C；第39–42帧为83→91→95→79°C，峰值在20:25:56.392。用户不确定当时的后台活动；未采集进程负载，不把本轮称为已证明的纯空闲状态。封装读取耗时0.0113–0.0803ms，采集起点间隔497.6129–513.3808ms；温度变化52次，最长同值为3帧/1.0122秒。

这确认了本机直接温度读取及关闭流程可用；软件调用时长不等于芯片内部转换延迟，也不代表负载下最坏时序已验证。停测温度、样本有效期及最长批次检查间隔仍待确定，CPU负载尚未运行，产品代码和温控限制未改。 [原始结果](cpu-dts-result-639308607362266080.json) · [分析与限制](cpu-dts-idle-analysis-2026-11-21.json)

入口退出0表示读取及关闭流程完成，1表示结果不完整，2表示缺少精确入口开关；终端给出新结果路径。静置采集本身不能替代负载阶段的温控验收。

停止诊断只关闭自己的句柄，不卸载共享驱动。官方作者说明的既有卸载流程可能保留 DriverStore 包、遇打开句柄时延至重启；本机实际卸载尚未验证，不承诺无痕恢复。具体来源见下方方案。

方案及来源见 [CPU DTS 方案](../../../docs/cpu-dts-read-plan-2026-11-21.md)。
