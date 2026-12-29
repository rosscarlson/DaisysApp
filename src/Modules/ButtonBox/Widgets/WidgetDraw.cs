using System.Collections.Concurrent;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using DaisysApp.Shared.Live;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>What a widget draws from, the same for every widget in a frame: the PC's last seconds (Hardware →
/// Performance, once a second) and how far the newest second has eased in (0 → 1 over a second: values and graphs move
/// smoothly between samples), and the game's newest frame (SimEffects).</summary>
internal sealed class LiveData
{
    public long Ms;
    public HardwareReading[] Hw = Array.Empty<HardwareReading>();
    public double Ease = 1;
    public SimReading? Sim;
    public bool SimProvided;
    /// <summary>(4.33.0h) Star Citizen's newest frame (null: none), and why there's none.</summary>
    public ScReading? Sc;
    public string ScStatus = "";

    /// <summary>(4.33.0b) The screen's brightness (%), whether it's off, and what changes it ("Knob 1"; null: nothing).</summary>
    public int Brightness = 100;
    public bool ScreenOff;
    public string? BrightnessBy;
    /// <summary>(4.33.0f) The same for the round knob's screen.</summary>
    public int KnobBrightness = 80;
    public bool KnobScreenOff;
    public string? KnobBrightnessBy;

    /// <summary>(4.33.0b) The page's name, and what's being pressed (its Description; null: nothing), for the header.</summary>
    public string PageName = "";
    /// <summary>(4.33.0g) The profile's names for its switches and knobs (by control id), for the Bindings widget.</summary>
    public IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>();
    public string? Saying;
    /// <summary>(4.34.0p) Whether a box input is lit now (held, or a knob turned in the last moment), and which switches
    /// and knobs the box reads the other way (a bit each), for the inputs widgets.</summary>
    public Func<string, bool> IsLit = _ => false;
    public int FlipSwitches, FlipKnobs;
    public static readonly bool Mph = !RegionInfo.CurrentRegion.IsMetric;

    /// <summary>A figure eased from the second before to the newest (NaN: none).</summary>
    public double Eased(Func<HardwareReading, double> of)
    {
        if (Hw.Length == 0) return double.NaN;
        double now = of(Hw[^1]);
        if (Hw.Length < 2 || double.IsNaN(now)) return now;
        double was = of(Hw[^2]);
        return double.IsNaN(was) ? now : was + (now - was) * Ease;
    }
}

/// <summary>A widget on a screen page: drawn into its own rectangle (0, 0 at its top left) as often as its
/// <see cref="Fps"/> says, only the pixels that changed going to the box.</summary>
internal abstract class LiveWidget
{
    /// <summary>Frames a second now (1 while there's nothing moving).</summary>
    public abstract int Fps(LiveData data);

    /// <summary>What it shows, to tell whether it changed (null: draw it every frame); the same as the last frame's:
    /// not drawn again.</summary>
    public virtual object? Key(LiveData data) => null;

    /// <summary>It shows the game's telemetry (SimEffects reads the game while it's on the box).</summary>
    public virtual bool UsesSim => false;

    /// <summary>(4.33.0h) It shows Star Citizen's telemetry (read while it's on the box).</summary>
    public virtual bool UsesSc => false;

    public abstract void Draw(DrawingContext d, Rect r, LiveData data);
}

/// <summary>The widgets' look: the knob's and the touchscreen's (black, a dark navy tile, cyan #1EB2E6, red #FF3020,
/// Segoe UI Black / Bold), flat colours (they pack small for the box).</summary>
internal static class WDraw
{
    public static readonly Color Tile = Color.FromRgb(0, 0, 0), Edge = Color.FromRgb(36, 40, 48), Track = Color.FromRgb(16, 34, 66), Navy = Color.FromRgb(12, 70, 160), Cyan = Color.FromRgb(30, 178, 230),
        Red = Color.FromRgb(255, 48, 32), White = Color.FromRgb(240, 240, 240), Grey = Color.FromRgb(120, 128, 140),
        Dim = Color.FromRgb(40, 52, 72), Green = Color.FromRgb(60, 210, 90), Yellow = Color.FromRgb(245, 200, 40),
        Orange = Color.FromRgb(255, 140, 30), Blue = Color.FromRgb(70, 130, 255), Purple = Color.FromRgb(170, 90, 255);

    public static readonly Typeface Black = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);
    public static readonly Typeface Bold = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    public static readonly Typeface Semi = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    private static readonly ConcurrentDictionary<Color, SolidColorBrush> brushes = new();
    private static readonly ConcurrentDictionary<(Color, double), Pen> pens = new();

    public static SolidColorBrush B(Color c) => brushes.GetOrAdd(c, k => { var b = new SolidColorBrush(k); b.Freeze(); return b; });

    public static Pen P(Color c, double w) => pens.GetOrAdd((c, w), k =>
    {
        var p = new Pen(B(k.Item1), k.Item2) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        p.Freeze();
        return p;
    });

    /// <summary>Colour <paramref name="c"/> at <paramref name="a"/> over the tile (solid: packs as one colour).</summary>
    public static Color Over(Color c, double a, Color? under = null)
    {
        var u = under ?? Tile;
        return Color.FromRgb((byte)(u.R + (c.R - u.R) * a), (byte)(u.G + (c.G - u.G) * a), (byte)(u.B + (c.B - u.B) * a));
    }

    public static FormattedText Text(string s, double size, Typeface face, Color c) =>
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, face, Math.Max(1, size), B(c), 1.0);

    /// <summary>Text with its top at y: left of x (align 0), centred on it (1) or ending at it (2); its width.</summary>
    public static double Put(DrawingContext d, string s, double x, double y, double size, Typeface face, Color c, int align = 0, double maxWidth = 0)
    {
        var t = Text(s, size, face, c);
        if (maxWidth > 0 && t.Width > maxWidth) { t.MaxTextWidth = maxWidth; t.MaxLineCount = 1; t.Trimming = TextTrimming.CharacterEllipsis; }
        double w = Math.Min(t.Width, maxWidth > 0 ? maxWidth : double.MaxValue);
        d.DrawText(t, new Point(align == 0 ? x : align == 1 ? x - w / 2 : x - w, y));
        return w;
    }

    /// <summary>The size (at most <paramref name="size"/>) at which the text fits in <paramref name="width"/>.</summary>
    public static double Fit(string s, double size, Typeface face, double width)
    {
        double w = Text(s, size, face, White).Width;
        return w <= width || w <= 0 ? size : Math.Max(6, size * width / w);
    }

    /// <summary>Text centred on (x, y) both ways, by its cap height (digits sit in the middle).</summary>
    public static void Centred(DrawingContext d, string s, double x, double y, double size, Typeface face, Color c)
    {
        var t = Text(s, size, face, c);
        d.DrawText(t, new Point(x - t.Width / 2, y - t.Baseline + size * 0.36));
    }

    // The look (4.33.0m), the knob's: black everywhere; boxes are a black inside with a thin outline (navy, or the
    // state's colour), never a solid fill; gauges are thin lines on a dark navy track, the part filled only a dark
    // tint of its colour with the colour as its outline; cyan letter-spaced capitals for labels, white for figures,
    // grey for what's less important, red/yellow only for warnings. New widgets use Panel, Bar, Track and these.

    /// <summary>A box inside a widget: black with a thin outline (navy unless a colour is given).</summary>
    public static void Panel(DrawingContext d, Rect r, double radius = 6, Color? edge = null, double width = 1.2)
    {
        if (r.Width <= 2 || r.Height <= 2) return;
        var i = new Rect(r.X + width / 2, r.Y + width / 2, r.Width - width, r.Height - width);
        d.DrawRoundedRectangle(Brushes.Black, P(edge ?? Navy, width), i, radius, radius);
    }

    /// <summary>A lit box: a dark tint of its colour inside, the colour as its outline.</summary>
    public static void Lit(DrawingContext d, Rect r, Color c, double radius = 5, double tint = 0.22)
    {
        if (r.Width <= 2 || r.Height <= 2) return;
        var i = new Rect(r.X + 0.6, r.Y + 0.6, r.Width - 1.2, r.Height - 1.2);
        d.DrawRoundedRectangle(B(Over(c, tint)), P(c, 1.2), i, radius, radius);
    }

    public static void Card(DrawingContext d, Rect r)
    {
        d.DrawRectangle(Brushes.Black, null, r);
        d.DrawRoundedRectangle(null, P(Edge, 1), new Rect(r.X + 0.5, r.Y + 0.5, Math.Max(0, r.Width - 1), Math.Max(0, r.Height - 1)), 8, 8);
    }

    /// <summary>The scale for a widget's text: its short side, so it reads the same at any size.</summary>
    public static double Unit(Rect r) => Math.Min(r.Height, r.Width * 0.8);

    /// <summary>How far a widget's title reaches from its left edge.</summary>
    public static double TitleWidth(Rect r, string title)
    {
        double size = Math.Clamp(Unit(r) * 0.08, 9, 15), x = size * 0.9;
        foreach (var ch in title.ToUpperInvariant()) x += Text(ch.ToString(), size, Bold, Cyan).WidthIncludingTrailingWhitespace + size * 0.12;
        return x;
    }

    /// <summary>The tile and its title, letter-spaced capitals at the top left; the y under it.</summary>
    public static double Titled(DrawingContext d, Rect r, string title, Color? c = null)
    {
        Card(d, r);
        double size = Math.Clamp(Unit(r) * 0.08, 9, 15);
        double x = r.X + size * 0.9;
        foreach (var ch in title.ToUpperInvariant())
        {
            var t = Text(ch.ToString(), size, Bold, c ?? Cyan);
            d.DrawText(t, new Point(x, r.Y + size * 0.6));
            x += t.WidthIncludingTrailingWhitespace + size * 0.12;
        }
        return r.Y + size * 2.1;
    }

    // (4.33.0n) why the widget being drawn has nothing to show (one widget at a time on each thread)
    [ThreadStatic] private static string? problem;
    // (4.34.0r) the game is running, the widget just has nothing to show yet (not in a ship…): the standby icon
    [ThreadStatic] private static bool idle;

    /// <summary>The widget has nothing to show (no data): it's drawn as the red error icon only, and
    /// <paramref name="s"/> (why) is shown in the module's tab, not on the box (4.33.0n; it was text on the widget).</summary>
    public static void Note(DrawingContext d, Rect r, string s) => problem ??= s;

    /// <summary>(4.34.0r) The game is running but the widget has nothing to show now (loading, in the menus, not at a
    /// ship's controls): drawn as the blue standby icon, <paramref name="s"/> shown in the tab.</summary>
    public static void Standby(DrawingContext d, Rect r, string s)
    {
        if (problem != null) return;
        problem = s;
        idle = true;
    }

    /// <summary>(4.34.0r) Whether the last widget <see cref="Show"/> drew was on standby (not an error).</summary>
    [ThreadStatic] public static bool LastIdle;

    /// <summary>(4.33.0n) Draws a widget: as it draws itself, or, when it has nothing to show (<see cref="Note"/>),
    /// black with the red error icon in its middle; why, or null.</summary>
    public static string? Show(LiveWidget w, DrawingContext d, Rect r, LiveData data)
    {
        problem = null;
        idle = false;
        var g = new DrawingGroup();
        using (var gd = g.Open()) w.Draw(gd, r, data);
        string? why = problem;
        LastIdle = why != null && idle;
        problem = null;
        idle = false;
        if (why == null) d.DrawDrawing(g);
        else
        {
            d.DrawRectangle(Brushes.Black, null, r);
            var c = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            double radius = Math.Clamp(Math.Min(r.Width, r.Height) * 0.16, 9, 40);
            if (LastIdle) StandbyIcon(d, c, radius); else ErrorIcon(d, c, radius);
        }
        return why;
    }

    /// <summary>(4.33.0n) The error icon: a red ring on a dark red tint, a red "!" in it.</summary>
    public static void ErrorIcon(DrawingContext d, Point c, double radius)
    {
        double w = Math.Max(1.5, radius * 0.1);
        d.DrawEllipse(B(Over(Red, 0.22)), P(Red, w), c, radius - w / 2, radius - w / 2);
        double bar = Math.Max(2, radius * 0.17);
        d.DrawRoundedRectangle(B(Red), null, new Rect(c.X - bar / 2, c.Y - radius * 0.52, bar, radius * 0.66), bar / 2, bar / 2);
        d.DrawEllipse(B(Red), null, new Point(c.X, c.Y + radius * 0.42), bar * 0.62, bar * 0.62);
    }

    /// <summary>(4.34.0r) The standby icon: a cyan ring on a dark cyan tint, a cyan dot in its middle.</summary>
    public static void StandbyIcon(DrawingContext d, Point c, double radius)
    {
        double w = Math.Max(1.5, radius * 0.1);
        d.DrawEllipse(B(Over(Cyan, 0.22)), P(Cyan, w), c, radius - w / 2, radius - w / 2);
        d.DrawEllipse(B(Cyan), null, c, radius * 0.22, radius * 0.22);
    }

    /// <summary>A quiet note in an area of a widget that's otherwise showing (an empty list: "No weapons").</summary>
    public static void Quiet(DrawingContext d, Rect r, string s)
    {
        double size = Math.Clamp(Unit(r) * 0.075, 9, 15);
        var t = Text(s, size, Semi, Grey);
        t.MaxTextWidth = Math.Max(10, r.Width - 20);
        t.TextAlignment = TextAlignment.Center;
        d.DrawText(t, new Point(r.X + 10, r.Y + r.Height / 2 - t.Height / 2));
    }

    /// <summary>A graph of the last values (oldest first) in an area: a line and the area under it filled, scrolled
    /// left by <paramref name="ease"/> of a step (the newest sliding in as the second goes by).</summary>
    public static void Graph(DrawingContext d, Rect area, IReadOnlyList<double> values, double ease, double max, Color c, bool fill = true, double width = 2)
    {
        int n = values.Count;
        if (n < 2 || area.Width < 4 || area.Height < 4 || max <= 0) return;
        double step = area.Width / (GraphSeconds - 1);
        d.PushClip(new RectangleGeometry(area));
        var line = new StreamGeometry();
        var under = fill ? new StreamGeometry() : null;
        using (var g = line.Open())
        using (var u = under?.Open())
        {
            bool started = false;
            double lastX = 0;
            for (int i = 0; i < n; i++)
            {
                double v = values[i];
                if (double.IsNaN(v)) continue;
                double x = area.Right - (n - 1 - i) * step + (1 - ease) * step;
                double y = area.Bottom - Math.Clamp(v / max, 0, 1) * (area.Height - 2) - 1;
                if (!started)
                {
                    g.BeginFigure(new Point(x, y), false, false);
                    u?.BeginFigure(new Point(x, area.Bottom), true, true);
                    u?.LineTo(new Point(x, y), false, false);

                    started = true;
                }
                else
                {
                    g.LineTo(new Point(x, y), true, true);
                    u?.LineTo(new Point(x, y), false, false);
                }
                lastX = x;
            }
            if (started) u?.LineTo(new Point(lastX, area.Bottom), false, false);
        }
        line.Freeze();
        if (under != null)
        {
            under.Freeze();
            d.DrawGeometry(B(Over(c, 0.16)), null, under);
        }
        d.DrawGeometry(null, P(c, width), line);
        d.Pop();
    }

    /// <summary>How many seconds a graph shows.</summary>
    public const int GraphSeconds = 60;

    /// <summary>A bar filled to <paramref name="v"/> (0..1) from the left, or from the bottom.</summary>
    public static void Bar(DrawingContext d, Rect r, double v, Color c, bool up = false, Color? back = null)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        var o = new Rect(r.X + 0.5, r.Y + 0.5, Math.Max(0, r.Width - 1), Math.Max(0, r.Height - 1));
        d.DrawRoundedRectangle(Brushes.Black, P(back ?? Track, 1), o, 3, 3);
        v = double.IsNaN(v) ? 0 : Math.Clamp(v, 0, 1);
        if (v <= 0) return;
        var f = up ? new Rect(o.X, o.Bottom - o.Height * v, o.Width, o.Height * v) : new Rect(o.X, o.Y, o.Width * v, o.Height);
        d.DrawRoundedRectangle(B(Over(c, 0.3)), P(c, 1.2), f, 3, 3);
    }

    /// <summary>A lap time: 1:23.456 (— when there's none).</summary>
    public static string Time(float s)
    {
        if (s <= 0 || float.IsNaN(s) || s > 36000) return "—";
        var t = TimeSpan.FromSeconds(s);
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : $"{(int)t.TotalMinutes}:{t.Seconds:00}.{t.Milliseconds:000}";
    }

    /// <summary>A gap in seconds: +1.2, −0.8 (in laps when it's a lap or more).</summary>
    public static string Gap(float s, bool sign = true)
    {
        if (float.IsNaN(s)) return "";
        string v = Math.Abs(s) >= 100 ? Math.Abs(s).ToString("0", CultureInfo.CurrentCulture) : Math.Abs(s).ToString("0.0", CultureInfo.CurrentCulture);
        return sign ? (s > 0.05 ? "+" : s < -0.05 ? "−" : "") + v : v;
    }

    /// <summary>The figures of the last <see cref="GraphSeconds"/> seconds (with one before, to slide in from).</summary>
    public static double[] Last(HardwareReading[] hw, Func<HardwareReading, double> of)
    {
        int n = Math.Min(hw.Length, GraphSeconds + 1);
        var v = new double[n];
        for (int i = 0; i < n; i++) v[i] = of(hw[hw.Length - n + i]);
        return v;
    }

    /// <summary>A graph's top: the highest value seen, rounded up a little (at least <paramref name="least"/>).</summary>
    public static double Top(IEnumerable<double> values, double least)
    {
        double m = least;
        foreach (var v in values) if (!double.IsNaN(v) && v > m) m = v;
        return m * 1.1;
    }

    /// <summary>A temperature as the region shows it: °C, or °F where it isn't metric.</summary>
    public static string Temp(double c) => double.IsNaN(c) ? "—" : LiveData.Mph ? $"{c * 9 / 5 + 32:0}°" : $"{c:0}°";

    /// <summary>A PC part's temperature, always °C.</summary>
    public static string TempC(double c) => double.IsNaN(c) ? "—" : $"{c:0}°C";

    /// <summary>Green → yellow → red as a part goes from cool to hot (°C).</summary>
    public static Color Heat(double c) => double.IsNaN(c) ? Grey : c < 60 ? Cyan : c < 75 ? Green : c < 88 ? Yellow : c < 95 ? Orange : Red;
}
