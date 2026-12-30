using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path_ = System.Windows.Shapes.Path;
using Windows.UI.Composition;
namespace Breakwater;

/// <summary>A Home card as small as the dock needs it. The dock paints it, and a widget in the hand turns into it.</summary>
static class Compact
{
    public const double Tall = 64, Round = 16;
    /// <summary>What can stand on the dock, in its order. Music does so as the player.</summary>
    public static readonly int[] Order = [1, 2, 4];
    public static double Wide(int id) => id switch { 1 => 112, 2 => 116, 4 => 116, _ => DockBar.Song };
    public static bool Takes(int id) => Order.Contains(id) || id == 0 && Media.Now != null;
    static bool Soon => Prayer.Next(DateTimeOffset.Now) is { } p && p.At - DateTimeOffset.Now < TimeSpan.FromMinutes(5);
    static double Part => Focus.On ? M.Clamp(Focus.Left / Focus.Length) : 1;
    static string State => Lang.S(!Focus.On ? Focus.Kinds[Focus.Kind] : Focus.Paused ? "Paused" : Focus.Kind == 0 ? "Focusing" : Focus.Kinds[Focus.Kind]);
    public static (string big, string small) Say(int id) => id == 4 ? (Tiles.Time(Focus.Left), State) : id == 1 && Weather.Now == null ? ("–", Tiles.Say(1).small) : Tiles.Say(id);
    /// <summary>Changes when the picture does.</summary>
    public static string Key(int id) => $"{Say(id)}{Comfort.HighContrast}" + (id == 1 ? $"{Weather.Now?.Day}" : id == 2 ? $"{Soon}" : id == 4 ? $"{Focus.On}{Focus.Paused}" : "");

    static Path_ Shape(string d, string css, string? line = null, double w = 0) => new() { Data = Geometry.Parse(d), Fill = line == null ? Ui.B(css) : null, Stroke = line == null ? null : Ui.B(line), StrokeThickness = w, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
    /// <summary>The sky now, 30 by 30: sun or moon, and what is in front of it.</summary>
    public static FrameworkElement Sky()
    {
        var c = new Canvas { Width = 30, Height = 30 }; if (Weather.Now is not { } w) { c.Children.Add(Ui.Icon("sun", 26)); return c; } bool clear = w.Sky == "Clear", part = w.Sky == "Partly cloudy";
        if (clear || part)
        {
            double r = clear ? 10 : 7.5, x = clear ? 15 : 19, y = clear ? 15 : 10; var glow = Finish.Css(w.Day ? "#ffd88a" : "#c9d2ff"); c.Children.Add(new Ellipse { Width = 30, Height = 30, RenderTransform = new TranslateTransform(x - 15, y - 15), Fill = new RadialGradientBrush(Color.FromArgb(110, glow.R, glow.G, glow.B), Color.FromArgb(0, glow.R, glow.G, glow.B)) });
            if (w.Day) c.Children.Add(new Ellipse { Width = 2 * r, Height = 2 * r, RenderTransform = new TranslateTransform(x - r, y - r), Fill = new LinearGradientBrush(Finish.Css("#fff3c4"), Finish.Css("#ffb765"), 90) });
            else { var moon = Shape("M8 2A10 10 0 1 0 18 13 8.6 8.6 0 0 1 8 2Z", "#edf0ff"); double s = r / 10; moon.RenderTransform = new MatrixTransform(s, 0, 0, s, x - 8.5 * s, y - 11 * s); c.Children.Add(moon); }
        }
        if (clear) return c; if (w.Sky == "Fog") { c.Children.Add(Shape("M6 9H22M3 15H27M8 21H24", "", "#dbe3f0", 2.4)); return c; }
        double down = part ? 5 : w.Sky == "Cloudy" ? 0 : -4; var cloud = Shape("M8 23A5.5 5.5 0 0 1 8 12 7.5 7.5 0 0 1 22 11.5 5.8 5.8 0 0 1 22 23Z", "#e9eefb"); cloud.RenderTransform = new TranslateTransform(0, down); c.Children.Add(cloud);
        if (w.Sky == "Snow") c.Children.Add(Shape("M9 24V24.1M15 27V27.1M21 24V24.1", "", "#ffffff", 2.8)); else if (w.Sky == "Thunderstorm") c.Children.Add(Shape("M16 17 11.5 24H15L13.5 29.5 19.5 22H15.8L18 17Z", "#ffd36b")); else if (w.Sky.Contains("ain") || w.Sky == "Drizzle") c.Children.Add(Shape("M10 22.5 8.5 26.5M16 22.5 14.5 26.5M22 22.5 20.5 26.5", "", "#8cc4ff", 1.9));
        return c;
    }
    static FrameworkElement Ring()
    {
        bool rest = Focus.On && Focus.Paused; var ink = Comfort.HighContrast ? SystemColors.HighlightBrush : Ui.B(rest ? "#caced3" : "#ffcb78"); const double c = 16, r = 14.8; double part = Part; Geometry g = new EllipseGeometry(new(c, c), r, r);
        if (part < .9999) { double a = part * Math.PI * 2; var s = new StreamGeometry(); using (var o = s.Open()) { o.BeginFigure(new(c, c - r), false, false); if (part > .001) o.ArcTo(new(c + r * Math.Sin(a), c - r * Math.Cos(a)), new(r, r), 0, part > .5, SweepDirection.Clockwise, true, false); } g = s; }
        var icon = Ui.Icon(Focus.On && !Focus.Paused ? "pause" : "play", 14, Comfort.HighContrast ? SystemColors.WindowTextBrush : null); icon.HorizontalAlignment = HorizontalAlignment.Center; icon.VerticalAlignment = VerticalAlignment.Center;
        return new Grid { Width = 32, Height = 32, Children = { new Ellipse { Stroke = Ui.B("#ffffff2e"), StrokeThickness = 1.8 }, new Path_ { Data = g, Stroke = ink, StrokeThickness = 2.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }, icon } };
    }
    /// <summary>The middle of its ground, for the glass of a widget that turns into it.</summary>
    public static string Tone(int id) => id switch { _ => "#111518e8" };
    /// <summary>Two layers, so a widget can fade them apart: the ground, which stretches, and what is on it, at its own size.</summary>
    public static Grid Face(int id, double f)
    {
        bool hc = Comfort.HighContrast; if (id == 0 && Media.Now is { } t) { var song = Player.Face(t, 248, Tall * f, false); song.HorizontalAlignment = HorizontalAlignment.Center; return new Grid { Children = { new Border(), song } }; }
        var ground = new Grid { Children = { new Border { CornerRadius = new(Round * f), Background = hc ? SystemColors.WindowBrush : null, BorderThickness = new(hc ? 1 : 0), BorderBrush = SystemColors.WindowTextBrush } } };       // the strip itself is the ground
        var (big, small) = Say(id); FrameworkElement art = id == 1 ? Sky() : id == 4 ? Ring() : new Viewbox { Width = 22, Height = 22, Child = Shape("M8 2A10 10 0 1 0 18 13 8.6 8.6 0 0 1 8 2Z", "#ffdba4") }; art.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(art, Dock.Left);
        var one = Ui.Data(big, id == 2 ? 15 : 17, 600); var two = Ui.Data(small, 11.5, 500); one.Foreground = hc ? SystemColors.WindowTextBrush : Ui.B("#f6f5f0"); two.Foreground = hc ? SystemColors.WindowTextBrush : Ui.B(id == 2 && Soon ? "#ffcb78" : "#caced3"); one.TextTrimming = two.TextTrimming = TextTrimming.CharacterEllipsis; System.Windows.Documents.Typography.SetNumeralAlignment(one, FontNumeralAlignment.Tabular);
        var words = Ui.Column(0, one, two); words.VerticalAlignment = VerticalAlignment.Center; words.Margin = new(id == 1 ? 7 : 8, 0, 0, 0);
        var on = new DockPanel { Width = Wide(id) - 20, Height = Tall - 6, Children = { art, words }, LayoutTransform = new ScaleTransform(f, f), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; return new Grid { Children = { ground, on } };
    }
}

/// <summary>A place on the dock for one widget.</summary>
sealed class Slot
{
    public int Id; public readonly SpriteVisual Line = Compose.C.CreateSpriteVisual(), Face = Compose.C.CreateSpriteVisual(), Hole = Compose.C.CreateSpriteVisual(); public Button Pad = null!; public string Key = "";
    /// <summary>Room is how much of its width the shelf has made.</summary>
    public Spring Room = new(0), Shift = new(0), Press = new(1), Empty = new(0);
}

sealed partial class DockBar
{
    readonly List<Slot> slots = []; readonly DispatcherTimer read = new(DispatcherPriority.Input) { Interval = TimeSpan.FromSeconds(5) }, unfold = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(80) };
    /// <summary>aim: a widget that would land here, and has its place kept. carry: the one that is in the hand or in flight.</summary>
    int aim = -1, carry = -1; double shelf; Widget? falling; Rect fallAt;
    /// <summary>The one dock that holds widgets.</summary>
    public bool Carries;
    public double Fit => Strip / Compact.Tall; double Strip => dh - 8;
    double Span(int id) => Math.Round(Compact.Wide(id) * Fit * k) / k;
    /// <summary>What the strip takes beside the icons, the gap before it included.</summary>
    const double Frame_ = Between + 2 * Inside; double Room { get { double on = extra.X + shelf; return on + Frame_ * M.Clamp(on / 60); } } double RoomTo { get { double on = extra.Target + slots.Where(s => s.Room.Target > 0).Sum(s => Span(s.Id)); return on > 0 ? on + Frame_ : 0; } } double IconsTo => u * (Lens.Ends + Lens.Pitch * tiles.Count);
    /// <summary>The width of everything once it has come to rest.</summary>
    public double RestWide => IconsTo + RoomTo;
    /// <summary>What the icons and the widgets leave of the screen's width.</summary>
    public double Free => w - IconsTo - Frame_ - slots.Where(s => s.Room.Target > 0).Sum(s => Span(s.Id));
    /// <summary>The player is wanted here, whether or not there is room for it.</summary>
    public bool Sings; public int Stands => slots.Count(s => s.Room.Target > 0);
    /// <summary>Icons and widgets shrink together until the shelf keeps 72 DIPs on both sides.</summary>
    double Shrunk(double side) { var ids = Ids; return Math.Min(side, Math.Floor(Share(w, tiles.Count, ids, Sings && ids.Length > 0) * k) / k); }
    int[] Ids => [.. slots.Where(s => s.Room.Target > 0).Select(s => s.Id)];
    /// <summary>How many icons stand here before the rest goes into the folder. Someone who chose smaller ones gets more of them.</summary>
    int Limit { get { var ids = Ids; return Most(w, Math.Min(40, Side(Store.Now, w, screen.Bounds.H / k, k, 11)), ids, Sings && ids.Length > 0); } }
    public static int Most(double w, double least, int[] ids, bool sings) { double wide = ids.Sum(Compact.Wide) / Compact.Tall; return Math.Max(6, (int)Math.Floor(((w - 144 - (sings ? Song : 0) - (ids.Length > 0 ? Frame_ : 0) - 16 * wide) / least - Lens.Ends - wide) / Lens.Pitch)); }
    /// <summary>Not below 40: from there on the player gives up its room first, and only then the icons go on.</summary>
    public static double Share(double w, int icons, int[] ids, bool sings)
    {
        double wide = ids.Sum(Compact.Wide) / Compact.Tall; double Fits(double room) => (room - (ids.Length > 0 ? Frame_ : 0) - 16 * wide) / (Lens.Ends + Lens.Pitch * icons + wide);
        double all = Fits(w - 144 - (sings ? Song : 0)); return all >= 40 ? all : Math.Max(16, Math.Min(40, Fits(w - 40)));
    }
    /// <summary>Makes the places match the settings, and the widget that is over the dock.</summary>
    public void Stock(bool now = false)
    {
        if (disposed || !Carries) return; int[] want = Store.Now.NotchHome && !Scenes.Private ? [.. Compact.Order.Where(id => id == aim || id != carry && Store.Now.WidgetsDocked.Contains(id))] : []; bool change = false;
        foreach (var id in want.Where(id => slots.All(s => s.Id != id))) { slots.Add(Make(id)); change = true; } slots.Sort((a, b) => Array.IndexOf(Compact.Order, a.Id) - Array.IndexOf(Compact.Order, b.Id));
        foreach (var s in slots) { double to = want.Contains(s.Id) ? 1 : 0; if (s.Room.Target != to) { s.Room.Target = to; change = true; } if (now) s.Room.Snap(to); s.Empty.Target = s.Id == aim ? 1 : 0; s.Pad.IsEnabled = to > 0 || s.Id == carry; }       // a button that is switched off lets go of the pointer
        if (slots.Count > 0) read.Start(); else read.Stop(); if (change) { Restyle(Touch.Size); App.Shell?.Song(); } Fill();
    }
    Slot Make(int id)
    {
        var s = new Slot { Id = id }; row.Children.InsertAtTop(s.Hole); row.Children.InsertAtTop(s.Face); row.Children.InsertAtTop(s.Line); s.Line.Brush = Line; s.Line.Opacity = s.Hole.Opacity = s.Face.Opacity = 0; s.Pad = Ui.Button("", Boards.Widgets[id], () => Use(id)); Ui.SetHover(s.Pad, Ui.B("#ffffff12")); Ui.SetRound(s.Pad, new(10)); s.Pad.FocusVisualStyle = (Style)Application.Current.FindResource("Inset"); keys.Children.Add(s.Pad);
        s.Pad.PreviewMouseLeftButtonDown += (_, _) => { s.Press.Target = .975; Wake(); }; s.Pad.PreviewMouseLeftButtonUp += (_, _) => { s.Press.Target = 1; Wake(); }; s.Pad.LostMouseCapture += (_, _) => { s.Press.Target = 1; Wake(); };
        s.Pad.MouseLeftButtonDown += (_, e) => e.Handled = true; s.Pad.MouseRightButtonUp += (_, e) => { e.Handled = true; Menu(); }; s.Pad.KeyDown += (_, e) => { if (e.Key == Key.Apps || (e.Key == Key.System ? e.SystemKey : e.Key) == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift) { e.Handled = true; Menu(); } };
        s.Pad.LostKeyboardFocus += (_, _) => Leave(); Widgets.Grab(s.Pad, () => Take(id), null, this); return s; void Menu() => PlacePanel.Show(screen, id, Rest(id) is { } r ? (r.X + r.Width / 2 - screen.Bounds.L) / k : w / 2, null);
    }
    void Use(int id) { if (id == 4) Breakwater.Tiles.Press(); else App.Shell?.NotchOn(screen)?.Go(Breakwater.Tiles.Opens[id]); }
    /// <summary>New pictures, only for what says something else than before.</summary>
    public void Fill()
    {
        if (disposed || slots.Count == 0) return; foreach (var s in slots)
        {
            Breakwater.Tiles.Look(s.Id); var key = $"{Compact.Key(s.Id)}{Fit:0.000}"; if (key == s.Key) continue; s.Key = key; double W = Span(s.Id), H = Strip; const double air = 10; var (big, small) = Compact.Say(s.Id); AutomationProperties.SetName(s.Pad, $"{Lang.S(Boards.Widgets[s.Id])}, {big}, {small}");
            var face = Compact.Face(s.Id, Fit); face.Margin = new(air); var bmp = Ui.Render(new Grid { Children = { face } }, k, W + 2 * air, H + 2 * air); s.Face.Brush = Compose.Brush(bmp); s.Face.Size = new(bmp.PixelWidth, bmp.PixelHeight);
            var hole = new Border { Margin = new(3, 6, 3, 6), CornerRadius = new(10), Background = Ui.B("#ffffff0f"), BorderBrush = Ui.B("#ffcb789e"), BorderThickness = new(1.6) }; bmp = Ui.Render(hole, k, W, H); s.Hole.Brush = Compose.Brush(bmp); s.Hole.Size = new(bmp.PixelWidth, bmp.PixelHeight);
        }
        dirty = true; Wake();
    }
    void Done() { if (Focus.Kind != 0 || Comfort.Still || Comfort.Saver || slots.FirstOrDefault(s => s.Id == 4) is not { } s) return; var glow = Compose.C.CreateSpriteVisual(); glow.Brush = Compose.Brush(Ui.Render(new Border { CornerRadius = new(Compact.Round * Fit), Background = Ui.B("#ffcb78") }, k, Span(4), Strip)); glow.Size = s.Hole.Size; glow.Offset = new((float)(10 * k), (float)(10 * k), 0); glow.Opacity = 0; s.Face.Children.InsertAtTop(glow); var a = Compose.C.CreateScalarKeyFrameAnimation(); a.InsertKeyFrame(0, 0); a.InsertKeyFrame(.3f, .55f); a.InsertKeyFrame(1, 0); a.Duration = TimeSpan.FromMilliseconds(350); glow.StartAnimation("Opacity", a); var end = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; end.Tick += (_, _) => { end.Stop(); s.Face.Children.Remove(glow); }; end.Start(); }

    bool Shelve(double dt)
    {
        bool still = Comfort.Still, move = falling != null; shelf = 0; for (int i = slots.Count - 1; i >= 0; i--)
        {
            var s = slots[i]; double q = still ? 200 : 1; move |= s.Room.Step(dt, 17 * q, 1, .002) | s.Shift.Step(dt, 24 * q, still ? 1 : .92, .05) | s.Press.Step(dt, 38 * q, still ? 1 : .84, .001) | s.Empty.Step(dt, 24 * q, 1, .004);
            if (s.Room is { Target: 0, Settled: true } && s.Id != carry) { row.Children.Remove(s.Face); row.Children.Remove(s.Line); row.Children.Remove(s.Hole); keys.Children.Remove(s.Pad); slots.RemoveAt(i); continue; } shelf += s.Room.X * Span(s.Id);
        }
        if (falling is { } x && Rest(x.Id) is { } at && at != fallAt) { fallAt = at; x.Place(at.X, at.Y, at.Width, at.Height); } return move;
    }
    /// <summary>Puts the widgets where the row of icons ends.</summary>
    void Seat(double drop)
    {
        double x0 = shelfRight + Between + Inside, x = x0, y = h - gap - dh + 4 + drop + 5 * (1 - Seen); void Rule(SpriteVisual v, double seen) { v.Size = new(Math.Max(1, (float)Math.Floor(k)), (float)Math.Round(36 * Fit * k)); v.Offset = new((float)Math.Round(x * k), (float)Math.Round((y + Strip / 2) * k - v.Size.Y / 2), 0); v.Opacity = (float)(M.Clamp((x - x0) / 40) * seen * Seen); }
        foreach (var s in slots)
        {
            double W = Span(s.Id), H = Strip, left = Math.Round(x * k), top = y * k; if (s.Press.X == 1) top = Math.Round(top); float p = (float)s.Press.X, seen = (float)(M.Clamp((s.Room.X - .39) / .61) * Seen); Rule(s.Line, M.Clamp(s.Room.X));
            s.Face.CenterPoint = new(s.Face.Size.X / 2, s.Face.Size.Y / 2, 0); s.Face.Scale = new(p, p, 1); s.Face.Offset = new((float)(left - Math.Round(10 * k)), (float)(top - Math.Round(10 * k)), 0); s.Face.Opacity = s.Id == carry ? 0 : seen; s.Hole.Offset = new((float)left, (float)Math.Round(y * k), 0); s.Hole.Opacity = s.Id == carry ? seen * (float)M.Clamp(s.Empty.X) : 0;
            Canvas.SetLeft(s.Pad, x + 3); Canvas.SetTop(s.Pad, y + 6); s.Pad.Width = Math.Max(1, W - 6); s.Pad.Height = Math.Max(1, H - 12); x += s.Room.X * W;
        }
        Rule(songLine, M.Clamp(extra.X / 60) * row.Opacity);
    }
    bool OnSlot => slots.Any(s => s.Pad.IsMouseOver);
    /// <summary>Where a widget stands once everything has come to rest, in pixels of the screen. Music stands where the player does.</summary>
    Rect? Rest(int id)
    {
        double all = IconsTo + RoomTo, x = (w - all) / 2 + IconsTo + Between + Inside, y = h - gap - dh + 4, W = Span(id); if (id == 0) { W = extra.Target > 0 ? extra.Target : Song; x = (w + all) / 2 - W - Inside; }
        else { foreach (var s in slots) { if (s.Id == id) break; if (s.Room.Target > 0) x += Span(s.Id); } if (slots.All(s => s.Id != id)) return null; }
        return new(glassWin.Bounds.L + Math.Round(x * k), glassWin.Bounds.T + Math.Round(y * k), Math.Round(W * k), Math.Round(Strip * k));
    }

    // ------------------------------------------------------------ a widget in the hand
    /// <summary>One is lifted off: the same tile, now a piece of its own.</summary>
    public Widget Take(int id) { var r = Rest(id); inside = engaged = false; carry = aim = id; var x = new Widget(new(id, screen.Name, 0, 0, false), screen); x.Small(true, default, true); if (r is { } at) x.Place(at.X, at.Y, at.Width, at.Height, true); x.Shown.Snap(.7); Stock(); return x; }
    /// <summary>A widget is carried at p. True while it would land on the dock, which has made room for it by then.</summary>
    public bool Offer(int id, Point32 p)
    {
        if (!Carries || !Compact.Takes(id) || Hidden) return false; double x = (p.X - glassWin.Bounds.L) / k, y = (glassWin.Bounds.B - p.Y) / k; if (carry != id) { carry = id; inside = engaged = false; Stock(); }
        if (y < 112) { if (tucked && !unfold.IsEnabled) unfold.Start(); } else { unfold.Stop(); if (y > 150 && aim < 0 && !tucked) Settle(); }
        bool on = !tucked && y < gap + dh + 24 && x > barLeft - 16 && x < barLeft + barWidth + 16; if (on != aim >= 0) { aim = on ? id : -1; Stock(); } return on;
    }
    /// <summary>It went somewhere else.</summary>
    public void Forgo() { unfold.Stop(); if (carry < 0) return; carry = aim = -1; Stock(); Arrive(700); }
    /// <summary>It flies the last bit into its place and becomes part of the dock.</summary>
    public void Land(Widget x)
    {
        unfold.Stop(); if (falling is { } old && old != x) Gone(old); carry = aim = x.Id; Tuck(false); Stock(); if (x.Id == 0) App.Shell?.Song(); falling = x; fallAt = default; x.Settle(() => { if (falling != x) return; Gone(x); Stock(); Arrive(1400); }); Wake();
        // The tile is drawn before the piece above it goes, at once: fading glass would blur it.
        void Gone(Widget o) { falling = null; carry = aim = -1; o.Leaving = true; var end = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; end.Tick += (_, _) => { end.Stop(); o.Dispose(); }; end.Start(); }
    }
}

/// <summary>Where one widget stands, for those who do not drag.</summary>
sealed class PlacePanel : Panel
{
    int id; double x; double? y; PlacePanel(Screen32 s) : base("Widget place", s, 214, 17, new(7)) { Origin = new(.5f, 1); Rise = 10; }
    /// <summary>x is the middle, in DIPs of the monitor. y: below that, or null above the dock.</summary>
    public static void Show(Screen32 s, int id, double x, double? y) { var p = Get(s, v => new PlacePanel(v)); (p.id, p.x, p.y) = (id, x, y); p.Launch(); }
    protected override double Left(double w) => M.Clamp(x - Width / 2, 8, w - Width - 8); protected override double Top(double h) => y ?? -(App.Shell?.DockOn(Screen)?.Clear ?? 90);
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    protected override UIElement Build()
    {
        var at = Widgets.Where(id); Button B(string icon, string name, Berth to, bool can = true) { var words = Ui.Row(11, Ui.Icon(icon, 16), Ui.Text(name, 13)); var b = Ui.Button(at == to ? Ui.Sides(words, Ui.Icon("check", 14)) : words, name, () => { CloseActive(); Widgets.Move(id, Screen, to); }, null, 11, new(10, 8, 10, 8)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.IsEnabled = at != to && can; return b; }
        var body = Ui.Column(1, B("backin", "Move to Home", Berth.Home), B("desk", "Move to desktop", Berth.Desktop), B("dock", "Move to dock", Berth.Dock, Compact.Takes(id))); if (at == Berth.Desktop) { var steer = Ui.Button(Ui.Row(11, Ui.Icon("arrows", 16), Ui.Text("Move with the arrow keys", 13)), "Move with the arrow keys", () => { CloseActive(); Widgets.Steer(id); }, null, 11, new(10, 8, 10, 8)); steer.HorizontalContentAlignment = HorizontalAlignment.Stretch; body.Children.Add(steer); } KeyboardNavigation.SetDirectionalNavigation(body, KeyboardNavigationMode.Cycle); return body;
    }
}
enum Berth { Home, Desktop, Dock }
