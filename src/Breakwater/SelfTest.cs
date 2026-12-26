using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
namespace Breakwater;

/// <summary>--selftest: the arithmetic and the rules, with no desktop needed. Prints failures and returns how many there were.</summary>
static class SelfTest
{
    [DllImport("kernel32")] static extern bool AttachConsole(int pid);
    static int bad, done;
    static void Is(bool ok, string what) { done++; if (!ok) { bad++; Console.WriteLine("FAIL  " + what); } }
    public static int Run()
    {
        AttachConsole(-1); Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
        foreach (var t in new Action[] { Springs, Lens_, Fold, Settings_, Devices_, Pipe, Layouts, Words, Outlines, Models_ }) try { t(); } catch (Exception e) { bad++; Console.WriteLine($"FAIL  {t.Method.Name}: {e}"); }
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
        const int n = 11; Span<double> x = stackalloc double[n], s = stackalloc double[n], g = stackalloc double[n]; g.Fill(1); double u = 40.8, worst = 0, last = 0, jump = 0;
        for (double a = 200; a <= 700; a += .5) { var (p, total) = Lens.Solve(u, a, 450, 1, .69, n - 1, g, x, s); double off = 450 - total / 2; int i = Math.Min(n - 2, (int)p); if (p is > 0 and < n - 1) worst = Math.Max(worst, Math.Abs(off + x[i] + (x[i + 1] - x[i]) * (p - i) - a)); if (a > 200) jump = Math.Max(jump, Math.Abs(p - last)); last = p; for (int j = 1; j < n; j++) if (x[j] - x[j - 1] < u * (s[j] + s[j - 1]) / 2) { Is(false, "icons overlap"); return; } }
        Is(worst < 1.5, $"the icon under the pointer stays under it ({worst:0.00})"); Is(jump < .05, "no jumps between icons"); Is(Math.Abs(Lens.Weight(3, 3) - 1) < 1e-12 && Lens.Weight(3, 5.3) == 0, "influence ends after 2.22 slots");
    }
    static void Fold()
    {
        Is(Genie.Curve(1) == 1 && Genie.Curve(0) < .001 && Genie.Curve(.5) is > .3 and < .9, "the fold ends");
        var r = new Rect32(300, 200, 1500, 900); var to = new Point32(960, 1000); var a = Genie.Line(r, to, 1080, 1, 0, 0); var b = Genie.Line(r, to, 1080, 1, 1, 0); Is(Math.Abs(a.x - 300) < .01 && Math.Abs(a.y - 200) < .01 && Math.Abs(b.y - 900) < .01, "the fold starts exactly on the window");
        a = Genie.Line(r, to, 1080, 1, 0, 1); b = Genie.Line(r, to, 1080, 1, 1, 1); Is(Math.Abs(a.x - 947) < 1 && Math.Abs(a.y - 986) < 1 && Math.Abs(b.y - 1008) < 1, "and ends on the icon"); for (double t = 0; t <= 1; t += .05) for (int i = 0; i < 26; i++) if (Genie.Line(r, to, 1080, 1, (i + 1) / 26.0, t).y < Genie.Line(r, to, 1080, 1, i / 26.0, t).y) { Is(false, "strips cross"); return; } Is(true, "");
    }
    static void Settings_()
    {
        var s = Store.Parse("""{"Finish":"nonsense","Size":99,"Gap":-4,"Pins":[{"Name":"A","Target":"a"},{"Name":"A2","Target":"A"},{"Name":"","Target":"x"}],"Old":1}""")!; Is(s is { Finish: "Silk", Size: 1.36, Gap: 0, Version: 8, Pins.Length: 1 }, "settings from disk are brought into range");
        var keep = Store.Folder; Store.Folder = Path.Combine(Path.GetTempPath(), "bw-test-" + Guid.NewGuid().ToString("N"));
        try { Store.Load(); Store.Set(x => x with { Finish = "Rose" }); Store.Set(x => x with { Finish = "Ember" }); Store.Preview(x => x with { Gap = 20 }); Is(Store.Staged && Store.Saved.Gap == 7, "a preview is not saved"); Store.Cancel(); Is(Store.Now.Gap == 7 && Store.Now.Finish == "Ember", "Cancel returns the last kept values"); Store.Undo(); Is(Store.Now.Finish == "Rose", "Undo steps back once"); File.WriteAllText(Path.Combine(Store.Folder, "settings.json"), "{broken"); Store.Load(); Is(Store.Now.Finish == "Ember", "a damaged file falls back to the copy"); }
        finally { Directory.Delete(Store.Folder, true); Store.Folder = keep; }
    }
    static void Devices_()
    {
        Endpoint E(string id, string name, bool render, Guid c, int state = 1, bool def = false) => new(id, name, render, state, 3, c, "BTHENUM", def, false); Guid a = Guid.NewGuid(), b = Guid.NewGuid(), pc = new("00000000-0000-0000-FFFF-FFFFFFFFFFFF");
        var g = Recognise.Group([E("1", "Headphones (AirPods Pro)", true, a, def: true), E("2", "Headset (AirPods Pro)", false, a), E("3", "Headphones (AirPods Pro)", true, b), E("4", "Speakers (Realtek(R) Audio)", true, pc), E("5", "Microphone (Realtek(R) Audio)", false, pc)]); Is(g.Length == 4 && g[0].Endpoints.Length == 2 && g[0].Name == "AirPods Pro", "one pair is one device, two pairs are two, the PC joins nothing");
        Is(Recognise.FromHardware([@"BTHENUM\{0000110b-0000-1000-8000-00805f9b34fb}_VID&0001004C_PID&2014"]) is ("004C:2014", "AirPods Pro (2nd generation)"), "Apple's own id names the model"); Is(Recognise.FromHardware([@"USB\VID_046D&PID_0A87&REV_0100"]) is ("046D:0A87", null), "an unknown id names nothing"); Is(Recognise.Kind("soundcore A20i", []) == "Earbuds", "a name only picks the symbol");
        var r = new Arrivals(); Is(r.Feed(0, ["x"], "x").Length == 0, "start-up is an inventory, not news"); Is(r.Feed(1, ["x", "y"], "x") is ["y"], "a new output is announced"); r.Feed(2, ["x"], "x"); Is(r.Feed(2.8, ["x", "y"], "x").Length == 0, "a profile change is not a reconnection"); r.Feed(4, ["x"], "x"); r.Feed(5.5, ["x"], "x"); Is(r.Feed(6, ["x", "y"], "y") is ["y"], "a real return is announced once");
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
    public static async void Run()
    {
        await Task.Delay(3500); var o = new StringBuilder(); var dock = App.Shell!.Main; var s = dock.Screen; void L(string a, object? b) => o.AppendLine($"| {a} | {b} |"); o.AppendLine($"# Breakwater capability report\n\n{DateTime.Now:yyyy-MM-dd HH:mm}, {Environment.OSVersion.Version}\n\n| Item | Result |\n| --- | --- |");
        foreach (var x in Native.Screens()) L("Display", $"{x.Bounds.W}×{x.Bounds.H} at {x.Scale:P0}{(x.Primary ? ", primary" : "")}"); L("Glass", Comfort.Opaque ? "Solid" : "Live backdrop"); L("Output", Audio.Output.Ok ? $"{Audio.Output.Name}, {Audio.Output.Value:P0}" : Audio.Output.Reason); L("Microphone", Audio.Mic.Ok ? Audio.Mic.Name : Audio.Mic.Reason); L("Audio devices", string.Join("; ", Devices.All.Select(d => $"{d.Name} ({d.Kind}, {d.Status})"))); L("App sessions", Audio.Sessions.Length); L("Brightness", Brightness.Now.Ok ? $"{Brightness.Now.Name}, {Brightness.Now.Value:P0}" : Brightness.Now.Reason); L("Bluetooth", Radios.Bluetooth.Detail + (Radios.Bluetooth.Ok ? "" : " (not controllable)")); L("Wi-Fi", (Radios.Wifi.On ? "On" : Radios.Wifi.Detail) + (Radios.Wifi.Ok ? "" : " (not controllable)")); L("Media sessions", Media.Now == null ? Media.Reason : "Available"); L("Installed apps", Catalog.Apps.Length); L("Pebblewick", Companion.State("Pebblewick")); L("Volt", Companion.State("Volt"));
        var gaps = new List<double>(); double start = -1; var (left, width, _, _) = dock.BedNow; var end = new TaskCompletionSource(); Frame.Run(Sweep); await end.Task; dock.Pretend(null); gaps.Sort(); double P(double q) => gaps[(int)(q * (gaps.Count - 1))] * 1000; L("Sweep frames", $"{gaps.Count} in 6 s; median {P(.5):0.00} ms, p95 {P(.95):0.00} ms, p99 {P(.99):0.00} ms, worst {gaps[^1] * 1000:0.0} ms");
        if (Environment.GetCommandLineArgs().Contains("--stress"))
        {
            // Every panel 20 times: half are turned round part-way and reopened at once. Then 100 window lists.
            var self = Process.GetCurrentProcess(); Panel[] all = [StartPanel.For(s), SearchPanel.For(s), FinishPanel.For(s, 300), ControlPanel.For(s), HubPanel.For(s), SpacesPanel.For(s, 300), AgendaPanel.For(s), DevicesPanel.For(s)]; int wrong = 0;
            foreach (var p in all) for (int i = 0; i < 20; i++) { p.Launch(); if (Panel.Active != p) wrong++; await Task.Delay(i % 2 == 0 ? 40 : 110); Panel.CloseActive(); if (Panel.Active != null) wrong++; if (i % 2 == 0) await Task.Delay(25); }
            await Task.Delay(700); int stuck = all.Count(p => p.Visible); L("Panels opened and closed", $"{all.Length} × 20, {wrong} wrong owners, {stuck} left on screen");
            async Task<(long mb, int handles)> Weigh() { await Task.Delay(700); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); self.Refresh(); return (self.PrivateMemorySize64 / 1048576, self.HandleCount); }
            if (dock.Tiles.FirstOrDefault(t => t.Windows.Length > 0) is { } tile) { async Task Fans(int n) { for (int i = 0; i < n; i++) { Fan.Show(dock, tile, false); await Task.Delay(60); Panel.CloseActive(false); await Task.Delay(50); } } await Fans(20); var a = await Weigh(); await Fans(100); var b = await Weigh(); L("100 window lists", $"{a.mb} to {b.mb} MB private, {a.handles} to {b.handles} handles"); }
        }
        await Task.Delay(2500); long f = Frame.Count; var me = Process.GetCurrentProcess(); var cpu = me.TotalProcessorTime; await Task.Delay(10000); me.Refresh(); L("Idle for 10 s", $"{Frame.Count - f} frames drawn, {(me.TotalProcessorTime - cpu).TotalMilliseconds / 100 / Environment.ProcessorCount:0.00}% CPU, {me.PrivateMemorySize64 / 1048576} MB private"); Directory.CreateDirectory(Store.Folder); File.WriteAllText(Path.Combine(Store.Folder, "capabilities.md"), o.ToString()); App.Quit();
        bool Sweep(double dt, double now) { if (start < 0) { start = now; return true; } double t = now - start; if (t > .5) gaps.Add(dt); dock.Pretend(left + width * (.5 + .45 * Math.Sin(t * 2.1))); if (t < 6) return true; end.SetResult(); return false; }
    }
}
