using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Ellipse = System.Windows.Shapes.Ellipse;
using Windows.UI.Composition;
namespace Breakwater;

/// <summary>
/// Now Playing. At rest it is part of the dock, drawn in the same frame as the icons. Pull it out and it becomes its own piece of glass;
/// flick it back, or drop it on the dock, and it returns. There is only ever one.
/// </summary>
sealed class Player : Sheet
{
    readonly DockBar dock; readonly SpriteVisual docked = Compose.C.CreateSpriteVisual(), record = Compose.C.CreateSpriteVisual(), gloss = Compose.C.CreateSpriteVisual(); readonly Grid pad = new() { Background = Brushes.Transparent, Cursor = Cursors.SizeAll }; readonly Button[] keys; double wide, tall; bool floating, homing; Spring fade = new(0); string drawn = ""; Point grab; bool held, moved; Point32 from; double vy; long last; int lastY;
    readonly Border cover = Ui.Cover(null, 68, 14); readonly TextBlock title = Ui.Text("", 16, 600), artist = Ui.Text("", 13, 400, .82), time = Ui.Text("", 10, 400, .8), length = Ui.Text("", 10, 400, .8); readonly Button prev, play, next; readonly Slider seek; bool seeking; readonly Grid face; readonly System.Windows.Threading.DispatcherTimer tick = new(System.Windows.Threading.DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(250) };
    public Player(DockBar d) : base("Now playing", d.Scale, 25, false, new(18, 16, 18, 12))
    {
        dock = d; Origin = new(.5f, 1); Rise = 0; dock.Top.Children.InsertAtTop(docked); docked.Opacity = 0; docked.Children.InsertAtTop(record); docked.Children.InsertAtTop(gloss); Button B(string icon, string name, Action go, double size) => Ui.Button(Ui.Icon(icon, size), name, go, null, 14, new(0));
        keys = [B("prev", "Previous track", () => _ = Media.Previous(), 18), B("play", "Play", () => _ = Media.Toggle(), 18), B("next", "Next track", () => _ = Media.Next(), 18)]; foreach (var k in keys) { k.HorizontalAlignment = HorizontalAlignment.Right; k.VerticalAlignment = VerticalAlignment.Center; k.Width = k.Height = Key; k.Cursor = Cursors.Arrow; Ui.SetRound(k, new(Key / 2)); Ui.SetHover(k, Ui.B("#ffffff30")); Swell(k); pad.Children.Add(k); } dock.Keys.Children.Add(pad); pad.Visibility = Visibility.Collapsed; AutomationProperties.SetName(pad, "Now playing");
        pad.MouseLeftButtonDown += (_, e) => { Hold(pad, e); }; pad.MouseMove += (_, _) => Drag(pad); pad.MouseLeftButtonUp += (_, e) => { bool click = held && !moved; Let(pad); if (click) Pull(false); e.Handled = true; }; pad.MouseWheel += (_, e) => { if (Media.Now is { } t && dock.Tiles.FirstOrDefault(x => x.Pin.AppId?.Equals(t.AppId, StringComparison.OrdinalIgnoreCase) == true || x.Pin.Exe != null && Path.GetFileName(x.Pin.Exe).Equals(t.AppId, StringComparison.OrdinalIgnoreCase)) is { } tile) dock.Nudge(tile, Math.Sign(e.Delta)); e.Handled = true; };
        prev = B("prev", "Previous track", () => _ = Media.Previous(), 24); play = B("play", "Play", () => _ = Media.Toggle(), 24); next = B("next", "Next track", () => _ = Media.Next(), 24); foreach (var k in new[] { prev, play, next }) { k.Width = 40; k.Height = 33; }
        var back = Ui.Button(Ui.Icon("dock", 14), "Return to the dock", Home, "#ffffff1f", 13, new(0)); back.Width = back.Height = 26; back.VerticalAlignment = VerticalAlignment.Top; seek = Ui.Slider("Position in the song", 0, v => { seeking = true; time.Text = ControlPanel.Clock(TimeSpan.FromSeconds(v)); }); seek.PreviewMouseLeftButtonUp += (_, _) => Commit(); seek.KeyUp += (_, _) => Commit(); void Commit() { if (!seeking) return; seeking = false; _ = Media.Seek(TimeSpan.FromSeconds(seek.Value)); }
        var text = Ui.Column(2, title, artist); text.VerticalAlignment = VerticalAlignment.Center; text.Margin = new(14, 0, 10, 0); DockPanel.SetDock(cover, Dock.Left); DockPanel.SetDock(back, Dock.Right); var head = new DockPanel { Children = { cover, back, text } }; var foot = Ui.Row(24, prev, play, next); foot.HorizontalAlignment = HorizontalAlignment.Center; var mid = Ui.Column(0, seek, Ui.Sides(time, length)); mid.Margin = new(0, 9, 0, 0); foot.Margin = new(0, 3, 0, 0); face = new() { Background = Brushes.Transparent, Cursor = Cursors.SizeAll, Children = { Ui.Column(0, head, mid, foot) } };
        face.MouseLeftButtonDown += (_, e) => Hold(face, e); face.MouseMove += (_, _) => Drag(face); face.MouseLeftButtonUp += (_, _) => Let(face); dock.Moved += Follow; tick.Tick += (_, _) => Time(); Frame.Run(Fade);
    }
    public override void Dispose() { dock.Moved -= Follow; tick.Stop(); base.Dispose(); }
    bool Here => Store.Now.MiniPlayer && Media.Now != null;
    public bool Floating => floating;
    bool Hidden_ => Desktop.Taken(dock.Screen.Handle);
    public void Settle() => Update();
    public void Update()
    {
        dock.Sings = Here && !floating; double room = dock.Free - 40; wide = Math.Clamp(room, 0, 248); if (wide < 80) wide = 0; bool stay = Here && !floating && wide > 0; dock.Extra = stay ? wide + 7 : 0; tall = dock.BedNow.height - 12; fade.Target = stay ? 1 : 0; pad.Visibility = stay ? Visibility.Visible : Visibility.Collapsed;
        if (floating && (!Here || Hidden_)) { if (Open) Dismiss(); if (!Here) floating = homing = false; } else if (floating && !Open) Reveal();
        if (Media.Shown is { } t)
        {
            bool tiny = wide < 214; for (int i = 0; i < 3; i++) { keys[i].Margin = new(0, 0, tiny ? 8 : 8 + (2 - i) * Key, 0); keys[i].Visibility = tiny && i != 1 ? Visibility.Collapsed : Visibility.Visible; } keys[0].IsEnabled = prev.IsEnabled = t.CanPrevious; keys[1].IsEnabled = play.IsEnabled = t.CanToggle; keys[2].IsEnabled = next.IsEnabled = t.CanNext; foreach (var k in new[] { keys[1], play }) AutomationProperties.SetName(k, t.Playing ? "Pause" : "Play"); if (shows != t.Playing) { shows = t.Playing; play.Content = Ui.Icon(t.Playing ? "pause" : "play", 24); keys[1].Content = Ui.Icon(t.Playing ? "pause" : "play", 18); Swell(keys[1]); }
            title.Text = t.Title; artist.Text = t.Artist; cover.Background = t.Art == null ? Ui.B("#ffffff18") : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }; cover.Child = t.Art == null ? Ui.Icon("music", 30) : null; seek.IsEnabled = t.CanSeek; Time(); if (stay) Draw(t, tiny);
        }
        Turn();
        dock.Wake(); Frame.Run(Fade);
    }
    /// <summary>The docked buttons are live, so what lights up under the pointer and the icon in it are one thing.</summary>
    const double Key = 28; bool? shows;
    static void Swell(Button b)
    {
        var icon = (FrameworkElement)b.Content; var size = new ScaleTransform(1, 1); icon.RenderTransform = size; icon.RenderTransformOrigin = new(.5, .5); if (b.Tag != null) return; b.Tag = b;
        void To(double v, int ms) { var s = (ScaleTransform)((FrameworkElement)b.Content).RenderTransform; var a = new System.Windows.Media.Animation.DoubleAnimation(v, TimeSpan.FromMilliseconds(Comfort.Still ? 0 : ms)) { EasingFunction = new System.Windows.Media.Animation.CubicEase() }; s.BeginAnimation(ScaleTransform.ScaleXProperty, a); s.BeginAnimation(ScaleTransform.ScaleYProperty, a); }
        b.MouseEnter += (_, _) => To(1.14, 120); b.MouseLeave += (_, _) => To(1, 180);
    }
    /// <summary>Light on the record. It stands still while the record turns under it.</summary>
    static Brush Gloss => new LinearGradientBrush(new GradientStopCollection { new(Finish.Css("#ffffff00"), .28), new(Finish.Css("#ffffff12"), .4), new(Finish.Css("#ffffff12"), .54), new(Finish.Css("#ffffff00"), .66) }, new Point(0, 0), new Point(1, 1));
    /// <summary>The cover, cut round: it turns while the song plays.</summary>
    static FrameworkElement Record(Track t, double size, bool gloss)
    {
        Ellipse E(double d, Brush b) => new() { Width = d, Height = d, Fill = b, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; var g = new Grid { Width = size, Height = size, Children = { E(size, Ui.B("#000000d9")), E(size - 3.2, t.Art == null ? new LinearGradientBrush(t.Lit, t.Tone, 60) : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }) } };
        if (t.Art == null) { var note = Ui.Icon("song", size * .4); note.HorizontalAlignment = HorizontalAlignment.Center; note.VerticalAlignment = VerticalAlignment.Center; note.Margin = new(0, 0, 0, size * .42); note.LayoutTransform = new ScaleTransform(.7, .7); g.Children.Add(note); }
        var hub = E(size * .2, Ui.B("#0b0c10")); hub.Stroke = Ui.B("#ffffff2e"); hub.StrokeThickness = 1; g.Children.Add(hub); g.Children.Add(E(2.4, Ui.B("#bbc2ce"))); if (gloss) g.Children.Add(E(size - 3.2, Gloss)); return g;
    }
    bool turning; void Turn()
    {
        bool on = Media.Now?.Playing == true && fade.Target > 0 && !Comfort.Still && !Comfort.Saver && !dock.Tucked && !Hidden_; if (on == turning) return; turning = on; if (!on) { record.StopAnimation("RotationAngleInDegrees"); return; }
        var a = Compose.C.CreateScalarKeyFrameAnimation(); var even = Compose.C.CreateLinearEasingFunction(); a.InsertExpressionKeyFrame(0, "this.StartingValue", even); a.InsertExpressionKeyFrame(1, "this.StartingValue + 360", even); a.Duration = TimeSpan.FromSeconds(8); a.IterationBehavior = AnimationIterationBehavior.Forever; record.StartAnimation("RotationAngleInDegrees", a);
    }
    void Draw(Track t, bool tiny)
    {
        var key = $"{t.Title}|{t.Artist}|{t.Art?.GetHashCode()}|{wide}|{tall}|{tiny}"; if (key == drawn) return; drawn = key;
        var bmp = Ui.Render(Face(t, wide, tall, tiny, true), K, wide, tall); docked.Brush = Compose.Brush(bmp); docked.Size = new(bmp.PixelWidth, bmp.PixelHeight); double d = tall - 10; bmp = Ui.Render(Record(t, d, false), K, d, d); record.Brush = Compose.Brush(bmp); record.Size = new(bmp.PixelWidth, bmp.PixelHeight); record.CenterPoint = new(record.Size / 2, 0); record.Offset = new((float)Math.Round(5 * K), (float)Math.Round(5 * K), 0); bmp = Ui.Render(new Ellipse { Fill = Gloss, Margin = new(1.6) }, K, d, d); gloss.Brush = Compose.Brush(bmp); (gloss.Size, gloss.Offset) = (record.Size, record.Offset);
    }
    /// <summary>The docked player's picture. bare: without the record, which turns on its own.</summary>
    public static Grid Face(Track t, double wide, double tall, bool tiny, bool bare = false)
    {
        Color A(Color c, double a) => Color.FromArgb((byte)(255 * a), c.R, c.G, c.B);
        var side = new Border { Width = (tiny ? 1 : 3) * Key + 3 }; DockPanel.SetDock(side, Dock.Right); FrameworkElement art = bare ? new Border { Width = tall - 10 } : Record(t, tall - 10, true); DockPanel.SetDock(art, Dock.Left); var row = new DockPanel { Margin = new(5), Children = { art, side } }; if (!tiny) { var text = Ui.Column(0, Ui.Text(t.Title, 12.5, 600), Ui.Text(t.Artist, 11, 400, .85)); text.VerticalAlignment = VerticalAlignment.Center; text.Margin = new(9, 0, 6, 0); row.Children.Add(text); }
        return new Grid { Width = wide, Height = tall, Children = { new Border { CornerRadius = new(15), Background = Ui.B("#08090f70") }, new Border { CornerRadius = new(15), Background = Ui.B("#10162429") }, new Border { CornerRadius = new(15), Opacity = .76, Background = new RadialGradientBrush(t.Tone, A(t.Tone, 0)) { Center = new(.12, .93), GradientOrigin = new(.12, .93), RadiusX = .73, RadiusY = 1.2 } }, new Border { CornerRadius = new(15), Opacity = .76, Background = new LinearGradientBrush(A(t.Lit, 0), A(t.Lit, .33), new Point(.4, 0), new Point(1, 1)) }, new Border { CornerRadius = new(15), BorderBrush = new LinearGradientBrush(Finish.Css("#ffffff24"), Finish.Css("#ffffff0f"), 90), BorderThickness = new(1) }, row } };
    }
    void Follow() { Turn(); var b = dock.BedNow; double x = b.left + b.width - wide - 7, y = b.top + 6; docked.Offset = new((float)Math.Round(x * K), (float)Math.Round(y * K), 0); Canvas.SetLeft(pad, x); Canvas.SetTop(pad, y); pad.Width = wide; pad.Height = Math.Max(0, tall); pad.Opacity = docked.Opacity * dock.Top.Opacity; }
    bool Fade(double dt, double now) { bool m = fade.Step(dt, Comfort.Still ? 200 : fade.Target > 0 ? 12 : 30); docked.Opacity = (float)M.Clamp((fade.X - .39) / .61); pad.Opacity = docked.Opacity * dock.Top.Opacity; return m; }
    void Time() { if (!Open || seeking || Media.Now is not { } t) return; double all = (t.Length - t.Start).TotalSeconds; seek.Maximum = Math.Max(1, all); seek.SmallChange = 5; seek.LargeChange = 15; seek.Show((t.Here - t.Start).TotalSeconds); time.Text = all > 0 ? ControlPanel.Clock(t.Here) : ""; length.Text = all > 0 ? ControlPanel.Clock(t.Length) : ""; }
    Rect DockedAt { get { var b = dock.BedNow; return new(dock.Bounds.L + (b.left + b.width - (wide + 7) * (dock.Extra > 0 ? 1 : 0) - (dock.Extra > 0 ? 0 : wide + 7)) * K, dock.Bounds.T + (b.top + 6) * K, wide * K, tall * K); } }

    void Hold(UIElement e, MouseButtonEventArgs a) { if (homing) return; held = true; moved = false; Native.GetCursorPos(out from); grab = new(from.X - Target.L, from.Y - Target.T); e.CaptureMouse(); a.Handled = true; }
    void Drag(UIElement e)
    {
        if (!held) return; Native.GetCursorPos(out var p); if (!moved) { if (Math.Abs(p.X - from.X) + Math.Abs(p.Y - from.Y) < 6 * K) return; moved = true; lastY = p.Y; last = Environment.TickCount64; vy = 0; if (!floating) { grab = new(149 * K, 54 * K); Pull(true); } }
        long now = Environment.TickCount64; if (now > last) { vy = M.Mix(vy, (p.Y - lastY) * 1000.0 / (now - last), .5); lastY = p.Y; last = now; } var s = dock.Screen.Bounds; Carry(M.Clamp(p.X - grab.X, s.L + 5, s.R - 315 * K - 5), M.Clamp(p.Y - grab.Y, s.T + 34 * K, s.B - 191 * K));
    }
    void Let(UIElement e) { if (!held) return; held = false; e.ReleaseMouseCapture(); if (moved && floating) { double land = lastY + (Environment.TickCount64 - last < 90 ? vy * .16 : 0), edge = dock.Bounds.T + (dock.BedNow.top - 22) * K; if (land > edge) Home(); } moved = false; }
    /// <summary>Off the dock. following: it is under the pointer already.</summary>
    void Pull(bool following)
    {
        var a = DockedAt; floating = true; homing = false; Fill(face, 315); if (!Visible) { Shown.Snap(.7); Place(a.X, a.Y, a.Width, a.Height, true); } var s = dock.Screen.Bounds; Native.GetCursorPos(out var p); double x = following ? p.X - grab.X : a.X - 36 * K, y = following ? p.Y - grab.Y : a.Y - 210 * K + a.Height;
        Reveal(); Place(Math.Round(M.Clamp(x, s.L + 5, s.R - 320 * K)), Math.Round(y), Math.Round(315 * K), Math.Round(185 * K)); tick.Start(); Update(); fade.Snap(0); docked.Opacity = 0;
    }
    void Home() { if (!floating || homing) return; homing = true; dock.Extra = wide + 7; var b = dock.BedNow; double full = b.width - (dock.Extra0) + wide + 7, right = (dock.Bounds.W / K + full) / 2; Place(dock.Bounds.L + (right - wide - 7) * K, dock.Bounds.T + (b.top + 6) * K, wide * K, tall * K); }
    protected override bool Extra(double dt, double now)
    {
        if (!homing) return false; if (Travel > 3 * K) return true; homing = floating = false; tick.Stop(); Dismiss(); Update(); return true;
    }
}
