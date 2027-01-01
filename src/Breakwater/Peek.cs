using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace Breakwater;

/// <summary>The lines of a song around the one being sung. One spring carries the place in the song; where a line stands, how large and how bright it is follow from that alone.</summary>
sealed class Reel : Canvas
{
    public const double Across = 472, Tall = 180, Stay = 4;
    sealed record Row(Border Box, TextBlock[] Sizes, Glow Glow);
    readonly Dictionary<int, Row> rows = []; Lyrics.Line[] lines = []; Spring at = new(-1); int live = -1, seen = -1; double until; bool jumping, can, fresh, lost;
    /// <summary>Someone looks around in the song, so it does not follow.</summary>
    public bool Browsing => seen >= 0 && !jumping; public event Action? Looked;
    public Reel()
    {
        Width = Across; Height = Tall; ClipToBounds = true; Background = Brushes.Transparent; Focusable = true; FocusVisualStyle = (Style)Application.Current.FindResource("Inset");
        KeyDown += (_, e) => { e.Handled = true; if (e.Key == Key.Up) Browse(-1); else if (e.Key == Key.Down) Browse(1); else if (e.Key == Key.Enter) Jump(seen >= 0 ? seen : live); else if (e.Key == Key.Space) _ = Media.Toggle(); else e.Handled = false; };
    }
    /// <summary>From the middle, in DIPs, for a line that many places away.</summary>
    public static double Y(double d) { double a = Math.Abs(d); return Math.Sign(d) * (a <= 1 ? 42 * a : a <= 2 ? 42 + 30 * (a - 1) : 72 + 28 * (a - 2)); }
    static readonly double[] light = [0, .46, .68, 1, .68, .46, 0];
    public static double Light(double d) { double i = Math.Clamp(d + 3, 0, 6); int a = Math.Min(5, (int)i); return M.Mix(light[a], light[a + 1], i - a); }
    /// <summary>How much of the text at 13, 15 and 19 is there. Each is drawn at its own size and never stretched.</summary>
    public static (double far, double near, double now) Sizes(double d) { double a = Math.Abs(d); return a < 1 ? (0, Lumen.Ramp(a, .2, .7), Lumen.Ramp(1 - a, .3, .8)) : (Lumen.Ramp(a - 1, .2, .7), Lumen.Ramp(2 - a, .3, .8), 0); }
    public void Update(Track t, Lyrics.Line[] l)
    {
        if (l != lines) { lines = l; seen = -1; jumping = false; fresh = true; Children.Clear(); rows.Clear(); } can = t.CanSeek; if (l.Length == 0) return;
        var here = Lyrics.Here(t); live = Lyrics.At(l, here); bool was = Browsing; if (seen >= 0 && (Activity.Clock >= until || jumping && live == seen)) { lost = jumping && live != seen; seen = -1; jumping = false; }
        Aim(); if (rows.TryGetValue(live, out var r) && l[live].Words is { } w) r.Glow.Show(Array.FindLastIndex(w, x => x.At <= here), t.Pale); if (was != Browsing) Looked?.Invoke();
    }
    void Aim()
    {
        int to = seen >= 0 ? seen : live; if (!fresh && at.Target == to) return; at.Target = to; AutomationProperties.SetName(this, to < 0 ? Lang.S("Live lyrics") : lines[to].Text);
        if (fresh || lost || Comfort.Still) { at.Snap(to); Paint(); BeginAnimation(OpacityProperty, new DoubleAnimation(fresh ? 0 : .3, 1, TimeSpan.FromMilliseconds(fresh ? 180 : lost ? 120 : 90)) { FillBehavior = FillBehavior.Stop }); fresh = lost = false; } else Frame.Run(Step);
    }
    bool Step(double dt, double now) { bool m = at.Step(dt, 25, .92, .002); Paint(); return m; }
    void Paint()
    {
        int a = Math.Max(0, (int)Math.Ceiling(at.X - 3)), b = Math.Min(lines.Length - 1, (int)Math.Floor(at.X + 3)); foreach (var i in rows.Keys.Where(i => i < a || i > b).ToArray()) { Children.Remove(rows[i].Box); rows.Remove(i); }
        for (int i = a; i <= b; i++)
        {
            if (!rows.TryGetValue(i, out var r)) { rows[i] = r = Make(i); Children.Add(r.Box); } double d = i - at.X, n = Math.Abs(d), h = n < 1 ? M.Mix(52, 32, n) : M.Mix(32, 28, Math.Min(1, n - 1)); r.Box.Height = h; SetTop(r.Box, Tall / 2 + Y(d) - h / 2);
            var (far, near, mid) = Sizes(d); r.Sizes[0].Opacity = far; r.Sizes[1].Opacity = near; r.Sizes[2].Opacity = mid; r.Box.Opacity = Comfort.HighContrast ? n < 2.5 ? 1 : 0 : Light(d);
        }
    }
    Row Make(int i)
    {
        TextBlock T(double size, int weight) { var t = Ui.Data(lines[i].Text, size, weight); t.TextAlignment = TextAlignment.Center; return t; } var now = T(20, 600); now.TextWrapping = TextWrapping.Wrap; now.LineHeight = 26; now.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; now.Measure(new(Across - 8, double.PositiveInfinity)); if (now.DesiredSize.Height > 53) { now.FontSize = 16; now.LineHeight = 21; } now.MaxHeight = now.LineHeight * 2; if (Comfort.HighContrast) now.TextDecorations = TextDecorations.Underline;
        // A line that was sung before this row was made is lit at once.
        TextBlock[] sizes = [T(14, 400), T(16, 500), now]; var g = new Grid { IsHitTestVisible = false }; foreach (var t in sizes) g.Children.Add(t); var box = new Border { Width = Across, Padding = new(4, 0, 4, 0), CornerRadius = new(9), Background = Brushes.Transparent, Child = g }; var glow = new Glow(now, lines[i].Words, i < live ? int.MaxValue : -1);
        box.MouseEnter += (_, _) => { if (can) { box.Background = Ui.B("#ffffff14"); box.Cursor = Cursors.Hand; } }; box.MouseLeave += (_, _) => { box.Background = Brushes.Transparent; box.Cursor = null; }; box.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (Keyboard.Modifiers == ModifierKeys.Shift) { double by = Store.Now.NotchLyricsShift; Loop.Mark(Math.Max(0, lines[i].At.TotalSeconds - by), i + 1 < lines.Length ? lines[i + 1].At.TotalSeconds - by : Media.Now?.Length.TotalSeconds ?? lines[i].At.TotalSeconds + 5); } else Jump(i); }; return new(box, sizes, glow);
    }
    public void Browse(int by) { if (lines.Length == 0) return; seen = Math.Clamp((seen >= 0 ? seen : Math.Max(live, 0)) + by, 0, lines.Length - 1); jumping = false; until = Activity.Clock + Stay; Aim(); Looked?.Invoke(); }
    public void Follow() { seen = -1; jumping = false; Aim(); Looked?.Invoke(); }
    /// <summary>The player says where it is only a moment later. Until then the line stays, or the view would jump back and forth.</summary>
    void Jump(int i) { if (!can || i < 0 || i >= lines.Length) return; seen = i; jumping = true; until = Activity.Clock + 1.5; Aim(); Looked?.Invoke(); Pages.SeekTo(lines[i].At); }
}

static partial class Pages
{
    /// <summary>To a line of the song, with the user's own correction taken back out.</summary>
    public static void SeekTo(TimeSpan line) { if (Media.Now is { CanSeek: true }) _ = Media.Seek(line - TimeSpan.FromSeconds(Store.Now.NotchLyricsShift) is { Ticks: > 0 } to ? to : TimeSpan.Zero); }
    /// <summary>What the singing notch grows into under the pointer.</summary>
    static PageView Sing(Notch n)
    {
        string Key() => $"sing{Media.Now != null}{Scenes.Private}"; if (Media.Now is not { } first) return new(Ui.Column(12, Head(n, "Live lyrics", ""), Say("Nothing is playing.")), Key: Key);
        var art = Ui.Cover(first.Art, 44, 10); Replay.Wear(art); var cover = Ui.Button(art, "Open the player", () => n.Go("music", "home"), null, 10, new(0)); Notch.Middle(cover); DockPanel.SetDock(cover, Dock.Left); var title = Ui.Data("", 15, 600); var who = Ui.Data("", 12, 400, .68); var words = Ui.Column(1, title, who); words.VerticalAlignment = VerticalAlignment.Center; words.Margin = new(12, 0, 10, 0); var keys = new Border { Margin = new(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(keys, Dock.Right); var home = Ui.Button(Ui.Icon("layout", 18), "Open Home", () => n.Go("home"), "#ffffff14", 18, new(0)); home.Width = home.Height = 36; home.Margin = new(6, 0, 0, 0); home.VerticalAlignment = VerticalAlignment.Center; home.ToolTip = new ToolTip { Content = Lang.S("Open Home") }; DockPanel.SetDock(home, Dock.Right); var head = new DockPanel { Height = 44, Children = { cover, home, keys, words } };
        var reel = new Reel(); var none = Ui.Text("No synced lyrics", 13, 500, .72); none.HorizontalAlignment = HorizontalAlignment.Center; var mid = new Grid { Margin = new(0, 12, 0, 8), Children = { reel, none } }; var (seek, tick, held) = Tiles.Seek(); seek.VerticalAlignment = VerticalAlignment.Center; var dot = new System.Windows.Shapes.Ellipse { Width = 5.6, Height = 5.6, VerticalAlignment = VerticalAlignment.Center }; var back = Ui.Button(Ui.Row(8, dot, Ui.Text("Return to live", 12, 550)), "Return to live", reel.Follow, "#ffffff1c", 13, new(14, 0, 14, 0)); back.Height = 26; back.HorizontalAlignment = HorizontalAlignment.Center; back.Visibility = Visibility.Collapsed; var foot = new Grid { Height = 29, Children = { seek, back } };
        void Look() { back.Visibility = reel.Browsing ? Visibility.Visible : Visibility.Collapsed; seek.Opacity = reel.Browsing ? 0 : 1; seek.IsHitTestVisible = !reel.Browsing; } reel.Looked += Look; string shown = "", song = ""; ImageSource? pic = first.Art;
        void Tick()
        {
            if (Media.Now is not { } t) return; if (song != t.Title + "\n" + t.Artist) { bool swap = song != ""; song = t.Title + "\n" + t.Artist; title.Text = t.Title; if (swap) words.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(Comfort.Still ? 90 : 180)) { FillBehavior = FillBehavior.Stop }); }
            who.Text = Tiles.Loudness ?? Replay.Word ?? t.Artist; if (pic != t.Art) { pic = t.Art; var c = Ui.Cover(t.Art, 44, 10); art.Background = c.Background; var note = c.Child; c.Child = null; art.Child = note; Replay.Wear(art); }
            var state = $"{t.Pale}{t.Playing}{t.CanPrevious}{t.CanNext}{t.CanToggle}"; if (state != shown) { shown = state; dot.Fill = new SolidColorBrush(t.Pale); int had = keys.Child is StackPanel o ? o.Children.Cast<UIElement>().ToList().FindIndex(x => x.IsKeyboardFocusWithin) : -1; var k = Tiles.Keys(t, 20, 36, 4); keys.Child = k; if (had >= 0) k.Dispatcher.BeginInvoke(() => k.Children[had].Focus()); }
            var l = Lyrics.For(t); bool some = l.Length > 0, looking = !some && Lyrics.Looking(t); reel.Visibility = some ? Visibility.Visible : Visibility.Collapsed; none.Visibility = some ? Visibility.Collapsed : Visibility.Visible; none.Text = Lang.S(looking ? "Looking for lyrics…" : "No synced lyrics"); if (some || looking) mid.MinHeight = Reel.Tall;       // once tall it stays, or the next song could shrink it away from under the pointer
             reel.Update(t, l); Look(); tick();
        }
        var body = new StackPanel { Background = Brushes.Transparent, Children = { head, mid, foot } }; int turned = 0; body.PreviewMouseWheel += (_, e) => { e.Handled = true; if (e.GetPosition(mid).Y < 0 || reel.Visibility != Visibility.Visible) { Tiles.Louder(e.Delta / 120.0); Tick(); return; } turned += e.Delta; int by = turned / 120; turned %= 120; if (by != 0) reel.Browse(-by); };
        return new(body, Tick, Key, Holds: held, Art: art, First: Lyrics.For(first).Length > 0 ? reel : cover, Parts: [head, mid, foot], Bar: (Slider)seek.Tag);
    }
}
