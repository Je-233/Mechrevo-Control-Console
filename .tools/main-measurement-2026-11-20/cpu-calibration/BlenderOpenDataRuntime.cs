using System.Security.Cryptography;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

public sealed record BlenderRuntime(string LauncherPath, string Version, string Sha256, string CacheRoot);
public sealed record BlenderArtifactIdentity(string ExecutablePath, string Sha256);
public sealed record BlenderScriptResource(string Path, long SizeBytes, string Sha256);
public sealed record BlenderScriptIdentity(string CacheKey, string EntryPoint, IReadOnlyList<BlenderScriptResource> Files);
public sealed record BlenderSceneResource(string Path, long SizeBytes, string Sha256);
public sealed record BlenderSceneIdentity(string CacheKey, string EntryPoint, IReadOnlyList<BlenderSceneResource> Files);

public interface IBlenderOpenDataRuntime
{
    bool ScoreClock => false;
    Task<BlenderRuntime> EnsureLauncherAsync(string workspaceRoot, HttpClient client, CancellationToken token);
    BlenderArtifactIdentity? InspectInstalledBlender(string cacheRoot);
    BlenderScriptIdentity PrepareBenchmarkScript(string cacheRoot);
    IReadOnlyList<BlenderSceneIdentity> PrepareBenchmarkScenes(string cacheRoot);
}

internal static class BlenderPaths
{
    internal static string CacheDirectory(string workspaceRoot) => Path.Combine(workspaceRoot, ".tools", "blender");
    internal static string ShortBlenderExecutable(string cacheRoot) => Path.GetFullPath(Path.Combine(cacheRoot, "..", "b52", "blender.exe"));
    internal static string ScoreBlenderExecutable(string cacheRoot) => Path.GetFullPath(Path.Combine(cacheRoot, "..", "..", ".build", "cb", "install", "blender.exe"));
    internal static string EnvironmentDirectory(string cacheRoot, string variable, Func<string,bool> isLink)
    {
        if (!variable.Equals("LOCALAPPDATA", StringComparison.OrdinalIgnoreCase))
            return Check(cacheRoot, Path.Combine(cacheRoot, "r", variable.ToLowerInvariant()), isLink);

        string cache = Check(JsonStore.AllowedWorkspaceRoot, cacheRoot, isLink);
        string? tools = Path.GetDirectoryName(cache);
        if (tools is null || !Path.GetFileName(tools).Equals(".tools", StringComparison.OrdinalIgnoreCase)
            || !Path.GetFileName(cache).Equals("blender", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Expected a workspace .tools/blender cache root for LOCALAPPDATA.");
        return Check(tools, Path.Combine(tools, "q"), isLink);
    }
    internal static bool IsLink(string path)
    {
        try { return File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint); }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }
    internal static string Check(string root, string path, Func<string,bool> isLink)
    {
        if (!Path.IsPathFullyQualified(root) || !Path.IsPathFullyQualified(path)) throw new IOException("Absolute paths required.");
        var full = JsonStore.NormalizeWritableWorkspacePath(path);
        var relative = Path.GetRelativePath(root, full);
        if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar)) throw new IOException("Path escapes cache.");
        for (string? part = full; part != null; part = Path.GetDirectoryName(part))
            if (isLink(part)) throw new IOException("Reparse path: " + part);
        return full;
    }
}

public sealed class BlenderOpenDataRuntime : IBlenderOpenDataRuntime
{
    public const string LauncherVersion = "3.3.0+b52.offline1";
    public const string LauncherUrl = "";
    private const string LocalLauncherSha256 = "47C67404411637C2D9CE9F4FD6B9A8B6ECA654719026B5EB1A2A0D7D7C6E5104";
    private const string ShortBlenderSha256 = "0060916D6921EB4D46C57254609D805A2EA711917399051391A52BA14BEB6327";
    internal const string ScoreBlenderSha256 = "69AD118ABC38D540682FDE0BCB2C86FD650CA360EE538E597745C005F5869084";
    internal const string MetadataSha256 = "7C1D7E67A403C10B1ED50797E278E1EDC496C24996638FDE951557F9884789DE";
    private readonly Func<string,bool> _isLink;
    private readonly Func<string, Stream> _openRead;
    public bool ScoreClock { get; }
    public BlenderOpenDataRuntime() : this(false) { }
    public BlenderOpenDataRuntime(bool scoreClock) : this(BlenderPaths.IsLink, scoreClock) { }
    internal BlenderOpenDataRuntime(Func<string,bool> isLink, bool scoreClock = false, Func<string, Stream>? openRead = null)
    {
        _isLink = isLink;
        _openRead = openRead ?? File.OpenRead;
        ScoreClock = scoreClock;
    }

    public Task<BlenderRuntime> EnsureLauncherAsync(string workspaceRoot, HttpClient client, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string cache = BlenderPaths.Check(workspaceRoot, BlenderPaths.CacheDirectory(workspaceRoot), _isLink);
        string launcher = BlenderPaths.Check(cache, Path.Combine(cache, "local-launcher-offline-v1", "benchmark-launcher-cli.exe"), _isLink);
        if (!File.Exists(launcher)) throw new FileNotFoundException("Pinned local benchmark launcher is missing.", launcher);
        string sha256 = Hash(launcher);
        if (!sha256.Equals(LocalLauncherSha256, StringComparison.Ordinal))
            throw new InvalidDataException("Local benchmark launcher SHA-256 does not match the pinned local build: " + launcher);
        string metadata = BlenderPaths.Check(cache, Path.Combine(Path.GetDirectoryName(launcher)!, "metadata.json"), _isLink);
        if (Hash(metadata) != MetadataSha256)
            throw new InvalidDataException("Local benchmark metadata SHA-256 does not match the pinned snapshot: " + metadata);
        return Task.FromResult(new BlenderRuntime(launcher, LauncherVersion, sha256, cache));
    }

    public BlenderScriptIdentity PrepareBenchmarkScript(string cacheRoot)
    {
        string local = BlenderPaths.EnvironmentDirectory(cacheRoot, "LOCALAPPDATA", _isLink);
        string scripts = BlenderPaths.Check(local, Path.Combine(local, "blender-benchmark-launcher", "benchmark-scripts"), _isLink);
        var packages = new List<string>();
        foreach (string directory in Directory.EnumerateDirectories(scripts))
        {
            string marker = BlenderPaths.Check(scripts, Path.Combine(directory, "valid.launcher"), _isLink);
            if (File.Exists(marker)) packages.Add(directory);
        }
        if (packages.Count != 1) throw new InvalidDataException("Expected exactly one valid benchmark script package.");
        string package = packages[0];
        var entries = new List<string>();
        foreach (string directory in Directory.EnumerateDirectories(package))
        {
            string entry = BlenderPaths.Check(scripts, Path.Combine(directory, "main.py"), _isLink);
            if (File.Exists(entry)) entries.Add(directory);
        }
        if (entries.Count != 1) throw new InvalidDataException("Expected exactly one benchmark script main.py entry.");
        string source = entries[0];
        string target = BlenderPaths.Check(scripts, Path.Combine(package, "s"), _isLink);
        bool move = !source.Equals(target, StringComparison.OrdinalIgnoreCase);
        if (move && (Directory.Exists(target) || File.Exists(target)))
            throw new IOException("Short benchmark script directory already exists: " + target);
        var files = new List<BlenderScriptResource>();
        var pending = new Stack<string>();
        pending.Push(source);
        while (pending.TryPop(out string? directory))
        {
            foreach (string entry in Directory.EnumerateFileSystemEntries(directory))
            {
                string path = BlenderPaths.Check(scripts, entry, _isLink);
                if (Directory.Exists(path)) { pending.Push(path); continue; }
                using var stream = File.OpenRead(path);
                files.Add(new(Path.Combine(move ? target : source, Path.GetRelativePath(source, path)),
                    stream.Length, Convert.ToHexString(SHA256.HashData(stream))));
            }
        }
        if (move) Directory.Move(source, target);
        return new(Path.GetFileName(package), Path.Combine(move ? target : source, "main.py"),
            files.OrderBy(file => file.Path, StringComparer.Ordinal).ToArray());
    }

    public IReadOnlyList<BlenderSceneIdentity> PrepareBenchmarkScenes(string cacheRoot)
    {
        string local = BlenderPaths.EnvironmentDirectory(cacheRoot, "LOCALAPPDATA", _isLink);
        string scenes = BlenderPaths.Check(local, Path.Combine(local, "blender-benchmark-launcher", "scenes"), _isLink);
        var packages = new List<string>();
        foreach (string directory in Directory.EnumerateDirectories(scenes))
        {
            string marker = BlenderPaths.Check(scenes, Path.Combine(directory, "valid.launcher"), _isLink);
            if (File.Exists(marker)) packages.Add(directory);
        }
        if (packages.Count != 3) throw new InvalidDataException("Expected exactly three valid benchmark scene packages.");
        var prepared = new List<(string Source, string Target, BlenderSceneIdentity Identity)>();
        foreach (string package in packages.Order(StringComparer.Ordinal))
        {
            var entries = new List<string>();
            foreach (string directory in Directory.EnumerateDirectories(package))
            {
                string entry = BlenderPaths.Check(scenes, Path.Combine(directory, "main.blend"), _isLink);
                if (File.Exists(entry)) entries.Add(directory);
            }
            if (entries.Count != 1) throw new InvalidDataException("Expected exactly one benchmark scene main.blend entry: " + package);
            string source = entries[0];
            string target = BlenderPaths.Check(scenes, Path.Combine(package, "s"), _isLink);
            if (!source.Equals(target, StringComparison.OrdinalIgnoreCase) && (Directory.Exists(target) || File.Exists(target)))
                throw new IOException("Short benchmark scene directory already exists: " + target);
            var files = new List<BlenderSceneResource>();
            var pending = new Stack<string>();
            pending.Push(source);
            while (pending.TryPop(out string? directory))
            {
                foreach (string entry in Directory.EnumerateFileSystemEntries(directory))
                {
                    string path = BlenderPaths.Check(scenes, entry, _isLink);
                    string destination = BlenderPaths.Check(scenes, Path.Combine(target, Path.GetRelativePath(source, path)), _isLink);
                    if (destination.Length >= 260) throw new IOException("Benchmark scene resource path must be shorter than 260 characters: " + destination);
                    if (Directory.Exists(path)) { pending.Push(path); continue; }
                    using var stream = File.OpenRead(path);
                    files.Add(new(destination, stream.Length, Convert.ToHexString(SHA256.HashData(stream))));
                }
            }
            prepared.Add((source, target, new(Path.GetFileName(package), Path.Combine(target, "main.blend"),
                files.OrderBy(file => file.Path, StringComparer.Ordinal).ToArray())));
        }
        foreach (var scene in prepared)
            if (!scene.Source.Equals(scene.Target, StringComparison.OrdinalIgnoreCase)) Directory.Move(scene.Source, scene.Target);
        return prepared.Select(scene => scene.Identity).ToArray();
    }

    public BlenderArtifactIdentity? InspectInstalledBlender(string cacheRoot)
    {
        string workspace = Path.GetFullPath(Path.Combine(cacheRoot, "..", ".."));
        string path = BlenderPaths.Check(workspace, ScoreClock ? BlenderPaths.ScoreBlenderExecutable(cacheRoot)
            : BlenderPaths.ShortBlenderExecutable(cacheRoot), _isLink);
        if (!File.Exists(path))
        {
            if (ScoreClock) throw new FileNotFoundException("Pinned score-clock Blender executable is missing.", path);
            return null;
        }
        string sha256 = Hash(path);
        if (sha256 != (ScoreClock ? ScoreBlenderSha256 : ShortBlenderSha256))
            throw new InvalidDataException(ScoreClock ? "Score-clock Blender SHA-256 does not match the pinned executable: " + path
                : "Blender short-copy SHA-256 does not match the pinned executable.");
        return new(path, sha256);
    }
    private string Hash(string path) { using var file = _openRead(path); return Convert.ToHexString(SHA256.HashData(file)); }
}
