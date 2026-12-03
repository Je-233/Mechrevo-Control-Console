# 官方UI Profile资源限定检查（2026-11-18）

## 输入与工具

本报告转述主代理JSON，不重新读取官方文件。准确主包是GamingCenter3_Cross.UWP_3.17.42.0_x64.msix，来自同版本msixbundle；372条目中独立UI资源文件候选仅resources.pri（791632字节），不能据此称没有XBF。安装PRI属于ControlCenter3_3.17.42.0_x64__qg9e98r30y5x0。

使用工程既有Windows SDK BuildTools 10.0.26100.4654中的x64 makepri（bin版本10.0.26100.0），仅help、Schema、Detailed退出0；不是产品测试或编译。Schema有6796个资源名、145个markup键；95是映射声明numScopes，XML子树元素94，差异原因未核、不猜。精确事件/三索引键匹配0，仅限键名范围。

## 两个资源的准确线索

PRI键及EmbeddedData身份如下，哈希均为SHA256：

- Files/Pages/Performance/Mode_SelectingsView.xbf：index1690，4255字节，`5CAFE6865B5CF1EA285CDEF800283CEC86CC89FE7DBEADF8540C0606A7A18C65`。
- Files/Pages/Performance/OverClock_SettingsView.xbf：index1691，8142字节，`188FC373A6F5F6409D2AD67907D443239E74BF5D37C9E1F2FC4055AD8EE870E3`。

模式资源可读UTF-16字符串偏移：1514 OfficeCombox、1710 GameCombox、1768 TurboCombox、2281 GamingCenter3_Cross.Shared.Pages.Performance.Mode_SelectingsView。它们只是资源字符串线索，不是控件类型/属性/事件一一映射证明，更不是handler或地址、当前索引、索引起点、模式号或服务消息契约。

SDK生成完整官方静态PRI转储，Detailed XML含EmbeddedData Base64；助手审查仅上述两资源，未保存独立XBF、未读取用户设置。本侧不读4243804字节详细XML正文。未解码XBF node stream，故只说未取得可靠绑定，不能说SelectionChanged未绑定。

## 局限与止步

主DLL HasMetadata=false；原生PE资源只解释目录根类型ID16/24及原始名指针，未解析正文、不猜named type，也不声称PEReader没有在内存读到其他资源字节。既有复核仅有客户端名称片段及服务端三索引UInt32字段声明，不能合并成UI属性或对外接口。

主代理公共格式小查询仅见生成器，两个猜测raw路径及一处目录查询404，未取得reader契约；未下载、安装或采用第三方解码器。旧IL/PDB/native方法/服务失败路线未重试。本次小检查止步，继续解码、native映射或动态读取需另议，不新采集、不硬编码索引假设。

## 证据与执行边界

证据目录：.tools/official-read-investigation/。本报告读取ui-profile-resource-findings/tokens/inventory-2026-11-18.json、ui-profile-pri-schema-run-2026-11-18.json、ui-profile-pri-detailed-run-2026-11-18.json、ui-profile-native-resource-directory-2026-11-18.json、ui-profile-existing-evidence-review-2026-11-18.json及ui-profile-resource-verification-2026-11-18.json；前三个名称分别对应独立JSON。完整转储保留在同目录XML，不由本侧解析。

主代理记录Bundle/PRI读前后哈希稳定、DLL与旧身份一致、34源码fresh同前，并独立核对两资源与局限标志；6份旧输入哈希未变、14份证据哈希已记。未重核16官方档案、当前UI/Profile/硬件，不查询Procmon或注册表，本轮无官方写入或运行，不是全宿主零写入审计。上一轮清理完成状态不变；三个Unavailable/null、124测试未运行保持。

本侧仅编辑四文档，不改JSON/XML/日志，不运行分析工具、联网/GUI/服务/硬件/测试编译或派生子代理。主代理已独立回读四文档并核对证据清单，验证记录DocReviewPending=false；此为文档/证据核对，不是控件绑定或硬件验收。

## 补充：XBF候选工具与连接信息边界（2026-11-18，资料核对）

本节仅转述本次研究JSON，前文是先前资源检查阶段记录、不批量改写。主代理以内置方法读取两候选前20字节，均为XBF2.1，大小/哈希同前；没有运行第三方解析器或解码节点。本侧不读详细XML、不重读安装文件。

工具固定来源、blob身份及边界见[新工具复核报告](xbf-parser-tool-review-2026-11-18.md)。XbfTools对象可保留ConnectionID，但普通CLI的ToString输出不写该专用字段，verbose仅头/表；后续若另获批准，条件性考虑XbfFormat库的对象ID与节点诊断，不单靠恢复XAML、不从零写decoder。启发式/未知节点仍可能错误，不是工具可用性或完整安全审计。

微软编译器资料说明事件/x:Bind会被重写并由代码侧连接；公开WinUI源不等于厂商版本逐字实现，即使取得ID仍需目标代码映射及业务逻辑。实际事件函数、选择索引、保存通知与官方消息/硬件同步未核，不能据缺名称断言未绑定。

出处均在.tools/official-read-investigation/：xbf-tools-source-review-2026-11-18.json、xbf-tool-target-header-review-2026-11-18.json、xbf-format-primary-sources-review-2026-11-18.json及xbf-tools-review-verification-2026-11-18.json。主代理已独立回读三研究JSON并核范围，验证记录34产品源码fresh同上轮；本侧未重复核产品或宿主。

本补充已由主代理独立回读核对，DocReviewPending=false（仅文档/证据核对），前文旧阶段记录保留；本侧仅改4文档、不改JSON/XML/日志或产品/工具，不联网/派生/GUI/测试编译。现有许可不含下载、安装、编译或运行第三方工具，后续须另询问；不得默默补SDK、改框架、跑GUI/XbfGenExtractor/官方app或读内存，缺环境或失败即停。Procmon清理完成、三个Unavailable/null、124测试未运行及真实测算/官方同步未接入保持。

## 后续：已授权单次离线诊断（2026-11-18）

前文“无下载/编译/运行许可”属于资料复核阶段的历史限制。用户随后批准固定核心库、现有SDK及每个精确资源一次尝试；本次已使用工程SDK10.0.404，离线编译零警告/错误。两资源各一次DisassembleRootNodeSection均返回并退出0，保存完整诊断列表及对象标量快照；未连调ReadRootNodeSection、未改上游核心库，不从零实现decoder。

模式资源412条诊断、8个命名快照，超频资源756条、26个命名快照；OfficeCombox/26、GameCombox/18、TurboCombox/11为诊断同栈的ComboBox名称/连接编号线索，不是Profile索引或模式号。无实际handler、索引起点、保存通知或官方同步核验。详见[本次离线诊断报告](xbf-offline-parse-2026-11-18.md)，证据在.tools/official-read-investigation/xbf-offline-2026-11-18；原阶段正文和研究JSON保留。