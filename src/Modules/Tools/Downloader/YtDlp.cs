using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using DaisysApp.Logging;
using DaisysApp.Shared.Network;
using DaisysApp.Shared.Video;

namespace DaisysApp.Applets.Tools.Downloader;

/// <summary>
/// The programs that do the work, kept in %LOCALAPPDATA%\DaisysApp\Downloader: yt-dlp (which knows YouTube), Deno
/// (which yt-dlp runs YouTube's scripts with) and FFmpeg (which joins the picture and the sound; Core's one copy).
/// Fetched from their makers' GitHub releases the first time, checked against the SHA-256 GitHub gives; yt-dlp is looked
/// for again once a day, since YouTube changes and an old one stops working.
/// </summary>
internal static class YtDlp
{
    private static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "Downloader");
    private static string Exe => Path.Combine(Root, "yt-dlp.exe");
    private static string Deno => Path.Combine(Root, "deno.exe");
    private static string VersionsFile => Path.Combine(Root, "versions.json");

    private sealed class Versions
    {
        public string YtDlp { get; set; } = "";
        public string Deno { get; set; } = "";
        public DateTime Checked { get; set; }
    }

    private static readonly SemaphoreSlim gate = new(1, 1);
    private static readonly HashSet<Process> running = new();

    private static Versions Read()
    {
        try { return JsonSerializer.Deserialize<Versions>(File.ReadAllText(VersionsFile)) ?? new(); } catch { return new(); }
    }

    /// <summary>"2026.12.12", or "" when it isn't there yet.</summary>
    public static string Version => File.Exists(Exe) ? Read().YtDlp : "";

    /// <summary>Everything there and yt-dlp no older than a day's look; <paramref name="status"/> says what's being fetched.</summary>
    public static async Task Ready(Action<string> status, CancellationToken cancel, bool look = false)
    {
        await gate.WaitAsync(cancel);
        try
        {
            Directory.CreateDirectory(Root);
            var v = Read();
            if (look || !File.Exists(Exe) || DateTime.UtcNow - v.Checked > TimeSpan.FromDays(1))
            {
                try
                {
                    var (tag, url, sha) = await Latest("yt-dlp/yt-dlp", "yt-dlp.exe", cancel);
                    if (tag != v.YtDlp || !File.Exists(Exe))
                    {
                        // (one in use can't be replaced: it's put in place at the next look)
                        if (Busy && File.Exists(Exe)) return;
                        await Download.File(url, Exe, sha, Progress(status, "yt-dlp"), cancel);
                        v.YtDlp = tag;
                        Log.Here.Info($"Downloader: yt-dlp {tag}");
                    }
                    v.Checked = DateTime.UtcNow;
                    Save(v);
                }
                catch (Exception ex) when (File.Exists(Exe) && !look && ex is not OperationCanceledException)
                {
                    Log.Here.Warn("Downloader: couldn't look for a newer yt-dlp: " + ex.Message);
                }
            }
            if (!File.Exists(Deno))
            {
                var (tag, url, sha) = await Latest("denoland/deno", "deno-x86_64-pc-windows-msvc.zip", cancel);
                string zip = Path.Combine(Root, "deno.zip");
                await Download.File(url, zip, sha, Progress(status, "Deno"), cancel);
                await Task.Run(() =>
                {
                    using var a = ZipFile.OpenRead(zip);
                    string part = Deno + ".part";
                    a.Entries.First(e => e.Name == "deno.exe").ExtractToFile(part, true);
                    File.Move(part, Deno, true);
                }, cancel);
                File.Delete(zip);
                v.Deno = tag;
                Save(v);
                Log.Here.Info($"Downloader: Deno {tag}");
            }
            if (Ffmpeg() == null)
                await FfmpegFiles.DownloadAsync(p => status(F("Getting {0}… {1}", "FFmpeg", Sizes.Percent(p))), cancel);
        }
        finally { gate.Release(); }
    }

    private static void Save(Versions v) => File.WriteAllText(VersionsFile, JsonSerializer.Serialize(v));

    /// <summary>FFmpeg with its ffprobe, which yt-dlp needs too.</summary>
    private static string? Ffmpeg() => FfmpegFiles.Find() is { } f && FfmpegFiles.Probe(f) != null ? f : null;

    private static bool Busy { get { lock (running) return running.Count > 0; } }

    private static Action<long, long> Progress(Action<string> status, string name)
    {
        long last = 0;
        return (got, total) =>
        {
            long now = Environment.TickCount64;
            if (now - last < 100) return;
            last = now;
            status(F("Getting {0}… {1}", name, total > 0 ? Sizes.Percent(got / (double)total) : Sizes.Bytes(got)));
        };
    }

    /// <summary>A repository's newest release: its tag, and the named file's address and SHA-256.</summary>
    private static async Task<(string Tag, string Url, string Sha)> Latest(string repo, string file, CancellationToken cancel)
    {
        using var http = Http.Client(30);
        using var doc = JsonDocument.Parse(await http.GetStringAsync($"https://api.github.com/repos/{repo}/releases/latest", cancel));
        foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
        {
            if (a.GetProperty("name").GetString() != file) continue;
            string digest = a.GetProperty("digest").GetString() ?? "";
            if (!digest.StartsWith("sha256:")) break;
            return (doc.RootElement.GetProperty("tag_name").GetString()!, a.GetProperty("browser_download_url").GetString()!, digest["sha256:".Length..]);
        }
        throw new InvalidDataException(F("{0} isn't in its latest release", file));
    }

    /// <summary>Runs yt-dlp on an address, each line it prints given to <paramref name="line"/> (off the UI thread);
    /// throws with what it said went wrong.</summary>
    public static async Task Run(DownloaderSettings s, IEnumerable<string> args, string url, Action<string> line, CancellationToken cancel)
    {
        var psi = new ProcessStartInfo(Exe)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = Root,
        };
        // (its own settings file and plugins, if the user has yt-dlp too, stay out of this)
        foreach (string a in new[] { "--ignore-config", "--no-plugin-dirs", "--encoding", "utf-8", "--no-colors", "--no-update", "--js-runtimes", "deno:" + Deno }) psi.ArgumentList.Add(a);
        if (Ffmpeg() is { } ff) { psi.ArgumentList.Add("--ffmpeg-location"); psi.ArgumentList.Add(Path.GetDirectoryName(ff)!); }
        string? cookies = null;
        if (s.Cookies == CookieSource.Firefox) { psi.ArgumentList.Add("--cookies-from-browser"); psi.ArgumentList.Add("firefox"); }
        else if (s.Cookies == CookieSource.File && File.Exists(s.CookieFile))
        {
            // (a copy: yt-dlp writes the file back when it ends, and several run at once)
            cookies = Path.Combine(Root, $"cookies-{Guid.NewGuid():N}.txt");
            File.Copy(s.CookieFile, cookies);
            psi.ArgumentList.Add("--cookies");
            psi.ArgumentList.Add(cookies);
        }
        foreach (string a in args) psi.ArgumentList.Add(a);
        psi.ArgumentList.Add("--");
        psi.ArgumentList.Add(url);
        string error = "";
        using var p = new Process { StartInfo = psi };
        try
        {
            p.Start();
            lock (running) running.Add(p);
            p.StandardInput.Close();
            var errors = Task.Run(async () =>
            {
                while (await p.StandardError.ReadLineAsync() is { } l)
                {
                    if (l.StartsWith("ERROR:")) error = l["ERROR:".Length..].Trim();
                    if (l.StartsWith('@')) line(l); // (the finishing steps' lines come this way)
                    else if (l.Length > 0) Log.Here.Debug(() => "yt-dlp: " + l);
                }
            });
            using var stop = cancel.Register(() => { try { p.Kill(true); } catch { } });
            while (await p.StandardOutput.ReadLineAsync().ConfigureAwait(false) is { } l) line(l);
            await errors.ConfigureAwait(false);
            await p.WaitForExitAsync().ConfigureAwait(false);
            cancel.ThrowIfCancellationRequested();
            if (p.ExitCode != 0) throw new InvalidOperationException(Plain(error.Length > 0 ? error : F("yt-dlp ended with code {0}", p.ExitCode)));
        }
        finally
        {
            lock (running) running.Remove(p);
            if (cookies != null) try { File.Delete(cookies); } catch { }
        }
    }

    /// <summary>"[youtube] dQw4…: Private video. Sign in if…" without its tag and yt-dlp's own advice.</summary>
    private static string Plain(string error)
    {
        error = System.Text.RegularExpressions.Regex.Replace(error, @"^\[[^\]]+\]\s*([\w-]{6,}:\s*)?", "");
        foreach (string cut in new[] { " Use --cookies", " See  http", " See http", "; please report", " (caused by" })
            if (error.IndexOf(cut, StringComparison.Ordinal) is > 0 and var i) error = error[..i];
        return error.Trim();
    }
}
