using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shape = System.Windows.Shapes.Path;
namespace Breakwater;

/// <summary>Small building blocks with the reference's type, icons and spacing.</summary>
static class Ui
{
    public static readonly DependencyProperty RoundProperty = DependencyProperty.RegisterAttached("Round", typeof(CornerRadius), typeof(Ui), new(new CornerRadius(12)));
    public static void SetRound(DependencyObject o, CornerRadius v) => o.SetValue(RoundProperty, v);
    public static CornerRadius GetRound(DependencyObject o) => (CornerRadius)o.GetValue(RoundProperty);
    public static readonly DependencyProperty HoverProperty = DependencyProperty.RegisterAttached("Hover", typeof(Brush), typeof(Ui), new(null));
    public static void SetHover(DependencyObject o, Brush v) => o.SetValue(HoverProperty, v);
    public static Brush GetHover(DependencyObject o) => (Brush)o.GetValue(HoverProperty);

    public static readonly FontFamily Font = new("Segoe UI Variable Text, Segoe UI");
    static readonly Dictionary<string, SolidColorBrush> brushes = [];
    public static SolidColorBrush B(string css) { if (!brushes.TryGetValue(css, out var b)) { b = new(Finish.Css(css)); b.Freeze(); brushes[css] = b; } return b; }

    static readonly Dictionary<string, string> paths = new()
    {
        ["win"] = "M3 3h8v8H3zM13 3h8v8h-8zM3 13h8v8H3zM13 13h8v8h-8z",
        ["wifi"] = "M2 8q10-8 20 0M5 12q7-6 14 0m-11 4q4-4 8 0m-4 4h.1", ["bt"] = "M5 6l13 11-6 5V2l6 5L5 18",
        ["pods"] = "M9 8C0 10 1 1 7 3q4 1 3 6v10q-2 3-3 0V9M15 8c9 2 8-7 2-5q-4 1-3 6v10q2 3 3 0V9",
        ["music"] = "M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0M10 9l5 3-5 3z",
        ["cc"] = "M6 3h12a4 4 0 0 1 0 8H6a4 4 0 0 1 0-8M6 14h12a3.5 3.5 0 0 1 0 7H6a3.5 3.5 0 0 1 0-7M7 6v2m10 9v1",
        ["spot"] = "M17 10a7 7 0 1 1-14 0 7 7 0 0 1 14 0m-2 5 6 6",
        ["sun"] = "M17 12a5 5 0 1 1-10 0 5 5 0 1 1 10 0M12 1v2m0 18v2M1 12h2m18 0h2M4 4l2 2m12 12 2 2M4 20l2-2M18 6l2-2",
        ["moon"] = "M21 14A9 9 0 0 1 10 3a9 9 0 1 0 11 11Z", ["sound"] = "M3 9h4l5-5v16l-5-5H3zM16 8q4 4 0 8M19 5q7 7 0 14", ["mute"] = "M3 9h4l5-5v16l-5-5H3zM17 9l5 6m0-6l-5 6",
        ["screen"] = "M2 4h20v13H2zM9 21h6m-3 0v-4", ["dark"] = "M21 12A9 9 0 1 1 3 12a9 9 0 1 1 18 0M12 3v18",
        ["share"] = "M3 10a9 9 0 0 1 18 0M6 12a6 6 0 0 1 12 0M9 13a3 3 0 0 1 6 0M7 21l5-6 5 6z",
        ["next"] = "M2 6l9 6-9 6zM11 6l10 6-10 6z", ["prev"] = "M22 6l-9 6 9 6zM13 6L3 12l10 6z", ["play"] = "M6 4l13 8-13 8z", ["pause"] = "M6 4h4v16H6zM14 4h4v16h-4z", ["expand"] = "M8 10l4 4 4-4",
        ["town"] = "M2 20L11 5l5 9 3-5 4 11zM3 6h2M4 5v2", ["bolt"] = "M14 2L4 14h7l-1 8 10-13h-7z",
        ["settings"] = "M16 12a4 4 0 1 1-8 0 4 4 0 1 1 8 0M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0M12 1v2m0 18v2M1 12h2m18 0h2M4 4l2 2m12 12 2 2M4 20l2-2M18 6l2-2",
        ["tray"] = "M3 8l3-5h12l3 5v12H3zM3 12h5l2 3h4l2-3h5", ["file"] = "M5 3h10l4 4v14H5zM14 3v6h5m-10 4h6m-6 4h4", ["close"] = "M6 6l12 12m0-12L6 18", ["dock"] = "M5 19h14M12 3v12m-5-5 5 5 5-5",
        ["phones"] = "M3 15v-3a9 9 0 0 1 18 0v3M3 13h4v8H5q-2 0-2-2zM21 13h-4v8h2q2 0 2-2z", ["bell"] = "M3 17h18l-2-3V9a7 7 0 0 0-14 0v5zm7 3q2 3 4 0", ["power"] = "M12 2v10M6 5a9 9 0 1 0 12 0", ["mic"] = "M9 5a3 3 0 1 1 6 0v7a3 3 0 1 1-6 0zM5 11a7 7 0 0 0 14 0M12 18v4",
        ["check"] = "M5 13l4 4L19 7", ["plus"] = "M12 5v14M5 12h14",
    };
    public static FrameworkElement Icon(string name, double size = 17, Brush? brush = null)
    {
        var solid = name is "win" or "play" or "pause" or "next" or "prev";
        var p = new Shape { Data = Geometry.Parse(paths[name]), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, StrokeThickness = name == "win" ? 0 : solid ? .7 : 1.85 };
        Bind(p, Shape.StrokeProperty, brush); if (solid) Bind(p, Shape.FillProperty, brush);
        return new Viewbox { Width = size, Height = size, Child = new Canvas { Width = 24, Height = 24, Children = { p } }, IsHitTestVisible = false };
    }
    static void Bind(FrameworkElement e, DependencyProperty p, Brush? b) { if (b != null) e.SetValue(p, b); else e.SetBinding(p, new System.Windows.Data.Binding { Path = new(TextElement_Foreground), RelativeSource = new(System.Windows.Data.RelativeSourceMode.Self) }); }
    static readonly DependencyProperty TextElement_Foreground = System.Windows.Documents.TextElement.ForegroundProperty;

    public static TextBlock Text(string s, double size = 13, int weight = 400, double opacity = 1) => new() { Text = s, FontSize = size, FontWeight = FontWeight.FromOpenTypeWeight(weight), Opacity = opacity, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    public static Button Button(object content, string name, Action click, string? back = null, double round = 12, Thickness? pad = null)
    {
        var b = new Button { Content = content, Background = back == null ? Brushes.Transparent : B(back) };
        SetRound(b, new(round)); if (pad is { } p) b.Padding = p;
        AutomationProperties.SetName(b, name); b.Click += (_, _) => click(); return b;
    }
    /// <summary>A quiet filled button with centred text.</summary>
    public static Button Pill(string text, Action click, string? icon = null) { var b = Button(icon == null ? Text(text, 12) : Row(7, Icon(icon, 15), Text(text, 12)), text.TrimEnd(' ', '↗'), click, "#ffffff12", 12, new(6, 9, 6, 9)); b.BorderBrush = B("#ffffff12"); b.BorderThickness = new(1); return b; }
    public static StackPanel Row(double gap, params UIElement[] items) => Stack(Orientation.Horizontal, gap, items);
    public static StackPanel Column(double gap, params UIElement[] items) => Stack(Orientation.Vertical, gap, items);
    static StackPanel Stack(Orientation o, double gap, UIElement[] items)
    {
        var s = new StackPanel { Orientation = o };
        foreach (FrameworkElement e in items) { if (s.Children.Count > 0) e.Margin = o == Orientation.Horizontal ? new(e.Margin.Left + gap, e.Margin.Top, e.Margin.Right, e.Margin.Bottom) : new(e.Margin.Left, e.Margin.Top + gap, e.Margin.Right, e.Margin.Bottom); s.Children.Add(e); }
        return s;
    }
    /// <summary>Things spread over equal columns with gaps between them.</summary>
    public static Grid Grid(int columns, double gap, params UIElement[] items)
    {
        var g = new Grid { Margin = new(-gap / 2) };
        for (int i = 0; i < columns; i++) g.ColumnDefinitions.Add(new());
        for (int i = 0; i < items.Length; i++)
        {
            if (i % columns == 0) g.RowDefinitions.Add(new() { Height = GridLength.Auto });
            var e = (FrameworkElement)items[i]; e.Margin = new(gap / 2); System.Windows.Controls.Grid.SetRow(e, i / columns); System.Windows.Controls.Grid.SetColumn(e, i % columns); g.Children.Add(e);
        }
        return g;
    }
    /// <summary>Left takes the room, right keeps its size.</summary>
    public static DockPanel Sides(UIElement left, UIElement right, Thickness? margin = null)
    {
        var d = new DockPanel { LastChildFill = true, Margin = margin ?? new() }; DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); d.Children.Add(left); return d;
    }
    public static DockPanel Title(string title, string side) { var t = Text(title, 16, 600); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level1); return Sides(t, Text(side, 11, 400, .85), new(0, 0, 0, 13)); }
    public static Border Card(UIElement child, string back = "#ffffff0c", double round = 13, Thickness? pad = null) => new() { Child = child, Background = B(back), CornerRadius = new(round), Padding = pad ?? new(12, 10, 12, 10) };
    public static Border Segments(string[] names, int selected, Action<int> pick)
    {
        var g = new UniformGrid { Rows = 1 };
        for (int i = 0; i < names.Length; i++)
        {
            int j = i; var b = Button(Text(names[i], 12, 500), names[i] + (i == selected ? ", selected" : ""), () => pick(j), i == selected ? "#ffffff23" : null, 10, new(6, 6, 6, 6));
            b.MinHeight = 27; if (i > 0) b.Margin = new(4, 0, 0, 0); g.Children.Add(b);
        }
        return new() { Background = B("#00000033"), CornerRadius = new(13), Padding = new(3), Margin = new(0, 0, 0, 12), Child = g };
    }
    public static ToggleButton Switch(string name, bool on, Action<bool> set) { var t = new ToggleButton { IsChecked = on, VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(t, name); t.Checked += (_, _) => set(true); t.Unchecked += (_, _) => set(false); return t; }      // not Click: Narrator flips a switch without one
    public static Slider Slider(string name, double value, Action<double> set, double min = 0, double max = 1)
    {
        var s = new Slider { Minimum = min, Maximum = max, Value = value, SmallChange = (max - min) / 50, LargeChange = (max - min) / 10 }; AutomationProperties.SetName(s, name);
        s.ValueChanged += (_, e) => { if (s.Tag == null) set(e.NewValue); };
        s.PreviewMouseWheel += (_, e) => { s.Value += Math.Sign(e.Delta) * (max - min) / 50; e.Handled = true; };
        return s;
    }
    /// <summary>Shows a value that came from Windows without sending it back.</summary>
    public static void Show(this Slider s, double v) { if (Math.Abs(s.Value - v) < .0005) return; s.Tag = 1; s.Value = v; s.Tag = null; }
    public static Border Line(Thickness? m = null) => new() { Height = 1, Background = B("#ffffff1c"), Margin = m ?? new(0, 12, 0, 10) };
    public static TextBlock Note(string s) { var t = Text(s, 11, 400, .72); t.TextWrapping = TextWrapping.Wrap; t.Margin = new(3, 12, 3, 0); t.LineHeight = 16; return t; }
    public static Image Picture(ImageSource? src, double size) { var i = new Image { Source = src, Width = size, Height = size, IsHitTestVisible = false }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
    public static Image AppIcon(string target, double size) { var i = Picture(null, size); _ = Fill(); return i; async Task Fill() => i.Source = await Catalog.Icon(target); }
    public static Border Cover(ImageSource? src, double size, double round) => new() { Width = size, Height = size, CornerRadius = new(round), Background = src == null ? B("#ffffff18") : new ImageBrush(src) { Stretch = Stretch.UniformToFill }, Child = src == null ? Icon("music", size * .45) : null };

    /// <summary>Draws an element to pixels for the compositor.</summary>
    public static BitmapSource Render(FrameworkElement e, double k, double? w = null, double? h = null)
    {
        System.Windows.Documents.TextElement.SetFontFamily(e, Font); System.Windows.Documents.TextElement.SetForeground(e, Brushes.White);
        e.Measure(new(w ?? double.PositiveInfinity, h ?? double.PositiveInfinity)); var s = new Size(w ?? e.DesiredSize.Width, h ?? e.DesiredSize.Height); e.Arrange(new(s)); e.UpdateLayout();
        var r = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(s.Width * k)), Math.Max(1, (int)Math.Ceiling(s.Height * k)), 96 * k, 96 * k, PixelFormats.Pbgra32); r.Render(e); r.Freeze(); return r;
    }

    /// <summary>A borderless window whose empty pixels show the glass window it belongs to.</summary>
    public static Window Clear(string title, nint owner, bool activates)
    {
        var w = new Window { Title = title, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, ShowActivated = activates, Background = Brushes.Transparent, FontFamily = Font, FontSize = 13, Foreground = Brushes.White, UseLayoutRounding = true, WindowStartupLocation = WindowStartupLocation.Manual, Left = -9999, Top = -9999, Width = 1, Height = 1 };
        TextOptions.SetTextRenderingMode(w, TextRenderingMode.Grayscale); TextOptions.SetTextFormattingMode(w, TextFormattingMode.Ideal);
        var i = new WindowInteropHelper(w) { Owner = owner }; var h = i.EnsureHandle();
        HwndSource.FromHwnd(h)!.CompositionTarget!.BackgroundColor = Colors.Transparent;
        Native.DwmExtendFrameIntoClientArea(h, new() { L = -1, R = -1, T = -1, B = -1 });
        Native.DwmSetWindowAttribute(h, 33, 1, 4); Native.DwmSetWindowAttribute(h, 3, 1, 4);      // square corners; no system open/close animation
        Native.SetWindowLongPtrW(h, Native.ExStyle, Native.GetWindowLongPtrW(h, Native.ExStyle) | 0x80 | (activates ? 0 : 0x08000000));
        return w;
    }
    public static nint Handle(this Window w) => new WindowInteropHelper(w).Handle;
    public static void Place(this Window w, Rect32 r) => Native.SetWindowPos(w.Handle(), 0, r.L, r.T, r.W, r.H, Native.NoActivate | Native.NoZ);
}
