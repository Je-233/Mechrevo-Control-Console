# 官方 Profile 手动观察记录（2026-11-17）

### 官方UI资源限定检查已完成（2026-11-18，绑定与选择契约未核）

- 只引用主代理既有JSON：准确主msix有372条目，独立资源候选仅resources.pri，不等于没有XBF。SDK生成完整PRI转储，助手仅审查模式选择/超频设置两个内嵌资源；6796个资源名、145个markup键，声明numScopes=95而XML子树元素94，差异原因未核。
- OfficeCombox/GameCombox/TurboCombox及页面名仅为资源字符串线索；未解码XBF节点流、未取得可靠事件绑定，不推断SelectionChanged未绑定，也不证明handler、当前索引、索引起点、模式号或服务消息契约。
- 详见docs/official-ui-profile-resources-2026-11-18.md。主代理记录包/PRI哈希稳定、主DLL身份与34源码同前；未重核16官方档案/UI/Profile/硬件或Procmon/注册表，上一轮清理完成状态不变。三个Unavailable/null、124测试未运行保持。本侧仅同步四文档、不读详细XML正文；主代理已独立回读四文档，DocReviewPending=false（仅文档/证据核对，不是绑定或硬件验收），小检查止步，后续路线需另议。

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

已分析 reviewed 中边界通过的36/36条事件：均为GCUService.exe（PID7376）访问MainOption.json；CreateFile/ReadFile/CloseFile各12次，SUCCESS30、END OF FILE6，未见Write/Flush/Rename/Delete或Mode3_Profile1/2访问。12次打开均为读取已有文件，ShareMode的Write/Delete不是写删；EOF不能称保存失败。没有用户切档时间标记，不将事件时序对应Profile-2/1，不据动态读取推断选择索引、字节内容、写入通知或硬件生效。

报告已生成：docs/official-profile-dynamic-trace-2026-11-17.md。范围仅三PID、七操作及UserPofiles目录；未捕获API/IPC、其他目录或通知，无事件不证明系统范围无访问。原PML完全未读/解析/上传，过滤外进程附加元数据不审查。stopped既有16文件两次哈希稳定同采前、34源码不变；主代理追加profile-switch-analysis-verification-2026-11-17.json确认CSV哈希未变、36/36通过、16文件/34源码fresh同采前。本侧只引用证据，不重复核对；这些只是已列文件状态，非全宿主零写入审计。三个Unavailable/null不变，真实索引/保存通知/同步仍未核。

当时的收尾安排（历史，现不再要求Exit）：清理未完成，保留原PML、CSV及净化/核对证据。用户下一步仅正常File→Exit关闭Procmon，官方不动、不重启、不手动删驱动注册表；主代理下一轮再专项只读核对，对照before.json在既有授权内仅清本次新增残留，不能删原有Sysinternals父键。本侧只写5文档、不执行工具或清理，不称已退出/卸载成功；不新增采集/切档/重试/调参建议，另选路线必须用户决定。

### 用户报告采集停止，过滤事件待导出（2026-11-17，先前阶段，导出待办现已完成）

用户原话“已停止采集，已回到Profile-1，底部显示36”，非fresh GUI或完整硬件恢复。已回读`manual-capture-stopped-2026-11-17.json`：工程`profile-switch.pml`存在、134217728字节，仅Get-Item元数据，未读/解析/上传正文；大小不证明事件条数或范围。15档案+MainOption共16文件两次哈希稳定且同采前，34源码不变，当时`profile-switch-events.csv`尚不存在，现已导出并生成reviewed证据（见当前阶段）。

当时下一步（现已完成）为用户导出当前过滤后显示事件至同session CSV；保持停止，不清空/关闭/重采，不覆盖或上传PML。主代理之后仅读CSV三授权PID/UserPofiles七文件操作元数据，不读无关命令行或settings.dat/LOG正文。主代理曾联网核对说明；本侧仅改四文档，不联网/切档/采集/输入/宿主查询/测试编译。清理未完成，真实索引/保存通知/硬件同步未验证，三个Unavailable/null不变，非全宿主零写入审计。

### 手动过滤预检已记录（2026-11-17，先前阶段，未采集／等待用户手动步骤）

用户手动核对过滤：IMG-001～004记录PID3616/7376/40520、7操作WriteFile/CreateFile/ReadFile/CloseFile/FlushBuffersFile/SetRenameInformationFile/SetDispositionInformationFile及精确`C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\`目录begins with Include；默认EventClass排除Registry/Network/Process/IPC/Profiling保留。

Architecture空规则仅指导取消勾选后用户回主窗口，未单独截图复核复选框。IMG-005显示`No events (capture disabled)`/`Backed by virtual memory`，不是fresh CUA或PML写入证明。Drop Filtered Events已勾、Backing Files的Use file named及完整工程profile-switch.pml路径均为用户确认。

用户明确回复“允许”短时本地PML可能含进程路径/命令行/用户名等附加元数据；不上传原始PML，不看无关进程命令行、settings.dat或日志正文。主代理普通CIM失败后获批提升，仅fresh只读核对4个已知PID的编号/名称/路径，三官方进程及Procmon35856身份均匹配旧记录，未读命令行/内存。

主代理已生成并回读`.tools/official-read-investigation/procmon-session-2026-11-17/manual-capture-preflight-2026-11-17.json`：15官方档案+MainOption共16文件两次哈希稳定，34产品源码匹配旧基线，PML不存在。本侧仅回读此证据，不重复宿主核对。

当前Profile未fresh核实。下一步用户先确认狂飙Profile1，若不同则停下回报，不自行切回；确认后只启动一次采集，手动1→2→1、每步短暂停留，最后停采集、保留事件并回报最终Profile/事件数；助手仅观察分析，不代操作、不改参数、不压力测试或反复切档。清理未完成，非全宿主/所有组件零写入审计；三个Unavailable/null不变，真实同步/索引未验证，未编译/测试/提交。

### 指定会话已接续，窗口最小化（2026-11-17，先前阶段，未开始该轮采集）

旧会话用户已取消截图层，随后补齐三PID、UserPofiles路径及文件操作过滤并应用；历史动作见`resume-latest-minimized-2026-11-17.json`，不代表当前最终状态。本轮主代理对Procmon4000162/官方3149474各一次fresh CUA读取均报最小化，无可用激活API、不绕行；无输入、采集、切档或开停工具。新证据`resume-current-window-check-2026-11-17.json`记录34源码哈希匹配、PML不存在。仅工程文档/证据改动，无编译测试提交，清理未完成，非全宿主零写入审计。下一步仅还原已有两窗口，不必再取消截图层或重开工具，不改参数/切档/采集，再核最终过滤、事件类别、丢弃过滤事件及记录路径。正式采集前仍需澄清PML额外进程元数据范围，既有许可不自动涵盖，本轮不问许可。

### 两窗口已还原，过滤补录受截图层中断（2026-11-17，先前阶段，未采集）

以下记录主代理实况；子代理仅同步文档，不复测宿主或GUI。主代理已生成并回读`.tools/official-read-investigation/procmon-session-2026-11-17/restored-filter-interruption-2026-11-17.json`：34产品源码哈希匹配先前观察、PML不存在；非采集或完整卸载验证。

- 用户已还原两个窗口；fresh CUA窗口仍为官方3149474、Procmon4000162。官方截图显示狂飙勾选/Profile-1，AX不可用；Procmon截图显示`No events (capture disabled)`/`Backed by virtual memory`，不据此称实际PML写入已确认。
- 普通CIM失败后按流程获批提升只读核对四个精确已知进程：Bridge3616、GCUService7376、Procmon35856、UI40520，路径与上轮一致；不读命令行/进程内存，不把普通CIM失败当作进程不存在。
- 已有PID7376/WriteFile及default excludes保留。setValue选PID并填3616后，Add AX点击误报目标位于dialog而非主窗口，Raise同类错误；改用fresh dialog screenshot-1坐标Add，列表新增`PID3616 Include`，仅对话框新增，未Apply/OK。
- UI40520仅填输入栏：setValue后报not settable，改坐标文本输入成功；两次Alt+a未添加。随后fresh截图见微信截图覆盖层，定向Procmon的Escape未关闭；不重复快捷键、不控制无关微信、不保存截图。覆盖层原因不能完全排除宿主输入，不认定微信数据被读取或保存。
- 未采集/切档、开或停工具、改官方参数，过滤未最终就绪。下一步仅由用户手动取消截图层（不保存），主代理再核界面并用坐标完成；不要求再还原窗口或打开控制台。
- C盘工具设置例外历史已批准，但主代理本轮无显式C盘写入或清理，系统自行写入未全审计；清理仍未完成，未查驱动/服务/注册表，仅可清本次新增残留、不误删原有项、不清系统日志、不擅自重启。产品/三个Unavailable/null不变，124测试未运行，无新编译/网络下载/提交/工作树。本侧仅写指定四文档，不执行工具或其他宿主操作。

### 指定会话交接已读取，窗口最小化待恢复（2026-11-17，先前阶段，未开始该轮采集）

已读取会话`01a1e7e4-88b7-75b1-976f-ffaea093d733`交接及根README/AGENTS。旧会话最后有效记录已确认用户打开官方模式页、狂飙Profile-1，并在`official-ui-ready-2026-11-17.json`保存三组件身份；随后在补进程过滤时因请求图片超过50张中断，后续“继续”未执行。此前“请打开官方控制台”已完成，不再沿用为当前待办。

本轮CUA fresh窗口清单找到官方控制台3149474与工程Procmon4000162，但两次目标界面读取均返回窗口最小化；当前工具API未提供该错误提示要求的激活方法，不绕行其他UI技术。助手输入0、未启动或停止采集、未切档、未重开工具；当前Profile/采集状态未重新核实，过滤仍未完成。下一步仅请用户还原这两个已有窗口，保留狂飙Profile-1、不改参数、不开始采集，再核实时界面并补过滤。清理仍未完成，本轮不复查驱动/服务/注册表，不称已清理。

证据`.tools/official-read-investigation/procmon-session-2026-11-17/resume-window-blocker-2026-11-17.json`保存交接来源、两窗口错误、PML存在性及34产品源码哈希核对；源码全部匹配先前观察。子代理因额度限流无交付、已关闭。本轮仅新增工程内JSON及同步四文档，未改产品/Unavailable/null、未编译测试、硬件操作或提交推送，不写工程外；非全宿主零写入审计。


## Procmon已可见停止，过滤未就绪（2026-11-17，先前阶段，未采集、当时待清理）

以下按用户主代理交接及现有工程内记录同步，本侧不复测GUI或宿主。

- **受控退出及重开**：原PID28320精确工程exe经唯一实例隔离核对后，仅执行一次自带`/Terminate`。记录生成因PowerShell `true`而非`$true`出错，随后fresh进程枚举确认实例0；不称完整正常收尾或驱动卸载。用户可见许可已获，以`/NoConnect /AcceptEula /BackingFile`（完整路径双引号齐全）及`WindowStyle Normal`重开PID35856，sky唯一可见窗口4000162，底部`No events (capture disabled)`。见session目录`isolated-normal-exit-2026-11-17.json`、`visible-launch-2026-11-17.json`。
- **仅部分过滤已应用**：`Drop Filtered Events`菜单已勾核；`PID is 7376 Include`（fresh精确`C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\GCUService.exe`）及`Operation is WriteFile Include`已添加并OK。默认排除保留，包含Profiling/IPC/Process；网络按钮状态不确定，不称全部关闭。尚未添加官方UI/Bridge PID及其他操作白名单，非最终就绪。
- **只确认backing目标配置**：Backing Files对话框`Use file named`已选，完整路径`D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\official-read-investigation\procmon-session-2026-11-17\profile-switch.pml`可见；列表空、0 pending，但主状态仍`Backed by virtual memory`，实际PML写入未确认。
- **fresh文件记录**：`visible-preparation-verification-2026-11-17.json`记PID35856/WindowHandle4000162、PML false、PROCMON*.sys 0、服务键0、Process Monitor设置键true；34产品源码全部匹配基线。这是主代理最近观察，不是本侧宿主复查或完整卸载审计。工具截图及AX已在session目录，原证据不改。
- **下一步与边界**：未采集、未请用户切档；下一步仅请用户打开官方控制台并停在狂飙Profile1、不改参数，由主代理核UI+PID并完善过滤后再采集。清理未完成，无强杀/重启/系统日志删除；仍只清本次新增残留，不误删原有项。产品UI/三个Unavailable适配器及null store不变，124测试未运行。本侧只编辑指定四文档，不执行工具/测试/GUI/联网/进程注册表操作，不提交，不写工程外。

## 初始手动观察准备（先前阶段）

用户专项允许一次由用户操作官方界面、助手仅观察界面与档案变化；助手不代切档、不改Profile或偏移。本侧任务只读主代理基线：`.tools/official-read-investigation/profile-observation-baseline-2026-11-17.json`。

主代理sky fresh list_windows/get_window_state找到官方已打开唯一窗口；截图被另一窗口遮挡、AX无文本，当前模式/Profile不可辨认。未点击或activate，尚未请用户开始切换；未取得有效UI基线，未核实Profile选择。

基线15档案均StableAcrossRead=true；Mode1/2/3的Activated=true仍为Profile1，核心/显存保存值分别100/410、70/350、150/650。MainOption414字节全零，无可读索引。这些保存值不能证明界面选择或实时生效。

下一步准备请用户仅将官方窗口放到前台/SPC页，不改任何参数，待用户完成后继续；手动观察尚未完成。

本次仅更新根README.md/AGENTS.md及本报告，不复制遮挡截图，不执行脚本、重读官方文件或GUI/联网/服务/硬件/测试编译/提交推送/工作树；不加源码、工具或依赖，只写工程D盘。真实测算及官方同步未接入。

## 官方SPC可见基线（2026-11-17，继续观察，未完成）

- 本侧仅只读主代理新记录：`.tools/official-read-investigation/profile-observation-visible-2026-11-17.json`。记录时间为2026-11-17 01:26:04（北京时间）；主代理fresh list_windows/get_window_state取得无遮挡SPC设置界面，直接显示狂飙模式、Profile-1、核心150 MHz/显存650 MHz；AX仍无文本。本侧未重新读取截图。

- JPG身份来自上述JSON：`.tools/official-read-investigation/profile-observation-visible-2026-11-17.jpg`，SHA256为`8CE299857AC3EB9D8E5214A1EB7E50D0A6A063C3D880079E25E61564A6A6528F`。JSON注明PNG保存因JPEG数据URI在写入前被拒，随后将同次观察保存为jpg，未新截图；本侧未复制或修改图片。

- 本轮可见数值与Activated=true的`Mode3_Profile1.json`保存值匹配，仅是界面与保存值的数值相关性。JSON记录15档案均StableAcrossRead=true且同先前基线哈希，34产品源码同先前基线哈希；MainOption仍414字节全零，无法读取选择索引；被动接收attempt marker不变。本侧未重读官方档案、产品源码或marker。

- 本轮无助手输入（AssistantUiInputs=0）、activate、切档或改参数，也未请求或观察用户Profile切换。下一步仅请用户打开模式选择页面，以观察Profile选择控件，不选择其他模式/Profile；该下一步未在本侧执行。Profile选择规则、驱动实际生效及官方同步仍未核实，真实测算和同步未接入。

- 本侧仅写根README.md、AGENTS.md及本报告，准备历史完整保留；未GUI、联网、连接服务、调用硬件、测试/编译、获取依赖、提交推送或创建工作树，全部写入仅限工程D盘。本次文档文件级核对不等于全宿主零写入审计。

## 模式选择控件观察（2026-11-17，未完成）

用户仅打开模式选择页。主代理记录页头狂飙模式Profile-1，仅狂飙勾选；三行下拉均为Profile-1，办公/游戏视觉灰暗、狂飙活跃。上方配置文本框及确定按钮用途未知未点击。证据为`.tools/official-read-investigation/profile-mode-selection-2026-11-17.json`及同目录`profile-mode-selection-2026-11-17.jpg`，图片路径据JSON，本侧不读图。AX无文本，助手0输入/无切档；JSON记录15档案/34源码哈希、marker不变，MainOption414字节全零。下一步仅请用户展开狂飙下拉，不选Profile、不点上方确定/极致冷却，未执行。选择规则及驱动生效仍未知，同步未实现。本侧仅三文档写入工程D盘，未GUI/官方文件读取、测试编译/联网/提交或工作树。

## 狂飙Profile下拉列表观察（2026-11-17，列表观察完成）

只读主代理新证据：`.tools/official-read-investigation/profile-dropdown-expanded-2026-11-17.json`。用户仅展开狂飙下拉，列表Profile-1～5、Profile-1高亮，页头仍为狂飙模式Profile-1；助手0输入，未切档。JSON记录15官方档案/34源码哈希与上一阶段一致，MainOption414字节全零且哈希不变，marker不变。仅列表观察完成，选择规则、保存通知及驱动生效未核，同步未接入。下一步尚未执行：需询问用户是否愿意自行临时选择狂飙Profile-2，可能应用已有功耗/风扇/GPU参数，再看SPC及档案变化；尚未获本轮切档许可，未切换或恢复，助手不代操作。本侧仅三文档写入工程内，未GUI、读图/官方文件、测试编译/联网/官方DLL/服务/硬件/提交推送或新工作树。

## 用户临时选择狂飙Profile-2观察（2026-11-17，未观察恢复）

只读新证据：`.tools/official-read-investigation/profile2-switch-observation-2026-11-17.json`。用户已同意并自行临时选择狂飙Profile-2，提供的SPC截图显示该Profile、CPU长时/短时65W、PL4 145W及GPU核心/显存0/0 MHz；这是用户截图，非助手实时GUI，助手未操作。

15档中仅Mode3_Profile2.json哈希变化；已比较字段中仅Activated由false变true，未比较完整旧正文，不能称完整差异只有此字段。Mode3_Profile1哈希不变，仍Activated=true、核心/显存150/650。现4份Activated=true：Mode1_Profile1、Mode2_Profile1、Mode3_Profile1及Mode3_Profile2；同一模式也可有多个，不能据此唯一选择当前Profile，不猜Activated语义或认定模式映射已核。JSON记录全部49项（15档/34源码）两次哈希稳定，MainOption414字节全零且哈希不变，marker不变。已读CPU/GPU保存数值与截图吻合，不等于驱动生效或通知契约；选择规则/保存通知/驱动生效仍未核，产品仍Unavailable/null，同步未接入。

恢复未观察，下一步请用户自行切回狂飙Profile-1后提供截图/回复，再由主代理只读核对；本侧未执行下一步，不称已恢复或硬件测试通过。仅三文档写入工程内，未读图/官方文件、GUI、测试编译、网络/服务/硬件、提交推送或新工作树。

## 用户切回狂飙Profile-1观察（2026-11-17，先前阶段，仅UI返回）

依据`.tools/official-read-investigation/`内`profile1-return-observation-2026-11-17.json`与`profile1-return-whisper-difference-2026-11-17.json`：用户SPC截图显示狂飙Profile-1、偏移150/650 MHz、短时CPU80W、PL4 165W；最上CPU栏80W的标题被裁切，不单凭截图断言长时。51项（15档/34源码/MainOption/marker）两次哈希稳定；较Profile-2阶段仅Mode3_Profile1哈希变化，34源码不变，MainOption414字节全零、marker不变。

Profile1/2仍同时Activated=true，Profile2的Activated变化未恢复。Profile1的GPU.WhisperModeSwitch由0变1；主代理仅在内存对当前完整字节做唯一1→0替换，候选SHA256精确匹配前轮整文件，隔离该整文件差异，未写官方。是否用户操作或官方切档副作用未知，驱动效果未证；仅UI回Profile-1/偏移显示返回，不称完整设置或硬件恢复，产品Unavailable/null不变。下一步先问用户切回时是否改了Whisper Mode（显卡静音），确认后再考虑不同来源的只读选择索引/通知调查；不要求继续切档，不视为其他操作许可，助手不自动改回。本侧仅文档同步。

## 用户澄清与索引证据复核（2026-11-17，先前阶段，索引未核）

用户明确Whisper Mode更改过且截图不全，按用户说明记录为手动修改，不归因切Profile副作用，不自动改回；历史段落保留当时的未知状态。

已完成范围仅据既有记录：安装树命名筛选只见MainOption及15档，官方包LocalState/RoamingState枚举时为空；Settings下settings.dat、settings.dat.LOG1/LOG2及roaming.lock仅枚举名称，未读内容，不能证明存有索引。四管理器均有m_path、MainOption读写与索引设置声明；GamingProfileIndex、OfficeProfileIndex、TurboProfileIndex为公开UInt32，主代理复核既有清单698–700行也仅确认名称，非实际值。当前管理器、索引值及映射未知，Bridge的CurrentProfile属于NetFwTypeLib.INetFwPolicy防火墙接口，排除；不重跑reader。

官方主DLL仅检索上述三索引名及MainOption、OperatingMode五个已知名称的Node动作，上轮因自动审批高峰基础设施故障未执行；用户继续后本轮只重试同一动作1次，同样因高峰stream disconnected未执行。不是安全拒绝判断，不换工具绕过，不再重试官方读取；需审批恢复后再继续，当前索引与保存通知仍未核实。

本侧只读.tools/official-read-investigation/下profile-index-file-candidates-2026-11-17.json、profile-index-existing-evidence-review-2026-11-17.json和profile-index-client-read-retry-2026-11-17.json；新增重试证据SHA256与用户提供值一致。仅编辑根README.md、AGENTS.md及本报告并回读核验；产品UI/Unavailable/null未改，未编译测试、GUI、服务硬件、注册表、凭据、联网、提交推送或工作树。仅文档及输入文件核对，不代表全宿主零写入审计。

## 官方主DLL索引名称检索完成（2026-11-17，先前阶段，实际索引未核）

已读取指定旧会话 `01a1de40-5b28-7811-ba61-08c908788427` 的最后记录，未启动另一CLI或修改旧会话。旧轮Node只读检查未执行，本轮沿用同一路线成功；旧未执行证据保留，不回写为成功。新结果：`.tools/official-read-investigation/profile-index-client-names-completed-2026-11-17.json`；独立证据审查：`docs/official-profile-index-evidence-audit-2026-11-17.md`。

| 白名单名称 | UTF-8子串次数 | UTF-16LE子串次数 |
| --- | ---: | ---: |
| GamingProfileIndex | 5 | 1 |
| OfficeProfileIndex | 5 | 1 |
| TurboProfileIndex | 5 | 1 |
| MainOption | 0 | 0 |
| OperatingMode | 3 | 1 |

三个索引对应的 get_、set_ UTF-8片段各1次，已包含在上述5次内；不是额外方法计数，也没有核实函数体。已限定检索同名backing-field片段，未命中不能排除其他编译表示。仅复用与主DLL同哈希的native-main-result-2026-11-16.json区段记录：UTF-8命中在.rdata，UTF-16LE命中在.data；磁盘FileOffset/RVA不等于运行地址，.data名称不等于当前索引值或设置存储位置。MainOption无命中不能证明没有该配置。

主DLL与既有身份、PE记录一致，两次读取哈希稳定；34产品源码与profile1-return-observation-2026-11-17.json记录一致。文件整段只作为数据读取，仅提取白名单名字/同名变体及位置，不输出其他字面量或原始二进制，不加载执行官方程序。未读settings.dat/LOG内容、凭据、注册表或进程内存，未GUI/切档、连接服务、调用硬件、编译测试、安装、提交推送或新建工作树；写入仅限工程D盘。此为有界文件核对，不代表全宿主零写入审计。

本轮完成的是原来待执行的名称检查及证据复核，不是实际Profile读取或双向同步。实际索引、起点、当前管理器、读取/写入调用、存储及保存通知仍待核实；UI、三个Unavailable适配器与null store不变，不硬编码截图值或Activated规则。下一阶段应先限定追踪这些索引的读取与持久化调用，仅凭当前名称不得接入产品；不沿用已消耗的服务连接或切档许可。

## 受控动态跟踪准备（2026-11-17，先前阶段，尚未采集）

用户明确允许一次受控动态跟踪：用户手动狂飙Profile-1→2→1，助手仅监测；这不等于允许助手代切档、压力测试、读取凭据、重连已拒绝MQTT或向工程外写入。准备证据见 `.tools/official-read-investigation/profile-dynamic-trace-preparation-2026-11-17.json`。

### 本机已完成检查

- PATH已提供logman、tracerpt、wpr、wevtutil；Procmon不在PATH，D:/Tools/Sysinternals/Procmon64.exe、D:/Tools/Procmon/Procmon64.exe、C:/Program Files/Sysinternals/Procmon64.exe三个精确候选不存在。仅限这些已查位置，不能宣称整机没安装。
- logman create trace帮助成功显示但帮助命令退出1；-pf明确为provider清单，-ets不保存/调度collector，不代表不产生日志；默认日志位置在系统盘，不能使用。Kernel-File和Kernel-Registry两个provider查询成功，仅证明provider已登记，不证明有采集权限。
- wpr -help start退出0，支持-recordtempto，但参数存在不证明全部系统写入均可限定工程目录。
- sky.list_windows未找到官方路径窗口；Get-Process限定GamingCenter3_Cross、GCUService、GCUBridge、SystrayComponent、SystrayExtensionService同样无匹配。只查名称/路径/PID/窗口句柄，不读命令行或进程内存；这是当时已查范围内未定位目标，不断言全部官方组件停止。

### 采集范围与工具副作用复核

子代理仅查Microsoft公开文档，未运行工具/写文件；主代理回读关键官方页面。logman没有已证实的采集端PID参数；ETW的EVENT_FILTER_TYPE_PID是启用指定用户态进程中provider的过滤，提供该过滤时不启用内核驱动注册的同一provider，不能把它当作通用内核文件/注册表操作发起PID筛选。不能为了避开这一限制默认采集全部宿主事件再保存过滤结果。

Microsoft列出Procmon版本相关驱动位于SystemRoot/System32/drivers/PROCMON*.sys，故在此系统运行可能涉及C盘驱动文件；普通显示过滤也不等于未采集隐藏事件。当前没有放开工程外写入例外，未下载或启动它。WPR标准File/Registry配置范围较广，不能据此保证只收目标进程或仅含路径/键名；本轮没有开启WPR/logman会话，不停止他人会话、不修改provider配置。

复核来源（只读取说明，不执行页面命令）：
- https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/logman-create-trace
- https://learn.microsoft.com/en-us/windows/win32/api/evntprov/ns-evntprov-event_filter_descriptor
- https://learn.microsoft.com/en-us/sysinternals/downloads/procmon
- https://learn.microsoft.com/en-us/windows/dev-drive/#filters-for-common-scenarios
- https://learn.microsoft.com/en-us/windows-hardware/test/wpt/built-in-recording-profiles
- https://learn.microsoft.com/en-us/windows-hardware/test/wpt/wpr-command-line-options

### 当前结果与下一步

TraceSessionStarted=false、UserSwitchRequested=false、AssistantGUIInputs=0；尚未消耗正式1→2→1观察步骤。未启动官方程序、安装驱动、采集全机事件、连接官方服务/硬件、编译或测试，产品源码/UI及Unavailable/null不改。准备记录不是有效动态索引证据，也不是全宿主零写入审计。

下一步需先确认可接受的跟踪工具副作用。若考虑临时运行Microsoft Process Monitor，需要用户另行明确允许其可能产生的C盘系统驱动及设置写入；工具与跟踪记录仍须留在工程，并先核实采集过滤/保存范围、生命周期和收尾方式。没有该许可就不启动工具或请用户切档。目标程序也需由用户手动打开，待确定采集就绪后才发起Profile切换。

## Procmon隐藏启动与可见确认门槛（2026-11-17，先前阶段，未采集、当时待清理）

本侧仅回读主代理的四项工程内证据：`.tools/official-read-investigation/procmon-session-2026-11-17/`下`before.json`、`tool-acquisition.json`、`launch.json`、`launch-observation.json`及工具README，不重新查询宿主或操作工具。主代理最新Session观察按用户交接记录，未在本侧复测。

- **许可与清理边界**：用户已明确允许临时Procmon必要的C盘驱动/工具设置写入，并要求仅清本轮新增残留，原有项不得误删，不清系统日志、不擅自重启。此前“尚无例外许可”的正文保留为历史，不作为当前许可状态；这不是本侧写C盘或执行清理的许可扩展。
- **清理基线**：`before.json`记录Procmon驱动文件0、服务键0；HKCU\Software\Sysinternals原已存在，但其Process Monitor工具设置键原不存在。后续清理须对照基线，不能删除原有Sysinternals父键或其他工具设置。
- **工具获取**：主代理在批准网络后把Microsoft官方ZIP下载到工程`.tools/downloads/ProcessMonitor-2026-11-17-approved.zip`，仅提取64位`Procmon64.exe`与`Eula.txt`到`.tools/procmon-2026-11-17/`；版本4.13、Authenticode签名Valid/Microsoft Corporation已由主代理核实，本侧未重新验签。包内无CHM；内嵌帮助说明`/NoConnect`禁止启动时自动捕获，`/NoFilter`不用，帮助语义不替代完整实时UI验收。
- **启动记录**：主代理获准使用`Start-Process -WindowStyle Hidden -Verb RunAs`，参数为`/NoConnect /AcceptEula /BackingFile`及工程内完整新路径`D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\official-read-investigation\procmon-session-2026-11-17\profile-switch.pml`，返回PID28320；TEMP/TMP定向该工程会话目录。`CaptureRequested=false`、`UserProfileSwitchRequested=false`，本侧没有执行启动。
- **准确进程/窗口状态**：主代理sky list_windows/list_apps无Procmon可见窗口，普通沙箱Get-Process无匹配不能证明进程不存在；提升读取已精确找到PID28320及上述工程exe，MainWindowHandle=0。用户最新交接补充：主代理在danger-full-access下直接查询仍为PID28320、Session1、Window0，主代理自身也为Session1，未开启采集；界面仍不可访问/未核。
- **Outcome更正**：用户说明早先`Outcome`曾写成target not found，与Processes列表不一致，不采用该旧字段为结论。本侧回读时该字段已由主代理修正，与Processes列表一致：提升查询已找到精确进程，但sky未暴露目标窗口。本侧不修改证据。
- **最后残留观察**：`launch-observation.json`记录驱动文件0、服务键0、新工具设置键true、PMLExists=false。这些只是最后一次观察，不能据此保证完整实时捕获状态或全宿主零写入。工具最后仍运行，未确认退出，尚未清理，不能写成已退出/已清理。
- **下一步未执行**：必须先由用户明确同意可见交互窗口，再由主代理显示工具以核实过滤、记录范围及停止捕获状态；目前尚未获该明确要求，显示未完成。没有发起采集或用户Profile切档，不重复启动，不擅自显示、退出或清理工具。

本轮仅同步根README.md、AGENTS.md、本报告与`.tools/procmon-2026-11-17/README.md`并回读确认；历史正文保留，源码/原证据不改。未网络、GUI、注册表/进程查询、编译测试、执行官方组件或Procmon、建工作树、提交推送，不写C盘或工程外。实际Profile索引、映射和保存通知仍未核，产品UI/三个Unavailable适配器及null store保持。
