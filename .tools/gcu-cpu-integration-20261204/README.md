# 后台功耗接入CPU诊断的离线交付

后续更新：07a35393已由[离线调查](../gcu-orphan-history-20261204/result-report.md)确认是测试输出误入results；用户批准的18文件完整迁档已执行，原字节/标签保持，现有纯文件历史检查exit0、allowed=true。见[迁档记录](../gcu-orphan-history-20261204/archive-execution/README.md)。新包仍未启动，下文保留本实现阶段当时的阻止状态及原证据。

2026-12-04：离线实现、定向验证、四项审查修复和限定独立复审已完成。独立CPU包仅prepared；旧07a35393孤立field记录缺包，实际历史检查仍阻止新写入。本轮没有服务、设备、GUI/UAC或CPU/GPU负载操作，没有提交推送。

最终结论见[result-report.md](result-report.md)，机器可读汇总见[verification-final.json](verification-final.json)。工作根为当前D盘工程，main保持bc43e23；before/与before.json保留166份改前快照，旧.build/rr及历史原件保留。

## 验证结果

| 项目 | 最终结果与证据 |
| --- | --- |
| C#精确离线用例 | 133个不同名称按最后结果全部通过；7批结果和逐项日志在verification-final.json。修复批次34项曾有2失败，最后6项定向复跑覆盖并修复，原失败日志保留。 |
| PowerShell | 17套186/186，AST通过；[统一记录](../gcu-pl1-control/evidence/verify-e7e16848f25249acbc67a76effd8d108/verification.json)。 |
| PS→C#互通 | [3/3](interop-8357456087ba49f6bac1bf1a15593fe3/verification.json)：取消后清理/恢复、排除旧PL1消息、完整成功非空manifest；全部为合成数据和模拟边界。 |
| Release构建 | [Tests](Build-20261204-095049922/result.json)、[CPU](Build-20261204-095056857/result.json)、[App](Build-20261204-095101023/result.json)均0警告/0错误；产物.build/gci、环境.build/gcie。 |
| 独立审查 | [review-fixes-final.md](review-fixes-final.md)：R1完整依赖、R2父端关联、R3清单互通、R4旧PL1队列均Addressed，无剩余重要阻断。 |
| 准备包 | 6eba6d12-7037-4f37-b131-64d72b4d8ccc，5,587项输入摘要匹配、无launch；[核验](prepared-package-verification.json)。 |
| 实际历史 | [纯读CLI输出](history-cli-final.json)为allowed=false，仅旧07a35393缺已启动固定包；不能直接忽略。 |

## 文件与入口

- Verify.ps1/Build.props：工程内离线构建、精确测试包装；C#测试必须带明确Cases，禁止无过滤运行测试程序。
- Verify-Interop.ps1：独立workspace内的跨语言模拟；不访问真实服务或设备。
- task-*-report.md、fix-R1-R2.md、review-*.md、progress.md：实施、修复、审查与时序；早期报告描述当时状态，最终口径以本页/最终报告为准。
- before/、implementation-review.patch、final-file-manifest.json、protection-final.json：改前副本、已有文件差异、当前源码/文档摘要和旧文件保护核对。
- prepared-package-audit-summary.json：从实际package.json及摘要复核生成的审计摘要。prepared-package.json是0字节stdout捕获，不作为准备结果；原文件保留，未为补日志重跑Prepare。

## 当前限制与下一步

[current-history-block.md](current-history-block.md)记录07a35393来源待查。即使身份含synthetic-instance，也不能仅凭字符串改变来源或跳过检查；原件不删除、移动或重标。当前不执行RunPrepared。

[候选现场范围](../../docs/gcu-cpu-diagnostic-scope-2026-12-04.md)仅供审阅：真实长连接、完整七轮、真实取消/清理及服务C盘保存仍未验证，既往无负载许可不继承。下一步先离线查清07a35393的创建来源并形成可审阅处理方案。
