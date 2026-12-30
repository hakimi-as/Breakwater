using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Windows.Devices.Radios;
namespace Breakwater;

/// <summary>Everything one reaches for in a hurry, on one piece of glass. The player opens across the place of the radios.</summary>
sealed class ControlPanel : Panel
{
    public static ControlPanel For(Screen32 s) => Get(s, x => new ControlPanel(x));
    const double W = 408, H = 480, In = 24, Wide = W - 2 * In, Half = 172; const string Amber = "#ffcb78", Quiet = "#caced3";
    string fitted = ""; double small = 15; readonly Canvas canvas = new() { Width = W, Height = H }, player = new() { Background = Brushes.Transparent, ClipToBounds = true }; readonly Canvas radios = new() { Width = Half, Height = 116 }; readonly Border split = Pages.Hair(true); Spring big = new(0); bool wantBig, warned;
    readonly Border cover = Ui.Cover(null, 44, 6); readonly TextBlock title = Ui.Text("", 15, 600), artist = Ui.Text("", 12), time = Ui.Text("", 12), length = Ui.Text("", 12); readonly Button prev, play, next, grow, start; readonly Slider seek, bright, sound; bool seeking; readonly RotateTransform turn = new();
    readonly Button bt, wifi, mic, output, screen, dock, town, volt, focus, mute; readonly TextBlock brightNote = Value(), soundNote = Value(), left = Ui.Text("", 12, 600); readonly Live light, volume;
    readonly System.Windows.Threading.DispatcherTimer tick = new(System.Windows.Threading.DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(250) };
    ControlPanel(Screen32 s) : base("Control Center", s, W, 24, new(0))
    {
        Origin = new(.78f, 0); light = new(() => Brightness.Now, Brightness.Set, App.Notice); volume = new(() => Audio.Output, (t, v) => Audio.SetVolume(false, t, v), App.Notice);
        var name = Ui.Text("Control Center", 22, 600); AutomationProperties.SetHeadingLevel(name, AutomationHeadingLevel.Level1); var gear = Tiles.Round("settings", "Breakwater settings", () => { CloseActive(false); SettingsWindow.Open(); }, 36, null, 20); gear.Margin = new(0, 0, -8, 0); Put(Ui.Sides(name, gear), In, 12, Wide, 44);
        bt = Radio("bt", "Bluetooth", "bluetooth", 0, async () => await Radio_(RadioKind.Bluetooth, Radios.Bluetooth)); wifi = Radio("wifi", "Wi-Fi", "network-wifi", 60, async () => await Radio_(RadioKind.WiFi, Radios.Wifi)); Put(radios, In, 64, Half, 116); Put(split, W / 2, 68, 1, 108);
        mic = Quick("mic", "Microphone", 0, () => { var m = Audio.Mic; if (!m.Ok) { Catalog.OpenSettings("privacy-microphone"); return; } _ = Check(Audio.SetMute(true, m.Target, !m.Muted)); }); output = Quick("pods", "Audio devices", 1, () => DevicesPanel.For(Screen).Launch()); screen = Quick("screen", "Display settings", 2, () => { CloseActive(false); Catalog.OpenSettings("display"); }); dock = Quick("dock", "Hide the dock until needed", 3, () => Store.Set(v => v.Hiding(!v.Hides))); town = Quick("town", "Pebblewick", 4, () => Companion.Toggle("Pebblewick")); volt = Quick("bolt", "Volt", 5, () => Companion.Toggle("Volt"));
        focus = Quick("moon", "Focus", 6, () => { if (Focus.On) Focus.Stop(); else Focus.Start(); }, 72, left);
        bright = Ui.Slider("Display brightness", 0, light.Set); sound = Ui.Slider("Sound volume", 0, volume.Set); mute = Tiles.Round("sound", "Mute", () => { var o = Audio.Output; if (o.Ok) _ = Check(Audio.SetMute(false, o.Target, !o.Muted)); }, 28, null, 18);
        bright.ValueChanged += (_, _) => { if (Brightness.Now.Ok) brightNote.Text = $"{bright.Value * 100:0}%"; }; sound.ValueChanged += (_, _) => { if (Audio.Output is { Ok: true, Muted: false }) soundNote.Text = $"{sound.Value * 100:0}%"; };
        Level("Display", new Border { Width = 28, Child = Ui.Icon("sun", 18) }, brightNote, bright, 268); Level("Sound", mute, soundNote, sound, 344);
        foreach (var y in new[] { 186, 262, 422 }) Put(Pages.Hair(), In, y, Wide, 1);
        var win = Ui.Button(Ui.Sides(Ui.Text("Windows settings", 13), Ui.Icon("pop", 14)), "Windows settings", () => HubPanel.For(Screen).Launch(), null, 10, new(8, 0, 10, 0)); win.HorizontalContentAlignment = HorizontalAlignment.Stretch; win.Foreground = Ui.B(Quiet); Put(win, In - 8, 428, Wide + 16, 44);
        prev = Tiles.Round("prev", "Previous track", () => _ = Media.Previous(), 36, null, 20); play = Tiles.Round("play", "Play", () => _ = Media.Toggle(), 36, null, 20); next = Tiles.Round("next", "Next track", () => _ = Media.Next(), 36, null, 20); grow = Tiles.Round("expand", "Expand the player", () => Grow(!wantBig), 28, null, 16); grow.RenderTransform = turn; grow.RenderTransformOrigin = new(.5, .5);
        artist.Foreground = time.Foreground = length.Foreground = Ui.B(Quiet); foreach (var t in new[] { time, length }) System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
        seek = Ui.Slider("Position in the song", 0, v => { if (Media.Now is { } t) { seeking = true; time.Text = Clock(TimeSpan.FromSeconds(v)); } }); seek.PreviewMouseLeftButtonUp += (_, _) => Commit(); seek.KeyUp += (_, _) => Commit(); void Commit() { if (!seeking) return; seeking = false; _ = Media.Seek(TimeSpan.FromSeconds(seek.Value)); }
        var (does, go) = Tiles.Player(() => StartPanel.For(Screen).Visit("apps"), true); start = Ui.Button(Ui.Row(4, Ui.Text(does, 12), Ui.Icon("pop", 11)), does, () => { CloseActive(false); go(); }, null, 6, new(4, 1, 4, 1)); start.HorizontalAlignment = HorizontalAlignment.Left; start.Foreground = Ui.B(Amber);
        foreach (var e in new UIElement[] { cover, title, artist, start, prev, play, next, seek, time, length, grow }) player.Children.Add(e); player.MouseLeftButtonUp += (_, e) => { if (e.OriginalSource == player || e.OriginalSource is TextBlock) Grow(!wantBig); }; Put(player, W / 2 + 8, 64, Half, 116); Lay();
        Audio.Changed += Show; Brightness.Changed += Show; Radios.Changed += Show; Media.Changed += Show; Focus.Changed += Show; Bridge.Changed += Show; Store.Changed += Show; tick.Tick += (_, _) => Time(); Restyle();
    }
    public override void Dispose() { Audio.Changed -= Show; Brightness.Changed -= Show; Radios.Changed -= Show; Media.Changed -= Show; Focus.Changed -= Show; Bridge.Changed -= Show; Store.Changed -= Show; tick.Stop(); base.Dispose(); }
    static async Task Check(Task<bool> t) { if (!await t) App.Notice("The device did not take that change."); }

    // ------------------------------------------------------------ pieces
    static TextBlock Value() { var t = Ui.Text("", 17, 600); System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); return t; }
    static void At(FrameworkElement e, double x, double y, double w = double.NaN, double h = double.NaN) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); if (!double.IsNaN(w)) e.Width = Math.Max(0, w); if (!double.IsNaN(h)) e.Height = h; }
    void Put(FrameworkElement e, double x, double y, double w, double h) { At(e, x, y, w, h); canvas.Children.Add(e); }
    /// <summary>A radio: the row switches it, the arrow at its end opens Windows' own page.</summary>
    Button Radio(string icon, string name, string page, double y, Action go)
    {
        var sign = new Border { Width = 26, Child = Ui.Icon(icon, 22) }; var note = Ui.Text("", 12); note.Foreground = Ui.B(Quiet); note.MaxWidth = 92; note.HorizontalAlignment = HorizontalAlignment.Left; var b = Ui.Button(Ui.Row(12, sign, Ui.Column(0, Ui.Text(name, 15, 600), note)), name, go, null, 10, new(8, 0, 0, 0)); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Tag = (sign, note); At(b, -8, y, Half + 4, 56); radios.Children.Add(b);
        var more = Tiles.Round("right", $"{name} {Lang.S("in Windows settings")}", () => { CloseActive(false); Catalog.OpenSettings(page); }, 28, null, 14); At(more, Half - 34, y + 14); radios.Children.Add(more); return b;
    }
    static void State(Button b, bool on, string note, string name) { var (sign, text) = ((Border, TextBlock))b.Tag; System.Windows.Documents.TextElement.SetForeground(sign, Ink(on)); text.Text = note; AutomationProperties.SetName(b, $"{name}, {note}"); AutomationProperties.SetItemStatus(b, on ? "On" : "Off"); }
    static Brush Ink(bool on) => Ui.B(on ? Amber : Quiet);
    Button Quick(string icon, string name, int i, Action go, double wide = 48, TextBlock? word = null)
    {
        var line = new Border { Width = 16, Height = 2.4, CornerRadius = new(1.2), Background = Ui.B(Amber), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 0, 0, 6) }; var sign = Ui.Icon(icon, 22); FrameworkElement face = sign; if (word != null) { face = Ui.Row(6, sign, word); face.HorizontalAlignment = HorizontalAlignment.Center; System.Windows.Documents.Typography.SetNumeralAlignment(word, FontNumeralAlignment.Tabular); }
        var b = Ui.Button(new Grid { Children = { face, line } }, name, go, null, 10, new(0)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; b.ToolTip = name; b.Tag = line; Ui.SetHover(b, Ui.B("#ffffff12")); Put(b, In + 48 * i, 196, wide, 56); return b;
    }
    static void Lit(Button b, bool on, string name) { ((Border)b.Tag).Opacity = on ? 1 : 0; b.Foreground = Ink(on); b.ToolTip = name; AutomationProperties.SetName(b, name); AutomationProperties.SetItemStatus(b, on ? "On" : "Off"); }
    /// <summary>A slider over eleven marks, one for every tenth. The marks stand where the middle of the thumb comes to rest.</summary>
    void Level(string name, FrameworkElement sign, TextBlock note, Slider s, double y)
    {
        sign.Margin = new(-5, 0, 0, 0); var words = Ui.Text(name, 15, 600); Put(Ui.Sides(Ui.Row(8, sign, words), note), In, y + 4, Wide, 28); var marks = new Canvas { IsHitTestVisible = false };
        for (int i = 0; i <= 10; i++) { var m = new Border { Width = .8, Height = 4, Background = Ui.B("#ffffff3d") }; At(m, Thumb / 2 + i * (Wide - Thumb) / 10 - .4, 27); marks.Children.Add(m); } Put(marks, In, y + 32, Wide, 36); s.VerticalContentAlignment = VerticalAlignment.Center; Put(s, In, y + 32, Wide, 36);
    }
    /// <summary>How wide the slider's thumb is to the pointer, in Theme.xaml.</summary>
    public const double Thumb = 11;

    // ------------------------------------------------------------ life
    async Task Radio_(RadioKind k, RadioView v)
    {
        string page = k == RadioKind.Bluetooth ? "bluetooth" : "network-wifi"; if (!v.Ok) { CloseActive(false); Catalog.OpenSettings(page); return; }
        if (k == RadioKind.Bluetooth && v.On && !warned && await Radios.ConnectedInput() is > 0 and var n) { warned = true; App.Notice($"{(n == 1 ? "A Bluetooth keyboard, mouse or pen is" : n + " Bluetooth input devices are")} connected and would stop working. Press again to turn Bluetooth off."); return; }
        warned = false; if (await Radios.Set(k, !v.On) is { } why) App.Notice(why + " You can change it in Windows settings.");
    }
    public void Toggle(bool player_) { if (Active == this && wantBig == player_) { CloseActive(); return; } Grow(player_); if (Active != this) Launch(); }
    void Grow(bool on) { wantBig = on; big.Target = on ? 1 : 0; AutomationProperties.SetName(grow, on ? "Shrink the player" : "Expand the player"); radios.IsEnabled = !on; Show(); Wake(); }
    protected override bool Escape() { if (!wantBig) return false; Grow(false); return true; }
    protected override UIElement Build() { Show(); return canvas; }
    protected override void FocusFirst() { (wantBig ? play : bt).Focus(); tick.Start(); if (Audio.Output.Ok == false) Audio.Refresh(); }
    protected override void Closed() => tick.Stop(); protected override void Hidden() { wantBig = false; big.Snap(0); radios.IsEnabled = true; Lay(); }
    void Show()
    {
        if (!Visible && Active != this) return;
        bool hush = Scenes.Private; string Of(RadioView v) => hush && v.Ok ? v.On ? "On" : "Off" : v.Detail; State(bt, Radios.Bluetooth.On, Of(Radios.Bluetooth), "Bluetooth"); State(wifi, Radios.Wifi.On, Of(Radios.Wifi), "Wi-Fi"); Session();
        var m = Audio.Mic; Lit(mic, m.Ok && !m.Muted, m.Ok ? (m.Muted ? "Microphone muted" : "Microphone on") + (hush ? "" : ": " + m.Name) : m.Reason!); Lit(output, false, "Audio devices"); Lit(screen, false, "Display settings"); Lit(dock, Store.Saved.Hides, "Hide the dock until needed"); Lit(town, Bridge.Town?.Shown == true, "Pebblewick: " + Companion.State("Pebblewick")); Lit(volt, Bridge.Pet?["visible"]?.GetValue<bool>() == true, "Volt: " + Companion.State("Volt"));
        var b = Brightness.Now; bright.IsEnabled = b.Ok; if (!light.Pending) bright.Show(b.Value); Note(brightNote, b.Ok ? $"{bright.Value * 100:0}%" : "Not offered by this display", b.Ok); bright.ToolTip = b.Reason ?? b.Name;
        var o = Audio.Output; sound.IsEnabled = mute.IsEnabled = o.Ok; if (!volume.Pending) sound.Show(o.Value); Note(soundNote, o.Ok ? o.Muted ? "Muted" : $"{sound.Value * 100:0}%" : o.Reason ?? "", o.Ok && !o.Muted); mute.Content = Ui.Icon(o.Muted ? "mute" : "sound", 18); AutomationProperties.SetName(mute, o.Muted ? "Unmute" : "Mute"); sound.ToolTip = hush ? null : o.Name;
        var t = Media.Shown; cover.Background = t?.Art == null ? Ui.B("#ffffff14") : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }; cover.Child = t?.Art == null ? Ui.Icon("song", 20) : null; title.Text = t?.Title ?? Lang.S(hush ? "Hidden" : "Ready to listen"); artist.Text = t?.Artist ?? (hush ? Lang.S("Presenting") : ""); start.Visibility = t == null && !hush ? Visibility.Visible : Visibility.Collapsed; play.IsEnabled = t?.CanToggle == true; prev.IsEnabled = t?.CanPrevious == true; next.IsEnabled = t?.CanNext == true; play.Content = Ui.Icon(t?.Playing == true ? "pause" : "play", 20); AutomationProperties.SetName(play, t?.Playing == true ? "Pause" : "Play"); seek.IsEnabled = t?.CanSeek == true && wantBig; if (fitted != title.Text) Lay(); Time();
    }
    static void Note(TextBlock t, string s, bool number) { t.Text = Lang.S(s); t.FontSize = number ? 17 : 13; }
    void Session() { left.Text = Focus.On ? Clock(Focus.Left) : ""; left.Visibility = Focus.On ? Visibility.Visible : Visibility.Collapsed; Lit(focus, Focus.On, "Focus, " + (Focus.On ? Focus.Paused ? "Paused" : Clock(Focus.Left) : "Off")); }
    void Time() { if (Active != this) return; if (Focus.On) Session(); if (seeking) return; var t = Media.Now; double all = t == null ? 0 : (t.Length - t.Start).TotalSeconds; seek.Maximum = Math.Max(1, all); seek.SmallChange = 5; seek.LargeChange = 15; seek.Show(t == null ? 0 : (t.Here - t.Start).TotalSeconds); time.Text = t == null || all <= 0 ? "" : Clock(t.Here); length.Text = all <= 0 ? "" : Clock(t!.Length); }
    public static string Clock(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    protected override bool Extra(double dt, double now) { double was = big.X; bool more = big.Step(dt, Comfort.Still ? 200 : 17); if (big.X != was) Lay(); return more; }
    /// <summary>The player, anywhere between its corner and the whole width.</summary>
    void Lay()
    {
        double q = big.X, wide = M.Mix(Half, Wide, q), c = M.Mix(44, 84, q), x = M.Mix(56, 100, q); At(player, M.Mix(W / 2 + 8, In, q), 64, wide); radios.Opacity = split.Opacity = M.Clamp(1 - q * 2); radios.IsHitTestVisible = q < .5;
        if (fitted != title.Text) { fitted = title.Text; small = Pages.Fit(fitted, Half - 56 - 28, 15, 12); } title.FontSize = M.Mix(small, 17, q);
        cover.Width = cover.Height = c; At(cover, 0, 4); At(title, x, M.Mix(4, 2, q), wide - x - 28); At(artist, x, M.Mix(26, 24, q), wide - x - (q < .5 ? 8 : 32)); At(start, x - 4, 26); At(grow, wide - 28, 0); turn.Angle = 180 * q;
        int i = 0; foreach (var k in new[] { prev, play, next }) At(k, M.Mix(4 + i * 64, 92 + i++ * 48, q), M.Mix(72, 46, q)); seek.Opacity = time.Opacity = length.Opacity = M.Clamp(q * 2 - 1); seek.IsHitTestVisible = q > .5; At(seek, 42, 95, Math.Max(20, wide - 84)); At(time, 0, 96, 38); At(length, wide - 38, 96, 38); length.TextAlignment = TextAlignment.Right;
    }
}
