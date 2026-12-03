# Blender Open Data CPU Reference Benchmark Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add an isolated Windows calibration command for seven Blender Open Data CPU suite runs, with package-power and temperature evidence, without changing product benchmarks.

**Architecture:** Keep the runner inside the existing CPU calibration CLI. Use separate runtime/process containment, result parsing, capture coordination and evidence-writing responsibilities; inject process and sensor boundaries so offline tests need no hardware or Blender.

**Tech Stack:** .NET 10/C#, built-in HTTP and JSON APIs, Windows Job Objects, existing DTS/EMI readers and workspace-scoped test scripts.

**Spec:** `docs/superpowers/specs/2026-11-25-blender-cpu-reference-benchmark-design.md`

## Global Constraints

- Pin Windows CLI `3.3.0`, Blender `5.2.0` LTS, CPU mode, and scenes `monster`, `junkshop`, `classroom` in that order. Run four complete warm-up suites, then three scoring suites.
- Score each scene by `stats.samples_per_minute`; suite total is the sum of the three scene scores. Describe each scoring scene's mean/range and the three suite-total mean/range. Add no pass threshold and do not convert to SHA-256 throughput.
- Preserve raw stdout/stderr and record launcher/Blender paths and SHA-256, scene checksums, CPU thread/system/device metadata, user-confirmed mode label, UTC/monotonic timing, AC, DTS and EMI state. If Blender's installed executable cannot be identified under the redirected cache, do not mark complete.
- Reuse the 100°C DTS reference, AC requirement, start at or below 80°C, stop at 85°C, and existing 100 ms DTS age/check limits. On stop, terminate the launcher and child renders; publish no score unless the job has zero active processes.
- Put launcher/Blender/scene caches, child `APPDATA`/`LOCALAPPDATA`/`TEMP`/`TMP`, outputs and logs under `.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/`. Reject path escapes/reparse paths; stop if the actual program requires other external writes.
- Never pass `--submit`, log in, change performance mode, write MSRs, access PL/EC controls, or control the official service; do not connect to product scan/recommendation/report/UI. DTS temperature collection reads only MSR `0x1A2` and `0x1B1` through the existing read-only PawnIO path. Before a real run, disclose these exact reads and obtain separate explicit user permission; approval of this plan does not authorize them. CPU readiness stays `Unavailable`. No commit or push.
- Before any real run, tell the user the UAC program path, CLI/Blender paths, arguments, inputs, cache/results/log locations, admin requirement and known outside writes; wait for permission for that run.

## Review Focus

- Unknown Blender 5.2.0 JSON/cache shape: preserve the first suite output and stop before suite two if it does not match the verified parser/cache contract.
- Mixed diagnostic text or malformed JSON: retain raw streams and reject; never scrape an arbitrary bracket from stdout.
- Thermal stop/cancel: terminate the contained job and confirm zero active processes before cleanup or any score.
- Workspace escape/reparse path: fail before download or process launch.
- Missing/duplicate scenes, wrong version/device, invalid score/timing, AC/DTS/EMI failure or nonzero exit: preserve partial evidence and omit final summaries.

---

### Task 1: Pinned runtime and contained process runner

**Files:** Create `BlenderOpenDataRuntime.cs`, `BlenderOpenDataProcess.cs`, and `BlenderOpenDataProcessTests.cs` under `.tools/main-measurement-2026-11-20/cpu-calibration/` and `tests/PerformanceTuner.Core.Tests/`; update the test `.csproj` links and test `Program.cs` registration.

**Interfaces:** `IBlenderOpenDataRuntime.EnsureLauncherAsync(string workspaceRoot, HttpClient client, CancellationToken token) -> Task<BlenderRuntime>` and `InspectInstalledBlender(string cacheRoot) -> BlenderArtifactIdentity?`. `BlenderRuntime` carries launcher path/version/SHA/cache root; `BlenderArtifactIdentity` carries Blender executable path/SHA. `BlenderProcessRequest(string ExecutablePath, IReadOnlyList<string> Arguments, string WorkingDirectory, string CacheRoot, string StandardOutputPath, string StandardErrorPath)`; `BlenderProcessResult(int ExitCode, string StandardOutput, string StandardError, int? ActiveProcessCount)`. `IBlenderBenchmarkProcess.Start(BlenderProcessRequest request) -> IBlenderBenchmarkSession`; the session exposes `Task<BlenderProcessResult> Completion`, `int? ActiveProcessCount`, `TerminateAsync(CancellationToken token)` and `Dispose()`.

- [x] **Step 1: Add failing runtime/process tests.** With fake HTTP/ZIP and fake Win32 APIs, verify the fixed official URL, workspace-only extraction/hash, rejection of archive/path escape, Job Object kill-on-close, `PROC_THREAD_ATTRIBUTE_JOB_LIST`, separate stdout/stderr, cancellation, no breakaway and zero active processes before completion.
- [x] **Step 2: Run the red build.** `.tools/build-environment/CompileOnly.ps1 -Project Tests`. Expected: missing runtime/process contracts fail compilation.
- [x] **Step 3: Implement runtime and process containment.** Download/extract only the official CLI 3.3.0 archive inside the workspace. Launch on Windows 10+ in a Job Object, redirect all four cache/temp variables, and use `TerminateJobObject` plus active-process polling on cancellation. Resolve/hash Blender under the redirected cache after it is installed; fail completion if unresolved.
- [x] **Step 4: Run the green build and focused tests.** Build Tests, then run filters `BlenderRuntimeStaysInsideWorkspaceAndUsesPinnedLauncherSource` and `BlenderProcessRunnerContainsAndTerminatesProcessTree`. Expected: both pass with fakes only.

### Task 2: Strict suite parser

**Files:** Create `BlenderOpenDataResultParser.cs` and `BlenderOpenDataResultParserTests.cs`; add the source link and test registration.

**Interfaces:** `BlenderSceneResult(string Scene, string BlenderVersion, string LauncherLabel, string DeviceType, string SceneChecksum, string SystemName, int SystemCpuThreads, int DeviceCpuThreads, double SamplesPerMinute, double TimeLimitSeconds, double TotalRenderTimeSeconds)`; `BlenderSuiteParseResult(IReadOnlyList<BlenderSceneResult> Scenes, double? TotalSamplesPerMinute, string? Error)`. `BlenderOpenDataResultParser.Parse(string stdout, IReadOnlyList<string> expectedScenes) -> BlenderSuiteParseResult`. Preserve stderr separately.

- [x] **Step 1: Add failing synthetic-fixture tests.** Use anonymized records based on the public VirtualClient 3.6.0 fixture. Check a top-level array, one row per expected scene, Blender 5.2.0, nonempty launcher label, CPU compute device, scene checksum/thread metadata, finite positive scores, `time_limit == 30` and positive render time. Do not reject a GPU listed only under `system_info`. Reject mixed stdout, malformed JSON, missing/duplicate/unexpected scenes, wrong version/device and invalid numbers.
- [x] **Step 2: Run the red build.** `.tools/build-environment/CompileOnly.ps1 -Project Tests`. Expected: the parser tests fail to compile until the parser exists.
- [x] **Step 3: Implement strict parsing.** Do not assume the older fixture proves the 5.2.0 schema. Reject output not matching the contract; compute totals only by summing three scene scores.
- [x] **Step 4: Run the green build and parser test.** Build Tests, then run `BlenderOpenDataParserValidatesAllThreeScenesAndOfficialScore`. Expected: valid synthetic data parses; invalid data has no score.

### Task 3: Seven-suite capture coordinator

**Files:** Create `BlenderOpenDataCapture.cs` and `BlenderOpenDataCaptureTests.cs`; add the source link and test registration.

**Interface:** `BlenderOpenDataCapture.ExecuteAsync(BlenderOpenDataCaptureTrace trace, DtsReader temperatureReader, TimeProvider time, Func<bool> onAc, Func<HardwareResult<EmiCpuPowerReader>> openPower, IBlenderBenchmarkProcess process, IBlenderOpenDataRuntime runtime, string confirmedProfile, string resultDirectory, CancellationToken token) -> Task`.

- [x] **Step 1: Add failing fake-clock/process/sensor tests.** Assert four warm-up then three scoring suites, each with the exact fixed command/scenes; per-scene scoring means/ranges and suite totals use scoring runs only. Exercise 85°C, stale/failed DTS, AC loss, EMI open/read/close errors, DTS close error, nonzero exit, cancel, invalid first JSON and active child processes; each leaves partial evidence but no final score.
- [x] **Step 2: Run the red build.** `.tools/build-environment/CompileOnly.ps1 -Project Tests`. Expected: missing coordinator fails compilation.
- [x] **Step 3: Implement the coordinator.** Check DTS/AC every 100 ms while the process runs; bracket each whole suite with an EMI window and record its separate boundaries. Stop at first error. Only emit per-scene/suite summaries after all seven runs, DTS/EMI cleanup and zero-child checks succeed; do not call `CpuSustainedMeasurement`.
- [x] **Step 4: Run the green build and capture test.** The integrated offline suite ran `BlenderCaptureRunsFourWarmupAndThreeScoringSuites` and the fake stop/error cases successfully.

### Task 4: Exact entry, evidence and documentation

**Files:** Create `BlenderOpenDataCaptureEntry.cs`, `BlenderOpenDataCaptureLog.cs`, and `BlenderOpenDataEntryTests.cs`; update calibration `Program.cs`, test `.csproj`, and calibration `README.md`, root `README.md`/`AGENTS.md`, and CPU readiness document.

**Interface/output:** Accept only `--capture-blender-cpu-reference --confirmed-profile <operator-label>`. Invalid/extra arguments return 2 before side effects. Each unique result folder contains a JSON manifest, unchanged stdout/stderr per attempted suite, and a text log with per-file SHA-256. Incomplete runs have no final summary.

- [x] **Step 1: Add failing entry tests.** Check exact arguments/no side effects, unique output folders, partial-output retention, path/reparse rejection, profile metadata and that existing sustained/short routes and schemas stay unchanged.
- [x] **Step 2: Run the red build.** `.tools/build-environment/CompileOnly.ps1 -Project Tests`. Missing entry/log source files failed compilation as expected.
- [x] **Step 3: Implement CLI routing and evidence.** Use exclusive creation under `blender-open-data/results/`. Write manifest/log after cleanup, including timestamps, tool/file identities, scene scores, telemetry, exit status, file sizes/hashes and the official 5.2.0 query URL for manual comparison. Do not scrape public data or upload local data.
- [x] **Step 4: Run focused and full offline checks.** The entry and existing route regression checks, as well as the final full offline suite, passed. `CpuCalibration` and Tests Release builds had 0 warnings/errors; outputs stayed in the workspace.
- [ ] **Step 5: Gate the later authorized runtime run.** If CLI help/version can confirm 5.2.0 availability without rendering, use it. The first normal warm-up is the schema gate: keep raw output and stop before suite two if its schema or cache paths differ. Do not infer 5.2.0 from older samples or run a separate validation load. If outside-workspace writes are required, stop and report before rendering. Update the plan/status docs with verified implementation facts only.

### Review follow-up: evidence-state fix and temperature summaries (offline only)

- [x] Add a regression test for manifest creation/write failure. A failed evidence write must not leave a text log that reports `capture_completed`; it must clear the summary and preserve a failed/incomplete result.
- [x] Add per-suite mean and maximum DTS temperature summaries based only on successful readings with a temperature value. Include them in the JSON manifest and readable capture log, while retaining the original readings.
- [x] Update the design, plan, calibration README, root README/AGENTS and CPU readiness record to state that DTS collection reads MSR `0x1A2` and `0x1B1` read-only. A real run remains blocked until the user receives a pre-run disclosure and separately authorizes those reads. No hardware run, Blender download, or Blender process is part of this follow-up.
- [x] Run focused tests and the full offline suite/builds with output directed to the workspace. Do not commit or push.

## Spec Coverage Self-Check

- Fixed versions, scenes, seven suites, scene-sum scoring and per-scene repetition: Tasks 2–3.
- Tool/system identity, raw output, timing, package power, DTS, profile, workspace and process-tree boundaries: Tasks 1, 3–4.
- No upload, product integration, score conversion, pass threshold or control writes: Global Constraints and Task 4.
- Unknown 5.2.0 output/cache behavior: Review Focus and Task 4, Step 5.

## Source References

- [Blender score definition](https://opendata.blender.org/about/) · [CLI 3.3.0 official archive](https://download.blender.org/release/BlenderBenchmark2.0/launcher/benchmark-launcher-cli-3.3.0-windows.zip) · [5.2.0 public query](https://opendata.blender.org/benchmarks/query/?blender_version=5.2.0&group_by=device_name)
- [HOBL CLI example](https://github.com/microsoft/HOBL/blob/6c88a4eae1078e2b027a087ea16cddf4f1a7f05f/scenarios/windows/blender_benchmark/code_10V9XFL.py) and [mixed-output extractor](https://github.com/microsoft/HOBL/blob/6c88a4eae1078e2b027a087ea16cddf4f1a7f/scenarios/windows/blender_benchmark/code_10WJE37.py): Blender 5.1.1 examples, not proof of 5.2.0 output.
- [VirtualClient CPU fixture](https://github.com/microsoft/VirtualClient/blob/d07b49e488490ccdca2b389aca5abd0212070ba5/src/VirtualClient/VirtualClient.Actions.UnitTests/Examples/BlenderBenchmark/MonsterCPU.json): Blender 3.6.0 sample, used only for synthetic tests.
- Microsoft Learn: [Job Objects](https://learn.microsoft.com/en-us/windows/win32/procthread/job-objects) and [`PROC_THREAD_ATTRIBUTE_JOB_LIST`](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-updateprocthreadattribute#proc_thread_attribute_job_list).

## Execution Handoff

2026-11-25 preparation update: the user separately authorized one ordinary-permission PowerShell download/extraction/static-inspection batch. The official CLI 3.3.0 archive and its two files are now stored under [blender-open-data](../../../.tools/main-measurement-2026-11-20/cpu-calibration/blender-open-data/README.md), with source, size, SHA-256 and stage records. The launcher was not executed and its publisher signature was not verified. No Blender version or scene was downloaded; the included 2.81a README example does not establish 5.2.0 availability. The proposed CLI help/list/download batch still needs authorization; it is separate from Task 4 Step 5 and does not authorize rendering or hardware reads.

Tasks 1–4's offline steps and both review-fix rounds are implemented. The final independent scoped re-review confirmed the known redirected Blender-version cache chain is rejected before launcher initialization/download or any child start, and the manifest records the exact pinned launcher download URL; it found no new issue. Fresh `CpuCalibration` and `Tests` Release builds both passed with 0 warnings/errors, and the full offline suite passed **414/414**, including 38 Blender tests. See the [final verification record](../../../.tools/build-environment/logs/blender-cpu-reference-2026-11-25/controller-final-delivery/verification.json), the [fix report](../../../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/final-review-fix-report.md), and the [scoped re-review package](../../../.superpowers/sdd/2026-11-25-blender-cpu-reference-benchmark/final-fix-scoped-re-review-package.txt).

Task 4, Step 5 remains open and requires a separately authorized real run. The executable entry, pinned CLI runtime behavior, Blender/scene cache, actual Windows Job Object behavior, and Blender 5.2.0 JSON/cache layout remain unverified on this host. Before that run, disclose the UAC program path, CLI/Blender path and arguments, scene inputs, cache/results/log destinations, administrator requirement, known outside-workspace writes and the read-only MSR `0x1A2`/`0x1B1` accesses; design or offline-plan approval alone is not run permission. CPU readiness remains `Unavailable`.
