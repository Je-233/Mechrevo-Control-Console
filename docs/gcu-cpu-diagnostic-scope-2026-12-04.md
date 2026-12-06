# 后台 CPU 诊断的下一次现场候选范围

执行终态：用户明确“同意”后的单次6eba尝试已于北京时间18:57结束。75 W得到服务/档案/固件确认，但工作观察失败，首套渲染未开始；资源清理确认，恢复前查询失败、未请求80 W，recovery=unconfirmed。最后成功观察75/80/165 W，现有历史检查阻止新写入。许可与launch已消费，不执行下文固定命令第二次；[验收记录](../.tools/gcu-pl1-control/acceptance-6eba6d1270374f37b13164d72b4d8ccc/README.md)为终态。以下仅保留原审阅与授权范围。

日期：2026-12-04。固定包及本次范围的离线审阅已完成，尚无新的现场许可。本轮仅核对文件、源码和执行边界，没有运行服务、硬件、GUI/UAC或负载；此前无负载包已消费，不能用于本次负载。

## 当前前置状态

此前07a35393孤立field记录已由[离线调查](../.tools/gcu-orphan-history-20261204/result-report.md)证实为SessionRunner标签模拟残留。用户批准后，18原件已完整迁入测试证据目录，字节/编号/标签保持。迁档后的现有纯文件历史CLI实际返回exit0、allowed=true、reasons=[]，详见[执行记录](../.tools/gcu-orphan-history-20261204/archive-execution/README.md)。这只证明当前本地历史检查通过，未运行新的服务或硬件，实际启动前仍按现有规则重新检查。

离线实现及R1—R4限定复审已完成。当前[准备包](../.tools/gcu-pl1-control/packages/6eba6d1270374f37b13164d72b4d8ccc/package.json)编号6eba6d12-7037-4f37-b131-64d72b4d8ccc，SHA-256为`AF0848FFD51CD3C6FB4E5507D74D5C1F7F32FFE5A0BD8D6070261BAFBBE1389B`；5,587项输入匹配，executed=false且无launch.once。本文仍不是运行许可，旧单次无负载许可不适用于该负载包。[包核验](../.tools/gcu-cpu-integration-20261204/prepared-package-verification.json)与[原离线验证](../.tools/gcu-cpu-integration-20261204/verification-final.json)留在工程内，当前迁档与历史状态以本节为准。

## 固定流程

1. 复用已固定的6eba包，不重复Prepare。运行入口重新核对包摘要、PowerShell/.NET版本和全部5,587项输入，先检查旧共同记录、正式恢复记录和后台诊断历史，再独占消耗launch.once；启动后不重试。
2. 不打开官方控制台。沿用一次连接和身份检查，在游戏模式、Profile 索引0，取得服务缓存、固定档案和固件的80/80/165 W基线。
3. 只发一次75 W请求。双侧状态、固件和完整档案比较通过后，启动独立 CPU 工作进程。
4. 沿用Gaming75的4轮预热、3轮计分，每轮monster/junkshop/classroom，共21个场景。首套负载前起温大于80°C拒绝；采样发现温度达到95°C停止，达到90°C持续10秒停止。持续时间按每套负载重新计时，不跨七套累计。交流供电失效、温度读取失败、样本过期或检查间隔超限均停测；同步调用不承诺硬实时。
5. 父进程持续收取后台状态并保活。取消、状态冲突、PL1偏离75或记录/连接失败时请求工作进程停止，等待负载退出与读取器清理。
6. 仅在工作进程退出且清理有据，或明确未启动时，才再次核对恢复条件；满足原条件最多发一次80 W。已观察到模式、索引、其他字段、整档或MainOption冲突时不自动回写。

## 正常取消和证据

本包正常取消的唯一文件为 `.tools/gcu-pl1-control/results/6eba6d1270374f37b13164d72b4d8ccc/cancel.request`，在本轮运行目录已建立后创建普通空文件，并保持父进程运行、等待收尾。不能把Ctrl+C、关闭窗口或强杀当作正常取消。清理没有超时强杀兜底；同步读取不能保证硬实时。本次拟验正常完整负载及结束后的条件恢复，不主动注入取消或父进程退出故障。

控制原件、请求、工作结果和最终关联清单在上述运行目录；采集清单在 `.tools/blender/results/blender-cpu-stage-<CaptureId无横线>/`。两者用不同编号和SHA-256关联。测量是否完整、资源是否清理和功耗是否恢复分别记录。未知/缺失历史会阻止下一次写入，不删除失败记录来解锁。

## 待现场确认的事项

离线模拟不能证明真实长时间连接、真实取消/父退出、设备清理、温控采样和完整七轮成绩。服务可能保存C盘整档与日志，须在下一次现场许可中明确这一例外以及非原子竞争边界；工具自身临时环境和结果仍限本D盘工程。一次现场是否通过须依据该包的新原件，不能拼接旧无负载结果。

后台缓存不证明新鲜性或查询关联；档案恢复不证明全部服务内存恢复。此入口为独立内部 CPU 诊断，来源标为 `gcu_service_diagnostic`，不填造 Window，不接自动GPU，不提供正式推荐或真实平均频率，`FormalEligible=false`。

## 可确认的一次执行范围

拟请求一次管理员/UAC运行：先核对官方来源、服务实例、现有连接、注册表身份和固定档案；必要凭据只在内存，沿用现有驱动身份及只读固件检查。官方主窗口须关闭，期间保持交流供电，不并行手工改模式、档位或功耗；工具不会打开或跳转官方控制台。现场预检不通过即保留原因，不修改环境追求成功或自动重跑。

固定游戏模式OperatingMode=1、Profile索引0、Name=Mode1_Profile1，以80/80/165 W为基线；PL1最多请求一次75 W，确认后才进入上述CPU负载。负载退出且清理确认后，重新观察服务、整档/MainOption及固件，满足条件才最多请求一次80 W，PL2/PL4应保持80/165 W。所谓正常结束后的恢复，是PowerShell执行有条件的80 W请求，并非硬件自行复原；连接失效、身份或设置冲突、退出/清理不明时可能无法自动恢复。失败保留原件与下一次写入门控，不补写、不删记录解锁。

明确包含官方服务自身可能保存C盘官方整档及日志的例外；固定档案读取位置为 `C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\Mode1_Profile1.json` 及同目录 `MainOption.json`。工具自身的运行资料、标准输出/错误和临时环境仍在当前D盘工程。管理员进程启动前，将TEMP/TMP、APPDATA/LOCALAPPDATA/USERPROFILE、DOTNET_CLI_HOME、XDG_CACHE_HOME/XDG_CONFIG_HOME及PSModuleAnalysisCachePath置于本轮工程内目录；启动器使用隐藏窗口，避免依赖可见终端。现有入口不会自动提权。

以下固定命令仅记录，获准并完成上述管理员与D盘环境准备后，才从工程根运行一次：

```powershell
& .\.tools\gcu-pl1-control\Invoke-GcuCpuDiagnostic.ps1 `
  -RunPrepared '6eba6d12-7037-4f37-b131-64d72b4d8ccc' `
  -ExpectedSha256 'AF0848FFD51CD3C6FB4E5507D74D5C1F7F32FFE5A0BD8D6070261BAFBBE1389B'
```

固定宿主为PowerShell 7.6.9、.NET 10.0.14、X64。不重新Prepare、不切换到旧9f无负载包；如果包或宿主变化，先返回离线核对，不替换摘要后继续现场。

## 本次成功判据

- 本包的新记录关联同一RunId与独立CaptureId，完整七轮/21场景和计分数据通过既有清单检查，不能用旧成绩补齐。
- CPU工作进程及负载已退出，读取器和相关资源清理得到明确确认；不能只凭进程退出码判定。
- 条件恢复的服务缓存、固件及整档比较通过，75/80 W各最多一次请求；测量完整、清理确认、恢复结论分别记录。
- 控制目录 `.tools/gcu-pl1-control/results/6eba6d1270374f37b13164d72b4d8ccc/` 的 `cpu-diagnostic.json` 等原件，与 `.tools/blender/results/blender-cpu-stage-<CaptureId无横线>/` 的采集清单按编号及摘要相互关联；完成最终退出和旧原件摘要核对。

一次正常成功只支持本包完整负载及正常收尾的结果，不代表真实取消、父进程退出或全部故障路径已验收，也不升级正式测算能力。

本轮[离线审阅](../.tools/gcu-cpu-field-review-20261204/README.md)记录输入核对和独立审查，原[实施与验证](../.tools/gcu-cpu-integration-20261204/README.md)保持。下一步由用户针对本节的一次真实CPU负载、管理员运行及官方服务C盘档案/日志保存作明确许可；本轮尚未执行该命令。
