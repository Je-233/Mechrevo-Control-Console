# 自适应侧栏设计

## 已确认目标
用户在两态样图之后回复“可以，现在 UI 没什么问题”，确认窄窗口仅图标、宽窗口图标加性能名称、原生菜单手动开合的方案。仅将侧栏落实到原生产品，右侧既有布局不变。

## 方案与约束
- 采用已有 NavigationView Auto；相比手写布局和 ResizeObserver/SizeChanged，新逻辑不必要，优先使用平台原生响应式、焦点、辅助功能与提示能力。
- CompactModeThresholdWidth=0，让最窄窗口仍保留图标栏；ExpandedModeThresholdWidth=800（WinUI逻辑宽度）；CompactPaneLength=64，OpenPaneLength=180。
- 保留原生菜单按钮并明确 IsPaneToggleButtonVisible=True；不强设 IsPaneOpen，允许手动打开/收起，窄态原生浮层。原生手动状态不承诺与样图的DOM记忆策略完全一致。
- 性能导航保留 Content=性能、IsSelected=True，新增原生 SymbolIcon Manage（平台调节图标）、AutomationProperties.Name=性能、ToolTipService.ToolTip=性能；不引入Lucide/WebView/外部图片或字体。图标使用平台形状，不要求逐像素复制草图。
- 不增加其他导航、搜索、设置、主题或宽度微调；样图的微调仅用于预览，不进入产品。
- 不改MainWindow.xaml.cs、右侧ScrollViewer、模式卡片、参数绑定/门禁、Core/Tests、DPI、托盘、官方偏移与硬件实现。

## 验证边界
仅静态核对XML/现有本地WinUI属性、差异范围与源哈希，并独立静态审查；无自定义分支或算法，不新增console测试。本轮不执行测试、编译、启动、浏览器或硬件调用，不提交推送。不将样图或静态结果当作原生运行验收。
