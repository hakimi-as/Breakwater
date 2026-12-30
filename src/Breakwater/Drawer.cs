using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Windows.Devices.Radios;
using Panel_ = System.Windows.Controls.Panel;
namespace Breakwater;

/// <summary>What a status in the bar opens: Wi-Fi, Bluetooth, sound and battery on one piece of glass, so that nobody has to go to Windows for them. From Control Center it takes that panel's place, and Escape goes back.</summary>
sealed class Drawer : Panel
{
    const string Amber = "#ffcb78", Second = "#caced3", Third = "#b8bec4", Bad = "#ff9c95"; const double Wide = 360;
    public static Drawer For(Screen32 s) => Get(s, x => new Drawer(x));
    public string Page { get; private set; } = "wifi"; int tab; string? open, sure, failed, why, joining, code; bool turned; TaskCompletionSource<bool>? same; string seen = ""; ScrollViewer? view; Action? tune;
    PasswordBox pass = new(); TextBox plain = new(), ssid = new(); bool auto = true, bare; string? asking; Border? form;
    readonly DispatcherTimer again = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(20) }, ear = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(50) }; Border[] cells = []; bool hearing, warned, testing; long until;
    readonly Live volume = new(() => Audio.Output, (t, v) => Audio.SetVolume(false, t, v), App.Notice), mic = new(() => Audio.Mic, (t, v) => Audio.SetVolume(true, t, v), App.Notice), light = new(() => Brightness.Now, Brightness.Set, App.Notice);
    protected override bool Instant => Behind != null;
    Drawer(Screen32 s) : base("System controls", s, 408, 24, new(24, 20, 24, 20))
    {
        Origin = new(.72f, 0); Wlan.Changed += Refresh; Blue.Changed += Refresh; Radios.Changed += Refresh; Audio.Changed += Refresh; Brightness.Changed += Refresh; Battery.Changed += Power;
        again.Tick += (_, _) => { if (Page == "wifi" && asking == null) Wlan.Look(); if (Page == "bt") Blue.Charges(); if (Page == "battery") Refresh(); }; ear.Tick += async (_, _) => { if (hearing) return; hearing = true; try { Hear(await Audio.Hearing(tab == 3)); if (testing && Environment.TickCount64 > until) { Hush(); Again(); } } finally { hearing = false; } };
        Win.PreviewKeyDown += (_, e) => { if (Keyboard.FocusedElement is TextBox or PasswordBox || e.Key is not (Key.Down or Key.Up)) return; e.Handled = true; (Keyboard.FocusedElement as UIElement)?.MoveFocus(new(e.Key == Key.Down ? FocusNavigationDirection.Next : FocusNavigationDirection.Previous)); };
    }
    public override void Dispose() { Wlan.Changed -= Refresh; Blue.Changed -= Refresh; Radios.Changed -= Refresh; Audio.Changed -= Refresh; Brightness.Changed -= Refresh; Battery.Changed -= Power; again.Stop(); ear.Stop(); base.Dispose(); }
    void Power(string _) => Refresh();

    /// <summary>toggle: from the bar, where the same button also closes it.</summary>
    public void Show(string page, int to = 0, Panel? behind = null, bool toggle = false)
    {
        bool left = JustLeft; if (toggle && page == Page && to == tab && (Active == this || left)) { CloseActive(); return; }
        turned = Active == this || behind != null; (Page, tab) = (page, to); Clean(); Launch(behind: behind); Wake_();
    }
    /// <summary>Opens on one device or network, for Search.</summary>
    public void Point(string page, string key, bool connect)
    {
        Show(page); if (!connect) { open = key; Rebuild(); return; }
        if (page == "wifi" && Wlan.Networks.FirstOrDefault(n => n.Name == key) is { } n) Pick(n); else if (page == "bt" && Blue.All.FirstOrDefault(d => d.Key == key) is { } d) _ = Call(d, true);
    }
    void Wake_() { ear.Stop(); again.Stop(); if (Page == "wifi") Wlan.Look(); if (Page is "bt" or "sound") { Blue.Watch(); Blue.Charges(); } else Blue.Rest(); if (Page != "bt") Blue.Quit(); if (Page is "wifi" or "bt" or "battery") again.Start(); if (Page == "sound" && tab is 1 or 3) ear.Start(); }
    void Hush() { if (testing) { testing = false; _ = Audio.Listen(false); } }
    /// <summary>Half a minute of listening, for the level only.</summary>
    async Task Test() { if (testing) { Hush(); Again(); return; } int asked = tab; failed = why = null; int r = await Audio.Listen(true, tab == 3); if (Active != this || Page != "sound" || tab != asked) { _ = Audio.Listen(false); return; } if (r == 0) (testing, until) = (true, Environment.TickCount64 + 30_000); else (failed, why) = ("test", r == unchecked((int)0x80070005) ? "Windows keeps the microphone from apps." : "The microphone did not answer. Another app may hold it."); Again(); }
    protected override void Closed() { again.Stop(); ear.Stop(); same?.TrySetResult(false); if (joining == null) Blue.Rest(); else Blue.Quit(); Clean(); }
    void Clean() { Hush(); open = sure = failed = why = null; Unask(); warned = false; }
    void Unask() { asking = null; pass.Clear(); plain.Clear(); ssid.Clear(); pass = new(); plain = new(); ssid = new(); bare = false; form = null; }
    protected override bool Escape() { if (asking != null || open != null) { Clean(); Rebuild(); return true; } return false; }
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));

    /// <summary>Only what is written down here makes the page be laid out anew. A slider that moves does not.</summary>
    string Sign() => Page switch
    {
        "wifi" => $"{Radios.Wifi}{(Wlan.Now == null ? "" : Wlan.Reach())}{Wlan.Denied}{Wlan.Missing}{Wlan.Looking}{string.Join("|", Wlan.Networks.Select(n => (n.Name, n.Bars, n.On, n.Saved)))}",
        "bt" => $"{Radios.Bluetooth}{Blue.Seeking}{string.Join("|", Blue.All.Concat(Blue.Near).Select(d => (d.Key, d.Name, d.Connected, d.Paired, Blue.ChargeOf(d))))}{Audio.Output.Target}",
        "sound" => Audio.Previous?.Id + (tab == 3 ? $"{Audio.Mic.Muted}{Audio.Output.Muted}{Activity.MicApp}{string.Join("|", Audio.Endpoints.Where(e => e.Calls).Select(e => e.Id))}" : "") + (tab == 2 ? string.Join("|", Apps().Select(a => a.Key)) + Audio.Output.Target : $"{string.Join("|", Audio.Endpoints.Where(e => e.Active).Select(e => (e.Id, e.Default)))}{string.Join("|", Blue.All.Select(d => (d.Key, d.Connected)))}{Audio.Output.Ok}{Audio.Mic.Ok}"),
        _ => $"{Battery.Percent}{Battery.Charging}{PowerMode.Plan}{PowerMode.Now}{PowerMode.Overruled}{Brightness.Now.Ok}{Brightness.Now.Target}"
    };
    void Refresh()
    {
        if (Active != this) return; if (Sign() == seen) { tune?.Invoke(); return; } if (asking != null && joining == null || Mouse.LeftButton == MouseButtonState.Pressed && Win.IsMouseOver) return;      // never under a hand that types or presses
        Again();
    }
    /// <summary>The same page anew, with the eye and the keyboard where they were.</summary>
    void Again()
    {
        string? name = Win.IsKeyboardFocusWithin && Keyboard.FocusedElement is DependencyObject o ? AutomationProperties.GetName(o) : null; double at = view?.VerticalOffset ?? 0; Rebuild(); view?.ScrollToVerticalOffset(at);
        if (name is { Length: > 0 }) Win.Dispatcher.BeginInvoke(() => { if (Active == this && Named(Win, name) is { } e) e.Focus(); }, DispatcherPriority.Loaded);
    }

    // ------------------------------------------------------------ the frame every page stands in
    protected override UIElement Build()
    {
        seen = Sign(); tune = null; cells = []; foreach (var e in new Control[] { pass, plain, ssid }) (e.Parent as Panel_)?.Children.Remove(e);
        var (title, now, body, foot, side) = Page switch { "wifi" => Wifi(), "bt" => Bt(), "sound" => Sound(), _ => Charge() };
        var name = Ui.Text(title, 22, 600); AutomationProperties.SetHeadingLevel(name, AutomationHeadingLevel.Level1); var left = Ui.Row(6, name); if (Behind != null) { var back = Tiles.Round("chev", "Back", () => Back(), 32, null, 18); back.Margin = new(-8, 0, 0, 0); left.Children.Insert(0, back); name.Margin = new(4, 0, 0, 0); } var head = Ui.Sides(left, side ?? new Border()); head.Height = 48; head.VerticalAlignment = VerticalAlignment.Center;
        view = Scroll(body); view.Margin = new(-8, 0, -12, 0); view.Padding = new(0, 0, 7, 0); var under = new Border { BorderBrush = Ui.B("#ffffff24"), BorderThickness = new(0, 1, 0, 0), Child = foot };
        var g = new Grid { Height = 440, RowDefinitions = { new() { Height = new(48) }, new() { Height = new(Page == "sound" ? 68 : 56) }, new(), new() { Height = new(44) } } }; int r = 0; foreach (var e in new FrameworkElement[] { head, now, view, under }) { Grid.SetRow(e, r++); g.Children.Add(e); }
        if (turned && !Comfort.Still) { turned = false; var move = new TranslateTransform(18, 0); g.RenderTransform = move; var ease = new CubicEase { EasingMode = EasingMode.EaseOut }; move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(190)) { EasingFunction = ease }); g.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190))); }
        turned = false; return g;
    }
    static TextBlock Words(string s, double size, string ink, int weight = 400, bool data = false) { var t = data ? Ui.Data(s, size, weight) : Ui.Text(s, size, weight); t.Foreground = Ui.B(ink); return t; }
    static string Shy(string name) => Scenes.Private ? Lang.S("Hidden") : name;
    /// <summary>A line of the list: sign, name, a word about it, and at the end what else can be done.</summary>
    FrameworkElement Line(FrameworkElement sign, string name, string note, Action go, bool on = false, bool busy = false, bool bad = false, FrameworkElement? end = null, Action? menu = null, bool alone = false, double room = 44)
    {
        sign.HorizontalAlignment = HorizontalAlignment.Center; var holder = new Border { Width = 32, Child = sign, Margin = new(0, 0, 8, 0) }; System.Windows.Documents.TextElement.SetForeground(holder, Ui.B(on ? Amber : Second));
        var text = Ui.Column(1, Words(name, 14, "#f6f5f0", 600, true)); if (note != "") text.Children.Add(Words(note, 12, bad ? Bad : Second)); if (busy) text.Children.Add(Going()); text.VerticalAlignment = VerticalAlignment.Center;
        var b = Ui.Button(new DockPanel { Children = { holder, text } }, name + (note == "" ? "" : ", " + Lang.S(note)), go, null, 10, new(8, 0, end == null ? 8 : room, 0)); b.Height = 48; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; Ui.SetHover(b, Ui.B("#ffffff12")); AutomationProperties.SetItemStatus(b, busy ? "Busy" : on ? "On" : "");
        if (menu != null) b.MouseRightButtonUp += (_, e) => { e.Handled = true; menu(); }; var g = new Grid { Children = { b } }; if (on && !alone) g.Children.Add(new Border { Width = 2.4, Height = 20, CornerRadius = new(1.2), Background = Ui.B(Amber), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false });
        if (end != null) { end.HorizontalAlignment = HorizontalAlignment.Right; end.VerticalAlignment = VerticalAlignment.Center; end.Margin = new(0, 0, 6, 0); g.Children.Add(end); } return g;
    }
    static Button More(string name, Action go) => Tiles.Round("dots", $"{name}, {Lang.S("more")}", go, 32, null, 16);
    /// <summary>The amber line that runs to and fro while Windows is busy.</summary>
    static FrameworkElement Going()
    {
        var bit = new Border { Width = 10, Height = 1.6, CornerRadius = new(.8), Background = Ui.B(Amber), HorizontalAlignment = HorizontalAlignment.Left }; if (!Comfort.Still && !Comfort.Saver) { var move = new TranslateTransform(); bit.RenderTransform = move; move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, 22, TimeSpan.FromMilliseconds(840)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }); }
        return new Grid { Width = 32, Height = 1.6, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 2, 0, 0), Children = { new Border { Background = Ui.B("#ffffff29"), CornerRadius = new(.8) }, bit } };
    }
    static TextBlock Head(string s) { var t = Words(s, 12, Third, 600); t.Margin = new(8, 10, 0, 4); return t; }
    static Button Key_(string text, Action go, string? back = "#ffffff14", string ink = "#f6f5f0") { var b = Ui.Button(Words(text, 13, ink, 600), text, go, back, 10, new(14, 0, 14, 0)); b.Height = 34; b.HorizontalContentAlignment = HorizontalAlignment.Center; return b; }
    static WrapPanel Keys(params Button?[] all) { var w = new WrapPanel { Margin = new(48, 2, 0, 8) }; foreach (var b in all) if (b != null) { b.Margin = new(0, 4, 8, 4); w.Children.Add(b); } return w; }
    /// <summary>One thing to say and one thing to do about it.</summary>
    static FrameworkElement Empty(string say, string? act = null, Action? go = null) { var t = Words(say, 14, Second); t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center; t.MaxWidth = 280; var c = Ui.Column(14, t); c.Margin = new(0, 84, 0, 0); c.HorizontalAlignment = HorizontalAlignment.Center; if (act != null) { var b = Key_(act, go!); b.Margin = new(0, 14, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Center; c.Children.Add(b); } return c; }
    FrameworkElement Foot(FrameworkElement left, string page) { var b = Ui.Button(Words("Advanced in Windows ↗", 12, Third), "Advanced in Windows", () => { CloseActive(false); Catalog.OpenSettings(page); }, null, 8, new(8, 5, 8, 5)); b.Margin = new(0, 0, -8, 0); var d = Ui.Sides(left, b); d.Margin = new(0, 6, 0, 0); return d; }
    Button Sure(string id, string ask, string really, Action go) => Key_(sure == id ? really : ask, () => { if (sure == id) { sure = null; go(); } else { sure = id; Again(); } }, "#ffffff14", Bad);
    FrameworkElement Flip(RadioKind k, RadioView v) { var s = Ui.Switch(k == RadioKind.WiFi ? "Wi-Fi" : "Bluetooth", v.On, on => { _ = Turn(k, on); }); s.LayoutTransform = new ScaleTransform(1.29, 1.29); s.IsEnabled = v.Ok; return s; }
    async Task Turn(RadioKind k, bool on)
    {
        if (k == RadioKind.Bluetooth && !on && !warned && await Radios.ConnectedInput() is > 0 and var n) { warned = true; App.Notice($"{(n == 1 ? "A Bluetooth keyboard, mouse or pen is" : n + " Bluetooth input devices are")} connected and would stop working. Press again to turn Bluetooth off."); Again(); return; }
        warned = false; if (await Radios.Set(k, on) is { } no) { App.Notice(no); if (Active == this) Again(); } else if (on && k == RadioKind.WiFi) Wlan.Look();
    }

    // ------------------------------------------------------------ Wi-Fi
    static FrameworkElement Bars(int n) { var s = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; for (int i = 0; i < 4; i++) { var b = new Border { Width = 3, Height = 5 + 3.5 * i, CornerRadius = new(1.2), Margin = new(i == 0 ? 0 : 2, 0, 0, 0), VerticalAlignment = VerticalAlignment.Bottom, Opacity = i < n ? 1 : .28 }; b.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding { Path = new(System.Windows.Documents.TextElement.ForegroundProperty), RelativeSource = new(System.Windows.Data.RelativeSourceMode.Self) }); s.Children.Add(b); } return s; }
    (string, FrameworkElement, UIElement, FrameworkElement, FrameworkElement?) Wifi()
    {
        var r = Radios.Wifi; var now = Wlan.Now; var list = new StackPanel(); FrameworkElement state = new Border();
        var look = Tiles.Round("restart", "Look for networks", Wlan.Look, 32, null, 16); look.IsEnabled = r.On && !Wlan.Looking; var side = Ui.Row(12, look, Flip(RadioKind.WiFi, r));
        if (Wlan.Missing && !r.Ok) list.Children.Add(Empty("No Wi-Fi adapter detected.", "Check again", Wlan.Look)); else if (!r.On) list.Children.Add(Empty("Wi-Fi is off.", "Turn on", () => _ = Turn(RadioKind.WiFi, true)));
        else if (Wlan.Denied) list.Children.Add(Empty("Windows needs location permission to show nearby networks.", "Review permission ↗", () => { CloseActive(false); Catalog.OpenSettings("privacy-location"); }));
        else
        {
            string reach = now == null ? "" : Wlan.Reach(); state = now == null ? Line(Ui.Icon("wifi", 22), Lang.S(joining != null ? "Connecting…" : "Not connected"), "", () => { }) : Line(Bars(now.Bars), Shy(now.Name), reach == "Connected" ? now.Secure ? "Connected · Secured" : "Connected · Open" : reach, () => Open(now.Name), true, end: Ui.Icon(open == now.Name ? "up" : "down", 14), alone: true); state.Margin = new(-8, 0, -8, 0);
            if (now != null && open == now.Name) { var to = now; string? ip = Wlan.Address(); list.Children.Add(Keys(reach.Contains("sign-in") ? Key_("Open sign-in page ↗", () => { CloseActive(false); _ = Catalog.Launch("http://www.msftconnecttest.com/redirect"); }, Amber, "#111518") : null, Key_("Disconnect", async () => { open = null; if (!await Wlan.Disconnect()) App.Notice("Windows doesn’t allow this control here."); }), ip == null ? null : Key_("Copy IP address", () => { try { Clipboard.SetText(ip); App.Notice("IP address copied"); } catch (System.Runtime.InteropServices.COMException) { App.Notice("The clipboard is busy."); } }), Sure("forget", "Forget network", "Really forget it?", async () => { open = null; if (!await Wlan.Forget(to)) App.Notice("Windows doesn’t allow this control here."); }))); }
            void Some(string head, IEnumerable<Network> some) { var a = some.ToArray(); if (a.Length == 0) return; list.Children.Add(Head(head)); foreach (var n in a) Net(list, n); }
            Some("Saved", Wlan.Networks.Where(n => !n.On && n.Saved)); Some("Other networks", Wlan.Networks.Where(n => !n.On && !n.Saved)); if (Wlan.Networks.Length == 0) list.Children.Add(Empty(Wlan.Looking ? "Looking for networks…" : "No networks nearby.", Wlan.Looking ? null : "Scan again", Wlan.Look));
            else { list.Children.Add(Line(Ui.Icon("plus", 18), Lang.S("Hidden network"), asking == "" ? "" : "Join by its name", () => Ask(""))); if (asking == "") list.Children.Add(Form(new("", 0, 7, 4, true, false, false, ""))); }
        }
        return ("Wi-Fi", state, list, Foot(Words(!r.On ? "" : Wlan.Looking ? "Looking for networks…" : Wlan.Networks.Length == 0 ? "" : "Up to date", 12, Third), "network-wifi"), side);
    }
    void Net(StackPanel list, Network n)
    {
        bool busy = joining == n.Name, bad = failed == n.Name; string note = busy ? "Connecting…" : bad && asking != n.Name ? why! : n.Work ? "Work or school sign-in" : (n.Saved, n.Secure) switch { (true, true) => "Saved · Secured", (true, _) => "Saved · Open", (_, true) => "Secured", _ => "Open" };
        list.Children.Add(Line(Bars(n.Bars), Shy(n.Name), note, () => Pick(n), busy: busy, bad: bad && asking != n.Name, end: n.Saved ? More(Shy(n.Name), () => Open(n.Name)) : n.Secure ? Ui.Icon("lock", 14) : null, menu: n.Saved ? () => Open(n.Name) : null));
        if (asking == n.Name) list.Children.Add(Form(n)); else if (open == n.Name) list.Children.Add(n.Work ? Keys(Key_("Continue in Windows ↗", () => { CloseActive(false); Catalog.OpenSettings("network-wifi"); })) : Keys(Key_("Connect", () => Pick(n)), Key_("New password", () => Ask(n.Name)), Sure("forget", "Forget network", "Really forget it?", async () => { open = null; if (!await Wlan.Forget(n)) App.Notice("Windows doesn’t allow this control here."); })));
    }
    void Open(string id) { bool was = open == id; Clean(); if (!was) open = id; Again(); }
    void Pick(Network n)
    {
        if (joining != null) { App.Notice("Another connection is in progress."); return; }
        if (n.Work && !n.Saved) { Open(n.Name); return; } if (!n.Saved) { if (asking == n.Name) Clean(); else { Ask(n.Name); return; } Again(); return; } _ = Go(n, () => Wlan.Connect(n));
    }
    void Ask(string name) { Clean(); asking = name; auto = name == "" || Wlan.Networks.FirstOrDefault(n => n.Name == name)?.Secure == true; Rebuild_(); }
    void Rebuild_() { double at = view?.VerticalOffset ?? 0; Rebuild(); view?.ScrollToVerticalOffset(at); Win.Dispatcher.BeginInvoke(() => { form?.BringIntoView(); if (asking == "" && ssid.Text == "") ssid.Focus(); else if (pass.IsVisible) { pass.Focus(); pass.SelectAll(); } else if (plain.IsVisible) { plain.Focus(); plain.SelectAll(); } }, DispatcherPriority.Loaded); }
    /// <summary>The password is typed in the row of its own network. Nothing keeps it here once Windows has it.</summary>
    Border Form(Network n)
    {
        var c = new StackPanel { Margin = new(48, 2, 8, 10) }; bool busy = joining == n.Name && n.Name != "" || joining != null && n.Name == "";
        Border Field(params UIElement[] e) { var g = new Grid { Margin = new(10, 0, 4, 0) }; foreach (var x in e) g.Children.Add(x); return new() { Height = 40, CornerRadius = new(10), Background = Ui.B("#0d1013"), BorderBrush = Ui.B(failed == n.Name ? Bad : "#ffcb7899"), BorderThickness = new(1.6), Child = g, Margin = new(0, 0, 0, 8) }; }
        static void Dress(Control p, string name) { p.FontSize = 14; p.Background = Brushes.Transparent; p.Foreground = Brushes.White; p.BorderThickness = new(0); p.VerticalContentAlignment = VerticalAlignment.Center; p.Margin = new(0, 0, 36, 0); AutomationProperties.SetName(p, Lang.S(name)); }
        var join = Key_(busy ? "Connecting…" : n.Secure ? "Join" : "Connect", () => _ = Send(), Amber, "#111518"); Network With() => n.Name == "" ? n with { Name = ssid.Text.Trim(), Secure = Word() != "" } : n; string Word() => bare ? plain.Text : pass.Password; void Able() => join.IsEnabled = !busy && With().Name != "" && Wlan.Fits(With(), Word());
        void Enter(object _, KeyEventArgs e) { if (e.Key == Key.Enter && join.IsEnabled) { e.Handled = true; _ = Send(); } }
        async Task Send() { var to = With(); var word = Word(); bool keep = auto, hidden = n.Name == ""; await Go(to, () => Wlan.Join(to, word, keep, hidden), n.Name); }
        if (n.Name == "") { Dress(ssid, "Network name"); var hint = Words("Network name", 14, Third); hint.IsHitTestVisible = false; hint.Margin = new(3, 0, 0, 0); void Hint() => hint.Visibility = ssid.Text == "" ? Visibility.Visible : Visibility.Hidden; Hint(); ssid.TextChanged += (_, _) => { Hint(); Able(); }; ssid.MaxLength = 32; c.Children.Add(Field(hint, ssid)); }
        if (n.Secure)
        {
            Dress(pass, "Password"); Dress(plain, "Password"); pass.CaretBrush = Brushes.White; pass.MaxLength = plain.MaxLength = 64; var hint = Words("Password", 14, Third); hint.IsHitTestVisible = false; hint.Margin = new(3, 0, 0, 0);
            Button eye = null!; eye = Tiles.Round("eye", "Show the password", () => { bare = !bare; if (bare) plain.Text = pass.Password; else { pass.Password = plain.Text; plain.Clear(); } See(); ((Control)(bare ? plain : pass)).Focus(); if (bare) plain.CaretIndex = plain.Text.Length; }, 32, null, 17); eye.HorizontalAlignment = HorizontalAlignment.Right;
            void See() { pass.Visibility = bare ? Visibility.Hidden : Visibility.Visible; plain.Visibility = bare ? Visibility.Visible : Visibility.Hidden; hint.Visibility = Word() == "" ? Visibility.Visible : Visibility.Hidden; eye.Foreground = Ui.B(bare ? Amber : Second); Able(); } pass.PasswordChanged += (_, _) => See(); plain.TextChanged += (_, _) => See(); pass.KeyDown += Enter; plain.KeyDown += Enter; pass.IsEnabled = plain.IsEnabled = !busy; See(); c.Children.Add(Field(hint, pass, plain, eye));
        }
        else { var t = Words("This network is open. Other people nearby may be able to see unprotected traffic.", 12, Second); t.TextWrapping = TextWrapping.Wrap; t.Margin = new(0, 0, 0, 8); c.Children.Add(t); }
        if (failed == n.Name && why != null) { var t = Words(why, 12, Bad); t.TextWrapping = TextWrapping.Wrap; t.Margin = new(0, 0, 0, 8); AutomationProperties.SetLiveSetting(t, AutomationLiveSetting.Assertive); c.Children.Add(t); }
        c.Children.Add(Ui.Sides(Words("Connect automatically", 13, Second), Ui.Switch("Connect automatically", auto, v => auto = v), new(0, 0, 2, 10))); if (busy) { var line = Going(); line.Margin = new(0, 0, 0, 8); c.Children.Add(line); }
        var stop = Key_("Cancel", () => { Clean(); Again(); }); stop.IsEnabled = !busy; var keys = Ui.Row(8, stop, join); keys.HorizontalAlignment = HorizontalAlignment.Right; c.Children.Add(keys); Able(); bool first = form == null; form = new() { Child = c };
        if (first && !Comfort.Still) { c.Measure(new(Wide, 999)); form.BeginAnimation(FrameworkElement.HeightProperty, new DoubleAnimation(0, c.DesiredSize.Height, TimeSpan.FromMilliseconds(240)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop }); form.ClipToBounds = true; c.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { BeginTime = TimeSpan.FromMilliseconds(70), FillBehavior = FillBehavior.Stop }); } return form;
    }
    async Task Go(Network n, Func<Task<Reply>> start, string? field = null)
    {
        if (joining != null) return; joining = n.Name; failed = why = null; Again(); var r = await start(); joining = null; bool here = Active == this && Page == "wifi"; string who = Shy(n.Name);
        if (r == Reply.Done) { if (here) { Clean(); Again(); } else App.Notice($"{Lang.S("Connected to")} {who}"); return; }
        string said = r switch { Reply.Password => "That password didn’t work. Try again.", Reply.Gone => "This network is no longer in range.", Reply.Refused => "Windows doesn’t allow this control here.", _ => field != null && n.Secure ? "Couldn’t connect. Check the password and try again." : "Couldn’t connect. Try again." };
        if (!here) { App.Notice($"{who}: {Lang.S(said)}"); return; } if (r == Reply.Password && field == null) { Ask(n.Name); } (failed, why) = (field ?? n.Name, said); if (asking != null) Rebuild_(); else Again();
    }

    // ------------------------------------------------------------ Bluetooth
    static bool Heard(BlueDevice d) => Audio.Endpoints.Any(e => e.Render && e.Default && e.Active && e.Container.ToString() == d.Key);
    (string, FrameworkElement, UIElement, FrameworkElement, FrameworkElement?) Bt()
    {
        var r = Radios.Bluetooth; var list = new StackPanel(); FrameworkElement state = new Border(); var side = Flip(RadioKind.Bluetooth, r); FrameworkElement left = new Border();
        if (!r.Ok && !r.On) list.Children.Add(Empty(r.Detail == "Not available" ? "No Bluetooth adapter detected." : r.Detail, "Check again", () => _ = Radios.Refresh())); else if (!r.On) list.Children.Add(Empty("Bluetooth is off.", "Turn on", () => _ = Turn(RadioKind.Bluetooth, true)));
        else
        {
            int n = Blue.All.Count(d => d.Connected); var main = Blue.All.FirstOrDefault(Heard); state = main != null ? Line(Ui.Icon(main.Icon, 22), Shy(main.Name), "Connected for audio" + (Blue.ChargeOf(main) is { } p ? $" · {p}%" : ""), () => Open(main.Key), true, alone: true) : Line(Ui.Icon("bt", 22), Lang.S(n == 0 ? "Nothing connected" : n == 1 ? "1 device connected" : $"{n} devices connected"), "", () => { }, n > 0, alone: true); state.Margin = new(-8, 0, -8, 0);
            if (Blue.Seeking || Blue.Near.Length > 0 || seekDone) { list.Children.Add(Head("Nearby")); foreach (var d in Blue.Near) Dev(list, d); if (Blue.Near.Length == 0) { var t = Words(Blue.Seeking ? "Looking for nearby devices…" : "No devices found. Make sure your device is ready to pair.", 13, Second); t.TextWrapping = TextWrapping.Wrap; t.Margin = new(8, 4, 8, 8); list.Children.Add(t); if (Blue.Seeking) { var g = Going(); g.Margin = new(8, 0, 0, 10); list.Children.Add(g); } } }
            if (Blue.All.Length > 0) list.Children.Add(Head("My devices")); foreach (var d in Blue.All) Dev(list, d); var add = Ui.Button(Ui.Row(7, Ui.Icon(Blue.Seeking ? "stop" : "plus", 13), Words(Blue.Seeking ? "Stop looking" : seekDone ? "Search again" : "Add a device", 13, "#f6f5f0", 600)), Blue.Seeking ? "Stop looking" : "Add a device", Seek, null, 8, new(8, 5, 8, 5)); add.Margin = new(-8, 0, 0, 0); left = add; add.HorizontalAlignment = HorizontalAlignment.Left;
        }
        return ("Bluetooth", state, list, Foot(left, "bluetooth"), side);
    }
    bool seekDone; public void Seek() { if (Blue.Seeking) { Blue.Quit(); return; } seekDone = true; open = null; Blue.Seek(); view?.ScrollToTop(); }
    void Dev(StackPanel list, BlueDevice d)
    {
        bool busy = joining == d.Key, bad = failed == d.Key, use = Heard(d); string name = Shy(d.Name); string note = busy ? code != null ? "Type this code on the device." : d.Paired ? "Connecting…" : "Pairing…" : bad ? why! : use ? "In use" : d.Connected ? "Connected" : !d.Paired ? "Ready to pair" : d.Sound ? "Not connected" : "Connects by itself when it is on";
        FrameworkElement end = More(name, () => Open(d.Key)); if (Blue.ChargeOf(d) is { } p) end = Ui.Row(2, Words($"{p}%", 12, Second), end); if (!d.Paired) end = Ui.Icon("plus", 14);
        list.Children.Add(Line(Ui.Icon(d.Icon, 18), name, note, () => { if (!d.Paired) _ = Meet(d); else if (d.Sound && !use) _ = Call(d, true); else Open(d.Key); }, use, busy, bad, d.Paired ? end : end, d.Paired ? () => Open(d.Key) : null));
        if (busy && code != null) { var t = Words(code, 32, "#f6f5f0", 500, true); System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); t.Margin = new(48, 2, 0, 4); list.Children.Add(t); if (same != null) { list.Children.Add(Wrapped("Does this code match the one on your device?")); list.Children.Add(Keys(Key_("Cancel", () => same?.TrySetResult(false)), Key_("Pair", () => same?.TrySetResult(true), Amber, "#111518"))); } }
        else if (open == d.Key && d.Paired) list.Children.Add(Keys(d.Sound && d.Connected ? Key_("Disconnect", () => _ = Call(d, false)) : null, d.Sound && !use ? Key_(d.Connected ? "Use for sound" : "Connect", () => _ = Call(d, true)) : null, Sure("remove", "Remove device", "Really remove it?", async () => { open = null; if (!await Blue.Remove(d)) App.Notice("Windows did not remove the device."); })));
    }
    static TextBlock Wrapped(string s) { var t = Words(s, 12, Second); t.TextWrapping = TextWrapping.Wrap; t.Margin = new(48, 0, 8, 2); return t; }
    /// <summary>Connects and sends the sound there, or lets go. In use is only said once Windows says so.</summary>
    async Task Call(BlueDevice d, bool on)
    {
        if (joining != null) { App.Notice("Another connection is in progress."); return; } joining = d.Key; failed = why = open = null; if (Active == this) Again();
        bool Active_() => Audio.Endpoints.Any(e => e.Render && e.Active && e.Container.ToString() == d.Key); var r = on == Active_() ? Reply.Done : await Blue.Connect(d, on);
        if (r == Reply.Done && on && Audio.Endpoints.FirstOrDefault(e => e.Render && e.Active && e.Container.ToString() == d.Key) is { Default: false } to && !await Audio.Use(to)) r = Reply.Refused;
        joining = null; if (r != Reply.Done) (failed, why) = (d.Key, r == Reply.Refused ? "Windows doesn’t allow this control here." : "Device unavailable. Wake it and try again."); if (Active == this) Again(); else { Blue.Rest(); App.Notice(r != Reply.Done ? $"{Shy(d.Name)}: {Lang.S(why!)}" : $"{Shy(d.Name)}: {Lang.S(on ? "Connected" : "Disconnected")}"); if (r != Reply.Done) failed = why = null; }
    }
    async Task Meet(BlueDevice d)
    {
        if (joining != null) { App.Notice("Another connection is in progress."); return; } joining = d.Key; failed = why = open = null; Blue.Quit(); Again(); Busy = true;      // Windows may put its own question in front, which is no reason to close
        var r = await Blue.Pair(d, async pin => { code = pin; same = new(); Again(); bool yes = await same.Task; same = null; code = null; if (Active == this) Again(); return yes; }, pin => { code = pin; Again(); });
        Busy = false; joining = code = null; if (r != Reply.Done) (failed, why) = (d.Key, r == Reply.Refused ? "Pairing was cancelled." : "The device didn’t respond."); else { open = d.Key; seekDone = false; } if (Active == this) Again(); else App.Notice($"{Shy(d.Name)}: {Lang.S(r == Reply.Done ? "Paired" : why!)}");
    }

    // ------------------------------------------------------------ sound
    static (string Key, Session[] All)[] Apps() => [.. Audio.Sessions.GroupBy(s => s.Exe ?? s.Name).OrderBy(g => g.First().System).ThenBy(g => g.First().Name, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, g.ToArray()))];
    static TextBlock Figure(double size = 17) { var t = Ui.Text("", size, 600); System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); return t; }
    (string, FrameworkElement, UIElement, FrameworkElement, FrameworkElement?) Sound()
    {
        bool ear_ = tab == 1; Reading Of() => ear_ ? Audio.Mic : Audio.Output; var live = ear_ ? mic : volume; var o = Of(); var pct = Figure(); var bar = Ui.Slider(ear_ ? "Microphone volume" : "Output volume", live.Shown, live.Set); bar.IsEnabled = o.Ok; bar.Height = 28; bar.ValueChanged += (_, _) => { if (Of() is { Ok: true, Muted: false }) pct.Text = $"{bar.Value * 100:0}%"; };
        var holder = new Border { Width = 32 }; string was = ""; var name = Words(o.Ok ? Scenes.Private ? Lang.S("Hidden") : Recognise.Label(o.Name) : o.Reason ?? "", 14, "#f6f5f0", 600, o.Ok); var now = new StackPanel { Children = { Ui.Sides(Ui.Row(6, holder, name), pct), bar } }; ((FrameworkElement)now.Children[0]).Height = 34; name.MaxWidth = 250;
        void Show() { var x = Of(); string sign = ear_ ? "mic" : x.Muted ? "mute" : Devices.Now is { } d ? DevicesPanel.Glyph(d.Kind) : "sound"; if (was != sign + x.Muted) { was = sign + x.Muted; var b = Tiles.Round(sign, x.Muted ? "Unmute" : "Mute", () => { var y = Of(); if (y.Ok) _ = Check(Audio.SetMute(ear_, y.Target, !y.Muted)); }, 32, null, 19); b.Foreground = Ui.B(x.Muted ? Third : Amber); b.Margin = new(-6, 0, 0, 0); holder.Child = b; } pct.Text = !x.Ok ? "" : x.Muted ? Lang.S("Muted") : $"{live.Shown * 100:0}%"; bar.Show(live.Shown); }
        Show(); tune = Show; var list = new StackPanel(); var tabs = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new(0, 0, 0, 6) }; string[] names = ["Output", "Input", "Apps", "Call"];
        for (int i = 0; i < 4; i++) { int j = i; var line = new Border { Width = 16, Height = 2.4, CornerRadius = new(1.2), Background = Ui.B(Amber), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Opacity = i == tab ? 1 : 0 }; var t = Words(names[i], 13, i == tab ? "#f6f5f0" : Second, i == tab ? 600 : 500); t.HorizontalAlignment = HorizontalAlignment.Center; var b = Ui.Button(new Grid { Children = { t, line } }, names[i], () => { tab = j; Clean(); Again(); view?.ScrollToTop(); Wake_(); }, null, 10, new(0)); b.Height = 34; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; AutomationProperties.SetItemStatus(b, i == tab ? "Selected" : ""); tabs.Children.Add(b); } list.Children.Add(tabs);
        if (tab == 2) Mixer(list); else if (tab == 3) Check_(list); else
        {
            if (ear_) Level(list);
            foreach (var e in Audio.Endpoints.Where(e => e.Render != ear_ && e.Active).OrderByDescending(e => e.Default).ThenBy(e => e.Name)) { var d = Devices.All.FirstOrDefault(x => x.Endpoints.Any(y => y.Id == e.Id)); string who = Scenes.Private ? d?.Kind ?? "Device" : Recognise.Label(e.Name); list.Children.Add(Line(Ui.Icon(ear_ ? "mic" : DevicesPanel.Glyph(d?.Kind ?? ""), 18), who, failed == e.Id ? why! : joining == e.Id ? "Connecting…" : e.Default ? "In use" : "Available", () => _ = Route(e), e.Default, joining == e.Id, failed == e.Id, d is { Strong: true } ? More(who, () => DevicesPanel.For(Screen).Show(d.Key)) : null)); }
            if (!ear_ && Radios.Bluetooth.On) foreach (var d in Blue.All.Where(d => d.Sound && !Audio.Endpoints.Any(e => e.Render && e.Active && e.Container.ToString() == d.Key))) list.Children.Add(Line(Ui.Icon(d.Icon, 18), Shy(d.Name), joining == d.Key ? "Connecting…" : failed == d.Key ? why! : "Not connected", () => _ = Call(d, true), false, joining == d.Key, failed == d.Key));
            if (!Audio.Endpoints.Any(e => e.Render != ear_ && e.Active) && (ear_ || list.Children.Count == 1)) list.Children.Add(Empty(ear_ ? "Windows has no microphone." : "Windows has no audio output."));
        }
        FrameworkElement back = new Border(); if (!ear_ && Audio.Previous is { } last) { string to = Scenes.Private ? Lang.S("previous output") : Recognise.Label(last.Name).Split(" (")[0]; var t = Words($"{Lang.S("Back to")} {to}", 13, "#f6f5f0", 600, true); t.MaxWidth = 170; t.TextTrimming = TextTrimming.CharacterEllipsis; back = Ui.Button(Ui.Row(7, Ui.Icon("back", 14), t), $"{Lang.S("Back to")} {to}", () => _ = Route(last), null, 8, new(8, 5, 8, 5)); back.Margin = new(-8, 0, 0, 0); }
        return ("Sound", now, list, Foot(back, tab == 2 ? "apps-volume" : "sound"), null);
    }
    /// <summary>How loud the microphone hears, and the button that makes it listen.</summary>
    void Level(StackPanel list)
    {
        cells = [.. Enumerable.Range(0, 16).Select(_ => new Border { Width = 3, Height = 12, CornerRadius = new(1.2), Background = Ui.B("#ffffff29"), Margin = new(0, 0, 2, 0) })]; var m = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; foreach (var c in cells) m.Children.Add(c);
        bool bad = failed == "test"; var say = Words(bad ? why! : testing ? "Say something. Nothing is recorded." : Audio.Talkers.Length > 0 ? "Moves with your voice" : "Press Test and say something", 12, bad ? Bad : Third); say.MaxWidth = 170; say.TextWrapping = TextWrapping.Wrap; say.HorizontalAlignment = HorizontalAlignment.Left;
        var go = bad && why!.StartsWith("Windows") ? Key_("Review permission ↗", () => { CloseActive(false); Catalog.OpenSettings("privacy-microphone"); }) : Key_(testing ? "Stop" : "Test", () => _ = Test()); go.Height = 30; var line = Ui.Sides(say, Ui.Row(10, m, go), new(8, 4, 4, 6)); list.Children.Add(line);
    }
    /// <summary>Before a call: what Windows gives to apps that make calls, whether it hears, and whether you hear it.</summary>
    void Check_(StackPanel list)
    {
        Endpoint? Of(bool render, bool calls) => Audio.Endpoints.FirstOrDefault(e => e.Render == render && e.Active && (calls ? e.Calls : e.Default)); string Who(Endpoint? e) => e == null ? Lang.S("None") : Scenes.Private ? Lang.S("Hidden") : Recognise.Label(e.Name); var (o, i) = (Of(true, true), Of(false, true)); bool off = Audio.Mic.Muted, dumb = Audio.Output.Muted && Audio.Output.Target == o?.Id; Button Named_(Button b, string name) { AutomationProperties.SetName(b, name); return b; } void To(int t) { tab = t; Clean(); Again(); Wake_(); }
        list.Children.Add(Line(Ui.Icon(o != null && Devices.All.FirstOrDefault(x => x.Endpoints.Any(y => y.Id == o.Id)) is { } d ? DevicesPanel.Glyph(d.Kind) : "sound", 18), Who(o), o == null ? "Windows has no audio output." : dumb ? "Muted. You would hear nothing." : "You hear the call here", () => To(0), !dumb && o != null, bad: dumb || o == null, end: o == null ? null : dumb ? Named_(Key_("Unmute", () => _ = Check(Audio.SetMute(false, Audio.Output.Target, false))), Lang.S("Unmute the output")) : Key_("Play sound", Audio.Chime), alone: true, room: 118));
        list.Children.Add(Line(Ui.Icon(off ? "mute" : "mic", 18), Who(i), i == null ? "Windows has no microphone." : off ? "Muted. Nobody would hear you." : Activity.MicApp is { } app && !Scenes.Private ? $"{app}: {Lang.S("listening now")}" : "They hear you from here", () => To(1), !off && i != null, bad: off || i == null, end: i == null ? null : Named_(Key_(off ? "Unmute" : "Mute", () => { var m = Audio.Mic; if (m.Ok) _ = Check(Audio.SetMute(true, m.Target, !m.Muted)); }), Lang.S(off ? "Unmute the microphone in Windows" : "Mute the microphone in Windows")), alone: true, room: 104));
        if (i != null) Level(list);
        if (Of(true, false) is { } a && a.Id != o?.Id || Of(false, false) is { } b && b.Id != i?.Id) { list.Children.Add(Ui.Sides(Words("Calls use other devices than the rest.", 12, Amber), Key_("Use the same", async () => { foreach (bool r in new[] { true, false }) if (Of(r, false) is { } e && !e.Calls && !await Audio.Use(e)) App.Notice("The device did not take that change."); }), new(8, 4, 4, 6))); }
        var note = Words("Teams, Zoom and others can be set to devices of their own. If something is still wrong, look in the app.", 12, Third); note.TextWrapping = TextWrapping.Wrap; note.Margin = new(8, 8, 8, 8); list.Children.Add(note);
    }
    static async Task Check(Task<bool> t) { if (!await t) App.Notice("The device did not take that change."); }
    async Task Route(Endpoint e) { if (e.Default) return; failed = why = null; if (await Audio.Use(e)) return; (failed, why) = (e.Id, "This device isn’t available for sound yet."); if (Active == this) Again(); }
    void Hear(double v) { int n = v <= .001 ? 0 : (int)Math.Ceiling(Math.Clamp(1 + Math.Log10(v) / 2.4, 0, 1) * 16); for (int i = 0; i < cells.Length; i++) { var b = Ui.B(i < n ? Amber : "#ffffff29"); if (cells[i].Background != b) cells[i].Background = b; } }
    void Mixer(StackPanel list)
    {
        var apps = Apps(); if (apps.Length == 0 || Scenes.Private) { list.Children.Add(Empty(Scenes.Private ? "Hidden while you present" : "No app is using sound.")); return; } var show = tune!;
        foreach (var (key, first) in apps)
        {
            var s = first[0]; Session[] Now_() => Apps().FirstOrDefault(a => a.Key == key).All ?? []; var pct = Figure(13); double? want = null; var bar = Ui.Slider($"{s.Name} volume", s.Volume, v => { want = v; pct.Text = $"{v * 100:0}%"; foreach (var x in Now_()) _ = Audio.SetSession(x.Key, v, null); }); bar.Height = 24; bar.Margin = new(40, 0, 8, 0); var mute = new Border { Width = 32 }; bool? drawn = null;
            void Show() { var a = Now_(); if (a.Length == 0) return; bool off = a.All(x => x.Muted); if (drawn != off) { drawn = off; var b = Tiles.Round(off ? "mute" : "sound", $"{s.Name}, {Lang.S(off ? "Unmute" : "Mute")}", () => { bool to = !Now_().All(x => x.Muted); foreach (var x in Now_()) _ = Audio.SetSession(x.Key, null, to); }, 30, null, 16); b.Foreground = Ui.B(off ? Third : "#f6f5f0"); mute.Child = b; } double v = a.Max(x => x.Volume); if (want is { } w && Math.Abs(w - v) < .02) want = null; if (Mouse.LeftButton == MouseButtonState.Pressed && bar.IsMouseOver) return; pct.Text = off ? Lang.S("Muted") : $"{v * 100:0}%"; bar.Show(v); } Show(); tune += Show;
            var icon = new Border { Width = 32, Margin = new(0, 0, 8, 0), Child = s.Exe == null ? Ui.Icon("sound", 18) : Ui.AppIcon(s.Exe, 24) }; var name = Words(s.Name, 14, "#f6f5f0", 600, !s.System); name.MaxWidth = 190; list.Children.Add(new StackPanel { Height = 66, Children = { Ui.Sides(Ui.Row(0, icon, name), Ui.Row(4, pct, mute), new(8, 4, 4, 0)), bar } });
        }
    }

    // ------------------------------------------------------------ battery
    (string, FrameworkElement, UIElement, FrameworkElement, FrameworkElement?) Charge()
    {
        Native.GetSystemPowerStatus(out var s); bool have = Battery.Percent != null; var big = Figure(28); big.FontWeight = FontWeights.Medium; big.Text = have ? $"{Battery.Percent}%" : Lang.S("Plugged in"); var t = TimeSpan.FromSeconds(Math.Max(0, s.Life)); string note = !have ? "This PC has no battery." : Battery.Charging ? Battery.Percent >= 99 ? "Plugged in, full" : "Plugged in" : s.Life > 0 ? $"{(t.Hours + t.Days * 24 > 0 ? $"{t.Hours + t.Days * 24} hr " : "")}{t.Minutes} min remaining" : "On battery";
        var cell = new Grid { Width = 52, Height = 24, VerticalAlignment = VerticalAlignment.Center, Children = { new Border { Width = 48, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new(6), BorderThickness = new(1.6), BorderBrush = Ui.B(Second) }, new Border { Width = 2.4, Height = 9, CornerRadius = new(1.2), Background = Ui.B(Second), HorizontalAlignment = HorizontalAlignment.Right }, new Border { Width = 40.0 * (Battery.Percent ?? 0) / 100, Height = 16, Margin = new(4, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new(3), Background = Ui.B(Battery.Percent <= 20 && !Battery.Charging ? Bad : Amber) } } }; if (Battery.Charging) { var b = Ui.Icon("bolt", 13, Ui.B("#111518")); b.HorizontalAlignment = HorizontalAlignment.Center; b.Margin = new(0, 0, 4, 0); cell.Children.Add(b); }
        var now = Ui.Sides(Ui.Column(0, big, Words(note, 12, Second)), have ? cell : new Border()); var list = new StackPanel(); if (have) list.Children.Add(Ui.Sides(Words("Battery saver", 14, "#f6f5f0", 600), Words(s.Saver == 1 ? "On" : "Off", 13, s.Saver == 1 ? Amber : Second), new(8, 12, 8, 6)));
        int mode = PowerMode.Now; if (mode >= 0) list.Children.Add(Head("Power mode")); if (mode >= 0) for (int i = 0; i < 3; i++) { int j = i; var line = (Grid)Line(Ui.Icon(i == 0 ? "moon" : i == 1 ? "tune" : "bolt", 17), Lang.S(PowerMode.All[i].name), i == mode && PowerMode.Overruled ? "Selected · Windows is managing performance." : "", () => { if (!PowerMode.Set(j)) App.Notice("Windows doesn’t allow this control here."); Again(); }, i == mode, end: i == mode ? Ui.Icon("check", 15, Ui.B(Amber)) : null); ((Button)line.Children[0]).Height = 44; list.Children.Add(line); }
        // A plan other than Balanced has no modes, so the plans are the choice there; with modes they stay below, as the way back.
        var plans = PowerMode.Plans(); if (plans.Length > 1 || mode < 0) list.Children.Add(Head("Power plan")); foreach (var x in plans.Length > 1 || mode < 0 ? plans : []) { bool on = x.id == PowerMode.Plan; var line = (Grid)Line(Ui.Icon("power", 16), x.name, "", () => { if (!PowerMode.Use(x.id)) App.Notice("Windows doesn’t allow this control here."); Again(); }, on, end: on ? Ui.Icon("check", 15, Ui.B(Amber)) : null); ((Button)line.Children[0]).Height = 40; list.Children.Add(line); }
        var pct = Figure(14); var bar = Ui.Slider("Display brightness", light.Shown, light.Set); bar.Height = 28; bar.Margin = new(8, 0, 8, 0); bar.ValueChanged += (_, _) => pct.Text = $"{bar.Value * 100:0}%"; void Show() { bar.IsEnabled = Brightness.Now.Ok; pct.Text = Brightness.Now.Ok ? $"{light.Shown * 100:0}%" : ""; bar.Show(light.Shown); } Show(); tune = Show;
        if (Brightness.Now.Ok) { list.Children.Add(Ui.Sides(Words("Display brightness", 14, "#f6f5f0", 600), pct, new(8, 12, 8, 0))); list.Children.Add(bar); }
        return (have ? "Battery" : "Power", now, list, Foot(new Border(), "powersleep"), null);
    }
}
