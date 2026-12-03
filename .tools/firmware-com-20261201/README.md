# 固件读回前的 WMI/COM 重复查询修复（2026-12-01）

当前根目录是 WinUI 3/C# 性能测算模块，`src/` 产品、`tests/` 离线测试、`docs/` 设计。本目录保存 `GamePlFirmware.VerifyDriver` 的只读取证、最小修复和验证。旧功耗现场在 `../blender/gp1-stop-20261201/`，原始结果未回写。

12 月 2 日起，从当前源码重建 `probe/` 时还会链接共享的 CPU 驱动检查和 WMI 读取器。探针仍只调用无参 `VerifyDriver()`，原生设备接口仍是禁用替身；它不运行新的绑定诊断。`before/`、`after/` 和下文的三次实机结果都属于 12 月 1 日的原版本。新命令和验证范围见[CPU 驱动身份说明](../../docs/superpowers/plans/2026-12-02-formal-current-identity.md#只查-cpu-驱动身份)。

## 原因和修正

旧现场只有首次成功和后两次 COMException 0x80004005，无调用栈。本次获批的原版探针连续三次只调用驱动身份检查：第一次成功，第二、三次均在 `GamePlFirmware.cs:82` 的 `driver.Name/State` 动态实例属性读取失败；完整堆栈进入 `Microsoft.CSharp.RuntimeBinder.ComInterop`。该失败可以在没有功耗修改、UI 操作和 EC 访问时复现，且无需异步线程切换。

产品唯一改动为 `src/PerformanceTuner.CpuControl.Windows/GamePlFirmware.cs`：六项实例属性改从 `Properties_.Item(name, 0).Value` 读取，共用一个就近的 `ReadProperty` 释放 property 和 collection；检查回调从 `Action<dynamic>` 改成 `Action<object>`。同样三次只读检查全部通过。这里只证明已修正重复查询中的动态属性访问失败，不将未经单独取证的底层 DISPID 缓存机制当成结论。

每次驱动名称、运行状态、系统路径、SHA-256、设备服务、配置状态、ACPI 硬件 ID 和唯一对象检查均保留。未增加重试、身份缓存、线程切换或新依赖；EC 读数和恢复决策没有变。

标准接口依据：[Microsoft SWbemObject.Properties_](https://learn.microsoft.com/en-us/windows/win32/wmisdk/swbemobject-properties-)。历史成功实现使用 PowerShell `Get-CimInstance`，不等同于当前 C# Automation 属性访问，不能推出需要缓存 WMI 实例。

## 实际验证

| 检查 | 结果 | 证据 |
| --- | --- | --- |
| 原版只读重复检查 | 1/3成功，2次同位置 E_FAIL，退出1 | `readonly-before/` |
| 修正版只读重复检查 | 3/3成功，退出0 | `readonly-after/` |
| 游戏档控制、恢复、停止及退出离线回归 | 25/25通过 | `Test-20261201-060041582/` |
| 主程序、配套控制助手与测试工程 Release | 构建成功，0警告/错误 | `Build-*/` 的结果和完整日志 |
| 独立静态审查 | 无新增阻断性代码问题 | `review.md` |

探针使用 MTA，前后均未超时。它链接真实产品 `GamePlFirmware.cs`，通过反射仅调用 `VerifyDriver`，所有原生 EC 接口由抛异常的禁用实现替代。`--describe` 为零 WMI 调用，`--check-driver-readonly` 才执行三次检查。没有为假对象伪造“COM 错误已修复”的单测，实际前后对照是本缺陷的回归证据；其余25项用已有替身验证控制和退出规则。

用户明确批准“允许，只做上述只读诊断”，范围为原版3次、修正版3次，已全部使用。本次无 UAC、固件寄存器读取、功耗写入、负载、新 App 启动或停止恢复实测，不能据此声称硬件恢复已通过。后续现场需另定范围。

## 目录和可追溯性

- `before/`：改前 `GamePlFirmware.cs`、根文档，以及更新前的产品文件。
- `after/`：最终源码与修正版探针产物；探针实测后只修正一行原因注释，逻辑未改，未额外查询 WMI。
- `probe/`：本次只读复现工具，不作为产品入口。
- `Build.props`、`Verify.ps1`：工程内隔离构建 `.build/fw/`，环境 `.build/fwe/`，离线使用 `.packages/`。
- `Run-ReadOnlyProbe.ps1`：每个 before/after 标签仅使用一次、不覆盖，20秒上限；许可已消费，不自行重跑。
- `approval.json`、`verification.json`：实际许可、对照结果、源码摘要与未执行范围。
- `app-update-result.json`：原启动目录中的更新结果；存在并且全部摘要匹配才表示部署完成。

第一次探针构建因源文件相对路径多一层而失败，随后修正；失败日志保留。修复后的主程序仍包含本会话上一轮“完全退出”修正。没有提交或推送。

最终产品构建为 `Build-20261201-060228470/`，0警告/错误。修正版主程序与助手已更新原 `.build/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/`，源产物与部署文件全部SHA-256相同。新版未启动，下一步仍是另定范围的一次无负载真实双路读回与停止恢复验证。

后续用户分别批准两次无负载检查：[正常结束恢复](../blender/gp1-stop-fixed-20261201/README.md)及[实际点停止恢复](../blender/gp1-stop-click-20261201/README.md)均已双路确认成功，未再出现COM错误；原只读诊断许可没有扩用。负载限功耗效果与正式测算仍未验收，本节上方为修复交付时状态。
