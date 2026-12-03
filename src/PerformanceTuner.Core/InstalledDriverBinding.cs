namespace PerformanceTuner.Core;

public sealed record InstalledDriverBinding(string? DeviceInstanceId, string? InfName, string? DriverVersion)
{
    // The caller supplies installed-device rows and the image digest verified for this device's running service.
    public static string? IdentifyComponent(string? deviceInstanceId, string? serviceName, string? systemImageSha256,
        IReadOnlyList<InstalledDriverBinding> installedBindings)
    {
        if (!Known(deviceInstanceId) || !Known(serviceName) || systemImageSha256 is not { Length: 64 }
            || !systemImageSha256.All(char.IsAsciiHexDigit)) return null;

        var matches = installedBindings.Where(row => string.Equals(row.DeviceInstanceId, deviceInstanceId,
            StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        if (matches.Length != 1 || matches[0].InfName is not { Length: > 4 } inf
            || !inf.EndsWith(".inf", StringComparison.OrdinalIgnoreCase) || inf.IndexOfAny(['/', '\\', ':']) >= 0
            || !Version.TryParse(matches[0].DriverVersion, out var version)) return null;

        return $"{serviceName!.ToUpperInvariant()}|{version}|{systemImageSha256.ToUpperInvariant()}";

        static bool Known(string? value) => !string.IsNullOrWhiteSpace(value)
            && !value.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase);
    }
}
