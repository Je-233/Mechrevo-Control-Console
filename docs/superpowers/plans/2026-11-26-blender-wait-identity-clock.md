# Blender 等待身份与 ETW 时钟记录 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. User approval covers minimal offline implementation; no new live run is authorized.

**Goal:** Record actual wait arguments/thread identity and provide a read-only owned-session clock query entry for a future controlled diagnostic.
**Architecture:** Extend existing Blender trace/log at the actual wait boundary. Add one diagnostic-only ETW query command to the existing CpuCalibration CLI; raw Win32 boundary is injectable for offline tests. No new scheduler, timer optimization, background service or logging pipeline.
**Tech Stack:** C#/.NET10, Windows x64 P/Invoke, existing custom console tests.
**Spec:** .tools/blender/scheduler-diagnostics-2026-11-26/event-semantics-audit/next-minimum-records.md

## Global Constraints

- Only workspace writes; read outside allowed. No commit/push or deletion of historical evidence.
- No hardware, WPR, Blender, real CPU workload, native ETW session query, UAC or network during this implementation. Only workspace dotnet for builds/fake tests with redirected environment.
- 100ms maximum sample age/check interval; 85°C stop; four warmup/three score suites; current cleanup/cancellation semantics unchanged. Formal CPU scan remains Unavailable.
- Historical manifests/raw logs/authorization markers and previously tested output DLLs are immutable. New build outputs under .tools/build-environment/logs/blender-wait-identity-clock-2026-11-26.
- Existing spec is accepted; no repeated brainstorming approval. Node snapshots replace git/bash tools because this unborn branch has no commit and user forbids commits/external launch.
- Independent task review and one final overall review. No automatic live retry or runtime execution.

## Review Focus

- Logged integer request differs from actual WaitOne argument: assert one ceil conversion and same forwarded value.
- Return then cancellation loses actual call fact: assert bool/end boundary saved while decision remains missing.
- Offline tests accidentally invoke native/hardware: inject all new native boundaries and retain existing fake process/DTS/EMI.
- ETW failure or unknown clock looks like QPC: keep failed output fields null and never prefill ClientContext.
- Command dispatch reaches benchmark path, or query mutates sessions: exact command contract; only ControlCode QUERY=0; no retry/enumeration/UPDATE/FLUSH/STOP.

## Task 1: Capture thread identity and actual WaitOne boundary

Files: modify .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCapture.cs and BlenderOpenDataCaptureLog.cs; tests/PerformanceTuner.Core.Tests/BlenderOpenDataCaptureTests.cs plus related existing entry/log tests if necessary.
Interfaces: trace ProcessId/RuntimeVersion/TimestampSource; suite SafetyWorkerOsThreadId; timing WaitRequestMilliseconds, WaitCallStartedTimestamp, WaitCallReturnedTimestamp, WaitSignaled, WaitCallError. Preserve existing outer wait/decision fields. Replace internal wait seam with Func<int,CancellationToken,bool>; native WaitOne delegate performs only the actual call. Convert and record integer at the call site once. Inject OS thread id getter for offline tests; production calls kernel32 GetCurrentThreadId via System32 lookup. Identify System TimeProvider as Stopwatch; fake provider by actual type, never claim QPC for fake time.

- [ ] Write behavioral failing tests, run valid RED before implementation.
- [ ] Add identity and exact-call recording, including failed/cancelled/skipped waits; no new thresholds or behavior fixes.
- [ ] Verify JSON and text output contain matching identities/parameters/boundaries on success/failure.
- [ ] Focused tests; Tests and CpuCalibration Release builds; full custom offline suite once.
- [ ] Controller checks logs/diffs/hashes; independent task review; fix Important/Critical only.

## Task 2: Diagnostic-only ETW owned-session clock query

Files: add .tools/main-measurement-2026-11-20/cpu-calibration/EtwSessionClockQuery.cs; modify its Program.cs; add tests/PerformanceTuner.Core.Tests/EtwSessionClockQueryTests.cs and link/registration in test csproj/Program.
Interfaces: exact separate command --query-etw-session-clocks --run-id <GUID> --system-session <complete-name> --clr-session <complete-name>. Parser/entry injectable, writes JSON to provided stdout and returns status. Caller must supply names from its just-started owned WPR session; query does not establish ownership and does not enumerate. No live execution in this plan.

Record run id, runtime/process/Stopwatch frequency, requested full name, query before/after timestamps, native return code, successful raw ClientContext and clock label, Guid/HistoricalContext, returned session name, mode and optional filename. Query via ControlTraceW with code0 only. Zeroed buffer initialized per API with offsets/size and no fake clock. Use correct Windows x64 layout and bounded UTF16 parsing; failure outputs not trusted. Return failure for unsuccessful, malformed/mismatched identity or unsupported/unknown/non-QPC clock; retain raw successfully returned values in JSON. No retries, no other control operations.

- [ ] Write and observe RED tests for exact CLI routing, actual query code/name/buffer layout, success and failure/unknown clocks/malformed strings.
- [ ] Implement minimal query boundary and entry; mock native call in tests, never query real sessions.
- [ ] Tests/CpuCalibration Release builds; focused and full offline suite.
- [ ] Controller checks evidence and independent task review.

## Final verification and handoff

- [ ] Whole-change independent review, final source/product/evidence identity checks.
- [ ] Sync root README/AGENTS, calibration and scheduler docs, investigation follow-up and CPU readiness.
- [ ] Report exact offline results and known limitations. Next is prepare/disclose one no-load toolchain check, then separately authorize Blender diagnosis. No real execution performed here.
