using System.Runtime.InteropServices;
using static Breakwater.Desktop;
namespace Breakwater;

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    void EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection list);
    [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d);
    [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice d);
    void RegisterEndpointNotificationCallback(IMMNotificationClient c); void UnregisterEndpointNotificationCallback(IMMNotificationClient c);
}
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection { void GetCount(out uint n); void Item(uint i, out IMMDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice { [PreserveSig] int Activate(in Guid iid, int ctx, nint p, [MarshalAs(UnmanagedType.IUnknown)] out object o); void OpenPropertyStore(int access, out IPropertyStore s); void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); void GetState(out int s); }
[ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMNotificationClient
{
    void OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, int state); void OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id); void OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
    void OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string? id); void OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PropKey k);
}
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume
{
    void RegisterControlChangeNotify(IAudioEndpointVolumeCallback c); void UnregisterControlChangeNotify(IAudioEndpointVolumeCallback c); void GetChannelCount(out uint n);
    void SetMasterVolumeLevel(float db, in Guid ctx); [PreserveSig] int SetMasterVolumeLevelScalar(float v, in Guid ctx); void GetMasterVolumeLevel(out float db); [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
    void a(); void b(); void c(); void d(); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, in Guid ctx); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
}
[ComImport, Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolumeCallback { void OnNotify(nint data); }
[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionManager2 { void a(); void b(); void GetSessionEnumerator(out IAudioSessionEnumerator e); void RegisterSessionNotification(IAudioSessionNotification n); void UnregisterSessionNotification(IAudioSessionNotification n); }
[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionEnumerator { void GetCount(out int n); void GetSession(int i, out IAudioSessionControl2 s); }
[ComImport, Guid("641DD20B-4D41-49CC-ABA3-174B9477BB08"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionNotification { void OnSessionCreated(nint s); }
[ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionControl2
{
    [PreserveSig] int GetState(out int s); [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string n); void a(); void b(); void c(); void d(); void e();
    void RegisterAudioSessionNotification(IAudioSessionEvents c); void UnregisterAudioSessionNotification(IAudioSessionEvents c);
    void GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id); void GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
    [PreserveSig] int GetProcessId(out uint pid); [PreserveSig] int IsSystemSoundsSession();
}
[ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISimpleAudioVolume { [PreserveSig] int SetMasterVolume(float v, in Guid ctx); [PreserveSig] int GetMasterVolume(out float v); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, in Guid ctx); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
[ComImport, Guid("24918ACC-64B3-37C1-8CA9-74A66E9957A8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionEvents
{
    void OnDisplayNameChanged(nint n, in Guid c); void OnIconPathChanged(nint n, in Guid c); void OnSimpleVolumeChanged(float v, [MarshalAs(UnmanagedType.Bool)] bool m, in Guid c); void OnChannelVolumeChanged(uint n, nint v, uint c, in Guid g);
    void OnGroupingParamChanged(in Guid g, in Guid c); void OnStateChanged(int s); void OnSessionDisconnected(int r);
}

[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float v); }
/// <summary>The interface behind Windows' own sound settings. Microsoft does not document it, so every use is checked against what Windows says afterwards.</summary>
[ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicyConfig { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role); }
[ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDeviceTopology { void GetConnectorCount(out int n); [PreserveSig] int GetConnector(int i, out IConnector c); }
[ComImport, Guid("9C2C4058-23F5-41DE-877A-DF3AF236A09E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IConnector { void a(); void b(); void c(); void d(); void e(); void f(); void g(); [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string id); }
[StructLayout(LayoutKind.Sequential)] struct KsKey { public Guid Set; public int Id, Flags; }
[ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IKsControl { [PreserveSig] int KsProperty(ref KsKey p, int size, nint data, int length, out int got); }

[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioClient { [PreserveSig] int Initialize(int mode, int flags, long buffer, long period, nint format, nint session); void a(); void b(); void c(); void d(); [PreserveSig] int GetMixFormat(out nint format); void e(); [PreserveSig] int Start(); [PreserveSig] int Stop(); }

/// <summary>What Windows last confirmed about one control.</summary>
record Reading(bool Ok, string Target, string Name, double Value, bool Muted, long Revision, string? Reason = null)
{ public static Reading Off(string why) => new(false, "", "", 0, false, 0, why); }

record Endpoint(string Id, string Name, bool Render, int State, int Form, Guid Container, string Bus, bool Default, bool Calls, bool System = false)
{ public bool Active => State == 1; }
record Session(string Key, uint Pid, string? Exe, string Name, double Volume, bool Muted, bool Playing, bool System);

/// <summary>Core Audio. Every call happens on one background thread; the interface sees only immutable snapshots.</summary>
static class Audio
{
    static readonly Worker work = new("audio"); static readonly Guid Us = new("7d1f3f0e-5c0b-4a7e-9a36-1b1de0a0c0a8");
    static IMMDeviceEnumerator? all; static readonly Events events = new(); static long revision;
    static (string id, IAudioEndpointVolume vol)? render, capture;
    static IAudioSessionManager2? manager, ears; static readonly Dictionary<string, (IAudioSessionControl2 c, ISimpleAudioVolume v)> live = [];
    public static Reading Output { get; private set; } = Reading.Off("Reading Windows audio…");
    public static Reading Mic { get; private set; } = Reading.Off("Reading Windows audio…");
    public static Endpoint[] Endpoints { get; private set; } = [];
    public static Session[] Sessions { get; private set; } = [];
    /// <summary>The output before this one, while it is still there to go back to.</summary>
    public static Endpoint? Previous => Endpoints.FirstOrDefault(e => e.Id == before && e.Active && !e.Default); static string? before;
    /// <summary>Programs that have the default microphone open now.</summary>
    public static string[] Talkers { get; private set; } = [];
    public static event Action? Changed;

    /// <summary>True once Windows has answered: from then on an empty list means there is nothing.</summary>
    public static bool Listed { get; private set; }

    public static void Start() => work.Post(() => Connect(0));
    /// <summary>Also the way back when the Windows audio service was restarted: everything held from before is dead then.</summary>
    static void Connect(int tries)
    {
        try
        {
            try { all?.UnregisterEndpointNotificationCallback(events); Release(); } catch (COMException) { } all = null; render = capture = null; manager = ears = null; live.Clear();
            var e = (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new("BCDE0395-E52F-467C-8E3D-C4579291692E"))!)!;
            e.RegisterEndpointNotificationCallback(events); all = e;     // subscribe first, then read
            Bind(); List(); if (tries > 0) Devices.Trace("audio service is back");
        }
        catch (COMException x) { if (tries == 0) { Log.Error("audio", x); Devices.Trace("audio service lost"); } if (tries < 40) Task.Delay(Math.Min(500 << Math.Min(tries, 4), 5000)).ContinueWith(_ => work.Post(() => Connect(tries + 1))); }
    }
    static void Try(Action read) { if (all == null) return; try { read(); } catch (COMException) { Connect(1); } }
    public static void Stop() { var done = work.Run(() => { try { all?.UnregisterEndpointNotificationCallback(events); } catch (COMException) { } Release(); return 0; }); done.Wait(500); }
    public static void Refresh() => work.Post(() => Connect(0));

    static void Release()
    {
        try { render?.vol.UnregisterControlChangeNotify(events.Output); capture?.vol.UnregisterControlChangeNotify(events.Mic); } catch (COMException) { }
        render = capture = null; DropSessions();
        if (manager != null) try { manager.UnregisterSessionNotification(events); } catch (COMException) { }
        if (ears != null) try { ears.UnregisterSessionNotification(events); } catch (COMException) { }
        manager = ears = null;
    }
    static void DropSessions() { foreach (var (c, _) in live.Values) try { c.UnregisterAudioSessionNotification(events); } catch (COMException) { } live.Clear(); }
    static void Bind()
    {
        Release();
        (string, IAudioEndpointVolume)? Open(int flow, IAudioEndpointVolumeCallback cb, out IMMDevice? dev)
        {
            dev = null;
            if (all!.GetDefaultAudioEndpoint(flow, 1, out var d) < 0) return null;           // eMultimedia
            d.GetId(out var id); if (d.Activate(typeof(IAudioEndpointVolume).GUID, 23, 0, out var o) < 0) return null;
            var v = (IAudioEndpointVolume)o; v.RegisterControlChangeNotify(cb); dev = d; return (id, v);
        }
        render = Open(0, events.Output, out var rd); capture = Open(1, events.Mic, out var cd);
        if (rd != null && rd.Activate(typeof(IAudioSessionManager2).GUID, 23, 0, out var m) >= 0) { manager = (IAudioSessionManager2)m; manager.RegisterSessionNotification(events); }
        if (cd != null && cd.Activate(typeof(IAudioSessionManager2).GUID, 23, 0, out var x) >= 0) { ears = (IAudioSessionManager2)x; ears.RegisterSessionNotification(events); }
        ReadVolumes(); ReadSessions();
    }
    static void ReadVolumes()
    {
        Reading Get((string id, IAudioEndpointVolume vol)? e, string none)
        {
            if (e is not { } x) return Reading.Off(none);
            if (x.vol.GetMasterVolumeLevelScalar(out var v) < 0 || x.vol.GetMute(out var m) < 0) return Reading.Off("The device stopped answering.");
            return new(true, x.id, NameOf(x.id), v, m, ++revision);
        }
        var o = Get(render, "Windows has no audio output."); var i = Get(capture, "Windows has no microphone.");
        Publish(() => { Output = o; Mic = i; });
    }
    static readonly Dictionary<string, string> names = [];
    static string NameOf(string id) { if (names.TryGetValue(id, out var n)) return n; if (all!.GetDevice(id, out var d) < 0) return "Audio device"; return names[id] = Describe(d, "", "", "").Name; }
    static Endpoint Describe(IMMDevice d, string def, string calls, string system)
    {
        d.GetId(out var id); d.GetState(out var state); d.OpenPropertyStore(0, out var s);
        try
        {
            return new(id, Read(s, new(new("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 14)) as string ?? "Audio device", !id.StartsWith("{0.0.1."), state, (int)(Read(s, new(new("1DA5D803-D492-4EDD-8C23-E0C0FFEE7F0E"), 0)) as uint? ?? 10),
                Read(s, new(new("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C"), 2)) as Guid? ?? Guid.Empty, Read(s, new(new("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 24)) as string ?? "", id == def, id == calls, id == system);
        }
        finally { Marshal.ReleaseComObject(s); }
    }
    static void List()
    {
        string Def(int flow, int role) { if (all!.GetDefaultAudioEndpoint(flow, role, out var d) < 0) return ""; d.GetId(out var id); return id; }
        var list = new List<Endpoint>(); names.Clear();
        for (int flow = 0; flow < 2; flow++)
        {
            string def = Def(flow, 1), calls = Def(flow, 2), system = Def(flow, 0);
            all!.EnumAudioEndpoints(flow, 1 | 8, out var c); c.GetCount(out var n);          // active and unplugged
            for (uint i = 0; i < n; i++) { c.Item(i, out var d); var e = Describe(d, def, calls, system); names[e.Id] = e.Name; list.Add(e); }
        }
        var found = list.ToArray(); Publish(() => { Listed = true; if (Endpoints.FirstOrDefault(e => e.Render && e.Default) is { } old && found.FirstOrDefault(e => e.Render && e.Default) is { } now && now.Id != old.Id) before = old.Id; if (!found.SequenceEqual(Endpoints)) Endpoints = found; });      // the same list keeps its reference, so nobody looks twice
    }
    static void ReadSessions()
    {
        DropSessions(); var talk = new List<string>();
        if (ears != null) { ears.GetSessionEnumerator(out var q); q.GetCount(out var m); for (int i = 0; i < m; i++) try { q.GetSession(i, out var c); c.GetSessionInstanceIdentifier(out var key); if (!live.TryAdd(key, (c, (ISimpleAudioVolume)c))) continue; c.RegisterAudioSessionNotification(events); if (c.GetState(out var st) >= 0 && st == 1 && c.IsSystemSoundsSession() != 0 && c.GetProcessId(out var pid) >= 0 && pid != Environment.ProcessId && Native.Process(pid).path is { } exe) talk.Add(exe); } catch (Exception x) when (x is COMException or InvalidCastException) { } }
        var using_ = talk.Distinct().ToArray(); if (manager == null) { Publish(() => { Sessions = []; Talkers = using_; }); return; }
        var list = new List<Session>();
        manager.GetSessionEnumerator(out var e); e.GetCount(out var n);
        for (int i = 0; i < n; i++)
            try
            {
                e.GetSession(i, out var c); if (c.GetState(out var st) < 0 || st == 2) continue;
                c.GetProcessId(out var pid); bool sys = c.IsSystemSoundsSession() == 0; c.GetSessionInstanceIdentifier(out var key);
                var v = (ISimpleAudioVolume)c; v.GetMasterVolume(out var vol); v.GetMute(out var m); c.GetDisplayName(out var name);
                var exe = sys ? null : Native.Process(pid).path;
                if (!live.TryAdd(key, (c, v))) continue;
                c.RegisterAudioSessionNotification(events);
                list.Add(new(key, pid, exe, sys ? "System sounds" : string.IsNullOrEmpty(name) || name[0] == '@' ? Path.GetFileNameWithoutExtension(exe) ?? "App" : name, vol, m, st == 1, sys));
            }
            catch (Exception x) when (x is COMException or InvalidCastException) { }
        var found = list.ToArray(); Publish(() => { Sessions = found; Talkers = using_; });
    }
    static void Publish(Action set) => App.Ui.BeginInvoke(() => { set(); Changed?.Invoke(); });

    // ------------------------------------------------------------ commands carry the endpoint they were meant for
    public static Task<bool> SetVolume(bool mic, string target, double v) => work.Run(() =>
    {
        var e = mic ? capture : render;
        if (e is not { } x || x.id != target) return false;                                  // the device changed underneath: never write to its replacement
        return x.vol.SetMasterVolumeLevelScalar((float)Math.Clamp(v, 0, 1), Us) >= 0;
    });
    public static Task<bool> SetMute(bool mic, string target, bool on) => work.Run(() => (mic ? capture : render) is { } x && x.id == target && x.vol.SetMute(on, Us) >= 0);
    /// <summary>Makes this the output or microphone for everything. True only once Windows names it as the default.</summary>
    public static Task<bool> Use(Endpoint e) => work.Run(() =>
    {
        if (all == null) return false; var p = (IPolicyConfig)Activator.CreateInstance(Type.GetTypeFromCLSID(new("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9"))!)!; bool ok = true;
        try { for (int role = 0; role < 3; role++) ok &= p.SetDefaultEndpoint(e.Id, role) >= 0; } finally { Marshal.ReleaseComObject(p); }
        if (!ok || all.GetDefaultAudioEndpoint(e.Render ? 0 : 1, 1, out var d) < 0) return false; d.GetId(out var id); return id == e.Id;
    });
    /// <summary>Asks the Bluetooth sound driver to call the device in this container, or to let it go. Says how many of its endpoints took the request, which is not yet a connection.</summary>
    public static Task<int> Call(Guid container, bool on) => work.Run(() =>
    {
        int took = 0; if (all == null) return 0; all.EnumAudioEndpoints(2, 1 | 8, out var list); list.GetCount(out var n);
        for (uint i = 0; i < n; i++)
            try
            {
                list.Item(i, out var d); if (Describe(d, "", "", "").Container != container || d.Activate(typeof(IDeviceTopology).GUID, 23, 0, out var t) < 0 || ((IDeviceTopology)t).GetConnector(0, out var c) < 0 || c.GetDeviceIdConnectedTo(out var id) < 0) continue;
                if (all.GetDevice(id, out var driver) < 0 || driver.Activate(typeof(IKsControl).GUID, 23, 0, out var k) < 0) continue; var key = new KsKey { Set = new("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"), Id = on ? 0 : 1, Flags = 1 }; if (((IKsControl)k).KsProperty(ref key, 24, 0, 0, out _) >= 0) took++;
            }
            catch (Exception x) when (x is COMException or InvalidCastException) { }
        return took;
    });
    /// <summary>How loud the microphone hears now. It only moves while some app listens, or while the user has asked for a test.</summary>
    public static Task<double> Hearing(bool calls = false) => work.Run(() => { if (all == null || all.GetDefaultAudioEndpoint(1, calls ? 2 : 1, out var d) < 0 || d.Activate(typeof(IAudioMeterInformation).GUID, 23, 0, out var o) < 0) return 0; var m = (IAudioMeterInformation)o; try { return m.GetPeakValue(out var v) < 0 ? 0 : (double)v; } finally { Marshal.ReleaseComObject(m); } });
    static IAudioClient? test;
    /// <summary>Opens the microphone so that its level moves, and only because the user pressed Test. What it hears is never read, kept or sent. 0 once it listens, otherwise what Windows said.</summary>
    public static Task<int> Listen(bool on, bool calls = false) => work.Run(() =>
    {
        if (test != null) { try { test.Stop(); } catch (COMException) { } Marshal.FinalReleaseComObject(test); test = null; } if (!on) return 0; if (all == null) return -1;
        int r = all.GetDefaultAudioEndpoint(1, calls ? 2 : 1, out var d); if (r < 0 || (r = d.Activate(typeof(IAudioClient).GUID, 23, 0, out var o)) < 0) return r; var c = (IAudioClient)o; nint f = 0;
        try { if ((r = c.GetMixFormat(out f)) < 0 || (r = c.Initialize(0, 0, 2_000_000, 0, f, 0)) < 0 || (r = c.Start()) < 0) return r; test = c; return 0; } finally { Marshal.FreeCoTaskMem(f); if (test == null) Marshal.FinalReleaseComObject(c); }
    });
    /// <summary>Two soft notes, made here, on the output Windows uses for sound.</summary>
    public static void Chime()
    {
        const int rate = 44100, n = rate * 9 / 10; var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(n * 2);
        for (int i = 0; i < n; i++) { double t = i / (double)rate, v = 0; foreach (var (at, hz) in new[] { (0.0, 523.25), (.22, 783.99) }) if (t >= at) v += Math.Sin((t - at) * hz * Math.Tau) * Math.Min(1, (t - at) * 200) * Math.Exp(-(t - at) * 6); w.Write((short)(v * 6500 * Math.Min(1, (n - i) / 900.0))); }
        m.Position = 0; new System.Media.SoundPlayer(m).Play();
    }
    public static Task<bool> SetSession(string key, double? v, bool? mute) => work.Run(() =>
        live.TryGetValue(key, out var s) && (v is not { } n || s.v.SetMasterVolume((float)Math.Clamp(n, 0, 1), Us) >= 0) && (mute is not { } m || s.v.SetMute(m, Us) >= 0));
    /// <summary>The sessions of one app; more than one means the choice is the user's.</summary>
    public static Session[] SessionsOf(string? exe) => exe == null ? [] : [.. Sessions.Where(s => exe.Equals(s.Exe, StringComparison.OrdinalIgnoreCase))];

    static int queued;
    [ComVisible(true)]
    sealed class Events : IMMNotificationClient, IAudioSessionNotification, IAudioSessionEvents
    {
        public readonly VolumeEvents Output = new(), Mic = new();
        /// <summary>Bursts become one re-read.</summary>
        static void Again(int what) { if ((Interlocked.Or(ref queued, what) & what) == 0) Task.Delay(40).ContinueWith(_ => work.Post(() => { Interlocked.And(ref queued, ~what); Try(what == 1 ? () => { Bind(); List(); } : ReadSessions); })); }
        public void OnDeviceStateChanged(string id, int state) => Again(1); public void OnDeviceAdded(string id) => Again(1); public void OnDeviceRemoved(string id) => Again(1);
        public void OnDefaultDeviceChanged(int flow, int role, string? id) => Again(1);
        public void OnPropertyValueChanged(string id, PropKey k) { if (k.Id == 14) Again(1); }
        public void OnSessionCreated(nint s) => Again(2);
        public void OnDisplayNameChanged(nint n, in Guid c) { } public void OnIconPathChanged(nint n, in Guid c) { } public void OnChannelVolumeChanged(uint n, nint v, uint c, in Guid g) { } public void OnGroupingParamChanged(in Guid g, in Guid c) { }
        public void OnSimpleVolumeChanged(float v, bool m, in Guid c) => Again(2); public void OnStateChanged(int s) => Again(2); public void OnSessionDisconnected(int r) => Again(2);
    }
    [ComVisible(true)] sealed class VolumeEvents : IAudioEndpointVolumeCallback { public void OnNotify(nint data) => work.Post(() => Try(ReadVolumes)); }
}
