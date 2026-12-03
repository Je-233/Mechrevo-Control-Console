using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class DriverBindingTests
{
    // Only the two image hashes are historical; the device, service, INF and shared version are fixtures.
    private const string PackageImage = "1C0D3E01BCB3EC69C877092D9648D86E6EA301B93211AF209E2433400209FB2C";
    private const string SystemImage = "5B4208D762DAD4FEC1CFC66ADCEA29DBB3644E917BA77944306C390B90CE2A20";
    private const string Device = @"ROOT\FIXTURE\0001", Service = "FixtureControl";
    private static readonly InstalledDriverBinding Bound = new(Device, "oem42.inf", new Version(7, 3, 11, 42).ToString());

    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(BoundDriverMatchingEvidenceKeepsRecommendation), BoundDriverMatchingEvidenceKeepsRecommendation),
        (nameof(BoundDriverChangedImageRejectsRecommendation), BoundDriverChangedImageRejectsRecommendation),
        (nameof(BoundDriverPackageAloneLeavesSourceUnknown), BoundDriverPackageAloneLeavesSourceUnknown),
        (nameof(BoundDriverRequiresOneMatchingDevice), BoundDriverRequiresOneMatchingDevice),
        (nameof(BoundDriverIncompleteEvidenceLeavesSourceUnknown), BoundDriverIncompleteEvidenceLeavesSourceUnknown),
        (nameof(BoundDriverChangedServiceOrVersionRejectsRecommendation), BoundDriverChangedServiceOrVersionRejectsRecommendation),
        (nameof(BoundDriverInterfaceRevisionCheckedSeparately), BoundDriverInterfaceRevisionCheckedSeparately)
    ];

    private static ReportIdentity Identity(string? image, InstalledDriverBinding[] bindings, string? service = Service) =>
        TestData.Identity with { OfficialDriverVersion = InstalledDriverBinding.IdentifyComponent(Device, service, image, bindings) };

    private static EligibilityResult Check(RunReport report, ReportIdentity current) =>
        RecommendationEligibility.Validate(report, report.Request.Mode, current, TestData.Versions, current.HardwareInterfaceVersion);

    private static HardwareResult<TrustedSource> Read(ReportIdentity identity, string? revision)
    {
        var f = new ControllerFixture();
        f.Hardware.Capabilities = f.Hardware.Capabilities with { Identity = identity, Revision = revision };
        return CurrentSourceReader.ReadAsync(_ => (TestData.Identity.MachineModel, TestData.Identity.CpuModel,
            TestData.Identity.GpuModel, null), f.Hardware, f.Runner, "fixture-stage", default).GetAwaiter().GetResult();
    }

    private static void BoundDriverMatchingEvidenceKeepsRecommendation()
    {
        var report = TestData.Copy(TestData.Report(), identity: Identity(SystemImage, [Bound]));
        var current = Identity(SystemImage.ToLowerInvariant(), [Bound with { DeviceInstanceId = @"ROOT\FIXTURE\0002", DriverVersion = new Version(8, 0, 0, 1).ToString() },
            Bound with { DeviceInstanceId = Device.ToLowerInvariant() }], Service.ToLowerInvariant());
        var read = Read(current, current.HardwareInterfaceVersion);
        TestAssert.Equal(ControlStatus.Success, read.Status);
        TestAssert.True(Check(report, read.Value!.Identity).IsEligible);
    }

    private static void BoundDriverChangedImageRejectsRecommendation()
    {
        var report = TestData.Copy(TestData.Report(), identity: Identity(PackageImage, [Bound]));
        var singleDigitChanges = Enumerable.Range(0, PackageImage.Length).Select(index =>
        {
            var digits = PackageImage.ToCharArray();
            digits[index] = digits[index] == '0' ? '1' : '0';
            return new string(digits);
        });
        foreach (var hash in singleDigitChanges.Prepend(SystemImage))
        {
            var result = Check(report, Identity(hash, [Bound]));
            TestAssert.True(!result.IsEligible && result.Reason!.Contains("来源不匹配") && result.Reason.Contains("官方驱动版本"));
        }
    }

    private static void Unknown(ReportIdentity identity)
    {
        var read = Read(identity, identity.HardwareInterfaceVersion);
        TestAssert.True(read.Status == ControlStatus.Unavailable && read.Value is null && read.Reason!.Contains("缺少可核实的官方驱动版本"));
    }

    private static void BoundDriverPackageAloneLeavesSourceUnknown()
    {
        Unknown(Identity(PackageImage, []));
        Unknown(Identity(PackageImage, [new(null, "fixture-install.inf", Bound.DriverVersion)]));
    }

    private static void BoundDriverRequiresOneMatchingDevice()
    {
        Unknown(Identity(SystemImage, [Bound with { DeviceInstanceId = @"ROOT\FIXTURE\0002" }]));
        Unknown(Identity(SystemImage, [Bound, Bound with { InfName = "oem43.inf" }]));
    }

    private static void BoundDriverIncompleteEvidenceLeavesSourceUnknown()
    {
        Unknown(Identity(SystemImage, [Bound with { InfName = null }]));
        Unknown(Identity(SystemImage, [Bound with { DriverVersion = "unknown" }]));
        Unknown(Identity(null, [Bound]));
        Unknown(Identity(SystemImage[..8], [Bound]));
        Unknown(Identity(SystemImage[..^1] + "Z", [Bound]));
        Unknown(Identity(SystemImage, [Bound], service: null));
    }

    private static void BoundDriverChangedServiceOrVersionRejectsRecommendation()
    {
        var report = TestData.Copy(TestData.Report(), identity: Identity(SystemImage, [Bound]));
        foreach (var current in new[] { Identity(SystemImage, [Bound], "FixtureControl2"),
            Identity(SystemImage, [Bound with { DriverVersion = new Version(7, 3, 11, 43).ToString() }]) })
        {
            var result = Check(report, current);
            TestAssert.True(!result.IsEligible && result.Reason!.Contains("来源不匹配") && result.Reason.Contains("官方驱动版本"));
        }
    }

    private static void BoundDriverInterfaceRevisionCheckedSeparately()
    {
        var identity = Identity(SystemImage, [Bound]);
        var read = Read(identity, "fixture-interface-v2");
        TestAssert.True(read.Status == ControlStatus.Unavailable && read.Value is null && read.Reason!.Contains("控制接口版本"));
        var report = TestData.Copy(TestData.Report(), identity: identity);
        var result = Check(report, identity with { HardwareInterfaceVersion = "fixture-interface-v2" });
        TestAssert.True(!result.IsEligible && result.Reason!.Contains("控制接口版本") && !result.Reason.Contains("官方驱动版本"));
    }
}
