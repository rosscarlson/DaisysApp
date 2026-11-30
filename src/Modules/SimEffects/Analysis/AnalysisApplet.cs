using System.Windows;
using System.Windows.Threading;
using DaisysApp.Applets.SimEffects.Profiles;
using DaisysApp.Shared.Hotkeys;
using DaisysApp.Shared.Widgets;
using DaisysApp.Shell;
using DaisysApp.Controllers;

namespace DaisysApp.Applets.SimEffects.Analysis;

/// <summary>
/// SimEffects → Analysis (since 3.23.1): the profile's game's car, tyres and race as blocks (Tires, and since 3.24.0
/// Performance, Timing and Position; since 3.28.2 Leaderboard, iRacing's field; Vehicle and Laps until 3.30.2), each
/// of which is an overlay on SimEffects → Overlays (since 3.33.0; its widget was made here before); and, while
/// it's on, every lap recorded by track, car and class (<see cref="LapTracker"/>, <see cref="LapStore"/>), with the
/// stats on the tab. Forza Horizon's and Motorsport's data, and since 4.10.0 iRacing's and the Assetto Corsas' (their
/// sessions followed by <see cref="LapTracker"/>'s own path). On / off is kept per SimEffects profile (since 4.10.0
/// on in every game's at first; Forza Horizon's only before). See README.md.
/// </summary>
public sealed class AnalysisApplet : IApplet
{
    private readonly AnalysisSettings settings = AnalysisSettings.Load();
    private readonly LapStore store = new();
    private readonly LapTracker tracker;
    /// <summary>(since 4.10.8) Which of the game's maps the car is on (Horizon's share their coordinates).</summary>
    private readonly Terrain terrain;
    /// <summary>(since 4.5.0) A session log a race, for the race analysis on the tab.</summary>
    private readonly RaceLog raceLog = new();
    private readonly RaceVideo raceVideo;
    private readonly AnalysisView view;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly object gate = new();
    private readonly TelemetryFrame latest = new(), shown = new();
    private readonly AutoResetEvent wake = new(false);
    private Thread? thread;
    private volatile bool wanted, quit;
    private ITelemetrySource? source;
    private readonly PerfHistory history = new();
    private readonly AnalysisSettingsView settingsView;
    private readonly Hotkey hotkey;
    private readonly Hotkey[] eventKeys;
    private long frames, used, lastFrameAt;
    private bool live, driven;
    /// <summary>(since 4.13.4) The map a track showed the car is on, to be set after the frame (outside the lock).</summary>
    private (string Game, string? Map)? seenMap;

    public AnalysisApplet()
    {
        tracker = new LapTracker(settings, store);
        terrain = new Terrain(settings);
        hotkey = Hotkeys.Add(new HotkeySpec
        {
            Id = "Analysis.OnOff", Module = T("Analysis"), Name = T("On / off"),
            Get = () => settings.OnOffKey, Set = v => { settings.OnOffKey = v; settings.Save(); },
        }, () => SetEnabled(!settings.Enabled));
        // (since 4.13.3) Previous and Next Event: the marks above Compare's chart (since SimEffects Analysis 0.4.0 none
        // in a product without it)
        eventKeys = SessionsHidden ? Array.Empty<Hotkey>() : new[]
        {
            Hotkeys.Add(new HotkeySpec
            {
                Id = "Analysis.PreviousEvent", Module = T("Analysis"), Name = T("Previous Event"),
                Get = () => settings.PreviousEventKey, Set = v => { settings.PreviousEventKey = v; settings.Save(); },
            }, () => JumpEvent(-1)),
            Hotkeys.Add(new HotkeySpec
            {
                Id = "Analysis.NextEvent", Module = T("Analysis"), Name = T("Next Event"),
                Get = () => settings.NextEventKey, Set = v => { settings.NextEventKey = v; settings.Save(); },
            }, () => JumpEvent(1)),
        };
        SimProfiles.Register(new ToolScope
        {
            Id = "Analysis", Title = T("Analysis"), Settings = settings, Props = AnalysisSettings.Scoped,
            IsOn = () => settings.Enabled, SetOn = SetEnabled, Loaded = ProfileLoaded,
            OnAtFirst = p => p.Game != null,
        });
        tracker.Recording = raceLog.On = settings.On;
        tracker.Claim = raceLog.Claim;
        tracker.Drop = raceLog.Drop;
        raceVideo = new RaceVideo(raceLog, settings);
        // (since 4.13.4) a track found on another map: the car's on it
        tracker.MapSeen += (g, m) => seenMap = (g, m);
        tracker.NewTrack += t => { if (!t.Added) DaisysApp.Shell.Notifications.Show(T("Analysis"), F("A new track: {0}", settings.TrackName(t.Id))); };
        // (since 4.24.0) the Track Manager: each race kept; one on a track the app doesn't know (FH4, FH5) asks for its
        // name, with a sound, the window opened behind the game
        TrackManager.Use(settings, store);
        tracker.Raced += TrackManager.Raced;
        TrackManager.Unknown += _ => System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            System.Media.SystemSounds.Exclamation.Play();
            DaisysApp.Shell.Notifications.Show(T("Track Manager"), T("A track the app doesn't know: add it"));
            TrackManagerWindow.Show(null, this, activate: false);
        });
        if (SessionsHidden && !Sessions.SessionShares.All.Auto)
        {
            Sessions.SessionShares.All.Auto = true;
            Sessions.SessionShares.All.AutoSince = DateTime.Now;
            Sessions.SessionShares.All.Save();
        }
        view = new AnalysisView(this);
        // (since 3.28.0 the units are on the Profiles tab's Profile card)
        ProfileCard.UnitBoxes = () => AnalysisSettingsView.UnitBoxes(this);
        settingsView = new AnalysisSettingsView(this);
        timer.Tick += (_, _) => Tick();
        view.IsVisibleChanged += (_, _) => Reading();
        Current = this;
        // (since 4.21.12) laps on a track the app's file took off, onto the one it was a second name for
        if (settings.TracksMoved.Count > 0)
        {
            store.MoveTracks(settings.TracksMoved);
            settings.TracksMoved.Clear();
            settings.Save();
        }
        // (since 4.21.2, once) the last laps kept short before
        if (!settings.LastLapsMended)
        {
            var all = store.All.ToList();
            var ui = Dispatcher.CurrentDispatcher;
            Task.Run(() => LapStore.ShortLaps(all)).ContinueWith(t => ui.BeginInvoke(() =>
            {
                if (t.IsCompletedSuccessfully) store.Mend(t.Result);
                settings.LastLapsMended = true;
                settings.Save();
            }));
        }
        // (since 4.21.10, once) the sprints kept without the finish's frame (after 4.21.2 too)
        if (!settings.SprintFramesMended)
        {
            var all = store.All.ToList();
            var ui = Dispatcher.CurrentDispatcher;
            Task.Run(() => LapStore.ShortLaps(all, sprints: true)).ContinueWith(t => ui.BeginInvoke(() =>
            {
                if (t.IsCompletedSuccessfully) store.Mend(t.Result);
                settings.SprintFramesMended = true;
                settings.Save();
            }));
        }
        // (since 4.23.1b) the races kept on a track whose road they didn't drive (since 4.23.1d each time the roads change)
        if (settings.RoutesChecked != TrackRoutes.Stamp)
        {
            var finished = store.Races.ToList();
            var left = store.Unfinished.ToList();
            var tracks = settings.Tracks.ToList();
            var ui = Dispatcher.CurrentDispatcher;
            Task.Run(() => LapStore.Rerouted(finished, left, tracks)).ContinueWith(t => ui.BeginInvoke(() =>
            {
                if (t.IsCompletedSuccessfully) store.MoveSessions(t.Result);
                settings.RoutesChecked = TrackRoutes.Stamp;
                settings.Save();
            }));
        }
        // (since 4.18.0) "daisysapp://session/…", a website's Open in Daisy's App
        OpenFiles.Links["session"] = uri => Sessions.SessionLinks.Open(uri, view.RaceAnalysis);
        // (since SimEffects Analysis 0.3.0) the ForzaLeaderBoard account as a card on a product's Settings
        SettingsCards.Offer(AccountCard, () => Ui.Card(new Sessions.AccountPanel(() => { }), T("Forza Leader Boards")));
    }

    private const string AccountCard = "SimEffects/Analysis/Account";

    /// <summary>(since SimEffects Analysis 0.4.0) A product without the sessions on the tab (on ForzaLeaderBoard's
    /// website): each one shared by itself (from when that was first so), the tab the race videos' options and uploads.</summary>
    private static bool SessionsHidden => AppPaths.Product?.Hides("SimEffects/Analysis/Sessions") == true;

    /// <summary>(since SimEffects Analysis 0.3.0) A product that asks for the ForzaLeaderBoard account: once, on the first run.</summary>
    public bool NeedsOnboarding => AppPaths.Product?.Asks(AccountCard) == true && !settings.AccountAsked && !Sessions.SessionServer.Leaderboard.SignedIn;

    public void RunOnboarding(Window owner)
    {
        settings.AccountAsked = true;
        settings.Save();
        if (owner.Content is FrameworkElement content) Sessions.AccountWindow.Show(content, () => { });
    }

    /// <summary>The one made (since 3.33.0 the blocks' widgets are SimEffects → Overlays', which shows them from here);
    /// null while Analysis is switched off.</summary>
    internal static AnalysisApplet? Current { get; private set; }

    /// <summary>What the blocks show, ten times a second while it reads (the Overlays' block widgets).</summary>
    internal event Action<Reading>? Ticked;

    /// <summary>Something else wants it reading (the Overlays' block widgets showing).</summary>
    internal Func<bool>? Wanted { get; set; }

    internal AnalysisSettings Settings => settings;
    internal LapStore Store => store;
    internal LapTracker Tracker => tracker;
    internal Hotkey Hotkey => hotkey;
    /// <summary>(since 4.24.0) The driver's name (Session Analysis'), for the Track Manager's export.</summary>
    internal string Driver => view.RaceAnalysis.Driver;

    /// <summary>(since 4.26.0) The sessions (for Recordings' list), and when they're listed again.</summary>
    internal IReadOnlyList<Sessions.SessionsView.Item> Races => view.RaceAnalysis.Items;
    internal event Action? RacesListed
    {
        add => view.RaceAnalysis.Listed += value;
        remove => view.RaceAnalysis.Listed -= value;
    }

    /// <summary>(since 4.26.0) A race played from its start, its whole session in Compare (Recordings' Play).</summary>
    internal void PlayRace(string session) => view.RaceAnalysis.PlayRace(session);
    /// <summary>(since 4.13.3) Previous Event's and Next Event's shortcuts.</summary>
    internal IReadOnlyList<Hotkey> EventKeys => eventKeys;

    private void JumpEvent(int dir) => System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => view.JumpEvent(dir));

    /// <summary>(since 4.13.3) Left Foot Braking switched: the sessions analysed again.</summary>
    internal void PedalsChanged()
    {
        settings.Save();
        view.PedalsChanged();
    }

    internal void SetEnabled(bool on)
    {
        settings.Enabled = on;
        Logging.Log.Here.Info($"Analysis: switched {(on ? "on" : "off")}");
        settings.Save();
        Apply();
    }

    /// <summary>(since 4.8.0) Each race recorded with Video → Recording, or not.</summary>
    internal void SetRecordVideo(bool on)
    {
        settings.RecordVideo = on;
        Logging.Log.Here.Info($"Analysis: race videos {(on ? "on" : "off")}");
        settings.Save();
        raceVideo.Switched(on);
    }

    private void ProfileLoaded() => Apply();

    private void Apply()
    {
        tracker.Recording = raceLog.On = settings.On;
        Reading();
        view.ShowOnOff();
    }

    /// <summary>What the blocks show now: the last frame driving, held while the game is paused or gone.</summary>
    internal Reading Now()
    {
        var f = driven ? shown : null;
        string? track = tracker.Track is { } t ? settings.TrackName(t.Id) : null;
        float pb = 0, session = 0, cls = 0;
        if (f is { HasRace: true })
        {
            // PB: this car on this track (any class it's been built to); PBC: any car of its class there
            pb = store.Best(tracker.Track?.Id, f.CarOrdinal, null);
            cls = store.Best(tracker.Track?.Id, null, f.CarClass);
            session = store.Best(tracker.Track?.Id, f.CarOrdinal, f.CarClass, session: true);
            // (Forza's own best of this race, kept or not)
            if (f.BestLap > 0 && (session == 0 || f.BestLap < session)) session = f.BestLap;
        }
        // (the session's laps, where the game says)
        int laps = f is { Sessions: true, SessionLaps: > 0 } ? f.SessionLaps : tracker.TotalLaps;
        return new Reading(f, CarNames.Edition, settings, track, pb, session, tracker.Racers, laps, history, cls, tracker.Progress, tracker.Track?.Id);
    }

    internal static string GameNow => CarNames.Edition ?? LapStore.OldGame;

    /// <summary>(since 4.10.8) The map the game's on changed (picked, or found).</summary>
    internal event Action? MapChanged;

    /// <summary>The map <paramref name="game"/> is on, picked by hand (the ground learnt since the last switch goes with it)
    /// or found by <see cref="Terrain"/> or (since 4.13.4, <paramref name="byTrack"/>) by a track on it, which counts as
    /// picked for the ground learnt (its main one: null or its name).</summary>
    internal void SetMap(string game, string? map, bool byHand, bool byTrack = false)
    {
        settings.SetMap(game, map);
        map = settings.MapOf(game);
        Logging.Log.Here.Info($"Analysis: {game} on {map ?? AnalysisSettings.Worlds.GetValueOrDefault(game)?[0] ?? "its map"}{(byHand ? " (picked)" : "")}");
        settings.Save();
        if (byHand || byTrack) terrain.Picked(game, map);
        if (!byHand) DaisysApp.Shell.Notifications.Show(T("Analysis"), F("On {0}", map ?? AnalysisSettings.Worlds[game][0]));
        MapChanged?.Invoke();
    }

    /// <summary>The track the car is at (its race's, or the one starting nearest it) and how far from its start (null: none,
    /// or no place).</summary>
    internal (Track Track, float Metres)? Here() => tracker.Here(driven ? shown : null, GameNow);

    /// <summary>The track starting nearest the car, and how far (null: none within the radius, or no place).</summary>
    internal (Track Track, float Metres)? Nearest() => tracker.Nearest(driven ? shown : null, GameNow);

    /// <summary>The units changed (the tab or Settings): everything shown again.</summary>
    internal void UnitsChanged()
    {
        settings.Save();
        view.UnitsChanged();
        settingsView.Refresh();
        Tick();
    }

    /// <summary>What the status line says about the game.</summary>
    internal (string Text, bool Receiving) Status()
    {
        bool receiving = Environment.TickCount64 - lastFrameAt < 3000;
        string text = SimData.Status(source, receiving, live);
        if (receiving && !shown.HasRace && shown.Field == null) text += " · " + T("no race data from this game");
        return (text, receiving);
    }

    // ---------------------------------------------------------------- reading

    /// <summary>Reads while it records, the tab shows or a widget does.</summary>
    internal void Reading()
    {
        bool want = settings.On || view.IsVisible || Wanted?.Invoke() == true;
        wanted = want;
        if (want)
        {
            if (thread == null)
            {
                thread = new Thread(Loop) { IsBackground = true, Name = "DaisysApp-Analysis" };
                thread.Start();
            }
            timer.Start();
        }
        else timer.Stop();
        wake.Set();
    }

    private void Loop()
    {
        var frame = new TelemetryFrame();
        try
        {
            while (!quit)
            {
                if (!wanted)
                {
                    raceLog.Idle();
                    source?.Dispose();
                    source = null;
                    wake.WaitOne(1000);
                    continue;
                }
                source ??= SimData.Open();
                if (!source.Read(frame, 200))
                {
                    raceLog.Idle();
                    continue;
                }
                // (since 4.20.0) a recording played: shown, not recorded
                if (frame.Playback) raceLog.Idle();
                else raceLog.Feed(frame);
                lock (gate)
                {
                    frame.CopyTo(latest);
                    frames++;
                    // (since 4.21.2) every frame, for a finish on the last one sent
                    if (!frame.Playback) tracker.See(frame);
                }
            }
        }
        catch (Exception ex) { Logging.ErrorLog.Write("Analysis", ex); }
        finally
        {
            source?.Dispose();
            source = null;
        }
    }

    private void Tick()
    {
        string? found = null;
        lock (gate)
        {
            if (frames != used)
            {
                used = frames;
                lastFrameAt = Environment.TickCount64;
                live = latest.Live;
                // paused, in a menu or a replay: what was shown stays (the game sends zeros then)
                if (live || !driven)
                {
                    latest.CopyTo(shown);
                    if (live) driven = true;
                    if (live && shown.HasRace) history.Add(shown);
                }
                if (!latest.Playback) tracker.Feed(latest, CarNames.Edition ?? LapStore.OldGame);
                // (since 4.13.4 not while a race's track says which map it is: the ground switched FH5 to Mexico
                // halfway round Sierra Nueva's Cadcada Fuerte)
                if (live && !latest.Playback) found = terrain.Feed(GameNow, latest);
                if (tracker.MapKnown) found = null;
            }
        }
        if (seenMap is { } seen)
        {
            seenMap = null;
            if (settings.MapOf(seen.Game) != seen.Map) SetMap(seen.Game, seen.Map, false, true);
        }
        else if (found != null) SetMap(GameNow, found, false);
        var now = Now();
        view.Tick(now);
        Ticked?.Invoke(now);
    }

    // ---------------------------------------------------------------- IApplet

    public FrameworkElement View => view;
    public FrameworkElement? SettingsView => settingsView;

    public void Start()
    {
        Apply();
        view.Render();
    }

    public void SaveSettings() => settings.Save();

    public IReadOnlyList<AppletMenuItem>? TrayMenu => new[]
    {
        new AppletMenuItem(T("Record laps"), () => SetEnabled(!settings.Enabled)) { Checked = settings.Enabled },
    };

    public void Dispose()
    {
        timer.Stop();
        hotkey.Dispose();
        if (Current == this) Current = null;
        OpenFiles.Links.Remove("session");
        quit = true;
        wake.Set();
        // (since 4.20.2 a race still being driven judged first: left, its log goes with the others not kept)
        lock (gate) tracker.Close();
        raceVideo.Dispose();
        raceLog.Dispose();
        terrain.Save();
        settings.Save();
    }
}
