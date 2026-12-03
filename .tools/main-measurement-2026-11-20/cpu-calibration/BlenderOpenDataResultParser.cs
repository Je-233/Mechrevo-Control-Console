using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal sealed record BlenderSceneResult(string Scene, string BlenderVersion, string LauncherLabel,
    string DeviceType, string SceneChecksum, string SystemName, int SystemCpuThreads, int DeviceCpuThreads,
    double SamplesPerMinute, double TimeLimitSeconds, double TotalRenderTimeSeconds)
{
    public int? NumberOfSamples { get; init; }
    public double? TimeForSamples { get; init; }
    public BlenderSceneScoreTiming? ScoreTiming { get; init; }
}

internal sealed record BlenderSuiteParseResult(IReadOnlyList<BlenderSceneResult> Scenes,
    double? TotalSamplesPerMinute, string? Error);

internal static class BlenderOpenDataResultParser
{
    private static readonly JsonElement ExpectedTimeLimit = JsonSerializer.SerializeToElement(30);

    public static BlenderSuiteParseResult ParseMonsterDiagnostic(string stdout) => ParseCore(stdout, ["monster"]);

    public static BlenderSuiteParseResult Parse(string stdout, IReadOnlyList<string> expectedScenes)
        => expectedScenes.Count == 3 && expectedScenes.Distinct(StringComparer.Ordinal).Count() == 3
            ? ParseCore(stdout, expectedScenes)
            : new([], null, "Expected three distinct scenes in a JSON array.");

    private static BlenderSuiteParseResult ParseCore(string stdout, IReadOnlyList<string> expectedScenes)
    {
        static BlenderSuiteParseResult Reject(string why) => new([], null, why);
        try
        {
            using var doc = JsonDocument.Parse(stdout, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = doc.RootElement;
            var missing = expectedScenes.ToHashSet(StringComparer.Ordinal);
            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() != expectedScenes.Count)
                return Reject($"Expected {expectedScenes.Count} scenes in a JSON array.");

            var results = new Dictionary<string, BlenderSceneResult>(StringComparer.Ordinal);
            foreach (var row in root.EnumerateArray())
            {
                var scene = row.GetProperty("scene");
                var label = Text(scene, "label");
                if (!missing.Remove(label)) return Reject($"Duplicate or unexpected scene: {label}.");
                var version = Text(row.GetProperty("blender_version"), "version");
                if (version != "5.2.0" && version != "5.2.0 LTS") return Reject($"Unexpected Blender version: {version}.");
                var device = row.GetProperty("device_info");
                var type = Text(device, "device_type");
                var compute = device.GetProperty("compute_devices");
                if (type != "CPU" || compute.GetArrayLength() == 0) return Reject("Expected CPU render devices.");
                foreach (var item in compute.EnumerateArray())
                {
                    if (Text(item, "type") != "CPU") return Reject("Non-CPU compute device.");
                    _ = Text(item, "name");
                }
                var system = row.GetProperty("system_info");
                var stats = row.GetProperty("stats");
                if (!JsonElement.DeepEquals(stats.GetProperty("time_limit"), ExpectedTimeLimit)) return Reject("Expected a 30-second scene time limit.");
                results.Add(label, new(label, version, Text(row.GetProperty("benchmark_launcher"), "label"),
                    type, Text(scene, "checksum").ToLowerInvariant(), Text(system, "system"), Threads(system), Threads(device),
                    Number(stats, "samples_per_minute"), 30, Number(stats, "total_render_time"))
                {
                    NumberOfSamples = stats.TryGetProperty("number_of_samples", out var n) && n.ValueKind == JsonValueKind.Number
                        && n.TryGetInt32(out int samples) && samples > 0 ? samples : null,
                    TimeForSamples = stats.TryGetProperty("time_for_samples", out var t) && t.ValueKind == JsonValueKind.Number
                        && t.TryGetDouble(out double seconds) && double.IsFinite(seconds) && seconds > 0 ? seconds : null
                });
            }
            var ordered = expectedScenes.Select(s => results[s]).ToArray();
            var total = ordered.Sum(s => s.SamplesPerMinute);
            return double.IsFinite(total) ? new(ordered, total, null) : Reject("Non-finite suite score.");
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return Reject(e.Message);
        }
    }

    private static string Text(JsonElement obj, string key) => obj.GetProperty(key).GetString() is { } text && !string.IsNullOrWhiteSpace(text)
        ? text : throw new JsonException($"Expected nonempty {key}.");

    private static int Threads(JsonElement obj) => obj.GetProperty("num_cpu_threads").TryGetInt32(out var n) && n > 0
        ? n : throw new JsonException("Expected positive integer num_cpu_threads.");

    private static double Number(JsonElement obj, string key) => obj.GetProperty(key).TryGetDouble(out var n) && double.IsFinite(n) && n > 0
        ? n : throw new JsonException($"Expected finite positive {key}.");
}
