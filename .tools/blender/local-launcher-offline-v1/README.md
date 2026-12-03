# 本地离线 Blender 启动器

版本 `3.3.0+b52.offline1`，Windows x64；保留官方 `3.3.0` 基线版本。此目录为独立新产物，没有覆盖 `local-launcher-b52/`、`local-launcher-render-v1/` 或 `rt1/`。

| 文件 | 用途 | SHA256 |
| --- | --- | --- |
| `benchmark-launcher-cli.exe` | 本地离线启动器 | `47C67404411637C2D9CE9F4FD6B9A8B6ECA654719026B5EB1A2A0D7D7C6E5104` |
| `metadata.json` | 固定历史官方响应，必须与 EXE 同目录 | `7C1D7E67A403C10B1ED50797E278E1EDC496C24996638FDE951557F9884789DE` |
| `README.md` | 本目录说明 | — |
| `asset-manifest.json` | 固定本EXE、metadata和原rt1脚本，共18项，C#入口核验 | 见本轮 assets-integrated.json |
| `LICENSE` | 与恢复源码相同的GPL许可原件 | 见 source/LICENSE |

默认仅使用同目录 metadata 和既有本地缓存。metadata 缺失或摘要不符直接停止；缓存缺失、标记缺失或存在多个匹配文件直接报错，不删除或下载。原缓存命名和 Windows Blender 摘要前 8 位目录规则保持。

保留 `benchmark --blender-executable`、`--benchmark-script`、三个场景选择与官方计分。本地版本禁止提交；交互提交也在认证前拒绝。已有 `blender download`、`scenes download` 命令现在仅验证本地缓存，其旧命令名和进度文案保留。独立 `authenticate` 命令及无调用的上游网络工具不属于产品准备/benchmark 路径，未在本次执行。

17 个顶层测试及 43 个子用例通过，`go mod verify` 通过，离线构建成功。C#准备与每套渲染路径均已接通本目录；579/579项离线回归及Tests/App Release构建通过，0警告错误，产物在工程 `.build/of/`。这些是修复阶段的离线验证，不等同于真实渲染通过。

后续获批的一次实机验收已使用本启动器，首套预热流程86°C触发保护；未完成场景、无有效成绩，原功耗设置已恢复，相关进程结束。详见[现场结果](../offline-runtime-check-20261201/result-report.md)和同目录analysis.md；本文件不把这一温停结果写成完整渲染通过。

源码与许可证见 [source](../offline-runtime-20261201/source/README.md)，命令和摘要见 [verification/go](../offline-runtime-20261201/verification/go/)，完整结论见 [go-report.md](../offline-runtime-20261201/go-report.md)。
