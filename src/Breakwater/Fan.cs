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
    readonly GlassBody neck; readonly DispatcherTimer grace = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(250) };
    sealed class Shot { public AppWindow Win = null!; public Button Key = null!; public Border Frame = null!; public nint Thumb; public Point32 Size; }
    readonly List<Shot> shots = []; readonly List<Button> cells = []; string held = ""; int chosen; (double x, double top) anchor;
    public DockBar? Dock { get; private set; }
    public Tile? Tile { get; private set; }
    /// <summary>Opened by resting on an icon, so it leaves by itself.</summary>
    public bool Hovering { get; private set; }

    Fan(Screen32 s) : base("Windows", s, 540, 18, new(14, 8, 14, 8), false)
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
        Release(); cells.Clear(); if (Tile is { Folder: true }) return Apps(); var all = List; int n = Math.Min(all.Length, 15), cols = Math.Clamp(n, 1, n > 8 ? 5 : 4); double shot = n < 2 ? 260 : n > 8 ? 160 : 216, high = n < 2 ? 146 : n > 8 ? 90 : 122; Width = n < 2 ? 288 : cols * (shot + 12) + 16; var many = Native.Screens();
        var name = Ui.Text(Tile?.Pin.Name ?? "All windows", 15, 600); name.MaxWidth = Width - 140; name.HorizontalAlignment = HorizontalAlignment.Left; AutomationProperties.SetHeadingLevel(name, AutomationHeadingLevel.Level1); var count = Ui.Text(all.Length == 0 ? "Not running" : all.Length == 1 ? "1 window" : $"{all.Length} windows", 12); count.Foreground = Ui.B("#b8bec4"); UIElement side = count; if (Store.Now.Cutouts && !Scenes.Private && all.Any(w => !w.Minimized)) { var cut = Tiles.Round("scan", "Keep part of this window in view", () => Cut(), 32, null, 18); cut.ToolTip = new ToolTip { Content = Lang.S("Keep part of this window in view") }; side = Ui.Row(6, count, cut); } var top = Ui.Sides(Tile is { } mine ? Ui.Row(10, Ui.AppIcon(mine.Pin.Target, 20), name) : name, side); top.Height = 36; top.Margin = new(0, 0, 0, 4); var body = new StackPanel { Children = { top } };
        foreach (var win in all.Take(n))
        {
            int j = shots.Count; var title = Scenes.Private ? $"{Catalog.PinOf(win)?.Name ?? "Window"} {j + 1}" : win.Title; var target = Tile?.Pin.Target ?? Dock!.All.FirstOrDefault(t => t.Windows.Contains(win))?.Pin.Target ?? win.Exe ?? ""; bool rests = n == 1 && win.Minimized; var frame = new Border { Height = rests ? 88 : high, Background = rests ? null : Ui.B("#0d101399"), CornerRadius = new(10), Child = rests ? Resting(win, title, target, () => Pick(j)) : Ui.AppIcon(target, 44) };
            var where = many.Length > 1 ? $"Display {Array.FindIndex(many, m => m.Handle == win.Monitor) + 1}" : null; var note = string.Join(" · ", new[] { win.Minimized ? "Minimized" : null, where }.Where(s => s != null));
            // the picture is drawn by Windows over everything in this window, so the close button stands under it
            var caption = Ui.Text(title, n > 8 ? 12 : 14, 600); caption.MaxWidth = shot - 34; caption.HorizontalAlignment = HorizontalAlignment.Left; var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { caption } }; if (many.Length > 1 || all.Any(a => a.Minimized)) { var under = Ui.Text(note, 12); under.Foreground = Ui.B("#b8bec4"); words.Children.Add(under); }
            var shut = Tiles.Round("close", "Close " + title, () => Desktop.Close(win), 26, null, 12); shut.Opacity = 0; var label = Ui.Sides(words, shut); label.Margin = new(2, 6, 0, 2); label.MinHeight = 28; if (rests) label.Visibility = Visibility.Collapsed;
            var b = Ui.Button(new StackPanel { Children = { frame, label } }, title + (note == "" ? "" : ", " + note), () => Pick(j), null, 14, new(6)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Top; b.RenderTransform = new TranslateTransform(); void Closes(bool on) => shut.Opacity = on || b.IsMouseOver || b.IsKeyboardFocusWithin ? 1 : 0; b.MouseEnter += (_, _) => Closes(true); b.MouseLeave += (_, _) => Closes(false); b.IsKeyboardFocusWithinChanged += (_, _) => Closes(false);
            var s = new Shot { Win = win, Key = b, Frame = frame }; shots.Add(s); b.MouseEnter += (_, _) => Mark(j); b.GotKeyboardFocus += (_, _) => Paint(j);
            b.MouseRightButtonUp += (_, e) => { e.Handled = true; Cut(j); };
            b.PreviewMouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) { e.Handled = true; Desktop.Close(win); } };
            b.PreviewMouseLeftButtonUp += (_, e) => { Native.GetCursorPos(out var p); if (Native.MonitorFromPoint(p, 2) != Screen.Handle && Native.ScreenOf(Native.MonitorFromPoint(p, 2)) is { } to) { e.Handled = true; b.ReleaseMouseCapture(); Desktop.MoveTo(win, to); CloseActive(); } };
        }
        if (n > 0) { var grid = Ui.Grid(cols, 0, [.. shots.Select(s => s.Key)]); grid.Margin = new(-6, 0, -6, 0); body.Children.Add(grid); }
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
    /// <summary>A window that is put away has no picture. It says what it is, or what it plays when the song is surely its own.</summary>
    static UIElement Resting(AppWindow win, string title, string target, Action open)
    {
        var box = new Border { Padding = new(14, 0, 10, 0) }; void Fill()
        {
            bool sings = !Scenes.Private && Media.Now is { } now && Sings(now.AppId, Catalog.PinOf(win)); var one = Ui.Text(sings ? Media.Now!.Title : title, 14, 600); var two = Ui.Text(sings ? Media.Now!.Artist : Lang.S("Minimized"), 12); two.Foreground = Ui.B("#b8bec4"); one.MaxWidth = two.MaxWidth = sings ? 88 : 100; one.HorizontalAlignment = two.HorizontalAlignment = HorizontalAlignment.Left; UIElement right;
            if (sings) right = Ui.Row(0, Tiles.Round("prev", "Previous track", () => _ = Media.Previous(), 28, null, 14), Tiles.Round(Media.Now!.Playing ? "pause" : "play", Media.Now.Playing ? "Pause" : "Play", () => _ = Media.Toggle(), 28, null, 16), Tiles.Round("next", "Next track", () => _ = Media.Next(), 28, null, 14)); else { right = Ui.Button(Ui.Text("Restore", 12, 550), "Restore " + title, open, "#ffffff14", 9, new(11, 0, 11, 0)); ((Button)right).Height = 32; }
            UIElement face = sings ? Ui.Cover(Media.Now!.Art, 48, 8) : Ui.AppIcon(target, 44); var all = Ui.Sides(Ui.Row(12, face, Ui.Column(2, one, two)), right); foreach (FrameworkElement e in all.Children) e.VerticalAlignment = VerticalAlignment.Center; ((FrameworkElement)((System.Windows.Controls.Panel)all.Children.OfType<StackPanel>().First(p => p.Children.Contains(face))).Children[1]).VerticalAlignment = VerticalAlignment.Center; box.Child = all;
        }
        Fill(); void Again() => box.Dispatcher.BeginInvoke(Fill); Media.Changed += Again; box.Unloaded += (_, _) => Media.Changed -= Again; return box;
    }
    /// <summary>Whether a player's name for itself belongs to this app.</summary>
    public static bool Sings(string id, Pin? p)
    {
        if (p == null || id == "") return false; if (p.Target.EndsWith("\\" + id, StringComparison.OrdinalIgnoreCase) || id.Equals(p.Exe, StringComparison.OrdinalIgnoreCase)) return true; var file = System.IO.Path.GetFileNameWithoutExtension(p.Exe ?? ""); return file != "" && file.Equals(System.IO.Path.GetFileNameWithoutExtension(id), StringComparison.OrdinalIgnoreCase);
    }
    void Actions(StackPanel body, Tile t, Screen32[] many)
    {
        chosen = Math.Clamp(chosen, 0, Math.Max(0, shots.Count - 1));      // a window may have closed since
        var keys = new List<Button>(); bool boat = t.Pin.Target == Catalog.Boat; void Add(string text, Action go, bool ends = false) { var w = Ui.Text(text, 12, 500); var b = Ui.Button(w, text, go, null, 9, new(4, 0, 4, 0)); b.Height = 36; if (ends) { b.MouseEnter += (_, _) => w.Foreground = Ui.B("#ff9c95"); b.MouseLeave += (_, _) => w.ClearValue(TextBlock.ForegroundProperty); } keys.Add(b); }
        Add(boat ? "Settings" : t.Windows.Length == 0 ? "Open" : "New", () => { CloseActive(false); if (boat) SettingsWindow.Open(); else { Dock!.Bounce(t); _ = Start(); } });
        if (!boat && t.Windows.Length > 0) { AutomationProperties.SetName(keys[0], "New window"); keys[0].ToolTip = "New window"; }
        Add(t.Pinned ? "Unpin" : "Pin", () => { var pins = Store.Now.Pins ?? Catalog.Defaults(); bool off = t.Pinned; Store.Set(s => s with { Pins = off ? [.. pins.Where(p => p.Target != t.Pin.Target)] : [.. pins, t.Pin] }); CloseActive(); if (off) App.Undoable($"{t.Pin.Name}: {Lang.S("Unpinned")}", () => Store.Set(s => s with { Pins = pins })); });
        if (many.Length > 1 && t.Windows.Length > 0) Add("Next display", () => { var w = shots[chosen].Win; int i = Array.FindIndex(many, m => m.Handle == w.Monitor); Desktop.MoveTo(w, many[(i + 1) % many.Length]); });
        if (shots.Count > 0 && SplitPanel.Can(shots[chosen].Win) || t.Windows.Any(SplitPanel.Can)) Add("Adjust split", () => { var w = shots.Count > 0 && SplitPanel.Can(shots[chosen].Win) ? shots[chosen].Win : t.Windows.First(SplitPanel.Can); CloseActive(false); SplitPanel.Show(w); });
        if (Audio.SessionsOf(t.Pin.Exe ?? t.Windows.FirstOrDefault()?.Exe).Length > 0) Add("Mixer", () => Drawer.For(Screen).Show("sound", 2));
        if (t.Windows.Length > 0) Add(t.Windows.Length == 1 ? "Close" : "Close all", () => { foreach (var w in t.Windows) Desktop.Close(w); CloseActive(false); }, true);
        var g = Ui.Grid(keys.Count > 4 && Width < 300 ? 3 : keys.Count, 0, [.. keys]); g.Margin = new(-6, 2, -6, 0); body.Children.Add(new Border { Height = .8, Background = Ui.B("#ffffff1f"), Margin = new(0, 6, 0, 0) }); body.Children.Add(g);
        async Task Start() { if (await Catalog.Launch(t.Pin.Target) is { } why) App.Fail($"{t.Pin.Name} did not open. {why}"); }
    }
    protected override void FocusFirst() { Win.Focus(); if (shots.Count > 0) Mark(0); else cells.FirstOrDefault()?.Focus(); }
    void Mark(int j) { if (shots.Count == 0) return; chosen = (j % shots.Count + shots.Count) % shots.Count; Paint(chosen); if (!Hovering) shots[chosen].Key.Focus(); }
    void Paint(int j) { chosen = j; for (int i = 0; i < shots.Count; i++) shots[i].Key.Background = Ui.B(i == j ? "#ffffff2b" : "#ffffff0c"); }
    void Pick(int j)
    {
        if (j >= shots.Count) return; var w = shots[j].Win; var d = Dock; var t = Tile ?? d?.All.FirstOrDefault(x => x.Windows.Contains(w)); CloseActive(false);
        if (t != null && d != null) d.Raise(t, w); else if (!Desktop.Activate(w)) App.Fail("Windows kept focus where it was.");
    }
    /// <summary>Opens the window to draw around a part of it.</summary>
    void Cut(int j = -1)
    {
        if (!Store.Now.Cutouts || shots.Count == 0) return; if (j < 0) { j = chosen; if (shots[j].Win.Minimized) j = shots.FindIndex(s => !s.Win.Minimized); } if (j < 0) return; var w = shots[j].Win; Framing.Show(Screen, w, Tile?.Pin.Target ?? Dock!.All.FirstOrDefault(t => t.Windows.Contains(w))?.Pin.Target ?? w.Exe ?? "", null, this);
    }
    void Keys(object s, KeyEventArgs e)
    {
        if (e.OriginalSource is Slider) return; bool shot = e.OriginalSource is not Button b || shots.Any(x => x.Key == b);
        if (e.Key is Key.Left or Key.Right && shot) { Mark(chosen + (e.Key == Key.Right ? 1 : -1)); e.Handled = true; }
        else if (e.Key == Key.Enter && shot && shots.Count > 0) { Pick(chosen); e.Handled = true; }
        else if ((e.Key == Key.Apps || (e.Key == Key.System ? e.SystemKey : e.Key) == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift) && shot && shots.Count > 0) { e.Handled = true; Cut(chosen); }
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
            var at = s.Frame.TransformToAncestor(Win).TransformBounds(new(0, 0, s.Frame.ActualWidth, s.Frame.ActualHeight)); double q = Math.Min(at.Width / s.Size.X, at.Height / s.Size.Y), w = s.Size.X * q, h = s.Size.Y * q, x = at.X + (at.Width - w) / 2, y = at.Y + (at.Height - h) / 2;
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
        void Bare() { for (int i = 0; i < Bands; i++) { if (strips[i] != 0) Native.DwmUnregisterThumbnail(strips[i]); strips[i] = 0; } } void End() { Bare(); sheet.Dispose(); busy = false; }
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
            Native.DwmFlush(); Draw(back ? 1 - q : q); if (q < 1) return true; if (back) _ = Land(); else End(); return false;       // right after a refresh, or it could fall between two strips and show a gap
        }
        // An app that was minimised has stopped drawing. Its window comes back empty, then with its old picture and only then with a new one.
        // So the last moment of the fold stays as a still until the app has caught up, and fades away over it.
        async Task Land()
        {
            try
            {
                Native.GetWindowDisplayAffinity(w.Hwnd, out var hidden); var part = new Rect32(Math.Max(r.L, s.Bounds.L), Math.Max(r.T, s.Bounds.T), Math.Min(r.R, s.Bounds.R), Math.Min(r.B, s.Bounds.B));
                SpriteVisual? still = null; bool empty = false; if (hidden == 0 && Shot.Still(part) is { } pic) { empty = Shot.Flat(pic); still = Compose.C.CreateSpriteVisual(); still.Brush = Compose.Brush(pic); still.Size = new(part.W, part.H); still.Offset = new(part.L - s.Bounds.L, part.T - s.Bounds.T, 0); sheet.Root.Children.InsertAtTop(still); await Task.Delay(34); Bare(); Under(sheet.Hwnd, w.Hwnd); }
                if (Desktop.Same(w)) await Task.WhenAny(Task.Run(() => Quietly(() => Native.ShowWindow(w.Hwnd, 9))), Task.Delay(700)); Desktop.Activate(w); if (still == null) return;
                Native.GetWindowRect(w.Hwnd, out var at); bool Stays() => Native.IsWindow(w.Hwnd) && !Native.IsIconic(w.Hwnd) && Native.GetWindowRect(w.Hwnd, out var n) && n == at;
                for (int i = 0; i < (empty ? 0 : 5); i++) { await Task.Delay(30); if (!Stays()) return; }
                var fade = Compose.C.CreateScalarKeyFrameAnimation(); fade.InsertKeyFrame(1, 0); fade.Duration = TimeSpan.FromMilliseconds(140); still.StartAnimation("Opacity", fade); for (int i = 0; i < 5; i++) { await Task.Delay(30); if (!Stays()) return; }
            }
            catch (Exception e) { Log.Error("fold", e); if (Native.IsIconic(w.Hwnd)) Desktop.Activate(w); }
            finally { End(); }
        }
    }
    /// <summary>Below the dock, the notch and everything else that is always on top, yet above the window.</summary>
    static void Under(nint sheet, nint win)
    {
        nint last = 0; bool own = false; Native.EnumWindows((h, _) => { if (h != sheet && Native.IsWindowVisible(h) && (Native.GetWindowLongPtrW(h, -20) & 8) != 0) { last = h; own |= h == win; } return true; }, 0);
        if (last != 0 && !own) Native.SetWindowPos(sheet, last, 0, 0, 0, 0, Native.NoActivate | Native.NoMove | Native.NoSize);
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
