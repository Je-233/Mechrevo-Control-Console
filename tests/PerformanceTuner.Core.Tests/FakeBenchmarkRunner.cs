using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal sealed class FakeBenchmarkRunner : IBenchmarkRunner
{
    public int Calls;
    public bool Available = true;
    public Func<BenchmarkRequest, CancellationToken, Task<HardwareResult<MeasurementPoint>>>? Script;
    public Task<HardwareResult<BenchmarkVersions>> GetAvailabilityAsync(CancellationToken t) => Task.FromResult(Available
        ? new HardwareResult<BenchmarkVersions>(ControlStatus.Success, TestData.Versions) : new(ControlStatus.Unavailable));
    public Task<HardwareResult<MeasurementPoint>> MeasureAsync(BenchmarkRequest r, CancellationToken t)
    {
        Calls++; t.ThrowIfCancellationRequested();
        if (Script is not null) return Script(r, t);
        var setpoint = r.Kind == BenchmarkKind.Cpu ? r.CpuPowerLimitW : r.GpuLockedClockMHz;
        // Scripted aggregate evidence only; not a thermal or performance model.
        return Task.FromResult(new HardwareResult<MeasurementPoint>(ControlStatus.Success,
            TestData.Point(r.Scan.RunId, r.Kind, r.Scan.Mode, setpoint: setpoint, offset: r.Scan.CoreOffsetMHz)));
    }
}

internal sealed class ControllerFixture
{
    public readonly string WorkspaceRoot = TestData.WorkspacePath(Path.Combine(".test-data", "history-fixture", Guid.NewGuid().ToString("N")));
    public readonly MemoryPerformanceStore Store = new();
    public readonly FakeHardwareSession Hardware = new();
    public readonly FakeBenchmarkRunner Runner = new();
    public readonly FakeRecoveryMonitor Monitor = new();
    public readonly FakeOfficialOffsetSession Official = new();
    public readonly ModeApplicationCoordinator Modes;
    public readonly OffsetSyncCoordinator Offsets;
    public readonly RunController Controller;
    public ControllerFixture()
    {
        Hardware.Store = Store;
        Modes = new(Hardware, Monitor, Store, Official);
        Offsets = new(Official, Modes);
        Controller = RunController.ForCurrentStore(Hardware, Runner, Monitor, Modes, Offsets);
    }
    public ScanRequest Request() => new(Guid.NewGuid(), OperatingMode.Office, new double[] { 45 }, new[] { 1200 }, 0, TestData.Offset());
    public static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    public static Action Case(Func<Task> body) => () => body().WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
}
