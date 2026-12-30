using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Windows.UI.Composition;
namespace Breakwater;

/// <summary>One handle between two windows that stand side by side. It is there only while someone adjusts them.</summary>
sealed class SplitPanel : Panel
{
    /// <summary>How far apart they may stand and still be neighbours, in pixels, and the least width a window is asked to take.</summary>
    const int Gap = 28, Least = 200; static readonly double[] marks = [1 / 3.0, .5, 2 / 3.0];
    AppWindow left = null!, right = null!; Rect32 l0, r0, o0, p0; int x, sent; double sentAt = -1; bool moved, held, busy; Point32 from; int fromX; Overlay? line; readonly TextBlock pct = Ui.Data("", 12.5, 650);
    static SplitPanel For(Screen32 s) => Get(s, x => new SplitPanel(x));
    SplitPanel(Screen32 s) : base("Adjust split", s, 58, 16, new(0))
    {
        Origin = new(.5f, .5f); Rise = 0; pct.HorizontalAlignment = HorizontalAlignment.Center; Win.PreviewKeyDown += (_, e) => { int by = e.Key == Key.Left ? -1 : e.Key == Key.Right ? 1 : 0; if (by != 0) { e.Handled = true; To(x + by * (int)((Keyboard.Modifiers == ModifierKeys.Shift ? 80 : 20) * K), false); } else if (e.Key == Key.Enter) { e.Handled = true; CloseActive(); } };
    }
    /// <summary>The pair a window belongs to: the front-most neighbour that shares most of its height, and which of the two stands on the left.</summary>
    public static (int left, int right)? Pair(Rect32[] all, int me)
    {
        for (int i = 0; i < all.Length; i++)
        {
            if (i == me) continue; var (a, b) = (all[me], all[i]); int high = Math.Min(a.B, b.B) - Math.Max(a.T, b.T); if (high < .6 * Math.Max(a.H, b.H)) continue; if (Math.Abs(a.R - b.L) <= Gap) return (me, i); if (Math.Abs(b.R - a.L) <= Gap) return (i, me);
        }
        return null;
    }
    /// <summary>Where the edge may go: a third, half and two thirds hold it for a moment, and neither window gets too narrow.</summary>
    public static int Stop(int x, int l, int r, int least, int near) { least = Math.Min(least, (r - l) / 2); foreach (var m in marks) { int at = l + (int)Math.Round((r - l) * m); if (Math.Abs(x - at) <= near) return Math.Clamp(at, l + least, r - least); } return Math.Clamp(x, l + least, r - least); }
    /// <summary>Where the edge can be: a window that would not get narrower reaches over it, or out at the far side.</summary>
    public static int Real(int x, Rect32 a, Rect32 b, int r) => a.R > x + 2 ? a.R : b.R > r + 2 ? r - b.W : b.L < x - 2 ? b.L : x;
    static (AppWindow, AppWindow, Screen32)? Of(AppWindow? w)
    {
        if (w == null || Scenes.Private) return null; var all = Desktop.Windows.Where(v => !v.Minimized && !v.Maximized && v.Monitor == w.Monitor && v.Created != 0 && Desktop.Same(v)).ToArray(); int me = Array.FindIndex(all, v => v.Hwnd == w.Hwnd); return me < 0 || Desktop.Taken(w.Monitor) || Native.ScreenOf(w.Monitor) is not { } s || Pair([.. all.Select(v => Native.FrameRect(v.Hwnd))], me) is not { } p ? null : (all[p.left], all[p.right], s);
    }
    public static bool Can(AppWindow? w) => Of(w) != null;
    public static void Show(AppWindow? w)
    {
        if (Of(w) is not { } f) { App.Notice("Put two windows side by side first."); return; } var p = For(f.Item3); (p.left, p.right) = (f.Item1, f.Item2); p.l0 = Native.FrameRect(p.left.Hwnd); p.r0 = Native.FrameRect(p.right.Hwnd); Native.GetWindowRect(p.left.Hwnd, out p.o0); Native.GetWindowRect(p.right.Hwnd, out p.p0); p.x = p.sent = (p.l0.R + p.r0.L) / 2; p.moved = p.held = false; p.Launch();
    }
    (int l, int r, int t, int b) Room => (l0.L, r0.R, Math.Max(l0.T, r0.T), Math.Min(l0.B, r0.B));
    protected override double Left(double w) => (x - Screen.Bounds.L) / K - Width / 2; protected override double Top(double h) => ((Room.t + Room.b) / 2.0 - Screen.Bounds.T) / K - 48;
    protected override UIElement Build()
    {
        if (pct.Parent is System.Windows.Controls.Panel old) old.Children.Remove(pct); var grip = new Border { Width = 3, Height = 34, CornerRadius = new(1.5), Background = Ui.B(Leaf.Amber), HorizontalAlignment = HorizontalAlignment.Center }; var body = new Border { Height = 96, Background = Brushes.Transparent, Cursor = Cursors.SizeWE, Child = Ui.Column(10, grip, pct) }; ((StackPanel)body.Child).VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(Win, Lang.S("Adjust split")); AutomationProperties.SetHelpText(Win, Lang.S("Left and right arrows move the edge, Enter keeps it."));
        body.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) { held = false; body.ReleaseMouseCapture(); To((Room.l + Room.r) / 2, false); return; } Native.GetCursorPos(out from); fromX = x; held = body.CaptureMouse(); };
        body.MouseMove += (_, _) => { if (!held) return; Native.GetCursorPos(out var p); To(Stop(fromX + p.X - from.X, Room.l, Room.r, (int)(Least * K), (int)(9 * K)), true); }; body.MouseLeftButtonUp += (_, _) => { if (!held) return; held = false; body.ReleaseMouseCapture(); Settle(); }; body.LostMouseCapture += (_, _) => held = false;
        if (line == null) { line = new("Breakwater split edge", Edge()); var v = Compose.C.CreateSpriteVisual(); v.RelativeSizeAdjustment = Vector2.One; v.Brush = Compose.C.CreateColorBrush(GlassBody.Ui("#ffcb78")); line.Root.Children.InsertAtTop(v); line.Show(true); } line.Move(Edge()); Say(); return body;
    }
    Rect32 Edge() { int w = Math.Max(1, (int)Math.Round(1.6 * K)); return new(x - w / 2, Room.t, x - w / 2 + w, Room.b); }
    void Say() { double p = (x - Room.l) / (double)Math.Max(1, Room.r - Room.l); pct.Text = $"{p * 100:0}%"; pct.Foreground = marks.Any(m => Math.Abs(p - m) < .002) ? Ui.B(Leaf.Amber) : Ui.B("#ffffff"); }
    void To(int at, bool drag) { x = Stop(at, Room.l, Room.r, (int)(Least * K), 0); if (x == sent && !drag) return; Say(); Carry(Math.Round(x - Width * K / 2), Now.Y); line?.Move(Edge()); Frame.Run(Send); if (!drag) Settle(); }
    /// <summary>Both windows go in one step, and not again before the slower one had time to follow.</summary>
    bool Send(double dt, double now)
    {
        if (Active != this) return false; if (x == sent) return held; if (now - sentAt < .03) return true; sentAt = now; sent = x; if (!Put(x, x)) { Win.Dispatcher.BeginInvoke(() => { if (Active == this) { CloseActive(); App.Fail("Windows didn't let Breakwater resize one of them."); } }); return false; } moved = true; return true;
    }
    bool Put(int a, int b) => One(left, l0 with { R = a }) & One(right, r0 with { L = b });
    static bool One(AppWindow w, Rect32 to) => Desktop.Same(w) && Native.GetWindowRect(w.Hwnd, out var o) && AppPair.MoveTo(w, AppPair.Outer(to, o, Native.FrameRect(w.Hwnd)), false);
    /// <summary>A window with a least width of its own keeps it, and the edge goes to where it really is.</summary>
    async void Settle()
    {
        if (busy) return; busy = true; try { for (int i = 0; i < 3; i++) { await Task.Delay(110); if (Active != this || held) return; if (x != sent) continue; var (a, b) = (Native.FrameRect(left.Hwnd), Native.FrameRect(right.Hwnd)); int real = Real(x, a, b, Room.r); if (real == x) return; x = sent = real; Put(x, x); Say(); Carry(Math.Round(x - Width * K / 2), Now.Y); line?.Move(Edge()); } } finally { busy = false; }
    }
    protected override void FocusFirst() => Win.Focus();
    protected override void Closed()
    {
        line?.Dispose(); line = null; if (!moved) return; moved = false; var (a, b, o, p) = (left, right, o0, p0); App.Undoable(string.Format(Lang.S("Split at {0}"), pct.Text), () => { AppPair.MoveTo(a, o, false); AppPair.MoveTo(b, p, false); });
    }
    public override void Dispose() { line?.Dispose(); line = null; base.Dispose(); }
}
