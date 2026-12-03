# CPU Sustained Capture Implementation Plan

> **For agentic workers:** Use the existing in-session implementation workflow. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a standalone, hardware-capable sustained CPU telemetry capture mode for later calibration, keeping it separate from product measurement. One separately authorized real capture is now recorded in Task 4.

**Architecture:** Extend the existing independent `CpuCalibration` CLI with a separate explicit argument. Capture-only output records real timing and sensor evidence; the current exact-30-second evaluator and short diagnostic remain untouched. All implementation verification uses synthetic inputs.

**Tech Stack:** C# / .NET 10; existing PawnIO DTS and EMI reader; existing dependency-free console tests.

**Spec:** `docs/superpowers/specs/2026-11-25-cpu-sustained-capture-design.md`

## Global Constraints

- Use the existing `cpu-sha256-64k-v1` workload and 100 ms bounded batch.
- Capture 10 target 30-second warm-up windows and 3 target 30-second scoring windows, preserving actual measured durations.
- Keep the evaluator disconnected and do not claim stability from the capture command.
- Reuse the existing AC, initial temperature, temperature freshness/check-interval, 85°C stop, and verified-host checks.
- Write the result only below `.tools/main-measurement-2026-11-20/cpu-calibration/` using exclusive file creation.
- The implementation phase used only synthetic inputs. The single separately authorized capture is recorded in Task 4; do not rerun it or change settings without new explicit permission. Do not commit/push.

## Review Focus

- A precondition or safety failure must stop load and preserve incomplete evidence.
- Cancellation and sensor/EMI failures must not publish a completed capture.
- Actual time bounds must be recorded separately from the nominal 30-second target; no fabricated exact-duration values.
- The existing `--run-short-cpu` command and its output format must remain unchanged.

---

### Task 1: Add injectable sustained capture and synthetic tests

**Files:**
- Create: `.tools/main-measurement-2026-11-20/cpu-calibration/CpuSustainedCapture.cs`
- Modify: `src/PerformanceTuner.App/EmiCpuPowerReader.cs`
- Modify: `tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj`
- Create: `tests/PerformanceTuner.Core.Tests/CpuSustainedCaptureTests.cs`
- Modify: `tests/PerformanceTuner.Core.Tests/Program.cs`

- [x] Write tests for actual-duration recording, all 13 target windows, safety stop, precondition rejection, and preserving partial evidence on cancellation/failure.
- [x] Run the focused synthetic tests and observe expected failure.
- [x] Implement the smallest injectable capture loop using fakeable time, load, temperature, and EMI dependencies.
- [x] Run focused tests and the complete offline suite (372/372 passed).

### Task 2: Add the isolated command-line mode

**Files:**
- Modify: `.tools/main-measurement-2026-11-20/cpu-calibration/CpuCalibrationEntry.cs`
- Modify: `tests/PerformanceTuner.Core.Tests/CpuSustainedCaptureTests.cs`

- [x] Test that only the exact `--capture-sustained-cpu` argument selects the new mode and that its result path is unique and inside the calibration directory.
- [x] Verify the existing short-mode argument and result naming remain unchanged.
- [x] Implement command dispatch and JSON serialization without adding automatic retries.

### Task 3: Build, review, and synchronize status

**Files:**
- Modify: `.tools/main-measurement-2026-11-20/cpu-calibration/README.md`
- Modify: `README.md`
- Modify: `AGENTS.md`
- Modify: `docs/cpu-first-measurement-readiness-2026-11-22.md`
- Modify: `.superpowers/sdd/2026-11-25-cpu-sustained-capture/progress.md`

- [x] Build the standalone tool and run the complete offline test suite with all output redirected into the workspace (0 warnings/errors; 375/375 tests).
- [x] Complete an independent read-only review: no Critical or Important findings. Its Minor finding was an outdated status line in this spec; the line now says implementation and offline validation are complete while real capture remains unrun and unauthorized.
- [x] Confirm all status documents say the capture command is prepared but not run, thresholds remain uncalibrated, and CPU scanning remains `Unavailable`.
- [x] Before the separately authorized run, provide the exact program and input paths, command, maximum target-load time, safety conditions, and workspace output directory; receive explicit authorization.

### Task 4: Run one authorized capture and analyze the evidence

- [x] Run the capture once after explicit user authorization; no automatic retry.
- [x] Confirm process exit 0, `capture_completed`, all 13 windows complete, no errors/cancellation, peak 56°C, and DTS cleanup success.
- [x] Preserve the raw JSON and record its size/SHA-256; analyze the provisional stability comparisons without claiming the capture tool assessed stability.
- [x] Synchronize the root README, AGENTS.md, CPU readiness record, tool README, design spec, plan, and SDD ledger with the actual run result.
- Result: `.tools/main-measurement-2026-11-20/cpu-calibration/cpu-sustained-capture-45ba8cf3faeb4816947a66f09d96e6ff.json` (110,508,655 bytes; SHA-256 `7b3cbc640fb54960502359a03bb9fc399c5dcd05ab8c465eb5dee30653b763d8`). Three scoring windows have a 19.03% hash-rate range relative to their mean, above the provisional 5% threshold; one capture cannot establish repeatability. The one-time authorization is consumed.
