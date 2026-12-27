namespace Breakwater;

enum Leg { Idle, Preparing, Inviting, Confirming, Transferring, Verifying, Complete, Aborted }
/// <summary>One file of a transfer, by a name that is already safe. Error is why it did not arrive.</summary>
sealed class Parcel(string name, long size) { public string Name => name; public long Size => size; public long Got; public bool Done; public string? Error; public string? Staged, File; }
/// <summary>Carries bytes between this PC and one other device. It has to bring its own trust: an origin a phone's browser accepts, encryption, and a code both sides can compare.</summary>
interface IDropTransport { Task<string> Open(bool send, CancellationToken stop); void Accept(); void Close(); }

/// <summary>One transfer from the invitation to the last file, whatever carries it. Every step says what may follow; anything else is ignored.</summary>
sealed class Share(IDropTransport? carrier, Func<long> clock, string folder)
{
    public const long Most = 4L << 30; public const int Count = 50, Life = 120_000, Quiet = 30_000;
    /// <summary>shortcut: nothing here yet carries a transfer. A phone's browser trusts a PC on the same Wi-Fi only with a certificate it already accepts, which needs an app or a public name; until that is decided, live sharing stays off.</summary>
    public static IDropTransport? Carrier = null; public static Share? Now; public static event Action? Changed;
    public Leg Leg { get; private set; } public string? Why { get; private set; } public bool Send { get; private set; } public string? Peer { get; private set; } public string? Code { get; private set; } public List<Parcel> Files { get; } = []; public string? Link { get; private set; } long until, heard; bool same; CancellationTokenSource? stop;
    public TimeSpan Left => TimeSpan.FromMilliseconds(Math.Max(0, until - clock())); public double? Part => Files.Sum(f => f.Size) is > 0 and var all ? Math.Min(1, Files.Sum(f => (double)f.Got) / all) : null; public bool Live => Leg is Leg.Confirming or Leg.Transferring or Leg.Verifying;
    void Go(Leg l, string? why = null) { Leg = l; Why = why; Log.Write($"drop: {l}{(why == null ? "" : ", " + why)}"); Changed?.Invoke(); }

    public async Task Invite(bool send, IEnumerable<string>? files = null)
    {
        if (Leg is not (Leg.Idle or Leg.Complete or Leg.Aborted)) return; Send = send; Peer = Code = Link = null; same = false; Files.Clear(); if (carrier == null) { Go(Leg.Aborted, "Live sharing is not available in this build."); return; } Go(Leg.Preparing);
        if (send) foreach (var f in files ?? []) { try { var i = new FileInfo(f); if (Shelf.Remote(f) || !i.Exists) { Go(Leg.Aborted, "A chosen file cannot be read."); return; } Files.Add(new(i.Name, i.Length) { File = f }); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { Go(Leg.Aborted, "A chosen file cannot be read."); return; } } if (send && Files.Count == 0) { Go(Leg.Aborted, "Choose a file first."); return; }
        var mine = stop = new(); string link; try { link = await carrier.Open(send, mine.Token); } catch (Exception e) when (e is IOException or OperationCanceledException or System.Net.Sockets.SocketException) { if (mine == stop && Leg == Leg.Preparing) Go(Leg.Aborted, "This network does not allow it."); return; } if (mine != stop || Leg != Leg.Preparing) { carrier.Close(); return; } Link = link; until = clock() + Life; Go(Leg.Inviting);
    }
    /// <summary>The other device came through the invitation. Only the first one does; the link is used up.</summary>
    public bool Claim(string peer, string code, IEnumerable<(string name, long size)>? offered = null)
    {
        Tick(); if (Leg != Leg.Inviting) return false; Link = null; Peer = new string([.. peer.Where(c => !char.IsControl(c)).Take(40)]); Code = code; if (!Send) { var list = (offered ?? []).ToArray(); if (list.Length is 0 or > Count || list.Any(f => f.size < 0) || list.Sum(f => (decimal)f.size) > Most) { End("That is more than one transfer may carry."); return false; } if (Room(folder) is { } room && list.Sum(f => f.size) > room - (200L << 20)) { End("There is not enough space on this PC."); return false; } foreach (var (n, s) in list) Files.Add(new(Safe(n), s)); }
        until = clock() + 60_000; Go(Leg.Confirming); return true;
    }
    public void Compare(bool match) { if (Leg != Leg.Confirming) return; if (match) { same = true; Changed?.Invoke(); } else End("The codes were not the same."); }
    public bool Matched => same;
    /// <summary>Bytes move only after both: the codes match, and this.</summary>
    public bool Approve() { Tick(); if (Leg != Leg.Confirming || !same) return false; if (Send) foreach (var f in Files) if (new FileInfo(f.File!) is not { Exists: true } i || i.Length != f.Size) { End("A file changed since it was chosen."); return false; } heard = clock(); Go(Leg.Transferring); carrier?.Accept(); return true; }
    /// <summary>A place of its own for the file that is coming in, or null when nothing may.</summary>
    public string? Stage(Parcel f) { if (Leg != Leg.Transferring || Send || !Files.Contains(f)) return null; var dir = Path.Combine(folder, ".incoming"); Directory.CreateDirectory(dir); return f.Staged ??= Path.Combine(dir, Guid.NewGuid().ToString("N") + ".part"); }
    public bool Moved(Parcel f, long bytes) { if (Leg != Leg.Transferring || !Files.Contains(f) || f.Done || f.Error != null) return false; f.Got += bytes; heard = clock(); if (f.Got > f.Size) { Fail(f, "It was larger than announced."); return false; } Changed?.Invoke(); return true; }
    /// <summary>The carrier says one file is whole. It gets its own name only now, and never the place of another file.</summary>
    public void Verified(Parcel f)
    {
        if (Leg != Leg.Transferring || f.Done || f.Error != null) return; if (f.Got != f.Size) { Fail(f, "It did not arrive whole."); return; } if (!Send) try { if (f.Staged == null || new FileInfo(f.Staged).Length != f.Size) { Fail(f, "It did not arrive whole."); return; } File.WriteAllText(f.Staged + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n"); var to = Free(folder, f.Name); File.Move(f.Staged, to); f.File = to; f.Staged = null; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Fail(f, "It could not be saved."); return; } f.Done = true; Next();
    }
    public void Fail(Parcel f, string why) { if (Leg != Leg.Transferring || f.Done || f.Error != null) return; f.Error = why; Clean(f); Next(); }
    void Next() { if (Files.All(f => f.Done || f.Error != null)) { Go(Leg.Verifying); Close(); var ok = Files.Where(f => f.Done).ToArray(); if (!Send && ok.Length > 0) Shelf.Add(ok.Select(f => f.File!)); Go(ok.Length > 0 ? Leg.Complete : Leg.Aborted, ok.Length == Files.Count ? null : $"{Files.Count - ok.Length} did not arrive"); } else Changed?.Invoke(); }
    public void Tick() { if (Leg == Leg.Inviting && clock() >= until) End("The invitation ran out."); else if (Leg == Leg.Confirming && clock() >= until) End("Nobody confirmed in time."); else if (Leg == Leg.Transferring && clock() - heard > Quiet) End("The other device stopped answering."); }
    /// <summary>The PC was locked, the network is another one, or someone pressed Cancel.</summary>
    public void End(string why = "Cancelled.") { if (Leg is Leg.Idle or Leg.Complete or Leg.Aborted) return; Close(); foreach (var f in Files) if (!f.Done) Clean(f); Go(Leg.Aborted, why); }
    void Close() { Link = null; stop?.Cancel(); carrier?.Close(); }
    static void Clean(Parcel f) { if (f.Staged != null) try { File.Delete(f.Staged); f.Staged = null; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("drop", e); } }
    static long? Room(string dir) { try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))!).AvailableFreeSpace; } catch (Exception e) when (e is IOException or ArgumentException) { return null; } }

    static readonly string[] devices = ["CON", "PRN", "AUX", "NUL", .. Enumerable.Range(1, 9).SelectMany(i => new[] { "COM" + i, "LPT" + i })];
    /// <summary>A name from outside, made harmless: no folders, no streams, no device names, nothing that turns the text around.</summary>
    public static string Safe(string name)
    {
        var n = name.Normalize(System.Text.NormalizationForm.FormC).Split('/', '\\')[^1]; n = new string([.. n.Where(c => !char.IsControl(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format).Select(c => "<>:\"|?*".Contains(c) ? '_' : c)]).Trim().TrimEnd('.', ' '); if (n.Trim('.', ' ', '_') == "") n = "File";
        var end = Path.GetExtension(n); if (end.Length > 16) end = ""; var stem = n[..(n.Length - end.Length)]; if (stem.Length > 100) stem = stem[..(char.IsHighSurrogate(stem[99]) ? 99 : 100)]; if (devices.Contains(stem.Split('.')[0].Trim().ToUpperInvariant())) stem = "_" + stem; return stem + end;
    }
    /// <summary>The name, or the name with a number when it is taken.</summary>
    public static string Free(string dir, string name) { var p = Path.Combine(dir, name); for (int i = 2; File.Exists(p) || Directory.Exists(p); i++) p = Path.Combine(dir, $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}"); return p; }
}
