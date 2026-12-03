using System.Text.Json;
using PerformanceTuner.Core;
using PerformanceTuner.CpuControl.Windows;

namespace PerformanceTuner.Core.Tests;

internal static class GamePl1ControlTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases =>
    [
        (nameof(GamePl1DetachedContentRejoinsOriginalFrame), GamePl1DetachedContentRejoinsOriginalFrame),
        (nameof(GamePl1DetachedContentNeedsItsOwnEmptyFrame), GamePl1DetachedContentNeedsItsOwnEmptyFrame),
        (nameof(GamePl1DetachedContentTimeoutDoesNotReadOrWrite), GamePl1DetachedContentTimeoutDoesNotReadOrWrite),
        (nameof(GamePl1MinimizedOnInterruptedWorkRestores), GamePl1MinimizedOnInterruptedWorkRestores),
        (nameof(GamePl1RechecksUserValuesAfterShowingWindow), GamePl1RechecksUserValuesAfterShowingWindow),
        (nameof(GamePl1UnknownWriteDoesNotShowMinimizedWindow), GamePl1UnknownWriteDoesNotShowMinimizedWindow),
        (nameof(GamePl1WaitsForTheOriginalSpcPage), GamePl1WaitsForTheOriginalSpcPage),
        (nameof(GamePl1WaitsForSpcHeaderAndUnitsAfterProfileAppears), GamePl1WaitsForSpcHeaderAndUnitsAfterProfileAppears),
        (nameof(GamePl1WindowReplacementBlocksShowingOrReading), GamePl1WindowReplacementBlocksShowingOrReading),
        (nameof(GamePl1ShowRequestCanFailOrTimeOut), GamePl1ShowRequestCanFailOrTimeOut),
        (nameof(GamePl1DelayedEcConfirmationStartsWorkAndRestores), GamePl1DelayedEcConfirmationStartsWorkAndRestores),
        (nameof(GamePl1DelayedRestoreWaitsForBothReadbacks), GamePl1DelayedRestoreWaitsForBothReadbacks),
        (nameof(GamePl1ConfirmationTimeoutIsBounded), GamePl1ConfirmationTimeoutIsBounded),
        (nameof(GamePl1DeadlineStartsWhenWriteReturns), GamePl1DeadlineStartsWhenWriteReturns),
        (nameof(GamePl1ConfirmationRejectsExternalChanges), GamePl1ConfirmationRejectsExternalChanges),
        (nameof(GamePl1CancellationDuringConfirmationStillRestores), GamePl1CancellationDuringConfirmationStillRestores),
        (nameof(GamePl1LateMatchOnlyEstablishesCleanupOwnership), GamePl1LateMatchOnlyEstablishesCleanupOwnership),
        (nameof(GamePl1DelayedReadErrorOnlyRechecksForCleanup), GamePl1DelayedReadErrorOnlyRechecksForCleanup),
        (nameof(GamePl1DelayedMatchJournalFailureStillRestores), GamePl1DelayedMatchJournalFailureStillRestores),
        (nameof(GamePl1RestoreTimeoutIsNotSuccess), GamePl1RestoreTimeoutIsNotSuccess),
        (nameof(GamePl1TimerOverrunDoesNotStartAnotherRead), GamePl1TimerOverrunDoesNotStartAnotherRead),
        (nameof(GamePl1TimingSeparatesCallsFromJournalGaps), GamePl1TimingSeparatesCallsFromJournalGaps),
        (nameof(GamePl1FailedWritesKeepTiming), GamePl1FailedWritesKeepTiming),
        (nameof(GamePl1FailedReadsKeepOnlyStartedCallTimings), GamePl1FailedReadsKeepOnlyStartedCallTimings),
        (nameof(GamePl1RestoreJournalDelayCannotEraseConfirmation), GamePl1RestoreJournalDelayCannotEraseConfirmation),
        (nameof(GamePl1PendingUiAndEcTransitionsAreAllowed), GamePl1PendingUiAndEcTransitionsAreAllowed),
        (nameof(GamePl1SlowReadsShareTheConfirmationDeadline), GamePl1SlowReadsShareTheConfirmationDeadline),
        (nameof(GamePl1NotWrittenAttemptKeepsTiming), GamePl1NotWrittenAttemptKeepsTiming),
        (nameof(GamePl1NormalRestoresAndReadsBoth), GamePl1NormalRestoresAndReadsBoth),
        (nameof(GamePl1StopRestoresBeforeReturning), GamePl1StopRestoresBeforeReturning),
        (nameof(GamePl1StopAfterDispatchStillVerifiesAndRestores), GamePl1StopAfterDispatchStillVerifiesAndRestores),
        (nameof(GamePl1ExternalWindowOrFirmwareChangeBlocksRestore), GamePl1ExternalWindowOrFirmwareChangeBlocksRestore),
        (nameof(GamePl1UncertainWriteNeverStartsWorkOrOverwrites), GamePl1UncertainWriteNeverStartsWorkOrOverwrites),
        (nameof(GamePl1PreconditionsAndBeforeWriteStopIssueNoWrite), GamePl1PreconditionsAndBeforeWriteStopIssueNoWrite),
        (nameof(GamePl1RestoreRequiresBothReadbacks), GamePl1RestoreRequiresBothReadbacks),
        (nameof(GamePl1ReadbackRecordFailureStillRestores), GamePl1ReadbackRecordFailureStillRestores),
        (nameof(GamePl1LostAppliedReadOnlyRechecksForCleanup), GamePl1LostAppliedReadOnlyRechecksForCleanup),
        (nameof(GamePl1LostReadCannotOverwriteChangedFirmwareOrWindow), GamePl1LostReadCannotOverwriteChangedFirmwareOrWindow)
    ];

    private sealed class Device : IGamePl1Window
    {
        internal GamePlWindowState Ui = new("G1:window1", new(80,80,165));
        internal GamePlValues Ec = new(80,80,165);
        internal readonly List<int> Writes = [];
        internal readonly TestClock Clock = new();
        internal Action<int>? AfterWrite;
        internal Action? BeforeWrite;
        internal Func<GamePlWindowState>? ReadUi;
        internal Func<GamePlWindowState>? RestoreUi;
        internal bool Minimized;
        internal int Shows;
        internal Func<GamePlValues>? ReadEc;
        internal readonly List<GamePl1Observation> Journal = [];
        public GamePlWindowState Read() => Minimized ? throw new InvalidOperationException("SPC 已最小化。") : ReadUi?.Invoke() ?? Ui;
        public GamePlWindowState ReadForRestore()
        {
            if (RestoreUi != null) return RestoreUi();
            if (Minimized) { Minimized = false; Shows++; }
            return Read();
        }
        public void SetPl1(GamePlWindowState expected, int target)
        {
            BeforeWrite?.Invoke();
            if (Ui != expected) throw new GamePl1NotWrittenException("changed");
            Writes.Add(target); Ui = Ui with { Values = Ui.Values with { Pl1 = target } }; Ec = Ui.Values;
            AfterWrite?.Invoke(target);
        }
        internal GamePl1Result Run(Func<CancellationToken,Task>? work=null, CancellationToken token=default, Action<GamePl1Observation>? save=null) =>
            new GamePl1Control(this, () => ReadEc?.Invoke() ?? Ec, Clock).RunAsync(work ?? (_ => Task.CompletedTask), save ?? Journal.Add, token).GetAwaiter().GetResult();
    }
    private static void GamePl1DetachedContentRejoinsOriginalFrame()
    {
        using var failed = Snapshot("windows-after-failure.json");
        using var reopened = Snapshot("windows-after-manual.json");
        var frame = failed.RootElement.GetProperty("frame");
        var child = failed.RootElement.GetProperty("boundChild");
        var after = reopened.RootElement;
        var original = new OfficialPlWindowIdentity(child.GetProperty("hwnd").GetInt32(), frame.GetProperty("hwnd").GetInt32(),
            child.GetProperty("processId").GetInt32(), 0x1DD8250F128929F, (frame.GetProperty("processId").GetInt32(), 1));
        var detached = new OfficialPlWindowTree(original.Window, original.Pid, child.GetProperty("root").GetInt32(),
            child.GetProperty("dwmCloaked").GetInt32() == 0, child.GetProperty("minimized").GetBoolean(), child.GetProperty("visible").GetBoolean());
        var attached = detached with { Root = after.GetProperty("childRoot").GetInt32(), RootOnDesktop = true };
        var hostOnDesktop = frame.GetProperty("visible").GetBoolean() && frame.GetProperty("dwmCloaked").GetInt32() == 0;
        var parent = child.GetProperty("parent").ValueKind == JsonValueKind.Null ? 0 : child.GetProperty("parent").GetInt32();
        var firstCore = failed.RootElement.GetProperty("firstCoreNowUnderBoundFrame");
        foreach (bool initiallyMinimized in new[] { frame.GetProperty("minimized").GetBoolean(), false })
        {
            var d = new Device();
            int pages = 0;
            d.RestoreUi = () => original.ReadForRestore(() =>
            {
                var tree = d.Clock.Milliseconds < 200 ? detached : attached;
                var handle = tree.LocateFrame(original, host => (host == original.Frame && hostOnDesktop, parent,
                    firstCore.ValueKind == JsonValueKind.Null ? 0 : firstCore.GetInt32()));
                if (handle == 0) throw new InvalidOperationException("快照中的原窗口被定位器排除了。");
                return tree.AtFrame(handle, original.Created,
                    hwnd => { TestAssert.Equal(original.Frame, hwnd); return initiallyMinimized && d.Shows == 0; },
                    hwnd => { TestAssert.Equal(original.Frame, hwnd); return (frame.GetProperty("processId").GetInt32(), 1); });
            }, host => { TestAssert.Equal((nint)after.GetProperty("frame").GetInt32(), host); d.Shows++; return true; }, _ =>
            {
                TestAssert.True(d.Clock.Milliseconds >= 200);
                pages++;
                TestAssert.Equal((nint)after.GetProperty("firstCoreNowUnderBoundFrame").GetInt32(), original.Window);
                return d.Ui;
            }, d.Clock, delay => d.Clock.Milliseconds += (long)delay.TotalMilliseconds);
            var result = d.Run();
            if (result.Recovery.Status != RecoveryStatus.Restored) throw new Exception(result.Recovery.ToString());
            TestAssert.Equal(initiallyMinimized ? 1 : 0, d.Shows);
            TestAssert.Equal(1, pages);
            TestAssert.True(d.Writes.SequenceEqual([75, 80]) && d.Journal[^1].Firmware == new GamePlValues(80, 80, 165));
        }

        static JsonDocument Snapshot(string name)
        {
            using var file = typeof(GamePl1ControlTests).Assembly.GetManifestResourceStream(name)!;
            return JsonDocument.Parse(file);
        }
    }

    private static void GamePl1DetachedContentNeedsItsOwnEmptyFrame()
    {
        var original = new OfficialPlWindowIdentity(0x210BA2, 0x2603EE, 18880, 0x1DD8250F128929F, (18640, 1));
        var tree = new OfficialPlWindowTree(original.Window, original.Pid, original.Window, false, false, true);
        (bool, nint, nint) Empty(nint host) => (host == original.Frame, 0, 0);
        TestAssert.Equal((nint)0, tree.LocateFrame(null, Empty));
        TestAssert.Equal((nint)0, tree.LocateFrame(original, _ => (false, 0, 0)));
        TestAssert.Equal((nint)0, tree.LocateFrame(original, _ => (true, 9, 0)));
        TestAssert.Equal((nint)0, tree.LocateFrame(original, _ => (true, 0, 9)));
        TestAssert.Equal((nint)0, tree.LocateFrame(original with { Window = 9 }, Empty));
        TestAssert.Equal((nint)0, tree.LocateFrame(original with { Pid = 9 }, Empty));
        TestAssert.Equal((nint)0, (tree with { Root = 9 }).LocateFrame(original, Empty));
        TestAssert.Equal((nint)0, (tree with { Root = original.Frame, RootMinimized = true, RootOnDesktop = true }).LocateFrame(null, Empty));
        TestAssert.Equal(original.Frame, tree.LocateFrame(original, Empty));
    }

    private static void GamePl1DetachedContentTimeoutDoesNotReadOrWrite()
    {
        var d = new Device();
        var original = new OfficialPlWindowIdentity(11, 22, 33, 44, (55, 66));
        int firmwareReads = 0;
        d.ReadEc = () => { firmwareReads++; return d.Ec; };
        d.RestoreUi = () => original.ReadForRestore(() => new(original, d.Shows == 0, original.Window),
            _ => { d.Shows++; return true; }, _ => throw new Exception("原内容尚未挂回"),
            d.Clock, delay => d.Clock.Milliseconds += (long)delay.TotalMilliseconds);
        var result = d.Run();
        TestAssert.Equal(RecoveryStatus.Failed, result.Recovery.Status);
        TestAssert.Equal(2000L, d.Clock.Milliseconds);
        TestAssert.Equal(1, d.Shows);
        TestAssert.Equal(2, firmwareReads);
        TestAssert.True(d.Writes.SequenceEqual([75]));
    }

    private static void GamePl1MinimizedOnInterruptedWorkRestores()
    {
        var d = new Device();
        var result = d.Run(_ => { d.Minimized = true; throw new InvalidOperationException("交流供电不可用"); });
        TestAssert.Equal(RecoveryStatus.Restored, result.Recovery.Status);
        TestAssert.Equal("交流供电不可用", result.Error);
        TestAssert.Equal(1, d.Shows);
        TestAssert.True(d.Writes.SequenceEqual([75, 80]));
        TestAssert.True(d.Journal[^1].Window?.Values == new GamePlValues(80, 80, 165) && d.Journal[^1].Firmware == d.Journal[^1].Window!.Values);
    }

    private static void GamePl1RechecksUserValuesAfterShowingWindow()
    {
        var d = new Device();
        var result = d.Run(_ => { d.Minimized = true; d.Ec = d.Ec with { Pl2 = 70 }; return Task.CompletedTask; });
        TestAssert.Equal(RecoveryStatus.Conflict, result.Recovery.Status);
        TestAssert.Equal(1, d.Shows);
        TestAssert.True(d.Writes.SequenceEqual([75]));
    }

    private static void GamePl1UnknownWriteDoesNotShowMinimizedWindow()
    {
        var d = new Device();
        d.AfterWrite = _ => d.Minimized = true;
        var result = d.Run();
        TestAssert.True(!result.WorkStarted && result.Recovery.Status == RecoveryStatus.Failed);
        TestAssert.True(d.Minimized && d.Shows == 0 && d.Writes.SequenceEqual([75]));
    }

    private static void GamePl1WaitsForTheOriginalSpcPage()
    {
        var window = new OfficialPlWindowIdentity(11, 22, 33, 44, (55, 66));
        var page = new GamePlWindowState("original controls", new(75, 80, 165));
        foreach (var initiallyMinimized in new[] { false, true })
        {
            int requests = 0;
            var clock = new TestClock();
            var value = window.ReadForRestore(() => new(window, initiallyMinimized && clock.Milliseconds < 100, window.Frame),
                frame => { TestAssert.Equal((nint)22, frame); requests++; return true; },
                pending => !pending || clock.Milliseconds >= 300 ? page : null,
                clock, delay => clock.Milliseconds += (long)delay.TotalMilliseconds);
            TestAssert.Equal(page, value);
            TestAssert.Equal(initiallyMinimized ? 1 : 0, requests);
            TestAssert.Equal(initiallyMinimized ? 300L : 0L, clock.Milliseconds);
        }
    }

    private static void GamePl1WaitsForSpcHeaderAndUnitsAfterProfileAppears()
    {
        var window = new OfficialPlWindowIdentity(11, 22, 33, 44, (55, 66));
        var clock = new TestClock();
        int requests = 0;
        GamePlWindowState ReadPage(bool _)
        {
            OfficialSpcPage.RequireHeader(clock.Milliseconds >= 100 ? "SPC设置" : null);
            int pl1 = OfficialSpcPage.ReadWatts("长时功耗", "长时功耗", "75", clock.Milliseconds >= 200 ? "W" : null, 75d);
            return new("original controls", new(pl1, 80, 165));
        }
        var result = window.ReadForRestore(() => new(window, requests == 0, window.Frame), frame => { requests++; return true; },
            ReadPage, clock, delay => clock.Milliseconds += (long)delay.TotalMilliseconds);
        TestAssert.Equal(new GamePlValues(75, 80, 165), result.Values);
        TestAssert.Equal(1, requests);
        TestAssert.Equal(200L, clock.Milliseconds);
    }

    private static void GamePl1WindowReplacementBlocksShowingOrReading()
    {
        var original = new OfficialPlWindowIdentity(11, 22, 33, 44, (55, 66));
        foreach (var other in new[] { original with { Window = 9 }, original with { Frame = 9 },
            original with { Pid = 9 }, original with { Created = 9 }, original with { FrameOwner = (9, 66) }, original with { FrameOwner = (55, 9) } })
        foreach (var beforeRequest in new[] { true, false })
        {
            int requests = 0, pageReads = 0;
            bool rejected = false;
            try
            {
                original.ReadForRestore(() => new(beforeRequest || requests > 0 ? other : original, true, original.Window),
                    _ => { requests++; return true; }, _ => { pageReads++; return new("other", new(75, 80, 165)); },
                    new TestClock(), _ => throw new Exception("Unexpected wait"));
            }
            catch (InvalidOperationException) { rejected = true; }
            TestAssert.True(rejected && pageReads == 0);
            TestAssert.Equal(beforeRequest ? 0 : 1, requests);
        }
    }

    private static void GamePl1ShowRequestCanFailOrTimeOut()
    {
        var window = new OfficialPlWindowIdentity(11, 22, 33, 44, (55, 66));
        foreach (var requestAccepted in new[] { false, true })
        {
            int requests = 0;
            var clock = new TestClock();
            bool rejected = false;
            try
            {
                window.ReadForRestore(() => new(window, requests == 0, window.Frame), _ => { requests++; return requestAccepted; },
                    _ => null, clock, delay => clock.Milliseconds += (long)delay.TotalMilliseconds);
            }
            catch (InvalidOperationException) { rejected = true; }
            TestAssert.True(rejected && requests == 1);
            TestAssert.Equal(requestAccepted ? 2000L : 0L, clock.Milliseconds);
        }
    }

    private static void GamePl1DelayedEcConfirmationStartsWorkAndRestores()
    {
        var d = new Device();
        int reads = 0;
        d.ReadEc = () => ++reads == 2 ? new(80,80,165) : d.Ec;
        var result = d.Run();
        TestAssert.True(result.WorkStarted);
        TestAssert.True(result.Error is null && result.Recovery.Status == RecoveryStatus.Restored);
        TestAssert.True(d.Writes.SequenceEqual([75,80]));
        TestAssert.True(d.Journal.Where(o => o.Phase == "applied").Select(o => o.Firmware!.Pl1).SequenceEqual([80,75]));
    }
    internal sealed class TestClock : TimeProvider
    {
        internal long Milliseconds;
        internal readonly List<TimeSpan> Delays = [];
        internal Action? OnDelay;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(Milliseconds);
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            TestAssert.True(dueTime > TimeSpan.Zero && dueTime <= TimeSpan.FromMilliseconds(100));
            TestAssert.Equal(Timeout.InfiniteTimeSpan, period);
            Delays.Add(dueTime);
            Milliseconds += (long)dueTime.TotalMilliseconds;
            OnDelay?.Invoke();
            callback(state);
            return new CompletedTimer();
        }
        private sealed class CompletedTimer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();
            public void Dispose() { }
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private static void GamePl1DelayedRestoreWaitsForBothReadbacks()
    {
        var d = new Device(); int restoreReads = 0;
        d.ReadEc = () => d.Writes.Count == 2 && ++restoreReads <= 2 ? new(75,80,165) : d.Ec;
        var result = d.Run();
        TestAssert.True(result.WorkStarted && result.Recovery.Status == RecoveryStatus.Restored);
        TestAssert.True(d.Writes.SequenceEqual([75,80]));
        TestAssert.True(d.Journal.Where(o => o.Phase == "restored").Select(o => o.Firmware!.Pl1).SequenceEqual([75,75,80]));
        TestAssert.True(d.Clock.Delays.SequenceEqual(new[] { TimeSpan.FromMilliseconds(100),TimeSpan.FromMilliseconds(100) }));
    }

    private static void GamePl1ConfirmationTimeoutIsBounded()
    {
        foreach (bool cancelled in new[] { false,true })
        {
            var d = new Device(); using var stop = new CancellationTokenSource();
            d.ReadEc = () => new(80,80,165);
            if (cancelled) d.Clock.OnDelay = stop.Cancel;
            var result = d.Run(token:stop.Token);
            TestAssert.True(!result.WorkStarted && result.Cancelled == cancelled && result.Error is not null);
            TestAssert.Equal(RecoveryStatus.Failed, result.Recovery.Status);
            TestAssert.True(d.Writes.SequenceEqual([75]));
            TestAssert.Equal(2000L, d.Clock.Milliseconds);
            TestAssert.Equal(20, d.Clock.Delays.Count);
            TestAssert.Equal(21, d.Journal.Count(o => o.Phase == "applied"));
        }
    }

    private static void GamePl1DeadlineStartsWhenWriteReturns()
    {
        var d = new Device(); int reads = 0;
        d.AfterWrite = _ => d.Clock.Milliseconds += 5000;
        d.ReadEc = () => ++reads == 2 ? new(80,80,165) : d.Ec;
        var result = d.Run();
        TestAssert.True(result.WorkStarted && result.Error is null && result.Recovery.Status == RecoveryStatus.Restored);
        TestAssert.Equal(10100L, d.Clock.Milliseconds);
        TestAssert.Equal(1, d.Clock.Delays.Count);
    }

    private static void GamePl1ConfirmationRejectsExternalChanges()
    {
        foreach (var change in new Action<Device>[] {
            d => d.Ui = d.Ui with { Id = "reopened" },
            d => d.Ui = d.Ui with { Values = d.Ui.Values with { Pl1 = 74 } },
            d => d.Ui = d.Ui with { Values = d.Ui.Values with { Pl2 = 79 } },
            d => d.Ec = d.Ec with { Pl1 = 76 },
            d => d.Ec = d.Ec with { Pl4 = 164 } })
        {
            var d = new Device(); d.AfterWrite = _ => change(d);
            var result = d.Run();
            TestAssert.True(!result.WorkStarted && result.Error is not null && result.Recovery.Status != RecoveryStatus.Restored);
            TestAssert.True(d.Writes.SequenceEqual([75]) && d.Clock.Delays.Count == 0);
            TestAssert.Equal(1, d.Journal.Count(o => o.Phase == "applied"));
        }
    }

    private static void GamePl1CancellationDuringConfirmationStillRestores()
    {
        foreach (bool onDispatch in new[] { false,true })
        {
            var d = new Device(); using var stop = new CancellationTokenSource(); int reads = 0, restoreReads = 0;
            d.ReadEc = () => ++reads == 2 ? new(80,80,165)
                : d.Writes.Count == 2 && ++restoreReads == 1 ? new(75,80,165) : d.Ec;
            if (onDispatch) d.AfterWrite = _ => stop.Cancel(); else d.Clock.OnDelay = stop.Cancel;
            var result = d.Run(token:stop.Token);
            TestAssert.True(!result.WorkStarted && result.Cancelled && result.Recovery.Status == RecoveryStatus.Restored);
            TestAssert.True(d.Writes.SequenceEqual([75,80]));
            TestAssert.Equal(200L, d.Clock.Milliseconds);
        }
    }

    private static void GamePl1LateMatchOnlyEstablishesCleanupOwnership()
    {
        var d = new Device(); int reads = 0, restoreReads = 0;
        d.ReadEc = () =>
        {
            if (++reads == 2) d.Clock.Milliseconds += 2001;
            return d.Writes.Count == 2 && ++restoreReads == 1 ? new(75,80,165) : d.Ec;
        };
        var result = d.Run();
        TestAssert.True(!result.WorkStarted && result.Error is not null && result.Recovery.Status == RecoveryStatus.Restored);
        TestAssert.True(d.Writes.SequenceEqual([75,80]));
        TestAssert.Equal(2101L, d.Clock.Milliseconds);
        TestAssert.Equal(1, d.Journal.Count(o => o.Phase == "applied"));
    }

    private static void GamePl1DelayedReadErrorOnlyRechecksForCleanup()
    {
        var d = new Device(); int reads = 0;
        d.ReadEc = () => ++reads switch { 2 => new(80,80,165), 3 => throw new IOException("delayed read lost"), _ => d.Ec };
        var result = d.Run();
        TestAssert.True(!result.WorkStarted && result.Error!.Contains("delayed read lost") && result.Recovery.Status == RecoveryStatus.Restored);
        TestAssert.True(d.Writes.SequenceEqual([75,80]));
        TestAssert.Equal(5, reads);
        TestAssert.Equal(2, d.Journal.Count(o => o.Phase == "applied"));
    }

    private static void GamePl1DelayedMatchJournalFailureStillRestores()
    {
        var d = new Device(); int reads = 0;
        d.ReadEc = () => ++reads == 2 ? new(80,80,165) : d.Ec;
        var result = d.Run(save:o =>
        {
            d.Journal.Add(o);
            if (o.Phase == "applied" && o.Firmware?.Pl1 == 75 || o.Phase is "before-restore" or "restored")
                throw new IOException("journal unavailable");
        });
        TestAssert.True(!result.WorkStarted && result.Error!.Contains("journal unavailable") && result.Recovery.Status == RecoveryStatus.Restored);
        TestAssert.True(d.Writes.SequenceEqual([75,80]) && d.Journal.Last().Firmware == new GamePlValues(80,80,165));
    }

    private static void GamePl1RestoreTimeoutIsNotSuccess()
    {
        var d = new Device();
        d.ReadEc = () => d.Writes.Count == 2 ? new(75,80,165) : d.Ec;
        var result = d.Run();
        TestAssert.True(result.WorkStarted && result.Recovery.Status == RecoveryStatus.Failed);
        TestAssert.True(d.Writes.SequenceEqual([75,80]));
        TestAssert.Equal(2000L, d.Clock.Milliseconds);
        TestAssert.Equal(21, d.Journal.Count(o => o.Phase == "restored"));
    }

    private static void GamePl1TimerOverrunDoesNotStartAnotherRead()
    {
        var d = new Device(); int reads = 0;
        d.ReadEc = () => ++reads == 2 ? new(80,80,165) : d.Ec;
        d.Clock.OnDelay = () => d.Clock.Milliseconds += 2000;
        var result = d.Run();
        TestAssert.True(!result.WorkStarted && result.Recovery.Status == RecoveryStatus.Failed && d.Writes.SequenceEqual([75]));
        TestAssert.Equal(2, reads);
    }

    private static void GamePl1TimingSeparatesCallsFromJournalGaps()
    {
        var d = new Device();
        d.ReadUi = () => { d.Clock.Milliseconds += 7; return d.Ui; };
        d.ReadEc = () => { d.Clock.Milliseconds += 11; return d.Ec; };
        d.AfterWrite = _ => d.Clock.Milliseconds += 13;
        var result = d.Run(save:o => { d.Journal.Add(o); d.Clock.Milliseconds += 500; });
        TestAssert.True(result.WorkStarted && result.Recovery.Status == RecoveryStatus.Restored);
        foreach (var observation in d.Journal)
        {
            AssertTiming(observation.UiReadTiming!,7);
            AssertTiming(observation.FirmwareReadTiming!,11);
            TestAssert.Equal(observation.UiReadTiming!.EndTimestamp, observation.FirmwareReadTiming!.StartTimestamp);
        }
        TestAssert.Equal(0L, d.Journal[0].UiReadTiming!.StartTimestamp);
        TestAssert.Equal(531L, d.Journal[1].UiReadTiming!.StartTimestamp);
        TestAssert.True(result.WriteTimings!.Select(w => w.TargetPl1).SequenceEqual([75,80]));
        TestAssert.True(result.WriteTimings!.Select(w => w.Phase).SequenceEqual(new[] { "applied","restored" }));
        foreach (var write in result.WriteTimings!) AssertTiming(write.Timing,13);
    }

    private static void AssertTiming(GamePl1OperationTiming timing, long duration)
    {
        TestAssert.Equal(1000L, timing.TimestampFrequency);
        TestAssert.Equal(duration, timing.EndTimestamp - timing.StartTimestamp);
        TestAssert.Equal(DateTimeOffset.UnixEpoch.AddMilliseconds(timing.StartTimestamp), timing.StartUtc);
        TestAssert.Equal(DateTimeOffset.UnixEpoch.AddMilliseconds(timing.EndTimestamp), timing.EndUtc);
    }

    private static void GamePl1FailedWritesKeepTiming()
    {
        foreach (int failedTarget in new[] { 75,80 })
        {
            var d = new Device();
            d.AfterWrite = target => { d.Clock.Milliseconds += 31; if (target == failedTarget) throw new IOException("uncertain write"); };
            var result = d.Run();
            TestAssert.Equal(RecoveryStatus.Failed, result.Recovery.Status);
            TestAssert.Equal(failedTarget == 75 ? 1 : 2, result.WriteTimings!.Count);
            AssertTiming(result.WriteTimings.Last().Timing,31);
            TestAssert.Equal(failedTarget, result.WriteTimings.Last().TargetPl1);
            TestAssert.Equal(failedTarget != 75, result.WorkStarted);
        }
    }

    private static void GamePl1FailedReadsKeepOnlyStartedCallTimings()
    {
        foreach (bool failFirmware in new[] { false,true })
        {
            var d = new Device();
            d.ReadUi = () => { d.Clock.Milliseconds += 7; return failFirmware ? d.Ui : throw new IOException("UI read failed"); };
            d.ReadEc = () => { d.Clock.Milliseconds += 11; throw new IOException("EC read failed"); };
            var result = d.Run();
            TestAssert.True(!result.WorkStarted && !result.WriteAttempted && result.WriteTimings!.Count == 0);
            var observation = d.Journal.Single();
            AssertTiming(observation.UiReadTiming!,7);
            if (failFirmware) AssertTiming(observation.FirmwareReadTiming!,11);
            else TestAssert.True(observation.FirmwareReadTiming is null);
            TestAssert.True(observation.ReadError is not null);
        }
    }
    private static void GamePl1RestoreJournalDelayCannotEraseConfirmation()
    {
        var d = new Device();
        var result = d.Run(save:o =>
        {
            d.Journal.Add(o);
            if (o.Phase == "restored") { d.Clock.Milliseconds += 3000; throw new IOException("slow journal failure"); }
        });
        TestAssert.True(result.WorkStarted && result.Error!.Contains("slow journal failure"));
        TestAssert.Equal(RecoveryStatus.Restored,result.Recovery.Status);
        TestAssert.True(d.Writes.SequenceEqual([75,80]));
    }

    private static void GamePl1PendingUiAndEcTransitionsAreAllowed()
    {
        foreach (bool delayedUi in new[] { false,true })
        {
            var d = new Device(); int uiReads = 0, ecReads = 0;
            d.ReadUi = () => ++uiReads == 2 ? d.Ui with { Values = new(80,80,165) } : d.Ui;
            d.ReadEc = () => ++ecReads == 2 && !delayedUi ? new(80,80,165) : d.Ec;
            var result = d.Run();
            TestAssert.True(result.WorkStarted && result.Recovery.Status == RecoveryStatus.Restored && result.Error is null);
            TestAssert.Equal(1,d.Clock.Delays.Count);
            TestAssert.True(d.Writes.SequenceEqual([75,80]));
        }
    }

    private static void GamePl1SlowReadsShareTheConfirmationDeadline()
    {
        var d = new Device();
        d.ReadUi = () => { if (d.Writes.Count == 1) d.Clock.Milliseconds += 1100; return d.Ui; };
        d.ReadEc = () => { if (d.Writes.Count == 1) d.Clock.Milliseconds += 1100; return d.Ec; };
        var result = d.Run();
        TestAssert.True(!result.WorkStarted && result.Error is not null && result.Recovery.Status == RecoveryStatus.Restored);
        TestAssert.True(d.Writes.SequenceEqual([75,80]) && d.Clock.Delays.Count == 0);
        var applied = d.Journal.Single(o => o.Phase == "applied");
        AssertTiming(applied.UiReadTiming!,1100);
        AssertTiming(applied.FirmwareReadTiming!,1100);
    }

    private static void GamePl1NotWrittenAttemptKeepsTiming()
    {
        var d = new Device();
        d.BeforeWrite = () => { d.Clock.Milliseconds += 9; d.Ui = d.Ui with { Id = "different" }; };
        var result = d.Run();
        TestAssert.True(!result.WriteAttempted && !result.WorkStarted && d.Writes.Count == 0);
        TestAssert.Equal(RecoveryStatus.NotAttempted,result.Recovery.Status);
        AssertTiming(result.WriteTimings!.Single().Timing,9);
    }
    private static void GamePl1NormalRestoresAndReadsBoth()
    {
        var d=new Device(); var r=d.Run(_ => {TestAssert.Equal(75,d.Ec.Pl1);return Task.CompletedTask;});
        TestAssert.True(r.WorkStarted && !r.Cancelled && r.Error is null && r.Recovery.Status==RecoveryStatus.Restored);
        TestAssert.True(d.Writes.SequenceEqual([75,80]) && d.Journal.Last().Firmware==new GamePlValues(80,80,165));
    }
    private static void GamePl1StopRestoresBeforeReturning()
    {
        var d=new Device(); using var stop=new CancellationTokenSource();
        var r=d.Run(t=>{stop.Cancel();return Task.FromCanceled(t);},stop.Token);
        TestAssert.True(r.WorkStarted && r.Cancelled && r.Recovery.Status==RecoveryStatus.Restored && d.Ec.Pl1==80);
    }
    private static void GamePl1StopAfterDispatchStillVerifiesAndRestores()
    {
        var d=new Device(); using var stop=new CancellationTokenSource();d.AfterWrite=_=>stop.Cancel();
        var r=d.Run(token:stop.Token);TestAssert.True(r.Cancelled && !r.WorkStarted && r.Recovery.Status==RecoveryStatus.Restored && d.Writes.SequenceEqual([75,80]));
    }
    private static void GamePl1ExternalWindowOrFirmwareChangeBlocksRestore()
    {
        foreach(var change in new Action<Device>[] {d=>d.Ui=d.Ui with {Id="reopened"}, d=>d.Ec=d.Ec with {Pl2=79},d=>d.Ui=d.Ui with{Values=d.Ui.Values with{Pl1=74}}})
        {var d=new Device();var r=d.Run(_=>{change(d);return Task.CompletedTask;});TestAssert.True(r.WorkStarted && r.Recovery.Status==RecoveryStatus.Conflict && d.Writes.SequenceEqual([75]));}
    }
    private static void GamePl1UncertainWriteNeverStartsWorkOrOverwrites()
    {
        var d=new Device();d.AfterWrite=_=>throw new IOException("unknown submission");var r=d.Run();
        TestAssert.True(r.WriteAttempted && !r.WorkStarted && r.Recovery.Status==RecoveryStatus.Failed && d.Writes.SequenceEqual([75]));
    }
    private static void GamePl1PreconditionsAndBeforeWriteStopIssueNoWrite()
    {
        var d=new Device();d.Ec=d.Ec with{Pl4=150};var bad=d.Run();
        TestAssert.True(bad.Error is not null && !bad.WriteAttempted && !bad.WorkStarted && d.Writes.Count==0);
        var d2=new Device();using var stop=new CancellationTokenSource();var cancelled=d2.Run(token:stop.Token,save:_=>stop.Cancel());
        TestAssert.True(cancelled.Cancelled && cancelled.Recovery.Status==RecoveryStatus.NotAttempted && d2.Writes.Count==0);
    }
    private static void GamePl1RestoreRequiresBothReadbacks()
    {
        var d=new Device();d.AfterWrite=n=>{if(n==80)d.Ec=d.Ec with {Pl4=164};};var r=d.Run();
        TestAssert.True(r.Recovery.Status!=RecoveryStatus.Restored && d.Writes.SequenceEqual([75,80]));
    }
    private static void GamePl1ReadbackRecordFailureStillRestores()
    {
        var d=new Device();var r=d.Run(save:e=>{if(e.Phase=="applied")throw new IOException("journal failed");});
        TestAssert.True(!r.WorkStarted && r.Error is not null && r.Recovery.Status==RecoveryStatus.Restored && d.Writes.SequenceEqual([75,80]));
    }
    private static void GamePl1LostAppliedReadOnlyRechecksForCleanup()
    {
        foreach (bool failFirmware in new[] { false, true })
        {
            var d=new Device(); int reads=0;
            if (failFirmware) d.ReadEc=()=> ++reads==2 ? throw new IOException("injected") : d.Ec;
            else d.ReadUi=()=> ++reads==2 ? throw new IOException("injected") : d.Ui;
            var r=d.Run();
            TestAssert.True(r.WriteAttempted && !r.WorkStarted && !r.Cancelled && r.Recovery.Status==RecoveryStatus.Restored);
            TestAssert.True(d.Writes.SequenceEqual([75,80]) && r.Error!.Contains(failFirmware ? "固件" : "官方界面"));
            var applied=d.Journal.Single(e=>e.Phase=="applied");
            TestAssert.True(applied.Firmware is null && (failFirmware ? applied.Window?.Values.Pl1==75 : applied.Window is null));
            TestAssert.True(d.Journal.Last().Firmware==new GamePlValues(80,80,165));
        }
    }
    private static void GamePl1LostReadCannotOverwriteChangedFirmwareOrWindow()
    {
        for (int fault=0; fault<3; fault++)
        {
            var d=new Device(); int reads=0;
            d.ReadEc=()=>
            {
                if (++reads==2)
                {
                    if (fault==0) d.Ui=d.Ui with{Id="different"};
                    if (fault==1) d.Ec=d.Ec with{Pl2=79};
                    throw new IOException("first read lost");
                }
                if (reads==3 && fault==2) throw new IOException("still unavailable");
                return d.Ec;
            };
            var r=d.Run();
            TestAssert.True(!r.WorkStarted && r.WriteAttempted && d.Writes.SequenceEqual([75]));
            TestAssert.Equal(fault==2 ? RecoveryStatus.Failed : RecoveryStatus.Conflict,r.Recovery.Status);
            TestAssert.Equal(3,reads);
        }
    }
}
