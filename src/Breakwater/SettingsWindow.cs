using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
namespace Breakwater;

/// <summary>An ordinary Windows window. Changes show at once and are kept only with Apply.</summary>
sealed class SettingsWindow : Window
{
    static SettingsWindow? one; string page = "Dock"; readonly StackPanel side = new() { Margin = new(11) }; readonly ScrollViewer view = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; readonly Button apply, cancel, undo; readonly TextBlock note = Ui.Text("", 11.5, 400, .8);
    public static void Open()
    {
        Panel.CloseActive(false); one ??= new(); one.Show(); if (one.WindowState == WindowState.Minimized) one.WindowState = WindowState.Normal; Native.SetForegroundWindow(one.Handle()); one.Activate();
    }
    SettingsWindow()
    {
        Title = "Breakwater"; Width = 760; Height = 560; MinWidth = 560; MinHeight = 400; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = Ui.Font; FontSize = 13; Foreground = Brushes.White; Icon = Catalog.BoatIcon; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        SourceInitialized += (_, _) => { var h = this.Handle(); Native.DwmSetWindowAttribute(h, 20, 1, 4); if (Comfort.Opaque) { Background = Ui.B(Comfort.HighContrast ? "#000000" : "#202024"); return; } Background = Brushes.Transparent; HwndSource.FromHwnd(h)!.CompositionTarget!.BackgroundColor = Colors.Transparent; Native.DwmExtendFrameIntoClientArea(h, new() { L = -1, R = -1, T = -1, B = -1 }); Native.DwmSetWindowAttribute(h, 38, 3, 4); };
        apply = Ui.Button(Ui.Text("Apply", 12.5, 600), "Apply", () => { Store.Apply(); Foot(); }, "#087eff", 9, new(18, 7, 18, 8)); cancel = Ui.Button(Ui.Text("Cancel", 12.5), "Cancel", () => { Store.Cancel(); Show(page); }, "#ffffff16", 9, new(14, 7, 14, 8)); undo = Ui.Button(Ui.Text("Undo", 12.5), "Undo the last change", () => { Store.Undo(); Show(page); }, "#ffffff16", 9, new(14, 7, 14, 8));
        var reset = Ui.Button(Ui.Text("Reset", 12.5), "Reset to the original settings", () => { Store.Preview(s => new Settings { Pins = s.Pins, Models = s.Models, HideTaskbar = s.HideTaskbar }); Show(page); }, null, 9, new(14, 7, 14, 8)); var foot = new Border { Background = Ui.B("#0000002e"), Padding = new(16, 10, 16, 11), Child = Ui.Sides(note, Ui.Row(7, reset, undo, cancel, apply)) };
        DockPanel.SetDock(foot, Dock.Bottom); var left = new Border { Width = 184, Background = Ui.B("#00000038"), Child = side }; DockPanel.SetDock(left, Dock.Left); Content = new DockPanel { Background = Ui.B(Comfort.Opaque ? "#202024" : "#1b1b20c4"), Children = { foot, left, view } };
        Store.Changed += Foot; Closed += (_, _) => { Store.Changed -= Foot; Store.Cancel(); one = null; }; PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); }; Show(page);
    }
    void Foot() { apply.IsEnabled = cancel.IsEnabled = Store.Staged; undo.IsEnabled = Store.CanUndo && !Store.Staged; note.Text = Store.Staged ? "Showing a preview. Apply to keep it." : ""; }
    void Show(string p)
    {
        page = p; side.Children.Clear(); foreach (var (icon, name) in new[] { ("dock", "Dock"), ("dark", "Glass"), ("play", "Motion"), ("tray", "Pinned apps"), ("screen", "Desktop"), ("town", "Companions"), ("win", "About") }) { var b = Ui.Button(Ui.Row(10, Ui.Icon(icon, 16), Ui.Text(name, 13)), name + (name == p ? ", selected" : ""), () => Show(name), name == p ? "#0a6fe0" : null, 8, new(10, 7, 10, 7)); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Margin = new(0, 0, 0, 3); side.Children.Add(b); }
        view.Content = new StackPanel { Margin = new(22, 16, 22, 16), Children = { Head(p), Body(p) } }; Foot();
    }
    static TextBlock Head(string s) { var t = Ui.Text(s, 20, 600); t.Margin = new(0, 0, 0, 10); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level1); return t; }
    static Border Section(params UIElement[] rows) { var s = new StackPanel(); foreach (var r in rows) { if (s.Children.Count > 0) s.Children.Add(new Border { Height = 1, Background = Ui.B("#ffffff13") }); s.Children.Add(r); } return new() { Child = s, Background = Ui.B("#ffffff0b"), BorderBrush = Ui.B("#ffffff12"), BorderThickness = new(1), CornerRadius = new(12), Padding = new(13, 2, 13, 2), Margin = new(0, 0, 0, 14) }; }
    static UIElement Row(string name, string? detail, UIElement control) { UIElement t = detail == null ? Ui.Text(name, 13) : Ui.Column(1, Ui.Text(name, 13), new TextBlock { Text = detail, FontSize = 11, Opacity = .72, TextWrapping = TextWrapping.Wrap, MaxWidth = 330, HorizontalAlignment = HorizontalAlignment.Left }); return new Border { MinHeight = 43, Padding = new(0, 6, 0, 6), Child = Ui.Sides(t, control) }; }
    static UIElement On(string name, string? detail, bool on, Func<Settings, bool, Settings> set) => Row(name, detail, Ui.Switch(name, on, v => Store.Preview(s => set(s, v))));
    static UIElement Slide(string name, double v, double a, double b, Func<double, string> say, Func<Settings, double, Settings> set) { var t = Ui.Text(say(v), 11.5, 400, .8); t.Width = 52; t.TextAlignment = TextAlignment.Right; var s = Ui.Slider(name, v, x => { t.Text = say(x); Store.Preview(o => set(o, x)); }, a, b); s.Width = 190; return Row(name, null, Ui.Row(8, s, t)); }
    UIElement Body(string p)
    {
        var s = Store.Now; string Pct(double v) => $"{v * 100:0}%";
        switch (p)
        {
            case "Dock": return Ui.Column(0, Section(Slide("Size", s.Size, .64, 1.36, Pct, (o, v) => o with { Size = v }), Slide("Magnification", s.Magnification, 0, 1, Pct, (o, v) => o with { Magnification = v }), Slide("Gap from the edge", s.Gap, 0, 24, v => $"{v:0} px", (o, v) => o with { Gap = Math.Round(v) }), Slide("Corner", s.Corner, .1, .5, Pct, (o, v) => o with { Corner = v })), Section(On("Contour", "The glass rises with the icons. Off keeps a straight edge.", s.Contour, (o, v) => o with { Contour = v }), On("Running indicators", null, s.Indicators, (o, v) => o with { Indicators = v }), On("Mini player", "Shows what is playing at the end of the dock.", s.MiniPlayer, (o, v) => o with { MiniPlayer = v })));
            case "Glass": { var g = Ui.Grid(8, 4, [.. Finish.All.Select(f => { var chip = new Border { Width = 48, Height = 35, CornerRadius = new(10), Background = FinishPanel.Swatch(f), BorderBrush = Ui.B(f.Name == s.Finish ? "#ffffff" : "#ffffff40"), BorderThickness = new(f.Name == s.Finish ? 2 : 1) }; return Ui.Button(Ui.Column(5, chip, new TextBlock { Text = f.Name, FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center }), f.Name, () => { Store.Preview(o => o with { Finish = f.Name, AutoGlass = false }); Show(page); }, null, 10, new(2)); })]); g.Margin = new(-2, 8, -2, 8); return Ui.Column(0, Section(g), Section(Slide("Tint", s.Tint, 0, 2, Pct, (o, v) => o with { Tint = v }), Slide("Softness", s.Clarity, 0, 1.6, Pct, (o, v) => o with { Clarity = v })), Section(On("Follow Pebblewick's light", "The town's weather and time of day choose the finish while it is connected.", s.AutoGlass, (o, v) => o with { AutoGlass = v }), On("Album colour", null, s.AlbumColour, (o, v) => o with { AlbumColour = v }), On("Wave motion", null, s.Waves, (o, v) => o with { Waves = v })), Ui.Note(Comfort.Opaque ? "Windows has transparency turned off, high contrast on or battery saver running, so surfaces are solid." : "")); }
            case "Motion": return Ui.Column(0, Section(On("Fold windows into the dock", null, s.Genie, (o, v) => o with { Genie = v }), On("Lift icons when opening apps", null, s.Bounce, (o, v) => o with { Bounce = v }), On("Play product clips on connection", null, s.ClipReplay, (o, v) => o with { ClipReplay = v })), Section(On("Reduce motion", "Breakwater already follows the Windows animation setting.", s.ReduceMotion, (o, v) => o with { ReduceMotion = v }), On("Save power on battery saver", "Solid glass and no moving light.", s.BatterySaver, (o, v) => o with { BatterySaver = v })));
            case "Pinned apps": return Pins();
            case "Desktop":
                return Ui.Column(0, Section(On("Hide the dock until needed", "Rest the pointer on the edge to bring it back.", s.AutoHide, (o, v) => o with { AutoHide = v }), On("Keep space for the dock and bar", "Maximized windows stop at them. Released when Breakwater closes.", s.ReserveSpace, (o, v) => o with { ReserveSpace = v }), On("Tuck the Windows taskbar away", "Uses Windows' own auto-hide and puts it back on exit.", s.HideTaskbar, (o, v) => o with { HideTaskbar = v }), On("Show on every display", null, s.AllMonitors, (o, v) => o with { AllMonitors = v })),
                    Section(On("Keyboard shortcuts", "Ctrl Alt K search, Ctrl Alt W windows, Ctrl Alt D dock.", s.Shortcuts, (o, v) => o with { Shortcuts = v }), Row("Open at sign-in", "Takes effect at once.", Ui.Switch("Open at sign-in", App.AtLogon, v => App.AtLogon = v))));
            case "Companions": return Ui.Column(0, Section(Link("Pebblewick"), Link("Volt")), Ui.Note("They stay separate apps. Breakwater shares the dock's position and simple events with them, never titles or file names."));
            default:
                {
                    var icon = new Image { Source = Catalog.BoatIcon, Width = 72, Height = 72, Margin = new(0, 0, 16, 0) }; UIElement Fact(string n, string v) => Row(n, null, new TextBlock { Text = v, FontSize = 12, Opacity = .85, MaxWidth = 300, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Right });
                    var acts = Ui.Row(7, Ui.Pill("Open data folder", () => { Directory.CreateDirectory(Store.Folder); _ = Catalog.Launch(Store.Folder); }), Ui.Pill("Bring back the taskbar", () => { Store.Set(o => o with { HideTaskbar = false }); Taskbar.Restore(); Show(page); }), Ui.Pill("Exit Breakwater", App.Quit)); foreach (Button b in acts.Children) b.Padding = new(14, 8, 14, 8);
                    return Ui.Column(0, new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 2, 0, 16), Children = { icon, Ui.Column(2, Ui.Text("Breakwater Tide", 17, 600), Ui.Text("Version " + typeof(App).Assembly.GetName().Version!.ToString(3), 12, 400, .8)) } }, Section(Fact("Output", Audio.Output.Ok ? Audio.Output.Name : Audio.Output.Reason!), Fact("Microphone", Audio.Mic.Ok ? Audio.Mic.Name : Audio.Mic.Reason!), Fact("Brightness", Brightness.Now.Ok ? Brightness.Now.Name : Brightness.Now.Reason!), Fact("Bluetooth", Radios.Bluetooth.Detail), Fact("Glass", Comfort.Opaque ? "Solid" : "Live")), acts);
                }
        }
    }
    static UIElement Link(string n) => Row(n, Companion.State(n), Ui.Button(Ui.Text(Companion.Find(n) == null && !Bridge.Has(n.ToLowerInvariant()) ? "Not installed" : Bridge.Has(n.ToLowerInvariant()) ? "Show or hide" : "Open", 12), "Open or hide " + n, () => Companion.Toggle(n), "#ffffff16", 9, new(12, 6, 12, 7)));
    UIElement Pins()
    {
        var pins = (Store.Now.Pins ?? Catalog.Defaults()).ToList(); void Keep() { Store.Preview(s => s with { Pins = [.. pins] }); Show(page); }
        var rows = pins.Select((p, i) => { Button Go(string name, string icon, double turn, Action act, bool on) { var x = Ui.Icon(icon, 14); x.RenderTransformOrigin = new(.5, .5); x.RenderTransform = new RotateTransform(turn); var b = Ui.Button(x, $"{name} {p.Name}", act, null, 8, new(7)); b.IsEnabled = on; return b; } return (UIElement)new Border { Padding = new(0, 5, 0, 5), Child = Ui.Sides(Ui.Row(11, Ui.AppIcon(p.Target, 24), Ui.Text(p.Name, 13)), Ui.Row(2, Go("Move up", "expand", 180, () => { (pins[i], pins[i - 1]) = (pins[i - 1], pins[i]); Keep(); }, i > 0), Go("Move down", "expand", 0, () => { (pins[i], pins[i + 1]) = (pins[i + 1], pins[i]); Keep(); }, i < pins.Count - 1), Go("Unpin", "close", 0, () => { pins.RemoveAt(i); Keep(); }, true))) }; }).ToArray();
        var pick = new ComboBox { ItemsSource = Catalog.Apps.Where(a => pins.All(p => p.AppId != a.Id)).ToArray(), DisplayMemberPath = "Name", Width = 260, IsEditable = true, Foreground = Brushes.Black, MaxDropDownHeight = 300 }; AutomationProperties.SetName(pick, "App to add"); var add = Ui.Pill("Pin", () => { if (pick.SelectedItem is AppInfo a) { pins.Add(Catalog.Of(a)); Keep(); } }); add.Padding = new(16, 6, 16, 7);
        return Ui.Column(0, Section(rows), Section(Row("Add an app", null, Ui.Row(8, pick, add)))); 
    }
}
