using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static DaisysApp.Applets.ButtonBox.WDraw;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>(4.33.0h) A widget showing Star Citizen's telemetry (<see cref="ScFeed"/>, read while one is showing). The
/// looks are the box's own (navy tiles, cyan), not the game's screens.</summary>
internal abstract class ScWidget : LiveWidget
{
    public override bool UsesSc => true;

    /// <summary>Frames a second while the game is sending (it sends 20).</summary>
    protected virtual int LiveFps => 10;

    /// <summary>It needs the player at a vehicle's controls (else: on foot is fine).</summary>
    protected virtual bool NeedsShip => true;

    public override int Fps(LiveData data) => data.Sc == null ? 1 : LiveFps;

    /// <summary>The title and, when there's nothing to show, why; the reading, or null.</summary>
    protected ScReading? Begin(DrawingContext d, Rect r, LiveData data, string title, out double top)
    {
        top = Titled(d, r, title);
        if (Why(data) is { } why)
        {
            // (4.34.0r) the game sending, the widget just not for now (loading, menus, on foot): standby, not an error
            if (data.Sc != null) Standby(d, r, why); else Note(d, r, why);
            return null;
        }
        return data.Sc;
    }

    /// <summary>Why there's nothing to show (null: there is).</summary>
    protected string? Why(LiveData data)
    {
        if (data.Sc is not { } s) return string.IsNullOrEmpty(data.ScStatus) ? T("Waiting for Star Citizen") : data.ScStatus;
        if (s.GameState != 3) return s.GameState == 2 ? T("Loading") : T("In the menus");
        if (NeedsShip && !s.InVehicle) return T("Not at a ship's controls");
        if (!NeedsShip && !s.HasActor) return T("Waiting for Star Citizen");
        return null;
    }

    /// <summary>Whether something is flashing this frame (warning lights flash about twice a second).</summary>
    protected static bool FlashOn(LiveData data) => data.Ms / 300 % 2 == 0;

    // ---- shared drawing ----

    public static string Dist(double m)
    {
        if (double.IsNaN(m)) return "—";
        double a = Math.Abs(m);
        return a < 1000 ? F("{0:0} m", m) : a < 1e6 ? F("{0:0.0} km", m / 1e3) : a < 1e9 ? F("{0:0.0} Mm", m / 1e6) : F("{0:0.00} Gm", m / 1e9);
    }

    public static string Clock(float s)
    {
        if (float.IsNaN(s) || s < 0) return "—";
        var t = TimeSpan.FromSeconds(s);
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture) : t.ToString(@"m\:ss", CultureInfo.InvariantCulture);
    }

    public static string Pct(float v) => float.IsNaN(v) ? "—" : F("{0:0}%", Math.Clamp(v, 0, 1) * 100);

    /// <summary>Cyan when full, yellow under two thirds, red under a third, grey when gone.</summary>
    public static Color Level(float v) => float.IsNaN(v) ? Grey : v <= 0.001 ? Dim : v < 0.33 ? Red : v < 0.66 ? Yellow : Cyan;
    /// <summary>(4.33.0j) A tank's colour: <paramref name="c"/>, yellow under 30%, red under 15%.</summary>
    public static Color Tank(float v, Color c) => float.IsNaN(v) ? Grey : v < 0.15 ? Red : v < 0.3 ? Yellow : c;
    /// <summary>(4.33.0j) Text in a warning colour (red or yellow) keeps it; anything else is white.</summary>
    public static Color Alert(Color c) => c == Red || c == Yellow ? c : White;

    public static string GearText(int g) => g switch { 1 => T("UP"), 2 => T("LOWERING"), 3 => T("DOWN"), 4 => T("RAISING"), _ => "—" };
    public static Color GearColour(int g) => g switch { 3 => Green, 2 or 4 => Yellow, 1 => Grey, _ => Dim };

    public static string ModeText(ScReading s) => s.MasterMode switch { 1 => T("NAV"), 2 => T("SCM"), 3 => T("STEALTH"), _ => "—" };
    public static Color ModeColour(ScReading s) => !s.Spooled && s.MasterMode != 0 ? Yellow : s.MasterMode switch { 1 => Cyan, 2 => Orange, 3 => Purple, _ => Grey };

    public static string QuantumText(int q) => q switch { 1 => T("OFF"), 2 => T("READY"), 3 => T("SPOOLING"), 4 => T("TRAVELLING"), 5 => T("COOLDOWN"), _ => "—" };
    public static Color QuantumColour(int q) => q switch { 2 => Green, 3 => Yellow, 4 => Cyan, 5 => Orange, _ => Grey };

    public static readonly string[] WarningNames = { "PWR", "WPN", "THR", "SHLD", "COOL", "QDRV", "RADR", "PROX", "HIT", "MISL" };
    public static readonly string[] PowerNames = { "PLANT", "ENGINES", "WEAPONS", "COOLERS", "LIFE", "GRAVITY", "SENSORS", "SHLD GEN", "SHLD EMIT" };

    /// <summary>A warning light's colour and how lit it is (0: off) in its state; flashing ones blink.</summary>
    public static (Color Colour, double Tint) Warning(int state, bool flashOn) => state switch
    {
        1 => (Green, 0.18),
        3 => (Yellow, flashOn ? 0.45 : 0.15),
        4 => (Yellow, 0.4),
        5 => (Red, flashOn ? 0.5 : 0.15),
        6 => (Red, 0.45),
        _ => (Grey, 0),
    };

    /// <summary>A warning light: off, a black box with a dim outline; on, lit in its colour.</summary>
    public static Color WarningLight(DrawingContext d, Rect cell, int state, bool flashOn)
    {
        var (c, tint) = Warning(state, flashOn);
        if (tint <= 0) { Panel(d, cell, 4, Track); return Grey; }
        Lit(d, cell, c, 4, tint);
        return tint >= 0.4 ? White : c;
    }

    /// <summary>A small labelled cell: the label at its top in cyan, the value large under it.</summary>
    public static void Chip(DrawingContext d, Rect c, string label, string value, Color colour, double u)
    {
        Panel(d, c);
        Centred(d, label, c.X + c.Width / 2, c.Y + c.Height * 0.26, Math.Clamp(u * 0.045, 8, 13), Bold, Cyan);
        if (value == "✓")
        {
            // (4.34.0u) a big check mark, drawn (the text one is small)
            double h = Math.Min(c.Height * 0.42, c.Width * 0.5), cx = c.X + c.Width / 2, cy = c.Y + c.Height * 0.66;
            var g = new StreamGeometry();
            using (var k = g.Open())
            {
                k.BeginFigure(new Point(cx - h * 0.55, cy), false, false);
                k.LineTo(new Point(cx - h * 0.15, cy + h * 0.38), true, true);
                k.LineTo(new Point(cx + h * 0.6, cy - h * 0.42), true, true);
            }
            g.Freeze();
            d.DrawGeometry(null, P(colour, Math.Max(3, h * 0.17)), g);
            return;
        }
        double size = Fit(value, c.Height * 0.4, Black, c.Width - 8);
        Centred(d, value, c.X + c.Width / 2, c.Y + c.Height * 0.66, size, Black, colour);
    }

    /// <summary>A row of chips across an area.</summary>
    public static void Chips(DrawingContext d, Rect area, double u, params (string Label, string Value, Color Colour)[] cells)
    {
        const double gap = 4;
        double w = (area.Width - gap * (cells.Length - 1)) / cells.Length;
        for (int i = 0; i < cells.Length; i++)
            Chip(d, new Rect(area.X + i * (w + gap), area.Y, w, area.Height), cells[i].Label, cells[i].Value, cells[i].Colour, u);
    }

    /// <summary>A labelled bar: the label left, the percent right, the bar under them.</summary>
    public static void LabelBar(DrawingContext d, Rect a, string label, float v, Color c, double u)
    {
        double size = Math.Clamp(u * 0.05, 8, 14);
        Put(d, label, a.X, a.Y, size, Bold, Grey);
        Put(d, Pct(v), a.Right, a.Y, size, Bold, White, 2);
        double y = a.Y + size * 1.45;
        Bar(d, new Rect(a.X, y, a.Width, Math.Max(4, a.Bottom - y)), float.IsNaN(v) ? 0 : v, c);
    }

    /// <summary>The ten warning lights in a grid (5 × 2).</summary>
    public static void WarningGrid(DrawingContext d, Rect a, ScReading s, bool flashOn, int cols = 5)
    {
        const double gap = 4;
        int rows = (WarningNames.Length + cols - 1) / cols;
        double w = (a.Width - gap * (cols - 1)) / cols, h = (a.Height - gap * (rows - 1)) / rows;
        for (int i = 0; i < WarningNames.Length; i++)
        {
            var cell = new Rect(a.X + i % cols * (w + gap), a.Y + i / cols * (h + gap), w, h);
            var text = WarningLight(d, cell, s.HasWarnings ? s.Warnings[i] : 0, flashOn);
            double size = Fit(WarningNames[i], Math.Min(h * 0.45, 16), Black, w - 6);
            Centred(d, WarningNames[i], cell.X + w / 2, cell.Y + h / 2, size, Black, text);
        }
    }

    /// <summary>The ship's power: each system lit when it's powered.</summary>
    public static void PowerGrid(DrawingContext d, Rect a, ScReading s, int cols = 3)
    {
        const double gap = 4;
        int rows = (PowerNames.Length + cols - 1) / cols;
        double w = (a.Width - gap * (cols - 1)) / cols, h = (a.Height - gap * (rows - 1)) / rows;
        for (int i = 0; i < PowerNames.Length; i++)
        {
            var cell = new Rect(a.X + i % cols * (w + gap), a.Y + i / cols * (h + gap), w, h);
            bool on = s.HasPower && s.Power[i];
            if (on) Lit(d, cell, Green, 5, 0.18); else Panel(d, cell, 5, Track);
            double size = Fit(PowerNames[i], Math.Min(h * 0.36, 15), Bold, w - 8);
            Centred(d, PowerNames[i], cell.X + w / 2, cell.Y + h / 2, size, Bold, on ? White : Grey);
        }
    }

    /// <summary>An arc round (cx, cy): degrees clockwise from straight up.</summary>
    public static void Arc(DrawingContext d, double cx, double cy, double radius, double from, double to, Pen pen)
    {
        Point At(double deg) { double a = (deg - 90) * Math.PI / 180; return new Point(cx + radius * Math.Cos(a), cy + radius * Math.Sin(a)); }
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(At(from), false, false);
            c.ArcTo(At(to), new Size(radius, radius), 0, to - from > 180, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        d.DrawGeometry(null, pen, g);
    }

    /// <summary>A ship seen from above (a simple arrowhead, nose up), and its shields round it: one ring, front and
    /// back halves, or four quarters (the game's faces: front, back, left, right), each coloured by how full it is.</summary>
    public static void ShipShields(DrawingContext d, double cx, double cy, double radius, ScReading s, float hull)
    {
        double k = radius * 0.55;
        var ship = new StreamGeometry();
        using (var c = ship.Open())
        {
            c.BeginFigure(new Point(cx, cy - k), true, true);
            c.LineTo(new Point(cx + k * 0.72, cy + k * 0.8), true, true);
            c.LineTo(new Point(cx, cy + k * 0.45), true, true);
            c.LineTo(new Point(cx - k * 0.72, cy + k * 0.8), true, true);
        }
        ship.Freeze();
        d.DrawGeometry(B(Over(Level(hull), 0.25)), P(Level(hull), 1.5), ship);
        double w = Math.Max(3, radius * 0.08);
        Arc(d, cx, cy, radius, 0, 359.9, P(Track, w));
        var f = s.Faces;
        if (f.Length == 0)
        {
            if (!float.IsNaN(s.Shields)) Arc(d, cx, cy, radius, 0, 359.9, P(Level(s.Shields), w));
            return;
        }
        (double From, double To)[] spans = f.Length switch
        {
            1 => new[] { (0.0, 359.9) },
            2 => new[] { (-88.0, 88.0), (92.0, 268.0) },
            _ => new[] { (-43.0, 43.0), (137.0, 223.0), (227.0, 313.0), (47.0, 133.0) }, // front, back, left, right
        };
        for (int i = 0; i < Math.Min(spans.Length, f.Length); i++)
            Arc(d, cx, cy, radius, spans[i].From, spans[i].To, P(Level(f[i]), w));
    }

    /// <summary>A compass tape across an area: 90° of it, the heading in a box in the middle.</summary>
    public static void Compass(DrawingContext d, Rect a, float heading, double u)
    {
        Panel(d, a, 5);
        if (float.IsNaN(heading)) return;
        d.PushClip(new RectangleGeometry(a));
        double cx = a.X + a.Width / 2, per = a.Width / 90.0, size = Math.Clamp(a.Height * 0.36, 8, 14);
        int first = (int)Math.Floor((heading - 50) / 10) * 10;
        for (int deg = first; deg <= heading + 50; deg += 10)
        {
            double x = cx + (deg - heading) * per;
            int n = ((deg % 360) + 360) % 360;
            bool major = n % 30 == 0;
            d.DrawLine(P(major ? White : Grey, 1.5), new Point(x, a.Bottom - (major ? a.Height * 0.35 : a.Height * 0.2)), new Point(x, a.Bottom - 2));
            if (major && Math.Abs(x - cx) > size * 2.4)
            {
                string label = n switch { 0 => "N", 90 => "E", 180 => "S", 270 => "W", _ => (n / 10).ToString(CultureInfo.InvariantCulture) };
                Put(d, label, x, a.Y + 2, size, Bold, n % 90 == 0 ? Cyan : Grey, 1);
            }
        }
        d.Pop();
        string h = (((int)Math.Round(heading) % 360 + 360) % 360).ToString("000", CultureInfo.InvariantCulture);
        double bw = size * 2.6;
        var box = new Rect(cx - bw / 2, a.Y, bw, a.Height);
        d.DrawRoundedRectangle(Brushes.Black, P(Cyan, 1.2), box, 4, 4);
        Centred(d, h, cx, a.Y + a.Height / 2, Math.Min(a.Height * 0.55, 18), Black, White);
    }
}

// ================================================================ dashboards (2 × 2, the whole screen)

/// <summary>Flying: a compass across the top, speed on the left, altitude and climb on the right, hydrogen and
/// quantum fuel at the edges, boost under the speed, and master mode, gear, coupled and G along the bottom.</summary>
internal sealed class ScFlightDash : ScWidget
{
    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Flight"), out double top) is not { } s) return;
        double u = Unit(r), pad = 8;
        double tw = TitleWidth(r, T("Flight"));
        Compass(d, new Rect(r.X + tw + 6, r.Y + 5, r.Width - tw - 6 - pad, Math.Max(16, top - r.Y - 4)), s.Heading, u);
        double bottomH = r.Height * 0.24, midTop = top + 6, midBottom = r.Bottom - bottomH - 6, midH = midBottom - midTop;
        // fuel at the edges: hydrogen left, quantum right
        double fw = Math.Max(8, r.Width * 0.025);
        Bar(d, new Rect(r.X + pad, midTop, fw, midH), s.Fuel, Tank(s.Fuel, Cyan), up: true);
        Bar(d, new Rect(r.Right - pad - fw, midTop, fw, midH), s.QuantumFuel, Tank(s.QuantumFuel, Purple), up: true);
        double small = Math.Clamp(u * 0.05, 8, 13);
        Put(d, "H", r.X + pad + fw + 3, midBottom - small * 1.3, small, Bold, Cyan);
        Put(d, "Q", r.Right - pad - fw - 3, midBottom - small * 1.3, small, Bold, Purple, 2);
        // speed, and boost under it
        double lx = r.X + r.Width * 0.3, rx = r.X + r.Width * 0.72;
        string speed = float.IsNaN(s.Speed) ? "—" : s.Speed.ToString("0", CultureInfo.CurrentCulture);
        Centred(d, speed, lx, midTop + midH * 0.36, Fit(speed, midH * 0.5, Black, r.Width * 0.4), Black, s.Boosting ? Orange : White);
        Centred(d, T("M/S"), lx, midTop + midH * 0.66, small, Bold, Grey);
        var boost = new Rect(lx - r.Width * 0.16, midTop + midH * 0.8, r.Width * 0.32, Math.Max(6, midH * 0.08));
        Bar(d, boost, s.BoostReserve, s.BoostCritical ? Red : s.Boosting ? Orange : Yellow);
        Put(d, T("BOOST"), boost.X, boost.Bottom + 2, small * 0.9, Bold, Grey);
        // altitude (above sea level near a planet, else above the ground) and climb
        bool sea = !float.IsNaN(s.Altitude);
        float alt = sea ? s.Altitude : s.RadarAltitude;
        string altText = float.IsNaN(alt) || (!sea && alt <= 0) ? "—" : Dist(alt);
        Centred(d, altText, rx, midTop + midH * 0.3, Fit(altText, midH * 0.3, Black, r.Width * 0.36), Black, White);
        Centred(d, sea ? T("ALTITUDE") : T("ABOVE GROUND"), rx, midTop + midH * 0.52, small, Bold, Grey);
        if (!float.IsNaN(s.ClimbRate))
        {
            string climb = (s.ClimbRate > 0.5 ? "▲ " : s.ClimbRate < -0.5 ? "▼ " : "") + Math.Abs(s.ClimbRate).ToString("0", CultureInfo.CurrentCulture) + " m/s";
            Centred(d, climb, rx, midTop + midH * 0.74, Math.Clamp(midH * 0.13, 10, 24), Bold, s.ClimbRate < -20 ? Red : s.ClimbRate < -0.5 ? Yellow : s.ClimbRate > 0.5 ? Green : Grey);
        }
        string g = float.IsNaN(s.G) ? "—" : F("{0:0.0}", s.G);
        Chips(d, new Rect(r.X + pad, r.Bottom - bottomH - 2, r.Width - pad * 2, bottomH - 6), u,
            (T("MODE"), ModeText(s), ModeColour(s)),
            (T("GEAR"), s.Landed ? T("LANDED") : GearText(s.Gear), s.Landed ? Green : GearColour(s.Gear)),
            (T("FLIGHT"), s.Coupled.Active ? T("COUPLED") : T("DECOUPLED"), s.Coupled.Active ? White : Orange),
            (T("G"), g, !float.IsNaN(s.G) && Math.Abs(s.G) > 6 ? Red : White));
    }
}

/// <summary>Defence: the ship and its shields round it in the middle, shields and hull large either side, and the
/// hit, missile and proximity warnings and countermeasures along the bottom.</summary>
internal sealed class ScShieldsDash : ScWidget
{
    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Shields & hull"), out double top) is not { } s) return;
        double u = Unit(r), pad = 8, bottomH = r.Height * 0.24;
        double midTop = top + 2, midBottom = r.Bottom - bottomH - 6, midH = midBottom - midTop, cx = r.X + r.Width / 2;
        ShipShields(d, cx, midTop + midH / 2, Math.Min(midH, r.Width * 0.4) * 0.44, s, s.Hull);
        double side = r.Width * 0.2, small = Math.Clamp(u * 0.05, 8, 13);
        double lx = r.X + pad + side / 2 + 4, rx = r.Right - pad - side / 2 - 4;
        string sh = Pct(s.Shields), hull = Pct(s.Hull);
        Centred(d, sh, lx, midTop + midH * 0.42, Fit(sh, midH * 0.3, Black, side + 20), Black, Level(s.Shields));
        Centred(d, T("SHIELDS"), lx, midTop + midH * 0.66, small, Bold, Grey);
        Centred(d, hull, rx, midTop + midH * 0.42, Fit(hull, midH * 0.3, Black, side + 20), Black, Level(s.Hull));
        Centred(d, T("HULL"), rx, midTop + midH * 0.66, small, Bold, Grey);
        bool flash = FlashOn(data);
        var bottom = new Rect(r.X + pad, r.Bottom - bottomH - 2, r.Width - pad * 2, bottomH - 6);
        double half = bottom.Width * 0.55;
        // HIT, MISL, PROX, SHLD
        int[] which = { 8, 9, 7, 3 };
        const double gap = 4;
        double w = (half - gap * 3) / 4;
        for (int i = 0; i < which.Length; i++)
        {
            var cell = new Rect(bottom.X + i * (w + gap), bottom.Y, w, bottom.Height);
            var text = WarningLight(d, cell, s.HasWarnings ? s.Warnings[which[i]] : 0, flash);
            Centred(d, WarningNames[which[i]], cell.X + w / 2, cell.Y + cell.Height / 2, Fit(WarningNames[which[i]], cell.Height * 0.36, Black, w - 6), Black, text);
        }
        Chips(d, new Rect(bottom.X + half + gap, bottom.Y, bottom.Width - half - gap, bottom.Height), u,
            (T("DECOYS"), s.Decoys < 0 ? "—" : s.Decoys.ToString(CultureInfo.CurrentCulture), s.Decoys == 0 ? Red : White),
            (T("NOISE"), s.Noise < 0 ? "—" : s.Noise.ToString(CultureInfo.CurrentCulture), s.Noise == 0 ? Red : White));
    }
}

/// <summary>Systems: what's powered (3 × 3) on the left, the ten warning lights on the right, and doors, lights,
/// fuel along the bottom.</summary>
internal sealed class ScSystemsDash : ScWidget
{
    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Systems"), out double top) is not { } s) return;
        double u = Unit(r), pad = 8, bottomH = r.Height * 0.24;
        var mid = new Rect(r.X + pad, top + 2, r.Width - pad * 2, r.Bottom - bottomH - 8 - top - 2);
        double split = mid.Width * 0.58;
        PowerGrid(d, new Rect(mid.X, mid.Y, split - 4, mid.Height), s);
        WarningGrid(d, new Rect(mid.X + split + 4, mid.Y, mid.Width - split - 4, mid.Height), s, FlashOn(data), cols: 2);
        Chips(d, new Rect(r.X + pad, r.Bottom - bottomH - 2, r.Width - pad * 2, bottomH - 6), u,
            (T("DOORS"), s.DoorOpen == 0 ? "—" : s.DoorOpen == 1 ? T("OPEN") : s.DoorLock == 2 ? T("LOCKED") : T("SHUT"), s.DoorOpen == 1 ? Yellow : s.DoorLock == 2 ? Green : White),
            (T("LIGHTS"), s.Lights ? T("ON") : T("OFF"), s.Lights ? Yellow : Grey),
            (T("FUEL"), Pct(s.Fuel), Alert(Tank(s.Fuel, White))),
            (T("QT FUEL"), Pct(s.QuantumFuel), Alert(Tank(s.QuantumFuel, White))));
    }
}

/// <summary>Quantum travel: the drive's state large, where to, how far and how long, the spool and calibration bars,
/// and the quantum fuel.</summary>
internal sealed class ScQuantumDash : ScWidget
{
    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Quantum"), out double top) is not { } s) return;
        double u = Unit(r), pad = 10;
        string state = QuantumText(s.Quantum);
        double y = top + r.Height * 0.12;
        Centred(d, state, r.X + r.Width / 2, y, Fit(state, r.Height * 0.15, Black, r.Width - pad * 2), Black, QuantumColour(s.Quantum));
        y += r.Height * 0.12;
        string to = s.QuantumTo.Length > 0 ? s.QuantumTo : T("No destination");
        double size = Fit(to, Math.Clamp(u * 0.08, 10, 22), Bold, r.Width - pad * 2);
        Put(d, to, r.X + r.Width / 2, y, size, Bold, s.QuantumTo.Length > 0 ? White : Grey, 1, r.Width - pad * 2);
        y += size * 1.6;
        double barsH = r.Height * 0.3;
        var bars = new Rect(r.X + pad, y, r.Width - pad * 2, barsH);
        double third = (bars.Height - 8) / 3;
        LabelBar(d, new Rect(bars.X, bars.Y, bars.Width, third), T("SPOOL"), s.QuantumSpool, s.QuantumSpool >= 0.999 ? Green : Yellow, u);
        LabelBar(d, new Rect(bars.X, bars.Y + third + 4, bars.Width, third), T("CALIBRATION"), s.QuantumCalibration, s.QuantumCalibration >= 0.999 ? Green : Cyan, u);
        LabelBar(d, new Rect(bars.X, bars.Y + (third + 4) * 2, bars.Width, third), T("QUANTUM FUEL"), s.QuantumFuel, Tank(s.QuantumFuel, Purple), u);
        double bottomH = r.Bottom - bars.Bottom - 10;
        if (bottomH > 20)
            Chips(d, new Rect(r.X + 8, bars.Bottom + 6, r.Width - 16, bottomH), u,
                (T("DISTANCE"), Dist(s.QuantumDistance), White),
                (T("ETA"), Clock(s.QuantumEta), White),
                (T("MODE"), ModeText(s), ModeColour(s)));
    }
}

/// <summary>Combat: the weapons (each lit when it's ready), the preset and gimbals, shields and hull, and the
/// countermeasures.</summary>
internal sealed class ScCombatDash : ScWidget
{
    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Combat"), out double top) is not { } s) return;
        double u = Unit(r), pad = 8, bottomH = r.Height * 0.24;
        var mid = new Rect(r.X + pad, top + 2, r.Width - pad * 2, r.Bottom - bottomH - 8 - top - 2);
        double split = mid.Width * 0.6;
        // the weapons, a line each
        var list = new Rect(mid.X, mid.Y, split - 6, mid.Height);
        var weapons = s.Weapons;
        if (!s.HasWeapons || weapons.Count == 0) Quiet(d, list, T("No weapons"));
        else
        {
            int rows = Math.Max(4, Math.Min(weapons.Count, 8));
            double lh = list.Height / rows, size = Math.Clamp(lh * 0.55, 8, 16);
            for (int i = 0; i < Math.Min(weapons.Count, rows); i++)
            {
                var wpn = weapons[i];
                double ly = list.Y + i * lh;
                var colour = !wpn.Powered ? Dim : wpn.Ready ? Green : Yellow;
                d.DrawEllipse(B(colour), null, new Point(list.X + size * 0.5, ly + lh / 2), size * 0.32, size * 0.32);
                Put(d, wpn.Name, list.X + size * 1.2, ly + (lh - size * 1.33) / 2, size, Semi, wpn.Powered ? (wpn.InPreset ? White : Grey) : Grey, 0, list.Width - size * 1.2);
            }
        }
        // shields and hull, and the preset
        var right = new Rect(mid.X + split, mid.Y, mid.Width - split, mid.Height);
        double q = (right.Height - 8) / 3;
        LabelBar(d, new Rect(right.X, right.Y, right.Width, q), T("SHIELDS"), s.Shields, Level(s.Shields), u);
        LabelBar(d, new Rect(right.X, right.Y + q + 4, right.Width, q), T("HULL"), s.Hull, Level(s.Hull), u);
        double small = Math.Clamp(u * 0.05, 8, 14);
        Put(d, T("PRESET"), right.X, right.Y + (q + 4) * 2, small, Bold, Grey);
        Put(d, s.Preset.Length > 0 ? s.Preset : "—", right.X, right.Y + (q + 4) * 2 + small * 1.4, Math.Clamp(q * 0.4, 9, 18), Bold, White, 0, right.Width);
        Chips(d, new Rect(r.X + pad, r.Bottom - bottomH - 2, r.Width - pad * 2, bottomH - 6), u,
            (T("MODE"), ModeText(s), ModeColour(s)),
            (T("GIMBALS"), s.GimbalsLocked ? T("LOCKED") : T("FREE"), s.GimbalsLocked ? Yellow : White),
            (T("DECOYS"), s.Decoys < 0 ? "—" : s.Decoys.ToString(CultureInfo.CurrentCulture), s.Decoys == 0 ? Red : White),
            (T("NOISE"), s.Noise < 0 ? "—" : s.Noise.ToString(CultureInfo.CurrentCulture), s.Noise == 0 ? Red : White));
    }
}

/// <summary>The pilot (on foot too): health, oxygen, food and water, temperature and heart rate, where they are and
/// whose law applies, CrimeStat, aUEC, and the tracked contract.</summary>
internal sealed class ScPilotDash : ScWidget
{
    protected override bool NeedsShip => false;
    protected override int LiveFps => 4;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Pilot"), out double top) is not { } s) return;
        double u = Unit(r), pad = 8;
        double small = Math.Clamp(u * 0.05, 8, 14);
        var left = new Rect(r.X + pad, top + 2, r.Width * 0.46, r.Height * 0.52);
        double q = (left.Height - 12) / 4;
        LabelBar(d, new Rect(left.X, left.Y, left.Width, q), T("HEALTH"), Ratio(s.Health, s.HealthMax), Level(Ratio(s.Health, s.HealthMax)), u);
        LabelBar(d, new Rect(left.X, left.Y + (q + 4), left.Width, q), T("OXYGEN"), Ratio(s.Oxygen, s.OxygenMax), ScOnFootDash.Low(Ratio(s.Oxygen, s.OxygenMax), Cyan), u);
        LabelBar(d, new Rect(left.X, left.Y + (q + 4) * 2, left.Width, q), T("FOOD"), Ratio(s.Hunger, s.HungerMax), ScOnFootDash.Low(Ratio(s.Hunger, s.HungerMax), Green), u);
        LabelBar(d, new Rect(left.X, left.Y + (q + 4) * 3, left.Width, q), T("WATER"), Ratio(s.Thirst, s.ThirstMax), ScOnFootDash.Low(Ratio(s.Thirst, s.ThirstMax), Blue), u);
        // where
        var right = new Rect(left.Right + 12, top + 2, r.Right - pad - left.Right - 12, left.Height);
        string place = s.Location.Count > 0 ? s.Location[^1] : "—";
        string within = s.Location.Count > 1 ? string.Join(" · ", s.Location.Take(s.Location.Count - 1).Reverse().Take(2)) : "";
        Put(d, T("LOCATION"), right.X, right.Y, small, Bold, Grey);
        double big = Fit(place, Math.Clamp(u * 0.09, 10, 24), Black, right.Width);
        Put(d, place, right.X, right.Y + small * 1.4, big, Black, White, 0, right.Width);
        double ly = right.Y + small * 1.4 + big * 1.4;
        if (within.Length > 0) { Put(d, within, right.X, ly, small, Semi, Grey, 0, right.Width); ly += small * 1.6; }
        string law = s.Jurisdiction.Length > 0 ? s.Jurisdiction : "";
        if (s.Armistice) law = (law.Length > 0 ? law + " · " : "") + T("ARMISTICE");
        if (law.Length > 0) Put(d, law, right.X, ly, small, Bold, s.Armistice ? Green : Cyan, 0, right.Width);
        // the contract
        var c = s.Contract;
        double cy = left.Bottom + 6, bottomH = r.Height * 0.22;
        var contract = new Rect(r.X + pad, cy, r.Width - pad * 2, r.Bottom - bottomH - 8 - cy);
        if (contract.Height > 16)
        {
            Panel(d, contract);
            if (c == null) Put(d, T("No tracked contract"), contract.X + 8, contract.Y + 4, small, Semi, Grey);
            else
            {
                string title = c.Title + (c.Total > 0 ? $"  {c.Done}/{c.Total}" : "");
                Put(d, title, contract.X + 8, contract.Y + 3, small * 1.1, Bold, White, 0, contract.Width - 16);
                if (contract.Height > small * 3.2) Put(d, c.Objective, contract.X + 8, contract.Y + 3 + small * 1.6, small, Semi, Cyan, 0, contract.Width - 16);
            }
        }
        Chips(d, new Rect(r.X + pad, r.Bottom - bottomH - 2, r.Width - pad * 2, bottomH - 6), u,
            (T("TEMP"), Temp(s.BodyTemp), s.BodyTemp > 38.5 || s.BodyTemp < 35 ? Red : s.BodyTemp > 37.8 || s.BodyTemp < 36 ? Yellow : White),
            (T("HEART"), float.IsNaN(s.HeartRate) ? "—" : s.HeartRate.ToString("0", CultureInfo.CurrentCulture), s.HeartRate > 160 ? Red : s.HeartRate > 120 ? Yellow : White),
            (T("CRIMESTAT"), s.CrimeStat.ToString(CultureInfo.CurrentCulture), s.CrimeStat > 0 ? Red : Green),
            (T("aUEC"), Money(s.Uec), White));
    }

    /// <summary>A gauge as 0–1. (4.35.1k) Without a maximum, a value above 1.5 is taken as percent: water at 3 (%) read
    /// as 3 (a full ring) while the user nearly died of thirst.</summary>
    public static float Ratio(float v, float max) => float.IsNaN(v) ? float.NaN : max > 0 ? v / max : v > 1.5f ? v / 100 : v;

    public static string Money(long v) => v >= 10_000_000 ? F("{0:0.0}M", v / 1e6) : v >= 100_000 ? F("{0:0}K", v / 1e3) : v.ToString("N0", CultureInfo.CurrentCulture);
}

/// <summary>(4.33.0i) On foot: four rings for health, oxygen, food and water across the top (where you are at the
/// title's right), then body temperature, heart rate, the air outside and whether it's breathable, then gravity,
/// pressure, radiation and what you're doing (on foot, EVA, seated; drugs when there are any).</summary>
internal sealed class ScOnFootDash : ScWidget
{
    protected override bool NeedsShip => false;
    protected override int LiveFps => 4;

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("On foot"), out double top) is not { } s) return;
        double u = Unit(r), pad = 8, small = Math.Clamp(u * 0.05, 8, 14);
        double tw = TitleWidth(r, T("On foot"));
        string place = s.Location.Count > 0 ? s.Location[^1] + (s.Armistice ? " · " + T("ARMISTICE") : "") : "";
        if (place.Length > 0) Put(d, place, r.Right - pad - 2, r.Y + small * 0.7, small, Bold, s.Armistice ? Green : Grey, 2, r.Width - tw - pad * 2);
        bool flash = FlashOn(data);
        // the rings
        double chipH = r.Height * 0.2, ringsH = r.Bottom - top - chipH * 2 - 16;
        var rings = new (string Label, float V, Color C)[]
        {
            (T("HEALTH"), ScPilotDash.Ratio(s.Health, s.HealthMax), Level(ScPilotDash.Ratio(s.Health, s.HealthMax))),
            (T("OXYGEN"), ScPilotDash.Ratio(s.Oxygen, s.OxygenMax), Low(ScPilotDash.Ratio(s.Oxygen, s.OxygenMax), Cyan)),
            (T("FOOD"), ScPilotDash.Ratio(s.Hunger, s.HungerMax), Low(ScPilotDash.Ratio(s.Hunger, s.HungerMax), Green)),
            (T("WATER"), ScPilotDash.Ratio(s.Thirst, s.ThirstMax), Low(ScPilotDash.Ratio(s.Thirst, s.ThirstMax), Blue)),
        };
        double cw = (r.Width - pad * 2) / rings.Length;
        double radius = Math.Min(cw * 0.4, (ringsH - small * 1.6) * 0.46), w = Math.Max(3, radius * 0.1);
        for (int i = 0; i < rings.Length; i++)
        {
            double cx = r.X + pad + cw * (i + 0.5), cy = top + 2 + radius + w / 2;
            bool low = rings[i].V < Warn && (i >= 2 || rings[i].V < 0.1);
            if (low && !flash) { Centred(d, rings[i].Label, cx, cy + radius + w / 2 + small * 0.9, small, Bold, rings[i].C); continue; }
            Ring(d, cx, cy, radius, rings[i].V, rings[i].C, w);
            string pct = float.IsNaN(rings[i].V) ? "—" : F("{0:0}", Math.Clamp(rings[i].V, 0, 1) * 100);
            Centred(d, pct, cx, cy, Fit(pct, radius * 0.7, Black, radius * 1.3), Black, Alert(rings[i].C));
            Centred(d, rings[i].Label, cx, cy + radius + w / 2 + small * 0.9, small, Bold, Grey);
        }
        // (4.35.1k) food or water low: the status chip says so, flashing, and the low rings flash (the user nearly died
        // of thirst with the dash showing nothing to warn)
        float food = ScPilotDash.Ratio(s.Hunger, s.HungerMax), water = ScPilotDash.Ratio(s.Thirst, s.ThirstMax);
        bool thirsty = water < Warn, hungry = food < Warn;
        string need = thirsty && hungry ? T("EAT & DRINK") : thirsty ? T("DRINK!") : hungry ? T("EAT!") : "";
        Color needColour = water < 0.1 || food < 0.1 ? Red : Yellow;
        bool air = s.Breathable;
        double y1 = r.Bottom - chipH * 2 - 6;
        Chips(d, new Rect(r.X + pad, y1, r.Width - pad * 2, chipH - 2), u,
            (T("BODY"), Temp(s.BodyTemp), s.BodyTemp > 38.5 || s.BodyTemp < 35 ? Red : s.BodyTemp > 37.8 || s.BodyTemp < 36 ? Yellow : White),
            (T("HEART"), float.IsNaN(s.HeartRate) ? "—" : s.HeartRate.ToString("0", CultureInfo.CurrentCulture), s.HeartRate > 160 ? Red : s.HeartRate > 120 ? Yellow : White),
            (T("OUTSIDE"), float.IsNaN(s.OutsideTemp) ? "—" : Temp(s.OutsideTemp), s.OutsideTemp > 45 || s.OutsideTemp < -20 ? Red : s.OutsideTemp > 35 || s.OutsideTemp < 0 ? Yellow : White),
            (T("AIR"), air ? "✓" : T("HELMET"), air ? Green : Red));  // (4.34.0u) breathable: a big green check
        string doing = s.Intoxication switch
        {
            1 => T("TIPSY"), 2 => T("DRUGGED"), 3 => T("OVERDOSE"),
            _ => s.Locomotion switch { 1 => T("WALK"), 2 => T("EVA"), 3 => T("SEATED"), _ => "—" },
        };
        Chips(d, new Rect(r.X + pad, r.Bottom - chipH - 4, r.Width - pad * 2, chipH - 2), u,
            (T("GRAVITY"), float.IsNaN(s.Gravity) ? "—" : F("{0:0.00} G", s.Gravity), White),
            (T("PRESSURE"), float.IsNaN(s.Pressure) ? "—" : F("{0:0.00} atm", s.Pressure), s.Pressure < 0.3 ? Red : s.Pressure < 0.7 ? Yellow : White),
            (T("RADIATION"), float.IsNaN(s.Radiation) ? "—" : F("{0:0.##}", s.Radiation), s.Radiation > 0.001 ? Yellow : Green),
            need.Length > 0 ? (T("STATUS"), flash ? need : "", needColour)
                : (T("STATUS"), doing, s.Intoxication >= 3 ? Red : s.Intoxication > 0 ? Yellow : s.Locomotion == 2 ? Cyan : White));
    }

    /// <summary>(4.35.1k) Under this, food and water warn (the status chip, the ring flashing).</summary>
    private const float Warn = 0.25f;

    /// <summary>A colour that turns yellow under a quarter and red under a tenth.</summary>
    public static Color Low(float v, Color c) => float.IsNaN(v) ? Grey : v < 0.1 ? Red : v < 0.25 ? Yellow : c;

    /// <summary>A ring filled clockwise from the bottom left (270° of it) to <paramref name="v"/>.</summary>
    public static void Ring(DrawingContext d, double cx, double cy, double radius, float v, Color c, double w)
    {
        Arc(d, cx, cy, radius, 225, 495, P(Track, w));
        if (float.IsNaN(v) || v <= 0.005) return;
        Arc(d, cx, cy, radius, 225, 225 + 270 * Math.Clamp(v, 0, 1), P(c, w));
    }
}

// ================================================================ single readings (1 × 1)

/// <summary>A figure large in the middle, a line under it, and a bar along the bottom (NaN: none).</summary>
internal sealed record ScFigure(string Text, Color Colour, string Under = "", double Bar = double.NaN, Color? BarColour = null);

/// <summary>One reading as a figure (speed, gear, hull…), drawn only when it changes.</summary>
internal sealed class ScValueWidget(string title, Func<ScReading, ScFigure> read, bool needsShip = true, bool flashes = false) : ScWidget
{
    protected override bool NeedsShip => needsShip;

    public override object? Key(LiveData data) => Why(data) is { } why ? why : (read(data.Sc!), flashes && FlashOn(data));

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, title, out double top) is not { } s) return;
        var f = read(s);
        double u = Unit(r);
        bool bar = !double.IsNaN(f.Bar);
        double barH = bar ? Math.Clamp(u * 0.09, 6, 16) : 0, under = f.Under.Length > 0 ? Math.Clamp(u * 0.075, 9, 15) : 0;
        double bottom = r.Bottom - u * 0.08 - (bar ? barH + u * 0.04 : 0) - (under > 0 ? under * 1.5 : 0);
        double size = Fit(f.Text, Math.Clamp(u * 0.3, 14, 80), Black, r.Width - u * 0.16);
        Centred(d, f.Text, r.X + r.Width / 2, top + (bottom - top) / 2, size, Black, f.Colour);
        if (under > 0) Put(d, f.Under, r.X + r.Width / 2, bottom + under * 0.2, under, Semi, Grey, 1, r.Width - 12);
        if (bar) Bar(d, new Rect(r.X + u * 0.08, r.Bottom - u * 0.08 - barH, r.Width - u * 0.16, barH), f.Bar, f.BarColour ?? Cyan);
    }
}

/// <summary>The ten warning lights (5 × 2).</summary>
internal sealed class ScWarningsWidget : ScWidget
{
    public override object? Key(LiveData data) => Why(data) is { } why ? why : (string.Join(',', data.Sc!.Warnings), FlashOn(data));

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Warnings"), out double top) is not { } s) return;
        bool wide = r.Width >= r.Height;
        WarningGrid(d, new Rect(r.X + 6, top + 2, r.Width - 12, r.Bottom - top - 8), s, FlashOn(data), wide ? 5 : 2);
    }
}

/// <summary>What's powered (3 × 3).</summary>
internal sealed class ScPowerWidget : ScWidget
{
    public override object? Key(LiveData data) => Why(data) is { } why ? why : string.Join(',', data.Sc!.Power);

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Ship power"), out double top) is not { } s) return;
        PowerGrid(d, new Rect(r.X + 6, top + 2, r.Width - 12, r.Bottom - top - 8), s);
    }
}

/// <summary>The shields round the ship, and the overall level.</summary>
internal sealed class ScShieldWidget : ScWidget
{
    public override object? Key(LiveData data) => Why(data) is { } why ? why
        : $"{data.Sc!.Shields:0.00}|{data.Sc.Hull:0.00}|" + string.Join(',', data.Sc.Faces.Select(f => f.ToString("0.00", CultureInfo.InvariantCulture)));

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        if (Begin(d, r, data, T("Shields"), out double top) is not { } s) return;
        double u = Unit(r), label = Math.Clamp(u * 0.11, 9, 22);
        double h = r.Bottom - top - label * 1.6 - 6;
        ShipShields(d, r.X + r.Width / 2, top + h / 2, Math.Min(h, r.Width) * 0.42, s, s.Hull);
        Centred(d, Pct(s.Shields), r.X + r.Width / 2, r.Bottom - label * 0.9, label, Black, Level(s.Shields));
    }
}

/// <summary>The Star Citizen widgets' readings for <see cref="WidgetCatalog"/>.</summary>
internal static class ScWidgets
{
    public static LiveWidget Speed() => new ScValueWidget(T("Speed"), s => new(float.IsNaN(s.Speed) ? "—" : s.Speed.ToString("0", CultureInfo.CurrentCulture),
        s.Boosting ? Orange : White, T("m/s"), s.BoostReserve, s.BoostCritical ? Red : Yellow));

    public static LiveWidget Altitude() => new ScValueWidget(T("Altitude"), s =>
    {
        bool sea = !float.IsNaN(s.Altitude);
        float a = sea ? s.Altitude : s.RadarAltitude;
        string climb = float.IsNaN(s.ClimbRate) ? "" : (s.ClimbRate > 0.5 ? "▲ " : s.ClimbRate < -0.5 ? "▼ " : "") + Math.Abs(s.ClimbRate).ToString("0", CultureInfo.CurrentCulture) + " m/s";
        return new(float.IsNaN(a) || (!sea && a <= 0) ? "—" : ScWidget.Dist(a), White, (sea ? T("sea level") : T("ground")) + (climb.Length > 0 ? "  " + climb : ""));
    });

    public static LiveWidget Heading() => new ScValueWidget(T("Heading"), s => new(float.IsNaN(s.Heading) ? "—" : (((int)Math.Round(s.Heading) % 360 + 360) % 360).ToString("000", CultureInfo.InvariantCulture) + "°", White));

    public static LiveWidget Gear() => new ScValueWidget(T("Landing gear"), s => new(s.Gear == 0 ? T("NONE") : ScWidget.GearText(s.Gear), ScWidget.GearColour(s.Gear), s.Landed ? T("Landed") : ""));

    public static LiveWidget Mode() => new ScValueWidget(T("Master mode"), s => new(ScWidget.ModeText(s), ScWidget.ModeColour(s), s.MasterMode != 0 && !s.Spooled ? T("Spooling") : ""));

    public static LiveWidget Coupled() => new ScValueWidget(T("Flight mode"), s => new(s.Coupled.Active ? T("COUPLED") : T("DECOUPLED"), s.Coupled.Active ? White : Orange,
        string.Join(" · ", new[] { s.Cruise.Active ? T("Cruise") : "", s.GSafe.Active ? T("G-safe") : "", s.Esp.Active ? T("ESP") : "", s.SpeedLimiter.Active ? T("Limiter") : "" }.Where(x => x.Length > 0))));

    public static LiveWidget Hull() => new ScValueWidget(T("Hull"), s => new(ScWidget.Pct(s.Hull), ScWidget.Level(s.Hull), "", float.IsNaN(s.Hull) ? double.NaN : s.Hull, ScWidget.Level(s.Hull)));

    public static LiveWidget Fuel() => new ScValueWidget(T("Hydrogen"), s => new(ScWidget.Pct(s.Fuel), ScWidget.Alert(ScWidget.Tank(s.Fuel, White)), T("fuel"), float.IsNaN(s.Fuel) ? double.NaN : s.Fuel, ScWidget.Tank(s.Fuel, Cyan)));

    public static LiveWidget QuantumFuel() => new ScValueWidget(T("Quantum fuel"), s => new(ScWidget.Pct(s.QuantumFuel), ScWidget.Alert(ScWidget.Tank(s.QuantumFuel, White)), "",
        float.IsNaN(s.QuantumFuel) ? double.NaN : s.QuantumFuel, ScWidget.Tank(s.QuantumFuel, Purple)));

    public static LiveWidget Quantum() => new ScValueWidget(T("Quantum"), s => new(ScWidget.QuantumText(s.Quantum), ScWidget.QuantumColour(s.Quantum),
        s.Quantum == 4 ? ScWidget.Dist(s.QuantumDistance) + "  " + ScWidget.Clock(s.QuantumEta) : s.QuantumTo,
        s.Quantum == 3 ? s.QuantumSpool : s.Quantum == 2 ? s.QuantumCalibration : double.NaN, s.Quantum == 3 ? Yellow : Green));

    public static LiveWidget Doors() => new ScValueWidget(T("Doors"), s => new(s.DoorOpen == 0 ? "—" : s.DoorOpen == 1 ? T("OPEN") : T("SHUT"),
        s.DoorOpen == 1 ? Yellow : White, s.DoorLock == 2 ? T("Locked") : s.DoorLock == 1 ? T("Unlocked") : ""));

    public static LiveWidget Lights() => new ScValueWidget(T("Lights"), s => new(s.Lights ? T("ON") : T("OFF"), s.Lights ? Yellow : Grey));

    public static LiveWidget Countermeasures() => new ScValueWidget(T("Countermeasures"), s => new(
        (s.Decoys < 0 ? "—" : s.Decoys.ToString(CultureInfo.CurrentCulture)) + " / " + (s.Noise < 0 ? "—" : s.Noise.ToString(CultureInfo.CurrentCulture)),
        s.Decoys == 0 || s.Noise == 0 ? Red : White, T("decoys / noise")));

    public static LiveWidget GForce() => new ScValueWidget(T("G-force"), s => new(float.IsNaN(s.G) ? "—" : F("{0:0.0} G", s.G), !float.IsNaN(s.G) && Math.Abs(s.G) > 6 ? Red : White,
        float.IsNaN(s.GMax) || s.GMax <= 0 ? "" : F("max {0:0.0}", s.GMax), float.IsNaN(s.G) || s.GMax <= 0 ? double.NaN : Math.Abs(s.G) / s.GMax, Math.Abs(s.G) > 6 ? Red : Cyan));

    public static LiveWidget Health() => new ScValueWidget(T("Health"), s =>
    {
        float v = ScPilotDash.Ratio(s.Health, s.HealthMax);
        return new(ScWidget.Pct(v), ScWidget.Level(v), "", float.IsNaN(v) ? double.NaN : v, ScWidget.Level(v));
    }, needsShip: false);

    public static LiveWidget Oxygen() => new ScValueWidget(T("Oxygen"), s =>
    {
        float v = ScPilotDash.Ratio(s.Oxygen, s.OxygenMax);
        var colour = ScOnFootDash.Low(v, Cyan);
        return new(ScWidget.Pct(v), ScWidget.Alert(colour), s.Breathable ? T("Breathable air") : "", float.IsNaN(v) ? double.NaN : v, colour);
    }, needsShip: false);

    // (4.33.0i) on foot
    public static LiveWidget Food() => Vital(T("Food"), s => ScPilotDash.Ratio(s.Hunger, s.HungerMax), Green, T("EAT!"));
    public static LiveWidget Water() => Vital(T("Water"), s => ScPilotDash.Ratio(s.Thirst, s.ThirstMax), Blue, T("DRINK!"));

    // (4.35.1k) under a quarter, the word to act on under the figure
    private static LiveWidget Vital(string title, Func<ScReading, float> of, Color c, string act) => new ScValueWidget(title, s =>
    {
        float v = of(s);
        var colour = ScOnFootDash.Low(v, c);
        return new(ScWidget.Pct(v), ScWidget.Alert(colour), v < 0.25f ? act : "", float.IsNaN(v) ? double.NaN : v, colour);
    }, needsShip: false);

    public static LiveWidget BodyTemp() => new ScValueWidget(T("Body temperature"), s => new(Temp(s.BodyTemp),
        s.BodyTemp > 38.5 || s.BodyTemp < 35 ? Red : s.BodyTemp > 37.8 || s.BodyTemp < 36 ? Yellow : White,
        float.IsNaN(s.HeartRate) ? "" : F("♥ {0:0} bpm", s.HeartRate)), needsShip: false);

    public static LiveWidget Air() => new ScValueWidget(T("Air"), s => new(s.Breathable ? T("BREATHABLE") : T("HELMET ON"), s.Breathable ? Green : Red,
        (float.IsNaN(s.OutsideTemp) ? "" : Temp(s.OutsideTemp)) + (float.IsNaN(s.Pressure) ? "" : F("  {0:0.00} atm", s.Pressure))), needsShip: false);

    public static LiveWidget Radiation() => new ScValueWidget(T("Radiation"), s => new(float.IsNaN(s.Radiation) ? "—" : F("{0:0.##}", s.Radiation),
        s.Radiation > 0.001 ? Yellow : Green, float.IsNaN(s.Gravity) ? "" : F("gravity {0:0.00} G", s.Gravity)), needsShip: false);

    public static LiveWidget CrimeStat() => new ScValueWidget(T("CrimeStat"), s => new(s.CrimeStat.ToString(CultureInfo.CurrentCulture), s.CrimeStat > 0 ? Red : Green,
        s.Armistice ? T("Armistice zone") : s.Jurisdiction), needsShip: false);

    public static LiveWidget Location() => new ScValueWidget(T("Location"), s => new(s.Location.Count > 0 ? s.Location[^1] : "—", White,
        s.Location.Count > 1 ? s.Location[^2] : s.Jurisdiction), needsShip: false);

    public static LiveWidget Money() => new ScValueWidget(T("aUEC"), s => new(ScPilotDash.Money(s.Uec), White), needsShip: false);

    public static LiveWidget Contract() => new ScValueWidget(T("Contract"), s => s.Contract is { } c
        ? new(c.Total > 0 ? $"{c.Done}/{c.Total}" : "•", Cyan, c.Title)
        : new(T("NONE"), Grey), needsShip: false);
}
