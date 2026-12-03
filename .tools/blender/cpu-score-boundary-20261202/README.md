# Blender 5.2.0 的 CPU 计分边界

12 月 1 日游戏 Profile-1 的 7 轮测试共记录 21 次完整场景调用，每轮各运行一次 monster、junkshop 和 classroom。21 次调用均记录了 Blender 构建号 `fbe6228777e7`。它对应上游 5.2.0 发布提交。本地 Blender 可执行文件的 SHA-256 与当次 manifest 一致。按这个版本核实，启动器用于算分的秒数来自 Cycles 调度器保存的**一段连续经过时间**。此前“累计用时”的说法容易被理解为把各批样本的执行时长相加，应以上述定义为准。[发布提交](https://github.com/blender/blender/commit/fbe6228777e7d9afefcd61a413844e790ae75db7) · [历史窗口审计](../cpu-stage-telemetry-window-audit-2026-12-02/result-report.md)

| 核对位置 | 这个版本的行为 |
| --- | --- |
| 开始 | 在最终像素分辨率下，第一批有实际样本的工作从指定样本偏移开始时，`report_work_begin` 保存 `start_render_time`。[起点源码](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/render_scheduler.cpp#L477-L489) |
| 结束 | 检查到已达限时会写入一个结束值。后续取工作时，调度器完成且已无剩余工作时会再次写入。报告使用当时保留的最终值。调度器重置时两端都清零。[限时分支](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/render_scheduler.cpp#L1251-L1272) · [无剩余工作分支](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/render_scheduler.cpp#L294-L318) · [状态重置](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/render_scheduler.cpp#L159-L175) |
| 成绩 | `full_report()` 计算 `end_render_time - start_render_time`，连同样本数输出到最终汇总。后台会话在正常完成时输出这份报告。启动器逐条解析日志，采用最后一次匹配的样本数与用时，计算每分钟样本数。这 21 次旧场景调用各有一行最终汇总，逐条和保存的 stdout 一致。每轮内另行启动的单样本预热单独处理。[时间差](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/render_scheduler.cpp#L630-L635) · [报告输出](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/render_scheduler.cpp#L730-L741) · [正常结束](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/session/session.cpp#L167-L186) · [启动器解析](../offline-runtime-20261201/source/internal/core/parsers.go) · [计分公式](../offline-runtime-20261201/source/internal/core/benchmark.go) |

以第 3 轮 junkshop 为例，三批打印用时之和约为 **30.539970 秒**，最终 21 个样本的计分分母是 **30.625554 秒**，完整渲染调用是 **35.347610 秒**。各批日志描述具体的路径追踪工作，最后的调度器汇总给出整个计分区间。旧文件只保存了相减后的值。[批次计时实现](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/path_trace.cpp#L429-L452) · [按场景复核结果](verification.json)

## 怎样记录并核对起止时刻

独立补丁在最终汇总行之后附上一行 `PT_SCORE_WINDOW_V1`，输出同一份报告的样本数和已保存的 `start_render_time`、`end_render_time`。数值用 17 位有效数字序列化，足以还原双精度秒值。这里直接读取调度器状态，日志被 Go 或 C# 收到的时刻受传输和调度影响。最初只在上述提交的源码副本上逐行校验并在内存中试用补丁。12 月 2 日已将标记编入 Blender 5.2.0 诊断版，并取得一帧的实际计分起止。[计分起止补丁](cycles-score-window.patch) · [原版单调时钟实现](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/util/time.cpp#L29-L35)

每个完整场景应在同一启动记录内配对唯一的最终汇总和紧随其后的标记，并核实场景身份、样本数和正向起止。两端相减按官方的六位小数输出格式应与该场景的计分秒数一致。原始秒数、时钟来源、频率和场景运行身份应一起保留。缺失、错配或重复时，该场景的计分起止保持未知。

上游 Cycles 使用 `std::chrono::steady_clock`。在已核对的微软 STL 实现中，10 MHz 分支将原始 QPC 刻度乘 100 转成整型纳秒。要把 Cycles 输出的秒值还原到 Windows 时钟，须按实际构建的浮点运算顺序找到唯一刻度。单帧诊断还在 `time_dt()` 调用前后各读一次原生 QPC，以独立核对时钟原点和该帧的渲染边界。[微软 STL 的参考实现](https://github.com/microsoft/STL/blob/1f6e5b16ec02216665624c1e762f3732605cf2b4/stl/inc/__msvc_chrono.hpp#L649-L670) · [外围渲染计时](../rt1/render_telemetry.py)

## 目前的频率证据

每个计分场景有 12 个逻辑处理器，每个处理器的 APERF 和 MPERF 都在开始和结束侧各读一次。每次真实取值位于其调用前后戳之间。24 个计数区间都保证包含从最晚一次开始侧读取返回到最早一次结束侧读取发起的这段时间，即 `[max(start.after), min(end.before)]`。在 9 个计分场景里，这个交集均覆盖整个外围 render，两侧分别再多 **0.0919–0.2100 毫秒**和 **2.7507–4.1949 毫秒**。这些余量描述覆盖范围，不能拿来剪掉区间外的计数。旧记录缺少计分端点处的全体计数，因而正式平均频率继续为空。[原始逐核计数](../cpu-stage-telemetry-window-audit-2026-12-02/audit.json) · [平均频率契约](../../../docs/superpowers/specs/2026-11-24-actual-average-clock-contract-design.md)

离线回放逐个检查了 12 月 1 日的 21 次完整场景调用（12 次预热、9 次计分），并对照原始 manifest 核实了逐核采样记录。模拟时刻采用补丁实际的格式串和实参顺序输出，21 对均能复原原始模拟刻度。7 个不合法的标记和 3 个无法唯一换算或频率未经验证的时钟用例均获拒绝。另将内存中的补丁起止参数对调，回放按预期报告时序错误。历史场景的真实起止 QPC 仍未知。[验证脚本](verify.py) · [逐场景结果](verification.json)

复核用的上游单文件副本在 [构建缓存](../../../.build/csb-src/render_scheduler.cpp)。缓存缺失时可取该提交的原文件，脚本会核对 Git blob `a7eb263cfa0beae4bbd191269e74b2953d6dd421`。旧场景的复算命令见下文。[上游原文件](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/render_scheduler.cpp)

## 诊断构建的性能比较范围（2026-12-03）

后续完整验收的日志及实际 CMake 缓存确认：此处 Lite 配置的 `WITH_CYCLES_EMBREE=OFF`，诊断版运行 BVH2，而旧官方版运行 Embree。两者虽显示相同 5.2.0 基础提交，不能直接以分数变化判定硬件性能变化。计分公式未变，正式平均频率仍为空。本轮仅核对配置，没有修改脚本或重新构建。[离线对比与后续单项构建建议](../score-build-comparison-20261203/README.md)。

## Windows 计分时钟验收

本轮在同一份 Blender 5.2.0 源码上顺序应用[计分起止补丁](cycles-score-window.patch)和[原生时钟补丁](cycles-score-clock.patch)。前者输出调度器保存的样本数及计分起止。后者在首批计分开始前和最终报告末尾各调用一次 `time_dt()`，每次用 Windows 的 `QueryPerformanceCounter` 在调用前后各取一个刻度，另记进程号和计时器频率。两次诊断取样都在原计分区间外。

[构建脚本](Build-Clock.ps1)使用上游 Lite 配置并启用 Cycles CPU 与构建身份。源码和已核对的 Windows x64 依赖分别位于 `.build/cb/s/` 和它下面的 `lib/windows_x64/`。两份补丁作用于这份独立源码，诊断产物写入 `.build/cb/install/`。构建脚本临时将工程根映射为 B 盘并切换到这个短路径，结束时释放盘符。工程内使用 CMake 4.2.3 和 Ninja，编译器为现有的 MSVC 19.44.35229。

12 月 2 日，带计分标记的 Blender 5.2.0 诊断版以普通权限只渲染了 1 帧出厂立方体。Cycles 日志记录的实际设置为 CPU 单线程、64 × 64 像素、4 个样本。Windows 高精度计时器 QPC 的频率为 10 MHz。最终汇总行按六位小数打印 `0.005576` 秒，下面的用时按原始起止刻度相减得到。[诊断场景](clock_scene.py) · [原始渲染日志](clock-run-ri1an1a0/blender.log)

| 计时范围 | 开始刻度 | 结束刻度 | 刻度差 | 用时 |
| --- | ---: | ---: | ---: | ---: |
| 整次渲染调用（Python 在调用前后读取 QPC） | 939482762995 | 939482880895 | 117,900 | **11.790 毫秒** |
| Cycles 对 4 个样本计分的区间 | 939482813441 | 939482869206 | 55,765 | **5.5765 毫秒** |

Blender 正常退出（退出码 0）。首次验收器把纳秒除以 `1e9`，实际构建的 `time_dt()` 把双精度纳秒乘以 `1e-9`。浮点舍入的差异使验收器无法从结束侧的时钟读数还原唯一刻度，返回退出码 1。子报告和采集器报告都记录了 `passed=false`，后者的计分起止刻度为空。现场采集每次使用独立的 `clock-run-*/` 目录，失败时也保留原始日志。[首次 result.json](clock-run-ri1an1a0/result.json) · [首次 collector-clock.json](clock-run-ri1an1a0/collector-clock.json)

按实际构建的乘法顺序修正换算后，`--replay` 用同一帧的原件校验通过。验收器核对了构建身份、进程号、频率及唯一最终成绩与紧邻的计分标记。两侧 `time_dt()` 读数各自落在原生 QPC 的前后读数之间，计分起止落在两组读数之间，两组读数又都在 Python 实测的渲染调用范围内。整次渲染调用位于采集器 `TimeProvider.System` 记录的区间内。回放记录为 `passed=true`、`formalEligible=false`。[同帧回放 clock-replay.json](clock-run-ri1an1a0/clock-replay.json)

### 离线复算

在 D 盘工程根目录打开 PowerShell，执行以下命令。回放读取原始日志和两份现场报告，按报告记载的绝对路径读取诊断版 `.build/cb/install/blender.exe` 核对 SHA-256。复算结果以 JSON 输出到终端。[验收脚本](check_clock.py) · [单帧原件目录](clock-run-ri1an1a0/)

```powershell
$python = '.\.tools\b52\5.2\python\bin\python.exe'
$diag = '.\.tools\blender\cpu-score-boundary-20261202'
& $python -B "$diag\check_clock.py" --replay "$diag\clock-run-ri1an1a0"
```

在同一 PowerShell 窗口可分别复核模拟数据和 12 月 1 日的旧场景。旧场景的 `verification.json` 记录了当时的离线检查，里面的 `compiledBlender=false` 只描述该阶段。

```powershell
# 在内存中检查模拟记录
& $python -B "$diag\check_clock.py" --self-test
# 核对 21 个旧场景的汇总和模拟端点
& $python -B "$diag\verify.py"
```

### 三项离线验收结果

1. **计时与报告一致。** 原件复得 55,765 个刻度。用副本改动报告里已填写的起止值，回放指出发生冲突的文件和字段。上层验收脚本也检出了缺少原始日志、日志为空及子报告的两个进程号不一致。
2. **Cycles 的实际设置符合约定。** 验收器从 Cycles 报告核对 CPU 单线程、64 × 64 像素和最终 4 个样本。在两份日志副本中分别改为 8 个线程和 128 × 128 像素，两份都被拒绝。
3. **两种读取方式给出相同计时。** 在原日志副本中加入 GBK 和 UTF-8 中文提示，模拟现场读取与离线回放得到了相同的计分起止。首次现场失败及修正后的复核结果见上方两份原始报告与同帧回放记录。

在上面设置了 `$python` 和 `$diag` 的同一 PowerShell 窗口运行以下两组离线用例。Python 回归用日志和报告的副本，PowerShell 回归用模拟子报告执行实际的上层验收脚本。[Python 回归](test_clock_acceptance.py) · [PowerShell 回归](Test-ClockCollector.ps1)

```powershell
& $python -B "$diag/test_clock_acceptance.py" -v
pwsh -NoProfile -NonInteractive -File "$diag/Test-ClockCollector.ps1"
```
