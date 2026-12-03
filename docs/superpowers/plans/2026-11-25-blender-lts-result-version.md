# Blender LTS Result Version Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. No commits.

**Goal:** Accept the actual fixed Blender package result without rejecting its official LTS suffix.
**Architecture:** Keep the existing parser boundary and result types. Accept only exact version strings 5.2.0 and 5.2.0 LTS; preserve the input string. Use the saved real JSON as an offline fixture.
**Tech Stack:** C#/.NET 10, workspace-local dotnet, Node orchestration.
**Spec:** This small bugfix uses the already approved docs/superpowers/specs/2026-11-25-blender-cpu-reference-benchmark-design.md; the exact version spelling is resolved by the recorded official output.

## Global Constraints

- Write only inside this workspace; no commit/push, no external shell or outside-workspace executable.
- Do not run Blender, launcher, hardware collectors, CPU workload, UAC, network, services, EC/MSR/PL operations, or change profiles.
- Keep old results, binaries, manifests, logs and one-shot authorization markers unchanged. This run remains capture_incomplete with summary=null.
- Preserve fixed CLI/Blender/scenes, four warmup plus three scoring suites, all temperature/power/process/evidence rules and product Unavailable state.
- No generic version normalization, prefix matching, alternate-version fallback or unrelated parser change.
- Only the workspace .tools/dotnet/dotnet.exe may run for offline builds/tests, via Node child_process shell:false with build-environment.json overrides and telemetry opt-out. Use --no-restore and new output directories below this task log root.

## Review Focus

- Actual three-scene JSON accepts LTS and preserves raw version, scene order, CPU metadata and exact numeric scores.
- Bare 5.2.0 remains compatible with existing tests.
- Other releases and near-match suffixes remain rejected.
- Fixture is self-contained and bytes match the preserved raw JSON; tests never call real hardware or Blender.
- Original evidence and all unrelated gates remain unchanged.

### Task 1: Accept the fixed LTS version and replay the recorded result offline

**Files:** Modify .tools/main-measurement-2026-11-20/cpu-calibration/BlenderOpenDataResultParser.cs; tests/PerformanceTuner.Core.Tests/BlenderOpenDataResultParserTests.cs; tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj. Add tests/PerformanceTuner.Core.Tests/Fixtures/BlenderOpenData/5.2.0-lts-cpu-warmup.json and README.md (provenance; warmup only, never a final score).
**Interface:** BlenderOpenDataResultParser.Parse(string stdout, IReadOnlyList<string> expectedScenes) and its records remain unchanged.
**Evidence input:** .tools/blender/results/blender-cpu-reference-2ac1527bae5a4fca85967db493a8e012/suites/warmup/01/stdout.json.

- [ ] Copy raw JSON unchanged as an explicitly named embedded resource and add one fixture replay test. Assert three ordered scenes monster/junkshop/classroom; BlenderVersion 5.2.0 LTS; launcher 3.3.0; Windows; CPU; 12 system/device threads; scores 20.201464306201064, 17.556845897028513, 10.818353444802641 and their sum; time limits 30 and finite positive render durations. Test does not depend on the historical result directory at runtime.
- [ ] Expand the existing wrong-version rejection test with 5.2.1 LTS, 5.2.0-beta, 5.2.0 LTS extra, 5.2.0LTS, and leading/trailing whitespace. Existing non-LTS fixture stays valid.
- [ ] Build Tests Release with existing production parser and run the new test alone: must fail because the real LTS version is rejected. Record expected error; build/setup failures do not count as RED.
- [ ] Change only the existing version comparison to accept exact 5.2.0 or 5.2.0 LTS; preserve raw version. No helper or normalization.
- [ ] Build final Tests/CpuCalibration Release into new task directories. Run the focused parser tests and full offline suite once. Save commands, exit codes, stdout/stderr, source/fixture/artifact hashes and concise task report.
- [ ] Controller checks reports, generates baseline/current review package, obtains independent task and final reviews, synchronizes root README/AGENTS and directory/readiness docs. No extra real run.

## Execution decision

The user explicitly opted out of repeated questions for small tasks and approved the existing benchmark objective. This is its minimal compatibility bugfix. Keep the existing codex/offline-foundation branch. Node file snapshots replace external git/bash and commits. No new host authorization is inferred.
