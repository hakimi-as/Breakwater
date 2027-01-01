using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
namespace Breakwater;

/// <summary>Paints itself. Cheaper than a tree of shapes for what changes every second.</summary>
sealed class Ink(Action<DrawingContext> draw) : FrameworkElement { protected override void OnRender(DrawingContext dc) => draw(dc); }

/// <summary>What stands on one desktop widget. Tick brings its values up to date in place. Tap is a click on it, when that is not to open its page. Quiet is seen only while the pointer is on it.</summary>
sealed record Face(Action Tick, Func<bool>? Held = null, Action? Tap = null, UIElement? Quiet = null);

/// <summary>A sheet of 215 or 325 by 185 to set one widget on.</summary>
sealed class Leaf(bool wide, bool change, Widget host)
{
    public const double Tall = 185; public readonly bool Wide = wide, Change = change; public readonly Widget Host = host; public readonly double W = wide ? 325 : 215; public readonly Canvas C = new() { Width = wide ? 325 : 215, Height = Tall };
    public const string One = "#f6f5f0", Two = "#caced3", Three = "#b8bec4", Amber = "#ffd08a", Hair = "#ffffff24";
    static readonly FontFamily display = new("Segoe UI Variable Display, Segoe UI");
    public static Brush B(string css) => Comfort.HighContrast && css is One or Two or Three ? Brushes.White : Ui.B(css);
    static readonly Dictionary<(string, double), Pen> pens = [];
    public static Pen P(string css, double w) { if (!pens.TryGetValue((css, w), out var p)) { p = new(Ui.B(css), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); pens[(css, w)] = p; } return p; }
    public T Put<T>(T e, double x, double y, double w = double.NaN, double h = double.NaN) where T : FrameworkElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); if (!double.IsNaN(w)) e.Width = w; if (!double.IsNaN(h)) e.Height = h; C.Children.Add(e); return e; }
    /// <summary>The sizes that words have on every widget: small, plain, a name and a title. Above those stand the numbers, each as large as it is worth.</summary>
    public static double Type(double size) => size <= 12 ? 12 : size <= 13.5 ? 13 : size <= 15 ? 15 : size <= 18 ? 17 : size;
    /// <summary>Everything small starts 16 in. Large numbers stand a little further out, where the eye sees them in line.</summary>
    public static double Edge(double x, double size) => size <= 18 && x is > 13 and < 19 ? 16 : x;
    /// <summary>Words that start at x, or are set within w. Without w they have the room up to the right margin.</summary>
    public TextBlock Word(string s, double x, double y, double size, int weight = 400, string ink = One, double w = double.NaN, TextAlignment to = TextAlignment.Left)
    {
        (size, x) = (Type(size), Edge(x, size)); var t = Ui.Data(s, size, weight); t.Foreground = B(ink); t.TextAlignment = to; t.VerticalAlignment = VerticalAlignment.Top; if (size >= 27) t.FontFamily = display; Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); t.IsHitTestVisible = false; return Put(t, x, y, double.IsNaN(w) ? W - x - 16 : w);
    }
    public Ink Draw(Action<DrawingContext> d) => Put(new Ink(d) { IsHitTestVisible = false }, 0, 0, W, Tall);
    /// <summary>A round button with its middle at cx, cy.</summary>
    public Button Key(string icon, string name, Action go, double cx, double cy, double size = 32, string? back = null, double glyph = 17) => Put(Tiles.Round(icon, name, go, size, back, glyph), cx - size / 2, cy - size / 2);
    /// <summary>What an empty widget offers to do.</summary>
    public Button Do(string words, Action go, double x, double y, double w = double.NaN)
    {
        var t = Ui.Text(words, 13, 550); t.Foreground = B(Amber); var b = Ui.Button(t, words, go, null, 8, new(8, 5, 8, 5)); b.MinHeight = 28; if (double.IsNaN(w)) return Put(b, x - 8, y); b.HorizontalAlignment = HorizontalAlignment.Center; Put(new Grid { Children = { b } }, x, y, w); return b;
    }
    public void Go(string page) => App.Shell?.NotchOn(Host.Screen)?.Go(page);

    static readonly CubicEase ease = Ease(); static CubicEase Ease() { var e = new CubicEase { EasingMode = EasingMode.EaseOut }; e.Freeze(); return e; }
    public static void Move(UIElement e, DependencyProperty p, double from, double to, double ms, Action? then = null, double wait = 0)
    {
        if (Comfort.Still) { e.BeginAnimation(p, null); e.SetValue(p, to); then?.Invoke(); return; }
        var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease, BeginTime = TimeSpan.FromMilliseconds(wait) }; if (then != null) a.Completed += (_, _) => then(); e.BeginAnimation(p, a);
    }
    /// <summary>Calls step with 0 to 1 over a finite time, for what paints itself.</summary>
    public static void Run(double ms, Action<double> step, Action? then = null)
    {
        if (Comfort.Still) { step(1); then?.Invoke(); return; } double start = -1; Frame.Run(Step); bool Step(double dt, double now) { if (start < 0) start = now; double t = M.Clamp((now - start) * 1000 / ms); step(1 - Math.Pow(1 - t, 3)); if (t < 1) return true; then?.Invoke(); return false; }
    }
    /// <summary>A line through points that never overshoots sideways.</summary>
    public static Geometry Curve(Point[] p)
    {
        var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(p[0], false, false); for (int i = 0; i + 1 < p.Length; i++) { Point a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; o.BezierTo(b + (c - a) / 6, c - (d - b) / 6, c, true, true); } } g.Freeze(); return g;
    }
    /// <summary>Part of a circle, clockwise from the top.</summary>
    public static Geometry Arc(Point c, double r, double part)
    {
        if (part > .9999) return new EllipseGeometry(c, r, r); double a = part * Math.PI * 2; var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new(c.X, c.Y - r), false, false); if (part > .0005) o.ArcTo(new(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a)), new(r, r), 0, part > .5, SweepDirection.Clockwise, true, false); } g.Freeze(); return g;
    }
}

/// <summary>The fifteen widgets as they stand on the desktop. Each is drawn for what it tells; the values are those that Home and the dock show too.</summary>
static class Faces
{
    public static readonly int[] hush = [0, 3, 6, 7, 10];
    /// <summary>What makes it a different picture. Everything else is brought up to date in place.</summary>
    public static string Key(int id) => Scenes.Private + id switch
    {
        0 => $"{Media.Now == null}", 1 => $"{Weather.Now?.At}{Weather.Failed}{Weather.Stale}{Store.Now.City}", 2 => $"{Store.Now.Zone}{Prayer.On(DateTimeOffset.Now)?[0].At}", 3 => DateTime.Today + string.Join("|", Upcoming().Select(e => e.Id + e.Title + e.Start)),
        6 => string.Join("|", Desk.Now.Tasks.Select(t => t.Id + t.Done + t.Text)), 7 => Desk.Now.Note, 8 => $"{Devices.Now?.Key}{(Devices.Now is { } d ? DevicesPanel.Called(d) + Devices.BatteryOf(d) + Devices.ModelOf(d) : "")}", 10 => Store.Now.WidgetPhoto ?? "",
        11 => $"{Audio.Output.Ok}{Audio.Output.Name}", 12 => $"{Tiles.Days()}", 13 => string.Join("|", Store.Now.WidgetClocks), 14 => $"{Focus.On}{Scenes.Current}", _ => ""
    };
    public static Face Make(int id, Leaf k)
    {
        Tiles.Look(id); if (Scenes.Private && hush.Contains(id)) { k.Put(Ui.Icon("lock", 34, Leaf.B(Leaf.Three)), k.W / 2 - 17, 50); k.Word("Hidden", 16, 98, 17, 600, w: k.W - 32, to: TextAlignment.Center).Text = Lang.S("Hidden"); k.Word(Lang.S("Presenting"), 16, 123, 12, 400, Leaf.Two, k.W - 32, TextAlignment.Center); return new(() => { }); }
        return id switch { 0 => Music(k), 1 => Sky(k), 2 => Pray(k), 3 => Agenda(k), 4 => Timer(k), 5 => System_(k), 6 => Tasks(k), 7 => Notes(k), 8 => Device(k), 9 => Clock(k), 10 => Photo(k), 11 => Volume(k), 12 => Countdown(k), 13 => World(k), _ => Keys(k) };
    }

    // ------------------------------------------------------------ music
    static Face Music(Leaf k)
    {
        double s = k.Wide ? 132 : 84, d = k.Wide ? 124 : 78, x = k.Wide ? 58 : 65, y = 16 + (s - d) / 2; double left = k.Wide ? 198 : 16;
        if (Media.Now is not { } now)
        {
            k.Put(Tiles.Disc(s, null, true), 16, 16); var (does, play) = Tiles.Player(() => k.Go("music")); if (k.Wide) { k.Word(Lang.S("Ready to listen"), 166, 56, 17, 600); k.Do(does, play, 166, 82); } else { k.Word(Lang.S("Ready to listen"), 16, 110, 16, 600); k.Do(does, play, 16, 135); } return new(() => { });
        }
        var record = k.Put(new Grid(), x, y); var sleeve = k.Put(new Border { CornerRadius = new(8), Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 10, ShadowDepth = 2, Opacity = .5 } }, 16, 16, s, s);
        var name = k.Word("", left, k.Wide ? 24 : 107, 16, 600); var who = k.Word("", left, k.Wide ? 47 : 130, 12, 400, Leaf.Two); void Print(Track t) { record.Children.Clear(); record.Children.Add(Tiles.Disc(d, t, true)); sleeve.Background = t.Art == null ? Ui.B("#2b2a30") : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }; sleeve.Child = t.Art == null ? Ui.Icon("song", 30) : null; name.Text = t.Title; who.Text = t.Artist; } Print(now);
        double At(int i) => k.Wide ? left + 14 + i * 42 : 183; double By(int i) => k.Wide ? 96 : 28 + i * 30; var prev = k.Key("prev", "Previous track", () => _ = Media.Previous(), At(0), By(0)); var play_ = k.Key("play", "Play", () => _ = Media.Toggle(), At(1), By(1), glyph: 20); var next = k.Key("next", "Next track", () => _ = Media.Next(), At(2), By(2)); bool? on = null;
        var (line, move, held) = Tiles.Seek(); if (!k.Wide) foreach (var t in ((DockPanel)line).Children.OfType<TextBlock>()) t.Visibility = Visibility.Collapsed; k.Put(line, 16, 152, k.W - 32); var shown = now; bool busy = false;
        void Change(Track t) { busy = true; Leaf.Move(record, Canvas.LeftProperty, x, x - 24, 120, () => { Print(Media.Now ?? t); Leaf.Move(record, Canvas.LeftProperty, x - 24, x, 240, () => busy = false); }); }
        return new(() =>
        {
            if (Media.Now is not { } t) return; if (t.Playing != on) { on = t.Playing; play_.Content = Ui.Icon(t.Playing ? "pause" : "play", 20); AutomationProperties.SetName(play_, Lang.S(t.Playing ? "Pause" : "Play")); } (prev.IsEnabled, play_.IsEnabled, next.IsEnabled) = (t.CanPrevious, t.CanToggle, t.CanNext);
            if (!busy) { if ((t.Title, t.Artist) != (shown.Title, shown.Artist)) { shown = t; Change(t); } else if (t.Art != shown.Art) { shown = t; Print(t); } } move();
        }, held);
    }

    // ------------------------------------------------------------ weather
    static Face Sky(Leaf k)
    {
        if (Weather.Now is not { } w)
        {
            bool none = Store.Saved.City == null; k.Word("–°", 14, 8, 48, 300); k.Draw(dc => dc.DrawGeometry(null, Leaf.P("#ffffff66", 1.6), Cloud(k.W - 90, 26, 74))); k.Word(Lang.S(none ? "Choose a city" : Weather.Failed ? "Weather unavailable" : "Asking…"), 16, 112, 17, 600); k.Do(none ? "Off until you do" : "Refresh", () => { if (none) k.Go("weather"); else Weather.Look(true); }, 16, 137); return new(() => Weather.Look());
        }
        var h = (w.Hours ?? []).Take(k.Wide ? 6 : 4).ToArray(); var range = Weather.Stale ? $"{Lang.S("Updated")} {w.At:t}" : w is { High: { } hi, Low: { } lo } ? $"{Weather.Degrees(hi)} / {Weather.Degrees(lo)}" : "";
        var big = k.Word(Weather.Degrees(w.Degrees), 14, k.Wide ? 5 : 4, k.Wide ? 52 : 48, 300, w: 106); double tx = k.Wide ? 122 : 17; k.Word(Lang.S(w.Sky), tx, k.Wide ? 23 : 70, 14, 600, w: 108); k.Word(range, tx, k.Wide ? 43 : 91, 12, 400, Leaf.Two, 108);
        k.Draw(dc => Scene(dc, k.W - 90, k.Wide ? 8 : 18, w)); if (h.Length < 2) return new(() => Weather.Look());
        double lowest = h.Min(x => x.Degrees), span = h.Max(x => x.Degrees) - lowest, top = k.Wide ? 128 : 124, deep = k.Wide ? 15 : 20, from = 32, step = (k.W - 64) / (h.Length - 1); var at = h.Select((x, i) => new Point(from + i * step, span < .05 ? top + deep / 2 : top + deep * (1 - (x.Degrees - lowest) / span))).ToArray(); var curve = Leaf.Curve(at);
        var line = k.Draw(dc => { dc.DrawGeometry(null, Leaf.P(Leaf.Two, 1.6), curve); for (int i = 1; i < at.Length; i++) dc.DrawEllipse(Leaf.B(Leaf.Two), null, at[i], 1.6, 1.6); dc.DrawEllipse(Leaf.B(Leaf.Amber), null, at[0], 2.8, 2.8); });
        for (int i = 0; i < h.Length; i++) { k.Word(i == 0 ? Lang.S("Now") : h[i].At.ToString("HH:mm"), at[i].X - 24, 153, 11.5, 400, i == 0 ? Leaf.One : Leaf.Three, 48, TextAlignment.Center); if (!k.Wide) continue; k.Put(Ui.Icon(h[i].Code > 2 ? "cloud" : h[i].At.Hour is < 7 or > 18 ? "moon" : "sun", 15, Leaf.B(Leaf.Two)), at[i].X - 7.5, 82); k.Word(Weather.Degrees(h[i].Degrees), at[i].X - 22, 101, 12.5, 600, w: 48, to: TextAlignment.Center); }
        if (k.Change) Leaf.Move(line, UIElement.OpacityProperty, 0, 1, 280); return new(() => Weather.Look());
    }
    static Geometry Cloud(double x, double y, double w) { var g = Geometry.Parse("M8 23A5.5 5.5 0 0 1 8 12 7.5 7.5 0 0 1 22 11.5 5.8 5.8 0 0 1 22 23Z").Clone(); double s = w / 26; g.Transform = new MatrixTransform(s, 0, 0, s, x - 2.5 * s, y - 4 * s); g.Freeze(); return g; }
    /// <summary>The sky over two hills, 74 by 76, in the greys of the glass. Only the sun has a colour.</summary>
    static void Scene(DrawingContext dc, double x, double y, Weather.Report w)
    {
        Geometry G(string d) { var g = Geometry.Parse(d).Clone(); g.Transform = new TranslateTransform(x, y); return g; } bool clear = w.Sky == "Clear", part = w.Sky == "Partly cloudy";
        if (clear || part)
        {
            if (w.Day) { dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(70, 255, 203, 120), Color.FromArgb(0, 255, 203, 120)), null, new(x + 44, y + 28), 30, 30); dc.DrawEllipse(Ui.B(Leaf.Amber), null, new(x + 44, y + 28), 12, 12); }
            else { dc.DrawGeometry(Ui.B("#dfe3e8"), null, G("M40 10A17 17 0 1 0 60 36 17 17 0 0 1 40 10Z")); foreach (var (a, b, r) in new[] { (10.0, 14.0, .9), (22.0, 30.0, .7), (66.0, 10.0, 1.0), (14.0, 44.0, .7) }) dc.DrawEllipse(Ui.B("#ffffffa0"), null, new(x + a, y + b), r, r); }
        }
        if (w.Sky == "Fog") foreach (var (a, b, l) in new[] { (14, 18, 40), (6, 28, 52), (20, 38, 44) }) dc.DrawLine(Leaf.P("#ffffff70", 1.8), new(x + a, y + b), new(x + a + l, y + b)); else if (!clear) dc.DrawGeometry(Ui.B(part ? "#aeb6bf" : "#8b949e"), null, Cloud(x + (part ? 4 : 13), y + (part ? 22 : 8), part ? 40 : 50));
        if (w.Sky.Contains("ain") || w.Sky is "Drizzle" or "Thunderstorm") foreach (var a in new[] { 24, 36, 48 }) dc.DrawLine(Leaf.P("#c5ccd4", 1.4), new(x + a, y + 45), new(x + a - 3, y + 53)); if (w.Sky == "Snow") foreach (var a in new[] { 24, 36, 48 }) dc.DrawEllipse(Ui.B("#f6f5f0"), null, new(x + a, y + 48 + a % 5), 1.5, 1.5); if (w.Sky == "Thunderstorm") dc.DrawGeometry(Ui.B("#f6f5f0"), null, G("M39 34 32 46H37L34 56 44 43H38L42 34Z"));
        dc.DrawGeometry(Ui.B("#3a424a"), null, G("M0 66Q14 52 28 60T56 54Q66 51 74 58V70Q74 76 68 76H6Q0 76 0 70Z")); dc.DrawGeometry(Ui.B("#262c32"), null, G("M0 70Q18 60 36 67T74 66V70Q74 76 68 76H6Q0 76 0 70Z"));
    }

    // ------------------------------------------------------------ prayer
    /// <summary>How far a time is through a day of prayers, from the first to the last.</summary>
    public static double Along(DateTimeOffset t, Prayer.Time[] day) => M.Clamp((t - day[0].At) / (day[^1].At - day[0].At));
    static Face Pray(Leaf k)
    {
        var day = Prayer.On(DateTimeOffset.Now); double y0 = k.Wide ? 80 : 119, deep = k.Wide ? 24 : 34, w = k.W - 32; Point At(double f) => new(16 + f * w, y0 + deep * (2 * f - 1) * (2 * f - 1)); var bow = new StreamGeometry(); using (var o = bow.Open()) { o.BeginFigure(At(0), false, false); o.QuadraticBezierTo(new(16 + w / 2, y0 - deep), At(1), true, true); } bow.Freeze();
        var moon = Geometry.Parse("M13 13A21.5 21.5 0 1 0 47 38 21.5 21.5 0 0 1 13 13Z").Clone(); moon.Transform = new MatrixTransform(.66, 0, 0, .66, k.W - 49, 8); moon.Freeze(); bool none = day == null || Prayer.Next(DateTimeOffset.Now) == null; k.Draw(dc => { dc.DrawGeometry(none ? null : Leaf.B("#e6d9bd"), none ? Leaf.P("#ffffff66", 1.4) : null, moon); dc.DrawGeometry(null, Leaf.P("#ffffff3d", 1.2), bow); });
        if (none) { bool off = Store.Saved.Zone == null; k.Word(Lang.S(off ? "Choose a zone" : "Prayer times unavailable"), 16, k.Wide ? 112 : 56, 17, 600, w: k.Wide ? 280 : 140).TextWrapping = TextWrapping.Wrap; k.Do(off ? "Off until you do" : "Check location", () => k.Go("prayer"), 16, k.Wide ? 138 : 150); return new(() => Prayer.Look()); }
        k.Word(Lang.S("Next prayer"), 16, 14, 12, 400, Leaf.Two, 130); var name = k.Word("", 16, k.Wide ? 28 : 42, 29, 600, w: k.Wide ? 142 : 183); var time = k.Word("", k.Wide ? 160 : 17, k.Wide ? 41 : 82, 18, 500, w: 100); var marks = k.Draw(dc => { foreach (var t in day!) dc.DrawEllipse(Leaf.B(t.At < DateTimeOffset.Now ? "#ffffff66" : Leaf.Two), null, At(Along(t.At, day)), 1.6, 1.6); }); var dot = k.Put(new Ellipse { Fill = Ui.B(Leaf.Amber), IsHitTestVisible = false }, 0, 0, 6.4, 6.4); double at = -1; string was = "";
        if (k.Wide) for (int i = 0; i < 6; i++) { k.Word(day![i].Name, 8 + i * 51.8, 122, 11.5, 400, Leaf.Three, 50, TextAlignment.Center); k.Word(day[i].At.ToString("HH:mm"), 8 + i * 51.8, 139, 13, 600, w: 50, to: TextAlignment.Center); }
        void Set(double f) { var p = At(f); Canvas.SetLeft(dot, p.X - 3.2); Canvas.SetTop(dot, p.Y - 3.2); }
        return new(() =>
        {
            Prayer.Look(); if (Prayer.Next(DateTimeOffset.Now) is not { } n || $"{n.Name}{n.At}" == was) return; bool first = was == ""; was = $"{n.Name}{n.At}"; name.Text = n.Name; time.Text = n.At.ToString("t"); marks.InvalidateVisual(); if (!first) Leaf.Move(name, UIElement.OpacityProperty, 0, 1, 140);
            if (n.At > day![^1].At) { dot.Visibility = Visibility.Hidden; return; } double to = Along(n.At, day), from = at < 0 ? to : at; at = to; if (first) Set(to); else Leaf.Run(320, q => Set(M.Mix(from, to, q)));
        });
    }

    // ------------------------------------------------------------ agenda
    static Entry[] Upcoming() { var now = DateTimeOffset.Now; return [.. Planner.On(DateTime.Today).Where(e => e.AllDay || e.Start >= now || e.End > now).Take(3)]; }
    static Face Agenda(Leaf k)
    {
        var all = Upcoming(); var today = DateTime.Today; k.Word(today.ToString(k.Wide ? "dddd d MMMM" : "dddd d MMM", Lang.Culture), 16, 14, 17, 600);
        if (all.Length == 0)
        {
            int start = (int)Lang.Culture.DateTimeFormat.FirstDayOfWeek, back = ((int)today.DayOfWeek - start + 7) % 7; double each = Math.Min(30, (k.W - 32) / 7), x0 = 16; for (int i = 0; i < 7; i++) { var d = today.AddDays(i - back); double x = x0 + i * each; k.Word(Lang.Culture.DateTimeFormat.GetShortestDayName(d.DayOfWeek)[..1].ToUpper(Lang.Culture), x, 46, 11.5, 400, Leaf.Three, each, TextAlignment.Center); k.Word($"{d.Day}", x, 67, 12.5, d == today ? 700 : 400, d == today ? Leaf.One : Leaf.Two, each, TextAlignment.Center); if (d == today) k.Put(new Ellipse { Stroke = Ui.B(Leaf.Amber), StrokeThickness = 1.4, IsHitTestVisible = false }, x + each / 2 - 12, 63.5, 24, 24); }
            k.Word(Lang.S("Today is clear"), 16, 104, 17, 600); k.Do("+ Add an event", () => k.Go("today"), 16, 131); return new(() => { });
        }
        double tx = k.Wide ? 38 : 35, nx = k.Wide ? 122 : 88; var list = new Canvas { Width = k.W, Height = Leaf.Tall, IsHitTestVisible = false }; k.Put(list, 0, 0); k.Draw(dc => { dc.DrawLine(Leaf.P(Leaf.Hair, 1), new(23, 53), new(23, 160)); for (int i = 0; i < all.Length; i++) dc.DrawEllipse(Leaf.B(i == 0 ? Leaf.Amber : Leaf.Three), null, new(23, 64 + i * 38), i == 0 ? 3.6 : 2.2, i == 0 ? 3.6 : 2.2); });
        for (int i = 0; i < all.Length; i++) { var e = all[i]; var t = k.Word(k.Wide && !e.AllDay && e.End > e.Start ? $"{e.Start.ToLocalTime():HH:mm}–{e.End.ToLocalTime():HH:mm}" : e.AllDay ? Lang.S("All day") : e.Start.ToLocalTime().ToString("HH:mm"), tx, 56 + i * 38, 12, 400, Leaf.Two, nx - tx - 6); var n = k.Word(e.Title, nx, 55 + i * 38, 13, 600); foreach (var x in new[] { t, n }) { k.C.Children.Remove(x); list.Children.Add(x); } }
        if (k.Change) Leaf.Move(list, Canvas.TopProperty, 8, 0, 190); return new(() => { });
    }

    // ------------------------------------------------------------ timer
    static Face Timer(Leaf k)
    {
        var c = new Point(k.Wide ? 90 : 107.5, 86); double part = -1, flash = 0; k.Draw(dc => { for (int i = 0; i < 60; i++) { double a = i * Math.PI / 30, r = 59, l = i % 5 == 0 ? 5 : 2; dc.DrawLine(Leaf.P("#ffffff48", 1), new(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a)), new(c.X + (r - l) * Math.Sin(a), c.Y - (r - l) * Math.Cos(a))); } dc.DrawEllipse(null, Leaf.P("#ffffff1c", 3.2), c, 63.4, 63.4); });
        var arc = k.Draw(dc => { if (part > 0) dc.DrawGeometry(null, Leaf.P(!Focus.On || Focus.Paused ? Leaf.Three : Leaf.Amber, 3.2), Leaf.Arc(c, 63.4, part)); if (flash > 0) { dc.PushOpacity(1 - flash); dc.DrawEllipse(null, Leaf.P(Leaf.One, 3.2), c, 63.4, 63.4); dc.Pop(); } });
        var time = k.Word("", c.X - 55, 52, 31, 500, w: 110, to: TextAlignment.Center); var kind = k.Word("", c.X - 55, 94, 12, 400, Leaf.Two, 110, TextAlignment.Center); var go = k.Key("play", "Start the timer", Tiles.Toggle, c.X, 150, 32, "#20262b", 16); go.BorderBrush = Ui.B(Leaf.Hair); go.BorderThickness = new(1); bool on = Focus.On; string state = ""; long left = 0;
        if (k.Wide)
        {
            Button Kind(int i, double y) { var b = Ui.Button(Ui.Sides(Ui.Text(i == 0 ? "Focus" : "Break", 13, 550), Ui.Data($"{(i == 0 ? Store.Now.FocusMinutes : Focus.Usual[i])} min", 12, 400, .8)), i == 0 ? "Focus" : "Break", () => Focus.Choose(i), "#ffffff0d", 10, new(10, 0, 10, 0)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; return k.Put(b, 184, y, 125, 34); }
            Kind(0, 48); Kind(1, 87); k.Put(Ui.Button(Ui.Data("+5 min", 13, 550), "Five more minutes", () => Focus.More(5), "#ffffff0d", 10, new(0)), 184, 126, 80, 34); k.Put(Tiles.Round("restart", "Reset the timer", Focus.Stop, 34, "#ffffff0d", 15), 275, 126);
        }
        return new(() =>
        {
            var words = Tiles.Say(4); time.Text = words.big; time.FontSize = words.big.Length > 5 ? 25 : 31; kind.Text = words.small; var now = $"{Focus.On}{Focus.Paused}"; if (now != state) { state = now; bool runs = Focus.On && !Focus.Paused; go.Content = Ui.Icon(runs ? "pause" : "play", 16); AutomationProperties.SetName(go, Lang.S(runs ? "Pause the timer" : "Start the timer")); }
            double p = Focus.On ? M.Clamp(Focus.Left / Focus.Length) : 0; if (Focus.On && !on) { double to = p; Leaf.Run(240, q => { part = to * q; arc.InvalidateVisual(); }); } else if (on && !Focus.On && left < 1500) Leaf.Run(360, q => { flash = q < 1 ? Math.Max(.01, q) : 0; arc.InvalidateVisual(); }); else if (Math.Abs(p - part) > .0004) { part = p; arc.InvalidateVisual(); } if (!Focus.On) { part = 0; } on = Focus.On; left = (long)Focus.Left.TotalMilliseconds;
        }, Tap: Tiles.Press);
    }

    // ------------------------------------------------------------ system
    static Face System_(Leaf k)
    {
        string[] names = ["CPU", "Memory", "GPU"], inks = [Leaf.One, Leaf.Two, Leaf.Three]; double[] tops = [17, 69, 121]; double x0 = k.Wide ? 101 : 16, x1 = k.W - 16, tall = k.Wide ? 30 : 22; double? Of(Meters.Sample s, int i) => i == 0 ? s.Cpu : i == 1 ? s.Memory : s.Gpu; double Down(int i) => tops[i] + (k.Wide ? 14 : 21);
        var value = names.Select((n, i) => { k.Word(Lang.S(n), 16, tops[i] - (k.Wide ? 2 : 1), 12, 400, Leaf.Two, 80); return k.Wide ? k.Word("–", 16, tops[i] + 14, 19, 600, w: 80) : k.Word("–", 119, tops[i] - 5, 17, 600, w: 80, to: TextAlignment.Right); }).ToArray(); var peak = k.Wide ? names.Select((_, i) => k.Word("", x0, tops[i] - 3, 11.5, 400, Leaf.Three, x1 - x0, TextAlignment.Right)).ToArray() : [];
        k.Draw(dc => { for (int i = 0; i < 3; i++) dc.DrawRectangle(Leaf.B("#ffffff1f"), null, new(x0, Down(i) + tall + .5, x1 - x0, .8)); });
        var plot = k.Draw(dc =>
        {
            var now = Meters.Now?.At ?? default; for (int i = 0; i < 3; i++) { Point? last = null; DateTime at = default; foreach (var s in Meters.Past) { if (Of(s, i) is not { } v) { last = null; continue; } var p = new Point(x1 - 2 - (now - s.At).TotalSeconds / 60 * (x1 - x0 - 2), Down(i) + tall * (1 - v / 100)); if (p.X < x0) continue; if (last is { } q && (s.At - at).TotalSeconds < 2.6) dc.DrawLine(Leaf.P(inks[i], 1.6), q, p); (last, at) = (p, s.At); } if (last is { } end) dc.DrawEllipse(Leaf.B(Leaf.Amber), null, end, 2.2, 2.2); }
        }); Meters.Sample? shown = null;
        return new(() =>
        {
            Meters.Look(); if (Meters.Now is not { } m || m == shown) return; shown = m; for (int i = 0; i < 3; i++) { var v = Of(m, i); value[i].Text = v is { } n ? $"{n:0}%" : i == 2 ? Lang.S("Unavailable") : "–"; value[i].FontSize = v == null && i == 2 ? 12 : k.Wide ? 19 : 17; if (k.Wide) peak[i].Text = Meters.Past.Select(s => Of(s, i)).Max() is { } top ? $"{Lang.S("Peak")} {top:0}%" : ""; } plot.InvalidateVisual();
        });
    }

    // ------------------------------------------------------------ tasks
    static Face Tasks(Leaf k)
    {
        var all = Desk.Now.Tasks; var open = all.Where(t => !t.Done).ToArray(); int done = all.Length - open.Length;
        if (open.Length == 0)
        {
            double m = k.W / 2; k.Draw(dc => { dc.DrawEllipse(null, Leaf.P(all.Length > 0 ? Leaf.Amber : "#ffffff55", 1.6), new(m, 56), 25, 25); dc.DrawGeometry(null, Leaf.P(all.Length > 0 ? Leaf.One : "#ffffff77", 2), Geometry.Parse(FormattableString.Invariant($"M{m - 10} 57L{m - 3} 64 {m + 11} 49"))); });
            k.Word(Lang.S(all.Length > 0 ? "All done" : "No tasks yet"), 16, 96, 17, 600, w: k.W - 32, to: TextAlignment.Center); k.Do("+ Add a task", () => k.Go("today"), 16, 124, k.W - 32); return new(() => { });
        }
        var n = Ui.Data($"{open.Length}", 42, 500); n.FontFamily = new("Segoe UI Variable Display, Segoe UI"); var w = Ui.Data(Lang.S(open.Length == 1 ? "open task" : "open tasks"), 13); w.Foreground = Leaf.B(Leaf.Two); w.VerticalAlignment = VerticalAlignment.Bottom; w.Margin = new(0, 0, 0, 9); var head = Ui.Row(8, n, w); head.IsHitTestVisible = false; k.Put(head, 15, 4); if (k.Wide && done > 0) k.Word($"{done} {Lang.S("done")}", 180, 34, 12, 400, Leaf.Three, k.W - 196, TextAlignment.Right);
        double full = k.W - 32; k.Draw(dc => { if (all.Length > 12) { dc.DrawRoundedRectangle(Leaf.B("#ffffff24"), null, new(16, 67, full, 4), 2, 2); if (done > 0) dc.DrawRoundedRectangle(Leaf.B(Leaf.Amber), null, new(16, 67, Math.Max(4, full * done / all.Length), 4), 2, 2); return; } double each = (full + 3) / all.Length; for (int i = 0; i < all.Length; i++) dc.DrawRoundedRectangle(Leaf.B(i < done ? Leaf.Amber : "#ffffff24"), null, new(16 + i * each, 67, each - 3, 4), 2, 2); });
        bool busy = false; for (int i = 0; i < Math.Min(3, open.Length); i++)
        {
            var t = open[i]; double tick = 0; Ink box = null!; box = new Ink(dc => { dc.DrawRoundedRectangle(tick > 0 ? Leaf.B("#ffd08a26") : null, Leaf.P(tick > 0 ? Leaf.Amber : "#ffffff80", 1.4), new(1, 1, 14, 14), 4.5, 4.5); if (tick <= 0) return; dc.PushClip(new RectangleGeometry(new(0, 0, 16 * tick, 16))); dc.DrawGeometry(null, Leaf.P(Leaf.Amber, 1.8), Geometry.Parse("M4 8.4 7 11.3 12.2 5.2")); dc.Pop(); }) { Width = 16, Height = 16 };
            var line = Ui.Row(10, box, Ui.Data(t.Text, 13)); ((TextBlock)line.Children[1]).MaxWidth = full - (k.Wide && i == 2 ? 72 : 32); Button row = null!; row = Ui.Button(line, Lang.S("Done") + ": " + t.Text, () =>
            {
                if (busy) return; busy = true; Leaf.Run(120, q => { tick = q; box.InvalidateVisual(); }, () => Leaf.Move(row, UIElement.OpacityProperty, 1, 0, 200, () => { busy = false; if (!Desk.Set(d => d with { Tasks = [.. d.Tasks.Select(x => x.Id == t.Id ? x with { Done = true } : x)] })) { tick = 0; box.InvalidateVisual(); row.BeginAnimation(UIElement.OpacityProperty, null); App.Fail("The task could not be saved."); } }, 300));
            }, null, 8, new(6, 0, 6, 0)); row.HorizontalContentAlignment = HorizontalAlignment.Left; k.Put(row, 10, 80 + i * 29, full + (k.Wide && i == 2 ? -28 : 12), 28);
        }
        if (k.Wide) k.Key("plus", "Add a task", () => k.Go("today"), k.W - 32, 153, 30, "#ffffff14", 15); return new(() => { }, () => busy);
    }

    // ------------------------------------------------------------ notes
    static Face Notes(Leaf k)
    {
        var rule = k.Put(new Rectangle { Fill = Leaf.B("#ffffff2e"), IsHitTestVisible = false }, 16, 20, 1, 141); var note = Desk.Now.Note.ReplaceLineEndings("\n").Trim('\n'); double w = k.W - 46; var show = new TextBlock { TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, LineHeight = 22, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, IsHitTestVisible = false, FontSize = 15, Foreground = Leaf.B(Leaf.Two) }; k.Put(show, 28, 18, w, 143); Ink? lines = null;
        if (note.Trim() == "") { lines = k.Draw(dc => { foreach (var y in new[] { 75, 103, 131 }) dc.DrawRectangle(Leaf.B("#ffffff1f"), null, new(28, y, w, .8)); }); show.Text = Lang.S("Write something…"); show.FontSize = 17; } else { int cut = note.IndexOf('\n'); show.Inlines.Add(new Run(cut < 0 ? note : note[..cut]) { FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = Leaf.B(Leaf.One) }); if (cut >= 0) { show.Inlines.Add(new LineBreak()); show.Inlines.Add(new Run(note[(cut + 1)..])); } }
        TextBox? box = null; bool Save() => box == null || box.Text == Desk.Now.Note || Desk.Set(d => d with { Note = box.Text });
        void Write()
        {
            if (box != null) return; box = new TextBox { Text = Desk.Now.Note, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontSize = 15, MaxLength = 20000, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new(0) }; AutomationProperties.SetName(box, Lang.S("Quick note")); TextBlock.SetLineHeight(box, 22); show.Visibility = Visibility.Hidden; if (lines != null) lines.Visibility = Visibility.Hidden; k.Put(box, 26, 18, w + 4, 149); box.CaretIndex = box.Text.Length; rule.Fill = Ui.B(Leaf.Amber); rule.Width = 1.6; Leaf.Move(rule, FrameworkElement.HeightProperty, 40, 141, 160);
            box.LostKeyboardFocus += (_, _) => { if (box == null) return; if (!Save()) { App.Fail("The note could not be saved. It is still in the widget."); return; } box = null; k.Host.Rebuild(); }; box.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { e.Handled = true; k.Host.Rest(); } }; k.Host.Take(box, true);
        }
        return new(() => { }, () => box != null, Write);
    }

    // ------------------------------------------------------------ devices
    static Face Device(Leaf k)
    {
        var d = Devices.Now; double cx = k.Wide ? 82 : 107.5, cy = k.Wide ? 92 : 62; int? charge = d == null ? null : Devices.BatteryOf(d); FrameworkElement art = d != null && Devices.Drawn(Devices.ModelOf(d)) is { } set ? Ui.Picture(Stage.Still(set), 94) : new Ink(dc => Shape(dc, d == null ? "" : DevicesPanel.Glyph(d.Kind), d?.Kind ?? "")) { Width = 112, Height = 82, IsHitTestVisible = false }; double aw = art.Width, ah = art.Height; k.Put(art, cx - aw / 2, cy - ah / 2); if (d == null) art.Opacity = .5;
        var name = d == null ? Lang.S("No output selected") : DevicesPanel.Called(d); var says = d == null ? "" : Lang.S("Current output"); void Pick() => Drawer.For(k.Host.Screen).Show("sound", 0);
        if (k.Wide) { var t = k.Word(name, 158, 34, 15, 600); t.TextWrapping = TextWrapping.Wrap; t.MaxHeight = 42; k.Word(says, 158, 78, 12, 400, Leaf.Two); if (charge is { } c) Cell(k, 158, 100, c); k.Do(d == null ? "Choose output" : "Switch output", Pick, 158, 124); }
        else { k.Word(name, 16, 111, 15, 600, w: 183, to: TextAlignment.Center); if (d == null) k.Do("Choose output", Pick, 16, 136, 183); else { k.Word(says, 16, 134, 12, 400, Leaf.Two, 183, TextAlignment.Center); if (charge is { } c) Cell(k, k.W / 2 - 32, 156, c); } }
        if (k.Change) { Leaf.Move(art, Canvas.TopProperty, cy - ah / 2 + 6, cy - ah / 2, 220); Leaf.Move(art, UIElement.OpacityProperty, 0, d == null ? .5 : 1, 220); } return new(() => { }, Tap: Pick);
    }
    static void Cell(Leaf k, double x, double y, int c) { k.Draw(dc => { dc.DrawRoundedRectangle(null, Leaf.P("#ffffff80", 1), new(x + .5, y + 2.5, 24, 11), 3, 3); dc.DrawRectangle(Leaf.B("#ffffff80"), null, new(x + 26, y + 6, 1.8, 4)); dc.DrawRoundedRectangle(Leaf.B(c <= 20 ? "#ff9c95" : Leaf.One), null, new(x + 2.5, y + 4.5, Math.Max(1.5, 20 * c / 100.0), 7), 1.6, 1.6); }); k.Word($"{c}%", x + 34, y - .5, 12, 600, w: 50); }
    /// <summary>What sort of thing the sound comes out of, 112 by 82, in line. It claims no model.</summary>
    public static void Shape(DrawingContext dc, string glyph, string kind)
    {
        Pen a = Leaf.P(Leaf.One, 2.4), b = Leaf.P("#ffffff70", 1.2); void L(Pen p, string d, Brush? f = null) => dc.DrawGeometry(f, p, Geometry.Parse(d)); var fill = Ui.B("#ffffff0d");
        if (glyph == "phones") { L(a, "M22 50V42A34 34 0 0 1 90 42V50"); L(b, "M29 44A27 27 0 0 1 83 44"); L(a, "M22 46Q33 44 33 53V67Q33 76 24 75 14 73 14 61 14 48 22 46Z", fill); L(a, "M90 46Q79 44 79 53V67Q79 76 88 75 98 73 98 61 98 48 90 46Z", fill); L(b, "M27 52V69M85 52V69"); }
        else if (glyph == "pods") { L(a, "M48 24Q46 10 33 10 20 11 20 25 20 36 32 38 36 39 36 44V68Q36 73 41 73 46 73 46 68V40Q49 33 48 24Z", fill); L(a, "M64 24Q66 10 79 10 92 11 92 25 92 36 80 38 76 39 76 44V68Q76 73 71 73 66 73 66 68V40Q63 33 64 24Z", fill); L(b, "M27 20Q31 17 34 22M85 20Q81 17 78 22M36 62H46M66 62H76"); }
        else if (kind.Contains("isplay") || kind.Contains("HDMI")) { L(a, "M20 10H92Q96 10 96 14V56Q96 60 92 60H20Q16 60 16 56V14Q16 10 20 10Z", fill); L(a, "M56 60V73M40 74H72"); L(b, "M22 16H90V54H22Z"); L(a, "M46 41V29H52L59 23V47L52 41ZM65 29Q70 35 65 41"); }
        else { foreach (var x in new[] { 22, 64 }) { L(a, FormattableString.Invariant($"M{x + 4} 8H{x + 22}Q{x + 26} 8 {x + 26} 12V70Q{x + 26} 74 {x + 22} 74H{x + 4}Q{x} 74 {x} 70V12Q{x} 8 {x + 4} 8Z"), fill); dc.DrawEllipse(null, a, new(x + 13, 52), 8, 8); dc.DrawEllipse(null, b, new(x + 13, 52), 3, 3); dc.DrawEllipse(null, b, new(x + 13, 24), 4.5, 4.5); } }
    }

    // ------------------------------------------------------------ clock
    static Face Clock(Leaf k)
    {
        double r = k.Wide ? 68 : 58, z = r / 58; var c = k.Wide ? new Point(87, 92) : new Point(107.5, 74); Point At(double turn, double l) => new(c.X + l * Math.Sin(turn * Math.PI * 2), c.Y - l * Math.Cos(turn * Math.PI * 2)); k.Draw(dc => { for (int i = 0; i < 60; i++) dc.DrawLine(Leaf.P(i % 5 == 0 ? Leaf.One : "#ffffff52", i % 5 == 0 ? 1.6 : 1), At(i / 60.0, r), At(i / 60.0, r - (i % 5 == 0 ? 7 : 2))); });
        var hands = k.Draw(dc => { var t = DateTime.Now; dc.DrawLine(Leaf.P(Leaf.One, 3.2), c, At((t.Hour % 12 + t.Minute / 60.0) / 12, 29 * z)); dc.DrawLine(Leaf.P(Leaf.One, 2), c, At((t.Minute + (Comfort.Saver ? 0 : t.Second / 60.0)) / 60, 43 * z)); if (!Comfort.Saver) dc.DrawLine(Leaf.P(Leaf.Amber, .8), At(t.Second / 60.0 + .5, 9), At(t.Second / 60.0, 48 * z)); dc.DrawEllipse(Leaf.B(Leaf.One), null, c, 2.5, 2.5); });
        var time = k.Wide ? k.Word("", 176, 50, 29, 500, w: 140) : k.Word("", 16, 136, 14, 600, w: 183, to: TextAlignment.Center); var half = k.Wide ? k.Word("", 178, 86, 13, 400, Leaf.Three, 130) : null; var day = k.Wide ? k.Word("", 178, 106, 14, 400, Leaf.Two, 131) : k.Word("", 16, 156, 12, 400, Leaf.Two, 183, TextAlignment.Center); if (k.Wide) { day.TextWrapping = TextWrapping.Wrap; day.MaxHeight = 60; } int last = -1;
        return new(() => { var t = DateTime.Now; int now = Comfort.Saver ? 100 + t.Minute : t.Second; if (now == last) return; last = now; hands.InvalidateVisual(); var s = t.ToString("t"); var m = t.ToString("tt"); if (half != null && m != "" && s.Contains(m)) { s = s.Replace(m, "").Trim(); half.Text = m; } if (time.Text != s) { time.Text = s; day.Text = t.ToString(k.Wide ? "dddd, d MMMM" : "ddd d MMM", Lang.Culture); } });
    }

    // ------------------------------------------------------------ photos
    static ImageBrush? last;
    static Face Photo(Leaf k)
    {
        void Pick() => k.Go("photos"); double round = Store.Now.WidgetRound; if (Tiles.Photo() is not { } p)
        {
            last = null; double m = k.W / 2; k.Draw(dc => { double x = m - 42, y = 30; dc.DrawGeometry(null, Leaf.P(Leaf.Three, 1.6), Geometry.Parse(FormattableString.Invariant($"M{x} {y + 12}V{y}H{x + 12}M{x + 72} {y}H{x + 84}V{y + 12}M{x + 84} {y + 51}V{y + 63}H{x + 72}M{x + 12} {y + 63}H{x}V{y + 51}"))); dc.DrawGeometry(null, Leaf.P("#ffffff70", 1.4), Geometry.Parse(FormattableString.Invariant($"M{x + 14} {y + 49}L{x + 33} {y + 26} {x + 46} {y + 41} {x + 54} {y + 33} {x + 70} {y + 49}Z"))); dc.DrawEllipse(null, Leaf.P("#ffffff70", 1.4), new(x + 59, y + 19), 4.5, 4.5); }); k.Do("Choose a photo", Pick, 16, 116, k.W - 32); return new(() => { }, Tap: Pick);
        }
        var brush = new ImageBrush(p) { Stretch = Stretch.UniformToFill }; Border Sheet(Brush b) => k.Put(new Border { CornerRadius = new(round), Background = b, IsHitTestVisible = false }, 0, 0, k.W, Leaf.Tall); if (k.Change && last != null) Sheet(last); var now = Sheet(brush); last = brush; if (k.Change) Leaf.Move(now, UIElement.OpacityProperty, 0, 1, 320); Sheet(new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(31, 0, 0, 0), 90) { StartPoint = new(0, .97) });
        var words = Ui.Text("Change photo", 12, 550); var change = k.Put(Ui.Button(words, "Change photo", Pick, "#111518f5", 11, new(12, 7, 12, 8)), 8, 143); return new(() => { }, Tap: Pick, Quiet: change);
    }

    // ------------------------------------------------------------ audio
    static Face Volume(Leaf k)
    {
        void Mixer() => Drawer.For(k.Host.Screen).Show("sound", 2); if (!Audio.Output.Ok) { var off = k.Put(new Ink(dc => Shape(dc, "", "")) { Width = 112, Height = 82, Opacity = .5, IsHitTestVisible = false }, k.W / 2 - 56, 21); k.Word(Lang.S("No audio output"), 16, 111, 17, 600, w: k.W - 32, to: TextAlignment.Center); k.Do("Choose output", () => Drawer.For(k.Host.Screen).Show("sound", 0), 16, 136, k.W - 32); return new(() => { }); }
        double x = k.Wide ? 118 : 16, w = k.W - 16 - x; var big = k.Word("", 14, 6, 46, 300, w: 130); k.Word(Scenes.Private ? Lang.S("Audio devices") : Audio.Output.Name, 16, k.Wide ? 78 : 74, 13, 400, Leaf.Two, k.Wide ? 293 : 183); if (k.Wide) k.Put(new Ink(dc => { dc.PushTransform(new ScaleTransform(.72, .72)); Shape(dc, Devices.Now is { } d ? DevicesPanel.Glyph(d.Kind) : "", Devices.Now?.Kind ?? ""); dc.Pop(); }) { IsHitTestVisible = false }, 14, 104, 81, 60);
        var mute = k.Key("sound", "Mute", () => { var o = Audio.Output; if (o.Ok) _ = Audio.SetMute(false, o.Target, !o.Muted); }, k.W - 32, 159, 32, "#ffffff10", 17); bool drags = false; var bar = Ui.Slider("Volume", Audio.Output.Value, v => Tiles.Loud.Set(v)); k.Draw(dc => { for (int i = 0; i <= 10; i++) dc.DrawRectangle(Leaf.B(i % 5 == 0 ? "#ffffff80" : "#ffffff3d"), null, new(x + 5.5 + i * (w - 11) / 10 - .5, 134, 1, i % 5 == 0 ? 6 : 4)); }); k.Put(bar, x, 113, w); bar.PreviewMouseLeftButtonDown += (_, _) => drags = true; bar.PreviewMouseLeftButtonUp += (_, _) => drags = false; bar.LostMouseCapture += (_, _) => drags = false;
        k.C.MouseWheel += (_, e) => { e.Handled = true; Tiles.Louder(Math.Sign(e.Delta)); }; k.Do("Open mixer", Mixer, x, 145); bool? was = null;
        return new(() => { var o = Audio.Output; if (!o.Ok) return; double v = Tiles.Loud.Shown; big.Text = $"{v * 100:0}%"; if (!drags) bar.Show(v); if (was == o.Muted) return; was = o.Muted; big.Opacity = o.Muted ? .45 : 1; bar.Opacity = o.Muted ? .45 : 1; mute.Content = Ui.Icon(o.Muted ? "mute" : "sound", 17, o.Muted ? Ui.B(Leaf.Amber) : null); AutomationProperties.SetName(mute, Lang.S(o.Muted ? "Unmute" : "Mute")); }, () => drags, Mixer);
    }

    // ------------------------------------------------------------ countdown
    static int counted = -1;
    static Face Countdown(Leaf k)
    {
        var (name, days) = Tiles.Days(); var on = DateTime.Today.AddDays(days); bool words = days < 2; string Big(int n) => n == 0 ? Lang.S("Today") : n == 1 ? Lang.S("Tomorrow") : $"{n}"; double size = words ? 38 : days > 999 ? 60 : 82, y = words ? 62 : days > 999 ? 48 : 30;
        k.Draw(dc => { for (int i = 0; i < 2; i++) dc.DrawRoundedRectangle(Leaf.B("#ffffff33"), null, new(k.W / 2 - 34 + i * 62, 0, 6, 9), 3, 3); if (!k.Wide) dc.DrawRectangle(Leaf.B(Leaf.Hair), null, new(16, 137, k.W - 32, .8)); else dc.DrawRectangle(Leaf.B(Leaf.Hair), null, new(172, 24, .8, 137)); });
        var room = k.Put(new Canvas { ClipToBounds = true, IsHitTestVisible = false }, 12, 36, k.Wide ? 158 : 190, 98); TextBlock Number(int n) { var t = k.Word(Big(n), 0, 0, size, 300, w: double.NaN); t.Width = double.NaN; t.TextTrimming = TextTrimming.None; k.C.Children.Remove(t); Canvas.SetTop(t, y - 36); room.Children.Add(t); return t; }
        var now = Number(days); if (!words) { now.Measure(new(double.PositiveInfinity, double.PositiveInfinity)); var unit = Ui.Data(Lang.S("days"), 15); unit.Foreground = Leaf.B(Leaf.Two); Canvas.SetLeft(unit, now.DesiredSize.Width + 8); Canvas.SetTop(unit, days > 999 ? 56 : 66); room.Children.Add(unit); }
        if (k.Wide) { var t = k.Word(name, 188, 30, 17, 600); t.TextWrapping = TextWrapping.Wrap; t.MaxHeight = 70; var d = k.Word(on.ToString("dddd, d MMMM yyyy", Lang.Culture), 188, 112, 12.5, 400, Leaf.Two); d.TextWrapping = TextWrapping.Wrap; } else { k.Word(name, 16, 15, 15, 600); k.Word(on.ToString("dddd d MMM", Lang.Culture), 16, 146, 12, 400, Leaf.Two); }
        if (k.Change && counted >= 0 && counted != days) { var old = Number(counted); Leaf.Move(old, Canvas.TopProperty, y - 36, y - 44, 240); Leaf.Move(old, UIElement.OpacityProperty, 1, 0, 240); Leaf.Move(now, Canvas.TopProperty, y - 28, y - 36, 240); Leaf.Move(now, UIElement.OpacityProperty, 0, 1, 240); } counted = days; return new(() => { });
    }

    // ------------------------------------------------------------ world
    /// <summary>Whether a city keeps the time of this PC.</summary>
    static bool Mine(string zone) => TimeZoneInfo.TryFindSystemTimeZoneById(zone, out var z) && (z.Id == TimeZoneInfo.Local.Id || TimeZoneInfo.TryConvertIanaIdToWindowsId(zone, out var w) && w == TimeZoneInfo.Local.Id);
    static Face World(Leaf k)
    {
        var zones = Store.Now.WidgetClocks.Take(3).ToArray(); if (zones.Length == 0) { k.Draw(dc => { for (int i = 0; i < 3; i++) dc.DrawRectangle(Leaf.B("#ffffff2e"), null, new(16, 40 + i * 24, k.W - 32, .8)); }); k.Do("Add a city", () => k.Go("clocks"), 16, 118); return new(() => { }); }
        double w = k.W - 32; var time = zones.Select((z, i) => { double y = 13 + i * 52; k.Word(Tiles.City(z), 16, y + 2, 13, 600, w: 110); return k.Word("", k.W - 96, y, 16, 600, w: 80, to: TextAlignment.Right); }).ToArray(); var off = k.Wide ? zones.Select((_, i) => k.Word("", 118, 16 + i * 52, 11.5, 400, Leaf.Three, 108, TextAlignment.Right)).ToArray() : [];
        var lines = k.Draw(dc => { for (int i = 0; i < zones.Length; i++) { double y = 45.5 + i * 52; dc.DrawRectangle(Leaf.B("#ffffff33"), null, new(16, y, w, 1)); for (int j = 0; j <= 4; j++) dc.DrawRectangle(Leaf.B("#ffffff4d"), null, new(16 + j * (w - 1) / 4, y - 3, 1, 3)); dc.DrawEllipse(Leaf.B(Mine(zones[i]) ? Leaf.Amber : Leaf.One), null, new(16 + w * Tiles.At(zones[i]).TimeOfDay.TotalDays, y + .5), 2.8, 2.8); } }); int minute = -1; if (k.Change) Leaf.Move(k.C, UIElement.OpacityProperty, 0, 1, 180);
        return new(() =>
        {
            if (DateTime.Now.Minute == minute) return; minute = DateTime.Now.Minute; for (int i = 0; i < zones.Length; i++) { var t = Tiles.At(zones[i]); time[i].Text = t.ToString("t"); if (!k.Wide) continue; int gap = t.Date.CompareTo(DateTime.Today); off[i].Text = $"{(gap > 0 ? Lang.S("Tomorrow") + " · " : gap < 0 ? Lang.S("Yesterday") + " · " : "")}UTC{(t.Offset < TimeSpan.Zero ? "−" : "+")}{t.Offset:h\\:mm}".Replace(":00", ""); } lines.InvalidateVisual();
        });
    }

    // ------------------------------------------------------------ shortcuts
    static Face Keys(Leaf k)
    {
        void Hide() { Scenes.Flip(); k.Host.Rebuild(); } (string icon, string name, string full, Action go, bool on)[] all = [("timer", "Focus", "Focus", Tiles.Toggle, Focus.On), ("eye", "Private", "Private mode", Hide, Scenes.Current == "Presentation"), ("shot", "Capture", "Capture", () => k.Go("capture"), false), ("mic", "Call check", "Call check", () => Drawer.For(k.Host.Screen).Show("sound", 3), false)];
        double w = k.Wide ? 67.25 : 87.5, h = k.Wide ? 96 : 56; for (int i = 0; i < 4; i++)
        {
            var (icon, name, full, go, on) = all[i]; var glyph = Ui.Icon(icon, 20); glyph.HorizontalAlignment = HorizontalAlignment.Center; var t = Ui.Text(name, 12, 600); t.HorizontalAlignment = HorizontalAlignment.Center; var b = Ui.Button(Ui.Column(k.Wide ? 12 : 4, glyph, t), full + (on ? ", on" : ""), go, "#ffffff0d", 12, new(2)); double x = 16 + (k.Wide ? i : i % 2) * (w + 8), y = 16 + (k.Wide ? 0 : i / 2) * (h + 8); k.Put(b, x, y, w, h); var push = new TranslateTransform(); b.RenderTransform = push;
            void Down(double to, double ms) { if (!Comfort.Still) push.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); } b.PreviewMouseLeftButtonDown += (_, _) => Down(1.6, 60); b.PreviewMouseLeftButtonUp += (_, _) => Down(0, 180); b.MouseLeave += (_, _) => Down(0, 180);
            if (on) { var index = k.Put(new Rectangle { Fill = Ui.B(Leaf.Amber), RadiusX = .8, RadiusY = .8, IsHitTestVisible = false }, x + w / 2 - 8, y + h - 5, 16, 1.6); if (k.Change) Leaf.Move(index, FrameworkElement.WidthProperty, 0, 16, 140); }
        }
        var line = Ui.Sides(Ui.Row(8, Ui.Icon("cmd", 14, Leaf.B(Leaf.Three)), Ui.Text("Run a command…", 12, 400, .8)), Ui.Icon("right", 12, Leaf.B(Leaf.Three))); var run = Ui.Button(line, "Open commands", () => k.Go("commands"), "#ffffff08", 9, new(9, 0, 8, 0)); run.HorizontalContentAlignment = HorizontalAlignment.Stretch; k.Put(run, 16, k.Wide ? 128 : 143, k.W - 32, k.Wide ? 34 : 28); return new(() => { });
    }
}
