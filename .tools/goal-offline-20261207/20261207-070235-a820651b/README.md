# 无人值守离线 Goal 交付入口

运行编号：20261207-070235-a820651b。执行工程根Plan.md的T0–T8；现场模式对照搁置，允许分组本地commit，不自动push。

本轮Tests离线Restore/Release Build成功，0警告/0错误，24个精确fake/纯文件用例通过；71份既有PS脚本仅做AST解析、零错误，没有执行PS测试或业务入口。没有产品/测试源码修复，没有额外App/Host/CPU构建、Prepare或硬件操作。

根README/AGENTS完整旧字节归档到docs/history/20261207-070235-a820651b/，新增docs/project-map.md和精确Git规则，固定输入/现场原件及旧构建保持原位。Git分为测量链路及测试、历史设计/范围、导航与Goal入口三组；实际提交哈希和剩余项以本机commits.json、git-summary.md为准。

本目录仅README.md、Verify.ps1、Build.props纳Git，其他为本机资料：

- progress.md：T0–T8进度和决定，按已有步骤续接。
- issues.md、provider-retries.jsonl：未解决事项和供应商重试；本次没有供应商错误。
- feature-status.md、pointer-check.json、t1-evidence.json：一个侧项代理提供的功能/历史证据和三个固定包引用核对，主代理已复核。
- test-verification.json、logs/：本轮实际验证输出。
- file-organization.json/md：归档、精简、新增和保留原位清单。
- before/、protected-before.json、protection-final.json：改前字节及限定保护核验；不声称全工程旧缓存全部重哈希。
- commit-plan.md、commit-batches.json、commits.json、git-summary.md：分组、本地提交与手动push前提。
- verification.json、result-report.md：最终交付检查和中文总报告。

本目录的Verify/Build.props属于本次隔离入口，不覆盖旧g60等固定部署。后续新运行需按Plan复制并调整新编号、根解析和进程环境，不能直接复跑此目录覆盖日志。编译通过不代表硬件或完整共同测量验收。
