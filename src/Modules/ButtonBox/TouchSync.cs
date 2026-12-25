using System.Text.Json;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// Keeps the box's screen as the profile in use is: its pages of widgets, live (since 4.33.0a, <see cref="Live"/>: only
/// the page showing is drawn), or the System profile's pages of every input (<see cref="TouchPage"/>), each drawn and
/// sent only when what's on it changed (all of them on connecting; the box keeps them until it's switched off). A
/// profile coming into use shows its first page; a push button under the screen its page (Button 2: page 2), as do
/// <see cref="Step"/> (Next / Previous page). On the UI thread.
/// </summary>
internal sealed class TouchSync
{
    private static readonly Logging.Logger log = Logging.Log.Here;

    private readonly ButtonBoxSettings settings;
    private readonly BoxLink link;
    private readonly Dictionary<int, (string Key, TouchPicture Picture)> drawn = new();
    private readonly Dictionary<int, string> sent = new();
    private BoxProfile? inUse;
    private int sentCount = -1, sentFor = -1, sentShown = -1;
    private string? shownFor;

    /// <summary>The page showing on the box (as far as it's known): its push button (0–3).</summary>
    public int Shown { get; private set; }

    /// <summary>(4.33.0k) Which of that button's pages (0: its first). The box keeps one picture per button: another of
    /// its pages is drawn over it.</summary>
    public int Sub { get; private set; }

    // (4.33.0k) the last push button pressed and when: pressed twice within this, its first page
    private int lastPage = -1;
    private long lastPageAt;
    private const int DoublePressMs = 400;

    /// <summary>A button's action to do.</summary>
    public event Action<J2KAction>? Run;

    /// <summary>The page showing changed (touched on the box).</summary>
    public event Action? ShownChanged;

    /// <summary>The widget page showing, drawn live.</summary>
    public readonly LiveScreen Live;

    /// <summary>(4.33.0b) The System profile's Tools page is showing (its inputs work there only), or not.</summary>
    public event Action<bool>? ToolsShown;
    private bool? toolsShown;

    public TouchSync(ButtonBoxSettings settings, BoxLink link)
    {
        this.settings = settings;
        this.link = link;
        Live = new LiveScreen(link);
        link.Changed += Push;
        link.Line += Received;
        // the push buttons under the screen: their pages; on the System profile's switches' and knobs' pages, knob 8
        // pressed inverts the switch or knob used last (from the link's thread)
        link.Input += (id, down) =>
        {
            if (!down) return;
            downAt[id] = Environment.TickCount64;
            void Go() => Pressed(id);
            if (ui != null) ui.Post(_ => Go(), null); else Go();
        };
    }

    /// <summary>Which of the box's switches or knobs it reads the other way changed (from its System pages).</summary>
    public event Action? FlipsChanged;

    // the switch (1–8) and knob used last on the System pages, to invert with knob 8's press; the ones the box reads
    // the other way (its "flips", firmware 2.5: the box keeps them)
    private int lastSwitch, lastKnob, invSwitches, invKnobs;

    private void Pressed(string id)
    {
        if (inUse == null) return;
        if (id.Length == 7 && id.StartsWith("Button", StringComparison.Ordinal) && id[6] is >= '1' and <= '4')
        {
            int page = id[6] - '1';
            if (page >= Count) return;
            // (4.33.0k) pressed again: its next page (if there is one); twice quickly: its first
            long now = Environment.TickCount64;
            int sub = 0;
            if (page == Shown && !inUse.IsSystem)
                sub = page == lastPage && now - lastPageAt < DoublePressMs ? 0 : Math.Min(Sub + 1, inUse.PagesOf(page).Count - 1);
            lastPage = page;
            lastPageAt = now;
            Show(page, sub);
            ShownChanged?.Invoke();
            return;
        }
        Describe(id);
        if (!inUse.IsSystem) return;
        // (the switches' and knobs' pages are Buttons 3 and 4 since 4.33.0b: Tools is first)
        if (id == "Knob8Press" && Shown is 2 or 3)
        {
            int n = Shown == 2 ? lastSwitch : lastKnob;
            if (n < 1) return;
            log.Info($"Touchscreen: {(Shown == 2 ? "switch" : "knob")} {n} inverted");
            link.Send(new[] { (Shown == 2 ? "tinv " : "kinv ") + n });  // the box answers "flips"
            return;
        }
        // "Toggle3Up", "Knob5Left"
        if (id.StartsWith("Toggle", StringComparison.Ordinal) && id.Length > 6 && char.IsDigit(id[6])) lastSwitch = id[6] - '0';
        else if (id.StartsWith("Knob", StringComparison.Ordinal) && id.Length > 4 && char.IsDigit(id[4])) lastKnob = id[4] - '0';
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
            if (Shared.Hotkeys.BoxInputs.LinksOf(id).FirstOrDefault() is { } h)
                Live.Say(h.Spec.Target is { } t ? $"{t} · {h.Spec.Name}" : h.Spec.Name);
            return;
        }
        if (inUse.IsSystem && Shown != 0) return;
        if (BoxEngine.IsPageButton(id) || !inUse.Inputs.TryGetValue(id, out var a) || a.IsEmpty) return;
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
        if (inUse == null || inUse.IsSystem && Shown != 0) return;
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

    /// <summary>4 pages: a profile's, or the System profile's Tools page and its 3 of inputs.</summary>
    private int Count => inUse == null ? 0 : BoxProfile.PageCount;

    /// <summary>The profiles, the one in use, or what's on a page changed.</summary>
    public void Update(IEnumerable<BoxProfile> profiles)
    {
        inUse = profiles.FirstOrDefault(p => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase)) ?? profiles.FirstOrDefault();
        Push();
    }

    /// <summary>The System profile's page i as it is now (for the tab), or null (a widget page: <see cref="Live"/>'s).</summary>
    public TouchPicture? Picture(int i) => inUse is { IsSystem: true } && i >= 1 && i < Count ? Draw(i).Picture : null;

    /// <summary>Shows push button i's page n on the box (the one being changed in the tab).</summary>
    public void Show(int i, int n = 0)
    {
        if (i < 0 || i >= Count) return;
        Shown = i;
        Sub = Math.Max(0, n);
        if (link.Port != null && sentShown != i) { link.Send(new[] { $"tshow {i}" }); sentShown = i; }
        SetLive();
    }

    private void SetLive()
    {
        Live.Brightness = settings.Brightness;
        Live.ScreenOff = settings.ScreenOff;
        Live.KnobBrightness = settings.KnobBrightness;
        Live.KnobScreenOff = settings.KnobScreenOff;
        if (inUse is { } p && (!p.IsSystem || Shown == 0))
        {
            p.Normalize();
            int i = Math.Clamp(Shown, 0, p.Screens.Count - 1);
            Sub = Math.Clamp(Sub, 0, p.PagesOf(i).Count - 1);
            Live.Set(p.Page(i, Sub), i, TouchPage.PageName(p, i, Sub), p.Names);
        }
        else Live.Set(null, 0);
        // what turns the brightness: the first input set to Screen brighter, in the profile (or System's Tools page)
        Live.BrightnessBy = inUse?.Inputs.Where(kv => kv.Value is { Kind: ActionKind.Profile, Profile: ":brighter" })
            .Select(kv => BoxLayout.ControlOf(kv.Key)?.Name).FirstOrDefault(n => n != null);
        Live.KnobBrightnessBy = inUse?.Inputs.Where(kv => kv.Value is { Kind: ActionKind.Profile, Profile: ":knobbrighter" })
            .Select(kv => BoxLayout.ControlOf(kv.Key)?.Name).FirstOrDefault(n => n != null);
        bool tools = inUse is { IsSystem: true } && Shown == 0;
        if (toolsShown != tools) { toolsShown = tools; ToolsShown?.Invoke(tools); }
    }

    /// <summary>The next (1) or previous (-1) page (every button's pages in turn, 4.33.0k), round from the last to the first.</summary>
    public void Step(int by)
    {
        if (inUse == null) return;
        var all = Enumerable.Range(0, Count).SelectMany(b => Enumerable.Range(0, inUse.IsSystem ? 1 : inUse.PagesOf(b).Count).Select(n => (b, n))).ToList();
        if (all.Count < 2) return;
        int at = Math.Max(0, all.IndexOf((Shown, Sub)));
        var (pb, pn) = all[((at + by) % all.Count + all.Count) % all.Count];
        Show(pb, pn);
        ShownChanged?.Invoke();
    }

    /// <summary>The System profile's page i (1–3: its pages of inputs).</summary>
    private (string Key, TouchPicture Picture) Draw(int i)
    {
        var p = inUse!;
        var strip = string.Join('|', TouchPage.PageNames(p));
        string key = $"system {i} {invSwitches} {invKnobs}\n{strip}";
        if (drawn.TryGetValue(i, out var d) && d.Key == key) return d;
        return drawn[i] = (key, TouchPage.Status(p, i - 1, i, invSwitches, invKnobs));
    }

    private void Push()
    {
        // a profile coming into use with no box: its first page (once: before 4.33.0c every save went back to it)
        if (inUse != null && shownFor != inUse.Name && link.Port == null) { shownFor = inUse.Name; Shown = Sub = 0; }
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
            if (!inUse.IsSystem || i == 0)
            {
                // a widget page (the System profile's Tools page too): the live screen sends its pixels; its zones (the System page's lights) cleared
                if (sent.TryGetValue(i, out var was) && was == "live") continue;
                link.Send(new[] { $"tzones {i}" });
                sent[i] = "live";
                continue;
            }
            var (key, pic) = Draw(i);
            if (sent.TryGetValue(i, out var k) && k == key) continue;
            link.Send(TouchPage.Message($"timg {i}", pic.Normal));
            link.Send(TouchPage.Message($"tlit {i}", pic.Lit));
            link.Send(new[] { pic.ZoneLine(i) });
            Live.Forget(i);
            sent[i] = key;
        }
        // a profile coming into use (or a new connection): its first page
        if (shownFor != inUse.Name) { shownFor = inUse.Name; Shown = Sub = 0; }
        if (Shown >= Count) Shown = Sub = 0;
        if (sentShown != Shown) { link.Send(new[] { $"tshow {Shown}" }); sentShown = Shown; }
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
        else if (f[0] == "tpage" && f.Length > 1 && int.TryParse(f[1], out int page))
        {
            Shown = sentShown = page;
            Sub = 0;
            ShownChanged?.Invoke();
        }
        else if (f[0] == "tap" && f.Length > 2 && int.TryParse(f[1], out int pg) && int.TryParse(f[2], out int cell)
            && inUse is { IsSystem: false } && pg >= 0 && pg < inUse.Screens.Count && inUse.Screens[pg].Buttons.TryGetValue(cell, out var b))
        {
            log.Info($"Touchscreen: {b.Name}");
            if (b.Action is { IsEmpty: false } a) Run?.Invoke(a);
        }
    }
}
