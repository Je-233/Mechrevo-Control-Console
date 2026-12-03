# 参数输入栏统一高度

2026-11-16 用户确认了[参数输入栏样图](../../previews/uniform-input-height.html)。

仅所选档参数中的CPU、GPU与核心偏移三输入栏：完整标题移到共同Auto行，三个输入框移到下一共同Auto行，输入框Height40、单行居中，顶部/底部对齐；保持正文/输入字体、原输入文本/绑定/门禁。长扫描列表以原生单行水平移动查看，不裁剪数据或改解析。标题Wrap完整显示，使用AutomationProperties.LabeledBy关联新标题，保留键盘输入顺序。

沿用参数容器宽度600断点：宽窗3列标题row0/输入row1；窄窗3组纵排，每组标题/输入相邻。按当前布局仅使用2或6个Auto行，避免空行留白；模式卡片响应式不变。复用原生TextBox、Grid及事件，不用整体缩放、定制控件模板或固定标题高度。

原实施阶段仅源码与静态审查，不编译/运行测试/启动或重启、不硬件调用（历史）。非平凡网格映射保留小纯函数与未运行测试源码；不声称TDD。模式草案、官方未读取、三Unavailable/null store、PerMonitorV2和其他页面内容不变。

静态复审补充：本地DefaultTextBoxStyle不消费VerticalContentAlignment，因此不靠该属性宣称居中；三输入使用原生模板实际消费的Padding=10,9,6,9配合40高度，保留左右原偏移/字体/模板。默认文字行下视觉居中为设计意图，实际显示及系统文字放大仍待验收，不新增控件模板或整体缩放。

最新验证状态（2026-11-16）：依据主代理“尝试编译”专项证据，等高App已用原CompileOnly.ps1仅App -BuildOnly成功编译：退出0、0错误/0警告、25.47s，.build已包含等高改动，但未显示验收。本次未编译Tests（App仅引用Core），124测试入口均未运行；未GUI、关闭、启动/重启或硬件测算。编译前后34个src/tests哈希不变，EXE apphost哈希仍相同，合并PerMonitorV2保留。原生Padding路径的视觉居中、长文本导航、键盘/读屏、窄窗、高DPI及系统文字放大仍待运行验收；真实硬件/官方偏移同步仍为三个Unavailable适配器+null store。

证据：.superpowers/sdd/uniform-input-height/compile-only-2026-11-16/的App-build.log、build-evidence.json、exit-code.txt；该目录report.md由主代理维护，本次只读。

2026-11-16后续启动查看：用户“运行一下”许可后主代理启动等高App，sky观察顶部三输入边框对齐，GPU换行标题不再挤压输入栏；窗口供查看。记录.tools/ui-check/uniform-input-height-2026-11-16/。不运行124测试/硬件测算，未验证全部交互/缩放/字体居中，HTML样图保持参考。
