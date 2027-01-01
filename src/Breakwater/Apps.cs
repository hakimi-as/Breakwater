using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>A single background thread that owns a family of COM objects.</summary>
sealed class Worker : IDisposable
{
    readonly BlockingCollection<Action> jobs = [];
    public Worker(string name, ApartmentState state = ApartmentState.MTA)
    {
        var t = new Thread(() => { foreach (var j in jobs.GetConsumingEnumerable()) try { j(); } catch (Exception e) { Log.Error(name, e); } }) { IsBackground = true, Name = name };
        t.SetApartmentState(state); t.Start();
    }
    public void Post(Action a) { if (!jobs.IsAddingCompleted) jobs.Add(a); }
    public Task<T> Run<T>(Func<T> f) { var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously); Post(() => { try { done.SetResult(f()); } catch (Exception e) { done.SetException(e); } }); return done.Task; }
    public void Dispose() => jobs.CompleteAdding();
}

record AppInfo(string Name, string Id, string? Exe) { public string Target => "shell:AppsFolder\\" + Id; }

/// <summary>Everything installed, as Windows itself lists it, and the original icons.</summary>
static class Catalog
{
    static readonly Worker shell = new("shell", ApartmentState.STA);
    public static AppInfo[] Apps { get; private set; } = [];
    static HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);
    public static bool Knows(string id) => ids.Contains(id);
    public static async Task Load()
    {
        Apps = await shell.Run(() =>
        {
            var list = new List<AppInfo>();
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            foreach (dynamic it in sh.NameSpace("shell:AppsFolder").Items())
                try { list.Add(new((string)it.Name, (string)it.Path, it.ExtendedProperty("System.Link.TargetParsingPath") is string x && !x.StartsWith("::") ? x : null)); } catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { }
            return list.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        });
        ids = new(Apps.Select(a => a.Id), StringComparer.OrdinalIgnoreCase);
    }
    public static AppInfo? ByExe(string exe) => Apps.FirstOrDefault(a => exe.Equals(a.Exe, StringComparison.OrdinalIgnoreCase));
    public static AppInfo? Named(string name) => Apps.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public const string Start = "breakwater:start", Boat = "breakwater:", Bin = "shell:RecycleBinFolder", More = "breakwater:more", Settings = "shell:AppsFolder\\windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
    /// <summary>The reference row, limited to what is really installed.</summary>
    public static Pin[] Defaults()
    {
        AppInfo? Find(string? id, params string[] exes) => Apps.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) ?? Apps.FirstOrDefault(a => exes.Any(e => (a.Exe ?? a.Id).EndsWith("\\" + e, StringComparison.OrdinalIgnoreCase)));
        var want = new (string name, AppInfo? app)[] {
            ("File Explorer", Find("Microsoft.Windows.Explorer")), ("Microsoft Edge", Find("MSEdge", "msedge.exe")), ("Google Chrome", Find("Chrome", "chrome.exe")),
            ("Visual Studio Code", Find("Microsoft.VisualStudioCode", "code.exe")), ("Spotify", Find("Spotify.Spotify", "spotify.exe") ?? Apps.FirstOrDefault(a => a.Id.StartsWith("SpotifyAB."))),
            ("Discord", Find("com.squirrel.Discord.Discord", "discord.exe") ?? Named("Discord")), ("Notepad", Apps.FirstOrDefault(a => a.Id.StartsWith("Microsoft.WindowsNotepad")) ?? Find(null, "notepad.exe")),
            ("PowerShell", Named("Windows PowerShell")) };
        return [.. want.Where(w => w.app != null).Select(w => Of(w.app!) with { Name = w.name }), new("Breakwater", Boat), new("Settings", Settings, null, Settings[17..])];
    }
    /// <summary>The dock entry for a window's app.</summary>
    public static Pin? PinOf(AppWindow x)
    {
        var app = Apps.FirstOrDefault(a => a.Id.Equals(x.AppId, StringComparison.OrdinalIgnoreCase)) ?? (x.Exe != null ? ByExe(x.Exe) : null); if (app == null && x.Exe == null) return null;
        return app != null ? Of(app) with { Exe = x.Exe ?? app.Exe, AppId = app.Id } : new Pin(Path.GetFileNameWithoutExtension(x.Exe)!, x.Exe!, x.Exe);
    }
    /// <summary>A pin whose app or file is gone. A network path gets the benefit of the doubt.</summary>
    public static bool Missing(Pin p) => p.Target.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase) ? Apps.Length > 0 && !Knows(p.Target[17..]) : p.Target.Length > 2 && p.Target[1] == ':' && !File.Exists(p.Target) && !Directory.Exists(p.Target);
    /// <summary>The shell lists File Explorer without a program path, though its windows are plain explorer.exe.</summary>
    public static Pin Of(AppInfo a) => new(a.Name, a.Target, a.Exe ?? (a.Id == "Microsoft.Windows.Explorer" ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe") : null), a.Id);

    // ------------------------------------------------------------ icons
    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(Point32 size, int flags, out nint bmp); }
    [DllImport("shell32", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string path, nint ctx, in Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);
    [StructLayout(LayoutKind.Sequential)] struct BitmapInfo { public int Size, W, H; public short Planes, Bits; public int Compression, Image, X, Y, Used, Important; }
    [DllImport("gdi32")] static extern int GetDIBits(nint dc, nint bmp, uint start, uint lines, byte[]? bits, ref BitmapInfo i, uint use);
    [DllImport("user32")] static extern nint GetDC(nint h); [DllImport("user32")] static extern int ReleaseDC(nint h, nint dc);
    static readonly ConcurrentDictionary<string, Task<BitmapSource?>> icons = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The app's own icon at 256 px, from the shell. Null when Windows has none.</summary>
    public static Task<BitmapSource?> Icon(string target) => target == Boat ? Task.FromResult<BitmapSource?>(BoatIcon) : target == Start ? Task.FromResult<BitmapSource?>(WindowsIcon) : icons.GetOrAdd(target, t => shell.Run(() => Fill(Plain(t, 256) ?? Extract(t, 256))));
    /// <summary>For long lists: a sixteenth of the memory.</summary>
    public static Task<BitmapSource?> Small(string target) => target is Boat or Start ? Icon(target) : icons.GetOrAdd("64 " + target, _ => shell.Run(() => Fill(Plain(target, 64) ?? Extract(target, 64))));
    /// <summary>Four panes, drawn here: Windows does not offer its own Start picture.</summary>
    static readonly BitmapSource WindowsIcon = Panes();
    static BitmapSource Panes()
    {
        var v = new DrawingVisual(); using (var d = v.RenderOpen()) { var b = new LinearGradientBrush(Color.FromRgb(0x6f, 0xd3, 0xff), Color.FromRgb(0x10, 0x72, 0xd8), new System.Windows.Point(0, 0), new System.Windows.Point(256, 256)) { MappingMode = BrushMappingMode.Absolute }; foreach (var (x, y) in new[] { (26, 26), (132, 26), (26, 132), (132, 132) }) d.DrawRoundedRectangle(b, null, new(x, y, 98, 98), 7, 7); }
        var r = new RenderTargetBitmap(256, 256, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }
    public static void ForgetIcon(string target) => icons.TryRemove(target, out _);
    public static readonly BitmapSource BoatIcon = LoadBoat();
    static BitmapSource LoadBoat()
    {
        var b = new BitmapImage(); b.BeginInit(); b.UriSource = new("pack://application:,,,/assets/boat.png"); b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); b.Freeze(); return b;
    }
    /// <summary>For a packaged app the shell draws a Start tile: a small logo on a coloured plate. This is the logo itself, from the app's own files.</summary>
    static BitmapSource? Plain(string target, int size)
    {
        if (!target.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase) || !target.Contains('!')) return null;
        try
        {
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!; dynamic? it = sh.NameSpace("shell:AppsFolder").ParseName(target[17..]); if (it == null) return null;
            if (it.ExtendedProperty("{9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3} 15") is not string home || it.ExtendedProperty("{86D40B4D-9069-443C-819A-2A54090DCCEC} 2") is not string logo) return null;
            var file = Path.Combine(home, logo); var name = Path.GetFileNameWithoutExtension(file); var all = Logos(Directory.GetFiles(Path.GetDirectoryName(file)!, name + "*.png", SearchOption.AllDirectories), name);
            BitmapFrame? best = null;
            foreach (var f in all)
            {
                BitmapFrame b; try { b = BitmapFrame.Create(new Uri(f), BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad); } catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException) { continue; }
                if (best == null || b.PixelWidth > best.PixelWidth) best = b; if (best.PixelWidth >= 96) break;          // only a very small one is worth looking past
            }
            if (best == null) return null; BitmapSource r = best.PixelWidth > size ? new TransformedBitmap(best, new ScaleTransform((double)size / best.PixelWidth, (double)size / best.PixelWidth)) : best;
            r = new FormatConvertedBitmap(r, PixelFormats.Pbgra32, null, 0); r.Freeze(); return r;
        }
        catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException or ArgumentException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { return null; }
    }
    /// <summary>An app's logo files, best first: without a plate and for a dark ground, then the largest. Pictures for high contrast are left out.</summary>
    public static string[] Logos(IEnumerable<string> files, string name)
    {
        static int Size(string f, string key) { int i = f.LastIndexOf(key, StringComparison.OrdinalIgnoreCase); return i < 0 ? 0 : int.TryParse(string.Concat(f[(i + key.Length)..].TakeWhile(char.IsAsciiDigit)), out int n) ? n : 0; }
        return [.. files.Where(f => Path.GetFileName(f).StartsWith(name + ".", StringComparison.OrdinalIgnoreCase) && !f.Contains("contrast-", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.Contains("altform-unplated", StringComparison.OrdinalIgnoreCase)).ThenByDescending(f => Size(f, "targetsize-")).ThenByDescending(f => Size(f, "scale-"))];
    }
    /// <summary>A picture with a wide empty margin is cut to what is drawn, so icons stand equally large beside each other.</summary>
    public static BitmapSource? Fill(BitmapSource? s)
    {
        if (s == null || s.Format != PixelFormats.Pbgra32) return s; int w = s.PixelWidth, h = s.PixelHeight; var px = new byte[w * h * 4]; s.CopyPixels(px, w * 4, 0);
        int l = w, t = h, r = -1, b = -1; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[(y * w + x) * 4 + 3] > 24) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y); }
        int ink = Math.Max(r - l, b - t) + 1; if (r < 0 || ink >= Math.Max(w, h) * .86) return s;
        int side = (int)Math.Ceiling(ink / .94), ox = (l + r + 1 - side) / 2, oy = (t + b + 1 - side) / 2; var to = new byte[side * side * 4];
        for (int y = t; y <= b; y++) Buffer.BlockCopy(px, (y * w + l) * 4, to, ((y - oy) * side + l - ox) * 4, (r - l + 1) * 4);
        var o = BitmapSource.Create(side, side, 96, 96, PixelFormats.Pbgra32, null, to, side * 4); o.Freeze(); return o;
    }
    /// <summary>The picture at exactly this many pixels, to be drawn one to one: a Lanczos filter and a light sharpening, as small icons are drawn by hand. Never brighter than its own coverage.</summary>
    public static BitmapSource Exact(BitmapSource s, int px, double sharpen = .3)
    {
        if (s.Format != PixelFormats.Pbgra32) s = new FormatConvertedBitmap(s, PixelFormats.Pbgra32, null, 0); int w = s.PixelWidth, h = s.PixelHeight; var raw = new byte[w * h * 4]; s.CopyPixels(raw, w * 4, 0); double scale = Math.Max(w, h) / (double)px, wide = Math.Max(1, scale);
        (int from, float[] by)[] Taps(int n) => [.. Enumerable.Range(0, px).Select(i =>
        {
            double c = (i + .5 - px / 2.0) * scale + n / 2.0; int a = (int)Math.Floor(c - 3 * wide), b = (int)Math.Ceiling(c + 3 * wide); var t = new float[b - a];
            for (int j = a; j < b; j++) { double x = (j + .5 - c) / wide; t[j - a] = (float)(Math.Abs(x) < 1e-9 ? 1 : Math.Abs(x) >= 3 ? 0 : 3 * Math.Sin(Math.PI * x) * Math.Sin(Math.PI * x / 3) / (Math.PI * Math.PI * x * x)); }
            if (c < 0 || c >= n) return (a, []);                                                          // beside a picture that is not square
            float sum = t.Sum(); for (int j = 0; j < t.Length; j++) t[j] /= sum; return (a, t);
        })];
        var tx = Taps(w); var ty = Taps(h); var mid = new float[px * h * 4]; var o = new float[px * px * 4];
        for (int y = 0; y < h; y++) for (int x = 0; x < px; x++) { var (a, t) = tx[x]; for (int j = 0; j < t.Length; j++) { int q = (y * w + Math.Clamp(a + j, 0, w - 1)) * 4; for (int c = 0; c < 4; c++) mid[(y * px + x) * 4 + c] += raw[q + c] * t[j]; } }
        for (int y = 0; y < px; y++) { var (a, t) = ty[y]; for (int j = 0; j < t.Length; j++) { int q = Math.Clamp(a + j, 0, h - 1) * px * 4; for (int x = 0; x < px * 4; x++) o[y * px * 4 + x] += mid[q + x] * t[j]; } }
        var to = new byte[px * px * 4]; float At(int x, int y, int c) => x < 0 || y < 0 || x >= px || y >= px ? 0 : o[(y * px + x) * 4 + c];
        for (int y = 0; y < px; y++) for (int x = 0; x < px; x++)
        {
            int p = (y * px + x) * 4; byte alpha = to[p + 3] = (byte)Math.Clamp(MathF.Round(o[p + 3]), 0, 255);
            for (int c = 0; c < 3; c++) { double v = o[p + c]; if (alpha > 250) v += sharpen * (v - (At(x - 1, y, c) + At(x + 1, y, c) + At(x, y - 1, c) + At(x, y + 1, c) + (4 * 255 - At(x - 1, y, 3) - At(x + 1, y, 3) - At(x, y - 1, 3) - At(x, y + 1, 3)) * v / 255) / 4); to[p + c] = (byte)Math.Clamp(Math.Round(v), 0, alpha); }
        }
        var r = BitmapSource.Create(px, px, 96, 96, PixelFormats.Pbgra32, null, to, px * 4); r.Freeze(); return r;
    }
    static BitmapSource? Extract(string target, int size)
    {
        nint bmp = 0;
        try
        {
            SHCreateItemFromParsingName(target, 0, typeof(IShellItemImageFactory).GUID, out var f);
            if (f.GetImage(new(size, size), 0x4, out bmp) < 0) return null;
            var dc = GetDC(0);
            try
            {
                var i = new BitmapInfo { Size = Marshal.SizeOf<BitmapInfo>() };
                if (GetDIBits(dc, bmp, 0, 0, null, ref i, 0) == 0) return null;
                int w = i.W, h = Math.Abs(i.H);
                i = new() { Size = Marshal.SizeOf<BitmapInfo>(), W = w, H = -h, Planes = 1, Bits = 32 };
                var px = new byte[w * h * 4];
                if (GetDIBits(dc, bmp, 0, (uint)h, px, ref i, 0) == 0) return null;
                bool alpha = false; for (int p = 3; p < px.Length && !alpha; p += 4) alpha = px[p] != 0;
                var s = BitmapSource.Create(w, h, 96, 96, alpha ? PixelFormats.Pbgra32 : PixelFormats.Bgr32, null, px, w * 4); s.Freeze(); return s;
            }
            finally { ReleaseDC(0, dc); }
        }
        catch (Exception e) when (e is COMException or IOException or ArgumentException) { return null; }
        finally { if (bmp != 0) Native.DeleteObject(bmp); }
    }

    /// <summary>Launches through the shell. Returns a reason when Windows refuses.</summary>
    public static async Task<string?> Launch(string target, bool admin = false)
    {
        try { await Task.Run(() => Process.Start(new ProcessStartInfo(target) { UseShellExecute = true, Verb = admin ? "runas" : "" })?.Dispose()); return null; }
        catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == 1223) { return null; }       // the user said no when Windows asked
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException or InvalidOperationException) { return e.Message; }
    }
    public static async void OpenSettings(string page)
    {
        if (await Launch("ms-settings:" + page) != null && await Launch("ms-settings:") != null) App.Fail("Windows Settings did not open.");
    }
}

record AppWindow(nint Hwnd, uint Pid, long Created, string? Exe, string? AppId, string Title, bool Minimized, bool Maximized, nint Monitor);

/// <summary>Real top-level windows, kept current by Windows events rather than polling.</summary>
static class Desktop
{
    static readonly Native.WinEvent hook = OnEvent; static readonly List<nint> hooks = [];
    static readonly DispatcherTimer soon = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(70) };
    static readonly Dictionary<uint, (string? path, long created, string? app)> procs = []; static readonly Dictionary<nint, (uint pid, string? id)> ids = [];
    /// <summary>In z-order, frontmost first.</summary>
    public static AppWindow[] Windows { get; private set; } = [];
    public static nint Front { get; private set; }
    /// <summary>The last window in front that was not ours: what a dock click should be measured against.</summary>
    public static nint LastApp { get; private set; }
    public static HashSet<nint> Fullscreen { get; private set; } = [];
    /// <summary>Screens that a full-screen app still fills while the person has gone to Start or the desktop. Everything of ours is there then, or there would be no way on.</summary>
    public static HashSet<nint> Left { get; private set; } = [];
    /// <summary>Start, Search, the desktop or the Windows taskbar. Not the list of Alt+Tab, which is over in a moment, and not a game from the Store, whose window may be of the same kind as Start's.</summary>
    public static bool IsShell(string cls, string? path) => cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" || cls == "Windows.UI.Core.CoreWindow" && path?.Contains(@"\SystemApps\", StringComparison.OrdinalIgnoreCase) == true;
    /// <summary>Given over to a full-screen app, or to Game mode started by hand.</summary>
    public static bool Taken(nint screen) => Fullscreen.Contains(screen) || Game.Holds(screen);
    public static HashSet<nint> Maximized { get; private set; } = [];
    /// <summary>Screens with an app open on them, as opposed to a bare desktop.</summary>
    public static HashSet<nint> Working { get; private set; } = [];
    /// <summary>With the adaptive edges, the top of this screen is clear: an app is open there, or the empty desktop is to be left alone as well.</summary>
    public static bool TopClear(nint screen) => Store.Saved.TopRests || Working.Contains(screen);
    /// <summary>A window someone works in. Small tool windows do not count, nor does a floating video. A large window kept on top does: Windows itself leaves that mark on apps after Show Desktop.</summary>
    public static bool Works(Rect32 r, Rect32 screen, bool topmost) { double w = Math.Min(r.R, screen.R) - Math.Max(r.L, screen.L), h = Math.Min(r.B, screen.B) - Math.Max(r.T, screen.T); return w >= 160 && h >= 100 && (!topmost || w * h >= .4 * screen.W * screen.H); }
    /// <summary>An open window stands on this place, seen from its visible frame: the border Windows keeps around it for the mouse does not count, nor does touching by a hair.</summary>
    public static bool Covered(Rect32 place, Rect32 screen) => Windows.Select(w => w.Hwnd).Append(Own).Any(h => h != 0 && Native.IsWindowVisible(h) && !Native.IsIconic(h) && Native.FrameRect(h) is var r && Meets(r, place) && Works(r, screen, (Native.GetWindowLongPtrW(h, Native.ExStyle) & 8) != 0));
    /// <summary>Breakwater's Settings, the one window of ours that is used like an app. Ours are not in the list, and Windows is asked not to report them, so it calls Moved itself.</summary>
    public static nint Own { get; set; }
    public static void Moved() { if (!soon.IsEnabled) soon.Start(); }
    public static bool Meets(Rect32 r, Rect32 place) => Math.Min(r.R, place.R) - Math.Max(r.L, place.L) > 2 && Math.Min(r.B, place.B) - Math.Max(r.T, place.T) > 2;
    [DllImport("shell32")] static extern int SHQueryUserNotificationState(out int state);
    public static event Action? Changed;
    /// <summary>Apps used since Breakwater started. Kept in memory only, and not at all when Windows is told not to track them.</summary>
    public static readonly List<Pin> Recent = []; static nint noted;
    public static bool RecentOff { get { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"); return k?.GetValue("Start_TrackProgs") is 0; } }
    static void Note()
    {
        if (LastApp == noted) return; noted = LastApp; if (Windows.FirstOrDefault(w => w.Hwnd == noted) is not { } x || RecentOff || Catalog.PinOf(x) is not { } p) return;
        Recent.RemoveAll(r => r.Target.Equals(p.Target, StringComparison.OrdinalIgnoreCase)); Recent.Insert(0, p); if (Recent.Count > 12) Recent.RemoveAt(12);
    }

    public static void Start()
    {
        soon.Tick += (_, _) => { soon.Stop(); Scan(); };
        foreach (var (a, b) in new (uint, uint)[] { (3, 3), (0x16, 0x17), (0x8000, 0x8003), (0x800B, 0x800C), (0x8017, 0x8018) })
            hooks.Add(Native.SetWinEventHook(a, b, 0, hook, 0, 0, 2));       // out of context, skipping our own process
        Scan();
    }
    public static void Stop() { hooks.ForEach(h => Native.UnhookWinEvent(h)); hooks.Clear(); soon.Stop(); }
    static void OnEvent(nint _, uint ev, nint h, int obj, int child, uint t, uint time)
    {
        if (h == 0 || obj != 0 || child != 0) return;
        if (ev == 0x800B && h != Front) return;                               // moves matter only for the window in front
        if (ev is >= 0x8000 and <= 0x800C && Native.GetAncestor(h, 2) != h && ev != 0x8001) return;
        if (!soon.IsEnabled) soon.Start();
    }
    static readonly HashSet<string> shellClasses = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "TopLevelWindowForOverflowXamlIsland", "NotifyIconOverflowWindow"];

    public static void Scan()
    {
        var list = new List<AppWindow>(); uint me = (uint)Environment.ProcessId;
        Native.EnumWindows((h, _) => { if (Describe(h, me) is { } w) list.Add(w); return true; }, 0);
        var front = Native.GetForegroundWindow();
        Native.GetWindowThreadProcessId(front, out var fp);
        if (front != 0 && fp != me) LastApp = front;
        Front = front;
        // measured by the last window that was not ours, so that a click on the dock does not take the dock away again
        nint shell = 0; if (LastApp != 0 && Native.Class(LastApp) is var kind && shellClasses.Contains(kind)) { Native.GetWindowThreadProcessId(LastApp, out var sp); if (IsShell(kind, Native.Process(sp).path)) shell = Native.MonitorFromWindow(LastApp, 2); }
        var full = new HashSet<nint>(); var large = new HashSet<nint>(); var left = new HashSet<nint>();
        foreach (var s in Native.Screens())
        {
            // The app in front on this screen. Ours are not in the list, so it stays the same app while a panel of ours has the keyboard. A small always-on-top window does not count.
            var here = list.Where(w => w.Monitor == s.Handle && !w.Minimized).Select(w => w.Hwnd); if (front != 0 && fp != me && Native.MonitorFromWindow(front, 2) == s.Handle && !shellClasses.Contains(Native.Class(front))) here = here.Prepend(front);
            foreach (var h in here)
            {
                if (!Native.GetWindowRect(h, out var r)) continue; bool zoomed = Native.IsZoomed(h);
                if (Fills(r, s.Bounds, zoomed, (Native.GetWindowLongPtrW(h, -16) & 0xC40000) != 0)) (s.Handle == shell ? left : full).Add(s.Handle); else if (zoomed) large.Add(s.Handle); else if ((Native.GetWindowLongPtrW(h, Native.ExStyle) & 8) != 0) continue;
                break;
            }
        }
        if (front != 0 && fp != me && shell == 0 && SHQueryUserNotificationState(out int busy) == 0 && busy == 3) full.Add(Native.MonitorFromWindow(front, 2));       // a game that owns the display outright
        Fullscreen = full; Left = left; Maximized = large; Working = [.. Native.Screens().Where(s => list.Any(w => w.Monitor == s.Handle && !w.Minimized && Native.GetWindowRect(w.Hwnd, out var r) && Works(r, s.Bounds, (Native.GetWindowLongPtrW(w.Hwnd, Native.ExStyle) & 8) != 0))).Select(s => s.Handle)];
        Windows = [.. list]; Note();
        foreach (var gone in ids.Keys.Where(k => !Native.IsWindow(k)).ToArray()) ids.Remove(gone);
        foreach (var gone in procs.Keys.Except(list.Select(w => w.Pid)).ToArray()) procs.Remove(gone);
        Changed?.Invoke();
    }

    /// <summary>Full screen, as opposed to maximized over a screen with nothing reserved: that one keeps its frame.</summary>
    public static bool Fills(Rect32 r, Rect32 screen, bool zoomed, bool framed) => r.Covers(screen) && !(zoomed && framed);

    internal static AppWindow? Describe(nint h, uint me)
    {
        if (!Native.IsWindowVisible(h)) return null;
        long ex = Native.GetWindowLongPtrW(h, Native.ExStyle);
        if ((ex & 0x80) != 0 || (ex & 0x08000000) != 0 && (ex & 0x40000) == 0 || Native.GetWindow(h, 4) != 0 && (ex & 0x40000) == 0) return null;
        if (Native.DwmGetWindowAttribute(h, 14, out int cloaked, 4) == 0 && cloaked != 0) return null;
        Native.GetWindowThreadProcessId(h, out var pid);
        if (pid == me || shellClasses.Contains(Native.Class(h))) return null;
        var title = Native.Title(h); if (title.Length == 0) return null;
        if (!procs.TryGetValue(pid, out var p)) procs[pid] = p = Native.Process(pid);
        if (!ids.TryGetValue(h, out var id) || id.pid != pid) ids[h] = id = (pid, AppIdOf(h) ?? p.app);                    // Notepad and other packaged programs name themselves only on the process
        return new(h, pid, p.created, p.path, id.id, title, Native.IsIconic(h), Native.IsZoomed(h), Native.MonitorFromWindow(h, 2));
    }

    [StructLayout(LayoutKind.Sequential)] public struct PropKey(Guid f, int id) { public Guid Format = f; public int Id = id; }
    [StructLayout(LayoutKind.Sequential)] public struct PropVariant { public ushort Type; ushort a, b, c; public nint Value; nint d; }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyStore { void GetCount(out uint n); void GetAt(uint i, out PropKey k); [PreserveSig] int GetValue(in PropKey k, out PropVariant v); void SetValue(in PropKey k, in PropVariant v); void Commit(); }
    [DllImport("shell32")] static extern int SHGetPropertyStoreForWindow(nint h, in Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
    [DllImport("ole32")] public static extern int PropVariantClear(ref PropVariant v);
    public static object? Read(IPropertyStore s, PropKey k)
    {
        if (s.GetValue(k, out var v) < 0) return null;
        try { return v.Type switch { 31 => Marshal.PtrToStringUni(v.Value), 19 => (uint)v.Value, 72 => Marshal.PtrToStructure<Guid>(v.Value), _ => null }; } finally { PropVariantClear(ref v); }
    }
    static string? AppIdOf(nint h)
    {
        try { if (SHGetPropertyStoreForWindow(h, typeof(IPropertyStore).GUID, out var s) < 0) return null; try { return Read(s, new(new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5)) as string; } finally { Marshal.ReleaseComObject(s); } }
        catch (COMException) { return null; }
    }

    /// <summary>Does this window belong to this pin? A window with a registered identity is matched by it alone, so web apps are not mistaken for their browser.</summary>
    public static bool Matches(AppWindow w, Pin p, Func<string, bool> known) =>
        w.AppId != null && (known(w.AppId) || w.AppId.Equals(p.AppId, StringComparison.OrdinalIgnoreCase)) ? w.AppId.Equals(p.AppId, StringComparison.OrdinalIgnoreCase)
        : w.Exe != null && w.Exe.Equals(p.Exe, StringComparison.OrdinalIgnoreCase);

    // ------------------------------------------------------------ actions, each re-checked against the window it was meant for
    public static bool Same(AppWindow w) { Native.GetWindowThreadProcessId(w.Hwnd, out var pid); return pid == w.Pid && Native.IsWindow(w.Hwnd) && Native.Process(pid).created == w.Created; }
    /// <summary>False when Windows declined to give the window focus.</summary>
    public static bool Activate(AppWindow w)
    {
        if (!Same(w)) return false;
        if (Native.IsIconic(w.Hwnd)) Native.ShowWindowAsync(w.Hwnd, 9);
        return Native.SetForegroundWindow(w.Hwnd);
    }
    public static void Minimize(AppWindow w) { if (Same(w)) Native.ShowWindowAsync(w.Hwnd, 6); }
    /// <summary>Asks the window to close; a save prompt stays the app's own business.</summary>
    public static void Close(AppWindow w) { if (Same(w)) Native.PostMessageW(w.Hwnd, 0x10, 0, 0); }
    public static void MoveTo(AppWindow w, Screen32 to)
    {
        if (!Same(w) || Native.ScreenOf(w.Monitor) is not { } from) return;
        var p = new Native.Placement { Length = Marshal.SizeOf<Native.Placement>() };
        if (Native.GetWindowPlacement(w.Hwnd, ref p)) { p.Normal = Rewind.Fit(Rewind.Normalise(p.Normal, from.Work), to.Work); Native.SetWindowPlacement(w.Hwnd, p); }
    }
}
