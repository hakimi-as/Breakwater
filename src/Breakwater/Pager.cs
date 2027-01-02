using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace Breakwater;

/// <summary>
/// The pages of the notch in one row at its top edge: dots that become icons under the pointer or the keyboard, and the amber line under the one that is open.
/// It stands at the top because pages differ in height: there it stays under the pointer while one goes through them.
/// </summary>
sealed class Pager : Grid
{
    public const double Cell = 42, Tall = 28;
    readonly StackPanel row = new() { Orientation = Orientation.Horizontal }; readonly Border mark = new() { CornerRadius = new(1.5), Background = Ui.B(Token.Amber), IsHitTestVisible = false }; readonly List<(UIElement dot, UIElement icon)> faces = [];
    readonly Action<string> go; string key = ""; int at = -1; bool awake;
    public Pager(Action<string> go, Action<int> turn)
    {
        this.go = go; Height = Tall; HorizontalAlignment = HorizontalAlignment.Center; Background = Brushes.Transparent; var under = new Canvas { IsHitTestVisible = false, Children = { mark } }; Children.Add(row); Children.Add(under);
        KeyboardNavigation.SetDirectionalNavigation(row, KeyboardNavigationMode.Cycle); KeyboardNavigation.SetTabNavigation(row, KeyboardNavigationMode.Once); AutomationProperties.SetName(this, Lang.S("Pages"));
        MouseEnter += (_, _) => Wake(); MouseLeave += (_, _) => Wake(); IsKeyboardFocusWithinChanged += (_, _) => Wake(); MouseWheel += (_, e) => { e.Handled = true; foreach (Button b in row.Children) if (b.ToolTip is ToolTip { IsOpen: true } t) t.IsOpen = false; turn(-Math.Sign(e.Delta)); };
    }
    /// <summary>Someone goes along the row with the keyboard. A click leaves the focus there too, which is not the same.</summary>
    public bool Keyed => IsKeyboardFocusWithin && InputManager.Current.MostRecentInputDevice is KeyboardDevice;
    static double X(int i, double wide) => i * Cell + (Cell - wide) / 2;
    /// <summary>Brings the row up to date. The line travels from the page before to this one.</summary>
    public void Show(string[] stops, string on)
    {
        var now = string.Join(",", stops) + Lang.Malay; int to = Array.IndexOf(stops, on); bool fresh = now != key; if (!fresh && to == at) return; bool had = IsKeyboardFocusWithin;
        if (fresh)
        {
            key = now; row.Children.Clear(); faces.Clear(); Width = stops.Length * Cell;
            foreach (var id in stops)
            {
                var dot = new Border { Width = 4, Height = 4, CornerRadius = new(2), Background = Ui.B("#ffffff66"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; var icon = Ui.Icon(Pages.Sign(id), 16); icon.HorizontalAlignment = HorizontalAlignment.Center; icon.VerticalAlignment = VerticalAlignment.Center; icon.Margin = new(0, 0, 0, 2);
                var b = Ui.Button(new Grid { Children = { dot, icon } }, Pages.Title(id), () => go(id), null, 9, new(0)); b.Width = Cell; b.Height = Tall; b.Tag = id; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; b.ToolTip = new ToolTip { Content = Lang.S(Pages.Title(id)) }; Ui.SetHover(b, Ui.B("#ffffff12")); row.Children.Add(b); faces.Add((dot, icon));
            }
        }
        bool jump = fresh || at < 0; at = to; for (int i = 0; i < stops.Length; i++) { var b = (Button)row.Children[i]; AutomationProperties.SetItemStatus(b, i == at ? "Selected" : ""); if (had && i == at) b.Focus(); } Dress(jump);
    }
    void Wake() { bool on = IsMouseOver || Keyed; if (on == awake) return; awake = on; Dress(false); }
    void Dress(bool jump)
    {
        int ms = jump || Comfort.Still ? 0 : 190; static void To(UIElement e, DependencyProperty p, double v, int ms) { if (ms == 0) { e.BeginAnimation(p, null); e.SetValue(p, v); } else e.BeginAnimation(p, new DoubleAnimation(v, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase() }); }
        for (int i = 0; i < faces.Count; i++) { To(faces[i].dot, OpacityProperty, awake || i == at ? 0 : 1, ms * 2 / 3); To(faces[i].icon, OpacityProperty, !awake ? 0 : i == at ? 1 : .62, ms * 2 / 3); }
        mark.Height = awake ? 2 : 3; if (double.IsNaN(Canvas.GetLeft(mark))) { Canvas.SetLeft(mark, 0); Canvas.SetTop(mark, 0); mark.Width = 14; } double wide = awake ? 16 : 14; To(mark, OpacityProperty, at < 0 ? 0 : 1, ms); To(mark, WidthProperty, wide, ms); To(mark, Canvas.TopProperty, awake ? Tall - 3 : (Tall - 3) / 2, ms); if (at >= 0) To(mark, Canvas.LeftProperty, X(at, wide), ms);
    }
}

static partial class Pages
{
    /// <summary>The row at the top of the notch: Home, the pages that were picked, and everything else.</summary>
    public static string[] Stops => ["home", .. Store.Now.NotchPages, "more"];
    public static string Sign(string id) => id switch { "home" => "home", "more" => "grid", _ => Icon(id) };
    public static string Title(string id) => id == "more" ? "All tools" : Name(id);
    /// <summary>The place in the row a page belongs to, for pages that are not in it themselves.</summary>
    public static string Stop(string id, string[] stops)
    {
        string near = id switch { "boards" or "widgets" or "organize" => "home", "calendar" or "planner" => "today", "clips" or "drop" => "bin", "bin" => "clips", "audio" or "turntable" => "device", _ => "more" }; return stops.Contains(id) ? id : stops.Contains(near) ? near : "more";
    }
    /// <summary>The next page that way, or none at an end unless the row goes round.</summary>
    public static string? Turn(string id, string[] stops, int by, bool round) { int i = Array.IndexOf(stops, Stop(id, stops)) + by; return round ? stops[(i % stops.Length + stops.Length) % stops.Length] : i >= 0 && i < stops.Length ? stops[i] : null; }
    /// <summary>Which way one goes from a page to another: 1 to the right, -1 to the left, 0 when both have the same place.</summary>
    public static int Side(string from, string to, string[] stops) => Math.Sign(Array.IndexOf(stops, Stop(to, stops)) - Array.IndexOf(stops, Stop(from, stops)));
    /// <summary>Lyrics, news and drops are moments of their own and have no row.</summary>
    public static bool Rowed(string id) => id is not ("sing" or "land" or "alert" or "hud" or "summary");
}

/// <summary>Caps Lock and the language of the keyboard. Both are looked up by the clock that watches the screen edges; no key is ever listened to.</summary>
sealed class Typing
{
    (bool caps, int tongue, nint app)? was;
    /// <summary>What has changed since the last look. Another app in front may have another language of its own, which is no news.</summary>
    public (bool? Caps, int? Tongue) See(bool caps, int tongue, nint app)
    {
        var w = was; if (tongue == 0) tongue = w?.tongue ?? 0; was = (caps, tongue, app); return w is not { } x ? (null, null) : (x.caps != caps ? caps : null, x.app == app && x.tongue != tongue && x.tongue != 0 ? tongue : null);
    }
    public static string? Called(int tongue) { try { var c = System.Globalization.CultureInfo.GetCultureInfo(tongue); return c.DisplayName.Length > 20 && c.Parent.Name != "" ? c.Parent.DisplayName : c.DisplayName; } catch (ArgumentException) { return null; } }
    public void Look()
    {
        if (!Store.Now.NotchKeys || App.Locked) { was = null; return; } var h = Native.GetForegroundWindow(); uint thread = h == 0 ? 0 : Native.GetWindowThreadProcessId(h, out _);
        var (caps, tongue) = See((Native.GetKeyState(0x14) & 1) != 0, thread == 0 ? 0 : (int)(Native.GetKeyboardLayout(thread) & 0xffff), h); if (tongue is { } t && Called(t) is { } name) Activity.Typed("key", name); if (caps is { } on) Activity.Typed("caps", Lang.S(on ? "Caps Lock on" : "Caps Lock off"));
    }
}
