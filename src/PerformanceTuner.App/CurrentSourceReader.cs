using PerformanceTuner.Core;

namespace PerformanceTuner.App;

internal static class CurrentSourceReader
{
    internal static async Task<HardwareResult<TrustedSource>> ReadAsync(
        Func<CancellationToken, (string? Machine, string? Cpu, string? Gpu, string? Detail)> readModels,
        IHardwareSession hardware, IBenchmarkRunner runner, string cpuStageVersion, CancellationToken token)
    {
        var models = await Task.Run(() => readModels(token), token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var hw = await hardware.GetCapabilitiesAsync(token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var workload = await runner.GetAvailabilityAsync(token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var capabilities = hw.Status == ControlStatus.Success && string.IsNullOrWhiteSpace(hw.Reason) ? hw.Value : null;
        var versions = workload.Status == ControlStatus.Success && string.IsNullOrWhiteSpace(workload.Reason) ? workload.Value : null;
        var identity = new ReportIdentity(models.Machine, models.Cpu, models.Gpu, capabilities?.Identity?.OfficialDriverVersion,
            capabilities?.Revision, versions?.Cpu, versions?.Gpu);
        var problem = RecommendationEligibility.SourceProblem(capabilities?.Identity ?? identity, identity, versions, capabilities?.Revision);
        if (problem is null && capabilities is not null && capabilities.Versions != versions)
            problem = RecommendationEligibility.SourceProblem(identity, identity, capabilities.Versions, capabilities.Revision);
        if (problem is not null || models.Detail is not null)
        {
            var reason = string.Join(" ", new[] { problem, models.Detail }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (versions?.Cpu is null)
                reason += $" 已知 Blender 阶段版本：{cpuStageVersion}；正式运行器尚未确认 CPU 负载版本。";
            return new(ControlStatus.Unavailable, Reason: reason);
        }
        return new(ControlStatus.Success, new(identity, versions!, capabilities!.Revision!));
    }
}
