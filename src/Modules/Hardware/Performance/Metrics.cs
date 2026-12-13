using System.Globalization;

namespace DaisysApp.Applets.Hardware.Performance;

public enum Metric
{
    Cpu, CpuClock, Ram, RamUsed, Commit, Gpu, GpuClock, Vram, VramUsed, GpuTemp, GpuPower, GpuFan,
    DiskRead, DiskWrite, DiskActive, NetDown, NetUp, CpuTemp, CpuPower,
    // the load of a second, third and fourth graphics card, on PCs that have them (new ones go at the end: the log's columns follow this order)
    Gpu2, Gpu3, Gpu4,
    // thermal throttling, as flags (Throttle): a second's is why it's throttled, 0 = it isn't; a log row's average is
    // the share of its 10 seconds throttled and its peak every reason in them
    CpuThrottle, GpuThrottle,
}

/// <summary>Why the CPU or GPU was thermally throttled: a <see cref="Metric.CpuThrottle"/> or <see cref="Metric.GpuThrottle"/> value's bits.</summary>
public static class Throttle
{
    // CPU
    public const int TjMax = 1;        // a core at TjMax (Intel: LibreHardwareMonitor's distance to TjMax)
    public const int TempLimit = 2;    // AMD: Tctl at the 95 °C limit
    public const int ThermalZone = 4;  // Windows' thermal zone holding it back (passive cooling)
    // GPU (NVIDIA's clocks event reasons)
    public const int DriverThermal = 1;
    public const int HardwareThermal = 2;
    public const int HardwareSlowdown = 4;

    public static bool IsFlags(Metric m) => m is Metric.CpuThrottle or Metric.GpuThrottle;

    public static string Why(Metric m, int flags)
    {
        var why = new List<string>();
        if (m == Metric.CpuThrottle)
        {
            if ((flags & TjMax) != 0) why.Add(T("core at TjMax"));
            if ((flags & TempLimit) != 0) why.Add(T("at its temperature limit"));
            if ((flags & ThermalZone) != 0) why.Add(T("Windows thermal limit"));
        }
        else
        {
            if ((flags & HardwareThermal) != 0) why.Add(T("hardware thermal slowdown"));
            if ((flags & DriverThermal) != 0) why.Add(T("driver thermal slowdown"));
            if ((flags & HardwareSlowdown) != 0) why.Add(T("hardware slowdown"));
        }
        return string.Join(", ", why);
    }
}

/// <summary>What a metric is called, its unit, how it's shown, and the graph's fixed top (null = scale to the data).</summary>
public sealed record MetricInfo(Metric Id, string Key, string Name, string Unit, string Format, double? FixedMax) : DaisysApp.Shared.Charts.IGraphUnit
{
    public string Text(double v) => double.IsNaN(v) ? "—" : v.ToString(Format, CultureInfo.CurrentCulture) + (Unit == "%" ? "%" : " " + Unit);

    public static readonly IReadOnlyList<MetricInfo> All = new MetricInfo[]
    {
        new(Metric.Cpu, "cpu", "CPU", "%", "0", 100),
        new(Metric.CpuClock, "cpuClock", T("CPU clock"), "GHz", "0.00", null),
        new(Metric.Ram, "ram", T("RAM"), "%", "0", 100),
        new(Metric.RamUsed, "ramUsed", T("Memory in use"), "GB", "0.0", null),
        new(Metric.Commit, "commit", T("Committed memory"), "GB", "0.0", null),
        new(Metric.Gpu, "gpu", T("GPU"), "%", "0", 100),
        new(Metric.GpuClock, "gpuClock", T("GPU clock"), "MHz", "0", null),
        new(Metric.Vram, "vram", T("VRAM"), "%", "0", 100),
        new(Metric.VramUsed, "vramUsed", T("VRAM in use"), "GB", "0.0", null),
        new(Metric.GpuTemp, "gpuTemp", T("GPU temperature"), "°C", "0", 100),
        new(Metric.GpuPower, "gpuPower", T("GPU power"), "W", "0", null),
        new(Metric.GpuFan, "gpuFan", T("GPU fan"), "%", "0", 100),
        new(Metric.DiskRead, "diskRead", T("Disk read"), "MB/s", "0.0", null),
        new(Metric.DiskWrite, "diskWrite", T("Disk write"), "MB/s", "0.0", null),
        new(Metric.DiskActive, "diskActive", T("Busiest disk's active time"), "%", "0", 100),
        new(Metric.NetDown, "netDown", T("Download"), "Mbit/s", "0.0", null),
        new(Metric.NetUp, "netUp", T("Upload"), "Mbit/s", "0.0", null),
        new(Metric.CpuTemp, "cpuTemp", T("CPU temperature"), "°C", "0", 100),
        new(Metric.CpuPower, "cpuPower", T("CPU power"), "W", "0", null),
        new(Metric.Gpu2, "gpu2", T("GPU 2"), "%", "0", 100),
        new(Metric.Gpu3, "gpu3", T("GPU 3"), "%", "0", 100),
        new(Metric.Gpu4, "gpu4", T("GPU 4"), "%", "0", 100),
        new(Metric.CpuThrottle, "cpuThrottle", T("CPU throttling"), "", "0", null),
        new(Metric.GpuThrottle, "gpuThrottle", T("GPU throttling"), "", "0", null),
    };

    /// <summary>Bytes per GB as Windows counts them (Task Manager, Explorer): 1024³.</summary>
    public const double GB = 1024d * 1024 * 1024;

    public static MetricInfo Of(Metric m) => All[(int)m];
}

/// <summary>One graph in a history window: metrics with the same unit, drawn together.</summary>
public sealed record GraphSpec(string Title, params Metric[] Metrics)
{
    /// <summary>The lines' names in its legend, in the metrics' order; null = the metrics' names.</summary>
    public string[]? Names { get; init; }

    /// <summary>Thermal throttling marked on its timeline, with why in its header.</summary>
    public bool Throttling { get; init; }
}

/// <summary>A tile on the page, and the history window it opens. The tile's graph is the first one.</summary>
public sealed record MetricGroup(string Title, GraphSpec[] Graphs, bool ShowProcesses)
{
    /// <summary>Stable name for settings (tile order, widgets): not the title, which is translated.</summary>
    public string Key { get; init; } = "";

    public Metric[] Graph => Graphs[0].Metrics;
    public IEnumerable<Metric> AllMetrics => Graphs.SelectMany(g => g.Metrics);

    public static readonly MetricGroup Cpu = new("CPU", new GraphSpec[] { new("CPU", Metric.Cpu), new(T("CPU clock"), Metric.CpuClock) }, true) { Key = "cpu" };
    public static readonly MetricGroup Gpu = new("GPU", new GraphSpec[] { new("GPU", Metric.Gpu), new(T("GPU clock"), Metric.GpuClock), new(T("GPU power"), Metric.GpuPower) }, false) { Key = "gpu" };
    public static readonly MetricGroup Memory = new(T("RAM"), new GraphSpec[] { new(T("RAM"), Metric.Ram), new(T("In use and committed"), Metric.RamUsed, Metric.Commit) }, true) { Key = "memory" };
    public static readonly MetricGroup Vram = new(T("VRAM"), new GraphSpec[] { new(T("VRAM"), Metric.Vram), new(T("VRAM in use"), Metric.VramUsed) }, false) { Key = "vram" };
    public static readonly MetricGroup Disk = new(T("Disk"), new GraphSpec[] { new(T("Read and write (all disks)"), Metric.DiskRead, Metric.DiskWrite), new(T("Busiest disk's active time"), Metric.DiskActive) }, false) { Key = "disk" };
    public static readonly MetricGroup Network = new(T("Network"), new GraphSpec[] { new(T("Download and upload"), Metric.NetDown, Metric.NetUp) }, false) { Key = "network" };
    public static readonly MetricGroup Temperature = new(T("Temps"), new GraphSpec[]
    {
        new(T("CPU & GPU Temps"), Metric.CpuTemp, Metric.GpuTemp) { Names = new[] { "CPU", "GPU" }, Throttling = true },
        new(T("CPU and GPU power"), Metric.CpuPower, Metric.GpuPower),
        new(T("GPU fan"), Metric.GpuFan),
    }, false) { Key = "temperature" };

    public static readonly IReadOnlyList<MetricGroup> All = new[] { Cpu, Gpu, Memory, Vram, Disk, Network, Temperature };

    public static MetricGroup? ByKey(string? key) => All.FirstOrDefault(g => g.Key == key);
}

/// <summary>Every metric at one moment (NaN where it isn't available on this PC).</summary>
public sealed class PerfSample
{
    public PerfSample(DateTime time)
    {
        Time = time;
        Values = new double[MetricInfo.All.Count];
        Array.Fill(Values, double.NaN);
    }

    public DateTime Time { get; }
    public double[] Values { get; }
    public double this[Metric m]
    {
        get => Values[(int)m];
        set => Values[(int)m] = value;
    }

    public double[] Cores { get; set; } = Array.Empty<double>();
    /// <summary>The disk with the highest active time, e.g. "Disk 1 (D:)".</summary>
    public string BusiestDisk { get; set; } = "";

    public int Processes { get; set; }
    public int Threads { get; set; }
}

/// <summary>One process's figures at the last process sample.</summary>
/// <param name="GpuEngine">The GPU and engine it's using most, as Task Manager shows it ("GPU 0 - 3D"), or "" if none.</param>
/// <param name="Net">Its share of all the PC's network traffic since the last sample, in %; NaN when it can't be read (<see cref="NetTrace"/>).</param>
/// <param name="NetMbps">Its network traffic (sent and received) in Mbit/s; NaN when it can't be read.</param>
public sealed record ProcessSample(int Pid, string Name, double Cpu, double MemoryMB, double Gpu, double VramMB, double IoMBps, int Threads, string GpuEngine = "", double Net = double.NaN, double NetMbps = double.NaN);
