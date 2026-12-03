# 原生 UI 静态工具资料核查（2026-11-18）

本报告只整理公开能力资料。Ghidra 来源由主代理直接取得；IDA 沿用本侧研究，本次不再联网。未读官方 DLL、运行分析器或验证宿主环境。结论：**Ghidra 是首选候选，不是已恢复 handler、C# 或官方同步。**

## 一、事实层：来源实际说明什么

- [Ghidra README](https://github.com/NationalSecurityAgency/ghidra/blob/master/README.md)：提供 Windows 等平台的静态反汇编、反编译；当前 master 要求 JDK 25 64bit，这是开发分支文档，不是本项目已选发布版本或本机 JDK 核验。
- [官方入门指南](https://ghidra.re/ghidra_docs/GhidraClass/Beginner/Introduction_to_Ghidra_Student_Guide.html)：支持 PE 导入、Non-Shared 本地项目；Auto-Analysis 可创建函数和交叉引用，提供 XREF 与 References → Show References To。反编译经过 Assembly → PCode → C，并非逐指令一一对应，类型修改会影响输出。
- [x86.ldefs](https://github.com/NationalSecurityAgency/ghidra/blob/master/Ghidra/Processors/x86/data/languages/x86.ldefs)：blob `187864fd943334c683f3a768753a8ce5b8787b13` 声明 Intel/AMD 64bit、`x86:LE:64:default` 与 VisualStudio spec；不证明目标由该编译器生成。
- [ia.sinc](https://github.com/NationalSecurityAgency/ghidra/blob/master/Ghidra/Processors/x86/data/languages/ia.sinc)：blob `1de6989418b7d68330fa734db43ce09c0b5ce77c`，约 L1023 的 RIP/EIP-relative 注释和 `pcRelSimm32` 使用 `addr=inst_next+simm32`；L1070–1210 的 addr64、mod0/r_m5 使用该构造。这是公开指令建模，不是目标引用发现。
- [GettingStarted](https://github.com/NationalSecurityAgency/ghidra/blob/master/GhidraDocs/GettingStarted.md)：解压分发、非传统 installer；不等于零工程外写入，临时及缓存默认可能在安装目录外。[launch.properties](https://github.com/NationalSecurityAgency/ghidra/blob/master/Ghidra/RuntimeScripts/support/launch.properties) 提供 `application.settingsdir`、`application.cachedir`、`application.tempdir`、`java.io.tmpdir` 的绝对路径覆盖；Windows 默认涉及 APPDATA/LOCALAPPDATA/TEMP，通常在 C 盘。
- [IDA Free 产品页](https://hex-rays.com/ida-free)：支持 x86/x64、32/64 位应用、保存分析；反编译为 cloud only，限非商业用途。FAQ 不提供 IDAPython；C++ SDK 表格与 FAQ 不一致，不能认定可用。[云数据说明](https://hex-rays.com/faqs/which-information-does-ida-share-with-cloud-services) 称云反编译后不持久保存数据，但未列具体传输内容；不保存不等于不外传。

## 二、项目推断层：为什么优先考虑 Ghidra

旧证据目标为 GamingCenter3_Cross.dll：AMD64 PE、27214336 字节、无 CLR metadata。三名称位于 .rdata：OfficeCombox/GameCombox/TurboCombox 的 RVA 分别为 8437690/8437664/8437639。直接字面引用未命中不排除 RIP-relative 引用；Ghidra 的 PE/x64、交叉引用及相对寻址能力因此与调查方向相符。

这只支持把 Ghidra 列为首选候选。IDA Free 云反编译需要远端通信，不适合禁止厂商代码外传的纯离线反编译阶段；本地反汇编只能条件性保留，当前 Free 的 PE/文件限制及完全离线保证未核。无 metadata 不能据此断言特定编译器、.NET Native 或打包方式；C 风格反编译输出也不等于原始 C#。

三个名称只是数据定位点，不是事件入口；即使存在交叉引用，也须区分控件构造、名称查找与事件连接用途，不能把任意引用直接标成处理函数。通用 Connect/SelectionChanged 名称或相似反编译片段不能代替本目标的指令证据；未发现引用也不能证明控件未绑定。

## 三、未核层与未来范围

未选 Ghidra 发布版本，未核工程内工具/JDK是否已有；未导入目标、取得真实 xref、可靠 Connect 入口或 SelectionChanged handler。选择索引、保存通知及同步契约仍未知。部分引用发现可能需要更广分析，不能承诺选择性分析一定找到引用。

**未来拟议第一步仅只读核对**工程内已有工具/JDK及隔离参数，不授权下载或启动。启动前仍须按选定发布版本核对上述路径、Java 用户目录；禁联网、Non-Shared、不用调试器/PDB/外部库及云服务插件均是未来条件，本轮未配置，不保证全宿主零写入或完全无网络。

若后续另获运行批准，先禁广泛 Auto-Analysis，仅以三既有字符串 RVA 为起点看真实 xref 和指令；证据链不足就停。若需扩大分析，先请用户定范围；不盲扫 11/18/26，不复跑 IL/PDB/XBF，不把连接编号当 Profile 索引。

IDA 研究用了两次搜索、四个不同官方页面及已读页面内定位；第二次搜索为空，页面均成功。本侧未重试主代理报告的 web.run 代理 endpoint 404：它不是页面 404 或安全拒绝。Ghidra 访问记录由主代理维护，本侧不补造。

首选结论仅用于比较调查方向，不是采购、下载安装或扩大权限的建议；这些能力资料不能替代目标实测，也不能替代用户对运行和写入范围的再次许可。

本次仅写本报告，根 README/AGENTS 由主代理更新；产品三个 Unavailable/null、124 测试未运行、真实测算及官方双向同步未接入保持。Procmon 清理完成仅引用历史，不复查；无安装、产品测试、代理派生、提交推送或工程外显式写入。
