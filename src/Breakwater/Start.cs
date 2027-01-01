using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Panel_ = System.Windows.Controls.Panel;
namespace Breakwater;

/// <summary>References to files, for this session. Taking one off never touches the file. Start and the notch show the same list.</summary>
static class Shelf
{
    public static readonly List<string> Files = []; public static event Action? Changed; static string? asked;
    public static void Add(IEnumerable<string> files) { int n = Files.Count; foreach (var f in files) if (!Files.Contains(f, StringComparer.OrdinalIgnoreCase)) Files.Add(f); if (Files.Count > n) { Changed?.Invoke(); } }
    public static void Remove(string f) { Files.Remove(f); Changed?.Invoke(); }
    public static void Clear() { Files.Clear(); Changed?.Invoke(); }
    public static bool Remote(string f) { try { return f.StartsWith(@"\\") || new DriveInfo(Path.GetPathRoot(f)!).DriveType == DriveType.Network; } catch (ArgumentException) { return true; } }
    static string Bytes(long n) => n < 1024 * 1024 ? $"{Math.Max(1, n / 1024)} KB" : n < 1L << 30 ? $"{n / 1048576.0:0.0} MB" : $"{n / 1073741824.0:0.0} GB";
    static void Locate(string f, Window owner, Action<bool> busy) { busy(true); try { var d = new OpenFileDialog { Title = "Find " + Path.GetFileName(f), FileName = Path.GetFileName(f) }; if (d.ShowDialog(owner) == true) { int i = Files.IndexOf(f); if (i >= 0) Files[i] = d.FileName; Changed?.Invoke(); } } finally { busy(false); } }
    public static void Choose(Window owner, Action<bool> busy) { busy(true); try { var d = new OpenFileDialog { Multiselect = true, Title = "Keep on the File Shelf" }; if (d.ShowDialog(owner) == true) Add(d.FileNames); } finally { busy(false); } }
    /// <summary>One row for each file: open, drag out, find again, remove.</summary>
    public static UIElement Rows(Window owner, Action<bool> busy, Action again, Action close)
    {
        var box = new StackPanel();
        foreach (var f in Files.ToArray())
        {
            bool remote = Remote(f), dir = !remote && Directory.Exists(f), gone = !remote && !dir && !File.Exists(f); string name = Path.GetFileName(f.TrimEnd('\\'));
            string note = gone ? "Not where it was" : remote ? asked == f ? "Network file. Press again to open it" : "On the network" : dir ? "Folder" : Bytes(new FileInfo(f).Length);
            var open = Ui.Button(Ui.Row(12, gone || remote ? new Border { Width = 26, Height = 26, Child = Ui.Icon("file", 22) } : Ui.AppIcon(f, 26), Ui.Column(1, new TextBlock { Text = name, FontSize = 13, MaxWidth = 220, TextTrimming = TextTrimming.CharacterEllipsis }, Ui.Text(note, 11, 400, .7))), $"{name}, {note}", async () => { if (gone) { Locate(f, owner, busy); return; } if (remote && asked != f) { asked = f; again(); return; } close(); if (await Catalog.Launch(f) is { } why) App.Fail($"{name} did not open. {why}"); }, null, 10, new(4, 6, 4, 6)); open.HorizontalContentAlignment = HorizontalAlignment.Left; if (gone) open.Opacity = .62;
            Point from = default; open.PreviewMouseLeftButtonDown += (_, e) => from = e.GetPosition(open);
            open.PreviewMouseMove += (_, e) => { if (gone || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(open) - from).Length < 6) return; e.Handled = true; busy(true); try { DragDrop.DoDragDrop(open, new DataObject(DataFormats.FileDrop, new[] { f }), DragDropEffects.Copy | DragDropEffects.Link); } finally { busy(false); } };
            var away = Ui.Button(Ui.Icon("close", 13), "Remove " + name + " from the shelf", () => Remove(f), null, 14, new(8)); box.Children.Add(Ui.Sides(open, gone ? Ui.Row(2, Ui.Button(Ui.Text("Locate", 11.5), "Locate " + name, () => Locate(f, owner, busy), "#ffffff12", 10, new(9, 5, 9, 5)), away) : away));
        }
        return box;
    }
    public static void Accept(FrameworkElement e) { e.AllowDrop = true; e.DragOver += (_, a) => { a.Effects = a.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None; a.Handled = true; }; e.Drop += (_, a) => { if (a.Data.GetData(DataFormats.FileDrop) is string[] s) { a.Effects = DragDropEffects.Link; a.Handled = true; Add(s); } }; }
}

/// <summary>Start, above the Windows tile of one screen's dock. Account and power open on the same card, never as windows of their own.</summary>
sealed class StartPanel : Panel
{
    public static StartPanel For(Screen32 s) => Get(s, x => new StartPanel(x));
    const double Foot = 64, Card = 528, Tall = 624; readonly PowerFlow flow = new(App.Power); int page; string sub = "", filter = "";
    readonly Grid root = new(), over = new() { Visibility = Visibility.Collapsed }; readonly ScrollViewer scroll; readonly Border shade = new() { Background = Ui.B("#0000004d") }, content = new(), low = new() { Margin = new(24, 0, 24, 0) }; readonly StackPanel top = new() { Margin = new(24, 0, 24, 0) }, more = new(); readonly Border headline = new() { Height = 56 }; readonly Finder find; bool asked; readonly BlurEffect blur = new() { Radius = 0 };
    readonly Grid body; readonly Opener account, power; readonly Button locked; readonly DispatcherTimer patience = new(DispatcherPriority.Input) { Interval = TimeSpan.FromSeconds(12) }; UIElement? menu; Button? opener; readonly List<Button> choices = [];
    (string text, Action retry, Action? repair)? trouble;

    StartPanel(Screen32 s) : base("Start", s, Card, 24, new(0))
    {
        Origin = new(.12f, 1); Rise = 10;
        // The field stays where it is, whatever is rebuilt under it: a letter typed meanwhile is never lost.
        find = new(this, s, 14, "Search or type a command", false, b => Busy = b, () => { if (Active == this && find!.Asks != asked) Rebuild(); }); find.List.Margin = new(0); var glass = Ui.Icon("spot", 17); glass.Margin = new(0, 0, 11, 0);
        foreach (UIElement e in new UIElement[] { headline, new Border { Height = 44, CornerRadius = new(10), Background = Ui.B("#00000047"), BorderBrush = Ui.B("#ffffff17"), BorderThickness = new(1), Padding = new(13, 0, 13, 0), Child = new DockPanel { Children = { glass, find.Field } } }, more }) top.Children.Add(e);
        find.Box.PreviewKeyDown += (_, e) => { if (e.Key == Key.Down && !e.Handled && !find.Asks) { e.Handled = true; find.Box.MoveFocus(new(FocusNavigationDirection.Next)); } };
        Win.PreviewTextInput += (_, e) => { if (e.OriginalSource is TextBox || over.Visibility == Visibility.Visible || e.Text.Trim() == "" || char.IsControl(e.Text[0])) return; e.Handled = true; find.Type(e.Text); };
        root.RowDefinitions.Add(new()); root.RowDefinitions.Add(new() { Height = new(Foot) });
        scroll = Scroll(content); scroll.Padding = new(24, 0, 24, 8); scroll.VerticalAlignment = VerticalAlignment.Top; body = new Grid { Effect = blur, Children = { new DockPanel { Children = { top, low, scroll } } } }; DockPanel.SetDock(top, Dock.Top); DockPanel.SetDock(low, Dock.Bottom);
        account = new(Face(), "Account, " + Account.Name) { Margin = new(16, 0, 0, 0), Padding = new(8, 5, 11, 5), HorizontalAlignment = HorizontalAlignment.Left }; Ui.SetRound(account, new(13)); account.Click += (_, _) => Unfold(Layer.Account);
        locked = Ui.Button(Ui.Icon("lock", 19), "Lock", () => _ = flow.Choose(PowerAct.Lock, KeyDown_), null, 13, new(11)); locked.ToolTip = "Lock";
        power = new(Ui.Row(10, Ui.Icon("power", 19), Ui.Text("Power", 13)), "Power") { Padding = new(12, 9, 12, 9), Margin = new(4, 0, 14, 0) }; Ui.SetRound(power, new(10)); power.Click += (_, _) => Unfold(Layer.Power);
        var right = Ui.Row(0, locked, power); right.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(right, Dock.Right); root.FlowDirection = System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; var foot = new Border { BorderBrush = Ui.B("#ffffff24"), BorderThickness = new(0, 1, 0, 0), Margin = new(0), Child = new DockPanel { Children = { right, account } } }; Grid.SetRow(foot, 1);
        over.Children.Add(shade); shade.MouseLeftButtonDown += (_, e) => { e.Handled = true; Step(); }; foreach (var e in new UIElement[] { body, over, foot }) root.Children.Add(e);
        KeyboardNavigation.SetTabNavigation(over, KeyboardNavigationMode.Cycle);
        flow.Changed += Overlay; flow.Sent += () => CloseActive(false); App.SessionKept += flow.Stopped; patience.Tick += (_, _) => { patience.Stop(); flow.Stopped(); };
        Win.PreviewKeyDown += Keys; Win.PreviewKeyUp += (_, e) => { if (e.Key is Key.Enter or Key.Space) { if (flow.Held) e.Handled = true; flow.Release(); } };
        Shelf.Changed += Refill; Store.Changed += Again; Shelf.Accept(root);
    }
    public override void Dispose() { Shelf.Changed -= Refill; Store.Changed -= Again; App.SessionKept -= flow.Stopped; patience.Stop(); base.Dispose(); }
    void Again() { if (Active == this && (Store.Touched & (Touch.Pins | Touch.Glass)) != 0) Rebuild(); } void Refill() { if (Active == this) Rebuild(); }
    static bool KeyDown_ => Keyboard.IsKeyDown(Key.Enter) || Keyboard.IsKeyDown(Key.Space);
    static UIElement Face()
    {
        Border round = new() { Width = 32, Height = 32, CornerRadius = new(16), Background = new LinearGradientBrush(Color.FromRgb(0x3a, 0x41, 0x48), Color.FromRgb(0x22, 0x27, 0x2c), 60), Child = new TextBlock { Text = Account.Initials, FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        if (Account.Picture() is { } f) try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 96; b.UriSource = new(f); b.EndInit(); round.Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; round.Child = null; } catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException) { }
        var name = Ui.Text(Account.Name, 13); name.MaxWidth = 128; return Ui.Row(10, round, name, Ui.Icon("up", 13));
    }

    // ------------------------------------------------------------ place and life
    protected override double Left(double w) => M.Clamp((App.Shell!.DockOn(Screen)?.StartX ?? 57) - 32, 16, Math.Max(16, w - Card - 16));
    protected override double Top(double h) => -(App.Shell!.DockOn(Screen)?.Clear ?? 90);
    protected override void Fresh() { find.Clear(); page = 0; sub = filter = ""; naming = null; menu = null; trouble = null; flow.Reset(); scroll.ScrollToTop(); }
    public static void OpenShelf(Screen32 s) { var p = For(s); if (Active != p) p.Launch(); p.Page(1); }
    public void Visit(string list) { Launch(); sub = list; Rebuild(); }
    void Page(int i) { page = i; sub = ""; trouble = null; Rebuild(); }
    /// <summary>Where a search result for power leads: the right item, lit, and nothing more.</summary>
    public void Point(PowerAct a) { bool down = KeyDown_; Launch(); if (a == PowerAct.Lock) { flow.Open(Layer.Start, null, down); locked.Focus(); Keyboard.Focus(locked); } else { opener = PowerFlow.In(Layer.Account).Contains(a) ? account : power; flow.Open(opener == account ? Layer.Account : Layer.Power, a, down); } }
    /// <summary>Chosen in the Windows options. What ends the session still asks here first.</summary>
    public void Pick(PowerAct a) { bool down = KeyDown_; Point(a); _ = flow.Choose(a, down); }
    public void PointMenu() { bool down = KeyDown_; Launch(); opener = power; flow.Open(Layer.Power, null, down); }
    protected override void FocusFirst() => find.Take();
    protected override void Closed() { menu = null; flow.Reset(); }
    protected override bool Escape() { if (Step()) return true; if (find.Box.Text != "") { find.Clear(); find.Take(); return true; } if (naming != null) { naming = null; Rebuild(); return true; } if (sub != "") { sub = ""; Rebuild(); return true; } CloseActive(false); App.Shell?.DockOn(Screen)?.TakeFocus(); return true; }
    /// <summary>Takes one layer off. False when only Start itself is left.</summary>
    bool Step() { if (menu != null) { menu = null; Overlay(); opener?.Focus(); return true; } var was = flow.At; if (!flow.Back()) return false; if (flow.At == Layer.Start && was != Layer.Pending) opener?.Focus(); return true; }
    void Unfold(Layer l) { if (flow.At == l) { Step(); return; } if (flow.At == Layer.Pending) return; menu = null; opener = l == Layer.Account ? account : power; flow.Open(l, null, KeyDown_); }

    protected override UIElement Build()
    {
        more.Children.Clear(); bool was = asked; asked = find.Asks; low.Child = null; double dock = -Top(0); root.Height = Math.Min(Tall, Screen.Bounds.H / K - dock - 44);
        var name = Ui.Text("Start", 22, 600); AutomationProperties.SetHeadingLevel(name, AutomationHeadingLevel.Level1); headline.Child = name;
        if (asked) more.Children.Add(new Border { Height = 10 }); else more.Children.Add(Ways());
        if (!asked && (sub is "apps" or "groups" || sub == "recent" && Desktop.Recent.Count > 0)) more.Children.Add(Head(sub == "apps" ? "All apps" : sub == "groups" ? "App groups" : "Recent apps"));
        if (trouble is { } t) { var keys = Ui.Row(6, Small("Retry", () => { trouble = null; Rebuild(); t.retry(); })); if (t.repair != null) keys.Children.Add(Small("Repair", () => { trouble = null; t.repair(); })); keys.Children.Add(Small("Dismiss", () => { trouble = null; Rebuild(); })); var words = Ui.Text(t.text, 12); words.TextWrapping = TextWrapping.Wrap; AutomationProperties.SetLiveSetting(words, AutomationLiveSetting.Assertive); var c = Ui.Card(Ui.Column(8, words, keys), "#e0873a33"); c.Margin = new(0, 0, 0, 10); more.Children.Add(c); }
        if (asked) { content.Child = find.List; if (!was) { scroll.ScrollToTop(); Rises(); } } else if (content.Child is AppList l && sub == "apps") l.Show(filter); else content.Child = sub == "apps" ? new AppList(this) : sub == "recent" ? Recent() : sub == "groups" ? Groups_() : page == 0 ? Pinned() : page == 1 ? Files() : ScenePage();
        foreach (UIElement e in new UIElement[] { root, body, (UIElement)scroll.Parent, scroll }) e.InvalidateMeasure();
        Overlay(false); return root;
    }
    /// <summary>What was found comes up from just below, in the place of what stood there.</summary>
    void Rises()
    {
        if (Comfort.Still) return; var t = new TranslateTransform(); content.RenderTransform = t; var ease = new Bezier(.21, .86, .3, 1); t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(6, 0, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease }); content.BeginAnimation(OpacityProperty_, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(110)));
    }
    /// <summary>Every list by name, with one amber line under the one that shows. It travels to the next.</summary>
    UIElement Ways()
    {
        (string, Action, bool)[] all = [("Pinned", () => Page(0), sub == "" && page == 0), ("All apps", () => Show_("apps"), sub == "apps"), ("Recent", () => Show_("recent"), sub == "recent"), ("Groups", () => Show_("groups"), sub == "groups"), (Shelf.Files.Count > 0 ? $"File Shelf  ·  {Shelf.Files.Count}" : "File Shelf", () => Page(1), sub == "" && page == 1), ("Scenes", () => Page(2), sub == "" && page == 2), ("Spaces", () => SpacesPanel.For(Screen, Left(Screen.Bounds.W / K)).Launch(behind: this), false)];
        var line = new Border { Height = 2.4, CornerRadius = new(1.2), Background = Ui.B("#ffcb78"), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Width = under.w, RenderTransform = new TranslateTransform(under.x, 0), IsHitTestVisible = false }; var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(-9, 0, 0, 0) }; FrameworkElement? now = null;
        foreach (var (n, go, on) in all) { var t = Ui.Text(n, 13.5, on ? 600 : 400, on ? 1 : .78); var b = Ui.Button(t, n + (on ? ", selected" : ""), go, null, 9, new(9, 0, 9, 0)); b.Height = 32; row.Children.Add(b); if (on) now = t; }
        var g = new Grid { Height = 36, Children = { row, line } }; g.Loaded += (_, _) =>
        {
            if (now == null) return; var to = (x: now.TransformToAncestor(g).Transform(new()).X, w: now.ActualWidth); var from = under; under = to; if (from.w == 0 || Comfort.Still || from == to) { line.Width = to.w; line.RenderTransform = new TranslateTransform(to.x, 0); return; }
            DoubleAnimation To(double a, double b) => new(a, b, TimeSpan.FromMilliseconds(220)) { EasingFunction = new Bezier(.21, .86, .3, 1) }; line.BeginAnimation(WidthProperty_, To(from.w, to.w)); line.RenderTransform.BeginAnimation(TranslateTransform.XProperty, To(from.x, to.x));
        };
        return new Viewbox { Child = g, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 6, 0, 10) };
    }
    static readonly DependencyProperty WidthProperty_ = FrameworkElement.WidthProperty; (double x, double w) under;
    void Show_(string list) { sub = list; trouble = null; Rebuild(); }
    static Button Small(string s, Action go) => Ui.Button(Ui.Text(s, 11.5), s, go, "#ffffff16", 10, new(11, 5, 11, 6));
    UIElement Head(string title)
    {
        var t = Ui.Text(title, 15, 600); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level2); var row = Ui.Row(0, t); UIElement side = new Border();
        if (sub == "apps") { var box = new TextBox { FontSize = 13, MaxLength = 60, Text = filter, Width = 170, Padding = new(9, 6, 9, 6) }; AutomationProperties.SetName(box, "Filter apps"); var hint = Ui.Text("Filter", 13, 400, .55); hint.Margin = new(12, 0, 0, 0); hint.IsHitTestVisible = false; hint.Visibility = filter == "" ? Visibility.Visible : Visibility.Hidden; box.TextChanged += (_, _) => { filter = box.Text; hint.Visibility = filter == "" ? Visibility.Visible : Visibility.Hidden; if (content.Child is AppList l) l.Show(filter); }; side = new Border { Background = Ui.B("#09091247"), BorderBrush = Ui.B("#ffffff17"), BorderThickness = new(1), CornerRadius = new(11), Child = new Grid { Children = { box, hint } } }; Win.Dispatcher.BeginInvoke(() => { box.Focus(); Keyboard.Focus(box); }); }
        else if (sub == "groups") side = Small("New group", () => Name("New group", "", s => KeepGroups([.. Store.Now.Groups, new Group(s, [])]))); else if (Desktop.Recent.Count > 0) side = Small("Clear", () => { Desktop.Recent.Clear(); Rebuild(); });
        return Ui.Sides(row, side, new(0, 0, 0, 10));
    }

    // ------------------------------------------------------------ pages
    static string Short(string n) => n switch { "Visual Studio Code" => "VS Code", "File Explorer" => "Explorer", "Microsoft Edge" => "Edge", "Google Chrome" => "Chrome", _ => n };
    /// <summary>Brings an app forward or starts it. Start stays, with the reason, when that fails.</summary>
    async void Run(Pin p)
    {
        if (p.Target != Catalog.Bin && App.Shell!.DockOn(Screen)?.All.FirstOrDefault(t => t.Pin.Target.Equals(p.Target, StringComparison.OrdinalIgnoreCase)) is { } t && (t.Windows.Length > 0 || p.Target == Catalog.Boat)) { CloseActive(false); App.Shell.DockOn(Screen)!.Click(t); return; }
        if (Catalog.Missing(p) || await Catalog.Launch(p.Target) is not { } why) { if (!Catalog.Missing(p)) { CloseActive(false); return; } why = "It is no longer where it was."; }
        if (Active != this) { App.Fail($"{p.Name} did not open. {why}"); return; }
        trouble = ($"{p.Name} did not open. {why}", () => Run(p), IsPinned(p) ? () => Repair(p) : null); Rebuild();
    }
    static Pin[] Pins => Store.Now.Pins ?? Catalog.Defaults(); static bool IsPinned(Pin p) => Pins.Any(x => x.Target.Equals(p.Target, StringComparison.OrdinalIgnoreCase));
    static void Keep(IEnumerable<Pin> pins) { var kept = pins.ToArray(); Store.Set(s => s with { Pins = kept }); }
    void Repair(Pin p)
    {
        var same = Catalog.Apps.Where(a => a.Target != p.Target && SearchPanel.Score(a.Name, "", p.Name.ToLowerInvariant()) < 99).Take(3).ToArray(); void Put(Pin n) => Keep(Pins.Select(x => x.Target == p.Target ? n : x));
        Menu("Repair " + p.Name, [.. same.Select(a => ("check", "Use " + a.Name, (Action)(() => Put(Catalog.Of(a))))), ("file", "Find the program…", () => { Busy = true; try { var d = new OpenFileDialog { Title = "Find " + p.Name, Filter = "Programs|*.exe;*.lnk" }; if (d.ShowDialog(Win) == true) Put(new(p.Name, d.FileName, d.FileName)); } finally { Busy = false; } }), ("close", "Unpin", () => Keep(Pins.Where(x => x.Target != p.Target)))]);
    }
    void PinMenu(Pin p)
    {
        var pins = Pins.ToList(); int i = pins.FindIndex(x => x.Target.Equals(p.Target, StringComparison.OrdinalIgnoreCase)); var list = new List<(string, string, Action)> { ("play", "Open", () => Run(p)) };
        if (i > 0) list.Add(("back", "Move earlier", () => { (pins[i], pins[i - 1]) = (pins[i - 1], pins[i]); Keep(pins); })); if (i >= 0 && i < pins.Count - 1) list.Add(("right", "Move later", () => { (pins[i], pins[i + 1]) = (pins[i + 1], pins[i]); Keep(pins); }));
        if (i >= 0 && Catalog.Missing(p)) list.Add(("settings", "Repair…", () => Repair(p))); list.Add(i >= 0 ? ("close", "Unpin", () => { pins.RemoveAt(i); Keep(pins); }) : ("pin", Directory.Exists(p.Target) ? "Pin to the dock as a stack" : "Pin", () => { pins.Add(p); Keep(pins); })); if (!Directory.Exists(p.Target)) list.Add(("layout", "Add to a group…", (Action)(() => { var all = Store.Now.Groups; if (all.Length == 0) { Name("New group", "", s => KeepGroups([new Group(s, [p])])); return; } Menu(p.Name, [.. all.Select((g, j) => ("layout", g.Name, (Action)(() => KeepGroups([.. all.Select((x, k) => k == j ? x with { Apps = [.. x.Apps, p] } : x)]))))]); }))); Menu(p.Name, [.. list]);
    }

    // ---- groups: a way to find apps in Start. They never change what is pinned or installed.
    string? naming, named; Action<string>? given;
    void KeepGroups(Group[] g) { Store.Set(s => s with { Groups = g }); Rebuild(); }
    void Name(string title, string now, Action<string> then) { (naming, named, given) = (title, now, then); sub = "groups"; Rebuild(); }
    UIElement Groups_()
    {
        var all = Store.Now.Groups; var box = new StackPanel(); if (naming is { } title)
        {
            var t = new TextBox { FontSize = 13, MaxLength = 30, Text = named ?? "", Padding = new(9, 6, 9, 6) }; AutomationProperties.SetName(t, Lang.S("Name of the group")); void Done(bool ok) { var go = given; string s = t.Text.Trim(); naming = null; given = null; if (ok && s != "" && go != null) go(s); else Rebuild(); } t.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && !e.IsRepeat) { e.Handled = true; Done(true); } else if (e.Key == Key.Escape) { e.Handled = true; Done(false); } };
            var well = new Border { Background = Ui.B("#09091247"), BorderBrush = Ui.B("#ffffff17"), BorderThickness = new(1), CornerRadius = new(11), Child = t }; box.Children.Add(Ui.Card(Ui.Column(9, Ui.Text(title, 13, 600), well, Ui.Row(6, Small("Keep", () => Done(true)), Small("Cancel", () => Done(false)))), "#ffffff0d")); Win.Dispatcher.BeginInvoke(() => { t.Focus(); Keyboard.Focus(t); t.SelectAll(); }, DispatcherPriority.Loaded);
        }
        else if (all.Length == 0) { var none = Ui.Note("Keep apps you use together in one place. Make a group, then add apps from their own menu or here."); none.FontSize = 12.5; box.Children.Add(none); }
        for (int i = 0; i < all.Length; i++)
        {
            int at = i; var g = all[i]; void Put(Group x) => KeepGroups([.. all.Select((y, k) => k == at ? x : y)]); void Swap(int to) { var r = all.ToArray(); (r[at], r[to]) = (r[to], r[at]); KeepGroups(r); }
            var dots = Ui.Button(Ui.Icon("dots", 15), $"{g.Name}: {Lang.S("group menu")}", () => { }, null, 10, new(7)); void Open() { opener = dots; var l = new List<(string, string, Action)> { ("pen", "Rename", () => Name("Rename", g.Name, s => Put(g with { Name = s }))) }; if (at > 0) l.Add(("up", "Move up", () => Swap(at - 1))); if (at < all.Length - 1) l.Add(("down", "Move down", () => Swap(at + 1))); l.Add(("close", "Delete the group, keep the apps", () => KeepGroups([.. all.Where((_, k) => k != at)]))); Menu(g.Name, [.. l]); } dots.Click += (_, _) => Open();
            var tiles = new List<UIElement>(); foreach (var p in g.Apps) { var b = Tile(Ui.AppIcon(p.Target, 34), Short(p.Name), p.Name + (Catalog.Missing(p) ? ", missing" : ""), () => Run(p)); if (Catalog.Missing(p)) b.Opacity = .5; Context(b, () => { int j = Array.IndexOf(g.Apps, p); Pin[] Moved(int to) { var r = g.Apps.ToArray(); (r[j], r[to]) = (r[to], r[j]); return r; } var l = new List<(string, string, Action)> { ("play", "Open", () => Run(p)) }; if (j > 0) l.Add(("back", "Move earlier", () => Put(g with { Apps = Moved(j - 1) }))); if (j < g.Apps.Length - 1) l.Add(("right", "Move later", () => Put(g with { Apps = Moved(j + 1) }))); l.Add(("close", "Take out of the group", () => Put(g with { Apps = [.. g.Apps.Where(x => x != p)] }))); Menu(p.Name, [.. l]); }); tiles.Add(b); }
            if (g.Apps.Length < 24) tiles.Add(Tile(new Border { Height = 34, Child = Ui.Icon("plus", 22) }, Lang.S("Add"), $"{Lang.S("Add an app to")} {g.Name}", () => { sub = "apps"; Rebuild(); })); var c = Ui.Card(Ui.Column(4, Ui.Sides(Ui.Data(g.Name, 13, 600), dots), Ui.Grid(5, 0, [.. tiles])), "#ffffff0d"); c.Margin = new(0, 9, 0, 0); box.Children.Add(c);
        }
        return box;
    }
    static Button Tile(UIElement face, string name, string full, Action go) => Ui.Button(Ui.Column(6, face, new TextBlock { Text = name, FontSize = 11.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 74 }), full, go, null, 12, new(0, 9, 0, 8));
    void Context(Button b, Action open) { b.MouseRightButtonUp += (_, e) => { e.Handled = true; opener = b; open(); }; b.KeyDown += (_, e) => { if (e.Key == Key.Apps || e.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift || e.Key == Key.System && e.SystemKey == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift) { e.Handled = true; opener = b; open(); } }; }
    UIElement Pinned()
    {
        var all = new List<UIElement>();
        foreach (var p in Pins) { bool gone = Catalog.Missing(p); var b = Tile(Ui.AppIcon(p.Target, 40), Short(p.Name), p.Name + (gone ? ", missing" : ""), () => Run(p)); if (gone) b.Opacity = .5; Context(b, () => PinMenu(p)); all.Add(b); }
        all.Add(Tile(new Border { Height = 40, Child = Ui.Icon("pods", 31) }, "Devices", "Devices", () => DevicesPanel.For(Screen).Launch(behind: this)));
        var folders = Ui.Grid(4, 6, [.. new[] { ("Desktop", Environment.SpecialFolder.DesktopDirectory), ("Documents", Environment.SpecialFolder.MyDocuments), ("Downloads", Environment.SpecialFolder.UserProfile), ("Pictures", Environment.SpecialFolder.MyPictures) }.Select(f => { var path = Environment.GetFolderPath(f.Item2); if (f.Item1 == "Downloads") path = Path.Combine(path, "Downloads"); var p = new Pin(f.Item1, path); var b = Ui.Pill(f.Item1, () => Run(p)); b.Padding = new(2, 8, 2, 8); Context(b, () => PinMenu(p)); return b; })]); folders.Margin = new(-3, 9, -3, 9); low.Child = Ui.Column(0, Pages.Hair(), folders);
        return Ui.Column(0, Ui.Grid(6, 0, [.. all]));
    }
    UIElement Recent()
    {
        TextBlock Words(string s) { var t = Ui.Note(s); t.FontSize = 12.5; return t; }
        if (Scenes.Private) return Words(Lang.S("Hidden while you present."));
        if (Desktop.RecentOff) return Ui.Column(4, Words("Windows is set not to keep track of the apps you open."), Small("Windows settings", () => { CloseActive(false); Catalog.OpenSettings("privacy-general"); }));
        if (Desktop.Recent.Count == 0) return Words("Apps you use show up here. The list is kept only until Breakwater closes.");
        return Ui.Column(2, [.. Desktop.Recent.Select(p => { var b = Line(Ui.AppIcon(p.Target, 26), p.Name, () => Run(p)); Context(b, () => PinMenu(p)); return b; })]);
    }
    static Button Line(UIElement face, string name, Action go) { var b = Ui.Button(Ui.Row(13, face, Ui.Text(name, 13)), name, go, null, 11, new(9, 0, 9, 0)); b.Height = 40; b.HorizontalContentAlignment = HorizontalAlignment.Left; return b; }
    UIElement Files()
    {
        if (Scenes.Private) return Ui.Note(Lang.S("Hidden while you present."));
        var box = Ui.Column(0, Ui.Sides(Ui.Text("File Shelf", 13, 600), Shelf.Files.Count == 0 ? Ui.Text("Kept for this session", 11, 400, .7) : Small("Clear", Shelf.Clear), new(1, 0, 1, 6)), Shelf.Rows(Win, b => Busy = b, Rebuild, () => CloseActive(false)));
        var add = Ui.Button(Ui.Row(9, Ui.Icon("tray", 17), Ui.Text("Drop files here or choose files", 12.5)), "Choose files", () => Shelf.Choose(Win, b => Busy = b), "#ffffff08", 13, new(5, 18, 5, 18)); add.BorderBrush = Ui.B("#ffffff45"); add.BorderThickness = new(1); add.Margin = new(0, 7, 0, 0); box.Children.Add(add); return box;
    }
    UIElement ScenePage()
    {
        var box = new StackPanel(); string glass = Shell.Glass.Name;
        void Row(string name, string detail, string finish)
        {
            bool on = glass == finish; var b = Ui.Button(Ui.Sides(Ui.Column(1, Ui.Text(name + (on ? "  ✓" : ""), 13, 650), Ui.Text(detail, 11, 400, .9)), new Border()), $"{name}, {detail}" + (on ? ", current" : ""), () => { Store.Set(v => v with { Finish = finish }); Rebuild(); }, null, 14, new(15, 0, 15, 0));
            b.Background = SpacesPanel.Paint(Finish.Named(finish)); b.Height = 59; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Margin = new(0, 0, 0, 7); box.Children.Add(b);
        }
        Row("Eclipse", "Silk glass", "Silk"); Row("Day", "Crystal glass", "Crystal"); Row("Night", "Cobalt glass", "Cobalt");
        box.Children.Add(Ui.Note("Only the glass changes here.")); return box;
    }
    /// <summary>Every installed app. Icons are read only as they scroll into view.</summary>
    sealed class AppList : StackPanel
    {
        readonly StartPanel start; readonly List<(Button b, Border face, AppInfo a)> rows = []; readonly TextBlock none = Ui.Text("No app has that name", 12.5, 400, .75);
        public AppList(StartPanel s)
        {
            start = s; foreach (var a in Catalog.Apps) { var face = new Border { Width = 26, Height = 26 }; var p = Catalog.Of(a); var b = Line(face, a.Name, () => s.Run(p)); s.Context(b, () => s.PinMenu(p)); rows.Add((b, face, a)); Children.Add(b); }
            none.Margin = new(9, 12, 0, 12); Children.Add(none); s.scroll.ScrollChanged += (_, _) => Icons(); Loaded += (_, _) => Icons(); Show("");
        }
        public void Show(string q) { q = q.Trim().ToLowerInvariant(); int n = 0; foreach (var (b, _, a) in rows) { bool on = q == "" || SearchPanel.Score(a.Name, "", q) < 99; b.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (on) n++; } none.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed; start.scroll.ScrollToTop(); Dispatcher.BeginInvoke(Icons, DispatcherPriority.Loaded); }
        void Icons()
        {
            if (!IsVisible) return; double a = start.scroll.VerticalOffset - 80, z = a + start.scroll.ViewportHeight + 160, y = 0;
            foreach (var (b, face, app) in rows) { if (b.Visibility != Visibility.Visible) continue; if (y >= a && y <= z && face.Child == null) face.Child = Ui.AppIcon(app.Target, 26, true); y += 40; if (y > z) break; }
        }
    }

    // ------------------------------------------------------------ the layer over the pages
    void Menu(string title, (string icon, string name, Action go)[] items) { choices.Clear(); var s = new StackPanel { Children = { Caption(title) } }; foreach (var (icon, name, go) in items) s.Children.Add(Item(icon, name, null, () => { menu = null; Overlay(); go(); })); menu = Flyout(s, 243, false); Overlay(); choices.FirstOrDefault()?.Focus(); }
    static TextBlock Caption(string s) { var t = Ui.Text(s, 11.5, 600, .75); t.Margin = new(13, 7, 13, 5); return t; }
    Button Item(string icon, string name, string? why, Action go)
    {
        var b = Ui.Button(Ui.Row(14, Ui.Icon(icon, 16), why == null ? Ui.Text(name, 13) : Ui.Column(0, Ui.Text(name, 13), Ui.Text(why, 10.5, 400, .8))), name + (why == null ? "" : ", not available, " + why), go, null, 9, new(10, 0, 10, 0)); b.Height = why == null ? 34 : 46; if (name == PowerFlow.Name(PowerAct.ShutDown) || name.StartsWith("Delete", StringComparison.Ordinal)) b.Foreground = Ui.B("#ff9c95"); b.HorizontalContentAlignment = HorizontalAlignment.Left; if (why != null) { b.Opacity = .62; AutomationProperties.SetHelpText(b, why); } Ui.SetHover(b, Ui.B("#ffffff1f"));
        b.GotKeyboardFocus += (_, _) => b.Background = Ui.B("#ffffff1c"); b.LostKeyboardFocus += (_, _) => b.Background = Brushes.Transparent; choices.Add(b); return b;
    }
    static Border Flyout(UIElement child, double width, bool trailing) => new() { Child = child, Width = width, Padding = new(6), Margin = new(13, 0, 13, 8), CornerRadius = new(14), Background = Ui.B(Comfort.HighContrast ? "#000000" : "#101316f5"), BorderBrush = Ui.B("#ffffff30"), BorderThickness = new(1), HorizontalAlignment = trailing ? HorizontalAlignment.Right : HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, RenderTransformOrigin = new(trailing ? .8 : .2, 1), Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 7, Direction = 270, Opacity = .38 } };
    void Overlay() => Overlay(true);
    void Overlay(bool animate)
    {
        bool was = over.Visibility == Visibility.Visible, on = menu != null || flow.At != Layer.Start; while (over.Children.Count > 1) over.Children.RemoveAt(1);
        account.Expanded = flow.At == Layer.Account; power.Expanded = flow.At is Layer.Power or Layer.Confirm && opener == power; patience.Stop(); if (flow.At == Layer.Pending && flow.Act is { } p && PowerFlow.Asks(p)) patience.Start();
        over.Visibility = on ? Visibility.Visible : Visibility.Collapsed; Blur(on && !Comfort.HighContrast ? 5 : 0); if (!on) return;
        Border card; Button? first = null;
        if (menu is Border m) card = m;
        else
        {
            choices.Clear(); bool left = flow.At == Layer.Account || flow.Act is PowerAct.SwitchUser or PowerAct.SignOut; var s = new StackPanel();
            if (flow.At is Layer.Account or Layer.Power)
            {
                foreach (var a in flow.Items(flow.At)) { if (a == PowerAct.ShutDown) s.Children.Add(new Border { Height = 1, Background = Ui.B("#ffffff1f"), Margin = new(12, 5, 12, 5) }); var why = flow.Os.Blocked(a); var b = Item(PowerFlow.Glyph(a), PowerFlow.Name(a), why, () => _ = flow.Choose(a, KeyDown_)); s.Children.Add(b); if (a == flow.Act || first == null && flow.Act == null && why == null) first = b; }
                if (flow.Error is { } e) s.Children.Add(Warn(e)); card = Flyout(s, left ? 200 : 243, !left); first ??= choices.FirstOrDefault();
            }
            else
            {
                var a = flow.Act!.Value; bool wait = flow.At == Layer.Pending; string n = PowerFlow.Name(a), act = a switch { PowerAct.ShutDown => "Windows will close your apps and turn off this PC.", PowerAct.Restart => "Windows will close your apps and start again.", _ => "Windows will close your apps and sign you out." };
                var head = Ui.Text(wait ? PowerFlow.Asks(a) ? "Windows is closing your apps…" : n + "…" : n + "?", 16, 650); AutomationProperties.SetHeadingLevel(head, AutomationHeadingLevel.Level1); s.Margin = new(13, 9, 13, 8); s.Children.Add(Ui.Row(11, Ui.Icon(PowerFlow.Glyph(a), 17), head)); var words = Ui.Text(wait ? "An app may ask you to save first." : act + "\nSave your work first.", 12.5, 400, .88); words.TextWrapping = TextWrapping.Wrap; words.LineHeight = 18; words.Margin = new(0, 9, 0, 0); if (!wait || PowerFlow.Asks(a)) s.Children.Add(words); if (flow.Error is { } e) s.Children.Add(Warn(e));
                if (!wait)
                {
                    first = Ui.Button(Ui.Text("Cancel", 13), "Cancel", () => Step(), "#ffffff16", 13, new(17, 9, 17, 10)); var yes = Ui.Button(Ui.Text(flow.Error == null ? n : "Try again", 13, 550), flow.Error == null ? n : "Try again", () => _ = flow.Confirm(), "#edf1ff", 13, new(17, 9, 17, 10)); yes.Foreground = Ui.B("#10131a"); Ui.SetHover(yes, Ui.B("#0000001a")); choices.AddRange([first, yes]);
                    var row = Ui.Row(9, first, yes); row.HorizontalAlignment = HorizontalAlignment.Right; row.Margin = new(0, 13, 0, 0); s.Children.Add(row);
                }
                card = Flyout(s, Card - 26, true);
            }
        }
        if (card.Parent is Panel_ old) old.Children.Remove(card); AutomationProperties.SetName(card, "Power and account"); card.PreviewMouseLeftButtonDown += (_, e) => { if (e.ClickCount > 1 && flow.At == Layer.Confirm) e.Handled = true; }; over.Children.Add(card);       // the second half of a double click is not a second decision card.MaxHeight = Math.Max(150, Screen.Bounds.H / K * .6);
        if (animate && !Comfort.Still) { var scale = new ScaleTransform(.945, .945); var slide = new TranslateTransform(0, 8); card.RenderTransform = new TransformGroup { Children = { scale, slide } }; var ease = new Bezier(.21, .86, .3, 1); DoubleAnimation To(double v) => new(v, TimeSpan.FromMilliseconds(230)) { EasingFunction = ease }; scale.BeginAnimation(ScaleTransform.ScaleXProperty, To(1)); scale.BeginAnimation(ScaleTransform.ScaleYProperty, To(1)); var last = To(0); last.Completed += (_, _) => System.Windows.Documents.AdornerLayer.GetAdornerLayer(card)?.Update(); slide.BeginAnimation(TranslateTransform.YProperty, last); card.BeginAnimation(OpacityProperty_, new DoubleAnimation(was ? .4 : 0, 1, TimeSpan.FromMilliseconds(130))); }
        if (first != null) Win.Dispatcher.BeginInvoke(() => { if (over.IsVisible && first.IsLoaded) { first.Focus(); Keyboard.Focus(first); } }, DispatcherPriority.Loaded);
    }
    static readonly DependencyProperty OpacityProperty_ = UIElement.OpacityProperty;
    static TextBlock Warn(string s) { var t = Ui.Text(s, 11.5); t.TextWrapping = TextWrapping.Wrap; t.Foreground = Ui.B("#ffcf9e"); t.Margin = new(13, 6, 13, 7); AutomationProperties.SetLiveSetting(t, AutomationLiveSetting.Assertive); return t; }
    void Blur(double r) { if (Comfort.Still) { blur.BeginAnimation(BlurEffect.RadiusProperty, null); blur.Radius = r; } else blur.BeginAnimation(BlurEffect.RadiusProperty, new DoubleAnimation(r, TimeSpan.FromMilliseconds(150))); }

    /// <summary>A key still down from the last step never presses anything in this one.</summary>
    void Keys(object s, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && e.OriginalSource is not TextBox && !flow.Takes(e.IsRepeat)) { e.Handled = true; return; }
        if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; find.Take(); find.Box.SelectAll(); return; }
        if (over.Visibility != Visibility.Visible || choices.Count == 0) return; int i = choices.FindIndex(b => b.IsKeyboardFocused), n = choices.Count;
        int to = e.Key switch { Key.Down or Key.Right => (i + 1) % n, Key.Up or Key.Left => (i <= 0 ? n : i) - 1, Key.Home => 0, Key.End => n - 1, _ => -1 }; if (to < 0) return; choices[to].Focus(); e.Handled = true;
    }
}

/// <summary>cubic-bezier(x1, y1, x2, y2), the way the design writes its curves.</summary>
sealed class Bezier(double x1, double y1, double x2, double y2) : EasingFunctionBase
{
    public static double At(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0) return 0; if (x >= 1) return 1; double a = 0, b = 1, t = x; for (int i = 0; i < 22; i++) { t = (a + b) / 2; double u = 1 - t; if (3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t < x) a = t; else b = t; }
        double v = 1 - t; return 3 * v * v * t * y1 + 3 * v * t * t * y2 + t * t * t;
    }
    protected override double EaseInCore(double t) => At(t, x1, y1, x2, y2);
    protected override Freezable CreateInstanceCore() => new Bezier(x1, y1, x2, y2) { EasingMode = EasingMode.EaseIn };
}

/// <summary>A button that opens something, and says so to Narrator.</summary>
sealed class Opener : Button
{
    bool expanded; public bool Expanded { get => expanded; set { if (expanded == value) return; expanded = value; if (System.Windows.Automation.Peers.UIElementAutomationPeer.FromElement(this) is { } p) p.RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, State(!value), State(value)); } }
    static ExpandCollapseState State(bool on) => on ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
    public Opener(object content, string name) { Content = content; SetResourceReference(StyleProperty, typeof(Button)); Background = Brushes.Transparent; AutomationProperties.SetName(this, name); }
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new Peer(this);
    sealed class Peer(Opener o) : System.Windows.Automation.Peers.ButtonAutomationPeer(o), System.Windows.Automation.Provider.IExpandCollapseProvider
    {
        public override object GetPattern(System.Windows.Automation.Peers.PatternInterface p) => p == System.Windows.Automation.Peers.PatternInterface.ExpandCollapse ? this : base.GetPattern(p);
        public ExpandCollapseState ExpandCollapseState => State(o.expanded); public void Expand() { if (!o.expanded) o.OnClick(); } public void Collapse() { if (o.expanded) o.OnClick(); }
    }
}
