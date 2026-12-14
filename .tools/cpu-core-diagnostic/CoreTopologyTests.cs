using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreDiagnostic;

internal static class CoreTopologyTests
{
    public static void Run()
    {
        byte[] topology = [.. Record(1, 0x8000_0000_0000_0001UL), .. Record(0, 0b1001), .. Record(0, 0b10)];
        ProcessorAddress[] active = [new(0, 3), new(1, 0), new(0, 1), new(0, 0), new(1, 63)];
        CoreBinding[] expected = [new(0, 3, 1), new(1, 0, 0), new(0, 1, 2), new(0, 0, 1), new(1, 63, 0)];
        if (!CoreTopology.Parse(topology, active).SequenceEqual(expected))
            throw new InvalidOperationException("Core bindings must follow active addresses and the reported group masks.");

        byte[] first = Record(0, 1);
        ProcessorAddress[] one = [new(0, 0)];
        ProcessorAddress[] two = [new(0, 0), new(0, 1)];
        Reject("overlapping core masks", [.. first, .. Record(0, 3)], two);
        Reject("duplicate active address", first, [new(0, 0), new(0, 0)]);
        Reject("missing active processor", first, two);
        Reject("extra processor", Record(0, 3), one);
        Reject("wrong group with matching processor number", Record(1, 1), one);
        Reject("wrong mask with matching population", Record(0, 2), one);
        Reject("empty topology", [], one);
        Reject("empty active set", [], []);
        Reject("empty core mask", [.. first, .. Record(0, 0)], one);
        Reject("truncated affinity", first[..^1], one);
        Reject("partial trailing header", [.. first, 0], one);

        byte[] wrongRelation = Record(0, 1);
        wrongRelation[0] = 3;
        Reject("package instead of core", wrongRelation, one);
        byte[] wrongSize = Record(0, 1);
        wrongSize[4] = 0;
        Reject("zero record size", wrongSize, one);
        BinaryPrimitives.WriteUInt32LittleEndian(wrongSize.AsSpan(4), uint.MaxValue);
        Reject("oversized record", wrongSize, one);
        byte[] wrongCount = Record(0, 1);
        wrongCount[30] = 0;
        Reject("missing group affinity", wrongCount, one);
        wrongCount[30] = 2;
        Reject("invalid group count for a core", wrongCount, one);
    }

    private static byte[] Record(ushort group, ulong mask)
    {
        var record = new byte[48];
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), (uint)record.Length);
        if (System.Numerics.BitOperations.PopCount(mask) > 1) record[8] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(30), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(record.AsSpan(32), mask);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(40), group);
        return record;
    }

    private static void Reject(string scenario, byte[] bytes, ProcessorAddress[] active)
    {
        try
        {
            CoreTopology.Parse(bytes, active);
        }
        catch (InvalidDataException)
        {
            return;
        }
        throw new InvalidOperationException($"Core topology accepted {scenario}.");
    }
}
