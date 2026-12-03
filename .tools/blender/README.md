# 当前 Blender 本地资源

`ac-failure-audit-20261203/` 保存旧第 2 轮计分停止的只读调查：System 的 Kernel-Power 105 事件记录约 1.013 秒交流离线，程序约 9.835 ms 后检测停止。原始 16 份证据摘要一致；未运行新负载、未更改供电保护。详见[调查与下一轮条件](ac-failure-audit-20261203/README.md)。

固定 75 W 专用入口和内部阶段命令的 `--score-clock` 选项都使用 `score-stage-v1/`。脚本给完整场景调用标记所属采集与进程，启动器记录每个场景的官方成绩。[场景脚本](score-stage-v1/README.md) · [逐场景验收](../../docs/superpowers/plans/2026-12-02-blender-scene-score-timing.md)

`cpu-score-boundary-20261202/` 保存 Windows 计分时钟诊断的源码补丁、构建入口和验收脚本，对应的 Blender 构建在工程 `.build/cb/`。`verification.json` 记录 21 个旧场景的离线复核。`clock-run-ri1an1a0/` 保存随后实测的 1 帧，包括原始日志、两份首次失败报告及修正换算后通过的回放记录。[单帧原件](cpu-score-boundary-20261202/clock-run-ri1an1a0/) · [离线复算命令](cpu-score-boundary-20261202/README.md#离线复算)

当前准备与渲染入口是 [`local-launcher-offline-v1/`](local-launcher-offline-v1/README.md)，版本 `3.3.0+b52.offline1`，使用同目录固定 `metadata.json`，缺本地资源时直接报错。`local-launcher-b52/`、`local-launcher-render-v1/` 保留为旧版本；`rt1/` 是未改动的遥测脚本，Blender 主程序及配套文件在 `../b52/`。现有启动器缓存是 `../q/blender-benchmark-launcher/`，内有脚本、Blender 版本缓存和 monster、junkshop、classroom 三个场景。`r/` 是运行时环境的预留位置，`results/` 保存采集结果。

[`offline-runtime-20261201/`](offline-runtime-20261201/README.md) 保存本次修复源码、恢复来源、离线依赖、备份与验证。Go17项及43个子用例、C#579项通过，主程序与测试构建0警告错误；新版在工程 `.build/of/`。

[`offline-runtime-check-20261201/`](offline-runtime-check-20261201/result-report.md) 保存随后获批的一次新版实机验收：首套预热流程86°C触发原85°C保护，未完成场景或成绩，两路自动恢复80/80/165W，完全退出后相关进程均结束。已保存原件、部分温度/功耗与UI截图，不自动重跑；实际启动阶段细分见该目录analysis.md。

`gp1/`、`cpu-sampling-quality-20261130/` 等是已找回的历史证据；更早的资料可从 [Archive](../../Archive/README.md) 取回。历史脚本里的旧绝对路径不作为新入口。[当前根目录的离线验证](../../.recovery/flatten-root-20261201/README.md)区分本地文件验证与实际渲染。

[gp1-stop-20261201](gp1-stop-20261201/README.md) 是迁移后新一次无负载停止恢复检查：写后固件读回失败，未进入等待或点停止；用户手动恢复后仅界面终值已确认，自动恢复未通过。该目录保存现场记录与本次进程环境，不作可随意删除的缓存。

[cpu-run-record-check-20261201](cpu-run-record-check-20261201/README.md)保存上一版整体流程验收：已确认75W设置并恢复80W，但在线metadata TLS超时导致准备失败，无渲染或成绩；记录、UI和完全退出正常。该现场使用 `.build/cr/`，其失败结论不改写为新离线版本通过。
