using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using DaisysApp.Shared.Network;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// The round knob over the network (its own ESP32-S3, on WiFi: <c>bbknob.local</c>; Bluetooth later), on a thread of its
/// own: a TCP connection to its port <see cref="Port"/>, made again after a failure through Core's <see cref="RetryGuard"/>
/// (5 s, doubling to a minute). Lines, both ways (the firmware's side: <c>firmware/knob</c> in the ButtonBox repo):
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
    private volatile bool stopping;
    private volatile string host;

    /// <summary>Connected (its firmware's version), or null.</summary>
    public volatile string? Firmware;

    /// <summary>Which connection this is (one more each time it connects): what was sent before is gone.</summary>
    public volatile int Connection;

    /// <summary>A line from the knob (pick, fn, turn, home: <see cref="KnobSync"/>), on the UI thread.</summary>
    public event Action<string>? Received;

    /// <summary>Connected or lost (on the UI thread): on connecting, every page has to be sent.</summary>
    public event Action? Changed;

    public KnobLink(string host)
    {
        this.host = host;
        thread = new Thread(Run) { IsBackground = true, Name = "DaisysApp-ButtonBox-Knob" };
        thread.Start();
    }

    public string Host
    {
        get => host;
        set { host = value; guard.Reset(); Drop = true; wake.Set(); }
    }

    private volatile bool Drop;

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
            if (string.IsNullOrWhiteSpace(host) || !guard.Begin())
            {
                wake.WaitOne(string.IsNullOrWhiteSpace(host) ? Timeout.Infinite : (int)Math.Max(guard.Wait.TotalMilliseconds, 500));
                continue;
            }
            try
            {
                using var client = new TcpClient { NoDelay = true };
                var connect = client.ConnectAsync(host, Port);
                if (!connect.Wait(4000)) throw new IOException("no answer");
                using var stream = client.GetStream();
                Write(stream, Encoding.ASCII.GetBytes("hello\n"));
                var reader = new LineReader(client.Client);
                long until = Environment.TickCount64 + 3000;
                string? hello = null;
                while (hello == null && Environment.TickCount64 < until)
                {
                    string? l = reader.Next();
                    if (l == "busy") throw new IOException("in use by another copy of Daisy's App");
                    if (l != null && l.StartsWith("bbknob")) hello = l;
                    else if (!reader.Open) throw new IOException("closed");
                }
                if (hello == null) throw new IOException("not the knob");
                guard.Succeeded();
                Drop = false;
                outbox.Clear();
                Connection++;
                Firmware = hello.Length > 7 ? hello[7..].Trim() : "";
                log.Info($"Knob on {host}: firmware {Firmware}");
                Post(() => Changed?.Invoke());
                long heard = Environment.TickCount64, pinged = heard;
                while (!stopping && !Drop)
                {
                    while (outbox.TryDequeue(out var data)) Write(stream, data);
                    long now = Environment.TickCount64;
                    if (now - pinged > 5000) { Write(stream, Encoding.ASCII.GetBytes("ping\n")); pinged = now; }
                    if (now - heard > 15000) throw new IOException("stopped answering");
                    while (reader.Next() is { } line)
                    {
                        heard = Environment.TickCount64;
                        if (line != "pong") Post(() => Received?.Invoke(line));
                    }
                    if (!reader.Open) throw new IOException("closed");
                }
            }
            catch (Exception ex)
            {
                var wait = guard.Failed(ex is AggregateException a ? a.InnerException?.Message ?? ex.Message : ex.Message);
                log.Debug(() => $"Knob {host}: {ex.Message} (again in {wait.TotalSeconds:0} s)");
            }
            if (Firmware != null)
            {
                Firmware = null;
                log.Info($"Knob on {host} lost");
                Post(() => Changed?.Invoke());
            }
        }
    }

    private static void Write(NetworkStream s, byte[] data) => s.Write(data, 0, data.Length);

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

    /// <summary>Lines as they come, waiting up to 20 ms for bytes.</summary>
    private sealed class LineReader(Socket s)
    {
        private readonly byte[] buffer = new byte[256];
        private readonly StringBuilder line = new();
        private readonly Queue<string> lines = new();
        public bool Open { get; private set; } = true;

        public string? Next()
        {
            if (lines.Count > 0) return lines.Dequeue();
            if (!s.Poll(20_000, SelectMode.SelectRead)) return null;
            int n = s.Available == 0 ? 0 : s.Receive(buffer);
            if (n == 0) { Open = false; return null; }
            for (int i = 0; i < n; i++)
            {
                char c = (char)buffer[i];
                if (c is '\n' or '\r') { if (line.Length > 0) lines.Enqueue(line.ToString()); line.Clear(); }
                else if (line.Length < 200) line.Append(c);
            }
            return lines.Count > 0 ? lines.Dequeue() : null;
        }
    }

    private void Post(Action a)
    {
        if (ui != null) ui.Post(_ => a(), null); else a();
    }

    public void Dispose()
    {
        stopping = true;
        wake.Set();
        thread.Join(500);
    }
}
