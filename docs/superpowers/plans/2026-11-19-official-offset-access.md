# 官方核心偏移接入推进计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans. 不提交或推送；保持当前工作目录。

**Goal:** 根据实际官方协议补齐核心偏移接入；本阶段先补齐读取证据，未具备写入契约前不创建可发送写适配器。

**Architecture:** 复用现有 IOfficialOffsetSession / OffsetSyncCoordinator，以及已核官方鉴权和单次 GETSTATUS。先静态追踪 SET_OPERATING_MODE_DETAIL，再通过只读探针收集三个选择索引、当前核心偏移和上下限；服务缓存不作为硬件生效确认。

**Tech Stack:** C# / PowerShell 7 / Node.js；不新增依赖。

**Spec:** ../specs/2026-11-16-official-core-offset-sync-design.md 与 2026-11-16-official-core-offset-sync-plan.md 的 Task 6。用户本轮要求修复，沿用原有功能要求。

## Global Constraints

- 仅本工程内写入；无提交、推送、安装或工程外工作树。
- 不自动运行 GUI、真实 helper、GCU 查询、进程/端口/注册表/驱动操作；真实查询需要向用户说明并获得许可。用户最新“允许”已由主线程用于一次只读 Probe，结果现已保存；本次文档同步不重复查询，该许可不扩大为设置/切档/驱动读取或产品接线。
- 不用猜测模式/档案映射、单位、范围或原子保存能力；不得删除失败日志来冒充修复。
- 不新增产品选项，不解锁测算、偏移写入或现有硬件占位适配器。

## Review Focus

- 缺失/空字段保持未知，不转换为零；错误数字不得进入结果。
- retained 或查询握手未完成的状态不能标记为新查询结果。
- 缓存只包含白名单字段，认证值、原始 MQTT 正文和异常正文不得落盘。
- 探针只发送一次 GETSTATUS，没有模式或设置 Action；网络失败不重试。
- 现有 Dev 切档组件的代码和行为保持，离线检查不调用真实边界。

## Task 1：静态协议与只读采集准备

**Files:** .tools/official-read-investigation/gcu-auth-status-2026-11-19/MqttStatus.ps1 及 .Tests.ps1；新 gcu-offset-access-2026-11-19/ 的 Probe.ps1、OffsetProbe.ps1、OffsetProbe.Tests.ps1、README.md；本计划、根 README/AGENTS 和调查报告。

- [x] 从已有 IL / 元数据核对当前 RamFan1p5 保存命令、目标字段和后续方法。
- [x] 先增加失败用例，再为单次状态查询增加三个 ProfileIndex 和 GPU 核心偏移/上下限白名单；不修改已核 Dev 切档脚本。
- [x] 准备只读探针：复用固定版本/哈希、监听归属、活动身份检查，认证仅内存；不读取 EC，不提供保存功能。
- [x] 仅运行内存/替身测试和静态解析，主线程独立核对，更新文档。
- [x] 真实查询范围及可能副作用说明后，主线程已按用户最新“允许”执行本次唯一一次只读 Probe，回报退出 0；只发送一次 GETSTATUS，无切档/参数写入、EC/硬件读取或自动重试。
- [x] 回读既有 probe-result.json：startedAt=2026-11-20T00:14:23.40811+08:00，authenticated/queryAttempted/queryHandshakeCompleted 均 true，code=cached_status_received。主线程与本次文档核对均确认 SHA256=4DBD886ED3A03EAB2804BB6F50961D7C73BD109DC29740E7EC2B75F9FF8B74F5；原 verification.sourceHashes 8 项由主线程独立核对均匹配，本次不重跑离线用例。

## Task 2：补齐真实读写契约后接入

用户已再次确认保留完整原方案：三档各自编辑，非活动档只保存且不改实际模式/选用档案，活动档的保存与实际生效分别确认；不采用仅活动档 Dev 提议。

- [x] 核对当前缓存白名单：OperatingMode 原始数字 2=Turbo（狂飙）；GamingProfileIndex/OfficeProfileIndex/TurboProfileIndex 均 0；GPU_CoreClockOffset=150、范围 0..200。映射引用见下方交接。
- [ ] 继续核实当前 Profile 绑定、数值单位与产品 MHz 契约、逐档读取范围；150 仅属本帧当前 Turbo/currentProfile，索引均 0 不能推出三档偏移都为 150，办公/游戏各自偏移仍未知。
- [x] 有界补查 SetPairedProfileIndex / RefreshMode，2/2 完整解码；前者改变档案选择并重应用，后者批量重设字段，不能替代非活动单字段保存。主线程独立确认恢复字节一致、分支有效及新脚本语法正常。
- [x] 追踪官方核心偏移滑块发送分支（7函数完整解码）及14个新增服务档案/消息方法；该请求仅含Action和偏移，私有读写helper尚未证实有可用目标档案消息入口。
- [x] 有界补查Setting/Control的4个方法、49个Action；ICC Profile属于显示色彩档案，所查方法未补足性能档非活动只保存入口。
- [x] 闭合GPU核心getter普通返回链及4段未查尾部：最终查询失败状态可被覆盖，因此不能用该getter确认硬件生效。
- [ ] 取得保存/生效、并发核对及通知契约证据；用户已确认保留完整原方案，不以currentProfile单字段路径替代三档契约。合格通路未证实时保持不可用并明确缺项。
- [ ] 补齐可信 Source/store 与符合 Guard 的来源/档案、IsFresh、SessionId/StateToken、ConcurrencyVerified 及确认范围；本次缓存不足以构成可写快照。
- [ ] 证据齐备且后续范围明确后再推进真实适配器与离线回归；本次不新增接线、替换占位类或放宽 Guard。
- [ ] 用户手动验收准确旧值/目标值及恢复方式；不能将只读探针视为完整修复。

## 本阶段交接（2026-11-20）

用户最新“允许”已落实为上述一次实际只读 Probe；完整起止时间和白名单结果见 [probe-result.json](../../../.tools/official-read-investigation/gcu-offset-access-2026-11-19/probe-result.json) 与 [调查报告](../../official-offset-access-2026-11-20.md)。finishedAt=2026-11-20T00:14:25.6175185+08:00，stateSource=official_service_cached_profile、hardwareVerified=false、writable=false；GETSTATUS 缓存不等于保存或硬件生效，原始证据保持不变。

服务编号映射 0=Office、1=Gaming、2=Turbo，依据 [Preflight.ps1:97](../../../.tools/ui-check/gcu-mode-switch/Preflight.ps1#L97)、[MqttMode.ps1:98](../../../.tools/ui-check/gcu-mode-switch/MqttMode.ps1#L98) 与 [mode-label-correction.json 的 serviceOperatingMode](../../../.tools/official-read-investigation/gcu-auth-status-2026-11-19/mode-label-correction.json)。本次 OperatingMode=2 对应狂飙；主线程已更正此前“游戏”的口误，不改原始数字。

产品 [MainViewModel.cs:42](../../../src/PerformanceTuner.App/MainViewModel.cs#L42) 仍为 _store=null，[第46行](../../../src/PerformanceTuner.App/MainViewModel.cs#L46) 仍是 UnavailableOfficialOffsetSession；[CanEditOffset:114](../../../src/PerformanceTuner.App/MainViewModel.cs#L114) 还需可信 Source 与编辑门槛，协调器读取后会核对 [OfficialOffsetGuard.Validate:99](../../../src/PerformanceTuner.Core/OfficialOffsetContracts.cs#L99) 的 fresh/session/token/ConcurrencyVerified 等条件。不能靠替换一个类接通，也不能把当前 Turbo 的 150 填到三个模式。

29/29 状态解析、12/12 探针替身/内存用例（共 41 项）、6 份 PowerShell 语法零错误及无确定阻断的独立静态审查，均为前阶段已完成记录；本次文档同步未重跑用例、构建或协议审查。既有协议的独立只读复核与两个明确候选的静态补查已完成，具体结论及主线程复核见调查报告；没有证明全服务不存在其它入口。具体证据和主线程本次 8 项文件哈希核对见 [verification.json](../../official-offset-access-2026-11-20-verification.json)。
