using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.UI.Composition;
namespace Breakwater;

/// <summary>Part of a window, as fractions of its size, so it still fits after the window has changed.</summary>
record struct Crop(double X, double Y, double W, double H)
{
    public const double Least = 160, Usual = 320, Most = 460, Tall = 300;
    public static readonly Crop Middle = new(.25, .25, .5, .5);
    /// <summary>The same part in the pixels of a window that is this large. Never empty and never outside.</summary>
    public readonly Rect32 Of(Point32 size)
    {
        int l = Math.Clamp((int)Math.Round(X * size.X), 0, Math.Max(0, size.X - 1)), t = Math.Clamp((int)Math.Round(Y * size.Y), 0, Math.Max(0, size.Y - 1));
        return new(l, t, Math.Clamp((int)Math.Round((X + W) * size.X), l + 1, Math.Max(l + 1, size.X)), Math.Clamp((int)Math.Round((Y + H) * size.Y), t + 1, Math.Max(t + 1, size.Y)));
    }
    /// <summary>How large it is shown at a wanted width, in its own proportions.</summary>
    public static Size Fit(Rect32 part, double want) { double a = Math.Max(1, part.W) / (double)Math.Max(1, part.H), w = Math.Clamp(want, Least, Most), h = w / a; return h > Tall ? new(Tall * a, Tall) : new(w, h); }
    // ---- a selection on a surface of size s, in DIPs
    public const double MinW = 64, MinH = 28;
    public static Rect Shift(Rect r, double dx, double dy, Size s) => new(Math.Clamp(r.X + dx, 0, Math.Max(0, s.Width - r.Width)), Math.Clamp(r.Y + dy, 0, Math.Max(0, s.Height - r.Height)), r.Width, r.Height);
    /// <summary>Moves some of the four edges by a distance. None passes its opposite or leaves the surface.</summary>
    public static Rect Pull(Rect r, bool left, bool top, bool right, bool bottom, double dx, double dy, Size s)
    {
        double w = Math.Min(MinW, s.Width), h = Math.Min(MinH, s.Height), l = r.Left, t = r.Top, e = r.Right, b = r.Bottom;
        if (left) l = Math.Clamp(l + dx, 0, Math.Max(0, e - w)); if (right) e = Math.Clamp(e + dx, Math.Min(s.Width, l + w), s.Width); if (top) t = Math.Clamp(t + dy, 0, Math.Max(0, b - h)); if (bottom) b = Math.Clamp(b + dy, Math.Min(s.Height, t + h), s.Height); return new(new Point(l, t), new Point(e, b));
    }
    public static Crop From(Rect r, Size s) => new(r.X / s.Width, r.Y / s.Height, r.Width / s.Width, r.Height / s.Height);
    public readonly Rect On(Size s) => new(X * s.Width, Y * s.Height, W * s.Width, H * s.Height);
}

/// <summary>The window at a size to draw on. Windows paints its picture over everything in here, so the selection stands in a window of its own above it.</summary>
sealed class Framing : Panel
{
    const double Head = 44, Foot = 48, Pad = 16; AppWindow app = null!; string target = ""; Pane? old; nint thumb; Point32 size; Size face; Rect sel; Overlay? shade; SpriteVisual? dark; bool taken, moved;
    Border? black; readonly Window cover; readonly Ink ink; Point from; Rect was; string grab = "";
    static Framing For(Screen32 s) => Get(s, x => new Framing(x));
    Framing(Screen32 s) : base("Keep in view", s, 880, 20, new(Pad, 0, Pad, 0))
    {
        Origin = new(.5f, .5f); Rise = 0; cover = Ui.Clear("Breakwater selection", Win.Handle(), false); ink = new(Paint); cover.Content = new Border { Background = Ui.B("#01000000"), Child = ink, Cursor = Cursors.Cross }; Win.PreviewKeyDown += Keys;
        cover.MouseLeftButtonDown += (_, e) => { if (taken) return; from = e.GetPosition(cover); was = sel; grab = moved ? Edges(from) : "new"; cover.CaptureMouse(); };
        cover.MouseMove += (_, e) => { var p = e.GetPosition(cover); if (!cover.IsMouseCaptured) { ((Border)cover.Content).Cursor = (moved ? Edges(p) : "new") switch { "new" => Cursors.Cross, "in" => Cursors.SizeAll, "l" or "r" => Cursors.SizeWE, "t" or "b" => Cursors.SizeNS, "lt" or "rb" => Cursors.SizeNWSE, _ => Cursors.SizeNESW }; return; } Drag(p); };
        cover.MouseLeftButtonUp += (_, e) => { if (!cover.IsMouseCaptured) return; Drag(e.GetPosition(cover)); cover.ReleaseMouseCapture(); if (sel == was) return; if (sel.Width >= Math.Min(Crop.MinW, face.Width) && sel.Height >= Math.Min(Crop.MinH, face.Height)) Take(); else { sel = was; ink.InvalidateVisual(); } };
    }
    /// <summary>old: the cutout that is framed anew. behind: the previews it was opened from, which Escape returns to.</summary>
    public static void Show(Screen32 s, AppWindow w, string target, Pane? old = null, Panel? behind = null)
    {
        if (Scenes.Private) return; if (old == null && Cutouts.Full) { App.Notice("Close a cutout to keep another."); return; }
        var f = For(s); if (!Desktop.Same(w)) { App.Fail("Window closed"); return; } if (w.Minimized || Native.IsIconic(w.Hwnd)) { App.Notice("Restore the window first."); return; }
        f.Release(); if (Native.DwmRegisterThumbnail(f.Win.Handle(), w.Hwnd, out f.thumb) != 0 || Native.DwmQueryThumbnailSourceSize(f.thumb, out f.size) != 0 || f.size.X < 8 || f.size.Y < 8) { f.Release(); App.Fail("This window can't be kept in view."); return; }
        (f.app, f.target, f.old, f.taken, f.moved) = (w, target, old, false, old != null); f.Fit(); f.Launch(true, behind);
    }
    protected override double Left(double w) => (w - Width) / 2;
    protected override double Top(double h) => (h - face.Height - Head - Foot) / 2;
    /// <summary>How large the picture is, which the place of the panel depends on.</summary>
    void Fit()
    {
        double most = Math.Min(880, Screen.Bounds.W / K - 48) - Pad * 2, high = Math.Min(560, Screen.Bounds.H / K - 120) - Head - Foot, q = Math.Min(most / size.X, high / size.Y); face = new(Math.Round(size.X * q), Math.Round(size.Y * q)); Width = Math.Max(440, face.Width + Pad * 2);
        sel = (old?.Part ?? Crop.Middle).On(face); if (sel.Width < Crop.MinW || sel.Height < Crop.MinH) sel = Crop.Shift(Crop.Pull(sel, false, false, true, true, 0, 0, face), 0, 0, face);
    }
    protected override UIElement Build()
    {
        var title = Ui.Text("Keep in view", 15, 600); AutomationProperties.SetHeadingLevel(title, AutomationHeadingLevel.Level1); var name = Ui.Data(Catalog.PinOf(app)?.Name ?? app.Title, 12); name.Foreground = Ui.B(Leaf.Three); name.MaxWidth = 260; name.HorizontalAlignment = HorizontalAlignment.Right; var top = Ui.Sides(title, name); top.Height = Head;
        var hint = Ui.Text("Drag around the part you want to keep.", 12.5); hint.Foreground = Ui.B(Leaf.Two); hint.HorizontalAlignment = HorizontalAlignment.Left; Button B(string s, Action go, string? back, string ink) { var t = Ui.Text(s, 12.5, 600); t.Foreground = Ui.B(ink); var b = Ui.Button(t, s, go, back, 9, new(12, 0, 12, 0)); b.Height = 32; b.VerticalAlignment = VerticalAlignment.Center; return b; }
        var foot = Ui.Sides(hint, Ui.Row(6, B("Cancel", () => CloseActive(), null, Leaf.Two), B("Keep in view", Take, "#ffcb7814", Leaf.Amber))); foot.Height = Foot;
        if (shade == null) { shade = new("Breakwater shade", Screen.Bounds); dark = Compose.C.CreateSpriteVisual(); dark.RelativeSizeAdjustment = Vector2.One; dark.Brush = Compose.C.CreateColorBrush(GlassBody.Ui("#000000")); dark.Opacity = 0; shade.Root.Children.InsertAtTop(dark); shade.Show(true); }
        return new StackPanel { Children = { top, (black = new Border { Width = face.Width, Height = face.Height, Background = Brushes.Black }), foot } };
    }
    protected override void FocusFirst() { Win.Focus(); AutomationProperties.SetHelpText(Win, Lang.S("Arrow keys move the selection, Shift changes its size, Enter keeps it.")); }
    string Edges(Point p)
    {
        const double g = 8; if (!Rect.Inflate(sel, g, g).Contains(p)) return "new"; var s = (Math.Abs(p.X - sel.Left) <= g ? "l" : Math.Abs(p.X - sel.Right) <= g ? "r" : "") + (Math.Abs(p.Y - sel.Top) <= g ? "t" : Math.Abs(p.Y - sel.Bottom) <= g ? "b" : ""); return s == "" ? "in" : s;
    }
    void Drag(Point p)
    {
        var d = p - from; if (grab == "new") { if (d.Length < 3) return; double x = Math.Clamp(p.X, 0, face.Width), y = Math.Clamp(p.Y, 0, face.Height); sel = new(new Point(Math.Clamp(from.X, 0, face.Width), Math.Clamp(from.Y, 0, face.Height)), new Point(x, y)); }
        else sel = grab == "in" ? Crop.Shift(was, d.X, d.Y, face) : Crop.Pull(was, grab.Contains('l'), grab.Contains('t'), grab.Contains('r'), grab.Contains('b'), d.X, d.Y, face); ink.InvalidateVisual();
    }
    void Keys(object s, KeyEventArgs e)
    {
        int x = e.Key == Key.Right ? 1 : e.Key == Key.Left ? -1 : 0, y = e.Key == Key.Down ? 1 : e.Key == Key.Up ? -1 : 0; var m = Keyboard.Modifiers;
        if (x != 0 || y != 0) { e.Handled = true; moved = true; if (m == ModifierKeys.Shift) sel = Crop.Pull(sel, false, false, true, true, x * 4, y * 4, face); else { int by = m == ModifierKeys.Control ? 16 : 4; sel = Crop.Shift(sel, x * by, y * by, face); } ink.InvalidateVisual(); }
        else if (e.Key == Key.Enter && e.OriginalSource is not Button) { e.Handled = true; Take(); }
    }
    /// <summary>The part leaves the surface from exactly where it is seen.</summary>
    void Take()
    {
        if (taken || Active != this) return; taken = true; if (black != null) black.Background = null; ink.InvalidateVisual(); var o = Spot(); var at = new Rect32((int)Math.Round(o.X + sel.X * K), (int)Math.Round(o.Y + sel.Y * K), (int)Math.Round(o.X + sel.Right * K), (int)Math.Round(o.Y + sel.Bottom * K));
        var crop = Crop.From(sel, face); var (w, t, was) = (app, target, old); Cutouts.Keep(Screen, w, t, crop, at, was); CloseActive();       // the part is up before the surface goes, or there would be a gap
    }
    /// <summary>The upper left corner of the picture on the screen, in pixels.</summary>
    Point Spot() => new(Now.X + (Now.Width - face.Width * K) / 2, Now.Y + Head * K);
    void Paint(DrawingContext dc)
    {
        double w = face.Width, h = face.Height; if (w < 1) return; dc.DrawGeometry(Ui.B("#0000007a"), null, new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new(0, 0, w, h)), new RectangleGeometry(sel)));
        var line = taken ? "#fff4dc" : Leaf.Amber; dc.DrawRectangle(null, Leaf.P(line, 1.6), sel); var pen = Leaf.P(line, 2.4);
        foreach (var (c, x, y) in new[] { (sel.TopLeft, 1, 1), (sel.TopRight, -1, 1), (sel.BottomLeft, 1, -1), (sel.BottomRight, -1, -1) }) { dc.DrawLine(pen, c, new(c.X + 10 * x, c.Y)); dc.DrawLine(pen, c, new(c.X, c.Y + 10 * y)); }
    }
    protected override bool Extra(double dt, double now)
    {
        double p = M.Clamp(Shown.X); if (dark != null) dark.Opacity = (float)(p * .32); if (thumb == 0) return false; var o = Spot(); double x = o.X - WinAt.L, y = o.Y - WinAt.T;
        bool there = Native.DwmUpdateThumbnailProperties(thumb, new() { Flags = 1 | 4 | 8, Dest = new((int)Math.Round(x), (int)Math.Round(y), (int)Math.Round(x + face.Width * K), (int)Math.Round(y + face.Height * K)), Opacity = (byte)(255 * M.Clamp(p * 1.6 - .2)), Visible = 1 }) == 0;
        if (!there || !Desktop.Same(app)) { Release(); App.Fail("This window can't be kept in view."); Win.Dispatcher.BeginInvoke(() => { if (Active == this) CloseActive(); }); return false; }
        if (Open && !cover.IsVisible) { cover.Show(); ink.InvalidateVisual(); } cover.Opacity = 1; ((UIElement)cover.Content).Opacity = p; cover.Place(new((int)Math.Round(o.X), (int)Math.Round(o.Y), (int)Math.Round(o.X + face.Width * K), (int)Math.Round(o.Y + face.Height * K))); return false;
    }
    void Release() { if (thumb != 0) Native.DwmUnregisterThumbnail(thumb); thumb = 0; }
    protected override void Closed() { if (cover.IsMouseCaptured) cover.ReleaseMouseCapture(); }
    protected override void Hidden() { cover.Hide(); Release(); shade?.Dispose(); shade = null; dark = null; old = null; }
    public override void Dispose() { Hidden(); cover.Close(); base.Dispose(); }
}

/// <summary>A part of a window that stays in sight, live. Windows draws it; nothing is captured, and no click goes through to the app.</summary>
sealed class Pane : Sheet
{
    const double Head = 32, Pad = 8; public readonly Screen32 Screen; public readonly AppWindow App_; public readonly string Target_; public Crop Part { get; private set; }
    nint thumb; Point32 size; double want = Crop.Usual; Flight? flight; bool away, ended, offer, inside; string state = "?"; readonly FrameworkElement head; readonly Border index, plate, words, corner; readonly Button[] keys; readonly DispatcherTimer end = new() { Interval = TimeSpan.FromMilliseconds(1600) };
    protected override (double, double, double, double) Flow => (27, .87, 27, .9);
    protected override bool Instant => !Comfort.Still;
    public string Name => Catalog.PinOf(App_)?.Name ?? App_.Title;
    public bool Ended => ended; public Rect32 Source_ => Part.Of(size);
    public Pane(Screen32 s, AppWindow w, string target, Crop c) : base("Breakwater cutout, " + (Catalog.PinOf(w)?.Name ?? "window"), s.Scale, 16, false, new(0))
    {
        (Screen, App_, Target_, Part) = (s, w, target, c); Origin = new(.5f, .5f); Rise = 0; var name = Ui.Data(Name, 12, 600); name.HorizontalAlignment = HorizontalAlignment.Left; name.Margin = new(7, 0, 0, 0); index = new Border { Width = 20, Height = 1.6, CornerRadius = new(.8), Background = Ui.B(Leaf.Amber), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new(23, 0, 0, 3), IsHitTestVisible = false };
        Button B(string icon, string say, Action go) { var b = Tiles.Round(icon, say, go, 26, null, 13); b.ToolTip = new ToolTip { Content = Lang.S(say) }; b.Opacity = 0; b.IsKeyboardFocusWithinChanged += (_, _) => Keys(); return b; }
        keys = [B("scan", "Reframe", () => Framing.Show(Screen, Fresh() ?? App_, Target_, this)), B("pop", "Show source", Source), B("close", "Close cutout", () => Cutouts.Drop(this))];
        var bar = Ui.Sides(Ui.Sides(name, new Border(), new(0)), Ui.Row(0, keys)); var icon = Ui.AppIcon(target, 16, true); DockPanel.SetDock(icon, Dock.Left); var row = new DockPanel { Children = { icon, bar } }; head = new Grid { Height = Head, Margin = new(Pad + 2, 0, 5, 0), Background = Brushes.Transparent, Cursor = Cursors.SizeAll, Children = { row, index } };
        words = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; plate = new() { Background = Ui.B("#0d1013"), Child = words, Margin = new(Pad, 0, Pad, Pad), Cursor = Cursors.Hand }; plate.MouseLeftButtonUp += (_, e) => { if (e.OriginalSource is DependencyObject o && !In<Button>(o)) Source(); };
        corner = new() { Width = 18, Height = 18, Background = Brushes.Transparent, Cursor = Cursors.SizeNWSE, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom }; AutomationProperties.SetName(plate, "Show source"); DockPanel.SetDock(head, Dock.Top); Host.Child = new Grid { Background = Brushes.Transparent, Children = { new DockPanel { Children = { head, plate } }, corner } };
        Point32 p0 = default; Rect32 r0 = default; double w0 = 0; void Hold(FrameworkElement e, Action<int, int> move, Action done) { e.MouseLeftButtonDown += (_, a) => { if (ended || a.OriginalSource is DependencyObject o && In<Button>(o)) return; Native.GetCursorPos(out p0); r0 = Target; w0 = want; a.Handled = e.CaptureMouse(); }; e.MouseMove += (_, _) => { if (!e.IsMouseCaptured) return; Native.GetCursorPos(out var p); move(p.X - p0.X, p.Y - p0.Y); }; e.MouseLeftButtonUp += (_, _) => { if (e.IsMouseCaptured) { e.ReleaseMouseCapture(); done(); } }; }
        Hold(head, (dx, dy) => { Carry(r0.L + dx, r0.T + dy); Wake(); }, () => Stay(Target)); Hold(corner, (dx, dy) => { var f = Crop.Fit(Part.Of(size), w0); want = Math.Clamp(f.Width + Math.Max(dx, dy * f.Width / Math.Max(1, f.Height)) / K, Crop.Least, Crop.Most); Lay(r0.L, r0.T, true); }, () => Stay(Target));
        Win.MouseEnter += (_, _) => { inside = true; Keys(); }; Win.MouseLeave += (_, _) => { inside = false; Keys(); }; end.Tick += (_, _) => { end.Stop(); Cutouts.Drop(this); }; Restyle();
    }
    static bool In<T>(DependencyObject? o) { for (; o != null; o = o is System.Windows.Media.Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o)) if (o is T) return true; return false; }
    void Keys() { bool all = inside || keys.Any(k => k.IsKeyboardFocusWithin); for (int i = 0; i < keys.Length; i++) keys[i].Opacity = all || i == 0 && offer ? 1 : 0; }
    /// <summary>The window as it is now, not as it was when it was chosen.</summary>
    AppWindow? Fresh() => Desktop.Windows.FirstOrDefault(w => w.Hwnd == App_.Hwnd && w.Pid == App_.Pid && w.Created == App_.Created);
    void Source() { if (!ended && !Desktop.Activate(App_)) App.Fail("Windows kept focus where it was."); }
    (double w, double h) Outer { get { var f = Crop.Fit(size.X > 0 ? Part.Of(size) : new(0, 0, 16, 9), want); return (Math.Round((Math.Max(Crop.Least, f.Width) + Pad * 2) * K), Math.Round((f.Height + Head + Pad) * K)); } }
    void Lay(double left, double top, bool jump) { var (w, h) = Outer; Place(left, top, w, h, jump); }
    /// <summary>Brings it back inside the free part of its screen. shortcut: it stays on the screen it was made on, move it across when someone asks.</summary>
    void Stay(Rect32 at) { var (w, h) = Outer; var a = Screen.Work; int top = Screen.Bounds.T + (int)((Rail.Height + 4) * K); Place(Math.Clamp(at.L, a.L, Math.Max(a.L, a.R - (int)w)), Math.Clamp(at.T, top, Math.Max(top, a.B - (int)h)), w, h); }
    bool Register() { Release(); return Native.DwmRegisterThumbnail(Win.Handle(), App_.Hwnd, out thumb) == 0 && Native.DwmQueryThumbnailSourceSize(thumb, out size) == 0 && size.X > 7 && size.Y > 7; }
    void Release() { if (thumb != 0) Native.DwmUnregisterThumbnail(thumb); thumb = 0; }
    /// <summary>from: where the part is seen now, which it leaves for its place under the bar.</summary>
    public bool Start(Rect32? from, int top)
    {
        if (!Register()) { Release(); return false; } state = ""; var (w, h) = Outer; double left = Math.Round(Screen.Bounds.R - 16 * K - w); int least = (int)(top + h) > Screen.Work.B ? Math.Max(Screen.Bounds.T + (int)(52 * K), Screen.Work.B - (int)h) : top;
        Place(left, least, w, h, true); if (from is not { } f || Comfort.Still) { Reveal(); return true; }
        // It is ready before the part leaves, so nothing holds up the flight, and comes out under it at the end.
        head.Opacity = index.Opacity = 0; var to = Frame_(new(left, least, w, h)); flight = new(this, f, new((int)Math.Round(to.X), (int)Math.Round(to.Y), (int)Math.Round(to.Right), (int)Math.Round(to.Bottom)), new(Pad * K + (w - Pad * 2 * K - to.Width) / 2, Head * K, Pad * K, Pad * K)); return true;
    }
    /// <summary>The flight is over: the same picture stands below it.</summary>
    public void Land()
    {
        flight = null; if (ended) return; Leaf.Move(head, UIElement.OpacityProperty, 0, 1, 100); Leaf.Move(index, UIElement.OpacityProperty, 0, 1, 60, null, 50); Leaf.Move(index, FrameworkElement.WidthProperty, 0, 20, 120, null, 50);
    }
    /// <summary>Where the picture stands in a cutout of this size: as large as it fits, in the middle.</summary>
    Rect Frame_(Rect r)
    {
        var part = Part.Of(size); double x = r.X + Pad * K, y = r.Y + Head * K, w = Math.Max(1, r.Width - Pad * 2 * K), h = Math.Max(1, r.Height - (Head + Pad) * K), q = Math.Min(w / part.W, h / part.H); return new(x + (w - part.W * q) / 2, y + (h - part.H * q) / 2, part.W * q, part.H * q);
    }
    public void Again(Crop c) { Part = c; offer = false; Keys(); state = "?"; Settle(); if (!ended && size.X > 0) { var t = Target; var (w, h) = Outer; Stay(new((int)(t.R - w), t.T, t.R, t.T + (int)h)); } }
    /// <summary>Windows came, went or changed: what can be shown now.</summary>
    public void Settle()
    {
        if (ended) return; if (flight != null && (!Desktop.Same(App_) || Scenes.Private || Desktop.Taken(Screen.Handle) || Native.IsIconic(App_.Hwnd))) flight.Stop(); if (!Desktop.Same(App_)) { ended = true; Release(); Say("Window closed", null, null); end.Start(); return; }
        bool hide = Scenes.Private || Desktop.Taken(Screen.Handle); if (hide != away) { away = hide; if (hide) { Release(); state = "?"; base.Dismiss(); return; } Reveal(); } if (away) return;
        if (Native.IsIconic(App_.Hwnd)) { if (state != "min") { state = "min"; Release(); Say("Window minimized", "Restore", Source); } return; }
        if (thumb == 0 || state != "") { if (Register()) { state = ""; words.Child = null; } else { Release(); if (state != "off") { state = "off"; Say("Preview unavailable", "Retry", () => { state = "?"; Settle(); }); } return; } }
        if (Native.DwmQueryThumbnailSourceSize(thumb, out var now) == 0 && now != size && now.X > 7 && now.Y > 7) { var had = Outer; size = now; offer = true; Keys(); if (Outer != had && flight == null) { var t = Target; Stay(new((int)(t.R - Outer.w), t.T, t.R, t.B)); } } Wake();
    }
    void Say(string text, string? act, Action? go)
    {
        var t = Ui.Text(text, 12.5, 550); t.HorizontalAlignment = HorizontalAlignment.Center; if (act == null) { words.Child = t; return; } var b = Ui.Button(Ui.Text(act, 12, 550), act, go!, "#ffffff14", 9, new(11, 0, 11, 0)); b.Height = 28; b.HorizontalAlignment = HorizontalAlignment.Center; words.Child = Ui.Column(7, t, b);
    }
    protected override bool Extra(double dt, double now)
    {
        if (thumb == 0) return false; var at = Frame_(Now); double x = at.X - WinAt.L, y = at.Y - WinAt.T;
        if (Native.DwmUpdateThumbnailProperties(thumb, new() { Flags = 1 | 2 | 4 | 8, Dest = new((int)Math.Round(x), (int)Math.Round(y), (int)Math.Round(x + at.Width), (int)Math.Round(y + at.Height)), Source = Part.Of(size), Opacity = (byte)(255 * M.Clamp(Shown.X)), Visible = 1 }) != 0) { Release(); Win.Dispatcher.BeginInvoke(Settle); }
        return false;
    }
    public override void Restyle() { base.Restyle(); if (plate != null) Wake(); }
    public override void Dispose() { ended = true; end.Stop(); flight?.Stop(); Release(); base.Dispose(); }
    /// <summary>It is no longer wanted: it fades, and then its windows go.</summary>
    public void Leave() { ended = true; end.Stop(); flight?.Stop(); if (!Visible) { Dispose(); return; } Dismiss(); }
    protected override void Hidden() { if (ended) Win.Dispatcher.BeginInvoke(Dispose); }
}

/// <summary>The way from the surface to the place under the bar, on glass of its own that lets every click through. The frame forms around the part while it travels.</summary>
sealed class Flight
{
    readonly Pane pane; readonly Overlay below, above; readonly GlassBody body; readonly Thickness rim; Spring x, y, w, h; readonly Rect32 to; nint thumb; double born = -1, landed = -1; bool done;
    /// <summary>rim: how far the glass reaches past the picture, in pixels.</summary>
    public Flight(Pane p, Rect32 from, Rect32 to, Thickness rim)
    {
        (pane, this.to, this.rim) = (p, to, rim); int pad = (int)(110 * p.K); var all = new Rect32(Math.Min(from.L, to.L) - pad, Math.Min(from.T, to.T) - pad, Math.Max(from.R, to.R) + pad, Math.Max(from.B, to.B) + pad); below = new("Breakwater cutout flight glass", all); above = new("Breakwater cutout flight", all);
        body = new(false, p.K, (float)(16 * p.K)); body.SetFinish(Shell.Glass, 0); body.Visual.RelativeSizeAdjustment = Vector2.One; body.Visual.Opacity = 0; below.Root.Children.InsertAtTop(body.Visual); (x, y, w, h) = (new(from.L), new(from.T), new(from.W), new(from.H));
        if (Native.DwmRegisterThumbnail(above.Hwnd, p.App_.Hwnd, out thumb) != 0) thumb = 0; Draw(0); below.Show(true); above.Show(true); Frame.Run(Step);
    }
    void Draw(double t)
    {
        double l = x.X - below.Bounds.L, u = y.X - below.Bounds.T, L = l - rim.Left, T = u - rim.Top, W = w.X + rim.Left * 2, H = h.X + rim.Top + rim.Bottom; float r = (float)Math.Min(16 * pane.K, Math.Min(W, H) / 2);
        body.SetPath(Shapes.RoundRect((float)L + .5f, (float)T + .5f, (float)W - 1, (float)H - 1, r)); body.Shadow(L, T, W, H, 1); body.Visual.Opacity = (float)Lumen.Ramp(t, .1, .3);
        if (thumb != 0) Native.DwmUpdateThumbnailProperties(thumb, new() { Flags = 1 | 2 | 4 | 8, Dest = new((int)Math.Round(l), (int)Math.Round(u), (int)Math.Round(l + w.X), (int)Math.Round(u + h.X)), Source = pane.Source_, Opacity = 255, Visible = 1 });
    }
    bool Step(double dt, double now)
    {
        if (done) return false; if (born < 0) born = now; double t = now - born; if (t >= .065 && x.Target != to.L) (x.Target, y.Target, w.Target, h.Target) = (to.L, to.T, to.W, to.H);
        bool more = t < .32 | x.Step(dt, 27, .87, .1) | y.Step(dt, 27, .87, .1) | w.Step(dt, 27, .9, .1) | h.Step(dt, 27, .9, .1); Draw(t); if (more) return true;
        if (landed < 0) { landed = now; pane.Reveal(); } if (now - landed < .07) return true; Stop(); return false;
    }
    public void Stop() { if (done) return; done = true; if (landed < 0) pane.Reveal(); if (thumb != 0) Native.DwmUnregisterThumbnail(thumb); below.Dispose(); above.Dispose(); pane.Land(); }
}

/// <summary>The parts of windows that are kept in view, two at the most. They live as long as their windows do and are not saved.</summary>
static class Cutouts
{
    public const int Most = 2; static readonly List<Pane> all = []; static bool wired; public static IReadOnlyList<Pane> All => all; public static bool Full => all.Count(p => !p.Ended) >= Most;
    public static void Keep(Screen32 s, AppWindow w, string target, Crop c, Rect32? from, Pane? old = null)
    {
        if (old != null && all.Contains(old)) { old.Again(c); return; } if (Full) { App.Notice("Close a cutout to keep another."); return; } if (!wired) { wired = true; Desktop.Changed += Settle; Comfort.Changed += () => { foreach (var p in all) p.Restyle(); }; }
        var pane = new Pane(s, w, target, c); int top = s.Bounds.T + (int)((Rail.Height + 16) * s.Scale); foreach (var o in all.Where(o => !o.Ended && o.Screen.Handle == s.Handle)) if (o.Target.T < top + 40 * s.Scale && o.Target.R > s.Bounds.R - 40 * s.Scale) top = o.Target.B + (int)(12 * s.Scale);
        if (!pane.Start(from, top)) { pane.Dispose(); App.Fail("This window can't be kept in view."); return; } all.Add(pane);
    }
    public static void Drop(Pane p) { all.Remove(p); p.Leave(); }
    /// <summary>What may be seen has changed: a window, a full-screen app, Presentation or the lock.</summary>
    public static void Settle() { foreach (var p in all.ToArray()) p.Settle(); }
    public static void Restyle() { foreach (var p in all) p.Restyle(); }
    public static void Clear() { foreach (var p in all) p.Dispose(); all.Clear(); }
    /// <summary>New screens, new windows of ours: the same parts, each on its screen or else on the main one.</summary>
    public static void Again(Action rebuild)
    {
        var kept = all.Where(p => !p.Ended).Select(p => (p.App_, p.Target_, p.Part, p.Screen.Name)).ToArray(); rebuild(); var screens = Native.Screens(); foreach (var (w, t, c, name) in kept) if (Desktop.Same(w) && !Native.IsIconic(w.Hwnd)) Keep(screens.FirstOrDefault(s => s.Name == name) ?? screens[0], w, t, c, null);
    }
}
