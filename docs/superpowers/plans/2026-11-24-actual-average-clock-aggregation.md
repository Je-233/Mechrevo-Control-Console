# `ActualAverageClockMHz` CPU Aggregation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a deterministic CPU-only calculator for `ActualAverageClockMHz` from a workload-declared processor set and complete APERF/MPERF deltas measured over one identical window.

**Architecture:** Add a pure function in `PerformanceTuner.Core` that rejects incomplete or mismatched evidence with `null` and computes the approved `ΔMPERF`-weighted APERF/MPERF ratio against TSC MHz. Keep it disconnected from `IBenchmarkRunner`, reports, eligibility, and hardware samplers; defer GPU calculation until the meaning and coverage of its source samples are established.

**Tech Stack:** C# / .NET 10; existing dependency-free console test harness.

**Spec:** `docs/superpowers/specs/2026-11-24-actual-average-clock-contract-design.md`

## Global Constraints

- The CPU processor set `S` is explicitly declared by the workload.
- Every processor in `S` must have exactly one valid APERF/MPERF delta over the measurement point's exact verified scoring window; missing, duplicate, extra, invalid, or mismatched evidence returns `null` for the whole CPU average.
- Calculate `TSC_MHz × ΣΔAPERF_i / ΣΔMPERF_i`; use TSC frequency, never CPUID.16H nominal frequency.
- Do not interpolate counters to manufacture a common window, fill the product field, change report schemas, connect a production runner, access hardware, or add dependencies.
- GPU time averaging is outside this implementation slice until its source update semantics and window coverage are verified.
- Keep all changes inside the workspace; do not run host hardware probes or commit/push.

## Review Focus

- Declared and observed processor IDs must match exactly; missing, duplicate, or extra IDs return `null`.
- Every processor counter window must exactly match the measurement point's start and end timestamps, with start earlier than end; otherwise return `null`.
- Either counter delta being zero returns `null`, rather than dividing by zero or accepting a partial ratio.
- TSC MHz and the calculated result must be finite and positive; invalid values return `null`.
- The aggregate must use the sum of deltas, not an unweighted mean of per-processor ratios; the fixed test vector below distinguishes those results.

---

### Task 1: Add the pure CPU clock aggregator

**Files:**
- Create: `src/PerformanceTuner.Core/ActualClockAggregation.cs`
- Create: `tests/PerformanceTuner.Core.Tests/ActualClockAggregationTests.cs`
- Modify: `tests/PerformanceTuner.Core.Tests/Program.cs`

**Interfaces:**
- Consumes: workload-declared logical processor IDs, the measurement point's monotonic scoring-window start/end timestamps, one APERF/MPERF delta record per processor, and the valid TSC reference frequency in MHz.
- Produces:
  - `public readonly record struct CpuClockCounterWindow(int ProcessorId, ulong AperfDelta, ulong MperfDelta, long StartTimestamp, long EndTimestamp)`
  - `public static double? ActualClockAggregation.CalculateCpuAverageClockMHz(IReadOnlyList<int> workloadProcessorIds, IReadOnlyList<CpuClockCounterWindow> processorWindows, long measurementWindowStartTimestamp, long measurementWindowEndTimestamp, double tscFrequencyMHz)`

- [ ] **Step 1: Write focused failing tests**

Add these cases to `ActualAverageClockAggregationTests.Cases` and register that collection in `Program.cs`:

1. `ComputesCpuAverageClockMHzWithMperfWeighting`: for processor IDs `[0, 1]`, the expected scoring window `[10, 20]`, matching counter windows, deltas `(APERF=2, MPERF=1)` and `(APERF=1, MPERF=3)`, and TSC `1000 MHz`, assert `750 MHz` (not the unweighted per-processor mean).
2. `ReturnsNullWhenProcessorSetsDoNotMatch`: separately assert `null` for a missing processor, an extra processor, duplicate declared IDs, and duplicate sample IDs.
3. `ReturnsNullWhenCounterWindowsAreIncompleteOrDiffer`: separately assert `null` for a nonpositive measurement window, a counter window whose start differs from the scoring window, one whose end differs, and processor counter windows that differ from each other.
4. `ReturnsNullForZeroCounterDeltas`: separately assert `null` when any required APERF or MPERF delta is zero.
5. `ReturnsNullForInvalidTscOrResult`: separately assert `null` for an empty declared processor set, zero, negative, NaN, and infinite TSC MHz, and for a non-finite result (use `double.MaxValue` TSC with an APERF/MPERF ratio greater than one).

- [ ] **Step 2: Run a focused test to confirm the missing implementation fails**

Run: `.tools/dotnet/dotnet.exe run --project tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj -- --filter ComputesCpuAverageClockMHzWithMperfWeighting`

Expected: compilation fails because `CpuClockCounterWindow` and `ActualClockAggregation.CalculateCpuAverageClockMHz` do not exist yet.

- [ ] **Step 3: Implement the minimum calculator**

In `ActualClockAggregation.cs`, validate the declared and observed IDs as exact unique sets, require each record's timestamp window to exactly equal the supplied measurement scoring window and be valid, require both deltas and TSC MHz to be positive and finite, sum deltas into `decimal` accumulators before division, then return the finite positive result of `tscFrequencyMHz * (double)(sumAperf / sumMperf)`; otherwise return `null`. Do not add a tolerance, accept partial processor sets, or infer an overlapping window.

- [ ] **Step 4: Run each focused aggregation test**

Run the same project command with each filter: `ComputesCpuAverageClockMHzWithMperfWeighting`, `ReturnsNullWhenProcessorSetsDoNotMatch`, `ReturnsNullWhenCounterWindowsAreIncompleteOrDiffer`, `ReturnsNullForZeroCounterDeltas`, and `ReturnsNullForInvalidTscOrResult`.

Expected: each selected test passes. These tests use literal values only and must not call a hardware or telemetry API.

- [ ] **Step 5: Build the test project**

Run: `.tools/dotnet/dotnet.exe build tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj`

Expected: build succeeds with zero errors.

### Task 2: Synchronize the approved contract and implementation boundary

**Files:**
- Modify: `docs/superpowers/specs/2026-11-24-actual-average-clock-contract-design.md`
- Modify: `README.md`
- Modify: `AGENTS.md`
- Modify: `docs/cpu-first-measurement-readiness-2026-11-22.md`

**Interfaces:**
- Consumes: the approved CPU set/window/weighting rules and the Task 1 implementation boundary.
- Produces: documentation that distinguishes the approved CPU calculation rule from unavailable production sampling, and records that GPU averaging remains unresolved.

- [ ] **Step 1: Update the design record**

Record the CPU processor-set and missing/mismatched-window decisions as approved, mark the pure calculator as implemented offline but still disconnected from production, and keep GPU sample update semantics, full measurement-window coverage, and evidence traceability listed as unresolved.

- [ ] **Step 2: Update the project status documents**

Replace stale wording that says CPU aggregation semantics are undecided. State that the formula is defined and the pure helper is implemented, while current hardware samples still lack common-window counter deltas and production frequency remains unpopulated; keep CPU production readiness `Unavailable`.

- [ ] **Step 3: Verify documentation links and boundaries**

Check that the spec and plan links resolve, no text claims that this helper is wired into a runner or populates `MeasurementPoint.ActualAverageClockMHz`, and the root `README.md` and `AGENTS.md` describe the same current state.
