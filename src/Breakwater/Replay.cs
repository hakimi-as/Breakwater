using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace Breakwater;

/// <summary>Twelve seconds back in the song, with a way to return. The player keeps playing or stays paused as it was.</summary>
static class Replay
{
    public const double Step = 12, Keeps = 8, Waits = 6;       // some players only say every few seconds where they are
    static string song = ""; static TimeSpan? origin; static TimeSpan aim; static double until, aimed = -9, cued = -9, total; static int asked;
    /// <summary>Pressed, and later moved: the parts of the song before and after.</summary>
    public static event Action? Pressed; public static event Action<double, double>? Moved;
    public static bool Can => Store.Now.Replay && Media.Now is { CanSeek: true };
    /// <summary>What stands in for the artist for a moment.</summary>
    public static string? Word => Activity.Clock - cued < .85 ? $"−{said:0} s" : null; static double said;
    /// <summary>Where to go and how far that is, never before the start.</summary>
    public static (TimeSpan to, double back) Plan(TimeSpan here, TimeSpan start) { var to = here - TimeSpan.FromSeconds(Step); if (to < start) to = start; return (to, Math.Max(0, (here - to).TotalSeconds)); }
    static string Key(Track t) => t.AppId + "\n" + t.Title + "\n" + t.Artist;
    /// <summary>The user went somewhere else in the song, so there is nothing to return to.</summary>
    public static void Forget() { if (origin == null) return; origin = null; aimed = -9; App.Shell?.Unsay(Lang.S("Return")); }
    public static async void Go()
    {
        if (!Store.Now.Replay || Media.Now is not { } t) return; if (!t.CanSeek) { App.Notice("This player doesn't support replay."); return; }
        // A second press may come before the player has said where it is now.
        double now = Activity.Clock; bool same = song == Key(t); var here = same && now - aimed < Waits ? aim + (t.Playing ? TimeSpan.FromSeconds(now - aimed) : TimeSpan.Zero) : t.Here; var (to, back) = Plan(here, t.Start); if (back < 1) { App.Notice("Already at the beginning."); return; }
        if (origin == null || !same || now > until) (origin, total) = (here, 0); (song, aim, aimed, cued, said, until) = (Key(t), to, now, now, Math.Round(back), now + Keeps); int mine = ++asked; Pressed?.Invoke(); double Part(TimeSpan p) => t.Length > t.Start ? M.Clamp((p - t.Start) / (t.Length - t.Start)) : 0;
        if (!await Media.Jump(to)) { if (mine == asked) { origin = null; aimed = -9; App.Fail("Couldn't change playback position."); } return; } total += back;
        while (mine == asked && Activity.Clock - now < Waits)
        {
            if (Media.Now is not { } n || Key(n) != song) { origin = null; return; } if (Math.Abs((n.Here - to).TotalSeconds) < Math.Min(3, back / 2) + (n.Playing ? Activity.Clock - now : 0)) { Moved?.Invoke(Part(here), Part(n.Here)); until = Activity.Clock + Keeps; App.Shell?.Say(string.Format(Lang.S(total < 1.5 ? "Back {0} second" : "Back {0} seconds"), Math.Round(total)), Weight.Act, Lang.S("Return"), Return); return; }
            await Task.Delay(50);
        }
        if (mine == asked) { origin = null; aimed = -9; }       // the player never confirmed it, so what it reports stands
    }
    static void Return() { if (origin is { } o && Media.Now is { CanSeek: true } t && Key(t) == song) _ = Media.Jump(o); origin = null; aimed = -9; }
    /// <summary>A cover that dims and shows the sign when it is asked back. The sign goes by itself.</summary>
    public static void Wear(Border cover)
    {
        var was = cover.Child; cover.Child = null; double s = double.IsNaN(cover.Width) ? 44 : cover.Width; var veil = new Border { Background = Ui.B(was == null ? "#0000009e" : "#000000d8"), Opacity = 0, IsHitTestVisible = false, Child = Ui.Icon("replay", Math.Min(s * .41, 40)) }; veil.SetBinding(Border.CornerRadiusProperty, new Binding("CornerRadius") { Source = cover }); var g = new Grid(); if (was != null) g.Children.Add(was); g.Children.Add(veil); cover.Child = g;
        void Show() => Flash(veil, 50, 150, 850, 1030); veil.Loaded += (_, _) => { Pressed -= Show; Pressed += Show; }; veil.Unloaded += (_, _) => Pressed -= Show;
    }
    /// <summary>Comes between a and b and goes between c and d, in ms.</summary>
    public static void Flash(UIElement e, double a, double b, double c, double d)
    {
        var f = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop }; foreach (var (at, v) in new[] { (0.0, e.Opacity), (a, e.Opacity), (b, 1.0), (c, 1.0), (d, 0.0) }) f.KeyFrames.Add(new LinearDoubleKeyFrame(v, TimeSpan.FromMilliseconds(at))); e.BeginAnimation(UIElement.OpacityProperty, f);
    }
}
