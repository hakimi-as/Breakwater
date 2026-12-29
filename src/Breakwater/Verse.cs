using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace Breakwater;

/// <summary>One line of a song in the closed notch. It moves only while a line or a word changes.</summary>
sealed class Verse : Grid
{
    readonly Grid stage = new(); readonly FrameworkElement note = Ui.Icon("song", 16); TextBlock? now; Lyrics.Line[] lines = []; bool noted; Glow? glow;
    /// <summary>In place of a line: the song and who plays it.</summary>
    public const int Title = -3; string title = "";
    /// <summary>The line on show, -1 for none, -2 when it was cleared.</summary>
    public int Line { get; private set; } = -2;
    /// <summary>One row for the whole song, or two if a line does not fit one even a little smaller: the height never changes between lines.</summary>
    public double Tall { get; private set; } = 36;
    static readonly Color bright = Finish.Css("#fff4dc");
    public Verse() { IsHitTestVisible = false; note.Opacity = 0; note.HorizontalAlignment = HorizontalAlignment.Center; note.VerticalAlignment = VerticalAlignment.Center; stage.Children.Add(note); Children.Add(stage); }
    static TextBlock Say(string s, double size = 14) { var t = Ui.Data(s, size, 600); t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center; t.LineHeight = 20; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.HorizontalAlignment = HorizontalAlignment.Center; t.Foreground = new SolidColorBrush(bright); return t; }
    double Height_(TextBlock t) { t.Measure(new(Width, double.PositiveInfinity)); return t.DesiredSize.Height; }
    public void Fit(Lyrics.Line[] l, double width, string name) { if (Line != Title || name != title) Clear(); (lines, title) = (l, name); Width = width; Tall = l.Any(x => Height_(Say(x.Text, 12.5)) > 30) ? 52 : 36; }
    public void Clear() { if (now != null) stage.Children.Remove(now); now = null; glow = null; Line = -2; Note(false); }
    void Note(bool on) { if (on == noted) return; noted = on; To(note, OpacityProperty, on ? .42 : 0, 160); }
    /// <summary>Paused: dimmer.</summary>
    public void Hush(bool on) { double to = on ? .65 : 1; if ((double)stage.GetAnimationBaseValue(OpacityProperty) == to) return; double from = stage.Opacity; stage.Opacity = to; stage.BeginAnimation(OpacityProperty, new DoubleAnimation(from, to, Ms(160)) { FillBehavior = FillBehavior.Stop }); }
    static Duration Ms(double v) => TimeSpan.FromMilliseconds(v);
    static void To(IAnimatable e, DependencyProperty p, double to, double ms, double after = 0, KeySpline? ease = null, double? from = null)
    {
        var a = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(after) }; if (from is { } f) a.KeyFrames.Add(new DiscreteDoubleKeyFrame(f, TimeSpan.Zero)); a.KeyFrames.Add(ease == null ? new LinearDoubleKeyFrame(to, TimeSpan.FromMilliseconds(ms)) : new SplineDoubleKeyFrame(to, TimeSpan.FromMilliseconds(ms), ease)); e.BeginAnimation(p, a);
    }
    /// <summary>line -1 shows none. quick: the next change is close, so nothing moves.</summary>
    public void Show(int line, bool rest, int at, bool quick, Color pale)
    {
        Note(rest); if (line != Line) Swap(line, quick || Math.Abs(line - Line) > 1 && Line >= 0 && line >= 0, at);
        glow?.Show(at, pale);
    }
    void Swap(int line, bool quick, int at)
    {
        bool still = Comfort.Still, first = now == null; double fade = still ? 80 : 70; if (now is { } old)
        {
            now = null; var a = new DoubleAnimation(0, Ms(quick || still ? fade : 110)); a.Completed += (_, _) => stage.Children.Remove(old); old.BeginAnimation(OpacityProperty, a); if (!quick && !still) To(old.RenderTransform, TranslateTransform.YProperty, -5, 135, 0, new(.4, 0, 1, 1));
        }
        Line = line; glow = null; if (line != Title && (line < 0 || line >= lines.Length)) return; var l = line == Title ? new(default, title) : lines[line]; var t = now = Say(l.Text); if (line == Title) { t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; } else if (Tall < 40 && Height_(t) > 30) t.FontSize = 12.5; else if (Height_(t) > 45) { t.FontSize = 13; t.MaxHeight = 40; } var move = new TranslateTransform(); t.RenderTransform = move; t.Opacity = 0;
        glow = new(t, l.Words, at);
        stage.Children.Add(t); if (quick || still) To(t, OpacityProperty, 1, fade); else { double after = first ? 0 : 65; To(t, OpacityProperty, 1, 145, after); To(move, TranslateTransform.YProperty, 0, 210, after, new(.18, .8, .2, 1), 6); }
    }
}

/// <summary>The words of one line, lit one after another. A line without word times, and every line on battery saver and in high contrast, is simply bright.</summary>
sealed class Glow
{
    readonly (SolidColorBrush Ink, TranslateTransform Lift)[] words = []; int word = -1; static readonly Color waiting = Color.FromArgb(122, 255, 255, 255), sung = Color.FromArgb(173, 0xf1, 0xf3, 0xfa);
    /// <summary>at: the word being sung when the line appears. Those before it are already lit.</summary>
    public Glow(TextBlock t, Lyrics.Word[]? w, int at)
    {
        if (w == null || Comfort.Saver || Comfort.HighContrast) return; words = [.. w.Select((_, i) => (new SolidColorBrush(i < at ? sung : waiting), new TranslateTransform()))]; t.TextEffects = [.. w.Select((x, i) => new TextEffect(words[i].Lift, words[i].Ink, null, x.Start, x.Length))]; if (at > 0) word = Math.Min(at, words.Length) - 1;
    }
    public void Show(int at, Color pale)
    {
        if (at == word || words.Length == 0) return; bool still = Comfort.Still;
        for (int i = 0; i < words.Length; i++)
        {
            bool here = i == at; if (!here && i != word && (i < Math.Min(at, word) || i > Math.Max(at, word))) continue; var c = here ? Mix(Colors.White, pale, .35) : i < at ? sung : waiting;
            words[i].Ink.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(c, TimeSpan.FromMilliseconds(here ? 65 : 100))); if (!still) words[i].Lift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimationUsingKeyFrames { KeyFrames = { new SplineDoubleKeyFrame(here ? -.8 : 0, TimeSpan.FromMilliseconds(here ? 90 : 130), new(.2, .8, .2, 1)) } });
        }
        word = at;
    }
    static Color Mix(Color a, Color b, double t) => Color.FromRgb((byte)M.Mix(a.R, b.R, t), (byte)M.Mix(a.G, b.G, t), (byte)M.Mix(a.B, b.B, t));
}
