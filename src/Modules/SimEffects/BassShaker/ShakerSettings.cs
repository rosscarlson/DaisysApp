using System.Text.Json.Serialization;
using DaisysApp.Applets.SimEffects.Profiles;
using DaisysApp.Settings;

namespace DaisysApp.Applets.SimEffects.BassShaker;

/// <summary>Something with a volume: the master, a device, an effect. Each has its own up / down / mute shortcuts.</summary>
public interface IVolume
{
    double Volume { get; set; }
    bool Muted { get; set; }
    VolumeKeys Keys { get; set; }
}

/// <summary>Shortcuts (keys or controller buttons, as Core's ShortcutBox writes them) for a volume.</summary>
public sealed class VolumeKeys
{
    public string? Up { get; set; }
    public string? Down { get; set; }
    public string? Mute { get; set; }

    [JsonIgnore] public bool Any => Up != null || Down != null || Mute != null;
}

public sealed class MasterVolume : IVolume
{
    public double Volume { get; set; } = 0.8;
    public bool Muted { get; set; }
    public VolumeKeys Keys { get; set; } = new();
}

/// <summary>Which of a device's channels it plays on: two shakers on one stereo amplifier are a device each, Left
/// and Right; Split plays the left wheels of its <see cref="Position"/> on the left channel and its right wheels on
/// the right one (front left / front right from one amplifier, say).</summary>
public enum Channels { All, Left, Right, Lfe, Split }

/// <summary>Which wheels a device stands for: the whole car, an axle, a side, or a corner.</summary>
public enum Position { All, Front, Rear, Left, Right, FrontLeft, FrontRight, RearLeft, RearRight }

/// <summary>The wheels, in telemetry's order: 0 front left, 1 front right, 2 rear left, 3 rear right.</summary>
public static class Wheels
{
    public static int[] Of(Position p) => p switch
    {
        Position.Front => new[] { 0, 1 },
        Position.Rear => new[] { 2, 3 },
        Position.Left => new[] { 0, 2 },
        Position.Right => new[] { 1, 3 },
        Position.FrontLeft => new[] { 0 },
        Position.FrontRight => new[] { 1 },
        Position.RearLeft => new[] { 2 },
        Position.RearRight => new[] { 3 },
        _ => new[] { 0, 1, 2, 3 },
    };

    public static bool IsLeft(int wheel) => wheel is 0 or 2;
    public static bool IsFront(int wheel) => wheel is 0 or 1;

    /// <summary>For the log: "all wheels", "FL+FR"…</summary>
    public static string Describe(int[] wheels) =>
        wheels.Length == 4 ? "all wheels" : string.Join("+", wheels.Select(w => new[] { "FL", "FR", "RL", "RR" }[w]));
}

/// <summary>An audio device with a transducer on it.</summary>
public sealed class ShakerDevice : IVolume
{
    /// <summary>This entry's own id (one Windows device can be two entries, Left and Right).</summary>
    public string Key { get; set; } = Guid.NewGuid().ToString("N")[..8];
    /// <summary>Windows' id of the playback device (it can change after a restart: found again by <see cref="Hardware"/>).</summary>
    public string DeviceId { get; set; } = "";
    /// <summary>The entry's own name (Windows' name of its device until it's renamed).</summary>
    public string Name { get; set; } = "";
    /// <summary>Windows' name of the playback device, as last seen (since 4.27.3; <see cref="HardwareMatch"/>).</summary>
    public string Hardware { get; set; } = "";
    public string Type { get; set; } = "generic";
    public int MinHz { get; set; } = 20;
    public int MaxHz { get; set; } = 100;
    public Channels Channels { get; set; }
    public Position Position { get; set; }
    /// <summary>Curbs, Impacts and Crashes play at it on this device, Hz (0: their own; null: its type's <see cref="TransducerType.BigHz"/>).</summary>
    public int? BigHz { get; set; }

    [JsonIgnore] public int Big => BigHz ?? TransducerType.Of(Type).BigHz;

    /// <summary>Windows' volume for the device (0–1): set here, it's sent to Windows (<see cref="DeviceVolumes"/>).</summary>
    public double Volume { get => volume; set { if (value == volume) return; volume = value; Edited?.Invoke(); } }
    public bool Muted { get => muted; set { if (value == muted) return; muted = value; Edited?.Invoke(); } }
    public bool Expanded { get; set; }
    public VolumeKeys Keys { get; set; } = new();

    private double volume = 0.8;
    private bool muted;

    /// <summary>Some device's volume or mute was changed (a slider, a shortcut, Windows): what DeviceVolumes sends on.</summary>
    internal static event Action? Edited;

    /// <summary>Its playback device changed: Windows' volume for the new one is taken.</summary>
    internal static void Relinked() => Edited?.Invoke();
}

/// <summary>One effect of a profile, with its own volume and settings (which of them a kind uses: <see cref="EffectKinds"/>).</summary>
public sealed class ShakerEffect : IVolume
{
    public string Key { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public EffectKind Kind { get; set; }
    public double Volume { get; set; } = 0.7;
    public bool Muted { get; set; }
    public bool Expanded { get; set; }
    /// <summary>Hz (Engine: at idle).</summary>
    public double Frequency { get; set; } = 40;
    /// <summary>Engine: Hz at the redline.</summary>
    public double FrequencyHigh { get; set; } = 70;
    public double Sensitivity { get; set; } = 1;
    /// <summary>Where it starts, in the kind's own unit (m/s, g, % of grip or of the redline).</summary>
    public double Threshold { get; set; }
    /// <summary>How long one knock lasts (bumps, crashes, gear shifts), ms.</summary>
    public double LengthMs { get; set; } = 100;
    /// <summary>Engine: how much it shakes at idle with no throttle, 0..1.</summary>
    public double IdleLevel { get; set; } = 0.3;
    /// <summary>Devices (their <see cref="ShakerDevice.Key"/>) it doesn't play on; every other one, new ones too, it does.</summary>
    public List<string> Off { get; set; } = new();
    /// <summary>How much of it goes to each device it plays on (by its key), 0..1; 1 when not listed.</summary>
    public Dictionary<string, double> Levels { get; set; } = new();
    public VolumeKeys Keys { get; set; } = new();
}

/// <summary>A profile's effects: one per SimEffects profile, by its name (since 3.18.0; its game is the profile's,
/// for the game's default effects; its port and programs were the Shaker's own profile's before).</summary>
public sealed class ShakerProfile : GameProfile
{
    public List<ShakerEffect> Effects { get; set; } = new();
}

/// <summary>Saved in %APPDATA%\DaisysApp\BassShaker.json.</summary>
public sealed class ShakerSettings
{
    private const string FileName = "BassShaker";

    public bool Enabled { get; set; }

    /// <summary>On, and the SimEffects profile is playing (<see cref="DaisysApp.Applets.SimEffects.Profiles.SimProfiles.Playing"/>): what runs.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool On => Enabled && DaisysApp.Applets.SimEffects.Profiles.SimProfiles.Playing;
    public MasterVolume Master { get; set; } = new();
    public List<ShakerDevice> Devices { get; set; } = new();
    /// <summary>The effects of each SimEffects profile, by its name.</summary>
    public List<ShakerProfile> Profiles { get; set; } = new();
    /// <summary>3.17's Switch On With Game: on in every game's profile at first (3.18.0 takes it once).</summary>
    public bool SwitchOnWithGame { get; set; }
    /// <summary>The shortcut that switches it on and off (keys or a controller button).</summary>
    public string? OnOffKey { get; set; }
    /// <summary>The Level Wizard's shortcuts.</summary>
    public WizardKeys Wizard { get; set; } = new();
    /// <summary>The Effects card's shortcuts: pick an effect, highlight it, mute it, its volume (<see cref="EffectPicker"/>).</summary>
    public EffectKeys EffectKeys { get; set; } = new();
    /// <summary>How strong the Test buttons play, 0.1..1 (Settings → SimEffects → Shaker).</summary>
    public double TestLevel { get; set; } = 1;
    /// <summary>The meters popped out as a widget.</summary>
    public MetersWidget MetersWidget { get; set; } = new();
    /// <summary>Forza Horizon's default port moved from 5300 to 8000 (3.5.1): profiles still on 5300 were moved once.</summary>
    public bool HorizonOn8000 { get; set; }

    public static ShakerSettings Load()
    {
        var s = JsonStore.Load<ShakerSettings>(FileName);
        if (s.Profiles.Count == 0) s.Profiles.AddRange(DefaultProfiles.All());
        // (before 4.27.3 the name was Windows' name of the device)
        foreach (var d in s.Devices.Where(d => d.Hardware.Length == 0)) d.Hardware = d.Name;
        if (!s.HorizonOn8000)
        {
            foreach (var p in s.Profiles.Where(p => p.Game == Game.ForzaHorizon && p.Port == 5300)) p.Port = 8000;
            s.HorizonOn8000 = true;
        }
        return s;
    }

    public void Save()
    {
        JsonStore.Save(FileName, this);
        SimProfiles.Saved(this);
    }

    /// <summary>The effects of the SimEffects profile in use (made from its game's defaults the first time).</summary>
    public ShakerProfile ForProfile()
    {
        var sim = SimProfiles.Active;
        var p = Profiles.FirstOrDefault(x => x.Name == sim.Name);
        if (p == null)
        {
            p = DefaultProfiles.For(sim.Game ?? Game.ForzaHorizon);
            p.Name = sim.Name;
            if (sim.Game == null) p.Effects.Clear();
            Profiles.Add(p);
        }
        if (sim.Game is { } g) p.Game = g;
        return p;
    }
}

/// <summary>The meters' widget: open or not, where (Core's widget keeps it), and its background.</summary>
public sealed class MetersWidget : IOverlayPlace
{
    public double Background { get; set; } = 1;
    public bool? Title { get; set; }
    public bool Show { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Opacity { get; set; } = 0.9;
    public bool Topmost { get; set; } = true;
    public bool ClickThrough { get; set; }
}

/// <summary>The Effects card's shortcuts (keys or controller buttons): the next or previous effect, Highlight, Mute,
/// and its volume up and down.</summary>
public sealed class EffectKeys
{
    public string? Next { get; set; }
    public string? Previous { get; set; }
    public string? Highlight { get; set; }
    public string? Mute { get; set; }
    public string? Up { get; set; }
    public string? Down { get; set; }
    /// <summary>4.16.2's Isolate: read once as Highlight.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Isolate { get => null; set => Highlight ??= value; }
}

/// <summary>The Level Wizard's shortcuts (keys or controller buttons): steps, level, the four settings, and Solo / All.</summary>
public sealed class WizardKeys
{
    public string? Previous { get; set; }
    public string? Next { get; set; }
    public string? LevelUp { get; set; }
    public string? LevelDown { get; set; }
    public string? FrequencyUp { get; set; }
    public string? FrequencyDown { get; set; }
    public string? SensitivityUp { get; set; }
    public string? SensitivityDown { get; set; }
    public string? ThresholdUp { get; set; }
    public string? ThresholdDown { get; set; }
    public string? LengthUp { get; set; }
    public string? LengthDown { get; set; }
    public string? Solo { get; set; }
}
