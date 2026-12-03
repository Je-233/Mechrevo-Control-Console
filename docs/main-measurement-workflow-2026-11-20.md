# 主要测算流程接线（2026-11-20）

最新方向：用户认可 CPU 优先作为分阶段开发顺序，并确认最终 CPU+GPU 数据必须同一轮测量；新增 CPU 扫描阶段数据先限于内部验证，不增加 CPU-only 扫描/推荐页面，现有短测诊断入口保持不变。一次经单独批准的 CPUID/MSR 只读能力核查已确认本机寄存器可读；Intel 手册定义的 APERF/MPERF–TSC 参考关系也已离线核实，但共同测量窗口与 `ActualAverageClockMHz` 聚合语义仍未确定。控制读回、原子冲突安全恢复也未验证，因此正式硬件路径和扫描代码计划保持阻塞。没有授权或安排额外硬件读取、控制写入或 CPU 负载。[频率参考审查](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-frequency-reference-review-2026-11-24.md) · [证据与契约](cpu-first-measurement-readiness-2026-11-22.md) · [分阶段设计](superpowers/specs/2026-11-22-cpu-first-staged-measurement-design.md) · [就绪计划](superpowers/plans/2026-11-22-cpu-first-measurement-readiness.md)

最新诊断状态：WinUI CPU 短测现有三次完成的诊断样本，最近一次起温53°C、最高78°C，计分约182,713.40次/秒、封装平均功耗49.0942W。与上一条完成样本相比速度高约7.50%、平均功耗低约1.07%；后台活动未量化，不能确定差异原因或重复性，`ProductReady=false`。本轮只分析用户提供的原始结果，没有启动负载或重跑构建/测试。 [本次分析](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-run-analysis-639308772931162132.json) · [接线验证](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-integration-verification-2026-11-22.json) · [DTS 方案与当前边界](cpu-dts-read-plan-2026-11-21.md)

## CPU 能力只读核查（2026-11-22）

用户批准一次只读读取。诊断器于北京时间 2026-11-22 03:46:56.183–03:46:56.824 执行，退出 0，`capture_completed`，未取消、`Errors=[]`。本机身份为 i5-11400H、单封装、12 个逻辑处理器；CPUID.06H:ECX[0] 置位。封装 MSR `0x606`、`0x610`、`0x614` 及每个逻辑处理器两次 `0xE8`/`0xE7` 读取均状态 0、返回数 1。`0x610` bit 63 为 0。

所有逻辑处理器的 APERF/MPERF 均有正增量；各处理器两轮 MPERF 调用起点的间隔为 492.297–616.149 ms，处理器之间不同步，且这不是精确计数窗口长度。CPUID.15H 算得 806.4 MHz 的 TSC 标度，不能当作 CPU 核心频率。没有 CPU 负载或寄存器写入，后台活动未测量，因此这只证明本机读取通道可用，不是正式平均频率或功耗控制验证。

[原始结果](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-result-639308872161798611.json) · [结构化分析](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-capture-analysis-2026-11-22.json) · [工具 README](../.tools/main-measurement-2026-11-20/cpu-temperature/README.md)

## WinUI CPU 短测第三次完成诊断运行（2026-11-22）

用户提供的 App 原始 JSON 记录状态为 `capture_completed`，未取消、`ProductReady=false`。运行时间为北京时间 2026-11-22 01:01:33.116–01:01:34.369。

| 项目 | 本次记录 |
| --- | --- |
| 温度 | 起温53°C，范围53–78°C；低于85°C停测线 |
| 温度读取 | 1,182次，全部成功；DTS关闭NTSTATUS 0 |
| 负载批次 | 590/590批完整，每批384次，共226,560次校验摘要 |
| 计分窗口 | 1.0003864秒，182,784次摘要，约182,713.40次/秒 |
| CPU封装功耗 | 窗口平均49.0942W |
| EMI | 打开状态0；没有单独的关闭原生返回状态 |
| 错误 | `Errors=[]` |

固定负载设置为12个并行组、每组32次SHA-256。本次速度较上一条已完成样本高约7.50%、功耗低约1.07%；较更早样本高约8.07%、功耗高约7.02%。三次诊断都使用相同负载设置，但后台活动没有量化，无法从现有证据确认差异由温度、Codex或其他进程造成，也无法认定长期重复性。

原始 JSON 在 App 输出目录，原样副本保存在工具目录，二者 SHA256 均为 `C8A51D5DFA2677F645A7215AADA497FE4D9766326C74CC77103B9F4466E07D03`。本轮没有由 Codex 启动 App、执行硬件读取或短负载，也没有重跑构建和测试；`355/355` 仍是此前接线阶段的离线结果。没有自动安排更多硬件测试。

[保留的原始结果副本](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308772931162132.json) · [结构化分析](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-run-analysis-639308772931162132.json)

## WinUI CPU 短测第二次完成诊断运行（2026-11-22）

用户明确批准并在 WinUI 确认了一次短测。北京时间 2026-11-22 00:51:26.041–00:51:27.296，结果 `capture_completed`、未取消，`ProductReady=false`。

| 项目 | 本次记录 |
| --- | --- |
| 温度 | 起温47°C，最高79°C；没有达到85°C停测线 |
| 温度读取 | 1,098次，全部NTSTATUS 0、返回数1 |
| 负载批次 | 548批完整，每批384次，共210,432次摘要校验 |
| 计分窗口 | 1.0008867秒，170,112次摘要，约169,961.30次/秒 |
| CPU封装功耗 | 窗口平均49.6253W |
| 清理 | DTS关闭NTSTATUS 0；EMI打开状态0，原始记录没有独立EMI关闭状态字段 |
| 错误 | `Errors=[]` |

与上次成功的诊断相比，速度高约0.53%，平均封装功耗高约8.18%。温度轨迹和两次单点成绩不能证明长期稳定性或解释功耗差异；本次后台活动未量化。短测不生成正式报告或推荐，本次许可已消费。原始 JSON 位于 App 输出目录并以相同 SHA256 保留于工具目录：`EC911F4FDEB7E09ECCEC81286A31C85BA8A16832C9A5575BB3C916C1E33DFC4F`。 [原始结果](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308766860411184.json) · [结构化分析](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-run-analysis-639308766860411184.json)

## WinUI CPU 短测按温控线停止（2026-11-22）

用户点击“开始 CPU 短测”并在确认框中开始一次运行。北京时间 2026-11-22 00:29:54.424–00:29:54.629，原始状态 `capture_incomplete`、未取消。开始温度 67°C，温度在 83°C 后升至 86°C；第 116 次检查观察到 86°C，达到 85°C 停测线。

| 项目 | 本次记录 |
| --- | --- |
| 温度读取 | 116 次；全部 NTSTATUS 0、返回数 1 |
| 完整负载批次 | 58 批，每批 384 次，共 22,272 次已校验摘要 |
| 阶段与成绩 | `MeasurementWindow=null`；250 ms 预热期间停止，未进入计分 |
| 温度清理 | DTS 关闭已尝试且成功，NTSTATUS 0 |
| 错误记录 | `InvalidOperationException` 记录 86°C 达到停测线；这是保护性停止，不是传感器读取失败 |

App 原始 JSON 位于 `.build/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/cpu-calibration/`，原样副本保留于工具目录。两者 SHA256 为 `F96089C3891AEB0D94642FAAE149A7628A803D1C641D93DC46DF6E6B7E257A19`。测试期间后台活动没有量化，不能确定温升原因或归因于 Codex；本次结果 `ProductReady=false`，没有成绩。本次许可已消费，不自动重跑，也没有在本轮运行后重建或重测离线套件。 [保留的原始结果](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308753944225676.json) · [结构化分析](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-run-analysis-2026-11-22.json)

## CPU 短测诊断入口接入 WinUI（2026-11-22）

性能页新增独立“CPU 短测诊断”区域。用户先确认后才会产生约 1.25 秒 CPU 负载；对话框列出交流供电、起始温度不高于 80°C、85°C 停测、管理员权限、PawnIO 和当前已验证主机条件，并说明 Codex 等 CPU 密集型后台任务会影响结果。运行时可请求停止；退出窗口会显示关闭选择，完全退出时取消采集并等待清理完成。

程序把原始记录写入应用目录的 `cpu-calibration/` 并在界面显示其路径。诊断结果与正式报告/推荐隔离；入口不会改 CPU/GPU 参数、切档或解除正式扫描的 `Unavailable` 状态。跨设备使用 PawnIO 路径仍需要逐机安装驱动并另行验证。

WinUI App 和离线 Tests 构建均为 0 警告、0 错误，355/355 项离线测试通过；输出目录中的 `PawnIOLib.dll` 和 `IntelMSR.bin` 与固定依赖摘要一致。本轮未启动 GUI、读取 CPUID/MSR/传感器、查询服务状态或执行实机短测；离线套件只含少量哈希计算。详细日志和文件摘要见 [验证记录](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-app-integration-verification-2026-11-22.json)。

## 已批准的一次 CPU 短负载复测（2026-11-21）

用户明确批准一次同范围复测，并在运行前确认测试时没有明显后台负载、散热正常。没有切档、调参、GPU 负载或自动重试。应用记录时间为北京时间 2026-11-21 22:51:44.414–22:51:45.722，首帧 42°C、最高 67°C，85°C 停止线未触发；1066 次读取全部有效，DTS 关闭 NTSTATUS 为 0。

记录了 532 个完整批次、共 204,288 次已校验摘要；计分窗口中完成 169,344 次，持续 1.0016095 秒，速度约 169,071.88 次/秒。窗口平均 CPU 封装功耗为 45.8727 W。该诊断成绩仅属于本次固定短测；EMI 打开状态为 0，但原始记录没有独立 EMI 关闭返回状态，`ProductReady=false` 仍保留。复测许可已消费，不自动运行第二次。

[复测预检](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-rerun-preflight-2026-11-21.json) · [执行](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-rerun-execution-2026-11-21.json) · [原始结果](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308695044120208.json) · [分析](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-rerun-analysis-2026-11-21.json)。原始 JSON SHA256 为 `F0722B45507E942CA6B3C295B6E7D208B0082A9F14FB0E137CEE3D24B66BDB21`。

## 首次 CPU 短负载：预热期间触发温度停测（2026-11-21）

用户明确批准一次当前档位短负载后，使用已准备、已核对摘要的 DLL，经 Windows 标准 `RunAs` 执行精确 `--run-short-cpu`。本次退出码 1，原始状态 `capture_incomplete`，未取消；唯一错误为“CPU 温度 86 °C 已达到停测线，停止采集。”。固定开始条件和停测线未调整，没有自动重跑、功耗/频率/档位写入或 GPU 负载。该一次许可已消费。

| 项目 | 本次记录 |
| --- | --- |
| 原始记录开始–结束（北京时间） | 2026-11-21 20:52:17.684–20:52:17.957 |
| 温度读取 | 154 次，全部有效、NTSTATUS 0、返回数 1 |
| 首帧 / 末帧 | 66°C / 86°C；末帧为首次达到 ≥85°C 的读数 |
| 完整批次 | 77 批，每批 384 次已校验摘要，共 29,568 次 |
| 首批开始至末批结束 | 244.9563 ms，含批间检查 |
| 单批耗时 | 2.4351–15.5355 ms |
| DTS 软件读取耗时 | 0.0027–0.0768 ms |
| 相邻读前至下一读后最大跨度 | 16.1874 ms |
| 温度触发后的新批次 | 0 |
| 成绩与平均功耗 | `MeasurementWindow=null`，均未取得有效结果 |

原始 JSON 未设置独立的阶段字段。154 次温度读取恰好配对为 77 批的批前、批后检查，没有预热结束后 EMI 首帧前的额外检查；目标温度初始化读取结束至末帧返回也仅 249.5398 ms，预热起点在此初始化之后。结合未变的 `Capture` 控制流，判断本次停于预热第 77 批后的检查。29,568 次摘要都是预热工作量，不是计分结果，不能换算成本次成绩。

154 次读数与转换逐项通过核对。原始错误仅记录温度停测，未记录样本过期、检查间隔或批次时限错误；上表时序来自调用/批次边界，不代表随后检查每条指令都被单独计时，也不能由此排除其他未记录因素。最后一次 86°C 读取返回后没有新批次，确认本次已观察到的保护路径停止了后续计算。

DTS 关闭记录为 `Attempted=true`、`Ok=true`、NTSTATUS 0。EMI 打开状态为 0；其关闭没有独立成功字段或原生关闭结果，只能从 `CaptureWithPower` 的 `using` 及 `CpuThermalRun` 的 `finally` 说明 `Dispose` 路径，不能写成实测关闭成功。SDK 释放也仅有 `Collect` 作用域源码依据。由于未进入有效计分窗口，本次不能验收完整性能计分或负载中 EMI 对齐。

该结果只证明此轮观察到 86°C 后触发了既定保护，不能当作长期可靠性结论、85°C 硬上限或最坏时序保证。背景活动和散热状态未查询，升温根因仍未确定。本轮没有修改代码、放宽阈值、重跑负载、重新构建或运行新用例；348/348 离线回归及温度工具 31/31 是此前结果。`ProductReady=false`，正式界面及默认硬件会话仍未接入。任何后续复测或参数改变需另行明确范围，不自动提高 85°C 线。

[执行记录](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-execution-2026-11-21.json) · [原始结果](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-result-639308623376816342.json) · [离线核对](../.tools/main-measurement-2026-11-20/cpu-calibration/cpu-short-analysis-2026-11-21.json)。原始 JSON SHA256 为 `A5E5F17A4F170CC860045E5B8C74480C2434581D6829FC8967C8FA77D2F5E049`，未改写。PawnIO 仍是当前读取依赖，跨设备需要逐机安装驱动且现有路径只验证本机，既有明确告知要求保持。

以下为首次短负载前的接线准备与早期采集历史；其中“短负载待批准”“未运行负载”等描述不覆盖以上两次已执行负载的当前状态。

## CPU 短负载温控接线与离线验证（2026-11-21，首次短负载前历史）

用户同意下一步接温控，本轮只进行实现、构建与离线测试。独立工具复用已验证的 DTS/SDK 绑定、身份检查和 EMI 组件，只有精确 `--run-short-cpu` 才进入实际操作。新增核心温控/批次边界 10 项与替身接线 11 项，全量 348/348 通过；独立静态审查无确定阻断。原温度工具的 31 项用例没有重跑，原 60 帧 JSON 及其哈希保持。 [工具说明](../.tools/main-measurement-2026-11-20/cpu-calibration/README.md) · [本轮验证记录](../.tools/main-measurement-2026-11-20/cpu-calibration/thermal-integration-verification-2026-11-21.json)

| 条件 | 固定首轮参数 |
| --- | --- |
| 目标与参考 | 本机 i5-11400H、单封装、package DTS；温度参考必须实际读到 100°C |
| 开始条件 | 交流供电，首批前新温度 ≤80°C；不满足即退出，不等待或重试 |
| 停测线 | 温度 ≥85°C，停止后续计算 |
| 样本有效期 | 同一 `TimeProvider` 的读前 t0 至检查时刻 ≤100 ms |
| 检查间隔 | 上次成功检查的读前 t0 至本次检查完成 ≤100 ms |
| 单批时限 | 100 ms，SHA 前后及批次返回前合作式检查 |
| 负载与时间 | 每批最多 12 组并行、每组 32 次 64 KiB SHA-256；250 ms 目标预热，1000 ms 目标计分，以完整批次结束 |
| 功耗对齐 | EMI 首帧读取结束至尾帧读取开始；设备时差容差 5 ms |

`CpuThermalRun` 将每次 DTS 原始状态、温度和读前 t0 接入原温控契约，计分与采样共用时钟，读取耗时计入样本年龄。每批前后、EMI 首帧前和最终返回成绩前检查；实际缓存保留旧时间，新次同值读取不按旧缓存处理。两次检查的跨度包含本次读取耗时，新值也不能掩盖长空档。本轮没有新增后台监测线程。

取消、供电丢失、读取失败、超温、样本过期或检查超时会停止后续工作；EMI 会话和本次 DTS 句柄按作用域关闭，之后释放 SDK。DTS 关闭失败或关闭期间取消同样不发布成绩；保存部分温度、每批起止时间、错误及关闭结果，中断批次不补成绩。成功成绩包含安全检查耗时，预热批次不计分。

85°C 是比已读取 TjMax 低 15°C 的首轮工程限值，并考虑既有 Intel 资料的 ±5°C 精度；80°C 准入、100 ms 时序和 5 ms EMI 容差均是方案参数，不是厂商时序保证。没有根据 `0x1A2` 高字节推断 TCC offset。此前 0.0803 ms 只是一次无测试负载窗口内的最大软件读取耗时，不是传感器内部延迟或负载下最坏耗时。

本次只验证离线行为，实际短负载仍需用户批准以下一次范围：保持当前档位和交流供电，以管理员权限运行固定入口，目标为 250 ms 预热加 1000 ms 计分，不改功耗、频率或档位，不运行 GPU 负载。此前约 30 秒温度采集不包含 CPU 负载许可。

```powershell
& 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\dotnet\dotnet.exe' 'D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.build\bin\CpuCalibration\Release\net10.0\CpuCalibration.dll' --run-short-cpu
```

这些时限为合作式检查，不能抢占正在执行的一次 SHA、原生调用或系统调度，整个进程可能长于约 1.25 秒的目标负载时间。强制终止进程时结果文件可能尚未写完。退出 0 表示该次测量、检查和 DTS 关闭完成，1 表示不完整，2 表示缺少精确开关；一次诊断不代表正式长期测算已验收，`ProductReady=false` 保持。

已再次向用户说明当前仍需要 PawnIO；其他设备需要逐机安装驱动，而现有诊断器及 EMI 路径只验证本机。正式依赖及跨设备支持仍须明确告知并另行确认。

以下为原温度采集、安装和准备历史；“参数待确定”“未重跑回归”等仅描述对应阶段，不覆盖以上最新接线和验证结果。

## CPU DTS 一次无测试负载采集（2026-11-21，温控接线前历史）

用户在安装完成后要求“好的，进行下一步”，授权本次约 30 秒、保持当前档位、不施加测试负载的温度读取。固定诊断 DLL 以精确 `--read-only` 参数通过 Windows 标准 `RunAs` 隐藏启动，退出码 0。身份核对为 i5-11400H、单封装；打开、加载模块、读取目标温度、全部 60 次封装读取和关闭的 NTSTATUS 均为 0，全部 MSR 读取返回数均为 1。读取 `0x1A2` 的原始值为 `0x05640000`，换算 TjMax=100°C，没有默认值回退。

| 项目 | 本次结果 |
| --- | --- |
| 采集状态 | `capture_completed`，60/60 帧，`Errors=[]`，未取消 |
| 报告开始–结束（北京时间） | 2026-11-21 20:25:36.229–20:26:05.901 |
| 采样跨度 | 29.628 秒 |
| 封装温度 | 65–95°C，平均 70.85°C，中位数 69°C |
| 最高温度 | 第 41 帧，20:25:56.392，95°C |
| 封装读取的软件调用耗时 | 0.0113–0.0803 ms |
| 相邻读取起点间隔 | 497.6129–513.3808 ms |
| 相邻温度变化 / 最长同值段 | 52 次 / 3 帧，跨度 1.0122 秒 |

第 39–42 帧为 83→91→95→79°C。用户不确定当时后台活动；本轮未采集进程负载，因此不能把这段记录当成已确认的空闲常态，也不能将峰值归因于某个后台任务。没有同期 HWiNFO、WMI 或 PDH 对照，不能与此前时段直接混配。

本次证明固定直接读取流程在本机成功。Intel 将该 MSR 描述为瞬时 DTS 读数；缺少芯片内部时间戳不否定此架构含义，但软件调用耗时不等于内部转换延迟，也没有给出 CPU 测试负载下的最坏时序。新次 RDMSR 读到同值不能直接认定为软件沿用旧缓存。

停测温度、最大允许样本年龄和 CPU 批次/检查的最长间隔尚待确定并验收；`SensorFreshnessVerified=false`、`CpuShortLoadReady=false` 保持。此次许可已用于本次采集，没有 CPU 测试负载、切档或调参，也未改产品或重跑离线用例；31/31 独立工具测试和 327/327 产品回归仍是此前结果。后续采用 PawnIO 作为正式依赖或在其他设备运行前，须明确告知每台设备需安装驱动；当前诊断器仍限定 i5-11400H，跨设备支持尚未确认。

[执行记录](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-dts-execution-2026-11-21.json) · [原始采集](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-dts-result-639308607362266080.json) · [离线统计与限制](../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-dts-idle-analysis-2026-11-21.json)。原始 JSON SHA256 为 `0C89C788044185BB8FC1D08AC23FA27DFA70D76A62D7D7EE6B520516016CFFEB`，独立代理已核对统计一致。

以下为前序安装、离线准备及温度对照记录；“未读取”“待许可”等属于对应阶段，不覆盖以上最新事实。

## PawnIO 安装与只读核对（2026-11-21，实读前历史）

- 用户要求“那你先安装，如果后续在其他设备上还需要依赖PawnIO，你跟我说”。已核哈希和有效签名的官方安装器通过 Windows 标准 `RunAs` 执行 `-install -silent`，退出码 0，`RebootRequired=false`，没有重启。安装前已有同版本驱动文件及停止服务，没有关联设备或卸载项；本次完成安装。 [安装执行记录](../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-install-execution-2026-11-21.json)
- 安装后服务为 `Running / Manual / OK`，`ROOT\PAWNIO\0000` 设备为 `OK`、问题码 0。驱动文件版本 2.2.0，签名 `Valid`，签名者为 Microsoft Windows Hardware Compatibility Publisher，SHA256 `FCA6E7D58B0CF38DBB913A2B9E532F48629145D395F454B16A9F58E97B8D3940`。这是安装状态核对，尚未验证实际 DTS 读取。 [安装核对记录](../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-install-verification-2026-11-21.json)
- 本轮没有打开 SDK/设备句柄、执行 CPUID/MSR、读取温度或启动 CPU 负载，也未接入产品。此前 31/31 项独立工具替身测试与 327/327 产品回归保持为历史结果，本轮未重跑；`SensorFreshnessVerified=false`、`CpuShortLoadReady=false` 保持。
- 后续采用 PawnIO 作为正式依赖或准备在其他设备运行前，须按用户要求明确告知逐机安装驱动的依赖。仅复制程序不能满足此依赖；当前诊断器限定 i5-11400H，正式跨设备支持尚未确认。

安装前离线准备记录（历史）：直接 CPU DTS 独立读取器已实现，读取器/测试项目构建均 0 警告、0 错误，31/31 项纯替身测试通过；固定官方 SDK/模块已静态提取核对。没有安装驱动、执行真实温度读取或启动 CPU 负载，下一步为待批准的官方驱动安装与一次静置诊断。原 PDH/WMI 对照仍不能证明底层最大延迟。 [工具与具体范围](../.tools/main-measurement-2026-11-20/cpu-temperature/README.md) · [DTS 方案](cpu-dts-read-plan-2026-11-21.md) · [前次采集结果](#pdh-与-wmi-本次采集和离线恢复)

## CPU 温度对照日志（2026-11-21）

用户手动完成同步采集并退出 HWiNFO。HWiNFO 对照分析阶段仅分析已有文件，未运行采集、负载、切档、调参或产品测试。后续另获许可的 PDH/WMI 采集见本节末。原始文件保持不变：

- [HWiNFO 原始 CSV](../.tools/main-measurement-2026-11-20/1.CSV)，SHA256 `03DC1ED6E9B4CF89DC8E89A07F537769485142B31525DAF838EEA2886D3A1473`。
- [Windows 原始 JSON](../.tools/main-measurement-2026-11-20/windows-thermal-comparison-639308530224318173.json)，SHA256 `8D04BBB46EC8D748A022AC6F120E9036BF69C9589641F08943376AD0B27CE8FB`。
- [分析结果](../.tools/main-measurement-2026-11-20/thermal-comparison-2026-11-21-analysis.json)保存来源、列映射、换算方法、逐次配对和结论。此前没有开启 HWiNFO 记录的第一轮 JSON 保留，不与本次 CSV 混配。

CSV 以 UTF-8 读取，第 2–87 行为 86 条观测，第 88 行重复表头，第 89 行说明各列传感器分组。第 97 列 `CPU 封装 [℃]` 属于 `CPU [#0]: Intel Core i5-11400H: DTS`；第 123 列同名字段属于 `Enhanced`。以下原分析以 DTS 为参考；后续取得提示说明后新增了 Enhanced 对照，两者分别保存，不合并同名字段。CSV 日期按日/月/年解释，时间按本次北京时间 UTC+08:00 对齐。

| 项目 | HWiNFO DTS CPU 封装 | Windows 两热区 |
| --- | --- | --- |
| 记录时间（北京时间） | 18:16:54.614–18:17:37.149 | 18:17:02.543–18:17:31.990（查询首尾） |
| 帧数 | 86 | 59，两热区均存在，错误 0 |
| 相邻记录/查询起点间隔 | 485–516 ms，平均 500.412 ms | 496.94–534.62 ms，平均 507.43 ms |
| 温度范围 | 全段 58–74°C；查询时间范围内的 59 帧为 58–71°C | 约 67.05–74.05°C，逐帧相同 |

Windows 使用 `HighPrecisionTemperature / 10 - 273.15` 换算。历史固件分支为 `2732 + 10 × XHPP`，所以相对整数 XHPP 会有 0.05°C 的换算偏差，不能把这个小数理解为传感器精度。118 条热区实例的 6 个提供程序时间/频率字段均为空；本地查询时间不能证明传感器实际采样时间。

以每次 Windows 查询中点匹配最近的 CSV 时间，共 59 组，时间差绝对值 9.177–243.336 ms。Windows 减 DTS 的读数差为 −1.95 至 +13.05°C，平均 +1.694°C。这只是两个日志的近邻比较，未校正未知的传感器采样时刻，不能当作测温误差或延迟估计。

更关键的是，CSV 第 32–63 行在 18:17:09.622–18:17:25.124 连续 32 帧完全重复全部 16 个 DTS 温度字段，封装始终为 71°C，跨度 15.502 秒；这些字段中包含平均值和温差等派生项，并非 16 个独立传感器。同段 Enhanced 封装为 68–77°C，变化 22 次，说明整份日志仍在记录。尚不能据此判断是分组轮询、缓存或真实稳定，也不能把约 13°C 的近邻差直接归因于 Windows。

结论：配对采集完成，但本轮不能给出 Windows 热区相对 CPU 温度的可靠更新延迟或最坏样本年龄。CPU 短负载仍待温控来源验收。下一项应核实参考温度组的更新行为，再确定可用的温度通道、停测线和样本有效期；不依据本次差值设置补偿，不把反复读到相同数值的时刻当成新采样时刻。

### HWiNFO 采样设置只读核对

- 在下载目录找到图吧工具箱内的 `HWiNFO64.exe`，文件/产品版本为 `8.50-6020`。同目录 `HWiNFO64.INI` 保存 `SensorsOnly=1` 和 `SensorInterval=500`，修改时间为北京时间 18:25:08，晚于这次日志；它与 CSV 约 500 ms 的间隔相符。CSV 本身没有绑定程序路径或版本，不能据此认定一定由该副本生成。
- 只读核对 `HKCU\Software\HWiNFO64` 及最多三层子项，排除 GPU I2C 缓存，按 Poll/Period/Interval/Sleep/Sampling/Scan/Monitor/Disable 名称筛选，没有找到对应值。这个有限检查不等于已知全部默认值、分组设置或采集时内存状态。
- 两个既有 HWiNFO 官方论坛来源（[CPU 温度](https://www.hwinfo.com/forum/threads/hwinfo-cpu-temperature.5962/)、[采样间隔](https://www.hwinfo.com/forum/threads/inconsistent-polling-period-logging.7948/)）均返回 HTTP 403，未取得正文；不把睡眠核心、缓存或分组倍率写成已证实原因。当前浏览器入口也不能导航公开网页。
- [设置核对记录](../.tools/main-measurement-2026-11-20/hwinfo-dts-settings-review-2026-11-21.json)保留文件哈希、读取范围与访问结果。用户后续提供传感器常规页、主要设置常规页及安全页：全局为 500 ms，“快照 CPU 轮询”未勾选；安全页“定期轮询”位于 CPU 频率测量区域，不能将其当成温度刷新开关。EC 支持已勾选，也不能据此证明 DTS 更新正常。未看到明确根因，没有要求更改这些设置。
- 用户报告当前 DTS 封装会变化，大概 5 秒一次。这是肉眼观察到的数值变化间隔，不是已测得的传感器采样周期。Codex 本次没有启动 HWiNFO、修改配置、查询硬件或重新采集。

### Enhanced 封装说明与补充对照

用户按上一条指引，在 Enhanced 分组的 CPU 封装项悬停并提供提示截图。截图文字为：“CPU 计算出的封装内所有数字温度传感器 (DTS) 的温度最高值的 256 毫秒内的平均值。这是观察 CPU 温度的推荐值。”裁剪图只显示 `CPU Package` 提示，未显示分组名；与 Enhanced 的关联来自操作上下文。截图 SHA256 为 `320CDAC18AF5C0EA3DA5F7DFCF8363F9E17CD38EF28E91DC03BDCD6E00C8FC6F`，原附件路径保存在补充分析中。

这项说明给出了额外参考值的含义，支持用原 CSV 第 123 列再做一份对照；不表示已经标定其读取链路，也不能把 256 ms 的平均区间当作最大读取延迟。旧 DTS 数据和分析保持原样。 [Enhanced 补充分析](../.tools/main-measurement-2026-11-20/thermal-comparison-enhanced-2026-11-21-analysis.json)

沿用原方法：按每次 Windows 查询 UTC 中点匹配整份 CSV 中最近的一帧，CSV 时间为 UTC+08:00。两个热区逐帧相同，共 59 对。主线程与子代理分别从原始文件复算一致：

| 项目 | Enhanced 补充对照 |
| --- | --- |
| Windows 查询首尾范围内的 CSV | 59 帧，18:17:02.607–18:17:31.652，65–77°C，相邻值变化 39 次 |
| 近邻配对的 Enhanced 范围 | 64–77°C |
| Windows 减 Enhanced | −4.95 至 +7.05°C，平均 +0.761864°C |
| 平均绝对差 | 1.827966°C |
| 近邻时间距离 | 9.177–243.336 ms |

最后一对的 Windows 中点为 18:17:31.982608，最近的 CSV 第 77 行是 18:17:32.148、64°C，晚于 Windows 最后查询结束，因此不属于上表第一行的时间范围。该对 Windows 为 71.05°C，产生 +7.05°C 差值。最小差来自第 32 次查询：Windows 72.05°C，对应 CSV 第 49 行 Enhanced 77°C、时间距离 193 ms。配对时间只保留到微秒，原 Windows JSON 的 100 ns 时间字符串保持不变。

读数接近程度不能代替更新延迟的验收：两条通道的统计区间、量化、缓存及实际采样时刻未全部明确，当前静置日志也没有受控的温度变化起点。仍不能可靠估计 Windows 热区延迟、最坏样本年龄或固定温差补偿。后续应核实 Windows 温度读取链的更新时间依据，再决定停测线和样本有效期；本轮不要求用户重采，不启动 CPU 负载。仅新增分析结果并同步说明，原始 CSV/JSON 哈希不变，产品与 HWiNFO 设置未改，327/327 仍为此前离线结果。

### Windows 热区更新机制核对

本轮只读现有脚本、已保存的固件资料和微软官方文档，没有新增温度查询、跟踪会话、服务/注册表操作或 CPU 负载。输入行号、哈希和来源状态保存在 [更新机制记录](../.tools/main-measurement-2026-11-20/windows-thermal-refresh-review-2026-11-21.json)。这些证据解释了各层职责，未给出底层温度最大更新时间。

| 环节 | 已确认的行为 | 不能据此推断 |
| --- | --- | --- |
| PowerShell 采集脚本 | 每轮调用 Get-CimInstance，目标间隔 500 ms，记录调用前后时间 | 传感器每 500 ms 生成新样本 |
| WmiPerfInst | 将 PDH 计数器实例数据提供给 WMI 性能类 | WMI 时间等于 CPU/EC 采样时间 |
| PDH | 可记录每项状态及计数器收集时间 | 成功收集表示底层温度刚刷新 |
| Windows 热策略 | `_TSP` 控制散热调节时的检查间隔；通知驱动热策略处理 | 该间隔限制 EC 后台更新延迟 |
| 固件温度字段 | 按热区分支读取 EC XHPP 或 PNVS PDTS 等字段 | 字段值的产生时刻、最大年龄、当前生效分支 |

微软说明热区性能计数器信息在监控请求时轮询；这只描述计数器采集，不表示没有监控工具时 Windows 热管理或 EC 就停止更新。诊断文档另列 `Microsoft-Windows-Thermal-Polling` ETW 提供程序的默认/0x1 为 1 秒、0x2 为 5 秒等周期，属于该跟踪提供程序，不能解释为本机 HWiNFO 或 WMI 的 5 秒更新机制。 [热诊断文档](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/examples--requirements-and-diagnostics#performance-counters) · [WmiPerfInst](https://learn.microsoft.com/en-us/windows/win32/wmisdk/wmiperfinst-provider) · [热管理设计](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/design-guide)

`PDH_RAW_COUNTER.TimeStamp` 表示计数器数据收集时间；`PdhCollectQueryDataWithTime` 返回查询中第一项计数器取得数据的时间。即使改用 PDH，这两种时间也不能直接替代 CPU/EC 的物理采样时刻。官方 WMI 性能脚本模式使用 `SWbemRefresher` 注册集合并刷新，当前 PowerShell 入口则逐次 Get-CimInstance，后续可核对这一层差异；尚不能归因为缓存，也不能据此宣布旧结果无效。 [PDH 原始数据](https://learn.microsoft.com/en-us/windows/win32/api/pdh/ns-pdh-pdh_raw_counter) · [带时间的收集](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhcollectquerydatawithtime) · [WMI 脚本刷新](https://learn.microsoft.com/en-us/windows/win32/wmisdk/refreshing-wmi-data-in-scripts)

本机资料的限定静态核对：

- 2026-11-09 保存的 DSDT 把 `XHPP` 声明为 EC 地址空间 0x3E 的低 7 位。ECTZ 普通 `_TMP` 分支返回 `2732 + 10 × XHPP`，没有触发新测温、等待新样本或读取样本时间的代码；另有 ECON/THOT 特殊分支返回常量，THOT 分支还清除标志。不能将这些条件性路径描述为每次查询必然执行，也不能从地址声明推导实际 EC 内部存储。 [EC 字段](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-66-direct-dsdt-readonly/logs/current-dsdt.dsl:70439>) · [ECTZ 方法](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-66-direct-dsdt-readonly/logs/current-dsdt.dsl:71216>)
- TZ00 的 BIOS SSDT 模板在 `\_SB.DTSE == 1` 时读取 `\_SB.PDTS`，在其他分支使用 CRTT、热事件值或 XHPP。`\_SB.PDTS` 已定位到另一个 CPU SSDT 的 PNVS SystemMemory 字段；它不是根 GNVS 的同名字段，也不是 OEM GPS 返回缓冲区的 PDTS。模板中的地址不能当成当前有效地址，更不能用于实际内存访问。 [TZ00 方法](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-52-acpi-firmware-interface-extraction/aml/SSDT-f94c762db53c.dsl:470>) · [PNVS 定义](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-52-acpi-firmware-interface-extraction/aml/SSDT-44133a7e5936.dsl:109>)
- EC `_Q27` 设置 THOT 并通知 ECTZ；GPE `_L62` 在条件满足时通知 TZ00 并清 DTSI。均未给出温度变化的固定通知周期。TZ00 `_TSP` 仅读取 GNVS 的 TSPV，当前值不在静态资料中。在历史 DSDT 与选定 TZ00/OEM SSDT 三份文件中未找到 `_TZP`/`_TFP`，不能外推整个当前 ACPI 命名空间都没有。 [EC 通知](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-66-direct-dsdt-readonly/logs/current-dsdt.dsl:70774>) · [GPE 通知](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-66-direct-dsdt-readonly/logs/current-dsdt.dsl:26338>) · [策略周期](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-52-acpi-firmware-interface-extraction/aml/SSDT-f94c762db53c.dsl:706>)
- 在同一保存目录的既有 DSL 中定点检索 DTSE/PDTS/DTSI，已找到 PNVS 定义和 DTSI 清零，但未找到产生 `\_SB.PDTS` 新读数的 AML 写入者或周期实现。不能仅凭 PNVS 名称断言由 SMM 或哪个模块更新。EC XHPP 后台刷新同样未闭合；当前实际加载的 SSDT 与所走分支未重新查询。

因此，当前可以保留 Windows 热区作为温度观察数据，但证据不足以把它作为 CPU 短负载的唯一停测依据。未知不等于传感器已损坏。持续 PDH 查询只用于比较 WMI 与 PDH，仍不能单独认证 EC/固件样本年龄。真正的温控验收仍需要合适的响应时间证据，或另一个已验证的 CPU 温度通道。机制核对阶段仅记录候选方向；后续工具准备及已执行的对照见以下两节，没有让用户原样重录 CSV。

### PDH 与 WMI 对照工具离线准备

以下保留执行前的准备记录。`pdh_thermal_reader.py` 持续复用同一 PDH 查询，固定读取 ECTZ 和 TZ00 的 Temperature；`pdh_wmi_thermal_probe.py` 在同一时段隐藏启动原 PowerShell WMI 采集脚本，保留两路各自时间与原始状态。对照使用相同 K 单位的 Temperature，不能把 WMI HighPrecisionTemperature 的量化或两次调用时差误认为温度误差。 [范围与单行入口](../.tools/main-measurement-2026-11-20/README.md#pdh-与-wmi-温度对照工具2026-11-21)

目标每 500 ms 采一组，每路最多 60 组，PDH 采集发起预算 30 秒，慢调用后不补发；底层同步 API 没有应用级硬超时。PDH 明确区分调用返回值与各计数器 CStatus，失败不沿用旧帧，关闭失败不算完成。WMI 完成后核对退出码、文件归属、两热区及错误；异常/取消时停止自建子进程并保存已有 PDH 帧及子进程输出。旧 WMI 脚本循环结束才落盘，因此强制结束时不能保证保存其部分样本。文件与 PowerShell 临时缓存均在工程内，原 WMI 脚本和旧日志不变。

主线程 20/20 项纯替身测试通过（PDH 模块 10 项、协调入口 10 项），包括 64 位布局/状态、真实模块接假 API 的组合用例、失败时释放、超时/取消、两路结果保存、30 秒预算与不覆盖已有结果。独立审查及阻止真实 WinDLL 的替身复跑通过，未发现阻断问题；其指出的 WMI 取消后部分样本可能未落盘限制已记明。 [本次测试日志](../.tools/main-measurement-2026-11-20/pdh-wmi-offline-tests-2026-11-21.txt) · [摘要与范围](../.tools/main-measurement-2026-11-20/pdh-wmi-preparation-verification-2026-11-21.json)。这是诊断工具的离线验证，不增加产品历史 327/327 的计数，也没有执行真实 PDH/WMI 查询。

准备时计划的一次实机范围为当前档位静置约 30 秒的两路读取，不启动测试负载、不切档、不改参数、不操作 HWiNFO。后续用户已经批准并执行，结果见下一节；准备快照中的待许可状态仅属于当时记录。对照仅有助于检查采集层：一致不能证明 EC 已刷新，不一致也需先考虑调用时刻和量化差异。工具输出的温度新鲜性与 CPU 负载就绪标志保持 false。

### PDH 与 WMI 本次采集和离线恢复

用户批准的一次两路只读对照已执行，没有启动测试负载、切档、调参、安装驱动或控制服务。首次沙箱内运行时 PdhOpenQueryW 返回 0，但首次 PdhAddEnglishCounterW 返回 `0xC0000BC8`（`PDH_CANNOT_READ_NAME_STRINGS`，无法读取计数器名称/帮助文本），所以取得 0 帧、未启动 WMI，并成功关闭查询。说明后经正常审批在沙箱外执行同一已审脚本。 [首份原始报告](../.tools/main-measurement-2026-11-20/pdh-wmi-thermal-result-1795259526968325300.json) · [官方错误码](https://learn.microsoft.com/en-us/windows/win32/perfctrs/pdh-error-codes)

实际采集父入口覆盖北京时间 **19:13:44.500776–19:14:14.982160**。PDH 60 帧已保存，打开、添加、收集、raw/formatted API、CStatus 和关闭状态均为 0。WMI 子进程退出 0，独立文件是 `capture_completed`、59 帧、无采样错误；其起止 **19:13:44.9014710–19:14:14.9184020** 均在父入口范围内。两路各自的两个热区每帧均齐全且同值，PDH raw 与 formatted 也逐项一致。

汇总过程仍然失败：终端先出现 Python 子进程读取线程的 UTF-8 `UnicodeDecodeError`（字节 0xbb、位置 90），原报告记录 stdout=null 和随后的 `splitlines` AttributeError，入口退出 1。执行版指定父进程按 UTF-8 解码，却未明确 PowerShell 输出编码，造成路径输出解码失败。原输出字节未保留，不能从 JSON 反推其确切编码。**原父报告仍为 `capture_incomplete`**；现在是通过原始文件、子进程退出信息及时间范围核对后另存离线关联，不把原汇总流程改写为成功。

- [父入口原始报告](../.tools/main-measurement-2026-11-20/pdh-wmi-thermal-result-1795259624500776500.json)，SHA256 `C68F62CF33E73BC8B629E148DE228687AD9055C030BAE1DE94805E82538ED4DF`。
- [独立 WMI 原始报告](../.tools/main-measurement-2026-11-20/windows-thermal-comparison-639308564249014710.json)，SHA256 `FBE21A29AB465040E51C15C1B87832A10773DAEFD99AD08DFACFDD3961613FE7`。
- [离线恢复分析](../.tools/main-measurement-2026-11-20/pdh-wmi-thermal-analysis-2026-11-21.json)，保存三份原结果哈希、状态、关联方法、重复段和逐次配对。旧 HWiNFO CSV 没有参与本轮比较。

| 项目 | 直接 PDH | WMI |
| --- | --- | --- |
| 有效温度帧 | 60 | 59 |
| Temperature 范围 | 341–358 K | 341–358 K |
| 相邻读数变化次数 | 13 | 13 |
| 最长连续同值段 | 第 44–58 帧，15 帧，344 K | 第 41–55 帧，15 帧，344 K |
| 该段收集/调用中点跨度 | 7.0079456 秒 | 7.0635849 秒 |

仅使用双方的 `Temperature`（K），以共同中点覆盖范围内的每个 WMI 查询中点匹配最近 PDH 收集中点；纳秒整数保留源时间精度。两个热区经逐帧一致性核对后用 ECTZ 代表，不把两个相同热区当成两份独立证据。末两帧 WMI 中点晚于 PDH 中点覆盖终点，排除。得到 **57 对，其中 55 对完全相同**；PDH−WMI 为 **−2 至 +3 K**，平均 +0.017544 K，平均绝对差 0.087719 K，近邻时间距离 3.2359–134.7225 ms。两个不同点为 WMI 41 / PDH 43（−2 K，PDH 早 65.3863 ms）及 WMI 56 / PDH 58（+3 K，PDH 早 115.41175 ms）。这些是近邻读数差，不是已标定的测温误差。

PDH collect/raw 的 FILETIME 每帧相等且严格递增，相邻间隔 485.976–505.6602 ms；WMI 的六个提供程序时间字段仍全为空。WMI 首次调用跨度 839.4212 ms，其余 16.1436–25.2628 ms，中点也不是物理采样时刻。约 7 秒同值段不能区分温度稳定、整数取整或上游缓存，更不能当成“确定延迟 7 秒”。

本轮没有证据把重复读数主要归因于 WMI 桥；改为直接 PDH 也未消除同值段。两路可能共用上游数据，一致不能证明底层温度刚更新。最大样本年龄与可靠延迟仍未知，**CPU 短负载的温控来源未验收**，不据此设置补偿或放宽温控条件。

编码修复仅修改协调入口和替身测试：通过 `-Command` 设置无 BOM UTF-8，转义固定脚本路径，原脚本抛错仍退出 1；父进程改用 binary pipes，先保存 stdout/stderr 的 Base64 原字节，再严格解码。解码失败保留已有帧和原字节，标为不完整，不继续解析结果路径。正常与清理共用输出处理，原脚本、固定哈希、文件归属、取消清理和独占新建约束保持。

实现代理先复现失败再修复；主线程独立 **23/23** 项纯替身回归通过（原 20 + 非 ASCII 路径、错误 UTF-8、清理时字节保留 3 项），测试期间阻止真实 DLL 加载和子进程创建。独立静态审查无确定阻断，4 份 Python 语法检查通过。修正版没有实际运行 PowerShell 中文输出全流程，**未实机复跑，也不要求重新采集**。准备快照与原日志保留，产品源码未改、历史 327/327 产品测试未重跑。 [主线程测试原始输出](../.tools/main-measurement-2026-11-20/pdh-wmi-encoding-main-tests-2026-11-21.txt) · [修复前后转录](../.tools/main-measurement-2026-11-20/pdh-wmi-encoding-offline-tests-2026-11-21.txt) · [文件摘要和执行范围](../.tools/main-measurement-2026-11-20/pdh-wmi-execution-verification-2026-11-21.json)

## CPU 基准负载与功耗对齐

- `cpu-sha256-64k-v1` 固定输入为重复 256 次的 `0..255` 字节序列。每批 12 组，每组 32 次，运行时并行度上限为 12。每次用 .NET 的 `SHA256.HashData` 计算，再与离线独立生成的 32 字节摘要逐字节比较。一批全部完成且校验成功后才计数。 [CPU 规格](https://www.intel.com/content/www/us/en/products/sku/213805/intel-core-i511400h-processor-12m-cache-up-to-4-50-ghz/specifications.html) · [SHA256.HashData](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.sha256.hashdata?view=net-10.0)
- 读取 EMI 首帧前完成预热。计分累计整批完成次数，达到目标时长后读取尾帧，以首帧完成到尾帧开始之间的实际秒数计算成绩。CPU 和 GPU 诊断复用同一套 EMI 设备时差检查。每批前和发布成绩前检查安全状态和取消。计分入口接管本轮独占的 EMI 读句柄，完成、取消和错误时都关闭。
- Tests 与 App Dev 构建均为 0 警告、0 错误，323/323 项离线回归通过。小样本运行真实 SHA-256。替身 EMI 与假时钟覆盖首尾读数、计分排除预热、失败与取消后的释放、温控检查失败以及设备时差越界。 [全量回归](../.tools/build-environment/logs/cpu-calibration-offline-all.log) · [Tests 构建](../.tools/build-environment/logs/cpu-calibration-tests-build.log) · [App Dev 构建](../.tools/build-environment/logs/cpu-calibration-app-dev-build.log)
- CPU 实机入口需要通过标定的温度来源。已定位 GCU 的热区选择规则，并与同机型固件资料对照。 [GCU 温度数据来源](#gcu-温度数据来源)

## CPU 计分温控检查

- 带功耗的 CPU 计分接收同一单调时钟上的温度样本时间，以及调用方提供的停测线和样本有效期。缓存在重复读取时保留原采样时间。检查覆盖预热和计分的每批开始、EMI 首帧读取前、成绩返回前。达到停测线、读取失败、读数无效、时间缺失、超前或过期时结束采集并释放 EMI。 [计分入口](../.tools/main-measurement-2026-11-20/cpu-calibration/CpuCalibrationCapture.cs)
- 4 项新增离线用例使用替身 EMI、温度和时钟复现启动前拒绝、批间样本过期、成绩返回前超温和无效限值。Tests 和 App Dev 构建均为 0 警告、0 错误，327/327 项回归通过。 [Tests 构建](../.tools/build-environment/logs/cpu-thermal-safety-tests-build.log) · [App Dev 构建](../.tools/build-environment/logs/cpu-thermal-safety-app-dev-build.log) · [全量回归](../.tools/build-environment/logs/cpu-thermal-safety-all-tests.log)
- 现有 5 次热区查询耗时约 17–891 ms，10 条热区记录的提供程序时间字段均为空。Windows 性能计数器提供本地数据采集时间。停测需要能确定温度样本年龄的来源。实机短跑前先用独立的 CPU 数字温度读数与热区对照，核对读数来源和延迟后再定停测线与有效期。 [原始查询记录](../.tools/main-measurement-2026-11-20/windows-cpu-counters-idle-639308025238741584.json) · [Microsoft 计数器时间戳](https://learn.microsoft.com/en-us/windows/win32/api/pdh/ns-pdh-pdh_raw_counter) · [Intel 11 代处理器温度传感器](https://cdrdv2-public.intel.com/631121/631121_TGL%20Datasheet%20Volume1of2%20rev012_PUBLIC.pdf#page=76)

## CPU 温度和频率：本机只读结果

- 在当前档位、不启动测试负载，查 `root\cimv2` 中的 `Win32_PerfFormattedData_Counters_ThermalZoneInformation` 和 `Win32_PerfFormattedData_Counters_ProcessorInformation`。沙箱内两类查询都返回 `AccessDenied`，没有读到实例；经审批在沙箱外完成一轮 5 组查询，每组之间至少等待 1 秒，首次开始至最后结束约 6.37 秒。 [沙箱内错误](../.tools/main-measurement-2026-11-20/windows-cpu-counters-idle-639308023377720292.json) · [成功采集原始记录](../.tools/main-measurement-2026-11-20/windows-cpu-counters-idle-639308025238741584.json)
- `\_TZ.TZ00` 和 `\_SB.ECTZ` 每组读数一致：`Temperature` 为 340 或 341 K（约 67–68 °C），`HighPrecisionTemperature` 为 3402 或 3412。两个实例同步变化不能证明它们取自同一个传感器，也不能证明读到 CPU 封装或核心温度。 [Microsoft 热区计数器单位](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/examples--requirements-and-diagnostics#performance-counters) · [热区可以包含多个设备](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/design-guide#thermal-policy-control)
- 每组有 12 个逻辑处理器实例和 2 个汇总实例，70 个 `ProcessorFrequency` 字段均为 `806`。本次得到的是计数器读数，不是计分窗口内的有效频率。80 条实例记录的提供程序时间戳和时基字段全为空；日志中的本机查询边界只能说明调用时间，不能确认传感器的实际更新时间。 [Microsoft 处理器计数器示例](https://learn.microsoft.com/en-us/windows/win32/perfctrs/using-the-perflib-functions-to-consume-counter-data)
- 这轮采集保持当前档位和日常负载。热区温度作为后续对照的基线，独立 CPU 短负载需先确认传感器和读数延迟。计分使用 SHA-256 完成次数和窗口时长。 [温控检查说明](#cpu-计分温控检查)

## GCU 温度数据来源

- 固定版本 `GCUService.exe` 的 `CPUInfo` 初始化从 `Thermal Zone Information` 读取 `Temperature`。遇到多实例类别时，按 `.NET` 返回的实例顺序遍历，选第一个具有计数器的实例。读取温度时丢弃第一次 `NextValue()`，将第二次读数减去 273.2 并转成整数。构造过程捕获异常并记日志，计数器为空时温度方法返回 0。两个初始化方法共 226 字节 IL、92 条指令，分支边界检查通过。 [初始化 IL](../.tools/main-measurement-2026-11-20/gcu-cpu-temperature-init-il.txt) · [温度取值 IL](../.tools/main-measurement-2026-11-20/gcu-cpu-route-il.txt) · [Windows 温度计数器说明](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/examples--requirements-and-diagnostics#performance-counters)
- 复用同一台 GM5TGEO 在 2026-11-09 保存的 DSDT 和同机型 BIOS 的 SSDT 模板。历史已加载 DSDT 中，`\_SB.ECTZ._TMP` 在 EC 可用且没有热事件标记时，返回 `2732 + 10 × XHPP`，单位为 0.1 K。热区代码与 BIOS DSDT 模板同段逐行一致。`XHPP` 来自嵌入式控制器。`\_TZ.TZ00._TMP` 的 BIOS SSDT 模板按 `DTSE` 等状态选取 `CRTT`、`PDTS` 或热事件分支，普通回退也读取 `XHPP`。两处读数可以经由同一个 EC 字段返回，符合上轮两热区逐帧一致的现象。 [历史实机 DSDT](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-66-direct-dsdt-readonly/logs/current-dsdt.dsl:71209>) · [BIOS SSDT 模板](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-52-acpi-firmware-interface-extraction/aml/SSDT-f94c762db53c.dsl:470>) · [ACPI 温度对象](https://uefi.org/specs/ACPI/6.6/11_Thermal_Management.html#tmp-temperature)
- 另一个 OEM SSDT 模板在 `GPS` 的 `CPUT` 分支将 `XHPP` 放入返回缓冲区的 `PDTS` 字段。这说明固件在该路径把 `XHPP` 作为 CPU 温度提供。按历史 `ECTZ` 普通分支换算，空闲日志的 3402、3412 分别对应 `XHPP` 为 67、68。这组值吻合该分支，`TZ00` 的实际分支仍需核对。 [OEM SSDT 的 CPU 温度分支](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-52-acpi-firmware-interface-extraction/aml/SSDT-ba24b32808a7.dsl:1432>)
- 历史 DSDT 原始 AML 的 SHA256 为 `D4F26D480890F68893E440F9641638639C1C3D179FCFC7DF546BC61368DC33CF`。两个 SSDT 模板原始 AML 的 SHA256 分别为 `F94C762DB53C5C30A58DAC032F086B98BB1E937568DE068A15E6F26F4E974106` 和 `BA24B32808A7EEAF04929B4C7945CCDEE5AA3B13F9A0B5ED84AA9AEBDFA3C24E`。三个输入均与保存记录一致。 [历史采集清单](<D:/Chrome/Downloads/OpenRevo-插件/Lock Charging Limit/work-runs/20261109-66-direct-dsdt-readonly/raw-acpi/manifest.json:2>)
- 实际服务所选实例、当时生效的 SSDT 分支、EC 字段对应的具体 CPU 传感器和读数延迟仍待确认。模板中的 `_TSP` 读取 `TSPV`，其用途是 Windows 被动散热策略。准备 CPU 独立试跑前，需得到可追溯到 CPU 的温度以及可用于停测的响应时间。 [ACPI 被动散热采样周期](https://uefi.org/specs/ACPI/6.6/11_Thermal_Management.html#tsp-thermal-sampling-period)

## GPU 短负载功耗标定（2026-11-21）

独立命令行程序复用已验证身份的 NVML 读取组件。Direct3D 11 指定唯一匹配 `10DE:25A2` 和子系统 `0x11401D05` 的适配器，设备创建后再次核对身份和 LUID。每次只提交一批计算，按 2 秒期限等待 GPU 完成通知。停载观察结束后读回最后一批计算结果并逐项复算。 [Microsoft 设备创建](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-d3d11createdevice)

- 三个阶段依次为约 2 秒基线、4 秒负载和 2 秒停载观察，目标采样间隔为 250 ms。用第一批调用开始和最后一批确认完成标记负载起止，再按 NVML 查询时间对照功耗。末尾的 `load` 帧可能采在最后一批完成之后。各帧累计已完成批数用于估算分段计算速率。
- 温度停止线采用驱动报告的降频阈值减 10 °C。每次采样和每批提交前检查交流供电。供电异常、温度到线、读数失败或 `Ctrl+C` 会停止继续提交，已提交的一批可能仍在执行。关闭 NVML 和保存结果时保留 `Ctrl+C` 处理，日志记录采集状态、已有采样、出错原因和关闭状态。 [Microsoft 供电状态](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getsystempowerstatus) · [NVIDIA 温度查询](https://docs.nvidia.com/deploy/archive/R550/nvml-api/group__nvmlDeviceQueries.html)
- v1 标定程序集隔离还原和编译成功。无参数及多余参数的入口检查均退出 `2`，均未创建结果。新增 6 项采样阶段、温度阈值和批间断电的替身用例。断电用例先复现多提交三批，修正后全量 **302/302** 通过。独立标定程序、Tests 和 App Dev 的离线构建均为 0 警告、0 错误。 [v1 标定构建](../.tools/build-environment/logs/gpu-calibration-v1-build.log) · [v1 全量回归](../.tools/build-environment/logs/gpu-calibration-v1-all-tests.log)

### v1 手动实测

用户手动运行 `d3d11-uint-mix-v1`。采集成功，4.0049 秒内完成 328 批，末批读回一致，NVML 正常关闭。32 帧图形频率均为 1740 MHz，温度为 53–54 °C，本轮停测线为 87 °C。原始文件 SHA256 为 `882D35E4A1802E6C9C5B0EF565AD0A507C6C233BAC5D3F9C7089075FA5493C49`。 [v1 原始日志](../.tools/main-measurement-2026-11-20/gpu-calibration/gpu-calibration-result-639307989672813166.json)

| 采样阶段 | 帧数 | 平均功耗 | 读数范围 |
| --- | ---: | ---: | ---: |
| 负载前 | 9 | 16.759 W | 16.697–16.803 W |
| 负载中 | 15 | 16.875 W | 16.773–16.915 W |
| 负载开始约 1 秒后的负载样本 | 12 | 16.893 W | 16.869–16.915 W |
| 停载后 | 8 | 16.768 W | 16.669–16.869 W |

负载开始约 1 秒后的样本平均只增加 0.134 W。停载后约 1.03 秒取到首个落回本轮基线范围的读数。功耗相差与基线约 0.106 W 的波动幅度接近，增量和回落读数供复测对照。正式测算的平均功耗区间和计分对齐仍需更明显的负载变化来标定。 [NVIDIA 功耗语义](https://docs.nvidia.com/deploy/archive/R550/nvml-api/group__nvmlDeviceQueries.html)

十五段负载采样区间里有九段完成 17 批，对应每批约 15 ms 的平均周转时间。批次等待中的 `Thread.Sleep(1)` 可能受 Windows 计时精度影响。排队和 GPU 执行时间仍待分别测量。 [Microsoft Thread.Sleep 计时说明](https://learn.microsoft.com/dotnet/api/system.threading.thread.sleep#remarks)

### v2 批次等待

v2 用 `IDXGIDevice2::EnqueueSetEvent` 唤醒等待 GPU 的线程。完成事件也可能由设备移除触发，唤醒后检查设备状态和 2 秒期限，确认后才计入一批。 [Microsoft 完成事件](https://learn.microsoft.com/en-us/windows/win32/api/dxgi1_2/nf-dxgi1_2-idxgidevice2-enqueuesetevent) · [Microsoft 设备状态查询](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-id3d11device-getdeviceremovedreason)

Tests 和 GpuCalibration 离线构建均为 0 警告、0 错误。全量 305/305 通过，新增三个纯 .NET 用例覆盖完成信号、超时和取消。 [v2 标定构建](../.tools/build-environment/logs/gpu-calibration-v2-build.log) · [v2 全量回归](../.tools/build-environment/logs/gpu-calibration-v2-all-tests.log)

### v2 手动实测

- 约 4 秒内收到 28,349 次批次完成事件。负载开始约 1.75 秒后的功耗为 50.016–50.551 W，最高温度 60 °C，停测线 87 °C。停载后约 1.79 秒的最后一帧仍为 22.326 W。基线 339 帧中有 331 帧集中在负载开始前 1 ms 内。分析基线时应避免让密集读数主导均值。
- NVML 正常关闭。暂存区调用 `Map(READ, DO_NOT_WAIT)` 时返回 `0x887A000A`，表示资源仍忙，末批没有完成逐值校验，结果为 `capture_incomplete`。原始 JSON 的 SHA256 为 `3509D79049C8015629FA16457E92B0CAD175211A81DDAEF49C5D0FADB1B02B4C`。 [v2 原始日志](../.tools/main-measurement-2026-11-20/gpu-calibration/gpu-calibration-result-639307996046657994.json) · [Microsoft Map 文档](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-id3d11devicecontext-map)

### v3 读回与采样修正

- 末批读回在 `CopyResource` 后显式 `Flush`，以 `Map(READ, DO_NOT_WAIT)` 的状态判断缓冲区是否可读。仅在 `DXGI_ERROR_WAS_STILL_DRAWING` 时等待后重查，同一 2 秒期限从发起复制时计起。超时、取消和其他 HRESULT 都会结束本轮校验。映射成功后逐值复算，并在退出映射范围时执行 `Unmap`。 [Microsoft CopyResource 文档](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-id3d11devicecontext-copyresource) · [Microsoft Flush 文档](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-id3d11devicecontext-flush)
- 基线和冷却常规帧至少相隔 250 ms，醒来后按单调时钟核对采样时间，基线结束时单独取一帧。正的等待时长向上取整到毫秒，避免亚毫秒等待被 `Thread.Sleep` 截断为零。 [Microsoft Thread.Sleep 文档](https://learn.microsoft.com/en-us/dotnet/api/system.threading.thread.sleep#remarks)
- Tests 和标定入口离线构建均为 0 警告、0 错误。全量 **309/309** 通过。新增 4 项覆盖暂忙后可读、原期限到时、原始错误码和取消的用例。扩展 1 项既有用例覆盖静置阶段提前唤醒和毫秒截断。 [v3 构建日志](../.tools/build-environment/logs/gpu-calibration-v3-build.log) · [v3 全量回归](../.tools/build-environment/logs/gpu-calibration-v3-all-tests.log) · [运行命令](../.tools/main-measurement-2026-11-20/README.md#gpu-短负载功耗标定2026-11-21)

### v3 本机复测

- Codex 直接运行一次 `d3d11-uint-mix-v3`，退出码 0。约 4.0000 秒完成 28,486 批，末批 65,536 个结果逐项读回一致。`status` 为 `capture_completed`，`last_batch_verified` 和 `nvml_shutdown_succeeded` 均为 `true`，错误列表为空。原始 JSON 的 SHA256 为 `6B88D7CD126ED4394623A613B9D16DCE3A2DA57BEC8226BF78B2236B65D67A16`。 [v3 原始日志](../.tools/main-measurement-2026-11-20/gpu-calibration/gpu-calibration-result-639308001996860981.json)
- 记录 9 帧基线、15 帧负载、8 帧冷却。扣除单独取的基线边界帧，两个静置阶段的相邻读数间隔为 250.13–251.57 ms。基线 16.725–16.851 W，均值 16.805 W。负载开始约 1.50 秒后读数为 49.639–50.659 W，均值 50.092 W。温度最高 59 °C，停测线 87 °C。
- 停载约 1.76 秒后的末帧为 22.274 W，仍高于基线。正式测算的功耗区间与计分窗口仍待对齐。

正式测算仍需接通调参读回、恢复监护和可信存储。

## GPU 计分与功耗联合采样

- 在独立标定程序内复用同一个 D3D11 负载和已有 EMI、NVML 读取组件。v3 本机实测约在负载开始 1.5 秒后达到 50 W，本次诊断选 2 秒预热和 4 秒提交预算。CPU 能量首帧读完后开始计批。累计至少 1 秒后读取 GPU 功耗、频率和温度，随后读取 CPU 能量尾帧，结束负载。
- 成绩为窗口内完成的批数除以本地窗口秒数。本地窗口从 CPU 首帧读完到尾帧开始。按同一单调时钟检查 GPU 名义 1 秒平均区间、两次 CPU 读数的本地边界及设备时差。试跑采用 5 ms CPU 计时容差。GPU 相邻批次完成间隔以及最后一批到 CPU 尾帧开始的间隔都以 250 ms 为上限。 [NVML 平均功耗](https://docs.nvidia.com/deploy/archive/R550/nvml-api/group__nvmlDeviceQueries.html)
- 冷却观察后逐值复算最后一个计分批次。只有末批读回、NVML 关闭及采集状态都成功，才发布成绩和原始窗口。验收时核对同一份 `gpu-window-result-*.json` 内的窗口边界、实际功耗、批数和末批校验。驱动平均功耗实际覆盖的边界、正式预热时间和不同档位的重复性仍待标定。 [联合采样命令](../.tools/main-measurement-2026-11-20/README.md#gpu-计分与功耗联合采样2026-11-21)
- Tests、标定工具和 App Dev 离线构建均为 0 警告、0 错误，311/311 回归通过。两项新增用例覆盖预热批次排除、窗口计分及 CPU 计时误差边界。 [标定构建](../.tools/build-environment/logs/gpu-window-build.log) · [全量回归](../.tools/build-environment/logs/gpu-window-all-tests.log)

### 联合窗口本机试跑

- 首次执行在 `CreateFileW` 打开 EMI 时返回 `Win32 5`，即拒绝访问。退出码为 1，GPU 负载尚未启动，样本和批数均为 0，NVML 正常关闭。原始 JSON 的 SHA256 为 `777E564B17E2A4BDA69EFA9848D31844DF2FC9F9D925B13633C9DD7FD3C7EC36`。 [首次原始日志](../.tools/main-measurement-2026-11-20/gpu-calibration/gpu-window-result-639308009274665144.json) · [Microsoft 错误码](https://learn.microsoft.com/windows/win32/debug/system-error-codes--0-499-)
- 两个读取组件使用相同的 EMI 设备路径和只读打开参数，早前 Python 探针成功打开。使用 `require_escalated` 复测同一 DLL，SHA256 为 `DA0A1C1A7283190BC63A9C0FB2E6AADF37A93F407D07F05BB9906DC1DEF79E58`，进程记录管理员令牌为 `True`，退出码为 0。复测同时改变了沙箱和令牌条件，单独的必要条件仍待验证。
- 约 3.0007 秒共完成 21,211 批。预热阶段完成的 14,051 批排除在成绩外。计分窗口从 CPU 首帧结束到尾帧开始，1.0006852 秒内完成 7,160 批，复算为 7,155.097 批/秒。CPU 能量增加 6,074,278,333 pWh，设备时差 1.0007024 秒，复算得 21.8521 W。GPU 查询在 CPU 首帧结束约 1.0003321 秒后开始，在尾帧开始前完成，返回 50.288 W、1965 MHz 和 59 °C。
- 记录 9 帧基线、12 帧负载、8 帧冷却。最高温度 59 °C，停测线 87 °C。`status` 为 `capture_completed`，末批逐值校验通过，NVML 正常关闭，错误列表为空。成功 JSON 的 SHA256 为 `C1C856D2B5C5824F6CD4D48DAF52AF037266243B6F26352EFAB97F9C2F50EEDB`。驱动平均区间的实际覆盖和不同档位的重复性仍需标定。 [复测原始日志](../.tools/main-measurement-2026-11-20/gpu-calibration/gpu-window-result-639308010964051559.json)

## CPU 和 GPU 时间对照诊断（2026-11-21）

联合采集工具沿用本机已验证的 EMI 路径和固定哈希 NVML 库，记录 9 帧 CPU 能量和 8 帧 GPU 遥测。准备阶段核对了 NVML 文件哈希和 `nvmlDeviceGetFieldValues` 的导出名。字段 `185`、范围 `0` 请求约 1 秒平均的 GPU 功耗。JSON 保留每次查询的时间边界、函数状态、字段状态和原始读数。 [NVIDIA 功耗字段](https://docs.nvidia.com/deploy/archive/R550/nvml-api/group__nvmlFieldValueEnums.html) · [NVIDIA 字段返回结构](https://docs.nvidia.com/deploy/archive/R550/nvml-api/structnvmlFieldValue__t.html)

- CPU 的 `cpu_measurement_times` 按顺序对应 `cpu.calls` 中的 `IOCTL_EMI_GET_MEASUREMENT` 调用，包括返回失败的调用。每次调用前后各记录精确系统 UTC 时间、计入睡眠的 Windows 中断时间和不计睡眠的 Windows 中断时间。每组时钟读数由两次本地单调时间界定。用包能量通道的 `time_100ns` 分别对照两种中断时间，检查起点和本轮走时是否与设备时间一致。 [Microsoft EMI 时间字段](https://learn.microsoft.com/en-us/windows/win32/api/emi/ns-emi-emi_channel_measurement_data) · [Windows 精确系统时间](https://learn.microsoft.com/en-us/windows/win32/api/sysinfoapi/nf-sysinfoapi-getsystemtimepreciseasfiletime) · [Windows 中断时间](https://learn.microsoft.com/en-us/windows/win32/sysinfo/interrupt-time)
- GPU 的 `power_average_field.timestamp_unix_us` 在字段有效时给出 NVML 返回的 Unix 微秒时间。与同一次查询前后的 `unix_ns` 对照，并观察相邻帧中字段时间的变化。`latency_us` 是字段在 NVML 内部更新的耗时。平均功耗所覆盖的实际时间边界仍需随负载标定。 [NVIDIA 字段返回结构](https://docs.nvidia.com/deploy/archive/R550/nvml-api/structnvmlFieldValue__t.html)

`capture_completed` 表示 CPU 能量和常规 GPU 读数已采齐。带时间戳的平均功耗字段是否可用由它的两层状态、时间戳和数值判断。本机时间对照见下文，测算窗口的计分标定需要独立负载。 [采集命令](../.tools/main-measurement-2026-11-20/README.md#cpu-和-gpu-时间对照采集2026-11-21)

首次手动运行输出 `function 'QueryInterruptTimePrecise' not found`。本机 AMD64 `KernelBase.dll` 的导出表包含精确 UTC 和两个精确中断计时函数。脚本改从该系统库绑定时钟。模拟实际导出差异的用例修正前失败，修正后通过，联合采集及功耗字段两组共 15 项离线用例通过。 [首次采集日志](../.tools/main-measurement-2026-11-20/telemetry-timing-result-1795199734644743600.json)

### 手动复测结果

修正版日志为 `capture_completed`，记录 9 次 CPU 能量读取和 8 组交错的 GPU 查询。EMI V2 返回 4 个通道，12 次 IOCTL 和打开、关闭状态均为 0。NVML 枚举出 1 张卡，PCI `0000:01:00`、设备 ID `0x25A210DE`、子系统 ID `0x11401D05` 匹配。初始化、枚举、取句柄、PCI、各帧常规查询、平均功耗字段两层状态和关闭均为 0。原始 JSON 为 37,830 字节，SHA256 `E121FB007F8227B2E755282917DB22FC8A5E7E44B0EBDD31081698C557DE20F2`。 [复测原始日志](../.tools/main-measurement-2026-11-20/telemetry-timing-result-1795200040803159700.json)

- CPU 取通道 0 的 `RAPL_Package0_PKG`。8 段能量和设备时间均递增，间隔 250.5780–253.0654 ms，分段平均功耗 16.2401–20.3119 W。首末能量差为 10,005,321,667 pWh，时间差为 20,091,295 个 100 ns 单位。按 `0.036 × 能量差 ÷ 时间差` 得到 2.0091295 秒的封装平均功耗 17.9277 W。 [EMI 能量与时间](https://learn.microsoft.com/en-us/windows/win32/api/emi/ns-emi-emi_channel_measurement_data)
- 9 个 CPU 设备时间均落入各自调用的两种 Windows 中断时间边界。相对计入睡眠的中断时间，设备读数在调用前记录之后 13.5–22.2 µs、调用后记录之前 7.2–9.1 µs。对不计睡眠的中断时间，对应为 12.8–21.4 µs 和 7.6–9.5 µs。8 个设备时间增量也均落在相邻调用的本地单调时差范围内。以首末两次调用估算的本地时差范围为 2009.1043–2009.1485 ms。 [Windows 中断时间](https://learn.microsoft.com/en-us/windows/win32/sysinfo/interrupt-time)
- GPU 常规读数与字段 185 的 GPU 范围读数 8/8 相同，为 16.528–16.743 W。各帧图形频率 1740 MHz、温度 52 °C。用 `timestamp_unix_us × 1000` 对照 `unix_ns`，8 个字段时间戳均在各自查询前后的记录之间，距后界 9.0–45.6 µs，提前、越过后界和重复时间戳均为 0。相邻字段时间戳间隔 250.640–251.051 ms，3 对相邻功耗值相同。 [NVML 字段时间语义](https://docs.nvidia.com/deploy/archive/R550/nvml-api/structnvmlFieldValue__t.html)

本次结果验证了短时间内两路只读采集及时间对照。正式负载下，GPU 约 1 秒的平均区间起止、底层功耗读数的更新节奏、CPU 容差和计分区间仍需标定。C# 采样组件仍待实机验收。 [NVIDIA 平均功耗字段](https://docs.nvidia.com/deploy/archive/R550/nvml-api/group__nvmlFieldValueEnums.html)

## CPU 和 GPU 采样组件（2026-11-21）

`BenchmarkTelemetrySampler` 复用 Windows EMI 和 NVML。负载方先确认已进入稳态。采集依次读取 CPU 首帧、等待 NVML 的 1 秒名义平均周期、查询 GPU 功耗和图形频率及温度、读取 CPU 末帧。最后由负载方确认稳态连续覆盖首帧调用开始到末帧调用结束。

- CPU 平均功耗依旧用两帧的累计能量差和设备时间差计算。组件根据两次调用的起止时间推算最短和最长的本地时差，并检查设备时差与两端的差距都在调用方给出的容差内。短窗口的时钟对照已记录，正式负载下的生产容差待标定。 [Microsoft EMI 文档](https://learn.microsoft.com/en-us/windows-hardware/drivers/powermeter/energy-meter-interface)
- GPU 读数保留约 1 秒平均功耗和调用时间。按本地时间推算的 GPU 名义平均区间需要落在 CPU 两次读取之间。驱动实际采样时刻和缓存延迟仍待校准。 [NVIDIA NVML 接口文档](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceQueries.html#nvmlDeviceGetPowerUsage)
- 打开或读取失败、时差超限、稳态覆盖不完整时拒绝返回完整窗口。取消后释放已打开的采样句柄。同步驱动调用返回后可响应取消。NVML 关闭失败会返回失败原因，包含取消期间发生的关闭失败。

窗口组件返回 CPU 和 GPU 原始读数，供后续接入独立负载。正式测算还需校准功耗对齐、接通计分与持续温控，以及验证调参读回和独立恢复。原设计中的每档预热、重复测量和复测合并规则仍需确定。

新增 11 项离线替身测试，全量 296/296 通过。独立审查发现打开失败时漏报取消和取消时漏报 NVML 关闭错误。两项用例先失败再通过。Tests 和 App Dev 离线构建均为 0 警告、0 错误。 [全量回归](../.tools/build-environment/logs/benchmark-telemetry-all-tests.log) · [Tests 构建](../.tools/build-environment/logs/benchmark-telemetry-tests-build.log) · [App Dev 构建](../.tools/build-environment/logs/benchmark-telemetry-app-dev-build.log)

以下记录对应 2026-11-20 的测算界面阶段。

用户要求暂停核心偏移同步，优先实现原始性能测算。本轮沿用三模式各自扫描、95%甜点、复测与组合验证、恢复及手动应用设计。

## 已实现

- ScanPlan：CPU正有限瓦数、GPU正整数MHz；中英文逗号、空格和小数；拒绝空项、重复和倒序。只校验计划语法，具体硬件范围仍交硬件适配器核实。
- WinUI开始按钮调用真实RunController，启动前检查硬件、可信来源、负载、恢复监护及本轮固定状态。支持注入已验证的运行依赖；默认构造不伪造依赖。
- RunProgress发布阶段、目标、有效完成数与测量点；只在已有证据校验通过后计数。实时图使用这些有效扫描点，不生成模拟曲线。
- 逐档明细包括扫描、候选复测和组合复测。结束显示本轮状态、恢复结果、CPU/GPU推荐及组合得分相对单测的变化。
- 测算期间锁定参数和切档，停止等待恢复；本轮完成不自动启用新推荐，仍需点击应用。
- 偏移编辑暂缓，初始化不再对三档逐个触发Unavailable错误。未改官方偏移写入契约，也不采用旧帧偏移替代当前快照。

## 验证

最终离线264/264（历史248+新增16）通过。真实MainViewModel链接到控制台测试，使用测试专用DispatcherQueue和内存硬件/负载/监护/官方边界；没有初始化WinUI或访问硬件。覆盖完整运行到手动应用、不可用时零写入、停止恢复、草案隔离、偏移变更时拒绝、逐点进度以及计划解析。Tests和App Dev构建均0警告、0错误。独立审查发现3项问题，已完成修订并复审：退出先发取消再等待协调器停止；外部变化清除准备基线并刷新全部相关属性；检查所得只读基线接到界面。退出检查阶段的超时和推荐已失效但界面仍称生效均有先失败再通过的回归。单档测量次数也已修正为6而非6–8。最终证据见同名verification.json，固定日志为.tools/build-environment/logs/main-workflow-*.log。

## 尚未完成

GPU 独立工具已完成短负载和联合窗口试跑。CPU 基准负载与同窗功耗已通过离线验证，独立试跑需先确认温度保护的数据源。正式扫描仍需接通频率采集、负载工作进程、独立恢复监护和可信存储。CPU 的官方 `SetPL1/PL2` 线索还需要验证写入、读回和恢复链，GPU 锁频还需要验证接口与解除条件。

因此当前Dev能展示计划检查结果，但默认真实测算按钮仍不会放开。本轮完成的是主要流程和UI接线，不是整款测算工具或实机验收。

## GPU单次读取结果与剩余缺口

- Intel SDK仅进行了定点PE元数据读取，接口签名和输入哈希见main-measurement-intel-telemetry-2026-11-20.md；未加载目标程序集。指标单位、ID和初始化依赖未知，未据字符串名称假定CPU瓦数。
- 用户回复“允许”后，主线程核对脚本SHA256 342D27778E2174D4C0772D0FDD80B895D1639312DB7B3570253C2BF1EFC6C50C，以及系统NVML DLL固定哈希/版本/大小，确认结果不存在，再执行一次获准读取；退出码0。此前9项纯替身测试及独立静态审查结果保留，本次未重跑。
- 初始化、枚举、句柄、PCI、功耗、频率、温度、Shutdown八项状态均0；唯一GPU的PCI匹配domain=0、bus=1、device=0、deviceId=0x25A210DE、subsystemId=0x11401D05。功耗15831mW（15.831W）、图形频率1740MHz、温度49℃，三项各读一次。
- 原始输出.tools/main-measurement-2026-11-20/nvml-power-result.json，SHA256 6C1DDB453EB360B2B9E251968F3F9E33470F8EBA040D13969C8FA1ED37E05AD1；文件已独占生成，本次授权已消费，不覆盖或重跑。hardware_control_verified仍为false。该GPU功耗是GPU及附属电路约1秒平均值，三项不是同步采样；不代表CPU或整机功耗。
- 单次GPU功耗查询用于确认数据源可用性，不验证完整负载、温控、平均窗口或调参恢复。CPU来源仍需补证，不能把一次读取当整款主要功能已经完成。

## 文件

- src/PerformanceTuner.Core/ScanPlan.cs、RunController.cs、RecommendationEligibility.cs
- src/PerformanceTuner.App/MainViewModel.cs、MainWindow.xaml/.cs、PerformanceChart.xaml.cs
- tests/PerformanceTuner.Core.Tests/ScanPlanTests.cs、RunProgressTests.cs、MainViewModelTests.cs、MainViewModelTestHost.cs、Program.cs、测试项目文件
- docs/superpowers/plans/2026-11-20-main-measurement-workflow.md

构建产物：.build/dev/PerformanceTuner.App/。本次仅新增一次授权GPU只读采集与文档记录，未改产品源码；未运行Start-Dev.ps1、真实GCU/EC、负载或读取进程内存；无提交推送。
