# BIOS 固件离线分析

本目录保存用户提供的 `new.fd`、从中提取的 ACPI 表、解包/反编译工具及分析记录。所有处理均针对工程内静态文件；没有刷写固件、执行 AML、查询宿主硬件或运行官方服务。

`new.fd` 为 32 MiB，SHA-256：`374E4CC2575A1ED85CAFCACB871DC18FF162C41B0F179095A876AD6C761F88D8`。使用 LongSoft UEFIExtract NE A76 默认叶节点提取后，筛出 48 张候选表。UEFIExtract 报告了 CPD 压缩分区元数据警告；候选表的签名、声明长度、校验和及清单摘要均独立复核通过，但候选全集仍不能证明完整性或当前加载状态。清单见 [`extracted-acpi/manifest.json`](extracted-acpi/manifest.json)。

使用 Intel 官方 Windows iASL 工具包 20260408 反编译 BIOS 表，并一并反编译了已保存的当前系统 DSDT 和首张当前 SSDT。工具来源、摘要、结果和 CPU 功耗地址分析见[反编译分析](analysis-2026-11-24.md)，逐表 `.dsl` 与日志见 [`disassembled-acpi/README.md`](disassembled-acpi/README.md)。

当前 DSDT 明确把 `0x783`、`0x784`、`0x785` 映射到三个 8 位 MMIO 字段 `APL1`、`APL2`、`APL4`；`ECRW→MMRW` 只将数据参数低 8 位写入目标字段。已将这一参数宽度与当前系统驱动 ECRW 调用布局交叉核对：4 字节数据参数中仅低字节显式初始化，但对当前 DSDT 路径足够。该契合不证明调用成功、物理单位是瓦或 CPU 限功耗生效。DSDT 中另有独立的 `CPWR` PL 控制分支，但在已反编译的当前 DSDT 与 48 张 BIOS 候选表中，没有发现 `APL1/APL2/APL4` 到该 PL 分支的静态数据流。固件表集合仍不完整，物理单位与 CPU 限功耗效果未证实，产品 CPU 功耗控制保持 `Unavailable`。详细结论见[反编译分析](analysis-2026-11-24.md)与[当前驱动写处理器分析](../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/system-driver-write-audit-2026-11-24/analysis-2026-11-24.md)。

2026-11-25 为 APERF/MPERF 严格共同窗口来源，对现有 51 份 `.dsl`（48 张 BIOS 候选表、当前 DSDT、当前首张 SSDT 及额外对照输出）做离线标识符检索，没有发现 `APERF`、`MPERF`、`APMT` 或 `PMT`。现有 HWP 与 `_PSS` 对象没有提供计数器快照证据。由于 UEFIExtract 已报告 CPD 元数据警告，候选表集合可能不完整；这次检索只说明已保存反编译文本未发现线索，不能证明不存在未提取接口。公开来源扩展审查见[APERF/MPERF 来源审查](../docs/superpowers/specs/2026-11-25-aperf-mperf-source-audit.md)。
