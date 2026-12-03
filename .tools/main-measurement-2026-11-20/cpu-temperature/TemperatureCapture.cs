namespace PerformanceTuner.CpuTemperature;

internal sealed class TemperatureTrace
{
    public string Status { get; set; } = "capture_incomplete";
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset EndedUtc { get; set; }
    public int IntervalMs => 500;
    public int DurationBudgetMs => 30000;
    public int MaximumSamples => 60;
    public string TimingNote => "Times bound software acquisition, not internal sensor conversion. Native calls have no enforced hard deadline.";
    public bool SensorFreshnessVerified => false;
    public bool CpuShortLoadReady => false;
    public bool Cancelled { get; set; }
    public HostIdentity? Host { get; set; }
    public DtsOpenResult? Open { get; set; }
    public List<DtsReadResult> Samples { get; } = [];
    public DtsCloseResult? Close { get; set; }
    public List<string> Errors { get; } = [];
    public double? SamplingElapsedMs { get; set; }
}

internal static class TemperatureCapture
{
    public static void Run(TemperatureTrace trace, DtsReader reader, TimeProvider time,
        Action<TimeSpan, CancellationToken> wait, CancellationToken token)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            trace.Open = reader.Open();
            if (!trace.Open.Ok)
            {
                trace.Errors.Add(trace.Open.Error!);
                return;
            }
            long started = time.GetTimestamp();
            for (int index = 0; index < trace.MaximumSamples; index++)
            {
                token.ThrowIfCancellationRequested();
                long before = time.GetTimestamp();
                if (time.GetElapsedTime(started, before).TotalMilliseconds >= trace.DurationBudgetMs) break;
                var sample = reader.Read();
                trace.Samples.Add(sample);
                if (!sample.Ok)
                {
                    trace.Errors.Add(sample.Error!);
                    break;
                }
                long after = time.GetTimestamp();
                double delay = Math.Min(trace.IntervalMs - time.GetElapsedTime(before, after).TotalMilliseconds,
                    trace.DurationBudgetMs - time.GetElapsedTime(started, after).TotalMilliseconds);
                if (delay > 0 && index + 1 < trace.MaximumSamples)
                    wait(TimeSpan.FromMilliseconds(delay), token);
            }
            trace.SamplingElapsedMs = time.GetElapsedTime(started).TotalMilliseconds;
            token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            trace.Cancelled = true;
            trace.Errors.Add("capture_cancelled");
        }
        finally
        {
            trace.Close = reader.Close();
            if (!trace.Close.Ok) trace.Errors.Add("close_failed");
        }
        if (trace.Samples.Count > 0 && trace.Errors.Count == 0)
            trace.Status = "capture_completed";
    }
}
