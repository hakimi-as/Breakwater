using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace Breakwater;

/// <summary>Home without boxes: one song across the top with its sleeve and record, and three columns under it.</summary>
static partial class Pages
{
    public static Border Hair(bool upright = false) => new() { Background = Ui.B("#ffffff24"), Width = upright ? 1 : double.NaN, Height = upright ? double.NaN : 1, SnapsToDevicePixels = true, IsHitTestVisible = false };
    /// <summary>The largest size at which the words still fit on their line.</summary>
    public static double Fit(string s, double room, double most, double least, int weight = 600)
    {
        for (double size = most; size > least; size -= 1) { var t = Ui.Data(s, size, weight); t.Measure(new(4000, 200)); if (t.DesiredSize.Width <= room) return size; } return least;
    }
    static T Slow<T>(T e, DependencyProperty p, double from, double to, double at, double ms) where T : IAnimatable
    {
        var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(at), EasingFunction = new CubicEase(), FillBehavior = FillBehavior.HoldEnd };
        if (at > 0) ((DependencyObject)(object)e).SetValue(p, from); e.BeginAnimation(p, a); return e;
    }

    // ------------------------------------------------------------ the sleeve and its record
    static string playing = ""; static Track? songOf, songWas; static long swapped = -9999, arrived = -9999;
    /// <summary>The cover with the record behind it, out to the right. A new song puts its record away and brings the next; a page that opens lets it slide out.</summary>
    static (Grid view, Border art) Sleeve(Track? t, double size, bool opens, double peek = .306, double round = 8)
    {
        double disc = size * .944, on = size * peek; var name = t == null ? "" : t.Title + "\n" + t.Artist; long now = Environment.TickCount64;
        if (name != playing) { swapped = -9999; if (!opens && playing != "" && name != "") { songWas = songOf; swapped = now; } playing = name; } else if (!opens && songOf is { Art: null } && t?.Art != null) arrived = now; songOf = t; double gone = now - swapped; bool swap = !opens && gone < 420, still = Comfort.Still;
        Border Cover(ImageSource? art) => new() { Width = size, Height = size, CornerRadius = new(round), HorizontalAlignment = HorizontalAlignment.Left, Background = art == null ? new LinearGradientBrush(Finish.Css("#2a2f34"), Finish.Css("#191d21"), 50) : new ImageBrush(art) { Stretch = Stretch.UniformToFill }, Child = art == null ? Ui.Icon("song", size * .26, Ui.B("#ffffff66")) : null, BorderBrush = Ui.B("#ffffff1a"), BorderThickness = new(art == null ? 1 : 0) };
        FrameworkElement Record(Track? of) { var d = Tiles.Disc(disc, of); return new Grid { Width = disc, Height = disc, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new(size + on - disc, 0, 0, 0), IsHitTestVisible = false, Children = { d }, RenderTransform = new TranslateTransform() }; }
        var art = Cover(t?.Art); var shade = new Border { Width = 14, Height = size - 8, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(size, 0, 0, 0), IsHitTestVisible = false, Background = new LinearGradientBrush(Finish.Css("#00000099"), Finish.Css("#00000000"), 0) }; var record = Record(t);
        var view = new Grid { Width = size + on, Height = size, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Children = { record, shade, art } }; var move = (TranslateTransform)record.RenderTransform; shade.Clip = new EllipseGeometry(new(size + on - disc / 2 - size, size / 2 - 4), disc / 2, disc / 2);
        if (still) return (view, art);
        // Players often send the cover a moment after the title: it fades in over the plain sleeve.
        if (now - arrived < 220 && t?.Art != null) { view.Children.Insert(2, Cover(null)); Slow(art, UIElement.OpacityProperty, 0, 1, arrived - now, 220); }
        if (opens) { Slow(move, TranslateTransform.XProperty, -on, 0, 150, 380); Slow(shade, UIElement.OpacityProperty, 0, 1, 260, 220); }
        else if (swap)
        {
            var old = Cover(songWas?.Art); var turn = new RotateTransform(0, 0, size); old.RenderTransform = turn; old.IsHitTestVisible = false; var before = Record(songWas); var slip = new TranslateTransform(); art.RenderTransform = slip; view.Children.Insert(0, before); view.Children.Add(old);
            Slow((TranslateTransform)before.RenderTransform, TranslateTransform.XProperty, 0, -on, -gone, 140); Slow(before, UIElement.OpacityProperty, 1, 0, 140 - gone, 10); Slow(turn, RotateTransform.AngleProperty, 0, -3, 80 - gone, 110); Slow(old, UIElement.OpacityProperty, 1, 0, 120 - gone, 125);
            Slow(slip, TranslateTransform.XProperty, 12, 0, 120 - gone, 125); Slow(move, TranslateTransform.XProperty, -on, 0, 205 - gone, 175); Slow(shade, UIElement.OpacityProperty, 0, 1, 260 - gone, 120);
        }
        return (view, art);
    }
    static bool Changing => !Comfort.Still && Environment.TickCount64 - swapped < 420;

    /// <summary>The whole of it takes a click; for the keyboard there is one plain button with its words.</summary>
    static Grid Opens(FrameworkElement inside, string say, Action open, double height)
    {
        inside.VerticalAlignment = VerticalAlignment.Stretch; var g = new Grid { Height = height, Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand, Tag = inside }; Point down = default; g.MouseLeftButtonDown += (_, e) => down = e.GetPosition(g); g.MouseLeftButtonUp += (_, e) => { if ((e.GetPosition(g) - down).Length < 7) { e.Handled = true; open(); } };
        var key = Ui.Button(new Border(), say, open, null, 10, new(0)); key.IsHitTestVisible = false; key.Margin = new(-8, -4, -8, -4); Ui.SetHover(key, Brushes.Transparent); g.Children.Add(key); g.Children.Add(inside); return g;
    }
    static (FrameworkElement view, Action tick, Border? art, Func<bool> held) Song(Notch n, UIElement grip, bool opens)
    {
        const double size = 144, room = 360, tall = 166; var t = Scenes.Private ? null : Media.Now; var (sleeve, art) = Sleeve(t, size, opens, 26 / 144.0, 18); sleeve.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(sleeve, Dock.Left); void Open() => n.Go("music");
        var title = t?.Title ?? Lang.S(Scenes.Private ? "Hidden" : "Ready to listen"); var name = Ui.Data(title, Fit(title, room * 1.8, 30, 21), 600); name.TextWrapping = TextWrapping.Wrap; name.LineHeight = Math.Round(name.FontSize * 34 / 30); name.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; name.MaxHeight = name.LineHeight * 2; name.Foreground = Ui.B("#f6f5f0"); name.MaxWidth = room; name.HorizontalAlignment = HorizontalAlignment.Left; name.TextTrimming = TextTrimming.CharacterEllipsis;
        var who = Ui.Data(t?.Artist ?? Lang.S(Scenes.Private ? "Presenting" : "Nothing is playing"), 15); who.Foreground = Ui.B("#ffffffb8"); who.TextTrimming = TextTrimming.CharacterEllipsis; var words = Ui.Column(2, name, who); words.VerticalAlignment = VerticalAlignment.Top;
        Action tick = () => { }; Func<bool> held = () => false; FrameworkElement foot; if (t != null) { var keys = Tiles.Keys(t, 21, 36, 8); foreach (var mid in keys.Children.OfType<Button>().Skip(1).Take(1)) { mid.Width = mid.Height = 44; Ui.SetRound(mid, new(22)); } keys.Margin = new(-8, 0, 0, 4); (var seek, tick, held) = Tiles.Seek(); foot = Ui.Column(0, keys, seek); }
        else if (Scenes.Private) foot = new Border(); else { var (does, play) = Tiles.Player(Open); foot = Cta(does, play, "pop", true); foot.HorizontalAlignment = HorizontalAlignment.Left; }
        if (Changing && t != null) { double gone = Environment.TickCount64 - swapped; var up = new TranslateTransform(); words.RenderTransform = up; Slow(words, UIElement.OpacityProperty, 0, 1, 170 - gone, 120); Slow(up, TranslateTransform.YProperty, 4, 0, 170 - gone, 120); }
        DockPanel.SetDock(foot, Dock.Bottom); var right = new DockPanel { Margin = new(28, 4, 0, 2), Children = { foot, Ui.Sides(words, grip) } }; if (grip is FrameworkElement f) f.VerticalAlignment = VerticalAlignment.Top;
        return (Opens(new DockPanel { Children = { sleeve, right } }, $"{Lang.S(Boards.Widgets[0])}, {title}", Open, tall), tick, art, held);
    }

    // ------------------------------------------------------------ a column
    static (FrameworkElement view, Action tick) Reading(Notch n, int id, UIElement grip)
    {
        const double width = 176; Tiles.Look(id); bool sky = id == 1 && Weather.Now != null; var head = Ui.Data(sky ? Store.Now.City!.Name.Split(',')[0] : Lang.S(id == 2 ? "Next prayer" : id == 4 ? "Focus" : Boards.Widgets[id]), 13, 500); head.Foreground = Ui.B("#b8bec4"); head.VerticalAlignment = VerticalAlignment.Center; head.TextTrimming = TextTrimming.CharacterEllipsis;
        Action<double>? ring = null; FrameworkElement sign;
        if (id == 4) { bool goes = Focus.On && !Focus.Paused; var go = Tiles.Round(goes ? "pause" : "play", goes ? "Pause the timer" : "Start the timer", Tiles.Toggle, 32, null, 14); (sign, ring) = Ring(40, 2.4, Ui.B("#ffd08a"), Center(go)); ((System.Windows.Shapes.Ellipse)((Grid)sign).Children[0]).Fill = null; }
        else if (id == 1) sign = new Viewbox { Width = 32, Height = 32, Child = Compact.Sky(), IsHitTestVisible = false };
        else if (id == 2) { sign = Tiles.Crescent(); sign.Width = 32; sign.Height = 28; if (Store.Now.Zone == null) sign.Opacity = .3; }
        else if (id == 10 && Tiles.Photo() is { } photo) sign = new Border { Width = 60, Height = 44, CornerRadius = new(8), Background = new ImageBrush(photo) { Stretch = Stretch.UniformToFill } };
        else sign = Ui.Icon(Boards.Glyphs[id], 22, Ui.B("#caced3"));
        double room = width - Math.Max(32, double.IsNaN(sign.Width) ? 32 : sign.Width) - 10, most = id is 1 or 4 or 9 ? 32 : 28; var a = Ui.Data("", most, 600); a.Foreground = Ui.B("#f6f5f0"); a.TextTrimming = TextTrimming.CharacterEllipsis; a.VerticalAlignment = VerticalAlignment.Bottom; a.MaxWidth = room; System.Windows.Documents.Typography.SetNumeralAlignment(a, FontNumeralAlignment.Tabular); var b = Ui.Data("", 12); b.Foreground = Ui.B("#caced3"); b.TextTrimming = TextTrimming.CharacterEllipsis;
        void Tick()
        {
            Tiles.Look(id); var (x, y) = Tiles.Say(id); if (sky && Weather.Now is { High: { } hi, Low: { } lo }) y += $"  ·  {Weather.Degrees(hi)} / {Weather.Degrees(lo)}"; if (a.Text != x) { if (a.Text.Length != x.Length || id is not (4 or 9)) a.FontSize = Fit(x, room, most, 14); a.Text = x; } if (b.Text != y) b.Text = y; ring?.Invoke(Focus.On ? Focus.Left / Focus.Length : 1);
        }
        Tick(); sign.VerticalAlignment = VerticalAlignment.Center; sign.HorizontalAlignment = HorizontalAlignment.Right; var top = Ui.Sides(head, grip); top.Height = 28; var middle = new Grid { Height = 44, Children = { a, sign } }; a.HorizontalAlignment = HorizontalAlignment.Left;
        var (n1, n2) = Tiles.Say(id); return (Opens(Ui.Column(2, top, middle, b), $"{Lang.S(Boards.Widgets[id])}, {n1} {n2}".Trim(), () => n.Go(Tiles.Opens[id]), 100), Tick);
    }
    /// <summary>What stands in a column while its widget is somewhere else.</summary>
    static FrameworkElement Away(int id, Berth berth, double height)
    {
        var back = Cta("Bring back", () => Widgets.Return(id), "backin", true); back.HorizontalAlignment = HorizontalAlignment.Left; back.Height = 32; var name = Ui.Text(Boards.Widgets[id], 13, 500); name.Foreground = Ui.B("#b8bec4"); var where = Ui.Text(berth == Berth.Dock ? "On the dock" : "On desktop", 15, 600); if (id == 0) { where.FontSize = 13; name.VerticalAlignment = where.VerticalAlignment = VerticalAlignment.Center; return new Border { Height = height, Child = Ui.Sides(Ui.Row(12, Ui.Icon("song", 18), name, where), back) }; }
        var col = Ui.Column(6, name, where, back); col.VerticalAlignment = VerticalAlignment.Center; return new Border { Height = height, Child = col };
    }
    static FrameworkElement Paired(Notch n)
    {
        var name = Ui.Text("Saved pair", 13, 500); name.Foreground = Ui.B("#b8bec4"); name.Height = 20; var low = Dim(AppPair.CanUndo ? "Undo available" : "Open side by side"); return Opens(Ui.Column(4, name, Ui.Row(8, PairIcon(AppPair.Left), PairIcon(AppPair.Right)), Ui.Text("Kiro & ChatGPT", 13, 600), low), "Kiro & ChatGPT", () => n.Go("pair"), 100);
    }
    static Grid Columns(params FrameworkElement[] of)
    {
        var g = new Grid(); for (int i = 0; i < of.Length; i++)
        {
            if (i > 0) g.ColumnDefinitions.Add(new() { Width = new(16) });
            g.ColumnDefinitions.Add(new()); Grid.SetColumn(of[i], g.ColumnDefinitions.Count - 1); g.Children.Add(of[i]);
        }
        return g;
    }
}
