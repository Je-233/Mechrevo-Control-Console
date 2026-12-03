using System.Runtime.InteropServices;
using PerformanceTuner.GpuCalibration;

namespace PerformanceTuner.Core.Tests;

internal static class Direct3DCalibrationLoadTests
{
    private const int StillDrawing = unchecked((int)0x887A000A);

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(CalibrationStagingMapRetriesWhileBusy), CalibrationStagingMapRetriesWhileBusy),
        (nameof(CalibrationStagingMapTimesOutAtCopyDeadline), CalibrationStagingMapTimesOutAtCopyDeadline),
        (nameof(CalibrationStagingMapPreservesUnexpectedHresult), CalibrationStagingMapPreservesUnexpectedHresult),
        (nameof(CalibrationStagingMapCancelsWhileBusy), CalibrationStagingMapCancelsWhileBusy)
    ];

    private static void CalibrationStagingMapRetriesWhileBusy()
    {
        var time = new Clock();
        int attempts = 0;
        Direct3DCalibrationLoad.WaitForStagingMap(() => ++attempts < 3 ? StillDrawing : 0,
            time, time.GetTimestamp(), default);
        TestAssert.Equal(3, attempts);
    }

    private static void CalibrationStagingMapTimesOutAtCopyDeadline()
    {
        var time = new Clock();
        long copyStarted = time.GetTimestamp();
        time.Milliseconds = 1_999;
        int attempts = 0;
        TestAssert.Throws<TimeoutException>(() => Direct3DCalibrationLoad.WaitForStagingMap(() =>
        {
            time.Milliseconds++;
            return ++attempts == 1 ? StillDrawing : 0;
        }, time, copyStarted, default));
        TestAssert.Equal(1, attempts);
    }

    private static void CalibrationStagingMapPreservesUnexpectedHresult()
    {
        const int deviceRemoved = unchecked((int)0x887A0005);
        var time = new Clock();
        int attempts = 0;
        try
        {
            Direct3DCalibrationLoad.WaitForStagingMap(() =>
            {
                return ++attempts == 1 ? deviceRemoved : 0;
            }, time, time.GetTimestamp(), default);
            throw new InvalidOperationException("Expected the device removal HRESULT.");
        }
        catch (COMException error)
        {
            TestAssert.Equal(deviceRemoved, error.HResult);
        }
        TestAssert.Equal(1, attempts);
    }

    private static void CalibrationStagingMapCancelsWhileBusy()
    {
        var time = new Clock();
        using var cancellation = new CancellationTokenSource();
        int attempts = 0;
        TestAssert.Throws<OperationCanceledException>(() => Direct3DCalibrationLoad.WaitForStagingMap(() =>
        {
            cancellation.Cancel();
            return ++attempts == 1 ? StillDrawing : 0;
        }, time, time.GetTimestamp(), cancellation.Token));
        TestAssert.Equal(1, attempts);
    }

    private sealed class Clock : TimeProvider
    {
        public long Milliseconds { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds;
    }
}
