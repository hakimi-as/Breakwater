using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>How long one can work before the next thing that has a time.</summary>
static class FreeTime
{
    public const int Spare = 5, Least = 5, Most = 90;
    /// <summary>Whole minutes until then, and the session that fits with five to spare. 0 when none does.</summary>
    public static (int free, int fits) Plan(DateTimeOffset now, DateTimeOffset next) { int free = Math.Max(0, (int)(next - now).TotalMinutes), fits = Math.Min(Most, free - Spare); return (free, fits < Least ? 0 : fits); }
    /// <summary>The first of the planner's entries that has yet to begin and the next prayer. Whole days hold nothing up.</summary>
    public static (string name, DateTimeOffset at, bool prayer)? Next(DateTimeOffset now, IEnumerable<Entry> plan, Prayer.Time? prayer)
    {
        var e = plan.Where(e => !e.AllDay && e.Start > now).MinBy(e => e.Start); return e != null && (prayer == null || e.Start <= prayer.At) ? (e.Title, e.Start, false) : prayer != null ? (prayer.Name, prayer.At, true) : null;
    }
    public const int Near = 45, Close = 5;
    /// <summary>Minutes until something, if it is near enough to be worth a place in the top bar.</summary>
    public static int? Soon(DateTimeOffset now, DateTimeOffset at) { double m = (at - now).TotalMinutes; return m > 0 && m <= Near ? (int)Math.Ceiling(m) : null; }
    public static (string name, DateTimeOffset at, bool prayer)? Next(DateTimeOffset now) { var d = now.LocalDateTime; return Next(now, Planner.On(d).Concat(Planner.On(d.AddDays(1))), Store.Saved.Zone == null ? null : Prayer.Next(now)); }
}

/// <summary>A part of the song that repeats. Some players only say every few seconds where they are, so for that long after a jump our own count stands.</summary>
static class Loop
{
    public const double Least = 2, Past = 2.5;
    static readonly DispatcherTimer beat = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(80) }; static string song = ""; static double from, to, jumped = -99; static bool half, sure = true;
    public static event Action? Changed;
    /// <summary>Both ends are set.</summary>
    public static bool On => beat.IsEnabled; public static bool Half => half;
    public static (double from, double to) Ends => (from, to);
    static Loop() => beat.Tick += (_, _) => Look();
    static string Key(Track t) => t.AppId + "\n" + t.Title + "\n" + t.Artist;
    /// <summary>One end, or a line with a beginning and an end. The second one closes the part, whichever way round they were chosen.</summary>
    public static void Mark(double a, double b)
    {
        if (Media.Now is not { CanSeek: true } t) { App.Notice("This player can't repeat a part."); return; }
        if (On || !half || song != Key(t)) { Clear(); (from, to, half, song) = (a, b, true, Key(t)); Changed?.Invoke(); App.Notice("Start set. Shift-click where it ends."); return; }
        (from, to) = Join((from, to), (a, b)); if (to - from < Least) { to = from; App.Notice("Choose a longer part."); return; } half = false; sure = true; beat.Start(); Changed?.Invoke(); double here = Where(t); if (here < from || here > to) Jump();
    }
    public static (double, double) Join((double a, double b) x, (double a, double b) y) => (Math.Min(x.a, y.a), Math.Max(x.b, y.b));
    public static void Clear() { bool was = On || half; beat.Stop(); half = false; sure = true; if (was) Changed?.Invoke(); }
    /// <summary>The user went somewhere in the song. Outside the part, that ends the repeating.</summary>
    public static void Sought(double at) { if (On && (at < from - 1 || at > to + 1)) Clear(); else if (On) { sure = true; jumped = -99; } }
    /// <summary>-1 before the end, 0 at it, 1 so far past that someone must have gone there.</summary>
    public static int Due(double here, double to) => here < to ? -1 : here <= to + Past ? 0 : 1;
    static double Where(Track t)
    {
        double here = t.Here.TotalSeconds; if (sure) return here; double gone = Activity.Clock - jumped, guess = from + (t.Playing ? gone : 0); if (Math.Abs(here - guess) < 1.2 || gone > Replay.Waits) { sure = true; return here; } return guess;
    }
    static async void Jump() { jumped = Activity.Clock; sure = false; if (!await Media.Jump(TimeSpan.FromSeconds(from)) && On) { Clear(); App.Fail("Couldn't change playback position."); } }
    static void Look()
    {
        if (Media.Now is not { } t || Key(t) != song) { Clear(); return; } switch (Due(Where(t), to)) { case 0: if (t.Playing) Jump(); break; case 1: Clear(); break; }
    }
    /// <summary>Two marks and the light between them, over the slider of the song.</summary>
    public static FrameworkElement Marks(Slider bar)
    {
        Ink ink = null!; ink = new(dc =>
        {
            if (!On && !half || Media.Now is not { } t || Key(t) != song || Scenes.Private) return; const double e = 5.5; double w = ink.ActualWidth - e * 2, h = ink.ActualHeight; double X(double s) => e + w * M.Clamp((s - t.Start.TotalSeconds) / Math.Max(1, bar.Maximum));
            if (On) dc.DrawRectangle(Ui.B("#ffd08a38"), null, new(X(from), h / 2 - 4, Math.Max(1, X(to) - X(from)), 8)); foreach (var s in half ? new[] { from } : [from, to]) dc.DrawRoundedRectangle(Ui.B(Leaf.Amber), null, new(X(s) - .8, h / 2 - 7, 1.6, 14), .8, .8);
        }) { IsHitTestVisible = false }; void Again() => ink.InvalidateVisual(); ink.Loaded += (_, _) => { Changed -= Again; Changed += Again; }; ink.Unloaded += (_, _) => Changed -= Again; return ink;
    }
}

/// <summary>A month of days. When it changes, the days both months show slide to their new places and the others come in row by row.</summary>
sealed class MonthGrid
{
    Dictionary<DateTime, (int col, int row)> was = []; DateTime shown; long at;
    /// <summary>The first day that is shown, and how many rows it takes.</summary>
    public static (DateTime first, int rows) Span(DateTime month, DayOfWeek start) { int pad = ((int)month.DayOfWeek - (int)start + 7) % 7; return (month.AddDays(-pad), (pad + DateTime.DaysInMonth(month.Year, month.Month) + 6) / 7); }
    public Grid Make(DateTime month, double tall, double size, Func<DateTime, int>? due = null)
    {
        var f = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat; var (first, rows) = Span(month, f.FirstDayOfWeek); var today = DateTime.Today; long now = Environment.TickCount64; bool moves = shown != default && shown != month && !Comfort.Still, quick = moves && now - at < 260; int way = Math.Sign((month - shown).Ticks); var had = was; was = []; if (shown != month) at = now; shown = month;
        TextBlock Cell(string s, double o) => new() { Text = s, FontSize = size, Opacity = o, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; var cells = new List<UIElement>(); for (int i = 0; i < 7; i++) cells.Add(Cell(f.ShortestDayNames[((int)f.FirstDayOfWeek + i) % 7], .65)); var days = new List<(Border b, DateTime d, int col, int row)>();
        for (int i = 0; i < rows * 7; i++) { var d = first.AddDays(i); int n = due?.Invoke(d) ?? 0; bool mine = d.Month == month.Month; var b = new Border { Height = tall, CornerRadius = new(tall / 2), Background = d == today ? Ui.B("#ffd08a40") : n > 0 && mine ? Ui.B("#ffffff1c") : null, Child = Cell(d.Day.ToString(), mine ? 1 : .3), ToolTip = n > 0 ? $"{n} due" : null }; if (!mine) AutomationProperties.SetIsOffscreenBehavior(b, IsOffscreenBehavior.Offscreen); was[d] = (i % 7, i / 7); days.Add((b, d, i % 7, i / 7)); cells.Add(b); }
        var g = Ui.Grid(7, 3, [.. cells]); if (!moves) return g; if (quick) { g.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(.35, 1, TimeSpan.FromMilliseconds(120)) { FillBehavior = FillBehavior.Stop }); return g; }
        var ease = new CubicEase(); g.Loaded += (_, _) =>
        {
            double w = g.ActualWidth / 7, h = tall + 3; foreach (var (b, d, col, row) in days)
            {
                var t = new TranslateTransform(); b.RenderTransform = t; bool both = had.TryGetValue(d, out var o); double dx = both ? (o.col - col) * w : 0, dy = both ? (o.row - row) * h : 12 * way; int wait = both ? 0 : 40 + 22 * (way > 0 ? row : rows - 1 - row), ms = both ? 300 : 170;
                void Go(DependencyProperty p, double a) { if (a != 0) t.BeginAnimation(p, new DoubleAnimation(a, 0, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(wait), EasingFunction = ease, FillBehavior = FillBehavior.Stop }); } Go(TranslateTransform.XProperty, dx); Go(TranslateTransform.YProperty, dy); if (both) { System.Windows.Controls.Panel.SetZIndex(b, 1); continue; }
                b.Opacity = 0; b.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(wait) });
            }
        }; return g;
    }
}

/// <summary>The sign for sound turns from what made it into what makes it now: a speaker, headphones or earbuds.</summary>
static class Silhouette
{
    const int N = 40;
    // For each sign, which of its strokes becomes what: the first hand-held part, the second one, and the arc over them. Earbuds have no arc.
    static readonly Dictionary<string, int[]> parts = new() { ["sound"] = [0, 1, 2], ["phones"] = [1, 2, 0], ["pods"] = [0, 1, -1] };
    public static bool Can(string a, string b) => a != b && parts.ContainsKey(a) && parts.ContainsKey(b);
    /// <summary>Every stroke as the same number of points, evenly along it.</summary>
    public static Point[]?[] Strokes(string sign)
    {
        var flat = Geometry.Parse(Ui.PathOf(sign)).GetFlattenedPathGeometry(.02, ToleranceType.Absolute); var all = flat.Figures.Select(f => { var p = new List<Point> { f.StartPoint }; foreach (var s in f.Segments) if (s is PolyLineSegment l) p.AddRange(l.Points); else if (s is LineSegment o) p.Add(o.Point); if (f.IsClosed) p.Add(f.StartPoint); return Even(p); }).ToArray(); return [.. parts[sign].Select(i => i < 0 ? null : all[i])];
    }
    static Point[] Even(List<Point> p)
    {
        var far = new double[p.Count]; for (int i = 1; i < p.Count; i++) far[i] = far[i - 1] + (p[i] - p[i - 1]).Length; var o = new Point[N]; int k = 1; for (int i = 0; i < N; i++) { double d = far[^1] * i / (N - 1); while (k < p.Count - 1 && far[k] < d) k++; double len = far[k] - far[k - 1]; o[i] = len < 1e-9 ? p[k] : p[k - 1] + (p[k] - p[k - 1]) * M.Clamp((d - far[k - 1]) / len); } return o;
    }
    /// <summary>The same stroke, drawn from whichever end or point lies nearest to the other one, so that nothing turns inside out.</summary>
    public static Point[] Match(Point[] a, Point[] b)
    {
        Point[] best = b; double least = double.MaxValue; bool ring = (b[0] - b[^1]).Length < .01; if (!ring && (a[0] - a[^1]).Length > .01) return b; foreach (var c in new[] { b, [.. b.Reverse()] }) for (int s = 0; s < (ring ? N - 1 : 1); s++) { Point At(int i) => ring ? i == N - 1 ? c[s] : c[(i + s) % (N - 1)] : c[i]; double sum = 0; for (int i = 0; i < N && sum < least; i++) sum += (a[i] - At(i)).LengthSquared; if (sum < least) { least = sum; best = [.. Enumerable.Range(0, N).Select(At)]; } } return best;
    }
    /// <summary>Puts the new sign up. The way there is a picture; what stays is the ordinary icon.</summary>
    public static void Turn(Border host, string from, string to, double size)
    {
        var icon = Ui.Icon(to, size); if (Comfort.Still || from == "" || from == to) { host.Child = icon; return; } if (!Can(from, to)) { host.Child = icon; icon.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(100))); return; }
        var a = Strokes(from); var b = Strokes(to); for (int i = 0; i < 3; i++) if (a[i] is { } x && b[i] is { } y) b[i] = Match(x, y); double born = -1, q = 0; Ink ink = null!; ink = new(dc =>
        {
            dc.PushTransform(new ScaleTransform(size / 24, size / 24)); for (int i = 0; i < 3; i++)
            {
                if (a[i] == null && b[i] == null) continue; double part = a[i] == null ? q : b[i] == null ? 1 - q : 1; var pa = a[i] ?? b[i]!; var pb = b[i] ?? a[i]!; int n = Math.Max(2, (int)(N * part)), skip = (N - n) / 2; var g = new StreamGeometry(); using (var o = g.Open()) for (int j = skip; j < skip + n; j++) { var p = pa[j] + (pb[j] - pa[j]) * q; if (j == skip) o.BeginFigure(p, false, false); else o.LineTo(p, true, true); }
                dc.DrawGeometry(null, new Pen(System.Windows.Documents.TextElement.GetForeground(host), 1.85) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, g);
            } dc.Pop();
        }) { Width = size, Height = size, IsHitTestVisible = false }; host.Child = ink; Frame.Run((_, now) => { if (host.Child != ink) return false; if (born < 0) born = now; double t = (now - born) / .34; if (t >= 1) { host.Child = icon; return false; } q = M.Ease(t); ink.InvalidateVisual(); return true; });
    }
}

/// <summary>Two panes of dark glass that meet over something that has already been hidden, and shrink into a lock. The other way they only open.</summary>
sealed class Shutter : FrameworkElement
{
    readonly bool closes; readonly double wait; double born = -1, t; readonly Geometry sign = Geometry.Parse(Ui.PathOf("lock"));
    Shutter(bool closes, double wait) { (this.closes, this.wait) = (closes, wait); IsHitTestVisible = false; }
    /// <summary>Over what a surface shows. The grid must already hold the safe content.</summary>
    public static void Over(Grid host, bool closes, double wait)
    {
        foreach (var old in host.Children.OfType<Shutter>().ToArray()) host.Children.Remove(old); if (Comfort.Still || Comfort.Saver || Comfort.HighContrast) return; var s = new Shutter(closes, wait); if (host.ColumnDefinitions.Count > 1) SetColumnSpan(s, 9); if (host.RowDefinitions.Count > 1) SetRowSpan(s, 9); System.Windows.Controls.Panel.SetZIndex(s, 99); host.Children.Add(s);
        Frame.Run((_, now) => { if (s.born < 0) s.born = now; s.t = now - s.born - wait; bool on = s.t < (closes ? 1.05 : .24); s.InvalidateVisual(); if (!on) host.Children.Remove(s); return on; });
    }
    private static void SetColumnSpan(UIElement e, int n) => Grid.SetColumnSpan(e, n); private static void SetRowSpan(UIElement e, int n) => Grid.SetRowSpan(e, n);
    /// <summary>How far the panes are shut, 0 to 1.</summary>
    public static double Shut(double t, bool closes) => closes ? Lumen.Ramp(t, 0, .19) : 1 - Lumen.Ramp(t, 0, .22);
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, p = Shut(t, closes); if (w < 1 || h < 1 || p <= 0) return; double half = w / 2 * p, fade = closes ? 1 - Lumen.Ramp(t, .8, 1.05) : 1; dc.PushOpacity(fade); var glass = new LinearGradientBrush(Finish.Css("#1c2126"), Finish.Css("#111518"), 90);
        dc.DrawRectangle(glass, null, new(0, 0, half, h)); dc.DrawRectangle(glass, null, new(w - half, 0, half, h)); var seam = Ui.B("#ffffff2e"); double shrink = closes ? Lumen.Ramp(t, .15, .28) : 0, tall = M.Mix(h, 18, shrink);
        if (p < 1) { dc.DrawRectangle(seam, null, new(half - 1, 0, 1, h)); dc.DrawRectangle(seam, null, new(w - half, 0, 1, h)); } else if (closes) { dc.PushOpacity(1 - Lumen.Ramp(t, .25, .34)); dc.DrawRectangle(seam, null, new(w / 2 - .5, h / 2 - tall / 2, 1, tall)); dc.Pop(); }
        double lockIn = closes ? Lumen.Ramp(t, .22, .35) : 0; if (lockIn > 0) { double k = .75 * (.8 + .2 * lockIn); dc.PushOpacity(lockIn); dc.PushTransform(new TranslateTransform(w / 2 - 12 * k, h / 2 - 12 * k)); dc.PushTransform(new ScaleTransform(k, k)); dc.DrawGeometry(null, Leaf.P("#f6f5f0", 1.85), sign); dc.Pop(); dc.Pop(); dc.Pop(); }
        double index = closes ? 16 * Lumen.Ramp(t, .3, .42) : 0; if (index > 0 && h > 40) dc.DrawRoundedRectangle(Ui.B(Leaf.Amber), null, new(w / 2 - index / 2, h / 2 + 15, index, 1.6), .8, .8); dc.Pop();
    }
}

/// <summary>Whether the PC is ready for something that has a time today. It opens only when it is asked for.</summary>
sealed class ReadyPanel : Panel
{
    public record Fact(string Icon, string Name, string Says, bool Good); Entry? entry;
    ReadyPanel(Screen32 s) : base("Desk check", s, 360, 22, new(18)) => Origin = new(.5f, 0);
    public static void Show(Screen32 s, Entry e) { var p = Get(s, x => new ReadyPanel(x)); p.entry = e; p.Launch(); }
    protected override double Left(double w) => (w - Width) / 2;
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    /// <summary>phones: the name of the headphones in use. battery: percent, or null without one.</summary>
    public static Fact[] Facts(string? phones, bool mic, bool muted, bool net, int? battery, bool plugged, bool hidden) =>
    [
        new("phones", "Headphones", phones ?? "Not connected", phones != null), new("mic", "Microphone", !mic ? "Not found" : muted ? "Muted" : "Ready", mic && !muted), new("wifi", "Internet", net ? "Connected" : "Not connected", net),
        .. battery is { } b ? [new Fact("bolt", "Battery", $"{b}%" + (plugged ? ", " + Lang.S("plugged in") : ""), plugged || b >= 30)] : Array.Empty<Fact>(), new("lock", "Private mode", hidden ? "On" : "Off", true)
    ];
    protected override UIElement Build()
    {
        var o = Devices.Now; bool head = o is { Head: true }; Native.GetSystemPowerStatus(out var p); int? battery = p.Flag == 128 || p.Percent > 100 ? null : p.Percent; var all = Facts(head ? DevicesPanel.Called(o!) : null, Audio.Mic.Ok, Audio.Mic.Muted, System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable(), battery, p.Ac == 1, Scenes.Private);
        Action[] go = [() => Drawer.For(Screen).Show("bt", 0, this), () => Drawer.For(Screen).Show("sound", 1, this), () => Drawer.For(Screen).Show("wifi", 0, this), .. battery != null ? [() => Drawer.For(Screen).Show("battery", 0, this)] : Array.Empty<Action>(), Scenes.Flip]; int bad = all.Count(f => !f.Good);
        var rows = all.Select((f, i) => { var sign = Ui.Icon(f.Good ? "check" : "warn", 16, Ui.B(f.Good ? "#9be5d6" : "#ffd08a")); if (f.Icon == "lock") sign = new Border { Width = 16 }; var b = Ui.Button(Ui.Sides(Ui.Row(12, Ui.Icon(f.Icon, 18), Ui.Text(f.Name, 13.5)), Ui.Row(10, Ui.Data(Lang.S(f.Says), 12.5, 400, .78), sign)), $"{Lang.S(f.Name)}, {Lang.S(f.Says)}", go[i], "#ffffff0c", 12, new(12, 0, 12, 0)); b.Height = 44; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; return (UIElement)b; }).ToArray();
        return Ui.Column(12, Ui.Title("Desk check", bad == 0 ? "All ready" : bad == 1 ? "1 thing to look at" : string.Format(Lang.S("{0} things to look at"), bad)), Ui.Data(entry == null || Scenes.Private ? Lang.S("Private") : $"{entry.When} · {entry.Title}", 13, 400, .8), Ui.Column(6, rows));
    }
}
