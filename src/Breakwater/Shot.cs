using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Breakwater;

enum Take { Region, Display, Window, Colour }

/// <summary>One picture of the screen, only when asked for. Breakwater's own windows are left out of it, and nothing is kept after a cancel.</summary>
static class Shot
{
    public static BitmapSource? Last { get; private set; } public static readonly List<Rect> Marks = []; public static string? Words; public static string? Why { get; private set; } static bool busy; static string? kept;
    [DllImport("gdi32")] static extern nint CreateCompatibleDC(nint dc); [DllImport("gdi32")] static extern nint CreateCompatibleBitmap(nint dc, int w, int h); [DllImport("gdi32")] static extern nint SelectObject(nint dc, nint o); [DllImport("gdi32")] static extern bool DeleteDC(nint dc); [DllImport("gdi32")] static extern bool BitBlt(nint to, int x, int y, int w, int h, nint from, int sx, int sy, uint op);
    [DllImport("user32")] static extern nint GetDC(nint h); [DllImport("user32")] static extern int ReleaseDC(nint h, nint dc); [DllImport("user32")] static extern bool PrintWindow(nint h, nint dc, uint f); [DllImport("user32")] static extern bool SetWindowDisplayAffinity(nint h, uint a); [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h, int a, out Rect32 r, int n); [DllImport("dwmapi")] static extern int DwmFlush();

    static BitmapSource? Draw(int w, int h, Func<nint, nint, bool> paint)
    {
        if (w <= 0 || h <= 0) return null; nint s = GetDC(0), dc = CreateCompatibleDC(s), b = CreateCompatibleBitmap(s, w, h), was = SelectObject(dc, b); try { if (b == 0 || !paint(dc, s)) return null; SelectObject(dc, was); var i = Imaging.CreateBitmapSourceFromHBitmap(b, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); var o = new FormatConvertedBitmap(i, PixelFormats.Bgr32, null, 0); var c = BitmapFrame.Create(o); c.Freeze(); return c; } finally { SelectObject(dc, was); Native.DeleteObject(b); DeleteDC(dc); ReleaseDC(0, s); }
    }
    /// <summary>A part of the screen exactly as it stands now, ours included. For a moment of an animation; it is never kept.</summary>
    public static BitmapSource? Still(Rect32 r) { DwmFlush(); var b = Draw(r.W, r.H, (to, s) => BitBlt(to, 0, 0, r.W, r.H, s, r.L, r.T, 0x40CC0020)); return b == null || Blank(b) ? null : b; }
    /// <summary>The screen as it is without us. The exclusion lasts for this one picture.</summary>
    public static async Task<BitmapSource?> Area(Rect32 r)
    {
        var mine = new List<nint>(); uint me = (uint)Environment.ProcessId; Native.EnumWindows((h, _) => { Native.GetWindowThreadProcessId(h, out var p); if (p == me && Native.IsWindowVisible(h) && SetWindowDisplayAffinity(h, 0x11)) mine.Add(h); return true; }, 0);
        try { DwmFlush(); await Task.Delay(60); DwmFlush(); return Draw(r.W, r.H, (to, s) => BitBlt(to, 0, 0, r.W, r.H, s, r.L, r.T, 0x40CC0020)); } finally { foreach (var h in mine) SetWindowDisplayAffinity(h, 0); }
    }
    static BitmapSource? Of(nint h)
    {
        if (!Native.GetWindowRect(h, out var r)) return null; var all = Draw(r.W, r.H, (to, _) => PrintWindow(h, to, 2)); if (all == null || DwmGetWindowAttribute(h, 9, out var f, 16) != 0) return all; int x = Math.Clamp(f.L - r.L, 0, r.W - 1), y = Math.Clamp(f.T - r.T, 0, r.H - 1); var c = BitmapFrame.Create(new CroppedBitmap(all, new(x, y, Math.Min(f.W, r.W - x), Math.Min(f.H, r.H - y)))); c.Freeze(); return c;
    }
    /// <summary>Windows hands out black where a protected window is. One black pixel after another is not a picture.</summary>
    public static bool Blank(BitmapSource b) { var row = new byte[b.PixelWidth * 4]; for (int y = 0; y < b.PixelHeight; y += Math.Max(1, b.PixelHeight / 64)) { b.CopyPixels(new(0, y, b.PixelWidth, 1), row, row.Length, 0); for (int i = 0; i < row.Length; i++) if (i % 4 != 3 && row[i] != 0) return false; } return true; }
    /// <summary>Nearly all of it is one colour: a window that had not drawn anything yet.</summary>
    public static bool Flat(BitmapSource b)
    {
        var row = new byte[b.PixelWidth * 4]; var seen = new Dictionary<int, int>(); int all = 0; for (int y = 0; y < b.PixelHeight; y += Math.Max(1, b.PixelHeight / 96)) { b.CopyPixels(new(0, y, b.PixelWidth, 1), row, row.Length, 0); for (int i = 0; i + 3 < row.Length; i += 12) { int c = row[i] | row[i + 1] << 8 | row[i + 2] << 16; seen[c] = seen.GetValueOrDefault(c) + 1; all++; } } return seen.Values.Max() > all * .985;
    }
    public static string Hex(BitmapSource b) { var p = new byte[4]; b.CopyPixels(new(0, 0, 1, 1), p, 4, 0); return $"#{p[2]:X2}{p[1]:X2}{p[0]:X2}"; }

    /// <summary>Lets someone choose, takes the picture and says what became of it.</summary>
    public static async Task<Effect> Begin(Take what, Screen32 s)
    {
        if (busy) return new(Outcome.Declined, "A capture is already going on."); busy = true; try
        {
            BitmapSource? got; if (what == Take.Display) got = await Area(s.Bounds);
            else { var (area, window) = await new Picker(what).Ask(); if (area is not { } r) return new(Outcome.Cancelled); got = what == Take.Window ? Of(window) : await Area(r); if (what == Take.Colour) { if (got == null) return new(Outcome.Failed, "Windows did not give the colour."); Clips.Add(Hex(got)); return Effect.Done; } }
            if (got == null) return new(Outcome.Failed, "Windows did not give a picture of that."); if (Blank(got)) return new(Outcome.Unavailable, "That came out black. The app may protect it, so nothing was kept."); Last = got; Marks.Clear(); Words = kept = null; return Effect.Done;
        }
        finally { busy = false; }
    }
    public static void Drop() { Last = null; Marks.Clear(); Words = kept = null; }
    /// <summary>The picture with its marks, at full size.</summary>
    public static BitmapSource? Marked()
    {
        if (Last is not { } p || Marks.Count == 0) return Last; double w = p.PixelWidth, h = p.PixelHeight; var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawImage(p, new(0, 0, w, h)); var pen = new Pen(Ui.B("#ffb24c"), Math.Max(3, w / 220)); foreach (var m in Marks) d.DrawEllipse(null, pen, new((m.X + m.Width / 2) * w, (m.Y + m.Height / 2) * h), m.Width / 2 * w, m.Height / 2 * h); } var r = new RenderTargetBitmap((int)w, (int)h, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }
    public static void Changed() => kept = null;
    /// <summary>Written beside its place and moved there whole, so a full disk leaves neither half a picture nor harms the one before.</summary>
    public static void Save(string file) => Save(file, Marked()!);
    public static void Save(string file, BitmapSource b) { var part = file + ".part"; try { using (var f = File.Create(part)) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); e.Save(f); } File.Move(part, file, true); } catch { try { File.Delete(part); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } throw; } }
    /// <summary>Puts it in Pictures and on the shelf, once for each version of it.</summary>
    public static string Stage() { if (kept != null && File.Exists(kept)) return kept; var dir = Path.Combine(Store.Folder == Store.Usual ? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) : Store.Folder, "Breakwater"); Directory.CreateDirectory(dir); var f = Share.Free(dir, $"Capture {DateTime.Now:yyyy-MM-dd HH.mm.ss}.png"); Save(f); kept = f; Shelf.Add([f]); return f; }

    /// <summary>A clear sheet over every screen that takes one drag or one click. Escape and the right button leave.</summary>
    sealed class Picker
    {
        readonly Window win = Ui.Clear("Choose what to capture", 0, true); readonly TaskCompletionSource<(Rect32?, nint)> done = new(); readonly System.Windows.Shapes.Path veil = new() { Fill = Ui.B("#00000066") }, frame = new() { Stroke = Brushes.White, StrokeThickness = 1.5 }; readonly Take what; Point32? from; Rect32 all, now; nint over;
        public Picker(Take what)
        {
            this.what = what; var screens = Native.Screens(); all = new(screens.Min(x => x.Bounds.L), screens.Min(x => x.Bounds.T), screens.Max(x => x.Bounds.R), screens.Max(x => x.Bounds.B)); var words = new Border { Background = Ui.B("#141420e6"), CornerRadius = new(18), Padding = new(16, 9, 16, 10), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 64, 0, 0), Child = Ui.Text(what switch { Take.Region => "Drag over a region. Escape to cancel", Take.Window => "Click a window. Escape to cancel", _ => "Click a colour. Escape to cancel" }, 13, 500) };
            win.Content = new Grid { Background = Ui.B("#00000001"), Children = { veil, frame, words } }; win.Cursor = Cursors.Cross; win.MouseMove += (_, _) => Move(); win.MouseLeftButtonDown += (_, _) => { var p = Native.Pressed(); from = p; win.CaptureMouse(); Move(); }; win.MouseLeftButtonUp += (_, _) => { Move(); End(what == Take.Region ? now.W > 6 && now.H > 6 ? now : null : what == Take.Window ? over != 0 ? now : null : now); }; win.MouseRightButtonUp += (_, _) => End(null); win.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; End(null); } }; win.Deactivated += (_, _) => End(null); win.LostMouseCapture += (_, _) => { if (from != null) End(null); };
        }
        public Task<(Rect32?, nint)> Ask() { win.Show(); win.Place(all); Native.SetForegroundWindow(win.Handle()); win.Activate(); win.Focus(); Move(); return done.Task; }
        void End(Rect32? r) { from = null; if (!done.TrySetResult((r, over))) return; win.Close(); }
        void Move()
        {
            var p = Native.Pressed(); if (what == Take.Window) { over = 0; foreach (var w in Desktop.Windows.Where(x => !x.Minimized)) if (DwmGetWindowAttribute(w.Hwnd, 9, out var r, 16) == 0 && p.X >= r.L && p.X < r.R && p.Y >= r.T && p.Y < r.B) { over = w.Hwnd; now = r; break; } if (over == 0) now = default; }
            else if (what == Take.Colour) now = new(p.X, p.Y, p.X + 1, p.Y + 1); else if (from is { } f) now = new(Math.Min(f.X, p.X), Math.Min(f.Y, p.Y), Math.Max(f.X, p.X), Math.Max(f.Y, p.Y)); if (what == Take.Colour) return; double k = VisualTreeHelper.GetDpi(win).DpiScaleX; Rect In(Rect32 r) => new((r.L - all.L) / k, (r.T - all.T) / k, r.W / k, r.H / k); var hole = new RectangleGeometry(now.W > 0 ? In(now) : new(0, 0, 0, 0)); veil.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(In(all)), hole); frame.Data = now.W > 0 ? hole : null;
        }
    }
}
