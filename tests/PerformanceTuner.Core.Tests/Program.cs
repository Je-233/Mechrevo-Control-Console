using PerformanceTuner.Core.Tests;

var cases = EtwSessionClockQueryTests.Cases.Concat(Direct3DCalibrationLoadTests.Cases).Concat(GpuCalibrationCaptureTests.Cases).Concat(CpuCalibrationTests.Cases).Concat(CpuThermalRunTests.Cases).Concat(CpuSustainedCaptureTests.Cases).Concat(BlenderOpenDataProcessTests.Cases).Concat(BlenderOpenDataResultParserTests.Cases).Concat(BlenderOpenDataCaptureTests.Cases).Concat(BlenderOpenDataEntryTests.Cases).Concat(BlenderCpuStageTests.Cases).Concat(BlenderRenderTelemetryTests.Cases).Concat(BlenderRawCounterTests.Cases).Concat(CpuShortLoadRunnerTests.Cases).Concat(BenchmarkTelemetrySamplerTests.Cases).Concat(NvmlGpuTelemetryTests.Cases).Concat(EmiCpuPowerTests.Cases).Concat(MainViewModelTests.Cases).Concat(RunProgressTests.Cases).Concat(ScanPlanTests.Cases).Concat(SweetSpotTests.Cases).Concat(OfficialOffsetTests.Cases).Concat(OffsetSyncTests.Cases).Concat(StoreTests.Cases).Concat(EligibilityTests.Cases).Concat(ControllerTests.Cases).Concat(ModeApplicationTests.Cases).Concat(PresentationStateTests.Cases).Concat(ModeCardPresentationTests.Cases).Concat(ParameterGridLayoutTests.Cases).Concat(DevDiagnosticLogTests.Cases).Concat(DevModeSwitchTests.Cases).Concat(CpuSustainedMeasurementTests.Cases).ToArray();
cases = [.. cases, .. GamePl1ControlTests.Cases, .. GamePl1ViewModelTests.Cases, .. GamePl1RecordTests.Cases, .. CurrentIdentityTests.Cases, .. WindowsDeviceModelsTests.Cases, .. DriverBindingTests.Cases, .. CpuDriverIdentityTests.Cases];
string? filter = null;
cases = [.. cases, .. GcuLaunchFailureTests.Cases];
cases = [.. cases, .. BlenderSceneTimingTests.Cases, .. BlenderScoreClockTests.Cases, .. BlenderScoreCounterCoverageTests.Cases,
    .. BlenderScoreRuntimeTests.Cases, .. BlenderSceneTimingReportTests.Cases, .. BlenderScoreCallBoundaryTests.Cases, .. GpuStageTests.Cases,
    .. CpuGpuMeasurementTests.Cases, .. CpuGpuViewModelTests.Cases, .. CpuRecoveryReviewTests.Cases,
    .. BlenderGcuDiagnosticTests.Cases, .. GcuDiagnosticHistoryTests.Cases, .. GcuRecoveryHistoryTests.Cases, .. CpuStageManifestReaderTests.Cases,
    .. GcuCpuStageReaderTests.Cases, .. GcuCpuGpuMeasurementTests.Cases, .. GcuCpuHostTests.Cases, .. GcuCpuGpuRunnerTests.Cases,
    .. GcuCpuGpuIntegrationTests.Cases, .. GcuMonsterProbeHistoryTests.Cases, .. BlenderMonsterProbeTests.Cases];
cases = [.. cases, .. ActualAverageClockAggregationTests.Cases];
cases = [.. cases, .. GcuFullCpuContractTests.Cases];
cases = [.. cases, .. BlenderFullCpuTests.Cases];
cases = [.. cases, .. GcuFullCpuHistoryTests.Cases];
cases = [.. cases, .. BlenderFullEnergySamplerTests.Cases];
cases = [.. cases, .. CpuScoreEnergyProjectionTests.Cases];
cases = [.. cases, .. GcuFullCpuPairReportTests.Cases];
cases = [.. cases, .. GcuFullCpuIntegrationTests.Cases];
if (args.Length != 0)
{
    if (args.Length != 2 || args[0] != "--filter" || string.IsNullOrWhiteSpace(args[1]))
    {
        Console.Error.WriteLine("Usage: PerformanceTuner.Core.Tests [--filter <TestName>]");
        return 2;
    }
    filter = args[1];
}
var selected = filter is null ? cases : cases.Where(test => test.Name == filter).ToArray();
if (filter is not null && selected.Length == 0)
{
    Console.Error.WriteLine($"No test named '{filter}'.");
    return 2;
}
var failures = 0;
foreach (var (name, body) in selected)
{
    try
    {
        body();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception exception)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {name}: {exception}");
    }
}
Console.WriteLine($"{selected.Length - failures}/{selected.Length} passed.");
return failures == 0 ? 0 : 1;
