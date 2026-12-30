using System.Management;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;
using Windows.Media.Control;
using Windows.Networking.Connectivity;
using Session_ = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
namespace Breakwater;

record Track(string AppId, string Title, string Artist, bool Playing, bool CanToggle, bool CanNext, bool CanPrevious, bool CanSeek, TimeSpan Position, TimeSpan Start, TimeSpan Length, DateTimeOffset At, BitmapSource? Art, Color Tone, Color Lit, Color Pale)
{
    /// <summary>Where the song is now; the source only reports now and then.</summary>
    public TimeSpan Here { get { var p = Playing ? Position + (DateTimeOffset.Now - At) : Position; return p < Start ? Start : Length > TimeSpan.Zero && p > Length ? Length : p; } }
}

/// <summary>The media session Windows itself considers current.</summary>
static class Media
{
    static GlobalSystemMediaTransportControlsSessionManager? manager; static Session_? session; static int generation; static bool busy, again;
    public static Track? Now { get; private set; }
    /// <summary>What may be shown of it: while someone else may be looking, only that something plays.</summary>
    public static Track? Shown => Now is { } t && Scenes.Private ? Veil(t) : Now;
    public static Track Veil(Track t) { var (tone, lit, pale) = Palette(null); return t with { Title = Lang.S("Hidden"), Artist = Lang.S("Presenting"), Art = null, Tone = tone, Lit = lit, Pale = pale }; }
    public static string? Reason { get; private set; } = "Looking for something playing…";
    public static event Action? Changed;
    /// <summary>Every app that shares its playback. The one the user picks stays until it closes; until then it is the one playing.</summary>
    public static string[] Players { get; private set; } = []; static string? chosen;
    public static void Choose(string id) { chosen = id; Read(); }
    public static string Name(string id) => Catalog.Apps.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.Name ?? Path.GetFileNameWithoutExtension(id.Split('!')[0].Split('\\')[^1]);
    static void Kick() => App.Ui.BeginInvoke(Read);
    public static async Task Start()
    {
        try
        {
            manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            manager.CurrentSessionChanged += (_, _) => Kick(); manager.SessionsChanged += (_, _) => Kick();
            Read();
        }
        catch (Exception e) { Log.Error("media", e); Reason = "Windows media controls are not available."; Changed?.Invoke(); }
    }
    static void OnMedia(Session_ s, MediaPropertiesChangedEventArgs a) => Kick();
    static void OnPlay(Session_ s, PlaybackInfoChangedEventArgs a) => Kick();
    static void OnTime(Session_ s, TimelinePropertiesChangedEventArgs a) => Kick();
    static async void Read()
    {
        if (busy) { again = true; return; }
        busy = true;
        try
        {
            do { again = false; await ReadOnce(); } while (again);
        }
        catch (Exception e) { Log.Error("media", e); }
        finally { busy = false; }
    }
    static async Task ReadOnce()
    {
        var all = manager!.GetSessions(); Players = [.. all.Select(s => s.SourceAppUserModelId).Distinct()]; if (chosen != null && !Players.Contains(chosen)) chosen = null;
        var next = chosen != null ? all.Where(s => s.SourceAppUserModelId == chosen).OrderByDescending(Playing).First() : all.FirstOrDefault(s => Playing(s)) is { } p && !(manager.GetCurrentSession() is { } c && Playing(c)) ? p : manager.GetCurrentSession();
        if (!Equals(next, session))                                              // the session itself, not its app: a browser closes one and opens another under the same name
        {
            var old = session; session = next; generation++;
            if (old != null) try { old.MediaPropertiesChanged -= OnMedia; old.PlaybackInfoChanged -= OnPlay; old.TimelinePropertiesChanged -= OnTime; } catch (COMException) { }      // it may be gone already
            if (session != null) { session.MediaPropertiesChanged += OnMedia; session.PlaybackInfoChanged += OnPlay; session.TimelinePropertiesChanged += OnTime; }
        }
        if (session == null) { Now = null; Reason = "Nothing is playing."; Changed?.Invoke(); return; }
        int mine = generation; var s = session;
        GlobalSystemMediaTransportControlsSessionMediaProperties? props = null;
        try { props = await s.TryGetMediaPropertiesAsync(); } catch (Exception e) when (e is COMException or IOException) { }
        if (mine != generation) return;
        var info = s.GetPlaybackInfo(); var can = info.Controls; var t = s.GetTimelineProperties();
        bool same = Now != null && props != null && Now.Title == props.Title && Now.Artist == props.Artist && Now.AppId == s.SourceAppUserModelId;
        var art = same && Now!.Art != null ? Now.Art : await Art(props?.Thumbnail);
        if (mine != generation) return;
        var (tone, lit, pale) = same && Now!.Art == art ? (Now.Tone, Now.Lit, Now.Pale) : Palette(art);
        Now = new(s.SourceAppUserModelId, string.IsNullOrWhiteSpace(props?.Title) ? "Untitled" : props.Title, props?.Artist ?? "", Playing(s), can.IsPlayPauseToggleEnabled || can.IsPlayEnabled || can.IsPauseEnabled, can.IsNextEnabled, can.IsPreviousEnabled,
            can.IsPlaybackPositionEnabled && t.EndTime > t.StartTime, t.Position, t.StartTime, t.EndTime, t.LastUpdatedTime, art, tone, lit, pale);
        Reason = null; Changed?.Invoke();
    }
    static bool Playing(Session_ s) => s.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
    static async Task<BitmapSource?> Art(Windows.Storage.Streams.IRandomAccessStreamReference? r)
    {
        if (r == null) return null;
        try
        {
            using var src = await r.OpenReadAsync(); using var s = src.AsStreamForRead(); var m = new MemoryStream(); await s.CopyToAsync(m); m.Position = 0;
            var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 320; b.StreamSource = m; b.EndInit(); b.Freeze(); return b;
        }
        catch (Exception e) when (e is COMException or IOException or NotSupportedException or FileFormatException) { return null; }
    }
    /// <summary>One muted family of colours from the cover: a deep tone, a lit middle, a pale edge.</summary>
    public static (Color, Color, Color) Palette(BitmapSource? art)
    {
        double h = 215, sat = .45;
        if (art != null)
        {
            var small = new FormatConvertedBitmap(new TransformedBitmap(art, new ScaleTransform(16.0 / art.PixelWidth, 16.0 / art.PixelHeight)), PixelFormats.Bgra32, null, 0);
            int w = small.PixelWidth, n = w * small.PixelHeight; var px = new byte[n * 4]; small.CopyPixels(px, w * 4, 0);
            double x = 0, y = 0, weight = 0;
            for (int i = 0; i < n; i++)
            {
                double b = px[i * 4] / 255.0, g = px[i * 4 + 1] / 255.0, r = px[i * 4 + 2] / 255.0, hi = Math.Max(r, Math.Max(g, b)), c = hi - Math.Min(r, Math.Min(g, b));
                if (c < .04) continue;
                double hue = (hi == r ? (g - b) / c : hi == g ? 2 + (b - r) / c : 4 + (r - g) / c) * Math.PI / 3; x += Math.Cos(hue) * c; y += Math.Sin(hue) * c; weight += c;
            }
            if (weight > 0) { h = (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360; sat = Math.Clamp(weight / n * 1.7, .18, .72); } else sat = 0;
        }
        return (Hsl(h, sat, .36), Hsl(h, sat, .56), Hsl(h, sat * .8, .85));
    }
    static Color Hsl(double h, double s, double l) { byte F(double n) { double k = (n + h / 30) % 12; return (byte)(255 * (l - s * Math.Min(l, 1 - l) * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)))); } return Color.FromRgb(F(0), F(8), F(4)); }

    static async Task Do(Func<Session_, Windows.Foundation.IAsyncOperation<bool>> f)
    {
        var s = session; if (s == null) return;
        try { if (!await f(s)) App.Fail("The player did not accept that."); } catch (Exception e) when (e is COMException or InvalidOperationException) { App.Fail("The player is not responding."); }
    }
    /// <summary>byUser: a press, which ends any claim of ours to resume the music later.</summary>
    static Session_[] halted = [];
    /// <summary>Something waits for Resume.</summary>
    public static bool Halted => halted.Length > 0;
    /// <summary>Pauses everything that plays, and only that: a toggle could start what had just stopped by itself. True if something was.</summary>
    public static async Task<bool> Halt()
    {
        if (manager == null) return false; var l = new List<Session_>(); foreach (var s in manager.GetSessions()) try { if (Playing(s) && await s.TryPauseAsync()) l.Add(s); } catch (COMException) { } halted = [.. l]; return l.Count > 0;
    }
    /// <summary>What Halt paused goes on, unless it already does or is gone.</summary>
    public static async Task Resume() { var l = halted; halted = []; foreach (var s in l) try { if (!Playing(s)) await s.TryPlayAsync(); } catch (COMException) { } }
    public static void Unhalt() => halted = [];
    public static Task Toggle(bool byUser = true) { if (byUser) Activity.Touched(); return Do(s => s.GetPlaybackInfo().Controls.IsPlayPauseToggleEnabled ? s.TryTogglePlayPauseAsync() : Playing(s) ? s.TryPauseAsync() : s.TryPlayAsync()); }
    public static Task Next() => Do(s => s.TrySkipNextAsync());
    public static Task Previous() => Do(s => s.TrySkipPreviousAsync());
    public static Task Seek(TimeSpan t) { Replay.Forget(); Loop.Sought(t.TotalSeconds); return Do(s => s.TryChangePlaybackPositionAsync(t.Ticks)); }
    /// <summary>The same without a word when it fails: whether the player took it.</summary>
    public static async Task<bool> Jump(TimeSpan t) { if (session is not { } s) return false; try { return await s.TryChangePlaybackPositionAsync(t.Ticks); } catch (Exception e) when (e is COMException or InvalidOperationException) { return false; } }
}

record RadioView(bool Ok, bool On, string Detail);

/// <summary>Bluetooth and Wi-Fi power, as Windows reports them.</summary>
static class Radios
{
    static readonly Dictionary<RadioKind, Radio> found = []; static bool allowed;
    public static RadioView Bluetooth { get; private set; } = new(false, false, "Checking…");
    public static RadioView Wifi { get; private set; } = new(false, false, "Checking…");
    public static event Action? Changed;
    public static async Task Start()
    {
        NetworkInformation.NetworkStatusChanged += _ => App.Ui.BeginInvoke(Publish);
        await Refresh();
    }
    public static async Task Refresh()
    {
        try
        {
            allowed = await Radio.RequestAccessAsync() == RadioAccessStatus.Allowed;
            foreach (var r in found.Values) r.StateChanged -= OnState;
            found.Clear();
            foreach (var r in await Radio.GetRadiosAsync()) if (found.TryAdd(r.Kind, r)) r.StateChanged += OnState;
        }
        catch (Exception e) { Log.Error("radios", e); }
        Publish();
    }
    static void OnState(Radio r, object o) => App.Ui.BeginInvoke(Publish);
    static void Publish()
    {
        RadioView View(RadioKind k, Func<string> on)
        {
            if (!found.TryGetValue(k, out var r)) return new(false, false, "Not available");
            return r.State switch { RadioState.On => new(allowed, true, on()), RadioState.Off => new(allowed, false, "Off"), RadioState.Disabled => new(false, false, "Turned off in Windows or hardware"), _ => new(false, false, "Unknown") };
        }
        Bluetooth = View(RadioKind.Bluetooth, () => "On"); Wifi = View(RadioKind.WiFi, Network);
        Changed?.Invoke();
    }
    static string Network()
    {
        try
        {
            var p = NetworkInformation.GetInternetConnectionProfile();
            return p == null ? "Not connected" : !p.IsWlanConnectionProfile ? "On" : p.GetNetworkConnectivityLevel() == NetworkConnectivityLevel.InternetAccess ? p.ProfileName : p.ProfileName + ", no internet";
        }
        catch (COMException) { return "On"; }
    }
    /// <summary>Returns why it did not happen, or null once Windows reports the new state.</summary>
    public static async Task<string?> Set(RadioKind k, bool on)
    {
        if (!found.TryGetValue(k, out var r)) return "This PC has no such radio.";
        try
        {
            if (await r.SetStateAsync(on ? RadioState.On : RadioState.Off) != RadioAccessStatus.Allowed) return "Windows did not allow the change.";
            for (int i = 0; i < 25 && r.State == RadioState.On != on; i++) await Task.Delay(100);
            Publish(); return r.State == RadioState.On == on ? null : "The radio has not changed yet.";
        }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException) { return "Windows did not allow the change."; }
    }
    /// <summary>Connected Bluetooth keyboards, mice and pens that would stop working.</summary>
    public static async Task<int> ConnectedInput()
    {
        try
        {
            int n = 0;
            foreach (var d in await DeviceInformation.FindAllAsync(Windows.Devices.Bluetooth.BluetoothDevice.GetDeviceSelectorFromConnectionStatus(Windows.Devices.Bluetooth.BluetoothConnectionStatus.Connected)))
                using (var b = await Windows.Devices.Bluetooth.BluetoothDevice.FromIdAsync(d.Id)) if (b?.ClassOfDevice.MajorClass == Windows.Devices.Bluetooth.BluetoothMajorClass.Peripheral) n++;
            foreach (var d in await DeviceInformation.FindAllAsync(Windows.Devices.Bluetooth.BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(Windows.Devices.Bluetooth.BluetoothConnectionStatus.Connected)))
                using (var b = await Windows.Devices.Bluetooth.BluetoothLEDevice.FromIdAsync(d.Id)) if (b?.Appearance.Category == 15) n++;   // HID
            return n;
        }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException) { return 0; }
    }
}

/// <summary>Real panel brightness: WMI for built-in screens, DDC/CI for external ones. Never a dark overlay.</summary>
static class Brightness
{
    static readonly Worker work = new("brightness"); static ManagementEventWatcher? watcher; static long revision; static nint monitor;
    public static Reading Now { get; private set; } = Reading.Off("Checking the display…");
    public static event Action? Changed;
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)] struct Physical { public nint Handle; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Name; }
    [DllImport("dxva2")] static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(nint m, out uint n);
    [DllImport("dxva2")] static extern bool GetPhysicalMonitorsFromHMONITOR(nint m, uint n, [Out] Physical[] p);
    [DllImport("dxva2")] static extern bool DestroyPhysicalMonitor(nint h);
    [DllImport("dxva2")] static extern bool GetMonitorCapabilities(nint h, out uint caps, out uint temps);
    [DllImport("dxva2")] static extern bool GetMonitorBrightness(nint h, out uint min, out uint now, out uint max);
    [DllImport("dxva2")] static extern bool SetMonitorBrightness(nint h, uint v);

    public static void Start(nint screen)
    {
        monitor = screen; Refresh();
        work.Post(() =>
        {
            try
            {
                watcher = new(new ManagementScope(@"root\wmi"), new EventQuery("SELECT * FROM WmiMonitorBrightnessEvent"));
                watcher.EventArrived += (_, e) => Publish(new(true, "panel", "Built-in display", Convert.ToDouble(e.NewEvent["Brightness"]) / 100, false, ++revision)); watcher.Start();
            }
            catch (ManagementException) { watcher = null; }                    // no built-in panel to watch
        });
    }
    public static void Stop() => work.Run(() => { watcher?.Stop(); watcher?.Dispose(); return 0; }).Wait(500);
    public static void Refresh() => work.Post(() => Publish(Read()));
    static void Publish(Reading r) => App.Ui.BeginInvoke(() => { Now = r; Changed?.Invoke(); });
    static T? Panel<T>(string cls, Func<ManagementObject, T> f)
    {
        try { using var s = new ManagementObjectSearcher(@"root\wmi", $"SELECT * FROM {cls} WHERE Active=TRUE"); foreach (ManagementObject o in s.Get()) using (o) return f(o); } catch (ManagementException) { }
        return default;
    }
    static T? External<T>(Func<nint, string, T?> f)
    {
        if (!GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out var n) || n == 0) return default;
        var p = new Physical[n]; if (!GetPhysicalMonitorsFromHMONITOR(monitor, n, p)) return default;
        try { return f(p[0].Handle, p[0].Name); } finally { foreach (var x in p) DestroyPhysicalMonitor(x.Handle); }
    }
    static Reading Read() =>
        Panel<Reading>("WmiMonitorBrightness", o => new(true, "panel", "Built-in display", Convert.ToDouble(o["CurrentBrightness"]) / 100, false, ++revision))
        ?? External<Reading>((h, name) => GetMonitorCapabilities(h, out var caps, out _) && (caps & 2) != 0 && GetMonitorBrightness(h, out var lo, out var v, out var hi) && hi > lo ? new(true, "ddc", name, (v - lo) / (double)(hi - lo), false, ++revision) : null)
        ?? Reading.Off("This display does not offer brightness control to Windows.");
    public static Task<bool> Set(string target, double v) => work.Run(() =>
    {
        v = Math.Clamp(v, 0, 1); bool ok = false;
        if (target == "panel") ok = Panel("WmiMonitorBrightnessMethods", o => { o.InvokeMethod("WmiSetBrightness", [1u, (byte)Math.Round(v * 100)]); return true; });
        else if (target == "ddc") { ok = External<bool>((h, _) => GetMonitorBrightness(h, out var lo, out var _, out var hi) && SetMonitorBrightness(h, (uint)Math.Round(lo + v * (hi - lo)))); Thread.Sleep(60); }
        if (ok) Publish(Read());
        return ok;
    });
}

/// <summary>A slider that previews at once, writes at most 30 times a second, always sends the last value, and falls back to what Windows confirms.</summary>
sealed class Live(Func<Reading> read, Func<string, double, Task<bool>> write, Action<string> trouble)
{
    double? want; string? target; bool sending; double lastSent = -1; DateTime until;
    /// <summary>What to show: the finger while it moves, otherwise the confirmed value.</summary>
    public double Shown => want ?? read().Value;
    public bool Pending => want != null;
    public void Set(double v)
    {
        var r = read(); if (!r.Ok) return; Activity.Ours();
        if (target != null && target != r.Target) { Drop(); return; }                          // another device took over mid-drag
        target = r.Target; want = v; until = DateTime.Now.AddSeconds(1.2);
        if (!sending) _ = Send();
    }
    void Drop() { want = null; target = null; lastSent = -1; }
    async Task Send()
    {
        sending = true;
        try
        {
            while (want is { } v && target is { } t)
            {
                if (v == lastSent) { if (Math.Abs(read().Value - v) < .02 || DateTime.Now > until) break; await Task.Delay(33); continue; }
                lastSent = v; var gap = Task.Delay(33);
                if (!await write(t, v)) { trouble("The device did not take that change."); break; }
                await gap;
            }
        }
        finally { sending = false; Drop(); }
    }
}

/// <summary>A local timer. It never claims to have changed Windows' own Do Not Disturb. It runs on the time since the PC started, so sleep counts and changing the clock does not. What is needed to go on after a restart is kept on disk.</summary>
static class Focus
{
    static long end, left; static readonly System.Windows.Threading.DispatcherTimer tick = new(System.Windows.Threading.DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(250) };
    public static Func<long> Clock = () => Environment.TickCount64; public static readonly string[] Kinds = ["Focus", "Short break", "Long break"]; public static readonly int[] Usual = [25, 5, 15];
    public static TimeSpan Length { get; private set; } = TimeSpan.FromMinutes(25);
    public static long Deadline => end;
    public static bool On { get; private set; }
    public static bool Paused { get; private set; }
    /// <summary>0 focus, 1 short break, 2 long break.</summary>
    public static int Kind { get; private set; }
    public static TimeSpan Left => !On ? TimeSpan.FromMinutes(Minutes) : TimeSpan.FromMilliseconds(Paused ? left : Math.Max(0, end - Clock()));
    static int Minutes => Kind == 0 ? Store.Now.FocusMinutes : Usual[Kind];
    public static event Action? Changed;
    public static event Action? Finished;
    static Focus() => tick.Tick += (_, _) => Check();
    public static void Check()
    {
        if (On && !Paused && Left == TimeSpan.Zero) { snooze = 0; again = false; Stop(); Finished?.Invoke(); } else if (On) Changed?.Invoke();
        if (snooze > 0 && Clock() >= snooze) { snooze = 0; again = true; if (!On) tick.Stop(); Finished?.Invoke(); }
    }
    public static void Start(int? minutes = null, int kind = 0) { Kind = kind; snooze = 0; Length = TimeSpan.FromMinutes(minutes ?? Minutes); On = true; Paused = false; end = Clock() + (long)Length.TotalMilliseconds; tick.Start(); Keep(); Bridge.Event("focus.started"); Changed?.Invoke(); }
    public static void Stop() { On = Paused = false; if (snooze == 0) tick.Stop(); Keep(); Changed?.Invoke(); }
    public static void Pause(bool on) { if (!On || on == Paused) return; if (on) left = Math.Max(0, end - Clock()); else end = Clock() + left; Paused = on; Keep(); Changed?.Invoke(); }
    /// <summary>More time for this session, which then runs. Three hours at most.</summary>
    public static void More(int minutes)
    {
        if (!On) Start(kind: Kind); var add = TimeSpan.FromMinutes(minutes); if (Length + add <= TimeSpan.FromMinutes(180)) { Length += add; if (Paused) left += (long)add.TotalMilliseconds; else end += (long)add.TotalMilliseconds; } if (Paused) Pause(false); else { Keep(); Changed?.Invoke(); }
    }
    /// <summary>Another kind of session. A running one ends without counting as finished.</summary>
    public static void Choose(int kind) { if (On) Stop(); Kind = kind; Changed?.Invoke(); }

    // ---- one reminder, once
    static long snooze; static bool again;
    /// <summary>True while the last finish may still be put off: only the first time.</summary>
    public static bool MaySnooze => !again;
    public static void Snooze() { if (again) return; snooze = Clock() + 300_000; tick.Start(); }

    // ---- across a restart
    static void Keep() { if (App.Current != null) Desk.Set(d => d with { Timer = !On ? null : new(DateTimeOffset.UtcNow.AddMilliseconds(Paused ? 0 : end - Clock()), Paused ? left : 0, (long)Length.TotalMilliseconds, Paused, Kind) }); }
    /// <summary>Takes up a timer from before. One that ran out meanwhile is told once and is over.</summary>
    public static void Resume(Running? r, DateTimeOffset now)
    {
        if (r == null || On || r.Length is <= 0 or > 14_400_000) return; Kind = Math.Clamp(r.Kind, 0, 2); Length = TimeSpan.FromMilliseconds(r.Length); On = true; Paused = r.Paused; left = Math.Clamp(r.Left, 0, r.Length);
        end = Clock() + (long)Math.Clamp((r.Ends - now).TotalMilliseconds, 0, r.Length); tick.Start(); Check();
    }
}

/// <summary>Counts up, on its own: the timer and the music go on beside it.</summary>
static class Stopwatch11
{
    static long from, kept; public static bool On { get; private set; }
    public static TimeSpan Elapsed => TimeSpan.FromMilliseconds(kept + (On ? Focus.Clock() - from : 0));
    public static void Toggle() { if (On) kept += Focus.Clock() - from; else from = Focus.Clock(); On = !On; }
    public static void Reset() { On = false; kept = 0; }
}
