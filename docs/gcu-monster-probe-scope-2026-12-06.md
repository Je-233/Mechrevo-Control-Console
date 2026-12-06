# 固定monster短诊断：一次现场范围

2026-12-06。当前状态为**离线包与范围准备，尚未执行或获本次现场许可**。本范围只针对下面的候选包一次运行；旧共同CPU→GPU尝试和旧包许可不复用。实现和离线验证见[实现报告](../.tools/gcu-monster-probe-20261206/result-report.md)，包与准备证据见[本次准备报告](../.tools/gcu-monster-package-20261206/result-report.md)。

## 固定输入与唯一候选

| 用途 | PackageId | 原始package.json SHA-256 |
| --- | --- | --- |
| 只作输入对照的基准，不执行 | `b7ad275a-6825-4dee-bf4d-2393ec1cc02e` | `CE2D4E9AF755342C31F36ADF0B7C8D0EF4C7A3422E31106C74C6B84CF2EEA658` |
| 本范围唯一候选，未来RunId相同 | `a10f12e8-34a9-4fe8-a2c1-1fa2eb066466` | `62601256FBB6BCD6A7B8B51461295F7FA59A0F63E0E5FABA3DF17FFE4AF9602F` |

两份原件分别位于`.tools/gcu-pl1-control/packages/<PackageId:N>/package.json`，各1,361,477字节、schema3、6,526项固定输入；PowerShell7.6.9、.NET10.0.14、X64。完整路径/顺序/摘要、scope和runtime已由既有Verify核对一致。实际部署746文件与上轮gmp构建一致，rr四个固件读取组件摘要保持。只读文件核对不代表当前硬件状态。

新`.tools/gcu-pl1-control/monster-input-baseline.json`只指向上表基准；共同`app-input-baseline.json`没有刷新，不能供本次短诊断或新gmp共同入口冒用。每包Prepare仅一次，两包均无launch、results、共同JSON；本次不再Prepare新编号，不改现有包字节或输入以绕过核验。

## 启动前条件与操作

沿用用户已描述的支架、满风扇设置、交流供电和少量常驻软件。室温未测，实际风扇RPM和软件实时占用未测；这些不是同步传感器证据。用户已说明Codex操作设备动效会使桌面窗口管理器GPU占用升高，不能用操作时GPU快照认定独立背景负载。开跑前保持实际**游戏模式 / Profile-1**、关闭官方窗口并自然空闲降温；若条件已改变，先记录变化，不替用户自动切模式、调风扇或结束软件。程序内的“游戏”查看页不代表硬件模式。

本次使用独立PowerShell包装，**不启动共同测量App、不点击CPU＋GPU按钮**。普通权限启动固定包装一次；包装完整核对独立基准、候选、runtime、scope、当前全部输入及未使用状态，保存verification.json，再检查早期取消。核验通过且未取消才请求唯一一次隐藏管理员进程。管理员入口仍执行本包摘要/完整输入/全部历史检查，独占写launch.once后才进入控制流程。核验不符、UAC拒绝或启动失败则结束并留原件，不重试或换编号补跑。

未来仅在本范围获确认后使用以下命令（本轮没有执行）：

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive `
  -File '.\.tools\gcu-pl1-control\Start-GcuMonsterProbe.ps1' `
  -PackageId 'a10f12e8-34a9-4fe8-a2c1-1fa2eb066466' `
  -ExpectedSha256 '62601256FBB6BCD6A7B8B51461295F7FA59A0F63E0E5FABA3DF17FFE4AF9602F'
```

工作目录固定为本D盘工程。包装须普通权限运行，已提权启动会拒绝。助手若通过启动工具运行后台包装，使用隐藏窗口并保留进程与退出记录。测量期间只观察已有原件/状态，不做Windows截图、输入或GPU占用界面操作，避免引入用户指出的操作动效；这不等于承诺GPU占用为零。

## CPU负载、保护及条件恢复

1. 一次连接及订阅进入既有后台控制链。Baseline要求服务前后、游戏`Mode1_Profile1`整档及固件读回符合80/80/165 W，实际OperatingMode=1、profileIndex=0且身份/控制字段符合既有规则。功率相同不能替代实际模式匹配。冲突、读失败或不符在原边界拒绝。
2. 最多一次75 W请求，PL2/PL4保持80/165 W。Applied服务前后/整档/固件一致后才启动CPU worker。初温>80°C拒绝发生在75 W应用之后，随后仍须清理和条件恢复，不能承诺初温拒绝前零写功耗。
3. 只一个monster外层`diagnostic/1`，保留一次内部单样本预热及一次30秒配置的full尝试；不跑junkshop/classroom、额外套或重复monster。CPU进程在负载session启动前设置20秒总预算，首个通过Job/PID/身份/场景核验的full BEGIN接收后将截止点缩到5秒，两者取先到。BEGIN通知在起始遥测和ACK前，不能把5秒称为5秒实际计分。
4. 原温控不变：≥95°C瞬停，单套≥90°C持续10秒停，交流供电及读取失败检查保持；目标50ms、样本年龄/检查间隔100ms上限均为软件检查，非硬实时。预算、温停、取消、父退出或异常可提前结束，保留首原因与真实QPC。
5. 周期EMI目标250ms记录累计能量、设备时间和主机读取边界，同实例读取串行；DTS判断和Job停止不等待EMI锁。先请求并确认负载结束，再等待在途EMI读取及采样线程加入，完成既有管道、计数器、EMI/DTS与进程清理。
6. 只有清理确认且BeforeRestore服务前后/整档/固件等条件满足时，最多一次请求原80 W，并执行既有固定读回。服务冲突、断连、清理未知或条件不符可能不恢复；不绕过规则、不重连重试、不追加独立80 W或额外设备读回。

**5/20秒是请求停止预算，不是负载物理退出、设备调用或全流程恢复的硬时限。** 已经进入的同步EMI DeviceIoControl不可被CancellationToken强行打断，迟返会延迟收尾；PS心跳发送/响应各25秒，父端停止请求也可能等待调用让出。不会以强杀补造清理或恢复成功。

## 正常取消与等待

普通包装取消文件为`.tools/gcu-pl1-control/evidence/monster-launch/a10f12e834a94fe8a2c11fa2eb066466/cancel.request`。若用户要求停止，只在此包装目录写请求；在完整Verify结束后、提权前检查时可停止启动。管理员进程已发起后，包装等待对应`results/<RunId:N>/started.once`存在，再转交该run的cancel.request，由既有PS/命名事件通知CPU。

不能预建results目录或在它尚不存在时写停止文件，否则会触发孤立历史；不能用Ctrl+C、Kill或关闭宿主代替正常取消。保持包装运行直到整个管理员PS终态退出，再按原件核对清理和恢复。包装/worker强杀或掉电的恢复保证不在本次验证范围内。本次是一次正常短诊断，不附加主动取消、拒绝UAC、断服务等故障试验。

若本轮恢复未知，原失败和历史门控保留。旧独立恢复工具只支持其原来明确的SourceRunId，不能直接套用于本候选；须先基于该次原件另行准备具体恢复范围。预算停止、热停或失败均不自动补跑。

## 数据、输出与写入范围

负载身份固定`cpu_gaming75_monster_probe_v1`、WorkloadId=`blender-cpu-5.2.0-monster-probe-5s-v1`。CPU另生成新的CaptureId，与本RunId绑定。新请求/worker/总结schema2；measurementCompleted始终false、Summary为空、formalEligible/controlVerified保持false、实际平均频率为空。**不运行GPU、不输出七套CPU分数、不开放正式推荐。**

只文件分析从相邻有效EMI累计读数计算区间平均W，保留实际设备跨度、主机读取包含边界及对应DTS温度最小/最大。失败间隙、能量不增或设备时间不增不给正常功率；无END不补端点，不插值成瞬时最大功率。没有合法BEGIN及相应温度/功耗区间则diagnosticUsable=false。预期限时停止可能保留failed/cancelled或capture_incomplete，这可与有用诊断、清理确认、恢复确认并存，不能为美化状态改写完整测量成功。

助手自己的文件仅写本工程：

- 包原件：`.tools/gcu-pl1-control/packages/<RunId:N>/`，仅运行时新增launch及launch-completion，不改package.json。
- 包装意图/核验/取消/退出及入口stdout/stderr：`.tools/gcu-pl1-control/evidence/monster-launch/<RunId:N>/`。
- 入口进程环境：`.tools/gcu-pl1-control/evidence/monster-entry-<Guid:N>/`；包装环境在其monster-launch目录，历史纯文件检查另有`evidence/history-<Guid:N>/`。
- CPU控制原件：`.tools/gcu-pl1-control/results/<RunId:N>/`；CPU采集原件：`.tools/blender/results/blender-cpu-stage-<CaptureId:N>/`。
- 既有负载缓存：`.tools/blender/r/`、`.tools/q/`；不迁移、删除或更换资产。
- 本次未来许可、进程记录、派生报告/CSV/图和收尾核对：`.tools/gcu-monster-package-20261206/acceptance/`。该路径本轮尚未用于启动或验收。

现场许可需包括官方服务在其C盘官方位置自行保存整档与日志的既有副作用；本轮离线准备没有访问当前官方档案或凭据。未来按固定边界读取当前档案、官方服务身份/凭据及固件属于这一控制链，助手不另复制或展示凭据，不改服务实现或系统设置。

## 单次验收判据和收尾

范围目标是得到monster早期升温与短区间CPU封装平均功耗的对应资料，并核实停止、清理和本轮条件恢复。可用诊断需全部原件身份/摘要匹配、已验证BEGIN、有对应DTS/EMI区间、明确停止原因；安全收尾还须负载退出/清理/本轮原恢复有据，完整PS退出后纯文件历史结论明确。基准的prepared字段不证明候选未执行，实际launch.once一旦创建即不可复跑。

主代理持续跟进这一次运行至收尾，读取流程已有的恢复证据，不追加固件读取。核对真实RunId/CaptureId、Applied来源、worker和manifest摘要、完整原件清单，随后运行只文件manifest与历史入口；原件只读，派生分析另存。分别报告诊断是否可用、清理是否确认、功耗是否恢复和历史是否阻止，不把exit code或diagnostic_completed单独当作全目标成功。

没有BEGIN、能量不可用、温停先到或恢复未知均如实结束，不补跑；实际风扇RPM和室温仍未知时不据此诊断风扇/散热器故障。本次也不证明完整CPU→GPU链路成功。只有新的证据明确指向软件问题时再决定修复；其余结论以这一次结果为限。

下一步：审阅并确认上述候选包的一次范围后，再进行真实短诊断；当前只完成离线准备。


