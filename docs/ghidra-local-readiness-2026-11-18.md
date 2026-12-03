# Ghidra 本地就绪与隔离条件（2026-11-18）

## 已有事实

本侧只回读上一轮工具报告及 verification JSON 的来源/事实，不重算哈希、不重复库存扫描。

已有记录说明：[GettingStarted](https://github.com/NationalSecurityAgency/ghidra/blob/master/GhidraDocs/GettingStarted.md) 的解压分发不等于工程外零写入；[master launch.properties](https://github.com/NationalSecurityAgency/ghidra/blob/master/Ghidra/RuntimeScripts/support/launch.properties) 提供 `application.settingsdir`、`application.cachedir`、`application.tempdir`、`java.io.tmpdir` 的绝对路径覆盖，Windows 默认涉及 APPDATA/LOCALAPPDATA/TEMP。Non-Shared 可建立本地项目；master README 列 JDK25 64bit，尚非选定发行版要求。

## 拟议隔离条件

四类目录都须明确落在本 D 盘工程内，不能沿用工程外默认位置。项目数据库及其附属文件、导入分析输出、日志也须指定工程内位置；Java 用户目录与其实际写入位置须按选定版本另核。这些是待满足条件，本轮未创建目录、生成配置或启动器，也不发明未读取的配置字段。

## 本地库存与未核事项

主代理本轮在工程内按文件/目录常见名称枚举1880个目录、9584个文件名，跳过 \.git，不跟随符号/重解析链接；候选0。筛选包括 ghidraRun/analyzeHeadless、java.exe/javac.exe、Ghidra或JDK常见目录名及zip/msi/exe/tar.gz包名。未发现可识别的本地Ghidra/Java启动环境，因而没有可核对版本、release文件或实际launch.properties。

这是目录名/文件名库存，不是可执行性或隔离测试；不覆盖非标准命名资源，也不代表工程外或全电脑没有安装。未执行java -version、工具、版本探测命令或安装包，未搜索工程外安装位置。

未核选定 Ghidra/JDK 版本、兼容性、发布版本覆盖参数及实际生效路径；未核项目/日志、Java/JVM 全部写入是否隔离。master 有参数不能证明发行版验证通过，更不能保证不写 C 盘或完全无网络。Non-Shared 也不等于禁联网；不用调试器/PDB、外部库及云服务插件仍是后续条件，未配置或运行验证。

本轮在工具环境缺口处停止。下一阶段须由用户另行许可工具版本及工程内路径准备；不自动下载、启动或扩大分析。Ghidra 仍仅为候选，未找到目标 xref/handler、原始 C# 或同步契约。

本侧仅写本报告；未联网、读官方 DLL/个人配置、运行程序、测试、派生或提交推送。三个 Unavailable/null、124 测试未运行保持；Procmon 清理完成仅引用历史，不复查。
