// Windows .NET Framework 4.8 launcher. The portable package is embedded at build time.
// Never launched by Breakwater. No elevation, startup setting or profile substitution.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

internal static class Update
{
    const string Title = "Breakwater Eclipse";
    static string Exe(string dir) { return Path.Combine(dir, "Breakwater.exe"); }
    static string VersionOf(string dir)
    {
        var version = FileVersionInfo.GetVersionInfo(Exe(dir)).ProductVersion;
        if (String.IsNullOrWhiteSpace(version)) throw new IOException("Cannot identify the installed version.");
        return version.Split('+')[0];
    }

    static bool CanUpdate(string current)
    {
        Version currentBase, targetBase;
        if (!Version.TryParse(current.Split('-')[0], out currentBase) ||
            !Version.TryParse(Release.Version.Split('-')[0], out targetBase)) return false;
        if (currentBase < targetBase) return currentBase.Major == targetBase.Major;
        if (currentBase != targetBase || Candidate(Release.Version) == 0) return false;
        return current.StartsWith(targetBase + "-preview.", StringComparison.Ordinal) ||
            Candidate(current) > 0 && Candidate(current) < Candidate(Release.Version);
    }

    // The number after -rc. or 0 when it is not a release candidate.
    static int Candidate(string version)
    {
        int at = version.IndexOf("-rc.", StringComparison.Ordinal), number;
        return at > 0 && Int32.TryParse(version.Substring(at + 4), out number) ? number : 0;
    }

    static void CheckFolder(string dir)
    {
        if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0 ||
            !File.Exists(Exe(dir)) || !File.Exists(Path.Combine(dir, "Breakwater.dll")) ||
            !File.Exists(Path.Combine(dir, "BreakwaterGuard.exe")))
            throw new IOException("Expected a complete Breakwater installation at " + dir);
    }

    static Process Run(string dir, string args)
    {
        return Process.Start(new ProcessStartInfo(Exe(dir), args) {
            UseShellExecute = false, WorkingDirectory = dir, CreateNoWindow = true
        });
    }

    static void Stage(string target)
    {
        if (Directory.Exists(target)) throw new IOException("The staging directory is already in use.");
        Directory.CreateDirectory(target);
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("portable.zip"))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
        {
            foreach (var entry in zip.Entries)
            {
                // Only regular files immediately under Breakwater are packaged.
                var path = entry.FullName.Replace('\\','/');
                var name = Path.GetFileName(path);
                if (String.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                    path != "Breakwater/" + name || name == "." || name == "..")
                    throw new InvalidDataException("Unexpected package path.");
                entry.ExtractToFile(Path.Combine(target, name), false);
            }
        }
        CheckFolder(target);
        using (var check = Run(target, "--selftest"))
            if (!check.WaitForExit(90000) || check.ExitCode != 0)
                throw new IOException("Staged Breakwater did not pass its self-tests. The current installation remains in place.");
    }

    static bool IsRunning(string dir)
    {
        int session = Process.GetCurrentProcess().SessionId;
        bool found = false;
        foreach (string name in new[] { "Breakwater", "BreakwaterGuard" })
        foreach (var p in Process.GetProcessesByName(name))
        using (p)
        {
            try
            {
                if (p.SessionId != session || p.HasExited) continue;
                if (!String.Equals(p.MainModule.FileName, Path.Combine(dir, name + ".exe"), StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Exit other copies of Breakwater before updating.");
                found = true;
            }
            catch (InvalidOperationException) { if (!p.HasExited) throw; }
        }
        return found;
    }

    static void StopInstalled(string dir)
    {
        if (!IsRunning(dir)) return;
        using (var quit = Run(dir, "--exit"))
            if (!quit.WaitForExit(8000) || quit.ExitCode != 0) throw new IOException("Breakwater did not exit cleanly.");
        for (int i = 0; i < 100; i++)
        {
            if (!IsRunning(dir)) return;
            Thread.Sleep(100);
        }
        throw new IOException("Exit Breakwater and wait for the taskbar to return, then retry.");
    }

    // The old tree stays intact. If the second rename fails, put it back immediately.
    static void Switch(string live, string staged, string saved)
    {
        if (Directory.Exists(saved)) throw new IOException("A backup already exists at " + saved);
        Directory.Move(live, saved);
        try { Directory.Move(staged, live); }
        catch { Directory.Move(saved, live); throw; }
    }

    static void Apply()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs");
        var live = Path.Combine(root, "Breakwater");
        CheckFolder(live);
        var previous = live + ".before-" + Release.Version;
        var rollback = VersionOf(live) == Release.Version;
        var incoming = rollback ? previous : live + ".stage-" + Guid.NewGuid().ToString("N");
        var saved = rollback ? live + ".replaced-" + Guid.NewGuid().ToString("N") : previous;
        if (rollback) CheckFolder(previous);
        if (Directory.Exists(saved)) throw new IOException("A previous backup already exists at " + saved);
        foreach (var dir in new[] { live, incoming })
            if (AppDomain.CurrentDomain.BaseDirectory.StartsWith(dir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Run the updater from outside the program and backup folders.");
        if (!rollback && !CanUpdate(VersionOf(live)))
            throw new IOException("This update requires an earlier compatible version of Breakwater.");
        string next = rollback ? VersionOf(previous) : Release.Version;
        string prompt = (rollback ? "Restore Breakwater " : "Update Breakwater to ") + next + "?\n\n" +
            "Save any pending changes. Breakwater will close and reopen. Your settings stay in place.\n\n" +
            "The current version will be kept in\n" + saved;
        if (MessageBox.Show(prompt, Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
        if (!rollback)
        {
            Stage(incoming);
            if (VersionOf(incoming) != next) throw new IOException("The staged version is unexpected.");
        }
        bool running = IsRunning(live);
        StopInstalled(live);
        try
        {
            Switch(live, incoming, saved);
            try
            {
                using (var started = Run(live, ""))
                    if (started.WaitForExit(4500)) throw new IOException("Breakwater exited during startup.");
            }
            catch
            {
                StopInstalled(live);
                Switch(live, saved, incoming);
                throw;
            }
        }
        catch
        {
            if (running && Directory.Exists(live) && !IsRunning(live)) Run(live, "").Dispose();
            throw;
        }
        MessageBox.Show("Breakwater " + next + " is running." +
            (rollback ? "" : "\n\nRun this updater again to restore the previous version."), Title);
    }

    // Standalone integration test. The live path, desktop and shell are never opened.
    static void Verify()
    {
        if (!CanUpdate("11.0.3") || CanUpdate("11.1.0") || CanUpdate("11.2.0") || CanUpdate("unknown"))
            throw new InvalidDataException("Upgrade version checks failed.");
        int candidate = Candidate(Release.Version);
        string stem = Release.Version.Split('-')[0] + "-rc.";
        if (candidate > 0 && (CanUpdate(stem + candidate) || CanUpdate(stem + (candidate + 1)) || candidate > 1 && !CanUpdate(stem + (candidate - 1))))
            throw new InvalidDataException("Release candidate checks failed.");
        var temp = Path.Combine(Path.GetTempPath(), "bw-update-" + Guid.NewGuid().ToString("N"));
        var before = Path.Combine(temp, "backup");
        var live = Path.Combine(temp, "fixture");
        var incoming = Path.Combine(temp, "package");
        Directory.CreateDirectory(live);
        try
        {
            File.WriteAllText(Path.Combine(live, "marker"), "previous");
            Stage(incoming);
            Switch(live, incoming, before);
            try { Switch(live, incoming, before); throw new Exception("Existing backup was not protected."); }
            catch (IOException) { }
            if (VersionOf(live) != Release.Version) throw new InvalidDataException("Version mismatch.");
            Switch(live, before, incoming);
            try { Switch(live, Path.Combine(temp, "missing"), before); throw new Exception("Failure test did not fail."); }
            catch (DirectoryNotFoundException) { }
            if (File.ReadAllText(Path.Combine(live, "marker")) != "previous" || Directory.Exists(before))
                throw new InvalidDataException("Failed to restore old files.");
        }
        finally { Directory.Delete(temp, true); }
    }

    [STAThread]
    static int Main(string[] args)
    {
        bool test = args.Length == 1 && args[0] == "--verify";
        try
        {
            if (test) Verify();
            else if (args.Length == 0)
            {
                bool first;
                using (var gate = new Mutex(true, @"Local\Breakwater.Eclipse.Update", out first))
                    if (first) Apply();
            }
            else return 2;
            return 0;
        }
        catch (Exception e)
        {
            if (test) Console.Error.WriteLine(e.ToString());
            else MessageBox.Show(e.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }
}
