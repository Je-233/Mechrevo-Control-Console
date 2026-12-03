using System.Buffers.Binary;
using System.Text;
using PerformanceTuner.App;
using PerformanceTuner.GpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class GpuCalibrationCaptureTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(CalibrationRecordsThreePhasesAndOnlyCompletedBatches), CalibrationRecordsThreePhasesAndOnlyCompletedBatches),
        (nameof(CalibrationScoresOnlyMeasurementWindowBatches), CalibrationScoresOnlyMeasurementWindowBatches),
        (nameof(CalibrationRejectsCpuTimingErrorBeyondFiveMilliseconds), CalibrationRejectsCpuTimingErrorBeyondFiveMilliseconds),
        (nameof(CalibrationStopsBeforeWorkOnOverTemperature), CalibrationStopsBeforeWorkOnOverTemperature),
        (nameof(CalibrationStopsSubmittingWhenReadFailsOrAcDisconnects), CalibrationStopsSubmittingWhenReadFailsOrAcDisconnects),
        (nameof(CalibrationChecksAcBeforeEachBatch), CalibrationChecksAcBeforeEachBatch),
        (nameof(CalibrationInterruptedBatchDoesNotCount), CalibrationInterruptedBatchDoesNotCount),
        (nameof(CalibrationQueueWaitConsumesCompletionSignal), CalibrationQueueWaitConsumesCompletionSignal),
        (nameof(CalibrationQueueWaitTimesOutWithoutCompletion), CalibrationQueueWaitTimesOutWithoutCompletion),
        (nameof(CalibrationQueueWaitHonorsCancellation), CalibrationQueueWaitHonorsCancellation)
    ];

    private static void CalibrationRecordsThreePhasesAndOnlyCompletedBatches()
    {
        var trace = new CalibrationTrace();
        var time = new Clock(TimeSpan.TicksPerSecond);
        GpuCalibrationCapture.Capture(trace, time, Wait, () => Frame(time), () => true, 75,
            _ => time.Advance(TimeSpan.FromMilliseconds(50)), default);

        TestAssert.Equal(TimeSpan.TicksPerSecond, trace.TimestampFrequency);
        var loadStart = trace.FirstBatchCallStarted!.Value;
        var loadEnd = trace.LastBatchCompletionObserved!.Value;
        TestAssert.Equal(TimeSpan.FromSeconds(4), time.GetElapsedTime(loadStart, loadEnd));
        foreach (var duration in new[] { time.GetElapsedTime(0, loadStart), time.GetElapsedTime(loadEnd) })
            TestAssert.True(duration >= TimeSpan.FromSeconds(2) && duration < TimeSpan.FromMilliseconds(2001));

        TestAssert.Equal(80, trace.CompletedBatches);
        var phases = trace.Samples.GroupBy(sample => sample.Phase).Select(group => (group.Key, group.Count()));
        TestAssert.True(phases.SequenceEqual(new[] { ("baseline", 9), ("load", 16), ("cooldown", 8) }));
        var baseline = trace.Samples.Where(sample => sample.Phase == "baseline").ToArray();
        var cooldown = trace.Samples.Where(sample => sample.Phase == "cooldown").ToArray();
        TestAssert.True(baseline.All(sample => sample.CompletedBatches == 0));
        TestAssert.True(cooldown.All(sample => sample.CompletedBatches == 80));
        TestAssert.Equal(loadStart, baseline[^1].Sensor.ReadStartedTimestamp);
        foreach (var regularFrames in new[] { baseline[..^1], cooldown })
        {
            for (var index = 1; index < regularFrames.Length; index++)
                TestAssert.True(time.GetElapsedTime(regularFrames[index - 1].Sensor.ReadStartedTimestamp,
                    regularFrames[index].Sensor.ReadStartedTimestamp) >= TimeSpan.FromMilliseconds(250));
        }

        void Wait(TimeSpan requested)
        {
            var milliseconds = (int)requested.TotalMilliseconds;
            TestAssert.True(milliseconds > 0);
            // Simulate both Thread.Sleep's millisecond truncation and an early wake on the regular interval.
            time.Advance(TimeSpan.FromMilliseconds(milliseconds == 250 ? 249.9 : milliseconds));
        }
    }

    private static void CalibrationScoresOnlyMeasurementWindowBatches()
    {
        var trace = new CalibrationTrace();
        var time = new Clock();
        var device = new CpuReadDevice(time, endDeviceTimeSkewMs: 5);
        var window = CaptureWithCpu(trace, time, device)
            ?? throw new InvalidOperationException("Expected a scored GPU measurement window.");

        var loadStart = trace.FirstBatchCallStarted!.Value;
        TestAssert.True(time.GetElapsedTime(0, loadStart) >= TimeSpan.FromSeconds(2));
        TestAssert.True(time.GetElapsedTime(loadStart, window.Cpu.Start.ReadStartedTimestamp) >= TimeSpan.FromSeconds(2));
        TestAssert.True(time.GetElapsedTime(window.Cpu.Start.ReadCompletedTimestamp, window.Gpu.ReadStartedTimestamp)
            >= TimeSpan.FromSeconds(1));
        TestAssert.Equal(window.Gpu.ReadCompletedTimestamp, window.Cpu.End.ReadStartedTimestamp);
        TestAssert.True(trace.LastBatchCompletionObserved <= window.Gpu.ReadStartedTimestamp);
        TestAssert.Equal(2, device.MeasurementReads);

        TestAssert.Equal(38, trace.CompletedBatches);
        TestAssert.Equal(13, window.CompletedBatches);
        var seconds = time.GetElapsedTime(window.Cpu.Start.ReadCompletedTimestamp, window.Cpu.End.ReadStartedTimestamp).TotalSeconds;
        TestAssert.True(Math.Abs(window.ScoredSeconds - seconds) < 1e-9);
        TestAssert.True(Math.Abs(window.BatchesPerSecond - 13 / seconds) < 1e-9);
        TestAssert.True(time.GetElapsedTime(loadStart, window.Cpu.End.ReadCompletedTimestamp) < TimeSpan.FromSeconds(4));
        TestAssert.Equal(TimeSpan.FromSeconds(2), time.GetElapsedTime(window.Cpu.End.ReadCompletedTimestamp));
    }

    private static void CalibrationRejectsCpuTimingErrorBeyondFiveMilliseconds()
    {
        var trace = new CalibrationTrace();
        var time = new Clock();
        var device = new CpuReadDevice(time, endDeviceTimeSkewMs: 6);

        TestAssert.Throws<InvalidOperationException>(() => CaptureWithCpu(trace, time, device));

        TestAssert.Equal(2, device.MeasurementReads);
        TestAssert.Equal(38, trace.CompletedBatches);
    }

    internal static GpuScoredWindow? CaptureWithCpu(CalibrationTrace trace, Clock time, CpuReadDevice device,
        CancellationToken token = default, Func<bool>? onAc = null, Func<NvmlGpuSample>? read = null)
    {
        var opened = EmiCpuPowerReader.Open(device, time);
        TestAssert.Equal(ControlStatus.Success, opened.Status);
        using var cpu = opened.Value!;
        return GpuCalibrationCapture.Capture(trace, time, time.Advance, read ?? Read, onAc ?? (() => true), 75,
            _ => time.Advance(TimeSpan.FromMilliseconds(80)), token, cpu);

        NvmlGpuSample Read()
        {
            var frame = Frame(time);
            time.Advance(TimeSpan.FromMilliseconds(2));
            return frame with { ReadCompletedTimestamp = time.GetTimestamp() };
        }
    }

    private static void CalibrationStopsBeforeWorkOnOverTemperature()
    {
        var trace = new CalibrationTrace();
        var time = new Clock();
        var calls = 0;
        TestAssert.Throws<InvalidOperationException>(() => GpuCalibrationCapture.Capture(trace, time, time.Advance,
            () => Frame(time) with { TemperatureC = 75 }, () => true, 75, _ => calls++, default));
        TestAssert.Equal(0, calls);
        TestAssert.Equal(75u, trace.Samples.Single().Sensor.TemperatureC);
    }

    private static void CalibrationStopsSubmittingWhenReadFailsOrAcDisconnects()
    {
        foreach (var loseAc in new[] { true, false })
        {
            var trace = new CalibrationTrace();
            var time = new Clock();
            TestAssert.Throws<InvalidOperationException>(() => GpuCalibrationCapture.Capture(trace, time, time.Advance,
                () => time.GetTimestamp() < 2_250 || loseAc ? Frame(time) : throw new InvalidOperationException("read failed"),
                () => time.GetTimestamp() < 2_250 || !loseAc, 75,
                _ => time.Advance(TimeSpan.FromMilliseconds(50)), default));
            TestAssert.Equal(5, trace.CompletedBatches);
            TestAssert.True(trace.LastBatchCompletionObserved == 2_250);
            TestAssert.True(trace.Samples.All(sample => sample.Phase == "baseline"));
        }
    }

    private static void CalibrationInterruptedBatchDoesNotCount()
    {
        var trace = new CalibrationTrace();
        var time = new Clock();
        using var cancellation = new CancellationTokenSource();
        TestAssert.Throws<OperationCanceledException>(() => GpuCalibrationCapture.Capture(trace, time, time.Advance,
            () => Frame(time), () => true, 75, token => { cancellation.Cancel(); token.ThrowIfCancellationRequested(); },
            cancellation.Token));
        TestAssert.Equal(0, trace.CompletedBatches);
        TestAssert.True(trace.FirstBatchCallStarted == 2_000 && trace.LastBatchCompletionObserved is null);
    }

    private static void CalibrationChecksAcBeforeEachBatch()
    {
        var trace = new CalibrationTrace();
        var time = new Clock();
        TestAssert.Throws<InvalidOperationException>(() => GpuCalibrationCapture.Capture(trace, time, time.Advance,
            () => Frame(time), () => time.GetTimestamp() < 2_075, 75,
            _ => time.Advance(TimeSpan.FromMilliseconds(50)), default));

        TestAssert.Equal(2, trace.CompletedBatches);
        TestAssert.Equal(2_100L, time.GetTimestamp());
    }

    private static void CalibrationQueueWaitConsumesCompletionSignal()
    {
        using var completed = new AutoResetEvent(true);
        using var cancellation = new CancellationTokenSource();
        Direct3DCalibrationLoad.WaitForQueueEvent(completed, TimeSpan.FromSeconds(2), cancellation.Token, "test batch");
        TestAssert.True(!completed.WaitOne(0));
    }

    private static void CalibrationQueueWaitTimesOutWithoutCompletion()
    {
        using var completed = new AutoResetEvent(false);
        TestAssert.Throws<TimeoutException>(() => Direct3DCalibrationLoad.WaitForQueueEvent(completed,
            TimeSpan.FromMilliseconds(1), default, "test batch"));
    }

    private static void CalibrationQueueWaitHonorsCancellation()
    {
        using var completed = new AutoResetEvent(true);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        TestAssert.Throws<OperationCanceledException>(() => Direct3DCalibrationLoad.WaitForQueueEvent(completed,
            TimeSpan.FromSeconds(2), cancellation.Token, "test batch"));
    }

    internal static NvmlGpuSample Frame(Clock time) => new(17, 1740, 52,
        time.GetTimestamp(), time.GetTimestamp(), time.TimestampFrequency, TimeSpan.FromSeconds(1));

    internal sealed class CpuReadDevice(Clock time, int endDeviceTimeSkewMs) : IEmiReadDevice
    {
        private static readonly byte[] Metadata = CreateMetadata();
        public int MeasurementReads { get; private set; }

        public bool TryRead(uint request, byte[] output, out uint bytesReturned, out int win32Error)
        {
            switch (request)
            {
                case 0x224000:
                    BinaryPrimitives.WriteUInt16LittleEndian(output, 2);
                    break;
                case 0x224004:
                    BinaryPrimitives.WriteUInt32LittleEndian(output, (uint)Metadata.Length);
                    break;
                case 0x224008:
                    Metadata.CopyTo(output, 0);
                    break;
                case 0x22400C:
                    var started = time.GetTimestamp();
                    time.Advance(TimeSpan.FromMilliseconds(1));
                    var first = ++MeasurementReads == 1;
                    // Apply skew to the shortest local interval between the two reads.
                    var deviceMs = first ? time.GetTimestamp() : started + endDeviceTimeSkewMs;
                    BinaryPrimitives.WriteUInt64LittleEndian(output, first ? 9_000_000_000UL : 18_000_000_000UL);
                    BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(sizeof(ulong)),
                        (ulong)(deviceMs * TimeSpan.TicksPerMillisecond));
                    break;
                default:
                    throw new InvalidOperationException($"Unexpected EMI request 0x{request:X}.");
            }
            bytesReturned = (uint)output.Length;
            win32Error = 0;
            return true;
        }

        public void Dispose() { }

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

    internal sealed class Clock(long timestampFrequency = 1_000) : TimeProvider
    {
        private long _now;
        public override long TimestampFrequency => timestampFrequency;
        public override long GetTimestamp() => _now;
        public void Advance(TimeSpan interval) => _now += interval.Ticks * TimestampFrequency / TimeSpan.TicksPerSecond;
    }
}
