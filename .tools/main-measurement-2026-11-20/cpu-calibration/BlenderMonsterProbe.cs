using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal sealed record BlenderMonsterEnergySample(int Index, long AttemptStartedTimestamp,
    long LockAcquiredTimestamp, long AttemptCompletedTimestamp, EmiCpuEnergyReading? Reading, string? Error);

internal sealed class BlenderMonsterProbeTrace
{
    public string Kind { get; init; } = GcuMonsterProbeManifest.Kind;
    public int AfterBeginMilliseconds => 5000;
    public int TotalMilliseconds => 20000;
    public int EnergyIntervalMilliseconds => 250;
    public long? LoadStartedTimestamp { get; set; }
    public long? BeginReceivedTimestamp { get; set; }
    public long? StopRequestedTimestamp { get; set; }
    public long? WorkloadExitedTimestamp { get; set; }
    public string? StopReason { get; set; }
    public bool EnergySamplingStarted { get; set; }
    public bool EnergySamplingJoined { get; set; }
    public bool EnergyReaderReleased { get; set; }
    public List<BlenderMonsterEnergySample> EnergySamples { get; } = [];
}

internal sealed class BlenderMonsterProbe : IDisposable
{
    private readonly BlenderMonsterProbeTrace _trace;
    private readonly TimeProvider _time;
    private readonly EmiCpuPowerReader _power;
    private readonly object _state = new(), _energyGate = new();
    private readonly CancellationTokenSource _stop, _samplingStop;
    private readonly CancellationTokenRegistration _cancelled;
    private readonly ITimer _budget;
    private readonly AutoResetEvent _sampleDue = new(false);
    private ITimer? _sampleTimer;
    private Thread? _sampler;
    private long _deadline;
    private string _budgetReason = "total_budget";
    internal CancellationToken Token => _stop.Token;

    internal BlenderMonsterProbe(BlenderOpenDataCaptureTrace trace, TimeProvider time,
        EmiCpuPowerReader power, CancellationToken parent)
    {
        _trace = trace.MonsterProbe ??= new();
        _time = time;
        _power = power;
        _stop = CancellationTokenSource.CreateLinkedTokenSource(parent);
        _samplingStop = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        _cancelled = _stop.Token.Register(() => RecordStop("manual_or_parent"));
        _budget = time.CreateTimer(_ => BudgetExpired(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    internal void LoadStarting()
    {
        Token.ThrowIfCancellationRequested();
        lock (_state)
        {
            _trace.LoadStartedTimestamp = _time.GetTimestamp();
            _deadline = _trace.LoadStartedTimestamp.Value + _time.TimestampFrequency * _trace.TotalMilliseconds / 1000;
            _budget.Change(TimeSpan.FromMilliseconds(_trace.TotalMilliseconds), Timeout.InfiniteTimeSpan);
        }
    }

    internal void BeginReceived(long timestamp)
    {
        lock (_state)
        {
            if (_trace.BeginReceivedTimestamp.HasValue) return;
            _trace.BeginReceivedTimestamp = timestamp;
            long deadline = timestamp + _time.TimestampFrequency * _trace.AfterBeginMilliseconds / 1000;
            if (deadline >= _deadline || _trace.StopReason is not null) return;
            _deadline = deadline;
            _budgetReason = "begin_budget";
            _budget.Change(TimeSpan.FromSeconds(Math.Max(0, _deadline - _time.GetTimestamp()) / (double)_time.TimestampFrequency), Timeout.InfiniteTimeSpan);
        }
    }

    private void BudgetExpired()
    {
        lock (_state)
        {
            if (_trace.StopReason is not null || !_trace.LoadStartedTimestamp.HasValue) return;
            long now = _time.GetTimestamp();
            if (now < _deadline)
            {
                _budget.Change(TimeSpan.FromSeconds((_deadline - now) / (double)_time.TimestampFrequency), Timeout.InfiniteTimeSpan);
                return;
            }
            _trace.StopReason = _budgetReason;
            _trace.StopRequestedTimestamp = now;
        }
        _stop.Cancel();
    }

    private void RecordStop(string reason)
    {
        lock (_state)
        {
            if (_trace.StopReason is not null) return;
            _trace.StopReason = reason;
            _trace.StopRequestedTimestamp = _time.GetTimestamp();
        }
    }

    internal void RequestStop(string reason)
    {
        RecordStop(reason);
        _stop.Cancel();
    }

    internal void WorkloadExited()
    {
        lock (_state)
        {
            _trace.WorkloadExitedTimestamp ??= _time.GetTimestamp();
            RecordStop("process_exit");
        }
        _budget.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _samplingStop.Cancel();
    }

    internal ControlResult BeginWindow(out EmiCpuEnergyReading? reading)
    {
        long attempt = _time.GetTimestamp();
        lock (_energyGate)
        {
            long acquired = _time.GetTimestamp();
            reading = null;
            string? error = null;
            try
            {
                var result = _power.BeginWindow(out reading);
                error = result.Status == ControlStatus.Success ? null : result.Reason ?? "EMI window did not start.";
                return result;
            }
            catch (Exception failure) { error = failure.ToString(); throw; }
            finally { _trace.EnergySamples.Add(new(0, attempt, acquired, _time.GetTimestamp(), reading, error)); }
        }
    }

    internal HardwareResult<EmiCpuEnergyReading> ReadRenderSnapshot()
    {
        lock (_energyGate)
        {
            Token.ThrowIfCancellationRequested();
            return _power.ReadSnapshot();
        }
    }

    internal void StartEnergySampling()
    {
        _sampleTimer = _time.CreateTimer(_ => _sampleDue.Set(), null,
            TimeSpan.FromMilliseconds(_trace.EnergyIntervalMilliseconds), Timeout.InfiniteTimeSpan);
        _sampler = new Thread(() =>
        {
            WaitHandle[] handles = [_samplingStop.Token.WaitHandle, _sampleDue];
            while (WaitHandle.WaitAny(handles) == 1)
            {
                if (_samplingStop.IsCancellationRequested) break;
                long attempt = _time.GetTimestamp();
                string? error = null;
                lock (_energyGate)
                {
                    if (_samplingStop.IsCancellationRequested) break;
                    long acquired = _time.GetTimestamp();
                    EmiCpuEnergyReading? reading = null;
                    try
                    {
                        var sample = _power.ReadSnapshot();
                        if (sample.Status == ControlStatus.Success) reading = sample.Value;
                        else error = sample.Reason ?? "EMI sample failed.";
                    }
                    catch (Exception failure) { error = failure.ToString(); }
                    _trace.EnergySamples.Add(new(_trace.EnergySamples.Count, attempt, acquired,
                        _time.GetTimestamp(), reading, error));
                }
                if (error is not null) { RequestStop("telemetry_error"); break; }
                if (_samplingStop.IsCancellationRequested) break;
                _sampleTimer.Change(TimeSpan.FromMilliseconds(_trace.EnergyIntervalMilliseconds), Timeout.InfiniteTimeSpan);
            }
        }) { IsBackground = true, Name = "Monster probe energy" };
        _sampler.Start();
        _trace.EnergySamplingStarted = true;
    }

    internal void JoinEnergySampling()
    {
        _samplingStop.Cancel();
        if (_sampler is not null)
        {
            _sampler.Join();
            _trace.EnergySamplingJoined = true;
        }
        if (_sampleTimer is not null) _sampleTimer.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    internal HardwareResult<EmiCpuPowerWindow> EndWindow(out EmiCpuEnergyReading? reading)
    {
        lock (_energyGate) return _power.EndWindow(out reading);
    }

    public void Dispose()
    {
        JoinEnergySampling();
        _budget.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _cancelled.Dispose();
        try
        {
            lock (_energyGate) _power.Dispose();
            _trace.EnergyReaderReleased = true;
        }
        finally
        {
            _sampleDue.Dispose();
            _samplingStop.Dispose();
            _stop.Dispose();
        }
    }
}
