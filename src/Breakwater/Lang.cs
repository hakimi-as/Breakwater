namespace Breakwater;

/// <summary>English is written in the code; assets/ms.txt holds the Malay for it, one "English = Malay" a line. What is not there stays English.</summary>
static class Lang
{
    static readonly Dictionary<string, string> malay = Load(); static string? set; static bool on;
    static Dictionary<string, string> Load()
    {
        var d = new Dictionary<string, string>(); try { using var s = System.Windows.Application.GetResourceStream(new("pack://application:,,,/Breakwater;component/assets/ms.txt")).Stream; using var r = new StreamReader(s); while (r.ReadLine() is { } l) if (l.Split(" = ", 2) is [var a, var b]) d[a] = b; } catch (Exception e) when (e is IOException or UriFormatException) { Log.Error("words", e); } return d;
    }
    public static bool Malay { get { var l = Store.Now.Language; if (l != set) { set = l; on = l == "ms" || l == "auto" && System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ms"; } return on; } }
    public static int Count => malay.Count; static readonly System.Globalization.CultureInfo ms = new("ms-MY"); public static System.Globalization.CultureInfo Culture => Malay ? ms : System.Globalization.CultureInfo.CurrentCulture;
    public static string S(string s) => Malay && malay.TryGetValue(s, out var m) ? m : s;
}
