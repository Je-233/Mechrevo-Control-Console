# Blender CPU stage 的计分调用记号

Dev 面板的“游戏档 75 W CPU 阶段”使用本目录的脚本和带计分标记的 Blender。通用 `--capture-blender-cpu-stage` 命令也可在最后的 `--measurement-index <正整数>` 之后追加 `--score-clock` 选择相同负载，版本为 `blender-cpu-5.2.0-three-scenes-4w3s-score-clock-v1`。通用命令默认和单套遥测入口均使用官方 Blender。历史 stage 记录缺少 `ScoreClock` 字段时按 `false` 读取。

当前固定诊断构建使用 Lite 配置，Embree 关闭，实际渲染后端为 BVH2；旧官方版运行 Embree。工作负载 ID 已分别记录，成绩不可直接混用。[构建与成绩离线核对](../score-build-comparison-20261203/README.md)。

## 启动文件和身份

- 计时版固定在 `.build/cb/install/blender.exe`。运行时核对文件 SHA-256，预期值来自已通过的单帧回放，保存在 `BlenderOpenDataRuntime.ScoreBlenderSha256`。[单帧回放记录](../cpu-score-boundary-20261202/clock-run-ri1an1a0/clock-replay.json)
- Go 启动器要求 `--benchmark-script` 指向存在的普通文件，使用绝对路径，文件名严格为 `main.py`。因此这个目录直接提供 `main.py`。[启动器源码](../offline-runtime-20261201/source/internal/cli/benchmark.go)
- `BlenderRenderAssets.Load` 先按固定清单校验离线启动器、metadata 和原有 rt1 资源，再单独校验本目录入口的 SHA-256。任何必需文件缺失或摘要有变都会报错。采集记录的 `RenderTelemetry.Script` 标识为 `score-stage-v1`，文件清单包含原 rt1 资源及本入口的路径、字节数和 SHA-256。

## 输出

入口保留 Blender 的原始 `sys.argv`，由 rt1 自己解析参数和选择调用。设备枚举（`--list-devices`、`-l`）和单样本预热（`--warm-up`、`-w`）直接交给 rt1。每个 full 调用从 `PERFORMANCE_TUNER_RENDER_PIPE`、`os.getpid()` 和 `bpy.data.filepath` 取得身份，在调用前立即输出 BEGIN，原有 benchmark 成功返回后立即输出 END。两行用同一份 JSON 并各自刷新 stdout。缺少管道名会在 full 调用前报错，调用抛出的异常直接向上传递。

下面两行为同一调用的日志格式示例。实际运行时，中间还有 rt1 输出和 Cycles 的计分时钟行。

```text
PT_SCORE_CALL_BEGIN_V1 {"pipe":"PerformanceTuner.Render.example","pid":123,"scenePath":"D:\\fixture\\main.blend"}
PT_SCORE_CALL_END_V1 {"pipe":"PerformanceTuner.Render.example","pid":123,"scenePath":"D:\\fixture\\main.blend"}
```

## 离线测试

在工程根目录运行以下命令。测试执行真实的 rt1 参数解析和 benchmark 入口，用替身提供 Blender 场景和渲染函数。

```powershell
& '.tools/b52/5.2/python/bin/python.exe' -IB '.tools/blender/score-stage-v1/test_main.py' -v
```
