using System.Windows.Media.Imaging;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// Keeps the round knob's pages the profiles marked On the knob, in the profiles' order, the one in use shown as such:
/// each page drawn (<see cref="KnobPage"/>) only when what's on it changed, and only the pages that changed sent (all of
/// them on connecting). A page pressed on the knob makes its profile the one in use. On the UI thread.
/// </summary>
internal sealed class KnobSync : IDisposable
{
    private readonly ButtonBoxSettings settings;
    private readonly Dictionary<int, (string Key, BitmapSource Picture, byte[] Runs)> drawn = new();
    private readonly Dictionary<int, string> sent = new();
    private List<BoxProfile> pages = new();
    private int sentCount = -1, sentShow = -2, sentFor;

    public readonly KnobLink Link;

    /// <summary>A profile picked on the knob (its name).</summary>
    public event Action<string>? Picked;

    public KnobSync(ButtonBoxSettings settings)
    {
        this.settings = settings;
        Link = new KnobLink(settings.KnobHost);
        Link.Changed += Push;
        Link.Picked += i => { if (i >= 0 && i < pages.Count) Picked?.Invoke(pages[i].Name); };
    }

    /// <summary>The profiles (in order) or the one in use changed.</summary>
    public void Update(IEnumerable<BoxProfile> profiles)
    {
        pages = profiles.Where(p => p.OnKnob).ToList();
        Push();
    }

    /// <summary>Page <paramref name="i"/>'s picture as it is now (for the tab), or null.</summary>
    public BitmapSource? Picture(BoxProfile p)
    {
        int i = pages.IndexOf(p);
        if (i < 0) return null;
        Draw(i);
        return drawn[i].Picture;
    }

    private bool InUse(BoxProfile p) => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase);

    private void Draw(int i)
    {
        var p = pages[i];
        string key = $"{p.Title}\n{p.KnobCaption}\n{p.KnobIcon}\n{i}/{pages.Count}\n{InUse(p)}";
        if (drawn.TryGetValue(i, out var d) && d.Key == key) return;
        var picture = KnobPage.Render(p, i, pages.Count, InUse(p));
        drawn[i] = (key, picture, KnobPage.Runs(picture));
    }

    private void Push()
    {
        for (int i = 0; i < pages.Count; i++) Draw(i);
        if (Link.Firmware == null) return;
        if (sentFor != Link.Connection)
        {
            // a new connection: every page again
            sent.Clear();
            sentCount = -1;
            sentShow = -2;
            sentFor = Link.Connection;
        }
        if (sentCount != pages.Count) { Link.Send($"pages {pages.Count}"); sentCount = pages.Count; }
        for (int i = 0; i < pages.Count; i++)
        {
            var d = drawn[i];
            if (sent.TryGetValue(i, out var k) && k == d.Key) continue;
            var head = System.Text.Encoding.ASCII.GetBytes($"img {i} {d.Runs.Length}\n");
            Link.Send(head.Concat(d.Runs).ToArray());
            sent[i] = d.Key;
        }
        int show = pages.FindIndex(InUse);
        if (show != sentShow) { Link.Send($"show {show}"); sentShow = show; }
    }

    public void Dispose() => Link.Dispose();
}
