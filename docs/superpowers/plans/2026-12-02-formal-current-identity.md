# 正式测算：核对当前设备和版本

主窗口启动、点击“检查测算条件”或按运行编号加载报告时，先从当前环境取得身份，再读工程 `outputs/` 下的恢复记录。只读核对不取得控制权，不启动负载。正式扫描、应用推荐仍须通过原有的硬件、遥测、负载及独立恢复监护检查。

| 核对项 | 当前来源与边界 |
| --- | --- |
| 整机型号 | Windows 提供的 BIOS `SystemProductName`；缺值或通用占位名不能作为型号。 |
| CPU 型号 | 复用 CPU 身份读取器，通过 CPUID 品牌串及 Windows 物理封装拓扑取值；多个封装不能用其中一个的读数代表全部。 |
| GPU 型号 | 复用已有 NVML 读取器的库校验、唯一设备及目标 PCI 身份检查，从通过校验的设备取名。显卡数量、设备身份或读取不符时保留缺项。 |
| 官方驱动版本 | 由正式硬件会话根据本次设备实际绑定的驱动提供。已定位游戏档 CPU 固件读回的驱动 `UWACPIDriver`；它只覆盖这条路径，尚不能代表正式 CPU/GPU 测算。 |
| 控制接口版本 | 发布者是正式硬件会话；报告中的接口版本必须等于它返回的 `HardwareCapabilities.Revision`。生产会话目前没有提供此值。 |
| CPU、GPU 负载版本 | 取正式运行器报告的两个版本，与硬件会话声明的版本核对。产品中的 Blender CPU 三场景阶段已有独立版本，可在缺项提示中查看；正式运行器尚未确认使用它，也未提供 GPU 负载版本。 |

只有七项都完整、彼此一致，程序才会接受与当前环境匹配的 JSON 记录。字段缺失、来源互相矛盾、读数失败或版本变化时，程序撤下无法继续核实的报告、推荐启用及生效状态。同一次检查先后读到不同版本时也会撤销信任；不会继续展示上轮的核心偏移。旧恢复记录仍保留并显示待核对的运行编号；没有完整身份时，不用记录自身提供身份。加载一份匹配的历史报告不会自动应用推荐。完全退出会取消并等待当前只读检查完成；已进入的同步系统调用须先返回。

验证使用设备和运行器替身、工程内独立目录中的 JSON 文件。正式硬件控制、Blender 及游戏 75 W 诊断均不在本轮执行范围内。

测算从检查旧恢复记录到发布报告，一直使用开始时确认的存储；在此期间不能切换来源。显式指定固定存储的原有调用仍使用其指定位置。首次启动没有设置文件时，程序提示尚无设置，不进行写入，也不要求用户确认物理恢复；以前确实发生过的恢复失败仍会提示。

## 驱动与接口的取值依据

**官方驱动版本（`OfficialDriverVersion`）。** 游戏档 75 W 诊断通过[官方 SPC 界面的滑块](../../../src/PerformanceTuner.CpuControl.Windows/OfficialGamePl1Window.cs)设置长时功耗，再由[固件读取器](../../../src/PerformanceTuner.CpuControl.Windows/GamePlFirmware.cs)检查 `UWACPIDriver` 服务、系统驱动文件的路径及 SHA-256，并要求该服务只对应一个状态正常、硬件 ID 含 `ACPI\INOU0000` 的设备。`VerifyDriver()` 不依赖绑定版本；另有[只查 CPU 驱动身份的入口](#只查-cpu-驱动身份)。[12 月 1 日的重复查询](../../../.tools/firmware-com-20261201/verification.json)中，修复后三次身份检查通过，结果仍没有版本号。正式扫描还要控制 GPU 并恢复原状态；不能把 CPU 读回驱动声明为整条链的唯一来源。

**安装包和系统快照能证明什么。** [归档](../../../Archive/README.md)中以下条目位于 `Old/.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/`；行号对应[逐文件清单](../../../Archive/Old-20261201/inventory.ndjson)。

| 证据 | 归档原件及含义 |
| --- | --- |
| 安装包声明 | 清单 8264：`official-install-folder/UWACPIDriver/UWACPIDriver.inf` 第 11 行是 `DriverVer = 10/13/2021,8.56.35.536`，厂商为 Uniwill。清单 8265：同目录 SYS 为 42,152 字节，SHA-256 以 `1C0D3E01` 开头。版本号只属于这份安装包。 |
| 当时的设备和系统文件 | 清单 7764：`cpu-pl-ec-result-2026-11-23.json` 的 `driver` 对象记录了设备、运行的服务和系统文件；清单 7843：`UWACPIDriver-system-snapshot-2026-11-23.sys` 为 43,776 字节，SHA-256 以 `042F66EC` 开头。[11 月 30 日现场原件](../../../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/game-pl1-20261130/ui-auto/output/A-before.json)的 `ec.driver` 也记录了这个摘要，但没有当前设备实例对应的 INF 名称和驱动包版本。 |
| 文件是否相同 | 清单 7755：`cpu-pl-ec-analysis-2026-11-23.json` 的 `driverComparison` 记录两份文件的 Catalog 签名均有效，`FileVersion`、`ProductVersion` 均为空，`.text` 代码段摘要不同。[当时的核对记录](../../cpu-first-measurement-readiness-2026-11-22.md)显示程序因文件不匹配在打开设备前停止。本次从 ZIP 重算 INF 和两份 SYS 的完整 SHA-256，与清单一致。 |

查到的原件没有把那个设备实例关联到具体的已安装 INF 及其 `DriverVersion`。因此系统快照的驱动包版本仍未知；也不能凭盘上的旧文件断定今天生效的版本。这组原件证明的是**文件内容不同**，并未证明它们的驱动包版本号相同。

**控制接口版本（`HardwareInterfaceVersion`）。** [会话契约](../../../src/PerformanceTuner.Core/HardwareContracts.cs)定义 `IHardwareSession.GetCapabilitiesAsync()`；[当前来源读取器](../../../src/PerformanceTuner.App/CurrentSourceReader.cs)从成功的返回值取 `Identity.OfficialDriverVersion` 和 `Revision`，并核对会话身份中的接口版本。[主窗口](../../../src/PerformanceTuner.App/MainWindow.xaml.cs)接入的 `UnavailableHardwareSession` 返回不可用，没有发布修订号。修订号描述的是适配器已验证的控制约定，例如档位映射、写后读回、冲突时能否恢复。确认身份和允许写入是两道检查：正式操作还要通过控制、遥测、恢复、档位映射、并发检查，以及独立恢复监护。

几个现成的版本各有用途，不能代填这两项：

- [官方控制台快照](../../official-read-snapshot-2026-11-16.json)里的 `InstalledClient.Version` 属于 ControlCenter3 安装包；同一条记录注明没有核实运行的进程或服务版本。
- [EMI V2](../../main-measurement-cpu-service-2026-11-20.md)是读取 CPU 能耗的接口格式；[官方偏移协议版本](../../../src/PerformanceTuner.Core/OfficialOffsetContracts.cs)描述指定档案的核心偏移来源。两者均不定义正式扫描的控制和恢复行为。
- [GPU 读取记录](../../official-offset-gpu-read-2026-11-20-verification.json)中的 `requestedVersion` 是 NVIDIA 查询结构的版本，`revision_id` 是 PCI 设备修订号；都不是显示驱动的发行版本，也不验证锁频及恢复。CPU、GPU 的**负载**版本另由正式运行器提供。

**怎样判断变化。** [推荐资格检查](../../../src/PerformanceTuner.Core/RecommendationEligibility.cs)比较报告、当前来源及发布者给出的身份，不自行查询或散列驱动文件。下表描述正式发布者须满足的条件；单个驱动组件的判断已做离线验证，报告格式未变。

| 取得的证据 | 正式测算该怎样处理 |
| --- | --- |
| 只有安装包、旧快照，或当前设备无法唯一对应到驱动包 | 当前驱动身份未知；保留旧报告和恢复记录，不用它们反推当前值。 |
| 当前设备、服务和系统文件能对应，且能从同一设备实例取得所绑定的 INF 及其驱动版本 | 建议按设备实例 ID 关联 Windows 的驱动绑定记录（如 `Win32_PnPSignedDriver.DeviceID`、`InfName`、`DriverVersion`）。对已验证适用的路径，用组件身份、绑定版本和系统文件完整 SHA-256 一起标识驱动。正式 CPU、GPU 实际依赖的组件都要有归属；文件版本或签名不能单独证明绑定。 |
| 版本文字相同，文件摘要不同；或绑定的组件、驱动版本发生变化 | 拒绝沿用旧身份和推荐。只有新组合经验证后才发布包含新身份的值；就算版本文字相同，旧报告也不能重新匹配。磁盘文件与实际生效的绑定无法核实时，继续报未知。 |
| 驱动相同，但档位映射、写入及读回语义或恢复规则变化 | 由正式适配器重新验证并发布不同的 `Revision`；报告、当前身份和当次发布值必须一致。仅控制台界面换版不直接生成新修订号；若它参与实际控制，须先复核受影响路径。 |

## 驱动绑定的离线验收

[组件身份判断](../../../src/PerformanceTuner.Core/InstalledDriverBinding.cs)只处理调用方提供的证据。调用方要先核实目标设备、运行的服务及其系统文件摘要，并提供 Windows 返回的已安装驱动绑定记录。判断只接受与设备实例 ID 匹配的唯一一条记录，要求有 INF 文件名、可解析的驱动版本和完整 SHA-256。没有绑定、匹配到别的设备或有多条匹配，都返回未知。INF 名称帮助确认绑定；参与报告比较的是服务名、绑定版本和完整文件摘要。接口修订号仍由硬件会话单独发布。

[七组用例](../../../tests/PerformanceTuner.Core.Tests/DriverBindingTests.cs)使用上述两份归档 SYS 的真实摘要；设备、服务、绑定 INF、共同版本号及接口修订号均为模拟值。用例经过实际的当前来源读取或推荐资格检查：即使另一设备排在首行且版本不同，完整的目标设备证据仍允许匹配报告。换成另一份归档文件的摘要，或逐一改变摘要 64 个十六进制字符中的任意一个，旧推荐均被拒绝。只有安装包、绑定缺失或含糊时提示缺少官方驱动版本；只有接口修订号变化时提示接口不匹配。

仅凭版本号的临时对照得到 [2/7](../../../.build/id/Test-20261202-020713050/result.json)，五组用例识别了错误判断；换成实际规则后[七组全部通过](../../../.build/id/Test-20261202-021119446/result.json)。对照实现未保留在产品或测试代码里。主窗口仍未接入正式驱动身份提供者；未查询本机驱动、读取 EC、修改功耗或运行 Blender。下一步是让只读采集端提供同一设备实例的绑定证据，先验证 CPU 来源，不将单个组件直接当成整机正式身份。

[最终完整离线结果](../../../.build/id/Test-20261202-022718691/result.json)：补强设备行选择和摘要全部 64 位的用例后，682/682 通过，为原有 675 项和新增 7 项；仍排除两项真实 CPU 负载用例。[最终测试项目 Release 构建](../../../.build/id/Build-20261202-022112684/result.json)和[主程序 Release 构建](../../../.build/id/Build-20261202-021633451/result.json)均为零警告、零错误。此前一次复跑在写结果文件时遇到文件占用，只留下 126 项结果，没有算入最终通过数。

## 只查 CPU 驱动身份

控制助手的 `--inspect-cpu-driver` 是独立的只读命令。它核实运行服务和预期系统文件路径，计算该文件的 SHA-256，再从唯一健康的目标 PnP 设备读取 `DeviceID`，用这个实例 ID 查询 `Win32_PnPSignedDriver` 的 `DeviceID`、`InfName` 和 `DriverVersion`。记录不唯一、实例对不上、字段缺失或查询出错时，命令以 `Unavailable` 和原因结束，不进入固件、功耗设置或渲染流程。

成功时，标准输出的 JSON 给出设备实例、服务、绑定的 INF、驱动版本、系统文件完整摘要，以及可用于比较的组件身份。文件内容不同，即使绑定版本相同，组件身份也会变化。这描述的是 Windows 报告的绑定和**磁盘上**的系统驱动文件，不验证内存中已经加载了同样的字节。普通身份查询可以报告新的摘要；游戏档真正打开 EC 前，仍要求与原先验证过的固定摘要完全匹配，也不依赖新增的绑定查询。

主窗口中的正式 `OfficialDriverVersion` 和恢复记录由正式硬件会话提供。2026 年 12 月 2 日上午以普通权限执行一次命令，已核实设备 `ACPI\INOU0000\0` 绑定 `oem45.inf`，版本 `17.53.43.609`。系统驱动文件与 11 月 23 日的存档快照具有同一 SHA-256，11 月快照对应的绑定版本仍未知。[本机原始结果](../../../.tools/cpu-driver-identity-20261202/driver.json) · [归档文件比对](../../../.tools/cpu-driver-identity-20261202/archive-comparison.json)

实现见[诊断命令分派](../../../src/PerformanceTuner.CpuControl.Windows/Program.cs)、[绑定判断](../../../src/PerformanceTuner.CpuControl.Windows/CpuDriverIdentity.cs)及 [Windows 查询](../../../src/PerformanceTuner.CpuControl.Windows/CpuDriverWmi.cs)。已构建的入口是 `.build/id/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.CpuControl.Windows.exe`，参数仅 `--inspect-cpu-driver`。这次普通权限查询约用 1.8 秒，退出码为 0。[执行记录](../../../.tools/cpu-driver-identity-20261202/run.json)

[七组模拟用例](../../../tests/PerformanceTuner.Core.Tests/CpuDriverIdentityTests.cs)经过产品使用的同一套判断：实例 ID 包含反斜线和引号、拿到其他设备的绑定、字段缺失、查询失败、服务或设备异常、路径不符、相同版本换了文件，以及命令成功或失败后是否立即结束。对于服务、设备和绑定这三种查询，替身返回零条或两条的真实计数；即使两条时提供了可用的首行，程序也必须拒绝并说明来源和条数。模拟不执行 Windows COM 或 EC。唯一性用例在仍由替身拒绝时[未通过](../../../.build/id/Test-20261202-031306274/result.json)，改由产品判断后[定向复验通过](../../../.build/id/Test-20261202-031457163/result.json)。

[本轮最终回归](../../../.build/id/Test-20261202-031532690/result.json)：689/689 通过，包含上轮允许离线执行的 682 项和新增 7 项，未运行两项真实 CPU 负载测试。[测试项目](../../../.build/id/Build-20261202-031414032/result.json)、[主程序及控制助手](../../../.build/id/Build-20261202-031457236/result.json)、[旧 WMI 探针](../../../.build/id/Build-20261202-031413931/result.json)的 Release 构建均为零警告、零错误；旧探针未运行。复核已确认主程序附带的助手 DLL 与这次独立输出相同。

## 离线验收

以下是此前接入当前身份检查时的产品回归，保留当时的构建和测试记录。

- [最终主程序 Release](../../../.build/id/Build-20261201-193703427/result.json)、[最终测试项目 Release](../../../.build/id/Build-20261201-193656228/result.json)：均为 0 警告、0 错误。
- [最终逐项结果](../../../.build/id/Test-20261201-193751089/result.json)：675/675 通过，包括原有 648 项和本轮新增 27 项。未执行实际 CPU 负载用例 `CpuHashLoadCompletesSmallBatch`、`CpuCalibrationPairsScoreAndEnergy`。
- 新增用例覆盖缺项提示、设备与组件报告的型号或版本不一致、环境变化后重新加载、旧设置与恢复原件不变、退出取消，以及只从已核对的 GPU 句柄取名和释放。未启动主程序，未访问实机设备；本批没有新成绩。
