# Ghidra运行隔离可行性核查（2026-11-18）

## 结论与许可边界

本轮只读核查现有入口、五个本机已知路径及微软官方隔离文档。没有执行入口、Java/Ghidra或版本命令，没有安装、启用可选功能、改防火墙/ACL/系统设置，没有读取官方安装DLL或做宿主测试。仅本报告、工程内JSON及根README/AGENTS交接说明有显式写入。

**尚未确认当前存在可直接运行、同时满足指定工程外禁写与目标程序断网的隔离环境。** 此结论是本轮限定核查的缺口，不是证明所有隔离方案都不可行。不把目录配置、普通子进程、现有Codex环境声明或防火墙单独当作完整写入隔离。保持入口未执行，不自动进入首次启动。

## 本地只读观察

- C:/Windows/System32/WindowsSandbox.exe、WindowsSandboxClient.exe、vmconnect.exe及WindowsPowerShell/v1.0/Modules/Hyper-V四个指定路径未找到。
- C:/Windows/System32/WindowsPowerShell/v1.0/Modules/NetSecurity目录存在；未导入模块、读取当前防火墙规则或确认拦截状态。
- 只做Test-Path及文件/目录存在性独立回读；未查Windows版本/授权、可选功能状态、虚拟化硬件、服务/驱动或全机软件库存。路径缺失不证明系统不支持、功能无法启用或别处没有工具。
- 现有start-controlled.ps1只有ProcessStartInfo环境和固定普通子进程调用，没有创建AppContainer安全token、授予资源ACL或配置网络阻断。未执行入口。
- 本任务环境声明workspace-write且列有C盘可写目录/临时目录；仅引用提供的上下文，不修改Codex设置、不据此保证未来Ghidra只有D盘写权限。

## 路线对照：已核事实与推断

### Windows Sandbox

微软说明其采用虚拟化内核隔离，支持.wsb中的Networking=Disable及明确映射目录的读写权限；联网默认开启。映射目录允许写时，改动会保留到宿主。见[配置说明](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file)及[概述](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/)。

[架构说明](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-architecture)描述宿主Windows基础上生成动态系统镜像，并占用磁盘存储。**据此与本轮范围推断：**只配置D盘映射，不能证明底层沙箱镜像/状态及系统活动也只写工程。未确认本机可用，也未核底层存储路径；不安装、生成或运行.wsb配置。

### AppContainer

微软说明其通过进程token与资源访问授权实施文件、注册表和网络隔离；未打包应用需要AppContainer profile/API及资源授权，状态写到独立虚拟注册表/应用数据目录。见[隔离机制](https://learn.microsoft.com/en-us/windows/win32/secauthz/appcontainer-isolation)和[传统应用接入](https://learn.microsoft.com/en-us/windows/win32/secauthz/appcontainer-for-legacy-applications-)。

**据此推断：**改变TEMP/user.home/APPDATA等环境不是该强制边界。现有入口没有实现上述机制；建立profile、ACL/安全启动及状态路径方案属于额外配置/开发，不在本轮许可内。未核Ghidra/Java兼容性，不能称即开即用，也不能把隔离状态位置默认为工程D盘。

### 按程序防火墙

[New-NetFirewallRule说明](https://learn.microsoft.com/en-us/powershell/module/netsecurity/new-netfirewallrule?view=windowsserver2025-ps)支持按程序路径/方向匹配并阻断流量；创建规则会改目标策略。**据此推断：**它不阻止文件/注册表写入，且只阻断启动器不等于阻断各个子程序。模块目录存在不是规则已经配置或运行隔离已成立。没有调用任何防火墙修改命令。

[微软防火墙日志说明](https://learn.microsoft.com/en-us/windows/security/threat-protection/windows-firewall/configure-the-windows-firewall-log)说明日志由服务写入，启用后默认位置位于windir/system32/logfiles/firewall。因此应用权限与系统服务自身写入须区分；本轮不查询或修改日志开关，不断言本机正在写该日志，不宣称全宿主零C盘写入。

## 停止条件与后续

继续坚持现有工程外禁写约束，则当前保持不启动。进一步建立隔离环境可能涉及系统组件/profile/ACL/策略或不同运行环境，必须先由用户选择并另行授权，不能从“只读核查”推出安装、改系统或首次运行许可。没有选择并实施新路线；不重复研究旧失败的IL/PDB/XBF方法、不复查Procmon。

## 审查与文件核对

子代理01a1ed89-c26b-7cd3-8454-2b436075a593仅核四个微软页面，未写文件或核查宿主；主代理核Windows Sandbox资料并回读传统AppContainer/防火墙文档整合证据。搜索接口首调用HTTP404，改用已有另一只读搜索接口成功；不是安全拒绝，没有下载/运行替代程序。

入口、isolation.json、34产品源码、6个既有选定vendor文件与两份旧核对证据均按本轮前后哈希检查；精确结果见.tools/official-read-investigation/ghidra-isolation-feasibility-verification-2026-11-18.json。三个Unavailable/null与124产品测试未运行保持。此为资料和已列文件核对，不是功能/硬件或全系统零写入审计。
