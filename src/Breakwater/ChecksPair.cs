namespace Breakwater;

static partial class SelfTest
{
    static void NativeTurntable()
    {
        Is(Pages.Eleven("turntable") && Pages.Has("turntable"), "AUDIO demo page registration");
        for (int i = 0; i < 72; i++)
        {
            var frame = new System.Windows.Media.Imaging.BitmapImage(new Uri(Stage.DemoFrame(i)));
            Is(frame.PixelHeight == 304 && frame.PixelWidth == 304, $"AUDIO native frame {i}");
        }
    }

    static void Lumen_()
    {
        Is(Lumen.Ramp(.2, .28, .7) == 0 && Lumen.Ramp(.7, .28, .7) == 1 && Math.Abs(Lumen.Ramp(.49, .28, .7) - .5) < 1e-9, "LUMEN ramp ends and middle");
        Is(Lumen.Grown(28, 28, 428) == 0 && Lumen.Grown(228, 28, 428) == .5 && Lumen.Grown(500, 28, 428) == 1 && Lumen.Grown(5, 5, 5) == 1, "LUMEN height as progress");
        Is(Lumen.Travel(0) == .165 && Lumen.Travel(-250) == .215 && Lumen.Travel(2000) == .27, "LUMEN travel time");
        Is(Lumen.Stretch(0) == (14.4, 3.2) && Lumen.Stretch(1) == (14.4, 3.2) && Lumen.Stretch(.48) == (25.6, 2.4), "LUMEN active light shape");
        Is(Lumen.Gone(0) == 1 && Lumen.Born(290) == 1 && Enumerable.Range(0, 291).All(ms => Lumen.Gone(ms) == 0 || Lumen.Born(ms) == 0), "LUMEN two sets of words never show at once");
    }
    static void PanelPixels()
    {
        foreach (double scale in new[] { 1, 1.25, 1.5, 1.75, 2 })
            for (int rows = 1; rows <= 12; rows++)
            {
                double tall = rows * 36 + 14, high = Sheet.Pixels(tall, scale);
                Is(high / scale >= tall - .001 && high - tall * scale < 1, $"MENU {rows} rows fit at {scale:0.##}");
            }
    }

    static void AppPairs()
    {
        var work = new Rect32(-1921, -200, 0, 840);
        foreach (int percent in new[] { 40, 50, 60 })
        {
            var (left, right) = AppPair.Split(work, percent);
            Is(left.L == work.L && left.R == right.L && right.R == work.R &&
                left.T == work.T && right.T == work.T && left.B == work.B && right.B == work.B &&
                Math.Abs(left.W - work.W * percent / 100d) <= .5, $"PAIR split {percent} on odd-width display");
        }
        Is(Notch.PageHeight(new Screen32(1, "scaled", new(0, 0, 1920, 1080), work, 2, true)) == 430, "PAIR leave room for grip at 200% scaling");
        var outer = new Rect32(10, 20, 1200, 900);
        var inner = new Rect32(17, 20, 1193, 893);
        Is(AppPair.Outer(work, outer, inner) == new Rect32(-1928, -200, 7, 847), "PAIR compensate for invisible resize borders");
        Is(AppPair.Outer(work, outer, default) == work, "PAIR no invisible frame data");
        Is(AppPair.Unchanged(work, 1, work, 1) && !AppPair.Unchanged(work, 1, outer, 1) &&
            !AppPair.Unchanged(work, 3, work, 1), "PAIR undo respects manual movement and maximize");

        var editor = new AppWindow(1, 2, 3, @"C:\Apps\Kiro.exe", null, "ChatGPT", false, false, 4);
        var second = editor with { Hwnd = 5 };
        Is(AppPair.Matches(editor, "Kiro", []) && !AppPair.Matches(editor, "ChatGPT", []), "PAIR titles never identify an application");
        Is(AppPair.Matches(editor with { AppId = "OpenAI.ChatGPT-Desktop_abc!App", Exe = null }, "ChatGPT", []), "PAIR packaged identity");
        Is(!AppPair.Matches(editor with { AppId = "different" }, "Kiro", [new("Other", "different", null)]), "PAIR registered app identity takes precedence");
        Is(AppPair.Unique([]) == null && AppPair.Unique([editor, second]) == null && AppPair.Unique([editor]) == editor,
            "PAIR require a choice if two windows match");

        var clean = new Settings().Clean();
        Is(clean.ShowPair && clean.PairPercent == 50, "PAIR Personal default");
        Is(!(clean with { Zone = "WLY01" }).ShowPair && !(clean with { WidgetsOut = [new(2, "main", .2, .3, false)] }).ShowPair,
            "PAIR preserve configured or detached prayer widget");
        var custom = clean with { NotchSlots = Boards.Put(clean.NotchSlots, 0, 1, 7) };
        Is(!custom.ShowPair && (custom with { PairOnHome = true }).ShowPair && custom.NotchSlots[1] == 7, "PAIR preserve custom slots");
        Is(Store.Parse("""{"PairPercent":99,"PairOnHome":false}""") is { PairPercent: 50, ShowPair: false }, "PAIR normalize invalid split");
        Is(Pages.Has("pair") && Pages.Eleven("pair") && Pages.New("pair") == "pair", "PAIR notch page registration");
        Apart(_ =>
        {
            Store.Load();
            Store.Preview(s => s with { Gap = 17 });
            Store.Set(s => s with { PairPercent = 60, PairOnHome = false });
            Is(Store.Now.Gap == 17 && Store.Saved.Gap != 17, "PAIR keep unrelated draft");
            Store.Cancel();
            Store.Load();
            Is(Store.Now is { PairPercent: 60, PairOnHome: false }, "PAIR persistence");
        });
    }
}
