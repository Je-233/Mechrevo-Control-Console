# CPU Sustained Capture Review Log Implementation Plan

> **For agentic workers:** Use the existing in-session implementation workflow. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Generate a readable UTF-8 sidecar log for every sustained CPU capture while preserving the raw JSON as the source of evidence.

**Architecture:** After the existing capture trace is serialized and the JSON stream is closed, format a Chinese summary from the in-memory trace and write a same-stem `.log` with exclusive creation. Stream the JSON file through SHA-256 for its size and digest; report log-write failure without changing capture status or damaging the JSON. Keep the sustained command entry CLI-only so the App-linked `CpuCalibrationEntry` continues to contain only the short diagnostic path.

**Tech Stack:** C# / .NET 10; existing dependency-free console test harness; `System.Security.Cryptography.SHA256`.

**Spec:** `docs/superpowers/specs/2026-11-25-cpu-sustained-review-log-design.md`

## Global Constraints

- Do not start a CPU capture, run hardware probes, or change the load, window timing, temperature limits, EMI reads, or JSON schema.
- Keep all source, test, build, and log output inside this project workspace.
- Keep the existing JSON as the raw evidence; create JSON and sidecar log with exclusive file creation.
- Hash the raw JSON with a streaming read so the 110 MB capture is not loaded into memory.
- If sidecar creation fails, leave the JSON and capture exit status intact and report the logging error.
- Do not connect the log summary to product scanning, recommendations, UI, stability assessment, or official CPU score.
- Do not commit or push.

## Review Focus

- Complete captures must show 10 warm-up windows and 3 scoring windows with their actual measurements; test the full synthetic trace and key rendered values.
- An 85°C stop must show an incomplete warm-up window, no scoring result, and no fabricated values; test a synthetic safety-stop trace.
- JSON hash and byte count must describe the saved file exactly without altering its content; assert them against the raw test file.
- A pre-existing `.log` path must not be overwritten; test that JSON remains readable and the capture result stays successful when log creation fails.
- The short capture mode must keep its existing JSON contract and must not produce a sustained review log; retain and extend the existing entry test.

---

### Task 1: Generate and verify the sustained-capture sidecar log

**Files:**
- Create: `.tools/main-measurement-2026-11-20/cpu-calibration/CpuSustainedCaptureLog.cs`
- Create: `.tools/main-measurement-2026-11-20/cpu-calibration/CpuSustainedCaptureEntry.cs`
- Modify: `.tools/main-measurement-2026-11-20/cpu-calibration/CpuCalibrationEntry.cs`
- Modify: `.tools/main-measurement-2026-11-20/cpu-calibration/Program.cs`
- Modify: `tests/PerformanceTuner.Core.Tests/CpuSustainedCaptureTests.cs`
- Modify: `tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj`
- Modify: `.tools/main-measurement-2026-11-20/cpu-calibration/README.md`
- Modify: `README.md`
- Modify: `AGENTS.md`
- Modify: `docs/superpowers/plans/2026-11-25-cpu-sustained-review-log.md`

**Interfaces:**
- Consumes: `CpuSustainedCaptureTrace`, `CpuSustainedCaptureWindowTrace`, the saved JSON path, and the existing explicit `--capture-sustained-cpu` entry.
- Produces: `CpuSustainedCaptureLog.Write(CpuSustainedCaptureTrace trace, string jsonPath) -> string`, returning the created `.log` path or throwing on file/hash/write failure for the entry boundary to report.

- [x] **Step 1: Add the failing synthetic entry tests**

Add assertions that two sustained runs create one `.log` each with matching JSON stems; the complete trace lists all warm-up/scoring windows, values, JSON size and SHA-256; an 85°C stop is marked incomplete and has no scoring result; the short mode creates no sustained log; and a colliding sidecar path is not overwritten while the raw JSON and capture exit status survive.

- [x] **Step 2: Run the focused tests and confirm the expected failure**

Run the existing Tests build and filtered test harness using the workspace-scoped `.tools/build-environment` scripts. Expected: the project builds, then the new assertions fail because the sustained entry currently creates JSON only and does not report log-write failure.

- [x] **Step 3: Implement the sidecar formatter and entry boundary**

Add a focused formatter/writer that reports capture status, UTC start/end and elapsed time, host/temperature/EMI setup, initial/maximum temperatures, every warm-up/scoring window's status/duration/batches/hashes/hash rate/power/temperature statistics, errors, and JSON path/size/SHA-256. Use invariant fixed-decimal formatting and Chinese labels. Close the JSON stream before hashing. Open `.log` with `FileMode.CreateNew`; catch its failure at the sustained entry boundary, print a clear error to stderr, and preserve the original trace status/exit code. Keep the short branch unchanged.

- [x] **Step 4: Re-run focused tests and confirm the expected pass**

Expected: both complete and incomplete synthetic log tests pass, log collision leaves the JSON readable and reports failure, and the short-mode contract remains unchanged.

- [x] **Step 5: Build both tools and run the full offline suite**

Build `CpuCalibration` and `Tests` in Release through the workspace-scoped build setup; run the complete offline test harness. Expected: 0 build warnings/errors and all tests pass, with build/test logs stored in a new uniquely named directory under `.tools/build-environment/logs/`.

- [x] **Step 6: Synchronize usage and status documentation**

Update the calibration README, root README, and AGENTS.md to describe the sidecar format and that the user runs the existing command manually. Record the exact test/build result in this plan. Keep the pending real capture and CPU `Unavailable` status accurate.

**Verification result:** `CpuCalibration`, `PerformanceTuner.Core.Tests`, and `PerformanceTuner.App` Release builds completed with 0 warnings and 0 errors; the full offline suite passed 376/376. Focused tests passed for complete/incomplete summaries and sidecar collision. The first App build exposed that the App-linked shared entry referenced CLI-only sustained types; moving sustained dispatch, collection, and logging to `CpuSustainedCaptureEntry.cs` fixed the project boundary. A read-only follow-up review found no remaining issues with the split. Build logs, the original failure, and the fixed verification are retained under `.tools/build-environment/logs/cpu-sustained-review-log-2026-11-25/`. No host hardware or CPU load was run.
