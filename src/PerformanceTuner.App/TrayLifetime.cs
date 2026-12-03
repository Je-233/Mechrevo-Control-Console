using System.Runtime.InteropServices;

namespace PerformanceTuner.App;

// This native window owns only the notification-area lifecycle, never hardware control.
internal sealed class TrayLifetime : IDisposable
{
    private const uint CallbackMessage = 0x8001;
    private readonly Action _show, _exit;
    private readonly Action<string> _failure;
    private readonly WindowProc _proc;
    private readonly string _className = "PerformanceTuner.Tray." + Guid.NewGuid().ToString("N");
    private readonly IntPtr _instance = GetModuleHandleW(null);
    private readonly uint _taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
    private IntPtr _window;
    private ushort _atom;
    private bool _iconAdded, _disposed;

    internal TrayLifetime(Action show, Action exit, Action<string> failure)
    { _show = show; _exit = exit; _failure = failure; _proc = HandleMessage; }

    internal bool TryAddIcon(out string reason)
    {
        reason = "";
        if (_disposed) { reason = "托盘生命周期已结束。"; return false; }
        if (_taskbarCreated == 0) { reason = "无法注册通知区重建消息；不会隐藏唯一窗口。"; return false; }
        if (_iconAdded) return true;
        if (_window == IntPtr.Zero)
        {
            var cls = new WindowClass { Size = (uint)Marshal.SizeOf<WindowClass>(), Proc = _proc,
                Instance = _instance, ClassName = _className };
            _atom = RegisterClassExW(ref cls);
            if (_atom == 0) { reason = Error("注册托盘消息窗口失败"); return false; }
            // Hidden top-level tool window receives Explorer's restart broadcast; no message-only HWND.
            _window = CreateWindowExW(0x80, _className, "", 0x80000000, 0, 0, 0, 0,
                IntPtr.Zero, IntPtr.Zero, _instance, IntPtr.Zero);
            if (_window == IntPtr.Zero)
            {
                reason = Error("创建托盘消息窗口失败");
                UnregisterClassW(_className, _instance); _atom = 0; return false;
            }
        }
        var data = IconData();
        if (data.Icon == IntPtr.Zero) { reason = Error("加载托盘图标失败"); return false; }
        if (!Shell_NotifyIconW(0, ref data)) { reason = Error("Shell_NotifyIcon 添加失败"); return false; }
        _iconAdded = true;
        return true;
    }

    private NotifyIconData IconData() => new()
    {
        Size = (uint)Marshal.SizeOf<NotifyIconData>(), Window = _window, Id = 1,
        Flags = 1 | 2 | 4, Callback = CallbackMessage, Icon = LoadIconW(IntPtr.Zero, new IntPtr(32512)),
        Tip = "性能测算：点击显示窗口，右键显示/退出", Info = "", InfoTitle = ""
    };
    private IntPtr HandleMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (_disposed) return DefWindowProcW(window, message, wParam, lParam);
        try
        {
            if (_taskbarCreated != 0 && message == _taskbarCreated && _iconAdded)
            {
                _iconAdded = false;
                if (!TryAddIcon(out var reason)) _failure("通知区重建失败，已恢复主窗口：" + reason);
                return IntPtr.Zero;
            }
            if (message == CallbackMessage)
            {
                var notification = unchecked((uint)lParam.ToInt64());
                if (notification is 0x202 or 0x203) _show();
                else if (notification is 0x205 or 0x7B) ShowMenu();
                return IntPtr.Zero;
            }
        }
        catch (Exception e)
        {
            // No managed exception may cross the native window-procedure boundary.
            try { _failure("托盘操作失败，保留主窗口：" + e.Message); } catch { }
        }
        return DefWindowProcW(window, message, wParam, lParam);
    }
    private void ShowMenu()
    {
        var menu = CreatePopupMenu();
        if (menu == IntPtr.Zero) { _failure(Error("创建托盘菜单失败")); return; }
        try
        {
            if (!AppendMenuW(menu, 0, new UIntPtr(1), "显示窗口") || !AppendMenuW(menu, 0, new UIntPtr(2), "完全退出")
                || !GetCursorPos(out var point)) { _failure(Error("准备托盘菜单失败")); return; }
            SetForegroundWindow(_window);
            var command = TrackPopupMenuEx(menu, 0x100 | 0x80 | 0x2, point.X, point.Y, _window, IntPtr.Zero);
            PostMessageW(_window, 0, IntPtr.Zero, IntPtr.Zero);
            if (command == 1) _show(); else if (command == 2) _exit();
        }
        finally { DestroyMenu(menu); }
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_iconAdded) { var data = IconData(); Shell_NotifyIconW(2, ref data); _iconAdded = false; }
        if (_window != IntPtr.Zero) { DestroyWindow(_window); _window = IntPtr.Zero; }
        if (_atom != 0) { UnregisterClassW(_className, _instance); _atom = 0; }
        GC.KeepAlive(_proc);
    }
    private static string Error(string operation) => $"{operation}（Win32 {Marshal.GetLastWin32Error()}）；不会隐藏唯一窗口。";

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr WindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WindowClass
    {
        public uint Size, Style;
        public WindowProc Proc;
        public int ClassExtra, WindowExtra;
        public IntPtr Instance, Icon, Cursor, Background;
        [MarshalAs(UnmanagedType.LPWStr)] public string? MenuName;
        [MarshalAs(UnmanagedType.LPWStr)] public string ClassName;
        public IntPtr SmallIcon;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint Size;
        public IntPtr Window;
        public uint Id, Flags, Callback;
        public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint TimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public uint InfoFlags;
        public Guid GuidItem;
        public IntPtr BalloonIcon;
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandleW(string? name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern ushort RegisterClassExW(ref WindowClass cls);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr CreateWindowExW(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr DefWindowProcW(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessageW(string message);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadIconW(IntPtr instance, IntPtr icon);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool Shell_NotifyIconW(uint message, ref NotifyIconData data);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool AppendMenuW(IntPtr menu, uint flags, UIntPtr id, string text);
    [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr window, IntPtr parameters);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool PostMessageW(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool DestroyWindow(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool UnregisterClassW(string className, IntPtr instance);
}


