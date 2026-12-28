using System.Globalization;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Breakwater;

record Todo(string Id, string Text, bool Done = false, DateTimeOffset? Due = null, bool Told = false);
record DeskData { public string Note { get; init; } = ""; public Todo[] Tasks { get; init; } = []; public string[] Pinned { get; init; } = []; public Running? Timer { get; init; } }
/// <summary>A timer as it is kept on disk: when it ends by the wall clock, or how much was left when it was paused.</summary>
record Running(DateTimeOffset Ends, long Left, long Length, bool Paused, int Kind = 0);

/// <summary>The note, the tasks and the pinned clips, in one file of this user's. A save that fails keeps what was typed.</summary>
static class Desk
{
    static string FilePath => Path.Combine(Store.Folder, "desk.json"); static DeskData? now;
    public static DeskData Now => now ??= Load(); public static event Action? Changed;
    static DeskData Load() { foreach (var p in new[] { FilePath, FilePath + ".bak" }) try { if (File.Exists(p) && JsonSerializer.Deserialize<DeskData>(File.ReadAllText(p)) is { } d) return d with { Note = d.Note ?? "", Tasks = [.. (d.Tasks ?? []).Where(t => t is { Id: not null, Text: not null })], Pinned = d.Pinned ?? [], Timer = d.Timer }; } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Error("desk", e); if (e is JsonException) Store.Spare(p); } return new(); }
    public static void Reload() => now = null;
    public static bool Set(Func<DeskData, DeskData> f)
    {
        var next = f(Now);
        try { Directory.CreateDirectory(Store.Folder); var tmp = FilePath + ".tmp"; File.WriteAllText(tmp, JsonSerializer.Serialize(next)); if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak"); else File.Move(tmp, FilePath); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("desk", e); return false; }
        now = next; Changed?.Invoke(); return true;
    }
    /// <summary>"Call home 14:30" is due at 14:30, today or, once that has passed, tomorrow.</summary>
    public static Todo Read(string line, DateTimeOffset at)
    {
        line = line.Trim(); if (line.Length > 200) line = line[..200]; var id = Guid.NewGuid().ToString("N")[..8]; var m = Regex.Match(line, @"^(.+?)\s+(?:at\s+)?(\d{1,2})[:.](\d{2})\s*(am|pm)?$", RegexOptions.IgnoreCase);
        if (!m.Success) return new(id, line); int h = int.Parse(m.Groups[2].Value), min = int.Parse(m.Groups[3].Value); var half = m.Groups[4].Value.ToLowerInvariant(); if (half != "" && (h is 0 or > 12)) return new(id, line); if (half == "pm" && h < 12) h += 12; if (half == "am" && h == 12) h = 0; if (h > 23 || min > 59) return new(id, line);
        var day = at.Date.AddHours(h).AddMinutes(min); if (day <= at.DateTime) day = day.AddDays(1); return new(id, m.Groups[1].Value, Due: Local(day));
    }
    /// <summary>A wall-clock time as a moment. The hour a clock change skips moves on to the next real one.</summary>
    static DateTimeOffset Local(DateTime d) { d = DateTime.SpecifyKind(d, DateTimeKind.Unspecified); while (TimeZoneInfo.Local.IsInvalidTime(d)) d = d.AddMinutes(30); return new(d, TimeZoneInfo.Local.GetUtcOffset(d)); }
    /// <summary>Marks what is due, so that each is told once, however long the PC slept.</summary>
    public static (Todo[] due, Todo[] tasks) Due(Todo[] tasks, DateTimeOffset now) { var due = tasks.Where(t => !t.Done && !t.Told && t.Due <= now).ToArray(); return (due, due.Length == 0 ? tasks : [.. tasks.Select(t => due.Contains(t) ? t with { Told = true } : t)]); }
    static DispatcherTimer? clock; static string prayed = ""; static readonly HashSet<string> soon = [];
    /// <summary>Calendar events that begin within five minutes, each once.</summary>
    public static Entry[] Soon(IEnumerable<Entry> all, DateTimeOffset now, HashSet<string> told) => [.. all.Where(e => e.From > 0 && !e.AllDay && e.Start > now && e.Start - now <= TimeSpan.FromMinutes(5) && told.Add(e.Id + e.Start.UtcTicks))];
    /// <summary>Five minutes before a prayer. It looks the times up itself, as nothing else may have shown them yet.</summary>
    public static void Pray(DateTimeOffset now)
    {
        if (!Store.Saved.PrayerRemind) return; Prayer.Look(); if (Prayer.Next(now) is not { } p || p.At - now >= TimeSpan.FromMinutes(5) || prayed == p.Name + p.At) return;
        prayed = p.Name + p.At; Activity.Say("prayer", p.Name + " " + p.At.ToString("t"), "In five minutes", "moon");
    }
    public static void Start()
    {
        clock = new(TimeSpan.FromSeconds(15), DispatcherPriority.Background, (_, _) =>
        {
            var (due, tasks) = Due(Now.Tasks, DateTimeOffset.Now); if (due.Length > 0 && Set(d => d with { Tasks = tasks })) foreach (var t in due) Activity.Say("today", Scenes.Private ? "A reminder is due" : t.Text, t.Due < DateTimeOffset.Now.AddMinutes(-10) ? "Was due " + t.Due.Value.ToLocalTime().ToString("t") : "Reminder", "date");
            Pray(DateTimeOffset.Now);
            foreach (var e in Soon(Planner.On(DateTime.Today), DateTimeOffset.Now, soon)) Activity.Say("planner", Scenes.Private ? "An event begins soon" : e.Title, e.When, "date"); Share.Now?.Tick();
        }, App.Ui); clock.Start();
    }
}

/// <summary>Things copied on purpose. Nothing is read in the background, and what is not pinned ends with the session.</summary>
static class Clips
{
    public record Clip(string? Text, BitmapSource? Image, bool Pinned = false); public const int Most = 20;
    static readonly List<Clip> here = []; public static event Action? Changed;
    public static Clip[] All => [.. Desk.Now.Pinned.Select(p => new Clip(p, null, true)), .. here];
    /// <summary>What an app marked as not for keeping is left alone. Returns why nothing was added.</summary>
    public static string? Take()
    {
        try
        {
            var d = Clipboard.GetDataObject(); if (d == null) return "The clipboard is empty."; var f = d.GetFormats(false); if (f.Contains("ExcludeClipboardContentFromMonitorProcessing") || f.Contains("CanIncludeInClipboardHistory") && d.GetData("CanIncludeInClipboardHistory") is MemoryStream { Length: >= 4 } m && BitConverter.ToInt32(m.ToArray()) == 0) return "The app that copied this asked for it not to be kept.";
            if (Clipboard.ContainsText()) return Add(Clipboard.GetText()); if (Clipboard.ContainsImage() && Clipboard.GetImage() is { } i) { i.Freeze(); return Put(new(null, i)); } return "Only text, links and pictures can be kept.";
        }
        catch (Exception e) when (e is COMException or ExternalException) { return "Another app is using the clipboard. Try again."; }
    }
    public static string? Add(string s) => s.Trim() == "" ? "There is no text to keep." : s.Length > 20000 ? "That is too long to keep." : Put(new(s, null));
    static string? Put(Clip c) { if (c.Text != null) here.RemoveAll(x => x.Text == c.Text); here.Insert(0, c); if (here.Count > Most) here.RemoveAt(Most); Changed?.Invoke(); return null; }
    public static void Pin(Clip c) { if (c.Text == null) return; if (Desk.Set(d => d with { Pinned = c.Pinned ? [.. d.Pinned.Where(p => p != c.Text)] : [c.Text, .. d.Pinned.Where(p => p != c.Text)] })) { if (c.Pinned) here.Insert(0, c with { Pinned = false }); else here.RemoveAll(x => x.Text == c.Text); } Changed?.Invoke(); }
    public static void Remove(Clip c) { if (c.Pinned) Desk.Set(d => d with { Pinned = [.. d.Pinned.Where(p => p != c.Text)] }); else here.Remove(c); Changed?.Invoke(); }
    public static void Clear() { here.Clear(); Changed?.Invoke(); }
    public static bool Copy(string s) { try { Clipboard.SetText(s); return true; } catch (Exception e) when (e is COMException or ExternalException) { return false; } }
    public static bool Copy(Clip c) { if (c.Text != null) return Copy(c.Text); try { Clipboard.SetImage(c.Image!); return true; } catch (Exception e) when (e is COMException or ExternalException) { return false; } }
}

/// <summary>The only places Breakwater ever asks on the internet, each switched on by choosing a city, a zone or a currency. Nothing else is sent.</summary>
static class Online
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 2_000_000 };
    public static async Task<JsonNode?> Get(string url, HttpContent? post = null) { try { if (post == null) return JsonNode.Parse(await http.GetStringAsync(url)); using var r = await http.PostAsync(url, post); return JsonNode.Parse(await r.EnsureSuccessStatusCode().Content.ReadAsStringAsync()); } catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { return null; } }
    public static string Num(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
}
record Place(string Name, double Lat, double Lon);

static class Weather
{
    public record Hour(DateTime At, double Degrees, int Code); public record Report(double Degrees, string Sky, bool Day, DateTime At, double? High = null, double? Low = null, Hour[]? Hours = null); public const string Source = "Open-Meteo";
    public static Report? Now { get; private set; } public static bool Failed { get; private set; } public static event Action? Changed; static DateTime asked; static Place? of; static bool busy;
    public static bool Metric => Store.Saved.Fahrenheit is { } f ? !f : new RegionInfo(CultureInfo.CurrentCulture.Name is "" ? "en-GB" : CultureInfo.CurrentCulture.Name).IsMetric;
    public static bool Stale => Now is { } r && DateTime.Now - r.At > TimeSpan.FromHours(3);
    public static async Task<Place[]> Find(string city) => city.Trim().Length < 2 || await Online.Get("https://geocoding-api.open-meteo.com/v1/search?count=5&name=" + Uri.EscapeDataString(city.Trim())) is not { } n || n["results"] is not JsonArray a ? [] : [.. a.OfType<JsonObject>().Select(o => new Place(string.Join(", ", new[] { (string?)o["name"], (string?)o["admin1"], (string?)o["country"] }.Where(s => !string.IsNullOrEmpty(s)).Distinct()), (double)o["latitude"]!, (double)o["longitude"]!))];
    /// <summary>Asks at most every half hour, and only while something shows the weather.</summary>
    public static async void Look(bool force = false)
    {
        if (Store.Saved.City is not { } c) { Now = null; of = null; return; } if (of != c) { Now = null; of = c; force = true; } if (busy || !force && DateTime.Now - asked < TimeSpan.FromMinutes(30)) return; busy = true; asked = DateTime.Now;
        var n = await Online.Get($"https://api.open-meteo.com/v1/forecast?latitude={Online.Num(c.Lat)}&longitude={Online.Num(c.Lon)}&current=temperature_2m,weather_code,is_day&hourly=temperature_2m,weather_code&daily=temperature_2m_max,temperature_2m_min&forecast_days=2&timezone=auto"); busy = false; if (Store.Saved.City != c) { Look(); return; }
        if (n?["current"] is JsonObject o && o["temperature_2m"] is { } t && o["weather_code"] is { } w) { Now = new((double)t, Sky((int)w), (int?)o["is_day"] != 0, DateTime.Now, (double?)n["daily"]?["temperature_2m_max"]?[0], (double?)n["daily"]?["temperature_2m_min"]?[0], Next(n["hourly"], (string?)o["time"])); Failed = false; } else { Failed = true; asked = DateTime.Now.AddMinutes(-25); } Changed?.Invoke();
    }
    /// <summary>This hour and the next ones, by the clock of the place itself.</summary>
    public static Hour[] Next(JsonNode? h, string? now)
    {
        if (h?["time"] is not JsonArray at || h["temperature_2m"] is not JsonArray t || h["weather_code"] is not JsonArray w || !DateTime.TryParse(now, CultureInfo.InvariantCulture, out var from)) return []; var all = new List<Hour>();
        for (int i = 0; i < at.Count && i < t.Count && i < w.Count && all.Count < 7; i++) if (DateTime.TryParse((string?)at[i], CultureInfo.InvariantCulture, out var d) && d > from.AddHours(-1) && t[i] is { } deg && w[i] is { } code) all.Add(new(d, (double)deg, (int)code)); return [.. all];
    }
    public static string Degrees(double c) => $"{(Metric ? c : c * 9 / 5 + 32):0}°";
    public static string Sky(int code) => code switch { 0 => "Clear", 1 or 2 => "Partly cloudy", 3 => "Cloudy", 45 or 48 => "Fog", >= 51 and <= 57 => "Drizzle", 61 or 80 => "Light rain", 63 or 81 => "Rain", 65 or 82 => "Heavy rain", 66 or 67 => "Freezing rain", >= 71 and <= 77 or 85 or 86 => "Snow", >= 95 and <= 99 => "Thunderstorm", _ => "Unknown" };
}

/// <summary>Malaysian prayer times from JAKIM's e-Solat, for a zone the user picked. A year at a time, kept on this PC, and the next one from its last week on. A day that is not in it has no times, and no guess is made.</summary>
static class Prayer
{
    public record Time(string Name, DateTimeOffset At); public const string Source = "JAKIM e-Solat"; public static readonly string[] Names = ["Subuh", "Syuruk", "Zohor", "Asar", "Maghrib", "Isyak"]; static readonly string[] keys = ["fajr", "syuruk", "dhuhr", "asr", "maghrib", "isha"];
    static readonly string[] months = ["Jan", "Feb", "Mac", "Apr", "Mei", "Jun", "Jul", "Ogo", "Sep", "Okt", "Nov", "Dis"]; static readonly string[] english = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    static readonly TimeSpan malaysia = TimeSpan.FromHours(8); static Dictionary<DateOnly, TimeOnly[]> days = []; static string? zone; static bool busy; static DateTime asked; public static event Action? Changed; public static DateTime? Updated { get; private set; }
    static (string Code, string Name)[]? zones; public static (string Code, string Name)[] Zones => zones ??= [.. new StreamReader(Application.GetResourceStream(new("pack://application:,,,/Breakwater;component/assets/zones.txt")).Stream).ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('\t')).Select(p => (p[0], p[1].Trim()))];
    static string FileOf(string z) => Path.Combine(Store.Folder, $"prayer-{z}.json");
    public static Dictionary<DateOnly, TimeOnly[]> Parse(JsonNode? n)
    {
        var all = new Dictionary<DateOnly, TimeOnly[]>(); if (n?["prayerTime"] is not JsonArray a) return all;
        foreach (var o in a.OfType<JsonObject>())
        {
            var d = ((string?)o["date"] ?? "").Split('-'); if (d.Length != 3 || d[1].Length < 3) continue; int m = Array.FindIndex(months, x => d[1].StartsWith(x, StringComparison.OrdinalIgnoreCase)); if (m < 0) m = Array.FindIndex(english, x => d[1].StartsWith(x, StringComparison.OrdinalIgnoreCase));
            var t = new TimeOnly[6]; bool ok = m >= 0 && int.TryParse(d[0], out _) && int.TryParse(d[2], out _); for (int i = 0; ok && i < 6; i++) ok = TimeOnly.TryParse((string?)o[keys[i]], CultureInfo.InvariantCulture, out t[i]); for (int i = 1; ok && i < 6; i++) ok = t[i] > t[i - 1];
            if (ok && int.Parse(d[0]) is var day and >= 1 && int.Parse(d[2]) is var y and > 2000 and < 2200 && day <= DateTime.DaysInMonth(y, m + 1)) all[new(y, m + 1, day)] = t;
        }
        return all;
    }
    public static async void Look()
    {
        var z = Store.Saved.Zone; if (z == null || Zones.All(x => x.Code != z)) { if (days.Count > 0) { days = []; Changed?.Invoke(); } zone = null; return; }
        if (zone != z) { zone = z; days = []; asked = default; try { if (File.Exists(FileOf(z))) { days = Parse(JsonNode.Parse(File.ReadAllText(FileOf(z)))); Updated = File.GetLastWriteTime(FileOf(z)); } } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Error("prayer", e); } Changed?.Invoke(); }
        var today = Today(DateTimeOffset.Now); bool more = days.ContainsKey(today); if (more && !Ends(today, days) || busy || DateTime.Now - asked < TimeSpan.FromMinutes(20)) return; busy = true; asked = DateTime.Now; int y = today.Year + 1; var n = await Online.Get($"https://www.e-solat.gov.my/index.php?r=esolatApi/TakwimSolat&period={(more ? "duration" : "year")}&zone={z}", more ? new FormUrlEncodedContent([new("datestart", $"{y}-01-01"), new("dateend", $"{y}-12-31")]) : null); busy = false;
        var got = Parse(n); if (got.Count > 0 && Store.Saved.Zone == z && ((string?)n!["zone"] ?? z) == z) { try { if (more) got = Parse(n = Join(JsonNode.Parse(File.ReadAllText(FileOf(z))), n!, today.Year)); days = got; Updated = DateTime.Now; Directory.CreateDirectory(Store.Folder); File.WriteAllText(FileOf(z), n!.ToJsonString()); } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Error("prayer", e); } } Changed?.Invoke();
    }
    /// <summary>The year is nearly over and the next one is not here yet. After the last Isyak the next prayer is in January.</summary>
    public static bool Ends(DateOnly today, Dictionary<DateOnly, TimeOnly[]> have) => today is { Month: 12, Day: > 24 } && !have.ContainsKey(new(today.Year + 1, 1, 1));
    /// <summary>This year's days with the next year's after them. Older ones go.</summary>
    public static JsonNode Join(JsonNode? old, JsonNode next, int year) { var all = new JsonArray(); foreach (var o in (old?["prayerTime"] as JsonArray ?? []).Where(o => ((string?)o?["date"])?.EndsWith($"-{year}") == true).Concat(next["prayerTime"]!.AsArray())) all.Add(o?.DeepClone()); var n = next.DeepClone(); n["prayerTime"] = all; return n; }
    static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(now.ToOffset(malaysia).DateTime);
    public static Time[]? On(DateTimeOffset now, Dictionary<DateOnly, TimeOnly[]>? from = null) { var d = Today(now); return (from ?? days).TryGetValue(d, out var t) ? [.. t.Select((x, i) => new Time(Names[i], new DateTimeOffset(d.ToDateTime(x), malaysia)))] : null; }
    /// <summary>The next prayer. Sunrise is shown but is not one.</summary>
    public static Time? Next(DateTimeOffset now, Dictionary<DateOnly, TimeOnly[]>? from = null) => On(now, from)?.FirstOrDefault(t => t.Name != "Syuruk" && t.At > now) ?? On(now.AddDays(1), from)?[0];
}

static class Rates
{
    public const string Source = "European Central Bank, via Frankfurter"; public static readonly string[] Codes = ["AUD", "BRL", "CAD", "CHF", "CNY", "CZK", "DKK", "EUR", "GBP", "HKD", "HUF", "IDR", "ILS", "INR", "ISK", "JPY", "KRW", "MXN", "MYR", "NOK", "NZD", "PHP", "PLN", "RON", "SEK", "SGD", "THB", "TRY", "USD", "ZAR"];
    public record Rate(string From, string To, double Value, DateOnly Day);
    public static async Task<Rate?> Ask(string from, string to) => Codes.Contains(from) && Codes.Contains(to) && from != to && await Online.Get($"https://api.frankfurter.dev/v1/latest?base={from}&symbols={to}") is { } n && n["rates"]?[to] is { } r && DateOnly.TryParse((string?)n["date"], CultureInfo.InvariantCulture, out var d) ? new(from, to, (double)r, d) : null;
    public static bool Stale(Rate r, DateOnly today) => today.DayNumber - r.Day.DayNumber > 5;       // a long weekend is normal
}

/// <summary>Numbers, + - * / ^ %, brackets and a sign. Nothing here can run anything.</summary>
static class Calc
{
    public static (double? value, string? error) Work(string s)
    {
        if (s.Length > 200) return (null, "That is too long."); int i = 0, deep = 0; s = s.Replace('×', '*').Replace('÷', '/').Replace('−', '-').Replace(",", "");
        void Skip() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; } bool Take(char c) { Skip(); if (i < s.Length && s[i] == c) { i++; return true; } return false; }
        double Sum() { double v = Product(); while (true) if (Take('+')) v += Product(); else if (Take('-')) v -= Product(); else return v; }
        double Product() { double v = Sign(); while (true) if (Take('*')) v *= Sign(); else if (Take('/')) { var d = Sign(); if (d == 0) throw new DivideByZeroException(); v /= d; } else return v; }
        double Sign() { if (++deep > 60) throw new FormatException(); try { return Take('-') ? -Sign() : Take('+') ? Sign() : Power(); } finally { deep--; } }
        double Power() { double v = Atom(); while (Take('%')) v /= 100; return Take('^') ? Math.Pow(v, Sign()) : v; }
        double Atom()
        {
            if (Take('(')) { if (++deep > 60) throw new FormatException(); var v = Sum(); deep--; if (!Take(')')) throw new FormatException(); return v; }
            int a = i; while (i < s.Length && (char.IsAsciiDigit(s[i]) || s[i] == '.')) i++; return double.TryParse(s.AsSpan(a, i - a), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) ? n : throw new FormatException();
        }
        try { Skip(); if (i == s.Length) return (null, null); var v = Sum(); Skip(); return i < s.Length ? (null, "That is not a sum.") : double.IsFinite(v) ? (v, null) : (null, "That is too large."); }
        catch (DivideByZeroException) { return (null, "Cannot divide by zero."); } catch (FormatException) { return (null, "That is not a sum."); }
    }
}

/// <summary>Timed lines from an .lrc file the user has. None are looked up or guessed.</summary>
static class Lyrics
{
    public record Line(TimeSpan At, string Text);
    public static Line[] Parse(string lrc)
    {
        var all = new List<Line>(); foreach (var l in lrc.Split('\n').Take(4000)) { var m = Regex.Match(l.Trim(), @"^((?:\[\d{1,3}:\d{2}(?:[.:]\d{1,3})?\])+)(.*)$"); if (!m.Success) continue; foreach (Match t in Regex.Matches(m.Groups[1].Value, @"\[(\d{1,3}):(\d{2})(?:[.:](\d{1,3}))?\]")) all.Add(new(TimeSpan.FromMinutes(int.Parse(t.Groups[1].Value)) + TimeSpan.FromSeconds(int.Parse(t.Groups[2].Value) + (t.Groups[3].Success ? double.Parse("0." + t.Groups[3].Value, CultureInfo.InvariantCulture) : 0)), m.Groups[2].Value.Trim())); }
        return [.. all.Where(l => l.Text != "").OrderBy(l => l.At)];
    }
    public static int At(Line[] lines, TimeSpan t) => Array.FindLastIndex(lines, l => l.At <= t);
    static string FileOf(Track t) => Path.Combine(Store.Folder, "lyrics", Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(t.Title + "\n" + t.Artist)))[..24] + ".lrc"); static (string key, Line[] lines)? kept;
    public static Line[] For(Track t) { var f = FileOf(t); if (kept is { } k && k.key == f) return k.lines; Line[] l = []; try { if (File.Exists(f)) l = Parse(File.ReadAllText(f)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("lyrics", e); } kept = (f, l); return l; }
    /// <summary>Returns why it was not kept.</summary>
    public static string? Keep(Track t, string file) { try { if (new FileInfo(file).Length > 500_000) return "That file is too large for lyrics."; var s = File.ReadAllText(file); if (Parse(s).Length == 0) return "That file has no timed lines."; var f = FileOf(t); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, s); kept = null; return null; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "That file could not be read."; } }
    public static void Forget(Track t) { try { File.Delete(FileOf(t)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("lyrics", e); } kept = null; }
}

/// <summary>Reads text in a picture with Windows' own recogniser, on this PC.</summary>
static class Reader
{
    public static async Task<(string? text, string? error)> Read(BitmapSource? picture)
    {
        if (picture == null) return (null, "There is no picture on the clipboard."); var engine = Windows.Media.Ocr.OcrEngine.TryCreateFromUserProfileLanguages(); if (engine == null) return (null, "Windows has no text recognition for your language. Add it under Language in Settings.");
        try
        {
            double most = Windows.Media.Ocr.OcrEngine.MaxImageDimension, k = Math.Min(1, most / Math.Max(picture.PixelWidth, picture.PixelHeight)); if (k < 1) picture = new TransformedBitmap(picture, new System.Windows.Media.ScaleTransform(k, k));
            var m = new MemoryStream(); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(picture)); e.Save(m); m.Position = 0; var d = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(m.AsRandomAccessStream()); using var b = await d.GetSoftwareBitmapAsync(Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8, Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied);
            var r = await engine.RecognizeAsync(b); var s = string.Join("\n", r.Lines.Select(l => l.Text)); return s.Trim() == "" ? (null, "No text was found in that picture.") : (s, null);
        }
        catch (Exception x) when (x is COMException or IOException or NotSupportedException or ArgumentException) { Log.Error("reader", x); return (null, "That picture could not be read."); }
    }
}
