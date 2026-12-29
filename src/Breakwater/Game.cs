using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Breakwater;

/// <summary>A quiet display for a game: only the screen it is on. Nothing touches the game itself, and only what Windows measures is shown.</summary>
static class Game
{
    public static bool On => screen != 0; static nint screen, window; static DateTime since; static readonly List<Meters.Sample> seen = []; static readonly DispatcherTimer beat = new(DispatcherPriority.Input) { Interval = TimeSpan.FromSeconds(1) }; public static event Action? Changed;
    public record Report(TimeSpan Time, double? Cpu, double? Memory, double? Gpu, int Queued, Meters.Sample[] Samples); public static Report? Last { get; private set; } public static int Queued { get; private set; } static bool byHand;
    static Game() => beat.Tick += (_, _) => { Meters.Look(); if (window != 0 && !Native.IsWindow(window)) End(); };
    public static bool Here(nint s) => On && s == screen; public static IReadOnlyList<Meters.Sample> Samples => seen;
    /// <summary>A game that started this by itself has the screen only while it fills it, so Alt+Tab brings the dock back. Started by hand, it stays until ended.</summary>
    public static bool Holds(nint s) => Here(s) && byHand;
    static void Hear() { if (Meters.Now is not { } m || seen.LastOrDefault() == m) return; seen.Add(m); if (seen.Count > 7200) seen.RemoveAt(0); Changed?.Invoke(); }
    /// <summary>game: its window, so that the end of it, by whatever way, ends this too.</summary>
    public static void Start(nint on, nint game = 0, bool hand = true) { if (On) return; (screen, window, since, Queued, byHand) = (on, game, DateTime.Now, 0, hand); seen.Clear(); if (App.Current != null) { Meters.Changed += Hear; beat.Start(); _ = Scenes.Tell("Gaming"); } Log.Write("game: started"); Settle(); }
    public static void Queue() => Queued++;
    public static void End()
    {
        if (!On) return; screen = window = 0; beat.Stop(); Meters.Changed -= Hear; double? Mean(Func<Meters.Sample, double?> f) => seen.Select(f).OfType<double>().ToArray() is { Length: > 0 } a ? a.Average() : null; Last = new(DateTime.Now - since, Mean(s => s.Cpu), Mean(s => s.Memory), Mean(s => s.Gpu), Queued, [.. seen]); if (App.Current != null) _ = Scenes.Tell(Scenes.Current); Log.Write("game: ended"); Settle(); App.Shell?.NotchHere().Go("summary");
    }
    static void Settle() { App.Shell?.Tuck(); Widgets.Quiet(); Changed?.Invoke(); }
    /// <summary>A listed app filled a screen. Ended by hand, it does not start again until the app has left.</summary>
    static nint refused; public static void Watch() { var w = Desktop.Windows.FirstOrDefault(x => x.Hwnd == Desktop.LastApp); if (On || Store.Now.GameApps.Length == 0 || w?.Exe == null || !Desktop.Fullscreen.Contains(w.Monitor) || refused == w.Hwnd) return; if (Store.Now.GameApps.Contains(Path.GetFileNameWithoutExtension(w.Exe), StringComparer.OrdinalIgnoreCase)) { refused = w.Hwnd; Start(w.Monitor, w.Hwnd, false); } }
}

/// <summary>A calm full-screen clock. The key, click or touch that ends it goes no further.</summary>
sealed class Standby : Window
{
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfoW(uint a, uint b, System.Text.StringBuilder s, uint f); [StructLayout(LayoutKind.Sequential)] struct Input_ { public int Size; public uint Time; } [DllImport("user32")] static extern bool GetLastInputInfo(ref Input_ i);
    static Standby? one; static nint before; static readonly DispatcherTimer idle = new(DispatcherPriority.Input) { Interval = TimeSpan.FromSeconds(10) }; static bool rested = true; public static bool On => one != null;
    public static void Watch() { idle.Tick += (_, _) => { var i = new Input_ { Size = 8 }; if (!GetLastInputInfo(ref i)) return; double m = (uint)(Environment.TickCount - (int)i.Time) / 60000.0; if (m < .5) rested = true; if (rested && Due(m, Store.Now.StandbyAfter, Eligible)) { rested = false; Show(Native.Screens()[0]); } }; void Set() { if (Store.Now.StandbyAfter > 0) idle.Start(); else idle.Stop(); } Store.Changed += Set; Set(); }
    static bool Eligible => one == null && !App.Locked && !Scenes.Private && !Game.On && Desktop.Fullscreen.Count == 0 && Media.Now?.Playing != true && Audio.Talkers.Length == 0;
    public static bool Due(double minutes, int after, bool eligible) => after > 0 && eligible && minutes >= after;
    public static void Show(Screen32 s) { if (one != null || App.Locked) return; before = Desktop.LastApp; App.Shell?.NotchOn(s)?.Shut(false); Panel.CloseActive(false); one = new(s); one.Show(); one.Place(s.Bounds); Native.SetWindowPos(one.Handle(), -1, 0, 0, 0, 0, Native.NoMove | Native.NoSize); Native.SetForegroundWindow(one.Handle()); one.Activate(); one.Focus(); Bridge.Event("standby.started"); }
    public static void Wake() { if (one is not { } o) return; one = null; o.Close(); if (before != 0 && Native.IsWindow(before) && !Native.IsIconic(before)) Native.SetForegroundWindow(before); }
    readonly DispatcherTimer beat = new(DispatcherPriority.Input) { Interval = TimeSpan.FromSeconds(1) }; readonly TextBlock clock, date, sky, next; readonly StackPanel song = new() { Orientation = Orientation.Horizontal }; bool pressed; string shown = "?";
    Standby(Screen32 s)
    {
        Title = "Breakwater Standby"; System.Windows.Automation.AutomationProperties.SetName(this, "Standby. Press any key to wake"); WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; FontFamily = Ui.Font; Foreground = Brushes.White; Cursor = Cursors.None; Background = Paper(); double k = Math.Min(1, s.Bounds.W / s.Scale / 1440);
        TextBlock Mid(double size, int weight = 500) { var t = Ui.Data("", size, weight); t.HorizontalAlignment = HorizontalAlignment.Center; return t; } clock = Mid(213 * k, 550); clock.Foreground = new LinearGradientBrush(Colors.White, Finish.Css("#ffebd0c2"), 90); System.Windows.Documents.Typography.SetNumeralAlignment(clock, FontNumeralAlignment.Tabular); clock.LineHeight = 205 * k; clock.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; clock.TextTrimming = TextTrimming.None; date = Mid(17); sky = Mid(17); next = Mid(14, 450); var play = new Border { Background = Ui.B("#0e111f6b"), BorderBrush = Ui.B("#ffffff3c"), BorderThickness = new(1), CornerRadius = new(25), Padding = new(19, 12, 19, 12), HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, s.Bounds.H / s.Scale * .1, 0, 0), Child = song }; var wake = Mid(12, 400); wake.Text = Lang.S("Press any key to wake"); wake.Opacity = .6; wake.VerticalAlignment = VerticalAlignment.Bottom; wake.Margin = new(0, 0, 0, 34);
        var all = Ui.Column(16, date, clock, sky, play, next); all.VerticalAlignment = VerticalAlignment.Center; Content = new Grid { Background = new LinearGradientBrush(new GradientStopCollection { new(Finish.Css("#040512b0"), 0), new(Finish.Css("#08102466"), .57), new(Finish.Css("#0b0b19d0"), 1) }, 90), Children = { all, wake } }; if (!Comfort.Still) { all.Opacity = 0; Loaded += (_, _) => all.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(1, TimeSpan.FromMilliseconds(650))); }
        // The press belongs to Standby and so does its release; only then does it leave.
        PreviewMouseDown += (_, e) => { e.Handled = true; pressed = true; CaptureMouse(); }; PreviewMouseUp += (_, e) => { e.Handled = true; if (pressed) { ReleaseMouseCapture(); Leave(); } }; PreviewKeyDown += (_, e) => { e.Handled = true; pressed = true; }; PreviewKeyUp += (_, e) => { e.Handled = true; if (pressed) Leave(); }; Deactivated += (_, _) => { if (one == this) Wake(); }; beat.Tick += (_, _) => Fill(); Closed += (_, _) => { beat.Stop(); if (one == this) one = null; }; beat.Start(); Fill();
    }
    void Leave() => Dispatcher.BeginInvoke(Wake, DispatcherPriority.Background);
    void Fill()
    {
        var n = DateTime.Now; clock.Text = n.ToString("t").Replace(" AM", "").Replace(" PM", ""); date.Text = n.ToString("dddd, d MMMM", Lang.Culture); sky.Text = Weather.Now is { } w && Store.Now.City is { } c ? $"{Weather.Degrees(w.Degrees)}   ·   {c.Name.Split(',')[0]}" : ""; sky.Visibility = sky.Text == "" ? Visibility.Collapsed : Visibility.Visible; bool hush = Scenes.Private; var e = hush ? null : Planner.Next(DateTimeOffset.Now) ?? Planner.On(DateTime.Today.AddDays(1)).FirstOrDefault(); next.Text = string.Join("   ·   ", new[] { e == null ? null : $"{(e.Start.ToLocalTime().Date > DateTime.Today ? Lang.S("Tomorrow") + " " : "")}{e.When} {e.Title}", Battery.Percent is { } b ? $"{b}%" : null }.OfType<string>()); var t = hush ? null : Media.Now;
        var key = $"{t?.Title}{t?.Playing}{t?.Art?.GetHashCode()}"; if (key == shown) return; shown = key; song.Children.Clear(); ((Border)song.Parent).Visibility = t == null ? Visibility.Hidden : Visibility.Visible; if (t == null) return; song.Children.Add(Ui.Cover(t.Art, 43, 10)); var words = Ui.Column(1, Ui.Data(t.Title, 14, 650), Ui.Data(t.Artist, 12, 400, .75)); words.Margin = new(18, 0, 18, 0); words.VerticalAlignment = VerticalAlignment.Center; words.MaxWidth = 320; song.Children.Add(words); song.Children.Add(Notch.Waves(t));
    }
    /// <summary>Windows' own wallpaper behind it, so that no window shows through.</summary>
    static Brush Paper() { try { var p = new System.Text.StringBuilder(260); if (SystemParametersInfoW(0x73, 260, p, 0) && File.Exists(p.ToString())) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 1920; b.UriSource = new(p.ToString()); b.EndInit(); b.Freeze(); return new ImageBrush(b) { Stretch = Stretch.UniformToFill }; } } catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or COMException) { Log.Error("standby", e); } return new LinearGradientBrush(Finish.Css("#141a3a"), Finish.Css("#07070d"), 90); }
}
