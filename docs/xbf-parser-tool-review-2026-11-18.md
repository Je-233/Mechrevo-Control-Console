# XBF解析候选工具资料复核（2026-11-18）

## 已核范围

仅合并工程研究JSON，本侧不再联网。主代理只用内置方法读取两资源前20字节，均为XBF **2.1**；模式选择4255字节、超频设置8142字节，哈希/大小同旧。只确认头部，不是节点解析成功，本侧不读4MB详细XML。

## 首选候选与输出缺口

源码链接固定提交，blob身份见证据。XbfTools的[README](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/README.md)声明仅研究用途，v2节点支持不完整，输出可能不一致；[License.txt](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/License.txt)标识Apache2，仅记身份，不作法律合规结论。

[库项目](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/XbfFormat/XbfFormat.csproj)为net10.0、无显式PackageReference，不等于环境就绪；[CLI项目](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/xbf2xaml/xbf2xaml.csproj)同为net10.0，另依赖System.CommandLine 2.0.3。[Program](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/xbf2xaml/Program.cs)的verbose只打印头/表，读取根对象后用ToString写XAML，不输出节点诊断。

关键是[XbfObject](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/XbfFormat/XbfObject.cs)：模型有ConnectionID，Clone保留它，但ToString不输出该专用字段，故普通CLI转换XAML不够做事件连接研究。[XbfReader](https://github.com/chausner/XbfTools/blob/dbeadcd75f30fb8dea3109039e0082854cb9a89d/XbfFormat/XbfReader.cs)已有DisassembleRootNodeSection/DisassembleNodeSection：0x0C赋ConnectionID并发出connect诊断，0x0D赋Name。这是XBF节点诊断，**不是原生机器码反汇编**；未知节点及启发式解释仍可能错误。

## 微软资料的边界

微软[编译器说明](https://github.com/microsoft/microsoft-ui-xaml/blob/1167f508d1e57837c7da0a5e67facdf3e9ec15fc/docs/design-notes/xamlcompiler.md#xaml-rewriting)写明：生成XBF前移除事件/x:Bind，加入x:ConnectionId，另生成code-behind/绑定信息；[节点模型](https://github.com/microsoft/microsoft-ui-xaml/blob/1167f508d1e57837c7da0a5e67facdf3e9ec15fc/dxaml/xcp/tools/XbfParser/WidgetSpinner/XBF/XbfNode.cs)也有SetConnectionId。公开WinUI源码不等于厂商版本逐字实现；即使解析ID，仍需代码侧映射/业务逻辑，才能核实事件函数、选择索引和官方消息契约。缺名称或不完整输出不能证明未绑定。

## 备选与条件性推荐

riverar/xbfdump：[项目](https://github.com/riverar/xbfdump/blob/0730f69c1c36ed9ae09fb891ea5194c96cfcefed/xbfdump.csproj)为.NET Framework 4.8，[Program](https://github.com/riverar/xbfdump/blob/0730f69c1c36ed9ae09fb891ea5194c96cfcefed/Program.cs)通过DllImport调用genxbf.dll Dump；[README](https://github.com/riverar/xbfdump/blob/0730f69c1c36ed9ae09fb891ea5194c96cfcefed/README.md)只声明测试SDK 10.0.19041，其x86路径与Program的x64注释须对齐。本机依赖版本/架构未核，不优先。

仅建议将固定XbfFormat库列为后续候选，保留对象ConnectionID及节点诊断，不能单靠恢复XAML，也不从零写decoder。当前仅获资料核对许可；以后下载固定库、编译分析器、两资源各解析一次，均须再询问。即使批准，也不默默安装SDK/改targetframework，不跑GUI、XbfGenExtractor、官方app或读内存；缺环境或失败即停。

## 证据与收尾

证据目录：`.tools/official-read-investigation/`。

- `xbf-tools-source-review-2026-11-18.json`：公开关键源码摘要、固定提交及blob身份。
- `xbf-tool-target-header-review-2026-11-18.json`：两资源头部、大小及哈希。
- `xbf-format-primary-sources-review-2026-11-18.json`：微软出处与未核项。
- `xbf-tools-review-verification-2026-11-18.json`：主代理已回读三JSON、核范围，34产品源码fresh哈希同上轮。

仅核公开关键源码，不是完整安全审计或解析成功验证；未下载源码树/工具包、安装、编译、执行第三方工具；不读安装文件/进程/注册表/硬件。本侧只改4文档，不改证据/产品/工具。主代理已独立回读四文档，DocReviewPending=false（仅文档/证据核对）；旧Procmon清理完成、Unavailable/null、124测试未运行及同步未接入不变。

## 后续：已授权单次离线诊断（2026-11-18）

前文“无下载/编译/运行许可”属于资料复核阶段的历史限制。用户随后批准固定核心库、现有SDK及每个精确资源一次尝试；本次已使用工程SDK10.0.404，离线编译零警告/错误。两资源各一次DisassembleRootNodeSection均返回并退出0，保存完整诊断列表及对象标量快照；未连调ReadRootNodeSection、未改上游核心库，不从零实现decoder。

模式资源412条诊断、8个命名快照，超频资源756条、26个命名快照；OfficeCombox/26、GameCombox/18、TurboCombox/11为诊断同栈的ComboBox名称/连接编号线索，不是Profile索引或模式号。无实际handler、索引起点、保存通知或官方同步核验。详见[本次离线诊断报告](xbf-offline-parse-2026-11-18.md)，证据在.tools/official-read-investigation/xbf-offline-2026-11-18；原阶段正文和研究JSON保留。