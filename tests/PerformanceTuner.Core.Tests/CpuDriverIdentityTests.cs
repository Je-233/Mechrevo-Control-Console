using System.Text.Json;
using PerformanceTuner.CpuControl.Windows;
using Row = System.Collections.Generic.Dictionary<string, object?>;

namespace PerformanceTuner.Core.Tests;

internal static class CpuDriverIdentityTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(CpuIdentityCollectsSameInstanceEvidence), CpuIdentityCollectsSameInstanceEvidence),
        (nameof(CpuIdentityRejectsWrongOrMissingDevice), CpuIdentityRejectsWrongOrMissingDevice),
        (nameof(CpuIdentityRejectsUnusableBindings), CpuIdentityRejectsUnusableBindings),
        (nameof(CpuIdentityRejectsUnavailableQueries), CpuIdentityRejectsUnavailableQueries),
        (nameof(CpuIdentityRejectsUnverifiedPathOrUnhealthyDevice), CpuIdentityRejectsUnverifiedPathOrUnhealthyDevice),
        (nameof(CpuIdentityDistinguishesChangedImageFromFirmwarePin), CpuIdentityDistinguishesChangedImageFromFirmwarePin),
        (nameof(CpuIdentityCommandHandlesOnlyExactInspection), CpuIdentityCommandHandlesOnlyExactInspection)
    ];

    private const string Service = "UWACPIDriver";
    private const string FirmwareSha256 = "5B4208D762DAD4FEC1CFC66ADCEA29DBB3644E917BA77944306C390B90CE2A20";
    private const string Instance = @"ACPI\INOU0000\LAB'02";
    private const string Inf = "oem73.inf", Version = "7.4.3.21";
    private const string SystemImage = @"Q:\FixtureOS\System32\drivers\" + Service + ".sys";
    private const string DriverQuery = "Win32_SystemDriver WHERE Name = '" + Service + "'";
    private const string DeviceQuery = "Win32_PnPEntity WHERE Service = '" + Service + "'";
    private const string BindingQuery = @"Win32_PnPSignedDriver WHERE DeviceID = 'ACPI\\INOU0000\\LAB\'02'";
    private static readonly string ImageSha256 = new('A', 64);
    private static readonly CpuDriverEvidence Expected = new(Instance, Service, Inf, Version, ImageSha256,
        $"{Service.ToUpperInvariant()}|{Version}|{ImageSha256}");

    private sealed class Fixture
    {
        internal Dictionary<string, List<Row>> Rows { get; } = new(StringComparer.OrdinalIgnoreCase)
        {
            [DriverQuery] = [new(StringComparer.OrdinalIgnoreCase)
            {
                ["Name"] = Service, ["State"] = "Running", ["PathName"] = @"\SystemRoot\System32\drivers\" + Service + ".sys"
            }],
            [DeviceQuery] = [new(StringComparer.OrdinalIgnoreCase)
            {
                ["DeviceID"] = Instance, ["Service"] = Service, ["ConfigManagerErrorCode"] = 0u,
                ["HardwareID"] = new[] { @"ACPI\MOCK0001", @"ACPI\INOU0000" }
            }],
            [BindingQuery] = [new(StringComparer.OrdinalIgnoreCase)
            {
                ["DeviceID"] = Instance, ["InfName"] = Inf, ["DriverVersion"] = Version
            }]
        };
        internal Dictionary<string, string[]> Selected { get; } = new(StringComparer.OrdinalIgnoreCase);
        internal List<string> HashedPaths { get; } = [];
        internal string Digest { get; set; } = ImageSha256;
        internal string? FailingQuery { get; init; }

        private (int Count, IReadOnlyDictionary<string, object?>? First) Read(string from, string[] fields)
        {
            Selected[from] = fields;
            if (string.Equals(from, FailingQuery, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("fixture query denied");
            var rows = Rows[from];
            return (rows.Count, rows.Count == 0 ? null : fields.ToDictionary(field => field, field => rows[0][field], StringComparer.OrdinalIgnoreCase));
        }

        private string Hash(string path)
        {
            HashedPaths.Add(path);
            return Digest;
        }

        internal CpuDriverEvidence Collect() => CpuDriverIdentity.Collect(Read, SystemImage, Hash);
        internal void VerifyFirmware() => CpuDriverIdentity.VerifyFirmware(Read, SystemImage, Hash);
    }

    private static void CpuIdentityCollectsSameInstanceEvidence()
    {
        var f = new Fixture();
        TestAssert.Equal(Expected, f.Collect());
        TestAssert.Equal(SystemImage, f.HashedPaths.Single());
        AssertFields(f.Selected[DriverQuery], "Name", "State", "PathName");
        AssertFields(f.Selected[DeviceQuery], "DeviceID", "Service", "ConfigManagerErrorCode", "HardwareID");
        AssertFields(f.Selected[BindingQuery], "DeviceID", "InfName", "DriverVersion");
    }

    private static void AssertFields(string[] actual, params string[] expected) =>
        TestAssert.True(expected.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(actual));

    private static void CpuIdentityRejectsWrongOrMissingDevice()
    {
        foreach (var (field, value) in new (string, object?)[]
        {
            ("DeviceID", null), ("DeviceID", " "), ("Service", "FixtureOther"), ("HardwareID", new[] { @"ACPI\MOCK0001" })
        })
        {
            var f = new Fixture();
            f.Rows[DeviceQuery][0][field] = value;
            Rejects($"device {field} = {value}", () => f.Collect());
        }
    }

    private static void CpuIdentityRejectsUnusableBindings()
    {
        foreach (var (field, value) in new (string, string?)[]
        {
            ("DeviceID", @"ACPI\INOU0000\LAB'03"), ("InfName", null), ("DriverVersion", null)
        })
        {
            var f = new Fixture();
            f.Rows[BindingQuery][0][field] = value;
            Rejects($"binding {field} = {value}", () => f.Collect());
        }
    }

    private static void CpuIdentityRejectsUnavailableQueries()
    {
        foreach (var query in new[] { DriverQuery, DeviceQuery, BindingQuery })
        {
            foreach (var count in new[] { 0, 2 })
            {
                var f = new Fixture();
                var rows = f.Rows[query];
                if (count == 0) rows.Clear();
                else rows.Add(new Row(rows[0], StringComparer.OrdinalIgnoreCase));
                var error = Rejects($"{count} rows from {query}", () => f.Collect());
                TestAssert.True(error.Message.Contains(query.Split(' ')[0]) && error.Message.Contains($"{count} 条记录"));
                TestAssert.True(f.Selected.ContainsKey(query));
            }

            var denied = new Fixture { FailingQuery = query };
            Rejects($"denied query {query}", () => denied.Collect());
            TestAssert.True(denied.Selected.ContainsKey(query));
        }
    }

    private static void CpuIdentityRejectsUnverifiedPathOrUnhealthyDevice()
    {
        foreach (var (query, field, value) in new (string, string, object)[]
        {
            (DriverQuery, "PathName", @"Q:\FixtureDownloads\" + Service + ".sys"),
            (DriverQuery, "Name", "FixtureOther"), (DriverQuery, "State", "Stopped"), (DeviceQuery, "ConfigManagerErrorCode", 22u)
        })
        {
            var f = new Fixture { Digest = FirmwareSha256 };
            f.Rows[query][0][field] = value;
            Rejects($"inspection with {field} = {value}", () => f.Collect());
            Rejects($"firmware with {field} = {value}", f.VerifyFirmware);
            if (field == "PathName") TestAssert.Equal(0, f.HashedPaths.Count);
        }
    }

    private static Exception Rejects(string scenario, Action attempt)
    {
        try { attempt(); }
        catch (Exception error) when (error is InvalidOperationException or IOException or InvalidDataException
            or UnauthorizedAccessException or ArgumentException) { return error; }
        throw new InvalidOperationException($"Unexpectedly accepted {scenario}.");
    }

    private static void CpuIdentityDistinguishesChangedImageFromFirmwarePin()
    {
        var f = new Fixture { Digest = FirmwareSha256 };
        var before = f.Collect();
        f.Digest = FirmwareSha256[..^1] + (FirmwareSha256[^1] == '0' ? '1' : '0');
        var after = f.Collect();
        TestAssert.Equal(before.DriverVersion, after.DriverVersion);
        TestAssert.Equal(f.Digest, after.SystemImageSha256);
        TestAssert.True(before.ComponentIdentity != after.ComponentIdentity);

        var firmware = new Fixture { Digest = FirmwareSha256 };
        firmware.Rows[DeviceQuery][0].Remove("DeviceID");
        firmware.Rows.Remove(BindingQuery);
        firmware.VerifyFirmware();
        TestAssert.Equal(SystemImage, firmware.HashedPaths.Single());
        AssertFields(firmware.Selected[DriverQuery], "Name", "State", "PathName");
        AssertFields(firmware.Selected[DeviceQuery], "Service", "ConfigManagerErrorCode", "HardwareID");
        firmware.Digest = after.SystemImageSha256;
        Rejects("changed firmware image", firmware.VerifyFirmware);
        TestAssert.Equal(2, firmware.Selected.Count);
    }

    private static void CpuIdentityCommandHandlesOnlyExactInspection()
    {
        int calls = 0;
        CpuDriverEvidence Collect() { calls++; return Expected; }
        using var output = new StringWriter();
        foreach (var args in new string[][] { [], ["--inspect-game-window"], ["--INSPECT-CPU-DRIVER"], ["--inspect-cpu-driver", "extra"] })
            TestAssert.Equal<int?>(null, CpuDriverIdentity.RunCommand(args, Collect, output));
        TestAssert.Equal(0, calls);
        TestAssert.Equal(string.Empty, output.ToString());

        TestAssert.Equal<int?>(0, CpuDriverIdentity.RunCommand(["--inspect-cpu-driver"], Collect, output));
        TestAssert.Equal(1, calls);
        using var success = JsonDocument.Parse(output.ToString());
        TestAssert.Equal("Success", success.RootElement.GetProperty("Status").GetString());
        TestAssert.True(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(Expected), success.RootElement.GetProperty("Value")));

        using var failureOutput = new StringWriter();
        CpuDriverEvidence Denied() { calls++; throw new UnauthorizedAccessException("fixture collection denied"); }
        TestAssert.Equal<int?>(1, CpuDriverIdentity.RunCommand(["--inspect-cpu-driver"], Denied, failureOutput));
        TestAssert.Equal(2, calls);
        using var failure = JsonDocument.Parse(failureOutput.ToString());
        TestAssert.Equal("Unavailable", failure.RootElement.GetProperty("Status").GetString());
        TestAssert.True(!string.IsNullOrWhiteSpace(failure.RootElement.GetProperty("Reason").GetString()));
    }
}
