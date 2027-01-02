using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Windows.Media;
namespace Breakwater;

record Finish(string Name, string Tint, string Surface, string Rim, string Shadow, double Blur)
{
    public static readonly Finish[] All = [
        new("Keel", "#111518", "#111518e8", "#dfe4e8", "#111518", 14),
        new("Silk", "#999ba01f", "#24242ab8", "#bbbbc5", "#37373e", 1.45), new("Crystal", "#bed9ff0c", "#29313c96", "#e2f6ff", "#59829a", .5),
        new("Obsidian", "#0a0b10a6", "#13141bd9", "#5a5c69", "#07080a", 7), new("Frost", "#d9e8ff42", "#4b5566bc", "#ffffff", "#8295aa", 13),
        new("Lagoon", "#05747c61", "#102c32c9", "#73e3de", "#00545d", 3), new("Cobalt", "#1943a25c", "#192740c6", "#69bcff", "#243396", 4),
        new("Rose", "#aa567355", "#412633c9", "#ffcede", "#873855", 4), new("Ember", "#be52124f", "#412920c7", "#ffc690", "#ac3b0e", 3)];
    /// <summary>The ones that are offered first, and the one in use. The rest come with one more press.</summary>
    static readonly string[] main = ["Keel", "Crystal", "Frost"]; public static bool Wide;
    public static Finish[] Shown(string now, bool wide) => wide ? All : [.. All.Where(f => main.Contains(f.Name) || f.Name.Equals(now, StringComparison.OrdinalIgnoreCase))];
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

enum NotchMode { Notch, Island, Adaptive, Invisible }
/// <summary>What one edge of the screen does about the windows on it.</summary>
/// <summary>Hybrid: everything on the desktop, a slim handle while an app is open.</summary>
enum Edge { Float, Maximized, Keep, Auto, Hybrid }
/// <summary>Which surfaces a change of settings can reach.</summary>
[Flags] enum Touch { None = 0, Glass = 1, Size = 2, Lens = 4, Pins = 8, Player = 16, Layout = 32, Notch = 64, Other = 128, Widget = 256, All = 511 }

record Settings
{
    public const int Current = 13;
    public int Version { get; init; } = Current;
    public string Finish { get; init; } = "Keel";
    public double Size { get; init; } = 1;
    public double Magnification { get; init; } = .69;
    public double Gap { get; init; } = 12;
    public double Corner { get; init; } = .3333;
    public double Tint { get; init; } = 1;
    public double Clarity { get; init; } = 1;
    public bool Contour { get; init; } = true;
    public bool Genie { get; init; } = true;
    public bool Bounce { get; init; } = true;
    public bool Indicators { get; init; } = true;
    /// <summary>The dock opens a little under the app in front.</summary>
    public bool Cut { get; init; } = true;
    public bool AlbumColour { get; init; } = true;
    public bool Waves { get; init; } = true;
    /// <summary>The player on the dock instead of in the notch. There is only ever one.</summary>
    public bool MiniPlayer { get; init; }
    public NotchMode NotchMode { get; init; } = NotchMode.Notch;
    /// <summary>The version 11 Home. Off brings back the version 10 notch; the taskbar is another matter.</summary>
    public bool NotchHome { get; init; } = true;
    public int NotchSpace { get; init; }
    public int PairPercent { get; init; } = 50;
    public bool? PairOnHome { get; init; }
    // Keep a configured prayer zone or a customized Personal layout visible after the upgrade.
    [JsonIgnore] public bool ShowPair => PairOnHome ?? (Zone == null && NotchSlots is [1, 2, ..] && !WidgetsOut.Any(w => w.Id == 2) && !WidgetsDocked.Contains(2));
    /// <summary>Two widgets for each of the six workspaces; -1 is an empty slot.</summary>
    public int[] NotchSlots { get; init; } = Boards.First;
    /// <summary>The workspace follows the app in front, by the program names in NotchFollows.</summary>
    public bool NotchFollow { get; init; }
    public Dictionary<string, int> NotchFollows { get; init; } = Boards.Follows();
    public int NotchLook { get; init; } = 2;
    /// <summary>Dusk, Day, Rain or Night: the light on Breakwater's own surfaces.</summary>
    public int NotchSky { get; init; }
    public Float[] WidgetsOut { get; init; } = [];
    /// <summary>The widgets that stand on the dock. Each one is in one place only.</summary>
    public int[] WidgetsDocked { get; init; } = [];
    /// <summary>One widget put somewhere: on the desktop, on the dock, or else back into the notch. Music stands on the dock as the player.</summary>
    public Settings Put(int id, Float? desk = null, bool dock = false) => this with { WidgetsOut = [.. WidgetsOut.Where(w => w.Id != id), .. desk is { } f ? [f] : Array.Empty<Float>()], WidgetsDocked = Compact.Order.Where(i => i == id ? dock : WidgetsDocked.Contains(i)).ToArray(), MiniPlayer = MiniPlayer || dock && id == 0 };
    public int WidgetGlass { get; init; } = 1;
    public double WidgetBlur { get; init; } = 22;
    public double WidgetTint { get; init; } = 42;
    public double WidgetRound { get; init; } = 25;
    public string? WidgetPhoto { get; init; }
    public Day? WidgetDay { get; init; }
    public string[] WidgetClocks { get; init; } = ["Europe/London", "Asia/Tokyo", "Asia/Kuala_Lumpur"];
    public Group[] Groups { get; init; } = [];
    /// <summary>Program names that start Game mode by themselves. Empty: only by hand.</summary>
    public string[] GameApps { get; init; } = [];
    /// <summary>Minutes without input before Standby; 0 is never.</summary>
    public int StandbyAfter { get; init; }
    public string Language { get; init; } = "auto";
    /// <summary>Whatever another version wrote and this one does not know. It is written back untouched.</summary>
    [JsonExtensionData] public Dictionary<string, JsonElement>? Rest { get; init; }
    public bool NotchHover { get; init; } = true;
    /// <summary>The row of pages at the top of the open notch.</summary>
    public bool NotchRow { get; init; } = true;
    /// <summary>Caps Lock and the language of the keyboard show for a moment.</summary>
    public bool NotchKeys { get; init; } = true;
    /// <summary>The next prayer or planner entry stands in the top bar when it is near.</summary>
    public bool NextUp { get; init; } = true;
    /// <summary>Looks up what Spotify plays at LRCLIB, so it is off until it is asked for.</summary>
    public bool NotchLyrics { get; init; }
    /// <summary>What resting on the notch opens while a song with lyrics plays: the lyrics, or Home.</summary>
    public bool LyricsOnHover { get; init; } = true;
    /// <summary>Seconds the lyrics are shown earlier, or later when negative.</summary>
    public double NotchLyricsShift { get; init; }
    public string[] NotchPages { get; init; } = Pages.First;
    public string[] NotchWidgets { get; init; } = ["weather", "prayer"];
    /// <summary>Volume, brightness, power and plugged-in things show for a moment.</summary>
    public bool NotchLevels { get; init; } = true;
    public bool DeviceCards { get; init; } = true;
    public bool PauseOnMic { get; init; }
    /// <summary>Headphones that leave while in use pause what plays.</summary>
    public bool PauseOnLeave { get; init; } = true;
    // The five interactions of version 11.1, each with a switch of its own.
    public bool Cutouts { get; init; } = true;
    public bool Playhead { get; init; } = true;
    public bool Replay { get; init; } = true;
    public bool TimeDial { get; init; } = true;
    public bool DropActions { get; init; } = true;
    public int FocusMinutes { get; init; } = 25;
    /// <summary>Both are places the user picked. Without them nothing is asked for.</summary>
    public Place? City { get; init; }
    public string? Zone { get; init; }
    public bool PrayerRemind { get; init; }
    public bool? Fahrenheit { get; init; }
    public bool RatesOn { get; init; }
    /// <summary>The bar: Keep holds its strip, Maximized and Auto let it slide away.</summary>
    public Edge RailEdge { get; init; } = Edge.Hybrid;
    public Edge DockEdge { get; init; } = Edge.Hybrid;
    /// <summary>With the adaptive edges, the top bar and the notch stay away on the empty desktop too, until the pointer comes.</summary>
    public bool TopRests { get; init; } = true;
    /// <summary>With the adaptive edges, the dock stays whole until a window reaches the place where it stands.</summary>
    public bool DockStays { get; init; } = true;
    /// <summary>What the dock goes back to when hiding is switched off again.</summary>
    public Edge DockRest { get; init; } = Edge.Float;
    /// <summary>Read from version 8 files, then never written again.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? AutoHide { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? ReserveSpace { get; init; }
    /// <summary>One of the wallpapers that come with Breakwater, or "" for the one chosen in Windows.</summary>
    public string Wallpaper { get; init; } = "";
    public bool WallMoves { get; init; } = true;
    public bool HideTaskbar { get; init; } = true;
    public bool ReduceMotion { get; init; }
    public bool BatterySaver { get; init; } = true;
    public bool Shortcuts { get; init; }
    public bool ClipReplay { get; init; } = true;
    public bool AllMonitors { get; init; }
    public bool SeenHints { get; init; }
    public Pin[]? Pins { get; init; }
    public Dictionary<string, ModelMatch> Models { get; init; } = [];

    /// <summary>The dock and the top bar go into the hybrid together, and leave it together.</summary>
    public Settings Docked(Edge to) => this with { DockEdge = to, RailEdge = to == Edge.Hybrid ? to : RailEdge == Edge.Hybrid ? Edge.Keep : RailEdge };
    public bool Hides => DockEdge == Edge.Auto;
    public Settings Hiding(bool on) => on == Hides ? this : on ? this with { DockEdge = Edge.Auto, DockRest = DockEdge } : this with { DockEdge = DockRest };
    /// <summary>Version 8 had one switch for both edges and one for hiding both.</summary>
    Settings Moved()
    {
        if (AutoHide == null && ReserveSpace == null) return this; bool keep = ReserveSpace ?? true, hide = AutoHide ?? false; var rest = keep ? Edge.Keep : Edge.Maximized;
        return this with { RailEdge = hide ? Edge.Auto : rest, DockEdge = hide ? Edge.Auto : rest, DockRest = rest, AutoHide = null, ReserveSpace = null, MiniPlayer = false };      // the player moved into the notch
    }
    static readonly System.Reflection.PropertyInfo[] props = [.. typeof(Settings).GetProperties().Where(p => p.CanWrite)];
    static bool Alike(object? a, object? b) => Equals(a, b) || (a is Array or System.Collections.IDictionary) && JsonSerializer.Serialize(a) == JsonSerializer.Serialize(b);
    public static bool Same(Settings a, Settings b) => ReferenceEquals(a, b) || props.All(p => Alike(p.GetValue(a), p.GetValue(b)));
    public static Touch Diff(Settings a, Settings b)
    {
        var t = Touch.None; if (ReferenceEquals(a, b)) return t;
        foreach (var p in props) if (!Alike(p.GetValue(a), p.GetValue(b))) t |= p.Name switch
        {
            nameof(Finish) or nameof(Tint) or nameof(Clarity) => Touch.Glass, nameof(Size) or nameof(Gap) or nameof(Corner) => Touch.Size,
            nameof(Magnification) or nameof(Contour) or nameof(Indicators) or nameof(Cut) or nameof(Waves) or nameof(AlbumColour) => Touch.Lens, nameof(Pins) => Touch.Pins, nameof(MiniPlayer) => Touch.Player,
            nameof(PairOnHome) => Touch.Notch,
            nameof(RailEdge) or nameof(DockEdge) or nameof(TopRests) or nameof(DockStays) or nameof(HideTaskbar) or nameof(AllMonitors) => Touch.Layout, _ => p.Name.StartsWith("Notch") ? Touch.Notch : p.Name.StartsWith("Widget") ? Touch.Widget : Touch.Other
        };
        return t;
    }
    /// <summary>How many settings differ.</summary>
    public static int Count(Settings a, Settings b) => props.Count(p => !Alike(p.GetValue(a), p.GetValue(b)));
    /// <summary>A change from elsewhere while a draft is open: it lands on what the draft has not touched.</summary>
    public static Settings Merge(Settings was, Settings next, Settings draft)
    {
        var r = next with { }; foreach (var p in props) if (!Alike(p.GetValue(was), p.GetValue(draft))) p.SetValue(r, p.GetValue(draft)); return r;
    }

    /// <summary>Anything read from disk is brought into range, whatever wrote it.</summary>
    public Settings Clean() => Moved().Relit().Squared().Ranged();
    /// <summary>Version 13 has a new gap and corner. Whoever still had the old ones gets them; a value of one's own stays.</summary>
    Settings Squared() => Version is > 0 and < 13 ? this with { Gap = Gap == 10 ? 12 : Gap, Corner = Corner == .28 ? .3333 : Corner } : this;
    /// <summary>Silk was what everyone began with. Whoever still had it gets the glass of version 12, once; it stays in the list.</summary>
    Settings Relit() => Version is > 0 and < 12 && Finish == "Silk" ? this with { Finish = "Keel" } : this;
    static Edge Known(Edge e, Edge d) => Enum.IsDefined(e) ? e : d;
    Settings Ranged() => this with
    {
        Version = Current, NotchMode = Enum.IsDefined(NotchMode) ? NotchMode : NotchMode.Notch, NotchPages = Pages.Known(NotchPages), NotchWidgets = Pages.Pair(NotchWidgets), FocusMinutes = Math.Clamp(FocusMinutes, 1, 180), PairPercent = AppPair.Clean(PairPercent), NotchSpace = Math.Clamp(NotchSpace, 0, 5), NotchSlots = Boards.Clean(NotchSlots), NotchLook = Math.Clamp(NotchLook, 0, 4), NotchLyricsShift = Fix(NotchLyricsShift, -1.5, 1.5, 0), NotchSky = Math.Clamp(NotchSky, 0, 3), NotchFollows = NotchFollows ?? Boards.Follows(),
        WidgetsOut = Boards.Clean(WidgetsOut), WidgetsDocked = [.. Compact.Order.Where(i => WidgetsDocked?.Contains(i) == true && WidgetsOut?.Any(w => w?.Id == i) != true)], WidgetGlass = Math.Clamp(WidgetGlass, 0, 2), WidgetBlur = Fix(WidgetBlur, 0, 40, 22), WidgetTint = Fix(WidgetTint, 10, 95, 42), WidgetRound = Fix(WidgetRound, 15, 34, 25), WidgetClocks = [.. (WidgetClocks ?? []).Where(z => z != null && TimeZoneInfo.TryFindSystemTimeZoneById(z, out _)).Take(4)], Groups = Group.Clean(Groups), GameApps = [.. (GameApps ?? []).Where(g => !string.IsNullOrWhiteSpace(g)).Take(40)], Wallpaper = Wallpaper ?? "", StandbyAfter = Math.Clamp(StandbyAfter, 0, 240), Language = Language is "en" or "ms" ? Language : "auto",
        City = City is { Name: not null, Lat: >= -90 and <= 90, Lon: >= -180 and <= 180 } ? City : null, RailEdge = Known(RailEdge, Edge.Keep) is Edge.Float ? Edge.Keep : Known(RailEdge, Edge.Keep), DockEdge = Known(DockEdge, Edge.Float), DockRest = Known(DockRest, Edge.Float) is Edge.Auto ? Edge.Float : Known(DockRest, Edge.Float), Finish = Breakwater.Finish.Named(Finish).Name,
        Size = Fix(Size, .64, 1.36, 1), Magnification = Fix(Magnification, 0, 1, .69), Gap = Fix(Gap, 0, 24, 12), Corner = Fix(Corner, .1, .5, .3333),
        Tint = Fix(Tint, 0, 2, 1), Clarity = Fix(Clarity, 0, 1.6, 1), Models = Models ?? [],
        Pins = Pins?.Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(p.Target)).DistinctBy(p => p.Target.ToLowerInvariant()).Take(40).ToArray(),
    };
    static double Fix(double v, double lo, double hi, double d) => double.IsFinite(v) ? Math.Clamp(v, lo, hi) : d;
}

/// <summary>
/// Settings on disk. Edits are previewed live, then applied or dropped; the last applied set can be undone.
/// Changed tells surfaces what to redraw, at most once a frame. Committed is for what Windows itself lays out, and comes only when something was kept.
/// </summary>
static class Store
{
    public static readonly string Usual = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Breakwater"); public static string Folder { get; set; } = Usual;
    static string FilePath => Path.Combine(Folder, "settings.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    static Settings? saved, undo; static Settings told = new();
    public static Settings Now { get; private set; } = new();
    public static Settings Saved => saved ?? Now;
    public static bool Staged => saved != null && !Settings.Same(saved, Now);
    public static bool CanUndo => undo != null;
    /// <summary>No settings were found: this is someone's first run.</summary>
    public static bool Fresh { get; private set; }
    public static event Action? Changed, Committed;
    /// <summary>What the change being announced can reach.</summary>
    public static Touch Touched { get; private set; }

    public static void Load()
    {
        saved = Read(FilePath) ?? Read(FilePath + ".bak"); Fresh = saved == null; saved ??= new Settings();
        Now = told = saved; undo = null;
    }
    public static Settings? Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return null; var text = File.ReadAllText(path); var s = Parse(text);
            int from = (JsonNode.Parse(text) as JsonObject)?["Version"]?.GetValue<int>() ?? 0; if (s != null && from is > 0 and < Settings.Current && !File.Exists(FilePath + ".v" + from)) File.Copy(path, FilePath + ".v" + from);     // the way back to an older Breakwater
            return s;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException) { Log.Error("settings", e); if (e is JsonException or InvalidOperationException) Spare(path); return null; }
    }
    /// <summary>Something could not be read at this start, and was put aside.</summary>
    public static bool Damaged { get; private set; }
    /// <summary>Keeps an unreadable file, before the next save writes over it.</summary>
    public static void Spare(string path) { Damaged = true; try { File.Copy(path, path + ".damaged", true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("spare", e); } }
    public static Settings? Parse(string text) => JsonSerializer.Deserialize<Settings>(text, Json)?.Clean();

    /// <summary>Shows a change without keeping it. The newest values are drawn on the next frame, however many came in between.</summary>
    public static void Preview(Func<Settings, Settings> edit)
    {
        var next = edit(Now).Clean(); if (Settings.Same(next, Now)) return; Now = next; Tally.Hit("preview"); Frame.Run(Later);
    }
    static bool Later(double dt, double now) { Tell(); return false; }
    /// <summary>Announces whatever has not been announced. It always speaks of the values as they are now, so a late frame cannot bring old ones back.</summary>
    public static void Tell() { Touched = Settings.Diff(told, Now); if (Touched == Touch.None) return; told = Now; Changed?.Invoke(); }
    /// <summary>False when the disk refused: the draft stays a draft and can be applied again.</summary>
    public static bool Apply() { if (!Staged) return true; var was = saved; if (!Write(Now)) { App.Fail("Settings could not be saved. Press Apply to try again."); return false; } undo = was; saved = Now; Tell(); Committed?.Invoke(); return true; }
    public static void Cancel() { if (!Staged) return; Now = saved!; Tell(); }
    public static void Undo() { if (undo == null) return; Now = saved = undo; undo = null; Keep(); }
    /// <summary>A direct change (a dock drag, a finish swatch). What is staged in the settings window stays staged.</summary>
    public static void Set(Func<Settings, Settings> edit)
    {
        var before = Saved; var next = edit(before).Clean(); if (Settings.Same(before, next)) return;
        undo = before; Now = Staged ? Settings.Merge(before, next, Now) : next; saved = next; Keep();
    }
    /// <summary>A change nobody pressed a key for, such as the workspace following an app. It is not a step to undo, and reaches the disk only with the next real one.</summary>
    public static void Drift(Func<Settings, Settings> edit)
    {
        var before = Saved; var next = edit(before).Clean(); if (Settings.Same(before, next)) return;
        if (undo != null) undo = edit(undo).Clean(); Now = Staged ? Settings.Merge(before, next, Now) : next; saved = next; Tell();
    }
    static void Keep() { if (!Write(saved!)) App.Fail("Settings could not be saved. They last until Breakwater closes."); Tell(); Committed?.Invoke(); }
    static bool Write(Settings s)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, Json));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak"); else File.Move(tmp, FilePath); return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("settings", e); return false; }
    }
}
