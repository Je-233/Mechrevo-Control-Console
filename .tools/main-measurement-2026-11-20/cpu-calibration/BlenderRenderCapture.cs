using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal sealed record BlenderRenderSample(EmiCpuEnergyReading? Energy, string? EnergyError,
    BlenderRawCounterSnapshot Counters);

internal sealed class BlenderRenderWindow
{
    public BlenderScoreCall? Call { get; init; }
    public string Scope => "render-call-with-synchronization";
    public string PowerScope => "energy-snapshots-bracketing-render-call";
    public double? ActualAverageClockMHz => null;
    public string? Scene { get; set; }
    public required string SceneCacheKey { get; init; }
    public required string ScenePath { get; init; }
    public int ProcessId { get; init; }
    public long TimestampFrequency { get; init; }
    public long BeginReceivedTimestamp { get; init; }
    public long? EndReceivedTimestamp { get; set; }
    public long? StartedTimestamp { get; set; }
    public long? EndedTimestamp { get; set; }
    public bool? RenderSucceeded { get; set; }
    public BlenderRenderSample? Start { get; set; }
    public BlenderRenderSample? End { get; set; }
    public double? AveragePackagePowerW { get; set; }
    public string Status { get; set; } = "incomplete";
    public string? Error { get; set; }
}

internal sealed class BlenderRenderCaptureTrace
{
    public string Scope => "render-call-with-synchronization";
    public string Validation => "offline-wiring-only";
    public required BlenderRuntime Launcher { get; init; }
    public required BlenderScriptIdentity Script { get; init; }
    public BlenderRawCounterTrace? Counters { get; set; }
}

internal sealed class BlenderRenderCapture(BlenderRenderAssets assets, BlenderRawCounterReader counters, TimeProvider time)
{
    internal IReadOnlyDictionary<string,string> SceneLabels => assets.SceneLabels;
    public BlenderRenderCaptureTrace Trace { get; } = new() { Launcher = assets.Launcher, Script = assets.Script };
    public void Open()
    {
        Trace.Counters = counters.Open();
        if (!Trace.Counters.Ok) throw new InvalidOperationException("Raw CPU counter open failed: " + string.Join("; ", Trace.Counters.Errors));
    }
    public bool Close()
    {
        Trace.Counters ??= counters.Trace;
        return counters.Close().Ok;
    }
    public BlenderRenderPipe StartSuite(EmiCpuPowerReader power, IReadOnlyList<BlenderSceneIdentity> scenes,
        List<BlenderRenderWindow> windows, CancellationToken token, (Guid RunId, Guid CaptureId, string Phase, int Index)? identity,
        BlenderMonsterProbe? probe = null, BlenderFullEnergySampler? fullEnergySampler = null)
        => new(probe is null ? scenes : [scenes.Single(scene => assets.SceneLabels[scene.CacheKey] == "monster")], windows, time, start =>
        {
            // Keep the first counter sweep before the call, and the second sweep after it.
            BlenderRawCounterSnapshot? first = start ? counters.ReadSnapshot() : null;
            var energy = probe is not null ? probe.ReadRenderSnapshot()
                : fullEnergySampler is not null ? fullEnergySampler.ReadSnapshot() : power.ReadSnapshot();
            var raw = first ?? counters.ReadSnapshot();
            return new(energy.Status == ControlStatus.Success ? energy.Value : null, energy.Reason, raw);
        }, token, identity, assets.SceneLabels, probe is null ? null : probe.BeginReceived);
}

internal sealed class BlenderRenderPipe : IDisposable
{
    private readonly NamedPipeServerStream _pipe;
    private readonly CancellationTokenSource _stop;
    private readonly TaskCompletionSource<IBlenderBenchmarkSession> _session = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public string Name { get; }
    public Task Completion { get; }
    public string? Error => Completion.Exception?.GetBaseException().ToString();

    internal BlenderRenderPipe(IReadOnlyList<BlenderSceneIdentity> scenes, List<BlenderRenderWindow> windows,
        TimeProvider time, Func<bool, BlenderRenderSample> sample, CancellationToken token,
        (Guid RunId, Guid CaptureId, string Phase, int Index)? identity = null, IReadOnlyDictionary<string,string>? sceneLabels = null,
        Action<long>? beginReceived = null)
    {
        string prefix = identity is { } suite ? $"{suite.RunId:D}.{suite.CaptureId:D}.{suite.Phase}.{suite.Index}." : "";
        Name = $"PerformanceTuner.Render.{prefix}{Guid.NewGuid():N}";
        _stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        _pipe = new(Name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        Completion = Task.Run(async () =>
        {
            var remaining = scenes.ToDictionary(scene => Path.GetFullPath(scene.EntryPoint), StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < scenes.Count; index++)
            {
                await _pipe.WaitForConnectionAsync(_stop.Token).ConfigureAwait(false);
                if (!GetNamedPipeClientProcessId(_pipe.SafePipeHandle, out uint pid) || pid > int.MaxValue)
                    throw new IOException("Cannot bind render pipe to its client process.");
                var session = await _session.Task.WaitAsync(_stop.Token).ConfigureAwait(false);
                if (!session.ContainsProcess((int)pid)) throw new InvalidDataException("Render pipe client is outside the current workload Job.");
                var begin = BlenderRenderProtocol.Parse(await ReadLineAsync(_pipe, _stop.Token).ConfigureAwait(false),
                    "begin", (int)pid, time.TimestampFrequency, remaining.Keys.ToArray());
                var scene = remaining[begin.ScenePath];
                var window = new BlenderRenderWindow
                {
                    Scene = sceneLabels?[scene.CacheKey],
                    Call = identity is { } id ? new(id.RunId, id.CaptureId, id.Phase, id.Index, Name, scene.CacheKey.ToLowerInvariant(), (int)pid) : null,
                    SceneCacheKey = scene.CacheKey, ScenePath = begin.ScenePath, ProcessId = (int)pid,
                    TimestampFrequency = time.TimestampFrequency, BeginReceivedTimestamp = time.GetTimestamp()
                };
                windows.Add(window);
                beginReceived?.Invoke(window.BeginReceivedTimestamp);
                try
                {
                    await CompleteWindowAsync(_pipe, window, time, sample, _stop.Token).ConfigureAwait(false);
                }
                catch (Exception error)
                {
                    window.Error = error.ToString();
                    throw;
                }
                remaining.Remove(begin.ScenePath);
                _pipe.Disconnect();
            }
        }, CancellationToken.None);
    }

    internal void Attach(IBlenderBenchmarkSession session) => _session.SetResult(session);

    internal static async Task CompleteWindowAsync(Stream stream, BlenderRenderWindow window, TimeProvider time,
        Func<bool, BlenderRenderSample> sample, CancellationToken token)
    {
        BlenderRenderSample ReadSide(bool start)
        {
            var value = sample(start);
            return value with { Counters = value.Counters with { Call = window.Call } };
        }
        window.Start = ReadSide(true);
        RequireSample(window.Start);
        await AckAsync(stream, token).ConfigureAwait(false);
        var end = BlenderRenderProtocol.Parse(await ReadLineAsync(stream, token).ConfigureAwait(false),
            "end", window.ProcessId, window.TimestampFrequency, [window.ScenePath]);
        window.EndReceivedTimestamp = time.GetTimestamp();
        window.StartedTimestamp = end.StartedTimestamp;
        window.EndedTimestamp = end.EndedTimestamp;
        window.RenderSucceeded = end.Succeeded;
        window.End = ReadSide(false);
        RequireSample(window.End);
        var startEnergy = window.Start.Energy!.Value;
        var endEnergy = window.End.Energy!.Value;
        if (end.Succeeded != true || window.Start.Counters.EndedTimestamp > startEnergy.ReadStartedTimestamp
            || startEnergy.ReadCompletedTimestamp > end.StartedTimestamp
            || end.EndedTimestamp > window.EndReceivedTimestamp || window.EndReceivedTimestamp > endEnergy.ReadStartedTimestamp
            || endEnergy.ReadCompletedTimestamp > window.End.Counters.StartedTimestamp
            || startEnergy.ReadStartedTimestamp > startEnergy.ReadCompletedTimestamp
            || endEnergy.ReadStartedTimestamp > endEnergy.ReadCompletedTimestamp
            || window.Start.Counters.TimestampFrequency != window.TimestampFrequency
            || window.End.Counters.TimestampFrequency != window.TimestampFrequency)
            throw new InvalidDataException("Render failed or sample boundaries do not bracket the actual call.");
        if (endEnergy.EnergyPwh <= startEnergy.EnergyPwh || endEnergy.DeviceTime100Ns <= startEnergy.DeviceTime100Ns)
            throw new InvalidDataException("Render energy or device time did not increase.");
        window.AveragePackagePowerW = (endEnergy.EnergyPwh - startEnergy.EnergyPwh) * 0.036
            / (endEnergy.DeviceTime100Ns - startEnergy.DeviceTime100Ns);
        await AckAsync(stream, token).ConfigureAwait(false);
        window.Status = "complete";
    }

    private static void RequireSample(BlenderRenderSample sample)
    {
        if (sample.Energy is null || sample.EnergyError is not null || !sample.Counters.Ok)
            throw new InvalidDataException("Render telemetry sample failed: " + sample.EnergyError + "; " + string.Join("; ", sample.Counters.Errors));
    }
    private static async Task AckAsync(Stream stream, CancellationToken token)
    {
        await stream.WriteAsync("{\"ok\":true}\n"u8.ToArray(), token).ConfigureAwait(false);
        await stream.FlushAsync(token).ConfigureAwait(false);
    }
    internal static async Task<string> ReadLineAsync(Stream stream, CancellationToken token)
    {
        byte[] bytes = new byte[4096];
        for (int length = 0; length < bytes.Length; length++)
        {
            if (await stream.ReadAsync(bytes.AsMemory(length, 1), token).ConfigureAwait(false) != 1)
                throw new EndOfStreamException("Render pipe ended before a complete marker.");
            if (bytes[length] == (byte)'\n') return new UTF8Encoding(false, true).GetString(bytes, 0, length);
        }
        throw new InvalidDataException("Render marker exceeds 4096 bytes.");
    }
    public void Dispose()
    {
        _stop.Cancel();
        try { Completion.GetAwaiter().GetResult(); }
        catch (Exception) { /* Completion is checked by the suite; disposal still releases the pipe. */ }
        _pipe.Dispose();
        _stop.Dispose();
    }
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeClientProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, out uint pid);
}
