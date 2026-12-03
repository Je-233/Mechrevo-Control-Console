# Blender本地离线启动修复

已完成启动器离线修复、C#整合、构建、回归和独立审查。Go17项及43个子用例、C#579/579项通过；Tests/App Release均0警告错误。详见[result-report.md](result-report.md)及[review.md](review.md)。本轮仅源码、构建和离线测试，没有启动App、UAC、Blender、硬件或负载，没有修改系统设置、提交或推送。

从只读Old.zip恢复现有render1启动器必要源码到 `source/`，工具链到工程 `.tools/go/`，离线依赖到本目录 `go/modules/`。新独立 `local-launcher-offline-v1/` 使用随程序固定的metadata.json（历史官方响应），不请求远端metadata，缺缓存直接停止，不下载。三场景映射、官方计分、render hook、禁上传和Job清理保持。C#准备和每套render共用新launcher；18项清单固定新EXE、metadata和原rt1资源身份。旧launcher及现场结果保留。

`before/`、`before-go/` 保存改前文件；`recovered-files.json`登记恢复来源；`verification/go/`保存Go测试和构建，根下 `Build-*`、`Test-*` 保存C#验证。`review-*.diff`为审查差异，`verification-summary.json`为汇总，`final-integrity-check.json`记录85项源码/产物/备份核对，`preservation-check.json`记录旧产物、资源和结果核对，`completion.json`登记收尾状态。

新主程序及配套助手在工程 `.build/of/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/`，构建环境 `.build/oe/`。新版没有实机运行；下一步是另行安排本版本的Blender实机验收。

## 后续单次实机结果

修复交付后，用户另行同意的一次新版实机流程已执行；首套预热读到86°C触发保护并恢复80/80/165W，完全退出正常，完整场景/成绩未完成。详见[本次现场](../offline-runtime-check-20261201/result-report.md)。上文“本轮没有启动”为离线修复批次当时范围，不改写其验证结论。