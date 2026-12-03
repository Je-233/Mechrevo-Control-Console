# XBF 两资源单次离线解析：限定独立复核（2026-11-18）

## 结论与范围

既有记录显示：两个目标各尝试一次诊断入口并退出 0；本侧重新计数与记录一致。三个 ComboBox 的名称与 ID **在候选工具同一条 objname 的顶栈快照中共现**，不只是把相邻名称和 ID 硬配起来；这仍然**不是实际事件映射、选择契约或官方同步验收**。

本侧先读根 README 前 12 行、全局/根 AGENTS、session 与 analyzer README，再只读既有 JSON、固定 vendor 相关代码及唯一 Program.cs；没有运行/重跑解析器、编译、自测、联网、官方程序或宿主操作，没有派生代理。只写本报告与 result-review.json，不修改代码或其他文档。

## 固定来源与原文身份

工具为研究用途的 XbfTools/XbfFormat，固定提交：

`dbeadcd75f30fb8dea3109039e0082854cb9a89d`

来源：[固定源码](https://github.com/chausner/XbfTools/tree/dbeadcd75f30fb8dea3109039e0082854cb9a89d)、[固定 README](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/README.md)、[固定许可证](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/License.txt)。本侧只回读本地固定文件，未联网。上游明确支持不完整、解释可能有误，不能作为生产级解析保证。

source-download.json 记录 16 核心文件加 README/License，共 18 文件，逐项 Git blob 与预期相符，Completed=true。本侧核对清单记录，不重新下载或逐字节核上游。历史 source-download-sandbox-failure.json 保留未知主机错误，Files=0；主代理告知获批联网后 18files 成功。**这是下载阶段的历史失败，不是解析失败。**

以下是 inputs.json、attempts.json 与结果 JSON 交叉一致的原始资源大小和 SHA256；不是本侧重新读取原始 XBF 字节的结论。URI 前缀为 ms-resource://ControlCenter3/Files/Pages/Performance/。

| 原始资源 | 大小（字节） | SHA256 | 头部版本 |
|---|---:|---|---|
| Mode_SelectingsView.xbf | 4255 | 5CAFE6865B5CF1EA285CDEF800283CEC86CC89FE7DBEADF8540C0606A7A18C65 | 2.1 |
| OverClock_SettingsView.xbf | 8142 | 188FC373A6F5F6409D2AD67907D443239E74BF5D37C9E1F2FC4055AD8EE870E3 | 2.1 |

## 构建、单次调用与独立计数

主代理告知使用既有 SDK 10.0.404/runtime 10.0.15，离线 restore/build 零警告、零错误。build.json 可独立核到 restore/build **均退出 0**，记录空包源、net10.0 及隔离构建定制的参数；它没有警告/错误总数字段，本侧按范围不读构建日志，也不查询运行时，故版本与零警告/错误注明为主代理告知，不冒充本侧独立计数。

Program.cs 静态只有一次 XbfReader(Stream, leaveOpen:true) 构造和一次 DisassembleRootNodeSection() 调用；没有调用 ReadRootNodeSection() 或其他区段入口，也没有私有反射。GetType 仅输出异常类型。attempts.json 两条记录各 AttemptCount=1、ExitCode=0、ResultFileWritten=true；结果均 Success=true。它们只说明**构造、诊断入口返回且 JSON 输出完成**，不等于完整解码验收。入口内部可遍历引用区段。

| 结果 | 诊断条数 | NodeSection 独立分项计数 | 名称快照三元组重新去重 | Sequence |
|---|---:|---|---:|---|
| Mode | 412 | 0:379；1:6；2:9；3:9；4:9 | 8，与输出一致 | 1–412 连续 |
| OverClock | 756 | 0:734；1:22 | 26，与输出一致 | 1–756 连续 |

这些是诊断记录数及 TypeName/Name/ConnectionID 三元组数，不是唯一实际控件总数或所有区段完整覆盖证明。两结果最后快照均 ObjectStack 数量 1、ObjectCollectionStackCount=0；**最后快照符合数量预期也不能代替 ReadRootNodeSection 的最终验证**，本侧不补跑第二次读取或反射。

## 三个名称与 ID：同工具对象快照共现

固定代码中 connect 与 objname 都先赋值给 _objectStack.Peek()，再发诊断；XbfCommand 克隆栈，Program 按顺序保存三个标量，第 0 项为候选工具顶栈。下面每个 objname 本身同时带有完整三元组，前一条 connect 的原 BytesHex 均以 0C 开头；记录字节从 offset 2 取小端 UInt32 分别为 26/18/11。固定 vendor 的 04 值类型读取 Int32，这三个正数与 UInt32 读值相同。本侧仅核记录字节，不重读原始 XBF。

| Sequence | NodeSection | 命令 | 原 BytesHex | 顶栈原标量（TypeName / Name / ConnectionID） |
|---:|---:|---|---|---|
| 117 | 0 | connect 26 | 0C041A000000 | ComboBox / null / 26 |
| 118 | 0 | objname OfficeCombox | 0D051A00 | ComboBox / OfficeCombox / 26 |
| 208 | 0 | connect 18 | 0C0412000000 | ComboBox / null / 18 |
| 209 | 0 | objname GameCombox | 0D052000 | ComboBox / GameCombox / 18 |
| 283 | 0 | connect 11 | 0C040B000000 | ComboBox / null / 11 |
| 284 | 0 | objname TurboCombox | 0D052200 | ComboBox / TurboCombox / 11 |

三个精确 objname 命令各出现一次。本表只陈述**Name/ID 在同一候选工具对象快照中的共现**，不把 connection ID 当事件函数、选择索引或官方模式号，不推导真实生成 Connect 映射。默认 ID=0 也不是显式 connect 的证据。

## 绑定诊断能确认到哪一步

固定库的 setproperty 会把子对象退栈后放入当前对象属性，再保存快照；结合 Binding/ComboBox/模板 TextBlock 栈上下文，可以描述下列**候选工具所解释的命令链**：

| 控件 | Checked → IsEnabled（区段 0） | CustomForeground → BorderBrush（区段 0） | 模板 AliasName → Text |
|---|---|---|---|
| OfficeCombox | ElementName=OfficeCheckBox；Path seq121 → setproperty seq124；OneWay | Source=CustomUISettings；seq128 → 131 | 区段2：seq137 → 140；OneWay |
| GameCombox | ElementName=GameCheckBox；Path seq212 → setproperty seq215；OneWay | Source=CustomUISettings；seq219 → 222 | 区段3：seq228 → 231；OneWay |
| TurboCombox | ElementName=TurboCheckBox；Path seq287 → setproperty seq290；OneWay | Source=CustomUISettings；seq294 → 297 | 区段4：seq303 → 306；OneWay |

模板通过区段 0 的 ItemTemplate 命令接回 ComboBox，序号分别 146/237/312。AliasName 是候选模板显示文本的 Path，**不是选项索引**。

模式诊断 Command 中 SelectedIndex、SelectedItem、ItemsSource、SelectionChanged、GamingProfileIndex、OfficeProfileIndex、TurboProfileIndex、OperatingMode 匹配均为 0；三个命名控件上下文也没有前三项属性命令。**没有匹配不证明运行时未绑定或无事件**：代码侧、DataContext、运行时赋值及库支持范围均未验证。不能由上述启用/外观/显示文本链推导列表来源、当前选项、索引起点、官方模式号、handler、保存通知、IPC 或硬件同步。

## 来源局限、未核项与交接

保留 Program.cs/结果 JSON 的 Limitations 原文，不改写其中“不证明配对”：

> 仅一次诊断入口；缺少 ReadRootNodeSection 的最终对象栈/集合栈验证；库支持不完整，入口可能内部遍历引用区段。快照不是完整对象树；ConnectionID 默认 0 不证明显式 connect，Name/ID 不证明配对、当前索引、handler 或同步契约。

同快照共现是本次更窄的诊断层描述，不撤销这段来源局限。所核计数、退出与三元组未见明显矛盾；独立 warning/error 总数、原始字节与最终对象/集合栈验证仍有证据边界，本侧不修代码、不扩大调查。inputs.json 的 Parsed=false 是采前快照，不覆盖本次 Success=true。

主代理随后告知已同步根文件、旧报告 appendix、session/analyzer README 当前状态；本侧不重复改动或复查。Procmon 历史清理已完成，不复查宿主。产品仍为三个 Unavailable 适配器、null store；124 测试入口未运行，真实测算和官方同步未接入。before.json 记录 34 产品源码基线；**最后 fresh 源码核对由主代理完成，本侧未核，不因文档同步就称已完成该核对**。

本次是限定证据复核，**非完整安全审计、非全宿主零写入审计**。原始字节与结果的主代理独立核对不由本报告替代。

复核 JSON：[result-review.json](D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/official-read-investigation/xbf-offline-2026-11-18/result-review.json)。主证据：[build.json](D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/official-read-investigation/xbf-offline-2026-11-18/build.json)、[attempts.json](D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/official-read-investigation/xbf-offline-2026-11-18/attempts.json)、[Mode 结果](D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/official-read-investigation/xbf-offline-2026-11-18/results/Mode_SelectingsView.json)、[OverClock 结果](D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块/.tools/official-read-investigation/xbf-offline-2026-11-18/results/OverClock_SettingsView.json)。JSON 留有这四文件的本侧回读大小/SHA256，便于主代理核对同一份证据。

## 主代理收尾核对

主代理已独立回读本报告、result-review.json及本轮七份文档，核对复核引用的build/attempts/两结果文件哈希一致。另直接回读原构建日志确认零警告、零错误，核工程SDK输出与离线assets（包源为空，仅项目引用）；fresh核对34产品源码、18上游固定原文、两个输入、既有PRI转储、三份旧研究JSON及编译/运行证据哈希未变。验证记录verification.json的DocReviewPending=false，仅表示本轮文档/证据收尾完成，不提升为事件、选择契约、完整XBF或硬件验收。没有重新编译、解析、自测或复查宿主。
## 追加：控件连接代码侧核对（2026-11-18，本轮，DocReviewPending=false）

主代理已获本轮只读 code-side mapping 调查授权，不保证得到 mapping。两份候选及 run JSON 已由本侧回读，两个读者 ExitCode 均为0。官方 GamingCenter3_Cross.dll 27214336字节，记录的两次SHA256均为 `1DFDEF17B561D6A461DCC5CDF79182878D725504714DE26417A082AAF6C035C4` 且同旧；AMD64/无CLR metadata为先前已核身份，本侧不重核官方DLL。

三控件UTF-8各1次于.rdata：OfficeCombox RVA8437690、GameCombox RVA8437664、TurboCombox RVA8437639；UTF-16LE各0。Mode_SelectingsView UTF-8为6/.rdata、UTF-16LE为3/.data；IComponentConnector UTF-8为6、Connect为214/53、SelectionChanged为38/1（后两者依次UTF-8/UTF-16LE），均为子串命中，不能建立具体handler映射。名称定位是进展，不能把既有26/18/11诊断编号升级为实际Connect分支或Profile索引。

三个字符串起点的literal64VA/literal32RVA共六种直接形式均0，未覆盖RIP-relative/压缩元数据，不是无引用或未绑定证明。没有可靠Connect入口，未全码段猜扫11/18/26、新反汇编、IL/PDB重试或XBF重解析。本轮四次公开地址尝试仅一份UWP Connect正文；**这轮未取得fixed compiler正文，不否定工程此前已读的compiler资料。** 现代WinUI版本不能当作厂商实现；原primaryJSON失败出处及原记录保留，本侧不再联网/扩查。

详见[本轮报告](ui-code-connection-mapping-2026-11-18.md)与[primaryJSON](../.tools/official-read-investigation/ui-connect-primary-review-2026-11-18.json)。仍没有handler、索引起点、保存通知、官方同步；三个Unavailable/null、124测试未运行和Procmon清理历史不变。主代理告知fresh verification已记录34源码/官方client/旧XBF证据稳定，本侧未代核。**DocReviewPending=false**，主代理已独立回读本轮四文档及证据；上文旧阶段false仅属于此前核对。旧报告以上正文逐字保留，读者脚本、候选JSON和任何旧证据未改；本侧无官方DLL读取/执行、进程/服务/硬件/设置操作、编译测试或派生代理，非全宿主零写入审计。
