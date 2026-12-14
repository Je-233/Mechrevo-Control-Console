using System.Diagnostics;
using System.Text;
using System.Text.Json;
using PerformanceTuner.App;

using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
void Emit(object row)
{
    output.WriteLine(JsonSerializer.Serialize(row, options));
}

const int periodMs = 1000, probeSeconds = 5, watchSeconds = 2100;
if (args is [] or ["--describe"])
{
    Emit(new { schema = 1, periodMs, probeSeconds, watchSeconds, counters = ProcessorCounters.Names,
        scope = ProcessorCounters.Prefix, energy = "emi-v2/RAPL_Package0_PKG", hardwareOpened = false });
    return 0;
}

if (args is not ["--read-only", "probe" or "watch", var session, var digest]
    || !Guid.TryParseExact(session, "D", out var id) || id == Guid.Empty
    || digest.Length != 64 || !digest.All(Uri.IsHexDigit) || !Console.IsOutputRedirected
    || !Console.IsInputRedirected || !OperatingSystem.IsWindows() || !Environment.Is64BitProcess)
{
    Console.Error.WriteLine("请使用独立诊断入口。默认只显示说明。");
    return 2;
}

var limits = args[1] == "probe" ? probeSeconds : watchSeconds;
var counters = new ProcessorCounters();
int count = 0;
string reason = "budget";
using (counters)
{
    counters.Open();
    var opened = EmiCpuPowerReader.Open();
    using var meter = opened.Value;
    long frequency = Stopwatch.Frequency;
    Emit(new { type = "header", schema = 1, session, digest, mode = args[1], frequency, periodMs,
        counters.OpenErrors, energyOpenError = opened.Reason, startUtc = DateTimeOffset.UtcNow });
    var stop = args[1] == "watch" ? Task.Run(Console.ReadLine) : null;
    long deadline = Stopwatch.GetTimestamp() + limits * frequency;
    do
    {
        long start = Stopwatch.GetTimestamp();
        var utc = DateTimeOffset.UtcNow;
        var pdh = counters.Collect(count == 0);
        var sample = meter?.ReadSnapshot();
        long end = Stopwatch.GetTimestamp();
        EmiCpuEnergyReading? energy = sample?.Status == PerformanceTuner.Core.ControlStatus.Success
            ? sample.Value : null;
        Emit(new { type = "sample", index = count++, start, end, utc, pdh, energy, energyError = sample?.Reason });
        if (args[1] == "probe" && count == probeSeconds + 1) { reason = "probe_complete"; break; }
        if (stop != null && end >= deadline) break;
        var delay = Stopwatch.GetElapsedTime(Stopwatch.GetTimestamp(), start + frequency);
        if (delay < TimeSpan.Zero) delay = TimeSpan.Zero;
        if (stop == null) Thread.Sleep(delay);
        else if (stop.Wait(delay))
        {
            reason = stop.Result == "stop" ? "stopped" : "input_closed";
            break;
        }
    } while (count <= limits);
}
Emit(new { type = "end", session, count, reason, counters.CloseStatus, endUtc = DateTimeOffset.UtcNow });
return counters.CloseStatus == 0 && reason is "stopped" or "probe_complete" ? 0 : 1;
