using System.Text.Json.Nodes;
namespace Breakwater;

/// <summary>Version 11: the rules of qa/acceptance.csv and the order of events in qa/traces.json, with a clock of their own and nothing real behind them.</summary>
static partial class SelfTest
{
    static void Home_()
    {
        var d = Boards.First; Is(d.Length == 12 && Boards.Clean((int[]?)null).SequenceEqual(d) && Boards.Clean([1, 2]).SequenceEqual(d), "HOME-03 a layout of the wrong size falls back"); var hid = Boards.Put(d, 0, 0, -1); Is(hid[0] == -1 && hid[2] == d[2] && Boards.Clean(hid).SequenceEqual(hid), "HOME-03 a hidden slot stays hidden, in its own workspace only");
        Is(Boards.Put(d, 0, 0, 2) is [2, 1, ..] && Boards.Swap(Boards.Swap(d, 3), 3).SequenceEqual(d), "HOME-03 choosing the other slot's widget changes places"); Is(Boards.Clean([99, 0, 3, 3, .. d[4..]]) is [1, 2, 3, -1, ..], "unknown and double widgets are dropped");
        var f = new Follower(); var map = Boards.Follows(); Is(f.See("code", 0, true, map, 1) == -1 && f.See("code", 0, true, map, 1.3) == -1 && f.See("code", 0, true, map, 1.7) == 1, "HOME-05 one change, after the app has stayed"); Is(f.See("code", 1, true, map, 2.5) == -1 && f.See("breakwater", 1, true, map, 4) == -1 && f.See("explorer", 1, true, map, 9) == -1, "HOME-05 the shell and Breakwater change nothing"); f.See("spotify", 1, true, map, 10); f.See("code", 1, true, map, 10.3); Is(f.See("spotify", 1, true, map, 10.7) == -1, "HOME-05 passing through does not count"); Is(new Follower().See("code", 0, false, map, 99) == -1, "HOME-04 a pinned workspace stays");
        Is(Boards.Clean([new Float(1, "A", 4, double.NaN, false), new(2, "A", 4, -1, true), new(2, "B", 0, 0, true), new(77, "A", 0, 0, false)]) is [{ Id: 2, X: 1, Y: 0, Screen: "A" }], "a widget is out once, and in reach");
        Is(Group.Clean([new("  ", [new("A", "a"), new("A", "A"), new("", "x")]), new("Work", null!)]) is [{ Name: "Group", Apps.Length: 1 }], "START-02 a group keeps each app once");
    }
    static void Grammar()
    {
        Is(Commands.Read(" focus  25 ") is { Verb: "focus", Number: 25, Error: null } && Commands.Read("timer 5m") is { Verb: "focus", Number: 5 } && Commands.Read("Volume 35%") is { Verb: "volume", Number: 35 }, "CMD-01 numbers and units"); Is(Commands.Read("volume 101")?.Error != null && Commands.Read("volume -1")?.Error != null && Commands.Read("focus 0")?.Error != null && Commands.Read("timer 91")?.Error != null && Commands.Read("volume 0") is { Error: null }, "CMD-02 out of range says so");
        foreach (var s in new[] { "shutdown", "shut down", "restart", "sign out", "sleep", "cmd /c calc", "powershell -c x", "rm -rf /", "focus 25 & calc", "" }) Is(Commands.Read(s) == null, "CMD-02 START-04 not a command: " + s); string[] apps = ["Spotify", "Visual Studio Code", "Visual Studio", "Notepad"]; string[] Of(string q) => Commands.Named(apps, a => a, q); Is(Of("spotify") is ["Spotify"] && Of("visual studio") is ["Visual Studio"] && Of("visual").Length == 2, "CMD-03 an exact name is taken, a shared start is asked about"); Is(Of(@"C:\Windows\System32\calc.exe").Length == 0 && Of("spotify --remote").Length == 0 && Of("").Length == 0, "CMD-02 a path or an argument opens nothing"); Is(Commands.Examples.All(e => Commands.Read(e) is { Error: null }), "every example works");
    }
    static void Timer_()
    {
        var clock = Focus.Clock; long now = 1000; int ends = 0; void End() => ends++; Focus.Clock = () => now; Focus.Finished += End; try
        {
            Focus.Start(1); now += 30_000; now += 120_000; Focus.Check(); Focus.Check(); Is(ends == 1 && !Focus.On, "FOCUS-02 timer wake: one finish after sleep, and no new start"); Focus.Snooze(); now += 299_000; Focus.Check(); Is(ends == 1, "FOCUS-04 not before five minutes"); now += 1000; Focus.Check(); Focus.Check(); Is(ends == 2 && !Focus.MaySnooze, "FOCUS-04 once more after five minutes"); Focus.Snooze(); now += 999_000; Focus.Check(); Is(ends == 2, "FOCUS-04 and never a third time");
            Focus.Start(25); now += 3000; Is(Focus.Left == TimeSpan.FromSeconds(1497), "MUSIC-01 the timer goes on while music moves"); Focus.Pause(true); now += 60_000; Is(Focus.Left == TimeSpan.FromSeconds(1497), "FOCUS-01 what is left stays while paused"); Focus.Stop();
            Focus.Start(25); Focus.More(5); Is(Focus.Left == TimeSpan.FromMinutes(30) && Focus.Length == Focus.Left, "FOCUS-05 five minutes more"); Focus.Pause(true); Focus.More(5); Is(Focus.Left == TimeSpan.FromMinutes(35) && !Focus.Paused, "FOCUS-06 a paused timer goes on with them"); Focus.Start(178); Focus.More(5); Is(Focus.Left == TimeSpan.FromMinutes(178), "FOCUS-07 three hours at most"); Focus.Stop();
            var at = DateTimeOffset.UtcNow; ends = 0; Focus.Resume(new(at.AddMinutes(-3), 0, 1_500_000, false), at); Focus.Resume(null, at); Is(ends == 1 && !Focus.On, "FOCUS-02 a timer that ran out while closed is told once"); Focus.Resume(new(at.AddMinutes(4), 0, 1_500_000, false, 2), at); Is(Focus.On && Focus.Kind == 2 && Math.Abs(Focus.Left.TotalMinutes - 4) < .01, "FOCUS-01 a running timer goes on after a restart"); Focus.Stop(); Focus.Resume(new(at, 90_000, 1_500_000, true), at.AddDays(2)); Is(Focus.Paused && Focus.Left == TimeSpan.FromSeconds(90), "FOCUS-01 a paused one too"); Focus.Stop(); Is(!Focus.On && ends == 1, "ending by hand is not finishing");
            Stopwatch11.Reset(); Stopwatch11.Toggle(); now += 5000; Focus.Choose(1); Is(Stopwatch11.Elapsed.TotalSeconds == 5 && Focus.Left == TimeSpan.FromMinutes(5), "FOCUS-03 the stopwatch and a break do not touch each other"); Stopwatch11.Toggle(); now += 5000; Is(Stopwatch11.Elapsed.TotalSeconds == 5, "FOCUS-03 it stops"); Stopwatch11.Reset(); Focus.Choose(0);
        }
        finally { Focus.Finished -= End; Focus.Clock = clock; }
    }
    static void Upgrade() => Apart(path =>
    {
        File.WriteAllText(path, """{"Version":10,"Finish":"Rose","Pins":[{"Name":"A","Target":"a"}],"Tomorrow":{"x":[1,2]},"NotchPages":["note"]}"""); Store.Load(); Is(Store.Now is { Finish: "Rose", Pins.Length: 1, NotchHome: true, NotchPages: ["note"] }, "BASE-01 a version 10 profile keeps its choices"); Store.Set(s => s with { NotchSpace = 3 }); Store.Load(); Store.Set(s => s with { NotchSpace = 4 });
        Is(JsonNode.Parse(File.ReadAllText(path))!["Tomorrow"]?["x"]?[1]?.GetValue<int>() == 2, "BASE-01 what it does not know is written back"); Is(JsonNode.Parse(File.ReadAllText(path + ".v10"))!["Version"]!.GetValue<int>() == 10 && !File.Exists(path + ".v11"), "BASE-01 one copy of the old file, however often it starts"); Store.Set(s => s with { NotchHome = false }); Store.Load(); Is(Store.Now is { NotchHome: false, Finish: "Rose", HideTaskbar: true }, "BASE-02 version 10's notch comes back and the taskbar is not touched");
        Is(Settings.Diff(new(), new() { WidgetBlur = 9 }) == Touch.Widget && Settings.Diff(new(), new() { NotchSpace = 2 }) == Touch.Notch, "a change reaches only what it concerns");
    });
}
