using DaisysApp.Applets.SimEffects.Profiles;
using DaisysApp.Shared.Live;

namespace DaisysApp.Applets.SimEffects.Telemetry;

/// <summary>
/// (since 4.33.0a) The game's telemetry for other modules (Core's <see cref="SimFeed"/>: the ButtonBox's widgets). While
/// someone wants it, one thread reads the profile in use's game through <see cref="SimData"/> (the same reader as the
/// module's own tools, so nothing is read twice) and publishes at most 60 frames a second; nobody wanting it, the
/// thread ends and the game's reader with it, unless a tool of this module is reading it too.
/// </summary>
internal static class LiveBridge
{
    private const int MinMs = 16, QuietMs = 2000;
    private static readonly object gate = new();
    private static Thread? thread;

    public static void Start()
    {
        SimFeed.Provided = true;
        SimFeed.WantedChanged += Check;
        Check();
    }

    private static void Check()
    {
        lock (gate)
        {
            if (!SimFeed.Wanted || thread != null) return;
            thread = new Thread(Loop) { IsBackground = true, Name = "DaisysApp-SimFeed", Priority = ThreadPriority.BelowNormal };
            thread.Start();
        }
    }

    private static void Loop()
    {
        try
        {
            using var source = SimData.Open();
            var frame = new TelemetryFrame();
            long sent = 0, heard = Environment.TickCount64;
            Logging.Log.Here.Info("SimEffects: telemetry for other modules (the ButtonBox) on");
            while (SimFeed.Wanted)
            {
                long now = Environment.TickCount64;
                if (!source.Read(frame, 100))
                {
                    if (now - heard > QuietMs && SimFeed.Latest != null) SimFeed.Publish(null);
                    continue;
                }
                heard = now;
                if (now - sent < MinMs) continue;
                sent = now;
                SimFeed.Publish(Reading(frame));
            }
        }
        catch (Exception ex) { Logging.ErrorLog.Write("SimEffects telemetry for other modules", ex); }
        finally
        {
            SimFeed.Publish(null);
            Logging.Log.Here.Info("SimEffects: telemetry for other modules off");
            lock (gate) thread = null;
            // wanted again as it stopped
            if (SimFeed.Wanted) Check();
        }
    }

    private static SimReading Reading(TelemetryFrame f)
    {
        var r = new SimReading
        {
            Time = DateTime.Now,
            Game = SimData.Game is { } g ? Games.Title(g.Game) : "",
            Live = f.Live,
            Speed = f.SpeedMs, Rpm = f.Rpm, IdleRpm = f.IdleRpm, MaxRpm = f.MaxRpm,
            FirstRpm = f.FirstRpm, ShiftRpm = f.ShiftRpm, BlinkRpm = f.BlinkRpm,
            Gear = f.GearNo,
            Throttle = f.Throttle, Brake = f.Brake, Clutch = f.Clutch, Steer = f.Steer,
            GLat = f.AccelX, GLong = f.AccelZ,
            Power = f.Power, Torque = f.Torque, Boost = f.Boost, Fuel = f.Fuel,
            BestLap = f.BestLap, LastLap = f.LastLap, CurrentLap = f.CurrentLap,
            Lap = f.LapNumber + 1, Laps = f.SessionLaps, Position = f.RacePosition, FieldSize = f.FieldSize,
            InRace = f.Field?.Race ?? f.RacePosition > 0, LapInvalid = f.LapInvalid,
            Car = f.Car, CarClass = f.CarClassName, Track = f.TrackName,
            Vars = f.Vars,
        };
        // °F → °C; 0 is "not given" (iRacing clears them)
        for (int w = 0; w < 4; w++) r.Tires[w] = f.TireTemp[w] > 1 ? (f.TireTemp[w] - 32) * 5 / 9 : float.NaN;
        if (f.Field is { Racers.Count: > 0 } field)
        {
            r.Field = field.Racers.Select(x => new SimCar(x.Place, x.Number, x.Name, x.Interval, x.LapsDown, x.Me, x.InPits, x.CarClass) { BestLap = x.Best, LastLap = x.Last }).ToList();
            if (r.FieldSize == 0) r.FieldSize = field.Racers.Count;
            r.Relative = Relative(field.Racers);
        }
        return r;
    }

    /// <summary>The cars around yours on track as iRacing's Relative has them: each one's time to you is the difference
    /// of the estimated times from the line, wrapped to half a lap either way (+ ahead); its laps from yours in the
    /// race (+1 ahead a lap or more: it's lapping you).</summary>
    private static List<SimCar>? Relative(IReadOnlyList<Racer> racers)
    {
        var me = racers.FirstOrDefault(x => x.Me);
        if (me == null || me.Distance < 0) return null;
        float lap = me.EstLap > 0 ? me.EstLap : 0;
        var near = new List<(Racer R, float Gap)>();
        foreach (var x in racers)
        {
            if (x.Distance < 0) continue;
            if (x.Me) { near.Add((x, 0)); continue; }
            float gap;
            if (lap > 0 && (x.Est > 0 || me.Est > 0))
            {
                gap = x.Est - me.Est;
                if (gap > lap / 2) gap -= lap;
                else if (gap < -lap / 2) gap += lap;
            }
            else
            {
                float d = (x.Distance % 1) - (me.Distance % 1);
                if (d > 0.5f) d -= 1; else if (d < -0.5f) d += 1;
                gap = lap > 0 ? d * lap : d * 100;
            }
            near.Add((x, gap));
        }
        return near.OrderByDescending(n => n.Gap).Select(n =>
        {
            // a lap or more apart in the race (the place on the lap wrapped away)
            float apart = n.R.Distance - me.Distance;
            int laps = apart > 0.5f ? 1 : apart < -0.5f ? -1 : 0;
            return new SimCar(n.R.Place, n.R.Number, n.R.Name, n.Gap, n.R.Me ? 0 : laps, n.R.Me, n.R.InPits, n.R.CarClass);
        }).ToList();
    }
}
