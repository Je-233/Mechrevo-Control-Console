# 三控件限定扫描结果与指定工具清理（2026-11-18）

## 结论与停止点

第三次手动运行完成限定扫描，结果为 `no_candidates_in_limited_scope`，不是分析失败。扫描 11825152 字节，candidates/verifiedXrefs/functions 均为 0，stopReasons 为空；此前主代理已核对日志中脚本执行与项目保存成功。零候选使脚本提前 return，**未进入 .pdata、函数反汇编或反编译**；pdataEntries=0 是未到达该阶段的值，不是 DLL 无异常表的证明。

未取得 handler、Profile 选择索引、保存通知或官方同步契约；零候选不能证明无引用/绑定。26/18/11 是旧 XBF 候选连接编号，不是选择索引。三个 Unavailable 适配器/null store 保持，真实测算与官方双向同步未接入，124 个产品测试未运行。

## 范围与证据

仅扫描已初始化可执行块内、指向 OfficeCombox/GameCombox/TurboCombox 精确 ASCII 起点的七字节 `REX.W + LEA/MOV + mod00/rm101 + disp32` 模式；不覆盖全部 RIP 编码、间接引用、跨块模式或其他表示。不扩大扫描、不猜扫编号、不做整 DLL 自动分析或其他函数反编译。

证据均在工程 `.tools/official-read-investigation/ghidra-ui-xrefs-2026-11-18/`：
- `results/attempt-3/results.json`：实际结果；`manual-run-3-verification.json`：主代理此前结果/日志核对。其“cleanup not started”等仅是清理前历史快照，不改旧记录。
- `manual-cleanup-final-verification.json`：主代理 fresh 文件核对；文档作者已读取该核对记录；主代理完成文档独立回读后在当前 JSON 中记录本轮文档哈希与 DocumentsReviewPending=false。文档作者未再查宿主或重 hash 产品。

## 手动执行与独立文件核对来源

用户报告正常退出 GUI、手动精确名 CIM 查询无输出，并手动执行已核固定哈希 `cleanup-plan.json` 的 14 项删除，输出“指定工具清理完成”。计划 SHA256 为 D9BE05CCA387EF82E799CBB0E6EB77F48A84AA0852DBF695A21775B0776F641D。

最终 JSON 记录主代理独立只读确认 14 个绝对目标均不存在，`Cleanup.NamedCleanupCompleted=true`；7 个保留文件 SHA 与清理前逐项一致。**进程退出来源仍仅为用户报告**：助手提升查询因审批服务 403/额度不足未执行，没有助手 fresh 进程/GUI 核对。本轮文档编辑者不删除、不运行入口、不重新核查这些目标。

用户提示符为 `C:\Windows\System32`，但删除命令使用限定的绝对目标；提示符工作目录不是删除目标，不能解释为删除了 C 盘。结论仅为指定工具清理完成，不是全宿主无 C 盘写入、强制断网或系统残留全清的审计。

## 删除与保留清单概括

**14 个已删除目标**（以最终 JSON 的绝对路径清单为准）：
- 工程外英文临时副本 `D:\Tools\Codex\ghidra-runtime-2026-11-18`（此前专项授权创建，用户本次手动删除）。
- 工程 `.tools/ghidra-12.2-preparation-2026-11-18/` 的 expanded/ 与目录根 ghidra_12.2_PUBLIC_20261016.zip；ZIP 不在 downloads 子目录。
- 工程 `.tools/ghidra-java-2026-11-18/` 的 extracted/、downloads/、tmp/、cache/。
- 工程 `.tools/ghidra-session-config-2026-11-18/` 的 settings/、cache/、tmp/、java-home/、appdata/、localappdata/。
- 本次分析 session 的 inputs/ 临时 DLL 副本。

**保留**：第三次 results.json、headless/stdout/stderr/script 四份日志、scripts/UiNameXrefs.java、run-existing-project.ps1 共 7 文件，最终 JSON 核对其 SHA 与 manual-run-3-verification.json 一致；其他必要来源/运行证据、历史脚本与文档也保留。工程 `ghidra-projects/ui-name-xrefs-2026-11-18/` 的 UiNameXrefs.gpr 文件和 UiNameXrefs.rep 目录存在仅属元数据核对，不宣称数据库完整性或数据库字节稳定。

isolation.json 原字节 SHA256 仍为 6B03DB177C6654B754313034FA33B0026567B5871092B06A7AEE6E5DF5A4A3F8；Applied=false 仅历史准备快照，不证明从未运行或已实现隔离。本轮不改旧 snapshot JSON/hash、分析源码/入口或 vendor。

## 文档收尾边界

**现工具已退役，保留入口不能运行；本轮不重建缓存、不重新下载或重试/重跑。** inputs 已删除，不建议现在运行依赖输入的静态 tests；旧 README/调用说明原字节保留并标注历史，不能作为当前工具/输入存在或新授权的依据。分析项目保留不等于运行环境仍可用。

本轮只编辑指定 8 份 README/AGENTS 并新建本报告；不运行 Java/Ghidra/产品、宿主或产品测试、进程查询、网络或清理，不提交推送、不建工作树。最终 JSON 由主代理维护，不在文档写集。`DocumentsReviewPending=false`：**主代理已独立回读本轮 9 份文档并核对内容与文件哈希**；仅文档/证据收尾完成，不是映射、产品测试、数据库完整性或全宿主清理验收。
