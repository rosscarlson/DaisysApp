using System.Text.Json;
using DaisysApp.Settings;

namespace DaisysApp.Applets.SimEffects.Analysis;

/// <summary>
/// (since 4.23.1b) The roads each of the app's tracks drives (<c>Routes.json</c>, embedded: from the developer's rig, a
/// point every 20 m cell of a race on it): Forza Horizon never says which event it is, so a race's track is guessed
/// from its start, and two events can start together and go different ways (The Goliath and Legend Island Trail). At
/// the finish, the road the race drove says which it was (<see cref="LapTracker"/>).
/// </summary>
internal static class TrackRoutes
{
    private sealed class RouteFile
    {
        public List<FileRoute> Routes { get; set; } = new();
    }

    private sealed class FileRoute
    {
        public string Game { get; set; } = "";
        public string Name { get; set; } = "";
        public DateTime Found { get; set; }
        public int[] Points { get; set; } = Array.Empty<int>();
    }

    /// <summary>One track's road: its points and the cells near them.</summary>
    public sealed class Route
    {
        public required (float X, float Z)[] Points { get; init; }
        public required HashSet<long> Near { get; init; }

        /// <summary>How much of <paramref name="path"/> is on this road (0 to 1), and (<paramref name="whole"/>: a race
        /// driven to its finish) how much of this road it drove: the less of the two.</summary>
        public float Score(Path path, bool whole)
        {
            if (path.Points.Count == 0 || Points.Length == 0) return 0;
            float on = path.Points.Count(p => Near.Contains(Cell(p.X, p.Z))) / (float)path.Points.Count;
            if (!whole) return on;
            float drove = Points.Count(p => path.Near.Contains(Cell(p.X, p.Z))) / (float)Points.Length;
            return Math.Min(on, drove);
        }
    }

    /// <summary>A race's road: a point each <see cref="Step"/> metres driven.</summary>
    public sealed class Path
    {
        public List<(float X, float Z)> Points { get; } = new();
        private HashSet<long>? near;
        public HashSet<long> Near => near ??= Cells(Points);

        public void Clear() { Points.Clear(); near = null; }

        public void Add(float x, float z)
        {
            if (Points.Count > 0 && MathF.Sqrt(Sq(x - Points[^1].X) + Sq(z - Points[^1].Z)) < Step) return;
            Points.Add((x, z));
            near = null;
        }

        private static float Sq(float v) => v * v;
    }

    /// <summary>Metres between a race's points.</summary>
    public const float Step = 25;

    /// <summary>A cell's size, metres: a point is on a road within 2 cells of it (40 to 57 m: a wide road, the line
    /// taken, another grid slot).</summary>
    private const int CellSize = 20, Reach = 2;

    private static readonly Lazy<List<FileRoute>> file = new(Read);

    /// <summary>(since 4.23.1d) The roads' file, as a short hash: the races kept are checked against them again when it
    /// changes (<see cref="AnalysisSettings.RoutesChecked"/>).</summary>
    public static string Stamp => stamp.Value;

    private static readonly Lazy<string> stamp = new(() =>
    {
        using var stream = typeof(TrackRoutes).Assembly.GetManifestResourceStream("DaisysApp.SimEffects.Routes.json");
        return stream == null ? "" : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream))[..12];
    });
    private static readonly Dictionary<FileRoute, Route> made = new();

    private static List<FileRoute> Read()
    {
        try
        {
            using var stream = typeof(TrackRoutes).Assembly.GetManifestResourceStream("DaisysApp.SimEffects.Routes.json");
            if (stream == null) return new();
            return (JsonSerializer.Deserialize<RouteFile>(stream, JsonStore.Options) ?? new()).Routes.Where(r => r.Points.Length >= 4).ToList();
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn("Analysis: the app's track routes", ex);
            return new();
        }
    }

    /// <summary>How much of a race must be on a track's road (and, finished, of the road driven) for it to be that
    /// track's, how little on the track it was taken for for that one to be wrong, and how near two roads' scores are
    /// for them to be one road (Shimanoyama Circuit and Sprint).</summary>
    public const float Match = 0.9f, Miss = 0.5f, Tie = 0.03f;

    /// <summary>The track whose road <paramref name="path"/> drove, when it isn't <paramref name="own"/> (null: it is,
    /// or the roads don't say): of <paramref name="others"/> (the app's tracks starting near), one with
    /// <see cref="Match"/> of its road driven while <paramref name="own"/>'s hardly is (<see cref="Miss"/>). Only when
    /// <paramref name="own"/>'s road is known, or (since 4.26.9a: FH5's Copper Canyon Cross Country taken for Lookout
    /// Circuit, 82 m nearer) the race was driven to its finish. Tracks on one road: the one starting nearest (laps say nothing: an event's change).
    /// <paramref name="whole"/>: driven to its finish (else only how much of it was on the road counts).</summary>
    public static (Track Track, float Score, float OwnScore)? Better(Track own, IEnumerable<Track> others, Path path, bool whole)
    {
        var route = Of(own);
        if (path.Points.Count < 10 || route == null && !whole) return null;
        float ownScore = route?.Score(path, whole) ?? 0;
        if (ownScore >= Miss) return null;
        var scored = others.Where(o => o != own).Select(o => (Track: o, Route: Of(o))).Where(x => x.Route != null)
            .Select(x => (x.Track, Score: x.Route!.Score(path, whole))).OrderByDescending(x => x.Score).ToList();
        if (scored.Count == 0 || scored[0].Score < Match) return null;
        var (sx, sz) = path.Points[0];
        var pick = scored.Where(x => x.Score >= scored[0].Score - Tie).Select(x => x.Track)
            .OrderBy(o => (o.X - sx) * (o.X - sx) + (o.Z - sz) * (o.Z - sz)).First();
        return (pick, scored[0].Score, ownScore);
    }

    /// <summary>(since 4.28.4) The track of <paramref name="tracks"/> whose road a whole lap (<paramref name="path"/>)
    /// drove, <see cref="Match"/> of it or more (null: none). Tracks on one road: the one starting nearest
    /// <paramref name="x"/>, <paramref name="z"/>.</summary>
    public static (Track Track, float Score)? Best(IEnumerable<Track> tracks, Path path, float x, float z)
    {
        if (path.Points.Count < 10) return null;
        var scored = tracks.Select(t => (Track: t, Route: Of(t))).Where(r => r.Route != null)
            .Select(r => (r.Track, Score: r.Route!.Score(path, true))).OrderByDescending(r => r.Score).ToList();
        if (scored.Count == 0 || scored[0].Score < Match) return null;
        var pick = scored.Where(r => r.Score >= scored[0].Score - Tie).Select(r => r.Track)
            .OrderBy(t => (t.X - x) * (t.X - x) + (t.Z - z) * (t.Z - z)).First();
        return (pick, scored[0].Score);
    }

    /// <summary>A race log's road (its rows with a lap time: the race), null if it can't be read.</summary>
    public static Path? Read(string file)
    {
        try
        {
            var path = new Path();
            int xAt = -1, zAt = -1, lapTimeAt = -1;
            foreach (var line in System.IO.File.ReadLines(file))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                var cells = line.Split(',');
                if (xAt < 0)
                {
                    xAt = Array.IndexOf(cells, "x"); zAt = Array.IndexOf(cells, "z"); lapTimeAt = Array.IndexOf(cells, "laptime");
                    if (xAt < 0 || zAt < 0 || lapTimeAt < 0) return null;
                    continue;
                }
                if (cells.Length <= Math.Max(xAt, Math.Max(zAt, lapTimeAt)) || cells[lapTimeAt].Length == 0) continue;
                if (float.TryParse(cells[xAt], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x)
                    && float.TryParse(cells[zAt], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float z))
                    path.Add(x, z);
            }
            return path;
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"Analysis: reading {System.IO.Path.GetFileName(file)}'s road", ex);
            return null;
        }
    }

    /// <summary>(since 4.24.0) The roads of the driver's own tracks (the Track Manager's), by the track's id.</summary>
    private static readonly Dictionary<string, Route> local = new();

    /// <summary>(since 4.24.0) A driver's track's road: X, Z pairs.</summary>
    public static void SetLocal(string track, int[] xz)
    {
        if (xz.Length < 8) return;
        var points = Enumerable.Range(0, xz.Length / 2).Select(i => ((float)xz[2 * i], (float)xz[2 * i + 1])).ToArray();
        lock (made) local[track] = new Route { Points = points, Near = Cells(points) };
    }

    public static void RemoveLocal(string track) { lock (made) local.Remove(track); }

    /// <summary>A track's road (null: not known), found by when it was found, else its name; (since 4.24.0) a
    /// driver's track's own.</summary>
    public static Route? Of(Track t)
    {
        lock (made) if (local.TryGetValue(t.Id, out var mine)) return mine;
        var e = file.Value.FirstOrDefault(r => r.Game == t.Game && r.Found != default && r.Found.ToUniversalTime() == t.Found.ToUniversalTime())
            ?? file.Value.FirstOrDefault(r => r.Game == t.Game && string.Equals(r.Name.Trim(), t.Name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (e == null) return null;
        lock (made)
        {
            if (made.TryGetValue(e, out var route)) return route;
            var points = Enumerable.Range(0, e.Points.Length / 2).Select(i => ((float)e.Points[2 * i], (float)e.Points[2 * i + 1])).ToArray();
            return made[e] = new Route { Points = points, Near = Cells(points) };
        }
    }

    private static long Cell(float x, float z) => Key((int)MathF.Floor(x / CellSize), (int)MathF.Floor(z / CellSize));

    private static long Key(int cx, int cz) => ((long)cx << 32) | (uint)cz;

    private static HashSet<long> Cells(IEnumerable<(float X, float Z)> points)
    {
        var cells = new HashSet<long>();
        foreach (var (x, z) in points)
        {
            int cx = (int)MathF.Floor(x / CellSize), cz = (int)MathF.Floor(z / CellSize);
            for (int i = -Reach; i <= Reach; i++)
                for (int j = -Reach; j <= Reach; j++) cells.Add(Key(cx + i, cz + j));
        }
        return cells;
    }
}
