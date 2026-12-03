using System.Reflection;
using System.Text.Json;
using PerformanceTuner.CpuControl.Windows;

if (args is not ["--describe" or "--check-driver-readonly"]) return 2;
var verify = typeof(GamePlFirmware).GetMethod("VerifyDriver", BindingFlags.Static | BindingFlags.NonPublic)
    ?? throw new MissingMethodException("GamePlFirmware.VerifyDriver");
Console.WriteLine(JsonSerializer.Serialize(new
{
    Mode = args[0], Checks = args[0] == "--describe" ? 0 : 3,
    NativeDeviceAccess = "disabled_by_throwing_stub", PowerWrites = false,
    BuildId = typeof(GamePlFirmware).Assembly.ManifestModule.ModuleVersionId,
    Apartment = Thread.CurrentThread.GetApartmentState().ToString()
}));
if (args[0] == "--describe") return 0;
int failures = 0;
for (int round = 1; round <= 3; round++)
{
    try
    {
        verify.Invoke(null, null);
        Console.WriteLine(JsonSerializer.Serialize(new { Round = round, Success = true }));
    }
    catch (TargetInvocationException error) when (error.InnerException is { } cause)
    {
        failures++;
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Round = round, Success = false, Type = cause.GetType().FullName,
            HResult = $"0x{cause.HResult:X8}", Exception = cause.ToString()
        }));
    }
}
return failures == 0 ? 0 : 1;
