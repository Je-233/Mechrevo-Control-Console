using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class BlenderScoreRuntimeTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(ScoreClockRequiresTrailingStageFlag), ScoreClockRequiresTrailingStageFlag),
        (nameof(ScoreClockReadsLegacyStageAsOfficialWorkload), ScoreClockReadsLegacyStageAsOfficialWorkload),
        (nameof(ScoreClockPinsReplayedBinaryAndKeepsOfficialDefault), ScoreClockPinsReplayedBinaryAndKeepsOfficialDefault),
        (nameof(ScoreClockRejectsMissingChangedOrLinkedBinary), ScoreClockRejectsMissingChangedOrLinkedBinary),
        (nameof(ScoreClockAddsWrapperToAuditedRt1Resources), ScoreClockAddsWrapperToAuditedRt1Resources),
        (nameof(ScoreClockRejectsMissingWrapperAndChangedResources), ScoreClockRejectsMissingWrapperAndChangedResources)
    ];

    private static readonly string[] StageArgs = ["--capture-blender-cpu-stage", "--run-id", "528d207b-e5bf-4d46-8557-489b07c5868c",
        "--mode", "Gaming", "--cpu-power-w", "75", "--stage", "scan", "--measurement-index", "1"];
    private static string Cache => BlenderPaths.CacheDirectory(JsonStore.AllowedWorkspaceRoot);

    private static void ScoreClockRequiresTrailingStageFlag()
    {
        TestAssert.True(BlenderCpuStage.TryParse(StageArgs, out var original));
        TestAssert.True(!original!.ScoreClock);
        TestAssert.Equal(BlenderCpuStage.WorkloadId, original.WorkloadId);
        TestAssert.True(BlenderCpuStage.TryParse([.. StageArgs, "--score-clock"], out var clock));
        TestAssert.True(clock!.ScoreClock);
        TestAssert.Equal(BlenderCpuStage.ScoreClockWorkloadId, clock.WorkloadId);
        TestAssert.True(clock.WorkloadId != original.WorkloadId);
        TestAssert.True(!clock.ControlVerified && !clock.FormalEligible);
        string[][] invalid = [[.. StageArgs, "--Score-Clock"], [.. StageArgs, "--score-clock", "--score-clock"],
            [.. StageArgs[..^1], "--score-clock", StageArgs[^1]], [.. StageArgs, "--score-clock=true"]];
        foreach (var args in invalid) TestAssert.True(!BlenderCpuStage.TryParse(args, out _));
    }

    private static void ScoreClockReadsLegacyStageAsOfficialWorkload()
    {
        TestAssert.True(BlenderCpuStage.TryParse([.. StageArgs, "--score-clock"], out var stage));
        var json = JsonSerializer.SerializeToNode(stage)!.AsObject();
        TestAssert.True(json.Deserialize<BlenderCpuStageContext>()!.ScoreClock);
        json.Remove("ScoreClock");
        json["WorkloadId"] = BlenderCpuStage.WorkloadId;
        var historical = json.Deserialize<BlenderCpuStageContext>()!;
        TestAssert.True(!historical.ScoreClock);
        TestAssert.Equal(BlenderCpuStage.WorkloadId, historical.WorkloadId);
    }

    private static void ScoreClockPinsReplayedBinaryAndKeepsOfficialDefault()
    {
        var directory = Path.Combine(Cache, "cpu-score-boundary-20261202");
        string path = Directory.EnumerateDirectories(directory, "clock-run-*")
            .Select(run => Path.Combine(run, "clock-replay.json")).Single(File.Exists);
        using var replay = JsonDocument.Parse(File.ReadAllBytes(path));
        var evidence = replay.RootElement;
        TestAssert.True(evidence.GetProperty("passed").GetBoolean());
        string binary = evidence.GetProperty("evidence").GetProperty("render").GetProperty("binary").GetString()!;
        string hash = evidence.GetProperty("binarySha256").GetString()!.ToUpperInvariant();
        TestAssert.Equal(hash, BlenderOpenDataRuntime.ScoreBlenderSha256);
        TestAssert.Equal(binary, BlenderPaths.ScoreBlenderExecutable(Cache));
        IBlenderOpenDataRuntime clock = new BlenderOpenDataRuntime(scoreClock: true);
        TestAssert.True(clock.ScoreClock);
        TestAssert.Equal(new BlenderArtifactIdentity(binary, hash), clock.InspectInstalledBlender(Cache));
        IBlenderOpenDataRuntime original = new BlenderOpenDataRuntime();
        TestAssert.True(!original.ScoreClock);
        TestAssert.Equal(new BlenderArtifactIdentity(BlenderPaths.ShortBlenderExecutable(Cache),
            "0060916D6921EB4D46C57254609D805A2EA711917399051391A52BA14BEB6327"), original.InspectInstalledBlender(Cache));
    }

    private static void ScoreClockRejectsMissingChangedOrLinkedBinary()
    {
        string absentCache = BlenderPaths.CacheDirectory(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".test-data", Guid.NewGuid().ToString("N")));
        TestAssert.Throws<FileNotFoundException>(() => new BlenderOpenDataRuntime(true).InspectInstalledBlender(absentCache));
        string binary = BlenderPaths.ScoreBlenderExecutable(Cache);
        var changed = new BlenderOpenDataRuntime(BlenderPaths.IsLink, scoreClock: true, openRead: path =>
        {
            TestAssert.Equal(binary, path);
            return new MemoryStream([1, 2, 3]);
        });
        TestAssert.Throws<InvalidDataException>(() => changed.InspectInstalledBlender(Cache));
        var linked = new BlenderOpenDataRuntime(path => path == Path.GetDirectoryName(binary), scoreClock: true);
        TestAssert.Throws<IOException>(() => linked.InspectInstalledBlender(Cache));
    }

    private static void ScoreClockAddsWrapperToAuditedRt1Resources()
    {
        var original = BlenderRenderAssets.Load(JsonStore.AllowedWorkspaceRoot);
        var clock = BlenderRenderAssets.Load(JsonStore.AllowedWorkspaceRoot, scoreClock: true);
        string wrapper = Path.Combine(Cache, "score-stage-v1", "main.py");
        TestAssert.Equal(Path.Combine(Cache, "rt1", "main.py"), original.Script.EntryPoint);
        TestAssert.Equal("local-render-call-v1", original.Script.CacheKey);
        TestAssert.Equal(original.Launcher, clock.Launcher);
        TestAssert.Equal(wrapper, clock.Script.EntryPoint);
        TestAssert.Equal("score-stage-v1", clock.Script.CacheKey);
        TestAssert.True(clock.Script.Files.Where(file => file.Path != wrapper).SequenceEqual(original.Script.Files));
        var identity = clock.Script.Files.Single(file => file.Path == wrapper);
        using var bytes = File.OpenRead(wrapper);
        TestAssert.Equal(bytes.Length, identity.SizeBytes);
        TestAssert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), identity.Sha256);
    }

    private static void ScoreClockRejectsMissingWrapperAndChangedResources()
    {
        string wrapper = Path.Combine(Cache, "score-stage-v1", "main.py");
        Stream WithoutWrapper(string path) => path == wrapper ? throw new FileNotFoundException("Fixture missing wrapper", path) : File.OpenRead(path);
        TestAssert.Equal(Path.Combine(Cache, "rt1", "main.py"),
            BlenderRenderAssets.Load(JsonStore.AllowedWorkspaceRoot, false, WithoutWrapper).Script.EntryPoint);
        TestAssert.Throws<FileNotFoundException>(() => BlenderRenderAssets.Load(JsonStore.AllowedWorkspaceRoot, true, WithoutWrapper));
        foreach (var changed in new[] { wrapper, Path.Combine(Cache, "rt1", "main.py"), Path.Combine(Cache, "rt1", "render_telemetry.py") })
        {
            TestAssert.Throws<InvalidDataException>(() => BlenderRenderAssets.Load(JsonStore.AllowedWorkspaceRoot, true,
                path => path == changed ? new MemoryStream(new byte[new FileInfo(path).Length]) : File.OpenRead(path)));
        }
    }
}
