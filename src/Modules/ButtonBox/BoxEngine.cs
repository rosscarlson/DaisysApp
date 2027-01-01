using System.Collections.Concurrent;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// The box's inputs doing what the profile in use says, on a thread of its own. Joystick buttons are the box's own
/// (it's sent the map, <see cref="MapLines"/>); every other action is stepped through Button2Key's
/// <see cref="ActionRunner"/>, so hold, tap, repeat, toggle, long press, macros, Run and Switch profile work as they do
/// there. A knob's detent is a press of <see cref="PulseMs"/>. Works on a copy of the profiles (<see cref="SetProfiles"/>).
/// </summary>
internal sealed class BoxEngine : IDisposable
{
    private const int TickMs = 4;
    private const int PulseMs = 40;

    private static readonly Logging.Logger log = Logging.Log.Here;

    private readonly ButtonBoxSettings settings;
    private readonly object gate = new();
    private readonly ActionRunner runner = new(log, "ButtonBox");
    private readonly ConcurrentQueue<(string Id, bool Down)> events = new();
    private readonly AutoResetEvent wake = new(false);
    private readonly SynchronizationContext? ui = SynchronizationContext.Current;
    private readonly Thread thread;
    private readonly IDisposable gameWatch;
    private volatile bool stopping, reload = true;
    private List<BoxProfile> profiles = new();
    private string? switchTo, seenGame, lastGame;
    // (4.35.1a) the profile a game picked (null: picked by hand since): back to System once its game stops
    private string? gamePicked;
    private int paused;

    // the inputs held now (for the tab's lights), and a knob's detents still to play
    private readonly ConcurrentDictionary<string, long> lit = new();
    // each knob's clicks turned since DA started (right +1, left -1), for the pointer drawn on it in the tab
    private readonly ConcurrentDictionary<string, int> detents = new();
    // (4.34.0l) saves them 2 s after the last turn (settings.KnobDetents), and on closing
    private readonly Timer detentSave;
    private volatile bool detentsDirty;
    private readonly Dictionary<string, Turn> turns = new();
    // the knob's functions: an action to do once (a press of PulseMs), and the ones being pressed
    private readonly ConcurrentQueue<J2KAction> fires = new();
    private readonly List<(ActionRunner.Input Input, long Until)> pulses = new();
    private Dictionary<string, ActionRunner.Input> runs = new();

    private sealed class Turn { public int Pending; public long Until; }

    public readonly BoxLink Link = new();

    /// <summary>A game starting, or a Switch profile action, changed settings.Active (on the UI thread).</summary>
    public event Action? ActiveChanged;

    /// <summary>(4.33.0b) One of the box's commands was done (":brighter"…), on the UI thread.</summary>
    public event Action<string>? Commanded;

    /// <summary>(4.34.0g) A switch or knob was pressed or turned: its name in the profile in use (the user's, else its
    /// own), on the link's thread.</summary>
    public event Action<string>? Named;

    /// <summary>(4.34.0p) The page showing has an inputs widget: it's for checking the box, so the inputs do nothing
    /// (no actions, no joystick buttons) and only light it (the System profile's pages 2–4 before).</summary>
    public bool Checking
    {
        get => checking;
        set { if (checking == value) return; checking = value; Refresh(); }
    }
    private volatile bool checking;

    public string? LastSent => runner.LastSent;
    public DateTime LastSentAt => runner.LastSentAt;

    /// <summary>The box's own commands, offered under the ButtonBox choice beside Select profile; kept as the action's
    /// Profile (a profile's name can't start with ':').</summary>
    public static (string Value, string Label)[] Commands => new[]
    {
        // (4.35.1q) a screen of the profile's list (the screen then picked in the binding window), the next, the one before
        (BoxProfile.ShowCommand, T("Show screen")), (":nextpage", T("Next screen")), (":prevpage", T("Previous screen")),
        (":brighter", T("Screen brighter")), (":dimmer", T("Screen dimmer")), (":screen", T("Screen off / on")),
        // (4.33.0f) the round knob's screen
        (":knobbrighter", T("Knob screen brighter")), (":knobdimmer", T("Knob screen dimmer")), (":knobscreen", T("Knob screen off / on")),
    };

    /// <summary>(4.35.1q) Shows a screen, moves through them: done whatever else is going on (the tab in front, off, a
    /// checking page), as the push buttons did when they were the screen's alone (before 4.35.1q).</summary>
    public static bool IsScreenCommand(J2KAction a) => a is { Kind: ActionKind.Profile, Profile: { } c }
        && (c == ":nextpage" || c == ":prevpage" || c.StartsWith(BoxProfile.ShowCommand, StringComparison.Ordinal));

    /// <summary>Next screen (1) or Previous screen (-1) (on the UI thread).</summary>
    public event Action<int>? PageStep;

    /// <summary>(4.35.1q) A Show screen binding pressed: the screen's id (on the UI thread).</summary>
    public event Action<string>? ShowScreen;

    /// <summary>What an action does, in words: the box's commands by their names (Show screen with the screen's, in
    /// <paramref name="p"/>), the rest as Button2Key says.</summary>
    public static string Describe(J2KAction a, BoxProfile? p = null) =>
        a.Kind == ActionKind.Profile && a.Profile is { } c && c.StartsWith(BoxProfile.ShowCommand, StringComparison.Ordinal)
            ? F("Show screen: {0}", p?.ScreenName(p.ScreenOf(a)) ?? "?")
        : a.Kind == ActionKind.Profile && Commands.FirstOrDefault(c => c.Value == a.Profile) is { Label: { } label } ? label
        : a.Kind == ActionKind.Profile ? F("Select profile: {0}", a.Profile) : a.Summary();

    public BoxEngine(ButtonBoxSettings settings)
    {
        this.settings = settings;
        foreach (var (k, n) in settings.KnobDetents) detents[k] = n;
        detentSave = new Timer(_ => Post(SaveDetents));
        runner.SwitchTo = name =>
        {
            if (name is { Length: > 0 } && name[0] == ':') { Command(name); return; }
            lock (gate) switchTo = name;
        };
        Link.Map = MapLines;
        Link.Input += (id, down) =>
        {
            if (down) lit[id] = Environment.TickCount64; else if (!BoxLayout.IsTurn(id)) lit.TryRemove(id, out _);
            if (down && BoxLayout.IsTurn(id))
            {
                detents.AddOrUpdate(id[..^(id.EndsWith("Left") ? 4 : 5)], id.EndsWith("Right") ? 1 : -1, (_, n) => n + (id.EndsWith("Right") ? 1 : -1));
                detentsDirty = true;
                detentSave.Change(2000, Timeout.Infinite);
            }
            // (4.33.0b) to anything linked to it directly (another module's shortcut: Core's BoxInputs)
            Shared.Hotkeys.BoxInputs.Raise(id, down);
            if (down && Named != null && BoxLayout.ControlOf(id) is { Kind: not ControlKind.Button } c && Active() is { } p) Named(p.NameOf(c, id));
            events.Enqueue((id, down));
            wake.Set();
        };
        Link.Changed += () => { lock (gate) reload = true; wake.Set(); };
        gameWatch = Shared.RunningPrograms.Watch(OnPrograms);
        thread = new Thread(Run) { IsBackground = true, Name = "DaisysApp-ButtonBox-Engine", Priority = ThreadPriority.AboveNormal };
        thread.Start();
    }

    /// <summary>Does an action once, as a short press (a knob function), unless off or paused.</summary>
    public void Fire(J2KAction action)
    {
        fires.Enqueue(action);
        wake.Set();
    }

    /// <summary>Lit in the tab: held, or a knob turned in the last moment.</summary>
    public bool IsLit(string id) => lit.TryGetValue(id, out long at) && (!BoxLayout.IsTurn(id) || Environment.TickCount64 - at < 400);

    /// <summary>A knob's clicks turned so far (right +1, left -1; "Knob3"), for its pointer in the tab.</summary>
    public int Detents(string knobId) => detents.TryGetValue(knobId, out int n) ? n : 0;

    /// <summary>(4.34.0i) The knob's pointer in the tab back to the top (Reset Position: the real knob turned to its
    /// 0 first).</summary>
    public void ResetDetents(string knobId)
    {
        detents.TryRemove(knobId, out _);
        detentsDirty = true;
        SaveDetents();
    }

    // on the UI thread: each knob's clicks, 0-11 (a turn round is 12), into ButtonBox.json
    private void SaveDetents()
    {
        if (!detentsDirty) return;
        detentsDirty = false;
        settings.KnobDetents = detents.Where(kv => kv.Value % 12 != 0).ToDictionary(kv => kv.Key, kv => (kv.Value % 12 + 12) % 12);
        settings.Save();
    }

    /// <summary>The input pressed last since <paramref name="since"/> (to select it in the tab), or null.</summary>
    public string? PressedSince(long since) => lit.Where(kv => kv.Value > since).OrderByDescending(kv => kv.Value).Select(kv => kv.Key).FirstOrDefault();

    public void SetProfiles(IEnumerable<BoxProfile> list)
    {
        var copy = list.Select(p => p.Clone()).ToList();
        lock (gate) { profiles = copy; reload = true; }
        Shared.RunningPrograms.Recheck(gameWatch);
        wake.Set();
    }

    /// <summary>The chosen profile changed, or on / off.</summary>
    public void Refresh() { lock (gate) reload = true; wake.Set(); }

    /// <summary>Nothing is sent while the tab is in front (its inputs only light up, to find them), or a key is being picked.</summary>
    public void Pause() { Interlocked.Increment(ref paused); Refresh(); }
    public void Resume() { Interlocked.Decrement(ref paused); Refresh(); }

    private BoxProfile? Active()
    {
        lock (gate) return profiles.FirstOrDefault(p => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase)) ?? profiles.FirstOrDefault();
    }

    /// <summary>The joystick buttons of the profile in use, for the box.</summary>
    private IReadOnlyList<string> MapLines()
    {
        // the screen's brightness, on or off (2.4); which way the switches and knobs read is the box's own (2.5)
        var lines = new List<string> { $"bright {settings.Brightness}",
            settings.ScreenOff ? "screen off" : "screen on", "map clear" };
        // the System profile: nothing (it's the box's own); a checking page: nothing either (4.34.0p)
        if (!checking && Active() is { IsSystem: false } p)
            foreach (var (id, a) in p.Inputs)
                // (an input linked to another module's shortcut is that's alone: no joystick button)
                if (a.Kind == ActionKind.Joystick && !a.IsEmpty && !Shared.Hotkeys.BoxInputs.Linked(id)) lines.Add($"map {id} {a.Joystick ?? 1} {a.JoyButton}");
        lines.Add("map end");
        return lines;
    }

    /// <summary>One of the box's commands (<see cref="Commands"/>): the touchscreen's next or previous page, the screen
    /// brighter, dimmer, off or on.</summary>
    private void Command(string name)
    {
        if (name.StartsWith(BoxProfile.ShowCommand, StringComparison.Ordinal))
        {
            string id = name[BoxProfile.ShowCommand.Length..];
            Post(() => ShowScreen?.Invoke(id));
            return;
        }
        switch (name)
        {
            case ":nextpage": Post(() => PageStep?.Invoke(1)); return;
            case ":prevpage": Post(() => PageStep?.Invoke(-1)); return;
            // (5 a step since 4.33.0b, a knob's click: 15 before)
            case ":brighter": settings.Brightness = Math.Min(100, settings.Brightness + 5); settings.ScreenOff = false; break;
            case ":dimmer": settings.Brightness = Math.Max(5, settings.Brightness - 5); settings.ScreenOff = false; break;
            case ":screen": settings.ScreenOff = !settings.ScreenOff; break;
            // (4.33.0f) the knob's: sent by KnobSync once Commanded is raised
            case ":knobbrighter" or ":knobdimmer" or ":knobscreen":
                if (name == ":knobscreen") settings.KnobScreenOff = !settings.KnobScreenOff;
                else
                {
                    settings.KnobBrightness = Math.Clamp(settings.KnobBrightness + (name == ":knobbrighter" ? 5 : -5), 5, 100);
                    settings.KnobScreenOff = false;
                }
                Post(() => { settings.Save(); Commanded?.Invoke(name); });
                return;
            default: return;
        }
        Link.Send(new[] { $"bright {settings.Brightness}", settings.ScreenOff ? "screen off" : "screen on" });
        Post(() => { settings.Save(); Commanded?.Invoke(name); });
    }

    private void OnPrograms(Shared.RunningPrograms.Snapshot running)
    {
        if (!settings.AutoSwitch) return;
        List<BoxProfile> all;
        lock (gate) all = profiles;
        string? game = running.FirstRunning(all.Where(p => p.Programs.Count > 0).Select(p => (p.Name, (IEnumerable<string>)p.Programs)));
        lock (gate) seenGame = game;
        wake.Set();
    }

    private void Run()
    {
        IDisposable? fast = null;
        long last = Environment.TickCount64;
        while (!stopping)
        {
            bool busy = runner.Busy || turns.Count > 0 || pulses.Count > 0 || runs.Values.Any(r => r.Down);
            // 1 ms timer resolution only while something's going on
            if (busy && fast == null) fast = Shared.Win32.HighResTimer.Hold();
            else if (!busy && fast != null) { fast.Dispose(); fast = null; }
            wake.WaitOne(busy ? TickMs : 1000);
            long now = Environment.TickCount64;
            double dt = (now - last) / 1000.0;
            last = now;
            try { Step(now, dt); }
            catch (Exception ex) { Logging.ErrorLog.Write("ButtonBox", ex); }
        }
        runner.ReleaseAll();
        fast?.Dispose();
    }

    private void Step(long now, double dt)
    {
        string? pick = null;
        lock (gate)
        {
            if (seenGame != lastGame)
            {
                lastGame = seenGame;
                if (seenGame != null) pick = gamePicked = seenGame;
                // (4.35.1a) its game stopped: System, unless the profile was changed by hand since
                else if (gamePicked != null && settings.SystemWhenGameStops && gamePicked.Equals(settings.Active, StringComparison.OrdinalIgnoreCase))
                    pick = BoxProfileStore.SystemName;
                if (seenGame == null) gamePicked = null;
            }
            if (switchTo != null) { pick = switchTo; switchTo = null; gamePicked = null; }
        }
        if (pick != null && !pick.Equals(settings.Active, StringComparison.OrdinalIgnoreCase))
        {
            log.Info($"Profile: {pick}");
            settings.Active = pick;
            Post(() => { settings.Save(); ActiveChanged?.Invoke(); });
            reload = true;
        }
        if (reload)
        {
            reload = false;
            runner.ReleaseAll();
            turns.Clear();
            pulses.Clear();
            var p = Active();
            // (4.34.0y) links to other modules' shortcuts are per profile (Core 0.79): this one's act
            Shared.Hotkeys.BoxInputs.Profile = p?.Name;
            bool paused = Volatile.Read(ref this.paused) != 0, on = settings.Enabled && !paused;
            // the System profile: the box's own commands even while the tab is in front (they send nothing to other
            // programs); a page with an inputs widget showing: nothing (it's for checking the box; 4.34.0p)
            bool system = p is { IsSystem: true };
            // (4.35.1q) the screen's commands always (the push buttons' screens were never stopped)
            bool Runs(J2KAction a) => IsScreenCommand(a) || settings.Enabled && !checking
                && (system ? !paused || a.Kind == ActionKind.Profile && a.Profile is { Length: > 0 } c && c[0] == ':' : on);
            runs = p == null ? new()
                : p.Inputs.Where(i => i.Value.Kind != ActionKind.Joystick && !i.Value.IsEmpty && Runs(i.Value))
                    .ToDictionary(i => i.Key, i => new ActionRunner.Input { Action = i.Value });
            Link.Send(MapLines());
        }

        while (events.TryDequeue(out var e))
        {
            // linked to another module's shortcut: that does it instead
            if (!runs.TryGetValue(e.Id, out var r) || Shared.Hotkeys.BoxInputs.Linked(e.Id)) continue;
            if (BoxLayout.IsTurn(e.Id))
            {
                if (!e.Down) continue;
                if (!turns.TryGetValue(e.Id, out var t)) turns[e.Id] = t = new Turn();
                t.Pending++;
            }
            else runner.Step(r, e.Down ? 1 : 0, now, dt);
        }

        // a knob's detents: each a press of PulseMs, then a step let go before the next
        foreach (var (id, t) in turns.ToList())
        {
            var r = runs[id];
            if (r.Down)
            {
                if (now >= t.Until) runner.Step(r, 0, now, dt);
            }
            else if (t.Pending > 0)
            {
                t.Pending--;
                t.Until = now + PulseMs;
                runner.Step(r, 1, now, dt);
            }
            else turns.Remove(id);
        }

        // the knob's functions (sent only while on, and not while the tab is in front)
        bool sending = settings.Enabled && Volatile.Read(ref paused) == 0;
        while (fires.TryDequeue(out var a))
        {
            if (!sending || a.IsEmpty || a.Kind == ActionKind.Joystick) continue;
            var r = new ActionRunner.Input { Action = a };
            runner.Step(r, 1, now, dt);
            pulses.Add((r, now + PulseMs));
        }
        for (int i = 0; i < pulses.Count; i++)
            if (now >= pulses[i].Until) { runner.Step(pulses[i].Input, 0, now, dt); pulses.RemoveAt(i--); }

        // held: repeats, long presses, macros over and over, the mouse
        foreach (var (id, r) in runs)
            if (r.Down && !BoxLayout.IsTurn(id)) runner.Step(r, 1, now, dt);
        runner.Flush(now);
    }

    private void Post(Action a)
    {
        if (ui != null) ui.Post(_ => a(), null); else a();
    }

    public void Dispose()
    {
        stopping = true;
        gameWatch.Dispose();
        wake.Set();
        thread.Join(500);
        detentSave.Dispose();
        SaveDetents();
        Link.Dispose();
    }
}
