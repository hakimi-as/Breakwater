using System.Windows.Media;
namespace Breakwater;

/// <summary>A damped spring solved exactly, so any frame rate gives the same path and a reversal keeps its velocity.</summary>
struct Spring
{
    public double X, V, Target;
    public Spring(double x) { X = Target = x; }
    public readonly bool Settled => X == Target && V == 0;
    /// <summary>Advances by dt seconds; returns true while still moving.</summary>
    public bool Step(double dt, double omega, double zeta = 1, double rest = 0.0005)
    {
        if (Settled) return false;
        double e = X - Target;
        if (zeta < 1)
        {
            double wd = omega * Math.Sqrt(1 - zeta * zeta), k = Math.Exp(-zeta * omega * dt), c = Math.Cos(wd * dt), s = Math.Sin(wd * dt), b = (V + zeta * omega * e) / wd;
            X = Target + k * (e * c + b * s);
            V = k * (V * c - (omega * omega * e + zeta * omega * V) / wd * s);
        }
        else
        {
            double k = Math.Exp(-omega * dt), b = V + omega * e;
            X = Target + (e + b * dt) * k;
            V = (V - omega * b * dt) * k;
        }
        if (Math.Abs(X - Target) < rest && Math.Abs(V) < rest * 40) Snap(Target);
        return !Settled;
    }
    public void Snap(double x) { X = Target = x; V = 0; }
}

/// <summary>One frame clock for everything. It runs only while something moves.</summary>
static class Frame
{
    static readonly List<Func<double, double, bool>> live = [];
    static TimeSpan last; static bool on;
    /// <summary>Seconds on the frame clock, valid inside a step.</summary>
    public static double Now { get; private set; }
    public static bool Running => on;
    public static long Count { get; private set; }
    /// <summary>step(dt, now) is called every displayed frame until it returns false. Adding twice is harmless.</summary>
    public static void Run(Func<double, double, bool> step)
    {
        if (!live.Contains(step)) live.Add(step);
        if (on) return;
        on = true; last = TimeSpan.MinValue;
        CompositionTarget.Rendering += Tick;
    }
    static void Tick(object? s, EventArgs e)
    {
        var t = ((RenderingEventArgs)e).RenderingTime;
        if (t == last) return;                                                        // WPF can raise it twice for one frame
        double dt = last == TimeSpan.MinValue ? 1 / 120.0 : Math.Clamp((t - last).TotalSeconds, 0, 0.06);   // a stale clock after sleep is not a jump
        last = t; Now = t.TotalSeconds; Count++;
        foreach (var f in live.ToArray())
        {
            bool more;
            try { more = f(dt, Now); } catch (Exception x) { Log.Error("frame", x); more = false; }
            if (!more) live.Remove(f);
        }
        if (live.Count == 0) { CompositionTarget.Rendering -= Tick; on = false; }
    }
}

/// <summary>The magnifying row. Pure arithmetic on resting slots, ported from the reference; everything is in DIPs.</summary>
static class Lens
{
    /// <summary>In icon sides: between two icons, and from an end of the shelf to the first one.</summary>
    public const double Air = 10 / 48.0, Pad = 14 / 48.0, Pitch = 1 + Air, Ends = 2 * Pad + Air, Influence = 2.18;
    public static double Weight(double i, double pivot)
    {
        double distance = Math.Abs(i - pivot);
        return distance >= Influence ? 0 : .5 + .5 * Math.Cos(Math.PI * (distance / Influence));
    }

    /// <summary>Lays the row out around pivot. x receives icon centres from the row's left edge, s the scales. A divider stands before index 1, after the Windows tile, and before index gap, the bin.</summary>
    public static double Arrange(double u, double pivot, double spread, double mag, int gap, ReadOnlySpan<double> grow, Span<double> x, Span<double> s)
    {
        double total = u * Pad;
        for (int i = 0; i < x.Length; i++)
        {
            s[i] = spread == 0 ? 1 : 1 + mag * Weight(i, pivot) * spread;
            if (i == 1 || i == gap) total += u * Air;
            x[i] = total + s[i] * u * grow[i] / 2;
            total += u * (s[i] + Air) * grow[i];
        }
        return total + u * (Pad - Air);
    }

    /// <summary>Finds the pivot that keeps the point under the cursor where it is while the row widens.</summary>
    public static (double pivot, double total) Solve(double u, double axis, double center, double spread, double mag, int gap, ReadOnlySpan<double> grow, Span<double> x, Span<double> s)
    {
        int n = x.Length; double pivot = Math.Clamp((axis - center) / (u * Pitch) + (n - 1) / 2.0, 0, n - 1), total = Arrange(u, pivot, spread, mag, gap, grow, x, s);
        if (n < 2) return (pivot, total);
        for (int j = 0; j < 6; j++)
        {
            int a = Math.Min(n - 2, (int)pivot);
            double at = x[a] + (x[a + 1] - x[a]) * (pivot - a);
            double next = Math.Clamp(pivot + (axis - center + total / 2 - at) / (u * Pitch) * .68, 0, n - 1);
            if (next == pivot) break;
            pivot = next;
            if (spread == 0) continue; // The pivot still tracks the pointer, but all scales stay at one.
            total = Arrange(u, pivot, spread, mag, gap, grow, x, s);
        }
        return (pivot, total);
    }
}

static class M
{
    public static double Clamp(double x, double a = 0, double b = 1) => Math.Max(a, Math.Min(x, b));
    public static double Mix(double a, double b, double t) => a + (b - a) * t;
    public static double Ease(double t) => t * t * (3 - 2 * t);
}

/// <summary>The timings that glass, notch and dock share. Pure arithmetic.</summary>
static class Lumen
{
    /// <summary>0 before a, 1 after b, smooth between.</summary>
    public static double Ramp(double x, double a, double b) => M.Ease(M.Clamp((x - a) / (b - a)));
    /// <summary>How far a height has come from closed to open, the same in both directions.</summary>
    public static double Grown(double height, double low, double high) => high - low < 1 ? 1 : M.Clamp((height - low) / (high - low));
    /// <summary>Seconds the active light takes over a distance in DIPs.</summary>
    public static double Travel(double distance) => M.Clamp(145 + Math.Abs(distance) * .28, 165, 270) / 1000;
    static readonly (double at, double wide, double high)[] body = [(0, 24, 1.6), (.48, 32, 1.6), (1, 24, 1.6)];
    /// <summary>Its size on the way: longest near the middle.</summary>
    public static (double wide, double high) Stretch(double t)
    {
        t = M.Clamp(t); int i = 1; while (i < body.Length - 1 && t > body[i].at) i++; var (a, b) = (body[i - 1], body[i]); double e = Ramp(t, a.at, b.at); return (M.Mix(a.wide, b.wide, e), M.Mix(a.high, b.high, e));
    }
    /// <summary>The words of a card that leaves and of the page that comes, in ms: never both at once.</summary>
    public static double Gone(double ms) => 1 - Ramp(ms, 45, 115); public static double Born(double ms) => Ramp(ms, 130, 205);
}

/// <summary>How often the expensive things happened. Numbers only, for --drag and the stress run.</summary>
static class Tally
{
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> n = new();
    public static void Hit(string what) => n.AddOrUpdate(what, 1, (_, v) => v + 1);
    public static int Of(string what) => n.GetValueOrDefault(what);
    public static Dictionary<string, int> All => new(n);
}

static class Log
{
    static readonly object gate = new();
    public static string File => Path.Combine(Store.Folder, "breakwater.log");
    /// <summary>Errors only. Never window titles, file names or device serials.</summary>
    public static void Error(string where, Exception e) => Write($"{where}: {e.GetType().Name} 0x{e.HResult:X8} {(e is System.Runtime.InteropServices.COMException ? "" : e.Message)} @ {string.Join(" < ", (e.StackTrace ?? "").Split('\n').Where(l => l.Contains("Breakwater.")).Take(3).Select(l => l.Trim()))}");
    public static void Write(string line)
    {
        try
        {
            lock (gate)
            {
                Directory.CreateDirectory(Store.Folder);
                if (System.IO.File.Exists(File) && new FileInfo(File).Length > 512_000) System.IO.File.Delete(File);
                System.IO.File.AppendAllText(File, $"{DateTime.Now:s} {line}\n");
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { } // A read-only log must not interrupt a shell action.
    }
}
