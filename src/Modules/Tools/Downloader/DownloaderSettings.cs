using System.IO;
using DaisysApp.Settings;

namespace DaisysApp.Applets.Tools.Downloader;

/// <summary>What the videos' sign-in comes from, for private and age-restricted ones.</summary>
public enum CookieSource { None, Firefox, File }

/// <summary>Saved in %APPDATA%\DaisysApp\Downloader.json.</summary>
public sealed class DownloaderSettings
{
    private const string FileName = "Downloader";

    public string Folder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "YouTube");
    public bool AudioOnly { get; set; }

    /// <summary>The tallest picture taken (its short side: a Short's 1080 × 1920 is 1080p); 0 = the best there is.</summary>
    public int MaxHeight { get; set; }

    /// <summary>H.264 and AAC in an MP4, which everything plays (YouTube has those up to 1080p).</summary>
    public bool Mp4 { get; set; }

    /// <summary>"best" (as YouTube has it), "m4a", "mp3" or "wav".</summary>
    public string AudioType { get; set; } = "best";

    /// <summary>A playlist's files go in a folder of its name.</summary>
    public bool ListFolder { get; set; } = true;
    public bool Numbered { get; set; }

    // Settings → Tools → Downloader
    public int AtOnce { get; set; } = 2;
    public bool Details { get; set; } = true;
    public CookieSource Cookies { get; set; }
    public string CookieFile { get; set; } = "";

    /// <summary>What was downloaded, so a list got again skips what's already there.</summary>
    public List<DoneFile> Done { get; set; } = new();

    public sealed class DoneFile
    {
        /// <summary>The video and what was taken of it (<see cref="Pick.Key"/>).</summary>
        public string Key { get; set; } = "";
        public string Path { get; set; } = "";
    }

    public static DownloaderSettings Load() => JsonStore.Load<DownloaderSettings>(FileName);
    public void Save() => JsonStore.Save(FileName, this);
}
