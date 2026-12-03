# Ghidra 受控入口准备（2026-11-18）

## 已获授权与最小设计

用户允许把已有清单接入一个入口文件，仍不执行入口、不启动工具。只准备 PowerShell 文件；不联网、测试、运行 Java/Ghidra/版本命令或读取官方安装 DLL。

普通调用先停止；未来须另获明确运行许可并显式使用 StartAfterApproval 开关。开关本身不产生许可。读取固定 isolation.json 并在边界核对其已验证 SHA256，之后只使用现有固定路径。未来子进程才设置目录环境、JDK PATH 前缀和 JDK_JAVA_OPTIONS；父进程/持久环境不改。

选择原版 support/launch.bat 的 fg GUI 类，无应用参数；不使用 bg/javaw，不添加 headless、项目、目标或任意参数透传。GUI 项目位置以后必须另行由用户选择工程 projects 目录；该目录只是预留，不是 GUI 写入边界。

## 实施计划与核对

- [x] 新建 .tools/ghidra-session-config-2026-11-18/start-controlled.ps1。
- [x] 仅读 ParseFile AST 核对语法、门禁、唯一启动点、子进程环境和固定调用；不 dot-source、不执行入口，静态核对不称运行测试或 TDD。
- [x] 子代理独立读稿；主代理核对 34 产品源码、6 个既有选定 Ghidra 文件、原配置和旧证据哈希，同步根与相关 README，保留历史正文。

## 运行限制（仍未验证）

首次运行须另获许可；本次没有应用配置、创建项目或分析目标。网络未阻断，Java/原生注册表及其它系统写入未知；此入口不是系统沙箱，不能保证零写 C 盘。中文路径/引号/实际目录/JDK 选择/日志生效均待运行核验。

## 入口实现与静态记录

入口为 UTF-8 BOM（供 Windows PowerShell 5.1 读取中文），共48行。固定清单哈希防止未经复核的配置路径/命令变化；这是边界检查，不承诺整个 vendor 的运行完整性或文件系统隔离。其绝对路径固定在当前工程，不支持任意迁移或目标参数。

StartAfterApproval 门禁在读取配置或写日志之前；存在非空 JDK_JAVA_OPTIONS/JAVA_TOOL_OPTIONS/_JAVA_OPTIONS/JAVA_HOME_OVERRIDE/JAVA_USER_HOME_DIR_OVERRIDE/FORCE_JAVA_VERSION 时拒绝继续，不打印或修改继承值。未来启动先设置 ProcessStartInfo.EnvironmentVariables，再启动 cmd；不设置尚未核定的同名 JAVA_HOME_OVERRIDE 环境变量；仅使用已有清单的 JAVA_HOME/PATH，实际最终 JDK 选择仍待运行核验。

cmd 使用 /d /s /c、fg jdk Ghidra 两个空参数以及 ghidra.GhidraRun；输出由 cmd 追加重定向到工程 logs 的 launcher-stdout.log/launcher-stderr.log，没有 stdout/stderr 管道，因此不需要双流泵。stdin 为 NUL，关闭普通标准输入；pause/ask在EOF后的行为与所有交互等待是否解除仍未运行验证。GUI仍可显示，其前台Java进程退出后才返回原版退出码；cmd启动不等于Ghidra初始化成功。

GUI未传入headless -log/-scriptlog。应用日志仅有设置目录属性覆盖准备，不能据静态文本断言具体默认文件位置或实际生效；原版Java版本探测自身重定向到NUL，不宣称所有输出已被记录。没有文件监听、启动重试、超时终止、额外诊断、联网阻断或自动打开/导入。

主代理 ParseFile 仅读结果：语法错误0，唯一Start调用1，首条语句为门禁并throw，父进程环境赋值0；未执行AST、脚本或任何Java。此为静态检查，不是运行测试、功能验收或TDD结果。

原配置与上一阶段核对证据保持；8类目录未写入。产品源码、选定vendor及文档回读详见工程 .tools/official-read-investigation/ghidra-controlled-entry-verification-2026-11-18.json，范围非全系统审计。独立读稿结论见下节。

## 独立静态审查与最小修订

子代理01a1ead1-4727-74e2-8dfa-86183e98b870确认入口结构、字段类型/子进程环境、固定fg GUI调用、cmd引号及文件追加重定向通过静态审查；没有执行入口。审查指出只确认launch.properties属性，不足以确认同名JAVA_HOME_OVERRIDE环境变量支持。主代理删除该新增赋值，不继续查源码、联网或修改vendor；既有清单JAVA_HOME和PATH仍会先于bootstrap提供，但最终JDK选择不能列为已核验。

<NUL仅关闭标准输入，不保证ask在EOF后不会循环或所有交互都解除。README已前置最新入口阶段，原“无入口”段落明确标为历史并保留，不作为当前文件清单。此审查及修订不构成运行授权；停止在入口准备。
