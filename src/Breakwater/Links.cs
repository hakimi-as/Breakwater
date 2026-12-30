using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Networking.Connectivity;
namespace Breakwater;

/// <summary>What became of something Windows was asked to do.</summary>
enum Reply { Done, Password, Gone, Refused, Failed }

record Network(string Name, int Quality, int Auth, int Cipher, bool Secure, bool Saved, bool On, string Profile)
{
    /// <summary>A name and password for each person, which Windows has to ask for itself.</summary>
    public bool Work => Secure && Auth is not (1 or 2 or 4 or 7 or 9 or 10);
    public int Bars => Quality >= 75 ? 4 : Quality >= 50 ? 3 : Quality >= 25 ? 2 : 1;
}

/// <summary>Wi-Fi through Windows' own WLAN service. It keeps the passwords; here they pass through once and are never written down or logged.</summary>
static class Wlan
{
    static readonly Worker work = new("wifi"); static nint handle; static Guid card; static readonly Notify told = Told; static long scanned, since = -9000; static TaskCompletionSource<Reply>? waiting; static string wanted = "";
    public static Network[] Networks { get; private set; } = [];
    /// <summary>Windows wants permission to look for places before it names networks.</summary>
    public static bool Denied { get; private set; }
    public static bool Missing { get; private set; }
    public static bool Looking { get; private set; }
    public static bool Busy => waiting != null;
    public static Network? Now => Networks.FirstOrDefault(n => n.On);
    public static event Action? Changed;
    delegate void Notify(in Notice n, nint ctx);
    [StructLayout(LayoutKind.Sequential)] struct Notice { public int Source, Code; public Guid Card; public int Size; public nint Data; }
    [StructLayout(LayoutKind.Sequential)] struct Request { public int Mode; [MarshalAs(UnmanagedType.LPWStr)] public string Profile; public nint Ssid, Stations; public int Kind, Flags; }
    [DllImport("wlanapi")] static extern int WlanOpenHandle(int version, nint r, out int v, out nint h);
    [DllImport("wlanapi")] static extern int WlanEnumInterfaces(nint h, nint r, out nint list);
    [DllImport("wlanapi")] static extern int WlanRegisterNotification(nint h, int source, bool once, Notify f, nint ctx, nint r, nint before);
    [DllImport("wlanapi")] static extern int WlanScan(nint h, in Guid card, nint ssid, nint ie, nint r);
    [DllImport("wlanapi")] static extern int WlanGetAvailableNetworkList(nint h, in Guid card, int flags, nint r, out nint list);
    [DllImport("wlanapi")] static extern int WlanConnect(nint h, in Guid card, in Request p, nint r);
    [DllImport("wlanapi")] static extern int WlanDisconnect(nint h, in Guid card, nint r);
    [DllImport("wlanapi", CharSet = CharSet.Unicode)] static extern int WlanSetProfile(nint h, in Guid card, int flags, string xml, string? security, bool over, nint r, out int why);
    [DllImport("wlanapi", CharSet = CharSet.Unicode)] static extern int WlanDeleteProfile(nint h, in Guid card, string name, nint r);
    [DllImport("wlanapi")] static extern void WlanFreeMemory(nint p);

    static bool Ready()
    {
        if (handle == 0) { if (WlanOpenHandle(2, 0, out _, out handle) != 0) { handle = 0; return false; } WlanRegisterNotification(handle, 8, false, told, 0, 0, 0); }
        if (WlanEnumInterfaces(handle, 0, out var l) != 0) return false; int n = Marshal.ReadInt32(l); if (n > 0) card = Marshal.PtrToStructure<Guid>(l + 8); WlanFreeMemory(l); return n > 0;
    }
    static void Told(in Notice n, nint ctx)
    {
        int code = n.Code;
        if (code is 10 or 11 && n.Data != 0 && n.Size >= 564)
        {
            int why = Marshal.ReadInt32(n.Data + 560); string profile = Marshal.PtrToStringUni(n.Data + 4) ?? "";
            if (code == 10 && why == 0) { since = Environment.TickCount64; Task.Delay(8200).ContinueWith(_ => App.Ui.BeginInvoke(() => Changed?.Invoke())); } if (waiting is { } w && profile == wanted) w.TrySetResult(code == 10 && why == 0 ? Reply.Done : Read(why));
        }
        if (code is 7 or 8 or 10 or 11 or 13 or 14 or 15 or 20 or 21) work.Post(() => List(code is 7 or 8));
    }
    /// <summary>Only a reason that names the key is called a wrong password.</summary>
    public static Reply Read(int why) => why == 0x48014 ? Reply.Password : Reply.Failed;
    /// <summary>Asks for a fresh look, at most every four seconds, and shows what is known meanwhile.</summary>
    public static void Look() => work.Post(() =>
    {
        if (!Ready()) { App.Ui.BeginInvoke(() => { Missing = true; Networks = []; Looking = false; Changed?.Invoke(); }); return; }
        bool ask = Environment.TickCount64 - scanned > 4000; if (ask) { scanned = Environment.TickCount64; ask = WlanScan(handle, card, 0, 0, 0) == 0; if (ask) { long mine = scanned; App.Ui.BeginInvoke(() => { Looking = true; Changed?.Invoke(); }); Task.Delay(8000).ContinueWith(_ => { if (scanned == mine) work.Post(() => List(true)); }); } }
        List(false);
    });
    static void List(bool ended)
    {
        if (handle == 0) return; int e = WlanGetAvailableNetworkList(handle, card, 0, 0, out var l); var raw = new List<Network>();
        if (e == 0) { for (int i = 0, n = Marshal.ReadInt32(l); i < n; i++) if (One(l + 8 + i * 628) is { } one) raw.Add(one); WlanFreeMemory(l); }
        var found = Join(raw); App.Ui.BeginInvoke(() => { Missing = false; Denied = e == 5; if (ended) Looking = false; if (e == 0 || e == 5) Networks = found; Changed?.Invoke(); });
    }
    static Network? One(nint p)
    {
        int len = Math.Clamp(Marshal.ReadInt32(p + 512), 0, 32); if (len == 0) return null; var b = new byte[len]; Marshal.Copy(p + 516, b, 0, len); string name = Encoding.UTF8.GetString(b); if (string.IsNullOrWhiteSpace(name.Trim('\0'))) return null;
        int flags = Marshal.ReadInt32(p + 620); return new(name, Marshal.ReadInt32(p + 604), Marshal.ReadInt32(p + 612), Marshal.ReadInt32(p + 616), Marshal.ReadInt32(p + 608) != 0, (flags & 2) != 0, (flags & 1) != 0, Marshal.PtrToStringUni(p) ?? "");
    }
    /// <summary>One row for each name: the one in use, else the saved one, else the strongest. In use, saved, locked, open; the stronger first.</summary>
    public static Network[] Join(IEnumerable<Network> raw) => [.. raw.GroupBy(n => n.Name).Select(g => g.OrderByDescending(n => n.On).ThenByDescending(n => n.Saved).ThenByDescending(n => n.Quality).First() with { Quality = g.Max(n => n.Quality) }).OrderByDescending(n => n.On).ThenByDescending(n => n.Saved).ThenByDescending(n => n.Secure).ThenByDescending(n => n.Quality).ThenBy(n => n.Name)];

    static async Task<Reply> Go(string profile, Func<int> start)
    {
        if (waiting != null) return Reply.Refused; var w = waiting = new(TaskCreationOptions.RunContinuationsAsynchronously); wanted = profile;
        try { int e = await work.Run(() => Ready() ? start() : 1); if (e != 0) return e == 5 ? Reply.Refused : Reply.Failed; return await Task.WhenAny(w.Task, Task.Delay(25_000)) == w.Task ? await w.Task : Reply.Failed; }
        finally { waiting = null; work.Post(() => List(false)); }
    }
    static int Start(string profile) => WlanConnect(handle, card, new() { Mode = 0, Profile = profile, Kind = 1 }, 0);
    public static async Task<Reply> Connect(Network n) { var o = await Go(n.Profile, () => Start(n.Profile)); return o == Reply.Failed && Networks.All(x => x.Name != n.Name) ? Reply.Gone : o; }
    /// <summary>Hands Windows a new network with its password. One that was refused is not left behind.</summary>
    public static async Task<Reply> Join(Network n, string password, bool auto, bool hidden = false)
    {
        bool had = n.Saved; var xml = Profile(n, password, auto, hidden); bool made = false;
        var o = await Go(n.Name, () => { int e = WlanSetProfile(handle, card, 0, xml, null, true, 0, out _); if (e == 5) e = WlanSetProfile(handle, card, 2, xml, null, true, 0, out _); made = e == 0; return e == 0 ? Start(n.Name) : e; });
        if (o != Reply.Done && made && !had) { await work.Run(() => WlanDeleteProfile(handle, card, n.Name, 0)); work.Post(() => List(false)); } return o;
    }
    public static Task<bool> Disconnect() => work.Run(() => Ready() && WlanDisconnect(handle, card, 0) == 0);
    public static async Task<bool> Forget(Network n) { bool ok = await work.Run(() => Ready() && WlanDeleteProfile(handle, card, n.Profile, 0) == 0); work.Post(() => List(false)); return ok; }
    /// <summary>What Windows wants to know of a network. A key of 64 hex digits is the key itself, anything else is the words for it.</summary>
    public static string Profile(Network n, string password, bool auto, bool hidden)
    {
        static string X(string s) => SecurityElement.Escape(s)!; var (auth, enc) = !n.Secure ? n.Auth == 10 ? ("OWE", "AES") : ("open", "none") : n.Auth switch { 9 => ("WPA3SAE", "AES"), 4 => ("WPAPSK", n.Cipher == 2 ? "TKIP" : "AES"), 2 => ("open", "WEP"), _ => ("WPA2PSK", n.Cipher == 2 ? "TKIP" : "AES") };
        string key = !n.Secure ? "" : $"<sharedKey><keyType>{(enc == "WEP" || password.Length == 64 && password.All(Uri.IsHexDigit) ? "networkKey" : "passPhrase")}</keyType><protected>false</protected><keyMaterial>{X(password)}</keyMaterial></sharedKey>";
        return $"""<?xml version="1.0"?><WLANProfile xmlns="http://www.microsoft.com/networking/WLAN/profile/v1"><name>{X(n.Name)}</name><SSIDConfig><SSID><hex>{Convert.ToHexString(Encoding.UTF8.GetBytes(n.Name))}</hex><name>{X(n.Name)}</name></SSID><nonBroadcast>{(hidden ? "true" : "false")}</nonBroadcast></SSIDConfig><connectionType>ESS</connectionType><connectionMode>{(auto ? "auto" : "manual")}</connectionMode><MSM><security><authEncryption><authentication>{auth}</authentication><encryption>{enc}</encryption><useOneX>false</useOneX></authEncryption>{key}</security></MSM></WLANProfile>""";
    }
    /// <summary>8 to 63 letters, or a key of 64 hex digits; WEP has its own lengths.</summary>
    public static bool Fits(Network n, string p) => !n.Secure || (n.Auth == 2 ? p.Length is 5 or 10 or 13 or 26 : n.Auth == 9 ? p.Length is > 0 and < 64 : p.Length is >= 8 and <= 63 || p.Length == 64 && p.All(Uri.IsHexDigit));
    /// <summary>Checks that Windows takes our description, with a network that does not exist. Nothing is connected.</summary>
    public static Task<string> Try() => work.Run(() =>
    {
        if (!Ready()) return "no Wi-Fi here"; var said = new List<string>();
        foreach (var (what, auth, secure) in new[] { ("WPA2", 7, true), ("WPA3", 9, true), ("open", 1, false) }) { var n = new Network("Breakwater check " + what, 0, auth, 4, secure, false, false, ""); int e = WlanSetProfile(handle, card, 0, Profile(n, "not-a-real-key", false, false), null, true, 0, out var why); if (e == 0) WlanDeleteProfile(handle, card, n.Name, 0); said.Add($"{what} {(e == 0 ? "taken" : $"refused ({e}, {why:X})")}"); }
        return string.Join(", ", said);
    });
    /// <summary>What the network gives: the internet, a page to sign in on, or nothing.</summary>
    public static string Reach()
    {
        try { return NetworkInformation.GetInternetConnectionProfile() is not { IsWlanConnectionProfile: true } p ? "Connected" : p.GetNetworkConnectivityLevel() switch { NetworkConnectivityLevel.InternetAccess => "Connected", NetworkConnectivityLevel.ConstrainedInternetAccess => "This network may need a sign-in.", _ => Environment.TickCount64 - since < 8000 ? "Connected" : "Connected, no internet." };      // Windows needs a moment to find out
        }
        catch (COMException) { return "Connected"; }
    }
    public static string? Address() { try { return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(i => i.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211 && i.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up).SelectMany(i => i.GetIPProperties().UnicastAddresses).FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.Address.ToString(); } catch (System.Net.NetworkInformation.NetworkInformationException) { return null; } }
}

/// <summary>A Bluetooth device. Ids holds both of its faces when it speaks classic and low energy.</summary>
record BlueDevice(string Key, string Name, string Kind, bool Connected, bool Paired, string[] Ids)
{ public bool Sound => Kind is "Headphones" or "Earbuds" or "Speakers"; public string Icon => Kind switch { "Earbuds" => "pods", "Headphones" => "phones", "Speakers" => "sound", "Keyboard" => "key", "Mouse" => "mouse", "Phone" => "phone", "Computer" => "screen", "Controller" => "game", _ => "bt" }; }

/// <summary>Bluetooth devices this PC knows, and while someone looks, those nearby.</summary>
static class Blue
{
    static readonly Dictionary<string, DeviceInformation> known = [], near = []; static readonly List<DeviceWatcher> watching = [], seeking = []; static int seek; static readonly Dictionary<string, int> charge = [];
    public static BlueDevice[] All { get; private set; } = []; public static BlueDevice[] Near { get; private set; } = [];
    public static bool Seeking => seeking.Count > 0;
    public static event Action? Changed;
    const string On = "System.Devices.Aep.IsConnected", Box = "System.Devices.Aep.ContainerId", Major = "System.Devices.Aep.Bluetooth.Cod.Major", Minor = "System.Devices.Aep.Bluetooth.Cod.Minor", Look_ = "System.Devices.Aep.Bluetooth.Le.Appearance";
    /// <summary>Follows the paired devices while a drawer or Search shows them.</summary>
    public static void Watch() { if (watching.Count > 0) return; foreach (var s in new[] { BluetoothDevice.GetDeviceSelectorFromPairingState(true), BluetoothLEDevice.GetDeviceSelectorFromPairingState(true) }) Start(s, known, watching); }
    public static void Rest() { Stop(watching); Quit(); }
    /// <summary>Looks for new devices for half a minute.</summary>
    public static async void Seek() { Quit(); near.Clear(); int mine = ++seek; foreach (var s in new[] { BluetoothDevice.GetDeviceSelectorFromPairingState(false), BluetoothLEDevice.GetDeviceSelectorFromPairingState(false) }) Start(s, near, seeking); Tell(); await Task.Delay(30_000); if (mine == seek) Quit(); }
    public static void Quit() { if (seeking.Count == 0) return; seek++; Stop(seeking); Tell(); }
    static void Stop(List<DeviceWatcher> l) { foreach (var w in l) try { if (w.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) w.Stop(); } catch (InvalidOperationException) { } l.Clear(); }
    static void Start(string selector, Dictionary<string, DeviceInformation> into, List<DeviceWatcher> list)
    {
        try
        {
            var w = DeviceInformation.CreateWatcher(selector, [On, Box, Major, Minor, Look_], DeviceInformationKind.AssociationEndpoint); list.Add(w); void Do(Action a) => App.Ui.BeginInvoke(() => { if (list.Contains(w)) { a(); Tell(); } });
            w.Added += (_, d) => Do(() => into[d.Id] = d); w.Updated += (_, u) => Do(() => { if (into.TryGetValue(u.Id, out var d)) d.Update(u); }); w.Removed += (_, u) => Do(() => into.Remove(u.Id)); w.EnumerationCompleted += (_, _) => Do(() => { }); w.Start();
        }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException or ArgumentException) { Log.Error("bluetooth", e); }
    }
    /// <summary>One look at what is connected now, without following it.</summary>
    public static async Task<BlueDevice[]> Here()
    {
        var l = new List<BlueDevice>(); foreach (var s in new[] { BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected), BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected) })
            try { foreach (var d in await DeviceInformation.FindAllAsync(s, [On, Box, Major, Minor, Look_], DeviceInformationKind.AssociationEndpoint)) l.Add(Of(d)); } catch (Exception e) when (e is COMException or UnauthorizedAccessException or ArgumentException) { }
        return [.. Gather(l).Where(d => d.Connected && Guid.TryParse(d.Key, out _))];
    }
    static void Tell() { All = Gather(known.Values.Select(Of)); var have = All.Select(d => d.Key).ToHashSet(); Near = [.. Gather(near.Values.Select(Of)).Where(d => !have.Contains(d.Key))]; Changed?.Invoke(); }
    static BlueDevice Of(DeviceInformation d)
    {
        T? P<T>(string k) where T : struct => d.Properties.TryGetValue(k, out var v) && v is T t ? t : null; string key = P<Guid>(Box)?.ToString() ?? d.Id;
        return new(key, d.Name.Trim(), Kind(d.Name, (int?)P<byte>(Major) ?? P<ushort>(Major) ?? 0, (int?)P<byte>(Minor) ?? P<ushort>(Minor) ?? 0, P<ushort>(Look_) ?? 0), P<bool>(On) == true, d.Pairing.IsPaired, [d.Id]);
    }
    public static string Kind(string name, int major, int minor, int appearance)
    {
        if (major == 4 || appearance >> 6 is 37 or 33) return Recognise.Kind(name, []) is "Earbuds" ? "Earbuds" : minor == 5 || appearance >> 6 == 33 ? "Speakers" : "Headphones";
        if (major == 5) return (minor >> 4) switch { 1 => "Keyboard", 2 => "Mouse", 3 => "Keyboard", _ => minor is 1 or 2 ? "Controller" : "Device" };
        return major switch { 1 => "Computer", 2 => "Phone", _ => appearance switch { 961 => "Keyboard", 962 => "Mouse", 963 or 964 => "Controller", _ => appearance >> 6 == 1 ? "Phone" : "Device" } };
    }
    /// <summary>One row for each thing. Its two faces share a container; the nameless are left out.</summary>
    public static BlueDevice[] Gather(IEnumerable<BlueDevice> raw) => [.. raw.Where(d => d.Name != "").GroupBy(d => d.Key).Select(g => { var best = g.OrderBy(d => d.Kind == "Device").First(); return best with { Connected = g.Any(d => d.Connected), Paired = g.Any(d => d.Paired), Ids = [.. g.SelectMany(d => d.Ids)] }; }).OrderByDescending(d => d.Connected).ThenByDescending(d => d.Sound).ThenBy(d => d.Name)];

    public static int? ChargeOf(BlueDevice d) => d.Connected && charge.TryGetValue(d.Key, out var n) ? n : null;
    public static async void Charges() { bool more = false; foreach (var d in All.Where(d => d.Connected)) if (await Devices.Charge(d.Key) is { } n && (!charge.TryGetValue(d.Key, out var had) || had != n)) { charge[d.Key] = n; more = true; } if (more) Changed?.Invoke(); }

    /// <summary>Asks the sound driver to call the device. It is only connected once Windows shows its sound as there.</summary>
    public static async Task<Reply> Connect(BlueDevice d, bool on)
    {
        if (!Guid.TryParse(d.Key, out var box)) return Reply.Refused; bool There() => Audio.Endpoints.Any(e => e.Container == box && e.Render && e.Active); int asked = await Audio.Call(box, on); if (asked == 0) return Reply.Refused;
        for (int i = 0; i < 60; i++) { if (There() == on) return Reply.Done; await Task.Delay(250); } return Reply.Failed;
    }
    /// <summary>Pairs. When both sides show a number, match is asked whether they are the same.</summary>
    public static async Task<Reply> Pair(BlueDevice d, Func<string, Task<bool>> match, Action<string> type)
    {
        // shortcut: a device that wants a code typed on this PC is left to Windows; add ProvidePin when someone has one.
        foreach (var id in d.Ids)
            try
            {
                var i = await DeviceInformation.CreateFromIdAsync(id); if (i.Pairing.IsPaired) return Reply.Done; if (!i.Pairing.CanPair) continue; var c = i.Pairing.Custom;
                async void Asked(DeviceInformationCustomPairing from, DevicePairingRequestedEventArgs a) { if (a.PairingKind == DevicePairingKinds.ConfirmPinMatch) { var wait = a.GetDeferral(); try { if (await await App.Ui.InvokeAsync(() => match(a.Pin))) a.Accept(); } finally { wait.Complete(); } } else { if (a.PairingKind == DevicePairingKinds.DisplayPin) { var pin = a.Pin; _ = App.Ui.BeginInvoke(() => type(pin)); } a.Accept(); } }
                c.PairingRequested += Asked; try { var r = await c.PairAsync(DevicePairingKinds.ConfirmOnly | DevicePairingKinds.ConfirmPinMatch | DevicePairingKinds.DisplayPin); if (r.Status is DevicePairingResultStatus.Paired or DevicePairingResultStatus.AlreadyPaired) return Reply.Done; if (r.Status is DevicePairingResultStatus.PairingCanceled or DevicePairingResultStatus.RejectedByHandler or DevicePairingResultStatus.ConnectionRejected) return Reply.Refused; } finally { c.PairingRequested -= Asked; }
            }
            catch (Exception e) when (e is COMException or UnauthorizedAccessException or ArgumentException) { Log.Error("pairing", e); }
        return Reply.Failed;
    }
    public static async Task<bool> Remove(BlueDevice d)
    {
        bool ok = false; foreach (var id in d.Ids) try { var r = await (await DeviceInformation.CreateFromIdAsync(id)).Pairing.UnpairAsync(); ok |= r.Status is DeviceUnpairingResultStatus.Unpaired or DeviceUnpairingResultStatus.AlreadyUnpaired; } catch (Exception e) when (e is COMException or UnauthorizedAccessException or ArgumentException) { Log.Error("pairing", e); } return ok;
    }
}

/// <summary>The power mode, as in Windows' own settings, and the power plans under it. Windows has modes only while its Balanced plan is in use.</summary>
static class PowerMode
{
    public static readonly (Guid id, string name)[] All = [(new("961cc777-2547-4f9d-8174-7d86181b8a7a"), "Best power efficiency"), (Guid.Empty, "Balanced"), (new("ded574b5-45a0-4f42-8737-46345c09c238"), "Best performance")];
    static readonly Guid balanced = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    [DllImport("powrprof")] static extern int PowerGetUserConfiguredACPowerMode(out Guid g); [DllImport("powrprof")] static extern int PowerGetUserConfiguredDCPowerMode(out Guid g);
    [DllImport("powrprof")] static extern int PowerSetUserConfiguredACPowerMode(in Guid g); [DllImport("powrprof")] static extern int PowerSetUserConfiguredDCPowerMode(in Guid g);
    [DllImport("powrprof")] static extern int PowerGetActualOverlayScheme(out Guid g); [DllImport("powrprof")] static extern int PowerGetEffectiveOverlayScheme(out Guid g); [DllImport("powrprof")] static extern int PowerSetActiveOverlayScheme(Guid g);
    [DllImport("powrprof")] static extern int PowerGetActiveScheme(nint root, out nint g); [DllImport("powrprof")] static extern int PowerSetActiveScheme(nint root, in Guid g); [DllImport("kernel32")] static extern nint LocalFree(nint p);
    [DllImport("powrprof")] static extern int PowerEnumerate(nint root, nint scheme, nint group, int what, int i, out Guid g, ref int size); [DllImport("powrprof")] static extern int PowerReadFriendlyName(nint root, in Guid scheme, nint group, nint setting, byte[]? name, ref int size);
    static bool Mains => !Native.GetSystemPowerStatus(out var s) || s.Ac != 0;
    /// <summary>Older versions of Windows 11 lack the documented calls; the ones before them do the same for the supply in use.</summary>
    static int Ask(Func<int> documented, Func<int> before) { try { return documented(); } catch (EntryPointNotFoundException) { try { return before(); } catch (EntryPointNotFoundException) { return -1; } } }
    public static Guid Plan { get { if (PowerGetActiveScheme(0, out var p) != 0) return Guid.Empty; var g = Marshal.PtrToStructure<Guid>(p); LocalFree(p); return g; } }
    /// <summary>The chosen mode, or -1 where Windows does not offer the choice.</summary>
    public static int Now { get { if (Plan != balanced) return -1; Guid g = default; return Ask(() => Mains ? PowerGetUserConfiguredACPowerMode(out g) : PowerGetUserConfiguredDCPowerMode(out g), () => PowerGetActualOverlayScheme(out g)) == 0 ? Array.FindIndex(All, m => m.id == g) : -1; } }
    /// <summary>Windows runs another one than was chosen, for heat or to save the battery.</summary>
    public static bool Overruled => Now is >= 0 and var i && PowerGetEffectiveOverlayScheme(out var g) == 0 && g != All[i].id;
    public static bool Set(int i) => Ask(() => Mains ? PowerSetUserConfiguredACPowerMode(All[i].id) : PowerSetUserConfiguredDCPowerMode(All[i].id), () => PowerSetActiveOverlayScheme(All[i].id)) == 0 && Now == i;
    public static (Guid id, string name)[] Plans()
    {
        var l = new List<(Guid, string)>(); for (int i = 0; i < 24; i++) { int n = 16; if (PowerEnumerate(0, 0, 0, 16, i, out var g, ref n) != 0) break; int size = 0; PowerReadFriendlyName(0, g, 0, 0, null, ref size); if (size is <= 2 or > 2048) continue; var b = new byte[size]; if (PowerReadFriendlyName(0, g, 0, 0, b, ref size) == 0) l.Add((g, Encoding.Unicode.GetString(b).TrimEnd('\0'))); } return [.. l];
    }
    public static bool Use(Guid plan) => PowerSetActiveScheme(0, plan) == 0 && Plan == plan;
}
