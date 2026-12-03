# CPU 直接温度读取方案（2026-11-21）

## 当前状态：一次 CPU 短负载复测已完成，正式产品仍未验收

用户明确批准一次相同范围的复测，并在运行前确认测试时没有明显后台负载、散热正常。固定 DLL 以 `--run-short-cpu` 经 Windows 标准 `RunAs` 启动，退出码 0，原始状态 `capture_completed`，无错误、未取消。参数保持不变：交流供电、开始温度 ≤80°C、达到 ≥85°C 停止、250 ms 预热、1000 ms 目标计分，样本有效期/检查间隔/单批合作式时限各 100 ms。

复测时间为北京时间 2026-11-21 22:51:44.414–22:51:45.722，身份为 i5-11400H、Family 6 / Model 0x8D、单封装，实读 TjMax=100°C。1066/1066 次封装温度读取有效，首帧 42°C、范围 42–67°C、末帧 67°C，没有达到停止线。封装读取耗时 0.0025–0.0233 ms，前一读取读前至后一读取完成最大间隔 20.1693 ms。

532 个完整批次共完成 204,288 次已校验摘要。计分窗口记录 1.0016095 秒、169,344 次已校验摘要，约 169,071.88 次/秒；EMI 窗口平均 CPU 封装功耗为 45.8727 W。DTS 关闭有独立结果，NTSTATUS 0；EMI 打开状态 0，但其关闭没有单独的原生结果字段。

该次取得一条短时诊断成绩，不等于正式产品标定、长期重复性或 85°C 硬实时上界。原始结果 `ProductReady=false`，正式界面和默认硬件会话仍未接入。复测许可已消费，不自动重跑或放宽停测线。此前同日一轮从 66°C 起温，在预热中达到 86°C 并触发保护；两次单次数据不能确定温差原因或证明长期稳定。当前 PawnIO 依赖及跨设备逐台安装告知要求保持。

[复测预检](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-rerun-preflight-2026-11-21.json) · [执行记录](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-rerun-execution-2026-11-21.json) · [原始结果](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308695044120208.json) · [分析](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-rerun-analysis-2026-11-21.json)。原始 JSON SHA256 为 `F0722B45507E942CA6B3C295B6E7D208B0082A9F14FB0E137CEE3D24B66BDB21`。

以下保留第一次短负载、接线准备、温度采集与安装历史；其中“短负载待批准”“未运行负载”等仅表示当时状态，不覆盖以上已完成复测。

## 温控接线与离线验证（首次 CPU 短负载前历史）

用户同意下一步接入温控后，已在独立 `cpu-calibration/` 工具连接现有 DTS 读取器、Windows EMI、交流供电检查和 CPU 固定负载。`CpuCalibration` 与 `Tests` 构建均为 0 警告、0 错误，348/348 项离线回归通过；新增 21 项为核心温控/批次边界 10 项和替身接线 11 项，独立静态审查无确定阻断。本阶段只完成实现、构建与离线验证，未运行实际 CPU 测试负载，`src/` 产品源码未改，正式界面和默认硬件会话未接入。原温度工具 31 项用例本轮未重跑。 [工具说明](../.tools/main-measurement-2026-11-20/cpu-calibration/README.md) · [离线验证记录](../.tools/main-measurement-2026-11-20/cpu-calibration/thermal-integration-verification-2026-11-21.json)

首次短负载采用固定方案：仍限定本机 i5-11400H、单封装和 package DTS，实际读到的温度参考必须为 100°C；交流供电且首批前新温度不高于 80°C 才开始，达到 85°C 就停止后续计算。样本有效期、检查间隔和单批合作式时限各为 100 ms；预热目标 250 ms、计分目标 1000 ms，每批最多 12 个并行组，每组 32 次 64 KiB SHA-256，逐次校验摘要。EMI 设备与本地计分窗口的时差容差为 5 ms。这些是此次方案参数，实际负载下的行为尚未验收。

温度适配使用与计分相同的 `TimeProvider`，把 DTS 调用的读前 t0 作为 `CpuTemperatureSample` 时间，读取耗时计入年龄；真实缓存保留原时间，新次 RDMSR 同值仍是新读取。每批前后、EMI 首帧前和最终成绩返回前检查；检查间隔从上一次成功检查的读前 t0 算至本次检查完成，防止新读数掩盖较长空档。SHA 前后及批次返回前检查取消和单批时限；没有新增后台温度监测线程。失败、取消或 DTS 关闭失败时不发布成绩，保存已有温度原值、调用区间、批次和错误，成绩包含安全检查耗时。

85°C 比实读 TjMax 低 15°C，并考虑既有 Intel 资料的 ±5°C 精度；这里没有根据 `0x1A2` 高字节猜测 TCC offset，也没有改变温度换算参考。原采集的 0.0803 ms 只是该窗口中最大软件调用耗时，不能作为内部转换延迟或负载下的最坏上界。100 ms 采用合作式检查，不能抢占正在执行的一次 SHA、原生调用或系统调度；目标约 1.25 秒负载也不是整个进程的硬超时。

下一步仍需用户明确批准一次具体短负载：在当前档位、交流供电下，以管理员权限执行工具说明中的固定 `CpuCalibration.dll --run-short-cpu` 命令；不满足开始条件就退出，不自动等待或重试，不改功耗、频率或档位，不运行 GPU 负载。此前一次温度采集许可不包含这次 CPU 负载。强制终止进程时部分 JSON 可能未写完；一次诊断成功也不能等同于正式长期测算验收。

本轮已再次向用户说明当前路径仍依赖 PawnIO；其他设备也需要逐机安装驱动，且现有诊断器与 EMI 路径只验证本机。后续采用为正式依赖前继续履行明确告知要求。原温度 JSON 和 SHA256 保持，下方历史中的 `SensorFreshnessVerified=false`、`CpuShortLoadReady=false` 未被改写，新短负载记录的 `ProductReady` 也固定为 false。

以下为温度实读、安装及离线准备历史；其中“参数待确定”“未重跑回归”等属于对应阶段，不覆盖以上最新接线结果。

## 一次 DTS 实读完成（温控接线前历史）

用户在安装完成后明确要求“好的，进行下一步”，本次据此只执行了一次约 30 秒、保持当前档位、不施加测试负载的温度采集。固定诊断 DLL 以精确 `--read-only` 参数通过 Windows 标准 `RunAs` 隐藏启动，退出码 0。结果为 `capture_completed`、60/60 帧、`Errors=[]`；本机身份核对为 i5-11400H、单封装，打开、加载模块、目标温度读取、全部封装温度读取和关闭的 NTSTATUS 均为 0，全部 MSR 读取返回数均为 1。`0x1A2` 原值 `0x05640000` 得到 TjMax=100°C，没有使用默认值回退。

报告时间为北京时间 2026-11-21 20:25:36.229–20:26:05.901，采样跨度约 29.628 秒。封装温度为 65–95°C，平均 70.85°C、中位数 69°C；第 41 帧在 20:25:56.392 读到 95°C，第 39–42 帧依次为 83→91→95→79°C。用户不确定当时后台活动；本轮未采集进程负载。因此这段记录不能作为已确认的空闲温度常态，也没有确立峰值原因。

每次封装 MSR 读取的软件调用耗时为 0.0113–0.0803 ms，相邻读起点间隔为 497.6129–513.3808 ms；相邻温度变化 52 次，最长同值段为 3 帧、跨度 1.0122 秒。本机直接读取流程已成功；Intel 对该 MSR 瞬时 DTS 读数的架构说明仍成立，不能仅因缺少内部时间戳就否认这一点。软件调用耗时并不是芯片内部转换延迟，本次记录也未给出 CPU 测试负载下的最坏时序；新次 RDMSR 同值不能直接判作旧缓存。

温控停测线、最大允许样本年龄和 CPU 批次/检查的最长间隔仍待确定并验收，`SensorFreshnessVerified=false`、`CpuShortLoadReady=false` 保持。此次许可已用于该次采集，未启动 CPU 测试负载、切档或调参，未接入或修改产品，未重跑 31/31 项独立工具替身测试或 327/327 产品回归。后续采用 PawnIO 作为正式依赖或准备在其他设备运行前，仍须按用户要求明确告知逐机安装驱动这一依赖；诊断器仍限定 i5-11400H，正式跨设备支持尚未确认。

[执行记录](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-dts-execution-2026-11-21.json) · [原始采集](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-dts-result-639308607362266080.json) · [离线统计与限制](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-dts-idle-analysis-2026-11-21.json)。原始 JSON SHA256 为 `0C89C788044185BB8FC1D08AC23FA27DFA70D76A62D7D7EE6B520516016CFFEB`，统计已由独立代理核对一致。

以下保留安装及离线准备阶段记录；其中“未读取”“待许可”等仅指当时状态，不覆盖以上本次采集事实。

## PawnIO 安装与限定核对（实读前历史）

用户本轮要求“那你先安装，如果后续在其他设备上还需要依赖PawnIO，你跟我说”，授权范围为官方驱动安装及限定安装状态核对。已核哈希和有效签名的 PawnIO 2.2.0 Official 安装器通过 Windows 标准 `RunAs` 执行 `-install -silent`，退出码为 0，记录 `RebootRequired=false`；没有重启。安装前已存在同版本驱动文件及停止的服务，当时没有关联设备或卸载项，本次完成安装。 [安装执行记录](../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-install-execution-2026-11-21.json)

安装后的限定只读核对确认：PawnIO 内核服务为 `Running / Manual / OK`，`ROOT\PAWNIO\0000` 设备状态 `OK`、问题码 0。驱动文件版本为 2.2.0，签名状态 `Valid`，签名者为 Microsoft Windows Hardware Compatibility Publisher，SHA256 为 `FCA6E7D58B0CF38DBB913A2B9E532F48629145D395F454B16A9F58E97B8D3940`。这些结果确认本次安装状态，不代表 DTS 读取兼容性或温度新鲜性通过。 [安装核对记录](../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-install-verification-2026-11-21.json)

本轮没有打开 SDK/设备句柄、执行 CPUID/MSR、采集温度或启动负载，产品尚未接入。独立工具此前的 31/31 项替身测试及构建结果保留，本轮未重跑；`SensorFreshnessVerified=false`、`CpuShortLoadReady=false` 保持。一次静置温度采集仍需明确许可，本次安装授权不包含采集。

按用户要求，后续若将 PawnIO 作为正式依赖，或准备在其他设备上运行，必须先明确告知：每台目标设备都需要安装 PawnIO 驱动，不能只复制诊断器程序。当前诊断器限定本机 i5-11400H，正式跨设备支持尚未确认；本机安装成功不能外推其他设备兼容性。

## 独立工具离线准备（安装前历史）

更新：用户随后同意准备独立读取器，现已在 `cpu-temperature/` 完成 C# 实现和 31/31 项纯替身测试，两个项目最终构建 0 警告、0 错误。固定 SDK 已从官方安装包静态提取，DLL 的版本/导出/哈希/有效签名已核对；没有运行安装器或读取硬件。安装及一次静置读取的具体范围已备好，仍待用户批准。 [当前工具说明](../.tools/main-measurement-2026-11-20/cpu-temperature/README.md) · [离线验收](../.tools/main-measurement-2026-11-20/cpu-temperature/offline-verification-2026-11-21.json)

以下保留实现前的方案依据；“尚未实现”等描述指当时阶段。

当前完成的是用户同意的第一步：核对来源、接口、时间含义及安装代价，确定最小方案。采用 **PawnIO 2.2.0 Official + 官方模块 0.2.12 的 IntelMSR + 官方 PawnIOLib 的 NTSTATUS 接口**作为独立诊断器候选。已下载文件做哈希及安装包签名检查，没有运行安装器、加载 SDK/模块、安装驱动或读取本机硬件。产品与温控代码未修改，也没有新跑测试或负载。

## 读取依据与范围

Intel 数据手册 **631121-012，2023-05** 的封面范围包含 Tiger Lake H。第 76–77 页“Digital Thermal Sensor”一节说明：MSR 取得对应 DTS 的瞬时温度；PECI 取得封装内最高 DTS 的 256 ms 平均值，并指出平均值不一定适合判断快速升温。该说明支持直接 MSR 通道，但没有给出数值化的最坏内部转换延迟，不能把“瞬时”解释为零延迟。DTS 相对 TjMax 输出，绝对参考从 `0x1A2` 读取；温度参考与 TCC 激活偏移不同。资料给出的 DTS 精度为 ±5°C，后续停测线不能忽略这一限制。

- [Intel 原始 PDF](../.tools/main-measurement-2026-11-20/intel-631121-tgl-volume1-rev012.pdf)，SHA256 `37745C3E712A39B68A9759D0E62CD1778698DE27859F0807E808AAF35FD87CF6`；已提取并目视核对第 76、77 页。
- [Intel 官方原下载](https://cdrdv2-public.intel.com/631121/631121_TGL%20Datasheet%20Volume1of2%20rev012_PUBLIC.pdf)。SDM 汇总网页返回访问拒绝，未重试或绕过；以下位字段的交叉核对是公开实现证据，不声称取得完整正式 MSR 表。

拟定第一版仅支持本项目的单 CPU 封装 Tiger Lake H 机器，实际运行时再核对 CPUID 身份、单封装归属和 package-DTS 能力。这里只查了源码，未执行 CPUID。无需先全核心扫描，不把 HWiNFO 接入正式运行依赖。

| 项目 | 最小行为 | 证据与限制 |
| --- | --- | --- |
| 初始化参考 | 读一次 `IA32_TEMPERATURE_TARGET (0x1A2)`，保留原始 64 位值，取 bits 23:16 的 TjMax | 读取失败或参考不可用即停止，不采用 LHM 的默认 100°C 回退 |
| 每次温度 | 只调用 `ioctl_read_msr` 读取 `IA32_PACKAGE_THERM_STATUS (0x1B1)` | 官方模块允许列表包含该地址；底层每次调用 `__readmsr`，所查路径无软件缓存 |
| 换算 | 针对本目标使用有效位 bit 31，数字温差 bits 22:16；温度 = 读到的 TjMax − 温差 | Intel PCM 与 LHM 一致；温差为 0 是有效的达到 TjMax，不能当作读取失败 |
| 输出 | 保存原始值、原始状态、实际返回元素数、读前后单调时间和 UTC | 失败丢弃本次值，不补零、不重用旧温度制造新样本 |
| 结束 | 取消/失败停止后续读取，关闭本次 executor，记录关闭结果 | 不停止共享驱动服务、不自动卸载驱动 |

[Intel PCM](https://github.com/intel/pcm/blob/8574a1fc1055bc39d3afc2d47ee9b322265df2d7/src/cpucounters.cpp#L199)明确以 bit 31 判有效并取 bits 22:16，封装调用在同文件第 7192–7199 行。[Linux coretemp](https://github.com/torvalds/linux/blob/c44104f3642da720164042623e4832836aefdd8e/drivers/hwmon/coretemp.c#L410)也检查 bit 31，但当前采用 bits 23:16 的 8 位温差。其[修复说明](https://github.com/torvalds/linux/commit/f63aaa529cbc73146ff0d52235e5479042285cae)指出正式 SDM 的有效位描述只见于核心寄存器，封装实现也提供此位。因此保留这个来源限制及掩码差异，不声称本轮已经核验 Tiger Lake H 的 bit 23 正式定义，也不扩展成通用 Intel 解码器。

## 驱动和调用方式

固定来源与版本：

| 组件 | 固定版本 | 本次核对 |
| --- | --- | --- |
| 官方安装包 | PawnIO.Setup 2.2.0 | 3,410,960 字节；SHA256 `1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032`，与 GitHub release digest 一致 |
| 驱动/SDK 源码 | PawnIO tag 2.2.0，commit `5cdf470831fdfff3f7f1d06363ca6b230f3bf35a` | 已核对 SDK、原生 MSR 读取和 INF；不等于二进制可复现构建证明 |
| 官方模块包 | 0.2.12，commit `40a95f0c812b09f78e05b2d5aa4614cbcef67b0a` | ZIP 83,556 字节；SHA256 `09698897CE19B92F1043A2E322CFCF0B1FE823E0B576971B178A65244FB0AF9D`，与 release digest 一致 |
| ZIP 内 IntelMSR.bin | 官方 0.2.12 资产 | 5,452 字节；SHA256 `30A5A302283DE1E080DFEE99E686ECA91D7E53E911095CB91A320FB961F1CE12`，仅读 ZIP 内容，未加载 |

主线程对工程内安装包执行 `Get-AuthenticodeSignature`，返回 **Valid / Authenticode**，签名者 `CN=namazso.eu, O=namazso`，证书指纹 `F380DCC9F706E2756A5047B832FFE719E1BC35F5`，时间戳机构为 Microsoft。这个结果仅验证安装包签名，不代表已经单独验证内含 DLL/SYS/CAT、模块签名、与源码的一致性或本机驱动兼容性。安装程序没有执行。

拟使用官方 SDK 的 `pawnio_open_nt → pawnio_load_nt → pawnio_execute_nt → pawnio_close_nt`，保留 NTSTATUS。读取函数名固定为 `ioctl_read_msr`，输入和输出均为一个 64 位元素；成功状态还必须伴随 `return_size == 1`。这里数量单位是元素，不能把 1 误当 1 字节。打开仅连接已存在设备，不安装或启动安装器；SDK 请求的是读写句柄，因此只读范围来自我们固定的调用路径。

[IntelMSR.p](https://github.com/namazso/PawnIO.Modules/blob/40a95f0c812b09f78e05b2d5aa4614cbcef67b0a/IntelMSR.p)的初始化只检查 x64 和 Intel 厂商；读取入口只传递 MSR 读取状态，所查初始化/读取路径无 MSR、PCI 或 IO 写入。不过模块另有 `ioctl_write_msr`，驱动本身不是只读驱动，诊断器不应公开任意函数名或任意寄存器入口。[底层读取](https://github.com/namazso/PawnIO/blob/5cdf470831fdfff3f7f1d06363ca6b230f3bf35a/PawnIO/src/natives_impl_windows.cpp#L437)在异常时返回 NTSTATUS，失败时可能伴随零值，必须按失败处理。

不直接复用 LHM `IntelMsr/PawnIo.Execute` 的失败补零行为和 TjMax=100 回退。官方 SDK 保留状态与返回数量，已满足最小实现所需的错误信息。另一个已知细节是 `pawnio_version_nt` 在这版 SDK 源码仍返回 2.0.0，不能用它验证已安装的驱动恰为 2.2.0；后续应核对选定文件的版本、签名和摘要。实现只需要固定读取器，不需要通用硬件访问层。

## 时间如何接入现有温控

现有 [CpuTemperatureSample](../.tools/main-measurement-2026-11-20/cpu-calibration/CpuCalibrationCapture.cs#L6) 保存温度及 `SampleTimestamp`；过期检查使用注入的 `TimeProvider`。后续直接读取时，在同一时钟下记录 `t0`（同步读取前）和 `t1`（读取返回后），仅成功、有效的本次读数产生样本，以 **t0** 参与现有年龄检查，使读取耗时也被计入。

这里的时间定义是“本次取得架构所述当前温度的采集起点”，不是芯片内部测温时间戳。未来接线时应澄清现有注释；软件若真的使用缓存，仍须保留原采集时间。新一次 RDMSR 返回同值不等于缓存旧帧，不应要求温度每帧变化才能更新时间。不要把独立 Python 进程时间戳直接塞入 C# 时钟契约。

这一语义来自 Intel 的瞬时 MSR 描述和源码逐次读取证据，并不声称已知数值化内部最大更新延迟。首次静置诊断仍需验证本机支持、实际返回、调用耗时及关闭；停测线、样本有效期和 CPU 批次最长检查间隔再按这些证据确定。现有计分在批次之前检查温度，批内不检查；不能拿测试中的限值直接作为实机值。本轮没有修改任何限值或放行 CPU 负载。

## 安装代价与下一阶段

官方 [Wiki 固定修订](https://github.com/namazso/PawnIO.Modules/wiki/Using-PawnIO-Modules/60bc25150ea22bf9e1dbe81a40129e6a4c23e43f)说明安装目录为 `%ProgramFiles%\PawnIO`，并记录 HKLM 卸载项。[2.2.0 INF](https://github.com/namazso/PawnIO/blob/5cdf470831fdfff3f7f1d06363ca6b230f3bf35a/PawnIO/PawnIO.inf.in)声明 DriverStore、`Root\PawnIO` 虚拟设备、`PawnIO` 内核驱动服务（Demand Start），默认权限为 SYSTEM/管理员。因此安装是工程外的系统改动，当前方案调查不包含这一授权。

官方安装器的普通 Official edition 为候选，不要求测试签名或 unrestricted edition。安装包仓库未公开安装器完整实现，不能声称已静态审计全部安装副作用。作者对 2.1.0 的[卸载说明](https://github.com/namazso/PawnIO.Setup/issues/5#issuecomment-3898842429)是移除虚拟设备、保留 DriverStore 包，打开句柄可能使卸载延至重启；2.2.0 发布说明也列出可能需要重启。故不承诺“退出诊断即卸载”或“无痕恢复”，2.2.0 的实际卸载结果尚未验证。

许可应分别处理：官方二进制版与开源版许可不同；PawnIO 源码为 GPL-2.0-or-later 加 IOCTL 例外，PawnIOLib 和 IntelMSR 为 LGPL-2.1-or-later。第一版用独立诊断器验证读取，不把整个 LHM 引入产品；正式分发时再落实 SDK/模块随附许可与源代码义务。

下一阶段的具体工作是准备该固定范围的独立读取器和替身测试：成功转换、零温差、无效状态位、失败状态、短返回、无 TjMax 回退、同值新读取与真实缓存区别、读耗时过长及关闭失败。先完成离线验证、核对待用 DLL 和模块，再按具体范围处理安装及一次静置只读诊断。该顺序不是新的采集授权；当前没有实现读取器，也未再次采集旧 PDH/WMI 或 HWiNFO 数据。

证据汇总：[公开源码与发布元数据快照](../.tools/main-measurement-2026-11-20/cpu-dts-public-source-snapshot-2026-11-21.json) · [本轮核对记录](../.tools/main-measurement-2026-11-20/cpu-dts-source-review-2026-11-21.json)。根 README、AGENTS 与工具 README 已同步本阶段范围。
