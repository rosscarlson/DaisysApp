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
/// </list>
/// </summary>
internal sealed class BoxLink : IDisposable
{
    public const int Vendor = 0x303A;
    public const int Baud = 115200;

    private static readonly Logging.Logger log = Logging.Log.Here;

    private readonly ConcurrentQueue<string> outbox = new();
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
        foreach (var l in lines) outbox.Enqueue(l);
    }

    private void Run()
    {
        var buffer = new byte[512];
        var line = new StringBuilder();
        while (!stopping)
        {
            if (link == null)
            {
                if (look) { look = false; Find(); }
                if (link == null) { wake.WaitOne(); continue; }
            }
            try
            {
                while (outbox.TryDequeue(out var l)) link.Write(Encoding.ASCII.GetBytes(l + "\n"));
                int n = link.Read(buffer);
                for (int i = 0; i < n; i++)
                {
                    char c = (char)buffer[i];
                    if (c is '\n' or '\r') { if (line.Length > 0) Handle(line.ToString()); line.Clear(); }
                    else if (line.Length < 200) line.Append(c);
                }
            }
            catch (IOException ex)
            {
                log.Info($"Box lost on {Port}: {ex.Message}");
                Close();
            }
        }
        Close();
    }

    private void Handle(string l)
    {
        if (l.Length > 2 && l[1] == ' ' && l[0] is 'd' or 'u') Input?.Invoke(l[2..].Trim(), l[0] == 'd');
    }

    /// <summary>Asks each of the vendor's ports (not one in its ROM's USB-Serial/JTAG mode, PID 1001: the knob, or a
    /// board waiting to be flashed) whether it's the box.</summary>
    private void Find()
    {
        foreach (var p in SerialPorts.OfVendor(Vendor).Where(p => !p.HardwareId.Contains("PID_1001", StringComparison.OrdinalIgnoreCase)))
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
                if (hello == null) { s.Dispose(); continue; }
                var f = hello.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                Firmware = f.Length > 1 ? f[1] : "";
                int joy = f.Length > 3 && f[2] == "joy" && int.TryParse(f[3], out int j) ? j : 1;
                Joysticks = Math.Clamp(joy, 1, 16);
                link = s;
                Port = p.Port;
                log.Info($"Box on {p.Port}: firmware {Firmware}, {Joysticks} joysticks");
                if (Map?.Invoke() is { } map) foreach (var m in map) outbox.Enqueue(m);
                Raise();
                return;
            }
            catch (Exception ex)
            {
                log.Debug(() => $"{p.Port}: {ex.Message}");
                s?.Dispose();
            }
        }
    }

    private void Close()
    {
        if (link == null) return;
        link.Dispose();
        link = null;
        Port = null;
        outbox.Clear();
        Raise();
    }

    private void Raise()
    {
        if (ui != null) ui.Post(_ => Changed?.Invoke(), null);
        else Changed?.Invoke();
    }

    public void Dispose()
    {
        stopping = true;
        deviceWatch.Dispose();
        wake.Set();
        thread.Join(500);
    }
}
