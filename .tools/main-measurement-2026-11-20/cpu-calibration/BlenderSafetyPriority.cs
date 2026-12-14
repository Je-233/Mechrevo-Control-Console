using PerformanceTuner.Core;

namespace PerformanceTuner.CpuCalibration;

internal sealed class BlenderSafetyPriority
{
    internal static bool AppliesTo(BlenderCpuStageContext? stage)
    {
#if GCU_PRIORITY_CONTROL
        return false;
#else
        if (stage is not { Mode: OperatingMode.Gaming, DiagnosticSource: not null, FullIdentity: { } identity })
            return false;
        return stage.RequestedPowerLimitW switch
        {
            60 => identity == GcuFullCpuContract.ForPower(60),
#if !GCU_PRIORITY_60
            75 => identity == GcuFullCpuContract.ForPower(75),
#endif
            _ => false
        };
#endif
    }

    public ThreadPriority? Original { get; private set; }
    public ThreadPriority Requested => ThreadPriority.Highest;
    public ThreadPriority? Applied { get; private set; }
    public ThreadPriority? Restored { get; private set; }
    public string? ApplyError { get; private set; }
    public string? RestoreError { get; private set; }

    internal Action<ThreadPriority> SetPriority { get; set; } = static value => Thread.CurrentThread.Priority = value;

    internal void Raise()
    {
        try
        {
            Original = Thread.CurrentThread.Priority;
            SetPriority(Requested);
            Applied = Thread.CurrentThread.Priority;
            if (Applied != Requested) throw new InvalidOperationException("温控线程优先级未达到请求值。");
        }
        catch (Exception error)
        {
            ApplyError = error.ToString();
            throw;
        }
    }

    internal void Restore(List<string> errors)
    {
        if (Original is not { } original) return;
        try
        {
            SetPriority(original);
            Restored = Thread.CurrentThread.Priority;
            if (Restored != original) throw new InvalidOperationException("温控线程优先级未恢复到原值。");
        }
        catch (Exception error)
        {
            // Keep the original cancellation or safety fault if unwinding failed too.
            RestoreError = error.ToString();
            errors.Add($"温控线程优先级恢复失败，{RestoreError}");
        }
    }
}
