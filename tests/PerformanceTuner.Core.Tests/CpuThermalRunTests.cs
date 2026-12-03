using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using PerformanceTuner.App;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.Core.Tests;

internal static class CpuThermalRunTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(ThermalRunCompletesAtStartBoundaryWithNewSameValueReads), ThermalRunCompletesAtStartBoundaryWithNewSameValueReads),
        (nameof(ThermalRunRejectsChangedTargetAndHotStart), ThermalRunRejectsChangedTargetAndHotStart),
        (nameof(ThermalRunStopsAt85ImmediatelyAfterBatch), ThermalRunStopsAt85ImmediatelyAfterBatch),
        (nameof(ThermalRunRejectsReadFailureAndReadThatExpiresBeforeReturning), ThermalRunRejectsReadFailureAndReadThatExpiresBeforeReturning),
        (nameof(ThermalRunEnforcesCheckGapWithFreshReadings), ThermalRunEnforcesCheckGapWithFreshReadings),
        (nameof(ThermalRunStopsWhenAcIsUnavailable), ThermalRunStopsWhenAcIsUnavailable),
        (nameof(ThermalRunCancelsBeforeWorkAfterBatchAndDuringCleanup), ThermalRunCancelsBeforeWorkAfterBatchAndDuringCleanup),
        (nameof(ThermalRunDoesNotPublishWhenTemperatureCloseFails), ThermalRunDoesNotPublishWhenTemperatureCloseFails),
        (nameof(ThermalRunClosesTemperatureIfEmiOpenFails), ThermalRunClosesTemperatureIfEmiOpenFails),
        (nameof(ThermalEntryRequiresExactFlagBeforeEffects), ThermalEntryRequiresExactFlagBeforeEffects),
        (nameof(ThermalEntryPreservesPartialJsonWhenCollectionThrows), ThermalEntryPreservesPartialJsonWhenCollectionThrows)
    ];

    private static void ThermalRunCompletesAtStartBoundaryWithNewSameValueReads()
    {
        var run = new TestRun();
        run.Pawn.TemperatureCelsius = 80;
        var trace = run.Execute();

        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.Equal(0, trace.Errors.Count);
        TestAssert.True(!trace.Cancelled && !trace.ProductReady);
        TestAssert.Equal(100, trace.TemperatureOpen!.TargetCelsius!.Value);
        TestAssert.Equal(80L, trace.MeasurementWindow!.CompletedHashes);
        TestAssert.Equal(1.0, trace.MeasurementWindow.ScoredSeconds);
        TestAssert.Equal(80.0, trace.MeasurementWindow.HashesPerSecond);
        TestAssert.Equal(10_250L, trace.MeasurementWindow.ScoreStartTimestamp);
        TestAssert.Equal(11_250L, trace.MeasurementWindow.ScoreEndTimestamp);
        TestAssert.True(Math.Abs(trace.MeasurementWindow.CpuPower!.AveragePowerW - 3.6) < 1e-9);
        TestAssert.Equal(25, trace.Batches.Count);
        TestAssert.True(trace.Batches.All(batch => batch.CompletedHashes == 4));
        TestAssert.Equal(52, trace.TemperatureChecks.Count);
        TestAssert.True(trace.TemperatureChecks.All(reading => reading.Ok && reading.TemperatureCelsius == 80));
        TestAssert.True(trace.TemperatureChecks.Select(reading => reading.Call!.BeforeTimestamp)
            .SequenceEqual(run.Pawn.PackageReadStarts));
        TestAssert.True(trace.TemperatureChecks[1].Call!.BeforeTimestamp > trace.TemperatureChecks[0].Call!.BeforeTimestamp);
        TestAssert.Equal(1, run.Pawn.OpenCount);
        TestAssert.Equal(1, run.EmiOpenCount);
        TestAssert.Equal(2, run.Device.MeasurementCount);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.True(trace.TemperatureClose!.Ok && trace.TemperatureClose.Attempted);
    }

    private static void ThermalRunRejectsChangedTargetAndHotStart()
    {
        foreach (var (target, startingTemperature, expectedReason, expectedEmiOpens) in new[]
        {
            (99, 65, "温度参考", 0),
            (100, 81, "启动前温度高于 80", 1)
        })
        {
            var run = new TestRun();
            run.Pawn.TargetCelsius = target;
            run.Pawn.TemperatureCelsius = startingTemperature;
            var trace = run.Execute();

            AssertIncomplete(trace, expectedReason);
            TestAssert.True(trace.WorkloadStartedTimestamp is null);
            TestAssert.Equal(0, trace.Batches.Count);
            TestAssert.Equal(expectedEmiOpens, run.EmiOpenCount);
            TestAssert.Equal(0, run.Device.MeasurementCount);
            TestAssert.Equal(expectedEmiOpens, run.Device.DisposeCount);
            TestAssert.Equal(1, run.Pawn.CloseCount);
        }
    }

    private static void ThermalRunStopsAt85ImmediatelyAfterBatch()
    {
        var run = new TestRun();
        run.Batch = _ =>
        {
            run.Clock.Milliseconds += 50;
            run.Pawn.TemperatureCelsius = 85;
            return 4;
        };
        var trace = run.Execute();

        AssertIncomplete(trace, "达到停测线");
        TestAssert.Equal(1, trace.Batches.Count);
        TestAssert.Equal(2, trace.TemperatureChecks.Count);
        TestAssert.Equal(85, trace.TemperatureChecks[1].TemperatureCelsius!.Value);
        TestAssert.Equal(0, run.Device.MeasurementCount);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static void ThermalRunRejectsReadFailureAndReadThatExpiresBeforeReturning()
    {
        foreach (var (readStatus, readDuration, reason) in new[]
        {
            (unchecked((int)0xC0000001), 0, "package_read_failed"),
            (0, 101, "样本已过期")
        })
        {
            var run = new TestRun();
            run.Pawn.ReadStatus = readStatus;
            run.Pawn.ReadDurationMs = readDuration;
            var trace = run.Execute();

            AssertIncomplete(trace, reason);
            TestAssert.Equal(0, trace.Batches.Count);
            TestAssert.Equal(1, trace.TemperatureChecks.Count);
            var reading = trace.TemperatureChecks[0];
            TestAssert.Equal(readStatus, reading.Call!.NtStatus);
            TestAssert.Equal(10_000L, reading.Call.BeforeTimestamp);
            TestAssert.Equal(10_000L + readDuration, reading.Call.AfterTimestamp);
            TestAssert.Equal(readStatus == 0, reading.Ok);
            TestAssert.Equal(0, run.Device.MeasurementCount);
            TestAssert.Equal(1, run.Device.DisposeCount);
            TestAssert.Equal(1, run.Pawn.CloseCount);
        }
    }

    private static void ThermalRunEnforcesCheckGapWithFreshReadings()
    {
        foreach (int batchDuration in new[] { 100, 101 })
        {
            var run = new TestRun();
            run.Batch = _ => { run.Clock.Milliseconds += batchDuration; return 4; };
            var trace = run.Execute();

            if (batchDuration == 100)
            {
                TestAssert.Equal("capture_completed", trace.Status);
                TestAssert.Equal(40L, trace.MeasurementWindow!.CompletedHashes);
                TestAssert.Equal(0, trace.Errors.Count);
            }
            else
            {
                AssertIncomplete(trace, "检查间隔超限");
                TestAssert.Equal(1, trace.Batches.Count);
                var last = trace.TemperatureChecks[^1];
                TestAssert.True(last.Ok);
                TestAssert.Equal(run.Clock.Milliseconds, last.Call!.BeforeTimestamp);
                TestAssert.Equal(last.Call.BeforeTimestamp, last.Call.AfterTimestamp);
                TestAssert.Equal(0, run.Device.MeasurementCount);
            }
            TestAssert.Equal(1, run.Device.DisposeCount);
            TestAssert.Equal(1, run.Pawn.CloseCount);
        }
    }

    private static void ThermalRunStopsWhenAcIsUnavailable()
    {
        foreach (bool initiallyConnected in new[] { false, true })
        {
            bool onAc = initiallyConnected;
            var run = new TestRun { OnAc = () => onAc };
            run.Batch = _ =>
            {
                run.Clock.Milliseconds += 50;
                onAc = false;
                return 4;
            };
            var trace = run.Execute();

            AssertIncomplete(trace, "交流供电");
            TestAssert.Equal(initiallyConnected ? 1 : 0, trace.Batches.Count);
            TestAssert.Equal(initiallyConnected ? 1 : 0, run.Pawn.OpenCount);
            TestAssert.Equal(initiallyConnected ? 1 : 0, run.EmiOpenCount);
            TestAssert.Equal(initiallyConnected ? 1 : 0, run.Device.DisposeCount);
            TestAssert.Equal(initiallyConnected ? 1 : 0, run.Pawn.CloseCount);
            TestAssert.Equal(0, run.Device.MeasurementCount);
        }
    }

    private static void ThermalRunCancelsBeforeWorkAfterBatchAndDuringCleanup()
    {
        foreach (string stage in new[] { "before", "batch", "emi-close", "dts-close" })
        {
            using var cancellation = new CancellationTokenSource();
            var run = new TestRun();
            if (stage == "before") cancellation.Cancel();
            if (stage == "emi-close") run.Device.OnDispose = cancellation.Cancel;
            if (stage == "dts-close") run.Pawn.OnClose = cancellation.Cancel;
            run.Batch = token =>
            {
                TestAssert.Equal(cancellation.Token, token);
                run.Clock.Milliseconds += 50;
                if (stage == "batch") cancellation.Cancel();
                return 4;
            };
            var trace = run.Execute(token: cancellation.Token);

            TestAssert.Equal("capture_incomplete", trace.Status);
            TestAssert.True(trace.Cancelled && trace.Errors.Count > 0);
            TestAssert.True(trace.MeasurementWindow is null);
            TestAssert.Equal(stage == "before" ? 0 : stage == "batch" ? 1 : 25, trace.Batches.Count);
            TestAssert.Equal(stage.EndsWith("close", StringComparison.Ordinal) ? 2 : 0, run.Device.MeasurementCount);
            TestAssert.Equal(stage == "before" ? 0 : 1, run.Device.DisposeCount);
            TestAssert.Equal(stage == "before" ? 0 : 1, run.Pawn.CloseCount);
        }
    }

    private static void ThermalRunDoesNotPublishWhenTemperatureCloseFails()
    {
        var run = new TestRun();
        run.Pawn.CloseStatus = unchecked((int)0xC0000001);
        var trace = run.Execute();

        AssertIncomplete(trace, "temperature_close_failed");
        TestAssert.Equal(25, trace.Batches.Count);
        TestAssert.Equal(2, run.Device.MeasurementCount);
        TestAssert.True(trace.TemperatureClose!.Attempted && !trace.TemperatureClose.Ok);
        TestAssert.Equal(run.Pawn.CloseStatus, trace.TemperatureClose.Call!.NtStatus);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static void ThermalRunClosesTemperatureIfEmiOpenFails()
    {
        var run = new TestRun();
        run.Device.OpenError = 5;
        var trace = run.Execute();

        AssertIncomplete(trace, "Win32 5");
        TestAssert.Equal(ControlStatus.Unavailable, trace.EmiOpenStatus!.Value);
        TestAssert.Equal(0, trace.Batches.Count);
        TestAssert.Equal(0, trace.TemperatureChecks.Count);
        TestAssert.Equal(0, run.Device.MeasurementCount);
        TestAssert.Equal(1, run.EmiOpenCount);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
        TestAssert.True(trace.TemperatureClose!.Ok);
    }

    private static void ThermalEntryRequiresExactFlagBeforeEffects()
    {
        using var directory = new TestDirectory();
        string unopenedDirectory = Path.Combine(directory.Path, "not-created");
        int collects = 0;
        foreach (var args in new string[][]
        {
            [], ["--read-only"], ["--RUN-SHORT-CPU"],
            ["--run-short-cpu", "extra"], ["--run-short-cpu", "--run-short-cpu"]
        })
        {
            int result = CpuCalibrationEntry.Run(args, unopenedDirectory, (_, _) => collects++);
            TestAssert.Equal(2, result);
            TestAssert.Equal(0, collects);
            TestAssert.True(!Directory.Exists(unopenedDirectory));
            TestAssert.Equal(0, Directory.GetFileSystemEntries(directory.Path).Length);
        }
    }

    private static void ThermalEntryPreservesPartialJsonWhenCollectionThrows()
    {
        using var directory = new TestDirectory();
        var run = new TestRun();
        bool completedBeforeFailure = false;
        int result = CpuCalibrationEntry.Run(["--run-short-cpu"], directory.Path, (trace, token) =>
        {
            run.Execute(trace, token);
            completedBeforeFailure = trace.MeasurementWindow is not null;
            throw new IOException("Synthetic failure after collection.");
        });

        TestAssert.True(completedBeforeFailure);
        TestAssert.Equal(1, result);
        var paths = Directory.GetFiles(directory.Path);
        TestAssert.Equal(1, paths.Length);
        TestAssert.True(Path.GetFileName(paths[0]).StartsWith("cpu-short-result-", StringComparison.Ordinal));
        using var document = JsonDocument.Parse(File.ReadAllText(paths[0]));
        var saved = document.RootElement;
        TestAssert.Equal("capture_incomplete", saved.GetProperty("Status").GetString());
        TestAssert.Equal(JsonValueKind.Null, saved.GetProperty("MeasurementWindow").ValueKind);
        TestAssert.Equal(25, saved.GetProperty("Batches").GetArrayLength());
        TestAssert.Equal(52, saved.GetProperty("TemperatureChecks").GetArrayLength());
        TestAssert.True(saved.GetProperty("TemperatureOpen").GetProperty("Ok").GetBoolean());
        TestAssert.True(saved.GetProperty("TemperatureClose").GetProperty("Ok").GetBoolean());
        TestAssert.True(saved.GetProperty("Errors")[0].GetString()!.Contains("Synthetic failure after collection.", StringComparison.Ordinal));
        TestAssert.True(saved.GetProperty("EndedUtc").GetDateTimeOffset() >= saved.GetProperty("StartedUtc").GetDateTimeOffset());
        TestAssert.True(!saved.GetProperty("ProductReady").GetBoolean());
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static void AssertIncomplete(CpuThermalTrace trace, string reason)
    {
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.MeasurementWindow is null);
        TestAssert.True(trace.Errors.Any(error => error.Contains(reason, StringComparison.Ordinal)));
    }

    private sealed class TestRun
    {
        public FakeClock Clock { get; } = new();
        public FakePawnIo Pawn { get; }
        public FakeEmiDevice Device { get; }
        public Func<bool> OnAc { get; set; } = () => true;
        public Func<CancellationToken, int> Batch { get; set; }
        public int EmiOpenCount { get; private set; }

        public TestRun()
        {
            Pawn = new(Clock);
            Device = new(Clock);
            Batch = _ => { Clock.Milliseconds += 50; return 4; };
        }

        public CpuThermalTrace Execute(CpuThermalTrace? trace = null, CancellationToken token = default)
        {
            trace ??= new();
            CpuThermalRun.Execute(trace, new DtsReader(Pawn, [], Clock), Clock, OnAc, () =>
            {
                EmiOpenCount++;
                return EmiCpuPowerReader.Open(Device, Clock);
            }, Batch, token);
            return trace;
        }
    }

    private sealed class FakeClock : TimeProvider
    {
        public long Milliseconds { get; set; } = 10_000;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(Milliseconds);
    }

    private sealed class FakePawnIo(FakeClock clock) : IPawnIoApi
    {
        public int TargetCelsius { get; set; } = 100;
        public int TemperatureCelsius { get; set; } = 65;
        public int ReadDurationMs { get; set; }
        public int ReadStatus { get; set; }
        public int CloseStatus { get; set; }
        public int OpenCount { get; private set; }
        public int CloseCount { get; private set; }
        public Action? OnClose { get; set; }
        public List<long> PackageReadStarts { get; } = [];

        public int Open(out nint handle) { OpenCount++; handle = 1; return 0; }
        public int Load(nint handle, byte[] module) { TestAssert.Equal((nint)1, handle); return 0; }

        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
        {
            TestAssert.Equal((nint)1, handle);
            returnedCount = 1;
            if (msr == 0x1A2)
            {
                value = (ulong)TargetCelsius << 16;
                return 0;
            }
            TestAssert.Equal(0x1B1U, msr);
            PackageReadStarts.Add(clock.GetTimestamp());
            clock.Milliseconds += ReadDurationMs;
            value = (1UL << 31) | ((ulong)(TargetCelsius - TemperatureCelsius) << 16);
            return ReadStatus;
        }

        public int Close(nint handle)
        {
            TestAssert.Equal((nint)1, handle);
            CloseCount++;
            OnClose?.Invoke();
            return CloseStatus;
        }
    }

    private sealed class FakeEmiDevice : IEmiReadDevice
    {
        private readonly FakeClock _clock;
        private readonly byte[] _metadata;
        public int OpenError { get; set; }
        public int MeasurementCount { get; private set; }
        public int DisposeCount { get; private set; }
        public Action? OnDispose { get; set; }

        public FakeEmiDevice(FakeClock clock)
        {
            _clock = clock;
            byte[] name = Encoding.Unicode.GetBytes("RAPL_Package0_PKG\0");
            _metadata = new byte[74 + name.Length];
            BinaryPrimitives.WriteUInt16LittleEndian(_metadata.AsSpan(66), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(_metadata.AsSpan(72), (ushort)name.Length);
            name.CopyTo(_metadata, 74);
        }

        public bool TryRead(uint request, byte[] output, out uint bytesReturned, out int win32Error)
        {
            bytesReturned = (uint)output.Length;
            win32Error = 0;
            switch (request)
            {
                case 0x224000:
                    win32Error = OpenError;
                    BinaryPrimitives.WriteUInt16LittleEndian(output, 2);
                    return win32Error == 0;
                case 0x224004:
                    BinaryPrimitives.WriteUInt32LittleEndian(output, (uint)_metadata.Length);
                    return true;
                case 0x224008:
                    _metadata.CopyTo(output, 0);
                    return true;
                case 0x22400C:
                    MeasurementCount++;
                    BinaryPrimitives.WriteUInt64LittleEndian(output, (ulong)_clock.Milliseconds * 1_000_000);
                    BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(8), (ulong)_clock.Milliseconds * 10_000);
                    return true;
                default:
                    throw new InvalidOperationException($"Unexpected fake EMI request 0x{request:X}.");
            }
        }

        public void Dispose() { DisposeCount++; OnDispose?.Invoke(); }
    }

    private sealed class TestDirectory : IDisposable
    {
        public string Path { get; }

        public TestDirectory()
        {
            string workspace = System.IO.Path.GetFullPath(JsonStore.AllowedWorkspaceRoot);
            if (!File.Exists(System.IO.Path.Combine(workspace, "README.md")) || !Directory.Exists(System.IO.Path.Combine(workspace, ".tools")))
                throw new InvalidOperationException("Expected the configured project workspace.");
            Path = System.IO.Path.GetFullPath(System.IO.Path.Combine(workspace, ".test-data", "cpu-thermal-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(Path);
        }

        public void Dispose()
        {
            string expectedRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(JsonStore.AllowedWorkspaceRoot, ".test-data"))
                + System.IO.Path.DirectorySeparatorChar;
            if (!Path.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase)
                || !System.IO.Path.GetFileName(Path).StartsWith("cpu-thermal-", StringComparison.Ordinal))
                throw new InvalidOperationException("Test cleanup path escaped its workspace directory.");
            Directory.Delete(Path, recursive: true);
        }
    }
}
