using System.Text.Json;
using System.Windows.Media;
namespace Breakwater;

record Finish(string Name, string Tint, string Surface, string Rim, string Shadow, double Blur)
{
    public static readonly Finish[] All = [
        new("Silk", "#999ba01f", "#24242ab8", "#bbbbc5", "#37373e", 1.45), new("Crystal", "#bed9ff0c", "#29313c96", "#e2f6ff", "#59829a", .5),
        new("Obsidian", "#0a0b10a6", "#13141bd9", "#5a5c69", "#07080a", 7), new("Frost", "#d9e8ff42", "#4b5566bc", "#ffffff", "#8295aa", 13),
        new("Lagoon", "#05747c61", "#102c32c9", "#73e3de", "#00545d", 3), new("Cobalt", "#1943a25c", "#192740c6", "#69bcff", "#243396", 4),
        new("Rose", "#aa567355", "#412633c9", "#ffcede", "#873855", 4), new("Ember", "#be52124f", "#412920c7", "#ffc690", "#ac3b0e", 3)];
    public static Finish Named(string? n) => All.FirstOrDefault(f => f.Name.Equals(n, StringComparison.OrdinalIgnoreCase)) ?? All[0];
    /// <summary>CSS order: #rrggbb or #rrggbbaa.</summary>
    public static Color Css(string s)
    {
        byte B(int i) => Convert.ToByte(s.Substring(i, 2), 16);
        return Color.FromArgb(s.Length > 7 ? B(7) : (byte)255, B(1), B(3), B(5));
    }
}

/// <summary>Something on the dock. Target is what the shell launches: a path or shell:AppsFolder\id.</summary>
record Pin(string Name, string Target, string? Exe = null, string? AppId = null);

record ModelMatch(string Model, string? Variant, string Evidence, string? Media, bool Confirmed);

record Settings
{
    public const int Current = 8;
    public int Version { get; init; } = Current;
    public string Finish { get; init; } = "Silk";
    public bool AutoGlass { get; init; }
    public double Size { get; init; } = 1;
    public double Magnification { get; init; } = .69;
    public double Gap { get; init; } = 7;
    public double Corner { get; init; } = .32;
    public double Tint { get; init; } = 1;
    public double Clarity { get; init; } = 1;
    public bool Contour { get; init; } = true;
    public bool Genie { get; init; } = true;
    public bool Bounce { get; init; } = true;
    public bool Indicators { get; init; } = true;
    public bool AlbumColour { get; init; } = true;
    public bool Waves { get; init; } = true;
    public bool MiniPlayer { get; init; } = true;
    public bool AutoHide { get; init; }
    public bool ReserveSpace { get; init; } = true;
    public bool HideTaskbar { get; init; } = true;
    public bool ReduceMotion { get; init; }
    public bool BatterySaver { get; init; } = true;
    public bool Shortcuts { get; init; }
    public bool ClipReplay { get; init; } = true;
    public bool AllMonitors { get; init; }
    public bool SeenHints { get; init; }
    public Pin[]? Pins { get; init; }
    public Dictionary<string, ModelMatch> Models { get; init; } = [];

    /// <summary>Anything read from disk is brought into range, whatever wrote it.</summary>
    public Settings Clean() => this with
    {
        Version = Current, Finish = Breakwater.Finish.Named(Finish).Name,
        Size = Fix(Size, .64, 1.36, 1), Magnification = Fix(Magnification, 0, 1, .69), Gap = Fix(Gap, 0, 24, 7), Corner = Fix(Corner, .1, .5, .32),
        Tint = Fix(Tint, 0, 2, 1), Clarity = Fix(Clarity, 0, 1.6, 1), Models = Models ?? [],
        Pins = Pins?.Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(p.Target)).DistinctBy(p => p.Target.ToLowerInvariant()).Take(40).ToArray(),
    };
    static double Fix(double v, double lo, double hi, double d) => double.IsFinite(v) ? Math.Clamp(v, lo, hi) : d;
}

/// <summary>Settings on disk. Edits are previewed live, then applied or dropped; the last applied set can be undone.</summary>
static class Store
{
    public static string Folder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Breakwater");
    static string FilePath => Path.Combine(Folder, "settings.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    static Settings? saved, undo;
    public static Settings Now { get; private set; } = new();
    public static Settings Saved => saved ?? Now;
    public static bool Staged => saved != null && !Same(saved, Now);
    public static bool CanUndo => undo != null;
    public static event Action? Changed;
    static bool Same(Settings a, Settings b) => JsonSerializer.Serialize(a) == JsonSerializer.Serialize(b);

    public static void Load()
    {
        saved = Read(FilePath) ?? Read(FilePath + ".bak") ?? new Settings();
        Now = saved; undo = null;
    }
    public static Settings? Read(string path)
    {
        try { return File.Exists(path) ? Parse(File.ReadAllText(path)) : null; }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Error("settings", e); return null; }
    }
    public static Settings? Parse(string text) => JsonSerializer.Deserialize<Settings>(text, Json)?.Clean();

    /// <summary>Shows a change without keeping it.</summary>
    public static void Preview(Func<Settings, Settings> edit) { Now = edit(Now).Clean(); Changed?.Invoke(); }
    public static void Apply() { if (!Staged) return; undo = saved; Write(Now); }
    public static void Cancel() { if (!Staged) return; Now = saved!; Changed?.Invoke(); }
    public static void Undo() { if (undo == null) return; Now = undo; undo = null; Write(Now); Changed?.Invoke(); }
    /// <summary>A direct change (a dock drag, a finish swatch). Staged edits in the settings window stay staged.</summary>
    public static void Set(Func<Settings, Settings> edit)
    {
        var before = Saved; var next = edit(before).Clean();
        if (Same(before, next)) return;
        undo = before; Now = edit(Now).Clean(); Write(next); Changed?.Invoke();
    }
    static void Write(Settings s)
    {
        saved = s;
        try
        {
            Directory.CreateDirectory(Folder);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, Json));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak"); else File.Move(tmp, FilePath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("settings", e); App.Notice("Settings could not be saved. They last until Breakwater closes."); }
    }
}
