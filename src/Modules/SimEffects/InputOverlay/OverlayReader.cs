using DaisysApp.Controllers;
using DaisysApp.Applets.SimEffects.Profiles;

namespace DaisysApp.Applets.SimEffects.InputOverlay;

/// <summary>The inputs now: steering (0.5 straight), the pedals (0–1 pressed), NaN where there's none; the speed in m/s, NaN without telemetry.</summary>
public readonly record struct OverlayValues(double Steer, double Throttle, double Brake, double Clutch, double Handbrake, double SpeedMs)
{
    public static readonly OverlayValues None = new(double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
}

/// <summary>
/// Reads what the overlay draws, on its own thread while it's wanted: the module's telemetry (<see cref="SimData"/>: the
/// profile in use's game, read once for every tool), for the speed always and for the
/// pedals and wheel in Game mode; in Device mode the pedals and wheel from the controllers' axes (Core's one reading of
/// each, <see cref="ControllerFeed"/>, the same one ForzaWheel reads, since 4.27.0). (Until 4.5.0 it wrote the session log Forza Analysis read; since then Analysis writes one a race.)
/// </summary>
internal sealed class OverlayReader : IDisposable
{
    private readonly OverlaySettings settings;
    private readonly IntPtr window;
    private readonly object gate = new();
    private readonly AutoResetEvent wake = new(false);
    private Thread? thread;
    private volatile bool wanted, quit, reopen;
    private OverlayValues now = OverlayValues.None;
    private string status = "";
    private bool receiving, paused;
    private readonly TelemetryFrame dash = new();
    private bool dashHas;

    public OverlayReader(OverlaySettings settings, IntPtr window)
    {
        this.settings = settings;
        this.window = window;
    }

    /// <summary>Reading (while the overlay or the tab shows).</summary>
    public bool Wanted
    {
        get => wanted;
        set
        {
            wanted = value;
            if (value && thread == null)
            {
                thread = new Thread(Loop) { IsBackground = true, Name = "DaisysApp-InputOverlay" };
                thread.Start();
            }
            wake.Set();
        }
    }

    /// <summary>The profile, the source or an axis changed: opened again.</summary>
    public void Changed()
    {
        reopen = true;
        wake.Set();
    }

    public OverlayValues Now { get { lock (gate) return now; } }
    public string Status { get { lock (gate) return status; } }
    public bool Receiving { get { lock (gate) return receiving; } }
    /// <summary>The last frame driving, for the Dash (since 3.33.0; held while the game is paused): false while the game
    /// isn't sending.</summary>
    public bool Frame(TelemetryFrame into)
    {
        lock (gate)
        {
            if (dashHas) dash.CopyTo(into);
            return dashHas;
        }
    }

    /// <summary>The game is paused (Game mode): the overlay holds still.</summary>
    public bool Paused { get { lock (gate) return paused; } }

    /// <summary>Goes up with each new reading (a frame from the game, a read of the controllers): a widget draws only
    /// when it has.</summary>
    public long Version { get { lock (gate) return version; } }
    private long version;

    /// <summary>Something new is coming that a widget would show: readings, not paused (the Dash: the game's frames).</summary>
    public bool Live(bool dash) { lock (gate) return !paused && (dash ? dashHas : receiving); }

    // ---------------------------------------------------------------- the thread

    private ITelemetrySource? lease;
    private readonly Dictionary<Guid, ControllerFeed.Lease> readers = new();
    private readonly Dictionary<Guid, ControllerState> states = new();
    /// <summary>The devices whose last look gave a reading.</summary>
    private readonly HashSet<Guid> reading = new();
    private long nextOpen;

    private void Loop()
    {
        var frame = new TelemetryFrame();
        long lastFrame = 0;
        try
        {
            while (!quit)
            {
                try { lastFrame = Step(frame, lastFrame); }
                catch (Exception ex) { Logging.ErrorLog.Write("Input Overlay", ex); Thread.Sleep(100); }
            }
        }
        finally { Close(); lease?.Dispose(); }
    }

    /// <summary>One reading; the time of the last frame from the game.</summary>
    private long Step(TelemetryFrame frame, long lastFrame)
    {
        if (!wanted)
        {
            Close();
            lock (gate) { now = OverlayValues.None; status = ""; receiving = paused = dashHas = false; }
            wake.WaitOne(1000);
            return lastFrame;
        }
        if (reopen) { reopen = false; Close(); }
        // (since 4.20.0) a recording played: its pedals and wheel, whatever's read while driving
        bool device = settings.Source == OverlaySource.Device && !SimData.Playback;
        // the module's telemetry (the profile in use's game): the speed, and in Game mode the pedals and wheel (it paces
        // the loop when there are no controllers to read)
        lease ??= SimData.Open();
        bool got = lease.Read(frame, device ? 0 : 20);
        long t = Environment.TickCount64;
        if (got) lastFrame = t;
        bool coming = t - lastFrame < 1000, live = coming && frame.Live;
        // paused or in a menu (the game still sending): what it showed last stays, and the traces stop
        bool hold = coming && !frame.Live;
        OverlayValues was;
        lock (gate) was = now;
        double speed = live ? frame.SpeedMs : hold ? was.SpeedMs : double.NaN;
        OverlayValues v;
        if (device) v = ReadDevices(t) with { SpeedMs = speed };
        else if (live) v = new(frame.Steer, frame.Throttle, frame.Brake, frame.Clutch, frame.Handbrake, speed);
        else if (hold) v = was;
        else v = OverlayValues.None;
        string s = device ? DeviceStatus() : SimData.Status(lease, lastFrame > 0 && t - lastFrame < 1000, live);
        lock (gate)
        {
            now = v;
            status = s;
            receiving = device ? reading.Count > 0 : live;
            paused = !device && hold;
            if (live) frame.CopyTo(dash);
            dashHas = live || (hold && dashHas);
            if (got || device) version++;
        }
        if (device) wake.WaitOne(SessionRecorder.IntervalMs - 1);
        else if (!got) Thread.Sleep(5);
        return lastFrame;
    }

    private string DeviceStatus()
    {
        var names = settings.Axes.Values.Where(a => a.Input != null).Select(a => a.Input!).GroupBy(i => i.Device).ToList();
        if (names.Count == 0) return T("No axes set");
        var missing = names.Where(g => !reading.Contains(g.Key)).Select(g => g.First().DeviceName).ToList();
        return missing.Count == 0 ? F("Reading {0}", string.Join(", ", names.Select(g => g.First().DeviceName)))
            : F("{0} isn't plugged in", string.Join(", ", missing));
    }

    private OverlayValues ReadDevices(long t)
    {
        var inputs = OverlaySettings.Roles.Select(r => settings.Axes.TryGetValue(r, out var a) ? a : null).ToArray();
        if (t >= nextOpen)
        {
            nextOpen = t + 2000;
            foreach (var input in inputs.Where(a => a?.Input != null).Select(a => a!.Input!).DistinctBy(i => i.Device))
            {
                if (readers.ContainsKey(input.Device) || window == IntPtr.Zero) continue;
                if (Resolve(input) is not { } instance) continue;
                readers[input.Device] = ControllerFeed.Watch(instance, window, SessionRecorder.IntervalMs / 2);
                states.TryAdd(input.Device, new ControllerState());
                Logging.Log.Here.Info($"Input Overlay reading {input.DeviceName}");
            }
        }
        foreach (var (device, reader) in readers.ToList())
        {
            if (reader.Read(states[device])) { reading.Add(device); continue; }
            reading.Remove(device);
            if (!reader.Gone) continue; // (not read yet)
            Logging.Log.Here.Warn($"Input Overlay lost {inputs.FirstOrDefault(a => a?.Input?.Device == device)?.Input?.DeviceName}");
            reader.Dispose();
            readers.Remove(device);
            nextOpen = 0;
        }
        double Value(int i)
        {
            if (inputs[i]?.Input is not { } input || !reading.Contains(input.Device) || input.Index is < 0 or > 7) return double.NaN;
            double x = states[input.Device].Axes[input.Index];
            return double.IsNaN(x) ? x : inputs[i]!.Invert ? 1 - x : x;
        }
        return new(Value(0), Value(1), Value(2), Value(3), Value(4), double.NaN);
    }

    /// <summary>
    /// The controller's instance: the one saved, or the same product (and name) if Windows renumbered it; from the
    /// controllers as last listed (the list is made again only by a Refresh button, since 3.25.3).
    /// </summary>
    private static Guid? Resolve(InputRef input)
    {
        var attached = GameControllers.List();
        if (attached.Any(c => c.Instance == input.Device)) return input.Device;
        var same = attached.Where(c => c.Product == input.Product).ToList();
        return (same.FirstOrDefault(c => c.Name == input.DeviceName) ?? (same.Count == 1 ? same[0] : null))?.Instance;
    }

    private void Close()
    {
        foreach (var r in readers.Values) r.Dispose();
        readers.Clear();
        reading.Clear();
        nextOpen = 0;
    }

    public void Dispose()
    {
        quit = true;
        wanted = false;
        wake.Set();
        thread?.Join(1000);
    }
}
