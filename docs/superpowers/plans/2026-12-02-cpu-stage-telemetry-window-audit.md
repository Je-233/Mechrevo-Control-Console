# CPU Stage Telemetry Window Audit Plan

状态：待确认、未完成。测试脚本因缺少生成器而退出，未执行审计断言。此计划不是当前正式测算改动的依据。

**Goal:** Produce a read-only Markdown report and structured JSON audit for the saved 2026-12-01 Blender CPU run.

**Architecture:** Read the immutable result JSON and linked manifest, verify their identities and matching preserved copies, derive all window timing from recorded timestamps, and write audit artifacts only to the dedicated `.tools` directory. No product code or reusable parser is added.

**Tech Stack:** PowerShell, `ConvertFrom-Json`/`ConvertTo-Json`, SHA-256.

**Spec:** [2026-12-02 CPU telemetry window audit design](../specs/2026-12-02-cpu-stage-telemetry-window-audit-design.md)

## Global Constraints

- 只读以上固定记录及其关联 manifest；读前后核对文件摘要，绝不覆盖、改名或重新生成原始结果。
- 对全部 21 个场景渲染窗口逐条列出外层轮次、场景、渲染调用起止/时长、调用前后能耗读数及设备时间、能耗计算出的窗口封装功耗，以及起止 APERF/MPERF 调用的处理器和时间边界。
- 单独汇总 9 个计分场景的扫描跨度、首末处理器读数跨度、渲染调用与采样间隔；预热数据明确标为不计分。
- `ActualAverageClockMHz` 保持 `null`；不做插值、不设新时差容许值、不将诊断估值映射到正式字段。
- 审计报告与结构化明细只写入 `.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/`。
- 不修改或构建产品，不运行测试、App、Blender、UAC、WPR 或 helper，不读取/写入硬件或网络，不切档、不施加负载。

## Review Focus

- RunId/CaptureId或manifest来源发生混配：执行前验证并要求与固定身份完全一致。
- 时间戳被误当成统一时钟或读数边界：保存各自`timestampFrequency`并验证同源边界关系，派生值只按记录频率计算。
- 处理器记录不全、重复或计数调用错误：每个完整窗口的起止各核对12个唯一处理器及APERF/MPERF调用状态。
- 预热与计分混淆：所有21个窗口进入明细，只有后三轮9个窗口进入计分汇总。
- 设置瓦数或读数估值被误写为正式实测频率/正式推荐：保留来源范围说明，平均频率为`null`、`FormalEligible=false`。

## Task 1: Generate and Verify the Offline Audit

**Files:**
- Create: `.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/Audit-CpuStageTelemetry.ps1`
- Create: `.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/Test-Audit-CpuStageTelemetry.ps1`
- Create: `.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/audit.json`
- Create: `.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/result-report.md`
- Create: `.tools/blender/cpu-stage-telemetry-window-audit-2026-12-02/README.md`
- Update: `README.md`
- Update: `AGENTS.md`

**Interfaces:** Read `.tools/blender/results/game-pl1-cb03c01c67934f0ebda117b07cf9966c.json`, its `Record.Measurement.ManifestPath`, and the preserved copies in `.tools/blender/pl1-confirmation-run-20261201/originals/`. Write no other project artifacts.

- [ ] Write synthetic fixture tests first for identity mismatch, missing processor boundaries, timestamp frequency conversion, preservation of `null` average MHz, and refusal to overwrite existing outputs; run and observe each expected failure before writing the generator.
- [ ] Implement `Audit-CpuStageTelemetry.ps1` with an explicit input/output path interface. Verify the result identity, linked manifest, copied source hashes, recovery record, capture status, seven rounds, 21 render windows, nine scoring windows, and 12 processor rows on each window boundary.
- [ ] Build `audit.json` with all raw render, energy, and per-processor APERF/MPERF timestamps and values; include durations and spreads derived from each recorded `timestampFrequency`.
- [ ] Build `result-report.md` with source hashes, run identity, score/control/recovery cross-checks, all 21 window summaries, scoring-only boundary ranges, and explicit measurement limitations.
- [ ] Add a directory README and update the project-root status without rewriting historical entries.
- [ ] Run the synthetic test suite and the generator once against the fixed saved evidence; re-read outputs and re-hash source inputs; verify counts, field constraints, raw-data linkage, and absence of product-source changes.
