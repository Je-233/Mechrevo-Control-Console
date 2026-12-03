using System.Text.Json;

namespace PerformanceTuner.CpuCalibration;

internal sealed record BlenderRenderMessage(string Kind, int Pid, string ScenePath, long Frequency,
    long? StartedTimestamp, long? EndedTimestamp, bool? Succeeded);

internal static class BlenderRenderProtocol
{
    internal static BlenderRenderMessage Parse(string json, string expectedKind, int expectedPid,
        long expectedFrequency, IReadOnlyCollection<string> allowedPaths)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        string kind = root.GetProperty("kind").GetString()!;
        int pid = root.GetProperty("pid").GetInt32();
        long frequency = root.GetProperty("frequency").GetInt64();
        string path = root.GetProperty("scenePath").GetString()!;
        if (kind != expectedKind || pid != expectedPid || pid <= 0 || frequency != expectedFrequency
            || !Path.IsPathFullyQualified(path) || !allowedPaths.Contains(Path.GetFullPath(path), StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("Render marker identity does not match this process, clock or scene.");
        long? start = null, end = null;
        bool? succeeded = null;
        if (kind == "end")
        {
            start = root.GetProperty("startedTimestamp").GetInt64();
            end = root.GetProperty("endedTimestamp").GetInt64();
            succeeded = root.GetProperty("succeeded").GetBoolean();
            if (start <= 0 || end <= start) throw new InvalidDataException("Invalid render call timestamps.");
        }
        return new(kind, pid, Path.GetFullPath(path), frequency, start, end, succeeded);
    }
}
