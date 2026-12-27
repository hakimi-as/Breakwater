using System.Buffers.Binary;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace Breakwater;

record World(string Phase, string Weather, string Palette, string Display, bool Paused, bool Shown);

/// <summary>
/// The local pipe Pebblewick and Volt connect to. Same user, same Windows session, bounded JSON frames, known message types only.
/// Nothing on it can name a file, start a program or run code.
/// </summary>
static class Bridge
{
    public const int Protocol = 1, MaxFrame = 16 * 1024;
    sealed class Peer(NamedPipeServerStream s) { public readonly NamedPipeServerStream Stream = s; public string App = ""; public long Seq = -1; public readonly SemaphoreSlim Gate = new(1); }
    static readonly List<Peer> peers = []; static readonly CancellationTokenSource stop = new(); static long seq; static JsonObject? geometry;
    static readonly Dictionary<string, double> sent = []; static readonly Dictionary<string, TaskCompletionSource<string>> waiting = [];
    public static World? Town { get; private set; }
    public static string? Post { get; private set; }
    public static JsonObject? Pet { get; private set; }
    public static event Action? Changed;
    public static bool Has(string app) { lock (peers) return peers.Any(p => p.App == app); }
    /// <summary>\\.\pipe\breakwater.tide.{session}.{first 12 hex of SHA-256 of the user's SID}: any app of the same user can work it out, no other user can open it.</summary>
    public static string Name => PipeName(System.Diagnostics.Process.GetCurrentProcess().SessionId, WindowsIdentity.GetCurrent().User!.Value);
    public static string PipeName(int session, string sid) => $"breakwater.tide.{session}.{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sid)))[..12]}";

    /// <summary>Numbers only go up within one connection. A new connection starts from its own hello.</summary>
    public static bool Newer(long number, long last) => number > last;
    public static void Start() => _ = Listen();
    public static void Stop() { stop.Cancel(); lock (peers) foreach (var p in peers) p.Stream.Dispose(); }
    static async Task Listen()
    {
        var acl = new PipeSecurity(); var me = WindowsIdentity.GetCurrent().User!;
        acl.AddAccessRule(new(me, PipeAccessRights.FullControl, AccessControlType.Allow));
        acl.AddAccessRule(new(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
        bool first = true;
        while (!stop.IsCancellationRequested)
        {
            NamedPipeServerStream? s = null;
            try
            {
                s = NamedPipeServerStreamAcl.Create(Name, PipeDirection.InOut, 8, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | (first ? PipeOptions.FirstPipeInstance : 0), 0, 0, acl);
                first = false; await s.WaitForConnectionAsync(stop.Token); _ = Serve(new(s));
            }
            catch (OperationCanceledException) { s?.Dispose(); return; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { s?.Dispose(); Log.Error("bridge", e); await Task.Delay(5000); first = false; }
        }
    }
    static async Task Serve(Peer p)
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                var m = await ReadFrame(p.Stream, stop.Token); if (m == null) break;
                if (!Valid(m, out var type, out var number)) break;                       // a peer that breaks the format is dropped, not guessed at
                if (p.App == "")
                {
                    if (type != "hello" || m["source"]?.GetValue<string>() is not ("pebblewick" or "volt")) break;
                    p.App = m["source"]!.GetValue<string>(); p.Seq = number;
                    lock (peers) { foreach (var old in peers.Where(o => o.App == p.App).ToArray()) { old.Stream.Dispose(); peers.Remove(old); } peers.Add(p); }
                    await Send(p, "hello", new() { ["protocol"] = Protocol });
                    if (p.App == "volt" && geometry != null) await Send(p, "dock.geometry", (JsonObject)geometry.DeepClone());   // the latest state, never old effects
                    _ = App.Ui.BeginInvoke(() => Changed?.Invoke()); continue;
                }
                if (!Newer(number, p.Seq)) continue;                                           // stale
                p.Seq = number; _ = App.Ui.BeginInvoke(() => Take(p.App, type, m));
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException or JsonException or InvalidDataException or InvalidOperationException or FormatException) { }
        p.Stream.Dispose(); bool gone; lock (peers) gone = peers.Remove(p);
        if (gone) _ = App.Ui.BeginInvoke(() => { if (p.App == "pebblewick") Town = null; else Pet = null; Changed?.Invoke(); });
    }
    public static bool Valid(JsonObject m, out string type, out long number)
    {
        type = ""; number = 0;
        try
        {
            if (m["v"]?.GetValue<int>() != Protocol) return false;
            type = m["type"]?.GetValue<string>() ?? ""; number = m["seq"]?.GetValue<long>() ?? -1;
            return type is "hello" or "world.changed" or "post.ready" or "pet.state" or "scene.reply" or "geometry.ack" && number >= 0;
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException) { return false; }
    }
    static string Text(JsonNode? n, int max = 48) => n is JsonValue v && v.TryGetValue<string>(out var s) ? new string([.. s.Where(c => !char.IsControl(c)).Take(max)]) : "";
    static bool Flag(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;
    static void Take(string app, string type, JsonObject m)
    {
        switch (app, type)
        {
            case ("pebblewick", "world.changed"): Town = new(Text(m["phase"]), Text(m["weather"]), Text(m["palette"]), Text(m["display"]), Flag(m["paused"]), Flag(m["shown"])); break;
            case ("pebblewick", "post.ready"):
                var key = Text(m["edition"]); if (key == "" || key == lastPost) return;
                lastPost = key; Post = Text(m["title"], 80); break;
            case ("volt", "pet.state"): Pet = m; break;
            case (_, "scene.reply"): lock (waiting) if (waiting.Remove(Text(m["corr"], 64), out var w)) w.TrySetResult(Text(m["result"])); return;
            default: return;
        }
        Changed?.Invoke();
    }
    static string lastPost = "";

    public static async Task<JsonObject?> ReadFrame(Stream s, CancellationToken ct)
    {
        var head = new byte[4]; if (await s.ReadAtLeastAsync(head, 4, false, ct) < 4) return null;
        int n = BinaryPrimitives.ReadInt32LittleEndian(head); if (n is < 2 or > MaxFrame) throw new InvalidDataException("frame length");
        var body = new byte[n]; await s.ReadExactlyAsync(body, ct);
        return JsonNode.Parse(body, null, new() { MaxDepth = 8 }) as JsonObject ?? throw new InvalidDataException("frame body");
    }
    public static byte[] Frame(JsonObject m)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(m); if (body.Length > MaxFrame) throw new InvalidDataException("frame length");
        var f = new byte[body.Length + 4]; BinaryPrimitives.WriteInt32LittleEndian(f, body.Length); body.CopyTo(f, 4); return f;
    }
    static async Task Send(Peer p, string type, JsonObject body)
    {
        body["v"] = Protocol; body["type"] = type; body["source"] = "breakwater"; body["seq"] = Interlocked.Increment(ref seq); body["ts"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        await p.Gate.WaitAsync();
        try { using var limit = new CancellationTokenSource(1000); await p.Stream.WriteAsync(Frame(body), limit.Token); }
        catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException) { p.Stream.Dispose(); }
        finally { p.Gate.Release(); }
    }
    static void To(string app, string type, JsonObject body) { Peer? p; lock (peers) p = peers.FirstOrDefault(x => x.App == app); if (p != null) _ = Send(p, type, body); }

    public static void Geometry(JsonObject g) { geometry = (JsonObject)g.DeepClone(); To("volt", "dock.geometry", g); }
    /// <summary>A moment, not its content: no file, song or device names. Repeats within 4 s are dropped.</summary>
    public static void Event(string name)
    {
        double now = Environment.TickCount64 / 1000.0; if (sent.TryGetValue(name, out var at) && now - at < 4) return;
        sent[name] = now; To("volt", "dock.event", new() { ["event"] = name });
    }
    /// <summary>Asks a companion for something it owns. Answers accepted, partial or unavailable.</summary>
    public static async Task<string> Request(string app, JsonObject want)
    {
        if (!Has(app)) return "unavailable";
        var id = Guid.NewGuid().ToString("N"); var t = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously); lock (waiting) waiting[id] = t;
        want["corr"] = id; To(app, "scene.request", want);
        if (await Task.WhenAny(t.Task, Task.Delay(2500)) == t.Task) return t.Task.Result;
        lock (waiting) waiting.Remove(id); return "unavailable";
    }
}
