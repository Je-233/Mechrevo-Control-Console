using System.Text.Json;
using System.Text.Json.Serialization;

namespace PerformanceTuner.Core;

public enum StorageStatus
{
    Success, NotFound, Corrupt, UnsupportedVersion, SourceMismatch, InvalidReference,
    InvalidPath, AlreadyExists, Conflict, Cancelled, Failed
}

public sealed record StoreResult(StorageStatus Status, string? Reason = null);
public sealed record StoreResult<T>(StorageStatus Status, T? Value = default, string? Reason = null);

public sealed class JsonStore
{
    // Pin writes to the source tree at compile time, even if the process starts elsewhere.
    public static readonly string AllowedWorkspaceRoot = BuildRoot();

    private static string BuildRoot([System.Runtime.CompilerServices.CallerFilePath] string file = "")
    {
        if (!Path.IsPathFullyQualified(file))
            throw new InvalidOperationException("Cannot determine the project directory from this build.");
        return Path.GetFullPath(@"..\..", Path.GetDirectoryName(file)!);
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true
    };
    private readonly string _outputs;
    private readonly ReportIdentity _identity;
    private readonly BenchmarkVersions _versions;
    private readonly string _revision;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonStore(string workspaceRoot, ReportIdentity currentIdentity,
        BenchmarkVersions benchmarkVersion, string capabilityRevision)
    {
        _outputs = OutputsPath(workspaceRoot);
        ArgumentNullException.ThrowIfNull(currentIdentity);
        ArgumentNullException.ThrowIfNull(benchmarkVersion);
        _identity = currentIdentity;
        _versions = benchmarkVersion;
        _revision = capabilityRevision;
        try { ValidatePaths(); }
        catch (StoreFault exception) { throw new ArgumentException(exception.Message, nameof(workspaceRoot), exception); }
    }

    public Task<StoreResult<ModeSettings>> LoadSettingsAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => ReadSettingsAsync(cancellationToken), cancellationToken);

    private async Task<ModeSettings> ReadSettingsAsync(CancellationToken token)
    {
        var settings = await ReadAsync<ModeSettings>(Path.Combine(_outputs, "settings.json"), token);
        await ValidateSettingsAsync(settings, token);
        return settings;
    }

    public Task<StoreResult> SaveSettingsAsync(ModeSettings settings, CancellationToken cancellationToken = default) =>
        WriteAsync(() => PublishAsync(Path.Combine(_outputs, "settings.json"), settings, true,
            (value, token) => ValidateSettingsAsync(value, token), cancellationToken,
            validateBackup: (value, token) => ValidateSettingsAsync(value, token, requireEligibleReferences: false)), cancellationToken);

    public Task<StoreResult<ModeSettings>> ClearEnabledIntentAsync(OperatingMode mode, Guid? expectedRunId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            if (!Enum.IsDefined(mode) || expectedRunId == Guid.Empty)
                throw new StoreFault(StorageStatus.InvalidPath, "Mode and expected run ID must be valid.");
            ValidateSource(_identity);
            var path = Path.Combine(_outputs, "settings.json");
            var originalBytes = await ReadBytesAsync(path, cancellationToken);
            var current = Deserialize<ModeSettings>(originalBytes);
            var configuration = current.Modes.Single(m => m.Mode == mode);
            if (configuration.EnabledRunId != expectedRunId)
                throw new StoreFault(StorageStatus.Conflict, "Enabled run ID changed; no intent was cleared.");
            if (expectedRunId is null)
            {
                await ValidateSettingsAsync(current, cancellationToken, requireEligibleReferences: false);
                var backup = Path.Combine(_outputs, "settings.previous.json");
                if (Exists(backup))
                    await ValidateSettingsAsync(await ReadAsync<ModeSettings>(backup, cancellationToken),
                        cancellationToken, requireEligibleReferences: false);
                var verifiedBytes = await ReadBytesAsync(path, cancellationToken);
                if (!originalBytes.SequenceEqual(verifiedBytes))
                    throw new StoreFault(StorageStatus.Conflict, "Settings changed during verification.");
                cancellationToken.ThrowIfCancellationRequested();
                return current;
            }
            var updated = current.WithMode(new(mode, configuration.CpuPowerLimitsW,
                configuration.GpuLockedClocksMHz, configuration.CoreOffsetMHz, enabledRunId: null));
            await PublishAsync(path, updated, true,
                (value, token) => ValidateSettingsAsync(value, token, requireEligibleReferences: false),
                cancellationToken, expectedPrevious: originalBytes);
            return updated;
        }, cancellationToken);

    public Task<StoreResult<RunReport>> LoadReportAsync(Guid runId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => ReadReportAsync(runId, cancellationToken), cancellationToken);

    public Task<StoreResult> SaveReportAsync(RunReport report, CancellationToken cancellationToken = default) =>
        WriteAsync(() =>
        {
            ArgumentNullException.ThrowIfNull(report);
            return PublishAsync(RecordPath("reports", report.Request.RunId), report, false,
                (value, _) =>
                {
                    if (value.FormatVersion != RunReport.CurrentFormatVersion)
                        throw new StoreFault(StorageStatus.UnsupportedVersion, "Legacy reports are read-only; only current-format reports can be saved.");
                    ValidateSource(value.Identity);
                    return Task.CompletedTask;
                }, cancellationToken);
        }, cancellationToken);

    public Task<StoreResult<RecoveryRecord>> LoadRecoveryAsync(Guid runId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => ReadRecoveryAsync(runId, cancellationToken), cancellationToken);

    public async Task<StoreResult> CheckRecoveryHistoryAsync(CancellationToken token = default)
    {
        var result = await ExecuteAsync(() => InspectRecoveryDirectoryAsync(_outputs, this, token), token);
        return result.Value ?? HistoryFailure(result.Status, "outputs/recovery", result.Reason);
    }

    public static async Task<StoreResult> CheckRecoveryHistoryWithoutSourceAsync(string workspaceRoot, CancellationToken token = default)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            var outputs = OutputsPath(workspaceRoot);
            ValidatePaths(outputs);
            return await InspectRecoveryDirectoryAsync(outputs, null, token);
        }
        catch (ArgumentException exception) { return HistoryFailure(StorageStatus.InvalidPath, "outputs/recovery", exception.Message); }
        catch (Exception exception) when (FailureStatus(exception) is { } status)
        { return HistoryFailure(status, "outputs/recovery", exception.Message); }
    }

    private static async Task<StoreResult> InspectRecoveryDirectoryAsync(string outputs, JsonStore? store, CancellationToken token)
    {
        var directory = Path.Combine(outputs, "recovery");
        if (File.Exists(outputs))
            return HistoryFailure(StorageStatus.InvalidPath, outputs, "输出目录被普通文件占用。");
        if (!Exists(directory)) return new(StorageStatus.Success);
        var issues = new List<StoreResult>();
        Task<ModeSettings>? settings = null;
        foreach (var path in Directory.EnumerateFileSystemEntries(directory, "*.json").Order(StringComparer.OrdinalIgnoreCase))
        {
            token.ThrowIfCancellationRequested();
            var name = Path.GetFileName(path);
            try
            {
                var previous = name.EndsWith(PreviousSuffix, StringComparison.OrdinalIgnoreCase);
                var stem = name[..^(previous ? PreviousSuffix.Length : ".json".Length)];
                if (stem.Length != 36 || !Guid.TryParseExact(stem, "D", out var id) || id == Guid.Empty)
                    throw new StoreFault(StorageStatus.InvalidPath, "文件名中的运行编号无效。");
                if (previous)
                {
                    if (!Exists(Path.Combine(directory, stem + ".json")))
                        throw new StoreFault(StorageStatus.NotFound, "只有上一次的备份，当前恢复记录缺失。");
                    continue;
                }
                if (store is null)
                    throw new StoreFault(StorageStatus.SourceMismatch, "没有可信来源，无法核对这条恢复记录的身份。");

                var record = await store.ReadRecoveryAsync(id, token);
                if (record.ConfirmedNoWrite || (ControlGuard.IsCleanRecovery(record.Result) && !string.IsNullOrWhiteSpace(record.OriginalState)))
                    continue;
                if (record.Result.Status != RecoveryStatus.NotAttempted || !string.IsNullOrWhiteSpace(record.Result.Reason))
                    throw new StoreFault(StorageStatus.Conflict, $"没有确认恢复到原状态（{record.Result.Status}）。{record.Result.Reason}");
                if (!string.IsNullOrWhiteSpace(record.AppliedState))
                {
                    settings ??= store.ReadSettingsAsync(token);
                    if (!(await settings).Modes.Any(mode => mode.Mode == record.Mode && mode.EnabledRunId == id))
                        throw new StoreFault(StorageStatus.InvalidReference, "有已应用状态，但当前设置没有启用本次推荐。");
                }
                else
                {
                    // 旧版拒绝重复编号也会生成空报告；正常收尾的原子替换还会留下写前快照。
                    var snapshotName = stem + PreviousSuffix;
                    var snapshot = await store.ReadAsync<RecoveryRecord>(Path.Combine(directory, snapshotName), token);
                    if (snapshot.RunId != id || snapshot.Mode != record.Mode || snapshot.Identity != record.Identity
                        || string.IsNullOrWhiteSpace(record.OriginalState) || snapshot.OriginalState != record.OriginalState
                        || snapshot.Result.Status != RecoveryStatus.NotAttempted || !string.IsNullOrWhiteSpace(snapshot.Result.Reason)
                        || !string.IsNullOrWhiteSpace(snapshot.AppliedState) || snapshot.ConfirmedNoWrite || snapshot.ReportInvalidReason is not null)
                        throw new StoreFault(StorageStatus.Conflict, $"{snapshotName} 不是本次运行的匹配写前快照。");
                    var report = await store.ReadReportAsync(id, token);
                    if (!IsLegacyNoWriteReport(report, record))
                        throw new StoreFault(StorageStatus.Conflict, "同编号的报告不能证明本次运行在写入前就已结束。");
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException && FailureStatus(exception) is { } status)
            { issues.Add(HistoryFailure(status, name, exception.Message)); }
        }
        token.ThrowIfCancellationRequested();
        return issues.Count == 0 ? new(StorageStatus.Success)
            : new(issues[0].Status, string.Join(Environment.NewLine, issues.Select(issue => issue.Reason)));
    }

    private static bool IsLegacyNoWriteReport(RunReport report, RecoveryRecord record) =>
        report.Request.Mode == record.Mode && report.Identity == record.Identity
        && report.Status is RunStatus.Stopped or RunStatus.Failed or RunStatus.Aborted
        && report.Recovery.Status == RecoveryStatus.NotAttempted && string.IsNullOrWhiteSpace(report.Recovery.Reason)
        && report.Measurements.Count == 0 && report.Retests.Count == 0 && report.RetestStatus == VerificationStatus.NotRun
        && string.IsNullOrWhiteSpace(report.RetestReason) && report.CpuRecommendation is null && report.GpuRecommendation is null
        && report.CombinationValidation is { Status: VerificationStatus.NotRun, CpuMeasurement: null, GpuMeasurement: null }
        && string.IsNullOrWhiteSpace(report.CombinationValidation.Reason);

    private static StoreResult HistoryFailure(StorageStatus status, string file, string? detail)
    {
        var reason = status switch
        {
            StorageStatus.NotFound => "缺少当前记录或核验所需的文件",
            StorageStatus.Corrupt => "记录内容损坏",
            StorageStatus.UnsupportedVersion => "不支持此记录格式",
            StorageStatus.SourceMismatch => "无法核对记录的来源或编号",
            StorageStatus.InvalidReference => "当前设置引用的报告或恢复记录未通过核验",
            StorageStatus.InvalidPath => "存储路径或文件名无效",
            StorageStatus.Conflict => "恢复状态未解决",
            StorageStatus.Cancelled => "检查已取消",
            _ => "读取失败"
        };
        return new(status, $"恢复历史 {file}：{reason}。{detail}");
    }

    public Task<StoreResult> SaveRecoveryAsync(RecoveryRecord record, CancellationToken cancellationToken = default) =>
        WriteAsync(() =>
        {
            ArgumentNullException.ThrowIfNull(record);
            return PublishAsync(RecordPath("recovery", record.RunId), record, true,
                (value, _) =>
                {
                    ValidateSource(value.Identity);
                    if (value.RunId != record.RunId || value.Mode != record.Mode)
                        throw new StoreFault(StorageStatus.SourceMismatch, "Recovery scope cannot change under an existing run ID.");
                    return Task.CompletedTask;
                }, cancellationToken, (previous, next) =>
                {
                    if (!string.IsNullOrEmpty(previous.OriginalState)
                        && !string.Equals(previous.OriginalState, next.OriginalState, StringComparison.Ordinal))
                        throw new StoreFault(StorageStatus.Conflict, "The first nonempty recovery OriginalState cannot change or be cleared.");
                });
        }, cancellationToken);

    private async Task<RunReport> ReadReportAsync(Guid runId, CancellationToken token)
    {
        var report = await ReadAsync<RunReport>(RecordPath("reports", runId), token);
        if (report.Request.RunId != runId) throw new StoreFault(StorageStatus.SourceMismatch, "Report run ID does not match its filename.");
        ValidateSource(report.Identity);
        return report;
    }

    private async Task<RecoveryRecord> ReadRecoveryAsync(Guid runId, CancellationToken token)
    {
        var record = await ReadAsync<RecoveryRecord>(RecordPath("recovery", runId), token);
        if (record.RunId != runId) throw new StoreFault(StorageStatus.SourceMismatch, "Recovery run ID does not match its filename.");
        ValidateSource(record.Identity);
        return record;
    }

    private void ValidateSource(ReportIdentity identity)
    {
        var problem = RecommendationEligibility.SourceProblem(identity, _identity, _versions, _revision);
        if (problem is not null) throw new StoreFault(StorageStatus.SourceMismatch, problem);
    }

    private async Task ValidateSettingsAsync(ModeSettings settings, CancellationToken token,
        bool requireEligibleReferences = true)
    {
        foreach (var mode in settings.Modes.Where(m => m.EnabledRunId.HasValue))
        {
            try
            {
                var report = await ReadReportAsync(mode.EnabledRunId!.Value, token);
                if (requireEligibleReferences)
                {
                    var eligibility = RecommendationEligibility.Validate(report, mode.Mode, _identity, _versions, _revision);
                    if (!eligibility.IsEligible) throw new StoreFault(StorageStatus.InvalidReference, eligibility.Reason!);
                }
                else if (report.Request.Mode != mode.Mode)
                    throw new StoreFault(StorageStatus.InvalidReference, "Enabled report mode does not match settings.");
                if (mode.CoreOffsetMHz != report.Request.CoreOffsetMHz
                    || !mode.CpuPowerLimitsW.SequenceEqual(report.Request.CpuPowerLimitsW)
                    || !mode.GpuLockedClocksMHz.SequenceEqual(report.Request.GpuLockedClocksMHz))
                    throw new StoreFault(StorageStatus.InvalidReference, "Enabled settings parameters differ from the report request.");
                var recovery = await ReadRecoveryAsync(mode.EnabledRunId.Value, token);
                if (requireEligibleReferences && recovery.ReportInvalidReason is not null)
                    throw new StoreFault(StorageStatus.InvalidReference, $"报告 {recovery.RunId:D} 已失效：{recovery.ReportInvalidReason}");
                if (recovery.Mode != mode.Mode || recovery.Identity != report.Identity
                    || string.IsNullOrWhiteSpace(recovery.OriginalState) || string.IsNullOrWhiteSpace(recovery.AppliedState)
                    || recovery.Result.Status is RecoveryStatus.Unavailable or RecoveryStatus.Conflict or RecoveryStatus.Failed
                    || !string.IsNullOrWhiteSpace(recovery.Result.Reason))
                    throw new StoreFault(StorageStatus.InvalidReference, "Enabled reference lacks a consistent original/applied recovery record.");
            }
            catch (Exception exception) when (exception is StoreFault or JsonException or ArgumentException
                or IOException or UnauthorizedAccessException)
            {
                throw new StoreFault(StorageStatus.InvalidReference, $"{mode.Mode} enabled reference rejected: {exception.Message}");
            }
        }
    }

    private async Task<T> ReadAsync<T>(string path, CancellationToken token) =>
        Deserialize<T>(await ReadBytesAsync(path, token));

    private async Task<byte[]> ReadBytesAsync(string path, CancellationToken token)
    {
        ValidatePaths();
        byte[] bytes;
        try { bytes = await File.ReadAllBytesAsync(path, token); }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        { throw new StoreFault(StorageStatus.NotFound, $"File does not exist: {path}"); }
        ValidatePaths();
        return bytes;
    }

    private static T Deserialize<T>(byte[] bytes)
    {
        using var document = JsonDocument.Parse(bytes);
        RejectDuplicateProperties(document.RootElement);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("FormatVersion", out var version)
            || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number))
            throw new StoreFault(StorageStatus.Corrupt, "FormatVersion is missing or invalid.");
        if (number != 1 && (typeof(T) != typeof(RunReport) || number != RunReport.CurrentFormatVersion))
            throw new StoreFault(StorageStatus.UnsupportedVersion, $"Unsupported format version: {number}.");
        return JsonSerializer.Deserialize<T>(bytes, Options)
            ?? throw new StoreFault(StorageStatus.Corrupt, "JSON document is null.");
    }

    private static void RejectDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new StoreFault(StorageStatus.Corrupt, $"Duplicate JSON property: {property.Name}.");
                RejectDuplicateProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) RejectDuplicateProperties(item);
    }

    private async Task PublishAsync<T>(string path, T value, bool replace,
        Func<T, CancellationToken, Task> validate, CancellationToken token, Action<T, T>? validateReplacement = null,
        byte[]? expectedPrevious = null, Func<T, CancellationToken, Task>? validateBackup = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        ValidatePaths();
        var exists = Exists(path);
        if (exists && !replace) throw new StoreFault(StorageStatus.AlreadyExists, "Reports are immutable; the run ID already exists.");
        if (!exists && expectedPrevious is not null)
            throw new StoreFault(StorageStatus.Conflict, "Settings disappeared before publication; no replacement was made.");
        await validate(value, token);
        byte[]? previous = null;
        var backup = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path) + PreviousSuffix);
        if (exists)
        {
            previous = await File.ReadAllBytesAsync(path, token);
            if (expectedPrevious is not null && !expectedPrevious.SequenceEqual(previous))
                throw new StoreFault(StorageStatus.Conflict, "Settings changed since the clear request was verified.");
            var oldValue = Deserialize<T>(previous);
            await validate(oldValue, token);
            validateReplacement?.Invoke(oldValue, value);
        }
        if (replace && Exists(backup)) await (validateBackup ?? validate)(await ReadAsync<T>(backup, token), token);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        await validate(Deserialize<T>(bytes), token);
        token.ThrowIfCancellationRequested();
        ValidatePaths();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        ValidatePaths();
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(bytes, token);
                await stream.FlushAsync(token);
                stream.Flush(flushToDisk: true);
            }
            var written = await ReadAsync<T>(temporary, token);
            await validate(written, token);
            token.ThrowIfCancellationRequested();
            ValidatePaths();
            if (exists)
            {
                if (Exists(backup)) await (validateBackup ?? validate)(await ReadAsync<T>(backup, token), token);
                var currentBytes = await File.ReadAllBytesAsync(path, token);
                if (!previous!.SequenceEqual(currentBytes))
                    throw new StoreFault(StorageStatus.Conflict, "Destination changed before publication; no replacement was made.");
                token.ThrowIfCancellationRequested();
                ValidatePaths();
                validateReplacement?.Invoke(Deserialize<T>(previous!), written);
                File.Replace(temporary, path, backup);
            }
            else File.Move(temporary, path, overwrite: false);
            // Publication is the commit point: later cancellation must not masquerade as an uncommitted write.
            ValidatePaths();
            if (expectedPrevious is not null)
            {
                var publishedBackupBytes = await File.ReadAllBytesAsync(backup, CancellationToken.None);
                if (!expectedPrevious.SequenceEqual(publishedBackupBytes))
                    throw new StoreFault(StorageStatus.Conflict, "Settings were replaced, but the backup does not match the previous contents.");
            }
            var publishedBytes = await File.ReadAllBytesAsync(path, CancellationToken.None);
            if (!bytes.SequenceEqual(publishedBytes))
                throw new StoreFault(StorageStatus.Conflict, "Published file changed during verification; backup is retained.");
            ValidatePaths();
            await validate(Deserialize<T>(publishedBytes), CancellationToken.None);
        }
        finally
        {
            try { ValidatePaths(); if (Exists(temporary)) File.Delete(temporary); }
            catch (Exception exception) when (exception is StoreFault or IOException or UnauthorizedAccessException) { }
        }
    }

    private async Task<StoreResult> WriteAsync(Func<Task> action, CancellationToken token)
    {
        var result = await ExecuteAsync(async () => { await action(); return true; }, token);
        return new(result.Status, result.Reason);
    }

    private async Task<StoreResult<T>> ExecuteAsync<T>(Func<Task<T>> action, CancellationToken token)
    {
        var entered = false;
        try
        {
            await _gate.WaitAsync(token);
            entered = true;
            token.ThrowIfCancellationRequested();
            ValidatePaths();
            return new(StorageStatus.Success, await action());
        }
        catch (Exception exception) when (FailureStatus(exception) is { } status)
        { return new(status, Reason: exception.Message); }
        finally { if (entered) _gate.Release(); }
    }

    private static StorageStatus? FailureStatus(Exception exception) => exception switch
    {
        StoreFault fault => fault.Status,
        OperationCanceledException => StorageStatus.Cancelled,
        JsonException or ArgumentException => StorageStatus.Corrupt,
        IOException or UnauthorizedAccessException or NotSupportedException => StorageStatus.Failed,
        _ => null
    };

    private const string PreviousSuffix = ".previous.json";

    private static string OutputsPath(string workspaceRoot)
    {
        if (!Path.IsPathFullyQualified(workspaceRoot)) throw new ArgumentException("Workspace must be absolute.", nameof(workspaceRoot));
        return Path.Combine(Path.TrimEndingDirectorySeparator(Path.GetFullPath(workspaceRoot)), "outputs");
    }

    private string RecordPath(string directory, Guid runId)
    {
        if (runId == Guid.Empty) throw new StoreFault(StorageStatus.InvalidPath, "Run ID must not be empty.");
        return Path.Combine(_outputs, directory, $"{runId:D}.json");
    }

    public static string NormalizeWritableWorkspacePath(string path)
    {
        if (!Path.IsPathFullyQualified(path)) throw new IOException("Absolute workspace path required.");
        string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (full.Equals(AllowedWorkspaceRoot, StringComparison.OrdinalIgnoreCase)) return full;
        if (!full.StartsWith(AllowedWorkspaceRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Path escapes the permitted workspace.");

        var first = full.AsSpan(AllowedWorkspaceRoot.Length + 1);
        int end = first.IndexOfAny(Path.DirectorySeparatorChar, ':');
        if (end >= 0) first = first[..end];
        if (first.TrimEnd(" .").Equals("Archive", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Archive is read-only.");
        return full;
    }

    private static bool Exists(string path)
    {
        try { _ = File.GetAttributes(path); return true; }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException) { return false; }
    }

    private void ValidatePaths() => ValidatePaths(_outputs);

    private static void ValidatePaths(string outputs)
    {
        try { _ = NormalizeWritableWorkspacePath(outputs); }
        catch (IOException exception) { throw new StoreFault(StorageStatus.InvalidPath, exception.Message); }
        for (var ancestor = new DirectoryInfo(outputs); ancestor is not null; ancestor = ancestor.Parent)
            RejectReparse(ancestor.FullName);
        if (Directory.Exists(outputs)) ValidateChildren(outputs);
    }

    private static void RejectReparse(string path)
    {
        if (Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new StoreFault(StorageStatus.InvalidPath, $"Reparse point is not allowed: {path}");
    }

    private static void ValidateChildren(string directory)
    {
        foreach (var child in Directory.EnumerateFileSystemEntries(directory))
        {
            RejectReparse(child);
            if ((File.GetAttributes(child) & FileAttributes.Directory) != 0) ValidateChildren(child);
        }
    }

    private sealed class StoreFault(StorageStatus status, string message) : Exception(message)
    {
        internal StorageStatus Status { get; } = status;
    }
}
