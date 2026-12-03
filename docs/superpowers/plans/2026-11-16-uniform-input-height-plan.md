# 参数输入栏等高实施计划

原源码/静态实施阶段（历史）：依据用户确认的uniform-input-height样图；只在当前D盘工程原地编辑，不测试、不编译、GUI、联网、提交推送或工作树。

1. 主代理保存源码/产物基线。
2. 单个限定worker修改App MainWindow.xaml/.cs，新增最小ParameterGridLayout.cs纯映射辅助；先写tests/ParameterGridLayoutTests.cs并加入既有csproj的Compile Link及Program.Cases，不运行测试，覆盖599/600宽度边界、三组宽/窄格位和非法索引。仅该布局逻辑，避免新框架/依赖。
3. XAML三独立Wrap标题与LabeledBy，保留TextBox名称/值绑定/IsEnabled/完整提示、Height40单行；参数SizeChanged只调标题/输入格位和2/6行，保留模式卡片ArrangeThreeColumns原实现及生命周期/硬件代码。
4. 主代理静态核对XML、绑定/门禁/文本、写集/产物哈希和新测试接入；独立审查规格/质量。
5. 同步根README/AGENTS功能/目录/当前未编译状态；不把之前编译/用户截图当新版验收，记录本次未运行的测试数。

写集：src/PerformanceTuner.App/MainWindow.xaml、MainWindow.xaml.cs、ParameterGridLayout.cs；tests/PerformanceTuner.Core.Tests/ParameterGridLayoutTests.cs、Program.cs、PerformanceTuner.Core.Tests.csproj。正文/标题文字、其他区域、manifest、依赖不变。主代理单独负责文档及ledger，不与worker写集交叉。

静态复审补充：本地DefaultTextBoxStyle不消费VerticalContentAlignment，因此不靠该属性宣称居中；三输入使用原生模板实际消费的Padding=10,9,6,9配合40高度，保留左右原偏移/字体/模板。默认文字行下视觉居中为设计意图，实际显示及系统文字放大仍待验收，不新增控件模板或整体缩放。

后续专项编译状态（2026-11-16）：依据主代理“尝试编译”专项证据，等高App已用原CompileOnly.ps1仅App -BuildOnly成功编译：退出0、0错误/0警告、25.47s，.build已包含等高改动，但未显示验收。本次未编译Tests（App仅引用Core），124测试入口均未运行；未GUI、关闭、启动/重启或硬件测算。34个src/tests哈希前后不变，无新增产品源码；EXE apphost哈希仍相同、合并PerMonitorV2保留，不称全部产物哈希/时间改变。原生Padding路径的视觉居中、长文本导航、键盘/读屏、窄窗、高DPI及系统文字放大仍待运行验收；真实硬件/官方偏移同步仍为三个Unavailable适配器+null store。本次仅文档同步，不执行上述计划或新增方案。

证据：.superpowers/sdd/uniform-input-height/compile-only-2026-11-16/的App-build.log、build-evidence.json、exit-code.txt；该目录report.md由主代理维护，本次只读。

2026-11-16后续启动查看：用户“运行一下”许可后主代理启动等高App，sky观察顶部三输入边框对齐，GPU换行标题不再挤压输入栏；窗口供查看。记录.tools/ui-check/uniform-input-height-2026-11-16/。不运行124测试/硬件测算，未验证全部交互/缩放/字体居中，HTML样图保持参考。
