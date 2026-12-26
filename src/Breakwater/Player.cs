using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Windows.UI.Composition;
namespace Breakwater;

/// <summary>The focus timer in the middle of the top edge. It opens into its controls on the same piece of glass.</summary>
sealed class FocusCapsule : Sheet
{
    readonly Screen32 screen; bool wide; Spring open = new(0); readonly TextBlock name = Ui.Text("Focus", 12.5, 550), left = Ui.Text("25:00", 12, 600), song = Ui.Text("", 14, 600), who = Ui.Text("", 11, 400, .75); readonly Border cover = Ui.Cover(null, 48, 12), dot = new() { Width = 9, Height = 9, CornerRadius = new(5), Background = Ui.B("#bfdcff") }, bar = new() { Height = 3, CornerRadius = new(2), Background = Ui.B("#c2dcff"), HorizontalAlignment = HorizontalAlignment.Left }; readonly Button peek, play, next, hold; readonly StackPanel more; readonly DockPanel music; readonly TranslateTransform drop = new();
    public FocusCapsule(Screen32 s) : base("Focus session", s.Scale, 27, false, new(0))
    {
        screen = s; Rise = -18; Body.SetShadow((float)(17 * K), true); var icon = new Border { Width = 23, Height = 23, CornerRadius = new(12), Background = Ui.B("#ffffff12"), Child = Ui.Icon("moon", 13) }; DockPanel.SetDock(icon, Dock.Left); DockPanel.SetDock(dot, Dock.Right); DockPanel.SetDock(left, Dock.Right); dot.Margin = new(10, 0, 0, 0); name.Margin = new(10, 0, 8, 0);
        peek = Ui.Button(new DockPanel { Children = { icon, dot, left, name } }, "Focus controls", () => Expand(!wide), null, 18, new(7, 0, 12, 0)); peek.HorizontalContentAlignment = HorizontalAlignment.Stretch; peek.Height = 37;
        play = Ui.Button(Ui.Icon("play", 19), "Play", () => _ = Media.Toggle(), null, 16, new(6)); next = Ui.Button(Ui.Icon("next", 19), "Next track", () => _ = Media.Next(), null, 16, new(6)); var text = Ui.Column(0, song, who); text.Margin = new(10, 0, 0, 0); text.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(next, Dock.Right); DockPanel.SetDock(play, Dock.Right); DockPanel.SetDock(cover, Dock.Left); music = new() { Height = 48, Children = { cover, next, play, text } };
        hold = Ui.Button(Ui.Text("Pause timer", 12, 550), "Pause timer", () => Focus.Pause(!Focus.Paused), "#ffffff16", 17, new(0, 8, 0, 9)); var end = Ui.Button(new TextBlock { Text = "End focus", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Ui.B("#1d2026") }, "End focus", Focus.Stop, "#eef3ff", 17, new(0, 8, 0, 9)); Ui.SetHover(end, Ui.B("#ffffff"));
        more = new StackPanel { Margin = new(17, 13, 17, 0), Children = { music, new Grid { Height = 3, Margin = new(0, 12, 0, 13), Children = { new Border { Background = Ui.B("#ffffff25"), CornerRadius = new(2) }, bar } }, Ui.Grid(2, 10, hold, end) }, RenderTransform = drop }; Win.Deactivated += (_, _) => Expand(false); Win.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Expand(false); e.Handled = true; } };
    }
    void Expand(bool on) { if (wide == on) return; wide = on; open.Target = on ? 1 : 0; if (on) { Panel.CloseActive(false); Native.SetForegroundWindow(Win.Handle()); } AutomationProperties.SetItemStatus(peek, on ? "Expanded" : "Collapsed"); Update(); Lay(); }
    void Lay()
    {
        var all = Host.Child as StackPanel; if (all == null) { all = new() { Children = { peek, more } }; Host.Child = all; } bool song_ = Media.Now != null; music.Visibility = song_ ? Visibility.Visible : Visibility.Collapsed; double w = wide ? 323 : 205, h = wide ? song_ ? 178 : 126 : 37;
        Place(Math.Round(screen.Bounds.L + (screen.Bounds.W - w * K) / 2), Math.Round(screen.Bounds.T + 37 * K), Math.Round(w * K), Math.Round(h * K)); more.IsEnabled = wide;
    }
    public void Update()
    {
        if (!Focus.On) { if (Open) { wide = false; open.Target = 0; Dismiss(); } return; } if (Desktop.Fullscreen.Contains(screen.Handle)) return;
        left.Text = $"{(int)Math.Ceiling(Focus.Left.TotalSeconds) / 60:00}:{(int)Math.Ceiling(Focus.Left.TotalSeconds) % 60:00}"; name.Text = Focus.Paused ? "Paused" : "Focus"; dot.Opacity = Focus.Paused ? .4 : 1; ((TextBlock)hold.Content).Text = Focus.Paused ? "Resume timer" : "Pause timer"; AutomationProperties.SetName(hold, ((TextBlock)hold.Content).Text); AutomationProperties.SetName(peek, $"{name.Text}, {left.Text} left"); bar.Width = 289 * (Focus.Left / Focus.Length);
        if (Media.Now is { } t) { song.Text = t.Title; who.Text = t.Artist; cover.Background = t.Art == null ? Ui.B("#ffffff18") : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }; cover.Child = t.Art == null ? Ui.Icon("music", 22) : null; play.Content = Ui.Icon(t.Playing ? "pause" : "play", 19); AutomationProperties.SetName(play, t.Playing ? "Pause" : "Play"); play.IsEnabled = t.CanToggle; next.IsEnabled = t.CanNext; }
        if (!Open) { open.Snap(0); wide = false; Lay(); Reveal(); Bridge.Event("focus.started"); }
    }
    public void Settle() { if (Desktop.Fullscreen.Contains(screen.Handle)) { if (Open) Dismiss(); } else Update(); }
    protected override bool Extra(double dt, double now) { bool m = open.Step(dt, Comfort.Still ? 200 : 17); more.Opacity = M.Clamp(open.X * 1.7 - .7); drop.Y = -9 * (1 - open.X); return m; }
}

/// <summary>
/// Now Playing. At rest it is part of the dock, drawn in the same frame as the icons. Pull it out and it becomes its own piece of glass;
/// flick it back, or drop it on the dock, and it returns. There is only ever one.
/// </summary>
sealed class Player : Sheet
{
    readonly DockBar dock; readonly SpriteVisual docked = Compose.C.CreateSpriteVisual(); readonly Grid pad = new() { Background = Brushes.Transparent, Cursor = Cursors.SizeAll }; readonly Button[] keys; double wide, tall; bool floating, homing; Spring fade = new(0); string drawn = ""; Point grab; bool held, moved; Point32 from; double vy; long last; int lastY;
    readonly Border cover = Ui.Cover(null, 68, 14); readonly TextBlock title = Ui.Text("", 16, 600), artist = Ui.Text("", 13, 400, .82), time = Ui.Text("", 10, 400, .8), length = Ui.Text("", 10, 400, .8); readonly Button prev, play, next; readonly Slider seek; bool seeking; readonly Grid face; readonly System.Windows.Threading.DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(250) };
    public Player(DockBar d) : base("Now playing", d.Scale, 25, false, new(18, 16, 18, 12))
    {
        dock = d; Origin = new(.5f, 1); Rise = 0; dock.Top.Children.InsertAtTop(docked); docked.Opacity = 0; Button B(string icon, string name, Action go, double size) => Ui.Button(Ui.Icon(icon, size), name, go, null, 14, new(0));
        keys = [B("prev", "Previous track", () => _ = Media.Previous(), 0), B("play", "Play", () => _ = Media.Toggle(), 0), B("next", "Next track", () => _ = Media.Next(), 0)]; foreach (var k in keys) { k.Content = null; k.HorizontalAlignment = HorizontalAlignment.Right; k.Width = 25; k.Height = 30; k.Cursor = Cursors.Arrow; pad.Children.Add(k); } dock.Keys.Children.Add(pad); pad.Visibility = Visibility.Collapsed; AutomationProperties.SetName(pad, "Now playing");
        pad.MouseLeftButtonDown += (_, e) => { Hold(pad, e); }; pad.MouseMove += (_, _) => Drag(pad); pad.MouseLeftButtonUp += (_, e) => { bool click = held && !moved; Let(pad); if (click) Pull(false); e.Handled = true; }; pad.MouseWheel += (_, e) => { if (Media.Now is { } t && dock.Tiles.FirstOrDefault(x => x.Pin.AppId?.Equals(t.AppId, StringComparison.OrdinalIgnoreCase) == true || x.Pin.Exe != null && Path.GetFileName(x.Pin.Exe).Equals(t.AppId, StringComparison.OrdinalIgnoreCase)) is { } tile) dock.Nudge(tile, Math.Sign(e.Delta)); e.Handled = true; };
        prev = B("prev", "Previous track", () => _ = Media.Previous(), 24); play = B("play", "Play", () => _ = Media.Toggle(), 24); next = B("next", "Next track", () => _ = Media.Next(), 24); foreach (var k in new[] { prev, play, next }) { k.Width = 40; k.Height = 33; }
        var back = Ui.Button(Ui.Icon("dock", 14), "Return to the dock", Home, "#ffffff1f", 13, new(0)); back.Width = back.Height = 26; back.VerticalAlignment = VerticalAlignment.Top; seek = Ui.Slider("Position in the song", 0, v => { seeking = true; time.Text = ControlPanel.Clock(TimeSpan.FromSeconds(v)); }); seek.PreviewMouseLeftButtonUp += (_, _) => Commit(); seek.KeyUp += (_, _) => Commit(); void Commit() { if (!seeking) return; seeking = false; _ = Media.Seek(TimeSpan.FromSeconds(seek.Value)); }
        var text = Ui.Column(2, title, artist); text.VerticalAlignment = VerticalAlignment.Center; text.Margin = new(14, 0, 10, 0); DockPanel.SetDock(cover, Dock.Left); DockPanel.SetDock(back, Dock.Right); var head = new DockPanel { Children = { cover, back, text } }; var foot = Ui.Row(24, prev, play, next); foot.HorizontalAlignment = HorizontalAlignment.Center; var mid = Ui.Column(0, seek, Ui.Sides(time, length)); mid.Margin = new(0, 9, 0, 0); foot.Margin = new(0, 3, 0, 0); face = new() { Background = Brushes.Transparent, Cursor = Cursors.SizeAll, Children = { Ui.Column(0, head, mid, foot) } };
        face.MouseLeftButtonDown += (_, e) => Hold(face, e); face.MouseMove += (_, _) => Drag(face); face.MouseLeftButtonUp += (_, _) => Let(face); dock.Moved += Follow; tick.Tick += (_, _) => Time(); Frame.Run(Fade);
    }
    public override void Dispose() { dock.Moved -= Follow; tick.Stop(); base.Dispose(); }
    bool Here => Store.Now.MiniPlayer && Media.Now != null && !Focus.On;
    bool Hidden_ => Desktop.Fullscreen.Contains(dock.Screen.Handle);
    public void Settle() => Update();
    public void Update()
    {
        var b = dock.BedNow; double room = dock.Bounds.W / K - (b.width - dock.Extra) - 40; wide = Math.Clamp(room, 0, 248); if (wide < 80) wide = 0; tall = b.height - 12; bool stay = Here && !floating && wide > 0; dock.Extra = stay ? wide + 7 : 0; fade.Target = stay ? 1 : 0; pad.Visibility = stay ? Visibility.Visible : Visibility.Collapsed;
        if (floating && (!Here || Hidden_)) { if (Open) Dismiss(); if (!Here) floating = homing = false; } else if (floating && !Open) Reveal();
        if (Media.Now is { } t)
        {
            bool tiny = wide < 214; for (int i = 0; i < 3; i++) { keys[i].Margin = new(0, 0, tiny ? 5 : 5 + (2 - i) * 26, 0); keys[i].Visibility = tiny && i != 1 ? Visibility.Collapsed : Visibility.Visible; } keys[0].IsEnabled = prev.IsEnabled = t.CanPrevious; keys[1].IsEnabled = play.IsEnabled = t.CanToggle; keys[2].IsEnabled = next.IsEnabled = t.CanNext; foreach (var k in new[] { keys[1], play }) AutomationProperties.SetName(k, t.Playing ? "Pause" : "Play"); play.Content = Ui.Icon(t.Playing ? "pause" : "play", 24);
            title.Text = t.Title; artist.Text = t.Artist; cover.Background = t.Art == null ? Ui.B("#ffffff18") : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }; cover.Child = t.Art == null ? Ui.Icon("music", 30) : null; seek.IsEnabled = t.CanSeek; Time(); if (stay) Draw(t, tiny);
        }
        dock.Wake(); Frame.Run(Fade);
    }
    void Draw(Track t, bool tiny)
    {
        var key = $"{t.Title}|{t.Artist}|{t.Playing}|{t.Art?.GetHashCode()}|{wide}|{tall}|{t.CanNext}{t.CanPrevious}{t.CanToggle}"; if (key == drawn) return; drawn = key; Color A(Color c, double a) => Color.FromArgb((byte)(255 * a), c.R, c.G, c.B);
        var side = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 0, 5, 0) }; foreach (var (n, on) in new[] { ("prev", t.CanPrevious), (t.Playing ? "pause" : "play", t.CanToggle), ("next", t.CanNext) }) if (!tiny || n is "play" or "pause") side.Children.Add(new Border { Width = 26, Opacity = on ? 1 : .35, Child = Ui.Icon(n, 18) }); DockPanel.SetDock(side, Dock.Right); var art = Ui.Cover(t.Art, tall - 10, 10); DockPanel.SetDock(art, Dock.Left); var row = new DockPanel { Margin = new(5), Children = { art, side } }; if (!tiny) { var text = Ui.Column(0, Ui.Text(t.Title, 12.5, 600), Ui.Text(t.Artist, 11, 400, .85)); text.VerticalAlignment = VerticalAlignment.Center; text.Margin = new(9, 0, 6, 0); row.Children.Add(text); }
        var g = new Grid { Children = { new Border { CornerRadius = new(15), Background = Ui.B("#08090f70") }, new Border { CornerRadius = new(15), Opacity = .76, Background = new RadialGradientBrush(t.Tone, A(t.Tone, 0)) { Center = new(.12, .93), GradientOrigin = new(.12, .93), RadiusX = .73, RadiusY = 1.2 } }, new Border { CornerRadius = new(15), Opacity = .76, Background = new LinearGradientBrush(A(t.Lit, 0), A(t.Lit, .33), new Point(.4, 0), new Point(1, 1)) }, new Border { CornerRadius = new(15), BorderBrush = Ui.B("#ffffff24"), BorderThickness = new(1) }, row } };
        var bmp = Ui.Render(g, K, wide, tall); docked.Brush = Compose.Brush(bmp); docked.Size = new(bmp.PixelWidth, bmp.PixelHeight);
    }
    void Follow() { var b = dock.BedNow; double x = b.left + b.width - wide - 7, y = b.top + 6; docked.Offset = new((float)Math.Round(x * K), (float)Math.Round(y * K), 0); Canvas.SetLeft(pad, x); Canvas.SetTop(pad, y); pad.Width = wide; pad.Height = Math.Max(0, tall); }
    bool Fade(double dt, double now) { bool m = fade.Step(dt, Comfort.Still ? 200 : fade.Target > 0 ? 12 : 30); docked.Opacity = (float)M.Clamp((fade.X - .39) / .61); return m; }
    void Time() { if (!Open || seeking || Media.Now is not { } t) return; double all = (t.Length - t.Start).TotalSeconds; seek.Maximum = Math.Max(1, all); seek.SmallChange = 5; seek.LargeChange = 15; seek.Show((t.Here - t.Start).TotalSeconds); time.Text = all > 0 ? ControlPanel.Clock(t.Here) : ""; length.Text = all > 0 ? ControlPanel.Clock(t.Length) : ""; }
    Rect DockedAt { get { var b = dock.BedNow; return new(dock.Bounds.L + (b.left + b.width - (wide + 7) * (dock.Extra > 0 ? 1 : 0) - (dock.Extra > 0 ? 0 : wide + 7)) * K, dock.Bounds.T + (b.top + 6) * K, wide * K, tall * K); } }

    void Hold(UIElement e, MouseButtonEventArgs a) { if (homing) return; held = true; moved = false; Native.GetCursorPos(out from); grab = new(from.X - Target.L, from.Y - Target.T); e.CaptureMouse(); a.Handled = true; }
    void Drag(UIElement e)
    {
        if (!held) return; Native.GetCursorPos(out var p); if (!moved) { if (Math.Abs(p.X - from.X) + Math.Abs(p.Y - from.Y) < 6 * K) return; moved = true; lastY = p.Y; last = Environment.TickCount64; vy = 0; if (!floating) { grab = new(149 * K, 54 * K); Pull(true); } }
        long now = Environment.TickCount64; if (now > last) { vy = M.Mix(vy, (p.Y - lastY) * 1000.0 / (now - last), .5); lastY = p.Y; last = now; } var s = dock.Screen.Bounds; Carry(M.Clamp(p.X - grab.X, s.L + 5, s.R - 315 * K - 5), M.Clamp(p.Y - grab.Y, s.T + 34 * K, s.B - 191 * K));
    }
    void Let(UIElement e) { if (!held) return; held = false; e.ReleaseMouseCapture(); if (moved && floating) { double land = lastY + (Environment.TickCount64 - last < 90 ? vy * .16 : 0), edge = dock.Bounds.T + (dock.BedNow.top - 22) * K; if (land > edge) Home(); } moved = false; }
    /// <summary>Off the dock. following: it is under the pointer already.</summary>
    void Pull(bool following)
    {
        var a = DockedAt; floating = true; homing = false; Fill(face, 315); if (!Visible) { Shown.Snap(.7); Place(a.X, a.Y, a.Width, a.Height, true); } var s = dock.Screen.Bounds; Native.GetCursorPos(out var p); double x = following ? p.X - grab.X : a.X - 36 * K, y = following ? p.Y - grab.Y : a.Y - 210 * K + a.Height;
        Reveal(); Place(Math.Round(M.Clamp(x, s.L + 5, s.R - 320 * K)), Math.Round(y), Math.Round(315 * K), Math.Round(185 * K)); tick.Start(); Update(); fade.Snap(0); docked.Opacity = 0;
    }
    void Home() { if (!floating || homing) return; homing = true; dock.Extra = wide + 7; var b = dock.BedNow; double full = b.width - (dock.Extra0) + wide + 7, right = (dock.Bounds.W / K + full) / 2; Place(dock.Bounds.L + (right - wide - 7) * K, dock.Bounds.T + (b.top + 6) * K, wide * K, tall * K); }
    protected override bool Extra(double dt, double now)
    {
        if (!homing) return false; if (Travel > 3 * K) return true; homing = floating = false; tick.Stop(); Dismiss(); Update(); return true;
    }
}
