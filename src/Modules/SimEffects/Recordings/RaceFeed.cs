using System.IO;
using System.Windows;
using System.Windows.Controls.Primitives;
using DaisysApp.Applets.SimEffects.Analysis;
using DaisysApp.Applets.SimEffects.Analysis.Sessions;
using DaisysApp.Shared;

namespace DaisysApp.Applets.SimEffects.Recordings;

/// <summary>
/// (since 4.26.0) Analysis' races as recordings: listed on the Recordings tab (played there, they open in Analysis), and
/// Analysis' playback, with its **Output** on, sent to every tool as a recording plays (<see cref="SimPlayback.Feed"/>):
/// the Shaker and the rest react to the race as it's watched. A race since 4.26.0 has every frame kept beside its log
/// (<see cref="FramesOf"/>, written by <see cref="RaceLog"/>); an older one is played from its log's channels (speed,
/// pedals, engine, gear, g and suspension). One per Analysis playback (its Compare's), on the UI thread.
/// </summary>
internal sealed class RaceFeed
{
    private readonly Playback player;
    private readonly Func<SessionsView.Item?> session;
    private SimRecording? feeding;
    private PlaybackClock? clock;
    private string? loading;
    private double rate = double.NaN;

    public RaceFeed(Playback player, Func<SessionsView.Item?> session)
    {
        this.player = player;
        this.session = session;
        player.Changed += Update;
        player.Moved += (_, _, jumped) => { if (Mine) Sync(jumped); };
        OutputChanged += Update;
    }

    /// <summary>A race's frames file, beside its log.</summary>
    public static string FramesOf(string log) => Path.ChangeExtension(log, ".frames");

    /// <summary>Output: Analysis' playback sent to every tool (kept).</summary>
    public static bool Output
    {
        get => RecordingsSettings.All.RaceOutput;
        set
        {
            if (value == Output) return;
            RecordingsSettings.All.RaceOutput = value;
            RecordingsSettings.All.Save();
            Logging.Log.Here.Info($"Analysis: Output {(value ? "on" : "off")}");
            OutputChanged?.Invoke();
        }
    }

    public static event Action? OutputChanged;

    /// <summary>The Output chip, for a playback bar.</summary>
    public static ToggleButton Chip()
    {
        var chip = Ui.Chip(T("Output"), Output, T("Send the playback to the Shaker and every tool, as if driving"));
        chip.Margin = new Thickness(10, 0, 0, 0);
        chip.VerticalAlignment = VerticalAlignment.Center;
        Ui.OnToggle(chip, on => Output = on);
        OutputChanged += () => { if (chip.IsChecked != Output) chip.IsChecked = Output; };
        return chip;
    }

    /// <summary>A race's game from Analysis' key for it ("FH5", "iRacing"…), or null.</summary>
    public static Game? GameOf(string edition) => edition switch
    {
        _ when edition.StartsWith("FH") => Game.ForzaHorizon,
        _ when edition.StartsWith("FM") => Game.ForzaMotorsport,
        "iRacing" => Game.IRacing,
        "ACC" => Game.Acc,
        "AC" => Game.AssettoCorsa,
        "ACEvo" => Game.AcEvo,
        _ => null,
    };

    /// <summary>Analysis' own races (not imported ones) as recordings, newest first.</summary>
    public static List<SimRecording> Races()
    {
        var list = new List<SimRecording>();
        if (AnalysisApplet.Current?.Races is not { } items) return list;
        foreach (var i in items)
        {
            if (i.Imported || GameOf(i.Game) is not { } game) continue;
            var link = RaceVideos.Of(i.Key);
            var details = new List<string> { T("Race") };
            if (i.Laps > 0) details.Add(P(i.Laps, "{0} lap", "{0} laps"));
            if (i.Best > 0) details.Add(Blocks.LapTime(i.Best));
            if (!File.Exists(FramesOf(i.File.FullName))) details.Add(T("log only"));
            list.Add(new SimRecording
            {
                Id = i.Key, Race = i.Key, Name = string.Join(" · ", new[] { i.TrackName, i.CarName }.Where(t => t.Length > 0)),
                Game = game, Edition = i.Game, Car = i.CarName, Started = i.Started, VideoStarted = i.Started,
                Video = link?.HasFile == true ? link.File : "", Details = string.Join(" · ", details),
                Whole = File.Exists(FramesOf(i.File.FullName)),
            });
        }
        return list;
    }

    /// <summary>Plays a race in Analysis (its whole session, Output on), from the Recordings tab.</summary>
    public static void Open(SimRecording r)
    {
        if (r.Race == null || AnalysisApplet.Current is not { } analysis) return;
        if (SimPlayback.Current is { Race: null }) SimPlayback.End("a race played in Analysis");
        Output = true;
        SimEffectsApplet.Current?.Select(SimEffectsApplet.Analysis);
        analysis.PlayRace(r.Race);
    }

    /// <summary>Its race is the one being played to the tools.</summary>
    private bool Mine => feeding != null && SimPlayback.Current == feeding;

    private void Update()
    {
        var item = session();
        bool want = Output && player.Run != null && item is { Imported: false } && GameOf(item.Game) != null;
        if (feeding != null && (!want || feeding.Race != item!.Key || SimPlayback.Current != feeding)) Stop();
        if (!want) { loading = null; return; }
        if (Mine) { Sync(false); return; }
        if (player.Rate > 0 && loading != item!.Key) Start(item);
    }

    private async void Start(SessionsView.Item item)
    {
        string key = loading = item.Key;
        var data = player.Run!.Data;
        FrameData frames;
        try { frames = await Task.Run(() => Load(item.File.FullName, data)); }
        catch (Exception ex)
        {
            if (loading == key) loading = null;
            Logging.Log.Here.Warn($"Analysis: {key} can't be played to the tools", ex);
            return;
        }
        if (loading != key || session()?.Key != key || !Output || player.Run == null) return;
        loading = null;
        if (frames.Count == 0) return;
        var r = new SimRecording
        {
            Id = key, Race = key, Name = string.Join(" · ", new[] { item.TrackName, item.CarName }.Where(t => t.Length > 0)),
            Game = GameOf(item.Game)!.Value, Edition = item.Game, Car = item.CarName, Started = item.Started, VideoStarted = item.Started,
            Seconds = frames.Seconds,
        };
        var c = new PlaybackClock();
        if (!SimPlayback.Feed(r, frames, c)) return;
        feeding = r;
        clock = c;
        rate = double.NaN;
        Logging.Log.Here.Info($"Analysis: {key} played to the tools ({(File.Exists(FramesOf(item.File.FullName)) ? "every frame" : "its log's channels")})");
        Sync(true);
    }

    /// <summary>The tools' clock to the cursor: the log's seconds, at its rate (paused, or back: still).</summary>
    private void Sync(bool jumped)
    {
        if (clock == null || double.IsNaN(player.Position)) return;
        double r = player.Rate > 0 ? player.Rate : 0;
        if (r != rate)
        {
            rate = r;
            SimPlayback.Running(r > 0);
            clock.SetRate(r);
        }
        double t = player.Position * SessionData.Dt;
        if (jumped || Math.Abs(clock.Now.At - t) > 0.1) clock.Seek(t);
    }

    private void Stop()
    {
        if (Mine) SimPlayback.End("Analysis' Output");
        feeding = null;
        clock = null;
    }

    /// <summary>A race's frames: every one kept (since 4.26.0), or made from its log.</summary>
    private static FrameData Load(string log, SessionData data)
    {
        string path = FramesOf(log);
        if (File.Exists(path)) return FrameData.Load(path);
        var made = FrameData.Made();
        var f = new TelemetryFrame { Live = true, HasRace = true };
        const int Step = 2;
        static float V(double v) => double.IsNaN(v) ? 0 : (float)v;
        for (int i = 0; i < data.Count; i += Step)
        {
            if (double.IsNaN(data.Speed[i]) && double.IsNaN(data.Throttle[i])) continue;
            f.Dt = (float)(Step * SessionData.Dt);
            f.SpeedMs = V(data.Speed[i]);
            f.Throttle = V(data.Throttle[i]);
            f.Brake = V(data.Brake[i]);
            f.Clutch = V(data.Clutch[i]);
            f.Handbrake = V(data.Handbrake[i]);
            f.Steer = double.IsNaN(data.Steer[i]) ? 0.5f : (float)data.Steer[i];
            f.Rpm = V(data.Rpm[i]);
            f.MaxRpm = V(data.MaxRpm[i]);
            f.IdleRpm = f.MaxRpm > 0 ? f.MaxRpm * 0.12f : 0;
            f.GearNo = double.IsNaN(data.Gear[i]) ? 0 : (int)data.Gear[i];
            f.Gear = f.GearNo;
            f.AccelX = V(data.LatG[i]);
            f.AccelZ = V(data.LonG[i]);
            Array.Fill(f.SuspVel, V(data.Suspension[i]));
            f.Power = V(data.Power[i]) * 1000;
            f.Distance = V(data.Distance[i]);
            f.PosX = V(data.X[i]);
            f.PosZ = V(data.Z[i]);
            f.LapNumber = double.IsNaN(data.LapNo[i]) ? 0 : (int)data.LapNo[i];
            f.CurrentLap = V(data.LapTime[i]);
            f.Car = data.Car ?? "";
            made.Add(i * SessionData.Dt, f);
        }
        return made;
    }
}
