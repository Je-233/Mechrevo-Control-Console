namespace PerformanceTuner.Core;

public sealed record CpuEnergySample(long Sequence, ulong? EnergyPwh, ulong? DeviceTime100Ns,
    long ReadStartedTimestamp, long ReadCompletedTimestamp, string? Error);

public sealed class CpuFullEnergyTrace
{
    public int SchemaVersion { get; init; } = 1;
    public Guid RunId { get; init; }
    public Guid CaptureId { get; init; }
    public string Phase { get; init; } = "";
    public int Index { get; init; }
    public string SourceId { get; init; } = "";
    public long TimestampFrequency { get; init; }
    public int TargetIntervalMilliseconds { get; init; }
    [System.Text.Json.Serialization.JsonObjectCreationHandling(System.Text.Json.Serialization.JsonObjectCreationHandling.Populate)]
    public List<CpuEnergySample> Samples { get; } = [];
    public long? SamplingStartedTimestamp { get; set; }
    public long? SamplingStoppedTimestamp { get; set; }
    public bool? SamplingJoined { get; set; }
    public string? Issue { get; set; }
}

public sealed record CpuEnergyMappedInterval(long StartSequence, long EndSequence, long StartQpc, long EndQpc);

public sealed record CpuScoreEnergyEvidence(BlenderScoreCall Call, BlenderScoreInterval ScoreWindow,
    string Status, string? Issue, int CandidateIntervalCount, int AcceptedIntervalCount,
    double? EnergyJ, double? DeviceSeconds, double? CoveredHostSeconds, double? HostEnvelopeSeconds,
    double? GapSeconds, double? CoverageRatio, double? AveragePackagePowerW, string? SemanticsEvidenceId);

public static class CpuScoreEnergyProjection
{
    private static IReadOnlyList<CpuEnergyMappedInterval> SelectByReadEnvelope(CpuFullEnergyTrace trace,
        BlenderScoreInterval score)
    {
        ArgumentNullException.ThrowIfNull(trace);
        var samples = trace.Samples;
        var selected = new List<CpuEnergyMappedInterval>();
        for (int index = 1; index < samples.Count; index++)
        {
            var start = samples[index - 1];
            var end = samples[index];
            if (start.Sequence + 1 != end.Sequence || start.Error is not null || end.Error is not null
                || start.EnergyPwh is null || end.EnergyPwh is null
                || start.DeviceTime100Ns is null || end.DeviceTime100Ns is null
                || end.EnergyPwh <= start.EnergyPwh || end.DeviceTime100Ns <= start.DeviceTime100Ns
                || start.ReadStartedTimestamp < score.StartQpc || end.ReadCompletedTimestamp > score.EndQpc
                || start.ReadStartedTimestamp >= end.ReadCompletedTimestamp)
                continue;
            selected.Add(new(start.Sequence, end.Sequence, start.ReadStartedTimestamp, end.ReadCompletedTimestamp));
        }
        return selected;
    }

    public static CpuScoreEnergyEvidence? Calculate(CpuFullEnergyTrace trace, BlenderScoreCall expectedCall,
        BlenderSceneScoreTiming? timing, IReadOnlyList<CpuEnergyMappedInterval>? mappedIntervals,
        string? semanticsEvidenceId)
    {
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentNullException.ThrowIfNull(expectedCall);
        if (timing?.Call is null || timing.Interval is null || !timing.Call.Equals(expectedCall)
            || timing.Call.RunId != trace.RunId || timing.Call.CaptureId != trace.CaptureId
            || !timing.Call.Phase.Equals(trace.Phase, StringComparison.Ordinal)
            || timing.Call.Index != trace.Index || timing.Interval.QpcFrequency != trace.TimestampFrequency
            || trace.TimestampFrequency <= 0 || timing.Interval.StartQpc < 0
            || timing.Interval.StartQpc >= timing.Interval.EndQpc
            || !double.IsFinite(timing.Interval.StartSeconds) || !double.IsFinite(timing.Interval.EndSeconds)
            || timing.Interval.StartSeconds != (double)timing.Interval.StartQpc / timing.Interval.QpcFrequency
            || timing.Interval.EndSeconds != (double)timing.Interval.EndQpc / timing.Interval.QpcFrequency)
            return null;

        var call = timing.Call;
        var score = timing.Interval;
        for (int index = 0; index < trace.Samples.Count; index++)
        {
            var sample = trace.Samples[index];
            if (sample is null || sample.Sequence <= 0 || sample.ReadStartedTimestamp < 0
                || sample.ReadCompletedTimestamp < sample.ReadStartedTimestamp
                || index > 0 && (sample.Sequence <= trace.Samples[index - 1].Sequence
                    || sample.ReadStartedTimestamp < trace.Samples[index - 1].ReadCompletedTimestamp)
                || (sample.Error is null ? sample.EnergyPwh is null || sample.DeviceTime100Ns is null
                    : sample.EnergyPwh is not null || sample.DeviceTime100Ns is not null))
                return Invalid(call, score, 0, "invalid_energy_samples");
        }
        int candidateCount = SelectByReadEnvelope(trace, score).Count;
        if (string.IsNullOrWhiteSpace(semanticsEvidenceId) || mappedIntervals is null)
            return new(call, score, "unknown_semantics", "EMI update/cache/device-time mapping semantics are unverified.",
                candidateCount, 0, null, null, null, null, null, null, null, null);
        var samples = trace.Samples.ToDictionary(sample => sample.Sequence);
        var accepted = new List<(CpuEnergyMappedInterval Map, CpuEnergySample Start, CpuEnergySample End)>();
        foreach (var map in mappedIntervals ?? [])
        {
            if (map.StartSequence + 1 != map.EndSequence || map.StartQpc >= map.EndQpc
                || map.StartQpc < score.StartQpc || map.EndQpc > score.EndQpc
                || !samples.TryGetValue(map.StartSequence, out var start)
                || !samples.TryGetValue(map.EndSequence, out var end)
                || start.Error is not null || end.Error is not null
                || start.EnergyPwh is null || end.EnergyPwh is null
                || start.DeviceTime100Ns is null || end.DeviceTime100Ns is null
                || start.ReadStartedTimestamp > start.ReadCompletedTimestamp
                || end.ReadStartedTimestamp > end.ReadCompletedTimestamp
                || start.ReadCompletedTimestamp > end.ReadStartedTimestamp
                || start.ReadStartedTimestamp < score.StartQpc || end.ReadCompletedTimestamp > score.EndQpc
                || end.EnergyPwh <= start.EnergyPwh || end.DeviceTime100Ns <= start.DeviceTime100Ns)
                return Invalid(call, score, candidateCount, "energy interval is outside the score window or is not monotonic.");
            accepted.Add((map, start, end));
        }

        for (int index = 1; index < accepted.Count; index++)
            if (accepted[index - 1].Map.EndQpc > accepted[index].Map.StartQpc
                || accepted[index - 1].Map.EndSequence > accepted[index].Map.StartSequence)
                return Invalid(call, score, candidateCount, "energy intervals overlap.");
        if (accepted.Count == 0)
            return new(call, score, "no_coverage", "No valid energy interval covers the score window.",
                candidateCount, 0, null, null, 0, 0, (score.EndQpc - score.StartQpc) / (double)score.QpcFrequency,
                0, null, semanticsEvidenceId);

        double energyJ = accepted.Sum(item => (item.End.EnergyPwh!.Value - item.Start.EnergyPwh!.Value) * 3.6e-9);
        double deviceSeconds = accepted.Sum(item => (item.End.DeviceTime100Ns!.Value - item.Start.DeviceTime100Ns!.Value) * 1e-7);
        double coveredSeconds = accepted.Sum(item => (item.Map.EndQpc - item.Map.StartQpc) / (double)score.QpcFrequency);
        double envelopeSeconds = (accepted[^1].Map.EndQpc - accepted[0].Map.StartQpc) / (double)score.QpcFrequency;
        double scoreSeconds = (score.EndQpc - score.StartQpc) / (double)score.QpcFrequency;
        double gapSeconds = Math.Max(0, scoreSeconds - coveredSeconds);
        double coverage = Math.Clamp(coveredSeconds / scoreSeconds, 0, 1);
        return new(call, score, coverage >= 1 ? "covered" : "partial", null, candidateCount, accepted.Count,
            energyJ, deviceSeconds, coveredSeconds, envelopeSeconds, gapSeconds, coverage,
            deviceSeconds > 0 ? energyJ / deviceSeconds : null, semanticsEvidenceId);
    }

    private static CpuScoreEnergyEvidence Invalid(BlenderScoreCall call, BlenderScoreInterval score,
        int candidateCount, string reason) => new(call, score, "invalid", reason, candidateCount, 0,
        null, null, null, null, null, null, null, null);
}
