using System.Security.Cryptography;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderOpenDataProcessTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(BlenderRuntimeShortScenesPreserveResourcesAndAreIdempotent), BlenderRuntimeShortScenesPreserveResourcesAndAreIdempotent),
        (nameof(BlenderRuntimeShortScenesRejectInvalidPackagesBeforeAnyMove), BlenderRuntimeShortScenesRejectInvalidPackagesBeforeAnyMove),
        (nameof(BlenderRuntimeShortScenesRejectReparseBeforeAnyMove), BlenderRuntimeShortScenesRejectReparseBeforeAnyMove),
        (nameof(BlenderRuntimeShortScenesEnforceResourcePathBoundaryOnly), BlenderRuntimeShortScenesEnforceResourcePathBoundaryOnly),
        (nameof(BlenderRuntimeShortScriptPreservesResourcesAndIsIdempotent), BlenderRuntimeShortScriptPreservesResourcesAndIsIdempotent),
        (nameof(BlenderRuntimeShortScriptRejectsMissingCacheAndReparseBeforeMoving), BlenderRuntimeShortScriptRejectsMissingCacheAndReparseBeforeMoving),
        (nameof(BlenderRuntimeStaysInsideWorkspaceAndUsesPinnedLauncherSource), BlenderRuntimeStaysInsideWorkspaceAndUsesPinnedLauncherSource),
        (nameof(BlenderRuntimeOfflineDoesNotRequireOfficialArchive), BlenderRuntimeOfflineDoesNotRequireOfficialArchive),
        (nameof(BlenderRuntimeOfflineRejectsMissingOrChangedMetadata), BlenderRuntimeOfflineRejectsMissingOrChangedMetadata),
        (nameof(BlenderRuntimeOfflineRejectsMetadataReparse), BlenderRuntimeOfflineRejectsMetadataReparse),
        (nameof(BlenderRuntimeUsesPinnedLocalLauncherWithoutHttp), BlenderRuntimeUsesPinnedLocalLauncherWithoutHttp),
        (nameof(BlenderRuntimeRejectsMissingOrUnpinnedLocalLauncherBeforeHttp), BlenderRuntimeRejectsMissingOrUnpinnedLocalLauncherBeforeHttp),
        (nameof(BlenderRuntimeRejectsLocalLauncherReparseBeforeHttp), BlenderRuntimeRejectsLocalLauncherReparseBeforeHttp),
        (nameof(BlenderRuntimeSelectsPinnedShortCopyAndRejectsChanges), BlenderRuntimeSelectsPinnedShortCopyAndRejectsChanges),
        (nameof(BlenderRuntimeNeverFallsBackToDeepBlender), BlenderRuntimeNeverFallsBackToDeepBlender),
        (nameof(BlenderRuntimeRejectsShortCopyReparse), BlenderRuntimeRejectsShortCopyReparse),
        (nameof(BlenderProcessRestrictsShortCacheToLocalAppData), BlenderProcessRestrictsShortCacheToLocalAppData),
        (nameof(BlenderProcessRunnerContainsAndTerminatesProcessTree), BlenderProcessRunnerContainsAndTerminatesProcessTree),
        (nameof(BlenderProcessScopesRenderPipeToCurrentRequest), BlenderProcessScopesRenderPipeToCurrentRequest)
    ];
    private static void BlenderRuntimeShortScriptPreservesResourcesAndIsIdempotent()
    {
        string root = Fixture();
        try
        {
            string cache = BlenderPaths.CacheDirectory(root);
            string scripts = Path.Combine(root, ".tools", "q", "blender-benchmark-launcher", "benchmark-scripts");
            string package = Path.Combine(scripts, new string('c', 64));
            string source = Path.Combine(package, "official-script-3.1.2");
            Directory.CreateDirectory(Path.Combine(source, "vendor"));
            File.WriteAllBytes(Path.Combine(package, "valid.launcher"), []);
            File.WriteAllBytes(Path.Combine(source, "main.py"), "# fixture"u8.ToArray());
            byte[] resource = [0, 255, 4, 23];
            File.WriteAllBytes(Path.Combine(source, "vendor", "data.bin"), resource);
            string historical = Path.Combine(cache, "q", "historical.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(historical)!);
            File.WriteAllText(historical, "keep old cache");
            var runtime = new BlenderOpenDataRuntime(_ => false);
            var first = runtime.PrepareBenchmarkScript(cache);
            string target = Path.Combine(package, "s");
            TestAssert.Equal(Path.Combine(target, "main.py"), first.EntryPoint);
            TestAssert.Equal(new string('c', 64), first.CacheKey);
            TestAssert.True(!Directory.Exists(source));
            TestAssert.Equal(0L, new FileInfo(Path.Combine(package, "valid.launcher")).Length);
            TestAssert.Equal("keep old cache", File.ReadAllText(historical));
            TestAssert.Equal(2, first.Files.Count);
            var data = first.Files.Single(file => file.Path.EndsWith("data.bin", StringComparison.Ordinal));
            TestAssert.Equal(Path.Combine(target, "vendor", "data.bin"), data.Path);
            TestAssert.Equal((long)resource.Length, data.SizeBytes);
            TestAssert.Equal(Convert.ToHexString(SHA256.HashData(resource)), data.Sha256);
            TestAssert.True(File.ReadAllBytes(data.Path).SequenceEqual(resource));
            DateTime timestamp = File.GetLastWriteTimeUtc(first.EntryPoint);
            var second = runtime.PrepareBenchmarkScript(cache);
            TestAssert.Equal(first.EntryPoint, second.EntryPoint);
            TestAssert.True(first.Files.SequenceEqual(second.Files));
            TestAssert.Equal(timestamp, File.GetLastWriteTimeUtc(first.EntryPoint));
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeShortScriptRejectsMissingCacheAndReparseBeforeMoving()
    {
        string root = Fixture();
        try
        {
            string cache = BlenderPaths.CacheDirectory(root);
            Reject(() => new BlenderOpenDataRuntime(_ => false).PrepareBenchmarkScript(cache));
            string scripts = Path.Combine(root, ".tools", "q", "blender-benchmark-launcher", "benchmark-scripts");
            string package = Path.Combine(scripts, new string('d', 64));
            string source = Path.Combine(package, "official-script-3.1.2");
            Directory.CreateDirectory(Path.Combine(source, "vendor"));
            string marker = Path.Combine(package, "valid.launcher");
            File.WriteAllBytes(marker, []);
            File.WriteAllText(Path.Combine(source, "main.py"), "# fixture");
            string resource = Path.Combine(source, "vendor", "data.bin");
            File.WriteAllBytes(resource, [7, 8, 9]);
            string target = Path.Combine(package, "s");
            foreach (string link in new[] { scripts, package, marker, source, Path.Combine(source, "main.py"),
                Path.Combine(source, "vendor"), resource, target })
            {
                Reject(() => new BlenderOpenDataRuntime(path => path.Equals(link, StringComparison.OrdinalIgnoreCase))
                    .PrepareBenchmarkScript(cache));
                TestAssert.True(Directory.Exists(source) && !Directory.Exists(target));
                TestAssert.Equal("# fixture", File.ReadAllText(Path.Combine(source, "main.py")));
                TestAssert.True(File.ReadAllBytes(resource).SequenceEqual(new byte[] { 7, 8, 9 }));
            }
        }
        finally { Directory.Delete(root, true); }
    }

    private static string[] CreateScenePackages(string root)
    {
        return new[] { "a", "b", "c" }.Select(key =>
        {
            string package = Path.Combine(root, ".tools", "q", "blender-benchmark-launcher", "scenes", key);
            string source = Path.Combine(package, "classroom");
            Directory.CreateDirectory(Path.Combine(source, "lib"));
            Directory.CreateDirectory(Path.Combine(source, "empty"));
            File.WriteAllText(Path.Combine(package, "valid.launcher"), "valid scene");
            File.WriteAllText(Path.Combine(package, "checksum"), key);
            File.WriteAllText(Path.Combine(source, "main.blend"), "scene " + key);
            File.WriteAllBytes(Path.Combine(source, "lib", "officeSupplies.blend"), [0, 255, 1, 9]);
            File.WriteAllBytes(Path.Combine(source, "lib", "._image.png"), [6, 7, 8]);
            return package;
        }).ToArray();
    }

    private static void BlenderRuntimeShortScenesPreserveResourcesAndAreIdempotent()
    {
        string root = Fixture();
        try
        {
            string[] packages = CreateScenePackages(root);
            string ignored = Path.Combine(Path.GetDirectoryName(packages[0])!, "not-valid", "main.blend");
            Directory.CreateDirectory(Path.GetDirectoryName(ignored)!);
            File.WriteAllText(ignored, "keep invalid package");
            var before = packages.ToDictionary(package => package, package => Directory.GetFiles(package, "*", SearchOption.AllDirectories)
                .ToDictionary(path => Path.GetRelativePath(package, path), path => File.ReadAllBytes(path)));
            var runtime = new BlenderOpenDataRuntime(_ => false);
            string cache = BlenderPaths.CacheDirectory(root);
            var first = runtime.PrepareBenchmarkScenes(cache);
            TestAssert.Equal(3, first.Count);
            foreach (string package in packages)
            {
                string target = Path.Combine(package, "s");
                var scene = first.Single(item => item.CacheKey == Path.GetFileName(package));
                TestAssert.Equal(Path.Combine(target, "main.blend"), scene.EntryPoint);
                TestAssert.True(!Directory.Exists(Path.Combine(package, "classroom")) && Directory.Exists(Path.Combine(target, "empty")));
                TestAssert.Equal(3, scene.Files.Count);
                foreach (var file in before[package])
                {
                    string path = Path.Combine(package, file.Key.Replace("classroom" + Path.DirectorySeparatorChar, "s" + Path.DirectorySeparatorChar));
                    TestAssert.True(File.ReadAllBytes(path).SequenceEqual(file.Value));
                    if (!path.StartsWith(target + Path.DirectorySeparatorChar, StringComparison.Ordinal)) continue;
                    var identity = scene.Files.Single(item => item.Path == path);
                    TestAssert.Equal((long)file.Value.Length, identity.SizeBytes);
                    TestAssert.Equal(Convert.ToHexString(SHA256.HashData(file.Value)), identity.Sha256);
                    File.SetLastWriteTimeUtc(path, new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc));
                }
            }
            var second = runtime.PrepareBenchmarkScenes(cache);
            for (int index = 0; index < first.Count; index++)
            {
                TestAssert.Equal(first[index].CacheKey, second[index].CacheKey);
                TestAssert.Equal(first[index].EntryPoint, second[index].EntryPoint);
                TestAssert.True(first[index].Files.SequenceEqual(second[index].Files));
                foreach (var file in second[index].Files)
                    TestAssert.Equal(new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc), File.GetLastWriteTimeUtc(file.Path));
            }
            TestAssert.Equal("keep invalid package", File.ReadAllText(ignored));
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeShortScenesRejectInvalidPackagesBeforeAnyMove()
    {
        foreach (string problem in new[] { "missing-marker", "extra-package", "missing-entry", "multiple-entry", "target-directory", "target-file" })
        {
            string root = Fixture();
            try
            {
                string[] packages = CreateScenePackages(root);
                string package = packages[^1];
                if (problem == "missing-marker") File.Delete(Path.Combine(package, "valid.launcher"));
                if (problem == "extra-package")
                {
                    string extra = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(package)!, "extra")).FullName;
                    File.WriteAllText(Path.Combine(extra, "valid.launcher"), "valid extra");
                }
                if (problem == "missing-entry") File.Delete(Path.Combine(package, "classroom", "main.blend"));
                if (problem == "multiple-entry")
                {
                    Directory.CreateDirectory(Path.Combine(package, "other"));
                    File.WriteAllText(Path.Combine(package, "other", "main.blend"), "other entry");
                }
                if (problem == "target-directory") Directory.CreateDirectory(Path.Combine(package, "s"));
                if (problem == "target-file") File.WriteAllText(Path.Combine(package, "s"), "keep collision");
                var before = Directory.GetFiles(root, "*", SearchOption.AllDirectories).ToDictionary(path => path, File.ReadAllBytes);
                var directories = Directory.GetDirectories(root, "*", SearchOption.AllDirectories).Order().ToArray();
                Reject(() => new BlenderOpenDataRuntime(_ => false).PrepareBenchmarkScenes(BlenderPaths.CacheDirectory(root)));
                TestAssert.True(directories.SequenceEqual(Directory.GetDirectories(root, "*", SearchOption.AllDirectories).Order()));
                TestAssert.Equal(before.Count, Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length);
                foreach (var file in before) TestAssert.True(File.ReadAllBytes(file.Key).SequenceEqual(file.Value));
            }
            finally { Directory.Delete(root, true); }
        }
    }

    private static void BlenderRuntimeShortScenesRejectReparseBeforeAnyMove()
    {
        string root = Fixture();
        try
        {
            string[] packages = CreateScenePackages(root);
            string package = packages[^1];
            string source = Path.Combine(package, "classroom");
            string cache = BlenderPaths.CacheDirectory(root);
            foreach (string link in new[] { Path.GetDirectoryName(root)!, root, Path.Combine(root, ".tools"), cache, Path.Combine(root, ".tools", "q"), Path.GetDirectoryName(package)!, package,
                Path.Combine(package, "valid.launcher"), source, Path.Combine(source, "main.blend"), Path.Combine(source, "lib"),
                Path.Combine(source, "lib", "officeSupplies.blend"), Path.Combine(package, "s"), Path.Combine(package, "s", "lib", "._image.png") })
            {
                Reject(() => new BlenderOpenDataRuntime(path => path.Equals(link, StringComparison.OrdinalIgnoreCase)).PrepareBenchmarkScenes(cache));
                foreach (string original in packages)
                    TestAssert.True(Directory.Exists(Path.Combine(original, "classroom")) && !Directory.Exists(Path.Combine(original, "s")));
            }
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeShortScenesEnforceResourcePathBoundaryOnly()
    {
        foreach (int length in new[] { 259, 260 })
        {
            string root = Fixture();
            try
            {
                string[] packages = CreateScenePackages(root);
                string package = packages[^1];
                string target = Path.Combine(package, "s", "lib");
                string name = new('x', length - target.Length - 1);
                string destination = Path.Combine(target, name);
                TestAssert.Equal(length, destination.Length);
                File.WriteAllBytes(Path.Combine(package, "classroom", "lib", name), [2, 3]);
                string deep = Path.Combine(root, ".tools", "q", "blender-benchmark-launcher", "blender-versions", new string('d', 100), "unused.dll");
                Directory.CreateDirectory(Path.GetDirectoryName(deep)!);
                File.WriteAllText(deep, "not loaded");
                TestAssert.True(deep.Length >= 260);
                var runtime = new BlenderOpenDataRuntime(_ => false);
                string cache = BlenderPaths.CacheDirectory(root);
                if (length == 259)
                {
                    var result = runtime.PrepareBenchmarkScenes(cache);
                    TestAssert.True(result.SelectMany(scene => scene.Files).Any(file => file.Path == destination));
                    TestAssert.True(File.ReadAllBytes(destination).SequenceEqual(new byte[] { 2, 3 }));
                }
                else
                {
                    Reject(() => runtime.PrepareBenchmarkScenes(cache));
                    foreach (string original in packages)
                        TestAssert.True(Directory.Exists(Path.Combine(original, "classroom")) && !Directory.Exists(Path.Combine(original, "s")));
                }
                TestAssert.Equal("not loaded", File.ReadAllText(deep));
            }
            finally { Directory.Delete(root, true); }
        }
    }

    private static string Fixture() => Directory.CreateDirectory(TestData.WorkspacePath(Path.Combine(
        ".test-data", "blender-process", "p-" + Guid.NewGuid().ToString("N")))).FullName;
    private static void Reject(Action action)
    {
        try { action(); } catch (IOException) { return; } catch (InvalidDataException) { return; }
        throw new Exception("Expected a rejected operation.");
    }
    private static string ArchivePath(string root) => Path.Combine(root, ".tools", "blender", "benchmark-launcher-cli-3.3.0-windows.zip");

    private static void BlenderRuntimeOfflineDoesNotRequireOfficialArchive()
    {
        string root = Fixture();
        try
        {
            string cache = BlenderPaths.CacheDirectory(root);
            string directory = Path.Combine(cache, "local-launcher-offline-v1");
            Directory.CreateDirectory(directory);
            File.Copy(Path.Combine(BlenderPaths.CacheDirectory(JsonStore.AllowedWorkspaceRoot),
                "local-launcher-offline-v1", "benchmark-launcher-cli.exe"), Path.Combine(directory, "benchmark-launcher-cli.exe"));
            File.Copy(Path.Combine(BlenderPaths.CacheDirectory(JsonStore.AllowedWorkspaceRoot),
                "local-launcher-offline-v1", "metadata.json"), Path.Combine(directory, "metadata.json"));
            using var handler = new SslFailure();
            using var client = new HttpClient(handler);
            var result = new BlenderOpenDataRuntime().EnsureLauncherAsync(root, client, default).GetAwaiter().GetResult();
            TestAssert.Equal(Path.Combine(directory, "benchmark-launcher-cli.exe"), result.LauncherPath);
            TestAssert.Equal(0, handler.Requests);
            TestAssert.True(!File.Exists(ArchivePath(root)));
            TestAssert.True(!File.Exists(Path.Combine(cache, "benchmark-launcher-cli.exe")));
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeOfflineRejectsMissingOrChangedMetadata()
    {
        foreach (bool present in new[] { false, true })
        {
            string root = Fixture();
            try
            {
                string cache = BlenderPaths.CacheDirectory(root);
                string directory = Path.Combine(cache, "local-launcher-offline-v1");
                Directory.CreateDirectory(directory);
                File.Copy(Path.Combine(BlenderPaths.CacheDirectory(JsonStore.AllowedWorkspaceRoot),
                    "local-launcher-offline-v1", "benchmark-launcher-cli.exe"), Path.Combine(directory, "benchmark-launcher-cli.exe"));
                File.Copy(ArchivePath(JsonStore.AllowedWorkspaceRoot), ArchivePath(root));
                string metadata = Path.Combine(directory, "metadata.json");
                if (present) File.WriteAllText(metadata, "changed metadata evidence");
                using var handler = new SslFailure();
                using var client = new HttpClient(handler);
                Reject(() => new BlenderOpenDataRuntime().EnsureLauncherAsync(root, client, default).GetAwaiter().GetResult());
                TestAssert.Equal(0, handler.Requests);
                if (present) TestAssert.Equal("changed metadata evidence", File.ReadAllText(metadata));
                else TestAssert.True(!File.Exists(metadata));
            }
            finally { Directory.Delete(root, true); }
        }
    }

    private static void BlenderRuntimeOfflineRejectsMetadataReparse()
    {
        string root = Fixture();
        try
        {
            string cache = BlenderPaths.CacheDirectory(root);
            string directory = Path.Combine(cache, "local-launcher-offline-v1");
            Directory.CreateDirectory(directory);
            File.Copy(Path.Combine(BlenderPaths.CacheDirectory(JsonStore.AllowedWorkspaceRoot),
                "local-launcher-offline-v1", "benchmark-launcher-cli.exe"), Path.Combine(directory, "benchmark-launcher-cli.exe"));
            File.Copy(ArchivePath(JsonStore.AllowedWorkspaceRoot), ArchivePath(root));
            string metadata = Path.Combine(directory, "metadata.json");
            File.Copy(Path.Combine(BlenderPaths.CacheDirectory(JsonStore.AllowedWorkspaceRoot),
                "local-launcher-offline-v1", "metadata.json"), metadata);
            using var handler = new SslFailure();
            using var client = new HttpClient(handler);
            Reject(() => new BlenderOpenDataRuntime(path => path == metadata)
                .EnsureLauncherAsync(root, client, default).GetAwaiter().GetResult());
            TestAssert.Equal(0, handler.Requests);
        }
        finally { Directory.Delete(root, true); }
    }
    private static void BlenderRuntimeUsesPinnedLocalLauncherWithoutHttp()
    {
        string root = Fixture();
        try
        {
            string cache = Path.Combine(root, ".tools", "blender");
            string launcher = Path.Combine(cache, "local-launcher-offline-v1", "benchmark-launcher-cli.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(launcher)!);
            File.Copy(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools", "blender", "local-launcher-offline-v1", "benchmark-launcher-cli.exe"), launcher);
            File.Copy(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools", "blender",
                "local-launcher-offline-v1", "metadata.json"), Path.Combine(Path.GetDirectoryName(launcher)!, "metadata.json"));
            using var handler = new SslFailure();
            using var client = new HttpClient(handler);
            var result = new BlenderOpenDataRuntime().EnsureLauncherAsync(root, client, default).GetAwaiter().GetResult();
            TestAssert.Equal(launcher, result.LauncherPath);
            TestAssert.Equal("3.3.0+b52.offline1", result.Version);
            TestAssert.Equal(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(launcher))), result.Sha256);
            TestAssert.Equal(cache, result.CacheRoot);
            TestAssert.True(!File.Exists(Path.Combine(cache, "benchmark-launcher-cli.exe")));
            TestAssert.Equal(0, handler.Requests);
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeRejectsMissingOrUnpinnedLocalLauncherBeforeHttp()
    {
        string root = Fixture();
        try
        {
            using var handler = new SslFailure();
            using var client = new HttpClient(handler);
            var runtime = new BlenderOpenDataRuntime();
            Reject(() => runtime.EnsureLauncherAsync(root, client, default).GetAwaiter().GetResult());
            string launcher = Path.Combine(root, ".tools", "blender", "local-launcher-offline-v1", "benchmark-launcher-cli.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(launcher)!);
            File.WriteAllText(launcher, "not the pinned local build");
            Reject(() => runtime.EnsureLauncherAsync(root, client, default).GetAwaiter().GetResult());
            TestAssert.Equal("not the pinned local build", File.ReadAllText(launcher));
            TestAssert.Equal(0, handler.Requests);
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeRejectsLocalLauncherReparseBeforeHttp()
    {
        string root = Fixture();
        try
        {
            string directory = Path.Combine(root, ".tools", "blender", "local-launcher-offline-v1");
            using var handler = new SslFailure();
            using var client = new HttpClient(handler);
            foreach (string link in new[] { directory, Path.Combine(directory, "benchmark-launcher-cli.exe") })
                Reject(() => new BlenderOpenDataRuntime(path => path == link).EnsureLauncherAsync(root, client, default).GetAwaiter().GetResult());
            TestAssert.Equal(0, handler.Requests);
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeSelectsPinnedShortCopyAndRejectsChanges()
    {
        string root = Fixture();
        try
        {
            string blender = Path.Combine(root, ".tools", "b52", "blender.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(blender)!);
            File.Copy(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".tools", "b52", "blender.exe"), blender);
            var runtime = new BlenderOpenDataRuntime();
            string cache = Path.Combine(root, ".tools", "blender");
            var identity = runtime.InspectInstalledBlender(cache);
            TestAssert.Equal(new BlenderArtifactIdentity(blender,
                "0060916D6921EB4D46C57254609D805A2EA711917399051391A52BA14BEB6327"), identity);
            File.WriteAllText(blender, "changed short copy");
            Reject(() => runtime.InspectInstalledBlender(cache));
            TestAssert.Equal("changed short copy", File.ReadAllText(blender));
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeNeverFallsBackToDeepBlender()
    {
        string root = Fixture();
        try
        {
            string cache = Path.Combine(root, ".tools", "blender");
            string deep = Path.Combine(cache, "runtime", "localappdata", "blender-benchmark-launcher", "blender-versions", "fixture", "blender.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(deep)!);
            File.WriteAllText(deep, "deep cache must not be selected");
            TestAssert.True(new BlenderOpenDataRuntime().InspectInstalledBlender(cache) is null);
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderRuntimeRejectsShortCopyReparse()
    {
        string root = Fixture();
        try
        {
            string cache = Path.Combine(root, ".tools", "blender");
            string directory = Path.Combine(root, ".tools", "b52");
            foreach (string link in new[] { directory, Path.Combine(directory, "blender.exe") })
                Reject(() => new BlenderOpenDataRuntime(path => path == link).InspectInstalledBlender(cache));
        }
        finally { Directory.Delete(root, true); }
    }

    private sealed class SslFailure : HttpMessageHandler
    {
        public int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests++;
            throw new HttpRequestException("Fixture SSL connection failed.",
                new System.Security.Authentication.AuthenticationException("Fixture certificate rejected."));
        }
    }

    private static void BlenderRuntimeStaysInsideWorkspaceAndUsesPinnedLauncherSource()
    {
        var root = Fixture();
        try
        {
            string cache = BlenderPaths.CacheDirectory(root);
            string shortCache = Path.Combine(root, ".tools", "q");
            TestAssert.Equal(shortCache, BlenderPaths.EnvironmentDirectory(cache, "LOCALAPPDATA", _ => false));
            var api = new FakeApi();
            var output = Path.Combine(cache, "results", "fixture", "stdout.json");
            var error = Path.Combine(cache, "results", "fixture", "stderr.txt");
            using (var session = new BlenderOpenDataProcess(api, _ => false).Start(new(
                Path.Combine(cache, "launcher.exe"), ["--json"], cache, cache, output, error)))
            {
                foreach (var key in new[] { "APPDATA", "LOCALAPPDATA", "TEMP", "TMP" })
                    TestAssert.Equal(key == "LOCALAPPDATA" ? shortCache : Path.Combine(cache, "r", key.ToLowerInvariant()), api.Env[key]);
                session.TerminateAsync(default).GetAwaiter().GetResult();
                _ = session.Completion.GetAwaiter().GetResult();
            }
            TestAssert.True(File.Exists(output) && File.Exists(error));
        }
        finally { Directory.Delete(root, true); }
    }
    private static void BlenderProcessRestrictsShortCacheToLocalAppData()
    {
        string root = Fixture();
        try
        {
            string cache = BlenderPaths.CacheDirectory(root);
            string q = Path.Combine(root, ".tools", "q");
            var request = new BlenderProcessRequest(Path.Combine(cache, "launcher.exe"), [], cache, cache,
                Path.Combine(cache, "stdout"), Path.Combine(cache, "stderr"));
            var api = new FakeApi();
            var runner = new BlenderOpenDataProcess(api, _ => false);
            foreach (var invalid in new[] { request with { ExecutablePath = Path.Combine(q, "launcher.exe") },
                request with { WorkingDirectory = q }, request with { StandardOutputPath = Path.Combine(q, "stdout") },
                request with { StandardErrorPath = Path.Combine(q, "stderr") }, request with { CacheRoot = Path.GetDirectoryName(cache)! } })
                Reject(() => runner.Start(invalid));
            Reject(() => new BlenderOpenDataProcess(api, path => path == q).Start(request));
            Reject(() => BlenderPaths.EnvironmentDirectory(Path.Combine(root, "other", "blender"), "LOCALAPPDATA", _ => false));
            string outside = Path.Combine(Path.GetDirectoryName(JsonStore.AllowedWorkspaceRoot)!, "outside", ".tools", "blender");
            Reject(() => BlenderPaths.EnvironmentDirectory(outside, "LOCALAPPDATA", _ => false));
            string archive = Path.Combine(TestData.WorkspacePath("."), "Archive");
            string archivedCache = BlenderPaths.CacheDirectory(archive);
            bool UnexpectedInspection(string path) => throw new InvalidOperationException("Archive reached filesystem inspection: " + path);
            using var client = new HttpClient(new SslFailure());
            Reject(() => new BlenderOpenDataRuntime(UnexpectedInspection).EnsureLauncherAsync(archive, client, default).GetAwaiter().GetResult());
            Reject(() => new BlenderOpenDataProcess(api, UnexpectedInspection).Start(new(
                Path.Combine(archivedCache, "launcher.exe"), [], archivedCache, archivedCache,
                Path.Combine(archivedCache, "stdout"), Path.Combine(archivedCache, "stderr"))));
            TestAssert.True(api.Opens.Count == 0 && !Directory.EnumerateFileSystemEntries(root).Any());
        }
        finally { Directory.Delete(root, true); }
    }

    private static void BlenderProcessRunnerContainsAndTerminatesProcessTree()
    {
        var root = Fixture();
        try
        {
            string cache = BlenderPaths.CacheDirectory(root);
            var request = new BlenderProcessRequest(Path.Combine(cache, "launcher.exe"), ["--json"], cache, cache, Path.Combine(cache, "out"), Path.Combine(cache, "err"));
            var api = new FakeApi();
            var runner = new BlenderOpenDataProcess(api, p => Path.GetFileName(p) == "linked");
            foreach (var invalid in new[] { request with { ExecutablePath = Path.Combine(cache, "..", "other.exe") }, request with { WorkingDirectory = Path.Combine(cache, "linked") }, request with { StandardErrorPath = Path.Combine(cache, "linked", "err") }, request with { StandardOutputPath = request.StandardErrorPath } })
                Reject(() => runner.Start(invalid));
            TestAssert.True(!Directory.EnumerateFileSystemEntries(root).Any() && api.Opens.Count == 0);
            using (var session = runner.Start(request))
            {
                TestAssert.True(api.Opens.SequenceEqual(new[] { ("NUL", true), (request.StandardOutputPath, true), (request.StandardErrorPath, true) }));
                TestAssert.Equal(0x2000u, api.Limits);
                TestAssert.Equal(0x08080404u, api.Flags);
                TestAssert.True(api.Attributes[0x2000d].SequenceEqual(new nint[] { 10 }));
                TestAssert.True(api.Attributes[0x20002].SequenceEqual(new nint[] { 1, 2, 3 }));
                TestAssert.True(api.Stdio.SequenceEqual(new nint[] { 1, 2, 3 }));
                foreach (var key in new[] { "APPDATA", "LOCALAPPDATA", "TEMP", "TMP" }) TestAssert.Equal(key == "LOCALAPPDATA" ? Path.Combine(root, ".tools", "q") : Path.Combine(cache, "r", key.ToLowerInvariant()), api.Env[key]);
                session.TerminateAsync(new CancellationToken(true)).GetAwaiter().GetResult();
                var result = session.Completion.GetAwaiter().GetResult();
                TestAssert.True(api.Kills == 1 && result.ActiveProcessCount == 0 && result.StandardOutput == "output" && result.StandardError == "error");
            }
            foreach (var failure in new[] { "resume", "terminate", "wait", "count" })
            {
                var failed = new FakeApi { Failure = failure };
                var broken = new BlenderOpenDataProcess(failed, _ => false);
                Reject(() => { using var session = broken.Start(request); session.TerminateAsync(new CancellationToken(true)).GetAwaiter().GetResult(); });
                TestAssert.True(failed.Kills > 0 && failed.Closed.Order().SequenceEqual(new nint[] { 1, 2, 3, 10, 20, 21 }));
            }
        }
        finally { Directory.Delete(root, true); }
    }
    private static void BlenderProcessScopesRenderPipeToCurrentRequest()
    {
        string root = Fixture();
        string? prior = Environment.GetEnvironmentVariable("PERFORMANCE_TUNER_RENDER_PIPE");
        try
        {
            Environment.SetEnvironmentVariable("PERFORMANCE_TUNER_RENDER_PIPE", "unrelated-parent-pipe");
            foreach (string? name in new string?[] { null, "test-current-suite" })
            {
                var api = new FakeApi();
                string cache = BlenderPaths.CacheDirectory(root);
                var request = new BlenderProcessRequest(Path.Combine(cache, "launcher.exe"), ["--json"], cache, cache,
                    Path.Combine(cache, name is null ? "out-old" : "out-new"), Path.Combine(cache, name is null ? "err-old" : "err-new")) { RenderPipeName = name };
                using var session = new BlenderOpenDataProcess(api, _ => false).Start(request);
                TestAssert.Equal(name, api.Env.GetValueOrDefault("PERFORMANCE_TUNER_RENDER_PIPE"));
                TestAssert.True(!session.ContainsProcess(123));
                session.TerminateAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            TestAssert.Equal("unrelated-parent-pipe", Environment.GetEnvironmentVariable("PERFORMANCE_TUNER_RENDER_PIPE"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("PERFORMANCE_TUNER_RENDER_PIPE", prior);
            Directory.Delete(root, true);
        }
    }

    private sealed class FakeApi : IBlenderWin32
    {
        public string Failure = "";
        public uint Flags, Limits;
        public int Kills;
        public Dictionary<nint, nint[]> Attributes = [];
        public Dictionary<string,string> Env = [];
        public nint[] Stdio = [];
        public List<(string,bool)> Opens = [];
        public List<nint> Closed = [];
        public nint OpenStandard(string path, bool inherit) { Opens.Add((path, inherit)); if (path != "NUL") File.WriteAllText(path, Opens.Count == 2 ? "output" : "error"); return Opens.Count; }
        public nint CreateJob(uint flags) { Limits = flags; return 10; }
        public (nint Process, nint Thread) Create(BlenderProcessRequest request, uint flags, Dictionary<nint,nint[]> attributes, nint[] stdio, Dictionary<string,string> environment) { Flags = flags; Attributes = attributes; Stdio = stdio; Env = environment; return (20,21); }
        public bool Resume(nint thread) => Failure != "resume";
        public bool Terminate(nint job) { Interlocked.Increment(ref Kills); return Failure != "terminate"; }
        public uint Wait(nint process, uint milliseconds) => Failure == "wait" ? uint.MaxValue : Volatile.Read(ref Kills) == 0 ? 258u : 0u;
        public int? Active(nint job) => Failure == "count" ? null : Volatile.Read(ref Kills) == 0 ? 2 : 0;
        public int ExitCode(nint process) => 1;
        public void Close(nint handle) => Closed.Add(handle);
    }
}
