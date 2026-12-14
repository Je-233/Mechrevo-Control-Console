using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using CpuCoreDiagnostic;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreStages;

internal sealed class StageSensors : IDisposable
{
    private readonly object _gate = new();
    private readonly IDisposable _apiOwner;
    private readonly SessionPawnIoApi _api;
    private readonly DtsReader _temperature;
    private readonly ICpuCapabilityPlatform _platform;
    private readonly TimeProvider _time;
    private readonly ProcessorAddress[] _processors;
    private readonly CoreBinding[] _topology;
    private readonly Func<bool> _readAc;
    private bool _disposed;

    private StageSensors(IDisposable apiOwner, SessionPawnIoApi api, DtsReader temperature,
        ProcessorAddress[] processors, CoreBinding[] topology, ICpuCapabilityPlatform platform,
        TimeProvider time, Func<bool> readAc)
    {
        _apiOwner = apiOwner;
        _api = api;
        _temperature = temperature;
        _processors = processors;
        _topology = topology;
        _platform = platform;
        _time = time;
        _readAc = readAc;
    }

    public CoreBinding[] Topology => (CoreBinding[])_topology.Clone();
    public ProcessorAddress[] LogicalProcessors => (ProcessorAddress[])_processors.Clone();

    public static StageSensors Open(string temperatureDirectory)
    {
        var platform = new WindowsCpuCapabilityPlatform();
        VerifiedMachine machine = VerifyMachine(platform, CoreTopology.Read);
        byte[] module = NativePawnIo.ReadVerifiedModule(temperatureDirectory);
        NativePawnIo api = NativePawnIo.LoadVerified(temperatureDirectory);
        return OpenSession(api, api, module, platform, machine, ReadAcStatus, TimeProvider.System);
    }

    internal static StageSensors Open(IPawnIoApi api, IDisposable apiOwner, byte[] verifiedModule,
        ICpuCapabilityPlatform platform, Func<IReadOnlyList<ProcessorAddress>, CoreBinding[]> readTopology,
        Func<bool> readAc, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(apiOwner);
        ArgumentNullException.ThrowIfNull(verifiedModule);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(readTopology);
        ArgumentNullException.ThrowIfNull(readAc);
        ArgumentNullException.ThrowIfNull(time);

        VerifiedMachine machine;
        try
        {
            machine = VerifyMachine(platform, readTopology);
        }
        catch
        {
            apiOwner.Dispose();
            throw;
        }

        return OpenSession(api, apiOwner, verifiedModule, platform, machine, readAc, time);
    }

    private static StageSensors OpenSession(IPawnIoApi api, IDisposable apiOwner, byte[] module,
        ICpuCapabilityPlatform platform, VerifiedMachine machine, Func<bool> readAc, TimeProvider time)
    {
        var sharedApi = new SessionPawnIoApi(api, module);
        var temperature = new DtsReader(sharedApi, module, time);
        try
        {
            DtsOpenResult opened = temperature.Open();
            if (!opened.Ok)
                throw new InvalidOperationException(opened.Error ?? "Cannot open the read-only temperature session.");
            if (opened.TargetCelsius != 100)
                throw new InvalidOperationException("The CPU temperature reference is not the verified 100 C.");

            return new(apiOwner, sharedApi, temperature, machine.Processors,
                machine.Topology, platform, time, readAc);
        }
        catch
        {
            CloseFailedOpen(temperature, apiOwner);
            throw;
        }
    }

    public CycleSample[] Sweep(CancellationToken token)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return CycleSampler.Sweep(_api, _api.Handle, _platform, _processors, token, _time);
        }
    }

    public IDisposable Pin(ProcessorAddress processor)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_processors.Contains(processor))
                throw new InvalidDataException("The worker processor is not in the verified active mapping.");
            return _platform.Pin(processor);
        }
    }

    public int ReadC()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            DtsReadResult reading = _temperature.Read();
            if (!reading.Ok || reading.TemperatureCelsius is not int celsius)
                throw new InvalidOperationException(reading.Error ?? "CPU package temperature is unavailable.");
            return celsius;
        }
    }

    public bool OnAc()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _readAc();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            DtsCloseResult closed;
            try
            {
                closed = _temperature.Close();
            }
            finally
            {
                _apiOwner.Dispose();
            }
            if (!closed.Ok)
                throw new InvalidOperationException("Cannot close the read-only PawnIO session.");
        }
    }

    private static void ValidateTopology(IReadOnlyList<ProcessorAddress> active, CoreBinding[] topology)
    {
        if (topology.Length != 12 || topology.Any(binding => binding.Group is < 0 or > ushort.MaxValue ||
            binding.Number is < 0 or >= 64 || binding.Core < 0))
            throw new InvalidDataException("The current physical-core mapping is incomplete or invalid.");

        var expected = active.ToHashSet();
        var mapped = new HashSet<ProcessorAddress>();
        foreach (CoreBinding binding in topology)
            if (!mapped.Add(new((ushort)binding.Group, (byte)binding.Number)))
                throw new InvalidDataException("The physical-core mapping repeats a logical processor.");

        if (!expected.SetEquals(mapped) || topology.Select(binding => binding.Core).Distinct().Count() != 6)
            throw new InvalidDataException("The current mapping must cover 12 logical processors on 6 cores.");
    }

    private static VerifiedMachine VerifyMachine(ICpuCapabilityPlatform platform,
        Func<IReadOnlyList<ProcessorAddress>, CoreBinding[]> readTopology)
    {
        HostIdentity host = platform.ReadHost();
        if (host.Rejection is { } rejection)
            throw new InvalidOperationException(rejection);

        IReadOnlyList<ProcessorAddress> active = platform.EnumerateLogicalProcessors();
        if (active.Count != 12 || active.Distinct().Count() != 12 || active.Any(cpu => cpu.Number >= 64))
            throw new InvalidDataException("Expected 12 unique active logical processors.");

        CoreBinding[] topology = readTopology(active);
        ValidateTopology(active, topology);

        using (platform.Pin(active[0]))
            if (platform.ReadCpuid(0, 0).Eax < 6 || (platform.ReadCpuid(6, 0).Ecx & 1) == 0)
                throw new InvalidOperationException("APERF/MPERF is not advertised by this processor.");

        return new(active.ToArray(), topology);
    }

    private sealed record VerifiedMachine(ProcessorAddress[] Processors, CoreBinding[] Topology);

    private static void CloseFailedOpen(DtsReader temperature, IDisposable apiOwner)
    {
        try
        {
            DtsCloseResult closed = temperature.Close();
            if (!closed.Ok)
                throw new InvalidOperationException("Cannot close the failed read-only PawnIO session.");
        }
        finally
        {
            apiOwner.Dispose();
        }
    }

    private static bool ReadAcStatus() => GetSystemPowerStatus(out SystemPowerStatus status) != 0
        && status.AcLineStatus == 1;

    private sealed class SessionPawnIoApi(IPawnIoApi inner, byte[] module) : IPawnIoApi
    {
        private static readonly HashSet<uint> AllowedMsrs = new() { 0x1A2, 0x1B1, 0xE8, 0xE7 };
        private nint _handle;

        public nint Handle => _handle != 0
            ? _handle
            : throw new InvalidOperationException("The read-only PawnIO session is not open.");

        public int Open(out nint handle)
        {
            if (_handle != 0)
            {
                handle = 0;
                return unchecked((int)0xC0000001);
            }
            int status = inner.Open(out handle);
            if (handle != 0) _handle = handle;
            return status;
        }

        public int Load(nint handle, byte[] verifiedModule)
        {
            if (handle != Handle || !ReferenceEquals(verifiedModule, module))
                throw new InvalidOperationException("Unexpected PawnIO handle or verified module.");
            return inner.Load(handle, module);
        }

        public int ReadMsr(nint handle, uint msr, out ulong value, out nuint returnedCount)
        {
            if (handle != Handle || !AllowedMsrs.Contains(msr))
                throw new InvalidOperationException("The read-only session rejected this MSR request.");
            return inner.ReadMsr(handle, msr, out value, out returnedCount);
        }

        public int Close(nint handle)
        {
            if (handle != Handle)
                throw new InvalidOperationException("Unexpected PawnIO handle during close.");
            _handle = 0;
            return inner.Close(handle);
        }
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetSystemPowerStatus(out SystemPowerStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        internal byte AcLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        internal uint BatteryLifeTime, BatteryFullLifeTime;
    }
}
