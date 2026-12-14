using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreDiagnostic;

internal static class CycleSamplerTests
{
    private static readonly ProcessorAddress[] Processors = [new(2, 7), new(0, 7)];

    public static void Run()
    {
        var source = new FakeSource { Read = index => (0, index == 1 ? ulong.MaxValue : (ulong)index, 1) };
        CycleSample[] samples = CycleSampler.Sweep(source, 42, source, Processors, CancellationToken.None, source);
        Require(samples.Length == 2 &&
            samples[0] == new CycleSample(2, 7, 0, ulong.MaxValue, 1, 11, 12, 22) &&
            samples[1] == new CycleSample(0, 7, 2, 3, 23, 33, 34, 44), "Raw counts or QPC boundaries differ.");
        Require(source.Reads.SequenceEqual(new[]
        {
            (Processors[0], 0xE8u), (Processors[0], 0xE7u),
            (Processors[1], 0xE8u), (Processors[1], 0xE7u)
        }), "Counters were read on the wrong processor or in the wrong order.");
        Require(source.Pinned is null && source.Restores == 2, "Successful sweep leaked affinity.");

        ExpectFailure<InvalidDataException>(new FakeSource { Read = _ => (-1, 123, 1) }, 1, 1);
        ExpectFailure<InvalidDataException>(new FakeSource { Read = i => (0, 123, i == 1 ? 0u : 1u) }, 2, 1);
        ExpectFailure<InvalidDataException>(new FakeSource { Read = i => (0, 123, i == 2 ? 2u : 1u) }, 3, 2);
        ExpectFailure<IOException>(new FakeSource { Read = _ => throw new IOException("read failed") }, 1, 1);
        ExpectFailure<InvalidOperationException>(new FakeSource { FailRestore = true }, 2, 1);

        ExpectFailure<OperationCanceledException>(new FakeSource(), 0, 0, new CancellationToken(true));
        foreach (int cancelAt in new[] { 0, 3 })
        {
            using var cancellation = new CancellationTokenSource();
            var interrupted = new FakeSource
            {
                Read = index =>
                {
                    if (index == cancelAt) cancellation.Cancel();
                    return (0, 123, 1);
                }
            };
            ExpectFailure<OperationCanceledException>(interrupted, cancelAt + 1, cancelAt == 0 ? 1 : 2, cancellation.Token);
        }
    }

    private static void ExpectFailure<TException>(FakeSource source, int reads, int restores,
        CancellationToken token = default) where TException : Exception
    {
        try
        {
            CycleSampler.Sweep(source, 42, source, Processors, token, source);
        }
        catch (TException)
        {
            Require(source.Reads.Count == reads, "Unexpected read count on failure.");
            Require(source.Restores == restores && source.Pinned is null, "Unexpected affinity cleanup on failure.");
            return;
        }
        throw new InvalidOperationException($"Expected {typeof(TException).Name}, but the sweep returned samples.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class FakeSource : TimeProvider, ICpuCapabilityPlatform, IPawnIoApi
    {
        private long _qpc;
        public ProcessorAddress? Pinned { get; private set; }
        public int Restores { get; private set; }
        public bool FailRestore { get; init; }
        public List<(ProcessorAddress Processor, uint Msr)> Reads { get; } = [];
        public Func<int, (int Status, ulong Value, nuint Count)> Read { get; init; } = _ => (0, 123, 1);

        public override long GetTimestamp() => ++_qpc;

        public IDisposable Pin(ProcessorAddress processor)
        {
            Require(Pinned is null, "Previous processor binding was not restored.");
            Pinned = processor;
            return new Binding(this);
        }

        private sealed class Binding(FakeSource owner) : IDisposable
        {
            public void Dispose()
            {
                owner.Restores++;
                owner.Pinned = null;
                if (owner.FailRestore) throw new InvalidOperationException("affinity_restore_failed");
            }
        }

        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
        {
            Require(handle == 42, "Unexpected counter handle.");
            Reads.Add((Pinned ?? throw new InvalidOperationException("Read without affinity."), msr));
            _qpc += 9;
            var result = Read(Reads.Count - 1);
            value = result.Value;
            returnedCount = result.Count;
            return result.Status;
        }

        public HostIdentity ReadHost() => throw new NotSupportedException();
        public IReadOnlyList<ProcessorAddress> EnumerateLogicalProcessors() => throw new NotSupportedException();
        public CpuidRegisters ReadCpuid(uint leaf, uint subleaf) => throw new NotSupportedException();
        public int Open(out nint handle) => throw new NotSupportedException();
        public int Load(nint handle, byte[] module) => throw new NotSupportedException();
        public int Close(nint handle) => throw new NotSupportedException();
    }
}
