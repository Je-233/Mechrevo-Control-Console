# 项目目录与证据导航

这是当前工程的入口索引。历史报告按各自日期解释；缓存、服务报告、固件读回与真实测量证据不能互换。本轮没有新现场操作。

## 产品和离线测试

| 目录 | 用途 | 版本管理/整理方式 |
| --- | --- | --- |
| [src/PerformanceTuner.Core](../src/PerformanceTuner.Core/) | 模型、测量顺序、持久化和原件/恢复历史核验 | 自有源码入Git，保留原结构 |
| [src/PerformanceTuner.App](../src/PerformanceTuner.App/) | WinUI3界面、展示和共同运行器 | 自有源码入Git，不自动启动 |
| [src/PerformanceTuner.CpuControl.Windows](../src/PerformanceTuner.CpuControl.Windows/) | 固定后台包和Windows宿主适配 | 自有源码入Git，实际调用需另有范围 |
| [tests/PerformanceTuner.Core.Tests](../tests/PerformanceTuner.Core.Tests/) | console用例和fake设备/文件夹具 | 必须精确过滤；无过滤包含真实负载 |
| [设计](superpowers/specs/) / [实施计划](superpowers/plans/) | 历史设计与接线契约 | 原位保留，状态以当前根说明和本轮报告为准 |

## 脚本和实际编译依赖

- [.tools/gcu-pl1-control](../.tools/gcu-pl1-control/README.md)：PowerShell控制、包、恢复和原件读取；脚本可纳Git，`packages/results/recovery-*`、基准指针和evidence留本地。不能因为名字含diagnostic就自动运行。
- [.tools/gcu-readonly-state](../.tools/gcu-readonly-state/README.md)：服务只读查询工具；GETSTATUS仍连接服务并可能需要提权，不属于本Goal。
- [.tools/main-measurement-2026-11-20](../.tools/main-measurement-2026-11-20/README.md)：CPU/GPU校准、DTS、EMI及编译链接源码，部分小型固定依赖已跟踪；不批量搬走或移出Git。
- `.tools/official-read-investigation/`：静态来源与历史调查，含被编译链接的`EcPlNative.cs`；证据与实际源码用途分开处理。
- [.tools/build-environment/NuGet.Offline.Config](../.tools/build-environment/NuGet.Offline.Config)：离线空包源配置。已有`.tools/dotnet`、`.packages`由本机提供，仓库不自动下载。
- [.tools/gcu-monster-60w-implementation-20261206/Verify.ps1](../.tools/gcu-monster-60w-implementation-20261206/Verify.ps1)与同目录Build.props：Plan复制的旧验证包装来源；历史固定目录不能直接覆盖。

## 本轮Goal

- [Plan.md](../Plan.md)：T0–T8执行合同，不在文件内反复改动复选框；实际任务状态写运行记录。
- [精确测试与包装入口说明](../.tools/goal-plan-20261207/execution-entry-review.md)：24用例及副本隔离约定；编制审查资料其余部分留本地。
- `.tools/goal-offline-20261207/20261207-070235-a820651b/`：本轮`README.md`、Verify.ps1、Build.props为可审阅入口；日志、保护清单、问题、功能矩阵、提交列表和result-report.md为本地交付资料。
- `.build/goal-20261207-070235-a820651b/`：本轮Tests验证构建；`.build/goal-env-20261207-070235-a820651b/`为隔离进程环境，不是产品现场部署。
- [完整旧根说明](history/20261207-070235-a820651b/README.md)：原始README/AGENTS字节、摘要和相对链接解释；当前根说明精简后仍保留所有现行用户规则。

## 固定输入、结果与缓存

| 位置 | 处理决定 |
| --- | --- |
| `.tools/gcu-pl1-control/app-input-baseline.json` | 旧共同入口基准，保持原绑定；不能因g60存在视为已刷新 |
| `.tools/gcu-pl1-control/monster-input-baseline.json` / `monster60-input-baseline.json` | 分别为75/60短诊断基准，保持原绑定 |
| `.tools/gcu-pl1-control/{packages,results,recovery-packages,recovery-checks}` | 固定包及历史原件，原位保留，不复用消费过的launch |
| `outputs/cpu-gpu/`、`.tools/blender/results/`、GPU校准results | 共同结果、CPU/GPU采集；既有原件不变，默认留本地 |
| `.build/{g60,gmp,gfd,gb,gu,gj,grh,rr}` | 历史固定部署/组件，不用本轮Tests产物替换 |
| `.tools/{dotnet,b52,q,blender}`、`.packages/` | SDK/渲染程序/资产及包缓存，也有受跟踪源码；不整目录删除或迁移 |
| `.test-data/`及旧`.build/*/*tests/` | 本轮只在既有fixture根新增唯一目录；不清空旧fixture |
| `Archive/`、`.recovery/`、`.worktrees/`、`.codegraph/`、`bios/` | 历史、恢复、工作树、索引及固件资料保留；本轮不解包/重建/清理 |
| `rtk/history.db` | 本地SQLite历史文件，源码未引用；精确忽略并原位保留，不读取记录内容 |
| [1.md](../1.md)、[恢复说明.md](../恢复说明.md) | 用户提示和旧恢复说明，仍有用途/引用，保留根目录 |

## 已有证据入口（本机资料）

以下.tools中的结果与原件默认不上传Git；在只有clone的环境中可能不存在，不能据此伪造验证：

- 失败提示修正：`.tools/gcu-failure-details-20261206/result-report.md`
- 共同95°C温停与恢复：`.tools/gcu-controlled-scope-20261206/acceptance/result-report.md`
- 75 W短诊断：`.tools/gcu-monster-package-20261206/acceptance/result-report.md`
- 60 W基线拒绝：`.tools/gcu-monster-60w-package-20261206/acceptance/result-report.md`
- 模式A/B对照：`.tools/gcu-mode-manual-open-20261207/acceptance/result-report.md`
- 最近完整离线交付：`.tools/gcu-monster-60w-implementation-20261206/verification-summary.json`

本轮不搬动业务目录，不删除所谓重复文件；实际整理为根说明精简、两份完整归档、导航、精确Git忽略/纳入规则以及本轮隔离验证资料。逐项路径与摘要在本轮file-organization.json。
