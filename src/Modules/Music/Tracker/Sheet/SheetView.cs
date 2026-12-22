using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>
/// A score drawn as sheet music on white: systems of bars as wide as there's room for, clef, key and time, notes with
/// stems, flags and beams, dots, ties, accidentals, rests and ledger lines (Segoe UI Symbol's clefs, rests and
/// accidentals). Over it (its own layer, redrawn alone) the bars picked and where the song is. A click picks a bar and
/// plays from it, a drag (or Shift+click) picks several.
/// </summary>
public sealed class SheetView : FrameworkElement
{
    private const double Sp = 8;               // a staff space
    private const double Edge = 12;
    private const double StaffGap = 11 * Sp;   // top line to top line, two staves
    private const double Above = 7 * Sp, Below = 6 * Sp;

    private static readonly Brush Paper = Frozen(new SolidColorBrush(Color.FromRgb(0xFD, 0xFC, 0xF8)));
    private static readonly Brush Ink = Frozen(new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1C)));
    private static readonly Brush Faint = Frozen(new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x80)));
    private static readonly Pen Line = Frozen(new Pen(Ink, 1));
    private static readonly Pen StemPen = Frozen(new Pen(Ink, 1.2));
    private static readonly Pen Ledger = Frozen(new Pen(Ink, 1.3));
    private static readonly Pen HollowPen = Frozen(new Pen(Ink, 1.6));
    private static readonly Pen FlagPen = Frozen(new Pen(Ink, 1.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    private static readonly Pen TiePen = Frozen(new Pen(Ink, 1.1));
    private static readonly Brush PickedFill = Frozen(new SolidColorBrush(Color.FromArgb(0x40, 0x3A, 0x86, 0xFF)));
    private static readonly Brush Playing = Frozen(new SolidColorBrush(Color.FromArgb(0x24, 0xF0, 0xA0, 0x20)));
    private static readonly Pen CursorPen = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0xE0, 0x60, 0x10)), 2));

    private readonly VisualCollection layers;
    private readonly DrawingVisual notation = new(), overlay = new();
    private Score? score;
    private readonly List<SystemBox> systems = new();
    private double laidOutWidth = -1;
    private int selA = -1, selB = -1, playing = -1, dragFrom = -1;
    private double cursorTick;

    /// <summary>Bars picked (first, last; −1 for none).</summary>
    public event Action<int, int>? Picked;
    /// <summary>A bar clicked: play from its start.</summary>
    public event Action<double>? Seek;

    public SheetView()
    {
        layers = new VisualCollection(this) { notation, overlay };
        Focusable = false;
        Cursor = Cursors.Hand;
    }

    public (int From, int To) Selection => (Math.Min(selA, selB), Math.Max(selA, selB));

    public void SetScore(Score? s)
    {
        score = s;
        if (s == null || selA >= s.Measures.Count || selB >= s.Measures.Count) selA = selB = -1;
        laidOutWidth = -1;
        InvalidateMeasure();
        InvalidateVisual();
        if (ActualWidth > 0) { Layout(ActualWidth); Draw(); }
    }

    public void Select(int from, int to)
    {
        selA = from; selB = to;
        DrawOverlay();
    }

    /// <summary>Where the song is: its bar lit and a line through it.</summary>
    public void SetTime(double seconds)
    {
        if (score == null) return;
        var (m, tick) = score.Locate(seconds);
        if (m >= score.Measures.Count) m = -1;
        if (m == playing && Math.Abs(tick - cursorTick) < 0.05) return;
        playing = m;
        cursorTick = tick;
        DrawOverlay();
    }

    /// <summary>The top (px) of the system a bar is in, for scrolling to it.</summary>
    public double? TopOf(int measure)
    {
        foreach (var s in systems) if (s.Bars.Any(b => b.Index == measure)) return s.Top;
        return null;
    }

    protected override int VisualChildrenCount => layers.Count;
    protected override Visual GetVisualChild(int index) => layers[index];

    protected override Size MeasureOverride(Size available)
    {
        double w = double.IsInfinity(available.Width) ? 900 : available.Width;
        if (Math.Abs(w - laidOutWidth) > 0.5) Layout(w);
        return new Size(w, systems.Count > 0 ? systems[^1].Top + systems[^1].Height + Edge : 40);
    }

    protected override Size ArrangeOverride(Size final)
    {
        if (Math.Abs(final.Width - laidOutWidth) > 0.5) { Layout(final.Width); InvalidateMeasure(); }
        Draw();
        return final;
    }

    protected override void OnRender(DrawingContext dc) => dc.DrawRectangle(Paper, null, new Rect(RenderSize));

    // ---------------------------------------------------------------- layout

    private sealed class BarBox
    {
        public int Index;
        public double X, Width, Pad;
        public List<(int Tick, double X)> Ticks = new();
        public double XOf(double tick)
        {
            if (Ticks.Count == 0) return X + Pad;
            if (tick <= Ticks[0].Tick) return Ticks[0].X;
            for (int i = 0; i + 1 < Ticks.Count; i++)
                if (tick < Ticks[i + 1].Tick) return Ticks[i].X + (Ticks[i + 1].X - Ticks[i].X) * (tick - Ticks[i].Tick) / (Ticks[i + 1].Tick - Ticks[i].Tick);
            return Ticks[^1].X;
        }
    }

    private sealed class SystemBox
    {
        public double Top, Height, HeaderWidth;
        public bool First;
        public List<BarBox> Bars = new();
        public double StaffTop(int staff) => Top + Above + staff * StaffGap;
    }

    private static double SegmentWidth(int ticks) => Sp * (1.5 + 1.7 * Math.Log2(1 + ticks / 3.0));

    private void Layout(double width)
    {
        laidOutWidth = width;
        systems.Clear();
        if (score == null || score.Measures.Count == 0) return;
        int staves = score.Clefs.Length;
        double keyWidth = Math.Abs(score.Fifths) * 1.1 * Sp + (score.Fifths != 0 ? Sp : 0);
        double systemHeight = Above + (staves - 1) * StaffGap + 4 * Sp + Below;

        // each bar's own width: its notes' start ticks, spaced by how long until the next
        var natural = new List<(List<(int Tick, double Offset)> Ticks, double Width, double Pad)>();
        foreach (var m in score.Measures)
        {
            var starts = m.Staves.SelectMany(s => s).Where(p => !p.Whole).Select(p => p.Tick).Append(0).Distinct().OrderBy(t => t).ToList();
            bool whole = m.Staves.All(s => s.All(p => p.Whole));
            var ticks = new List<(int, double)>();
            double x = 0;
            for (int i = 0; i < starts.Count; i++)
            {
                int t = starts[i];
                bool accidental = m.Staves.SelectMany(s => s).Any(p => p.Tick == t && p.Heads.Any(h => h.Shown != null));
                if (accidental) x += 1.3 * Sp;
                ticks.Add((t, x));
                int next = i + 1 < starts.Count ? starts[i + 1] : score.BarTicks;
                x += SegmentWidth(next - t);
            }
            if (whole) x = Math.Max(x, 9 * Sp);
            natural.Add((ticks, x, 1.6 * Sp));
        }

        double top = Edge;
        int at = 0;
        bool first = true;
        while (at < score.Measures.Count)
        {
            double header = 4.2 * Sp + keyWidth + (first ? 3 * Sp : 0);
            double room = width - 2 * Edge - header;
            int count = 0;
            double used = 0;
            while (at + count < score.Measures.Count)
            {
                double w = natural[at + count].Width + natural[at + count].Pad + Sp;
                if (count > 0 && used + w > room) break;
                used += w;
                count++;
            }
            bool last = at + count >= score.Measures.Count;
            double stretch = last && used < 0.75 * room ? 1 : Math.Max(0.5, room / Math.Max(1, used));
            var sys = new SystemBox { Top = top, Height = systemHeight, HeaderWidth = header, First = first };
            double x = Edge + header;
            for (int i = 0; i < count; i++)
            {
                var (ticks, w, pad) = natural[at + i];
                var bar = new BarBox { Index = at + i, X = x, Pad = pad, Width = (w + pad + Sp) * stretch };
                foreach (var (t, off) in ticks) bar.Ticks.Add((t, x + pad + off * stretch));
                sys.Bars.Add(bar);
                x += bar.Width;
            }
            systems.Add(sys);
            top += systemHeight;
            at += count;
            first = false;
        }
    }

    // ---------------------------------------------------------------- drawing

    private void Draw()
    {
        using (var dc = notation.RenderOpen())
        {
            if (score != null)
                foreach (var sys in systems) DrawSystem(dc, sys);
        }
        DrawOverlay();
    }

    private void DrawOverlay()
    {
        using var dc = overlay.RenderOpen();
        if (score == null) return;
        var (a, b) = Selection;
        foreach (var sys in systems)
        {
            double y0 = sys.StaffTop(0) - 3 * Sp, y1 = sys.StaffTop(score.Clefs.Length - 1) + 7 * Sp;
            foreach (var bar in sys.Bars)
            {
                var r = new Rect(bar.X, y0, bar.Width, y1 - y0);
                if (a >= 0 && bar.Index >= a && bar.Index <= b) dc.DrawRectangle(PickedFill, null, r);
                if (bar.Index == playing)
                {
                    dc.DrawRectangle(Playing, null, r);
                    double x = bar.XOf(cursorTick);
                    dc.DrawLine(CursorPen, new Point(x, y0), new Point(x, y1));
                }
            }
        }
    }

    private void DrawSystem(DrawingContext dc, SystemBox sys)
    {
        var s = score!;
        int staves = s.Clefs.Length;
        double left = Edge, right = sys.Bars.Count > 0 ? sys.Bars[^1].X + sys.Bars[^1].Width : left;
        for (int st = 0; st < staves; st++)
        {
            double top = sys.StaffTop(st);
            for (int l = 0; l < 5; l++) dc.DrawLine(Line, new Point(left, top + l * Sp), new Point(right, top + l * Sp));
            // clef, key, time
            if (s.Clefs[st] == Clef.Treble) DrawGlyph(dc, "\U0001D11E", left + 0.4 * Sp, top - 1.6 * Sp, 7.4 * Sp);
            else DrawGlyph(dc, "\U0001D122", left + 0.5 * Sp, top - 0.05 * Sp, 3.3 * Sp);
            double kx = left + 4.2 * Sp;
            int[] sharps = { 8, 5, 9, 6, 3, 7, 4 }, flats = { 4, 7, 3, 6, 2, 5, 1 };
            for (int i = 0; i < Math.Abs(s.Fifths); i++)
            {
                int pos = (s.Fifths > 0 ? sharps[i] : flats[i]) - (s.Clefs[st] == Clef.Bass ? 2 : 0);
                double y = top + 4 * Sp - pos * Sp / 2;
                DrawAccidental(dc, s.Fifths > 0 ? 1 : -1, kx + i * 1.1 * Sp, y);
            }
            if (sys.First)
            {
                double tx = left + sys.HeaderWidth - 2.6 * Sp;
                DrawGlyph(dc, s.Meter.ToString(CultureInfo.InvariantCulture), tx, top + 0.1 * Sp, 1.8 * Sp, "Times New Roman", true);
                DrawGlyph(dc, "4", tx, top + 2.1 * Sp, 1.8 * Sp, "Times New Roman", true);
            }
        }
        double first = sys.StaffTop(0), lastBottom = sys.StaffTop(staves - 1) + 4 * Sp;
        dc.DrawLine(Line, new Point(left, first), new Point(left, lastBottom));
        if (sys.Bars.Count > 0)
            DrawText(dc, s.Measures[sys.Bars[0].Index].Number.ToString(CultureInfo.InvariantCulture), left, first - 3.2 * Sp, 10, Faint);
        if (sys.First && sys.Bars.Count > 0)
            DrawText(dc, $"♩ = {Math.Round(s.Bpm)}" + (s.Grid == NoteGrid.Swing ? "   Swing" : ""), left + sys.HeaderWidth, first - 5.5 * Sp, 12, Ink, true);

        foreach (var bar in sys.Bars)
        {
            var m = s.Measures[bar.Index];
            for (int st = 0; st < staves; st++) DrawStaffBar(dc, sys, bar, m.Staves[st], s.Clefs[st], sys.StaffTop(st), st);
            double x = bar.X + bar.Width;
            dc.DrawLine(Line, new Point(x, first), new Point(x, lastBottom));
            if (bar.Index == s.Measures.Count - 1)
            {
                dc.DrawRectangle(Ink, null, new Rect(x - 0.45 * Sp, first, 0.45 * Sp, lastBottom - first));
                dc.DrawLine(Line, new Point(x - 1.1 * Sp, first), new Point(x - 1.1 * Sp, lastBottom));
            }
        }
    }

    private sealed class Drawn
    {
        public Piece Piece = null!;
        public double X;
        public double[] Ys = Array.Empty<double>();
        public int[] Pos = Array.Empty<int>();
        public bool Up;
        public double StemX, TipY;
    }

    private void DrawStaffBar(DrawingContext dc, SystemBox sys, BarBox bar, List<Piece> pieces, Clef clef, double top, int staff)
    {
        int bottomStep = clef == Clef.Treble ? 30 : 18;
        double bottom = top + 4 * Sp, middle = top + 2 * Sp;
        double Y(int pos) => bottom - pos * Sp / 2;
        var drawn = new List<Drawn>();
        foreach (var p in pieces)
        {
            double x = p.Whole ? bar.X + bar.Width / 2 : bar.XOf(p.Tick);
            var (value, dot) = p.Shape;
            if (p.IsRest)
            {
                DrawRest(dc, p, value, dot, x, Y);
                continue;
            }
            var pos = p.Heads.Select(h => h.Step - bottomStep).ToArray();
            var d = new Drawn { Piece = p, X = x, Pos = pos, Ys = pos.Select(Y).ToArray(), Up = pos.Average() < 4 };
            drawn.Add(d);
        }

        // beams: eighths and shorter, together within a beat
        var groups = new List<List<Drawn>>();
        List<Drawn>? cur = null;
        foreach (var p in pieces)
        {
            var d = drawn.FirstOrDefault(x => x.Piece == p);
            bool beamable = d != null && p.Shape.Value >= 8;
            if (beamable && cur != null && cur[^1].Piece.Tick / Score.TicksPerBeat == p.Tick / Score.TicksPerBeat) cur.Add(d!);
            else
            {
                if (cur is { Count: > 1 }) groups.Add(cur);
                cur = beamable ? new List<Drawn> { d! } : null;
            }
        }
        if (cur is { Count: > 1 }) groups.Add(cur);
        var beamed = new HashSet<Drawn>(groups.SelectMany(g => g));
        foreach (var g in groups)
        {
            bool up = g.SelectMany(d => d.Pos).Average() < 4;
            foreach (var d in g) d.Up = up;
        }

        // stems
        foreach (var d in drawn)
        {
            double hi = d.Ys.Min(), lo = d.Ys.Max();
            d.StemX = d.Up ? d.X + 0.62 * Sp : d.X - 0.62 * Sp;
            d.TipY = d.Up ? Math.Min(hi - 3.5 * Sp, middle) : Math.Max(lo + 3.5 * Sp, middle);
        }
        foreach (var g in groups)
        {
            bool up = g[0].Up;
            double beamY = up ? g.Min(d => d.TipY) : g.Max(d => d.TipY);
            foreach (var d in g) d.TipY = beamY;
        }

        foreach (var d in drawn)
        {
            var p = d.Piece;
            var (value, dot) = p.Shape;
            // ledger lines
            foreach (int pos in d.Pos)
            {
                for (int l = -2; l >= pos; l -= 2) dc.DrawLine(Ledger, new Point(d.X - 1.05 * Sp, Y(l)), new Point(d.X + 1.05 * Sp, Y(l)));
                for (int l = 10; l <= pos; l += 2) dc.DrawLine(Ledger, new Point(d.X - 1.05 * Sp, Y(l)), new Point(d.X + 1.05 * Sp, Y(l)));
            }
            // heads (a second's upper note beside the stem when it's up, the lower when it's down)
            var order = Enumerable.Range(0, d.Pos.Length).OrderBy(i => d.Up ? d.Pos[i] : -d.Pos[i]).ToArray();
            int? prev = null;
            bool prevShifted = false;
            int accidentals = 0;
            foreach (int i in order.Reverse().ToArray())
            {
                var h = p.Heads[i];
                if (h.Shown is { } a) DrawAccidental(dc, a, d.X - (2.0 + 1.1 * (accidentals++ % 2)) * Sp, d.Ys[i]);
            }
            foreach (int i in order)
            {
                bool shift = prev != null && Math.Abs(d.Pos[i] - prev.Value) == 1 && !prevShifted;
                double hx = d.X + (shift ? (d.Up ? 1.25 * Sp : -1.25 * Sp) : 0);
                DrawHead(dc, hx, d.Ys[i], value);
                if (dot) dc.DrawEllipse(Ink, null, new Point(d.X + 1.35 * Sp + (shift && d.Up ? 1.25 * Sp : 0), d.Ys[i] - (d.Pos[i] % 2 == 0 ? Sp / 2 : 0)), 0.2 * Sp, 0.2 * Sp);
                prev = d.Pos[i];
                prevShifted = shift;
            }
            if (value >= 2)
            {
                double from = d.Up ? d.Ys.Max() : d.Ys.Min();
                dc.DrawLine(StemPen, new Point(d.StemX, from), new Point(d.StemX, d.TipY));
            }
            if (value >= 8 && !beamed.Contains(d))
                for (int f = 0; f < (value == 8 ? 1 : 2); f++) DrawFlag(dc, d.StemX, d.TipY + (d.Up ? f : -f) * 1.1 * Sp, d.Up);
            // ties to the next piece (drawn from here, to the bar's end if it's the last)
            if (p.TieOut)
            {
                int idx = pieces.IndexOf(p);
                double x2 = idx + 1 < pieces.Count ? bar.XOf(pieces[idx + 1].Tick) : bar.X + bar.Width + 1.2 * Sp;
                bool lastInSystem = idx + 1 >= pieces.Count && bar == sys.Bars[^1];
                if (lastInSystem) x2 = bar.X + bar.Width - 0.2 * Sp;
                for (int i = 0; i < d.Ys.Length; i++) DrawTie(dc, d.X + 0.8 * Sp, x2 - 0.8 * Sp, d.Ys[i], !d.Up);
            }
            if (p.TieIn && bar == sys.Bars[0] && pieces.IndexOf(p) == 0)
                for (int i = 0; i < d.Ys.Length; i++) DrawTie(dc, bar.X - 0.5 * Sp, d.X - 0.8 * Sp, d.Ys[i], !d.Up);
        }

        // beams, a second one for sixteenths (or a stub)
        foreach (var g in groups)
        {
            bool up = g[0].Up;
            double y = g[0].TipY, t = 0.5 * Sp, dir = up ? 1 : -1;
            Beam(dc, g[0].StemX, g[^1].StemX, y, t, dir);
            for (int i = 0; i < g.Count; i++)
            {
                if (g[i].Piece.Shape.Value < 16) continue;
                double y2 = y + dir * 0.8 * Sp;
                if (i + 1 < g.Count && g[i + 1].Piece.Shape.Value >= 16) Beam(dc, g[i].StemX, g[i + 1].StemX, y2, t, dir);
                else if (i > 0 && g[i - 1].Piece.Shape.Value >= 16) { }
                else if (i + 1 < g.Count) Beam(dc, g[i].StemX, g[i].StemX + 1.2 * Sp, y2, t, dir);
                else Beam(dc, g[i].StemX - 1.2 * Sp, g[i].StemX, y2, t, dir);
            }
        }

        // a 3 over each beat with a triplet
        foreach (var beat in pieces.Where(p => p.Triplet && !p.Whole).GroupBy(p => p.Tick / Score.TicksPerBeat))
        {
            double x0 = bar.XOf(beat.Key * Score.TicksPerBeat), x1 = bar.XOf(beat.Max(p => p.Tick));
            double y = Math.Min(top - 1.5 * Sp, drawn.Where(d => beat.Contains(d.Piece)).Select(d => Math.Min(d.Ys.Min(), d.TipY) - 1.2 * Sp).DefaultIfEmpty(top).Min());
            DrawText(dc, "3", (x0 + x1) / 2 - 0.3 * Sp, y - 1.4 * Sp, 11, Ink, false, true);
        }
    }

    private static void Beam(DrawingContext dc, double x0, double x1, double y, double t, double dir)
    {
        var r = dir > 0 ? new Rect(x0 - 0.6, y, x1 - x0 + 1.2, t) : new Rect(x0 - 0.6, y - t, x1 - x0 + 1.2, t);
        dc.DrawRectangle(Ink, null, r);
    }

    private static void DrawHead(DrawingContext dc, double x, double y, int value)
    {
        var g = new EllipseGeometry(new Point(x, y), 0.66 * Sp, 0.46 * Sp, new RotateTransform(-20, x, y));
        if (value >= 4) dc.DrawGeometry(Ink, null, g);
        else if (value == 2) dc.DrawGeometry(null, HollowPen, g);
        else dc.DrawGeometry(null, HollowPen, new EllipseGeometry(new Point(x, y), 0.75 * Sp, 0.48 * Sp));
    }

    private static void DrawFlag(DrawingContext dc, double x, double y, bool up)
    {
        double d = up ? 1 : -1;
        var g = new PathGeometry(new[]
        {
            new PathFigure(new Point(x, y), new PathSegment[]
            {
                new BezierSegment(new Point(x + 0.3 * Sp, y + d * 1.1 * Sp), new Point(x + 1.3 * Sp, y + d * 1.4 * Sp), new Point(x + 0.9 * Sp, y + d * 2.8 * Sp), true),
            }, false),
        });
        dc.DrawGeometry(null, FlagPen, g);
    }

    private static void DrawTie(DrawingContext dc, double x0, double x1, double y, bool above)
    {
        if (x1 <= x0) return;
        double d = above ? -1 : 1, yy = y + d * 0.7 * Sp;
        var g = new PathGeometry(new[]
        {
            new PathFigure(new Point(x0, yy), new PathSegment[]
            {
                new BezierSegment(new Point(x0 + (x1 - x0) * 0.25, yy + d * 0.9 * Sp), new Point(x0 + (x1 - x0) * 0.75, yy + d * 0.9 * Sp), new Point(x1, yy), true),
            }, false),
        });
        dc.DrawGeometry(null, TiePen, g);
    }

    private static void DrawRest(DrawingContext dc, Piece p, int value, bool dot, double x, Func<int, double> y)
    {
        if (p.Whole || value == 1) { dc.DrawRectangle(Ink, null, new Rect(x - 0.6 * Sp, y(6), 1.2 * Sp, 0.5 * Sp)); return; }
        if (value == 2) dc.DrawRectangle(Ink, null, new Rect(x - 0.6 * Sp, y(4) - 0.5 * Sp, 1.2 * Sp, 0.5 * Sp));
        else if (value == 4) DrawGlyph(dc, "\U0001D13D", x - 0.5 * Sp, y(4) - 1.5 * Sp, 3 * Sp);
        else HookRest(dc, x, y, value == 8 ? 1 : 2);
        if (dot) dc.DrawEllipse(Ink, null, new Point(x + 1.2 * Sp, y(5)), 0.2 * Sp, 0.2 * Sp);
    }

    /// <summary>An eighth (one hook) or sixteenth (two) rest: a slanted stroke with a dot and hook for each.</summary>
    private static void HookRest(DrawingContext dc, double x, Func<int, double> y, int hooks)
    {
        double topY = y(5) - 0.1 * Sp, slope = 0.28;
        double bottomY = hooks == 1 ? y(2) : y(0);
        double x0 = x + 0.55 * Sp;
        dc.DrawLine(FlagPen, new Point(x0, topY), new Point(x0 - (bottomY - topY) * slope, bottomY));
        for (int h = 0; h < hooks; h++)
        {
            double hy = topY + h * Sp, hx = x0 - h * Sp * slope;
            dc.DrawEllipse(Ink, null, new Point(hx - 0.85 * Sp, hy + 0.05 * Sp), 0.32 * Sp, 0.32 * Sp);
            var g = new PathGeometry(new[] { new PathFigure(new Point(hx - 0.85 * Sp, hy + 0.3 * Sp), new PathSegment[] { new QuadraticBezierSegment(new Point(hx - 0.3 * Sp, hy + 0.55 * Sp), new Point(hx, hy), true) }, false) });
            dc.DrawGeometry(null, FlagPen, g);
        }
    }

    private static void DrawAccidental(DrawingContext dc, int alter, double x, double y)
    {
        switch (alter)
        {
            case 1: DrawGlyph(dc, "\u266F", x - 0.4 * Sp, y - 1.35 * Sp, 2.7 * Sp); break;
            case -1: DrawGlyph(dc, "\u266D", x - 0.3 * Sp, y - 1.85 * Sp, 2.4 * Sp); break;
            default: DrawGlyph(dc, "\u266E", x - 0.3 * Sp, y - 1.35 * Sp, 2.7 * Sp); break;
        }
    }

    // ---------------------------------------------------------------- glyphs

    private static readonly Dictionary<(string, string, bool), (Geometry G, Rect B)> glyphs = new();

    /// <summary>A character's outline, scaled to a height, its ink's top left at (x, y).</summary>
    private static void DrawGlyph(DrawingContext dc, string text, double x, double y, double height, string font = "Segoe UI Symbol", bool bold = false)
    {
        if (!glyphs.TryGetValue((text, font, bold), out var g))
        {
            var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily(font), FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal), 100, Brushes.Black, 1.0);
            var geo = ft.BuildGeometry(new Point(0, 0));
            geo.Freeze();
            g = (geo, geo.Bounds);
            glyphs[(text, font, bold)] = g;
        }
        if (g.B.IsEmpty || g.B.Height <= 0) return;
        double k = height / g.B.Height;
        dc.PushTransform(new MatrixTransform(k, 0, 0, k, x - g.B.X * k, y - g.B.Y * k));
        dc.DrawGeometry(Ink, null, g.G);
        dc.Pop();
    }

    private static void DrawText(DrawingContext dc, string text, double x, double y, double size, Brush brush, bool bold = false, bool italic = false)
    {
        var ft = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), italic ? FontStyles.Italic : FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), size, brush, 1.0);
        dc.DrawText(ft, new Point(x, y));
    }

    private static T Frozen<T>(T f) where T : Freezable { f.Freeze(); return f; }

    // ---------------------------------------------------------------- picking bars

    private int BarAt(Point p)
    {
        foreach (var sys in systems)
        {
            if (p.Y < sys.Top || p.Y >= sys.Top + sys.Height) continue;
            foreach (var bar in sys.Bars) if (p.X >= bar.X && p.X < bar.X + bar.Width) return bar.Index;
        }
        return -1;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        int bar = BarAt(e.GetPosition(this));
        if (bar < 0) return;
        if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 && selA >= 0) selB = bar;
        else selA = selB = bar;
        dragFrom = bar;
        CaptureMouse();
        DrawOverlay();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragFrom < 0 || e.LeftButton != MouseButtonState.Pressed) return;
        int bar = BarAt(e.GetPosition(this));
        if (bar >= 0 && bar != selB) { selB = bar; DrawOverlay(); }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (dragFrom < 0) return;
        ReleaseMouseCapture();
        bool click = selA == selB && selA == dragFrom;
        dragFrom = -1;
        var (a, b) = Selection;
        Picked?.Invoke(a, b);
        if (click && score != null && a >= 0) Seek?.Invoke(Math.Max(0, score.Measures[a].Start));
    }
}
