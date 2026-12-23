using System.IO;
using System.IO.Compression;
using DaisysApp.Logging;
using DaisysApp.Shared.Network;

namespace DaisysApp.Shared.Video;

/// <summary>
/// FFmpeg's programs, one copy for every module that runs them (Plex → Scanner, Tools → Downloader): the one picked, the
/// one downloaded to %LOCALAPPDATA%\DaisysApp\ffmpeg, or one on the PATH. The download is gyan.dev's essentials build of
/// FFmpeg 7.1: later builds need NVIDIA's driver 570 or newer for NVENC, which GTX 10-series cards (Pascal) never got.
/// (Plex's until Core 0.72.)
/// </summary>
public static class FfmpegFiles
{
    public const string DownloadUrl = "https://github.com/GyanD/codexffmpeg/releases/download/7.1/ffmpeg-7.1-essentials_build.zip";
    private const string Sha256 = "fa7d4d7e795db0e2503f49f105f46ed5852386f0cfdd819899be3b65ebde24fc";
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "ffmpeg");

    /// <summary>ffmpeg.exe (<paramref name="picked"/> if that's there), or null if there's none.</summary>
    public static string? Find(string? picked = null)
    {
        if (picked?.Trim() is { Length: > 0 } p && File.Exists(p)) return p;
        string mine = Path.Combine(Folder, "ffmpeg.exe");
        if (File.Exists(mine)) return mine;
        foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            try { string f = Path.Combine(dir.Trim(), "ffmpeg.exe"); if (File.Exists(f)) return f; } catch { }
        }
        return null;
    }

    /// <summary>ffprobe.exe beside it.</summary>
    public static string? Probe(string ffmpeg) => Path.Combine(Path.GetDirectoryName(ffmpeg) ?? "", "ffprobe.exe") is var p && File.Exists(p) ? p : null;

    /// <summary>Downloads and unpacks FFmpeg to <see cref="Folder"/>; <paramref name="progress"/> 0–1.</summary>
    public static async Task DownloadAsync(Action<double> progress, CancellationToken cancel)
    {
        string zip = Path.Combine(Folder, "ffmpeg.zip");
        await Download.File(DownloadUrl, zip, Sha256, (got, total) => { if (total > 0) progress(got / (double)total); }, cancel);
        await Task.Run(() =>
        {
            using var a = ZipFile.OpenRead(zip);
            // (ffmpeg.exe last: it's what Find looks for, so a stopped unpacking isn't taken for a whole one)
            foreach (var e in a.Entries.Where(e => e.FullName.Contains("/bin/") && e.Name is "ffmpeg.exe" or "ffprobe.exe").OrderBy(e => e.Name == "ffmpeg.exe"))
                e.ExtractToFile(Path.Combine(Folder, e.Name), true);
            a.Entries.FirstOrDefault(e => e.Name == "LICENSE")?.ExtractToFile(Path.Combine(Folder, "LICENSE.txt"), true);
        }, cancel);
        File.Delete(zip);
        Log.Here.Info($"FFmpeg downloaded to {Folder}");
    }
}
