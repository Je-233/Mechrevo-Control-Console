# CPU Sustained Measurement Implementation Plan

> **For agentic workers:** Use the project's existing in-session implementation workflow. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a pure offline evaluator for sustained CPU measurement windows that rejects unstable, unsafe, incomplete, or misaligned evidence.

**Architecture:** Add immutable window/result types and one pure evaluator in `PerformanceTuner.Core`. Keep it disconnected from the short diagnostic and production runner; verify it through the existing dependency-free console test project with synthetic windows.

**Tech Stack:** C# / .NET 10; existing console test harness; no new dependencies.

**Spec:** `docs/superpowers/specs/2026-11-25-cpu-sustained-measurement-design.md`

## Global Constraints

- Use 30-second contiguous windows on one monotonic timestamp clock.
- Require 4–10 warm-up windows; the last 3 must meet the specified package-power and mean-temperature stability ranges.
- Require exactly 3 contiguous 30-second scoring windows; score and power spreads must be within 5% (power also allows a 2 W floor), and mean-temperature spread within 2°C.
- A maximum recorded temperature of 85°C or higher returns a safety-stop result without a score.
- Do not connect the evaluator to hardware, the existing short-load UI, production runner, or recommendation eligibility.
- Preserve the strict APERF/MPERF contract and leave `ActualAverageClockMHz` behavior unchanged.
- Keep all reads/writes inside the workspace; do not run host hardware tests; do not commit or push.

## Review Focus

- Missing, invalid, reversed, noncontiguous, or wrong-duration windows return an incomplete result rather than a partial aggregate.
- A high temperature in any warm-up or scoring window returns safety stop before any summary is published.
- Fewer than 120 seconds of warm-up cannot pass, even when the shorter series looks stable.
- The final three warm-up windows must be stable; earlier stable-looking data cannot hide later drift.
- Scoring-window score and power stability are calculated from the three windows, while the aggregate score uses total work divided by total measured duration and power is duration-weighted.

---

### Task 1: Add the sustained-window evaluator using TDD

**Files:**
- Create: `src/PerformanceTuner.Core/CpuSustainedMeasurement.cs`
- Create: `tests/PerformanceTuner.Core.Tests/CpuSustainedMeasurementTests.cs`
- Modify: `tests/PerformanceTuner.Core.Tests/Program.cs`

**Interfaces:**
- Input window: `CpuSustainedWindow(long StartTimestamp, long EndTimestamp, long CompletedWorkUnits, double AveragePackagePowerW, double MeanTemperatureCelsius, double MaximumTemperatureCelsius)`.
- Evaluator: `CpuSustainedMeasurement.Assess(IReadOnlyList<CpuSustainedWindow> warmupWindows, IReadOnlyList<CpuSustainedWindow> scoringWindows, long timestampFrequency)`.
- Result: status `Stable`, `Incomplete`, `Unstable`, or `SafetyStop`; reason; nullable aggregate work units per second, duration-weighted package power, and maximum temperature.

- [x] **Step 1: Add failing tests** for stable 120-second warm-up plus three scoring windows, aggregate values, insufficient/overlong warm-up, temperature/power drift, score/power repeatability, the 85°C stop, malformed timing, and invalid numeric inputs. Register the test cases in `Program.cs`.
- [x] **Step 2: Run the focused test command** and verify the expected compile failure for the missing API:

  Run: `.tools/dotnet/dotnet.exe run --project tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj -- --filter AggregatesStableSustainedWindows`

- [x] **Step 3: Implement the minimum pure evaluator** to satisfy the tests, using the exact constants and rules from the spec. Do not add live sampling, configuration options, interpolation, or frequency calculations.
- [x] **Step 4: Run each focused evaluator case** by exact registered test name and verify the expected results using synthetic data only.
- [x] **Step 5: Run the full offline test project** and build it with zero errors and warnings.

### Task 2: Synchronize status documentation

**Files:**
- Modify: `docs/cpu-first-measurement-readiness-2026-11-22.md`
- Modify: `.tools/main-measurement-2026-11-20/cpu-calibration/README.md`
- Modify: `README.md`
- Modify: `AGENTS.md`

- [x] **Step 1: Record the provisional stability policy** and clearly distinguish the offline evaluator from a live sustained CPU test.
- [x] **Step 2: State that the existing 1-second diagnostic is unchanged**, the evaluator is not connected to production, hardware calibration is still missing, and CPU scanning remains unavailable.
- [x] **Step 3: Check that the four status documents agree and that all new spec/plan links resolve.**

No hardware probe, product UI launch, product build, commit, or push is part of this plan.
