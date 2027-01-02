using System.Numerics;
namespace Breakwater;

/// <summary>What matters more. Volume sits below a device: a held volume key must not push a headset out of sight.</summary>
enum Rank { Note = 10, Music = 20, Focus = 30, Transfer = 40, Level = 45, Device = 50, Mic = 60 }
/// <summary>One thing that is going on. Until is on the frame clock in seconds; most things last until they are taken away.</summary>
record Act(string Id, Rank Rank, string Page, double Until = double.PositiveInfinity, bool Private = false);

/// <summary>Everything that is going on, and which two of it are shown. A thing pushed out of sight is kept as it was.</summary>
sealed class Acts
{
    readonly List<Act> all = [];
    /// <summary>Of music and the timer, the one chosen last sits in front.</summary>
    public string? Chosen;
    public void Put(Act a) { all.RemoveAll(x => x.Id == a.Id); all.Add(a); }
    public bool Drop(string id) => all.RemoveAll(x => x.Id == id) > 0;
    public bool Has(string id) => all.Any(x => x.Id == id);
    /// <summary>When the next one runs out.</summary>
    public double Next => all.Count == 0 ? double.PositiveInfinity : all.Min(a => a.Until);
    public (Act? First, Act? Second, Act[] More) See(double now, bool hide = false)
    {
        all.RemoveAll(a => a.Until <= now); var o = all.Where(a => !hide || !a.Private).Select((a, i) => (a, i)).OrderByDescending(x => x.a.Rank).ThenByDescending(x => x.i).Select(x => x.a).ToList();
        int m = o.FindIndex(a => a.Rank == Rank.Music), f = o.FindIndex(a => a.Rank == Rank.Focus); if (m >= 0 && f >= 0 && o[f].Id != Chosen) (o[m], o[f]) = (o[f], o[m]);      // the song keeps its place and the timer comes out beside it
        return (o.ElementAtOrDefault(0), o.ElementAtOrDefault(1), [.. o.Skip(2)]);
    }
}

/// <summary>Whether the notch is at rest, peeking or open, and on which page. Time is passed in.</summary>
sealed class NotchState
{
    public const double Dwell = .33, Leave = .39;
    public bool Peek { get; private set; } public bool Pinned { get; private set; }
    public bool Open => Peek || Pinned || until > 0;
    /// <summary>Opened by an event, and closing by itself.</summary>
    public bool Passing => until > 0 && !Pinned && !Peek;
    public string Page { get; private set; } = "music"; public string? Behind { get; private set; }
    /// <summary>Counts every change of page, so that something late can tell it is too late.</summary>
    public int Generation { get; private set; }
    double since = -1, left = -1, until; bool over;
    public void Hover(double now, bool on) { if (over == on) return; over = on; if (on) { since = now; left = -1; } else { since = -1; left = now; if (until > 0) until = Math.Max(until, now + 1.2); } }
    /// <summary>peek: hovering may open it. hold: something in it is being dragged, typed in or menu-picked from.</summary>
    public bool Tick(double now, bool peek, bool hold, string front, double dwell = Dwell)
    {
        if (over && !Open && peek && since >= 0 && now - since >= dwell) { Peek = true; Go(front); return true; }
        if (hold || over) { if (until > 0 && until < now + .1) until = now + .1; return false; }
        if (Peek && left >= 0 && now - left >= Leave) { Peek = false; if (!Pinned) Generation++; return true; }
        if (until > 0 && now >= until) { until = 0; if (!Pinned && !Peek) Generation++; return true; }
        return false;
    }
    /// <summary>Opened for a pointer that rests where the notch stepped aside. It closes by itself if the pointer turns out to be gone.</summary>
    public bool Look(string page, double now) { if (Open) return false; Peek = true; left = over ? -1 : now; Go(page); return true; }
    public bool Moving => over && !Open || Peek && !over || until > 0;
    void Go(string page) { if (Page == page) return; Page = page; Generation++; }
    public void Click(string page, string? behind = null) { Pinned = true; Peek = false; until = 0; Behind = behind; Go(page); }
    /// <summary>An event asks for a page. False while someone is using the notch: then it waits its turn.</summary>
    public bool Show(string page, double now, double seconds) { if (Pinned || Peek && Page != page) return false; Behind = null; Go(page); until = now + seconds; Generation++; return true; }
    /// <summary>One level back: a page inside a page first, then the whole notch.</summary>
    public void Back() { if (Behind is { } b) { Behind = null; Go(b); } else Close(); }
    public void Close() { Pinned = Peek = false; until = 0; Behind = null; since = -1; Generation++; }
}

/// <summary>
/// Tells a pointer that comes to rest on a place from one that passes, clicks what lies under it, or was parked there all along.
/// After a click, and after it was used, the pointer has to leave and come back.
/// </summary>
sealed class Linger(double after, double slack)
{
    (double x, double y)? spot; double since = -1; bool spent;
    public void Forget() { spot = null; since = -1; }
    public void Spend() => spent = true;
    public bool See(double now, double x, double y, bool inside, bool pressed)
    {
        if (!inside) { spot = (x, y); since = -1; spent = false; return false; }
        if (pressed) spent = true; if (spot is not { } s) spot = (x, y); else if (Math.Max(Math.Abs(x - s.x), Math.Abs(y - s.y)) > slack) { spot = (x, y); since = now; }
        return !spent && since >= 0 && now - since >= after;
    }
}

/// <summary>Pausing the music while an app uses the microphone, for those who ask for it, and what may be resumed afterwards.</summary>
sealed class Pausing
{
    (string App, string Title, string Output)? mine;
    /// <summary>True when the music should be paused now.</summary>
    public bool Begins(bool wanted, string? app, string title, bool playing, string output) { if (!wanted || !playing || app == null || mine != null) return false; mine = (app, title, output); return true; }
    /// <summary>Any press of play or pause by the user ends our claim.</summary>
    public void Touched() => mine = null;
    /// <summary>True when the same song on the same player and the same output is still paused because of us.</summary>
    public bool Ends(string? app, string title, bool playing, string output) { var m = mine; mine = null; return m is { } x && !playing && x == (app, title, output); }
}

/// <summary>Headphones that leave while they are in use, so that the music does not go on from the speakers.</summary>
static class Parting
{
    /// <summary>The headphones that sound went to before and that are not there any more. Choosing another output, or a change of profile for a call, is not leaving.</summary>
    public static AudioDevice? Lost(Endpoint[] before, Endpoint[] after) => Recognise.Group(before).FirstOrDefault(d => d.Default && d.Head) is { Output: true } d && !Recognise.Group(after).Any(x => x.Key == d.Key && x.Output) ? d : null;
    /// <summary>A device's own battery: once at 15 % and once at 5 %. It has to be charged past 20 % before it counts anew.</summary>
    public static (bool Say, int Warned) Weak(int percent, int warned) { int at = percent <= 5 ? 5 : percent <= 15 ? 15 : percent > 20 ? 100 : warned; return at < warned ? (true, at) : (false, at == 100 ? 100 : warned); }
}

static class NotchShape
{
    /// <summary>The outline, clockwise, as one closed figure. attached 1 hangs from the edge on concave shoulders; 0 floats with four round corners.</summary>
    public static Vector2[] Outline(double cx, double top, double w, double h, double shoulder, double radius, double attached)
    {
        w = Math.Max(w, 2); h = Math.Max(h, 2); double s = shoulder * M.Clamp(attached * 2 - 1), t = Math.Min(radius, h / 2) * M.Clamp(1 - attached * 2), r = Math.Min(radius, Math.Min(w / 2, h - Math.Max(t, Math.Min(s, h / 2)))), l = cx - w / 2, e = cx + w / 2; s = Math.Min(s, h - r); var p = new List<Vector2>();
        void Arc(double x, double y, double rad, double from, double to) { for (int i = 0; i <= 10; i++) { double a = (from + (to - from) * i / 10) * Math.PI / 180; p.Add(new((float)(x + rad * Math.Cos(a)), (float)(y + rad * Math.Sin(a)))); } }
        if (s > .05) { Arc(l - s, top + s, s, -90, 0); } else if (t > .05) Arc(l + t, top + t, t, 180, 270); else p.Add(new((float)l, (float)top));
        var left = p.ToArray(); p.Clear();
        if (s > .05) Arc(e + s, top + s, s, 270, 180); else if (t > .05) Arc(e - t, top + t, t, 270, 360); else p.Add(new((float)e, (float)top));
        Arc(e - r, top + h - r, r, 0, 90); Arc(l + r, top + h - r, r, 90, 180);
        return s > .05 ? [.. p, .. left.Reverse()] : [.. left, .. p];
    }
    /// <summary>How the primary moves aside and where the second one stands, both from the centre.</summary>
    public const double Shift = -21, Bubble = 29, BubbleTop = 5, Air = 8;
    public static double BubbleAt(double width) => Shift + width / 2 + Air + Bubble / 2;
}

/// <summary>Turns what the services report into activities. The notch on every screen shows the same ones.</summary>
static class Activity
{
    public static readonly Acts Acts = new(); public static event Action? Changed;
    public record Line(string Icon, string Text, string Detail, double? Value = null, DateTime At = default, string Page = "message");
    /// <summary>The short-lived line now, and the last few for the Notices page.</summary>
    public static Line? Level { get; private set; } public static Line? Message { get; private set; } public static readonly List<Line> Past = [];
    /// <summary>The device of the last card, as it is now.</summary>
    public static AudioDevice? Card => card is not { } c ? null : c.Demo ? c : Devices.All.FirstOrDefault(d => d.Key == c.Key); static AudioDevice? card; public static What Why { get; private set; }
    public static double Clock => Environment.TickCount64 / 1000.0;
    static double ours; static readonly Pausing pausing = new(); static string mic = "";
    /// <summary>Someone is moving one of our own sliders, which already shows the value.</summary>
    public static void Ours() => ours = Clock + .8;
    public static string? MicApp => Audio.Talkers.Length == 0 ? null : Path.GetFileNameWithoutExtension(Audio.Talkers[0]) is { Length: > 0 } n ? char.ToUpper(n[0]) + n[1..] : "An app";

    public static void Start()
    {
        Reading sound = Audio.Output, voice = Audio.Mic, light = Brightness.Now;
        Audio.Changed += () =>
        {
            var o = Audio.Output; var m = Audio.Mic; if (o.Ok && sound.Ok && o.Target == sound.Target && (Math.Abs(o.Value - sound.Value) > .004 || o.Muted != sound.Muted)) Show(o.Muted ? "mute" : "sound", o.Muted ? "Muted" : "Volume", o.Muted ? 0 : o.Value);
            if (m.Ok && voice.Ok && m.Target == voice.Target && m.Muted != voice.Muted) Show("mic", m.Muted ? "Microphone muted" : "Microphone on", null); (sound, voice) = (o, m); Talk(); if (!ReferenceEquals(ends, Audio.Endpoints)) { var was = ends; ends = Audio.Endpoints; if (Parting.Lost(was, ends) is { } gone) _ = Part(gone); else if (away != null && Recognise.Group(ends).Any(d => d.Default && d.Key == away)) Back(); }
        };
        Brightness.Changed += () => { var b = Brightness.Now; if (b.Ok && light.Ok && b.Target == light.Target && Math.Abs(b.Value - light.Value) > .004) Show("sun", "Brightness", b.Value); light = b; };
        Media.Changed += Music; Focus.Changed += Music; Store.Changed += Music; Focus.Finished += () => { Say("timer", Focus.Kind == 0 ? "Focus finished" : "Break finished", Focus.Kind == 0 ? "Time for a break" : "Ready when you are", "timer"); if (Store.Now.NotchHome && !Game.On && !Scenes.Private) App.Shell?.NotchHere().Arrive("alert"); };
        Battery.Changed += what => { if (what != "") Say("", what, Battery.Percent is { } p ? $"{p}%" : "", "bolt"); }; Battery.Start(); Things.Plugged += (icon, name, on) => Say("", name, on ? "Connected" : "Disconnected", icon); Things.Start(); Music(); _ = Cells();
    }
    static Endpoint[] ends = []; static string? away; static double left;
    /// <summary>The headphones in use are gone: pause first, then say so, unless they are back at once.</summary>
    public static async Task Part(AudioDevice d)
    {
        if (!Store.Saved.PauseOnLeave || !await Media.Halt()) return; (away, left) = (d.Key, Clock); double mine = left; await Task.Delay(1000); if (away != d.Key || left != mine || !Media.Halted) return;
        Say("music", "Music paused", $"{d.Name}: {Lang.S("Disconnected")}", "pause", Rank.Mic); if (Store.Now.NotchHome && !Game.On && !Scenes.Private) App.Shell?.NotchHere().Arrive("alert");
    }
    /// <summary>Back within ten seconds, the music goes on by itself. Later it is for the user to say.</summary>
    static void Back() { bool soon = Clock - left < 10; away = null; if (soon) { Done(); _ = Media.Resume(); } }
    /// <summary>The pause has been dealt with, so its line goes.</summary>
    public static void Done() { away = null; if (Past.RemoveAll(p => p.Icon == "pause") > 0) { Acts.Drop("message"); Changed?.Invoke(); } }
    static readonly Dictionary<string, int> weak = [];
    /// <summary>Every ten minutes the Bluetooth things in use are asked for their battery. Those that do not tell are left alone.</summary>
    static async Task Cells()
    {
        await Task.Delay(60_000);
        while (true)
        {
            foreach (var d in await Blue.Here())
                if (d.Kind is not ("Phone" or "Computer") && await Devices.Charge(d.Key) is > 0 and int p) { var (say, now) = Parting.Weak(p, weak.GetValueOrDefault(d.Key, 100)); weak[d.Key] = now; if (say) Say("", $"{d.Name}: {p}%", "Battery is low", d.Icon); }
            await Task.Delay(600_000);
        }
    }
    static void Music()
    {
        bool had = Acts.Has("music"), focus = Acts.Has("focus"); if (Media.Now is { } t && (!Store.Now.MiniPlayer || Store.Now.NotchLyrics) && App.Shell?.Detached != true) { if (!had) Acts.Put(new("music", Rank.Music, "music", Private: true)); } else Acts.Drop("music");
        if (Focus.On) { if (!focus) { Acts.Chosen = null; Acts.Put(new("focus", Rank.Focus, "timer")); } } else Acts.Drop("focus"); Changed?.Invoke();
    }
    /// <summary>Private mode came or went, said in the notch. What is private leaves it in the same moment.</summary>
    public static void Hush(bool on) { Show("lock", on ? "Private mode on" : "Private mode off", null); Changed?.Invoke(); }
    /// <summary>How often a level has come to one of its ends. A held key counts a few times a second at most.</summary>
    public static int Bumps { get; private set; } static double bumped = -9;
    static void Show(string icon, string text, double? value) { if (!Store.Now.NotchLevels || Clock < ours || Panel.Active is ControlPanel) return; if (value is <= 0 or >= 1 && Clock - bumped > .12) { bumped = Clock; Bumps++; } Level = new(icon, text, "", value); Acts.Put(new("level", Rank.Level, "device", Clock + 1.6)); Changed?.Invoke(); }
    /// <summary>A key or a language was switched. It says so at once, whatever the setting for volume and power.</summary>
    public static void Typed(string icon, string text) { if (Game.On) return; Level = new(icon, text, ""); Acts.Put(new("level", Rank.Level, "device", Clock + 1.6)); Changed?.Invoke(); }
    /// <summary>A line with something to say, for four seconds. It is kept in the list of notices for this session.</summary>
    public static void Say(string page, string text, string detail, string icon = "bell", Rank rank = (Rank)42) { Message = new(icon, text, detail, null, DateTime.Now, page == "" ? "message" : page); Past.RemoveAll(p => p.Text == text && p.Page == Message.Page); Past.Insert(0, Message); if (Past.Count > 12) Past.RemoveAt(12); if (Game.On) { Game.Queue(); Changed?.Invoke(); return; } if (Store.Now.NotchLevels || page != "") Acts.Put(new("message", rank, Message.Page, Clock + 4, true)); Changed?.Invoke(); }
    public static void Arrived(News n, bool shown) { if (n.Device == null) return; card = n.Device; Why = n.What; if (shown) Acts.Put(new("device", Rank.Device, "device", Clock + 4.8, true)); Changed?.Invoke(); }
    public static void Gone(string key) { if (card?.Key != key) return; card = null; Acts.Drop("device"); Changed?.Invoke(); }
    /// <summary>An app has the microphone open. Whether that is a call, only the app knows, so it is not called one.</summary>
    static async void Talk()
    {
        var now = string.Join("|", Audio.Talkers); if (now == mic) return; bool was = mic != ""; mic = now; var t = Media.Now;
        if (now != "" && !was) { Acts.Put(new("mic", Rank.Mic, "call")); if (pausing.Begins(Store.Saved.PauseOnMic, t?.AppId, t?.Title ?? "", t?.Playing == true, Audio.Output.Target)) await Media.Toggle(false); }
        else if (now == "") { Acts.Drop("mic"); if (pausing.Ends(t?.AppId, t?.Title ?? "", t?.Playing == true, Audio.Output.Target)) await Media.Toggle(false); } Changed?.Invoke();
    }
    public static void Touched() { pausing.Touched(); Media.Unhalt(); Done(); }
}

static class Battery
{
    public static int? Percent { get; private set; } public static bool Charging { get; private set; } public static event Action<string>? Changed; static int warned = 100;
    public static void Start() { Windows.System.Power.PowerManager.RemainingChargePercentChanged += (_, _) => App.Ui.BeginInvoke(Read); Windows.System.Power.PowerManager.PowerSupplyStatusChanged += (_, _) => App.Ui.BeginInvoke(Read); Windows.System.Power.PowerManager.BatteryStatusChanged += (_, _) => App.Ui.BeginInvoke(Read); Read(); }
    static bool read; static void Read()
    {
        var s = Windows.System.Power.PowerManager.BatteryStatus; if (s == Windows.System.Power.BatteryStatus.NotPresent) { if (Percent == null) return; Percent = null; Changed?.Invoke(""); return; }
        bool plugged = Windows.System.Power.PowerManager.PowerSupplyStatus != Windows.System.Power.PowerSupplyStatus.NotPresent, was = Charging; int p = Windows.System.Power.PowerManager.RemainingChargePercent; Percent = p; Charging = plugged; string say = !read || plugged == was ? "" : plugged ? "Plugged in" : "On battery"; read = true;
        if (plugged || p > 25) warned = 100; else if (Low(p, warned)) { warned = p <= 10 ? 10 : 20; say = "Battery is low"; } Changed?.Invoke(say);
    }
    /// <summary>Once at 20 % and once more at 10 %.</summary>
    public static bool Low(int p, int warned) => p <= 10 && warned > 10 || p <= 20 && warned > 20;
}

/// <summary>Mice, keyboards, controllers and drives as whole devices, the way Windows groups them. Audio is left to Devices, which knows more.</summary>
static class Things
{
    static Windows.Devices.Enumeration.DeviceWatcher? watch; static bool settled; static readonly Dictionary<string, (string icon, string name, bool on)> known = []; public static event Action<string, string, bool>? Plugged;
    public static string? Icon(string[]? kinds) => kinds == null ? null : kinds.Any(k => k.StartsWith("Audio") || k.StartsWith("Multimedia.Headphone") || k.StartsWith("Computer")) ? null : kinds.Select(k => k.StartsWith("Input.Mouse") ? "mouse" : k.StartsWith("Input.Keyboard") ? "key" : k.StartsWith("Input.Gam") ? "game" : k.StartsWith("Storage") ? "usb" : k.StartsWith("PrintFax") || k.StartsWith("Imaging") ? "file" : null).FirstOrDefault(i => i != null);
    public static void Start()
    {
        try
        {
            watch = Windows.Devices.Enumeration.DeviceInformation.CreateWatcher("", ["System.Devices.CategoryIds", "System.Devices.Connected"], Windows.Devices.Enumeration.DeviceInformationKind.DeviceContainer);
            watch.Added += (_, d) => App.Ui.BeginInvoke(() => { if (Icon(d.Properties.GetValueOrDefault("System.Devices.CategoryIds") as string[]) is not { } i) return; bool on = d.Properties.GetValueOrDefault("System.Devices.Connected") is true; known[d.Id] = (i, d.Name, on); if (settled && on) Plugged?.Invoke(i, d.Name, true); });
            watch.Updated += (_, d) => App.Ui.BeginInvoke(() => { if (d.Properties.GetValueOrDefault("System.Devices.Connected") is bool on && known.TryGetValue(d.Id, out var k) && k.on != on) { known[d.Id] = k with { on = on }; if (settled) Plugged?.Invoke(k.icon, k.name, on); } });
            watch.Removed += (_, d) => App.Ui.BeginInvoke(() => { if (known.Remove(d.Id, out var k) && k.on && settled) Plugged?.Invoke(k.icon, k.name, false); }); watch.EnumerationCompleted += (_, _) => App.Ui.BeginInvoke(() => settled = true); watch.Start();
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or ArgumentException) { Log.Error("things", e); }
    }
}
