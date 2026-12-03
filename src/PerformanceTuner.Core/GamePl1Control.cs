namespace PerformanceTuner.Core;

public sealed record GamePlValues(int Pl1, int Pl2, int Pl4);
public sealed record GamePlWindowState(string Id, GamePlValues Values);
public interface IGamePl1Window
{
    GamePlWindowState Read();
    GamePlWindowState ReadForRestore() => Read();
    void SetPl1(GamePlWindowState expected, int target);
}
public sealed class GamePl1NotWrittenException(string message) : InvalidOperationException(message);
public sealed record GamePl1Observation(string Phase, DateTimeOffset Utc, GamePlWindowState? Window, GamePlValues? Firmware, string? ReadError = null)
{
    public GamePl1OperationTiming? UiReadTiming { get; init; }
    public GamePl1OperationTiming? FirmwareReadTiming { get; init; }
}
public sealed record GamePl1Result(bool WorkStarted, bool Cancelled, bool WriteAttempted, RecoveryResult Recovery, string? Error)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GamePl1RunRecord? Record { get; init; }
    public IReadOnlyList<GamePl1WriteTiming>? WriteTimings { get; init; }
}

public sealed class GamePl1Control(IGamePl1Window window, Func<GamePlValues> readFirmware, TimeProvider? timeProvider = null)
{
    public async Task<GamePl1Result> RunAsync(Func<CancellationToken, Task> work, Action<GamePl1Observation> record, CancellationToken token)
    {
        var time = timeProvider ?? TimeProvider.System;
        var writes = new List<GamePl1WriteTiming>();
        var limit = TimeSpan.FromSeconds(2);
        var interval = TimeSpan.FromMilliseconds(100);
        bool attempted = false, owned = false, started = false, recheckForCleanup = false;
        string? error = null;
        var recovery = new RecoveryResult(RecoveryStatus.NotAttempted);
        GamePlWindowState? original = null, temporary = null;
        T Read<T>(Func<T> read, out GamePl1OperationTiming? timing)
        {
            var startUtc = time.GetUtcNow();
            long start = time.GetTimestamp();
            try { return read(); }
            finally
            {
                long end = time.GetTimestamp();
                timing = new(startUtc, time.GetUtcNow(), start, end, time.TimestampFrequency);
            }
        }
        long Write(string phase, GamePlWindowState expected, int target)
        {
            var startUtc = time.GetUtcNow();
            long start = time.GetTimestamp();
            try { window.SetPl1(expected, target); }
            finally
            {
                long end = time.GetTimestamp();
                writes.Add(new(phase, target, new(startUtc, time.GetUtcNow(), start, end, time.TimestampFrequency)));
            }
            return writes[^1].Timing.EndTimestamp;
        }
        GamePl1Observation Observe(string phase, Func<GamePlWindowState>? readWindow = null)
        {
            var utc = time.GetUtcNow();
            GamePlWindowState? ui = null;
            GamePlValues? firmware = null;
            GamePl1OperationTiming? uiTiming = null, firmwareTiming = null;
            string? readError = null;
            try
            {
                ui = Read(readWindow ?? window.Read, out uiTiming);
                firmware = Read(readFirmware, out firmwareTiming);
            }
            catch (Exception e)
            {
                var source = ui is null ? "官方界面" : "固件";
                readError = $"{phase} 读取{source}失败（{e.GetType().Name}，0x{e.HResult:X8}）：{e.Message}";
            }
            return new(phase, utc, ui, firmware, readError) { UiReadTiming = uiTiming, FirmwareReadTiming = firmwareTiming };
        }
        void Save(GamePl1Observation entry)
        {
            try { record(entry); }
            catch (Exception e) { throw new IOException($"{entry.Phase} 保存读数失败（{e.GetType().Name}，0x{e.HResult:X8}）：{e.Message}", e); }
        }
        void Note(string message) => error = error is null ? message : $"{error}；{message}";
        async Task<(GamePl1Observation Last, bool Confirmed)> Confirm(string phase, GamePlWindowState previous,
            GamePlWindowState target, long writeEnd, bool restoring)
        {
            while (true)
            {
                var observation = Observe(phase);
                bool matched = observation.ReadError is null && observation.Window == target && observation.Firmware == target.Values;
                bool observedInTime = time.GetElapsedTime(writeEnd) <= limit;
                if (!restoring)
                {
                    // Even a late match establishes cleanup ownership before a journal failure can interrupt control.
                    owned = matched;
                    recheckForCleanup = observation.ReadError != null;
                    Save(observation);
                }
                else
                {
                    try { Save(observation); } catch (Exception e) { Note(e.Message); }
                }
                var elapsed = time.GetElapsedTime(writeEnd);
                if (matched) return (observation, restoring ? observedInTime : elapsed <= limit);
                if (observation.ReadError != null || observation.Window?.Id != target.Id
                    || observation.Window.Values != previous.Values && observation.Window.Values != target.Values
                    || observation.Firmware != previous.Values && observation.Firmware != target.Values
                    || elapsed >= limit)
                    return (observation, false);
                var remaining = limit - elapsed;
                await Task.Delay(remaining < interval ? remaining : interval, time, CancellationToken.None).ConfigureAwait(false);
                if (time.GetElapsedTime(writeEnd) > limit) return (observation, false);
            }
        }
        try
        {
            token.ThrowIfCancellationRequested();
            var before = Observe("before"); Save(before);
            if (before.ReadError is { } baselineError) throw new InvalidOperationException(baselineError);
            original = before.Window!;
            if (original.Values != new GamePlValues(80, 80, 165) || before.Firmware != original.Values)
                throw new InvalidOperationException("官方窗口与固件未共同确认游戏档原值 80/80/165，未调节。");
            temporary = original with { Values = original.Values with { Pl1 = 75 } };
            token.ThrowIfCancellationRequested();
            attempted = true;
            long writeEnd;
            try { writeEnd = Write("applied", original, temporary.Values.Pl1); }
            catch (GamePl1NotWrittenException) { attempted = false; throw; }

            // Cancellation after dispatch still permits bounded confirmation and restoration, but never starts work.
            var applied = await Confirm("applied", original, temporary, writeEnd, false).ConfigureAwait(false);
            if (applied.Last.ReadError is { } readError) throw new InvalidOperationException(readError);
            if (!applied.Confirmed) throw new InvalidOperationException("调低后档案或两路读数未在2秒内确认，不运行负载。");
            token.ThrowIfCancellationRequested();
            started = true;
            await work(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception e) { Note(e.Message); }
        finally
        {
            if (attempted && !owned) recovery = new(RecoveryStatus.Failed, "调节结果不明，请核对官方界面；未强制写回。");
            if (owned || recheckForCleanup)
            {
                try
                {
                    var current = Observe("before-restore", owned ? window.ReadForRestore : window.Read);
                    // A journal error must not bypass a restoration whose ownership has already been established.
                    try { Save(current); } catch (Exception e) { Note(e.Message); }
                    if (current.ReadError is { } cleanupError)
                        recovery = new(RecoveryStatus.Failed, cleanupError);
                    else if (current.Window != temporary || current.Firmware != temporary!.Values)
                        recovery = new(RecoveryStatus.Conflict, "档案或功耗设置已改变，保留当前值。");
                    else
                    {
                        long writeEnd = Write("restored", temporary, original!.Values.Pl1);
                        var restored = await Confirm("restored", temporary, original, writeEnd, true).ConfigureAwait(false);
                        recovery = restored.Confirmed ? new(RecoveryStatus.Restored)
                            : new(RecoveryStatus.Failed, restored.Last.ReadError ?? "恢复后界面与固件未在2秒内同时回到原值。");
                    }
                }
                catch (GamePl1NotWrittenException e) { recovery = new(RecoveryStatus.Conflict, e.Message); }
                catch (Exception e) { recovery = new(RecoveryStatus.Failed, e.Message); }
            }
        }
        return new(started, token.IsCancellationRequested, attempted, recovery, error) { WriteTimings = writes.ToArray() };
    }
}
