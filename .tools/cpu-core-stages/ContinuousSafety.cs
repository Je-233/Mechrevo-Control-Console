using System;
using System.IO;

namespace CpuCoreStages;

internal sealed class ContinuousSafety(long frequency)
{
    private readonly long maximumIntervalTicks = frequency > 0
        ? frequency / 10
        : throw new InvalidDataException("QPC frequency must be positive.");
    private readonly Int128 sustainedLimitTicks = (Int128)frequency * 10;
    private TemperatureObservation? previous;
    private long? highTemperatureStartQpc;
    private bool stopped;

    public void Observe(TemperatureObservation sample, bool onAc)
    {
        if (stopped)
            throw new InvalidDataException("Continuous temperature monitoring has stopped.");
        if (!onAc)
            throw Stop("AC power was lost during temperature monitoring.");
        if (sample is null || sample.TemperatureC < 0)
            throw Stop("The temperature reading is missing or invalid.");
        if (sample.Qpc < 0 || sample.DecisionQpc < sample.Qpc ||
            previous is not null && (sample.Qpc <= previous.Qpc || sample.Qpc < previous.DecisionQpc))
            throw Stop("Temperature readings are out of order or overlap.");

        long intervalStart = previous?.Qpc ?? sample.Qpc;
        if (sample.DecisionQpc - intervalStart > maximumIntervalTicks)
            throw Stop("A temperature check exceeded 100 ms.");
        if (previous is null && sample.TemperatureC > 80)
            throw Stop("Starting temperature exceeded 80 C.");
        if (sample.TemperatureC >= 95)
            throw Stop("Temperature reached the 95 C stop threshold.");

        if (sample.TemperatureC >= 90)
        {
            highTemperatureStartQpc ??= sample.Qpc;
            if (sample.Qpc - highTemperatureStartQpc.Value >= sustainedLimitTicks)
                throw Stop("Temperature remained at or above 90 C for 10 seconds.");
        }
        else
        {
            highTemperatureStartQpc = null;
        }

        previous = sample;
    }

    public void CoverThrough(long endQpc)
    {
        if (stopped)
            throw new InvalidDataException("Continuous temperature monitoring has stopped.");
        if (previous is null || endQpc < previous.DecisionQpc || endQpc - previous.Qpc > maximumIntervalTicks)
            throw Stop("The last temperature reading does not cover the requested end time.");
    }

    private InvalidDataException Stop(string message)
    {
        stopped = true;
        return new InvalidDataException(message);
    }
}
