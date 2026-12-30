using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Breakwater;

/// <summary>A two-window operation. Unlike Rewind it never changes a scene, the shell, or unrelated windows.</summary>
static class AppPair
{
    public const string Left = "Kiro", Right = "ChatGPT";
    public static bool Busy { get; private set; }
    public static bool CanUndo => last.Count != 0;
    // Store identity and geometry only, even in memory. Never carry a chat title into history.
    sealed record Snapshot(AppWindow Window, Native.Placement Placement, Rect32 Bounds);
    sealed record Move(Snapshot Before, Snapshot After);
    static List<Move> last = [];

    public static bool Matches(AppWindow w, string app, IEnumerable<AppInfo> catalog)
    {
        if (w.AppId is { Length: > 0 } id)
        {
            var known = catalog.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (known != null) return known.Name.Equals(app, StringComparison.OrdinalIgnoreCase);
            if (app == Right && id.StartsWith("OpenAI.ChatGPT-Desktop_", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return string.Equals(Path.GetFileNameWithoutExtension(w.Exe), app, StringComparison.OrdinalIgnoreCase);
    }

    public static AppWindow[] Candidates(string app) =>
        [.. Desktop.Windows.Where(w => Matches(w, app, Catalog.Apps)).OrderBy(w => w.Hwnd)];

    public static AppWindow? Unique(AppWindow[] windows) => windows is [var only] ? only : null;

    public static AppInfo? Installed(string app)
    {
        var matches = Catalog.Apps.Where(a => a.Name.Equals(app, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    public static int Clean(int percent) => percent is 40 or 60 ? percent : 50;

    public static (Rect32 left, Rect32 right) Split(Rect32 work, int percent)
    {
        int seam = work.L + (int)Math.Round(work.W * Clean(percent) / 100d);
        return (work with { R = seam }, work with { L = seam });
    }

    // The visible frame excludes the transparent resize margin. Keep the common edge exact.
    public static Rect32 Outer(Rect32 target, Rect32 outer, Rect32 frame)
    {
        if (!outer.Covers(frame) || frame.W <= 0 || frame.H <= 0) return target;
        return new(target.L - (frame.L - outer.L), target.T - (frame.T - outer.T),
                   target.R + (outer.R - frame.R), target.B + (outer.B - frame.B));
    }

    static bool Ready(AppWindow w) => w.Created != 0 && Desktop.Same(w) && !Native.IsHungAppWindow(w.Hwnd);
    static Snapshot? Read(AppWindow w)
    {
        var p = new Native.Placement { Length = Marshal.SizeOf<Native.Placement>() };
        if (!Ready(w) || !Native.GetWindowPlacement(w.Hwnd, ref p) || !Native.GetWindowRect(w.Hwnd, out var r)) return null;
        if (Desktop.Describe(w.Hwnd, (uint)Environment.ProcessId) is not { } live ||
            live.Pid != w.Pid || live.Created != w.Created || live.AppId != w.AppId) return null;
        return new(live with { Title = "" }, p, r);
    }

    const uint Async = 0x4000, NoOwnerOrder = 0x200;
    public static bool MoveTo(AppWindow w, Rect32 r, bool raise)
        => Ready(w) && Native.SetWindowPos(w.Hwnd, 0, r.L, r.T, r.W, r.H,
            Async | NoOwnerOrder | Native.NoActivate | (raise ? 0u : Native.NoZ));

    static bool Blocked => App.Locked || Scenes.Private;
    static async Task<bool> Place(Snapshot before, Rect32 target, Screen32 screen)
    {
        var w = before.Window;
        bool Allowed() => !Blocked && !Desktop.Taken(screen.Handle) && Ready(w) &&
            !Desktop.Taken(Native.MonitorFromWindow(w.Hwnd, 2)) &&
            Native.ScreenOf(screen.Handle) is { } now && now.Name == screen.Name && now.Work == screen.Work;
        if (!Allowed()) return false;
        if (Native.IsIconic(w.Hwnd) || Native.IsZoomed(w.Hwnd))
        {
            var normal = before.Placement;
            normal.Flags = 4; // WPF_ASYNCWINDOWPLACEMENT, clear restore-to-maximized
            normal.Show = 4;  // SW_SHOWNOACTIVATE
            if (!Native.SetWindowPlacement(w.Hwnd, normal)) return false;
            for (int i = 0; i < 12 && (Native.IsIconic(w.Hwnd) || Native.IsZoomed(w.Hwnd)); i++) await Task.Delay(25);
        }
        // Crossing a DPI boundary can change the non-client margins after the first move.
        for (int i = 0; i < 2; i++)
        {
            if (!Allowed() || Native.IsIconic(w.Hwnd) || Native.IsZoomed(w.Hwnd) ||
                !Native.GetWindowRect(w.Hwnd, out var r)) return false;
            if (!MoveTo(w, Outer(target, r, Native.FrameRect(w.Hwnd)), true)) return false;
            for (int wait = 0; wait < 5; wait++)
            {
                await Task.Delay(30);
                if (!Allowed()) return false;
                if (Native.FrameRect(w.Hwnd) == target) return true;
            }
        }
        return false;
    }

    public static async Task<string> Restore(AppWindow left, AppWindow right, Screen32 screen, int percent)
    {
        if (Busy || Blocked || Desktop.Taken(screen.Handle)) return "Pair unavailable right now.";
        if (left.Hwnd == right.Hwnd || !Matches(left, Left, Catalog.Apps) || !Matches(right, Right, Catalog.Apps) ||
            Desktop.Taken(left.Monitor) || Desktop.Taken(right.Monitor) || Read(left) is not { } a || Read(right) is not { } b)
            return "A window changed. Choose the pair again.";
        var target = Split(screen.Work, percent);
        Busy = true;
        try
        {
            int done = 0;
            var changes = new List<Move>();
            foreach (var (before, area) in new[] { (a, target.left), (b, target.right) })
            {
                if (Read(before.Window) is not { } current ||
                    !Unchanged(current.Bounds, current.Placement.Show, before.Bounds, before.Placement.Show)) continue;
                if (await Place(before, area, screen)) done++;
                if (Read(before.Window) is { } after &&
                    (after.Bounds != before.Bounds || after.Placement.Show != before.Placement.Show))
                    changes.Add(new(before, after));
            }
            if (changes.Count > 0) last = changes;
            else if (done != 2) return "A window changed. Choose the pair again.";
            return done == 2 ? "Pair restored." : "Some windows could not fit. Check the layout or use Undo.";
        }
        finally { Busy = false; }
    }

    public static bool Unchanged(Rect32 current, int show, Rect32 expected, int expectedShow)
        => current == expected && show == expectedShow;

    public static async Task<string> Undo()
    {
        if (Busy || Blocked) return "Pair unavailable right now.";
        Busy = true;
        try
        {
            int done = 0;
            var changes = last;
            last = [];
            foreach (var change in changes)
            {
                var before = change.Before;
                var w = before.Window;
                if (Blocked || Desktop.Taken(w.Monitor) || Desktop.Taken(Native.MonitorFromWindow(w.Hwnd, 2)) || Read(w) is not { } current ||
                    !Unchanged(current.Bounds, current.Placement.Show, change.After.Bounds, change.After.Placement.Show)) continue;
                var p = before.Placement;
                if (Native.ScreenOf(w.Monitor) == null) continue;
                if (p.Show == 1)
                {
                    if (!Native.Screens().Any(s => s.Work.L < before.Bounds.R && s.Work.R > before.Bounds.L &&
                        s.Work.T <= before.Bounds.T + 20 && s.Work.B > before.Bounds.T)) continue;
                    if (!MoveTo(w, before.Bounds, false)) continue;
                }
                else
                {
                    p.Flags |= 4; // WPF_ASYNCWINDOWPLACEMENT
                    if (!Native.SetWindowPlacement(w.Hwnd, p)) continue;
                }
                await Task.Delay(120);
                if (Read(w) is { } actual && actual.Placement.Show == before.Placement.Show &&
                    (p.Show != 1 || actual.Bounds == before.Bounds)) done++;
            }
            return done == changes.Count ? "Previous positions restored." : "Some windows changed or could not be restored.";
        }
        finally { Busy = false; }
    }
}

static partial class Pages
{
    static FrameworkElement PairIcon(string app)
    {
        string? target = AppPair.Installed(app)?.Target ?? AppPair.Candidates(app).FirstOrDefault()?.Exe;
        if (target != null) return Ui.AppIcon(target, 32);
        var initial = Ui.Data(app[..1], 17, 660);
        initial.HorizontalAlignment = HorizontalAlignment.Center;
        initial.VerticalAlignment = VerticalAlignment.Center;
        return new Border {
            Width = 32, Height = 32, CornerRadius = new(9), Child = initial,
            Background = Comfort.HighContrast ? SystemColors.WindowBrush :
                Ui.B(app == AppPair.Left ? "#7960bb" : "#32474b")
        };
    }

    static Button PairTile(Notch n)
    {
        var icons = Ui.Row(5, PairIcon(AppPair.Left), PairIcon(AppPair.Right));
        var label = Ui.Column(3, Dim("Saved pair"), Ui.Text("Kiro & ChatGPT", 16, 620),
            Dim(AppPair.CanUndo ? "Undo available" : "Open side by side"));
        var tile = Ui.Button(Ui.Sides(Ui.Row(15, icons, label), Center(Ui.Icon("right", 18))),
            "Kiro & ChatGPT", () => n.Go("pair"), null, 18, new(16, 10, 16, 10));
        tile.Height = 124;
        tile.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        tile.Background = Comfort.HighContrast ? SystemColors.WindowBrush :
            new LinearGradientBrush(Finish.Css("#524675"), Finish.Css("#222236"), 28);
        tile.BorderThickness = new(1);
        tile.BorderBrush = Comfort.HighContrast ? SystemColors.WindowTextBrush : Ui.B("#ffffff18");
        return tile;
    }

    static PageView SavedPair(Notch n)
    {
        var displays = Native.Screens();
        int display = Math.Max(0, Array.FindIndex(displays, s => s.Handle == n.Screen.Handle));
        var chosen = new AppWindow?[2];
        var automatic = new bool[2];
        var body = Ui.Column(9, Head(n, "Saved pair", "", Soft("repeat", "Refresh", n.Rebuild)));
        int split = Store.Now.PairPercent;
        var sample = new Grid { Height = 112, ColumnDefinitions = { new(), new() { Width = new(4) }, new() } };
        void Resize(int value)
        {
            split = value;
            sample.ColumnDefinitions[0].Width = new(value, GridUnitType.Star);
            sample.ColumnDefinitions[2].Width = new(100 - value, GridUnitType.Star);
        }
        Resize(split);
        foreach (var (app, column) in new[] { (AppPair.Left, 0), (AppPair.Right, 2) })
        {
            var box = Panel_(Center(Ui.Column(7, Center(PairIcon(app)), Center(Ui.Text(app, 13, 600)))));
            Grid.SetColumn(box, column);
            sample.Children.Add(box);
        }
        body.Children.Add(Panel_(sample, 9));
        var ratios = new[] { "40 / 60", "50 / 50", "60 / 40" };
        var buttons = new Border();
        void DrawRatios() => buttons.Child = Seg(ratios, (split - 40) / 10, i => {
            Resize(40 + i * 10);
            DrawRatios();
            if (Store.Now.PairPercent != split) Store.Set(s => s with { PairPercent = split });
        });
        DrawRatios();
        body.Children.Add(Gap(buttons, 9));
        if (displays.Length > 1)
        {
            var names = displays.Select((s, i) => $"{Lang.S("Display")} {i + 1} · {s.Bounds.W} × {s.Bounds.H}" +
                (s.Primary ? " · " + Lang.S("Main") : ""));
            body.Children.Add(Gap(Choice("Display", names, display, i => display = i, n), 9));
        }
        var note = Say("Choose a window for each app. Undo leaves other windows alone.");
        var restore = Cta("Restore pair", async () =>
        {
            if (display >= displays.Length || chosen[0] is not { } left || chosen[1] is not { } right || AppPair.Busy) return;
            // A second window may have appeared since opening the picker.
            Desktop.Scan();
            if ((automatic[0] && AppPair.Unique(AppPair.Candidates(AppPair.Left))?.Hwnd != left.Hwnd) ||
                (automatic[1] && AppPair.Unique(AppPair.Candidates(AppPair.Right))?.Hwnd != right.Hwnd))
            {
                n.Rebuild();
                return;
            }
            n.Shut(false);
            var result = await AppPair.Restore(left, right, displays[display], split);
            // Neither window is activated while it moves. A closed notch that keeps the keyboard would stay large over the title bars.
            if (Native.GetForegroundWindow() == n.Win.Handle() && !Native.IsIconic(left.Hwnd)) Native.SetForegroundWindow(left.Hwnd);
            App.Notice(Lang.S(result));
        });
        void Enable() => restore.IsEnabled = chosen.All(w => w != null) && !AppPair.Busy && displays.Length > 0;
        void AddApp(int index, string app)
        {
            var windows = AppPair.Candidates(app);
            if (windows.Length == 0)
            {
                var installed = AppPair.Installed(app);
                var open = Cta(Lang.S("Open") + " " + app, async () =>
                {
                    if (installed == null || AppPair.Candidates(app).Length != 0 || Scenes.Private || App.Locked) return;
                    n.Shut(false);
                    if (await Catalog.Launch(installed.Target) is { } why) App.Fail(why);
                }, null, true);
                open.IsEnabled = installed != null;
                body.Children.Add(Gap(Ui.Sides(Dim(installed == null ? "Open the app, then refresh." : "No open window"), open), 8));
                return;
            }
            if (AppPair.Unique(windows) is { } only)
            {
                chosen[index] = only;
                automatic[index] = true;
                body.Children.Add(Gap(Ui.Sides(Ui.Text(app, 13), Ui.Icon("check", 16, Tiles.Mint)), 9));
                return;
            }
            // Window titles are shown only in the live picker. Never serialize them.
            var choices = windows.Select((v, i) => $"{app} {i + 1} · {v.Title}").Prepend(Lang.S("Choose window") + " · " + app);
            body.Children.Add(Gap(Choice(app, choices, 0, i => { chosen[index] = i == 0 ? null : windows[i - 1]; Enable(); }, n), 9));
        }
        AddApp(0, AppPair.Left);
        AddApp(1, AppPair.Right);
        Enable();
        body.Children.Add(Gap(note, 9));
        var undoPair = Cta("Undo restore", async () =>
        {
            if (AppPair.Busy || !AppPair.CanUndo) return;
            n.Shut();
            App.Notice(Lang.S(await AppPair.Undo()));
        }, "repeat", true);
        undoPair.IsEnabled = AppPair.CanUndo && !AppPair.Busy;
        body.Children.Add(Gap(Equal(undoPair, restore), 10));
        bool show = Store.Now.ShowPair;
        body.Children.Add(Gap(Line_("layout", "Show on Personal", "Turn off to show the second widget",
            show ? Ui.Icon("check", 16, Tiles.Mint) : Dim("Off"), () => Set(n, s => s with { PairOnHome = !show })), 8));
        return new(Tall(body, 570), Key: () => $"{Scenes.Private}|{AppPair.Busy}|{AppPair.CanUndo}|{Store.Now.ShowPair}");
    }
}
