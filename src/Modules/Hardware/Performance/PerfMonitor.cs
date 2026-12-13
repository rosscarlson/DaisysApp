using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using DaisysApp.Logging;
using DaisysApp.Shared.Hardware;
using static DaisysApp.Shared.Win32.Native;

namespace DaisysApp.Applets.Hardware.Performance;

/// <summary>
/// Samples the PC once a second on a background thread (CPU, memory, GPU, disk, network, temperature) and the process
/// list every couple of seconds (every 10 s while the tab isn't showing). Keeps the last 10 minutes in memory for the
/// live graphs and hands 10-second summaries to the log.
/// </summary>
public sealed partial class PerfMonitor : IDisposable
{
    public const int LiveSeconds = 600;
    private const int ProcessHistorySeconds = 600;

    private readonly object gate = new();
    private readonly LinkedList<PerfSample> live = new();
    private readonly Dictionary<int, LinkedList<(DateTime Time, ProcessSample Sample)>> processHistory = new();
    private readonly PerfLog log;
    private Thread? thread;
    private volatile bool running;
    private Nvml? nvml;
    private IDisposable? sensorUse;
    private PdhQuery? system, processes;
    private readonly NetTrace net = new();
    private long netTaken;
    private bool processV2;
    private long nextProcessSample;
    private IReadOnlyList<ProcessSample> lastProcesses = Array.Empty<ProcessSample>();

    public PerfMonitor(PerfLog log)
    {
        this.log = log;
        SeedFromLog();
    }

    /// <summary>
    /// Fills the live 10 minutes from the log, so a restart doesn't leave the tiles and live graphs empty: each logged
    /// 10-second average stands in for the seconds it covers until real readings take over.
    /// </summary>
    private void SeedFromLog()
    {
        try
        {
            var now = DateTime.Now;
            foreach (var row in log.Read(now.AddSeconds(-LiveSeconds), now))
                for (int i = 0; i < LogAggregator.Seconds; i++)
                {
                    var s = new PerfSample(row.Time.AddSeconds(i));
                    Array.Copy(row.Avg, s.Values, s.Values.Length);
                    // throttling's peak is why (its average is only how much of the 10 seconds)
                    foreach (var m in new[] { Metric.CpuThrottle, Metric.GpuThrottle })
                        s[m] = row.Avg[(int)m] > 0 ? row.Max[(int)m] : row.Avg[(int)m];
                    live.AddLast(s);
                }
            while (live.Count > LiveSeconds) live.RemoveFirst();
        }
        catch (Exception ex) { ErrorLog.Write("Performance: reading the log at start", ex); }
    }

    /// <summary>Raised on the UI thread after each sample.</summary>
    public event Action<PerfSample>? Sampled;

    /// <summary>Raised on the UI thread after each process sample.</summary>
    public event Action<IReadOnlyList<ProcessSample>>? ProcessesSampled;

    /// <summary>Set while the tab is showing: processes are sampled every <see cref="ProcessIntervalMs"/> instead of every 10 s.</summary>
    public volatile bool Watching;

    /// <summary>How often the process list refreshes while the tab is showing (Performance → gear), 500 ms or more.</summary>
    public volatile int ProcessIntervalMs = 1000;

    /// <summary>Takes the next process list straight away (when the tab is shown, or the rate changed).</summary>
    public void RefreshProcessesSoon() => nextProcessSample = 0;

    public SystemInfo Info { get; private set; } = new();

    /// <summary>Whether the process list's network column has figures (it needs the event-trace permission), and why not.</summary>
    public NetTrace.State NetStatus => net.Status;
    public string? NetError => net.Error;

    /// <summary>Tries the network trace again (after the permission was given, or it failed); true if it's running.</summary>
    public bool RetryNet()
    {
        if (net.Status == NetTrace.State.Running) return true;
        net.Start();
        netTaken = Environment.TickCount64;
        return net.Status == NetTrace.State.Running;
    }

    /// <summary>True while CPU temperature is coming from LibreHardwareMonitor.</summary>
    public bool HasCpuSensors => SensorHub.Connected;

    public IReadOnlyList<ProcessSample> LastProcesses
    {
        get { lock (gate) return lastProcesses; }
    }

    /// <summary>The samples of the last 10 minutes, oldest first.</summary>
    public List<PerfSample> Live()
    {
        lock (gate) return live.ToList();
    }

    /// <summary>One process's samples of the last 10 minutes (since Daisy's App started, if that's sooner).</summary>
    public List<(DateTime Time, ProcessSample Sample)> ProcessLive(int pid)
    {
        lock (gate) return processHistory.TryGetValue(pid, out var h) ? h.ToList() : new();
    }

    /// <summary>Every process's samples of the last 10 minutes, by process id.</summary>
    public Dictionary<int, List<(DateTime Time, ProcessSample Sample)>> AllProcessLive()
    {
        lock (gate) return processHistory.ToDictionary(p => p.Key, p => p.Value.ToList());
    }

    public void Start()
    {
        if (thread != null) return;
        sensorUse = SensorHub.Use(); // the Temps tile's CPU temperature (shared with the Sensors applet)
        running = true;
        thread = new Thread(Run) { IsBackground = true, Name = "DaisysApp-Performance", Priority = ThreadPriority.BelowNormal };
        thread.Start();
    }

    // ---------------------------------------------------------------- sampling

    private const string CpuUtil = @"\Processor Information(_Total)\% Processor Utility";
    private const string CpuPerf = @"\Processor Information(_Total)\% Processor Performance";
    private const string CpuFreq = @"\Processor Information(_Total)\Processor Frequency";
    private const string CoreUtil = @"\Processor Information(*)\% Processor Utility";
    // every disk separately: reads and writes are added up, and active time is the busiest disk's (an average over
    // all disks would hide one disk being flat out)
    private const string DiskRead = @"\PhysicalDisk(*)\Disk Read Bytes/sec";
    private const string DiskWrite = @"\PhysicalDisk(*)\Disk Write Bytes/sec";
    private const string DiskIdle = @"\PhysicalDisk(*)\% Idle Time";
    private const string NetDown = @"\Network Interface(*)\Bytes Received/sec";
    private const string NetUp = @"\Network Interface(*)\Bytes Sent/sec";
    private const string GpuEngine = @"\GPU Engine(*)\Utilization Percentage";
    private const string GpuAdapterMemory = @"\GPU Adapter Memory(*)\Dedicated Usage";
    private const string GpuProcessMemory = @"\GPU Process Memory(*)\Dedicated Usage";
    private const string Committed = @"\Memory\Committed Bytes";
    private const string ProcessCount = @"\System\Processes";
    private const string ThreadCount = @"\System\Threads";
    // ACPI thermal zones (laptops mostly): under 100 while one holds the processor back
    private const string ThermalPassive = @"\Thermal Zone Information(*)\% Passive Limit";

    private void Run()
    {
        try
        {
            nvml = Nvml.TryOpen();
            Info = SystemInfo.Read(nvml);
            system = new PdhQuery();
            foreach (var c in new[] { CpuUtil, CpuPerf, CpuFreq, CoreUtil, DiskRead, DiskWrite, DiskIdle, NetDown, NetUp, Committed, ProcessCount, ThreadCount, ThermalPassive })
                system.Add(c);
            if (nvml == null)
            {
                // without NVIDIA's library the GPU's numbers come from Windows' GPU counters (no temperature or power)
                system.Add(GpuEngine);
                system.Add(GpuAdapterMemory);
            }
            // a second (third…) graphics card's load comes from Windows' counters too; one-GPU PCs don't pay for them
            else if (Info.ExtraGpus.Count > 0) system.Add(GpuEngine);
            processes = CreateProcessQuery();
            if (processes != null) RetryNet();
            Log.Here.Info($"Sampling started: {Info.Cpu} ({Info.Cores} cores, {Info.Threads} threads), {Info.RamBytes / (1L << 30):0.#} GB; GPU {Info.Gpu} driver {Info.GpuDriver} via {(nvml != null ? "NVIDIA's library" : "Windows' counters")}{(Info.ExtraGpus.Count > 0 ? $", {Info.ExtraGpus.Count} more GPUs" : "")}; per-program counters {(processes != null ? "on" : "off")}; network per program {(net.Status == NetTrace.State.Running ? "on" : $"off ({net.Status}: {net.Error})")}; {Info.Windows}");
            system.Collect();
            processes?.Collect();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Performance monitor start", ex);
            return;
        }

        var aggregate = new LogAggregator();
        // the system sample every second, the process list at its own rate: it sleeps until the next one is due (since
        // 4.0.0: it woke every 250 ms to look), at most a second, so a process list asked for soon comes within one
        long nextSystem = Environment.TickCount64 + 1000;
        while (running)
        {
            long due = Math.Min(nextSystem, Interlocked.Read(ref nextProcessSample));
            Thread.Sleep((int)Math.Clamp(due - Environment.TickCount64, 1, 1000));
            long now = Environment.TickCount64;
            try
            {
                IReadOnlyList<ProcessSample>? procs = null;
                if (now >= nextProcessSample)
                {
                    procs = SampleProcesses(DateTime.Now);
                    nextProcessSample = now + (Watching ? Math.Max(500, ProcessIntervalMs) : 10000) - 50;
                    lock (gate) lastProcesses = procs;
                    aggregate.AddProcesses(procs);
                    Application.Current?.Dispatcher.BeginInvoke(() => ProcessesSampled?.Invoke(procs));
                }
                if (now < nextSystem) continue;
                nextSystem = now > nextSystem + 5000 ? now + 1000 : nextSystem + 1000; // after sleep / a long stall, start again

                var sample = Sample();

                lock (gate)
                {
                    live.AddLast(sample);
                    while (live.Count > LiveSeconds) live.RemoveFirst();
                }
                if (aggregate.Due(sample.Time)) log.Append(aggregate.Take());
                aggregate.Add(sample);

                Application.Current?.Dispatcher.BeginInvoke(() =>
                {
                    Sampled?.Invoke(sample);
                });
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Performance sample", ex);
                Thread.Sleep(2000);
            }
        }
    }

    private PerfSample Sample()
    {
        var s = new PerfSample(DateTime.Now);
        var q = system!;
        q.Collect();

        s[Metric.Cpu] = Math.Clamp(q.Value(CpuUtil), 0, 100);
        double perf = q.Value(CpuPerf), freq = q.Value(CpuFreq);
        s[Metric.CpuClock] = perf * freq / 100 / 1000;
        s.Cores = q.Values(CoreUtil)
            .Where(p => !p.Key.Contains("_Total", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => CoreOrder(p.Key))
            .Select(p => Math.Clamp(p.Value, 0, 100)).ToArray();

        var mem = Memory();
        if (mem.ullTotalPhys > 0)
        {
            double used = mem.ullTotalPhys - mem.ullAvailPhys;
            s[Metric.Ram] = used / mem.ullTotalPhys * 100;
            s[Metric.RamUsed] = used / MetricInfo.GB;
        }
        s[Metric.Commit] = q.Value(Committed) / MetricInfo.GB;
        if (SensorHub.Latest is { } hw)
        {
            s[Metric.CpuTemp] = HardwareMonitor.CpuTemp(hw);
            s[Metric.CpuPower] = HardwareMonitor.CpuPower(hw);
        }

        if (nvml != null)
        {
            s[Metric.Gpu] = nvml.Utilization().Gpu;
            s[Metric.GpuTemp] = nvml.TemperatureC();
            s[Metric.GpuPower] = nvml.PowerW();
            s[Metric.GpuFan] = nvml.FanPercent();
            s[Metric.GpuClock] = nvml.ClockMHz();
            s[Metric.GpuThrottle] = nvml.ClockReasons() is ulong reasons ? GpuThrottle(reasons) : double.NaN;
            var (vramUsed, vramTotal) = nvml.Memory();
            s[Metric.VramUsed] = vramUsed / MetricInfo.GB;
            s[Metric.Vram] = vramUsed / vramTotal * 100;
        }
        else
        {
            // like Task Manager: the busiest engine type (3D, copy, video decode…) across all processes
            s[Metric.Gpu] = Math.Clamp(EngineTypes(q.Values(GpuEngine)).Values.DefaultIfEmpty(double.NaN).Max(), 0, 100);
            double used = q.Values(GpuAdapterMemory).Values.DefaultIfEmpty(double.NaN).Max();
            s[Metric.VramUsed] = used / MetricInfo.GB;
            if (Info.VramBytes > 0) s[Metric.Vram] = used / Info.VramBytes * 100;
        }

        if (SensorHub.Latest is { } gpuHw)
        {
            if (double.IsNaN(s[Metric.GpuTemp])) s[Metric.GpuTemp] = HardwareMonitor.GpuTemp(gpuHw);
            if (double.IsNaN(s[Metric.GpuPower])) s[Metric.GpuPower] = HardwareMonitor.GpuPower(gpuHw);
            if (double.IsNaN(s[Metric.GpuFan])) s[Metric.GpuFan] = HardwareMonitor.GpuFan(gpuHw);
        }

        if (Info.ExtraGpus.Count > 0)
        {
            var perAdapter = AdapterLoads(q.Values(GpuEngine));
            for (int i = 0; i < Info.ExtraGpus.Count; i++)
                s[Metric.Gpu2 + i] = perAdapter.TryGetValue(Info.ExtraGpus[i].Luid, out double load) ? Math.Clamp(load, 0, 100) : 0;
        }

        s[Metric.DiskRead] = Disks(q.Values(DiskRead)).Values.Sum() / 1e6;
        s[Metric.DiskWrite] = Disks(q.Values(DiskWrite)).Values.Sum() / 1e6;
        var active = Disks(q.Values(DiskIdle)).ToDictionary(p => p.Key, p => Math.Clamp(100 - p.Value, 0, 100));
        if (active.Count > 0)
        {
            var busiest = active.MaxBy(p => p.Value);
            s[Metric.DiskActive] = busiest.Value;
            s.BusiestDisk = DiskName(busiest.Key);
        }
        s[Metric.NetDown] = q.Values(NetDown).Values.Sum() * 8 / 1e6;
        s[Metric.NetUp] = q.Values(NetUp).Values.Sum() * 8 / 1e6;
        s.Processes = (int)SafeInt(q.Value(ProcessCount));
        s.Threads = (int)SafeInt(q.Value(ThreadCount));
        s[Metric.CpuThrottle] = CpuThrottle(SensorHub.Latest, q.Values(ThermalPassive));
        return s;
    }

    /// <summary>
    /// Why the CPU is thermally throttled now (<see cref="Throttle"/>'s bits, 0 = it isn't), NaN when nothing can tell:
    /// Intel's cores' distance to TjMax and AMD's Tctl from LibreHardwareMonitor, and Windows' thermal zones.
    /// </summary>
    private static double CpuThrottle(HwSnapshot? hw, Dictionary<string, double> zones)
    {
        int flags = 0;
        bool known = false;
        if (hw != null)
        {
            var distances = hw.Sensors
                .Where(x => x.Key.StartsWith("/intelcpu/", StringComparison.OrdinalIgnoreCase) && x.Name.EndsWith("Distance to TjMax", StringComparison.OrdinalIgnoreCase) && !double.IsNaN(x.Value))
                .Select(x => x.Value).ToList();
            if (distances.Count > 0)
            {
                known = true;
                if (distances.Min() <= 1) flags |= Throttle.TjMax;
            }
            else if (hw.Sensors.Any(x => x.Key.StartsWith("/amdcpu/", StringComparison.OrdinalIgnoreCase)) && HardwareMonitor.CpuTemp(hw) is var t && !double.IsNaN(t))
            {
                known = true;
                if (t >= 95) flags |= Throttle.TempLimit;
            }
        }
        if (zones.Count > 0)
        {
            known = true;
            if (zones.Values.Any(v => v < 100)) flags |= Throttle.ThermalZone;
        }
        return known ? flags : double.NaN;
    }

    /// <summary>NVIDIA's clocks event reasons as <see cref="Throttle"/>'s GPU bits: the thermal ones (a hardware
    /// slowdown that's the power brake isn't).</summary>
    private static double GpuThrottle(ulong reasons)
    {
        int flags = 0;
        if ((reasons & 0x20) != 0) flags |= Throttle.DriverThermal;
        if ((reasons & 0x40) != 0) flags |= Throttle.HardwareThermal;
        else if ((reasons & 0x08) != 0 && (reasons & 0x80) == 0) flags |= Throttle.HardwareSlowdown;
        return flags;
    }

    private static double SafeInt(double v) => double.IsNaN(v) ? 0 : v;

    private static Dictionary<string, double> Disks(Dictionary<string, double> instances) =>
        instances.Where(p => !p.Key.Equals("_Total", StringComparison.OrdinalIgnoreCase)).ToDictionary(p => p.Key, p => p.Value);

    /// <summary>"1 D: E:" → "Disk 1 (D: E:)", like Task Manager.</summary>
    private static string DiskName(string instance)
    {
        var parts = instance.Split(' ', 2);
        return parts.Length == 2 ? F("Disk {0} ({1})", parts[0], parts[1]) : F("Disk {0}", instance);
    }

    /// <summary>"0,11" → 11, so cores come out in order (0,10 would otherwise sort before 0,2).</summary>
    private static int CoreOrder(string instance)
    {
        var parts = instance.Split(',');
        return parts.Length == 2 && int.TryParse(parts[0], out int g) && int.TryParse(parts[1], out int c) ? g * 1000 + c : int.MaxValue;
    }

    [GeneratedRegex(@"pid_(\d+)_.*engtype_(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex EngineInstance();

    [GeneratedRegex(@"^pid_(\d+)_luid_(0x[0-9a-f]+)_(0x[0-9a-f]+)_.*engtype_(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex EngineWithAdapter();

    [GeneratedRegex(@"^pid_(\d+)_", RegexOptions.IgnoreCase)]
    private static partial Regex PidInstance();

    /// <summary>"GPU 0 - 3D" for an adapter LUID and engine type ("VideoDecode" → "Video Decode").</summary>
    private string EngineLabel(long luid, string engine)
    {
        string gpu = Info.Adapters.TryGetValue(luid, out var a) ? $"GPU {a.Index}" : "GPU";
        engine = Regex.Replace(engine.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ");
        return $"{gpu} - {engine}";
    }

    /// <summary>Each graphics card's load, like Task Manager: its busiest engine type (3D, copy, video decode…), by LUID.</summary>
    private static Dictionary<long, double> AdapterLoads(Dictionary<string, double> engines)
    {
        var byAdapterType = new Dictionary<(long, string), double>();
        foreach (var (name, v) in engines)
        {
            var m = EngineWithAdapter().Match(name);
            if (!m.Success) continue;
            long luid = (Convert.ToInt64(m.Groups[2].Value, 16) << 32) | Convert.ToInt64(m.Groups[3].Value, 16);
            var key = (luid, m.Groups[4].Value);
            byAdapterType[key] = byAdapterType.GetValueOrDefault(key) + v;
        }
        return byAdapterType.GroupBy(p => p.Key.Item1).ToDictionary(g => g.Key, g => g.Max(p => p.Value));
    }

    /// <summary>GPU engine instances summed per engine type.</summary>
    private static Dictionary<string, double> EngineTypes(Dictionary<string, double> engines)
    {
        var byType = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, v) in engines)
            if (EngineInstance().Match(name) is { Success: true } m) byType[m.Groups[2].Value] = byType.GetValueOrDefault(m.Groups[2].Value) + v;
        return byType;
    }

    // ---------------------------------------------------------------- processes

    private PdhQuery? CreateProcessQuery()
    {
        var q = new PdhQuery();
        // "Process V2" names instances "name:pid", so processes with the same name don't get mixed up (Windows 10 1809+)
        processV2 = q.Add(@"\Process V2(*)\% Processor Time");
        string cat = processV2 ? "Process V2" : "Process";
        if (!processV2 && !q.Add(@"\Process(*)\% Processor Time")) { q.Dispose(); return null; }
        q.Add($@"\{cat}(*)\Working Set - Private");
        q.Add($@"\{cat}(*)\IO Data Bytes/sec");
        q.Add($@"\{cat}(*)\Thread Count");
        if (!processV2) q.Add(@"\Process(*)\ID Process");
        q.Add(GpuEngine);
        q.Add(GpuProcessMemory);
        return q;
    }

    private IReadOnlyList<ProcessSample> SampleProcesses(DateTime time)
    {
        var q = processes;
        if (q == null) return Array.Empty<ProcessSample>();
        q.Collect();
        string cat = processV2 ? "Process V2" : "Process";
        var cpu = q.Values($@"\{cat}(*)\% Processor Time");
        var mem = q.Values($@"\{cat}(*)\Working Set - Private");
        var io = q.Values($@"\{cat}(*)\IO Data Bytes/sec");
        var threads = q.Values($@"\{cat}(*)\Thread Count");
        var ids = processV2 ? null : q.Values(@"\Process(*)\ID Process");

        // per process GPU: the busiest engine (adapter + engine type), like Task Manager; and dedicated video memory
        var gpu = new Dictionary<int, Dictionary<(long Luid, string Type), double>>();
        foreach (var (name, v) in q.Values(GpuEngine))
        {
            if (EngineWithAdapter().Match(name) is not { Success: true } m || !int.TryParse(m.Groups[1].Value, out int pid)) continue;
            long luid = (Convert.ToInt64(m.Groups[2].Value, 16) << 32) | Convert.ToInt64(m.Groups[3].Value, 16);
            var types = gpu.TryGetValue(pid, out var t) ? t : gpu[pid] = new();
            var key = (luid, m.Groups[4].Value);
            types[key] = types.GetValueOrDefault(key) + v;
        }
        var vram = new Dictionary<int, double>();
        foreach (var (name, v) in q.Values(GpuProcessMemory))
            if (PidInstance().Match(name) is { Success: true } m && int.TryParse(m.Groups[1].Value, out int pid)) vram[pid] = vram.GetValueOrDefault(pid) + v;

        // per process network: its share of every byte sent and received since the last sample, as Task Manager
        bool hasNet = net.Status == NetTrace.State.Running;
        var (netBytes, netTotal) = hasNet ? net.Take() : (new Dictionary<int, long>(), 0L);
        long tick = Environment.TickCount64;
        double netSeconds = Math.Max(0.1, (tick - netTaken) / 1000.0);
        netTaken = tick;

        int cores = Environment.ProcessorCount;
        var list = new List<ProcessSample>(cpu.Count);
        foreach (var (instance, cpuValue) in cpu)
        {
            if (instance.StartsWith("_Total", StringComparison.OrdinalIgnoreCase) || instance.StartsWith("Idle", StringComparison.OrdinalIgnoreCase)) continue;
            string name;
            int pid;
            if (processV2)
            {
                int colon = instance.LastIndexOf(':');
                if (colon < 0 || !int.TryParse(instance[(colon + 1)..], out pid)) continue;
                name = instance[..colon];
            }
            else
            {
                name = instance.Split('#')[0];
                pid = (int)SafeInt(ids!.GetValueOrDefault(instance, double.NaN));
            }
            if (pid == 0) continue;
            long sent = netBytes.GetValueOrDefault(pid);
            list.Add(new ProcessSample(pid, name,
                Math.Clamp(cpuValue / cores, 0, 100),
                mem.GetValueOrDefault(instance) / 1e6,
                gpu.TryGetValue(pid, out var g) && g.Count > 0 ? Math.Clamp(g.Values.Max(), 0, 100) : 0,
                vram.GetValueOrDefault(pid) / 1e6,
                io.GetValueOrDefault(instance) / 1e6,
                (int)threads.GetValueOrDefault(instance),
                g != null && g.Count > 0 && g.Values.Max() >= 0.05 ? EngineLabel(g.MaxBy(e => e.Value).Key.Luid, g.MaxBy(e => e.Value).Key.Type) : "",
                hasNet ? (netTotal > 0 ? sent * 100.0 / netTotal : 0) : double.NaN,
                hasNet ? sent * 8 / netSeconds / 1e6 : double.NaN));
        }

        lock (gate)
        {
            foreach (var p in list)
            {
                var h = processHistory.TryGetValue(p.Pid, out var x) ? x : processHistory[p.Pid] = new();
                h.AddLast((time, p));
                while (h.Count > 0 && (time - h.First!.Value.Time).TotalSeconds > ProcessHistorySeconds) h.RemoveFirst();
            }
            var gone = processHistory.Where(p => p.Value.Count == 0 || (time - p.Value.Last!.Value.Time).TotalSeconds > ProcessHistorySeconds).Select(p => p.Key).ToList();
            foreach (int pid in gone) processHistory.Remove(pid);
        }
        return list;
    }

    public void Dispose()
    {
        running = false;
        thread?.Join(3000);
        system?.Dispose();
        processes?.Dispose();
        net.Dispose();
        nvml?.Dispose();
        sensorUse?.Dispose();
    }

}
