using System.Security.Cryptography;
using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal sealed record BlenderRenderAssets(BlenderRuntime Launcher, BlenderScriptIdentity Script, IReadOnlyDictionary<string,string> SceneLabels)
{
    private const string ManifestHash = "0C6E2CB5B7150162C7BE08E035401B50F6781427DB3E2B3E856686A9B46E26E8";
    private const string ScoreWrapperSha256 = "AEF8BF9765779EBA39474829134AD2964B380441E54F241951ABDB2FE4DEE861";
    internal static BlenderRenderAssets Load(string workspaceRoot, bool scoreClock = false)
        => Load(workspaceRoot, scoreClock, File.OpenRead);

    internal static BlenderRenderAssets Load(string workspaceRoot, bool scoreClock, Func<string, Stream> openRead)
    {
        string cache = BlenderPaths.CacheDirectory(workspaceRoot);
        string manifest = BlenderPaths.Check(JsonStore.AllowedWorkspaceRoot, Path.Combine(cache, "local-launcher-offline-v1", "asset-manifest.json"), BlenderPaths.IsLink);
        byte[] bytes = File.ReadAllBytes(manifest);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != ManifestHash)
            throw new InvalidDataException("Render telemetry asset manifest does not match the pinned local build.");
        using var document = JsonDocument.Parse(bytes);
        string version = document.RootElement.GetProperty("version").GetString()!;
        if (version != BlenderOpenDataRuntime.LauncherVersion) throw new InvalidDataException("Unexpected render launcher version.");
        var resources = new List<BlenderScriptResource>();
        BlenderRuntime? launcher = null;
        Dictionary<string,string>? sceneLabels = null;
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in document.RootElement.GetProperty("files").EnumerateArray())
        {
            string relative = item.GetProperty("path").GetString()!;
            string path = BlenderPaths.Check(cache, Path.Combine(cache, relative), BlenderPaths.IsLink);
            if (!paths.Add(path)) throw new InvalidDataException("Duplicate render asset.");
            using var stream = openRead(path);
            string hash = Convert.ToHexString(SHA256.HashData(stream));
            if (stream.Length != item.GetProperty("sizeBytes").GetInt64() || hash != item.GetProperty("sha256").GetString())
                throw new InvalidDataException("Render asset identity mismatch: " + relative);
            if (relative == "local-launcher-offline-v1/metadata.json")
            {
                stream.Position = 0;
                using var metadata = JsonDocument.Parse(stream);
                var build = metadata.RootElement.GetProperty("message").GetProperty("blender_versions").EnumerateArray().Single(v =>
                    v.GetProperty("label").GetString() == "5.2.0" && v.GetProperty("operating_system").GetString() == "windows"
                    && v.GetProperty("architecture").GetString() == "x64");
                sceneLabels = build.GetProperty("available_scenes").EnumerateArray().ToDictionary(
                    s => s.GetProperty("checksum").GetString()!, s => s.GetProperty("label").GetString()!, StringComparer.OrdinalIgnoreCase);
            }
            if (relative == "local-launcher-offline-v1/benchmark-launcher-cli.exe")
                launcher = new(path, version, hash, cache);
            else resources.Add(new(path, stream.Length, hash));
        }
        string entry = Path.Combine(cache, "rt1", "main.py");
        if (launcher is null || sceneLabels is null || !paths.Contains(entry) || !paths.Contains(Path.Combine(cache, "rt1", "render_telemetry.py")))
            throw new InvalidDataException("Render assets are incomplete.");
        if (!scoreClock) return new(launcher, new("local-render-call-v1", entry, resources), sceneLabels);

        string wrapper = BlenderPaths.Check(cache, Path.Combine(cache, "score-stage-v1", "main.py"), BlenderPaths.IsLink);
        using var script = openRead(wrapper);
        string wrapperHash = Convert.ToHexString(SHA256.HashData(script));
        if (wrapperHash != ScoreWrapperSha256)
            throw new InvalidDataException("Score-clock wrapper SHA-256 does not match the pinned script: " + wrapper);
        resources.Add(new(wrapper, script.Length, wrapperHash));
        return new(launcher, new("score-stage-v1", wrapper, resources), sceneLabels);
    }
}
