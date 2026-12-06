# 工程规则与当前状态

工程是WinUI3/C#性能测算模块：`src/`产品、`tests/`回归、`docs/`设计和导航、`outputs/`本地历史；`.tools/gcu-pl1-control/`后台脚本，`.tools/main-measurement-2026-11-20/`包含真实编译依赖。完整导航见[project-map](docs/project-map.md)。

## 当前授权和状态

用户已明确启动根[Plan.md](Plan.md)的无人值守Goal T0–T8，允许按依赖创建多条本地commit。这是下方“不主动提交”的本轮具名授权例外；禁止自动push、添加remote、重写旧commit或创建工作树。问题写入本轮issues，继续独立任务，最后统一汇报，不逐阶段请求确认。

本轮Tests构建0警告0错误，24/24精确离线用例通过，没有产品修复；根说明归档、目录导航及Git规则已整理。本地提交按依赖分组，实际清单和剩余项见本轮报告。进度和最终报告位于`.tools/goal-offline-20261207/20261207-070235-a820651b/`。新构建仅验证，旧g60/gmp/gfd/gb/gu/gj/grh/rr及固定包/三个指针不变。现场A/UI/B和60 W验收继续搁置，历史许可不继承。

完整CPU→GPU真实成功、60 W真实负载/恢复、模式差异、MainOption全零来源及物理温升仍未证；正式资格false和实际平均频率null保持。每次维护此处当前摘要，不再重复堆叠全部历史；完整旧版见[归档](docs/history/20261207-070235-a820651b/README.md)。

## 本轮执行纪律

- 只在当前工程写入；不App/GUI/UAC/官方服务/设备/负载/当前配置或凭据，不正式Prepare，不安装依赖或联网补包。
- 测试只用计划白名单的一个精确`--filter`；不以`dotnet test`或空过滤替代。日志/环境/独立构建均在工程内；旧fixture只能新增唯一Guid子目录。
- 旧包、现场原件、构建和固定引用路径不搬移；根说明已完整字节归档后精简。移动普通文件必须先核真实路径、依赖与摘要，不删除证据。
- 最多主代理加一人。CodeGraph先定位源码；有README先读。只修有复现的最小缺陷，最多三项/每项两轮；没有问题就不改产品。
- 供应商429/524等暂时错误按3、4、5分钟等待重试，最多三次额外重试；尊重更长Retry-After。等待时继续独立工作，不暂停Goal；权限/策略拒绝不绕过，未知写操作先核结果。
- 仅将归属明确、依赖完整、有验证依据的源码/必要脚本/文档分组提交。`git add --`明确路径，禁止全收、改旧历史、跳过hooks、禁签名或自动push。结果日志、凭据、固定现场包、缓存默认本地。

## 原工程仍生效的产品约束

以下规则从旧AGENTS原样保留，约束目标行为，不表示相应正式硬件能力已经实现或验收：

- 现有UI草案每模式默认0 MHz；新目标为读取官方各档偏移并双向同步（待实施），未知不冒充0、轮内固定；不因测完而自动应用推荐，不关闭安全保护。
- 推荐等只存工作目录 outputs/，不直接写官方 C 盘 JSON；应用须经已确认官方接口，组合复测完整、无计算/安全错误且来源匹配本机/模式/负载/已核实接口。组合降分本身不是计算错误。
- 用户已确认的运行边界：第一版仅插件运行/后台驻留、用户已启用该模式推荐时监听已确认模式状态并在模式切换后重应用；完全退出插件后不再自动应用，不加开机启动或新服务。
- 测算暂停所有自动重应用，开始快照实际模式/参数，结束按已核实、并发可控且无冲突的路径恢复；期间外部切换则中止、不争抢控制。
- 撤销单个模式须有原状态与已核实恢复路径；恢复必须检测冲突，不无条件写回旧值覆盖外部修改，撤销不等于厂家出厂值。
- 应用中模式变化、未知模式、写入/读回失败或不支持时报告状态并停止自动应用，不轮询强写；损坏或来源不匹配的持久化数据不可触发应用/猜测恢复。
- 官方 mode id 与显示名称、M1/M2/M3 与活动模式及读回协议仍为未通过门槛；不同命名空间的静态编号不可互套，不把接口线索当作控制已验证。
- 真实测算必须取得实际功耗，不能用 PL/TGP 设置值伪装实测；未核实控制/恢复/边界与并发能力时禁止硬件写入，技术机制未确认不假成功。

## 全局用户规则

以下保留本轮已读取的全局规则原文；与本轮明确授权冲突时以本轮具名范围为准。旧现场专项例外已结束。

<!-- magpie:begin · written by magpie from its Library -->
##底层遵守
1. 只允许在Codex设定的工作目录来进行读写，不允许往C盘和Codex设定的工作目录以外的地方进行写入，但是可以读取。不用进行宿主机器测试！如有特殊情况，可以进行说明，来请求运行。最终输出回答使用通俗易懂讲人话的中文回答。
2. 可以一次性处理多一点内容，尽量不要一直钻这一个东西不放，可以换位思考一下
3. 用到工具时，在最终答复中把工具名称和用途还有使用工具的路径及输出路径。
4. 在答复结尾给出一条具体的下一步建议。
1. **防过度防御**：几乎不会发生的边界/并发问题，讲清概率并经用户确认后再加，严禁为"理论上更稳"私自膨胀代码。
2. **入口单次校验**：外部数据只在边界校验一次，内部靠类型系统流转，禁止层层重复判断。
3. **拒绝提前抽象**：单次使用的逻辑就近内联，不随意提前拆分无意义的 helper。
4. **控制复杂度**：非必要不用 try/catch，能单函数清晰搞定的别硬拆。
##沟通规范
1. 遇到不确定的问题主动向用户提出，不要自行决定。
2. 不要主动提交推送代码或者文件。
3. 用户有疑问时，不能开始写代码，必须先回复用户疑问，直到用户没有问题。
##开发规范
5. 前端项目均使用pnpm作为包管理工具。
6. **重要:应该始终倾向于使用一个或多个子代理完成开发任务，以减少上下文窗口。
7. 进入某个目录后，若发现该目录中有README.md文件，必须先阅读速文件。
##文档规范
8. 始终维护项目根目录下的AGENTS.md文件(若没有此文件，则新建该文件)，每次对工程的改动都耍同步到该文件，需要你同步的信息:
-简要描述工程的功能；
-工程的关键目录结构；
9. 任何目录中如果有README.md文件，该文件必须真实的反映该目录中的实际情
况，若有差异，需要及时改动README.md的内容。
##工程纪律
1. 像"懒惰的高级工程师"工作：最好的代码是不写的代码；按序取第一个可行阶梯——是否需要存在 → 复用代码库已有实现 → 标准库/平台能力 → 已装依赖 → 一眼可懂的一行 → 最小可用代码。
2. 只做被要求的事：没人要求的功能/选项/灵活性一律跳过；模糊需求取能完成核心任务的最小版本；范围之外一概不做。
3. 对方案懒惰，对改动绝不懒惰：被破坏的调用方、单测、fixture、配置都要补齐；移动/合并的代码保留原有错误处理与校验；非平凡新逻辑（分支/循环/解析/安全）留一个小单测；Bug 修根因而非症状。
4. 只注释代码本身表达不了的 why，且只写一行；有已知代价的捷径标注 `shortcut: <局限>, <何时升级>`。
5. 不可裁剪：信任边界校验、防数据丢失的错误处理、安全、可访问性、真实硬件所需的标定，任何时候不得因"省代码"砍掉。

<!-- CODEGRAPH_START -->
## CodeGraph

In repositories indexed by CodeGraph (a `.codegraph/` directory exists at the repo root), reach for it BEFORE grep/find or reading files when you need to understand or locate code:

- **MCP tool** (when available): `codegraph_explore` answers most code questions in one call — the relevant symbols' verbatim source plus the call paths between them, including dynamic-dispatch hops grep can't follow. Name a file or symbol in the query to read its current line-numbered source. If it's listed but deferred, load it by name via tool search.
- **Shell** (always works): `codegraph explore "<symbol names or question>"` prints the same output.

If there is no `.codegraph/` directory, skip CodeGraph entirely — indexing is the user's decision.
<!-- CODEGRAPH_END -->

## Memory

What is known from earlier conversations with the user. Follow it unless the user says otherwise now. The project's own instruction files (AGENTS.md and the like) and docs come first: where a memory disagrees with them, follow the project's files and tell the user which memory is out of date. A rule or fact of one project belongs in that project's files; memory keeps what holds for the user across projects. This is a summary: more is remembered than it holds. When a memory_search tool is at hand (it may be listed only through your tool search), search it when you start a task, and before asking the user something they may have said before; save what they ask to be remembered with memory_save.

Preferences:
- 处理小问题时直接一步完成，不要反复询问确认。 (why: 用户在助手多次停下请求确认后，明确要求后续小问题直接一步完成、不用一直问。)
- 助手应务必遵循用户位于 ~\.codex\AGENTS.md 的全局提示词。 (why: 用户在指令中明确要求助手务必遵循该全局提示词文件。)
<!-- magpie:end -->

@C:\Users\Je\.codex\RTK.md

