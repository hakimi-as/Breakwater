using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;
namespace Breakwater;

enum PowerAct { Sleep, Hibernate, ShutDown, Restart, Lock, SwitchUser, SignOut }

/// <summary>The only way Breakwater can end a session. Nothing on the pipe, in a scene, a timer or the tour can reach it.</summary>
interface IPower
{
    /// <summary>False when this PC simply does not have it, so it is left out.</summary>
    bool Offered(PowerAct a);
    /// <summary>Why Windows would refuse it right now, or null.</summary>
    string? Blocked(PowerAct a);
    /// <summary>Asks Windows once. Null means the request was taken, which is not the same as finished.</summary>
    Task<string?> Ask(PowerAct a);
}

/// <summary>Stands in for Windows in every test, probe and throwaway run: it counts and does nothing.</summary>
sealed class DryPower : IPower
{
    public readonly List<PowerAct> Asked = []; public HashSet<PowerAct> Missing = []; public string? Why, Refusal; public Task? Wait;
    public bool Offered(PowerAct a) => !Missing.Contains(a);
    public string? Blocked(PowerAct a) => Why;
    public async Task<string?> Ask(PowerAct a) { Asked.Add(a); Tally.Hit("power.dry"); if (Wait != null) await Wait; return Refusal; }
}

sealed class WindowsPower : IPower
{
    [DllImport("powrprof")] static extern byte GetPwrCapabilities([Out] byte[] caps);
    [DllImport("powrprof", SetLastError = true)] static extern byte SetSuspendState(byte hibernate, byte force, byte noWake);
    [DllImport("user32", SetLastError = true)] static extern bool ExitWindowsEx(uint flags, uint reason);
    [DllImport("user32", SetLastError = true)] static extern bool LockWorkStation();
    [DllImport("user32")] static extern int GetSystemMetrics(int i);
    [DllImport("wtsapi32", SetLastError = true)] static extern bool WTSDisconnectSession(nint server, int session, bool wait);
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Privilege { public int Count; public long Luid; public int Attributes; }
    [DllImport("advapi32", SetLastError = true)] static extern bool OpenProcessToken(nint p, uint access, out nint token);
    [DllImport("advapi32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool LookupPrivilegeValueW(string? sys, string name, out long luid);
    [DllImport("advapi32", SetLastError = true)] static extern bool AdjustTokenPrivileges(nint t, bool none, in Privilege want, int n, out Privilege was, out int got);
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);

    /// <summary>Offsets inside SYSTEM_POWER_CAPABILITIES.</summary>
    const int S1 = 3, S2 = 4, S3 = 5, S4 = 6, HiberFile = 8, ModernStandby = 20;
    static byte[] Caps() { var c = new byte[76]; return GetPwrCapabilities(c) != 0 ? c : new byte[76]; }
    public static bool Offers(PowerAct a, byte[] c) => a switch { PowerAct.Hibernate => c[S4] != 0 && c[HiberFile] != 0, PowerAct.Sleep => (c[S1] | c[S2] | c[S3] | c[ModernStandby]) != 0, _ => true };
    public bool Offered(PowerAct a) => Offers(a, Caps());
    /// <summary>The one Windows call each action makes. No force flag is ever among them.</summary>
    public static (string call, uint flag) Plan(PowerAct a) => a switch { PowerAct.Sleep => ("suspend", 0), PowerAct.Hibernate => ("suspend", 1), PowerAct.ShutDown => ("exit", 8), PowerAct.Restart => ("exit", 2), PowerAct.SignOut => ("exit", 0), PowerAct.Lock => ("lock", 0), _ => ("disconnect", 0) };

    static bool Set(RegistryKey root, string key, string name) { try { using var k = root.OpenSubKey(key); return k?.GetValue(name) is int v && v != 0; } catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException) { return false; } }
    const string Policies = @"Software\Microsoft\Windows\CurrentVersion\Policies\";
    static bool Policy(string group, string name) => Set(Registry.CurrentUser, Policies + group, name) || Set(Registry.LocalMachine, Policies + group, name);
    /// <summary>What a managed PC hides in Windows' own Start menu.</summary>
    static bool Hidden(string name) => Set(Registry.LocalMachine, @"SOFTWARE\Microsoft\PolicyManager\current\device\Start", name);
    static bool SleepForbidden { get { try { using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Power\PowerSettings\abfc2519-3608-4c2a-94ea-171b0ed546ab"); return k?.GetValue(Native.GetSystemPowerStatus(out var p) && p.Ac == 1 ? "ACSettingIndex" : "DCSettingIndex") is 0; } catch (System.Security.SecurityException) { return false; } } }
    const string Managed = "Your organisation has turned this off.";
    public string? Blocked(PowerAct a)
    {
        bool remote = GetSystemMetrics(0x1000) != 0;
        return a switch
        {
            PowerAct.Sleep when !Offered(a) => "This PC does not offer sleep.",
            PowerAct.Hibernate when !Offered(a) => "Hibernation is not turned on.",
            PowerAct.Sleep or PowerAct.Hibernate when remote => "You are connected remotely. Use the PC itself.",
            PowerAct.Sleep when SleepForbidden || Hidden("HideSleep") => Managed,
            PowerAct.Hibernate when Hidden("HideHibernate") => Managed,
            PowerAct.ShutDown when Policy("Explorer", "NoClose") || Hidden("HideShutDown") => Managed,
            PowerAct.Restart when Policy("Explorer", "NoClose") || Hidden("HideRestart") => Managed,
            PowerAct.ShutDown or PowerAct.Restart or PowerAct.Sleep or PowerAct.Hibernate when !Holds() => "This account may not do that on this PC.",
            PowerAct.Lock when Policy("System", "DisableLockWorkstation") || Hidden("HideLock") => Managed,
            PowerAct.SwitchUser when remote || Policy("System", "HideFastUserSwitching") || Hidden("HideSwitchAccount") => "Not available here. Press Ctrl+Alt+Delete to see what is.",
            PowerAct.SignOut when Policy("Explorer", "NoLogoff") || Hidden("HideSignOut") => Managed,
            _ => null
        };
    }
    static nint Token() => OpenProcessToken(-1, 0x28, out var t) ? t : 0;
    static bool Holds()
    {
        // Turning on what is already held changes nothing, and is put back at once.
        var t = Token(); if (t == 0) return false;
        try { return With(t, () => true); } finally { CloseHandle(t); }
    }
    static bool With(nint token, Func<bool> act)
    {
        if (!LookupPrivilegeValueW(null, "SeShutdownPrivilege", out var id)) return false;
        if (!AdjustTokenPrivileges(token, false, new() { Count = 1, Luid = id, Attributes = 2 }, Marshal.SizeOf<Privilege>(), out var was, out _) || Marshal.GetLastWin32Error() == 1300) return false;
        try { return act(); } finally { if (was.Count > 0) AdjustTokenPrivileges(token, false, was, Marshal.SizeOf<Privilege>(), out _, out _); }
    }
    public Task<string?> Ask(PowerAct a) => Task.Run(() =>
    {
        if (Blocked(a) is { } why) return why;                                    // things may have changed since the menu opened
        int error = 0; bool Did(bool ok) { if (!ok) error = Marshal.GetLastWin32Error(); return ok; }
        const uint planned = 0x80000000;
        var (call, flag) = Plan(a); bool Go() => Did(call switch { "suspend" => SetSuspendState((byte)flag, 0, 0) != 0, "exit" => ExitWindowsEx(flag, planned), "lock" => LockWorkStation(), _ => WTSDisconnectSession(0, -1, false) });
        bool ok = a is PowerAct.Lock or PowerAct.SwitchUser or PowerAct.SignOut ? Go() : Privileged();
        return ok ? null : error == 0 ? "This account may not do that on this PC." : new Win32Exception(error).Message;
        bool Privileged()
        {
            var t = Token(); if (t == 0) return false;
            try { return With(t, Go); } finally { CloseHandle(t); }
        }
    });
}

enum Layer { Start, Account, Power, Confirm, Pending }

/// <summary>Start, then Account or Power, then a question, then waiting. Pure rules, so they can be tested without Windows.</summary>
sealed class PowerFlow(IPower os)
{
    public Layer At { get; private set; } public PowerAct? Act { get; private set; } public string? Error { get; private set; } Layer from;
    /// <summary>True from the moment a key or button went down until it comes up, whenever the layer changed under it.</summary>
    public bool Held { get; private set; }
    public event Action? Changed;
    public IPower Os => os;
    public static bool Asks(PowerAct a) => a is PowerAct.ShutDown or PowerAct.Restart or PowerAct.SignOut;
    public static string Name(PowerAct a) => a switch { PowerAct.ShutDown => "Shut down", PowerAct.SwitchUser => "Switch user", PowerAct.SignOut => "Sign out", _ => a.ToString() };
    public static string Glyph(PowerAct a) => a switch { PowerAct.Sleep => "sleep", PowerAct.Hibernate => "hibernate", PowerAct.ShutDown => "power", PowerAct.Restart => "restart", PowerAct.Lock => "lock", PowerAct.SwitchUser => "switch", _ => "out" };
    public static PowerAct[] In(Layer l) => l == Layer.Account ? [PowerAct.SwitchUser, PowerAct.SignOut] : [PowerAct.Sleep, PowerAct.Hibernate, PowerAct.ShutDown, PowerAct.Restart];
    public PowerAct[] Items(Layer l) => [.. In(l).Where(a => a != PowerAct.Hibernate || os.Offered(a))];

    void Go(Layer l, bool keyDown) { At = l; Held = keyDown; Changed?.Invoke(); }
    /// <summary>Opens a menu, with one item lit when search asked for it. Never does anything else.</summary>
    public void Open(Layer l, PowerAct? lit = null, bool keyDown = false) { if (At == Layer.Pending) return; Act = lit; Error = null; Go(l, keyDown); }
    public void Release() => Held = false;
    public bool Takes(bool repeat) { if (!repeat) Held = false; return !Held && At != Layer.Pending; }
    /// <summary>A deliberate press on an item. Things that end the session stop at a question first.</summary>
    public async Task Choose(PowerAct a, bool keyDown = false)
    {
        if (At == Layer.Pending || Held) return; Error = null;
        if (os.Blocked(a) is { } why) { Act = a; Error = why; Changed?.Invoke(); return; }
        from = In(Layer.Account).Contains(a) ? Layer.Account : a == PowerAct.Lock ? Layer.Start : Layer.Power; Act = a;
        if (Asks(a)) { Go(Layer.Confirm, keyDown); return; }
        await Send();
    }
    public async Task Confirm() { if (At == Layer.Confirm && !Held && Act != null) await Send(); }
    async Task Send()
    {
        var a = Act!.Value; Go(Layer.Pending, false); string? why; try { why = await os.Ask(a); } catch (Exception e) { Log.Error("power", e); why = "Windows did not answer."; }
        if (At != Layer.Pending || Act != a) return;
        if (why != null) { Error = why; Go(Asks(a) ? Layer.Confirm : from, false); }
        else if (!Asks(a)) { Act = null; Go(Layer.Start, false); Sent?.Invoke(); }
    }
    /// <summary>Windows took something that does not end the session: lock, sleep, switch.</summary>
    public event Action? Sent;
    /// <summary>Another app kept Windows from ending the session, or nothing came of it.</summary>
    public void Stopped() { if (At != Layer.Pending) return; Error = "Windows is still here. An app may be waiting for you to save."; Go(from, false); }
    /// <summary>One layer back. False when there is nothing left to go back to.</summary>
    public bool Back() { switch (At) { case Layer.Confirm: Error = null; Go(from, false); return true; case Layer.Account or Layer.Power: Error = null; Go(Layer.Start, false); return true; case Layer.Pending: return true; default: return false; } }
    public void Reset() { if (At == Layer.Pending && Act is { } a && Asks(a)) return; At = Layer.Start; Act = null; Error = null; Held = false; }
}

/// <summary>Who is signed in, as Windows shows it. An e-mail address is never shown.</summary>
static class Account
{
    [DllImport("netapi32", CharSet = CharSet.Unicode)] static extern int NetUserGetInfo(string? server, string user, int level, out nint buf);
    [DllImport("netapi32")] static extern int NetApiBufferFree(nint p);
    public static readonly string Name = Read(); public static string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpper(w[0])).Take(2)) is { Length: 2 } two ? two : Name[..Math.Min(2, Name.Length)].ToUpper();
    static string Read()
    {
        string? full = null;
        try { if (NetUserGetInfo(null, Environment.UserName, 10, out var p) == 0) try { full = Marshal.PtrToStringUni(Marshal.ReadIntPtr(p, 3 * nint.Size)); } finally { NetApiBufferFree(p); } } catch (DllNotFoundException) { }
        return Shown(full, Environment.UserName);
    }
    public static string Shown(string? full, string user) => new[] { full, user.Split('@')[0] }.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s) && !s.Contains('@'))?.Trim() ?? "You";
    public static string? Picture()
    {
        try { using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + WindowsIdentity.GetCurrent().User); return k?.GetValue("Image96") as string is { } f && File.Exists(f) ? f : null; }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException) { return null; }
    }
}
