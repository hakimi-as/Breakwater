using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>One wallpaper. Life: what moves in it, as a few words of HLSL; "scene" when all of it is drawn from its own .hlsl file; "world" when it is a World, a place where things happen; empty for a still one.</summary>
record Paper(string Id, string Theme, string Name, string Life)
{
    /// <summary>Pixel art is kept as PNG, pixel for pixel.</summary>
    public string File { get; } = Path.Combine(Wall.Folder, Id) is var f && System.IO.File.Exists(f + ".png") ? f + ".png" : f + ".jpg"; public bool Moves => Life != ""; public bool IsWorld => Life == "world"; public IReel Reel() => IsWorld ? World.Open(this) : new Film(this);
}

/// <summary>The wallpapers that come with Breakwater. The picture is handed to Windows as its own wallpaper, so it stays when Breakwater is closed. What moves is drawn over it, behind the icons.</summary>
static class Wall
{
    public static string Folder => Path.Combine(AppContext.BaseDirectory, "walls"); static Paper[]? all;
    public static Paper[] All => all ??= Read(); public static Paper? Named(string? id) => All.FirstOrDefault(p => p.Id == id);
    static Paper[] Read() { try { return Parse(File.ReadAllLines(Path.Combine(Folder, "walls.txt"))); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("wallpapers", e); return []; } }
    /// <summary>"# Theme" starts a theme; "id | name | life" is one in it.</summary>
    public static Paper[] Parse(string[] lines)
    {
        var list = new List<Paper>(); string theme = ""; foreach (var l in lines) { if (l.StartsWith("# ")) { theme = l[2..].Trim(); continue; } var p = l.Split('|', 3, StringSplitOptions.TrimEntries); if (p.Length == 3) list.Add(new(p[0], theme, p[1], p[2])); } return [.. list];
    }

    // ------------------------------------------------------------ what Windows itself shows
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfoW(uint what, uint n, StringBuilder s, uint f); [DllImport("user32", CharSet = CharSet.Unicode, EntryPoint = "SystemParametersInfoW")] static extern bool Put(uint what, uint n, string s, uint f);
    static string Before => Path.Combine(Store.Folder, "wallpaper.before"); static string Shown { get { var s = new StringBuilder(520); return SystemParametersInfoW(0x73, 520, s, 0) ? s.ToString() : ""; } }
    /// <summary>The picture that was there before the first of ours, while one of ours is up.</summary>
    public static string? Before_ { get { try { return File.Exists(Before) ? File.ReadAllText(Before) : null; } catch (IOException) { return null; } } }
    /// <summary>One of ours, from this folder or from another copy of Breakwater.</summary>
    public static bool Ours(string path) => Path.GetFileName(Path.GetDirectoryName(path) ?? "") == "walls" && Named(Path.GetFileNameWithoutExtension(path)) != null;
    /// <summary>Windows may name its own working copy, which the next wallpaper overwrites: that picture is put aside first. Returns where the picture can be found later.</summary>
    public static string Keep(string path, string folder)
    {
        if (!Path.GetFileName(path).StartsWith("Transcoded", StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return path;
        var head = new byte[2]; using (var f = File.OpenRead(path)) f.ReadExactly(head); var to = Path.Combine(folder, head[0] == 0x89 ? "wallpaper.own.png" : head[0] == 'B' ? "wallpaper.own.bmp" : "wallpaper.own.jpg"); File.Copy(path, to, true); return to;
    }
    static readonly Lock turn = new(); static string? want; static bool busy;
    /// <summary>Slow, as every window hears of it: done aside, and only the newest wish counts.</summary>
    static void Hang(string path)
    {
        lock (turn) { want = path; if (busy) return; busy = true; }
        Task.Run(() => { while (true) { string p; lock (turn) { if (want == null) { busy = false; return; } p = want; want = null; } try { if (!Shown.Equals(p, StringComparison.OrdinalIgnoreCase)) Put(20, 0, p, 3); } catch (Exception e) { Log.Error("wallpaper", e); } } });
    }

    // ------------------------------------------------------------ what was chosen
    static string on = ""; static bool started; static readonly List<Backdrop> live = []; static string drawn = "";
    public static void Start()
    {
        started = true; if (Store.Now.Wallpaper != "" && !Ours(Shown) && File.Exists(Before)) Left();      // another picture was chosen in Windows meanwhile
        else if (Store.Now.Wallpaper == "" && Before_ is { } mine) { if (Ours(Shown)) Hang(mine); Forget(); }      // it ended while one was only being tried
        Store.Changed += Sync; Comfort.Changed += Sync; Desktop.Changed += Rest; Game.Changed += Rest; Sync();
    }
    /// <summary>Someone chose another picture in Windows: that one stays.</summary>
    static void Left() { Forget(); on = ""; Store.Set(s => s with { Wallpaper = "" }); }
    static void Forget() { try { File.Delete(Before); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("wallpaper", e); } }
    /// <summary>Windows says that its wallpaper has changed.</summary>
    public static async void Heard() { await Task.Delay(600); lock (turn) if (busy) return; if (started && on != "" && Shown is { } s && !Ours(s)) Left(); }
    static void Sync()
    {
        if (!started) return; var p = Named(Store.Now.Wallpaper); string id = p?.Id ?? "";
        if (id != on)
        {
            try
            {
                if (p != null) { if (!File.Exists(Before)) { var was = Shown; Directory.CreateDirectory(Store.Folder); File.WriteAllText(Before, Ours(was) ? "" : Keep(was, Store.Folder)); } Hang(p.File); }
                else if (File.Exists(Before)) { Hang(File.ReadAllText(Before)); Forget(); }
                on = id;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("wallpaper", e); return; }
        }
        Draw();
    }
    static void Draw()
    {
        var p = Named(on); var screens = Native.Screens(); bool go = p is { Moves: true } && Store.Now.WallMoves && !Comfort.Still && !Comfort.Saver && !Comfort.HighContrast; string key = go ? p!.Id + string.Join(";", screens.Select(s => s.Bounds)) : "";
        if (key != drawn) { Drop(); drawn = key; if (go) foreach (var s in screens) live.Add(new(p!, s, Again)); } Rest();
    }
    static void Drop() { foreach (var b in live) b.Stop(); live.Clear(); drawn = ""; }
    static int lost; static long since;
    /// <summary>Explorer started again and took the window with it, or the display changed. Not for ever, should it never hold.</summary>
    public static void Again() { if (!started || drawn == "") return; long now = Environment.TickCount64; if (now - since > 60000) (since, lost) = (now, 0); if (++lost > 5) { Log.Write("wallpaper: the moving layer does not hold; the still picture stays"); return; } Drop(); Draw(); }
    /// <summary>Nobody sees it: under windows, behind the lock screen, during a game.</summary>
    public static void Rest() { if (live.Count == 0) return; var w = Desktop.Windows.Where(x => !x.Minimized).Select(x => Native.GetWindowRect(x.Hwnd, out var r) ? r : default).ToArray(); foreach (var b in live) b.Rest = App.Locked || Standby.On || Game.On || Desktop.Taken(b.Screen.Handle) || Desktop.Maximized.Contains(b.Screen.Handle) || Hidden(b.Screen.Bounds, w); }
    /// <summary>Whether windows cover a screen, but for the slits between them.</summary>
    public static bool Hidden(Rect32 s, Rect32[] w) { int seen = 0; for (int i = 0; i < 24; i++) for (int j = 0; j < 14; j++) { double x = s.L + (i + .5) * s.W / 24, y = s.T + (j + .5) * s.H / 14; if (!w.Any(r => x >= r.L && x < r.R && y >= r.T && y < r.B)) seen++; } return seen < 336 * .03; }
    /// <summary>The displays may have changed.</summary>
    public static void Shape() { if (started && on != "") Draw(); }
    public static void Stop() { started = false; Drop(); }
    /// <summary>A small picture for the list. Read aside.</summary>
    static readonly Dictionary<string, ImageSource> small = [];
    public static async Task<ImageSource?> Small(Paper p)
    {
        if (small.TryGetValue(p.Id, out var have)) return have;
        try { var i = await Task.Run(() => { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 400; b.UriSource = new(p.File); b.EndInit(); b.Freeze(); return b; }); return small[p.Id] = i; }
        catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or COMException) { Log.Error("wallpaper", e); return null; }
    }
}

/// <summary>A window between the wallpaper and the icons of one screen, on a thread of its own: it is a child of Explorer's, and must never keep Explorer waiting.</summary>
sealed class Backdrop
{
    public readonly Screen32 Screen; public volatile bool Rest; volatile bool stop; readonly Thread thread; readonly ManualResetEventSlim wake = new(); readonly Paper paper; readonly Action lost;
    public Backdrop(Paper p, Screen32 s, Action lost) { (paper, Screen, this.lost) = (p, s, lost); thread = new(Run) { IsBackground = true, Name = "wallpaper", Priority = ThreadPriority.BelowNormal }; thread.SetApartmentState(ApartmentState.STA); thread.Start(); }
    public void Stop() { stop = true; wake.Set(); thread.Join(1500); }

    /// <summary>Where it goes. Since Windows 11 24H2 the icons stay in Progman, and it stands right under them there; before, a WorkerW of its own lies behind them.</summary>
    static (nint parent, nint icons) Layer()
    {
        nint prog = Native.FindWindowW("Progman", null); if (prog == 0) return default; Native.SendMessageTimeoutW(prog, 0x52C, 0xD, 0, 2, 1000, out _); Native.SendMessageTimeoutW(prog, 0x52C, 0xD, 1, 2, 1000, out _);
        nint found = 0; Native.EnumWindows((h, _) => { if (Native.FindWindowExW(h, 0, "SHELLDLL_DefView", null) == 0) return true; if (h != prog) found = Native.FindWindowExW(0, h, "WorkerW", null); return false; }, 0);
        return found != 0 ? (found, 0) : Native.FindWindowExW(prog, 0, "SHELLDLL_DefView", null) is var v && v != 0 ? (prog, v) : default;
    }
    void Run()
    {
        nint h = 0, dc = 0; IReel? film = null; try
        {
            var (parent, icons) = Layer(); if (parent == 0) { Log.Write("wallpaper: no place behind the icons"); return; } Native.GetWindowRect(parent, out var at); var b = Screen.Bounds;
            h = CreateWindowExW(0x08000020u | (icons != 0 ? 0x80000u : 0), "Static", "Breakwater wallpaper", 0x40000000 | 0x08000000, b.L - at.L, b.T - at.T, b.W, b.H, parent, 0, 0, 0); if (h == 0) { Log.Write($"wallpaper: no window ({Marshal.GetLastWin32Error()})"); return; }
            if (icons != 0) { SetLayeredWindowAttributes(h, 0, 255, 2); Native.SetWindowPos(h, icons, 0, 0, 0, 0, Native.NoMove | Native.NoSize | 0x10); }
            film = paper.Reel(); dc = GetDC(h); double k = Math.Min(1, 2560.0 / b.W); int w = (int)(b.W * k) & ~3, t_ = (int)(b.H * k);
            film.Draw(8, w, t_); film.Paint(dc, b.W, b.H, true); ShowWindow(h, 8); ValidateRect(h, 0); film.Paint(dc, b.W, b.H, true); GC.Collect(2, GCCollectionMode.Aggressive, true, true); /* the picture as it was read is large, and is with the graphics card by now */ var clock = Stopwatch.StartNew(); double t = 8, last = 0; bool torn = false; var hz = GetDeviceCaps(dc, 116); int beats = Math.Max(1, (int)Math.Round((hz > 1 ? hz : 60) / 30.0));
            while (!stop)
            {
                while (PeekMessageW(out var m, 0, 0, 0, 1)) if (m.M == 15) { ValidateRect(h, 0); torn = true; } else { TranslateMessage(m); DispatchMessageW(m); }
                if (!Native.IsWindow(h)) { h = 0; if (!stop) App.Ui.BeginInvoke(lost); return; }
                if (Rest) { if (torn) { torn = false; film.Draw(t, w, t_); film.Paint(dc, b.W, b.H, true); } wake.Wait(250); last = clock.Elapsed.TotalSeconds; continue; }
                double now = clock.Elapsed.TotalSeconds, dt = now - last; last = now; t += Math.Min(dt, .1); if (film.Draw(t, w, t_) || torn) film.Paint(dc, b.W, b.H); torn = false; long s = Stopwatch.GetTimestamp(); for (int i = 0; i < beats; i++) if (Native.DwmFlush() != 0) break; if (Stopwatch.GetElapsedTime(s).TotalMilliseconds < 8) Thread.Sleep(25);
            }
        }
        catch (Exception e) { Log.Error("wallpaper", e); if (film is { Lost: true } && !stop) App.Ui.BeginInvoke(lost); }
        finally { film?.Dispose(); if (dc != 0) _ = ReleaseDC(h, dc); if (h != 0) DestroyWindow(h); }
    }
    /// <summary>For looking at them without a desktop: every one at a few moments, as files. Returns what went wrong.</summary>
    public static int Photos(string to, string[] ids, double[] at)
    {
        int bad = 0; Directory.CreateDirectory(to);
        foreach (var p in Wall.All.Where(p => p.Moves && (ids.Length == 0 || ids.Contains(p.Id)))) try { using var film = p.Reel(); foreach (var t in at) { var px = film.Photo(t); var b = BitmapSource.Create(1920, 1080, 96, 96, PixelFormats.Bgr32, null, px, 1920 * 4); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(Path.Combine(to, $"{p.Id}-{t:0.##}.png")); e.Save(f); } Console.WriteLine($"{p.Id} ok {film.Cost:0.00} ms, ready in {film.Ready:0} ms"); } catch (Exception e) { bad++; Console.WriteLine($"{p.Id} FAIL {e.Message}"); }
        return bad;
    }

    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint H; public uint M; public nint W, L; public uint T; public int X, Y; }
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] static extern nint CreateWindowExW(uint ex, string cls, string title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint inst, nint p);
    [DllImport("user32")] static extern nint GetDC(nint h); [DllImport("user32")] static extern int ReleaseDC(nint h, nint dc); [DllImport("user32")] static extern bool ValidateRect(nint h, nint r);
    [DllImport("user32")] static extern bool DestroyWindow(nint h); [DllImport("user32")] static extern bool ShowWindow(nint h, int s); [DllImport("user32")] static extern bool SetLayeredWindowAttributes(nint h, uint key, byte a, uint f);
    [DllImport("user32")] static extern bool PeekMessageW(out Msg m, nint h, uint a, uint b, uint f); [DllImport("user32")] static extern bool TranslateMessage(in Msg m); [DllImport("user32")] static extern nint DispatchMessageW(in Msg m); [DllImport("gdi32")] static extern int GetDeviceCaps(nint dc, int i);
}

/// <summary>The little of Direct3D that one picture needs. It draws aside and hands over finished frames, which are then put on the window the plain way: with OpenGL, or with frames shown by the card itself, graphics drivers take Breakwater for a game and lay their overlay over it. Used on the thread that made it.</summary>
sealed unsafe class Film : IReel
{
    readonly nint device, context; readonly nint[] stores = new nint[2]; readonly List<nint> held = []; nint target, values; int wide, high, turn; bool begun; readonly double shape = 16 / 9.0; public double Cost { get; private set; } public double Ready { get; }
    public bool Lost { get; private set; }
    public Film(Paper p)
    {
        try
        {
            var from = Stopwatch.GetTimestamp(); Check(D3D11CreateDevice(0, 1, 0, 0x9, 0, 0, 7, out device, out _, out context)); held.Add(device); held.Add(context); nint vs, ps;
            var code = Compile("float4 main(uint i : SV_VertexID) : SV_Position { return float4(float2(i % 2, i / 2) * float2(4, -4) + float2(-1, 1), 0, 1); }", "vs_4_0"); fixed (byte* b = code) Check(((delegate* unmanaged<nint, void*, nint, nint, nint*, int>)Of(device, 12))(device, b, code.Length, 0, &vs)); held.Add(vs);
            code = Compile(Source(p), "ps_5_0"); fixed (byte* b = code) Check(((delegate* unmanaged<nint, void*, nint, nint, nint*, int>)Of(device, 15))(device, b, code.Length, 0, &ps)); held.Add(ps);
            ((delegate* unmanaged<nint, nint, nint, uint, void>)Of(context, 11))(context, vs, 0, 0); ((delegate* unmanaged<nint, nint, nint, uint, void>)Of(context, 9))(context, ps, 0, 0); ((delegate* unmanaged<nint, int, void>)Of(context, 24))(context, 4);
            var size = stackalloc int[6] { 32, 0, 4, 0, 0, 0 }; nint v; Check(((delegate* unmanaged<nint, int*, nint, nint*, int>)Of(device, 3))(device, size, 0, &v)); held.Add(values = v); ((delegate* unmanaged<nint, uint, uint, nint*, void>)Of(context, 16))(context, 0, 1, &v); if (p.Life != "scene") shape = Load(p.File); Ready = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        }
        catch { Dispose(); throw; }
    }
    /// <summary>The whole shader of a picture: the common part, and its own.</summary>
    public static string Source(Paper p) { string R(string f) => File.ReadAllText(Path.Combine(Wall.Folder, f)); return R("common.hlsl") + "\n" + (p.Life == "scene" ? R(p.Id + ".hlsl") + "\n" + R("scene.hlsl") : R("life.hlsl").Replace("LIFE", p.Life)); }
    static void* Of(nint o, int i) => (*(void***)o)[i];
    void Check(int hr) { if (hr >= 0) return; Lost = hr is unchecked((int)0x887A0005) or unchecked((int)0x887A0007); Marshal.ThrowExceptionForHR(hr); }
    static byte[] Compile(string text, string kind)
    {
        var b = Encoding.UTF8.GetBytes(text); int hr = D3DCompile(b, b.Length, null, 0, 0, "main", kind, 0, 0, out var code, out var said); var log = Take(said); if (hr < 0) throw new InvalidOperationException(Encoding.UTF8.GetString(log).Trim()); return Take(code);
        static byte[] Take(nint o) { if (o == 0) return []; var r = new byte[((delegate* unmanaged<nint, nint>)Of(o, 4))(o)]; Marshal.Copy(((delegate* unmanaged<nint, nint>)Of(o, 3))(o), r, 0, r.Length); Marshal.Release(o); return r; }
    }
    /// <summary>usage 0 is the card's own, 3 is for reading back.</summary>
    nint Texture(int w, int h, int levels, int usage, int bind, int read, int misc) { var d = stackalloc int[11] { w, h, levels, 1, 87, 1, 0, usage, bind, read, misc }; nint t; Check(((delegate* unmanaged<nint, int*, nint, nint*, int>)Of(device, 5))(device, d, 0, &t)); held.Add(t); return t; }
    double Load(string file)
    {
        var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.PreservePixelFormat; b.UriSource = new(file); b.EndInit(); var c = new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0); int w = c.PixelWidth, h = c.PixelHeight; var px = new byte[w * h * 4]; c.CopyPixels(px, w * 4, 0);
        var t = Texture(w, h, 0, 0, 0x28, 0, 1); fixed (byte* q = px) ((delegate* unmanaged<nint, nint, uint, void*, void*, int, int, void>)Of(context, 48))(context, t, 0, null, q, w * 4, 0);
        nint view, how; Check(((delegate* unmanaged<nint, nint, nint, nint*, int>)Of(device, 7))(device, t, 0, &view)); held.Add(view); ((delegate* unmanaged<nint, nint, void>)Of(context, 54))(context, view); ((delegate* unmanaged<nint, uint, uint, nint*, void>)Of(context, 8))(context, 0, 1, &view);
        var s = stackalloc int[13] { 0x15, 3, 3, 3, 0, 1, 1, 0, 0, 0, 0, 0, BitConverter.SingleToInt32Bits(99) }; Check(((delegate* unmanaged<nint, int*, nint*, int>)Of(device, 23))(device, s, &how)); held.Add(how); ((delegate* unmanaged<nint, uint, uint, nint*, void>)Of(context, 10))(context, 0, 1, &how); return (double)w / h;
    }
    void Aim(int w, int h)
    {
        (wide, high) = (w, h); target = Texture(w, h, 1, 0, 0x20, 0, 0); for (int i = 0; i < 2; i++) stores[i] = Texture(w, h, 1, 3, 0, 0x20000, 0); nint view; Check(((delegate* unmanaged<nint, nint, nint, nint*, int>)Of(device, 9))(device, target, 0, &view)); held.Add(view);
        ((delegate* unmanaged<nint, uint, nint*, nint, void>)Of(context, 33))(context, 1, &view, 0); var port = stackalloc float[6] { 0, 0, w, h, 0, 1 }; ((delegate* unmanaged<nint, uint, float*, void>)Of(context, 44))(context, 1, port);
    }
    /// <summary>Always at the same size.</summary>
    public bool Draw(double t, int w, int h)
    {
        if (target == 0) Aim(w, h); double a = (double)w / h; var v = stackalloc float[8] { w, h, (float)Math.Min(1, a / shape), (float)Math.Min(1, shape / a), (float)(t % 2400), 0, 0, 0 };
        ((delegate* unmanaged<nint, nint, uint, void*, void*, int, int, void>)Of(context, 48))(context, values, 0, null, v, 0, 0); ((delegate* unmanaged<nint, uint, uint, void>)Of(context, 13))(context, 3, 0); return true;
    }
    void Copy(int i) => ((delegate* unmanaged<nint, nint, nint, void>)Of(context, 47))(context, stores[i], target);
    /// <summary>Waits until the card is done with it.</summary>
    Map Open(int i) { Map m; Check(((delegate* unmanaged<nint, nint, uint, int, uint, Map*, int>)Of(context, 14))(context, stores[i], 0, 1, 0, &m)); return m; }
    void Close(int i) => ((delegate* unmanaged<nint, nint, uint, void>)Of(context, 15))(context, stores[i], 0);
    /// <summary>Puts a frame on a window. Usually the one before the last drawn, which is ready by now, so that nobody waits for the graphics card.</summary>
    public void Paint(nint to, int w, int h, bool now = false)
    {
        Copy(turn); if (now || !begun) Copy(1 - turn); begun = true; turn = 1 - turn; var m = Open(turn); var i = new Bmi { Size = 40, W = m.Row / 4, H = -high, Planes = 1, Bits = 32 };
        if (w == wide && h == high) _ = SetDIBitsToDevice(to, 0, 0, w, h, 0, 0, 0, h, m.At, i, 0); else { _ = SetStretchBltMode(to, 4); _ = StretchDIBits(to, 0, 0, w, h, 0, 0, wide, high, m.At, i, 0, 0xCC0020); } Close(turn);
    }
    public byte[] Photo(double t)
    {
        const int w = 1920, h = 1080; Draw(t, w, h); Copy(0); Open(0); Close(0); var s = Stopwatch.GetTimestamp(); for (int i = 0; i < 20; i++) Draw(t, w, h); Copy(0); var m = Open(0); Cost = Stopwatch.GetElapsedTime(s).TotalMilliseconds / 20; var px = new byte[w * h * 4]; for (int y = 0; y < h; y++) Marshal.Copy((nint)m.At + y * m.Row, px, y * w * 4, w * 4); Close(0); return px;
    }
    public void Dispose() { if (context != 0) ((delegate* unmanaged<nint, void>)Of(context, 110))(context); for (int i = held.Count - 1; i >= 0; i--) Marshal.Release(held[i]); held.Clear(); }

    [StructLayout(LayoutKind.Sequential)] struct Map { public void* At; public int Row, Depth; }
    [StructLayout(LayoutKind.Sequential, Size = 44)] struct Bmi { public int Size, W, H; public short Planes, Bits; }
    [DllImport("d3d11")] static extern int D3D11CreateDevice(nint adapter, int driver, nint module, uint flags, nint levels, uint count, uint sdk, out nint device, out int level, out nint context);
    [DllImport("d3dcompiler_47", CharSet = CharSet.Ansi)] static extern int D3DCompile(byte[] text, nint n, string? name, nint defines, nint include, string entry, string kind, uint a, uint b, out nint code, out nint said);
    [DllImport("gdi32")] static extern int SetDIBitsToDevice(nint dc, int x, int y, int w, int h, int sx, int sy, uint first, int lines, void* px, in Bmi i, uint use); [DllImport("gdi32")] static extern int StretchDIBits(nint dc, int x, int y, int w, int h, int sx, int sy, int sw, int sh, void* px, in Bmi i, uint use, uint op); [DllImport("gdi32")] static extern int SetStretchBltMode(nint dc, int m);
}
