using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>One wallpaper. Life: what moves in it, as a few words of GLSL; "scene" when all of it is drawn from its own .glsl file; empty for a still one.</summary>
record Paper(string Id, string Theme, string Name, string Life)
{
    /// <summary>Pixel art is kept as PNG, pixel for pixel.</summary>
    public string File { get; } = Path.Combine(Wall.Folder, Id) is var f && System.IO.File.Exists(f + ".png") ? f + ".png" : f + ".jpg"; public bool Moves => Life != "";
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
        nint h = 0, aside = 0, dc = 0; Gl? gl = null; try
        {
            var (parent, icons) = Layer(); if (parent == 0) { Log.Write("wallpaper: no place behind the icons"); return; } Native.GetWindowRect(parent, out var at); var b = Screen.Bounds;
            h = CreateWindowExW(0x08000020u | (icons != 0 ? 0x80000u : 0), "Static", "Breakwater wallpaper", 0x40000000 | 0x08000000, b.L - at.L, b.T - at.T, b.W, b.H, parent, 0, 0, 0); if (h == 0) { Log.Write($"wallpaper: no window ({Marshal.GetLastWin32Error()})"); return; }
            if (icons != 0) { SetLayeredWindowAttributes(h, 0, 255, 2); Native.SetWindowPos(h, icons, 0, 0, 0, 0, Native.NoMove | Native.NoSize | 0x10); }
            aside = CreateWindowExW(0, "Static", "", 0x80000000, 0, 0, 16, 16, 0, 0, 0, 0); gl = new(aside, paper); dc = GetDC(h); double k = Math.Min(1, 2560.0 / b.W); int w = (int)(b.W * k) & ~3, t_ = (int)(b.H * k);
            gl.Draw(8, w, t_); gl.Paint(dc, b.W, b.H, true); ShowWindow(h, 8); ValidateRect(h, 0); gl.Paint(dc, b.W, b.H, true); var clock = Stopwatch.StartNew(); double t = 8, last = 0; bool torn = false; var hz = GetDeviceCaps(dc, 116); int beats = Math.Max(1, (int)Math.Round((hz > 1 ? hz : 60) / 30.0));
            while (!stop)
            {
                while (PeekMessageW(out var m, 0, 0, 0, 1)) if (m.M == 15) { ValidateRect(h, 0); torn = true; } else { TranslateMessage(m); DispatchMessageW(m); }
                if (!Native.IsWindow(h)) { h = 0; if (!stop) App.Ui.BeginInvoke(lost); return; }
                if (Rest) { if (torn) { torn = false; gl.Draw(t, w, t_); gl.Paint(dc, b.W, b.H, true); } wake.Wait(250); last = clock.Elapsed.TotalSeconds; continue; }
                double now = clock.Elapsed.TotalSeconds, dt = now - last; last = now; t += Math.Min(dt, .1); torn = false; gl.Draw(t, w, t_); gl.Paint(dc, b.W, b.H); long s = Stopwatch.GetTimestamp(); for (int i = 0; i < beats; i++) if (Native.DwmFlush() != 0) break; if (Stopwatch.GetElapsedTime(s).TotalMilliseconds < 8) Thread.Sleep(25);
            }
        }
        catch (Exception e) { Log.Error("wallpaper", e); }
        finally { gl?.Dispose(); if (aside != 0) DestroyWindow(aside); if (dc != 0) _ = ReleaseDC(h, dc); if (h != 0) DestroyWindow(h); }
    }
    /// <summary>For looking at them without a desktop: every one at a few moments, as files. Returns what went wrong.</summary>
    public static int Photos(string to, string[] ids, double[] at)
    {
        int bad = 0; Directory.CreateDirectory(to); var h = CreateWindowExW(0, "Static", "", 0x80000000, 0, 0, 1920, 1080, 0, 0, 0, 0);
        foreach (var p in Wall.All.Where(p => p.Moves && (ids.Length == 0 || ids.Contains(p.Id)))) try { using var gl = new Gl(h, p, true); foreach (var t in at) { var px = gl.Photo(t); var b = BitmapSource.Create(1920, 1080, 96, 96, PixelFormats.Bgr32, null, px, 1920 * 4); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(new TransformedBitmap(b, new ScaleTransform(1, -1)))); using var f = File.Create(Path.Combine(to, $"{p.Id}-{t:0.##}.png")); e.Save(f); } Console.WriteLine($"{p.Id} ok {gl.Cost:0.00} ms"); } catch (Exception e) { bad++; Console.WriteLine($"{p.Id} FAIL {e.Message}"); }
        DestroyWindow(h); return bad;
    }

    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint H; public uint M; public nint W, L; public uint T; public int X, Y; }
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] static extern nint CreateWindowExW(uint ex, string cls, string title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint inst, nint p);
    [DllImport("user32")] static extern nint GetDC(nint h); [DllImport("user32")] static extern int ReleaseDC(nint h, nint dc); [DllImport("user32")] static extern bool ValidateRect(nint h, nint r);
    [DllImport("user32")] static extern bool DestroyWindow(nint h); [DllImport("user32")] static extern bool ShowWindow(nint h, int s); [DllImport("user32")] static extern bool SetLayeredWindowAttributes(nint h, uint key, byte a, uint f);
    [DllImport("user32")] static extern bool PeekMessageW(out Msg m, nint h, uint a, uint b, uint f); [DllImport("user32")] static extern bool TranslateMessage(in Msg m); [DllImport("user32")] static extern nint DispatchMessageW(in Msg m); [DllImport("gdi32")] static extern int GetDeviceCaps(nint dc, int i);
}

/// <summary>The little of OpenGL that one picture needs. It draws aside, and hands over finished frames: graphics drivers take a program that draws into a window by itself for a game, and lay their overlay over it. Used on the thread that made it.</summary>
sealed unsafe class Gl : IDisposable
{
    public readonly nint Dc; readonly nint window, ctx; int wide, high, turn; uint target; readonly uint[] stores = new uint[2]; readonly int size, time, cover; readonly double shape = 16 / 9.0; public double Cost;
    readonly delegate* unmanaged<int, float, void> one; readonly delegate* unmanaged<int, float, float, void> two;
    public Gl(nint h, Paper p, bool again = false)
    {
        window = h; Dc = GetDC(h); var f = new Pfd { Size = 40, Version = 1, Flags = 0x24, Bits = 32 }; int n = ChoosePixelFormat(Dc, f); if (!SetPixelFormat(Dc, n, f) && !again) throw new InvalidOperationException("no pixel format"); ctx = wglCreateContext(Dc); if (ctx == 0 || !wglMakeCurrent(Dc, ctx)) { Dispose(); throw new InvalidOperationException("no OpenGL"); }
        try
        {
            var make = (delegate* unmanaged<uint>)Get("glCreateProgram"); uint prog = make(); foreach (var (kind, text) in new[] { (0x8B31u, "#version 330\nvoid main(){ gl_Position = vec4(vec2(gl_VertexID%2,gl_VertexID/2)*4.-1.,0,1); }"), (0x8B30u, Source(p)) }) ((delegate* unmanaged<uint, uint, void>)Get("glAttachShader"))(prog, Shader(kind, text));
            ((delegate* unmanaged<uint, void>)Get("glLinkProgram"))(prog); int ok; ((delegate* unmanaged<uint, uint, int*, void>)Get("glGetProgramiv"))(prog, 0x8B82, &ok); if (ok == 0) throw new InvalidOperationException("the picture does not link"); ((delegate* unmanaged<uint, void>)Get("glUseProgram"))(prog);
            int Where(string s) { fixed (byte* b = Encoding.ASCII.GetBytes(s + "\0")) return ((delegate* unmanaged<uint, byte*, int>)Get("glGetUniformLocation"))(prog, b); } size = Where("R"); time = Where("T"); cover = Where("C"); one = (delegate* unmanaged<int, float, void>)Get("glUniform1f"); two = (delegate* unmanaged<int, float, float, void>)Get("glUniform2f");
            uint vao; ((delegate* unmanaged<int, uint*, void>)Get("glGenVertexArrays"))(1, &vao); ((delegate* unmanaged<uint, void>)Get("glBindVertexArray"))(vao); if (p.Life != "scene") shape = Load(p.File);
        }
        catch { Dispose(); throw; }
    }
    /// <summary>The whole shader of a picture: the common part, and its own.</summary>
    public static string Source(Paper p) { string R(string f) => File.ReadAllText(Path.Combine(Wall.Folder, f)); return "#version 330\n" + R("common.glsl") + "\n" + (p.Life == "scene" ? R(p.Id + ".glsl") + "\n" + R("scene.glsl") : R("life.glsl").Replace("LIFE", p.Life)); }
    static nint Get(string name) => wglGetProcAddress(name) is var p && p is not (0 or 1 or 2 or 3 or -1) ? p : throw new InvalidOperationException(name + " is missing");
    static uint Shader(uint kind, string text)
    {
        uint s = ((delegate* unmanaged<uint, uint>)Get("glCreateShader"))(kind); var b = Encoding.UTF8.GetBytes(text); int n = b.Length, ok; fixed (byte* q = b) { byte* r = q; ((delegate* unmanaged<uint, int, byte**, int*, void>)Get("glShaderSource"))(s, 1, &r, &n); } ((delegate* unmanaged<uint, void>)Get("glCompileShader"))(s); ((delegate* unmanaged<uint, uint, int*, void>)Get("glGetShaderiv"))(s, 0x8B81, &ok);
        if (ok != 0) return s; var log = new byte[2000]; int got; fixed (byte* q = log) ((delegate* unmanaged<uint, int, int*, byte*, void>)Get("glGetShaderInfoLog"))(s, log.Length, &got, q); throw new InvalidOperationException(Encoding.UTF8.GetString(log, 0, got).Trim());
    }
    static double Load(string file)
    {
        var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.PreservePixelFormat; b.UriSource = new(file); b.EndInit(); var c = new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0); int w = c.PixelWidth, h = c.PixelHeight; var px = new byte[w * h * 4]; c.CopyPixels(px, w * 4, 0);
        uint t; glGenTextures(1, &t); glBindTexture(0xDE1, t); fixed (byte* q = px) glTexImage2D(0xDE1, 0, 0x8058, w, h, 0, 0x80E1, 0x1401, q); ((delegate* unmanaged<uint, void>)Get("glGenerateMipmap"))(0xDE1); glTexParameteri(0xDE1, 0x2801, 0x2703); glTexParameteri(0xDE1, 0x2800, 0x2601); glTexParameteri(0xDE1, 0x2802, 0x812F); glTexParameteri(0xDE1, 0x2803, 0x812F); return (double)w / h;
    }
    /// <summary>Always at the same size.</summary>
    public void Draw(double t, int w, int h) { if (target == 0) Aim(w, h); glViewport(0, 0, w, h); two(size, w, h); one(time, (float)(t % 2400)); double a = (double)w / h; two(cover, (float)Math.Min(1, a / shape), (float)Math.Min(1, shape / a)); glDrawArrays(4, 0, 3); }
    /// <summary>Puts a frame on a window. Usually the one before the last drawn, which is ready by now, so that nobody waits for the graphics card.</summary>
    public void Paint(nint to, int w, int h, bool now = false)
    {
        var bind = (delegate* unmanaged<uint, uint, void>)Get("glBindBuffer"); int size = wide * high * 4; if (stores[0] == 0) { fixed (uint* q = stores) ((delegate* unmanaged<int, uint*, void>)Get("glGenBuffers"))(2, q); foreach (var b in stores) { bind(0x88EB, b); ((delegate* unmanaged<uint, nint, void*, uint, void>)Get("glBufferData"))(0x88EB, size, null, 0x88E1); } now = true; }
        bind(0x88EB, stores[turn]); glReadPixels(0, 0, wide, high, 0x80E1, 0x1401, null); if (now) { bind(0x88EB, stores[1 - turn]); glReadPixels(0, 0, wide, high, 0x80E1, 0x1401, null); } turn = 1 - turn; bind(0x88EB, stores[turn]);
        var px = ((delegate* unmanaged<uint, uint, void*>)Get("glMapBuffer"))(0x88EB, 0x88B8); if (px != null) { var i = new Bmi { Size = 40, W = wide, H = high, Planes = 1, Bits = 32 }; if (w == wide && h == high) _ = SetDIBitsToDevice(to, 0, 0, w, h, 0, 0, 0, h, px, i, 0); else { _ = SetStretchBltMode(to, 4); _ = StretchDIBits(to, 0, 0, w, h, 0, 0, wide, high, px, i, 0, 0xCC0020); } ((delegate* unmanaged<uint, int>)Get("glUnmapBuffer"))(0x88EB); } bind(0x88EB, 0);
    }
    void Aim(int w, int h)
    {
        (wide, high) = (w, h); uint tx; int was; fixed (uint* q = &target) ((delegate* unmanaged<int, uint*, void>)Get("glGenFramebuffers"))(1, q); ((delegate* unmanaged<uint, uint, void>)Get("glBindFramebuffer"))(0x8D40, target); glGetIntegerv(0x8069, &was); glGenTextures(1, &tx); glBindTexture(0xDE1, tx); glTexImage2D(0xDE1, 0, 0x8058, w, h, 0, 0x80E1, 0x1401, null); ((delegate* unmanaged<uint, uint, uint, uint, int, void>)Get("glFramebufferTexture2D"))(0x8D40, 0x8CE0, 0xDE1, tx, 0); glBindTexture(0xDE1, (uint)was);
    }
    public byte[] Photo(double t)
    {
        const int w = 1920, h = 1080; Draw(t, w, h); var px = new byte[w * h * 4]; fixed (byte* q = px) { glReadPixels(0, 0, 1, 1, 0x80E1, 0x1401, q); var s = Stopwatch.GetTimestamp(); for (int i = 0; i < 20; i++) Draw(t, w, h); glReadPixels(0, 0, 1, 1, 0x80E1, 0x1401, q); Cost = Stopwatch.GetElapsedTime(s).TotalMilliseconds / 20; glReadPixels(0, 0, w, h, 0x80E1, 0x1401, q); } return px;
    }
    public void Dispose() { wglMakeCurrent(0, 0); if (ctx != 0) wglDeleteContext(ctx); _ = ReleaseDC(window, Dc); }

    [StructLayout(LayoutKind.Sequential, Size = 40)] struct Pfd { public short Size, Version; public uint Flags; public byte Type, Bits; }
    [StructLayout(LayoutKind.Sequential, Size = 44)] struct Bmi { public int Size, W, H; public short Planes, Bits; }
    [DllImport("gdi32")] static extern int SetDIBitsToDevice(nint dc, int x, int y, int w, int h, int sx, int sy, uint first, int lines, void* px, in Bmi i, uint use); [DllImport("gdi32")] static extern int StretchDIBits(nint dc, int x, int y, int w, int h, int sx, int sy, int sw, int sh, void* px, in Bmi i, uint use, uint op); [DllImport("gdi32")] static extern int SetStretchBltMode(nint dc, int m);
    [DllImport("user32")] static extern nint GetDC(nint h); [DllImport("user32")] static extern int ReleaseDC(nint h, nint dc); [DllImport("gdi32")] static extern int ChoosePixelFormat(nint dc, in Pfd p); [DllImport("gdi32")] static extern bool SetPixelFormat(nint dc, int n, in Pfd p); 
    [DllImport("opengl32")] static extern nint wglCreateContext(nint dc); [DllImport("opengl32")] static extern bool wglMakeCurrent(nint dc, nint c); [DllImport("opengl32")] static extern bool wglDeleteContext(nint c); [DllImport("opengl32", CharSet = CharSet.Ansi)] static extern nint wglGetProcAddress(string s);
    [DllImport("opengl32")] static extern void glViewport(int x, int y, int w, int h); [DllImport("opengl32")] static extern void glDrawArrays(uint m, int a, int n); [DllImport("opengl32")] static extern void glGenTextures(int n, uint* t); [DllImport("opengl32")] static extern void glBindTexture(uint k, uint t); [DllImport("opengl32")] static extern void glTexParameteri(uint k, uint p, int v); [DllImport("opengl32")] static extern void glGetIntegerv(uint k, int* v);
    [DllImport("opengl32")] static extern void glTexImage2D(uint k, int l, int inside, int w, int h, int b, uint f, uint t, void* p); [DllImport("opengl32")] static extern void glReadPixels(int x, int y, int w, int h, uint f, uint t, void* p);
}
