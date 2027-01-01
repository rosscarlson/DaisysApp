using System.Text.Json;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// Keeps the box's screen as the profile in use is: its pages of widgets, live (since 4.33.0a, <see cref="Live"/>: only
/// the page showing is drawn; every profile's, the System one's too since 4.34.0p, its pages of inputs now widgets). A
/// profile coming into use shows the screen it showed last (4.34.0z: kept in settings.ShownPages). Since 4.35.1q the
/// screens are one list (<see cref="BoxProfile.Pages"/>): a Show screen binding jumps to one (<see cref="Jump"/>), Next /
/// Previous screen and a swipe on the round knob step from there (<see cref="Step"/>). On the UI thread.
/// </summary>
internal sealed class TouchSync
{
    private static readonly Logging.Logger log = Logging.Log.Here;

    private readonly ButtonBoxSettings settings;
    private readonly BoxLink link;
    private readonly Dictionary<int, string> sent = new();
    private BoxProfile? inUse;
    private int sentCount = -1, sentFor = -1, sentShown = -1;
    private string? shownFor;

    /// <summary>The screen showing on the box (as far as it's known): its place in the profile's list.</summary>
    public int Shown { get; private set; }

    // (4.35.1q) the Show screen binding used last and when, if nothing's moved the screen since: pressed again, the next
    // screen (as a push button's next page did); twice within DoublePressMs, its own again
    private string? jumpedTo;
    private long jumpedAt;
    private const int DoublePressMs = 400;

    /// <summary>A button's action to do.</summary>
    public event Action<J2KAction>? Run;

    /// <summary>The page showing changed (touched on the box).</summary>
    public event Action? ShownChanged;

    /// <summary>The widget page showing, drawn live.</summary>
    public readonly LiveScreen Live;

    /// <summary>(4.34.0p) The page showing has an inputs widget (<see cref="BoxInputsWidget"/>): it's for checking the box,
    /// so its inputs only light it (the System profile's pages 2–4 before), or not.</summary>
    public event Action<bool>? CheckingChanged;
    private bool? checking;

    /// <summary>(4.34.0p) The inputs widgets on the page showing (their ids; empty: none).</summary>
    private string[] checks = Array.Empty<string>();

    public bool Checking => checks.Length > 0;

    public TouchSync(ButtonBoxSettings settings, BoxLink link)
    {
        this.settings = settings;
        this.link = link;
        Live = new LiveScreen(link);
        link.Changed += Push;
        link.Line += Received;
        // on a switches' or knobs' checking page, knob 8 pressed inverts the switch or knob used last (from the link's
        // thread)
        link.Input += (id, down) =>
        {
            if (!down) { Live.Poke(); return; }
            downAt[id] = Environment.TickCount64;
            Live.Poke();
            void Go() => Pressed(id);
            if (ui != null) ui.Post(_ => Go(), null); else Go();
        };
    }

    /// <summary>Which of the box's switches or knobs it reads the other way changed (from an inputs widget's page).</summary>
    public event Action? FlipsChanged;

    // the switch (1–8) and knob used last on a checking page, to invert with knob 8's press (the one used last of the
    // two when the page has both widgets); the ones the box reads the other way (its "flips", firmware 2.5: the box keeps them)
    private int lastSwitch, lastKnob, invSwitches, invKnobs;
    private bool switchLast;

    private void Pressed(string id)
    {
        if (inUse == null) return;
        Describe(id);
        if (!Checking) return;
        // (4.34.0p) a Switches or Knobs widget showing: knob 8's press inverts the switch or knob used last
        bool sw = checks.Contains("switches"), kn = checks.Contains("knobs");
        if (id == "Knob8Press" && (sw || kn))
        {
            bool isSwitch = sw && (!kn || switchLast);
            int n = isSwitch ? lastSwitch : lastKnob;
            if (n < 1) return;
            log.Info($"Touchscreen: {(isSwitch ? "switch" : "knob")} {n} inverted");
            link.Send(new[] { (isSwitch ? "tinv " : "kinv ") + n });  // the box answers "flips"
            return;
        }
        // "Toggle3Up", "Knob5Left"
        if (id.StartsWith("Toggle", StringComparison.Ordinal) && id.Length > 6 && char.IsDigit(id[6])) { lastSwitch = id[6] - '0'; switchLast = true; }
        else if (id.StartsWith("Knob", StringComparison.Ordinal) && id.Length > 4 && char.IsDigit(id[4])) { lastKnob = id[4] - '0'; switchLast = false; }
    }

    // when each input was last pressed (from the link's thread): a box command done is said with its input's Description
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> downAt = new();

    /// <summary>(4.33.0b) What's being pressed, at the header's right: its link's name, or its binding's Description
    /// (none: nothing); a box command's once it's done (<see cref="Commanded"/>).</summary>
    private void Describe(string id)
    {
        if (inUse == null) return;
        if (Shared.Hotkeys.BoxInputs.Linked(id))
        {
            // (4.34.0w) the words set for it in the profile, else the shortcut's (with its target)
            if (inUse.LinkNames.TryGetValue(id, out var mine) && !string.IsNullOrWhiteSpace(mine)) Live.Say(mine);
            else if (Shared.Hotkeys.BoxInputs.LinksOf(id).FirstOrDefault() is { } h)
                Live.Say(h.Spec.Target is { } t ? $"{t} · {h.Spec.Name}" : h.Spec.Name);
            return;
        }
        if (Checking) return;
        if (!inUse.Inputs.TryGetValue(id, out var a) || a.IsEmpty) return;
        // a box command: said once it's done (Commanded), with the brightness it left
        if (a.Kind == ActionKind.Profile && a.Profile is { Length: > 0 } c && c[0] == ':') return;
        Live.Say(a.Description);
    }

    /// <summary>One of the box's commands was done (from <see cref="BoxEngine.Commanded"/>, on the UI thread): the
    /// brightness to the screen, and said with the pressed input's Description.</summary>
    public void Commanded(string name)
    {
        Live.Brightness = settings.Brightness;
        Live.ScreenOff = settings.ScreenOff;
        Live.KnobBrightness = settings.KnobBrightness;
        Live.KnobScreenOff = settings.KnobScreenOff;
        if (inUse == null || Checking) return;
        // the input set to it that was pressed last (a press in the last 2 s)
        var said = inUse.Inputs.Where(kv => kv.Value.Kind == ActionKind.Profile && kv.Value.Profile == name && !Shared.Hotkeys.BoxInputs.Linked(kv.Key))
            .Select(kv => (At: downAt.TryGetValue(kv.Key, out long t) ? t : 0, kv.Value.Description))
            .Where(x => Environment.TickCount64 - x.At < 2000).OrderByDescending(x => x.At).Select(x => x.Description).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(said)) return;
        Live.Say(name switch
        {
            ":brighter" or ":dimmer" => $"{said} {settings.Brightness}%",
            ":screen" => $"{said} {(settings.ScreenOff ? T("off") : T("on"))}",
            ":knobbrighter" or ":knobdimmer" => $"{said} {settings.KnobBrightness}%",
            ":knobscreen" => $"{said} {(settings.KnobScreenOff ? T("off") : T("on"))}",
            _ => said,
        });
    }

    private readonly SynchronizationContext? ui = SynchronizationContext.Current;

    /// <summary>The box's 4 pictures (DA draws the screen showing into the first).</summary>
    private int Count => inUse == null ? 0 : BoxProfile.PageCount;

    /// <summary>(4.35.1q) The profile in use's screens.</summary>
    private int Screens => inUse?.Normalize().Pages.Count ?? 0;

    /// <summary>The profiles, the one in use, or what's on a page changed.</summary>
    public void Update(IEnumerable<BoxProfile> profiles)
    {
        inUse = profiles.FirstOrDefault(p => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase)) ?? profiles.FirstOrDefault();
        Push();
    }

    /// <summary>Shows screen i on the box (the one being changed in the tab, or moved to).</summary>
    public void Show(int i)
    {
        if (i < 0 || i >= Screens) return;
        if (i != Shown) jumpedTo = null;
        Shown = i;
        if (link.Port != null && sentShown != 0) { link.Send(new[] { "tshow 0" }); sentShown = 0; }
        SetLive();
        Remember();
    }

    /// <summary>(4.35.1q) A Show screen binding: that screen (by its id); pressed again, the next one; twice quickly, its
    /// own again.</summary>
    public void Jump(string id)
    {
        if (inUse == null) return;
        int i = inUse.Normalize().Pages.FindIndex(s => s.Id == id);
        if (i < 0) return;
        long now = Environment.TickCount64;
        bool again = jumpedTo == id && now - jumpedAt >= DoublePressMs;
        if (again) i = (Shown + 1) % Screens;
        Show(i);
        jumpedTo = id;
        jumpedAt = now;
        log.Debug(() => $"Touchscreen: screen {Shown + 1}");
        ShownChanged?.Invoke();
    }

    /// <summary>(4.34.0z) The page the profile in use showed last (its first if none, or it's gone).</summary>
    private void Restore()
    {
        Shown = 0;
        jumpedTo = null;
        // (4.35.1q: its place in the list; before, a push button and its page)
        if (inUse == null || !settings.ShownPages.TryGetValue(inUse.Name, out var at) || at is not { Length: > 0 }) return;
        if (at[0] < 0 || at[0] >= Screens) return;
        Shown = at[0];
    }

    /// <summary>(4.34.0z) Keeps the page showing as the profile in use's (saved when it changed).</summary>
    private void Remember()
    {
        if (inUse == null) return;
        if (settings.ShownPages.TryGetValue(inUse.Name, out var at) && at is { Length: 2 } && at[0] == Shown && at[1] == -1) return;
        settings.ShownPages[inUse.Name] = new[] { Shown, -1 };
        try { settings.Save(); }
        catch (Exception ex) { Logging.ErrorLog.Write("ButtonBox", ex); }
    }

    /// <summary>(4.34.0zd) An input's words among the live screen's names: "§" + its id.</summary>
    public const string DisplayKey = "§";

    /// <summary>(4.34.0zd) Another module's shortcut linked or unlinked: the Bindings widget's words again.</summary>
    public void Refresh() => SetLive();

    private void SetLive()
    {
        Live.Brightness = settings.Brightness;
        Live.ScreenOff = settings.ScreenOff;
        Live.KnobBrightness = settings.KnobBrightness;
        Live.KnobScreenOff = settings.KnobScreenOff;
        Live.FlipSwitches = invSwitches;
        Live.FlipKnobs = invKnobs;
        if (inUse is { } p)
        {
            p.Normalize();
            int i = Shown = Math.Clamp(Shown, 0, p.Pages.Count - 1);
            var page = p.Pages[i];
            checks = page.Widgets.Select(w => w.Kind).Where(k => BoxInputsWidget.Ids.Contains(k)).Distinct().ToArray();
            // (4.34.0zd) with each input's words for the Bindings widget ("§Knob1Left": its Description or link's)
            var names = new Dictionary<string, string>(p.Names);
            foreach (var input in BoxLayout.Inputs) names[DisplayKey + input.Id] = Binding.Display(p, input);
            Live.Set(page, 0, p.ScreenName(i), names);
        }
        else { checks = Array.Empty<string>(); Live.Set(null, 0); }
        // what turns the brightness: the first input set to Screen brighter, in the profile (or System's Tools page)
        Live.BrightnessBy = inUse?.Inputs.Where(kv => kv.Value is { Kind: ActionKind.Profile, Profile: ":brighter" })
            .Select(kv => BoxLayout.ControlOf(kv.Key)?.Name).FirstOrDefault(n => n != null);
        Live.KnobBrightnessBy = inUse?.Inputs.Where(kv => kv.Value is { Kind: ActionKind.Profile, Profile: ":knobbrighter" })
            .Select(kv => BoxLayout.ControlOf(kv.Key)?.Name).FirstOrDefault(n => n != null);
        if (checking != Checking) { checking = Checking; CheckingChanged?.Invoke(Checking); }
    }

    /// <summary>The next (1) or previous (-1) screen in the list, round from the last to the first: Next / Previous
    /// screen, and a swipe across the round knob (4.35.1q).</summary>
    public void Step(int by)
    {
        int n = Screens;
        if (n < 2) return;
        Show(((Shown + by) % n + n) % n);
        ShownChanged?.Invoke();
    }

    private void Push()
    {
        // a profile coming into use with no box: its first page (once: before 4.33.0c every save went back to it)
        if (inUse != null && shownFor != inUse.Name && link.Port == null) { shownFor = inUse.Name; Restore(); }
        SetLive();
        if (link.Port == null || inUse == null) return;
        if (sentFor != link.Connection)
        {
            sent.Clear();
            sentCount = sentShown = -1;
            shownFor = null;
            sentFor = link.Connection;
            link.Send(new[] { "flips" });
        }
        if (sentCount != Count) { link.Send(new[] { $"tpages {Count}" }); sentCount = Count; }
        for (int i = 0; i < Count; i++)
        {
            // every page is widgets: the live screen sends its pixels; its zones (the old System pages' lights) cleared
            if (sent.TryGetValue(i, out var was) && was == "live") continue;
            link.Send(new[] { $"tzones {i}" });
            sent[i] = "live";
        }
        // a profile coming into use (or a new connection): the page it showed last (4.34.0z; its first before)
        if (shownFor != inUse.Name) { shownFor = inUse.Name; Restore(); }
        if (Shown >= Screens) Shown = 0;
        if (sentShown != 0) { link.Send(new[] { "tshow 0" }); sentShown = 0; }
        SetLive();
    }

    private void Received(string line)
    {
        var f = line.Split(' ');
        if (f[0] == "flips" && f.Length > 2 && int.TryParse(f[1], out int ts) && int.TryParse(f[2], out int ks))
        {
            void Set()
            {
                if (ts == invSwitches && ks == invKnobs) return;
                invSwitches = ts;
                invKnobs = ks;
                Push();
                FlipsChanged?.Invoke();
            }
            if (ui != null) ui.Post(_ => Set(), null); else Set();
        }
        else if (f[0] == "tap" && f.Length > 2 && int.TryParse(f[2], out int cell)
            && inUse is { IsSystem: false } && Shown < inUse.Pages.Count && inUse.Pages[Shown].Buttons.TryGetValue(cell, out var b))
        {
            log.Info($"Touchscreen: {b.Name}");
            if (b.Action is { IsEmpty: false } a) Run?.Invoke(a);
        }
    }
}
