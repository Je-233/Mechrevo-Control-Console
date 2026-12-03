# APERF/MPERF Window Timing Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Record the spread of APERF/MPERF call boundaries across logical processors for each sequential sweep, while keeping raw samples and leaving frequency aggregation unavailable.

**Architecture:** Derive four summary values from existing monotonic call bounds: first and second sweep start spread (APERF call starts) and end spread (MPERF call ends). Leave a value null when the relevant processor boundaries are incomplete; do not set a threshold or classify a long spread as a failure.

**Tech Stack:** Existing C#/.NET 10 diagnostic and pure fake-clock test harness; no new dependencies.

**Spec:** `docs/superpowers/specs/2026-11-22-cpu-frequency-and-control-evidence-design.md`

## Global Constraints

- Read and write only within the project workspace; do not commit or push.
- Do not run the real capability probe, query the host, load PawnIO, or access hardware/services.
- Preserve all per-call values and time bounds; do not compute or publish `ActualAverageClockMHz`.
- Record timing only: no skew limit, pass/fail classification, parallel reads, or product-path integration.
- Use only synthetic clock and interface doubles in the offline test project.
- Sync the relevant root and tool-directory documentation with the implementation.

## Review Focus

- Start boundaries must use each processor's first APERF call start, not the MPERF call or a wall-clock timestamp.
- End boundaries must use each processor's first/second sweep MPERF call end and remain distinct from start spreads.
- A deliberately long inter-processor pause must be recorded without changing capture status.
- Missing boundaries must remain null rather than becoming zero or a fabricated estimate.
- The summary must appear in serialized diagnostic output without changing raw calls or adding an acceptance flag.

---

### Task 1: Record sweep boundary spreads

**Files:**
- Modify: `.tools/main-measurement-2026-11-20/cpu-temperature/tests/CpuCapabilityProbeTests.cs`
- Modify: `.tools/main-measurement-2026-11-20/cpu-temperature/CpuCapabilityProbe.cs`
- Modify: `.tools/main-measurement-2026-11-20/cpu-temperature/tests/README.md`
- Modify: `.tools/main-measurement-2026-11-20/cpu-temperature/README.md`
- Modify: `docs/superpowers/specs/2026-11-22-cpu-frequency-and-control-evidence-design.md`
- Modify: `docs/cpu-first-measurement-readiness-2026-11-22.md`
- Modify: `README.md`
- Modify: `AGENTS.md`
- Create: `docs/superpowers/plans/2026-11-24-aperf-mperf-window-quality.md`

**Interfaces:**
- Consumes: existing `CpuProcessorCapture.First/Second`, `DtsCall` monotonic bounds, and `TimestampFrequency`.
- Produces: a serialized `CounterSweepTiming` record with nullable `FirstSweepStartSpreadMs`, `FirstSweepEndSpreadMs`, `SecondSweepStartSpreadMs`, and `SecondSweepEndSpreadMs`.

- [x] **Step 1: Write failing fake-clock tests** for a normal sweep, a 123 ms pause before the second sweep's second processor, a missing sweep boundary, and JSON serialization. Assert hand-derived millisecond spreads and that the delayed trace remains `capture_completed`.
- [x] **Step 2: Run the test project and verify the new behavior fails** because the serialized `CounterSweepTiming` result is absent.

  Run: `.tools/build-environment/CompileOnly.ps1 -Project CpuTemperatureTests`, then `.tools/dotnet/dotnet.exe .build/bin/CpuTemperature.Tests/Release/net10.0/CpuTemperature.Tests.dll`

  Expected: build succeeds; the test executable reports the missing timing field and exits nonzero.

- [x] **Step 3: Implement the minimal timing summary** from monotonic `DtsCall` bounds in `CpuCapabilityProbe.cs`; calculate only max-minus-min spreads and leave missing boundaries null.
- [x] **Step 4: Run the full CPU temperature offline test suite** and confirm every case passes with zero failures.

  Run: `.tools/build-environment/CompileOnly.ps1 -Project CpuTemperatureTests`, then `.tools/dotnet/dotnet.exe .build/bin/CpuTemperature.Tests/Release/net10.0/CpuTemperature.Tests.dll`

  Expected: all existing and new pure-substitute cases pass; no real probe or hardware path runs.

- [x] **Step 5: Update the design, readiness, root, and tool READMEs** to describe the four recorded spreads, null behavior, and the continued absence of a threshold or aggregate frequency.
- [x] **Step 6: Re-run the full offline suite after documentation sync** and inspect the final diff for scope and path accuracy.

### Separately authorized follow-up sample (2026-11-24)

After the offline implementation plan was completed, the user separately authorized one administrator read-only `--read-capabilities` run. It recorded all four spreads in the real JSON; independent recalculation from the per-call monotonic bounds matched the serialized values. This later sample is documented in [the follow-up analysis](../../../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-followup-analysis-2026-11-24.md). It did not alter the offline implementation, introduce a threshold, aggregate frequency, or change the original plan's no-hardware scope for its implementation steps.

A subsequent offline comparison of the 2026-11-22 and 2026-11-24 raw captures found a positive conservative overlap across all per-processor APERF/MPERF windows in both samples, but did not identify a validated frequency-window acceptance threshold. Details are in [the comparison report](../../../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-window-comparison-2026-11-24.md); no hardware or tests were run for this comparison.
