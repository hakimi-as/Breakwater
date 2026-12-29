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
    public bool Running => Windows.Length > 0 || Pin.Target == Catalog.Boat;
    /// <summary>The Windows tile and the bin stand at the ends and are nobody's pins.</summary>
    public bool Fixed => Pin.Target is Catalog.Start or Catalog.Bin;
}

/// <summary>
/// The shelf. Icons, glass and captions are compositor visuals moved together in one commit, on a click-through window.
/// A transparent window above it takes the pointer, the keyboard and Narrator, and only covers what can be used.
/// </summary>
sealed partial class DockBar : IDisposable
{
    readonly Screen32 screen; readonly double k; readonly Overlay glassWin; readonly Window input; readonly Canvas keys = new() { Background = Brushes.Transparent };
    readonly ContainerVisual root = Compose.C.CreateContainerVisual(), row = Compose.C.CreateContainerVisual(), dots = Compose.C.CreateContainerVisual();
    readonly GlassBody bed, tag; readonly SpriteVisual split = Compose.C.CreateSpriteVisual(), split0 = Compose.C.CreateSpriteVisual(), tagText = Compose.C.CreateSpriteVisual(), meter = Compose.C.CreateSpriteVisual(), meterBack = Compose.C.CreateSpriteVisual();
    readonly List<Tile> tiles = []; readonly DispatcherTimer dwell = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(320) }, leave = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(420) }, raise = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(550) };
    readonly DispatcherTimer refine = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(160) }; readonly double h; double w, shade; double u, dh, gap; double px = -999, axis; bool inside, engaged; Spring spread = new(0), slide = new(1), extra = new(0), tagFade = new(0);
    /// <summary>The app in front has a wider light under it, which crosses the dock when another one takes over.</summary>
    readonly ShapeVisual lamp = Compose.C.CreateShapeVisual(); readonly CompositionRoundedRectangleGeometry[] lampShape = [Compose.C.CreateRoundedRectangleGeometry(), Compose.C.CreateRoundedRectangleGeometry(), Compose.C.CreateRoundedRectangleGeometry()]; static readonly double[] halo = [4, 2, 0]; static readonly System.Windows.Media.Animation.KeySpline glide = new(.22, .78, .2, 1);
    Tile? active; Spring lampOn = new(0); double lampX, lampFrom, lampAt = -9, lampFor = .2; bool lampGo;
    void Follow()
    {
        var on = tiles.FirstOrDefault(t => t.Windows.Any(x => x.Hwnd == Desktop.LastApp && !x.Minimized)); lampOn.Target = on != null && Store.Now.Indicators ? 1 : 0; if (on == active) return;
        lampGo = on != null && active != null && tiles.Contains(active) && on.X > 0 && lampOn.X > .5 && !Comfort.Still && !Comfort.Saver && !Hidden && !tucked; if (on != null) { lampFrom = lampGo ? lampX - on.X : 0; lampFor = Lumen.Travel(lampFrom); lampAt = -9; active = on; }
    }
    void Lamp(double now, double drop)
    {
        double q = lampGo ? M.Clamp((now - lampAt) / lampFor) : 1; if (active != null && tiles.Contains(active)) lampX = active.X + lampFrom * (1 - (q >= 1 ? 1 : glide.GetSplineProgress(q)));
        lamp.Opacity = (float)M.Clamp(lampOn.X); var (wide, high) = Lumen.Stretch(q); double y = h - gap - 5.6 + drop; bool plain = Comfort.Saver || Comfort.HighContrast;
        for (int i = 0; i < 3; i++) { double e = plain ? 0 : halo[i]; var g = lampShape[i]; g.Size = new((float)((wide + 2 * e) * k), (float)((high + 2 * e) * k)); g.CornerRadius = new((float)((high / 2 + e) * k)); double left = (lampX - wide / 2 - e) * k, top = (y - high / 2 - e) * k; g.Offset = q >= 1 && spread.X == 0 ? new((float)Math.Round(left), (float)Math.Round(top)) : new((float)left, (float)top); }
    }
    double pivot, barLeft, barWidth, glintAt = -9; int hot = -1; double hotSince; Tile? shown; double hudUntil = -1, meterValue; Tile? held; Point downAt; bool dragging; double dragX, dragY; bool tucked; Rect32 region; bool dirty = true, disposed;
    // The hybrid's handle, in DIPs: resting, and once the pointer is near. fold runs from the whole dock, 0, to the handle, 1.
    const double Grip = 78, Wide = 132, Thin = 6, Thick = 10, Under = 5; Spring fold = new(0), near = new(0); readonly ShapeVisual grip = Compose.C.CreateShapeVisual(); readonly CompositionRoundedRectangleGeometry gripShape = Compose.C.CreateRoundedRectangleGeometry();
    int geometryRevision; double lastGeometry = -9; Tile? focus;
    static Compositor C => Compose.C;

    public DockBar(Screen32 s)
    {
        screen = s; k = s.Scale;
        var area = Shell.DockArea(s); w = area.W / k; h = 330;                                     // tall enough for a magnified icon, its caption and the contour
        var r = new Rect32(area.L, area.B - (int)Math.Round(h * k), area.R, area.B);
        glassWin = new("Breakwater dock glass", r);
        bed = new(true, k, 20); tag = new(false, k, (float)(9 * k));
        root.RelativeSizeAdjustment = Vector2.One;
        foreach (var v in new Visual[] { bed.Visual, split0, split, dots, row, tag.Visual }) { if (v is ContainerVisual and not SpriteVisual) v.RelativeSizeAdjustment = Vector2.One; root.Children.InsertAtTop(v); }
        lamp.RelativeSizeAdjustment = Vector2.One; lamp.Opacity = 0; for (int i = 0; i < 3; i++) { var g = lampShape[i]; g.Size = new(1, 1); var s0 = C.CreateSpriteShape(g); s0.FillBrush = C.CreateColorBrush(GlassBody.Ui(i < 2 ? "#b2ceff13" : "#e7f1ff")); lamp.Shapes.Add(s0); }
        dots.Children.InsertAtTop(lamp);
        foreach (var v in new[] { tagText, meterBack, meter }) tag.Visual.Children.InsertAtTop(v);
        split.Brush = split0.Brush = C.CreateColorBrush(GlassBody.Ui("#ffffff45")); meter.Brush = C.CreateColorBrush(GlassBody.Ui("#ffffff")); meterBack.Brush = C.CreateColorBrush(GlassBody.Ui("#ffffff38"));
        gripShape.Size = new((float)(Grip * k), (float)(Thin * k)); var silver = C.CreateLinearGradientBrush(); silver.EndPoint = new(1, 0); foreach (var (at, css) in new[] { (0f, "#9496a3"), (.5f, "#dfdfe8"), (1f, "#999cab") }) silver.ColorStops.Add(C.CreateColorGradientStop(at, GlassBody.Ui(css)));
        var bar = C.CreateSpriteShape(gripShape); bar.FillBrush = silver; bar.StrokeBrush = C.CreateColorBrush(GlassBody.Ui("#00000055")); bar.StrokeThickness = (float)k; grip.Shapes.Add(bar); grip.RelativeSizeAdjustment = Vector2.One; grip.Opacity = 0; root.Children.InsertAtTop(grip);
        glassWin.Root.Children.InsertAtTop(root);
        input = Ui.Clear("Breakwater dock", glassWin.Hwnd, false); input.Content = keys; input.Place(r); input.AllowDrop = true; AutomationProperties.SetName(input, "Breakwater dock");
        KeyboardNavigation.SetDirectionalNavigation(keys, KeyboardNavigationMode.Cycle);
        input.MouseMove += OnMove; input.MouseLeave += (_, _) => Leave(); input.MouseLeftButtonDown += OnDown; input.MouseLeftButtonUp += OnUp; input.LostMouseCapture += (_, _) => { if (dragging || held != null) Release(false); };
        input.MouseRightButtonUp += (_, e) => { if (!tucked && At(e.GetPosition(keys).X) is { } t) OpenFan(t, true); }; input.MouseWheel += OnWheel;
        input.DragOver += OnDragOver; input.DragLeave += (_, _) => { raise.Stop(); App.Shell?.Hint(false); Leave(); }; input.Drop += OnDrop;
        input.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { FocusLeave(); e.Handled = true; } };
        dwell.Tick += (_, _) => { dwell.Stop(); if (inside && hot >= 0 && !dragging && held == null && tiles[hot].Windows.Length > 0 && Panel.Active is null or Fan { Hovering: true }) OpenFan(tiles[hot], false); };
        leave.Tick += (_, _) => { if (Folds && !tucked && !Hidden && Over()) return; leave.Stop(); leave.Interval = TimeSpan.FromMilliseconds(420); Settle(); };
        refine.Tick += (_, _) => Refine(); raise.Tick += (_, _) => { raise.Stop(); if (hot >= 0 && tiles[hot].Windows.FirstOrDefault() is { } win) Desktop.Activate(win); };
        Space = new(input.Handle(), s, false); Restyle(); Refine(); Sync(); slide.Snap(1.25); Settle();
        read.Tick += (_, _) => { if (!tucked) Fill(); }; unfold.Tick += (_, _) => { unfold.Stop(); if (carry >= 0) Tuck(false); }; Focus.Finished += Done; Panel.Switched += OnPanel; glassWin.Show(true); input.Show(); input.Place(r); Wake();
    }
    public void Dispose() { disposed = true; read.Stop(); unfold.Stop(); Focus.Finished -= Done; falling?.Dispose(); Panel.Switched -= OnPanel; dwell.Stop(); leave.Stop(); raise.Stop(); refine.Stop(); Space.Dispose(); input.Close(); glassWin.Dispose(); }

    /// <summary>The strip of screen kept for this dock, if any.</summary>
    public readonly Reserve Space;
    public static double Side(Settings s, double w, double full, double k, int n) => Math.Round(Math.Min(55 * s.Size, Math.Min(w / (n * Lens.Pitch + 1) * .93 * Math.Max(1, s.Size), Math.Max(36, Math.Min(w * .035, full * .061)) * s.Size)) * k) / k;
    public static double BedOf(double side) => Math.Round(side + 22);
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
    public double Extra0 => extra.X;
    public Screen32 Screen => screen;
    public nint Hwnd => input.Handle();
    public double Scale => k;
    public GlassBody Bed => bed;
    /// <summary>Room kept at the right end for the docked player, in DIPs.</summary>
    public double Extra { get => extra.Target; set { if (extra.Target == value) return; extra.Target = value; if (slots.Count > 0) Restyle(Touch.Size); Wake(); } }
    public (double left, double width, double top, double height) BedNow => (barLeft, barWidth, h - gap - dh + slide.X * (dh + gap + 26), dh);
    public (double x, double top) Anchor(Tile t) => (t.X, h - Foot - u * t.S);
    /// <summary>Centre of the Windows tile at rest, from the monitor's left edge, whatever the lens is doing.</summary>
    public double StartX { get { int n = Math.Max(2, tiles.Count); double wide = u * (.36 + 1.30 * n + .52) + RoomTo; return (glassWin.Bounds.L - screen.Bounds.L) / k + (w - wide) / 2 + .83 * u; } }
    /// <summary>From the bottom of the monitor to a small gap above the shelf.</summary>
    public double Clear => (screen.Bounds.B - glassWin.Bounds.B) / k + gap + dh + 15;
    /// <summary>Start, something opened from it, or the Windows options are up over this dock.</summary>
    bool Hosting => Panel.Active is { } p && p.On(screen) && (p is StartPanel or OptionsPanel || p.Behind is StartPanel);
    void OnPanel() { if (tiles.FirstOrDefault()?.Key is Opener o) o.Expanded = Hosting; if (Hosting) { leave.Stop(); Tuck(false); } else if (!leave.IsEnabled) Settle(); }
    public Rect32 Bounds => glassWin.Bounds;
    double Foot => gap + 11;
    public event Action? Moved;

    // ------------------------------------------------------------ contents
    public void Restyle(Touch what = Touch.All)
    {
        var s = Store.Now;
        if ((what & Touch.Size) != 0) { u = Shrunk(Side(s, w, screen.Bounds.H / k, k, Math.Max(11, tiles.Count))); dh = BedOf(u); gap = s.Gap; if (tagKey != "") shown = null; }
        if ((what & (Touch.Size | Touch.Lens)) != 0) { refine.Stop(); refine.Start(); }
        if ((what & Touch.Glass) != 0) { bed.SetFinish(Shell.Glass, Shell.GlassFade); tag.SetFinish(Shell.Glass); }
        dirty = true; Wake();
    }
    /// <summary>Once a size has come to rest: new pixels for the icons and the shadow, only where they differ. Until then the large pictures are scaled.</summary>
    void Refine()
    {
        refine.Stop(); double r = Math.Round(dh * Store.Now.Corner * k); if (r != shade) { shade = r; bed.SetShadow((float)r); }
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
        var old = tiles.ToList(); bool count = false; bool first = tiles.Count == 0; tiles.Clear();
        foreach (var (p, pinned, mine) in want)
        {
            var t = old.FirstOrDefault(o => o.Pin.Target.Equals(p.Target, StringComparison.OrdinalIgnoreCase));
            if (t == null) { t = Make(p, pinned); count = true; if (first) t.Grow.Snap(1); } else old.Remove(t);
            t.Pin = p; t.Pinned = pinned; if (mine.Length > 0) t.Pending = -1; if (mine.Any(m => m.Hwnd == Desktop.Front)) t.Attention = false; t.Windows = mine; tiles.Add(t);
            AutomationProperties.SetName(t.Key, p.Name + (mine.Length == 0 ? t.Running ? ", running" : "" : mine.Length == 1 ? ", running" : $", {mine.Length} windows"));
        }
        foreach (var t in old) { row.Children.Remove(t.Icon); dots.Children.Remove(t.Dot); keys.Children.Remove(t.Key); count = true; if (shown == t) shown = null; if (held == t) { held = null; dragging = false; } }
        Follow(); if (count) Restyle(Touch.Size);
        dirty = true; Wake();
    }
    Tile Make(Pin p, bool pinned)
    {
        var t = new Tile(p, pinned); t.Icon.AnchorPoint = new(.5f, 0);
        row.Children.InsertAtTop(t.Icon); dots.Children.InsertAtTop(t.Dot);
        Mark(t, false); t.Dot.Opacity = 0;
        if (p.Target == Catalog.Start) { t.Key = new Opener("", p.Name); t.Key.Click += (_, _) => Click(t); } else t.Key = Ui.Button("", p.Name, () => Click(t)); t.Key.IsHitTestVisible = false; t.Key.Tag = t;
        t.Key.GotKeyboardFocus += (_, _) => { focus = t; dirty = true; Wake(); }; t.Key.LostKeyboardFocus += (_, _) => { if (focus == t) focus = null; dirty = true; Wake(); };
        t.Key.KeyDown += (_, e) => { if (e.Key is Key.Apps or Key.Up || e.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift) { OpenFan(t, true); e.Handled = true; } };
        keys.Children.Add(t.Key); return t;
    }
    /// <summary>The light under a running app, wider and warm while it asks for something.</summary>
    void Mark(Tile t, bool asks)
    {
        double wide = asks ? 6.4 : 3.2; t.Asks = asks; t.Dot.Brush = Compose.Brush(Ui.Render(new Border { Width = wide, Height = 3.2, CornerRadius = new(1.6), Background = Ui.B(asks ? "#ffd194" : "#f2f5ffcc") }, k)); t.Dot.Size = new((float)(wide * k), (float)(3.2 * k));
    }
    /// <summary>Two copies of each icon: one at the largest size it reaches, one exactly at resting size so it sits on the pixel grid.</summary>
    async Task Draw(Tile t)
    {
        double large = LargePx, rest = RestPx; var src = await Catalog.Icon(t.Pin.Target); if (disposed || large != LargePx || rest != RestPx || rest <= 0 || !tiles.Contains(t)) return;       // resized or unpinned meanwhile
        CompositionSurfaceBrush At(double px)
        {
            Tally.Hit("raster");
            double pad = px * .1; FrameworkElement e = src != null ? Ui.Picture(src, px) : new Border { Width = px, Height = px, CornerRadius = new(px * .25), Background = Ui.B("#ffffff24"), Child = Ui.Icon("file", px * .55) };
            e.Effect = new DropShadowEffect { Direction = 270, ShadowDepth = px * .045, BlurRadius = px * .07, Opacity = .33, RenderingBias = RenderingBias.Quality };
            return Compose.Brush(Ui.Render(new Border { Padding = new(pad), Child = e }, 1, px + 2 * pad, px + 2 * pad));
        }
        t.Large = At(large); t.Rest = At(rest); (t.LargePx, t.RestPx) = (large, rest); t.Crisp = false; t.Icon.Brush = t.Large; dirty = true; Wake();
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
        spread.Target = goal ? 1 : 0; bool move = spread.Step(dt, goal ? 46 : 34, goal ? .93 : 1);
        if (still) spread.Snap(0);
        if (!Hidden) glassWin.Show(true);
        move |= fold.Step(dt, still ? 200 : fold.Target > 0 ? 17 : 14, 1, .002); move |= near.Step(dt, still ? 200 : 20, 1, .005);
        move |= slide.Step(dt, still ? 200 : 19); move |= extra.Step(dt, still ? 200 : 17, 1, .05); move |= Shelve(dt);
        foreach (var t in tiles) { move |= t.Grow.Step(dt, 20); move |= t.Shift.Step(dt, 26, 1, .05); move |= t.Press.Step(dt, 44, .9); if (t.Bounce >= 0) { if (now - t.Bounce > .485) t.Bounce = -1; else move = true; } if (t.Pending >= 0) { if (now - t.Pending > 8) t.Pending = -1; move = true; } }
        move |= lampOn.Step(dt, 28, 1, .004); if (lampGo) { if (lampAt < 0) lampAt = now; if (now - lampAt >= lampFor) { lampGo = false; lampFrom = 0; } move = true; }
        bool lens = goal && Math.Abs(Target() - axis) > .05;
        bool glow = s.AlbumColour && Media.Now?.Playing == true && !Focus.On && !Comfort.Saver; glowNow += ((glow ? 1 : 0) - glowNow) * (1 - Math.Exp(-dt * 8)); if (Math.Abs(glowNow - (glow ? 1 : 0)) < .003) glowNow = glow ? 1 : 0;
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
        if (!move && !lens && spread.X == 0) Announce(now);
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
        barWidth = total + Room; barLeft = (w - barWidth) / 2; double drop = slide.X * (dh + gap + 26);
        double best = 1e9; int close = -1; double f = M.Clamp(fold.X), pull = M.Mix(1, M.Mix(Grip, Wide, near.X) / barWidth, f);
        for (int i = 0; i < n; i++)
        {
            var t = tiles[i]; double cx = x[i] + barLeft; t.S = sc[i] * t.Grow.X;
            if (spread.X == 0) cx = Math.Round((cx - u / 2) * k) / k + u / 2;                          // rest on the pixel grid
            t.X = cx; if (Math.Abs(cx - px) < best) { best = Math.Abs(cx - px); close = i; }
            double foot = h - Foot - (sc[i] - 1) * u * .15 + drop, lift = 0, size = u * t.S * t.Press.X * M.Mix(1, .48, f);
            if (t.Bounce >= 0) { double q = (now - t.Bounce) / .485; lift = q < .4 ? 15 * Math.Sin(q / .4 * Math.PI / 2) : q < .76 ? 15 * Math.Cos((q - .4) / .36 * Math.PI / 2) : 2 * Math.Sin((q - .76) / .24 * Math.PI); }
            double ix = w / 2 + (cx + t.Shift.X - w / 2) * pull, iy = foot - size - lift + 15 * f;
            if (dragging && t == held) { ix = dragX; iy = Math.Min(iy, dragY - size / 2); }
            bool crisp = f == 0 && spread.X == 0 && t.Press.Settled && t.Press.X == 1 && t.Grow.X == 1 && !dragging && t.Bounce < 0 && t.Shift.Settled && t.RestPx == Math.Round(u * k);
            if (crisp != t.Crisp && t.Rest != null) { t.Crisp = crisp; t.Icon.Brush = crisp ? t.Rest : t.Large; }
            double pad = crisp ? Math.Round(u * k) * .1 : size * k * .1, side = (crisp ? Math.Ceiling(Math.Round(u * k) * 1.2) : size * k * 1.2);
            t.Icon.Size = new((float)side); var top = iy * k - pad; t.Icon.AnchorPoint = Vector2.Zero;
            t.Icon.Offset = crisp ? new((float)Math.Round(ix * k - side / 2), (float)Math.Round(top), 0) : new((float)(ix * k - side / 2), (float)top, 0);
            if (t.Asks != t.Attention) Mark(t, t.Attention); t.Dot.Offset = new((float)Math.Round(cx * k - t.Dot.Size.X / 2), (float)Math.Round((h - gap - 7.2 + drop) * k), 0);
            t.Dot.Opacity = !s.Indicators ? 0 : t.Pending >= 0 ? (float)(.35 + .35 * Math.Sin((now - t.Pending) * 6)) : t.Running || t.Attention ? 1 : 0;
            Canvas.SetLeft(t.Key, cx - u * t.S / 2); Canvas.SetTop(t.Key, foot - u * t.S); t.Key.Width = t.Key.Height = Math.Max(1, u * t.S);
        }
        hot = engaged && inside && close >= 0 && !dragging ? close : -1;
        split.Size = new(Math.Max(1, (float)Math.Floor(k)), (float)(u * k)); split.Offset = new((float)Math.Round((tiles[n - 1].X - tiles[n - 1].S * u / 2 - .28 * u) * k), (float)((h - Foot - u + drop) * k), 0);
        split0.Size = split.Size; split0.Offset = new((float)Math.Round((tiles[0].X + tiles[0].S * u / 2 + .28 * u) * k), split.Offset.Y, 0);
        row.Opacity = dots.Opacity = split.Opacity = split0.Opacity = (float)(1 - M.Ease(M.Clamp(f / .6))); bed.Visual.Opacity = (float)(1 - M.Ease(M.Clamp((f - .5) / .5)));
        double gw = M.Mix(Grip, Wide, near.X), gh = M.Mix(Thin, Thick, near.X); gripShape.Size = new((float)(gw * k), (float)(gh * k)); gripShape.Offset = new((float)((w - gw) / 2 * k), (float)((h - Under - gh) * k)); gripShape.CornerRadius = new((float)(gh / 2 * k)); grip.Opacity = Hidden ? 0 : (float)M.Ease(M.Clamp((f - .5) / .5));
        Lamp(now, drop); Seat(drop); Outline(drop); Rim(now); Region(); Moved?.Invoke();
    }

    /// <summary>The bed's outline: flat at rest, one smooth swell over the lens. inset pulls it inward for the rim roll.</summary>
    Vector2[] Contour(double drop, double inset, out double crestX, out double crestY)
    {
        double f = M.Clamp(fold.X), gh = M.Mix(Thin, Thick, near.X), half = M.Mix(barWidth, M.Mix(Grip, Wide, near.X), f) / 2, lift = Store.Now.Contour ? spread.X * Store.Now.Magnification * u * 1.15 * (1 - f) : 0, y = M.Mix(h - gap - dh, h - Under - gh, f) + drop + .5, bottom = M.Mix(h - gap, h - Under, f) + drop - .5; inset = Math.Min(inset, (bottom - y) * .3);      // never an empty shape: DWM fails on one
        double r = Math.Min(Math.Max(2, dh * Store.Now.Corner - inset), (bottom - y) / 2 - inset), L = w / 2 - half + .5 + inset, R = w / 2 + half - .5 - inset;
        int i = Math.Clamp((int)pivot, 0, Math.Max(0, tiles.Count - 2)); double c = tiles.Count > 1 ? M.Mix(tiles[i].X, tiles[i + 1].X, pivot - i) : tiles[0].X, radius = u * (2.46 + Store.Now.Magnification * spread.X * .94), height = lift * 1.055;
        double Line(double x) => y + inset - height * (1 + Math.Cos(Math.PI * Math.Min(1, Math.Abs(x - c) / radius))) * .5;
        const int corner = 10, top = 72; var p = new Vector2[top + 1 + 4 * corner + 1]; int j = 0; bottom -= inset;
        void Curve(double x0, double y0, double x1, double y1, double x2, double y2) { for (int q = 0; q < corner; q++) { double t = (double)q / corner, v = 1 - t; p[j++] = new((float)((v * v * x0 + 2 * v * t * x1 + t * t * x2) * k), (float)((v * v * y0 + 2 * v * t * y1 + t * t * y2) * k)); } }
        double left = Line(L + r), right = Line(R - r);
        Curve(L, left + r, L, left, L + r, left);
        for (int q = 0; q <= top; q++) { double xx = M.Mix(L + r, R - r, q / (double)top); p[j++] = new((float)(xx * k), (float)(Line(xx) * k)); }
        Curve(R - r, right, R, right, R, right + r); Curve(R, bottom - r, R, bottom, R - r, bottom); Curve(L + r, bottom, L, bottom, L, bottom - r);
        p[j++] = p[0]; crestX = c; crestY = y - height; return p;
    }
    double crestX, crestY;
    void Outline(double drop)
    {
        bed.SetPath(Contour(drop, 0, out crestX, out crestY), Contour(drop, 7, out _, out _));
        bed.Band((h - gap + drop - 13.6) * k, (h - gap + drop) * k); bed.Shadow(barLeft * k, (h - gap - dh + drop) * k, barWidth * k, dh * k, slide.X > 1 ? 0 : (1 - .75 * spread.X * (Store.Now.Contour ? 1 : 0)) * (1 - M.Clamp(fold.X * 4)));
    }
    void Rim(double now)
    {
        double q = (now - glintAt) / .9, radius = 88;
        if (q is >= 0 and < 1) bed.Glint(M.Mix(barLeft, barLeft + barWidth, M.Ease(q)) * k, (h - gap - dh) * k, radius * 1.8 * k, .73 * Math.Sin(q * Math.PI));
        else bed.Glint(crestX * k, crestY * k, radius * k, Comfort.Saver ? 0 : .32 * spread.X);
    }
    /// <summary>One pass of light along the rim, after a confirmed output change.</summary>
    public void Glint() { if (Comfort.Still) return; Frame.Run(Begin); Wake(); bool Begin(double d, double now) { glintAt = now; return false; } }
    void Wave(double now)
    {
        double H = 19 + dh, r = dh * .315, time = now * 2.4, ox = barLeft, oy = h - gap - H + slide.X * (dh + gap + 26); var s = Store.Now; bool on = s.Waves && !Comfort.Still;
        const int n = 96; var line = new Vector2[n + 3]; int j = 0; void P(double x, double y) => line[j++] = new((float)((ox + x) * k), (float)((oy + y) * k));
        P(1, 19 + r); for (int i = 0; i <= n; i++)
        {
            double q = i / (double)n, env = Math.Pow(Math.Sin(q * Math.PI), 1.6), amp = on ? env * glowNow * (1.2 + 5 * Math.Pow(.5 + .5 * Math.Sin(q * 15 - time), 3) + 3 * Math.Pow(.5 + .5 * Math.Sin(q * 28 + time * 1.5), 2)) : 0;
            P(r + q * (barWidth - 2 * r), 19 - amp);
        }
        P(barWidth - 1, 19 + r);
        var body = Contour(slide.X * (dh + gap + 26), 0, out _, out _); if (spread.X > .02) { bed.SetWave(body, line); return; }
        var low = body.Where(v => v.Y > (oy + 19 + r) * k).ToArray(); bed.SetWave([.. line, .. low], line);
    }

    // ------------------------------------------------------------ caption and volume read-out share one glass tag
    Size tagSize; string tagKey = "";
    bool Label(double dt, double now)
    {
        bool hud = now < hudUntil && shown != null; var t = hud ? shown : Panel.Active is Fan ? null : focus ?? (hot >= 0 && Panel.Active == null && held == null && (shown != null || now - hotSince > .15) ? tiles[hot] : null);
        if (hot >= 0 && lastHot != hot) { lastHot = hot; hotSince = now; if (tagFade.X > 0) hotSince = now - 1; } if (hot < 0) lastHot = -1;
        if (t != null) { if (!hud) SetTag(t, t.Pin.Name, -1); shown = t; } else if (!hud && tagFade.X == 0) shown = null;
        tagFade.Target = t != null ? 1 : 0; bool move = tagFade.Step(dt, Comfort.Still ? 300 : 34);
        if (shown is { } at && tagFade.X > 0)
        {
            double lift = Store.Now.Contour ? 22 : 12, x = M.Clamp(at.X - tagSize.Width / 2, 6, w - tagSize.Width - 6), y = h - Foot - u * at.S - lift - tagSize.Height - (at.S > 1.02 ? 2 : -6);
            x = Math.Round(x * k) / k; y = Math.Round(y * k) / k; float X = (float)(x * k), Y = (float)(y * k), W = (float)(tagSize.Width * k), H = (float)(tagSize.Height * k), ax = (float)(at.X * k), a = (float)(5 * k);
            var p = Shapes.RoundRect(X + .5f, Y + .5f, W - 1, H - 1, (float)(9 * k)).ToList(); ax = Math.Clamp(ax, X + 14 * (float)k, X + W - 14 * (float)k);
            p.InsertRange(51, [new(ax + a, Y + H - .5f), new(ax, Y + H + a - 1), new(ax - a, Y + H - .5f)]); tag.SetPath([.. p]); tag.Shadow(0, 0, 0, 0, 0);
            tagText.Offset = new(X, Y, 0); double mx = x + tagSize.Width - 74, my = y + tagSize.Height / 2 - 2; bool m = meterValue >= 0;
            meterBack.Size = m ? new((float)(62 * k), (float)(4 * k)) : default; meter.Size = m ? new((float)(62 * k * meterValue), (float)(4 * k)) : default; meter.Offset = meterBack.Offset = new((float)(mx * k), (float)(my * k), 0);
        }
        tag.Visual.Opacity = (float)tagFade.X; tag.Visual.IsVisible = tagFade.X > 0;
        return move || hud || hot >= 0 && shown == null;
    }
    int lastHot = -1;
    void SetTag(Tile t, string text, double value)
    {
        meterValue = value; var key = text + (value >= 0); if (key == tagKey) return; tagKey = key;
        var e = new Border { Padding = value >= 0 ? new(12, 7, 84, 8) : new(11, 5, 11, 6), Child = Ui.Text(text, 12, value >= 0 ? 600 : 500) }; var bmp = Ui.Render(e, k); tagSize = e.DesiredSize;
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
        for (int i = 1; i < tiles.Count - 1; i++) if (i != from && (i < from ? p.X < tiles[i].X : p.X > tiles[i].X)) { to = i < from ? Math.Min(to, i) : i; }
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
            if (commit) { var pins = tiles.Where(x => x.Pinned && !x.Fixed && !(away && x == t) || x == t && !away).Select(x => x.Pin).ToArray(); Store.Set(s => s with { Pins = pins }); }   // dragging a running app into the row pins it; nothing is ever uninstalled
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
        var front = Desktop.LastApp; bool another = Keyboard.Modifiers == ModifierKeys.Shift; if (Panel.Active is Fan) Panel.CloseActive();
        if (t.Pin.Target == Catalog.Start) { StartPanel.For(screen).Toggle(); return; }
        if (t.Pin.Target == Catalog.Boat) { Bounce(t); SettingsWindow.Open(); return; }
        if (t.Windows.Length == 0 || another)
        {
            Bounce(t); Rewind.Remember("Before " + t.Pin.Name); if (t.Pin.Target != Catalog.Bin) { Frame.Run(Mark); Wake(); }
            if (await Catalog.Launch(t.Pin.Target) is { } why) { t.Pending = -1; App.Notice($"{t.Pin.Name} did not open. {why}"); }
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
    public IReadOnlyList<Tile> Tiles => tiles;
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
    bool ShouldTuck => Store.Saved.DockEdge switch { Edge.Auto => true, Edge.Maximized => Desktop.Maximized.Contains(screen.Handle), Edge.Hybrid => Desktop.Working.Contains(screen.Handle), _ => false };
    public void Settle() { if (inside || aim >= 0 || falling != null || Panel.Active is PlacePanel m && m.On(screen) || slots.Any(s => s.Pad.IsKeyboardFocused) || held != null || focus != null || Hosting || Panel.Active is Fan f && f.Dock == this) { if (!Hidden) { if (!ShouldTuck) Tuck(false); return; } } Tuck(Hidden || ShouldTuck); }
    public bool Tucked => tucked && !Hidden;
    /// <summary>The pointer came to the edge and stayed.</summary>
    public void Arrive(int stay = 900) { Tuck(false); leave.Stop(); leave.Interval = TimeSpan.FromMilliseconds(stay); leave.Start(); }
    /// <summary>The pointer is over the dock even if something of someone else's, such as Volt, stands in between.</summary>
    bool Over() { Native.GetCursorPos(out var p); return p.Y >= glassWin.Bounds.B - (dh + gap) * k && p.Y < glassWin.Bounds.B && p.X >= glassWin.Bounds.L + barLeft * k && p.X < glassWin.Bounds.L + (barLeft + barWidth) * k; }
    static bool Folds => Store.Saved.DockEdge == Edge.Hybrid;
    /// <summary>Only the handle is there.</summary>
    public bool Folded => Tucked && Folds;
    /// <summary>x from the middle and y from the bottom of the screen, in DIPs: near widens the handle, on opens the dock.</summary>
    public static (bool near, bool on) Zone(double x, double y) => (Math.Abs(x) < 140 && y is >= 0 and < 70, Math.Abs(x) < 85 && y is >= 0 and < 18);
    public (bool near, bool on) Reach(Point32 p) => Zone((p.X - (screen.Bounds.L + screen.Bounds.R) / 2.0) / k, (screen.Bounds.B - 1 - p.Y) / k);
    public void Near(bool on) { if (near.Target > 0 == on) return; near.Target = on ? 1 : 0; dirty = true; Wake(); }
    void Tuck(bool on) { if (Hidden) on = true; if (tucked && !on) Fill(); tucked = on; slide.Target = on && (Hidden || !Folds) ? 1.25 : 0; fold.Target = on && Folds ? 1 : 0; if (!on || Hidden) near.Target = 0; if (!on) region = default; dirty = true; Wake(); }

    /// <summary>Tells Volt where the shoulders are, once things have come to rest.</summary>
    Point32? visit;
    /// <summary>A place beside the open Today page, offered instead of the right shoulder for as long as the page is there.</summary>
    public Point32? Visit { set { if (visit == value) return; visit = value; dirty = true; Wake(); } }
    void Announce(double now)
    {
         var key = $"{barLeft:0},{barWidth:0},{tucked},{gap},{dh},{Hosting},{visit}"; if (key == lastKey) return; lastKey = key; lastGeometry = now;
        int X(double v) => (int)Math.Round(glassWin.Bounds.L + v * k); int top = (int)Math.Round(glassWin.Bounds.T + (h - gap - dh) * k); bool ok = !tucked && !Hosting && !Scenes.Quiet;
        Bridge.Geometry(new()
        {
            ["monitor"] = screen.Name, ["revision"] = ++geometryRevision, ["scale"] = k, ["visible"] = ok, ["edge"] = "bottom", ["bounds"] = new JsonArray(X(barLeft), top, X(barLeft + barWidth), glassWin.Bounds.B),
            ["exclusions"] = new JsonArray(new JsonArray(X(tiles[0].X + u), top, X(barLeft + barWidth - Room - u), glassWin.Bounds.B)),
            ["perches"] = new JsonArray(new JsonArray(X(barLeft + 14), top), visit is { } v ? new JsonArray(v.X, v.Y) : new JsonArray(X(barLeft + barWidth - 14), top)),
        });
    }
    string lastKey = "";
}
