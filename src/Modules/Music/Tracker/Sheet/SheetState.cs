using System.IO;
using System.Text.Json;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>A song's sheet settings (sheet.json in its folder): its beat as corrected, the key and grid, and the parts tried again.</summary>
public sealed class SheetState
{
    public double Tempo { get; set; } = 1;
    public int Meter { get; set; }
    public int Shift { get; set; }
    public int? Fifths { get; set; }
    public NoteGrid Grid { get; set; }
    /// <summary>Per stem: one note at a time (unset: the stem's own default).</summary>
    public Dictionary<string, bool> Mono { get; set; } = new();
    /// <summary>Per stem: stretches of the song read another way (<see cref="Takes"/>).</summary>
    public Dictionary<string, List<Retake>> Retakes { get; set; } = new();

    public sealed class Retake
    {
        public double Start { get; set; }
        public double End { get; set; }
        public int Take { get; set; }
    }

    public static SheetState Load(string folder)
    {
        try { return JsonSerializer.Deserialize<SheetState>(File.ReadAllText(Path.Combine(folder, "sheet.json"))) ?? new(); }
        catch { return new(); }
    }

    public void Save(string folder)
    {
        try { File.WriteAllText(Path.Combine(folder, "sheet.json"), JsonSerializer.Serialize(this)); }
        catch (Exception ex) { Logging.Log.Here.Warn("Music → Tracker: couldn't save the sheet's settings: " + ex.Message); }
    }
}

/// <summary>The ways a part can be read: Basic Pitch's thresholds and the shortest note, looser or stricter.</summary>
public static class Takes
{
    public sealed record Take(string Name, double Onset, double Frame, double MinMs, double JoinMs, bool? Mono);

    public static readonly Take[] All =
    {
        new(T("As first heard"), 0.5, 0.3, 127.7, 0, null),
        new(T("More notes"), 0.35, 0.2, 80, 0, null),
        new(T("Fewer notes"), 0.65, 0.4, 200, 0, null),
        new(T("Held notes"), 0.5, 0.25, 127.7, 120, true),
    };

    /// <summary>Per stem: the range of keys it can play, one note at a time or not, and two staves or one.</summary>
    public static (int Low, int High, bool Mono, bool Grand) Part(string stem) => stem switch
    {
        LeadSplit.Id => (44, 96, true, false),
        "bass" => (28, 67, true, false),
        "vocals" => (36, 96, true, false),
        "guitar" => (40, 100, false, false),
        _ => (21, 108, false, true),
    };

    public static FindOptions Options(string stem, int take, bool mono)
    {
        var t = All[Math.Clamp(take, 0, All.Length - 1)];
        var (low, high, _, _) = Part(stem);
        return new FindOptions(t.Onset, t.Frame, t.MinMs, low, high, t.Mono ?? mono, t.JoinMs);
    }
}
