# Blender Open Data CPU 参考基准设计（2026-11-25）

## 目的

用一套公开、固定场景的 CPU 渲染基准，对现有持续负载结果做独立交叉检查。现在的 `cpu-sha256-64k-v1` 是工程自有负载，已经有两份用户指定采用的完整持续采集记录，但缺少与常见开源 CPU 基准的对照。Blender Open Data 的 Cycles CPU 分数可提供这条外部参照。

这份设计只定义后续校准工具的工作方式。当前不下载、不启动 Blender，不运行硬件负载，也不接入产品扫描、推荐、报告或 UI。

## 当前依据

用户指定采用的最新两份完整采集是：

- `cpu-sustained-capture-16f16b740a1f4f3dbce8b698d957b017.json/.log`：13/13 窗完成，最高温度 68°C；三个计分窗吞吐率均值约 `150,860.57` 次摘要/秒，窗间范围约为均值的 2.09%。
- `cpu-sustained-capture-62dcd4261abe4b6f9ca1cb5eab1883fc.json/.log`：13/13 窗完成，最高温度 68°C；三个计分窗吞吐率均值约 `145,384.98` 次摘要/秒，窗间范围约为均值的 3.91%。

第二次运行的平均吞吐率比第一次低约 3.63%。较早约 19% 波动的样本按用户说明属于办公模式，本设计不将它作为有效基线。两份新日志没有记录官方性能档位，因此不能据日志证明档位完全相同；今后的记录要把用户确认的档位写入运行元数据。上述数值只是现有自有负载的描述，不是 Blender 分数，也没有据此宣布阈值校准完成。

## 目标与不做的事

目标是固定 Blender Benchmark、Blender 版本、场景、CPU 设备类型和场景顺序；保存原始 JSON、文本日志和硬件遥测，比较重复运行的每个场景分数，并将结果与公开同版本 CPU 数据作有限参照。

第一版不把 Blender 分数换算成 SHA-256 吞吐率，不把它接入当前 `CpuSustainedMeasurement` 评估器，不改变正式 CPU/GPU 测算流程，不写 MSR、不访问 PL/EC 控制、不切档、不启停官方服务，也不上传结果到 Blender Open Data。DTS 温度读取会通过现有 PawnIO 只读路径读取 MSR `0x1A2`（温度目标）和 `0x1B1`（封装温度状态）；该读取范围必须在每次真实运行前单独向用户说明并取得明确许可，设计/计划批准不包含硬件读取授权。Blender 测试只代表 Cycles 渲染负载，不代表所有 CPU 工作负载。

## 考虑过的方案

| 方案 | 好处 | 代价 | 结论 |
| --- | --- | --- | --- |
| Blender Open Data 官方 CPU 基准 | 使用固定 Cycles 场景；分场景输出；公开数据可按版本和设备类型查对 | 需要下载 CLI、Blender 和场景；渲染偏向 Cycles；每个版本的场景与分数不可混用 | 选用，作为独立外部参照 |
| 7-Zip 内置基准 | Windows 命令行简单，适合重复压缩/解压负载 | 成绩偏向 LZMA 和内存子系统；没有 Blender 那样的场景结果和公开同版本成绩库 | 保留为备用，不在本轮并行加入 |
| 只继续工程自有 SHA-256 负载 | 复用现有温控、功耗和窗口记录，改动最少 | 仍没有独立开源基准作交叉检查 | 继续保留，但不能单独满足本设计目的 |

采用 Blender 是因为用户希望先参考现有开源方案，而且它提供标准渲染场景与公开 CPU 结果。Blender Open Data 的上游源码目前托管在 Blender Projects；GitHub 上的 Microsoft HOBL 有 Windows 调用 `benchmark-launcher-cli.exe` 并保存 JSON 的示例，可供命令行流程参考，但它不是 Blender 官方实现。

## 固定运行约定

1. 使用 Blender Open Data 官方 Windows CLI，不从第三方镜像取基准程序。初始固定 launcher `3.3.0` 和 Blender `5.2.0` LTS。记录官方下载 URL、实际文件路径和 SHA-256；摘要用于识别本地文件，不单独当作发布者签名证明。
2. 场景固定为 `monster`、`junkshop`、`classroom`，设备类型固定为 `CPU`，场景顺序固定。执行前确认官方 launcher 仍提供该 Blender 版本，且 JSON 中的场景、设备和计时字段符合预期；不自动跟随新版本。若官方列表不再提供该组合，先停下并更新设计。
3. 采用四轮完整套件预热，随后三轮完整套件计分。每轮执行同一条 CPU 基准命令，保留三个场景各自的 JSON 结果和官方汇总分。公开的 Blender 5.2.0 CPU 记录显示单场景 `time_limit` 为 30 秒；实际执行时仍以该版本 JSON 字段为准。四轮预热约有 6 分钟目标渲染，三轮计分约有 4.5 分钟目标渲染，另加启动、切换场景与清理时间。
4. Blender 官方总分是各场景估算 samples/min 的总和。计分轮比较同一场景在三轮中的分数；保留三个场景的原始值，并仅按官方算法计算总分。离线报告可列出三轮均值和最大值/最小值范围，但第一版只作描述，不新设通过阈值，也不直接调用现有 5% 暂定规则。
5. 全程收集同一机器的 CPU 封装能耗和 DTS 温度。遥测至少保留每轮套件的开始/结束时间、平均封装功耗、平均/最高温度及初始化/清理状态；温度统计只纳入成功且含温度值的读数，原始读数继续保留。每个场景的官方渲染时间和整轮套件遥测是不同的时间边界；若无法证明边界吻合，就分别保存，不宣称它们严格对应。
6. 只用 CPU 渲染，不同时开 GPU 负载；接交流电，保持同一官方性能档位。起始温度沿用现有不高于 80°C 的准入条件，读数达到 85°C 即停止后续负载并将整次记录标为不完整。停止必须覆盖 launcher 及其 Blender 子进程；不能确认进程树已退出时，不发布成绩摘要。

命令形状（仅说明设计，不代表已运行）：

```text
benchmark-launcher-cli.exe benchmark --blender-version 5.2.0 --device-type CPU --json monster junkshop classroom
```

不添加 `--submit`，不登录账号，不执行结果上传。每一轮单独保存 stdout/JSON、stderr 文本、遥测和运行元数据；保存 CLI 与 Blender 可执行文件路径/摘要、版本、场景摘要、CPU 线程数、系统信息、用户确认的性能档位、交流供电状态、温度准入值、UTC 起止时间及进程退出码。

## 文件位置与运行边界

所有下载缓存、运行配置、临时文件、原始结果和日志目标位置都在：

```text
.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/
```

启动时只为该进程设置 `LOCALAPPDATA`、`APPDATA`、`TEMP` 和 `TMP` 到目录内的 `runtime/` 子目录；结果写入 `results/`。官方 launcher 在 Windows 上使用用户缓存目录存放下载内容，Blender 子进程会继承该进程环境。这个重定向尚未在本机验证，也不能证明 Windows 本身不会在工作区外产生系统级记录。执行前必须先核实 launcher、Blender 和场景的实际路径；若发现必须向工作区外写入的应用数据，就暂停，不擅自继续。

未来实际执行需要网络下载、管理员权限，并通过 PawnIO 只读读取 DTS 所需的 MSR `0x1A2`/`0x1B1` 和 EMI。以上不包含在本次设计批准中。启动前需另行告知用户：UAC 中显示的程序完整路径、实际运行的 CLI/Blender 完整路径、输入文件、所有工程内输出路径、已知的工作区外写入位置，以及上述确切 MSR 只读范围，再取得该次运行许可。禁止自动重跑或上传。

## 验收口径

- 同一版本、同一 CPU 类型、同一场景和顺序的四轮预热与三轮计分都完成，结果 JSON 可独立解析，遥测初始化与清理成功，温度未达到停止线。
- 原始结果和派生摘要都留在工程目录；摘要能追溯每个场景分数与对应套件轮次。
- 任一准入、温度、进程、JSON 或清理错误都会保留已有原始数据并将整次结果标为不完整；不把部分场景当作完整成绩。
- Blender 的分数只作为外部工作负载参照。即使七轮通过采集验收，也不解除 CPU 正式扫描 `Unavailable`，不证明 PL 控制、同窗 APERF/MPERF 或恢复流程就绪。

## 参考资料

- [Blender Open Data Benchmark](https://opendata.blender.org/)：官方 Windows benchmark 与 CLI 下载入口。
- [Blender Open Data Windows CLI 3.3.0](https://download.blender.org/release/BlenderBenchmark2.0/launcher/benchmark-launcher-cli-3.3.0-windows.zip)：设计中固定的官方下载包。
- [Blender Open Data 基准说明](https://opendata.blender.org/about/)：说明 Cycles CPU/GPU 样本率分数、公开结果和 Windows 缓存位置。
- [Blender Open Data 上游源码](https://projects.blender.org/infrastructure/blender-open-data)：launcher、场景协调和 benchmark 脚本所在仓库。
- [Microsoft HOBL 的 Windows Blender Benchmark 示例](https://github.com/microsoft/HOBL/blob/6c88a4eae1078e2b027a087ea16cddf4f1a7f05f/scenarios/windows/blender_benchmark/code_10V9XFL.py)：展示 CLI 下载固定版本/场景、以 CPU 模式运行并输出 JSON 的自动化调用。
- [7-Zip 上游仓库](https://github.com/ip7z/7zip)：本设计保留的备用开源 CPU 基准工具。

**审批状态：**用户已于 2026-11-25 批准本设计。实施计划见 [`2026-11-25-blender-cpu-reference-benchmark.md`](../plans/2026-11-25-blender-cpu-reference-benchmark.md)。设计批准不等于允许下载、启动 Blender 或运行硬件负载；实际运行仍需逐次提前说明 UAC 程序路径、输入文件、写入位置、权限影响和 MSR `0x1A2`/`0x1B1` 只读访问，并取得当次明确许可。
