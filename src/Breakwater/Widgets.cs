using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>One widget out on the desktop: a single piece of glass with its face on it. What moves it shows only under the pointer or the keyboard. It sits below every app and never takes the keyboard from one.</summary>
sealed class Widget : Sheet
{
    public readonly int Id; public Float At; public Screen32 Screen; Face? face; string key = ""; public bool Carried; public bool Leaving; Button? main; Canvas? tools; Border? grip; bool steered; Rect32 start;
    Grid? mini; FrameworkElement? big; double full, high, q; bool small, toned; Action? landed; void Tint() { if (q > .4 == toned) return; toned = !toned; Restyle(); }
    protected override (double, double, double, double) Flow => small ? (25, .89, 23, .92) : mini != null ? (22, .93, 22, .93) : base.Flow;
    static double Fit => App.Shell?.Main.Fit ?? 1;
    /// <summary>Turns into the tile it is on the dock, or back, around the pointer at p. It can be turned round halfway.</summary>
    public void Small(bool on, Point32 p, bool jump = false)
    {
        if (small == on || Leaving) return; small = on; if (mini == null) { big = (FrameworkElement)Host.Child; Host.Child = null; big.Width = full; mini = Compact.Face(Id, Fit); Host.Child = new Canvas { Children = { big, mini } }; } if (jump) q = on ? 1 : 0; Tint();
        var now = Now; double W = Math.Round((on ? Compact.Wide(Id) * Fit : full) * K), H = Math.Round((on ? Compact.Tall * Fit : high) * K), fx = now.Width > 0 ? M.Clamp((p.X - now.X) / now.Width) : .5, fy = now.Height > 0 ? M.Clamp((p.Y - now.Y) / now.Height) : .5; Place(Math.Round(p.X - fx * W), Math.Round(p.Y - fy * H), W, H, jump);
    }
    /// <summary>It is on its way to the dock, whatever moves the place there meanwhile. then: it has arrived.</summary>
    public void Settle(Action then) { var t = Target; landed = then; Small(true, new((t.L + t.R) / 2, (t.T + t.B) / 2)); Wake(); }
    protected override bool Extra(double dt, double now)
    {
        if (mini == null || big == null) return false; q = M.Clamp(q + (small ? dt : -dt) * 1000 / (Comfort.Still ? 80 : 235)); Tint(); var r = Now; double W = r.Width / K, H = r.Height / K; big.Opacity = 1 - M.Clamp((q * 235 - 50) / 95); mini.Children[0].Opacity = M.Clamp(q * 235 / 220); mini.Children[1].Opacity = M.Clamp((q * 235 - 95) / 125); mini.Width = W; mini.Height = H; Canvas.SetLeft(big, (W - full) / 2); Canvas.SetTop(big, (H - high) / 2); Radius = M.Mix(Round, Compact.Round * Fit, q);
        bool still = Travel < 1 && q == (small ? 1 : 0); if (still && landed is { } then) { landed = null; Win.Dispatcher.BeginInvoke(then); } if (still && !small && !Carried && !Leaving) Win.Dispatcher.BeginInvoke(() => { if (mini != null && !small && !Carried && !Leaving) Build(); }); return q is > 0 and < 1;
    }
    static double Round => Store.Now.WidgetRound; static bool Bare => Store.Now.WidgetGlass == 2 && !Comfort.Opaque;
    public Widget(Float at, Screen32 s) : base("Breakwater widget, " + Boards.Widgets[at.Id], s.Scale, Store.Now.WidgetRound, false, new(0)) { (Id, At, Screen) = (at.Id, at, s); Origin = new(.5f, .5f); Rise = 0; hover.Tick += (_, _) => { hover.Stop(); Tools(inside); }; Win.MouseEnter += (_, _) => Over(true); Win.MouseLeave += (_, _) => Over(false); Win.IsKeyboardFocusWithinChanged += (_, _) => Tools(inside || Win.IsKeyboardFocusWithin); Win.PreviewKeyDown += Keys; Win.Deactivated += (_, _) => { if (steered) Steer(false, false); Widgets.Lower(this); }; Build(); }
    /// <summary>Music has always been the wide one, so for it the switch works the other way round.</summary>
    public static bool Broad(int id, bool wide) => (id == 0) != wide; public static double Wide(int id, bool wide) => Broad(id, wide) ? 325 : 215;
    /// <summary>How much of the light the glass keeps back, 0 to 1. The usual tint of 42 leaves words readable on a white page.</summary>
    public static double Dark(int glass, double tint) => glass == 0 ? .6 : tint <= 42 ? .72 + (tint - 10) / 32 * .19 : .91 + (tint - 42) / 53 * .06;
    public override void Restyle()
    {
        if (At == null) { base.Restyle(); return; } var s = Store.Now; double blur = s.WidgetGlass == 1 ? s.WidgetBlur : 12; Radius = Round; Body.Visual.IsVisible = !Bare || mini != null;
        Body.SetFinish(new("Widget", "#00000000", toned && Id != 0 ? Compact.Tone(Id) : $"#111518{(int)(Dark(s.WidgetGlass, s.WidgetTint) * 255):x2}", "#ffffff", "#00000052", blur), mini != null ? .1 : .3, (float)Math.Min(1, blur / 22));
    }
    /// <summary>Glass, tint and corners change in place; the tile is made anew only when it shows something else.</summary>
    public void Style() { Restyle(); Rebuild(); Wake(); }
    public void Build() => Build(false);
    void Build(bool change)
    {
        key = Key(); double w = Wide(Id, At.Wide), h = Leaf.Tall; bool broad = Broad(Id, At.Wide), was = mini != null, focus = Win.IsKeyboardFocusWithin; var leaf = new Leaf(broad, change, this); face = Faces.Make(Id, leaf); if (Bare) leaf.C.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 1, Opacity = .55 };
        var (n1, n2) = Id == 0 ? (Media.Shown?.Title ?? "", Media.Shown?.Artist ?? "") : Tiles.Say(Id); main = Ui.Button(new Border(), $"{Lang.S(Boards.Widgets[Id])}, {n1} {n2}".Trim(), Act, null, Round, new(0)); main.IsHitTestVisible = false; Ui.SetHover(main, Brushes.Transparent);
        Button B(string icon, string name, Action go) => Tiles.Round(icon, name, go, 32, null, 16); var keys = new Border { Width = 72, Height = 36, CornerRadius = new(12), Background = Ui.B("#111518f5"), BorderBrush = Ui.B("#ffffff24"), BorderThickness = new(1), Child = Ui.Row(4, B(broad ? "shrink" : "expand2", broad ? "Make this widget small" : "Make this widget wide", () => Widgets.Resize(Id)), B("tonotch", "Return to the notch", () => Widgets.Return(Id))) }; ((StackPanel)keys.Child).HorizontalAlignment = HorizontalAlignment.Center;
        grip = new Border { Width = 32, Height = 3.2, CornerRadius = new(1.6), Background = Ui.B("#ffffff7a"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 9, 0, 0) }; var hold = new Border { Width = 64, Height = 28, Background = Brushes.Transparent, Cursor = Cursors.SizeAll, Child = grip }; Canvas.SetLeft(hold, w / 2 - 32); Canvas.SetLeft(keys, w - 80); Canvas.SetTop(keys, Id == 14 ? broad ? 127 : 139 : Id == 0 && !broad ? 108 : 8); tools = new Canvas { Children = { hold, keys }, RenderTransform = new TranslateTransform() }; bool seen = inside || focus; tools.Opacity = seen ? 1 : 0; tools.IsHitTestVisible = seen; if (face.Quiet is { } q0) { q0.Opacity = seen ? 1 : 0; q0.IsHitTestVisible = seen; }
        var all = new Grid { Width = w, Height = h, Background = Brushes.Transparent, Children = { main, leaf.C, tools } }; Widgets.Grab(all, () => this, null, null, Act); all.MouseRightButtonUp += (_, e) => { e.Handled = true; Native.GetCursorPos(out var p); Menu(p); };
        Fill(all, w); (mini, big, small, toned, q, full, high) = (null, null, false, false, 0, w, h); Radius = Round; if (was) Restyle(); var a = Screen.Work; double W = Math.Round(w * K), H = Math.Round(h * K); if (!Carried) Place(Math.Round(a.L + At.X * Math.Max(0, a.W - W)), Math.Round(a.T + At.Y * Math.Max(0, a.H - H)), W, H); face.Tick(); if (focus) main.Focus();
    }
    string Key() => Faces.Key(Id) + At.Wide; public void Rebuild() { if (mini == null && face?.Held?.Invoke() != true) Build(); } public void Tick() { if (mini != null || steered) return; if (Key() != key) { if (face?.Held?.Invoke() != true) Build(true); } else face?.Tick(); }
    /// <summary>What is private is gone before anything moves; the panes close over what is left.</summary>
    public void Hush(bool on, double wait) { if (mini != null || steered) return; Build(); if (Faces.hush.Contains(Id) && Visible && Host.Child is Grid g) Shutter.Over(g, on, wait); }
    void Act() { if (face?.Tap is { } tap) { tap(); return; } if (Id == 9) { Standby.Show(Screen); return; } App.Shell?.NotchOn(Screen)?.Go(Tiles.Opens[Id]); }

    // ---- what moves it
    readonly DispatcherTimer hover = new(DispatcherPriority.Input); bool inside;
    void Over(bool on) { inside = on; hover.Stop(); if (on == (tools?.IsHitTestVisible == true)) return; hover.Interval = TimeSpan.FromMilliseconds(on ? 120 : 180); hover.Start(); }
    void Tools(bool on)
    {
        if (tools == null || tools.IsHitTestVisible == on || !on && (Win.IsKeyboardFocusWithin || steered)) return; tools.IsHitTestVisible = on; foreach (var e in new[] { tools, face?.Quiet }) if (e != null) { e.IsHitTestVisible = on; Leaf.Move(e, UIElement.OpacityProperty, e.Opacity, on ? 1 : 0, on ? 110 : 120); }
        if (!on || Comfort.Still) return; tools.RenderTransform.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(-4, 0, TimeSpan.FromMilliseconds(140)) { EasingFunction = new System.Windows.Media.Animation.CubicEase() }); Leaf.Move(grip!, FrameworkElement.WidthProperty, 22, 32, 160);
    }
    void Menu(Point32 p) => PlacePanel.Show(Screen, Id, (p.X - Screen.Bounds.L) / K, Math.Min((p.Y - Screen.Bounds.T) / K + 8, Screen.Bounds.H / K - 240));
    /// <summary>Gives the keyboard to something on it. Windows lifts it above the other programs for as long.</summary>
    public void Take(UIElement e, bool write = false) { if (write) tools!.Visibility = Visibility.Hidden; Native.SetForegroundWindow(Win.Handle()); Win.Activate(); e.Focus(); Keyboard.Focus(e); }
    public void Rest() { Keyboard.ClearFocus(); Tools(inside); }
    /// <summary>Moves it with the arrow keys. Enter keeps the place, Escape and a click elsewhere give up.</summary>
    public void Steer(bool on, bool keep = false)
    {
        if (steered == on) return; if (on) { start = Target; steered = true; Take(main!); Tools(true); return; } steered = false; if (keep) { At = Spot(); Widgets.Keep(At); } else Carry(start.L, start.T); Tools(inside || Win.IsKeyboardFocusWithin);
    }
    void Keys(object s, KeyEventArgs e)
    {
        var k = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key; bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0; if (k == System.Windows.Input.Key.Apps || k == System.Windows.Input.Key.F10 && shift) { e.Handled = true; Menu(new(Target.L, Target.T + (int)(36 * K))); return; } if (!steered) { if (k == System.Windows.Input.Key.Escape && !e.Handled && face?.Held?.Invoke() != true) Rest(); return; }
        double d = (shift ? 32 : 8) * K; var (x, y) = k switch { System.Windows.Input.Key.Left => (-d, 0.0), System.Windows.Input.Key.Right => (d, 0), System.Windows.Input.Key.Up => (0, -d), System.Windows.Input.Key.Down => (0, d), _ => (0, 0) }; if (k is System.Windows.Input.Key.Enter or System.Windows.Input.Key.Escape) { e.Handled = true; Steer(false, k == System.Windows.Input.Key.Enter); return; } if (x == 0 && y == 0) return; e.Handled = true;
        var (t, a) = (Target, Screen.Work); Nudge(Math.Round(M.Clamp(t.L + x, a.L, a.R - t.W)) - t.L, Math.Round(M.Clamp(t.T + y, a.T, a.B - t.H)) - t.T);
    }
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
    public static void Hush(bool on) { int i = 0; foreach (var w in all.Values) w.Hush(on, Faces.hush.Contains(w.Id) ? .06 + .03 * i++ : 0); }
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
    public static void Lower(Widget w) { if (!w.Carried && !w.Leaving) w.Sink(raised); }
    /// <summary>The one that is out, for the arrow keys.</summary>
    public static void Steer(int id) { if (all.TryGetValue(id, out var w)) w.Steer(true); }
    static bool Covered(nint mine) { var front = Native.GetForegroundWindow(); if (Native.Class(front) is not ("WorkerW" or "Progman")) return false; if (raised) return true; for (var h = front; h != 0; h = Native.GetWindow(h, 2)) if (h == mine) return true; return false; }

    /// <summary>Out of sight on a display that is given to a game.</summary>
    public static void Quiet() { foreach (var w in all.Values) if (Game.Here(w.Screen.Handle)) w.Dismiss(); else if (!w.Open) { w.Reveal(); w.Sink(raised); } }
    /// <summary>Puts one out where there is room: left and right in turn, further down each time.</summary>
    public static void Pull(int id, Screen32 s, bool wide = false) { if (Out(id)) return; int n = Store.Now.WidgetsOut.Length; double w = Widget.Wide(id, wide) * s.Scale, W = Math.Max(1, s.Work.W - w), H = Math.Max(1, s.Work.H - 185 * s.Scale); Keep(new(id, s.Name, M.Clamp(n % 2 == 1 ? 1 - 36 * s.Scale / W : 36 * s.Scale / W), M.Clamp((45 + n / 2 * 226 % (H / s.Scale)) * s.Scale / H), wide)); }
    public static void Keep(Float f) => Store.Set(s => s.Put(f.Id, f));
    public static void Return(int id) => Store.Set(s => s.Put(id));
    public static void ReturnAll() => Store.Set(s => s with { WidgetsOut = [], WidgetsDocked = [] });
    /// <summary>The same journeys as with the pointer, chosen from a menu.</summary>
    public static void Move(int id, Screen32 s, Berth to)
    {
        var from = Where(id); if (from == to || App.Shell is not { } shell) return; var stood = Store.Saved.WidgetsOut.Where(w => w.Id == id).Cast<Float?>().FirstOrDefault(); Widget x; var b = s.Bounds; if (from == Berth.Dock) { x = shell.Main.Take(id); x.Reveal(); x.Sink(true); } else if (all.Remove(id, out var there)) { x = there; x.Sink(true); } else { x = new(new(id, s.Name, 0, 0, false), s); x.Place((b.L + b.R) / 2 - 60 * s.Scale, b.T, 120 * s.Scale, 33 * s.Scale, true); x.Reveal(); x.Sink(true); }
        shell.Say(Lang.S(Boards.Widgets[id]) + ": " + Lang.S(to switch { Berth.Dock => "On the dock", Berth.Desktop => "On desktop", _ => "Back in the notch" }), Weight.Act, Lang.S("Undo"), () => Store.Set(o => o.Put(id, stood, from == Berth.Dock)));
        if (to == Berth.Dock) { shell.NotchOn(s)?.Shut(false); Store.Set(o => o.Put(id, null, true)); shell.Main.Land(x); return; } if (from == Berth.Dock) shell.Main.Forgo(); if (to == Berth.Home) { Store.Set(o => o.Put(id)); x.Home(); return; }
        x.Leaving = true; x.Dismiss(); Pull(id, s);
    }
    public static void Resize(int id) => Store.Set(s => s with { WidgetsOut = [.. s.WidgetsOut.Select(w => w.Id == id ? w with { Wide = !w.Wide } : w)] });

    // ---- dragging, from the notch or on the desktop
    public static bool Near(Point32 p, Screen32 s) => p.Y < s.Bounds.T + 76 * s.Scale && p.Y >= s.Bounds.T && Math.Abs(p.X - (s.Bounds.L + s.Bounds.R) / 2.0) < 125 * s.Scale;
    /// <summary>handle: what is pressed. have: the widget, which may be made on the spot. from: the notch it is pulled out of. A lost pointer or Escape puts it back where it was. tap: a press that went nowhere.</summary>
    public static void Grab(FrameworkElement handle, Func<Widget> have, Notch? from, DockBar? shelf = null, Action? tap = null)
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
        handle.PreviewMouseLeftButtonUp += (_, e) => { if (w != null) { e.Handled = true; Stop(true); } else { bool pressed0 = pressed; pressed = false; bool here = pressed0 && handle.IsMouseCaptured; if (from == null && shelf == null && handle.IsMouseCaptured) handle.ReleaseMouseCapture(); if (here && handle.IsMouseOver) tap?.Invoke(); } }; handle.LostMouseCapture += (_, _) => { if (w != null) handle.Dispatcher.BeginInvoke(() => { if (w != null && !handle.IsMouseCaptured) Stop(false); }); };
        static bool Inside(DependencyObject o, DependencyObject top) { for (; o != null && o != top; o = VisualTreeHelper.GetParent(o)) if (o is System.Windows.Controls.Primitives.ButtonBase or Slider or TextBox) return true; return false; }
    }
}
