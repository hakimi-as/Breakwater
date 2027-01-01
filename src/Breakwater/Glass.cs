using System.Numerics;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;
namespace Breakwater;

/// <summary>What the desktop allows right now: motion, transparency, contrast.</summary>
static class Comfort
{
    static readonly Windows.UI.ViewManagement.UISettings ui = new();
    public static bool Saver { get; private set; }
    public static bool Still { get; private set; }
    public static bool Opaque { get; private set; }
    public static bool HighContrast { get; private set; }
    public static event Action? Changed;
    public static void Start()
    {
        void Later() => App.Ui.BeginInvoke(Read);
        ui.AnimationsEnabledChanged += (_, _) => Later();
        ui.AdvancedEffectsEnabledChanged += (_, _) => Later();
        System.Windows.SystemParameters.StaticPropertyChanged += (_, e) => { if (e.PropertyName == "HighContrast") Later(); };
        Windows.System.Power.PowerManager.EnergySaverStatusChanged += (_, _) => Later();
        Store.Changed += Read;
        Read();
    }
    public static void Read()
    {
        bool saver = Windows.System.Power.PowerManager.EnergySaverStatus == Windows.System.Power.EnergySaverStatus.On && Store.Now.BatterySaver;
        bool still = !ui.AnimationsEnabled || Store.Now.ReduceMotion, hc = System.Windows.SystemParameters.HighContrast, opaque = !ui.AdvancedEffectsEnabled || hc || saver || Scenes.Current == "Gaming";
        if ((saver, still, hc, opaque) == (Saver, Still, HighContrast, Opaque)) return;
        (Saver, Still, HighContrast, Opaque) = (saver, still, hc, opaque);
        Changed?.Invoke();
    }
}

/// <summary>One piece of glass, drawn by the Windows compositor: contact shadow, live backdrop, an optical roll held to the rim, tint, sheen and a lit edge.</summary>
sealed class GlassBody
{
    static Compositor C => Compose.C;
    public readonly ContainerVisual Visual = C.CreateContainerVisual();
    readonly SpriteVisual shadow = C.CreateSpriteVisual(), back = C.CreateSpriteVisual(), roll = C.CreateSpriteVisual();
    readonly ShapeVisual art = C.CreateShapeVisual();
    readonly CompositionPathGeometry core = C.CreatePathGeometry(), fold = C.CreatePathGeometry(), bevel = C.CreatePathGeometry(), outline = C.CreatePathGeometry(), ring = C.CreatePathGeometry(), wave = C.CreatePathGeometry(), crest = C.CreatePathGeometry();
    readonly CompositionColorBrush tint = C.CreateColorBrush(), deep = C.CreateColorBrush(), turn = C.CreateColorBrush();
    readonly CompositionLinearGradientBrush sheen = C.CreateLinearGradientBrush(), slope = C.CreateLinearGradientBrush(), facet = C.CreateLinearGradientBrush(), rim = C.CreateLinearGradientBrush(), wash = C.CreateLinearGradientBrush(), lip = C.CreateLinearGradientBrush(), band = C.CreateLinearGradientBrush();
    readonly CompositionRadialGradientBrush shine = C.CreateRadialGradientBrush(), inner = C.CreateRadialGradientBrush();
    readonly CompositionBrush live = Compose.LiveBackdrop(), live2 = Compose.LiveBackdrop();
    CompositionBrush? pane, edge; readonly bool dock; readonly double k; readonly int level; bool keel, lone = true;
    /// <summary>No strip beside the shelf: then its edge has the whole of the light, and otherwise the strip has the far end of it.</summary>
    public bool Lone { set { if (lone == value) return; lone = value; if (keel) Light(); } }
    readonly CompositionSpriteShape shineShape, waveShape, crestShape; readonly CompositionSpriteShape? bandShape;
    int shadowPad;

    /// <summary>level: how high it floats. 1 the dock, 2 panels, 3 tags and menus; 4 is a piece of the dock that carries words.</summary>
    public GlassBody(bool dock, double scale, float radius, int level = 2)
    {
        (this.dock, k, this.level) = (dock, scale, dock && level == 2 ? 1 : level);
        foreach (var v in new Visual[] { back, roll, art }) v.RelativeSizeAdjustment = Vector2.One;
        // A clip whose path is still empty makes DWM itself fail (0x88982F04) and takes the desktop down with it. Every geometry starts with a real path.
        foreach (var g in new[] { outline, ring, wave, crest, core, fold, bevel }) g.Path = Shapes.Path(true, Shapes.RoundRect(0, 0, 1, 1, .1f));
        back.Clip = C.CreateGeometricClip(outline); roll.Clip = C.CreateGeometricClip(ring);
        Light();
        CompositionSpriteShape Add(CompositionGeometry g, CompositionBrush? fill, CompositionBrush? stroke = null, double width = 1)
        {
            var s = C.CreateSpriteShape(g); s.FillBrush = fill; s.StrokeBrush = stroke; s.StrokeThickness = (float)width; art.Shapes.Add(s); return s;
        }
        Add(outline, tint); Add(ring, slope); Add(core, deep); Add(outline, sheen);
        if (dock) { band.MappingMode = CompositionMappingMode.Absolute; Stops(band, new(0, 0), new(0, 1), foot); bandShape = Add(outline, band); }
        waveShape = Add(wave, wash);
        Add(outline, null, rim, Math.Max(1, Math.Floor(k)));                                     // one physical pixel catches the light
        Add(fold, null, turn, px); Add(bevel, null, facet, 2 * px);
        crestShape = Add(crest, null, lip, k);
        shine.MappingMode = CompositionMappingMode.Absolute;
        foreach (var (at, _) in fall) shine.ColorStops.Add(C.CreateColorGradientStop(at, Ui("#e5f0ff00")));
        inner.MappingMode = CompositionMappingMode.Absolute; foreach (var (at, _) in fall) inner.ColorStops.Add(C.CreateColorGradientStop(at, Ui("#c9dfff00"))); if (!dock) Add(outline, inner);
        shineShape = Add(outline, null, shine, dock ? 2 * k : Math.Max(1, Math.Floor(k)));
        foreach (var v in new Visual[] { shadow, back, roll, art }) Visual.Children.InsertAtTop(v);
        SetShadow(radius); Glow(0);
    }

    public static Windows.UI.Color Ui(string css) { var c = Finish.Css(css); return Windows.UI.Color.FromArgb(c.A, c.R, c.G, c.B); }
    float px => Math.Max(1, (float)Math.Floor(k));
    /// <summary>What does not depend on the colour: how light lies on the pane and along its edge.</summary>
    void Light()
    {
        string W(double a) => $"#ffffff{(int)Math.Round(255 * a):x2}"; string B(double a) => $"#000000{(int)Math.Round(255 * a):x2}";
        if (!keel)
        {
            Stops(rim, new(0, 0), new(.15f, 1), (0, "#ffffffba"), (.48, "#f1f9ff5e"), (1, "#e6e9ff2e")); Stops(slope, new(0, 0), new(0, 1), (0, W(0)), (1, W(0))); Stops(facet, new(0, 0), new(0, 1), (0, W(0)), (1, W(0))); turn.Color = Ui(B(0));
            if (dock) Stops(sheen, new(.2f, 0), new(.8f, 1), (0, "#ffffff16"), (.35, "#ffffff02"), (.54, "#0608120c"), (1, "#ffffff0e"));
            else Stops(sheen, new(0, 0), new(1, 1), (0, "#ffffff11"), (.52, "#ffffff00"), (1, "#ffffff05")); return;
        }
        // A cut edge: polished outside, a dark return, then a bevel. The light stands above, to the left.
        bool hc = Comfort.HighContrast; double m = level switch { 1 or 4 => 1, 2 => .76, _ => .68 }, up = level == 1 ? .04 : .03;
        if (hc) Stops(rim, new(0, 0), new(1, 1), (0, "#ffffff"), (1, "#ffffff")); else if (level == 1 && lone) Stops(rim, new(0, 0), new(1, 1), (0, W(.58)), (.22, W(.36)), (.52, W(.12)), (.78, W(.09)), (1, W(.23))); else if (level == 1) Stops(rim, new(0, 0), new(1, 1), (0, W(.58)), (.28, W(.36)), (.67, W(.12)), (1, W(.09))); else if (level == 4) Stops(rim, new(0, 0), new(1, 1), (0, W(.1)), (.3, W(.09)), (1, W(.23))); else Stops(rim, new(0, 0), new(1, 1), (0, W(.62 * m)), (.18, W(.36 * m)), (.48, W(.16 * m)), (.75, W(.1 * m)), (1, W(.26 * m)));
        if (hc) m = up = 0; turn.Color = Ui(B(.38 * m)); Stops(facet, new(0, 0), new(0, 1), (0, W(.1 * m)), (.28, W(0)), (.78, B(.12 * m)), (1, W(.13 * m)));
        Stops(slope, new(0, 0), new(0, 1), (0, W(.08 * m)), (.5, W(0)), (.5, B(0)), (1, B(.18 * m))); Stops(sheen, new(0, 0), new(.7f, 1), (0, W(up)), (.38, W(0)), (.45, B(0)), (1, B(hc ? 0 : .07)));
    }
    /// <summary>One material at every height. Text on panels has nine tenths of ink under it. The dock lets more of the desktop through, and its strip never less ink than white words need over white.</summary>
    void Keel(Settings s, double seconds)
    {
        bool hc = Comfort.HighContrast, opaque = Comfort.Opaque; Windows.UI.Color Ink(double a) => Windows.UI.Color.FromArgb((byte)Math.Round(255 * M.Clamp(a)), 0x11, 0x15, 0x18);
        double all = level switch { 1 => M.Clamp(.68 * s.Tint, 0, .97), 4 => M.Clamp(.68 * Math.Max(1, s.Tint), 0, .97), 3 => .93, _ => .91 }, rim0 = Math.Min(.58, all);
        Fade(tint, hc ? Ui("#000000") : opaque ? Ui(dock ? "#101317" : "#191d21") : Ink(rim0), seconds); Fade(deep, Ink(opaque ? 0 : 1 - (1 - all) / (1 - rim0)), seconds);
        pane ??= Compose.LiveBackdrop(level switch { 1 or 4 => .85f, 2 => .2f, _ => .16f }); edge ??= Compose.LiveBackdrop(.9f);
        back.Brush = opaque ? null : pane; roll.Brush = opaque ? null : edge; back.Opacity = roll.Opacity = 1; back.IsVisible = roll.IsVisible = !opaque;
    }
    static void Stops(CompositionLinearGradientBrush b, Vector2 from, Vector2 to, params (double at, string css)[] stops)
    {
        b.StartPoint = from; b.EndPoint = to; b.ColorStops.Clear();
        foreach (var (at, css) in stops) b.ColorStops.Add(C.CreateColorGradientStop((float)at, Ui(css)));
    }
    static void Fade(CompositionColorBrush b, Windows.UI.Color to, double seconds)
    {
        if (seconds <= 0 || Comfort.Still) { b.StopAnimation("Color"); b.Color = to; return; }
        var a = C.CreateColorKeyFrameAnimation();
        a.InterpolationColorSpace = CompositionColorSpace.RgbLinear;                              // colours cross in linear light
        a.InsertKeyFrame(1, to); a.Duration = TimeSpan.FromSeconds(seconds); b.StartAnimation("Color", a);
    }

    public void SetFinish(Finish f, double seconds = .52, float soft = 1)
    {
        var s = Store.Now; bool cut = f.Name == "Keel"; if (cut || keel != cut) { bool other = keel != cut; keel = cut; Light(); if (other) { SetShadow(round); Again(); } } if (keel) { Keel(s, seconds); return; } deep.Color = Ui("#00000000");
        if (level == 4) f = f with { Tint = f.Surface[..7] + "e8", Blur = 14 };
        var c = Ui(dock ? f.Tint : f.Surface);
        bool opaque = Comfort.Opaque;
        if (opaque) c = Comfort.HighContrast ? Windows.UI.Color.FromArgb(255, 0, 0, 0) : Ui(f.Surface[..7]);
        else if (dock && level != 4) c.A = (byte)Math.Min(255, c.A * s.Tint);
        Fade(tint, c, seconds);
        // The clear finishes let the sharp desktop through and keep the blur to the rim; the milky ones are blurred right across.
        back.Brush = opaque ? null : live;
        back.Opacity = (float)(dock ? Math.Min(1, f.Blur * s.Clarity / 7) : soft);
        roll.Brush = opaque || !dock || back.Opacity >= .95f ? null : live2;
        roll.Opacity = .85f; roll.IsVisible = roll.Brush != null; back.IsVisible = !opaque;
        rim.ColorStops[0].Color = Comfort.HighContrast ? Ui("#ffffff") : dock ? Ui(f.Blur < 14 && Array.IndexOf(Finish.All, f) < 5 ? "#ffffff9b" : f.Rim + "9b") : Ui("#ffffff40");
        rim.ColorStops[1].Color = Comfort.HighContrast ? Ui("#ffffff") : dock ? Ui("#f1f9ff4e") : Ui("#ffffff1e");
        rim.ColorStops[2].Color = Comfort.HighContrast ? Ui("#ffffff") : dock ? Ui("#e6e9ff22") : Ui("#ffffff14");
    }

    /// <summary>Outline in physical pixels, clockwise. inner: the same outline pulled in by the width of the rim roll, or null.</summary>
    public void SetPath(Vector2[] pts, Vector2[]? inner = null)
    {
        last = [pts]; if (keel) { Cut(); return; }
        outline.Path = Shapes.Path(true, pts);
        if (inner != null && roll.IsVisible) ring.Path = Shapes.Path(true, pts, inner);
    }

    Vector2[][]? last;
    void Again() { if (last is { } p && !bare) { if (keel) Cut(); else SetPaths(p); } }
    /// <summary>The pane and the three lines of its edge. The outline runs through the middle of the outermost pixel.</summary>
    void Cut()
    {
        var p = last!; Vector2[][] In(float d) => [.. p.Select(f => Shapes.Inset(f, d * px))]; var c = In(level switch { 1 or 4 => 5, 2 => 4, _ => 3 });
        outline.Path = Shapes.Path(true, p); core.Path = Shapes.Path(true, c); ring.Path = Shapes.Path(true, [.. p, .. c]); fold.Path = Shapes.Path(true, In(1)); bevel.Path = Shapes.Path(true, In(2.5f));
    }
    bool bare;
    /// <summary>Only the shadow, for a surface that WPF paints itself. Anything more would run a frame ahead of it.</summary>
    public void Bare() { bare = true; back.IsVisible = roll.IsVisible = art.IsVisible = false; back.Brush = roll.Brush = null; }
    ShapeVisual? plain; SpriteVisual? line;
    /// <summary>The resting notch, drawn here in full while its own window is out of the way of the pointer.</summary>
    public void Sliver(bool on, string css, double centre, double width, double bottom, double k)
    {
        if (plain == null)
        {
            if (!on) return;
            plain = C.CreateShapeVisual(); plain.RelativeSizeAdjustment = Vector2.One; plain.Shapes.Add(C.CreateSpriteShape(outline)); plain.Shapes.Add(C.CreateSpriteShape(outline)); line = C.CreateSpriteVisual(); var shade = C.CreateLinearGradientBrush(); Stops(shade, new(0, 0), new(1, 0), (0, "#e3e5ec00"), (.35, "#e3e5ec"), (.65, "#e3e5ec"), (1, "#e3e5ec00")); line.Brush = shade; Visual.Children.InsertAtTop(plain); Visual.Children.InsertAtTop(line);
        }
        plain.IsVisible = line!.IsVisible = on; if (!on) return;
        // In high contrast a white one stands behind, larger by its edge. Always a brush, clear or white: one that is only set later is not drawn.
        bool hc = Comfort.HighContrast; var (rim, face) = ((CompositionSpriteShape)plain.Shapes[0], (CompositionSpriteShape)plain.Shapes[1]); rim.FillBrush = C.CreateColorBrush(Ui(hc ? "#ffffff" : "#ffffff00")); face.FillBrush = C.CreateColorBrush(Ui(css));
        face.CenterPoint = new((float)centre, 0); face.Scale = hc ? new((float)(1 - 2 * k * .52 / width), (float)(1 - k / bottom)) : Vector2.One;
        line.Size = new((float)width, (float)k); line.Offset = new((float)(centre - width / 2), (float)(bottom - 2 * k), 0);
    }
    /// <summary>Several pieces cut from one sheet.</summary>
    public void SetPaths(Vector2[][] pieces) { last = pieces; if (keel && !bare) Cut(); else outline.Path = Shapes.Path(true, pieces); }

    /// <summary>Shade along the foot of the dock, in pixels, so the lights there show over a bright wallpaper.</summary>
    public void Band(double top, double bottom)
    {
        if (bandShape == null) return; band.StartPoint = new(0, (float)top); band.EndPoint = new(0, (float)bottom); bandShape.FillBrush = band; bool dim = !keel && !Comfort.HighContrast; if (shaded != dim) { shaded = dim; Stops(band, band.StartPoint, band.EndPoint, shaded ? foot : [(0, "#00000000"), (1, "#00000000")]); }
    }
    static readonly (double, string)[] foot = [(0, "#080d1900"), (.3, "#080d191a"), (.68, "#080d194a"), (1, "#080d196b")]; bool shaded = true, unlit = true;
    static readonly (float at, double part)[] fall = [(0, 1), (.22f, .86), (.52f, .42), (.8f, .12), (1, 0)];
    /// <summary>Light on the rim around a point. peak: its opacity there. within: the same for the faint light inside, of radius reach.</summary>
    public void Glint(double x, double y, double radius, double peak, double within = 0, double reach = 1)
    {
        shine.EllipseCenter = new((float)x, (float)y); shine.EllipseRadius = new((float)radius); if (Comfort.HighContrast) peak = 0;       // clear, not taken away: a brush that is only set later is not drawn
        for (int i = 0; i < fall.Length; i++) shine.ColorStops[i].Color = Windows.UI.Color.FromArgb((byte)(M.Clamp(peak * fall[i].part) * 255), 229, 240, 255);
        if (dock || within == 0 && unlit) return; unlit = within == 0; if (Comfort.HighContrast) within = 0; inner.EllipseCenter = shine.EllipseCenter; inner.EllipseRadius = new((float)reach); for (int i = 0; i < fall.Length; i++) inner.ColorStops[i].Color = Windows.UI.Color.FromArgb((byte)Math.Round(M.Clamp(within * fall[i].part) * 255), 201, 223, 255);
    }

    // ---- album light inside the rim
    float glow = -1;
    public void Glow(double amount)
    {
        if (Math.Abs(glow - amount) < .001) return;
        glow = (float)amount;
        waveShape.FillBrush = glow > 0 ? wash : null; crestShape.StrokeBrush = glow > 0 ? lip : null;
        Colours();
    }
    Color tone = Finish.Css("#526da1"), lit = Finish.Css("#49afd3"), pale = Finish.Css("#c5f5ff");
    public void Album(Color t, Color l, Color p) { (tone, lit, pale) = (t, l, p); Colours(); }
    void Colours()
    {
        if (glow <= 0) return;
        string H(Color c, double a) => $"#{c.R:x2}{c.G:x2}{c.B:x2}{(int)(255 * a * glow):x2}";
        Stops(wash, new(0, 0), new(1, 0), (0, H(tone, 0)), (.28, H(tone, .23)), (.85, H(lit, .61)), (1, H(tone, .25)));
        Stops(lip, new(0, 0), new(1, 0), (0, H(Colors.White, 0)), (.5, H(lit, .46)), (.87, H(pale, .85)), (1, H(Colors.White, .16)));
    }
    public void SetWave(Vector2[] body, Vector2[] line) { wave.Path = Shapes.Path(true, body); crest.Path = Shapes.Path(false, line); }

    // ---- contact shadow: computed once per radius, stretched as a nine-grid, hollow so the glass never darkens itself
    (double dy, double blur, double alpha)[] Layers => keel ? level switch { 1 or 4 => [(8, 24, .27), (2, 5, .29)], 2 => [(14, 38, .42), (2, 6, .36)], _ => [(10, 28, .4), (2, 4, .38)] } : dock ? [(5, 15, .333), (1, 3, .4)] : [(20, 58, .333), (4, 10, .2)];
    readonly Dictionary<double, CompositionBrush> soft = []; float round; double worn = -1;
    public void SetShadow(float radius) { round = radius; soft.Clear(); worn = -1; Wear(double.MaxValue); }
    /// <summary>The corner and the fixed margin inside it. A surface too low for the full fall-off gets a smaller margin: the hole would otherwise be taller than the surface and show below it.</summary>
    public static (double radius, double inside) Margin(double low, double radius, double fall) => low >= 2 * Math.Ceiling(radius + fall) ? (radius, Math.Ceiling(radius + fall)) : low >= 2 * Math.Ceiling(radius) ? (radius, Math.Ceiling(radius)) : Math.Max(1, Math.Floor(low / 8) * 4) is var r ? (r, r) : default;
    void Wear(double low)
    {
        var (r, inside) = Margin(low, round, Layers.Max(l => l.blur) * k); double key = r * 1000 + inside; if (key == worn) return; worn = key;
        if (!soft.TryGetValue(key, out var b)) soft[key] = b = Cut(r, (int)inside); shadow.Brush = b;
    }
    CompositionBrush Cut(double r, int inside)
    {
        Tally.Hit("shadow"); var layers = Layers;
        double reach = layers.Max(l => l.dy + l.blur) * k;
        shadowPad = (int)Math.Ceiling(reach); int inset = shadowPad + inside, n = inset * 2 + 3;
        var px = new byte[n * n * 4]; double a = shadowPad, b = n - shadowPad;
        double Sd(double x, double y) { double hx = (b - a) / 2, q = Math.Abs(x - n / 2.0) - hx + r, w = Math.Abs(y - n / 2.0) - hx + r; return Math.Sqrt(Math.Pow(Math.Max(q, 0), 2) + Math.Pow(Math.Max(w, 0), 2)) + Math.Min(Math.Max(q, w), 0) - r; }
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                double clear = M.Clamp(Sd(x + .5, y + .5) + .5), left = 1;
                if (clear > 0) foreach (var (dy, blur, alpha) in layers) left *= 1 - alpha * (1 - M.Ease(M.Clamp(Sd(x + .5, y + .5 - dy * k) / (blur * k) + .5)));
                px[(y * n + x) * 4 + 3] = (byte)(255 * (1 - left) * clear);
            }
        var brush = C.CreateNineGridBrush();
        brush.Source = Compose.Brush(BitmapSource.Create(n, n, 96, 96, PixelFormats.Pbgra32, null, px, n * 4));
        brush.SetInsets(inset); return brush;
    }
    public void Shadow(double x, double y, double w, double h, double opacity)
    {
        if (opacity > .01) Wear(Math.Min(w, h)); shadow.Offset = new((float)(x - shadowPad), (float)(y - shadowPad), 0);
        shadow.Size = new((float)(w + 2 * shadowPad), (float)(h + 2 * shadowPad)); shadow.Opacity = (float)opacity;
    }
}

/// <summary>A click-through window holding composition visuals.</summary>
sealed class Overlay : IDisposable
{
    public readonly nint Hwnd; readonly DesktopWindowTarget target;
    public readonly ContainerVisual Root = Compose.C.CreateContainerVisual();
    public Rect32 Bounds { get; private set; }
    public bool Shown { get; private set; }
    public Overlay(string title, Rect32 r) { Hwnd = Native.Overlay(title, Bounds = r); target = Compose.Target(Hwnd); Root.RelativeSizeAdjustment = Vector2.One; target.Root = Root; }
    public void Move(Rect32 r) { if (r == Bounds) return; Bounds = r; Native.SetWindowPos(Hwnd, 0, r.L, r.T, r.W, r.H, Native.NoActivate | Native.NoZ); }
    /// <summary>Records a move made elsewhere, in one batch with another window.</summary>
    public void Moved(Rect32 r) => Bounds = r;
    public void Show(bool on) { if (Shown == on) return; Shown = on; Native.SetWindowPos(Hwnd, -1, 0, 0, 0, 0, Native.NoActivate | Native.NoMove | Native.NoSize | (on ? Native.ShowIt : Native.HideIt)); }
    public void Dispose() { target.Dispose(); Native.DestroyWindow(Hwnd); }
}
