using System.Security.Cryptography;

namespace PerformanceTuner.CpuCalibration;

internal static class CpuHashLoad
{
    internal const string Version = "cpu-sha256-64k-v1";
    internal const int WorkerLanes = 12;
    internal const int HashesPerLane = 32;
    private static readonly byte[] Payload = CreatePayload();
    private static readonly byte[] ExpectedHash = Convert.FromHexString(
        "7DACA2095D0438260FA849183DFC67FAA459FDF4936E1BC91EEC6B281B27E4C2");

    internal static int RunBatch(CancellationToken token) => RunBatch(WorkerLanes, HashesPerLane, token);

    internal static int RunBatch(int workerLanes, int hashesPerLane, CancellationToken token) =>
        RunBatch(workerLanes, hashesPerLane, token, token.ThrowIfCancellationRequested);

    internal static int RunBoundedBatch(TimeProvider time, TimeSpan maximumDuration, CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maximumDuration, TimeSpan.Zero);
        token.ThrowIfCancellationRequested();
        long started = time.GetTimestamp();
        return RunBatch(WorkerLanes, HashesPerLane, token, CheckDeadline);

        void CheckDeadline()
        {
            token.ThrowIfCancellationRequested();
            if (time.GetElapsedTime(started) > maximumDuration)
                throw new TimeoutException("CPU 单批计算超过时间上限，停止采集。");
        }
    }

    private static int RunBatch(int workerLanes, int hashesPerLane, CancellationToken token, Action guard)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workerLanes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hashesPerLane);
        guard();
        var expectedCount = checked(workerLanes * hashesPerLane);
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = workerLanes,
            TaskScheduler = TaskScheduler.Default,
            CancellationToken = token
        };

        Parallel.For(0, workerLanes, options, _ =>
        {
            Span<byte> digest = stackalloc byte[SHA256.HashSizeInBytes];
            for (var i = 0; i < hashesPerLane; i++)
            {
                guard();
                SHA256.HashData(Payload, digest);
                VerifyHash(digest);
                guard();
            }
        });
        guard();
        return expectedCount;
    }

    internal static void VerifyHash(ReadOnlySpan<byte> digest)
    {
        if (!digest.SequenceEqual(ExpectedHash))
            throw new InvalidOperationException("CPU 计算摘要与预期值不一致。");
    }

    private static byte[] CreatePayload()
    {
        var data = new byte[64 * 1024];
        for (var i = 0; i < data.Length; i++) data[i] = unchecked((byte)i);
        return data;
    }
}
