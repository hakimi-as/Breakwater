using System.Runtime.InteropServices;
namespace Breakwater;

record struct Part(double X, double Y, double W, double H);
record Placed(nint Hwnd, uint Pid, long Created, string? Exe, string Monitor, Part Area, int Show);
record Layout(string Title, string Scene, string Finish, DateTime At, Placed[] Windows, Edge Dock, Edge Rail, Edge Rest)
{
    public bool Same(Layout o) => (Scene, Finish, Dock, Rail, Rest) == (o.Scene, o.Finish, o.Dock, o.Rail, o.Rest) && Windows.SequenceEqual(o.Windows);
    public Settings On(Settings s) => s with { Finish = Finish, DockEdge = Dock, RailEdge = Rail, DockRest = Rest };
}

/// <summary>The last six window layouts of this session. Positions only: no pictures, no text.</summary>
static class Rewind
{
    public static List<Layout> History { get; } = [];
    static Layout? undo; static bool restoring;
    public static bool CanUndo => undo != null;
    public static event Action? Changed;

    public static Part Normalise(Rect32 r, Rect32 work) => new((r.L - work.L) / (double)work.W, (r.T - work.T) / (double)work.H, r.W / (double)work.W, r.H / (double)work.H);
    /// <summary>Back to pixels on a work area that may have changed, always leaving a title bar to hold.</summary>
    public static Rect32 Fit(Part p, Rect32 work)
    {
        int w = Math.Clamp((int)Math.Round(p.W * work.W), 160, work.W + 16), h = Math.Clamp((int)Math.Round(p.H * work.H), 80, work.H + 16);      // 16: the unseen resize borders
        int x = Math.Clamp((int)Math.Round(work.L + p.X * work.W), work.L - w + 120, work.R - 120), y = Math.Clamp((int)Math.Round(work.T + p.Y * work.H), work.T, work.B - 40);
        return new(x, y, x + w, y + h);
    }

    static Layout Capture(string title)
    {
        var screens = Native.Screens(); var list = new List<Placed>();
        foreach (var w in Desktop.Windows)
        {
            var p = new Native.Placement { Length = Marshal.SizeOf<Native.Placement>() };
            if (screens.FirstOrDefault(s => s.Handle == w.Monitor) is not { } s || !Native.GetWindowPlacement(w.Hwnd, ref p)) continue;
            list.Add(new(w.Hwnd, w.Pid, w.Created, w.Exe, s.Name, p.Show == 1 && Native.GetWindowRect(w.Hwnd, out var seen) ? Normalise(seen, s.Work) : Normalise(p.Normal, Local(s, screens)), p.Show));     // a snapped window's "normal" place is the one it had before
        }
        return new(title, Scenes.Current, Store.Now.Finish, DateTime.Now, [.. list], Store.Saved.DockEdge, Store.Saved.RailEdge, Store.Saved.DockRest);
    }
    /// <summary>WINDOWPLACEMENT counts from the primary work area, not from the screen corner.</summary>
    static Rect32 Local(Screen32 s, Screen32[] all) { var p = all.FirstOrDefault(x => x.Primary) ?? s; int dx = p.Work.L - p.Bounds.L, dy = p.Work.T - p.Bounds.T; return new(s.Work.L - dx, s.Work.T - dy, s.Work.R - dx, s.Work.B - dy); }

    public static void Remember(string title)
    {
        if (restoring) return;
        var now = Capture(title);
        if (now.Windows.Length == 0 || History.Count > 0 && History[0].Same(now)) return;
        History.Insert(0, now); if (History.Count > 6) History.RemoveAt(6); Changed?.Invoke();
    }
    public static void Clear() { History.Clear(); undo = null; Changed?.Invoke(); }
    /// <summary>Where each window would go, for the ghost outline.</summary>
    public static Rect32[] Ghost(Layout l) { var all = Native.Screens(); return [.. l.Windows.Where(p => p.Show != 2 && Alive(p)).Take(12).Select(p => (all.FirstOrDefault(s => s.Name == p.Monitor) ?? all[0]) is var s && p.Show == 3 ? s.Work : Fit(p.Area, s.Work))]; }
    static bool Alive(Placed p) { Native.GetWindowThreadProcessId(p.Hwnd, out var pid); return pid == p.Pid && Native.IsWindow(p.Hwnd) && Native.Process(pid).created == p.Created; }

    public static string Restore(Layout l)
    {
        var before = Capture("Before Rewind"); int done = 0, skipped = 0; restoring = true;
        try
        {
            var all = Native.Screens();
            foreach (var p in l.Windows.Reverse())                                             // back to front, so the order comes back too
            {
                if (!Alive(p) || Native.IsHungAppWindow(p.Hwnd)) { skipped++; continue; }
                if (before.Windows.Contains(p)) { if (p.Show != 2) Native.SetWindowPos(p.Hwnd, 0, 0, 0, 0, 0, 0x4013); done++; continue; }      // not moved: only its order, so it stays snapped
                var s = all.FirstOrDefault(x => x.Name == p.Monitor) ?? all[0];
                var w = new Native.Placement { Length = Marshal.SizeOf<Native.Placement>() }; Native.GetWindowPlacement(p.Hwnd, ref w);
                w.Normal = Fit(p.Area, Local(s, all)); w.Show = p.Show == 2 ? 7 : p.Show == 3 ? 3 : 4; w.Flags = 4;                     // minimised or normal without stealing focus; asynchronous
                if (Native.SetWindowPlacement(p.Hwnd, w)) done++; else skipped++;                // a protected window says no
            }
        }
        finally { restoring = false; }
        Store.Set(l.On); if (Scenes.Current != l.Scene) { Scenes.Return(l.Scene); _ = Scenes.Tell(l.Scene); } undo = before; Changed?.Invoke();
        return skipped == 0 ? $"Layout restored · {Count(done)}" : $"{Count(done)} restored · {skipped} closed or protected";
    }
    static string Count(int n) => n == 1 ? "1 window" : n + " windows";
    public static string Undo() { if (undo is not { } u) return "Nothing to undo."; Restore(u); undo = null; Changed?.Invoke(); return "Previous layout is back."; }
}

record Scene(string Name, string Detail, string Finish, bool? AutoHide, int Look, string[] Exes, string[] Changes);

/// <summary>Presentation profiles. They never touch volume, radios or what is playing.</summary>
static class Scenes
{
    public static string Current { get; private set; } = "Personal";
    public static void Return(string name) { Current = name; Comfort.Read(); App.Shell?.Notches(); }
    public static readonly Scene[] All = [
        new("Studio", "Code & research", "Keel", false, 0, ["code", "chrome", "windowsterminal", "powershell"], ["Keel glass", "Dock stops always hiding", "Volt may perch"]),
        new("Cinema", "Low light", "Obsidian", true, 0, ["msedge", "spotify"], ["Obsidian glass", "Dock hides at the edge", "Volt stays out of the way"]),
        new("Gaming", "Quiet desktop", "Obsidian", true, 0, ["discord", "spotify"], ["Opaque, low-cost glass", "Dock hides at the edge", "No companion effects"]),
        new("Focus", "25 minutes", "Lagoon", null, 2, ["notepad", "code"], ["Lagoon glass", "25-minute timer", "Volt sleeps"]),
        new("After Hours", "Lanterns & music", "Ember", null, 2, ["spotify", "discord"], ["Ember glass", "Player on the dock", "Lantern light"]),
        new("Morning", "The 7 am Post", "Crystal", null, 1, ["explorer", "breakwater"], ["Crystal glass", "Daylight palette"]),
        new("Presentation", "Hide distractions", "Keel", null, 0, ["powerpnt", "chrome"], ["Names, notes and clips are hidden", "Notices stay quiet", "Volt stays out of the way"])];
    /// <summary>Private mode by hand: into Presentation and out of it.</summary>
    public static void Flip() => Return(Current == "Presentation" ? "Personal" : "Presentation");
    public static bool Quiet => Game.On || Current is "Gaming" or "Cinema" or "Presentation";
    /// <summary>Someone else may be looking: no names, notes, clips or tasks.</summary>
    public static bool Private => Current == "Presentation" || App.Locked;

    public static Task<string> Tell(string name) => Bridge.Request("volt", new() { ["profile"] = name, ["effects"] = !Quiet, ["sleep"] = name == "Focus", ["perch"] = !Quiet });
    public static async Task Apply(Scene s)
    {
        Rewind.Remember("Before " + s.Name); Return(s.Name);
        Store.Set(x => (x with { Finish = s.Finish, MiniPlayer = s.Name == "After Hours" || x.MiniPlayer }).Hiding(s.AutoHide ?? x.Hides));
        if (s.Name == "Focus") Focus.Start(); else if (Focus.On) Focus.Stop();
        var skipped = new List<string>();
        var pet = await Tell(s.Name);
        if (pet != "accepted" && Bridge.Has("volt")) skipped.Add("Volt");
        App.Notice(skipped.Count == 0 ? $"{s.Name}  ·  {s.Detail}" : $"{s.Name}  ·  skipped {string.Join(", ", skipped)}");
        App.Shell?.Refresh();
    }
}
