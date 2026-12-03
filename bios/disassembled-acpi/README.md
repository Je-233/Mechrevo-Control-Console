# ACPI 反编译输出

本目录保存 iASL 对 `bios/extracted-acpi/` 中 48 张 BIOS 候选表的逐表反编译结果，并附当前系统 API 导出的 DSDT 与首张 `CpuRef/CpuSsdt` 两份对照输出。每张输入使用 iASL `-d` 反编译到独立 `.dsl` 文件；AML 只被解析，没有执行。

实际运行的是 Intel 官方 Windows ACPI 工具包中的 20260408 版 iASL；完整性由官方 ZIP SHA-256 校验。完整来源与 CPU PL 分析见 [`../analysis-2026-11-24.md`](../analysis-2026-11-24.md)。

共生成 51 份 `.dsl` 和 51 份运行日志：48 张 BIOS 表、当前系统 DSDT、当前首张 SSDT，以及额外一次使用当前 DSDT 作外部表的 Intel PerfTune 反编译。48 张 BIOS 表均正常退出并产出反编译文件；每张 BIOS SSDT 的状态另见 [`disassembly-results.csv`](disassembly-results.csv)。`SSDT_Intel_PerfTune` 有两项未解析的外部控制方法 `XMPB`、`XTUB`，提供当前 DSDT 后仍未解析，iASL 对其参数数目作了猜测；这一提示保留在相应 `.log` 和 `.dsl` 中。当前 DSDT 和当前首张 SSDT 的独立反编译也均正常退出。

48 张 BIOS 表是固件镜像中提取出的候选集合，不表示当前系统都已加载。Windows API 仅能按重复的 `SSDT` 签名取回首个实例，其他候选表是否加载仍未确认。

当前系统 DSDT 与 BIOS DSDT 的 `ECRW/MMRW` 路径已与当前系统驱动写处理器交叉核对：驱动传入的第二个 4 字节参数只显式初始化最低字节；DSDT 以 `Arg3 & 0xFF` 写 8 位 `MM08`，所以在这条已分析路径中未初始化的高字节不改变目标字节值。详见 [`../analysis-2026-11-24.md`](../analysis-2026-11-24.md) 和工程调查目录中的[写处理器分析](../../.tools/official-read-investigation/gcu-cpu-pl-2026-11-22/system-driver-write-audit-2026-11-24/analysis-2026-11-24.md)。此静态宽度吻合不代表运行时写入成功或 CPU 功耗限制生效。
