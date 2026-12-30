using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>
/// A floating piece of glass with live controls on it. One spring opens and closes it, so it can be turned round halfway;
/// four more carry its place and size. The glass grows from its origin while the text only fades and slides.
/// </summary>
class Sheet : IDisposable
{
    protected readonly Overlay Glass; public readonly GlassBody Body; public readonly Window Win; public readonly double K;
    /// <summary>What its window covers now, in pixels.</summary>
    protected Rect32 WinAt => winAt;
    protected double Radius; readonly Grid stage = new(); readonly TranslateTransform slide = new(); readonly RectangleGeometry clip = new();
    protected readonly Border Host = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    public Spring Shown = new(0); Spring x, y, w, h; Rect32 winAt; bool visible, disposed; protected double OpenedAt = -1;
    /// <summary>Where it grows from, as a fraction of the card.</summary>
    public Vector2 Origin = new(.5f, 0);
    public double Rise = -7;
    /// <summary>There at once when it opens: something one types into, or a menu.</summary>
    protected virtual bool Instant => false;
    public bool Open => Shown.Target > 0;
    public bool Visible => visible;
    /// <summary>How far it still has to travel, in pixels.</summary>
    protected double Travel => Math.Abs(x.X - x.Target) + Math.Abs(y.X - y.Target) + Math.Abs(w.X - w.Target);
    /// <summary>Where it is at this moment, in pixels.</summary>
    protected Rect Now => new(x.X, y.X, Math.Max(0, w.X), Math.Max(0, h.X));
    /// <summary>Pace and damping of its place, and of its size.</summary>
    protected virtual (double w, double z, double sw, double sz) Flow => (19, 1, 19, 1);
    public Rect32 Target => new((int)x.Target, (int)y.Target, (int)(x.Target + w.Target), (int)(y.Target + h.Target));

    public Sheet(string title, double scale, double radius, bool activates, Thickness pad)
    {
        (K, Radius) = (scale, radius);
        Glass = new(title + " glass", new(0, 0, 8, 8)); Body = new(false, scale, (float)(radius * scale)); Body.Visual.RelativeSizeAdjustment = Vector2.One; Glass.Root.Children.InsertAtTop(Body.Visual);
        Win = Ui.Clear(title, Glass.Hwnd, activates); AutomationProperties.SetName(Win, title);
        Host.Padding = pad; Host.RenderTransform = slide; stage.Children.Add(Host); stage.Clip = clip; Win.Content = stage;
        Win.PreviewMouseMove += (_, e) =>
        {
            if (Comfort.Still || Comfort.Saver || Comfort.HighContrast || !Open) return; var p = e.GetPosition(Win); (lightX.Target, lightY.Target) = (winAt.L + p.X * K, winAt.T + p.Y * K);
            if (lit.X < .01) { lightX.Snap(lightX.Target); lightY.Snap(lightY.Target); } lit.Target = 1; Frame.Run(Light);
        };
        Win.MouseLeave += (_, _) => { lit.Target = 0; Frame.Run(Light); };
        Restyle();
    }
    // ---- light on the rim that follows the pointer, on a step of its own so that it lays nothing out
    Spring lightX = new(0), lightY = new(0), lit = new(0);
    /// <summary>Radius in DIPs, peak opacity, pace and damping of the pursuit, seconds in and out.</summary>
    protected virtual (double radius, double peak, double w, double z, double into, double away) Shine => (92, .32, 32, .93, .11, .21);
    bool Light(double dt, double now)
    {
        if (disposed) return false; var s = Shine; if (!visible) lit.Snap(0);
        bool more = lightX.Step(dt, s.w, s.z, .1) | lightY.Step(dt, s.w, s.z, .1) | lit.Step(dt, 4.7 / (lit.Target > 0 ? s.into : s.away), 1, .004);
        Glint(lightX.X - Glass.Bounds.L, lightY.X - Glass.Bounds.T, s.radius * K, s.peak * lit.X); return more;
    }
    protected virtual void Glint(double x, double y, double radius, double peak) => Body.Glint(x, y, radius, peak);
    public virtual void Restyle() => Body.SetFinish(Shell.Glass, Shell.GlassFade);
    public virtual void Dispose() { if (disposed) return; disposed = true; Win.Close(); Glass.Dispose(); }

    /// <summary>Lays content out at a width and says how tall it wants to be, both in DIPs.</summary>
    public double Fill(UIElement content, double width, double most = double.PositiveInfinity)
    {
        Host.Child = content; Host.Width = width; Host.Height = double.NaN; Host.InvalidateMeasure(); Host.Measure(new(width, most)); return Math.Min(most, Math.Ceiling(Host.DesiredSize.Height));
    }
    /// <summary>Whole pixels that hold a height. Rounding down would leave it half a pixel short, and show a scroll bar for that.</summary>
    public static double Pixels(double dips, double scale) => Math.Ceiling(dips * scale - .001);
    /// <summary>Moves or resizes; from closed it is simply there.</summary>
    public void Place(double left, double top, double width, double height, bool jump = false)
    {
        Host.Width = width / K; Host.Height = height / K;
        var from = visible && !jump ? new Rect(x.X, y.X, w.X, h.X) : new Rect(left, top, width, height);
        if (!visible || jump) { x.Snap(left); y.Snap(top); w.Snap(width); h.Snap(height); } else (x.Target, y.Target, w.Target, h.Target) = (left, top, width, height);
        Reach(Rect.Union(from, new Rect(left, top, width, height))); Wake();
    }
    void Reach(Rect r)
    {
        winAt = new((int)Math.Floor(r.X), (int)Math.Floor(r.Y), (int)Math.Ceiling(r.Right), (int)Math.Ceiling(r.Bottom)); Win.Place(winAt);
        int pad = (int)(82 * K); Glass.Move(new(winAt.L - pad, winAt.T - pad, winAt.R + pad, winAt.B + pad));
    }
    /// <summary>Carries both windows together, for a drag.</summary>
    public void Carry(double left, double top) => Nudge(Math.Round(left) - x.X, Math.Round(top) - y.X);
    /// <summary>The same by a distance, which leaves a change of size that is under way alone.</summary>
    public void Nudge(double dx, double dy)
    {
        if (dx == 0 && dy == 0) return;
        x.X += dx; x.Target += dx; y.X += dy; y.Target += dy; winAt = new(winAt.L + (int)dx, winAt.T + (int)dy, winAt.R + (int)dx, winAt.B + (int)dy);
        var g = Glass.Bounds; Glass.Moved(new(g.L + (int)dx, g.T + (int)dy, g.R + (int)dx, g.B + (int)dy)); var d = Native.BeginDeferWindowPos(2); const uint f = Native.NoActivate | Native.NoZ | Native.NoSize;
        d = Native.DeferWindowPos(d, Glass.Hwnd, 0, Glass.Bounds.L, Glass.Bounds.T, 0, 0, f); d = Native.DeferWindowPos(d, Win.Handle(), 0, winAt.L, winAt.T, 0, 0, f); Native.EndDeferWindowPos(d);
    }
    public void Reveal(bool focus = false)
    {
        if (!visible) { visible = true; OpenedAt = -1; Paint(0); Glass.Show(true); Win.Show(); Win.Place(winAt); }
        Win.IsHitTestVisible = true; Shown.Target = 1; if (Instant) Shown.Snap(1); Wake();
        if (focus) { Native.SetForegroundWindow(Win.Handle()); Win.Activate(); Win.Focus(); }
    }
    public virtual void Dismiss() { Shown.Target = 0; lit.Target = 0; Win.IsHitTestVisible = false; Wake(); }
    protected void Wake() { if (visible && !disposed) Frame.Run(Step); }
    bool Step(double dt, double now)
    {
        if (disposed) return false; if (OpenedAt < 0) OpenedAt = now;
        bool still = Comfort.Still, more = Shown.Step(dt, still ? 80 : Open ? 19 : 32);
        var f = still ? (200, 1, 200, 1) : Flow; more |= x.Step(dt, f.w, f.z, .1) | y.Step(dt, f.w, f.z, .1) | w.Step(dt, f.sw, f.sz, .1) | h.Step(dt, f.sw, f.sz, .1);
        Paint(now); more |= Extra(dt, now);
        if (more) return true;
        if (!Open) { visible = false; Win.Hide(); Glass.Show(false); Hidden(); return false; }
        if (winAt != Target) Reach(new(x.X, y.X, w.X, h.X)); Paint(now); Extra(0, now); return false;
    }
    /// <summary>More drawing in the same frame; true while it needs another.</summary>
    protected virtual bool Extra(double dt, double now) => false;
    protected virtual void Hidden() { }
    void Paint(double now)
    {
        double p = Shown.X, s = Comfort.Still ? 1 : .94 + .06 * p, ox = x.X + w.X * Origin.X, oy = y.X + h.X * Origin.Y, gx = Glass.Bounds.L, gy = Glass.Bounds.T;
        double L = ox + (x.X - ox) * s - gx, T = oy + (y.X - oy) * s - gy + (Comfort.Still ? 0 : Rise * K * (1 - p)), W = w.X * s, H = h.X * s, r = Math.Min(Radius * K, Math.Min(W, H) / 2);
        if (Shown.Settled && x.Settled && y.Settled) { L = Math.Round(L); T = Math.Round(T); }
        Body.SetPath(Shapes.RoundRect((float)L + .5f, (float)T + .5f, (float)W - 1, (float)H - 1, (float)r)); Body.Shadow(L, T, W, H, 1); Body.Visual.Opacity = (float)M.Clamp(p * 2.4);
        Host.Opacity = M.Clamp((p - .18) / .6); slide.X = (x.X - winAt.L) / K; slide.Y = (y.X - winAt.T) / K + (Comfort.Still ? 0 : Rise * (1 - p));
        clip.Rect = new((x.X - winAt.L) / K, (y.X - winAt.T) / K, w.X / K, h.X / K); clip.RadiusX = clip.RadiusY = Math.Min(Radius, h.X / K / 2);
    }
    protected Vector ToGlass => new(-Glass.Bounds.L, -Glass.Bounds.T);
}

/// <summary>A panel that takes the keyboard. Only one is open at a time and Escape gives focus back.</summary>
abstract class Panel(string title, Screen32 screen, double width, double radius, Thickness pad, bool activates = true) : Sheet(title, screen.Scale, radius, activates, pad)
{
    static readonly Dictionary<(Type, nint), Panel> made = []; static nint before;
    public static Panel? Active { get; private set; }
    public static event Action? Switched;
    protected readonly Screen32 Screen = screen; protected double Width = width;
    /// <summary>True while a system dialog of ours is in front, which is not a reason to close.</summary>
    protected bool Busy; bool wired;
    /// <summary>The panel this one was opened from, which Escape returns to as it was.</summary>
    public Panel? Behind { get; private set; }
    string? spot;
    public bool On(Screen32 s) => s.Handle == Screen.Handle;
    protected abstract UIElement Build();
    /// <summary>Left edge in DIPs inside the monitor.</summary>
    protected virtual double Left(double w) => w - Width - 12;
    protected virtual double Top(double h) => 46;
    protected virtual double Bottom => 12;

    public static T Get<T>(Screen32 s, Func<Screen32, T> make) where T : Panel { if (!made.TryGetValue((typeof(T), s.Handle), out var p)) made[(typeof(T), s.Handle)] = p = make(s); return (T)p; }
    public static void DropAll() { CloseActive(false); foreach (var p in made.Values) p.Dispose(); made.Clear(); }
    public static void RestyleAll() { foreach (var p in made.Values) p.Restyle(); }
    /// <summary>The press on the button that opened a panel already takes the panel out of front, which closes it. The click that follows must not open it again.</summary>
    public void Toggle() { if (Active == this) CloseActive(); else if (left != this || Environment.TickCount64 - leftAt > 400) Launch(); left = null; } static Panel? left; static long leftAt;
    /// <summary>The press of this very click has just closed it.</summary>
    protected bool JustLeft { get { bool was = left == this && Environment.TickCount64 - leftAt < 400; left = null; return was; } }
    public void Launch(bool focus = true, Panel? behind = null)
    {
        if (behind != null && Active == behind) behind.spot = Keyboard.FocusedElement is DependencyObject o ? AutomationProperties.GetName(o) : null; Behind = behind; Fresh(); Go(focus);
    }
    /// <summary>One step back, if this panel came from another.</summary>
    protected bool Back() { if (Behind is not { } p) return false; Behind = null; p.Go(true); p.Win.Dispatcher.BeginInvoke(() => { if (p.spot != null && Active == p && Named(p.Win, p.spot) is { } e) { e.Focus(); Keyboard.Focus(e); } }, DispatcherPriority.Loaded); return true; }
    protected static UIElement? Named(DependencyObject o, string name) { if (o is UIElement { Focusable: true, IsVisible: true } u && AutomationProperties.GetName(u) == name) return u; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) if (Named(VisualTreeHelper.GetChild(o, i), name) is { } f) return f; return null; }
    /// <summary>Opened anew, not returned to.</summary>
    protected virtual void Fresh() { }
    void Go(bool focus)
    {
        if (!wired) { wired = true; Win.Deactivated += (_, _) => { if (Active == this && !Busy) { CloseActive(false); (left, leftAt) = (this, Environment.TickCount64); } }; Win.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; if (!Escape() && !Back()) CloseActive(); } }; }
        var old = Active; if (old == null || before == 0) before = Desktop.LastApp;
        if (old != this) { Active = this; old?.Dismiss(); old?.Closed(); }
        Rebuild(); Reveal(focus); if (focus) FocusFirst(); Switched?.Invoke();
    }
    protected virtual void FocusFirst() { }
    protected virtual bool Escape() => false;
    protected virtual void Closed() { }
    public void Rebuild()
    {
        double W = Screen.Bounds.W / K, H = Screen.Bounds.H / K, top = Top(H), most = top < 0 ? H + top - 44 : H - top - Bottom; var had = Win.IsKeyboardFocusWithin;
        double tall = Fill(Build(), Math.Min(Width, W * .96), most), wide = Math.Min(Width, W * .96), left = M.Clamp(Left(W), 6, Math.Max(6, W - wide - 6));
        Place(Math.Round(Screen.Bounds.L + left * K), Math.Round(Screen.Bounds.T + (top < 0 ? H + top - tall : top) * K), Math.Round(wide * K), Pixels(tall, K)); if (had) Win.Focus();
    }
    public static void CloseActive(bool giveBack = true)
    {
        var p = Active; if (p == null) return; Active = null; bool ours = Native.GetForegroundWindow() == p.Win.Handle(); p.Dismiss(); p.Closed();
        if (giveBack && ours && before != 0 && Native.IsWindow(before) && !Native.IsIconic(before)) Native.SetForegroundWindow(before);
        before = 0; Switched?.Invoke();
    }
    protected static ScrollViewer Scroll(UIElement e, double max = double.PositiveInfinity) => new() { Content = e, MaxHeight = max, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
}

/// <summary>What a message is worth. One with more to say is not pushed away by one with less.</summary>
enum Weight { Word, Act, Bad, Held }

/// <summary>The one place where Breakwater says what happened: a line above the dock, with a way back when there is one.</summary>
sealed class Toast : Sheet
{
    readonly Screen32 s; readonly DispatcherTimer gone = new(DispatcherPriority.Input); (string text, Weight rank, string? act, Action? go)? next; string? offered; TextBlock? said; Weight rank; double left, full; Rectangle? line; double tall, width;
    /// <summary>The first pixel, seen from above, that is taken by the dock or by what stands on it.</summary>
    public Func<int>? Floor;
    protected override (double w, double z, double sw, double sz) Flow => (31, .89, 31, 1);
    public Toast(Screen32 on) : base("Breakwater message", on.Scale, 14, false, new(0)) { s = on; Rise = 8; gone.Tick += (_, _) => Tick(); Panel.Switched += Dodge; }
    public override void Dispose() { gone.Stop(); Panel.Switched -= Dodge; base.Dispose(); }
    /// <summary>How long it stays, in seconds. Longer if Windows has been told so.</summary>
    public static double Stay(int letters, Weight w, double windows) => Math.Max(Math.Max(w == Weight.Word ? 2.4 : 8, letters * .06), windows > 5 ? windows : 0);
    /// <summary>Whether a new message waits until the one that is up has gone.</summary>
    public static bool Waits(Weight now, Weight next) => next < now;
    public void Say(string text, Weight w = Weight.Word, string? act = null, Action? go = null)
    {
        if (Open && Waits(rank, w)) { next = (text, w, act, go); return; } rank = w; offered = act; said = null; bool bad = w == Weight.Bad, wide = act != null; line = null;
        var t = Ui.Text(text, wide ? 14 : 13, 500); said = t; t.TextWrapping = TextWrapping.Wrap; t.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetLiveSetting(t, bad ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite); var row = new DockPanel { Margin = new(16, 10, wide ? 12 : 16, 10), VerticalAlignment = VerticalAlignment.Center };
        if (bad || wide) { var mark = Ui.Icon(bad ? "warn" : w == Weight.Held ? "zip" : "check", wide ? 20 : 18, bad ? Ui.B("#ff9c95") : null); var under = new Rectangle { Width = 14, Height = 1.6, RadiusX = .8, RadiusY = .8, Fill = Ui.B("#ffcb78"), Margin = new(0, 3, 0, 0), Visibility = bad ? Visibility.Collapsed : Visibility.Visible }; var lead = Ui.Column(0, mark, under); ((FrameworkElement)lead).VerticalAlignment = VerticalAlignment.Center; ((FrameworkElement)lead).Margin = new(0, 0, 12, 0); DockPanel.SetDock(lead, System.Windows.Controls.Dock.Left); row.Children.Add(lead); }
        if (wide) { var a = Ui.Text(act!, 13, 600); a.Foreground = Ui.B("#ffcb78"); var b = Ui.Button(a, act!, () => { next = null; Dismiss(); go!(); }, "#ffcb7814", 9, new(12, 0, 12, 0)); b.Height = 32; b.MinWidth = 64; b.Margin = new(12, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(b, System.Windows.Controls.Dock.Right); row.Children.Add(b); }
        row.Children.Add(t); var all = new Grid { MinHeight = wide ? 56 : 44, Children = { row } }; row.Measure(new(360, 300)); width = wide ? 384 : Math.Max(176, Math.Ceiling(Math.Min(360, row.DesiredSize.Width + 1))); full = left = Stay(text.Length, w, Pause()); if (wide) { line = new() { Height = 1.6, Fill = Ui.B("#ffcb78"), Opacity = .7, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Width = width - 32, Margin = new(16, 0, 0, 3), RadiusX = .8, RadiusY = .8 }; all.Children.Add(line); }
        bool there = Open; Radius = wide ? 16 : 14; tall = Fill(all, width); Stand(!there); Reveal(); if (there) t.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(100)));
        // a plain line lets the pointer through to what is under it
        Win.IsHitTestVisible = wide; nint style = Native.GetWindowLongPtrW(Win.Handle(), Native.ExStyle); Native.SetWindowLongPtrW(Win.Handle(), Native.ExStyle, wide ? style & ~0x20 : style | 0x20);
        if (System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(t) is { } peer) peer.RaiseAutomationEvent(System.Windows.Automation.Peers.AutomationEvents.LiveRegionChanged);
        gone.Stop(); if (w == Weight.Held) return; gone.Interval = TimeSpan.FromSeconds(wide ? 1 : full); gone.Start();
    }
    /// <summary>Other words in the message that is up, in place.</summary>
    public void Reword(string act, string text) { if (Open && offered == act && said != null) said.Text = text; }
    public void Drop(string act) { if (Open && offered == act) { gone.Stop(); Dismiss(); } }
    void Tick()
    {
        if (line == null) { gone.Stop(); Dismiss(); return; } if (Win.IsMouseOver || Win.IsKeyboardFocusWithin) return; left--; line.Width = Math.Max(0, (width - 32) * left / full); if (left <= 0) { gone.Stop(); Dismiss(); }
    }
    /// <summary>Windows' own "dismiss notifications after this amount of time".</summary>
    static double Pause() { uint v = 5; return Native.SystemParametersInfoW(0x2016, 0, ref v, 0) ? v : 5; }
    void Stand(bool jump) { int foot = Floor?.Invoke() ?? s.Bounds.B - (int)(s.Bounds.H * .17); Place(Math.Round(s.Bounds.L + (s.Bounds.W - width * K) / 2), Math.Round(foot - tall * K), Math.Round(width * K), Pixels(tall, K), jump); }
    void Dodge() { if (Open) Stand(false); }
    protected override void Hidden() { if (next is { } n) { next = null; Win.Dispatcher.BeginInvoke(() => Say(n.text, n.rank, n.act, n.go)); } }
}
