# CPU-First Staged Measurement Design

Date: 2026-11-22

Status: The user approved CPU-first as the development sequence, retained CPU+GPU measurement as the final product goal, and confirmed that the final CPU/GPU data must be measured under one run ID rather than combined across runs. The user approved keeping any new CPU scan-stage artifact internal, separate from the existing short-load diagnostic page. Workload and hardware policies remain evidence-gated. No product code or measurement behavior is changed.

## 1. Goal

Implement and verify the CPU measurement path first, then add the GPU path and produce a final result that contains both CPU and GPU scans. CPU-first is an implementation sequence, not a change to the final product scope.

A CPU-only intermediate result is provisional. It must not become an eligible final report, enable a recommendation, or be presented as the complete CPU/GPU sweet spot.

## 2. Approaches

1. **Build CPU components first and keep new scan-stage output internal.** Develop and validate CPU-specific contracts and components before GPU integration. Do not add a CPU-only scan or recommendation page. The existing, separately labeled CPU short-load diagnostic remains unchanged. The final integrated run still measures CPU and GPU under one run ID. This follows the agreed development order while avoiding a second user-facing scan result that would need to be repeated for the final run. **Approved.**
2. **Expose a provisional CPU scan result in the app.** This gives early visibility into CPU measurements, but adds UI and persistence behavior for data that cannot produce a recommendation and must be measured again in the final run.
3. **Implement CPU and GPU measurement together.** This minimizes an intermediate contract but does not follow the agreed CPU-first development sequence.

The agreed direction fixes CPU-first development and same-run final measurement. The user approved internal-only CPU scan-stage data on 2026-11-22; this does not remove or change the existing CPU short-load diagnostic.

## 3. Current Constraints

- The production WinUI composition still uses unavailable hardware, benchmark, recovery-monitor, and official-offset adapters, with no trusted performance store.
- `RunController` requires both CPU and GPU scan plans. Its final path includes both scans, candidate retests, combined validation, restoration, and report publication.
- `RecommendationEligibility` requires both scan domains, both selected recommendations, completed retests, completed combined validation, and clean recovery.
- The separate CPU short-load diagnostic records `cpu-sha256-64k-v1` throughput, package power, and maximum observed temperature. It does not scan CPU power limits or provide the complete measurement point required by the final report. The workload is only a candidate for a workload-specific score, not general CPU or application performance.
- A separately authorized read-only probe confirmed that this host can read package MSRs `0x606`, `0x610`, `0x614` and two APERF/MPERF frames on each of its 12 logical processors. The probe did not write controls or run a workload. `0x610` bit 63 was clear, but this does not prove a usable control range or safe restoration. Intel's TSC reference relation for APERF/MPERF has since been confirmed from the saved CPUID.15H inputs; counter windows still vary by processor and timing, and the product aggregation rule remains unresolved.
- Three completed diagnostic runs are useful local observations, but background activity was not measured and the results do not establish a repeatability threshold or formal readiness.

These constraints keep partial CPU measurements from being mistaken for a final recommendation.

## 4. Proposed Stages

### Stage A: CPU Measurement Path

First define the CPU contract and implement CPU-specific components using evidence-backed control and telemetry. `cpu-sha256-64k-v1` is a workload-specific throughput candidate only. Before selecting it, define the score meaning, measurement window, steady-state rule, repeat count, and aggregation method.

The path must capture actual CPU package power and average operating frequency, temperature and safety observations, workload version, and the setpoint that was requested. CPU power limits and their units/ranges must come from verified device capability, not an assumed range.

Until control, readback, and conflict-safe restoration are verified, the production hardware adapter remains unavailable. The recommended first CPU milestone is an internal validation artifact using a dedicated type and storage path separate from `RunReport` and `IPerformanceStore`; it cannot be applied, used to enable a recommendation, or presented as the final result. The exact artifact fields and remaining decisions are listed in [CPU measurement readiness](../../cpu-first-measurement-readiness-2026-11-22.md).

### Stage B: GPU Measurement Path

Add the GPU workload, locked-clock control and readback, actual power/clock/temperature telemetry, workload versioning, and conflict-safe restoration. Keep GPU core-offset editing deferred; a scan must use a separately verified fixed offset baseline.

### Stage C: Final CPU+GPU Run

The eligible final run contains CPU and GPU scans, candidate retests, per-domain selection, combined validation, and verified restoration. The final recommendations remain mode-local and use the existing 95% selection rule over valid measurements in the same run.

The initial design does not combine CPU measurements from an earlier provisional run with later GPU measurements. The final run performs its required CPU and GPU measurements under one run ID and one verified source. This avoids treating stale or differently configured measurements as comparable. Any later cross-run reuse would need a separate provenance and comparability design.

Only the complete final report can pass `RecommendationEligibility`; a lower combined score is reported as a result and does not silently alter the independently selected CPU or GPU recommendation.

## 5. Safety and Evidence Gates

- Do not write CPU or GPU controls until original state capture, expected-state-bound writes, actual readback, conflict detection, and restoration are evidenced for the target device.
- Keep an independent recovery monitor requirement. A CPU-only measurement phase does not waive monitoring or cleanup requirements for any control it changes.
- Any user stop, power interruption, temperature limit, stale telemetry, workload error, device loss, state mismatch, or recovery failure invalidates the affected measurement and prevents a successful final recommendation.
- The existing CPU diagnostic's 80°C start and 85°C stop values, timing limits, and current host restriction are not automatically production calibration values.
- Do not guess CPU power ranges, thermal limits, sampling policy, or GPU baselines. Record unsupported or unknown values as unavailable.
- The current PawnIO temperature path has only been verified on the existing i5-11400H device. If a future release depends on PawnIO on another device, disclose the per-device installation requirement and verify that device separately.

## 6. Decisions Needed Before Code-Level Implementation Plans

- Whether the production CPU workload remains `cpu-sha256-64k-v1` or uses a different workload that better represents the intended CPU behavior.
- Host-verified CPU power-limit support/setpoints and a validated all-CPU actual-frequency measurement method.
- Per-setpoint repetitions, steady-state criteria, measurement-window duration, and aggregation rules.
- Production temperature admission and stop policy, including the evidence required to justify its thresholds and sample age.

The CPU-specific contract has been approved. Evidence-dependent hardware and workload policies remain unresolved and must be established before code-level plans can specify their values or hardware actions. The current readiness plan only organizes evidence and records the blocker; it is not a code implementation plan. No value is inferred from the short diagnostic runs.

## 7. Not Included

- No product code changes, hardware calls, control writes, installation, or CPU load are authorized by this design.
- The one separately authorized capability read is recorded in [CPU measurement readiness](../../cpu-first-measurement-readiness-2026-11-22.md); this design grants no further hardware authorization.
- No CPU-only result is labeled a final recommendation.
- No change to the final CPU+GPU product goal, mode isolation, 95% selector, or manual-application gate.
- No GPU offset editing, cross-device support, or reuse of measurements across separate runs.
