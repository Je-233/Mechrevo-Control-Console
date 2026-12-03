# Blender 调度诊断有界导出与 PATH 修正实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 给旧 ETL 导出器增加一个显式、有界的测温线程调度窗口模式，并为后续 Blender 诊断准备仅在子进程范围生效的 Windows PowerShell 搜索路径。

**Architecture:** `ExportEvidence.cs` 解析原有完整导出参数及新增 `--scheduler-window` 参数，并在事件流写入点应用选择和双重硬上限；`Program.cs` 继续使用同一 TraceEvent FileOnly 单次解析。历史完整导出仍是默认。下一次诊断作为新的独立、未授权运行包，基于已审查脚本，重绑新身份并仅调整隔离环境 PATH。

**Tech Stack:** .NET 10、TraceEvent 4.0.2、自带控制台离线测试；PowerShell 脚本仅静态写入/检查，本轮不运行。

**Spec:** [2026-11-27-blender-diagnostic-bounded-export.md](../specs/2026-11-27-blender-diagnostic-bounded-export.md)

## Global Constraints

- 旧六参数 ETL 命令保持全量导出，输出行为不变。
- 新定向模式为 QPC 闭区间，保留窗口内目标 PID/TID 的等待、切换、就绪、CLR、DPC/ISR 事件，并始终保留 ETW header。
- 定向模式 `events.ndjson` 不超过 25,000 行和 32 MiB；截断状态、过滤数、上限省略数和字节数写入摘要。
- 只在改名后工程根目录读写，不提交或推送；历史运行目录与全量导出保持不变。
- 不运行 Blender、WPR、管理员程序、PowerShell 脚本、硬件探针或真实 ETL 回放。
- 新运行包保持 `PermissionGranted=false`；系统 PowerShell 目录仅追加到隔离子进程 `PATH`，不改全局环境。

## Review Focus

- 旧全量命令是否仍导出全部行且不受定向上限影响（Task 1 回归测试）。
- 闭区间边界、负值、反向范围和无效 PID/TID 是否正确处理（Task 1 参数/选择用例）。
- CSwitch 只有线程号与对应 PID 同时吻合时才入选，ReadyThread 使用 awakened PID/TID（Task 1 关联用例）。
- 达到事件数或字节任一上限后不再写新行、继续消费输入并在摘要标记截断（Task 1 两种上限用例）。
- 新包所有路径都指向改名后的工程根目录，PATH 添加正确系统 PowerShell 目录，授权为 false，旧包/原始文件摘要不变（Task 2 静态核验）。

---

### Task 1: 添加有界调度窗口 ETL 导出模式

**Files:**
- Modify: `.tools/blender/scheduler-diagnostics-2026-11-26/traceevent-exporter/ExportEvidence.cs`
- Modify: `.tools/blender/scheduler-diagnostics-2026-11-26/traceevent-exporter/Program.cs`
- Test: `.tools/blender/scheduler-diagnostics-2026-11-26/traceevent-exporter/tests/Program.cs`
- Modify: `.tools/blender/scheduler-diagnostics-2026-11-26/traceevent-exporter/README.md`

**Interfaces:**
- Existing call: `--workspace <root> --input <existing.etl> --output <new-directory>` remains valid and full.
- New call appends `--scheduler-window <pid> <tid> <from-qpc> <to-qpc>`; it has fixed limits of 25,000 rows and 33,554,432 NDJSON bytes.

- [x] Add failing tests for new argument parsing, inclusive time window and event filtering, cap/truncation metadata; run tests to observe expected failure.
- [x] Implement only the selection and summary fields required by the spec; keep existing full-export behavior.
- [x] Run focused ETL exporter tests and complete exporter offline tests. Build exporter and tests Release into a new directory under `.tools/build-environment/logs/`.
- [x] Update exporter README with both commands, filter rules, fixed limits, summary semantics, and the warning that bounded/truncated export cannot support conclusions from omitted events.
- [x] Record RED/GREEN, build, test and artifact hashes in the SDD task report.

### Task 2: Prepare a new, unauthorized Blender + WPR run package

**Files:**
- Create: `.tools/blender/scheduler-diagnostics-2026-11-27/blender-diag-<new-run-id>/` with fresh disclosure, config, isolated runtime environment, scripts, input hashes and README.
- Modify: `.tools/blender/README.md` and `.tools/blender/scheduler-diagnostics-2026-11-26/README.md`.

- [x] Start from the reviewed prior script text without modifying the historical run; bind a fresh RunId, WPR instance and new output paths.
- [x] Add `C:\Windows\System32\WindowsPowerShell\v1.0` after the workspace `.tools\dotnet` directory only in this run's child `PATH`; document the script's read-only CIM queries.
- [x] Bind the new calibration and exporter build outputs by full path and SHA-256; add a post-run export command template using the target PID/TID and a focused QPC window selected from the new manifest.
- [x] Set the authorization to false; independently verify all paths remain within the renamed workspace except documented Windows executables/system effects and all input hashes match.
- [x] Do not parse or run the prepared PowerShell scripts, do not start UAC/WPR/Blender/ETL replay.
- [x] Document next live run requires a new explicit approval.

### Task 3: Synchronize project status and final verification

**Files:**
- Modify: root `README.md`, root `AGENTS.md`, relevant `.tools/blender/` READMEs and this plan/ledger.

- [x] State that this is offline preparation only; retain CPU `Unavailable`, thresholds and previous failed run as historical evidence.
- [x] Verify exporter tests and Release builds using fresh logs; verify new package authorization, script identities, changed-root paths, environment PATH, exporter hashes and that historical files stayed unchanged.
- [x] Read the scoped review and final review; close only findings supported by evidence.

No commits or pushes are part of this work.

## Progress update
- [x] Task 1: implemented and reviewed the bounded scheduler-window exporter; the sticky byte-cap finding was fixed and re-reviewed. Synthetic suite: 17/17; exporter and tests Release builds: 0 warnings, 0 errors.
- [x] Task 2: prepared a fresh, unauthorized Blender + WPR run package bound to the renamed workspace. Authorization remains false; no run marker or field output exists.
- [x] Task 3: synchronized current status, re-hashed the fixed package inputs, refreshed status-document digests, and completed final static review. No live diagnostic or real ETL replay was performed.
