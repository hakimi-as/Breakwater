using System.Numerics;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.UI.Composition;
namespace Breakwater;

/// <summary>One icon on the dock.</summary>
sealed class Tile(Pin pin, bool pinned)
{
    public Pin Pin = pin; public bool Pinned = pinned;
    public AppWindow[] Windows = [];
    public Spring Grow = new(0) { Target = 1 }, Shift = new(0), Press = new(1); public double Bounce = -1, Pending = -1;
    public readonly SpriteVisual Icon = Compose.C.CreateSpriteVisual(), Dot = Compose.C.CreateSpriteVisual();
    public CompositionSurfaceBrush? Large, Rest; public double LargePx, RestPx; public bool Crisp;
    public Button Key = null!; public double X, S = 1; public bool Attention, Asks;
    public bool Running => Windows.Length > 0 || Pin.Target == Catalog.Boat || Lit;
    /// <summary>The Windows tile and the bin stand at the ends and are nobody's pins. Nor is the folder.</summary>
    public bool Fixed => Pin.Target is Catalog.Start or Catalog.Bin or Catalog.More;
    /// <summary>Holds the apps the dock has no room for. Lit: one of them runs. On: it stands in the row.</summary>
    public bool Folder => Pin.Target == Catalog.More; public bool Lit, On; public string Face = "";
    /// <summary>The way out of the folder: from where, how large, and since when. -2 is with the next frame.</summary>
    public Point From; public double FromSize, FlyAt = -1; public long Lifted = -9999;
}

/// <summary>The opening in the lower edge of the dock: flat in the middle, with shoulders that leave and meet the edge level.</summary>
static class Recess
{
    public const double Half = 24, Flat = 8;
    /// <summary>How much of its depth it has at a distance from its middle.</summary>
    public static double Part(double away) { away = Math.Abs(away); return away <= Flat ? 1 : away >= Half ? 0 : .5 + .5 * Math.Cos(Math.PI * (away - Flat) / (Half - Flat)); }
    /// <summary>Its points in pixels, from right to left as the outline runs.</summary>
    public static Vector2[] Line(double x, double y, double deep, double k) { const int n = 32; var p = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { double a = Half - 2 * Half * i / n; p[i] = new((float)((x + a) * k), (float)((y - deep * Part(a)) * k)); } return p; }
}

/// <summary>
/// The shelf. Icons, glass and captions are compositor visuals moved together in one commit, on a click-through window.
/// A transparent window above it takes the pointer, the keyboard and Narrator, and only covers what can be used.
/// </summary>
sealed partial class DockBar : IDisposable
{
    readonly Screen32 screen; readonly double k; readonly Overlay glassWin; readonly Window input; readonly Canvas keys = new() { Background = Brushes.Transparent };
    readonly ContainerVisual root = Compose.C.CreateContainerVisual(), row = Compose.C.CreateContainerVisual(), dots = Compose.C.CreateContainerVisual();
    readonly GlassBody bed, strip, tag; readonly SpriteVisual songLine = Compose.C.CreateSpriteVisual(); readonly SpriteVisual split = Compose.C.CreateSpriteVisual(), split0 = Compose.C.CreateSpriteVisual(), tagText = Compose.C.CreateSpriteVisual(), meter = Compose.C.CreateSpriteVisual(), meterBack = Compose.C.CreateSpriteVisual();
    readonly List<Tile> tiles = [], spare = []; string? guest; int most; readonly DispatcherTimer dwell = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(350) }, leave = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(420) }, raise = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(550) };
    readonly DispatcherTimer refine = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(160) }; readonly double h; double w, shade; double u, dh, gap; double px = -999, axis; bool inside, engaged; Spring spread = new(0), slide = new(1), extra = new(0), tagFade = new(0);
    /// <summary>The app in front has an amber line with an ivory mark under it, which crosses the dock when another one takes over.</summary>
    readonly ShapeVisual lamp = Compose.C.CreateShapeVisual(); readonly CompositionRoundedRectangleGeometry lampSeat = Compose.C.CreateRoundedRectangleGeometry(); readonly CompositionColorBrush lampInk = Compose.C.CreateColorBrush(GlassBody.Ui(Token.Amber)); readonly CompositionRoundedRectangleGeometry[] lampShape = [Compose.C.CreateRoundedRectangleGeometry(), Compose.C.CreateRoundedRectangleGeometry()]; static readonly System.Windows.Media.Animation.KeySpline glide = new(.22, .78, .2, 1);
    Tile? active; Spring lampOn = new(0); double lampX, lampFrom, lampAt = -9, lampFor = .2; bool lampGo;
    void Follow()
    {
        var on = tiles.FirstOrDefault(t => t.Windows.Any(x => x.Hwnd == Desktop.LastApp && !x.Minimized)); lampOn.Target = on != null && Store.Now.Indicators ? 1 : 0; if (on == active) return;
        lampGo = on != null && active != null && tiles.Contains(active) && on.X > 0 && lampOn.X > .5 && !Comfort.Still && !Comfort.Saver && !Hidden && !tucked; if (on != null) { lampFrom = lampGo ? lampX - on.X : 0; lampFor = Lumen.Travel(lampFrom); lampAt = -9; active = on; }
    }
    // The opening under the app in front: the lower edge curves up there, and the light lies in it. Worked out before the outline, which has it cut in.
    double cutX, cutDeep, lampAtX, lampQ, lampCame; const double Open = 4;
    void Glide(double now)
    {
        double q = lampGo ? M.Clamp((now - lampAt) / lampFor) : 1; if (active != null && tiles.Contains(active)) lampX = active.X + lampFrom * (1 - (q >= 1 ? 1 : glide.GetSplineProgress(q)));
        lampQ = q; lampCame = Came(285, 520); lampAtX = tiles.Count > 0 ? M.Mix(tiles[0].X, lampX, lampCame) : lampX;
        double free = dh * Store.Now.Corner + Recess.Half + 2, lo = barLeft + free, hi = barLeft + shelfWide - free; var s = Store.Now; cutX = lo < hi ? M.Clamp(lampAtX, lo, hi) : 0;
        cutDeep = !s.Cut || !s.Indicators || Comfort.HighContrast || lo >= hi || slide.X > 1 ? 0 : Math.Round(Open * k) / k * M.Clamp(lampOn.X) * Came(380, 560) * (1 - M.Ease(M.Clamp(fold.X * 4)));
    }
    void Lamp(double drop)
    {
        double q = lampQ, came = lampCame, at = cutDeep > 0 ? cutX : lampAtX; lamp.Opacity = (float)(M.Clamp(lampOn.X) * M.Clamp(came * 4)); var (wide, high) = Lumen.Stretch(q); double y = h - gap - Light + drop, sunk = Open <= 0 ? 0 : M.Clamp(cutDeep / Open); lampInk.Color = GlassBody.Ui(active?.Attention == true ? Token.Alert : Token.Amber); double sw = Math.Round((wide * .6 + 2) * k), sh = Math.Round(4 * sunk * k); lampSeat.Size = sh < 1 ? default : new((float)sw, (float)sh); lampSeat.CornerRadius = new((float)(sh / 2)); lampSeat.Offset = new((float)Math.Round(at * k - sw / 2), (float)Math.Round((h - gap + drop) * k - sh));
        for (int i = 0; i < 2; i++) { var (W, H) = i == 0 ? (wide * M.Mix(1, .6, sunk), M.Mix(high, 2.4, sunk)) : (2.4, M.Mix(6.4, 2.4, sunk)); var g = lampShape[i]; W = Math.Round(W * k); H = Math.Round(H * k); g.Size = new((float)W, (float)H); g.CornerRadius = new((float)(Math.Min(W, H) / 2)); double left = at * k - W / 2, top = M.Mix(y * k - H / 2, (h - gap + drop) * k - H, sunk); g.Offset = q >= 1 && spread.X == 0 ? new((float)Math.Round(left), (float)Math.Round(top)) : new((float)left, (float)top); }
    }
    double pivot, barLeft, barWidth, glintAt = -9; int hot = -1; double hotSince; Tile? shown; double hudUntil = -1, meterValue; Tile? held; Point downAt; bool dragging; double dragX, dragY; bool tucked; Rect32 region; bool dirty = true, disposed;
    // The hybrid's handle, in DIPs: resting, and once the pointer is near. fold runs from the whole dock, 0, to the handle, 1.
    const double Grip = 80, Wide = 120, Thin = 6, Thick = 9, Under = 6; Spring fold = new(0), near = new(0); readonly ShapeVisual grip = Compose.C.CreateShapeVisual(); readonly CompositionRoundedRectangleGeometry gripShape = Compose.C.CreateRoundedRectangleGeometry();
    // The shelf holds the icons. Beside it stands the strip with what is live: 6 between the two, 12 inside each of its ends. Light: how high the running lights stand.
    const double Aside = 64; double stripAt, stripWas = 1; (double, double, double, double) stripCut; const double Between = 6, Inside = 12, Light = 6.5; public const double Song = 248; double shelfWide, shelfRight, launch; Spring swell = new(0), stripLit = new(0);
    /// <summary>How much of what is on the strip can be seen: it goes first when the dock folds, and comes last.</summary>
    public double Seen { get; private set; } = 1;
    /// <summary>Its first appearance puts the dock together, once. Until its icons have been read nothing shows.</summary>
    static bool met; bool birth; double born = -1, birthAt = -1, age;
    double Came(double from, double to) => birth ? M.Ease(M.Clamp((age - from) / (to - from))) : 1;
    Tile? focus;
    static Compositor C => Compose.C; static CompositionColorBrush? line; static CompositionColorBrush Line => line ??= C.CreateColorBrush(GlassBody.Ui("#ffffff30"));

    public DockBar(Screen32 s)
    {
        screen = s; k = s.Scale;
        var area = Shell.DockArea(s); w = area.W / k; h = 330;                                     // tall enough for a magnified icon, its caption and the contour
        var r = new Rect32(area.L, area.B - (int)Math.Round(h * k), area.R, area.B);
        glassWin = new("Breakwater dock glass", r);
        bed = new(true, k, 20); strip = new(true, k, 16, 4); tag = new(false, k, (float)(9 * k), 3); strip.Visual.IsVisible = false;
        root.RelativeSizeAdjustment = Vector2.One;
        foreach (var v in new Visual[] { bed.Visual, strip.Visual, split0, split, songLine, dots, row, tag.Visual }) { if (v is ContainerVisual and not SpriteVisual) v.RelativeSizeAdjustment = Vector2.One; root.Children.InsertAtTop(v); }
        lamp.RelativeSizeAdjustment = Vector2.One; lamp.Opacity = 0; var seat = C.CreateSpriteShape(lampSeat); seat.FillBrush = C.CreateColorBrush(GlassBody.Ui("#000000c2")); lamp.Shapes.Add(seat); for (int i = 0; i < 2; i++) { var g = lampShape[i]; g.Size = new(1, 1); var s0 = C.CreateSpriteShape(g); s0.FillBrush = i == 0 ? lampInk : C.CreateColorBrush(GlassBody.Ui("#fff4dc")); lamp.Shapes.Add(s0); }
        dots.Children.InsertAtTop(lamp);
        foreach (var v in new[] { tagText, meterBack, meter }) tag.Visual.Children.InsertAtTop(v);
        split.Brush = split0.Brush = songLine.Brush = Line; songLine.Opacity = 0; meter.Brush = C.CreateColorBrush(GlassBody.Ui("#ffffff")); meterBack.Brush = C.CreateColorBrush(GlassBody.Ui("#ffffff38"));
        gripShape.Size = new((float)(Grip * k), (float)(Thin * k)); 
        var bar = C.CreateSpriteShape(gripShape); bar.FillBrush = C.CreateColorBrush(GlassBody.Ui("#111518c2")); bar.StrokeBrush = C.CreateColorBrush(GlassBody.Ui("#ffffff52")); bar.StrokeThickness = Math.Max(1, (float)Math.Floor(k)); grip.Shapes.Add(bar); grip.RelativeSizeAdjustment = Vector2.One; grip.Opacity = 0; root.Children.InsertAtTop(grip);
        glassWin.Root.Children.InsertAtTop(root);
        input = Ui.Clear("Breakwater dock", glassWin.Hwnd, false); input.Content = keys; input.Place(r); input.AllowDrop = true; AutomationProperties.SetName(input, "Breakwater dock");
        KeyboardNavigation.SetDirectionalNavigation(keys, KeyboardNavigationMode.Cycle);
        input.MouseMove += OnMove; input.MouseLeave += (_, _) => Leave(); input.MouseLeftButtonDown += OnDown; input.MouseLeftButtonUp += OnUp; input.LostMouseCapture += (_, _) => { if (dragging || held != null) Release(false); };
        input.MouseRightButtonUp += (_, e) => { if (!tucked && At(e.GetPosition(keys).X) is { } t) OpenFan(t, true); }; input.MouseWheel += OnWheel;
        input.DragOver += OnDragOver; input.DragLeave += (_, _) => { raise.Stop(); App.Shell?.Hint(false); Leave(); }; input.Drop += OnDrop;
        input.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { FocusLeave(); e.Handled = true; } };
        dwell.Tick += (_, _) => { dwell.Stop(); if (inside && hot >= 0 && !dragging && held == null && (tiles[hot].Windows.Length > 0 || tiles[hot].Folder) && Panel.Active is null or Fan { Hovering: true }) OpenFan(tiles[hot], false); };
        leave.Tick += (_, _) => { if (Folds && !tucked && !Hidden && Over()) return; leave.Stop(); leave.Interval = TimeSpan.FromMilliseconds(420); Settle(); };
        refine.Tick += (_, _) => Refine(); raise.Tick += (_, _) => { raise.Stop(); if (hot >= 0 && tiles[hot].Windows.FirstOrDefault() is { } win) Desktop.Activate(win); };
        Space = new(input.Handle(), s, false); Restyle(); Refine(); Sync(); slide.Snap(1.25); Settle(); if (!met && !tucked && !Comfort.Still && !Hidden) { birth = true; slide.Snap(0); } met = true;
        read.Tick += (_, _) => { if (!tucked) Fill(); }; unfold.Tick += (_, _) => { unfold.Stop(); if (carry >= 0) Tuck(false); }; Focus.Finished += Done; Panel.Switched += OnPanel; glassWin.Show(true); input.Show(); input.Place(r); Wake();
    }
    public void Dispose() { disposed = true; read.Stop(); unfold.Stop(); Focus.Finished -= Done; falling?.Dispose(); Panel.Switched -= OnPanel; dwell.Stop(); leave.Stop(); raise.Stop(); refine.Stop(); Space.Dispose(); input.Close(); glassWin.Dispose(); }

    /// <summary>The strip of screen kept for this dock, if any.</summary>
    public readonly Reserve Space;
    public static double Side(Settings s, double w, double full, double k, int n) => Math.Round(Math.Min(48 * s.Size, Math.Min(w / (n * Lens.Pitch + 1) * .93 * Math.Max(1, s.Size), Math.Max(36, Math.Min(w * .035, full * .061)) * s.Size)) * k) / k;
    public static double BedOf(double side) => Math.Round(side + 24);
    /// <summary>How much the kept strip needs. It goes by what was applied and by an ordinary row, so opening one more app never moves anybody's windows.</summary>
    public double Needs(Settings s) => BedOf(Side(s, w, screen.Bounds.H / k, k, 11)) + s.Gap + 4;
    /// <summary>The usable area moved: the same dock goes along.</summary>
    public void Stand()
    {
        if (Native.ScreenOf(screen.Handle) is not { } now) return; var a = Shell.DockArea(now); var r = new Rect32(a.L, a.B - (int)Math.Round(h * k), a.R, a.B); if (r == glassWin.Bounds) return;
        w = a.W / k; glassWin.Move(r); input.Place(r); region = default; Restyle(Touch.Size);
    }
    public Canvas Keys => keys;
    /// <summary>For things drawn on the shelf in the same frame as the icons.</summary>
    public ContainerVisual Top => row;
    public Screen32 Screen => screen;
    public nint Hwnd => input.Handle();
    public double Scale => k;
    public GlassBody Bed => bed;
    /// <summary>Room kept at the right end for the docked player, in DIPs.</summary>
    public double Extra { get => extra.Target; set { if (extra.Target == value) return; extra.Target = value; if (slots.Count > 0) Restyle(Touch.Size); Wake(); } }
    public (double left, double width, double top, double height) BedNow => (barLeft, barWidth, h - gap - dh + slide.X * (dh + gap + 26), dh);
    public (double x, double top) Anchor(Tile t) => (t.X, h - Foot - u * t.S);
    /// <summary>Centre of the Windows tile at rest, from the monitor's left edge, whatever the lens is doing.</summary>
    public double StartX { get { int n = Math.Max(2, tiles.Count); double wide = u * (Lens.Ends + Lens.Pitch * n) + RoomTo; return (glassWin.Bounds.L - screen.Bounds.L) / k + (w - wide) / 2 + (Lens.Pad + .5) * u; } }
    /// <summary>From the bottom of the monitor to a small gap above the shelf.</summary>
    public double Clear => (screen.Bounds.B - glassWin.Bounds.B) / k + gap + dh + 15;
    /// <summary>Start, something opened from it, or the Windows options are up over this dock.</summary>
    bool Hosting => Panel.Active is { } p && p.On(screen) && (p is StartPanel or OptionsPanel || p.Behind is StartPanel);
    void OnPanel() { if (tiles.FirstOrDefault()?.Key is Opener o) o.Expanded = Hosting; if (Hosting) { leave.Stop(); Tuck(false); } else if (!leave.IsEnabled) Settle(); }
    public Rect32 Bounds => glassWin.Bounds;
    /// <summary>Where a message may stand: above the shelf, above the icons and their name while the pointer is on them, or above the open previews.</summary>
    public int Ceiling => Panel.Active is Fan f && f.Dock == this ? f.Target.T - (int)(12 * k) : screen.Bounds.B - (int)((Tucked ? 28 : Clear + 1 + (inside ? u * Store.Now.Magnification + 42 : 0)) * k);
    double Foot => gap + 12;
    public event Action? Moved;

    // ------------------------------------------------------------ contents
    public void Restyle(Touch what = Touch.All)
    {
        var s = Store.Now;
        if ((what & Touch.Size) != 0 && tiles.Count > 0 && Limit != most) { Sync(); }
        if ((what & Touch.Size) != 0) { u = Shrunk(Side(s, w, screen.Bounds.H / k, k, Math.Max(11, tiles.Count))); dh = BedOf(u); gap = s.Gap; if (tagKey != "") shown = null; }
        if ((what & (Touch.Size | Touch.Lens)) != 0) { refine.Stop(); refine.Start(); }
        if ((what & Touch.Glass) != 0) { bed.SetFinish(Shell.Glass, Shell.GlassFade); strip.SetFinish(Shell.Glass, Shell.GlassFade); tag.SetFinish(Finish.All[0]); }       // the name is ink like the notch, whatever the dock is made of
        dirty = true; Wake();
    }
    /// <summary>Once a size has come to rest: new pixels for the icons and the shadow, only where they differ. Until then the large pictures are scaled.</summary>
    void Refine()
    {
        refine.Stop(); double r = Math.Round(dh * Store.Now.Corner * k); if (r != shade) { shade = r; bed.SetShadow((float)r); strip.SetShadow((float)r); }
        foreach (var t in tiles) if (t.Large == null || t.RestPx != RestPx || t.LargePx != LargePx) _ = Draw(t); dirty = true; Wake();
    }
    double RestPx => Math.Round(u * k); double LargePx => Math.Ceiling(u * (1 + Math.Max(.2, Store.Now.Magnification)) * k);
    /// <summary>Pinned apps first, then whatever else is running, then the bin.</summary>
    public void Sync()
    {
        var pins = Store.Now.Pins ?? Catalog.Defaults(); var wins = Desktop.Windows; var rest = wins.ToList(); var want = new List<(Pin, bool, AppWindow[])> { (new("Start", Catalog.Start), true, []) };
        foreach (var p in pins) { var mine = wins.Where(x => Desktop.Matches(x, p, Catalog.Knows)).ToArray(); rest.RemoveAll(mine.Contains); want.Add((p, true, mine)); }
        foreach (var g in rest.GroupBy(x => x.AppId != null && Catalog.Knows(x.AppId) ? x.AppId : x.Exe ?? x.AppId ?? x.Hwnd.ToString()))
        {
            if (Catalog.PinOf(g.First()) is { } p) want.Add((p, false, [.. g]));
        }
        want.Add((new("Recycle Bin", Catalog.Bin), true, []));
        most = Limit; int seen = want.Count;
        if (want.Count > most)
        {
            var apps = want[1..^1]; int keep = most - 3, front = apps.FindIndex(a => a.Item3.Any(x => x.Hwnd == Desktop.LastApp)); if (front >= keep) guest = apps[front].Item1.Target;
            var on = Pick(apps.Count, keep, apps.FindIndex(a => a.Item1.Target == guest)); var off = apps.Where((_, i) => !on.Contains(i)).ToArray(); int run = off.Count(a => a.Item3.Length > 0);
            want = [want[0], .. on.Select(i => apps[i]), (new($"{off.Length} {Lang.S("more apps")}" + (run > 0 ? $"  ·  {run} {Lang.S("running")}" : ""), Catalog.More), true, []), want[^1], .. off]; seen = want.Count - off.Length;
        }
        var old = All.ToList(); bool count = false; bool first = tiles.Count == 0; double foldX = tiles.Find(t => t.Folder)?.X ?? 0; tiles.Clear(); spare.Clear(); int at = 0;
        foreach (var (p, pinned, mine) in want)
        {
            var t = old.FirstOrDefault(o => o.Pin.Target.Equals(p.Target, StringComparison.OrdinalIgnoreCase));
            bool was = t != null; if (t == null) { t = Make(p, pinned); count = true; if (first) t.Grow.Snap(1); } else old.Remove(t);
            t.Pin = p; t.Pinned = pinned; if (mine.Length > 0) t.Pending = -1; if (mine.Any(m => m.Hwnd == Desktop.Front)) t.Attention = false; t.Windows = mine; bool stands = at++ < seen; (stands ? tiles : spare).Add(t);
            if (stands != t.On)
            {
                count = true; if (!stands) Take(t);
                else
                {
                    Put(t); if (was && !Comfort.Still) { t.Grow.Snap(0); t.Grow.Target = 1; t.FlyAt = -2; if (Environment.TickCount64 - t.Lifted > 2500) (t.From, t.FromSize) = (new(foldX, h - Foot - u / 2), u * .35); }
                }
            }
            AutomationProperties.SetName(t.Key, p.Name + (t.Folder ? "" : mine.Length == 0 ? t.Running ? ", running" : "" : mine.Length == 1 ? ", running" : $", {mine.Length} windows"));
        }
        if (tiles.Find(t => t.Folder) is { } fold0) { fold0.Lit = spare.Any(t => t.Running); var face = string.Join("|", spare.Take(4).Select(t => t.Pin.Target)); if (face != fold0.Face) { fold0.Face = face; fold0.Large = null; count = true; } }
        foreach (var t in old) { Take(t); count = true; if (shown == t) shown = null; if (held == t) { held = null; dragging = false; } }
        Follow(); if (count) Restyle(Touch.Size);
        dirty = true; Wake();
    }
    void Put(Tile t) { t.On = true; row.Children.InsertAtTop(t.Icon); dots.Children.InsertAtTop(t.Dot); keys.Children.Add(t.Key); }
    void Take(Tile t) { if (!t.On) return; t.On = false; row.Children.Remove(t.Icon); dots.Children.Remove(t.Dot); keys.Children.Remove(t.Key); }
    /// <summary>The first ones that fit. One from further back that was in front has the last place, until another one is.</summary>
    public static int[] Pick(int n, int keep, int guest) => guest < keep || guest >= n ? [.. Enumerable.Range(0, Math.Min(n, keep))] : [.. Enumerable.Range(0, keep - 1), guest];
    /// <summary>The new order of what is seen, with every pin in the folder still behind the one it stood behind.</summary>
    public static Pin[] Merge(Pin[] old, IEnumerable<Pin> seen, Func<Pin, bool> hidden)
    {
        var all = seen.ToList(); int Of(Pin p) => all.FindIndex(x => x.Target.Equals(p.Target, StringComparison.OrdinalIgnoreCase));
        for (int i = 0; i < old.Length; i++) if (hidden(old[i])) { int j = i - 1; while (j >= 0 && Of(old[j]) < 0) j--; all.Insert(j < 0 ? 0 : Of(old[j]) + 1, old[i]); }
        return [.. all];
    }
    /// <summary>What was chosen in the folder, and where it was, in pixels of the screen.</summary>
    public void Lift(Tile t, Point p, double size) { (t.From, t.FromSize, t.Lifted) = (new((p.X - glassWin.Bounds.L) / k, (p.Y - glassWin.Bounds.T) / k), size, Environment.TickCount64); Click(t); }
    Tile Make(Pin p, bool pinned)
    {
        var t = new Tile(p, pinned); t.Icon.AnchorPoint = new(.5f, 0);
        Mark(t, false); t.Dot.Opacity = 0;
        if (p.Target == Catalog.Start) { t.Key = new Opener("", p.Name); t.Key.Click += (_, _) => Click(t); } else t.Key = Ui.Button("", p.Name, () => Click(t)); t.Key.IsHitTestVisible = false; t.Key.Tag = t;
        t.Key.GotKeyboardFocus += (_, _) => { focus = t; dirty = true; Wake(); }; t.Key.LostKeyboardFocus += (_, _) => { if (focus == t) focus = null; dirty = true; Wake(); };
        t.Key.KeyDown += (_, e) => { if (e.Key is Key.Apps or Key.Up || e.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift) { OpenFan(t, true); e.Handled = true; } };
        return t;
    }
    /// <summary>The light under a running app, larger and amber while it asks for something.</summary>
    void Mark(Tile t, bool asks)
    {
        double wide = asks ? 5 : 3; t.Asks = asks; t.Dot.Brush = Compose.Brush(Ui.Render(new Border { Width = wide, Height = wide, CornerRadius = new(wide / 2), Background = Ui.B(asks ? Token.Alert : "#ffffffb8") }, k)); t.Dot.Size = new((float)(wide * k)); t.Dot.CenterPoint = new(t.Dot.Size / 2, 0);
        if (!asks || Comfort.Still) return; var a = C.CreateVector3KeyFrameAnimation(); foreach (var (at, v) in new[] { (0f, 1f), (.25f, 1.4f), (.5f, 1f), (.75f, 1.4f), (1f, 1f) }) a.InsertKeyFrame(at, new(v, v, 1)); a.Duration = TimeSpan.FromMilliseconds(800); t.Dot.StartAnimation("Scale", a);       // twice, then it only stands there
    }
    /// <summary>Two copies of each icon: one at the largest size it reaches, one exactly at resting size so it sits on the pixel grid.</summary>
    async Task Draw(Tile t)
    {
        double large = LargePx, rest = RestPx; var face = t.Face; var minis = t.Folder ? await Task.WhenAll(spare.Take(4).Select(s => Catalog.Icon(s.Pin.Target))) : []; var src = t.Folder ? null : await Catalog.Icon(t.Pin.Target); if (disposed || face != t.Face || large != LargePx || rest != RestPx || rest <= 0 || !tiles.Contains(t)) return;       // resized or unpinned meanwhile
        CompositionSurfaceBrush At(double px, double pad)
        {
            Tally.Hit("raster");
            FrameworkElement e = t.Folder ? Folder(minis, px) : src != null ? Sharp(src, px) : new Border { Width = px, Height = px, CornerRadius = new(px * .25), Background = Ui.B("#ffffff24"), Child = Ui.Icon("file", px * .55) };
            e.Effect = new DropShadowEffect { Direction = 270, ShadowDepth = px * .045, BlurRadius = px * .07, Opacity = .33, RenderingBias = RenderingBias.Quality };
            return Compose.Brush(Ui.Render(new Border { Padding = new(pad), Child = e }, 1, px + 2 * pad, px + 2 * pad));
        }
        t.Large = At(large, large * .1); t.Rest = At(rest, Margin(rest)); (t.LargePx, t.RestPx) = (large, rest); t.Crisp = false; t.Icon.Brush = t.Large; dirty = true; Wake();
    }

    /// <summary>A small glass box with the first four of the apps in it.</summary>
    /// <summary>The empty edge round a resting icon, in whole pixels: a part of one would put the whole picture between pixels.</summary>
    public static double Margin(double px) => Math.Ceiling(px * .1);
    static Image Sharp(BitmapSource src, double px) { var i = Ui.Picture(Catalog.Exact(src, (int)px), px); RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.NearestNeighbor); return i; }
    static FrameworkElement Folder(BitmapSource?[] minis, double px)
    {
        double mini = px * .345, gap = px * .07; var g = new Canvas { Width = mini * 2 + gap, Height = mini * 2 + gap };
        for (int i = 0; i < minis.Length; i++) { var p = Ui.Picture(minis[i], mini); Canvas.SetLeft(p, i % 2 * (mini + gap)); Canvas.SetTop(p, i / 2 * (mini + gap)); g.Children.Add(p); }
        var round = new CornerRadius(px * .24); bool hc = Comfort.HighContrast;
        return new Border { Width = px, Height = px, Padding = new(px * .02), Child = new Grid { Children = {
            new Border { CornerRadius = round, Background = hc ? SystemColors.WindowBrush : Ui.B("#1b2024eb") },
            new Border { CornerRadius = round, Background = hc ? null : new RadialGradientBrush(Finish.Css("#ffffff14"), Finish.Css("#ffffff00")) { Center = new(.85, .1), GradientOrigin = new(.85, .1), RadiusX = .8, RadiusY = .8 }, BorderThickness = new(Math.Max(1, px * .016)), BorderBrush = hc ? SystemColors.WindowTextBrush : new LinearGradientBrush(Finish.Css("#ffffff3d"), Finish.Css("#ffffff17"), 90) }, g } } };
    }

    // ------------------------------------------------------------ frame
    public void Wake() { if (!disposed) Frame.Run(Step); }
    bool Step(double dt, double now)
    {
        if (disposed) return false;
        var s = Store.Now; bool still = Comfort.Still; bool fanOpen = Panel.Active is Fan f && f.Dock == this;
        bool goal = (inside && carry < 0 && !OnSlot && !tucked && !dragging && (Panel.Active == null || fanOpen) || focus != null) && !still;
        if (goal && spread.X == 0) axis = Target();
        axis += ((goal ? Target() : axis) - axis) * (1 - Math.Exp(-dt * 49));
        spread.Target = swell.Target = goal ? 1 : 0; bool move = spread.Step(dt, goal ? 48 : 34, goal ? .91 : 1) | swell.Step(dt, goal ? 35 : 30, goal ? .94 : 1, .002);
        if (still) { spread.Snap(0); swell.Snap(0); } stripLit.Target = inside && !tucked && !still && !Comfort.Saver && px > shelfRight ? 1 : 0; move |= stripLit.Step(dt, stripLit.Target > 0 ? 42 : 21, 1, .004);
        if (birth) { if (birthAt < 0) birthAt = now; if (born < 0 && (now - birthAt > 1.2 || tiles.All(t => t.Large != null))) born = now; age = born < 0 ? 0 : (now - born) * 1000 * 580 / 360; if (age >= 580) { birth = false; if (Shell.Glass.Name == "Keel" && !Comfort.Saver) glintAt = now; } move = true; }
        if (!Hidden) glassWin.Show(true);
        move |= fold.Step(dt, still ? 200 : fold.Target > 0 ? 17 : 14, 1, .002); move |= near.Step(dt, still ? 200 : 20, 1, .005);
        move |= slide.Step(dt, still ? 200 : 19); move |= extra.Step(dt, still ? 200 : 17, 1, .05); move |= Shelve(dt);
        foreach (var t in tiles) { if (t.FlyAt == -2) t.FlyAt = now; if (t.FlyAt >= 0) { if (now - t.FlyAt > .28) t.FlyAt = -1; else move = true; } move |= t.Grow.Step(dt, 20); move |= t.Shift.Step(dt, 26, 1, .05); move |= (t.Press.Target < 1 ? t.Press.Step(dt, 38, 1) : t.Press.Step(dt, 30, .9)); if (t.Bounce >= 0) { if (now - t.Bounce > .355) t.Bounce = -1; else move = true; } if (t.Pending >= 0) { if (now - t.Pending > 8) t.Pending = -1; move = true; } }
        move |= lampOn.Step(dt, 28, 1, .004); if (lampGo) { if (lampAt < 0) lampAt = now; if (now - lampAt >= lampFor) { lampGo = false; lampFrom = 0; } move = true; }
        bool lens = goal && Math.Abs(Target() - axis) > .05;
        bool glow = s.AlbumColour && Shell.Glass.Name != "Keel" && Media.Now?.Playing == true && !Focus.On && !Comfort.Saver; glowNow += ((glow ? 1 : 0) - glowNow) * (1 - Math.Exp(-dt * 8)); if (Math.Abs(glowNow - (glow ? 1 : 0)) < .003) glowNow = glow ? 1 : 0;
        bool wave = glowNow > 0 && !tucked && (s.Waves && !still || glowNow < 1 || dirty || move);
        bool glint = now - glintAt < .9;
        if (dirty || move || lens || dragging)
        {
            // Step returns false on the frame that snaps to rest. Paint that frame
            // too, so pixel rounding, the resting icon brush and hit regions agree.
            dirty = move || lens;
            Arrange(now);
        }
        else if (glint) Rim(now);
        bed.Glow(glowNow * (1 - .82 * spread.X) * (1 - M.Clamp(fold.X * 5))); if (wave) Wave(now);
        bool label = Label(dt, now);
        if (!move && Hidden) glassWin.Show(false);                                                  // nothing of ours above a game, not even an empty window
        return move || lens || dragging || label || glint || dirty || wave && (s.Waves && !still && glow || glowNow is > 0 and < 1);
    }
    double glowNow;
    double Target() => focus != null && !inside ? focus.X : px;

    void Arrange(double now)
    {
        int n = tiles.Count; if (n == 0) return; var s = Store.Now;
        Span<double> x = stackalloc double[n], sc = stackalloc double[n], grow = stackalloc double[n];
        for (int i = 0; i < n; i++) grow[i] = tiles[i].Grow.X;
        double center = w / 2 - Room / 2, total;
        (pivot, total) = Lens.Solve(u, axis, center, spread.X, s.Magnification, n - 1, grow, x, sc);
        barWidth = total + Room; barLeft = (w - barWidth) / 2; shelfWide = total; double mid = barLeft + total / 2, born0 = M.Mix(.76, 1, Came(100, 360)); launch = 0; double drop = slide.X * (dh + gap + 26);
        double best = 1e9; int close = -1; double f = M.Clamp(fold.X), pull = M.Mix(born0, M.Mix(Grip, Wide, near.X) / shelfWide, f);
        for (int i = 0; i < n; i++)
        {
            var t = tiles[i]; double cx = x[i] + barLeft; t.S = sc[i] * t.Grow.X;
            if (spread.X == 0) cx = Math.Round((cx - u / 2) * k) / k + u / 2;                          // rest on the pixel grid
            t.X = cx; if (Math.Abs(cx - px) < best) { best = Math.Abs(cx - px); close = i; }
            double foot = h - Foot - (sc[i] - 1) * u * .15 + drop, lift = 0, size = u * t.S * M.Mix(1, .48, f), push = (1 - t.Press.X) / .06 * 2;
            if (t.Bounce >= 0) { double ms = (now - t.Bounce) * 1000; lift = ms < 65 ? -2.4 * M.Ease(ms / 65) : ms < 170 ? M.Mix(-2.4, 14, Math.Sin((ms - 65) / 105 * Math.PI / 2)) : 14 * (1 - M.Ease(M.Clamp((ms - 170) / 185))); launch = Lumen.Ramp(ms, 90, 200) * (1 - Lumen.Ramp(ms, 200, 355)); }
            double came = Came(145 + Math.Min(72, i * 6), 313 + Math.Min(72, i * 6)), ix = M.Mix(mid, w / 2, f) + (cx + t.Shift.X - mid) * pull, iy = foot - size - lift + push + 15 * f + 12 * (1 - came); t.Icon.Opacity = (float)came;
            if (t.FlyAt >= 0) { double q = M.Clamp((now - t.FlyAt) / .28), e = q >= 1 ? 1 : glide.GetSplineProgress(q); size = M.Mix(t.FromSize, u * sc[i], e); ix = M.Mix(t.From.X, ix, e); iy = M.Mix(t.From.Y - t.FromSize / 2, foot - size, e) - 12 * Math.Sin(q * Math.PI); }
            if (dragging && t == held) { ix = dragX; iy = Math.Min(iy, dragY - size / 2); }
            bool crisp = f == 0 && !birth && t.FlyAt < 0 && spread.X == 0 && t.Press.Settled && t.Press.X == 1 && t.Grow.X == 1 && !dragging && t.Bounce < 0 && t.Shift.Settled && t.RestPx == Math.Round(u * k);
            if (crisp != t.Crisp && t.Rest != null) { t.Crisp = crisp; t.Icon.Brush = crisp ? t.Rest : t.Large; }
            double pad = crisp ? Margin(Math.Round(u * k)) : size * k * .1, side = crisp ? Math.Round(u * k) + 2 * pad : size * k * 1.2;
            t.Icon.Size = new((float)side); var top = iy * k - pad; t.Icon.AnchorPoint = Vector2.Zero;
            t.Icon.Offset = crisp ? new((float)Math.Round(ix * k - side / 2), (float)Math.Round(top), 0) : new((float)(ix * k - side / 2), (float)top, 0);
            if (t.Folder) { t.Attention = spare.Any(o => o.Attention); foreach (var o in spare) (o.X, o.S) = (cx, 1); }
            if (t.Asks != t.Attention) Mark(t, t.Attention); t.Dot.Offset = new((float)Math.Round(cx * k - t.Dot.Size.X / 2), (float)Math.Round((h - gap - Light + drop) * k - t.Dot.Size.Y / 2), 0);
            t.Dot.Opacity = !s.Indicators ? 0 : t.Pending >= 0 ? (float)(.35 + .35 * Math.Sin((now - t.Pending) * 6)) : t.Attention || t.Running ? (t == active ? (float)M.Clamp(1 - lampOn.X) : 1) * (float)came : 0;
            Canvas.SetLeft(t.Key, cx - u * t.S / 2); Canvas.SetTop(t.Key, foot - u * t.S); t.Key.Width = t.Key.Height = Math.Max(1, u * t.S);
        }
        hot = engaged && inside && close >= 0 && !dragging ? close : -1;
        split.Size = new(Math.Max(1, (float)Math.Floor(k)), (float)Math.Round(u * 26 / 48 * k)); split.Offset = new((float)Math.Round((tiles[n - 1].X - tiles[n - 1].S * u / 2 - Lens.Air * u) * k), (float)Math.Round((h - Foot - u * 37 / 48 + drop) * k), 0);
        split0.Size = split.Size; split0.Offset = new((float)Math.Round((tiles[0].X + tiles[0].S * u / 2 + Lens.Air * u) * k), split.Offset.Y, 0);
        row.Opacity = dots.Opacity = (float)(1 - M.Ease(M.Clamp(f / .6))); split.Opacity = split0.Opacity = row.Opacity * (float)Came(145, 385); bed.Visual.Opacity = (float)((1 - M.Ease(M.Clamp((f - .5) / .5))) * Came(60, 190)); Seen = (1 - M.Ease(M.Clamp(f / .15))) * Came(300, 420);
        double gw = M.Mix(Grip, Wide, near.X), gh = M.Mix(Thin, Thick, near.X); gripShape.Size = new((float)(gw * k), (float)(gh * k)); gripShape.Offset = new((float)Math.Round((w - gw) / 2 * k) + .5f, (float)Math.Round((h - Under - gh) * k) + .5f); gripShape.CornerRadius = new((float)(gh / 2 * k)); grip.Opacity = Hidden ? 0 : (float)M.Ease(M.Clamp((f - .5) / .5));
        Glide(now); Outline(drop); Lamp(drop); Seat(drop); Rim(now); Region(); Moved?.Invoke();
    }

    /// <summary>The shelf's outline: flat at rest, one smooth swell over the lens. inset pulls it inward for the rim roll.</summary>
    Vector2[] Contour(double drop, double inset, out double crestX, out double crestY)
    {
        double f = M.Clamp(fold.X), gh = M.Mix(Thin, Thick, near.X), mid = M.Mix(barLeft + shelfWide / 2, w / 2, f), half = M.Mix(shelfWide * M.Mix(.76, 1, Came(100, 360)), M.Mix(Grip, Wide, near.X), f) / 2, lift = Store.Now.Contour ? (swell.X * Math.Min(13, Store.Now.Magnification * 22) + 4 * launch) * (1 - f) : 0;
        // At rest the edge runs through the middle of whole pixels; anything else is a grey blur.
        double Px(double v, double by, bool still) => still ? (Math.Round(v * k) + by) / k : v + by / k; bool rests = fold.Settled && slide.Settled && !birth; double y = Px(M.Mix(h - gap - dh, h - Under - gh, f) + drop, .5, rests), bottom = Px(M.Mix(h - gap, h - Under, f) + drop, -.5, rests); inset = Math.Min(inset, (bottom - y) * .3);      // never an empty shape: DWM fails on one
        double r = Math.Min(Math.Max(2, dh * Store.Now.Corner - inset), (bottom - y) / 2 - inset), L = Px(mid - half, .5, rests && spread.X == 0) + inset, R = Px(mid + half, -.5, rests && spread.X == 0) - inset;
        int i = Math.Clamp((int)pivot, 0, Math.Max(0, tiles.Count - 2)); double c = tiles.Count > 1 ? M.Mix(tiles[i].X, tiles[i + 1].X, pivot - i) : tiles[0].X, radius = u * (2.46 + Store.Now.Magnification * swell.X * .94), height = lift; shelfRight = mid + half;
        double Line(double x) => y + inset - height * (1 + Math.Cos(Math.PI * Math.Min(1, Math.Abs(x - c) / radius))) * .5;
        const int corner = 10, top = 72; var cut = cutDeep > .05 ? Recess.Line(cutX, bottom - inset, cutDeep, k) : []; var p = new Vector2[top + 1 + 4 * corner + 1 + (cut.Length > 0 ? cut.Length + 1 : 0)]; int j = 0; bottom -= inset;
        void Curve(double x0, double y0, double x1, double y1, double x2, double y2) { for (int q = 0; q < corner; q++) { double t = (double)q / corner, v = 1 - t; p[j++] = new((float)((v * v * x0 + 2 * v * t * x1 + t * t * x2) * k), (float)((v * v * y0 + 2 * v * t * y1 + t * t * y2) * k)); } }
        double left = Line(L + r), right = Line(R - r);
        Curve(L, left + r, L, left, L + r, left);
        for (int q = 0; q <= top; q++) { double xx = M.Mix(L + r, R - r, q / (double)top); p[j++] = new((float)(xx * k), (float)(Line(xx) * k)); }
        Curve(R - r, right, R, right, R, right + r); Curve(R, bottom - r, R, bottom, R - r, bottom); if (cut.Length > 0) { p[j++] = new((float)((R - r) * k), (float)(bottom * k)); foreach (var v in cut) p[j++] = v; } Curve(L + r, bottom, L, bottom, L, bottom - r);
        p[j++] = p[0]; crestX = c; crestY = y - height; return p;
    }
    double crestX, crestY;
    void Outline(double drop)
    {
        double shelfNow = M.Mix(shelfWide * M.Mix(.76, 1, Came(100, 360)), M.Mix(Grip, Wide, near.X), M.Clamp(fold.X));
        bed.SetPath(Contour(drop, 0, out crestX, out crestY), Contour(drop, 7, out _, out _));
        bed.Band((h - gap + drop - 13.6) * k, (h - gap + drop) * k); bed.Shadow((shelfRight - shelfNow) * k, (h - gap - dh + drop) * k, shelfNow * k, dh * k, slide.X > 1 ? 0 : (1 - .35 * M.Clamp(swell.X) * (Store.Now.Contour ? 1 : 0)) * (1 - M.Clamp(fold.X * 4)));
        double f = M.Clamp(fold.X), full = Room - Between, now = full * (1 - M.Ease(M.Clamp((f - .14) / .36))) * Came(210, 420), high = dh; bool there = now > 24 && slide.X < 1.2; bed.Lone = !there; strip.Visual.IsVisible = there; if (!there) return;
        bool rests = fold.Settled && slide.Settled && !birth && spread.X == 0; double left = (shelfRight + Between) * k, top = (h - gap - dh + drop) * k, W = now * k, H = high * k; if (rests) { left = Math.Round(left); top = Math.Round(top); W = Math.Round(W); H = Math.Round(H); }
        double round = Math.Min(dh * Store.Now.Corner, high / 2) * k; stripAt = left - Aside; strip.Visual.Offset = new((float)stripAt, 0, 0);
        // It is cut once, a little in from the edge, and then only slides along: under the pointer that is every frame.
        if (stripCut != (top, W, H, round)) { stripCut = (top, W, H, round); strip.Band(top + H - 13.6 * k, top + H); strip.SetPath(Shapes.RoundRect((float)Aside + .5f, (float)top + .5f, (float)W - 1, (float)H - 1, (float)round)); } strip.Visual.Opacity = (float)(1 - M.Ease(M.Clamp((f - .25) / .25))); strip.Shadow(Aside, top, W, H, 1 - M.Clamp(f * 4));
    }
    void Rim(double now)
    {
        double q = (now - glintAt) / .9, radius = 92; if (stripLit.X > 0 || stripWas > 0) { stripWas = stripLit.X; strip.Glint(px * k - stripAt, (h - gap - dh) * k, 72 * k, .28 * stripLit.X); }
        if (q is >= 0 and < 1) bed.Glint(M.Mix(barLeft, shelfRight, M.Ease(q)) * k, (h - gap - dh) * k, radius * 1.8 * k, .73 * Math.Sin(q * Math.PI));
        else bed.Glint(crestX * k, crestY * k, radius * k, Comfort.Saver ? 0 : .36 * spread.X);
    }
    /// <summary>One pass of light along the rim, after a confirmed output change.</summary>
    public void Glint() { if (Comfort.Still) return; Frame.Run(Begin); Wake(); bool Begin(double d, double now) { glintAt = now; return false; } }
    /// <summary>A round corner from the level edge, 0, to the upright one, 1: how far across and how far down. It bulges outwards, so it goes across first.</summary>
    public static (double across, double down) Turn(double v) => (1 - (1 - v) * (1 - v), v * v);
    void Wave(double now)
    {
        double H = 19 + dh, r = Math.Max(2, dh * Store.Now.Corner), edge = .5 / k, time = now * 2.4, ox = barLeft, oy = h - gap - H + slide.X * (dh + gap + 26); var s = Store.Now; bool on = s.Waves && !Comfort.Still;
        const int n = 96, bend = 10; var line = new Vector2[n + 1 + 2 * bend]; int j = 0; void P(double x, double y) => line[j++] = new((float)((ox + x) * k), (float)((oy + y) * k));
        // Its ends turn down the way the corners of the dock do.
        void Bend(double from, double to, int side) { for (int i = 0; i < bend; i++) { double t = side < 0 ? i / (double)bend : (i + 1) / (double)bend; var (across, down) = Turn(side < 0 ? 1 - t : t); P(side < 0 ? M.Mix(to, from, across) : M.Mix(from, to, across), 19 + r * down); } }
        Bend(edge, r, -1); for (int i = 0; i <= n; i++)
        {
            double q = i / (double)n, env = Math.Pow(Math.Sin(q * Math.PI), 1.6), amp = on ? env * glowNow * (1.2 + 5 * Math.Pow(.5 + .5 * Math.Sin(q * 15 - time), 3) + 3 * Math.Pow(.5 + .5 * Math.Sin(q * 28 + time * 1.5), 2)) : 0;
            P(r + q * (shelfWide - 2 * r), 19 - amp);
        }
        Bend(shelfWide - r, shelfWide - edge, 1);
        var body = Contour(slide.X * (dh + gap + 26), 0, out _, out _); if (spread.X > .02) { bed.SetWave(body, line); return; }
        var low = body.Where(v => v.Y > (oy + 19 + r + 1) * k).ToArray();       // a little below where the corners end: a point level with them would make the shape cross itself
        bed.SetWave([.. line, .. low], line);
    }

    // ------------------------------------------------------------ caption and volume read-out share one glass tag
    Size tagSize; string tagKey = "";
    bool Label(double dt, double now)
    {
        bool hud = now < hudUntil && shown != null; var t = hud ? shown : Panel.Active is Fan ? null : focus ?? (hot >= 0 && Panel.Active == null && held == null && (shown != null || now - hotSince > .24) ? tiles[hot] : null);
        if (hot >= 0 && lastHot != hot) { lastHot = hot; hotSince = now; if (tagFade.X > 0) hotSince = now - 1; } if (hot < 0) lastHot = -1;
        if (t != null) { if (!hud) SetTag(t, t.Pin.Name, -1); shown = t; } else if (!hud && tagFade.X == 0) shown = null;
        tagFade.Target = t != null ? 1 : 0; bool move = tagFade.Step(dt, Comfort.Still ? 300 : 34);
        if (shown is { } at && tagFade.X > 0)
        {
            double lift = 12, x = M.Clamp(at.X - tagSize.Width / 2, 6, w - tagSize.Width - 6), y = h - Foot - u * at.S - lift - tagSize.Height - (at.S > 1.02 ? 2 : -6);
            x = Math.Round(x * k) / k; y = Math.Round(y * k) / k; float X = (float)(x * k), Y = (float)(y * k), W = (float)(tagSize.Width * k), H = (float)(tagSize.Height * k), ax = (float)(at.X * k), a = (float)(5 * k);
            var p = Shapes.RoundRect(X + .5f, Y + .5f, W - 1, H - 1, (float)(9 * k)).ToList(); ax = Math.Clamp(ax, X + 14 * (float)k, X + W - 14 * (float)k);
            p.InsertRange(51, [new(ax + a, Y + H - .5f), new(ax, Y + H + a - 1), new(ax - a, Y + H - .5f)]); tag.SetPath([.. p]); tag.Shadow(0, 0, 0, 0, 0);
            tagText.Offset = new(X, Y, 0); double mx = x + tagSize.Width - 74, my = y + tagSize.Height / 2 - 2; bool m = meterValue >= 0;
            meterBack.Size = m ? new((float)(62 * k), (float)(4 * k)) : default; meter.Size = m ? new((float)(62 * k * meterValue), (float)(4 * k)) : default; meter.Offset = meterBack.Offset = new((float)(mx * k), (float)(my * k), 0);
        }
        tag.Visual.Opacity = (float)tagFade.X; tag.Visual.Offset = new(0, Comfort.Still ? 0 : (float)(3 * k * (1 - tagFade.X)), 0); tag.Visual.IsVisible = tagFade.X > 0;
        return move || hud || hot >= 0 && shown == null;
    }
    int lastHot = -1;
    void SetTag(Tile t, string text, double value)
    {
        meterValue = value; var key = text + (value >= 0); if (key == tagKey) return; tagKey = key;
        var e = new Border { Padding = value >= 0 ? new(12, 7, 84, 8) : new(12, 6.5, 12, 7.5), Child = Ui.Text(text, 12.5, value >= 0 ? 600 : 500) }; ((TextBlock)e.Child).MaxWidth = 240; ((TextBlock)e.Child).TextTrimming = TextTrimming.CharacterEllipsis; var bmp = Ui.Render(e, k); tagSize = e.DesiredSize;
        tagText.Brush = Compose.Brush(bmp); tagText.Size = new(bmp.PixelWidth, bmp.PixelHeight);
    }
    void Hud(Tile t, string text, double value) { shown = t; SetTag(t, text, value); hudUntil = Frame.Now + 1.05; if (!Frame.Running) hudUntil = double.MaxValue; Frame.Run(Fix); Wake(); bool Fix(double d, double now) { hudUntil = now + 1.05; return false; } }

    // ------------------------------------------------------------ pointer
    void Region()
    {
        double drop = slide.X * (dh + gap + 26); Rect32 r;
        if (Folded) { double half = M.Mix(Grip, Wide, near.Target) / 2 + 6; r = new((int)((w / 2 - half) * k), (int)((h - Under - Thick - 4) * k), (int)((w / 2 + half) * k), (int)Math.Ceiling(h * k)); }
        else if (Hidden || tucked) r = default;                                                                  // Edge watches for the pointer instead, so the last pixels stay clickable
        else { double top = h - gap - dh - (engaged || focus != null ? 9 + 1.04 * u * Math.Max(spread.X, spread.Target) : 0) + drop; r = new((int)(barLeft * k), (int)(top * k), (int)Math.Ceiling((barLeft + barWidth) * k), (int)Math.Ceiling(h * k)); }
        if (r == region) return; region = r; Native.SetWindowRgn(input.Handle(), Native.CreateRectRgn(r.L, r.T, r.R, r.B), false);
    }
    Tile? At(double x) => tiles.Count == 0 || x > barLeft + barWidth - Room ? null : tiles.MinBy(t => Math.Abs(t.X - x));
    Point last;
    void OnMove(object s, MouseEventArgs e)
    {
        if (tucked || carry >= 0) return; var p = e.GetPosition(keys); if (p == last && inside) return; bool jump = (p - last).Length > 3; last = p; inside = true; leave.Stop(); px = p.X;
        engaged = p.X >= barLeft && p.X <= barLeft + barWidth - Room;
        if (Panel.Active is Fan { Hovering: true } fan) fan.Linger(At(p.X) == fan.Tile);
        if (held != null && !dragging && (p - downAt).Length > 6 && !held.Fixed) { dragging = true; held.Press.Target = 1; Panel.CloseActive(); }
        if (dragging) Drag(p); else if (jump || !dwell.IsEnabled) { dwell.Stop(); if (Panel.Active is null or Fan { Hovering: true }) dwell.Start(); }
        dirty = true; Wake();
    }
    void Leave() { if (dragging) return; inside = engaged = false; dwell.Stop(); (Panel.Active as Fan)?.Linger(false); dirty = true; leave.Stop(); leave.Start(); Wake(); }
    void OnDown(object s, MouseButtonEventArgs e) { if (tucked) { if (Folded) Arrive(4000); return; } downAt = e.GetPosition(keys); held = At(downAt.X); if (held == null) return; dwell.Stop(); held.Press.Target = .94; input.CaptureMouse(); Wake(); }
    void OnUp(object s, MouseButtonEventArgs e) { var t = held; bool click = !dragging && t != null; Release(true); if (click && At(e.GetPosition(keys).X) == t) Click(t!); }
    void Drag(Point p)
    {
        dragX = p.X; dragY = p.Y; int from = tiles.IndexOf(held!), to = from;
        int last = tiles.Count - (tiles[^2].Folder ? 2 : 1); for (int i = 1; i < last; i++) if (i != from && (i < from ? p.X < tiles[i].X : p.X > tiles[i].X)) { to = i < from ? Math.Min(to, i) : i; }
        if (to != from && p.Y > h - gap - dh - u) { var t = held!; tiles.RemoveAt(from); tiles.Insert(to, t); int dir = to > from ? 1 : -1; for (int i = Math.Min(from, to); i <= Math.Max(from, to); i++) if (tiles[i] != t) tiles[i].Shift.X += dir * u * Lens.Pitch; }
        Hud(held!, p.Y < h - gap - dh - 1.6 * u && held!.Pinned ? "Unpin " + held.Pin.Name : held!.Pin.Name, -1);
    }
    void Release(bool commit)
    {
        var t = held; bool was = dragging; held = null; dragging = false; if (input.IsMouseCaptured) input.ReleaseMouseCapture(); if (t == null) return;
        t.Press.Target = 1; hudUntil = -1; dirty = true;
        if (was)
        {
            t.Shift.X = dragX - t.X; bool away = dragY < h - gap - dh - 1.6 * u;
            if (commit) { var pins = Merge(Store.Now.Pins ?? Catalog.Defaults(), tiles.Where(x => x.Pinned && !x.Fixed && !(away && x == t) || x == t && !away).Select(x => x.Pin), p => spare.Any(x => x.Pin.Target.Equals(p.Target, StringComparison.OrdinalIgnoreCase))); Store.Set(s => s with { Pins = pins }); }   // dragging a running app into the row pins it; nothing is ever uninstalled
            Sync();
        }
        Wake();
    }
    void OnWheel(object s, MouseWheelEventArgs e) { if (!tucked && At(e.GetPosition(keys).X) is { Fixed: false } t) { e.Handled = true; Nudge(t, Math.Sign(e.Delta)); } }
    /// <summary>Turns one app's own volume by a step, never the master.</summary>
    public void Nudge(Tile t, int by)
    {
        var mine = Audio.SessionsOf(t.Pin.Exe ?? t.Windows.FirstOrDefault()?.Exe);
        if (mine.Length == 0) { Hud(t, t.Pin.Name + "  ·  no sound", -1); return; }
        if (mine.Select(m => m.Pid).Distinct().Count() > 1 && mine.Count(m => m.Playing) != 1) { Hud(t, t.Pin.Name + "  ·  several streams, use the mixer", -1); return; }
        var one = mine.FirstOrDefault(m => m.Playing) ?? mine[0]; double v = Math.Clamp((wheelKey == one.Key && Environment.TickCount64 - wheelAt < 600 ? wheel : one.Volume) + by * .04, 0, 1); (wheelKey, wheel, wheelAt) = (one.Key, v, Environment.TickCount64);
        _ = Audio.SetSession(one.Key, v, null); Hud(t, $"{t.Pin.Name}  {v * 100:0}%", v);
    }
    string wheelKey = ""; double wheel; long wheelAt;

    // ------------------------------------------------------------ what a click means
    public async void Click(Tile t)
    {
        if (t.Folder) { OpenFan(t, true); return; }
        var front = Desktop.LastApp; bool another = Keyboard.Modifiers == ModifierKeys.Shift; if (Panel.Active is Fan) Panel.CloseActive();
        if (t.Pin.Target == Catalog.Start) { StartPanel.For(screen).Toggle(); return; }
        if (t.Pin.Target == Catalog.Boat) { Bounce(t); SettingsWindow.Open(); return; }
        if (t.Windows.Length == 0 || another)
        {
            Bounce(t); Rewind.Remember("Before " + t.Pin.Name); if (t.Pin.Target != Catalog.Bin) { Frame.Run(Mark); Wake(); }
            if (await Catalog.Launch(t.Pin.Target) is { } why) { t.Pending = -1; App.Fail($"{t.Pin.Name} did not open. {why}"); }
            return;
            bool Mark(double d, double now) { if (t.Windows.Length == 0) t.Pending = now; return false; }
        }
        if (t.Windows.Length > 1) { OpenFan(t, true); return; }
        var win = t.Windows[0];
        if (win.Hwnd == front && !Native.IsIconic(win.Hwnd)) Genie.Minimize(win, ToScreen(t)); else Raise(t, win);
    }
    public void Raise(Tile t, AppWindow win)
    {
        if (Native.IsIconic(win.Hwnd)) Genie.Restore(win, ToScreen(t)); else if (!Desktop.Activate(win)) { t.Attention = true; Bounce(t); Hud(t, t.Pin.Name + "  ·  Windows kept focus", -1); }
    }
    public Point32 ToScreen(Tile t) => new((int)(glassWin.Bounds.L + t.X * k), (int)(glassWin.Bounds.T + (h - Foot - u / 2) * k));
    public void Bounce(Tile t) { if (!Store.Now.Bounce || Comfort.Still) return; Frame.Run(Go); Wake(); bool Go(double d, double now) { t.Bounce = now; return false; } }
    public Tile? Find(string target) => tiles.FirstOrDefault(t => t.Pin.Target == target);
    public IReadOnlyList<Tile> Tiles => tiles; public IReadOnlyList<Tile> Spare => spare; public IEnumerable<Tile> All => tiles.Concat(spare);
    void OpenFan(Tile t, bool keep) { if (t.Pin.Target == Catalog.Start) { if (keep) OptionsPanel.For(screen).Toggle(); return; } if (t.Pin.Target == Catalog.Bin) { if (keep) _ = Catalog.Launch(Catalog.Bin); return; } dwell.Stop(); Fan.Show(this, t, keep); }
    public void TakeFocus() { Tuck(false); Native.SetForegroundWindow(input.Handle()); tiles.FirstOrDefault()?.Key.Focus(); Keyboard.Focus(tiles.FirstOrDefault()?.Key); }
    void FocusLeave() { focus = null; Keyboard.ClearFocus(); if (Desktop.LastApp != 0) Native.SetForegroundWindow(Desktop.LastApp); dirty = true; Wake(); }
    /// <summary>Lets the tour move the lens without touching the real pointer.</summary>
    public void Pretend(double? x) { inside = engaged = x != null; if (x is { } v) { px = v; if (tucked && !Hidden) Tuck(false); } else Settle(); dirty = true; Wake(); }

    // ------------------------------------------------------------ files
    void OnDragOver(object s, DragEventArgs e)
    {
        e.Handled = true; e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None; if (e.Effects == DragDropEffects.None) return;
        if (tucked) Tuck(false); var p = e.GetPosition(keys); inside = engaged = true; px = p.X; var before = hot; dirty = true; Wake(); App.Shell?.Hint(true);
        if (At(p.X) is { } t && tiles.IndexOf(t) != before) { raise.Stop(); if (t.Windows.Length > 0) raise.Start(); }
    }
    void OnDrop(object s, DragEventArgs e) { raise.Stop(); App.Shell?.Hint(false); if (e.Data.GetData(DataFormats.FileDrop) is string[] files) { e.Effects = DragDropEffects.Link; e.Handled = true; Shelf.Add(files); StartPanel.OpenShelf(screen); } Leave(); }

    // ------------------------------------------------------------ getting out of the way
    bool Hidden => Desktop.Taken(screen.Handle);
    bool ShouldTuck => !Desktop.Left.Contains(screen.Handle) && Store.Saved.DockEdge switch { Edge.Auto => true, Edge.Maximized => Desktop.Maximized.Contains(screen.Handle), Edge.Hybrid => !Store.Saved.DockStays && Desktop.Working.Contains(screen.Handle) || Desktop.Covered(Place, screen.Bounds), _ => false };
    /// <summary>Where the whole dock stands at rest, with the player, in pixels. The same while it is folded, so that it cannot fold and unfold in turns.</summary>
    Rect32 Place { get { double wide = u * (Lens.Ends + Lens.Pitch * Math.Max(2, tiles.Count)) + RoomTo, left = glassWin.Bounds.L + (w - wide) / 2 * k, foot = glassWin.Bounds.B - gap * k; return new((int)left, (int)(foot - dh * k), (int)(left + wide * k), (int)foot); } }
    public void Settle() { if (inside || aim >= 0 || falling != null || Panel.Active is PlacePanel m && m.On(screen) || slots.Any(s => s.Pad.IsKeyboardFocused) || held != null || focus != null || Hosting || Panel.Active is Fan f && f.Dock == this) { if (!Hidden) { if (!ShouldTuck) Tuck(false); return; } } Tuck(Hidden || ShouldTuck); }
    public bool Tucked => tucked && !Hidden;
    /// <summary>The pointer came to the edge and stayed.</summary>
    public void Arrive(int stay = 900) { Tuck(false); leave.Stop(); leave.Interval = TimeSpan.FromMilliseconds(stay); leave.Start(); }
    /// <summary>The pointer is over the dock even if another app's window stands in between.</summary>
    bool Over() { Native.GetCursorPos(out var p); return p.Y >= glassWin.Bounds.B - (dh + gap) * k && p.Y < glassWin.Bounds.B && p.X >= glassWin.Bounds.L + barLeft * k && p.X < glassWin.Bounds.L + (barLeft + barWidth) * k; }
    static bool Folds => Store.Saved.DockEdge == Edge.Hybrid;
    /// <summary>Only the handle is there.</summary>
    public bool Folded => Tucked && Folds;
    /// <summary>x from the middle and y from the bottom of the screen, in DIPs: near widens the handle, on opens the dock.</summary>
    public static (bool near, bool on) Zone(double x, double y) => (Math.Abs(x) < 140 && y is >= 0 and < 70, Math.Abs(x) < 85 && y is >= 0 and < 18);
    public (bool near, bool on) Reach(Point32 p) => Zone((p.X - (screen.Bounds.L + screen.Bounds.R) / 2.0) / k, (screen.Bounds.B - 1 - p.Y) / k);
    public void Near(bool on) { if (near.Target > 0 == on) return; near.Target = on ? 1 : 0; dirty = true; Wake(); }
    void Tuck(bool on) { if (Hidden) on = true; if (tucked && !on) Fill(); tucked = on; slide.Target = on && (Hidden || !Folds) ? 1.25 : 0; fold.Target = on && Folds ? 1 : 0; if (!on || Hidden) near.Target = 0; if (!on) region = default; dirty = true; Wake(); }
}
