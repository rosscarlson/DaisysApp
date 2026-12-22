using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DaisysApp.Settings;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>An instrument the model gives: its file's name, what it's called and its lane's colour.</summary>
public sealed record Stem(string Id, string Name, string Color);

public static class Stems
{
    /// <summary>In the model's order (htdemucs_6s: drums, bass, other, vocals, guitar, piano).</summary>
    public static readonly Stem[] All =
    {
        new("drums", T("Drums"), "#E0A040"),
        new("bass", T("Bass"), "#B070E0"),
        new("other", T("Other"), "#8090A0"),
        new("vocals", T("Vocals"), "#E05A70"),
        new("guitar", T("Guitar"), "#50B860"),
        new("piano", T("Piano"), "#4A9AE0"),
        new(LeadSplit.Id, T("Sax"), "#E8C040"),
    };

    /// <summary>How many of <see cref="All"/> the model gives; the rest are made from them (Sax from Other: LeadSplit).</summary>
    public const int FromModel = 6;

    /// <summary>The order the lanes are shown in: the sax and vocals first, as the ones most often turned off.</summary>
    public static readonly int[] Shown = { 6, 3, 4, 5, 1, 0, 2 };
}

/// <summary>Where the module keeps what it downloads and makes (%LOCALAPPDATA%\DaisysApp\Music).</summary>
public static class MusicPaths
{
    public static string Root { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "Music");
    public static string Songs => Path.Combine(Root, "Songs");
    public static string Models => Path.Combine(Root, "Models");
    public static string Gpu => Path.Combine(Root, "GPU");
}

/// <summary>One split song: its folder (an instrument's WAV each, peaks.bin, result.json) and song.json.</summary>
public sealed class Song
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Source { get; set; } = "";
    public DateTime Added { get; set; }
    public long Frames { get; set; }
    public string Engine { get; set; } = "";
    public double SplitSeconds { get; set; }
    /// <summary>Each instrument's volume (0–1.5) and whether it's muted or soloed, by its id: kept with the song.</summary>
    public Dictionary<string, double> Volumes { get; set; } = new();
    public HashSet<string> Muted { get; set; } = new();
    public HashSet<string> Solo { get; set; } = new();
    public double LoopStart { get; set; } = -1;
    public double LoopEnd { get; set; } = -1;
    public bool Loop { get; set; }
    /// <summary>Which <see cref="LeadSplit.Version"/> took the sax out of Other (0: not yet).</summary>
    public int Sax { get; set; }

    [JsonIgnore]
    public string Folder => Path.Combine(MusicPaths.Songs, Id);
    [JsonIgnore]
    public double Duration => Frames / (double)SeparateTask.Rate;

    /// <summary>Whether the model's instruments are all there and the split finished (Sax is made when it's opened, if need be).</summary>
    [JsonIgnore]
    public bool Complete =>
        Frames > 0 && Stems.All.Take(Stems.FromModel).All(s => File.Exists(Path.Combine(Folder, s.Id + ".wav")));

    /// <summary>Whether the sax still has to be taken out of Other (a song split before 4.32.0e, or by an older way).</summary>
    [JsonIgnore]
    public bool NeedsSax => Sax < LeadSplit.Version;

    public double Volume(string stem) => Volumes.TryGetValue(stem, out var v) ? v : 1.0;

    /// <summary>A song's id, from its file (path, size and time), so the same file is found split again.</summary>
    public static string IdFor(string path)
    {
        var f = new FileInfo(path);
        string key = $"{f.FullName.ToLowerInvariant()}|{f.Length}|{f.LastWriteTimeUtc.Ticks}";
        return Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(key)))[..16].ToLowerInvariant();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, "song.json"), JsonSerializer.Serialize(this, Json));
        }
        catch (Exception ex) { Logging.Log.Here.Warn("Music → Tracker: couldn't save " + Title + ": " + ex.Message); }
    }

    /// <summary>Saved a moment after the last change (a slider being dragged).</summary>
    public void SaveSoon() => (saver ??= new Debounce(800, Save)).Poke();
    private Debounce? saver;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static Song? Load(string folder)
    {
        try
        {
            var s = JsonSerializer.Deserialize<Song>(File.ReadAllText(Path.Combine(folder, "song.json")));
            return s is { Id.Length: > 0 } ? s : null;
        }
        catch { return null; }
    }

    /// <summary>Every song split so far, newest first.</summary>
    public static List<Song> All()
    {
        var list = new List<Song>();
        if (!Directory.Exists(MusicPaths.Songs)) return list;
        foreach (var d in Directory.EnumerateDirectories(MusicPaths.Songs))
            if (Load(d) is { } s && s.Complete) list.Add(s);
        return list.OrderByDescending(s => s.Added).ToList();
    }
}
