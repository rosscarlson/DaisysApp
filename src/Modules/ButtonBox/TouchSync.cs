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

    /// <summary>The page showing on the box (as far as it's known).</summary>
    public int Shown { get; private set; }

    /// <summary>A button's action to do.</summary>
    public event Action<J2KAction>? Run;

    /// <summary>The page showing changed (touched on the box).</summary>
    public event Action? ShownChanged;

    /// <summary>The widget page showing, drawn live.</summary>
    public readonly LiveScreen Live;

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
            Show(page);
            ShownChanged?.Invoke();
            return;
        }
        if (!inUse.IsSystem) return;
        if (id == "Knob8Press" && Shown is 1 or 2)
        {
            int n = Shown == 1 ? lastSwitch : lastKnob;
            if (n < 1) return;
            log.Info($"Touchscreen: {(Shown == 1 ? "switch" : "knob")} {n} inverted");
            link.Send(new[] { (Shown == 1 ? "tinv " : "kinv ") + n });  // the box answers "flips"
            return;
        }
        // "Toggle3Up", "Knob5Left"
        if (id.StartsWith("Toggle", StringComparison.Ordinal) && id.Length > 6 && char.IsDigit(id[6])) lastSwitch = id[6] - '0';
        else if (id.StartsWith("Knob", StringComparison.Ordinal) && id.Length > 4 && char.IsDigit(id[4])) lastKnob = id[4] - '0';
    }

    private readonly SynchronizationContext? ui = SynchronizationContext.Current;

    private int Count => inUse == null ? 0 : inUse.IsSystem ? TouchPage.SystemPages.Length : BoxProfile.PageCount;

    /// <summary>The profiles, the one in use, or what's on a page changed.</summary>
    public void Update(IEnumerable<BoxProfile> profiles)
    {
        inUse = profiles.FirstOrDefault(p => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase)) ?? profiles.FirstOrDefault();
        Push();
    }

    /// <summary>The System profile's page i as it is now (for the tab), or null (a widget page: <see cref="Live"/>'s).</summary>
    public TouchPicture? Picture(int i) => inUse is { IsSystem: true } && i >= 0 && i < Count ? Draw(i).Picture : null;

    /// <summary>Shows page i on the box (the one being changed in the tab).</summary>
    public void Show(int i)
    {
        if (i < 0 || i >= Count) return;
        Shown = i;
        if (link.Port != null && sentShown != i) { link.Send(new[] { $"tshow {i}" }); sentShown = i; }
        SetLive();
    }

    private void SetLive()
    {
        if (inUse is { IsSystem: false } p) { p.Normalize(); Live.Set(p.Screens[Math.Clamp(Shown, 0, p.Screens.Count - 1)], Shown); }
        else Live.Set(null, 0);
    }

    /// <summary>The next (1) or previous (-1) page, round from the last to the first.</summary>
    public void Step(int by)
    {
        if (Count < 2) return;
        Show(((Shown + by) % Count + Count) % Count);
        ShownChanged?.Invoke();
    }

    private (string Key, TouchPicture Picture) Draw(int i)
    {
        var p = inUse!;
        var strip = string.Join('|', TouchPage.PageNames(p));
        string key = $"system {i} {invSwitches} {invKnobs}\n{strip}";
        if (drawn.TryGetValue(i, out var d) && d.Key == key) return d;
        return drawn[i] = (key, TouchPage.Status(p, i, invSwitches, invKnobs));
    }

    private void Push()
    {
        if (inUse != null && shownFor != inUse.Name && link.Port == null) { Shown = 0; }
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
            if (!inUse.IsSystem)
            {
                // a widget page: the live screen sends its pixels; its zones (the System page's lights) cleared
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
        if (shownFor != inUse.Name) { shownFor = inUse.Name; Shown = 0; }
        if (Shown >= Count) Shown = 0;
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
