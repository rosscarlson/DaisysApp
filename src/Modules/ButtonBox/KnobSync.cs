using System.IO;
using System.Net.Http;
using System.Windows.Media.Imaging;
using DaisysApp.Shared.Network;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// Keeps the round knob as the profiles are: its home pages (the profiles marked On the knob, in their order, the one in
/// use shown as such) and the profile in use's function pages, each drawn (<see cref="KnobPage"/>) only when what's on
/// it changed and sent only then (all of them on connecting). The profile in use changing (here, a game, or the knob)
/// shows its functions on the knob (or the profiles, when it has none). What's done on the knob comes back: a page
/// picked → that profile in use; a function pressed or turned → its action. Also updates the knob's firmware over WiFi
/// (the one in the module's Firmware folder). On the UI thread.
/// </summary>
internal sealed class KnobSync : IDisposable
{
    /// <summary>The firmware in the module's folder (<c>Firmware\knob.bin</c>, the ButtonBox repo's <c>firmware/knob</c>).</summary>
    public const string BundledFirmware = "2.1";

    private static readonly Logging.Logger log = Logging.Log.Here;

    private readonly ButtonBoxSettings settings;
    private readonly Dictionary<string, (string Key, BitmapSource Picture, byte[] Runs)> drawn = new();
    private readonly Dictionary<string, string> sent = new();
    private List<BoxProfile> pages = new();
    private BoxProfile? inUse;
    private int sentCount = -1, sentFns = -1, sentShow = -2, sentFor, sentDir;
    private string? sentLight;
    private string? modeFor;

    public readonly KnobLink Link;

    /// <summary>A profile picked on the knob (its name).</summary>
    public event Action<string>? Picked;

    /// <summary>(4.34.0zf, firmware 2.0) The page the real knob shows, turned to but not picked yet: (false, i) a
    /// profile's, (true, i) a function's; null: not known (an older firmware, not connected).</summary>
    public (bool Fn, int Page)? Showing { get; private set; }

    /// <summary>(4.34.0zf) <see cref="Showing"/> changed (on the UI thread).</summary>
    public event Action? ShowingChanged;

    /// <summary>(4.34.0zf) The picture of the page the real knob shows now, or null (not known: the tab shows the
    /// profile in use's).</summary>
    public BitmapSource? ShowingPicture() => Showing is not { } s ? null
        : s.Fn ? FunctionPicture(s.Page)
        : s.Page >= 0 && s.Page < pages.Count ? Picture(pages[s.Page]) : null;

    /// <summary>A function's action to do (a press, or a click of a dial's turn).</summary>
    public event Action<J2KAction>? Run;

    /// <summary>(firmware 2.1) A swipe across the knob's screen: 1 (left: the next of the box's screens) or -1 (right:
    /// the one before), on the UI thread.</summary>
    public event Action<int>? Swiped;

    public KnobSync(ButtonBoxSettings settings)
    {
        this.settings = settings;
        Link = new KnobLink(settings.KnobOnNetwork ? settings.KnobHost : null, settings.KnobPort);
        Link.Changed += Push;
        Link.Changed += () => { if (Link.Firmware == null && Showing != null) { Showing = null; ShowingChanged?.Invoke(); } };
        Link.Received += Received;
    }

    private List<KnobFunction> Functions => inUse?.KnobFunctions ?? new();

    /// <summary>Settings changed (which way it turns): sent again.</summary>
    public void Resend() => Push();

    /// <summary>(4.34.0g; 4.34.0h: drawn here) What was just pressed on the box, by its name: the knob fades it in over
    /// the page's icon for 3 seconds (firmware 1.9 on: "nimg"; an older one would answer it as a command). Drawn on
    /// the UI thread, each name once.</summary>
    public void ShowName(string name)
    {
        if (!Version.TryParse(Link.Firmware, out var v) || v < new Version(1, 9) || string.IsNullOrWhiteSpace(name)) return;
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (!names.TryGetValue(name, out var runs)) names[name] = runs = KnobPage.NameRuns(name.Trim());
            Link.Send(System.Text.Encoding.ASCII.GetBytes($"nimg {runs.Length}\n").Concat(runs).ToArray());
        });
    }
    private readonly Dictionary<string, byte[]> names = new();

    /// <summary>The profiles (in order), the one in use, or what's on a page changed.</summary>
    public void Update(IEnumerable<BoxProfile> profiles)
    {
        var all = profiles.ToList();
        pages = all;
        inUse = all.FirstOrDefault(IsInUse);
        Push();
    }

    /// <summary>A profile's home page as it is now (for the tab), or null when it isn't on the knob.</summary>
    public BitmapSource? Picture(BoxProfile p)
    {
        int i = pages.IndexOf(p);
        return i < 0 ? null : Draw("p" + i).Picture;
    }

    /// <summary>A function page of the profile in use as it is now (for the tab).</summary>
    public BitmapSource? FunctionPicture(int i) => i >= 0 && i < Functions.Count ? Draw("f" + i).Picture : null;

    private bool IsInUse(BoxProfile p) => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase);

    /// <summary>Page "p3" (home) or "f1" (a function), drawn again only when what's on it changed.</summary>
    private (string Key, BitmapSource Picture, byte[] Runs) Draw(string id)
    {
        int i = int.Parse(id[1..]);
        string key;
        Func<BitmapSource> render;
        if (id[0] == 'p')
        {
            var p = pages[i];
            bool used = IsInUse(p);
            key = $"{p.Name}\n{p.KnobIcon}\n{i}/{pages.Count}\n{used}";
            render = () => KnobPage.Render(p, i, pages.Count, used);
        }
        else
        {
            var p = inUse!;
            var f = Functions[i];
            key = $"{p.Name}\n{f.Name}\n{f.Icon}\n{f.Dial}\n{i}/{Functions.Count}";
            render = () => KnobPage.RenderFunction(p, f, i, Functions.Count);
        }
        if (drawn.TryGetValue(id, out var d) && d.Key == key) return d;
        var picture = render();
        return drawn[id] = (key, picture, KnobPage.Runs(picture));
    }

    private void Push()
    {
        if (Link.Firmware == null) return;
        if (sentFor != Link.Connection)
        {
            // a new connection: every page again
            sent.Clear();
            sentCount = sentFns = -1;
            sentDir = 0;
            sentLight = null;
            sentShow = -2;
            modeFor = null;
            sentFor = Link.Connection;
        }
        // which way turning goes (firmware 1.3 on; older ones ignore it)
        int dir = settings.KnobReverse ? -1 : 1;
        if (sentDir != dir) { Link.Send($"dir {dir}"); sentDir = dir; }
        // (4.33.0f) its backlight and whether it's off (firmware 1.7 on: an older one would answer them as commands)
        string light = $"{settings.KnobBrightness} {settings.KnobScreenOff}";
        if (sentLight != light && Version.TryParse(Link.Firmware, out var v) && v >= new Version(1, 7))
        {
            Link.Send($"bright {settings.KnobBrightness}");
            Link.Send(settings.KnobScreenOff ? "screen off" : "screen on");
            sentLight = light;
        }
        if (sentCount != pages.Count) { Link.Send($"pages {pages.Count}"); sentCount = pages.Count; }
        for (int i = 0; i < pages.Count; i++) Send("p" + i, $"img {i}");
        if (sentFns != Functions.Count) { Link.Send($"fpages {Functions.Count}"); sentFns = Functions.Count; }
        for (int i = 0; i < Functions.Count; i++) Send("f" + i, $"fimg {i} {(Functions[i].Dial ? 1 : 0)}");
        int show = pages.FindIndex(IsInUse);
        if (show != sentShow) { Link.Send($"show {show}"); sentShow = show; }
        // a profile coming into use: its functions (or the profiles, when it has none)
        string now = inUse?.Name ?? "";
        if (modeFor != now)
        {
            Link.Send(Functions.Count > 0 ? "mode fn" : "mode home");
            modeFor = now;
        }
    }

    private void Send(string id, string head)
    {
        var d = Draw(id);
        if (sent.TryGetValue(id, out var k) && k == d.Key) return;
        Link.Send(System.Text.Encoding.ASCII.GetBytes($"{head} {d.Runs.Length}\n").Concat(d.Runs).ToArray());
        sent[id] = d.Key;
    }

    private void Received(string line)
    {
        var f = line.Split(' ');
        int i = f.Length > 1 && int.TryParse(f[1], out int n) ? n : -1;
        switch (f[0])
        {
            case "pick" when i >= 0 && i < pages.Count:
                log.Info($"Knob: {pages[i].Name}");
                // (the same profile again: its functions again)
                if (IsInUse(pages[i])) { modeFor = null; Push(); }
                Picked?.Invoke(pages[i].Name);
                break;
            // (firmware 2.0) turned to a page: the tab's knob shows it too (nothing's picked until it's pressed)
            case "showing" when f.Length > 2 && int.TryParse(f[2], out int page):
                var now = (f[1] == "1", page);
                if (Showing != now) { Showing = now; ShowingChanged?.Invoke(); }
                break;
            case "swipe" when f.Length > 1:
                log.Info($"Knob: swipe {f[1]}");
                Swiped?.Invoke(f[1] == "left" ? 1 : -1);
                break;
            case "fn" when i >= 0 && i < Functions.Count:
                log.Info($"Knob: {Functions[i].Name}");
                if (Functions[i].Press is { } press) Run?.Invoke(press);
                break;
            case "turn" when i >= 0 && i < Functions.Count && f.Length > 2:
                log.Debug(() => $"Knob: {Functions[i].Name} {(f[2].StartsWith('-') ? "left" : "right")}");
                if ((f[2].StartsWith('-') ? Functions[i].Left : Functions[i].Right) is { } turn) Run?.Invoke(turn);
                break;
        }
    }

    /// <summary>Sends the module's knob firmware to the knob's /update (its HTTP OTA); it restarts with it.</summary>
    public async Task<string> UpdateFirmware()
    {
        string file = Path.Combine(Path.GetDirectoryName(typeof(KnobSync).Assembly.Location)!, "Firmware", "knob.bin");
        return await UpdateFirmware(await File.ReadAllBytesAsync(file), BundledFirmware);
    }

    /// <summary>(4.33.0g) Sends <paramref name="image"/> (version <paramref name="version"/>) to the knob's /update over
    /// WiFi; it restarts with it. On USB, ButtonBoxView flashes it with <see cref="EspFlasher"/> instead.</summary>
    public async Task<string> UpdateFirmware(byte[] image, string version)
    {
        if (!settings.KnobOnNetwork) return T("The knob is updated over WiFi: it's on USB");
        try
        {
            using var http = Http.Client(120);
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(image), "firmware", "firmware.bin");
            log.Info($"Updating the knob at {settings.KnobHost} to {version}");
            var r = await http.PostAsync($"http://{settings.KnobHost}/update", form);
            string text = (await r.Content.ReadAsStringAsync()).Trim();
            if (!r.IsSuccessStatusCode) throw new IOException(text);
            return F("Updated to {0}: the knob restarts", version);
        }
        catch (Exception ex)
        {
            log.Warn($"Knob update: {ex.Message}");
            return F("The update didn't go: {0}", ex.Message);
        }
    }

    public void Dispose() => Link.Dispose();
}
