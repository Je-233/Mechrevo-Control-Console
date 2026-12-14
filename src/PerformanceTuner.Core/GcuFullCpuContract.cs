using System.Text.Json;

namespace PerformanceTuner.Core;

public enum GcuFullCpuKind { Gaming60, Gaming75 }
public sealed record GcuFullCpuIdentity(GcuFullCpuKind Kind, string KindName, int Power, string Workload);

public static class GcuFullCpuContract
{
    public static GcuFullCpuIdentity Identify(string kind) => kind switch
    {
        "cpu_gaming60_4w3s_v1" => ForPower(60),
        "cpu_gaming75_4w3s_v1" => ForPower(75),
        _ => throw new JsonException("Unknown full CPU measurement kind.")
    };

    public static GcuFullCpuIdentity ForPower(int power) => power switch
    {
        60 => new(GcuFullCpuKind.Gaming60, "cpu_gaming60_4w3s_v1", 60, "blender-cpu-5.2.0-full-60w-4w3s-v1"),
        75 => new(GcuFullCpuKind.Gaming75, "cpu_gaming75_4w3s_v1", 75, "blender-cpu-5.2.0-full-75w-4w3s-v1"),
        _ => throw new JsonException("Full CPU power must be 60 or 75 W.")
    };

    public static GcuFullCpuIdentity ReadPackage(JsonElement package, Guid expectedPackageId)
    {
        if (expectedPackageId == Guid.Empty || package.GetProperty("schemaVersion").GetInt32() != 4
            || package.GetProperty("packageId").GetString() != expectedPackageId.ToString("D")
            || package.GetProperty("status").GetString() != "prepared" || package.GetProperty("executed").GetBoolean()
            || package.GetProperty("inputKind").GetString() != "field_diagnostic")
            throw new JsonException("Invalid full CPU package identity.");
        var scope = package.GetProperty("scope");
        var identity = Identify(scope.GetProperty("kind").GetString()!);
        var expected = JsonSerializer.SerializeToElement(new
        {
            kind = identity.KindName, operatingMode = 1, profileIndex = 0, applyPl1 = identity.Power, restorePl1 = 80,
            warmups = 4, scoring = 3, scenes = new[] { "monster", "junkshop", "classroom" }, energyIntervalMilliseconds = 250,
            load = true, openOfficialUi = false, serviceMaySaveOfficialProfileAndLogs = true, formalEligible = false
        });
        if (!JsonElement.DeepEquals(scope, expected)) throw new JsonException("Full CPU scope differs from the fixed contract.");
        return identity;
    }
}
