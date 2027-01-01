using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>What puts a moving wallpaper on a window.</summary>
interface IReel : IDisposable
{
    bool Lost { get; }
    double Cost { get; }
    double Ready { get; }
    /// <summary>False when nothing has changed since the last time.</summary>
    bool Draw(double t, int w, int h);
    void Paint(nint to, int w, int h, bool now = false);
    /// <summary>1920 by 1080, as it looks at that second.</summary>
    byte[] Photo(double t);
}

/// <summary>How often something happens in a world.</summary>
enum Often { Minor, Animal, People, Weather, Rare, Legend, Secret }
/// <summary>Something that can happen. Needs: what it must have for itself, such as the road. Rest: seconds before it may happen again.</summary>
record Event(string Name, Often Often, double Weight, int Rest, string[] Needs, Func<IEnumerable<int>> Play, Func<bool>? When = null);

/// <summary>A wallpaper that is a small place where things happen. It is drawn on one grid of 480 by 270, twelve times a second, without the graphics card, and time only passes there while somebody can see it.</summary>
abstract class World : IReel
{
    public const int W = 480, H = 270, Beat = 12;
    /// <summary>What a pixel belongs to. Things are drawn on some of these only, and so pass behind the others.</summary>
    protected const int Sky = 1, Mesa = 2, Flat = 4, Ground = 8, House = 16, Front = 32, Weed = 64, All = 127;
    protected readonly int[] Px = new int[W * H], Lit, Dark; protected readonly byte[] Of; protected readonly Random Dice; protected int Now; protected readonly Paper Paper;
    readonly Dictionary<string, (int w, int h, int[] px)> sprites = []; readonly List<(Event? of, IEnumerator<int> it)> running = []; readonly Dictionary<string, int> rested = []; readonly int[] next = new int[7];
    public bool Lost => false; public double Cost { get; private set; } public double Ready { get; }
    public Event[] Events { get; protected set; } = []; public IEnumerable<string> Running => running.Where(r => r.of != null).Select(r => r.of!.Name);
    /// <summary>Left to itself. Off while single events are looked at.</summary>
    public bool Free = true;

    protected World(Paper p, int? seed)
    {
        var s = Stopwatch.GetTimestamp(); Paper = p; Dice = seed is { } n ? new(n) : new(); (Lit, _, _) = Read("plate"); (Dark, _, _) = Read("dark"); var (m, _, _) = Read("mask"); Of = [.. m.Select(c => (byte)(1 << (c & 255)))];
        var (sheet, w, _) = Read("sprites"); foreach (var l in File.ReadAllLines(Path.Combine(Wall.Folder, p.Id + ".sprites.txt"))) if (l.Split(' ') is [var name, var a, var b, var c, var d]) { int x = int.Parse(a), y = int.Parse(b), sw = int.Parse(c), sh = int.Parse(d); var px = new int[sw * sh]; for (int i = 0; i < sh; i++) Array.Copy(sheet, (y + i) * w + x, px, i * sw, sw); sprites[name] = (sw, sh, px); }
        Ready = Stopwatch.GetElapsedTime(s).TotalMilliseconds;
    }
    /// <summary>The world of a wallpaper.</summary>
    public static World Open(Paper p, int? seed = null) => p.Id switch { "W1" => new Petrol(p, seed), _ => throw new InvalidOperationException("no such world: " + p.Id) };
    (int[] px, int w, int h) Read(string part) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreImageCache; b.UriSource = new(Path.Combine(Wall.Folder, $"{Paper.Id}.{part}.png")); b.EndInit(); var c = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); var px = new int[c.PixelWidth * c.PixelHeight]; c.CopyPixels(px, c.PixelWidth * 4, 0); return (px, c.PixelWidth, c.PixelHeight); }

    // ------------------------------------------------------------ time
    /// <summary>Seconds between two of a kind.</summary>
    static readonly (int from, int to)[] gaps = [(8, 28), (25, 80), (40, 130), (240, 600), (210, 600), (900, 2700), (3600, 9000)];
    public static (int from, int to) Gap(Often o) => gaps[(int)o];
    void Plan(Often o, bool first = false) { var (a, b) = Gap(o); next[(int)o] = Now + Beat * (first ? (int)((o < Often.Weather ? .15 : .5) * a + Dice.NextDouble() * (b - a) * .5) : Dice.Next(a, b)); }
    bool Busy(string what) => running.Any(r => r.of != null && r.of.Needs.Contains(what));
    public bool Can(Event e) => !e.Needs.Any(Busy) && e.When?.Invoke() != false;
    public void Play(Event e) { rested[e.Name] = Now + e.Rest * Beat; running.Add((e, e.Play().GetEnumerator())); }
    /// <summary>Goes on beside everything else.</summary>
    protected void Also(IEnumerable<int> it) => running.Add((null, it.GetEnumerator()));
    public void Step()
    {
        if (Now++ == 0) foreach (var o in Enum.GetValues<Often>()) Plan(o, true); foreach (var l in layers) l.Clear();
        if (Free) foreach (var o in Enum.GetValues<Often>()) if (Now >= next[(int)o]) { var can = Events.Where(e => e.Often == o && Now >= rested.GetValueOrDefault(e.Name) && Can(e)).ToArray(); if (can.Length == 0) { next[(int)o] = Now + 5 * Beat; continue; } double at = Dice.NextDouble() * can.Sum(e => e.Weight); Play(can.FirstOrDefault(e => (at -= e.Weight) <= 0) ?? can[^1]); Plan(o); }
        for (int i = 0; i < running.Count; i++) if (!running[i].it.MoveNext()) running.RemoveAt(i--);
        Live();
    }
    /// <summary>Everything is as it was before anything happened.</summary>
    public abstract bool Settled { get; }
    /// <summary>What goes on all the time.</summary>
    protected abstract void Live();
    /// <summary>The place itself, before anything stands in it.</summary>
    protected abstract void Ground_();
    protected static IEnumerable<int> Wait(double seconds) { for (int i = (int)(seconds * Beat); i > 0; i--) yield return 0; }
    protected double Roll(double a, double b) => a + Dice.NextDouble() * (b - a);
    protected double T => Now / (double)Beat;

    // ------------------------------------------------------------ drawing
    /// <summary>From the back to the front. What is put on one is drawn in this beat only.</summary>
    protected enum On { Sky, Far, Verge, Yard, Road, Air } readonly List<Action>[] layers = [.. Enumerable.Range(0, 6).Select(_ => new List<Action>())];
    protected void Put(On on, Action a) => layers[(int)on].Add(a);
    protected void Render() { Ground_(); foreach (var l in layers) foreach (var a in l) a(); }
    static readonly int[] bayer = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
    /// <summary>In steps, with a pattern between them, as pixel art shades.</summary>
    protected static double Steps(double v, int x, int y, int n = 4) => Math.Min(n, Math.Floor(v * n + (bayer[(y & 3) * 4 + (x & 3)] + .5) / 16)) / n;
    protected static double Hash(int a, int b = 0) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216.0; }
    protected static double Noise(double x, double y) { int i = (int)Math.Floor(x), j = (int)Math.Floor(y); double u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (Hash(i, j) * (1 - u) + Hash(i + 1, j) * u) * (1 - v) + (Hash(i, j + 1) * (1 - u) + Hash(i + 1, j + 1) * u) * v; }
    protected static double Ease(double a, double b, double x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    protected static int Mix(int a, int b, double k) { int q = (int)(Math.Clamp(k, 0, 1) * 256); int M(int s) => (((a >> s & 255) * (256 - q) + (b >> s & 255) * q) >> 8) << s; return M(16) | M(8) | M(0); }
    protected static int Sum(int a, int b, double k) { int M(int s) => Math.Clamp((a >> s & 255) + (int)((b >> s & 255) * k), 0, 255) << s; return M(16) | M(8) | M(0); }
    protected static int Dim(int a, double k) { int M(int s) => Math.Clamp((int)((a >> s & 255) * k), 0, 255) << s; return M(16) | M(8) | M(0); }
    protected void Dot(double x, double y, int c, double a = 1, int on = All) { int X = (int)Math.Floor(x), Y = (int)Math.Floor(y); if (X < 0 || Y < 0 || X >= W || Y >= H) return; int i = Y * W + X; if ((Of[i] & on) != 0) Px[i] = a >= 1 ? c : Mix(Px[i], c, a); }
    protected void Add(double x, double y, int c, double a, int on = All) { int X = (int)Math.Floor(x), Y = (int)Math.Floor(y); if (X < 0 || Y < 0 || X >= W || Y >= H) return; int i = Y * W + X; if ((Of[i] & on) != 0) Px[i] = Sum(Px[i], c, a); }
    protected void Box(double x, double y, int w, int h, int c, double a = 1, int on = All) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Dot(x + i, y + j, c, a, on); }
    protected void Glow(double x, double y, double rx, double ry, int c, double a, int on = All) { for (int j = (int)(y - ry); j <= y + ry; j++) for (int i = (int)(x - rx); i <= x + rx; i++) { double d = 1 - Math.Sqrt((i - x) * (i - x) / (rx * rx) + (j - y) * (j - y) / (ry * ry)); if (d > 0) Add(i, j, c, a * Steps(d * d, i, j, 5), on); } }
    protected void Oval(double x, double y, double rx, double ry, int c, double a = 1, int on = All) { for (int j = (int)Math.Floor(y - ry); j <= y + ry; j++) for (int i = (int)Math.Floor(x - rx); i <= x + rx; i++) if ((i + .5 - x) * (i + .5 - x) / (rx * rx) + (j + .5 - y) * (j + .5 - y) / (ry * ry) <= 1) Dot(i, j, c, a, on); }
    protected void Line(double x0, double y0, double x1, double y1, int c, double a = 1, int on = All) { int n = (int)Math.Ceiling(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0))); for (int i = 0; i <= n; i++) { double k = n == 0 ? 0 : i / (double)n; Dot(x0 + (x1 - x0) * k, y0 + (y1 - y0) * k, c, a, on); } }
    /// <summary>A filled outline; each pixel is in or out.</summary>
    protected void Poly((double x, double y)[] p, int c, double a = 1, int on = All)
    {
        int top = Math.Max(0, (int)p.Min(q => q.y)), low = Math.Min(H - 1, (int)p.Max(q => q.y)); Span<double> at = stackalloc double[p.Length];
        for (int y = top; y <= low; y++) { int n = 0; double m = y + .5; for (int i = 0; i < p.Length; i++) { var (x0, y0) = p[i]; var (x1, y1) = p[(i + 1) % p.Length]; if (y0 <= m != y1 <= m) at[n++] = x0 + (m - y0) / (y1 - y0) * (x1 - x0); } at[..n].Sort(); for (int i = 0; i + 1 < n; i += 2) for (int x = (int)Math.Ceiling(at[i] - .5); x + .5 < at[i + 1]; x++) Dot(x, y, c, a, on); }
    }
    /// <summary>A figure whose lowest row is y and whose middle is x. size: smaller when far away. The people are drawn a little off their middle, where their weight is.</summary>
    protected void Show(string name, double x, double y, bool flip = false, double light = 1, int on = All & ~Front & ~Weed, int tint = 0, double much = 0, double size = 1)
    {
        var (w, h, px) = sprites[name]; if (size != 1) { int sw = Math.Max(1, (int)Math.Round(w * size)), sh = Math.Max(1, (int)Math.Round(h * size)); int mid = (int)((w == 32 ? 14 : w / 2) * size); for (int j = 0; j < sh; j++) for (int i = 0; i < sw; i++) { int from = (int)((i + .5) / sw * w), q = px[(int)((j + .5) / sh * h) * w + from]; if (q >>> 24 != 0) Dot(Math.Round(x) + (flip ? mid - i : i - mid), Math.Round(y) - sh + 1 + j, Dim(q, light), 1, on); } return; }
        int c = w == 32 ? 14 : w / 2, X = (int)Math.Round(x) - (flip ? w - 1 - c : c), Y = (int)Math.Round(y) - h + 1;
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { int q = px[j * w + (flip ? w - 1 - i : i)]; if (q >>> 24 == 0) continue; q &= 0xFFFFFF; if (light != 1) q = Dim(q, light); if (much > 0) q = Mix(q, tint, much); Dot(X + i, Y + j, q, 1, on); }
    }

    // ------------------------------------------------------------ on a window
    long shown = -1;
    public bool Draw(double t, int w, int h) { long n = (long)(t * Beat); if (shown < 0) { shown = n; Step(); Render(); return true; } if (n == shown) return false; for (int i = (int)Math.Min(3, n - shown); i > 0; i--) Step(); shown = n; Render(); return true; }
    public unsafe void Paint(nint to, int w, int h, bool now = false)
    {
        double a = (double)w / h, shape = 16 / 9.0; int sw = (int)Math.Round(W * Math.Min(1, a / shape)), sh = (int)Math.Round(H * Math.Min(1, shape / a)); int sx = (W - sw) / 2, sy = (H - sh) / 2;
        fixed (int* p = Px) { var i = new Bmi { Size = 40, W = W, H = -sh, Planes = 1, Bits = 32 }; _ = SetStretchBltMode(to, 3); _ = StretchDIBits(to, 0, 0, w, h, sx, 0, sw, sh, p + sy * W, i, 0, 0xCC0020); }
    }
    public byte[] Photo(double t)
    {
        long n = (long)(t * Beat); while (Now < n || Now == 0) Step(); var s = Stopwatch.GetTimestamp(); for (int i = 0; i < 20; i++) Render(); Cost = Stopwatch.GetElapsedTime(s).TotalMilliseconds / 20;
        var px = new byte[1920 * 1080 * 4]; var to = MemoryMarshal.Cast<byte, int>(px.AsSpan()); for (int y = 0; y < 1080; y++) for (int x = 0; x < 1920; x++) to[y * 1920 + x] = Px[y / 4 * W + x / 4]; return px;
    }
    public void Dispose() { }
    [StructLayout(LayoutKind.Sequential, Size = 44)] struct Bmi { public int Size, W, H; public short Planes, Bits; }
    [DllImport("gdi32")] static extern unsafe int StretchDIBits(nint dc, int x, int y, int w, int h, int sx, int sy, int sw, int sh, void* px, in Bmi i, uint use, uint op); [DllImport("gdi32")] static extern int SetStretchBltMode(nint dc, int m);

    // ------------------------------------------------------------ to look at it
    /// <summary>Every event of a world, played alone from its beginning, as one picture of twelve moments each. Returns what went wrong. "Car@0.8-1" shows only that part of it.</summary>
    public static int Sheets(string to, string id, string[] only)
    {
        int bad = 0; Directory.CreateDirectory(to); var p = Wall.Named(id)!; string[] names; using (var w = Open(p, 1)) names = [.. w.Events.Select(e => e.Name)];
        foreach (var (name, a, z) in only.Length == 0 ? names.Select(n => (n, 0.0, 1.0)) : only.Select(o => o.Split('@', '-') is [var n, var f, var l] ? (n, double.Parse(f, System.Globalization.CultureInfo.InvariantCulture), double.Parse(l, System.Globalization.CultureInfo.InvariantCulture)) : (o, 0, 1))) try
            {
                int Long() { using var w = Open(p, 7); w.Free = false; w.Step(); w.Play(w.Events.First(e => e.Name == name)); int n = 0; while (w.Running.Any()) { w.Step(); if (++n > 600 * Beat) throw new InvalidOperationException("does not end"); } return n; }
                int length = Long(); using var v = Open(p, 7); v.Free = false; v.Step(); v.Play(v.Events.First(e => e.Name == name)); var all = new int[W * 3 * H * 4]; int at = 0;
                for (int i = 0; i < 12; i++) { int until = (int)((a + (z - a) * (i + .5) / 12) * length); while (at < until) { v.Step(); at++; } v.Render(); for (int y = 0; y < H; y++) Array.Copy(v.Px, y * W, all, (i / 3 * H + y) * W * 3 + i % 3 * W, W); }
                var b = BitmapSource.Create(W * 3, H * 4, 96, 96, PixelFormats.Bgr32, null, all, W * 12); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(Path.Combine(to, $"{id}-{name.Replace(' ', '-')}.png")); e.Save(f); Console.WriteLine($"{name}: {length / (double)Beat:0} s");
            }
            catch (Exception e) { bad++; Console.WriteLine($"{name} FAIL {e}"); }
        return bad;
    }
    /// <summary>A window with the world in it and a button for everything that can happen there.</summary>
    public static int Window(string id)
    {
        if (Wall.Named(id) is not { Life: "world" } p) return 1; var w = Open(p); var b = new WriteableBitmap(W, H, 96, 96, PixelFormats.Bgr32, null); var img = new Image { Source = b, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor); int speed = 1; double due = 0; var clock = Stopwatch.StartNew();
        var keys = new WrapPanel { Margin = new(10, 8, 10, 10) }; var all = new List<(Event e, Button b)>(); Button Key(string say, Action go) { var k = new Button { Content = say, Margin = new(3), Padding = new(9, 4, 9, 4) }; k.Click += (_, _) => go(); keys.Children.Add(k); return k; }
        foreach (var g in w.Events.GroupBy(e => e.Often)) { keys.Children.Add(new TextBlock { Text = g.Key switch { Often.Minor => "Small things", Often.Animal => "Animals", Often.Legend => "Legends", Often.Secret => "Secrets", var o => o.ToString() }, Width = 92, Foreground = Brushes.Wheat, VerticalAlignment = VerticalAlignment.Center, Margin = new(8, 0, 0, 0) }); foreach (var e in g) all.Add((e, Key(e.Name, () => { if (w.Can(e)) w.Play(e); }))); }
        Button fast = null!; fast = Key("Speed 1×", () => { speed = speed == 1 ? 4 : speed == 4 ? 16 : 1; fast.Content = $"Speed {speed}×"; }); Button own = null!; own = Key("By itself: on", () => { w.Free = !w.Free; own.Content = "By itself: " + (w.Free ? "on" : "off"); });
        var dock = new DockPanel { Background = new SolidColorBrush(Color.FromRgb(17, 21, 24)) }; DockPanel.SetDock(keys, Dock.Bottom); dock.Children.Add(keys); dock.Children.Add(img);
        var win = new Window { Title = p.Name + " · what can happen here", Width = 1180, Height = 900, Content = dock, WindowStartupLocation = WindowStartupLocation.CenterScreen }; var tick = new DispatcherTimer(TimeSpan.FromMilliseconds(20), DispatcherPriority.Render, (_, _) => { double t = clock.Elapsed.TotalSeconds; if (t < due) return; due = Math.Max(due + 1.0 / Beat, t - .2); for (int i = 0; i < speed; i++) w.Step(); w.Render(); b.WritePixels(new(0, 0, W, H), w.Px, W * 4, 0); foreach (var (e, k) in all) { k.IsEnabled = w.Can(e); k.FontWeight = w.Running.Contains(e.Name) ? FontWeights.Bold : FontWeights.Normal; } }, Dispatcher.CurrentDispatcher);
        new Application().Run(win); tick.Stop(); return 0;
    }
}
