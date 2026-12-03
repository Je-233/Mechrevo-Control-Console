using System.Buffers.Binary;
using System.Text;
using PerformanceTuner.App;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class EmiCpuPowerTests
{
    private const uint GetVersion = 0x224000;
    private const uint GetMetadataSize = 0x224004;
    private const uint GetMetadata = 0x224008;
    private const uint GetMeasurement = 0x22400C;
    private const int IoDeviceError = 1117;
    private const string PackageChannel = "RAPL_Package0_PKG";
    private static readonly CpuThermalLimits TestThermalLimits = new(80, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(200));

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(EmiReadsReorderedPackageInWatts), EmiReadsReorderedPackageInWatts),
        (nameof(EmiRejectsUnsupportedVersionAndShortHeaders), EmiRejectsUnsupportedVersionAndShortHeaders),
        (nameof(EmiRequiresOneExactPackageChannelInValidMetadata), EmiRequiresOneExactPackageChannelInValidMetadata),
        (nameof(EmiWindowTakesOneFrameAtEachEnd), EmiWindowTakesOneFrameAtEachEnd),
        (nameof(EmiSnapshotsPreserveTheOuterWindow), EmiSnapshotsPreserveTheOuterWindow),
        (nameof(EmiRejectsUnchangedOrRegressingCounters), EmiRejectsUnchangedOrRegressingCounters),
        (nameof(EmiFailedBeginDoesNotStartAWindow), EmiFailedBeginDoesNotStartAWindow),
        (nameof(EmiShortOrFailedEndConsumesTheWindow), EmiShortOrFailedEndConsumesTheWindow),
        (nameof(EmiDisposeClosesTheDeviceOnce), EmiDisposeClosesTheDeviceOnce),
        (nameof(CpuCalibrationPairsScoreAndEnergy), CpuCalibrationPairsScoreAndEnergy),
        (nameof(CpuCalibrationClosesEmiWhenTheWindowFails), CpuCalibrationClosesEmiWhenTheWindowFails),
        (nameof(CpuCalibrationClosesEmiWhenCancelledAfterTheFirstFrame), CpuCalibrationClosesEmiWhenCancelledAfterTheFirstFrame),
        (nameof(CpuCalibrationRejectsUnsafeTemperatureBeforeWork), CpuCalibrationRejectsUnsafeTemperatureBeforeWork),
        (nameof(CpuCalibrationStopsWhenTemperatureExpiresBetweenBatches), CpuCalibrationStopsWhenTemperatureExpiresBetweenBatches),
        (nameof(CpuCalibrationRejectsHotTemperatureImmediatelyAfterBatch), CpuCalibrationRejectsHotTemperatureImmediatelyAfterBatch),
        (nameof(CpuCalibrationRejectsHotTemperatureBeforePublishing), CpuCalibrationRejectsHotTemperatureBeforePublishing),
        (nameof(CpuCalibrationRejectsFreshTemperatureAfterLongCheckGap), CpuCalibrationRejectsFreshTemperatureAfterLongCheckGap),
        (nameof(CpuCalibrationIncludesReadDurationInCheckInterval), CpuCalibrationIncludesReadDurationInCheckInterval),
        (nameof(CpuCalibrationRejectsTemperatureReadThatExpiresBeforeReturning), CpuCalibrationRejectsTemperatureReadThatExpiresBeforeReturning),
        (nameof(CpuCalibrationAcceptsExactMaximumCheckInterval), CpuCalibrationAcceptsExactMaximumCheckInterval),
        (nameof(CpuCalibrationRejectsInvalidThermalLimits), CpuCalibrationRejectsInvalidThermalLimits)
    };

    private static void EmiReadsReorderedPackageInWatts()
    {
        var metadata = Metadata((0, "RAPL_Package0_PKG_extra"), (0, "rapl_package0_pkg"), (0, PackageChannel));
        var device = new FakeEmiDevice([.. metadata, 0, 0]);
        device.QueueFrame((100, 200), (700, 800), (9_000_000_000, 20_000_000_000));
        device.QueueFrame((101, 300), (701, 900), (10_875_000_000, 20_003_000_000));
        using var reader = Open(device);

        TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
        var result = reader.EndWindow();

        TestAssert.Equal(ControlStatus.Success, result.Status);
        var window = result.Value!;
        TestAssert.Equal(new EmiCpuEnergyReading(9_000_000_000, 20_000_000_000, 100, 125), window.Start);
        TestAssert.Equal(new EmiCpuEnergyReading(10_875_000_000, 20_003_000_000, 150, 175), window.End);
        TestAssert.Equal(1000L, window.TimestampFrequency);
        // The device reports 6.75 J over 0.3 s.
        TestAssert.True(Math.Abs(window.AveragePowerW - 22.5) < 1e-9);
    }

    private static void EmiRejectsUnsupportedVersionAndShortHeaders()
    {
        foreach (var version in new byte[][] { [1, 0], [2] })
        {
            var device = new FakeEmiDevice();
            device.QueueReply(GetVersion, version);
            AssertOpenUnavailable(device, GetVersion);
        }

        var shortSize = new FakeEmiDevice();
        shortSize.QueueReply(GetVersion, [2, 0]);
        shortSize.QueueReply(GetMetadataSize, [128, 0, 0]);
        AssertOpenUnavailable(shortSize, GetVersion, GetMetadataSize);
    }

    private static void EmiRequiresOneExactPackageChannelInValidMetadata()
    {
        var missing = Metadata((0, "RAPL_Package0_PKG_extra"));
        var wrongUnit = Metadata((1, PackageChannel));
        var duplicate = Metadata((0, PackageChannel), (0, PackageChannel));
        var truncated = Metadata((0, PackageChannel), (0, "Other"))[..^2];
        foreach (var metadata in new[] { missing, wrongUnit, duplicate, truncated })
            AssertOpenUnavailable(new FakeEmiDevice(metadata), GetVersion, GetMetadataSize, GetMetadata);
    }

    private static void EmiWindowTakesOneFrameAtEachEnd()
    {
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        device.QueueFrame((100, 200));
        device.QueueFrame((150, 300));
        using var reader = Open(device);

        TestAssert.Equal(ControlStatus.Unavailable, reader.EndWindow().Status);
        TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
        TestAssert.Equal(ControlStatus.Conflict, reader.BeginWindow().Status);
        var result = reader.EndWindow();
        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.Equal(100UL, result.Value!.Start.EnergyPwh);
        TestAssert.Equal(150UL, result.Value.End.EnergyPwh);
        TestAssert.Equal(ControlStatus.Unavailable, reader.EndWindow().Status);
        TestAssert.Equal(2, device.Requests.Count(request => request == GetMeasurement));
    }

    private static void EmiSnapshotsPreserveTheOuterWindow()
    {
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        foreach (ulong value in new ulong[] { 100, 200, 300, 400 }) device.QueueFrame((value, value));
        using var reader = Open(device);
        TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
        var snapshot = typeof(EmiCpuPowerReader).GetMethod("ReadSnapshot",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        TestAssert.True(snapshot is not null);
        var first = (HardwareResult<EmiCpuEnergyReading>)snapshot!.Invoke(reader, null)!;
        var second = (HardwareResult<EmiCpuEnergyReading>)snapshot.Invoke(reader, null)!;
        TestAssert.Equal(ControlStatus.Success, first.Status);
        TestAssert.Equal(200UL, first.Value.EnergyPwh);
        TestAssert.Equal(300UL, second.Value.EnergyPwh);
        var outer = reader.EndWindow();
        TestAssert.Equal(ControlStatus.Success, outer.Status);
        TestAssert.Equal(100UL, outer.Value!.Start.EnergyPwh);
        TestAssert.Equal(400UL, outer.Value.End.EnergyPwh);
        reader.Dispose();
        TestAssert.Equal(ControlStatus.Unavailable, ((HardwareResult<EmiCpuEnergyReading>)snapshot.Invoke(reader, null)!).Status);
    }

    private static void EmiRejectsUnchangedOrRegressingCounters()
    {
        foreach (var (energy, time) in new (ulong, ulong)[] { (100, 300), (99, 300), (150, 200), (150, 199) })
        {
            var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
            device.QueueFrame((100, 200));
            device.QueueFrame((energy, time));
            using var reader = Open(device);

            TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
            var failed = reader.EndWindow();
            TestAssert.Equal(ControlStatus.Failed, failed.Status);
            TestAssert.True(failed.Value is null);
            TestAssert.Equal(ControlStatus.Unavailable, reader.EndWindow().Status);
        }
    }

    private static void EmiFailedBeginDoesNotStartAWindow()
    {
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        device.QueueReply(GetMeasurement, [], IoDeviceError);
        device.QueueFrame((100, 200));
        device.QueueFrame((150, 300));
        using var reader = Open(device);

        var failed = reader.BeginWindow();
        TestAssert.Equal(ControlStatus.Failed, failed.Status);
        AssertIoError(failed.Reason);
        var unavailable = reader.EndWindow();
        TestAssert.Equal(ControlStatus.Unavailable, unavailable.Status);
        TestAssert.True(unavailable.Value is null);
        TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
        var result = reader.EndWindow();
        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.Equal(100UL, result.Value!.Start.EnergyPwh);
    }

    private static void EmiShortOrFailedEndConsumesTheWindow()
    {
        foreach (var error in new[] { 0, IoDeviceError })
        {
            var device = new FakeEmiDevice(Metadata((0, PackageChannel), (0, "Other")));
            device.QueueFrame((100, 200), (600, 700));
            if (error == 0)
                device.QueueFrame((150, 300));
            else
                device.QueueReply(GetMeasurement, [], error);
            device.QueueFrame((200, 400), (610, 710));
            device.QueueFrame((250, 500), (620, 720));
            using var reader = Open(device);

            TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
            var failed = reader.EndWindow();
            TestAssert.Equal(ControlStatus.Failed, failed.Status);
            TestAssert.True(failed.Value is null);
            if (error != 0) AssertIoError(failed.Reason);
            TestAssert.Equal(ControlStatus.Unavailable, reader.EndWindow().Status);

            TestAssert.Equal(ControlStatus.Success, reader.BeginWindow().Status);
            var result = reader.EndWindow();
            TestAssert.Equal(ControlStatus.Success, result.Status);
            TestAssert.Equal(200UL, result.Value!.Start.EnergyPwh);
        }
    }

    private static void EmiDisposeClosesTheDeviceOnce()
    {
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        var reader = Open(device);

        reader.Dispose();
        TestAssert.Equal(1, device.DisposeCount);
        reader.Dispose();
        TestAssert.Equal(1, device.DisposeCount);
        TestAssert.Equal(3, device.Requests.Count);
    }

    private static void CpuCalibrationPairsScoreAndEnergy()
    {
        var clock = new CaptureClock();
        var trace = new List<string>();
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)), () =>
        {
            trace.Add("energy");
            clock.Milliseconds += 2;
        });
        device.QueueFrame((10_000_000_000, 40_000_000));
        device.QueueFrame((11_510_000_000, 43_020_000));
        var opened = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, opened.Status);
        var score = CpuCalibrationCapture.CaptureWithPower(clock, token =>
        {
            trace.Add("batch");
            clock.Milliseconds += 100;
            return CpuHashLoad.RunBatch(2, 2, token);
        }, () => FreshTemperature(clock), TestThermalLimits, TimeSpan.FromMilliseconds(150), TimeSpan.FromMilliseconds(250),
            CancellationToken.None, opened.Value!, TimeSpan.FromMilliseconds(2));

        TestAssert.True(trace.SequenceEqual(new[] { "batch", "batch", "energy", "batch", "batch", "batch", "energy" }));
        TestAssert.Equal(12L, score.CompletedHashes);
        TestAssert.Equal(202L, score.ScoreStartTimestamp);
        TestAssert.Equal(502L, score.ScoreEndTimestamp);
        TestAssert.Equal(0.3, score.ScoredSeconds);
        TestAssert.Equal(40.0, score.HashesPerSecond);
        TestAssert.Equal(score.ScoreStartTimestamp, score.CpuPower!.Start.ReadCompletedTimestamp);
        TestAssert.Equal(score.ScoreEndTimestamp, score.CpuPower.End.ReadStartedTimestamp);
        TestAssert.True(Math.Abs(18 - score.CpuPower.AveragePowerW) < 1e-9);
        TestAssert.Equal(1, device.DisposeCount);
    }

    private static void CpuCalibrationClosesEmiWhenTheWindowFails()
    {
        foreach (var endReadFails in new[] { false, true })
        {
            var clock = new CaptureClock();
            var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
            device.QueueFrame((10_000_000_000, 40_000_000));
            if (endReadFails)
                device.QueueReply(GetMeasurement, [], IoDeviceError);
            else
                device.QueueFrame((11_510_000_000, 42_000_000));
            var opened = EmiCpuPowerReader.Open(device, clock);
            TestAssert.Equal(ControlStatus.Success, opened.Status);

            try
            {
                CpuCalibrationCapture.CaptureWithPower(clock, _ => { clock.Milliseconds += 100; return 4; },
                    () => FreshTemperature(clock), TestThermalLimits, TimeSpan.Zero, TimeSpan.FromMilliseconds(100), CancellationToken.None,
                    opened.Value!, TimeSpan.FromMilliseconds(2));
                throw new Exception("Expected incomplete or misaligned CPU measurement to fail.");
            }
            catch (InvalidOperationException error)
            {
                TestAssert.True(error.Message.Contains(endReadFails ? "Win32 1117" : "计分时间不一致", StringComparison.Ordinal));
            }
            TestAssert.Equal(1, device.DisposeCount);
        }
    }

    private static void CpuCalibrationClosesEmiWhenCancelledAfterTheFirstFrame()
    {
        var clock = new CaptureClock();
        using var cancellation = new CancellationTokenSource();
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)), cancellation.Cancel);
        device.QueueFrame((10_000_000_000, 40_000_000));
        var opened = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, opened.Status);

        TestAssert.Throws<OperationCanceledException>(() => CpuCalibrationCapture.CaptureWithPower(clock,
            _ => throw new InvalidOperationException("Cancelled capture submitted work."), () => FreshTemperature(clock), TestThermalLimits,
            TimeSpan.Zero, TimeSpan.FromMilliseconds(100), cancellation.Token, opened.Value!, TimeSpan.FromMilliseconds(2)));
        TestAssert.Equal(1, device.Requests.Count(request => request == GetMeasurement));
        TestAssert.Equal(1, device.DisposeCount);
    }

    private static void CpuCalibrationRejectsUnsafeTemperatureBeforeWork()
    {
        (HardwareResult<CpuTemperatureSample> Reading, string Message)[] cases =
        [
            (new(ControlStatus.Unavailable, new(65, 500), "模拟传感器故障"), "模拟传感器故障"),
            (new(ControlStatus.Success), "CPU 温度读取失败"),
            (new(ControlStatus.Success, new(0, 500)), "CPU 温度读数无效"),
            (new(ControlStatus.Success, new(double.NaN, 500)), "CPU 温度读数无效"),
            (new(ControlStatus.Success, new(65, null)), "缺少可信采样时间"),
            (new(ControlStatus.Success, new(65, 501)), "采样时间无效"),
            (new(ControlStatus.Success, new(65, 299)), "样本已过期"),
            (new(ControlStatus.Success, new(80, 500)), "达到停测线")
        ];
        foreach (var (reading, message) in cases)
        {
            var clock = new CaptureClock { Milliseconds = 500 };
            var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
            var opened = EmiCpuPowerReader.Open(device, clock);
            TestAssert.Equal(ControlStatus.Success, opened.Status);

            try
            {
                CpuCalibrationCapture.CaptureWithPower(clock, _ => throw new Exception("Unsafe capture submitted work."),
                    () => reading, TestThermalLimits, TimeSpan.Zero, TimeSpan.FromMilliseconds(100), default,
                    opened.Value!, TimeSpan.Zero);
                throw new Exception("Expected an unsafe temperature to stop capture.");
            }
            catch (InvalidOperationException error)
            {
                TestAssert.True(error.Message.Contains(message, StringComparison.Ordinal));
            }

            TestAssert.True(!device.Requests.Contains(GetMeasurement));
            TestAssert.Equal(1, device.DisposeCount);
        }
    }

    private static void CpuCalibrationStopsWhenTemperatureExpiresBetweenBatches()
    {
        var clock = new CaptureClock();
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        device.QueueFrame((10_000_000_000, 40_000_000));
        var opened = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, opened.Status);
        var cached = FreshTemperature(clock);
        var batches = 0;

        TestAssert.Throws<InvalidOperationException>(() => CpuCalibrationCapture.CaptureWithPower(clock, _ =>
        {
            batches++;
            clock.Milliseconds += 100;
            return 4;
        }, () => cached, TestThermalLimits, TimeSpan.Zero, TimeSpan.FromMilliseconds(400), default,
            opened.Value!, TimeSpan.Zero));

        TestAssert.Equal(3, batches);
        TestAssert.Equal(1, device.Requests.Count(request => request == GetMeasurement));
        TestAssert.Equal(1, device.DisposeCount);
    }

    private static void CpuCalibrationRejectsHotTemperatureImmediatelyAfterBatch()
    {
        foreach (var warmupMs in new[] { 0, 200 })
        {
            var clock = new CaptureClock();
            var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
            device.QueueFrame((10_000_000_000, 40_000_000));
            var opened = EmiCpuPowerReader.Open(device, clock);
            TestAssert.Equal(ControlStatus.Success, opened.Status);
            var batches = 0;

            try
            {
                CpuCalibrationCapture.CaptureWithPower(clock, _ =>
                {
                    batches++;
                    clock.Milliseconds += 100;
                    return 4;
                }, () => new(ControlStatus.Success, new(clock.Milliseconds == 0 ? 65 : 81, clock.GetTimestamp())),
                    TestThermalLimits, TimeSpan.FromMilliseconds(warmupMs), TimeSpan.FromMilliseconds(100), default,
                    opened.Value!, TimeSpan.Zero);
                throw new Exception("Expected post-batch overtemperature to stop capture.");
            }
            catch (InvalidOperationException error)
            {
                TestAssert.True(error.Message.Contains("达到停测线", StringComparison.Ordinal));
            }

            TestAssert.Equal(1, batches);
            TestAssert.Equal(warmupMs == 0 ? 1 : 0, device.Requests.Count(request => request == GetMeasurement));
            TestAssert.Equal(1, device.DisposeCount);
        }
    }

    private static void CpuCalibrationRejectsHotTemperatureBeforePublishing()
    {
        var clock = new CaptureClock();
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        device.QueueFrame((10_000_000_000, 40_000_000));
        device.QueueFrame((11_000_000_000, 41_000_000));
        var opened = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, opened.Status);

        TestAssert.Throws<InvalidOperationException>(() => CpuCalibrationCapture.CaptureWithPower(clock, _ =>
        {
            clock.Milliseconds += 100;
            return 4;
        }, () => new(ControlStatus.Success, new(device.Requests.Count(request => request == GetMeasurement) == 2 ? 81 : 65,
                clock.GetTimestamp())),
            TestThermalLimits, TimeSpan.Zero, TimeSpan.FromMilliseconds(100), default, opened.Value!, TimeSpan.Zero));

        TestAssert.Equal(2, device.Requests.Count(request => request == GetMeasurement));
        TestAssert.Equal(1, device.DisposeCount);
    }

    private static void CpuCalibrationRejectsFreshTemperatureAfterLongCheckGap()
    {
        var clock = new CaptureClock();
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        device.QueueFrame((10_000_000_000, 40_000_000));
        var opened = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, opened.Status);
        var batches = 0;

        try
        {
            CpuCalibrationCapture.CaptureWithPower(clock, _ =>
            {
                batches++;
                clock.Milliseconds += 201;
                return 4;
            }, () => FreshTemperature(clock), TestThermalLimits, TimeSpan.Zero, TimeSpan.FromMilliseconds(500),
                default, opened.Value!, TimeSpan.Zero);
            throw new Exception("Expected the check gap to fail despite a newly timestamped reading.");
        }
        catch (InvalidOperationException error)
        {
            TestAssert.True(error.Message.Contains("温控检查间隔超限", StringComparison.Ordinal));
        }

        TestAssert.Equal(1, batches);
        TestAssert.Equal(1, device.Requests.Count(request => request == GetMeasurement));
        TestAssert.Equal(1, device.DisposeCount);
    }

    private static void CpuCalibrationIncludesReadDurationInCheckInterval()
    {
        var clock = new CaptureClock();
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        device.QueueFrame((10_000_000_000, 40_000_000));
        var opened = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, opened.Status);
        var batches = 0;

        try
        {
            CpuCalibrationCapture.CaptureWithPower(clock, _ =>
            {
                batches++;
                clock.Milliseconds += 190;
                return 4;
            }, () =>
            {
                long readStarted = clock.GetTimestamp();
                if (batches > 0) clock.Milliseconds += 11;
                return new(ControlStatus.Success, new(65, readStarted));
            }, TestThermalLimits, TimeSpan.Zero, TimeSpan.FromMilliseconds(500), default, opened.Value!, TimeSpan.Zero);
            throw new Exception("Expected 190 ms of work plus 11 ms of reading to exceed the check interval.");
        }
        catch (InvalidOperationException error)
        {
            TestAssert.True(error.Message.Contains("温控检查间隔超限", StringComparison.Ordinal));
        }

        TestAssert.Equal(201L, clock.Milliseconds);
        TestAssert.Equal(1, batches);
        TestAssert.Equal(1, device.Requests.Count(request => request == GetMeasurement));
        TestAssert.Equal(1, device.DisposeCount);
    }

    private static void CpuCalibrationRejectsTemperatureReadThatExpiresBeforeReturning()
    {
        var clock = new CaptureClock();
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        var opened = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, opened.Status);

        try
        {
            CpuCalibrationCapture.CaptureWithPower(clock, _ => throw new Exception("Expired read submitted work."),
                () =>
                {
                    long readStarted = clock.GetTimestamp();
                    clock.Milliseconds += 201;
                    return new(ControlStatus.Success, new(65, readStarted));
                }, TestThermalLimits, TimeSpan.Zero, TimeSpan.FromMilliseconds(100), default,
                opened.Value!, TimeSpan.Zero);
            throw new Exception("Expected the read duration to count towards sample age.");
        }
        catch (InvalidOperationException error)
        {
            TestAssert.True(error.Message.Contains("样本已过期", StringComparison.Ordinal));
        }

        TestAssert.True(!device.Requests.Contains(GetMeasurement));
        TestAssert.Equal(1, device.DisposeCount);
    }

    private static void CpuCalibrationAcceptsExactMaximumCheckInterval()
    {
        var clock = new CaptureClock();
        var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
        device.QueueFrame((10_000_000_000, 40_000_000));
        device.QueueFrame((11_000_000_000, 42_000_000));
        var opened = EmiCpuPowerReader.Open(device, clock);
        TestAssert.Equal(ControlStatus.Success, opened.Status);

        var score = CpuCalibrationCapture.CaptureWithPower(clock, _ =>
        {
            clock.Milliseconds += 200;
            return 4;
        }, () => FreshTemperature(clock), TestThermalLimits, TimeSpan.Zero, TimeSpan.FromMilliseconds(100),
            default, opened.Value!, TimeSpan.Zero);

        TestAssert.Equal(4L, score.CompletedHashes);
        TestAssert.Equal(0.2, score.ScoredSeconds);
        TestAssert.Equal(2, device.Requests.Count(request => request == GetMeasurement));
        TestAssert.Equal(1, device.DisposeCount);
    }

    private static void CpuCalibrationRejectsInvalidThermalLimits()
    {
        foreach (var limits in new[] { new CpuThermalLimits(double.PositiveInfinity, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)),
            new(0, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)), new(80, TimeSpan.Zero, TimeSpan.FromSeconds(1)),
            new(80, TimeSpan.FromSeconds(1), TimeSpan.Zero), new(80, TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1)) })
        {
            var clock = new CaptureClock();
            var device = new FakeEmiDevice(Metadata((0, PackageChannel)));
            var opened = EmiCpuPowerReader.Open(device, clock);
            TestAssert.Equal(ControlStatus.Success, opened.Status);

            TestAssert.Throws<ArgumentOutOfRangeException>(() => CpuCalibrationCapture.CaptureWithPower(clock,
                _ => throw new Exception("Invalid limits submitted work."),
                () => throw new Exception("Invalid limits reached the temperature source."), limits,
                TimeSpan.Zero, TimeSpan.FromMilliseconds(100), default, opened.Value!, TimeSpan.Zero));
            TestAssert.True(!device.Requests.Contains(GetMeasurement));
            TestAssert.Equal(1, device.DisposeCount);
        }
    }

    private static HardwareResult<CpuTemperatureSample> FreshTemperature(CaptureClock clock) =>
        new(ControlStatus.Success, new(65, clock.GetTimestamp()));

    private static EmiCpuPowerReader Open(FakeEmiDevice device)
    {
        var result = EmiCpuPowerReader.Open(device, new FakeTime());
        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.Equal(0, device.DisposeCount);
        TestAssert.True(device.Requests.SequenceEqual(new[] { GetVersion, GetMetadataSize, GetMetadata }));
        return result.Value!;
    }

    private static void AssertOpenUnavailable(FakeEmiDevice device, params uint[] requests)
    {
        var result = EmiCpuPowerReader.Open(device, new FakeTime());
        TestAssert.Equal(ControlStatus.Unavailable, result.Status);
        TestAssert.True(result.Value is null);
        TestAssert.Equal(1, device.DisposeCount);
        TestAssert.True(device.Requests.SequenceEqual(requests));
    }

    private static void AssertIoError(string? reason) =>
        TestAssert.True(reason?.Contains(IoDeviceError.ToString(), StringComparison.Ordinal) == true);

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

    private sealed class FakeTime : TimeProvider
    {
        private long _next = 100;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp()
        {
            var timestamp = _next;
            _next += 25;
            return timestamp;
        }
    }

    private sealed class CaptureClock : TimeProvider
    {
        public long Milliseconds { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds;
    }

    private sealed class FakeEmiDevice : IEmiReadDevice
    {
        private readonly Queue<(uint Request, byte[] Data, int Error)> _replies = new();
        private readonly Action? _onMeasurement;
        public List<uint> Requests { get; } = new();
        public int DisposeCount { get; private set; }

        public FakeEmiDevice() { }

        public FakeEmiDevice(byte[] metadata, Action? onMeasurement = null)
        {
            _onMeasurement = onMeasurement;
            QueueReply(GetVersion, [2, 0]);
            var size = new byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(size, (uint)metadata.Length);
            QueueReply(GetMetadataSize, size);
            QueueReply(GetMetadata, metadata);
        }

        public void QueueReply(uint request, byte[] data, int error = 0) => _replies.Enqueue((request, data, error));

        public void QueueFrame(params (ulong Energy, ulong Time)[] channels)
        {
            var frame = new byte[16 * channels.Length];
            for (var index = 0; index < channels.Length; index++)
            {
                var (energy, time) = channels[index];
                BinaryPrimitives.WriteUInt64LittleEndian(frame.AsSpan(16 * index), energy);
                BinaryPrimitives.WriteUInt64LittleEndian(frame.AsSpan(16 * index + 8), time);
            }
            QueueReply(GetMeasurement, frame);
        }

        public bool TryRead(uint request, byte[] output, out uint bytesReturned, out int win32Error)
        {
            Requests.Add(request);
            if (request == GetMeasurement) _onMeasurement?.Invoke();
            var response = _replies.Dequeue();
            TestAssert.Equal(response.Request, request);
            response.Data.CopyTo(output, 0);
            bytesReturned = (uint)response.Data.Length;
            win32Error = response.Error;
            return win32Error == 0;
        }

        public void Dispose() => DisposeCount++;
    }
}
