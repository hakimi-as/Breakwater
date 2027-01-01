using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
namespace Breakwater;

/// <summary>What is being dragged over the notch: files, a link or words.</summary>
sealed record Load(string[] Files, string? Link, string? Text)
{
    /// <summary>Nothing when it is of a kind that has no place here, such as an attachment that is not a file yet.</summary>
    public static Load? Of(IDataObject d)
    {
        try
        {
            if (d.GetDataPresent(DataFormats.FileDrop)) return d.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } f ? new(f, null, null) : null;
            if (d.GetDataPresent("FileGroupDescriptorW") && !d.GetDataPresent("UniformResourceLocatorW") || !d.GetDataPresent(DataFormats.UnicodeText)) return null; return d.GetData(DataFormats.UnicodeText) is string s && s.Trim() != "" ? From(s) : null;
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or OutOfMemoryException) { return null; }
    }
    public static Load From(string s) => Uri.TryCreate(s.Trim(), UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && !s.Trim().Any(char.IsWhiteSpace) ? new([], s.Trim(), null) : new([], null, s);
    public (string icon, string label, string verb)[] Doors => Files.Length > 0 ? [("box", "Shelf", "Release to keep on the Shelf"), ("zip", "Create ZIP", "Release to create ZIP"), ("copy", Files.Length == 1 ? "Copy path" : "Copy paths", Files.Length == 1 ? "Release to copy the path" : "Release to copy the paths")]
        : Link != null ? [("box", "Shelf", "Release to keep on the Shelf"), ("link", "Save link", "Release to save the link"), ("copy", "Copy link", "Release to copy the link")] : [("box", "Shelf", "Release to keep on the Shelf"), ("note", "Add to note", "Release to add to your note"), ("copy", "Copy text", "Release to copy the text")];
    public string What
    {
        get
        {
            if (Files.Length == 0) return Lang.S(Link != null ? "Link" : "Text"); bool dir = Files.Any(f => !Shelf.Remote(f) && Directory.Exists(f)); if (Files.Length == 1) return Lang.S(dir ? "1 folder" : "1 file"); return string.Format(Lang.S(dir ? "{0} items" : "{0} files"), Files.Length);
        }
    }
    public void Do(int door, Notch n)
    {
        if (Files.Length > 0) { if (door == 0) { Shelf.Add(Files); n.Gulp(); App.Notice("Added to Shelf"); } else if (door == 1) _ = Pack.Make(Files, n.Win, b => n.Busy = b); else Paths(Files); return; } var s = Link ?? Text!;
        if (door == 0) { var why = Clips.Add(s); if (why == null) n.Gulp(); App.Notice(why ?? "Added to Shelf"); } else if (door == 2) App.Notice(Clips.Copy(s) ? "Copied." : "Another app is using the clipboard. Try again.");
        else if (Link != null) { if (!Desk.Now.Pinned.Contains(s)) Clips.Pin(new(s, null)); if (Desk.Now.Pinned.Contains(s)) App.Notice("Link saved"); else App.Fail("That could not be saved."); }
        else if (Pages.Jot(s)) App.Notice("Added to your note"); else App.Fail("That could not be saved.");
    }
    /// <summary>One path on each line, kept out of the clipboard history and the cloud.</summary>
    public static void Paths(string[] files) { if (Clips.Quiet(string.Join(Environment.NewLine, files))) App.Notice(files.Length == 1 ? Lang.S("Path copied") : string.Format(Lang.S("{0} paths copied"), files.Length)); else App.Fail("Another app is using the clipboard. Try again."); }
}

/// <summary>Makes a new archive beside the files, or where the user says. Nothing is ever overwritten, and only its own unfinished file is cleaned away.</summary>
static class Pack
{
    record Piece(string Path, string Name, long Size, bool Folder); static CancellationTokenSource? run; static Task? job; const FileAttributes Away = (FileAttributes)0x441000;       // offline, or fetched from the cloud when read
    public static string? Common(string[] items) { var d = items.Select(i => Path.GetDirectoryName(i.TrimEnd('\\'))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); return d.Length == 1 ? d[0] : null; }
    public static string Name(string[] items, Func<string, bool> folder) { if (items.Length > 1) return "Archive"; var n = Path.GetFileName(items[0].TrimEnd('\\')); return folder(items[0]) || Path.GetFileNameWithoutExtension(n) == "" ? n : Path.GetFileNameWithoutExtension(n); }
    /// <summary>The first name that is not taken: Archive.zip, Archive (2).zip and so on.</summary>
    public static string Free(string path, Func<string, bool> taken) { if (!taken(path)) return path; string d = Path.GetDirectoryName(path)!, n = Path.GetFileNameWithoutExtension(path), x = Path.GetExtension(path); for (int i = 2; ; i++) if (Path.Combine(d, $"{n} ({i}){x}") is var p && !taken(p)) return p; }
    static bool Taken(string p) => File.Exists(p) || Directory.Exists(p);
    static bool Synced(string dir) => new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" }.Select(Environment.GetEnvironmentVariable).Any(r => !string.IsNullOrEmpty(r) && (dir + "\\").StartsWith(r.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));
    /// <summary>Everything that goes in. Links to other places are left out, and said so.</summary>
    static (List<Piece> all, bool links) Gather(string[] items, string skip, CancellationToken stop)
    {
        var all = new List<Piece>(); bool links = false; var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Take(FileSystemInfo i, string name)
        {
            stop.ThrowIfCancellationRequested(); if (i.LinkTarget != null) { links = true; return; } if (i.FullName.Equals(skip, StringComparison.OrdinalIgnoreCase)) return; if ((i.Attributes & Away) != 0) throw new NotSupportedException();
            if (i is DirectoryInfo d) { var inside = d.GetFileSystemInfos(); if (inside.Length == 0) all.Add(new(i.FullName, name + "/", 0, true)); foreach (var x in inside) Take(x, name + "/" + x.Name); } else all.Add(new(i.FullName, name, ((FileInfo)i).Length, false));
        }
        foreach (var i in items) { var p = i.TrimEnd('\\'); string n = Path.GetFileName(p); if (!names.Add(n)) for (int k = 2; ; k++) if (names.Add($"{Path.GetFileNameWithoutExtension(n)} ({k}){Path.GetExtension(n)}")) { n = $"{Path.GetFileNameWithoutExtension(n)} ({k}){Path.GetExtension(n)}"; break; } Take(Directory.Exists(p) ? new DirectoryInfo(p) : new FileInfo(p), n); } return (all, links);
    }
    /// <summary>Writes the archive into an open file. Returns whether links were left out.</summary>
    public static bool Write(string[] items, FileStream to, Action<double> tell, CancellationToken stop)
    {
        var (all, links) = Gather(items, to.Name, stop); long sum = Math.Max(1, all.Sum(p => p.Size)), done = 0; var part = new byte[1 << 18]; using var zip = new ZipArchive(to, ZipArchiveMode.Create, true);
        foreach (var p in all)
        {
            var e = zip.CreateEntry(p.Name, CompressionLevel.Optimal); if (File.GetLastWriteTime(p.Path) is { Year: >= 1980 and <= 2107 } at) e.LastWriteTime = at; if (p.Folder) continue;
            using var from = new FileStream(p.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); using var into = e.Open(); for (int n; (n = from.Read(part)) > 0;) { stop.ThrowIfCancellationRequested(); into.Write(part, 0, n); done += n; tell(Math.Min(1, (double)done / sum)); }
        }
        return links;
    }
    static string? Ask(string? dir, string name, Window owner, Action<bool> busy) { busy(true); try { var d = new SaveFileDialog { Title = Lang.S("Create ZIP"), FileName = name + ".zip", DefaultExt = ".zip", Filter = "ZIP|*.zip", OverwritePrompt = false }; if (dir != null) d.InitialDirectory = dir; return d.ShowDialog(owner) == true ? d.FileName : null; } finally { busy(false); } }
    public static async Task Make(string[] items, Window owner, Action<bool> busy, bool ask = false)
    {
        if (run != null) { App.Notice("An archive is already being created."); return; } if (items.Length == 0) return; if (items.Any(i => Shelf.Remote(i) || Path.GetFileName(i.TrimEnd('\\')) == "" || i.TrimEnd('\\').EndsWith(':'))) { App.Fail("This item can't be added here."); return; } if (!items.All(Taken)) { App.Fail("This file is no longer available."); return; }
        var dir = Common(items); var name = Name(items, Directory.Exists); string? target = ask || dir == null || Synced(dir) ? Ask(dir, name, owner, busy) : Path.Combine(dir, name + ".zip"); if (target == null || run != null) return; string half = Path.Combine(Path.GetDirectoryName(target)!, $"~{Guid.NewGuid():N}.part"); var mine = run = new(); FileStream? to = null; string? bad = null; bool links = false, where = false; double part = 0; string cancel = Lang.S("Cancel"); bool shown = false;
        try
        {
            try { to = new(half, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1 << 16); } catch (UnauthorizedAccessException) { where = true; return; }
            var work = Task.Run(() => { using (to) links = Write(items, to, v => part = v, mine.Token); mine.Token.ThrowIfCancellationRequested(); for (int i = 0; ; i++) { target = Free(target, Taken); try { File.Move(half, target, false); return; } catch (IOException) when (i < 5 && Taken(target)) { } } }); job = work;
            await Task.WhenAny(work, Task.Delay(600)); while (!work.IsCompleted) { if (!shown) { shown = true; App.Shell?.Say(Now(), Weight.Held, "Cancel", mine.Cancel); } else App.Shell?.Reword("Cancel", Now()); await Task.WhenAny(work, Task.Delay(250)); } await work;
            string Now() => string.Format(Lang.S("Creating {0} · {1}%"), Scenes.Private ? "ZIP" : Path.GetFileName(target), Math.Round(part * 100));
        }
        catch (OperationCanceledException) { bad = ""; }
        catch (NotSupportedException) { bad = "This item can't be added here."; }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { bad = "This file is no longer available."; }
        catch (IOException e) when ((e.HResult & 0xffff) is 112 or 39) { bad = "Not enough space to create the archive."; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { Log.Error("zip", e); bad = "Couldn't create the archive."; }
        finally
        {
            to?.Dispose(); try { File.Delete(half); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("zip", e); } run = null; job = null; if (shown) App.Shell?.Unsay("Cancel");
            if (where) App.Shell?.Say("Choose another location.", Weight.Bad, "Save as…", () => _ = Make(items, owner, busy, true)); else if (bad == "") App.Notice("Archive cancelled."); else if (bad != null) App.Fail(bad); else { var at = target; App.Shell?.Say(links ? "Archive created. Links were left out." : "Archive created", Weight.Act, "Show", () => { try { Process.Start("explorer.exe", $"/select,\"{at}\"")?.Dispose(); } catch (System.ComponentModel.Win32Exception) { App.Fail("File Explorer did not open."); } }); }
        }
    }
    /// <summary>Breakwater is closing: an unfinished archive goes with it.</summary>
    public static void Stop() { run?.Cancel(); try { job?.Wait(1500); } catch (AggregateException) { } }
}

static partial class Pages
{
    public static Load? Over; static Action<int>? aim, land;
    /// <summary>Puts words at the end of the quick note, also when it is being written right now.</summary>
    public static bool Jot(string s) { var had = draft ?? Desk.Now.Note; var next = had == "" ? s : had.TrimEnd() + "\n" + s; if (next.Length > 20000 || !Desk.Set(d => d with { Note = next })) return false; draft = null; return true; }
    /// <summary>Which of the three places a point in the window belongs to. They never move, whatever is painted.</summary>
    public static int Door(double x) => x < 134 ? 0 : x < 274 ? 1 : 2;
    public static void Aim(Func<IInputElement, Point> where) { if (view_ is { IsVisible: true } v) aim?.Invoke(Door(where(v).X)); }
    public static int Land_() { int i = door_; land?.Invoke(i); return i; }
    static int door_ = -1; static Canvas? view_;
    static PageView Landing(Notch n)
    {
        var l = Over ?? new([], null, ""); var doors = l.Doors; var c = new Canvas { Width = 408, Height = 106, Background = Brushes.Transparent }; view_ = c; door_ = -1; var plates = new Border[3]; var glyphs = new FrameworkElement[3]; bool still = Comfort.Still;
        for (int i = 0; i < 3; i++)
        {
            double x = i * 140; plates[i] = new() { Width = 128, Height = 84, CornerRadius = new(14), Background = Ui.B("#ffffff0a") }; Canvas.SetLeft(plates[i], x); c.Children.Add(plates[i]); if (still) { plates[i].BorderThickness = new(1); plates[i].BorderBrush = Brushes.Transparent; }
            var g = (FrameworkElement)Ui.Icon(doors[i].icon, 26); g.RenderTransformOrigin = new(.5, .5); g.RenderTransform = new ScaleTransform(1, 1); glyphs[i] = g; Canvas.SetLeft(g, x + 51); Canvas.SetTop(g, 17); c.Children.Add(g); Leaf.Move(g, UIElement.OpacityProperty, 0, 1, 110, null, 70); Leaf.Move(g, Canvas.LeftProperty, 191, x + 51, 110, null, 70);
            var t = Ui.Text(doors[i].label, 13, 600); t.Width = 128; t.TextAlignment = TextAlignment.Center; t.Foreground = Leaf.B(Leaf.One); Canvas.SetLeft(t, x); Canvas.SetTop(t, 52); c.Children.Add(t); Leaf.Move(t, UIElement.OpacityProperty, 0, 1, 120, null, 100);
        }
        var mark = new Border { Width = 28, Height = 1.6, CornerRadius = new(.8), Background = Ui.B("#ffcb78"), Opacity = 0 }; Canvas.SetLeft(mark, 190); Canvas.SetTop(mark, 76); c.Children.Add(mark); var line = Ui.Data(l.What, 12); line.Foreground = Leaf.B(Leaf.Two); line.Width = 408; line.TextAlignment = TextAlignment.Center; Canvas.SetTop(line, 89); c.Children.Add(line); AutomationProperties.SetLiveSetting(line, AutomationLiveSetting.Polite);
        aim = i =>
        {
            if (i == door_) return; double from = Canvas.GetLeft(mark), to = i * 140 + 50; for (int k = 0; k < 3; k++) { bool on = k == i; plates[k].Background = Ui.B(on ? "#ffffff1a" : "#ffffff0a"); if (still) plates[k].BorderBrush = Ui.B(on ? "#ffcb78" : "#00000000"); else Leaf.Move(glyphs[k], Canvas.TopProperty, Canvas.GetTop(glyphs[k]), on ? 14 : 17, 120); glyphs[k].SetValue(System.Windows.Documents.TextElement.ForegroundProperty, Leaf.B(on ? Leaf.One : Leaf.Three)); }
            if (door_ < 0) { Canvas.SetLeft(mark, to); Leaf.Move(mark, UIElement.OpacityProperty, 0, 1, 90); } else Leaf.Move(mark, Canvas.LeftProperty, from, to, Lumen.Travel(to - from) * 1000); door_ = i; line.Text = $"{l.What} · {Lang.S(doors[i].verb)}";
        };
        land = i =>
        {
            if (still || i < 0) return; var s = (ScaleTransform)glyphs[i].RenderTransform; var a = new DoubleAnimation(1, .9, TimeSpan.FromMilliseconds(70)) { AutoReverse = true }; s.BeginAnimation(ScaleTransform.ScaleXProperty, a); s.BeginAnimation(ScaleTransform.ScaleYProperty, a);
            var doc = (FrameworkElement)Ui.Icon(l.Files.Length > 0 ? "file" : l.Link != null ? "link" : "note", 14, Leaf.B(Leaf.Amber)); doc.Opacity = 0; Canvas.SetLeft(doc, i * 140 + 57); Canvas.SetTop(doc, 0); c.Children.Add(doc); Leaf.Move(doc, Canvas.TopProperty, 0, 12, 150, null, 70); Leaf.Move(doc, UIElement.OpacityProperty, 0, 1, 60, () => Leaf.Move(doc, UIElement.OpacityProperty, 1, 0, 90), 70);
        };
        return new(c, null, () => "land", Holds: () => Over != null);
    }
}
