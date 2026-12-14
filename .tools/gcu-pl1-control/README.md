# 处理器长时功耗控制

这里的 PL1 指处理器长时间运行的功耗上限。测量入口核对本档基准、候选包、历史状态和本次输入。完整游戏测量与单场景短测使用各自的范围，旧编号不能续跑。

- [测量包](CpuPackage.ps1)和[历史检查](MeasurementHistory.ps1)负责启动前的文件核验。
- [会话管理](FieldSession.ps1)和[工作进程](CpuWork.ps1)负责设置、观测、取消和清理。
- [恢复会话](RecoverySession.ps1)与[恢复记录](RecoveryEvidence.ps1)分别处理恢复条件和结果留存。独立恢复入口需要显式的 `SourceRunId` 和对应原件。

带 `.ps1.in` 后缀的文件是[本机脚本模板](../../docs/development.md#可选的控制脚本)。实际入口依赖目标机、对应服务和已验证的本地输入。缺少这些条件时请使用[离线模拟](../cpu-core-stages/README.md)。
