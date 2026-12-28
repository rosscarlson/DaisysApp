using System.Collections.Concurrent;
using System.IO;
using System.Text;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// The box over its USB serial port (the ESP32-S3's own USB, Espressif's vendor id 0x303A), on a thread of its own.
/// Looked for at the start, when Windows says a COM port came or went, and on <see cref="LookAgain"/>; never on a
/// timer. Lines, both ways (the firmware's side: <c>firmware/buttonbox</c> in the ButtonBox repo):
/// <list type="bullet">
/// <item>PC: <c>hello</c> → box: <c>bbbox &lt;firmware&gt; joy &lt;joysticks&gt;</c> (anything else isn't the box: the knob,
/// another ESP32).</item>
/// <item>Box: <c>d &lt;input&gt;</c> pressed, <c>u &lt;input&gt;</c> let go (every input; a knob's detent is a d then a u).</item>
/// <item>PC: <c>map clear</c>, <c>map &lt;input&gt; &lt;joystick&gt; &lt;button&gt;</c> for each joystick button, <c>map end</c>:
/// the box presses those itself (and keeps the map, so it works without the app); the rest are the app's.</item>
/// <item>PC: the touchscreen's pages (<see cref="TouchSync"/>); box: <c>tap &lt;page&gt; &lt;cell&gt;</c>, <c>tpage &lt;page&gt;</c>.
/// From firmware 2.2 a picture's bytes go <see cref="Chunk"/> at a time, each after the box's <c>more</c> (its USB port
/// dropped what came while it drew, and every line after was lost).</item>
/// <item>PC: <c>ping</c> every 5 s → <c>pong</c> (firmware 2.2: 12 s without a line from the app and the box shows its
/// own test screen).</item>
/// </list>
/// The port can be set (<see cref="Preferred"/>); otherwise each of Espressif's is asked.
/// </summary>
internal sealed class BoxLink : IDisposable
{
    public const int Vendor = 0x303A;
    public const int Baud = 115200, Chunk = 2048;

    private static readonly Logging.Logger log = Logging.Log.Here;

    private readonly ConcurrentQueue<byte[]> outbox = new();
    // (since 4.33.0a) the live widgets' messages: written after the rest, counted until they're on the box
    private readonly ConcurrentQueue<byte[]> live = new();
    private int livePending;
    private readonly AutoResetEvent wake = new(false);
    private readonly SynchronizationContext? ui = SynchronizationContext.Current;
    private readonly IDisposable deviceWatch;
    private readonly Thread thread;
    private volatile bool stopping, look = true;
    private SerialLink? link;

    /// <summary>The box's port, null while it isn't connected.</summary>
    public volatile string? Port;
    public volatile string? Firmware;
    public int Joysticks { get; private set; } = 1;

    /// <summary>Which connection this is (one more each time it connects): what was sent before is gone.</summary>
    public volatile int Connection;

    /// <summary>The port set in the tab ("COM10"), or null: every one of Espressif's is asked.</summary>
    public string? Preferred
    {
        get => preferred;
        set { preferred = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant(); drop = true; LookAgain(); }
    }
    private volatile string? preferred;
    private volatile bool drop, off;

    /// <summary>ButtonBox turned off: its port let go, and not looked for until it's on again (since 4.32.0l).</summary>
    public bool Off
    {
        get => off;
        set { if (off == value) return; off = value; if (value) { drop = true; wake.Set(); } else LookAgain(); }
    }

    /// <summary>Why the last look didn't find it (or null).</summary>
    public volatile string? Problem;

    /// <summary>A line from the box that isn't an input (the touchscreen's <c>tap</c>, <c>tpage</c>), on the UI thread.</summary>
    public event Action<string>? Line;

    /// <summary>An input pressed (true) or let go, on the link's thread.</summary>
    public event Action<string, bool>? Input;

    /// <summary>Connected or not any more (on the UI thread).</summary>
    public event Action? Changed;

    /// <summary>The map lines to send once it's connected (asked on the link's thread).</summary>
    public Func<IReadOnlyList<string>>? Map;

    public BoxLink()
    {
        deviceWatch = DeviceChanges.OnSettled(TimeSpan.FromSeconds(1), LookAgain, DeviceChanges.ComPort);
        thread = new Thread(Run) { IsBackground = true, Name = "DaisysApp-ButtonBox", Priority = ThreadPriority.AboveNormal };
        thread.Start();
    }

    public void LookAgain()
    {
        look = true;
        wake.Set();
    }

    /// <summary>Sends lines (dropped while it isn't connected).</summary>
    public void Send(IEnumerable<string> lines)
    {
        if (Port == null) return;
        foreach (var l in lines) outbox.Enqueue(Encoding.ASCII.GetBytes(l + "\n"));
        wake.Set();
    }

    /// <summary>Sends bytes as they are (a line and a picture after it).</summary>
    public void Send(byte[] data)
    {
        if (Port == null) return;
        outbox.Enqueue(data);
        wake.Set();
    }

    /// <summary>(since 4.33.0a) A live widget's message (<c>tblit</c>, or a whole page for firmware before 2.6): after
    /// anything else queued, the box's <c>ok</c> awaited for each (2.6).</summary>
    public void SendLive(byte[] data)
    {
        if (Port == null) return;
        Interlocked.Increment(ref livePending);
        live.Enqueue(data);
        wake.Set();
    }

    /// <summary>Live messages not on the box yet: the widgets draw the next frame only when this is 0 (nothing piles
    /// up, whatever the box's speed).</summary>
    public int LivePending => Volatile.Read(ref livePending);

    /// <summary>Firmware 2.6 on: <c>tblit</c>, a packed rectangle of a page, answered <c>ok</c>.</summary>
    public bool Blits => Version.TryParse(Firmware, out var v) && v >= new Version(2, 6);

    private void Run()
    {
        var buffer = new byte[512];
        var line = new StringBuilder();
        long pinged = 0;
        while (!stopping)
        {
            if (drop) { drop = false; Close(); }
            if (link == null)
            {
                if (look && !off) { look = false; Find(); }
                if (link == null) { wake.WaitOne(); continue; }
            }
            try
            {
                // (4.34.0c) stops for a drop: live widgets keep the queue full, so it'd never get back to the top to let go
                while (!drop && outbox.TryDequeue(out var data)) Write(data, buffer, line);
                while (!drop && outbox.IsEmpty && live.TryDequeue(out var data))
                {
                    try { Write(data, buffer, line); }
                    finally { Interlocked.Decrement(ref livePending); }
                }
                if (Environment.TickCount64 - pinged > 5000) { link.Write("ping\n"u8.ToArray()); pinged = Environment.TickCount64; }
                Take(link.Read(buffer), buffer, line);
            }
            catch (IOException ex)
            {
                log.Info($"Box lost on {Port}: {ex.Message}");
                Close();
            }
        }
        Close();
    }

    /// <summary>Lines from what was read (a "more" counted in <see cref="mores"/>).</summary>
    private void Take(int n, byte[] buffer, StringBuilder line)
    {
        for (int i = 0; i < n; i++)
        {
            char c = (char)buffer[i];
            if (c is '\n' or '\r')
            {
                if (line.Length > 0)
                {
                    string l = line.ToString();
                    if (l == "more") mores++;
                    else if (l == "ok") oks++;
                    else Handle(l);
                }
                line.Clear();
            }
            else if (line.Length < 200) line.Append(c);
        }
    }

    private int mores, oks;

    /// <summary>Writes a message: a picture (a <c>timg</c> / <c>tlit</c> line and its bytes) to firmware 2.2 on in
    /// pieces, each after the box's "more"; anything else in pieces of 4096 (each write may take up to a second).</summary>
    private void Write(byte[] data, byte[] buffer, StringBuilder line)
    {
        int head = Array.IndexOf(data, (byte)'\n') + 1;
        bool blit = data.AsSpan().StartsWith("tblit "u8);
        bool picture = Paced && head > 0 && head < data.Length && (data.AsSpan().StartsWith("timg "u8) || data.AsSpan().StartsWith("tlit "u8) || blit);
        if (!picture)
        {
            for (int at = 0; at < data.Length; at += 4096) link!.Write(data[at..Math.Min(data.Length, at + 4096)]);
            return;
        }
        link!.Write(data[..head]);
        for (int at = head; at < data.Length; at += Chunk)
        {
            if (at > head)
            {
                long until = Environment.TickCount64 + 3000;
                while (mores == 0)
                {
                    if (Environment.TickCount64 > until) throw new IOException(F("{0} stopped taking the touchscreen's pictures", Port ?? ""));
                    Take(link.Read(buffer), buffer, line);
                }
                mores--;
            }
            link.Write(data[at..Math.Min(data.Length, at + Chunk)]);
        }
        if (!blit) return;
        // (2.6) drawn before the next: the panel's draw is the slow part
        long by = Environment.TickCount64 + 2000;
        while (oks == 0)
        {
            if (Environment.TickCount64 > by) { log.Debug(() => "Box: no ok for a live picture"); return; }
            Take(link.Read(buffer), buffer, line);
        }
        oks--;
    }

    /// <summary>Firmware 2.2 on: pictures go a piece at a time.</summary>
    private bool Paced => Version.TryParse(Firmware, out var v) && v >= new Version(2, 2);

    private void Handle(string l)
    {
        if (l.Length > 2 && l[1] == ' ' && l[0] is 'd' or 'u') Input?.Invoke(l[2..].Trim(), l[0] == 'd');
        else if (l.StartsWith("tap ") || l.StartsWith("tpage ") || l.StartsWith("flips ")) Post(() => Line?.Invoke(l));
    }

    /// <summary>Asks each of the vendor's ports (not one in its ROM's USB-Serial/JTAG mode, PID 1001: the knob, or a
    /// board waiting to be flashed) whether it's the box.</summary>
    private void Find()
    {
        var ports = preferred is { } only
            ? new List<SerialPorts.Info> { new(only, only) }
            : SerialPorts.OfVendor(Vendor).Where(p => !p.HardwareId.Contains("PID_1001", StringComparison.OrdinalIgnoreCase)).ToList();
        Problem = ports.Count == 0 ? T("No box's USB port found") : null;
        foreach (var p in ports)
        {
            SerialLink? s = null;
            try
            {
                s = SerialPorts.Open(p.Port, Baud, rts: false);
                s.Write(Encoding.ASCII.GetBytes("\nhello\n"));
                var buffer = new byte[256];
                var text = new StringBuilder();
                var until = Environment.TickCount64 + 800;
                string? hello = null;
                while (hello == null && Environment.TickCount64 < until)
                {
                    int n = s.Read(buffer);
                    text.Append(Encoding.ASCII.GetString(buffer, 0, n));
                    hello = text.ToString().Split('\n').Select(x => x.Trim()).FirstOrDefault(x => x.StartsWith("bbbox "));
                }
                if (hello == null) { s.Dispose(); Problem = F("{0} isn't answering as the box", p.Port); continue; }
                var f = hello.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                Firmware = f.Length > 1 ? f[1] : "";
                int joy = f.Length > 3 && f[2] == "joy" && int.TryParse(f[3], out int j) ? j : 1;
                Joysticks = Math.Clamp(joy, 1, 16);
                link = s;
                mores = oks = 0;
                Port = p.Port;
                Problem = null;
                Connection++;
                log.Info($"Box on {p.Port}: firmware {Firmware}, {Joysticks} joysticks");
                if (Map?.Invoke() is { } map) foreach (var m in map) outbox.Enqueue(Encoding.ASCII.GetBytes(m + "\n"));
                Raise();
                return;
            }
            catch (Exception ex)
            {
                Problem = ex.Message;
                log.Debug(() => $"{p.Port}: {ex.Message}");
                s?.Dispose();
            }
        }
        Raise();
    }

    private void Close()
    {
        if (link == null) return;
        link.Dispose();
        link = null;
        Port = null;
        outbox.Clear();
        while (live.TryDequeue(out _)) Interlocked.Decrement(ref livePending);
        Raise();
    }

    private void Raise() => Post(() => Changed?.Invoke());

    private void Post(Action a)
    {
        if (ui != null) ui.Post(_ => a(), null); else a();
    }

    public void Dispose()
    {
        stopping = true;
        deviceWatch.Dispose();
        wake.Set();
        thread.Join(500);
    }
}
