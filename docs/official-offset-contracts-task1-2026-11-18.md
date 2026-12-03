# Task 1：官方偏移契约与报告来源（2026-11-18）

## 批准范围与交付状态

用户批准既有官方偏移同步实施计划的 Task 1 离线源码及单测源码。源码、受影响调用方/夹具/注册已补齐，主代理回读及子代理最终静态复核完成；未编译、未运行测试，不代表编译成功、测试通过、运行期或真实接口验收。不自动继续 Task 2–6。

计划依据：docs/superpowers/plans/2026-11-16-official-core-offset-sync-plan.md 的 Task 1。用户最新 AGENTS 约束仍禁止本轮宿主测试、工程外写入与未经授权真实操作。

## 数据与权限边界

- OfficialOffsetEvidence 是 get-only JSON 数据：逻辑模式、档案 ID、来源 ID、协议修订及 MHz 偏移。在构造边界核对模式与已知身份，不包含会话/令牌权限，不猜本机官方映射或偏移范围；有来源的 0 与无来源不同。
- OfficialOffsetSnapshot/Write/Change 是未来运行期窄契约；当前有效快照须确认实际模式、会话/状态令牌、新鲜度、原子预期状态能力及 MHz 范围。允许请求非活动档，保存非活动档不代表切模式或即时生效。
- Guard.Matches 比较报告模式/档案/来源/协议/偏移与当前有效快照，不比较历史会话令牌，历史来源本身不能授权写入。未来真实 Save 须在官方边界原子核对 Expected；目前只有 Unavailable 实现，未接入 App。
- WriteResult 区分 Saved 与 Applied：成功无矛盾原因、保存必须确认；非活动档才允许 Applied=NotApplicable，Saved 永远不能 NotApplicable。失败可保留已确认的部分保存，不误称失败就完全未写。

## 报告格式与必要调用方补齐

- ScanRequest 增加可选 OfficialOffset；存在时在构造边界核对请求模式/偏移，内部依赖其类型约束。
- RunReport.CurrentFormatVersion=2，模型接纳 1/2。v1 是只读历史、不可启用及新保存；v2 缺来源只能是 NotStarted/Failed 且无推荐。Eligibility 保留原身份/测量/重测/组合/恢复检查。
- JsonStore 的 Deserialize<T> 仅让报告读 1/2，settings/recovery 仍只认 1；保存 v1 新文件返回 UnsupportedVersion，已有路径仍先返回 AlreadyExists，不覆盖旧文件。重复属性、严格字段、备份及原子发布保护不改；不是提前实现 Task 2 的 ClearEnabledIntent。
- RunController 使用新报告版本，缺来源取消/冲突统一 Failed 报告但保留原原因；HardwareContracts.CheckAsync 在租约前拒绝缺来源；ModeApplicationCoordinator.SameReport 加入来源比较。后续同步事务/测算来源固定/界面接线与真实适配器未实现，App 仍是三个 Unavailable 适配器与 null store。

## 测试源码及静态检查

新增 29 个 Cases：OfficialOffsetTests 22、Store 4、Controller 2、SameReport 1；既有有效夹具使用明确 fixture-only 来源，不能当作本机官方映射。v1 用固定旧格式 JSON；settings/recovery 仍为 1。Program 仅文本核对注册共 153 项、重复名 0，并找到对应方法声明；未执行任何用例。

Task 1 七个计划命名用例均保留：UnknownOffsetDoesNotBecomeZero、ZeroIsKnownOnlyWithEvidence、EvidenceScopeRejectsWrongMode、V1ReadableButIneligible、V2RoundTripKeepsEvidence、SameOffsetDifferentProfileRejected、OldSessionCannotAuthorizeWrite。另涵盖边界确认、部分保存、Unavailable、版本拒绝不覆盖、来源漏比较、未知来源取消/不写入。

新官方契约测试文件先于 Core 实现落盘。取消回归在对应 Core 修复前已写；v1 新保存拒绝回归在保存 gate 修复前修改。由于没有运行许可，未观察红/绿灯，不能声称 TDD 运行闭环。

两处集成问题已修且有对应单测源码：
1. 旧控制器取消分支将无来源请求归为 Stopped/Aborted，新 v2 构造不接纳该无来源状态，会导致任务异常。现在在报告边界归一 Failed、原因不丢、无推荐，控制入口仍在租约前拒绝；CancelledUnknownOfficialOffsetReturnsFailedWithoutWrite 保留零租约/写入/负载断言，未运行。
2. 原 Store 允许新保存 v1 与计划“旧报告只读”不符。现拒新保存 v1，旧 JSON 仍可读取，已有文件保持防覆盖语义；Store 对应回归先修改后修实现，未运行。

实现期间 Models.cs 混合行尾使第一轮字符串锚点不符，模型写入前停止（仅新契约先写入），随后按准确文本锚点插入；静态注册检查首次只识别 get-only 属性，不能识别现有 expression-bodied Cases，修正只读检查后取得 153 项。均未运行 C# 或宿主工具。

独立子代理对当前 Core/测试做只读静态复核：没有新增明确 bug、明显编译风险或安全回退报告；不是编译器或运行验证。原审查代理状态不可取得，已由新的最终审查代理完成，不沿用缺失结果。

## 文件与范围

本轮写入 7 个 Core 文件、11 个测试文件以及根 README/AGENTS、本报告和同名 verification.json。具体源码哈希、静态注册数量及检查范围见 verification.json；它只记录文件/文本核对，不包含运行验收。

未改 App 源码/组合根、依赖或工程项目文件；未编译、启动程序、运行测试、读取/执行官方 DLL、查询进程/注册表/硬件、联网、恢复 Java/Ghidra、改历史分析/清理证据、提交推送或建工作树。Git 默认只读状态遇 dubious ownership，采用单次命令 -c safe.directory 读取（不改全局配置）；当前源码本就未跟踪，不能用 tracked diff 验收本轮变化，故采用明确文件范围与哈希记录。

Task 1 仅源码与静态交接完成。Task 2 关闭启用意图、Task 3 同步协调、Task 4 测算来源固定、Task 5 UI 和 Task 6 有证据/专项许可的真实适配器均未实施；不把 Report 的来源数据升级成真实控制权限。
