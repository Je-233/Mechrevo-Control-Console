# 固定60 W monster短诊断：模式对照后的新一次现场范围

2026-12-07。当前只完成用户已授权的离线准备，**本候选尚未获现场许可，也未执行**。本文件绑定一个新编号，替代已消费的旧候选用于未来的一次独立短诊断；旧包、旧范围和旧现场原件保持。先前模式页A/UI/B、75 W及共同CPU→GPU许可均不复用。

刚结束的[模式页A/UI/B对照](../.tools/gcu-performance-page-20261207/acceptance/result-report.md)中，服务A/B的18字段一致，均报告游戏Profile-1；页面游戏行勾选、Profile-1活跃；A/B相隔约10分56秒。它是当时的页面显示与缓存对照，不是本候选基线，不证明硬件新鲜模式、期间持续不变或早先办公报告根因。本次未来运行仍由原基线检查决定是否可进入60 W，不因这次相符放宽任何字段或恢复门槛。

沿用[既有60 W方案](superpowers/specs/2026-12-06-monster-60w-comparison-design.md)与[已实现流程](../.tools/gcu-monster-60w-implementation-20261206/result-report.md)。本轮[准备报告](../.tools/gcu-monster-60w-renewal-20261207/result-report.md)、[包核验](../.tools/gcu-monster-60w-renewal-20261207/package-verification.json)记录当前证据；没有新产品或构建修改。

## 固定输入与唯一新候选

| 用途 | PackageId | 原始package.json SHA-256 |
| --- | --- | --- |
| 复用原60 W输入基准，仅对照、不执行 | `cc2f1a88-fe15-49cf-917f-1961af89a338` | `9649C4F949A948A629170A06E2F67D90D1ED5A95080492E1BA5150F3501BA5C8` |
| 本范围唯一新候选，未来RunId相同 | `b996871b-cfdd-437b-8b4b-774079be2e15` | `7C9986BFA29A990CBD9CA8D4F44E28940F644CE494306460289BBBD940741B97` |

新候选1361477字节、schema3、6,526项输入；固定PowerShell 7.6.9 / .NET 10.0.14 / X64。一次Prepare仅生成新候选，未再Prepare基准。正式Gaming60 Verify已核对基准/候选全部输入路径、顺序、SHA、scope/runtime及当前文件一致。746项g60 App部署文件与原交付逐项相同，并均绑定在候选中；本范围仍不打开App。rr四个可信组件仅文件摘要匹配，没有读取固件。

三个基准指针保持原字节，60 W继续使用monster60-input-baseline.json指向cc2f基准。基准和新候选均无launch、results、包装运行目录或共同JSON；旧bdeca850-f050-4826-a7da-3eb9c3888d8e已消费并保留。不得执行基准、复跑旧候选、刷新输入、改包或换编号自动补跑。本轮纯文件历史allowed=true/reasons=[]，仅表示已保存历史门禁允许，不代表当前硬件条件。

## 现场前确认和唯一启动

用户此前描述为支架放置、风扇手动拉满、交流供电、少量常驻软件，室温和实际RPM未测。这些是历史自述，**不是当前状态确认**。只有获准本范围后，开跑前再确认条件是否保持并记录变化；确认官方实际为游戏模式 / Profile-1，关闭官方窗口，自然空闲降温。不自动切模式、改风扇或结束其他软件。程序里的“游戏”查看页不能替代硬件模式确认。

本次使用普通权限的独立PowerShell包装，不启动共同测量App。包装先自动Verify独立60 W基准、候选、runtime、scope、全部当前输入与未使用状态，保存verification.json并检查取消；通过后才请求唯一一次隐藏管理员进程。管理员入口继续核验本包及输入、全部恢复历史，独占写launch.once后进入控制链。核验不符、UAC拒绝或启动失败就结束并保留记录，不重试。

**以下命令仅在本范围获确认后执行，本轮没有运行：**

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive `
  -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' `
  -PackageId 'b996871b-cfdd-437b-8b4b-774079be2e15' `
  -ExpectedSha256 '7C9986BFA29A990CBD9CA8D4F44E28940F644CE494306460289BBBD940741B97' `
  -Gaming60
```

工作目录固定为本D盘工程，包装本身必须普通权限运行。`-Gaming60`贯穿准备、核验、包装和管理员运行，省略会选择旧75 W类型而被本包身份核验拒绝。助手若用进程工具启动后台包装，使用隐藏窗口，记录进程和退出状态；不直接调用RunPrepared绕过普通权限Verify。

用户已说明Codex操作设备的动效会导致桌面窗口管理器GPU占用升高。负载期间只读已保存的状态与原件，不截图、不做Windows输入、不操作任务管理器；不将操作时GPU快照当静止桌面基线，也不承诺GPU占用为零。

## CPU、温控、停止预算和条件恢复

1. 一次连接/订阅使用现有控制链。基线必须是游戏`Mode1_Profile1`、OperatingMode=1、profileIndex=0，服务前后、整档与固件为80/80/165 W，身份和全部既有控制字段符合要求。相同功率不能替代模式匹配；冲突或读取失败按原规则拒绝。
2. 最多一次PL1=60 W请求，PL2/PL4保持80/165 W，非PL1字段保持。Applied的服务前后、整档与固件一致后才允许CPU worker。首套前>80°C拒绝发生在应用60 W之后，仍需清理与条件恢复，不能称为写功耗前的温度门槛。
3. 一次外层`diagnostic/1`，一次内部单样本预热、一次monster full尝试；full原30秒配置保持。CPU在负载session启动前建立20秒总预算，首个经Job/PID/身份/场景核验的full BEGIN收到后缩至5秒，两者取先到。BEGIN通知在起始遥测和ACK前，5秒不能称为5秒完整计分。没有junkshop/classroom、七套流程或第二次full。
4. 原保护保持：≥95°C瞬停，单套≥90°C持续10秒停；交流供电与读取失败检查保持。DTS目标50ms、样本年龄/检查间隔上限100ms，均为软件检查，非硬实时。预算、温停、取消、父退出或异常可先结束，记录真实首原因和QPC。
5. EMI以250ms目标记录累计能量、设备时间及主机读取边界，同实例调用串行；DTS判定与Job停止不等待EMI锁。请求并确认负载退出后，再等待在途EMI和采样线程结束，完成管道、计数器、EMI/DTS和进程清理。
6. 清理确认且BeforeRestore服务前后、整档、固件等完整条件满足时，最多一次请求恢复原80 W，再作既有固定读回。若BeforeRestore已完整等于原80 W状态，则零次恢复写入并记录observed_original_without_restore。冲突、断连、清理未知或条件不符可能不恢复；不重连重试、不追加独立80 W、不另加设备读回。

**60 W是对照设置，不是已证安全值，也不是瞬时功率上限。** PL2/PL4没有降低，短时温度或功耗可能没有明显下降，不预设结论。

**5秒/20秒只限定请求停止的预算，不保证物理退出、同步设备调用或整段恢复的硬时限。** 已进入的同步EMI调用不能由取消令牌强行中断，迟返可能延后收尾；PS心跳发送/响应各25秒，父端取消也可能等待调用让出。不能用强杀补造清理和恢复成功。

## 正常取消和完整等待

包装取消标记为`.tools/gcu-pl1-control/evidence/monster-launch/b996871bcfdd437b8b4b774079be2e15/cancel.request`。用户要求停止时只在此目录创建请求：完整Verify结束后、提权前检查可阻止启动；管理员进程已发起时，包装等该run的`results/<RunId:N>/started.once`存在后才转交cancel.request，由既有PS与命名事件通知CPU。

不预建results，不用Ctrl+C、Kill或关闭宿主代替正常取消。保持包装运行到整个管理员PS终态退出，再核对清理和恢复。本范围不附加主动取消、拒绝UAC、断服务、强杀或掉电试验，不自动补跑。60 W恢复未知时继续保留失败和历史阻止；当前独立恢复工具不接受60 W来源，不能借旧75 W回执解除，须另基于本次原件设计处理范围。

## 数据、输出与许可边界

kind为`cpu_gaming60_monster_probe_v1`，WorkloadId为`blender-cpu-5.2.0-monster-probe-60w-5s-v1`；CPU新建CaptureId并绑定本RunId。package schema3、request/worker/summary schema2、manifest schema1。measurementCompleted恒false，完整测量Summary为空，formalEligible/controlVerified不升级、实际平均频率为空；不输出七套CPU成绩、不运行GPU、不开放正式推荐。

相邻有效EMI读数产生区间平均W，保留设备跨度、主机读取边界和对应DTS温度范围；不是瞬时峰值。失败间隙、能量不增或设备时间不增不记正常功率；没有END不补端点，不补0 W、不插值。无合法BEGIN或匹配温度/能量区间则diagnosticUsable=false。预算停止可能保留exit1、failed/cancelled或capture_incomplete，应分别判断诊断可用性、清理和恢复，不能为状态好看改写原件。

助手自写仅限本D盘工程，具体路径为：

- 包：`.tools/gcu-pl1-control/packages/<RunId:N>/`，运行仅新增launch及launch-completion，package.json保持。
- 包装意图、Verify、取消、退出和入口日志：`.tools/gcu-pl1-control/evidence/monster-launch/<RunId:N>/`。
- 入口环境：`.tools/gcu-pl1-control/evidence/monster-entry-<Guid:N>/`；包装环境在monster-launch目录，纯文件历史另有`evidence/history-<Guid:N>/`。
- 控制原件：`.tools/gcu-pl1-control/results/<RunId:N>/`；CPU采集：`.tools/blender/results/blender-cpu-stage-<CaptureId:N>/`。
- 既有缓存：`.tools/blender/r/`和`.tools/q/`，不迁移、删除或替换资产。
- 未来授权、进程、观察、派生分析和收尾报告：`.tools/gcu-monster-60w-renewal-20261207/acceptance/`，本轮未创建或使用该目录。

未来现场范围包括固定控制链读取官方服务身份/凭据、当前档案与固件，以及官方服务自身在C盘官方位置保存整档和日志的既有副作用。助手不另复制或展示凭据，不改服务或系统设置；自己的环境、缓存、日志和报告只在工程内。本轮离线准备没有访问当前官方档案、凭据、服务或硬件。

## 本次目标与收尾

目标是收集60 W设置下monster早期温度与区间平均功耗资料，并核实停止、清理、本轮条件恢复。可用诊断要求原件身份/摘要闭合、合法BEGIN、对应DTS/EMI区间和明确停止原因；安全收尾要求退出、清理、原恢复都有证据。完整PS退出后仅运行正式的只文件清单核验和历史入口，读取本流程已经生成的恢复证据，不追加设备读取。

60 W清单核验使用原有`--validate-gcu-monster-probe-manifest`并明确带`--diagnostic-kind cpu_gaming60_monster_probe_v1`，绑定本次RunId/CaptureId、manifest原始SHA与Applied路径/SHA。派生分析另存，原件只读。分别报告diagnosticUsable、cleanupConfirmed、本轮恢复和history.allowed，不能仅凭exit code或diagnostic_completed判断全部成功。

可在收尾后与旧75 W短诊断作有条件比较，但单次运行、不同时间和未测室温/RPM不足以证明因果；不据此判断散热器/风扇故障或宣称完整CPU→GPU成功。没有BEGIN、区间不足、温停先到或恢复未知都如实停止，不补跑。主代理持续跟进唯一运行至收尾。

下一步：确认本文件所列候选的一次范围后，再核对当前现场条件并执行。当前只有离线准备授权。
