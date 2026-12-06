# 性能测算模块

基于 WinUI 3、C# 和 .NET 10 的机械革命控制台增强配套模块。产品包含模式视图、CPU/GPU诊断、结果保存与历史核验；正式自动扫描、可靠的平均频率和推荐应用仍有未完成的硬件验证门槛。

## 当前功能与边界

- 后台CPU七套流程、CPU→GPU共同入口、停止/退出等待收尾、独立恢复历史核验已实现。CPU完整成功、清理及本轮恢复确认并可靠保存后才允许进入GPU。
- 模式不符时显示服务报告的具体模式；确认未发功耗请求时显示“无需恢复”。程序里的“游戏”只是查看页，不能替代实际硬件模式。
- 60/75 W单场景monster短诊断已实现；5/20秒为停止请求预算，不产生七套成绩，也不自动运行GPU。
- 历史已有CPU完整运行与温停后恢复证据；完整CPU→GPU成功、60 W真实负载及恢复仍未完成验收。界面/服务模式差异、MainOption最初全零来源和物理温升原因仍未知。
- `FormalEligible=false`，实际平均频率仍为空。服务缓存、设置值、固件功率和真实成绩各有证据范围，不能互相代替。

## 本次离线 Goal

按[Plan.md](Plan.md)执行T0–T8。Tests离线Restore/Release Build成功，0警告/0错误，24个精确fake/纯文件用例全部通过；未发现需修改产品的新缺陷。根说明已经完整归档并精简，目录导航及精确Git规则已整理。本地提交按真实依赖分组，实际提交及剩余项见本轮报告；不自动push，不开启现场。

本轮只构建Tests及其Core引用/编译链接源码，没有重建完整App/Host/CPU部署，没有刷新固定包或三个基准指针。新构建只用于离线验证，不能当作新的现场部署。

本地运行资料：`.tools/goal-offline-20261207/20261207-070235-a820651b/`。其中`progress.md`记录任务、`issues.md`登记问题、`test-verification.json`保存验证、`result-report.md`汇总交付；日志和现场证据默认留在本机。仓库当前没有remote，后续由用户配置实际远程并手动push。

## 目录入口

| 路径 | 内容 |
| --- | --- |
| [src](src/) | Core规则与历史读取、App界面、CpuControl.Windows后台启动适配 |
| [tests](tests/) | console精确离线用例；无过滤运行包含真实负载，禁止直接跑总入口 |
| [docs/project-map.md](docs/project-map.md) | 产品、设计、脚本、缓存、证据和归档导航 |
| [.tools/gcu-pl1-control](.tools/gcu-pl1-control/README.md) | 后台功耗诊断、恢复、包和历史检查脚本，部分命令有真实副作用 |
| [.tools/main-measurement-2026-11-20](.tools/main-measurement-2026-11-20/README.md) | CPU/GPU采集源码及编译链接依赖；不能整目录搬走 |
| outputs/ | 本地共同结果与恢复历史，默认不入Git |
| .build/、.packages/ | 本地构建、测试夹具、NuGet缓存；固定旧产物保留 |
| [docs/history/20261207-070235-a820651b](docs/history/20261207-070235-a820651b/README.md) | 本次精简前两份根说明完整原字节及摘要 |
| [恢复说明.md](恢复说明.md) | 旧工程迁移与Git恢复资料说明 |

## 离线验证入口

使用工程已有`.tools/dotnet`和`.packages`，空包源配置为`.tools/build-environment/NuGet.Offline.Config`，不联网补装。需要当前机器上的SDK/缓存及固定资产，不能承诺仅clone就能运行全部设备流程。

本轮已执行的隔离入口是`.tools/goal-offline-20261207/20261207-070235-a820651b/Verify.ps1`与同目录`Build.props`；使用前读[精确入口说明](.tools/goal-plan-20261207/execution-entry-review.md)。新一轮按Plan建立新编号和输出目录，不原样复用历史路径覆盖日志。

```powershell
# 在工程根目录；runDir取本轮已保存的实际运行目录。
$verify = Join-Path $runDir 'Verify.ps1'
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File $verify -Step Restore -Project Tests
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File $verify -Step Build -Project Tests
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -NonInteractive -File $verify -Step Test -Cases GcuCpuReaderExplainsRejectedMode
```

只在上一步成功后执行依赖步骤，每次测试必须精确指定一个名称。进程TEMP/APPDATA/USERPROFILE/DOTNET/XDG缓存须按Plan在启动前隔离至本工程；不运行无过滤Tests、产品App、UAC、Prepare、QueryService或RunPrepared。本轮没有新增现场许可，历史“下一步现场”的描述已搁置。
