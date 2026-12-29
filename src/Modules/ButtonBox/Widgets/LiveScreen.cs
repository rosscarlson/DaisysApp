using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DaisysApp.Shared.Live;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// (since 4.33.0a) The screen page showing on the box, live: each widget drawn on a thread of its own as often as it
/// moves (<see cref="LiveWidget.Fps"/>), and only the pixels that changed sent, packed (firmware 2.6's <c>tblit</c>:
/// the smallest rectangle round them). A frame is drawn only once the box has taken the last one (its <c>ok</c>), so
/// nothing piles up and nothing flickers: the box draws finished pixels over the old ones, never clears first. Runs
/// while the box is connected or the tab is showing (its picture is <see cref="Preview"/>); otherwise it sleeps, and
/// the game's telemetry is let go. Firmware before 2.6: the whole page, once a second at most.
/// </summary>
internal sealed class LiveScreen : IDisposable
{
    private const int W = TouchPage.W, H = TouchPage.H, Pages = BoxProfile.PageCount;
    private static readonly Logging.Logger log = Logging.Log.Here;

    private readonly BoxLink link;
    private readonly Thread thread;
    private readonly AutoResetEvent wake = new(false);
    private volatile bool stop;

    private sealed record Job(string Key, TouchScreen Screen, int Page, string Name, IReadOnlyDictionary<string, string> Names);
    private volatile Job? job;

    /// <summary>(4.33.0b) The screen's brightness and whether it's off (off: nothing is sent to the box), and what
    /// changes it, for the Brightness widget.</summary>
    public volatile int Brightness = 100;
    public volatile bool ScreenOff;
    public volatile string? BrightnessBy;
    public volatile int KnobBrightness = 80;
    public volatile bool KnobScreenOff;
    public volatile string? KnobBrightnessBy;

    /// <summary>(4.34.0p) Whether a box input is lit (the engine's), and the box's flips, for the inputs widgets.</summary>
    public Func<string, bool> IsLit = _ => false;
    public volatile int FlipSwitches, FlipKnobs;

    /// <summary>(4.34.0p) A box input was pressed or let go: the inputs widgets are drawn at once.</summary>
    public void Poke() => wake.Set();

    // what's being pressed (its Description), shown in the header until then
    private volatile string? saying;
    private long sayUntil;

    /// <summary>(4.33.0b) Shows what's being pressed at the header's right for 2 s (null or empty: nothing).</summary>
    public void Say(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        saying = text.Trim();
        Interlocked.Exchange(ref sayUntil, Environment.TickCount64 + 2000);
        wake.Set();
    }

    // the page as drawn (BGRA, for the tab), and as RGB565 (for the box); what the box has of each page (null: not known)
    private readonly int[] bgra = new int[W * H];
    private readonly ushort[] frame = new ushort[W * H];
    private readonly ushort[]?[] onBox = new ushort[Pages][];
    private readonly object bgraGate = new();
    private volatile bool previewDirty;

    /// <summary>The tab is showing: draw for its picture even with no box.</summary>
    public volatile bool Previewing;

    /// <summary>(4.33.0n) Why widgets on the page have nothing to show ("Relative: Waiting for the game"), for the tab
    /// (the box shows only the red error icon).</summary>
    public IReadOnlyList<string> Problems { get; private set; } = Array.Empty<string>();

    /// <summary>How long a frame took to draw last (ms), and the bytes sent in the last second.</summary>
    public double DrawMs { get; private set; }
    public int BytesPerSecond { get; private set; }

    public LiveScreen(BoxLink link)
    {
        this.link = link;
        thread = new Thread(Loop) { IsBackground = true, Name = "DaisysApp-ButtonBox-Screen", Priority = ThreadPriority.BelowNormal };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    /// <summary>The page showing on the box, and its name (null: none). On the UI thread.</summary>
    public void Set(TouchScreen? screen, int page, string name = "", IReadOnlyDictionary<string, string>? names = null)
    {
        if (screen == null) { job = null; return; }
        var copy = new Dictionary<string, string>(names ?? new Dictionary<string, string>());
        string key = page + "\n" + name + "\n" + JsonSerializer.Serialize(screen) + "\n" + JsonSerializer.Serialize(copy);
        if (job?.Key == key) return;
        // a copy: the tab changes the profile's while this draws
        job = new Job(key, JsonSerializer.Deserialize<TouchScreen>(JsonSerializer.Serialize(screen))!, Math.Clamp(page, 0, Pages - 1), name, copy);
        wake.Set();
    }

    /// <summary>The box was sent something else for that page (the System profile's): what it has isn't known.</summary>
    public void Forget(int page)
    {
        if (page >= 0 && page < Pages) onBox[page] = null;
    }

    /// <summary>Copies the page into the tab's picture if it changed (on the UI thread).</summary>
    public void UpdatePreview(WriteableBitmap into)
    {
        if (!previewDirty) return;
        previewDirty = false;
        lock (bgraGate) into.WritePixels(new Int32Rect(0, 0, W, H), bgra, W * 4, 0);
    }

    private sealed class Item
    {
        public required PlacedWidget Placed;
        public required LiveWidget Widget;
        public required Int32Rect Area;
        public required RenderTargetBitmap Bitmap;
        public required int[] Pixels;
        public long Next;
        public object? Key;
        public bool Drawn;
        /// <summary>(4.33.0n) Why it has nothing to show (null: it has).</summary>
        public string? Problem;
        /// <summary>(4.34.0r) Its problem is only standby (the game running, nothing for it now).</summary>
        public bool Idle;
    }

    private void Loop()
    {
        Job? built = null;
        var items = new List<Item>();
        IDisposable? simWant = null, scWant = null;
        var data = new LiveData();
        DateTime lastHw = default;
        long hwAt = 0, second = Environment.TickCount64;
        int connection = -1, bytes = 0;
        long fallbackAt = 0;
        bool repaint = false;
        int pageError = 0;  // the whole page as one icon: 0 no, 1 the error icon, 2 standby (4.34.0r)
        while (!stop)
        {
            try
            {
                var j = job;
                // the screen off: nothing sent (the box keeps what it has; the changes go once it's on)
                bool box = link.Port != null && !ScreenOff;
                if (j == null || (!box && !Previewing))
                {
                    Problems = Array.Empty<string>();
                    simWant?.Dispose();
                    simWant = null;
                    scWant?.Dispose();
                    scWant = null;
                    built = null;
                    wake.WaitOne(250);
                    continue;
                }
                long now = Environment.TickCount64;
                if (!ReferenceEquals(j, built))
                {
                    items = Build(j.Screen);
                    pageError = 0;
                    lock (bgraGate) Array.Clear(bgra);
                    Array.Clear(frame);
                    built = j;
                    repaint = true;
                }
                if (link.Connection != connection) { connection = link.Connection; Array.Clear(onBox); }
                bool wantSim = items.Any(i => i.Widget.UsesSim);
                if (wantSim && simWant == null) simWant = SimFeed.Want();
                else if (!wantSim && simWant != null) { simWant.Dispose(); simWant = null; }
                bool wantSc = items.Any(i => i.Widget.UsesSc);
                if (wantSc && scWant == null) scWant = ScFeed.Want();
                else if (!wantSc && scWant != null) { scWant.Dispose(); scWant = null; }

                // the data, the same for every widget this frame; a new second eases in over 0.9 s
                var hw = HardwareFeed.History();
                if (hw.Length > 0 && hw[^1].Time != lastHw) { lastHw = hw[^1].Time; hwAt = now; }
                double t = Math.Clamp((now - hwAt) / 900.0, 0, 1);
                data.Hw = hw;
                data.Ease = t * t * (3 - 2 * t);
                data.Sim = SimFeed.Latest;
                data.SimProvided = SimFeed.Provided;
                data.Sc = scWant == null ? null : ScFeed.Fresh;
                data.ScStatus = ScFeed.Status;
                data.Ms = now;
                data.Brightness = Brightness;
                data.ScreenOff = ScreenOff;
                data.BrightnessBy = BrightnessBy;
                data.KnobBrightness = KnobBrightness;
                data.KnobScreenOff = KnobScreenOff;
                data.KnobBrightnessBy = KnobBrightnessBy;
                data.PageName = j.Name;
                data.Names = j.Names;
                data.IsLit = IsLit;
                data.FlipSwitches = FlipSwitches;
                data.FlipKnobs = FlipKnobs;
                data.Saying = now < Interlocked.Read(ref sayUntil) ? saying : null;

                bool full = box && onBox[j.Page] == null;
                var due = repaint ? items : items.Where(i => now >= i.Next).ToList();
                if (due.Count == 0 && !full && !repaint)
                {
                    long next = items.Count == 0 ? now + 250 : items.Min(i => i.Next);
                    wake.WaitOne((int)Math.Clamp(next - now, 1, 250));
                    continue;
                }
                // the box still drawing the last frame: wait for it (the frames to come are drawn as it's ready)
                if (box && link.LivePending > 0) { Thread.Sleep(2); continue; }

                long drawStart = System.Diagnostics.Stopwatch.GetTimestamp();
                var drawn = new List<Item>();
                foreach (var i in due)
                {
                    i.Next = now + 1000 / Math.Max(1, i.Widget.Fps(data));
                    // nothing new to show: not drawn again (its key the same as last time)
                    var key = i.Widget.Key(data);
                    if (!repaint && i.Drawn && key != null && Equals(key, i.Key)) continue;
                    i.Key = key;
                    i.Drawn = true;
                    Render(i, data);
                    drawn.Add(i);
                }
                if (drawn.Count == 0 && !full && !repaint) continue;
                // (4.33.0n) no widget on the page has anything to show: the page is only the error icon, in the middle
                var widgets = items.Where(i => i.Placed.Kind != "header").ToList();
                bool allBad = widgets.Count > 0 && widgets.All(i => i.Problem != null);
                bool whole = false;
                int state = !allBad ? 0 : widgets.All(i => i.Idle) ? 2 : 1;
                if (state != 0) { ErrorPage(state == 2); whole = true; }
                else if (pageError != 0) { foreach (var i in items) Place(i); whole = true; }
                pageError = state;
                Problems = widgets.Where(i => i.Problem != null)
                    .Select(i => (WidgetCatalog.Find(i.Placed.Kind)?.Name ?? i.Placed.Kind) + ": " + i.Problem).Distinct().ToList();
                DrawMs = System.Diagnostics.Stopwatch.GetElapsedTime(drawStart).TotalMilliseconds;
                previewDirty = true;

                if (box)
                {
                    if (link.Blits)
                    {
                        var areas = full || repaint || whole ? new List<Int32Rect> { new(0, 0, W, H) } : drawn.Select(i => i.Area).ToList();
                        bytes += Send(j.Page, areas, full);
                    }
                    else if (now - fallbackAt >= 1000 || repaint)
                    {
                        // firmware before 2.6: the whole page as a picture, and shown (it shows only pages it has)
                        fallbackAt = now;
                        var msg = Whole($"timg {j.Page}");
                        link.SendLive(msg);
                        link.Send(new[] { $"tshow {j.Page}" });
                        bytes += msg.Length;
                        onBox[j.Page] ??= new ushort[W * H];
                    }
                }
                repaint = false;
                if (now - second >= 1000) { BytesPerSecond = bytes; bytes = 0; second = now; }
            }
            catch (Exception ex)
            {
                Logging.ErrorLog.Write("ButtonBox screen", ex);
                Thread.Sleep(1000);
            }
        }
        simWant?.Dispose();
        scWant?.Dispose();
    }

    private static List<Item> Build(TouchScreen screen)
    {
        // the header across the top (the page's name, what's pressed), unless its name isn't shown (4.33.0g)
        var head = new Int32Rect(0, 0, W, WidgetCatalog.HeaderH);
        var items = new List<Item>();
        if (screen.ShowName)
            items.Add(new()
            {
                Placed = new PlacedWidget { Kind = "header" }, Widget = new HeaderWidget(), Area = head,
                Bitmap = new RenderTargetBitmap(head.Width, head.Height, 96, 96, PixelFormats.Pbgra32), Pixels = new int[head.Width * head.Height],
            });
        foreach (var p in screen.Widgets)
        {
            if (WidgetCatalog.Find(p.Kind) is not { } kind) continue;
            var r = WidgetCatalog.Area(screen, p);
            var area = new Int32Rect((int)r.X, (int)r.Y, Math.Max(1, (int)r.Width), Math.Max(1, (int)r.Height));
            items.Add(new Item
            {
                Placed = p, Widget = kind.Make(), Area = area,
                Bitmap = new RenderTargetBitmap(area.Width, area.Height, 96, 96, PixelFormats.Pbgra32),
                Pixels = new int[area.Width * area.Height],
            });
        }
        return items;
    }

    // made on this thread (WPF objects belong to the thread that made them)
    private DrawingVisual? visual;

    /// <summary>Draws a widget and puts it on the page (both copies).</summary>
    private void Render(Item i, LiveData data)
    {
        var a = i.Area;
        visual ??= new DrawingVisual();
        using (var d = visual.RenderOpen())
        {
            d.DrawRectangle(Brushes.Black, null, new Rect(0, 0, a.Width, a.Height));
            i.Problem = WDraw.Show(i.Widget, d, new Rect(0, 0, a.Width, a.Height), data);
            i.Idle = WDraw.LastIdle;
        }
        i.Bitmap.Clear();
        i.Bitmap.Render(visual);
        i.Bitmap.CopyPixels(i.Pixels, a.Width * 4, 0);
        Place(i);
    }

    // (4.33.0n) the whole page as the error icon (BGRA), made once
    private int[]? errorPage, idlePage;

    /// <summary>Puts the page-sized error icon (or the standby icon, 4.34.0r) on the page (both copies).</summary>
    private void ErrorPage(bool standby = false)
    {
        ref int[]? page = ref standby ? ref idlePage : ref errorPage;
        if (page == null)
        {
            var v = new DrawingVisual();
            using (var d = v.RenderOpen())
            {
                d.DrawRectangle(Brushes.Black, null, new Rect(0, 0, W, H));
                if (standby) WDraw.StandbyIcon(d, new Point(W / 2.0, H / 2.0), 44);
                else WDraw.ErrorIcon(d, new Point(W / 2.0, H / 2.0), 44);
            }
            var bmp = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(v);
            var px = new int[W * H];
            bmp.CopyPixels(px, W * 4, 0);
            page = px;
        }
        var src = page;
        lock (bgraGate) Array.Copy(src, bgra, W * H);
        for (int k = 0; k < W * H; k++)
        {
            int c = src[k];
            frame[k] = (ushort)((c >> 8 & 0xF800) | (c >> 5 & 0x07E0) | (c >> 3 & 0x001F));
        }
    }

    /// <summary>Puts a widget's last picture on the page (both copies).</summary>
    private void Place(Item i)
    {
        var a = i.Area;
        lock (bgraGate)
            for (int y = 0; y < a.Height; y++)
                Array.Copy(i.Pixels, y * a.Width, bgra, (a.Y + y) * W + a.X, a.Width);
        for (int y = 0; y < a.Height; y++)
        {
            int src = y * a.Width, dst = (a.Y + y) * W + a.X;
            for (int x = 0; x < a.Width; x++)
            {
                int c = i.Pixels[src + x];
                frame[dst + x] = (ushort)((c >> 8 & 0xF800) | (c >> 5 & 0x07E0) | (c >> 3 & 0x001F));
            }
        }
    }

    /// <summary>Sends what changed within each area (the smallest rectangle round it); the bytes sent.</summary>
    private int Send(int page, List<Int32Rect> areas, bool full)
    {
        var had = onBox[page];
        if (had == null || full) { had = onBox[page] = new ushort[W * H]; full = true; }
        int sent = 0;
        foreach (var a in areas)
        {
            int x0 = int.MaxValue, x1 = -1, y0 = int.MaxValue, y1 = -1;
            if (full) { x0 = a.X; y0 = a.Y; x1 = a.X + a.Width - 1; y1 = a.Y + a.Height - 1; }
            else
            {
                for (int y = a.Y; y < a.Y + a.Height; y++)
                {
                    int row = y * W, l = -1, r = -1;
                    for (int x = a.X; x < a.X + a.Width; x++)
                        if (frame[row + x] != had[row + x]) { if (l < 0) l = x; r = x; }
                    if (l < 0) continue;
                    if (l < x0) x0 = l;
                    if (r > x1) x1 = r;
                    if (y < y0) y0 = y;
                    y1 = y;
                }
                if (x1 < 0) continue;
            }
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            var packed = Pack(x0, y0, w, h);
            var head = Encoding.ASCII.GetBytes($"tblit {page} {x0} {y0} {w} {h} {packed.Length}\n");
            var msg = new byte[head.Length + packed.Length];
            head.CopyTo(msg, 0);
            packed.CopyTo(msg, head.Length);
            link.SendLive(msg);
            sent += msg.Length;
            for (int y = y0; y <= y1; y++) Array.Copy(frame, y * W + x0, had, y * W + x0, w);
        }
        return sent;
    }

    /// <summary>A rectangle of the page packed as firmware 2.6 takes it: a byte n, then n + 1 pixels as they are (n &lt;
    /// 128), or one pixel for n − 127 of them; pixels RGB565 big-endian, left to right, top to bottom.</summary>
    private byte[] Pack(int x0, int y0, int w, int h)
    {
        int n = w * h;
        using var o = new MemoryStream(n / 2 + 64);
        ushort At(int k) => frame[(y0 + k / w) * W + x0 + k % w];
        int i = 0;
        while (i < n)
        {
            ushort c = At(i);
            int run = 1;
            while (i + run < n && run < 128 && At(i + run) == c) run++;
            if (run >= 3)
            {
                o.WriteByte((byte)(127 + run));
                o.WriteByte((byte)(c >> 8));
                o.WriteByte((byte)c);
                i += run;
                continue;
            }
            int start = i, count = 0;
            while (i < n && count < 128)
            {
                ushort v = At(i);
                if (i + 2 < n && At(i + 1) == v && At(i + 2) == v) break;
                i++;
                count++;
            }
            o.WriteByte((byte)(count - 1));
            for (int k = start; k < start + count; k++)
            {
                ushort v = At(k);
                o.WriteByte((byte)(v >> 8));
                o.WriteByte((byte)v);
            }
        }
        return o.ToArray();
    }

    /// <summary>The whole page as a picture message (firmware before 2.6).</summary>
    private byte[] Whole(string head)
    {
        BitmapSource bmp;
        lock (bgraGate) bmp = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, bgra, W * 4);
        bmp.Freeze();
        return TouchPage.Message(head, bmp);
    }

    public void Dispose()
    {
        stop = true;
        wake.Set();
        thread.Join(500);
    }
}
