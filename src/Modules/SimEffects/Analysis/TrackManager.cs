using System.IO;
using System.Text.Json;
using DaisysApp.Settings;

namespace DaisysApp.Applets.SimEffects.Analysis;

/// <summary>(since 4.24.0) What the tracker saw of a race it kept (<see cref="LapTracker.Raced"/>): where it started,
/// where its event was entered, the road it drove. The Track Manager's Add puts a track there.</summary>
public sealed class RaceInfo
{
    /// <summary>Its record's <see cref="RaceRecord.At"/> and log: the race it is.</summary>
    public DateTime At { get; set; }
    public string? Session { get; set; }
    public string Game { get; set; } = "";
    public string? Map { get; set; }
    public string Track { get; set; } = "";
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }
    public float[]? Entry { get; set; }
    /// <summary>Its first lap's (or the sprint's) distance, as Forza counts it.</summary>
    public float Length { get; set; }
    public int Laps { get; set; }
    public int Racers { get; set; }
    public float Time { get; set; }
    public bool Finished { get; set; }
    /// <summary>The road: X, Z pairs, a point every <see cref="TrackRoutes.Step"/> metres.</summary>
    public int[] Points { get; set; } = Array.Empty<int>();
}

/// <summary>(since 4.24.0) A driver's word on a race's track: Correct, Rename (it was another, or one the app hasn't
/// got) or Add (on none of the app's tracks), with where it started and the road it drove.</summary>
public sealed class TrackReport
{
    public const string Correct = "Correct", Rename = "Rename", Add = "Add";

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime Made { get; set; } = DateTime.Now;
    public string Kind { get; set; } = "";
    public string Game { get; set; } = "";
    public string? Map { get; set; }
    /// <summary>Its track's name, as the driver says ("": a new one not named yet).</summary>
    public string Name { get; set; } = "";
    public string? Type { get; set; }
    /// <summary>The name the app gave the race (null: none, on no track it had).</summary>
    public string? Was { get; set; }
    /// <summary>The app's track the race was kept on, by its <see cref="Track.Found"/> (the file's entry).</summary>
    public DateTime? WasFound { get; set; }
    /// <summary>The track it's on now, by its Found (Add: the new one's, which the file's entry takes).</summary>
    public DateTime? Found { get; set; }
    /// <summary>The local track it's on (here only; an import's is made here).</summary>
    public string? TrackId { get; set; }
    public DateTime RaceAt { get; set; }
    public string? Session { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }
    public float[]? Entry { get; set; }
    public float Length { get; set; }
    public int Laps { get; set; }
    public int Racers { get; set; }
    public float Time { get; set; }
    public int[]? Points { get; set; }
    public string? Version { get; set; }
    /// <summary>Who sent it (an import's: the driver named in its file).</summary>
    public string? By { get; set; }
    public bool Imported { get; set; }
}

/// <summary>
/// (since 4.24.0) The Track Manager's changes (<c>TrackReports.json</c>): a driver says which track a race was on, so
/// the app's tracks (<see cref="KnownTracks"/>) can be mended from others' races. Forza Horizon 4 and 5 only (FH6's are
/// being finished from the developer's rig), and only races kept since <see cref="Since"/>. Any of those can be marked
/// Correct; only the last race raced can be renamed or added, until the next. Rename to a track the app has moves the
/// race onto it; to a new name, or Add, puts a track of the driver's at the race's start (kept by
/// <see cref="KnownTracks.Merge"/>; its road known, <see cref="TrackRoutes.SetLocal"/>). Export writes the changes to a
/// file the developer imports, then puts in Tracks.json and Routes.json (<c>tools/track_reports.py</c>).
/// </summary>
internal static class TrackManager
{
    private sealed class ReportFile
    {
        public List<TrackReport> Reports { get; set; } = new();
        public RaceInfo? Last { get; set; }
    }

    private const string FileName = "TrackReports";
    public const string ExportFormat = "DaisysApp.TrackReports";

    /// <summary>Races kept before this aren't in it (the Track Manager came then).</summary>
    public static readonly DateTime Since = new DateTimeOffset(2026, 11, 28, 16, 19, 0, TimeSpan.FromHours(-5)).LocalDateTime;

    private static readonly HashSet<string> games = new(StringComparer.OrdinalIgnoreCase) { "FH4", "FH5" };

    /// <summary>The games whose races can be renamed, added and marked correct.</summary>
    public static bool Editable(string? game) => game != null && games.Contains(game);

    private static ReportFile file = new();
    private static AnalysisSettings? settings;
    private static LapStore? store;

    /// <summary>A change made, imported or exported (on the UI thread).</summary>
    public static event Action? Changed;

    /// <summary>A race on a track the app doesn't know, its track not named yet.</summary>
    public static event Action<RaceInfo>? Unknown;

    public static IReadOnlyList<TrackReport> Reports => file.Reports;

    /// <summary>The last race kept (any game; null: none since 4.24.0).</summary>
    public static RaceInfo? Last => file.Last;

    public static void Use(AnalysisSettings s, LapStore laps)
    {
        settings = s;
        store = laps;
        file = JsonStore.Load<ReportFile>(FileName);
        // (the roads of the driver's tracks: a race on one is found by it too)
        foreach (var r in file.Reports.Where(r => r.Kind != TrackReport.Correct && r.TrackId != null && r.Points is { Length: >= 8 }))
            if (s.TrackById(r.TrackId) is { Added: true }) TrackRoutes.SetLocal(r.TrackId!, r.Points!);
        // (since 4.26.3) what a renamed race taught the track it was taken for, taken back (renames before it too)
        bool unlearnt = false;
        foreach (var r in file.Reports.Where(r => r.Kind == TrackReport.Rename && !r.Imported && r.WasFound != null))
            unlearnt |= Unlearn(s.Tracks.FirstOrDefault(t => t.Game == r.Game && t.Found.ToUniversalTime() == r.WasFound!.Value.ToUniversalTime()), r.X, r.Z, r.Laps);
        if (unlearnt) s.Save();
    }

    /// <summary>(since 4.26.3) A track that learnt its start from a race on another (its start where that race's was,
    /// within 10 m) back to its place, its length and laps unknown again. False: nothing learnt from it.</summary>
    private static bool Unlearn(Track? t, float x, float z, int laps)
    {
        if (t is not { Added: false, Key: null, Length: > 0, Entry: { Length: 3 } e }) return false;
        if (MathF.Sqrt((t.X - x) * (t.X - x) + (t.Z - z) * (t.Z - z)) > 10) return false;
        Logging.Log.Here.Info($"Analysis: {t.Name}'s start, length and laps taken back (learnt from a race renamed off it)");
        (t.X, t.Y, t.Z) = (e[0], e[1], e[2]);
        t.Entry = null;
        t.Length = 0;
        if (t.Laps == laps) t.Laps = 0;
        return true;
    }

    private static void Save()
    {
        JsonStore.Save(FileName, file);
        Changed?.Invoke();
    }

    /// <summary>A race kept (<see cref="LapTracker.Raced"/>): it's the last; on a track of the driver's not named yet,
    /// <see cref="Unknown"/>.</summary>
    public static void Raced(RaceInfo info)
    {
        file.Last = info;
        if (Editable(info.Game) && info.At >= Since && settings?.TrackById(info.Track) is { Added: true } t && string.IsNullOrWhiteSpace(t.Name))
        {
            Put(Report(TrackReport.Add, info, t, null));
            TrackRoutes.SetLocal(t.Id, info.Points);
            Save();
            Unknown?.Invoke(info);
        }
        else JsonStore.Save(FileName, file);
        Changed?.Invoke();
    }

    /// <summary>The races that can be marked correct: FH4's and FH5's kept since <see cref="Since"/>, newest first.</summary>
    public static IEnumerable<RaceRecord> Races() => store == null ? Enumerable.Empty<RaceRecord>()
        : store.Races.Concat(store.Unfinished).Where(r => Editable(r.Game) && r.At >= Since).OrderByDescending(r => r.At);

    /// <summary>The last race's record (null: none, or it isn't in the store).</summary>
    public static RaceRecord? LastRecord() => file.Last is { } last && store != null
        ? store.Races.Concat(store.Unfinished).FirstOrDefault(r => Same(r, last.Session, last.At)) : null;

    /// <summary>Why the last race can't be renamed (null: it can).</summary>
    public static string? CantRename()
    {
        if (file.Last is not { } last || LastRecord() == null) return T("No race since the Track Manager came");
        if (!Editable(last.Game)) return F("{0}'s tracks can't be changed", last.Game);
        if (last.At < Since) return T("Raced before the Track Manager came");
        return null;
    }

    public static bool CanCorrect(RaceRecord r) => Editable(r.Game) && r.At >= Since;

    private static bool Same(RaceRecord r, string? session, DateTime at) =>
        session != null && r.Session != null ? string.Equals(r.Session, session, StringComparison.OrdinalIgnoreCase) : r.At == at;

    private static bool Same(TrackReport x, RaceRecord r) => Same(r, x.Session, x.RaceAt);

    /// <summary>The race's change (Rename or Add; null: none), and whether it's marked correct.</summary>
    public static TrackReport? Change(RaceRecord r) => file.Reports.LastOrDefault(x => x.Kind != TrackReport.Correct && !x.Imported && Same(x, r));
    public static bool IsCorrect(RaceRecord r) => file.Reports.Any(x => x.Kind == TrackReport.Correct && !x.Imported && Same(x, r));

    private static bool Names(TrackReport x, Track t) => x.Game == t.Game
        && (x.TrackId != null ? x.TrackId == t.Id : x.Found is { } f && f.ToUniversalTime() == t.Found.ToUniversalTime());

    /// <summary>(since 4.25.1) The driver's newest word that a track is right here (marked correct, or a race renamed or
    /// added onto it); null: still to drive.</summary>
    public static TrackReport? Done(Track t) => file.Reports.LastOrDefault(x => !x.Imported && (x.Kind == TrackReport.Correct || x.Name.Length > 0) && Names(x, t));

    /// <summary>The track's races that can be marked correct, newest first.</summary>
    public static IEnumerable<RaceRecord> RacesOn(Track t) => Races().Where(r => r.Track == t.Id);

    /// <summary>A track marked correct by its newest race (false: none raced on it since <see cref="Since"/>).</summary>
    public static bool Confirm(Track t)
    {
        if (RacesOn(t).FirstOrDefault() is not { } r) return false;
        MarkCorrect(r);
        return true;
    }

    /// <summary>A track's marks taken back (its renames stay); false: none to take back.</summary>
    public static bool Undo(Track t)
    {
        if (file.Reports.RemoveAll(x => !x.Imported && x.Kind == TrackReport.Correct && Names(x, t)) == 0) return false;
        Logging.Log.Here.Info($"Analysis: {t.Name} back to drive");
        Save();
        return true;
    }

    /// <summary>The changes not exported yet.</summary>
    public static int Unsent => file.Reports.Count(x => !x.Imported && x.By == null);

    /// <summary>A race marked correct (any FH4 or FH5 race since <see cref="Since"/>, any time).</summary>
    public static void MarkCorrect(RaceRecord r)
    {
        if (settings == null || !CanCorrect(r) || settings.TrackById(r.Track) is not { } t) return;
        // (a rename of it stays: what it's on now is right)
        file.Reports.RemoveAll(x => !x.Imported && x.Kind == TrackReport.Correct && Same(x, r));
        var info = file.Last is { } last && Same(r, last.Session, last.At) ? last : FromLog(r, t);
        file.Reports.Add(Report(TrackReport.Correct, info, t, t.Name));
        Logging.Log.Here.Info($"Analysis: {r.Session ?? r.At.ToString("s")} marked correct ({t.Name})");
        Save();
    }

    /// <summary>The last race named <paramref name="name"/>: a track of its game the app has (the race moved onto it),
    /// or a new one (the driver's, at its start). Null: done; else why not.</summary>
    public static string? Rename(string name, string? type)
    {
        name = name.Trim();
        if (settings == null || store == null) return T("Analysis isn't running");
        if (CantRename() is { } why) return why;
        if (name.Length == 0) return T("Type the track's name");
        var last = file.Last!;
        var race = LastRecord()!;
        var current = settings.TrackById(race.Track);
        var target = settings.Tracks.FirstOrDefault(t => t.Game == last.Game && t.Key == null && t.Map == (current?.Map ?? last.Map)
            && string.Equals(t.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));
        // (what the app called it, before any change: an earlier rename's own name)
        var first = file.Reports.FirstOrDefault(x => !x.Imported && x.Kind != TrackReport.Correct && Same(x, race));
        string? was = first != null ? first.Was : current is { Added: false } ? current.Name : null;
        DateTime? wasFound = first != null ? first.WasFound : current is { Added: false } ? (DateTime?)current.Found : null;
        file.Reports.RemoveAll(x => !x.Imported && Same(x, race));
        Track on;
        if (target != null)
        {
            on = target;
            if (target != current) Move(race, current, target);
            if (target.Added && type != null) target.Type = type;
        }
        else if (current is { Added: true } mine)
        {
            on = mine;
            mine.Name = name;
            if (type != null) mine.Type = type;
        }
        else
        {
            on = new Track
            {
                Game = last.Game, Map = current?.Map ?? last.Map, Name = name, Type = type, X = last.X, Y = last.Y, Z = last.Z,
                Entry = last.Entry, Length = Math.Max(1, last.Length), Laps = Math.Max(1, last.Laps), Racers = last.Racers, Added = true,
            };
            settings.Tracks.Add(on);
            TrackRoutes.SetLocal(on.Id, last.Points);
            Move(race, current, on);
        }
        if (current != null && current != on) Unlearn(current, last.X, last.Z, last.Laps);
        settings.Save();
        // (back to the name the app gave it: no change)
        if (was != null && string.Equals(was, on.Name, StringComparison.OrdinalIgnoreCase) && !on.Added)
            Logging.Log.Here.Info($"Analysis: {race.Session} back on {on.Name}");
        else
        {
            var report = Report(on.Added && was == null ? TrackReport.Add : TrackReport.Rename, last, on, on.Name);
            report.Was = was;
            report.WasFound = wasFound;
            file.Reports.Add(report);
            Logging.Log.Here.Info($"Analysis: {race.Session} renamed {was ?? "(no track)"} → {on.Name}");
        }
        // (its earlier races there, kept before it had a name)
        foreach (var x in file.Reports.Where(x => !x.Imported && x.Kind == TrackReport.Add && x.Name.Length == 0 && x.TrackId == on.Id))
        {
            x.Name = on.Name;
            x.Type = on.Type;
        }
        Save();
        return null;
    }

    /// <summary>The race's laps and record onto <paramref name="to"/>; a track of the driver's left with none taken off.</summary>
    private static void Move(RaceRecord race, Track? from, Track to)
    {
        store!.MoveRace(race, to.Id);
        if (from is not { Added: true } || store.All.Any(l => l.Track == from.Id) || store.Races.Concat(store.Unfinished).Any(r => r.Track == from.Id)) return;
        settings!.Tracks.Remove(from);
        TrackRoutes.RemoveLocal(from.Id);
        Logging.Log.Here.Info($"Analysis: the track added for {race.Session} taken off (none of its races left)");
    }

    private static void Put(TrackReport r)
    {
        file.Reports.RemoveAll(x => !x.Imported && x.Kind != TrackReport.Correct && x.Session == r.Session && x.RaceAt == r.RaceAt);
        file.Reports.Add(r);
    }

    private static TrackReport Report(string kind, RaceInfo info, Track t, string? name) => new()
    {
        Kind = kind, Game = info.Game, Map = t.Map ?? info.Map, Name = name ?? "", Type = t.Type, Found = t.Found, TrackId = t.Id,
        Was = kind == TrackReport.Correct ? t.Name : null, WasFound = kind == TrackReport.Correct ? t.Found : null,
        RaceAt = info.At, Session = info.Session, X = info.X, Y = info.Y, Z = info.Z, Entry = info.Entry, Length = info.Length,
        Laps = info.Laps, Racers = info.Racers, Time = info.Time, Points = info.Points.Length > 0 ? info.Points : null, Version = AppVersion,
    };

    /// <summary>An older race's start and road, from its session log (where it started on the map: its first frame racing).</summary>
    private static RaceInfo FromLog(RaceRecord r, Track t)
    {
        var info = new RaceInfo { At = r.At, Session = r.Session, Game = r.Game, Map = t.Map, Track = t.Id, Laps = r.Laps, Racers = r.Racers, Time = r.Time, Finished = store!.Races.Contains(r) };
        info.Length = store.All.FirstOrDefault(l => l.Session != null && l.Session == r.Session && l.Lap == 1)?.Length ?? 0;
        if (r.Session == null) return info;
        string path = Path.Combine(SessionLog.Folder, r.Session);
        if (File.Exists(path) && TrackRoutes.Read(path) is { Points.Count: > 0 } road)
        {
            (info.X, info.Z) = road.Points[0];
            info.Points = Flatten(road.Points);
        }
        return info;
    }

    public static int[] Flatten(IEnumerable<(float X, float Z)> points) =>
        points.SelectMany(p => new[] { (int)MathF.Round(p.X), (int)MathF.Round(p.Z) }).ToArray();

    private static readonly string AppVersion = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "";

    // ---------------------------------------------------------------- export and import

    private sealed class ExportFile
    {
        public string Format { get; set; } = ExportFormat;
        public int Version { get; set; } = 1;
        public string? App { get; set; }
        public string? By { get; set; }
        public DateTime Exported { get; set; }
        public List<TrackReport> Reports { get; set; } = new();
    }

    /// <summary>The changes made here (not imported ones) to <paramref name="path"/>, as <paramref name="by"/>'s; how many.</summary>
    public static int Export(string path, string by)
    {
        var mine = file.Reports.Where(x => !x.Imported).ToList();
        var export = new ExportFile { App = AppVersion, By = by, Exported = DateTime.Now, Reports = mine.Select(x => Copy(x, by)).ToList() };
        File.WriteAllText(path, JsonSerializer.Serialize(export, JsonStore.Options));
        foreach (var x in mine) x.By = by;
        Logging.Log.Here.Info($"Analysis: {mine.Count} track changes exported to {path}");
        Save();
        return mine.Count;
    }

    private static TrackReport Copy(TrackReport x, string by)
    {
        var c = JsonSerializer.Deserialize<TrackReport>(JsonSerializer.Serialize(x))!;
        c.By = by;
        c.TrackId = null;
        c.Session = c.Session == null ? null : Path.GetFileName(c.Session);
        return c;
    }

    /// <summary>Another driver's export read (each change once): their new tracks added here too. How many were new;
    /// null: not an export.</summary>
    public static int? Import(string path)
    {
        ExportFile? read;
        try { read = JsonSerializer.Deserialize<ExportFile>(File.ReadAllText(path), JsonStore.Options); }
        catch (Exception ex) { Logging.Log.Here.Warn($"Analysis: reading {Path.GetFileName(path)}", ex); return null; }
        if (read is not { Format: ExportFormat } || settings == null) return null;
        int added = 0;
        foreach (var x in read.Reports.Where(x => Editable(x.Game) && file.Reports.All(m => m.Id != x.Id)))
        {
            x.Imported = true;
            x.By ??= read.By;
            if (x.Kind != TrackReport.Correct && x.Name.Length > 0 && x.Found is { } found && !settings.Tracks.Any(t => t.Game == x.Game
                && (t.Found.ToUniversalTime() == found.ToUniversalTime() || (t.Map == x.Map && string.Equals(t.Name, x.Name, StringComparison.OrdinalIgnoreCase)))))
            {
                // (a track the app hasn't got: theirs, here too)
                var t = new Track
                {
                    Game = x.Game, Map = x.Map, Name = x.Name, Type = x.Type, X = x.X, Y = x.Y, Z = x.Z, Entry = x.Entry,
                    Length = Math.Max(1, x.Length), Laps = Math.Max(1, x.Laps), Racers = x.Racers, Found = found, Added = true,
                };
                settings.Tracks.Add(t);
                x.TrackId = t.Id;
                if (x.Points is { Length: >= 8 } p) TrackRoutes.SetLocal(t.Id, p);
            }
            file.Reports.Add(x);
            added++;
        }
        if (added > 0) settings.Save();
        Logging.Log.Here.Info($"Analysis: {added} track changes imported from {Path.GetFileName(path)} ({read.By})");
        Save();
        return added;
    }
}
