## 最新状态：首次 GUI 启动成功，暂无活动项目（2026-11-18）
- 用户本轮报告“已经点了我同意”；主代理 fresh CUA 见主窗口 920598（Ghidra: NO ACTIVE PROJECT）及 Help 窗口 396406。
- 主代理在 fresh AX 点 Tip of the Day 关闭按钮 11 后，提示消失；截图可见项目管理界面、NO ACTIVE PROJECT、Running Tools INACTIVE 和 Ghidra startup complete；此前捕获前景 ChatGPT 的截图不作验收。
- 主代理 fresh stdout 确认 Class search complete、User Je started Ghidra、Ghidra startup complete 及工程内 settings/temp/cache 目录；不记录毫秒数字，不从 SSL 初始化或 CA 加载推断已联网/已断网。
- 仅确认首次 GUI 启动成功，非目标分析、隔离或硬件验收；未重启工具、建项目、导入或执行 DLL、测试或清理，工具保持运行供下一阶段；目标导入/限定分析须明确范围许可，用完删除本次工具、临时副本/运行数据，保留成果、证据和源码。
- 新证据由主代理维护于 .tools/official-read-investigation/ghidra-gui-ready-2026-11-18.json，本侧不改该 JSON；以下旧正文原字节保留为历史，旧等待协议状态不再代表当前状态。

# 本轮最终停止点：等待用户手动确认 Ghidra 首次使用协议（2026-11-18）

**线程快照表明正在等待首次使用协议，不是新的日志解析错误。协议尚未由用户确认，主界面未初始化；Java/执行会话 91452 保持运行，未建项目、未导入分析，清理未完成。DocReviewPending=false，主代理已独立回读最新段及关联证据；仅表示文档核对，不是协议/GUI/分析/清理验收。**

## 一次获准线程采样及限定回读

按主代理交接，已经获专项提升审批，对唯一工程 Java PID 10436 用工程 jcmd 仅做一次 Thread.print，退出码为 0。快照保存为 .tools/official-read-investigation/ghidra-ascii-thread-snapshot-2026-11-18.txt；本侧只读回读其中相关线程帧，没有运行 jcmd、重新采样或查询宿主进程。

快照第 120～122 行为 GhidraApplicationConfiguration.showUserAgreement/initializeApplication 的初始化路径；AWT-EventQueue-0 为 WAITING，相关栈第 176 行为 DockingDialog.setVisible，第 184 行为 GhidraApplicationConfiguration.lambda$showUserAgreement$0。结合该协议显示调用路径，当前停止点是等待首次使用协议交互，不是新的 generic.log4j.xml/中文 jar URI 解析错误。

此前第4次从真实 ASCII Generic.jar 加载 generic.log4j.xml，工程 settings 初始化与 Loading user preferences 日志的进展保持；这些仍不等同于主界面初始化或启动成功。线程采样退出 0 也只说明本次诊断命令完成，不是应用或硬件测试。

## CUA 限制及用户下一步

主代理 CUA 目前仅能观察父窗口 789522，返回 disabled pane，截图 out-of-monitor，Raise 失效；无法读取或点击首次协议，未取得可用主界面证明。不能依据父窗口状态盲按键盘同意，不改偏好或协议标记绕过，不代用户接受协议。

**需要用户在已打开的 Ghidra User Agreement 中自行查看协议并手动点击 I Agree，然后回报实际结果。** 本报告不预写已同意或初始化成功；若用户无法找到该协议，也不能由助手据此推导同意，应回报可见情况。

用户不必重启或重新下载，也不要求重开工具、再做一次采样或导入目标。主代理本轮停止在等待用户手动交互；Java/执行会话 91452 保持运行，不把本轮调查停止写成进程退出或工具清理完成。本侧不点击界面、不终止进程、不修改偏好，也不自动接续分析。

## 未开展与清理状态

主界面尚未初始化；未创建项目、未导入目标或执行官方 DLL、未开展目标分析，未运行产品代码、124 产品测试或硬件操作，未提交或推送。协议确认后的实际界面结果必须等用户回报，不能从本次协议等待栈自动推断成功。

**清理未完成。** 用户用后清理本次工具、真实 ASCII 临时副本/运行数据，并保留工程结果、证据和源码的边界不变。Java 仍运行，本侧不提前清理或退出；旧失败 PID 终止及 X: 撤销不能代替最终清理验收。仍没有全宿主零 C 盘写入或强制断网保证。

真实运行根仍为 D:\Tools\Codex\ghidra-runtime-2026-11-18，内部直接包含 support；本侧没有访问或写入该工程外副本。此处只是保持已获准运行的交接状态，不扩大系统操作、复制、分析或清理权限。

## 文档交接与证据维护

- docs/ghidra-first-launch-2026-11-18.md：当前停止点、用户手动协议步骤与完整历史。
- .tools/official-read-investigation/ghidra-ascii-thread-snapshot-2026-11-18.txt：主代理唯一工程 Java 的一次获准 Thread.print 结果，本侧仅回读相关帧。
- .tools/official-read-investigation/：主代理后续追加结果 JSON 的位置；本侧不虚构新结果文件名或预写成功字段。
- .tools/ghidra-session-config-2026-11-18/：入口、配置及运行日志/设置；三个工具 README 与结果 JSON 由主代理另外同步，不在本侧写集内。
- 本侧仍只改根 README.md、根 AGENTS.md 与本报告；本次前置新段，全部原字节历史保留，无新运行、测试、联网、宿主查询、项目创建或清理。

DocReviewPending=true 保持直到主代理独立回读后修改为 false；false 仅代表文档/证据收尾，不代表用户已接受协议、主界面完成初始化、分析或清理验收。本侧本次文档回读不代替主代理独立回读，也不擅自改该标记。

以下为完整原字节历史。此前“界面阻塞继续排查/原因待核”属于对应阶段；当前最终停止点为等待用户手动确认首次使用协议，Java 保留运行，主界面和清理仍未验收。

# 最新补充：中文日志初始化故障已解除，GUI 可用仍待核（2026-11-18）

**第4次日志初始化的中文路径故障已解除；尚不能确认主界面可用，不写启动成功。主代理仍在排查界面阻塞，当前阶段不结束；未建项目、未导入目标，清理未完成。最新内容待主代理回读，DocReviewPending=true。**

## 本次已报告的限定进展

按用户本轮提供的主代理实际交接，第4次日志成功从真实 ASCII 运行副本的 Generic.jar 加载 generic.log4j.xml。工程内 .tools/ghidra-session-config-2026-11-18/settings/ 下 application.log、preferences、script.log 已创建；stdout 出现 INFO Loading user preferences，以及两条 FileChooser.homeFolderIcon WARN。

据此记录：此前中文路径引起的日志初始化故障在本次观察中已解除。该结论仅限所见日志配置加载及设置/日志初始化进展，不是 Ghidra 全部初始化完成、GUI 可用、分析能力或产品验收。两个 WARN 只是当前日志事实，不能据此认定界面阻塞根因，也不能推断功能已经可用。

本侧仅整理交接，不读取这些新日志、检查文件存在性或执行 Java/工具；此前第4次副本/旧会话收尾证据不能自动作为本轮新日志/UI 事实的独立验证。新实际结果仍待主代理证据回读，不虚构新文件名、退出码或截图内容。

## GUI 观察边界与继续排查状态

主代理观察到新窗口 789522，但 CUA 返回 disabled pane，截图 outside captured monitor；fresh AX 虽提供 Raise，实际调用后返回 no cached secondary actions。窗口存在及 Raise 动作列出均不能证明激活成功、截图可用或可操作的主界面已取得。

因此当前准确状态为：**中文日志初始化故障已解除，GUI 可用仍待核。** 不把此前窗口 1180890 的观察套到新窗口，也不把新窗口存在、日志 INFO 或配置加载成功写成启动成功。

主代理正在继续排查界面阻塞，暂不结束当前阶段。本侧不代操作窗口、不增加排查方法、不重试启动或查询会话；后续 UI 实际结果由用户另行交接。

## 未开展与清理边界

未创建项目、未导入目标、未执行官方 DLL 或开展目标分析，未运行产品代码、124 产品测试或硬件操作，未提交推送。此次不是这些事项的测试或验收。

清理未完成。日志初始化恢复不意味着工具使用已经结束，不触发本侧提前退出、终止或清理；用户用后清理本次工具、真实临时副本/运行数据并保留工程结果、证据与源码的边界不变。没有全宿主零 C 盘写入或强制断网保证，最终运行与清理结果仍需主代理独立报告。

本侧写集仍仅根 README.md、根 AGENTS.md 与本报告；此补充前置于全部原文之前，旧字节完整保留。关键运行数据位置为工程 .tools/ghidra-session-config-2026-11-18/settings/，代码、配置与证据不在本侧写集内。

以下为完整原字节历史。旧“中文 URI 问题是否解决尚待核”等仅描述此前阶段；本次只收窄到日志初始化故障已解除，不覆盖 GUI 待核或清理未完成的边界。

# 最新补充：第4次授权启动进行中（2026-11-18）

**真实 ASCII 副本已经复制并核对，第4次启动已经发起；主界面尚待核，不能宣称初始化成功。未创建项目、未导入目标，清理未完成。最新段及后续 UI 结果待主代理回读，DocReviewPending=true。**

## 已核证据与来源边界

本侧只读回读主代理 .tools/official-read-investigation/ghidra-ascii-launch-2026-11-18.json。该文件 RecordedUtc 为 2026-11-18T08:11:02.2260087Z，Attempt=4，记录以下限定事实：

- RuntimeDirectory 为 D:\Tools\Codex\ghidra-runtime-2026-11-18；实际根内部直接包含 support，不带 ghidra_12.2_PUBLIC 子目录。此前交接中的子目录路径不再作为当前实际副本位置。
- FilesVerified=5324，AllCopiedFileSHA256Matched=true；复制核对时这些文件逐项 SHA256 与工程内原 vendor 一致。该结果不是运行兼容性、安全性、复制后全部运行期文件状态或主界面验收。
- PreviousFailedJavaPid=10156、PreviousFailedJavaExited=true；Runner42102ExitCode=-1、Runner6457ExitCode=1；XAliasAbsent=true。
- StaticLauncherChecksPassed=true；ProjectCreated=false、TargetImported=false、CleanupCompleted=false。
- NetworkBlocked=false、NoCDriveWritesGuaranteed=false，不提供全宿主零 C 盘写入或强制断网保证。

明确审批、PID 路径精确匹配、X: fresh 提升核对、入口实际指向以及执行会话 91452 持续状态按用户本轮的主代理交接记录；本侧不查询宿主、不执行工具、不重做哈希或启动验证。JSON 未包含会话 91452 的持续状态或可用 UI 证明，不将转述扩写成该 JSON 已核字段。

## 失败会话收尾与实际副本路径修正

主代理在明确审批后，精确匹配工程内 JDK 路径，仅终止失败 Java PID 10156。旧执行会话 42102 已退出 -1、6457 已退出 1，并通过 fresh 提升核对确认 X: 已撤销。上述退出码属于对应旧执行会话，不作为第4次 Ghidra 的退出码；已撤销 X: 和已退出指定失败 PID 也不证明全部进程或运行残留清理完成。

真实 ASCII 临时运行副本的实际根为 D:\Tools\Codex\ghidra-runtime-2026-11-18，启动文件为 D:\Tools\Codex\ghidra-runtime-2026-11-18\support\launch.bat；没有 ghidra_12.2_PUBLIC 子目录层。主代理复制核对 5324 文件逐项 SHA256 与工程 vendor 一致，入口已经改为该 support\launch.bat，静态回归通过。本侧不修改入口、配置、工具/vendor、静态回归脚本或证据文件；静态回归并非本侧运行，也不是产品或硬件测试。

## 第4次启动状态与尚未完成事项

经明确的第4次启动审批，主代理已经启动；按当前交接，执行会话 91452 持续，主界面仍待核。不得从执行会话持续、文件复制成功或静态回归通过推断初始化成功、可用主界面、中文 jar URI 问题已解决或可以开始分析。

目前未创建项目、未导入目标，未执行官方 DLL、目标分析、产品代码、124 产品测试或硬件操作，未提交推送。后续 UI 结果由用户另行交接，本侧不打开窗口或代操作。

清理仍未完成。用户用后清理对象为本次工具、真实临时副本及运行数据，保留工程结果、证据和源码；不能把指定 PID 终止或 X: 撤销当成全部清理完成。外部副本与必要系统操作仍由主代理在专项授权内处理，本侧不访问该副本做核查或清理，也不放宽工程外禁写约束。无全宿主零 C 盘写入或强制断网保证。

## 当前目录与文档写集

- docs/ghidra-first-launch-2026-11-18.md：本次补充及完整历史，最新内容待主代理回读。
- .tools/ghidra-session-config-2026-11-18/：主代理入口、配置、静态回归及运行日志；入口当前使用真实 ASCII 根下 support\launch.bat。
- .tools/official-read-investigation/ghidra-ascii-launch-2026-11-18.json：已回读的主代理第4次副本/旧会话收尾/静态检查证据，本侧不改。
- D:\Tools\Codex\ghidra-runtime-2026-11-18：工程外临时运行根，由主代理专项授权处理，不是本侧写集。
- 本侧写集仍仅根 README.md、根 AGENTS.md 及本报告；此次仅前置新段，原文全部原字节保留，不新增研究或证据文件。

以下为此前阶段报告的完整原字节历史。“副本未审批/未创建”、ghidra_12.2_PUBLIC 子目录、入口拟修改、X: 待核和“未初始化成功”等只描述当时阶段；当前以以上实际进展为准，主界面及最终清理仍待核。

# Ghidra 首次实际启动阶段报告（2026-11-18）

## 当前结论与来源

**已实际尝试启动，不等于已成功使用。当前未取得可用主界面证明，未初始化成功，清理未完成。最新实际结果及本报告待主代理回读，DocReviewPending=true。**

工程仍是配合官方控制台使用的独立性能测算伴随插件；三个 Unavailable 适配器/null store 不变，真实测算和官方双向同步未接入。此次仅排查 Ghidra 工具启动，不是产品、目标分析或硬件验收。

本报告按用户本轮提供的主代理事实交接整理。新增运行审批、窗口、Java 日志、终止及第三次尝试由主代理交接，本侧不重复采集或执行。前一轮本侧只读核对过入口、原版 launch.bat 重解析语句及首次 16 字节错误日志；静态回归红→绿为主代理报告，本侧未运行回归脚本。主代理新证据文件尚待提供，不虚构文件名、退出码、哈希或清理结果，交接事实不冒充本侧独立实测。

## 授权与限制

- 用户明确要求实际执行工具并在用后清理。首次运行经过 require_escalated 审批，主代理已明确说明可能存在必要 C 盘/系统写入，以及网络没有强制阻断。
- 上述是本次工具运行的专项许可，不是允许任意宿主改动，更不是全宿主零 C 盘写入或断网保证；本侧文档任务仍只写指定三个工程内文件。
- 本侧不运行入口、cmd/Java/Ghidra、版本命令、测试或其它分析工具，不联网，不读官方安装 DLL，不查询进程、服务、注册表或硬件。
- 项目创建、目标导入/分析及额外系统或工程外操作不能从已经尝试启动自动推导；ASCII 临时副本当前仅处于准备申请阶段，不预写批准、复制或启动成功。

## 尝试经过

### 第一次：cmd 语法失败，尚未证明 Java 启动

主代理首次入口退出码为 1。配置目录 logs/launcher-stderr.log 为 GBK 16 字节“此时不应有 <。”，launcher-stdout.log 为 0 字节；首次失败记录保留。

旧入口将 <NUL、1>> 和 2>> 放进 cmd Arguments。原版 support/launch.bat 第 46 行使用 for /f 重新解析 cmdcmdline，嵌套引号可能使 < 暴露为批处理语法；这是与现有错误一致的合理根因判断，不是本侧重跑复现或证明全部启动问题仅有这一项。

主代理仅修复受控入口的关键转发路径：移除命令字串重定向，使用 ProcessStartInfo 的 RedirectStandardInput/Output/Error；启动后关闭 stdin；在 WaitForExit 前启动两个 BaseStream.CopyToAsync，分别写入工程内 Append/FileShare.Read、bufferSize=1 的 FileStream；正常退出后等待复制完成，再在 finally 释放日志流及 Process。该修复不强杀、不改 vendor，也不覆盖旧日志。异常写入时的全部排空和实时可见性并未由本侧运行验证。

静态回归旧稿因“cmdcmdline must not contain shell redirection”失败、修改后通过；两次回归均未启动进程。红→绿仅说明限定静态断言，不是 Ghidra、产品代码或硬件测试通过。

### 第二次：Java 已启动，中文 jar URI 错误，主界面未证实可用

主代理实际启动 Java。CUA 观察到 Ghidra 窗口 1180890，但 AX 返回 pane disabled，截图返回 outside monitor；窗口存在不能证明可用主界面或初始化完成。

Java 日志出现 generic.log4j.xml 的 XInclude 错误“Opaque part invalid character: 机”。交接中的资源 URI 为 jar:file:/D:/Tools/Codex/Codex%20Project/机械革命控制台-增强版/性能测算-模块/.../Generic.jar。空格的 %20 编码不等于实际资源路径已成为 ASCII；本轮不进一步调研或据此宣称已完成全面根因验证。

定向正常 Alt+F4 未退出，AX 关闭按钮因 geometry unavailable 不可操作。经明确审批，主代理仅终止本次路径匹配的 Java PID 21964；没有授权本侧执行终止，也不能把这一 PID 的终止等同于全部工具进程、映射或残留清理完成。

### 第三次：临时 X: 映射未解决，仍未初始化成功

主代理通过临时 X: 映射工程再次启动，日志仍出现相同中文 jar URI 错误，未初始化成功。运行器约定在退出后的 finally 撤销本次映射；第三次最终退出、映射撤销及其它运行残留状态待主代理证据回读，本报告不预写完成。

### 拟议真实 ASCII 副本：尚未确认复制或启动

主代理准备申请真实临时运行副本：D:\Tools\Codex\ghidra-runtime-2026-11-18\ghidra_12.2_PUBLIC。该路径位于当前工程之外，必须按主代理后续明确审批处理；本侧不创建目录、复制文件或启动。

按当前交接，入口需要临时 X: 路径；主代理拟在批准后改用真实 ASCII 副本启动，并保留配置及工程内 tool/vendor 原文件。此处仅记计划，未回读新的入口状态，不表示副本已存在、复制成功、入口已改完或启动成功。

## 用后清理与保留边界

**当前清理未完成。** 用户要求清理的是本次使用的工具、临时运行副本及运行数据，同时保留工程结果、证据和源码。当前排障期间保留配置/vendor 原文件，不改 vendor；不能把“原文件未改”混同为“工具无需清理”或“清理已完成”。

主代理应以最终实际结果和明确范围报告本次进程退出、X: 映射撤销、临时副本/运行数据及必要系统残留的处理情况；本侧不枚举、清理或复查宿主。Process.Dispose/文件流关闭只释放包装和句柄，不是全部进程退出或残留清理证明；一次路径匹配 PID 的获准终止也不扩大为强杀其它进程。

不删除源码、结果或证据，不把工具 ZIP/vendor、日志、临时副本或系统残留的预期处理写成已完成。最终清理范围、保留文件和未处理项均待主代理回读，不作全宿主零写入审计结论。

## 本轮未开展的事项

- 未创建分析项目、导入或执行官方 DLL，未开展目标静态分析。
- 未运行产品代码、124 产品测试或硬件操作；入口静态回归不是这些验证。
- 未提交或推送，不启动官方程序/服务或进行官方同步。
- 本侧未做任何新启动、测试、联网、宿主查询或清理；仅按交接编辑文档。

## 关键目录与交接状态

- docs/ghidra-first-launch-2026-11-18.md：本阶段报告，最新实际结果及内容待主代理回读。
- .tools/ghidra-session-config-2026-11-18/：受控入口、静态回归脚本、isolation.json 和工程内运行日志；本侧不改代码、配置或证据。
- .tools/ghidra-12.2-preparation-2026-11-18/ 与 .tools/ghidra-java-2026-11-18/：工程内原工具准备文件；本轮主代理交接 vendor 未改，本侧未做 fresh 全量哈希核验。
- .tools/official-read-investigation/：主代理后续运行/终止/清理证据交接位置；文件名及最终结果尚待提供，本侧不新增 JSON。
- 根 README.md/AGENTS.md：仅前置此阶段说明，旧正文原字节保留；历史“未启动/当前/下一步”不自动覆盖新状态或触发动作。

待用户提供最终实际结果后，仅在已指定三份文档范围内收窄修订；不新增研究路线，不预写成功。
