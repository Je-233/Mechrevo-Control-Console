using System.Text.Json;

namespace PerformanceTuner.App;

internal sealed class DevDiagnosticLog
{
    private readonly object _sync = new();
    private string? _error;

    private DevDiagnosticLog(string filePath) => FilePath = filePath;

    public string FilePath { get; }
    public event Action? Failed;
    public string? Error
    {
        get { lock (_sync) return _error; }
    }

    public static DevDiagnosticLog? TryCreate(string? directory, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(directory)) return null;
        try
        {
            if (!Path.IsPathFullyQualified(directory))
            {
                error = "诊断日志目录必须是绝对路径。";
                return null;
            }
            var fullDirectory = Path.GetFullPath(directory);
            Directory.CreateDirectory(fullDirectory);
            var filePath = Path.Combine(fullDirectory,
                $"dev-diagnostics-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.log");
            using var file = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            return new(filePath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or System.Security.SecurityException)
        {
            error = e.Message;
            return null;
        }
    }

    public bool Write(string eventName, object? details = null)
    {
        lock (_sync)
        {
            if (_error is not null) return false;
            try
            {
                var line = JsonSerializer.Serialize(new { time = DateTimeOffset.UtcNow, eventName, details });
                File.AppendAllText(FilePath, line + Environment.NewLine);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                _error = e.Message;
            }
        }
        Failed?.Invoke();
        return false;
    }
}
