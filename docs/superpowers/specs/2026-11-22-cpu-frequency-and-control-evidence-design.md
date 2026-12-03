# CPU Frequency and Power-Control Evidence Design

Date: 2026-11-22

Status: The user selected retaining per-logical-processor APERF/MPERF evidence without publishing an aggregate frequency. This document records an offline design decision; future implementation still needs separate design approval and the hardware evidence gates below.

## Intent

Continue the CPU-first path without turning the current short-read probe into a formal frequency metric or treating the current RAPL settings as approved scan points. The final CPU and GPU result remains a same-run result; provisional CPU data remains internal.

## Goals

- Preserve the raw APERF/MPERF values and individual read time bounds for each logical processor.
- Leave `ActualAverageClockMHz` unset until both its frequency reference and sampling window are validated.
- Keep CPU power-limit control unavailable until writes, readback, conflict detection, restoration, and independent monitoring satisfy the existing hardware contract.

## Non-Goals

- No MSR writes, CPU load, mode changes, new hardware reads, product code, or CPU-only recommendation.
- No use of the current `0x610` fields as a supported power range or suggested setpoint.
- No aggregation of CPU measurements with GPU data from another run.

## Approaches

1. **Keep per-logical-processor counter evidence and defer aggregation. Selected.** Save raw counter values and per-call monotonic/UTC bounds. Do not produce a package-wide or all-CPU average. This matches the observed non-aligned windows and avoids assigning a meaning the current evidence does not establish.
2. **Calculate an active-time-weighted aggregate from counter deltas.** This can be reconsidered only after a common measurement window, reference frequency, and workload behavior are validated. It is not selected for the current CPU stage.
3. **Take an unweighted arithmetic mean of logical-processor frequencies.** Do not use this: a lightly active logical processor would count as much as a busy one, and sibling logical processors would each receive a full independent vote.

## Frequency Evidence

Intel documents IA32_MPERF and IA32_APERF as per-logical-processor counters, with observation limited to C0. The APERF/MPERF ratio is architecturally defined; the individual counter contents do not have independent semantic meaning. Intel's feedback example also calls for closely spaced reads and matching measurement windows.

The existing probe reads the counters sequentially on each logical processor, waits 500 ms, then reads them again in processor order. In the recorded run, the elapsed time between each processor's two MPERF call start timestamps ranged from 492.297 ms to 616.149 ms; the actual counter-read times are only bounded by each call's before/after timestamps. This proves that the counter path returned data on this host, but not that all processors describe one common interval. The captured CPUID.15H calculation of 806.4 MHz is the TSC frequency, not a direct reading of core frequency. Intel defines per-logical-processor effective frequency over an OS-visible C0 window as `delta(APERF) / delta(MPERF) * TSC frequency` (current SDM §17.5.5); the reference relationship is therefore architecturally defined, while this probe still lacks a shared interval and an approved product aggregation rule. The follow-up offline review documents the source and limits: [frequency-reference review](../../../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-frequency-reference-review-2026-11-24.md).

## Offline APERF/MPERF Window Review (2026-11-24)

The saved capture and current probe source were compared without rerunning the probe. The source pins the calling thread to each logical processor, reads APERF then MPERF, sweeps all processors, waits 500 ms, and performs a second sequential sweep. The recorded first-sweep APERF call-start spread is 0.6634 ms; the second-sweep spread is 124.4824 ms. In that second sweep, there is a 109.78 ms gap between processor 2's MPERF call completing and processor 3's APERF call starting. The capture records the gap but does not identify its cause. `CounterSampleInterval` is a wait between sweeps; it does not guarantee a common per-processor measurement window.

`DtsCall` bounds each native call with monotonic timestamps, but the exact instant at which the counter is read is only known to fall within those call bounds. `CpuCapabilityCapture` now computes four nullable spreads in `CounterSweepTiming`: each sweep's start spread is the max-minus-min of per-processor APERF call-start timestamps, and each sweep's end spread is the max-minus-min of per-processor MPERF call-end timestamps. These timing summaries use the monotonic timestamp frequency; a missing boundary remains null. They do not impose a skew limit, classify a capture as failed due to spread, or authorize any combined frequency metric. The stored 2026-11-22 capture predates this field and was not rerun. No numeric skew limit can be derived from the saved capture, and no frequency aggregation is approved.

Two implementation candidates were reviewed:

1. **Keep the sequential sweep and expose its window quality.** This reuses the existing single-handle path and preserves current raw evidence. It cannot force processors onto one interval; consumers must keep processor-specific windows and must not combine them when skew is outside a separately validated limit. This is the safe baseline for the selected raw-only policy.
2. **Capture in parallel with CPU-affine workers and rendezvous barriers.** Each dedicated worker would remain pinned to one logical processor, take its own APERF/MPERF pair at coordinated start and end gates, and record per-read bounds. The existing `IPawnIoApi` contract does not specify concurrency. A later source review found that PawnIO 2.2.0 serializes calls through one loaded VM context with a `FAST_MUTEX`; submitting several calls on one handle therefore does not make the interpreter's MSR operations concurrent. Separate handles create separate file-object VM contexts in the reviewed source, but their combined lifecycle and actual sampling behavior have not been validated. See [PawnIO concurrency review](../../../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-concurrency-review-2026-11-24.md).

The saved 12-processor capture has 48 APERF/MPERF calls whose measured native-call duration averages about 0.0065 ms (maximum 0.0258 ms), while the second-sweep APERF start spread is 124.4824 ms. A 109.78 ms gap falls between processor 2's MPERF return and processor 3's APERF start; the capture does not identify its cause. A later authorized sequential capture recorded 0.6483 ms for the second-sweep APERF start spread; it does not explain why the two captures differ. A multi-handle design would add one loaded module and owned handle per worker plus dedicated-thread affinity, abortable synchronization, and all-worker cleanup. Because the selected policy retains raw per-processor counters and does not aggregate a common-window frequency, these two samples do not justify that prototype. See [the offline multi-handle feasibility assessment](../../../.tools/main-measurement-2026-11-20/cpu-temperature/pawnio-multi-handle-feasibility-2026-11-24.md).

An offline comparison of both captures found per-processor APERF window bounds of 492.3182–616.1562 ms and 501.7088–528.2170 ms, respectively. The conservative intersection across all 24 APERF/MPERF windows was 491.6558 ms and 501.0557 ms. Both sets therefore have a descriptive overlapping interval, while their window lengths and the sweep containing the large cross-processor spread differ. The intersection is bounded by call timestamps; no counters were read exactly at its endpoints, so it cannot produce a ratio over that exact shared interval. The two captures do not establish a useful pass/fail threshold or validated common-window frequency rule. See [the raw-window comparison](../../../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-window-comparison-2026-11-24.md).

The 42-case offline suite now includes a fake-clock case where APERF start spreads are 2 ms in both sweeps while MPERF end spreads are 10 ms and 20 ms. The case passes with the intended boundary selectors and fails when APERF completion timestamps are substituted for APERF start timestamps. It changes no sampling behavior and uses no host or hardware calls.

Interpolating counter values across repeated sequential sweeps was not selected: it assumes counter rates between reads are smooth enough for the target interval, which is not established for a changing CPU workload. CPUID.15H supplies the TSC scale used by Intel's per-processor APERF/MPERF relation; it is not itself a measured core frequency. A product-level `ActualAverageClockMHz` still needs a defined measurement scope and aggregation rule, and the current samples do not share a measured common interval. Keep that field unset until those semantics and the sampling evidence are validated. CPUID.16H reports specification frequencies for display purposes and must not be substituted as a counter-conversion reference.

**Recommendation:** retain the current sequential raw-only capture. The approved offline addition records start/end spread for both sweeps and has fake-clock cases for ordinary and long inter-processor delays; a long delay is recorded without rejection. It sets no threshold and calculates no average. The source review gives no reason to parallelize calls on one handle because the driver serializes their VM execution; multiple handles remain an unvalidated alternative. The implementation phase itself did not run the real probe, query the host, or access PawnIO. After implementation, the user separately authorized one read-only follow-up capture; its independently recalculated timing values and limits are documented in [the follow-up analysis](../../../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-followup-analysis-2026-11-24.md). That sample did not change the sequential design decision or product-path code.

For the current internal CPU stage:

- Retain each logical processor's raw first and second APERF/MPERF values, status/count, processor identity, and call time bounds.
- Do not average per-processor ratios or sum counter deltas into a single frequency.
- Do not fill `ActualAverageClockMHz`; a missing value must keep any formal candidate ineligible.
- Revisit product frequency aggregation only after its logical-processor/workload meaning is specified and a sampling design establishes the required comparable windows. The architectural TSC reference relation is documented, but the current raw-only policy does not select an aggregation.

## RAPL Evidence and Control Boundary

The captured read-only values were:

| Register | Raw value | Offline interpretation |
| --- | --- | --- |
| `0x606` | `0x00000000000A0E03` | Power unit field is 3, or 1/8 W per encoded power unit. |
| `0x610` | `0x004283C000A183C0` | PL1 and PL2 fields each encode 960 units (120 W); both enable bits are set; lock bit 63 is clear. |
| `0x614` | `0x0000000000000168` | Thermal-spec-power field encodes 360 units (45 W); the captured minimum and maximum power fields are zero. |

These are the values present during one read-only capture. The `0x610` entries are configured average-power limits over their respective time windows, not measured package consumption. The 45 W thermal-spec field is not a measured load, safe limit, or proof that 120 W values are supported by the notebook. Zero minimum/maximum fields do not supply a usable range.

Intel documents `0x610` as a package average-power control register. Its lock bit, when set, prevents changes until reset. The observed clear lock bit only says that the register was not locked at that instant; it does not prove a requested value is accepted, effective, safe, or protected from an OEM or another controller changing it.

The existing `IHardwareSession.ApplyTemporaryAsync` contract requires the expected state and control lease to be checked atomically at the write boundary, followed by readback. The current PawnIO binding exposes only the read operation in this product path; separate read and write calls would not provide compare-and-write atomicity against external firmware/software. Recovery also requires expected-state conflict checks and a healthy independent recovery watch, which is still unavailable.

Therefore:

- Keep the production hardware session and CPU scan unavailable.
- Do not add a PawnIO write binding or issue `WRMSR`.
- Do not set the lock bit.
- Before reconsidering control, require model-specific value/range evidence, a control path that can enforce the existing write contract against other writers, verified post-write values and telemetry, conflict-safe restoration, and an independent recovery monitor.
- Any future write or load test needs a new, explicit user-approved scope.

## Constraints and Remaining Work

- `cpu-sha256-64k-v1` remains a workload-specific diagnostic score candidate, not general CPU or application performance.
- The current internal stage produces no frequency aggregate. If the final report requires `ActualAverageClockMHz`, that field remains null and the formal candidate is ineligible.
- The existing CPU short-load diagnostic and its UI remain unchanged.
- CPU and GPU must be measured again under the same final `RunId`.
- No product implementation plan is ready until the product frequency/window semantics, CPU control/recovery, workload, repeatability, and thermal-policy evidence gates are resolved.

## Sources

- Intel, *64 and IA-32 Architectures Software Developer's Manual*, Vol. 3B, February 2026, sections 17.2 and 17.10.3: [combined manual](https://cdrdv2-public.intel.com/874240/325462-090-sdm-vol-1-2abcd-3abcd-4.pdf)
- Local read-only capture and analysis: [raw capture](../../../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-result-639308872161798611.json) and [analysis](../../../.tools/main-measurement-2026-11-20/cpu-temperature/cpu-capability-capture-analysis-2026-11-22.json)
- Existing control contract: [HardwareContracts.cs](../../../src/PerformanceTuner.Core/HardwareContracts.cs)
