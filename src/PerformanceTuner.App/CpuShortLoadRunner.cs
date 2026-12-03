using System.Text.Json;
using PerformanceTuner.CpuCalibration;

namespace PerformanceTuner.App;

internal sealed record CpuShortLoadResult(
    bool Completed,
    bool Cancelled,
    long? CompletedHashes,
    double? HashesPerSecond,
    double? CpuPackagePowerW,
    int? MaximumTemperatureC,
    string EvidencePath,
    IReadOnlyList<string> Errors);

internal interface ICpuShortLoadRunner
{
    Task<CpuShortLoadResult> RunAsync(CancellationToken token);
}

internal sealed class CpuShortLoadRunner : ICpuShortLoadRunner
{
    private readonly string _evidenceDirectory;
    private readonly Action<CpuThermalTrace, CancellationToken> _collect;

    internal CpuShortLoadRunner(string temperatureDirectory, string evidenceDirectory)
        : this(temperatureDirectory, evidenceDirectory,
            (trace, token) => CpuCalibrationEntry.Collect(trace, temperatureDirectory, token)) { }

    internal CpuShortLoadRunner(string temperatureDirectory, string evidenceDirectory,
        Action<CpuThermalTrace, CancellationToken> collect)
    {
        _evidenceDirectory = Path.GetFullPath(evidenceDirectory);
        _collect = collect;
    }

    public Task<CpuShortLoadResult> RunAsync(CancellationToken token) =>
        Task.Run(() => Capture(token));

    private CpuShortLoadResult Capture(CancellationToken token)
    {
        Directory.CreateDirectory(_evidenceDirectory);
        var path = Path.Combine(_evidenceDirectory, $"cpu-short-result-{DateTime.UtcNow.Ticks}.json");
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        var trace = CpuCalibrationEntry.Capture(_collect, token);
        JsonSerializer.Serialize(output, trace, new JsonSerializerOptions { WriteIndented = true });
        output.WriteByte((byte)'\n');

        int? maximumTemperature = trace.TemperatureChecks
            .Where(reading => reading.Ok && reading.TemperatureCelsius.HasValue)
            .Select(reading => reading.TemperatureCelsius)
            .Max();
        var window = trace.MeasurementWindow;
        bool completed = trace.Status == "capture_completed" && window is not null
            && trace.Errors.Count == 0 && trace.TemperatureClose is { Ok: true };
        return new(completed, trace.Cancelled, completed ? window!.CompletedHashes : null,
            completed ? window!.HashesPerSecond : null, completed ? window!.CpuPower?.AveragePowerW : null,
            maximumTemperature, path, trace.Errors.ToArray());
    }
}
