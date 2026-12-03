using PerformanceTuner.App;
using PerformanceTuner.CpuTemperature;
using FakeNvml = PerformanceTuner.Core.Tests.NvmlGpuTelemetryTests.FakeNvml;

namespace PerformanceTuner.Core.Tests;

internal static class WindowsDeviceModelsTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(WindowsModelsReturnReportedNames), WindowsModelsReturnReportedNames),
        (nameof(WindowsModelsRejectMissingProductAndAmbiguousCpu), WindowsModelsRejectMissingProductAndAmbiguousCpu),
        (nameof(WindowsModelsKeepOtherFieldsOnReadError), WindowsModelsKeepOtherFieldsOnReadError),
        (nameof(WindowsModelsRejectMissingAmbiguousOrMismatchedGpu), WindowsModelsRejectMissingAmbiguousOrMismatchedGpu),
        (nameof(WindowsModelsReportNameAndCloseFailures), WindowsModelsReportNameAndCloseFailures),
        (nameof(WindowsModelsPreCancelledSkipsAllSources), WindowsModelsPreCancelledSkipsAllSources),
        (nameof(WindowsModelsCancellationClosesVerifiedGpu), WindowsModelsCancellationClosesVerifiedGpu)
    ];

    private const string Product = "Fixture notebook";
    private static readonly HostIdentity Cpu = new("Fixture", "Fixture CPU", 0, 0, 1);

    private static void WindowsModelsReturnReportedNames()
    {
        var api = new FakeNvml { NameBytes = "Fixture discrete GPU"u8.ToArray() };
        var models = WindowsDeviceModels.ReadCore(default, () => $" {Product} ", () => Cpu, api.Open);
        TestAssert.Equal(Product, models.Machine);
        TestAssert.Equal(Cpu.Brand, models.Cpu);
        TestAssert.Equal("Fixture discrete GPU", models.Gpu);
        TestAssert.True(models.Detail is null);
    }

    private static void WindowsModelsRejectMissingProductAndAmbiguousCpu()
    {
        foreach (var product in new string?[] { null, "  ", " System Product Name ", "to be filled by o.e.m." })
        {
            var api = new FakeNvml();
            var models = WindowsDeviceModels.ReadCore(default, () => product, () => Cpu with { PackageCount = 2 }, api.Open);
            TestAssert.True(models.Machine is null && models.Cpu is null);
            TestAssert.Equal("Fixture GPU", models.Gpu);
            TestAssert.True(models.Detail!.Contains("整机型号") && models.Detail.Contains("2 个物理 CPU"));
        }
    }

    private static void WindowsModelsKeepOtherFieldsOnReadError()
    {
        var api = new FakeNvml();
        var models = WindowsDeviceModels.ReadCore(default, () => throw new UnauthorizedAccessException("fixture denied"),
            () => Cpu, api.Open);
        TestAssert.True(models.Machine is null && models.Detail!.Contains("fixture denied"));
        TestAssert.Equal(Cpu.Brand, models.Cpu);
        TestAssert.Equal("Fixture GPU", models.Gpu);
    }

    private static void WindowsModelsRejectMissingAmbiguousOrMismatchedGpu()
    {
        var wrongCard = new FakeNvml();
        wrongCard.Pci.SubSystemId++;
        foreach (var (api, reason) in new[] { (new FakeNvml { Count = 0 }, "数量为0"),
            (new FakeNvml { Count = 2 }, "数量为2"), (wrongCard, "PCI") })
        {
            var models = WindowsDeviceModels.ReadCore(default, () => Product, () => Cpu, api.Open);
            TestAssert.Equal(Product, models.Machine);
            TestAssert.Equal(Cpu.Brand, models.Cpu);
            TestAssert.True(models.Gpu is null && models.Detail!.Contains("GPU 型号") && models.Detail.Contains(reason));
            TestAssert.True(!api.Calls.Contains("name"));
            TestAssert.Equal(1, api.Calls.Count(call => call == "shutdown"));
            TestAssert.Equal(1, api.Calls.Count(call => call == "dispose"));
        }
    }

    private static void WindowsModelsReportNameAndCloseFailures()
    {
        foreach (var (nameFails, closeFails) in new[] { (true, false), (false, true), (true, true) })
        {
            var api = new FakeNvml { FailureAt = nameFails ? "name" : null, ShutdownStatus = closeFails ? 9 : 0 };
            var models = WindowsDeviceModels.ReadCore(default, () => Product, () => Cpu, api.Open);
            TestAssert.Equal(Product, models.Machine);
            TestAssert.Equal(Cpu.Brand, models.Cpu);
            TestAssert.True(models.Gpu is null && models.Detail is not null);
            TestAssert.Equal(nameFails, models.Detail!.Contains("nvmlDeviceGetName"));
            TestAssert.Equal(closeFails, models.Detail.Contains("nvmlShutdown"));
            TestAssert.True(api.Calls.SequenceEqual(new[] { "init", "count", "handle", "pci", "name", "shutdown", "dispose" }));
        }
    }

    private static void WindowsModelsPreCancelledSkipsAllSources()
    {
        var api = new FakeNvml();
        var reads = 0;
        TestAssert.Throws<OperationCanceledException>(() => WindowsDeviceModels.ReadCore(new CancellationToken(canceled: true),
            () => { reads++; return Product; }, () => { reads++; return Cpu; }, api.Open));
        TestAssert.Equal(0, reads);
        TestAssert.Equal(0, api.Calls.Count);
    }

    private static void WindowsModelsCancellationClosesVerifiedGpu()
    {
        foreach (var cancelDuringName in new[] { false, true })
        {
            using var cancellation = new CancellationTokenSource();
            var api = new FakeNvml();
            if (cancelDuringName) api.OnGetName = cancellation.Cancel;
            TestAssert.Throws<OperationCanceledException>(() => WindowsDeviceModels.ReadCore(cancellation.Token, () => Product, () => Cpu, () =>
            {
                var opened = api.Open();
                if (!cancelDuringName) cancellation.Cancel();
                return opened;
            }));
            var expected = new List<string> { "init", "count", "handle", "pci" };
            if (cancelDuringName) expected.Add("name");
            TestAssert.True(api.Calls.SequenceEqual(expected.Concat(new[] { "shutdown", "dispose" })));
        }
    }
}
