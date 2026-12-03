using System.Text.Json;
using PerformanceTuner.App;

namespace PerformanceTuner.Core.Tests;

internal static class DevDiagnosticLogTests
{
    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(DevLogDisabledWithoutDirectory), DevLogDisabledWithoutDirectory),
        (nameof(DevLogWritesImmediatelyReadableJsonLines), DevLogWritesImmediatelyReadableJsonLines),
        (nameof(DevLogSessionsDoNotOverwrite), DevLogSessionsDoNotOverwrite),
        (nameof(DevLogRejectsRelativeDirectory), DevLogRejectsRelativeDirectory),
        (nameof(DevLogReportsUnwritableDirectory), DevLogReportsUnwritableDirectory),
        (nameof(DevLogReportsInvalidDirectory), DevLogReportsInvalidDirectory),
        (nameof(DevLogWriteFailureStopsInstance), DevLogWriteFailureStopsInstance),
        (nameof(DevLogWriteFailureNotifiesOnce), DevLogWriteFailureNotifiesOnce),
        (nameof(DevLogConcurrentWritesRemainValidJson), DevLogConcurrentWritesRemainValidJson)
    };

    private static void DevLogDisabledWithoutDirectory()
    {
        foreach (var directory in new string?[] { null, "", " \t\r\n" })
        {
            var log = DevDiagnosticLog.TryCreate(directory, out var error);
            TestAssert.True(log is null);
            TestAssert.True(error is null);
        }
    }

    private static void DevLogWritesImmediatelyReadableJsonLines()
    {
        var directory = NewDirectory();
        var log = CreateLog(directory);
        TestAssert.True(Path.IsPathFullyQualified(log.FilePath));
        TestAssert.Equal(directory, Path.GetDirectoryName(log.FilePath));
        TestAssert.Equal(".log", Path.GetExtension(log.FilePath));
        TestAssert.True(File.Exists(log.FilePath));
        var message = "游戏\n狂飙\r\n办公 \"quoted\" \\";
        TestAssert.True(log.Write("mode.click", new { message, index = 1, allowed = true }));
        var lines = File.ReadAllLines(log.FilePath);
        TestAssert.Equal(1, lines.Length);
        using (var json = JsonDocument.Parse(lines[0]))
        {
            var entry = json.RootElement;
            TestAssert.Equal(3, entry.EnumerateObject().Count());
            _ = entry.GetProperty("time").GetDateTimeOffset();
            TestAssert.Equal("mode.click", entry.GetProperty("eventName").GetString());
            var details = entry.GetProperty("details");
            TestAssert.Equal(message, details.GetProperty("message").GetString());
            TestAssert.Equal(1, details.GetProperty("index").GetInt32());
            TestAssert.True(details.GetProperty("allowed").GetBoolean());
        }
        var copy = Path.Combine(directory, "copied.log");
        File.Copy(log.FilePath, copy);
        TestAssert.Equal(lines[0], File.ReadAllLines(copy).Single());
        TestAssert.True(log.Write("view.sync"));
        lines = File.ReadAllLines(log.FilePath);
        TestAssert.Equal(2, lines.Length);
        using var second = JsonDocument.Parse(lines[1]);
        TestAssert.Equal("view.sync", second.RootElement.GetProperty("eventName").GetString());
        TestAssert.Equal(JsonValueKind.Null, second.RootElement.GetProperty("details").ValueKind);
        _ = second.RootElement.GetProperty("time").GetDateTimeOffset();
        TestAssert.True(log.Error is null);
    }

    private static void DevLogSessionsDoNotOverwrite()
    {
        var directory = NewDirectory();
        var first = CreateLog(directory);
        TestAssert.True(first.Write("first.session"));
        var original = File.ReadAllText(first.FilePath);
        var second = CreateLog(directory);
        TestAssert.True(first.FilePath != second.FilePath);
        TestAssert.True(second.Write("second.session"));
        TestAssert.Equal(original, File.ReadAllText(first.FilePath));
        TestAssert.Equal(2, Directory.GetFiles(directory, "*.log").Length);
        using var json = JsonDocument.Parse(File.ReadAllLines(second.FilePath).Single());
        TestAssert.Equal("second.session", json.RootElement.GetProperty("eventName").GetString());
    }

    private static void DevLogRejectsRelativeDirectory()
    {
        var directory = NewDirectory();
        var relative = Path.GetRelativePath(TestData.WorkspacePath("."), directory);
        var log = DevDiagnosticLog.TryCreate(relative, out var error);
        TestAssert.True(log is null);
        TestAssert.True(!string.IsNullOrWhiteSpace(error));
        TestAssert.True(!Directory.Exists(directory));
    }

    private static void DevLogReportsUnwritableDirectory()
    {
        var directory = NewDirectory();
        Directory.CreateDirectory(directory);
        var blocker = Path.Combine(directory, "blocked");
        File.WriteAllText(blocker, "keep this fixture");
        var log = DevDiagnosticLog.TryCreate(Path.Combine(blocker, "logs"), out var error);
        TestAssert.True(log is null);
        TestAssert.True(!string.IsNullOrWhiteSpace(error));
        TestAssert.Equal("keep this fixture", File.ReadAllText(blocker));
        TestAssert.Equal(1, Directory.GetFileSystemEntries(directory).Length);
    }

    private static void DevLogReportsInvalidDirectory()
    {
        var directory = Path.Combine(NewDirectory(), "invalid\0directory");
        var log = DevDiagnosticLog.TryCreate(directory, out var error);
        TestAssert.True(log is null);
        TestAssert.True(!string.IsNullOrWhiteSpace(error));
    }

    private static void DevLogWriteFailureStopsInstance()
    {
        var log = CreateLog(NewDirectory());
        TestAssert.True(log.Write("before.failure"));
        var original = File.ReadAllText(log.FilePath);
        using (var blocker = new FileStream(log.FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            TestAssert.True(!log.Write("blocked.write"));
        var error = log.Error;
        TestAssert.True(!string.IsNullOrWhiteSpace(error));
        TestAssert.True(!log.Write("after.unlock"));
        TestAssert.Equal(error, log.Error);
        TestAssert.Equal(original, File.ReadAllText(log.FilePath));
    }

    private static void DevLogWriteFailureNotifiesOnce()
    {
        var log = CreateLog(NewDirectory());
        var notifications = 0;
        string? observedError = null;
        log.Failed += () =>
        {
            observedError = log.Error;
            TestAssert.True(!string.IsNullOrWhiteSpace(observedError));
            notifications++;
        };
        TestAssert.True(log.Write("before.failure"));
        TestAssert.Equal(0, notifications);
        using (var blocker = new FileStream(log.FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            TestAssert.True(!log.Write("first.failure"));
            TestAssert.Equal(1, notifications);
            TestAssert.Equal(log.Error, observedError);
            TestAssert.True(!log.Write("repeated.failure"));
        }
        TestAssert.True(!log.Write("after.unlock"));
        TestAssert.Equal(1, notifications);
        TestAssert.Equal(observedError, log.Error);
    }

    private static void DevLogConcurrentWritesRemainValidJson()
    {
        var log = CreateLog(NewDirectory());
        Parallel.For(0, 24, index => TestAssert.True(log.Write("thread.write", new { index })));
        var lines = File.ReadAllLines(log.FilePath);
        TestAssert.Equal(24, lines.Length);
        var indexes = new HashSet<int>();
        foreach (var line in lines)
        {
            using var json = JsonDocument.Parse(line);
            TestAssert.Equal("thread.write", json.RootElement.GetProperty("eventName").GetString());
            indexes.Add(json.RootElement.GetProperty("details").GetProperty("index").GetInt32());
        }
        TestAssert.True(indexes.SetEquals(Enumerable.Range(0, 24)));
        TestAssert.True(log.Error is null);
    }

    private static string NewDirectory() => TestData.WorkspacePath(Path.Combine(
        ".test-data", "dev-diagnostics", Guid.NewGuid().ToString("N")));

    private static DevDiagnosticLog CreateLog(string directory)
    {
        var log = DevDiagnosticLog.TryCreate(directory, out var error);
        TestAssert.True(log is not null);
        TestAssert.True(error is null);
        return log!;
    }
}
