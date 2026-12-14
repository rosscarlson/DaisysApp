using DaisysApp.Shared.Voicemeeter;

namespace DaisysApp.Shell;

/// <summary>
/// (since 4.31.1b) Voicemeeter's strips and buses for the Status overlay's volume keys: Voicemeeter can take the
/// keyboard's volume keys for itself (its gain and mute, Windows' volume left at 100%), so after a volume key what moved
/// in it is shown. Each strip's and bus's gain and mute, read through its Remote API (Core's
/// <see cref="VoicemeeterRemote"/>) on the keys' thread.
/// </summary>
internal static class StatusVoicemeeter
{
    /// <summary>A strip or bus ("Strip[5]", "Bus[0]"): its gain (dB) and mute.</summary>
    public readonly record struct Knob(float Gain, bool Mute);

    private static bool looked, installed;

    /// <summary>Every strip's and bus's gain and mute now; null: no Voicemeeter installed or running.</summary>
    public static Dictionary<string, Knob>? Read()
    {
        if (!looked) { looked = true; installed = VoicemeeterRemote.FindDll() != null; }
        if (!installed || !VoicemeeterRemote.Connect(out _)) return null;
        var kind = VoicemeeterRemote.Kind;
        if (kind == VoicemeeterKind.None) return null;
        VoicemeeterRemote.Refresh();
        var all = new Dictionary<string, Knob>();
        void Add(string id)
        {
            if (VoicemeeterRemote.Get(id + ".Gain") is { } gain)
                all[id] = new Knob(gain, VoicemeeterRemote.Get(id + ".Mute") is > 0.5f);
        }
        for (int i = 0; i < Strips(kind); i++) Add($"Strip[{i}]");
        for (int i = 0; i < VoicemeeterRemote.BusNames(kind).Count; i++) Add($"Bus[{i}]");
        return all;
    }

    /// <summary>The first strip or bus whose gain or mute differs; null: none.</summary>
    public static string? Changed(Dictionary<string, Knob> before, Dictionary<string, Knob> now) =>
        now.FirstOrDefault(n => before.TryGetValue(n.Key, out var b) && (Math.Abs(b.Gain - n.Value.Gain) > 0.01 || b.Mute != n.Value.Mute)).Key;

    /// <summary>Shows a strip or bus: its name (its label in Voicemeeter, else A1, In 1, VAIO…), gain and mute.</summary>
    public static void Show(string id, Knob k)
    {
        string? label = VoicemeeterRemote.GetText(id + ".Label");
        string name = !string.IsNullOrWhiteSpace(label) ? label : "Voicemeeter " + DefaultName(id);
        // (Voicemeeter's faders go from -60 to +12 dB)
        StatusOverlay.Gain(k.Gain, k.Mute, name, (k.Gain + 60) / 72);
    }

    private static int Strips(VoicemeeterKind kind) => kind switch
    {
        VoicemeeterKind.Standard => 3,
        VoicemeeterKind.Banana => 5,
        VoicemeeterKind.Potato => 8,
        _ => 0,
    };

    private static string DefaultName(string id)
    {
        var kind = VoicemeeterRemote.Kind;
        int i = int.Parse(id[(id.IndexOf('[') + 1)..id.IndexOf(']')]);
        if (id.StartsWith("Bus")) return VoicemeeterRemote.BusNames(kind) is { } b && i < b.Count ? b[i] : id;
        int physical = kind switch { VoicemeeterKind.Standard => 2, VoicemeeterKind.Banana => 3, _ => 5 };
        string[] virtuals = { "VAIO", "AUX", "VAIO3" };
        return i < physical ? $"In {i + 1}" : i - physical < virtuals.Length ? virtuals[i - physical] : id;
    }
}
