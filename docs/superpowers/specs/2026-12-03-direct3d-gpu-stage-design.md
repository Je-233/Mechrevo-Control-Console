# Direct3D GPU 测量阶段接入设计

日期：2026-12-03。用户已选择沿用 Direct3D，并同意先接通计分、功耗采集、保存和读回。实现复用既有计算负载和保护，不新增硬件控制协议。

## 目标与范围
让既有 GPU 真实采集成为可由后续测算流程调用的一次内部阶段：传入共同运行编号、模式、目标锁频、扫描/复测/组合阶段和测量序号，执行当前联合测量窗口，保存原始结果，再只读导出可读报告。
这是对现有真实生产者的接入；不创建空运行器，不将 CPU/GPU 旧结果拼为新正式报告。

## 方案
沿用现有 Direct3D 固定计算负载，GPU 已完成批数除以实际窗口秒数计分，保留 NVML 和 EMI 原始帧。用户选择了这一方案。Blender GPU 需要另一套渲染接入，本批不采用。
助手的实现选择：每次阶段调用复用现有一个计分窗口；不擅自增加重复轮次、稳态判据或自动重跑。之后的正式多档扫描及重复策略另行衔接。

## 数据与行为
- 保持现有负载前 2 秒观察、4 秒负载预算、前 2 秒负载预热、至少约 1 秒联合计分窗口、停载后 2 秒观察。
- 保留供电检查、驱动降频阈值减 10°C 的既有停止条件、250 ms 采样目标及批次间隔检查。原生调用不是硬实时保证。
- 逻辑 RunId 与每次 CaptureId 分开；模式和目标 MHz 是调用者提供的请求标签，不代表已经切档或写入。
- 新阶段输出使用独立版本化外层记录，嵌入现有 CalibrationTrace，避免改变旧两个采集命令的 JSON 语义。
- 新记录始终 ControlVerified=false、FormalEligible=false、ActualAverageClockMHz=null；报告明确瞬时频率及 GPU 约一秒平均功耗，与 CPU EMI 窗口分开说明。
- 未完成/取消/温停/读取错误/末批校验错误/关闭错误均保留已获样本和身份，不能输出有效完成成绩。
- 保存采用工程内新文件，创建失败时不启动硬件；报告只读落盘文件，不访问设备，也不覆盖原件或既有输出。
- 报告输入边界校验版本、身份、完成状态和数据形状，拒绝把旧标定文件补成阶段记录；保留未知项。
- 不改变正式 RunReport、推荐资格、MainWindow 不可用适配器及 CPU 流程。本批不提供可被误认成正式推荐的 GPU 单独页面。

## 入口
新增 --capture-gpu-stage --run-id <guid> --mode <Office|Gaming|Turbo> --gpu-clock-mhz <positive-int> --stage <scan|candidate-retest|combined-validation> --measurement-index <positive-int>。
新增只读 --read-gpu-stage --result <absolute-json> --output <absolute-markdown>。
保留 --run-calibration、--run-measurement-window。

## 交付与验证
复用生产采集主体，新增阶段记录及读回报告；覆盖参数拒绝、真实采集循环替身贯通、保存读回、取消/失败、旧入口兼容、文件覆盖和路径边界。
只运行已审阅的离线替身用例和 Release 构建；不启动 GUI/UAC/D3D 真实负载，不读写硬件，不联网，不提交推送。
所有写入在已获授权的 D 盘主工程内，构建使用 .build/gm 与 .build/gme；旧产物/验收原件保持。
