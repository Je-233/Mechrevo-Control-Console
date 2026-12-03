# 顶部模式卡片紧凑实施计划

依据：2026-11-16-mode-cards-compact-design.md（用户已批准）。

先前七数值源码/静态阶段计划（历史）：以下步骤及原阶段边界保留当时范围；当时未编译、产物未变，不代表当前状态。

1. 主代理保存当前XAML、32个src/tests文件和现有EXE/DLL/MainWindow.xbf哈希。
2. 限定子代理只改src/PerformanceTuner.App/MainWindow.xaml：ModeCardStyle Padding6，OfficeCard/GamingCard/TurboCard各自内部Spacing4、名称FontSize16，七处数值，其他内容不动。
3. 主代理将七处数值还原到基线后比较完整XML结构，核对只改七行、其余31个源码和运行产物未变；独立子代理静态审查精确范围。
4. 主代理同步根README/AGENTS，记录静态结果和未编译/重启状态。本次仅尺寸常量，没有新增分支/函数，遵守用户不做宿主测试要求，不运行118测试，不声称TDD或运行效果已验收。

仅当前D盘工程原地编辑；不安装、不联网、不提交推送、不建工作树，不操作当前软件窗口。后续编译/启动需明确授权。

### 授权编译尝试（2026-11-16，先前失败，历史）

- 用户当时回复“可以编译”后，主代理仅执行App -BuildOnly：退出1，耗时27.81s，10警告/2错误（MSB3027、MSB3021）。目标PerformanceTuner.App.exe被另一进程使用，10次复制重试后失败，不能称完整编译成功。
- 32个src/tests源码文件编译前后未变；EXE/DLL哈希仍与上次版本一致，但MainWindow.xbf已变化，当时.build/存在部分输出更新，不能称全部产物未变或纯上次产物。
- 主代理没有主动关闭或重启程序，未运行118测试或硬件测算，真实界面大小未验收。该次文档同步没有新增源码功能，生产仍为三个Unavailable适配器+null store，PerMonitorV2不变。
- 证据位于.superpowers/sdd/mode-cards-compact/compile-only-2026-11-16/：App-build.log、build-evidence.json、exit-code.txt、source-before.json；本次同步只读这些证据，不修改该证据目录或主代理在其中维护的报告。

### 授权编译重试成功（2026-11-16，最新记录）

- 用户陈述“已退出”后，主代理重试App -BuildOnly，已成功完整编译：退出0，耗时28.22s，0错误/0警告。“已退出”仅为用户陈述，本次不冒称已通过宿主核对退出。
- 32个src/tests源码文件编译前后未变；七处尺寸（ModeCardStyle Padding6、三卡内部Spacing4、模式名称FontSize16）确认，EXE合并manifest中的PerMonitorV2保留。
- 最新App DLL SHA256：6E121F1AE41ACDD2264D0E41EA84777C55AB91005B4B8073483838214E193BC1；MainWindow.xbf SHA256：35F9EA3CBF420022156F5FEE102BFE4AA2D18845EB8A37AA3009C46C8830925F。EXE apphost哈希仍相同；文件时间可沿用增量阶段，不声称所有产物时间全新或所有哈希改变。当前.build/为本次成功完整编译输出，不再以前次失败时的部分输出更新作为最新状态。
- 本轮没有GUI、启动或重启，没有运行118测试或硬件测算，真实界面大小尚未验收；本次文档同步没有新增源码功能，生产仍为三个Unavailable适配器+null store，真实硬件/官方偏移同步仍不可用。
- 本次成功证据位于.superpowers/sdd/mode-cards-compact/compile-retry-2026-11-16/：App-build.log、build-evidence.json、exit-code.txt。主代理在新证据目录并行维护编译报告；本次仅只读上述证据，不修改新证据目录或先前失败目录。

本次仅同步指定六份文档，不改源码、脚本、产物或证据，不编译/测试/GUI/启动/重启/硬件/联网/安装/提交/推送/建工作树/派生；不新增方案。
