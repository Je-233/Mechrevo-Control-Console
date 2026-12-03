# 官方 Profile 限定动态分析报告（2026-11-17）

### Procmon专项清理已完成（2026-11-18，当前阶段，仅已授权新增残留）

依据同session（`.tools/official-read-investigation/procmon-session-2026-11-17/`）的`procmon-post-reboot-before-2026-11-18.json`、`procmon-post-reboot-cleanup-2026-11-18.json`、`procmon-post-reboot-final-2026-11-18.json`及原基线`before.json`，只引用主代理记录，不复查宿主。

- 用户报告已重启；主代理获批fresh核对Procmon进程0、`fltmc filters`退出0且PROCMON匹配0，两处新增键仍在。删除前再次核对进程/过滤/服务（SC1060）、原基线和键元数据并解析精确目标，获批仅用`Remove-Item`删除`HKLM\SYSTEM\CurrentControlSet\Services\PROCMON25`与`HKCU\Software\Sysinternals\Process Monitor`。独立final确认进程0、过滤匹配0、指定Windows/Drivers目录PROCMON*.sys0、两键不存在，原Sysinternals父键存在，`NewResidueCleanupCompleted=true`。
- final记录34产品源码fresh哈希同前，CSV9328字节且哈希同前；PML1892172字节，仅元数据确认存在，正文未读/解析/上传，**未核验PML字节完整性**。重启后未重核16官方文件或Profile/UI/硬件状态，旧官方文件哈希结果仅属历史。
- 36条动态分析及选择索引/保存通知/官方硬件同步未核的结论不变；三个Unavailable适配器/null store不改，124测试未运行。本轮主代理无新采集/切档/启动工具、强制卸载/强杀、自动重启、删文件或系统日志，仅已授权两键清理，非全宿主零写入审计。本侧仅同步指定5文档，不执行宿主核对或清理。
- **当前无退出、重启或采集待办**；已授权清理范围完成，证据保留，其他调查路线由用户决定。

以下11月17日阶段均为历史；其中“当前”“本轮”“下一步”仅指当时，不再作为当前动作。

### Procmon进程已退出，正常卸载受阻（2026-11-17，历史，当时清理未完成）

依据同session的`procmon-cleanup-before-2026-11-17.json`及`procmon-cleanup-final-2026-11-17.json`（原基线`before.json`）：用户报告已退出，主代理核对Procmon相关进程0。仅1次正常`fltmc unload PROCMON25`返回退出1、`0x801F0010`（`ERROR_FLT_DO_NOT_DETACH`）；失败后PROCMON25仍加载（0实例、Altitude385200）。CIM驱动查询0、SC query退出1060及指定Windows/Drivers目录的PROCMON*.sys0，均不能替代过滤驱动卸载核验。

HKLM服务残留`PROCMON25`与HKCU `Sysinternals\Process Monitor`设置仍在，原Sysinternals父键保留；未删键/文件、强制卸载或强杀、重开工具、重启或清系统日志，官方未改。主代理最终记录34源码、16官方文件及CSV哈希不变，PML和CSV保留、PML正文未读/解析/上传；仅限定核对，非全宿主零写入审计。原36条动态分析及选择索引/通知/硬件同步未核的结论不变。

用户不必再退出工具。本轮停止，不再尝试卸载或删键；仅在用户愿意、方便时自行保存工作并正常重启后，由主代理再专项核对过滤驱动和已授权残留，不保证重启本身清除设置，不自动重启、不新采集。本侧仅同步5文档，不执行宿主清理或复查。

### 36条过滤事件已分析，选择契约仍未核（2026-11-17，历史，当时退出待办已结束、清理未完成）

已分析边界验证通过的 36/36 条事件摘要。全部来自 GCUService.exe（PID 7376），全部访问 MainOption.json，形成 6 组相同的只读打开/读取/关闭序列。限定事件集中未见 WriteFile、FlushBuffersFile、SetRenameInformationFile、SetDispositionInformationFile，也未见 Mode3_Profile1.json 或 Mode3_Profile2.json 访问。**这些事实没有核实当前 Profile 选择状态、实际索引、保存通知、写入契约或硬件生效，不能据此接入官方同步。**

## 1. 输入与分工

本侧仅读取以下工程内证据及已有报告的相关限定声明，不重新验证外部数据边界，不重复主代理的证据哈希、官方文件或源码核对：

| 材料 | 本侧使用范围 |
| --- | --- |
| .tools/official-read-investigation/procmon-session-2026-11-17/profile-switch-events-reviewed-2026-11-17.json | 已净化 AcceptedEvents；ParsedRowCount=36、AcceptedRowCount=36、RejectedRowNumbers 为空；统计进程、文件、操作、结果、详情与时间顺序 |
| 同 session 的 manual-capture-preflight-2026-11-17.json | 三 PID、七操作、精确目录前缀、排除类别及采前文件状态的既有记录 |
| 同 session 的 manual-capture-stopped-2026-11-17.json | 用户停止/返回报告、PML 仅元数据、采后 16 官方文件与 34 源码的既有核对 |
| 同 session 的 profile-switch-analysis-verification-2026-11-17.json | 主代理追加独立核对：CSV 哈希未变，36/36 边界通过，16 官方文件和 34 源码 fresh 同采前；CleanupCompleted=false |
| docs/official-profile-selection-notification-2026-11-17.md | LoadProfileFromJson、WriteProfileToJson、UpdateStatusToClient 只有定位线索，可靠调用链及对外接口仍未核 |
| docs/official-profile-schema-2026-11-17.md | MainOption 的三项 UInt32 ProfileIndex、UInt32 OperatingMode 与 ModeProfile 的 Boolean Activated 仅为声明，不是运行时值或选择规则 |

主代理追加核对还记录：未读/解析/上传 PML，未解析官方正文，无宿主进程、注册表、GUI、硬件操作，无新采集/切档、测试或编译。本侧不将这些记录扩大成全宿主审计，也不将历史底部“36”当作独立实时 GUI 验证；本报告的 36 来自已验证的 AcceptedEvents。

## 2. 捕获与审查边界

- **进程范围**：GCUBridge.exe / PID 3616、GCUService.exe / PID 7376、GamingCenter3_Cross.exe / PID 40520。身份来自 preflight 及 reviewed 的既有边界结果，本侧不查询宿主进程。
- **七操作**：WriteFile、CreateFile、ReadFile、CloseFile、FlushBuffersFile、SetRenameInformationFile、SetDispositionInformationFile。
- **目录范围**：精确前缀 C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\，条件为 begins with。前缀目录过滤不等于全文件系统捕获。
- **过滤设置证据**：Registry、Network、Process、IPC、Profiling 默认类别排除；Drop Filtered Events 已由用户确认。preflight 的截图/确认不是本侧 fresh GUI 核验。
- **内容范围**：只看已净化的事件操作元数据，未读取文件字节数据、原 CSV、原 PML、官方文件、settings.dat/日志正文、凭据或进程内存；不审查过滤范围外进程附加元数据或无关命令行。
- **缺口**：没有捕获或验证 API/IPC 调用、其他目录、其他进程、未列操作、通知消息、反序列化行为、内存选择状态或驱动/硬件生效。本范围内“没有事件”不能推出系统范围没有访问、没有保存或没有通知。
- **原始 PML**：完全未读、未解析、未上传。stopped 只记录其存在及 134217728 字节的 Get-Item 元数据；大小不证明内容范围、事件数量或额外元数据已被审查。

## 3. 统计结果（分母均为 36 条已接受事件）

### 3.1 进程与文件

| 对象 | 事件数 | 解释 |
| --- | ---: | --- |
| GCUService.exe / PID 7376 | 36 | 唯一出现的进程 |
| GCUBridge.exe / PID 3616 | 0 | 仅指本过滤事件集没有记录 |
| GamingCenter3_Cross.exe / PID 40520 | 0 | 同上，不证明其没有调用 API/IPC 或访问其他目录 |
| UserPofiles\MainOption.json | 36 | 唯一出现的文件 |
| UserPofiles\Mode3_Profile1.json | 0 | 未见访问，不证明其未被内存缓存或经范围外路径处理 |
| UserPofiles\Mode3_Profile2.json | 0 | 同上 |

36 条 Path 均为 MainOption.json 的完整授权目录路径，没有其他文件路径。

### 3.2 操作与结果交叉统计

| Operation | SUCCESS | END OF FILE | 合计 |
| --- | ---: | ---: | ---: |
| CreateFile | 12 | 0 | 12 |
| ReadFile | 6 | 6 | 12 |
| CloseFile | 12 | 0 | 12 |
| WriteFile | 0 | 0 | 0 |
| FlushBuffersFile | 0 | 0 | 0 |
| SetRenameInformationFile | 0 | 0 | 0 |
| SetDispositionInformationFile | 0 | 0 | 0 |
| **总计** | **30** | **6** | **36** |

无其他 Result 值。这里不把 END OF FILE 归并为“保存错误”；它是下节所列读取操作的结束状态。

### 3.3 CreateFile 的实际打开意图

| 次数 | Desired Access | Disposition | OpenResult | 限定解释 |
| ---: | --- | --- | --- | --- |
| 6 | Read Attributes | Open | Opened | 打开已有文件以读取属性；Options 包含 Open For Backup、Open Reparse Point |
| 6 | Generic Read | Open | Opened | 打开已有文件以读取；Options 包含 Sequential Access、Synchronous IO Non-Alert、Non-Directory File、Open No Recall |

12 次都不是 Disposition=Create/Overwrite 等创建或覆盖记录，Desired Access 也没有请求写入。第一类详情中的 **ShareMode: Read, Write, Delete 是共享允许项，不是本次写入/删除操作**。不能仅凭 Operation 名为 CreateFile 就称“创建了文件”或“写了选择状态”。

### 3.4 ReadFile 与 END OF FILE

- 6 次 SUCCESS：Offset=0、Length=414、Priority=Normal。
- 6 次 END OF FILE：Offset=414、Length=4,096；每次都位于上述成功读取之后，随后 CloseFile SUCCESS。
- 这些详情与“从开头读取后，再在偏移 414 尝试续读而到达文件末尾”的序列相容；Length 仅按事件元数据解释，不把 4,096 当作成功读取的数据量。
- **没有足够证据称异常保存失败**：本集没有保存请求、WriteFile 或保存应答证据；读取到末尾也不证明业务反序列化、选择状态或通知处理成功。

## 4. 顺序与时间分布

按 reviewed 的 Row 1–36 分析，Time of Day 单调递增。每 6 条形成相同的可见顺序：

1. CreateFile SUCCESS：Read Attributes / Open / Opened。
2. CloseFile SUCCESS。
3. CreateFile SUCCESS：Generic Read / Open / Opened。
4. ReadFile SUCCESS：Offset 0、Length 414。
5. ReadFile END OF FILE：Offset 414、Length 4,096。
6. CloseFile SUCCESS。

这是按相邻行与详情归组的事件模式，**不是调用栈、API 次数、句柄关联或一次用户切档的证明**。没有用户切档的准确时间标记，不能将前后两段、某组或某条自动对应到 Profile-2 或 Profile-1，也不能证明读取由某个切档触发。

| 组 | Row | 首事件 Time of Day | 末事件 Time of Day | 组内首末跨度（ms） | 与前组首事件间隔（ms） |
| --- | --- | --- | --- | ---: | ---: |
| 1 | 1–6 | 22:45:00.2634513 | 22:45:00.2637274 | 0.2761 | — |
| 2 | 7–12 | 22:45:00.2915486 | 22:45:00.2918051 | 0.2565 | 28.0973 |
| 3 | 13–18 | 22:45:00.8319315 | 22:45:00.8321202 | 0.1887 | 540.3829 |
| 4 | 19–24 | 22:45:09.6143039 | 22:45:09.6145027 | 0.1988 | 8782.3724 |
| 5 | 25–30 | 22:45:09.6438456 | 22:45:09.6441540 | 0.3084 | 29.5417 |
| 6 | 31–36 | 22:45:10.1533534 | 22:45:10.1535336 | 0.1802 | 509.5078 |

- 按显示秒分布：22:45:00 有 18 条，22:45:09 有 12 条，22:45:10 有 6 条。
- 第一至最后事件跨度 **9.8900823 秒**，不是完整采集时长。
- Row 18 至 Row 19 相隔 **8.7821837 秒**；只是本过滤事件集中没有中间事件，不代表系统、官方组件或硬件在此期间没有活动。
- 表中组内跨度是显示时间戳之差，不是单个系统调用 Duration，不用于性能或硬件测算；保留原 Time of Day，不另行推断用户动作时刻。

## 5. MainOption 动态读取不能补齐选择契约

本轮新增的最小事实是：GCUService 在限定窗口内多次打开并读取了 MainOption.json。它可作为该路径被服务访问的动态线索，但没有读取内容字节、反序列化结果或内存状态，不能说明文件保存了什么选择值，不能确定该文件是唯一/权威的选择状态源。

已有 schema 报告仅确认 GamingProfileIndex、OfficeProfileIndex、TurboProfileIndex 为公开 UInt32 字段、OperatingMode 为 UInt32 属性、Activated 为公开 Boolean 字段。本动态轨迹不能将这些声明绑定为磁盘字节格式，不能判断索引 0/1 起点、模式编号、多 Profile 优先级、当前值、Activated 与索引的关系或选中档案映射。

已有 notification 报告定位 LoadProfileFromJson、WriteProfileToJson、UpdateStatusToClient，但未得到可靠调用链。当前文件读取事件没有 API/IPC/通知载荷，不证明本机正使用该管理器，也不证明任何方法已被调用，更不能提供安全写入、保存通知、应答、硬件应用或恢复契约。

用户在 stopped 中报告“已停止采集，已回到Profile-1，底部显示36”。这是用户报告，不是本侧实时模式核验、完整设置恢复或硬件生效验收。产品三个 Unavailable 适配器与 null store 不变，真实索引与官方双向同步仍未接入。

## 6. 文件状态核对的证据层级

- stopped 的既有核对：15 档案 + MainOption 共 16 文件两次哈希稳定，ChangedOfficialFileCount=0；34 产品源码不变。本侧只引用该记录，未重读官方文件或源码。
- 主代理补充 verification：CSVHashUnchanged=true、ParsedRows=36、AcceptedRows=36、RejectedRowCount=0；All16OfficialFilesMatchPreflight=true、All34ProductSourcesMatchPreflight=true。该 fresh 核对由主代理独立完成，不是本侧执行。
- 这些结论只覆盖**已列文件在核对时的状态及采前/采后端点**。不能排除中间曾修改又恢复、其他文件/目录/组件写入或系统自行写入，非全宿主零写入审计，也不能据哈希不变断言没有通知或硬件变化。
- stopped 时 FilteredCSVExists=false 是导出前历史；reviewed 与后续 verification 已提供 CSV + 36 条净化证据，不能继续把“CSV 待导出”当作当前待办。

## 7. 收尾记录：11月17日正常卸载受阻（历史，当时清理未完成）

本侧已回读同session的`procmon-cleanup-before-2026-11-17.json`、`procmon-cleanup-final-2026-11-17.json`及原基线`before.json`，只引用主代理的限定核对，不执行宿主操作。

- **正常卸载失败**：用户报告退出，相关进程核对0；主代理仅1次正常`fltmc unload PROCMON25`返回退出1、`0x801F0010`，信息为“Do not detach the filter from the volume at this time.”。主代理已依据[微软官方错误表](https://learn.microsoft.com/zh-cn/windows/win32/com/com-error-codes-5)核对`ERROR_FLT_DO_NOT_DETACH`，本侧不联网复查。
- **仍加载、残留未清**：失败后一次获批只读核对仍见PROCMON25（0实例、Altitude385200）；相关进程0、指定Windows/Drivers目录的PROCMON*.sys0。清理前Win32SystemDriver查询0、SC query退出1060不能证明过滤驱动已卸载。`HKLM\SYSTEM\CurrentControlSet\Services\PROCMON25`及`HKCU\Software\Sysinternals\Process Monitor`仍在，原Sysinternals父键保留，`CleanupCompleted=false`。
- **本轮止步与证据保留**：未删除键/文件、强制卸载或强杀、重开工具、重启、清系统日志或改官方。final记录34源码、16官方文件及CSV哈希不变，PML/CSV保留，PML正文未读/解析/上传；这些仅是限定记录，非全宿主零写入审计。stopped的134217728字节是当时元数据，final记录1892172字节；不将两时点大小写成未变，不推断原因，不称PML逐字节完整性已核实。原36条分析、选择索引/保存通知/硬件同步未核的结论不变。
- **当时待办（历史，现已结束）**：用户不必再退出工具。本轮停止，不再尝试卸载或删键。仅在用户愿意、方便时自行保存工作并正常重启后，由主代理再专项核对过滤驱动和已授权残留；不保证重启本身清除设置，不自动重启或新采集，不提出其他未知方案。

以下保留导出后阶段原文；其中“当前”“下一步”仅指当时，不是本轮待办。
### 导出后等待退出的原记录（历史，退出待办已结束）

**清理未完成，Procmon 的正常退出、驱动卸载与残留清理都未在本轮重新核实。保留原始 PML、CSV 及 reviewed/verification 证据，不删除或覆盖。**

before.json 的基线由主代理补充交接及已有工具文档提供，本侧没有重读：HKCU\Software\Sysinternals 原父键存在，Process Monitor 子键原不存在，Drivers / ServiceNames 原空。用户此前授权必要工具 C 盘写入及仅新增残留清理；本轮未 fresh 核对当前残留，基线不证明当前已无残留，也不允许误删原有父键或其他项。

给用户的当前动作**只有正常 File → Exit 关闭 Procmon**；官方控制台不动，不重启，不手动删驱动或注册表。主代理下一轮再专项只读核对退出与残留，对照 before.json，仅在既有授权内清理本次新增残留；不清系统日志，不删除采集证据。本侧不退出工具、不核残留、不清理，也不宣称清理成功。

本报告不提出第二轮切档、新的扩范围采集、重试或调参。若后续还需要另一条调查路线，必须由用户决定，不能从本报告自动升级范围。

### 11月18日当前收尾：已授权清理范围完成

同session三份`procmon-post-reboot-*-2026-11-18.json`记录主代理重启后核对、获批删除两处精确新增键及独立final验证：进程/过滤匹配0、指定目录PROCMON*.sys0、两键不存在/原父键存在，`NewResidueCleanupCompleted=true`。用户不必再退出、重启或采集；其他调查路线需用户决定。

34源码与CSV哈希同前，PML1892172字节仅元数据存在，正文未读/解析/上传、字节完整性未核验。16官方文件及Profile/UI/硬件状态未在重启后重核，旧结果仅属历史；36条分析和索引/通知/官方同步未核结论保持，非全宿主零写入审计。

## 8. 本侧交付与执行限制

初次交付记录（历史）：仅新建本报告，并同步根 README.md、根 AGENTS.md、docs/official-profile-observation-2026-11-17.md、.tools/procmon-2026-11-17/README.md，共 **5 份文档**。没有改 JSON、CSV、PML、源码、依赖或配置；没有读原 CSV/PML/官方正文、宿主查询、GUI/网络/硬件操作、测试编译、派生子任务、清理、提交或推送。文档回读检查仅限这 5 份交付，主代理随后独立回读验证。

本次（2026-11-18）仅更新上述5份已有文档并回读，引用本轮before/cleanup/final JSON及原基线；不改JSON/CSV/PML/源码，不执行编译、测试、GUI、宿主查询、网络、清理、派生、提交或推送，不写工程外。主代理已完成并独立验证已授权两键清理，本侧不重复核对外部数据。
