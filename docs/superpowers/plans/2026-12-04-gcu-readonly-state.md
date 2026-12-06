# 无官方窗口只读状态入口实施计划

**Goal:** 提供可离线验证、显式调用的服务缓存读取入口，区分缓存、回放与未采集固件。

**Architecture:** 复用归档 MqttStatus、OffsetProbe 和 Preflight 的只读部分，在独立 PowerShell 脚本中投影输出；不改 WinUI 或正式硬件适配器。

**Tech Stack:** PowerShell 7、.NET 标准库。

**Spec:** [设计](../specs/2026-12-04-gcu-readonly-state-design.md)。用户本轮“好的”承接前次只读入口与离线验证建议；无需重复请求同一范围许可。

## Global Constraints

- 仅写当前 D 盘主工程；保留原件、main 和旧产物，不提交推送。
- 仅离线测试，不连接服务、读取真实凭据/硬件、运行 GUI/UAC/负载。
- 查询只含 GETSTATUS，保留来源、身份占用和协议检查，不恢复切档或 EC 边界。
- 缓存、回放与固件来源分别表达；未知为空，不输出凭据或原始异常正文。

## Review Focus

回放被误标成现场；索引与模式关联错误；缺字段继承旧值；失败泄露正文；原生边界意外接入写入或固件读取。对应新增回放/投影/默认入口测试，并复用既有协议及协调器用例。

## Task 1：恢复最少只读基础与实现入口

- [x] 从 ZIP 恢复只读协议和协调器，按 AST 选取 Preflight 的来源、会话、身份函数及只读原生边界，记录来源摘要。
- [x] 先写状态报告和离线回放测试，观察新行为缺失时失败；覆盖三模式、当前索引、缺值、异常、来源隔离和无参数不查询。
- [x] 实现 `Get-GcuReadOnlyState`、`ConvertTo-GcuReadOnlyReport` 与 `Invoke-GcuReadOnlyState.ps1`。使用内存模拟边界及实际文件回放验证；固件固定 not_collected。
- [x] 执行本工具全部离线测试及 PowerShell AST 检查，保存红绿记录。
- [x] 独立子代理检查最终改动，规格及代码质量审查通过，无需修正。
- [x] 同步根及工具文档，检查差异、链接、旧源码/产物摘要。不构建无变化的产品。

进度与验证记录保留在 `.tools/gcu-readonly-state/evidence/`；由主代理实现、子代理核对协议和最终审查，含主代理最多三并发。
