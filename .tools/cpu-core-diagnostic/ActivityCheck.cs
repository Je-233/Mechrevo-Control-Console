using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using PerformanceTuner.CpuTemperature;

namespace CpuCoreDiagnostic;

internal static class ActivityCheck
{
    internal static object Read(CoreBinding[] topology, ProcessorActivity activity, TimeProvider time, Action wait)
    {
        var frames = new List<ProcessorActivityWindow>();
        using (activity)
        {
            frames.Add(activity.Collect());
            for (int i = 0; i < 5 && activity.OpenStatus == 0; i++)
            {
                wait();
                frames.Add(activity.Collect());
            }
        }
        return new { topology, time.TimestampFrequency, activity.OpenStatus, activity.CloseStatus, frames };
    }

    internal static int RunOnce(Guid session, string digest)
    {
        var workspace = Environment.CurrentDirectory;
        var folder = Path.Combine(workspace, "outputs", "cpu-core", "checks", session.ToString("N"));
        var planPath = Path.Combine(folder, "plan.json");
        if (!OperatingSystem.IsWindows() || !File.Exists(planPath) || session == Guid.Empty) return 2;
        var raw = File.ReadAllBytes(planPath);
        if (Convert.ToHexString(SHA256.HashData(raw)) != digest) return 2;
        using var plan = JsonDocument.Parse(raw);
        var root = plan.RootElement;
        if (!string.Equals(workspace, root.GetProperty("workspace").GetString(), StringComparison.OrdinalIgnoreCase)
            || root.GetProperty("session").GetGuid() != session || root.GetProperty("mode").GetString() != "windows-activity-v1"
            || root.GetProperty("files").GetProperty("dll").GetString() !=
                Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(ActivityCheck).Assembly.Location)))) return 2;
        using var identity = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return 2;
        using (var once = new FileStream(Path.Combine(folder, "attempt.once"), FileMode.CreateNew, FileAccess.Write))
            JsonSerializer.Serialize(once, new { session, digest, startedUtc = DateTimeOffset.UtcNow });
        var active = new WindowsCpuCapabilityPlatform().EnumerateLogicalProcessors();
        var topology = CoreTopology.Read(active);
        var activity = new ProcessorActivity(topology);
        var data = Read(topology, activity, TimeProvider.System, () => Thread.Sleep(1000));
        Console.WriteLine(JsonSerializer.Serialize(new { session, digest, data }, JsonSerializerOptions.Web));
        return activity.OpenStatus == 0 && activity.CloseStatus == 0 ? 0 : 1;
    }
}
