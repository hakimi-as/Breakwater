using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
namespace Breakwater;

/// <summary>The menus of the top bar. They are Breakwater's own and never pretend to belong to the app in front.</summary>
sealed class MenuPanel : Panel
{
    static readonly string[] order = ["desktop", "file", "view", "window", "help"]; double anchor; public string Id { get; private set; } = "";
    MenuPanel(Screen32 s) : base("Menu", s, 248, 14, new(6)) => Origin = new(.1f, 0);
    public static void Show(Screen32 s, string id, double x) { var p = Get(s, v => new MenuPanel(v)); if (Active == p && p.Id == id) { CloseActive(); return; } p.Id = id; p.anchor = x; p.Launch(); }
    protected override (double, double, double, double, double, double) Shine => (56, .21, 38, .96, .08, .14);
    protected override double Left(double w) => anchor - 6;
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    protected override bool Instant => true;
    record Item(string Icon, string Name, Action Go, string? State = null);
    static Item Companion_(string n, string icon) => new(icon, n, () => Companion.Toggle(n), Companion.State(n));
    Item[] Of(string id) => id switch
    {
        "desktop" => [new("tune", "Notch settings", () => App.Shell?.NotchOn(Screen)?.Go("prefs")), new("town", "Workspaces", () => SpacesPanel.For(Screen, anchor).Launch()), new("desk", "Desktop settings", () => SettingsWindow.Open("Desktop")), new("dark", "Glass finish", () => FinishPanel.For(Screen, anchor).Launch(), Shell.Glass.Name), Companion_("Pebblewick", "town"), Companion_("Volt", "bolt")],
        "file" => [new("win", "All apps", () => StartPanel.For(Screen).Visit("apps")), new("back", "Recently opened", () => StartPanel.For(Screen).Visit("recent")), new("box", "File Shelf", () => StartPanel.OpenShelf(Screen), Shelf.Files.Count == 0 ? null : Shelf.Files.Count + ""), new("spot", "Search", () => SearchPanel.For(Screen).Launch())],
        "view" => [.. NotchItem("studio", "tune", "Studio"), .. NotchItem("audio", "phones", "Device Studio"), new("dark", "Glass finish", () => FinishPanel.For(Screen, anchor).Launch(), Shell.Glass.Name), Flip("stack", "Dock contour", Store.Now.Contour, s => s with { Contour = !s.Contour }), Flip("song", "Album lighting", Store.Now.AlbumColour, s => s with { AlbumColour = !s.AlbumColour }), Flip("dock", "Hide the dock until needed", Store.Now.Hides, s => s.Hiding(!s.Hides)), Companion_("Pebblewick", "town"), Companion_("Volt", "bolt")],
        "window" => [.. NotchItem("pair", "stack", "Saved pair"), new("town", "Workspaces", () => SpacesPanel.For(Screen, anchor).Launch()), new("back", "Rewind layout", () => SpacesPanel.Rewind(Screen, anchor), Rewind.History.Count == 0 ? null : Rewind.History.Count + ""), new("desk", "Window previews", () => App.Shell?.Switcher()), new("screen", "Show desktop", Desk_)],
        "clock" => [new("clock", "Explore time", () => DialPanel.For(Screen).Launch()), new("date", "Calendar", () => AgendaPanel.For(Screen).Launch())],
        "help" => [new("play", Tour.Running ? "Stop tour" : "Play motion tour", Tour.Toggle, "20 sec"), new("bell", "Activities", () => App.Shell?.NotchOn(Screen)?.Go("activities")), new("settings", "Breakwater settings", SettingsWindow.Open)],
        _ => [.. order.SelectMany(Of).DistinctBy(i => i.Name)]
    };
    Item[] NotchItem(string page, string icon, string label)
    {
        if (!Store.Now.NotchHome || (page == "pair" && Scenes.Private) || App.Shell?.NotchOn(Screen) == null) return [];
        return [new(icon, label, () => App.Shell?.NotchOn(Screen)?.Go(page))];
    }
    static Item Flip(string icon, string name, bool on, Func<Settings, Settings> f) => new(icon, name, () => Store.Set(f), on ? "On" : "Off");
    /// <summary>What Win+D does, asked of Explorer itself.</summary>
    public static void Desk_() { if (!Explorer("ToggleDesktop")) App.Fail("Windows did not show the desktop."); }
    public static bool Explorer(string verb) { try { var t = Type.GetTypeFromProgID("Shell.Application")!; t.InvokeMember(verb, BindingFlags.InvokeMethod, null, Activator.CreateInstance(t), null); return true; } catch (Exception e) when (e is TargetInvocationException or System.Runtime.InteropServices.COMException or ArgumentNullException) { return false; } }
    protected override UIElement Build()
    {
        var body = new StackPanel(); foreach (var i in Of(Id))
        {
            var name = Ui.Text(i.Name, 13); UIElement row = i.State == null ? Ui.Row(11, Ui.Icon(i.Icon, 16), name) : Ui.Sides(Ui.Row(11, Ui.Icon(i.Icon, 16), name), Ui.Text(i.State, 12, 400, .62)); var b = Ui.Button(row, i.Name + (i.State == null ? "" : ", " + i.State), () => { CloseActive(); i.Go(); }, null, 9, new(10, 0, 10, 0)); b.Height = 34; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; body.Children.Add(b);
        }
        KeyboardNavigation.SetDirectionalNavigation(body, KeyboardNavigationMode.Cycle); AutomationProperties.SetName(body, Id + " menu"); return new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    }
}

/// <summary>What Windows 11 offers on its own Start button, in the same order. Each opens the Windows tool itself; only the end of the session goes through Breakwater's power menu, which asks first.</summary>
sealed class OptionsPanel : Panel
{
    public static OptionsPanel For(Screen32 s) => Get(s, x => new OptionsPanel(x));
    OptionsPanel(Screen32 s) : base("Windows options", s, 248, 14, new(6)) { Origin = new(.12f, 1); Rise = 10; }
    protected override bool Instant => true;
    DockBar? Dock => App.Shell?.DockOn(Screen);
    protected override double Left(double w) => M.Clamp((Dock?.StartX ?? w / 2) - 34, 8, Math.Max(8, w - Width - 8));
    protected override double Top(double h) => -(Dock?.Clear ?? 90);
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    /// <summary>A null name is a line between groups. target: a program or Windows page. admin: Windows asks for permission.</summary>
    bool ending; protected override void Fresh() => ending = false;
    protected override bool Escape() { if (!ending) return false; End(false); return true; }
    void End(bool on) { ending = on; Rebuild(); FocusFirst(); }
    /// <summary>The second list, as in Windows.</summary>
    public static PowerAct[] Ends(Func<PowerAct, bool> offered) => [.. new[] { PowerAct.SignOut, PowerAct.Sleep, PowerAct.Hibernate, PowerAct.ShutDown, PowerAct.Restart }.Where(a => a is not (PowerAct.Sleep or PowerAct.Hibernate) || offered(a))];
    public record Option(string? Name, string Target = "", bool Admin = false);
    public static Option[] List(bool terminal, bool laptop)
    {
        string shell = terminal ? "Terminal" : "Windows PowerShell", run = terminal ? "wt.exe" : "powershell.exe"; Option line = new(null);
        Option[] all = [new("Installed apps", "ms-settings:appsfeatures"), new("Mobility Center", "mblctr.exe"), new("Power Options", "ms-settings:powersleep"), new("Event Viewer", "eventvwr.msc"), new("System", "ms-settings:about"), new("Device Manager", "devmgmt.msc"), new("Network Connections", "ms-settings:network-status"), new("Disk Management", "diskmgmt.msc"), new("Computer Management", "compmgmt.msc"), new(shell, run), new(shell + " (Admin)", run, true),
            line, new("Task Manager", "taskmgr.exe"), new("Settings", "ms-settings:"), new("File Explorer", "explorer.exe"), new("Search"), new("Run"), line, new("Shut down or sign out"), new("Desktop")];
        return laptop ? all : [.. all.Where(o => o.Name != "Mobility Center")];
    }
    static TextBlock Ends_(PowerAct a) { var t = Ui.Text(PowerFlow.Name(a), 13); if (a == PowerAct.ShutDown) t.Foreground = Ui.B("#ff9c95"); return t; }
    async void Do(Option o)
    {
        if (o.Name == "Shut down or sign out") { End(true); return; }
        CloseActive(o.Target == "" && o.Name != "Run");
        switch (o.Name)
        {
            case "Search": SearchPanel.For(Screen).Launch(); return;
            case "Desktop": MenuPanel.Desk_(); return;
            case "Run": if (!MenuPanel.Explorer("FileRun")) App.Fail("Windows did not open Run."); return;
        }
        if (await Catalog.Launch(o.Target, o.Admin) is { } why) App.Fail($"{Lang.S(o.Name!)} did not open. {why}");
    }
    protected override UIElement Build()
    {
        // Rows of 32 and lines of 8 come out in whole pixels at every scale, so no scroll bar shows for a fraction of one.
        var body = new StackPanel(); void Add(object face, string name, Action go) { var b = Ui.Button(face, name, go, null, 9, new(12, 0, 11, 0)); b.Height = 32; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; body.Children.Add(b); } void Line() => body.Children.Add(new Border { Height = 1, Background = Ui.B("#ffffff1c"), Margin = new(10, 3, 10, 4) });
        if (ending) { Add(Ui.Row(9, Ui.Icon("back", 13), Ui.Text("Shut down or sign out", 13)), "Back", () => End(false)); Line(); foreach (var a in Ends(App.Power.Offered)) Add(Ends_(a), PowerFlow.Name(a), () => StartPanel.For(Screen).Pick(a)); }
        else foreach (var o in List(Catalog.Knows("Microsoft.WindowsTerminal_8wekyb3d8bbwe!App"), Battery.Percent != null))
        {
            if (o.Name == null) { Line(); continue; }
            var name = Ui.Text(o.Name, 13); Add(o.Name == "Shut down or sign out" ? Ui.Sides(name, Ui.Icon("right", 13)) : name, o.Name, () => Do(o));
        }
        KeyboardNavigation.SetDirectionalNavigation(body, KeyboardNavigationMode.Cycle); AutomationProperties.SetName(body, "Windows options"); return new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    }
}
