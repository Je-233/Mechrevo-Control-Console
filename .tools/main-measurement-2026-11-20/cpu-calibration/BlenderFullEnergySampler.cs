using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal sealed class BlenderFullEnergySampler : IDisposable
{
    private readonly EmiCpuPowerReader _power;
    private readonly TimeProvider _time;
    private readonly CpuFullEnergyTrace _trace;
    private readonly object _readGate = new();
    private CancellationTokenSource? _stop;
    private Task? _sampling;
    private bool _disposed;

    public BlenderFullEnergySampler(EmiCpuPowerReader power, TimeProvider time, CpuFullEnergyTrace trace)
    {
        _power = power ?? throw new ArgumentNullException(nameof(power));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        _trace = trace ?? throw new ArgumentNullException(nameof(trace));
        if (trace.TimestampFrequency <= 0) throw new ArgumentOutOfRangeException(nameof(trace));
        if (trace.TargetIntervalMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(trace));
    }

    public void Start(CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_sampling is not null) throw new InvalidOperationException("Energy sampling has already started.");
        _stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        _trace.SamplingStartedTimestamp = _time.GetTimestamp();
        var stop = _stop.Token;
        _sampling = Task.Run(() => SampleLoopAsync(stop), CancellationToken.None);
    }

    public HardwareResult<EmiCpuEnergyReading> ReadSnapshot()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_readGate) return _power.ReadSnapshot();
    }

    public ControlResult BeginWindow(out EmiCpuEnergyReading? reading)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_readGate) return _power.BeginWindow(out reading);
    }

    public ControlResult BeginWindow() => BeginWindow(out _);

    public HardwareResult<EmiCpuPowerWindow> EndWindow(out EmiCpuEnergyReading? reading)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_readGate) return _power.EndWindow(out reading);
    }

    public HardwareResult<EmiCpuPowerWindow> EndWindow() => EndWindow(out _);

    public void StopAndDrain()
    {
        if (_sampling is null) return;
        _stop!.Cancel();
        try
        {
            _sampling.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
        catch (Exception error)
        {
            _trace.Issue ??= "sampling_failed:" + error.GetType().Name;
        }
        finally
        {
            _trace.SamplingStoppedTimestamp = _time.GetTimestamp();
            _trace.SamplingJoined = true;
            _sampling = null;
            _stop.Dispose();
            _stop = null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        StopAndDrain();
        _disposed = true;
    }

    private async Task SampleLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(_trace.TargetIntervalMilliseconds));
        while (true)
        {
            token.ThrowIfCancellationRequested();
            lock (_readGate)
            {
                token.ThrowIfCancellationRequested();
                long started = _time.GetTimestamp();
                try
                {
                    var result = _power.ReadSnapshot();
                    long ended = _time.GetTimestamp();
                    long sequence = _trace.Samples.Count + 1L;
                    if (result.Status == ControlStatus.Success)
                    {
                        var value = result.Value;
                        _trace.Samples.Add(new(sequence, value.EnergyPwh, value.DeviceTime100Ns,
                            value.ReadStartedTimestamp, value.ReadCompletedTimestamp, null));
                    }
                    else _trace.Samples.Add(new(sequence, null, null, started, ended, "emi_read_failed"));
                }
                catch (Exception error)
                {
                    _trace.Samples.Add(new(_trace.Samples.Count + 1L, null, null, started,
                        _time.GetTimestamp(), "emi_read_exception:" + error.GetType().Name));
                }
            }
            if (!await timer.WaitForNextTickAsync(token).ConfigureAwait(false)) return;
        }
    }

}
