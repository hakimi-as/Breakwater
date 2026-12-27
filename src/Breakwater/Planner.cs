using System.Net.Http;
using System.Text.Json.Nodes;
namespace Breakwater;

/// <summary>Something in the day. From: 0 your own task, 1 Google, 2 Outlook. An all-day event has a date and no zone.</summary>
record Entry(string Id, string Title, DateTimeOffset Start, DateTimeOffset End, bool AllDay, int From) { public string When => AllDay ? Lang.S("All day") : Start.ToLocalTime().ToString("t"); }
/// <summary>What a calendar service has to offer: a way in, events between two moments with repeats already spread out, and a way to forget everything.</summary>
interface ICalendar { Task<Effect> Connect(CancellationToken stop); Task<Entry[]> Fetch(DateTimeOffset from, DateTimeOffset to, CancellationToken stop); void Forget(); }

/// <summary>One calendar account. An answer that comes after it was disconnected is thrown away.</summary>
sealed class Agenda_(string name, ICalendar? service)
{
    int turn; CancellationTokenSource? work; public string Name => name; public bool Offered => service != null; public bool On { get; private set; } public Entry[] Entries { get; private set; } = []; public DateTime? Read { get; private set; } public string? Trouble { get; private set; }
    public async Task<Effect> Connect() { if (service == null) return new(Outcome.Unavailable, $"{name} needs a client registration that this build does not have."); int mine = ++turn; work = new(); Effect e; try { e = await service.Connect(work.Token); } catch (OperationCanceledException) { e = new(Outcome.Cancelled); } if (mine != turn) return new(Outcome.Cancelled); On = e.Ok; Trouble = e.Why; if (On) await Look(DateTimeOffset.Now); Planner.Tell(); return e; }
    public async Task Look(DateTimeOffset now)
    {
        if (!On || service == null) return; int mine = ++turn; work = new(TimeSpan.FromSeconds(20)); var day = new DateTimeOffset(now.LocalDateTime.Date); Entry[]? got = null; string? why = null; try { got = await service.Fetch(day, day.AddDays(8), work.Token); } catch (Exception e) when (e is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException) { why = "No answer"; } if (mine != turn) return; if (got != null) { Entries = got; Read = DateTime.Now; } Trouble = why; Planner.Tell();
    }
    public void Disconnect() { turn++; work?.Cancel(); On = false; Entries = []; Read = null; Trouble = null; service?.Forget(); Planner.Tell(); }
}

/// <summary>The day, from your own tasks and any calendar that is connected.</summary>
static class Planner
{
    // shortcut: no client is registered with Google or Microsoft for Breakwater, so neither has a service here; give them one that signs in with PKCE once there are client ids.
    public static Agenda_[] Accounts = [new("Google", null), new("Outlook", null)]; public static event Action? Changed; public static void Tell() => Changed?.Invoke();
    static IEnumerable<Entry> Tasks() => Desk.Now.Tasks.Where(t => !t.Done && t.Due != null).Select(t => new Entry("t" + t.Id, t.Text, t.Due!.Value, t.Due.Value, false, 0));
    public static Entry[] On(DateTime day, int from = -1) => Of(Tasks().Concat(Accounts.SelectMany(a => a.Entries)).Where(e => from < 0 || e.From == from), day);
    /// <summary>What touches this local day, each once, whole days first.</summary>
    public static Entry[] Of(IEnumerable<Entry> all, DateTime day) { DateTimeOffset a = new(day.Date), b = new(day.Date.AddDays(1)); return [.. all.Where(e => e.AllDay ? e.Start.Date <= day.Date && e.End.Date > day.Date : e.Start < b && (e.End > a || e.Start >= a)).DistinctBy(e => (e.From, e.Id)).OrderBy(e => !e.AllDay).ThenBy(e => e.Start)]; }
    public static Entry? Next(DateTimeOffset now) => On(now.LocalDateTime).FirstOrDefault(e => e.AllDay || e.Start >= now || e.End > now);
    /// <summary>events.list of Google Calendar, asked with singleEvents so that repeats come one by one.</summary>
    public static Entry[] Google(string json) => [.. (JsonNode.Parse(json)?["items"] as JsonArray ?? []).Where(e => (string?)e?["status"] != "cancelled").Select(e => Make(e!, (string?)e!["summary"], e["start"]?["date"] != null, (string?)(e["start"]?["date"] ?? e["start"]?["dateTime"]), (string?)(e["end"]?["date"] ?? e["end"]?["dateTime"]), 1)).OfType<Entry>()];
    /// <summary>calendarView of Microsoft Graph, which answers in UTC unless told otherwise.</summary>
    public static Entry[] Outlook(string json) => [.. (JsonNode.Parse(json)?["value"] as JsonArray ?? []).Where(e => (bool?)e?["isCancelled"] != true).Select(e => { bool all = (bool?)e!["isAllDay"] == true; string? T(string k) => (string?)e[k]?["dateTime"] is { } t ? all ? t[..10] : t + "Z" : null; return Make(e, (string?)e["subject"], all, T("start"), T("end"), 2); }).OfType<Entry>()];
    static Entry? Make(JsonNode e, string? title, bool all, string? start, string? end, int from)
    {
        var c = System.Globalization.CultureInfo.InvariantCulture; if ((string?)e["id"] is not { } id || start == null || end == null) return null; title = string.IsNullOrWhiteSpace(title) ? "Busy" : title.Trim();
        if (all) return DateTime.TryParse(start, c, out var a) && DateTime.TryParse(end, c, out var b) ? new(id, title, new(a, TimeSpan.Zero), new(b, TimeSpan.Zero), true, from) : null; return DateTimeOffset.TryParse(start, c, out var s) && DateTimeOffset.TryParse(end, c, out var t) ? new(id, title, s, t, false, from) : null;
    }
}
