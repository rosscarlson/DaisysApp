using DaisysApp.Settings;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>Saved in %APPDATA%\DaisysApp\MusicTracker.json (each song's mix is kept with the song: Song).</summary>
public sealed class TrackerSettings
{
    private const string FileName = "MusicTracker";

    /// <summary>What splits songs: "auto" (the NVIDIA GPU when its pack is installed, else the CPU), "cpu" or "gpu".</summary>
    public string Engine { get; set; } = "auto";

    /// <summary>Where it plays: an endpoint id, or "" for the app's output (Settings → General → Audio).</summary>
    public string Output { get; set; } = "";

    public double Master { get; set; } = 1.0;
    public double Tempo { get; set; } = 1.0;
    public int Semitones { get; set; }
    public int Cents { get; set; }

    /// <summary>Sheet music written for: "concert", "alto", "tenor", "soprano" or "bari" (SheetPanel.Instruments).</summary>
    public string WrittenFor { get; set; } = "concert";

    /// <summary>The song open last, opened again at the next start.</summary>
    public string? LastSong { get; set; }

    /// <summary>Show the title bar's bubble while a song is being split.</summary>
    public bool Badge { get; set; } = true;

    public string? PlayKey { get; set; }
    public string? BackKey { get; set; }
    public string? ForwardKey { get; set; }
    public string? LoopKey { get; set; }
    public string? VocalsKey { get; set; }

    public static TrackerSettings Load() => JsonStore.Load<TrackerSettings>(FileName);
    public void Save() => JsonStore.Save(FileName, this);
    public void SaveSoon() => JsonStore.SaveSoon(FileName, this);
}
