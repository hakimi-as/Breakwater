using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Breakwater;

static partial class SelfTest
{
    sealed class DryDrop : IDropTransport { public int Opened, Accepted, Closed; public Task<string> Open(bool send, CancellationToken stop) { Opened++; return Task.FromResult("test"); } public void Accept() => Accepted++; public void Close() => Closed++; }
    static void Drops() => Apart(_ =>
    {
        var shelf = Shelf.Files.ToArray(); Shelf.Files.Clear(); var dir = Store.Folder; long now = 0; (Share s, DryDrop c) New() { var c = new DryDrop(); var s = new Share(c, () => now, dir); s.Invite(false).Wait(); return (s, c); } string[] Parts() => Directory.Exists(Path.Combine(dir, ".incoming")) ? Directory.GetFiles(Path.Combine(dir, ".incoming")) : [];
        void Send(Share s, Parcel p, int bytes) { var f = s.Stage(p)!; using (var w = new FileStream(f, FileMode.Append)) w.Write(new byte[bytes]); s.Moved(p, bytes); }
        try
        {
            var (s, c) = New(); now += 120_001; Is(!s.Claim("Phone", "123456", [("a.txt", 4)]) && !s.Approve() && s.Leg == Leg.Aborted && c is { Accepted: 0, Closed: > 0 } && Shelf.Files.Count == 0, "DROP-03 expired invitation");
            (s, c) = New(); s.Claim("Phone", "1", [("a.txt", 10)]); Is(!s.Approve() && s.Stage(s.Files[0]) == null && c.Accepted == 0, "DROP-04 no bytes before the codes are compared"); s.Compare(false); Is(s.Leg == Leg.Aborted && c.Closed > 0, "DROP-04 different codes end it");
            (s, c) = New(); s.Claim("Phone", "1", [("a.txt", 10)]); Is(!s.Claim("Other", "2", [("b.txt", 1)]), "DROP-03 the link works once"); s.Compare(true); Is(s.Approve() && c.Accepted == 1, "DROP-04 matched and accepted"); var one = s.Files[0]; Send(s, one, 5); Is(s.Part == .5 && Parts().Length == 1, "DROP-05 progress is what arrived"); s.End(); s.Verified(one); Is(s.Leg == Leg.Aborted && !one.Done && Parts().Length == 0 && Shelf.Files.Count == 0 && !s.Moved(one, 5), "DROP-05 approval revoked");
            (s, c) = New(); s.Claim("Phone", "1", [("a.txt", 4), ("b.txt", 6)]); s.Compare(true); s.Approve(); var (a, b) = (s.Files[0], s.Files[1]); Send(s, a, 4); s.Verified(a); s.Verified(a); Send(s, b, 3); s.Verified(b); Is(s.Leg == Leg.Complete && Shelf.Files.Count == 1 && a.Done && File.ReadAllBytes(a.File!).Length == 4 && b is { Done: false, Error: not null } && Parts().Length == 0 && s.Why != null, "DROP-08 verified batch"); Is(File.ReadAllText(a.File! + ":Zone.Identifier").Contains("ZoneId=3"), "DROP-08 Windows knows it came from elsewhere");
            (s, c) = New(); s.Claim("Phone", "1", [("a.txt", 2)]); s.Compare(true); s.Approve(); Send(s, s.Files[0], 2); s.Verified(s.Files[0]); Is(Path.GetFileName(s.Files[0].File) == "a (2).txt", "DROP-08 nothing is written over"); (s, c) = New(); s.Claim("Phone", "1", [("a.txt", 2)]); s.Compare(true); s.Approve(); Send(s, s.Files[0], 3); Is(s.Leg == Leg.Aborted && Parts().Length == 0, "DROP-07 more than was announced is refused"); (s, c) = New(); s.Claim("Phone", "1", [("a", 2)]); s.Compare(true); s.Approve(); now += 30_001; s.Tick(); Is(s.Leg == Leg.Aborted, "DROP-06 silence ends it");
            Is(!New().s.Claim("P", "1", [("a", Share.Most + 1)]) && !New().s.Claim("P", "1", Enumerable.Range(0, 51).Select(i => ("f", 1L))) && !New().s.Claim("P", "1", [("a", -1)]), "DROP-07 limits");
            foreach (var (bad, good) in new[] { (@"..\..\win.ini", "win.ini"), ("a/b/c.txt", "c.txt"), ("CON.txt", "_CON.txt"), ("x.txt:evil", "x.txt_evil"), ("inv\u202Egpj.exe", "invgpj.exe"), ("...", "File"), ("a.txt. . ", "a.txt") }) Is(Share.Safe(bad) == good, $"DROP-07 a name from outside is made safe: {good}, was {Share.Safe(bad)}"); Is(Share.Safe(new string('a', 400) + ".txt").Length == 104, "DROP-07 and short");
            var none = new Share(null, () => now, dir); none.Invite(true, [Path.Combine(dir, "a.txt")]).Wait(); Is(none.Leg == Leg.Aborted && none.Why != null && Share.Carrier == null, "DROP-01 without a trusted carrier it says so and opens nothing");
        }
        finally { Shelf.Files.Clear(); Shelf.Files.AddRange(shelf); }
    });

    sealed class DryCalendar : ICalendar { public TaskCompletionSource<Entry[]> Answer = new(); public int Forgot; public Task<Effect> Connect(CancellationToken stop) => Task.FromResult(Effect.Done); public Task<Entry[]> Fetch(DateTimeOffset from, DateTimeOffset to, CancellationToken stop) => Answer.Task; public void Forget() => Forgot++; }
    static void Agendas()
    {
        var c = new DryCalendar(); var a = new Agenda_("Test", c); var at = new DateTimeOffset(2026, 5, 1, 9, 0, 0, TimeSpan.Zero); Entry E(string id, DateTimeOffset s, double hours = 1, bool all = false, int from = 1) => new(id, id, s, s.AddHours(hours), all, from);
        // The continuation must not need this thread, which is busy waiting for it.
        Task.Run(async () => { var go = a.Connect(); a.Disconnect(); c.Answer.SetResult([E("1", at), E("2", at)]); await go; }).Wait(5000); Is(!a.On && a.Entries.Length == 0 && c.Forgot == 1, "DAY-03 calendar logout"); Task.Run(async () => { c.Answer = new(); c.Answer.SetResult([E("1", at)]); await a.Connect(); }).Wait(5000); Is(a.On && a.Entries.Length == 1, "DAY-02 connecting again starts clean"); Is(new Agenda_("X", null).Connect().Result.Outcome == Outcome.Unavailable && Planner.Accounts.All(x => !x.Offered), "DAY-02 a service without a registration is said to be unavailable");
        var g = Planner.Google("""{"items":[{"id":"a","summary":"Stand-up","start":{"dateTime":"2026-05-01T09:00:00+08:00"},"end":{"dateTime":"2026-05-01T09:15:00+08:00"}},{"id":"b","start":{"date":"2026-05-01"},"end":{"date":"2026-05-02"}},{"id":"c","status":"cancelled"},{"id":"d","start":{"dateTime":"nonsense"},"end":{"dateTime":"x"}}]}"""); Is(g is [{ Title: "Stand-up", AllDay: false }, { Title: "Busy", AllDay: true }] && g[0].Start == new DateTimeOffset(2026, 5, 1, 1, 0, 0, TimeSpan.Zero), "DAY-02 Google events");
        var o = Planner.Outlook("""{"value":[{"id":"a","subject":"Review","isAllDay":false,"start":{"dateTime":"2026-05-01T01:00:00.0000000","timeZone":"UTC"},"end":{"dateTime":"2026-05-01T02:00:00.0000000"}},{"id":"b","isCancelled":true}]}"""); Is(o is [{ Title: "Review", From: 2 }] && o[0].Start == g[0].Start, "DAY-02 Outlook events, the same moment");
        var day = new DateTime(2026, 5, 1); var local = new DateTimeOffset(day.AddHours(9)); Is(Planner.Of([E("late", local.AddHours(3)), E("early", local), E("early", local), E("whole", new(day, TimeSpan.Zero), 24, true), E("other", local.AddDays(1)), E("over", local.AddDays(-1), 20)], day).Select(e => e.Id) is var ids && ids.SequenceEqual(["whole", "over", "early", "late"]), "DAY-01 each once, in order, across midnight");
        var told = new HashSet<string>(); Entry[] soon = [E("x", at.AddMinutes(4)), E("y", at.AddMinutes(9)), E("z", at.AddMinutes(4), from: 0)]; Is(Desk.Soon(soon, at, told) is [{ Id: "x" }] && Desk.Soon(soon, at.AddMinutes(1), told).Length == 0, "ALERT-01 an event is announced once");
    }
    static void Games()
    {
        int ends = 0; void C() { if (!Game.On) ends++; } Game.Changed += C; Game.Start(7, 99999999); Is(Game.On && Game.Here(7) && !Game.Here(6) && Desktop.Taken(7) && !Desktop.Taken(6), "GAME-03 only the display with the game is given up"); Game.Queue(); Game.End(); Game.End(); Game.Changed -= C; Is(!Game.On && ends == 1 && Game.Last is { Queued: 1, Cpu: null }, "GAME-03 game restore: once, with the one alert and no invented numbers");
        Is(!Standby.Due(9, 0, true) && !Standby.Due(9, 10, true) && Standby.Due(10, 10, true) && !Standby.Due(50, 10, false), "SLEEP-01 off unless chosen, and never over a film or a call");
    }
    static void Traces()
    {
        var o = OptionsPanel.List(true, true); Is(o.Length == 20 && o.Count(x => x.Name == null) == 2 && o.Count(x => x.Admin) == 1 && o.Where(x => x.Name != null && x.Target == "").Select(x => x.Name).SequenceEqual(["Search", "Run", "Shut down or sign out", "Desktop"]), "WIN-01 the Windows 11 options, and none ends the session by itself");
        Is(OptionsPanel.List(false, false) is var p && p.All(x => x.Name != "Mobility Center" && x.Target != "wt.exe") && p.Count(x => x.Target == "powershell.exe") == 2, "WIN-01 only what this PC has"); Is(OptionsPanel.Ends(_ => false).SequenceEqual([PowerAct.SignOut, PowerAct.ShutDown, PowerAct.Restart]) && OptionsPanel.Ends(_ => true).Length == 5, "WIN-01 ways to end the session");
        var screen = new Rect32(0, 0, 1920, 1080); Is(Desktop.Works(new(100, 100, 900, 700), screen, false) && !Desktop.Works(new(100, 100, 900, 700), screen, true) && Desktop.Works(new(0, 0, 960, 1080), screen, true) && !Desktop.Works(new(100, 100, 180, 700), screen, false) && !Desktop.Works(new(1900, 100, 2900, 700), screen, false), "DOCK-06 an app on this screen, not a floating video, a tool or a neighbour's window");
        Is(DockBar.Zone(-139, 69) == (true, false) && DockBar.Zone(84, 17) == (true, true) && DockBar.Zone(86, 5) == (true, false) && DockBar.Zone(0, 70) == (false, false) && DockBar.Zone(0, -1) == (false, false), "DOCK-06 near widens the handle, on it opens the dock");
        var adaptive = new Settings { RailEdge = Edge.Maximized }.Docked(Edge.Hybrid); Is(adaptive is { DockEdge: Edge.Hybrid, RailEdge: Edge.Hybrid } && adaptive.Clean() is { DockEdge: Edge.Hybrid, RailEdge: Edge.Hybrid } && adaptive.Docked(Edge.Float) is { DockEdge: Edge.Float, RailEdge: Edge.Keep } && adaptive.Hiding(true).Hiding(false).DockEdge == Edge.Hybrid, "DOCK-06 the pair goes in and out together"); Is(Enum.GetValues<Edge>().All(e => Pages.Rules[Pages.Rule(e)] != ""), "DOCK-06 every rule has a name");
        Is(Bridge.Newer(9, 0) && !Bridge.Newer(7, 9) && !Bridge.Newer(9, 9) && Bridge.Newer(1, 0), "STYLE-03 companion replay");
        Screen32 S(string n, bool main) => Native.Screens()[0] with { Name = n, Primary = main }; var b = S("B", true); var f = new Float(1, "A", 1, 1, false); Is(Widgets.On(f, [b]) == b && Widgets.On(f, [b, S("A", false)]).Name == "A" && Boards.Clean([f, f]).Length == 1, "WIDGET-03 drag cancellation: a screen that is gone hands it over, and it goes back later");
        foreach (var q in new[] { "shutdown", "shut down", "restart now", "sign out" }) Is(Commands.Read(q) == null, "START-04 power safety: " + q); Is(App.Power is DryPower { Asked.Count: 0 }, "START-04 Windows was asked for nothing");
        Is(Pages.Sort("https://a.b/c") == 2 && Pages.Sort("#ff8800") == 3 && Pages.Sort("#ff88") == 1 && Pages.Sort("var x = 1;") == 4 && Pages.Sort("Buy milk") == 1 && Pages.Sort(null) == 0, "SHELF-02 kinds of text");
        Is(Desk.Now != null && Pages.New("message") == "message" && Pages.New("nonsense") == "home" && Pages.Thin("alert") && Pages.Across("home") == 626 && Pages.Across("music") == 452, "HOME-01 page sizes of the design");
    }
    static void Snaps()
    {
        BitmapSource Fill(byte r, byte g, byte b) { var p = new byte[80 * 60 * 4]; for (int i = 0; i < p.Length; i += 4) (p[i], p[i + 1], p[i + 2], p[i + 3]) = (b, g, r, 255); return BitmapSource.Create(80, 60, 96, 96, PixelFormats.Bgr32, null, p, 320); } Is(Shot.Blank(Fill(0, 0, 0)) && !Shot.Blank(Fill(0, 0, 1)), "CAP-04 a protected window is not kept as a black picture"); Is(Shot.Hex(Fill(255, 136, 0)) == "#FF8800", "CAP-05 colour codes");
    }
}
static partial class SelfTest
{
    /// <summary>What the review of 28 December 2026 found, so that it stays fixed.</summary>
    static void Audit() => Apart(path =>
    {
        Store.Load(); Store.Set(s => s with { Finish = "Rose" }); Store.Set(s => s with { Finish = "Ember" }); var disk = File.ReadAllText(path); Store.Preview(s => s with { Gap = 20 }); Store.Drift(s => s with { NotchSpace = 2 });
        Is(Store.Now is { NotchSpace: 2, Gap: 20 } && Store.Saved.Gap == 7 && File.ReadAllText(path) == disk, "HOME-05 following an app writes nothing and keeps the draft"); Store.Cancel(); Store.Undo(); Is(Store.Now is { Finish: "Rose", NotchSpace: 2 }, "HOME-05 Undo still undoes what the user did");
        var keep = new Layout("a", "Personal", "Silk", default, [], Edge.Keep, Edge.Keep, Edge.Keep); var hybrid = new Settings().Docked(Edge.Hybrid); Is(keep.On(hybrid) is { DockEdge: Edge.Keep, RailEdge: Edge.Keep, DockRest: Edge.Keep } && !keep.Same(keep with { Dock = Edge.Hybrid }) && !keep.Same(keep with { Scene = "Studio" }) && keep.Same(keep with { Title = "b" }), "Rewind brings back the exact rules of both edges");
        Store.Set(s => s with { HideTaskbar = true, AllMonitors = true }); Store.Preview(s => s with { Shortcuts = true }); App.Safe(); Is(Store.Now is { HideTaskbar: false, AllMonitors: false, Shortcuts: false, DockEdge: Edge.Float } && !Store.Staged, "safe mode wins over a draft");
        var past = Activity.Past.ToArray(); Activity.Past.Clear(); Game.Start(7, 99999999, false); try { Is(Game.Here(7) && !Desktop.Taken(7), "GAME-03 a game that started it by itself gives the screen up on Alt+Tab"); for (int i = 0; i < 100; i++) Activity.Say("", "n" + i, ""); Is(Activity.Past.Count == 12 && Activity.Past[0].Text == "n99" && Game.Queued == 100, "ALERT-01 the list stays at twelve during a game"); } finally { Game.End(); Activity.Past.Clear(); Activity.Past.AddRange(past); }
        var dir = Path.Combine(Store.Folder, "turn"); Directory.CreateDirectory(dir); foreach (var n in new[] { "a10.png", "a2.png", "a1.png", "a03.png" }) File.WriteAllText(Path.Combine(dir, n), ""); Is(Devices.Turntable(dir).Select(f => Path.GetFileName(f)).SequenceEqual(["a1.png", "a2.png", "a03.png", "a10.png"]), "a turntable is in the order of its numbers");
        var t = Media.Veil(new("app", "Secret", "Someone", true, true, true, true, true, default, default, default, default, null, Colors.Red, Colors.Red, Colors.Red)); Is(t is { Playing: true, CanToggle: true, Art: null } && !(t.Title + t.Artist).Contains("Se") && t.Tone != Colors.Red, "Presentation hides the song and leaves the buttons");
        var file = Path.Combine(Store.Folder, "c.png"); File.WriteAllText(file, "old"); var pic = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgr32, null, new byte[4], 4); bool threw = false; using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read)) try { Shot.Save(file, pic); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { threw = true; }
        Is(threw && File.ReadAllText(file) == "old" && !File.Exists(file + ".part"), "CAP a save that fails harms nothing"); Shot.Save(file, pic); using (var f = File.OpenRead(file)) Is(BitmapDecoder.Create(f, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.Count == 1, "CAP and the next one is whole");
        var json = System.Text.Encoding.UTF8.GetBytes("""{"asset":{"version":"2.0"},"scenes":[{"nodes":[0]}],"nodes":[{"mesh":0}],"meshes":[{"primitives":[{"attributes":{"POSITION":0}}]}],"accessors":[{"bufferView":0,"componentType":5126,"count":3,"type":"VEC3"}],"bufferViews":[{"buffer":0,"byteLength":36}]}"""); json = [.. json, .. Enumerable.Repeat((byte)32, (4 - json.Length % 4) % 4)]; float[] v = [0, 0, 0, 1, 0, 0, 0, 1, 0]; byte[] glb = [.. "glTF"u8, .. BitConverter.GetBytes(2), .. BitConverter.GetBytes(28 + json.Length + 36), .. BitConverter.GetBytes(json.Length), .. "JSON"u8, .. json, .. BitConverter.GetBytes(36), .. "BIN\0"u8, .. v.SelectMany(BitConverter.GetBytes)];
        var m = Task.Run(() => { var g = Glb.Load(glb); g.Freeze(); return g; }).Result; Is(new System.Windows.Media.Media3D.Model3DGroup { Children = { m } }.Bounds is { SizeX: 1, SizeY: 1 }, "a model read off the UI thread can be shown on it");
    });
    /// <summary>Malay is complete enough to use: every line pairs, and the words of the first pages are there.</summary>
    static void Tongue() => Apart(_ =>
    {
        Store.Load(); Store.Set(s => s with { Language = "ms" }); string[] first = [.. Boards.Names, .. Boards.Widgets, .. Pages.Skies, .. Pages.Glasses, .. Pages.Rules, "Commands", "Capture", "Alerts", "Shelf", "More", "Bring back", "Focus", "Start", "Next prayer", "Now playing", "Sleep", "Shut down"]; HashSet<string> same = ["Studio", "Agenda", "Audio"];
        Is(Lang.Count > 300 && Lang.S("Weather") == "Cuaca" && Lang.S("no such phrase") == "no such phrase", $"ALL-05 Malay words, {Lang.Count}"); foreach (var w in first) Is(same.Contains(w) || Lang.S(w) != w, "ALL-05 no Malay for " + w); Store.Set(s => s with { Language = "en" }); Is(Lang.S("Weather") == "Weather", "ALL-05 and back to English at once");
    });
}
