using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace DaisysApp.Applets.Tools.Downloader;

/// <summary>One version of a video YouTube has: a picture (with or without sound) or a sound.</summary>
public sealed record MediaVersion(string Id, bool HasVideo, bool HasAudio, int Width, int Height, double Fps, string VideoCodec, string AudioCodec, bool Hdr, long Bytes, double Kbps, string Ext, string Language)
{
    private int Lines => Math.Min(Width, Height);

    public string Name => HasVideo
        ? $"{Lines}p{(Fps > 31 ? Math.Round(Fps).ToString("0") : "")}{(Hdr ? " HDR" : "")}"
        : T("Audio") + (Language.Length > 0 ? $" ({Language})" : "");

    public string Codec => HasVideo ? VideoCodec + (HasAudio ? " + " + AudioCodec : "") : AudioCodec;
    public string Size => Bytes > 0 ? Sizes.Bytes(Bytes) : "";
    public string Rate => Kbps <= 0 ? "" : Kbps >= 1000 ? F("{0:0.0} Mbps", Kbps / 1000) : F("{0:0} kbps", Kbps);
    public string Short => $"{Name} {Codec}";

    /// <summary>The versions in yt-dlp's JSON of a video, the best first, sounds after pictures. Left out: storyboards, the sounds with
    /// their loudness levelled (DRC), and a stream of what's also there as a file.</summary>
    public static List<MediaVersion> Read(JsonElement video)
    {
        var all = new List<(MediaVersion V, bool Stream)>();
        if (!video.TryGetProperty("formats", out var formats) || formats.ValueKind != JsonValueKind.Array) return [];
        int languages = formats.EnumerateArray().Where(f => Json.Text(f, "vcodec") == "none" && Json.Text(f, "acodec") != "none")
            .Select(f => Json.Text(f, "language")).Where(l => l.Length > 0).Distinct().Count();
        foreach (var f in formats.EnumerateArray())
        {
            string id = Json.Text(f, "format_id"), v = Json.Text(f, "vcodec"), a = Json.Text(f, "acodec");
            // (a stream's sound has no codec named)
            bool hasV = v.Length > 0 && v != "none", hasA = a.Length > 0 && a != "none";
            if (!hasV && !hasA || id.Contains("-drc")) continue;
            long bytes = (long)Json.Number(f, "filesize");
            if (bytes == 0) bytes = (long)Json.Number(f, "filesize_approx");
            all.Add((new MediaVersion(id, hasV, hasA, (int)Json.Number(f, "width"), (int)Json.Number(f, "height"), Json.Number(f, "fps"), CodecName(v), CodecName(a),
                Json.Text(f, "dynamic_range") is { Length: > 0 } and not "SDR", bytes, Json.Number(f, "tbr"), Json.Text(f, "ext"), languages > 1 ? Json.Text(f, "language") : ""),
                Json.Text(f, "protocol").StartsWith("m3u8")));
        }
        return all.Where(x => !x.Stream || !all.Any(y => !y.Stream && y.V.HasVideo == x.V.HasVideo && y.V.Lines == x.V.Lines && y.V.VideoCodec == x.V.VideoCodec && y.V.Hdr == x.V.Hdr && y.V.Fps >= x.V.Fps - 1))
            .Select(x => x.V)
            .OrderByDescending(v => v.HasVideo).ThenByDescending(v => v.Lines).ThenByDescending(v => Math.Round(v.Fps)).ThenByDescending(v => v.Hdr).ThenByDescending(v => v.Kbps).ToList();
    }

    private static string CodecName(string c) => c.Split('.')[0] switch
    {
        "avc1" or "avc3" => "H.264", "av01" => "AV1", "vp9" or "vp09" => "VP9", "hev1" or "hvc1" => "H.265",
        "mp4a" => "AAC", "opus" => "Opus", "ac-3" => "AC-3", "ec-3" => "E-AC-3", "none" => "", var o => o,
    };
}

/// <summary>What to take of a video: a version picked, or the best that fits the options.</summary>
public sealed record Pick(MediaVersion? Version, bool AudioOnly, int MaxHeight, bool Mp4, string AudioType)
{
    private bool Sound => Version != null ? !Version.HasVideo : AudioOnly;

    /// <summary>What tells one of a video's downloads from another.</summary>
    public string Key => Version != null ? Version.Id + (Sound ? "/" + AudioType : "") : AudioOnly ? "audio/" + AudioType : $"video/{MaxHeight}{(Mp4 ? "/mp4" : "")}";

    /// <summary>yt-dlp's options for it.</summary>
    public IEnumerable<string> Args(bool details)
    {
        if (Sound)
        {
            yield return "-f";
            yield return Version?.Id ?? (AudioType == "m4a" ? "ba[ext=m4a]/ba/b" : "ba/b");
            yield return "-x";
            yield return "--audio-format";
            yield return AudioType;
            yield return "--audio-quality";
            yield return "0";
        }
        else
        {
            yield return "-f";
            yield return Version is { } v
                ? v.HasAudio ? v.Id : v.VideoCodec == "H.264" ? $"{v.Id}+ba[ext=m4a]/{v.Id}+ba/{v.Id}" : $"{v.Id}+ba/{v.Id}"
                : Mp4 ? "bv*[vcodec^=avc1]+ba[ext=m4a]/b[vcodec^=avc1]/bv*+ba/b" : "bv*+ba/b";
            // ("res" is the short side, so a Short counts by its width; when nothing's that small, the smallest)
            if (Version == null && MaxHeight > 0) { yield return "-S"; yield return "res:" + MaxHeight; }
            yield return "--merge-output-format";
            yield return "mp4/mkv";
            yield return "--remux-video";
            yield return "webm>mkv";
        }
        if (!details) yield break;
        yield return "--embed-metadata";
        if (Sound && AudioType == "wav") yield break; // (a WAV holds no picture)
        yield return "--embed-thumbnail";
        yield return "--convert-thumbnails";
        yield return "jpg";
    }
}

public enum MediaState { Idle, Waiting, Working, Done, Failed }

/// <summary>A video in the list.</summary>
public sealed class MediaItem : INotifyPropertyChanged
{
    public required string Id { get; init; }
    public string Title { get; set; } = "";
    public string Channel { get; init; } = "";
    public double Seconds { get; init; }

    /// <summary>Its number in the playlist (0: not from one), and how many digits that's written with.</summary>
    public int Number { get; init; }
    public int Digits { get; init; } = 2;
    public string List { get; init; } = "";
    public string Url => "https://www.youtube.com/watch?v=" + Id;
    public string Length => Seconds > 0 ? Sizes.Duration(TimeSpan.FromSeconds(Math.Round(Seconds))) : "";
    public string NumberText => Number > 0 ? Number.ToString() : "";

    /// <summary>Its versions, once they've been looked up.</summary>
    public List<MediaVersion>? Versions { get; set; }

    private bool ticked = true;
    public bool Ticked { get => ticked; set { if (ticked != value) { ticked = value; Changed(); } } }

    private MediaVersion? version;
    /// <summary>The version picked, or null for the options' best.</summary>
    public MediaVersion? Version { get => version; set { version = value; Changed(); Changed(nameof(VersionText)); } }
    public string VersionText => version?.Short ?? T("Auto");

    private MediaState state;
    public MediaState State { get => state; set { state = value; Changed(); Changed(nameof(Busy)); Changed(nameof(Failed)); } }
    public bool Busy => state is MediaState.Working;
    public bool Failed => state is MediaState.Failed;
    public bool Active => state is MediaState.Waiting or MediaState.Working;

    private string status = "";
    public string Status { get => status; set { if (status != value) { status = value; Changed(); } } }

    private double progress;
    public double Progress { get => progress; set { progress = value; Changed(); } }

    /// <summary>The file made.</summary>
    public string? File { get; set; }
    internal CancellationTokenSource? Cancel { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>What an address turned out to be.</summary>
internal sealed record Found(string Title, bool IsList, List<MediaItem> Items);

internal static class Lookup
{
    /// <summary>The address as it's asked for, and the video in it to tick alone when it's one of a playlist's; null when it isn't YouTube's.</summary>
    public static (string Url, string? Only)? Address(string text)
    {
        text = text.Trim();
        // (a Markdown link, as copied from some pages: its address)
        if (System.Text.RegularExpressions.Regex.Match(text, @"\]\((https?://[^)\s]+)\)") is { Success: true } m) text = m.Groups[1].Value;
        if (!text.Contains("://")) text = "https://" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var u) || u.Scheme is not ("https" or "http")) return null;
        string host = u.Host.ToLowerInvariant();
        bool brief = host is "youtu.be" or "www.youtu.be";
        if (!brief && host != "youtube.com" && !host.EndsWith(".youtube.com")) return null;
        var q = u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)).Where(p => p.Length == 2)
            .GroupBy(p => p[0]).ToDictionary(g => g.Key, g => Uri.UnescapeDataString(g.First()[1]));
        string? video = brief ? u.AbsolutePath.Trim('/') : u.AbsolutePath == "/watch" ? q.GetValueOrDefault("v") : null;
        string? list = q.GetValueOrDefault("list");
        // (RD…: a mix YouTube makes up as it's played, without an end)
        if (list != null && list.StartsWith("RD")) list = null;
        if (video is { Length: > 0 })
            return list != null ? ("https://www.youtube.com/playlist?list=" + Uri.EscapeDataString(list), video) : ("https://www.youtube.com/watch?v=" + Uri.EscapeDataString(video), null);
        return (u.AbsoluteUri, null);
    }

    public static async Task<Found> Get(DownloaderSettings s, string url, CancellationToken cancel)
    {
        using var doc = await Dump(s, url, ["--flat-playlist"], cancel);
        var root = doc.RootElement;
        if (Json.Text(root, "_type") != "playlist")
        {
            var one = new MediaItem { Id = Json.Text(root, "id"), Title = Json.Text(root, "title"), Channel = Json.Text(root, "channel"), Seconds = Json.Number(root, "duration"), Versions = MediaVersion.Read(root) };
            return new Found(one.Title, false, [one]);
        }
        // (a channel is a playlist of its tabs' playlists: Videos, Live, Shorts)
        var entries = new List<JsonElement>();
        void Add(JsonElement list)
        {
            if (!list.TryGetProperty("entries", out var es) || es.ValueKind != JsonValueKind.Array) return;
            foreach (var e in es.EnumerateArray())
                if (e.ValueKind != JsonValueKind.Object) continue;
                else if (Json.Text(e, "_type") == "playlist") Add(e);
                else if (Json.Text(e, "ie_key") is "Youtube" or "") entries.Add(e);
        }
        Add(root);
        string title = Json.Text(root, "title");
        int digits = Math.Max(2, entries.Count.ToString().Length);
        var items = entries.Select((e, i) => new MediaItem
        {
            Id = Json.Text(e, "id"), Title = Json.Text(e, "title") is { Length: > 0 } t ? t : Json.Text(e, "id"),
            Channel = Json.Text(e, "channel") is { Length: > 0 } c ? c : Json.Text(root, "channel"),
            Seconds = Json.Number(e, "duration"), Number = i + 1, Digits = digits, List = title,
        }).Where(i => i.Id.Length > 0).ToList();
        foreach (var i in items) if (i.Title is "[Private video]" or "[Deleted video]") i.Ticked = false;
        return new Found(title, true, items);
    }

    public static async Task<List<MediaVersion>> Versions(DownloaderSettings s, MediaItem item, CancellationToken cancel)
    {
        using var doc = await Dump(s, item.Url, ["--no-playlist"], cancel);
        return MediaVersion.Read(doc.RootElement);
    }

    private static async Task<JsonDocument> Dump(DownloaderSettings s, string url, string[] args, CancellationToken cancel)
    {
        string json = "";
        // (--ignore-no-formats-error isn't given: a video that can't be had says why)
        await YtDlp.Run(s, [.. args, "-J"], url, l => { if (l.StartsWith('{')) json = l; }, cancel);
        return json.Length > 0 ? JsonDocument.Parse(json) : throw new InvalidDataException(T("Nothing found there"));
    }
}

internal static class Json
{
    public static string Text(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
    public static double Number(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
}
