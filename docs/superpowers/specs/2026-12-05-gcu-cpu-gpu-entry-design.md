# 后台CPU接入CPU→GPU共同入口的离线设计

日期：2026-12-05。状态：用户已确认设计和[离线实施计划](../plans/2026-12-05-gcu-cpu-gpu-entry.md)；新增接口、格式及启动适配已完成离线实现，48项C#定向回归、138项PS回归及四项目Release通过。唯一独立审查的两项问题已同波修复并通过回归，详见[实施报告](../../../.tools/gcu-joint-entry-20261205/result-report.md)。没有新正式包执行或现场验证。

独立[可实施性检查](../../../.tools/gcu-joint-design-20261205/builder-check.md)已完成，未发现规划前必须补答的重要问题；这不是实现验证结论。

## 1. 目标与范围

将现有共同测量入口的CPU阶段改接已完成一次完整验证的后台GCU链路。一次操作先运行游戏档索引0、75 W的CPU阶段（4套预热、3套计分，每套monster、junkshop、classroom），待负载退出、资源清理和原80/80/165 W恢复全部确认，并可靠保存CPU检查点后，才启动现有GPU阶段。用户正常停止或关闭应用时，等待当前阶段收尾。

CPU温控沿用现有实现：首套开始前温度>80°C拒绝，采样发现≥95°C停止，单套内≥90°C持续10秒停止；持续时间不跨套累计。首套温度检查可能发生在75 W已经应用之后，因此温停/起温拒绝也必须走原有清理和条件恢复，不能当作未写功耗。

CPU与GPU共用RunId，分别保留CaptureId、分数单位和原始记录。CPU失败不启动GPU，GPU失败仍保留已经完成的CPU结果；不完整共同结果不用于推荐。后台功耗操作不打开或跳转官方控制台。

本项保留固定75 W和现有Direct3D GPU工作负载，不增加多档扫描、GPU调频、真实平均频率、正式推荐或自动故障重试。旧窗口来源记录和恢复复核继续可读；不把后台来源包装成旧窗口验证成功，不升级正式IHardwareSession能力。独立恢复仍是另行处理的已有工具，不在本项新增一键恢复功能。

## 2. 已核实的基础与方案选择

源码核对分别见[共同入口契约](../../../.tools/gcu-joint-design-20261205/frontend-contract.md)和[后台契约](../../../.tools/gcu-joint-design-20261205/backend-contract.md)。11c2870c包的[既有执行报告](../../../.tools/gcu-pl1-control/acceptance-11c2870c97254ebf800da05661f8062a/result-report.md)证明一次7套21场景完整、清理及恢复成功；它不是新链路已经接通的证明，也不能复用已消费的包或许可。

| 接法 | 实际代价 | 本设计选择 |
| --- | --- | --- |
| 复用PS控制流程，C#增加启动和结果适配 | 保留已核实的身份、全档比较、协议、清理与条件恢复；补齐跨进程停止和共同文件顺序 | 采用。与本轮用户接受的接线目标一致，下面具体接口是工程建议 |
| 将MQTT、整档核对与恢复重写到C# | 再实现一套已有控制规则，扩大实机重新验证范围 | 本项不采用 |
| 继续共同入口的官方窗口操作 | 复用旧GamePl1Result方便，但仍依赖官方窗口 | 与用户明确的后台操作要求不符 |

接线前的约束：旧App先写共同`running` JSON，而PS的RunPrepared随后检查全部共同历史，该JSON会阻止它自己的启动。worker本身没有第二次共同历史检查。后台分支已改变共同文件的首次发布时机，保持PS的完整历史检查，不增加当前RunId豁免。

## 3. 职责和编号

| 所有者 | 接线后职责 |
| --- | --- |
| WinUI ViewModel / CpuGpuMeasurementRunner | 互斥、历史检查、进度、正常停止/退出等待、共同文件保存、来源明确的展示 |
| CpuControl.Windows中的新GcuCpuAppStage及窄启动分支 | 普通权限准备、一处隐藏提权、工程内环境和输出、传递停止、等待整个PS进程退出；不自行控制功耗 |
| 既有Invoke-GcuCpuDiagnostic / CpuPackage / SessionRunner | 包与全部历史核验、launch.once、唯一GCU会话、75 W、CPU worker、退出/清理核实、条件80 W恢复、完整收尾 |
| Core中的GcuDiagnosticHistory读取边界 | 包/原件/摘要/身份/清理/恢复及独立恢复的统一文件核验 |
| Core中的纯CPU清单读取器 | 共享CPU清单身份、完整性与成绩投影，不访问硬件 |
| 既有GpuAppStage | 当前设置下的GPU采集、验证、独立原件和清理 |

共同RunId = PackageId = 后台RunId。App为新操作生成一次非空RunId，使用已有`-Prepare -PackageId`参数准备新包，不增加PS编号映射。CPU CaptureId继续由PS在Applied后生成；GPU另生成CaptureId；二者不能相等或等于RunId。不选择“最近的manifest”，只读取绑定链指向的文件。

本项正常入口只生成并执行本次新包，不提供选择旧包重跑的产品选项。已有Prepare/RunPrepared的固定参数继续是内部边界。

## 4. 启动、取消和保存的确定顺序

```mermaid
flowchart TD
    A[App检查全部历史与保存位置] --> B[预留本次staging文件并Prepare新包]
    B --> C[一次隐藏提权启动窄助手]
    C --> D[PS核验包和全部历史后创建launch.once]
    D --> E[核对80 W基线并请求75 W]
    E --> F[CPU 4预热与3计分]
    F --> G[等待worker退出并核实资源清理]
    G --> H[按既有条件恢复并核对80 W]
    H --> I[完整PS收尾并退出]
    I --> J[只文件边界核验本轮全部证据]
    J --> K{CPU完整成功且未取消}
    K -- 否 --> L[保存失败或取消事实并结束]
    K -- 是 --> M[发布并Flush共同CPU检查点]
    M --> N[现有GPU阶段]
    N --> O[保存共同终态]
```

图示为正常路径，任一失败遵循以下规则，不表示清理未知时仍会恢复。

### 4.1 启动前与共同文件预留

1. ViewModel保留现有互斥和全局历史检查。检查包括旧共同记录、GCU诊断和已启动独立恢复；任何恢复未知、无法读取或绑定不符继续阻止。启动前取消则结束，不提权。
2. 在既有`outputs/cpu-gpu`下以CreateNew创建`staging/<RunId:N>/result.pending`，写入最小启动描述并Flush，验证可写；检查最终`<RunId:D>.json`尚不存在（沿用现有ResultPath的带连字符文件名）。staging不是共同结果，不在根目录`*.json`枚举范围中。它不得伪装硬件成功或成为忽略失败历史的依据。
3. 普通权限下运行现有Prepare纯文件路径并绑定本次编号/包摘要。失败保留staging错误，不启动设备流程；无自动重试。CPU尚在运行时，App进度只保留内存；持久运行事实由PS的包、launch和results承担。
4. 不在CPU启动前发布共同`running` JSON，也不预建GCU的`results/<RunId>`。前者造成自锁，后者会产生孤立运行记录。

staging目录由App建立并继承当前工程目录权限，便于提权助手写日志及普通权限App读取。staging残留本身不阻止新测量；一旦PS写了launch.once，现有GCU历史必须根据原件决定能否继续。不能用“没有共同JSON”推断没有硬件操作。

### 4.2 复用Windows助手，新增一个固定分支

在既有`PerformanceTuner.CpuControl.Windows`可执行文件增加固定后台CPU分支，由新GcuCpuAppStage用`ShellExecute/runas/Hidden`启动一次。参数仅为本次编号、包SHA和既定停止标识；脚本、宿主和所有输出路径由工程内固定规则产生，不接受任意命令、可执行路径或凭据。该分支不调用OfficialGamePl1Window，也不落入旧PL1入口。

提权助手启动固定PowerShell宿主，使用`-NoProfile -NonInteractive -File`调用`Invoke-GcuCpuDiagnostic.ps1 -RunPrepared … -ExpectedSha256 …`，以参数数组传递，设置工作目录及TEMP/TMP/DOTNET等现有缓存变量到工程内；内部重定向stdout/stderr到本次staging。ShellExecute本身不承担标准流重定向。复用已有项目依赖，不另建通用服务或包装框架，不将已消费的acceptance/Run-Once作为产品依赖。

启动器自身及所需新DLL/运行时加入新固定输入；实现阶段确认Prepare与助手共同使用同一构建组。旧固件读取的四个可信DLL没有改动需要时继续使用原`.build/rr`及其SHA/MVID约束。

UAC拒绝、创建进程失败、包失配或历史阻止均不自动重试。未产生PS launch.once时只保存staging中的启动失败/取消，不创建一条永久阻止历史的共同running记录。若launch是否发生无法核实，则明确报告未知；全局读取错误继续阻止，不能断言零写。

### 4.3 正常停止与异常退出

App在提权前建立本轮命名停止事件，名称与PS→worker既有事件分开。Stop和正常关闭锁存并发出停止请求，返回原运行任务继续等待。助手在开始PS前检查事件；若已停止，则不调用RunPrepared。PS已启动后，助手等`results/<RunId>/started.once`确实存在才写既有cancel.request，且只发一次；不能提前创建该目录。

停止恰逢启动时，PS可能已经进入75 W流程，此时沿原取消/清理/条件恢复收尾，不承诺绝对零写。助手继续等待PS真实退出并完成日志收尾；App继续等待助手。取消token不得中断上述退出等待，也不得用Kill、Ctrl+C或关闭工作窗口代替正常停止。

PS传给worker的parentPid仍是PS自己的PID；不能改成App或外层助手。worker停止、清理成功并不代表PS恢复和落盘已结束。

本设计采用的最小异常退出政策：App被强杀时不主动杀死独立助手/PS，已启动流程继续自行完成或按既有条件停止/恢复，GPU不会由后台自行启动。助手保留其已打开的停止事件句柄；App消失不使其退出。PS或系统被强杀不保证恢复，缺终态保持历史阻止。正常关闭仍必须停止并等待；不另加监护服务或“必定恢复”承诺。助手异常退出、PS退出状态未知时也不得进入GPU，UI保留未知事实供重新只读检查。

### 4.4 CPU结束后的首次共同发布

等待整个PS入口退出，随后读取包启动终态、Finished/completion、cpu-diagnostic以及完整绑定链。不能以worker-result出现、退出码0、文件夹存在或全局历史allowed=true代替CPU成功。

有可信CPU终态时，以其真实来源生成新共同记录；完整成功保存`cpu_completed`，失败/取消保存对应终态。用已预留的pending文件写完整内容、Flush(true)，再无覆盖地发布最终JSON。首次发布若发现同名文件或任何保存错误，停止本轮且不启动GPU，保留PS原件及pending。后续GPU更新复用现有`.pending + Flush(true) + File.Move(overwrite)`，但仅更新本次已认领的共同记录。

已经launch但原件缺失或损坏时，允许保存带本次包引用和安全错误的`failed`记录；其证据状态为未核实，不能填入成绩/清理/恢复成功。共同读取仍阻止。未launch的启动失败不伪造GCU CPU阶段。

收尾实现补充：未核实共同记录只接受failed/cancelled、最小RunId/包摘要引用和无成功事实的形状；具体启动错误留在共同结果。重读可显示同包后来完整收尾的原件事实，原失败状态与磁盘字节保持，不自动GPU；缺失、损坏或错误摘要不能解除阻止。已核实投影仍严格比较原件。staging的startup-result仅在没有同包launch、收尾或结果目录时表示未启动，有实际启动事实则优先按绑定包重新核验。

App在CPU安全结束后、发布共同文件前退出：PS原件仍是事实来源。重启不自动接续GPU；已有全局GCU历史负责安全判定。利用本次staging编号只读显示“后台CPU已结束，共同记录未完成”及可用摘要，不自动补写或续跑；本项不新增历史导入按钮。

## 5. 数据格式与单一文件读取边界

### 5.1 共同格式2

旧FormatVersion=1及旧`Cpu: GamePl1Result`读取、恢复回执和验证条件完整保留。新后台共同结果写FormatVersion=2，`Cpu=null`，新增可空`GcuCpu`字段。版本2要求唯一后台来源；两种CPU字段同时存在、缺少必要来源或把后台路径放进旧Cpu字段均拒绝。新格式不回写旧历史。

`GcuCpuStageResult`是后台专用结果，不继承或伪造GamePl1Result。它至少承载以下事实；精确成员名称和可空类型由实施计划确定，含义不能改变：

| 事实 | 来源和空值含义 |
| --- | --- |
| 固定kind、RunId/PackageId、package SHA | kind为gcu_service_diagnostic；编号必须等于共同请求；包摘要绑定本次原字节 |
| 本轮原件引用 | 工程内相对路径及SHA；引用package/launch终态、completion、cpu-diagnostic、worker及manifest，沿现有清单解析；绝不接受任意外部路径 |
| CaptureId | 只能取本轮真实请求/worker；未启动worker时为null |
| 原CPU状态与安全错误 | 本次原始成功/失败/取消、PS退出信息和受限错误分类；未核实与正常失败区分 |
| 清理和恢复事实 | 区分未启动、已确认、未确认；原recovery状态照实保存，不以测量失败改写清理事实 |
| Measurement | 复用Core的GamePl1Measurement及轮/场景纯DTO；可包含可核实的部分事实，但无完整成绩时Mean为null，不补0 |

存盘的投影便于展示，不能单凭其中的`cleanupConfirmed`或`recovery`放行。首次导入与每次历史重读都经同一文件边界核验其原件；这是跨时间重新读取外部数据，不是内部层层检查。共同文件的编号/来源/保存投影要与本次读取一致；调用方使用类型化结果，不再各自解析JSON。

### 5.2 复用GcuDiagnosticHistory，不复制安全判据

在现有所有者中暴露“读取指定已启动RunId”的入口，提取共享的私有读取结果供全局CheckAsync和共同reader使用。完整保留包/launch、Finished与completion一致、Protocol、状态观察、整档字节/摘要、请求→Applied→worker→manifest、文件清单和资源清理的现有验证。新入口不是全局历史的RunId豁免，也不把“恢复安全”重命名为“测量成功”。

读取结果分别表达：证据是否可信、CPU是否完整、恢复是否安全及原因。有关联损坏或未收尾时，不返回可供GPU使用的成功阶段；已确认清理但测量不完整时，保留清理事实和原失败，供现有条件恢复/历史规则使用。

### 5.3 成绩解析的依赖方向

Core不能反向依赖CPU校准器。选择在Core增加一个纯文件/JSON的CPU清单读取器：把现有BlenderCpuStageReport中与来源、七轮/三场景、汇总及计分证据有关的解析和验证移入共享边界，返回既有GamePl1Measurement及明确完整性结果。保留温停、计分时钟、渲染窗口和当前错误语义，不只检查七个数组元素或正数。

BlenderCpuStageReport继续负责Markdown展示，`--validate-gcu-cpu-manifest`与共同读取均调用这一边界；不能保留两份独立且可能漂移的完整性判定。有关校准器类型的展示代码留在原项目，不搬迁整个报告模块或整个采集trace。移动后的纯数据依赖只能位于Core或现有下层类型中；实施计划先确定需要移动的最小解析段和相关测试，再写适配。

计划核对补充：现有计分QPC与逐核覆盖的一部分诊断只影响报告说明，不决定completeRecord；保留这种区别，不因抽取解析新增成功条件。共享的是原有严格解析/完整性规则，专属诊断展示仍在报告中；平均频率仍未知。

GamePl1Measurement里的成绩共用条件从CpuGpuMeasurement.CpuFailure就近提取为纯函数，供旧窗口来源和后台来源调用；两者控制/恢复条件仍分开。内存trace→旧DTO的既有Summarize可以保留，不能把序列化再反序列化作为内部调用方式。

## 6. 何时可以开始GPU

新后台CPU路径必须同时满足：

1. 本次包、编号、范围、全部原件关联和manifest有效，CPU独立CaptureId匹配；助手确认完整PS退出。
2. 控制终态为`diagnostic_completed`，本轮恢复为`observed_original`，`closed/evidenceComplete=true`。
3. work的`started/settled/cleanupConfirmed/measurementCompleted=true`、`cancelled=false`，控制、work和worker错误为空，sessionError=null。
4. 已有身份、七轮顺序、21场景、计分/温控/渲染窗口与汇总判据全部通过；四预热不计入均值，三计分提供有效成绩。
5. App没有锁存停止，共同CPU检查点已经可靠发布；进入GPU前再次观察停止标志。保存失败或取消不启动GPU。

`observed_original_without_restore`、仅全局历史允许继续、worker退出码0、后来取得的独立恢复成功，都不足以让这一次CPU转为完整成功。后台独立恢复解决后续历史是否可继续，不补CPU成绩、不改变旧失败状态，也不自动续跑GPU。

GPU沿用当前GpuAppStage及其完整窗口、最后批次验证、关闭证据。CPU与GPU各自独立原件和单位，GPU失败保留CPU检查点；只有两阶段均成功且保存完成才显示共同完成。CPU samples/min与GPU批次/秒不相加、不当作游戏FPS，实际平均频率继续null。

## 7. 历史与展示

共同reader新增版本2分支，并调用指定运行的共享GCU读取边界；版本1路径和旧窗口恢复规则不放宽。App启动和写前检查仍覆盖所有历史；PS运行前也用同一新版Core的历史CLI检查，不能继续绑定不懂版本2的旧DLL。

后台历史安全与测量完整性分开：测量失败但清理和恢复可信可允许未来新操作，当前共同结果仍failed/cancelled。CPU曾恢复未知、后来取得有效独立恢复时，两个reader都按同一RunId、原件SHA和独立CheckId规则重新采纳。独立恢复只改变本次读取的“恢复已复核”状态；旧CPU原recovery和共同失败字节保持。撤销/缺失/不匹配的恢复证据在重启或新一次写前检查重新阻止。旧窗口回执不能用于后台来源。

新来源CPU完成、GPU阶段中断的`cpu_completed`检查点应显示“CPU完成，共同测量未完成”。CPU已确认恢复的事实与GPU是否完整分别核验，沿用现有GPU收尾判据；不将未取得GPU结果解释为共同成功，不自动续跑。

界面复用当前入口、停止、只读加载和退出等待。阶段文字为“准备CPU / CPU测量 / CPU清理与恢复 / 保存CPU / GPU测量 / 保存结果”。后台结果明确显示来源、恢复与清理状态、两阶段成绩和单位。未完整时显示具体缺失阶段，不能显示可推荐结果。

旧“只读复核原功耗”按钮只对满足既有条件的窗口来源记录使用；后台失败显示需按原RunId处理的恢复提示，不要求打开SPC页面，不调用旧窗口复核。安全sessionError可展示stage/category/exceptionType/scriptFile basename/lineNumber；worker原始堆栈留在原件，不直接拼到用户状态文字。

## 8. 预计改动位置和构建约束

| 位置 | 必需改动 |
| --- | --- |
| Core/CpuGpuMeasurement.cs、CpuGpuHistoryReader.cs | 后台专用结果、共同格式2、来源分别验证、共用成绩条件、CPU终态检查点→GPU |
| Core/GcuDiagnosticHistory.cs及Recovery部分 | 暴露指定run的共享读取结果，保持全局历史及独立恢复判据 |
| Core中的新CPU清单读取器；校准器BlenderCpuStageReport/BlenderGcuDiagnostic | 共享纯解析/完整性/成绩投影，维持单向依赖和原有CLI语义 |
| CpuControl.Windows/Program.cs、CpuGpuStageHost.cs及新GcuCpuAppStage | 新固定后台分支、一次提权、停止事件桥接、等待PS、工程内日志与环境 |
| App/CpuGpuMeasurementRunner.cs、MainWindow.xaml.cs、MainViewModel.CpuGpu.cs及文字展示 | 替换共同CPU委托、延后首次共同发布、两种来源显示和关闭等待 |
| .tools/gcu-pl1-control/MeasurementHistory.ps1、CpuPackage/固定输入枚举 | 绑定新版CPU/历史DLL、启动适配及运行依赖；Prepare/RunPrepared核心顺序保持 |
| tests现有共同流程、ViewModel、历史、后台、清单用例及相应PS用例 | 覆盖下面的实际接点；复用已有夹具和注入进程边界 |

实现完成后使用新的工程内构建目录，保留`.build/grh`、`.build/rr`、已执行包与全部原件。11c的5778项是脚本/DLL/运行时/资源，不含App/Core的.cs源码；不能声称只改.cs就必然使旧包失配。新包必须绑定本次真正执行的新产物，不能仅修改路径说明。正式打包、现场范围和一次许可在实现验证后另定。

## 9. 必要离线验收

| 情形 | 必须观察到的结果 |
| --- | --- |
| 完整假后台CPU | 包编号=共同RunId、独立CaptureId；完整PS终态后才发布CPU检查点，保存成功后GPU恰好一次 |
| 历史自锁 | CPU启动前根共同JSON尚不存在，RunPrepared仍检查全部历史；其他未恢复run照常阻止，无skip参数 |
| 启动失败/UAC拒绝/启动前取消 | 不调用设备适配；无假running共同记录或预建GCU results；保留启动错误 |
| 运行中正常停止/正常退出 | 请求停止后继续等待worker、清理、恢复及PS退出；从不Kill、不提前进入GPU |
| 取消发生于UAC或started.once前后 | 已锁存请求送到正确本轮；不抢先创建results；已启动则有条件收尾，不谎称零写 |
| worker结束而PS仍恢复/写盘 | App不结束、不发布成功、不启动GPU |
| 测量不完整但清理恢复成功 | 保存原失败和清理/恢复事实，无完整分数、无GPU；未来历史按现有规则判断 |
| 清理/恢复未知或原件关联损坏 | 保持阻止；不接受exit0、summary布尔值或另一run的恢复证据 |
| 初次保存失败/同名碰撞/GPU失败 | 前两者GPU零次且保留后台原件；后者保留CPU检查点，结果不是共同完成 |
| 旧格式1、新格式2和重启 | 旧记录规则保持；来源混用/跨run/跨CaptureId拒绝；CPU单独检查点不自动续GPU |
| 后续独立恢复及回执撤销 | 两处历史得到相同恢复安全结论；旧失败与成绩不改、不续GPU；证据失效重新阻止 |
| 清单解析抽取 | 原完整/部分/身份/顺序/汇总/计分窗口/温停回归保持，CLI与报告及共同读取共享结果 |
| 新构建依赖 | 新历史CLI能读取格式2；新包绑定真实运行产物，旧可信固件组件及旧原件保持 |

仅运行明确的离线精确用例和注入模拟；不运行可能带真实校准的默认无过滤测试。实现后的Release构建和这些验证不能代替普通权限→UAC→提权助手的实际停止通信、真实CPU→GPU及功耗恢复现场验收；后者需单独固定新包和一次明确范围。

## 10. 本轮交付边界与下一步

本轮只交付本设计、两份源码契约、独立可实施性检查及文件保护核验，更新根AGENTS/README和后台工具README。未实施上述类型、共享解析器或启动分支，未运行测试/构建/Prepare/历史CLI/现场，也没有新设备读回。此前03:32:16的allowed=true是已有记录，不是本轮新检查。

下一步建议在用户审阅本设计后，制定对应离线实施计划，按“共享读取与格式兼容 → 启动/取消适配 → 共同入口与保存 → 定向验证”落实；实现验证完成前不准备或执行新的现场测量。
