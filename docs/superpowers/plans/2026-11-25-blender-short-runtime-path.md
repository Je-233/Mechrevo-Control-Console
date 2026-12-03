# Blender Short Runtime Path Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. Steps use checkbox tracking. User prohibits commits.

**Goal:** Make the independent CPU benchmark use a shorter, contained project-local runtime root.
**Architecture:** Reuse the existing single cache-root boundary. Share one cache-directory constructor across runtime, capture validation and capture entry; put new results below that cache.
**Tech Stack:** C#/.NET 10, existing offline test executable and Node-only orchestration.
**Spec:** docs/superpowers/specs/2026-11-25-blender-short-runtime-path-design.md

## Global Constraints

- Only write within the current project workspace. No commit or push; preserve all old benchmark data, binaries and one-shot execution markers.
- No network, Blender/launcher execution, elevation, hardware collectors, CPU rendering workload, service operations, EC/MSR/PL writes, or profile switching in this repair.
- Build and offline tests may run only workspace .tools/dotnet/dotnet.exe through existing Node child_process with shell:false; do not invoke PowerShell, cmd, git, bash, Python, rg, or any other outside-workspace executable.
- Use the existing C#/.NET implementation; fixed CLI 3.3.0, Blender 5.2.0, scenes monster/junkshop/classroom, CPU mode, --json --verbosity 3, four warm-up and three scoring suites, existing temperature limits and evidence rules remain unchanged.
- The active cache root is workspace/.tools/blender; program cache, redirected environment directories and new results remain within that same root. New results root is workspace/.tools/blender/results.
- The calibration project location and CalibrationDirectory metadata remain .tools/main-measurement-2026-11-20/cpu-calibration. Existing deep cache/results and .tools/b52 diagnostics are retained.
- Keep the existing path containment and full reparse-chain checks before downloader or child starts, no evidence overwrite, pinned archive validation, error-chain reporting and failure-without-score behavior.
- No new fallback, junction, symlink, registry change, path tolerance or generalized migration system. A shared path constructor is justified only for the runtime/capture/entry repeated value.
- All test processes use fake native APIs/sensors/processes. Physical reads are limited to prepared project files; the full offline suite is allowed, real collectors are not.

## Review Focus

- Same new cache root returned by runtime and accepted by capture before any process starts.
- Entry creates new evidence under the short root; original calibration metadata remains valid.
- Reparse paths and mismatched launcher cache remain rejected before downloader/process calls.
- Cached pinned ZIP reuse and corruption handling still have zero unexpected HTTP calls.
- Current-project known DLL path lengths drop below 260 without adding a blanket runtime threshold.

### Task 1: Shorten the shared Blender cache and result root

**Files:**
- Modify: .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataRuntime.cs
- Modify: .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCapture.cs
- Modify: .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataCaptureEntry.cs
- Modify: tests/PerformanceTuner.Core.Tests/BlenderOpenDataProcessTests.cs
- Modify: tests/PerformanceTuner.Core.Tests/BlenderOpenDataCaptureTests.cs
- Modify: tests/PerformanceTuner.Core.Tests/BlenderOpenDataEntryTests.cs

**Interfaces:** Keep all public runtime/process/entry signatures. A single internal BlenderPaths.CacheDirectory(string workspaceRoot) returning Path.Combine(workspaceRoot, ".tools", "blender") may be shared by the three production callers; do not add new configuration surfaces.

- [ ] Update behavioral tests to require runtime.CacheRoot == Path.Combine(fixtureRoot, ".tools", "blender") and entry evidence == Path.Combine(fixtureRoot, ".tools", "blender", "results", ResultDirectoryName(id)). Add/extend a fake capture integration assertion so launcher/process/cache/environment/result paths all agree. Assert the known pinned DLL suffix at the actual permitted workspace is shorter than 260.
- [ ] Build tests and run each changed/new focused case against unchanged production code; record expected cache/path failures as RED. Configuration/compiler mistakes do not count.
- [ ] Change the repeated cache anchor in runtime/capture/entry, keep CalibrationRelativePath unchanged, and update affected fixture paths/assertions. Reuse existing guards.
- [ ] Rebuild Tests Release, run focused cases GREEN, build CpuCalibration Release, then run the full offline suite once. All outputs use the new task log directory; preserve previous binaries.
- [ ] Self-review and write task-1-report.md with exact commands, exit codes, RED/GREEN reasons, final file hashes, tests and any concerns. No commits.
- [ ] Controller prepares a full baseline-to-current review package, obtains task and final independent reviews, synchronizes root/directory documentation and future-run disclosure, and verifies saved evidence.

## Execution decision

The user already approved the small repair and prefers subagents. Proceed without another design/plan approval. Existing unborn codex/offline-foundation checkout is retained; Node snapshots replace commit-range review packages. Do not start external bash/git to run skill scripts.
