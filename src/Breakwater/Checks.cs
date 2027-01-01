namespace Breakwater;

/// <summary>The rules added with Eclipse, and the replay traces that came with its design. Everything here runs on fakes.</summary>
static partial class SelfTest
{
    static PowerFlow Flow(out DryPower os) { os = new(); return new(os); }
    static void Power_()
    {
        var f = Flow(out var os);
        foreach (var l in new[] { Layer.Account, Layer.Power }) { f.Open(l); f.Back(); } Is(os.Asked.Count == 0 && f.At == Layer.Start, "S01 opening and closing the menus asks Windows for nothing");
        f.Open(Layer.Start); f.Choose(PowerAct.Lock).Wait(); Is(os.Asked is [PowerAct.Lock] && f.At == Layer.Start, "S06 one press of Lock is one request");
        os.Asked.Clear(); f.Open(Layer.Power); f.Choose(PowerAct.Sleep).Wait(); f.Open(Layer.Power); f.Choose(PowerAct.Hibernate).Wait(); Is(os.Asked is [PowerAct.Sleep, PowerAct.Hibernate], "S08 Sleep and Hibernate are one request each, never swapped");
        Is(WindowsPower.Plan(PowerAct.Sleep) == ("suspend", 0) && WindowsPower.Plan(PowerAct.Hibernate) == ("suspend", 1) && WindowsPower.Plan(PowerAct.ShutDown) == ("exit", 8) && WindowsPower.Plan(PowerAct.Restart) == ("exit", 2) && WindowsPower.Plan(PowerAct.SignOut) == ("exit", 0), "S08 S10 each action has its own Windows call");
        Is(Enum.GetValues<PowerAct>().All(a => WindowsPower.Plan(a).call != "exit" || (WindowsPower.Plan(a).flag & 0x14) == 0), "S10 nothing is ever forced");
        foreach (var a in new[] { PowerAct.ShutDown, PowerAct.Restart, PowerAct.SignOut })
        {
            f = Flow(out os); f.Open(Layer.Power); f.Choose(a).Wait(); Is(f.At == Layer.Confirm && os.Asked.Count == 0, $"S09 {a} asks first"); f.Back(); Is(os.Asked.Count == 0 && f.At == (a == PowerAct.SignOut ? Layer.Account : Layer.Power) && f.Act == a, $"S09 cancelling {a} goes back to it");
            f.Choose(a).Wait(); f.Confirm().Wait(); f.Confirm().Wait(); Is(os.Asked.Count == 1 && os.Asked[0] == a && f.At == Layer.Pending, $"S10 {a} is asked once and stays pending"); f.Reset(); Is(f.At == Layer.Pending, "S10 closing Start does not forget a request"); f.Stopped(); Is(f.At != Layer.Pending && f.Error != null, "S11 a session that was kept leaves nothing pending");
        }
        f = Flow(out os); os.Refusal = "Denied"; f.Open(Layer.Power); f.Choose(PowerAct.Restart).Wait(); f.Confirm().Wait(); Is(f.At == Layer.Confirm && f.Error == "Denied", "S11 a refusal is shown and can be tried again"); os.Refusal = null; f.Confirm().Wait(); Is(os.Asked.Count == 2, "S11 Retry asks again");
        f = Flow(out os); os.Missing = [PowerAct.Hibernate]; Is(!f.Items(Layer.Power).Contains(PowerAct.Hibernate) && f.Items(Layer.Power) is [PowerAct.Sleep, PowerAct.ShutDown, PowerAct.Restart], "S07 Hibernate is left out where it does not exist, and the order stays");
        f.Open(Layer.Power); os.Why = "Managed"; f.Choose(PowerAct.Sleep).Wait(); Is(os.Asked.Count == 0 && f.Error == "Managed" && f.At == Layer.Power, "S05 S07 what is allowed is checked again on the press");
        var gate = new TaskCompletionSource(); f = Flow(out os); os.Wait = gate.Task; f.Open(Layer.Power); var first = f.Choose(PowerAct.Sleep); f.Choose(PowerAct.Sleep).Wait(); f.Choose(PowerAct.Restart).Wait(); gate.SetResult(); first.Wait(); Is(os.Asked is [PowerAct.Sleep], "S10 presses while Windows is answering are dropped");
        byte[] caps = new byte[76]; Is(!WindowsPower.Offers(PowerAct.Sleep, caps) && !WindowsPower.Offers(PowerAct.Hibernate, caps), "S07 no capability, no offer"); caps[20] = 1; caps[6] = 1; Is(WindowsPower.Offers(PowerAct.Sleep, caps) && !WindowsPower.Offers(PowerAct.Hibernate, caps), "S07 Modern Standby sleeps; hibernation needs its file"); caps[8] = 1; Is(WindowsPower.Offers(PowerAct.Hibernate, caps), "S07 and is there with it");
        Is(Account.Shown("someone@example.com", "sam@example.com") == "sam" && Account.Shown("Sam Lee", "x") == "Sam Lee" && Account.Shown(null, "") == "You", "an e-mail address is never the name on Start"); Is(App.Power is DryPower, "this test cannot reach the real power calls");
        Is(Math.Abs(Bezier.At(.5, .25, .25, .75, .75) - .5) < 1e-4 && Bezier.At(1, .19, .82, .19, 1.04) == 1 && Bezier.At(.6, .19, .82, .19, 1.04) > .95, "curves follow the design's own");
    }
    /// <summary>Runs with settings in a folder of their own.</summary>
    static void Apart(Action<string> test)
    {
        var keep = Store.Folder; Store.Folder = Path.Combine(Path.GetTempPath(), "bw-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Store.Folder);
        try { test(Path.Combine(Store.Folder, "settings.json")); } finally { Directory.Delete(Store.Folder, true); Store.Folder = keep; Store.Load(); }
    }
    static Heard H(string k, bool def = false, bool calls = false, bool head = true) => new(k, head, def, calls);
    static readonly Heard spk = H("S", true, head: false), quiet = H("S", head: false);
    static void Arriving()
    {
        var r = new Arrivals(); Is(r.Feed(0, [H("A", true), H("B")]) is [("A", What.Current)], "D01 the headset in use at start is shown once, the others are not"); Is(r.Feed(1, [H("A", true), H("B")]).Length == 0, "D01 and the same news is no news");
        r = new(); Is(r.Feed(0, [spk]).Length == 0, "D01 plain speakers at start stay silent"); int seen = 0; double t = 1;
        for (int i = 0; i < 5; i++, t += 20) { seen += r.Feed(t, [quiet, H("A", true)]).Count(n => n == ("A", What.Connected)); r.Feed(t + 9, [spk]); var g = r.Feed(t + 11, [spk]); if (i == 0) Is(g is [("A", What.Gone), ("S", What.Fallback)], "D05 a true unplug says where sound went, after the grace"); } Is(seen == 5, "D02 five reconnections, five introductions");
        r = new(); r.Feed(0, [H("A", true), H("B")]); Is(r.Feed(30, [H("A"), H("B", true)]) is [("B", What.Output)], "a switch between two connected headsets is shown");
        r = new(); r.Feed(0, [H("A", true)]); r.Feed(20, []); Is(r.Feed(21.3, []) is [("A", What.Gone), (null, What.Silence)], "D06 no active output is said only once it is certain");
        r = new(); r.Feed(0, [spk]); Is(r.Feed(5, [spk, H("A"), H("B")]).Length == 2 && r.Feed(6, [quiet, H("A"), H("B", true)]) is [("B", What.Roles)], "D06 two at once, then the default settles in place");
    }
    static void Notch_()
    {
        var a = new Acts(); a.Put(new("music", Rank.Music, "music")); a.Put(new("focus", Rank.Focus, "timer")); var (one, two, more) = a.See(0); Is(one!.Id == "music" && two!.Id == "focus", "N03 the timer comes out beside the song"); a.Chosen = "focus"; Is(a.See(0).First!.Id == "focus", "N03 choosing swaps them"); a.Chosen = null;
        a.Put(new("mic", Rank.Mic, "call")); a.Put(new("device", Rank.Device, "device", 6.5)); a.Put(new("level", Rank.Level, "device", 3.3)); (one, two, more) = a.See(2); Is(one!.Id == "mic" && two!.Id == "device" && more.Length == 3, "N03 two at most are shown and the rest are kept"); a.Put(new("level", Rank.Level, "device", 4)); Is(a.See(2).Second!.Id == "device" && a.Next == 4, "N08 a held volume key cannot push a headset away");
        a.Drop("mic"); (one, two, more) = a.See(8); Is(one!.Id == "music" && two!.Id == "focus" && more.Length == 0, "N03 when the short ones run out, the song and the timer are back"); a.Put(new("message", (Rank)42, "message", Private: true)); Is(a.See(8, true) is { First.Id: "focus" } or { First.Id: "music" } && a.See(8, true).First!.Id != "message" && a.See(8).First!.Id == "message", "N06 while presenting, a private one is passed over and the next one shows"); Is(new NotchState() is { Open: false }, "at rest it is closed");
        var clock = Focus.Clock; try { long now = 100; Focus.Clock = () => now; int starts = 0; void Count() { if (Focus.On) starts++; } Focus.Changed += Count; Focus.Start(25); Focus.Changed -= Count; Is(Focus.Deadline == 1_500_100 && starts == 1, "N03 one start, one deadline"); now = 60_100; Focus.Pause(true); now = 90_100; Focus.Pause(false); Is(Focus.Deadline == 1_530_100 && Focus.Left == TimeSpan.FromMinutes(24), "a pause moves the deadline by its own length"); now = 9_000_000; int done = 0; void End() => done++; Focus.Finished += End; Focus.Check(); Focus.Check(); Focus.Finished -= End; Is(done == 1 && !Focus.On, "a timer that ran out during sleep ends once"); } finally { Focus.Stop(); Focus.Clock = clock; }
        var p = new Pausing(); Is(p.Begins(true, "app", "S", true, "out") && !p.Ends("app", "T", false, "out"), "N04 another song meanwhile is not started"); p.Begins(true, "app", "S", true, "out"); p.Touched(); Is(!p.Ends("app", "S", false, "out"), "N04 a press by the user ends our claim"); p.Begins(true, "app", "S", true, "out"); Is(!p.Ends("app", "S", false, "headset"), "N04 a new output is not played to"); p.Begins(true, "app", "S", true, "out"); Is(p.Ends("app", "S", false, "out") && !p.Ends("app", "S", false, "out"), "N04 what we paused goes on, once"); Is(!p.Begins(false, "app", "S", true, "out"), "N04 off unless asked for");
        var s = new NotchState(); s.Hover(0, true); Is(!s.Tick(.3, true, false, "music") && s.Tick(.34, true, false, "music") && s.Peek, "N01 330 ms of rest opens a peek"); s.Hover(1, false); Is(!s.Tick(1.2, true, true, "music") && s.Peek && !s.Tick(1.3, true, false, "music") && s.Tick(1.4, true, false, "music") && !s.Open, "N01 390 ms away closes it, but never while something is held");
        s.Hover(2, true); s.Tick(2.4, true, false, "music"); s.Click("today"); s.Hover(3, false); Is(!s.Tick(9, true, false, "music") && s.Pinned && s.Page == "today", "N01 a click during a peek keeps it open"); Is(!s.Show("device", 9, 4.8) && s.Page == "today", "N01 an event cannot turn a page in use"); s.Click("clips", "bin"); s.Back(); Is(s.Page == "bin" && s.Open, "N01 back is one page first"); s.Back(); Is(!s.Open, "N01 then it closes");
        Is(s.Show("device", 10, 4.8) && s.Passing && !s.Tick(14, true, false, "music") && s.Tick(14.9, true, false, "music") && !s.Open, "D03 a card stays 4.8 s"); s.Show("device", 20, 4.8); s.Hover(21, true); s.Tick(26, true, false, "music"); Is(s.Open, "D03 and longer under the pointer"); s.Hover(27, false); Is(s.Tick(28.3, true, false, "music") && !s.Open, "D03 until it is left"); s.Hover(30, true); Is(!s.Tick(40, false, false, "music"), "N01 with hover off only a click opens it");
        foreach (double at in new[] { 0, .3, .5, .7, 1 }) foreach (var (w, h) in new[] { (2.0, 2.0), (88, 28), (166, 32), (422, 380) }) { var o = NotchShape.Outline(280, 0, w, h, 14, 32, at); Is(o.All(v => float.IsFinite(v.X) && float.IsFinite(v.Y) && v.Y >= -.01 && v.Y <= h + .01) && Math.Abs(o.Average(v => v.X) - 280) < 1, $"N02 the outline is whole and centred at {at}, {w}"); }
        Is(NotchShape.BubbleAt(166) - NotchShape.Bubble / 2 - (NotchShape.Shift + 83) == NotchShape.Air, "the timer stands 8 beside the song"); Is(Pages.Known(["gone", "note", "note", "music"]) is ["note", "music"] && Pages.Known([]) == Pages.First && Pages.Known(["more"]) == Pages.First, "N07 unknown, double and retired pages are dropped"); Is(Pages.Pair(["focus"]) is ["focus", "weather"] && Pages.Pair(["x", "prayer", "prayer"]) is ["prayer", "weather"], "N07 there are always two widgets");
        Is(Battery.Low(20, 100) && !Battery.Low(19, 20) && Battery.Low(10, 20) && !Battery.Low(9, 10), "N08 a low battery is said twice, not every per cent"); Is(Things.Icon(["Input.Mouse"]) == "mouse" && Things.Icon(["Audio.Headphone"]) == null && Things.Icon(null) == null, "N08 audio is left to the audio cards");
    }
    static void Daily()
    {
        Is(Calc.Work("12 * (3 + 4)").value == 84 && Calc.Work("-2^2").value == -4 && Calc.Work("2^-1").value == .5 && Calc.Work("50% * 80").value == 40 && Calc.Work("1,000/8").value == 125, "P04 sums"); Is(Calc.Work("1/0").error != null && Calc.Work("2+").error != null && Calc.Work("rm -rf").error != null && Calc.Work(new string('(', 150)).error != null && Calc.Work("9^9^9^9").error != null && Calc.Work("") == (null, null), "P04 anything else is explained");
        var l = Lyrics.Parse("[ti:x]\n[00:10.50]b\n[00:02.5][01:00]a\nno time"); Is(l is [{ Text: "a" }, { Text: "b" }, { Text: "a" }] && l[1].At == TimeSpan.FromSeconds(10.5) && Lyrics.At(l, TimeSpan.Zero) == -1 && Lyrics.At(l, TimeSpan.FromSeconds(30)) == 1, "N05 lyrics follow their own times");
        l = Lyrics.Parse("[00:10.00]<00:10.00>One <00:10.50>two<00:11.25>\n[00:20.00]three\n[00:22.00]\n[00:40.00]four"); Is(l is [{ Text: "One two", Words: [{ Start: 0, Length: 3 }, { Start: 4, Length: 3 }], End: not null }, { Text: "three", Words: null }, { Text: "four", End: null }] && l[0].End == TimeSpan.FromSeconds(11.25) && l[1].End == TimeSpan.FromSeconds(22), "L01 word times and line ends are read, and never made up");
        Is(Lyrics.Play(l, 9) is { Open: false, Next: 9.65 } && Lyrics.Play(l, 9.7) is { Open: true, Line: -1, Note: false } && Lyrics.Play(l, 10.1) is { Open: true, Line: 0, Next: 12.75 } && Lyrics.Play(l, 13) is { Open: false } && Lyrics.Play(l, 19.7) is { Open: true, Line: -1 }, "L02 opens just before the words and closes for a long gap");
        var q = Lyrics.Parse("[00:01.00]a\n[00:10.00]b\n[00:12.00]c"); Is(Lyrics.Play(q, 3) is { Line: 0, Next: 6 } && Lyrics.Play(q, 7) is { Open: true, Note: true, Next: 10 } && Lyrics.Play(q, 11) is { Line: 1, Next: 12 } && Lyrics.Play(q, 30) is { Open: false, Next: double.PositiveInfinity } && Lyrics.Play([], 5) is { Open: false }, "L02 a middling gap shows a note, and the last line lets go");
        var web = new System.Text.Json.Nodes.JsonObject { ["hasWordSync"] = true, ["syncedLyrics"] = "[00:01.00]plain", ["lyricsfile"] = "version: '1.0'\nmetadata:\n  title: x\nlines:\n- text: It's on\n  start_ms: 61500\n  end_ms: 63000\n  words:\n  - text: 'It''s '\n    start_ms: 61500\n  - text: \"on\"\n    start_ms: 62250\n" }; l = Lyrics.Parse(Lyrics.From(web)); Is(l is [{ Text: "It's on", Words.Length: 2 }] && l[0].Words![1].At == TimeSpan.FromSeconds(62.25) && l[0].End == TimeSpan.FromSeconds(63), "L03 word times from LRCLIB");
        web["lyricsfile"] = "lines:\n- text: |\n    odd\n"; Is(Lyrics.Parse(Lyrics.From(web)) is [{ Text: "plain" }] && Lyrics.Plain("Song - Remastered 2011") == "Song" && Lyrics.Plain("Song (feat. X)") == "Song" && !new Settings().NotchLyrics && new Settings { NotchLyricsShift = 9 }.Clean().NotchLyricsShift == 1.5 && new Settings { NotchLyricsShift = double.NaN }.Clean().NotchLyricsShift == 0, "L03 an odd file falls back to its lines; off until asked for");
        var days = Prayer.Parse(System.Text.Json.Nodes.JsonNode.Parse("""{"prayerTime":[{"date":"31-Mac-2026","fajr":"06:01:00","syuruk":"07:15:00","dhuhr":"13:20:00","asr":"16:25:00","maghrib":"19:24:00","isha":"20:33:00"},{"date":"01-Apr-2026","fajr":"06:00:00","syuruk":"07:14:00","dhuhr":"13:19:00","asr":"16:25:00","maghrib":"19:24:00","isha":"20:33:00"},{"date":"02-Apr-2026","fajr":"06:00:00","syuruk":"05:14:00","dhuhr":"13:19:00","asr":"16:25:00","maghrib":"19:24:00","isha":"20:33:00"}]}""")); DateTimeOffset K(int d, int h, int m) => new(2026, d > 30 ? 3 : 4, d, h, m, 0, TimeSpan.FromHours(8));
        Is(days.Count == 2 && Prayer.Next(K(31, 6, 30), days)!.Name == "Zohor" && Prayer.Next(K(31, 21, 0), days)!.At == K(1, 6, 0) && Prayer.Next(K(31, 21, 0).ToOffset(TimeSpan.Zero), days)!.Name == "Subuh", "P02 the next prayer, past sunrise, midnight and time zones; a broken day is refused"); Is(Prayer.Next(K(2, 9, 0), days) == null, "P02 no timetable, no time");
        Is(Rates.Stale(new("USD", "MYR", 4, new(2026, 1, 1)), new(2026, 1, 9)) && !Rates.Stale(new("USD", "MYR", 4, new(2026, 1, 2)), new(2026, 1, 5)), "P04 an old rate is called old");
        var at = new DateTimeOffset(2026, 5, 1, 12, 0, 0, TimeSpan.FromHours(8)); var t = Desk.Read("Call home 18:30", at); Is(t.Text == "Call home" && t.Due == new DateTimeOffset(2026, 5, 1, 18, 30, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 5, 1, 18, 30, 0))), "P01 a time makes a reminder"); Is(Desk.Read("Buy milk", at).Due == null, "P01 no time, no reminder");
        var (due, after) = Desk.Due([t with { Due = at.AddHours(-3) }, t with { Id = "z", Due = at.AddHours(1) }], at); Is(due.Length == 1 && Desk.Due(after, at.AddMinutes(1)).due.Length == 0, "P01 a reminder missed during sleep is told once"); Is(Scenes.All.Length == 7, "P07 seven scenes");
        var word = Ui.Text("Harbour 42", 40, 600); word.Margin = new(30); var pic = Ui.Render(new System.Windows.Controls.Border { Background = System.Windows.Media.Brushes.Black, Child = word }, 1); var ocr = Task.Run(() => Reader.Read(pic)); if (ocr.Wait(8000) && !(ocr.Result.error ?? "").Contains("language")) Is(ocr.Result.text?.Contains("Harbour") == true, "P04 Windows reads text in a picture: " + ocr.Result); Is(Reader.Read(null).Result.error != null, "P04 no picture is said");
    }
    /// <summary>A file that cannot be read is put aside before anything is written over it.</summary>
    static void Damage() => Apart(path =>
    {
        var desk = Path.Combine(Store.Folder, "desk.json"); File.WriteAllText(path, "{\"broken\":"); File.WriteAllText(desk, "{\"Note\":\"half");
        Store.Load(); Desk.Reload(); _ = Desk.Now; for (int i = 0; i < 3; i++) { double g = 3 + i; Store.Set(s => s with { Gap = g }); Desk.Set(d => d with { Note = "n" + g }); }
        Is(File.Exists(path + ".damaged") && File.ReadAllText(path + ".damaged") == "{\"broken\":", "damaged settings are still there after several saves");
        Is(File.Exists(desk + ".damaged") && File.ReadAllText(desk + ".damaged") == "{\"Note\":\"half", "damaged notes are still there after several saves"); Desk.Reload();
        Is(Native.Process((uint)Environment.ProcessId) is { path: not null, created: > 0 }, "a program that is not a package is still recognised");
        bool fits = true; for (double low = 8; low < 500; low++) foreach (double r in new[] { 14, 22.5, 41 }) foreach (double fall in new[] { 18.75, 72.5 }) fits &= 2 * GlassBody.Margin(low, r, fall).inside <= low; Is(fits, "the hole in a shadow is never taller than its glass");
        AppWindow w = new(1, 1, 1, @"C:\WindowsApps\Notepad_11\Notepad.exe", "Pack!App", "t", false, false, 0); Is(Desktop.Matches(w, new("Notepad", "x", null, "Pack!App"), _ => true) && !Desktop.Matches(w, new("Other", "y", w.Exe, "Pack!Other"), _ => true), "a packaged window joins its own pin, not another app of the package");
    });
    static void Edges()
    {
        var s = Store.Parse("""{"Version":8,"AutoHide":false,"ReserveSpace":true}""")!; Is(s is { RailEdge: Edge.Keep, DockEdge: Edge.Keep, AutoHide: null, ReserveSpace: null }, "F06 a kept strip stays kept after the update");
        s = Store.Parse("""{"Version":8,"AutoHide":false,"ReserveSpace":false}""")!; Is(s is { RailEdge: Edge.Maximized, DockEdge: Edge.Maximized }, "F06 without one, both edges still give way to maximized windows");
        s = Store.Parse("""{"Version":8,"AutoHide":true,"ReserveSpace":true}""")!; Is(s is { RailEdge: Edge.Auto, DockEdge: Edge.Auto } && s.Hiding(false).DockEdge == Edge.Keep, "F06 hiding is carried over, and turning it off goes back");
        s = new Settings { DockEdge = (Edge)77, RailEdge = Edge.Float, DockRest = Edge.Auto }.Clean(); Is(s is { DockEdge: Edge.Float, RailEdge: Edge.Keep, DockRest: Edge.Float }, "F06 an unknown edge rule falls back");
        var full = new Rect32(0, 0, 1920, 1080); Is(!Desktop.Fills(new(-9, -9, 1929, 1089), full, true, true) && Desktop.Fills(full, full, false, false) && Desktop.Fills(full, full, true, false) && !Desktop.Fills(new(0, 39, 1920, 1080), full, true, true), "F07 maximized is not full screen, even with nothing reserved");
        const string start = @"C:\Windows\SystemApps\Microsoft.Windows.StartMenuExperienceHost_cw5n1h2txyewy\StartMenuExperienceHost.exe"; Is(Desktop.IsShell("Windows.UI.Core.CoreWindow", start) && Desktop.IsShell("Progman", null) && Desktop.IsShell("WorkerW", null) && Desktop.IsShell("Shell_TrayWnd", null), "F07 at Start or on the desktop, a full-screen game no longer has the screen");
        Is(!Desktop.IsShell("XamlExplorerHostIslandWindow", @"C:\Windows\explorer.exe") && !Desktop.IsShell("Windows.UI.Core.CoreWindow", @"C:\Program Files\WindowsApps\Game_1.0\Game.exe") && !Desktop.IsShell("UnrealWindow", null), "F07 Alt+Tab, a Store game and the game itself are not taken for it");
        Is(new Settings().HideTaskbar && Store.Parse("{}")!.HideTaskbar, "the taskbar is replaced unless someone turns that off");
        double u = DockBar.Side(new Settings(), 1536, 864, 1.25, 11), small = DockBar.Side(new Settings { Size = .79 }, 1536, 864, 1.25, 11); Is(small < u && Math.Round(u * 1.25) == u * 1.25 && DockBar.BedOf(small) < DockBar.BedOf(u), "F01 size keeps to whole pixels");
        Is(DockBar.BedOf(small) == DockBar.BedOf(DockBar.Side(new Settings { Size = .7901 }, 1536, 864, 1.25, 11)), "F03 a change too small to see keeps the same strip");
    }
    static void Draft() => Apart(path =>
    {
        Store.Load(); Store.Set(s => s with { Finish = "Ember" }); int told = 0, kept = 0; void T() => told++; void K() => kept++; Store.Changed += T; Store.Committed += K;
        try
        {
            Is(Settings.Diff(new(), new() { Magnification = .9 }) == Touch.Lens && Settings.Diff(new(), new() { Tint = 1.5 }) == Touch.Glass && Settings.Diff(new(), new() { DockEdge = Edge.Auto }) == Touch.Layout && Settings.Diff(new(), new Settings().Clean()) == Touch.None, "F02 a change reaches only what it concerns");
            for (int i = 0; i < 9; i++) Store.Preview(s => s with { Magnification = .1 * i }); Store.Tell(); Store.Tell(); Is(told == 1 && kept == 0 && Store.Touched == Touch.None, "F02 many moves in one frame are drawn once");
            Store.Cancel(); told = 0; Store.Tell(); Is(told == 0 && !Store.Staged, "F04 a frame after Cancel brings nothing back");
            Store.Preview(_ => new()); Store.Cancel(); Is(Store.Now.Size == 1 && Settings.Same(Store.Now, Store.Read(path)!), "F04 Reset then Cancel leaves the file's own values");
            Store.Preview(s => s with { Gap = 14 }); Store.Apply(); Is(kept == 1 && Store.Read(path)!.Gap == 14, "F04 Apply keeps"); Store.Undo(); Is(kept == 2 && Store.Read(path)!.Gap == 12, "F04 Undo goes back on disk as well"); Store.Apply(); Is(kept == 2, "F03 nothing new, nothing laid out");
            Store.Preview(s => s with { Gap = 15 }); Store.Set(s => s with { Finish = "Rose" }); Is(Store.Now is { Gap: 15, Finish: "Rose" } && Store.Saved is { Gap: 12, Finish: "Rose" } && Store.Staged, "F05 a change from elsewhere does not drop the draft");
            var before = File.ReadAllText(path); using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)) { kept = 0; Is(!Store.Apply() && Store.Staged && kept == 0, "F05 a refused write leaves the draft open"); } Is(File.ReadAllText(path) == before && Store.Apply() && Store.Read(path)!.Gap == 15, "F05 and it can be applied again");
        }
        finally { Store.Changed -= T; Store.Committed -= K; }
        File.WriteAllText(path, """{"Version":8,"ReserveSpace":true}"""); Store.Load(); Is(File.Exists(path + ".v8"), "the older settings file is kept for going back");
    });
    static void Replays()
    {
        Apart(_ =>
        {
            Store.Load(); Store.Set(s => s with { Size = 1, DockEdge = Edge.Keep }); int kept = 0; void K() => kept++; Store.Committed += K; int[] was = [Tally.Of("screens"), Tally.Of("appbar.set"), Tally.Of("taskbar.hide")];
            Store.Preview(s => s with { Size = .97 }); Store.Preview(s => s with { Size = .79 }); Store.Preview(s => s with { Size = .79 }); Store.Tell(); Is(Store.Now.Size == .79, "replay F01 frame"); Store.Cancel(); Store.Tell(); Is(Store.Now.Size == 1 && Store.Saved.Size == 1 && kept == 0 && was.SequenceEqual([Tally.Of("screens"), Tally.Of("appbar.set"), Tally.Of("taskbar.hide")]), "replay F01");
            Store.Preview(s => s with { Size = .79 }); Store.Apply(); Store.Tell(); Store.Apply(); Is(Store.Saved.Size == .79 && kept == 1, "replay F03"); Store.Committed -= K;
        });
        int Met(params (string?, What)[][] all) => all.Sum(n => n.Count(x => x.Item2 is What.Current or What.Connected or What.Output)); var r = new Arrivals();
        var d3 = new[] { r.Feed(0, [spk]), r.Feed(.1, [spk, H("A")]), r.Feed(.151, [spk, H("A")]), r.Feed(.512, [quiet, H("A", true)]), r.Feed(.713, [quiet, H("A", true)]) }; Is(Met(d3) == 1 && d3[3] is [("A", What.Roles)], "replay D03");
        Endpoint E(string id, Guid c, bool def) => new(id, "Headphones (Headphones)", true, 1, 3, c, "BTHENUM", def, false); Guid x = Guid.NewGuid(), y = Guid.NewGuid(); var two = Recognise.Group([E("1", x, false), E("2", y, true)]); r = new(); r.Feed(0, [H(x.ToString(), true), H(y.ToString())]); Is(two.Length == 2 && two[0].Key == y.ToString() && Devices.MediaOf(two[0]) == null && r.Feed(9, [H(x.ToString()), H(y.ToString(), true)])[0].Key == y.ToString(), "replay D04");
        r = new(); var d5 = new[] { r.Feed(0, [spk]), r.Feed(.05, [quiet, H("A", true)]), r.Feed(.6, [spk]), r.Feed(.88, [spk, H("A")]), r.Feed(1, [spk, H("A", calls: true)]), r.Feed(3, [spk, H("A", calls: true)]) }; Is(Met(d5) == 1 && !d5.SelectMany(n => n).Any(n => n.What == What.Gone) && d5[4] is [("A", What.Roles)], "replay D05");
        r = new(); r.Feed(-1, []); var d6 = new[] { r.Feed(0, [H("A")]), r.Feed(.6, []), r.Feed(.7, [H("B")]), r.Feed(1.1, [H("B", true)]), r.Feed(1.9, [H("B", true)]) }; Is(d6.SelectMany(n => n).Last(n => n.What != What.Gone).Key == "B" && d6[2] is [("B", What.Connected)] && d6[4] is [("A", What.Gone)], "replay D06");
        var f = Flow(out var os); f.Open(Layer.Power, PowerAct.Restart, true); f.Takes(true); f.Choose(PowerAct.Restart).Wait(); f.Release(); Is(f.At == Layer.Power && f.Act == PowerAct.Restart && os.Asked.Count == 0, "replay S04");
        f = Flow(out os); f.Open(Layer.Power); f.Choose(PowerAct.ShutDown).Wait(); f.Back(); f.Back(); Is(f.At == Layer.Start && os.Asked.Count == 0, "replay S09");
        f = Flow(out os); f.Open(Layer.Power); f.Choose(PowerAct.Restart, true).Wait(); f.Confirm().Wait(); Is(os.Asked.Count == 0, "replay S10, the key that chose cannot also confirm"); f.Release(); f.Confirm().Wait(); f.Confirm().Wait(); Is(os.Asked is [PowerAct.Restart] && f.At == Layer.Pending, "replay S10");
        f = Flow(out os); f.Open(Layer.Account); f.Choose(PowerAct.SignOut).Wait(); f.Back(); Is(os.Asked.Count == 0 && f.At == Layer.Account && f.Act == PowerAct.SignOut, "replay S14");
    }
}
