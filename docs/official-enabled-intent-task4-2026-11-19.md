# Task 4 测算来源与报告提交

## 测算前与测算中

1. 先暂停偏移编辑，等正在保存的偏移处理完，再暂停推荐应用并等待在途操作结束。`RunController` 重读官方状态，核对实际模式、选用档案、核心偏移、来源标识和协议版本，必须与本轮固定的请求一致。缺少偏移协调器或来源证据，或核对失配时，控制器在进入硬件环节前拒绝本轮请求。
2. 可信存储、硬件能力、遥测、恢复和工作负载版本等原有安全条件继续生效。首笔临时写入前先保存恢复快照。新报告使用 `RunReport.CurrentFormatVersion`，原样保留本轮请求的偏移来源。
3. 当前模式、档案或偏移变化，或状态变为未知时，本轮取消，即使变回原值也不会继续。收到通知时，只有同一官方会话明确确认是其他模式的纯保存（`NonActiveSavedOnly`），才允许本轮继续。已知冲突时跳过恢复写回。若已尝试写入但无法安全恢复，则返回 `RecoveryFailed` 并阻塞推荐应用。[控制器源码](../src/PerformanceTuner.Core/RunController.cs)

## 报告提交与取消

扫描、候选复测、组合验证、恢复和推荐资格核对通过后，才尝试发布 `Completed` 报告。`JsonStore` 先写入并校验临时文件，再用不覆盖旧文件的 `File.Move` 发布报告。这一步是提交点，之后的读回不使用本轮取消令牌。读回失败时，控制器报告发布失败并阻塞推荐应用，此时文件可能已经落盘。[存储源码](../src/PerformanceTuner.Core/JsonStore.cs)

- 如果**提交前发现取消**，停止发布 `Completed` 报告，CPU 和 GPU 推荐均为空。如果进入保存步骤前已判定中断，可以保存中断报告供追溯。
- 如果**提交已发生，但最终检查时发现取消**，保留已经落盘的不可变历史，返回中断结果（用户停止为 `Stopped`，已记录外部冲突时为 `Aborted`），CPU 和 GPU 推荐均为空。控制器阻塞推荐应用，并使用独立的清理令牌将中断原因写入同一 `RunId` 的恢复记录。启用检查会拒绝带有该原因的恢复记录。

恢复、报告和恢复记录处理完毕后，控制器释放本轮的偏移同步暂停。应用协调器已停止或阻塞时，保留应用暂停。

## 离线验收与真实接入条件

现有用例覆盖在途保存排空、固定来源失配、扫描到恢复期间的外部变化、状态变回、其他模式的纯保存，以及恢复冲突和报告提交前后的取消。回归分别覆盖模拟写入前拒绝、写入后冲突，以及未收到变更通知时通过读回阻止启用。报告提交前后的取消由内存存储注入。[测算用例](../tests/PerformanceTuner.Core.Tests/ControllerTests.cs) · [推荐应用用例](../tests/PerformanceTuner.Core.Tests/ModeApplicationTests.cs)

2026-11-19 使用工程内隔离脚本完成离线验收。

- `CompileOnly.ps1 -Project Tests -BuildOnly` 退出码 `0`，编译 0 个警告、0 个错误。[构建日志](../.tools/build-environment/logs/Tests-build.log)
- `RunOfflineTests.ps1` 退出码 `0`，214/214 用例通过。[回归日志](../.tools/build-environment/logs/Tests-offline-all.log)

真实适配器必须把控制权和预期状态的核对，与临时写入或恢复放在同一次原子操作中。预期状态必须绑定实际模式、选用档案和核心偏移。接口若只能先读再写，真实控制保持 `Unavailable`。Task 5 的 UI 接线和 Task 6 的官方协议取证仍待完成。[Task 4–6 计划](superpowers/plans/2026-11-16-official-core-offset-sync-plan.md#task-4测算固定来源排空与外部变化)
