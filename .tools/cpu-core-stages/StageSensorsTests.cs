using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using CpuCoreDiagnostic;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreStages;

internal static class StageSensorsTests
{
    private static readonly ProcessorAddress[] Active = Enumerable.Range(0, 12)
        .Select(index => index < 8 ? new ProcessorAddress(0, (byte)index)
            : new ProcessorAddress(1, (byte)(index - 8)))
        .ToArray();
    private static readonly byte[] Module = [1, 2, 3];

    public static void Run()
    {
        OpensOneSharedReadOnlySession();
        PinsOnlyVerifiedActiveProcessors();
        RejectsUnsupportedInputsBeforeOpeningDevice();
        FailedOpenClosesAndDisposes();
        ReadFailuresDoNotCreateSamples();
        CancellationRestoresBinding();
        CloseFailureIsReportedAndDisposesOwner();
    }

    private static void PinsOnlyVerifiedActiveProcessors()
    {
        var platform = new FakePlatform();
        StageSensors sensors = Open(new FakeApi(), new FakeOwner(), platform, new FakeTime(), () => true);
        ProcessorAddress selected = new(1, 1);
        using (sensors.Pin(selected))
            Require(platform.Current == selected, "The mapped worker processor was not pinned.");
        Require(platform.Current is null && platform.Pins[^1].Disposed,
            "The worker affinity scope did not restore the prior binding.");
        Expect<InvalidDataException>(() => sensors.Pin(new(7, 63)));
        sensors.Dispose();
        Expect<ObjectDisposedException>(() => sensors.Pin(selected));
    }

    private static void OpensOneSharedReadOnlySession()
    {
        var api = new FakeApi();
        var owner = new FakeOwner();
        var platform = new FakePlatform();
        var time = new FakeTime();
        using (StageSensors sensors = Open(api, owner, platform, time, () => true))
        {
            Require(sensors.Topology.Length == 12 && sensors.Topology.Select(binding => binding.Core).Distinct().Count() == 6,
                "The exposed mapping must contain 12 logical processors on six physical cores.");
            CoreBinding[] detached = sensors.Topology;
            detached[0] = new(5, 5, 5);
            Require(sensors.Topology[0] != detached[0], "The topology property must not expose mutable internal state.");
            Require(sensors.OnAc(), "The AC status was not forwarded.");
            Require(sensors.ReadC() == 80, "The package temperature conversion differs.");
            CycleSample[] samples = sensors.Sweep(CancellationToken.None);
            Require(samples.Length == 12 && samples[0].Aperf == 10 && samples[0].Mperf == 11,
                "The cycle sweep did not return raw counters.");
            Require(platform.Pins.All(scope => scope.Disposed) && platform.Current is null,
                "A processor binding was not restored.");
            Require(api.OpenCalls == 1 && api.LoadCalls == 1 && api.CloseCalls == 0,
                "Temperature and cycle reads must share one PawnIO handle before disposal.");
            Require(api.Reads.Count(read => read.Msr is 0xE8 or 0xE7) == 24,
                "The sweep must read both counters once on every logical processor.");
        }
        Require(owner.Disposed && api.CloseCalls == 1, "The native API owner or handle was not disposed.");
    }

    private static void RejectsUnsupportedInputsBeforeOpeningDevice()
    {
        var wrongHost = new FakePlatform
        {
            Identity = new HostIdentity("Other", "Other CPU", 0, 0, 1)
        };
        ExpectOpenFailure(new FakeApi(), wrongHost, map: null, openCalls: 0, closeCalls: 0);

        var noCounters = new FakePlatform { Leaf6 = new(0, 0, 0, 0) };
        ExpectOpenFailure(new FakeApi(), noCounters, map: null, openCalls: 0, closeCalls: 0);

        var apiForCount = new FakeApi();
        ExpectOpenFailure(apiForCount, new FakePlatform { ActiveProcessors = Active[..11] },
            map: null, openCalls: 0, closeCalls: 0);

        var apiForMapping = new FakeApi();
        ExpectOpenFailure(apiForMapping, new FakePlatform(), _ => Map(Active)[..11], openCalls: 0, closeCalls: 0);

        foreach (FakePlatform platform in new[] { wrongHost, noCounters })
            Require(platform.Pins.All(scope => scope.Disposed) && platform.Current is null,
                "A failed host check leaked its processor binding.");
    }

    private static void FailedOpenClosesAndDisposes()
    {
        var loadFailure = new FakeApi { LoadStatus = -1 };
        ExpectOpenFailure(loadFailure, new FakePlatform(), map: null, openCalls: 1, closeCalls: 1);

        var targetFailure = new FakeApi { BadTargetCount = true };
        ExpectOpenFailure(targetFailure, new FakePlatform(), map: null, openCalls: 1, closeCalls: 1);

        var openFailure = new FakeApi { OpenStatus = -1 };
        ExpectOpenFailure(openFailure, new FakePlatform(), map: null, openCalls: 1, closeCalls: 0);
    }

    private static void ReadFailuresDoNotCreateSamples()
    {
        var api = new FakeApi { FailedMsr = 0x1B1 };
        var owner = new FakeOwner();
        using (StageSensors sensors = Open(api, owner, new FakePlatform(), new FakeTime(), () => false))
        {
            Require(!sensors.OnAc(), "A battery-power status must remain false.");
            Expect<InvalidOperationException>(() => sensors.ReadC());
            Require(sensors.Sweep(CancellationToken.None).Length == 12,
                "An unrelated temperature read failure corrupted later counter reads.");
        }

        var failedCounter = new FakeApi { FailedMsr = 0xE8 };
        var failedOwner = new FakeOwner();
        StageSensors partial = Open(failedCounter, failedOwner, new FakePlatform(), new FakeTime(), () => true);
        Expect<InvalidDataException>(() => partial.Sweep(CancellationToken.None));
        Require(partial.Topology.Length == 12, "A failed sweep must not replace the verified topology.");
        partial.Dispose();
        Require(failedOwner.Disposed && failedCounter.CloseCalls == 1,
            "A counter read failure did not leave the session closable.");
    }

    private static void CancellationRestoresBinding()
    {
        var api = new FakeApi();
        var platform = new FakePlatform();
        using var cancellation = new CancellationTokenSource();
        StageSensors sensors = Open(api, new FakeOwner(), platform, new FakeTime(), () => true);
        cancellation.Cancel();
        Expect<OperationCanceledException>(() => sensors.Sweep(cancellation.Token));
        Require(platform.Pins.All(scope => scope.Disposed) && platform.Current is null,
            "Cancellation left the sampling thread bound to a processor.");
        sensors.Dispose();
    }

    private static void CloseFailureIsReportedAndDisposesOwner()
    {
        var api = new FakeApi { CloseStatus = -1 };
        var owner = new FakeOwner();
        StageSensors sensors = Open(api, owner, new FakePlatform(), new FakeTime(), () => true);
        Expect<InvalidOperationException>(sensors.Dispose);
        sensors.Dispose();
        Require(owner.Disposed && api.CloseCalls == 1, "Close failure was hidden or close was retried.");
    }

    private static StageSensors Open(FakeApi api, FakeOwner owner, FakePlatform platform,
        FakeTime time, Func<bool> readAc) => StageSensors.Open(api, owner, Module, platform, Map, readAc, time);

    private static CoreBinding[] Map(IReadOnlyList<ProcessorAddress> processors) => processors
        .Select((processor, index) => new CoreBinding(processor.Group, processor.Number, index / 2))
        .ToArray();

    private static void ExpectOpenFailure(FakeApi api, FakePlatform platform,
        Func<IReadOnlyList<ProcessorAddress>, CoreBinding[]>? map, int openCalls, int closeCalls)
    {
        var owner = new FakeOwner();
        try
        {
            StageSensors.Open(api, owner, Module, platform, map ?? Map, () => true, new FakeTime());
        }
        catch (Exception)
        {
            Require(owner.Disposed, "A failed open leaked the native API owner.");
            Require(api.OpenCalls == openCalls && api.CloseCalls == closeCalls,
                "A failed open did not close exactly the handle it acquired.");
            return;
        }
        throw new InvalidOperationException("StageSensors accepted an unsupported host or failed session.");
    }

    private static void Expect<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class FakeOwner : IDisposable
    {
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    private sealed class FakeTime : TimeProvider
    {
        private long _timestamp;
        public override long TimestampFrequency => 1_000;
        public override long GetTimestamp() => ++_timestamp;
    }

    private sealed class FakeApi : IPawnIoApi
    {
        private nint _handle;
        public int OpenStatus { get; init; }
        public int LoadStatus { get; init; }
        public int CloseStatus { get; init; }
        public uint? FailedMsr { get; init; }
        public bool BadTargetCount { get; init; }
        public int OpenCalls { get; private set; }
        public int LoadCalls { get; private set; }
        public int CloseCalls { get; private set; }
        public List<(uint Msr, nint Handle)> Reads { get; } = [];

        public int Open(out nint handle)
        {
            OpenCalls++;
            _handle = OpenStatus == 0 ? 41 : 0;
            handle = _handle;
            return OpenStatus;
        }

        public int Load(nint handle, byte[] module)
        {
            Require(handle == _handle && ReferenceEquals(module, Module), "The verified session inputs changed.");
            LoadCalls++;
            return LoadStatus;
        }

        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
        {
            Require(handle == _handle, "Reads must use the one opened PawnIO handle.");
            Reads.Add((msr, handle));
            value = msr switch
            {
                0x1A2 => 100UL << 16,
                0x1B1 => (1UL << 31) | (20UL << 16),
                0xE8 => 10,
                0xE7 => 11,
                _ => throw new InvalidOperationException("Unexpected MSR.")
            };
            returnedCount = BadTargetCount && msr == 0x1A2 ? 0u : 1u;
            return FailedMsr == msr ? -1 : 0;
        }

        public int Close(nint handle)
        {
            Require(handle == _handle, "The wrong PawnIO handle was closed.");
            CloseCalls++;
            _handle = 0;
            return CloseStatus;
        }
    }

    private sealed class FakePlatform : ICpuCapabilityPlatform
    {
        public HostIdentity Identity { get; init; } =
            new("GenuineIntel", "11th Gen Intel(R) Core(TM) i5-11400H @ 2.70GHz", 0x806D1, 64, 1);
        public CpuidRegisters Leaf6 { get; init; } = new(0, 0, 1, 0);
        public IReadOnlyList<ProcessorAddress> ActiveProcessors { get; init; } = Active;
        public ProcessorAddress? Current { get; private set; }
        public List<FakePin> Pins { get; } = [];

        public HostIdentity ReadHost() => Identity;
        public IReadOnlyList<ProcessorAddress> EnumerateLogicalProcessors() => ActiveProcessors;

        public IDisposable Pin(ProcessorAddress processor)
        {
            Require(Current is null, "A previous processor binding was not restored.");
            Current = processor;
            var pin = new FakePin(this);
            Pins.Add(pin);
            return pin;
        }

        public CpuidRegisters ReadCpuid(uint leaf, uint subleaf)
        {
            Require(Current is not null, "CPUID was read without binding to a processor.");
            return leaf switch
            {
                0 => new(0x16, 0, 0, 0),
                6 => Leaf6,
                _ => throw new InvalidOperationException("Unexpected CPUID leaf.")
            };
        }

        public sealed class FakePin(FakePlatform owner) : IDisposable
        {
            public bool Disposed { get; private set; }
            public void Dispose()
            {
                Disposed = true;
                owner.Current = null;
            }
        }
    }

}
