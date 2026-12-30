using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Breakwater;

/// <summary>A word on the screen, in pixels of the picture it was read from.</summary>
record Seen(string Text, Rect At);
/// <summary>The words a search touches, where they stand and the whole line they are in.</summary>
record Found(string Text, Rect At, string Line);

static class Sight
{
    /// <summary>Every place where the words of a line, one space apart, contain what is looked for. Whole words are marked, as those are what is copied.</summary>
    public static Found[] Find(Seen[][] lines, string q)
    {
        q = q.Trim(); if (q.Length == 0) return []; var all = new List<Found>();
        foreach (var l in lines)
        {
            string line = string.Join(" ", l.Select(w => w.Text)); int from = 0; while (from < line.Length && line.IndexOf(q, from, StringComparison.CurrentCultureIgnoreCase) is >= 0 and var i)
            {
                int at = 0, end = i + q.Length; var hit = new List<Seen>(); int next = end; foreach (var w in l) { if (at < end && at + w.Text.Length > i) { hit.Add(w); next = Math.Max(next, at + w.Text.Length); } at += w.Text.Length + 1; }
                if (hit.Count == 0) break; all.Add(new(string.Join(" ", hit.Select(w => w.Text)), hit.Select(w => w.At).Aggregate(Rect.Union), line)); from = next;
            }
        }
        return [.. all];
    }
    /// <summary>Reads a picture with Windows' own recogniser. Null when Windows has none for the user's languages.</summary>
    public static async Task<Seen[][]?> Read(BitmapSource pic)
    {
        var engine = Windows.Media.Ocr.OcrEngine.TryCreateFromUserProfileLanguages(); if (engine == null) return null; double k = Math.Min(1.5, Windows.Media.Ocr.OcrEngine.MaxImageDimension / (double)Math.Max(pic.PixelWidth, pic.PixelHeight));
        var (bytes, w, h) = await Task.Run(() => { var g = new FormatConvertedBitmap(new TransformedBitmap(pic, new ScaleTransform(k, k)), PixelFormats.Gray8, null, 0); var b = new byte[g.PixelWidth * g.PixelHeight]; g.CopyPixels(b, g.PixelWidth, 0); return (b, g.PixelWidth, g.PixelHeight); });
        using var soft = Windows.Graphics.Imaging.SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(), Windows.Graphics.Imaging.BitmapPixelFormat.Gray8, w, h); var r = await engine.RecognizeAsync(soft);
        return [.. r.Lines.Select(l => l.Words.Select(x => new Seen(x.Text, new(x.BoundingRect.X / k, x.BoundingRect.Y / k, x.BoundingRect.Width / k, x.BoundingRect.Height / k))).ToArray())];
    }
}

/// <summary>Finds words anywhere on the screen, also in pictures. It is looked at once, read on this PC and forgotten when this closes.</summary>
sealed class ScreenFind : Panel
{
    readonly TextBox box = new() { FontSize = 19, MaxLength = 80 }; readonly TextBlock ghost = Ui.Text("Find text on screen", 19, 400, .5), count = Ui.Data("", 13, 500, .8); readonly DockPanel root; Window? cover; Ink? ink; Seen[][] lines = []; Found[] hits = []; int pick; string say = "", start = ""; int asked; Rect spot; Spring sx = new(0), sy = new(0), sw = new(0), sh = new(0), grow = new(0);
    static ScreenFind For(Screen32 s) => Get(s, x => new ScreenFind(x));
    ScreenFind(Screen32 s) : base("Find on screen", s, 520, 18, new(18, 0, 10, 0))
    {
        Rise = -8; AutomationProperties.SetName(box, "Find text on screen"); ghost.IsHitTestVisible = false; ghost.Margin = new(3, 0, 0, 0); AutomationProperties.SetLiveSetting(count, AutomationLiveSetting.Polite); var icon = Ui.Icon("scan", 21); icon.Margin = new(0, 0, 13, 0); count.Margin = new(10, 0, 8, 0); count.VerticalAlignment = VerticalAlignment.Center;
        var again = Tiles.Round("restart", "Look again", Look, 34); again.ToolTip = "F5"; var shut = Tiles.Round("close", "Close", () => CloseActive(), 34); foreach (FrameworkElement e in new FrameworkElement[] { shut, again, count }) DockPanel.SetDock(e, Dock.Right); root = new DockPanel { Height = 60, Children = { shut, again, count, icon, new Grid { Children = { box, ghost } } } };
        box.TextChanged += (_, _) => { ghost.Visibility = box.Text == "" ? Visibility.Visible : Visibility.Hidden; pick = 0; Seek(); };
        box.PreviewKeyDown += (_, e) =>
        {
            bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control), shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift); if (e.Key == Key.F5) Look(); else if (e.Key is Key.Enter or Key.Down or Key.Up) { if (hits.Length > 0) { pick = (pick + (e.Key == Key.Up || shift ? hits.Length - 1 : 1)) % hits.Length; Point(); } } else if (e.Key == Key.C && ctrl && box.SelectionLength == 0 && hits.Length > 0) Copy(hits[pick], shift); else return; e.Handled = true;
        };
    }
    public static void Show(Screen32 s, string q = "") { if (Scenes.Private) { App.Notice("Leave Private mode to search the screen."); return; } var f = For(s); f.start = q; f.Launch(); }
    protected override double Left(double w) => (w - Width) / 2; protected override double Top(double h) => 56;
    protected override UIElement Build() => root;
    protected override void FocusFirst() { box.Text = start; box.SelectAll(); box.Focus(); Keyboard.Focus(box); if (cover == null) Look(); }
    async void Look()
    {
        int mine = ++asked; lines = []; Tell("Reading visible text…"); Seek(); Seen[][]? got = null; string? bad = null;
        try { var pic = await Shot.Area(Screen.Bounds); if (mine != asked) return; if (pic == null || Shot.Blank(pic)) bad = "This screen can't be read"; else { got = await Sight.Read(pic); if (got == null) bad = "Text recognition unavailable"; } }
        catch (Exception e) when (e is COMException or ArgumentException or InvalidOperationException or OutOfMemoryException) { Log.Error("find", e); bad = "This screen can't be read"; }
        if (mine != asked || Active != this) return; lines = got ?? []; say = bad ?? ""; Dim(); Seek();
    }
    void Tell(string s) { say = s; count.Text = Lang.S(s); }
    /// <summary>The veil with the marks. It lies under the search field and never takes the keyboard.</summary>
    void Dim()
    {
        if (cover != null) return; cover = Ui.Clear("Breakwater matches", 0, false); ink = new(Paint); cover.Content = new Border { Background = Ui.B("#01000000"), Child = ink }; cover.MouseMove += (_, e) => cover.Cursor = At(e.GetPosition(cover)) >= 0 ? Cursors.Hand : null;
        cover.MouseLeftButtonUp += (_, e) => { int i = At(e.GetPosition(cover)); if (i < 0) { CloseActive(); return; } pick = i; Point(); Copy(hits[i], Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)); };
        cover.Show(); cover.Place(Screen.Bounds); Native.SetWindowPos(cover.Handle(), Glass.Hwnd, 0, 0, 0, 0, Native.NoActivate | Native.NoMove | Native.NoSize); if (!Comfort.Still) ink.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)));
    }
    Rect Dip(Rect r) => new(r.X / K, r.Y / K, r.Width / K, r.Height / K);
    int At(Point p) => Array.FindIndex(hits, h => Rect.Inflate(Dip(h.At), 5, 5).Contains(p));
    void Seek()
    {
        hits = Sight.Find(lines, box.Text); if (say == "") count.Text = box.Text.Trim() == "" ? "" : hits.Length == 0 ? Lang.S("No matches") : $"{pick + 1} / {hits.Length}"; else count.Text = Lang.S(say); if (hits.Length == 0) { ink?.InvalidateVisual(); return; }
        // the first one is the nearest to the top left, as one reads
        Point(true);
    }
    void Point(bool fresh = false)
    {
        count.Text = $"{pick + 1} / {hits.Length}"; var r = Rect.Inflate(Dip(hits[pick].At), 5, 4); bool far = fresh || spot.IsEmpty || (r.TopLeft - spot.TopLeft).Length > 240 || Comfort.Still; spot = r; AutomationProperties.SetHelpText(box, hits[pick].Line); if (far) { sx.Snap(r.X); sy.Snap(r.Y); sw.Snap(r.Width); sh.Snap(r.Height); grow.Snap(Comfort.Still ? 1 : 0); }
        (sx.Target, sy.Target, sw.Target, sh.Target, grow.Target) = (r.X, r.Y, r.Width, r.Height, 1); Frame.Run(Move); ink?.InvalidateVisual();
    }
    bool Move(double dt, double now) { if (cover == null) return false; bool m = sx.Step(dt, 35, .9, .05) | sy.Step(dt, 35, .9, .05) | sw.Step(dt, 35, .9, .05) | sh.Step(dt, 35, .9, .05) | grow.Step(dt, 34, 1, .004); ink?.InvalidateVisual(); return m; }
    void Paint(DrawingContext dc)
    {
        var all = new Rect(0, 0, Screen.Bounds.W / K, Screen.Bounds.H / K); if (hits.Length == 0) { dc.DrawRectangle(Ui.B("#00000033"), null, all); return; }
        var holes = new GeometryGroup { FillRule = FillRule.Nonzero }; foreach (var h in hits) holes.Children.Add(new RectangleGeometry(Rect.Inflate(Dip(h.At), 5, 4), 3, 3)); dc.DrawGeometry(Ui.B("#00000052"), null, new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(all), holes));
        for (int i = 0; i < hits.Length; i++) if (i != pick) Corners(dc, Rect.Inflate(Dip(hits[i].At), 5, 4), Leaf.P("#f6f5f0a6", 1.6), 8); Corners(dc, new(sx.X, sy.X, Math.Max(1, sw.X), Math.Max(1, sh.X)), Leaf.P(Leaf.Amber, 1.6), 3 + 5 * grow.X);
    }
    static void Corners(DrawingContext dc, Rect r, Pen pen, double long_)
    {
        long_ = Math.Min(long_, Math.Min(r.Width, r.Height) / 2); foreach (var (c, x, y) in new[] { (r.TopLeft, 1, 1), (r.TopRight, -1, 1), (r.BottomLeft, 1, -1), (r.BottomRight, -1, -1) }) { dc.DrawLine(pen, c, new(c.X + long_ * x, c.Y)); dc.DrawLine(pen, c, new(c.X, c.Y + long_ * y)); }
    }
    void Copy(Found m, bool line) => App.Notice(!Clips.Copy(line ? m.Line : m.Text) ? "Another app is using the clipboard. Try again." : line ? "Line copied" : "Text copied");
    /// <summary>Nothing that was read outlives this.</summary>
    protected override void Closed() { asked++; lines = []; hits = []; say = ""; spot = Rect.Empty; count.Text = ""; cover?.Close(); cover = null; ink = null; box.Text = ""; }
    public override void Dispose() { Closed(); base.Dispose(); }
}
