using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using Microsoft.Win32.SafeHandles;
using PerformanceTuner.Core;

namespace PerformanceTuner.CpuControl.Windows;

public sealed class OfficialGamePl1Window : IGamePl1Window
{
    private const string PackageFamily = "ControlCenter3_qg9e98r30y5x0";
    private const string CoreWindowClass = "Windows.UI.Core.CoreWindow";
    private sealed record Binding(OfficialPlWindowIdentity Native, string Id);
    private Binding? _bound;

    public GamePlWindowState Read() => Observe().State;

    public GamePlWindowState ReadForRestore()
    {
        var bound = Volatile.Read(ref _bound) ?? throw new InvalidOperationException("尚未绑定本次运行的官方窗口。");
        GamePlWindowState? ReadPage(bool waitingForDisplay)
        {
            if (GetAncestor(bound.Native.Window, 2) != bound.Native.Frame || !IsWindowVisible(bound.Native.Window)) return null;
            try { return Observe(bound.Native).State; }
            catch (ElementNotAvailableException) when (waitingForDisplay) { return null; }
        }
        const int SwRestore = 9;
        return bound.Native.ReadForRestore(() => FindOfficialWindow(bound.Native), frame => ShowWindowAsync(frame, SwRestore), ReadPage, TimeProvider.System, Thread.Sleep);
    }

    public void SetPl1(GamePlWindowState expected, int target)
    {
        RangeValuePattern writer;
        try
        {
            if (expected?.Values is not { } original || (original.Pl1, target) is not ((80, 75) or (75, 80)))
                throw new InvalidOperationException("只允许长时功耗在 75 W 和 80 W 之间切换。");

            var (current, slider) = Observe();
            if (current != expected)
                throw new InvalidOperationException("官方窗口或三项功耗已改变。");
            if (slider.GetCurrentPropertyValue(AutomationElement.IsEnabledProperty, true) is not true ||
                !slider.TryGetCurrentPattern(RangeValuePattern.Pattern, out var pattern) ||
                pattern is not RangeValuePattern range)
                throw new InvalidOperationException("长时功耗滑块未提供可用的 RangeValue 接口。");

            if (slider.GetCurrentPropertyValue(RangeValuePattern.IsReadOnlyProperty, true) is not false ||
                slider.GetCurrentPropertyValue(RangeValuePattern.MinimumProperty, true) is not double minimum ||
                slider.GetCurrentPropertyValue(RangeValuePattern.MaximumProperty, true) is not double maximum ||
                !double.IsFinite(minimum) || !double.IsFinite(maximum) || target < minimum || target > maximum ||
                range.Current.Value != current.Values.Pl1)
                throw new InvalidOperationException("长时功耗滑块为只读、原值已变或目标超出范围。");
            writer = range;
        }
        catch (Exception error)
        {
            throw new GamePl1NotWrittenException($"未发送 PL1 写入。{error.Message}");
        }

        // UIA SetValue takes only a new value; it cannot reserve the profile or compare and write atomically.
        // The caller records the post-write window and firmware together, even if only one can be read.
        try { writer.SetValue(target); }
        catch (Exception error)
        {
            throw new InvalidOperationException($"已调用 PL1 SetValue，写入结果未确认（{error.GetType().Name}，0x{error.HResult:X8}）：{error.Message}", error);
        }
    }

    private (GamePlWindowState State, AutomationElement Pl1) Observe() => Observe(FindOfficialWindow().Identity);

    private (GamePlWindowState State, AutomationElement Pl1) Observe(OfficialPlWindowIdentity native)
    {
        var (window, frame, pid, created, _) = native;
        var request = new CacheRequest { TreeFilter = Automation.RawViewCondition, TreeScope = TreeScope.Subtree };
        foreach (var property in new[] { AutomationElement.ProcessIdProperty, AutomationElement.NativeWindowHandleProperty,
            AutomationElement.IsOffscreenProperty, AutomationElement.AutomationIdProperty, AutomationElement.NameProperty,
            AutomationElement.ControlTypeProperty, AutomationElement.RuntimeIdProperty, RangeValuePattern.ValueProperty })
            request.Add(property);

        var root = AutomationElement.FromHandle(window).GetUpdatedCache(request);
        if (root.Cached.ProcessId != pid || root.Cached.NativeWindowHandle != unchecked((int)window.ToInt64()))
            throw new InvalidOperationException("UIA 根控件与官方窗口不符。");

        bool Visible(AutomationElement element) => element.Cached.ProcessId == pid &&
            element.GetCachedPropertyValue(AutomationElement.IsOffscreenProperty, true) is false;

        var visible = Subtree(root).Where(Visible).ToArray();
        var content = visible.Where(e => e.Cached.ControlType == ControlType.Slider ||
            e.Cached.ControlType == ControlType.Text && e.Cached.AutomationId == "TextItem" && !string.IsNullOrWhiteSpace(e.Cached.Name)).ToArray();
        var profile = Unique(content.Where(e => e.Cached.Name == "游戏模式 - Profile-1"), "游戏模式 - Profile-1");
        int header = Array.IndexOf(content,profile);
        OfficialSpcPage.RequireHeader(header > 0 ? content[header-1].Cached.Name : null);

        // The installed XAML provider flattens each row to caption, named slider, displayed value and unit.
        (AutomationElement Slider, int Watts) ReadRow(string title, string sliderId)
        {
            var slider = Unique(content.Where(e => e.Cached.ControlType == ControlType.Slider && e.Cached.AutomationId == sliderId), title);
            int i = Array.IndexOf(content,slider);
            if (i <= header || i + 2 >= content.Length) throw new InvalidDataException($"{title}的 SPC 功耗行不完整。");
            return (slider, OfficialSpcPage.ReadWatts(title, content[i-1].Cached.Name, content[i+1].Cached.Name,
                content[i+2].Cached.Name, slider.GetCachedPropertyValue(RangeValuePattern.ValueProperty, true)));
        }

        var pl1 = ReadRow("长时功耗", "slider_CpuPL1");
        var pl2 = ReadRow("短时睿频功耗", "slider_CpuPL2");
        var pl4 = ReadRow("PL4", "slider_CpuPL4");
        var controls = new[] { profile, pl1.Slider, pl2.Slider, pl4.Slider }.Select(element =>
            element.GetCachedPropertyValue(AutomationElement.RuntimeIdProperty, true) is int[] { Length: > 0 } runtimeId
                ? string.Join('.', runtimeId) : throw new InvalidOperationException("UIA 未提供控件实例标识。")).ToArray();
        if (controls.Distinct().Count() != controls.Length)
            throw new InvalidOperationException("UIA 为不同的 SPC 控件返回了同一个实例标识。");
        var id = FormattableString.Invariant($"{pid}:{created:X}:{frame:X}:{window:X}:") + string.Join('/', controls);
        if (GetWindowThreadProcessId(window, out var owner) == 0 || owner != pid ||
            GetAncestor(window, 2) != frame || !IsWindowVisible(window) || !FrameIsVisible(frame))
            throw new InvalidOperationException("读取期间官方窗口已关闭、隐藏或更换。");
        var previous = Interlocked.CompareExchange(ref _bound, new Binding(native, id), null);
        if (previous != null && (previous.Native != native || previous.Id != id))
            throw new InvalidOperationException("官方窗口或 SPC 控件已重新打开，原会话不能继续。");
        return (new(id, new(pl1.Watts, pl2.Watts, pl4.Watts)), pl1.Slider);
    }

    private static IEnumerable<AutomationElement> Subtree(AutomationElement element)
    {
        yield return element;
        foreach (AutomationElement child in element.CachedChildren)
            foreach (var descendant in Subtree(child)) yield return descendant;
    }

    private static AutomationElement Unique(IEnumerable<AutomationElement> elements, string name)
    {
        var matches = elements.Take(2).ToArray();
        if (matches.Length == 0) throw new InvalidDataException($"{name} 尚未显示。");
        return matches.Length == 1 ? matches[0] : throw new InvalidOperationException($"无法在可见 UIA 树中唯一识别 {name}。");
    }

    private static OfficialPlWindowLocation FindOfficialWindow(OfficialPlWindowIdentity? bound = null)
    {
        OfficialPlWindowLocation? found = null;
        var candidates = new HashSet<int>();
        foreach (var app in Process.GetProcessesByName("GamingCenter3_Cross"))
        {
            using (app) candidates.Add(app.Id);
        }
        var hosts = WindowsOfClass(0, "ApplicationFrameWindow").ToHashSet();
        var windows = WindowsOfClass(0, CoreWindowClass).Concat(hosts.SelectMany(frame => WindowsOfClass(frame, CoreWindowClass)));
        if (bound is { } saved)
        {
            var className = new StringBuilder(64);
            if (GetClassNameW(saved.Window, className, className.Capacity) != 0 && className.ToString() == CoreWindowClass)
                windows = windows.Append(saved.Window);
        }
        foreach (var window in windows.Distinct())
        {
            if (GetWindowThreadProcessId(window, out var pid) == 0 || !candidates.Contains(pid))
                continue;
            var root = GetAncestor(window, 2); // GA_ROOT also covers UWP content hosted in ApplicationFrameHost.
            var tree = new OfficialPlWindowTree(window, pid, root, FrameIsOnDesktop(root), IsIconic(root), IsWindowVisible(window));
            var frame = tree.LocateFrame(bound, host => (hosts.Contains(host) && FrameIsOnDesktop(host),
                GetParent(window), FindWindowExW(host, 0, CoreWindowClass, null)));
            if (frame == 0) continue;

            using var process = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
            if (process.IsInvalid) throw new InvalidOperationException("无法核实可见 CoreWindow 的进程身份。");
            var name = new StringBuilder(256);
            var length = name.Capacity;
            var status = GetPackageFamilyName(process, ref length, name);
            if (status == 15700) continue; // APPMODEL_ERROR_NO_PACKAGE
            if (status != 0) throw new InvalidOperationException($"无法核实窗口的 Windows 包身份（{status}）。");
            if (name.ToString() != PackageFamily) continue;
            name.Clear();
            length = name.Capacity;
            if (GetApplicationUserModelId(process, ref length, name) != 0 || name.ToString() != PackageFamily + "!App" ||
                !GetProcessTimes(process, out var created, out _, out _, out _))
                throw new InvalidOperationException("无法核实官方 App 的应用标识或进程启动时间。");
            if (found.HasValue) throw new InvalidOperationException("有多个可见的官方窗口。");
            found = tree.AtFrame(frame, created, IsIconic, ReadFrameOwner);
        }
        return found ?? throw new InvalidOperationException("未找到当前桌面上可见的官方控制台窗口。");
    }

    private static (int Pid, long Created) ReadFrameOwner(nint frame)
    {
        if (GetWindowThreadProcessId(frame, out var pid) == 0) throw new InvalidOperationException("未找到官方外框的进程。");
        using var process = OpenProcess(0x1000, false, pid);
        if (process.IsInvalid || !GetProcessTimes(process, out var created, out _, out _, out _))
            throw new InvalidOperationException("无法核实官方外框的进程身份。");
        return (pid, created);
    }

    private static IEnumerable<nint> WindowsOfClass(nint parent, string className)
    {
        nint window = 0;
        while ((window = FindWindowExW(parent, window, className, null)) != 0) yield return window;
    }

    private static bool FrameIsVisible(nint frame) => FrameIsOnDesktop(frame) && !IsIconic(frame);
    private static bool FrameIsOnDesktop(nint frame) => frame != 0 && IsWindowVisible(frame) &&
        DwmGetWindowAttribute(frame, 14, out int cloaked, sizeof(int)) == 0 && cloaked == 0; // DWMWA_CLOAKED

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint FindWindowExW(nint parent, nint after, string className, string? title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetClassNameW(nint window, [Out] StringBuilder name, int capacity);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetParent(nint window);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetWindowThreadProcessId(nint window, out int pid);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetAncestor(nint window, uint flag);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool IsIconic(nint window);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool ShowWindowAsync(nint window, int command);
    [DllImport("dwmapi.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmGetWindowAttribute(nint window, uint attribute, out int value, int size);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetPackageFamilyName(SafeProcessHandle process, ref int length, [Out] StringBuilder name);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetApplicationUserModelId(SafeProcessHandle process, ref int length, [Out] StringBuilder name);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern bool GetProcessTimes(SafeProcessHandle process, out long created, out long exited, out long kernel, out long user);
}
