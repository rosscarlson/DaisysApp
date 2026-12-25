using System.Globalization;
using System.Windows;
using System.Windows.Media;
using DaisysApp.Shared.Live;
using static DaisysApp.Applets.ButtonBox.WDraw;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>A widget showing the game's telemetry (SimEffects, Core's <see cref="SimFeed"/>): while one is on the box,
/// SimEffects reads the profile in use's game (shared with its own tools).</summary>
internal abstract class SimWidget : LiveWidget
{
    public override bool UsesSim => true;

    /// <summary>Frames a second while the game is sending.</summary>
    protected virtual int LiveFps => 30;

    public override int Fps(LiveData data) => data.Sim == null ? 1 : LiveFps;

    /// <summary>Draws the widget's title and, when there's no game to show, why; the reading, or null.</summary>
    protected static SimReading? Begin(DrawingContext d, Rect r, LiveData data, string title, out double top)
    {
        top = Titled(d, r, title);
        if (!data.SimProvided) { Note(d, r, T("SimEffects isn't on")); return null; }
        if (data.Sim is not { } s) { Note(d, r, T("Waiting for the game")); return null; }
        return s;
    }

    protected static string Speed(float ms) => (ms * (LiveData.Mph ? 2.23694 : 3.6)).ToString("0", CultureInfo.CurrentCulture);
    protected static string SpeedUnit => LiveData.Mph ? T("MPH") : T("KM/H");
    protected static string GearText(int g) => g < 0 ? "R" : g == 0 ? "N" : g.ToString(CultureInfo.CurrentCulture);
}

/// <summary>The car's dash, the whole screen (2 × 2): shift lights across the top, the gear large in the middle, speed
/// and revs either side, the pedals at the edges, and the lap, place, last and best laps along the bottom.</summary>
internal sealed class DashboardWidget : SimWidget
{
    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        Card(d, r);
        if (!data.SimProvided || data.Sim == null)
        {
            Titled(d, r, T("Dashboard"));
            Note(d, r, !data.SimProvided ? T("SimEffects isn't on") : T("Waiting for the game"));
            return;
        }
        var s = data.Sim;
        double u = Unit(r);
        double lh = r.Height * 0.13, gap = 4;
        float shift = Lights(d, r, s, data.Ms, lh);
        double midTop = r.Y + 8 + lh + 8, bottomH = r.Height * 0.24;
        double midBottom = r.Bottom - bottomH - 6, midH = midBottom - midTop, cx = r.X + r.Width / 2;
        // the pedals: throttle at the right edge, brake at the left
        double pw = Math.Max(8, r.Width * 0.025);
        Bar(d, new Rect(r.X + 8, midTop, pw, midH), s.Brake, Red, up: true);
        Bar(d, new Rect(r.Right - 8 - pw, midTop, pw, midH), s.Throttle, Green, up: true);
        // the gear
        Centred(d, GearText(s.Gear), cx, midTop + midH * 0.5, midH * 0.95, Black, s.Rpm >= shift ? Red : White);
        // speed (left), revs and fuel (right)
        double side = r.Width * 0.27, lx = r.X + 8 + pw + side / 2 + 4, rx = r.Right - 8 - pw - side / 2 - 4;
        Centred(d, Speed(s.Speed), lx, midTop + midH * 0.42, midH * 0.42, Black, White);
        Centred(d, SpeedUnit, lx, midTop + midH * 0.78, u * 0.05, Bold, Grey);
        Centred(d, s.Rpm.ToString("0", CultureInfo.CurrentCulture), rx, midTop + midH * 0.32, midH * 0.24, Black, s.Rpm >= shift ? Red : White);
        Centred(d, T("RPM"), rx, midTop + midH * 0.55, u * 0.05, Bold, Grey);
        if (s.Fuel > 0)
        {
            var fuel = new Rect(rx - side * 0.36, midTop + midH * 0.72, side * 0.72, Math.Max(6, midH * 0.07));
            Bar(d, fuel, s.Fuel, s.Fuel < 0.1 ? Red : s.Fuel < 0.25 ? Yellow : Cyan);
            Centred(d, F("FUEL {0:0}%", s.Fuel * 100), rx, fuel.Bottom + u * 0.05, u * 0.045, Bold, Grey);
        }
        // the bottom: lap, place, last lap, best lap
        var cells = new (string Label, string Value, Color Colour)[]
        {
            (T("LAP"), s.Laps > 0 ? $"{s.Lap}/{s.Laps}" : s.Lap > 0 ? s.Lap.ToString(CultureInfo.CurrentCulture) : "—", White),
            (T("POS"), s.Position > 0 ? (s.FieldSize > 0 ? $"{s.Position}/{s.FieldSize}" : s.Position.ToString(CultureInfo.CurrentCulture)) : "—", White),
            (T("LAST"), Time(s.LastLap), White),
            (T("BEST"), Time(s.BestLap), Purple),
        };
        double cw = (r.Width - 16 - gap * 3) / 4, by = r.Bottom - bottomH - 2;
        for (int i = 0; i < cells.Length; i++)
        {
            var cell = new Rect(r.X + 8 + i * (cw + gap), by, cw, bottomH - 6);
            Panel(d, cell);
            Centred(d, cells[i].Label, cell.X + cell.Width / 2, cell.Y + cell.Height * 0.24, u * 0.05, Bold, Cyan);
            double size = Math.Min(cell.Height * 0.42, cell.Width / Math.Max(4, cells[i].Value.Length) * 1.6);
            Centred(d, cells[i].Value, cell.X + cell.Width / 2, cell.Y + cell.Height * 0.64, size, Black, cells[i].Colour);
        }
    }

    /// <summary>The shift lights across the top of <paramref name="r"/>, <paramref name="lh"/> high: green, then yellow
    /// from the game's first light, red near the shift point, all flashing at it; the shift point.</summary>
    internal static float Lights(DrawingContext d, Rect r, SimReading s, long ms, double lh)
    {
        float max = s.MaxRpm > 100 ? s.MaxRpm : Math.Max(s.Rpm, 8000);
        float shift = s.ShiftRpm > 0 ? s.ShiftRpm : max * 0.92f, first = s.FirstRpm > 0 ? s.FirstRpm : max * 0.7f;
        float blink = s.BlinkRpm > 0 ? s.BlinkRpm : max * 0.97f;
        bool flash = s.Rpm >= blink && ms / 90 % 2 == 0;
        const int lights = 15;
        const double gap = 4;
        double lw = (r.Width - 16 - gap * (lights - 1)) / lights;
        double lo = Math.Min(first, max * 0.5f);
        for (int i = 0; i < lights; i++)
        {
            double at = lo + (shift - lo) * (i + 1) / lights;
            bool on = s.Rpm >= at;
            var c = i < lights * 0.5 ? Green : i < lights * 0.8 ? Yellow : Red;
            if (s.Rpm >= blink) c = flash ? Blue : Red;
            var cell = new Rect(r.X + 8 + i * (lw + gap), r.Y + 8, lw, lh);
            if (on || s.Rpm >= blink) Lit(d, cell, c, 4, 0.5); else Panel(d, cell, 4, Track);
        }
        return shift;
    }
}

/// <summary>The cars around yours on track (iRacing's Relative): yours in the middle, those ahead above and behind
/// below, each with its place, number, driver and time to you; red when it's a lap or more ahead of you (lapping you),
/// blue a lap or more behind, grey in the pits.</summary>
internal sealed class RelativeWidget : SimWidget
{
    protected override int LiveFps => 8;

    public override object? Key(LiveData data) => data.Sim is { } s
        ? string.Join('|', s.Relative?.Select(c => $"{c.Place},{c.Gap:0.0},{c.Laps},{c.InPits},{c.Me}") ?? Array.Empty<string>()) + s.Game
        : data.SimProvided;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Relative"), out double top) is not { } s) return;
        if (s.Relative is not { Count: > 0 } cars) { Note(d, r, F("{0} doesn't send the cars around you", s.Game)); return; }
        int me = Math.Max(0, cars.ToList().FindIndex(c => c.Me));
        Rows(d, r, top, cars, me, c => Gap(c.Gap), c => c.Laps > 0 ? Red : c.Laps < 0 ? Blue : White);
    }

    /// <summary>Rows of cars with yours (at <paramref name="me"/>) in the middle, as many as fit.</summary>
    internal static void Rows(DrawingContext d, Rect r, double top, IReadOnlyList<SimCar> cars, int me, Func<SimCar, string> right, Func<SimCar, Color> colour, int pinFirst = 0)
    {
        double u = Unit(r);
        double rowH = Math.Clamp(r.Height / 9.5, 18, 40);
        int fit = Math.Max(1, (int)((r.Bottom - top - 4) / rowH));
        // the window: yours in the middle, moved to stay within the field
        int pinned = Math.Min(pinFirst, Math.Max(0, me));
        int rest = fit - pinned, start = Math.Clamp(me - rest / 2, pinned, Math.Max(pinned, cars.Count - rest));
        var shown = cars.Take(pinned).Concat(cars.Skip(start).Take(rest)).ToList();
        double size = Math.Clamp(rowH * 0.5, 9, 20), y = top;
        double placeW = size * 2.2;
        for (int i = 0; i < shown.Count; i++)
        {
            var c = shown[i];
            var row = new Rect(r.X + 6, y, r.Width - 12, rowH - 3);
            if (c.Me) Panel(d, row, 5, Cyan);
            else if (i == pinned - 1 && start > pinned) d.DrawLine(P(Dim, 1), new Point(row.X, row.Bottom + 1), new Point(row.Right, row.Bottom + 1));
            var text = c.InPits ? Grey : c.Me ? White : colour(c);
            double cy = row.Y + (row.Height - size * 1.33) / 2;
            var tag = new Rect(row.X + 3, row.Y + 3, placeW, row.Height - 6);
            if (c.Me) d.DrawRoundedRectangle(B(Cyan), null, tag, 4, 4); else Panel(d, tag, 4, Track);
            Put(d, c.Place.ToString(CultureInfo.CurrentCulture), tag.X + tag.Width / 2, cy, size, Black, c.Me ? Tile : White, 1);
            string gap = right(c);
            double gw = Text(gap, size, Bold, text).Width;
            Put(d, gap, row.Right - 6, cy, size, Bold, text, 2);
            string who = (c.Number.Length > 0 ? "#" + c.Number + " " : "") + Short(c.Name);
            Put(d, who, tag.Right + 6, cy, size, c.Me ? Black : Semi, text, 0, Math.Max(10, row.Right - 12 - gw - tag.Right - 6));
            y += rowH;
        }
        _ = u;
    }

    /// <summary>"Max Verstappen" → "M. Verstappen".</summary>
    private static string Short(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length < 2 ? name : parts[0][0] + ". " + string.Join(' ', parts.Skip(1));
    }
}

/// <summary>Your place in the race large at the top (P3 / 24), then the field around you in order: the leader first,
/// each car's time to you (+ behind, − ahead).</summary>
internal sealed class PositionWidget : SimWidget
{
    protected override int LiveFps => 5;

    public override object? Key(LiveData data) => data.Sim is { } s
        ? $"{s.Position}/{s.FieldSize}|" + string.Join('|', s.Field?.Select(c => $"{c.Place},{c.Number},{c.Gap:0.0},{c.Laps},{c.InPits},{c.Me}") ?? Array.Empty<string>())
        : data.SimProvided;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Position"), out double top) is not { } s) return;
        double u = Unit(r);
        double big = Math.Clamp(u * 0.2, 16, 64);
        string place = s.Position > 0 ? "P" + s.Position : "—";
        double w = Put(d, place, r.X + 10, top - big * 0.1, big, Black, White);
        if (s.FieldSize > 0) Put(d, "/ " + s.FieldSize, r.X + 16 + w, top + big * 0.38, big * 0.42, Bold, Grey);
        double listTop = top + big * 1.25;
        if (s.Field is not { Count: > 0 } field) { Note(d, new Rect(r.X, listTop, r.Width, r.Bottom - listTop), F("{0} sends only your place", s.Game)); return; }
        int me = field.ToList().FindIndex(c => c.Me);
        if (me < 0) me = 0;
        // each car's time to you: the gaps between it and you added up
        var toMe = new float[field.Count];
        for (int i = me - 1; i >= 0; i--) toMe[i] = toMe[i + 1] - (float.IsNaN(field[i + 1].Gap) ? 0 : field[i + 1].Gap);
        for (int i = me + 1; i < field.Count; i++) toMe[i] = toMe[i - 1] + (float.IsNaN(field[i].Gap) ? 0 : field[i].Gap);
        var index = field.Select((c, i) => (c, i)).ToDictionary(x => x.c, x => x.i);
        RelativeWidget.Rows(d, r, listTop, field, me, c => c.Me ? "" : c.Laps > 0 && index[c] > me ? F("+{0}L", c.Laps) : Gap(toMe[index[c]]),
            c => index[c] < me ? White : Grey, pinFirst: me > 0 ? 1 : 0);
    }
}

/// <summary>The pedals as bars (throttle, brake, clutch) and their last 5 seconds as a trace, the steering under them.</summary>
internal sealed class InputsWidget : SimWidget
{
    private const int Keep = 150;
    private readonly Queue<(float T, float B)> trace = new();

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Inputs"), out double top) is not { } s) { trace.Clear(); return; }
        trace.Enqueue((s.Throttle, s.Brake));
        while (trace.Count > Keep) trace.Dequeue();
        double u = Unit(r);
        double barsW = Math.Min(r.Width * 0.3, u * 0.5), steerH = Math.Max(6, u * 0.06);
        var area = new Rect(r.X + 8, top, r.Width - 24 - barsW, r.Bottom - top - steerH - 16);
        var t = trace.ToArray();
        DrawTrace(d, area, t.Select(x => (double)x.T).ToArray(), Green);
        DrawTrace(d, area, t.Select(x => (double)x.B).ToArray(), Red);
        double bw = (barsW - 8) / 3;
        var colours = new[] { Green, Red, Cyan };
        var values = new[] { s.Throttle, s.Brake, s.Clutch };
        for (int i = 0; i < 3; i++)
            Bar(d, new Rect(area.Right + 8 + i * (bw + 4), top, bw, area.Height), values[i], colours[i], up: true);
        // the steering: a mark from the middle
        var steer = new Rect(r.X + 8, r.Bottom - 8 - steerH, r.Width - 16, steerH);
        Panel(d, steer, 3, Track, 1);
        double mid = steer.X + steer.Width / 2, at = steer.X + steer.Width * Math.Clamp(s.Steer, 0, 1);
        d.DrawRoundedRectangle(B(White), null, new Rect(Math.Min(mid, at), steer.Y, Math.Max(3, Math.Abs(at - mid)), steer.Height), 3, 3);
    }

    private static void DrawTrace(DrawingContext d, Rect area, double[] v, Color c)
    {
        if (v.Length < 2 || area.Width < 4 || area.Height < 4) return;
        var g = new StreamGeometry();
        using (var o = g.Open())
        {
            for (int i = 0; i < v.Length; i++)
            {
                var p = new Point(area.Right - (v.Length - 1 - i) * area.Width / (Keep - 1), area.Bottom - Math.Clamp(v[i], 0, 1) * area.Height);
                if (i == 0) o.BeginFigure(p, false, false); else o.LineTo(p, true, true);
            }
        }
        g.Freeze();
        d.PushClip(new RectangleGeometry(area));
        d.DrawGeometry(null, P(c, 2), g);
        d.Pop();
    }
}

/// <summary>The car's g-forces: a dot in rings of 1 and 2 g (or 3 when it's pulled more), its last second as a trail,
/// the figures side to side (lateral) and front to back.</summary>
internal sealed class GForceWidget : SimWidget
{
    private readonly Queue<Point> trail = new();

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("G-force"), out double top) is not { } s) { trail.Clear(); return; }
        double u = Unit(r);
        double size = Math.Clamp(u * 0.075, 9, 15);
        var area = new Rect(r.X + 8, top, r.Width - 16, r.Bottom - top - 8);
        double rad = Math.Min(area.Width * 0.6, area.Height) / 2 - 2;
        var c = new Point(area.X + area.Width * 0.38, area.Y + area.Height / 2);
        double most = Math.Max(2, Math.Ceiling(trail.Count == 0 ? 0 : trail.Max(p => Math.Max(Math.Abs(p.X), Math.Abs(p.Y)))));
        most = Math.Min(most, 5);
        for (int k = 1; k <= most; k++) d.DrawEllipse(null, P(Dim, 1), c, rad * k / most, rad * k / most);
        d.DrawLine(P(Dim, 1), new Point(c.X - rad, c.Y), new Point(c.X + rad, c.Y));
        d.DrawLine(P(Dim, 1), new Point(c.X, c.Y - rad), new Point(c.X, c.Y + rad));
        var g = new Point(s.GLat, s.GLong);
        trail.Enqueue(g);
        while (trail.Count > 30) trail.Dequeue();
        Point At(Point p) => new(c.X + Math.Clamp(p.X / most, -1, 1) * rad, c.Y - Math.Clamp(p.Y / most, -1, 1) * rad);
        Point? last = null;
        foreach (var p in trail)
        {
            var at = At(p);
            if (last is { } l) d.DrawLine(P(Over(Cyan, 0.5), 2), l, at);
            last = at;
        }
        d.DrawEllipse(B(Red), null, At(g), Math.Max(4, rad * 0.08), Math.Max(4, rad * 0.08));
        double tx = area.X + area.Width * 0.78;
        double big = Math.Clamp(u * 0.16, 12, 40);
        Centred(d, T("LAT"), tx, area.Y + area.Height * 0.2, size, Bold, Grey);
        Centred(d, Math.Abs(s.GLat).ToString("0.0", CultureInfo.CurrentCulture), tx, area.Y + area.Height * 0.36, big, Black, White);
        Centred(d, s.GLong >= 0 ? T("ACCEL") : T("BRAKE"), tx, area.Y + area.Height * 0.6, size, Bold, Grey);
        Centred(d, Math.Abs(s.GLong).ToString("0.0", CultureInfo.CurrentCulture), tx, area.Y + area.Height * 0.76, big, Black, s.GLong < 0 ? Red : White);
    }
}

/// <summary>Each tyre's temperature, coloured cold (blue) to hot (red), laid out as on the car.</summary>
internal sealed class TiresWidget : SimWidget
{
    protected override int LiveFps => 4;

    public override object? Key(LiveData data) => data.Sim is { } s ? string.Join(',', s.Tires.Select(t => float.IsNaN(t) ? "-" : t.ToString("0"))) + s.Game : data.SimProvided;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Tyres"), out double top) is not { } s) return;
        if (s.Tires.All(float.IsNaN)) { Note(d, r, F("{0} doesn't send tyre temperatures while driving", s.Game)); return; }
        double u = Unit(r);
        var area = new Rect(r.X + 10, top + 2, r.Width - 20, r.Bottom - top - 12);
        double tw = Math.Min(area.Width * 0.3, area.Height * 0.32), th = area.Height * 0.44;
        double gx = area.Width - tw * 2, size = Math.Clamp(Math.Min(tw * 0.42, th * 0.36), 10, 40);
        for (int w = 0; w < 4; w++)
        {
            float c = s.Tires[w];
            var tyre = new Rect(area.X + (w % 2 == 0 ? 0 : tw + gx), area.Y + (w < 2 ? 0 : area.Height - th), tw, th);
            Lit(d, tyre, Tyre(c), 8, 0.25);
            Centred(d, Temp(c), tyre.X + tyre.Width / 2, tyre.Y + tyre.Height / 2, size, Black, White);
        }
        // the car between them
        var body = new Rect(area.X + tw + gx * 0.25, area.Y + area.Height * 0.08, gx * 0.5, area.Height * 0.84);
        Panel(d, body, 10, Track, 1.5);
        _ = u;
    }

    /// <summary>A tyre's colour by its temperature, °C: blue cold, green right, yellow warm, red hot.</summary>
    private static Color Tyre(double c) => double.IsNaN(c) ? Grey : c < 65 ? Blue : c < 95 ? Green : c < 110 ? Yellow : Red;
}

/// <summary>The lap being driven large, the last and best laps, and the last against the best.</summary>
internal sealed class LapsWidget : SimWidget
{
    protected override int LiveFps => 10;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Laps"), out double top) is not { } s) return;
        double u = Unit(r);
        Put(d, s.Laps > 0 ? F("LAP {0}/{1}", s.Lap, s.Laps) : F("LAP {0}", s.Lap), r.Right - 10, r.Y + u * 0.045, Math.Clamp(u * 0.075, 9, 15), Bold, Grey, 2);
        double big = Math.Clamp(Math.Min(u * 0.26, r.Width / 6), 14, 72);
        Centred(d, Time(s.CurrentLap), r.X + r.Width / 2, top + big * 0.62, big, Black, s.LapInvalid ? Red : White);
        double rowY = top + big * 1.35, rowH = (r.Bottom - 8 - rowY) / 2, size = Math.Clamp(rowH * 0.5, 9, 30);
        if (rowH < 10) return;
        float delta = s.LastLap > 0 && s.BestLap > 0 ? s.LastLap - s.BestLap : float.NaN;
        Put(d, T("LAST"), r.X + 10, rowY, size * 0.6, Bold, Cyan);
        Put(d, Time(s.LastLap), r.X + r.Width * 0.62, rowY - size * 0.15, size, Black, White, 2);
        if (!float.IsNaN(delta)) Put(d, Gap(delta), r.Right - 10, rowY - size * 0.05, size * 0.8, Bold, delta <= 0.0005 ? Green : Red, 2);
        Put(d, T("BEST"), r.X + 10, rowY + rowH, size * 0.6, Bold, Cyan);
        Put(d, Time(s.BestLap), r.X + r.Width * 0.62, rowY + rowH - size * 0.15, size, Black, Purple, 2);
    }
}

/// <summary>Fuel left, as a share and a bar, and how many laps it lasts at the last laps' use.</summary>
internal sealed class FuelWidget : SimWidget
{
    protected override int LiveFps => 2;
    private int lap = -1;
    private float atLapStart = -1;
    private readonly List<float> perLap = new();

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Fuel"), out double top) is not { } s) return;
        if (s.Fuel <= 0) { Note(d, r, F("{0} doesn't send the fuel", s.Game)); return; }
        // each lap's use, as the laps change (a refuel starts again)
        if (s.Lap != lap)
        {
            if (lap >= 0 && s.Lap == lap + 1 && atLapStart > s.Fuel) { perLap.Add(atLapStart - s.Fuel); if (perLap.Count > 5) perLap.RemoveAt(0); }
            else if (atLapStart >= 0 && s.Fuel > atLapStart) perLap.Clear();
            lap = s.Lap;
            atLapStart = s.Fuel;
        }
        double u = Unit(r);
        double big = Math.Clamp(u * 0.28, 14, 80);
        Centred(d, $"{s.Fuel * 100:0}%", r.X + r.Width / 2, top + big * 0.6, big, Black, s.Fuel < 0.1 ? Red : White);
        var bar = new Rect(r.X + 12, top + big * 1.25, r.Width - 24, Math.Max(8, u * 0.08));
        Bar(d, bar, s.Fuel, s.Fuel < 0.1 ? Red : s.Fuel < 0.25 ? Yellow : Cyan);
        double size = Math.Clamp(u * 0.09, 9, 22);
        string laps = perLap.Count > 0 ? F("{0:0.0} laps left", s.Fuel / perLap.Average()) : T("Laps left after a lap");
        Centred(d, laps, r.X + r.Width / 2, bar.Bottom + size * 1.2, size, Bold, perLap.Count > 0 ? White : Grey);
    }
}

/// <summary>The engine (Forza's): power and torque now, the boost, and the last 10 seconds of power as a graph.</summary>
internal sealed class PowerWidget : SimWidget
{
    private const int Keep = 150;
    private readonly Queue<double> power = new();
    private double most = 1;

    protected override int LiveFps => 15;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Power"), out double top) is not { } s) { power.Clear(); return; }
        if (s.Power == 0 && s.Torque == 0) { Note(d, r, F("{0} doesn't send the engine's power", s.Game)); return; }
        double hp = Math.Max(0, s.Power) / (LiveData.Mph ? 745.7 : 1000);
        power.Enqueue(hp);
        while (power.Count > Keep) power.Dequeue();
        most = Math.Max(most, hp);
        double u = Unit(r);
        double big = Math.Clamp(u * 0.22, 14, 64);
        Put(d, $"{hp:0}", r.Right - u * 0.2, r.Y + u * 0.02, big, Black, White, 2);
        Put(d, LiveData.Mph ? T("HP") : T("KW"), r.Right - u * 0.06, r.Y + u * 0.02 + big * 0.55, big * 0.3, Bold, Grey, 2);
        double size = Math.Clamp(u * 0.075, 9, 15);
        Put(d, F("{0:0} N·m  ·  {1:0.0} psi", Math.Max(0, s.Torque), s.Boost), r.X + size * 0.9, top, size, Semi, Grey, 0, r.Width * 0.6);
        var area = new Rect(r.X + 6, r.Y + Math.Max(big * 1.2, top - r.Y + size * 1.6), r.Width - 12, 0);
        area.Height = Math.Max(0, r.Bottom - 6 - area.Y);
        var v = power.ToArray();
        if (v.Length < 2 || area.Height < 6) return;
        var g = new StreamGeometry();
        using (var o = g.Open())
        {
            o.BeginFigure(new Point(area.Right - (v.Length - 1) * area.Width / (Keep - 1), area.Bottom), true, true);
            for (int i = 0; i < v.Length; i++)
                o.LineTo(new Point(area.Right - (v.Length - 1 - i) * area.Width / (Keep - 1), area.Bottom - v[i] / (most * 1.1) * area.Height), true, true);
            o.LineTo(new Point(area.Right, area.Bottom), false, false);
        }
        g.Freeze();
        d.DrawGeometry(B(Over(Orange, 0.18)), P(Orange, 1.5), g);
    }
}
