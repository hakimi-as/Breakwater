using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>One widget out on the desktop: glass around the same tile that Home shows. It sits below every app and never takes the keyboard from one.</summary>
sealed class Widget : Sheet
{
    public readonly int Id; public Float At; public Screen32 Screen; Action? tick; Func<bool>? held; string key = ""; public bool Carried; Border? box; public bool Leaving;
    Grid? mini; FrameworkElement? big; double full, high, q; bool small, toned; Action? landed; void Tint() { if (q > .4 == toned) return; toned = !toned; Restyle(); }
    protected override (double, double, double, double) Flow => small ? (25, .89, 23, .92) : mini != null ? (22, .93, 22, .93) : base.Flow;
    static double Fit => App.Shell?.Main.Fit ?? 1;
    /// <summary>Turns into the tile it is on the dock, or back, around the pointer at p. It can be turned round halfway.</summary>
    public void Small(bool on, Point32 p, bool jump = false)
    {
        if (small == on || Leaving) return; small = on; if (mini == null) { big = (FrameworkElement)Host.Child; Host.Child = null; big.Width = full - 18; mini = Compact.Face(Id, Fit); Host.Child = new Canvas { Children = { big, mini } }; } if (jump) q = on ? 1 : 0; Tint();
        var now = Now; double W = Math.Round((on ? Compact.Wide(Id) * Fit : full) * K), H = Math.Round((on ? Compact.Tall * Fit : high) * K), fx = now.Width > 0 ? M.Clamp((p.X - now.X) / now.Width) : .5, fy = now.Height > 0 ? M.Clamp((p.Y - now.Y) / now.Height) : .5; Place(Math.Round(p.X - fx * W), Math.Round(p.Y - fy * H), W, H, jump);
    }
    /// <summary>It is on its way to the dock, whatever moves the place there meanwhile. then: it has arrived.</summary>
    public void Settle(Action then) { var t = Target; landed = then; Small(true, new((t.L + t.R) / 2, (t.T + t.B) / 2)); Wake(); }
    protected override bool Extra(double dt, double now)
    {
        if (mini == null || big == null) return false; q = M.Clamp(q + (small ? dt : -dt) * 1000 / (Comfort.Still ? 80 : 235)); Tint(); var r = Now; double W = r.Width / K, H = r.Height / K; big.Opacity = 1 - M.Clamp((q * 235 - 50) / 95); mini.Children[0].Opacity = M.Clamp(q * 235 / 220); mini.Children[1].Opacity = M.Clamp((q * 235 - 95) / 125); mini.Width = W; mini.Height = H; Canvas.SetLeft(mini, -9); Canvas.SetTop(mini, -9); Canvas.SetLeft(big, (W - full) / 2); Canvas.SetTop(big, (H - high) / 2); Radius = M.Mix(Round, Compact.Round * Fit, q);
        bool still = Travel < 1 && q == (small ? 1 : 0); if (still && landed is { } then) { landed = null; Win.Dispatcher.BeginInvoke(then); } if (still && !small && !Carried && !Leaving) Win.Dispatcher.BeginInvoke(() => { if (mini != null && !small && !Carried && !Leaving) Build(); }); return q is > 0 and < 1;
    }
    static double Round => Store.Now.WidgetRound; static bool Bare => Store.Now.WidgetGlass == 2 && !Comfort.Opaque;
    public Widget(Float at, Screen32 s) : base("Breakwater widget, " + Boards.Widgets[at.Id], s.Scale, Store.Now.WidgetRound, false, new(9)) { (Id, At, Screen) = (at.Id, at, s); Origin = new(.5f, .5f); Rise = 0; Build(); }
    public static double Wide(int id, bool wide) => id == 0 || wide ? 325 : 215;
    public override void Restyle()
    {
        if (At == null) { base.Restyle(); return; } var s = Store.Now; double tint = s.WidgetGlass == 1 ? s.WidgetTint : 17, blur = s.WidgetGlass == 1 ? s.WidgetBlur : 12; Radius = Round; string[] night = ["0e111f", "0e1a2a", "0a1a24", "0d0b22"]; Body.Visual.IsVisible = !Bare || mini != null;
        Body.SetFinish(new("Widget", "#00000000", toned && Id != 0 ? Compact.Tone(Id) : $"#{night[s.NotchSky]}{(int)(tint * 2.55):x2}", "#ffffff", "#09091933", blur), mini != null ? .1 : .3, (float)Math.Min(1, blur / 22));
    }
    /// <summary>Glass, tint and corners change in place; the tile is made anew only when it shows something else.</summary>
    public void Style() { Restyle(); Rebuild(); Wake(); }
    public void Build()
    {
        key = Key(); Button B(string icon, string name, Action go) { var b = Tiles.Round(icon, name, go, 26, null, 14); return b; } var name = Ui.Row(7, Ui.Icon(Boards.Glyphs[Id], 15), Ui.Text(Boards.Widgets[Id], 12, 500)); var keys = Ui.Row(2); if (Id != 0) keys.Children.Add(B(At.Wide ? "shrink" : "pop", At.Wide ? "Make this widget small" : "Make this widget wide", () => Widgets.Resize(Id))); keys.Children.Add(B("backin", "Return to the notch", () => Widgets.Return(Id)));
        var cap = new Border { Background = Brushes.Transparent, Cursor = Cursors.SizeAll, Padding = new(8, 0, 0, 4), Child = Ui.Sides(name, keys) }; Widgets.Grab(cap, () => this, null);
        var (view, move, _, hold) = Tiles.Make(Id, 138, Math.Max(9, Round - 6), Id != 0 || Bare, Act, null); (tick, held) = (move, hold); box = new Border { Child = view, CornerRadius = new(Math.Max(9, Round - 6)), Background = Id is 1 or 10 or 0 || Bare ? null : Ui.B("#10101922") }; var all = Ui.Column(0, cap, box); if (Bare) all.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 1, Opacity = .55 };
        if (Id is 0 or 1 or 2 or 4) all.MouseRightButtonUp += (_, e) => { e.Handled = true; Native.GetCursorPos(out var p); PlacePanel.Show(Screen, Id, (p.X - Screen.Bounds.L) / K, Math.Min((p.Y - Screen.Bounds.T) / K + 8, Screen.Bounds.H / K - 200)); }; all.Background = Brushes.Transparent;
        double w = Wide(Id, At.Wide), h = Fill(all, w); bool was = mini != null; (mini, big, small, toned, q, full, high) = (null, null, false, false, 0, w, h); Radius = Round; if (was) Restyle(); var a = Screen.Work; double W = Math.Round(w * K), H = Math.Round(h * K); if (!Carried) Place(Math.Round(a.L + At.X * Math.Max(0, a.W - W)), Math.Round(a.T + At.Y * Math.Max(0, a.H - H)), W, H); tick();
    }
    static readonly HashSet<int> quiet = [2, 3, 6, 8, 9, 13]; string Key() => Tiles.Key(Id) + At.Wide + (quiet.Contains(Id) ? Tiles.Say(Id) : ""); public void Rebuild() { if (mini == null && held?.Invoke() != true) Build(); } public void Tick() { if (mini != null || held?.Invoke() == true) return; if (Key() != key) Build(); else tick?.Invoke(); }
    void Act() { if (Id == 4) { Tiles.Toggle(); return; } if (Id == 9) { Standby.Show(Screen); return; } App.Shell?.NotchOn(Screen)?.Go(Tiles.Opens[Id]); }
    /// <summary>Under every app, or just above the desktop itself while Windows is showing that.</summary>
    public void Sink(bool raised) { const uint f = Native.NoActivate | Native.NoMove | Native.NoSize; Native.SetWindowPos(Glass.Hwnd, raised ? -1 : 1, 0, 0, 0, 0, f); Native.SetWindowPos(Win.Handle(), raised ? -1 : 1, 0, 0, 0, 0, f); if (!raised) Native.SetWindowPos(Glass.Hwnd, Win.Handle(), 0, 0, 0, 0, f); }
    public nint Hwnd => Win.Handle();
    /// <summary>Flies up into the notch, or fades when motion is off.</summary>
    public void Home() { Leaving = true; var b = Screen.Bounds; if (!Comfort.Still) Place((b.L + b.R) / 2 - 60 * K, b.T, 120 * K, 33 * K); Dismiss(); }
    protected override void Hidden() { if (Leaving) Win.Dispatcher.BeginInvoke(Dispose); }
    /// <summary>Where it is now, as a share of the room there is on the screen under its middle.</summary>
    public Float Spot() { var t = Target; var s = Native.ScreenOf(Native.MonitorFromPoint(new((t.L + t.R) / 2, (t.T + t.B) / 2), 2)) ?? Screen; Screen = s; var a = s.Work; return At with { Screen = s.Name, X = M.Clamp((t.L - a.L) / Math.Max(1.0, a.W - t.W)), Y = M.Clamp((t.T - a.T) / Math.Max(1.0, a.H - t.H)) }; }
}

/// <summary>Which widgets are out. The settings say so, and this keeps exactly one window for each of them.</summary>
static class Widgets
{
    static readonly Dictionary<int, Widget> all = []; static readonly DispatcherTimer beat = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(500) }; static bool raised, wired, hidden;
    public static Berth Where(int id) => Store.Now.WidgetsDocked.Contains(id) ? Berth.Dock : Out(id) ? Berth.Desktop : Berth.Home; public static bool Out(int id) => Store.Now.WidgetsOut.Any(w => w.Id == id); public static int Count => all.Count; public static IEnumerable<Widget> All => all.Values;
    static void Wire()
    {
        if (wired) return; wired = true; Store.Changed += () => { if ((Store.Touched & Touch.Widget) != 0) Sync(); if ((Store.Touched & Touch.Widget) != 0 || (Store.Touched & Touch.Notch) != 0) foreach (var w in all.Values) w.Style(); }; Comfort.Changed += () => { foreach (var w in all.Values) w.Style(); }; void Tick() { foreach (var w in all.Values) w.Tick(); }
        beat.Tick += (_, _) => { if (!hidden) Tick(); }; Media.Changed += Tick; Focus.Changed += Tick; Desk.Changed += Tick; Weather.Changed += Tick; Prayer.Changed += Tick; Devices.Changed += Tick; Audio.Changed += Tick; Planner.Changed += Tick; Desktop.Changed += Settle;
    }
    /// <summary>Makes the windows match the settings. A screen that is gone gives its widgets to the main one; its own place is kept for when it returns.</summary>
    public static void Sync()
    {
        Wire(); var want = Store.Now.NotchHome ? Store.Now.WidgetsOut : []; var screens = Native.Screens(); foreach (var w in all.Values.Where(w => want.All(x => x.Id != w.Id)).ToArray()) { all.Remove(w.Id); w.Home(); }
        foreach (var f in want) { var s = On(f, screens); if (all.TryGetValue(f.Id, out var w)) { if (w.K == s.Scale) { if (w.At != f || w.Screen != s) { w.At = f; w.Screen = s; w.Build(); } continue; } all.Remove(f.Id); w.Dispose(); } all[f.Id] = w = new(f, s); w.Reveal(); w.Sink(raised); } if (all.Count > 0) beat.Start(); else beat.Stop(); Settle();
    }
    public static Screen32 On(Float f, Screen32[] screens) => screens.FirstOrDefault(x => x.Name == f.Screen) ?? screens.FirstOrDefault(x => x.Primary) ?? screens[0];
    /// <summary>Everything goes with the shell and comes back from the settings.</summary>
    public static void Clear() { foreach (var w in all.Values) w.Dispose(); all.Clear(); beat.Stop(); }
    /// <summary>Show Desktop lifts Windows' desktop above everything. While it is above our widgets they go up with it, and down again after.</summary>
    static void Settle()
    {
        if (all.Count == 0) return; bool up = Covered(all.Values.First().Hwnd); hidden = App.Locked || Desktop.Fullscreen.Count > 0 && all.Values.All(w => Desktop.Fullscreen.Contains(w.Screen.Handle)); if (up == raised) return; raised = up; foreach (var w in all.Values) w.Sink(up);
    }
    static bool Covered(nint mine) { var front = Native.GetForegroundWindow(); if (Native.Class(front) is not ("WorkerW" or "Progman")) return false; if (raised) return true; for (var h = front; h != 0; h = Native.GetWindow(h, 2)) if (h == mine) return true; return false; }

    /// <summary>Out of sight on a display that is given to a game.</summary>
    public static void Quiet() { foreach (var w in all.Values) if (Game.Here(w.Screen.Handle)) w.Dismiss(); else if (!w.Open) { w.Reveal(); w.Sink(raised); } }
    /// <summary>Puts one out where there is room: left and right in turn, further down each time.</summary>
    public static void Pull(int id, Screen32 s, bool wide = false) { if (Out(id)) return; int n = Store.Now.WidgetsOut.Length; double w = Widget.Wide(id, wide) * s.Scale, W = Math.Max(1, s.Work.W - w), H = Math.Max(1, s.Work.H - 185 * s.Scale); Keep(new(id, s.Name, M.Clamp(n % 2 == 1 ? 1 - 36 * s.Scale / W : 36 * s.Scale / W), M.Clamp((45 + n / 2 * 226 % (H / s.Scale)) * s.Scale / H), wide)); }
    static void Keep(Float f) => Store.Set(s => s.Put(f.Id, f));
    public static void Return(int id) => Store.Set(s => s.Put(id));
    public static void ReturnAll() => Store.Set(s => s with { WidgetsOut = [], WidgetsDocked = [] });
    /// <summary>The same journeys as with the pointer, chosen from a menu.</summary>
    public static void Move(int id, Screen32 s, Berth to)
    {
        var from = Where(id); if (from == to || App.Shell is not { } shell) return; Widget x; var b = s.Bounds; if (from == Berth.Dock) { x = shell.Main.Take(id); x.Reveal(); x.Sink(true); } else if (all.Remove(id, out var there)) { x = there; x.Sink(true); } else { x = new(new(id, s.Name, 0, 0, false), s); x.Place((b.L + b.R) / 2 - 60 * s.Scale, b.T, 120 * s.Scale, 33 * s.Scale, true); x.Reveal(); x.Sink(true); }
        shell.Say(Lang.S(Boards.Widgets[id]) + ": " + Lang.S(to switch { Berth.Dock => "On the dock", Berth.Desktop => "On desktop", _ => "Back in the notch" }));
        if (to == Berth.Dock) { shell.NotchOn(s)?.Shut(false); Store.Set(o => o.Put(id, null, true)); shell.Main.Land(x); return; } if (from == Berth.Dock) shell.Main.Forgo(); if (to == Berth.Home) { Store.Set(o => o.Put(id)); x.Home(); return; }
        x.Leaving = true; x.Dismiss(); Pull(id, s);
    }
    public static void Resize(int id) => Store.Set(s => s with { WidgetsOut = [.. s.WidgetsOut.Select(w => w.Id == id ? w with { Wide = !w.Wide } : w)] });

    // ---- dragging, from the notch or on the desktop
    public static bool Near(Point32 p, Screen32 s) => p.Y < s.Bounds.T + 76 * s.Scale && p.Y >= s.Bounds.T && Math.Abs(p.X - (s.Bounds.L + s.Bounds.R) / 2.0) < 125 * s.Scale;
    /// <summary>handle: what is pressed. have: the widget, which may be made on the spot. from: the notch it is pulled out of. A lost pointer or Escape puts it back where it was.</summary>
    public static void Grab(FrameworkElement handle, Func<Widget> have, Notch? from, DockBar? shelf = null)
    {
        Point32 down = default, last = default; Widget? w = null; Notch? near = null; DockBar? over = null; DockBar? asked = null; bool pressed = false; Rect32 was = default;
        void Stop(bool keep)
        {
            pressed = false; InputManager.Current.PreProcessInput -= Key; var x = w; w = null; bool home = near != null; var dock = over; near?.Welcome(false); near = null; over = null; if (handle.IsMouseCaptured) handle.ReleaseMouseCapture(); if (x == null) return; x.Carried = false; if (from != null) from.Busy = false;
            if (keep && !home && dock != null) { all.Remove(x.Id); Store.Set(s => s.Put(x.Id, null, true)); dock.Land(x); from?.Shut(false); return; } if (!keep && shelf != null) { shelf.Land(x); return; } asked?.Forgo(); shelf?.Forgo(); asked = null;
            if (!keep) { if (from != null) { x.Leaving = true; x.Dismiss(); from.Rebuild(); } else { x.Carry(was.L, was.T); x.Build(); x.Sink(raised); } return; } if (home) { if (from != null) { x.Leaving = true; x.Dismiss(); from.Rebuild(); } else { Return(x.Id); if (shelf != null) x.Home(); } return; }
            x.At = x.Spot(); all[x.Id] = x; x.Sink(raised); Keep(x.At); from?.Shut(false);
        }
        void Key(object s, PreProcessInputEventArgs e) { if (e.StagingItem.Input is KeyEventArgs { Key: System.Windows.Input.Key.Escape } k && k.RoutedEvent == Keyboard.PreviewKeyDownEvent) { k.Handled = true; Stop(false); } }
        handle.PreviewMouseLeftButtonDown += (_, e) => { if (from == null && e.OriginalSource is DependencyObject o && Inside(o, handle)) return; down = Native.Pressed(); pressed = true; if (from == null && shelf == null) handle.CaptureMouse(); };
        handle.PreviewMouseMove += (_, e) =>
        {
            if (!pressed || e.LeftButton != MouseButtonState.Pressed) { pressed = false; return; } Native.GetCursorPos(out var p); double k = from?.Screen.Scale ?? shelf?.Scale ?? 1; if (w != null && Native.GetAsyncKeyState(0x1b) < 0) { Stop(false); return; } if (w == null) { if (Math.Abs(p.X - down.X) + Math.Abs(p.Y - down.Y) < 7 * k) return; if (from != null) from.Busy = true; w = have(); w.Carried = true; was = w.Target; last = down; handle.CaptureMouse(); InputManager.Current.PreProcessInput += Key; if (from != null) { w.Carry(p.X - w.Target.W / 2, p.Y - 18 * w.K); last = p; } if (from != null || shelf != null) w.Reveal(); w.Sink(true); }
            w.Nudge(p.X - last.X, p.Y - last.Y); last = p; var on = Native.ScreenOf(Native.MonitorFromPoint(p, 2)); var n = on != null && Near(p, on) ? App.Shell?.NotchOn(on) : null; if (n != near) { near?.Welcome(false); near = n; near?.Welcome(true); }
            var d = on != null && Compact.Takes(w.Id) ? App.Shell?.DockOn(on) : null; if (d != asked) { asked?.Forgo(); asked = d; } over = d?.Offer(w.Id, p) == true ? d : null; w.Small(over != null, p);
        };
        handle.PreviewMouseLeftButtonUp += (_, e) => { if (w != null) { e.Handled = true; Stop(true); } else { pressed = false; if (from == null && shelf == null && handle.IsMouseCaptured) handle.ReleaseMouseCapture(); } }; handle.LostMouseCapture += (_, _) => { if (w != null) handle.Dispatcher.BeginInvoke(() => { if (w != null && !handle.IsMouseCaptured) Stop(false); }); };
        static bool Inside(DependencyObject o, DependencyObject top) { for (; o != null && o != top; o = VisualTreeHelper.GetParent(o)) if (o is Button) return true; return false; }
    }
}
