## 唯一限定复审新增项已修复并完成离线交接（2026-12-05）

按用户确认的历史，本轮复用当前修复代理，用户未禁止子代理；Euclid 已完成唯一一次限定独立复审。它新增的 Important 是：匹配排空帧的 ApplyPending0 保存失败后仍可发送75W。当前同一修复波已以真实 Fake-Transport 正确RED复现，并只为 Apply 增加 evidenceComplete 门槛；Restore 保留条件恢复，写后证据失败仍报告最终失败。不安排或请求第二次复审。

最终定向 FieldPackage 10/10、SessionRunner 41/41；完整24套364/364，所有exit 0。新恢复包 CheckId `c4e156b0-1017-4529-a800-b9d9a0107f3a`，SHA-256 `9EBFB5494A6B3C80497B4585082EFF0BFF8750646E7F48597402034D8B6C5D87`，48/48输入匹配（17脚本、4DLL、27旧来源），CLI/.NET/Get-FileHash对同一10241原始字节一致。prepared、executed=false，无launch.once或对应recovery-checks。旧7d包和d952包均保留并superseded：前者OfflineFlow一项失配，后者PersistentMqtt/OfflineFlow/RunEvidence三项失配；旧包JSON未改。

[最终修复报告](../.tools/gcu-independent-recovery-20261204/continuation/final-fix-report-20261205.md)已补齐，关联 final-fix-protection.json、final-fix-write-set.json、全部红绿与新包证据；progress全部Ruling及代价见报告。SHA事项已澄清为答复文本不一致：Euclid随后给出的原始Buffer值与本线程原件复算一致，首次答复错误值来源及原始计算原因未证，详见最终报告。当前设备功耗未知，旧6eba历史拒绝保持。

本工程为WinUI3/C#性能测算：src产品、tests回归、docs设计范围、outputs历史；后台工具在.tools/gcu-pl1-control，continuation保存修复和保护材料。缓存只在本D盘工程；没有执行RunPrepared或现场命令，没有服务/设备/GUI/UAC/负载/C#构建、提交/推送/删除。现场须针对新包另行授权。以下旧包状态及验证数字为此前阶段历史，以本节和最终报告为当前结论。

## 当前实现补充（2026-12-05）

普通无负载包现已在 launch.once/Execute 前强制执行共享纯文件历史检查，并绑定新增 MeasurementHistory.ps1、工程 dotnet、校准CLI与运行依赖；本机门控核验样本216项。旧6eba仍阻止新写入，实测Execute=0且无launch。Apply/Restore发送前核验全部队列状态及身份并锁存冲突；Apply前取消零写，Apply后取消仍允许条件恢复。定向49/49，完整24套362/362。

本轮只在接续证据目录建立普通包门控模拟样本，没有准备可供现场执行的普通包。下文16脚本/4DLL及9f包是旧历史，不代表当前依赖或许可。现场命令本轮未执行；[独立恢复新包范围](gcu-independent-recovery-scope-2026-12-04.md)须另行针对新包授权，不复用旧许可。

# 无窗口PL1单次现场包范围草案

执行终态：用户随后明确“同意”一次实机及官方服务C盘档案/日志写入，本固定包已于北京时间2026-12-04 16:02完成；四组服务/档案/固件80→75→75→80 W、PL2/4不变，诊断成功、正常退出。单次许可及launch.once已消耗，不再执行。见[现场结果与收尾](../.tools/gcu-pl1-control/acceptance-9f498f8663c24145a3757ce5ed7596fc/README.md)。下文保留当时授权范围与准备状态，不代表仍可启动。

状态：离线接线与默认不执行的包装已完成，**尚未获准执行现场**。身份、socket、固定档案、固件代码已经存在；验证全部替换为内存通信、合成状态或工程内文件，没有连接当前服务、读取当前官方档案或固件。脚本默认只显示范围；`-Prepare`仅在工程内生成文件摘要包。

## 固定候选流程

游戏模式、Profile索引0、Name=Mode1_Profile1，重新取得服务/档案/固件80/80/165 W基线；一次PL1=75请求，确认后30秒无负载，再按恢复前观察决定是否请求一次80。正常路径四组观察，每组服务→档案/MainOption→固件→服务，各两次GETSTATUS、一次档案和一次固件；不追加轮询追求成功。

全过程不打开或跳转官方控制台。独立服务状态和磁盘整档核对不能证明完整服务内存恢复，也没有服务端原子比较。发生已观察到的模式/索引/来源/其他字段变化时不强制恢复，不编辑官方JSON、不切档、不重放请求。连接失效后禁止重连或再发80，记录最后已知状态。

## 当前离线实现的边界

- 身份检查复用固定官方来源摘要与版本、管理员、注册表分支、可用客户端身份；持续连接只排除本次精确连接对，另外核对服务进程创建时间。凭据只在内存，不输出或写命令行。代码已接入，当前未调用真实检查。
- 延迟socket固定127.0.0.1:13688，不重连。文件只读固定UserPofiles/Mode1_Profile1.json与MainOption.json；不按读到的Name改变路径，档案变化交完整比较器处理。
- 固件调用GamePlFirmware.Read，使用工程.build/rr四个固定DLL的旧可信摘要和MVID；每组一次调用、原实现finally关闭，异常或关闭失败不作成功。需要Windows x64、PowerShell7.5+且.NET10；不启动程序Main或提权。
- 运行证据在D盘工程 `.tools/gcu-pl1-control/results/<RunId>/`，原始档案/MainOption、观察与请求尝试分阶段保存；旧RunId不覆盖。
- 正常取消是当前运行目录的 `cancel.request`；等待结束后仍做有条件收尾。Ctrl+C、关闭窗口、强杀或断电不保证恢复，重启不自动重放80。
- 模拟成功标offline_simulation/simulated_completed；候选现场独立标field_diagnostic/diagnostic_completed。两者都不生成旧产品恢复凭据、不解除写入保护、不开放正式IHardwareSession；请求关联、缓存新鲜性和原子控制权标记保持false。

## 固定包与启动约束

本轮已准备[包9f498f86-63c2-4145-a375-7ce5ed7596fc](../.tools/gcu-pl1-control/packages/9f498f8663c24145a3757ce5ed7596fc/package.json)，package.json摘要为`FFA90C67D67FD67EE021509F7E1787ABEEB727C9338DB9E90BD98913187F2E6F`。20个输入均匹配；独立审查通过，只有准备清单、无launch.once、未执行。宿主为PowerShell 7.6.9/.NET 10.0.14/X64。源文件之后变化则此包不能继续用。

`Invoke-GcuPl1Diagnostic.ps1 -Prepare`生成packages/<编号>/package.json，列出全部16个入口/实现/依赖脚本与4个固件DLL的SHA-256，记录PowerShell、.NET、x64宿主及固定范围。准备只读取工程内文件，不加载固件程序集，不构建产品。修改被列文件后须生成新的包；旧包保留。

显式候选入口为`-RunPrepared <包编号> -ExpectedSha256 <package.json摘要>`，只允许已审阅的同一包尝试一次；launch.once创建后不重试。包摘要、完整文件清单和宿主不一致时拒绝；当前代码不自动请求UAC。现场进程须在获准后从管理员PowerShell启动，启动前把TEMP/TMP、APPDATA/LOCALAPPDATA/USERPROFILE、DOTNET_CLI_HOME、XDG_CACHE_HOME/XDG_CONFIG_HOME和PSModuleAnalysisCachePath均置工程内；包装也会为后续调用设本包runtime目录。

运行编号等于包编号，原件在results/<编号无横线>/。正常取消为该目录普通空文件cancel.request；不要Ctrl+C、关窗口或强杀。包装不关闭官方主窗口；它必须预先已正常关闭，预检发现打开就拒绝。预检拒绝或初始化失败也消耗一次启动尝试，不自动重复。

离线验证已覆盖固定输入篡改、重复启动、关闭失败、外部档名/身份冲突、完整协议及真实包装的嵌套函数加载。148项通过，证据见[工具说明](../.tools/gcu-pl1-control/README.md)。这不是实机通过证明。

## 现场最后需要明确的许可

针对具体固定包确认：服务自身可能保存C盘官方整档和日志；缓存不能关联到查询且没有原子控制权；额外档案差异可能只能报告而不能自动修复；一次75/有条件一次80、正常四组只读观察及30秒无负载范围；允许固定官方来源/注册表/进程连接核对及现有驱动身份检查和三项固件读取。不会打开或跳转官方控制台，不运行Blender或GPU负载。

前次GETSTATUS、UIA和固件验收许可均已执行，不适用于此包。下一步审阅准备包和本范围，再决定是否授权一次现场；当前不运行现场。
