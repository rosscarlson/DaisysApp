using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DaisysApp.Shared;

namespace DaisysApp.Updates;

/// <summary>A file of a LAN build: its path in the app's folder, size and SHA-256 (hex).</summary>
public sealed record LanFile(string Path, long Size, string Sha256);

/// <summary>A commit in a LAN build since the last release: its short hash and subject.</summary>
public sealed record LanCommit(string Hash, string Subject);

/// <summary>A LAN build's manifest (manifest.json; installed as build.json beside the program). <paramref name="Version"/>
/// is its numbers (4.23.1), what 4.23.0–4.23.1 read; <paramref name="Label"/> (since 4.23.1a) the version with its letter.
/// <paramref name="FullLabel"/> (since 4.34.0za): a version with two letters (4.34.0za, after 4.34.0z), with
/// <paramref name="Label"/> its first letter's (4.34.0z) for a build from before, which takes one letter only: to it,
/// the same version built later, so still an update.</summary>
public sealed record LanBuild(string Id, string Version, DateTime Built, string? Commit, List<LanCommit> Commits, List<LanFile> Files, string? Label = null, string? FullLabel = null)
{
    /// <summary>The version as shown and compared: 4.23.1a (4.23.1 for a build from before letters; 4.34.0za).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Name => FullLabel ?? Label ?? Version;
}

/// <summary>A LAN build newer than this one: where it is, and the files that differ from the installed ones.</summary>
public sealed record LanCandidate(LanBuild Build, string Folder, List<LanFile> Changed)
{
    public long Bytes => Changed.Sum(f => f.Size);
}

/// <summary>
/// LAN builds (since 4.23.0): <c>build.ps1 -Lan</c> puts the app's files on the share
/// (<see cref="DefaultFolder"/>: <c>&lt;id&gt;\app\</c>, <c>&lt;id&gt;\manifest.json</c> and its signature
/// <c>manifest.sig</c>, then <c>current.json</c> naming it). The update check reads it beside GitHub's latest release
/// (<see cref="UpdateService.CheckAsync"/> picks the newer); installing one, the app copies the files that differ into
/// %LOCALAPPDATA%\DaisysApp\lan-update and starts the Update task, which checks the manifest's signature (ECDSA P-256,
/// <see cref="PublicKey"/>; the private key is on the PCs that build, never on the share) and every file's SHA-256,
/// swaps them in (the old ones kept as *.old until the next time, and put back if anything fails) and starts the app
/// again. Only Daisy's App itself (not the wrapper or a product) looks for them, unless DAISYSAPP_LAN_BUILDS names a folder.
/// </summary>
public static class LanUpdates
{
    public const string DefaultFolder = @"\\PLEX\Array\Temp\build";

    /// <summary>The key LAN builds are signed with (SubjectPublicKeyInfo, base64); its private half:
    /// %APPDATA%\DaisysApp-Build\lan-update-key.pem on the PCs that build.</summary>
    private const string PublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEuENJ3NvUEQxEh8HoH4bVmgVt8+HYzXHBFH9NymBuSzrq+kBOnscRwoqStcvTzW9cocHcCUG4q5sH4/PqY8zG9g==";

    private static readonly TimeSpan ShareTimeout = TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>The share's build folder, or null where LAN builds aren't looked for.</summary>
    public static string? Folder =>
        Environment.GetEnvironmentVariable("DAISYSAPP_LAN_BUILDS") is { Length: > 0 } folder ? folder
        : AppPaths.IsDaisysApp && AppPaths.Product == null ? DefaultFolder : null;

    /// <summary>Where the app copies a build's changed files for the Update task to check and put in place.</summary>
    public static string StagingFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "lan-update");

    private static string AppFolder => AppContext.BaseDirectory;
    private static string InstalledFile => Path.Combine(AppFolder, "build.json");

    /// <summary>The LAN build installed here (build.json), if it's this version's (a release installed over one leaves it out).</summary>
    public static LanBuild? Installed()
    {
        try
        {
            if (!File.Exists(InstalledFile)) return null;
            var build = JsonSerializer.Deserialize<LanBuild>(File.ReadAllText(InstalledFile));
            return build != null && UpdateService.Compare(build.Name, UpdateService.CurrentLabel) == 0 ? build : null;
        }
        catch { return null; }
    }

    /// <summary>The share's newest build if it's newer than this one and has files that differ; null if not, or if the
    /// share can't be reached (never throws). Waits at most 15 seconds for the share.</summary>
    public static async Task<LanCandidate?> CheckAsync(CancellationToken ct = default)
    {
        if (Folder is not { } folder) return null;
        try
        {
            var read = Task.Run(() =>
            {
                string current = Path.Combine(folder, "current.json");
                if (!File.Exists(current)) return null;
                using var pointer = JsonDocument.Parse(File.ReadAllText(current));
                string id = pointer.RootElement.GetProperty("Id").GetString() ?? "";
                if (id.Length == 0 || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || id.Contains("..")) return null;
                string dir = Path.Combine(folder, id);
                return Read(dir) is { } build && build.Id == id ? (build, Path.Combine(dir, "app")) : ((LanBuild, string)?)null;
            }, ct);
            if (await read.WaitAsync(ShareTimeout, ct) is not { } found) return null;
            return await Task.Run(() => Candidate(found.Item1, found.Item2), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            Logging.Log.App.Info($"LAN builds: {folder} not read ({ex.GetType().Name}: {ex.Message})");
            return null;
        }
    }

    /// <summary>A manifest whose signature is good (manifest.json and manifest.sig in <paramref name="dir"/>), else null.</summary>
    private static LanBuild? Read(string dir)
    {
        byte[] manifest = File.ReadAllBytes(Path.Combine(dir, "manifest.json"));
        byte[] signature = Convert.FromBase64String(File.ReadAllText(Path.Combine(dir, "manifest.sig")).Trim());
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKey), out _);
        if (!key.VerifyData(manifest, signature, HashAlgorithmName.SHA256))
        {
            Logging.Log.App.Warn($"LAN builds: {dir}'s manifest isn't signed with the build key: ignored");
            return null;
        }
        var build = JsonSerializer.Deserialize<LanBuild>(manifest);
        if (build == null || UpdateService.Label(build.Name) == null || build.Files.Any(f => Target(f.Path) == null)) return null;
        return build;
    }

    /// <summary>The file's full path in the app's folder; null for one that would land outside it.</summary>
    private static string? Target(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path)) return null;
        string full = Path.GetFullPath(Path.Combine(AppFolder, path));
        return full.StartsWith(Path.GetFullPath(AppFolder), StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    /// <summary>The build if it's newer than this one, with the files that differ (size, then SHA-256); null if not.</summary>
    private static LanCandidate? Candidate(LanBuild build, string files)
    {
        var installed = Installed();
        if (installed?.Id == build.Id) return null;
        // a newer version (4.23.1b after 4.23.1a), or this one built later than the LAN build installed (a release has none: up to date)
        int order = UpdateService.Compare(build.Name, UpdateService.CurrentLabel);
        bool newer = order > 0 || (order == 0 && installed != null && build.Built > installed.Built);
        if (!newer) return null;
        var changed = build.Files.Where(f => !Same(Target(f.Path)!, f)).ToList();
        if (changed.Count == 0) return null;
        return new LanCandidate(build, files, changed);
    }

    private static bool Same(string path, LanFile file)
    {
        var info = new FileInfo(path);
        return info.Exists && info.Length == file.Size && Sha256(path) == file.Sha256;
    }

    private static string Sha256(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    /// <summary>How many of the build's commits this copy hasn't got (all since the release, when it's a release).</summary>
    public static int Behind(LanBuild build)
    {
        if (Installed()?.Commit is { } mine)
        {
            int at = build.Commits.FindIndex(c => mine.StartsWith(c.Hash, StringComparison.OrdinalIgnoreCase) || c.Hash.StartsWith(mine, StringComparison.OrdinalIgnoreCase));
            if (at >= 0) return at;
        }
        return Math.Max(build.Commits.Count, 1);
    }

    /// <summary>The build as an update on offer.</summary>
    public static UpdateInfo Info(LanCandidate lan) =>
        new(UpdateService.ParseVersion(lan.Build.Version)!, "lan:" + lan.Build.Id, "", "", lan.Build.Id, lan.Bytes, null)
        { Lan = lan, Behind = Behind(lan.Build), Published = lan.Build.Built };

    /// <summary>What's new: the build's commits, in a text file opened with the app that opens them.</summary>
    public static void OpenNotes(LanCandidate lan)
    {
        string dir = Path.Combine(Path.GetTempPath(), AppPaths.ShortName + "-Update");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "LAN build " + lan.Build.Id + ".txt");
        var text = new StringBuilder($"{AppPaths.DisplayName} {lan.Build.Name}, LAN build {lan.Build.Id}, built {lan.Build.Built.ToLocalTime():g}\r\n");
        text.Append($"{lan.Changed.Count} files ({Sizes.Bytes(lan.Bytes)}) to update\r\n\r\n");
        foreach (var c in lan.Build.Commits) text.Append($"{c.Hash}  {c.Subject}\r\n");
        File.WriteAllText(path, text.ToString());
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    // ---------------------------------------------------------------- installing (the app, then the Update task)

    /// <summary>
    /// The app's part: the manifest, its signature and the changed files copied from the share into
    /// <see cref="StagingFolder"/> (<paramref name="progress"/> 0–1), for the Update task to check and put in place.
    /// </summary>
    public static void Stage(LanCandidate lan, Action<double>? progress)
    {
        if (Directory.Exists(StagingFolder)) Directory.Delete(StagingFolder, true);
        string app = Path.Combine(StagingFolder, "app");
        Directory.CreateDirectory(app);
        string build = Path.GetDirectoryName(lan.Folder)!;
        foreach (var name in new[] { "manifest.json", "manifest.sig" }) File.Copy(Path.Combine(build, name), Path.Combine(StagingFolder, name));
        long done = 0, total = Math.Max(1, lan.Bytes);
        foreach (var file in lan.Changed)
        {
            string to = Path.Combine(app, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(Path.Combine(lan.Folder, file.Path), to, true);
            done += file.Size;
            progress?.Invoke((double)done / total);
        }
    }

    /// <summary>The Update task's part: the build staged by the app, if it's signed and newer than this one.</summary>
    public static LanCandidate? Staged()
    {
        try
        {
            if (!File.Exists(Path.Combine(StagingFolder, "manifest.json"))) return null;
            return Read(StagingFolder) is { } build ? Candidate(build, Path.Combine(StagingFolder, "app")) : null;
        }
        catch (Exception ex)
        {
            Logging.Log.App.Warn("LAN builds: the staged build couldn't be read", ex);
            return null;
        }
    }

    /// <summary>
    /// The Update task (elevated): the staged files copied into {app}\updates\lan (where only admins can write) and checked
    /// against the signed manifest, the app closed (it closes itself on "installing"; asked to after 30 s), each file
    /// swapped in with the old one kept as *.old (all put back if one fails), the ones the last LAN build had and this one
    /// hasn't moved aside, build.json written, and the app started again. Returns the exit code.
    /// </summary>
    public static int Install(LanCandidate lan, Action<string, double> status)
    {
        string version = lan.Build.Name;
        CleanOld();
        string stage = Path.Combine(AppFolder, "updates", "lan");
        if (Directory.Exists(stage)) Directory.Delete(stage, true);
        long done = 0, total = Math.Max(1, lan.Bytes);
        foreach (var file in lan.Changed)
        {
            string to = Path.Combine(stage, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(Path.Combine(lan.Folder, file.Path), to, true);
            if (new FileInfo(to).Length != file.Size || Sha256(to) != file.Sha256)
                throw new InvalidDataException(F("{0} isn't the file the build lists.", file.Path));
            done += file.Size;
            status("downloading", (double)done / total);
        }

        status("installing", 1);
        Logging.Log.App.Info($"LAN update: installing {lan.Build.Id} ({lan.Changed.Count} files); waiting for the app to close");
        WaitForAppToClose();

        var swapped = new List<(string Target, string? Old)>();
        try
        {
            foreach (var file in lan.Changed)
            {
                string target = Target(file.Path)!;
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                string? old = File.Exists(target) ? MoveAside(target) : null;
                swapped.Add((target, old));
                File.Move(Path.Combine(stage, file.Path), target);
            }
            var now = lan.Build.Files.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var gone in (Installed()?.Files ?? []).Where(f => !now.Contains(f.Path)))
                if (Target(gone.Path) is { } path && File.Exists(path)) swapped.Add((path, MoveAside(path)));
            File.Copy(Path.Combine(Path.GetDirectoryName(lan.Folder)!, "manifest.json"), InstalledFile, true);
        }
        catch (Exception ex)
        {
            Logging.Log.App.Error("LAN update: a file couldn't be put in place: putting the old ones back", ex);
            for (int i = swapped.Count - 1; i >= 0; i--)
            {
                var (target, old) = swapped[i];
                try
                {
                    if (File.Exists(target) && old != null) File.Delete(target);
                    if (old != null) File.Move(old, target);
                    else if (File.Exists(target)) File.Delete(target);
                }
                catch (Exception back) { Logging.Log.App.Error($"LAN update: {target} couldn't be put back", back); }
            }
            StartApp();
            throw;
        }
        try { Directory.Delete(stage, true); } catch { }
        try { Directory.Delete(StagingFolder, true); } catch { }
        Logging.Log.App.Info($"LAN update: {version} ({lan.Build.Id}) installed");
        StartApp();
        return 0;
    }

    /// <summary>The file renamed to *.old (a running program's own can be renamed, not deleted); its new name.</summary>
    private static string MoveAside(string path)
    {
        string old = path + ".old";
        for (int n = 1; File.Exists(old); n++)
        {
            try { File.Delete(old); }
            catch { old = $"{path}.{n}.old"; }
        }
        File.Move(path, old);
        return old;
    }

    /// <summary>The last LAN update's *.old files deleted (those still in use stay for the next time).</summary>
    private static void CleanOld()
    {
        foreach (var old in Directory.EnumerateFiles(AppFolder, "*.old", SearchOption.AllDirectories))
            try { File.Delete(old); } catch { }
    }

    /// <summary>Waits for every copy of this program (other than this one) to close: it closes itself when it sees
    /// "installing"; after 30 s it's asked to, as the installer does; after 90 s the update gives up.</summary>
    private static void WaitForAppToClose()
    {
        string exe = Environment.ProcessPath!;
        var start = DateTime.UtcNow;
        bool asked = false;
        while (Others(exe).Count > 0)
        {
            var waited = DateTime.UtcNow - start;
            if (waited > TimeSpan.FromSeconds(90)) throw new TimeoutException(T("The app didn't close for the update."));
            if (!asked && waited > TimeSpan.FromSeconds(30))
            {
                asked = true;
                try { using var exit = EventWaitHandle.OpenExisting($@"Local\{AppPaths.ShortName}.Exit"); exit.Set(); } catch { }
            }
            Thread.Sleep(250);
        }
    }

    private static List<Process> Others(string exe)
    {
        var list = new List<Process>();
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)))
        {
            try
            {
                if (p.Id != Environment.ProcessId && !p.HasExited &&
                    string.Equals(p.MainModule?.FileName, exe, StringComparison.OrdinalIgnoreCase)) list.Add(p);
            }
            catch { }
        }
        return list;
    }

    /// <summary>The app started again with ordinary rights: by the Start task when elevated, else directly.</summary>
    private static void StartApp()
    {
        string exe = Environment.ProcessPath!;
        if (Environment.IsPrivilegedProcess && UpdateService.StartTask("Start")) return;
        // (explorer starts it with the signed-in user's ordinary rights)
        Process.Start(new ProcessStartInfo(Environment.IsPrivilegedProcess ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe") : exe,
            Environment.IsPrivilegedProcess ? $"\"{exe}\"" : "") { UseShellExecute = false });
    }

    // ---------------------------------------------------------------- the build side (build.ps1 -Lan)

    /// <summary>
    /// build.ps1 -Lan: "--lan-pack &lt;published folder&gt; &lt;share folder&gt; &lt;version&gt; &lt;commit&gt; &lt;commits file&gt; &lt;key.pem&gt;":
    /// the published files copied to &lt;share&gt;\&lt;id&gt;\app, their manifest written and signed, current.json pointed at
    /// it (last, so a client never sees half a build), and all but the newest three builds deleted. Returns the id.
    /// </summary>
    public static string Pack(string published, string share, string label, string commit, string commitsFile, string keyFile)
    {
        var commits = File.ReadAllLines(commitsFile).Where(l => l.Trim().Length > 0)
            .Select(l => l.Split(' ', 2)).Select(p => new LanCommit(p[0], p.Length > 1 ? p[1] : "")).ToList();
        using var key = ECDsa.Create();
        key.ImportFromPem(File.ReadAllText(keyFile));
        var built = DateTime.UtcNow;
        string version = UpdateService.Display(UpdateService.ParseVersion(label)!);
        string id = $"{label}-{built:yyyyMMdd-HHmmss}-{commit[..Math.Min(7, commit.Length)]}";
        string dir = Path.Combine(share, id), app = Path.Combine(dir, "app");
        Directory.CreateDirectory(app);
        var files = new List<LanFile>();
        foreach (var path in Directory.EnumerateFiles(published, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            string rel = Path.GetRelativePath(published, path);
            if (rel.Equals("build.json", StringComparison.OrdinalIgnoreCase)) continue;
            string to = Path.Combine(app, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(path, to, true);
            files.Add(new LanFile(rel, new FileInfo(path).Length, Sha256(path)));
        }
        byte[] manifest = JsonSerializer.SerializeToUtf8Bytes(new LanBuild(id, version, built, commit, commits, files,
            label == version ? null : label.Length > version.Length + 1 ? label[..(version.Length + 1)] : label,
            label.Length > version.Length + 1 ? label : null), Json);
        File.WriteAllBytes(Path.Combine(dir, "manifest.json"), manifest);
        File.WriteAllText(Path.Combine(dir, "manifest.sig"), Convert.ToBase64String(key.SignData(manifest, HashAlgorithmName.SHA256)));

        string current = Path.Combine(share, "current.json");
        File.WriteAllText(current + ".tmp", JsonSerializer.Serialize(new { Id = id }));
        File.Move(current + ".tmp", current, true);

        foreach (var old in Directory.EnumerateDirectories(share).Where(d => File.Exists(Path.Combine(d, "manifest.json")))
                     .OrderByDescending(Directory.GetCreationTimeUtc).Skip(3))
            try { Directory.Delete(old, true); } catch { }
        return id;
    }
}
