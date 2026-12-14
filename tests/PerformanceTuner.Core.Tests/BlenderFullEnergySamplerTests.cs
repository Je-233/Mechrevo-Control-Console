using System.Buffers.Binary;
using System.Text;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.App;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderFullEnergySamplerTests
{
    private const uint GetVersion = 0x224000;
    private const uint GetMetadataSize = 0x224004;
    private const uint GetMetadata = 0x224008;
    private const uint GetMeasurement = 0x22400C;
    private const string PackageChannel = "RAPL_Package0_PKG";

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(FullEnergySamplerSerializesSuiteRenderAndPeriodicReads), FullEnergySamplerSerializesSuiteRenderAndPeriodicReads),
        (nameof(FullEnergySamplerDrainsBeforeCloseAndKeepsCleanupFailureFatal), FullEnergySamplerDrainsBeforeCloseAndKeepsCleanupFailureFatal),
        (nameof(FullEnergyReadFailureKeepsCompleteScoresAndRawSequence), FullEnergyReadFailureKeepsCompleteScoresAndRawSequence),
        (nameof(FullEnergySevenSuitesSerializeOnceAndKeepScores), FullEnergySevenSuitesSerializeOnceAndKeepScores)
    ];

    private static void FullEnergySamplerSerializesSuiteRenderAndPeriodicReads()
    {
        var clock = new SamplerClock();
        using var device = new BlockingEmiDevice(clock);
        using var reader = Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
        var trace = Trace();
        using var sampler = new BlenderFullEnergySampler(reader, clock, trace);

        sampler.Start(CancellationToken.None);
        TestAssert.True(device.PeriodicReadEntered.Wait(TimeSpan.FromSeconds(2)));

        var render = Task.Run(sampler.ReadSnapshot);
        var end = Task.Run(sampler.EndWindow);
        Thread.Sleep(20);
        TestAssert.True(!render.IsCompleted && !end.IsCompleted);
        TestAssert.Equal(1, device.MaxActiveReads);

        device.ReleasePeriodicRead.Set();
        TestAssert.Equal(ControlStatus.Success, render.GetAwaiter().GetResult().Status);
        TestAssert.Equal(ControlStatus.Success, end.GetAwaiter().GetResult().Status);
        clock.Milliseconds = 21_001;
        sampler.StopAndDrain();

        TestAssert.True(trace.SamplingJoined == true);
        TestAssert.True(trace.Samples.Count >= 1);
        TestAssert.Equal(trace.Samples.Count, trace.Samples.Select(sample => sample.Sequence).Distinct().Count());
        TestAssert.True(trace.Samples.Zip(trace.Samples.Skip(1)).All(pair => pair.Second.Sequence > pair.First.Sequence));
        TestAssert.True(device.MaxActiveReads == 1);
    }

    private static void FullEnergySamplerDrainsBeforeCloseAndKeepsCleanupFailureFatal()
    {
        var clock = new SamplerClock();
        var device = new BlockingEmiDevice(clock) { ThrowOnDispose = true };
        var reader = Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
        var trace = Trace();
        using var sampler = new BlenderFullEnergySampler(reader, clock, trace);
        sampler.Start(CancellationToken.None);
        TestAssert.True(device.PeriodicReadEntered.Wait(TimeSpan.FromSeconds(2)));

        var stopped = Task.Run(sampler.StopAndDrain);
        Thread.Sleep(20);
        TestAssert.True(!stopped.IsCompleted && trace.SamplingJoined != true);
        TestAssert.Equal(0, device.DisposeCount);
        device.ReleasePeriodicRead.Set();
        stopped.GetAwaiter().GetResult();
        TestAssert.True(trace.SamplingJoined == true);
        TestAssert.Equal(0, device.DisposeCount);

        var end = sampler.EndWindow();
        TestAssert.Equal(ControlStatus.Success, end.Status);
        TestAssert.Throws<IOException>(() => reader.Dispose());
        TestAssert.Equal(1, device.DisposeCount);
        TestAssert.True(trace.SamplingJoined == true);
    }

    private static void FullEnergySevenSuitesSerializeOnceAndKeepScores()
    {
        string root = BlenderFullCpuTests.Root();
        Type fixtureType = typeof(BlenderOpenDataCaptureTests).GetNestedType("TestRun", BindingFlags.NonPublic)!;
        object fixture = Activator.CreateInstance(fixtureType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [null, root, false], null)!;
        fixtureType.GetProperty("FullCpu")!.SetValue(fixture, true);
        fixtureType.GetProperty("ConfirmedProfile")!.SetValue(fixture, "游戏");
        object device = fixtureType.GetProperty("EmiDevice")!.GetValue(fixture)!;
        object process = fixtureType.GetProperty("Process")!.GetValue(fixture)!;
        using var sampled = new ManualResetEventSlim();
        device.GetType().GetProperty("FailMeasurementAt")!.SetValue(device, 2);
        device.GetType().GetProperty("Observe")!.SetValue(device, (Action<string>)(step => { if (step == "emi-2") sampled.Set(); }));
        int suite = 0;
        process.GetType().GetProperty("Observe")!.SetValue(process, (Action<string>)(step =>
        {
            if (step == "start" && Interlocked.Increment(ref suite) == 1)
                TestAssert.True(sampled.Wait(TimeSpan.FromSeconds(2)));
        }));
        var trace = ((Task<BlenderOpenDataCaptureTrace>)fixtureType.GetMethod("ExecuteAsync")!.Invoke(fixture,
            [CancellationToken.None, false, false, null, null])!).GetAwaiter().GetResult();
        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.Equal(0, trace.Errors.Count);
        TestAssert.Equal(7, trace.Suites.Count);
        TestAssert.Equal(21, trace.Suites.Sum(item => item.Scenes.Count));
        TestAssert.True(trace.Summary is not null && trace.Suites.All(item => item.FullEnergy?.SamplingJoined == true));
        TestAssert.True(trace.Suites[0].FullEnergy!.Samples.Any(item => item.Error is not null && item.EnergyPwh is null));
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var json = JsonSerializer.SerializeToNode(trace, options)!;
        string serialized = json.ToJsonString();
        TestAssert.Equal(7, serialized.Split("\"fullEnergy\":", StringSplitOptions.None).Length - 1);
        TestAssert.True(json["fullCpuEnergy"] is null);
        foreach (var item in json["suites"]!.AsArray()) item!.AsObject().Remove("fullEnergy");
        int bytesWithEnergy = Encoding.UTF8.GetByteCount(serialized), bytesWithout = Encoding.UTF8.GetByteCount(json.ToJsonString());
        File.WriteAllText(Path.Combine(root, "serialization-size.json"), JsonSerializer.Serialize(new
            { bytesWithEnergy, bytesWithoutEnergy = bytesWithout, addedBytes = bytesWithEnergy - bytesWithout, fixtureOnly = true }));
        TestAssert.True(bytesWithEnergy > bytesWithout);
        var legacy = JsonSerializer.SerializeToElement(new BlenderOpenDataSuiteTrace(), options);
        TestAssert.True(!legacy.TryGetProperty("fullEnergy", out _));
    }

    private static void FullEnergyReadFailureKeepsCompleteScoresAndRawSequence()
    {
        var clock = new SamplerClock();
        using var device = new BlockingEmiDevice(clock) { FailMeasurementAt = 2 };
        using var reader = Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
        var trace = Trace();
        using var sampler = new BlenderFullEnergySampler(reader, clock, trace);

        sampler.Start(CancellationToken.None);
        TestAssert.True(device.PeriodicReadEntered.Wait(TimeSpan.FromSeconds(2)));
        device.ReleasePeriodicRead.Set();
        sampler.StopAndDrain();
        var end = sampler.EndWindow();

        TestAssert.Equal(ControlStatus.Success, end.Status);
        TestAssert.True(trace.Samples.Count >= 1);
        TestAssert.True(trace.Samples.Any(sample => sample.EnergyPwh is null && sample.Error is not null));
        TestAssert.True(trace.Samples.Select(sample => sample.Sequence).SequenceEqual(
            Enumerable.Range(1, trace.Samples.Count).Select(value => (long)value)));
        TestAssert.True(trace.Issue is null);
        TestAssert.True(trace.SamplingJoined == true);
    }

    private static CpuFullEnergyTrace Trace() => new()
    {
        RunId = Guid.NewGuid(), CaptureId = Guid.NewGuid(), Phase = "scoring", Index = 1,
        SourceId = "emi-v2/RAPL_Package0_PKG", TimestampFrequency = 1000,
        TargetIntervalMilliseconds = 250
    };

    private static EmiCpuPowerReader Open(BlockingEmiDevice device, SamplerClock clock)
    {
        var result = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, result.Status);
        return result.Value!;
    }

    private sealed class SamplerClock : TimeProvider
    {
        public long Milliseconds { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds++;
    }

    private sealed class BlockingEmiDevice : IEmiReadDevice
    {
        private readonly SamplerClock _clock;
        private readonly Queue<(uint Request, byte[] Data, int Error)> _replies = new();
        private int _activeReads;
        private int _measurementCount;
        private ulong _lastDeviceTime;
        private ulong _lastEnergy;

        public BlockingEmiDevice(SamplerClock clock)
        {
            _clock = clock;
            byte[] metadata = Metadata((0, PackageChannel));
            QueueReply(GetVersion, [2, 0]);
            var size = new byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(size, (uint)metadata.Length);
            QueueReply(GetMetadataSize, size);
            QueueReply(GetMetadata, metadata);
        }

        public ManualResetEventSlim PeriodicReadEntered { get; } = new(false);
        public ManualResetEventSlim ReleasePeriodicRead { get; } = new(false);
        public int MaxActiveReads { get; private set; }
        public int DisposeCount { get; private set; }
        public int FailMeasurementAt { get; set; }
        public bool ThrowOnDispose { get; set; }

        public void QueueReply(uint request, byte[] data, int error = 0) => _replies.Enqueue((request, data, error));

        public bool TryRead(uint request, byte[] output, out uint bytesReturned, out int win32Error)
        {
            if (request == GetMeasurement)
            {
                _measurementCount++;
                int active = Interlocked.Increment(ref _activeReads);
                MaxActiveReads = Math.Max(MaxActiveReads, active);
                try
                {
                    if (_measurementCount == 2)
                    {
                        PeriodicReadEntered.Set();
                        ReleasePeriodicRead.Wait(TimeSpan.FromSeconds(2));
                    }
                    if (FailMeasurementAt == _measurementCount)
                    {
                        bytesReturned = 0;
                        win32Error = 1117;
                        return false;
                    }
                    _lastDeviceTime = Math.Max(_lastDeviceTime + 10_000, (ulong)_clock.Milliseconds * 10_000);
                    _lastEnergy = _lastDeviceTime * 1000;
                    BinaryPrimitives.WriteUInt64LittleEndian(output, _lastEnergy);
                    BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(8), _lastDeviceTime);
                    bytesReturned = (uint)output.Length;
                    win32Error = 0;
                    return true;
                }
                finally { Interlocked.Decrement(ref _activeReads); }
            }

            var response = _replies.Dequeue();
            TestAssert.Equal(response.Request, request);
            response.Data.CopyTo(output, 0);
            bytesReturned = (uint)response.Data.Length;
            win32Error = response.Error;
            return win32Error == 0;
        }

        public void Dispose()
        {
            DisposeCount++;
            if (ThrowOnDispose) throw new IOException("Synthetic EMI close failure.");
        }

        private static byte[] Metadata(params (uint Unit, string Name)[] channels)
        {
            var names = channels.Select(channel => Encoding.Unicode.GetBytes(channel.Name + '\0')).ToArray();
            var metadata = new byte[68 + names.Sum(name => 6 + name.Length)];
            BinaryPrimitives.WriteUInt16LittleEndian(metadata.AsSpan(66), (ushort)channels.Length);
            var offset = 68;
            for (var index = 0; index < channels.Length; index++)
            {
                var name = names[index];
                BinaryPrimitives.WriteUInt32LittleEndian(metadata.AsSpan(offset), channels[index].Unit);
                BinaryPrimitives.WriteUInt16LittleEndian(metadata.AsSpan(offset + 4), (ushort)name.Length);
                name.CopyTo(metadata, offset + 6);
                offset += 6 + name.Length;
            }
            return metadata;
        }
    }
}
