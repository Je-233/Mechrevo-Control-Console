# CPU-First Measurement Readiness Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the approved CPU-first direction into code-ready CPU and final CPU+GPU implementation plans without guessing workload policy, hardware limits, or safety behavior.

**Architecture:** First consolidate existing CPU telemetry and control evidence, then prepare a CPU-specific contract for user review. Only after the evidence and policy gates pass should separate code-level plans be written for the provisional CPU stage and the later GPU/final integrated run. Production adapters remain unavailable throughout this readiness plan.

**Tech Stack:** Existing C#/.NET 10, WinUI 3, `PerformanceTuner.Core`, and the existing offline test harness. This plan's tasks only read source and write project documentation.

**Spec:** `docs/superpowers/specs/2026-11-22-cpu-first-staged-measurement-design.md`

**Status:** The user approved the CPU contract's internal-only result boundary and selected retaining per-logical-processor APERF/MPERF raw evidence without an aggregate frequency. The offline frequency/control decision is recorded in `docs/superpowers/specs/2026-11-22-cpu-frequency-and-control-evidence-design.md`. A separately authorized read-only probe verified that this host can read the candidate RAPL package registers and APERF/MPERF on all 12 logical processors. Usable control values, write/readback behavior, atomic conflict-safe recovery, and a validated common frequency window/reference remain unresolved. Code-level scan plans remain blocked. The existing short-load diagnostic already supplies a separate diagnostic path, so do not add a duplicate result artifact while those gates are unresolved.

## Global Constraints

- All new or modified files stay inside the project workspace.
- Do not start the App, make further host or hardware queries, access services, change settings, or run CPU/GPU loads under this plan. The one separately authorized read-only capability probe is complete and recorded in the readiness document.
- Keep `UnavailableHardwareSession`, `UnavailableBenchmarkRunner`, `UnavailableRecoveryMonitor`, `UnavailableOfficialOffsetSession`, and the null trusted store as the production defaults.
- Do not infer CPU power ranges, frequency units, thermal thresholds, repeat counts, or steady-state criteria.
- A provisional CPU-stage result cannot pass `RecommendationEligibility` or enable a recommendation.
- The internal-only boundary applies to any new CPU scan-stage output; the existing short-load diagnostic page remains unchanged.
- Final CPU and GPU data must come from one run; the final run measures CPU and GPU again rather than combining earlier stage data.
- Do not commit or push.

## Review Focus

- Missing CPU control readback or conflict-safe restoration: keep the production measurement path unavailable.
- CPU frequency source without verified unit and update semantics: do not populate `ActualAverageClockMHz`.
- Architectural register documentation or a module allow-list is not evidence that the current OEM platform accepts a requested value or can restore it safely.
- Unknown workload meaning: label scores as workload-specific, not general CPU performance.
- Unquantified background activity or unstable telemetry: mark the point invalid or incomplete; do not invent a repeatability threshold.
- Previously saved CPU-stage data from a different run or source: never combine it into the final report.

This readiness plan changes documentation only, so it adds no runtime tests. The code-level plans in Task 3 must assign named offline tests to each applicable review focus before implementation.

---

### Task 1: Consolidate CPU Capability Evidence

**Files:**
- Read: `docs/main-measurement-cpu-service-2026-11-20.md`
- Read: `docs/main-measurement-intel-telemetry-2026-11-20.md`
- Read: `docs/main-measurement-intel-mapping-2026-11-20.md`
- Read: `docs/main-measurement-intel-lifecycle-2026-11-20.md`
- Read: `docs/official-offset-write-decision-2026-11-20.md`
- Read: `src/PerformanceTuner.App/EmiCpuPowerReader.cs`
- Read: `src/PerformanceTuner.App/CpuShortLoadRunner.cs`
- Read: `src/PerformanceTuner.Core/HardwareContracts.cs`
- Create: `docs/cpu-first-measurement-readiness-2026-11-22.md`

- [x] Read the `.tools/main-measurement-2026-11-20/README.md` before consulting any files in that directory.
- [x] Build an evidence table for CPU power control, requested-value units/range, actual-state readback, original-state capture, conflict detection, restoration, independent monitoring, package-power source, average-frequency source, and temperature source. Each entry distinguishes proven behavior from an unverified lead.
- [x] Record the known EMI package-energy window and DTS temperature path separately from the unresolved CPU-frequency and control paths.
- [x] Record the hardware path as blocked because CPU control, actual readback, and conflict-safe restoration lack supporting device evidence; production adapters remain unavailable.
- [x] Verify every relative document link in the readiness report resolves inside the project.

**Expected result:** A short evidence matrix that names the remaining CPU hardware gates without expanding the host-query or hardware-test scope.

### Task 2: Prepare the CPU Measurement Contract for Review

**Files:**
- Modify: `docs/superpowers/specs/2026-11-22-cpu-first-staged-measurement-design.md`
- Modify: `docs/cpu-first-measurement-readiness-2026-11-22.md`

- [x] Propose `cpu-sha256-64k-v1` only as a workload-specific throughput candidate; state explicitly that its score does not claim general CPU performance or application performance.
- [x] Specify the fields required for a provisional CPU result using the current evidence model: run/mode/source identity, workload version, requested CPU setpoint, score, actual package power, verified average frequency, maximum temperature, validity, errors, and recovery outcome.
- [x] Mark setpoint source/range, CPU frequency source, repetition count, steady-state rule, aggregation method, and production temperature policy as unresolved wherever evidence does not determine them.
- [x] Recommend keeping the provisional CPU result internal for the first milestone; no UI behavior is implemented before review.
- [x] The user approved the CPU-specific contract's internal-only result boundary; workload and hardware policies remain gated on evidence.

**Expected result:** An explicitly reviewable CPU contract with no inferred hardware constants and no partial-result eligibility.

### Task 3: Split the Code-Level Plans After Evidence Gates Pass

**Files:**
- Create after CPU evidence is available: `docs/superpowers/plans/2026-11-22-cpu-provisional-measurement.md`
- Create after CPU path is plan-ready: `docs/superpowers/plans/2026-11-22-gpu-and-final-integrated-measurement.md`

- [ ] After CPU control, readback, recovery, average-frequency, and workload policy evidence is available, write a CPU-stage code plan with exact C# files, interfaces, result types, offline test names, and failure/cleanup cases. Do not invent hardware adapter steps.
- [ ] After the CPU path is plan-ready, write a separate GPU-and-final-integration code plan. It must keep the final CPU+GPU run under one run ID and include both scans, candidate retests, combined validation, restoration, and final eligibility.
- [ ] Include App and Tests build-only commands from the existing isolated build environment; do not include commands that start the App or hardware.
- [x] The evidence gate remains blocked: record the blocker and stop before code changes.
- [ ] Submit both plans for user review before implementation.

**Expected result:** Two independently reviewable, code-ready plans, or a documented evidence blocker with production behavior still unavailable.
