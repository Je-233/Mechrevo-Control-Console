# 独立恢复证据的历史采纳

用户已批准离线接入：历史检查认可已完成的独立恢复，只解除所属旧运行的恢复限制，保留原失败、其他运行限制及旧UI恢复凭据规则。

公共入口仍为 `GcuDiagnosticHistory.CheckAsync`。直接读取已有 `recovery-packages/<CheckId:N>` 与 `recovery-checks/<CheckId:N>`，不再生成第二套恢复凭据，不改任何现场原件。没有启动标记的准备包不代表执行；每个已启动的独立恢复都必须完整核实，缺件、失败或取消仍阻止，不能被其他成功覆盖。当前仅支持已有 schemaVersion=1 的独立恢复格式；多次尝试中自动挑选成功结果不在范围内。

采纳要求：包、launch、source、阶段与completion绑定同一CheckId和旧RunId；source完整列出旧控制结果、旧包三个文件及关联CPU采集目录的原件，SHA与独立包清单一致且重算通过。旧Baseline/Applied完整服务状态、固件和档案需可信，原CPU退出/清理检查仍执行。旧BeforeRestore失败原件保留，独立恢复只替代“写后尚未观察到原值”的判断。

恢复成功需现场来源、完整关闭/保存、无取消/错误、不升级正式标志。Current全等旧80 W基线时必须零请求；Current等旧75 W Applied时仅允许一次80请求和Restored组。各组服务身份、完整服务字段、固件、档案原字节及MainOption摘要均与相应旧观察一致，读取器关闭成功。阶段与汇总必须相同，不能接受只含服务缓存的恢复结论。未知阶段/孤立恢复原件、跨run路径和不完整来源清单均不采纳。

两种成功路径的recovery均为observed_original；Protocol要求一次connect、一次subscribe，零写为两次publish，一次恢复为五次publish。既有独立工具来源契约要求原运行failed/unconfirmed且未尝试恢复，并具有Baseline/Applied/失败BeforeRestore三组记录；本轮按该契约读取，不扩展其他失败形态。

已有App、CPU CLI和PS包装复用该检查。新构建放 `.build/grh`，环境缓存放 `.build/grhe`；PS公共校准器路径切到新产物，旧 `.build/gci`、`.build/rr` 和已消费包保持。正常源码升级不要求历史包绑定的旧脚本仍等于当前脚本；历史来源原件必须保持。

仅工程内离线测试、构建和纯文件检查。不运行硬件/服务/GUI/UAC/负载，不提交推送。新通过结论不构成新的现场许可，也不证明当前设备功耗或正式控制能力。
