using System.IO;
using System.Text.Json;

namespace DaisysApp.Applets.SimEffects.Analysis;

/// <summary>A lap driven: when, where (the track's id), in what (the car, its class, PI and drive) and how fast.</summary>
public sealed class LapRecord
{
    public DateTime At { get; set; }
    /// <summary>Which game: "FH6"… ("FH" before 3.24.0, read as <see cref="LapStore.OldGame"/>).</summary>
    public string Game { get; set; } = LapStore.OldGame;
    public string Track { get; set; } = "";
    public int Car { get; set; }
    public int Class { get; set; }
    public int Pi { get; set; }
    public int Drive { get; set; }
    /// <summary>The lap's number in its race, 1 the first (from a standing start).</summary>
    public int Lap { get; set; }
    /// <summary>Seconds.</summary>
    public float Time { get; set; }
    /// <summary>Metres driven over it.</summary>
    public float Length { get; set; }
    /// <summary>(since 4.5.0) Its race's session log (a file name in Core's session folder; null: none).</summary>
    public string? Session { get; set; }
}

/// <summary>A race finished (since 3.28.1): when, where, in what, its laps and time, and the place the car started and
/// finished in (Forza's RacePosition: 1 the leader; 0 unknown) of how many.</summary>
public sealed class RaceRecord
{
    public DateTime At { get; set; }
    public string Game { get; set; } = LapStore.OldGame;
    public string Track { get; set; } = "";
    public int Car { get; set; }
    public int Class { get; set; }
    public int Pi { get; set; }
    public int Laps { get; set; }
    /// <summary>Seconds, start to finish.</summary>
    public float Time { get; set; }
    public int Start { get; set; }
    public int Finish { get; set; }
    /// <summary>The most cars the race showed (its highest position seen), or the track's.</summary>
    public int Racers { get; set; }
    /// <summary>(since 4.5.0) Its session log (a file name in Core's session folder; null: none).</summary>
    public string? Session { get; set; }
}

/// <summary>
/// Every lap recorded, a JSON line each in %APPDATA%\DaisysApp\AnalysisLaps.jsonl (added to as laps come; kept until
/// a track is deleted with its laps), and (since 3.28.1) every race finished, in AnalysisRaces.jsonl; (since 4.10.14)
/// the races left before their finish and kept, in AnalysisIncomplete.jsonl.
/// </summary>
public sealed class LapStore
{
    private static readonly string Path = System.IO.Path.Combine(AppPaths.SettingsFolder, "AnalysisLaps.jsonl");
    private static readonly string RacesPath = System.IO.Path.Combine(AppPaths.SettingsFolder, "AnalysisRaces.jsonl");
    /// <summary>The game laps and tracks from before 3.24.0 ("FH") were in: Horizon 6, the one out then.</summary>
    public const string OldGame = "FH6";
    private readonly List<LapRecord> laps = new();
    private static readonly string UnfinishedPath = System.IO.Path.Combine(AppPaths.SettingsFolder, "AnalysisIncomplete.jsonl");
    private readonly List<RaceRecord> races = new(), unfinished = new();
    private readonly DateTime started = DateTime.Now;

    public IReadOnlyList<LapRecord> All => laps;
    public IReadOnlyList<RaceRecord> Races => races;
    /// <summary>(since 4.10.14) The races left before their finish and kept.</summary>
    public IReadOnlyList<RaceRecord> Unfinished => unfinished;

    /// <summary>A lap or race was added, or some were deleted (on the UI thread).</summary>
    public event Action? Changed;

    public LapStore()
    {
        Read(Path, laps, l => { if (l.Game == "FH") l.Game = OldGame; });
        Read(RacesPath, races, null);
        Read(UnfinishedPath, unfinished, null);
    }

    private static void Read<TRecord>(string path, List<TRecord> into, Action<TRecord>? fix)
    {
        try
        {
            if (!File.Exists(path)) return;
            foreach (var line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    if (JsonSerializer.Deserialize<TRecord>(line) is not { } r) continue;
                    fix?.Invoke(r);
                    into.Add(r);
                }
                catch (JsonException) { }
            }
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"Analysis: reading {System.IO.Path.GetFileName(path)}", ex); }
    }

    private static void Append(string path, object record)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            File.AppendAllText(path, JsonSerializer.Serialize(record) + Environment.NewLine);
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"Analysis: saving to {System.IO.Path.GetFileName(path)}", ex); }
    }

    public void Add(LapRecord lap)
    {
        laps.Add(lap);
        Append(Path, lap);
        Changed?.Invoke();
    }

    public void Add(RaceRecord race)
    {
        races.Add(race);
        Append(RacesPath, race);
        Changed?.Invoke();
    }

    /// <summary>(since 4.10.14) A race left before its finish, kept (<see cref="AnalysisSettings.DeleteIncomplete"/> off):
    /// its session shown as incomplete. Not a race finished: in no table or stat.</summary>
    public void AddUnfinished(RaceRecord race)
    {
        unfinished.Add(race);
        Append(UnfinishedPath, race);
        Changed?.Invoke();
    }

    /// <summary>A track's laps and races deleted.</summary>
    public void RemoveTrack(string track)
    {
        if (unfinished.RemoveAll(r => r.Track == track) > 0)
            try { File.WriteAllLines(UnfinishedPath, unfinished.Select(r => JsonSerializer.Serialize(r))); }
            catch (Exception ex) { Logging.Log.Here.Warn("Analysis: saving the incomplete races", ex); }
        int lapsGone = laps.RemoveAll(l => l.Track == track), racesGone = races.RemoveAll(r => r.Track == track);
        if (lapsGone + racesGone == 0) return;
        try
        {
            if (lapsGone > 0) File.WriteAllLines(Path, laps.Select(l => JsonSerializer.Serialize(l)));
            if (racesGone > 0) File.WriteAllLines(RacesPath, races.Select(r => JsonSerializer.Serialize(r)));
        }
        catch (Exception ex) { Logging.Log.Here.Warn("Analysis: saving the laps", ex); }
        Changed?.Invoke();
    }

    /// <summary>(since 4.21.12) Laps and races moved from tracks taken off onto the ones they were on (old id → new);
    /// saved.</summary>
    public void MoveTracks(IReadOnlyDictionary<string, string> moved)
    {
        int n = 0;
        foreach (var l in laps) if (moved.TryGetValue(l.Track, out var to)) { l.Track = to; n++; }
        foreach (var r in races.Concat(unfinished)) if (moved.TryGetValue(r.Track, out var to)) { r.Track = to; n++; }
        if (n == 0) return;
        Logging.Log.Here.Info($"Analysis: {n} laps and races moved to their tracks");
        try
        {
            File.WriteAllLines(Path, laps.Select(l => JsonSerializer.Serialize(l)));
            File.WriteAllLines(RacesPath, races.Select(r => JsonSerializer.Serialize(r)));
            File.WriteAllLines(UnfinishedPath, unfinished.Select(r => JsonSerializer.Serialize(r)));
        }
        catch (Exception ex) { Logging.Log.Here.Warn("Analysis: saving the laps", ex); }
        Changed?.Invoke();
    }

    /// <summary>(since 4.24.0) One race (its laps, record and log) moved to another track (the Track Manager's rename); saved.</summary>
    public void MoveRace(RaceRecord race, string to)
    {
        string from = race.Track;
        DateTime start = race.At.AddSeconds(-race.Time - 120);
        int n = 0;
        foreach (var l in laps)
            if (race.Session != null ? string.Equals(l.Session, race.Session, StringComparison.OrdinalIgnoreCase)
                : l.Session == null && l.Track == from && l.At >= start && l.At <= race.At) { l.Track = to; n++; }
        race.Track = to;
        Logging.Log.Here.Info($"Analysis: {race.Session ?? race.At.ToString("s")} moved to another track ({n} laps)");
        try
        {
            File.WriteAllLines(Path, laps.Select(l => JsonSerializer.Serialize(l)));
            File.WriteAllLines(RacesPath, races.Select(r => JsonSerializer.Serialize(r)));
            File.WriteAllLines(UnfinishedPath, unfinished.Select(r => JsonSerializer.Serialize(r)));
        }
        catch (Exception ex) { Logging.Log.Here.Warn("Analysis: saving the laps", ex); }
        Changed?.Invoke();
    }

    /// <summary>(since 4.21.15) A race's laps (kept since <paramref name="since"/>) moved to the track it turned out to be
    /// on; saved.</summary>
    public void Retrack(string from, string to, DateTime since)
    {
        int n = 0;
        foreach (var l in laps) if (l.Track == from && l.At >= since) { l.Track = to; n++; }
        if (n == 0) return;
        try { File.WriteAllLines(Path, laps.Select(l => JsonSerializer.Serialize(l))); }
        catch (Exception ex) { Logging.Log.Here.Warn("Analysis: saving the laps", ex); }
        Changed?.Invoke();
    }

    /// <summary>(since 4.23.1b; off the UI thread; since 4.23.1d each time the roads change) Each race kept (finished or left) whose log's road is another of
    /// <paramref name="tracks"/>' (<see cref="TrackRoutes.Better"/>): its log → the track it was on (The Goliath's race
    /// kept as Legend Island Trail's, before the roads were known).</summary>
    internal static Dictionary<string, string> Rerouted(IEnumerable<RaceRecord> finished, IEnumerable<RaceRecord> left, IReadOnlyList<Track> tracks)
    {
        var moved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (race, whole) in finished.Select(r => (r, true)).Concat(left.Select(r => (r, false))).Where(x => x.Item1.Session != null && x.Item1.Game.StartsWith("FH", StringComparison.OrdinalIgnoreCase)))
        {
            if (tracks.FirstOrDefault(t => t.Id == race.Track) is not { Key: null } own || TrackRoutes.Of(own) == null && !whole) continue;
            string file = System.IO.Path.Combine(SessionLog.Folder, race.Session!);
            if (!File.Exists(file) || TrackRoutes.Read(file) is not { Points.Count: > 0 } path) continue;
            var (sx, sz) = path.Points[0];
            var others = tracks.Where(t => t.Game == own.Game && t.Key == null && t.Map == own.Map && t.Length > 0
                && MathF.Sqrt((t.X - sx) * (t.X - sx) + (t.Z - sz) * (t.Z - sz)) <= LapTracker.EntryReach);
            if (TrackRoutes.Better(own, others, path, whole) is not { } better) continue;
            moved[race.Session!] = better.Track.Id;
            Logging.Log.Here.Info($"Analysis: {race.Session} drove {better.Track.Name}'s road ({better.Score:P0}), not {own.Name}'s ({better.OwnScore:P0})");
        }
        return moved;
    }

    /// <summary>(since 4.23.1b) The laps and races of these logs moved to the tracks they were on (log → track); saved.</summary>
    public void MoveSessions(IReadOnlyDictionary<string, string> moved)
    {
        int n = 0;
        foreach (var l in laps) if (l.Session != null && moved.TryGetValue(l.Session, out var to) && l.Track != to) { l.Track = to; n++; }
        foreach (var r in races.Concat(unfinished)) if (r.Session != null && moved.TryGetValue(r.Session, out var to) && r.Track != to) { r.Track = to; n++; }
        if (n == 0) return;
        Logging.Log.Here.Info($"Analysis: {n} laps and races moved to the tracks whose roads they drove");
        try
        {
            File.WriteAllLines(Path, laps.Select(l => JsonSerializer.Serialize(l)));
            File.WriteAllLines(RacesPath, races.Select(r => JsonSerializer.Serialize(r)));
            File.WriteAllLines(UnfinishedPath, unfinished.Select(r => JsonSerializer.Serialize(r)));
        }
        catch (Exception ex) { Logging.Log.Here.Warn("Analysis: saving the laps", ex); }
        Changed?.Invoke();
    }

    /// <summary>(since 4.21.2) Forza's games: their last lap's time is the tracker's own when the data stops at the line.</summary>
    private static readonly HashSet<string> Forza = new(StringComparer.OrdinalIgnoreCase) { "FH4", "FH5", "FH6", "FM7", "FM8" };

    /// <summary>(since 4.21.2, once; off the UI thread) Each race's last lap whose log has it later than it was kept: until
    /// 4.21.2 a finish where the data stopped took the newest frame of the 10-a-second tick, up to 0.1 s before the last
    /// one sent, and not the frame that crossed the line (never sent). Its time from the log (<see cref="Sessions.SessionData"/>)
    /// when that's up to a quarter of a second more.</summary>
    /// <param name="sprints">(since 4.21.10) Sprints only (a session of one lap), up to 0.05 s more or less: until 4.21.10
    /// a sprint whose data came back after the finish with the clock as it was had no frame added (the frames it had seen
    /// were forgotten first), or one from those frames.</param>
    internal static List<(LapRecord Lap, float Time)> ShortLaps(IEnumerable<LapRecord> all, bool sprints = false)
    {
        var found = new List<(LapRecord, float)>();
        foreach (var g in all.Where(l => l.Session != null && Forza.Contains(l.Game)).GroupBy(l => l.Session!, StringComparer.OrdinalIgnoreCase))
        {
            if (sprints && g.Count() != 1) continue;
            var last = g.MaxBy(l => l.Lap)!;
            string path = System.IO.Path.Combine(SessionLog.Folder, g.Key);
            if (!File.Exists(path)) continue;
            try
            {
                var lap = Sessions.SessionData.Load(path).Laps.LastOrDefault(l => l.Number + 1 == last.Lap);
                double more = lap == null ? 0 : lap.Seconds - last.Time;
                if (sprints ? Math.Abs(more) is > 0.0005 and < 0.05 && last.Lap == 1 : more > 0.0005 && more < 0.25) found.Add((last, (float)Math.Round(lap!.Seconds, 3)));
            }
            catch (Exception ex) { Logging.Log.Here.Warn($"Analysis: reading {g.Key}", ex); }
        }
        return found;
    }

    /// <summary>(since 4.21.2) Laps' times mended (<see cref="ShortLaps"/>), their races' with them; saved.</summary>
    public void Mend(IReadOnlyList<(LapRecord Lap, float Time)> mended)
    {
        if (mended.Count == 0) return;
        foreach (var (lap, time) in mended)
        {
            float more = time - lap.Time;
            Logging.Log.Here.Info($"Analysis: {lap.Session} lap {lap.Lap}: {Blocks.LapTime(lap.Time)} → {Blocks.LapTime(time)}");
            foreach (var race in races.Where(r => r.Laps == lap.Lap && string.Equals(r.Session, lap.Session, StringComparison.OrdinalIgnoreCase)))
                race.Time = (float)Math.Round(race.Time + more, 3);
            lap.Time = time;
        }
        try
        {
            File.WriteAllLines(Path, laps.Select(l => JsonSerializer.Serialize(l)));
            File.WriteAllLines(RacesPath, races.Select(r => JsonSerializer.Serialize(r)));
        }
        catch (Exception ex) { Logging.Log.Here.Warn("Analysis: saving the laps", ex); }
        Changed?.Invoke();
    }

    /// <summary>The fastest lap on a track (0: none yet), in a car and / or of a class (null: any);
    /// <paramref name="session"/>: since the app started.</summary>
    public float Best(string? track, int? car, int? carClass, bool session = false) =>
        track == null ? 0 : laps.Where(l => l.Track == track && (car == null || l.Car == car) && (carClass == null || l.Class == carClass) && (!session || l.At >= started))
            .Select(l => l.Time).DefaultIfEmpty(0).Min();
}

/// <summary>
/// Follows Forza's race data and records each lap. Forza doesn't say which track a race is on, so a track is known by
/// where its races start (the car's place when the race clock starts) and how long a lap is (the distance driven over
/// the first): a race starting within <see cref="StartRadius"/> of a known track's start, with a first lap as long, is
/// on it (where starts overlap, the nearest that fits; since 3.31.1); otherwise it's a new track (<see cref="NewTrack"/>; since 4.18.9 none in the
/// games of the app's tracks, <see cref="KnownTracks"/>). Two routes from the same place (common
/// in Horizon) are told apart by their length. A sprint (point to point, since 3.24.5) ends no lap: its finish is the
/// race clock stopping while the car still sends, LastLap set to the race's time, or (since 3.24.7: Forza sends nothing
/// after a finish) the data stopping mid-race and coming back in free roam; recorded as lap 1. A place (a track with no length
/// yet) is the track of a race starting within <see cref="PlaceRadius"/> of it and nearer than any track that fits. Fed the newest frame on the UI thread.
/// </summary>
public sealed class LapTracker
{
    /// <summary>How far apart two starts of the same track can be, metres: the setting (since 3.30.2, 500 at first; 750
    /// in 3.27.1, which found another event's start 700 m away; 150 before: a grid, the event's marker and its start
    /// line can be hundreds of metres apart).</summary>
    private float StartRadius => Known ? Math.Max(settings.StartRadius, AnalysisSettings.DefaultStartRadius) : settings.StartRadius;
    /// <summary>(since 4.21.4) The game's tracks are the app's (Horizon): their places are the events' markers, its races
    /// starting up to hundreds of metres away (Bandai Asuma 120 m), so a setting under the default isn't used for them.</summary>
    private bool Known => KnownTracks.Games.Contains(game);
    /// <summary>How far from this race's start the next one of a series starts (a new race straight after the finish).</summary>
    private const float SeriesRadius = 150;
    /// <summary>How much a lap's length can differ on the same track: the share, or this many metres if more.</summary>
    public const float LengthTolerance = 0.06f, LengthSlack = 250;
    /// <summary>How far from a named place (where the event's started) its race can start, metres: the nearest wins
    /// (since 3.30.2 the start radius; 750 in 3.27.1, 300 before)
    /// (since 4.21.4 in Horizon at least <see cref="KnownPlaceRadius"/>: a race 2026-11-25 started 615 m from the nearest, Cedar Run).</summary>
    private float PlaceRadius => Known ? Math.Max(StartRadius, KnownPlaceRadius) : settings.StartRadius;
    private const float KnownPlaceRadius = 750;
    /// <summary>How long the race clock has to stand still, while the car sends, for a sprint to have finished.</summary>
    private const long FinishMs = 1000;
    /// <summary>How long the data has to stop mid-race, then come back in free roam, for a sprint to have finished.</summary>
    private const long GapMs = 1500;
    /// <summary>How much of a known sprint has to be driven for a stop to be its finish (not the race quit).</summary>
    private const float FinishShare = 0.85f;
    /// <summary>(since 4.21.3) Horizon's distance is progress, not metres: a whole lap or sprint reads about 5,950 m on
    /// every track, so a sprint (or a first lap, its track's length not known) stopping short of this didn't finish (a
    /// restart or quit taken for a finish set a track's lap at half its length, and its whole runs then fitted no track).</summary>
    public const float HorizonWhole = 5000;

    private readonly AnalysisSettings settings;
    private readonly LapStore store;
    private string game = LapStore.OldGame;
    private bool inRace;
    private float lastRaceTime, lapStartDistance, raceStartDistance, startX, startY, startZ;
    /// <summary>(since 4.10.14) Where the lap before started and when it ended (a rewind back over the line), and the
    /// highest lap number kept this race.</summary>
    private float prevLapStart, prevLapEnd;
    private int lastLap, racers, lapsEnded, startPos, lastPos, recorded;
    private bool madeHere, finished;
    /// <summary>(since 4.20.2) This race drove more laps than any before it on its track: the track's laps are its own,
    /// so they say nothing of where it would have finished.</summary>
    private bool lapsRaised;
    private float startLastLap, lapLastLap;
    private long stillSince, lastLiveAt;
    /// <summary>(since 4.21.5) When the game last sent a frame not driving (a menu, the results): a gap with these isn't
    /// the app missing frames.</summary>
    private long notLiveAt;
    private readonly TelemetryFrame lastRace = new();
    /// <summary>(since 3.30.3) The frame furthest into this lap: a finish is judged on it, as Forza sends a few frames
    /// after the finish (the next race loading) with the clock as it was and the distance back near 0.</summary>
    private readonly TelemetryFrame furthest = new();
    /// <summary>(since 4.23.1b) The road this race drove, for <see cref="ByRoute"/>.</summary>
    private readonly TrackRoutes.Path path = new();
    private float furthestDriven;
    /// <summary>(since 4.21.10) <see cref="FrameStep"/> when <see cref="furthest"/> was seen: the frames after the finish
    /// (back with the clock as it was) emptied the ring before the finish was judged, and the frame wasn't added.</summary>
    private float furthestStep;
    /// <summary>(since 4.21.2) The race clock of the last frames <see cref="See"/> saw (a ring, <see cref="seenCount"/> of
    /// them): Forza sends nothing from the frame that crosses the line, so its time is the last one sent plus a frame
    /// (<see cref="FrameStep"/>: the average of the last 5; this matched the game's own times to the millisecond).</summary>
    private readonly float[] seen = new float[6];
    private int seenCount;
    /// <summary>The race clock when the last lap number went up.</summary>
    private float lapEndRaceTime;
    /// <summary>(since 4.10.12) Where the car last was in free roam, and when (0: not since the last race began).</summary>
    private float roamX, roamY, roamZ;
    private long roamAt;
    /// <summary>Where it was before it last jumped after a pause (put on an event's grid, waiting for the start), and when.</summary>
    private float[]? jumpedFrom;
    private long jumpedAt;
    /// <summary>Where this race's event was entered (the car in free roam just before it; null: not known), and whether
    /// its track was found by that.</summary>
    private float[]? entry;
    private bool byEntry;
    /// <summary>(since 4.13.6) The entry of a race just left with nothing driven, and when: Horizon runs its event's
    /// intro (the car high over the start) as a race of its own, then loads; the race after starts on the grid, its
    /// entry that one's.</summary>
    private float[]? introEntry;
    private long introAt;
    /// <summary>How soon after an intro its race starts, milliseconds.</summary>
    private const long IntroMs = 10_000;
    /// <summary>(since 4.13.4) The map this race is on (found by its track, else the one set when it started): its laps
    /// are matched on it, whatever the ground says while it runs.</summary>
    private string? raceMap;
    /// <summary>(since 4.13.4) This race's map was found by a track (or a place) starting where it did.</summary>
    private bool mapFound;
    /// <summary>(since 4.13.4) How near another map's track (or its entry) the car has to be in free roam, with none of the
    /// map set's near, for that map to be the one it's on, metres.</summary>
    private const float OnTopRadius = 30;
    /// <summary>How long before a race the car's last place in free roam is where its event was entered (the event's
    /// menu, loading).</summary>
    private const long EntryMs = 180_000;
    /// <summary>When this race started (its session log is found by it).</summary>
    private DateTime raceAt;
    /// <summary>(since 4.28.4) Horizon's Time Attack: the race clock runs (on from before it started, through restarts)
    /// but the game sends no lap number, lap time or place, so a lap is the car crossing the line again: the line where
    /// the run started (the car's place, across the way it drove off), its time the race clock between two crossings.
    /// Undecided for its first <see cref="AttackSecs"/>: a lap number, lap time or place makes it a race.</summary>
    private bool timeAttack, attackUndecided, attackLap;
    private float lineX, lineZ, lineDX, lineDZ, attackStartRt, attackLapRt, attackLapDistance;
    private float attackPrevX, attackPrevZ, attackPrevRt, attackPrevDistance;
    private int attackLaps;
    /// <summary>The road of the Time Attack lap being driven, for its track (<see cref="TrackRoutes.Best"/>).</summary>
    private readonly TrackRoutes.Path lapPath = new();
    private const float AttackSecs = 5;
    /// <summary>How far to the side of where the run started the car can cross its line, metres.</summary>
    private const float LineReach = 30;

    public LapTracker(AnalysisSettings settings, LapStore store)
    {
        this.settings = settings;
        this.store = store;
    }

    /// <summary>(since 4.26.3) Milliseconds now (a replay of a race log sets its own).</summary>
    internal Func<long> Clock { get; set; } = () => Environment.TickCount64;

    /// <summary>The track of the race being driven (null: none, or not known before its first lap ends).</summary>
    public Track? Track { get; private set; }

    /// <summary>A race on a track not seen before finished its first lap: the track was added, to be named.</summary>
    public event Action<Track>? NewTrack;

    /// <summary>(since 4.24.0) A race kept (finished, or left and kept): where it started and the road it drove, for the
    /// Track Manager (<see cref="TrackManager.Raced"/>).</summary>
    public event Action<RaceInfo>? Raced;

    /// <summary>(since 4.24.0) This race's first lap's (or sprint's) distance.</summary>
    private float firstLength;

    /// <summary>The most cars this race has shown (its highest position), or the track's: Position's "of" (0: unknown).</summary>
    public int Racers => Math.Max(racers, Track?.Racers ?? 0);

    /// <summary>The track's laps (the most a race on it had; 0: unknown).</summary>
    public int TotalLaps => Track?.Laps ?? 0;

    /// <summary>How much of a sprint is driven, 0 – 1, once its track's length is known (-1: unknown, or not in a sprint
    /// still running). Forza sends no progress: it's the distance driven over the track's.</summary>
    public float Progress => inRace && !finished && lapsEnded == 0 && Track is { Length: > 0, Laps: <= 1, Key: null } t
        ? Math.Clamp((lastRace.Distance - raceStartDistance) / t.Length, 0, 1) : -1;

    /// <summary>The track starting nearest the car (<paramref name="f"/>'s place) within <see cref="StartRadius"/>, and how
    /// far it is (null: none).</summary>
    public (Track Track, float Metres)? Nearest(TelemetryFrame? f, string game)
    {
        if (f is { HasRace: true, TrackKey.Length: > 0 }) return ByKey(f, game) is { } keyed ? (keyed, float.NaN) : null;
        if (f is not { HasRace: true } || (f.PosX == 0 && f.PosY == 0 && f.PosZ == 0)) return null;
        // (since 4.10.12 where its race starts or its event is entered, the nearer)
        // (since 4.13.4 on another of the game's maps when none of the map set's is near)
        string? map = inRace ? raceMap : settings.MapOf(game);
        var near = settings.Tracks.Where(t => OnMap(t, game, null, true)).Select(t => (t, Math.Min(Dist(t.X - f.PosX, t.Y - f.PosY, t.Z - f.PosZ),
                t.Entry is { Length: 3 } e ? Flat(e[0] - f.PosX, e[2] - f.PosZ) : float.MaxValue)))
            .Where(x => x.Item2 <= StartRadius).OrderBy(x => x.Item2).ToList();
        var best = near.FirstOrDefault(x => x.t.Map == map);
        if (best.t == null) best = near.FirstOrDefault();
        return best.t == null ? null : best;
    }

    /// <summary>(since 4.13.4) The car's on another of the game's maps than the one set (found by a track: the race's, or
    /// one it's right on top of in free roam): that map (null: the main one).</summary>
    public event Action<string, string?>? MapSeen;

    /// <summary>(since 4.13.4) In a race whose track is known: its map is the track's, not the ground's.</summary>
    public bool MapKnown => inRace && (mapFound || Track is { Key: null });

    /// <summary>In free roam: right on top of another map's track or its entry, with none of the map set's within the start
    /// radius, the car's on that map.</summary>
    private void OnTop(TelemetryFrame f)
    {
        if (!AnalysisSettings.Worlds.ContainsKey(game)) return;
        string? map = settings.MapOf(game);
        Track? top = null;
        float topAt = OnTopRadius;
        foreach (var t in settings.Tracks)
        {
            if (!OnMap(t, game, null, true)) continue;
            float d = Dist(t.X - f.PosX, t.Y - f.PosY, t.Z - f.PosZ);
            if (t.Entry is { Length: 3 } e) d = Math.Min(d, Dist(e[0] - f.PosX, e[1] - f.PosY, e[2] - f.PosZ));
            if (t.Map == map) { if (d <= StartRadius) return; continue; }
            if (d <= topAt) { top = t; topAt = d; }
        }
        if (top == null) return;
        Logging.Log.Here.Info($"Analysis: at {settings.TrackName(top.Id)} ({topAt:0} m): on {top.Map ?? AnalysisSettings.Worlds[game][0]}");
        MapSeen?.Invoke(game, top.Map);
    }

    /// <summary>The track the car is at: its race's, or (none) the one starting nearest it, and how far from its start
    /// (null: none, or no place).</summary>
    public (Track Track, float Metres)? Here(TelemetryFrame? f, string game)
    {
        if (inRace && Track is { Key: not null } k && f is { HasRace: true }) return (k, float.NaN);
        if (f is not { HasRace: true } || (f.PosX == 0 && f.PosY == 0 && f.PosZ == 0)) return null;
        if (inRace && Track is { } t) return (t, Dist(t.X - f.PosX, t.Y - f.PosY, t.Z - f.PosZ));
        return Nearest(f, game);
    }

    /// <summary>(since 4.5.0) A lap or result of the race started then is kept: its session log is kept too, and its
    /// file name returned for the record.</summary>
    public Func<DateTime, string?>? Claim { get; set; }

    /// <summary>(since 4.10.14) The race started then was left before its finish: its session log (and video) deleted;
    /// (since 4.20.2) its file's name returned (null: none).</summary>
    public Func<DateTime, string?>? Drop { get; set; }

    /// <summary>(since 4.20.2) A race left before its finish: its session log's name (deleted, or kept marked incomplete),
    /// so a share of it can be taken off the server.</summary>
    public event Action<string>? Left;

    /// <summary>(since 4.20.2) When the race (or run) being driven started, while how it ends isn't known yet (null:
    /// none): its session isn't shared until it's finished, left or over.</summary>
    public DateTime? Undecided => inRace && !finished ? raceAt : null;

    /// <summary>(since 4.20.2) The app closing: a race still being driven ends as if its data had stopped (finished, or
    /// left before its finish), so its session isn't shared at the next start as if it were whole.</summary>
    public void Close()
    {
        if (!inRace) return;
        if (lastRace.Sessions) EndRun("the app closing");
        else if (!finished) { Logging.Log.Here.Info("Analysis: the app closing in a race"); Stopped(Clock()); }
        inRace = false;
    }

    /// <summary>Recording (the tool's on): otherwise races are followed, but no lap is kept and no track added.</summary>
    public bool Recording { get; set; }

    /// <summary>(since 4.21.2) Every frame, from the reading thread (under the same lock as <see cref="Feed"/>, which gets
    /// the newest only, 10 times a second): the frame furthest into the lap, so a finish where the data stops is judged on
    /// the last frame sent, not the last one ticked (up to 0.1 s short), and the frame's step.</summary>
    public void See(TelemetryFrame f)
    {
        if (!inRace || finished || f.Sessions || !f.HasRace || !f.Live || f.RaceTime <= 0 || f.LapNumber != lastLap) return;
        if (seenCount > 0 && f.RaceTime <= seen[(seenCount - 1) % seen.Length]) seenCount = 0; // (still, or rewound)
        seen[seenCount++ % seen.Length] = f.RaceTime;
        if (f.Distance - lapStartDistance >= furthestDriven)
        {
            furthestDriven = f.Distance - lapStartDistance;
            f.CopyTo(furthest);
            furthestStep = FrameStep;
        }
    }

    /// <param name="game">The game being read ("FH6"…): tracks and laps are its own.</param>
    public void Feed(TelemetryFrame f, string game)
    {
        this.game = game;
        if (f.Sessions) { FeedSessions(f); return; }
        if (!f.HasRace || !f.Live) { if (f.HasRace) notLiveAt = Clock(); return; }
        float rt = f.RaceTime;
        long now = Clock();
        if (rt <= 0)
        {
            // back in free roam (or the race ended)
            if (inRace)
            {
                Logging.Log.Here.Info($"Analysis: race ended ({lastRaceTime:0.0} s, {lapsEnded} laps ended{(finished ? ", finished" : "")}, data stopped {(now - lastLiveAt) / 1000.0:0.0} s)");
                Intro(now);
                Stopped(now);
            }
            inRace = false;
            Track = null;
            lastRaceTime = 0;
            racers = 0;
            if (f.PosX != 0 || f.PosY != 0 || f.PosZ != 0)
            {
                if (roamAt > 0 && now - roamAt >= GapMs && Dist(f.PosX - roamX, f.PosY - roamY, f.PosZ - roamZ) > SeriesRadius)
                {
                    jumpedFrom = new[] { roamX, roamY, roamZ };
                    jumpedAt = now;
                }
                roamX = f.PosX; roamY = f.PosY; roamZ = f.PosZ; roamAt = now;
                OnTop(f);
            }
            return;
        }
        // (since 4.10.13) rewound: back after the data stopped, its clock a little back, the car on the road it drove
        // (not a restart: it was taken for a new race, and the race split in two)
        if (inRace && !finished && rt < lastRaceTime - 1 && now - lastLiveAt >= GapMs && Rewound(f, rt))
        {
            Logging.Log.Here.Info($"Analysis: rewound {lastRaceTime - rt:0.0} s{(f.LapNumber < lastLap ? ", to the lap before" : "")}");
            // (since 4.10.14 back over the line: the lap before again, its number not kept twice)
            if (f.LapNumber < lastLap && lapsEnded > 0)
            {
                lapsEnded--;
                lapStartDistance = prevLapStart;
                lapEndRaceTime = prevLapEnd;
                lastLap = f.LapNumber;
            }
            lapLastLap = f.LastLap;
            furthestDriven = f.Distance - lapStartDistance;
            f.CopyTo(furthest);
            furthestStep = FrameStep;
        }
        // a race starts, or starts again (restarted: its clock back near 0, or back at all after the data stopped)
        else if (!inRace || (rt < 0.5f && lastRaceTime > 2) || (rt < lastRaceTime - 1 && now - lastLiveAt >= GapMs))
        {
            // (the next race of a series, straight after this one's finish: it starts somewhere else)
            bool again = inRace && Dist(f.PosX - startX, f.PosY - startY, f.PosZ - startZ) <= SeriesRadius;
            if (inRace && !again) { Intro(now); Stopped(now); }
            // (since 4.10.12) the event entered where the car just was in free roam (a restart: where this one was)
            var seen = new List<float[]>();
            if (introEntry != null && now - introAt < IntroMs) seen.Add(introEntry);
            introEntry = null;
            if (jumpedFrom != null && now - jumpedAt < EntryMs) seen.Add(jumpedFrom);
            if (roamAt > 0 && now - roamAt < EntryMs) seen.Add(new[] { roamX, roamY, roamZ });
            roamAt = 0;
            jumpedFrom = null;
            inRace = true;
            raceAt = DateTime.Now;
            madeHere = false;
            startX = f.PosX; startY = f.PosY; startZ = f.PosZ;
            path.Clear();
            path.Add(f.PosX, f.PosZ);
            lapStartDistance = raceStartDistance = f.Distance;
            lastLap = f.LapNumber;
            racers = 0;
            startPos = lastPos = f.RacePosition;
            lapsEnded = recorded = 0;
            firstLength = 0;
            finished = lapsRaised = false;
            startLastLap = lapLastLap = f.LastLap;
            stillSince = 0;
            furthestDriven = furthestStep = 0;
            seenCount = 0;
            f.CopyTo(furthest);
            timeAttack = false;
            attackUndecided = game.StartsWith("FH", StringComparison.OrdinalIgnoreCase) && f.TrackKey.Length == 0
                && f.RacePosition == 0 && f.LapNumber == 0 && f.LastLap <= 0;
            lineX = attackPrevX = f.PosX; lineZ = attackPrevZ = f.PosZ; lineDX = lineDZ = 0;
            attackStartRt = attackLapRt = attackPrevRt = rt;
            attackLapDistance = attackPrevDistance = f.Distance;
            attackLap = true;
            attackLaps = 0;
            lapPath.Clear();
            lapPath.Add(f.PosX, f.PosZ);
            var last = Track;
            bool lastByEntry = byEntry;
            int nearCount = 0;
            Track? Resolve()
            {
                var near = Near().ToList();
                nearCount = near.Count;
                // (since 3.31.1, where starts overlap) a named place nearer than any track here is this race's
                var place = Place();
                // (since 4.10.12) the track whose event is entered where this one was
                Track? entered = null;
                if (seen.Count > 0 || !again)
                {
                    entry = seen.FirstOrDefault(e => Entered(e) != null) ?? seen.FirstOrDefault();
                    entered = entry != null ? Entered(entry) : null;
                }
                else if (lastByEntry && last != null && settings.Tracks.Contains(last) && last.Map == raceMap) entered = last;
                byEntry = entered != null;
                return entered ?? (place != null && (near.Count == 0 || Apart(place) < Apart(near[0])) ? place : near.Count == 1 ? near[0] : null);
            }
            raceMap = settings.MapOf(game);
            Track = Resolve();
            mapFound = Track != null || nearCount > 0;
            // (since 4.13.4) nothing here on the map set: the game's other maps, the one with a track (or a place) nearest
            // (Horizon doesn't say which it's on; two tracks starting here are told apart by the lap, on that map)
            if (!mapFound && f.TrackKey.Length == 0 && AnalysisSettings.Worlds.TryGetValue(game, out var maps))
            {
                string? set = raceMap;
                (Track? Track, string? Map, float[]? Entry, bool ByEntry, int Near, float At)? found = null;
                foreach (var m in maps.Select((m, i) => i == 0 ? null : m).Where(m => m != set))
                {
                    raceMap = m;
                    var t = Resolve();
                    float at = Near().Select(Apart).Concat(Place() is { } pl ? new[] { Apart(pl) } : Array.Empty<float>()).DefaultIfEmpty(float.MaxValue).Min();
                    if (t != null) at = Math.Min(at, Apart(t));
                    if (byEntry && t != null && entry != null && EntryOf(t) is { } e) at = Math.Min(at, Flat(e[0] - entry[0], e[2] - entry[2]));
                    if (at < float.MaxValue && (found == null || at < found.Value.At)) found = (t, m, entry, byEntry, nearCount, at);
                }
                raceMap = set;
                if (found is { } hit)
                {
                    (Track, raceMap, entry, byEntry, nearCount) = (hit.Track, hit.Map, hit.Entry, hit.ByEntry, hit.Near);
                    mapFound = true;
                    Logging.Log.Here.Info($"Analysis: {(hit.Track != null ? settings.TrackName(hit.Track.Id) + " is" : hit.Near + " tracks start here")} on {hit.Map ?? maps[0]}, not {set ?? maps[0]} ({hit.At:0} m)");
                }
                else Resolve();
            }
            if (mapFound && f.TrackKey.Length == 0 && raceMap != settings.MapOf(game)) MapSeen?.Invoke(game, raceMap);
            // (since 4.10.0 Motorsport (2023) says which track it is)
            if (f.TrackKey.Length > 0) Track = ByKey(f, game) ?? (Recording ? AddKeyed(f) : null);
            Logging.Log.Here.Info($"Analysis: race started at {startX:0}, {startY:0}, {startZ:0} ({(Track != null ? "on " + settings.TrackName(Track.Id) : nearCount + " tracks start here")}{(entry != null ? $", entered at {entry[0]:0}, {entry[1]:0}, {entry[2]:0}{(byEntry ? "" : ", no track's")}" : "")})");
        }
        // (since 3.30.3) back after a gap, the clock as it was but the car somewhere else: the race is over (the next
        // one loading), judged on the furthest frame; these frames are no part of it. (since 4.21.3) Not with the clock
        // run on: the app missed frames (busy), the race went on. (since 4.21.5) The clock run on after the game sent frames
        // not driving in the gap (Bandai Asuma's results: 35 s, the clock 29 s on), or after a whole Horizon sprint, is
        // over too, wherever the car is
        // (since 4.26.3) not a car reset: a few seconds, the clock run on as long, the car put back on the road near
        // where it was, a little less driven (FH5's The Gauntlet: 3.5 s, 143 m away, 13 m less; it was taken for its end;
        // since 4.26.7 up to 400 m less: Estadio Cross Country's 3.6 s, 124 m away, 235 m less)
        else if (!finished && !timeAttack && !attackUndecided && now - lastLiveAt >= GapMs && rt >= lastRaceTime - 1
            && !CarReset(now, rt, f)
            && (rt < lastRaceTime + 1
                ? lastRace.Distance - f.Distance > 100 || Dist(f.PosX - lastRace.PosX, f.PosY - lastRace.PosY, f.PosZ - lastRace.PosZ) > SeriesRadius
                : notLiveAt > lastLiveAt || (lapsEnded == 0 && game.StartsWith("FH", StringComparison.OrdinalIgnoreCase) && Whole(furthestDriven))))
        {
            Logging.Log.Here.Info($"Analysis: back after {(now - lastLiveAt) / 1000.0:0.0} s somewhere else ({lastRace.Distance - f.Distance:0} m less driven): the race is over");
            Stopped(now);
            finished = true;
        }
        // a sprint's finish: no lap ends, the race clock stops (or LastLap is set to the race's time)
        lastLiveAt = now;
        f.CopyTo(lastRace);
        bool still = rt == lastRaceTime;
        if (!still) stillSince = 0;
        else if (stillSince == 0) stillSince = now;
        lastRaceTime = rt;
        if (finished) return;
        if (f.Distance - lapStartDistance >= furthestDriven)
        {
            furthestDriven = f.Distance - lapStartDistance;
            f.CopyTo(furthest);
            furthestStep = FrameStep;
        }
        path.Add(f.PosX, f.PosZ);
        racers = Math.Max(racers, f.RacePosition);
        // (since 3.28.1) the place it started in (its first) and is in, for the race's result
        if (f.RacePosition > 0)
        {
            lastPos = f.RacePosition;
            if (startPos == 0) startPos = f.RacePosition;
        }
        if (attackUndecided)
        {
            if (f.RacePosition > 0 || f.LapNumber != lastLap || f.LastLap > 0) attackUndecided = false;
            else if (rt - attackStartRt >= AttackSecs)
            {
                attackUndecided = false;
                timeAttack = true;
                Logging.Log.Here.Info("Analysis: Time Attack (no lap, lap time or place from the game): laps cut at the line where it started");
            }
        }
        if (timeAttack || attackUndecided)
        {
            TimeAttack(f, rt);
            if (timeAttack) return;
        }
        if (lapsEnded == 0 && f.LapNumber == lastLap && rt > 5 && f.Distance - lapStartDistance > 100 && Whole(f.Distance - lapStartDistance))
        {
            if (f.LastLap > 0 && f.LastLap != startLastLap && Math.Abs(f.LastLap - rt) < 2) { Finish(f, f.LastLap, "LastLap set"); return; }
            if (stillSince != 0 && now - stillSince >= FinishMs) { Finish(f, rt, "the race clock stopped"); return; }
        }
        // (since 3.28.0) a circuit's last lap: no lap number follows it, the race clock stops or LastLap takes its time
        // (once most of a lap is driven)
        if (lapsEnded > 0 && f.LapNumber == lastLap && Track is { Length: > 0 } circuit && f.Distance - lapStartDistance >= circuit.Length * FinishShare)
        {
            if (f.LastLap > 0 && f.LastLap != lapLastLap) { LastLap(f, f.LastLap, "LastLap set"); return; }
            if (stillSince != 0 && now - stillSince >= FinishMs && f.CurrentLap > 0) { LastLap(f, f.CurrentLap, "the race clock stopped"); return; }
        }
        if (f.LapNumber < lastLap) { lastLap = f.LapNumber; return; } // rewound
        if (f.LapNumber == lastLap) return;

        // a lap ended: Forza's LastLap is its time (a sprint's, if it ends one with none: the race's)
        float length = f.Distance - lapStartDistance;
        prevLapStart = lapStartDistance;
        prevLapEnd = lapEndRaceTime;
        lapStartDistance = f.Distance;
        int lapNo = lastLap + 1;
        lastLap = f.LapNumber;
        lapsEnded++;
        lapLastLap = f.LastLap;
        lapEndRaceTime = rt;
        furthestDriven = 0;
        f.CopyTo(furthest);
        furthestStep = FrameStep;
        float time = f.LastLap > 0 ? f.LastLap : lapNo == 1 ? rt : 0;
        if (lapNo <= recorded) { Logging.Log.Here.Info($"Analysis: lap {lapNo} ended again after a rewind (its first time kept)"); return; }
        Record(f, lapNo, time, length);
    }

    /// <summary>The race's data stopped and came back in free roam or another race: Forza sends nothing after the finish
    /// line, so a sprint that drove far enough (most of its length, once it's known) finished there, and a circuit's
    /// last lap (most of a lap driven) ended there, in its current lap time. Judged on the frame furthest into the lap
    /// (since 3.30.3; the last one before: frames after the finish could make it look undriven). A circuit whose lap
    /// number went up at the line (Horizon 5) finished there when hardly any of the next lap was driven.</summary>
    private void Stopped(long now)
    {
        if (finished) return;
        if (timeAttack)
        {
            finished = true;
            Logging.Log.Here.Info($"Analysis: Time Attack ended ({attackLaps} laps)");
            return;
        }
        Judge(now);
        if (!finished) Unfinished(furthest, lapsEnded, lastRaceTime);
    }

    /// <summary>(since 4.28.4) A Time Attack frame: a lap ends where the car crosses the line where the run started,
    /// going the way it drove off, a whole lap on (<see cref="Whole"/>); its time the race clock between the crossings
    /// (each found between two frames). The car put back (a restart, a rewind: less driven, or somewhere else) breaks the
    /// lap being driven: the next starts at the line.</summary>
    private void TimeAttack(TelemetryFrame f, float rt)
    {
        float px = attackPrevX, pz = attackPrevZ, prt = attackPrevRt, pd = attackPrevDistance;
        attackPrevX = f.PosX; attackPrevZ = f.PosZ; attackPrevRt = rt; attackPrevDistance = f.Distance;
        if (pd - f.Distance > 100 || Flat(f.PosX - px, f.PosZ - pz) > SeriesRadius)
        {
            if (timeAttack && attackLap) Logging.Log.Here.Info($"Analysis: Time Attack lap {attackLaps + 1} broken (the car put back): the next from the line");
            attackLap = false;
            return;
        }
        lapPath.Add(f.PosX, f.PosZ);
        if (lineDX == 0 && lineDZ == 0)
        {
            float away = Flat(f.PosX - lineX, f.PosZ - lineZ);
            if (away >= 10) { lineDX = (f.PosX - lineX) / away; lineDZ = (f.PosZ - lineZ) / away; }
            return;
        }
        float before = (px - lineX) * lineDX + (pz - lineZ) * lineDZ, after = (f.PosX - lineX) * lineDX + (f.PosZ - lineZ) * lineDZ;
        if (!(before < 0 && after >= 0) || MathF.Abs((f.PosZ - lineZ) * lineDX - (f.PosX - lineX) * lineDZ) > LineReach) return;
        float driven = f.Distance - attackLapDistance;
        // (a road passing the line again within the lap: not its end)
        if (attackLap && !Whole(driven)) return;
        float at = prt + (rt - prt) * (-before / (after - before));
        if (attackLap) AttackLap(f, at - attackLapRt, driven);
        attackLap = true;
        attackLapRt = at;
        attackLapDistance = f.Distance;
        lapPath.Clear();
        lapPath.Add(f.PosX, f.PosZ);
    }

    /// <summary>(since 4.28.4) A Time Attack lap: on the track whose road it drove (none: not kept), its number in the
    /// run; the track's laps and field aren't learnt from it.</summary>
    private void AttackLap(TelemetryFrame f, float time, float length)
    {
        attackLaps++;
        if (!Recording || !(time > 0)) return;
        if (TrackRoutes.Best(settings.Tracks.Where(t => OnMap(t, game, raceMap) && t.Length > 0 && Flat(t.X - lineX, t.Z - lineZ) <= EntryReach),
                lapPath, lineX, lineZ) is { } road)
            Track = road.Track;
        else if (Track == null || attackLaps == 1)
        {
            Track = null;
            Logging.Log.Here.Info($"Analysis: Time Attack lap {attackLaps} ({Blocks.LapTime(time)}) on none of the app's tracks' roads: not kept");
            return;
        }
        var lap = new LapRecord
        {
            At = DateTime.Now, Game = game, Track = Track.Id, Car = f.CarOrdinal, Class = f.CarClass, Pi = f.CarPi, Drive = f.Drivetrain,
            Lap = attackLaps, Time = time, Length = length, Session = Claim?.Invoke(raceAt),
        };
        Logging.Log.Here.Info($"Analysis: Time Attack lap {attackLaps} on {settings.TrackName(Track.Id)} in {settings.CarName(game, f.CarOrdinal)}: {Blocks.LapTime(time)}");
        store.Add(lap);
        recorded = Math.Max(recorded, attackLaps);
    }

    /// <summary>(since 4.13.6) The race left now: its entry kept for the next if nothing of it was driven (an intro).</summary>
    private void Intro(long now)
    {
        introEntry = !finished && lapsEnded == 0 && furthestDriven <= 100 && entry != null ? entry : null;
        introAt = now;
    }

    /// <summary>(since 4.21.2) How far the race clock moved a frame, over the last 5 seen (0: not known); since 4.21.10
    /// the middle of the 5 steps, not their average (a frame not received made it a fifth of a frame longer).</summary>
    private float FrameStep
    {
        get
        {
            if (seenCount < seen.Length) return 0;
            Span<float> steps = stackalloc float[seen.Length - 1];
            for (int i = 0; i < steps.Length; i++)
                steps[i] = seen[(seenCount + i + 1) % seen.Length] - seen[(seenCount + i) % seen.Length];
            steps.Sort();
            float step = steps[steps.Length / 2];
            return step is > 0 and < 0.05f ? step : 0;
        }
    }

    /// <summary>(since 4.21.2) A time a frame on from <see cref="furthest"/>, to the millisecond (the games' own are).</summary>
    private float AFrameOn(float time) => furthestStep > 0 ? MathF.Round(time + furthestStep, 3) : time;

    private void Judge(long now)
    {
        var f = furthest;
        float driven = furthestDriven;
        bool gap = now - lastLiveAt >= GapMs;
        string why = $"{lastRaceTime:0.0} s, {lapsEnded} laps ended, {driven:0} m into the lap{(Track is { Length: > 0 } k ? $" of {k.Length:0} m" : "")}{(gap ? ", the data stopped" : "")}";
        if (f.RaceTime <= 5)
        {
            Logging.Log.Here.Info($"Analysis: not a finish ({why})");
            return;
        }
        if (lapsEnded > 0)
        {
            // (a circuit's last lap ended even when the data didn't stop first: since 3.28.0, the third lap of three was lost
            // when the race clock went straight to 0 at the line)
            if (Track is { Length: > 0 } lapped && driven >= lapped.Length * FinishShare && f.CurrentLap > 0)
            {
                finished = true;
                // (since 4.21.2) the frame that crossed the line wasn't sent: a frame on from the last one
                float lap = AFrameOn(f.CurrentLap);
                Logging.Log.Here.Info($"Analysis: last lap ended ({why}) in {lap:0.000} s (the last frame sent {f.CurrentLap:0.000} s, a frame {furthestStep * 1000:0.0} ms)");
                Record(f, lastLap + 1, lap, driven);
                Result(f, lastLap + 1, AFrameOn(f.RaceTime));
            }
            else if (Track is { Length: > 0 } after && driven < after.Length * (1 - FinishShare) && lapEndRaceTime > 0)
            {
                finished = true;
                Logging.Log.Here.Info($"Analysis: finished at the end of lap {lapsEnded} ({why})");
                Result(f, lapsEnded, lapEndRaceTime);
            }
            else Logging.Log.Here.Info($"Analysis: not a finish ({why})");
            return;
        }
        if (driven <= 100) { Logging.Log.Here.Info($"Analysis: not a finish ({why})"); return; }
        if (!gap) { Logging.Log.Here.Info($"Analysis: not a finish, the data didn't stop ({why})"); return; }
        if (Track is { Length: > 0 } known && driven < known.Length * FinishShare)
            Logging.Log.Here.Info($"Analysis: not a finish ({driven:0} m of {settings.TrackName(known.Id)}'s {known.Length:0} m)");
        else if (!Whole(driven)) Logging.Log.Here.Info($"Analysis: not a finish ({driven:0} m: short of a whole run, {HorizonWhole:0})");
        // (since 4.21.2) the frame that crossed the line wasn't sent: a frame on from the last one
        else Finish(f, AFrameOn(f.RaceTime), $"the data stopped, the last frame sent {f.RaceTime:0.000} s, a frame {furthestStep * 1000:0.0} ms");
    }

    /// <summary>(since 4.21.3) As far as a whole sprint or lap goes (Horizon: <see cref="HorizonWhole"/>; any in the others).</summary>
    private bool Whole(float driven) => !game.StartsWith("FH", StringComparison.OrdinalIgnoreCase) || driven >= HorizonWhole;

    /// <summary>A circuit's last lap ended (the finish): recorded, nothing more until the next race.</summary>
    private void LastLap(TelemetryFrame f, float time, string why)
    {
        finished = true;
        Logging.Log.Here.Info($"Analysis: last lap ended ({why}) in {time:0.00} s");
        Record(f, lastLap + 1, time, f.Distance - lapStartDistance);
        Result(f, lastLap + 1, f.RaceTime);
    }

    /// <summary>A sprint finished: its one lap recorded, nothing more until the next race.</summary>
    private void Finish(TelemetryFrame f, float time, string why)
    {
        finished = true;
        Logging.Log.Here.Info($"Analysis: sprint finished ({why}) in {time:0.000} s");
        Record(f, 1, time, f.Distance - lapStartDistance);
        Result(f, 1, time);
    }

    /// <summary>(since 3.28.1) A race finished: its result (where the car started and finished) recorded.</summary>
    private void Result(TelemetryFrame f, int laps, float time)
    {
        // (since 4.26.9) on none of the app's tracks: one added, to be named in the Track Manager (its session and video kept)
        if (Recording && Track == null && time > 0 && TrackManager.Editable(game)) Track = Add(firstLength > 0 ? firstLength : f.Distance - raceStartDistance);
        if (!Recording || Track == null || !(time > 0))
        {
            Logging.Log.Here.Info($"Analysis: race not kept ({(!Recording ? "not recording" : Track == null ? "no track" : "no time")})");
            return;
        }
        // (4.21.15-4.23.1b also by its laps, then its time: an event's laps change with its kind, a seasonal one's, or the
        // driver's choice, so neither says which track it was)
        if (ByRoute(true) is { } routed)
        {
            store.Retrack(Track.Id, routed.Id, raceAt);
            Track = routed;
        }
        var race = new RaceRecord
        {
            At = DateTime.Now, Game = game, Track = Track.Id, Car = f.CarOrdinal, Class = f.CarClass, Pi = f.CarPi,
            Laps = laps, Time = time, Start = startPos, Finish = f.RacePosition > 0 ? f.RacePosition : lastPos, Racers = Racers,
            Session = Claim?.Invoke(raceAt),
        };
        Logging.Log.Here.Info($"Analysis: race on {settings.TrackName(Track.Id)} finished in {Blocks.LapTime(time)}, started {race.Start}, finished {race.Finish} of {race.Racers}");
        store.Add(race);
        Raced?.Invoke(Info(race, true));
    }

    /// <summary>(since 4.24.0) What this race was, for <see cref="Raced"/>.</summary>
    private RaceInfo Info(RaceRecord race, bool whole) => new()
    {
        At = race.At, Session = race.Session, Game = game, Map = Track?.Map ?? raceMap, Track = race.Track, X = startX, Y = startY, Z = startZ,
        Entry = entry != null && Flat(entry[0] - startX, entry[2] - startZ) <= EntryReach ? entry : null, Length = firstLength,
        Laps = race.Laps, Racers = race.Racers, Time = race.Time, Finished = whole, Points = TrackManager.Flatten(path.Points),
    };

    /// <summary>(since 4.23.1b) The track whose road this race drove (<see cref="TrackRoutes.Better"/>), when it isn't
    /// the one it was taken for at its start: of the app's tracks starting within <see cref="EntryReach"/> (The Goliath,
    /// kept as Legend Island Trail 61 m away). <paramref name="whole"/>: the race was driven to its finish.</summary>
    private Track? ByRoute(bool whole)
    {
        if (!Known || Track is not { Key: null } t) return null;
        var others = settings.Tracks.Where(o => OnMap(o, game, t.Map) && o.Length > 0 && Flat(o.X - startX, o.Z - startZ) <= EntryReach);
        if (TrackRoutes.Better(t, others, path, whole) is not { } better) return null;
        Logging.Log.Here.Info($"Analysis: the road driven is {settings.TrackName(better.Track.Id)}'s ({better.Score:P0}), not {settings.TrackName(t.Id)}'s ({better.OwnScore:P0})");
        return better.Track;
    }

    private void Record(TelemetryFrame f, int lapNo, float time, float length)
    {
        if (!(time > 0) || !Recording) return;
        if (f.TrackKey.Length > 0)
        {
            Track ??= ByKey(f, game) ?? AddKeyed(f);
            if (Track.Length <= 0 && length > 100) { Track.Length = length; settings.Save(); }
        }
        else if (lapNo == 1 || Track == null)
        {
            if (lapNo == 1) firstLength = length;
            Track = Find(length) ?? Add(length);
            if (Track == null)
            {
                if (lapNo == 1) Logging.Log.Here.Info($"Analysis: a race on none of the app's tracks: its laps not kept");
                return;
            }
        }
        else if (lapNo == 2 && Sprint(Track))
        {
            // (since 4.26.9) a sprint has no second lap: a circuit on its grid (FH5's Lab "Festival High Speed Circuit",
            // Reservorio Sprint's road twice), or one to name in the Track Manager
            var sprint = Track;
            var circuit = settings.Tracks.FirstOrDefault(o => OnMap(o, game, sprint.Map) && o.Length > 0 && !Sprint(o)
                && Flat(o.X - sprint.X, o.Z - sprint.Z) <= SameGrid) ?? Add(firstLength > 0 ? firstLength : length);
            if (circuit == null) return;
            Logging.Log.Here.Info($"Analysis: a second lap: not {settings.TrackName(sprint.Id)} (a sprint), {settings.TrackName(circuit.Id)}");
            store.Retrack(sprint.Id, circuit.Id, raceAt);
            Track = circuit;
        }
        else if (madeHere && lapNo == 2)
        {
            Track.Length = length; // (a flying lap measures it better than the first)
            settings.Save();
        }
        bool learnt = false;
        if (lapNo > Track.Laps) { Track.Laps = lapNo; learnt = lapsRaised = true; }
        if (racers > Track.Racers) { Track.Racers = racers; learnt = true; }
        if (learnt) settings.Save();
        var lap = new LapRecord
        {
            At = DateTime.Now, Game = game, Track = Track.Id, Car = f.CarOrdinal, Class = f.CarClass, Pi = f.CarPi, Drive = f.Drivetrain,
            Lap = lapNo, Time = time, Length = length, Session = Claim?.Invoke(raceAt),
        };
        Logging.Log.Here.Info($"Analysis: lap {lapNo} on {settings.TrackName(Track.Id)} in {settings.CarName(game, f.CarOrdinal)}: {Blocks.LapTime(time)}");
        store.Add(lap);
        recorded = Math.Max(recorded, lapNo);
    }

    /// <summary>(since 4.26.9) A track named a sprint (Horizon's "… Sprint", "… Trail"), never raced with laps.</summary>
    private static bool Sprint(Track? t) => t is { Key: null, Laps: <= 1 } && (t.Name.Contains("Sprint", StringComparison.OrdinalIgnoreCase)
        || t.Name.Contains("Trail", StringComparison.OrdinalIgnoreCase));

    /// <summary>(since 4.26.9) Tracks starting this close share a grid, metres.</summary>
    private const float SameGrid = 60;

    /// <summary>The tracks whose races start where this one did (a named place with no race yet isn't one).</summary>
    private IEnumerable<Track> Near() => settings.Tracks.Where(t => OnMap(t, game, raceMap) && t.Length > 0 && Apart(t) <= StartRadius).OrderBy(Apart);

    /// <summary>A track of <paramref name="g"/> found by where its races start, on <paramref name="map"/> (since 4.10.8:
    /// Horizon's maps share their coordinates; since 4.13.4 the race's map, or any).</summary>
    private static bool OnMap(Track t, string g, string? map, bool any = false) => t.Game == g && t.Key == null && (any || t.Map == map);

    private float Apart(Track t)
    {
        return Dist(t.X - startX, t.Y - startY, t.Z - startZ);
    }

    private static float Dist(float dx, float dy, float dz) => MathF.Sqrt(dx * dx + dy * dy + dz * dz);

    /// <summary>(since 4.10.13) Apart on the map, the height left out: Horizon lifts the car hundreds of metres as an event
    /// loads (Snow Fields Hazard Circuit: entered 301 m above its place).</summary>
    private static float Flat(float dx, float dz) => MathF.Sqrt(dx * dx + dz * dz);

    /// <summary>The nearest named place with no race yet within <see cref="PlaceRadius"/> of this race's start.</summary>
    private Track? Place() => settings.Tracks.Where(t => OnMap(t, game, raceMap) && t.Length <= 0 && Apart(t) <= PlaceRadius)
        .OrderBy(Apart).FirstOrDefault();

    /// <summary>(since 4.10.12) The track whose event is entered nearest <paramref name="e"/>, within
    /// the setting's radius: its <see cref="Track.Entry"/>, or a named place with no race yet (since 4.21.4 not Horizon's
    /// floor: an event picked from the map is entered wherever the car was, Bandai Asuma's next to Takashiro's). (since
    /// 4.21.7) Only a track starting within <see cref="EntryReach"/> of this race's start: Edo Circuit's, picked from the
    /// map at The Gauntlet's place 12 km away, was taken for The Gauntlet's.</summary>
    private Track? Entered(float[] e)
    {
        var near = settings.Tracks.Where(t => OnMap(t, game, raceMap) && EntryOf(t) != null && Flat(t.X - startX, t.Z - startZ) <= EntryReach)
            .Select(t => (t, m: EntryOf(t)!)).Select(x => (x.t, d: Flat(x.m[0] - e[0], x.m[2] - e[2])))
            .Where(x => x.d <= settings.StartRadius).ToList();
        if (near.Count == 0) return null;
        // (since 4.26.2) events entered at one marker (FH5's Estadio Circuit and Cross Country): the one starting nearest
        float first = near.Min(x => x.d);
        return near.Where(x => x.d <= first + SameMarker).OrderBy(x => Flat(x.t.X - startX, x.t.Z - startZ)).First().t;
    }

    /// <summary>(since 4.26.3) Back after a gap of at most <see cref="ResetMs"/>, the race clock run on about as long,
    /// within <see cref="ResetRadius"/> of where the car was and at most <see cref="ResetBack"/> metres less driven
    /// (or a little more): the game put the car back on the road, the race goes on.</summary>
    private bool CarReset(long now, float rt, TelemetryFrame f)
    {
        long gap = now - lastLiveAt;
        float back = lastRace.Distance - f.Distance;
        float ran = rt - lastRaceTime;
        return gap <= ResetMs && ran >= gap / 1000f - 1 && ran <= gap / 1000f + 1 && back <= ResetBack && back >= -ResetBack
            && Flat(f.PosX - lastRace.PosX, f.PosZ - lastRace.PosZ) <= ResetRadius;
    }

    private const long ResetMs = 10_000;
    private const float ResetBack = 400, ResetRadius = 400;

    /// <summary>(since 4.26.2) Entries this close count as one event marker.</summary>
    private const float SameMarker = 10;

    /// <summary>(since 4.10.13) Back in the race after a rewind (<paramref name="rt"/> its clock): past its first seconds,
    /// at most <see cref="RewindSecs"/> back, less far driven (since 4.10.14 also back over the line), away from the start.</summary>
    private bool Rewound(TelemetryFrame f, float rt) => IsRewind(rt, lastRaceTime, f.LapNumber, lastLap, f.Distance, lastRace.Distance,
        raceStartDistance, Dist(f.PosX - startX, f.PosY - startY, f.PosZ - startZ));

    /// <summary>(since 4.10.14, shared with <see cref="RaceLog"/>) Back after the data stopped (the game's rewind): the
    /// race clock <paramref name="rt"/> a few seconds back from <paramref name="lastRt"/>, on the same lap or (back over
    /// the line) the one before, less far driven, and <paramref name="fromStart"/> metres from where the race started
    /// (a restart is at the start).</summary>
    internal static bool IsRewind(float rt, float lastRt, int lap, int lastLap, float distance, float lastDistance, float startDistance, float fromStart) =>
        rt >= RestartSecs && lastRt - rt <= RewindSecs && (lap == lastLap || lap == lastLap - 1)
        && distance < lastDistance && distance > startDistance && fromStart > SeriesRadius;

    private const float RestartSecs = 3, RewindSecs = 60;

    /// <summary>(since 4.10.14) A race left before its finish (quit, restarted, the game closed): its session deleted, or
    /// kept marked incomplete, as <see cref="AnalysisSettings.DeleteIncomplete"/> says (since 4.21.6 kept with a whole lap). Only a race against others (a
    /// field seen: not Rivals, a time trial, practice) that ran past its first seconds, and not one that drove all of
    /// its known laps (a finish missed, not a quit; since 4.20.2 known before it: the first race on a track, quit, set
    /// them).</summary>
    private void Unfinished(TelemetryFrame f, int laps, float time)
    {
        if (!Recording || time <= 5 || racers <= 1) return;
        // (since 4.21.6 not one with a whole lap: it's shared, not finished, its laps counted)
        // (since 4.26.9 not one on no track, or one not named yet: kept, for the Track Manager)
        if (settings.DeleteIncomplete && laps == 0 && !(TrackManager.Editable(game) && (Track == null || Track is { Added: true } a && string.IsNullOrWhiteSpace(a.Name))))
        {
            Logging.Log.Here.Info($"Analysis: race left before its finish ({laps} laps, {time:0.0} s): its session deleted");
            if (Drop?.Invoke(raceAt) is { } dropped) Left?.Invoke(dropped);
            return;
        }
        // (since 4.23.1b) its whole laps on the track whose road it drove
        if (Track != null && ByRoute(false) is { } routed)
        {
            store.Retrack(Track.Id, routed.Id, raceAt);
            Track = routed;
        }
        var race = new RaceRecord
        {
            At = DateTime.Now, Game = game, Track = Track?.Id ?? "", Car = f.CarOrdinal, Class = f.CarClass, Pi = f.CarPi,
            Laps = laps, Time = time, Start = startPos, Finish = lastPos, Racers = Racers, Session = Claim?.Invoke(raceAt),
        };
        Logging.Log.Here.Info($"Analysis: race left before its finish ({laps} laps, {time:0.0} s): kept, incomplete");
        if (race.Session == null) return;
        store.AddUnfinished(race);
        Left?.Invoke(race.Session);
        Raced?.Invoke(Info(race, false));
    }

    /// <summary>Where a track's event is entered (since 4.21.7 not an entry further than <see cref="EntryReach"/> from its
    /// start: where the car was when the event was picked from the map, or the last race's finish).</summary>
    private static float[]? EntryOf(Track t) => t.Entry is { Length: 3 } e && Flat(e[0] - t.X, e[2] - t.Z) <= EntryReach ? e
        : t.Length <= 0 ? new[] { t.X, t.Y, t.Z } : null;

    /// <summary>(since 4.21.7) How far from a track's start its event can be entered, metres (Horizon's grids are up to a
    /// few hundred metres from the marker).</summary>
    public const float EntryReach = 2000;

    /// <summary>A lap as long as the track's (since 4.21.8 in Horizon any whole one: its distance is progress, ~5,950 m any
    /// lap, and Festival Sprint's run of 5,734 m didn't fit the 5,399 learnt).</summary>
    private bool Fits(Track t, float length) => Known && t.Key == null ? Whole(length)
        : Math.Abs(t.Length - length) <= Math.Max(t.Length * LengthTolerance, LengthSlack);

    private Track? Find(float length)
    {
        // (since 4.10.12) the track whose event was entered: it, as long as its lap is (a place: its first race)
        if (byEntry && Track is { } entered && settings.Tracks.Contains(entered))
        {
            if (entered.Length > 0 && Fits(entered, length)) return entered;
            if (entered.Length <= 0) return FirstRace(entered, length);
        }
        // (since 3.31.1 the nearest that fits, where starts overlap, not the closest in length)
        var known = Near().FirstOrDefault(t => Fits(t, length));
        // (a place named nearer this race's start than that track: it's its own, not that track again)
        if (known != null && Track is { Length: <= 0 } nearer && settings.Tracks.Contains(nearer) && Apart(nearer) < Apart(known)) known = null;
        // (before 4.18.9 a place named here for a track already known went, the track taking its name)
        if (known != null) return known;
        var place = Track is { Length: <= 0 } named ? named : Place();
        return place == null ? null : FirstRace(place, length);
    }

    /// <summary>A named place's first race: it starts where the race did, as long as its lap; the place (since 4.10.12)
    /// is where its event is entered.</summary>
    private Track FirstRace(Track place, float length)
    {
        place.Entry ??= new[] { place.X, place.Y, place.Z };
        place.X = startX; place.Y = startY; place.Z = startZ;
        place.Length = Math.Max(1, length);
        settings.Save();
        madeHere = true;
        Logging.Log.Here.Info($"Analysis: {settings.TrackName(place.Id)}'s first race (a lap {length:0} m)");
        return place;
    }

    // ---------------------------------------------------------------- the games that name their tracks (since 4.10.0)

    /// <summary>The track the game says the car is on, if it's known.</summary>
    private Track? ByKey(TelemetryFrame f, string game) => settings.Tracks.FirstOrDefault(t => t.Game == game && t.Key == f.TrackKey);

    /// <summary>The track the game says the car is on, added (its name the game's, if it gives one; else to be named).</summary>
    private Track AddKeyed(TelemetryFrame f)
    {
        var t = new Track
        {
            Game = game, Key = f.TrackKey, Name = f.TrackName, Length = Math.Max(0, f.TrackLength),
            X = float.IsNaN(f.TrackEast) ? 0 : f.TrackEast, Z = float.IsNaN(f.TrackNorth) ? 0 : f.TrackNorth,
        };
        settings.Tracks.Add(t);
        settings.Save();
        Logging.Log.Here.Info($"Analysis: a new track, {settings.TrackName(t.Id)} ({f.TrackKey}{(t.Length > 0 ? $", a lap {t.Length:0} m" : "")})");
        if (string.IsNullOrWhiteSpace(t.Name)) NewTrack?.Invoke(t);
        return t;
    }

    private string runKey = "";
    private bool lapCut, checkered;
    private float lapsTime;
    private int fullLaps;
    /// <summary>A lap ended (the game's count went up), waiting for the game's time for it: its length, the last lap's
    /// time before it, when it ended and whether it was cut.</summary>
    private sealed record Waiting(float Length, float Before, long At, bool Cut, bool FromLine);
    /// <summary>The lap being driven started at the line, in this run (not where the car came on track: out of the pits,
    /// the grid, the app started mid-lap).</summary>
    private bool fromLine;
    private Waiting? waiting;

    /// <summary>iRacing and the Assetto Corsas: they say the track, the session, when a lap ends and its time, and the
    /// chequered flag, so a run (a stint on track: <see cref="TelemetryFrame.RaceTime"/>) is followed by those. A lap
    /// is kept when it's a whole one (most of the track's length: not an out lap or the grid to the line), not cut, and
    /// timed; a race's result when a lap ends under the chequered flag.</summary>
    private void FeedSessions(TelemetryFrame f)
    {
        // (the session over: the game in its menus, a replay)
        if (!f.HasRace)
        {
            if (inRace) EndRun("no session");
            return;
        }
        long now = Clock();
        float rt = f.RaceTime;
        if (rt <= 0)
        {
            if (inRace) EndRun("off track");
            return;
        }
        // (paused)
        if (!f.Live) return;
        if (!inRace || f.TrackKey != runKey || rt < lastRaceTime - 1 || f.LapNumber < lastLap)
        {
            if (inRace) EndRun("another session");
            StartRun(f);
        }
        lastRaceTime = rt;
        lastLiveAt = now;
        f.CopyTo(lastRace);
        if (f.Session == SessionKind.Race)
        {
            racers = Math.Max(racers, Math.Max(f.FieldSize, f.RacePosition));
            if (f.RacePosition > 0)
            {
                lastPos = f.RacePosition;
                if (startPos == 0) startPos = f.RacePosition;
            }
            if (f.Checkered) checkered = true;
        }
        if (finished) return;
        if (f.LapNumber > lastLap)
        {
            if (waiting != null) Settle(f, timed: false);
            waiting = new Waiting(f.Distance - lapStartDistance, lapLastLap, now, lapCut, fromLine);
            lapStartDistance = f.Distance;
            lastLap = f.LapNumber;
            lapCut = false;
            fromLine = true;
        }
        else lapCut |= f.LapInvalid;
        // (the game's time for it comes with the lap, or a moment after)
        if (waiting != null && f.LastLap > 0 && f.LastLap != waiting.Before) Settle(f, timed: true);
        else if (waiting != null && now - waiting.At > 3000) Settle(f, timed: false);
    }

    private void StartRun(TelemetryFrame f)
    {
        inRace = true;
        runKey = f.TrackKey;
        raceAt = DateTime.Now;
        lastLap = f.LapNumber;
        lapLastLap = f.LastLap;
        lapStartDistance = raceStartDistance = f.Distance;
        racers = startPos = lastPos = lapsEnded = fullLaps = 0;
        finished = checkered = lapCut = fromLine = lapsRaised = false;
        lapsTime = 0;
        waiting = null;
        Track = ByKey(f, game) ?? (Recording ? AddKeyed(f) : null);
        if (settings.Learn(game, f)) settings.Save();
        Logging.Log.Here.Info($"Analysis: on track ({f.Session}{(Track != null ? ", " + settings.TrackName(Track.Id) : "")}, lap {f.LapNumber + 1})");
    }

    private void EndRun(string why)
    {
        if (waiting != null) Settle(lastRace, timed: lastRace.LastLap > 0 && lastRace.LastLap != waiting.Before);
        Logging.Log.Here.Info($"Analysis: run ended ({why}: {lastRaceTime:0.0} s, {fullLaps} laps{(finished ? ", finished" : "")})");
        // (a race's session left: not off track, a tow, as the race goes on in the next run)
        if (!finished && lastRace.Session == SessionKind.Race && why != "off track") Unfinished(lastRace, fullLaps, lastRaceTime);
        inRace = false;
        Track = null;
        lastRaceTime = 0;
        racers = 0;
    }

    /// <summary>The lap waiting: kept (a whole lap, not cut, timed) or not, and the race's result if it ended under the
    /// chequered flag.</summary>
    private void Settle(TelemetryFrame f, bool timed)
    {
        var w = waiting!;
        waiting = null;
        float time = timed ? f.LastLap : 0;
        lapLastLap = f.LastLap;
        lapsEnded++;
        float length = f.TrackLength > 0 ? f.TrackLength : Track?.Length ?? 0;
        bool whole = w.FromLine && (length > 0 ? w.Length >= length * FinishShare && w.Length <= length * 1.5f : w.Length > 500);
        if (!whole) Logging.Log.Here.Info($"Analysis: not a whole lap ({(w.FromLine ? "" : "not from the line, ")}{w.Length:0} m{(length > 0 ? $" of {length:0}" : "")}), not kept");
        else
        {
            fullLaps++;
            if (time > 0) lapsTime += time;
            if (w.Cut) Logging.Log.Here.Info($"Analysis: lap {fullLaps} cut ({Blocks.LapTime(time)}), not kept");
            else if (time <= 0) Logging.Log.Here.Info($"Analysis: lap {fullLaps} has no time from the game, not kept");
            else RecordSession(f, fullLaps, time, w.Length);
        }
        if (checkered && f.Session == SessionKind.Race && !finished)
        {
            finished = true;
            Logging.Log.Here.Info($"Analysis: race finished ({fullLaps} laps, {Blocks.LapTime(lapsTime)})");
            Result(f, fullLaps, lapsTime);
        }
    }

    private void RecordSession(TelemetryFrame f, int lapNo, float time, float length)
    {
        if (!Recording) return;
        Track ??= ByKey(f, game) ?? AddKeyed(f);
        bool learnt = settings.Learn(game, f);
        if (Track.Length <= 0) { Track.Length = length; learnt = true; }
        if (f.Session == SessionKind.Race)
        {
            if (lapNo > Track.Laps) { Track.Laps = lapNo; learnt = lapsRaised = true; }
            if (racers > Track.Racers) { Track.Racers = racers; learnt = true; }
        }
        if (learnt) settings.Save();
        var lap = new LapRecord
        {
            At = DateTime.Now, Game = game, Track = Track.Id, Car = f.CarOrdinal, Class = f.CarClass, Pi = f.CarPi, Drive = f.Drivetrain,
            Lap = lapNo, Time = time, Length = length, Session = Claim?.Invoke(raceAt),
        };
        Logging.Log.Here.Info($"Analysis: lap {lapNo} on {settings.TrackName(Track.Id)} in {settings.CarName(game, f.CarOrdinal)}: {Blocks.LapTime(time)}");
        store.Add(lap);
    }

    /// <summary>A race on a new track: added as "Track n", but (since 4.18.9) not in a game with the app's tracks
    /// (<see cref="KnownTracks.Games"/>): null, the race on none; (since 4.24.0) in FH4 and FH5 added for the driver to
    /// name in the Track Manager (<see cref="Track.Added"/>).</summary>
    private Track? Add(float length)
    {
        bool mine = KnownTracks.Games.Contains(game);
        if (mine && !TrackManager.Editable(game)) return null;
        // (since 4.10.12 where its event was entered: the next race entered there is on it)
        var t = new Track { Game = game, Map = raceMap, X = startX, Y = startY, Z = startZ, Length = Math.Max(0, length),
            Entry = entry != null && Flat(entry[0] - startX, entry[2] - startZ) <= EntryReach ? entry : null, Added = mine };
        settings.Tracks.Add(t);
        settings.Save();
        madeHere = true;
        Logging.Log.Here.Info($"Analysis: a new track ({settings.TrackName(t.Id)}, a lap {length:0} m)");
        NewTrack?.Invoke(t);
        return t;
    }
}
