using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Panel_ = System.Windows.Controls.Panel;
using Outline_ = System.Windows.Shapes.Path;
namespace Breakwater;

/// <summary>
/// The one surface for what is going on: a cap on the top edge that grows into a page. The window never resizes; one outline cuts the picture,
/// the shadow and the part that takes the pointer, and springs carry it from wherever it is, so it can be turned round halfway.
/// </summary>
sealed class Notch : IDisposable
{
    public const double Window = 760, Strip = 125; static bool Home => Store.Now.NotchHome; double Wide => Home ? Pages.Across(State.Page) : 422; static double Round => Home ? Store.Now.WidgetRound + 3 : 32; const string Surface = Token.Ink;
    public readonly Screen32 Screen; public readonly NotchState State = new(); public readonly Window Win; readonly double K; readonly Overlay glass; readonly GlassBody body; readonly Rect32 at;
    readonly Canvas root = new(); readonly Grid ink = new(); readonly Outline_ fill = new() { Fill = Ui.B(Surface) }, light = new() { Opacity = 0, IsHitTestVisible = false }, wash = new() { Opacity = 0, IsHitTestVisible = false }, edge = new() { IsHitTestVisible = false, Stroke = new LinearGradientBrush(new GradientStopCollection { new(Finish.Css("#ffffff00"), 0), new(Finish.Css("#ffffff14"), .3), new(Finish.Css("#ffffff14"), 1) }, 90) };
    /// <summary>How far the song is, along the foot of the closed notch. It is looked at once a second.</summary>
    readonly Index run = new(100) { IsHitTestVisible = false, Opacity = 0 }; readonly DispatcherTimer second_ = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) }; bool Runs => first?.Rank == Rank.Music && !State.Open && Media.Now is { } t && t.Length > t.Start;
    void Along() { if (Media.Now is { } t && t.Length > t.Start) run.Show(M.Clamp((t.Here - t.Start) / (t.Length - t.Start))); }
    /// <summary>While the lyrics open or close, the mark of the position goes along with them: one mark that belongs to both. Ride is 0 on the closed notch and 1 on the track of the open one.</summary>
    Spring ride = new(0); readonly Border mark = new() { Width = 2.4, CornerRadius = new(.8), Background = Ui.B("#fff4dc") }, gone_ = new() { Height = 2.4, CornerRadius = new(1.2), Background = Ui.B("#ffd08a") }, ahead = new() { Height = 2.4, CornerRadius = new(1.2), Background = Ui.B("#ffffff38") }; readonly Canvas trail = new() { IsHitTestVisible = false, Visibility = Visibility.Hidden };
    /// <summary>The height of the mark on its way, in DIPs: long while it travels, as tall as each track wants at the ends.</summary>
    public static double Mark(double r) => M.Mix(6.4, 7.2, r) + 5.2 * Math.Sin(Math.PI * M.Clamp(r));
    bool Ride(double l, double top, double H)
    {
        bool on = !ride.Settled && view?.Bar is { ActualWidth: > 12 } b0 && b0.IsDescendantOf(card) && Media.Now is { } t0 && t0.Length > t0.Start; if (view?.Bar is { } bar) bar.Opacity = on ? 0 : 1; run.Bare = on; trail.Visibility = on ? Visibility.Visible : Visibility.Hidden; if (!on) return false;
        Along(); var b = view!.Bar!; var at = b.TransformToAncestor(root).Transform(new(0, 0)); double r = M.Clamp(ride.X, 0, 1.03), wide = b.ActualWidth, part = run.Part, ax = l + 45.2 + part * (run.Width - 2.4), ay = top + H - 4, bx = at.X + 5.5 + part * (wide - 11), by = at.Y + b.ActualHeight / 2, x = M.Mix(ax, bx, r), y = Math.Min(M.Mix(ay, by, r), top + Math.Max(4, H - 4)), tall = Mark(r), e = Lumen.Ramp(r, .35, .95);
        mark.Height = tall; Canvas.SetLeft(mark, x - 1.2); Canvas.SetTop(mark, y - tall / 2); gone_.Width = Math.Max(0, (x - at.X) * e); Canvas.SetLeft(gone_, x - gone_.Width); ahead.Width = Math.Max(0, (at.X + wide - x) * e); Canvas.SetLeft(ahead, x); foreach (var s in new[] { gone_, ahead }) { Canvas.SetTop(s, y - 1.2); s.Opacity = Lumen.Ramp(e, 0, .3); } return true;
    }
    /// <summary>"−12 s" beside the cover of the small closed notch.</summary>
    readonly TextBlock back = Ui.Data("", 13, 600); void Pressed() { back.Text = Replay.Word ?? ""; if (!State.Open && !Sung && first?.Rank == Rank.Music) Replay.Flash(back, 50, 150, 850, 1030); if (Open) view?.Tick?.Invoke(); }
    void Moved(double a, double b) { if (Runs) Leaf.Run(200, e => run.Show(M.Mix(a, b, e))); else if (Open && view?.Bar is { } s) Leaf.Run(200, e => s.Show(M.Mix(a, b, e) * s.Maximum)); }
    /// <summary>The middle button on a cover goes twelve seconds back. Without a left click to wait for, that one stays instant.</summary>
    public static void Middle(FrameworkElement e) { e.PreviewMouseDown += (_, a) => { if (a.ChangedButton == MouseButton.Middle && Store.Now.Replay) { a.Handled = true; Replay.Go(); } }; if (Store.Now.Replay) e.ToolTip = new ToolTip { Content = Lang.S("Middle-click to replay 12 seconds") }; }
    readonly Border cover = new() { Width = 66, Height = 66, IsHitTestVisible = false, RenderTransformOrigin = new(0, 0) }, face = new() { IsHitTestVisible = false }, page = new() { RenderTransformOrigin = new(.5, 0) }; readonly TransformGroup flight = new(); readonly ScaleTransform size = new(); readonly TranslateTransform place = new(), slip = new(), drop = new(); readonly ScaleTransform grow = new();
    readonly Button cap, bubble, grip; readonly Pager pager; int toward, side; double opened = -9; readonly StackPanel card = new(); readonly Border slack = new() { Height = 0 }; readonly StackPanel tabs = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = 40, Margin = new(0, 7, 0, 5) }; readonly Border line = new() { Height = 1, Margin = new(18, 0, 18, 0), Background = Ui.B("#ffffff1f") };
    Spring w = new(88), h = new(28), x = new(0), float_ = new(0), open = new(0), second = new(0), fly = new(0), hue = new(0), turn = new(1), gulp = new(0); Way way = Way.Pill; int bumps; double kicked = -9; bool shown, disposed, moving, dead, painted; PageView? view; string built = "", capKey = "", bubbleKey = "", tabKey = ""; Act? first, other; Act[] rest = [];
    readonly Border lip = new() { Height = 1, IsHitTestVisible = false, Background = new LinearGradientBrush(new GradientStopCollection { new(Finish.Css("#e3e5ec00"), 0), new(Finish.Css("#e3e5ec"), .35), new(Finish.Css("#e3e5ec"), .65), new(Finish.Css("#e3e5ec00"), 1) }, 0) };
    readonly DispatcherTimer pulse = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(70) }, beat = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(250) }; nint before; Point? from; bool dragged; int lastWheel; string track = "";
    // ---- a card of Home that becomes the page it opens, and the way back
    readonly Canvas air = new() { IsHitTestVisible = false, Visibility = Visibility.Hidden }; readonly Image past = new(); readonly Grid ghost = new(); readonly Border leaves = new(), comes = new(); readonly Image gone = Words(), born = Words(); FrameworkElement? lands; Rect flyFrom, flyTo; bool flying, aimed, homeward; double flyAt, flyT; string at0 = ""; bool plain; double low = 28, high = 400;
    static readonly System.Windows.Media.Animation.KeySpline away = new(.2, .82, .18, 1), home_ = new(.25, 0, .2, 1); double FlyFor => homeward ? .23 : .29; public bool Flying => flying && aimed;
    static Rect Of(FrameworkElement e, UIElement to) => e.TransformToAncestor(to).TransformBounds(new(e.RenderSize));
    /// <summary>Takes a picture of the page that leaves, if the next one has a place for one of its parts.</summary>
    void Lift(PageView was, PageView next)
    {
        Land(); if (!Home || Comfort.Still || !Open || !card.IsVisible) return; FrameworkElement? src = next.Hero != null && was.Cards?.GetValueOrDefault(State.Page) is { } c ? c : null; homeward = src == null; if (homeward && next.Cards?.ContainsKey(at0) == true) src = was.Hero;
        if (src is not { IsLoaded: true, ActualWidth: > 0 } || !src.IsDescendantOf(page) || page.ActualWidth < 1) return; var size = page.RenderSize; var shot = Shoot(page);
        // The sky of Weather paints itself at every size, or its moon would be squashed.
        flyFrom = Of(src, root); var all = Of(page, root); past.Source = shot; past.Width = size.Width; past.Height = size.Height; Canvas.SetLeft(past, all.X); Canvas.SetTop(past, all.Y); past.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new(size)), new RectangleGeometry(Of(src, page), 16, 16)); leaves.Background = Plate(src, gone); if ((homeward ? at0 : State.Page) == "weather" && Weather.Now != null) (leaves.Background, leaves.Child) = (null, Tiles.Paint(1, 16, false)); flying = true; aimed = false; flyAt = -1; flyT = 0;
    }
    static Image Words() => new() { Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    /// <summary>The surface of a card without its words, which go into a picture of their own. Tag names the part that holds them; without one it all stays together.</summary>
    ImageBrush Plate(FrameworkElement e, Image words)
    {
        if (e.Tag is not FrameworkElement { ActualWidth: > 0 } w) { words.Source = null; return True(Shoot(e), new(e.RenderSize)); }
        var at = Of(w, e); words.Source = Shoot(w); words.Margin = new(at.X, at.Y, 0, 0); double was = w.Opacity; w.Opacity = 0;
        try { return new(Shoot(e)) { Stretch = Math.Abs(e.ActualWidth - e.ActualHeight) < 1 ? Stretch.Uniform : Stretch.Fill }; } finally { w.Opacity = was; }
    }
    /// <summary>Part of a picture at its own size from the top left, however large the shape is: words are never stretched.</summary>
    static ImageBrush True(ImageSource shot, Rect part) => new(shot) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = part, Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top };
    System.Windows.Media.Imaging.BitmapSource Shoot(FrameworkElement e)
    {
        var size = e.RenderSize; var draw = new DrawingVisual(); using (var d = draw.RenderOpen()) d.DrawRectangle(new VisualBrush(e) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new((Point)VisualTreeHelper.GetOffset(e), size) }, null, new(size));       // the brush counts from the parent, margin included
        var shot = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(size.Width * K), (int)Math.Ceiling(size.Height * K), 96 * K, 96 * K, PixelFormats.Pbgra32); shot.Render(draw); shot.Freeze(); return shot;
    }
    /// <summary>The new page is laid out: where the part goes.</summary>
    void Aim()
    {
        if (!flying || aimed) return; root.UpdateLayout(); var to = homeward ? view?.Cards?.GetValueOrDefault(past.Tag as string ?? "") : view?.Hero; if (to is not { ActualWidth: > 0 } || !to.IsDescendantOf(root)) { Land(); return; } grow.ScaleX = grow.ScaleY = 1; slip.X = slip.Y = 0; toward = 0; flyTo = Of(to, root); comes.Background = Plate(to, born); lands = to; to.Opacity = 0; aimed = true; turn.Snap(1); air.Visibility = Visibility.Visible;
    }
    void Land() { if (!flying) return; flying = false; grip.Opacity = 1; air.Visibility = Visibility.Hidden; past.Source = null; leaves.Background = comes.Background = null; gone.Source = born.Source = null; leaves.Child = null; if (lands != null) lands.Opacity = 1; lands = null; }
    void Fly()
    {
        double u = flyT / FlyFor, e = (homeward ? home_ : away).GetSplineProgress(M.Clamp(u)), ms = u * 290; ghost.Width = M.Mix(flyFrom.Width, flyTo.Width, e); ghost.Height = M.Mix(flyFrom.Height, flyTo.Height, e); Canvas.SetLeft(ghost, M.Mix(flyFrom.X, flyTo.X, e)); Canvas.SetTop(ghost, M.Mix(flyFrom.Y, flyTo.Y, e)); leaves.CornerRadius = comes.CornerRadius = new(M.Mix(16, 18, homeward ? 1 - e : e));
        past.Opacity = 1 - Lumen.Ramp(ms, 0, 90); leaves.Opacity = leaves.Child != null ? homeward ? 1 - Lumen.Ramp(ms, 110, 220) : Lumen.Ramp(ms, 0, 110) : 1 - Lumen.Ramp(ms, 45, gone.Source == null ? 130 : 205); comes.Opacity = homeward ? 1 : Lumen.Ramp(ms, 20, 150); gone.Opacity = Lumen.Gone(ms); born.Opacity = Lumen.Born(ms); page.Opacity = grip.Opacity = Lumen.Ramp(ms, 165, 285);
    }
    /// <summary>A file dialog or a drag of ours is going on, which is not a reason to close.</summary>
    public bool Busy;
    static double T => Activity.Clock;
    public bool Open => State.Open;

    public Notch(Screen32 s, nint bar)
    {
        Screen = s; K = s.Scale; int cx = (s.Bounds.L + s.Bounds.R) / 2, half = (int)Math.Round(Window / 2 * K); at = new(cx - half, s.Bounds.T, cx + half, s.Bounds.T + (int)Math.Round(Math.Min(700, s.Bounds.H / K - 60) * K));
        glass = new("Breakwater notch shadow", at with { B = at.B + (int)(60 * K) }); Native.SetWindowLongPtrW(glass.Hwnd, -8, bar);       // owned by the top bar, which Windows then always keeps below
        body = new(false, K, (float)(33 * K)); body.Visual.RelativeSizeAdjustment = Vector2.One; glass.Root.Children.InsertAtTop(body.Visual);
        Win = Ui.Clear("Breakwater notch", glass.Hwnd, false); AutomationProperties.SetName(Win, "Notch");
        flight.Children.Add(size); flight.Children.Add(place); cover.RenderTransform = flight; face.RenderTransform = drop; page.RenderTransform = new TransformGroup { Children = { grow, slip } };
        cap = Ui.Button(new Border(), "Notch", Press, "#00000001", 0, new(0)); bubble = Ui.Button(new Border(), "", Swap, null, 15, new(0)); bubble.Width = bubble.Height = NotchShape.Bubble; Ui.SetHover(cap, cap.Background); Ui.SetHover(bubble, Ui.B("#ffffff18"));
        grip = Ui.Button(new Border { Width = 36, Height = 3, CornerRadius = new(1.5), Background = Ui.B("#ffffff3d") }, "Close the notch", () => Shut(), null, 6, new(12, 5, 12, 7)); grip.HorizontalAlignment = HorizontalAlignment.Center; Ui.SetHover(grip, Brushes.Transparent);
        pager = new(id => { if (T - opened > .35) Go(id); }, by => { if (Ready()) Turn(by); }) { Margin = new(0, 4, 0, 0) }; KeyboardNavigation.SetDirectionalNavigation(tabs, KeyboardNavigationMode.Cycle); KeyboardNavigation.SetTabNavigation(tabs, KeyboardNavigationMode.Once); foreach (UIElement e in new UIElement[] { pager, page, slack, line, tabs, grip }) card.Children.Add(e);
        ink.Children.Add(fill); ink.Children.Add(wash); ink.Children.Add(light); ink.Children.Add(edge); edge.StrokeThickness = Math.Max(1, Math.Floor(K)) / K; root.Children.Add(ink); root.Children.Add(run); second_.Tick += (_, _) => Along(); root.Children.Add(lip); root.Children.Add(cap); root.Children.Add(face); root.Children.Add(verse); root.Children.Add(card); air.Children.Add(past); air.Children.Add(ghost); foreach (var e in new UIElement[] { comes, leaves, gone, born }) ghost.Children.Add(e); root.Children.Add(air); trail.Children.Add(gone_); trail.Children.Add(ahead); trail.Children.Add(mark); root.Children.Add(trail); back.Opacity = 0; back.IsHitTestVisible = false; back.Foreground = Ui.B("#f6f5f0"); root.Children.Add(back); root.Children.Add(cover); root.Children.Add(bubble); Replay.Pressed += Pressed; Replay.Moved += Moved; cap.PreviewMouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle && first?.Rank == Rank.Music && Store.Now.Replay && e.GetPosition(cap).X < 44) { e.Handled = true; Replay.Go(); } }; Win.Content = root;
        Win.MouseEnter += (_, _) => { if (Shows && Leans) return; Point(true); }; Win.MouseLeave += (_, _) => Point(false); Win.IsKeyboardFocusWithinChanged += (_, _) => Lay();
        Win.PreviewMouseLeftButtonDown += (_, e) => { from = Inside(e.OriginalSource) ? null : e.GetPosition(root); dragged = false; }; Win.PreviewMouseMove += (_, e) => { if (from is { } f && e.LeftButton == MouseButtonState.Pressed && !dragged) Drag(e.GetPosition(root) - f); }; Win.PreviewMouseLeftButtonUp += (_, e) => { bool was = dragged; from = null; dragged = false; if (was) { e.Handled = true; cap.ReleaseMouseCapture(); } };
        card.MouseLeftButtonUp += (_, e) => { if (!State.Pinned && Open && !Inside(e.OriginalSource)) Go(State.Page == "sing" ? "home" : State.Page); }; Win.MouseWheel += (_, e) => { if (Shows) { e.Handled = true; if (Tiles.Louder(e.Delta / 120.0) && T - kicked > .25) { kicked = T; Gulp(e.Delta > 0 ? 24 : -24); } return; } if (!Ready()) return; e.Handled = true; Cycle(-Math.Sign(e.Delta)); };
        Win.Deactivated += (_, _) => { if (State.Pinned && !Busy) Shut(false); }; Win.PreviewKeyDown += Keys; Win.AllowDrop = true; Win.DragEnter += (_, e) => { if (!Lands && e.Data.GetDataPresent(DataFormats.FileDrop) && !State.Pinned) { State.Show("bin", T, 6); Build(); Lay(); } }; Win.PreviewDragEnter += Drags; Win.PreviewDragOver += Drags; Win.PreviewDragLeave += (_, _) => { if (Pages.Over != null) grace.Start(); }; grace.Tick += (_, _) => { grace.Stop(); Unload(); }; Win.PreviewDrop += Dropped; Shelf.Accept(root); root.AddHandler(UIElement.DropEvent, new DragEventHandler((_, e) => { if (!Lands && e.Effects == DragDropEffects.Link) Gulp(); }), true);
        card.SizeChanged += (_, _) => { if (Open) Win.Dispatcher.BeginInvoke(Lay); };       // a page that grew by itself
        pulse.Tick += (_, _) => Pulse(); tune.Tick += (_, _) => { Sing(); if (Open) view?.Tick?.Invoke(); }; beat.Tick += (_, _) => { if (Open) view?.Tick?.Invoke(); else beat.Stop(); };
        Win.Place(at); Restyle(); Activity.Changed += Heard; Desk.Changed += Refresh; Clips.Changed += Refresh; Shelf.Changed += Refresh; Weather.Changed += Refresh; Prayer.Changed += Refresh; Devices.Changed += Refresh; Planner.Changed += Refresh; Activity.Changed += Refresh; Panel.Switched += Yield; Store.Changed += Stored; Media.Changed += Sing; Lyrics.Changed += Found; Settle(); Heard();
    }
    public void Dispose()
    {
        if (disposed) return; disposed = true; grace.Stop(); Pages.Over = null; Replay.Pressed -= Pressed; Replay.Moved -= Moved; Activity.Changed -= Heard; Desk.Changed -= Refresh; Clips.Changed -= Refresh; Shelf.Changed -= Refresh; Weather.Changed -= Refresh; Prayer.Changed -= Refresh; Devices.Changed -= Refresh; Planner.Changed -= Refresh; Activity.Changed -= Refresh; Panel.Switched -= Yield; Store.Changed -= Stored; Media.Changed -= Sing; Lyrics.Changed -= Found; tune.Stop(); second_.Stop(); pulse.Stop(); beat.Stop(); view?.Gone?.Invoke(); Win.Close(); glass.Dispose();
    }
    void Stored() { if ((Store.Touched & (Touch.Notch | Touch.Lens | Touch.Other | Touch.Player | Touch.Widget)) != 0) { if ((Store.Touched & (Touch.Notch | Touch.Widget)) != 0) { Restyle(); Sing(); } Refresh(); Lay(); } }
    public void Restyle() { body.Bare(); fill.Stroke = Comfort.HighContrast ? Brushes.White : null; fill.Fill = Ui.B(Comfort.HighContrast ? "#000000" : Surface); wash.Fill = Home && !Comfort.HighContrast ? Sky(Store.Now.NotchSky) : null; passed = false; Lay(); }
    /// <summary>The dark light of the open notch: ink at dusk, and a tint of the day, the rain or the night.</summary>
    static Brush Sky(int i) { if (i == 0) return new LinearGradientBrush(new GradientStopCollection { new(Finish.Css("#0e0f11"), 0), new(Finish.Css(Token.Ink), .6) }, 90); var (a, b, x) = i switch { 1 => ("#3b3230", "#131110", .1), 2 => ("#142938", "#080a0d", .1), _ => ("#271e42", "#0b0911", .15) }; return new RadialGradientBrush(Finish.Css(a), Finish.Css(b)) { Center = new(x, 0), GradientOrigin = new(x, 0), RadiusX = 1, RadiusY = .95 }; }
    /// <summary>A widget is being carried over the notch and would go back into it.</summary>
    public void Welcome(bool on) { fill.Stroke = on || Comfort.HighContrast ? Brushes.White : null; fill.StrokeThickness = on ? 3 : 1; ink.RenderTransformOrigin = new(.5, 0); ink.RenderTransform = on ? new ScaleTransform(1.08, 1.08, Window / 2, 0) : null; }

    // ------------------------------------------------------------ what it shows
    NotchMode Mode => Store.Now.NotchMode;
    /// <summary>With the hybrid dock, while an app is open: a sliver at the edge that keeps title bars clear. News, the microphone, the pointer and the keyboard bring the notch back.</summary>
    bool Slim => Leans && !State.Open && (!over || !Store.Now.NotchHover) && !Win.IsKeyboardFocusWithin && first?.Rank is null or Rank.Music or Rank.Focus && (aside || !Shows); bool over, slim, held, passed;
    /// <summary>The sliver lies over other apps' title bars, so clicks go through it; Shell watches for a pointer that rests there. Without opening on hover it has to take the click itself.</summary>
    bool Through => Slim && Store.Now.NotchHover && !held;
    /// <summary>The pointer is where the sliver is, or would be.</summary>
    public bool Lip(Point32 p) => shown && Leans && Math.Abs(p.X - (Screen.Bounds.L + Screen.Bounds.R) / 2) <= 28 * K && p.Y >= Screen.Bounds.T && p.Y < Screen.Bounds.T + 5 * K;
    public bool Leans => Store.Saved.DockEdge == Edge.Hybrid && Mode != NotchMode.Invisible && Desktop.TopClear(Screen.Handle) && !Desktop.Left.Contains(Screen.Handle);
    /// <summary>Something is being dragged over it, perhaps a file: then it is there to be dropped on.</summary>
    public void Hold(bool on) { if (held == on) return; held = on; Lay(); }
    /// <summary>The device that has just come has a picture, and the cap is tall enough to show it.</summary>
    bool Pictured => first?.Rank == Rank.Device && !State.Open && !Scenes.Private && Activity.Card is { Demo: false } d && Devices.Drawn(Devices.ModelOf(d)) != null;
    bool Split => !Slim && other != null && !State.Open && first != null;
    void Heard() { (first, other, rest) = Activity.Acts.See(T, Scenes.Private); if (Activity.Acts.Next < double.PositiveInfinity) pulse.Start(); Sing(); Refresh(); Lay(); }
    void Pulse()
    {
        bool hold = Busy || Mouse.Captured is Thumb or Slider or TextBox || Win.IsKeyboardFocusWithin && Keyboard.FocusedElement is TextBox || view?.Holds?.Invoke() == true;
        if (State.Tick(T, Store.Now.NotchHover && !dead && Panel.Active == null, hold, Under, Rests)) { if (State.Peek) Opens(); else if (!Open) { Return(Native.GetForegroundWindow() == Win.Handle()); Keyboard.ClearFocus(); } Lay(); }
        if (Activity.Acts.Next <= T) Heard(); if (!State.Moving && Activity.Acts.Next == double.PositiveInfinity) pulse.Stop();
    }
    /// <summary>The page behind what is in front now.</summary>
    string Front => Home ? first?.Rank is Rank.Device or Rank.Mic or Rank.Transfer ? Pages.New(first.Page) : first?.Id == "message" ? "alert" : Game.Here(Screen.Handle) ? "hud" : "home" : first?.Page is { } p && Pages.Has(p) ? p : Store.Now.NotchPages[0];
    /// <summary>What resting on the notch opens: the lyrics of a song that shows, and Home from the very edge.</summary>
    string Under => Reads && !Brim ? "sing" : Front; double Rests => !Reads ? NotchState.Dwell : Brim ? .42 : .18; bool Reads => Home && Shows && lines.Length > 0 && Store.Now.LyricsOnHover;
    bool Brim { get { Native.GetCursorPos(out var p); return p.Y < Screen.Bounds.T + 3 * K; } }
    /// <summary>A click always leads to the notch itself, also from the lyrics that opened under the pointer.</summary>
    void Press() { if (!dragged) Go(Front); }

    // ------------------------------------------------------------ live lyrics
    readonly Verse verse = new(); readonly DispatcherTimer tune = new(DispatcherPriority.Render); Lyrics.Line[] lines = []; string song = ""; bool singing, playing, aside; readonly Linger linger = new(.18, 5); double stopped = -1, kept = -1, left = -1, began = -9;
    double Full => Math.Min(448, Screen.Bounds.W / K * .7);
    /// <summary>The cap is wide and holds a line of the song.</summary>
    bool Sung => singing && first?.Rank == Rank.Music && !State.Open;
    /// <summary>With live lyrics on, a song that plays stays in sight over apps as well: its words, or else the small cap with cover and waves.</summary>
    bool Shows => (singing || playing) && first?.Rank == Rank.Music && !State.Open;
    /// <summary>How much lower than one row the middle of the closed cap sits.</summary>
    double Mid => (Math.Clamp(h.X, 32, Math.Max(low, 32)) - 32) / 2;
    void Found() { Sing(); Refresh(); }
    /// <summary>Brings the line up to date and sleeps until the next one is due. Nothing runs in between.</summary>
    void Sing()
    {
        tune.Stop(); if (disposed) return; var t = shown && Store.Now.NotchLyrics && !Scenes.Private ? Media.Now : null; if (t != null) Lyrics.Look(t); var l = t == null ? [] : Lyrics.For(t); var name = t == null ? "" : t.Title + "\n" + t.Artist;
        if (name != song || l != lines) { if (name != song) { kept = singing && t != null ? T + .35 : -1; stopped = -1; began = T; } song = name; lines = l; verse.Fit(l, Full - 102, t == null ? "" : t.Artist == "" ? t.Title : t.Title + "  ·  " + t.Artist); }
        bool on = false, was = playing; double wait = double.PositiveInfinity;
        if (t is { Playing: true }) { if (stopped >= 0) began = T; stopped = -1; playing = true; } else { if (stopped < 0) stopped = T; playing &= t != null && T - stopped < 2; if (playing) wait = stopped + 2 - T; }
        if (t != null && l.Length > 0)
        {
            double here = Lyrics.Here(t).TotalSeconds; if (t.Playing && verse.Line is >= 0 and var v && v < l.Length && here < l[v].At.TotalSeconds && here > l[v].At.TotalSeconds - .35) here = l[v].At.TotalSeconds;       // the player corrected itself a little: no line twice
            var cue = Lyrics.Play(l, here); on = cue.Open; int word = cue.Line >= 0 && l[cue.Line].Words is { } w ? Array.FindLastIndex(w, x => x.At.TotalSeconds <= here) : -1; double next = cue.Next; if (cue.Line >= 0 && l[cue.Line].Words is { } w2 && word + 1 < w2.Length) next = Math.Min(next, w2[word + 1].At.TotalSeconds);
            if (on) verse.Show(cue.Line, cue.Note, word, next - here < .45, t.Pale); verse.Hush(!t.Playing);
            if (t.Playing) wait = next - here; else on &= playing;
        }
        if (!on && t is { Playing: true } && began + 5 - T is > 0 and var more) { on = true; verse.Show(Verse.Title, false, -1, false, default); verse.Hush(false); wait = Math.Min(wait, more); }       // who is playing, until the first words
        if (!on && kept > T) { on = true; verse.Show(-1, false, -1, true, default); wait = Math.Min(wait, kept - T); }       // the next song may sing too: no closing and opening again
        if (wait < 3600) { tune.Interval = TimeSpan.FromSeconds(Math.Max(.01, wait)); tune.Start(); } if (on != singing || playing != was) { singing = on; if (!on && !playing) aside = false; Lay(); }
    }
    /// <summary>Over an app the song stays where it is, and opens for a pointer that comes to rest on it. With Ctrl held it steps aside, so what lies under it can be reached. True while the pointer is close enough to watch closely.</summary>
    public bool Duck(Point32 p, bool pressed)
    {
        if (!singing && !playing || !Leans || State.Open) { left = -1; if (State.Open) linger.Spend(); else linger.Forget(); if (State.Open && !State.Pinned && over && !Area.Contains(p.X, p.Y)) Point(false); return false; } double dx = Math.Abs(p.X - (Screen.Bounds.L + Screen.Bounds.R) / 2) / K - (singing ? Full : 196) / 2, dy = (p.Y - Screen.Bounds.T) / K - (singing ? verse.Tall : 36), far = p.X < Screen.Bounds.L || p.X >= Screen.Bounds.R || p.Y < Screen.Bounds.T ? 999 : Math.Max(dx, dy); bool was = aside;
        if (far < 24 && (aside || Native.GetAsyncKeyState(0x11) < 0)) { aside = true; left = -1; linger.Spend(); } else if (aside) { if (left < 0) left = T; else if (T - left > .35) aside = false; } if (linger.See(T, p.X / K, p.Y / K, far <= 0 && !Lip(p), pressed) && Home && Store.Now.NotchHover && Panel.Active == null && State.Look(Under, T)) { aside = false; Point(true); Opens(); Lay(); pulse.Start(); return false; } if (aside != was) Lay(); return far < 180 || aside;
    }
    /// <summary>Whether the pointer is on it. WPF says so only when that changes, and has it wrong when the notch opens under a pointer that was on it before.</summary>
    void Point(bool on) { over = on; State.Hover(T, on); pulse.Start(); Lay(); }
    public void Go(string id, string? behind = null, bool verses = false) { Pages.Verses = verses; if (Home) { id = Pages.New(id); if (id is not ("home" or "sing")) behind ??= "home"; } else if (Pages.Eleven(id)) id = Store.Now.NotchPages[0]; if (id == "spaces") { Shut(false); SpacesPanel.For(Screen).Launch(); return; } bool was = State.Pinned; side = Open && Home ? Pages.Side(State.Page, id, Pages.Stops) : 0; if (!was) { before = Native.GetForegroundWindow(); Panel.CloseActive(false); } State.Click(id, behind); if (!was) { Native.SetForegroundWindow(Win.Handle()); Win.Activate(); } Build(); Lay(); if (Home) Win.Dispatcher.BeginInvoke(() => { if (pager.Keyed) return; if (view?.First is { } f) { f.Focus(); Keyboard.Focus(f); } else if (!was || !Win.IsKeyboardFocusWithin) page.MoveFocus(new(FocusNavigationDirection.First)); }, DispatcherPriority.Loaded); else if (!was) Win.Dispatcher.BeginInvoke(() => (tabs.Children.OfType<Button>().FirstOrDefault(b => (string)b.Tag == Pages.Tab(State.Page)) ?? tabs.Children.OfType<Button>().LastOrDefault())?.Focus(), DispatcherPriority.Loaded); }
    public void Toggle() { if (Open) Shut(); else Go(Front); }
    public void Shut(bool giveBack = true) { if (!Open) return; bool ours = Native.GetForegroundWindow() == Win.Handle(); State.Close(); Lay(); if (giveBack) Return(ours); }
    /// <summary>A click in it takes the keyboard from the app in front, which gets it back when the notch closes. Until then the notch would not step aside either.</summary>
    void Return(bool ours) { if (ours && before != 0 && Native.IsWindow(before) && !Native.IsIconic(before)) Native.SetForegroundWindow(before); }
    void Opens() { var f = Native.GetForegroundWindow(); if (f != Win.Handle()) before = f; Build(); }
    /// <summary>A panel took over: one thing at a time.</summary>
    void Yield() { if (Panel.Active is { } p && p.On(Screen)) Shut(false); }
    /// <summary>An event asks to be shown. Returns why it was not.</summary>
    public string? Arrive(string id) { if (!shown) return "full screen or locked"; if (Mode == NotchMode.Invisible) return "the notch is set to invisible"; if (Panel.Active is StartPanel or SearchPanel) return "Start or search is in use"; if (Tour.Running) return "the tour is running"; if (!State.Show(id, T, 4.8)) return "the notch is in use"; Build(); Lay(); pulse.Start(); return null; }
    void Swap() { if (other?.Rank is Rank.Focus or Rank.Music && first?.Rank is Rank.Focus or Rank.Music) { Activity.Acts.Chosen = other.Id; Heard(); } else if (other != null) Go(other.Page); }
    /// <summary>One notch of the wheel is one step, however fast it turns.</summary>
    bool Ready() { if (Environment.TickCount - lastWheel < 260) return false; lastWheel = Environment.TickCount; return true; }
    bool Rows => Home && Store.Now.NotchRow && Pages.Rowed(State.Page) && !State.Passing;
    /// <summary>To the page beside this one. At an end the notch nudges, and only the keyboard goes round.</summary>
    void Turn(int by, bool round = false) { if (Pages.Turn(State.Page, Pages.Stops, by, round) is { } to) Go(to); else Gulp(by > 0 ? 24 : -24); }
    void Cycle(int by)
    {
        if (!Open) { if (other != null) Swap(); return; } if (Home) { if (State.Page == "home") Store.Set(s => s with { NotchFollow = false, NotchSpace = (s.NotchSpace + by + 6) % 6 }); return; } var all = Store.Now.NotchPages; int i = Array.IndexOf(all, Pages.Tab(State.Page)); var to = all[((i < 0 ? 0 : i + by) % all.Length + all.Length) % all.Length]; Go(to);
    }
    /// <summary>Whether a press belongs to a control, or to something with a drag of its own, and so cannot be a swipe.</summary>
    bool Inside(object source) { for (var o = source as DependencyObject; o != null && o != root; o = o is System.Windows.Media.Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o)) if (o != cap && o is ButtonBase or Slider or TextBoxBase or ComboBox or ScrollBar or Stage || o is FrameworkElement { Cursor: { } c } && (c == Cursors.Cross || c == Cursors.SizeNS)) return true; return false; }
    // ------------------------------------------------------------ what is dragged onto it
    readonly DispatcherTimer grace = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(150) }; bool Lands => Home && Store.Now.DropActions && !State.Pinned;
    /// <summary>The kind of drop its source allows. Never a move: the source would then delete what it gave.</summary>
    static DragDropEffects May(DragDropEffects e) => e.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : e.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : DragDropEffects.None;
    void Drags(object _, DragEventArgs e)
    {
        if (!Lands) return; grace.Stop(); e.Handled = true; e.Effects = May(e.AllowedEffects); if (e.Effects == DragDropEffects.None) return;
        if (Pages.Over == null || !Open || State.Page != "land") { if (Load.Of(e.Data) is not { } l) { e.Effects = DragDropEffects.None; return; } if (Open) State.Close(); Pages.Over = l; State.Show("land", T, 6); Build(); Lay(); } Pages.Aim(e.GetPosition);
    }
    void Dropped(object _, DragEventArgs e)
    {
        if (!Lands || Pages.Over is not { } l) return; grace.Stop(); e.Handled = true; e.Effects = May(e.AllowedEffects); int door = Pages.Land_(); Win.Dispatcher.BeginInvoke(() => { if (door >= 0) l.Do(door, this); }, DispatcherPriority.Background); grace.Interval = TimeSpan.FromMilliseconds(420); grace.Start();
    }
    void Unload() { grace.Interval = TimeSpan.FromMilliseconds(150); if (Pages.Over == null) return; Pages.Over = null; if (State.Page == "land" && Open) { State.Close(); Lay(); } }
    void Drag(System.Windows.Vector d) { if (Math.Abs(d.X) >= 32 && Math.Abs(d.X) > Math.Abs(d.Y)) { dragged = true; if (Open && Rows) Turn(-Math.Sign(d.X)); else Cycle(-Math.Sign(d.X)); } else if (d.Y >= 24 && !State.Pinned) { dragged = true; Go(Open ? State.Page : Front); } else if (d.Y <= -24 && Open) { dragged = true; Shut(); } }
    void Keys(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; if (State.Behind is { } b) { if (Home) Go(b); else { State.Back(); Build(); Lay(); } } else Shut(); }
        else if (e.Key == Key.J && Keyboard.Modifiers == ModifierKeys.None && Open && State.Page is "sing" or "music" && Keyboard.FocusedElement is not TextBoxBase && Store.Now.Replay) { e.Handled = true; Replay.Go(); }
        else if (e.Key == Key.Tab && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Open && Rows) { e.Handled = true; Turn(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1, true); }
        else if (e.Key is >= Key.D1 and <= Key.D9 && Keyboard.Modifiers == ModifierKeys.Control && Open && Rows && e.Key - Key.D1 < Pages.Stops.Length) { e.Handled = true; Go(Pages.Stops[e.Key - Key.D1]); }
        else if (e.Key == Key.System && e.SystemKey == Key.Down) { e.Handled = true; Toggle(); }
    }

    /// <summary>Something the page may show has changed. It is rebuilt only when its shape is different, and never while someone types in it.</summary>
    public void Refresh() { if (disposed || !Open) return; if (view?.Key?.Invoke() is { } k && k != built || built == "") { if (!(Win.IsKeyboardFocusWithin && Keyboard.FocusedElement is TextBox)) Build(true); } else view?.Tick?.Invoke(); }
    public void Rebuild() { Build(true); Lay(); }
    /// <summary>Ordinary pages have one of three heights, the largest that of Home, so that going from one to the next moves the words and not the edge. A small card stays small, and a long page takes what it needs.</summary>
    public static double Even(double card) => card is < 240 or >= 416 ? card : card <= 304 ? 304 : card <= 360 ? 360 : 416;
    /// <summary>How high it is, or is about to be.</summary>
    public double High => h.Target;
    public static double PageHeight(Screen32 screen) => Math.Max(120, Math.Floor(screen.Bounds.H / screen.Scale) - 110);
    /// <summary>A page that is being opened, rather than one brought up to date where it stands.</summary>
    public bool Fresh { get; private set; } = true;
    void Build(bool same = false)
    {
        var had = same && Win.IsKeyboardFocusWithin && Keyboard.FocusedElement is DependencyObject o ? AutomationProperties.GetName(o) : null; view?.Gone?.Invoke(); var was = view; Fresh = !same; view = Pages.Make(State.Page, this); if (!same) { if (was != null) Lift(was, view); past.Tag = at0; plain = at0 == "sing" && was != null; at0 = State.Page; } built = view.Key?.Invoke() ?? "-"; // Reserve the page insets and grip when display scaling leaves little vertical room.
        if (Home && view.View is ScrollViewer scroller)
            scroller.MaxHeight = Math.Min(scroller.MaxHeight, PageHeight(Screen));
        page.Child = view.View; if (!same) { toward = side; side = 0; turn.Snap(0); turn.Target = 1; } view.Tick?.Invoke(); Tabs(); beat.Start();
        if (!string.IsNullOrEmpty(had)) Win.Dispatcher.BeginInvoke(() => Named(page, had)?.Focus(), DispatcherPriority.Loaded);
    }
    static UIElement? Named(DependencyObject o, string name) { if (o is UIElement { Focusable: true, IsVisible: true } u && AutomationProperties.GetName(u) == name) return u; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) if (Named(VisualTreeHelper.GetChild(o, i), name) is { } f) return f; return null; }
    void Tabs()
    {
        bool rows = Rows; pager.Visibility = rows ? Visibility.Visible : Visibility.Collapsed; if (rows) pager.Show(Pages.Stops, Pages.Stop(State.Page, Pages.Stops));
        tabs.Visibility = line.Visibility = Home ? Visibility.Collapsed : Visibility.Visible; if (Home) { page.Margin = State.Page == "sing" ? new(20, 16, 20, 0) : State.Page == "land" ? new(16, 14, 16, 0) : State.Page is "home" or "music" ? new(24, 14, 24, 0) : Pages.Thin(State.Page) ? new(17, 7, 17, 0) : new(17, 13, 17, 0); if (rows) page.Margin = page.Margin with { Top = State.Page == "home" ? 0 : 2 }; return; } page.Margin = new(20, 21, 20, 10);
        var on = Pages.Tab(State.Page); var all = Store.Now.NotchPages; if (!all.Contains(on)) on = "more"; var key = string.Join(",", all) + on; if (key == tabKey) return; tabKey = key; bool had = tabs.IsKeyboardFocusWithin; tabs.Children.Clear();
        foreach (var id in all.Append("more")) { var i = Ui.Icon(Pages.Icon(id), 19); i.Opacity = id == on ? 1 : .72; var b = Ui.Button(i, Pages.Name(id) + (id == on ? ", selected" : ""), () => Go(id), id == on ? "#ffffff1c" : null, 19, new(0)); b.Tag = id; b.Width = 56; b.Height = 40; b.Margin = new(all.Length == 5 ? 5 : 9, 0, all.Length == 5 ? 5 : 9, 0); b.ToolTip = new ToolTip { Content = Pages.Name(id), Background = Ui.B("#202024"), Foreground = Brushes.White, BorderBrush = Ui.B("#ffffff30") }; tabs.Children.Add(b); if (had && id == on) b.Focus(); }
    }

    // ------------------------------------------------------------ the compact face
    static readonly string[] bars = [".4", ".75", "1", ".55", ".85", ".35", ".7", ".5"];
    static UIElement Wave(Color tone, bool playing)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Height = 16, VerticalAlignment = VerticalAlignment.Center }; int i = 0; foreach (var b in bars) { double v = double.Parse(b, System.Globalization.CultureInfo.InvariantCulture); var s = new ScaleTransform(1, playing ? v : .2); var bar = new Border { Width = 2.4, Height = 15, CornerRadius = new(1.2), Background = new SolidColorBrush(tone), Margin = new(1.3, 0, 1.3, 0), RenderTransform = s, RenderTransformOrigin = new(.5, .5) }; row.Children.Add(bar); if (playing && !Comfort.Still && !Comfort.Saver) { var a = new DoubleAnimation(v, .22 + (v * 7 % 1) * .35, TimeSpan.FromMilliseconds(420 + i * 67)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() }; Timeline.SetDesiredFrameRate(a, 24); s.BeginAnimation(ScaleTransform.ScaleYProperty, a); } i++; }
        return row;
    }
    public static UIElement Waves(Track t) => Wave(t.Pale, t.Playing);
    /// <summary>What the cap says, how wide that is, and the words for someone who cannot see it.</summary>
    double tallest = 36;
    (UIElement? view, double width, string key, string say) Cap()
    {
        tallest = 36; UIElement Ends(FrameworkElement l, UIElement r) { l.HorizontalAlignment = HorizontalAlignment.Left; return Ui.Sides(l, r, new(11, 0, 13, 0)); } TextBlock Word(string s, double size = 12.5) => Ui.Text(s, size, 600);
        switch (first?.Rank)
        {
            case Rank.Music when Media.Now is { } t: return (Ends(new Border { Width = 24 }, Wave(t.Pale, t.Playing)), Sung ? Full : 196, $"m{t.Playing}{t.Pale}", $"{(t.Playing ? "Playing" : "Paused")}: {t.Title}, {t.Artist}");
            case Rank.Focus: return (Ends(Ui.Icon("timer", 17, Ui.B("#ffd08a")), Time()), 166, "f", "Focus, " + ControlPanel.Clock(Focus.Left) + " left");
            case Rank.Device when Pictured: { var x = Activity.Card!; var name = Trim(Word(x.Name, 14), 190); var line = Ui.Text(string.Join("  ·  ", new[] { x.Presence, Devices.BatteryOf(x) is { } p ? $"{p}%" : null }.Where(v => v != null)), 12); line.Foreground = Ui.B("#caced3"); var words = Ui.Column(1, name, line); words.VerticalAlignment = VerticalAlignment.Center; var pic = Stage.Greet(x.Key, Devices.Drawn(Devices.ModelOf(x))!, 54); var row = Ui.Row(12, pic, words); row.HorizontalAlignment = HorizontalAlignment.Left; row.Margin = new(16, 0, 16, 0); return (row, 344, $"D{x.Key}{x.Name}{line.Text}", x.Name + ", " + line.Text); }
            case Rank.Device when Activity.Card is { } d: return (Ends(Ui.Icon(DevicesPanel.Glyph(d.Kind), 18), Trim(Word(d.Name), 190)), Math.Clamp(74 + Measure(d.Name), 166, 270), "d" + d.Key + d.Name, d.Name + ", " + d.Presence);
            case Rank.Level when Activity.Level is { } v: { var bar = new Index(118, 4); bar.Show(v.Value ?? 0); var part = Word($"{(v.Value ?? 0) * 100:0}%", 12); part.Width = 34; part.TextAlignment = TextAlignment.Right; part.VerticalAlignment = VerticalAlignment.Center; return (Ends(Ui.Icon(v.Icon, 16), v.Value == null ? Word(v.Text) : Ui.Row(6, bar, part)), v.Value == null ? 200 : 208, $"l{v.Icon}{v.Value:0.000}{v.Text}", v.Value is { } n ? $"{v.Text} {n:P0}" : v.Text); }
            case Rank.Mic: return (Ends(Ui.Icon("mic", 17, Ui.B("#ff9f5a")), Trim(Word(Activity.MicApp ?? ""), 120)), 176, "c" + Activity.MicApp, Activity.MicApp + " is using the microphone");
            case { } when Activity.Message is { } m: { var s = m.Text; if (!Scenes.Private && m.Detail.Trim() is { Length: > 0 } more) { tallest = 56; more = more.ReplaceLineEndings(" "); var low = Trim(Ui.Text(more, 12, 400, .7), 288); low.TextTrimming = TextTrimming.CharacterEllipsis; var two = Ui.Column(1, Trim(Word(s, 13), 288), low); two.VerticalAlignment = VerticalAlignment.Center; var both = Ui.Row(12, Ui.Icon(m.Icon, 20), two); both.HorizontalAlignment = HorizontalAlignment.Left; both.Margin = new(16, 0, 16, 0); return (both, Math.Clamp(70 + Math.Max(Measure(s), Measure(more)), 196, 360), "n" + s + more, s + ". " + m.Detail); } return (Ends(Ui.Icon(m.Icon, 17), Trim(Word(s), 230)), Math.Clamp(72 + Measure(s), 166, 310), "n" + s, s + ". " + m.Detail); }
            default: return (null, Mode == NotchMode.Invisible ? 2 : 104, "", "Notch");
        }
        static double Measure(string s) { var t = Ui.Text(s, 12.5, 600); t.Measure(new(1000, 50)); return t.DesiredSize.Width; } static TextBlock Trim(TextBlock t, double w) { t.MaxWidth = w; return t; }
        static TextBlock Time() { var t = Ui.Text(ControlPanel.Clock(Focus.Left), 13, 600); t.Foreground = Ui.B("#ffd08a"); System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); t.Tag = "time"; return t; }
    }
    void Lay()
    {
        if (disposed || !shown) return; var (v, width, key, say) = Cap(); bool on = State.Open, dual = Split, busy = first?.Rank is >= Rank.Transfer; slim = Slim; double floats = slim ? 0 : Mode == NotchMode.Island || Mode == NotchMode.Adaptive && !on && (dual || busy) ? 1 : 0;
        if (key != capKey) { capKey = key; face.Child = v; if (v != null) { face.BeginAnimation(UIElement.OpacityProperty, null); } } else if (key == "f" && Find(face.Child) is { } time) time.Text = ControlPanel.Clock(Focus.Left);
        AutomationProperties.SetName(cap, say); AutomationProperties.SetItemStatus(cap, on ? "Expanded" : "Collapsed"); if (Media.Now is { } t) { if (track != t.Title + t.Art?.GetHashCode()) { track = t.Title + t.Art?.GetHashCode(); cover.Background = t.Art == null ? Ui.B("#ffffff18") : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }; cover.Child = t.Art == null ? Ui.Icon("song", 30) : null; Replay.Wear(cover); light.Fill = new RadialGradientBrush(new GradientStopCollection { new(Color.FromArgb(37, t.Tone.R, t.Tone.G, t.Tone.B), 0), new(Color.FromArgb(16, t.Tone.R, t.Tone.G, t.Tone.B), .45), new(Color.FromArgb(0, t.Tone.R, t.Tone.G, t.Tone.B), 1) }) { Center = new(.15, .33), GradientOrigin = new(.15, .33), RadiusX = .375, RadiusY = .58 }; } }
        if (on) { card.Width = Wide; Canvas.SetLeft(card, (Window - Wide) / 2); card.InvalidateMeasure(); card.Measure(new(Wide, double.PositiveInfinity)); w.Target = Math.Min(Wide, Screen.Bounds.W / K - 24); double own = Math.Ceiling(card.DesiredSize.Height - slack.Height), even = State.Page == "sing" ? own : Even(own); if (Math.Abs(slack.Height - (even - own)) > .5) slack.Height = even - own; h.Target = Math.Min(even, (at.H) / K - 14); high = open.Target > 0 ? Math.Min(high, h.Target) : h.Target; Aim(); } else if (slim) { w.Target = 56; h.Target = 5; } else { w.Target = width; h.Target = v != null || Mode != NotchMode.Notch && Mode != NotchMode.Invisible ? Sung ? verse.Tall : Pictured ? 64 : tallest : Mode == NotchMode.Invisible ? 2 : 28; }
        if (on && open.Target == 0) opened = T; if (on && !singing) verse.Clear(); if (!on) { if (open.Target > 0) high = Math.Max(high, h.X); low = h.Target; Land(); }
        way = Kind(way, on, open.X > .02, slim, Sung, first?.Rank is >= Rank.Transfer and not Rank.Level, w.Settled && h.Settled);
        if (bumps != Activity.Bumps) { bumps = Activity.Bumps; if (first?.Rank == Rank.Level && !on) Bar_(face.Child)?.Bump(); }
        x.Target = dual ? NotchShape.Shift : 0; second.Target = dual ? 1 : 0; float_.Target = floats; open.Target = on ? 1 : 0; fly.Target = on && Media.Now != null && !Scenes.Private && (Home ? view?.Art != null : State.Page == "music") ? 1 : 0; hue.Target = on && Media.Now != null && !Scenes.Private && (Home || fly.Target == 1) && Store.Now.AlbumColour ? State.Page != "sing" ? 1 : Comfort.Saver ? 0 : .45 : 0;
        bool lands = on && State.Page == "sing" && view?.Bar != null && Store.Now.Playhead; ride.Target = lands ? 1 : 0; if (Comfort.Still || !Store.Now.Playhead || on && (!lands || ride.X == 0 && open.X > .35) || first?.Rank != Rank.Music) ride.Snap(ride.Target);
        if (dual) { var icon = other!.Rank switch { Rank.Focus => "timer", Rank.Music => "song", Rank.Mic => "mic", Rank.Device => "phones", Rank.Level => "sound", _ => "bell" }; if (bubbleKey != icon + other.Id) { bubbleKey = icon + other.Id; bubble.Content = Ui.Icon(icon, 16, other.Rank == Rank.Focus ? Ui.B("#ffd08a") : null); AutomationProperties.SetName(bubble, other.Rank switch { Rank.Focus => "Show the focus timer", Rank.Music => "Show the music", _ => "Show what else is going on" }); } }
        if (Runs && !slim) { Along(); if (Media.Now!.Playing) second_.Start(); else second_.Stop(); } else second_.Stop(); bubble.IsEnabled = dual; cap.IsEnabled = !on; card.IsHitTestVisible = on; card.IsEnabled = on;
        if (passed && !Through || Through && !passed && !moving) Region(moving);
        if (!flying && !moving && painted && w.Settled && h.Settled && x.Settled && float_.Settled &&
            open.Settled && second.Settled && fly.Settled && hue.Settled && turn.Settled && ride.Settled && gulp.Settled) return;
        painted = moving = true; Region(true); Frame.Run(Step);
    }
    static Index? Bar_(DependencyObject? o) => o is Index i ? i : o is System.Windows.Controls.Panel p ? p.Children.OfType<DependencyObject>().Select(Bar_).FirstOrDefault(x => x != null) : null;
    /// <summary>What kind of change the shape is making. Each has a way of moving of its own.</summary>
    public enum Way { Open, Close, Pill, Arrive, Leave, Slim, Song }
    public static Way Kind(Way was, bool on, bool closing, bool slim, bool song, bool news, bool still) => on ? Way.Open : song && !slim ? Way.Song : closing ? Way.Close : slim ? Way.Slim : news ? Way.Arrive : was == Way.Arrive || was == Way.Leave && !still ? Way.Leave : Way.Pill;
    /// <summary>Stiffness and damping, for the width and for the height. News comes in calmly, a sliver never bounces, and only small changes have some play.</summary>
    public static (double w, double zw, double h, double zh) Gait(Way a) => a switch { Way.Open => (25, .89, 21, .92), Way.Close => (30, .96, 27, .96), Way.Song => (24, .92, 22, .94), Way.Arrive => (16, .9, 16, .9), Way.Leave => (21, 1, 21, 1), Way.Slim => (24, 1, 24, 1), _ => (20, .8, 20, .8) };
    /// <summary>It took something in: wider and flatter for a moment. Only the shape does this, never the words.</summary>
    public void Gulp(double push = 62) { if (Comfort.Still || disposed || !shown) return; gulp.V = push; Lay(); }
    static TextBlock? Find(object? o) => o is DockPanel d ? d.Children.OfType<TextBlock>().FirstOrDefault(t => (string?)t.Tag == "time") : null;

    bool Step(double dt, double now)
    {
        if (disposed || !shown) return false; bool still = Comfort.Still; double q = still ? 200 : 1; bool to = open.Target > 0; double Z(double z) => still ? 1 : z; var g = Gait(way); bool m = w.Step(dt, g.w * q, Z(g.zw), .05) | h.Step(dt, g.h * q, Z(g.zh), .05) | gulp.Step(dt, 28, .72, .004) | x.Step(dt, (to ? 26 : 30) * q, Z(to ? .94 : .98), .02) | float_.Step(dt, (to ? 26 : 30) * q, Z(to ? .94 : .98), .002) | open.Step(dt, (to ? 24 : 28) * (still ? 4 : 1), Z(to ? .95 : 1), .002) | second.Step(dt, 13.5 * q, still ? 1 : .8, .002) | fly.Step(dt, 17 * q, still ? 1 : .92, .001) | hue.Step(dt, 6 * q, 1, .003) | turn.Step(dt, 17 * q, 1, .002) | ride.Step(dt, to ? 20 : 26, .9, .002);
        if (flying && aimed) { if (flyAt < 0) flyAt = now; flyT = now - flyAt; if (flyT >= FlyFor) Land(); m = true; }
        Paint(); if (m) return true; if (moving) { moving = false; Region(false); } if (!Open && view != null && open.Settled) { view.Gone?.Invoke(); view = null; built = ""; page.Child = null; beat.Stop(); } return false;
    }
    void Paint()
    {
        double c = Window / 2 + x.X, f = M.Clamp(float_.X), o = M.Clamp(open.X), top = f * M.Mix(4, 8, o), gulped = M.Clamp(gulp.X, -1.2, 1.2), W = Math.Max(2, w.X) * (1 + .025 * gulped), H = Math.Max(2, h.X) * (1 - .04 * gulped), rad = M.Mix(M.Mix(18, Round, o), M.Mix(22, Round, o), f), sh = Mode == NotchMode.Invisible && W < 60 ? 0 : Math.Min(M.Mix(16, 24, o), H / 2); double snap(double v) => moving ? v : Math.Round(v * K) / K; W = snap(W / 2) * 2; H = snap(H); top = snap(top); c = snap(c);
        var pieces = new List<Vector2[]> { NotchShape.Outline(c, top, W, H, sh, rad, 1 - f) }; double b = M.Clamp(second.X, 0, 1.2);
        if (b > .02)
        {
            double bx = Window / 2 + M.Mix(x.X + W / 2 - NotchShape.Bubble / 2, NotchShape.BubbleAt(W), b), d = NotchShape.Bubble * M.Mix(.7, 1, M.Clamp(b)), by = Math.Max(NotchShape.BubbleTop, top) + Mid * (1 - o) + (NotchShape.Bubble - d) / 2; pieces.Add(Shapes.RoundRect((float)(bx - d / 2), (float)by, (float)d, (float)d, (float)d / 2));
            double neck = 18 * M.Clamp(1 - b * 1.25), a = c + W / 2 - 6, e = bx; if (neck > .6 && e > a + 1)
            {
                var drop = new Vector2[34]; for (int i = 0; i <= 16; i++) { double v = i / 16.0, half = neck / 2 + 5 * Math.Pow(2 * v - 1, 2) * neck / 18; drop[i] = new((float)M.Mix(a, e, v), (float)(by + d / 2 - half)); drop[33 - i] = new((float)M.Mix(a, e, v), (float)(by + d / 2 + half)); } pieces.Add(drop);       // drawn out like a drop, thinnest in the middle
            }
            Canvas.SetLeft(bubble, bx - NotchShape.Bubble / 2); Canvas.SetTop(bubble, by); bubble.Opacity = M.Clamp(b * 1.6 - .6);
        }
        bubble.Visibility = b > .02 ? Visibility.Visible : Visibility.Collapsed;
        var g = new StreamGeometry { FillRule = FillRule.Nonzero }; using (var to = g.Open()) foreach (var p in pieces) { to.BeginFigure(new(p[0].X, p[0].Y), true, true); to.PolyLineTo([.. p.Skip(1).Select(v => new Point(v.X, v.Y))], true, false); } g.Freeze(); fill.Data = g; light.Data = wash.Data = edge.Data = g; edge.Opacity = Comfort.HighContrast || fill.Stroke != null ? 0 : M.Clamp((H - 48) / 96); light.Opacity = hue.X * (Home ? .62 : .85); wash.Opacity = State.Page == "sing" ? 0 : plain ? o * M.Clamp(turn.X) : o;      // the lyrics keep the black of the closed notch
        body.SetPaths([.. pieces.Select(p => p.Select(v => v * (float)K).ToArray())]); double l = c - W / 2; body.Shadow(l * K, (top - (1 - f) * 20) * K, W * K, (H + (1 - f) * 20) * K, M.Clamp(o * .9 + f * .35));
        var cut = new RectangleGeometry(new(l - Canvas.GetLeft(card), 0, W, H), Math.Min(rad, H / 2), Math.Min(rad, H / 2)); cut.Freeze(); Canvas.SetTop(card, top); card.Clip = cut; double p0 = Lumen.Grown(H, low, high); bool sing = State.Page == "sing"; card.Opacity = sing ? 1 : Lumen.Ramp(p0, .28, .7); double main = Lumen.Ramp(p0, .38, .86); if (sing && view?.Parts is { } p3) { double low3 = Lumen.Ramp(p0, .45, .85); Stage_(p3[0], Lumen.Ramp(p0, .25, .85), 0); Stage_(p3[1], low3, 0); Stage_(p3[2], low3, 0); } else if (view?.Parts is { } parts) { Stage_(parts[0], 1, -5 * (1 - Lumen.Ramp(p0, .28, .7))); Stage_(parts[1], main, 0); double foot = Lumen.Ramp(p0, .56, .96); Stage_(parts[2], foot, 12 * (1 - foot)); } card.Visibility = o > .01 ? Visibility.Visible : Visibility.Hidden;
        double t = turn.X; page.Opacity = M.Mix(.12, 1, t); grow.ScaleX = grow.ScaleY = Comfort.Still ? 1 : M.Mix(.975, 1, t); slip.X = Comfort.Still ? 0 : toward * 30 * (1 - t); slip.Y = Comfort.Still ? 0 : (toward == 0 ? -6 * (1 - t) : 0) - 8 * (1 - main); if (flying && aimed) { air.Clip = new RectangleGeometry(new(l, top, W, H), Math.Min(rad, H / 2), Math.Min(rad, H / 2)); Fly(); }
        // The line that is sung stays until the open view has its own.
        cap.Width = W; cap.Height = top + Math.Min(H, 34 + Mid * 2); Canvas.SetLeft(cap, l); cap.Visibility = o < .5 ? Visibility.Visible : Visibility.Hidden; face.Width = open.Target > 0 ? Math.Min(W, singing ? Full : 200) : first?.Rank == Rank.Music ? Math.Max(2, Math.Min(W, Full)) : w.Target; face.Height = 32 + Mid * 2; Canvas.SetLeft(face, c - face.Width / 2); Canvas.SetTop(face, top); double seen = M.Clamp((H - 14) / 12); face.Opacity = (sing && o > 0 ? 1 - Lumen.Ramp(p0, .4, .55) : M.Clamp(1 - o * 3.4)) * seen; verse.Height = verse.Tall; Canvas.SetLeft(verse, c - Full / 2 + 41); Canvas.SetTop(verse, top + 16 + Mid - verse.Tall / 2); verse.Opacity = face.Opacity * Lumen.Ramp(W, Full - 78, Full - 8); verse.Visibility = verse.Opacity > .01 ? Visibility.Visible : Visibility.Hidden; run.Wide = Math.Max(1, W - 64); Canvas.SetLeft(run, l + 44); Canvas.SetTop(run, top + H - 7.2); bool rides = Ride(l, top, H); run.Opacity = Runs ? face.Opacity * Lumen.Ramp(W, 120, 190) : rides ? 1 - Lumen.Ramp(ride.X, 0, .3) : 0; Canvas.SetLeft(back, l + 44); Canvas.SetTop(back, top + 7 + Mid); lip.Width = W * .52; Canvas.SetLeft(lip, c - W * .26); Canvas.SetTop(lip, top + H - 2); lip.Opacity = Mode == NotchMode.Invisible ? 0 : 1 - M.Clamp((H - 5) / 8); drop.Y = Comfort.Still ? 0 : o * 5;
        double z = M.Clamp(fly.X, 0, 1.05), ax = l + 20, ay = top + 21, aw = 66; if (Home && view?.Art is { IsLoaded: true, ActualWidth: > 0 } art && art.IsDescendantOf(card)) { var at0 = art.TransformToAncestor(card).Transform(new(0, 0)); (ax, ay, aw) = (Canvas.GetLeft(card) + at0.X, top + at0.Y, art.ActualWidth); } double px = M.Mix(l + 12, ax, z), py = M.Mix(top + 4 + Mid, ay, z), s = M.Mix(24, aw, z) / 66; bool song = first?.Rank == Rank.Music; size.ScaleX = size.ScaleY = s; place.X = px; place.Y = py; cover.CornerRadius = new(M.Mix(6.5, Home ? 18 : 15, z) / Math.Max(s, .1)); cover.Opacity = Home && z > .985 ? 0 : song ? Math.Max(z, (1 - o * 3.4) * seen) : M.Clamp(z * 1.4 - .3); cover.Visibility = cover.Opacity > .01 ? Visibility.Visible : Visibility.Hidden;
    }
    static void Stage_(FrameworkElement e, double seen, double y) { e.Opacity = seen; if (e.RenderTransform is TranslateTransform { IsFrozen: false } t) t.Y = Comfort.Still ? 0 : y; else if (y != 0) e.RenderTransform = new TranslateTransform(0, Comfort.Still ? 0 : y); }
    /// <summary>The part of the window that is there for the pointer. While it moves that is the larger of both ends, at rest exactly the outline.</summary>
    void Region(bool wide)
    {
        nint r; passed = !wide && Through; body.Sliver(passed, Comfort.HighContrast ? "#000000" : Surface, Window / 2 * K, w.X * .52 * K, h.X * K, K);      // the glass is never a mouse target, so there the sliver is seen and not touched
        if (passed) r = Native.CreateRectRgn(0, 0, 0, 0); else if (wide) { double W = Math.Max(w.X, w.Target) + 90, H = Math.Max(h.X, h.Target) + 14; r = Native.CreateRectRgn((int)((Window - W) / 2 * K), 0, (int)((Window + W) / 2 * K), (int)(H * K)); }
        else
        {
            // Floating, it still reaches up to the edge of the screen, where a pointer comes to rest by itself. Windows needs the trace of ink the cap has there.
            nint Of(IEnumerable<Vector2> p) { var a = p.Select(v => new Point32((int)Math.Round(v.X * K), (int)Math.Round(v.Y * K))).ToArray(); return Native.CreatePolygonRgn(a, a.Length, 2); }
            double top = float_.X * (Open ? 8 : 4), sh = Mode == NotchMode.Invisible && w.X < 60 ? 0 : Math.Min(Open ? 24 : 16, h.X / 2); r = w.X < 4 ? Native.CreateRectRgn(0, 0, 0, 0) : Of(NotchShape.Outline(Window / 2 + x.X, top, w.X + 1, h.X + 1, sh, Open ? Round : 18, 1 - float_.X)); if (top > 0 && !Open && w.X >= 4) { var b = Native.CreateRectRgn((int)((Window / 2 + x.X - w.X / 2) * K), 0, (int)((Window / 2 + x.X + w.X / 2) * K), (int)Math.Ceiling((top + 6) * K)); Native.CombineRgn(r, r, b, 2); Native.DeleteObject(b); } if (second.X > .5) { var b = Of(Shapes.RoundRect((float)(Window / 2 + NotchShape.BubbleAt(w.X) - 15), (float)(Math.Max(NotchShape.BubbleTop, top) + (Open ? 0 : Mid)) - .5f, 30, 30, 15)); Native.CombineRgn(r, r, b, 2); Native.DeleteObject(b); }
        }
        Native.SetWindowRgn(Win.Handle(), r, true);       // Windows owns the region from here
    }
    /// <summary>Off a screen that is given over to a full-screen app, and off all of them while the PC is locked.</summary>
    public void Settle()
    {
        dead = Desktop.Fullscreen.Contains(Screen.Handle) || App.Locked; if (dead == !shown && !disposed) { if (slim != Slim) Lay(); return; } shown = !dead; if (dead) { State.Close(); open.Snap(0); fly.Snap(0); second.Snap(0); tune.Stop(); singing = playing = aside = false; view?.Gone?.Invoke(); view = null; page.Child = null; built = ""; pulse.Stop(); beat.Stop(); Win.Hide(); glass.Show(false); return; }
        glass.Show(true); Win.Show(); Win.Place(at); Native.SetWindowPos(Win.Handle(), -1, 0, 0, 0, 0, Native.NoActivate | Native.NoMove | Native.NoSize); w.Snap(88); h.Snap(2); Heard();
    }
    /// <summary>The pointer rests on the edge where an invisible notch would be.</summary>
    public bool Waits(Point32 p) => (Through || Shows && Leans && Store.Now.NotchHover) && Panel.Active == null && Lip(p) || shown && !Open && Mode == NotchMode.Invisible && Math.Abs(p.X - (Screen.Bounds.L + Screen.Bounds.R) / 2) < Strip / 2 * K && p.Y >= Screen.Bounds.T && p.Y <= Screen.Bounds.T + 1;
    public void Peek() { State.Show(Front, T, 2.5); Point(true); Build(); Lay(); pulse.Start(); }
    public Rect32 Area => new((int)(at.L + (Window / 2 - w.Target / 2) * K), at.T, (int)(at.L + (Window / 2 + w.Target / 2) * K), (int)(at.T + h.Target * K));
}

/// <summary>One page: what is on it, what to bring up to date in place, and what makes it a different page.</summary>
record PageView(UIElement View, Action? Tick = null, Func<string>? Key = null, Action? Gone = null, Func<bool>? Holds = null, FrameworkElement? Art = null, FrameworkElement? First = null,
    // Hero: the part a card of Home turns into. Cards: those cards, by the page each opens. Parts: heading, middle and foot, which appear one after another.
    FrameworkElement? Hero = null, Dictionary<string, FrameworkElement>? Cards = null, FrameworkElement[]? Parts = null,
    // Bar: the track of the song, which the mark of the closed notch travels to.
    Slider? Bar = null);

/// <summary>Breakwater's sign for a position: an amber line that ends in an ivory mark.</summary>
sealed class Index : Canvas
{
    const double High = 6.4; readonly Border rest = new() { Background = Ui.B("#ffffff24") }, done = new() { Background = Ui.B("#ffd08a") }, mark = new() { Width = 2.4, Height = High, CornerRadius = new(.8), Background = Ui.B("#fff4dc") }; double part;
    public Index(double wide, double Thin = 1.6) { Height = High; foreach (var b in new[] { rest, done }) { b.Height = Thin; b.CornerRadius = new(Thin / 2); } foreach (var (e, y) in new[] { (rest, (High - Thin) / 2), (done, (High - Thin) / 2), (mark, 0) }) { SetTop(e, y); Children.Add(e); } Wide = wide; VerticalAlignment = VerticalAlignment.Center; }
    public double Wide { set { if (Width == value) return; Width = rest.Width = value; Lay(); } }
    public void Show(double v) { part = M.Clamp(v); Lay(); } public double Part => part;
    /// <summary>Without the mark, which is somewhere else.</summary>
    public bool Bare { set => mark.Opacity = value ? 0 : 1; }
    /// <summary>It has come to its end: it presses against that end once and brightens.</summary>
    public void Bump()
    {
        if (Comfort.Still) return; RenderTransformOrigin = new(part > .5 ? 1 : 0, .5); var s = new ScaleTransform(); RenderTransform = s; var a = new DoubleAnimationUsingKeyFrames(); a.KeyFrames.Add(new EasingDoubleKeyFrame(.94, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(70)), new QuadraticEase { EasingMode = EasingMode.EaseOut })); a.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(250)), new QuadraticEase { EasingMode = EasingMode.EaseOut })); s.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        mark.BeginAnimation(OpacityProperty, new DoubleAnimation(.35, 1, TimeSpan.FromMilliseconds(250)));
    }
    void Lay() { done.Width = Width * part; SetLeft(mark, (Width - 2.4) * part); }
}
