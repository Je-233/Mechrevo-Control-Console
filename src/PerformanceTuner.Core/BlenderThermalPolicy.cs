using System.Text.Json.Serialization;

namespace PerformanceTuner.Core;

public sealed record BlenderThermalPolicy(
    [property: JsonRequired] string Version,
    [property: JsonRequired] int MaximumStartingTemperatureCelsius,
    [property: JsonRequired] int InstantStopTemperatureCelsius,
    [property: JsonRequired] int? SustainedTemperatureCelsius,
    [property: JsonRequired] int? SustainedDurationMilliseconds,
    [property: JsonRequired] string MonitoringScope);

public sealed record BlenderThermalStop(
    [property: JsonRequired] string Kind,
    [property: JsonRequired] int TemperatureCelsius,
    [property: JsonRequired] int ThresholdCelsius,
    [property: JsonRequired] double? ObservedDurationMilliseconds,
    [property: JsonRequired] long SampleTimestamp,
    [property: JsonRequired] long DecisionTimestamp,
    [property: JsonRequired] long? SustainedSinceTimestamp);

