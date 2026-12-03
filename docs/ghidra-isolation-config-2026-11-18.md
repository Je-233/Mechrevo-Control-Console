# Ghidra12.2 隔离配置文档旁支（2026-11-18）

子代理本旁支仅核对工程内原版文档；已读根 README/AGENTS、Java 准备 README。该旁支未启动、联网、读取官方安装 DLL 或生成分析命令；主代理追加部分另核官方 Java25 公开文档。

## 已核事实

- Headless 文档第234–248行：`-scriptlog <path to script log file>`指定脚本日志，未指定时为用户目录的`script.log`；`-log <path to log file>`指定分析/其它非脚本处理日志，默认用户目录的`application.log`。文档未在这两段给出该用户目录的绝对路径，不可直接断言已落在工程内。
- 第53、239–243行限定：日志重定向仅在使用 Log4J 时有效；脚本日志仅接收内建打印方法，Python `print`写标准输出。因此两个日志参数不是全部输出或全部写入的隔离保证。
- 第89–125行：本地`project_location`是已有项目所在目录或新建项目的容纳目录；`project_name`是项目名，可选`folder_path`是项目内部文件夹，不是另一个宿主输出根目录。必须提供本地位置及项目名，或服务器仓库 URL；没有“默认保存到安装目录”的规则。
- GettingStarted 第91–96行说明临时/长期缓存默认使用安装目录外的标准系统目录；第373–378行提及项目`.rep`/`.gpr`及新版本默认沿用最近版本 profile。单纯工程内解压不能证明配置独立。

## 局限与待追加

两文档区分本地项目和共享服务器仓库，未承诺本地/Non-Shared 禁联网；Non-Shared 不等于无网络，也不保证其它组件、缓存或日志不越界。本轮未验证实际目录、配置生效或网络阻断。

主代理已追加独立配置清单，见下节（未应用）；本旁支不重复启动脚本、环境/路径清单，不改 vendor、根文档或 Java 证据，不派生或改系统配置。仅此短报告，不构成启动或目标分析许可。

## 原版来源（本地只读）

- [GettingStarted.md，第91–96、373–378行](D:/Tools/Codex/Codex%20Project/机械革命控制台-增强版/性能测算-模块/.tools/ghidra-12.2-preparation-2026-11-18/expanded/ghidra_12.2_PUBLIC/GettingStarted.md)
- [support/analyzeHeadlessREADME.md，第53、89–125、234–248行](D:/Tools/Codex/Codex%20Project/机械革命控制台-增强版/性能测算-模块/.tools/ghidra-12.2-preparation-2026-11-18/expanded/ghidra_12.2_PUBLIC/support/analyzeHeadlessREADME.md)
## 主代理追加：独立配置准备已完成，未应用

工程内.tools/ghidra-session-config-2026-11-18/isolation.json及8类空目录已创建：settings/cache/tmp/java-home/appdata/localappdata/projects/logs。JSON只保存参数和路径，不是脚本，官方工具不会自动读取；未修改vendor配置、持久环境或系统PATH，未启动任何程序。

主代理只读support/launch.bat，确认原版先执行Java探测与LaunchSupport，再读取launch.properties。未来调用方必须先提供工程内JAVA_HOME、进程PATH前缀、USERPROFILE/HOME、APPDATA/LOCALAPPDATA、TEMP/TMP及Java属性，不能直接双击原版入口。

[Java25启动器文档](https://docs.oracle.com/en/java/javase/25/docs/specs/man/java.html#using-the-jdk-java-options-launcher-environment-variable)确认JDK_JAVA_OPTIONS前置命令行参数并允许引号包裹空格；ErrorFile不可创建时Windows回退TMP/TEMP。清单已保存引号参数和工程内错误日志/临时路径，但这不是本机解析或隔离验证。没有开启额外诊断/性能选项。

清单尚未应用；原生注册表活动、继承Java选项优先级、全部系统写入/网络阻断及中文路径运行行为仍未验证。Non-Shared和日志参数均不构成这些保证。项目库/日志参数需未来调用方显式选择；stdout/stderr也须另行定向。当前只完成目录与配置数据准备，不包含启动流程接入、首次运行或官方DLL分析。
