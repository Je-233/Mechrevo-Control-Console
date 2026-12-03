# Blender 5.2.0 计分时钟

Cycles 用于计算成绩的时间通常短于整个渲染调用。这里的[计分窗口补丁](cycles-score-window.patch)和[时钟补丁](cycles-score-clock.patch)用于核对计分起止点，配合[场景脚本](../score-stage-v1/README.md)区分准备、计分和收尾。

[上游 render_scheduler.cpp](https://github.com/blender/blender/blob/fbe6228777e7d9afefcd61a413844e790ae75db7/intern/cycles/integrator/render_scheduler.cpp) 来自提交 `fbe6228777e7d9afefcd61a413844e790ae75db7`，Git 文件对象为 `a7eb263cfa0beae4bbd191269e74b2953d6dd421`。[verify.py](verify.py) 会检查源码版本，还需要本地历史输入。请遵循 [Blender 上游许可](https://www.blender.org/about/license/)。

构建和运行脚本依赖单独准备的 Blender 源码与工具链。时钟能与成绩对应，也仍需核实能量读数的更新时间，才能给出准确的计分功耗。
