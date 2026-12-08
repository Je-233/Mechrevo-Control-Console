## 当前状态：S1 实测平均频率已接通纯离线读取（2026-12-08）

GPU 新增时间加权纯计算器；CPU/GPU 阶段读取与报告只在具备本轮身份、完整计分同窗和已验证区间语义证据时产出实测平均频率。CPU 按场景使用原 APERF/MPERF 计算器，GPU 按左端值代表区间并限制采样缺口；旧 V1/V2、当前瞬时 NVML、证据不足和不完整阶段仍为 null。FormalEligible=false，ControlVerified 原语义保持，未接新硬件采集或正式推荐。

131 个精确离线用例通过，补充修正后的受影响回归 98/98、真实 V1/V2 文件历史读回 2/2 通过；Tests/GPU/CPU Host/App 独立 Release 均零警告零错误。工程为 WinUI3/C# 性能测算模块：src/产品与证据计算、tests/回归、docs/契约、outputs/历史、.tools/既有采集。S1 构建与验证在 .build/s1-build/，全部指定进程环境与独立包缓存在 .build/s1-env/。未启动 App/GUI/UAC/服务/硬件负载、Prepare，未 commit/push。下文是历史阶段记录，完整原字节保留。

# Direct3D GPU 测量工具

复用 Direct3D 11 固定计算负载、NVML GPU 遥测和 EMI CPU 封装能量读取。新增内部阶段入口，将共同运行编号、请求模式/频率、计分、功耗、原始采样及失败原因保存为独立 JSON，再从文件导出 Markdown。

## 当前状态

2026-12-03 共同测量入口已新增 `GpuAppStage` 窄包装：CPU 完整测量并恢复后，GPU 使用当前设置，阶段标记为 `paired-measurement`；它表示顺序测量，不是候选组合验证。RunId 由主入口传入，CaptureId 独立生成。包装调用原采集与清理流程，读取落盘原件并复用报告验证，再返回主界面所需的摘要。失败或取消保留原始采样及未确认窗口，有效成绩为空。

新记录格式为版本 2，`requested_clock_m_hz` 允许为空，代表没有请求目标频率；报告仍接受版本 1，但版本 1 必须包含正目标频率。原命令行的 `--gpu-clock-mhz` 仍要求正整数。共同入口与新旧记录兼容验证见 [共同测量数据通道记录](../../cpu-gpu-measurement-20261203/task-1.md)，本轮仅离线验证，未运行真实设备或负载。

此前内部阶段状态：

2026-12-03 完成内部阶段实现，11 项新增用例与 50 项相关离线回归通过。GPU 工具、Tests 和 App Release 构建均 0 警告、0 错误，6 项真实命令行的合成数据导出/拒绝检查通过。本轮没有启动真实负载或访问设备，完整产品的 CPU/GPU 自动扫描和推荐尚未接入。完整证据在 [本轮记录](../../gpu-measurement-20261203/README.md)。

## 文件

- Program.cs：平台选择、取消信号和入口。
- GpuCalibrationEntry.cs：共用采集、资源清理和结果保存。
- GpuCalibrationCapture.cs：原有预热、计分窗口和保护。
- Direct3DCalibrationLoad.cs：原有固定计算及末批校验。
- GpuStage.cs：参数、阶段记录、路径边界。
- GpuStageReport.cs：落盘数据校验和只读报告。
- GpuAppStage.cs：共同测量入口的当前设置包装，只向主程序公开 Core 摘要类型。
- results/：新阶段真实运行时创建；先写 .pending，刷新并关闭成功后发布为 JSON，失败时保留 .pending 供排查。旧两个命令继续保存原格式。

## 命令

工程根中的 SDK 为 `.tools/dotnet/dotnet.exe`，本轮工具为 `.build/gm/bin/GpuCalibration/Release/net10.0/GpuCalibration.dll`。下列采集命令会运行真实负载，须在单独获准的实机验收中使用；本轮仅用替身数据验证。

```text
--capture-gpu-stage --run-id <D格式GUID> --mode <Office|Gaming|Turbo> --gpu-clock-mhz <正整数> --stage <scan|candidate-retest|combined-validation|paired-measurement> --measurement-index <正整数>
--read-gpu-stage --result <工程内JSON绝对路径> --output <工程内新Markdown绝对路径>
--run-calibration
--run-measurement-window
```

参数顺序固定；退出码 0 表示成功，1 表示采集/文件/数据失败，2 表示参数或平台不支持。报告已存在则拒绝覆盖。保存文件创建失败时不会开始采集。新阶段每次用独立 CaptureId，RunId 可供未来 CPU/GPU 同轮关联，不能据此将旧文件当作新测算。

## 数据含义

每次调用复用一个窗口：负载前观察 2 秒、4 秒负载预算内先预热 2 秒、再取得至少约 1 秒的联合窗口、停载后观察 2 秒。得分为窗口已完成批次除以 CPU EMI 两端内侧实际秒数。保留供电检查、250 ms 采样目标和驱动降频阈值减 10°C 的停止条件；原生调用不是硬实时保证。

GPU 功耗是所选 NVML 帧约一秒平均值，图形频率是瞬时读数；CPU 功耗按 EMI 能量差和设备时间差计算。报告分别标注，包含最高已采温度。请求频率仅是标签，没有执行锁频或切档；ControlVerified=false、FormalEligible=false、ActualAverageClockMHz=null。

取消或失败保留已取得的采样及身份；若完整窗口已经采齐而末批校验或收尾失败，将窗口放入 unverified_window，不保存有效得分。成功记录不得同时含未确认窗口。报告拒绝旧裸 trace、缺字段、未知版本、矛盾状态及与原始端点不符的用时/功耗/得分，并检查计分上限不包含起点之前已采到的批数、NVML 一秒名义平均时长和 EMI 时间对齐。保存失败也会输出已记录的采集/清理错误。

已知低影响项：真实 Ctrl+C 可能输出两条相同停止提示，不影响取消、清理和成绩；本批暂缓。

## 验证边界

测试用假时钟、假 EMI/NVML 调用现有采集循环；未打开 Direct3D/NVML/EMI 真实设备。当前 EMI/NVML 适配范围沿用既有组件，不能据离线通过宣称支持任意机型。历史两个采集入口保持原 JSON 外层结构。

