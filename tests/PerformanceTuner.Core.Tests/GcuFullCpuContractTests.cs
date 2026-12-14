using System.Text.Json;
using System.Text.Json.Nodes;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class GcuFullCpuContractTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(GcuFullCpuContractPinsTwoKinds), GcuFullCpuContractPinsTwoKinds),
        (nameof(GcuFullCpuContractRejectsMixedLegacyAndPower), GcuFullCpuContractRejectsMixedLegacyAndPower)
    };

    internal static JsonObject Package(Guid id, int power) => new()
    {
        ["schemaVersion"] = 4, ["packageId"] = id.ToString("D"), ["status"] = "prepared", ["executed"] = false,
        ["inputKind"] = "field_diagnostic",
        ["scope"] = new JsonObject
        {
            ["kind"] = $"cpu_gaming{power}_4w3s_v1", ["operatingMode"] = 1, ["profileIndex"] = 0,
            ["applyPl1"] = power, ["restorePl1"] = 80, ["warmups"] = 4, ["scoring"] = 3,
            ["scenes"] = new JsonArray("monster", "junkshop", "classroom"), ["energyIntervalMilliseconds"] = 250,
            ["load"] = true, ["openOfficialUi"] = false, ["serviceMaySaveOfficialProfileAndLogs"] = true, ["formalEligible"] = false
        }
    };

    private static void GcuFullCpuContractPinsTwoKinds()
    {
        foreach (int power in new[] { 60, 75 })
        {
            var id = Guid.NewGuid();
            var identity = GcuFullCpuContract.ForPower(power);
            TestAssert.Equal(power == 60 ? GcuFullCpuKind.Gaming60 : GcuFullCpuKind.Gaming75, identity.Kind);
            TestAssert.Equal($"cpu_gaming{power}_4w3s_v1", identity.KindName);
            TestAssert.Equal($"blender-cpu-5.2.0-full-{power}w-4w3s-v1", identity.Workload);
            TestAssert.Equal(identity, GcuFullCpuContract.Identify(identity.KindName));
            TestAssert.Equal(identity, GcuFullCpuContract.ReadPackage(JsonSerializer.SerializeToElement(Package(id, power)), id));
        }
    }

    private static void GcuFullCpuContractRejectsMixedLegacyAndPower()
    {
        bool rejectedPower = false;
        try { GcuFullCpuContract.ForPower(65); } catch (JsonException) { rejectedPower = true; }
        TestAssert.True(rejectedPower);
        // A valid package must work before its single-field mutations are meaningful.
        var id = Guid.NewGuid();
        TestAssert.Equal(60, GcuFullCpuContract.ReadPackage(JsonSerializer.SerializeToElement(Package(id, 60)), id).Power);
        foreach (Action<JsonObject> change in new Action<JsonObject>[]
        {
            p => p["schemaVersion"] = 2, p => p["packageId"] = Guid.NewGuid().ToString("D"),
            p => p["scope"]!["kind"] = "cpu_gaming75_4w3s", p => p["scope"]!["applyPl1"] = 75,
            p => p["scope"]!["extra"] = true, p => p["scope"]!["warmups"] = 3,
            p => p["scope"]!["scenes"] = new JsonArray("junkshop", "monster", "classroom"),
            p => p["scope"]!["load"] = "true", p => p["scope"]!["formalEligible"] = true
        })
        {
            var package = Package(id, 60); change(package);
            bool rejected = false;
            try { GcuFullCpuContract.ReadPackage(JsonSerializer.SerializeToElement(package), id); } catch (JsonException) { rejected = true; }
            TestAssert.True(rejected);
        }
    }
}
