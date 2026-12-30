using System.Text.RegularExpressions;
namespace Breakwater;

/// <summary>A widget out on the desktop: which one, on which screen, and where in its usable area.</summary>
record Float(int Id, string Screen, double X, double Y, bool Wide);
record Day(string Name, DateOnly At);
/// <summary>Apps kept together in Start. Targets are what the shell launches, the same as a pin.</summary>
record Group(string Name, Pin[] Apps)
{
    public static Group[] Clean(Group[]? g) => [.. (g ?? []).Where(x => x is { Name: not null, Apps: not null }).Select(x => new Group(x.Name.Trim() is { Length: > 0 } n ? n[..Math.Min(30, n.Length)] : "Group", [.. x.Apps.Where(p => p != null && !string.IsNullOrWhiteSpace(p.Target) && !string.IsNullOrWhiteSpace(p.Name)).DistinctBy(p => p.Target.ToLowerInvariant()).Take(24)])).Take(12)];
}

/// <summary>The six workspaces of Home and the widgets, by number: the numbers are what is kept on disk.</summary>
static class Boards
{
    public static readonly string[] Names = ["Personal", "Work", "Studio", "Gaming", "Focus", "Night"], Icons = ["sun", "stack", "pen", "game", "timer", "moon"];
    public static readonly string[] Widgets = ["Music", "Weather", "Prayer", "Agenda", "Timer", "System", "Tasks", "Notes", "Devices", "Clock", "Photos", "Audio", "Countdown", "World", "Shortcuts"];
    public static readonly string[] Glyphs = ["song", "sun", "moon", "date", "timer", "screen", "check", "note", "phones", "clock", "town", "sound", "timer", "clock", "layout"];
    public static int[] First => [1, 2, 3, 6, 7, 11, 5, 8, 4, 6, 9, 3];
    public static Dictionary<string, int> Follows() => new() { ["code"] = 1, ["devenv"] = 1, ["winword"] = 1, ["excel"] = 1, ["powerpnt"] = 1, ["windowsterminal"] = 1, ["spotify"] = 2, ["photoshop"] = 2, ["figma"] = 2, ["steam"] = 3 };
    /// <summary>Twelve known widgets, never the same one twice in a workspace. Music has its own place and is not one of them.</summary>
    public static int[] Clean(int[]? s)
    {
        var r = First; if (s is not { Length: 12 }) return r; for (int i = 0; i < 12; i++) r[i] = s[i] is -1 or (> 0 and < 15) ? s[i] : r[i]; for (int i = 0; i < 12; i += 2) if (r[i] == r[i + 1] && r[i] >= 0) r[i + 1] = -1; return r;
    }
    public static Float[] Clean(Float[]? f) => [.. (f ?? []).Where(x => x is { Id: >= 0 and < 15, Screen: not null } && double.IsFinite(x.X) && double.IsFinite(x.Y)).DistinctBy(x => x.Id).Select(x => x with { X = Math.Clamp(x.X, 0, 1), Y = Math.Clamp(x.Y, 0, 1) })];
    /// <summary>A widget chosen for a slot. The one in the other slot changes places with it.</summary>
    public static int[] Put(int[] all, int space, int slot, int widget) { var r = all.ToArray(); int a = space * 2 + slot, b = space * 2 + 1 - slot; if (r[b] == widget && widget >= 0) r[b] = r[a]; r[a] = widget; return r; }
    public static int[] Swap(int[] all, int space) { var r = all.ToArray(); (r[space * 2], r[space * 2 + 1]) = (r[space * 2 + 1], r[space * 2]); return r; }
}

/// <summary>Follows the app in front: only a mapped app counts, and only once it has stayed in front for a moment.</summary>
sealed class Follower
{
    public const double Wait = .6; int want = -1; double since;
    /// <summary>The workspace to change to now, or -1.</summary>
    public int See(string? exe, int now, bool on, Dictionary<string, int> map, double t)
    {
        if (!on || exe == null || !map.TryGetValue(exe.ToLowerInvariant(), out var to) || to == now || to is < 0 or > 5) { want = -1; return -1; } if (want != to) { want = to; since = t; return -1; } if (t - since < Wait) return -1; want = -1; return to;
    }
    public bool Waiting => want >= 0;
}

enum Outcome { Succeeded, Declined, Unavailable, Cancelled, Failed }
/// <summary>What became of something that was asked for, with the reason when it did not happen.</summary>
record Effect(Outcome Outcome, string? Why = null) { public static readonly Effect Done = new(Outcome.Succeeded); public bool Ok => Outcome == Outcome.Succeeded; }

/// <summary>One command, read but not run. Error says what is wrong with it; null for both means it is not a command at all.</summary>
record Order(string Verb, int Number = 0, string Text = "", string? Error = null);
/// <summary>A small fixed grammar. There is no way from here to a shell, a path or a power action.</summary>
static class Commands
{
    public static readonly string[] Examples = ["focus 25", "volume 35", "open Spotify", "switch to headphones", "next prayer", "Pebblewick night", "toggle Volt", "capture screen"]; public static readonly string[] Icons = ["timer", "sound", "song", "phones", "moon", "town", "bolt", "shot"];
    public static Order? Read(string line)
    {
        var s = Regex.Replace(line.Trim(), @"\s+", " "); if (s.Length is 0 or > 120) return null; var low = s.ToLowerInvariant();
        var m = Regex.Match(low, @"^(volume|timer|focus|kelantangan|fokus)(?: (-?\d{1,9})\s?(?:%|m|min|minutes|minit)?)?$");
        if (m.Success)
        {
            bool sound = m.Groups[1].Value is "volume" or "kelantangan"; if (!m.Groups[2].Success) return sound ? new("volume", Error: "Add a number from 0 to 100, such as volume 35.") : null; int n = int.Parse(m.Groups[2].Value);
            return sound ? n is >= 0 and <= 100 ? new("volume", n) : new("volume", n, Error: "Volume goes from 0 to 100.") : n is >= 1 and <= 90 ? new("focus", n) : new("focus", n, Error: "A timer runs from 1 to 90 minutes.");
        }
        var l = Regex.Match(low, @"^(?:brightness|kecerahan) (-?\d{1,9})\s?%?$"); if (l.Success) { int n = int.Parse(l.Groups[1].Value); return n is >= 0 and <= 100 ? new("light", n) : new("light", n, Error: "Brightness goes from 0 to 100."); }
        var p = Regex.Match(low, @"^(?:power|kuasa) (saver|efficiency|balanced|performance)$"); if (p.Success) return new("power", p.Groups[1].Value switch { "balanced" => 1, "performance" => 2, _ => 0 });
        if (Regex.Match(s, @"^(mute|unmute|senyapkan) (.+)$", RegexOptions.IgnoreCase) is { Success: true } q) return new("mute", q.Groups[1].Value.ToLowerInvariant() == "unmute" ? 0 : 1, q.Groups[2].Value);
        if (Regex.Match(s, @"^(?:open|launch|buka) (.+)$", RegexOptions.IgnoreCase) is { Success: true } o) return new("open", Text: o.Groups[1].Value);
        if (Regex.Match(s, @"^(?:switch to|use|tukar ke) (.+)$", RegexOptions.IgnoreCase) is { Success: true } d) return new("output", Text: d.Groups[1].Value);
        return low switch { "next prayer" or "solat seterusnya" => new("prayer"), "capture screen" or "capture" or "tangkap skrin" => new("capture"), "toggle volt" => new("volt"), "pebblewick night" or "pebblewick day" => new("town", Text: low[11..]), _ => null };
    }
    /// <summary>Installed apps a name can mean: an exact name alone, otherwise everything that starts with it or has it as a word. Paths and arguments match nothing.</summary>
    public static T[] Named<T>(IEnumerable<T> all, Func<T, string> name, string q)
    {
        q = q.Trim().ToLowerInvariant(); if (q.Length == 0) return []; var got = all.Select(a => (a, s: SearchPanel.Score(name(a), "", q))).Where(x => x.s <= 2).ToArray(); var exact = got.Where(x => x.s == 0).ToArray(); return [.. (exact.Length > 0 ? exact : got).OrderBy(x => x.s).ThenBy(x => name(x.a).Length).Select(x => x.a).Take(6)];
    }
}
