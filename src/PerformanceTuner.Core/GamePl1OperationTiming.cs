using System.Text.Json.Serialization;

namespace PerformanceTuner.Core;

public sealed record GamePl1OperationTiming(
    [property: JsonRequired] DateTimeOffset StartUtc,
    [property: JsonRequired] DateTimeOffset EndUtc,
    [property: JsonRequired] long StartTimestamp,
    [property: JsonRequired] long EndTimestamp,
    [property: JsonRequired] long TimestampFrequency);

public sealed record GamePl1WriteTiming(
    [property: JsonRequired] string Phase,
    [property: JsonRequired] int TargetPl1,
    [property: JsonRequired] GamePl1OperationTiming Timing);
