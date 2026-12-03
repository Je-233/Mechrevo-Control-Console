using System.Security.Cryptography;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class CpuCalibrationTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(CpuHashLoadCompletesSmallBatch), CpuHashLoadCompletesSmallBatch),
        (nameof(CpuHashLoadVerifiesEveryDigestByte), CpuHashLoadVerifiesEveryDigestByte),
        (nameof(CpuHashLoadRejectsPreCanceledBatch), CpuHashLoadRejectsPreCanceledBatch),
        (nameof(CpuHashLoadRejectsInvalidBatchDeadline), CpuHashLoadRejectsInvalidBatchDeadline),
        (nameof(CpuHashLoadRejectsExpiredBatchBeforeWork), CpuHashLoadRejectsExpiredBatchBeforeWork),
        (nameof(CpuHashLoadChecksDeadlineInsideWorkers), CpuHashLoadChecksDeadlineInsideWorkers),
        (nameof(CpuHashLoadRejectsPreCanceledBoundedBatch), CpuHashLoadRejectsPreCanceledBoundedBatch),
        (nameof(CpuCaptureScoresWholeBatchesAfterWarmup), CpuCaptureScoresWholeBatchesAfterWarmup),
        (nameof(CpuCaptureIncludesPostBatchSafetyTimeInScore), CpuCaptureIncludesPostBatchSafetyTimeInScore),
        (nameof(CpuCaptureStopsOnSafetyFailure), CpuCaptureStopsOnSafetyFailure),
        (nameof(CpuCaptureRejectsPreCanceledToken), CpuCaptureRejectsPreCanceledToken),
        (nameof(CpuCaptureCancelsBeforePublishingScore), CpuCaptureCancelsBeforePublishingScore),
        (nameof(CpuCaptureRejectsNonpositiveBatches), CpuCaptureRejectsNonpositiveBatches),
        (nameof(CpuCaptureRejectsInvalidDurations), CpuCaptureRejectsInvalidDurations)
    ];

    private static void CpuHashLoadCompletesSmallBatch()
    {
        TestAssert.Equal("cpu-sha256-64k-v1", CpuHashLoad.Version);
        TestAssert.Equal(12, CpuHashLoad.WorkerLanes);
        TestAssert.Equal(32, CpuHashLoad.HashesPerLane);
        TestAssert.Equal(4, CpuHashLoad.RunBatch(2, 2, default));
    }

    private static void CpuHashLoadVerifiesEveryDigestByte()
    {
        var payload = Enumerable.Range(0, 65_536).Select(index => (byte)(index % 256)).ToArray();
        var digest = SHA256.HashData(payload);
        CpuHashLoad.VerifyHash(digest);

        for (var index = 0; index < digest.Length; index++)
        {
            digest[index] ^= 1;
            TestAssert.Throws<InvalidOperationException>(() => CpuHashLoad.VerifyHash(digest));
            digest[index] ^= 1;
        }

        TestAssert.Throws<InvalidOperationException>(() => CpuHashLoad.VerifyHash(digest.AsSpan(0, digest.Length - 1)));
        byte[] extendedDigest = [.. digest, 0];
        TestAssert.Throws<InvalidOperationException>(() => CpuHashLoad.VerifyHash(extendedDigest));
    }

    private static void CpuHashLoadRejectsPreCanceledBatch() =>
        TestAssert.Throws<OperationCanceledException>(() => CpuHashLoad.RunBatch(2, 2, new CancellationToken(canceled: true)));

    private static void CpuHashLoadRejectsInvalidBatchDeadline()
    {
        foreach (var limit in new[] { TimeSpan.Zero, TimeSpan.FromMilliseconds(-1) })
        {
            var time = new ExpiringTime();
            TestAssert.Throws<ArgumentOutOfRangeException>(() => CpuHashLoad.RunBoundedBatch(time, limit, default));
            TestAssert.Equal(0L, time.Reads);
        }
    }

    private static void CpuHashLoadRejectsExpiredBatchBeforeWork()
    {
        var time = new ExpiringTime();
        TestAssert.Throws<TimeoutException>(() => CpuHashLoad.RunBoundedBatch(time, TimeSpan.FromMilliseconds(100), default));
        TestAssert.Equal(2L, time.Reads);
    }

    private static void CpuHashLoadRejectsPreCanceledBoundedBatch()
    {
        var time = new ExpiringTime();
        TestAssert.Throws<OperationCanceledException>(() => CpuHashLoad.RunBoundedBatch(time, TimeSpan.FromMilliseconds(100),
            new CancellationToken(canceled: true)));
        TestAssert.Equal(0L, time.Reads);
    }

    private static void CpuHashLoadChecksDeadlineInsideWorkers()
    {
        var time = new ExpiringTime(freshReads: 2);
        try
        {
            CpuHashLoad.RunBoundedBatch(time, TimeSpan.FromMilliseconds(100), default);
            throw new Exception("Expired worker deadline returned a batch result.");
        }
        catch (AggregateException error)
        {
            TestAssert.True(error.Flatten().InnerExceptions.All(inner => inner is TimeoutException));
        }
        TestAssert.True(time.Reads >= 3);
    }

    private static void CpuCaptureScoresWholeBatchesAfterWarmup()
    {
        var time = new FakeTime();
        var hashes = new Queue<int>([11, 13, 120, 180]);
        var score = CpuCalibrationCapture.Capture(time, _ =>
        {
            time.Milliseconds += 150;
            return hashes.Dequeue();
        }, () => { }, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(250), default);

        TestAssert.Equal(300L, score.CompletedHashes);
        TestAssert.Equal(1_000L, score.TimestampFrequency);
        TestAssert.Equal(10_300L, score.ScoreStartTimestamp);
        TestAssert.Equal(10_600L, score.ScoreEndTimestamp);
        TestAssert.True(Math.Abs(score.ScoredSeconds - 0.3) < 1e-9);
        TestAssert.True(Math.Abs(score.HashesPerSecond - 1_000) < 1e-9);
        TestAssert.Equal(CpuHashLoad.Version, score.WorkloadVersion);
        TestAssert.True(!string.IsNullOrWhiteSpace(score.ScoreVersion));
    }

    private static void CpuCaptureStopsOnSafetyFailure()
    {
        foreach (var (warmupMs, scoredMs, unsafeAfterMs) in new[] { (200, 250, 0), (200, 250, 100), (0, 250, 100), (0, 80, 100) })
        {
            var time = new FakeTime();
            var unsafeAt = time.Milliseconds + unsafeAfterMs;
            TestAssert.Throws<IOException>(() => CpuCalibrationCapture.Capture(time, _ =>
            {
                time.Milliseconds += 100;
                return 4;
            }, () =>
            {
                if (time.Milliseconds >= unsafeAt)
                    throw new IOException("Simulated safety check failure.");
            }, TimeSpan.FromMilliseconds(warmupMs), TimeSpan.FromMilliseconds(scoredMs), default));
            TestAssert.Equal(unsafeAt, time.Milliseconds);
        }
    }

    private static void CpuCaptureIncludesPostBatchSafetyTimeInScore()
    {
        var time = new FakeTime();
        var checks = 0;
        var score = CpuCalibrationCapture.Capture(time, _ =>
        {
            time.Milliseconds += 100;
            return 4;
        }, () =>
        {
            checks++;
            time.Milliseconds += 20;
        }, TimeSpan.Zero, TimeSpan.FromMilliseconds(90), default);

        TestAssert.Equal(3, checks);
        TestAssert.Equal(4L, score.CompletedHashes);
        TestAssert.Equal(10_000L, score.ScoreStartTimestamp);
        TestAssert.Equal(10_140L, score.ScoreEndTimestamp);
        TestAssert.True(Math.Abs(score.ScoredSeconds - 0.14) < 1e-9);
        TestAssert.True(Math.Abs(score.HashesPerSecond - 4 / 0.14) < 1e-9);
    }

    private static void CpuCaptureRejectsPreCanceledToken()
    {
        TestAssert.Throws<OperationCanceledException>(() => CpuCalibrationCapture.Capture(new FakeTime(),
            _ => throw new InvalidOperationException("Pre-canceled capture started a batch."),
            () => throw new InvalidOperationException("Pre-canceled capture checked safety."),
            TimeSpan.Zero, TimeSpan.FromMilliseconds(100), new CancellationToken(canceled: true)));
    }

    private static void CpuCaptureCancelsBeforePublishingScore()
    {
        var time = new FakeTime();
        using var cancellation = new CancellationTokenSource();
        TestAssert.Throws<OperationCanceledException>(() => CpuCalibrationCapture.Capture(time, token =>
        {
            TestAssert.Equal(cancellation.Token, token);
            time.Milliseconds += 100;
            cancellation.Cancel();
            return 4;
        }, () => { }, TimeSpan.Zero, TimeSpan.FromMilliseconds(80), cancellation.Token));
    }

    private static void CpuCaptureRejectsNonpositiveBatches()
    {
        foreach (var (warmupMs, completedHashes) in new[] { (0, 0), (0, -1), (100, 0), (100, -1) })
        {
            var time = new FakeTime();
            var firstBatchEnd = time.Milliseconds + 100;
            TestAssert.Throws<InvalidOperationException>(() => CpuCalibrationCapture.Capture(time, _ =>
            {
                time.Milliseconds += 100;
                return completedHashes;
            }, () => { }, TimeSpan.FromMilliseconds(warmupMs), TimeSpan.FromMilliseconds(100), default));
            TestAssert.Equal(firstBatchEnd, time.Milliseconds);
        }
    }

    private static void CpuCaptureRejectsInvalidDurations()
    {
        foreach (var (warmupMs, scoredMs) in new[] { (-1, 100), (0, 0), (0, -1) })
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => CpuCalibrationCapture.Capture(new FakeTime(),
                _ => throw new InvalidOperationException("Invalid durations started a batch."), () => { },
                TimeSpan.FromMilliseconds(warmupMs), TimeSpan.FromMilliseconds(scoredMs), default));
        }
    }

    private sealed class FakeTime : TimeProvider
    {
        public long Milliseconds { get; set; } = 10_000;
        public override long TimestampFrequency => 1_000;
        public override long GetTimestamp() => Milliseconds;
    }

    private sealed class ExpiringTime(int freshReads = 1) : TimeProvider
    {
        private long _reads;
        public long Reads => Interlocked.Read(ref _reads);
        public override long TimestampFrequency => 1_000;
        public override long GetTimestamp() => Interlocked.Increment(ref _reads) <= freshReads ? 0 : 101;
    }
}
