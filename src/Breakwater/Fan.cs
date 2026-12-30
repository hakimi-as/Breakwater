using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.UI.Composition;
namespace Breakwater;

/// <summary>Live window previews above an icon, joined to the dock for a moment by a glass neck.</summary>
sealed class Fan : Panel
{
    static Fan Of(Screen32 s) => Get(s, x => new Fan(x));
    readonly GlassBody neck; readonly DispatcherTimer grace = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(160) };
    sealed class Shot { public AppWindow Win = null!; public Button Key = null!; public Border Frame = null!; public nint Thumb; public Point32 Size; }
    readonly List<Shot> shots = []; readonly List<Button> cells = []; string held = ""; int chosen; (double x, double top) anchor;
    public DockBar? Dock { get; private set; }
    public Tile? Tile { get; private set; }
    /// <summary>Opened by resting on an icon, so it leaves by itself.</summary>
    public bool Hovering { get; private set; }

    Fan(Screen32 s) : base("Windows", s, 540, 25, new(14, 13, 14, 10), false)
    {
        neck = new(false, s.Scale, 4); neck.Visual.RelativeSizeAdjustment = Vector2.One; neck.Visual.IsVisible = false; Glass.Root.Children.InsertAtBottom(neck.Visual); Rise = 26;
        grace.Tick += (_, _) => { if (!Hovering) { grace.Stop(); return; } if (OnTheWay()) return; grace.Stop(); if (Active == this) CloseActive(false); };
        Win.MouseEnter += (_, _) => grace.Stop(); Win.MouseLeave += (_, _) => Linger(false); Win.PreviewKeyDown += Keys; Win.MouseDown += (_, _) => { if (Hovering) Keep(); };
    }
    public static void Show(DockBar d, Tile t, bool keep)
    {
        var f = Of(d.Screen); if (Active == f && f.Tile == t) { if (keep && f.Hovering) f.Keep(); else if (keep) CloseActive(); return; }
        if (keep && t.Folder && f.Tile == t && f.JustLeft) return;
        f.Dock = d; f.Tile = t; f.Hovering = !keep; var (x, top) = d.Anchor(t); f.anchor = (d.Bounds.L + x * d.Scale, d.Bounds.T + top * d.Scale); f.Launch(keep);
    }
    /// <summary>Every window, most recent first.</summary>
    public static void OpenSwitcher(DockBar d) { var f = Of(d.Screen); if (Active == f && f.Tile == null) { f.Mark(f.chosen + 1); return; } f.Dock = d; f.Tile = null; f.Hovering = false; f.anchor = ((d.Bounds.L + d.Bounds.R) / 2.0, d.Bounds.B - 110 * d.Scale); f.Launch(); f.Mark(1); }
    void Keep() { Hovering = false; grace.Stop(); Native.SetForegroundWindow(Win.Handle()); Win.Focus(); if (cells.Count > 0) cells[0].Focus(); else Mark(chosen); }
    public void Linger(bool on) { if (!Hovering) return; if (on) grace.Stop(); else if (!grace.IsEnabled) grace.Start(); }
    /// <summary>The path from the icon to the previews counts as staying.</summary>
    bool OnTheWay()
    {
        Native.GetCursorPos(out var p); var t = Target; if (t.Contains(p.X, p.Y)) return true; if (p.Y < t.B || p.Y > anchor.top + 8 * K) return false;
        double q = (p.Y - t.B) / Math.Max(1, anchor.top + 8 * K - t.B), l = M.Mix(t.L, anchor.x - 34 * K, q), r = M.Mix(t.R, anchor.x + 34 * K, q); return p.X >= l && p.X <= r;
    }

    protected override double Left(double w) => (anchor.x - Screen.Bounds.L) / K - Width / 2;
    protected override double Top(double h) => (anchor.top - Screen.Bounds.T) / K - h - 30;                // negative: measured up from the foot
    AppWindow[] List => Tile?.Windows ?? Desktop.Windows;
    protected override UIElement Build()
    {
        Release(); cells.Clear(); if (Tile is { Folder: true }) return Apps(); var all = List; int n = Math.Min(all.Length, 15), cols = Math.Clamp(n, 1, n > 8 ? 5 : n > 3 ? 4 : 3); Width = n == 0 ? 270 : Math.Min(Math.Max(270, cols * 171 + 28), cols > 3 ? 760 : 540); var many = Native.Screens();
        var body = new StackPanel { Children = { Ui.Title(Tile?.Pin.Name ?? "All windows", all.Length == 0 ? "Not running" : all.Length == 1 ? "1 window" : $"{all.Length} windows") } };
        ((FrameworkElement)body.Children[0]).Margin = new(4, 0, 4, 11);
        foreach (var win in all.Take(n))
        {
            int j = shots.Count; var title = Scenes.Private ? $"{Catalog.PinOf(win)?.Name ?? "Window"} {j + 1}" : win.Title; var frame = new Border { Height = n > 8 ? 76 : 94, Background = Ui.B("#14141b99"), CornerRadius = new(10), Child = Ui.AppIcon(Tile?.Pin.Target ?? Dock!.All.FirstOrDefault(t => t.Windows.Contains(win))?.Pin.Target ?? win.Exe ?? "", 36) };
            var where = many.Length > 1 ? $"Display {Array.FindIndex(many, m => m.Handle == win.Monitor) + 1}" : null; var note = string.Join(" · ", new[] { win.Minimized ? "Minimized" : null, where }.Where(s => s != null));
            var label = new StackPanel { Margin = new(4, 7, 4, 2), Children = { Ui.Text(title, 11.5) } }; if (many.Length > 1 || all.Any(a => a.Minimized)) label.Children.Add(Ui.Text(note, 10.5, 400, .7));
            var b = Ui.Button(new StackPanel { Children = { frame, label } }, title + (note == "" ? "" : ", " + note), () => Pick(j), "#ffffff0c", 14, new(5)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Top; b.RenderTransform = new TranslateTransform();
            var s = new Shot { Win = win, Key = b, Frame = frame }; shots.Add(s); b.MouseEnter += (_, _) => Mark(j); b.GotKeyboardFocus += (_, _) => Paint(j);
            b.PreviewMouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) { e.Handled = true; Desktop.Close(win); } };
            b.PreviewMouseLeftButtonUp += (_, e) => { Native.GetCursorPos(out var p); if (Native.MonitorFromPoint(p, 2) != Screen.Handle && Native.ScreenOf(Native.MonitorFromPoint(p, 2)) is { } to) { e.Handled = true; b.ReleaseMouseCapture(); Desktop.MoveTo(win, to); CloseActive(); } };
        }
        if (n > 0) body.Children.Add(Ui.Grid(cols, 7, [.. shots.Select(s => s.Key)]));
        if (all.Length > n) body.Children.Add(Ui.Note($"{all.Length - n} more windows are open."));
        if (Tile is { } tile) { Mixer(body, tile); Actions(body, tile, many); }
        return body;
    }
    /// <summary>The apps the dock has no room for.</summary>
    string Held => string.Join("|", Dock!.Spare.Select(t => t.Pin.Target + t.Running));
    UIElement Apps()
    {
        held = Held; var all = Dock!.Spare; int cols = Math.Clamp(all.Count, 1, 4); Width = cols * 84 + 28;
        foreach (var t in all)
        {
            var icon = Ui.AppIcon(t.Pin.Target, 44); var name = Ui.Text(t.Pin.Name, 11.5, 500); name.TextTrimming = TextTrimming.CharacterEllipsis; name.TextWrapping = TextWrapping.NoWrap; name.HorizontalAlignment = HorizontalAlignment.Center;
            var dot = new Border { Width = 3.2, Height = 3.2, CornerRadius = new(1.6), Margin = new(0, 2, 0, 2), Background = Comfort.HighContrast ? SystemColors.WindowTextBrush : Ui.B("#f2f5ffcc"), Opacity = t.Running ? 1 : 0 };
            var b = Ui.Button(new StackPanel { Children = { icon, dot, name } }, t.Pin.Name + (t.Windows.Length > 1 ? $", {t.Windows.Length} windows" : t.Running ? ", running" : ""), () => { var d = Dock!; var p = icon.PointToScreen(new(22, 22)); CloseActive(false); d.Lift(t, p, 44); }, null, 14, new(5));
            b.Height = 80; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.RenderTransform = new TranslateTransform(); void More() => Show(Dock!, t, true);
            b.MouseRightButtonUp += (_, e) => { e.Handled = true; More(); }; b.KeyDown += (_, e) => { if (e.Key == Key.Apps || (e.Key == Key.System ? e.SystemKey : e.Key) == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift) { e.Handled = true; More(); } }; cells.Add(b);
        }
        var grid = Ui.Grid(cols, 0, [.. cells]); KeyboardNavigation.SetDirectionalNavigation(grid, KeyboardNavigationMode.Contained); return new ScrollViewer { MaxHeight = 240, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = grid, Focusable = false };
    }
    /// <summary>One volume for the app, however many streams it has open.</summary>
    void Mixer(StackPanel body, Tile t)
    {
        var exe = t.Pin.Exe ?? t.Windows.FirstOrDefault()?.Exe; Session[] Now() => Audio.SessionsOf(exe); if (Now().Length == 0) return; double? want = null; bool? drawn = null; var pct = Ui.Data("", 12, 600); pct.Width = 42; pct.TextAlignment = TextAlignment.Right; pct.VerticalAlignment = VerticalAlignment.Center; var sign = new Border { Width = 32 };
        var bar = Ui.Slider(t.Pin.Name + " volume", Now().Max(s => s.Volume), v => { want = v; pct.Text = $"{v * 100:0}%"; foreach (var s in Now()) _ = Audio.SetSession(s.Key, v, null); }); bar.Margin = new(8, 0, 4, 0); DockPanel.SetDock(sign, System.Windows.Controls.Dock.Left); DockPanel.SetDock(pct, System.Windows.Controls.Dock.Right);
        void Update()
        {
            var all = Now(); if (all.Length == 0) return; bool off = all.All(s => s.Muted); if (drawn != off) { drawn = off; sign.Child = Ui.Button(Ui.Icon(off ? "mute" : "sound", 15), off ? "Unmute" : "Mute", () => { bool to = !Now().All(s => s.Muted); foreach (var s in Now()) _ = Audio.SetSession(s.Key, null, to); }, null, 14, new(6)); }
            double v = all.Max(s => s.Volume); if (want is { } w && Math.Abs(w - v) < .02) want = null; if (Mouse.LeftButton == MouseButtonState.Pressed && bar.IsMouseOver) return; pct.Text = off ? Lang.S("Muted") : $"{v * 100:0}%"; bar.Show(v);
        }
        Update(); body.Children.Add(new DockPanel { Margin = new(2, 9, 2, 0), Children = { sign, pct, bar } }); Audio.Changed += Update; bar.Unloaded += (_, _) => Audio.Changed -= Update;
    }
    void Actions(StackPanel body, Tile t, Screen32[] many)
    {
        var keys = new List<Button>(); bool boat = t.Pin.Target == Catalog.Boat;
        keys.Add(Ui.Pill(boat ? "Settings" : t.Windows.Length == 0 ? "Open" : "New", () => { CloseActive(false); if (boat) SettingsWindow.Open(); else { Dock!.Bounce(t); _ = Start(); } }));
        if (!boat && t.Windows.Length > 0) { AutomationProperties.SetName(keys[0], "New window"); keys[0].ToolTip = "New window"; }
        keys.Add(Ui.Pill(t.Pinned ? "Unpin" : "Pin", () => { var pins = Store.Now.Pins ?? Catalog.Defaults(); Store.Set(s => s with { Pins = t.Pinned ? [.. pins.Where(p => p.Target != t.Pin.Target)] : [.. pins, t.Pin] }); CloseActive(); }));
        if (many.Length > 1 && t.Windows.Length > 0) keys.Add(Ui.Pill("Next display", () => { var w = shots[chosen].Win; int i = Array.FindIndex(many, m => m.Handle == w.Monitor); Desktop.MoveTo(w, many[(i + 1) % many.Length]); }));
        if (t.Windows.Length > 0) keys.Add(Ui.Pill(t.Windows.Length == 1 ? "Close" : "Close all", () => { foreach (var w in t.Windows) Desktop.Close(w); CloseActive(false); }));
        keys.Add(Ui.Pill("Mixer", () => Drawer.For(Screen).Show("sound", 2)));
        var g = Ui.Grid(Math.Min(4, keys.Count), 7, [.. keys]); g.Margin = new(-3.5, 6.5, -3.5, -3.5); body.Children.Add(g);
        async Task Start() { if (await Catalog.Launch(t.Pin.Target) is { } why) App.Notice($"{t.Pin.Name} did not open. {why}"); }
    }
    protected override void FocusFirst() { Win.Focus(); if (shots.Count > 0) Mark(0); else cells.FirstOrDefault()?.Focus(); }
    void Mark(int j) { if (shots.Count == 0) return; chosen = (j % shots.Count + shots.Count) % shots.Count; Paint(chosen); if (!Hovering) shots[chosen].Key.Focus(); }
    void Paint(int j) { chosen = j; for (int i = 0; i < shots.Count; i++) shots[i].Key.Background = Ui.B(i == j ? "#ffffff2b" : "#ffffff0c"); }
    void Pick(int j)
    {
        if (j >= shots.Count) return; var w = shots[j].Win; var d = Dock; var t = Tile ?? d?.All.FirstOrDefault(x => x.Windows.Contains(w)); CloseActive(false);
        if (t != null && d != null) d.Raise(t, w); else if (!Desktop.Activate(w)) App.Notice("Windows kept focus where it was.");
    }
    void Keys(object s, KeyEventArgs e)
    {
        if (e.OriginalSource is Slider) return; bool shot = e.OriginalSource is not Button b || shots.Any(x => x.Key == b);
        if (e.Key is Key.Left or Key.Right && shot) { Mark(chosen + (e.Key == Key.Right ? 1 : -1)); e.Handled = true; }
        else if (e.Key == Key.Enter && shot && shots.Count > 0) { Pick(chosen); e.Handled = true; }
        else if (e.Key == Key.Delete && shot && shots.Count > 0) { Desktop.Close(shots[chosen].Win); e.Handled = true; }
    }
    /// <summary>Windows came or went while it is open.</summary>
    public void Refresh()
    {
        if (Tile != null && Dock != null && !Dock.All.Contains(Tile)) { CloseActive(false); return; }
        if (Tile is { Folder: true }) { if (Held != held) Rebuild(); return; }
        var now = List; if (now.Length == shots.Count && now.Select(w => (w.Hwnd, w.Minimized)).ToHashSet().SetEquals(shots.Select(s => (s.Win.Hwnd, s.Win.Minimized)))) return;
        if (now.Length == 0) CloseActive(false); else { Rebuild(); if (chosen >= shots.Count) chosen = 0; }
    }

    // ---- pictures belong to Windows: DWM draws them, nothing is captured
    void Register()
    {
        if (Scenes.Private) return;                                             // a live picture shows more than a title does
        foreach (var s in shots) if (s.Thumb == 0 && !s.Win.Minimized && Desktop.Same(s.Win) && Native.DwmRegisterThumbnail(Win.Handle(), s.Win.Hwnd, out s.Thumb) == 0) Native.DwmQueryThumbnailSourceSize(s.Thumb, out s.Size);
    }
    void Release() { foreach (var s in shots) if (s.Thumb != 0) Native.DwmUnregisterThumbnail(s.Thumb); shots.Clear(); }
    protected override void Closed() { Hovering = false; grace.Stop(); }
    protected override void Hidden() { Release(); neck.Visual.IsVisible = false; }
    public override void Dispose() { Release(); base.Dispose(); }
    protected override bool Extra(double dt, double now)
    {
        Register(); double t = Comfort.Still ? 9 : now - OpenedAt; bool more = Open && t < .36 + shots.Count * .026; double fade = M.Clamp(Shown.X * 1.6 - .2);
        for (int j = 0; j < cells.Count; j++) { double p = Open ? M.Clamp((t - .09 - j / 4 * .015) / .12) : 1; cells[j].Opacity = p; ((TranslateTransform)cells[j].RenderTransform).Y = 5 * (1 - M.Ease(p)); }
        for (int j = 0; j < shots.Count; j++)
        {
            var s = shots[j]; double p = Open ? M.Clamp((t - .05 - j * .026) / .26) : 1; p = 1 - Math.Pow(1 - p, 3); s.Key.Opacity = p; ((TranslateTransform)s.Key.RenderTransform).Y = 18 * (1 - p); if (s.Thumb == 0 || s.Size.X == 0 || !s.Frame.IsVisible || s.Frame.ActualWidth < 10) continue;
            var at = s.Frame.TransformToAncestor(Win).TransformBounds(new(0, 0, s.Frame.ActualWidth, s.Frame.ActualHeight)); at.Inflate(-4, -4); double q = Math.Min(at.Width / s.Size.X, at.Height / s.Size.Y), w = s.Size.X * q, h = s.Size.Y * q, x = at.X + (at.Width - w) / 2, y = at.Y + (at.Height - h) / 2;
            Native.DwmUpdateThumbnailProperties(s.Thumb, new() { Flags = 1 | 4 | 8, Dest = new((int)Math.Round(x * K), (int)Math.Round(y * K), (int)Math.Round((x + w) * K), (int)Math.Round((y + h) * K)), Opacity = (byte)(255 * p * fade), Visible = 1 });
            if (p > .5 && s.Frame.Child != null) s.Frame.Child.Visibility = Visibility.Hidden;
        }
        Neck(t / .39); return more;
    }
    void Neck(double q)
    {
        neck.Visual.IsVisible = Open && q < 1 && Tile != null; if (!neck.Visual.IsVisible) return;
        double wide = q < .5 ? M.Mix(1.2, 1, q * 2) : q < .85 ? M.Mix(1, .28, (q - .5) / .35) : M.Mix(.28, .1, (q - .85) / .15), tall = Math.Min(1, .05 + q * 1.9), a = q < .5 ? M.Mix(.25, .85, q * 2) : q < .85 ? M.Mix(.85, .2, (q - .5) / .35) : M.Mix(.2, 0, (q - .85) / .15);
        double half = 42 * K * wide, x = anchor.x - Glass.Bounds.L, foot = anchor.top - Glass.Bounds.T + 10 * K, head = M.Mix(foot, Target.B - Glass.Bounds.T - 1, tall); var p = new List<Vector2>();
        for (int i = 0; i <= 16; i++) { double v = i / 16.0, waist = 1 - .42 * Math.Sin(v * Math.PI); p.Add(new((float)(x - half * waist), (float)M.Mix(foot, head, v))); }
        for (int i = 16; i >= 0; i--) { double v = i / 16.0, waist = 1 - .42 * Math.Sin(v * Math.PI); p.Add(new((float)(x + half * waist), (float)M.Mix(foot, head, v))); }
        neck.SetPath([.. p]); neck.Shadow(0, 0, 0, 0, 0); neck.Visual.Opacity = (float)a;
    }
    public override void Restyle() { base.Restyle(); neck?.SetFinish(Shell.Glass); }
}

/// <summary>
/// The fold into the dock: 26 live strips of the real window, drawn by DWM. Windows does the actual minimise and restore;
/// if a picture cannot be had, the system's own animation plays instead.
/// </summary>
static class Genie
{
    const int Bands = 26; static bool busy;
    /// <summary>One strip edge: y runs 0..1 down the window, t 0..1 through the fold. Ported from the reference.</summary>
    public static (double x, double y, double scale) Line(Rect32 r, Point32 to, double screenBottom, double k, double y, double t)
    {
        double phase = M.Ease(M.Clamp((t - .38 * (1 - y)) / .62)), p = M.Ease(M.Clamp((t - .095) / .905)), scale = M.Mix(1, 26 * k / Math.Max(1, r.W), phase), limit = Math.Min(screenBottom, r.B);
        double top = M.Mix(r.T, to.Y - 14 * k, p), bottom = M.Mix(limit, to.Y + 8 * k, p); return (M.Mix(r.L + r.W / 2.0, to.X, phase) - r.W * scale / 2, M.Mix(top, bottom, y), scale);
    }
    public static void Minimize(AppWindow w, Point32 to) => Play(w, to, false);
    public static void Restore(AppWindow w, Point32 to) => Play(w, to, true);
    static void Native_(AppWindow w, bool back) { if (back) Desktop.Activate(w); else Desktop.Minimize(w); }
    static void Play(AppWindow w, Point32 to, bool back)
    {
        if (busy || !Store.Now.Genie || Comfort.Still || Comfort.Saver || !Desktop.Same(w) || Native.IsHungAppWindow(w.Hwnd) || Native.ScreenOf(w.Monitor) is not { } s) { Native_(w, back); return; }
        Rect32 r;
        if (!back) r = Native.FrameRect(w.Hwnd);
        else
        {
            var p = new Native.Placement { Length = Marshal.SizeOf<Native.Placement>() }; if (!Native.GetWindowPlacement(w.Hwnd, ref p)) { Native_(w, back); return; }
            r = (p.Flags & 2) != 0 ? s.Work : new(p.Normal.L + s.Work.L - s.Bounds.L, p.Normal.T + s.Work.T - s.Bounds.T, p.Normal.R + s.Work.L - s.Bounds.L, p.Normal.B + s.Work.T - s.Bounds.T);
        }
        if (r.W < 40 || r.H < 40) { Native_(w, back); return; }
        Native.GetWindowRect(w.Hwnd, out var full); var sheet = new Overlay("Breakwater fold", s.Bounds); var strips = new nint[Bands]; Point32 size = default; bool ok = true;
        for (int i = 0; i < Bands && ok; i++) ok = Native.DwmRegisterThumbnail(sheet.Hwnd, w.Hwnd, out strips[i]) == 0;
        ok = ok && Native.DwmQueryThumbnailSourceSize(strips[0], out size) == 0 && size.X > 40 && size.Y > 40;
        void End() { foreach (var h in strips) if (h != 0) Native.DwmUnregisterThumbnail(h); sheet.Dispose(); busy = false; }
        if (!ok) { Log.Write($"fold unavailable, back={back}, source {size.X}x{size.Y}"); End(); Native_(w, back); return; }
        busy = true; double start = -1, length = back ? .392 : .468; bool acted = false; int insetX = back ? 0 : r.L - full.L, insetY = back ? 0 : r.T - full.T, sw = back ? size.X : Math.Min(size.X - insetX, r.W), sh = back ? size.Y : Math.Min(size.Y - insetY, r.H);
        void Draw(double t)
        {
            for (int i = 0; i < Bands; i++)
            {
                var a = Line(r, to, s.Bounds.B, s.Scale, i / (double)Bands, t); var b = Line(r, to, s.Bounds.B, s.Scale, (i + 1) / (double)Bands, t); double q = (a.scale + b.scale) / 2, x = (a.x + b.x) / 2;
                int top = (int)Math.Round(a.y), bottom = Math.Max(top + 1, (int)Math.Round(b.y));
                Native.DwmUpdateThumbnailProperties(strips[i], new() { Flags = 1 | 2 | 4 | 8, Dest = new((int)Math.Round(x) - s.Bounds.L, top - s.Bounds.T, (int)Math.Round(x + r.W * q) - s.Bounds.L, bottom - s.Bounds.T), Source = new(insetX, insetY + sh * i / Bands, insetX + sw, insetY + sh * (i + 1) / Bands), Opacity = (byte)(255 * M.Clamp((1 - t) * 8)), Visible = 1 });
            }
        }
        Draw(back ? 1 : 0); sheet.Show(true); Frame.Run(Step);
        bool Step(double dt, double now)
        {
            if (start < 0) { start = now; return true; }
            double q = M.Clamp((now - start) / length); q = Curve(q);
            if (!back && !acted) { acted = true; Quietly(() => Native.ShowWindow(w.Hwnd, 6)); }       // the picture is up, so the real window can go
            if (back && !acted && q > .93) { acted = true; Quietly(() => Desktop.Activate(w)); }
            Draw(back ? 1 - q : q); if (q < 1) return true; End(); return false;
        }
    }
    public static double Curve(double x) { if (x >= 1) return 1; double a = 0, b = 1; for (int i = 0; i < 18; i++) { double t = (a + b) / 2, v = 1 - t; if (3 * v * v * t * .36 + 3 * v * t * t * .37 + t * t * t < x) a = t; else b = t; } double u = (a + b) / 2, w = 1 - u; return 3 * w * w * u * .03 + 3 * w * u * u + u * u * u; }
    /// <summary>Stops Windows drawing its own minimise animation for the length of one call. The setting is not saved.</summary>
    static void Quietly(Action act)
    {
        var old = new Native.AnimationInfo { Size = 8 }; Native.SystemParametersInfoW(0x48, 8, ref old, 0); var off = new Native.AnimationInfo { Size = 8 };
        try { if (old.MinAnimate != 0) Native.SystemParametersInfoW(0x49, 8, ref off, 0); act(); } finally { if (old.MinAnimate != 0) Native.SystemParametersInfoW(0x49, 8, ref old, 0); }
    }
}

/// <summary>Outlines of where windows would go, before anything moves.</summary>
static class Ghost
{
    static readonly List<Overlay> up = [];
    public static void Show(Rect32[] rects)
    {
        Hide(); var c = Compose.C;
        foreach (var s in Native.Screens())
        {
            var mine = rects.Where(r => r.L < s.Bounds.R && r.R > s.Bounds.L && r.T < s.Bounds.B && r.B > s.Bounds.T).ToArray(); if (mine.Length == 0) continue;
            var o = new Overlay("Breakwater layout preview", s.Bounds); var art = c.CreateShapeVisual(); art.RelativeSizeAdjustment = Vector2.One;
            foreach (var r in mine)
            {
                var g = c.CreatePathGeometry(Shapes.Path(true, Shapes.RoundRect(r.L - s.Bounds.L + 2, r.T - s.Bounds.T + 2, r.W - 4, r.H - 4, (float)(9 * s.Scale)))); var shape = c.CreateSpriteShape(g);
                shape.FillBrush = c.CreateColorBrush(GlassBody.Ui("#c2dcff12")); shape.StrokeBrush = c.CreateColorBrush(GlassBody.Ui("#d9e9ffb0")); shape.StrokeThickness = (float)(1.5 * s.Scale); art.Shapes.Add(shape);
            }
            if (!Comfort.Still) { var a = c.CreateScalarKeyFrameAnimation(); a.InsertKeyFrame(0, 0); a.InsertKeyFrame(1, 1); a.Duration = TimeSpan.FromMilliseconds(160); art.StartAnimation("Opacity", a); }
            o.Root.Children.InsertAtTop(art); o.Show(true); up.Add(o);
        }
    }
    public static void Hide() { up.ForEach(o => o.Dispose()); up.Clear(); }
}
