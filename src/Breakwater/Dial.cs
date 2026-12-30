using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>A day to either side of now, under the clock: the amber mark stands still and time moves beneath it, with the forecast, the next prayer and the next entry of that moment. Nothing but the view moves; no clock, reminder or event is changed.</summary>
sealed class DialPanel : Panel
{
    public const double Hour = 80, Day = 24 * 60, Detent = 15; const double Rail = 112, Mid = 240;
    public static DialPanel For(Screen32 s) => Get(s, x => new DialPanel(x));
    readonly DispatcherTimer watch = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(100) }; Spring at = new(0), tick = new(0); double omega = 34, zeta = .9, gone = -1; DateTimeOffset origin; DateTimeOffset[] marks = [];
    Ink? strip; UserControl? grip; Button? back; Swap? time, date, shift, city; (Swap value, Swap note)[] facts = []; double from, grabbed; bool drag, clock;
    /// <summary>Whether the pointer rests on the clock the dial belongs to.</summary>
    public Func<bool>? Held;
    DialPanel(Screen32 s) : base("Explore time", s, 528, 22, new(24, 0, 24, 0)) { Origin = new(.9f, 0); watch.Tick += (_, _) => Watch(); }
    protected override double Left(double w) => w - Width - 16; protected override double Top(double h) => Breakwater.Rail.Height + 8;
    protected override void FocusFirst() => grip?.Focus();
    protected override void Fresh() { at.Snap(0); tick.Snap(0); gone = -1; drag = false; Weather.Look(); Prayer.Look(); Base(); watch.Start(); }
    protected override void Closed() => watch.Stop(); public override void Dispose() { watch.Stop(); base.Dispose(); }
    /// <summary>The nearest quarter of an hour from now, never more than a day away.</summary>
    public static double Snap(double minutes) => M.Clamp(Math.Round(minutes / Detent) * Detent, -Day, Day);
    /// <summary>How far that is from now, in words.</summary>
    public static string Far(double minutes) { int m = (int)Math.Abs(minutes); return m == 0 ? "" : (minutes < 0 ? "−" : "+") + (m < 60 ? $"{m} min" : m % 60 == 0 ? $"{m / 60} h" : $"{m / 60} h {m % 60} min"); }
    DateTimeOffset Chosen => origin.AddMinutes(Snap(drag ? at.X : at.Target));
    void Base()
    {
        var n = DateTimeOffset.Now; origin = n.AddTicks(-(n.Ticks % TimeSpan.TicksPerMinute)); var all = new List<DateTimeOffset>();
        for (int d = -1; d <= 1; d++) { var day = origin.AddDays(d); if (Prayer.On(day) is { } p) all.AddRange(p.Where(t => t.Name != "Syuruk").Select(t => t.At)); all.AddRange(Planner.On(day.LocalDateTime.Date).Where(e => !e.AllDay).Select(e => e.Start)); } marks = [.. all.Distinct()];
    }
    /// <summary>The first entry that begins at or after a moment, today or the day after. A whole day counts when nothing has an hour.</summary>
    public static Entry? Entry(IEnumerable<Entry> all, DateTimeOffset t) { var e = all.ToArray(); return e.Where(x => !x.AllDay && x.Start >= t).MinBy(x => x.Start) ?? e.FirstOrDefault(x => x.AllDay && x.Start.Date <= t.LocalDateTime.Date && x.End.Date > t.LocalDateTime.Date); }

    // ------------------------------------------------------------ moving
    public void Turn(double minutes) { Aim(Snap(at.Target) + minutes, 34, .9); }
    void Aim(double to, double w, double z) { (omega, zeta) = (w, z); at.Target = Snap(to); if (Comfort.Still) at.Snap(at.Target); gone = -1; Fill(); strip?.InvalidateVisual(); Wake(); }
    protected override bool Extra(double dt, double now)
    {
        double was = at.X; bool more = !drag && at.Step(dt, omega, zeta, .05); if (Crossed(was, at.X)) { tick.Snap(4); tick.Target = 0; } more |= tick.Step(dt, 26, 1, .02); strip?.InvalidateVisual(); return more;
    }
    bool Crossed(double a, double b) => a != b && !Comfort.Still && marks.Any(m => Between((m - origin).TotalMinutes, a, b));
    public static bool Between(double m, double a, double b) => a < b ? m > a && m <= b : m >= b && m < a;
    /// <summary>It goes 700 ms after the pointer has left it and the clock, unless the keyboard is in it.</summary>
    void Watch()
    {
        var n = DateTimeOffset.Now; if (n.Minute != origin.Minute && !drag) { Base(); strip?.InvalidateVisual(); } Fill();
        if (Win.IsActive || Win.IsMouseOver || drag || Held?.Invoke() == true) { gone = -1; return; } if (gone < 0) gone = Environment.TickCount64; else if (Environment.TickCount64 - gone >= 700 && Active == this) CloseActive(false);
    }
    void Press(object _, KeyEventArgs e)
    {
        bool far = (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0; double by = far ? 60 : Detent;
        switch (e.Key) { case Key.Left: Turn(-by); break; case Key.Right: Turn(by); break; case Key.Home: Aim(0, 24, .94); break; case Key.Enter when Keyboard.FocusedElement is not Button: CloseActive(false); App.Shell?.NotchOn(Screen)?.Go("planner"); break; default: return; } e.Handled = true;
    }

    // ------------------------------------------------------------ what it shows
    protected override UIElement Build()
    {
        var c = new Canvas { Width = 480, Height = 244, Background = Brushes.Transparent }; T Put<T>(T e, double x, double y) where T : UIElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); return e; }
        time = Put(new Swap(34, 500, Leaf.One, 200, 100, true), 0, 12); date = Put(new Swap(13, 400, Leaf.Two, 260, 100), 1, 55); city = Put(new Swap(13, 400, Leaf.Two, 190, 100, false, TextAlignment.Right), 290, 55); shift = Put(new Swap(13, 600, Leaf.Amber, 120, 100, false, TextAlignment.Right), 284, 23);
        back = Ui.Button(Ui.Text("Now", 13, 550), "Now", () => { Aim(0, 24, .94); grip?.Focus(); }, "#ffffff12", 12, new(0)); back.Width = 64; back.Height = 32; Put(back, 416, 15);
        strip = new Ink(Draw) { Width = 480, Height = 62, ClipToBounds = true }; grip = new UserControl { Content = new Border { Background = Brushes.Transparent, Child = strip }, Focusable = true, Cursor = Cursors.SizeWE, FocusVisualStyle = (Style?)Application.Current?.TryFindResource(SystemParameters.FocusVisualStyleKey) }; Put(grip, 0, 80); AutomationProperties.SetLiveSetting(grip, AutomationLiveSetting.Polite); AutomationProperties.SetHelpText(grip, Lang.S("Left and right move by 15 minutes"));
        grip.MouseLeftButtonDown += (_, e) => { grip.Focus(); drag = grip.CaptureMouse(); grabbed = at.X; at.Snap(at.X); from = e.GetPosition(c).X; e.Handled = true; }; grip.MouseMove += (_, e) => { if (!drag) return; double was = at.X; at.Snap(M.Clamp(grabbed - (e.GetPosition(c).X - from) / Hour * 60, -Day, Day)); if (Crossed(was, at.X)) { tick.Snap(4); tick.Target = 0; } Fill(); strip.InvalidateVisual(); Wake(); };
        void Let() { if (!drag) return; drag = false; Aim(at.X, 38, .94); } grip.MouseLeftButtonUp += (_, _) => { Let(); grip.ReleaseMouseCapture(); }; grip.LostMouseCapture += (_, _) => Let();
        facts = [.. new[] { "Weather", "Prayer", "Agenda" }.Select((n, i) => { double x = i * 164; var head = Ui.Text(n, 11.5); head.Foreground = Leaf.B(Leaf.Three); Put(head, x, 158); return (Put(new Swap(16, 600, Leaf.One, 152, 140), x, 176), Put(new Swap(12, 400, Leaf.Two, 152, 140), x, 200)); })];
        c.PreviewMouseWheel += (_, e) => { e.Handled = true; Wheel(e.Delta); }; if (!clock) { clock = true; Win.PreviewKeyDown += Press; } Fill(); return c;
    }
    public void Wheel(int delta) => Turn(Math.Sign(delta) * ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 60 : Detent));
    void Fill()
    {
        if (time == null) return; var t = Chosen; double off = (t - origin).TotalMinutes; var l = t.LocalDateTime; time.Set(l.ToShortTimeString()); date!.Set(l.ToString("dddd d MMMM", Lang.Culture)); shift!.Set(Far(off)); back!.IsEnabled = off != 0; back.Opacity = off != 0 ? 1 : .45;
        var zone = Store.Now.WidgetClocks.Select(z => TimeZoneInfo.TryFindSystemTimeZoneById(z, out var i) ? (z, i) : (z, null)).FirstOrDefault(z => z.i != null && z.i.GetUtcOffset(t) != TimeZoneInfo.Local.GetUtcOffset(t)); city!.Set(zone.i == null ? "" : $"{Tiles.City(zone.z)} {TimeZoneInfo.ConvertTime(t, zone.i):t}");
        void Say(int i, string value, string note) { facts[i].value.Set(value); facts[i].note.Set(note); }
        if (!Weather.Stale && Weather.Now?.At_(t) is { } w) Say(0, Weather.Degrees(w.Degrees), Lang.S(Weather.Sky(w.Code))); else Say(0, Lang.S("No forecast"), "");
        if (Prayer.Next(t) is { } p) Say(1, p.Name, p.At.LocalDateTime.ToShortTimeString()); else Say(1, Lang.S("No schedule"), "");
        if (Entry(Planner.On(l.Date).Concat(Planner.On(l.Date.AddDays(1))), t) is { } e) Say(2, Scenes.Private ? Lang.S("Private") : e.Title, e.When); else Say(2, Lang.S("Nothing planned"), "");
        AutomationProperties.SetName(grip!, string.Join(", ", new[] { time.Text, date.Text, shift.Text }.Concat(facts.SelectMany(f => new[] { f.value.Text, f.note.Text })).Where(s => s != "")));
    }
    /// <summary>The rail with its quarters and hours, drawn where time is now. It is painted anew only while it moves.</summary>
    void Draw(DrawingContext d)
    {
        const double y = Rail - 80; var mid = origin.AddMinutes(at.X).LocalDateTime; double X(DateTime t) => Mid + (t - mid).TotalHours * Hour; double Seen(double x) => M.Clamp(Math.Min(x, 480 - x) / 40); double dpi = VisualTreeHelper.GetDpi(Win).PixelsPerDip;
        d.DrawRectangle(Leaf.B(Leaf.Hair), null, new(0, y, 480, 1)); var q = mid.Date.AddMinutes(Math.Floor((mid - mid.Date).TotalMinutes / 15) * 15 - 195);
        for (int i = 0; i < 27; i++, q = q.AddMinutes(15))
        {
            double x = X(q); if (x < 0 || x > 480) continue; bool full = q.Minute == 0; d.PushOpacity(Seen(x)); d.DrawRectangle(Leaf.B(full ? Leaf.Two : Leaf.Three), null, new(Math.Round((x - .5) * dpi) / dpi, y - (full ? 6 : 2.5), 1, full ? 12 : 5));
            if (full) { var f = new FormattedText(q.ToShortTimeString(), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new(Ui.Font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 11.5, Leaf.B(Leaf.Three), dpi); d.DrawText(f, new(x - f.Width / 2, y + 16)); } d.Pop();
        }
        foreach (var m in marks) { double x = X(m.LocalDateTime); if (x is > 0 and < 480) { d.PushOpacity(Seen(x)); d.DrawEllipse(Leaf.B("#fff4dc"), null, new(x, y - 12), 1.8, 1.8); d.Pop(); } }
        double tall = 30 + tick.X; d.DrawRoundedRectangle(Leaf.B(Leaf.Amber), null, new(Mid - 1.2, y - tall / 2, 2.4, tall), .8, .8);
    }
    /// <summary>Words that give way to others in place.</summary>
    sealed class Swap : Grid
    {
        readonly TextBlock[] two; readonly double ms; int on; public string Text => two[on].Text;
        public Swap(double size, int weight, string ink, double wide, double ms, bool big = false, TextAlignment to = TextAlignment.Left) { this.ms = ms; Width = wide; IsHitTestVisible = false; two = [One(), One()]; two[1].Opacity = 0; foreach (var t in two) Children.Add(t); TextBlock One() { var t = Ui.Data("", size, weight); t.Foreground = Leaf.B(ink); t.TextAlignment = to; if (big) t.FontFamily = new("Segoe UI Variable Display, Segoe UI"); System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); return t; } }
        public void Set(string s) { if (two[on].Text == s) return; bool first = two[on].Text == "" && !IsLoaded; if (first) { two[on].Text = s; return; } var (old, now) = (two[on], two[on = 1 - on]); now.Text = s; Leaf.Move(old, OpacityProperty, old.Opacity, 0, ms, () => { if (two[on] != old) old.Text = ""; }); Leaf.Move(now, OpacityProperty, now.Opacity, 1, ms); }
    }
}
