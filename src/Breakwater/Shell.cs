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
    /// <summary>The real thing only in an ordinary run. Tests, probes and throwaway data folders get one that does nothing.</summary>
    public static IPower Power { get; private set; } = new DryPower();
    /// <summary>Windows was about to end the session and did not.</summary>
    public static event Action? SessionKept;
    public static bool Locked { get; private set; }
    public static void Notice(string text) { if (Current != null) Ui.BeginInvoke(() => Shell?.Say(text)); }
    /// <summary>Something did not work.</summary>
    public static void Fail(string text) { if (Current != null) Ui.BeginInvoke(() => Shell?.Say(text, Weight.Bad)); }
    /// <summary>Something was done that can be taken back.</summary>
    public static void Undoable(string text, Action undo) { if (Current != null) Ui.BeginInvoke(() => Shell?.Say(text, Weight.Act, Lang.S("Undo"), undo)); }
    static readonly uint command = Native.RegisterWindowMessageW("Breakwater.Tide.Command"), taskbarCreated = Native.RegisterWindowMessageW("TaskbarCreated");
    const string MessageTitle = "Breakwater messages"; static HwndSource? messages; static Tray? tray; static int faults; static bool closing;

    [STAThread]
    static int Main(string[] args)
    {
        int at = Array.IndexOf(args, "--data"); if (at >= 0 && at + 1 < args.Length) Store.Folder = Path.GetFullPath(args[at + 1]);
        if (args.Contains("--selftest")) return SelfTest.Run();
        if (args is ["--walls", var to, ..]) return Backdrop.Photos(to, args.Length > 2 ? args[2].Split(',', StringSplitOptions.RemoveEmptyEntries) : [], args.Length > 3 ? [.. args[3].Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture))] : [8]);
        if (args is ["--worlds", var into, var which, ..]) return World.Sheets(into, which, args[3..]);
        if (args is ["--world", var world, ..]) return World.Window(world);
        if (args is ["--guard", var pid, ..]) { Taskbar.Guard(int.Parse(pid)); return 0; }
        if (args.Contains("--restore")) { Send(2); Taskbar.Restore(); return 0; }
        if (args.Contains("--exit")) { Send(2); return 0; }
        if (!args.Any(a => a is "--data" or "--probe" or "--drag")) Power = new WindowsPower();
        using var one = new Mutex(true, @"Local\Breakwater.Tide.1", out bool first);
        if (!first) { Send(args.Contains("--safe") ? 3 : 1); return 0; }
        if (args.Contains("--safe")) { Taskbar.Restore(); Store.Load(); Safe(); }
        ToolTipService.InitialShowDelayProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(600)); ToolTipService.BetweenShowDelayProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(70));
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.Resources.MergedDictionaries.Add(new() { Source = new("pack://application:,,,/Breakwater;component/Theme.xaml") });
        app.DispatcherUnhandledException += (_, e) => { if (e.Exception.HResult == unchecked((int)0x88980406)) Bail(); Log.Error("ui", e.Exception); e.Handled = true; if (++faults > 20) Quit(); };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception x) Log.Error("fatal", x); Taskbar.Restore(); };
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Error("task", e.Exception); e.SetObserved(); };
        app.Startup += async (_, _) => { try { await Begin(args); } catch (Exception e) { Log.Error("start", e); MessageBox.Show("Breakwater could not start, and has left your desktop as it was.\n\n" + e.Message, "Breakwater"); Quit(); } };
        Dispatcher.Run(); return 0;                                              // not Application.Run: that quits as soon as Windows asks whether the session may end, even if another app then says no
    }
    public static void Safe() { Store.Cancel(); Store.Set(s => s with { HideTaskbar = false, RailEdge = Edge.Keep, DockEdge = Edge.Float, Shortcuts = false, AllMonitors = false }); }
    static void Send(int what) { var h = Native.FindWindowW(null!, MessageTitle); if (h == 0) return; Native.PostMessageW(h, command, what, 0); for (int i = 0; what == 2 && i < 40 && Native.IsWindow(h); i++) Thread.Sleep(50); }

    static async Task Begin(string[] args)
    {
        Store.Load(); if (!Store.Now.HideTaskbar) Taskbar.Restore();
        messages = new(new HwndSourceParameters(MessageTitle) { Width = 0, Height = 0, WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80 }); messages.AddHook(Hook);
        Comfort.Start(); Frame.Run((_, _) => false); await Catalog.Load(); Desktop.Start();
        Audio.Start(); Devices.Start(); _ = Media.Start(); _ = Radios.Start();
        if (Store.Now.HideTaskbar) Taskbar.Hide();
        Desk.Start(); Shell = new(); Activity.Start(); Focus.Resume(Desk.Now.Timer, DateTimeOffset.UtcNow); Standby.Watch(); Wall.Start(); Widgets.Sync(); System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged += (_, _) => Ui.BeginInvoke(() => Share.Now?.End("The network changed.")); Brightness.Start(Native.Screens()[0].Handle);
        Microsoft.Win32.SystemEvents.SessionSwitch += (_, e) => { bool on = e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock; if (on || e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) Ui.BeginInvoke(() => { Locked = on; if (on) { Standby.Wake(); Share.Now?.End("The PC was locked."); } Shell?.Notches(); Wall.Rest(); }); }; Keys(); Store.Changed += Keys;
        tray = new(messages.Handle); if (Store.Damaged) Notice("A settings or notes file could not be read. It was kept as a .damaged file in Breakwater's folder.");
        if (args.Contains("--probe")) Probe.Run(); if (args.Contains("--drag")) Probe.Drag();
        if (args.Contains("--safe")) SettingsWindow.Open();
    }
    /// <summary>The desktop compositor restarted. Leave at once, so nothing of ours can bring it down a second time. shortcut: it does not come back by itself, relaunch once if that proves annoying.</summary>
    static void Bail() { Log.Write("The Windows compositor restarted; Breakwater closed."); Taskbar.Restore(); Environment.Exit(3); }
    static bool keysOn;
    /// <summary>Off until asked for. Alt+Tab is never touched.</summary>
    static void Keys()
    {
        if (keysOn == Store.Now.Shortcuts || messages == null) return; keysOn = Store.Now.Shortcuts; var taken = 0; foreach (var (id, key) in new[] { (1, 0x4Bu), (2, 0x57u), (3, 0x44u), (4, 0x4Eu) }) if (!keysOn) Native.UnregisterHotKey(messages.Handle, id); else if (!Native.RegisterHotKey(messages.Handle, id, 0x4003, key)) taken++;
        if (taken > 0) Notice($"{taken} of the shortcuts belong to another app already.");
    }
    static DispatcherTimer? rebuild; static bool woke;
    static nint Hook(nint h, int m, nint w, nint l, ref bool done)
    {
        if (m == 0x31E) Bail();
        if (m == 0x16) { if (w != 0) Taskbar.Restore(); else { SessionKept?.Invoke(); if (Store.Now.HideTaskbar) Taskbar.Hide(); Later(); } return 0; }        // the session is ending, or something stopped it
        if (m == 0x1A && w == 0x14) Wall.Heard();
        if (m == command) { if (w == 2) Ui.BeginInvoke(Quit); else Ui.BeginInvoke(() => { if (w == 3) Safe(); SettingsWindow.Open(); }); }
        else if (m == taskbarCreated) { tray?.Add(); if (Store.Saved.HideTaskbar) Taskbar.Hide(); else Taskbar.Restore(); Shell?.Forget(); Later(); Wall.Again(); }
        else if (m is 0x7E or 0x2E0 || m == 0x1A && w == 0x2F || m == 0x218 && w is 7 or 18) { if (m == 0x218) woke = true; Later(); }      // displays, scale, the usable area, waking up
        else if (m == 0x312) { if (w == 1) Shell?.Search(); else if (w == 2) Shell?.Switcher(); else if (w == 4) Shell?.NotchHere().Toggle(); else Shell?.TakeFocus(); }
        else if (m == Tray.Message) tray?.OnMessage(l);
        return 0;
    }
    /// <summary>Displays settle in several steps; act once.</summary>
    public static void Later() { if (rebuild == null) { rebuild = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(450) }; rebuild.Tick += (_, _) => { rebuild.Stop(); Shell?.Reflow(); Wall.Shape(); if (woke) { woke = false; Audio.Refresh(); Desktop.Scan(); } }; } rebuild.Stop(); rebuild.Start(); }
    public static void Quit()
    {
        if (closing) return; closing = true;
        foreach (var step in new Action[] { () => tray?.Dispose(), Taskbar.Restore, Wall.Stop, () => Shell?.Dispose(), Desktop.Stop, Audio.Stop, Brightness.Stop, () => messages?.Dispose() }) try { step(); } catch (Exception e) { Log.Error("exit", e); }
        Pack.Stop(); Current.Shutdown(); Ui.InvokeShutdown();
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
    public static bool Away => away;
    static Process? guard; static bool away, peeking, visited; static int idle; static DispatcherTimer? timer;
    /// <summary>The bar on the main screen, and those on the others.</summary>
    static IEnumerable<nint> Bars(bool first, bool others)
    {
        if (first && Native.FindWindowW("Shell_TrayWnd", null) is var main && main != 0) yield return main;
        for (nint h = 0; others && (h = Native.FindWindowExW(0, h, "Shell_SecondaryTrayWnd", null)) != 0;) yield return h;
    }
/// <summary>Clear and click-through rather than hidden: Explorer keeps showing a hidden bar again, and the two would fight.</summary>
    static void Show(bool on, bool others, bool first = true)
    {
        const long clear = 0x80000 | 0x20;                                      // layered, and transparent to the pointer
        foreach (var h in Bars(first, others))
        {
            long ex = Native.GetWindowLongPtrW(h, Native.ExStyle); if (on == ((ex & clear) != clear)) continue;
            if (on) { Native.SetLayeredWindowAttributes(h, 0, 255, 2); Native.SetWindowLongPtrW(h, Native.ExStyle, (nint)(ex & ~clear)); Native.RedrawWindow(h, 0, 0, 0x485); }
            else { Native.SetWindowLongPtrW(h, Native.ExStyle, (nint)(ex | clear)); Native.SetLayeredWindowAttributes(h, 0, 0, 2); }
        }
    }

    public static void Hide()
    {
        Tally.Hit("taskbar.hide");
        try
        {
            if (!File.Exists(Note)) { Directory.CreateDirectory(Store.Folder); File.WriteAllText(Note, State.ToString()); }
            if (guard is not { HasExited: false }) { Tally.Hit("guard"); guard = Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "BreakwaterGuard.exe"), ["--guard", Environment.ProcessId.ToString(), "--data", Store.Folder]) { UseShellExecute = false }); }
            if ((State & 1) == 0) State = 1;                                    // gives its strip of the screen back
            away = true; timer ??= new(TimeSpan.FromMilliseconds(400), DispatcherPriority.Input, (_, _) => Keep(), App.Ui); timer.Start(); Keep();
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
        bool all = Store.Saved.AllMonitors; Show(false, all); if (!all) Show(true, true, false);      // by what was applied, not a preview; a screen we have left gets its bar back
    }
    static bool Shell(string c) => c is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "TopLevelWindowForOverflowXamlIsland" or "NotifyIconOverflowWindow" or "Windows.UI.Core.CoreWindow" or "XamlExplorerHostIslandWindow" or "#32768";
    /// <summary>Other apps' tray icons live only in the Windows bar, so this shows it for as long as it is being used.</summary>
    public static void Peek() { if (!away) return; peeking = true; visited = false; idle = -8; Show(true, false); Native.SetForegroundWindow(Native.FindWindowW("Shell_TrayWnd", null)); }
    public static void Restore()
    {
        Tally.Hit("taskbar.restore"); away = peeking = false; timer?.Stop();
        try { if (!File.Exists(Note)) return; if (Native.FindWindowW("Shell_TrayWnd", null) == 0) return;      // Explorer is away: the note stays for when it is back
            Show(true, true); State = int.TryParse(File.ReadAllText(Note), out var s) ? s & 3 : 0; File.Delete(Note); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("taskbar", e); }
    }
    /// <summary>Runs in BreakwaterGuard.exe.</summary>
    public static void Guard(int pid) { try { Process.GetProcessById(pid).WaitForExit(); } catch (ArgumentException) { } Restore(); }
}

/// <summary>Space set aside on a screen edge the way Windows expects, when the user asks for it. One registration lives as long as its window and is only ever moved.</summary>
sealed class Reserve : IDisposable
{
    readonly nint hwnd, screen; readonly bool top; readonly double k; Native.AppBar bar; bool listed; int want;
    public Rect32? At => listed ? bar.Rect : null;
    public Reserve(nint hwnd, Screen32 s, bool top)
    {
        (this.hwnd, screen, k, this.top) = (hwnd, s.Handle, s.Scale, top);
        HwndSource.FromHwnd(hwnd)?.AddHook((nint h, int m, nint w, nint l, ref bool done) => { if (m == 0x8001 && w == 1) App.Later(); return 0; });      // someone else's bar moved
    }
    /// <summary>Height in DIPs; none gives the strip back. True when Windows had to lay the screen out again.</summary>
    public bool Set(double height)
    {
        int px = (int)Math.Round(height * k); if (px <= 0) { bool was = listed; Dispose(); return was; } if (Native.ScreenOf(screen) is not { } s) return false;
        if (!listed) { bar = new() { Size = Marshal.SizeOf<Native.AppBar>(), Hwnd = hwnd, Message = 0x8001 }; Tally.Hit("appbar.add"); Native.SHAppBarMessage(0, ref bar); listed = true; want = 0; }
        var b = bar with { Edge = top ? 1u : 3u, Rect = top ? new(s.Bounds.L, s.Bounds.T, s.Bounds.R, s.Bounds.T + px) : new(s.Bounds.L, s.Bounds.B - px, s.Bounds.R, s.Bounds.B) };
        Native.SHAppBarMessage(2, ref b); b.Rect = top ? b.Rect with { B = b.Rect.T + px } : b.Rect with { T = b.Rect.B - px };
        if (want == px && b.Rect == bar.Rect) return false; want = px; Tally.Hit("appbar.set"); Native.SHAppBarMessage(3, ref b); bar = b; return true;
    }
    /// <summary>Explorer restarted and knows nothing of us.</summary>
    public void Forget() => listed = false;
    public void Dispose() { if (!listed) return; listed = false; Tally.Hit("appbar.remove"); Native.SHAppBarMessage(1, ref bar); }
}

/// <summary>Every surface on every screen in use, and what connects them.</summary>
sealed class Shell : IDisposable
{
    readonly List<DockBar> docks = []; readonly List<Rail> rails = []; readonly List<Notch> notches = []; static readonly Dictionary<nint, int> feet = [];
    Toast? toast; Player? player; readonly DispatcherTimer edge = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(140) }; object? resting; long since; string look = ""; bool building;
    public static double GlassFade { get; private set; }
    public static Finish Glass => Finish.Named(Store.Now.Finish);
    /// <summary>Where the dock stands: the usable area, or the edge of the space kept for it.</summary>
    public static Rect32 DockArea(Screen32 s) => feet.TryGetValue(s.Handle, out var b) ? s.Work with { B = b } : s.Work;
    public DockBar Main => docks[0];
    public DockBar? DockOn(Screen32 s) => docks.FirstOrDefault(d => d.Screen.Handle == s.Handle);
    public bool Ready => docks.Count > 0 && rails.Count > 0 && !building;
    public nint RailHwnd => rails[0].Hwnd;

    public Shell()
    {
        Build(); Desktop.Changed += OnWindows; Store.Changed += OnStore; Store.Committed += OnCommit; Comfort.Changed += Refresh; Media.Changed += OnMedia; Focus.Changed += OnFocus; Devices.Heard += OnHeard; edge.Tick += (_, _) => Edge();
        OnMedia(); Tucks(); follow.Tick += (_, _) => Follow();
    }
    /// <summary>The only things that need new windows: which screens there are, how large, and which of them are ours.</summary>
    static string Shape => Store.Saved.AllMonitors + string.Join(";", Native.Screens().Select(s => $"{s.Handle},{s.Bounds.L},{s.Bounds.T},{s.Bounds.W},{s.Bounds.H},{s.Scale},{s.Primary}"));
    void Build()
    {
        Tally.Hit("build"); building = true; look = Shape; var s = Store.Saved; var use = Native.Screens().Where(x => s.AllMonitors || x.Primary).ToArray(); feet.Clear();
        foreach (var x in use) rails.Add(new(x)); foreach (var x in use) docks.Add(new(x)); Strips();
        toast = new(use[0]) { Floor = () => docks.Count > 0 ? docks[0].Ceiling : use[0].Bounds.B }; player = new(docks[0]); docks[0].Carries = true; docks[0].Stock(true); foreach (var x in use) notches.Add(new(x, rails.First(r => r.Screen.Handle == x.Handle).Hwnd)); building = false;
    }
    void Clear()
    {
        Tally.Hit("clear"); Widgets.Clear(); Cutouts.Clear(); Panel.DropAll(); Ghost.Hide(); foreach (var n in notches) n.Dispose(); foreach (var d in new IDisposable?[] { player, toast }) d?.Dispose(); foreach (var d in docks) d.Dispose(); foreach (var r in rails) r.Dispose(); docks.Clear(); rails.Clear(); notches.Clear();
    }
    public void Screens() { if (building) return; Tally.Hit("screens"); Compose.DropDevice(); Cutouts.Again(() => { Clear(); Build(); }); OnMedia(); OnFocus(); Tucks(); Widgets.Sync(); }
    public void Dispose()
    {
        Desktop.Changed -= OnWindows; Store.Changed -= OnStore; Store.Committed -= OnCommit; Comfort.Changed -= Refresh; Media.Changed -= OnMedia; Focus.Changed -= OnFocus; Devices.Heard -= OnHeard; edge.Stop(); Clear();
    }
    /// <summary>Not over a full-screen app. Whatever it was stays in the notch's list.</summary>
    public void Say(string text, Weight w = Weight.Word, string? act = null, Action? go = null) { if (rails.Count > 0 && !Desktop.Taken(rails[0].Screen.Handle)) toast?.Say(text, w, act, go); }
    public void Reword(string act, string text) => toast?.Reword(act, text);
    /// <summary>Takes back a message whose action no longer means anything.</summary>
    public void Unsay(string act) => toast?.Drop(act);
    bool hint; public void Hint(bool on) { if (hint == on) return; hint = on; if (on) toast?.Say("Drop on the dock to keep it on the File Shelf", Weight.Held); else toast?.Dismiss(); }
    public void Search() { if (rails.Count > 0) SearchPanel.For(ScreenHere()).Toggle(); }
    public void Switcher() { var s = ScreenHere(); Fan.OpenSwitcher(docks.FirstOrDefault(d => d.Screen.Handle == s.Handle) ?? Main); }
    public void TakeFocus() => Main.TakeFocus();
    Screen32 ScreenHere() { Native.GetCursorPos(out var p); var m = Native.MonitorFromPoint(p, 2); return rails.FirstOrDefault(r => r.Screen.Handle == m)?.Screen ?? rails[0].Screen; }

    readonly Follower follower = new(); readonly DispatcherTimer follow = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(250) };
    void Follow() { var s = Store.Now; var w = Desktop.Windows.FirstOrDefault(x => x.Hwnd == Desktop.Front); int to = follower.See(w?.Exe == null ? null : Path.GetFileNameWithoutExtension(w.Exe), s.NotchSpace, s.NotchFollow && s.NotchHome, s.NotchFollows, Environment.TickCount64 / 1000.0); if (to >= 0) Store.Drift(x => x with { NotchSpace = to }); if (follower.Waiting) follow.Start(); else follow.Stop(); }
    public void Tuck() => Tucks();
    void OnWindows() { Follow(); Game.Watch(); foreach (var d in docks) d.Sync(); Tucks(); if (Panel.Active is Fan f) f.Refresh(); }
    void Tucks() { foreach (var d in docks) d.Settle(); foreach (var r in rails) r.Settle(); player?.Settle(); foreach (var n in notches) n.Settle(); if (docks.Any(d => d.Tucked) || rails.Any(r => r.Tucked) || notches.Any(n => n.Leans) || Store.Now.NotchMode == NotchMode.Invisible || Store.Now.NotchKeys) edge.Start(); else edge.Stop(); }
    /// <summary>While something is tucked away, looks seven times a second whether the pointer has come to rest on the edge. A strip of our own there would swallow clicks meant for the window below.</summary>
    Notch? spent; bool pressed; readonly Typing typing = new();
    void Edge()
    {
        typing.Look(); Native.GetCursorPos(out var p); int key = Native.GetAsyncKeyState(1); bool down = key < 0, close = false;
        // A click there was meant for the window below, so the notch waits until the pointer has left and come back. A button already down on arrival is a drag.
        var lip = notches.FirstOrDefault(n => n.Lip(p)); if (lip == null) spent = null; else if (lip.Open || (key & 1) != 0 || down && !pressed) spent = lip; pressed = down; foreach (var x in notches) x.Hold(down && x == lip && x != spent);
        foreach (var d in docks) if (d.Folded) { bool n0 = !down && d.Reach(p).near; d.Near(n0); close |= n0; } foreach (var x in notches) close |= x.Duck(p, key != 0 || Native.GetAsyncKeyState(2) != 0); var pace = TimeSpan.FromMilliseconds(close ? 40 : 140); if (edge.Interval != pace) edge.Interval = pace;      // closer attention only while the pointer is close
        object? at = down ? null : notches.FirstOrDefault(n => n != spent && n.Waits(p)) ?? (object?)rails.FirstOrDefault(r => r.Tucked && !notches.Any(n => n.Area.Contains(p.X, p.Y)) && p.X >= r.Screen.Bounds.L && p.X < r.Screen.Bounds.R && p.Y >= r.Screen.Bounds.T && p.Y <= r.Screen.Bounds.T + 1)
            ?? (object?)docks.FirstOrDefault(d => { if (d.Folded) return d.Reach(p).on; var b = d.Bounds; var (l, w, _, _) = d.BedNow; return d.Tucked && p.X >= b.L + l * d.Scale && p.X < b.L + (l + w) * d.Scale && p.Y >= b.B - 5 && p.Y < b.B + 1; });
        long now = Environment.TickCount64; if (at != resting) { resting = at; since = now; } if (at == null || now - since < (at is DockBar { Folded: true } ? 155 : at is Notch && at == lip ? NotchState.Dwell * 1000 : 125)) return; resting = null; if (at is Notch n) n.Peek(); else if (at is Rail r2) r2.Arrive(); else ((DockBar)at!).Arrive();
    }
    /// <summary>The strips kept at the top and bottom, by what was applied. Each edge has its own rule, and an unchanged strip is left alone.</summary>
    void Strips()
    {
        var s = Store.Saved; foreach (var r in rails) r.Space.Set(s.RailEdge == Breakwater.Edge.Keep ? Rail.Height : 0);
        foreach (var d in docks) { d.Space.Set(s.DockEdge == Breakwater.Edge.Keep ? d.Needs(s) : 0); if (d.Space.At is { } at) feet[d.Screen.Handle] = at.B; else feet.Remove(d.Screen.Handle); d.Stand(); }
    }
    public void Forget() { foreach (var r in rails) r.Space.Forget(); foreach (var d in docks) d.Space.Forget(); }
    /// <summary>Windows changed something about the screens. New windows only when the screens themselves are different.</summary>
    public void Reflow() { if (building) return; if (look != Shape) Screens(); else { Strips(); Tucks(); } }
    void OnCommit()
    {
        if (Store.Saved.HideTaskbar != Taskbar.Away) { if (Taskbar.Away) Taskbar.Restore(); else Taskbar.Hide(); }
        if (look != Shape) { Screens(); return; } Strips(); Tucks(); foreach (var r in rails) r.Update();
    }
    /// <summary>A preview or a kept change, once a frame: each surface hears only about what concerns it.</summary>
    void OnStore()
    {
        var t = Store.Touched; const Touch dock = Touch.Size | Touch.Lens | Touch.Glass;
        if ((t & Touch.Glass) != 0) { GlassFade = glass == Glass.Name ? .07 : .52; glass = Glass.Name; foreach (var r in rails) r.Restyle(); Panel.RestyleAll(); Cutouts.Restyle(); toast?.Restyle(); foreach (var n in notches) n.Restyle(); player?.Restyle(); }
        if ((t & dock) != 0) foreach (var d in docks) d.Restyle(t);
        if ((t & Touch.Pins) != 0) foreach (var d in docks) d.Sync();
        if ((t & (Touch.Widget | Touch.Notch)) != 0) foreach (var d in docks) d.Stock(); if ((t & (Touch.Player | Touch.Lens)) != 0) player?.Update();
        if ((t & Touch.Lens) != 0) foreach (var r in rails) r.Restyle();
    }
    string glass = "";
    /// <summary>The dock has another amount of room for the player.</summary>
    public void Song() => player?.Update();
    public bool Detached => player?.Floating == true;
    public Notch NotchHere() { var s = ScreenHere(); return notches.FirstOrDefault(n => n.Screen.Handle == s.Handle) ?? notches[0]; }
    public Notch? NotchOn(Screen32 s) => notches.FirstOrDefault(n => n.Screen.Handle == s.Handle);
    /// <summary>Whether they may be seen, or what they may say, has changed.</summary>
    bool hushed;
    public void Notches() { bool turned = hushed != Scenes.Private; hushed = Scenes.Private; if (turned) { Activity.Hush(hushed); Widgets.Hush(hushed); foreach (var r in rails) r.Coming(); } foreach (var n in notches) { n.Settle(); if (Scenes.Private) n.Shut(false); n.Restyle(); } if (Scenes.Private) Panel.CloseActive(false); Cutouts.Settle(); foreach (var d in docks) d.Stock(); player?.Update(); }
    public void Refresh() { GlassFade = .52; foreach (var d in docks) { d.Restyle(); d.Sync(); d.Fill(); } foreach (var r in rails) r.Restyle(); Panel.RestyleAll(); toast?.Restyle(); foreach (var n in notches) n.Restyle(); player?.Restyle(); OnMedia(); Tucks(); }
    void OnMedia()
    {
        var t = Media.Now; if (t != null) foreach (var d in docks) { d.Bed.Album(t.Tone, t.Lit, t.Pale); }
        foreach (var d in docks) d.Wake(); player?.Update(); foreach (var r in rails) r.Update(); 
    }
    void OnFocus() { player?.Update(); foreach (var r in rails) r.Update(); foreach (var d in docks) { d.Wake(); if (!d.Tucked) d.Fill(); } }
    /// <summary>Each screen decides for itself, and says why when it stays quiet.</summary>
    void OnHeard(News n)
    {
        if (n.Device is not { } d) return; if (n.What == What.Gone) { Activity.Gone(d.Key); foreach (var r in rails) r.Badge(false); return; } if (n.Introduces) { foreach (var x in docks) x.Glint(); }
        string? off = n.What == What.Fallback && Media.Halted ? "the pause is shown instead" : !Store.Now.DeviceCards && !d.Demo ? "cards are off" : Scenes.Quiet ? Scenes.Current + " is on" : !n.Introduces && n.What is not (What.Current or What.Output or What.Fallback) ? "nothing new to show" : null; Activity.Arrived(n, off == null); bool seen = false;
        foreach (var x in notches) { var why = off ?? x.Arrive("device"); seen |= why == null; Devices.Trace($"{Devices.Tag(d.Key)} on screen {notches.IndexOf(x) + 1}: {why ?? "shown"}"); } if (n.Introduces && !seen) foreach (var r in rails) r.Badge(true);
    }
}

/// <summary>The thin bar along the top.</summary>
sealed class Rail : IDisposable
{
    public const double Height = 36;
    public readonly Screen32 Screen; readonly Overlay glass; readonly Window win; readonly ContainerVisual root = Compose.C.CreateContainerVisual(); readonly SpriteVisual tint = Compose.C.CreateSpriteVisual(), shade = Compose.C.CreateSpriteVisual(), lip = Compose.C.CreateSpriteVisual(), line = Compose.C.CreateSpriteVisual();
    readonly CompositionColorBrush colour = Compose.C.CreateColorBrush(), edge = Compose.C.CreateColorBrush(); readonly Dictionary<string, Button> keys = []; readonly TranslateTransform slide = new(); readonly TextBlock clock = Ui.Text("", 13, 600), date = Ui.Text("", 12, 400, .72), name = Ui.Text("Desktop", 13, 600), charge = Ui.Text("", 12, 600, .9); readonly Border dot = new() { Width = 7, Height = 7, CornerRadius = new(4), Background = Ui.B("#ffd08a"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, -1, -2, 0), Visibility = Visibility.Collapsed }; readonly DispatcherTimer minute = new(DispatcherPriority.Input), leave = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(700) };
    Spring up = new(1); bool tucked, over; readonly DockPanel row; string among = "";
    // One light goes along with the pointer, and one amber line stands under whatever is open.
    readonly Canvas under = new() { IsHitTestVisible = false }; readonly Border glow = new() { Height = 28, CornerRadius = new(8), Background = Ui.B("#ffffff14"), Width = 32, Opacity = 0 }, mark = new() { Height = 2, Width = 16, CornerRadius = new(1), Background = Ui.B(Token.Amber), Opacity = 0 };
    static string Group(string id) => id switch { "tray" or "music" => "a", "pods" or "bt" or "wifi" or "battery" => "b", "search" or "cc" => "c", "clock" => "d", _ => "" };
    /// <summary>It slides along within a group of keys. From one group to another it fades over, for what lies between is not a key.</summary>
    static void Slip(Border b, double x, double wide, double seen, bool over = false)
    {
        bool jump = Comfort.Still || over || b.Opacity < .05; void To(DependencyProperty p, double v, int ms) => b.BeginAnimation(p, new System.Windows.Media.Animation.DoubleAnimation(v, TimeSpan.FromMilliseconds(ms)) { From = over && p == UIElement.OpacityProperty && !Comfort.Still ? 0 : null, EasingFunction = new System.Windows.Media.Animation.CubicEase() });
        if (seen > 0) { To(Canvas.LeftProperty, x, jump ? 0 : 180); To(FrameworkElement.WidthProperty, wide, jump ? 0 : 180); } To(UIElement.OpacityProperty, seen, Comfort.Still ? 0 : seen > 0 ? 80 : 110);
    }
    void Mark(Button? b) { if (b is not { ActualWidth: > 0 } || !b.IsDescendantOf(row)) { Slip(mark, 0, 16, 0); return; } Slip(mark, b.TranslatePoint(new(b.ActualWidth / 2 - 8, 0), row).X, 16, 1); }
    bool turned; public nint Hwnd => win.Handle();
    public readonly Reserve Space;
    public bool Tucked => tucked && !Gone; bool Gone => Desktop.Taken(Screen.Handle);
    public Rail(Screen32 s)
    {
        Screen = s; int h = (int)Math.Round(Height * s.Scale); var r = new Rect32(s.Bounds.L, s.Bounds.T, s.Bounds.R, s.Bounds.T + h); glass = new("Breakwater rail glass", r);
        root.RelativeSizeAdjustment = Vector2.One; foreach (var v in new[] { tint, line }) { v.RelativeSizeAdjustment = Vector2.One; root.Children.InsertAtTop(v); }
        tint.Brush = colour; line.RelativeSizeAdjustment = new(1, 0); line.Size = new(0, 1); line.RelativeOffsetAdjustment = new(0, 1, 0); line.Offset = new(0, -1, 0); line.Brush = edge; shade.RelativeSizeAdjustment = Vector2.One; var fall = Compose.C.CreateLinearGradientBrush(); fall.EndPoint = new(0, 1); fall.ColorStops.Add(Compose.C.CreateColorGradientStop(0, GlassBody.Ui("#ffffff06"))); fall.ColorStops.Add(Compose.C.CreateColorGradientStop(1, GlassBody.Ui("#ffffff00"))); shade.Brush = fall; lip.RelativeSizeAdjustment = new(1, 0); lip.Size = new(0, 1); lip.RelativeOffsetAdjustment = new(0, 1, 0); lip.Offset = new(0, -2, 0); lip.Brush = Compose.C.CreateColorBrush(GlassBody.Ui("#ffffff12")); root.Children.InsertAtTop(shade); root.Children.InsertAtTop(lip); glass.Root.Children.InsertAtTop(root);
        win = Ui.Clear("Breakwater rail", glass.Hwnd, false); Space = new(win.Handle(), s, true);
        var left = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left }; var right = new StackPanel { Orientation = Orientation.Horizontal };
        bool roomy = s.Bounds.W / s.Scale > 950, middling = s.Bounds.W / s.Scale > 650;
        void Key(StackPanel to, string id, object face, string name, Action<double> act, bool show = true)
        {
            if (!show) return; Button b = null!; b = Ui.Button(face, name, () => act(b.TranslatePoint(new(0, 0), win).X), null, 8, new(8, 0, 8, 0)); b.Height = 28; b.MinWidth = 32; Ui.SetHover(b, Brushes.Transparent); b.MouseEnter += (_, _) => { bool far = among != Group(id); among = Group(id); Slip(glow, b.TranslatePoint(new(0, 0), row).X, b.ActualWidth, 1, far); }; b.PreviewMouseLeftButtonDown += (_, _) => glow.Background = Ui.B("#ffffff21"); b.PreviewMouseLeftButtonUp += (_, _) => glow.Background = Ui.B("#ffffff14"); if (to == left ? id != "desktop" : id is not ("clock" or "battery")) ((FrameworkElement)face).Opacity = to == left ? .82 : .86; if (to == left) b.Margin = new(id == "file" ? 6 : to.Children.Count > 0 ? 2 : 0, 0, 0, 0); b.ToolTip = new ToolTip { Content = name }; keys[id] = b; to.Children.Add(b);
        }
        void Menu(string id, bool show = true) { var t = Ui.Text(char.ToUpper(id[0]) + id[1..], 13, 400); Key(left, id, t, t.Text + " menu", x => MenuPanel.Show(s, id, x), show); keys.GetValueOrDefault(id)?.SetValue(FrameworkElement.ToolTipProperty, null); }
        name.MaxWidth = roomy ? 190 : 96; date.Visibility = roomy ? Visibility.Visible : Visibility.Collapsed; name.TextTrimming = TextTrimming.CharacterEllipsis; Key(left, "desktop", Ui.Row(8, Ui.Icon("desk", 16), name), "Desktop menu", x => MenuPanel.Show(s, "desktop", x)); foreach (var m in new[] { "file", "view", "window", "help" }) Menu(m, roomy); if (!roomy) Key(left, "all", Ui.Icon("dots", 18), "All menus", x => MenuPanel.Show(s, "all", x));
        coming.MaxWidth = 130; coming.TextTrimming = TextTrimming.CharacterEllipsis; comingSign.Margin = new(0, 0, 7, 0); wait.Margin = new(5, 0, 0, 0); Key(right, "next", new StackPanel { Orientation = Orientation.Horizontal, Children = { comingSign, coming, wait } }, "Next up", _ => App.Shell?.NotchOn(s)?.Go(comes ? "prayer" : "planner"), roomy); if (roomy) { keys["next"].Visibility = Visibility.Collapsed; keys["next"].Margin = new(0, 0, 6, 0); }
        Key(right, "tray", Ui.Icon("tray", 16), "Tray icons and notifications", _ => Taskbar.Peek()); Key(right, "music", Ui.Icon("song", 16), "Now playing", _ => { if (Store.Now.MiniPlayer) ControlPanel.For(s).Toggle(true); else App.Shell?.NotchOn(s)?.Go("music"); }, middling); Key(right, "pods", new Grid { Children = { voice, dot } }, "Sound", _ => { Badge(false); Drawer.For(s).Show("sound", toggle: true); }); Key(right, "bt", Ui.Icon("bt", 16), "Bluetooth", _ => Drawer.For(s).Show("bt", toggle: true), middling); Key(right, "wifi", Ui.Icon("wifi", 16), "Wi-Fi", _ => Drawer.For(s).Show("wifi", toggle: true), middling); Key(right, "battery", charge, "Battery", _ => Drawer.For(s).Show("battery", toggle: true));
        Hint("pods", "Scroll to adjust · Middle-click to mute"); Hint("battery", "Scroll for brightness"); Hint("bt", "Right-click to add a device");
        keys["pods"].PreviewMouseWheel += (_, e) => { e.Handled = true; if (Audio.Output.Ok) volume.Set(Math.Clamp(volume.Shown + Math.Sign(e.Delta) * .02, 0, 1)); }; keys["battery"].PreviewMouseWheel += (_, e) => { e.Handled = true; if (Brightness.Now.Ok) light.Set(Math.Clamp(light.Shown + Math.Sign(e.Delta) * .05, 0, 1)); };
        keys["pods"].PreviewMouseDown += (_, e) => { if (e.ChangedButton == System.Windows.Input.MouseButton.Middle && Audio.Output is { Ok: true } o) { e.Handled = true; _ = Audio.SetMute(false, o.Target, !o.Muted); } }; keys["pods"].MouseRightButtonUp += (_, _) => Drawer.For(s).Show("sound", 2, toggle: true); if (keys.TryGetValue("bt", out var blue)) blue.MouseRightButtonUp += (_, _) => { var d = Drawer.For(s); d.Show("bt"); if (!Blue.Seeking) d.Seek(); };
        void Hint(string id, string how) { if (keys.TryGetValue(id, out var b) && b.ToolTip is ToolTip t) t.Content = Ui.Column(2, Ui.Text((string)t.Content, 12, 600), Ui.Text(how, 11.5, 400, .8)); } Key(right, "search", Ui.Icon("spot", 16), "Search", _ => SearchPanel.For(s).Toggle()); Key(right, "cc", Ui.Icon("cc", 16), "Control Center", _ => ControlPanel.For(s).Toggle(false)); clock.VerticalAlignment = date.VerticalAlignment = VerticalAlignment.Center; System.Windows.Documents.Typography.SetNumeralAlignment(clock, FontNumeralAlignment.Tabular); Key(right, "clock", Ui.Row(roomy ? 8 : 0, date, clock), "Calendar", _ => { if (!turned) AgendaPanel.For(s).Toggle(); }); if (Store.Now.TimeDial) Hint("clock", "Hold and scroll to explore time");
        foreach (var first in new[] { "pods", "search", "clock" }) keys[first].Margin = new(roomy ? 10 : 4, 0, 0, 0);
        // Held and turned, the clock is a dial. The click that ends it opens no calendar.
        var dial = keys["clock"]; var hold = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; void Dial_() { hold.Stop(); if (turned) return; turned = true; var p = DialPanel.For(s); p.Held = () => dial.IsMouseOver || turned; if (Panel.Active != p) p.Launch(false); }
        hold.Tick += (_, _) => Dial_(); dial.PreviewMouseLeftButtonDown += (_, _) => { turned = false; if (Store.Now.TimeDial && !(Panel.Active is DialPanel)) hold.Start(); }; dial.PreviewMouseLeftButtonUp += (_, _) => { hold.Stop(); win.Dispatcher.BeginInvoke(() => turned = false); };
        dial.PreviewMouseWheel += (_, e) => { if (!Store.Now.TimeDial) return; bool open = Panel.Active is DialPanel o && o.On(s); if (!open && e.LeftButton != System.Windows.Input.MouseButtonState.Pressed) return; e.Handled = true; if (!open) Dial_(); DialPanel.For(s).Wheel(e.Delta); };
        dial.MouseRightButtonUp += (_, _) => { if (Store.Now.TimeDial) MenuPanel.Show(s, "clock", dial.TranslatePoint(new(0, 0), win).X); };
        DockPanel.SetDock(right, Dock.Right); row = new() { Children = { right, left } }; under.Children.Add(glow); under.Children.Add(mark); Canvas.SetLeft(glow, 0); Canvas.SetLeft(mark, 0); Canvas.SetTop(glow, (Height - 28) / 2); Canvas.SetTop(mark, Height - 5); win.Content = new Border { Background = Brushes.Transparent, Child = new Grid { Margin = new(16, 0, 16, 0), RenderTransform = slide, Children = { under, row } } };
        win.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) Panel.CloseActive(); }; win.MouseEnter += (_, _) => { over = true; leave.Stop(); }; win.MouseLeave += (_, _) => { over = false; leave.Start(); Slip(glow, 0, 0, 0); glow.Background = Ui.B("#ffffff14"); }; leave.Tick += (_, _) => { leave.Stop(); Settle(); };
        minute.Tick += (_, _) => { Time(); if (Store.Now.NextUp) { if (Store.Saved.Zone != null) Prayer.Look(); Coming(); } }; Time(); Panel.Switched += Update; Desktop.Changed += Update; Battery.Changed += Power; Audio.Changed += Voice; Radios.Changed += Links; Store.Changed += Coming; Planner.Changed += Coming; Desk.Changed += Coming; Prayer.Changed += Coming; Coming(); Power(""); Voice(); Links(); win.Place(r); Restyle(); Update(); Settle(true); if (!tucked) up.Snap(0); glass.Show(true); win.Show(); win.Place(r); Frame.Run(Step);
    }
    void Time() { var n = DateTime.Now; date.Text = n.ToString("ddd d MMM"); clock.Text = n.ToShortTimeString(); AutomationProperties.SetName(keys["clock"], $"Calendar, {date.Text} {clock.Text}"); minute.Interval = TimeSpan.FromMilliseconds(60_050 - n.Second * 1000 - n.Millisecond); minute.Start(); }
    /// <summary>What comes next, once it is near: nothing for most of the day, amber in the last minutes. An entry of the planner is private, a prayer is not.</summary>
    readonly TextBlock coming = Ui.Data("", 12, 600), wait = Ui.Data("", 12, 400, .85); readonly Border comingSign = new() { VerticalAlignment = VerticalAlignment.Center }; bool comes; string told = "";
    public void Coming()
    {
        if (!keys.TryGetValue("next", out var b)) return; var now = DateTimeOffset.Now; var next = Store.Now.NextUp ? FreeTime.Next(now) : null; if (next is not { } n || Scenes.Private && !n.prayer || FreeTime.Soon(now, n.at) is not { } left) { b.Visibility = Visibility.Collapsed; told = coming.Text = wait.Text = ""; AutomationProperties.SetName(b, "Next up"); if (b.ToolTip is ToolTip old) { old.IsOpen = false; old.Content = ""; } return; }
        var say = string.Format(Lang.S("in {0} min"), left); b.Visibility = Visibility.Visible; if (told == n.name + say + n.prayer) return; told = n.name + say + n.prayer; comes = n.prayer; coming.Text = n.name; wait.Text = say; comingSign.Child = Ui.Icon(n.prayer ? "moon" : "date", 14); b.Foreground = Ui.B(left <= FreeTime.Close ? Token.Amber : "#ffffff"); AutomationProperties.SetName(b, $"{n.name} {say}"); if (b.ToolTip is ToolTip t) t.Content = $"{n.name}, {n.at.ToLocalTime():t}";
    }
    /// <summary>Ink, not glass: the dock has the glass, and the notch stays the darkest thing up here.</summary>
    public void Restyle() { bool hc = Comfort.HighContrast; colour.Color = GlassBody.Ui(hc ? "#000000" : Comfort.Opaque ? Token.Bar[..7] : Token.Bar); edge.Color = GlassBody.Ui(hc ? "#ffffff" : "#00000047"); shade.IsVisible = lip.IsVisible = !hc; Update(); }
    public void Update()
    {
        var on = Panel.Active is { } open && open.On(Screen) ? open switch { MenuPanel m => m.Id, Drawer d => d.Page == "sound" ? "pods" : d.Page, DevicesPanel => "pods", SearchPanel => "search", ControlPanel => "cc", AgendaPanel or DialPanel => "clock", _ => "" } : "";
        foreach (var (id, b) in keys) { bool lit = id == on; b.Background = lit ? Ui.B("#ffffff0d") : Brushes.Transparent; AutomationProperties.SetItemStatus(b, lit ? "Open" : ""); }
        Mark(keys.GetValueOrDefault(on)); var front = Desktop.Windows.FirstOrDefault(w => w.Hwnd == Desktop.LastApp && !w.Minimized && w.Monitor == Screen.Handle); name.Text = front == null || Scenes.Private ? "Desktop" : Catalog.PinOf(front)?.Name ?? "Desktop"; AutomationProperties.SetName(keys["desktop"], name.Text + ", desktop menu");
        keys["tray"].Visibility = Store.Saved.HideTaskbar ? Visibility.Visible : Visibility.Collapsed;
    }
    /// <summary>Something arrived that could not be shown.</summary>
    public void Badge(bool on) => dot.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    readonly Border voice = new(); string said = ""; readonly Live volume = new(() => Audio.Output, (t, v) => Audio.SetVolume(false, t, v), App.Notice), light = new(() => Brightness.Now, Brightness.Set, App.Notice);
    /// <summary>The sign for sound is the thing that makes it.</summary>
    void Voice() { string sign = Audio.Output.Muted ? "mute" : Devices.Now is { } d ? DevicesPanel.Glyph(d.Kind) : "sound"; if (sign == said) return; Silhouette.Turn(voice, said, sign, 16); said = sign; }
    void Links() { if (keys.TryGetValue("bt", out var b)) b.Opacity = Radios.Bluetooth.On ? 1 : .6; if (keys.TryGetValue("wifi", out var w)) w.Opacity = Radios.Wifi.On ? 1 : .6; }
    void Power(string _) { bool have = Battery.Percent != null; keys["battery"].Visibility = have ? Visibility.Visible : Visibility.Collapsed; charge.Text = $"{Battery.Percent}%{(Battery.Charging ? " ⚡" : "")}"; AutomationProperties.SetName(keys["battery"], $"Battery {Battery.Percent}%{(Battery.Charging ? ", charging" : "")}"); }
    public void Settle(bool now = false) { bool hide = Gone || !over && Panel.Active is null or Fan && !Desktop.Left.Contains(Screen.Handle) && (Store.Saved.RailEdge == Edge.Auto || Store.Saved.RailEdge == Edge.Maximized && Desktop.Maximized.Contains(Screen.Handle) || Store.Saved.RailEdge == Edge.Hybrid && Desktop.TopClear(Screen.Handle)); if (!Gone) glass.Show(true); else if (tucked && up.Settled) glass.Show(false); if (hide == tucked && !now) return; tucked = hide; up.Target = hide ? 1 : 0; if (!hide) win.Show(); Frame.Run(Step); }
    public void Arrive() { tucked = false; up.Target = 0; win.Show(); Frame.Run(Step); leave.Stop(); leave.Start(); }
    bool Step(double dt, double now) { if (win.Handle() == 0) return false; bool m = up.Step(dt, Comfort.Still ? 200 : up.Target > 0 ? 30 : 27, 1, .002); root.Offset = new(0, (float)(-up.X * (Height + 2) * Screen.Scale), 0); slide.Y = -up.X * (Height + 2); if (!m && tucked) { win.Hide(); if (Gone) glass.Show(false); } return m; }
    public void Dispose() { Panel.Switched -= Update; Desktop.Changed -= Update; Battery.Changed -= Power; Audio.Changed -= Voice; Radios.Changed -= Links; Store.Changed -= Coming; Planner.Changed -= Coming; Desk.Changed -= Coming; Prayer.Changed -= Coming; minute.Stop(); leave.Stop(); Space.Dispose(); win.Close(); glass.Dispose(); }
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
        Item(1, "Settings"); Item(2, "Search"); Item(3, "Control Center"); Item(4, "Move to the dock"); Item(7, "Open the notch"); AppendMenuW(m, 0x800, 0, null); Item(5, "Hide the dock until needed", Store.Saved.Hides); Item(6, "Bring back the Windows taskbar"); AppendMenuW(m, 0x800, 0, null); Item(9, "Exit Breakwater");
        Native.GetCursorPos(out var p); Native.SetForegroundWindow(d.Hwnd); int pick = TrackPopupMenuEx(m, 0x100 | 0x20, p.X, p.Y, d.Hwnd, 0); DestroyMenu(m);
        var s = Native.Screens()[0]; switch (pick) { case 1: SettingsWindow.Open(); break; case 2: App.Shell?.Search(); break; case 3: ControlPanel.For(s).Launch(); break; case 4: App.Shell?.TakeFocus(); break; case 7: App.Shell?.NotchHere().Toggle(); break; case 5: Store.Set(v => v.Hiding(!v.Hides)); break; case 6: Store.Set(v => v with { HideTaskbar = false }); Taskbar.Restore(); break; case 9: App.Quit(); break; }
    }
    public void Dispose() { Shell_NotifyIconW(2, ref d); DestroyIcon(d.Icon); DestroyIcon(big); }
}
