using System.Globalization;
using System.Windows;
using System.Windows.Media;
using DaisysApp.Shared.Live;
using static DaisysApp.Applets.ButtonBox.WDraw;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>A series on a hardware widget's graph: its figure and colour.</summary>
internal sealed record Series(Func<HardwareReading, double> Of, Color Color);

/// <summary>
/// The PC's figures from Hardware → Performance (Core's <see cref="HardwareFeed"/>: measured there once a second, not
/// again here): the main figure large at the top right (eased from the last second to the newest), a line under the
/// title, and the last minute's graph, sliding left smoothly as each second comes in.
/// </summary>
internal sealed class MetricWidget : LiveWidget
{
    private readonly string title;
    private readonly Func<LiveData, string> main;
    private readonly Func<HardwareReading, string>? sub;
    private readonly Series[] series;
    private readonly double? max;
    private readonly double least;

    /// <param name="max">The graph's fixed top (100 for %), or null: the highest value of the minute.</param>
    /// <param name="least">The lowest top when it scales (so a quiet line isn't drawn as a mountain).</param>
    public MetricWidget(string title, Func<LiveData, string> main, Func<HardwareReading, string>? sub, double? max, double least, params Series[] series)
    {
        this.title = title;
        this.main = main;
        this.sub = sub;
        this.max = max;
        this.least = least;
        this.series = series;
    }

    public override int Fps(LiveData data) => data.Hw.Length == 0 ? 1 : 10;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        double top = Titled(d, r, title);
        if (data.Hw.Length == 0) { Note(d, r, T("Hardware → Performance isn't measuring")); return; }
        double u = Unit(r);
        // the figure, top right
        // the figure, top right, as big as fits beside the title
        string figure = main(data);
        double size = Fit(figure, Math.Clamp(u * 0.26, 14, 72), Black, r.Width - TitleWidth(r, title) - u * 0.14);
        Put(d, figure, r.Right - u * 0.06, r.Y + u * 0.02, size, Black, White, 2);
        size = Math.Max(size, Math.Clamp(u * 0.26, 14, 72) * 0.8);
        double y = top;
        if (sub != null && r.Height > 70)
        {
            double s = Math.Clamp(u * 0.075, 9, 15);
            Put(d, sub(data.Hw[^1]), r.X + s * 0.9, y, s, Semi, Grey, 0, r.Width * 0.55);
        }
        var area = new Rect(r.X + 6, r.Y + Math.Max(size * 1.15, y - r.Y + u * 0.12), r.Width - 12, 0);
        area.Height = Math.Max(0, r.Bottom - 6 - area.Y);
        // the grid: a line a quarter of the way up each
        for (int k = 1; k < 4; k++)
        {
            double gy = Math.Round(area.Bottom - area.Height * k / 4) + 0.5;
            d.DrawLine(P(Dim, 1), new Point(area.X, gy), new Point(area.Right, gy));
        }
        var lines = series.Select(s => Last(data.Hw, s.Of)).ToArray();
        double graphTop = max ?? Top(lines.SelectMany(v => v), least);
        for (int k = lines.Length - 1; k >= 0; k--)
            Graph(d, area, lines[k], data.Ease, graphTop, series[k].Color, fill: lines.Length == 1, width: u > 200 ? 2.5 : 2);
    }
}

/// <summary>Every CPU core's (thread's) load as a bar, eased between seconds; the whole CPU's figure at the top.</summary>
internal sealed class CoresWidget : LiveWidget
{
    public override int Fps(LiveData data) => data.Hw.Length == 0 ? 1 : 10;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        double top = Titled(d, r, T("CPU cores"));
        if (data.Hw.Length == 0) { Note(d, r, T("Hardware → Performance isn't measuring")); return; }
        double u = Unit(r);
        double size = Math.Clamp(u * 0.26, 14, 72);
        Put(d, Pct(data.Eased(h => h.Cpu)), r.Right - u * 0.06, r.Y + u * 0.02, size, Black, White, 2);
        var now = data.Hw[^1].Cores;
        var was = data.Hw.Length > 1 ? data.Hw[^2].Cores : now;
        int n = now.Length;
        if (n == 0) return;
        var area = new Rect(r.X + 8, r.Y + Math.Max(size * 1.15, top - r.Y + 4), r.Width - 16, 0);
        area.Height = Math.Max(0, r.Bottom - 8 - area.Y);
        // two rows of bars when there are many cores and room
        int rows = n > 16 && area.Height > 60 ? 2 : 1;
        int per = (n + rows - 1) / rows;
        double gap = Math.Max(1, Math.Min(4, area.Width / per * 0.2));
        double bw = (area.Width - gap * (per - 1)) / per, bh = (area.Height - gap * 2 * (rows - 1)) / rows;
        for (int i = 0; i < n; i++)
        {
            double v = i < was.Length && !double.IsNaN(was[i]) ? was[i] + (now[i] - was[i]) * data.Ease : now[i];
            int row = i / per, col = i % per;
            // whole pixels: crisp, and they pack small for the box
            double bx = Math.Round(area.X + col * (bw + gap)), bx2 = Math.Round(area.X + col * (bw + gap) + bw);
            var b = new Rect(bx, Math.Round(area.Y + row * (bh + gap * 2)), Math.Max(1, bx2 - bx), Math.Round(bh));
            Bar(d, b, v / 100, v > 90 ? Red : v > 60 ? Yellow : Cyan, up: true);
        }
    }

    private static string Pct(double v) => double.IsNaN(v) ? "—" : $"{v:0}%";
}

/// <summary>The hardware widgets, as the catalogue makes them.</summary>
internal static class HardwareWidgets
{
    private static string Pct(double v) => double.IsNaN(v) ? "—" : $"{v:0}%";
    private static string N(double v, string f) => double.IsNaN(v) ? "—" : v.ToString(f, CultureInfo.CurrentCulture);

    /// <summary>MB/s or GB/s, Mbit/s or Gbit/s, short.</summary>
    private static string Rate(double v, string unit, string big)
    {
        if (double.IsNaN(v)) return "—";
        if (v >= 1000) return (v / 1000).ToString(v >= 10000 ? "0" : "0.0", CultureInfo.CurrentCulture) + " " + big;
        return v.ToString(v >= 100 ? "0" : v >= 10 ? "0.0" : "0.00", CultureInfo.CurrentCulture) + " " + unit;
    }

    public static LiveWidget Cpu() => new MetricWidget(T("CPU"), d => Pct(d.Eased(h => h.Cpu)),
        h => string.Join("  ", new[] { double.IsNaN(h.CpuClock) ? null : N(h.CpuClock, "0.00") + " GHz", double.IsNaN(h.CpuTemp) ? null : TempC(h.CpuTemp) }.Where(x => x != null)),
        100, 0, new Series(h => h.Cpu, Cyan));

    public static LiveWidget Gpu() => new MetricWidget(T("GPU"), d => Pct(d.Eased(h => h.Gpu)),
        h => string.Join("  ", new[] { double.IsNaN(h.GpuClock) ? null : N(h.GpuClock, "0") + " MHz", double.IsNaN(h.GpuTemp) ? null : TempC(h.GpuTemp) }.Where(x => x != null)),
        100, 0, new Series(h => h.Gpu, Green));

    public static LiveWidget Ram() => new MetricWidget(T("RAM"), d => Pct(d.Eased(h => h.Ram)),
        h => $"{N(h.RamUsedGb, "0.0")} / {N(h.RamTotalGb, "0")} GB", 100, 0, new Series(h => h.Ram, Purple));

    public static LiveWidget Vram() => new MetricWidget(T("VRAM"), d => Pct(d.Eased(h => h.Vram)),
        h => $"{N(h.VramUsedGb, "0.0")} / {N(h.VramTotalGb, "0")} GB", 100, 0, new Series(h => h.Vram, Yellow));

    public static LiveWidget Disk() => new MetricWidget(T("Disk"), d => Pct(d.Eased(h => h.DiskActive)),
        h => F("R {0}  W {1}", Rate(h.DiskRead, "MB/s", "GB/s"), Rate(h.DiskWrite, "MB/s", "GB/s")), null, 5,
        new Series(h => h.DiskRead, Cyan), new Series(h => h.DiskWrite, Red));

    public static LiveWidget Network() => new MetricWidget(T("Network"), d => Rate(d.Eased(h => h.NetDown), "Mb/s", "Gb/s"),
        h => "↑ " + Rate(h.NetUp, "Mb/s", "Gb/s"), null, 1, new Series(h => h.NetDown, Cyan), new Series(h => h.NetUp, Red));

    public static LiveWidget Temps() => new MetricWidget(T("Temps"),
        d => F("{0} {1}", TempC(d.Eased(h => h.CpuTemp)), TempC(d.Eased(h => h.GpuTemp))),
        _ => T("CPU · GPU"), 100, 0, new Series(h => h.CpuTemp, Red), new Series(h => h.GpuTemp, Green));

    public static LiveWidget Cores() => new CoresWidget();
}
