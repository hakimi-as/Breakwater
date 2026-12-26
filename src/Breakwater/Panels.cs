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

/// <summary>References to files, for this session. Taking one off never touches the file.</summary>
static class Shelf
{
    public static readonly List<string> Files = [];
    public static void Add(IEnumerable<string> files) { int n = Files.Count; foreach (var f in files) if (!Files.Contains(f, StringComparer.OrdinalIgnoreCase)) Files.Add(f); if (Files.Count > n) Bridge.Event("file.staged"); }
    public static bool Remote(string f) { try { return f.StartsWith(@"\\") || new DriveInfo(Path.GetPathRoot(f)!).DriveType == DriveType.Network; } catch (ArgumentException) { return true; } }
}

sealed class StartPanel : Panel
{
    public static StartPanel For(Screen32 s) => Get(s, x => new StartPanel(x)); static int page; string? asked;
    StartPanel(Screen32 s) : base("Start", s, 378, 24, new(16)) => Origin = new(.15f, 0);
    public static void OpenShelf() { page = 1; var p = For(App.Shell!.Main.Screen); if (Active == p) p.Rebuild(); else p.Launch(); }
    protected override double Left(double w) => 9;
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    protected override UIElement Build()
    {
        var find = Ui.Button(Ui.Sides(Ui.Row(10, Ui.Icon("spot", 16), Ui.Text("Search or type a command")), Ui.Text("Ctrl K", 11, 400, .7)), "Search", () => SearchPanel.For(Screen).Launch(), "#09091247", 13, new(12, 10, 12, 10)); find.HorizontalContentAlignment = HorizontalAlignment.Stretch; find.BorderBrush = Ui.B("#ffffff17");
        var tabs = Ui.Segments(["Pinned", Shelf.Files.Count > 0 ? $"File Shelf  ·  {Shelf.Files.Count}" : "File Shelf", "Scenes"], page, i => { page = i; Rebuild(); }); tabs.Margin = new(0, 13, 0, 13);
        return Scroll(Ui.Column(0, find, tabs, page == 0 ? Pinned() : page == 1 ? Files() : ScenePage(), Foot()));
    }
    UIElement Foot() { var g = Ui.Grid(3, 6, Ui.Pill("Controls", () => ControlPanel.For(Screen).Launch(), "cc"), Ui.Pill("Finish", () => FinishPanel.For(Screen).Launch(), "dark"), Ui.Pill("Play tour", Tour.Toggle, "play")); g.Margin = new(-3, 10, -3, -3); return g; }
    UIElement Pinned()
    {
        Button Tile(UIElement face, string name, Action go) { var b = Ui.Button(Ui.Column(6, face, new TextBlock { Text = name, FontSize = 11, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 80 }), name, go, null, 14, new(0, 10, 0, 10)); return b; }
        var all = new List<UIElement>();
        foreach (var p in (Store.Now.Pins ?? Catalog.Defaults()).Take(24)) all.Add(Tile(Ui.AppIcon(p.Target, 34), p.Name switch { "Visual Studio Code" => "VS Code", "File Explorer" => "Explorer", "Microsoft Edge" => "Edge", "Google Chrome" => "Chrome", var n => n }, () => { CloseActive(false); if (App.Shell!.Main.Tiles.FirstOrDefault(t => t.Pin.Target == p.Target) is { } t) App.Shell.Main.Click(t); }));
        foreach (var n in new[] { "Pebblewick", "Volt" }) if (Companion.Find(n) is { } a && all.All(e => AutomationProperties.GetName(e) != n)) all.Add(Tile(Ui.AppIcon(a.Target, 34), n, () => { CloseActive(); Companion.Toggle(n); }));
        all.Add(Tile(new Border { Height = 34, Child = Ui.Icon("pods", 28) }, "Devices", () => DevicesPanel.For(Screen).Launch()));
        var folders = Ui.Grid(4, 6, [.. new[] { ("Desktop", "shell:Desktop"), ("Documents", "shell:Personal"), ("Downloads", "shell:Downloads"), ("Pictures", "shell:My Pictures") }.Select(f => { var b = Ui.Pill(f.Item1, async () => { CloseActive(false); if (await Catalog.Launch(f.Item2) is { } why) App.Notice(why); }); b.Padding = new(2, 8, 2, 8); return b; })]); folders.Margin = new(-3, 8, -3, -3);
        return Ui.Column(0, Ui.Grid(4, 3, [.. all]), folders);
    }
    UIElement Files()
    {
        var box = new StackPanel { Children = { Ui.Sides(Ui.Text("File Shelf", 13, 600), Ui.Text("Kept for this session", 11, 400, .7), new(1, 0, 1, 8)) } };
        foreach (var f in Shelf.Files.ToArray())
        {
            bool remote = Shelf.Remote(f), dir = !remote && Directory.Exists(f), gone = !remote && !dir && !File.Exists(f); string name = Path.GetFileName(f.TrimEnd('\\'));
            string note = gone ? "Not where it was" : remote ? asked == f ? "Network file. Press again to open it" : "On the network" : dir ? "Folder" : Bytes(new FileInfo(f).Length);
            var open = Ui.Button(Ui.Row(12, gone || remote ? new Border { Width = 26, Height = 26, Child = Ui.Icon("file", 22) } : Ui.AppIcon(f, 26), Ui.Column(1, new TextBlock { Text = name, FontSize = 13, MaxWidth = 236, TextTrimming = TextTrimming.CharacterEllipsis }, Ui.Text(note, 11, 400, .7))), $"{name}, {note}", async () => { if (gone) return; if (remote && asked != f) { asked = f; Rebuild(); return; } CloseActive(false); if (await Catalog.Launch(f) is { } why) App.Notice($"{name} did not open. {why}"); }, null, 10, new(4, 6, 4, 6)); open.HorizontalContentAlignment = HorizontalAlignment.Left; if (gone) open.Opacity = .55;
            Point from = default; open.PreviewMouseLeftButtonDown += (_, e) => from = e.GetPosition(open);
            open.PreviewMouseMove += (_, e) => { if (gone || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(open) - from).Length < 6) return; e.Handled = true; Busy = true; try { DragDrop.DoDragDrop(open, new DataObject(DataFormats.FileDrop, new[] { f }), DragDropEffects.Copy | DragDropEffects.Link); } finally { Busy = false; } };
            box.Children.Add(Ui.Sides(open, Ui.Button(Ui.Icon("close", 13), "Remove " + name + " from the shelf", () => { Shelf.Files.Remove(f); Rebuild(); }, null, 14, new(8))));
        }
        var add = Ui.Button(Ui.Row(9, Ui.Icon("tray", 17), Ui.Text("Drop files here or choose files", 12.5)), "Choose files", Choose, "#ffffff08", 12, new(5, 18, 5, 18)); add.BorderBrush = Ui.B("#ffffff45"); add.BorderThickness = new(1); add.Margin = new(0, 7, 0, 0); box.Children.Add(add);
        box.AllowDrop = true; box.Background = Brushes.Transparent; box.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; }; box.Drop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] s) { e.Effects = DragDropEffects.Link; Shelf.Add(s); Rebuild(); } };
        return box;
    }
    void Choose() { Busy = true; try { var d = new OpenFileDialog { Multiselect = true, Title = "Keep on the File Shelf" }; if (d.ShowDialog(Win) == true) Shelf.Add(d.FileNames); } finally { Busy = false; } Rebuild(); }
    static string Bytes(long n) => n < 1024 * 1024 ? $"{Math.Max(1, n / 1024)} KB" : n < 1L << 30 ? $"{n / 1048576.0:0.0} MB" : $"{n / 1073741824.0:0.0} GB";
    UIElement ScenePage()
    {
        var box = new StackPanel();
        foreach (var s in Scenes.All.Where(s => s.Name is "Studio" or "Focus" or "After Hours")) { var b = Ui.Button(Ui.Sides(Ui.Text(s.Name + (Scenes.Current == s.Name ? "   ✓" : ""), 13, 600), Ui.Text(s.Detail, 11, 400, .85)), s.Name + ", " + s.Detail, () => { CloseActive(); _ = Scenes.Apply(s); }, null, 14, new(15, 0, 15, 0)); b.Background = SpacesPanel.Paint(Finish.Named(s.Finish)); b.Height = 59; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Margin = new(0, 0, 0, 7); box.Children.Add(b); }
        box.Children.Add(Ui.Sides(Ui.Column(1, Ui.Text("Volt"), Ui.Text(Companion.State("Volt"), 11, 400, .7)), Ui.Switch("Show Volt", Bridge.Pet?["visible"]?.GetValue<bool>() == true, _ => { Companion.Toggle("Volt"); Later(); }), new(2, 6, 2, 6))); box.Children.Add(Ui.Pill("All workspaces", () => SpacesPanel.For(Screen).Launch())); return box;
    }
    async void Later() { await Task.Delay(900); if (Active == this) Rebuild(); }
}

/// <summary>Finds apps, settings and actions. What is typed is matched, never run.</summary>
sealed class SearchPanel : Panel
{
    public static SearchPanel For(Screen32 s) => Get(s, x => new SearchPanel(x));
    public record Hit(string Name, string Group, Action Go, string? Target, string? Icon, string Words = "");
    readonly TextBox box = new() { FontSize = 23, MaxLength = 120 }; readonly StackPanel root = new(), list = new() { Margin = new(10, 4, 10, 10) }; readonly TextBlock ghost = Ui.Text("Search", 23, 400, .57); string filter = "All"; Hit[] hits = []; int pick;
    SearchPanel(Screen32 s) : base("Search", s, 608, 27, new(0))
    {
        Origin = new(.5f, .15f); AutomationProperties.SetName(box, "Search apps, settings and actions"); ghost.IsHitTestVisible = false; ghost.Margin = new(3, 0, 0, 0); var icon = Ui.Icon("spot", 25); icon.Margin = new(0, 0, 14, 0);
        root.Children.Add(new DockPanel { Height = 64, Margin = new(21, 0, 21, 0), Children = { icon, new Grid { Children = { box, ghost } } } }); root.Children.Add(list);
        box.TextChanged += (_, _) => { ghost.Visibility = box.Text == "" ? Visibility.Visible : Visibility.Hidden; Find(); }; box.PreviewKeyDown += (_, e) => { if (e.Key is Key.Down or Key.Up && hits.Length > 0) { pick = (pick + (e.Key == Key.Down ? 1 : hits.Length - 1)) % hits.Length; Draw(); e.Handled = true; } else if (e.Key == Key.Enter) { Accept(pick); e.Handled = true; } };
    }
    protected override double Left(double w) => (w - Width) / 2;
    protected override double Top(double h) => h * .22;
    protected override UIElement Build() => root;
    protected override void FocusFirst() { box.Text = ""; filter = "All"; Find(); box.Focus(); Keyboard.Focus(box); }
    void Accept(int i) { if (i < hits.Length) { var h = hits[i]; CloseActive(false); h.Go(); } }

    public static int Score(string name, string words, string q)
    {
        string n = name.ToLowerInvariant(); if (n == q) return 0; if (n.StartsWith(q)) return 1; if (n.Contains(" " + q)) return 2; if (words.Split(' ').Any(w => w.StartsWith(q) && q.Length > 1)) return 3; if (n.Contains(q)) return 4;
        var parts = q.Split(' ', StringSplitOptions.RemoveEmptyEntries); return parts.Length > 1 && parts.All(p => (n + " " + words).Contains(p)) ? 5 : 99;
    }
    IEnumerable<Hit> Things()
    {
        var s = Screen; var here = App.Shell!;
        foreach (var a in Catalog.Apps) yield return new(a.Name, "Apps", async () => { if (await Catalog.Launch(a.Target) is { } why) App.Notice($"{a.Name} did not open. {why}"); }, a.Target, null);
        yield return new("Breakwater settings", "Settings", SettingsWindow.Open, null, "settings", "dock preferences réglages reglages size magnification");
        foreach (var (icon, name, page) in HubPanel.Pages) yield return new(name + " settings", "Settings", () => Catalog.OpenSettings(page), null, icon, "windows");
        yield return new("Control Center", "Settings", () => ControlPanel.For(s).Launch(), null, "cc", "controls volume brightness sound wifi bluetooth"); yield return new("Windows settings", "Settings", () => HubPanel.For(s).Launch(), null, "win", "native mixer");
        yield return new("Audio devices", "Devices", () => DevicesPanel.For(s).Launch(), null, "pods", "airpods headphones earbuds output"); foreach (var d in Devices.All) yield return new(d.Name, "Devices", () => DevicesPanel.For(s).Show(d.Key), null, DevicesPanel.Glyph(d.Kind), "audio");
        foreach (var f in Finish.All) yield return new($"Use {f.Name} glass", "Desktop", () => Store.Set(v => v with { Finish = f.Name, AutoGlass = false }), null, "dark", "finish " + f.Name.ToLowerInvariant());
        foreach (var c in Scenes.All) yield return new(c.Name + " workspace", "Desktop", () => _ = Scenes.Apply(c), null, "screen", "scene");
        yield return new("Workspaces", "Desktop", () => SpacesPanel.For(s).Launch(), null, "screen", "rewind layout history scenes"); yield return new("File Shelf", "Desktop", StartPanel.OpenShelf, null, "tray", "files"); yield return new("Calendar", "Desktop", () => AgendaPanel.For(s).Launch(), null, "bell", "agenda date today");
        yield return new(Focus.On ? "End focus" : "Start focus", "Desktop", () => { if (Focus.On) Focus.Stop(); else Focus.Start(); }, null, "moon", "timer 25 minutes"); yield return new("Pebblewick", "Desktop", () => Companion.Toggle("Pebblewick"), null, "town", "wallpaper town"); yield return new("Volt", "Desktop", () => Companion.Toggle("Volt"), null, "bolt", "companion pet show hide");
        if (Media.Now is { CanToggle: true } m) yield return new((m.Playing ? "Pause " : "Play ") + m.Title, "Desktop", () => _ = Media.Toggle(), null, m.Playing ? "pause" : "play", "music play pause");
        foreach (var f in Shelf.Files) yield return new(Path.GetFileName(f), "Desktop", StartPanel.OpenShelf, null, "file", "shelf");
    }
    void Find()
    {
        string q = box.Text.Trim().ToLowerInvariant(); pick = 0;
        hits = q == "" ? [] : [.. Things().Where(h => filter == "All" || h.Group == filter).Select(h => (h, s: Score(h.Name, h.Words, q))).Where(x => x.s < 99).OrderBy(x => x.s).ThenBy(x => x.h.Group == "Apps" ? 0 : 1).ThenBy(x => x.h.Name.Length).Select(x => x.h).DistinctBy(h => (h.Name, h.Group)).Take(6)]; Draw();
    }
    void Draw()
    {
        list.Children.Clear(); list.Visibility = box.Text.Trim() == "" ? Visibility.Collapsed : Visibility.Visible;
        if (list.Visibility == Visibility.Visible)
        {
            list.Children.Add(new Border { Height = 1, Background = Ui.B("#ffffff1c"), Margin = new(-10, -4, -10, 4) });
            var chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 5, 0, 8) }; foreach (var g in new[] { "All", "Apps", "Desktop", "Settings", "Devices" }) { var b = Ui.Button(Ui.Text(g, 12, 400, g == filter ? 1 : .8), g + (g == filter ? ", selected" : ""), () => { filter = g; Find(); box.Focus(); }, g == filter ? "#ffffff26" : null, 15, new(11, 4, 11, 4)); b.Margin = new(0, 0, 4, 0); chips.Children.Add(b); } list.Children.Add(chips);
            for (int i = 0; i < hits.Length; i++) { int j = i; var h = hits[i]; FrameworkElement face = h.Target != null ? Ui.AppIcon(h.Target, 27) : new Border { Width = 27, Child = Ui.Icon(h.Icon!, 22) }; var b = Ui.Button(Ui.Sides(Ui.Row(13, face, Ui.Text(h.Name, 14)), Ui.Text(h.Group, 11, 400, .7)), $"{h.Name}, {h.Group}", () => Accept(j), i == pick ? "#0a6fe0" : null, 11, new(10, 0, 10, 0)); b.Height = 44; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Focusable = false; b.PreviewMouseMove += (_, _) => { if (pick != j) { pick = j; Draw(); } }; list.Children.Add(b); }
            if (hits.Length == 0) { var none = Ui.Text("No results", 13, 400, .75); none.Margin = new(10, 8, 0, 12); list.Children.Add(none); } else AutomationProperties.SetHelpText(box, $"{hits.Length} results. {hits[pick].Name} selected.");
        }
        if (Active == this) Rebuild();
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
        var grid = Ui.Grid(4, 6, [.. Finish.All.Select(f => { bool on = f == now; var chip = new Border { Width = 48, Height = 35, CornerRadius = new(10), Background = Swatch(f), BorderBrush = Ui.B(on ? "#ffffff" : "#ffffff40"), BorderThickness = new(on ? 2 : 1), Child = on ? new Border { HorizontalAlignment = HorizontalAlignment.Center, Child = Ui.Icon("check", 14) } : null }; return Ui.Button(Ui.Column(5, chip, new TextBlock { Text = f.Name, FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center }), f.Name + (on ? ", selected" : ""), () => { Store.Set(v => v with { Finish = f.Name, AutoGlass = false }); Rebuild(); }, null, 12, new(3)); })]);
        UIElement Row(string n, bool on, Action<bool> set) => Ui.Sides(Ui.Text(n, 12), Ui.Switch(n, on, set), new(1, 5.5, 1, 5.5));
        return Ui.Column(0, Ui.Sides(Ui.Text("Glass finish", 13, 600), Ui.Text(now.Name + (s.AutoGlass ? " · auto" : ""), 11, 400, .7), new(1, 0, 1, 10)), grid, Ui.Line(new(0, 12, 0, 8)), Row("Album colour", s.AlbumColour, v => Store.Set(x => x with { AlbumColour = v })), Row("Wave motion", s.Waves, v => Store.Set(x => x with { Waves = v })), Row("Show mini player", s.MiniPlayer, v => Store.Set(x => x with { MiniPlayer = v })), Row("Follow Pebblewick's light", s.AutoGlass, v => { Store.Set(x => x with { AutoGlass = v }); Rebuild(); if (v && Bridge.Town == null) App.Notice("Pebblewick is not connected. Your own finish stays until it is."); }));
    }
}

/// <summary>Separate glass tiles over the desktop. The player grows over the others instead of opening something new.</summary>
sealed class ControlPanel : Panel
{
    public static ControlPanel For(Screen32 s) => Get(s, x => new ControlPanel(x));
    const double Row = 73, Wide = 138.5, Cell = 64.75; readonly Canvas canvas = new() { Width = 286, Height = 6 * Row + 31, Background = Brushes.Transparent }; readonly GlassBody front; Spring big = new(0); readonly List<(FrameworkElement e, double r)> tiles = []; readonly Canvas player = new() { ClipToBounds = true }; bool wantBig, warned;
    readonly Border cover; readonly TextBlock title = Ui.Text("", 12, 600), artist = Ui.Text("", 11, 400, .75), time = Ui.Text("", 10.5, 400, .8), length = Ui.Text("", 10.5, 400, .8); readonly Button prev, play, next, grow; readonly Slider seek, bright, sound; bool seeking; readonly RotateTransform turn = new();
    readonly Button bt, wifi, mic, output, screen, dock, town, volt, focus, mute; readonly TextBlock brightNote = Ui.Text("", 11, 400, .75), soundNote = Ui.Text("", 11, 400, .75); readonly Live light, volume;
    readonly System.Windows.Threading.DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(250) };
    ControlPanel(Screen32 s) : base("Control Center", s, 286, 29, new(0))
    {
        Origin = new(.78f, 0); front = new(false, s.Scale, (float)(29 * s.Scale)); front.Visual.RelativeSizeAdjustment = Vector2.One; Glass.Root.Children.InsertAtTop(front.Visual);
        canvas.MouseDown += (_, e) => { if (e.OriginalSource == canvas) CloseActive(); };
        light = new(() => Brightness.Now, Brightness.Set, App.Notice); volume = new(() => Audio.Output, (t, v) => Audio.SetVolume(false, t, v), App.Notice);
        bt = WideTile("bt", "Bluetooth", async () => await Radio_(RadioKind.Bluetooth, Radios.Bluetooth)); wifi = WideTile("wifi", "Wi-Fi", async () => await Radio_(RadioKind.WiFi, Radios.Wifi)); focus = WideTile("moon", "Focus", () => { if (Focus.On) Focus.Stop(); else Focus.Start(); });
        Button Small(string icon, string name, Action go) { var b = Ui.Button(Ui.Icon(icon, 21), name, go, null, 32, new(0)); b.ToolTip = name; return b; }
        mic = Small("mic", "Microphone", () => { var m = Audio.Mic; if (!m.Ok) { Catalog.OpenSettings("privacy-microphone"); return; } _ = Check(Audio.SetMute(true, m.Target, !m.Muted)); }); output = Small("pods", "Audio devices", () => DevicesPanel.For(Screen).Launch()); screen = Small("screen", "Display settings", () => { CloseActive(false); Catalog.OpenSettings("display"); }); dock = Small("dock", "Hide the dock until needed", () => Store.Set(v => v with { AutoHide = !v.AutoHide })); town = Small("town", "Pebblewick", () => Companion.Toggle("Pebblewick")); volt = Small("bolt", "Volt", () => Companion.Toggle("Volt"));
        Add(bt, 0, 0, Wide, 64); Add(wifi, 0, Row, Wide, 64); Add(mic, 0, 2 * Row, Cell, 64); Add(output, 73.75, 2 * Row, Cell, 64); Add(screen, 147.5, 2 * Row, Cell, 64); Add(dock, 221.25, 2 * Row, Cell, 64); Add(town, 0, 3 * Row, Cell, 64); Add(volt, 73.75, 3 * Row, Cell, 64); Add(focus, 147.5, 3 * Row, Wide, 64);
        bright = Ui.Slider("Display brightness", 0, light.Set); sound = Ui.Slider("Sound volume", 0, volume.Set); mute = Ui.Button(Ui.Icon("sound", 15), "Mute", () => { var o = Audio.Output; if (o.Ok) _ = Check(Audio.SetMute(false, o.Target, !o.Muted)); }, null, 12, new(3));
        bright.ValueChanged += (_, _) => { if (Brightness.Now.Ok) brightNote.Text = $"{bright.Value * 100:0}%"; }; sound.ValueChanged += (_, _) => { if (Audio.Output is { Ok: true, Muted: false }) soundNote.Text = $"{sound.Value * 100:0}%"; };
        Add(SliderTile("Display", brightNote, new Border { Padding = new(3), Child = Ui.Icon("sun", 15) }, bright), 0, 4 * Row, 286, 64, 24); Add(SliderTile("Sound", soundNote, mute, sound), 0, 5 * Row, 286, 64, 24);
        var win = Ui.Button(Ui.Text("Windows settings ↗", 12), "Windows settings", () => HubPanel.For(Screen).Launch(), null, 15.5, new(0)); Add(win, 0, 6 * Row, 286, 31, 15.5);
        cover = Ui.Cover(null, 42, 10); prev = Small("prev", "Previous track", () => _ = Media.Previous()); play = Small("play", "Play", () => _ = Media.Toggle()); next = Small("next", "Next track", () => _ = Media.Next()); grow = Ui.Button(Ui.Icon("expand", 13), "Expand the player", () => Grow(!wantBig), "#ffffff18", 13, new(6)); grow.RenderTransform = turn; grow.RenderTransformOrigin = new(.5, .5);
        seek = Ui.Slider("Position in the song", 0, v => { if (Media.Now is { } t) { seeking = true; time.Text = Clock(TimeSpan.FromSeconds(v)); } }); seek.PreviewMouseLeftButtonUp += (_, _) => Commit(); seek.KeyUp += (_, _) => Commit(); void Commit() { if (!seeking) return; seeking = false; _ = Media.Seek(TimeSpan.FromSeconds(seek.Value)); }
        foreach (var e in new UIElement[] { cover, title, artist, prev, play, next, seek, time, length, grow }) player.Children.Add(e); player.Background = Brushes.Transparent; player.MouseLeftButtonUp += (_, e) => { if (e.OriginalSource == player || e.OriginalSource is TextBlock) Grow(!wantBig); }; canvas.Children.Add(player);
        Audio.Changed += Show; Brightness.Changed += Show; Radios.Changed += Show; Media.Changed += Show; Focus.Changed += Show; Bridge.Changed += Show; Store.Changed += Show; tick.Tick += (_, _) => Time(); Restyle();
    }
    public override void Dispose() { Audio.Changed -= Show; Brightness.Changed -= Show; Radios.Changed -= Show; Media.Changed -= Show; Focus.Changed -= Show; Bridge.Changed -= Show; Store.Changed -= Show; tick.Stop(); base.Dispose(); }
    static async Task Check(Task<bool> t) { if (!await t) App.Notice("The device did not take that change."); }
    void Add(FrameworkElement e, double x, double y, double w, double h, double r = 32) { e.Width = w; e.Height = h; Canvas.SetLeft(e, x); Canvas.SetTop(e, y); canvas.Children.Add(e); tiles.Add((e, r)); }
    static Button WideTile(string icon, string name, Action go)
    {
        var round = new Border { Width = 39, Height = 39, CornerRadius = new(20), Background = Ui.B("#ffffff21"), Child = Ui.Icon(icon, 21) }; var note = Ui.Text("", 11, 400, .75); note.MaxWidth = 74; var b = Ui.Button(Ui.Row(8, round, Ui.Column(1, Ui.Text(name, 12, 600), note)), name, go, null, 32, new(9, 8, 6, 8)); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Tag = (round, note); return b;
    }
    static void State(Button b, bool on, string note, string name) { var (round, text) = ((Border, TextBlock))b.Tag; round.Background = Ui.B(on ? "#fafafa" : "#ffffff21"); System.Windows.Documents.TextElement.SetForeground(round, Ui.B(on ? "#057aff" : "#ffffff")); text.Text = note; AutomationProperties.SetName(b, $"{name}, {note}"); AutomationProperties.SetItemStatus(b, on ? "On" : "Off"); }
    static void Lit(Button b, bool on, string name) { b.Background = Ui.B(on ? "#fafafa" : "#00000000"); b.Foreground = Ui.B(on ? "#057aff" : "#ffffff"); b.ToolTip = name; AutomationProperties.SetName(b, name); }
    static DockPanel SliderTile(string name, TextBlock note, FrameworkElement left, Slider s) { left.Margin = new(0, 0, 8, 0); var row = new DockPanel { Margin = new(0, 5, 0, 0), Children = { left, s } }; var top = Ui.Sides(Ui.Text(name, 12, 600), note); DockPanel.SetDock(top, Dock.Top); return new() { Children = { new Border { Padding = new(17, 9, 17, 0), Child = Ui.Column(0, top, row) } } }; }
    async Task Radio_(RadioKind k, RadioView v)
    {
        string page = k == RadioKind.Bluetooth ? "bluetooth" : "network-wifi"; if (!v.Ok) { CloseActive(false); Catalog.OpenSettings(page); return; }
        if (k == RadioKind.Bluetooth && v.On && !warned && await Radios.ConnectedInput() is > 0 and var n) { warned = true; App.Notice($"{(n == 1 ? "A Bluetooth keyboard, mouse or pen is" : n + " Bluetooth input devices are")} connected and would stop working. Press again to turn Bluetooth off."); return; }
        warned = false; if (await Radios.Set(k, !v.On) is { } why) App.Notice(why + " You can change it in Windows settings.");
    }
    public void Toggle(bool player_) { if (Active == this && wantBig == player_) { CloseActive(); return; } Grow(player_); if (Active != this) Launch(); }
    void Grow(bool on) { wantBig = on; big.Target = on ? 1 : 0; AutomationProperties.SetName(grow, on ? "Shrink the player" : "Expand the player"); foreach (var (e, _) in tiles) e.IsEnabled = !on; Show(); Wake(); }
    protected override bool Escape() { if (!wantBig) return false; Grow(false); return true; }
    protected override UIElement Build() { Show(); return canvas; }
    protected override void FocusFirst() { (wantBig ? play : bt).Focus(); tick.Start(); if (Audio.Output.Ok == false) Audio.Refresh(); }
    protected override void Closed() => tick.Stop(); protected override void Hidden() { wantBig = false; big.Snap(0); foreach (var (e, _) in tiles) e.IsEnabled = true; }
    void Show()
    {
        if (!Visible && Active != this) return;
        State(bt, Radios.Bluetooth.On, Radios.Bluetooth.Detail, "Bluetooth"); State(wifi, Radios.Wifi.On, Radios.Wifi.Detail, "Wi-Fi"); State(focus, Focus.On, Focus.On ? Focus.Paused ? "Paused" : Clock(Focus.Left) : "Off", "Focus");
        var m = Audio.Mic; Lit(mic, m.Ok && !m.Muted, m.Ok ? m.Muted ? "Microphone muted: " + m.Name : "Microphone on: " + m.Name : m.Reason!); Lit(output, false, "Audio devices"); Lit(dock, Store.Now.AutoHide, "Hide the dock until needed"); Lit(town, Bridge.Town?.Shown == true, "Pebblewick: " + Companion.State("Pebblewick")); Lit(volt, Bridge.Pet?["visible"]?.GetValue<bool>() == true, "Volt: " + Companion.State("Volt"));
        var b = Brightness.Now; bright.IsEnabled = b.Ok && !wantBig; if (!light.Pending) bright.Show(b.Value); brightNote.Text = b.Ok ? $"{bright.Value * 100:0}%" : "Not offered by this display"; bright.ToolTip = b.Reason ?? b.Name;
        var o = Audio.Output; sound.IsEnabled = mute.IsEnabled = o.Ok && !wantBig; if (!volume.Pending) sound.Show(o.Value); soundNote.Text = o.Ok ? o.Muted ? "Muted" : $"{sound.Value * 100:0}%" : o.Reason; mute.Content = Ui.Icon(o.Muted ? "mute" : "sound", 15); AutomationProperties.SetName(mute, o.Muted ? "Unmute" : "Mute"); sound.ToolTip = o.Name;
        var t = Media.Now; cover.Background = t?.Art == null ? Ui.B("#ffffff18") : new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill }; cover.Child = t?.Art == null ? Ui.Icon("music", 22) : null; title.Text = t?.Title ?? "Nothing playing"; artist.Text = t?.Artist ?? "Start something in any player"; play.IsEnabled = t?.CanToggle == true; prev.IsEnabled = t?.CanPrevious == true; next.IsEnabled = t?.CanNext == true; play.Content = Ui.Icon(t?.Playing == true ? "pause" : "play", 21); AutomationProperties.SetName(play, t?.Playing == true ? "Pause" : "Play"); seek.IsEnabled = t?.CanSeek == true && wantBig; Time();
    }
    void Time() { var t = Media.Now; if (Active != this || seeking) return; double all = t == null ? 0 : (t.Length - t.Start).TotalSeconds; seek.Maximum = Math.Max(1, all); seek.SmallChange = 5; seek.LargeChange = 15; seek.Show(t == null ? 0 : (t.Here - t.Start).TotalSeconds); time.Text = t == null || all <= 0 ? "" : Clock(t.Here); length.Text = all <= 0 ? "" : Clock(t!.Length); if (Focus.On) State(focus, true, Focus.Paused ? "Paused" : Clock(Focus.Left), "Focus"); }
    public static string Clock(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    public override void Restyle() { base.Restyle(); front?.SetFinish(Shell.Glass); }
    protected override bool Extra(double dt, double now)
    {
        bool more = big.Step(dt, Comfort.Still ? 200 : 17); double q = big.X, X = M.Mix(147.5, 0, q), W = M.Mix(138.5, 286, q), H = M.Mix(137, 172, q);
        void At(FrameworkElement e, double x, double y, double w = double.NaN, double h = double.NaN) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); if (!double.IsNaN(w)) e.Width = Math.Max(0, w); if (!double.IsNaN(h)) e.Height = h; }
        At(player, X, 0, W, H); double c = M.Mix(42, 60, q); cover.Width = cover.Height = c; At(cover, M.Mix(13, 17, q), M.Mix(12, 15, q)); At(title, M.Mix(13, 90, q), M.Mix(60, 22, q), M.Mix(112, 152, q)); At(artist, M.Mix(13, 90, q), M.Mix(75, 42, q), M.Mix(112, 152, q)); title.FontSize = q > .5 ? 14 : 12; At(grow, W - 37, 12, 25, 25); turn.Angle = 180 * q;
        double third = (W - 26) / 3, y = H - 40; At(prev, 13, y, third, 30); At(play, 13 + third, y, third, 30); At(next, 13 + 2 * third, y, third, 30); seek.Opacity = time.Opacity = length.Opacity = M.Clamp(q * 2 - 1); At(seek, 17, 84, W - 34); At(time, 18, 102); At(length, W - 18 - length.ActualWidth, 102);
        double p = Shown.X, s = Comfort.Still ? 1 : .94 + .06 * p, ox = Target.L + Target.W * Origin.X - Glass.Bounds.L, oy = Target.T - Glass.Bounds.T + (Comfort.Still ? 0 : Rise * K * (1 - p)); double bx = Target.L - Glass.Bounds.L, by = Target.T - Glass.Bounds.T;
        Vector2[] Card(double x, double y0, double w, double h, double r) => Shapes.RoundRect((float)(ox + (bx + x * K - ox) * s) + .5f, (float)(oy + y0 * K * s) + .5f, (float)(w * K * s) - 1, (float)(h * K * s) - 1, (float)(Math.Min(r, h / 2) * K * s));
        Body.SetPaths([.. tiles.Select(t => Card(Canvas.GetLeft(t.e), Canvas.GetTop(t.e), t.e.Width, t.e.Height, t.r))]); Body.Shadow(0, 0, 0, 0, 0); Body.Visual.Opacity = (float)(M.Clamp(p * 2.4) * (1 - q)); foreach (var (e, _) in tiles) e.Opacity = 1 - q; canvas.IsHitTestVisible = true;
        front.SetPath(Card(X, 0, W, H, 29)); var f = Card(X, 0, W, H, 29); front.Shadow(ox + (bx + X * K - ox) * s, oy, W * K * s, H * K * s, .5); front.Visual.Opacity = (float)M.Clamp(p * 2.4); return more;
    }
}

sealed class HubPanel : Panel
{
    public static HubPanel For(Screen32 s) => Get(s, x => new HubPanel(x)); HubPanel(Screen32 s) : base("Windows settings", s, 346, 25, new(17)) => Origin = new(.78f, 0);
    public static readonly (string icon, string name, string page)[] Pages = [("sound", "Sound", "sound"), ("music", "Volume mixer", "apps-volume"), ("bt", "Bluetooth", "bluetooth"), ("wifi", "Wi-Fi", "network-wifi"), ("sun", "Display", "display"), ("mic", "Microphone", "privacy-microphone"), ("bell", "Notifications", "notifications"), ("moon", "Focus", "quiethours"), ("screen", "Taskbar", "taskbar"), ("power", "Power", "powersleep"), ("file", "Clipboard", "clipboard"), ("dark", "Colours", "colors")];
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    protected override UIElement Build()
    {
        Native.GetSystemPowerStatus(out var p); string power = p.Flag == 128 || p.Percent > 100 ? "Plugged in" : $"{p.Percent}%" + (p.Ac == 1 ? ", plugged in" : ", on battery");
        var links = Ui.Grid(2, 6, [.. Pages.Select(l => { var b = Ui.Button(Ui.Sides(Ui.Row(10, Ui.Icon(l.icon, 17, Ui.B("#c2dcff")), Ui.Text(l.name, 12)), Ui.Text("↗", 11, 400, .6)), l.name + " in Windows settings", () => { CloseActive(false); Catalog.OpenSettings(l.page); }, "#ffffff0c", 12, new(10, 12, 10, 12)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; return b; })]); var foot = Ui.Grid(2, 7, Ui.Pill("Audio devices", () => DevicesPanel.For(Screen).Launch()), Ui.Pill("Control Center", () => ControlPanel.For(Screen).Launch())); foot.Margin = new(-3.5, 8, -3.5, -3.5);
        return Scroll(Ui.Column(0, Ui.Title("Windows settings", power), links, Ui.Note("These open Windows Settings. Changes made there show up here by themselves."), foot));
    }
}

sealed class SpacesPanel : Panel
{
    static double anchor = 110; int tab; Scene? asked; public static SpacesPanel For(Screen32 s, double x = 110) { anchor = x; return Get(s, v => new SpacesPanel(v)); }
    SpacesPanel(Screen32 s) : base("Workspaces", s, 383, 25, new(17)) => Origin = new(.18f, 0);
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
        var t1 = Ui.Text(name, 12, 550); t1.Margin = new(9, 6, 9, 0); var t2 = Ui.Text(detail, 10.5, 400, .8); t2.Margin = new(9, 1, 9, 8); var b = Ui.Button(Ui.Column(0, pic, t1, t2), $"{name}, {detail}" + (on ? ", current" : ""), go, "#ffffff0e", 15, new(0)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.BorderThickness = new(on ? 2 : 1); b.BorderBrush = Ui.B(on ? "#9ac7ff" : "#ffffff0e"); return b;
    }
    static string? Icon(string exe) => exe == "breakwater" ? Catalog.Boat : exe == "explorer" ? "shell:AppsFolder\\Microsoft.Windows.Explorer" : Catalog.Apps.FirstOrDefault(a => (a.Exe ?? a.Id).EndsWith("\\" + exe + ".exe", StringComparison.OrdinalIgnoreCase) || a.Id.Contains(exe, StringComparison.OrdinalIgnoreCase))?.Target;
    protected override UIElement Build()
    {
        var body = new StackPanel { Children = { Ui.Title("Workspaces", Scenes.Current), Ui.Segments(["Scenes", "Rewind", "Light"], tab, i => { tab = i; asked = null; Ghost.Hide(); Rebuild(); }) } }; UIElement grid; string note;
        if (tab == 0 && asked is { } s)
        {
            body.Children.Add(Ui.Card(Ui.Column(7, [Ui.Text(s.Name, 15, 600), .. s.Changes.Select(c => Ui.Row(9, Ui.Icon("check", 13, Ui.B("#a9cfff")), Ui.Text(c, 12.5))), Ui.Row(9, Ui.Icon("check", 13, Ui.B("#a9cfff")), Ui.Text("Keeps the current layout in Rewind", 12.5))]), round: 15)); var row = Ui.Grid(2, 7, Ui.Pill("Back", () => { asked = null; Rebuild(); }), Ui.Button(Ui.Text("Use " + s.Name, 12, 600), "Use " + s.Name, () => { CloseActive(); _ = Scenes.Apply(s); }, "#087eff", 12, new(6, 9, 6, 9))); row.Margin = new(-3.5, 6.5, -3.5, -3.5); body.Children.Add(row); body.Children.Add(Ui.Note("A scene never changes your volume, radios or what is playing, and does not open or close apps.")); return body;
        }
        if (tab == 0) { grid = Ui.Grid(2, 9, [.. Scenes.All.Select(x => Card(x.Name, x.Detail, Paint(Finish.Named(x.Finish)), x.Exes, () => { asked = x; Rebuild(); }, x.Name == Scenes.Current))]); note = "Choose one to see exactly what it changes."; }
        else if (tab == 1)
        {
            var cards = Rewind.History.Select(l => { var b = Card(l.Title, $"{l.At:t} · {l.Windows.Length} windows", Paint(Finish.Named(l.Finish)), [.. l.Windows.Where(w => w.Exe != null).Select(w => Path.GetFileNameWithoutExtension(w.Exe!).ToLowerInvariant()).Distinct().Take(4)], () => { Ghost.Hide(); CloseActive(); App.Notice(Rewind.Restore(l)); }, false); b.MouseEnter += (_, _) => Ghost.Show(Rewind.Ghost(l)); b.MouseLeave += (_, _) => Ghost.Hide(); b.GotKeyboardFocus += (_, _) => Ghost.Show(Rewind.Ghost(l)); b.LostKeyboardFocus += (_, _) => Ghost.Hide(); return (UIElement)b; }).ToArray();
            grid = cards.Length > 0 ? Ui.Grid(2, 9, cards) : new Border { Padding = new(14), Child = new TextBlock { Text = "Use a scene, open an app from the dock or save a layout to begin.", TextWrapping = TextWrapping.Wrap, FontSize = 12, Opacity = .8 } }; note = "The last six layouts of this session. Positions only: no pictures and no documents.";
        }
        else { (string, string, string)[] moods = [("Clear", "Neutral light", "Silk"), ("Golden hour", "Amber edges", "Ember"), ("Rain", "Cool reflections", "Lagoon"), ("Storm", "Midnight glass", "Cobalt")]; grid = Ui.Grid(2, 9, [.. moods.Select(m => Card(m.Item1, m.Item2, Paint(Finish.Named(m.Item3)), [], () => { Store.Set(v => v with { Finish = m.Item3, AutoGlass = false }); Rebuild(); }, Shell.Glass.Name == m.Item3))]); note = Store.Now.AutoGlass ? $"Following Pebblewick: {Companion.State("Pebblewick").ToLowerInvariant()}." : "Turn on “Follow Pebblewick's light” under Glass finish and the dock takes the town's weather."; }
        body.Children.Add(grid); body.Children.Add(Ui.Note(note));
        var foot = tab == 1 ? Ui.Grid(3, 7, Ui.Pill("Save layout", () => { int n = Rewind.History.Count; Rewind.Remember("Saved layout"); Rebuild(); }), Off(Ui.Pill("Undo", () => { CloseActive(); App.Notice(Rewind.Undo()); }), Rewind.CanUndo), Off(Ui.Pill("Clear history", () => { Rewind.Clear(); Rebuild(); }), Rewind.History.Count > 0)) : Ui.Grid(2, 7, Ui.Pill("Dock settings", SettingsWindow.Open), Ui.Pill("Glass finish", () => FinishPanel.For(Screen).Launch())); foot.Margin = new(-3.5, 6.5, -3.5, -3.5); body.Children.Add(foot); return Scroll(body);
        static Button Off(Button b, bool on) { b.IsEnabled = on; return b; }
    }
}

sealed class AgendaPanel : Panel
{
    int month; public static AgendaPanel For(Screen32 s) => Get(s, x => new AgendaPanel(x)); AgendaPanel(Screen32 s) : base("Calendar", s, 346, 25, new(17)) => Origin = new(.9f, 0);
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First)); protected override void Hidden() => month = 0;
    protected override UIElement Build()
    {
        var today = DateTime.Today; var d = new DateTime(today.Year, today.Month, 1).AddMonths(month); var f = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat; int first = (int)f.FirstDayOfWeek, pad = ((int)d.DayOfWeek - first + 7) % 7; var cells = new List<UIElement>();
        TextBlock Cell(string s, double o = 1) => new() { Text = s, FontSize = 12, Opacity = o, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 7; i++) cells.Add(Cell(f.ShortestDayNames[(first + i) % 7], .7)); for (int i = 0; i < pad; i++) cells.Add(new Border()); for (int i = 1; i <= DateTime.DaysInMonth(d.Year, d.Month); i++) { bool now = d.AddDays(i - 1) == today; cells.Add(new Border { Height = 27, CornerRadius = new(14), Background = now ? Ui.B("#0b6fe8") : null, Child = Cell(i.ToString()) }); }
        Button Go(string name, int by, double angle) { var i = Ui.Icon("expand", 15); i.RenderTransformOrigin = new(.5, .5); i.RenderTransform = new RotateTransform(angle); return Ui.Button(i, name, () => { month += by; Rebuild(); }, null, 14, new(6)); }
        var t = Ui.Text(d.ToString("MMMM yyyy"), 16, 600); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level1); var body = new StackPanel { Children = { Ui.Sides(t, Ui.Row(4, Go("Previous month", -1, 90), Go("Next month", 1, -90)), new(0, 0, 0, 8)), Ui.Grid(7, 3, [.. cells]), Ui.Line(), Ui.Sides(Ui.Text("Today", 14, 600), Ui.Text(today.ToString("dddd d MMMM"), 11, 400, .8), new(0, 0, 0, 6)) } };
        if (Focus.On) body.Children.Add(Row("Focus", ControlPanel.Clock(Focus.Left) + (Focus.Paused ? " left, paused" : " left"), "End", Focus.Stop)); body.Children.Add(Bridge.Post is { } p ? Row("The Pebblewick Post", p, "Read", Companion.OpenPost) : Row("The Pebblewick Post", Bridge.Has("pebblewick") ? "Today's edition has not come yet" : "Pebblewick is not connected", null, null));
        body.Children.Add(Ui.Note("Windows only shares other apps' notifications with packaged apps, so they stay in Windows' own centre.")); var link = Ui.Pill("Windows notifications ↗", () => { CloseActive(false); Catalog.OpenSettings("notifications"); }); link.Margin = new(0, 10, 0, 0); body.Children.Add(link); return Scroll(body);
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
            ControlPanel.For(s).Toggle(false); await Wait(1100); ControlPanel.For(s).Toggle(true); await Wait(1300); Panel.CloseActive(); await Wait(400); FinishPanel.For(s).Launch(); foreach (var f in new[] { "Rose", "Lagoon", "Crystal", finish }) { Store.Preview(v => v with { Finish = f }); ((Panel)FinishPanel.For(s)).Rebuild(); await Wait(850); } Panel.CloseActive();
            await Wait(300); DevicesPanel.For(s).Launch(); await Wait(1500); SpacesPanel.For(s).Launch(); await Wait(1500); Panel.CloseActive();
        }
        catch (OperationCanceledException) { }
        finally { run = null; dock.Pretend(null); if (Store.Now.Finish != finish) Store.Preview(v => v with { Finish = finish }); Panel.CloseActive(); shell.Refresh(); }
    }
}
