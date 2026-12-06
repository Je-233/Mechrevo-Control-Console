## 本包已单次执行并通过，许可已消费（2026-12-05）

用户按下方具体范围批准后，11c2870c-9725-4ebf-800d-a05661f8062a已于北京时间03:12:28–03:31:12执行一次。4预热+3计分/21场景完整；清理、退出与80/80/165 W固定恢复读回均确认；diagnostic_completed/observed_original、errors为空且sessionError=null。当前纯文件历史allowed=true。本包launch.once已经存在，package.json的prepared/executed=false保留原准备字节，不代表可再运行。

**下方命令、未来范围及“未获许可/未执行”均为准备时的原始存档，禁止再次执行该包。** 最终事实和边界见[单次执行报告](../.tools/gcu-pl1-control/acceptance-11c2870c97254ebf800da05661f8062a/result-report.md)。本轮未追加硬件读取或重跑，正式能力保持不升级。以下逐字节保留原范围正文，原始摘要及备份在验收目录。
# 心跳修正后CPU固定包的单次候选范围

2026-12-05。本包仅离线Prepare，未获得新实机许可，未执行下方命令。134项定向离线回归通过；当前只文件检查allowed=true，不能据此认定077现场唯一根因已解决。

## 固定包

| 项目 | 本次值 |
| --- | --- |
| PackageId / 未来RunId | `11c2870c-9725-4ebf-800d-a05661f8062a` |
| 包原件 | [package.json](../.tools/gcu-pl1-control/packages/11c2870c97254ebf800da05661f8062a/package.json) |
| SHA-256 | `3696B5C13F262488300BA6C48B930A8DE90E74C0F8FD3AE458C687EEF04FB431` |
| 原始字节 / 输入 | 1,182,752字节 / 5,778项，路径、顺序、SHA均匹配 |
| 状态 | prepared、executed=false，无launch.once、launch-completion或本包results |
| 固定宿主 | PowerShell 7.6.9 / .NET 10.0.14 / X64 |
| CPU与历史 / 固件组件 | 既有.build/grh / 既有.build/rr；没有C#重建 |

相比已消费077包，输入集合未增删，仅PersistentMqtt、SessionRunner、RunEvidence三脚本摘要变化。PINGREQ发送使用独立25秒严格预算，成功后响应仍限25秒；普通收取轮询100毫秒到期只让出控制。新sessionError只存首错的阶段、类别、异常类型、脚本文件名和行号，同时出现在Finished和completion；正常为null。

发送阻塞时父端单次调用可能达到25秒协议预算，期间父端取消/状态检查会延后；独立CPU工作进程原温控持续运行。真实断连、超时、响应异常仍使会话失效，仍无重连、重发或自动重跑。

[包核验](../.tools/gcu-heartbeat-fix-20261205/package-verification.json)与[历史检查](../.tools/gcu-heartbeat-fix-20261205/history.json)保存实际结果。737独立恢复按077原RunId被现有历史规则采纳，旧077 failed/unconfirmed原件保持；历史允许不是新现场许可或当前硬件读回。

## 未来一次流程与停止

1. 固定入口重新核对包、全部输入、宿主和历史，独占消耗一次launch.once；预检失败保留原因，不改环境追求成功。
2. 官方窗口关闭，核对来源、服务及连接身份；游戏OperatingMode=1、索引0、Name=Mode1_Profile1，服务前后、整档和固件均确认80/80/165 W。
3. 最多请求一次PL1=75 W，保持PL2/PL4=80/165 W，Applied三路一致后启动CPU。
4. Gaming75固定4套预热+3套计分，每套monster、junkshop、classroom，共21场景。首套负载前初温>80°C拒绝；采样>=95°C停止，或>=90°C连续10秒停止。高温计时每套重置，低于90°C清零，套间无样本不累计；不修改门槛。
5. 目标温控检查周期50毫秒，间隔/样本年龄上限100毫秒，交流断开、读取失败、参考温度非100°C、时间异常或超限均停测；采样与系统调度不保证硬实时。初温检查在75 W应用之后，拒绝负载仍可能需要条件恢复。
6. 父端观察仅serviceOnly，不代表持续固件或整档读取；观察失败、取消或冲突请求CPU正常停止，等待退出与清理。清理未知时不尝试恢复；确认清理后重新核对BeforeRestore，身份、模式、索引、非PL1字段、MainOption及完整档案符合原Applied且无锁存冲突，才最多请求一次80 W和固定读回。

正常取消仅在运行目录已创建后，新建普通空文件：

```text
.tools/gcu-pl1-control/results/11c2870c97254ebf800da05661f8062a/cancel.request
```

取消锁存后继续等待父/子进程收尾；Ctrl+C、关窗口、强杀不属于正常取消，不承诺恢复。工作期间单独PL1漂移会停止测量，清理后如重新符合完整条件仍可能恢复；已观察身份/非PL1或发送前积压帧冲突保持锁存。若BeforeRestore已经为原80 W，则零写、保留本轮失败。断连、冲突或清理不明可能使恢复不执行。

## 需要另行明确的现场许可

- 一次管理员/UAC，读取官方来源、当前服务/连接、注册表身份和必要内存凭据，沿用固定驱动检查和只读固件调用。
- 读取固定官方`C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\Mode1_Profile1.json`及同目录MainOption.json。
- 上述一次75 W、真实CPU 4+3负载、条件满足时一次80 W及读回；不自动接GPU或主动注入故障。
- 官方服务自身可能保存C盘完整档案和日志的本次例外；助手缓存、包装、stdout/stderr及证据只写当前D盘工程。

保持交流供电，不并行手动改模式、档位或功耗。启动包装将环境/缓存全部置本工程并隐藏运行，不自动重启服务。下方命令仅在本具体范围另获许可后使用一次，本轮未执行：

```powershell
& .\.tools\gcu-pl1-control\Invoke-GcuCpuDiagnostic.ps1 `
  -RunPrepared '11c2870c-9725-4ebf-800d-a05661f8062a' `
  -ExpectedSha256 '3696B5C13F262488300BA6C48B930A8DE90E74C0F8FD3AE458C687EEF04FB431'
```

## 成功判据及证据

必须由本包RunId和新CaptureId关联完整7套/21场景、measurementCompleted=true、settled/cleanupConfirmed=true、恢复三路80/80/165 W且recovery=observed_original、status=diagnostic_completed、closed/evidenceComplete=true、errors为空及sessionError=null。分别确认测量、资源清理和恢复，不用旧成绩补齐。

控制原件保存results/本RunId无横线目录，采集原件保存.tools/blender/results/blender-cpu-stage-本CaptureId无横线目录；正常退出后核对原件摘要、进程与纯文件历史。FormalEligible/ControlVerified等正式能力标志不升级，不保证原子控制权、缓存新鲜性、完整服务内存恢复或全部故障路径已验收。

下一步建议：审阅本固定包和上述范围后，再决定一次正常完整CPU现场验证；旧077、737及更早包和许可均不复用。
