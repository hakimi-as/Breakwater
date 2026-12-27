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
    MenuPanel(Screen32 s) : base("Menu", s, 252, 17, new(7)) => Origin = new(.1f, 0);
    public static void Show(Screen32 s, string id, double x) { var p = Get(s, v => new MenuPanel(v)); if (Active == p && p.Id == id) { CloseActive(); return; } p.Id = id; p.anchor = x; p.Launch(); }
    protected override double Left(double w) => anchor - 6;
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First));
    record Item(string Icon, string Name, Action Go, string? State = null);
    static Item Companion_(string n, string icon) => new(icon, n, () => Companion.Toggle(n), Companion.State(n));
    Item[] Of(string id) => id switch
    {
        "desktop" => [new("tune", "Notch settings", () => App.Shell?.NotchOn(Screen)?.Go("prefs")), new("town", "Workspaces", () => SpacesPanel.For(Screen, anchor).Launch()), new("desk", "Desktop settings", () => SettingsWindow.Open("Desktop")), new("dark", "Glass finish", () => FinishPanel.For(Screen, anchor).Launch(), Shell.Glass.Name), Companion_("Pebblewick", "town"), Companion_("Volt", "bolt")],
        "file" => [new("win", "All apps", () => StartPanel.For(Screen).Visit("apps")), new("back", "Recently opened", () => StartPanel.For(Screen).Visit("recent")), new("box", "File Shelf", () => StartPanel.OpenShelf(Screen), Shelf.Files.Count == 0 ? null : Shelf.Files.Count + ""), new("spot", "Search", () => SearchPanel.For(Screen).Launch())],
        "view" => [new("dark", "Glass finish", () => FinishPanel.For(Screen, anchor).Launch(), Shell.Glass.Name), Flip("stack", "Dock contour", Store.Now.Contour, s => s with { Contour = !s.Contour }), Flip("song", "Album lighting", Store.Now.AlbumColour, s => s with { AlbumColour = !s.AlbumColour }), Flip("dock", "Hide the dock until needed", Store.Now.Hides, s => s.Hiding(!s.Hides)), Companion_("Pebblewick", "town"), Companion_("Volt", "bolt")],
        "window" => [new("town", "Workspaces", () => SpacesPanel.For(Screen, anchor).Launch()), new("back", "Rewind layout", () => SpacesPanel.Rewind(Screen, anchor), Rewind.History.Count == 0 ? null : Rewind.History.Count + ""), new("desk", "Window previews", () => App.Shell?.Switcher()), new("screen", "Show desktop", Desk_)],
        "help" => [new("play", Tour.Running ? "Stop tour" : "Play motion tour", Tour.Toggle, "20 sec"), new("bell", "Activities", () => App.Shell?.NotchOn(Screen)?.Go("activities")), new("settings", "Breakwater settings", SettingsWindow.Open)],
        _ => [.. order.SelectMany(Of).DistinctBy(i => i.Name)]
    };
    static Item Flip(string icon, string name, bool on, Func<Settings, Settings> f) => new(icon, name, () => Store.Set(f), on ? "On" : "Off");
    /// <summary>What Win+D does, asked of Explorer itself.</summary>
    static void Desk_() { try { var t = Type.GetTypeFromProgID("Shell.Application")!; t.InvokeMember("ToggleDesktop", BindingFlags.InvokeMethod, null, Activator.CreateInstance(t), null); } catch (Exception e) when (e is TargetInvocationException or System.Runtime.InteropServices.COMException or ArgumentNullException) { App.Notice("Windows did not show the desktop."); } }
    protected override UIElement Build()
    {
        var body = new StackPanel(); foreach (var i in Of(Id))
        {
            var name = Ui.Text(i.Name, 13); UIElement row = i.State == null ? Ui.Row(11, Ui.Icon(i.Icon, 16), name) : Ui.Sides(Ui.Row(11, Ui.Icon(i.Icon, 16), name), Ui.Text(i.State, 11.5, 400, .62)); var b = Ui.Button(row, i.Name + (i.State == null ? "" : ", " + i.State), () => { CloseActive(); i.Go(); }, null, 11, new(10, 0, 11, 0)); b.Height = 36; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; body.Children.Add(b);
        }
        KeyboardNavigation.SetDirectionalNavigation(body, KeyboardNavigationMode.Cycle); AutomationProperties.SetName(body, Id + " menu"); return new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    }
}
