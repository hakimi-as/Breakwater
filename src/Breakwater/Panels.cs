using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using Windows.Devices.Radios;
namespace Breakwater;

/// <summary>Finds apps, settings and actions, for whichever panel has the field. What is typed is matched, never run.</summary>
sealed class Finder
{
    public record Hit(string Name, string Group, Action Go, string? Target, string? Icon, string Words = "");
    readonly Panel host; readonly Screen32 screen; readonly Action<bool> busy; readonly Action drew; readonly bool rule; readonly TextBox box; readonly StackPanel list = new() { Margin = new(10, 4, 10, 10) }; readonly TextBlock ghost;
    string filter = "All"; Hit[] hits = []; int pick; Order? order; Spring needle = new(0); string drawn = "";
    public TextBox Box => box; public StackPanel List => list; public Grid Field { get; } public bool Asks => box.Text.Trim() != "";
    /// <summary>drew: what was found has changed. rule: a line between the field and the list.</summary>
    public Finder(Panel host, Screen32 screen, double size, string hint, bool rule, Action<bool> busy, Action drew)
    {
        (this.host, this.screen, this.rule, this.busy, this.drew) = (host, screen, rule, busy, drew); box = new() { FontSize = size, MaxLength = 120 }; ghost = Ui.Text(hint, size, 400, .6); AutomationProperties.SetName(box, "Search apps, settings and actions"); ghost.IsHitTestVisible = false; ghost.Margin = new(3, 0, 0, 0); ghost.VerticalAlignment = VerticalAlignment.Center; Field = new Grid { Children = { box, ghost } };
        box.TextChanged += (_, _) => { ghost.Visibility = box.Text == "" ? Visibility.Visible : Visibility.Hidden; Find(); };
        box.PreviewKeyDown += (_, e) => { if (e.Key == Key.F && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)) { e.Handled = true; string q = box.Text; Panel.CloseActive(false); ScreenFind.Show(screen, q); } else if (e.Key is Key.Down or Key.Up && hits.Length > 0) { pick = (pick + (e.Key == Key.Down ? 1 : hits.Length - 1)) % hits.Length; Draw(); e.Handled = true; } else if (e.Key == Key.Enter) { if (!e.IsRepeat) Accept(pick); e.Handled = true; } };
    }
    public void Clear() { filter = "All"; if (box.Text != "") box.Text = ""; else Find(); }
    public void Take() { box.Focus(); Keyboard.Focus(box); }
    /// <summary>A letter that was typed while something else had the keyboard.</summary>
    public void Type(string s) { box.Text += s; box.CaretIndex = box.Text.Length; Take(); }
    void Accept(int i) { if (i < hits.Length) { var h = hits[i]; Panel.CloseActive(false); h.Go(); } }
    IEnumerable<Hit> Things()
    {
        var s = screen;
        // These only show where the command is. Pressing it stays a separate act.
        yield return new("Show Power options", "Start", () => StartPanel.For(s).PointMenu(), null, "power", "power off menu");
        foreach (var a in Enum.GetValues<PowerAct>()) if (a != PowerAct.Hibernate || App.Power.Offered(a)) yield return new("Show " + PowerFlow.Name(a), "Start", () => StartPanel.For(s).Point(a), null, PowerFlow.Glyph(a), PowerFlow.Name(a).ToLowerInvariant() + (a switch { PowerAct.ShutDown => " shutdown turn off power", PowerAct.Restart => " reboot power", PowerAct.SignOut => " logoff logout signout", _ => " power" }));
        yield return new("All apps", "Start", () => StartPanel.For(s).Visit("apps"), null, "desk", "installed programs"); yield return new("Recent apps", "Start", () => StartPanel.For(s).Visit("recent"), null, "timer", "history");
        foreach (var a in Catalog.Apps) yield return new(a.Name, "Apps", async () => { if (await Catalog.Launch(a.Target) is { } why) App.Fail($"{a.Name} did not open. {why}"); }, a.Target, null);
        yield return new("Breakwater settings", "Settings", SettingsWindow.Open, null, "settings", "dock preferences réglages reglages size magnification");
        foreach (var (icon, name, page) in HubPanel.Pages) yield return new(name + " settings", "Settings", () => Catalog.OpenSettings(page), null, icon, "windows");
        yield return new("Control Center", "Settings", () => ControlPanel.For(s).Launch(), null, "cc", "controls volume brightness sound wifi bluetooth"); yield return new("System controls", "Settings", () => HubPanel.For(s).Launch(), null, "win", "windows settings native");
        foreach (var (icon, name, page, tab, words) in new[] { ("sound", "Sound", "sound", 0, "output speakers headphones"), ("mic", "Microphone", "sound", 1, "mic input"), ("music", "App volume", "sound", 2, "mixer mute"), ("call", "Call check", "sound", 3, "meeting teams zoom test microphone speaker"), ("bt", "Bluetooth", "bt", 0, "pair connect devices"), ("wifi", "Wi-Fi", "wifi", 0, "wifi network join connect"), ("bolt", "Battery and power", "battery", 0, "charge power mode performance") }) yield return new(name, "Settings", () => Drawer.For(s).Show(page, tab), null, icon, words);
        if (!Scenes.Private)
        {
            if (Audio.Previous is { } last) yield return new("Back to " + Recognise.Label(last.Name), "Devices", () => _ = Audio.Use(last), null, "back", "previous output sound switch"); foreach (var n in Wlan.Networks.Where(n => n.Saved && !n.On)) yield return new("Join " + n.Name, "Devices", () => Drawer.For(s).Point("wifi", n.Name, true), null, "wifi", "wifi wi-fi network connect"); foreach (var d in Blue.All.Where(d => d.Sound && !d.Connected)) yield return new("Connect " + d.Name, "Devices", () => Drawer.For(s).Point("bt", d.Key, true), null, d.Icon, "bluetooth headphones sound");
            foreach (var e in Audio.Endpoints.Where(e => e.Active && !e.Default)) yield return new((e.Render ? "Play sound on " : "Listen with ") + Recognise.Label(e.Name), "Devices", async () => { if (!await Audio.Use(e)) App.Fail("This device isn’t available for sound yet."); }, null, e.Render ? "sound" : "mic", e.Render ? "sound output switch" : "mic microphone input switch");
        }
        yield return new("Audio devices", "Devices", () => DevicesPanel.For(s).Launch(), null, "pods", "airpods headphones earbuds output"); if (!Scenes.Private) foreach (var d in Devices.All) yield return new(d.Name, "Devices", () => DevicesPanel.For(s).Show(d.Key), null, DevicesPanel.Glyph(d.Kind), "audio");
        foreach (var f in Finish.All) yield return new($"Use {f.Name} glass", "Desktop", () => Store.Set(v => v with { Finish = f.Name }), null, "dark", "finish " + f.Name.ToLowerInvariant());
        foreach (var c in Scenes.All) yield return new(c.Name + " workspace", "Desktop", () => _ = Scenes.Apply(c), null, "screen", "scene");
        yield return new("Find on screen", "Desktop", () => ScreenFind.Show(s), null, "scan", "text words ocr read picture image copy search"); yield return new(Scenes.Current == "Presentation" ? "Turn Private mode off" : "Turn Private mode on", "Desktop", Scenes.Flip, null, "lock", "private hide presenting share screen privacy"); if (Desktop.Windows.FirstOrDefault(w => !w.Minimized) is { } front && SplitPanel.Can(front)) yield return new("Adjust split", "Desktop", () => SplitPanel.Show(front), null, "layout", "resize two windows side by side edge");
        yield return new("Workspaces", "Desktop", () => SpacesPanel.For(s).Launch(), null, "screen", "rewind layout history scenes"); yield return new("File Shelf", "Desktop", () => StartPanel.OpenShelf(s), null, "tray", "files"); yield return new("Calendar", "Desktop", () => AgendaPanel.For(s).Launch(), null, "bell", "agenda date today");
        yield return new(Focus.On ? "End focus" : "Start focus", "Desktop", () => { if (Focus.On) Focus.Stop(); else Focus.Start(); }, null, "moon", "timer 25 minutes");
        if (Media.Now is { CanToggle: true } m) yield return new((m.Playing ? "Pause " : "Play ") + (Scenes.Private ? "music" : m.Title), "Desktop", () => _ = Media.Toggle(), null, m.Playing ? "pause" : "play", "music play pause");
        if (Store.Now.TimeDial) yield return new("Explore time", "Desktop", () => DialPanel.For(s).Launch(), null, "clock", "time dial clock later forecast prayer agenda hours");
        if (Cutouts.All.Count > 0) yield return new("Close live cutouts", "Desktop", Cutouts.Clear, null, "close", "cutout pinned part window");
        if (Replay.Can) yield return new("Replay 12 seconds", "Desktop", Replay.Go, null, "replay", "music back rewind again song");
        if (Store.Now.DropActions && Shelf.Files.Count > 0) { yield return new("Create ZIP from the Shelf", "Desktop", () => _ = Pack.Make([.. Shelf.Files], host.Win, busy), null, "zip", "archive compress files"); yield return new("Copy Shelf paths", "Desktop", () => Load.Paths([.. Shelf.Files]), null, "copy", "file path clipboard"); }
        if (!Scenes.Private) foreach (var f in Shelf.Files) yield return new(Path.GetFileName(f), "Desktop", () => StartPanel.OpenShelf(s), null, "file", "shelf");
    }
    void Find()
    {
        string q = box.Text.Trim().ToLowerInvariant(); pick = 0; order = filter == "All" ? Commands.Read(box.Text) : null;
        hits = q == "" ? [] : [.. Things().Where(h => filter == "All" || h.Group == filter).Select(h => (h, s: SearchPanel.Score(h.Name, h.Words, q))).Where(x => x.s < 99).OrderBy(x => x.s).ThenBy(x => x.h.Group == "Apps" ? 0 : 1).ThenBy(x => x.h.Name.Length).Select(x => x.h).DistinctBy(h => (h.Name, h.Group)).Take(6)]; if (order != null) { var s = screen; hits = [new(order.Error ?? box.Text.Trim(), "Command", () => { if (order is not { } o) return; if (o.Error != null) App.Notice(o.Error); else Pages.Do(o, s); }, null, "cmd"), .. hits.Take(5)]; } if (q.Length > 1 && !Scenes.Private) { string find = box.Text.Trim(); hits = [.. hits.Take(6), new(string.Format(Lang.S("Find “{0}” on screen"), find), "Desktop", () => ScreenFind.Show(screen, find), null, "scan")]; } Draw();
    }
    /// <summary>A command that has a control of its own shows it, already at the value that was typed. Nothing changes until it is confirmed.</summary>
    Border? Gauge()
    {
        if (order is not { Error: null, Verb: "volume" or "light" or "focus" or "mute" or "power" } o) { drawn = ""; return null; } bool fresh = drawn != o.Verb; drawn = o.Verb; void Go() => Accept(0);
        Button Act(string text) { var t = Ui.Text(text, 12.5, 600); t.Foreground = Ui.B(Leaf.Amber); var b = Ui.Button(t, text, Go, "#ffd08a14", 9, new(14, 0, 14, 0)); b.Height = 34; b.VerticalAlignment = VerticalAlignment.Center; b.Margin = new(14, 0, 0, 0); return b; } UIElement body;
        static FrameworkElement Left_(FrameworkElement e) { e.VerticalAlignment = VerticalAlignment.Center; e.Margin = new(0, 0, 14, 0); return e; } DockPanel Bar(FrameworkElement lead, UIElement mid, params FrameworkElement[] end) { var d = new DockPanel(); DockPanel.SetDock(Left_(lead), Dock.Left); d.Children.Add(lead); foreach (var e in end) { DockPanel.SetDock(e, Dock.Right); d.Children.Add(e); } d.Children.Add(mid); return d; }
        FrameworkElement Words(string a, string b) { var c = Ui.Column(1, Ui.Data(a, 15, 600), Ui.Data(b, 12, 400, .7)); c.VerticalAlignment = VerticalAlignment.Center; return c; }
        if (o.Verb == "mute")
        {
            var a = Runner.Heard(o.Text); body = a.Length == 0 ? Bar(Ui.Icon("mute", 24), Words(o.Text, Lang.S("Not playing any sound"))) : Bar(Ui.Icon(o.Number == 1 ? "mute" : "sound", 24), Words(a[0].Name, a.All(x => x.Muted) ? Lang.S("Muted") : $"{a.Max(x => x.Volume) * 100:0}%"), Act(o.Number == 1 ? "Mute" : "Unmute"));
        }
        else if (o.Verb == "power")
        {
            if (PowerMode.Now < 0) body = Bar(Ui.Icon("bolt", 24), Words(Lang.S("Power mode"), Lang.S("This power plan has no modes."))); else { var seg = Pages.Seg(["Saver", "Balanced", "Performance"], o.Number, i => { order = o with { Number = i }; Draw(); }); seg.VerticalAlignment = VerticalAlignment.Center; body = Bar(Ui.Icon("bolt", 24), seg, Act("Set")); }
        }
        else
        {
            bool timer = o.Verb == "focus"; var now = o.Verb == "volume" ? Audio.Output : Brightness.Now; if (!timer && !now.Ok) body = Bar(Ui.Icon(o.Verb == "volume" ? "sound" : "sun", 24), Words(Lang.S(o.Verb == "volume" ? "Volume" : "Brightness"), Lang.S(now.Reason ?? "Not available")));
            else
            {
                if (fresh) needle.Snap(timer ? 1 : now.Value * 100); needle.Target = o.Number; if (Comfort.Still) needle.Snap(o.Number); string Say(int n) => timer ? $"{n} min" : $"{n}%"; var value = Ui.Data(Say(o.Number), 22, 600); value.MinWidth = timer ? 78 : 64; value.TextAlignment = TextAlignment.Right; value.VerticalAlignment = VerticalAlignment.Center; value.Margin = new(14, 0, 0, 0);
                var (dial, arc) = Pages.Ring(44, 2.4, Ui.B(Leaf.Amber), null); ((System.Windows.Shapes.Ellipse)((Grid)dial).Children[0]).Fill = null; FrameworkElement lead = timer ? dial : Ui.Icon(o.Verb == "volume" ? "sound" : "sun", 24); Slider bar = null!; void Show(double v) { bar.Show(v); arc(v / 90); }
                bar = Ui.Slider(timer ? "Minutes" : o.Verb == "volume" ? "Volume" : "Brightness", needle.X, v => { int n = (int)Math.Round(v); needle.Snap(v); arc(v / 90); order = o with { Number = n }; value.Text = Say(n); }, timer ? 1 : 0, timer ? 90 : 100); bar.Style = (Style)Application.Current.FindResource("Thin"); bar.VerticalAlignment = VerticalAlignment.Center; Show(needle.X);
                bar.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && !e.IsRepeat) { e.Handled = true; Go(); } }; live = bar; Frame.Run((dt, _) => { if (live != bar) return false; bool m = needle.Step(dt, 36, .94, .02); if (needle.X != bar.Value && Math.Abs(needle.Target - order?.Number ?? 0) < .6) Show(needle.X); return m; }); body = Bar(lead, bar, Act(timer ? "Start" : "Set"), value);
            }
        }
        var card = new Border { Height = 76, CornerRadius = new(12), Background = Ui.B("#ffffff0d"), BorderBrush = Ui.B(pick == 0 ? "#ffd08a66" : "#ffffff12"), BorderThickness = new(1), Padding = new(16, 0, 14, 0), Margin = new(0, 6, 0, 4), Child = body };
        if (fresh && !Comfort.Still) { var clip = new RectangleGeometry(); card.Clip = clip; clip.BeginAnimation(RectangleGeometry.RectProperty, new RectAnimation(new(0, 0, 60, 76), new(0, 0, 640, 76), TimeSpan.FromMilliseconds(160)) { EasingFunction = new CubicEase() }); } return card;
    }
    Slider? live;
    static object Free(Button b) { var c = b.Content; b.Content = null; return c; }
    static Grid Marked(FrameworkElement e) => new() { Children = { e, new Border { Height = 2.4, CornerRadius = new(1.2), Background = Ui.B("#ffd08a"), VerticalAlignment = VerticalAlignment.Bottom, Margin = new(0, 0, 0, -5) } } };
    void Draw()
    {
        list.Children.Clear(); list.Visibility = box.Text.Trim() == "" ? Visibility.Collapsed : Visibility.Visible;
        if (list.Visibility == Visibility.Visible)
        {
            if (rule) list.Children.Add(new Border { Height = 1, Background = Ui.B("#ffffff1c"), Margin = new(-10, -4, -10, 4) });
            var gauge = Gauge(); if (gauge != null) list.Children.Add(gauge); var chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 5, 0, 8) }; foreach (var g in new[] { "All", "Apps", "Start", "Desktop", "Settings", "Devices" }) { var b = Ui.Button(Ui.Text(g, 12, 400, g == filter ? 1 : .8), g + (g == filter ? ", selected" : ""), () => { filter = g; Find(); box.Focus(); }, null, 8, new(11, 4, 11, 6)); b.Margin = new(0, 0, 4, 0); if (g == filter) { var w = (FrameworkElement)Free(b); b.Content = Marked(w); } chips.Children.Add(b); } list.Children.Add(chips);
            for (int i = gauge != null ? 1 : 0; i < hits.Length; i++) { int j = i; var h = hits[i]; FrameworkElement face = h.Target != null ? Ui.AppIcon(h.Target, 28) : new Border { Width = 28, Child = Ui.Icon(h.Icon!, 22) }; var b = Ui.Button(Ui.Sides(Ui.Row(13, face, Ui.Text(h.Name, 15)), Ui.Text(h.Group, 12, 400, .7)), $"{h.Name}, {h.Group}", () => Accept(j), i == pick ? "#ffffff12" : null, 10, new(0, 0, 12, 0)); b.Content = new DockPanel { Children = { new Border { Width = 3, Height = 24, CornerRadius = new(1.5), Margin = new(0, 0, 11, 0), Background = i == pick ? Ui.B("#ffd08a") : null }, (UIElement)Free(b) } }; b.Height = 52; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Focusable = false; b.PreviewMouseMove += (_, _) => { if (pick != j) { pick = j; Draw(); } }; list.Children.Add(b); }
            if (hits.Length == 0) { var none = Ui.Text("No results", 13, 400, .75); none.Margin = new(10, 8, 0, 12); list.Children.Add(none); } else AutomationProperties.SetHelpText(box, $"{hits.Length} results. {hits[pick].Name} selected.");
        }
        drew();
    }
}

/// <summary>Search on its own, in the middle of the screen.</summary>
sealed class SearchPanel : Panel
{
    public static SearchPanel For(Screen32 s) => Get(s, x => new SearchPanel(x)); readonly Finder find; readonly StackPanel root = new(); readonly Button back;
    SearchPanel(Screen32 s) : base("Search", s, 640, 20, new(0))
    {
        Origin = new(.5f, .15f); find = new(this, s, 22, "Search", true, b => Busy = b, () => { if (Active == this) Rebuild(); }); var icon = Ui.Icon("spot", 25); icon.Margin = new(0, 0, 14, 0);
        back = Ui.Button(Ui.Icon("back", 18), "Back to Start", () => Back(), "#ffffff12", 12, new(8)); back.Margin = new(0, 0, 13, 0); back.VerticalAlignment = VerticalAlignment.Center; root.Children.Add(new DockPanel { Height = 64, Margin = new(21, 0, 21, 0), Children = { back, icon, find.Field } }); root.Children.Add(find.List);
    }
    protected override double Left(double w) => (w - Width) / 2; protected override bool Instant => true;
    protected override double Top(double h) => h * .22;
    protected override UIElement Build() { back.Visibility = Behind != null ? Visibility.Visible : Visibility.Collapsed; return root; }
    protected override void FocusFirst() { find.Clear(); find.Take(); }

    public static int Score(string name, string words, string q)
    {
        string n = name.ToLowerInvariant(); if (n == q) return 0; if (n.StartsWith(q)) return 1; if (n.Contains(" " + q)) return 2; if (words.Split(' ').Any(w => w.StartsWith(q) && q.Length > 1)) return 3; if (n.Contains(q)) return 4;
        var parts = q.Split(' ', StringSplitOptions.RemoveEmptyEntries); return parts.Length > 1 && parts.All(p => (n + " " + words).Contains(p)) ? 5 : 99;
    }
}

sealed class FinishPanel : Panel
{
    static double anchor = 305;
    public static FinishPanel For(Screen32 s, double x = 305) { anchor = x; return Get(s, v => new FinishPanel(v)); }
    FinishPanel(Screen32 s) : base("Glass finish", s, 266, 21, new(15)) => Origin = new(.1f, 0);
    protected override double Left(double w) => anchor;
    public static Brush Swatch(Finish f)
    {
        var a = Finish.Css(f.Rim); var c = Finish.Css(f.Shadow); var clear = a; clear.A = 0;
        return new DrawingBrush(new DrawingGroup { Children = { new GeometryDrawing(new LinearGradientBrush(new GradientStopCollection { new(a, 0), new(c, .52) }, new Point(.1, 0), new Point(.9, 1)), null, new RectangleGeometry(new(0, 0, 48, 35))), new GeometryDrawing(new RadialGradientBrush(a, clear) { Center = new(.92, 1.22), GradientOrigin = new(.92, 1.22), RadiusX = .6, RadiusY = .95 }, null, new RectangleGeometry(new(0, 0, 48, 35))) } });
    }
    protected override UIElement Build()
    {
        var now = Shell.Glass; var s = Store.Now;
        var grid = Ui.Grid(4, 6, [.. Finish.Shown(now.Name, Finish.Wide).Select(f => { bool on = f == now; var chip = new Border { Width = 48, Height = 35, CornerRadius = new(10), Background = Swatch(f), BorderBrush = Ui.B(on ? "#ffffff" : "#ffffff40"), BorderThickness = new(on ? 2 : 1), Child = on ? new Border { HorizontalAlignment = HorizontalAlignment.Center, Child = Ui.Icon("check", 14) } : null }; return Ui.Button(Ui.Column(5, chip, new TextBlock { Text = f.Name, FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center }), f.Name + (on ? ", selected" : ""), () => { Store.Set(v => v with { Finish = f.Name }); Rebuild(); }, null, 12, new(3)); })]);
        UIElement Row(string n, bool on, Action<bool> set) => Ui.Sides(Ui.Text(n, 12), Ui.Switch(n, on, set), new(1, 5.5, 1, 5.5));
        return Ui.Column(0, Ui.Sides(Ui.Text("Glass finish", 13, 600), Ui.Text(now.Name, 11, 400, .7), new(1, 0, 1, 10)), grid, Ui.Pill(Finish.Wide ? "Show fewer" : "More finishes", () => { Finish.Wide = !Finish.Wide; Rebuild(); }), Ui.Line(new(0, 12, 0, 8)), Row("Album colour", s.AlbumColour, v => Store.Set(x => x with { AlbumColour = v })), Row("Wave motion", s.Waves, v => Store.Set(x => x with { Waves = v })), Row("Show mini player", s.MiniPlayer, v => Store.Set(x => x with { MiniPlayer = v })));
    }
}

/// <summary>Separate glass tiles over the desktop. The player grows over the others instead of opening something new.</summary>
sealed class HubPanel : Panel
{
    public static HubPanel For(Screen32 s) => Get(s, x => new HubPanel(x)); HubPanel(Screen32 s) : base("System controls", s, 408, 24, new(20)) => Origin = new(.78f, 0);
    /// <summary>What Breakwater does itself.</summary>
    (string icon, string name, Action go)[] Ours => [("sound", "Sound", () => Drawer.For(Screen).Show("sound", 0, this)), ("music", "App volume", () => Drawer.For(Screen).Show("sound", 2, this)), ("mic", "Microphone", () => Drawer.For(Screen).Show("sound", 1, this)), ("bt", "Bluetooth", () => Drawer.For(Screen).Show("bt", 0, this)), ("wifi", "Wi-Fi", () => Drawer.For(Screen).Show("wifi", 0, this)), ("bolt", "Battery and power", () => Drawer.For(Screen).Show("battery", 0, this))];
    public static readonly (string icon, string name, string page)[] Pages = [("sound", "Sound", "sound"), ("music", "Volume mixer", "apps-volume"), ("bt", "Bluetooth", "bluetooth"), ("wifi", "Wi-Fi", "network-wifi"), ("sun", "Display", "display"), ("mic", "Microphone", "privacy-microphone"), ("bell", "Notifications", "notifications"), ("moon", "Focus", "quiethours"), ("screen", "Taskbar", "taskbar"), ("power", "Power", "powersleep"), ("file", "Clipboard", "clipboard"), ("dark", "Colours", "colors")];
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    protected override UIElement Build()
    {
        Native.GetSystemPowerStatus(out var p); string power = p.Flag == 128 || p.Percent > 100 ? "Plugged in" : $"{p.Percent}%" + (p.Ac == 1 ? ", plugged in" : ", on battery");
        var links = Ui.Grid(2, 6, [.. Pages.Where(p => p.name is not ("Sound" or "Volume mixer" or "Bluetooth" or "Wi-Fi" or "Microphone" or "Power")).Select(l => { var b = Ui.Button(Ui.Sides(Ui.Row(10, Ui.Icon(l.icon, 17, Ui.B("#caced3")), Ui.Text(l.name, 12)), Ui.Text("↗", 11, 400, .6)), l.name + " in Windows settings", () => { CloseActive(false); Catalog.OpenSettings(l.page); }, "#ffffff0c", 12, new(10, 12, 10, 12)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; return b; })]); var mine = Ui.Grid(2, 6, [.. Ours.Select(l => { var b = Ui.Button(Ui.Row(10, Ui.Icon(l.icon, 17, Ui.B("#ffd08a")), Ui.Text(l.name, 13, 600)), l.name, l.go, "#ffffff14", 12, new(10, 12, 10, 12)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; return b; })]); var foot = Ui.Grid(2, 7, Ui.Pill("Audio devices", () => DevicesPanel.For(Screen).Launch()), Ui.Pill("Control Center", () => ControlPanel.For(Screen).Launch())); foot.Margin = new(-3.5, 8, -3.5, -3.5);
        return Scroll(Ui.Column(0, Ui.Title("System controls", power), mine, new Border { Height = 14 }, Ui.Text("Advanced in Windows ↗", 12, 600, .8), new Border { Height = 8 }, links, new Border { Height = 12 }, foot));
    }
}

sealed class SpacesPanel : Panel
{
    static double anchor = 110; int tab; Scene? asked; public static SpacesPanel For(Screen32 s, double x = 110) { anchor = x; return Get(s, v => new SpacesPanel(v)); }
    public static void Rewind(Screen32 s, double x) { var p = For(s, x); p.tab = 1; p.Launch(); }
    SpacesPanel(Screen32 s) : base("Workspaces", s, 560, 24, new(20)) => Origin = new(.18f, 0);
    protected override double Left(double w) => anchor; protected override void Closed() { Ghost.Hide(); asked = null; }
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    /// <summary>A small desktop in the finish's own colours.</summary>
    public static Brush Paint(Finish f)
    {
        var a = Finish.Css(f.Rim); var c = Finish.Css(f.Shadow); Color D(Color x, double k) => Color.FromRgb((byte)(x.R * k), (byte)(x.G * k), (byte)(x.B * k));
        return new LinearGradientBrush(new GradientStopCollection { new(D(c, .35), 0), new(D(c, .8), .28), new(D(a, .72), .29), new(D(c, .7), .46), new(D(c, .25), .62), new(D(a, .5), .63), new(D(c, .5), .83) }, new Point(0, 0), new Point(1, 1));
    }
    Button Card(string name, string detail, Brush art, string[] exes, Action go, bool on)
    {
        var icons = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var e in exes) if (Icon(e) is { } t) icons.Children.Add(new Border { Margin = new(2, 0, 2, 0), Child = Ui.AppIcon(t, 15) });
        var pic = new Border { Height = 77, CornerRadius = new(13, 13, 5, 5), Background = art, Child = icons.Children.Count == 0 ? null : new Border { Background = Ui.B("#13161daa"), BorderBrush = Ui.B("#ffffff40"), BorderThickness = new(1), CornerRadius = new(6), Padding = new(3, 4, 3, 4), Margin = new(6), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Child = icons } };
        var t1 = Ui.Text(name, 12, 550); t1.Margin = new(9, 6, 9, 0); var t2 = Ui.Text(detail, 10.5, 400, .8); t2.Margin = new(9, 1, 9, 8); var b = Ui.Button(Ui.Column(0, pic, t1, t2), $"{name}, {detail}" + (on ? ", current" : ""), go, "#ffffff0e", 15, new(0)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.BorderThickness = new(on ? 2 : 1); b.BorderBrush = Ui.B(on ? "#ffd08a" : "#ffffff0e"); return b;
    }
    static string? Icon(string exe) => exe == "breakwater" ? Catalog.Boat : exe == "explorer" ? "shell:AppsFolder\\Microsoft.Windows.Explorer" : Catalog.Apps.FirstOrDefault(a => (a.Exe ?? a.Id).EndsWith("\\" + exe + ".exe", StringComparison.OrdinalIgnoreCase) || a.Id.Contains(exe, StringComparison.OrdinalIgnoreCase))?.Target;
    protected override UIElement Build()
    {
        var body = new StackPanel { Children = { Ui.Title("Workspaces", Scenes.Current), Ui.Segments(["Scenes", "Rewind", "Light"], tab, i => { tab = i; asked = null; Ghost.Hide(); Rebuild(); }) } }; UIElement grid; string note;
        if (tab == 0 && asked is { } s)
        {
            body.Children.Add(Ui.Card(Ui.Column(7, [Ui.Text(s.Name, 15, 600), .. s.Changes.Select(c => Ui.Row(9, Ui.Icon("check", 13, Ui.B("#ffd08a")), Ui.Text(c, 12.5))), Ui.Row(9, Ui.Icon("check", 13, Ui.B("#ffd08a")), Ui.Text("Keeps the current layout in Rewind", 12.5))]), round: 15)); var row = Ui.Grid(2, 7, Ui.Pill("Back", () => { asked = null; Rebuild(); }), Ui.Button(Ui.Text("Use " + s.Name, 12, 600), "Use " + s.Name, () => { CloseActive(); _ = Scenes.Apply(s); }, "#ffffff24", 12, new(6, 9, 6, 9))); row.Margin = new(-3.5, 6.5, -3.5, -3.5); body.Children.Add(row); body.Children.Add(Ui.Note("A scene never changes your volume, radios or what is playing, and does not open or close apps.")); return body;
        }
        if (tab == 0) { grid = Ui.Grid(2, 9, [.. Scenes.All.Select(x => Card(x.Name, x.Detail, Paint(Finish.Named(x.Finish)), x.Exes, () => { asked = x; Rebuild(); }, x.Name == Scenes.Current))]); note = "Choose one to see exactly what it changes."; }
        else if (tab == 1)
        {
            var cards = Breakwater.Rewind.History.Select(l => { var b = Card(l.Title, $"{l.At:t} · {l.Windows.Length} windows", Paint(Finish.Named(l.Finish)), [.. l.Windows.Where(w => w.Exe != null).Select(w => Path.GetFileNameWithoutExtension(w.Exe!).ToLowerInvariant()).Distinct().Take(4)], () => { Ghost.Hide(); CloseActive(); App.Notice(Breakwater.Rewind.Restore(l)); }, false); b.MouseEnter += (_, _) => Ghost.Show(Breakwater.Rewind.Ghost(l)); b.MouseLeave += (_, _) => Ghost.Hide(); b.GotKeyboardFocus += (_, _) => Ghost.Show(Breakwater.Rewind.Ghost(l)); b.LostKeyboardFocus += (_, _) => Ghost.Hide(); return (UIElement)b; }).ToArray();
            grid = cards.Length > 0 ? Ui.Grid(2, 9, cards) : new Border { Padding = new(14), Child = new TextBlock { Text = "Use a scene, open an app from the dock or save a layout to begin.", TextWrapping = TextWrapping.Wrap, FontSize = 12, Opacity = .8 } }; note = "The last six layouts of this session. Positions only: no pictures and no documents.";
        }
        else { (string, string, string)[] moods = [("Clear", "Neutral light", "Keel"), ("Golden hour", "Amber edges", "Ember"), ("Rain", "Cool reflections", "Lagoon"), ("Storm", "Midnight glass", "Cobalt")]; grid = Ui.Grid(2, 9, [.. moods.Select(m => Card(m.Item1, m.Item2, Paint(Finish.Named(m.Item3)), [], () => { Store.Set(v => v with { Finish = m.Item3 }); Rebuild(); }, Shell.Glass.Name == m.Item3))]); note = "Each one changes the glass and nothing else."; }
        body.Children.Add(grid); body.Children.Add(Ui.Note(note));
        var foot = tab == 1 ? Ui.Grid(3, 7, Ui.Pill("Save layout", () => { int n = Breakwater.Rewind.History.Count; Breakwater.Rewind.Remember("Saved layout"); Rebuild(); }), Off(Ui.Pill("Undo", () => { CloseActive(); App.Notice(Breakwater.Rewind.Undo()); }), Breakwater.Rewind.CanUndo), Off(Ui.Pill("Clear history", () => { Breakwater.Rewind.Clear(); Rebuild(); }), Breakwater.Rewind.History.Count > 0)) : Ui.Grid(2, 7, Ui.Pill("Dock settings", SettingsWindow.Open), Ui.Pill("Glass finish", () => FinishPanel.For(Screen).Launch())); foot.Margin = new(-3.5, 6.5, -3.5, -3.5); body.Children.Add(foot); return Scroll(body);
        static Button Off(Button b, bool on) { b.IsEnabled = on; return b; }
    }
}

sealed class AgendaPanel : Panel
{
    int month; readonly MonthGrid days = new(); public static AgendaPanel For(Screen32 s) => Get(s, x => new AgendaPanel(x)); AgendaPanel(Screen32 s) : base("Calendar", s, 368, 24, new(20)) => Origin = new(.9f, 0);
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First)); protected override void Hidden() => month = 0;
    protected override UIElement Build()
    {
        var today = DateTime.Today; var d = new DateTime(today.Year, today.Month, 1).AddMonths(month);
        Button Go(string name, int by, double angle) { var i = Ui.Icon("expand", 15); i.RenderTransformOrigin = new(.5, .5); i.RenderTransform = new RotateTransform(angle); return Ui.Button(i, name, () => { month += by; Rebuild(); }, null, 14, new(6)); }
        var t = Ui.Text(d.ToString("MMMM yyyy"), 16, 600); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level1); var body = new StackPanel { Children = { Ui.Sides(t, Ui.Row(4, Go("Previous month", -1, 90), Go("Next month", 1, -90)), new(0, 0, 0, 8)), days.Make(d, 27, 12), Ui.Line(), Ui.Sides(Ui.Text("Today", 14, 600), Ui.Text(today.ToString("dddd d MMMM"), 11, 400, .8), new(0, 0, 0, 6)) } };
        if (Focus.On) body.Children.Add(Row("Focus", ControlPanel.Clock(Focus.Left) + (Focus.Paused ? " left, paused" : " left"), "End", Focus.Stop));
        var link = Ui.Pill("View all Windows notifications ↗", () => { CloseActive(false); _ = Catalog.Launch("ms-actioncenter:"); }); link.Margin = new(0, 10, 0, 0); body.Children.Add(link); return Scroll(body);
        static Border Row(string name, string detail, string? act, Action? go) { var c = Ui.Card(Ui.Sides(Ui.Column(2, Ui.Text(name, 12.5, 550), Ui.Text(detail, 11.5, 400, .8)), act == null ? new Border() : Ui.Pill(act, () => { CloseActive(); go!(); }))); c.Margin = new(0, 0, 0, 7); return c; }
    }
}

/// <summary>A short self-running look at the motion, on the real surfaces. Any click or key ends it and nothing is left changed.</summary>
static class Tour
{
    static CancellationTokenSource? run; public static bool Running => run != null; static Point32 at;
    public static async void Toggle()
    {
        if (run != null) { run.Cancel(); return; } if (Comfort.Still) { App.Notice("The tour is off while motion is reduced."); return; }
        Panel.CloseActive(false); var shell = App.Shell!; var dock = shell.Main; run = new(); var stop = run.Token; string finish = Store.Now.Finish; Native.GetCursorPos(out at); shell.Refresh();
        async Task Wait(int ms) { for (int i = 0; i < ms; i += 40) { await Task.Delay(40, stop); Native.GetCursorPos(out var p); if (Math.Abs(p.X - at.X) + Math.Abs(p.Y - at.Y) > 30 || Native.GetAsyncKeyState(1) < 0 || Native.GetAsyncKeyState(0x1B) < 0) run!.Cancel(); stop.ThrowIfCancellationRequested(); } }
        async Task Sweep(double a, double b, double seconds) { double start = -1; var done = new TaskCompletionSource(); bool Step(double dt, double now) { if (start < 0) start = now; double q = M.Clamp((now - start) / seconds); dock.Pretend(M.Mix(a, b, M.Ease(q))); if (q < 1 && !stop.IsCancellationRequested) return true; done.TrySetResult(); return false; } Frame.Run(Step); await done.Task; stop.ThrowIfCancellationRequested(); }
        try
        {
            await Wait(300); var (l, w, _, _) = dock.BedNow; await Sweep(l + w * .1, l + w * .8, 1.9); await Wait(350); await Sweep(l + w * .8, l + w * .35, 1.1); await Wait(500); dock.Pretend(null); await Wait(400); var s = dock.Screen;
            if (shell.NotchOn(s) is { } notch) { foreach (var page in new[] { "music", "device", "today", "bin", "timer" }) { notch.Go(page); await Wait(1250); } notch.Shut(); await Wait(500); }
            ControlPanel.For(s).Toggle(false); await Wait(1100); ControlPanel.For(s).Toggle(true); await Wait(1300); Panel.CloseActive(); await Wait(400); FinishPanel.For(s).Launch(); foreach (var f in new[] { "Rose", "Lagoon", "Crystal", finish }) { Store.Preview(v => v with { Finish = f }); ((Panel)FinishPanel.For(s)).Rebuild(); await Wait(850); } Panel.CloseActive();
            await Wait(300); DevicesPanel.For(s).Launch(); await Wait(1500); SpacesPanel.For(s).Launch(); await Wait(1500); Panel.CloseActive();
        }
        catch (OperationCanceledException) { }
        finally { run = null; dock.Pretend(null); if (Store.Now.Finish != finish) Store.Preview(v => v with { Finish = finish }); Panel.CloseActive(); shell.NotchOn(dock.Screen)?.Shut(); shell.Refresh(); }
    }
}
