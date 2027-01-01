using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes; using Path = System.IO.Path;
using Path_ = System.Windows.Shapes.Path;
namespace Breakwater;

/// <summary>The disc and the reels turn on one clock each, wherever they are shown. Paused means held where they are; with nobody looking the clocks stand still.</summary>
static class Spin
{
    public static readonly RotateTransform Disc = new(), Reel = new(); static readonly AnimationClock disc = Start(Disc, 6000), reel = Start(Reel, 2000); static int seen; static bool wired;
    static AnimationClock Start(RotateTransform t, int ms) { var a = new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(ms)) { RepeatBehavior = RepeatBehavior.Forever }; Timeline.SetDesiredFrameRate(a, 30); var c = a.CreateClock(); t.ApplyAnimationClock(RotateTransform.AngleProperty, c); c.Controller.Pause(); return c; }
    public static bool Turning { get; private set; }
    static void Check() { bool on = seen > 0 && Media.Now?.Playing == true && !Comfort.Still && !Comfort.Saver; if (on == Turning) return; Turning = on; foreach (var c in new[] { disc, reel }) if (on) c.Controller.Resume(); else c.Controller.Pause(); }
    /// <summary>Counts the element as someone looking for as long as it is on screen.</summary>
    public static T On<T>(T e) where T : FrameworkElement { if (!wired) { wired = true; Media.Changed += Check; Comfort.Changed += Check; } bool on = false; void See(bool v) { if (v == on) return; on = v; seen += v ? 1 : -1; Check(); } e.IsVisibleChanged += (_, _) => See(e.IsVisible); e.Unloaded += (_, _) => See(false); e.Loaded += (_, _) => See(e.IsVisible); return e; }
}

/// <summary>What Windows measures about this PC, read only while something shows it. What cannot be measured stays null.</summary>
static class Meters
{
    public record Sample(double Cpu, double Memory, double? Gpu, DateTime At); public static Sample? Now { get; private set; } public static event Action? Changed;
    /// <summary>The last minute, as it was measured. Nothing is filled in where nobody was looking.</summary>
    public static readonly Queue<Sample> Past = []; public static void Keep(Sample s) { Now = s; Past.Enqueue(s); while (Past.Count > 60 || s.At - Past.Peek().At > TimeSpan.FromSeconds(61)) Past.Dequeue(); }
    static readonly Worker work = new("meters"); static (long idle, long all) was; static nint query, gpu; static bool tried; static long asked;
    [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [StructLayout(LayoutKind.Sequential)] struct Memory_ { public int Size; public uint Load; public ulong Total, Free, A, B, C, D, E; } [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Memory_ m);
    [DllImport("pdh", CharSet = CharSet.Unicode)] static extern int PdhOpenQueryW(string? source, nint user, out nint q); [DllImport("pdh", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounterW(nint q, string path, nint user, out nint c); [DllImport("pdh")] static extern int PdhCollectQueryData(nint q);
    [DllImport("pdh", CharSet = CharSet.Unicode)] static extern int PdhGetFormattedCounterArrayW(nint c, uint format, ref int size, out int n, nint items); [StructLayout(LayoutKind.Sequential)] struct Item { public nint Name; public int Status; public double Value; }
    /// <summary>At most once a second.</summary>
    public static void Look() { if (Environment.TickCount64 - asked < 900) return; asked = Environment.TickCount64; work.Post(() => { if (Read() is { } s) App.Ui.BeginInvoke(() => { Keep(s); Changed?.Invoke(); }); }); }
    static Sample? Read()
    {
        if (!GetSystemTimes(out var i, out var k, out var u)) return null; long all = k + u; var (wi, wa) = was; was = (i, all); var m = new Memory_ { Size = Marshal.SizeOf<Memory_>() }; GlobalMemoryStatusEx(ref m); var g = Gpu(); return wa == 0 || all <= wa ? null : new(M.Clamp(1 - (i - wi) / (double)(all - wa)) * 100, m.Load, g, DateTime.Now);
    }
    /// <summary>The busiest 3D engine use of all programs together, as Task Manager counts it.</summary>
    static double? Gpu()
    {
        if (!tried) { tried = true; if (PdhOpenQueryW(null, 0, out query) != 0 || PdhAddEnglishCounterW(query, @"\GPU Engine(*engtype_3D)\Utilization Percentage", 0, out gpu) != 0) gpu = 0; } if (gpu == 0 || PdhCollectQueryData(query) != 0) return null;
        int size = 0; PdhGetFormattedCounterArrayW(gpu, 0x200, ref size, out _, 0); if (size == 0) return null; var p = Marshal.AllocHGlobal(size); try { if (PdhGetFormattedCounterArrayW(gpu, 0x200, ref size, out var n, p) != 0) return null; double sum = 0; for (int j = 0; j < n; j++) { var x = Marshal.PtrToStructure<Item>(p + j * Marshal.SizeOf<Item>()); if (x.Status is 0 or 1) sum += x.Value; } return Math.Clamp(sum, 0, 100); } finally { Marshal.FreeHGlobal(p); }
    }
}

/// <summary>The fifteen widgets. Home, the gallery and the desktop show the same ones, from the same live values.</summary>
static class Tiles
{
    public static readonly string[] Opens = ["music", "weather", "prayer", "planner", "timer", "game", "today", "note", "audio", "standby", "photos", "audio", "clocks", "clocks", "commands"]; static readonly int[] hush = [0, 3, 6, 7, 10];
    public static readonly Brush Mint = Ui.B("#ffd08a"), Warm = Ui.B("#ffbe93"), Soft = Ui.B("#b6b6be"), Box = Ui.B("#ffffff0c"), Edge = Ui.B("#ffffff14");
    public static string Time(TimeSpan t) => ControlPanel.Clock(TimeSpan.FromSeconds(Math.Ceiling(t.TotalSeconds)));
    public static (string name, int days) Days() { var today = DateOnly.FromDateTime(DateTime.Today); var d = Store.Now.WidgetDay is { } x && x.At >= today ? x : new Day(Lang.S("New Year"), new(today.Year + 1, 1, 1)); return (d.Name, d.At.DayNumber - today.DayNumber); }
    /// <summary>The two lines of a widget. Nothing here is made up: an empty source says it is empty.</summary>
    public static (string big, string small) Say(int id)
    {
        if (Scenes.Private && hush.Contains(id)) return (Lang.S("Hidden"), Lang.S("Presenting"));
        switch (id)
        {
            case 1: return Weather.Now is { } w ? (Weather.Degrees(w.Degrees), Lang.S(w.Sky)) : (Store.Saved.City == null ? Lang.S("Choose a city") : "–", Lang.S(Store.Saved.City == null ? "Off until you do" : Weather.Failed ? "No answer yet" : "Asking…"));
            case 2: return Prayer.Next(DateTimeOffset.Now) is { } p ? (p.Name, p.At.ToString("t")) : (Lang.S(Store.Saved.Zone == null ? "Choose a zone" : "Unavailable"), Lang.S(Store.Saved.Zone == null ? "Off until you do" : "No times for today"));
            case 3: return Planner.Next(DateTimeOffset.Now) is { } e ? (e.Title, e.When) : (Lang.S("Nothing planned"), Lang.S("Today"));
            case 4: return (Time(Focus.Left), Lang.S(Focus.On && Focus.Paused ? "Paused" : Focus.Kinds[Focus.Kind]));
            case 5: return Meters.Now is { } m ? ($"{m.Cpu:0}% CPU", $"{Lang.S("Memory")} {m.Memory:0}%" + (m.Gpu is { } g ? $" · GPU {g:0}%" : "")) : ("–", Lang.S("Measuring…"));
            case 6: { int n = Desk.Now.Tasks.Count(t => !t.Done); return (n == 0 ? Lang.S("All done") : $"{n} {Lang.S("open")}", Lang.S("View tasks")); }
            case 7: { var s = Desk.Now.Note.Trim(); return (s == "" ? Lang.S("Empty") : s.Split('\n')[0], Lang.S("Quick note")); }
            case 8: return Devices.Now is { } d ? (DevicesPanel.Called(d), Devices.BatteryOf(d) is { } b ? $"{b}%" : Lang.S("Current output")) : (Lang.S("No output"), Lang.S("Audio devices"));
            case 9: return (DateTime.Now.ToString("t"), DateTime.Now.ToString("ddd d MMM", Lang.Culture));
            case 10: return ("", Store.Now.WidgetPhoto is { } f ? System.IO.Path.GetFileNameWithoutExtension(f) : Lang.S("Choose a photo"));
            case 11: return Audio.Output.Ok ? (Audio.Output.Muted ? Lang.S("Muted") : $"{Audio.Output.Value * 100:0}%", Scenes.Private ? Lang.S("Audio devices") : Audio.Output.Name) : ("–", Audio.Output.Reason!);
            case 12: { var (n, left) = Days(); return (left == 0 ? Lang.S("Today") : $"{left} {Lang.S(left == 1 ? "day" : "days")}", $"{Lang.S("Until")} {n}"); }
            case 13: { var z = Store.Now.WidgetClocks.FirstOrDefault() ?? "Europe/London"; return (City(z), At(z).ToString("t")); }
            default: return (Lang.S("Quick run"), Lang.S("Open commands"));
        }
    }
    public static string City(string zone) => zone.Split('/')[^1].Replace('_', ' ');
    public static DateTimeOffset At(string zone) => TimeZoneInfo.ConvertTime(DateTimeOffset.Now, TimeZoneInfo.FindSystemTimeZoneById(zone));
    /// <summary>Asks the sources of a widget to be fresh, at the pace each of them allows.</summary>
    public static void Look(int id) { if (id == 1) Weather.Look(); else if (id == 2) Prayer.Look(); else if (id == 5) Meters.Look(); }
    /// <summary>What makes a widget a different picture rather than a new value in the same one.</summary>
    public static string Key(int id) => Scenes.Private + id switch { 0 => $"{Media.Now?.Title}|{Media.Now?.Artist}|{Media.Now?.Playing}|{Media.Now?.Art?.GetHashCode()}", 1 => $"{Weather.Now?.At}{Store.Now.City}", 10 => Store.Now.WidgetPhoto ?? "", 4 => $"{Focus.On}{Focus.Paused}", _ => "" };

    // ------------------------------------------------------------ paint
    static Color Mix(Color a, Color b, double t) => Color.FromRgb((byte)M.Mix(a.R, b.R, t), (byte)M.Mix(a.G, b.G, t), (byte)M.Mix(a.B, b.B, t)); static Color A(Color c, double a) => Color.FromArgb((byte)(255 * a), c.R, c.G, c.B);
    static LinearGradientBrush Line(double angle, params (string css, double at)[] stops) { double r = (angle - 90) * Math.PI / 180, x = Math.Cos(r) / 2, y = Math.Sin(r) / 2; var b = new LinearGradientBrush { StartPoint = new(.5 - x, .5 - y), EndPoint = new(.5 + x, .5 + y) }; foreach (var (c, at) in stops) b.GradientStops.Add(new(Finish.Css(c), at)); return b; }
    /// <summary>Layers of paint on one rounded shape. The last one lies on top.</summary>
    static Grid Layers(double round, params Brush[] paint) { var g = new Grid(); foreach (var p in paint) g.Children.Add(new Border { CornerRadius = new(round), Background = p }); g.Children.Add(new Border { CornerRadius = new(round), BorderBrush = Ui.B("#ffffff12"), BorderThickness = new(1) }); return g; }
    static RadialGradientBrush Glow(Color c, double x, double y, double rx, double ry, double end = 1) => new(c, A(c, 0)) { Center = new(x, y), GradientOrigin = new(x, y), RadiusX = rx, RadiusY = ry, GradientStops = { [1] = { Offset = end } } };
    /// <summary>The cards of Home are lit from one place, the upper right.</summary>
    public static LinearGradientBrush Rise(params string[] c) => new(new GradientStopCollection { new(Finish.Css(c[0]), 0), new(Finish.Css(c[1]), .38), new(Finish.Css(c[2]), .72), new(Finish.Css(c[3]), 1) }, new Point(0, 1), new Point(1, 0));
    public static Brush Above => Glow(Finish.Css("#dae7ff12"), .88, .06, .68, .95); public static Brush Dusk => Rise("#211d2d", "#30253b", "#403146", "#514155"); public static Brush Ember => Glow(Finish.Css("#ffaa7042"), .92, 1, .6, .95); public static LinearGradientBrush Calm => Rise("#15181b", "#1a1e21", "#20252a", "#2b3137");
    public static Grid SongPaint(Track? t, double round) { if (t == null) return Layers(round, Rise("#171b29", "#222a3c", "#2c354b", "#3b4863"), Above); var tone = t?.Tone ?? Finish.Css("#4a4a55"); var lit = t?.Lit ?? Finish.Css("#6a6a78"); return Layers(round, new LinearGradientBrush(new GradientStopCollection { new(Mix(Finish.Css("#191517"), tone, .62), 0), new(Mix(Finish.Css("#111015"), lit, .16), .66), new(Finish.Css("#201b1d"), 1) }, new Point(0, .1), new Point(1, .9)), Glow(A(lit, .33), .2, .18, .6, .8, .9)); }
    static readonly string[][] skies = [["#262854", "#ac718d", "#ffbc81", "#52305d", "#ffedba"], ["#2f6fb0", "#7fb4dc", "#d5e9f2", "#6b8fa8", "#fff6d8"], ["#10182f", "#182449", "#384b80", "#1a1c40", "#e5ecff"]];
    /// <summary>Hills under the light there is outside: dawn and dusk, day, or night.</summary>
    public static Brush Scape()
    {
        int h = DateTime.Now.Hour, s = Weather.Now is { Day: false } && h is < 6 or > 19 || Weather.Now == null && h is < 6 or > 20 ? 2 : h is < 8 or > 16 ? 0 : 1; var c = skies[s]; var g = new DrawingGroup { ClipGeometry = new RectangleGeometry(new(0, 0, 240, 150)) }; void P(string css, string d) => g.Children.Add(new GeometryDrawing(Ui.B(css), null, Geometry.Parse(d))); void O(Brush b, double r) => g.Children.Add(new GeometryDrawing(b, null, new EllipseGeometry(new(176, s == 2 ? 55 : 83), r, r)));
        g.Children.Add(new GeometryDrawing(new LinearGradientBrush(new GradientStopCollection { new(Finish.Css(c[0]), 0), new(Finish.Css(c[1]), .5), new(Finish.Css(c[2]), .72), new(Finish.Css(c[3]), 1) }, 90), null, new RectangleGeometry(new(0, 0, 240, 150)))); O(new RadialGradientBrush(new GradientStopCollection { new(Finish.Css(s == 2 ? "#d9defa66" : "#fff5c5"), 0), new(Finish.Css(s == 2 ? "#aab4f022" : s == 0 ? "#ffc486" : "#fff0c0aa"), .36), new(Finish.Css("#ff948000"), 1) }), s == 2 ? 60 : 86); O(Ui.B(c[4]), s == 2 ? 12 : 18);
        string[] hills = s == 1 ? ["#7a93a8", "#557088", "#38546c", "#22384c"] : ["#835672", "#493963", "#1d203e", "#121627"]; if (s == 2) hills = ["#343760", "#262a50", "#171a36", "#0d1024"];
        P(hills[0], "M0 91 43 75 64 88 81 83 90 89 127 76 159 93 180 87 191 92 242 63V150H0Z"); P(hills[1], "M0 78 55 90 92 103 114 94 132 96 161 104 164 109 215 88 240 84V150H0Z"); P(hills[2], "M0 90 17 86 43 94 60 97 93 106 115 107 156 119 191 106 205 107 240 94V150H0Z"); P(hills[3], "M0 104 63 111 112 127 180 124 240 107V150H0Z"); return new DrawingBrush(g) { Stretch = Stretch.UniformToFill };
    }
    public static Grid Paint(int id, double round, bool bare)
    {
        if (id == 0) return bare ? new() : SongPaint(Media.Now, round); if (id == 1) return Layers(round, Scape(), Line(15, ("#0b112a72", 0), ("#0b112a00", .8)), Above); if (id == 10 && Photo() is { } p) return Layers(round, new ImageBrush(p) { Stretch = Stretch.UniformToFill }, Line(180, ("#00000000", .5), ("#000000a0", 1))); if (bare) return new(); if (id == 10) return Layers(round, Scape());
        return id == 2 ? Layers(round, Dusk, Ember, Above) : id == 4 ? Layers(round, Calm, Above) : Layers(round, Box);
    }
    static (string key, BitmapSource? pic)? photo;
    public static BitmapSource? Photo()
    {
        if (Scenes.Private || Store.Now.WidgetPhoto is not { } f) return null; if (photo is { } k && k.key == f) return k.pic; BitmapSource? b = null;
        try { if (!Shelf.Remote(f) && File.Exists(f)) { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 640; i.UriSource = new(f); i.EndInit(); i.Freeze(); b = i; } } catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or COMException) { Log.Error("photo", e); } photo = (f, b); return b;
    }
    public static FrameworkElement Crescent() => new Viewbox { Width = 66, Height = 58, IsHitTestVisible = false, Child = new Canvas { Width = 66, Height = 58, Children = { new Path_ { Fill = Ui.B("#ffdba4"), Data = Geometry.Parse("M13 13A21.5 21.5 0 1 0 47 38 21.5 21.5 0 0 1 13 13Z") }, new Path_ { Stroke = Ui.B("#ffe4ae"), StrokeThickness = 1.3, StrokeLineJoin = PenLineJoin.Round, Data = Geometry.Parse("M54 3 56 9 62 11 56 13 54 19 52 13 46 11 52 9Z") } } } };

    // ------------------------------------------------------------ the record
    public static FrameworkElement Disc(double size, Track? t, bool rests = false)
    {
        var rings = new RadialGradientBrush { RadiusX = .022, RadiusY = .022, SpreadMethod = GradientSpreadMethod.Repeat, GradientStops = { new(Colors.Transparent, 0), new(Colors.Transparent, .4), new(Finish.Css("#ffffff20"), .5), new(Colors.Transparent, .8) } }; Ellipse E(double d, Brush b) => new() { Width = d, Height = d, Fill = b, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        // Two lights across the grooves turn with the label.
        var shine = new Path_ { Fill = Ui.B("#ffffff1a"), Data = Geometry.Parse("M50 50 72 5A50 50 0 0 1 92 24ZM50 50 28 95A50 50 0 0 1 8 76Z"), Stretch = Stretch.None }; var light = new Canvas { Width = 100, Height = 100, Children = { shine }, Clip = new EllipseGeometry(new(50, 50), 48, 48) }; var turning = new Grid { RenderTransformOrigin = new(.5, .5), RenderTransform = rests ? Transform.Identity : Spin.Disc, Children = { new Viewbox { Width = size, Height = size, Child = light }, E(size * .39, t?.Art is { } a ? new ImageBrush(a) { Stretch = Stretch.UniformToFill } : Ui.B("#5b5350")), E(size * .04, Ui.B("#16161a")) } };
        var all = new Grid { Width = size, Height = size, IsHitTestVisible = false, Children = { E(size, Line(140, ("#1b1819", 0), ("#4a4544", .2), ("#121114", .36), ("#070708", .6), ("#3f3937", .8), ("#121114", 1))), E(size * .97, rings), turning } }; return rests ? all : Spin.On(all);
    }
    public static FrameworkElement Tape(Track t)
    {
        Ellipse Reel() { var hub = new Ellipse { Width = 28, Height = 28, Stroke = Ui.B("#dfd9ca"), StrokeThickness = 3, Fill = Ui.B("#2d2522") }; return hub; } FrameworkElement Wheel() => new Grid { Width = 28, Height = 28, RenderTransformOrigin = new(.5, .5), RenderTransform = Spin.Reel, Children = { Reel(), new Path_ { Stroke = Ui.B("#eedfcd"), StrokeThickness = 3.4, Data = Geometry.Parse("M14 4V24M5.3 9 22.7 19M5.3 19 22.7 9") }, new Ellipse { Width = 8, Height = 8, Fill = Ui.B("#2d2522") } } };
        var window = new Border { Width = 132, Height = 42, CornerRadius = new(21), Background = Ui.B("#191516"), BorderBrush = Ui.B("#432e29"), BorderThickness = new(2), Padding = new(6, 5, 6, 5), Child = Ui.Sides(Wheel(), Wheel()) }; ((FrameworkElement)((DockPanel)window.Child).Children[1]).HorizontalAlignment = HorizontalAlignment.Left;
        var name = new TextBlock { Text = " A   " + t.Title.ToUpperInvariant(), FontFamily = new("Cascadia Mono, Consolas"), FontWeight = FontWeights.Bold, FontSize = 12, Foreground = Ui.B("#29120e"), TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(6, 6, 6, 5) };
        var label = new Border { Height = 91, CornerRadius = new(6), Background = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1), GradientStops = { new(Finish.Css("#ffe7bf"), 0), new(Finish.Css("#ffe7bf"), .35), new(t.Lit, .351), new(t.Lit, .53), new(t.Tone, .531), new(t.Tone, .7), new(Finish.Css("#efa265"), .701) } }, VerticalAlignment = VerticalAlignment.Top, Child = Ui.Column(0, name, window) };
        return Spin.On(new Border { Width = 226, Height = 145, CornerRadius = new(12), BorderBrush = Ui.B("#4f4843"), BorderThickness = new(3), Padding = new(11), Background = Line(150, ("#3d3333", 0), ("#100e10", 1)), HorizontalAlignment = HorizontalAlignment.Center, Child = new Grid { Children = { label, new Path_ { Fill = Line(180, ("#524948", 0), ("#272221", 1)), Data = Geometry.Parse("M8 0H122L130 24H0Z"), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 0, 0, -6) } } } });
    }

    // ------------------------------------------------------------ building one
    public static Button Round(string icon, string name, Action go, double size = 33, string? back = null, double glyph = 17) { var b = Ui.Button(Ui.Icon(icon, glyph), name, go, back, size / 2, new(0)); b.Width = b.Height = size; b.ToolTip = null; return b; }
    /// <summary>The song's own line: time, position, length. A stream without an end shows none.</summary>
    public static (FrameworkElement view, Action tick, Func<bool> held) Seek()
    {
        bool held = false; var time = Ui.Text("", 11, 400, .72); var all = Ui.Text("", 11, 400, .72); time.Width = all.Width = 30; all.TextAlignment = TextAlignment.Right; var bar = Ui.Slider("Position in the song", 0, v => { held = true; time.Text = ControlPanel.Clock(TimeSpan.FromSeconds(v)); }); bar.Style = (Style)Application.Current.FindResource("Thin");
        void Commit() { if (!held) return; held = false; if (Media.Now is { } t) _ = Media.Seek(t.Start + TimeSpan.FromSeconds(bar.Value)); } bar.PreviewMouseLeftButtonUp += (_, _) => bar.Dispatcher.BeginInvoke(Commit); bar.KeyUp += (_, _) => Commit(); void Here_(double v) { held = false; double at = (Media.Now?.Start.TotalSeconds ?? 0) + v; Loop.Mark(at, at); } bar.PreviewMouseLeftButtonDown += (_, e) => { if (Keyboard.Modifiers != ModifierKeys.Shift) return; e.Handled = true; Here_(M.Clamp((e.GetPosition(bar).X - 5.5) / Math.Max(1, bar.ActualWidth - 11)) * bar.Maximum); }; bar.KeyDown += (_, e) => { if (e.Key != System.Windows.Input.Key.L) return; e.Handled = true; if (Loop.On) Loop.Clear(); else Here_(bar.Value); }; bar.ToolTip = Lang.S("Shift-click two places to repeat what is between them.");
        var ends = Round("close", "Stop repeating", Loop.Clear, 20, null, 10); void Looped() => ends.Visibility = Loop.On || Loop.Half ? Visibility.Visible : Visibility.Collapsed; Looped(); ends.Loaded += (_, _) => { Loop.Changed -= Looped; Loop.Changed += Looped; Looped(); }; ends.Unloaded += (_, _) => Loop.Changed -= Looped;
        DockPanel.SetDock(time, Dock.Left); DockPanel.SetDock(all, Dock.Right); DockPanel.SetDock(ends, Dock.Right); var row = new DockPanel { Children = { time, all, ends, new Grid { Children = { bar, Loop.Marks(bar) } } }, Tag = bar };
        void Tick() { if (Media.Now is not { } t) return; double len = (t.Length - t.Start).TotalSeconds; row.Visibility = len > 0 ? Visibility.Visible : Visibility.Hidden; bar.IsEnabled = t.CanSeek; if (held) return; bar.Maximum = Math.Max(1, len); bar.SmallChange = 5; bar.LargeChange = 15; bar.Show((t.Here - t.Start).TotalSeconds); time.Text = ControlPanel.Clock(t.Here - t.Start); all.Text = ControlPanel.Clock(t.Length - t.Start); } return (row, Tick, () => held);
    }
    public static StackPanel Keys(Track? t, double glyph, double size, double gap, string? middle = null)
    {
        Button B(string icon, string name, Action go, bool on, string? back = null) { var b = Round(icon, name, go, size, back, glyph); b.IsEnabled = on; return b; } var row = Ui.Row(gap, B("prev", "Previous track", () => _ = Media.Previous(), t?.CanPrevious == true), B(t?.Playing == true ? "pause" : "play", t?.Playing == true ? "Pause" : "Play", () => _ = Media.Toggle(), t?.CanToggle == true, middle), B("next", "Next track", () => _ = Media.Next(), t?.CanNext == true)); return row;
    }
    /// <summary>One widget. grip: the button that pulls it out, on Home. Tick brings its values up to date in place.</summary>
    public static (FrameworkElement view, Action tick, Border? art, Func<bool> held) Make(int id, double height, double round, bool bare, Action open, Button? grip)
    {
        Look(id); var pad = new Thickness(14); FrameworkElement inside; Action tick = () => { }; Border? art = null; Func<bool> held = () => false;
        if (id == 0 && Media.Now is { } t && !Scenes.Private)
        {
            double s = bare ? 78 : 88; art = new Border { Width = s, Height = s, CornerRadius = new(10), HorizontalAlignment = HorizontalAlignment.Left, Background = t.Art == null ? Ui.B("#2b2a30") : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }, Child = t.Art == null ? Ui.Icon("song", 30) : null }; var disc = Disc(s * .96, t); disc.HorizontalAlignment = HorizontalAlignment.Right; var sleeve = new Grid { Width = bare ? 102 : 116, Height = s, Children = { disc, art }, VerticalAlignment = VerticalAlignment.Center };
            var name = Ui.Data(t.Title, bare ? 17 : 19, 650); var who = Ui.Data(t.Artist, 12, 400, .74); var words = Ui.Column(2, name, who); words.VerticalAlignment = VerticalAlignment.Center; var top = grip == null ? (UIElement)words : Ui.Sides(words, grip); var keys = Keys(t, 20, 33, 5); keys.Margin = new(-6, 4, 0, 0); var right = Ui.Column(0, top, keys); right.VerticalAlignment = VerticalAlignment.Center; right.Margin = new(14, 0, 0, 0); DockPanel.SetDock(sleeve, Dock.Left);
            var (line, move, hold) = Seek(); DockPanel.SetDock(line, Dock.Bottom); line.Margin = new(0, 4, 0, -4); inside = new DockPanel { Children = { line, sleeve, right } }; tick = move; held = hold; pad = new(14, 11, 14, 11);
        }
        else
        {
            var (big, small) = id == 0 ? (Lang.S(Scenes.Private ? "Hidden" : "Ready to listen"), Lang.S(Scenes.Private ? "Presenting" : "Nothing is playing")) : Say(id); bool sky = id == 1 && Weather.Now != null; var head = Ui.Text(sky ? Store.Now.City!.Name.Split(',')[0] : Lang.S(id == 2 ? "Next prayer" : id == 4 ? "Focus" : Boards.Widgets[id]), sky ? 14 : 13, 600); if (id == 2) head.Foreground = Ui.B("#ffd2a7"); if (id == 4) head.Foreground = Mint; UIElement title = sky ? head : Ui.Row(9, Ui.Icon(Boards.Glyphs[id], 17, id == 2 ? Ui.B("#ffd2a7") : id == 4 ? Mint : null), head); var top = grip == null ? title : Ui.Sides(title, grip);
            var a = Ui.Data(big, sky ? 40 : 23, sky ? 450 : 640); a.TextTrimming = TextTrimming.CharacterEllipsis; a.TextWrapping = TextWrapping.NoWrap; var b = Ui.Data(small, 12, 400, sky ? 1 : .74); if (id == 4 || id == 9) System.Windows.Documents.Typography.SetNumeralAlignment(a, FontNumeralAlignment.Tabular); if (big == "") a.Visibility = Visibility.Collapsed; if (sky) { a.LineHeight = 40; a.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; }
            var range = sky && Weather.Now is { High: { } hi, Low: { } lo } ? Ui.Text($"{Weather.Degrees(hi)} / {Weather.Degrees(lo)}", 12) : null; UIElement foot = range == null ? b : Ui.Sides(b, range); DockPanel.SetDock((UIElement)top, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); a.VerticalAlignment = sky ? VerticalAlignment.Center : VerticalAlignment.Bottom; if (id == 2 && Prayer.Next(DateTimeOffset.Now) != null) a.MaxWidth = 170; a.HorizontalAlignment = HorizontalAlignment.Left; var body = new DockPanel { Children = { top, foot, a } }; inside = body;
            if (id == 2) { var moon = Crescent(); moon.HorizontalAlignment = HorizontalAlignment.Right; moon.VerticalAlignment = VerticalAlignment.Bottom; moon.Margin = new(0, 0, 28, 2); if (Store.Now.Zone == null) moon.Opacity = .25; if (bare) { moon.VerticalAlignment = VerticalAlignment.Top; moon.Margin = new(0); moon.LayoutTransform = new ScaleTransform(.72, .72); } inside = new Grid { Children = { moon, body } }; } if (id == 4 && bare) { var go = Round(Focus.On && !Focus.Paused ? "pause" : "play", Focus.On && !Focus.Paused ? "Pause the timer" : "Start the timer", Toggle, 36, "#ffffff16"); go.HorizontalAlignment = HorizontalAlignment.Right; go.VerticalAlignment = VerticalAlignment.Bottom; inside = new Grid { Children = { body, go } }; }
            if (id == 0 && !Scenes.Private)
            {
                var (does, Play) = Player(open); a.FontSize = 19;
                var go = Ui.Button(Ui.Row(5, Ui.Data(does, 12, 400, .8), Ui.Icon("pop", 12)), does, Play, null, 6, new(4, 1, 4, 1)); go.HorizontalAlignment = HorizontalAlignment.Left; go.Margin = new(-4, 2, 0, -2); body.Children.Remove(foot); DockPanel.SetDock(go, Dock.Bottom); body.Children.Insert(1, go);
                var note = Ui.Icon("song", 44, Ui.B("#b9cdef40")); note.HorizontalAlignment = HorizontalAlignment.Right; note.VerticalAlignment = VerticalAlignment.Center; note.Margin = new(0, 14, 4, 0); note.IsHitTestVisible = false; if (!bare) inside = new Grid { Children = { note, body } };
            }
            if (id > 0) tick = () => { Look(id); var (x, y) = Say(id); if (a.Text != x) a.Text = x; if (b.Text != y) b.Text = y; };
        }
        inside.Margin = pad; var face = Paint(id, round, bare); face.Tag = inside; face.Height = height; face.Children.Add(inside); var (n1, n2) = id == 0 ? (Media.Shown?.Title ?? "", "") : Say(id); face.Background = Brushes.Transparent; face.Cursor = Cursors.Hand; Point down = default; face.MouseLeftButtonDown += (_, e) => down = e.GetPosition(face); face.MouseLeftButtonUp += (_, e) => { if ((e.GetPosition(face) - down).Length < 7) { e.Handled = true; open(); } };
        // The whole tile takes a click; for the keyboard there is one plain button with its words.
        var key = Ui.Button(new Border(), $"{Lang.S(Boards.Widgets[id])}, {n1} {n2}".Trim(), open, null, round, new(0)); key.IsHitTestVisible = false; Ui.SetHover(key, Brushes.Transparent); face.Children.Insert(face.Children.Count - 1, key); return (face, tick, art, held);
    }
    /// <summary>What the empty player offers: the first music app that is installed, else a place to choose one.</summary>
    public static (string say, Action go) Player(Action choose, bool narrow = false)
    {
        var app = Players.Select(Catalog.Named).FirstOrDefault(x => x != null); if (app == null) return (Lang.S(narrow ? "Choose app" : "Choose music app"), choose);
        return (narrow && app.Name.Length > 9 ? Lang.S("Open player") : $"{Lang.S("Open")} {app.Name}", async () => { if (await Catalog.Launch(app.Target) is { } why) App.Fail($"{app.Name} did not open. {why}"); });
    }
    static readonly string[] Players = ["Spotify", "Apple Music", "YouTube Music", "TIDAL", "Deezer", "Media Player"];
    static long pressed;
    /// <summary>A press on the small timer starts and pauses it. Twice in a row adds five minutes.</summary>
    public static void Press() { long now = Environment.TickCount64; bool twice = now - pressed < Native.GetDoubleClickTime(); pressed = twice ? 0 : now; if (twice) Focus.More(5); else Toggle(); }
    internal static readonly Live Loud = new(() => Audio.Output, (t, v) => Audio.SetVolume(false, t, v), App.Notice); static long scrolled = -9999;
    /// <summary>The wheel over the song: as much as Windows' own volume keys for each step. True when it was at that end already.</summary>
    public static bool Louder(double steps) { var r = Audio.Output; if (!r.Ok) return false; bool end = steps > 0 ? Loud.Shown >= .999 : Loud.Shown <= .001; if (r.Muted && steps > 0) _ = Audio.SetMute(false, r.Target, false); scrolled = Environment.TickCount64; Loud.Set(M.Clamp(Loud.Shown + steps * .02)); return end; }
    /// <summary>The volume, for a moment after the wheel changed it.</summary>
    public static string? Loudness => Environment.TickCount64 - scrolled > 1200 ? null : Audio.Output.Muted ? Lang.S("Muted") : $"{Lang.S("Volume")} {Loud.Shown * 100:0}%";
    public static void Toggle() { if (!Focus.On) Focus.Start(kind: Focus.Kind); else Focus.Pause(!Focus.Paused); }
}
