using System.IO;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuControl.Windows;

internal readonly record struct OfficialPlWindowTree(nint Window, int Pid, nint Root, bool RootOnDesktop, bool RootMinimized, bool ContentVisible)
{
    internal nint LocateFrame(OfficialPlWindowIdentity? bound, Func<nint, (bool OnDesktop, nint Parent, nint FirstCore)> inspectHost)
    {
        // Windows can temporarily make the bound UWP content its own top-level window when its host is minimized.
        if (bound is { } saved && Window == saved.Window && Pid == saved.Pid && Root == Window && Root != saved.Frame)
        {
            var host = inspectHost(saved.Frame);
            return host.OnDesktop && (host.Parent == 0 || host.Parent == saved.Frame) &&
                (host.FirstCore == 0 || host.FirstCore == Window) ? saved.Frame : 0;
        }
        if (!RootOnDesktop) return 0;
        if ((RootMinimized || !ContentVisible) && !(bound is { } original && Window == original.Window && Root == original.Frame && Pid == original.Pid)) return 0;
        return Root;
    }

    internal OfficialPlWindowLocation AtFrame(nint frame, long created, Func<nint, bool> isMinimized, Func<nint, (int Pid, long Created)> readOwner)
    {
        var owner = frame == Window ? (Pid, created) : readOwner(frame);
        return new(new(Window, frame, Pid, created, owner), isMinimized(frame), Root);
    }
}

internal readonly record struct OfficialPlWindowLocation(OfficialPlWindowIdentity Identity, bool Minimized, nint ContentRoot)
{
    internal bool Attached => ContentRoot == Identity.Frame;
}

internal readonly record struct OfficialPlWindowIdentity(nint Window, nint Frame, int Pid, long Created, (int Pid, long Created) FrameOwner)
{
    internal GamePlWindowState ReadForRestore(Func<OfficialPlWindowLocation> locate,
        Func<nint, bool> requestShow, Func<bool, GamePlWindowState?> readPage, TimeProvider time, Action<TimeSpan> wait)
    {
        var current = locate();
        if (current.Identity != this) throw new InvalidOperationException("官方窗口已更换，无法恢复原窗口。");
        if (!current.Minimized && current.Attached)
            return readPage(false) ?? throw new InvalidOperationException("官方 SPC 页面不可读。");

        var start = time.GetTimestamp();
        var limit = TimeSpan.FromSeconds(2);
        var interval = TimeSpan.FromMilliseconds(100);
        if (current.Minimized && !requestShow(Frame)) throw new InvalidOperationException("Windows 未接受还原官方窗口的请求。");
        while (time.GetElapsedTime(start) < limit)
        {
            current = locate();
            if (current.Identity != this) throw new InvalidOperationException("还原期间官方窗口已更换。");
            if (!current.Minimized && current.Attached)
            {
                GamePlWindowState? page;
                try { page = readPage(true); }
                catch (InvalidDataException) { page = null; } // UWP can publish a partial SPC layout while restoring the frame.
                if (page != null && time.GetElapsedTime(start) <= limit) return page;
            }
            var remaining = limit - time.GetElapsedTime(start);
            if (remaining > TimeSpan.Zero) wait(remaining < interval ? remaining : interval);
        }
        throw new InvalidOperationException("还原官方窗口后，未在 2 秒内确认原 SPC 页面可读。");
    }
}
