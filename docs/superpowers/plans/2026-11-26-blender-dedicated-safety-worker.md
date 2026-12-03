# Blender Dedicated Safety Worker Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在独立Blender采集器实现专用测温线程与可取消同步节拍，验证停止、清理与记录。

**Architecture:** 保留异步准备与七轮顺序编排，每轮完整RunSuite用一个普通优先级Thread。外层完成通知后Join，硬件仅替身，安全要求不变。

**Tech Stack:** C#/.NET10、Thread、CancellationToken.WaitHandle、TaskCompletionSource、现有控制台离线套件。

**Spec:** [已批准方案](../../../.tools/blender/temperature-gap-investigation-2026-11-26/wait-strategy-review.md)。用户本轮“好的”批准离线实施。

## Global Constraints

- 仅工作区 D:/Tools/Codex/Codex Project/机械革命控制台-增强版/性能测算-模块 写入；不提交/推送，不删除或覆盖历史证据/获准DLL。
- 文件操作仅Node API；不启动shell/PowerShell/bash/git或工程外程序。验证只用工程内 .tools/dotnet/dotnet.exe，经Node spawn(shell:false)运行，使用本账本build-environment.json完整环境。
- 不联网/restore，不启动Blender/launcher、硬件探针/负载/UAC、服务控制、MSR/EC/PL操作或切档；实机许可均已消费。
- 保留100ms样本年龄、100ms检查间隔（上一DTS起点到本条真实now）、85°C停止线、初温不高于80°C、温度参考100°C、50ms目标节拍、四预热三计分。
- 每轮一个普通优先级非线程池线程，串行执行完整RunSuite：启动前检查、进程启动、启动后检查、周期测温、catch直接发起Job终止、finally结束EMI及session。
- 外层等完整清理并确认线程退出，才能关闭DTS/EMI、写证据或进入下轮；禁止取消外层等待后留下worker，禁止并发Read/Close。
- 不提优先级、忙等、绑核、调GC/全局timer/线程池，不建通用调度框架。
- 保留四个时间/索引字段及取消等待返回null语义，新文本用“等待返回”；历史证据不改。
- 模拟通过不代表调度已修复或Windows有100ms硬保证；正式CPU扫描仍Unavailable。

## Review Focus

- Read在途时取消：需门闩证明不提前Close/卸载。
- 工作跨拍：按等待返回推进，保留检查期间新拍，需字面时间断言。
- 安全失败：worker直接发kill，需终止/排空顺序断言。
- 完成通知：完整finally且线程退出后外层才能收尾，需线程引用与Close次序。
- 真实失败输出：保留错误/字段/null、新等待措辞，原始记录不改。

---

### Task 1: 每轮专用执行流与同步节拍

**Files:**
- Modify .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCapture.cs
- Modify .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCaptureLog.cs
- Test tests/PerformanceTuner.Core.Tests/BlenderOpenDataCaptureTests.cs
- 主线程负责文档收尾；实施代理只写上述三文件及本轮报告/日志。

**Interfaces:**
- 保留公开ExecuteAsync与所有process/session接口。现有internal ExecuteAsync末尾追加可选 Action<TimeSpan, CancellationToken>? wait = null，仅注入低层等待时长与取消。默认在当前线程用token.WaitHandle.WaitOne（向上取整毫秒），取消抛OperationCanceledException；测试替身不进入生产类。
- RunSuiteAsync作为线程生命周期桥接，原主体为private static bool RunSuite(...)。显式Thread，普通优先级，同步委托；不是async/async void/Task.Run/LongRunning async。
- TaskCompletionSource<bool>(RunContinuationsAsynchronously)在主体全部catch/finally后通知；外层await不允许取消逃逸，随后finally Join再继续；未成功启动线程不可Join。
- 内层session.Completion和TerminateAsync用GetAwaiter().GetResult；TerminateAsync的native kill在第一次await前由worker同步发起，保留原try/catch/finally顺序、错误、至多一次终止尝试。

**节拍规则：**
- 原timer创建点（Start返回后、post-launch检查前）单调起点，首个deadline=start+50ms。
- 先保存等待记录/start；取消检查后等待剩余时长，到期不睡。取消返回不写成功返回时间。
- 成功等待返回时记录真实时间，将deadline推进到该返回时间之后首个50ms目标点，合并漏拍。
- 检查期间新到期拍留给下次，不在检查结束再次跳过；真实now及原100ms比较不变。

- [ ] Step 1: 写失败用例，验证precheck/Start/postcheck/周期测温/失败kill/EMI结束/sessionDispose都在单个非线程池普通优先级线程，外层Close发生在线程退出后；用真实Thread和模拟硬件/门闩，不检源码文本。
- [ ] Step 2: 工程内dotnet build Tests --no-restore，运行该用例取得有效RED。优先原代码可编译但行为断言失败；新API缺失编译失败另记，命令配置错误不算RED。
- [ ] Step 3: 最小worker/同步等待实现，迁移原timer替身，保留错误路径，日志两处await返回改为等待返回。不加测试专用生产管理接口。
- [ ] Step 4: 聚焦验收：初次deadline计入post-launch开销、检查期间跨拍、漏多拍只消费一笔；先50ms再130ms等待且DTS快→间隔失败/清理/summary=null/无下轮；100ms允许101ms拒绝含读取判定成本；85°C/供电/目标/样本失败；取消在线程前、等待中、Read在途、已见Completion时；在途Read前不Close；kill发生在worker且先于排空，外层等排空/退出才Close；Start/Completion/终止/EMI End/sessionDispose失败保留错误与清理；正常七轮和JSON/日志/null语义。复用已有覆盖补实际缺口。用同步门闩及有限等待防挂死，不靠任意sleep造时序。
- [ ] Step 5: 两项Release构建Tests/CpuCalibration，零警告/错误；最终一次完整离线套件。保存args/cwd/env、退出码、stdout/stderr、数量、源码与产物SHA。负向测试预期stderr与真实FAIL分开报告。
- [ ] Step 6: 自审baseline差异，写task-1-report.md与implementer/verification.json；主线程组织任务/最终复审，不提交。

验证仅Node spawn参数数组：
dotnet build <csproj> --no-restore -c Release -p:UseSharedCompilation=false -p:BuildInParallel=false -nodeReuse:false -m:1 -p:OutDir=<本轮输出目录>/
dotnet <新输出>/PerformanceTuner.Core.Tests.dll --filter <CaseName>
dotnet <新输出>/PerformanceTuner.Core.Tests.dll


## Controller Closeout

- [ ] 快照差异包与独立任务复审，规范/质量双结论。
- [ ] 核验日志和产物；只在实际修复或新疑点时重跑。
- [ ] 同步根README/AGENTS、工具目录、就绪/调查记录。
- [ ] 最终整体审查及保护证据校验，交付。
