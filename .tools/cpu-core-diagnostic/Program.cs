using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreDiagnostic;

internal static class Program
{
    public static int Main(string[] args)
    {
        if (args is ["--self-test"])
        {
            CoreTopologyTests.Run();
            Console.WriteLine("PASS CoreTopology");
            CycleSamplerTests.Run();
            Console.WriteLine("PASS CycleSampler");
            ProcessorActivityTests.Run();
            Console.WriteLine("PASS ProcessorActivity");
            return 0;
        }
        if (args is ["--simulate"])
        {
            Console.WriteLine(JsonSerializer.Serialize(Simulation.Create(), JsonSerializerOptions.Web));
            return 0;
        }
        if (args is ["--simulate-check"])
        {
            var sim = new Simulation();
            var topology = Simulation.Topology();
            var activity = new ProcessorActivity(topology, sim, sim);
            var result = ActivityCheck.Read(topology, activity, sim, () => sim.tick += sim.TimestampFrequency);
            Console.WriteLine(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));
            return 0;
        }
        if (args is ["--windows-check", var id, var digest] && Guid.TryParseExact(id, "D", out var session))
            return ActivityCheck.RunOnce(session, digest);
        Console.WriteLine("Offline commands: --self-test | --simulate | --simulate-check");
        return args.Length == 0 ? 0 : 2;
    }
}

// The owner of the verified counter handle also owns workload safety and any power transitions.
internal static class PhaseSampler
{
    internal static (CycleSample[] First, long StartQpc, long EndQpc, CycleSample[] Last,
        ProcessorActivityWindow Activity) Observe(Func<CycleSample[]> sweep, ProcessorActivity activity,
        TimeProvider time, Action work)
    {
        var first = sweep();
        activity.Collect();
        var start = time.GetTimestamp();
        work();
        var end = time.GetTimestamp();
        var activityWindow = activity.Collect();
        return (first, start, end, sweep(), activityWindow);
    }
}

internal sealed class Simulation : TimeProvider, IPawnIoApi, ICpuCapabilityPlatform, ProcessorActivity.IPdh
{
    internal long tick;
    private int handles;
    private int number = -1;
    private readonly ulong[] actual = new ulong[12];
    private ulong reference;

    public override long TimestampFrequency => 10_000_000;
    public override long GetTimestamp() => ++tick;

    internal static CoreBinding[] Topology()
    {
        var addresses = Enumerable.Range(0, 12).Select(i => new ProcessorAddress(0, (byte)i)).ToArray();
        var bytes = new byte[6 * 48];
        for (int i = 0; i < 6; i++)
        {
            var record = bytes.AsSpan(48 * i, 48);
            BinaryPrimitives.WriteUInt32LittleEndian(record[4..], 48);
            record[8] = 1;
            record[30] = 1;
            BinaryPrimitives.WriteUInt64LittleEndian(record[32..], 0x41UL << i);
        }
        return CoreTopology.Parse(bytes, addresses);
    }

    internal static object Create()
    {
        var sim = new Simulation();
        var topology = Topology();
        var addresses = topology.Select(x => new ProcessorAddress((ushort)x.Group, (byte)x.Number)).ToArray();
        const string sessionId = "00000000-0000-4000-8000-000000000001";
        const int powerW = 75;
        long qpcFrequency = sim.TimestampFrequency;
        var work = new { sha256 = Convert.ToHexString(SHA256.HashData("synthetic-v1"u8)), threads = 12, units = 100 };
        long begin = sim.GetTimestamp();
        var before = Phase("before", 42, 49);
        long applyRequest = sim.GetTimestamp(), applyObserved = sim.GetTimestamp();
        var applied = Phase("applied", 49, 57);
        long restoreRequest = sim.GetTimestamp(), restoreObserved = sim.GetTimestamp();
        var restored = Phase("restored", 55, 60);
        var control = new { begin, applyRequest, applyObserved, restoreRequest, restoreObserved,
            end = sim.GetTimestamp(), originalW = 80, appliedW = powerW, restoredW = 80, cleanupConfirmed = true };
        return new { schema = "cpu-core-v1", source = "simulation", sessionId, powerW, qpcFrequency, topology,
            control, phases = new[] { before, applied, restored } };

        object Phase(string name, int firstC, int lastC)
        {
            using var activity = new ProcessorActivity(topology, sim, sim);
            var window = PhaseSampler.Observe(
                () => CycleSampler.Sweep(sim, 1, sim, addresses, CancellationToken.None, sim), activity, sim, () =>
                {
                    sim.tick += 2 * qpcFrequency;
                    sim.reference += 1_600_000_000;
                    for (int i = 0; i < 12; i++)
                        sim.actual[i] += name == "applied" && i is 2 or 8 ? 5_200_000_000UL : 8_200_000_000UL;
                });
            long duration = window.EndQpc - window.StartQpc;
            var scheduling = new { sessionId, qpcFrequency, window.StartQpc, window.EndQpc, eventsLost = 0,
                rows = topology.Select(p => new { p.Group, p.Number, work = duration - 300_000,
                    other = 100_000, idle = 200_000, unknown = 0 }) };
            return new { name, sessionId, powerW, qpcFrequency, work, unitsCompleted = work.units, firstC, lastC,
                onAc = true, policy = "simulated-constant", window.First, window.StartQpc, window.EndQpc,
                window.Last, window.Activity, scheduling };
        }
    }

    public IDisposable Pin(ProcessorAddress processor)
    {
        if (number != -1) throw new InvalidOperationException("Leaked simulated affinity.");
        number = processor.Number;
        return new Binding(this);
    }

    private sealed class Binding(Simulation sim) : IDisposable
    {
        public void Dispose() => sim.number = -1;
    }

    public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
    {
        value = msr switch { 0xE8 => actual[number], 0xE7 => reference, _ => throw new NotSupportedException() };
        returnedCount = 1;
        return 0;
    }

    public uint Open(out nint query) { query = 1; return 0; }
    public uint Add(nint query, string path, out nint handle) { handle = ++handles; return 0; }
    public uint Collect(nint query, out long fileTime) { fileTime = tick; return 0; }
    public uint Read(nint handle, out ProcessorActivity.FormattedValue value)
    {
        value = new() { Value = ((int)handle % 3) switch { 1 => 99, 2 => 100, _ => 0 } };
        return 0;
    }
    public uint Close(nint query) => 0;
    int IPawnIoApi.Open(out nint handle) => throw new NotSupportedException();
    int IPawnIoApi.Close(nint handle) => throw new NotSupportedException();
    public int Load(nint handle, byte[] module) => throw new NotSupportedException();
    public HostIdentity ReadHost() => throw new NotSupportedException();
    public IReadOnlyList<ProcessorAddress> EnumerateLogicalProcessors() => throw new NotSupportedException();
    public CpuidRegisters ReadCpuid(uint leaf, uint subleaf) => throw new NotSupportedException();
}
