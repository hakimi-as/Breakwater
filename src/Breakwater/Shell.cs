using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.UI.Composition;
namespace Breakwater;

sealed class App : Application
{
    public static Dispatcher Ui => Current.Dispatcher;
    public static Shell? Shell { get; private set; }
    public static void Notice(string text) { if (Current != null) Ui.BeginInvoke(() => Shell?.Say(text)); }
    static readonly uint command = Native.RegisterWindowMessageW("Breakwater.Tide.Command"), taskbarCreated = Native.RegisterWindowMessageW("TaskbarCreated");
    const string MessageTitle = "Breakwater messages"; static HwndSource? messages; static Tray? tray; static int faults; static bool closing;

    [STAThread]
    static int Main(string[] args)
    {
        int at = Array.IndexOf(args, "--data"); if (at >= 0 && at + 1 < args.Length) Store.Folder = Path.GetFullPath(args[at + 1]);
        if (args.Contains("--selftest")) return SelfTest.Run();
        if (args is ["--guard", var pid, ..]) { Taskbar.Guard(int.Parse(pid)); return 0; }
        if (args.Contains("--restore")) { Send(2); Taskbar.Restore(); return 0; }
        if (args.Contains("--exit")) { Send(2); return 0; }
        using var one = new Mutex(true, @"Local\Breakwater.Tide.1", out bool first);
        if (!first) { Send(1); return 0; }
        if (args.Contains("--safe")) { Taskbar.Restore(); Store.Load(); Store.Set(s => s with { HideTaskbar = false, ReserveSpace = false, AutoHide = false, Shortcuts = false, AllMonitors = false }); }
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.Resources.MergedDictionaries.Add(new() { Source = new("pack://application:,,,/Breakwater;component/Theme.xaml") });
        app.DispatcherUnhandledException += (_, e) => { if (e.Exception.HResult == unchecked((int)0x88980406)) Bail(); Log.Error("ui", e.Exception); e.Handled = true; if (++faults > 20) Quit(); };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception x) Log.Error("fatal", x); Taskbar.Restore(); };
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Error("task", e.Exception); e.SetObserved(); };
        app.Startup += async (_, _) => { try { await Begin(args); } catch (Exception e) { Log.Error("start", e); MessageBox.Show("Breakwater could not start, and has left your desktop as it was.\n\n" + e.Message, "Breakwater"); Quit(); } };
        app.SessionEnding += (_, _) => Taskbar.Restore();
        app.Run(); return 0;
    }
    static void Send(int what) { var h = Native.FindWindowW(null!, MessageTitle); if (h == 0) return; Native.PostMessageW(h, command, what, 0); for (int i = 0; what == 2 && i < 40 && Native.IsWindow(h); i++) Thread.Sleep(50); }

    static async Task Begin(string[] args)
    {
        Store.Load(); if (!Store.Now.HideTaskbar) Taskbar.Restore();
        messages = new(new HwndSourceParameters(MessageTitle) { Width = 0, Height = 0, WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80 }); messages.AddHook(Hook);
        Comfort.Start(); Frame.Run((_, _) => false); await Catalog.Load(); Desktop.Start();
        Audio.Start(); Devices.Start(); _ = Media.Start(); _ = Radios.Start(); Bridge.Start();
        if (Store.Now.HideTaskbar) Taskbar.Hide();
        Shell = new(); Brightness.Start(Native.Screens()[0].Handle); Keys(); Store.Changed += Keys;
        tray = new(messages.Handle);
        Focus.Finished += () => { Notice("Focus session finished."); Bridge.Event("focus.finished"); };
        if (args.Contains("--probe")) Probe.Run();
        if (args.Contains("--safe")) SettingsWindow.Open();
    }
    /// <summary>The desktop compositor restarted. Leave at once, so nothing of ours can bring it down a second time. shortcut: it does not come back by itself, relaunch once if that proves annoying.</summary>
    static void Bail() { Log.Write("The Windows compositor restarted; Breakwater closed."); Taskbar.Restore(); Environment.Exit(3); }
    static bool keysOn;
    /// <summary>Off until asked for. Alt+Tab is never touched.</summary>
    static void Keys()
    {
        if (keysOn == Store.Now.Shortcuts || messages == null) return; keysOn = Store.Now.Shortcuts; var taken = 0; foreach (var (id, key) in new[] { (1, 0x4Bu), (2, 0x57u), (3, 0x44u) }) if (!keysOn) Native.UnregisterHotKey(messages.Handle, id); else if (!Native.RegisterHotKey(messages.Handle, id, 0x4003, key)) taken++;
        if (taken > 0) Notice($"{taken} of the shortcuts belong to another app already.");
    }
    static DispatcherTimer? rebuild;
    static nint Hook(nint h, int m, nint w, nint l, ref bool done)
    {
        if (m == 0x31E) Bail();
        if (m == command) { if (w == 2) Ui.BeginInvoke(Quit); else Ui.BeginInvoke(SettingsWindow.Open); }
        else if (m == taskbarCreated) { tray?.Add(); if (Store.Now.HideTaskbar) Taskbar.Hide(); Later(); }
        else if (m is 0x7E or 0x2E0 || m == 0x1A && w == 0x2F && !Store.Now.ReserveSpace || m == 0x218 && w is 7 or 18) Later();      // displays, scale, waking up, and the work area unless we are the ones setting it: that would rebuild for ever
        else if (m == 0x312) { if (w == 1) Shell?.Search(); else if (w == 2) Shell?.Switcher(); else Shell?.TakeFocus(); }
        else if (m == Tray.Message) tray?.OnMessage(l);
        return 0;
    }
    /// <summary>Displays settle in several steps; act once.</summary>
    static void Later() { if (rebuild == null) { rebuild = new() { Interval = TimeSpan.FromMilliseconds(450) }; rebuild.Tick += (_, _) => { rebuild.Stop(); Shell?.Screens(); Audio.Refresh(); }; } rebuild.Stop(); rebuild.Start(); }
    public static void Quit()
    {
        if (closing) return; closing = true;
        foreach (var step in new Action[] { () => tray?.Dispose(), Taskbar.Restore, () => Shell?.Dispose(), Desktop.Stop, Bridge.Stop, Audio.Stop, Brightness.Stop, () => messages?.Dispose() }) try { step(); } catch (Exception e) { Log.Error("exit", e); }
        Current.Shutdown();
    }
    public static bool AtLogon
    {
        get { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"); return k?.GetValue("Breakwater") is string; }
        set { using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"); if (value) k.SetValue("Breakwater", $"\"{Environment.ProcessPath}\""); else k.DeleteValue("Breakwater", false); }
    }
}

/// <summary>Takes the Windows taskbar off the screen while Breakwater stands in for it, and always puts it back. Explorer keeps running; only its bar is hidden.
/// A second small process waits for this one to end, so a crash or End task brings the bar back too.</summary>
static class Taskbar
{
    static string Note => Path.Combine(Store.Folder, "taskbar.restore");
    static int State { get { var d = new Native.AppBar { Size = Marshal.SizeOf<Native.AppBar>() }; return (int)Native.SHAppBarMessage(4, ref d); } set { var d = new Native.AppBar { Size = Marshal.SizeOf<Native.AppBar>(), Hwnd = Native.FindWindowW("Shell_TrayWnd", null), Param = value }; Native.SHAppBarMessage(10, ref d); } }
    static Process? guard; static bool away, peeking, visited; static int idle; static DispatcherTimer? timer;
    /// <summary>The bar on the main screen, and on the others when Breakwater is there too.</summary>
    static IEnumerable<nint> Bars(bool all)
    {
        if (Native.FindWindowW("Shell_TrayWnd", null) is var main && main != 0) yield return main;
        for (nint h = 0; all && (h = Native.FindWindowExW(0, h, "Shell_SecondaryTrayWnd", null)) != 0;) yield return h;
    }
/// <summary>Clear and click-through rather than hidden: Explorer keeps showing a hidden bar again, and the two would fight.</summary>
    static void Show(bool on, bool all)
    {
        const long clear = 0x80000 | 0x20;                                      // layered, and transparent to the pointer
        foreach (var h in Bars(all))
        {
            long ex = Native.GetWindowLongPtrW(h, Native.ExStyle); if (on == ((ex & clear) != clear)) continue;
            if (on) { Native.SetLayeredWindowAttributes(h, 0, 255, 2); Native.SetWindowLongPtrW(h, Native.ExStyle, (nint)(ex & ~clear)); Native.RedrawWindow(h, 0, 0, 0x485); }
            else { Native.SetWindowLongPtrW(h, Native.ExStyle, (nint)(ex | clear)); Native.SetLayeredWindowAttributes(h, 0, 0, 2); }
        }
    }

    public static void Hide()
    {
        try
        {
            if (!File.Exists(Note)) { Directory.CreateDirectory(Store.Folder); File.WriteAllText(Note, State.ToString()); }
            if (guard is not { HasExited: false }) guard = Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "BreakwaterGuard.exe"), ["--guard", Environment.ProcessId.ToString(), "--data", Store.Folder]) { UseShellExecute = false });
            if ((State & 1) == 0) State = 1;                                    // gives its strip of the screen back
            away = true; timer ??= new(TimeSpan.FromMilliseconds(400), DispatcherPriority.Background, (_, _) => Keep(), App.Ui); timer.Start(); Keep();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { Log.Error("taskbar", e); Restore(); }      // without its guard it stays where it is
    }
    /// <summary>A bar that Explorer made anew is cleared as well; and a peek ends once the pointer and the keyboard have left it.</summary>
    static void Keep()
    {
        if (!away) return;
        if (peeking)
        {
            Native.GetCursorPos(out var p); var over = Native.Class(Native.GetAncestor(Native.WindowFromPoint(p), 2)); var front = Native.Class(Native.GetForegroundWindow());
            visited |= Shell(over); bool bar = front is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";      // the bar keeps the keyboard after the pointer has gone, which matters only to someone using the keyboard
            idle = Shell(over) || Shell(front) && !(bar && visited) ? 0 : idle + 1; if (idle < 3) return; peeking = false;
        }
        if (Store.Now.AllMonitors) Show(false, true); else Show(false, false);
    }
    static bool Shell(string c) => c is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "TopLevelWindowForOverflowXamlIsland" or "NotifyIconOverflowWindow" or "Windows.UI.Core.CoreWindow" or "XamlExplorerHostIslandWindow" or "#32768";
    /// <summary>Other apps' tray icons live only in the Windows bar, so this shows it for as long as it is being used.</summary>
    public static void Peek() { if (!away) return; peeking = true; visited = false; idle = -8; Show(true, false); Native.SetForegroundWindow(Native.FindWindowW("Shell_TrayWnd", null)); }
    public static void Restore()
    {
        away = peeking = false; timer?.Stop();
        try { if (!File.Exists(Note)) return; Show(true, true); State = int.TryParse(File.ReadAllText(Note), out var s) ? s & 3 : 0; File.Delete(Note); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("taskbar", e); }
    }
    /// <summary>Runs in BreakwaterGuard.exe.</summary>
    public static void Guard(int pid) { try { Process.GetProcessById(pid).WaitForExit(); } catch (ArgumentException) { } Restore(); }
}

/// <summary>Space set aside on a screen edge the way Windows expects, when the user asks for it.</summary>
sealed class Reserve : IDisposable
{
    Native.AppBar bar; public Rect32 At => bar.Rect;
    public Reserve(nint hwnd, Screen32 s, bool top, double height)
    {
        bar = new() { Size = Marshal.SizeOf<Native.AppBar>(), Hwnd = hwnd, Edge = top ? 1u : 3u, Message = 0x8001 }; Native.SHAppBarMessage(0, ref bar); int h = (int)Math.Round(height * s.Scale);
        bar.Rect = top ? new(s.Bounds.L, s.Bounds.T, s.Bounds.R, s.Bounds.T + h) : new(s.Bounds.L, s.Bounds.B - h, s.Bounds.R, s.Bounds.B); Native.SHAppBarMessage(2, ref bar);
        bar.Rect = top ? bar.Rect with { B = bar.Rect.T + h } : bar.Rect with { T = bar.Rect.B - h }; Native.SHAppBarMessage(3, ref bar);
    }
    public void Dispose() => Native.SHAppBarMessage(1, ref bar);
}

/// <summary>Every surface on every screen in use, and what connects them.</summary>
sealed class Shell : IDisposable
{
    readonly List<DockBar> docks = []; readonly List<Rail> rails = []; readonly List<Reserve> reserves = []; static readonly Dictionary<nint, int> feet = [];
    Toast? toast; FocusCapsule? session; Player? player; Arrival? arrival; readonly DispatcherTimer edge = new() { Interval = TimeSpan.FromMilliseconds(140) }; int rest; string look = ""; bool building;
    public static double GlassFade { get; private set; }
    /// <summary>The chosen finish, or the one Pebblewick's weather suggests when that is switched on.</summary>
    public static Finish Glass => Store.Now.AutoGlass && Bridge.Town is { Shown: true } t ? Finish.Named(FromTown(t)) : Finish.Named(Store.Now.Finish);
    public static string FromTown(World t)
    {
        string w = t.Weather.ToLowerInvariant(), p = t.Phase.ToLowerInvariant(); if (w.Contains("storm") || w.Contains("thunder")) return "Cobalt"; if (w.Contains("rain") || w.Contains("drizzle")) return "Lagoon"; if (w.Contains("snow") || w.Contains("fog")) return "Frost";
        return p.Contains("dawn") || p.Contains("sunrise") || p.Contains("dusk") || p.Contains("sunset") || p.Contains("golden") ? "Ember" : p.Contains("night") ? "Cobalt" : "Crystal";
    }
    /// <summary>Where the dock stands: the usable area, or the edge of the space kept for it.</summary>
    public static Rect32 DockArea(Screen32 s) => feet.TryGetValue(s.Handle, out var b) ? s.Work with { B = b } : s.Work;
    public DockBar Main => docks[0];

    public Shell()
    {
        Build(); Desktop.Changed += OnWindows; Store.Changed += OnStore; Comfort.Changed += Refresh; Media.Changed += OnMedia; Focus.Changed += OnFocus; Bridge.Changed += OnBridge; Devices.Arrived += OnArrived; edge.Tick += (_, _) => Edge();
        OnMedia(); Tucks();
    }
    static string Shape { get { var s = Store.Now; return $"{s.AllMonitors},{s.HideTaskbar},{s.ReserveSpace},{(s.ReserveSpace ? s.Size + s.Gap : 0)}"; } }
    void Build()
    {
        building = true; look = Shape; var s = Store.Now; var use = Native.Screens().Where(x => s.AllMonitors || x.Primary).ToArray(); feet.Clear();
        foreach (var x in use) { var r = new Rail(x); rails.Add(r); if (s.ReserveSpace) { reserves.Add(new(r.Hwnd, x, true, Rail.Height)); } }
        if (s.ReserveSpace) use = [.. use.Select(x => Native.ScreenOf(x.Handle) ?? x)];
        foreach (var x in use) { var d = new DockBar(x); docks.Add(d); if (s.ReserveSpace) { var r = new Reserve(d.Hwnd, x, false, d.BedNow.height + s.Gap + 4); reserves.Add(r); feet[x.Handle] = r.At.B; } }
        toast = new(use[0]); session = new(use[0]); player = new(docks[0]); arrival = new(use[0]); building = false;
    }
    void Clear()
    {
        Panel.DropAll(); Ghost.Hide(); foreach (var d in new IDisposable?[] { player, session, toast, arrival }) d?.Dispose(); foreach (var r in reserves) r.Dispose(); foreach (var d in docks) d.Dispose(); foreach (var r in rails) r.Dispose(); reserves.Clear(); docks.Clear(); rails.Clear();
    }
    public void Screens() { if (building) return; Compose.DropDevice(); Clear(); Build(); OnMedia(); OnFocus(); Tucks(); }
    public void Dispose()
    {
        Desktop.Changed -= OnWindows; Store.Changed -= OnStore; Comfort.Changed -= Refresh; Media.Changed -= OnMedia; Focus.Changed -= OnFocus; Bridge.Changed -= OnBridge; Devices.Arrived -= OnArrived; edge.Stop(); Clear();
    }
    public void Say(string text) => toast?.Say(text);
    bool hint; public void Hint(bool on) { if (hint == on) return; hint = on; if (on) toast?.Say("Drop on the dock to keep it on the File Shelf", true); else toast?.Dismiss(); }
    public void Search() { if (rails.Count > 0) SearchPanel.For(ScreenHere()).Toggle(); }
    public void Switcher() { var s = ScreenHere(); Fan.OpenSwitcher(docks.FirstOrDefault(d => d.Screen.Handle == s.Handle) ?? Main); }
    public void TakeFocus() => Main.TakeFocus();
    Screen32 ScreenHere() { Native.GetCursorPos(out var p); var m = Native.MonitorFromPoint(p, 2); return rails.FirstOrDefault(r => r.Screen.Handle == m)?.Screen ?? rails[0].Screen; }

    void OnWindows() { foreach (var d in docks) d.Sync(); Tucks(); if (Panel.Active is Fan f) f.Refresh(); }
    void Tucks() { foreach (var d in docks) d.Settle(); foreach (var r in rails) r.Settle(); player?.Settle(); session?.Settle(); if (docks.Any(d => d.Tucked) || rails.Any(r => r.Tucked)) edge.Start(); else edge.Stop(); }
    /// <summary>While something is tucked away, looks seven times a second whether the pointer has come to rest on the edge. A strip of our own there would swallow clicks meant for the window below.</summary>
    void Edge()
    {
        Native.GetCursorPos(out var p); bool down = Native.GetAsyncKeyState(1) < 0; object? at = down ? null : (object?)rails.FirstOrDefault(r => r.Tucked && p.X >= r.Screen.Bounds.L && p.X < r.Screen.Bounds.R && p.Y >= r.Screen.Bounds.T && p.Y <= r.Screen.Bounds.T + 1)
            ?? docks.FirstOrDefault(d => { var b = d.Bounds; var (l, w, _, _) = d.BedNow; return d.Tucked && p.X >= b.L + l * d.Scale && p.X < b.L + (l + w) * d.Scale && p.Y >= b.B - 5 && p.Y < b.B + 1; });
        rest = at == null ? 0 : rest + 1; if (rest < 2) return; rest = 0; if (at is Rail r2) r2.Arrive(); else ((DockBar)at!).Arrive();
    }
    void OnStore()
    {
        if (Store.Now.HideTaskbar) Taskbar.Hide(); else Taskbar.Restore(); if (look != Shape) { Screens(); return; }
        Refresh();
    }
    public void Refresh() { GlassFade = .52; foreach (var d in docks) { d.Restyle(); d.Sync(); } foreach (var r in rails) r.Restyle(); Panel.RestyleAll(); toast?.Restyle(); session?.Restyle(); player?.Restyle(); arrival?.Restyle(); OnMedia(); Tucks(); }
    string song = ""; void OnMedia()
    {
        var t = Media.Now; if (t != null) foreach (var d in docks) { d.Bed.Album(t.Tone, t.Lit, t.Pale); }
        foreach (var d in docks) d.Wake(); player?.Update(); session?.Update(); foreach (var r in rails) r.Update(); if (t is { Playing: true } && song != t.Title) { song = t.Title; Bridge.Event("playback.started"); }
    }
    void OnFocus() { session?.Update(); player?.Update(); foreach (var r in rails) r.Update(); foreach (var d in docks) d.Wake(); }
    string? post; string town = ""; void OnBridge()
    {
        foreach (var r in rails) r.Update(); var g = Glass.Name; if (g != town) { town = g; GlassFade = 1.8; foreach (var d in docks) d.Restyle(); Panel.RestyleAll(); }
        if (Bridge.Post is { } p && p != post) { post = p; Say("The Pebblewick Post is ready"); }
    }
    void OnArrived(AudioDevice d) { foreach (var x in docks) x.Glint(); if (Desktop.Fullscreen.Count == 0 && !Scenes.Quiet) arrival?.Card(d); Bridge.Event("output.changed"); }
}

/// <summary>The companions are separate programs. Breakwater asks them, and starts them only when told to.</summary>
static class Companion
{
    public static AppInfo? Find(string name) => Catalog.Apps.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    public static string State(string name) => Bridge.Has(name.ToLowerInvariant()) ? name == "Pebblewick" ? Bridge.Town is { } t ? !t.Shown ? "Resting" : string.Join(", ", new[] { t.Phase, t.Weather }.Where(s => s != "")) : "Connected" : Bridge.Pet?["visible"]?.GetValue<bool>() == false ? "Out of sight" : "Out and about" : Process.GetProcessesByName(name).Length > 0 ? "Running without the link" : Find(name) != null ? "Not running" : "Not installed";
    public static async void Toggle(string name)
    {
        var id = name.ToLowerInvariant();
        if (Bridge.Has(id)) { var r = await Bridge.Request(id, new() { ["toggle"] = true }); if (r != "accepted") App.Notice($"{name} is busy and kept things as they are."); return; }
        if (Process.GetProcessesByName(name).Length > 0) { App.Notice($"This version of {name} does not have the Breakwater link yet."); return; }
        if (Find(name) is not { } a) { App.Notice($"{name} is not installed on this PC."); return; }
        App.Notice(await Catalog.Launch(a.Target) is { } why ? $"{name} did not open. {why}" : $"Opening {name}…");
    }
    public static async void OpenPost() { if (await Bridge.Request("pebblewick", new() { ["open"] = "post" }) != "accepted") App.Notice("Pebblewick could not open the Post just now."); }
}

/// <summary>The thin bar along the top.</summary>
sealed class Rail : IDisposable
{
    public const double Height = 30;
    public readonly Screen32 Screen; readonly Overlay glass; readonly Window win; readonly ContainerVisual root = Compose.C.CreateContainerVisual(); readonly SpriteVisual back = Compose.C.CreateSpriteVisual(), tint = Compose.C.CreateSpriteVisual(), line = Compose.C.CreateSpriteVisual();
    readonly CompositionColorBrush colour = Compose.C.CreateColorBrush(); readonly Dictionary<string, Button> keys = []; readonly TranslateTransform slide = new(); readonly TextBlock clock = Ui.Text("", 13); readonly DispatcherTimer minute = new(), leave = new() { Interval = TimeSpan.FromMilliseconds(700) };
    Spring up = new(1); bool tucked, over; readonly DockPanel row;
    public nint Hwnd => win.Handle();
    public bool Tucked => tucked && !Gone; bool Gone => Desktop.Fullscreen.Contains(Screen.Handle);
    public Rail(Screen32 s)
    {
        Screen = s; int h = (int)Math.Round(Height * s.Scale); var r = new Rect32(s.Bounds.L, s.Bounds.T, s.Bounds.R, s.Bounds.T + h); glass = new("Breakwater rail glass", r);
        root.RelativeSizeAdjustment = Vector2.One; foreach (var v in new[] { back, tint, line }) { v.RelativeSizeAdjustment = Vector2.One; root.Children.InsertAtTop(v); }
        back.Brush = Compose.LiveBackdrop(); tint.Brush = colour; line.RelativeSizeAdjustment = new(1, 0); line.Size = new(0, 1); line.RelativeOffsetAdjustment = new(0, 1, 0); line.Offset = new(0, -1, 0); line.Brush = Compose.C.CreateColorBrush(GlassBody.Ui("#ffffff14")); glass.Root.Children.InsertAtTop(root);
        win = Ui.Clear("Breakwater rail", glass.Hwnd, false);
        var left = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left }; var right = new StackPanel { Orientation = Orientation.Horizontal };
        bool roomy = s.Bounds.W / s.Scale > 950, middling = s.Bounds.W / s.Scale > 650;
        void Key(StackPanel to, string id, object face, string name, Action<double> act, bool show = true)
        {
            if (!show) return; Button b = null!; b = Ui.Button(face, name, () => act(b.TranslatePoint(new(0, 0), win).X), null, 6, new(8, 0, 8, 0)); b.Height = 25; Ui.SetHover(b, Ui.B("#ffffff24")); b.ToolTip = new ToolTip { Content = name, Background = Ui.B("#202024"), Foreground = Brushes.White, BorderBrush = Ui.B("#ffffff30") }; keys[id] = b; to.Children.Add(b);
        }
        TextBlock T(string x, int weight = 450) => Ui.Text(x, 13, weight);
        Key(left, "start", Ui.Icon("win", 15), "Start", x => StartPanel.For(s).Toggle()); Key(left, "about", T("Breakwater", 650), "Breakwater settings", _ => SettingsWindow.Open()); Key(left, "spaces", T("Spaces"), "Workspaces and history", x => SpacesPanel.For(s, x).Toggle(), roomy);
        Key(left, "town", T("Pebblewick"), "Pebblewick", _ => Companion.Toggle("Pebblewick"), middling); Key(left, "volt", T("Volt"), "Volt", _ => Companion.Toggle("Volt"), middling); Key(left, "finish", T("Finish"), "Glass finishes", x => FinishPanel.For(s, x).Toggle(), roomy);
        Key(left, "edge", T("Contour"), "Contour or straight edge", _ => Store.Set(v => v with { Contour = !v.Contour }), roomy); Key(left, "focus", Ui.Row(7, Ui.Icon("moon", 14), T("Focus")), "25-minute focus", _ => { if (Focus.On) Focus.Stop(); else Focus.Start(); }); Key(left, "tour", T("Play tour"), "Play the motion tour", _ => Tour.Toggle(), roomy);
        Key(right, "tray", Ui.Icon("tray", 15), "Tray icons and notifications", _ => Taskbar.Peek()); Key(right, "bt", Ui.Icon("bt", 16), "Bluetooth", _ => ControlPanel.For(s).Toggle(), roomy); Key(right, "pods", Ui.Icon("pods", 16), "Audio devices", _ => DevicesPanel.For(s).Toggle()); Key(right, "music", Ui.Icon("music", 16), "Now playing", _ => ControlPanel.For(s).Toggle(true), middling);
        Key(right, "hub", Ui.Icon("win", 15), "Windows settings", _ => HubPanel.For(s).Toggle(), roomy); Key(right, "search", Ui.Icon("spot", 16), "Search", _ => SearchPanel.For(s).Toggle()); Key(right, "cc", Ui.Icon("cc", 16), "Control Center", _ => ControlPanel.For(s).Toggle(false)); Key(right, "clock", clock, "Calendar", _ => AgendaPanel.For(s).Toggle());
        DockPanel.SetDock(right, Dock.Right); row = new() { Margin = new(11, 0, 11, 0), RenderTransform = slide, Children = { right, left } }; win.Content = new Border { Background = Brushes.Transparent, Child = row };
        win.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) Panel.CloseActive(); }; win.MouseEnter += (_, _) => { over = true; leave.Stop(); }; win.MouseLeave += (_, _) => { over = false; leave.Start(); }; leave.Tick += (_, _) => { leave.Stop(); Settle(); };
        minute.Tick += (_, _) => Time(); Time(); Panel.Switched += Update; win.Place(r); Restyle(); Update(); Settle(true); if (!tucked) up.Snap(0); glass.Show(true); win.Show(); win.Place(r); Frame.Run(Step);
    }
    void Time() { var n = DateTime.Now; clock.Text = n.ToString("ddd d MMM") + "   " + n.ToShortTimeString(); AutomationProperties.SetName(keys["clock"], "Calendar, " + clock.Text); minute.Interval = TimeSpan.FromMilliseconds(60_050 - n.Second * 1000 - n.Millisecond); minute.Start(); }
    public void Restyle() { bool hc = Comfort.HighContrast, solid = Comfort.Opaque; back.IsVisible = !solid; colour.Color = GlassBody.Ui(hc ? "#000000" : solid ? "#17171b" : "#07070a80"); ((TextBlock)((Button?)keys.GetValueOrDefault("edge"))?.Content!)?.SetCurrentValue(TextBlock.TextProperty, Store.Now.Contour ? "Contour" : "Prism"); Update(); }
    public void Update()
    {
        var on = Panel.Active switch { StartPanel => "start", SpacesPanel => "spaces", FinishPanel => "finish", DevicesPanel => "pods", HubPanel => "hub", SearchPanel => "search", ControlPanel => "cc", AgendaPanel => "clock", _ => "" };
        foreach (var (id, b) in keys) { bool lit = id == on || id == "focus" && Focus.On || id == "town" && Bridge.Town?.Shown == true || id == "volt" && Bridge.Pet?["visible"]?.GetValue<bool>() == true; b.Background = lit ? Ui.B("#ffffff24") : Brushes.Transparent; AutomationProperties.SetItemStatus(b, lit ? "On" : ""); }
        keys["tray"].Visibility = Store.Now.HideTaskbar ? Visibility.Visible : Visibility.Collapsed;
        if (keys.TryGetValue("tour", out var t)) ((TextBlock)t.Content).Text = Tour.Running ? "Stop tour" : "Play tour";
    }
    public void Settle(bool now = false) { bool hide = Gone || !over && Panel.Active is null or Fan && (Store.Now.AutoHide || Desktop.Maximized.Contains(Screen.Handle) && !Store.Now.ReserveSpace); if (hide == tucked && !now) return; tucked = hide; up.Target = hide ? 1 : 0; if (!hide) win.Show(); Frame.Run(Step); }
    public void Arrive() { tucked = false; up.Target = 0; win.Show(); Frame.Run(Step); leave.Stop(); leave.Start(); }
    bool Step(double dt, double now) { if (win.Handle() == 0) return false; bool m = up.Step(dt, Comfort.Still ? 200 : 24, 1, .002); root.Offset = new(0, (float)(-up.X * (Height + 2) * Screen.Scale), 0); slide.Y = -up.X * (Height + 2); if (!m && tucked) win.Hide(); return m; }
    public void Dispose() { Panel.Switched -= Update; minute.Stop(); leave.Stop(); win.Close(); glass.Dispose(); }
}

/// <summary>The notification-area icon: the way in when everything else is hidden, and the way out.</summary>
sealed class Tray : IDisposable
{
    public const int Message = 0x8000 + 77;
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Data { public int Size; public nint Hwnd; public uint Id, Flags, Callback; public nint Icon; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip; public uint State, Mask; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info; public uint Version; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Title; public uint InfoFlags; public Guid Item; public nint Balloon; }
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIconW(uint m, ref Data d);
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern uint ExtractIconExW(string file, int i, out nint big, out nint small, uint n);
    [DllImport("user32")] static extern nint CreatePopupMenu(); [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool AppendMenuW(nint m, uint f, nint id, string? s);
    [DllImport("user32")] static extern int TrackPopupMenuEx(nint m, uint f, int x, int y, nint h, nint p); [DllImport("user32")] static extern bool DestroyMenu(nint m); [DllImport("user32")] static extern bool DestroyIcon(nint i);
    Data d; readonly nint big;
    public Tray(nint hwnd) { ExtractIconExW(Environment.ProcessPath!, 0, out big, out var icon, 1); d = new() { Size = Marshal.SizeOf<Data>(), Hwnd = hwnd, Id = 1, Flags = 1 | 2 | 4 | 0x80, Callback = Message, Icon = icon, Tip = "Breakwater", Info = "", Title = "", Version = 4 }; Add(); }
    public void Add() { Shell_NotifyIconW(0, ref d); Shell_NotifyIconW(4, ref d); }
    public void OnMessage(nint l)
    {
        int what = (int)(l & 0xFFFF); if (what is 0x400 or 0x401) { SettingsWindow.Open(); return; } if (what != 0x7B) return;
        var m = CreatePopupMenu(); void Item(int id, string s, bool on = false) => AppendMenuW(m, on ? 8u : 0, id, s);
        Item(1, "Settings"); Item(2, "Search"); Item(3, "Control Center"); Item(4, "Move to the dock"); AppendMenuW(m, 0x800, 0, null); Item(5, "Hide the dock until needed", Store.Now.AutoHide); Item(6, "Bring back the Windows taskbar"); AppendMenuW(m, 0x800, 0, null); Item(9, "Exit Breakwater");
        Native.GetCursorPos(out var p); Native.SetForegroundWindow(d.Hwnd); int pick = TrackPopupMenuEx(m, 0x100 | 0x20, p.X, p.Y, d.Hwnd, 0); DestroyMenu(m);
        var s = Native.Screens()[0]; switch (pick) { case 1: SettingsWindow.Open(); break; case 2: App.Shell?.Search(); break; case 3: ControlPanel.For(s).Launch(); break; case 4: App.Shell?.TakeFocus(); break; case 5: Store.Set(v => v with { AutoHide = !v.AutoHide }); break; case 6: Store.Set(v => v with { HideTaskbar = false, ReserveSpace = false }); Taskbar.Restore(); break; case 9: App.Quit(); break; }
    }
    public void Dispose() { Shell_NotifyIconW(2, ref d); DestroyIcon(d.Icon); DestroyIcon(big); }
}
