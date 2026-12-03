# 控件连接代码侧限定核对（2026-11-18）

## 结论与本侧范围

**目标 DLL 内三控件名称已定位，但仍没有可靠的生成 Connect 入口或 handler 映射。** 既有 XBF 候选诊断的 OfficeCombox/26、GameCombox/18、TurboCombox/11 仍只是同对象快照共现，不是 Profile 索引、模式号或实际事件契约。

本轮授权是只读 code-side mapping 调查，不保证得到 mapping。本侧只回读主代理两份候选 JSON 和两份 run JSON，再整理本文、根 README/AGENTS 前置阶段说明及旧 XBF 报告尾注，并在原 primaryJSON 增补交付状态。没有重读官方 DLL、扫描、运行读者、派生代理或新增公开资料读取。原 primaryJSON 的失败出处及“四次公开地址尝试、仅一份正文”原记录保留。

## 主代理实际结果（引用既有证据，不是本侧重新扫描）

准确目标为官方 `GamingCenter3_Cross.dll`，27214336 字节；候选 JSON 的 sha256Before/After 均为 `1DFDEF17B561D6A461DCC5CDF79182878D725504714DE26417A082AAF6C035C4`，sameAsPriorClient=true。**这里是 SHA256，不是 SHA1。** AMD64/无 CLR metadata 为先前已核身份（AMD64由主代理告知，JSON记录既有 metadata=false），本侧未重新检查 PE。

`ui-connect-name-run-2026-11-18.json` 与 `ui-connect-literal-run-2026-11-18.json` 的 ExitCode 均为 0；这只说明相应读者返回，不是映射验收。

| 名称 | UTF-8 子串次数 | 区段 / RVA | UTF-16LE 次数 |
|---|---:|---|---:|
| OfficeCombox | 1 | .rdata / 8437690 | 0 |
| GameCombox | 1 | .rdata / 8437664 | 0 |
| TurboCombox | 1 | .rdata / 8437639 | 0 |
| Mode_SelectingsView | 6 | UTF-8 在 .rdata；UTF-16LE 在 .data | 3 |
| IComponentConnector | 6 | 通用子串 | 0 |
| Connect | 214 | 通用子串；UTF-8 位置样本有截断，计数不是截断样本数 | 53 |
| SelectionChanged | 38 | 通用子串 | 1 |

主代理名称读者范围为固定十个名称、两种编码及 PE 区段定位，不是指令解码。上表的通用子串不能证明命中对应模式页的 connector、某个方法定义、事件订阅或特定 handler；名称彼此接近也不建立控制/数据流。

对三个精确 UTF-8 字符串起点，只查 literal64bitVA/literal32bitRVA 两种直接形式，共六种，均为 0。**未覆盖 RIP-relative 寻址或压缩元数据，没有验证指令/数据指针，零匹配不能证明无引用、无 Connect 或未绑定。** 没有可靠入口，主代理没有进行全码段常量 11/18/26 猜测、新反汇编、IL/PDB 重试或 XBF 重解析。

## 一手资料与方法边界

原 primaryJSON 的四次地址尝试仅取得微软 UWP [Windows.UI.Xaml.Markup.IComponentConnector.Connect 文档](https://learn.microsoft.com/en-us/uwp/api/windows.ui.xaml.markup.icomponentconnector.connect?view=winrt-26100)正文：Connect关联由XAML创建的内容的名称和事件；connectionId是区分调用的token，target是待连接对象，Remarks提及生成代码用途。**有编号不等于存在某一特定事件订阅。** 这份参数说明不提供本目标的编号分配、跨页面/构建唯一性保证或生成 handler 表。

**这轮未取得固定 commit `1167f508d1e57837c7da0a5e67facdf3e9ec15fc` 的 compiler 正文及 x:ConnectionId 正文。** 这是本轮检索局限，不是“整个工程此前没有读过 compiler”；主代理交接说明上轮已有 fixed compiler 资料复核，本侧本轮未回读旧资料或再联网。原失败路径/工具错误原样留在 primaryJSON，不把失败解释为微软文档不存在。

即使此前或以后取得现代 WinUI 固定源码，也不能直接当作厂商 UWP Windows.UI.Xaml 的编译器实现；版本、命名空间和同构建适用性须另核。本目标无 CLR metadata 时，名字/常量字节命中不能替代托管元数据，也不能证明 native Connect 分派和 handler 目标；未命中同样不证明不存在。这些是证据方法限制，不是已恢复目标编译/优化方式的结论。

## 仍缺少的可靠证据

需同一厂商构建、准确模式页资源所对应的生成 code-behind/Connect 实现，或等价可复核的原生证据链：**页面/connector入口 → 26/18/11分支 → 对应target/控件字段 → 具体事件订阅 → delegate/handler**。只赋字段不等于确认事件。本文仅列缺口，不启动新方法或建议继续盲扫常量。

当前仍没有 handler、选择索引起点、Profile选择规则、保存通知、官方消息契约或官方同步；即使将来取得控件映射，这些仍需分别验证。候选解析器支持不完整、诊断快照非完整对象树、未运行最终对象读取验证等原 XBF 限制不变。

## 证据、未执行范围与收尾状态

- [名称候选](../.tools/official-read-investigation/ui-connect-name-candidates-2026-11-18.json)、[直接字面引用候选](../.tools/official-read-investigation/ui-connect-literal-references-2026-11-18.json)：本侧只读，未改。
- [名称运行记录](../.tools/official-read-investigation/ui-connect-name-run-2026-11-18.json)、[字面引用运行记录](../.tools/official-read-investigation/ui-connect-literal-run-2026-11-18.json)：本侧只读 ExitCode/范围记录，未重跑。
- [原一手资料及交付JSON](../.tools/official-read-investigation/ui-connect-primary-review-2026-11-18.json)：保留原记录，新增 DocumentDelivery；[旧 XBF 报告](xbf-offline-parse-2026-11-18.md)正文保留，本轮仅 append。
- 主代理告知 [本轮verification](../.tools/official-read-investigation/ui-connect-verification-2026-11-18.json) 已fresh记录34源码同前、官方client哈希稳定、原XBF结果/分析器和运行证据未变。本侧未回读该verification或代做源码/官方输入核验；**DocReviewPending=false**，主代理现已独立回读本轮四文档及primaryJSON并完成收尾，仅为本轮证据/文档核对，非映射验收。

主代理未官方下载、官方执行、进程/服务/硬件/设置调查；本侧没有相关宿主操作、编译测试、XBF重解析、凭据/服务连接、安装、提交推送或工作树。三个Unavailable适配器/null store、124测试未运行、真实测算/官方同步未接入保持；Procmon清理完成仅属历史，不复查。这是限定文件/证据核对，不是完整安全或全宿主零写入审计。所有本侧写入只限D工程内授权五文件，两份本轮读者脚本、既有PE辅助脚本、候选JSON及旧证据不改。
