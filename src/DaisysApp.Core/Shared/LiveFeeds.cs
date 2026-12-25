namespace DaisysApp.Shared.Live;

/// <summary>(since 4.33.0a, Core 0.73) One second of the PC's figures, as Hardware → Performance measured them: loads in
/// %, clocks (CPU GHz, GPU MHz), temperatures °C, power W, memory GB, disk MB/s, network Mbit/s; NaN where it can't tell.</summary>
public sealed record HardwareReading(DateTime Time,
    double Cpu, double CpuClock, double CpuTemp, double CpuPower,
    double Gpu, double GpuClock, double GpuTemp, double GpuPower,
    double Ram, double RamUsedGb, double RamTotalGb, double Vram, double VramUsedGb, double VramTotalGb,
    double DiskRead, double DiskWrite, double DiskActive, string BusiestDisk,
    double NetDown, double NetUp, double[] Cores);

/// <summary>
/// (Core 0.73) Hardware → Performance's samples for other modules (the ButtonBox's widgets): it already measures the PC
/// once a second, so a module that shows those figures takes them from here instead of measuring them again. The last
/// <see cref="Keep"/> seconds are kept. Published on the UI thread; read from any.
/// </summary>
public static class HardwareFeed
{
    public const int Keep = 300;
    private static readonly object gate = new();
    private static readonly Queue<HardwareReading> recent = new();
    private static HardwareReading[]? copy;

    /// <summary>A new second (on the publisher's thread).</summary>
    public static event Action<HardwareReading>? Sampled;

    /// <summary>The newest second, or null (Hardware isn't loaded, or hasn't measured yet).</summary>
    public static HardwareReading? Latest { get; private set; }

    /// <summary>Hardware → Performance: a second measured.</summary>
    public static void Publish(HardwareReading r)
    {
        lock (gate)
        {
            recent.Enqueue(r);
            while (recent.Count > Keep) recent.Dequeue();
            copy = null;
            Latest = r;
        }
        Sampled?.Invoke(r);
    }

    /// <summary>The seconds kept, oldest first (the same array until the next second: don't change it).</summary>
    public static HardwareReading[] History()
    {
        lock (gate) return copy ??= recent.ToArray();
    }
}

/// <summary>(Core 0.73) A car of <see cref="SimReading.Field"/> or <see cref="SimReading.Relative"/>: its place, number
/// and driver; <see cref="Gap"/> seconds (Field: behind the car ahead of it, NaN for the leader or not known; Relative:
/// + ahead of you on track, − behind); <see cref="Laps"/> its laps down in the field, or in Relative +1 a lap or more
/// ahead of you in the race, −1 a lap or more behind.</summary>
public sealed record SimCar(int Place, string Number, string Name, float Gap, int Laps, bool Me, bool InPits, string CarClass = "")
{
    /// <summary>(Core 0.77) Its best and last laps, seconds (0: none yet; iRacing's).</summary>
    public float BestLap { get; init; }
    public float LastLap { get; init; }
}

/// <summary>(Core 0.73) The game's telemetry as SimEffects reads it, for other modules: speed m/s, revs, the gear
/// (-1 reverse, 0 neutral), pedals 0..1, steering 0 left … 1 right, accelerations in g (X right, Z forward), power W,
/// torque N·m, boost psi, fuel 0..1, tyres °C (FL, FR, RL, RR; NaN: not given), lap times in seconds (0: none yet).</summary>
public sealed class SimReading
{
    public DateTime Time;
    public string Game = "";
    /// <summary>Driving (not in a menu, paused or a replay).</summary>
    public bool Live;
    public float Speed, Rpm, IdleRpm, MaxRpm, FirstRpm, ShiftRpm, BlinkRpm;
    public int Gear;
    public float Throttle, Brake, Clutch, Steer = 0.5f;
    public float GLat, GLong;
    public float Power, Torque, Boost, Fuel;
    public float[] Tires = { float.NaN, float.NaN, float.NaN, float.NaN };
    public float BestLap, LastLap, CurrentLap;
    /// <summary>The lap being driven (1 the first), the session's laps (0: timed or not known), your place (0: not racing)
    /// and how many cars are in it (0: not known).</summary>
    public int Lap, Laps, Position, FieldSize;
    public bool InRace, LapInvalid;
    public string Car = "", CarClass = "", Track = "";
    /// <summary>Every car in order (iRacing's; Forza sends only your place), or null.</summary>
    public IReadOnlyList<SimCar>? Field;
    /// <summary>The cars around you on track, nearest first ahead then behind, by time (iRacing's), or null.</summary>
    public IReadOnlyList<SimCar>? Relative;
    /// <summary>(Core 0.77) iRacing's own variables by their irsdk names (FuelLevel, PitSvFlags, LFtempCL, LFwearM,
    /// LapDeltaToBestLap, PlayerCarMyIncidentCount…, every dc… in-car and dp… pit-stop adjustment), as numbers (true 1);
    /// and from the session: IncidentLimit (0: none), DriverCarFuelMaxLtr. Null for other games.</summary>
    public IReadOnlyDictionary<string, float>? Vars;
}

/// <summary>
/// (Core 0.73) SimEffects' telemetry for other modules (the ButtonBox's widgets). A module that wants it holds
/// <see cref="Want"/> while it's showing something from the game; SimEffects reads the game (the profile in use's, as
/// its own tools do: one reader shared) only while someone wants it, and publishes here up to 60 times a second.
/// </summary>
public static class SimFeed
{
    private static int wanted;
    private static long seq;

    /// <summary>Someone started or stopped wanting it (on the wanter's thread).</summary>
    public static event Action? WantedChanged;

    public static bool Wanted => Volatile.Read(ref wanted) > 0;

    /// <summary>SimEffects is loaded and will publish (set by it at its start).</summary>
    public static bool Provided { get; set; }

    /// <summary>The newest reading, or null (none yet, or the game stopped sending a while ago).</summary>
    public static SimReading? Latest { get; private set; }

    /// <summary>One more each time a reading is published.</summary>
    public static long Seq => Interlocked.Read(ref seq);

    /// <summary>Starts wanting the game's telemetry; dispose it to stop.</summary>
    public static IDisposable Want()
    {
        if (Interlocked.Increment(ref wanted) == 1) WantedChanged?.Invoke();
        return new Wanting();
    }

    /// <summary>SimEffects: a frame read (null: nothing from the game for a while).</summary>
    public static void Publish(SimReading? r)
    {
        Latest = r;
        Interlocked.Increment(ref seq);
    }

    private sealed class Wanting : IDisposable
    {
        private int done;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref done, 1) == 1) return;
            if (Interlocked.Decrement(ref wanted) == 0) WantedChanged?.Invoke();
        }
    }
}
