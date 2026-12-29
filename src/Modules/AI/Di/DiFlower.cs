using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace DaisysApp.Applets.AI;

/// <summary>What DI is doing.</summary>
internal enum DiState { Ready, Listening, Hearing, Thinking, Searching, Answering, Speaking, Asking, Error }

/// <summary>
/// DI's daisy: two rings of clear crystal petals round a cut gem, drawn over whatever is behind it. What it's doing moves
/// it: at rest it's still (and costs nothing: its timer stops); listening it opens wide and follows your voice; working
/// out what you said it closes to a bud; thinking its petals stretch and bend in waves; searching it spins as a pinwheel;
/// speaking it ripples; asking you something it breathes, amber; a problem makes it droop. It eases from one to the next.
/// </summary>
internal sealed class DiFlower : FrameworkElement
{
    private const int Petals = 12;
    private readonly DispatcherTimer timer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private double last, spin, wave;
    private DiState state;
    private Shape now = Of(DiState.Ready);
    private double voice;

    /// <summary>How the flower stands: how long and wide its petals are, how far each bends one way (pinwheel), droops,
    /// and how much they stretch and sway in waves; how fast it turns and the waves run; its colour and how strong.</summary>
    private readonly record struct Shape(double Length, double Width, double Bend, double Droop, double Stretch, double Sway, double Spin, double Pace,
        double R, double G, double B, double Tint)
    {
        public static Shape Mix(Shape a, Shape b, double t)
        {
            double M(double x, double y) => x + (y - x) * t;
            return new(M(a.Length, b.Length), M(a.Width, b.Width), M(a.Bend, b.Bend), M(a.Droop, b.Droop), M(a.Stretch, b.Stretch), M(a.Sway, b.Sway),
                M(a.Spin, b.Spin), M(a.Pace, b.Pace), M(a.R, b.R), M(a.G, b.G), M(a.B, b.B), M(a.Tint, b.Tint));
        }

        public bool Near(Shape b) => Math.Abs(Length - b.Length) + Math.Abs(Width - b.Width) + Math.Abs(Bend - b.Bend) + Math.Abs(Droop - b.Droop)
            + Math.Abs(Stretch - b.Stretch) + Math.Abs(Sway - b.Sway) + Math.Abs(Spin - b.Spin) + Math.Abs(Tint - b.Tint) < 0.01;
    }

    /// <summary>A state's colour (its glow, gem and petals).</summary>
    public static Color ColourOf(DiState s) => s switch
    {
        DiState.Listening => Color.FromRgb(0x4A, 0xE3, 0xA8),
        DiState.Hearing or DiState.Thinking => Color.FromRgb(0xA9, 0x7C, 0xFF),
        DiState.Searching => Color.FromRgb(0xFF, 0xA2, 0x5A),
        DiState.Answering or DiState.Speaking => Color.FromRgb(0x5C, 0xC8, 0xFF),
        DiState.Asking => Color.FromRgb(0xFF, 0xD2, 0x4A),
        DiState.Error => Color.FromRgb(0xFF, 0x6B, 0x66),
        _ => Color.FromRgb(0xCF, 0xE6, 0xFF),
    };

    private static Shape Of(DiState s)
    {
        var c = ColourOf(s);
        Shape With(double length, double width, double bend = 0, double droop = 0, double stretch = 0, double sway = 0, double spin = 0, double pace = 1, double tint = 0.75) =>
            new(length, width, bend, droop, stretch, sway, spin, pace, c.R, c.G, c.B, tint);
        return s switch
        {
            DiState.Listening => With(0.90, 1.12, stretch: 0.03, pace: 3),
            DiState.Hearing => With(0.56, 0.95, bend: 0.10, stretch: 0.10, spin: 0.5, pace: 4),
            DiState.Thinking => With(0.84, 1.0, bend: 0.06, stretch: 0.17, sway: 0.20, spin: 0.35, pace: 2.6),
            DiState.Searching => With(0.86, 0.9, bend: 0.30, stretch: 0.08, sway: 0.05, spin: 1.7, pace: 3.4),
            DiState.Answering => With(0.90, 1.05, bend: 0.04, stretch: 0.10, sway: 0.06, spin: 0.2, pace: 4),
            DiState.Speaking => With(0.90, 1.08, stretch: 0.10, pace: 7),
            DiState.Asking => With(0.88, 1.1, stretch: 0.07, pace: 2.5),
            DiState.Error => With(0.80, 0.85, droop: 0.30),
            _ => With(0.88, 1.0, tint: 0.35),
        };
    }

    public DiFlower()
    {
        IsHitTestVisible = false;
        timer.Tick += (_, _) => Step(Math.Min(0.1, clock.Elapsed.TotalSeconds - last));
        IsVisibleChanged += (_, _) => Run();
    }

    public DiState State
    {
        get => state;
        set { if (state == value) return; state = value; Run(); }
    }

    /// <summary>How loud you are, 0–1 (while it listens).</summary>
    public Func<double>? Loudness { get; set; }

    private void Run()
    {
        if (!IsVisible) { timer.Stop(); return; }
        if (timer.IsEnabled) return;
        last = clock.Elapsed.TotalSeconds;
        timer.Start();
    }

    /// <summary>Moves it on by <paramref name="dt"/> seconds.</summary>
    internal void Step(double dt)
    {
        last = clock.Elapsed.TotalSeconds;
        var to = Of(state);
        now = Shape.Mix(now, to, 1 - Math.Exp(-dt * 5));
        spin = (spin + now.Spin * dt) % (2 * Math.PI);
        wave += now.Pace * dt;
        double loud = state == DiState.Listening ? Loudness?.Invoke() ?? 0 : 0;
        voice += (loud - voice) * (1 - Math.Exp(-dt * (loud > voice ? 25 : 8)));
        // (at rest: drawn once more as it should stand, and no more until something happens)
        if (state is DiState.Ready or DiState.Error && now.Near(to) && voice < 0.01) { now = to; voice = 0; timer.Stop(); }
        InvalidateVisual();
    }

    private static Color C(double a, double r, double g, double b) =>
        Color.FromArgb((byte)Math.Clamp(a, 0, 255), (byte)Math.Clamp(r, 0, 255), (byte)Math.Clamp(g, 0, 255), (byte)Math.Clamp(b, 0, 255));

    /// <summary>White taken towards the state's colour, by its tint × <paramref name="much"/>.</summary>
    private Color Glass(double alpha, double much)
    {
        double t = Math.Clamp(now.Tint * much, 0, 1);
        return C(alpha, 255 + (now.R - 255) * t, 255 + (now.G - 255) * t, 255 + (now.B - 255) * t);
    }

    private static T Frozen<T>(T f) where T : Freezable { f.Freeze(); return f; }

    protected override void OnRender(DrawingContext dc)
    {
        double r = Math.Min(ActualWidth, ActualHeight) / 2;
        if (r < 6) return;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);

        // the light it gives off
        var glow = new RadialGradientBrush { GradientStops = { new(Glass(70 * (0.5 + now.Tint) + 90 * voice, 1), 0), new(Glass(26 * (0.5 + now.Tint), 1), 0.45), new(Glass(0, 1), 1) } };
        dc.DrawEllipse(Frozen(glow), null, c, r, r);

        dc.PushTransform(Frozen(new TranslateTransform(c.X, c.Y)));
        Ring(dc, r, 1.0, Math.PI / Petals, 0.75, 1.7);
        Ring(dc, r, 0.80, 0, 1.0, 0);
        Gem(dc, r * (0.20 + 0.05 * voice));
        dc.Pop();
    }

    /// <summary>A ring of petals, each its own length and bend.</summary>
    private void Ring(DrawingContext dc, double r, double size, double turn, double strength, double offset)
    {
        for (int i = 0; i < Petals; i++)
        {
            double at = i * 2 * Math.PI / Petals, angle = at + turn + spin;
            double ripple = Math.Sin(wave + offset + at * (state == DiState.Speaking ? 0 : 3)) * now.Stretch;
            double heard = voice * (0.10 + 0.08 * Math.Sin(wave * 3 + at * 5));
            double length = r * Math.Min(0.99, size * now.Length * (1 + ripple) + heard * size);
            double bend = r * (now.Bend + now.Sway * Math.Sin(wave * 0.8 + offset + at * 2) + now.Droop * Math.Sin(angle));
            double width = r * 0.125 * size * now.Width * (1 - ripple * 0.7);
            Petal(dc, angle, r * 0.13, length, width, bend, strength, at);
        }
    }

    private void Petal(DrawingContext dc, double angle, double from, double to, double width, double bend, double strength, double hue)
    {
        double len = to - from;
        // (drawn pointing up, then turned to its place)
        Point P(double x, double along, double bent) => new(x * width + bent * bend, -(from + along * len));
        Point foot = P(0, 0, 0), tip = P(0, 1, 1);
        Point l1 = P(-0.75, 0.30, 0.10), l2 = P(-1.75, 0.97, 0.80), r1 = P(0.75, 0.30, 0.10), r2 = P(1.75, 0.97, 0.80);
        Point m1 = P(0.12, 0.33, 0.12), m2 = P(0.05, 0.70, 0.60);

        var whole = new StreamGeometry();
        using (var g = whole.Open())
        {
            g.BeginFigure(foot, true, true);
            g.BezierTo(l1, l2, tip, true, true);
            g.BezierTo(r2, r1, foot, true, true);
        }
        whole.Freeze();
        var facet = new StreamGeometry();
        using (var g = facet.Open())
        {
            g.BeginFigure(foot, true, true);
            g.BezierTo(m1, m2, tip, false, true);
            g.BezierTo(r2, r1, foot, false, true);
        }
        facet.Freeze();
        var shine = new StreamGeometry();
        using (var g = shine.Open())
        {
            g.BeginFigure(P(-0.42, 0.42, 0.22), false, false);
            g.BezierTo(P(-0.75, 0.62, 0.42), P(-0.78, 0.80, 0.66), P(-0.40, 0.90, 0.84), true, true);
        }
        shine.Freeze();

        // (cut glass splits the light: a little ice blue, rose and violet, round the flower)
        double rose = 14 * Math.Sin(hue), ice = 14 * Math.Sin(hue + 2.1);
        Color Prism(double alpha, double much) { var x = Glass(alpha * strength, much); return C(x.A, x.R - 12 + rose, x.G - 14 + ice * 0.4, x.B + 6); }

        dc.PushTransform(Frozen(new RotateTransform(angle * 180 / Math.PI)));
        var up = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = foot, EndPoint = tip,
            GradientStops = { new(Prism(120, 1.0), 0), new(Prism(38, 0.7), 0.45), new(Prism(58, 0.5), 0.75), new(Prism(150, 0.35), 1) } };
        // a dark hairline outside the rim, so the glass shows over something bright too
        dc.DrawGeometry(null, Frozen(new Pen(Frozen(new SolidColorBrush(C(46 * strength, 10, 20, 45))), 2.6)), whole);
        dc.DrawGeometry(Frozen(up), null, whole);
        dc.DrawGeometry(Frozen(new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = foot, EndPoint = tip,
            GradientStops = { new(Prism(70, 1.0), 0), new(Prism(16, 0.8), 0.6), new(Prism(80, 0.4), 1) } }), null, facet);
        var rim = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = foot, EndPoint = tip,
            GradientStops = { new(Prism(90, 0.9), 0), new(Prism(150, 0.6), 0.6), new(Prism(245, 0.2), 1) } };
        dc.DrawGeometry(null, Frozen(new Pen(Frozen(rim), 1.1)), whole);
        dc.DrawGeometry(null, Frozen(new Pen(Frozen(new SolidColorBrush(C(200 * strength, 255, 255, 255))), Math.Max(0.8, width * 0.14))
            { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }), shine);
        dc.Pop();
    }

    /// <summary>The heart: a round-cut gem in the state's colour, its facets catching the light as it turns.</summary>
    private void Gem(DrawingContext dc, double r)
    {
        var o = new Point(0, 0);
        dc.DrawEllipse(Frozen(new RadialGradientBrush { GradientStops = { new(Glass(150, 1.2), 0), new(Glass(90, 1.2), 0.6), new(Glass(0, 1.2), 1) } }), null, o, r * 1.5, r * 1.5);
        dc.DrawEllipse(Frozen(new RadialGradientBrush { GradientOrigin = new Point(0.35, 0.3), Center = new Point(0.45, 0.42),
            GradientStops = { new(Glass(225, 0.45), 0), new(Glass(185, 1.1), 0.6), new(Glass(215, 1.4), 1) } }),
            Frozen(new Pen(Frozen(new SolidColorBrush(C(190, 255, 255, 255))), 1)), o, r, r);
        const int cuts = 9;
        for (int i = 0; i < cuts; i++)
        {
            double a = i * 2 * Math.PI / cuts - spin * 0.6, b = a + 2 * Math.PI / cuts;
            // (lit from the top left)
            double light = Math.Cos((a + b) / 2 + Math.PI * 0.75);
            var g = new StreamGeometry();
            using (var x = g.Open())
            {
                x.BeginFigure(new Point(Math.Cos(a) * r, Math.Sin(a) * r), true, true);
                x.LineTo(new Point(Math.Cos(b) * r, Math.Sin(b) * r), false, false);
                x.LineTo(new Point(Math.Cos((a + b) / 2) * r * 0.5, Math.Sin((a + b) / 2) * r * 0.5), true, false);
            }
            g.Freeze();
            dc.DrawGeometry(Frozen(new SolidColorBrush(light > 0 ? C(95 * light, 255, 255, 255) : C(-60 * light, now.R * 0.3, now.G * 0.3, now.B * 0.4))),
                Frozen(new Pen(Frozen(new SolidColorBrush(C(80, 255, 255, 255))), 0.6)), g);
        }
        dc.DrawEllipse(Frozen(new SolidColorBrush(C(210, 255, 255, 255))), null, new Point(-r * 0.34, -r * 0.38), r * 0.17, r * 0.11);
    }
}
