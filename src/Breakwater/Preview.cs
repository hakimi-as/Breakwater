using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
namespace Breakwater;

/// <summary>What the settings on a page do, drawn small above them from the values as they are. The desktop itself shows them too, but the window may stand in front of it. It shows your wallpaper and your own things, never another window.</summary>
sealed class Preview : Grid
{
    /// <summary>What it stands on: 0 your desktop, 1 a white page, 2 a dark one.</summary>
    static int ground; static double split = .58; readonly string page; readonly Ink ink; double at = double.NaN, near, play = -1; readonly Dictionary<string, ImageSource> icons = []; readonly RectangleGeometry clip = new() { RadiusX = 18, RadiusY = 18 };
    public static bool Has(string page) => page is not ("About" or "Wallpaper");
    /// <summary>The wallpaper chosen in Windows, as far as it can be read.</summary>
    public static ImageSource? Own => Breakwater.Wall.Before_ is { } f ? Open(f) : Wall()?.sharp;
    static ImageSource? Open(string f) { try { if (Shelf.Remote(f) || !File.Exists(f)) return null; var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 400; i.UriSource = new(f); i.EndInit(); i.Freeze(); return i; } catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or COMException or ArgumentException) { return null; } }
    public Preview(string page)
    {
        this.page = page; Height = 204; ClipToBounds = true; Clip = clip; ink = new Ink(Paint); Children.Add(ink); SizeChanged += (_, _) => clip.Rect = new(0, 0, ActualWidth, ActualHeight); AutomationProperties.SetName(this, Lang.S("Preview")); Background = Brushes.Transparent;
        void Again() { if (IsLoaded) ink.InvalidateVisual(); } Loaded += (_, _) => { Store.Changed += Again; Devices.Changed += Again; Again(); }; Unloaded += (_, _) => { Store.Changed -= Again; Devices.Changed -= Again; }; _ = Fetch();
        if (page == "Glass") { Cursor = Cursors.SizeWE; Focusable = true; FocusVisualStyle = (Style)Application.Current.FindResource("Inset"); AutomationProperties.SetName(this, Lang.S("Preview") + ", " + Lang.S("the left and right arrows move the divider")); MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) Split(.58); else { CaptureMouse(); Split(e.GetPosition(this).X / ActualWidth); } }; MouseMove += (_, e) => { if (IsMouseCaptured) Split(e.GetPosition(this).X / ActualWidth); }; MouseLeftButtonUp += (_, _) => ReleaseMouseCapture(); KeyDown += (_, e) => { if (e.Key is Key.Left or Key.Right) { e.Handled = true; Split(split + (e.Key == Key.Left ? -.04 : .04)); } }; return; }
        if (page is "Dock" or "Pinned apps" or "Motion") { MouseMove += (_, e) => { at = e.GetPosition(this).X; Swell(1); }; MouseLeave += (_, _) => Swell(0); }
        if (page == "Motion") { var b = Ui.Button(Ui.Row(7, Ui.Icon("restart", 13), Ui.Text("Replay", 12, 550)), "Replay", Replay, "#111518d9", 9, new(11, 6, 12, 7)); b.HorizontalAlignment = HorizontalAlignment.Right; b.VerticalAlignment = VerticalAlignment.Bottom; b.Margin = new(0, 0, 10, 10); Children.Add(b); Loaded += (_, _) => Replay(); }
        if (page is "Desktop" or "Home and widgets") return; var row = Ui.Row(2); string[] names = ["Desktop", "Light", "Dark"], signs = ["screen", "sun", "moon"]; var keys = new List<Button>(); void Mark() { for (int i = 0; i < 3; i++) keys[i].Background = i == ground ? Ui.B("#ffffff2b") : Brushes.Transparent; }
        for (int i = 0; i < 3; i++) { int j = i; var b = Tiles.Round(signs[i], $"{Lang.S("Preview on")} {Lang.S(names[i])}", () => { ground = j; Mark(); ink.InvalidateVisual(); }, 28, null, 14); keys.Add(b); row.Children.Add(b); } Mark(); Children.Add(new Border { Child = row, Background = Ui.B("#111518d9"), CornerRadius = new(16), Padding = new(3), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 10, 10, 0) });
    }
    void Split(double v) { split = M.Clamp(v, .06, .94); ink.InvalidateVisual(); }
    double to; void Swell(double v) { to = v; if (Comfort.Still) { near = v; ink.InvalidateVisual(); return; } Frame.Run(Step); bool Step(double dt, double now) { near = M.Clamp(near + (to > near ? dt : -dt) * 7); if (Math.Abs(near - to) < .001 || !IsLoaded) near = to; ink.InvalidateVisual(); return near != to; } }
    void Replay() { if (Comfort.Still) return; double start = -1; play = 0; Frame.Run(Step); bool Step(double dt, double now) { if (start < 0) start = now; play = (now - start) / 3.2; if (play >= 1 || !IsLoaded) play = -1; ink.InvalidateVisual(); return play >= 0; } }
    static Pin[] Pins => Store.Now.Pins ?? Catalog.Defaults();
    async Task Fetch() { foreach (var p in Pins.Take(12).ToArray()) if (await Catalog.Icon(p.Target) is { } i) { icons[p.Target] = i; if (IsLoaded) ink.InvalidateVisual(); } }

    // ------------------------------------------------------------ the desktop behind it
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfoW(uint what, uint n, StringBuilder s, uint f);
    static (string path, ImageSource sharp, ImageSource soft)? wall;
    /// <summary>Your wallpaper, and the same blurred as the glass blurs it. Null when there is none to read.</summary>
    static (ImageSource sharp, ImageSource soft)? Wall()
    {
        var s = new StringBuilder(520); if (!SystemParametersInfoW(0x73, 520, s, 0) || s.ToString() is not { Length: > 0 } f) return null; if (wall is { } w && w.path == f) return (w.sharp, w.soft);
        try
        {
            if (Shelf.Remote(f) || !File.Exists(f)) return null; var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 1200; i.UriSource = new(f); i.EndInit(); i.Freeze();
            var img = new Image { Source = i, Width = 400, Height = 400.0 * i.PixelHeight / i.PixelWidth, Stretch = Stretch.Fill, Effect = new BlurEffect { Radius = 14 } }; var soft = Ui.Render(img, 1, img.Width, img.Height); wall = (f, i, soft); return (i, soft);
        }
        catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or COMException or ArgumentException) { Log.Error("wallpaper", e); return null; }
    }
    static void Ground(DrawingContext dc, int on, double w, double h, bool soft)
    {
        if (on == 0 && Wall() is { } p) { var i = soft ? p.soft : p.sharp; double s = Math.Max(w / i.Width, h / i.Height), W = i.Width * s, H = i.Height * s; dc.PushClip(new RectangleGeometry(new(0, 0, w, h))); dc.DrawImage(i, new((w - W) / 2, (h - H) * .72, W, H)); dc.Pop(); return; }
        dc.DrawRectangle(Ui.B(on == 1 ? "#f3f4f5" : "#171a1c"), null, new(0, 0, w, h)); if (soft || on != 1) return; for (int i = 0; i < 9; i++) dc.DrawRectangle(Ui.B(i == 0 ? "#30343a" : "#c3c7cc"), null, new(w * .62 + 34, 26 + i * 19, (i == 0 ? .5 : i % 4 == 3 ? .55 : .8) * w * .3, i == 0 ? 8 : 5));
    }
    /// <summary>One pane from the recipe the dock itself uses: the same tint, softness and rim.</summary>
    static void Glass(DrawingContext dc, Geometry shape, Rect box, int on, double w, double h)
    {
        var s = Store.Now; var f = Finish.Named(s.Finish); bool keel = f.Name == "Keel"; Color c; double blur = 1; if (keel) { c = Finish.Css(f.Tint); c.A = (byte)(255 * M.Clamp(.6 * s.Tint, 0, .97)); } else { c = Finish.Css(f.Tint); c.A = (byte)Math.Min(255, c.A * s.Tint); blur = Math.Min(1, f.Blur * s.Clarity / 7); } if (Comfort.Opaque) { c = Finish.Css(keel ? "#101317" : f.Surface[..7]); blur = 0; }
        dc.DrawGeometry(Ui.B("#00000040"), new Pen(Ui.B("#0000001c"), 7), Moved(shape, 0, 4)); dc.PushClip(shape); Ground(dc, on, w, h, false); if (blur > 0) { dc.PushOpacity(blur); Ground(dc, on, w, h, true); dc.Pop(); } dc.DrawRectangle(new SolidColorBrush(c), null, box); dc.Pop();
        var rim = new LinearGradientBrush(Finish.Css(keel ? "#ffffff66" : f.Rim + "9b"), Finish.Css("#ffffff1c"), 90); dc.DrawGeometry(null, new Pen(rim, 1), shape); dc.PushClip(shape); dc.DrawGeometry(null, new Pen(Ui.B("#ffffff14"), 3), shape); dc.Pop();
    }
    static Geometry Moved(Geometry g, double x, double y) { var c = g.Clone(); c.Transform = new TranslateTransform(x, y); return c; }
    static void Words(DrawingContext dc, string s, double x, double y, double size, string css = "#f6f5f0", int weight = 400, bool middle = false, double most = 400) { var t = new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new(Ui.Font, FontStyles.Normal, FontWeight.FromOpenTypeWeight(weight), FontStretches.Normal), size, Ui.B(css), 1.25) { MaxTextWidth = most, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis }; dc.DrawText(t, new(middle ? x - t.Width / 2 : x, y)); }

    // ------------------------------------------------------------ the pictures
    void Paint(DrawingContext dc)
    {
        double w = ink.RenderSize.Width, h = ink.RenderSize.Height; if (w < 40 || h < 60) return; int on = page is "Desktop" or "Home and widgets" ? 2 : ground;
        if (page == "Glass") { Ground(dc, ground, w, h, false); Dock(dc, w, h, ground, 1.25); double x = Math.Round(w * split); int other = ground == 1 ? 2 : 1; dc.PushClip(new RectangleGeometry(new(x, 0, w - x, h))); Ground(dc, other, w, h, false); Dock(dc, w, h, other, 1.25); dc.Pop(); dc.DrawRectangle(Brushes.White, new Pen(Ui.B("#00000040"), 1), new(x - 1, 0, 2, h)); dc.DrawRoundedRectangle(Ui.B("#111518"), new Pen(Ui.B("#ffffff59"), 1), new(x - 14, 26, 28, 36), 10, 10); dc.DrawGeometry(null, Leaf.P("#f6f5f0", 1.6), Geometry.Parse(FormattableString.Invariant($"M{x - 3.5} 39L{x - 7.5} 44 {x - 3.5} 49M{x + 3.5} 39L{x + 7.5} 44 {x + 3.5} 49"))); return; }
        Ground(dc, on, w, h, false); switch (page)
        {
            case "Notch": Notches(dc, w); return; case "Desktop": Screens(dc, w); return; case "Home and widgets": Spread(dc, w, h); return; case "Devices": Heard(dc, w, h, on); return;
            case "Motion": double t = play < 0 ? 0 : play, open = t is > .55 and < 1 ? M.Ease(M.Clamp((t - .55) / .1)) * (1 - M.Ease(M.Clamp((t - .88) / .1))) : 0; Hang(dc, w / 2, 0, M.Mix(150, 300, open), M.Mix(30, 74, open), 14 + 8 * open); if (open > .5) { dc.PushOpacity((open - .5) * 2); Words(dc, Lang.S("Home"), w / 2, 28, 14, weight: 600, middle: true); dc.Pop(); } Dock(dc, w, h, on, 1); return;
            default: Dock(dc, w, h, on, page == "Pinned apps" ? .86 : 1); return;
        }
    }
    void Dock(DrawingContext dc, double w, double h, int on, double zoom)
    {
        var s = Store.Now; var pins = Pins.Take(page == "Pinned apps" ? 12 : 6).ToArray(); int n = Math.Max(1, pins.Length); double u = Math.Min(44 * s.Size * zoom, (w - 60) / (n * 1.5)), gap = u * .26, high = u * 1.44, foot = h - 14 - s.Gap * 1.2; double wave = page == "Motion" && play is >= 0 and < .42 ? play / .42 : -1, lens = wave >= 0 ? Math.Min(1, Math.Min(wave, 1 - wave) * 6) : page == "Glass" ? 0 : near; double span0 = n * u + (n - 1) * gap;
        double focus = wave >= 0 ? w / 2 - span0 / 2 + span0 * wave : page == "Dock" && near == 0 || double.IsNaN(at) ? w / 2 : at; if (page == "Dock" && near == 0) lens = 1; double[] big = [.. Enumerable.Range(0, n).Select(i => { double d = (w / 2 - span0 / 2 + i * (u + gap) + u / 2 - focus) / (u + gap); return 1 + s.Magnification * lens * Math.Exp(-d * d / 1.7); })]; double span = big.Sum() * u + (n - 1) * gap, left = w / 2 - span / 2, pad = u * .3, x0 = left - pad, x1 = left + span + pad, top = foot - high, r = high * s.Corner;
        double lift = s.Contour ? Math.Min(15, s.Magnification * 14) * lens : 0; var shape = new StreamGeometry(); using (var g = shape.Open())
        {
            g.BeginFigure(new(x0 + r, top), true, true); if (lift > .5) { double a = M.Clamp(focus, x0 + r + 70, Math.Max(x0 + r + 70, x1 - r - 70)), k = Math.Min(u * 2.6, Math.Min(a - x0 - r, x1 - r - a)); if (k > 20) { g.LineTo(new(a - k, top), true, true); g.BezierTo(new(a - k * .5, top), new(a - k * .45, top - lift), new(a, top - lift), true, true); g.BezierTo(new(a + k * .45, top - lift), new(a + k * .5, top), new(a + k, top), true, true); } }
            g.LineTo(new(x1 - r, top), true, true); void Turn(double x, double y) => g.ArcTo(new(x, y), new(r, r), 0, false, SweepDirection.Clockwise, true, true); Turn(x1, top + r); g.LineTo(new(x1, foot - r), true, true); Turn(x1 - r, foot); g.LineTo(new(x0 + r, foot), true, true); Turn(x0, foot - r); g.LineTo(new(x0, top + r), true, true); Turn(x0 + r, top);
        }
        shape.Freeze(); Glass(dc, shape, new(x0, top - 20, x1 - x0, high + 20), on, w, h); double x = left, rest = foot - (high - u) / 2; for (int i = 0; i < n; i++)
        {
            double z = u * big[i], hop = page == "Motion" && s.Bounce && i == n / 2 && play is > .4 and < .56 ? Math.Sin((play - .4) / .16 * Math.PI) * u * .45 : 0; var at = new Rect(x, rest - z - hop, z, z); if (icons.TryGetValue(pins[i].Target, out var p)) dc.DrawImage(p, at); else dc.DrawRoundedRectangle(Ui.B("#ffffff24"), null, at, z * .24, z * .24); if (s.Indicators && i % 3 != 2) dc.DrawEllipse(Ui.B("#f6f5f0"), null, new(x + z / 2, foot - (high - u) / 4), 1.5, 1.5); x += z + gap;
        }
    }
    static void Hang(DrawingContext dc, double x, double y, double w, double h, double r)
    {
        var g = new StreamGeometry(); double a = x - w / 2, b = x + w / 2; if (y > 0) { dc.DrawRoundedRectangle(Ui.B(Token.Ink), new Pen(Ui.B("#ffffff24"), 1), new(a, y, w, h), Math.Min(r, h / 2), Math.Min(r, h / 2)); return; }
        using (var o = g.Open()) { o.BeginFigure(new(a - 8, 0), true, true); o.QuadraticBezierTo(new(a, 0), new(a, 8), true, true); o.LineTo(new(a, h - r), true, true); o.ArcTo(new(a + r, h), new(r, r), 0, false, SweepDirection.Counterclockwise, true, true); o.LineTo(new(b - r, h), true, true); o.ArcTo(new(b, h - r), new(r, r), 0, false, SweepDirection.Counterclockwise, true, true); o.LineTo(new(b, 8), true, true); o.QuadraticBezierTo(new(b, 0), new(b + 8, 0), true, true); } g.Freeze(); dc.DrawGeometry(Ui.B(Token.Ink), null, g);
    }
    static void Notches(DrawingContext dc, double w)
    {
        var mode = Store.Now.NotchMode; double y = mode == NotchMode.Island ? 9 : 0; string[] says = ["At rest", "While music plays", "Opened"]; double each = (w - 126) / 3; for (int i = 0; i < 3; i++)
        {
            double x = 10 + each * (i + .5), wide = Math.Min(each - 28, i == 0 ? 96 : i == 1 ? 190 : 230), high = i == 0 ? 22 : i == 1 ? 34 : 106; if (mode == NotchMode.Adaptive) y = i == 1 ? 9 : 0; if (mode == NotchMode.Invisible && i < 2) { dc.DrawRoundedRectangle(null, new Pen(Ui.B("#ffffff66"), 1) { DashStyle = DashStyles.Dash }, new(x - wide / 2, 4, wide, high), 11, 11); } else Hang(dc, x, y, wide, high, i == 0 ? 10 : i == 1 ? 15 : 22);
            if (i == 1 && mode != NotchMode.Invisible) { var art = Media.Shown?.Art; var box = new Rect(x - wide / 2 + 9, y + 7, 20, 20); if (art != null) { dc.PushClip(new RectangleGeometry(box, 5, 5)); dc.DrawImage(art, box); dc.Pop(); } else dc.DrawRoundedRectangle(Ui.B("#4a4a55"), null, box, 5, 5); for (int j = 0; j < 6; j++) { double t = 4 + (j * 7 + 3) % 10; dc.DrawRoundedRectangle(Ui.B("#ffd08a"), null, new(x + wide / 2 - 33 + j * 4, y + 17 - t / 2, 2.2, t), 1.1, 1.1); } }
            if (i == 2) { dc.DrawRoundedRectangle(Ui.B("#ffffff1c"), null, new(x - wide / 2 + 14, y + 18, 42, 42), 8, 8); dc.DrawRoundedRectangle(Ui.B("#f6f5f0c0"), null, new(x - wide / 2 + 66, y + 24, wide * .36, 6), 3, 3); dc.DrawRoundedRectangle(Ui.B("#ffffff50"), null, new(x - wide / 2 + 66, y + 38, wide * .24, 5), 2.5, 2.5); for (int j = 0; j < 3; j++) dc.DrawRoundedRectangle(Ui.B("#ffffff14"), null, new(x - wide / 2 + 14 + j * (wide - 28) / 3, y + 72, (wide - 28) / 3 - 6, 22), 6, 6); }
            dc.DrawRoundedRectangle(Ui.B("#111518cc"), null, new(x - 60, 160, 120, 24), 12, 12); Words(dc, Lang.S(says[i]), x, 163.5, 12, "#caced3", 500, true, 116);
        }
    }
    /// <summary>A small screen: your wallpaper, and the bar and the dock as they stand there.</summary>
    static Rect Screen(DrawingContext dc, double x, double y, double w, double h) { var r = new Rect(x, y, w, h); dc.PushClip(new RectangleGeometry(r, 8, 8)); dc.PushTransform(new TranslateTransform(x, y)); Ground(dc, 0, w, h, false); dc.Pop(); dc.Pop(); dc.DrawRoundedRectangle(null, new Pen(Ui.B("#ffffff40"), 1), r, 8, 8); return r; }
    static void Screens(DrawingContext dc, double w)
    {
        var s = Store.Now; double high = 150, wide = Math.Min(high * 16 / 9, (w - 60) / 2), gap = Math.Min(40, w - 2 * wide - 20), x = (w - 2 * wide - gap) / 2; bool bar0 = s.RailEdge != Edge.Auto, dock0 = s.DockEdge != Edge.Auto;
        for (int i = 0; i < 2; i++)
        {
            var r = Screen(dc, x + i * (wide + gap), 14, wide, high); bool bar = i == 0 ? bar0 : s.RailEdge is Edge.Keep or Edge.Float, dock = i == 0 ? dock0 : s.DockEdge is Edge.Keep or Edge.Float; double top = r.Y + (i == 1 && s.RailEdge == Edge.Keep ? 8 : 0), bottom = r.Bottom - (i == 1 && s.DockEdge == Edge.Keep ? 24 : 0);
            if (i == 1) { dc.DrawRoundedRectangle(Ui.B("#eceef0"), null, new(r.X + 1, top, wide - 2, bottom - top - 1), 3, 3); dc.DrawRectangle(Ui.B("#d5d9dd"), null, new(r.X + 1, top + 3, wide - 2, 9)); for (int j = 0; j < 5; j++) dc.DrawRectangle(Ui.B("#c3c7cc"), null, new(r.X + 18, top + 26 + j * 13, wide * (.45 + j * 7 % 4 * .1), 4)); } dc.PushClip(new RectangleGeometry(r, 8, 8)); if (bar) dc.DrawRectangle(Ui.B("#111518ee"), null, new(r.X, r.Y, wide, 8)); dc.Pop();
            double m = r.X + wide / 2; if (dock) { dc.DrawRoundedRectangle(Ui.B("#111518e6"), new Pen(Ui.B("#ffffff40"), .8), new(m - 48, r.Bottom - 21, 96, 16), 5, 5); for (int j = 0; j < 6; j++) dc.DrawRoundedRectangle(Ui.B(j == 2 ? "#ffd08a" : "#dfe3e8"), null, new(m - 40 + j * 14, r.Bottom - 17.5, 9, 9), 2.5, 2.5); } else if (s.DockEdge == Edge.Hybrid) dc.DrawRoundedRectangle(Ui.B("#ffd08a"), null, new(m - 16, r.Bottom - 5, 32, 2.4), 1.2, 1.2);
            Words(dc, Lang.S(i == 0 ? "On the desktop" : "With a maximized window"), m, 174, 12, "#caced3", 500, true, wide);
        }
    }
    static void Spread(DrawingContext dc, double w, double h)
    {
        var s = Native.Screens()[0]; double high = 176, wide = high * s.Bounds.W / s.Bounds.H, k = high / (s.Bounds.H / s.Scale); if (wide > w - 24) { k *= (w - 24) / wide; wide = w - 24; high = wide * s.Bounds.H / s.Bounds.W; } var r = Screen(dc, (w - wide) / 2, (h - high) / 2, wide, high); dc.PushClip(new RectangleGeometry(r, 8, 8)); var a = s.Work; double X(double px) => r.X + (px - s.Bounds.L) / s.Scale * k; double Y(double px) => r.Y + (px - s.Bounds.T) / s.Scale * k; dc.DrawRectangle(Ui.B("#111518ee"), null, new(r.X, r.Y, wide, 5)); Hang(dc, r.X + wide / 2, 0.01 + r.Y, 40, 6, 3);
        foreach (var f in Store.Now.WidgetsOut) { double W = Widget.Wide(f.Id, f.Wide), H = Leaf.Tall; var b = new Rect(X(a.L + f.X * Math.Max(0, a.W - W * s.Scale)), Y(a.T + f.Y * Math.Max(0, a.H - H * s.Scale)), W * k, H * k); dc.DrawRoundedRectangle(Ui.B("#111518ee"), new Pen(Ui.B("#ffffff4d"), .8), b, Store.Now.WidgetRound * k, Store.Now.WidgetRound * k); double z = Math.Min(b.Width, b.Height) * .42; dc.PushTransform(new MatrixTransform(z / 24, 0, 0, z / 24, b.X + b.Width / 2 - z / 2, b.Y + b.Height / 2 - z / 2)); dc.DrawGeometry(null, Leaf.P("#f6f5f0", 1.9), Ui.Outline(Boards.Glyphs[f.Id])); dc.Pop(); }
        double m = r.X + wide / 2; dc.DrawRoundedRectangle(Ui.B("#111518e6"), new Pen(Ui.B("#ffffff40"), .8), new(m - 50, r.Bottom - 17, 100, 13), 4, 4); dc.Pop();
        if (Store.Now.WidgetsOut.Length == 0) { dc.DrawRoundedRectangle(Ui.B("#111518e6"), null, new(m - 130, r.Y + high / 2 - 17, 260, 34), 12, 12); Words(dc, Lang.S("Drag a widget out of the notch"), m, r.Y + high / 2 - 9, 13, weight: 550, middle: true, most: 250); }
    }
    static void Heard(DrawingContext dc, double w, double h, int on)
    {
        var box = new Rect(w / 2 - 190, 34, 380, 136); var shape = new RectangleGeometry(box, 22, 22); shape.Freeze(); dc.DrawGeometry(Ui.B("#111518f2"), new Pen(Ui.B("#ffffff33"), 1), shape); var d = Devices.Now; dc.PushTransform(new TranslateTransform(box.X + 24, box.Y + 27));
        if (d != null && Devices.Drawn(Devices.ModelOf(d)) is { } set) dc.DrawImage(Stage.Still(set), new(12, -4, 90, 90)); else Faces.Shape(dc, d == null ? "" : DevicesPanel.Glyph(d.Kind), d?.Kind ?? ""); dc.Pop();
        Words(dc, d == null ? Lang.S("No output selected") : DevicesPanel.Called(d), box.X + 156, box.Y + 40, 16, weight: 600, most: 204); if (d != null) Words(dc, Lang.S("Current output") + (Devices.BatteryOf(d) is { } b ? $"  ·  {b}%" : ""), box.X + 156, box.Y + 66, 12.5, "#caced3", most: 204);
    }
}
