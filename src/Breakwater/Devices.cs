using System.Text.Json;
using System.Text.RegularExpressions;
using Windows.Devices.Enumeration;
namespace Breakwater;

/// <summary>One physical device with all the endpoints Windows made for it.</summary>
record AudioDevice(string Key, string Name, string Kind, Endpoint[] Endpoints, bool Strong)
{
    public bool Active => Endpoints.Any(e => e.Active);
    public bool Output => Endpoints.Any(e => e.Render && e.Active);
    public bool Default => Endpoints.Any(e => e.Render && e.Default);
    public bool Calls => Endpoints.Any(e => e.Calls);
    public bool Bluetooth => Endpoints.Any(e => e.Bus.StartsWith("BTH", StringComparison.OrdinalIgnoreCase));
    /// <summary>Only facts Windows has confirmed.</summary>
    public string Status => string.Join(" · ", new[] { Active ? "Connected" : "Not connected", Default ? "Default output" : null, Calls ? "Calls" : null }.Where(s => s != null));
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

/// <summary>Decides when a connection deserves a card. Time is passed in, so the churn rules can be tested.</summary>
sealed class Arrivals
{
    HashSet<string>? known; string? output; readonly Dictionary<string, double> leaving = [];
    /// <summary>Returns keys to announce. The first snapshot is an inventory, not news. A profile change that drops a device for under 1.2 s is ignored.</summary>
    public string[] Feed(double now, IReadOnlyCollection<string> active, string? defaultKey)
    {
        if (known == null) { known = [.. active]; output = defaultKey; return []; }
        foreach (var k in known.Where(k => !active.Contains(k))) leaving.TryAdd(k, now);
        foreach (var (k, at) in leaving.ToArray()) if (active.Contains(k)) leaving.Remove(k); else if (now - at >= 1.2) { leaving.Remove(k); known.Remove(k); }
        var news = active.Where(k => known.Add(k)).ToList();
        if (defaultKey != output && !(output != null && leaving.ContainsKey(output))) { output = defaultKey; if (defaultKey != null && !news.Contains(defaultKey)) news.Add(defaultKey); }
        return [.. news];
    }
    public bool Waiting => leaving.Count > 0;
}

/// <summary>Live device inventory plus the local model registry.</summary>
static class Devices
{
    static readonly System.Windows.Threading.DispatcherTimer settle = new() { Interval = TimeSpan.FromMilliseconds(350) };
    static readonly Arrivals arrivals = new(); static readonly Dictionary<string, (string? evidence, string? model, int? battery)> facts = []; static int generation;
    public static AudioDevice[] All { get; private set; } = [];
    public static event Action? Changed;
    public static event Action<AudioDevice>? Arrived;
    static bool started;
    public static void Start()
    {
        settle.Tick += (_, _) => { settle.Stop(); Update(); };
        Endpoint[]? seen = null;
        Audio.Changed += () => { if (ReferenceEquals(seen, Audio.Endpoints)) return; seen = Audio.Endpoints; settle.Stop(); settle.Start(); };
    }
    static async void Update()
    {
        int mine = ++generation;
        All = Recognise.Group(Audio.Endpoints);
        if (All.Length == 0 && !started) return;
        started = true;
        Changed?.Invoke();
        foreach (var d in All.Where(d => d.Strong && d.Active)) { var f = await Facts(d.Key); if (mine != generation) return; facts[d.Key] = f; Verify(d.Key, f.evidence); }
        Changed?.Invoke();
        foreach (var k in arrivals.Feed(Environment.TickCount64 / 1000.0, [.. All.Where(d => d.Output).Select(d => d.Key)], All.FirstOrDefault(d => d.Default)?.Key))
            if (All.FirstOrDefault(d => d.Key == k) is { } d) Arrived?.Invoke(d);
        if (arrivals.Waiting) settle.Start();
    }
    const string Battery = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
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
    public static int? BatteryOf(AudioDevice d) => facts.TryGetValue(d.Key, out var f) ? f.battery : null;
    public static string EvidenceOf(AudioDevice d) => facts.TryGetValue(d.Key, out var f) ? f.evidence ?? "" : "";
    /// <summary>The model, but only from a confirmed binding or the vendor's own id.</summary>
    public static string? ModelOf(AudioDevice d) => Store.Saved.Models.TryGetValue(d.Key, out var m) && m.Confirmed ? m.Model : facts.TryGetValue(d.Key, out var f) ? f.model : null;
    /// <summary>The clip, model file or photo folder for this device; null when nothing verified is on hand.</summary>
    public static string? MediaOf(AudioDevice d)
    {
        if (!Store.Saved.Models.TryGetValue(d.Key, out var m) || !m.Confirmed || m.Media == null) return null;
        var p = Path.Combine(MediaFolder, m.Media); return File.Exists(p) || Directory.Exists(p) ? p : null;
    }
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
    public static string[] Turntable(string dir) => [.. Directory.GetFiles(dir).Where(f => Path.GetExtension(f).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".webp").Order(StringComparer.OrdinalIgnoreCase)];
}
