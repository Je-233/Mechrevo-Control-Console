using System.Text.Json;

namespace PerformanceTuner.Core;

public enum GcuMonsterProbeKind { Gaming75, Gaming60 }

public sealed record GcuMonsterProbeInterval(int FromIndex, int ToIndex, double? AveragePowerW, string? UnavailableReason)
{
    public double? DeviceDurationMilliseconds { get; init; }
    public double? HostMinimumDurationMilliseconds { get; init; }
    public double? HostMaximumDurationMilliseconds { get; init; }
    public bool TimingAligned { get; init; }
    public int? MinimumTemperatureCelsius { get; init; }
    public int? MaximumTemperatureCelsius { get; init; }
}
public sealed record GcuMonsterProbeResult(bool Usable, string? StopReason)
{
    public IReadOnlyList<GcuMonsterProbeInterval> EnergyIntervals { get; init; } = [];
}

public static class GcuMonsterProbeManifest
{
    public const string Kind = "cpu_gaming75_monster_probe_v1";
    public const string WorkloadId = "blender-cpu-5.2.0-monster-probe-5s-v1";
    public const string Kind60 = "cpu_gaming60_monster_probe_v1";
    public const string WorkloadId60 = "blender-cpu-5.2.0-monster-probe-60w-5s-v1";

    public static GcuMonsterProbeKind ParseKind(string kind) => kind switch
    {
        Kind => GcuMonsterProbeKind.Gaming75,
        Kind60 => GcuMonsterProbeKind.Gaming60,
        _ => throw new JsonException("Unknown monster diagnostic kind.")
    };

    public static (string Kind, int Power, string WorkloadId) Identity(GcuMonsterProbeKind kind) => kind switch
    {
        GcuMonsterProbeKind.Gaming75 => (Kind, 75, WorkloadId),
        GcuMonsterProbeKind.Gaming60 => (Kind60, 60, WorkloadId60),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public static GcuMonsterProbeResult Read(JsonElement manifest, GcuMonsterProbeKind kind = GcuMonsterProbeKind.Gaming75)
    {
        var identity = Identity(kind);
        Require(manifest.GetProperty("schemaVersion").GetInt32() == 1, "Unknown monster manifest version.");
        var trace = manifest.GetProperty("captureTrace");
        var stage = trace.GetProperty("stageContext");
        Require(stage.GetProperty("stage").GetString() == "diagnostic" && stage.GetProperty("measurementIndex").GetInt32() == 1
            && stage.GetProperty("workloadId").GetString() == identity.WorkloadId && stage.GetProperty("mode").GetString() == "gaming"
            && stage.GetProperty("requestedPowerLimitW").GetDouble() == identity.Power && !stage.GetProperty("formalEligible").GetBoolean()
            && !stage.GetProperty("controlVerified").GetBoolean() && stage.GetProperty("actualAverageClockMHz").ValueKind == JsonValueKind.Null
            && trace.GetProperty("summary").ValueKind == JsonValueKind.Null, "Monster identity cannot describe a full score.");
        var probe = trace.GetProperty("monsterProbe");
        Require(probe.GetProperty("kind").GetString() == identity.Kind && probe.GetProperty("afterBeginMilliseconds").GetInt32() == 5000
            && probe.GetProperty("totalMilliseconds").GetInt32() == 20000 && probe.GetProperty("energyIntervalMilliseconds").GetInt32() == 250,
            "Monster budgets or kind changed.");
        bool started = probe.GetProperty("energySamplingStarted").GetBoolean();
        bool joined = probe.GetProperty("energySamplingJoined").GetBoolean(), released = probe.GetProperty("energyReaderReleased").GetBoolean();
        Require(!started || joined && released, "Monster energy sampler cleanup is unconfirmed.");
        long? load = Timestamp(probe, "loadStartedTimestamp"), begin = Timestamp(probe, "beginReceivedTimestamp"),
            stop = Timestamp(probe, "stopRequestedTimestamp"), exited = Timestamp(probe, "workloadExitedTimestamp");
        string? reason = probe.GetProperty("stopReason").GetString();
        Require(reason is null or "begin_budget" or "total_budget" or "thermal" or "manual_or_parent" or "telemetry_error" or "process_exit", "Unknown monster stop reason.");
        Require((reason is null) == !stop.HasValue && (!begin.HasValue || load.HasValue && begin >= load)
            && (!load.HasValue || exited.HasValue && exited >= load) && (reason != "begin_budget" || begin.HasValue), "Monster event timestamps conflict.");
        var suites = trace.GetProperty("suites");
        long frequency = trace.GetProperty("timestampFrequency").GetInt64();
        Require(frequency > 0 || !started, "Missing monster host clock frequency.");
        Require(suites.GetArrayLength() <= 1, "Monster probe contains extra suites.");
        foreach (var suite in suites.EnumerateArray())
        {
            Require(suite.GetProperty("phase").GetString() == "diagnostic" && suite.GetProperty("index").GetInt32() == 1, "Monster suite identity changed.");
            foreach (var scene in suite.GetProperty("scenes").EnumerateArray())
                Require(scene.GetProperty("scene").GetString() == "monster", "Monster probe contains another scene.");
            if (suite.TryGetProperty("renderWindows", out var windows) && windows.ValueKind != JsonValueKind.Null)
                foreach (var window in windows.EnumerateArray())
                    Require(window.GetProperty("scene").GetString() is null or "monster", "Monster probe contains another render window.");
        }
        var samples = probe.GetProperty("energySamples");
        Require(started || samples.GetArrayLength() <= 1, "Periodic energy samples exist without a sampler.");
        int index = 0; long previousCompleted = long.MinValue;
        JsonElement previous = default;
        bool hasFullInterval = false;
        var intervals = new List<GcuMonsterProbeInterval>();
        foreach (var frame in samples.EnumerateArray())
        {
            long attempt = frame.GetProperty("attemptStartedTimestamp").GetInt64(), acquired = frame.GetProperty("lockAcquiredTimestamp").GetInt64(),
                completed = frame.GetProperty("attemptCompletedTimestamp").GetInt64();
            Require(frame.GetProperty("index").GetInt32() == index && attempt >= previousCompleted && attempt <= acquired && acquired <= completed,
                "Energy sample ordering is invalid.");
            var reading = frame.GetProperty("reading");
            string? error = frame.GetProperty("error").GetString();
            Require((reading.ValueKind == JsonValueKind.Null) == !string.IsNullOrWhiteSpace(error), "Energy reading and error conflict.");
            if (reading.ValueKind != JsonValueKind.Null)
            {
                _ = reading.GetProperty("energyPwh").GetUInt64(); _ = reading.GetProperty("deviceTime100Ns").GetUInt64();
                long readStart = reading.GetProperty("readStartedTimestamp").GetInt64(), readEnd = reading.GetProperty("readCompletedTimestamp").GetInt64();
                Require(acquired <= readStart && readStart <= readEnd && readEnd <= completed, "Energy reading is outside its host boundaries.");
            }
            if (index > 0)
            {
                double? watts = null; string? unavailable = "read_gap";
                double? deviceMs = null, minimumMs = null, maximumMs = null;
                bool aligned = false;
                var temperatures = new List<int>();
                if (previous.ValueKind == JsonValueKind.Object && reading.ValueKind == JsonValueKind.Object)
                {
                    ulong e0 = previous.GetProperty("energyPwh").GetUInt64(), e1 = reading.GetProperty("energyPwh").GetUInt64(),
                        t0 = previous.GetProperty("deviceTime100Ns").GetUInt64(), t1 = reading.GetProperty("deviceTime100Ns").GetUInt64();
                    unavailable = e1 <= e0 ? "energy_not_increasing" : t1 <= t0 ? "device_time_not_increasing" : null;
                    if (unavailable is null) watts = (e1 - e0) * 0.036 / (t1 - t0);
                    long firstBefore = previous.GetProperty("readStartedTimestamp").GetInt64(), firstAfter = previous.GetProperty("readCompletedTimestamp").GetInt64(),
                        lastBefore = reading.GetProperty("readStartedTimestamp").GetInt64(), lastAfter = reading.GetProperty("readCompletedTimestamp").GetInt64();
                    minimumMs = (lastBefore - firstAfter) * 1000d / frequency;
                    maximumMs = (lastAfter - firstBefore) * 1000d / frequency;
                    if (t1 > t0) deviceMs = (t1 - t0) / 10000d;
                    aligned = deviceMs.HasValue && deviceMs >= minimumMs && deviceMs <= maximumMs;
                    foreach (var suite in suites.EnumerateArray())
                        foreach (var temperature in suite.GetProperty("temperatureChecks").EnumerateArray())
                            if (temperature.GetProperty("ok").GetBoolean() && temperature.TryGetProperty("call", out var call)
                                && call.ValueKind == JsonValueKind.Object && call.GetProperty("timestampFrequency").GetInt64() == frequency
                                && call.GetProperty("beforeTimestamp").GetInt64() >= firstBefore && call.GetProperty("afterTimestamp").GetInt64() <= lastAfter
                                && temperature.GetProperty("temperatureCelsius").ValueKind == JsonValueKind.Number)
                                temperatures.Add(temperature.GetProperty("temperatureCelsius").GetInt32());
                    hasFullInterval |= watts.HasValue && aligned && temperatures.Count > 0 && begin.HasValue && firstBefore >= begin;
                }
                intervals.Add(new(index - 1, index, watts, unavailable) { DeviceDurationMilliseconds = deviceMs,
                    HostMinimumDurationMilliseconds = minimumMs, HostMaximumDurationMilliseconds = maximumMs, TimingAligned = aligned,
                    MinimumTemperatureCelsius = temperatures.Count == 0 ? null : temperatures.Min(), MaximumTemperatureCelsius = temperatures.Count == 0 ? null : temperatures.Max() });
            }
            previous = reading; previousCompleted = completed; index++;
        }
        return new(begin.HasValue && started && joined && released && reason is not null && hasFullInterval, reason) { EnergyIntervals = intervals };
    }

    private static long? Timestamp(JsonElement value, string name) => value.GetProperty(name).ValueKind == JsonValueKind.Null ? null : value.GetProperty(name).GetInt64();
    private static void Require(bool value, string message) { if (!value) throw new JsonException(message); }
}
