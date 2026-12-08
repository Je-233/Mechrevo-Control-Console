# 启动前失败分类与处置实施计划

Goal：按已接受设计，离线实现受支持旧monster启动失败的证据分类、显式记录及历史重验。真实47369933仅检查，不写处置回执。

Architecture：规则留在Core的GcuDiagnosticHistory partial；CLI复用现有RunHistoryCommandAsync分派。固定22源摘要和两个包装模板摘要作为嵌入资源。外部定位清单只指定证据位置，不能改变可信版本或必需角色。

Spec：[已批准设计](../specs/2026-12-07-gcu-launch-failure-history-design.md)。

## Global Constraints

只写当前D工程；不现场、Prepare、真实record、旧包/构建改写、commit/push、工作树或删除。Tests精确过滤；构建glh、环境glhe。原件保留，单次边界验证，未满足条件保持阻止。主代理加一人；最终一次独立限定审阅。

## 接口与决定

- CheckLaunchFailureAsync(workspaceRoot, runId, packageSha256, evidenceManifestPath, token)返回GcuLaunchFailureCheck：Eligible、Classification、SourceRunId、PackageSha256、SourceRuleVersion、EvidenceDigest、Files、Reason。
- RecordLaunchFailureAsync同参数加expectedEvidenceDigest，返回同检查结果；失败Eligible=false，成功仅CreateNew唯一review.json，重复调用拒绝。
- CLI：--check-gcu-launch-failure RunId SHA manifest；--record-gcu-launch-failure RunId SHA manifest digest。0成功、1证据/写入拒绝、2参数错误；不触碰Native路径。
- 定位清单schema1，sourceRunId和47个唯一角色。13原件、9支撑、22历史源、baselinePackage、scopeDocument、authorizationDocument。完整角色由代码决定；清单不能删减。回执直接保存验证后的files，每次历史检查从这些文件重验，不依赖可变定位清单。
- 源历史字节保存于本轮sources，旧文件原位；源资源只含摘要，不含RunId白名单。包装模板仅替换本run GUID、包SHA、scope路径三处值后取UTF8摘要；60/75各一个模板。固定四层包装路径及同目录证据绑定。
- evidenceDigest按规范相对路径Ordinal排序，每文件path+LF+十进制bytes+LF+大写SHA+LF，UTF8无BOM SHA256。角色另由固定映射校验。
- 原目录/保护清单解析数量、唯一路径、相关绑定及变更集合；不把汇总布尔值当证明，不要求今日所有无关历史文档恢复到旧摘要。

## Review Focus

1. 不受支持版本/包装不能借任意manifest或回执放行。
2. 时间、PID、两层intent、Verify、原件集合及历史清单绑定是否完整。
3. 空results、共同staging、修改/撤走回执或另一个失败历史是否仍阻止。
4. 路径越界、链接、重复角色/路径/JSON、部分写入是否保持拒绝。
5. 新CLI分派不进入硬件路径，真实记录只读且未部署旧g60入口。

## T1 固定输入与RED

- [x] 保存22历史源和支持版本资源、47角色候选定位清单。
- [x] 合成60/75无控制失败fixture（只在glhe唯一Guid），不改写复制的真实现场JSON。
- [x] 先注册检查CLI与记录行为测试；一次离线Restore/Build，精确运行确认语义RED。

## T2 Core与CLI

- [x] 实现分类、固定角色/源码/模板、身份/时间/清单核验。
- [x] CreateNew+Flush处置与CheckAsync接入；孤立/损坏/撤销回执重阻止。
- [x] CLI严格参数与清晰输出，保留现有历史分派。
- [x] 精确GREEN，补拒绝、篡改、撤销、二次记录及其他失败历史用例。

## T3 集成核验

- [x] 现有相关CPU/monster/恢复/共同历史精确回归。
- [x] Tests/CPU独立Release构建，核0警告错误。
- [x] 新CLI仅检查真实候选；全局历史仍拒绝，无真实review生成。
- [x] 一次独立限定审阅，处理实际问题后必要定向验证。

## T4 收尾

- [x] 同步说明、报告、保护/写入/链接清单，保持8098旧文件除计划修改外一致。
- [x] 报告真实检查结论和部署边界：生产PS仍绑旧g60，新功能只在glh；没有新现场或处置。
