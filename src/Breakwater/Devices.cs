using System.Text.Json;
using System.Text.RegularExpressions;
using Windows.Devices.Enumeration;
namespace Breakwater;

/// <summary>One physical device with all the endpoints Windows made for it.</summary>
record AudioDevice(string Key, string Name, string Kind, Endpoint[] Endpoints, bool Strong, bool Demo = false)
{
    public bool Active => Endpoints.Any(e => e.Active);
    public bool Output => Endpoints.Any(e => e.Render && e.Active);
    public bool Default => Endpoints.Any(e => e.Render && e.Default);
    public bool Calls => Endpoints.Any(e => e.Calls);
    public bool Bluetooth => Endpoints.Any(e => e.Bus.StartsWith("BTH", StringComparison.OrdinalIgnoreCase));
    public bool Head => Kind is "Earbuds" or "Headphones" or "Headset";
    /// <summary>A Bluetooth endpoint or a sensed jack is active only while something is there. A USB receiver or a screen is merely available.</summary>
    public string Presence => !Active ? "Not connected" : Bluetooth || !Strong && Endpoints.Any(e => e.Form is 3 or 5) ? "Connected" : "Available";
    /// <summary>Only facts Windows has confirmed.</summary>
    public string Status => string.Join(" · ", new[] { Presence, Default ? "Default output" : Endpoints.Any(e => e.Render && e.System) ? "System sounds" : null, Calls ? "Calls" : null }.Where(s => s != null));
    /// <summary>Where sound goes, seen from this device.</summary>
    public string Route(AudioDevice? output) => Default ? Calls ? "Default output · Calls" : "Default output" : (Calls ? "Calls · " : "") + (output == null ? "No active output" : $"Output {(Calls ? "is" : "remains")} {output.Name}");
}

static partial class Recognise
{
    static readonly Guid Computer = new("00000000-0000-0000-FFFF-FFFFFFFFFFFF");
    /// <summary>Joins endpoints by physical container only. Two pairs with one name stay two devices; the PC's own container joins nothing.</summary>
    public static AudioDevice[] Group(IEnumerable<Endpoint> all) => [.. all
        .GroupBy(e => e.Container == Guid.Empty || e.Container == Computer ? e.Id : e.Container.ToString())
        .Select(g => { var list = g.OrderByDescending(e => e.Default).ThenByDescending(e => e.Render).ThenByDescending(e => e.Active).ToArray(); var name = Label(list[0].Name); return new AudioDevice(g.Key, name, Kind(name, list), list, list[0].Container != Guid.Empty && list[0].Container != Computer); })
        .OrderByDescending(d => d.Default).ThenByDescending(d => d.Active).ThenBy(d => d.Name)];

    [GeneratedRegex(@"^[^(]*\((?:\d+- )?(.+)\)$")] private static partial Regex Inside();
    /// <summary>"Headphones (2- AirPods Pro)" is Windows' way of saying "AirPods Pro".</summary>
    public static string Label(string endpoint) => Inside().Match(endpoint) is { Success: true } m && !m.Groups[1].Value.Contains("High Definition Audio") && !m.Groups[1].Value.Contains("Realtek") ? m.Groups[1].Value : endpoint;
    /// <summary>A category for the glyph only. A name never proves a product.</summary>
    public static string Kind(string name, Endpoint[] list)
    {
        if (Regex.IsMatch(name, "airpods max", RegexOptions.IgnoreCase)) return "Headphones";
        if (Regex.IsMatch(name, "airpods|buds|earbud|a20i|zone true wireless", RegexOptions.IgnoreCase)) return "Earbuds";
        return list.FirstOrDefault(e => e.Render)?.Form switch { 3 => "Headphones", 5 => "Headset", 1 => "Speakers", 9 => "Display audio", 8 => "Digital output", _ => list.Any(e => e.Render) ? "Audio output" : "Microphone" };
    }

    // Apple's Bluetooth product ids (vendor 0x004C), which Windows keeps in the hardware id. This is identity, unlike the name.
    static readonly Dictionary<int, string> apple = new()
    {
        [0x2002] = "AirPods (1st generation)", [0x200F] = "AirPods (2nd generation)", [0x2013] = "AirPods (3rd generation)", [0x2019] = "AirPods 4", [0x201B] = "AirPods 4 (ANC)",
        [0x200E] = "AirPods Pro", [0x2014] = "AirPods Pro (2nd generation)", [0x2024] = "AirPods Pro (2nd generation, USB-C)", [0x2027] = "AirPods Pro 3", [0x200A] = "AirPods Max", [0x201F] = "AirPods Max (USB-C)",
    };
    public static IEnumerable<string> AppleModels => apple.Values;
    [GeneratedRegex(@"VID&(?:0001|0002)?([0-9A-F]{4})_PID&([0-9A-F]{4})|VID_([0-9A-F]{4})&PID_([0-9A-F]{4})", RegexOptions.IgnoreCase)] private static partial Regex Ids();
    /// <summary>Vendor and product from hardware ids, with a model name where the pair is known. Evidence is kept so a later change can void a match.</summary>
    public static (string evidence, string? model)? FromHardware(IEnumerable<string> ids)
    {
        foreach (var id in ids)
            if (Ids().Match(id) is { Success: true } m)
            {
                string v = (m.Groups[1].Success ? m.Groups[1] : m.Groups[3]).Value.ToUpperInvariant(), p = (m.Groups[2].Success ? m.Groups[2] : m.Groups[4]).Value.ToUpperInvariant();
                return ($"{v}:{p}", v == "004C" && apple.TryGetValue(Convert.ToInt32(p, 16), out var name) ? name : null);
            }
        return null;
    }
    public static bool IsApple(string? model) => model?.StartsWith("AirPods", StringComparison.OrdinalIgnoreCase) == true;
}

/// <summary>What happened to a device. Current, Connected and Output introduce it; Roles only updates the card that is there.</summary>
enum What { Current, Connected, Output, Roles, Gone, Fallback, Silence }
record News(What What, AudioDevice? Device) { public bool Introduces => What is What.Current or What.Connected or What.Output; }
record Heard(string Key, bool Head, bool Default, bool Calls);

/// <summary>Compares each confirmed snapshot of the active outputs with the last. Time is passed in, so the churn rules can be tested.</summary>
sealed class Arrivals
{
    HashSet<string>? known; string? output, calls; readonly Dictionary<string, double> leaving = [], met = [], back = [];
    /// <summary>A profile change that drops a device for under 1.2 s is ignored. A device met in the last 8 s is updated in place, never introduced again.</summary>
    public (string? Key, What What)[] Feed(double now, IReadOnlyCollection<Heard> active)
    {
        var def = active.FirstOrDefault(a => a.Default); var call = active.FirstOrDefault(a => a.Calls)?.Key;
        if (known == null) { known = [.. active.Select(a => a.Key)]; output = def?.Key; calls = call; if (def is not { Head: true }) return []; met[def.Key] = now; return [(def.Key, What.Current)]; }      // the first look is an inventory; only a headset in use is worth a word
        var news = new List<(string?, What)>(); bool lost = false;
        foreach (var k in known.Where(k => active.All(a => a.Key != k))) leaving.TryAdd(k, now);
        foreach (var (k, at) in leaving.ToArray()) if (active.Any(a => a.Key == k)) { leaving.Remove(k); back[k] = now; } else if (now - at >= 1.2) { leaving.Remove(k); known.Remove(k); met.Remove(k); news.Add((k, What.Gone)); lost |= k == output; }
        var fresh = active.Where(a => known.Add(a.Key)).OrderBy(a => a.Default).Select(a => a.Key).ToArray(); foreach (var k in fresh) { met[k] = now; news.Add((k, What.Connected)); }
        bool Met(string k) => met.TryGetValue(k, out var at) && now - at < 8;
        if (def?.Key != output && !(output != null && leaving.ContainsKey(output)))
        {
            var was = output; output = def?.Key; if (was != null && known.Contains(was) && back.TryGetValue(was, out var came) && now - came < 3) news.Add((was, What.Roles));      // it only changed profile, for a call: Windows sent the music elsewhere
            else if (output == null) news.Add((null, What.Silence)); else if (Met(output)) { if (!fresh.Contains(output)) news.Add((output, What.Roles)); } else if (lost) news.Add((output, What.Fallback)); else { met[output] = now; news.Add((output, What.Output)); }
        }
        if (call != calls && !(calls != null && leaving.ContainsKey(calls))) { calls = call; if (call != null && !news.Any(n => n.Item1 == call)) news.Add((call, What.Roles)); }
        return [.. news];
    }
    public bool Waiting => leaving.Count > 0;
}

/// <summary>Live device inventory plus the local model registry.</summary>
static class Devices
{
    static readonly System.Windows.Threading.DispatcherTimer settle = new(System.Windows.Threading.DispatcherPriority.Input); static double first;
    static readonly Arrivals arrivals = new(); static readonly Dictionary<string, (string? evidence, string? model, int? battery)> facts = []; static int generation, labels;
    public static AudioDevice[] All { get; private set; } = [];
    public static AudioDevice? Now => All.FirstOrDefault(d => d.Default);
    public static event Action? Changed;
    public static event Action<News>? Heard;
    static double Clock => Environment.TickCount64 / 1000.0;
    public static void Start()
    {
        settle.Tick += (_, _) => { settle.Stop(); first = 0; Update(); };
        Endpoint[]? seen = null;
        // A burst becomes one look 300 ms after it calms down, or 900 ms after it began, whichever is sooner.
        Audio.Changed += () => { if (!Audio.Listed || ReferenceEquals(seen, Audio.Endpoints)) return; seen = Audio.Endpoints; if (first == 0) first = Clock; Again(Math.Clamp(first + .9 - Clock, .001, .3)); };
    }
    static void Again(double s) { settle.Stop(); settle.Interval = TimeSpan.FromSeconds(s); settle.Start(); }
    static void Update()
    {
        int mine = ++generation; All = Recognise.Group(Audio.Endpoints); Changed?.Invoke();
        foreach (var (key, what) in arrivals.Feed(Clock, [.. All.Where(d => d.Output).Select(d => new Heard(d.Key, d.Head, d.Default, d.Calls))]))
        {
            var d = All.FirstOrDefault(d => d.Key == key); Trace($"{Tag(key)} {what}{(d == null ? "" : $", {d.Kind}, {d.Presence}{(d.Default ? ", default" : "")}{(d.Calls ? ", calls" : "")}")}, look {mine}"); Heard?.Invoke(new(what, d));      // never waits for artwork, battery or model
        }
        if (arrivals.Waiting) Again(.35);
        if (All.Any(d => d.Active && d.Name == "Audio device") && labels++ < 4) Task.Delay(700 * labels).ContinueWith(_ => Audio.Refresh()); else if (All.All(d => d.Name != "Audio device")) labels = 0;      // Windows can be late with the name
        Learn(mine);
    }
    static long learned;
    static async void Learn(int mine)
    {
        learned = Environment.TickCount64; bool more = false; foreach (var d in All.Where(d => d.Strong && d.Active)) { var f = await Facts(d.Key); if (mine != generation) return; more |= !facts.TryGetValue(d.Key, out var had) || had != f; facts[d.Key] = f; Verify(d.Key, f.evidence); }
        if (more) Changed?.Invoke();
    }

    // ---- a record of this run for the diagnostic page: no names, ids or serials
    static readonly Queue<string> trace = new(); static readonly Dictionary<string, string> tags = []; static readonly long began = Environment.TickCount64;
    public static string[] Traced { get { lock (trace) return [.. trace]; } }
    public static string Tag(string? key) { if (key == null) return "none"; lock (trace) return tags.TryGetValue(key, out var t) ? t : tags[key] = "device " + (tags.Count + 1); }
    public static void Trace(string line) { lock (trace) { trace.Enqueue($"{(Environment.TickCount64 - began) / 1000.0,8:0.000}  {line}"); while (trace.Count > 200) trace.Dequeue(); } }
    /// <summary>Shows the real current output again. Only the rule against repeats is skipped.</summary>
    public static void Replay() { Trace("replay"); Heard?.Invoke(Now is { } d ? new(What.Current, d) : new(What.Silence, null)); }
    /// <summary>A made-up headset for checking the card. Marked as a demo and never part of the list or the route.</summary>
    public static void Test() { Trace("test card"); Heard?.Invoke(new(What.Connected, new("demo", "Tide One", "Headphones", [new("demo", "Tide One", true, 1, 3, Guid.Empty, "BTH", false, false)], false, true))); }
    const string Battery = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    /// <summary>The charge a device reports of itself, or null.</summary>
    public static async Task<int?> Charge(string container) => (await Facts(container)).battery;
    static async Task<(string? evidence, string? model, int? battery)> Facts(string container)
    {
        try
        {
            string? evidence = null, model = null; int? battery = null;
            foreach (var d in await DeviceInformation.FindAllAsync($"System.Devices.ContainerId:=\"{{{container}}}\"", ["System.Devices.HardwareIds", Battery], DeviceInformationKind.Device))
            {
                if (evidence == null && d.Properties.TryGetValue("System.Devices.HardwareIds", out var h) && h is string[] ids && Recognise.FromHardware(ids) is { } f) (evidence, model) = f;
                if (d.Properties.TryGetValue(Battery, out var b) && b is byte n && n <= 100) battery = n;       // only what the device itself reports
            }
            return (evidence, model, battery);
        }
        catch (Exception e) { Log.Error("device facts", e); return default; }
    }
    /// <summary>A confirmed match is void when the hardware behind it is no longer the same.</summary>
    static void Verify(string key, string? evidence)
    {
        if (evidence != null && Store.Saved.Models.TryGetValue(key, out var m) && m.Evidence != "" && m.Evidence != evidence) Forget(key);
    }
    /// <summary>Windows does not announce a new charge. Whoever shows it asks here, and what is over a minute old is read again.</summary>
    public static int? BatteryOf(AudioDevice d) { if (d.Strong && d.Active && Environment.TickCount64 - learned > 60_000) Learn(generation); return facts.TryGetValue(d.Key, out var f) ? f.battery : null; }
    public static string EvidenceOf(AudioDevice d) => facts.TryGetValue(d.Key, out var f) ? f.evidence ?? "" : "";
    /// <summary>The model, but only from a confirmed binding or the vendor's own id.</summary>
    public static string? ModelOf(AudioDevice d) => Store.Saved.Models.TryGetValue(d.Key, out var m) && m.Confirmed ? m.Model : facts.TryGetValue(d.Key, out var f) ? f.model : null;
    /// <summary>The clip, model file or photo folder for this device; null when nothing verified is on hand.</summary>
    public static string? MediaOf(AudioDevice d)
    {
        if (!Store.Saved.Models.TryGetValue(d.Key, out var m) || !m.Confirmed || m.Media == null) return null;
        var p = Path.Combine(MediaFolder, m.Media); return File.Exists(p) || Directory.Exists(p) ? p : null;
    }
    /// <summary>The pictures Breakwater drew itself for this model, or null. Only for a model that is known, never by the name alone.</summary>
    public static string? Drawn(string? model) => model is "AirPods Pro" or "AirPods Pro (2nd generation)" or "AirPods Pro (2nd generation, USB-C)" ? "pods" : null;
    public static string MediaFolder => Path.Combine(Store.Folder, "media");
    public static void Bind(AudioDevice d, string model, string? media) => Store.Set(s => s with { Models = new(s.Models) { [d.Key] = new(model, null, EvidenceOf(d), media ?? (s.Models.TryGetValue(d.Key, out var old) && old.Model == model ? old.Media : null), true) } });
    public static void Forget(string key) => Store.Set(s => { var m = new Dictionary<string, ModelMatch>(s.Models); m.Remove(key); return s with { Models = m }; });

    /// <summary>Copies a chosen clip, .glb or turntable folder into private storage. The original is left alone.</summary>
    public static async Task<string> Import(string source)
    {
        Directory.CreateDirectory(MediaFolder); var name = Guid.NewGuid().ToString("N") + (Directory.Exists(source) ? "" : Path.GetExtension(source).ToLowerInvariant()); var to = Path.Combine(MediaFolder, name);
        await Task.Run(() =>
        {
            if (!Directory.Exists(source)) { File.Copy(source, to); return; }
            var shots = Turntable(source); if (shots.Length is < 24 or > 144) throw new InvalidDataException("A turntable needs 24 to 144 photos in order.");
            Directory.CreateDirectory(to); for (int i = 0; i < shots.Length; i++) File.Copy(shots[i], Path.Combine(to, $"{i:000}{Path.GetExtension(shots[i])}"));
        });
        return name;
    }
    public static string[] Turntable(string dir) => [.. Directory.GetFiles(dir).Where(f => Path.GetExtension(f).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".webp").OrderBy(f => Path.GetFileName(f), byNumber)];
    /// <summary>2 comes before 10, whether or not the numbers are padded.</summary>
    static readonly StringComparer byNumber = StringComparer.Create(System.Globalization.CultureInfo.InvariantCulture, System.Globalization.CompareOptions.NumericOrdering | System.Globalization.CompareOptions.IgnoreCase);
}
