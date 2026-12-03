using System.Buffers.Binary;
using System.Text;
using PerformanceTuner.App;

namespace PerformanceTuner.Core.Tests;

internal static class BenchmarkTelemetrySamplerTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(TelemetrySamplerReturnsAlignedMeasurements), ControllerFixture.Case(TelemetrySamplerReturnsAlignedMeasurements)),
        (nameof(TelemetrySamplerChecksBothCpuTimingBounds), ControllerFixture.Case(TelemetrySamplerChecksBothCpuTimingBounds)),
        (nameof(TelemetrySamplerRejectsAnEarlyGpuWindow), ControllerFixture.Case(TelemetrySamplerRejectsAnEarlyGpuWindow)),
        (nameof(TelemetrySamplerRejectsUnsteadyPreflight), ControllerFixture.Case(TelemetrySamplerRejectsUnsteadyPreflight)),
        (nameof(TelemetrySamplerRejectsAChangeDuringTheWindow), ControllerFixture.Case(TelemetrySamplerRejectsAChangeDuringTheWindow)),
        (nameof(TelemetrySamplerReleasesCpuOnGpuOpenFailure), ControllerFixture.Case(TelemetrySamplerReleasesCpuOnGpuOpenFailure)),
        (nameof(TelemetrySamplerReleasesReadersOnGpuReadFailure), ControllerFixture.Case(TelemetrySamplerReleasesReadersOnGpuReadFailure)),
        (nameof(TelemetrySamplerDiscardsMeasurementsOnGpuShutdownFailure), ControllerFixture.Case(TelemetrySamplerDiscardsMeasurementsOnGpuShutdownFailure)),
        (nameof(TelemetrySamplerCancelsAndReleasesReadersDuringDelay), ControllerFixture.Case(TelemetrySamplerCancelsAndReleasesReadersDuringDelay)),
        (nameof(TelemetrySamplerReportsGpuShutdownFailureAfterCancellation), ControllerFixture.Case(TelemetrySamplerReportsGpuShutdownFailureAfterCancellation)),
        (nameof(TelemetrySamplerObservesCancellationDuringFailedOpen), ControllerFixture.Case(TelemetrySamplerObservesCancellationDuringFailedOpen))
    };

    private static async Task TelemetrySamplerReturnsAlignedMeasurements()
    {
        var fixture = new Fixture();
        var result = await fixture.CaptureWithElapsedDelayAsync();

        TestAssert.Equal(ControlStatus.Success, result.Status);
        var window = result.Value!;
        TestAssert.True(Math.Abs(window.Cpu.AveragePowerW - 22.5) < 1e-9);
        TestAssert.Equal(15.831, window.Gpu.PowerW);
        TestAssert.Equal(1740u, window.Gpu.GraphicsClockMHz);
        TestAssert.Equal(49u, window.Gpu.TemperatureC);
        TestAssert.Equal(TimeSpan.FromSeconds(1), window.Gpu.ApproximatePowerAveragingPeriod);
        TestAssert.Equal(window.Cpu.Start.ReadCompletedTimestamp, window.Gpu.ReadStartedTimestamp - 1_000);
        TestAssert.Equal(window.Gpu.ReadCompletedTimestamp, window.Cpu.End.ReadStartedTimestamp);

        TestAssert.Equal(2, fixture.Intervals.Count);
        TestAssert.Equal((2_000L, 2_000L), fixture.Intervals[0]);
        TestAssert.Equal((2_020L, 3_770L), fixture.Intervals[1]);
        TestAssert.Equal((window.Cpu.Start.ReadStartedTimestamp, window.Cpu.End.ReadCompletedTimestamp), fixture.Intervals[1]);
        fixture.AssertCalls("verify", "cpu.open", "gpu.open", "cpu.begin", "delay", "gpu.read", "cpu.end",
            "verify", "gpu.shutdown", "gpu.dispose", "cpu.dispose");
    }

    private static async Task TelemetrySamplerChecksBothCpuTimingBounds()
    {
        // The local bounds are 1,250 and 1,750 ms with a 375 ms tolerance.
        foreach (var (elapsedMs, accepted) in new[] { (1374, false), (1375, true), (1625, true), (1626, false) })
        {
            var fixture = new Fixture();
            fixture.Cpu.DeviceElapsedMs = elapsedMs;
            var result = await fixture.CaptureWithElapsedDelayAsync();

            TestAssert.Equal(accepted ? ControlStatus.Success : ControlStatus.Failed, result.Status);
            TestAssert.Equal(accepted, result.Value is not null);
            TestAssert.Equal(accepted ? 2 : 1, fixture.Intervals.Count);
            fixture.AssertReadersReleased();
        }
    }

    private static async Task TelemetrySamplerRejectsAnEarlyGpuWindow()
    {
        var fixture = new Fixture();
        fixture.Cpu.DeviceElapsedMs = 1375;

        var result = await fixture.CaptureWithElapsedDelayAsync(elapsedMs: 875);

        // CPU timing still matches, but the GPU average starts inside the first CPU read.
        AssertRejected(result, ControlStatus.Failed);
        fixture.AssertCalls("verify", "cpu.open", "gpu.open", "cpu.begin", "delay", "gpu.read", "cpu.end",
            "gpu.shutdown", "gpu.dispose", "cpu.dispose");
    }

    private static async Task TelemetrySamplerRejectsUnsteadyPreflight()
    {
        var fixture = new Fixture { StableBefore = false };

        AssertRejected(await fixture.StartCapture(), ControlStatus.Unavailable);
        fixture.AssertCalls("verify");
        TestAssert.Equal((2_000L, 2_000L), fixture.Intervals.Single());
    }

    private static async Task TelemetrySamplerRejectsAChangeDuringTheWindow()
    {
        var fixture = new Fixture { StableDuring = false };

        AssertRejected(await fixture.CaptureWithElapsedDelayAsync(), ControlStatus.Conflict);
        TestAssert.Equal(2, fixture.Intervals.Count);
        TestAssert.Equal((2_020L, 3_770L), fixture.Intervals[1]);
        fixture.AssertReadersReleased();
    }

    private static async Task TelemetrySamplerReleasesCpuOnGpuOpenFailure()
    {
        var fixture = new Fixture();
        fixture.Gpu.InitializeStatus = 9;

        AssertRejected(await fixture.StartCapture(), ControlStatus.Unavailable);
        fixture.AssertCalls("verify", "cpu.open", "gpu.open", "gpu.dispose", "cpu.dispose");
    }

    private static async Task TelemetrySamplerReleasesReadersOnGpuReadFailure()
    {
        var fixture = new Fixture();
        fixture.Gpu.PowerStatus = 3;

        AssertRejected(await fixture.CaptureWithElapsedDelayAsync(), ControlStatus.Failed);
        fixture.AssertCalls("verify", "cpu.open", "gpu.open", "cpu.begin", "delay", "gpu.read",
            "gpu.shutdown", "gpu.dispose", "cpu.dispose");
    }

    private static async Task TelemetrySamplerDiscardsMeasurementsOnGpuShutdownFailure()
    {
        var fixture = new Fixture();
        fixture.Gpu.ShutdownStatus = 999;

        var result = await fixture.CaptureWithElapsedDelayAsync();

        AssertRejected(result, ControlStatus.Failed);
        TestAssert.Equal(2, fixture.Intervals.Count);
        TestAssert.True(result.Reason?.Contains("nvmlShutdown", StringComparison.Ordinal) == true);
        fixture.AssertReadersReleased();
    }

    private static async Task TelemetrySamplerCancelsAndReleasesReadersDuringDelay()
    {
        var fixture = new Fixture();
        using var cancellation = new CancellationTokenSource();
        var capture = fixture.StartCapture(cancellation.Token);
        await fixture.WaitForDelayAsync(capture);

        cancellation.Cancel();

        await AssertCancelled(capture, cancellation.Token);
        fixture.AssertCalls("verify", "cpu.open", "gpu.open", "cpu.begin", "delay",
            "gpu.shutdown", "gpu.dispose", "cpu.dispose");
    }

    private static async Task TelemetrySamplerReportsGpuShutdownFailureAfterCancellation()
    {
        var fixture = new Fixture();
        fixture.Gpu.ShutdownStatus = 999;
        using var cancellation = new CancellationTokenSource();
        var capture = fixture.StartCapture(cancellation.Token);
        await fixture.WaitForDelayAsync(capture);

        cancellation.Cancel();

        var result = await capture;
        AssertRejected(result, ControlStatus.Failed);
        TestAssert.True(result.Reason?.Contains("nvmlShutdown", StringComparison.Ordinal) == true);
        fixture.AssertReadersReleased();
    }

    private static async Task TelemetrySamplerObservesCancellationDuringFailedOpen()
    {
        using var cpuCancellation = new CancellationTokenSource();
        var cpu = new Fixture { OpeningCpu = cpuCancellation.Cancel };
        cpu.Cpu.UnsupportedVersion = true;
        await AssertCancelled(cpu.StartCapture(cpuCancellation.Token), cpuCancellation.Token);
        cpu.AssertCalls("verify", "cpu.open", "cpu.dispose");

        using var gpuCancellation = new CancellationTokenSource();
        var gpu = new Fixture { OpeningGpu = gpuCancellation.Cancel };
        gpu.Gpu.InitializeStatus = 9;
        await AssertCancelled(gpu.StartCapture(gpuCancellation.Token), gpuCancellation.Token);
        gpu.AssertCalls("verify", "cpu.open", "gpu.open", "gpu.dispose", "cpu.dispose");
    }

    private static async Task AssertCancelled(Task capture, CancellationToken token)
    {
        try
        {
            await capture;
            throw new InvalidOperationException("Expected sampling to throw on cancellation.");
        }
        catch (OperationCanceledException error)
        {
            TestAssert.Equal(token, error.CancellationToken);
        }
    }

    private static void AssertRejected(HardwareResult<BenchmarkTelemetryWindow> result, ControlStatus status)
    {
        TestAssert.Equal(status, result.Status);
        TestAssert.True(result.Value is null);
    }

    private sealed class Fixture
    {
        private readonly List<string> _calls = new();
        private readonly ManualTime _time;
        public List<(long Start, long End)> Intervals { get; } = new();
        public CpuDevice Cpu { get; }
        public GpuApi Gpu { get; }
        public bool StableBefore { get; init; } = true;
        public bool StableDuring { get; init; } = true;
        public Action? OpeningCpu { get; init; }
        public Action? OpeningGpu { get; init; }

        public Fixture()
        {
            _time = new(_calls);
            Cpu = new(_time, _calls);
            Gpu = new(_time, _calls);
        }

        public Task<HardwareResult<BenchmarkTelemetryWindow>> StartCapture(CancellationToken token = default)
        {
            var sampler = new BenchmarkTelemetrySampler(_time, OpenCpu, OpenGpu);
            return sampler.CaptureAsync(TimeSpan.FromMilliseconds(375), (start, end, observedToken) =>
            {
                TestAssert.Equal(token, observedToken);
                _calls.Add("verify");
                Intervals.Add((start, end));
                return Task.FromResult(start == end ? StableBefore : StableDuring);
            }, token);
        }

        public async Task<DelayTimer> WaitForDelayAsync(Task capture)
        {
            if (await Task.WhenAny(_time.DelayCreated, capture) == capture)
                throw new InvalidOperationException("Capture completed before the GPU power delay.");
            return await _time.DelayCreated;
        }

        public async Task<HardwareResult<BenchmarkTelemetryWindow>> CaptureWithElapsedDelayAsync(int elapsedMs = 1000)
        {
            var capture = StartCapture();
            var timer = await WaitForDelayAsync(capture);
            _time.AdvanceMs(elapsedMs);
            timer.Fire();
            return await capture;
        }

        public void AssertCalls(params string[] expected) =>
            TestAssert.Equal(string.Join(", ", expected), string.Join(", ", _calls));

        public void AssertReadersReleased()
        {
            TestAssert.Equal(1, _calls.Count(call => call == "gpu.shutdown"));
            TestAssert.Equal(1, _calls.Count(call => call == "gpu.dispose"));
            TestAssert.Equal(1, _calls.Count(call => call == "cpu.dispose"));
        }

        private HardwareResult<EmiCpuPowerReader> OpenCpu()
        {
            _calls.Add("cpu.open");
            _time.AdvanceMs(10);
            OpeningCpu?.Invoke();
            return EmiCpuPowerReader.Open(Cpu, _time);
        }

        private HardwareResult<NvmlGpuTelemetryReader> OpenGpu()
        {
            _calls.Add("gpu.open");
            _time.AdvanceMs(10);
            OpeningGpu?.Invoke();
            return NvmlGpuTelemetryReader.Open(Gpu, _time);
        }
    }

    private sealed class ManualTime(List<string> calls) : TimeProvider
    {
        private readonly TaskCompletionSource<DelayTimer> _delay = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private long _timestamp = 2_000;
        public override long TimestampFrequency => 1_000;
        public override long GetTimestamp() => _timestamp;
        public Task<DelayTimer> DelayCreated => _delay.Task;
        public void AdvanceMs(int elapsedMs) => _timestamp += elapsedMs;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            TestAssert.Equal(TimeSpan.FromSeconds(1), dueTime);
            TestAssert.Equal(Timeout.InfiniteTimeSpan, period);
            calls.Add("delay");
            var timer = new DelayTimer(callback, state);
            _delay.SetResult(timer);
            return timer;
        }
    }

    private sealed class DelayTimer(TimerCallback callback, object? state) : ITimer
    {
        public void Fire() => callback(state);
        public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class CpuDevice(ManualTime time, List<string> calls) : IEmiReadDevice
    {
        private static readonly byte[] Metadata = CreateMetadata();
        private int _measurements;
        public int DeviceElapsedMs { get; set; } = 1500;
        public bool UnsupportedVersion { get; set; }

        public bool TryRead(uint request, byte[] output, out uint bytesReturned, out int win32Error)
        {
            switch (request)
            {
                case 0x224000:
                    BinaryPrimitives.WriteUInt16LittleEndian(output, UnsupportedVersion ? (ushort)1 : (ushort)2);
                    break;
                case 0x224004:
                    BinaryPrimitives.WriteUInt32LittleEndian(output, (uint)Metadata.Length);
                    break;
                case 0x224008:
                    Metadata.CopyTo(output, 0);
                    break;
                case 0x22400C:
                    var first = ++_measurements == 1;
                    TestAssert.True(_measurements <= 2);
                    calls.Add(first ? "cpu.begin" : "cpu.end");
                    time.AdvanceMs(250);
                    var elapsedTicks = first ? 0UL : (ulong)TimeSpan.FromMilliseconds(DeviceElapsedMs).Ticks;
                    BinaryPrimitives.WriteUInt64LittleEndian(output, first ? 9_000_000_000UL : 18_375_000_000UL);
                    BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(8), 20_000_000_000UL + elapsedTicks);
                    break;
                default:
                    throw new InvalidOperationException($"Unexpected EMI request 0x{request:X}.");
            }
            bytesReturned = (uint)output.Length;
            win32Error = 0;
            return true;
        }

        public void Dispose() => calls.Add("cpu.dispose");

        private static byte[] CreateMetadata()
        {
            var name = Encoding.Unicode.GetBytes("RAPL_Package0_PKG\0");
            var metadata = new byte[74 + name.Length];
            BinaryPrimitives.WriteUInt16LittleEndian(metadata.AsSpan(66), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(metadata.AsSpan(72), (ushort)name.Length);
            name.CopyTo(metadata, 74);
            return metadata;
        }
    }

    private sealed class GpuApi(ManualTime time, List<string> calls) : INvmlApi
    {
        public int InitializeStatus { get; set; }
        public int PowerStatus { get; set; }
        public int ShutdownStatus { get; set; }

        public int Initialize() => InitializeStatus;
        public int GetCount(out uint count) { count = 1; return 0; }
        public int GetHandle(uint index, out nint handle) { handle = 123; return 0; }
        public int GetPciInfo(nint handle, out NvmlPciInfo pci)
        {
            pci = new() { Bus = 1, DeviceId = 0x25A210DE, SubSystemId = 0x11401D05 };
            return 0;
        }

        public int GetPower(nint handle, out uint powerMilliwatts)
        {
            calls.Add("gpu.read");
            time.AdvanceMs(250);
            powerMilliwatts = 15_831;
            return PowerStatus;
        }

        public int GetClock(nint handle, int clockType, out uint mhz) { mhz = 1740; return 0; }
        public int GetTemperature(nint handle, int sensorType, out uint celsius) { celsius = 49; return 0; }
        public int Shutdown() { calls.Add("gpu.shutdown"); return ShutdownStatus; }
        public void Dispose() => calls.Add("gpu.dispose");
    }
}
