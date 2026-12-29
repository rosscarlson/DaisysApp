using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace DaisysApp.Updates;

public sealed record UpdateInfo(Version Version, string Tag, string ReleaseUrl, string AssetUrl, string AssetName, long Size, string? Sha256)
{
    /// <summary>How many releases there are after this build, up to and including this one (0 if unknown).</summary>
    public int Behind { get; init; }
    /// <summary>When it was published (GitHub) or built (a LAN build).</summary>
    public DateTime Published { get; init; }
    /// <summary>A LAN build (since 4.23.0), not a GitHub release.</summary>
    public LanCandidate? Lan { get; init; }
    /// <summary>The version as shown: a LAN build's with its letter (4.23.1a), a release's numbers.</summary>
    public string Shown => Lan?.Build.Name ?? UpdateService.Display(Version);
}

/// <summary>
/// Checks GitHub Releases for a newer version, downloads its installer (verifying the SHA-256 GitHub publishes for
/// the asset) and runs it silently. The installer closes this app, upgrades in place and relaunches it. Each release
/// carries an installer per app, named after the program: DaisysApp-Setup-1.2.3.exe, and the wrapper's
/// (Joy2Key-Setup-1.2.3.exe); each app takes its own. A product (<see cref="AppPaths.Product"/>: SimEffects Analysis)
/// reads only its own releases: since 0.2.2 in its own repository (app.json Repo), before that in this one, tagged with
/// its prefix (sea-v0.2.0) and never marked latest, so Daisy's App never sees them.
/// </summary>
public static class UpdateService
{
    public const string Owner = "rosscarlson";
    public const string Repo = "DaisysApp";
    /// <summary>The repository whose releases it reads: a product's own if it has one (app.json Repo: since SimEffects
    /// Analysis 0.2.2, rosscarlson/SimEffectsAnalysis), else Daisy's App's.</summary>
    public static string Releases => AppPaths.Product?.Repo ?? $"{Owner}/{Repo}";
    public static string RepoUrl => $"https://github.com/{Releases}";

    /// <summary>The release notes: every release, or a product's own (this version's).</summary>
    public static string ReleasesUrl => AppPaths.Product is { } product
        ? $"{RepoUrl}/releases/tag/{product.TagPrefix}{Display(CurrentVersion)}"
        : RepoUrl + "/releases";

    /// <summary>A release's version from its tag, if it's one of this app's: "v1.2.3" for Daisy's App and the wrapper,
    /// the prefix and a version for a product ("sea-v0.2.0"); null for another app's.</summary>
    private static Version? TagVersion(string? tag)
    {
        if (AppPaths.Product is not { } product) return ParseVersion(tag);
        return tag != null && tag.StartsWith(product.TagPrefix, StringComparison.OrdinalIgnoreCase) ? ParseVersion(tag[product.TagPrefix.Length..]) : null;
    }

    // Static initializers run in declaration order: CurrentVersion must come before Http (its User-Agent uses it).
    public static Version CurrentVersion { get; } = ParseVersion(
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion) ?? new Version(0, 0, 0);

    /// <summary>This copy's version as shown: with its letter when it's a LAN build's (4.23.1a; since 4.23.1a), else
    /// the numbers. The letter is in the program's informational version (build.ps1 -Lan).</summary>
    public static string CurrentLabel { get; } = Label(
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion) ?? Display(CurrentVersion);

    private static readonly HttpClient Http = CreateClient();

    /// <summary>"4.23.1a" or "4.23.1" as given, null if it's neither.</summary>
    public static string? Label(string? text) =>
        text != null && System.Text.RegularExpressions.Regex.IsMatch(text.Trim(), @"^\d+\.\d+\.\d+[a-z]{0,2}$") ? text.Trim() : null;

    /// <summary>
    /// Whether version <paramref name="a"/> comes after <paramref name="b"/> (negative before, 0 the same): the numbers,
    /// then the letter LAN builds carry (4.23.1 &lt; 4.23.1a &lt; 4.23.1b &lt; 4.23.2): a LAN build is the release it's
    /// numbered as plus local changes, and a GitHub release always takes a new number. After z: za, zb… (4.34.0za).
    /// </summary>
    public static int Compare(string a, string b)
    {
        int byNumber = (ParseVersion(a) ?? new Version(0, 0, 0)).CompareTo(ParseVersion(b) ?? new Version(0, 0, 0));
        return byNumber != 0 ? byNumber : string.CompareOrdinal(Letters(a), Letters(b));
        static string Letters(string v)
        {
            v = v.Trim();
            int n = v.Length;
            while (n > 0 && char.IsAsciiLetterLower(v[n - 1])) n--;
            return v[n..];
        }
    }

    public static string Display(Version v) => $"{v.Major}.{v.Minor}.{Math.Max(v.Build, 0)}";

    private static HttpClient CreateClient() => DaisysApp.Shared.Network.Http.Client(TimeSpan.FromMinutes(5), "application/vnd.github+json");

    /// <summary>"v1.2.3", "1.2.3-beta" or "1.2.3+sha" → 1.2.3; null if unparseable.</summary>
    public static Version? ParseVersion(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim().TrimStart('v', 'V');
        int cut = text.IndexOfAny(['-', '+', ' ']);
        if (cut >= 0) text = text[..cut];
        text = text.TrimEnd('a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j', 'k', 'l', 'm', 'n', 'o', 'p', 'q', 'r', 's', 't', 'u', 'v', 'w', 'x', 'y', 'z'); // a LAN build's letter
        if (!Version.TryParse(text, out var v)) return null;
        return new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
    }

    /// <summary>
    /// The newest update there is: GitHub's latest release or the share's LAN build (<see cref="LanUpdates"/>), whichever
    /// has the higher version (the same version: the one made last), if it's newer than this build; otherwise null.
    /// <paramref name="staged"/> (the Update task): the LAN build the app staged, not the share's. A failed GitHub check
    /// is thrown only when there's no LAN build either.
    /// </summary>
    public static async Task<UpdateInfo?> CheckAsync(CancellationToken ct = default, bool staged = false)
    {
        var lanCheck = staged ? Task.FromResult(LanUpdates.Staged()) : LanUpdates.CheckAsync(ct);
        UpdateInfo? github = null;
        Exception? failed = null;
        try { github = await CheckGitHubAsync(ct); }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested) { failed = ex; }
        var lan = await lanCheck is { } found ? LanUpdates.Info(found) : null;
        if (lan == null && failed != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failed);
        if (lan == null || github == null) return lan ?? github;
        if (Compare(lan.Shown, github.Shown) is var order && order != 0) return order > 0 ? lan : github;
        return lan.Published > github.Published ? lan : github;
    }

    /// <summary>Returns the latest release if it is newer than this build, otherwise null.</summary>
    private static async Task<UpdateInfo?> CheckGitHubAsync(CancellationToken ct)
    {
        // (a product's releases aren't "latest": its newest of the list)
        bool product = AppPaths.Product != null;
        using var response = await Http.GetAsync($"https://api.github.com/repos/{Releases}/releases" + (product ? "?per_page=100" : "/latest"), ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null; // no releases published yet
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;
        if (product)
        {
            var newest = root.EnumerateArray()
                .Where(r => !r.GetProperty("draft").GetBoolean() && !r.GetProperty("prerelease").GetBoolean() && TagVersion(r.GetProperty("tag_name").GetString()) != null)
                .OrderByDescending(r => TagVersion(r.GetProperty("tag_name").GetString()))
                .FirstOrDefault();
            if (newest.ValueKind != JsonValueKind.Object) return null;
            root = newest;
        }
        string tag = root.GetProperty("tag_name").GetString() ?? "";
        var version = TagVersion(tag);
        if (version == null || Compare(Display(version), CurrentLabel) <= 0) return null;

        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            string name = asset.GetProperty("name").GetString() ?? "";
            if (!name.StartsWith(AppPaths.ShortName + "-Setup-", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                continue;

            string? sha = asset.TryGetProperty("digest", out var d) && d.GetString() is { } digest && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
                ? digest["sha256:".Length..]
                : null;
            return new UpdateInfo(
                version, tag,
                root.GetProperty("html_url").GetString() ?? RepoUrl,
                asset.GetProperty("browser_download_url").GetString()!,
                name,
                asset.GetProperty("size").GetInt64(),
                sha)
            {
                Behind = await CountBehindAsync(version, ct),
                Published = root.TryGetProperty("published_at", out var at) && at.ValueKind == JsonValueKind.String ? at.GetDateTime().ToUniversalTime() : DateTime.MinValue,
            };
        }
        return null; // newer release without an installer attached (yet)
    }

    /// <summary>
    /// The published releases (major, minor and patch alike) newer than this build and no newer than
    /// <paramref name="latest"/>, read from GitHub's release list, newest first; 0 if it can't be read.
    /// </summary>
    private static async Task<int> CountBehindAsync(Version latest, CancellationToken ct)
    {
        try
        {
            var seen = new HashSet<Version>();
            for (int page = 1; page <= 10; page++)
            {
                using var response = await Http.GetAsync($"https://api.github.com/repos/{Releases}/releases?per_page=100&page={page}", ct);
                response.EnsureSuccessStatusCode();
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                bool older = false, any = false;
                foreach (var release in doc.RootElement.EnumerateArray())
                {
                    any = true;
                    if (release.GetProperty("draft").GetBoolean() || release.GetProperty("prerelease").GetBoolean()) continue;
                    var v = TagVersion(release.GetProperty("tag_name").GetString());
                    if (v == null) continue;
                    if (v <= CurrentVersion) older = true;
                    else if (v <= latest) seen.Add(v);
                }
                if (!any || older) break;
            }
            return seen.Count;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logging.Log.App.Warn("Couldn't count the releases since this version", ex);
            return 0;
        }
    }

    /// <summary>Downloads the installer to %TEMP%\DaisysApp-Update (the app's name) and returns its path.</summary>
    public static async Task<string> DownloadAsync(UpdateInfo update, IProgress<double>? progress, CancellationToken ct = default)
    {
        string dir = Path.Combine(Path.GetTempPath(), AppPaths.ShortName + "-Update");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, update.AssetName);
        await DownloadToAsync(update, path, progress == null ? null : progress.Report, ct);
        return path;
    }

    /// <summary>How long a download may go without receiving anything before it's tried again from where it got to.</summary>
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);
    private const int Attempts = 4;

    /// <summary>
    /// Downloads the installer to <paramref name="path"/> and checks its SHA-256 (when GitHub gives one). A connection that
    /// stops sending for 30 seconds (or drops) is opened again and the download carries on from where it got to (an
    /// HTTP range request), up to four tries. <paramref name="progress"/> (0–1) is called on the downloading thread.
    /// </summary>
    private static async Task DownloadToAsync(UpdateInfo update, string path, Action<double>? progress, CancellationToken ct = default)
    {
        long done = 0, total = update.Size;
        if (File.Exists(path)) File.Delete(path);
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, update.AssetUrl);
                if (done > 0) request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(done, null);
                using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
                stall.CancelAfter(StallTimeout);
                using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stall.Token);
                response.EnsureSuccessStatusCode();
                // a server that ignores the range starts again from the beginning
                bool resumed = done > 0 && response.StatusCode == HttpStatusCode.PartialContent;
                if (!resumed) done = 0;
                if (!resumed && response.Content.Headers.ContentLength is { } length) total = length;
                await using var source = await response.Content.ReadAsStreamAsync(stall.Token);
                await using var file = new FileStream(path, resumed ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None);
                var buffer = new byte[81920];
                int read;
                while (true)
                {
                    stall.CancelAfter(StallTimeout); // the clock starts again with each piece that arrives
                    read = await source.ReadAsync(buffer, stall.Token);
                    if (read == 0) break;
                    await file.WriteAsync(buffer.AsMemory(0, read), ct);
                    done += read;
                    if (total > 0) progress?.Invoke(Math.Min(1, (double)done / total));
                }
                if (total > 0 && done < total) throw new IOException($"The download ended early ({done} of {total} bytes).");
                break;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested && attempt < Attempts && ex is HttpRequestException or IOException or OperationCanceledException)
            {
                Logging.Log.App.Warn($"Update download: try {attempt} stopped at {done} of {total} bytes ({ex.Message}); trying again");
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt), ct);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new TimeoutException(T("The download stopped (nothing arrived for 30 seconds, four times)."));
            }
        }

        if (update.Sha256 != null)
        {
            await using var check = File.OpenRead(path);
            string actual = Convert.ToHexString(await SHA256.HashDataAsync(check, ct));
            if (!actual.Equals(update.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(path);
                throw new InvalidOperationException(T("The downloaded installer failed its integrity check."));
            }
        }
    }

    /// <summary>
    /// Starts the installer silently (Windows asks for admin approval). <paramref name="quiet"/>: no window at all
    /// (/VERYSILENT), as for a quick update; else its progress shows (/SILENT). The caller should then exit.
    /// </summary>
    public static void LaunchInstaller(string path, bool quiet = false) =>
        Process.Start(new ProcessStartInfo(path, (quiet ? "/VERYSILENT" : "/SILENT") + " /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS") { UseShellExecute = true });

    // ---------------------------------------------------------------- updating without Windows' question

    /// <summary>
    /// The installer registers two tasks for the user who installed (Task Scheduler, a folder named after the app:
    /// DaisysApp, or Wrapper for the wrapper): "Update" runs
    /// DaisysApp.exe --install-update with the highest rights the user has, so a quick update needs no admin prompt;
    /// "Start" runs the app with ordinary rights, which the installer uses to start it again afterwards. The elevated
    /// copy only ever installs the newest release it finds on GitHub itself, so starting the task can't make it run
    /// anything else.
    /// </summary>
    public static string UpdateTaskName => $@"{AppPaths.ShortName}\Update";

    /// <summary>What the elevated updater is doing, in {app}\updates\status.json (readable by the app, writable only by admins).</summary>
    public sealed record Status(string Stage, double Progress, string? Version, string? Error, DateTime At);

    private static string UpdatesFolder => Path.Combine(AppContext.BaseDirectory, "updates");
    private static string StatusFile => Path.Combine(UpdatesFolder, "status.json");

    /// <summary>The elevated updater's last status, or null if there's none (or it can't be read yet).</summary>
    public static Status? ReadStatus()
    {
        try
        {
            if (!File.Exists(StatusFile)) return null;
            // shared for writing and deleting, so the updater can replace it while it's being read
            using var stream = new FileStream(StatusFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return JsonSerializer.Deserialize<Status>(reader.ReadToEnd());
        }
        catch { return null; }
    }

    /// <summary>Starts the Update task; false if it isn't there (an install from before 0.44, or another user's).</summary>
    public static bool StartUpdateTask() => StartTask("Update");

    /// <summary>Starts one of the app's tasks (Update, Start); false if it isn't there.</summary>
    public static bool StartTask(string name)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), $"/run /tn \"{AppPaths.ShortName}\\{name}\"")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            });
            if (p == null) return false;
            if (!p.WaitForExit(10000)) return false;
            return p.ExitCode == 0;
        }
        catch { return false; }
    }

    /// <summary>
    /// DaisysApp.exe --install-update (run by the Update task, elevated): a LAN build the app staged, if that's the
    /// newest, is checked and put in place (<see cref="LanUpdates.Install"/>); else it finds the newest release on GitHub, downloads
    /// its installer into {app}\updates (where only admins can write), checks its SHA-256 and starts it with no window
    /// (/VERYSILENT); the installer closes the app, upgrades it and starts it again with the Start task. Each step goes
    /// to the status file for the app to show. Returns the exit code.
    /// </summary>
    public static int RunElevatedUpdate()
    {
        try
        {
            // (since 4.35.1b) started only to add the Input task, which a LAN build's PC hasn't got from the installer
            if (Shared.Win32.AdminInput.TaskRequested()) return Shared.Win32.AdminInput.AddTask(UpdatesFolder);
            Directory.CreateDirectory(UpdatesFolder);
            WriteStatus("checking", 0, null, null);
            var update = CheckAsync(staged: true).GetAwaiter().GetResult();
            if (update == null) { WriteStatus("uptodate", 1, CurrentLabel, null); return 0; }
            if (update.Lan is { } lan)
            {
                string lanVersion = update.Shown;
                return LanUpdates.Install(lan, (stage, f) => WriteStatus(stage, f, lanVersion, null));
            }
            // only GitHub's own download links for this repository
            if (!Uri.TryCreate(update.AssetUrl, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps ||
                !url.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
                !url.AbsolutePath.StartsWith($"/{Releases}/releases/download/", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Unexpected download address: " + update.AssetUrl);
            foreach (var old in Directory.EnumerateFiles(UpdatesFolder, "*.exe")) { try { File.Delete(old); } catch { } }

            string version = Display(update.Version);
            string path = Path.Combine(UpdatesFolder, Path.GetFileName(update.AssetName));
            // written on the downloading thread itself, at most about three times a second: a Progress<T> ran each report
            // on its own thread pool thread, and two at once (or the app reading the file) crashed the updater (0.54)
            var last = DateTime.MinValue;
            WriteStatus("downloading", 0, version, null);
            DownloadToAsync(update, path, f =>
            {
                if ((DateTime.UtcNow - last).TotalMilliseconds < 300) return;
                last = DateTime.UtcNow;
                WriteStatus("downloading", f, version, null);
            }).GetAwaiter().GetResult();
            WriteStatus("installing", 1, version, null);
            Logging.Log.App.Info($"Quick update: installing {version} from {path}");
            Process.Start(new ProcessStartInfo(path, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /FROMTASK") { UseShellExecute = false, WorkingDirectory = UpdatesFolder });
            return 0;
        }
        catch (Exception ex)
        {
            Logging.Log.App.Error("Quick update failed", ex);
            try { WriteStatus("failed", 0, null, ex.Message); } catch { }
            return 1;
        }
    }

    /// <summary>
    /// Writes the status file (a temporary file moved over it, so the app never reads half of one). The app may have it
    /// open just then, so it's tried a few times; a status that can't be written is skipped, never fatal: the next one
    /// gets through.
    /// </summary>
    private static readonly object statusGate = new();

    private static void WriteStatus(string stage, double progress, string? version, string? error)
    {
        lock (statusGate)
        {
            string temp = StatusFile + ".tmp";
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    File.WriteAllText(temp, JsonSerializer.Serialize(new Status(stage, progress, version, error, DateTime.UtcNow)));
                    File.Move(temp, StatusFile, overwrite: true);
                    return;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Thread.Sleep(40);
                }
            }
        }
    }

    public static void OpenInBrowser(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}
