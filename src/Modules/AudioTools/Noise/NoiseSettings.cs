using DaisysApp.Settings;

namespace DaisysApp.Applets.AudioTools.Noise;

/// <summary>Audio → Noise. Saved in %APPDATA%\DaisysApp\AudioNoise.json.</summary>
public sealed class NoiseSettings
{
    private const string FileName = "AudioNoise";

    /// <summary>Running: started again with the app.</summary>
    public bool On { get; set; }

    /// <summary>The microphone (a recording endpoint's id; "" = Windows' default recording device).</summary>
    public string Mic { get; set; } = "";

    /// <summary>What's taken out of it: a playback endpoint's id (its loopback; "" = Windows' default playback device),
    /// or "in:" + a recording endpoint's id (e.g. a Voicemeeter Out B bus carrying the game).</summary>
    public string Reference { get; set; } = "";

    /// <summary>Where the cleaned mic goes: a playback endpoint's id (a Voicemeeter virtual input, a virtual cable).</summary>
    public string Output { get; set; } = "";

    /// <summary>Noise suppression on top: -1 off, 0–3 low, moderate, high, very high.</summary>
    public int Noise { get; set; } = 1;

    /// <summary>While you talk over the game: 0 takes out the most (and cuts the voice when the game's as loud), 1 balanced,
    /// 2 keeps the voice whole and lets more of the game through.</summary>
    public int KeepVoice { get; set; } = 1;

    public bool AutoGain { get; set; }

    /// <summary>The cleaned mic's level, 1 = as it is.</summary>
    public double Gain { get; set; } = 1.0;

    /// <summary>Show the title bar's bubble while it runs.</summary>
    public bool Badge { get; set; } = true;

    public string? ToggleKey { get; set; }
    public string? BypassKey { get; set; }

    public static NoiseSettings Load() => JsonStore.Load<NoiseSettings>(FileName);
    public void Save() => JsonStore.Save(FileName, this);
    public void SaveSoon() => JsonStore.SaveSoon(FileName, this);
}
