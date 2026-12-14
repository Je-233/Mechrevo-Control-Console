using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreDiagnostic;

internal readonly record struct CycleSample(
    ushort Group,
    byte Number,
    ulong Aperf,
    ulong Mperf,
    long AperfStartQpc,
    long AperfEndQpc,
    long MperfStartQpc,
    long MperfEndQpc);

internal static class CycleSampler
{
    private const uint AperfMsr = 0xE8;
    private const uint MperfMsr = 0xE7;

    public static CycleSample[] Sweep(
        IPawnIoApi api, nint handle, ICpuCapabilityPlatform platform,
        IReadOnlyList<ProcessorAddress> processors, CancellationToken token,
        TimeProvider? time = null)
    {
        if (handle == 0) throw new ArgumentException("An open counter handle is required.", nameof(handle));
        if (processors.Count == 0) throw new ArgumentException("No logical processors.", nameof(processors));

        TimeProvider clock = time ?? TimeProvider.System;
        var samples = new CycleSample[processors.Count];
        for (int index = 0; index < samples.Length; index++)
        {
            token.ThrowIfCancellationRequested();
            ProcessorAddress processor = processors[index];
            using var binding = platform.Pin(processor);
            var aperf = ReadCounter(processor, AperfMsr);
            var mperf = ReadCounter(processor, MperfMsr);
            samples[index] = new(processor.Group, processor.Number, aperf.Value, mperf.Value,
                aperf.StartQpc, aperf.EndQpc, mperf.StartQpc, mperf.EndQpc);
        }
        token.ThrowIfCancellationRequested();
        return samples;

        (ulong Value, long StartQpc, long EndQpc) ReadCounter(ProcessorAddress processor, uint msr)
        {
            token.ThrowIfCancellationRequested();
            long start = clock.GetTimestamp();
            int status = api.ReadMsr(handle, msr, out ulong value, out nuint count);
            long end = clock.GetTimestamp();
            if (status != 0 || count != 1)
                throw new InvalidDataException(
                    $"Processor {processor.Group}:{processor.Number} MSR 0x{msr:X} returned NTSTATUS 0x{status:X8}, count {count}.");
            return (value, start, end);
        }
    }
}
