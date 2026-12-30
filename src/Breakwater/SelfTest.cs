using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
namespace Breakwater;

/// <summary>--selftest: the arithmetic and the rules, with no desktop needed. Prints failures and returns how many there were.</summary>
static partial class SelfTest
{
    [DllImport("kernel32")] static extern bool AttachConsole(int pid);
    static int bad, done;
    static void Is(bool ok, string what) { done++; if (!ok) { bad++; Console.WriteLine("FAIL  " + what); } }
    public static int Run()
    {
        // Even tests outside Apart (e.g. Game.Start) can write logs or reload settings.
        var previous = Store.Folder;
        var temp = Directory.CreateTempSubdirectory("bw-selftest-");
        Store.Folder = temp.FullName;
        try { return RunChecks(); }
        finally { Store.Folder = previous; temp.Delete(true); }
    }
    static int RunChecks()
    {
        AttachConsole(-1); Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
        foreach (var t in new Action[] { Springs, Lens_, Fold, Settings_, Devices_, Pipe, Layouts, Words, Outlines, Models_, Power_, Arriving, Notch_, Daily, Edges, Draft, Damage, Replays, Home_, Grammar, Timer_, Upgrade, Drops, Agendas, Games, Traces, Snaps, Tongue, Finished, Interactions, Handy, Audit, Lumen_, PanelPixels, AppPairs, NativeTurntable }) try { t(); } catch (Exception e) { bad++; Console.WriteLine($"FAIL  {t.Method.Name}: {e}"); }
        Console.WriteLine($"{done - bad}/{done} checks passed"); return bad;
    }
    static void Springs()
    {
        double At(int hz, double end) { var s = new Spring(0) { Target = 1 }; for (int i = 0; i < hz * end; i++) s.Step(1.0 / hz, 46, .93); return s.X; }
        Is(Math.Abs(At(60, .1) - At(480, .1)) < 1e-9, "a spring takes the same path at every frame rate"); Is(At(144, .1) > .9, "the lens is engaged within 110 ms");
        var r = new Spring(1) { Target = 0 }; int n = 0; while (r.Step(1 / 1000.0, 34) && r.X > .01) n++; Is(n is >= 160 and <= 220, $"release settles in 160 to 220 ms ({n})"); Is(!new Spring(3).Step(.01, 40), "a settled spring asks for no frames");
        var q = new Spring(0) { Target = 1 }; for (int i = 0; i < 5; i++) q.Step(.01, 46, .93); double v = q.V; q.Target = 0; Is(q.V == v && v > 0, "turning round keeps the velocity");
    }
    static void Lens_()
    {
        foreach (double distance in new[] { 0, .5, 1.5, 2.179, Lens.Influence, 3, 32 })
        {
            double expected = .5 + .5 * Math.Cos(Math.PI * Math.Min(1, distance / Lens.Influence));
            Is(Lens.Weight(0, distance) == expected && Lens.Weight(distance, 0) == expected, $"lens falloff at {distance} slots");
        }
        const int n = 11; Span<double> x = stackalloc double[n], s = stackalloc double[n], g = stackalloc double[n]; g.Fill(1); double u = 40.8, worst = 0, last = 0, jump = 0;
        for (double a = 200; a <= 700; a += .5) { var (p, total) = Lens.Solve(u, a, 450, 1, .69, n - 1, g, x, s); double off = 450 - total / 2; int i = Math.Min(n - 2, (int)p); if (p is > 0 and < n - 1) worst = Math.Max(worst, Math.Abs(off + x[i] + (x[i + 1] - x[i]) * (p - i) - a)); if (a > 200) jump = Math.Max(jump, Math.Abs(p - last)); last = p; for (int j = 1; j < n; j++) if (x[j] - x[j - 1] < u * (s[j] + s[j - 1]) / 2) { Is(false, "icons overlap"); return; } }
        Is(worst < 1.5, $"the icon under the pointer stays under it ({worst:0.00})"); Is(jump < .05, "no jumps between icons"); Is(Math.Abs(Lens.Weight(3, 3) - 1) < 1e-12 && Lens.Weight(3, 5.3) == 0, "influence ends after 2.18 slots");
    }
    static void Fold()
    {
        Is(Genie.Curve(1) == 1 && Genie.Curve(0) < .001 && Genie.Curve(.5) is > .3 and < .9, "the fold ends");
        var r = new Rect32(300, 200, 1500, 900); var to = new Point32(960, 1000); var a = Genie.Line(r, to, 1080, 1, 0, 0); var b = Genie.Line(r, to, 1080, 1, 1, 0); Is(Math.Abs(a.x - 300) < .01 && Math.Abs(a.y - 200) < .01 && Math.Abs(b.y - 900) < .01, "the fold starts exactly on the window");
        a = Genie.Line(r, to, 1080, 1, 0, 1); b = Genie.Line(r, to, 1080, 1, 1, 1); Is(Math.Abs(a.x - 947) < 1 && Math.Abs(a.y - 986) < 1 && Math.Abs(b.y - 1008) < 1, "and ends on the icon"); for (double t = 0; t <= 1; t += .05) for (int i = 0; i < 26; i++) if (Genie.Line(r, to, 1080, 1, (i + 1) / 26.0, t).y < Genie.Line(r, to, 1080, 1, i / 26.0, t).y) { Is(false, "strips cross"); return; } Is(true, "");
    }
    static void Settings_()
    {
        var s = Store.Parse("""{"Finish":"nonsense","Size":99,"Gap":-4,"Pins":[{"Name":"A","Target":"a"},{"Name":"A2","Target":"A"},{"Name":"","Target":"x"}],"Old":1}""")!; Is(s is { Finish: "Keel", Size: 1.36, Gap: 0, Version: 12, Pins.Length: 1 }, "settings from disk are brought into range");
        var keep = Store.Folder; Store.Folder = Path.Combine(Path.GetTempPath(), "bw-test-" + Guid.NewGuid().ToString("N"));
        try { Store.Load(); Store.Set(x => x with { Finish = "Rose" }); Store.Set(x => x with { Finish = "Ember" }); Store.Preview(x => x with { Gap = 20 }); Is(Store.Staged && Store.Saved.Gap == 10, "a preview is not saved"); Store.Cancel(); Is(Store.Now.Gap == 10 && Store.Now.Finish == "Ember", "Cancel returns the last kept values"); Store.Undo(); Is(Store.Now.Finish == "Rose", "Undo steps back once"); File.WriteAllText(Path.Combine(Store.Folder, "settings.json"), "{broken"); Store.Load(); Is(Store.Now.Finish == "Ember", "a damaged file falls back to the copy"); }
        finally { Directory.Delete(Store.Folder, true); Store.Folder = keep; }
    }
    static void Devices_()
    {
        Endpoint E(string id, string name, bool render, Guid c, int state = 1, bool def = false) => new(id, name, render, state, 3, c, "BTHENUM", def, false); Guid a = Guid.NewGuid(), b = Guid.NewGuid(), pc = new("00000000-0000-0000-FFFF-FFFFFFFFFFFF");
        var g = Recognise.Group([E("1", "Headphones (AirPods Pro)", true, a, def: true), E("2", "Headset (AirPods Pro)", false, a), E("3", "Headphones (AirPods Pro)", true, b), E("4", "Speakers (Realtek(R) Audio)", true, pc), E("5", "Microphone (Realtek(R) Audio)", false, pc)]); Is(g.Length == 4 && g[0].Endpoints.Length == 2 && g[0].Name == "AirPods Pro", "one pair is one device, two pairs are two, the PC joins nothing");
        Is(Recognise.FromHardware([@"BTHENUM\{0000110b-0000-1000-8000-00805f9b34fb}_VID&0001004C_PID&2014"]) is ("004C:2014", "AirPods Pro (2nd generation)"), "Apple's own id names the model"); Is(Recognise.FromHardware([@"USB\VID_046D&PID_0A87&REV_0100"]) is ("046D:0A87", null), "an unknown id names nothing"); Is(Recognise.Kind("soundcore A20i", []) == "Earbuds", "a name only picks the symbol");
        AudioDevice D(string bus, int form, bool strong, bool def = false) => new("k", "N", "Headphones", [new("1", "N", true, 1, form, Guid.Empty, bus, def, false)], strong); Is(D("BTHENUM", 3, true).Presence == "Connected" && D("HDAUDIO", 3, false).Presence == "Connected" && D("USB", 3, true).Presence == "Available" && D("HDAUDIO", 1, false).Presence == "Available", "D07 a receiver proves nothing about the headset");
        Is(D("USB", 3, true).Route(D("USB", 1, true) with { Name = "Speakers" }) == "Output remains Speakers" && D("USB", 3, true).Route(null) == "No active output" && D("USB", 3, true, true).Route(null) == "Default output", "D03 the card says where sound really goes");
    }
    static void Pipe()
    {
        var f = Bridge.Frame(new() { ["v"] = 1, ["type"] = "hello", ["seq"] = 1 }); var m = Bridge.ReadFrame(new MemoryStream(f), default).Result!; Is(Bridge.Valid(m, out var t, out var n) && t == "hello" && n == 1, "a frame survives the trip"); Is(!Bridge.Valid(new() { ["v"] = 1, ["type"] = "run", ["seq"] = 1 }, out _, out _), "unknown message types are refused"); Is(!Bridge.Valid(new() { ["v"] = 2, ["type"] = "hello", ["seq"] = 1 }, out _, out _) && !Bridge.Valid(new() { ["v"] = "1" }, out _, out _), "other versions and wrong types are refused");
        bool threw = false; try { Bridge.ReadFrame(new MemoryStream([0, 0, 0, 0x7f, 1, 2]), default).Wait(); } catch (AggregateException) { threw = true; } Is(threw, "an oversized frame is refused before it is read"); Is(Bridge.PipeName(1, "S-1-5-21-1") == "breakwater.tide.1." + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes("S-1-5-21-1")))[..12], "both ends work out the same pipe name");
    }
    static void Layouts()
    {
        var a = new Rect32(0, 0, 1920, 1040); var b = new Rect32(-2560, -200, 0, 1200); var w = new Rect32(100, 50, 1100, 750); Is(Rewind.Fit(Rewind.Normalise(w, a), a) == w, "a layout comes back exactly"); var f = Rewind.Fit(Rewind.Normalise(w, a), b); Is(b.Covers(f), "it scales to another display with negative origins"); var off = Rewind.Fit(new(3, 3, .2, .2), a); Is(off.L <= a.R - 120 && off.T <= a.B - 40, "a title bar always stays in reach");
    }
    static void Words() { Is(SearchPanel.Score("Google Chrome", "", "chr") == 2 && SearchPanel.Score("Notepad", "", "note") == 1 && SearchPanel.Score("Notepad", "", "zzz") == 99, "search ranks starts before middles"); Is(Shell.FromTown(new("night", "storm", "", "", false, true)) == "Cobalt" && Shell.FromTown(new("noon", "clear", "", "", false, true)) == "Crystal", "the town's weather picks a finish"); }
    static void Outlines() { Is(!Shapes.Sound([]) && !Shapes.Sound([[]]) && !Shapes.Sound([[new(0, 0), new(1, float.NaN), new(2, 2)]]), "empty and broken outlines never reach the compositor"); Is(Shapes.Sound([Shapes.RoundRect(5, 5, -3, 0, 9)]), "a card of no size still has an outline"); }
    static void Models_() { bool t = false; try { Glb.Load(new byte[40]); } catch (InvalidDataException) { t = true; } Is(t, "a file that is not a model is refused"); }
}

/// <summary>--probe: writes what this PC really offers, with measured frame times, then exits.</summary>
static class Probe
{
    /// <summary>--drag: moves each settings slider back and forth the way a hand would, and writes what that cost.</summary>
    public static async void Drag()
    {
        await Task.Delay(3500); Store.Set(s => s with { DockEdge = Edge.Keep, RailEdge = Edge.Keep, Size = 1, Gap = 7 }); await Task.Delay(1000); var o = new StringBuilder("| Slider | Seconds | Inputs | Counters | Dock window | Rail window | Focus | Work area | p50 / p95 / worst ms |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- |\n");
        var all = new (string name, double a, double b, double time, Func<Settings, double, Settings> set)[] { ("Magnification", .5, .9, 3, (s, v) => s with { Magnification = v }), ("Corner", .2, .45, 3, (s, v) => s with { Corner = v }), ("Tint", .5, 1.5, 3, (s, v) => s with { Tint = v }), ("Clarity", .4, 1.4, 3, (s, v) => s with { Clarity = v }), ("Gap", 2, 12, 3, (s, v) => s with { Gap = Math.Round(v) }), ("Size", 1, .79, 10, (s, v) => s with { Size = v }) };
        foreach (var x in all)
        {
            var was = Tally.All; var dock = App.Shell!.Main; nint d = dock.Hwnd, r = App.Shell.RailHwnd, front = Native.GetForegroundWindow(); int moved = 0, dn = 0, rn = 0, fn = 0, inputs = 0, gone = 0; var work = dock.Screen.Handle; var area = Native.ScreenOf(work)!.Work; var gaps = new List<double>(); double start = -1; var end = new TaskCompletionSource();
            Frame.Run(Step); await end.Task; Store.Cancel(); await Task.Delay(1400); for (int w = 0; w < 20 && !App.Shell!.Ready; w++) await Task.Delay(100); if (!App.Shell!.Ready) { File.AppendAllText(Path.Combine(Store.Folder, "drag.md"), $"\nThe shell did not come back after {x.name}.\n"); break; } gaps.Sort(); double P(double q) => gaps[(int)(q * (gaps.Count - 1))] * 1000;
            var diff = Tally.All.Select(k => (k.Key, n: k.Value - was.GetValueOrDefault(k.Key))).Where(k => k.n != 0).OrderBy(k => k.Key).Select(k => $"{k.Key} {k.n}");
            o.AppendLine($"| {x.name} | {x.time} | {inputs} | {string.Join(", ", diff)} | {dn} new{(gone > 0 ? $", missing for {gone} frames" : "")} | {rn} new | {fn} changes | {moved} changes | {P(.5):0.0} / {P(.95):0.0} / {gaps[^1] * 1000:0.0} |"); Directory.CreateDirectory(Store.Folder); File.WriteAllText(Path.Combine(Store.Folder, "drag.md"), o.ToString());
            bool Step(double dt, double now)
            {
                if (start < 0) { start = now; return true; } double t = now - start; gaps.Add(dt); Store.Preview(s => x.set(s, M.Mix(x.a, x.b, .5 - .5 * Math.Cos(t * 2.4)))); inputs++;
                if (!App.Shell!.Ready) { gone++; return t < x.time || Finish(); } var h = App.Shell.Main.Hwnd; if (h != d) { d = h; dn++; } h = App.Shell.RailHwnd; if (h != r) { r = h; rn++; } h = Native.GetForegroundWindow(); if (h != front) { front = h; fn++; } if (Native.ScreenOf(work) is { } now2 && now2.Work != area) { area = now2.Work; moved++; }
                return t < x.time || Finish(); bool Finish() { end.SetResult(); return false; }
            }
        }
        // Applied changes: what each one makes Windows lay out again
        o.AppendLine("\n| Applied | Counters | New windows | Usable area |\n| --- | --- | --- | --- |"); double tall = Store.Saved.Size;
        foreach (var (name, set) in new (string, Func<Settings, Settings>)[] { ("Size 100 to 79", s => s with { Size = .79 }), ("Size 79 to 79.01, same height", s => s with { Size = .7901 }), ("Magnification alone", s => s with { Magnification = .8 }), ("Float over windows", s => s with { DockEdge = Edge.Float }), ("Hide when maximized", s => s with { DockEdge = Edge.Maximized }), ("Always auto-hide", s => s with { DockEdge = Edge.Auto }), ("Keep space", s => s with { DockEdge = Edge.Keep }), ("Size back to 100", s => s with { Size = tall }) })
        {
            var was = Tally.All; nint d = App.Shell!.Main.Hwnd, r = App.Shell.RailHwnd, screen = App.Shell.Main.Screen.Handle; var a = Native.ScreenOf(screen)!.Work; Store.Preview(set); Store.Apply(); await Task.Delay(1100); var b = Native.ScreenOf(screen)!.Work;
            var diff = Tally.All.Select(k => (k.Key, n: k.Value - was.GetValueOrDefault(k.Key))).Where(k => k.n != 0).OrderBy(k => k.Key).Select(k => $"{k.Key} {k.n}"); o.AppendLine($"| {name} | {string.Join(", ", diff)} | {(d == App.Shell.Main.Hwnd && r == App.Shell.RailHwnd ? "none" : "yes")} | top {a.T} to {b.T}, bottom {a.B} to {b.B} |");
        }
        Directory.CreateDirectory(Store.Folder); File.WriteAllText(Path.Combine(Store.Folder, "drag.md"), o.ToString()); App.Quit();
    }

    public static async void Run()
    {
        await Task.Delay(3500); var o = new StringBuilder(); var dock = App.Shell!.Main; var s = dock.Screen; void L(string a, object? b) => o.AppendLine($"| {a} | {b} |"); o.AppendLine($"# Breakwater capability report\n\n{DateTime.Now:yyyy-MM-dd HH:mm}, {Environment.OSVersion.Version}\n\n| Item | Result |\n| --- | --- |");
        foreach (var x in Native.Screens()) L("Display", $"{x.Bounds.W}×{x.Bounds.H} at {x.Scale:P0}{(x.Primary ? ", primary" : "")}"); L("Glass", Comfort.Opaque ? "Solid" : "Live backdrop"); L("Output", Audio.Output.Ok ? $"{Audio.Output.Name}, {Audio.Output.Value:P0}" : Audio.Output.Reason); L("Microphone", Audio.Mic.Ok ? Audio.Mic.Name : Audio.Mic.Reason); L("Audio devices", string.Join("; ", Devices.All.Select(d => $"{d.Name} ({d.Kind}, {d.Status})"))); L("App sessions", Audio.Sessions.Length); L("Brightness", Brightness.Now.Ok ? $"{Brightness.Now.Name}, {Brightness.Now.Value:P0}" : Brightness.Now.Reason); L("Bluetooth", Radios.Bluetooth.Detail + (Radios.Bluetooth.Ok ? "" : " (not controllable)")); L("Wi-Fi", (Radios.Wifi.On ? "On" : Radios.Wifi.Detail) + (Radios.Wifi.Ok ? "" : " (not controllable)")); L("Media sessions", Media.Now == null ? Media.Reason : "Available"); L("Installed apps", Catalog.Apps.Length); L("Pebblewick", Companion.State("Pebblewick")); L("Volt", Companion.State("Volt"));
        var gaps = new List<double>(); double start = -1; var (left, width, _, _) = dock.BedNow; var end = new TaskCompletionSource(); Frame.Run(Sweep); await end.Task; dock.Pretend(null); gaps.Sort(); double P(double q) => gaps[(int)(q * (gaps.Count - 1))] * 1000; L("Sweep frames", $"{gaps.Count} in 6 s; median {P(.5):0.00} ms, p95 {P(.95):0.00} ms, p99 {P(.99):0.00} ms, worst {gaps[^1] * 1000:0.0} ms");
        if (Environment.GetCommandLineArgs().Contains("--stress"))
        {
            // Every panel 20 times: half are turned round part-way and reopened at once. Then 100 window lists.
            L("Wi-Fi descriptions", await Wlan.Try()); var here = await Blue.Here(); int tell = 0; foreach (var d in here) if (await Devices.Charge(d.Key) != null) tell++; L("Bluetooth devices in use", $"{here.Length}, {tell} tell their battery"); var self = Process.GetCurrentProcess(); Panel[] all = [StartPanel.For(s), SearchPanel.For(s), FinishPanel.For(s, 300), ControlPanel.For(s), HubPanel.For(s), SpacesPanel.For(s, 300), AgendaPanel.For(s), DevicesPanel.For(s), Drawer.For(s)]; int wrong = 0;
            foreach (var p in all) for (int i = 0; i < 20; i++) { p.Launch(); if (Panel.Active != p) wrong++; await Task.Delay(i % 2 == 0 ? 40 : 110); Panel.CloseActive(); if (Panel.Active != null) wrong++; if (i % 2 == 0) await Task.Delay(25); }
            await Task.Delay(700); int stuck = all.Count(p => p.Visible); L("Panels opened and closed", $"{all.Length} × 20, {wrong} wrong owners, {stuck} left on screen");
            async Task<(long mb, int handles)> Weigh() { await Task.Delay(700); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); self.Refresh(); return (self.PrivateMemorySize64 / 1048576, self.HandleCount); }
            if (App.Shell.NotchOn(s) is { } notch)
            {
                string[] pages = ["home", "music", "sing", "device", "boards", "widgets", "bin", "timer", "planner", "clips", "audio", "commands", "studio", "dock", "capture", "drop", "game", "clocks", "photos", "alert", "more"]; int open = 0; async Task Pages_(int n) { for (int i = 0; i < n; i++) { notch.Go(pages[i % pages.Length]); await Task.Delay(i % 3 == 0 ? 45 : 95); if (i % 2 == 0) { notch.Shut(); if (notch.Open) open++; await Task.Delay(i % 4 == 0 ? 30 : 60); } } notch.Shut(); }
                int flew = 0, down = 0; string not = ""; notch.Go("home"); await Task.Delay(700); foreach (var id in new[] { "music", "weather", "prayer", "timer" }) foreach (var to in new[] { id, "home" }) { notch.Go(to); if (notch.Flying) flew++; else not += $", not {id} to {to}{(id == "weather" && Weather.Now == null ? " (no weather yet)" : "")}"; await Task.Delay(500); if (!notch.Flying) down++; } notch.Shut(); L("Cards that fly out and back", $"{flew} of 8, {down} landed{not}"); await Task.Delay(400);
                await Pages_(30); await Task.Delay(500); var a = await Weigh(); var beat = new List<double>(); bool on = true; Frame.Run((dt, _) => { beat.Add(dt); return on; }); await Pages_(100); on = false; await Task.Delay(500); var b = await Weigh(); beat.Sort(); L("Notch, 100 pages, half turned round", $"{a.mb} to {b.mb} MB private, {a.handles} to {b.handles} handles, {open} stuck open; frames median {beat[beat.Count / 2] * 1000:0.0}, p95 {beat[(int)(beat.Count * .95)] * 1000:0.0}, worst {beat[^1] * 1000:0.0} ms");
            }
            {
                // Every widget out at once, then 100 times one out and back.
                int all15 = Boards.Widgets.Length, lost = 0; for (int i = 0; i < all15; i++) Widgets.Pull(i, s, i % 3 == 0); await Task.Delay(900); int outs = Widgets.Count; foreach (var w in Widgets.All.ToArray()) if (w.Screen.Work is var a && (w.Target.L < a.L - 1 || w.Target.T < a.T - 1 || w.Target.R > a.R + 1 || w.Target.B > a.B + 1)) lost++; Widgets.ReturnAll(); await Task.Delay(900); int kept15 = Widgets.Count;
                async Task Trips(int n) { for (int i = 0; i < n; i++) { Widgets.Pull(i % all15, s); await Task.Delay(35); if (Widgets.Count != 1) lost++; Widgets.Return(i % all15); await Task.Delay(35); } await Task.Delay(700); } await Trips(30); var b0 = await Weigh(); await Trips(100); var b1 = await Weigh(); L("Widgets", $"{outs} of {all15} out at once, {kept15} left after Return all; 100 trips, {lost} wrong; {b0.mb} to {b1.mb} MB private, {b0.handles} to {b1.handles} handles");
            }
            {
                // Between Home, desktop and dock, faster than any of the flights lasts.
                int[] ids = [1, 2, 4]; Berth[] to = [Berth.Dock, Berth.Desktop, Berth.Dock, Berth.Home]; int astray = 0; async Task Round(int n) { for (int i = 0; i < n; i++) { int id = ids[i % 3]; var there = to[i / 3 % 4]; Widgets.Move(id, s, there); if (Widgets.Where(id) != there) astray++; await Task.Delay(i % 4 == 0 ? 260 : 45); } Widgets.ReturnAll(); await Task.Delay(900); }
                await Round(24); var c0 = await Weigh(); await Round(96); var c1 = await Weigh(); foreach (var id in ids) Widgets.Move(id, s, Berth.Dock); await Task.Delay(1500); int stand = dock.Stands; Widgets.ReturnAll(); await Task.Delay(900); L("Dock widgets", $"96 moves, {astray} astray; {stand} of 3 stand together, {dock.Stands + Widgets.Count} left after Return all; {c0.mb} to {c1.mb} MB private, {c0.handles} to {c1.handles} handles");
            }
            {
                // Far too many pins: the folder has the rest, and one comes out of it for each that goes.
                var had = Store.Now.Pins; Directory.CreateDirectory(Store.Folder); Pin[] many = [.. Enumerable.Range(1, 38).Select(i => { var f = Path.Combine(Store.Folder, $"Note {i}.txt"); File.WriteAllText(f, ""); return new Pin($"Note {i}", f); })]; int off = 0, tallest = 0;
                async Task Turn(int n) { for (int i = 0; i < n; i++) { Store.Set(x => x with { Pins = i % 2 == 0 ? many[1..] : many }); await Task.Delay(i % 3 == 0 ? 340 : 45); if (!dock.Tiles.Any(t => t.Folder) || dock.Spare.Count == 0 || many.Skip(i % 2 == 0 ? 1 : 0).Any(p => dock.All.Count(t => t.Pin.Target == p.Target) != 1) || dock.Keys.Children.OfType<System.Windows.Controls.Button>().Count(b => b.Tag is Tile) != dock.Tiles.Count) off++; tallest = Math.Max(tallest, dock.Tiles.Count); } await Task.Delay(700); }
                Store.Set(x => x with { Pins = many }); await Task.Delay(900); await Turn(20); var d0 = await Weigh(); await Turn(80); var d1 = await Weigh(); Fan.Show(dock, dock.Tiles.First(t => t.Folder), true); await Task.Delay(500); bool shown = Panel.Active is Fan; Panel.CloseActive(false);
                Store.Set(x => x with { Pins = had }); await Task.Delay(900); L("Crowded dock", $"38 pins, {tallest} icons at most, 80 changes, {off} wrong, folder opened: {shown}, {dock.Spare.Count} left in it after; {d0.mb} to {d1.mb} MB private, {d0.handles} to {d1.handles} handles"); foreach (var p in many) File.Delete(p.Target);
            }
            if (dock.Tiles.FirstOrDefault(t => t.Windows.Length > 0) is { } tile) { async Task Fans(int n) { for (int i = 0; i < n; i++) { Fan.Show(dock, tile, false); await Task.Delay(60); Panel.CloseActive(false); await Task.Delay(50); } } await Fans(20); var a = await Weigh(); await Fans(100); var b = await Weigh(); L("100 window lists", $"{a.mb} to {b.mb} MB private, {a.handles} to {b.handles} handles"); }
        }
        await Task.Delay(2500); long f = Frame.Count; var me = Process.GetCurrentProcess(); var cpu = me.TotalProcessorTime; await Task.Delay(10000); me.Refresh(); L("Idle for 10 s", $"{Frame.Count - f} frames drawn, {(me.TotalProcessorTime - cpu).TotalMilliseconds / 100 / Environment.ProcessorCount:0.00}% CPU, {me.PrivateMemorySize64 / 1048576} MB private"); Directory.CreateDirectory(Store.Folder); File.WriteAllText(Path.Combine(Store.Folder, "capabilities.md"), o.ToString()); App.Quit();
        bool Sweep(double dt, double now) { if (start < 0) { start = now; return true; } double t = now - start; if (t > .5) gaps.Add(dt); dock.Pretend(left + width * (.5 + .45 * Math.Sin(t * 2.1))); if (t < 6) return true; end.SetResult(); return false; }
    }
}
