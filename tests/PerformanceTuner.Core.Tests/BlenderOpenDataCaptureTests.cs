using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.Core.Tests;

internal enum GamingScoreFault { None, MissingMarker, MissingCounterRead, PreviousRoundTiming, LateCounterRead }

internal static partial class BlenderOpenDataCaptureTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(BlenderPriorityScopesFullGaming), () => BlenderPriorityScopesFullGaming().GetAwaiter().GetResult()),
        (nameof(BlenderPriorityEntryKeepsIdentityOnCancel), BlenderPriorityEntryKeepsIdentityOnCancel),
#if !GCU_PRIORITY_CONTROL
        (nameof(BlenderPriorityRestoresOnCancelAndError), () => BlenderPriorityRestoresOnCancelAndError().GetAwaiter().GetResult()),
        (nameof(BlenderPriorityKeepsSafetyLimits), () => BlenderPriorityKeepsSafetyLimits().GetAwaiter().GetResult()),
        (nameof(BlenderPriorityReportsChangeFailures), () => BlenderPriorityReportsChangeFailures().GetAwaiter().GetResult()),
#endif
        (nameof(BlenderGaming75ContinuesRecordedWarmupPrefix), () => BlenderGaming75ContinuesRecordedWarmupPrefix().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75KeepsStartingTemperatureBoundary), () => BlenderGaming75KeepsStartingTemperatureBoundary().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75StopsAt95InAllThreeChecks), () => BlenderGaming75StopsAt95InAllThreeChecks().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75Sustained90StopsAtTenSeconds), () => BlenderGaming75Sustained90StopsAtTenSeconds().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75Reading89ResetsSustainedTimer), () => BlenderGaming75Reading89ResetsSustainedTimer().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75KeepsTimerAcrossSceneAndRenderBoundaries), () => BlenderGaming75KeepsTimerAcrossSceneAndRenderBoundaries().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75DoesNotCombineUnobservedSuiteGap), () => BlenderGaming75DoesNotCombineUnobservedSuiteGap().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75StartsTimerBeforeLaterSuiteLaunch), () => BlenderGaming75StartsTimerBeforeLaterSuiteLaunch().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75SafetyFailuresTakePriority), () => BlenderGaming75SafetyFailuresTakePriority().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75InstantStopKeepsObservedDuration), () => BlenderGaming75InstantStopKeepsObservedDuration().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75PreservesCleanupFailure), () => BlenderGaming75PreservesCleanupFailure().GetAwaiter().GetResult()),
        (nameof(BlenderGaming75CancellationDuringReadTakesPriority), () => BlenderGaming75CancellationDuringReadTakesPriority().GetAwaiter().GetResult()),
        (nameof(BlenderLegacyEntrypointsKeep85DespiteGamingLabels), () => BlenderLegacyEntrypointsKeep85DespiteGamingLabels().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticCompletesFixedSequence), () => BlenderMonsterRepeatDiagnosticCompletesFixedSequence().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticCancellationKeepsCompletedWarmup), () => BlenderMonsterRepeatDiagnosticCancellationKeepsCompletedWarmup().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticSafetyRejectionStopsSequence), () => BlenderMonsterRepeatDiagnosticSafetyRejectionStopsSequence().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticOfficeIntervalBoundary), () => BlenderMonsterRepeatDiagnosticOfficeIntervalBoundary().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticRejectsStaleTemperature), () => BlenderMonsterRepeatDiagnosticRejectsStaleTemperature().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticCloseFailureCannotComplete), () => BlenderMonsterRepeatDiagnosticCloseFailureCannotComplete().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticCleanupCancellationCannotComplete), () => BlenderMonsterRepeatDiagnosticCleanupCancellationCannotComplete().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticInvalidResultStopsSequence), () => BlenderMonsterRepeatDiagnosticInvalidResultStopsSequence().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticRejectsChecksumChange), () => BlenderMonsterRepeatDiagnosticRejectsChecksumChange().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticDoesNotRelaxLegacySceneRules), () => BlenderMonsterRepeatDiagnosticDoesNotRelaxLegacySceneRules().GetAwaiter().GetResult()),
        (nameof(BlenderMonsterRepeatDiagnosticPrivateEntriesKeepReflectionContract), BlenderMonsterRepeatDiagnosticPrivateEntriesKeepReflectionContract),
        (nameof(BlenderCaptureShortScenesArePreparedBeforeHardware), () => BlenderCaptureShortScenesArePreparedBeforeHardware().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureShortScenesRejectBeforeHardware), () => BlenderCaptureShortScenesRejectBeforeHardware().GetAwaiter().GetResult()),
        (nameof(BlenderSingleSuiteDiagnosticCompletesOnlyOneSuite), () => BlenderSingleSuiteDiagnosticCompletesOnlyOneSuite().GetAwaiter().GetResult()),
        (nameof(BlenderSingleSuiteDiagnosticCancellationKeepsPartialEvidence), () => BlenderSingleSuiteDiagnosticCancellationKeepsPartialEvidence().GetAwaiter().GetResult()),
        (nameof(BlenderSingleSuiteDiagnosticSafetyRejectionCannotComplete), () => BlenderSingleSuiteDiagnosticSafetyRejectionCannotComplete().GetAwaiter().GetResult()),
        (nameof(BlenderSingleSuiteDiagnosticCloseFailureCannotComplete), () => BlenderSingleSuiteDiagnosticCloseFailureCannotComplete().GetAwaiter().GetResult()),
        (nameof(BlenderSingleSuiteDiagnosticCleanupCancellationCannotComplete), () => BlenderSingleSuiteDiagnosticCleanupCancellationCannotComplete().GetAwaiter().GetResult()),
        (nameof(BlenderSingleSuiteDiagnosticInvalidResultCannotComplete), () => BlenderSingleSuiteDiagnosticInvalidResultCannotComplete().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureShortScriptIsPreparedBeforeHardwareAndRecorded), () => BlenderCaptureShortScriptIsPreparedBeforeHardwareAndRecorded().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureShortScriptRejectsInvalidCacheBeforeHardware), () => BlenderCaptureShortScriptRejectsInvalidCacheBeforeHardware().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureShortScriptIsNotMovedAfterPreparationFailure), () => BlenderCaptureShortScriptIsNotMovedAfterPreparationFailure().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRetainsSignaledWaitBeforeStopping), () => BlenderCaptureRetainsSignaledWaitBeforeStopping().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureLeavesSkippedWaitCallAbsent), () => BlenderCaptureLeavesSkippedWaitCallAbsent().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureLeavesCancelledBeforeCallAbsent), () => BlenderCaptureLeavesCancelledBeforeCallAbsent().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRecordsWorkerIdentityInEvidence), () => BlenderCaptureRecordsWorkerIdentityInEvidence().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRecordsExactFractionalWaitArgument), () => BlenderCaptureRecordsExactFractionalWaitArgument().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRetainsActualWaitReturnAfterCancellation), () => BlenderCaptureRetainsActualWaitReturnAfterCancellation().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRetainsActualWaitException), () => BlenderCaptureRetainsActualWaitException().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureHonorsCancellationAfterProcessCompletion), () => BlenderCaptureHonorsCancellationAfterProcessCompletion().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureCountsPostLaunchWorkInFirstDeadline), () => BlenderCaptureCountsPostLaunchWorkInFirstDeadline().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRetainsDeadlineReachedDuringRead), () => BlenderCaptureRetainsDeadlineReachedDuringRead().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureCoalescesSeveralMissedDeadlinesBeforeSafetyStop), () => BlenderCaptureCoalescesSeveralMissedDeadlinesBeforeSafetyStop().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureCancelsBeforeAnyWorkerStarts), () => BlenderCaptureCancelsBeforeAnyWorkerStarts().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureCancelsWhileSynchronousWaitIsBlocked), () => BlenderCaptureCancelsWhileSynchronousWaitIsBlocked().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureWaitsForInFlightReadBeforeClosingReaders), () => BlenderCaptureWaitsForInFlightReadBeforeClosingReaders().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureIssuesKillOnWorkerBeforeDrainAndOuterClose), () => BlenderCaptureIssuesKillOnWorkerBeforeDrainAndOuterClose().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRetainsWorkerFailureAndCleanupErrors), () => BlenderCaptureRetainsWorkerFailureAndCleanupErrors().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureKeepsSuiteOnDedicatedThreadUntilCleanup), () => BlenderCaptureKeepsSuiteOnDedicatedThreadUntilCleanup().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRecordsSafetyTimingInEvidence), () => BlenderCaptureRecordsSafetyTimingInEvidence().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRetainsDelayedWaitFailureInEvidence), () => BlenderCaptureRetainsDelayedWaitFailureInEvidence().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureAllowsExactly100MsIncludingReadCosts), () => BlenderCaptureAllowsExactly100MsIncludingReadCosts().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejects101MsWithFastTemperatureReads), () => BlenderCaptureRejects101MsWithFastTemperatureReads().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureOfficeAllows104MsInterval), () => BlenderCaptureOfficeAllows104MsInterval().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureOfficeAllows125MsIncludingReadCosts), () => BlenderCaptureOfficeAllows125MsIncludingReadCosts().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureOfficeRejects126MsIncludingReadCosts), () => BlenderCaptureOfficeRejects126MsIncludingReadCosts().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureOtherProfilesKeep100MsBoundary), () => BlenderCaptureOtherProfilesKeep100MsBoundary().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureOfficeAllowsStartingTemperature80), () => BlenderCaptureOfficeAllowsStartingTemperature80().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureLeavesUnreadSafetyStagesNull), () => BlenderCaptureLeavesUnreadSafetyStagesNull().GetAwaiter().GetResult()),
        (nameof(BlenderCapturePreservesNestedLauncherFailureInEvidence), () => BlenderCapturePreservesNestedLauncherFailureInEvidence().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRunsFourWarmupAndThreeScoringSuites), () => BlenderCaptureRunsFourWarmupAndThreeScoringSuites().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsMismatchedLauncherCacheBeforeProcess), () => BlenderCaptureRejectsMismatchedLauncherCacheBeforeProcess().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureUsesPinnedCommandsAndSceneOrder), () => BlenderCaptureUsesPinnedCommandsAndSceneOrder().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsForeignBlenderPathBeforeBenchmark), () => BlenderCaptureRejectsForeignBlenderPathBeforeBenchmark().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsMismatchedBlenderIdentityBeforeBenchmark), () => BlenderCaptureRejectsMismatchedBlenderIdentityBeforeBenchmark().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsShortCopyReparseBeforeLauncherOrProcess), () => BlenderCaptureRejectsShortCopyReparseBeforeLauncherOrProcess().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureStopsWhenShortCopyChangesDuringSuite), () => BlenderCaptureStopsWhenShortCopyChangesDuringSuite().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureStopsWhenSceneChecksumsChange), () => BlenderCaptureStopsWhenSceneChecksumsChange().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureSummarizesScoringRunsOnly), () => BlenderCaptureSummarizesScoringRunsOnly().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsStartingTemperatureAbove80), () => BlenderCaptureRejectsStartingTemperatureAbove80().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsUnexpectedDtsTarget), () => BlenderCaptureRejectsUnexpectedDtsTarget().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureStopsAt85AndTerminatesTheJob), () => BlenderCaptureStopsAt85AndTerminatesTheJob().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsStaleTemperature), () => BlenderCaptureRejectsStaleTemperature().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsFailedTemperatureRead), () => BlenderCaptureRejectsFailedTemperatureRead().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureStopsWhenAcPowerIsLost), () => BlenderCaptureStopsWhenAcPowerIsLost().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsRedirectedLocalAppDataReparseBeforeLauncherOrProcess), () => BlenderCaptureRejectsRedirectedLocalAppDataReparseBeforeLauncherOrProcess().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsResultsInShortCacheBeforePreparation), () => BlenderCaptureRejectsResultsInShortCacheBeforePreparation().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsEmiInitializationFailure), () => BlenderCaptureRejectsEmiInitializationFailure().GetAwaiter().GetResult()),
        (nameof(BlenderCapturePreservesEmiReadFailure), () => BlenderCapturePreservesEmiReadFailure().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureTerminatesAfterEmiEndFailure), () => BlenderCaptureTerminatesAfterEmiEndFailure().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureWithholdsSummaryAfterEmiCloseFailure), () => BlenderCaptureWithholdsSummaryAfterEmiCloseFailure().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureWithholdsSummaryAfterDtsCloseFailure), () => BlenderCaptureWithholdsSummaryAfterDtsCloseFailure().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureRejectsNonzeroProcessExit), () => BlenderCaptureRejectsNonzeroProcessExit().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureCancelsAndTerminatesTheJob), () => BlenderCaptureCancelsAndTerminatesTheJob().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureStopsAfterInvalidFirstJson), () => BlenderCaptureStopsAfterInvalidFirstJson().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureStopsWhenBlenderCannotBeResolved), () => BlenderCaptureStopsWhenBlenderCannotBeResolved().GetAwaiter().GetResult()),
        (nameof(BlenderCaptureDoesNotPublishWhenChildrenRemainActive), () => BlenderCaptureDoesNotPublishWhenChildrenRemainActive().GetAwaiter().GetResult())
    ];


    private static async Task BlenderGaming75ContinuesRecordedWarmupPrefix()
    {
        using var run = new TestRun { Gaming75 = true, ConfirmedProfile = "游戏" };
        int[] temperatures = [77, 78, 74, 73, 74, 77, 80, 81, 77, 80, 86];
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.TemperatureAtRead = index => index <= temperatures.Length ? temperatures[index - 1] : 65;
        run.Clock.OnDelay = () =>
        {
            if (run.Pawn.PackageReadCount >= 10) run.Process.Sessions[^1].Complete();
        };
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.Equal(7, trace.Suites.Count);
        TestAssert.True(trace.Suites[0].TemperatureChecks.Select(r => r.TemperatureCelsius).SequenceEqual(temperatures.Select(t => (int?)t)));
        TestAssert.Equal(86, trace.Suites[0].MaximumTemperatureCelsius);
        TestAssert.True(trace.Suites.All(s => s.ThermalStop is null && s.Scenes.Count == 3));
        TestAssert.Equal(4, trace.Suites.Count(s => s.Phase == "warmup"));
        TestAssert.Equal(3, trace.Suites.Count(s => s.Phase == "scoring"));
        TestAssert.Equal(90d, trace.Summary!.SuiteTotals.MeanSamplesPerMinute);
        TestAssert.Equal(new BlenderThermalPolicy("gaming75-sustained-v1", 80, 95, 90, 10000, "per-suite-observed"), trace.ThermalPolicy);
    }

    private static async Task BlenderGaming75KeepsStartingTemperatureBoundary()
    {
        foreach (int temperature in new[] { 80, 81 })
        {
            using var run = new TestRun { Gaming75 = true };
            run.Pawn.TemperatureAtRead = index => index == 1 ? temperature : 65;
            var trace = await run.ExecuteAsync();
            TestAssert.Equal(temperature == 80 ? "capture_completed" : "capture_incomplete", trace.Status);
            if (temperature == 80) TestAssert.True(trace.Suites.All(s => s.ThermalStop is null));
            else
            {
                var suite = trace.Suites.Single();
                TestAssert.Equal("starting", suite.ThermalStop?.Kind);
                TestAssert.Equal(80, suite.ThermalStop!.ThresholdCelsius);
                TestAssert.Equal(81, suite.ThermalStop.TemperatureCelsius);
                TestAssert.True(suite.ThermalStop.ObservedDurationMilliseconds is null && suite.ThermalStop.SustainedSinceTimestamp is null);
                TestAssert.Equal(2, run.Process.Requests.Count);
            }
            TestAssert.Equal(1, run.Pawn.CloseCount);
            TestAssert.Equal(1, run.EmiDevice.DisposeCount);
        }
    }

    private static async Task BlenderGaming75StopsAt95InAllThreeChecks()
    {
        foreach (var (suiteNumber, check) in new[] { (1, 2), (1, 3), (2, 1), (2, 2), (2, 3), (5, 1), (5, 2), (5, 3) })
        {
            using var run = new TestRun { Gaming75 = true };
            run.Pawn.TemperatureAtRead = _ =>
            {
                var suite = run.Trace!.Suites[^1];
                if (run.Trace.Suites.Count != suiteNumber) return 65;
                int nextCheck = suite.TemperatureChecks.Count + 1;
                return nextCheck == check ? 95 : nextCheck == 1 && suiteNumber == 1 ? 65 : 94;
            };
            var trace = await run.ExecuteAsync();
            AssertIncomplete(trace, run, suiteNumber);
            var stopped = trace.Suites[^1];
            TestAssert.Equal(suiteNumber <= 4 ? "warmup" : "scoring", stopped.Phase);
            TestAssert.Equal(check, stopped.TemperatureChecks.Count);
            TestAssert.Equal("instant", stopped.ThermalStop?.Kind);
            TestAssert.Equal(95, stopped.ThermalStop!.TemperatureCelsius);
            TestAssert.Equal(95, stopped.ThermalStop.ThresholdCelsius);
            TestAssert.Equal(stopped.TemperatureChecks[^1].Call!.BeforeTimestamp, stopped.ThermalStop.SampleTimestamp);
            TestAssert.Equal(stopped.SafetyCheckTimings[^1].DecisionTimestamp, stopped.ThermalStop.DecisionTimestamp);
            TestAssert.Equal(2 + suiteNumber - (check == 1 ? 1 : 0), run.Process.Requests.Count);
            if (check != 1) TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
            TestAssert.True(trace.Summary is null);
        }
    }

    private static async Task BlenderGaming75Sustained90StopsAtTenSeconds()
    {
        using var run = new TestRun { Gaming75 = true };
        run.Clock.TimestampUnitsPerMillisecond = 1000;
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.AdvanceOnRead = _ => 0;
        long firstHigh = 0;
        bool saw9999 = false;
        run.Pawn.TemperatureAtRead = index =>
        {
            if (index == 2) firstHigh = run.Clock.Milliseconds;
            return index == 1 ? 80 : 90;
        };
        run.Wait = (_, _) =>
        {
            long elapsed = run.Clock.Milliseconds - firstHigh;
            if (elapsed >= 10000) throw new InvalidOperationException("Sustained protection missed its deadline.");
            if (elapsed == 9999)
            {
                saw9999 = true;
                TestAssert.True(run.Trace!.Suites.Single().ThermalStop is null);
                TestAssert.Equal(0, run.Process.Sessions[^1].TerminateCount);
            }
            run.Clock.Advance((int)Math.Min(50, (elapsed < 9999 ? 9999 : 10000) - elapsed));
            return false;
        };
        var trace = await run.ExecuteAsync();
        AssertIncomplete(trace, run, 1);
        var stop = trace.Suites.Single().ThermalStop;
        TestAssert.True(saw9999);
        TestAssert.Equal("sustained", stop?.Kind);
        TestAssert.Equal(90, stop!.ThresholdCelsius);
        TestAssert.Equal(10000d, stop.ObservedDurationMilliseconds);
        TestAssert.Equal(firstHigh * 1000, stop.SustainedSinceTimestamp);
        TestAssert.Equal((firstHigh + 10000) * 1000, stop.SampleTimestamp);
        TestAssert.Equal(stop.SampleTimestamp, stop.DecisionTimestamp);
        TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
    }

    private static async Task BlenderGaming75Reading89ResetsSustainedTimer()
    {
        using var run = new TestRun { Gaming75 = true };
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.AdvanceOnRead = _ => 0;
        long firstHigh = 0;
        run.Pawn.TemperatureAtRead = index =>
        {
            if (index == 1) return 65;
            if (index == 2) firstHigh = run.Clock.Milliseconds;
            return run.Clock.Milliseconds - firstHigh == 6000 ? 89 : 90;
        };
        run.Wait = (_, _) =>
        {
            run.Clock.Advance(50);
            if (run.Clock.Milliseconds - firstHigh > 16100) throw new InvalidOperationException("Reset timer never stopped.");
            return false;
        };
        var trace = await run.ExecuteAsync();
        var suite = trace.Suites.Single();
        TestAssert.Equal("sustained", suite.ThermalStop?.Kind);
        TestAssert.Equal(firstHigh + 6050, suite.ThermalStop!.SustainedSinceTimestamp);
        TestAssert.Equal(firstHigh + 16050, suite.ThermalStop.SampleTimestamp);
        TestAssert.Equal(10000d, suite.ThermalStop.ObservedDurationMilliseconds);
        TestAssert.True(suite.TemperatureChecks.Any(r => r.TemperatureCelsius == 89));
        TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
    }

    private static async Task BlenderGaming75KeepsTimerAcrossSceneAndRenderBoundaries()
    {
        using var run = new TestRun { Gaming75 = true };
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.AdvanceOnRead = _ => 0;
        long firstHigh = 0;
        run.Pawn.TemperatureAtRead = index =>
        {
            if (index == 2) firstHigh = run.Clock.Milliseconds;
            return index == 1 ? 65 : 90;
        };
        run.Wait = (_, _) =>
        {
            run.Clock.Advance(50);
            var suite = run.Trace!.Suites.Single();
            if (suite.RenderWindows is null)
                suite.RenderWindows = [new() { Scene = "monster", SceneCacheKey = "a", ScenePath = "monster.blend",
                    StartedTimestamp = firstHigh, Status = "incomplete" }];
            if (run.Clock.Milliseconds - firstHigh == 6000)
            {
                suite.RenderWindows[0].EndedTimestamp = run.Clock.GetTimestamp();
                suite.RenderWindows[0].Status = "complete";
                suite.RenderWindows.Add(new() { Scene = "junkshop", SceneCacheKey = "b", ScenePath = "junkshop.blend",
                    StartedTimestamp = run.Clock.GetTimestamp(), Status = "incomplete" });
            }
            if (run.Clock.Milliseconds - firstHigh > 10000) throw new InvalidOperationException("Scene boundary reset sustained timer.");
            return false;
        };
        var trace = await run.ExecuteAsync();
        var suite = trace.Suites.Single();
        TestAssert.Equal("sustained", suite.ThermalStop?.Kind);
        TestAssert.True(suite.RenderWindows is { Count: 2 });
        TestAssert.Equal(2, suite.RenderWindows!.Count);
        TestAssert.Equal(6000L, suite.RenderWindows[0].EndedTimestamp - suite.RenderWindows[0].StartedTimestamp);
        TestAssert.Equal(4000L, suite.ThermalStop!.SampleTimestamp - suite.RenderWindows[1].StartedTimestamp);
        TestAssert.Equal("sustained", suite.ThermalStop.Kind);
        TestAssert.Equal(firstHigh, suite.ThermalStop.SustainedSinceTimestamp);
        TestAssert.Equal(10000d, suite.ThermalStop.ObservedDurationMilliseconds);
        TestAssert.True(trace.Summary is null);
    }

    private static async Task BlenderGaming75DoesNotCombineUnobservedSuiteGap()
    {
        using var run = new TestRun { Gaming75 = true };
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.AdvanceOnRead = _ => 0;
        long firstHigh = 0, secondHigh = 0;
        run.Pawn.TemperatureAtRead = index =>
        {
            if (index == 1) return 65;
            if (index == 2) firstHigh = run.Clock.Milliseconds;
            if (run.Trace!.Suites.Count == 2 && secondHigh == 0) secondHigh = run.Clock.Milliseconds;
            return run.Trace.Suites.Count <= 2 ? 90 : 65;
        };
        run.Wait = (_, _) =>
        {
            run.Clock.Advance(50);
            int suiteNumber = run.Trace!.Suites.Count;
            long elapsed = run.Clock.Milliseconds - (suiteNumber == 1 ? firstHigh : secondHigh);
            if (suiteNumber > 2 || elapsed >= (suiteNumber == 1 ? 6000 : 4000)) run.Process.Sessions[^1].Complete();
            return false;
        };
        run.Process.Observe = stage =>
        {
            if (stage == "session-dispose" && run.Trace!.Suites.Count == 1) run.Clock.Advance(2000);
        };
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.Equal(6000L, trace.Suites[0].TemperatureChecks[^1].Call!.BeforeTimestamp - firstHigh);
        TestAssert.Equal(4000L, trace.Suites[1].TemperatureChecks[^1].Call!.BeforeTimestamp - secondHigh);
        TestAssert.True(secondHigh - trace.Suites[0].TemperatureChecks[^1].Call!.BeforeTimestamp >= 2000);
        TestAssert.True(trace.Suites.Take(2).All(s => s.ThermalStop is null));
        TestAssert.True(trace.Suites[1].TemperatureChecks.All(r => r.TemperatureCelsius == 90));
        TestAssert.Equal(7, trace.Suites.Count);
    }

    private static async Task BlenderGaming75StartsTimerBeforeLaterSuiteLaunch()
    {
        using var run = new TestRun { Gaming75 = true };
        run.Pawn.AdvanceOnRead = _ => 0;
        long firstHigh = 0;
        run.Pawn.TemperatureAtRead = _ =>
        {
            if (run.Trace!.Suites.Count == 1) return 65;
            if (firstHigh == 0) firstHigh = run.Clock.Milliseconds;
            return 90;
        };
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Process.Observe = stage =>
        {
            if (stage == "start" && run.Trace!.Suites.Count == 2) run.Clock.Advance(50);
        };
        run.Wait = (_, _) =>
        {
            run.Clock.Advance(50);
            if (run.Trace!.Suites.Count == 1) run.Process.Sessions[^1].Complete();
            else if (run.Clock.Milliseconds - firstHigh > 10050) throw new InvalidOperationException("Pre-launch high observation was lost.");
            return false;
        };
        var trace = await run.ExecuteAsync();
        TestAssert.Equal(2, trace.Suites.Count);
        var suite = trace.Suites[1];
        TestAssert.Equal("sustained", suite.ThermalStop?.Kind);
        TestAssert.Equal(firstHigh, suite.ThermalStop!.SustainedSinceTimestamp);
        TestAssert.Equal(firstHigh + 10000, suite.ThermalStop.SampleTimestamp);
        TestAssert.Equal(firstHigh + 50, suite.TemperatureChecks[1].Call!.BeforeTimestamp);
    }

    private static async Task BlenderGaming75SafetyFailuresTakePriority()
    {
        foreach (string problem in new[] { "read", "invalid", "target", "age", "interval", "ac", "cancel" })
        {
            using var run = new TestRun { Gaming75 = true, ConfirmedProfile = "游戏" };
            using var cancellation = new CancellationTokenSource();
            run.Pawn.TemperatureAtRead = index => index == 1 ? 65 : 95;
            if (problem == "read") run.Pawn.FailPackageReadAt = 2;
            if (problem == "invalid") run.Pawn.InvalidPackageReadAt = 2;
            if (problem == "target") run.Pawn.TargetCelsius = 99;
            if (problem == "age") run.Pawn.AdvanceOnRead = index => index == 2 ? 101 : 1;
            if (problem == "interval") run.Process.Observe = stage => { if (stage == "start") run.Clock.Advance(101); };
            if (problem == "ac") run.OnAc = () => run.Process.CurrentKind != "benchmark";
            if (problem == "cancel") run.Process.Observe = stage => { if (stage == "start") cancellation.Cancel(); };
            var trace = await run.ExecuteAsync(cancellation.Token);
            TestAssert.Equal("capture_incomplete", trace.Status);
            TestAssert.True(trace.Summary is null && trace.Suites.All(s => s.ThermalStop is null));
            string expected = problem switch
            {
                "read" => "package_read_failed", "invalid" => "reading_invalid", "target" => "100°C",
                "age" => "样本已过期", "interval" => "间隔超限", "ac" => "交流供电不可用", _ => "OperationCanceledException"
            };
            TestAssert.True(trace.Errors.Any(e => e.Contains(expected, StringComparison.Ordinal)));
            if (problem != "target") TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
            TestAssert.Equal(1, run.Pawn.CloseCount);
            TestAssert.Equal(problem == "target" ? 0 : 1, run.EmiDevice.DisposeCount);
            TestAssert.Equal("gaming75-sustained-v1", trace.ThermalPolicy?.Version);
        }
    }

    private static async Task BlenderGaming75InstantStopKeepsObservedDuration()
    {
        foreach (bool previouslyHigh in new[] { false, true })
        {
            using var run = new TestRun { Gaming75 = true };
            run.Pawn.AdvanceOnRead = _ => 0;
            run.Pawn.TemperatureAtRead = index => index == 1 ? 65 : index == 2 ? previouslyHigh ? 90 : 89 : 95;
            var trace = await run.ExecuteAsync();
            var suite = trace.Suites.Single();
            var stop = suite.ThermalStop;
            TestAssert.Equal("instant", stop?.Kind);
            TestAssert.Equal(previouslyHigh ? 50d : null, stop!.ObservedDurationMilliseconds);
            TestAssert.Equal(previouslyHigh ? suite.TemperatureChecks[1].Call!.BeforeTimestamp : (long?)null, stop.SustainedSinceTimestamp);
        }
    }

    private static async Task BlenderGaming75PreservesCleanupFailure()
    {
        using var run = new TestRun { Gaming75 = true };
        run.Pawn.TemperatureAtRead = index => index == 1 ? 65 : 95;
        run.Pawn.CloseStatus = -1;
        run.EmiDevice.ThrowOnDispose = true;
        run.Process.ThrowOnTerminate = true;
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.Summary is null);
        TestAssert.Equal("instant", trace.Suites.Single().ThermalStop?.Kind);
        TestAssert.True(trace.TemperatureClose is { Ok: false } && trace.EmiCloseError is not null);
        TestAssert.True(trace.Errors.Any(e => e.Contains("Termination failed", StringComparison.Ordinal)));
    }

    private static async Task BlenderGaming75CancellationDuringReadTakesPriority()
    {
        using var run = new TestRun { Gaming75 = true };
        using var cancellation = new CancellationTokenSource();
        run.Pawn.TemperatureAtRead = index => index == 1 ? 65 : 95;
        run.Pawn.BeforePackageRead = index => { if (index == 2) cancellation.Cancel(); };
        var trace = await run.ExecuteAsync(cancellation.Token);
        TestAssert.True(trace.Cancelled);
        TestAssert.True(trace.Suites.Single().ThermalStop is null);
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static async Task BlenderLegacyEntrypointsKeep85DespiteGamingLabels()
    {
        foreach (string profile in new[] { "游戏", "办公", "Profile C" })
        {
            using var run = new TestRun { ConfirmedProfile = profile };
            run.Pawn.TemperatureAtRead = index => index == 1 ? 65 : 85;
            var trace = await run.ExecuteAsync();
            AssertIncomplete(trace, run, 1);
            TestAssert.Equal("legacy-instant-v1", trace.ThermalPolicy?.Version);
            TestAssert.True(trace.ThermalPolicy!.SustainedTemperatureCelsius is null);
            TestAssert.Equal(85, trace.Suites.Single().ThermalStop!.ThresholdCelsius);
            TestAssert.Equal("instant", trace.Suites.Single().ThermalStop!.Kind);
            TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
        }
    }

    private static readonly string[] Scenes = ["monster", "junkshop", "classroom"];
    private static readonly string[] BenchmarkArguments = ["benchmark", "monster", "junkshop", "classroom", "--blender-version", "5.2.0", "--device-type", "CPU", "--json", "--verbosity", "3"];




    private static async Task BlenderCaptureRetainsSignaledWaitBeforeStopping()
    {
        foreach (bool cancelToken in new[] { false, true })
        {
            using var run = new TestRun();
            using var cancellation = new CancellationTokenSource();
            run.Wait = (_, _) =>
            {
                run.Clock.Advance(7);
                run.Process.Sessions[^1].Complete();
                if (cancelToken) cancellation.Cancel();
                return true;
            };
            var trace = await run.ExecuteAsync(cancellation.Token);
            AssertSingleSuiteStoppedAndCleaned(trace, run);
            TestAssert.Equal(cancelToken, trace.Cancelled);
            using var manifest = WriteSafetyEvidence(trace, run);
            var timing = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings")[2];
            TestAssert.Equal(49, timing.GetProperty("waitRequestMilliseconds").GetInt32());
            TestAssert.Equal(1003L, timing.GetProperty("waitCallStartedTimestamp").GetInt64());
            TestAssert.Equal(1010L, timing.GetProperty("waitCallReturnedTimestamp").GetInt64());
            TestAssert.True(timing.GetProperty("waitSignaled").GetBoolean());
            foreach (string field in new[] { "waitCallError", "waitReturnedTimestamp", "decisionTimestamp", "temperatureCheckIndex" })
                TestAssert.Equal(JsonValueKind.Null, timing.GetProperty(field).ValueKind);
            TestAssert.True(trace.Suites.Single().Error!.Contains("System.OperationCanceledException", StringComparison.Ordinal));
            string text = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
            TestAssert.True(text.Contains("WaitOne 请求ms=49; 调用开始=1003; 调用返回=1010; signaled=True; 调用错误=无", StringComparison.Ordinal));
        }
    }

    private static async Task BlenderCaptureLeavesSkippedWaitCallAbsent()
    {
        using var run = new TestRun();
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.AdvanceOnRead = index => index == 4 ? 60 : 1;
        run.Pawn.TemperatureAtRead = index => index == 5 ? 85 : 65;
        int calls = 0;
        run.Wait = (_, _) => { run.Clock.Advance(++calls == 1 ? 79 : 19); return false; };
        var trace = await run.ExecuteAsync();
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.Equal(2, calls);
        using var manifest = WriteSafetyEvidence(trace, run);
        var timing = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings")[4];
        TestAssert.Equal(1162L, timing.GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(1162L, timing.GetProperty("waitReturnedTimestamp").GetInt64());
        foreach (string field in new[] { "waitRequestMilliseconds", "waitCallStartedTimestamp", "waitCallReturnedTimestamp", "waitSignaled", "waitCallError" })
            TestAssert.Equal(JsonValueKind.Null, timing.GetProperty(field).ValueKind);
    }

    private static async Task BlenderCaptureLeavesCancelledBeforeCallAbsent()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        int observations = 0;
        run.Pawn.BeforePackageRead = index =>
        {
            if (index != 2) return;
            run.Clock.AfterTimestampRead = () => { if (++observations == 3) cancellation.Cancel(); };
        };
        run.Wait = (_, _) => throw new InvalidOperationException("Wait must not be invoked after cancellation.");
        var trace = await run.ExecuteAsync(cancellation.Token);
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(trace.Cancelled);
        TestAssert.Equal(2, trace.Suites.Single().TemperatureChecks.Count);
        using var manifest = WriteSafetyEvidence(trace, run);
        var timing = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings")[2];
        TestAssert.Equal(1003L, timing.GetProperty("waitStartedTimestamp").GetInt64());
        foreach (string field in new[] { "waitRequestMilliseconds", "waitCallStartedTimestamp", "waitCallReturnedTimestamp", "waitSignaled", "waitCallError", "waitReturnedTimestamp", "decisionTimestamp", "temperatureCheckIndex" })
            TestAssert.Equal(JsonValueKind.Null, timing.GetProperty(field).ValueKind);
    }

    private static async Task BlenderCaptureRecordsWorkerIdentityInEvidence()
    {
        using var run = new TestRun();
        var caller = Thread.CurrentThread;
        var identifiedWorkers = new List<(Thread Thread, bool IsThreadPool)>();
        run.GetOsThreadId = () =>
        {
            identifiedWorkers.Add((Thread.CurrentThread, Thread.CurrentThread.IsThreadPoolThread));
            return 9001;
        };
        run.Pawn.Observe = stage =>
        {
            if (stage.StartsWith("read-", StringComparison.Ordinal))
                TestAssert.True(identifiedWorkers.Count != 0 && ReferenceEquals(identifiedWorkers[^1].Thread, Thread.CurrentThread));
        };
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.Equal(7, identifiedWorkers.Count);
        TestAssert.True(identifiedWorkers.All(worker => !ReferenceEquals(worker.Thread, caller) && !worker.IsThreadPool));
        TestAssert.True(BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency)));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        var capture = manifest.RootElement.GetProperty("captureTrace");
        TestAssert.Equal(Environment.ProcessId, capture.GetProperty("processId").GetInt32());
        TestAssert.Equal(Environment.Version.ToString(), capture.GetProperty("runtimeVersion").GetString());
        string source = capture.GetProperty("timestampSource").GetString()!;
        TestAssert.True(source.Contains(typeof(FakeClock).FullName!, StringComparison.Ordinal)
            && !source.Contains("Stopwatch", StringComparison.Ordinal) && !source.Contains("QPC", StringComparison.Ordinal));
        TestAssert.Equal(1000L, capture.GetProperty("timestampFrequency").GetInt64());
        TestAssert.True(capture.GetProperty("suites").EnumerateArray()
            .All(suite => suite.GetProperty("safetyWorkerOsThreadId").GetUInt32() == 9001));
        string text = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(text.Contains($"PID={Environment.ProcessId}; runtime={Environment.Version}; timestampSource={source}; frequency=1000", StringComparison.Ordinal));
        TestAssert.Equal(7, text.Split("安全线程 OS TID=9001", StringSplitOptions.None).Length - 1);
    }

    private static async Task BlenderCaptureRecordsExactFractionalWaitArgument()
    {
        using var run = new TestRun();
        run.Clock.TimestampUnitsPerMillisecond = 10;
        run.Pawn.BeforePackageRead = index => { if (index == 2) run.Clock.AdvanceFractionalTicks(3); };
        var forwarded = new List<object>();
        run.Wait = (request, token) => { forwarded.Add(request); return run.Clock.Wait(request, token); };
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.True(forwarded[0] is int milliseconds && milliseconds == 49);
        TestAssert.True(BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 10000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency)));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        var timings = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings");
        for (int index = 0; index < 2; index++)
            foreach (string field in new[] { "waitRequestMilliseconds", "waitCallStartedTimestamp", "waitCallReturnedTimestamp", "waitSignaled", "waitCallError" })
                TestAssert.Equal(JsonValueKind.Null, timings[index].GetProperty(field).ValueKind);
        TestAssert.Equal(49, timings[2].GetProperty("waitRequestMilliseconds").GetInt32());
        TestAssert.Equal(10033L, timings[2].GetProperty("waitCallStartedTimestamp").GetInt64());
        TestAssert.Equal(10523L, timings[2].GetProperty("waitCallReturnedTimestamp").GetInt64());
        TestAssert.True(!timings[2].GetProperty("waitSignaled").GetBoolean());
        TestAssert.Equal(JsonValueKind.Null, timings[2].GetProperty("waitCallError").ValueKind);
        TestAssert.Equal(3, timings[2].GetProperty("temperatureCheckIndex").GetInt32());
        string text = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(text.Contains("WaitOne 请求ms=49; 调用开始=10033; 调用返回=10523; signaled=False; 调用错误=无", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureRetainsActualWaitReturnAfterCancellation()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Wait = (_, _) => { run.Clock.Advance(7); cancellation.Cancel(); return false; };
        var trace = await run.ExecuteAsync(cancellation.Token);
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(trace.Cancelled);
        TestAssert.Equal(2, trace.Suites.Single().TemperatureChecks.Count);
        using var manifest = WriteSafetyEvidence(trace, run);
        var timing = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings")[2];
        TestAssert.Equal(49, timing.GetProperty("waitRequestMilliseconds").GetInt32());
        TestAssert.Equal(1003L, timing.GetProperty("waitCallStartedTimestamp").GetInt64());
        TestAssert.Equal(1010L, timing.GetProperty("waitCallReturnedTimestamp").GetInt64());
        TestAssert.True(!timing.GetProperty("waitSignaled").GetBoolean());
        foreach (string field in new[] { "waitReturnedTimestamp", "decisionTimestamp", "temperatureCheckIndex", "waitCallError" })
            TestAssert.Equal(JsonValueKind.Null, timing.GetProperty(field).ValueKind);
        string text = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(text.Contains("WaitOne 请求ms=49; 调用开始=1003; 调用返回=1010; signaled=False; 调用错误=无", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureRetainsActualWaitException()
    {
        using var run = new TestRun();
        run.Wait = (_, _) => throw new IOException("Synthetic wait failed.");
        var trace = await run.ExecuteAsync();
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(!trace.Cancelled);
        using var manifest = WriteSafetyEvidence(trace, run);
        var timing = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings")[2];
        TestAssert.Equal(49, timing.GetProperty("waitRequestMilliseconds").GetInt32());
        TestAssert.Equal(1003L, timing.GetProperty("waitCallStartedTimestamp").GetInt64());
        foreach (string field in new[] { "waitCallReturnedTimestamp", "waitSignaled", "waitReturnedTimestamp", "decisionTimestamp", "temperatureCheckIndex" })
            TestAssert.Equal(JsonValueKind.Null, timing.GetProperty(field).ValueKind);
        string error = timing.GetProperty("waitCallError").GetString()!;
        TestAssert.True(error.Contains("System.IO.IOException: Synthetic wait failed.", StringComparison.Ordinal));
        TestAssert.True(trace.Suites.Single().Error!.Contains(error, StringComparison.Ordinal));
        string text = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(text.Contains("WaitOne 请求ms=49; 调用开始=1003; 调用返回=未发生; signaled=未发生; 调用错误=" + error, StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureKeepsSuiteOnDedicatedThreadUntilCleanup()
    {
        using var run = new TestRun();
        var caller = Thread.CurrentThread;
        var observations = new List<(string Event, Thread Thread, ThreadPriority Priority, bool IsThreadPool, bool WorkerAlive)>();
        Thread? worker = null;
        void Observe(string stage)
        {
            if (stage.StartsWith("read-", StringComparison.Ordinal)) worker ??= Thread.CurrentThread;
            observations.Add((stage, Thread.CurrentThread, Thread.CurrentThread.Priority, Thread.CurrentThread.IsThreadPoolThread, worker?.IsAlive == true));
        }
        run.Pawn.Observe = Observe;
        run.Process.Observe = Observe;
        run.EmiDevice.Observe = Observe;
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.TemperatureAtRead = index => index == 4 ? 85 : 65;
        run.Wait = (remaining, token) => { Observe("wait"); return run.Clock.Wait(remaining, token); };
        var trace = await run.ExecuteAsync();

        AssertSingleSuiteStoppedAndCleaned(trace, run);
        if (worker is null || ReferenceEquals(worker, caller) || observations.Where(item => item.Event is not ("emi-close" or "dts-close")).Any(item => item.IsThreadPool))
            throw new InvalidOperationException("Suite safety and cleanup must run on a dedicated non-thread-pool thread.");
        TestAssert.True(observations.Where(item => item.Event is not ("emi-close" or "dts-close"))
            .All(item => item.Priority == ThreadPriority.AboveNormal));
        string[] workerEvents = ["emi-1", "read-1", "start", "read-2", "wait", "read-3", "wait", "read-4", "terminate", "emi-2", "session-dispose"];
        TestAssert.True(observations.Where(item => item.Event is not ("emi-close" or "dts-close"))
            .Select(item => item.Event).SequenceEqual(workerEvents));
        TestAssert.True(observations.Where(item => workerEvents.Contains(item.Event))
            .All(item => ReferenceEquals(item.Thread, worker)));
        TestAssert.True(observations.Where(item => item.Event is "emi-close" or "dts-close")
            .All(item => !item.WorkerAlive));
        TestAssert.True(!worker.IsAlive);
    }

    private static async Task BlenderCaptureCountsPostLaunchWorkInFirstDeadline()
    {
        using var run = new TestRun();
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.AdvanceOnRead = index => index == 2 ? 30 : 1;
        run.Pawn.TemperatureAtRead = index => index == 3 ? 85 : 65;
        var waits = new List<double>();
        run.Wait = (remaining, token) => { waits.Add(remaining); return run.Clock.Wait(remaining, token); };
        var trace = await run.ExecuteAsync();

        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(waits.SequenceEqual(new[] { 20.0 }));
        var timing = trace.Suites.Single().SafetyCheckTimings[2];
        TestAssert.Equal(1032L, timing.WaitStartedTimestamp);
        TestAssert.Equal(1052L, timing.WaitReturnedTimestamp);
        TestAssert.Equal(1053L, timing.DecisionTimestamp);
    }

    private static async Task BlenderCaptureRetainsDeadlineReachedDuringRead()
    {
        using var run = new TestRun();
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Pawn.AdvanceOnRead = index => index == 4 ? 60 : 1;
        run.Pawn.TemperatureAtRead = index => index == 5 ? 85 : 65;
        var waits = new List<double>();
        run.Wait = (remaining, _) =>
        {
            waits.Add(remaining);
            run.Clock.Advance(waits.Count == 1 ? 79 : 19);
            return false;
        };
        var trace = await run.ExecuteAsync();

        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(waits.SequenceEqual(new[] { 49.0, 19.0 }));
        var timings = trace.Suites.Single().SafetyCheckTimings;
        TestAssert.Equal(5, timings.Count);
        TestAssert.Equal(1082L, timings[2].WaitReturnedTimestamp);
        TestAssert.Equal(1102L, timings[3].WaitReturnedTimestamp);
        TestAssert.Equal(1162L, timings[3].DecisionTimestamp);
        TestAssert.Equal(1162L, timings[4].WaitStartedTimestamp);
        TestAssert.Equal(1162L, timings[4].WaitReturnedTimestamp);
        TestAssert.Equal(1163L, timings[4].DecisionTimestamp);
        TestAssert.True(!trace.Suites.Single().Error!.Contains("间隔超限", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureCoalescesSeveralMissedDeadlinesBeforeSafetyStop()
    {
        using var run = new TestRun();
        run.Process.CompleteBenchmarkOnDelay = false;
        int waits = 0;
        run.Wait = (_, _) => { waits++; run.Clock.Advance(180); return false; };
        var trace = await run.ExecuteAsync();

        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.Equal(1, waits);
        var suite = trace.Suites.Single();
        TestAssert.Equal(3, suite.TemperatureChecks.Count);
        TestAssert.Equal(1183L, suite.SafetyCheckTimings[2].WaitReturnedTimestamp);
        TestAssert.Equal(1184L, suite.SafetyCheckTimings[2].DecisionTimestamp);
        TestAssert.True(suite.Error!.Contains("温控检查间隔超限", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureCancelsBeforeAnyWorkerStarts()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var trace = await run.ExecuteAsync(cancellation.Token);

        AssertIncomplete(trace, run, 0);
        TestAssert.True(trace.Cancelled);
        TestAssert.Equal(0, run.Process.Requests.Count);
        TestAssert.Equal(0, run.Pawn.PackageReadCount);
        TestAssert.Equal(0, run.EmiDevice.MeasurementCount);
    }

    private static async Task BlenderCaptureCancelsWhileSynchronousWaitIsBlocked()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        using var entered = new ManualResetEventSlim();
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Wait = (_, token) =>
        {
            entered.Set();
            if (!token.WaitHandle.WaitOne(TimeSpan.FromSeconds(5)))
                throw new TimeoutException("Test cancellation did not release the synchronous wait.");
            token.ThrowIfCancellationRequested();
            return false;
        };
        var pending = run.ExecuteAsync(cancellation.Token);
        bool observedWait = entered.Wait(TimeSpan.FromSeconds(5));
        cancellation.Cancel();
        var trace = await pending.WaitAsync(TimeSpan.FromSeconds(5));

        TestAssert.True(observedWait);
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(trace.Cancelled);
        TestAssert.Equal(2, run.Pawn.PackageReadCount);
        var timing = trace.Suites.Single().SafetyCheckTimings[2];
        TestAssert.Equal(1003L, timing.WaitStartedTimestamp);
        TestAssert.True(timing.WaitReturnedTimestamp is null && timing.DecisionTimestamp is null
            && timing.TemperatureCheckIndex is null);
    }

    private static async Task BlenderCaptureWaitsForInFlightReadBeforeClosingReaders()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        run.Pawn.BeforePackageRead = index =>
        {
            if (index != 2) return;
            entered.Set();
            if (!release.Wait(TimeSpan.FromSeconds(5)))
                throw new TimeoutException("Test did not release the in-flight DTS read.");
        };
        var pending = run.ExecuteAsync(cancellation.Token);
        bool observedRead = entered.Wait(TimeSpan.FromSeconds(5));
        bool stayedOpen;
        try
        {
            cancellation.Cancel();
            stayedOpen = !pending.IsCompleted && run.Pawn.CloseCount == 0 && run.EmiDevice.DisposeCount == 0;
        }
        finally { release.Set(); }
        var trace = await pending.WaitAsync(TimeSpan.FromSeconds(5));

        TestAssert.True(observedRead && stayedOpen);
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(trace.Cancelled);
        TestAssert.Equal(2, run.Pawn.PackageReadCount);
        TestAssert.Equal(2, trace.Suites.Single().SafetyCheckTimings[1].TemperatureCheckIndex);
    }

    private static async Task BlenderCaptureIssuesKillOnWorkerBeforeDrainAndOuterClose()
    {
        using var run = new TestRun();
        using var killed = new ManualResetEventSlim();
        var drained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var events = new List<string>();
        Thread? worker = null;
        bool closeAfterExit = true;
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Process.TerminationDrain = drained.Task;
        run.Pawn.TemperatureAtRead = index => index == 3 ? 85 : 65;
        run.Pawn.Observe = stage =>
        {
            worker ??= Thread.CurrentThread;
            if (stage == "dts-close") closeAfterExit &= !worker.IsAlive;
            events.Add(stage);
        };
        run.EmiDevice.Observe = stage =>
        {
            if (stage == "emi-close") closeAfterExit &= worker?.IsAlive == false;
            events.Add(stage);
        };
        bool killOnWorker = false;
        run.Process.Observe = stage =>
        {
            events.Add(stage);
            if (stage != "terminate") return;
            killOnWorker = ReferenceEquals(worker, Thread.CurrentThread) && !Thread.CurrentThread.IsThreadPoolThread;
            killed.Set();
        };
        var pending = run.ExecuteAsync();
        bool observedKill = killed.Wait(TimeSpan.FromSeconds(5));
        bool heldOpen;
        try
        {
            heldOpen = !pending.IsCompleted && run.Pawn.CloseCount == 0 && run.EmiDevice.DisposeCount == 0
                && run.EmiDevice.MeasurementCount == 1;
        }
        finally { drained.TrySetResult(); }
        var trace = await pending.WaitAsync(TimeSpan.FromSeconds(5));

        TestAssert.True(observedKill && killOnWorker && heldOpen && closeAfterExit);
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        string[] ending = ["terminate", "drained", "emi-2", "session-dispose", "emi-close", "dts-close"];
        TestAssert.True(events.TakeLast(ending.Length).SequenceEqual(ending));
        TestAssert.True(worker is { IsAlive: false });
        using var manifest = WriteSafetyEvidence(trace, run);
        TestAssert.Equal(JsonValueKind.Null, manifest.RootElement.GetProperty("captureTrace").GetProperty("summary").ValueKind);
    }

    private static async Task BlenderCaptureRetainsWorkerFailureAndCleanupErrors()
    {
        foreach (string stage in new[] { "start", "completion", "termination", "emi-end", "session-close" })
        {
            using var run = new TestRun();
            run.Process.ThrowOnBenchmarkStart = stage == "start";
            run.Process.CompletionError = stage == "completion" ? new IOException("Synthetic completion failure.") : null;
            run.Process.ThrowOnTerminate = stage == "termination";
            run.Process.ThrowOnSessionDispose = stage == "session-close";
            run.EmiDevice.ThrowMeasurementAt = stage == "emi-end" ? 2 : 0;
            if (stage == "termination") run.Pawn.TemperatureAtRead = index => index == 3 ? 85 : 65;
            var trace = await run.ExecuteAsync();

            AssertIncomplete(trace, run, 1);
            TestAssert.True(trace.Errors.Any(error => error.Contains(stage switch
            {
                "start" => "Synthetic start failure",
                "completion" => "Synthetic completion failure",
                "termination" => "Termination failed",
                "emi-end" => "Synthetic EMI read failure",
                _ => "Process session close failed"
            }, StringComparison.Ordinal)));
            TestAssert.Equal(1, run.Pawn.CloseCount);
            TestAssert.Equal(1, run.EmiDevice.DisposeCount);
            TestAssert.Equal(2, run.EmiDevice.MeasurementCount);
            if (stage != "start")
            {
                TestAssert.Equal(1, run.Process.Sessions[^1].DisposeCount);
                TestAssert.Equal(stage == "session-close" ? 0 : 1, run.Process.Sessions[^1].TerminateCount);
            }
        }
    }

    private static async Task BlenderCaptureHonorsCancellationAfterProcessCompletion()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        run.Pawn.BeforePackageRead = index =>
        {
            if (index == 3) cancellation.Cancel();
        };
        var trace = await run.ExecuteAsync(cancellation.Token);

        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(trace.Cancelled);
        TestAssert.True(run.Process.Sessions[^1].Completion.IsCompleted);
        var timing = trace.Suites.Single().SafetyCheckTimings[2];
        TestAssert.Equal(1052L, timing.WaitReturnedTimestamp);
        TestAssert.Equal(1053L, timing.DecisionTimestamp);
        TestAssert.Equal(3, timing.TemperatureCheckIndex);
        TestAssert.Equal(0, trace.Suites.Single().Scenes.Count);
    }

    private static async Task BlenderCaptureRecordsSafetyTimingInEvidence()
    {
        using var run = new TestRun();
        var trace = await run.ExecuteAsync();
        TestAssert.True(BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency)));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        var suite = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0];
        if (!suite.TryGetProperty("safetyCheckTimings", out var timings))
            throw new InvalidOperationException("Published manifest must retain safety wait and decision timestamps.");
        TestAssert.Equal(3, timings.GetArrayLength());
        for (int index = 0; index < 2; index++)
        {
            TestAssert.Equal(JsonValueKind.Null, timings[index].GetProperty("waitStartedTimestamp").ValueKind);
            TestAssert.Equal(JsonValueKind.Null, timings[index].GetProperty("waitReturnedTimestamp").ValueKind);
            TestAssert.Equal(index + 1, timings[index].GetProperty("temperatureCheckIndex").GetInt32());
            TestAssert.True(timings[index].GetProperty("decisionTimestamp").GetInt64() > 0);
        }
        TestAssert.Equal(1003L, timings[2].GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(1052L, timings[2].GetProperty("waitReturnedTimestamp").GetInt64());
        TestAssert.Equal(1053L, timings[2].GetProperty("decisionTimestamp").GetInt64());
        TestAssert.Equal(3, timings[2].GetProperty("temperatureCheckIndex").GetInt32());
        string text = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(text.Contains("温控检查 warmup-1/1: 等待开始=未发生; 等待返回=未发生; 判定now=1002; 温度索引=1; frequency=1000", StringComparison.Ordinal));
        TestAssert.True(text.Contains("温控检查 warmup-1/3: 等待开始=1003; 等待返回=1052; 判定now=1053; 温度索引=3; frequency=1000", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureRetainsDelayedWaitFailureInEvidence()
    {
        using var run = new TestRun();
        run.Process.CompleteBenchmarkOnDelay = false;
        int waits = 0;
        run.Wait = (_, _) => { run.Clock.Advance(++waits == 1 ? 50 : 130); return false; };
        var trace = await run.ExecuteAsync();
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        var suite = trace.Suites.Single();
        TestAssert.Equal(4, suite.TemperatureChecks.Count);
        TestAssert.True(suite.TemperatureChecks.All(reading => reading.Ok && reading.TemperatureCelsius == 65
            && reading.Call is { } call && call.AfterTimestamp - call.BeforeTimestamp == 1));
        TestAssert.True(suite.Error!.Contains("温控检查间隔超限", StringComparison.Ordinal));
        TestAssert.True(!suite.Error.Contains("样本已过期", StringComparison.Ordinal));
        using var manifest = WriteSafetyEvidence(trace, run);
        var jsonSuite = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0];
        var timings = jsonSuite.GetProperty("safetyCheckTimings");
        TestAssert.Equal(4, timings.GetArrayLength());
        TestAssert.Equal(1003L, timings[2].GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(1053L, timings[2].GetProperty("waitReturnedTimestamp").GetInt64());
        TestAssert.Equal(1054L, timings[2].GetProperty("decisionTimestamp").GetInt64());
        TestAssert.Equal(1054L, timings[3].GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(1184L, timings[3].GetProperty("waitReturnedTimestamp").GetInt64());
        TestAssert.Equal(1185L, timings[3].GetProperty("decisionTimestamp").GetInt64());
        TestAssert.Equal(4, timings[3].GetProperty("temperatureCheckIndex").GetInt32());
        TestAssert.Equal(1184L, jsonSuite.GetProperty("temperatureChecks")[3].GetProperty("call").GetProperty("beforeTimestamp").GetInt64());
        TestAssert.Equal(1000L, jsonSuite.GetProperty("timestampFrequency").GetInt64());
        TestAssert.Equal(JsonValueKind.Null, manifest.RootElement.GetProperty("captureTrace").GetProperty("summary").ValueKind);
        string text = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(text.Contains("温控检查 warmup-1/4: 等待开始=1054; 等待返回=1184; 判定now=1185; 温度索引=4; frequency=1000", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureOfficeAllows104MsInterval()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Wait = (_, token) => run.Clock.Wait(102, token);
        var trace = await run.ExecuteAsync();

        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.True(trace.Summary is not null && trace.Errors.Count == 0);
        var suite = trace.Suites[0];
        TestAssert.Equal("办公", suite.ConfirmedProfile);
        TestAssert.Equal(TimeSpan.FromMilliseconds(104), run.Clock.GetElapsedTime(
            suite.TemperatureChecks[1].Call!.BeforeTimestamp, suite.SafetyCheckTimings[2].DecisionTimestamp!.Value));
    }

    private static async Task BlenderCaptureOfficeAllows125MsIncludingReadCosts()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Clock.AfterUtcRead = () =>
        {
            if (run.Pawn.PackageReadCount != 3) return;
            run.Clock.AfterUtcRead = null;
            run.Clock.Advance(1);
        };
        run.Wait = (_, token) => run.Clock.Wait(122, token);
        var trace = await run.ExecuteAsync();

        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.True(trace.Summary is not null && trace.Errors.Count == 0);
        var suite = trace.Suites[0];
        TestAssert.Equal(1002L, suite.TemperatureChecks[1].Call!.BeforeTimestamp);
        TestAssert.Equal(1125L, suite.TemperatureChecks[2].Call!.BeforeTimestamp);
        TestAssert.Equal(1126L, suite.TemperatureChecks[2].Call!.AfterTimestamp);
        TestAssert.Equal(1127L, suite.SafetyCheckTimings[2].DecisionTimestamp!.Value);
    }

    private static async Task BlenderCaptureOfficeRejects126MsIncludingReadCosts()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Clock.AfterUtcRead = () =>
        {
            if (run.Pawn.PackageReadCount != 3) return;
            run.Clock.AfterUtcRead = null;
            run.Clock.Advance(1);
        };
        run.Wait = (_, token) => run.Clock.Wait(123, token);
        var trace = await run.ExecuteAsync();

        AssertSingleSuiteStoppedAndCleaned(trace, run);
        var suite = trace.Suites.Single();
        TestAssert.Equal(1002L, suite.TemperatureChecks[1].Call!.BeforeTimestamp);
        TestAssert.Equal(1126L, suite.TemperatureChecks[2].Call!.BeforeTimestamp);
        TestAssert.Equal(1127L, suite.TemperatureChecks[2].Call!.AfterTimestamp);
        TestAssert.Equal(1128L, suite.SafetyCheckTimings[2].DecisionTimestamp!.Value);
        TestAssert.True(suite.Error!.Contains("温控检查间隔超限", StringComparison.Ordinal));
        TestAssert.True(!suite.Error.Contains("样本已过期", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureOtherProfilesKeep100MsBoundary()
    {
        foreach (string profile in new[] { "游戏", "狂飙" })
        foreach (var (wait, interval, allowed) in new[] { (98, 100, true), (99, 101, false) })
        {
            using var run = new TestRun { ConfirmedProfile = profile };
            run.Wait = (_, token) => run.Clock.Wait(wait, token);
            var trace = await run.ExecuteAsync();
            var suite = trace.Suites[0];

            TestAssert.Equal(profile, suite.ConfirmedProfile);
            TestAssert.Equal(TimeSpan.FromMilliseconds(interval), run.Clock.GetElapsedTime(
                suite.TemperatureChecks[1].Call!.BeforeTimestamp, suite.SafetyCheckTimings[2].DecisionTimestamp!.Value));
            if (allowed)
            {
                TestAssert.Equal("capture_completed", trace.Status);
                TestAssert.True(trace.Summary is not null && trace.Errors.Count == 0);
            }
            else
            {
                AssertSingleSuiteStoppedAndCleaned(trace, run);
                TestAssert.True(suite.Error!.Contains("温控检查间隔超限", StringComparison.Ordinal));
                TestAssert.True(!suite.Error.Contains("样本已过期", StringComparison.Ordinal));
            }
        }
    }

    private static async Task BlenderCaptureOfficeAllowsStartingTemperature80()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Pawn.TemperatureAtRead = index => index == 1 ? 80 : 65;
        var trace = await run.ExecuteAsync();

        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.True(trace.Summary is not null && trace.Errors.Count == 0);
        TestAssert.Equal(80, trace.Suites[0].TemperatureChecks[0].TemperatureCelsius!.Value);
    }

    private static async Task BlenderCaptureAllowsExactly100MsIncludingReadCosts()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        run.Process.CompleteBenchmarkOnDelay = false;
        // The 100ms interval includes both 1ms reads and 1ms of decision work.
        run.Clock.AfterUtcRead = () =>
        {
            if (run.Pawn.PackageReadCount != 3) return;
            run.Clock.AfterUtcRead = null;
            run.Clock.Advance(1);
        };
        int waits = 0;
        run.Wait = (_, _) =>
        {
            if (++waits == 1) run.Clock.Advance(97);
            else cancellation.Cancel();
            return false;
        };
        var trace = await run.ExecuteAsync(cancellation.Token);
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.True(trace.Cancelled);
        var suite = trace.Suites.Single();
        TestAssert.Equal(1002L, suite.TemperatureChecks[1].Call!.BeforeTimestamp);
        TestAssert.Equal(1100L, suite.TemperatureChecks[2].Call!.BeforeTimestamp);
        TestAssert.Equal(1101L, suite.TemperatureChecks[2].Call!.AfterTimestamp);
        TestAssert.True(!suite.Error!.Contains("间隔超限", StringComparison.Ordinal));
        TestAssert.True(!suite.Error.Contains("样本已过期", StringComparison.Ordinal));
        using var manifest = WriteSafetyEvidence(trace, run);
        var timings = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings");
        TestAssert.Equal(5, timings.GetArrayLength());
        TestAssert.Equal(1003L, timings[2].GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(1100L, timings[2].GetProperty("waitReturnedTimestamp").GetInt64());
        TestAssert.Equal(1102L, timings[2].GetProperty("decisionTimestamp").GetInt64());
        TestAssert.Equal(3, timings[2].GetProperty("temperatureCheckIndex").GetInt32());
        TestAssert.Equal(1102L, timings[3].GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(1102L, timings[3].GetProperty("waitReturnedTimestamp").GetInt64());
        TestAssert.Equal(1103L, timings[3].GetProperty("decisionTimestamp").GetInt64());
        TestAssert.Equal(4, timings[3].GetProperty("temperatureCheckIndex").GetInt32());
        TestAssert.Equal(1103L, timings[4].GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(JsonValueKind.Null, timings[4].GetProperty("waitReturnedTimestamp").ValueKind);
        TestAssert.Equal(JsonValueKind.Null, timings[4].GetProperty("decisionTimestamp").ValueKind);
        TestAssert.Equal(JsonValueKind.Null, timings[4].GetProperty("temperatureCheckIndex").ValueKind);
        string text = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(text.Contains("温控检查 warmup-1/5: 等待开始=1103; 等待返回=未发生; 判定now=未发生; 温度索引=未发生; frequency=1000", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureRejects101MsWithFastTemperatureReads()
    {
        using var run = new TestRun();
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Clock.AfterUtcRead = () =>
        {
            if (run.Pawn.PackageReadCount != 3) return;
            run.Clock.AfterUtcRead = null;
            run.Clock.Advance(1);
        };
        run.Wait = (_, _) => { run.Clock.Advance(98); return false; };
        var trace = await run.ExecuteAsync();
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        var suite = trace.Suites.Single();
        TestAssert.Equal(3, suite.TemperatureChecks.Count);
        TestAssert.Equal(1002L, suite.TemperatureChecks[1].Call!.BeforeTimestamp);
        TestAssert.Equal(1101L, suite.TemperatureChecks[2].Call!.BeforeTimestamp);
        TestAssert.Equal(1102L, suite.TemperatureChecks[2].Call!.AfterTimestamp);
        TestAssert.True(suite.TemperatureChecks.All(reading => reading.Ok && reading.Call is { } call
            && call.AfterTimestamp - call.BeforeTimestamp == 1));
        TestAssert.True(suite.Error!.Contains("温控检查间隔超限", StringComparison.Ordinal));
        TestAssert.True(!suite.Error.Contains("样本已过期", StringComparison.Ordinal));
        using var manifest = WriteSafetyEvidence(trace, run);
        var timing = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings")[2];
        TestAssert.Equal(1003L, timing.GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(1101L, timing.GetProperty("waitReturnedTimestamp").GetInt64());
        TestAssert.Equal(1103L, timing.GetProperty("decisionTimestamp").GetInt64());
        TestAssert.Equal(3, timing.GetProperty("temperatureCheckIndex").GetInt32());
    }

    private static async Task BlenderCaptureLeavesUnreadSafetyStagesNull()
    {
        using var run = new TestRun();
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Wait = (_, _) => { run.Clock.Advance(50); run.OnAc = () => false; return false; };
        var trace = await run.ExecuteAsync();
        AssertSingleSuiteStoppedAndCleaned(trace, run);
        TestAssert.Equal(2, trace.Suites.Single().TemperatureChecks.Count);
        using var manifest = WriteSafetyEvidence(trace, run);
        var timing = manifest.RootElement.GetProperty("captureTrace").GetProperty("suites")[0].GetProperty("safetyCheckTimings")[2];
        TestAssert.Equal(1003L, timing.GetProperty("waitStartedTimestamp").GetInt64());
        TestAssert.Equal(1053L, timing.GetProperty("waitReturnedTimestamp").GetInt64());
        TestAssert.Equal(JsonValueKind.Null, timing.GetProperty("decisionTimestamp").ValueKind);
        TestAssert.Equal(JsonValueKind.Null, timing.GetProperty("temperatureCheckIndex").ValueKind);
    }

    private static JsonDocument WriteSafetyEvidence(BlenderOpenDataCaptureTrace trace, TestRun run)
    {
        TestAssert.True(!BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency)));
        return JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
    }

    private static void AssertSingleSuiteStoppedAndCleaned(BlenderOpenDataCaptureTrace trace, TestRun run)
    {
        AssertIncomplete(trace, run, 1);
        var suite = trace.Suites.Single();
        TestAssert.Equal("warmup", suite.Phase);
        TestAssert.Equal("incomplete", suite.Status);
        TestAssert.Equal(0, suite.Scenes.Count);
        TestAssert.True(suite.TotalSamplesPerMinute is null);
        TestAssert.Equal(1, run.Process.Requests.Count(request => request.Arguments[0] == "benchmark"));
        TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
        TestAssert.Equal(0, run.Process.Sessions[^1].ActiveProcessCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.True(trace.TemperatureClose is { Ok: true });
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
        TestAssert.True(trace.EmiCloseError is null);
    }

    private static async Task BlenderCapturePreservesNestedLauncherFailureInEvidence()
    {
        using var run = new TestRun();
        run.Runtime.ThrowNestedLauncherFailure = true;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 0);
        TestAssert.Equal(0, run.Process.Requests.Count);
        TestAssert.True(trace.TemperatureOpen is null && trace.EmiOpenStatus is null);
        string error = trace.Errors.Single();
        TestAssert.True(error.Contains("System.Net.Http.HttpRequestException", StringComparison.Ordinal));
        TestAssert.True(error.Contains("System.Security.Authentication.AuthenticationException: Fixture certificate chain rejected.", StringComparison.Ordinal));
        TestAssert.True(error.Contains("FakeRuntime.EnsureLauncherAsync", StringComparison.Ordinal));
        TestAssert.True(error.Contains("BlenderOpenDataCapture.ExecuteAsync", StringComparison.Ordinal));

        _ = BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        TestAssert.True(manifest.RootElement.GetProperty("captureTrace").GetProperty("errors")
            .EnumerateArray().Any(item => item.GetString() == error));
        TestAssert.True(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName)).Contains(error, StringComparison.Ordinal));
    }

    private static async Task BlenderMonsterRepeatDiagnosticCompletesFixedSequence()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Pawn.TemperatureAtRead = _ => 80;
        run.EmiDevice.Observe = operation =>
        {
            if (operation == "emi-close") TestAssert.Equal("capture_incomplete", run.Trace!.Status);
        };
        var trace = await run.ExecuteAsync(monsterRepeatDiagnostic: true);
        TestAssert.Equal("monster_repeat_diagnostic_completed", trace.Status);
        TestAssert.True(trace.Summary is null && trace.Errors.Count == 0 && !trace.Cancelled);
        TestAssert.True(trace.Suites.Select(suite => (suite.Phase, suite.Index)).SequenceEqual(
            new[] { ("diagnostic_warmup", 1), ("diagnostic", 1), ("diagnostic", 2), ("diagnostic", 3) }));
        foreach (var suite in trace.Suites)
        {
            TestAssert.Equal("complete", suite.Status);
            TestAssert.Equal("monster", suite.Scenes.Single().Scene);
            TestAssert.Equal(30.0, suite.Scenes.Single().TimeLimitSeconds);
            TestAssert.Equal(100.0, suite.TotalSamplesPerMinute);
            TestAssert.Equal(0, suite.ActiveProcessCount!.Value);
            TestAssert.Equal(0, suite.ExitCode!.Value);
            TestAssert.True(suite.TemperatureChecks.Count > 0 && suite.EmiStart is not null && suite.EmiEnd is not null);
            TestAssert.True(suite.StandardOutputPath.Contains(Path.Combine("suites", suite.Phase, suite.Index.ToString("D2")), StringComparison.Ordinal));
        }
        string[] expectedArguments = ["benchmark", "monster", "--blender-version", "5.2.0", "--device-type", "CPU", "--json", "--verbosity", "3", "--blender-executable", trace.Blender!.ExecutablePath];
        var requests = run.Process.Requests.Where(request => request.Arguments[0] == "benchmark").ToArray();
        TestAssert.Equal(4, requests.Length);
        TestAssert.True(requests.All(request => request.Arguments.SequenceEqual(expectedArguments)));
        TestAssert.True(run.Process.Requests[1].Arguments.SequenceEqual(new[] { "scenes", "download", "monster", "--blender-version", "5.2.0" }));
        TestAssert.True(trace.TemperatureClose is { Ok: true } && trace.EmiCloseError is null);
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
        TestAssert.True(run.Process.Sessions.All(session => session.DisposeCount == 1));
    }

    private static async Task BlenderMonsterRepeatDiagnosticCancellationKeepsCompletedWarmup()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        run.Clock.OnDelay = () => { if (run.Trace!.Suites.Count == 2) cancellation.Cancel(); };
        var trace = await run.ExecuteAsync(cancellation.Token, monsterRepeatDiagnostic: true);
        AssertIncomplete(trace, run, 2);
        TestAssert.True(trace.Cancelled);
        TestAssert.Equal("diagnostic_warmup", trace.Suites[0].Phase);
        TestAssert.Equal("complete", trace.Suites[0].Status);
        TestAssert.Equal("monster", trace.Suites[0].Scenes.Single().Scene);
        TestAssert.Equal("diagnostic", trace.Suites[1].Phase);
        TestAssert.Equal(1, trace.Suites[1].Index);
        TestAssert.True(trace.Suites[1].TemperatureChecks.Count > 0);
        TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
        TestAssert.Equal(0, run.Process.Sessions[^1].ActiveProcessCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
    }

    private static async Task BlenderMonsterRepeatDiagnosticSafetyRejectionStopsSequence()
    {
        foreach (bool hotStart in new[] { true, false })
        {
            using var run = new TestRun();
            run.Pawn.TemperatureAtRead = index => hotStart ? 81 : index == 1 ? 65 : 85;
            var trace = await run.ExecuteAsync(monsterRepeatDiagnostic: true);
            AssertIncomplete(trace, run, 1);
            TestAssert.Equal("diagnostic_warmup", trace.Suites.Single().Phase);
            TestAssert.Equal(hotStart ? 2 : 3, run.Process.Sessions.Count);
            TestAssert.True(trace.Suites[0].Error!.Contains(hotStart ? "高于 80°C" : "停测线", StringComparison.Ordinal));
            if (!hotStart) TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
            TestAssert.Equal(1, run.Pawn.CloseCount);
            TestAssert.Equal(1, run.EmiDevice.DisposeCount);
        }
    }

    private static async Task BlenderMonsterRepeatDiagnosticOfficeIntervalBoundary()
    {
        foreach (int interval in new[] { 125, 126 })
        {
            using var run = new TestRun { ConfirmedProfile = "办公" };
            run.Wait = (_, token) => run.Clock.Wait(interval - 2, token);
            var trace = await run.ExecuteAsync(monsterRepeatDiagnostic: true);
            var suite = trace.Suites[0];
            TestAssert.Equal(TimeSpan.FromMilliseconds(interval), run.Clock.GetElapsedTime(
                suite.TemperatureChecks[1].Call!.BeforeTimestamp, suite.SafetyCheckTimings[2].DecisionTimestamp!.Value));
            if (interval == 125)
            {
                TestAssert.Equal("monster_repeat_diagnostic_completed", trace.Status);
                TestAssert.Equal(4, trace.Suites.Count);
                TestAssert.True(trace.Summary is null);
            }
            else
            {
                AssertIncomplete(trace, run, 1);
                TestAssert.True(suite.Error!.Contains("温控检查间隔超限", StringComparison.Ordinal));
                TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
            }
        }
    }

    private static async Task BlenderMonsterRepeatDiagnosticRejectsStaleTemperature()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Pawn.AdvanceOnRead = index => index == 2 ? 101 : 1;
        var trace = await run.ExecuteAsync(monsterRepeatDiagnostic: true);
        AssertIncomplete(trace, run, 1);
        TestAssert.Equal("diagnostic_warmup", trace.Suites.Single().Phase);
        TestAssert.True(trace.Errors.Any(error => error.Contains("样本", StringComparison.Ordinal)));
        TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
    }

    private static async Task BlenderMonsterRepeatDiagnosticCloseFailureCannotComplete()
    {
        foreach (string failure in new[] { "dts", "emi", "session" })
        {
            using var run = new TestRun();
            run.Pawn.CloseStatus = failure == "dts" ? unchecked((int)0xC0000001) : 0;
            run.EmiDevice.ThrowOnDispose = failure == "emi";
            run.Process.ThrowOnSessionDispose = failure == "session";
            var trace = await run.ExecuteAsync(monsterRepeatDiagnostic: true);
            AssertIncomplete(trace, run, failure == "session" ? 1 : 4);
            TestAssert.True(trace.Suites.All(suite => suite.Scenes.Single().Scene == "monster"));
            if (failure == "dts") TestAssert.True(trace.TemperatureClose is { Ok: false });
            if (failure == "emi") TestAssert.True(trace.EmiCloseError is not null);
            if (failure == "session") TestAssert.Equal("incomplete", trace.Suites.Single().Status);
            TestAssert.Equal(1, run.Pawn.CloseCount);
            TestAssert.Equal(1, run.EmiDevice.DisposeCount);
        }
    }

    private static async Task BlenderMonsterRepeatDiagnosticCleanupCancellationCannotComplete()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        run.EmiDevice.Observe = operation => { if (operation == "emi-close") cancellation.Cancel(); };
        var trace = await run.ExecuteAsync(cancellation.Token, monsterRepeatDiagnostic: true);
        AssertIncomplete(trace, run, 4);
        TestAssert.True(trace.Cancelled && trace.Suites.All(suite => suite.Status == "complete"));
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
    }

    private static async Task BlenderMonsterRepeatDiagnosticInvalidResultStopsSequence()
    {
        foreach (string output in new[] { "not-json", FakeProcess.SuiteJson(1, false),
            FakeProcess.SuiteJson(1, false, ["junkshop"]), FakeProcess.SuiteJson(1, false, ["monster", "monster"]) })
        {
            using var run = new TestRun();
            run.Process.BenchmarkStdout = output;
            var trace = await run.ExecuteAsync(monsterRepeatDiagnostic: true);
            AssertIncomplete(trace, run, 1);
            TestAssert.Equal("diagnostic_warmup", trace.Suites.Single().Phase);
            TestAssert.Equal(0, trace.Suites.Single().Scenes.Count);
            TestAssert.True(trace.Suites.Single().Error!.Contains("Blender result JSON rejected", StringComparison.Ordinal));
            TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
        }
    }

    private static async Task BlenderMonsterRepeatDiagnosticRejectsChecksumChange()
    {
        using var run = new TestRun();
        run.Process.ChangeSceneChecksumAtSuite = 2;
        var trace = await run.ExecuteAsync(monsterRepeatDiagnostic: true);
        AssertIncomplete(trace, run, 2);
        TestAssert.Equal("complete", trace.Suites[0].Status);
        TestAssert.True(trace.Suites[1].Error!.Contains("scene checksums changed", StringComparison.Ordinal));
        TestAssert.Equal(1, run.Process.Sessions[^1].TerminateCount);
    }

    private static async Task BlenderMonsterRepeatDiagnosticDoesNotRelaxLegacySceneRules()
    {
        foreach (bool singleSuite in new[] { false, true })
        {
            using var run = new TestRun();
            run.Process.BenchmarkStdout = FakeProcess.SuiteJson(1, false, ["monster"]);
            var trace = await run.ExecuteAsync(singleSuiteDiagnostic: singleSuite);
            AssertIncomplete(trace, run, 1);
            TestAssert.Equal(singleSuite ? "diagnostic" : "warmup", trace.Suites.Single().Phase);
            TestAssert.True(trace.Suites.Single().Error!.Contains("Blender result JSON rejected", StringComparison.Ordinal));
        }
    }

    private static void BlenderMonsterRepeatDiagnosticPrivateEntriesKeepReflectionContract()
    {
        foreach (string name in new[] { "CollectMonsterRepeatDiagnosticAsync", "CollectSingleSuiteDiagnosticAsync" })
        {
            var method = typeof(BlenderOpenDataCaptureEntry).GetMethod(name,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
                [typeof(BlenderOpenDataCaptureTrace), typeof(string), typeof(string), typeof(string), typeof(CancellationToken)]);
            TestAssert.True(method is not null && method.IsPrivate && method.ReturnType == typeof(Task));
        }
    }

    private static async Task BlenderSingleSuiteDiagnosticCompletesOnlyOneSuite()
    {
        using var run = new TestRun();
        run.EmiDevice.Observe = operation =>
        {
            if (operation == "emi-close")
                TestAssert.Equal("capture_incomplete", run.Trace!.Status);
        };
        var trace = await run.ExecuteAsync(singleSuiteDiagnostic: true);
        TestAssert.Equal("single_suite_diagnostic_completed", trace.Status);
        TestAssert.True(trace.Summary is null && trace.Errors.Count == 0 && !trace.Cancelled);
        var suite = trace.Suites.Single();
        TestAssert.Equal("diagnostic", suite.Phase);
        TestAssert.Equal(1, suite.Index);
        TestAssert.Equal("complete", suite.Status);
        TestAssert.True(suite.Scenes.Select(scene => scene.Scene).SequenceEqual(Scenes));
        TestAssert.Equal(3, suite.Scenes.Count);
        TestAssert.True(suite.Scenes.All(scene => scene.SamplesPerMinute > 0));
        TestAssert.Equal(3, run.Process.Sessions.Count);
        TestAssert.Equal(0, suite.ActiveProcessCount!.Value);
        TestAssert.Equal(0, suite.ExitCode!.Value);
        TestAssert.True(suite.TemperatureChecks.Count > 0 && suite.EmiStart is not null && suite.EmiEnd is not null);
        TestAssert.True(trace.TemperatureClose is { Ok: true } && trace.EmiCloseError is null);
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
    }

    private static async Task BlenderSingleSuiteDiagnosticCancellationKeepsPartialEvidence()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        run.Clock.OnDelay = cancellation.Cancel;
        var trace = await run.ExecuteAsync(cancellation.Token, singleSuiteDiagnostic: true);
        TestAssert.Equal("diagnostic", trace.Suites.Single().Phase);
        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Cancelled && trace.Suites[0].TemperatureChecks.Count > 0);
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
        TestAssert.Equal(0, run.Process.Sessions[^1].ActiveProcessCount);
    }

    private static async Task BlenderSingleSuiteDiagnosticSafetyRejectionCannotComplete()
    {
        foreach (bool hotStart in new[] { true, false })
        {
            using var run = new TestRun();
            run.Pawn.TemperatureAtRead = index => hotStart ? 81 : index == 1 ? 65 : 85;
            var trace = await run.ExecuteAsync(singleSuiteDiagnostic: true);
            TestAssert.Equal("diagnostic", trace.Suites.Single().Phase);
            AssertIncomplete(trace, run, 1);
            TestAssert.Equal(hotStart ? 2 : 3, run.Process.Sessions.Count);
            TestAssert.True(trace.Suites[0].TemperatureChecks.Count > 0);
        }
    }

    private static async Task BlenderSingleSuiteDiagnosticCloseFailureCannotComplete()
    {
        foreach (bool dtsFailure in new[] { true, false })
        {
            using var run = new TestRun();
            run.Pawn.CloseStatus = dtsFailure ? unchecked((int)0xC0000001) : 0;
            run.EmiDevice.ThrowOnDispose = !dtsFailure;
            var trace = await run.ExecuteAsync(singleSuiteDiagnostic: true);
            TestAssert.Equal("diagnostic", trace.Suites.First().Phase);
            AssertIncomplete(trace, run, 1);
            TestAssert.Equal(3, trace.Suites.Single().Scenes.Count);
            TestAssert.True(dtsFailure ? trace.TemperatureClose is { Ok: false } : trace.EmiCloseError is not null);
        }
    }

    private static async Task BlenderSingleSuiteDiagnosticCleanupCancellationCannotComplete()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        run.EmiDevice.Observe = operation => { if (operation == "emi-close") cancellation.Cancel(); };
        var trace = await run.ExecuteAsync(cancellation.Token, singleSuiteDiagnostic: true);
        TestAssert.Equal("diagnostic", trace.Suites.Single().Phase);
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.Cancelled && trace.Summary is null);
        TestAssert.Equal(3, trace.Suites.Single().Scenes.Count);
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
    }

    private static async Task BlenderSingleSuiteDiagnosticInvalidResultCannotComplete()
    {
        using var run = new TestRun();
        run.Process.BenchmarkStdout = "not-json";
        var trace = await run.ExecuteAsync(singleSuiteDiagnostic: true);
        TestAssert.Equal("diagnostic", trace.Suites.Single().Phase);
        AssertIncomplete(trace, run, 1);
        TestAssert.Equal(0, trace.Suites.Single().Scenes.Count);
    }

    private static async Task BlenderCaptureRunsFourWarmupAndThreeScoringSuites()
    {
        using var run = new TestRun();
        var trace = await run.ExecuteAsync();

        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.True(!trace.Cancelled && trace.Errors.Count == 0);
        TestAssert.Equal("Profile C", trace.ConfirmedProfile);
        TestAssert.Equal(2, trace.Preparation.Count);
        TestAssert.Equal(7, trace.Suites.Count);
        TestAssert.True(trace.Suites.Take(4).All(suite => suite.Phase == "warmup" && suite.Status == "complete"));
        TestAssert.True(trace.Suites.Skip(4).All(suite => suite.Phase == "scoring" && suite.Status == "complete"));
        TestAssert.True(trace.Suites.Take(4).Select(suite => suite.Index).SequenceEqual(new[] { 1, 2, 3, 4 }));
        TestAssert.True(trace.Suites.Skip(4).Select(suite => suite.Index).SequenceEqual(new[] { 1, 2, 3 }));
        TestAssert.True(trace.Suites.All(suite => suite.ActiveProcessCount == 0));
        TestAssert.True(trace.Suites.All(suite => suite.Scenes.Select(scene => scene.Scene).SequenceEqual(Scenes)));
        TestAssert.True(trace.Suites.All(suite => File.Exists(suite.StandardOutputPath) && File.Exists(suite.StandardErrorPath)));
        TestAssert.True(trace.Summary is not null);
        TestAssert.Equal(90d, trace.Summary!.SuiteTotals.MeanSamplesPerMinute);
        TestAssert.Equal(60d, trace.Summary.SuiteTotals.MinimumSamplesPerMinute);
        TestAssert.Equal(120d, trace.Summary.SuiteTotals.MaximumSamplesPerMinute);
        TestAssert.Equal(60d, trace.Summary.SuiteTotals.RangeSamplesPerMinute);
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
    }

    private static async Task BlenderCaptureUsesPinnedCommandsAndSceneOrder()
    {
        using var run = new TestRun();
        var trace = await run.ExecuteAsync();

        TestAssert.Equal("capture_completed", trace.Status);
        string blenderPath = Path.Combine(run.Root, ".tools", "b52", "blender.exe");
        if (!run.Process.Requests.Skip(2).All(request => request.Arguments.SequenceEqual(
            BenchmarkArguments.Concat(new[] { "--blender-executable", blenderPath }))))
            throw new InvalidOperationException("Benchmark commands must explicitly select the fixed b52 executable.");
        string cache = Path.Combine(run.Root, ".tools", "blender");
        TestAssert.Equal(cache, trace.Launcher!.CacheRoot);
        TestAssert.Equal(Path.Combine(cache, "local-launcher-offline-v1", "benchmark-launcher-cli.exe"), trace.Launcher.LauncherPath);
        TestAssert.Equal("3.3.0+b52.offline1", trace.Launcher.Version);
        TestAssert.Equal(Path.Combine(cache, "results", "run-01"), run.ResultDirectory);
        TestAssert.True(run.Process.Requests.All(request => request.CacheRoot == cache
            && request.ExecutablePath == trace.Launcher.LauncherPath
            && request.WorkingDirectory == Path.GetDirectoryName(trace.Launcher.LauncherPath)
            && request.StandardOutputPath.StartsWith(run.ResultDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            && request.StandardErrorPath.StartsWith(run.ResultDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)));
        TestAssert.Equal(blenderPath, trace.Blender!.ExecutablePath);
        TestAssert.Equal(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(blenderPath))), trace.Blender.Sha256);
        TestAssert.True(trace.Suites.All(suite => suite.BlenderExecutablePath == blenderPath
            && suite.BlenderSha256 == trace.Blender.Sha256 && suite.LauncherPath == trace.Launcher.LauncherPath
            && suite.LauncherVersion == "3.3.0+b52.offline1" && suite.LauncherSha256 == trace.Launcher.Sha256));
        TestAssert.True(BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency)));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        var recorded = manifest.RootElement.GetProperty("captureTrace");
        TestAssert.Equal("", manifest.RootElement.GetProperty("launcherUrl").GetString());
        TestAssert.Equal(blenderPath, recorded.GetProperty("blender").GetProperty("executablePath").GetString());
        TestAssert.Equal(trace.Blender.Sha256, recorded.GetProperty("blender").GetProperty("sha256").GetString());
        TestAssert.Equal(trace.Launcher.LauncherPath, recorded.GetProperty("launcher").GetProperty("launcherPath").GetString());
        TestAssert.Equal("3.3.0+b52.offline1", recorded.GetProperty("launcher").GetProperty("version").GetString());
        TestAssert.Equal(trace.Launcher.Sha256, recorded.GetProperty("launcher").GetProperty("sha256").GetString());
        TestAssert.Equal("blender_download", trace.Preparation[0].Stage);
        TestAssert.True(trace.Preparation[0].Arguments.SequenceEqual(new[] { "blender", "download", "5.2.0" }));
        TestAssert.Equal("scenes_download", trace.Preparation[1].Stage);
        TestAssert.True(trace.Preparation[1].Arguments.SequenceEqual(new[] { "scenes", "download", "monster", "junkshop", "classroom", "--blender-version", "5.2.0" }));
        TestAssert.True(run.Process.Requests.All(request => !request.Arguments.Contains("--submit") && !request.Arguments.Contains("login")));
        TestAssert.True(run.Process.Requests.All(request => request.StandardOutputPath != request.StandardErrorPath));
        TestAssert.True(trace.Suites.All(suite => suite.Scenes.Select(scene => scene.Scene).SequenceEqual(Scenes)));
        TestAssert.True(trace.Suites.Skip(1).All(suite => suite.Scenes.Select(scene => scene.SceneChecksum)
            .SequenceEqual(trace.Suites[0].Scenes.Select(scene => scene.SceneChecksum))));
    }

    private static async Task BlenderCaptureRejectsForeignBlenderPathBeforeBenchmark()
    {
        using var run = new TestRun();
        run.Runtime.BlenderPathOverride = Path.Combine(run.Root, ".tools", "blender", "runtime", "localappdata",
            "blender-benchmark-launcher", "blender-versions", "fixture", "blender.exe");
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.Equal(0, trace.Suites.Count);
        TestAssert.True(!run.Process.Requests.Any(request => request.Arguments[0] == "benchmark"));
    }

    private static async Task BlenderCaptureRejectsMismatchedBlenderIdentityBeforeBenchmark()
    {
        using var run = new TestRun();
        run.Runtime.BlenderHashOverride = new string('a', 64);
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.Errors.Any(error => error.Contains("SHA-256", StringComparison.Ordinal)));
        TestAssert.Equal(0, trace.Suites.Count);
        TestAssert.True(!run.Process.Requests.Any(request => request.Arguments[0] == "benchmark"));
    }

    private static async Task BlenderCaptureRejectsShortCopyReparseBeforeLauncherOrProcess()
    {
        using var run = new TestRun();
        string shortDirectory = Path.Combine(run.Root, ".tools", "b52");
        run.IsReparsePoint = path => path == shortDirectory;
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.Errors.Any(error => error.Contains("Reparse path", StringComparison.Ordinal)));
        TestAssert.Equal(0, run.Runtime.EnsureLauncherCount);
        TestAssert.Equal(0, run.Process.Requests.Count);
    }

    private static async Task BlenderCaptureStopsWhenShortCopyChangesDuringSuite()
    {
        using var run = new TestRun();
        run.Process.Observe = operation =>
        {
            if (operation == "start")
                File.WriteAllText(Path.Combine(run.Root, ".tools", "b52", "blender.exe"), "changed during suite");
        };
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.Equal(1, trace.Suites.Count);
        TestAssert.True(trace.Suites[0].Error!.Contains("SHA-256", StringComparison.Ordinal));
        TestAssert.True(trace.Summary is null);
    }

    private static async Task BlenderCaptureRejectsMismatchedLauncherCacheBeforeProcess()
    {
        using var run = new TestRun();
        run.Runtime.CacheRootOverride = Path.Combine(run.Root, ".tools", "blender", "wrong-cache");
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 0);
        TestAssert.Equal(1, run.Runtime.EnsureLauncherCount);
        TestAssert.True(trace.Errors.Any(error => error.Contains("cache root does not match", StringComparison.Ordinal)));
        TestAssert.Equal(0, run.Process.Requests.Count);
        TestAssert.True(trace.TemperatureOpen is null && trace.EmiOpenStatus is null);
    }

    private static async Task BlenderCaptureSummarizesScoringRunsOnly()
    {
        using var run = new TestRun();
        var trace = await run.ExecuteAsync();

        var summary = trace.Summary!;
        var monster = summary.SceneScores["monster"];
        TestAssert.Equal(20d, monster.MeanSamplesPerMinute);
        TestAssert.Equal(10d, monster.MinimumSamplesPerMinute);
        TestAssert.Equal(30d, monster.MaximumSamplesPerMinute);
        TestAssert.Equal(20d, monster.RangeSamplesPerMinute);
        var junkshop = summary.SceneScores["junkshop"];
        TestAssert.Equal(30d, junkshop.MeanSamplesPerMinute);
        TestAssert.Equal(20d, junkshop.MinimumSamplesPerMinute);
        TestAssert.Equal(40d, junkshop.MaximumSamplesPerMinute);
        var classroom = summary.SceneScores["classroom"];
        TestAssert.Equal(40d, classroom.MeanSamplesPerMinute);
        TestAssert.Equal(30d, classroom.MinimumSamplesPerMinute);
        TestAssert.Equal(50d, classroom.MaximumSamplesPerMinute);
        TestAssert.Equal(90d, summary.SuiteTotals.MeanSamplesPerMinute);
        TestAssert.Equal(60d, summary.SuiteTotals.RangeSamplesPerMinute);
        TestAssert.True(trace.Suites.Take(4).All(suite => suite.TotalSamplesPerMinute == 600));
    }

    private static async Task BlenderCaptureStopsWhenSceneChecksumsChange()
    {
        using var run = new TestRun();
        run.Process.ChangeSceneChecksumAtSuite = 2;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 2);
        TestAssert.True(trace.Errors.Any(error => error.Contains("checksums", StringComparison.OrdinalIgnoreCase)));
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
    }

    private static async Task BlenderCaptureRejectsStartingTemperatureAbove80()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Pawn.TemperatureAtRead = _ => 81;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.Equal(0, run.Process.Requests.Count(request => request.Arguments.FirstOrDefault() == "benchmark"));
        TestAssert.True(trace.Suites[0].TemperatureChecks.Any(reading => reading.TemperatureCelsius == 81));
        TestAssert.True(trace.Suites[0].Error!.Contains("高于 80°C", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureRejectsUnexpectedDtsTarget()
    {
        using var run = new TestRun();
        run.Pawn.TargetCelsius = 99;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 0);
        TestAssert.True(trace.Errors.Any(error => error.Contains("100°C", StringComparison.Ordinal)));
        TestAssert.Equal(0, run.Process.Requests.Count(request => request.Arguments.FirstOrDefault() == "benchmark"));
    }

    private static async Task BlenderCaptureStopsAt85AndTerminatesTheJob()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Pawn.TemperatureAtRead = index => index == 2 ? 85 : 65;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Suites[0].TemperatureChecks.Any(reading => reading.TemperatureCelsius == 85));
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
        TestAssert.True(trace.Suites[0].Error!.Contains("停测线", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureRejectsStaleTemperature()
    {
        using var run = new TestRun { ConfirmedProfile = "办公" };
        run.Pawn.AdvanceOnRead = index => index == 2 ? 101 : 1;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Errors.Any(error => error.Contains("样本", StringComparison.Ordinal)));
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
        var suite = trace.Suites.Single();
        TestAssert.Equal(TimeSpan.FromMilliseconds(101), run.Clock.GetElapsedTime(
            suite.TemperatureChecks[1].Call!.BeforeTimestamp, suite.SafetyCheckTimings[1].DecisionTimestamp!.Value));
        TestAssert.True(!suite.Error!.Contains("间隔超限", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureRejectsFailedTemperatureRead()
    {
        using var run = new TestRun();
        run.Pawn.FailPackageReadAt = 2;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Suites[0].TemperatureChecks.Any(reading => !reading.Ok));
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
    }

    private static async Task BlenderCaptureStopsWhenAcPowerIsLost()
    {
        using var run = new TestRun();
        int benchmarkChecks = 0;
        run.OnAc = () => run.Process.CurrentKind != "benchmark" || ++benchmarkChecks == 1;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Suites[0].AcChecks.Any(check => !check.OnAc));
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
    }

    private static async Task BlenderCaptureRejectsRedirectedLocalAppDataReparseBeforeLauncherOrProcess()
    {
        using var run = new TestRun();
        string versionRoot = Path.Combine(run.Root, ".tools", "q", "blender-benchmark-launcher", "blender-versions");
        run.IsReparsePoint = path => string.Equals(Path.GetFullPath(path),
            Path.GetFullPath(versionRoot), StringComparison.OrdinalIgnoreCase);

        var trace = await run.ExecuteAsync();

        bool rejectedCachePath = trace.Errors.Any(error => error.Contains("Reparse path", StringComparison.Ordinal));
        if (trace.Status != "capture_incomplete" || !rejectedCachePath
            || run.Runtime.EnsureLauncherCount != 0 || run.Process.Requests.Count != 0)
            throw new InvalidOperationException($"Expected cache reparse preflight to reject before launcher/process; status={trace.Status}, rejected={rejectedCachePath}, EnsureLauncher calls={run.Runtime.EnsureLauncherCount}, child starts={run.Process.Requests.Count}.");
    }

    private static async Task BlenderCaptureRejectsResultsInShortCacheBeforePreparation()
    {
        using var run = new TestRun();
        run.ResultDirectory = Path.Combine(run.Root, ".tools", "q", "results", "misplaced");
        var trace = await run.ExecuteAsync();
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.Errors.Any(error => error.Contains("Result directory must remain", StringComparison.Ordinal)));
        TestAssert.True(!Directory.Exists(run.ResultDirectory) && run.Runtime.EnsureLauncherCount == 0 && run.Process.Requests.Count == 0);
    }

    private static async Task BlenderCaptureRejectsEmiInitializationFailure()
    {
        using var run = new TestRun { EmiOpenStatus = ControlStatus.Unavailable };
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 0);
        TestAssert.Equal(ControlStatus.Unavailable, trace.EmiOpenStatus);
        TestAssert.Equal(0, run.Process.Requests.Count(request => request.Arguments.FirstOrDefault() == "benchmark"));
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static async Task BlenderCapturePreservesEmiReadFailure()
    {
        using var run = new TestRun();
        run.EmiDevice.FailMeasurementAt = 1;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Suites[0].EmiStart is null);
        TestAssert.True(trace.Suites[0].EmiStartError is not null);
        TestAssert.Equal(0, run.Process.Requests.Count(request => request.Arguments.FirstOrDefault() == "benchmark"));
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
    }

    private static async Task BlenderCaptureTerminatesAfterEmiEndFailure()
    {
        using var run = new TestRun();
        run.EmiDevice.FailMeasurementAt = 2;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Suites[0].EmiEndError is not null);
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
        TestAssert.Equal(0, run.Process.Sessions[^1].ActiveProcessCount);
    }

    private static async Task BlenderCaptureWithholdsSummaryAfterEmiCloseFailure()
    {
        using var run = new TestRun();
        run.EmiDevice.ThrowOnDispose = true;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 7);
        TestAssert.True(trace.EmiCloseError is not null);
        TestAssert.Equal(1, run.EmiDevice.DisposeCount);
    }

    private static async Task BlenderCaptureWithholdsSummaryAfterDtsCloseFailure()
    {
        using var run = new TestRun();
        run.Pawn.CloseStatus = unchecked((int)0xC0000001);
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 7);
        TestAssert.True(trace.TemperatureClose is { Ok: false });
    }

    private static async Task BlenderCaptureRejectsNonzeroProcessExit()
    {
        using var run = new TestRun();
        const string stderr = "Blender 5.2.0\r\nFixture render initialization failed: 诊断 {detail}.\r\n";
        run.Process.BenchmarkStdout = "[]";
        run.Process.BenchmarkStderr = stderr;
        run.Process.ExitCodeForBenchmark = 7;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        var suite = trace.Suites.Single();
        TestAssert.Equal(7, suite.ExitCode);
        TestAssert.Equal("[]", File.ReadAllText(suite.StandardOutputPath));
        TestAssert.Equal(stderr, File.ReadAllText(suite.StandardErrorPath));
        TestAssert.Equal(1, run.Process.Requests.Count(request => request.Arguments.FirstOrDefault() == "benchmark"));
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);

        bool completed = BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency));
        TestAssert.True(!completed && trace.Summary is null);
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        var capture = manifest.RootElement.GetProperty("captureTrace");
        TestAssert.Equal("capture_incomplete", capture.GetProperty("status").GetString());
        TestAssert.Equal(JsonValueKind.Null, capture.GetProperty("summary").ValueKind);
        TestAssert.Equal(1, capture.GetProperty("suites").GetArrayLength());
        var evidence = manifest.RootElement.GetProperty("evidenceFiles").EnumerateArray()
            .Single(file => file.GetProperty("role").GetString() == "suite:warmup:1:stderr");
        string relativePath = Path.GetRelativePath(run.ResultDirectory, suite.StandardErrorPath);
        byte[] expectedBytes = Encoding.UTF8.GetBytes(stderr);
        string expectedHash = Convert.ToHexString(SHA256.HashData(expectedBytes));
        TestAssert.Equal(relativePath, evidence.GetProperty("path").GetString());
        TestAssert.True(evidence.GetProperty("exists").GetBoolean());
        TestAssert.Equal((long)expectedBytes.Length, evidence.GetProperty("sizeBytes").GetInt64());
        TestAssert.Equal(expectedHash, evidence.GetProperty("sha256").GetString());
        TestAssert.Equal(JsonValueKind.Null, evidence.GetProperty("error").ValueKind);
        TestAssert.Equal(stderr, File.ReadAllText(suite.StandardErrorPath));
        string log = File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.LogFileName));
        TestAssert.True(log.Contains($"suite:warmup:1:stderr | {relativePath} | 存在=True | {expectedBytes.Length} 字节 | SHA-256={expectedHash}", StringComparison.Ordinal));
    }

    private static async Task BlenderCaptureCancelsAndTerminatesTheJob()
    {
        using var run = new TestRun();
        using var cancellation = new CancellationTokenSource();
        run.Clock.OnDelay = cancellation.Cancel;
        var trace = await run.ExecuteAsync(cancellation.Token);

        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Cancelled);
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
        TestAssert.Equal(0, run.Process.Sessions[^1].ActiveProcessCount);
    }

    private static async Task BlenderCaptureStopsAfterInvalidFirstJson()
    {
        using var run = new TestRun();
        run.Process.BenchmarkStdout = "prefix\n[]";
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.Equal("prefix\n[]", File.ReadAllText(trace.Suites[0].StandardOutputPath));
        TestAssert.Equal(1, run.Process.Requests.Count(request => request.Arguments.FirstOrDefault() == "benchmark"));
    }

    private static async Task BlenderCaptureStopsWhenBlenderCannotBeResolved()
    {
        using var run = new TestRun();
        run.Runtime.MissingAfterInspectCount = 2;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.True(trace.Blender is not null);
        TestAssert.True(trace.Errors.Any(error => error.Contains("Blender", StringComparison.OrdinalIgnoreCase)));
        TestAssert.Equal(1, run.Process.Requests.Count(request => request.Arguments.FirstOrDefault() == "benchmark"));
    }

    private static async Task BlenderCaptureDoesNotPublishWhenChildrenRemainActive()
    {
        using var run = new TestRun();
        run.Process.ActiveChildrenForBenchmark = 2;
        run.Process.LeaveChildrenAfterTermination = true;
        var trace = await run.ExecuteAsync();

        AssertIncomplete(trace, run, 1);
        TestAssert.True(run.Process.Sessions[^1].TerminateCount > 0);
        TestAssert.True(run.Process.Sessions[^1].ActiveProcessCount is null or > 0);
        TestAssert.True(trace.Errors.Count > 0);
    }

    private static void AssertIncomplete(BlenderOpenDataCaptureTrace trace, TestRun run, int suiteCount)
    {
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.Errors.Count > 0 || trace.Cancelled);
        TestAssert.Equal(suiteCount, trace.Suites.Count);
        TestAssert.True(trace.Summary is null);
        TestAssert.True(trace.Suites.All(suite => suite.Status != "complete" || suite.ActiveProcessCount == 0));
        TestAssert.True(run.Process.Requests.Where(request => request.Arguments.FirstOrDefault() == "benchmark")
            .Count() <= suiteCount);
    }

    private static async Task BlenderCaptureShortScenesArePreparedBeforeHardware()
    {
        using var run = new TestRun();
        run.Process.BeforePreparation = _ =>
        {
            foreach (string package in run.ScenePackages)
                TestAssert.True(Directory.Exists(Path.Combine(package, "classroom")) && !Directory.Exists(Path.Combine(package, "s")));
        };
        int acChecks = 0;
        run.OnAc = () =>
        {
            if (++acChecks == 2)
            {
                TestAssert.Equal(2, run.Process.Requests.Count);
                foreach (string package in run.ScenePackages)
                    if (!File.Exists(Path.Combine(package, "s", "main.blend")) || Directory.Exists(Path.Combine(package, "classroom")))
                        throw new InvalidOperationException("Scene must load from s/main.blend before hardware opens.");
            }
            return true;
        };
        var trace = await run.ExecuteAsync();
        if (trace.Status != "capture_completed") throw new InvalidOperationException(string.Join("\n", trace.Errors));
        foreach (string package in run.ScenePackages)
        {
            string key = Path.GetFileName(package);
            TestAssert.Equal("valid scene", File.ReadAllText(Path.Combine(package, "valid.launcher")));
            TestAssert.Equal("scene " + key, File.ReadAllText(Path.Combine(package, "s", "main.blend")));
            TestAssert.Equal("library " + key, File.ReadAllText(Path.Combine(package, "s", "lib", "officeSupplies.blend")));
        }
        TestAssert.True(BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency)));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        var scenes = manifest.RootElement.GetProperty("captureTrace").GetProperty("benchmarkScenes").EnumerateArray().ToArray();
        TestAssert.Equal(3, scenes.Length);
        foreach (string package in run.ScenePackages)
        {
            string key = Path.GetFileName(package);
            var scene = scenes.Single(item => item.GetProperty("cacheKey").GetString() == key);
            TestAssert.Equal(Path.Combine(package, "s", "main.blend"), scene.GetProperty("entryPoint").GetString());
            var files = scene.GetProperty("files").EnumerateArray().ToArray();
            TestAssert.Equal(2, files.Length);
            foreach (var (relative, content) in new[] { ("main.blend", "scene " + key), ("lib/officeSupplies.blend", "library " + key) })
            {
                string path = Path.Combine(package, "s", relative.Replace('/', Path.DirectorySeparatorChar));
                var file = files.Single(item => item.GetProperty("path").GetString() == path);
                byte[] bytes = Encoding.UTF8.GetBytes(content);
                TestAssert.Equal((long)bytes.Length, file.GetProperty("sizeBytes").GetInt64());
                TestAssert.Equal(Convert.ToHexString(SHA256.HashData(bytes)), file.GetProperty("sha256").GetString());
            }
        }
    }

    private static async Task BlenderCaptureShortScenesRejectBeforeHardware()
    {
        foreach (string problem in new[] { "missing-entry", "reparse" })
        {
            using var run = new TestRun();
            string source = Path.Combine(run.ScenePackages[^1], "classroom");
            if (problem == "missing-entry") File.Delete(Path.Combine(source, "main.blend"));
            else run.Runtime.SceneIsLink = path => path == Path.Combine(source, "lib", "officeSupplies.blend");
            var trace = await run.ExecuteAsync();
            AssertIncomplete(trace, run, 0);
            TestAssert.True(trace.TemperatureOpen is null && trace.EmiOpenStatus is null && trace.BenchmarkScenes is null);
            TestAssert.Equal(2, run.Process.Requests.Count);
            foreach (string package in run.ScenePackages)
                TestAssert.True(Directory.Exists(Path.Combine(package, "classroom")) && !Directory.Exists(Path.Combine(package, "s")));
        }
    }
    private static async Task BlenderCaptureShortScriptIsPreparedBeforeHardwareAndRecorded()
    {
        using var run = new TestRun();
        string source = Path.Combine(run.ScriptPackage, "blender_benchmark_script-3.1.2");
        string target = Path.Combine(run.ScriptPackage, "s");
        run.Process.BeforePreparation = _ =>
        {
            if (!Directory.Exists(source) || Directory.Exists(target))
                throw new InvalidOperationException("Script must remain in its original directory until both preparation commands finish.");
        };
        int acChecks = 0;
        run.OnAc = () =>
        {
            if (++acChecks == 2)
            {
                TestAssert.Equal(2, run.Process.Requests.Count);
                if (!File.Exists(Path.Combine(target, "main.py")) || Directory.Exists(source))
                    throw new InvalidOperationException("Script must be shortened after both preparation commands and before hardware opens.");
            }
            return true;
        };
        var trace = await run.ExecuteAsync();
        if (trace.Status != "capture_completed") throw new InvalidOperationException(string.Join("\n", trace.Errors));
        TestAssert.True(File.Exists(Path.Combine(run.ScriptPackage, "valid.launcher")));
        TestAssert.Equal("print('fixture')", File.ReadAllText(Path.Combine(target, "main.py")));
        TestAssert.Equal("fixture resource", File.ReadAllText(Path.Combine(target, "data", "table.bin")));
        TestAssert.True(BlenderOpenDataCaptureLog.Write(trace, run.ResultDirectory,
            new(trace.StartedUtc, trace.EndedUtc, 1000, run.Clock.GetTimestamp(), run.Clock.TimestampFrequency)));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(run.ResultDirectory, BlenderOpenDataCaptureLog.ManifestFileName)));
        var script = manifest.RootElement.GetProperty("captureTrace").GetProperty("benchmarkScript");
        TestAssert.Equal(Path.Combine(target, "main.py"), script.GetProperty("entryPoint").GetString());
        TestAssert.Equal(new string('a', 64), script.GetProperty("cacheKey").GetString());
        var files = script.GetProperty("files").EnumerateArray().ToArray();
        TestAssert.Equal(3, files.Length);
        foreach (var pair in new[] { ("main.py", "print('fixture')"), ("vendor/helper.py", "# fixture"), ("data/table.bin", "fixture resource") })
        {
            string path = Path.Combine(target, pair.Item1.Replace('/', Path.DirectorySeparatorChar));
            var entry = files.Single(file => file.GetProperty("path").GetString() == path);
            byte[] bytes = Encoding.UTF8.GetBytes(pair.Item2);
            TestAssert.Equal((long)bytes.Length, entry.GetProperty("sizeBytes").GetInt64());
            TestAssert.Equal(Convert.ToHexString(SHA256.HashData(bytes)), entry.GetProperty("sha256").GetString());
        }
    }

    private static async Task BlenderCaptureShortScriptRejectsInvalidCacheBeforeHardware()
    {
        foreach (string problem in new[] { "missing-marker", "missing-entry", "multiple-entry", "target-directory", "target-file", "multiple-packages" })
        {
            using var run = new TestRun();
            string source = Path.Combine(run.ScriptPackage, "blender_benchmark_script-3.1.2");
            if (problem == "missing-marker") File.Delete(Path.Combine(run.ScriptPackage, "valid.launcher"));
            if (problem == "missing-entry") File.Delete(Path.Combine(source, "main.py"));
            if (problem == "multiple-entry")
            {
                Directory.CreateDirectory(Path.Combine(run.ScriptPackage, "other"));
                File.WriteAllText(Path.Combine(run.ScriptPackage, "other", "main.py"), "# second entry");
            }
            if (problem == "target-directory") Directory.CreateDirectory(Path.Combine(run.ScriptPackage, "s"));
            if (problem == "target-file") File.WriteAllText(Path.Combine(run.ScriptPackage, "s"), "keep collision");
            if (problem == "multiple-packages") CreateScriptPackage(Path.GetDirectoryName(run.ScriptPackage)!, new string('b', 64));
            var trace = await run.ExecuteAsync();
            if (trace.Status != "capture_incomplete" || trace.TemperatureOpen is not null || trace.EmiOpenStatus is not null)
                throw new InvalidOperationException($"Invalid script cache ({problem}) must stop before hardware: {trace.Status}.");
            TestAssert.Equal(2, run.Process.Requests.Count);
            TestAssert.Equal(0, trace.Suites.Count);
            TestAssert.True(trace.Errors.Count > 0 && trace.Summary is null && Directory.Exists(source));
            foreach (string package in run.ScenePackages)
                TestAssert.True(Directory.Exists(Path.Combine(package, "classroom")) && !Directory.Exists(Path.Combine(package, "s")));
        }
    }

    private static async Task BlenderCaptureShortScriptIsNotMovedAfterPreparationFailure()
    {
        foreach (string stage in new[] { "blender_download", "scenes_download" })
        {
            using var run = new TestRun();
            run.Process.FailedPreparationStage = stage;
            var trace = await run.ExecuteAsync();
            TestAssert.Equal("capture_incomplete", trace.Status);
            TestAssert.True(trace.TemperatureOpen is null && trace.EmiOpenStatus is null);
            TestAssert.True(Directory.Exists(Path.Combine(run.ScriptPackage, "blender_benchmark_script-3.1.2")));
            TestAssert.True(!Directory.Exists(Path.Combine(run.ScriptPackage, "s")));
            TestAssert.Equal(stage == "blender_download" ? 1 : 2, run.Process.Requests.Count);
            TestAssert.True(trace.Preparation[^1].ExitCode == 9 && trace.Suites.Count == 0);
            foreach (string package in run.ScenePackages)
                TestAssert.True(Directory.Exists(Path.Combine(package, "classroom")) && !Directory.Exists(Path.Combine(package, "s")));
        }
    }

    private static string CreateScriptPackage(string parent, string key)
    {
        string package = Path.Combine(parent, key);
        string source = Path.Combine(package, "blender_benchmark_script-3.1.2");
        Directory.CreateDirectory(Path.Combine(source, "vendor"));
        Directory.CreateDirectory(Path.Combine(source, "data"));
        File.WriteAllText(Path.Combine(package, "valid.launcher"), "");
        File.WriteAllText(Path.Combine(source, "main.py"), "print('fixture')");
        File.WriteAllText(Path.Combine(source, "vendor", "helper.py"), "# fixture");
        File.WriteAllText(Path.Combine(source, "data", "table.bin"), "fixture resource");
        return package;
    }

    internal static (int ExitCode, BlenderOpenDataCaptureTrace Trace, string Manifest, string[][] Commands)
        CaptureStageFixture(string workspace, string[] args, Guid captureId, string failure = "")
    {
        // Keep the synthetic manifest for the report CLI to read back.
        var run = new TestRun(workspaceRoot: workspace);
        string calibration = Path.Combine(workspace, ".tools", "main-measurement-2026-11-20", "cpu-calibration");
        Directory.CreateDirectory(calibration);
        using var cancellation = new CancellationTokenSource();
        if (failure == "cancel") run.Clock.OnDelay = cancellation.Cancel;
        if (failure == "invalid-result") run.Process.BenchmarkStdout = "[]";
        BlenderOpenDataCaptureTrace? observed = null;
        string? result = null;
        int exit = BlenderOpenDataCaptureEntry.Run(args, calibration, async (trace, root, directory, _) =>
        {
            observed = trace;
            result = directory;
            var reader = new DtsReader(run.Pawn, [1, 2, 3], run.Clock);
            await BlenderOpenDataCapture.ExecuteAsync(trace, reader, run.Clock, () => true,
                () => EmiCpuPowerReader.Open(run.EmiDevice, run.Clock), run.Process, run.Runtime,
                trace.ConfirmedProfile!, root, directory, cancellation.Token, BlenderCaptureMode.Reference,
                wait: run.Clock.Wait, getOsThreadId: () => 4242);
            if (failure == "exception") throw new IOException("Synthetic stage exception after capture.");
            if (failure == "cancel-after-complete") trace.Cancelled = true;
            if (failure == "log-collision") File.WriteAllText(Path.Combine(directory, BlenderOpenDataCaptureLog.LogFileName), "keep existing log");
        }, () => captureId, _ => false);
        return (exit, observed!, Path.Combine(result!, BlenderOpenDataCaptureLog.ManifestFileName),
            run.Process.Requests.Select(request => request.Arguments.ToArray()).ToArray());
    }

    internal static int CaptureGaming75Fixture(Guid runId, Guid captureId, GamePl1SettingsEvidence settings,
        Action<BlenderOpenDataCaptureTrace, string?> completed, CancellationToken token,
        GamingScoreFault fault, Func<BlenderOpenDataSuiteTrace, int>? temperature, bool holdSecondScoringRound)
    {
        // Leave room for the scene package checksums under the launcher's 260-character path limit.
        string workspace = TestData.WorkspacePath(Path.Combine(".test-data", "g", captureId.ToString("N")[..12]));
        var run = new TestRun(workspaceRoot: workspace, scoreSceneKeys: true) { Gaming75 = true };
        var time = holdSecondScoringRound ? (TimeProvider)run.Clock : TimeProvider.System;
        run.Clock.TimestampUnitsPerMillisecond = 10_000;
        run.Pawn.AdvanceOnRead = _ => 0;
        if (temperature is not null) run.Pawn.TemperatureAtRead = _ => temperature(run.Trace!.Suites[^1]);
        run.Process.CompleteBenchmarkOnDelay = false;
        run.Wait = (remaining, stop) =>
        {
            if (holdSecondScoringRound) run.Clock.Advance(remaining);
            else if (stop.WaitHandle.WaitOne(remaining)) return true;
            var suite = run.Trace!.Suites[^1];
            double duration = holdSecondScoringRound && suite is { Phase: "scoring", Index: 2 } ? 11_000 : 40;
            if (time.GetElapsedTime(suite.TemperatureChecks[1].Call!.AfterTimestamp).TotalMilliseconds >= duration)
                run.Process.Sessions[^1].Complete();
            return false;
        };
        var stdout = System.Text.Json.Nodes.JsonNode.Parse(FakeProcess.SuiteJson(1, false))!.AsArray();
        for (int i = 0; i < stdout.Count; i++)
        {
            var stats = stdout[i]!["stats"]!;
            stats["number_of_samples"] = i + 1;
            stats["time_for_samples"] = 0.01;
            stats["samples_per_minute"] = 6000 * (i + 1);
        }
        run.Process.BenchmarkStdout = stdout.ToJsonString();
        string calibration = Path.Combine(workspace, ".tools", "main-measurement-2026-11-20", "cpu-calibration");
        Directory.CreateDirectory(calibration);
        string binary = BlenderPaths.ScoreBlenderExecutable(BlenderPaths.CacheDirectory(workspace));
        Directory.CreateDirectory(Path.GetDirectoryName(binary)!);
        File.Copy(BlenderPaths.ScoreBlenderExecutable(BlenderPaths.CacheDirectory(JsonStore.AllowedWorkspaceRoot)), binary);
        try
        {
            return BlenderOpenDataCaptureEntry.RunGaming75(runId, captureId, settings, completed, token, calibration,
                async (trace, _, directory, stop) =>
                {
                    run.ResultDirectory = directory;
                    run.ConfirmedProfile = trace.ConfirmedProfile!;
                    run.Runtime.ScoreClock = trace.StageContext!.ScoreClock;
                    await run.ExecuteAsync(stop, trace: trace, time: time);
                    // Only the ten-second thermal replay uses virtual QPC ticks with the diagnostic clock's frequency.
                    if (holdSecondScoringRound) trace.TimestampSource = BlenderSceneTiming.SystemClock;
                    await AttachGamingScoreFixtureAsync(trace, fault);
                }, BlenderPaths.IsLink);
        }
        finally { File.Delete(binary); }
    }

    private static async Task AttachGamingScoreFixtureAsync(BlenderOpenDataCaptureTrace trace, GamingScoreFault fault)
    {
        ProcessorAddress processor = new(0, 0);
        var counters = new BlenderRawCounterTrace { Ok = true };
        counters.LogicalProcessors.Add(processor);
        trace.RenderTelemetry = new() { Launcher = trace.Launcher!, Script = trace.BenchmarkScript!, Counters = counters };
        long hz = trace.TimestampFrequency;
        TestAssert.Equal(10_000_000L, hz);
        static string Seconds(long qpc) => ((double)(qpc * 100) * 1e-9).ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var suite in trace.Suites.Where(s => s is { Phase: "scoring", Status: "complete" }))
        {
            string pipe = $"PerformanceTuner.Render.{trace.StageContext!.RunId:D}.{trace.CaptureId:D}.{suite.Phase}.{suite.Index}.{Guid.NewGuid():N}";
            suite.RenderPipeName = pipe;
            suite.RenderWindows = [];
            var blocks = new List<string>();
            long postLaunch = suite.TemperatureChecks[1].Call!.AfterTimestamp;
            for (int i = 0; i < suite.Scenes.Count; i++)
            {
                var scene = suite.Scenes[i];
                int pid = suite.Index * 100 + i + 1;
                bool lastScene = suite.Index == 3 && scene.Scene == "classroom";
                string path = trace.BenchmarkScenes!.Single(s => s.CacheKey == scene.SceneChecksum).EntryPoint;
                var call = new BlenderScoreCall(trace.StageContext.RunId, trace.CaptureId!.Value, suite.Phase, suite.Index, pipe, scene.SceneChecksum, pid);
                long start = postLaunch + (13 * i + 2) * (hz / 1000), end = start + hz / 100;
                long renderStart = start - hz / 1000, renderEnd = end + hz / 1000;
                var window = new BlenderRenderWindow { Call = call, Scene = scene.Scene, SceneCacheKey = scene.SceneChecksum, ScenePath = path,
                    ProcessId = pid, TimestampFrequency = hz, BeginReceivedTimestamp = renderStart - 4 };
                long received = renderEnd + 1;
                BlenderRenderSample Sample(bool before)
                {
                    long tick = before ? renderStart - 3 : received + 3;
                    long energy = before ? renderStart - 1 : received + 1;
                    var utc = suite.StartedUtc.AddTicks(tick - suite.StartedTimestamp);
                    var frame = new CpuCounterFrame { Aperf = new("read_msr", 0, tick, tick, hz, utc, utc, 0xE8, 1, 1),
                        Mperf = new("read_msr", 0, tick, tick, hz, utc, utc, 0xE7, 1, 1) };
                    return new(new EmiCpuEnergyReading((ulong)energy * 1000, (ulong)energy, energy, energy), null,
                        new(true, [], tick, tick, hz, utc, utc, [new(processor, frame, [])]));
                }
                string message = JsonSerializer.Serialize(new { kind = "end", pid, frequency = hz, scenePath = path,
                    startedTimestamp = renderStart, endedTimestamp = renderEnd, succeeded = true });
                using var peer = new SyntheticRenderPeer(Encoding.UTF8.GetBytes(message + "\n"));
                await BlenderRenderPipe.CompleteWindowAsync(peer, window, new RenderReceiptClock(received, hz), Sample, CancellationToken.None);
                TestAssert.True(window.End!.Counters.EndedTimestamp <= suite.TemperatureChecks[^1].Call!.BeforeTimestamp);
                if (lastScene && fault == GamingScoreFault.MissingCounterRead) window.End = null;
                if (lastScene && fault == GamingScoreFault.LateCounterRead) window.Start = window.End;
                suite.RenderWindows.Add(window);
                string label = JsonSerializer.Serialize(new { pipe, pid, scenePath = path });
                blocks.Add($"benchmark.go:154: arguments: [--background --engine CYCLES {path} --python {trace.RenderTelemetry.Script.EntryPoint} -- --device-type CPU]");
                blocks.Add("BLENDER: PT_SCORE_CALL_BEGIN_V1 " + label);
                blocks.Add($"BLENDER: | PT_SCORE_CLOCK_V1 phase=begin pid={pid} qpf={hz} before={renderStart} now_s={Seconds(renderStart)} after={renderStart}");
                blocks.Add("BLENDER: | Render Scheduler Summary");
                blocks.Add($"BLENDER: | Rendered {scene.NumberOfSamples} samples in 0.010000 seconds");
                if (!lastScene || fault != GamingScoreFault.MissingMarker)
                    blocks.Add($"BLENDER: | PT_SCORE_WINDOW_V1 samples={scene.NumberOfSamples} start_s={Seconds(start)} end_s={Seconds(end)}");
                blocks.Add($"BLENDER: | PT_SCORE_CLOCK_V1 phase=end pid={pid} qpf={hz} before={renderEnd} now_s={Seconds(renderEnd)} after={renderEnd}");
                blocks.Add("BLENDER: PT_SCORE_CALL_END_V1 " + label);
            }
            string stderr = string.Join('\n', blocks);
            File.WriteAllText(suite.StandardErrorPath, stderr);
            BlenderSceneTiming.Attach(trace, suite, stderr);
            if (suite.Index == 3 && fault == GamingScoreFault.PreviousRoundTiming)
            {
                var previous = trace.Suites.Single(s => s is { Phase: "scoring", Index: 2 });
                suite.Scenes[^1] = suite.Scenes[^1] with { ScoreTiming = previous.Scenes.Single(s => s.Scene == "classroom").ScoreTiming };
            }
        }
    }

    private sealed class RenderReceiptClock(long received, long frequency) : TimeProvider
    {
        public override long GetTimestamp() => received;
        public override long TimestampFrequency => frequency;
    }

    private sealed class SyntheticRenderPeer(byte[] endMessage) : MemoryStream(endMessage, writable: false)
    {
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> acknowledgement, CancellationToken token = default) => ValueTask.CompletedTask;
    }

    private sealed class TestRun : IDisposable
    {
        private const string FixtureDirectory = ".test-data/blender-capture";
        private readonly string _root;
        public FakeClock Clock { get; } = new();
        public FakePawnIo Pawn { get; }
        public FakeEmiDevice EmiDevice { get; }
        public FakeRuntime Runtime { get; }
        public FakeProcess Process { get; }
        public Func<bool> OnAc { get; set; } = () => true;
        public string ConfirmedProfile { get; set; } = "Profile C";
        public bool Gaming75 { get; set; }
        public bool FullCpu { get; set; }
        public ControlStatus EmiOpenStatus { get; set; } = ControlStatus.Success;
        public Func<int, CancellationToken, bool>? Wait { get; set; }
        public Func<uint> GetOsThreadId { get; set; } = () => 4242;
        public string ResultDirectory { get; set; }
        public string ScriptPackage { get; }
        public List<string> ScenePackages { get; } = [];

        public TestRun(Func<string, bool>? isReparsePoint = null, string? workspaceRoot = null, bool scoreSceneKeys = false)
        {
            _root = workspaceRoot ?? TestData.WorkspacePath(Path.Combine(FixtureDirectory, "c-" + Guid.NewGuid().ToString("N")));
            ResultDirectory = Path.Combine(_root, ".tools", "blender", "results", "run-01");
            Directory.CreateDirectory(ResultDirectory);
            string launcherData = Path.Combine(_root, ".tools", "q", "blender-benchmark-launcher");
            ScriptPackage = CreateScriptPackage(Path.Combine(launcherData, "benchmark-scripts"), new string('a', 64));
            foreach (string key in new[] { "a", "b", "c" })
            {
                string package = Path.Combine(launcherData, "scenes", scoreSceneKeys ? new string(key[0], 64) : key);
                string source = Path.Combine(package, "classroom");
                Directory.CreateDirectory(Path.Combine(source, "lib"));
                File.WriteAllText(Path.Combine(package, "valid.launcher"), "valid scene");
                File.WriteAllText(Path.Combine(source, "main.blend"), "scene " + key);
                File.WriteAllText(Path.Combine(source, "lib", "officeSupplies.blend"), "library " + key);
                ScenePackages.Add(package);
            }
            Wait = Clock.Wait;
            Pawn = new FakePawnIo(Clock);
            EmiDevice = new FakeEmiDevice(Clock);
            Runtime = new FakeRuntime(_root);
            Process = new FakeProcess(Clock);
            IsReparsePoint = isReparsePoint;
        }

        public Func<string, bool>? IsReparsePoint { get; set; }
        public string Root => _root;

        public BlenderOpenDataCaptureTrace? Trace { get; private set; }
        public Task<BlenderOpenDataCaptureTrace> ExecuteAsync(CancellationToken token = default,
            bool singleSuiteDiagnostic = false, bool monsterRepeatDiagnostic = false, BlenderOpenDataCaptureTrace? trace = null, TimeProvider? time = null)
        {
            trace ??= new BlenderOpenDataCaptureTrace();
            Trace = trace;
            return ExecuteAndReturnAsync(trace, token, singleSuiteDiagnostic, monsterRepeatDiagnostic, time ?? Clock);
        }

        private async Task<BlenderOpenDataCaptureTrace> ExecuteAndReturnAsync(BlenderOpenDataCaptureTrace trace,
            CancellationToken token, bool singleSuiteDiagnostic, bool monsterRepeatDiagnostic, TimeProvider time)
        {
            var reader = new DtsReader(Pawn, [1, 2, 3], time);
            Func<HardwareResult<EmiCpuPowerReader>> openPower = () => EmiOpenStatus == ControlStatus.Success
                ? EmiCpuPowerReader.Open(EmiDevice, time)
                : new(EmiOpenStatus, Reason: "Synthetic EMI initialization failure.");
            if (FullCpu)
                await BlenderOpenDataCapture.ExecuteAsync(trace, reader, time, () => OnAc(), openPower,
                    Process, Runtime, ConfirmedProfile, _root, ResultDirectory, token,
                    BlenderCaptureMode.GcuFull, IsReparsePoint, Wait, GetOsThreadId);
            else if (Gaming75)
                await BlenderOpenDataCapture.ExecuteAsync(trace, reader, time, () => OnAc(), openPower,
                    Process, Runtime, ConfirmedProfile, _root, ResultDirectory, token,
                    BlenderCaptureMode.Gaming75, IsReparsePoint, Wait, GetOsThreadId);
            else if (monsterRepeatDiagnostic)
                await BlenderOpenDataCapture.ExecuteAsync(trace, reader, time, () => OnAc(), openPower,
                    Process, Runtime, ConfirmedProfile, _root, ResultDirectory, token,
                    BlenderCaptureMode.MonsterRepeatDiagnostic, IsReparsePoint, Wait, GetOsThreadId);
            else
                await BlenderOpenDataCapture.ExecuteAsync(trace, reader, time, () => OnAc(), openPower,
                    Process, Runtime, ConfirmedProfile, _root, ResultDirectory, token, IsReparsePoint, Wait, GetOsThreadId, singleSuiteDiagnostic);
            return trace;
        }

        public void Dispose()
        {
            var expected = TestData.WorkspacePath(FixtureDirectory) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(_root);
            if (!full.StartsWith(expected, StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(full).StartsWith("c-", StringComparison.Ordinal))
                throw new InvalidOperationException("Test cleanup path escaped its workspace directory.");
            Directory.Delete(full, recursive: true);
        }
    }

    private sealed class FakeRuntime(string workspaceRoot) : IBlenderOpenDataRuntime
    {
        public bool ScoreClock { get; set; }
        private readonly string _cacheRoot = Path.Combine(workspaceRoot, ".tools", "blender");
        private int _inspectCount;
        public int MissingAfterInspectCount { get; set; } = int.MaxValue;
        public int EnsureLauncherCount { get; private set; }
        public bool ThrowNestedLauncherFailure { get; set; }
        public string? CacheRootOverride { get; set; }
        public string? BlenderPathOverride { get; set; }
        public string? BlenderHashOverride { get; set; }
        private string _blenderPath = "";
        private BlenderArtifactIdentity _identity = new("", "");

        public Task<BlenderRuntime> EnsureLauncherAsync(string workspaceRoot, HttpClient client, CancellationToken token)
        {
            EnsureLauncherCount++;
            if (ThrowNestedLauncherFailure)
            {
                try { throw new System.Security.Authentication.AuthenticationException("Fixture certificate chain rejected."); }
                catch (Exception inner) { throw new HttpRequestException("Fixture SSL connection failed.", inner); }
            }
            token.ThrowIfCancellationRequested();
            string cacheRoot = CacheRootOverride ?? _cacheRoot;
            Directory.CreateDirectory(cacheRoot);
            string launcher = Path.Combine(cacheRoot, "local-launcher-offline-v1", "benchmark-launcher-cli.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(launcher)!);
            const string launcherContent = "synthetic launcher";
            File.WriteAllText(launcher, launcherContent);
            _blenderPath = BlenderPathOverride ?? (ScoreClock ? BlenderPaths.ScoreBlenderExecutable(cacheRoot) : BlenderPaths.ShortBlenderExecutable(_cacheRoot));
            Directory.CreateDirectory(Path.GetDirectoryName(_blenderPath)!);
            const string blenderContent = "synthetic blender 5.2.0";
            if (!ScoreClock) File.WriteAllText(_blenderPath, blenderContent);
            _identity = new(_blenderPath, BlenderHashOverride ?? (ScoreClock ? BlenderOpenDataRuntime.ScoreBlenderSha256
                : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(blenderContent)))));
            return Task.FromResult(new BlenderRuntime(launcher, "3.3.0+b52.offline1",
                Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(launcherContent))), cacheRoot));
        }

        public BlenderArtifactIdentity? InspectInstalledBlender(string cacheRoot)
        {
            _inspectCount++;
            return _inspectCount >= MissingAfterInspectCount ? null : _identity;
        }

        public Func<string, bool> SceneIsLink { get; set; } = _ => false;
        public IReadOnlyList<BlenderSceneIdentity> PrepareBenchmarkScenes(string cacheRoot)
            => new BlenderOpenDataRuntime(SceneIsLink).PrepareBenchmarkScenes(cacheRoot);

        public BlenderScriptIdentity PrepareBenchmarkScript(string cacheRoot)
            => new BlenderOpenDataRuntime(_ => false).PrepareBenchmarkScript(cacheRoot);
    }

    private sealed class FakeProcess(FakeClock clock) : IBlenderBenchmarkProcess
    {
        public List<BlenderProcessRequest> Requests { get; } = [];
        public List<FakeSession> Sessions { get; } = [];
        public string BenchmarkStdout { get; set; } = "";
        public string BenchmarkStderr { get; set; } = "";
        public int ExitCodeForBenchmark { get; set; }
        public string? FailedPreparationStage { get; set; }
        public Action<string>? BeforePreparation { get; set; }
        public int ActiveChildrenForBenchmark { get; set; }
        public int ChangeSceneChecksumAtSuite { get; set; } = -1;
        public bool LeaveChildrenAfterTermination { get; set; }
        public bool CompleteBenchmarkOnDelay { get; set; } = true;
        public bool ThrowOnBenchmarkStart { get; set; }
        public Exception? CompletionError { get; set; }
        public bool ThrowOnTerminate { get; set; }
        public bool ThrowOnSessionDispose { get; set; }
        public Task? TerminationDrain { get; set; }
        public string? CurrentKind { get; private set; }
        public Action<string>? Observe { get; set; }
        private int _suiteNumber;

        public IBlenderBenchmarkSession Start(BlenderProcessRequest request)
        {
            Requests.Add(request);
            string kind = request.Arguments[0] switch
            {
                "blender" => "blender_download",
                "scenes" => "scenes_download",
                "benchmark" => "benchmark",
                _ => throw new InvalidOperationException("Unexpected process request.")
            };
            CurrentKind = kind;
            if (kind != "benchmark") BeforePreparation?.Invoke(kind);
            if (kind == "benchmark")
            {
                Observe?.Invoke("start");
                if (ThrowOnBenchmarkStart) throw new IOException("Synthetic start failure.");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(request.StandardOutputPath)!);
            string stdout = kind switch
            {
                "blender_download" => "downloaded Blender 5.2.0",
                "scenes_download" => "downloaded monster junkshop classroom",
                _ => BenchmarkStdout.Length == 0
                    ? SuiteJson(++_suiteNumber, _suiteNumber == ChangeSceneChecksumAtSuite,
                        request.Arguments.Skip(1).TakeWhile(argument => !argument.StartsWith("--", StringComparison.Ordinal)).ToArray())
                    : BenchmarkStdout
            };
            File.WriteAllText(request.StandardOutputPath, stdout);
            string stderr = kind == "benchmark" ? BenchmarkStderr : "";
            File.WriteAllText(request.StandardErrorPath, stderr);
            int exitCode = kind == FailedPreparationStage ? 9 : kind == "benchmark" ? ExitCodeForBenchmark : 0;
            int active = kind == "benchmark" ? ActiveChildrenForBenchmark : 0;
            var session = new FakeSession(new(exitCode, stdout, stderr, active), active,
                kind == "benchmark" ? LeaveChildrenAfterTermination : false)
            {
                Observe = kind == "benchmark" ? Observe : null,
                CompletionError = kind == "benchmark" ? CompletionError : null,
                ThrowOnTerminate = kind == "benchmark" && ThrowOnTerminate,
                ThrowOnDispose = kind == "benchmark" && ThrowOnSessionDispose,
                TerminationDrain = kind == "benchmark" ? TerminationDrain : null
            };
            Sessions.Add(session);
            if (kind == "benchmark")
            {
                if (CompleteBenchmarkOnDelay)
                {
                    var priorDelay = clock.OnDelay;
                    clock.OnDelay = () => { priorDelay?.Invoke(); session.Complete(); };
                }
            }
            else
                session.Complete();
            return session;
        }

        public static string SuiteJson(int suiteNumber, bool changeSceneChecksum, IReadOnlyList<string>? scenes = null)
        {
            double[] scores = suiteNumber switch
            {
                5 => [10, 20, 30],
                6 => [20, 30, 40],
                7 => [30, 40, 50],
                _ => [100, 200, 300]
            };
            return JsonSerializer.Serialize((scenes ?? Scenes).Select((scene, index) => new
            {
                blender_version = new { version = "5.2.0" },
                benchmark_launcher = new { label = "Synthetic launcher 3.3.0" },
                scene = new { label = scene, checksum = new string(changeSceneChecksum && index == 0 ? 'f' : (char)('a' + index), 64) },
                system_info = new { system = "Synthetic Windows", num_cpu_threads = 12 },
                device_info = new { device_type = "CPU", num_cpu_threads = 6, compute_devices = new[] { new { type = "CPU", name = "Synthetic CPU" } } },
                stats = new { samples_per_minute = scores[index], time_limit = 30, total_render_time = 31.5 }
            }));
        }
    }

    private sealed class FakeSession(BlenderProcessResult result, int activeCount, bool leaveChildrenAfterTermination) : IBlenderBenchmarkSession
    {
        private readonly TaskCompletionSource<BlenderProcessResult> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _activeCount = activeCount;
        public int TerminateCount { get; private set; }
        public Action<string>? Observe { get; set; }
        public Exception? CompletionError { get; set; }
        public bool ThrowOnTerminate { get; set; }
        public bool ThrowOnDispose { get; set; }
        public Task? TerminationDrain { get; set; }
        public int DisposeCount { get; private set; }
        public Task<BlenderProcessResult> Completion => _completion.Task;
        public int? ActiveProcessCount => _activeCount;
        public void Complete()
        {
            if (CompletionError is not null) _completion.TrySetException(CompletionError);
            else _completion.TrySetResult(result);
        }
        public Task TerminateAsync(CancellationToken token)
        {
            Observe?.Invoke("terminate");
            TerminateCount++;
            if (ThrowOnTerminate) throw new IOException("Synthetic termination failure.");
            if (TerminationDrain is not null) return DrainAsync();
            if (!leaveChildrenAfterTermination) _activeCount = 0;
            _completion.TrySetResult(result with { ActiveProcessCount = _activeCount });
            return Completion;
        }
        private async Task DrainAsync()
        {
            await TerminationDrain!.ConfigureAwait(false);
            Observe?.Invoke("drained");
            if (!leaveChildrenAfterTermination) _activeCount = 0;
            _completion.TrySetResult(result with { ActiveProcessCount = _activeCount });
            await Completion.ConfigureAwait(false);
        }
        public void Dispose()
        {
            Observe?.Invoke("session-dispose");
            DisposeCount++;
            if (ThrowOnDispose) throw new IOException("Synthetic session close failure.");
        }
    }

    private sealed class FakeClock : TimeProvider
    {
        private long _milliseconds = 1000;
        public long Milliseconds => Interlocked.Read(ref _milliseconds);
        private long _fractionalTicks;
        public int TimestampUnitsPerMillisecond { get; set; } = 1;
        public override long TimestampFrequency => 1000L * TimestampUnitsPerMillisecond;
        public Action? AfterTimestampRead { get; set; }
        public override long GetTimestamp()
        {
            long timestamp = Milliseconds * TimestampUnitsPerMillisecond + Interlocked.Read(ref _fractionalTicks);
            AfterTimestampRead?.Invoke();
            return timestamp;
        }
        public void AdvanceFractionalTicks(int ticks) => Interlocked.Add(ref _fractionalTicks, ticks);
        public Action? AfterUtcRead { get; set; }
        public override DateTimeOffset GetUtcNow()
        {
            var utc = DateTimeOffset.UnixEpoch.AddMilliseconds(Milliseconds);
            AfterUtcRead?.Invoke();
            return utc;
        }
        public Action? OnDelay { get; set; }
        public void Advance(int milliseconds) => Interlocked.Add(ref _milliseconds, milliseconds);
        public bool Wait(int remaining, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Advance(remaining);
            OnDelay?.Invoke();
            return false;
        }
    }

    private sealed class FakePawnIo(FakeClock clock) : IPawnIoApi
    {
        private int _packageReadCount;
        public int PackageReadCount => _packageReadCount;
        public Action<int>? BeforePackageRead { get; set; }
        public Action<string>? Observe { get; set; }
        public int CloseCount { get; private set; }
        public int CloseStatus { get; set; }
        public int TargetCelsius { get; set; } = 100;
        public int FailPackageReadAt { get; set; }
        public int InvalidPackageReadAt { get; set; }
        public Func<int, int> TemperatureAtRead { get; set; } = _ => 65;
        public Func<int, int> AdvanceOnRead { get; set; } = _ => 1;
        public int Open(out nint handle) { handle = 1; return 0; }
        public int Load(nint handle, byte[] module) => 0;
        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
        {
            returnedCount = 1;
            if (msr == 0x1A2)
            {
                value = (ulong)TargetCelsius << 16;
                return 0;
            }
            _packageReadCount++;
            Observe?.Invoke($"read-{_packageReadCount}");
            BeforePackageRead?.Invoke(_packageReadCount);
            int temperature = TemperatureAtRead(_packageReadCount);
            value = (1UL << 31) | ((ulong)(100 - temperature) << 16);
            if (_packageReadCount == InvalidPackageReadAt) value &= ~(1UL << 31);
            clock.Advance(AdvanceOnRead(_packageReadCount));
            return _packageReadCount == FailPackageReadAt ? unchecked((int)0xC0000001) : 0;
        }
        public int Close(nint handle) { Observe?.Invoke("dts-close"); CloseCount++; return CloseStatus; }
    }

    private sealed class FakeEmiDevice(FakeClock clock) : IEmiReadDevice
    {
        private const string PackageChannel = "RAPL_Package0_PKG";
        private readonly byte[] _metadata = CreateMetadata();
        private int _measurementCount;
        private ulong _lastDeviceTime;
        private ulong _lastEnergy;
        public int MeasurementCount => _measurementCount;
        public Action<string>? Observe { get; set; }
        public int DisposeCount { get; private set; }
        public int FailMeasurementAt { get; set; }
        public int ThrowMeasurementAt { get; set; }
        public bool ThrowOnDispose { get; set; }

        public bool TryRead(uint request, byte[] output, out uint bytesReturned, out int win32Error)
        {
            win32Error = 0;
            bytesReturned = (uint)output.Length;
            switch (request)
            {
                case 0x224000:
                    BinaryPrimitives.WriteUInt16LittleEndian(output, 2);
                    return true;
                case 0x224004:
                    BinaryPrimitives.WriteUInt32LittleEndian(output, (uint)_metadata.Length);
                    return true;
                case 0x224008:
                    _metadata.CopyTo(output, 0);
                    return true;
                case 0x22400C:
                    _measurementCount++;
                    Observe?.Invoke($"emi-{_measurementCount}");
                    if (_measurementCount == ThrowMeasurementAt) throw new IOException("Synthetic EMI read failure.");
                    if (_measurementCount == FailMeasurementAt)
                    {
                        bytesReturned = 0;
                        win32Error = 1117;
                        return false;
                    }
                    _lastDeviceTime = Math.Max(_lastDeviceTime + 10_000, (ulong)clock.Milliseconds * 10_000);
                    _lastEnergy = _lastDeviceTime * 1000;
                    BinaryPrimitives.WriteUInt64LittleEndian(output, _lastEnergy);
                    BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(8), _lastDeviceTime);
                    clock.Advance(1);
                    return true;
                default:
                    throw new InvalidOperationException($"Unexpected fake EMI request 0x{request:X}.");
            }
        }

        public void Dispose()
        {
            Observe?.Invoke("emi-close");
            DisposeCount++;
            if (ThrowOnDispose) throw new IOException("Synthetic EMI close failure.");
        }

        private static byte[] CreateMetadata()
        {
            byte[] name = Encoding.Unicode.GetBytes(PackageChannel + "\0");
            var metadata = new byte[74 + name.Length];
            BinaryPrimitives.WriteUInt16LittleEndian(metadata.AsSpan(66), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(metadata.AsSpan(72), (ushort)name.Length);
            name.CopyTo(metadata, 74);
            return metadata;
        }
    }
}
