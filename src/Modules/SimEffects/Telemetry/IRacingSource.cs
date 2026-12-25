using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Text.RegularExpressions;

namespace DaisysApp.Applets.SimEffects.Telemetry;

/// <summary>
/// iRacing's telemetry, from the memory it shares while it runs (irsdk: "Local\IRSDKMemMapFileName"): a header, the
/// list of variables (name, type, offset) and up to four buffers of their values, the newest with the highest tick.
/// 60 a second. The redline and idle RPM are in the session's YAML; so (since 3.28.2) are the drivers and the
/// sessions, which with the CarIdx arrays make the field's order and gaps (<see cref="Standings"/>), 4 times a second.
/// Since 4.10.0 also the race data Analysis follows: the track (WeekendInfo), the session and its laps, the lap times,
/// the place and flags, and the car's line (iRacing sends no place in the world: it's worked out from the car's speed
/// and heading, starting again at 0, 0 at each crossing of the line, so every lap of a track lies over the others).
/// </summary>
internal sealed partial class IRacingSource : ITelemetrySource
{
    private const string MapName = @"Local\IRSDKMemMapFileName";
    private MemoryMappedFile? map;
    private MemoryMappedViewAccessor? view;
    private DateTime nextOpen;
    // where each variable is in a buffer, and how many values it has
    private readonly Dictionary<string, int> offsets = new(), counts = new(), types = new();
    // (4.33.0n) the variables the ButtonBox's iRacing widgets show (with every dc… and dp… adjustment), and from the
    // session the incident limit and the tank's size
    private static readonly string[] Wanted =
    {
        "FuelLevel", "FuelLevelPct", "FuelUsePerHour", "PitSvFuel", "PitSvFlags", "PitSvLFP", "PitSvRFP", "PitSvLRP", "PitSvRRP",
        "PitSvTireCompound", "PlayerTireCompound", "FastRepairAvailable", "FastRepairUsed", "PitRepairLeft", "PitOptRepairLeft",
        "PlayerCarMyIncidentCount", "PlayerCarTeamIncidentCount", "PlayerCarDriverIncidentCount", "PlayerCarClassPosition",
        "LapDeltaToBestLap", "LapDeltaToBestLap_OK", "LapDeltaToSessionBestLap", "LapDeltaToSessionBestLap_OK",
        "LapDeltaToOptimalLap", "LapDeltaToOptimalLap_OK", "SessionTimeRemain", "SessionTimeOfDay", "SessionLapsRemainEx",
        "SessionTime", "SessionFlags", "OnPitRoad", "PitstopActive", "PlayerCarPitSvStatus", "WaterTemp", "OilTemp",
        "TireSetsAvailable", "TireSetsUsed", "LapBestLap", "Lap",
        "LFtempCL", "LFtempCM", "LFtempCR", "RFtempCL", "RFtempCM", "RFtempCR", "LRtempCL", "LRtempCM", "LRtempCR", "RRtempCL", "RRtempCM", "RRtempCR",
        "LFtempL", "LFtempM", "LFtempR", "RFtempL", "RFtempM", "RFtempR", "LRtempL", "LRtempM", "LRtempR", "RRtempL", "RRtempM", "RRtempR",
        "LFwearL", "LFwearM", "LFwearR", "RFwearL", "RFwearM", "RFwearR", "LRwearL", "LRwearM", "LRwearR", "RRwearL", "RRwearM", "RRwearR",
        "LFcoldPressure", "RFcoldPressure", "LRcoldPressure", "RRcoldPressure",
    };
    private string[] vars = Array.Empty<string>();
    private float incidentLimit, fuelMax;
    private int lastTick = -1, sessionUpdate = -1, tickRate = 60;
    private float redline = 8000, idle = 800, first, shift, blink;
    private string carId = "", car = "", carClass = "";
    private string trackKey = "", trackName = "";
    private float trackLength, trackEast = float.NaN, trackNorth = float.NaN;
    private readonly Stint stint = new();
    // the car's line, from its speed and heading, and its place on the lap (to start it again at the line)
    private double lineX, lineZ;
    private float linePct = -1;

    /// <summary>A driver in the session's YAML: car number, name, and their class's estimated lap (seconds).</summary>
    private sealed record Driver(string Number, string Name, float EstLap);
    private Dictionary<int, Driver> drivers = new();
    private Dictionary<int, string> sessionTypes = new();
    private int playerIdx = -1;
    private Standings? field;
    private int fieldTick = int.MinValue, fieldSession = -1;
    // (the CarIdx arrays: 64 until iRacing made them 72)
    private const int Cars = 72;
    // each car's lap and place on it at the last field (to mend a lap count a moment late at the line)
    private readonly int[] lastLap = new int[Cars];
    private readonly float[] lastPct = new float[Cars];

    public string? Problem => null;

    public bool Read(TelemetryFrame f, int timeoutMs)
    {
        var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < until)
        {
            if (Open() && Latest(out int tick, out int buf))
            {
                if (tick != lastTick)
                {
                    float dt = lastTick >= 0 && tick > lastTick ? (tick - lastTick) / (float)tickRate : 0;
                    lastTick = tick;
                    Fill(f, buf, dt > 0.25f ? 0 : dt);
                    return true;
                }
            }
            Thread.Sleep(5);
        }
        return false;
    }

    private bool Open()
    {
        if (view != null)
        {
            // iRacing closed: connected (bit 0 of status) goes off
            if ((view.ReadInt32(4) & 1) != 0) return true;
            Close();
            nextOpen = DateTime.UtcNow.AddSeconds(2);
            return false;
        }
        if (DateTime.UtcNow < nextOpen) return false;
        nextOpen = DateTime.UtcNow.AddSeconds(2);
        try
        {
            map = MemoryMappedFile.OpenExisting(MapName, MemoryMappedFileRights.Read);
            view = map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
            if ((view.ReadInt32(4) & 1) == 0) { Close(); return false; }
            tickRate = Math.Max(1, view.ReadInt32(8));
            ReadVars();
            Logging.Log.Here.Info($"Telemetry: iRacing's telemetry found ({offsets.Count} variables)");
            return true;
        }
        catch (FileNotFoundException) { Close(); return false; }
        catch (Exception ex)
        {
            Logging.Log.Here.Debug(() => "Telemetry: iRacing's memory couldn't be read: " + ex.Message);
            Close();
            return false;
        }
    }

    private void ReadVars()
    {
        offsets.Clear();
        counts.Clear();
        int count = view!.ReadInt32(24), at = view.ReadInt32(28);
        var name = new byte[32];
        for (int i = 0; i < count; i++)
        {
            long h = at + i * 144L;
            view.ReadArray(h + 16, name, 0, 32);
            int len = Array.IndexOf(name, (byte)0);
            string key = Encoding.ASCII.GetString(name, 0, len < 0 ? 32 : len);
            offsets[key] = view.ReadInt32(h + 4);
            counts[key] = view.ReadInt32(h + 8);
            types[key] = view.ReadInt32(h);
        }
        vars = Wanted.Where(offsets.ContainsKey)
            .Concat(offsets.Keys.Where(k => (k.StartsWith("dc", StringComparison.Ordinal) || k.StartsWith("dp", StringComparison.Ordinal))
                && k.Length > 2 && char.IsUpper(k[2]) && counts.GetValueOrDefault(k) == 1))
            .Distinct().ToArray();
    }

    /// <summary>(4.33.0n) The wanted variables as numbers (irsdk types: 1 bool, 2 int, 3 bit field, 4 float, 5 double).</summary>
    private Dictionary<string, float> Vars(MemoryMappedViewAccessor v, int buf)
    {
        var d = new Dictionary<string, float>(vars.Length + 2);
        foreach (var k in vars)
        {
            int o = buf + offsets[k];
            d[k] = types.GetValueOrDefault(k) switch
            {
                0 or 1 => v.ReadByte(o),
                2 or 3 => v.ReadInt32(o),
                5 => (float)v.ReadDouble(o),
                _ => v.ReadSingle(o),
            };
        }
        d["IncidentLimit"] = incidentLimit;
        d["DriverCarFuelMaxLtr"] = fuelMax;
        return d;
    }

    private bool Latest(out int tick, out int buf)
    {
        tick = -1;
        buf = 0;
        int n = Math.Clamp(view!.ReadInt32(32), 1, 4);
        for (int i = 0; i < n; i++)
        {
            int t = view.ReadInt32(48 + i * 16);
            if (t > tick) { tick = t; buf = view.ReadInt32(48 + i * 16 + 4); }
        }
        return tick >= 0;
    }

    private void Fill(TelemetryFrame f, int buf, float dt)
    {
        var v = view!;
        int update = v.ReadInt32(12);
        if (update != sessionUpdate)
        {
            sessionUpdate = update;
            ReadSession();
        }
        float Float(string name) => offsets.TryGetValue(name, out int o) ? v.ReadSingle(buf + o) : 0;
        int Int(string name) => offsets.TryGetValue(name, out int o) ? v.ReadInt32(buf + o) : 0;
        bool Bool(string name) => offsets.TryGetValue(name, out int o) && v.ReadByte(buf + o) != 0;

        const float G = 9.81f;
        f.Dt = dt;
        f.Live = Bool("IsOnTrack") && !Bool("IsReplayPlaying");
        f.SpeedMs = Float("Speed");
        f.Rpm = Float("RPM");
        f.MaxRpm = redline;
        f.IdleRpm = idle;
        f.Gear = f.GearNo = Int("Gear");
        f.CarId = carId;
        f.Car = car;
        f.FirstRpm = first;
        f.ShiftRpm = shift;
        f.BlinkRpm = blink;
        f.Throttle = Float("Throttle");
        f.Brake = Float("Brake");
        // iRacing's clutch is how engaged it is: 1 with the pedal up
        f.Clutch = offsets.ContainsKey("Clutch") ? 1 - Float("Clutch") : 0;
        f.Handbrake = Float("HandbrakeRaw");
        // the wheel's angle in radians, + to the left, of its lock (SteeringWheelAngleMax)
        float lockRad = Float("SteeringWheelAngleMax");
        f.Steer = lockRad > 0.1f ? Math.Clamp(0.5f - Float("SteeringWheelAngle") / (2 * lockRad), 0, 1) : 0.5f;
        f.AccelX = -Float("LatAccel") / G;
        f.AccelY = Float("VertAccel") / G;
        f.AccelZ = Float("LongAccel") / G;
        f.SuspVel[0] = Float("LFshockVel");
        f.SuspVel[1] = Float("RFshockVel");
        f.SuspVel[2] = Float("LRshockVel");
        f.SuspVel[3] = Float("RRshockVel");
        // irsdk_TrkSurf: 11-14 rumble strips, 15-27 grass, dirt, sand, gravel, grasscrete, astroturf
        int surface = Int("PlayerTrackSurfaceMaterial");
        f.Kerb = surface is >= 11 and <= 14 ? 1 : 0;
        f.OffRoad = surface is >= 15 and <= 27 ? 1 : 0;
        f.Slip = 0;
        f.Abs = Bool("BrakeABSactive") ? 1 : 0;
        f.SameOnEveryWheel();
        Race(f, Float, Int, Bool, dt);
        if ((long)lastTick - fieldTick >= tickRate / 4 || lastTick < fieldTick)
        {
            fieldTick = lastTick;
            field = Field(v, buf);
        }
        f.Field = field;
        f.Nearby = Near(v, buf, f.Live, dt);
        f.Vars = DaisysApp.Shared.Live.SimFeed.Wanted ? Vars(v, buf) : null;
    }

    /// <summary>
    /// (since 4.18.14, the Radar) The cars within <see cref="NearMetres"/> of yours along the track: each one's place on
    /// the lap (CarIdxLapDistPct) less yours, times the track's length, and to the side as <see cref="CarsAcross"/> works
    /// it out. Cars in their pit stall, not in the world, or on pit road while you aren't, are left out.
    /// </summary>
    private IReadOnlyList<NearCar>? Near(MemoryMappedViewAccessor v, int buf, bool live, float dt)
    {
        int Int(string name) => offsets.TryGetValue(name, out int o) ? v.ReadInt32(buf + o) : 0;
        int me = offsets.ContainsKey("PlayerCarIdx") ? Int("PlayerCarIdx") : playerIdx;
        int count = Math.Min(Cars, counts.GetValueOrDefault("CarIdxLapDistPct"));
        if (!live || trackLength < 100 || me < 0 || me >= count) { across.Reset(); return null; }
        int pctAt = offsets["CarIdxLapDistPct"];
        offsets.TryGetValue("CarIdxTrackSurface", out int surfaceAt);
        offsets.TryGetValue("CarIdxOnPitRoad", out int pitAt);
        offsets.TryGetValue("CarIdxSteer", out int steerAt);
        offsets.TryGetValue("CarIdxClass", out int classAt);
        bool Pits(int i) => pitAt > 0 && v.ReadByte(buf + pitAt + i) != 0;
        bool inPits = Pits(me);
        Array.Fill(carPct, -1);
        Array.Clear(carCounts);
        for (int i = 0; i < count; i++)
        {
            // (irsdk_TrkLoc: -1 not in the world, 0 off track, 1 in its pit stall, 2 nearing the pits, 3 on track)
            int surface = surfaceAt > 0 ? v.ReadInt32(buf + surfaceAt + i * 4) : 3;
            carPct[i] = v.ReadSingle(buf + pctAt + i * 4);
            carSteer[i] = steerAt > 0 ? v.ReadSingle(buf + steerAt + i * 4) : float.NaN;
            carClassId[i] = classAt > 0 ? v.ReadInt32(buf + classAt + i * 4) : 0;
            carOnTrack[i] = surface == 3;
            carCounts[i] = carPct[i] >= 0 && surface is not (-1 or 1) && (inPits || !Pits(i));
        }
        if (carPct[me] < 0) { across.Reset(); return null; }
        across.Step(me, trackLength, dt, carPct, carSteer, carClassId, carOnTrack, carCounts, Int("CarLeftRight"));
        var cars = new List<NearCar>();
        for (int i = 0; i < count; i++)
        {
            if (i != me && carCounts[i] && Math.Abs(across.Ahead(i)) <= NearMetres)
                cars.Add(new NearCar(i, across.Ahead(i), across.Right(i), across.Beside(i)));
        }
        return cars;
    }

    /// <summary>How far along the track a car counts as near (the Radar's widest range).</summary>
    public const float NearMetres = 60;
    private readonly CarsAcross across = new(Cars);
    private readonly float[] carPct = new float[Cars], carSteer = new float[Cars];
    private readonly int[] carClassId = new int[Cars];
    private readonly bool[] carOnTrack = new bool[Cars], carCounts = new bool[Cars];

    /// <summary>The race data (since 4.10.0, for Analysis): the track, the session, the laps, the place, the line.</summary>
    private void Race(TelemetryFrame f, Func<string, float> Float, Func<string, int> Int, Func<string, bool> Bool, float dt)
    {
        bool replay = Bool("IsReplayPlaying");
        f.HasRace = trackKey.Length > 0 && offsets.ContainsKey("LapCompleted") && !replay;
        f.Sessions = true;
        f.TrackKey = trackKey;
        f.TrackName = trackName;
        f.TrackLength = trackLength;
        f.TrackEast = trackEast;
        f.TrackNorth = trackNorth;
        int session = Int("SessionNum"), state = Int("SessionState");
        string type = sessionTypes.TryGetValue(session, out var t) ? t : "";
        f.Session = type.Contains("Race", StringComparison.OrdinalIgnoreCase) ? SessionKind.Race
            : type.Contains("Qualif", StringComparison.OrdinalIgnoreCase) ? SessionKind.Qualifying
            : type.Length > 0 ? SessionKind.Practice : SessionKind.None;
        f.LapNumber = Math.Max(0, Int("LapCompleted"));
        f.CurrentLap = Math.Max(0, Float("LapCurrentLapTime"));
        f.LastLap = Math.Max(0, Float("LapLastLapTime"));
        f.BestLap = Math.Max(0, Float("LapBestLapTime"));
        f.RacePosition = Math.Max(0, Int("PlayerCarPosition"));
        int laps = Int("SessionLapsTotal");
        f.SessionLaps = laps is > 0 and < 10_000 ? laps : 0;
        f.FieldSize = drivers.Count;
        // (SessionState 5: the chequered flag; SessionFlags' first bit, irsdk_checkered)
        f.Checkered = state == 5 || (Int("SessionFlags") & 1) != 0;
        f.LapInvalid = false;
        f.CarClassName = carClass;
        f.CarOrdinal = CarNames.Number(carId);
        f.CarClass = CarNames.Number(carClass);
        f.CarPi = f.Drivetrain = f.Cylinders = 0;
        f.Fuel = Math.Clamp(Float("FuelLevelPct"), 0, 1);
        f.Power = f.Torque = f.Boost = 0;
        Array.Clear(f.TireTemp);
        // the line: the speed in the car's frame (X forward, Y left) turned by its heading (north up where it gives it)
        float pct = offsets.ContainsKey("LapDistPct") ? Float("LapDistPct") : -1;
        if (!f.Live || (linePct > 0.9f && pct is >= 0 and < 0.1f)) lineX = lineZ = 0;
        else if (dt > 0)
        {
            float yaw = offsets.ContainsKey("YawNorth") ? Float("YawNorth") : Float("Yaw"), vx = Float("VelocityX"), vy = Float("VelocityY");
            lineX += (vx * MathF.Cos(yaw) - vy * MathF.Sin(yaw)) * dt;
            lineZ += (vx * MathF.Sin(yaw) + vy * MathF.Cos(yaw)) * dt;
        }
        if (pct >= 0) linePct = pct;
        f.PosX = (float)lineX;
        f.PosY = 0;
        f.PosZ = (float)lineZ;
        stint.Step(f, $"{Int("SessionUniqueID")}|{session}|{trackKey}|{carId}", f.Live);
    }

    /// <summary>The field now. In a race once it's started (SessionState 4 racing, 5 checkered, 6 cool down): ordered by
    /// laps done + the place on the lap, each gap the laps between the two cars at the class's estimated lap plus the
    /// difference of CarIdxEstTime (iRacing's estimate of how long a car takes from the line to where it is). Before
    /// the start and outside a race: CarIdxPosition's order, the gaps between best laps.</summary>
    private Standings? Field(MemoryMappedViewAccessor v, int buf)
    {
        if (drivers.Count == 0 || !offsets.ContainsKey("CarIdxPosition")) return null;
        int Int(string name) => offsets.TryGetValue(name, out int o) ? v.ReadInt32(buf + o) : 0;
        int Ints(string name, int i) => offsets.TryGetValue(name, out int o) ? v.ReadInt32(buf + o + i * 4) : 0;
        float Floats(string name, int i) => offsets.TryGetValue(name, out int o) ? v.ReadSingle(buf + o + i * 4) : 0;
        bool Bools(string name, int i) => offsets.TryGetValue(name, out int o) && v.ReadByte(buf + o + i) != 0;

        int session = Int("SessionNum"), state = Int("SessionState");
        bool race = state >= 4 && sessionTypes.TryGetValue(session, out var type) && type.Contains("Race", StringComparison.OrdinalIgnoreCase);
        if (session != fieldSession)
        {
            fieldSession = session;
            Array.Fill(lastLap, int.MinValue);
        }
        int me = offsets.ContainsKey("PlayerCarIdx") ? Int("PlayerCarIdx") : playerIdx;
        var cars = new List<(int Idx, Driver D, int Pos, int Lap, float Pct, float Est, float Best, bool Pits, float Last)>();
        foreach (var (idx, d) in drivers)
        {
            if (idx is < 0 or >= Cars) continue;
            int pos = Ints("CarIdxPosition", idx), lap = Ints("CarIdxLapCompleted", idx);
            float pct = Floats("CarIdxLapDistPct", idx);
            // (not in the world, and no place: not racing, or gone)
            if (pos <= 0 && pct < 0) continue;
            if (pct >= 0)
            {
                // the line crossed but the lap count not moved on yet (or moved on before the place on the lap wrapped)
                int seen = lap;
                if (lastLap[idx] != int.MinValue)
                {
                    if (pct < 0.05f && lastPct[idx] > 0.95f && lap == lastLap[idx]) lap++;
                    else if (pct > 0.95f && lastPct[idx] < 0.05f && lap > lastLap[idx]) lap--;
                }
                lastLap[idx] = seen;
                lastPct[idx] = pct;
            }
            cars.Add((idx, d, pos, lap, pct, Floats("CarIdxEstTime", idx), Floats("CarIdxBestLapTime", idx), Bools("CarIdxOnPitRoad", idx), Floats("CarIdxLastLapTime", idx)));
        }
        if (cars.Count == 0) return null;
        // (a car with no place, or not on track, after the rest)
        if (race) cars = cars.OrderByDescending(c => c.Pct >= 0 ? c.Lap + c.Pct : float.MinValue).ThenBy(c => c.Pos > 0 ? c.Pos : int.MaxValue).ToList();
        else cars = cars.OrderBy(c => c.Pos > 0 ? c.Pos : int.MaxValue).ThenBy(c => c.Idx).ToList();
        float myLap = drivers.TryGetValue(me, out var mine) ? mine.EstLap : 0;
        var racers = new List<Racer>(cars.Count);
        for (int i = 0; i < cars.Count; i++)
        {
            var c = cars[i];
            float gap = float.NaN;
            int down = 0;
            if (i > 0)
            {
                var a = cars[i - 1];
                if (race && a.Pct >= 0 && c.Pct >= 0)
                {
                    float lapTime = c.D.EstLap > 0 ? c.D.EstLap : myLap;
                    float behind = (a.Lap + a.Pct) - (c.Lap + c.Pct);
                    down = (int)Math.Floor(behind);
                    if (a.Est > 0 || c.Est > 0) gap = Math.Max(0, (a.Lap - c.Lap) * lapTime + (a.Est - c.Est));
                    else if (lapTime > 0) gap = behind * lapTime;
                }
                else if (!race && a.Best > 0 && c.Best > 0) gap = Math.Max(0, c.Best - a.Best);
            }
            racers.Add(new Racer(i + 1, c.D.Number, c.D.Name, gap, down, c.Idx == me, c.Pits)
                { Distance = c.Pct >= 0 ? c.Lap + c.Pct : -1, Est = c.Est, EstLap = c.D.EstLap > 0 ? c.D.EstLap : myLap, Best = Math.Max(0, c.Best), Last = Math.Max(0, c.Last) });
        }
        return new Standings(racers, race);
    }

    private void ReadSession()
    {
        try
        {
            var v = view!;
            int len = v.ReadInt32(16), at = v.ReadInt32(20);
            if (len <= 0) return;
            var bytes = new byte[len];
            v.ReadArray(at, bytes, 0, len);
            string yaml = Encoding.Latin1.GetString(bytes);
            if (Redline().Match(yaml) is { Success: true } r && float.TryParse(r.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out float red) && red > 1000) redline = red;
            if (Idle().Match(yaml) is { Success: true } i && float.TryParse(i.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out float id) && id > 100) idle = id;
            first = Number(yaml, "DriverCarSLFirstRPM");
            shift = Number(yaml, "DriverCarSLShiftRPM");
            blink = Number(yaml, "DriverCarSLBlinkRPM");
            // (4.33.0n) the incident limit ("unlimited": none) and the tank's size, litres
            incidentLimit = Regex.Match(yaml, @"IncidentLimit:\s*(\d+)") is { Success: true } il && float.TryParse(il.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out float lim) ? lim : 0;
            fuelMax = Regex.Match(yaml, @"DriverCarFuelMaxLtr:\s*([0-9.]+)") is { Success: true } fm && float.TryParse(fm.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out float fl) ? fl : 0;
            if (Regex.Match(yaml, @"DriverCarMaxFuelPct:\s*([0-9.]+)") is { Success: true } mp && float.TryParse(mp.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out float pctMax) && pctMax is > 0 and < 1) fuelMax *= pctMax;
            ReadField(yaml);
            ReadTrack(yaml);
            // the player's car: its entry in Drivers, by DriverCarIdx
            if (Regex.Match(yaml, @"DriverCarIdx:\s*(\d+)") is { Success: true } idx
                && Regex.Match(yaml, @"- CarIdx:\s*" + idx.Groups[1].Value + @"\s*$", RegexOptions.Multiline) is { Success: true } entry)
            {
                // that driver's lines, up to the next one's
                int end = yaml.IndexOf("- CarIdx:", entry.Index + entry.Length, StringComparison.Ordinal);
                string block = yaml[entry.Index..(end < 0 ? yaml.Length : end)];
                string path = Regex.Match(block, @"CarPath:\s*(\S+)").Groups[1].Value;
                string name = Regex.Match(block, @"CarScreenName:\s*(.+)").Groups[1].Value.Trim();
                carClass = Regex.Match(block, @"CarClassShortName:[ \t]*(.*)").Groups[1].Value.Trim().Trim('"');
                if (path.Length > 0)
                {
                    carId = "iRacing:" + path;
                    car = name.Length > 0 ? name : path;
                }
            }
        }
        catch (Exception ex) { Logging.Log.Here.Debug(() => "Telemetry: iRacing's session info: " + ex.Message); }
    }

    /// <summary>The track (WeekendInfo): its id and layout, name, length ("5.79 km") and where it is on Earth (as metres
    /// east and north, for the Map).</summary>
    private void ReadTrack(string yaml)
    {
        string Text(string k) => Regex.Match(yaml, @"^\s*" + k + @":[ \t]*(.*)$", RegexOptions.Multiline) is { Success: true } m ? m.Groups[1].Value.Trim().Trim('"') : "";
        static float Lead(string s) => Regex.Match(s, @"-?[0-9.]+") is { Success: true } m
            && float.TryParse(m.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : float.NaN;
        string id = Text("TrackName"), config = Text("TrackConfigName"), name = Text("TrackDisplayName");
        if (id.Length == 0) return;
        trackKey = config.Length > 0 ? $"{id}|{config}" : id;
        trackName = (name.Length > 0 ? name : id) + (config.Length > 0 ? $" ({config})" : "");
        string length = Text("TrackLength");
        float km = Lead(length);
        trackLength = float.IsNaN(km) ? 0 : length.Contains("mi") ? km * 1609.34f : km * 1000;
        float lat = Lead(Text("TrackLatitude")), lon = Lead(Text("TrackLongitude"));
        trackNorth = lat * 110_574f;
        trackEast = lon * 111_320f * MathF.Cos(lat * MathF.PI / 180);
    }

    /// <summary>The sessions' types ("Practice", "Race"…) and the drivers (but the pace car and spectators), for the
    /// field.</summary>
    private void ReadField(string yaml)
    {
        var types = new Dictionary<int, string>();
        foreach (var (key, block) in Entries(yaml, "SessionNum"))
            types[key] = Regex.Match(block, @"SessionType:\s*(.+)").Groups[1].Value.Trim();
        var list = new Dictionary<int, Driver>();
        foreach (var (key, block) in Entries(yaml, "CarIdx"))
        {
            string Text(string k) => Regex.Match(block, k + @":[ \t]*(.*)") is { Success: true } m ? m.Groups[1].Value.Trim().Trim('"') : "";
            if (Text("CarIsPaceCar") == "1" || Text("IsSpectator") == "1") continue;
            float.TryParse(Text("CarClassEstLapTime"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float est);
            string name = Text("UserName");
            list[key] = new Driver(Text("CarNumber"), name.Length > 0 ? name : Text("TeamName"), est);
        }
        if (Regex.Match(yaml, @"DriverCarIdx:\s*(\d+)") is { Success: true } me) playerIdx = int.Parse(me.Groups[1].Value);
        sessionTypes = types;
        drivers = list;
        fieldTick = int.MinValue;
    }

    /// <summary>A YAML list's entries starting "- key: n": n and the entry's lines, up to the next one's.</summary>
    private static IEnumerable<(int Key, string Block)> Entries(string yaml, string key)
    {
        var starts = Regex.Matches(yaml, @"^[ \t]*- " + key + @":[ \t]*(\d+)[ \t]*$", RegexOptions.Multiline);
        for (int i = 0; i < starts.Count; i++)
        {
            int end = i + 1 < starts.Count ? starts[i + 1].Index : yaml.Length;
            yield return (int.Parse(starts[i].Groups[1].Value), yaml[starts[i].Index..end]);
        }
    }

    private static float Number(string yaml, string key) =>
        Regex.Match(yaml, key + @":\s*([0-9.]+)") is { Success: true } m
        && float.TryParse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out float v) && v > 100 ? v : 0;

    [GeneratedRegex(@"DriverCarRedLine:\s*([0-9.]+)")]
    private static partial Regex Redline();

    [GeneratedRegex(@"DriverCarIdleRPM:\s*([0-9.]+)")]
    private static partial Regex Idle();

    private void Close()
    {
        view?.Dispose();
        map?.Dispose();
        view = null;
        map = null;
        lastTick = -1;
        sessionUpdate = -1;
        trackKey = trackName = "";
        field = null;
        drivers = new();
        fieldTick = int.MinValue;
        fieldSession = -1;
    }

    public void Dispose() => Close();
}
