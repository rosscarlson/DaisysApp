using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using DaisysApp.Shared.Live;
using static DaisysApp.Applets.ButtonBox.WDraw;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// (4.33.0n) iRacing's widgets: its dash, and one for each of its black boxes (F1 lap timing, F2 standings, F3 relative,
/// F4 fuel, F5 tyres, F6 tyre info, F7 pit-stop adjustments, F8 in-car adjustments), from iRacing's own variables
/// (<see cref="SimReading.Vars"/>, read by SimEffects while one is on the box). Display only: nothing is sent to iRacing.
/// </summary>
internal abstract class IRacingWidget : SimWidget
{
    /// <summary>The title and, when iRacing isn't sending, why (the error icon); the reading, or null.</summary>
    protected static SimReading? IrBegin(DrawingContext d, Rect r, LiveData data, string title, out double top)
    {
        top = Titled(d, r, title);
        if (!data.SimProvided) { Note(d, r, T("SimEffects isn't on")); return null; }
        if (data.Sim is not { } s) { Note(d, r, T("Waiting for iRacing")); return null; }
        if (s.Vars == null) { Note(d, r, T("The SimEffects profile in use isn't iRacing")); return null; }
        return s;
    }

    /// <summary>One of iRacing's variables (NaN: it doesn't send it).</summary>
    protected static float V(SimReading s, string name) => s.Vars != null && s.Vars.TryGetValue(name, out float v) ? v : float.NaN;

    protected static bool On(SimReading s, string name) => V(s, name) is var v && !float.IsNaN(v) && v != 0;

    /// <summary>iRacing's pit service flags (PitSvFlags).</summary>
    protected const int LfTire = 0x01, RfTire = 0x02, LrTire = 0x04, RrTire = 0x08, FuelFill = 0x10, Tearoff = 0x20, FastRepair = 0x40;

    protected static int Flags(SimReading s) => V(s, "PitSvFlags") is var f && !float.IsNaN(f) ? (int)f : 0;

    protected static string Num(float v, string format = "0") => float.IsNaN(v) ? "—" : v.ToString(format, CultureInfo.CurrentCulture);

    /// <summary>Litres as the region shows them (gallons where it isn't metric).</summary>
    protected static string Fuel(float litres, bool unit = true) => float.IsNaN(litres) ? "—"
        : LiveData.Mph ? (litres * 0.264172f).ToString("0.0", CultureInfo.CurrentCulture) + (unit ? " gal" : "")
        : litres.ToString("0.0", CultureInfo.CurrentCulture) + (unit ? " L" : "");

    /// <summary>A pressure (kPa) as the region shows it (psi where it isn't metric).</summary>
    protected static string Pressure(float kpa) => float.IsNaN(kpa) || kpa <= 0 ? "—"
        : LiveData.Mph ? (kpa * 0.145038f).ToString("0.0", CultureInfo.CurrentCulture) : kpa.ToString("0", CultureInfo.CurrentCulture);

    protected static string PressureUnit => LiveData.Mph ? T("PSI") : T("KPA");

    /// <summary>A time of the session (h:mm:ss, m:ss).</summary>
    protected static string Clock(double s)
    {
        if (double.IsNaN(s) || s < 0) return "—";
        var t = TimeSpan.FromSeconds(s);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }

    /// <summary>The session's time left (NaN: not a timed one: iRacing sends a week).</summary>
    protected static float TimeLeft(SimReading s) => V(s, "SessionTimeRemain") is var t && t is >= 0 and < 86400 ? t : float.NaN;

    /// <summary>The session's laps left (-1: not known).</summary>
    protected static int LapsLeft(SimReading s) => V(s, "SessionLapsRemainEx") is var l && l is >= 0 and < 32767 ? (int)l : -1;

    /// <summary>A box with a cyan label over a figure (white unless a colour's given); lit in <paramref name="lit"/>.</summary>
    protected static void Stat(DrawingContext d, Rect c, string label, string value, Color? colour = null, Color? lit = null)
    {
        if (lit is { } l) Lit(d, c, l, 6, 0.2); else Panel(d, c);
        double ls = Math.Clamp(c.Height * 0.2, 8, 13);
        Centred(d, label, c.X + c.Width / 2, c.Y + c.Height * 0.27, ls, Bold, Cyan);
        double size = Math.Max(8, Math.Min(c.Height * 0.4, c.Width / Math.Max(3.5, value.Length) * 1.55));
        Centred(d, value, c.X + c.Width / 2, c.Y + c.Height * 0.66, size, Black, colour ?? White);
    }

    /// <summary>An area cut into a grid of cells (across, then down).</summary>
    protected static Rect[] Cells(Rect a, int cols, int rows, double gap = 5)
    {
        double w = (a.Width - gap * (cols - 1)) / cols, h = (a.Height - gap * (rows - 1)) / rows;
        var cells = new Rect[cols * rows];
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                cells[y * cols + x] = new Rect(a.X + x * (w + gap), a.Y + y * (h + gap), Math.Max(1, w), Math.Max(1, h));
        return cells;
    }

    /// <summary>The time against the best lap as a bar from the middle: green to the left (faster), red to the right
    /// (slower), full at 2 s.</summary>
    protected static void DeltaBar(DrawingContext d, Rect r, float delta)
    {
        Panel(d, r, 3, Track, 1);
        double mid = r.X + r.Width / 2;
        d.DrawLine(P(Navy, 1.2), new Point(mid, r.Y + 2), new Point(mid, r.Bottom - 2));
        if (float.IsNaN(delta)) return;
        double w = Math.Clamp(Math.Abs(delta) / 2, 0, 1) * (r.Width / 2 - 2);
        if (w < 1) return;
        var c = delta <= 0 ? Green : Red;
        var f = delta <= 0 ? new Rect(mid - w, r.Y + 2, w, r.Height - 4) : new Rect(mid, r.Y + 2, w, r.Height - 4);
        d.DrawRoundedRectangle(B(Over(c, 0.3)), P(c, 1.2), f, 2, 2);
    }

    /// <summary>The time against the best lap (NaN: iRacing hasn't one yet).</summary>
    protected static float Delta(SimReading s) => On(s, "LapDeltaToBestLap_OK") ? V(s, "LapDeltaToBestLap") : float.NaN;

    protected static string DeltaText(float d) => float.IsNaN(d) ? "—" : (d > 0 ? "+" : d < 0 ? "−" : "") + Math.Abs(d).ToString("0.00", CultureInfo.CurrentCulture);

    /// <summary>The incidents (and the session's limit): yellow from three quarters of it, red at it.</summary>
    protected static (string Text, Color Colour) Incidents(SimReading s)
    {
        float n = V(s, "PlayerCarMyIncidentCount"), limit = V(s, "IncidentLimit");
        if (float.IsNaN(n)) return ("—", White);
        bool lim = limit > 0;
        var c = lim && n >= limit ? Red : lim && n >= limit * 0.75 ? Yellow : White;
        return (lim ? $"{n:0}/{limit:0}" : $"{n:0}x", c);
    }

    /// <summary>"dcBrakeBias" → "BRAKE BIAS".</summary>
    protected static string Label(string name)
    {
        var s = name.StartsWith("dc", StringComparison.Ordinal) || name.StartsWith("dp", StringComparison.Ordinal) ? name[2..] : name;
        var b = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (i > 0 && (char.IsUpper(c) || char.IsDigit(c)) && (char.IsLower(s[i - 1]) || (i + 1 < s.Length && char.IsUpper(s[i - 1]) && char.IsLower(s[i + 1])))) b.Append(' ');
            b.Append(c);
        }
        return b.ToString().Replace("_", " ").Trim().ToUpperInvariant();
    }

    /// <summary>An adjustment's value: whole numbers as they are, others to two places (one from 10).</summary>
    protected static string Setting(float v) => float.IsNaN(v) ? "—"
        : Math.Abs(v - Math.Round(v)) < 0.001 ? v.ToString("0", CultureInfo.CurrentCulture)
        : Math.Abs(v) < 10 ? v.ToString("0.00", CultureInfo.CurrentCulture) : v.ToString("0.0", CultureInfo.CurrentCulture);
}

/// <summary>Fuel used a lap: the last laps' (as the laps change; a refuel starts again), else iRacing's use an hour at
/// the last lap's time.</summary>
internal sealed class FuelUse
{
    private int lap = -1;
    private float atStart = -1;
    private readonly List<float> laps = new();

    public float PerLap(SimReading s, float level)
    {
        if (!float.IsNaN(level))
        {
            if (s.Lap != lap)
            {
                if (lap >= 0 && s.Lap == lap + 1 && atStart > level) { laps.Add(atStart - level); if (laps.Count > 5) laps.RemoveAt(0); }
                else if (atStart >= 0 && level > atStart + 0.5f) laps.Clear();
                lap = s.Lap;
                atStart = level;
            }
            if (laps.Count > 0) return laps.Average();
        }
        // kg an hour, at about 0.75 kg a litre
        float perHour = s.Vars != null && s.Vars.TryGetValue("FuelUsePerHour", out float u) ? u : 0;
        float lapTime = s.LastLap > 0 ? s.LastLap : s.BestLap;
        return perHour > 0 && lapTime > 0 ? perHour / 0.75f * lapTime / 3600 : float.NaN;
    }

    /// <summary>The laps still to drive (NaN: not known): the session's laps left, else its time left over a lap.</summary>
    public static float ToGo(SimReading s, int lapsLeft, float timeLeft)
    {
        if (lapsLeft >= 0) return lapsLeft;
        float lapTime = s.LastLap > 0 ? s.LastLap : s.BestLap;
        return !float.IsNaN(timeLeft) && lapTime > 0 ? MathF.Ceiling(timeLeft / lapTime) + 1 : float.NaN;
    }
}

/// <summary>iRacing's dash, the whole screen: shift lights, the gear large, speed on the left, the time against the
/// best lap on the right with its bar, and the place, lap, fuel laps, incidents and brake bias along the bottom.</summary>
internal sealed class IRacingDash : IRacingWidget
{
    private readonly FuelUse fuel = new();

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (IrBegin(d, r, data, T("iRacing"), out _) is not { } s) return;
        Card(d, r);
        double u = Unit(r), lh = r.Height * 0.12;
        float shift = DashboardWidget.Lights(d, r, s, data.Ms, lh);
        double midTop = r.Y + 8 + lh + 8, bottomH = r.Height * 0.25;
        double midBottom = r.Bottom - bottomH - 6, midH = midBottom - midTop, cx = r.X + r.Width / 2;
        Centred(d, GearText(s.Gear), cx, midTop + midH * 0.5, midH * 0.95, Black, s.Rpm >= shift ? Red : White);
        double side = r.Width * 0.3, lx = r.X + 8 + side / 2, rx = r.Right - 8 - side / 2;
        Centred(d, Speed(s.Speed), lx, midTop + midH * 0.4, midH * 0.42, Black, White);
        Centred(d, SpeedUnit, lx, midTop + midH * 0.78, u * 0.05, Bold, Grey);
        float delta = Delta(s);
        Centred(d, DeltaText(delta), rx, midTop + midH * 0.36, midH * 0.3, Black, float.IsNaN(delta) ? Grey : delta <= 0 ? Green : Red);
        DeltaBar(d, new Rect(rx - side * 0.42, midTop + midH * 0.66, side * 0.84, Math.Max(8, midH * 0.1)), delta);
        Centred(d, T("DELTA"), rx, midTop + midH * 0.9, u * 0.045, Bold, Grey);
        // the bottom
        float level = V(s, "FuelLevel"), per = fuel.PerLap(s, level);
        string fuelLaps = per > 0 && !float.IsNaN(level) ? (level / per).ToString("0.0", CultureInfo.CurrentCulture) : Fuel(level, false);
        var inc = Incidents(s);
        float bias = V(s, "dcBrakeBias");
        int left = LapsLeft(s);
        var cells = Cells(new Rect(r.X + 8, r.Bottom - bottomH - 2, r.Width - 16, bottomH - 6), 5, 1, 4);
        Stat(d, cells[0], T("POS"), s.Position > 0 ? (s.FieldSize > 0 ? $"{s.Position}/{s.FieldSize}" : $"{s.Position}") : "—");
        float time = TimeLeft(s);
        if (left >= 0) Stat(d, cells[1], T("LAPS LEFT"), $"{left}");
        else if (!float.IsNaN(time)) Stat(d, cells[1], T("TIME LEFT"), Clock(time));
        else Stat(d, cells[1], T("LAP"), s.Lap > 0 ? $"{s.Lap}" : "—");
        Stat(d, cells[2], per > 0 ? T("FUEL LAPS") : T("FUEL"), fuelLaps, per > 0 && level / per < 2 ? Red : per > 0 && level / per < 5 ? Yellow : White);
        Stat(d, cells[3], T("INC"), inc.Text, inc.Colour);
        if (!float.IsNaN(bias)) Stat(d, cells[4], T("BIAS"), Setting(bias));
        else Stat(d, cells[4], T("LAST"), Time(s.LastLap));
    }
}

/// <summary>F1, lap timing: the lap being driven large, the time against the best lap, and the last and best laps,
/// the lap and laps or time left, the incidents and the place; the time of day at the top right.</summary>
internal sealed class IRacingTiming : IRacingWidget
{
    protected override int LiveFps => 10;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (IrBegin(d, r, data, T("Lap timing"), out double top) is not { } s) return;
        double u = Unit(r);
        float day = V(s, "SessionTimeOfDay");
        if (!float.IsNaN(day)) Put(d, TimeSpan.FromSeconds(day % 86400).ToString(@"h\:mm", CultureInfo.InvariantCulture), r.Right - 10, r.Y + u * 0.035, Math.Clamp(u * 0.07, 9, 15), Bold, Grey, 2);
        double big = Math.Clamp(Math.Min(u * 0.22, r.Width / 7), 14, 64);
        Centred(d, Time(s.CurrentLap), r.X + r.Width * 0.36, top + big * 0.6, big, Black, White);
        float delta = Delta(s);
        double dx = r.X + r.Width * 0.82;
        Centred(d, DeltaText(delta), dx, top + big * 0.45, big * 0.55, Black, float.IsNaN(delta) ? Grey : delta <= 0 ? Green : Red);
        DeltaBar(d, new Rect(r.X + r.Width * 0.67, top + big * 0.85, r.Width * 0.3 - 10, Math.Max(6, big * 0.2)), delta);
        var grid = Cells(new Rect(r.X + 8, top + big * 1.35, r.Width - 16, r.Bottom - 8 - top - big * 1.35), 3, 2);
        int left = LapsLeft(s);
        float time = TimeLeft(s);
        var inc = Incidents(s);
        Stat(d, grid[0], T("LAST"), Time(s.LastLap), s.LastLap > 0 && s.LastLap <= s.BestLap + 0.0005f ? Purple : White);
        Stat(d, grid[1], T("BEST"), Time(s.BestLap), Purple);
        Stat(d, grid[2], T("LAP"), s.Laps > 0 ? $"{s.Lap}/{s.Laps}" : s.Lap > 0 ? $"{s.Lap}" : "—");
        Stat(d, grid[3], !float.IsNaN(time) ? T("TIME LEFT") : T("LAPS LEFT"), !float.IsNaN(time) ? Clock(time) : left >= 0 ? $"{left}" : "—");
        Stat(d, grid[4], T("INCIDENTS"), inc.Text, inc.Colour);
        Stat(d, grid[5], T("POSITION"), s.Position > 0 ? (s.FieldSize > 0 ? $"{s.Position}/{s.FieldSize}" : $"{s.Position}") : "—");
    }
}

/// <summary>F2, standings: the field in order, the leader always first and yours in the middle; each car's place,
/// number and driver, best lap (purple: the fastest) and gap to the car ahead.</summary>
internal sealed class IRacingStandings : IRacingWidget
{
    protected override int LiveFps => 4;

    public override object? Key(LiveData data) => data.Sim is { Vars: not null } s
        ? string.Join('|', s.Field?.Select(c => $"{c.Place},{c.Gap:0.0},{c.BestLap:0.000},{c.InPits},{c.Me}") ?? Array.Empty<string>())
        : (object)(data.SimProvided, data.Sim == null);

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (IrBegin(d, r, data, T("Standings"), out double top) is not { } s) return;
        if (s.Field is not { Count: > 0 } field) { Note(d, r, T("Waiting for the field")); return; }
        double u = Unit(r);
        if (s.Position > 0) Put(d, s.FieldSize > 0 ? $"P{s.Position} / {s.FieldSize}" : $"P{s.Position}", r.Right - 10, r.Y + u * 0.03, Math.Clamp(u * 0.075, 9, 16), Black, White, 2);
        int me = Math.Max(0, field.ToList().FindIndex(c => c.Me));
        double rowH = Math.Clamp(r.Height / 10, 18, 34);
        int fit = Math.Max(1, (int)((r.Bottom - top - 4) / rowH));
        int pinned = me > 0 ? 1 : 0, rest = fit - pinned;
        int start = Math.Clamp(me - rest / 2, pinned, Math.Max(pinned, field.Count - rest));
        var shown = field.Take(pinned).Concat(field.Skip(start).Take(rest)).ToList();
        float fastest = field.Where(c => c.BestLap > 0).Select(c => c.BestLap).DefaultIfEmpty(0).Min();
        double size = Math.Clamp(rowH * 0.5, 9, 18), y = top;
        double placeW = size * 2.2, bestW = Text("0:00.000", size, Bold, White).Width, gapW = Text("+00.0", size, Bold, White).Width;
        for (int i = 0; i < shown.Count; i++)
        {
            var c = shown[i];
            var row = new Rect(r.X + 6, y, r.Width - 12, rowH - 3);
            if (c.Me) Panel(d, row, 5, Cyan);
            else if (i == pinned - 1 && start > pinned) d.DrawLine(P(Dim, 1), new Point(row.X, row.Bottom + 1), new Point(row.Right, row.Bottom + 1));
            var text = c.InPits ? Grey : White;
            double cy = row.Y + (row.Height - size * 1.33) / 2;
            var tag = new Rect(row.X + 3, row.Y + 3, placeW, row.Height - 6);
            if (c.Me) d.DrawRoundedRectangle(B(Cyan), null, tag, 4, 4); else Panel(d, tag, 4, Track);
            Put(d, c.Place.ToString(CultureInfo.CurrentCulture), tag.X + tag.Width / 2, cy, size, Black, c.Me ? Tile : White, 1);
            double gx = row.Right - 6, bx = gx - gapW - size;
            string gap = c.Place == 1 || float.IsNaN(c.Gap) ? "" : c.Laps > 0 && i > 0 ? F("+{0}L", c.Laps) : Gap(c.Gap);
            Put(d, gap, gx, cy, size, Bold, text, 2);
            if (r.Width > 260) Put(d, Time(c.BestLap), bx, cy, size, Bold, c.BestLap > 0 && Math.Abs(c.BestLap - fastest) < 0.0005f ? Purple : c.InPits ? Grey : Grey, 2);
            double nameEnd = r.Width > 260 ? bx - bestW - size : gx - gapW - size;
            string who = (c.Number.Length > 0 ? "#" + c.Number + " " : "") + c.Name;
            Put(d, who, tag.Right + 6, cy, size, c.Me ? Black : Semi, text, 0, Math.Max(10, nameEnd - tag.Right - 6));
            y += rowH;
        }
    }
}

/// <summary>F4, fuel: what's in the tank (and the bar of it), a lap's use, the laps it lasts, what's needed to the end,
/// what's set to go in at the next stop and whether a fast repair is set.</summary>
internal sealed class IRacingFuel : IRacingWidget
{
    protected override int LiveFps => 2;
    private readonly FuelUse use = new();

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (IrBegin(d, r, data, T("Fuel"), out double top) is not { } s) return;
        float level = V(s, "FuelLevel"), pct = V(s, "FuelLevelPct"), max = V(s, "DriverCarFuelMaxLtr");
        if (float.IsNaN(level)) { Note(d, r, T("iRacing isn't sending the fuel")); return; }
        double u = Unit(r);
        float per = use.PerLap(s, level);
        float lasts = per > 0 ? level / per : float.NaN;
        float toGo = FuelUse.ToGo(s, LapsLeft(s), TimeLeft(s));
        float need = per > 0 && !float.IsNaN(toGo) ? toGo * per - level : float.NaN;
        // the tank: large on the left, its bar under it
        var left = new Rect(r.X + 8, top, r.Width * 0.42 - 8, r.Bottom - 8 - top);
        double big = Math.Clamp(Math.Min(left.Height * 0.32, left.Width / 4.2), 14, 64);
        var c = lasts < 2 ? Red : lasts < 5 ? Yellow : White;
        Centred(d, Fuel(level, false), left.X + left.Width / 2, left.Y + left.Height * 0.3, big, Black, c);
        Centred(d, LiveData.Mph ? T("GALLONS") : T("LITRES"), left.X + left.Width / 2, left.Y + left.Height * 0.3 + big * 0.75, Math.Clamp(u * 0.05, 8, 13), Bold, Grey);
        float share = !float.IsNaN(pct) ? pct : max > 0 ? level / max : float.NaN;
        var bar = new Rect(left.X + 6, left.Y + left.Height * 0.68, left.Width - 12, Math.Max(8, left.Height * 0.09));
        Bar(d, bar, share, share < 0.1 ? Red : share < 0.25 ? Yellow : Cyan);
        if (!float.IsNaN(share)) Centred(d, $"{share * 100:0}%", left.X + left.Width / 2, bar.Bottom + Math.Clamp(u * 0.06, 9, 15), Math.Clamp(u * 0.05, 8, 13), Bold, Grey);
        // the figures
        int flags = Flags(s);
        bool fill = (flags & FuelFill) != 0, fast = (flags & FastRepair) != 0;
        float add = V(s, "PitSvFuel"), fastLeft = V(s, "FastRepairAvailable");
        var grid = Cells(new Rect(r.X + r.Width * 0.42 + 4, top, r.Width * 0.58 - 12, r.Bottom - 8 - top), 2, 3);
        Stat(d, grid[0], T("PER LAP"), per > 0 ? Fuel(per, false) : "—");
        Stat(d, grid[1], T("LAPS LEFT"), float.IsNaN(lasts) ? "—" : lasts.ToString("0.0", CultureInfo.CurrentCulture), c);
        Stat(d, grid[2], T("TO FINISH"), float.IsNaN(need) ? "—" : need <= 0 ? T("OK") : "+" + Fuel(need, false), float.IsNaN(need) ? White : need <= 0 ? Green : Red);
        Stat(d, grid[3], T("LAPS TO GO"), float.IsNaN(toGo) ? "—" : toGo.ToString("0", CultureInfo.CurrentCulture));
        Stat(d, grid[4], T("ADD AT STOP"), fill ? "+" + Fuel(add, false) : T("OFF"), fill ? Green : Grey, fill ? Green : null);
        Stat(d, grid[5], T("FAST REPAIR"), (fast ? T("ON") : T("OFF")) + (float.IsNaN(fastLeft) ? "" : $" ({fastLeft:0})"), fast ? Green : Grey, fast ? Green : null);
    }
}

/// <summary>F5, tyres: which tyres are set to be changed at the next stop (lit green), the pressure each is set to and
/// what it's at now (cold), laid out as on the car, the sets left in the middle.</summary>
internal sealed class IRacingTires : IRacingWidget
{
    protected override int LiveFps => 2;
    private static readonly string[] Corners = { "LF", "RF", "LR", "RR" };
    private static readonly int[] Bits = { LfTire, RfTire, LrTire, RrTire };

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (IrBegin(d, r, data, T("Tyres"), out double top) is not { } s) return;
        if (float.IsNaN(V(s, "PitSvFlags"))) { Note(d, r, T("iRacing isn't sending the pit service")); return; }
        double u = Unit(r);
        int flags = Flags(s);
        var area = new Rect(r.X + 8, top, r.Width - 16, r.Bottom - 8 - top);
        double tw = area.Width * 0.36, th = (area.Height - 6) / 2, mid = area.Width - tw * 2;
        double size = Math.Clamp(Math.Min(th * 0.3, tw * 0.2), 10, 34), small = Math.Clamp(size * 0.42, 8, 13);
        for (int w = 0; w < 4; w++)
        {
            var tyre = new Rect(area.X + (w % 2 == 0 ? 0 : tw + mid), area.Y + (w < 2 ? 0 : th + 6), tw, th);
            bool change = (flags & Bits[w]) != 0;
            if (change) Lit(d, tyre, Green, 8, 0.2); else Panel(d, tyre, 8);
            Put(d, Corners[w], tyre.X + 8, tyre.Y + 6, small, Bold, Cyan);
            Put(d, change ? T("CHANGE") : T("KEEP"), tyre.Right - 8, tyre.Y + 6, small, Bold, change ? Green : Grey, 2);
            Centred(d, Pressure(V(s, "PitSv" + Corners[w] + "P")), tyre.X + tyre.Width / 2, tyre.Y + tyre.Height * 0.52, size, Black, change ? White : Grey);
            Centred(d, F("now {0}", Pressure(V(s, Corners[w] + "coldPressure"))), tyre.X + tyre.Width / 2, tyre.Y + tyre.Height * 0.82, small, Semi, Grey);
        }
        // the middle: the car, the unit and the sets left
        var body = new Rect(area.X + tw + mid * 0.22, area.Y + area.Height * 0.06, mid * 0.56, area.Height * 0.88);
        Panel(d, body, 10, Track, 1.5);
        double cx = body.X + body.Width / 2;
        Centred(d, PressureUnit, cx, body.Y + body.Height * 0.2, small, Bold, Grey);
        float sets = V(s, "TireSetsAvailable");
        Centred(d, T("SETS"), cx, body.Y + body.Height * 0.62, small, Bold, Cyan);
        Centred(d, float.IsNaN(sets) || sets >= 255 ? "∞" : sets.ToString("0", CultureInfo.CurrentCulture), cx, body.Y + body.Height * 0.78, Math.Clamp(size * 0.8, 10, 28), Black, White);
        _ = u;
    }
}

/// <summary>F6, tyre info: each tyre's temperatures across it (left, middle, right; coloured cold to hot) and its tread
/// left, laid out as on the car (iRacing measures the tread in the pits).</summary>
internal sealed class IRacingTireInfo : IRacingWidget
{
    protected override int LiveFps => 2;
    private static readonly string[] Corners = { "LF", "RF", "LR", "RR" };
    private static readonly string[] Across = { "L", "M", "R" };

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (IrBegin(d, r, data, T("Tyre info"), out double top) is not { } s) return;
        if (float.IsNaN(V(s, "LFtempCM")) && float.IsNaN(V(s, "LFtempM"))) { Note(d, r, T("iRacing isn't sending tyre temperatures")); return; }
        var area = new Rect(r.X + 8, top, r.Width - 16, r.Bottom - 8 - top);
        double tw = (area.Width - 10) / 2, th = (area.Height - 6) / 2;
        for (int w = 0; w < 4; w++)
        {
            var box = new Rect(area.X + (w % 2) * (tw + 10), area.Y + (w / 2) * (th + 6), tw, th);
            Panel(d, box, 8);
            double small = Math.Clamp(th * 0.13, 8, 13);
            Put(d, Corners[w], box.X + 8, box.Y + 5, small, Bold, Cyan);
            double sw = (box.Width - 16 - 8) / 3, sy = box.Y + small * 1.9, sh = (box.Bottom - 6 - sy) * 0.58;
            double size = Math.Clamp(Math.Min(sh * 0.42, sw * 0.32), 8, 24);
            for (int k = 0; k < 3; k++)
            {
                float t = V(s, Corners[w] + "tempC" + Across[k]);
                if (float.IsNaN(t) || t <= 0) t = V(s, Corners[w] + "temp" + Across[k]);
                var strip = new Rect(box.X + 8 + k * (sw + 4), sy, sw, sh);
                Lit(d, strip, Tyre(t), 5, 0.25);
                Centred(d, float.IsNaN(t) || t <= 0 ? "—" : Temp(t), strip.X + strip.Width / 2, strip.Y + strip.Height / 2, size, Black, White);
                float wear = V(s, Corners[w] + "wear" + Across[k]);
                double wy = strip.Bottom + (box.Bottom - 4 - strip.Bottom) / 2;
                Centred(d, float.IsNaN(wear) ? "—" : $"{wear * 100:0}%", strip.X + strip.Width / 2, wy, Math.Clamp(size * 0.7, 8, 18), Bold,
                    float.IsNaN(wear) ? Grey : wear < 0.4 ? Red : wear < 0.7 ? Yellow : Green);
            }
        }
    }

    /// <summary>A tyre's colour by its temperature, °C: blue cold, green right, yellow warm, red hot.</summary>
    private static Color Tyre(double c) => double.IsNaN(c) || c <= 0 ? Grey : c < 65 ? Blue : c < 95 ? Green : c < 110 ? Yellow : Red;
}

/// <summary>F7, pit-stop adjustments: what's set for the next stop (fuel, tyres, tear-off, fast repair), the repairs
/// it'll take, then the car's own pit adjustments (iRacing's dp… variables: wing, wedge…).</summary>
internal sealed class IRacingPit : IRacingWidget
{
    protected override int LiveFps => 4;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (IrBegin(d, r, data, T("Pit stop"), out double top) is not { } s) return;
        if (float.IsNaN(V(s, "PitSvFlags"))) { Note(d, r, T("iRacing isn't sending the pit service")); return; }
        int flags = Flags(s);
        string tyres = string.Join(' ', new[] { ("LF", LfTire), ("RF", RfTire), ("LR", LrTire), ("RR", RrTire) }.Where(t => (flags & t.Item2) != 0).Select(t => t.Item1));
        float repair = V(s, "PitRepairLeft"), optional = V(s, "PitOptRepairLeft");
        var rows = new List<(string Label, string Value, Color Colour, bool Lit)>
        {
            (T("FUEL"), (flags & FuelFill) != 0 ? "+" + Fuel(V(s, "PitSvFuel")) : T("OFF"), (flags & FuelFill) != 0 ? Green : Grey, (flags & FuelFill) != 0),
            (T("TYRES"), tyres.Length > 0 ? tyres : T("NONE"), tyres.Length > 0 ? Green : Grey, tyres.Length > 0),
            (T("TEAR-OFF"), (flags & Tearoff) != 0 ? T("ON") : T("OFF"), (flags & Tearoff) != 0 ? Green : Grey, (flags & Tearoff) != 0),
            (T("FAST REPAIR"), (flags & FastRepair) != 0 ? T("ON") : T("OFF"), (flags & FastRepair) != 0 ? Green : Grey, (flags & FastRepair) != 0),
            (T("REPAIRS"), repair > 0 ? Clock(repair) : "0:00", repair > 0 ? Red : Grey, false),
            (T("OPTIONAL"), optional > 0 ? Clock(optional) : "0:00", optional > 0 ? Yellow : Grey, false),
        };
        // the car's own pit adjustments (not the ones above)
        if (s.Vars != null)
            foreach (var (k, v) in s.Vars.Where(x => x.Key.StartsWith("dp", StringComparison.Ordinal)).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                if (k.Contains("Tire", StringComparison.Ordinal) && k.Contains("Change", StringComparison.Ordinal)) continue;
                if (k.Contains("Fuel", StringComparison.Ordinal) || k.Contains("FastRepair", StringComparison.Ordinal) || k.Contains("Tearoff", StringComparison.Ordinal) || k.Contains("Windshield", StringComparison.Ordinal)) continue;
                rows.Add((Label(k), Setting(v), White, false));
            }
        Grid(d, r, top, rows);
    }

    /// <summary>Rows of label and value in two columns (as many as fit).</summary>
    internal static void Grid(DrawingContext d, Rect r, double top, IReadOnlyList<(string Label, string Value, Color Colour, bool Lit)> rows)
    {
        var area = new Rect(r.X + 8, top, r.Width - 16, r.Bottom - 8 - top);
        int cols = r.Width > 260 ? 2 : 1;
        int perCol = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)cols));
        double rowH = Math.Clamp(area.Height / Math.Max(perCol, 6), 16, 40);
        int fit = Math.Max(1, (int)(area.Height / rowH));
        double cw = (area.Width - (cols - 1) * 8) / cols, size = Math.Clamp(rowH * 0.42, 8, 17);
        for (int i = 0; i < Math.Min(rows.Count, fit * cols); i++)
        {
            int col = i / fit, row = i % fit;
            var cell = new Rect(area.X + col * (cw + 8), area.Y + row * rowH, cw, rowH - 4);
            var (label, value, colour, lit) = rows[i];
            if (lit) Lit(d, cell, colour, 5, 0.16); else Panel(d, cell, 5);
            double cy = cell.Y + (cell.Height - size * 1.33) / 2;
            double vw = Put(d, value, cell.Right - 8, cy, size, Black, colour, 2);
            Put(d, label, cell.X + 8, cy + size * 0.1, size * 0.8, Bold, Cyan, 0, Math.Max(10, cell.Width - vw - 24));
        }
    }
}

/// <summary>F8, in-car adjustments: the car's settings that change on track (iRacing's dc… variables: brake bias,
/// traction control, ABS, anti-roll bars…), the driver's buttons (lights, wipers, the pit limiter) left out.</summary>
internal sealed class IRacingInCar : IRacingWidget
{
    protected override int LiveFps => 5;
    private static readonly string[] Skip = { "Toggle", "Trigger", "Flash", "Starter", "Page", "Ignition", "Wiper", "Headlight", "Tearoff", "Pit", "Request", "Accept", "Enter", "Cancel" };

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (IrBegin(d, r, data, T("In-car"), out double top) is not { } s) return;
        var rows = s.Vars!.Where(x => x.Key.StartsWith("dc", StringComparison.Ordinal) && !Skip.Any(k => x.Key.Contains(k, StringComparison.Ordinal)))
            .OrderBy(x => x.Key == "dcBrakeBias" ? 0 : 1).ThenBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => (Label(x.Key), Setting(x.Value), x.Key == "dcBrakeBias" ? Cyan : White, false)).ToList();
        if (rows.Count == 0) { Note(d, r, T("This car has no in-car adjustments")); return; }
        if (rows.Count <= 6)
        {
            // few: large, as boxes
            int cols = rows.Count <= 2 ? rows.Count : rows.Count <= 4 ? 2 : 3, lines = (int)Math.Ceiling(rows.Count / (double)cols);
            var cells = Cells(new Rect(r.X + 8, top, r.Width - 16, r.Bottom - 8 - top), cols, lines);
            for (int i = 0; i < rows.Count; i++) Stat(d, cells[i], rows[i].Item1, rows[i].Item2, rows[i].Item3);
            return;
        }
        IRacingPit.Grid(d, r, top, rows);
    }
}
