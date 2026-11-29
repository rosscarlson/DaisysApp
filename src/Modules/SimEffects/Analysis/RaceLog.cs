using System.IO;

namespace DaisysApp.Applets.SimEffects.Analysis;

/// <summary>
/// (since 4.5.0) A session log a race, for the race analysis: written from the reading thread while the race clock
/// runs (a restart or the next race of a series starts another), ended by free roam or the data stopping for 5 s. Only
/// a race the tracker keeps a lap or the result of is kept (<see cref="Claim"/>, which names its file on the
/// records); the others (driving around, a race quit) are deleted once the next frames have come and gone without a
/// claim, and (since 4.10.14) a race left before its finish when <see cref="AnalysisSettings.DeleteIncomplete"/> is on.
/// A rewind (Forza) goes on in the same file. Core's <see cref="SessionRecorder"/> writes it (Manual), in Core's session folder.
/// Since 4.26.0 every frame of the race is also kept whole beside it (<see cref="Recordings.RaceFeed.FramesOf"/>, as a
/// recording's), so the race can be played to the Shaker and the other tools.
/// </summary>
internal sealed class RaceLog : IDisposable
{
    /// <summary>How long after the data comes back a race's file waits for the tracker to keep it.</summary>
    private const long SettleMs = 15_000;
    private const long StopMs = 5_000, GapMs = 1_500;
    /// <summary>(since 4.21.9) A race not kept keeps its file (and video) all the same, for now.</summary>
    public static readonly bool KeepAll = true;

    private readonly SessionRecorder recorder = new() { Manual = true };
    private readonly object gate = new();
    private sealed class Entry
    {
        public required string Path { get; init; }
        public required DateTime Started { get; init; }
        public bool Ended, Kept, Unwanted;
        public long SettleAt = long.MaxValue;
    }
    private readonly List<Entry> entries = new();
    private Entry? current;
    /// <summary>(since 4.26.0) The race's frames, whole, from its file's start.</summary>
    private Recordings.FrameWriter? frames;
    private readonly System.Diagnostics.Stopwatch framesClock = new();
    private float lastRaceTime;
    private long lastAt;
    /// <summary>(since 4.10.14) Where the race being written started and how far it's driven, for a rewind.</summary>
    private float startX, startY, startZ, startDistance, lastDistance;
    private int lastLap;

    /// <summary>Recording (Analysis is on): off, nothing's written.</summary>
    public volatile bool On;

    /// <summary>(since 4.8.0) A race's file begun, ended, or deleted (not kept), by its path: raised on the reading thread
    /// with the lock held, so a handler only queues its work (<see cref="RaceVideo"/>).</summary>
    public event Action<string>? Began, Ended, Dropped;

    /// <summary>A frame from the game (the reading thread).</summary>
    public void Feed(TelemetryFrame f)
    {
        long now = Environment.TickCount64;
        lock (gate)
        {
            bool racing = On && f.Live && f.HasRace && f.RaceTime > 0;
            if (racing)
            {
                float rt = f.RaceTime;
                // restarted (the clock back near 0, or back at all after the data stopped): another race, as the tracker
                // sees it; (since 4.10.14) not rewound in Forza: the same race goes on, in the same file and video
                bool back = rt < lastRaceTime - 1 && now - lastAt >= GapMs;
                bool rewound = current != null && back && !f.Sessions && LapTracker.IsRewind(rt, lastRaceTime, f.LapNumber, lastLap,
                    f.Distance, lastDistance, startDistance, MathF.Sqrt((f.PosX - startX) * (f.PosX - startX) + (f.PosY - startY) * (f.PosY - startY) + (f.PosZ - startZ) * (f.PosZ - startZ)));
                if (current != null && !rewound && ((rt < 0.5f && lastRaceTime > 2) || back)) EndLocked();
                if (current == null && recorder.Begin() is { } path)
                {
                    current = new Entry { Path = path, Started = DateTime.Now };
                    entries.Add(current);
                    Began?.Invoke(path);
                    try
                    {
                        frames = new Recordings.FrameWriter(Recordings.RaceFeed.FramesOf(path));
                        framesClock.Restart();
                    }
                    catch (Exception ex) { Logging.Log.Here.Warn("Analysis: the race's frames can't be kept", ex); frames = null; }
                    startX = f.PosX; startY = f.PosY; startZ = f.PosZ;
                    startDistance = f.Distance;
                }
                recorder.Sample(f.Steer, f.Throttle, f.Brake, f.Clutch, f.Handbrake, Telemetry(f));
                WriteFrame(f);
                lastRaceTime = rt;
                lastAt = now;
                lastLap = f.LapNumber;
                lastDistance = f.Distance;
            }
            // free roam, off track or the session over (since 4.10.0: iRacing, the Assetto Corsas), or switched off
            else if (current != null && (!On || (f.Sessions ? !f.HasRace || f.RaceTime <= 0 : f.Live && f.HasRace && f.RaceTime <= 0))) EndLocked();
            // frames after a race ended: the tracker has seen them too, so its claim is due
            if (f.Live) foreach (var e in entries) if (e.Ended && e.SettleAt == long.MaxValue) e.SettleAt = now + SettleMs;
            SettleLocked(now);
        }
    }

    /// <summary>No frame lately (the reading thread): the data stopping ends the race's file.</summary>
    public void Idle()
    {
        long now = Environment.TickCount64;
        lock (gate)
        {
            if (current != null && (!On || now - lastAt > StopMs)) EndLocked();
            SettleLocked(now);
        }
    }

    /// <summary>The race the tracker started at <paramref name="raceAt"/> has a lap or result kept: its file is kept, and
    /// its name returned for the records (null: no file for it).</summary>
    public string? Claim(DateTime raceAt)
    {
        lock (gate)
        {
            var e = entries.Where(x => Math.Abs((x.Started - raceAt).TotalSeconds) <= 5).MaxBy(x => x.Started);
            if (e == null || e.Unwanted) return null;
            if (!e.Kept) Logging.Log.Here.Info($"Analysis: race log kept: {Path.GetFileName(e.Path)}");
            e.Kept = true;
            return Path.GetFileName(e.Path);
        }
    }

    /// <summary>(since 4.10.14) The race the tracker started at <paramref name="raceAt"/> was left before its finish: its
    /// file (and video) deleted once it's ended, even with laps kept; (since 4.20.2) its name returned (null: none).</summary>
    public string? Drop(DateTime raceAt)
    {
        lock (gate)
        {
            var e = entries.Where(x => Math.Abs((x.Started - raceAt).TotalSeconds) <= 5).MaxBy(x => x.Started);
            if (e == null) return null;
            e.Unwanted = true;
            e.Kept = false;
            if (e.Ended && e.SettleAt == long.MaxValue) e.SettleAt = Environment.TickCount64;
            SettleLocked(Environment.TickCount64);
            return Path.GetFileName(e.Path);
        }
    }

    private void WriteFrame(TelemetryFrame f)
    {
        if (frames == null) return;
        try { frames.Write(framesClock.Elapsed.TotalSeconds, f); }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn("Analysis: writing the race's frames", ex);
            try { frames.Dispose(); } catch { }
            frames = null;
        }
    }

    private void EndLocked()
    {
        recorder.End();
        if (frames != null)
        {
            try { frames.Dispose(); } catch (Exception ex) { Logging.Log.Here.Warn("Analysis: closing the race's frames", ex); }
            frames = null;
        }
        if (current != null) { current.Ended = true; Ended?.Invoke(current.Path); }
        current = null;
        lastRaceTime = 0;
    }

    /// <summary>Ended files: kept ones forgotten, the rest deleted once their time to be claimed is up.</summary>
    private void SettleLocked(long now)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var e = entries[i];
            if (!e.Ended || now < e.SettleAt) continue;
            entries.RemoveAt(i);
            if (e.Kept) continue;
            // (since 4.21.9, while the tracks are checked: left in the folder, to be put right and shared by hand)
            if (KeepAll) Logging.Log.Here.Info($"Analysis: race log not kept, left in the folder ({(e.Unwanted ? "the race left before its finish" : "no lap or race kept")}): {Path.GetFileName(e.Path)}");
            else Delete(e.Path, e.Unwanted);
            Dropped?.Invoke(e.Path);
        }
    }

    private static void Delete(string path, bool unfinished = false)
    {
        try
        {
            File.Delete(path);
            File.Delete(Recordings.RaceFeed.FramesOf(path));
            Logging.Log.Here.Info($"Analysis: race log dropped ({(unfinished ? "the race left before its finish" : "no lap or race kept")}): {Path.GetFileName(path)}");
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"Analysis: deleting {Path.GetFileName(path)}", ex); }
    }

    /// <summary>What the log keeps of the game's telemetry: laps and the car's place where the game gives them (Forza;
    /// since 4.10.0 iRacing and the Assetto Corsas, iRacing's place worked out from its speed and heading); since 4.6.10
    /// the rpm, gear and power (the dash's; none where the game sends no power) for Shifting.</summary>
    private static SessionTelemetry Telemetry(TelemetryFrame f)
    {
        float susp = 0;
        for (int w = 0; w < 4; w++) susp = Math.Max(susp, Math.Abs(f.SuspVel[w]));
        return new SessionTelemetry(f.SpeedMs, f.AccelX, f.AccelZ, f.LapNumber, f.CurrentLap > 0 ? f.CurrentLap : double.NaN,
            f.Distance, f.PosX, f.PosZ, susp, string.IsNullOrEmpty(f.Car) ? null : f.Car,
            f.MaxRpm > 0 ? f.Rpm : double.NaN, f.MaxRpm > 0 ? f.MaxRpm : double.NaN, f.MaxRpm > 0 ? f.GearNo : double.NaN,
            f.HasRace && (f.Power != 0 || !f.Sessions) ? f.Power / 1000 : double.NaN);
    }

    /// <summary>The app closing: the race being written ends, and files no race claimed are deleted.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            EndLocked();
            foreach (var e in entries) if (!e.Kept) { Delete(e.Path); Dropped?.Invoke(e.Path); }
            entries.Clear();
        }
    }
}
