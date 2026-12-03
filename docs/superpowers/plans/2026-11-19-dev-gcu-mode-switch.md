# Dev GCU 档位按钮实施计划

> 执行方式：subagent-driven-development；各工作集独立，主线程负责集成和验收。

**Goal:** Dev 三档按钮通过本机官方 GCU 发送一次切档请求，并区分请求、服务报告和固件风扇读回。

**Architecture:** 复用已核 MQTT 帧与官方 Action。Dev 入口通过环境变量提供工程内 PowerShell helper；普通启动保持离线。按钮点击才启动 helper，helper先核对本机分支、官方版本与活动身份，再单次发送所选 Action、查询状态并读回EC。源码、证据、构建与运行临时数据只写本工程。

**Tech Stack:** 现有 WinUI3/C#、PowerShell 7、系统 TCP/PE 元数据/已安装 ACPIDriver；不增加包或安装工具。

**Spec:** 用户现有 Dev 切档修复要求及 docs/gcu-live-access-2026-11-19.md 的已验证协议和编号更正。已有明确继续执行指示，不重新讨论已选择的GCU路线。

## 固定边界

- 开发和离线测试获准；本轮不启动Dev、连接GCU、扫描进程内存、调用硬件或执行真实切档。需要用户手动验收。
- 服务编号0=Office、1=Gaming、2=Turbo。EC bit4/bit7为01=Office、00=Gaming、10=Turbo；11未知。
- 仅固定版本RamFan1p5：支持位0x78E bit6=1，项目0x740=16，Registry64 CustomizeTarget=17、AppType=1。
- 身份只从固定哈希官方PE文件内存读取，比较全部现有TCP客户端后选不同的已登记身份；官方主窗口或未知客户端在线则明确拒绝。凭据不保存、不输出、不写日志。
- 只发一次目标切档Action和一次GETSTATUS；不重连、自动重试或失败回滚。服务状态与EC目标一致才返回verified，不声称CPU/GPU逐项验收。
- helper stdout仅一行白名单JSON：schemaVersion=1, code, requestSent, serviceMode, firmwareMode。mode为0/1/2或null，code固定枚举，不输出原始异常。
- C#仅接受上述结果，失败不得保留旧成功。忙时拒绝重复点击，关闭等待有界在途操作结束；不在启动时读取系统或发送请求。
- 现有测算、偏移、存储和Unavailable适配器保持；不解锁测算。只接Dev档位按钮。使用当前指定工作区，不创建工程外工作树，不提交推送。

## 分工与检查

- [x] MQTT：.tools/ui-check/gcu-mode-switch/MqttMode.ps1及MqttMode.Tests.ps1。纯内存测试先失败再通过；身份/协议失败不发切档，QoS2和非retained目标状态判定。
- [x] 本机门禁与EC读回：同目录Invoke-DevGcuMode.ps1、Preflight.ps1、Preflight.Tests.ps1。拒绝未知客户端/错误版本/错误分支；纯数据与fake系统边界测试，不运行真实入口。
- [x] C#过程边界：src/PerformanceTuner.App/DevModeSwitchClient.cs、tests/PerformanceTuner.Core.Tests/DevModeSwitchTests.cs及测试注册。解析结果、三档参数、错误隐去、超时结果未确认的离线测试。
- [x] 主线程：MainViewModel、MainWindow事件/XAML和Start-Dev.ps1接线，状态/日志明确；根README/AGENTS及目录说明同步。
- [x] 主线程：工程内Tests编译+全量离线回归、App Dev编译、PowerShell纯内存用例与语法检查；独立审查后留待用户手动真实切档验收。

## Review Focus

- 同一张已选中卡片仍可发起请求，避免默认办公卡片再次点击被忽略。
- 只有发送成功、服务目标状态及固件目标读回一致才显示已核实。
- 身份未知/官方主窗口在线时不抢占连接，也不发送硬件命令。
- 协议错误/超时后不自动重试，已发送的请求显示结果未确认。
- 关闭时不抛弃在途任务，所有日志只包含白名单状态。
## 执行记录

- 2026-11-19：恢复执行时确认前批子任务不可访问且未留下协议/过程文件；重新分配独占写集。当前 MQTT、Preflight、C# 由三个实现子任务并行推进，主线程负责 UI 集成、构建验收与文档。
- UI 已完成一次独立静态审查，未发现确定阻断；客户端有界超时和双读回条件尚须实现、测试和集成核对。保持本轮不启动 GUI/GCU/硬件的验收边界。

- 主线程接管最终验证：C#248/248、MQTT51/51、本机检查52/52均退出0；App Dev与Tests离线BuildOnly均0警告、0错误；六份PowerShell语法和XAML结构通过。预算恒定25000的错误变体被两项回归拒绝，生产协议文件不变。
- 独立MQTT、本机检查审查完成；C#窄范围最终审查进行中。未运行真实入口、GUI、GCU或硬件。测试运行目录和PowerShell工程内启动缓存保留，不重试被策略拒绝的非必要缓存删除。

- 最终收尾：MQTT、Preflight/入口、C#客户端/Start-Dev的独立只读审查均完成，未发现确定阻断。UI早前独立审查与本轮编译/静态接线核对保留。交付报告与verification JSON已同步，真实切档、GUI和实际超时回收留待手动验收。
