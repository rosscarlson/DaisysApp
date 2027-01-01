using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using DaisysApp.Shared.Network;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// The round knob (its own ESP32-S3), on a thread of its own: over its USB cable (a COM port of Espressif's in
/// USB-Serial/JTAG mode, PID 1001: the one set, or each asked; firmware 1.4) or the network (WiFi: a TCP connection to
/// its port <see cref="Port"/>, at <c>bbknob.local</c> or an address), made again after a failure through Core's
/// <see cref="RetryGuard"/> (5 s, doubling to a minute; over USB also when Windows says a COM port came). Lines, both ways (the firmware's side: <c>firmware/knob</c> in the ButtonBox repo):
/// <list type="bullet">
/// <item>PC: <c>hello</c> → knob: <c>bbknob &lt;firmware&gt;</c> (or <c>busy</c>: another copy of the app has it).</item>
/// <item>PC: <c>pages &lt;n&gt;</c>, then <c>img &lt;i&gt; &lt;bytes&gt;</c> and that many bytes for each page that changed
/// (the picture as <see cref="KnobPage.Runs"/>), and <c>show &lt;i&gt;</c>: the page in use (-1: none), which the knob
/// goes back to after browsing.</item>
/// <item>Knob: <c>pick &lt;i&gt;</c>: page i was pressed. PC: <c>ping</c> every 5 s → <c>pong</c> (nothing for 15 s: lost).</item>
/// </list>
/// </summary>
internal sealed class KnobLink : IDisposable
{
    public const int Port = 8271;

    private static readonly Logging.Logger log = Logging.Log.Here;

    private readonly RetryGuard guard = new("The round knob", log, TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1), alertAfter: 1000);
    private readonly ConcurrentQueue<byte[]> outbox = new();
    private readonly AutoResetEvent wake = new(false);
    private readonly SynchronizationContext? ui = SynchronizationContext.Current;
    private readonly Thread thread;
    private readonly IDisposable deviceWatch;
    private volatile bool stopping;
    private volatile string host;
    private volatile string usb;

    /// <summary>Why it isn't connected (the last try's failure), or null.</summary>
    public volatile string? Problem;

    /// <summary>Where it's connected ("COM7", or its address), or null.</summary>
    public volatile string? Where;

    /// <summary>Connected (its firmware's version), or null.</summary>
    public volatile string? Firmware;

    /// <summary>Which connection this is (one more each time it connects): what was sent before is gone.</summary>
    public volatile int Connection;

    /// <summary>A line from the knob (pick, fn, turn, home: <see cref="KnobSync"/>), on the UI thread.</summary>
    public event Action<string>? Received;

    /// <summary>Connected or lost (on the UI thread): on connecting, every page has to be sent.</summary>
    public event Action? Changed;

    /// <summary>host: its name or address, or null for USB; usb: its COM port, or "" for any of Espressif's.</summary>
    public KnobLink(string? host, string usb = "")
    {
        this.host = host ?? "";
        this.usb = usb;
        deviceWatch = DeviceChanges.OnSettled(TimeSpan.FromSeconds(1), () => { if (Firmware == null && OnUsb) { guard.Reset(); wake.Set(); } }, DeviceChanges.ComPort);
        thread = new Thread(Run) { IsBackground = true, Name = "DaisysApp-ButtonBox-Knob" };
        thread.Start();
    }

    /// <summary>Its name or address on the network, or "" when it's on USB.</summary>
    public string Host
    {
        get => host;
        set { host = value ?? ""; guard.Reset(); Drop = true; wake.Set(); }
    }

    /// <summary>Its COM port when it's on USB ("" = any of Espressif's that answers).</summary>
    public string Usb
    {
        get => usb;
        set { usb = value ?? ""; guard.Reset(); Drop = true; wake.Set(); }
    }

    private bool OnUsb => host.Length == 0;

    private volatile bool Drop, off;

    /// <summary>ButtonBox turned off: its port (or connection) let go, and not tried until it's on again (4.32.0l).</summary>
    public bool Off
    {
        get => off;
        set { if (off == value) return; off = value; Drop = value; if (!value) guard.Reset(); wake.Set(); }
    }

    public void Send(string line) => Send(Encoding.ASCII.GetBytes(line + "\n"));

    public void Send(byte[] data)
    {
        if (Firmware == null) return;
        outbox.Enqueue(data);
        wake.Set();
    }

    private void Run()
    {
        while (!stopping)
        {
            if (off) { wake.WaitOne(1000); continue; }
            if (!guard.Begin())
            {
                wake.WaitOne((int)Math.Max(guard.Wait.TotalMilliseconds, 500));
                continue;
            }
            Wire? wire = null;
            try
            {
                Drop = false;
                wire = OnUsb ? FindUsb() : Tcp(host);
                guard.Succeeded();
                Problem = null;
                outbox.Clear();
                Connection++;
                Where = wire.Where;
                Firmware = wire.Hello.Length > 7 ? wire.Hello[7..].Trim() : "";
                log.Info($"Knob on {Where}: firmware {Firmware}");
                Post(() => Changed?.Invoke());
                long heard = Environment.TickCount64, pinged = heard, timed = 0;
                while (!stopping && !Drop)
                {
                    while (outbox.TryDequeue(out var data)) wire.Write(data);
                    long now = Environment.TickCount64;
                    if (now - pinged > 5000) { wire.Write(Encoding.ASCII.GetBytes("ping\n")); pinged = now; }
                    // the PC's local time, for the knob's clock while the app isn't there (firmware 1.6)
                    if (timed == 0 || now - timed > 600_000)
                    {
                        long local = new DateTimeOffset(DateTime.Now.Ticks, TimeSpan.Zero).ToUnixTimeSeconds();
                        wire.Write(Encoding.ASCII.GetBytes($"time {local}\n"));
                        timed = now;
                    }
                    if (now - heard > 15000) throw new IOException("stopped answering");
                    while (wire.Next() is { } line)
                    {
                        heard = Environment.TickCount64;
                        if (line is "pick" or "fn" or "turn" or "home" || line.StartsWith("pick ") || line.StartsWith("fn ") || line.StartsWith("turn ")
                            // (4.34.0zg) firmware 2.0's page turned to (4.34.0zf missed it here)
                            || line.StartsWith("showing ")
                            // (firmware 2.1) a swipe across the screen: the box's screens stepped
                            || line.StartsWith("swipe "))
                            Post(() => Received?.Invoke(line));
                    }
                    if (!wire.Open) throw new IOException("closed");
                }
            }
            catch (Exception ex)
            {
                Problem = ex is AggregateException a ? a.InnerException?.Message ?? ex.Message : ex.Message;
                var wait = guard.Failed(Problem);
                if (Firmware == null) Post(() => Changed?.Invoke());
                log.Debug(() => $"Knob {(OnUsb ? "USB" : host)}: {ex.Message} (again in {wait.TotalSeconds:0} s)");
            }
            finally { wire?.Dispose(); }
            if (Firmware != null)
            {
                Firmware = null;
                log.Info($"Knob on {Where} lost");
                Where = null;
                Post(() => Changed?.Invoke());
            }
        }
    }

    /// <summary>The knob's link, either way: whole writes, lines as they come.</summary>
    private abstract class Wire : IDisposable
    {
        private readonly StringBuilder line = new();
        private readonly Queue<string> lines = new();
        public string Where = "", Hello = "";
        public bool Open { get; protected set; } = true;
        public abstract void Write(byte[] data);
        protected abstract int Read(byte[] buffer);
        private readonly byte[] buffer = new byte[256];

        private readonly Queue<string> held = new();

        /// <summary>A line kept back while a picture was going (given out by <see cref="Next"/> after).</summary>
        protected void Hold(string l) => held.Enqueue(l);

        /// <summary>The next line read (more: it was the knob's "more"), or null.</summary>
        protected string? NextRaw(out bool more)
        {
            var l = Read1();
            more = l == "more";
            return l;
        }

        public string? Next() => held.Count > 0 ? held.Dequeue() : Read1();

        private string? Read1()
        {
            if (lines.Count > 0) return lines.Dequeue();
            int n = Read(buffer);
            for (int i = 0; i < n; i++)
            {
                char c = (char)buffer[i];
                if (c is '\n' or '\r') { if (line.Length > 0) lines.Enqueue(line.ToString()); line.Clear(); }
                else if (line.Length < 200) line.Append(c);
            }
            return lines.Count > 0 ? lines.Dequeue() : null;
        }

        /// <summary>Says hello and waits for the knob's answer (throws when it isn't the knob).</summary>
        public void Greet(int ms)
        {
            Write(Encoding.ASCII.GetBytes("\nhello\n"));
            long until = Environment.TickCount64 + ms;
            while (Environment.TickCount64 < until)
            {
                string? l = Next();
                if (l == "busy") throw new IOException(T("in use by another copy of Daisy's App"));
                if (l != null && l.StartsWith("bbknob")) { Hello = l; return; }
                if (!Open) throw new IOException("closed");
            }
            throw new IOException(T("not the knob"));
        }

        public abstract void Dispose();
    }

    private sealed class TcpWire : Wire
    {
        private readonly TcpClient client = new() { NoDelay = true };
        private NetworkStream? stream;

        public TcpWire(string host)
        {
            Where = host;
            if (!client.ConnectAsync(host, Port).Wait(4000)) throw new IOException("no answer");
            stream = client.GetStream();
        }

        public override void Write(byte[] data) => stream!.Write(data, 0, data.Length);

        protected override int Read(byte[] buffer)
        {
            var s = client.Client;
            if (!s.Poll(20_000, SelectMode.SelectRead)) return 0;
            int n = s.Available == 0 ? 0 : s.Receive(buffer);
            if (n == 0) Open = false;
            return n;
        }

        public override void Dispose() { stream?.Dispose(); client.Dispose(); }
    }

    private sealed class UsbWire : Wire
    {
        private readonly SerialLink port;

        public UsbWire(string name)
        {
            Where = name;
            port = SerialPorts.Open(name, 115200, rts: false);
        }

        /// <summary>A picture's bytes (after an <c>img</c>, <c>fimg</c> or <c>nimg</c> line) go 1024 at a time, each after the knob's
        /// <c>more</c> (firmware 1.5): its USB port drops what comes faster than it's stored.</summary>
        public override void Write(byte[] data)
        {
            int head = Array.IndexOf(data, (byte)'\n') + 1;
            bool picture = head > 0 && head < data.Length && (data.AsSpan().StartsWith("img "u8) || data.AsSpan().StartsWith("fimg "u8) || data.AsSpan().StartsWith("nimg "u8));
            if (!picture) { port.Write(data); return; }
            port.Write(data[..head]);
            for (int at = head; at < data.Length; at += 1024)
            {
                if (at > head) WaitMore();
                port.Write(data[at..Math.Min(data.Length, at + 1024)]);
            }
        }

        private void WaitMore()
        {
            long until = Environment.TickCount64 + 3000;
            while (Environment.TickCount64 < until)
                if (NextRaw(out bool more) is { } l && !more) Hold(l);
                else if (more) return;
            throw new IOException("the knob stopped taking the picture");
        }

        protected override int Read(byte[] buffer) => port.Read(buffer);
        public override void Dispose() => port.Dispose();
    }

    private static Wire Tcp(string host)
    {
        var w = new TcpWire(host);
        try { w.Greet(3000); return w; }
        catch { w.Dispose(); throw; }
    }

    /// <summary>The knob on USB: the port set, or each of Espressif's in USB-Serial/JTAG mode (PID 1001) asked.</summary>
    private Wire FindUsb()
    {
        var ports = usb.Length > 0 ? new List<string> { usb }
            : SerialPorts.OfVendor(BoxLink.Vendor).Where(p => p.HardwareId.Contains("PID_1001", StringComparison.OrdinalIgnoreCase)).Select(p => p.Port).ToList();
        if (ports.Count == 0) throw new IOException(T("no knob's USB port found"));
        string why = "";
        foreach (var p in ports)
        {
            Wire? w = null;
            try
            {
                w = new UsbWire(p);
                w.Greet(1500);
                return w;
            }
            catch (Exception ex) { w?.Dispose(); why = $"{p}: {ex.Message}"; }
        }
        throw new IOException(why);
    }

    /// <summary>Looks for knobs: its name (<c>bbknob.local</c>), then every address of this PC's networks (a /24 each)
    /// asked on port <see cref="Port"/>. The addresses that answer as a knob (one in use by another copy of the app
    /// answers <c>busy</c>: it counts).</summary>
    public static async Task<List<string>> Search(string? name = "bbknob.local")
    {
        var found = new List<string>();
        if (!string.IsNullOrWhiteSpace(name))
            try
            {
                var a = (await System.Net.Dns.GetHostAddressesAsync(name).WaitAsync(TimeSpan.FromSeconds(3)))
                    .FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork);
                if (a != null && await IsKnob(a.ToString())) found.Add(a.ToString());
            }
            catch { }
        var subnets = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up
                && n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork && !u.Address.ToString().StartsWith("169.254."))
            .Select(u => string.Join('.', u.Address.ToString().Split('.').Take(3)))
            .Distinct().Take(4).ToList();
        using var gate = new SemaphoreSlim(64);
        var tasks = subnets.SelectMany(net => Enumerable.Range(1, 254).Select(async i =>
        {
            string ip = $"{net}.{i}";
            await gate.WaitAsync();
            try { return await IsKnob(ip) ? ip : null; }
            finally { gate.Release(); }
        })).ToList();
        foreach (var ip in await Task.WhenAll(tasks))
            if (ip != null && !found.Contains(ip)) found.Add(ip);
        return found;
    }

    private static async Task<bool> IsKnob(string host)
    {
        try
        {
            using var client = new TcpClient();
            using var cts = new CancellationTokenSource(700);
            await client.ConnectAsync(host, Port, cts.Token);
            var stream = client.GetStream();
            await stream.WriteAsync(Encoding.ASCII.GetBytes("hello\n"), cts.Token);
            var buffer = new byte[64];
            using var read = new CancellationTokenSource(1200);
            int n = await stream.ReadAsync(buffer, read.Token);
            string answer = Encoding.ASCII.GetString(buffer, 0, n);
            return answer.StartsWith("bbknob") || answer.StartsWith("busy");
        }
        catch { return false; }
    }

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
