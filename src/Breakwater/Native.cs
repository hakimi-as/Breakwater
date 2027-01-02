using System.Runtime.InteropServices;
using System.Text;
namespace Breakwater;

[StructLayout(LayoutKind.Sequential)]
record struct Rect32(int L, int T, int R, int B)
{
    public readonly int W => R - L; public readonly int H => B - T;
    public readonly bool Contains(int x, int y) => x >= L && x < R && y >= T && y < B;
    public readonly bool Covers(Rect32 o) => L <= o.L && T <= o.T && R >= o.R && B >= o.B;
}
[StructLayout(LayoutKind.Sequential)] record struct Point32(int X, int Y);

static class Native
{
    public delegate bool EnumProc(nint h, nint l);
    public delegate nint WndProc(nint h, uint m, nint w, nint l);
    public delegate void WinEvent(nint hook, uint ev, nint h, int obj, int child, uint thread, uint time);

    [DllImport("user32")] public static extern bool EnumWindows(EnumProc cb, nint l);
    [DllImport("user32")] public static extern bool EnumDisplayMonitors(nint dc, nint clip, EnumMonitorProc cb, nint l);
    public delegate bool EnumMonitorProc(nint m, nint dc, nint rect, nint l);
    [DllImport("user32")] public static extern nint GetForegroundWindow();
    [DllImport("user32")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32")] public static extern bool IsWindow(nint h);
    [DllImport("user32")] public static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] public static extern bool IsIconic(nint h);
    [DllImport("user32")] public static extern bool IsZoomed(nint h);
    [DllImport("user32")] public static extern bool IsHungAppWindow(nint h);
    [DllImport("user32")] public static extern nint GetWindow(nint h, int n);
    [DllImport("user32")] public static extern nint GetAncestor(nint h, int n);
    [DllImport("user32")] public static extern nint GetWindowLongPtrW(nint h, int i);
    [DllImport("user32")] public static extern nint SetWindowLongPtrW(nint h, int i, nint v);
    [DllImport("user32")] public static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint h, StringBuilder s, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint h, StringBuilder s, int n);
    [DllImport("user32")] public static extern bool ShowWindow(nint h, int s);
    [DllImport("user32")] public static extern bool GetWindowDisplayAffinity(nint h, out uint a);
    [DllImport("dwmapi")] public static extern int DwmFlush();
    [DllImport("user32")] public static extern bool ShowWindowAsync(nint h, int s);
    [DllImport("user32")] public static extern bool GetWindowRect(nint h, out Rect32 r);
    [DllImport("user32")] public static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hh, uint flags);
    [DllImport("user32")] public static extern nint BeginDeferWindowPos(int n);
    [DllImport("user32")] public static extern nint DeferWindowPos(nint d, nint h, nint after, int x, int y, int w, int hh, uint flags);
    [DllImport("user32")] public static extern bool EndDeferWindowPos(nint d);
    [DllImport("user32")] public static extern int SetWindowRgn(nint h, nint rgn, bool redraw);
    [DllImport("gdi32")] public static extern nint CreateRectRgn(int l, int t, int r, int b);
    [DllImport("gdi32")] public static extern nint CreatePolygonRgn(Point32[] p, int n, int mode);
    [DllImport("gdi32")] public static extern int CombineRgn(nint to, nint a, nint b, int mode);
    [DllImport("gdi32")] public static extern bool DeleteObject(nint h);
    [DllImport("user32")] public static extern bool GetCursorPos(out Point32 p);
    [DllImport("user32")] static extern uint GetMessagePos();
    /// <summary>Where the pointer was when the message now being handled was sent. By now it may be further on.</summary>
    public static Point32 Pressed() { uint p = GetMessagePos(); return new((short)p, (short)(p >> 16)); }
    [DllImport("user32")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32")] public static extern short GetKeyState(int k);
    [DllImport("user32")] public static extern nint GetKeyboardLayout(uint thread);
    [DllImport("user32")] public static extern uint GetDoubleClickTime();
    [DllImport("user32")] public static extern bool PostMessageW(nint h, uint m, nint w, nint l);
    [DllImport("user32")] public static extern nint SendMessageTimeoutW(nint h, uint m, nint w, nint l, uint flags, uint ms, out nint result);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessageW(string s);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern nint FindWindowExW(nint parent, nint after, string cls, string? title);
    [DllImport("user32")] public static extern bool SetLayeredWindowAttributes(nint h, uint key, byte alpha, uint flags);
    [DllImport("user32")] public static extern bool RedrawWindow(nint h, nint area, nint region, uint flags);
    [DllImport("user32")] public static extern nint WindowFromPoint(Point32 p);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern nint FindWindowW(string cls, string? title);
    [DllImport("user32")] public static extern nint SetWinEventHook(uint min, uint max, nint mod, WinEvent cb, uint pid, uint tid, uint flags);
    [DllImport("user32")] public static extern bool UnhookWinEvent(nint h);
    [DllImport("user32")] public static extern bool RegisterHotKey(nint h, int id, uint mods, uint vk);
    [DllImport("user32")] public static extern bool UnregisterHotKey(nint h, int id);
    [DllImport("user32")] public static extern nint MonitorFromWindow(nint h, uint flags);
    [DllImport("user32")] public static extern nint MonitorFromPoint(Point32 p, uint flags);
    [DllImport("shcore")] static extern int GetDpiForMonitor(nint m, int type, out uint x, out uint y);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct MonitorInfoEx { public int Size; public Rect32 Bounds, Work; public uint Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; }
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfoW(nint m, ref MonitorInfoEx i);
    [StructLayout(LayoutKind.Sequential)] public struct Placement { public int Length, Flags, Show; public Point32 Min, Max; public Rect32 Normal; }
    [DllImport("user32")] public static extern bool GetWindowPlacement(nint h, ref Placement p);
    [DllImport("user32")] public static extern bool SetWindowPlacement(nint h, in Placement p);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WndClass { public int Size; public uint Style; public nint Proc; public int A, B; public nint Inst, Icon, Cursor, Back; public string? Menu; public string Name; public nint Small; }
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern ushort RegisterClassExW(in WndClass c);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern nint CreateWindowExW(uint ex, string cls, string title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint inst, nint p);
    [DllImport("user32")] public static extern bool DestroyWindow(nint h);
    [DllImport("user32")] static extern nint DefWindowProcW(nint h, uint m, nint w, nint l);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern nint GetModuleHandleW(string? n);
    [StructLayout(LayoutKind.Sequential)] public struct AnimationInfo { public int Size, MinAnimate; }
    [DllImport("user32")] public static extern bool SystemParametersInfoW(uint a, uint b, ref AnimationInfo c, uint f);
    [DllImport("user32")] public static extern bool SystemParametersInfoW(uint a, uint b, ref uint c, uint f);

    [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(nint h, int a, out int v, int n);
    [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(nint h, int a, out Rect32 v, int n);
    [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(nint h, int a, in int v, int n);
    [StructLayout(LayoutKind.Sequential)] public struct Margins { public int L, R, T, B; }
    [DllImport("dwmapi")] public static extern int DwmExtendFrameIntoClientArea(nint h, in Margins m);
    [StructLayout(LayoutKind.Sequential)] public struct ThumbProps { public uint Flags; public Rect32 Dest, Source; public byte Opacity; public int Visible, ClientOnly; }
    [DllImport("dwmapi")] public static extern int DwmRegisterThumbnail(nint dest, nint src, out nint id);
    [DllImport("dwmapi")] public static extern int DwmUnregisterThumbnail(nint id);
    [DllImport("dwmapi")] public static extern int DwmUpdateThumbnailProperties(nint id, in ThumbProps p);
    [DllImport("dwmapi")] public static extern int DwmQueryThumbnailSourceSize(nint id, out Point32 size);

    [DllImport("kernel32")] static extern nint OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);
    [DllImport("kernel32")] static extern bool GetProcessTimes(nint h, out long created, out long exit, out long kernel, out long user);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(nint h, uint flags, StringBuilder s, ref int n);
    [StructLayout(LayoutKind.Sequential)] public struct PowerStatus { public byte Ac, Flag, Percent, Saver; public int Life, Full; }
    [DllImport("kernel32")] public static extern bool GetSystemPowerStatus(out PowerStatus s);

    [StructLayout(LayoutKind.Sequential)] public struct AppBar { public int Size; public nint Hwnd; public uint Message, Edge; public Rect32 Rect; public nint Param; }
    [DllImport("shell32")] public static extern nint SHAppBarMessage(uint msg, ref AppBar d);

    public const int ExStyle = -20;
    public const uint NoMove = 2, NoSize = 1, NoZ = 4, NoActivate = 0x10, ShowIt = 0x40, HideIt = 0x80, FrameChanged = 0x20;
    public static string Title(nint h) { var s = new StringBuilder(512); GetWindowTextW(h, s, 512); return s.ToString(); }
    public static string Class(nint h) { var s = new StringBuilder(256); GetClassNameW(h, s, 256); return s.ToString(); }
    public static Rect32 FrameRect(nint h) => DwmGetWindowAttribute(h, 9, out Rect32 r, 16) == 0 ? r : GetWindowRect(h, out r) ? r : default;

    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(nint process, ref int n, StringBuilder s);
    /// <summary>Path and creation time of a process; both are needed to know a recycled pid from the real one. App is set for packaged programs only.</summary>
    public static (string? path, long created, string? app) Process(uint pid)
    {
        var p = OpenProcess(0x1000, false, pid);
        if (p == 0) return (null, 0, null);
        try
        {
            var s = new StringBuilder(1024); int n = s.Capacity; var a = new StringBuilder(256); int m = a.Capacity;
            return (QueryFullProcessImageNameW(p, 0, s, ref n) ? s.ToString() : null, GetProcessTimes(p, out var c, out _, out _, out _) ? c : 0, GetApplicationUserModelId(p, ref m, a) == 0 ? a.ToString() : null);
        }
        finally { CloseHandle(p); }
    }

    public static Screen32[] Screens()
    {
        var list = new List<Screen32>();
        EnumDisplayMonitors(0, 0, (m, _, _, _) => { if (ScreenOf(m) is { } s) list.Add(s); return true; }, 0);
        return [.. list.OrderByDescending(s => s.Primary)];
    }
    public static Screen32? ScreenOf(nint m)
    {
        var i = new MonitorInfoEx { Size = Marshal.SizeOf<MonitorInfoEx>() };
        if (!GetMonitorInfoW(m, ref i)) return null;
        return new(m, i.Name, i.Bounds, i.Work, GetDpiForMonitor(m, 0, out var x, out _) == 0 ? x / 96.0 : 1, (i.Flags & 1) != 0);
    }

    static readonly WndProc overlay = (h, m, w, l) => m == 0x84 ? -1 : DefWindowProcW(h, m, w, l);   // never a mouse target
    static bool registered;
    /// <summary>A topmost window that only carries composition visuals. Clicks go through it.</summary>
    public static nint Overlay(string title, Rect32 r)
    {
        var inst = GetModuleHandleW(null);
        if (!registered)
        {
            registered = true;
            RegisterClassExW(new WndClass { Size = Marshal.SizeOf<WndClass>(), Proc = Marshal.GetFunctionPointerForDelegate(overlay), Inst = inst, Name = "Breakwater.Glass" });
        }
        // no redirection bitmap, layered + transparent (click-through), topmost, tool window, never activated
        var h = CreateWindowExW(0x00200000 | 0x00080000 | 0x20 | 0x8 | 0x80 | 0x08000000, "Breakwater.Glass", title, 0x80000000, r.L, r.T, r.W, r.H, 0, 0, inst, 0);
        if (h == 0) throw new InvalidOperationException("Windows did not create a glass window.");
        DwmSetWindowAttribute(h, 17, 1, 4);      // host backdrop: the live desktop behind the window, blurred by DWM
        DwmSetWindowAttribute(h, 33, 1, 4);      // no system corner rounding
        DwmSetWindowAttribute(h, 12, 1, 4);      // leave it out of Aero Peek
        return h;
    }
}

record Screen32(nint Handle, string Name, Rect32 Bounds, Rect32 Work, double Scale, bool Primary);
