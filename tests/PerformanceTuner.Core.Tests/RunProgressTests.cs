using PerformanceTuner.Core;
namespace PerformanceTuner.Core.Tests;
internal static class RunProgressTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(RunProgressFollowsVerifiedMeasurements), ControllerFixture.Case(RunProgressFollowsVerifiedMeasurements)),
        (nameof(RunProgressDoesNotCountFailedMeasurements), ControllerFixture.Case(RunProgressDoesNotCountFailedMeasurements)),
        (nameof(RunProgressNewRunStartsAtZero), ControllerFixture.Case(RunProgressNewRunStartsAtZero)),
        (nameof(RunProgressObserverFailureDoesNotPreventRestore), ControllerFixture.Case(RunProgressObserverFailureDoesNotPreventRestore))
    };
    private static async Task RunProgressFollowsVerifiedMeasurements()
    {
        var f = new ControllerFixture(); var request = f.Request(); var updates = new List<RunProgress>();
        f.Controller.ProgressChanged += updates.Add;
        var report = await f.Controller.StartAsync(request, default);
        TestAssert.Equal(RunStatus.Completed, report.Status);
        TestAssert.True(updates.Count > 0);
        TestAssert.Equal(RunPhase.Checking, updates[0].Phase);
        TestAssert.Equal(RunPhase.Completed, updates[^1].Phase);
        var measurements = updates.Where(p => p.Measurement is not null).ToArray();
        TestAssert.Equal(f.Runner.Calls, measurements.Length);
        TestAssert.True(measurements.Select(p => p.CompletedMeasurements).SequenceEqual(Enumerable.Range(1, f.Runner.Calls)));
        TestAssert.True(measurements.All(p => p.RunId == request.RunId && p.Mode == request.Mode));
        TestAssert.True(measurements.Any(p => p.Phase == RunPhase.CpuScan && p.Kind == BenchmarkKind.Cpu));
        TestAssert.True(measurements.Any(p => p.Phase == RunPhase.GpuScan && p.Kind == BenchmarkKind.Gpu));
        TestAssert.Equal(2, measurements.Count(p => p.Phase == RunPhase.CombinedValidation));
    }
    private static async Task RunProgressDoesNotCountFailedMeasurements()
    {
        var f = new ControllerFixture(); var updates = new List<RunProgress>();
        f.Controller.ProgressChanged += updates.Add;
        f.Runner.Script = (_, _) => Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Failed, Reason: "sensor failure"));
        var report = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Failed, report.Status);
        TestAssert.True(updates.Count > 0);
        TestAssert.True(updates.All(p => p.CompletedMeasurements == 0 && p.Measurement is null));
        TestAssert.True(updates.Any(p => p.Phase == RunPhase.Restoring));
        TestAssert.Equal(RunPhase.Failed, updates[^1].Phase);
        TestAssert.Equal(1, f.Hardware.Restores);
    }
    private static async Task RunProgressObserverFailureDoesNotPreventRestore()
    {
        var f = new ControllerFixture();
        f.Controller.ProgressChanged += _ => throw new InvalidOperationException("UI unavailable");
        var result = await f.Controller.StartAsync(f.Request(), default);
        TestAssert.Equal(RunStatus.Completed, result.Status);
        TestAssert.Equal(1, f.Hardware.Restores); TestAssert.Equal(1, f.Hardware.Releases);
    }
    private static async Task RunProgressNewRunStartsAtZero()
    {
        var f = new ControllerFixture(); var updates = new List<RunProgress>();
        f.Controller.ProgressChanged += updates.Add;
        await f.Controller.StartAsync(f.Request(), default);
        updates.Clear(); var second = f.Request();
        await f.Controller.StartAsync(second, default);
        TestAssert.True(updates.Count > 0);
        TestAssert.Equal(0, updates[0].CompletedMeasurements);
        TestAssert.True(updates.All(p => p.RunId == second.RunId));
    }
}
