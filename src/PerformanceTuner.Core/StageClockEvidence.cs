using System.Text.Json.Serialization;

namespace PerformanceTuner.Core;

public sealed record GpuClockWindow(long StartTimestamp, long EndTimestamp, long TimestampFrequency, string AdapterLuid);

public sealed record GpuClockWindowEvidence(Guid RunId = default, Guid CaptureId = default, string? WorkloadVersion = null, string? AdapterLuid = null,
    long WindowStartTimestamp = 0, long WindowEndTimestamp = 0, long TimestampFrequency = 0, string? ClockSource = null,
    string? IntervalSemantics = null, bool UpdateSemanticsVerified = false, string? VerificationEvidence = null,
    long MaximumSampleInterval = 0, IReadOnlyList<GpuClockSample>? Samples = null)
{
    public double? CalculateAverageClockMHz(Guid runId, Guid captureId, string? workloadVersion, GpuClockWindow window)
    {
        if (RunId == Guid.Empty || CaptureId == Guid.Empty || RunId != runId || CaptureId != captureId
            || string.IsNullOrWhiteSpace(WorkloadVersion) || WorkloadVersion != workloadVersion
            || string.IsNullOrWhiteSpace(AdapterLuid) || AdapterLuid != window.AdapterLuid
            || WindowStartTimestamp != window.StartTimestamp || WindowEndTimestamp != window.EndTimestamp
            || TimestampFrequency <= 0 || TimestampFrequency != window.TimestampFrequency
            || string.IsNullOrWhiteSpace(ClockSource) || IntervalSemantics != "left-held-interval-v1"
            || !UpdateSemanticsVerified || string.IsNullOrWhiteSpace(VerificationEvidence) || Samples is null)
            return null;
        return ActualClockAggregation.CalculateGpuAverageClockMHz(Samples, WindowStartTimestamp, WindowEndTimestamp, MaximumSampleInterval);
    }
}

public sealed record CpuClockPowerWindow(long StartTimestamp, long EndTimestamp, long TimestampFrequency,
    ulong StartEnergyPwh, ulong EndEnergyPwh, ulong StartDeviceTime100Ns, ulong EndDeviceTime100Ns)
{
    [JsonIgnore]
    public double? AveragePowerW
    {
        get
        {
            if (StartTimestamp >= EndTimestamp || TimestampFrequency <= 0 || EndEnergyPwh <= StartEnergyPwh
                || EndDeviceTime100Ns <= StartDeviceTime100Ns) return null;
            double seconds = (double)((decimal)EndTimestamp - StartTimestamp) / TimestampFrequency;
            double deviceSeconds = (EndDeviceTime100Ns - StartDeviceTime100Ns) * 1e-7;
            if (Math.Abs(seconds - deviceSeconds) > 1e-7) return null;
            double power = (EndEnergyPwh - StartEnergyPwh) * 3.6e-9 / deviceSeconds;
            return double.IsFinite(power) && power > 0 ? power : null;
        }
    }
}

public sealed record CpuClockWindowEvidence(BlenderScoreCall Call, BlenderScoreInterval Window,
    string CounterSource, string CounterSemantics, bool UpdateSemanticsVerified, string VerificationEvidence,
    string ReferenceClockSource, double TscFrequencyMHz, IReadOnlyList<int> WorkloadProcessorIds,
    IReadOnlyList<CpuClockCounterWindow> ProcessorWindows, CpuClockPowerWindow PowerWindow)
{
    public double? CalculateAverageClockMHz(BlenderSceneScoreTiming? timing)
    {
        if (Call is null || Window is null || timing?.Call != Call || timing.Interval != Window || !string.IsNullOrEmpty(timing.Issue)
            || string.IsNullOrWhiteSpace(CounterSource) || CounterSemantics != "latched-common-window-v1"
            || !UpdateSemanticsVerified || string.IsNullOrWhiteSpace(VerificationEvidence) || ReferenceClockSource != "tsc"
            || WorkloadProcessorIds is null || ProcessorWindows is null || PowerWindow is null || PowerWindow.AveragePowerW is null
            || Window.QpcFrequency <= 0 || PowerWindow.TimestampFrequency != Window.QpcFrequency
            || PowerWindow.StartTimestamp != Window.StartQpc || PowerWindow.EndTimestamp != Window.EndQpc)
            return null;
        return ActualClockAggregation.CalculateCpuAverageClockMHz(WorkloadProcessorIds, ProcessorWindows,
            Window.StartQpc, Window.EndQpc, TscFrequencyMHz);
    }
}
