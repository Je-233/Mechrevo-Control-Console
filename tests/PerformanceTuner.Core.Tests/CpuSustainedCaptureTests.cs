using System.Buffers.Binary;
using System.Text.Json;
using System.Text;
using System.Security.Cryptography;
using PerformanceTuner.App;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.Core.Tests;

internal static class CpuSustainedCaptureTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(CapturesAllThirteenWindowsWithActualDurationsAndRawPowerFrames), CapturesAllThirteenWindowsWithActualDurationsAndRawPowerFrames),
        (nameof(StopsAt85AndPreservesPartialWindowEvidence), StopsAt85AndPreservesPartialWindowEvidence),
        (nameof(RejectsUnsafePreconditionsBeforeLoad), RejectsUnsafePreconditionsBeforeLoad),
        (nameof(PreservesPartialWindowEvidenceOnCancellationAndFailures), PreservesPartialWindowEvidenceOnCancellationAndFailures),
        (nameof(PreservesEndPowerFrameWhenCounterWindowIsInvalid), PreservesEndPowerFrameWhenCounterWindowIsInvalid),
        (nameof(DoesNotInventWindowEndWhenPowerStartReadFails), DoesNotInventWindowEndWhenPowerStartReadFails),
        (nameof(SustainedEntryRequiresExactFlagBeforeEffects), SustainedEntryRequiresExactFlagBeforeEffects),
        (nameof(SustainedEntryWritesUniqueEvidenceAndKeepsShortModeSeparate), SustainedEntryWritesUniqueEvidenceAndKeepsShortModeSeparate),
        (nameof(SustainedEntryPreservesJsonAndReportsSidecarCollision), SustainedEntryPreservesJsonAndReportsSidecarCollision)
    ];

    private static void CapturesAllThirteenWindowsWithActualDurationsAndRawPowerFrames()
    {
        var run = new TestRun();
        var trace = run.Execute();

        TestAssert.Equal("capture_completed", trace.Status);
        TestAssert.True(!trace.ProductReady && trace.StabilityAssessment == "not_assessed");
        TestAssert.Equal(10, trace.WarmupWindows.Count);
        TestAssert.Equal(3, trace.ScoringWindows.Count);
        foreach (var window in trace.WarmupWindows.Concat(trace.ScoringWindows))
        {
            TestAssert.Equal(30, window.TargetDurationSeconds);
            TestAssert.Equal(30.084, window.ActualSeconds!.Value);
            TestAssert.Equal(1_308L, window.CompletedHashes);
            TestAssert.Equal("complete", window.Status);
            TestAssert.Equal(36d, window.AveragePackagePowerW!.Value);
            TestAssert.True(window.EmiStart.HasValue && window.EmiEnd.HasValue);
            TestAssert.True(window.TemperatureSampleCount > 0);
            TestAssert.Equal(65, window.MaximumTemperatureCelsius!.Value);
        }
        TestAssert.Equal(26, run.Device.MeasurementCount);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static void StopsAt85AndPreservesPartialWindowEvidence()
    {
        var run = new TestRun();
        run.Batch = _ =>
        {
            run.Clock.Advance(90);
            run.Pawn.TemperatureCelsius = 85;
            return 4;
        };
        var trace = run.Execute();

        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.Errors.Any(error => error.Contains("达到停测线", StringComparison.Ordinal)));
        TestAssert.Equal(1, trace.WarmupWindows.Count);
        TestAssert.Equal(0, trace.ScoringWindows.Count);
        var partial = trace.WarmupWindows[0];
        TestAssert.Equal("incomplete", partial.Status);
        TestAssert.Equal(4L, partial.CompletedHashes);
        TestAssert.Equal(85, partial.MaximumTemperatureCelsius!.Value);
        TestAssert.True(partial.EmiStart.HasValue && !partial.EmiEnd.HasValue);
        TestAssert.True(partial.AveragePackagePowerW is null);
        TestAssert.Equal(1, run.Device.MeasurementCount);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static void RejectsUnsafePreconditionsBeforeLoad()
    {
        var hot = new TestRun();
        hot.Pawn.TemperatureCelsius = 81;
        var hotTrace = hot.Execute();
        TestAssert.Equal("capture_incomplete", hotTrace.Status);
        TestAssert.True(hotTrace.Errors.Any(error => error.Contains("启动前温度高于 80", StringComparison.Ordinal)));
        TestAssert.Equal(0, hotTrace.WarmupWindows.Count + hotTrace.ScoringWindows.Count);
        TestAssert.True(hotTrace.WorkloadStartedTimestamp is null);
        TestAssert.Equal(0, hot.Device.MeasurementCount);
        TestAssert.Equal(1, hot.Device.DisposeCount);
        TestAssert.Equal(1, hot.Pawn.CloseCount);

        var noAc = new TestRun { OnAc = () => false };
        var noAcTrace = noAc.Execute();
        TestAssert.Equal("capture_incomplete", noAcTrace.Status);
        TestAssert.True(noAcTrace.Errors.Any(error => error.Contains("交流供电", StringComparison.Ordinal)));
        TestAssert.Equal(0, noAc.Pawn.OpenCount);
        TestAssert.Equal(0, noAc.BatchCount);
    }

    private static void PreservesPartialWindowEvidenceOnCancellationAndFailures()
    {
        using var cancellation = new CancellationTokenSource();
        var cancelled = new TestRun();
        cancelled.Batch = token =>
        {
            TestAssert.Equal(cancellation.Token, token);
            cancelled.Clock.Advance(90);
            cancellation.Cancel();
            return 4;
        };
        var cancelledTrace = cancelled.Execute(cancellation.Token);
        AssertPartial(cancelledTrace, cancelled, cancelled: true, completedHashes: 4);

        var failed = new TestRun();
        failed.Pawn.FailPackageReadAt = 3; // Initial check, pre-batch check, then failing post-batch check.
        var failedTrace = failed.Execute();
        AssertPartial(failedTrace, failed, cancelled: false, completedHashes: 4);
        TestAssert.True(failedTrace.Errors.Any(error => error.Contains("package_read_failed", StringComparison.Ordinal)));

        var timedOut = new TestRun();
        timedOut.Batch = _ =>
        {
            timedOut.Clock.Advance(101);
            throw new TimeoutException("Synthetic batch timeout.");
        };
        var timeoutTrace = timedOut.Execute();
        TestAssert.Equal("capture_incomplete", timeoutTrace.Status);
        TestAssert.Equal(1, timeoutTrace.WarmupWindows.Count);
        TestAssert.Equal(0L, timeoutTrace.WarmupWindows[0].CompletedHashes);
        TestAssert.Equal(1, timeoutTrace.WarmupWindows[0].Batches.Count);
        TestAssert.True(timeoutTrace.WarmupWindows[0].Batches[0].CompletedHashes is null);
        TestAssert.True(timeoutTrace.WarmupWindows[0].ActualSeconds > 0.1);
        TestAssert.Equal(1, timedOut.Pawn.CloseCount);
        TestAssert.Equal(1, timedOut.Device.DisposeCount);
    }

    private static void PreservesEndPowerFrameWhenCounterWindowIsInvalid()
    {
        var run = new TestRun();
        run.Device.RepeatSecondMeasurement = true;
        var trace = run.Execute();

        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.True(trace.Errors.Any(error => error.Contains("未递增", StringComparison.Ordinal)));
        TestAssert.Equal(1, trace.WarmupWindows.Count);
        var partial = trace.WarmupWindows[0];
        TestAssert.Equal(1_308L, partial.CompletedHashes);
        TestAssert.True(partial.EmiStart.HasValue && partial.EmiEnd.HasValue);
        TestAssert.True(partial.AveragePackagePowerW is null);
        TestAssert.Equal(2, run.Device.MeasurementCount);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static void DoesNotInventWindowEndWhenPowerStartReadFails()
    {
        var run = new TestRun();
        run.Device.FailMeasurementAt = 1;
        var trace = run.Execute();

        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.Equal(1, trace.WarmupWindows.Count);
        var partial = trace.WarmupWindows[0];
        TestAssert.True(partial.StartTimestamp is null);
        TestAssert.True(partial.EndTimestamp is null);
        TestAssert.True(partial.ActualSeconds is null);
        TestAssert.True(partial.EmiStart is null && partial.EmiEnd is null);
        TestAssert.Equal(0, run.BatchCount);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private static void SustainedEntryRequiresExactFlagBeforeEffects()
    {
        using var directory = new TestDirectory();
        string unopenedDirectory = Path.Combine(directory.Path, "not-created");
        int shortRuns = 0;
        int sustainedRuns = 0;
        foreach (string[] args in new string[][]
        {
            [], ["--CAPTURE-SUSTAINED-CPU"],
            ["--capture-sustained-cpu", "extra"], ["--capture-sustained-cpu", "--capture-sustained-cpu"]
        })
        {
            int result = CpuSustainedCaptureEntry.Run(args, unopenedDirectory,
                (_, _) => sustainedRuns++);
            TestAssert.Equal(2, result);
            TestAssert.Equal(0, shortRuns);
            TestAssert.Equal(0, sustainedRuns);
            TestAssert.True(!Directory.Exists(unopenedDirectory));
        }
    }

    private static void SustainedEntryWritesUniqueEvidenceAndKeepsShortModeSeparate()
    {
        using var directory = new TestDirectory();
        int shortRuns = 0;
        int sustainedRuns = 0;
        Action<CpuThermalTrace, CancellationToken> shortCollect = (trace, _) =>
        {
            shortRuns++;
            trace.Status = "capture_completed";
        };
        Action<CpuSustainedCaptureTrace, CancellationToken> sustainedCollect = (trace, token) =>
        {
            sustainedRuns++;
            var run = new TestRun();
            if (sustainedRuns == 2)
            {
                run.Batch = _ =>
                {
                    run.Clock.Advance(90);
                    run.Pawn.TemperatureCelsius = 85;
                    return 4;
                };
            }
            CopyTrace(trace, run.Execute(token));
        };

        TestAssert.Equal(0, CpuSustainedCaptureEntry.Run(["--capture-sustained-cpu"], directory.Path,
            sustainedCollect));
        TestAssert.Equal(1, CpuSustainedCaptureEntry.Run(["--capture-sustained-cpu"], directory.Path,
            sustainedCollect));
        TestAssert.Equal(0, CpuCalibrationEntry.Run(["--run-short-cpu"], directory.Path, shortCollect));

        TestAssert.Equal(1, shortRuns);
        TestAssert.Equal(2, sustainedRuns);
        string[] paths = Directory.GetFiles(directory.Path, "*.json");
        TestAssert.Equal(3, paths.Length);
        string[] sustainedPaths = paths.Where(path => Path.GetFileName(path)
            .StartsWith("cpu-sustained-capture-", StringComparison.Ordinal)).ToArray();
        TestAssert.Equal(2, sustainedPaths.Length);
        TestAssert.True(sustainedPaths[0] != sustainedPaths[1]);
        TestAssert.True(sustainedPaths.All(path => Path.GetFullPath(path)
            .StartsWith(Path.GetFullPath(directory.Path) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)));
        foreach (string path in sustainedPaths)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            TestAssert.True(document.RootElement.GetProperty("Status").GetString() is "capture_completed" or "capture_incomplete");
            TestAssert.Equal("not_assessed", document.RootElement.GetProperty("StabilityAssessment").GetString()!);
            TestAssert.True(!document.RootElement.GetProperty("ProductReady").GetBoolean());
            TestAssert.True(!document.RootElement.TryGetProperty("WorkUnitsPerSecond", out _));
            TestAssert.True(File.Exists(Path.ChangeExtension(path, ".log")));
        }

        string completedPath = sustainedPaths.Single(path =>
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.GetProperty("Status").GetString() == "capture_completed";
        });
        string completedLog = File.ReadAllText(Path.ChangeExtension(completedPath, ".log"));
        TestAssert.True(completedLog.Contains("采集状态: capture_completed", StringComparison.Ordinal));
        TestAssert.True(completedLog.Contains("预热窗口（共 10 个）", StringComparison.Ordinal));
        TestAssert.True(completedLog.Contains("计分窗口（共 3 个）", StringComparison.Ordinal));
        TestAssert.True(completedLog.Contains("  第 1 窗 | 状态: complete", StringComparison.Ordinal));
        TestAssert.True(completedLog.Contains("吞吐率:", StringComparison.Ordinal));
        long jsonBytes = new FileInfo(completedPath).Length;
        string jsonSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(completedPath)));
        TestAssert.True(completedLog.Contains($"原始 JSON 大小: {jsonBytes} 字节", StringComparison.Ordinal));
        TestAssert.True(completedLog.Contains($"原始 JSON SHA-256: {jsonSha256}", StringComparison.Ordinal));

        string incompletePath = sustainedPaths.Single(path =>
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.GetProperty("Status").GetString() == "capture_incomplete";
        });
        string incompleteLog = File.ReadAllText(Path.ChangeExtension(incompletePath, ".log"));
        TestAssert.True(incompleteLog.Contains("采集状态: capture_incomplete", StringComparison.Ordinal));
        TestAssert.True(incompleteLog.Contains("预热窗口（共 1 个）", StringComparison.Ordinal));
        TestAssert.True(incompleteLog.Contains("计分窗口（共 0 个）", StringComparison.Ordinal));
        TestAssert.True(incompleteLog.Contains("未完成；不计作成绩", StringComparison.Ordinal));

        string shortPath = paths.Single(path => Path.GetFileName(path)
            .StartsWith("cpu-short-result-", StringComparison.Ordinal));
        using var shortDocument = JsonDocument.Parse(File.ReadAllText(shortPath));
        TestAssert.True(shortDocument.RootElement.TryGetProperty("MeasurementWindow", out _));
        TestAssert.True(shortDocument.RootElement.TryGetProperty("TemperatureChecks", out _));
        TestAssert.True(!shortDocument.RootElement.TryGetProperty("WarmupWindows", out _));
        TestAssert.True(!File.Exists(Path.ChangeExtension(shortPath, ".log")));
    }

    private static void SustainedEntryPreservesJsonAndReportsSidecarCollision()
    {
        using var directory = new TestDirectory();
        var errors = new StringWriter();
        TextWriter originalError = Console.Error;
        Console.SetError(errors);
        int result;
        try
        {
            result = CpuSustainedCaptureEntry.Run(["--capture-sustained-cpu"], directory.Path,
                (trace, _) =>
                {
                    trace.Status = "capture_completed";
                    string jsonPath = Directory.GetFiles(directory.Path, "cpu-sustained-capture-*.json").Single();
                    File.WriteAllText(Path.ChangeExtension(jsonPath, ".log"), "keep existing log");
                });
        }
        finally
        {
            Console.SetError(originalError);
        }

        TestAssert.Equal(0, result);
        string savedJson = Directory.GetFiles(directory.Path, "cpu-sustained-capture-*.json").Single();
        string savedLog = Path.ChangeExtension(savedJson, ".log");
        using var document = JsonDocument.Parse(File.ReadAllText(savedJson));
        TestAssert.Equal("capture_completed", document.RootElement.GetProperty("Status").GetString()!);
        TestAssert.Equal("keep existing log", File.ReadAllText(savedLog));
        TestAssert.True(errors.ToString().Contains("审阅日志生成失败", StringComparison.Ordinal));
    }

    private static void CopyTrace(CpuSustainedCaptureTrace target, CpuSustainedCaptureTrace source)
    {
        target.Status = source.Status;
        target.Cancelled = source.Cancelled;
        target.TimestampFrequency = source.TimestampFrequency;
        target.WorkloadStartedTimestamp = source.WorkloadStartedTimestamp;
        target.TemperatureOpen = source.TemperatureOpen;
        target.InitialTemperatureCheck = source.InitialTemperatureCheck;
        target.TemperatureClose = source.TemperatureClose;
        target.EmiOpenStatus = source.EmiOpenStatus;
        target.WarmupWindows.AddRange(source.WarmupWindows);
        target.ScoringWindows.AddRange(source.ScoringWindows);
        target.Errors.AddRange(source.Errors);
    }

    private static void AssertPartial(CpuSustainedCaptureTrace trace, TestRun run, bool cancelled, long completedHashes)
    {
        TestAssert.Equal("capture_incomplete", trace.Status);
        TestAssert.Equal(cancelled, trace.Cancelled);
        TestAssert.Equal(1, trace.WarmupWindows.Count);
        TestAssert.Equal(0, trace.ScoringWindows.Count);
        var partial = trace.WarmupWindows[0];
        TestAssert.Equal("incomplete", partial.Status);
        TestAssert.Equal(completedHashes, partial.CompletedHashes);
        TestAssert.True(partial.StartTimestamp.HasValue && partial.EndTimestamp.HasValue);
        TestAssert.True(partial.EmiStart.HasValue && !partial.EmiEnd.HasValue);
        TestAssert.Equal(1, partial.Batches.Count);
        TestAssert.Equal(completedHashes is 0 ? null : (int?)completedHashes, partial.Batches[0].CompletedHashes);
        TestAssert.Equal(1, run.Device.MeasurementCount);
        TestAssert.Equal(1, run.Device.DisposeCount);
        TestAssert.Equal(1, run.Pawn.CloseCount);
    }

    private sealed class TestRun
    {
        public FakeClock Clock { get; } = new();
        public FakePawnIo Pawn { get; }
        public FakeEmiDevice Device { get; }
        public Func<bool> OnAc { get; set; } = () => true;
        public Func<CancellationToken, int> Batch { get; set; }
        public int BatchCount { get; private set; }

        public TestRun()
        {
            Pawn = new(Clock);
            Device = new(Clock);
            Batch = _ =>
            {
                BatchCount++;
                Clock.Advance(90);
                return 4;
            };
        }

        public CpuSustainedCaptureTrace Execute(CancellationToken token = default)
        {
            var trace = new CpuSustainedCaptureTrace { StartedUtc = Clock.GetUtcNow() };
            CpuSustainedCapture.Execute(trace, new DtsReader(Pawn, [], Clock), Clock, OnAc, () =>
            {
                return EmiCpuPowerReader.Open(Device, Clock);
            }, cancellation =>
            {
                BatchCount++;
                return Batch(cancellation);
            }, token);
            return trace;
        }
    }

    private sealed class FakeClock : TimeProvider
    {
        public long Milliseconds { get; private set; } = 10_000;
        public override long TimestampFrequency => 1_000;
        public override long GetTimestamp() => Milliseconds;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(Milliseconds);
        public void Advance(int milliseconds) => Milliseconds += milliseconds;
    }

    private sealed class FakePawnIo(FakeClock clock) : IPawnIoApi
    {
        public int TargetCelsius { get; set; } = 100;
        public int TemperatureCelsius { get; set; } = 65;
        public int FailPackageReadAt { get; set; }
        public int PackageReadCount { get; private set; }
        public int OpenCount { get; private set; }
        public int CloseCount { get; private set; }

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
            PackageReadCount++;
            clock.Advance(1);
            value = (1UL << 31) | ((ulong)(TargetCelsius - TemperatureCelsius) << 16);
            return PackageReadCount == FailPackageReadAt ? unchecked((int)0xC0000001) : 0;
        }

        public int Close(nint handle)
        {
            TestAssert.Equal((nint)1, handle);
            CloseCount++;
            return 0;
        }
    }

    private sealed class FakeEmiDevice : IEmiReadDevice
    {
        private readonly FakeClock _clock;
        private readonly byte[] _metadata;
        public int MeasurementCount { get; private set; }
        public int DisposeCount { get; private set; }
        public bool RepeatSecondMeasurement { get; set; }
        public int FailMeasurementAt { get; set; }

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
                    BinaryPrimitives.WriteUInt16LittleEndian(output, 2);
                    return true;
                case 0x224004:
                    BinaryPrimitives.WriteUInt32LittleEndian(output, (uint)_metadata.Length);
                    return true;
                case 0x224008:
                    _metadata.CopyTo(output, 0);
                    return true;
                case 0x22400C:
                    MeasurementCount++;
                    if (MeasurementCount == FailMeasurementAt)
                    {
                        bytesReturned = 0;
                        win32Error = 1117;
                        return false;
                    }
                    ulong deviceTime = RepeatSecondMeasurement && MeasurementCount == 2
                        ? (ulong)10_000 * 10_000
                        : (ulong)_clock.Milliseconds * 10_000;
                    ulong energy = deviceTime * 1_000;
                    BinaryPrimitives.WriteUInt64LittleEndian(output, energy);
                    BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(8), deviceTime);
                    return true;
                default:
                    throw new InvalidOperationException($"Unexpected fake EMI request 0x{request:X}.");
            }
        }

        public void Dispose() => DisposeCount++;
    }

    private sealed class TestDirectory : IDisposable
    {
        public string Path { get; }

        public TestDirectory()
        {
            string workspace = System.IO.Path.GetFullPath(JsonStore.AllowedWorkspaceRoot);
            if (!File.Exists(System.IO.Path.Combine(workspace, "README.md"))
                || !Directory.Exists(System.IO.Path.Combine(workspace, ".tools")))
                throw new InvalidOperationException("Expected the configured project workspace.");
            Path = System.IO.Path.GetFullPath(System.IO.Path.Combine(workspace,
                ".test-data", "cpu-sustained-capture-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(Path);
        }

        public void Dispose()
        {
            string expectedRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(JsonStore.AllowedWorkspaceRoot,
                ".test-data")) + System.IO.Path.DirectorySeparatorChar;
            if (!Path.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase)
                || !System.IO.Path.GetFileName(Path).StartsWith("cpu-sustained-capture-", StringComparison.Ordinal))
                throw new InvalidOperationException("Test cleanup path escaped its workspace directory.");
            Directory.Delete(Path, recursive: true);
        }
    }
}
