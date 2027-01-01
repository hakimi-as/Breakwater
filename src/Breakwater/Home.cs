using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes; using Path = System.IO.Path;
namespace Breakwater;

/// <summary>What a read command does. Everything here is also a button somewhere; power is not among them.</summary>
static class Runner
{
    /// <summary>What an app plays, by its name.</summary>
    public static Session[] Heard(string app) => Commands.Named(Audio.Sessions, x => x.Name, app);
    /// <summary>What to say, and what to choose from when it could mean several things.</summary>
    public static async Task<(string say, (string name, Action go)[] choose)> Run(Order o, Screen32 s)
    {
        if (o.Error != null) return (o.Error, []); void Page(string id) => App.Shell?.NotchOn(s)?.Go(id); switch (o.Verb)
        {
            case "volume": { var r = Audio.Output; return !r.Ok ? (r.Reason!, []) : await Audio.SetVolume(false, r.Target, o.Number / 100.0) ? ($"{Lang.S("Volume")} {o.Number}%", []) : ("Windows did not change the volume.", []); }
            case "light": { var r = Brightness.Now; return !r.Ok ? (r.Reason!, []) : await Brightness.Set(r.Target, o.Number / 100.0) ? ($"{Lang.S("Brightness")} {o.Number}%", []) : ("Windows did not change the brightness.", []); }
            case "power": return PowerMode.Now < 0 ? ("This power plan has no modes.", []) : await Task.Run(() => PowerMode.Set(o.Number)) ? (Lang.S(PowerMode.All[o.Number].name), []) : ("Windows did not change the power mode.", []);
            case "mute": { var a = Heard(o.Text); if (a.Length == 0) return ($"“{o.Text}” is not playing any sound.", []); bool ok = true; foreach (var x in a) ok &= await Audio.SetSession(x.Key, null, o.Number == 1); return ok ? ($"{a[0].Name}: {Lang.S(o.Number == 1 ? "Muted" : "Sound on")}", []) : ("Windows did not change the volume.", []); }
            case "focus": Focus.Start(o.Number); return ($"{o.Number} {Lang.S("minutes of focus started.")}", []);
            case "prayer": Page("prayer"); return ("", []); case "capture": Page("capture"); return ("", []);
            case "open": { var a = Commands.Named(Catalog.Apps, x => x.Name, o.Text); async void Open(AppInfo x) { if (await Catalog.Launch(x.Target) is { } why) App.Fail($"{x.Name} did not open. {why}"); } if (a.Length == 0) return ($"No installed app is called “{o.Text}”.", []); if (a.Length == 1) { Open(a[0]); return ($"{Lang.S("Opening")} {a[0].Name}…", []); } return ("Which one?", [.. a.Select(x => (x.Name, (Action)(() => Open(x))))]); }
            default: { var outs = Devices.All.Where(d => d.Output).ToArray(); var a = o.Text.ToLowerInvariant() is "headphones" or "headset" or "fon kepala" ? outs.Where(d => DevicesPanel.Glyph(d.Kind) is "phones" or "pods").ToArray() : Commands.Named(outs, d => d.Name, o.Text); if (a.Length == 0) return ($"No output is called “{o.Text}”.", []); if (a.Length > 1) return ("Which one?", [.. a.Select(d => (DevicesPanel.Called(d), (Action)(() => Pages.Route(d))))]); return (Pages.Route(a[0]), []); }
        }
    }
}

static partial class Pages
{
    static readonly HashSet<string> eleven = ["turntable", "sing", "land", "pair", "home", "boards", "widgets", "organize", "planner", "clocks", "photos", "audio", "commands", "alert", "studio", "dock", "capture", "shot", "drop", "game", "hud", "summary"];
    static readonly Dictionary<string, Func<Notch, PageView>> twelve = new() { ["music"] = Player_, ["weather"] = Forecast, ["timer"] = Session_, ["more"] = Explore, ["bin"] = n => Stored(n, Bin(n), 0), ["clips"] = n => Stored(n, Clip(n), 1), ["prayer"] = n => { var v = Pray(n); ((StackPanel)v.View).Children.Insert(1, Gap(Two(n, 2), 12)); return v; }, ["calendar"] = n => { var v = Calendar(n); ((StackPanel)v.View).Children.Insert(1, Gap(Two(n, 1), 12)); return v; } };
    public static bool Eleven(string id) => eleven.Contains(id); public static string New(string id) => id == "spaces" || all.ContainsKey(id) ? id : "home"; public static bool Thin(string id) => id is "alert" or "hud"; public static double Across(string id) => id == "home" ? 640 : Thin(id) ? 482 : id == "music" ? 560 : id == "sing" ? 512 : id == "land" ? 440 : 466;

    // ------------------------------------------------------------ pieces
    static T Gap<T>(T e, double top) where T : FrameworkElement { e.Margin = new(e.Margin.Left, top, e.Margin.Right, e.Margin.Bottom); return e; }
    public static Border Seg(string[] names, int at, Action<int> pick) { var g = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 }; for (int i = 0; i < names.Length; i++) { int j = i; var t = Ui.Text(names[i], 12, 450); if (i != at) t.Foreground = Ui.B("#babac0"); var b = Ui.Button(t, names[i] + (i == at ? ", selected" : ""), () => pick(j), i == at ? "#ffffff21" : null, 9, new(4, 0, 4, 0)); b.Height = 28; g.Children.Add(b); } return new() { Background = Ui.B("#ffffff0d"), CornerRadius = new(12), Padding = new(3), Child = g }; }
    static Button Cta(string text, Action go, string? icon = null, bool light = false) { var t = Ui.Text(text, 13, 600); var b = Ui.Button(icon == null ? t : Ui.Row(7, Ui.Icon(icon, 16), t), text, go, light ? "#ffffff14" : "#f3f4f6", 14, new(12, 0, 12, 0)); b.Height = 38; if (!light) { b.Foreground = Ui.B("#101013"); Ui.SetHover(b, Ui.B("#dadade")); } return b; }
    static Button Soft(string icon, string name, Action go) => Hover_(Tiles.Round(icon, name, go, 32, "#ffffff1a")); static Button Hover_(Button b) { Ui.SetHover(b, Ui.B("#ffffff14")); return b; }
    static Border Panel_(UIElement e, double pad = 14) => new() { Child = e, Padding = new(pad), CornerRadius = new(16), Background = Ui.B("#ffffff0f") };
    /// <summary>A row with a picture, a title, a quieter line and something at its end.</summary>
    static Button Line_(string icon, string title, string sub, UIElement? end, Action go, bool data = false) { var a = data ? Ui.Data(title, 14) : Ui.Text(title, 14); FrameworkElement words = sub == "" ? a : Ui.Column(1, a, Ui.Data(Lang.S(sub), 12, 400, .74)); words.VerticalAlignment = VerticalAlignment.Center; words.Margin = new(12, 0, 10, 0); var i = Ui.Icon(icon, 18); DockPanel.SetDock(i, Dock.Left); end ??= Ui.Icon("right", 14, Ui.B("#96969f")); DockPanel.SetDock(end, Dock.Right); var b = Ui.Button(new DockPanel { Children = { i, end, words } }, $"{Lang.S(title)}{(sub == "" ? "" : ", " + Lang.S(sub))}{(end is TextBlock { Text: var s } ? ", " + s : "")}", go, null, 10, new(6, 4, 6, 4)); b.MinHeight = 48; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; return b; }
    static FrameworkElement Lines(params UIElement[] rows) { var s = new StackPanel(); foreach (var r in rows) { if (s.Children.Count > 0) s.Children.Add(new Border { Height = 1, Margin = new(36, 0, 6, 0), Background = Ui.B("#ffffff14"), SnapsToDevicePixels = true }); s.Children.Add(r); } return s; }
    static FrameworkElement Range(string name, double v, double a, double b, Func<double, string> say, Action<double> set, Action? begin = null) { var t = Ui.Data(say(v), 12, 450, .85); t.TextAlignment = TextAlignment.Right; var s = Ui.Slider(name, v, x => { t.Text = say(x); set(x); }, a, b); if (begin != null) { s.PreviewMouseLeftButtonDown += (_, _) => begin(); s.PreviewKeyDown += (_, e) => { if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End && !e.IsRepeat) begin(); }; } s.Tag = null; var g = new Grid { Height = 31, ColumnDefinitions = { new() { Width = new(92) }, new(), new() { Width = new(50) } } }; Grid.SetColumn(s, 1); Grid.SetColumn(t, 2); g.Children.Add(Ui.Text(name, 12.5)); g.Children.Add(s); g.Children.Add(t); return g; }
    static Grid Equal(params UIElement[] e) { var g = Ui.Grid(e.Length, 7, e); return g; }
    /// <summary>A ring that is part full, from the top round.</summary>
    public static (FrameworkElement view, Action<double> set) Ring(double size, double thick, Brush ink, UIElement? inside)
    {
        double r = size / 2 - thick / 2, c = size / 2; var on = new System.Windows.Shapes.Path { Stroke = ink, StrokeThickness = thick }; void Set(double f) { f = M.Clamp(f); if (f >= .9999) { on.Data = new EllipseGeometry(new(c, c), r, r); return; } double a = f * Math.PI * 2; var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new(c, c - r), false, false); if (f > .001) o.ArcTo(new(c + r * Math.Sin(a), c - r * Math.Cos(a)), new(r, r), 0, f > .5, SweepDirection.Clockwise, true, false); } g.Freeze(); on.Data = g; } Set(1);
        var all = new Grid { Width = size, Height = size, Children = { new Ellipse { Fill = Ui.B("#162220"), Stroke = Ui.B("#ffffff14"), StrokeThickness = thick }, on } }; if (inside != null) all.Children.Add(inside); all.Tag = inside; return (all, Set);
    }
    /// <summary>A small button that steps back until the pointer or the keyboard is on it.</summary>
    static void Quiet(Button b)
    {
        void To(double o) => b.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(o, TimeSpan.FromMilliseconds(110))); b.Opacity = .55;
        b.MouseEnter += (_, _) => To(.92); b.MouseLeave += (_, _) => To(b.IsKeyboardFocused ? .92 : .55); b.GotKeyboardFocus += (_, _) => To(.92); b.LostKeyboardFocus += (_, _) => To(b.IsMouseOver ? .92 : .55);
    }
    static void Set(Notch n, Func<Settings, Settings> f) { Store.Set(f); n.Rebuild(); }

    // ------------------------------------------------------------ home
    static PageView Home(Notch n)
    {
        var s = Store.Now; int at = s.NotchSpace; var ticks = new List<Action>(); FrameworkElement? art = null; var holds = new List<Func<bool>>(); var cards = new Dictionary<string, FrameworkElement>(); var name = Ui.Text(Boards.Names[at], 17, 600); AutomationProperties.SetHeadingLevel(name, AutomationHeadingLevel.Level1);
        var space = Ui.Button(Ui.Row(8, Ui.Icon(Boards.Icons[at], 20), name, Ui.Icon("down", 12)), Lang.S(Boards.Names[at]) + ", " + Lang.S("change workspace"), () => n.Go("boards"), null, 16, new(1, 0, 8, 0)); space.Height = 33; space.HorizontalAlignment = HorizontalAlignment.Left; var bar = Ui.Sides(space, Ui.Row(8, Soft("spot", "Commands", () => n.Go("commands")), Soft("layout", "Edit your layout", () => n.Go("widgets")))); bar.Height = 40; var top = Ui.Column(0, bar); top.Margin = new(0, 0, 0, 10);
        Button Grip(int id) { var grip = Tiles.Round("pull", $"{Lang.S("Pull onto desktop")}: {Lang.S(Boards.Widgets[id])}", () => { Widgets.Pull(id, n.Screen); n.Shut(false); }, 28, null, 15); Quiet(grip); Widgets.Grab(grip, () => new Widget(new(id, n.Screen.Name, 0, 0, false), n.Screen), n); Asks(grip, grip, id); return grip; }
        FrameworkElement Slot(int id) { if (Widgets.Where(id) is not Berth.Home and var berth) return Away(id, berth, id == 0 ? 36 : 100); if (id == 0) { var (hero, move, a, hold) = Song(n, Grip(0), n.Fresh); (art, cards["music"]) = (a, hero); ticks.Add(move); holds.Add(hold); return hero; } var (v, tick) = Reading(n, id, Grip(id)); Asks(v, null, id); cards.TryAdd(Tiles.Opens[id], v); ticks.Add(tick); return v; }
        // The other button of the mouse, and Shift F10 on the grip, ask where it should stand.
        void Asks(FrameworkElement e, UIElement? key, int id) { void Ask() { if (Compact.Takes(id)) PlacePanel.Show(n.Screen, id, n.Screen.Bounds.W / n.Screen.Scale / 2, 60); } if (key == null) e.MouseRightButtonUp += (_, a) => { a.Handled = true; Ask(); }; else key.KeyDown += (_, a) => { if (a.Key == Key.Apps || (a.Key == Key.System ? a.SystemKey : a.Key) == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift) { a.Handled = true; Ask(); } }; }
        // The song, and under it the two widgets of the workspace. The timer joins them only while it runs.
        int a1 = s.NotchSlots[at * 2], b1 = s.NotchSlots[at * 2 + 1]; bool pair = at == 0 && s.ShowPair && !Scenes.Private; var row = new List<FrameworkElement>(); if (a1 >= 0) row.Add(Slot(a1)); if (pair) row.Add(Paired(n)); else if (b1 >= 0) row.Add(Slot(b1)); if (row.Count == 0 || Focus.On && a1 != 4 && (pair || b1 != 4)) row.Add(Slot(4));
        var middle = Ui.Column(12, Slot(0), Columns([.. row]));
        UIElement Rib(string id, string icon, string t) { var b = Ui.Button(Ui.Row(7, Ui.Icon(icon, 17), Ui.Text(t, 13, 600)), t, () => { if (id == "controls") { n.Shut(false); ControlPanel.For(n.Screen).Toggle(false); } else n.Go(id); }, null, 10, new(2, 0, 2, 0)); b.Height = 40; b.Foreground = Ui.B("#ffffffb3"); Ui.SetHover(b, Brushes.Transparent); void Lit() => b.Foreground = Ui.B(b.IsMouseOver || b.IsKeyboardFocused ? "#ffffff" : "#ffffffb3"); b.MouseEnter += (_, _) => Lit(); b.MouseLeave += (_, _) => Lit(); b.GotKeyboardFocus += (_, _) => Lit(); b.LostKeyboardFocus += (_, _) => Lit(); return b; } var ribs = Ui.Grid(5, 4, Rib("audio", "phones", "Devices"), Rib("bin", "box", "Shelf"), Rib("capture", "shot", "Capture"), Rib("controls", "tune", "Controls"), Rib("more", "grid", "All tools")); ribs.Margin = new(-6, 12, -6, -4); var low = Ui.Column(0, ribs);
        return new(Ui.Column(0, top, middle, low), () => { foreach (var t in ticks) t(); }, () => { var x = Store.Now; int i = x.NotchSpace, p = x.NotchSlots[i * 2], q = x.NotchSlots[i * 2 + 1]; return $"{i}|{p}|{q}|{x.ShowPair}|{Scenes.Private}|{AppPair.CanUndo}|{string.Join(",", x.WidgetsOut.Select(w => w.Id))}|{string.Join(",", x.WidgetsDocked)}|{Tiles.Key(0)}|{Tiles.Key(p)}{(p is 2 or 3 or 6 or 8 ? Tiles.Say(p) : "")}|{Tiles.Key(q)}{(q is 2 or 3 or 6 or 8 ? Tiles.Say(q) : "")}|{Focus.On}{Focus.Paused}"; }, Holds: () => holds.Any(h => h()), Art: art, First: space, Cards: cards, Parts: [top, middle, low]);
    }
    static FrameworkElement Center(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }
    static PageView Boards_(Notch n)
    {
        var s = Store.Now; string Of(int i) => string.Join("  ·  ", new[] { 0, s.NotchSlots[i * 2], s.NotchSlots[i * 2 + 1] }.Where(w => w >= 0).Select(w => Lang.S(Boards.Widgets[w]))); var rows = Boards.Names.Select((x, i) => (UIElement)Line_(Boards.Icons[i], x, Of(i), i == s.NotchSpace ? Ui.Icon("check", 16) : null, () => { Store.Set(o => o with { NotchFollow = false, NotchSpace = i }); n.Go("home"); })).Append(Line_("repeat", "Follow foreground app", "By the program names in Settings", Dim(s.NotchFollow ? "On" : "Off"), () => Set(n, o => o with { NotchFollow = !o.NotchFollow }))).ToArray(); return new(Ui.Column(8, Head(n, "Workspaces", ""), Lines(rows)), null, () => $"{Store.Now.NotchSpace}{Store.Now.NotchFollow}");
    }
    static PageView Gallery(Notch n)
    {
        var s = Store.Now; int at = s.NotchSpace; var tiles = Ui.Grid(3, 7, [.. Boards.Widgets.Select((w, i) => { bool on = Widgets.Where(i) != Berth.Home; var label = Ui.Row(5, Ui.Text(w, 12)); if (on) label.Children.Add(Ui.Icon("check", 12, Tiles.Mint)); label.HorizontalAlignment = HorizontalAlignment.Center; if (on) ((FrameworkElement)label.Children[1]).Margin = new(5, 0, 0, 0); var b = Ui.Button(Ui.Column(6, Center(Ui.Icon(Boards.Glyphs[i], 21)), label), $"{Lang.S(w)}: {Lang.S(on ? "bring back from the desktop" : "put on the desktop")}", () => { if (on) Widgets.Return(i); else Widgets.Pull(i, n.Screen); n.Rebuild(); }, "#ffffff11", 15, new(0)); b.Height = 64; return (UIElement)b; })]);
        string[] of = [.. Boards.Widgets.Skip(1).Select(Lang.S), Lang.S("Hide")]; UIElement Pick(int slot) { int now = s.NotchSlots[at * 2 + slot]; return Choice(slot == 0 ? "First slot" : "Second slot", of, now < 0 ? 14 : now - 1, k => n.Win.Dispatcher.BeginInvoke(() => Set(n, o => o with { NotchSlots = Boards.Put(o.NotchSlots, at, slot, k == 14 ? -1 : k + 1), PairOnHome = at == 0 && slot == 1 ? false : o.PairOnHome })), n); }
        var back = Cta("Return all widgets", Widgets.ReturnAll, "backin", true); back.IsEnabled = s.WidgetsOut.Length + s.WidgetsDocked.Length > 0; var arrange = Tiles.Round("repeat", "Arrange", () => n.Go("organize", "widgets")); return new(Ui.Column(9, Head(n, "Live widgets", "", Cta("Done", () => n.Go("home"))), Say("Choose a widget to put it on your desktop, or drag it there or onto the dock. The two lists change this workspace."), tiles, Ui.Sides(Ui.Row(5, Ui.Text(Boards.Names[at], 13.5, 650), Ui.Text("layout", 13.5, 650)), arrange), Equal(Pick(0), Pick(1)), back), null, () => $"{Store.Now.NotchSpace}{string.Join(",", Store.Now.NotchSlots)}{string.Join(",", Store.Now.WidgetsOut.Select(w => w.Id))}{string.Join(",", Store.Now.WidgetsDocked)}");
    }
    static PageView Arrange(Notch n)
    {
        int at = Store.Now.NotchSpace; void Flip() => Set(n, o => o with { NotchSlots = Boards.Swap(o.NotchSlots, at) }); var rows = new StackPanel(); for (int i = 0; i < 2; i++) { int j = i, id = Store.Now.NotchSlots[at * 2 + i]; var p = Panel_(Ui.Sides(Ui.Row(12, Ui.Icon(id < 0 ? "close" : Boards.Glyphs[id], 18), Ui.Text(id < 0 ? "Hidden" : Boards.Widgets[id], 13.5)), Soft(i == 0 ? "down" : "up", i == 0 ? "Move down" : "Move up", Flip)), 11); p.Margin = new(0, i * 9, 0, 0); p.Cursor = Cursors.SizeNS; p.AllowDrop = true; Point from = default; p.PreviewMouseLeftButtonDown += (_, e) => from = e.GetPosition(p); p.PreviewMouseMove += (_, e) => { if (e.LeftButton != MouseButtonState.Pressed || Math.Abs(e.GetPosition(p).Y - from.Y) < 7) return; n.Busy = true; try { DragDrop.DoDragDrop(p, new DataObject("Breakwater.Slot", j), DragDropEffects.Move); } finally { n.Busy = false; } }; p.DragOver += (_, e) => { if (e.Data.GetDataPresent("Breakwater.Slot")) { e.Effects = DragDropEffects.Move; e.Handled = true; } }; p.Drop += (_, e) => { if (e.Data.GetData("Breakwater.Slot") is int f && f != j) { e.Handled = true; n.Win.Dispatcher.BeginInvoke(Flip); } }; rows.Children.Add(p); }
        return new(Ui.Column(12, Head(n, "Arrange Home", "", Cta("Done", () => n.Go("home"))), Say("Drag a row to change the order, or use the arrows."), rows, Cta("Choose widgets", () => n.Go("widgets"), "layout", true)), null, () => string.Join(",", Store.Now.NotchSlots));
    }
    static PageView Explore(Notch n)
    {
        UIElement T(string id, string icon, string t, Action? go = null) { var b = Ui.Button(Ui.Column(6, Center(Ui.Icon(icon, 21)), Center(Ui.Text(t, 12))), t, go ?? (() => n.Go(id, "more")), "#ffffff11", 15, new(0)); b.Height = 64; return b; } void Away(Action a) { n.Shut(false); a(); } return new(Ui.Column(12, Head(n, "All tools", ""), Tall(Ui.Grid(3, 7, T("boards", "layout", "Spaces"), T("widgets", "grid", "Widgets"), T("audio", "phones", "Audio"), T("commands", "cmd", "Commands"), T("planner", "date", "Planner"), T("clips", "copy", "Clipboard"), T("today", "check", "Tasks"), T("note", "note", "Notes"), T("weather", "sun", "Weather"), T("timer", "timer", "Focus"), T("game", "game", "Gaming"), T("", "moon", "Standby", () => Away(() => Standby.Show(n.Screen))), T("tools", "calc", "Tools"), T("", "win", "Start", () => Away(() => StartPanel.For(n.Screen).Launch())), T("studio", "tune", "Studio"), T("pair", "stack", "Saved pair"), T("prayer", "moon", "Prayer"), T("drop", "phone", "Drop"), T("alert", "bell", "Alerts"), T("device", "phones", "Device card"), T("call", "mic", "Microphone"), T("prefs", "settings", "Notch settings")), Math.Min(405, Math.Max(90, Notch.PageHeight(n.Screen) - 145))), Lines(Line_("desk", "Activities", "", null, () => n.Go("activities", "more")), Line_("bell", "Notices of this session", "", null, () => n.Go("message", "more")))), null, () => "more");
    }

    // ------------------------------------------------------------ music
    /// <summary>The player was opened from a line of lyrics, and shows them without changing the look that was picked.</summary>
    public static bool Verses;
    static readonly string[] looks = ["Essential", "Cover", "Vinyl", "Cassette", "Lyrics"];
    static PageView Player_(Notch n)
    {
        int look = Verses ? 4 : Store.Now.NotchLook; var side = Ui.Row(6, Replay.Can ? Soft("replay", "Replay 12 seconds", Replay.Go) : new Border(), Tiles.Round("phones", "Output and mixer", () => n.Go("audio", "music"))); Button? pull = null; if (!Widgets.Out(0)) { pull = Soft("pull", "Pull onto desktop", () => { Widgets.Pull(0, n.Screen); n.Shut(false); }); Widgets.Grab(pull, () => new Widget(new(0, n.Screen.Name, 0, 0, false), n.Screen), n); side.Children.Add(pull); pull.Margin = new(6, 0, 0, 0); } else side.Children.Add(Gap(Soft("backin", "Bring back", () => Widgets.Return(0)), 0));
        string Key() => $"{Tiles.Key(0)}{Verses}{Store.Now.NotchLook}{Store.Now.NotchLyrics}{(Media.Now is { } on ? Lyrics.For(on).Length : 0)}{string.Join("|", Media.Players)}{Widgets.Out(0)}{Replay.Can}"; if (Media.Now is not { } t) { var none = new PageView(Ui.Column(12, Head(n, "Now playing", "", side), Panel_(Ui.Column(8, Say(Media.Reason ?? "Nothing is playing."), Say("Open your music app to get started.")))), Key: Key); var empty = (Border)((StackPanel)none.View).Children[1]; empty.Tag = empty.Child; return none with { Hero = empty }; }
        FrameworkElement? pic = null, art = null; Action? sing = null; switch (look) { case 1: { var c = Ui.Cover(t.Art, 208, 8); art = c; pic = c; break; } case 2: { var (v, a) = Sleeve(t, 192, n.Fresh); (pic, art) = (v, a); break; } case 3: pic = Tiles.Tape(t); pic.Margin = new(0, 10, 0, 23); break; case 4: (pic, sing) = Words(n, t); if (sing != null) pic = new Border { Height = 185, Child = pic, Padding = new(0, 38, 0, 0) }; break; } if (pic != null && look is > 0 and < 4) pic.HorizontalAlignment = HorizontalAlignment.Center;
        if (pic != null && look is 1 or 2)
        {
            var flip = Ui.Button(pic, look == 1 ? "Show vinyl" : "Show cover",
                () => Set(n, s => s with { NotchLook = look == 1 ? 2 : 1 }), null, 8, new(0));
            flip.HorizontalAlignment = HorizontalAlignment.Left;
            Ui.SetHover(flip, Brushes.Transparent);
            pic = flip;
        }
        var mini = Ui.Cover(t.Art, 43, 10); art ??= mini; if (art is Border face) { Replay.Wear(face); Notch.Middle(face); } var wave = new Border { Child = (UIElement)Notch.Waves(t), VerticalAlignment = VerticalAlignment.Center, Margin = new(10, 0, 0, 0) }; var words = Ui.Column(0, Ui.Data(t.Title, 23, 600), Ui.Data(t.Artist, 13, 400, .8)); words.Margin = new(10, 0, 0, 0); words.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(mini, Dock.Left); DockPanel.SetDock(wave, Dock.Right); var (seek, tick, held) = Tiles.Seek(); var keys = Tiles.Keys(t, 24, 48, 18, "#ffffff"); if (keys.Children[1] is Button mid) { mid.Foreground = Ui.B("#101013"); Ui.SetHover(mid, Ui.B("#dadade")); } keys.HorizontalAlignment = HorizontalAlignment.Center; keys.Margin = new(0, 4, 0, 0);
        FrameworkElement inside; if (pic != null && look is 1 or 2 or 3)
        {
            // The sleeve, the record or the tape on the left; the song and its controls beside it.
            var big = Ui.Data(t.Title, Fit(t.Title, 236, 28, 19), 600); big.Foreground = Ui.B("#f6f5f0"); big.TextWrapping = TextWrapping.Wrap; big.MaxHeight = 72; big.TextTrimming = TextTrimming.CharacterEllipsis; var who = Ui.Data(t.Artist, 15); who.Foreground = Ui.B("#caced3"); who.TextTrimming = TextTrimming.CharacterEllipsis; wave.HorizontalAlignment = HorizontalAlignment.Left; wave.Margin = new(0, 8, 0, 0); var say = Ui.Column(3, big, who, wave); say.VerticalAlignment = VerticalAlignment.Center;
            var foot = Ui.Column(0, keys, Gap(seek, 6)); DockPanel.SetDock(foot, Dock.Bottom); pic.Margin = new(0); pic.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(pic, Dock.Left); inside = new DockPanel { MinHeight = 212, Margin = new(0, 6, 0, 6), Children = { pic, new DockPanel { Margin = new(26, 0, 0, 0), Children = { foot, say } } } };
        }
        else { var stack = new StackPanel { Margin = new(0, 4, 0, 4) }; if (pic != null) stack.Children.Add(pic); stack.Children.Add(new DockPanel { Children = { mini, wave, words } }); stack.Children.Add(Gap(seek, 15)); stack.Children.Add(keys); inside = stack; }
        var box = new Grid { Children = { inside }, Tag = inside }; var all = Ui.Column(11, Gap(Head(n, "Now playing", "", side), 0), box); if (Media.Players is { Length: > 1 } many) all.Children.Add(Gap(Choice("Player", many.Select(Media.Name), Array.IndexOf(many, t.AppId), i => Media.Choose(many[i]), n), 9)); all.Children.Add(Gap(Seg(looks, look, i => { Verses = false; Set(n, o => o with { NotchLook = i }); }), 11));
        return new(Tall(all, Notch.PageHeight(n.Screen)), () => { tick(); sing?.Invoke(); }, Key, Holds: held, Art: art, Hero: box);
    }

    // ------------------------------------------------------------ focus
    static readonly string[] kinds = ["Focus", "Short break", "Long break", "Stopwatch"]; static bool watch, every;
    static bool fit;
    /// <summary>A session that ends five minutes before the next thing with a time. Nothing starts by itself, and the usual length stays as it is.</summary>
    static FrameworkElement Free(Notch n, Action<double> ring, TextBlock time, TextBlock state)
    {
        var row = Line_("date", "Use free time", "From your planner and prayer times", Ui.Icon(fit ? "up" : "down", 14), () => { fit = !fit; n.Rebuild(); n.Restyle(); }); if (!fit) return Lines(row);
        var now = DateTimeOffset.Now; if (FreeTime.Next(now) is not { } next) { fit = false; return Ui.Column(4, Lines(row), Say("Your schedule is clear.")); }
        var (free, fits) = FreeTime.Plan(now, next.at); string what = Scenes.Private && !next.prayer ? Lang.S("your next event") : next.name, span = free >= 120 ? $"{free / 60} h {free % 60} min" : $"{free} min"; var big = Ui.Data($"{span} {Lang.S("free")}", 24, 600); var sub = Ui.Data($"{Lang.S("Until")} {what}, {next.at.ToLocalTime():t}", 13, 400, .74); if (fits == 0) return Ui.Column(8, Lines(row), Panel_(Ui.Column(4, big, sub, Gap(Say("Not enough time before it."), 6))));
        time.Text = $"{fits}:00"; state.Text = Lang.S("Fits"); double to = fits / (double)FreeTime.Most; if (Comfort.Still) ring(to); else { var s = new Spring(1); s.Target = to; ring(1); Frame.Run((dt, _) => { bool m = s.Step(dt, 23, .91, .002); ring(s.X); return m && fit; }); }
        return Ui.Column(8, Lines(row), Panel_(Ui.Column(4, big, sub, Gap(Cta(string.Format(Lang.S("Start {0} minutes"), fits), () => { fit = false; Focus.Start(fits); n.Rebuild(); }), 8))));
    }
    static PageView Session_(Notch n)
    {
        int at = watch ? 3 : Focus.Kind; var state = Dim("", 12); state.HorizontalAlignment = HorizontalAlignment.Center; var time = Ui.Data("", 32, 640); time.HorizontalAlignment = HorizontalAlignment.Center; System.Windows.Documents.Typography.SetNumeralAlignment(time, FontNumeralAlignment.Tabular); var ring = Ring(163, 4, Ui.B("#9be5d6"), Center(Ui.Column(2, state, time))); ring.view.Margin = new(0, 15, 0, 15); ring.view.HorizontalAlignment = HorizontalAlignment.Center; Twice(ring.view); void Twice(FrameworkElement on) => on.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2 && !watch) { e.Handled = true; Focus.More(5); n.Rebuild(); } };
        var grip = Widgets.Where(4) != Berth.Home ? Soft("backin", "Bring back", () => Widgets.Return(4)) : Soft("pull", "Pull onto desktop", () => { Widgets.Pull(4, n.Screen); n.Shut(false); }); if (Widgets.Where(4) == Berth.Home) Widgets.Grab(grip, () => new Widget(new(4, n.Screen.Name, 0, 0, false), n.Screen), n); bool runs = watch ? Stopwatch11.On : Focus.On && !Focus.Paused, live = watch ? Stopwatch11.Elapsed > TimeSpan.Zero : Focus.On; if (!live) every = false;
        void Toggle() { if (watch) Stopwatch11.Toggle(); else Tiles.Toggle(); n.Rebuild(); } void End() { if (watch) Stopwatch11.Reset(); else Focus.Stop(); n.Rebuild(); }
        FrameworkElement hero = ring.view; var part = ring.set; PageView View(UIElement all) => new(all, () => { if (fit) return; state.Text = Lang.S(watch ? "Elapsed" : Focus.On ? Focus.Paused ? "Paused" : "In progress" : "Ready"); time.Text = watch ? ControlPanel.Clock(Stopwatch11.Elapsed) : Tiles.Time(Focus.Left); part(watch ? 1 : Focus.On ? Focus.Left / Focus.Length : 1); }, () => $"{watch}{every}{Focus.Kind}{Focus.On}{Focus.Paused}{Stopwatch11.On}{Stopwatch11.Elapsed > TimeSpan.Zero}{Widgets.Out(4)}{fit}{(fit ? DateTime.Now.Minute : 0)}", Holds: () => Mouse.Captured is System.Windows.Controls.Primitives.Thumb, Hero: hero);
        // While one runs there is only the time and what can be done to it. The rest is one press away.
        if (live && !every) { fit = false; ((System.Windows.Controls.Panel)state.Parent).Children.Clear(); time.FontSize = 64; time.FontWeight = FontWeights.SemiBold; time.LineHeight = 72; time.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; state.FontSize = 13; var done = new Border { Height = 3, CornerRadius = new(1.5), Background = Ui.B(Token.Amber), HorizontalAlignment = HorizontalAlignment.Left }; var track = new Border { Width = 240, Height = 3, CornerRadius = new(1.5), Background = Ui.B("#ffffff24"), Child = done, Margin = new(0, 14, 0, 0) }; part = v => done.Width = 240 * M.Clamp(v); var face = Ui.Column(0, time, state, track); face.VerticalAlignment = VerticalAlignment.Center; face.HorizontalAlignment = HorizontalAlignment.Center; hero = new Grid { Height = 150, Background = Brushes.Transparent, Children = { face }, Tag = face }; Twice(hero); var keys = watch ? Equal(Cta("Reset", End, null, true), Cta(runs ? "Pause" : "Start", Toggle)) : Equal(Cta("Stop", End, null, true), Cta("+5 min", () => { Focus.More(5); n.Rebuild(); }, null, true), Cta(runs ? "Pause" : "Start", Toggle)); return View(Ui.Column(9, Head(n, kinds[at], "", Ui.Row(6, Soft("dots", "All timers", () => { every = true; n.Rebuild(); }), grip)), hero, keys)); }
        var body = Ui.Column(9, Head(n, "Focus", "", grip), Seg(kinds, at, i => { watch = i == 3; if (i < 3 && i != Focus.Kind) Focus.Choose(i); n.Rebuild(); }), ring.view); if (!watch && Focus.Kind == 0 && !Focus.On) body.Children.Add(Gap(Seg(["5 min", "25 min", "50 min"], Array.IndexOf(new[] { 5, 25, 50 }, Store.Now.FocusMinutes), i => Set(n, o => o with { FocusMinutes = new[] { 5, 25, 50 }[i] })), 9));
        if (!watch && Focus.Kind == 0 && !Focus.On) body.Children.Add(Gap(Range("Minutes", Store.Now.FocusMinutes, 1, 90, v => $"{Math.Round(v):0}", v => { int m = (int)Math.Round(v); if (m != Store.Now.FocusMinutes) Store.Set(s => s with { FocusMinutes = m }); }), 9));
        if (!watch && Focus.Kind == 0 && !Focus.On) body.Children.Add(Gap(Free(n, ring.set, time, state), 5)); else fit = false;
        body.Children.Add(Gap(Equal(Cta("Reset", End, "repeat", true), Cta(runs ? "Pause" : "Start", Toggle)), 5)); body.Children.Add(Gap(Say("Only this timer. Your music goes on, and Windows' own Do Not Disturb is not changed."), 9));
        return View(body);
    }

    // ------------------------------------------------------------ the day
    static FrameworkElement Two(Notch n, int at) => Seg(["Day", "Month", "Prayer"], at, i => n.Go(i == 0 ? "planner" : i == 1 ? "calendar" : "prayer")); static int source = -1;
    static PageView Plan(Notch n)
    {
        var list = new StackPanel(); var today = DateTime.Today; string[] ink = ["#ffbe93", "#90baff", "#efae89"], from = ["Your task", "Google", "Outlook"]; foreach (var e in Planner.On(today, source)) list.Children.Add(Agenda(e)); FrameworkElement Agenda(Entry e) { var when = Ui.Data(e.AllDay ? "" : e.When, 12, 500, .74); when.Width = 54; when.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(when, Dock.Left); var accent = new Border { Width = 3, Height = 24, CornerRadius = new(1.5), Background = Ui.B(ink[e.From]), Margin = new(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(accent, Dock.Left); var what = Event(e); what.VerticalAlignment = VerticalAlignment.Center; var row = new DockPanel { MinHeight = 48, Children = { when, accent } }; if (!e.AllDay && e.Start > DateTimeOffset.Now) { var check = Soft("screen", "Desk check for " + e.Title, () => { n.Shut(false); ReadyPanel.Show(n.Screen, e); }); DockPanel.SetDock(check, Dock.Right); row.Children.Add(check); } row.Children.Add(what); return row; } FrameworkElement Event(Entry e) => Ui.Column(1, Ui.Data(e.Title, 14), Ui.Data(e.AllDay ? $"{e.When} · {Lang.S(from[e.From])}" : Lang.S(from[e.From]), 12, 400, .74)); if (list.Children.Count == 0) list.Children.Add(Gap(Say("Your day is clear. A task such as “Call home 18:30” shows up here."), 6));
        var links = Planner.Accounts.Select(a => (UIElement)Line_("date", a.Name, !a.Offered ? "Needs a registration this build does not have" : a.On ? a.Trouble ?? $"{Lang.S("Updated")} {a.Read:t}" : "Read only. Not connected", Dim(!a.Offered ? "Not available" : a.On ? "Disconnect" : "Connect"), async () => { if (!a.Offered) App.Fail($"{a.Name}: Breakwater is not registered with this service yet, so it cannot ask for your events."); else if (a.On) a.Disconnect(); else if (await a.Connect() is { Ok: false, Why: { } why }) App.Fail(why); })); var body = Ui.Column(9, Head(n, "Planner", ""), Two(n, 0)); if (Planner.Accounts.Any(a => a.On)) body.Children.Add(Gap(Seg(["All", "Tasks", "Google", "Outlook"], source + 1, i => { source = i - 1; n.Rebuild(); }), 9)); body.Children.Add(Gap(Panel_(Ui.Column(0, Ui.Data(today.ToString("dddd, d MMMM", Lang.Culture), 24, 600), list)), 9)); body.Children.Add(Lines([Line_("check", "Tasks", "", null, () => n.Go("today", "planner")), .. links]));
        return new(body, null, () => $"{DateTime.Today}{source}{string.Join("|", Planner.On(DateTime.Today, source).Select(e => e.Id + e.Title + e.Start))}{string.Join("|", Planner.Accounts.Select(a => a.On + a.Trouble))}");
    }
    /// <summary>The next hours without rain, and a reminder for when they begin.</summary>
    static FrameworkElement Dry_(Notch n, Weather.Dry d, Weather.Report w)
    {
        var here = DateTimeOffset.UtcNow.ToOffset(w.Offset).DateTime; string T(DateTime t) => (t - here < TimeSpan.FromHours(20) ? "" : t.ToString("ddd ", Lang.Culture)) + t.ToString("t", Lang.Culture); string text = d.Now ? d.Open ? Lang.S("No rain in the forecast") : $"{Lang.S("Dry until")} {T(d.To)}" : d.Open ? $"{Lang.S("Dry from")} {T(d.From)}" : $"{T(d.From)} – {T(d.To)}";
        var words = Ui.Column(2, Ui.Text(d.Now ? "Rain window" : "Next dry hours", 12, 400, .7), Ui.Data(text, 17, 620), Dim("A forecast, by the hour. It can be wrong.", 11.5)); if (d.Now) return Panel_(words);
        return Panel_(Ui.Sides(words, Soft("bell", "Remind me when it should be dry", () => { var id = Guid.NewGuid().ToString("N"); if (Desk.Set(x => x with { Tasks = [.. x.Tasks, new Todo(id, Lang.S("It should be dry now"), Due: new DateTimeOffset(d.From, w.Offset))] })) App.Undoable($"{Lang.S("Reminder set for")} {T(d.From)}", () => Desk.Set(x => x with { Tasks = [.. x.Tasks.Where(t => t.Id != id)] })); else App.Fail("The reminder could not be saved."); })));
    }
    static PageView Forecast(Notch n)
    {
        var v = Sky(n); var body = (StackPanel)v.View; if (Weather.Now is not { } w || Store.Saved.City == null) return v; body.Children.RemoveAt(1); var (tile, _, _, _) = Tiles.Make(1, 146, 18, false, () => { }, null); tile.Cursor = null; body.Children.Insert(1, Gap(tile, 10)); int at = 2; var dry = Weather.Stale || w.All == null ? null : Weather.NextDry(w.All, DateTimeOffset.UtcNow.ToOffset(w.Offset).DateTime);
        if (w.Hours is { Length: > 1 } h) body.Children.Insert(at++, Gap(Panel_(Ui.Grid(Math.Min(6, h.Length), 2, [.. h.Take(6).Select((x, i) => (UIElement)Ui.Column(5, Center(Ui.Data(i == 0 ? Lang.S("Now") : x.At.ToString("HH:mm"), 11.5, 400, .74)), Center(Ui.Icon(x.Code > 2 ? "cloud" : x.At.Hour is < 7 or > 18 ? "moon" : "sun", 18)), Center(Ui.Data(Weather.Degrees(x.Degrees), 13.5, 550)), new Border { Height = 2, CornerRadius = new(1), Margin = new(6, 0, 6, 0), Background = dry is { } d && x.At >= d.From && x.At < d.To ? Ui.B("#ffd08a") : null }))])), 9)); if (dry is { } span) body.Children.Insert(at++, Gap(Dry_(n, span, w), 9)); body.Children.Insert(at, Gap(Dim($"{(Weather.Stale ? "Old: " : "")}{Lang.S("Updated")} {w.At:t} · {Weather.Source}", 11.5), 8)); return v with { Hero = tile };
    }
    static readonly string[] zones = ["Asia/Kuala_Lumpur", "Asia/Singapore", "Asia/Jakarta", "Asia/Tokyo", "Asia/Seoul", "Asia/Shanghai", "Asia/Kolkata", "Asia/Dubai", "Asia/Riyadh", "Europe/Istanbul", "Africa/Cairo", "Europe/Paris", "Europe/Berlin", "Europe/London", "America/Sao_Paulo", "America/New_York", "America/Chicago", "America/Los_Angeles", "Australia/Sydney", "Pacific/Auckland"];
    static PageView Clocks(Notch n)
    {
        var mine = Store.Now.WidgetClocks; var times = new List<(TextBlock t, string z)>(); var rows = mine.Select(z => { var t = Ui.Data("", 13.5, 600); times.Add((t, z)); return (UIElement)Ui.Sides(Pad_(Ui.Row(12, Ui.Icon("clock", 17), Ui.Data(Tiles.City(z), 13.5))), Ui.Row(8, t, Tiles.Round("close", "Remove " + Tiles.City(z), () => Set(n, s => s with { WidgetClocks = [.. s.WidgetClocks.Where(x => x != z)] }), 30, null, 13))); }).ToArray(); var rest = zones.Except(mine).ToArray(); var body = Ui.Column(9, Head(n, "Clocks", ""), Lines(rows)); if (mine.Length < 4) body.Children.Add(Gap(Choice("Add a city", rest.Select(Tiles.City).Prepend(Lang.S("Add a city")), 0, i => { if (i > 0) n.Win.Dispatcher.BeginInvoke(() => Set(n, s => s with { WidgetClocks = [.. s.WidgetClocks, rest[i - 1]] })); }, n), 9));
        var (name, days) = Tiles.Days(); var what = Box("What you wait for", Store.Now.WidgetDay?.Name ?? "", 0, 30); var date = Box("Date", Store.Now.WidgetDay?.At.ToString("d") ?? "", 0, 20); date.Width = 120; void Keep() { if (what.Text.Trim() == "") { Set(n, s => s with { WidgetDay = null }); return; } if (!DateOnly.TryParse(date.Text, out var d) || d < DateOnly.FromDateTime(DateTime.Today)) { App.Notice("Type a day from today on, such as " + DateTime.Today.AddDays(30).ToString("d") + "."); return; } Set(n, s => s with { WidgetDay = new(what.Text.Trim(), d) }); } body.Children.Add(Gap(Panel_(Ui.Column(9, Ui.Data($"{name} · {days} {Lang.S(days == 1 ? "day" : "days")}", 17, 640), Dim("Count down to a day of your own:"), Ui.Sides(Well(what), Ui.Row(8, Well(date), Soft("check", "Keep this day", Keep))))), 9)); return new(body, () => { foreach (var (t, z) in times) t.Text = Tiles.At(z).ToString("ddd ", Lang.Culture) + Tiles.At(z).ToString("t", Lang.Culture); }, () => string.Join(",", Store.Now.WidgetClocks) + Store.Now.WidgetDay); static FrameworkElement Pad_(FrameworkElement e) { e.Height = 44; return e; }
    }
    static PageView Photos(Notch n)
    {
        void Choose() { if (Pick(n, "A photo for the frame", "Pictures|*.jpg;*.jpeg;*.png;*.webp;*.bmp") is { } f) Set(n, s => s with { WidgetPhoto = f }); } var p = Tiles.Photo(); var frame = new Border { Height = 190, CornerRadius = new(14), Background = p == null ? Tiles.Scape() : new ImageBrush(p) { Stretch = Stretch.UniformToFill } }; var rows = new List<UIElement> { Line_("plus", p == null ? "Choose a photo" : "Another photo", "It stays where it is", null, Choose), Line_("pop", Widgets.Out(10) ? "Bring back" : "Add to desktop", "", null, () => { if (Widgets.Out(10)) Widgets.Return(10); else Widgets.Pull(10, n.Screen, true); n.Rebuild(); }) }; if (p != null) rows.Add(Line_("close", "Take the photo out", "", null, () => Set(n, s => s with { WidgetPhoto = null }))); return new(Ui.Column(9, Head(n, "Photo frame", ""), frame, Store.Now.WidgetPhoto != null && p == null ? Say(Scenes.Private ? "Hidden while you present." : "That photo is not there any more.") : new Border(), Lines([.. rows])), null, () => Store.Now.WidgetPhoto + Widgets.Out(10));
    }

    // ------------------------------------------------------------ sound
    /// <summary>Windows gives apps no supported way to change the output, so its own page opens for that. What it answers shows up here by itself.</summary>
    public static string Route(AudioDevice d) { if (d.Default) return $"{DevicesPanel.Called(d)}: {Lang.S("sound goes there already.")}"; if (d.Endpoints.FirstOrDefault(e => e.Render && e.Active) is { } to) { _ = Audio.Use(to); return $"{Lang.S("Sound goes to")} {DevicesPanel.Called(d)}"; } Catalog.OpenSettings("sound"); return $"{Lang.S("Choose it in Windows Sound:")} {DevicesPanel.Called(d)}"; }
    static PageView Turntable(Notch n)
    {
        var stage = new Stage(255) { BorderThickness = new(0), Background = Brushes.Transparent };
        var help = Say("Drag to rotate. This sample does not represent a connected device.");
        var replay = Soft("repeat", "Replay", stage.Spin);
        stage.Failed += _ => { help.Text = Lang.S("The sample could not be loaded."); replay.IsEnabled = false; };
        stage.Demo();
        var card = Panel_(Ui.Column(6, stage, Center(Ui.Text("Tide One", 21, 640)), Center(Dim("Headphone demo"))));
        if (!Comfort.HighContrast)
            card.Background = new RadialGradientBrush(Finish.Css("#536181"), Finish.Css("#1d1d2c"));
        var buttons = Equal(Cta("Rotate left", () => stage.Nudge(-15), null, true),
            Cta("Rotate right", () => stage.Nudge(15), null, true));
        return new(Tall(Ui.Column(12, Head(n, "Headphone demo", "", replay), card, help, buttons), 568), Gone: stage.Stop);
    }

    static PageView Sound(Notch n)
    {
        var o = Audio.Output; var now = Devices.Now; var body = Ui.Column(9, Head(n, "Device Studio", "", Soft("pop", "Device card", () => n.Go("device", "audio")))); var name = Ui.Data(now != null ? DevicesPanel.Called(now) : (o.Ok ? Scenes.Private ? Lang.S("Hidden") : o.Name : Lang.S("No output")), 19, 640); name.TextWrapping = TextWrapping.Wrap; name.MaxHeight = 52; var fact = Ui.Data(!o.Ok ? Lang.S("Connect an audio device in Windows Sound.") : now != null && Devices.BatteryOf(now) is { } p ? $"{Lang.S("Current output")} · {p}%" : Lang.S("Current output"), 12.5); fact.Foreground = Tiles.Mint; var stage = new Stage(146) { Width = 194, Background = Brushes.Transparent, BorderThickness = new(0) };
        var media = now != null && !Scenes.Private && Store.Now.ClipReplay ? Devices.MediaOf(now) : null;
        void Replay() => stage.Show(now?.Kind ?? "Speaker", media, now == null || Scenes.Private ? null : Devices.ModelOf(now));
        Replay();
        var product = Panel_(Ui.Column(3, Center(stage), Center(name), Center(fact)), 10);
        if (!Comfort.HighContrast)
            product.Background = new RadialGradientBrush(Finish.Css("#3a4046"), Finish.Css("#15181c")) { Center = new(.5, .32), RadiusX = .6, RadiusY = .73 };
        body.Children.Add(Gap(product, 9));
        if (!Scenes.Private)
            body.Children.Add(Gap(Line_("repeat", "Headphone demo", "Drag to rotate", null, () => n.Go("turntable", "audio")), 5));
        var calls = Devices.All.FirstOrDefault(d => d.Calls);
        var actions = Ui.Row(5, Soft("phones", "Audio devices", () => { n.Shut(false); DevicesPanel.For(n.Screen).Launch(); }));
        if (!o.Ok) actions.Children.Add(Cta("Windows Sound ↗", () => { n.Shut(false); Catalog.OpenSettings("sound"); }, null, true));
        else if (media != null || stage.Turns) actions.Children.Add(Soft("repeat", "Replay", () => { if (stage.HasClip) stage.Replay(); else if (stage.Turns) stage.Spin(); else Replay(); }));
        var callLabel = Ui.Data(calls == null ? Lang.S("Not reported") : DevicesPanel.Called(calls), 12.5);
        callLabel.MaxWidth = o.Ok ? 215 : 105;
        body.Children.Add(Gap(Ui.Sides(Ui.Row(9, Ui.Text("Calls", 13, 600), callLabel), actions), 6));
        var outs = Devices.All.Where(d => d.Output).Take(5).Select(d => (UIElement)Line_(DevicesPanel.Glyph(d.Kind), DevicesPanel.Called(d), "", d.Default ? Ui.Icon("check", 16) : Dim("Windows Sound ↗"), () => { if (!d.Default) n.Shut(false); App.Notice(Route(d)); }, true)).ToArray(); body.Children.Add(Lines(outs)); var live = new Live(() => Audio.Output, (t, v) => Audio.SetVolume(false, t, v), App.Notice); Slider? main = null; string Pct(double v) => $"{v * 100:0}%"; if (o.Ok) { var r = (Grid)Range("Volume", o.Value, 0, 1, Pct, v => { Activity.Ours(); live.Set(v); }); main = (Slider)r.Children[1]; body.Children.Add(Gap(r, 4)); }
        var apps = new Dictionary<string, Slider>(); foreach (var x in Sessions()) { var key = x.Key; var r = (Grid)Range(x.Name, x.Volume, 0, 1, Pct, v => _ = Audio.SetSession(key, v, null)); apps[key] = (Slider)r.Children[1]; body.Children.Add(r); } var m = Audio.Mic; if (m.Ok) body.Children.Add(Line_("mic", "Microphone", "", Dim(m.Muted ? "Muted" : "On"), () => { var k = Audio.Mic; if (k.Ok) _ = Audio.SetMute(true, k.Target, !k.Muted); })); void Show() { if (main is { } a && !live.Pending) a.Show(Audio.Output.Value); foreach (var x in Audio.Sessions) if (apps.TryGetValue(x.Key, out var a2) && !a2.IsMouseCaptureWithin) a2.Show(x.Volume); } Audio.Changed += Show;
        return new(Tall(body, 560), null, () => $"{Scenes.Private}{Devices.Now?.Key}{(Devices.Now is { } active ? Devices.BatteryOf(active) + Devices.ModelOf(active) : null)}{string.Join("|", Devices.All.Select(d => d.Key + d.Default + d.Calls))}{Store.Now.ClipReplay}{Audio.Mic.Muted}{Audio.Output.Ok}{string.Join("|", Sessions().Select(x => x.Key))}", () => { Audio.Changed -= Show; stage.Stop(); }, () => live.Pending); static IEnumerable<Session> Sessions() => Scenes.Private ? [] : Audio.Sessions.Where(x => !x.System).DistinctBy(x => x.Key).OrderBy(x => x.Name).Take(5);
    }

    // ------------------------------------------------------------ files and clips
    static readonly string[] sorts = ["All", "Text", "Links", "Color", "Code"]; static int filter;
    /// <summary>What a kept text is: 1 plain, 2 a link, 3 a colour, 4 code. A guess from its shape alone.</summary>
    public static int Sort(string? s) => s == null ? 0 : System.Text.RegularExpressions.Regex.IsMatch(s.Trim(), @"^https?://\S+$") ? 2 : System.Text.RegularExpressions.Regex.IsMatch(s.Trim(), "^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$") ? 3 : System.Text.RegularExpressions.Regex.IsMatch(s, @"[{};]|=>|^\s*(def|class|function|var|const|let|import|using|#include)\b", System.Text.RegularExpressions.RegexOptions.Multiline) ? 4 : 1;
    static bool Fits(Clips.Clip c) => !Store.Now.NotchHome || filter == 0 || Sort(c.Text) == filter;
    static PageView Stored(Notch n, PageView v, int at) { var body = (StackPanel)v.View; body.Children.Insert(1, Gap(Seg(["Files", "Clipboard"], at, i => n.Go(i == 0 ? "bin" : "clips")), 12)); if (at == 1) body.Children.Insert(2, Gap(Seg(sorts, filter, i => { filter = i; n.Rebuild(); }), 9)); else if (Shelf.Files.Count > 0) body.Children.Add(Row("phone", "Send with Drop", null, () => n.Go("drop"))); return v; }
}
