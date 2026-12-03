using System.Text.Json;
using PerformanceTuner.App;
using PerformanceTuner.Core;
using PerformanceTuner.CpuCalibration;
using PerformanceTuner.CpuTemperature;

namespace PerformanceTuner.Core.Tests;

internal static class CpuShortLoadRunnerTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(CpuShortLoadRunnerWritesCompletedEvidence), CpuShortLoadRunnerWritesCompletedEvidence),
        (nameof(CpuShortLoadRunnerPreservesPartialFailure), CpuShortLoadRunnerPreservesPartialFailure),
        (nameof(CpuShortLoadRunnerRecordsCancellation), CpuShortLoadRunnerRecordsCancellation)
    ];

    private static void CpuShortLoadRunnerWritesCompletedEvidence()
    {
        using var directory = new TestDirectory();
        var runner = new CpuShortLoadRunner(directory.Temperature, directory.Evidence,
            (trace, _) =>
            {
                trace.Status = "capture_completed";
                trace.TemperatureChecks.Add(new(true, null, null, 100, 33, 67));
                trace.TemperatureClose = new(true, true, null);
                trace.MeasurementWindow = new(80, 1, 80, 1000, 1000, 2000,
                    new(new(1, 0, 1000, 1001), new(2, 10_000, 2000, 2001), 1000, 45));
            });

        var result = runner.RunAsync(default).GetAwaiter().GetResult();

        TestAssert.True(result.Completed && !result.Cancelled);
        TestAssert.Equal(80L, result.CompletedHashes!.Value);
        TestAssert.Equal(80.0, result.HashesPerSecond!.Value);
        TestAssert.Equal(45.0, result.CpuPackagePowerW!.Value);
        TestAssert.Equal(67, result.MaximumTemperatureC!.Value);
        TestAssert.True(File.Exists(result.EvidencePath));
        using var evidence = JsonDocument.Parse(File.ReadAllText(result.EvidencePath));
        TestAssert.Equal("capture_completed", evidence.RootElement.GetProperty("Status").GetString()!);
        TestAssert.True(!evidence.RootElement.GetProperty("ProductReady").GetBoolean());
    }

    private static void CpuShortLoadRunnerPreservesPartialFailure()
    {
        using var directory = new TestDirectory();
        var runner = new CpuShortLoadRunner(directory.Temperature, directory.Evidence,
            (trace, _) =>
            {
                trace.TemperatureChecks.Add(new(false, "fixture_failure", null, null, null, null));
                throw new InvalidOperationException("fixture failure");
            });

        var result = runner.RunAsync(default).GetAwaiter().GetResult();

        TestAssert.True(!result.Completed && !result.Cancelled);
        TestAssert.True(result.Errors.Any(error => error.Contains("fixture failure", StringComparison.Ordinal)));
        using var evidence = JsonDocument.Parse(File.ReadAllText(result.EvidencePath));
        TestAssert.Equal("capture_incomplete", evidence.RootElement.GetProperty("Status").GetString()!);
        TestAssert.Equal(1, evidence.RootElement.GetProperty("TemperatureChecks").GetArrayLength());
    }

    private static void CpuShortLoadRunnerRecordsCancellation()
    {
        using var directory = new TestDirectory();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var runner = new CpuShortLoadRunner(directory.Temperature, directory.Evidence,
            (trace, token) =>
            {
                token.ThrowIfCancellationRequested();
                trace.Status = "capture_completed";
            });

        var result = runner.RunAsync(cancellation.Token).GetAwaiter().GetResult();

        TestAssert.True(!result.Completed && result.Cancelled);
        using var evidence = JsonDocument.Parse(File.ReadAllText(result.EvidencePath));
        TestAssert.True(evidence.RootElement.GetProperty("Cancelled").GetBoolean());
        TestAssert.Equal("capture_incomplete", evidence.RootElement.GetProperty("Status").GetString()!);
    }

    private sealed class TestDirectory : IDisposable
    {
        private readonly string _path;
        internal string Temperature => Path.Combine(_path, "cpu-temperature");
        internal string Evidence => Path.Combine(_path, "cpu-calibration");

        internal TestDirectory()
        {
            string workspace = Path.GetFullPath(JsonStore.AllowedWorkspaceRoot);
            _path = Path.GetFullPath(Path.Combine(workspace, ".test-data", "cpu-short-runner-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(_path);
        }

        public void Dispose()
        {
            string expectedRoot = Path.GetFullPath(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".test-data"))
                + Path.DirectorySeparatorChar;
            if (!_path.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(_path).StartsWith("cpu-short-runner-", StringComparison.Ordinal))
                throw new InvalidOperationException("Test cleanup path escaped its workspace directory.");
            Directory.Delete(_path, recursive: true);
        }
    }
}
