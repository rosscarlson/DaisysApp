using System.Globalization;

namespace DaisysApp.Applets.SimEffects.Analysis;

/// <summary>One row of a block: its key (kept in a widget's hidden rows), label and how it's shown.</summary>
public sealed record BlockRow(string Key, string Label, Func<Reading, string> Show);

/// <summary>A row in a cell, after the one before it with <see cref="Sep"/> between (in the label too).</summary>
public sealed record CellPart(string Key, string Sep = " ");

/// <summary>A label and a value made of one or more rows ("Class Index": "A 800"); a part with nothing to show is
/// left out, with its separator.</summary>
public sealed record BlockCell(params CellPart[] Parts);

/// <summary>How a block is drawn: cells (label and value, <see cref="Block.Lines"/>), the car with its tyres, graphs
/// with their history, lap times in large type, large "3 / 8"s side by side, the field in order (a column a row), or
/// (since 4.6.2) the track's map with the car on it.</summary>
public enum BlockKind { Cells, Tires, Graphs, Timing, Big, Board, Map }

/// <summary>A block of the Analysis tab (and its widget): Tires, Performance, Timing, Position, Leaderboard (Vehicle and
/// Laps until 3.30.2).
/// <see cref="Lines"/>: a <see cref="BlockKind.Cells"/> block's cells, line by line, a column each.</summary>
public sealed record Block(string Id, string Title, BlockRow[] Rows, BlockCell[][]? Lines, BlockKind Kind = BlockKind.Cells)
{
    /// <summary>A widget's first size.</summary>
    public System.Windows.Size WidgetSize => Kind switch
    {
        BlockKind.Tires => new(300, 200),
        BlockKind.Graphs => new(360, 330),
        BlockKind.Timing => new(300, 270),
        BlockKind.Big => new(360, 110),
        BlockKind.Board => new(320, 330),
        BlockKind.Map => new(300, 300),
        _ => new(420, 60 + (Lines?.Length ?? 1) * 22),
    };
}

/// <summary>What the blocks show from: the last frame driving (null: none yet; held while the game is paused), the
/// game ("FH6"…), the units, the names, the lap tracker's track, the bests (personal: this car on this track; the
/// session's; the class's: any car of this class on this track), how many cars and laps the race has (0: unknown), and
/// the power, torque and boost of the last minute, how much of a sprint is done (0 – 1; -1: unknown or none), and the
/// track's id (since 4.6.2, for its map).</summary>
public sealed record Reading(TelemetryFrame? Frame, string? Game, AnalysisSettings Settings, string? Track, float PersonalBest,
    float SessionBest = 0, int Racers = 0, int TotalLaps = 0, PerfHistory? History = null, float ClassBest = 0, float Progress = -1, string? TrackId = null);

/// <summary>The blocks and their rows, from Forza's Data Out (Horizon 6's names in the comments).</summary>
public static class Blocks
{
    public const string None = "—";

    private static BlockCell Cell(params string[] keys) => new(keys.Select(k => new CellPart(k)).ToArray());

    public static readonly Block Tires = new("Tires", T("Tires"), new BlockRow[]
    {
        new("FL", T("FL"), r => Temp(r, 0)),   // TireTempFrontLeft
        new("FR", T("FR"), r => Temp(r, 1)),   // TireTempFrontRight
        new("RL", T("RL"), r => Temp(r, 2)),   // TireTempRearLeft
        new("RR", T("RR"), r => Temp(r, 3)),   // TireTempRearRight
    }, null, BlockKind.Tires);

    /// <summary>Power, torque and boost, each a graph of the last minute with its value now and its peak.</summary>
    public static readonly Block Performance = new("Performance", T("Performance"), new BlockRow[]
    {
        new("PerfHP", T("Power"), r => Value(r, f => $"{Hp(f.Power):0} hp")),
        new("PerfTQ", T("Torque"), r => Value(r, f => TorqueText(r.Settings, f.Torque))),
        new("PerfBoost", T("Boost"), r => Value(r, f => BoostText(r.Settings, f.Boost))),
    }, null, BlockKind.Graphs);

    /// <summary>Lap times to read at a glance: this lap, the last, the session's best, your best in this car (PB) and
    /// in any car of its class (PBC), on this track.</summary>
    public static readonly Block Timing = new("Timing", T("Timing"), new BlockRow[]
    {
        new("TimeCurr", T("Current"), r => Value(r, f => LapTime(f.CurrentLap))),
        new("TimeLast", T("Last"), r => Value(r, f => LapTime(f.LastLap))),
        new("TimeBest", T("Best"), r => LapTime(r.SessionBest)),
        new("TimePB", T("PB"), r => LapTime(r.PersonalBest)),
        new("TimePBC", T("PBC"), r => LapTime(r.ClassBest)),
    }, null, BlockKind.Timing);

    /// <summary>"3 / 8": the place in the race, of how many (the most seen, as Forza doesn't send it); beside it (since
    /// 3.24.2, the Lap block before) "2 / 3", the lap, of how many (learnt from the track's races), in a race with laps
    /// (<see cref="HasLaps"/>), or (since 3.27.1) a sprint's "45%" once its length is known; else Position alone.</summary>
    public static readonly Block Position = new("Position", T("Position"), new BlockRow[]
    {
        new("Place", T("Position"), r => Value(r, f => f.RaceTime > 0 && f.RacePosition > 0 ? Of(f.RacePosition, r.Racers) : None)),
        new("LapOf", T("Lap"), r => Value(r, f => f.RaceTime > 0 ? Of(f.LapNumber + 1, f.Sessions ? r.TotalLaps : 0) : None)),
    }, null, BlockKind.Big);

    /// <summary>The field around you (since 3.28.2; iRacing's, as Forza sends only your place): the places, car numbers,
    /// drivers, and each car's gap to the one ahead of it, so the gaps are between the cars, not to you. A column a row;
    /// how many cars it shows is in Settings (<see cref="AnalysisSettings.BoardRows"/>).</summary>
    public static readonly Block Leaderboard = new("Leaderboard", T("Leaderboard"), new BlockRow[]
    {
        new("BoardPos", T("Pos"), r => ""),
        new("BoardNo", "#", r => ""),
        new("BoardName", T("Driver"), r => ""),
        new("BoardGap", T("Gap"), r => ""),
    }, null, BlockKind.Board);

    /// <summary>The cars the leaderboard shows: <paramref name="rows"/> of them, yours in the middle (as near as the
    /// field's ends let it be), or all when there are no more.</summary>
    public static IReadOnlyList<Racer> Around(Standings field, int rows)
    {
        var all = field.Racers;
        if (all.Count <= rows) return all;
        int me = all.ToList().FindIndex(r => r.Me);
        int start = me < 0 ? 0 : Math.Clamp(me - (rows - 1) / 2, 0, all.Count - rows);
        return all.Skip(start).Take(rows).ToList();
    }

    /// <summary>A car's gap to the one ahead: "+1.4" in a race ("+1 L" a lap or more), "+0.352" between best laps
    /// outside one, "" for the leader or when it's not known.</summary>
    public static string GapText(Racer r, bool race) =>
        r.LapsDown >= 1 ? F("+{0} L", r.LapsDown)
        : float.IsNaN(r.Interval) ? ""
        : "+" + r.Interval.ToString(race ? "0.0" : "0.000", CultureInfo.CurrentCulture);

    /// <summary>The race goes round laps: its track has had more than one, or a lap has ended in it (a sprint has none).</summary>
    public static bool HasLaps(Reading r) => r.Frame is { HasRace: true, RaceTime: > 0 } f && (r.TotalLaps > 1 || f.LapNumber > 0);

    /// <summary>(since 4.6.2) The track's shape from your best lap's places on it, the line you're driving and the car.</summary>
    public static readonly Block TrackMap = new("TrackMap", T("Track Map"), new BlockRow[]
    {
        new("MapBest", T("Best lap"), r => ""),
        new("MapTrail", T("Your line"), r => ""),
    }, null, BlockKind.Map);

    public static readonly Block[] All = { Tires, Performance, Timing, Position, Leaderboard, TrackMap };

    public static Block? ById(string id) => All.FirstOrDefault(b => b.Id == id);

    /// <summary>A time as Forza shows it, 1:23.456 (— for none).</summary>
    public static string LapTime(float s)
    {
        if (!(s > 0)) return None;
        // (since 4.21.2 to the nearest millisecond: a float's 127.056 is 127.05599…, which read 2:07.055)
        var t = TimeSpan.FromMilliseconds(Math.Round(s * 1000.0));
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss\.fff", CultureInfo.InvariantCulture) : $"{(int)t.TotalMinutes}:{t.Seconds:00}.{t.Milliseconds:000}";
    }

    /// <summary>"3 / 8", or "3" while the "of" isn't known (or is passed).</summary>
    public static string Of(int n, int of) => of >= n ? $"{n} / {of}" : n.ToString(CultureInfo.CurrentCulture);

    public static float Hp(float watts) => watts / 745.7f;

    public static float TorqueIn(AnalysisSettings s, float nm) => s.Units == AnalysisUnits.Metric ? nm : nm * 0.7376f;

    public static string TorqueText(AnalysisSettings s, float nm) => s.Units == AnalysisUnits.Metric ? $"{nm:0} N·m" : $"{nm * 0.7376f:0} lb·ft";

    public static float BoostIn(AnalysisSettings s, float psi) => s.Units == AnalysisUnits.Metric ? psi * 0.0689f : psi;

    public static string BoostText(AnalysisSettings s, float psi) => s.Units == AnalysisUnits.Metric ? $"{psi * 0.0689f:0.00} bar" : $"{psi:0.0} psi";

    /// <summary>A class's letter in a game ("FH6": R above S2), or (since 4.10.0) its name in a game that names them
    /// (iRacing's, ACC's; "" for none).</summary>
    public static string ClassName(int c, string? game) => !CarNames.IsForza(game)
        ? (c != 0 && AnalysisSettings.Loaded?.GameClasses.TryGetValue($"{game}:{c}", out var named) == true ? named : "")
        : ForzaSource.ClassName(c, game) is { Length: > 0 } n ? n : "?";

    /// <summary>(since 4.13.1) Forza's classes top to bottom (P and S: Motorsport's).</summary>
    private static readonly string[] ClassesDown = { "X", "P", "R", "S2", "S1", "S", "A", "B", "C", "D" };

    /// <summary>What a class's name sorts by: X first, down to D, then other games' classes A to Z.</summary>
    public static string ClassOrder(string name) =>
        Array.IndexOf(ClassesDown, name) is >= 0 and var i ? i.ToString("00", System.Globalization.CultureInfo.InvariantCulture) : "z" + name;

    /// <summary>A game's classes on a track, the fastest first: Forza's all, the others' those of its laps.</summary>
    public static IEnumerable<int> Classes(string? game, IEnumerable<LapRecord> laps) => CarNames.IsForza(game)
        ? ForzaSource.Classes(game)
        : laps.Where(l => l.Class != 0).GroupBy(l => l.Class).OrderBy(g => g.Min(l => l.Time)).Select(g => g.Key);

    private static string Value(Reading r, Func<TelemetryFrame, string> show) =>
        r.Frame is { HasRace: true } f ? show(f) : None;

    private static string Temp(Reading r, int wheel) => Value(r, f => f.TireTemp[wheel] == 0 ? None :
        r.Settings.Celsius ? $"{(f.TireTemp[wheel] - 32) / 1.8f:0}°C" : $"{f.TireTemp[wheel]:0}°F");
}

/// <summary>
/// Power, torque and boost of the last minute while driving (10 a second, from the frames the blocks show), with each
/// one's peak since the car changed: the Performance block's graphs. Held while the game is paused.
/// </summary>
public sealed class PerfHistory
{
    public const int Size = 600;
    private readonly float[][] values = { new float[Size], new float[Size], new float[Size] };
    private int car = -1;

    /// <summary>How many samples there are (up to <see cref="Size"/>).</summary>
    public int Count { get; private set; }
    private int next;
    /// <summary>Each one's highest (watts, N·m, psi) since the car changed.</summary>
    public float[] Peak { get; } = new float[3];
    /// <summary>Each one's lowest (boost below 0 is vacuum).</summary>
    public float[] Low { get; } = new float[3];

    public void Add(TelemetryFrame f)
    {
        if (f.CarOrdinal != car)
        {
            car = f.CarOrdinal;
            Count = next = 0;
            Array.Clear(Peak);
            Array.Clear(Low);
        }
        Span<float> now = stackalloc float[] { Math.Max(0, f.Power), Math.Max(0, f.Torque), f.Boost };
        for (int i = 0; i < 3; i++)
        {
            values[i][next] = now[i];
            Peak[i] = Math.Max(Peak[i], now[i]);
            Low[i] = Math.Min(Low[i], now[i]);
        }
        next = (next + 1) % Size;
        Count = Math.Min(Size, Count + 1);
    }

    /// <summary>The <paramref name="i"/>th measure's <paramref name="k"/>th sample, oldest first.</summary>
    public float At(int i, int k) => values[i][(next - Count + k + Size) % Size];
}
