using System.Runtime.InteropServices;
using PerformanceTuner.App;

namespace PerformanceTuner.Core.Tests;

internal static class NvmlGpuTelemetryTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(NvmlReadsRealUnitsAndCallInterval), NvmlReadsRealUnitsAndCallInterval),
        (nameof(NvmlOpeningDoesNotSample), NvmlOpeningDoesNotSample),
        (nameof(NvmlNameUsesVerifiedHandleWithoutSampling), NvmlNameUsesVerifiedHandleWithoutSampling),
        (nameof(NvmlNameRejectsDriverErrorOrInvalidBuffer), NvmlNameRejectsDriverErrorOrInvalidBuffer),
        (nameof(NvmlRejectsWrongDeviceCount), NvmlRejectsWrongDeviceCount),
        (nameof(NvmlRejectsEveryPciIdentityMismatch), NvmlRejectsEveryPciIdentityMismatch),
        (nameof(NvmlInitializationFailureDoesNotShutdown), NvmlInitializationFailureDoesNotShutdown),
        (nameof(NvmlOpenFailuresReleaseInitializedSession), NvmlOpenFailuresReleaseInitializedSession),
        (nameof(NvmlRejectsNullHandle), NvmlRejectsNullHandle),
        (nameof(NvmlFailedReadDoesNotReusePreviousSample), NvmlFailedReadDoesNotReusePreviousSample),
        (nameof(NvmlSuccessfulZeroIsNotMissing), NvmlSuccessfulZeroIsNotMissing),
        (nameof(NvmlCloseFailureIsRetainedWithoutRetry), NvmlCloseFailureIsRetainedWithoutRetry),
        (nameof(NvmlFailedOpenReportsShutdownFailure), NvmlFailedOpenReportsShutdownFailure),
        (nameof(NvmlClosedReaderDoesNotQueryAgain), NvmlClosedReaderDoesNotQueryAgain),
        (nameof(NvmlSlowdownTemperatureReturnsKnownLimitOrExplicitFailure), NvmlSlowdownTemperatureReturnsKnownLimitOrExplicitFailure),
        (nameof(NvmlPciLayoutMatchesNativeAbi), NvmlPciLayoutMatchesNativeAbi)
    };

    private static void NvmlReadsRealUnitsAndCallInterval()
    {
        var api = new FakeNvml();
        var opened = NvmlGpuTelemetryReader.Open(api, new FakeTime());
        TestAssert.Equal(ControlStatus.Success, opened.Status);
        using var reader = opened.Value!;
        var sample = reader.Read();
        TestAssert.Equal(ControlStatus.Success, sample.Status);
        TestAssert.Equal(15.831, sample.Value!.PowerW);
        TestAssert.Equal(1740u, sample.Value.GraphicsClockMHz);
        TestAssert.Equal(49u, sample.Value.TemperatureC);
        TestAssert.Equal(100L, sample.Value.ReadStartedTimestamp);
        TestAssert.Equal(125L, sample.Value.ReadCompletedTimestamp);
        TestAssert.Equal(1000L, sample.Value.TimestampFrequency);
        TestAssert.Equal(TimeSpan.FromSeconds(1), sample.Value.ApproximatePowerAveragingPeriod);
        TestAssert.True(api.Calls.SequenceEqual(new[] { "init", "count", "handle", "pci", "power", "clock", "temperature" }));
        TestAssert.Equal(0, api.ClockType);
        TestAssert.Equal(0, api.SensorType);
    }
    private static void NvmlOpeningDoesNotSample()
    {
        var api = new FakeNvml();
        using var reader = Open(api);
        TestAssert.True(api.Calls.SequenceEqual(new[] { "init", "count", "handle", "pci" }));
    }
    private static void NvmlNameUsesVerifiedHandleWithoutSampling()
    {
        var api = new FakeNvml { Handle = 0x7391, NameBytes = "Fixture GPU 2\0ignored"u8.ToArray() };
        using var reader = Open(api);
        var name = reader.ReadDeviceName();
        TestAssert.Equal(ControlStatus.Success, name.Status);
        TestAssert.Equal("Fixture GPU 2", name.Value);
        TestAssert.Equal(ControlStatus.Success, reader.Close().Status);
        TestAssert.True(api.Calls.SequenceEqual(new[] { "init", "count", "handle", "pci", "name", "shutdown", "dispose" }));
    }
    private static void NvmlNameRejectsDriverErrorOrInvalidBuffer()
    {
        var api = new FakeNvml { FailureAt = "name", FailureStatus = 9 };
        using var reader = Open(api);
        var failed = reader.ReadDeviceName();
        TestAssert.True(failed.Status == ControlStatus.Unavailable && failed.Value is null);
        TestAssert.True(failed.Reason!.Contains("nvmlDeviceGetName") && failed.Reason.Contains("9"));

        api.FailureAt = null;
        foreach (var bytes in new[] { Array.Empty<byte>(), Enumerable.Repeat((byte)'X', 96).ToArray() })
        {
            api.NameBytes = bytes;
            var invalid = reader.ReadDeviceName();
            TestAssert.True(invalid.Status == ControlStatus.Unavailable && invalid.Value is null);
            TestAssert.True(!string.IsNullOrWhiteSpace(invalid.Reason));
        }
    }
    private static void NvmlRejectsWrongDeviceCount()
    {
        foreach (var count in new[] { 0u, 2u })
        {
            var api = new FakeNvml { Count = count };
            var opened = NvmlGpuTelemetryReader.Open(api, new FakeTime());
            TestAssert.Equal(ControlStatus.Unavailable, opened.Status);
            TestAssert.True(opened.Value is null);
            TestAssert.True(api.Calls.SequenceEqual(new[] { "init", "count", "shutdown", "dispose" }));
        }
    }
    private static void NvmlRejectsEveryPciIdentityMismatch()
    {
        for (var field = 0; field < 5; field++)
        {
            var api = new FakeNvml();
            switch (field)
            {
                case 0: api.Pci.Domain++; break;
                case 1: api.Pci.Bus++; break;
                case 2: api.Pci.Device++; break;
                case 3: api.Pci.DeviceId++; break;
                case 4: api.Pci.SubSystemId++; break;
            }
            var opened = NvmlGpuTelemetryReader.Open(api, new FakeTime());
            TestAssert.Equal(ControlStatus.Unavailable, opened.Status);
            TestAssert.True(opened.Value is null && !api.Calls.Contains("power"));
            TestAssert.Equal(1, api.Calls.Count(x => x == "shutdown"));
            TestAssert.Equal(1, api.Calls.Count(x => x == "dispose"));
        }
    }
    private static void NvmlInitializationFailureDoesNotShutdown()
    {
        var api = new FakeNvml { FailureAt = "init", FailureStatus = 9 };
        var opened = NvmlGpuTelemetryReader.Open(api, new FakeTime());
        TestAssert.Equal(ControlStatus.Unavailable, opened.Status);
        TestAssert.True(opened.Reason!.Contains("nvmlInit_v2") && opened.Reason.Contains("9"));
        TestAssert.True(api.Calls.SequenceEqual(new[] { "init", "dispose" }));
    }
    private static void NvmlOpenFailuresReleaseInitializedSession()
    {
        foreach (var phase in new[] { "count", "handle", "pci" })
        {
            var api = new FakeNvml { FailureAt = phase, FailureStatus = 999 };
            var opened = NvmlGpuTelemetryReader.Open(api, new FakeTime());
            TestAssert.Equal(ControlStatus.Unavailable, opened.Status);
            TestAssert.True(opened.Value is null && opened.Reason!.Contains("999"));
            TestAssert.True(!api.Calls.Contains("power"));
            TestAssert.Equal(1, api.Calls.Count(x => x == "shutdown"));
            TestAssert.Equal(1, api.Calls.Count(x => x == "dispose"));
        }
    }
    private static void NvmlRejectsNullHandle()
    {
        var api = new FakeNvml { Handle = 0 };
        var opened = NvmlGpuTelemetryReader.Open(api, new FakeTime());
        TestAssert.True(opened.Value is null && !api.Calls.Contains("pci"));
        TestAssert.Equal(1, api.Calls.Count(x => x == "shutdown"));
    }
    private static void NvmlFailedReadDoesNotReusePreviousSample()
    {
        foreach (var (phase, name) in new[] { ("power", "nvmlDeviceGetPowerUsage"), ("clock", "nvmlDeviceGetClockInfo"), ("temperature", "nvmlDeviceGetTemperature") })
        {
            var api = new FakeNvml();
            using var reader = Open(api);
            TestAssert.Equal(ControlStatus.Success, reader.Read().Status);
            api.FailureAt = phase;
            api.FailureStatus = 3;
            var failed = reader.Read();
            TestAssert.Equal(ControlStatus.Failed, failed.Status);
            TestAssert.True(failed.Value is null && failed.Reason!.Contains(name) && failed.Reason.Contains("3"));
            foreach (var sensor in new[] { "power", "clock", "temperature" })
                TestAssert.Equal(2, api.Calls.Count(x => x == sensor));
        }
    }
    private static void NvmlSuccessfulZeroIsNotMissing()
    {
        var api = new FakeNvml { Power = 0, Clock = 0, Temperature = 0 };
        using var reader = Open(api);
        var sample = reader.Read();
        TestAssert.Equal(ControlStatus.Success, sample.Status);
        TestAssert.Equal(0d, sample.Value!.PowerW);
        TestAssert.Equal(0u, sample.Value.GraphicsClockMHz);
        TestAssert.Equal(0u, sample.Value.TemperatureC);
    }
    private static void NvmlCloseFailureIsRetainedWithoutRetry()
    {
        var api = new FakeNvml { ShutdownStatus = 999 };
        var reader = Open(api);
        var first = reader.Close();
        TestAssert.Equal(ControlStatus.Failed, first.Status);
        TestAssert.True(first.Reason!.Contains("nvmlShutdown") && first.Reason.Contains("999"));
        TestAssert.Equal(first, reader.Close());
        reader.Dispose();
        TestAssert.Equal(1, api.Calls.Count(x => x == "shutdown"));
        TestAssert.Equal(1, api.Calls.Count(x => x == "dispose"));
    }
    private static void NvmlFailedOpenReportsShutdownFailure()
    {
        var api = new FakeNvml { Count = 2, ShutdownStatus = 7 };
        var opened = NvmlGpuTelemetryReader.Open(api, new FakeTime());
        TestAssert.Equal(ControlStatus.Failed, opened.Status);
        TestAssert.True(opened.Value is null && opened.Reason!.Contains("nvmlShutdown") && opened.Reason.Contains("7"));
    }
    private static void NvmlClosedReaderDoesNotQueryAgain()
    {
        var api = new FakeNvml();
        var reader = Open(api);
        TestAssert.Equal(ControlStatus.Success, reader.Close().Status);
        var calls = api.Calls.Count;
        var result = reader.Read();
        TestAssert.Equal(ControlStatus.Unavailable, result.Status);
        TestAssert.True(result.Value is null);
        var name = reader.ReadDeviceName();
        TestAssert.True(name.Status == ControlStatus.Unavailable && name.Value is null);
        reader.Dispose();
        TestAssert.Equal(calls, api.Calls.Count);
    }
    private static void NvmlSlowdownTemperatureReturnsKnownLimitOrExplicitFailure()
    {
        var api = new FakeNvml();
        using var reader = Open(api);
        var threshold = reader.ReadSlowdownTemperature();
        TestAssert.Equal(ControlStatus.Success, threshold.Status);
        TestAssert.Equal(85u, threshold.Value);
        api.FailureAt = "temperature_threshold";
        var failed = reader.ReadSlowdownTemperature();
        TestAssert.Equal(ControlStatus.Unavailable, failed.Status);
        TestAssert.True(failed.Reason!.Contains("nvmlDeviceGetTemperatureThreshold"));
        reader.Close();
        TestAssert.Equal(ControlStatus.Unavailable, reader.ReadSlowdownTemperature().Status);
        TestAssert.Equal(2, api.Calls.Count(call => call == "temperature_threshold"));
    }

    private static void NvmlPciLayoutMatchesNativeAbi()
    {
        TestAssert.Equal(68, Marshal.SizeOf<NvmlPciInfo>());
        TestAssert.Equal(new IntPtr(16), Marshal.OffsetOf<NvmlPciInfo>(nameof(NvmlPciInfo.Domain)));
        TestAssert.Equal(new IntPtr(32), Marshal.OffsetOf<NvmlPciInfo>(nameof(NvmlPciInfo.SubSystemId)));
    }
    private static NvmlGpuTelemetryReader Open(FakeNvml api)
    {
        var result = api.Open();
        TestAssert.Equal(ControlStatus.Success, result.Status);
        return result.Value!;
    }
    private sealed class FakeTime : TimeProvider
    {
        private long _next = 100;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() { var value = _next; _next += 25; return value; }
    }
    internal sealed class FakeNvml : INvmlApi
    {
        public List<string> Calls { get; } = new();
        public string? FailureAt;
        public int FailureStatus = 3, ShutdownStatus, ClockType = -1, SensorType = -1;
        public uint Count = 1, Power = 15831, Clock = 1740, Temperature = 49;
        public nint Handle = 123;
        public byte[] NameBytes = "Fixture GPU"u8.ToArray();
        public Action? OnGetName;
        public NvmlPciInfo Pci = new() { Domain = 0, Bus = 1, Device = 0, DeviceId = 0x25A210DE, SubSystemId = 0x11401D05 };
        public HardwareResult<NvmlGpuTelemetryReader> Open() => NvmlGpuTelemetryReader.Open(this, new FakeTime());
        private int Status(string name) { Calls.Add(name); return name == FailureAt ? FailureStatus : 0; }
        public int Initialize() => Status("init");
        public int Shutdown() { Calls.Add("shutdown"); return ShutdownStatus; }
        public int GetCount(out uint count) { count = Count; return Status("count"); }
        public int GetHandle(uint index, out nint handle) { TestAssert.Equal(0u, index); handle = Handle; return Status("handle"); }
        public int GetPciInfo(nint handle, out NvmlPciInfo pci) { TestAssert.Equal(Handle, handle); pci = Pci; return Status("pci"); }
        public int GetName(nint handle, byte[] buffer)
        {
            TestAssert.Equal(Handle, handle);
            NameBytes.CopyTo(buffer, 0);
            OnGetName?.Invoke();
            return Status("name");
        }
        public int GetPower(nint handle, out uint power) { TestAssert.Equal(Handle, handle); power = Power; return Status("power"); }
        public int GetClock(nint handle, int type, out uint mhz) { TestAssert.Equal(Handle, handle); ClockType = type; mhz = Clock; return Status("clock"); }
        public int GetTemperature(nint handle, int sensor, out uint celsius) { TestAssert.Equal(Handle, handle); SensorType = sensor; celsius = Temperature; return Status("temperature"); }
        public int GetTemperatureThreshold(nint handle, int type, out uint celsius)
        {
            TestAssert.Equal(Handle, handle);
            TestAssert.Equal(1, type);
            celsius = 85;
            return Status("temperature_threshold");
        }
        public void Dispose() => Calls.Add("dispose");
    }
}
