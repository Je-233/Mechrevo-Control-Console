# 本地渲染遥测脚本（离线完成）

本目录从 q 现有 checksum/s 复制 10 个 Python 源文件与原 vendor 依赖，并新增 render_telemetry.py。main.py、info.py 和全部 vendor 源文件逐字节保持；render.py 仅在实际完整渲染调用处接 hook。官方 --warm-up 对应 RenderType.warmup，跳过 hook；未设置 PERFORMANCE_TUNER_RENDER_PIPE 时维持原渲染行为。

每个场景先 WaitNamedPipeW 等待最多 10000ms，随后单次连接，按 begin → ACK → QPC-start → render → QPC-end → end → ACK → close 顺序交互。使用 Windows QPC/QPF、二进制未缓冲 UTF-8 JSON + LF；每条含 LF 最多 4096 字节。scenePath 是完整绝对 bpy.data.filepath，不从 main.blend 推断场景标签。管道/ACK 失败抛异常；渲染失败发送 succeeded=false，双重错误时原渲染异常仍为主异常。

[资产清单](asset-manifest.json) 版本 3.3.0+b52.render1，路径相对父目录 .tools/blender。清单固定所有 11 个 Python 源文件、新 launcher 及随附许可证/原包说明，共 18 项；README 与清单自身不在 files 数组。清单自身 SHA-256 为 4FDFE1B8B7417B976BC2414819D08873254C6F677C8646239A1774EFCF29C5B6，由 C# 源码固定绑定。

[交付报告](../cpu-render-telemetry-2026-11-29/launcher-report.md) 保存协议、来源、测试与构建身份。Python 17 项替身测试通过，没有运行 Blender 或真实管道。本地修改版本不支持向官方提交成绩。
