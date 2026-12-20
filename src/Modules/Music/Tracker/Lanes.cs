using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>An instrument's loudness along the song, drawn once per size (a frozen shape) in its colour.</summary>
public sealed class Lane : FrameworkElement
{
    private readonly float[] peaks;
    private readonly Brush fill;
    private Geometry? shape;
    private Size shapeSize;

    public Lane(float[] peaks, string color)
    {
        this.peaks = peaks;
        fill = Ui.Brush(color);
        Height = 34;
        SnapsToDevicePixels = true;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var size = RenderSize;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(size));
        if (peaks.Length == 0 || size.Width < 2) return;
        if (shape == null || shapeSize != size) { shape = Make(size); shapeSize = size; }
        dc.DrawGeometry(fill, null, shape);
    }

    /// <summary>The outline: the loudest of each pixel's share, above and below the middle (a little curve: quiet parts show).</summary>
    private Geometry Make(Size size)
    {
        int w = (int)size.Width;
        double mid = size.Height / 2, h = mid - 1;
        var top = new Point[w];
        for (int x = 0; x < w; x++)
        {
            int a = (int)((long)x * peaks.Length / w), b = Math.Max(a + 1, (int)((long)(x + 1) * peaks.Length / w));
            float m = 0;
            for (int i = a; i < b && i < peaks.Length; i++) m = Math.Max(m, peaks[i]);
            top[x] = new Point(x, mid - Math.Sqrt(Math.Min(1, m)) * h);
        }
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(0, mid), true, true);
            c.PolyLineTo(top, false, false);
            var bottom = new Point[w];
            for (int x = 0; x < w; x++) bottom[x] = new Point(w - 1 - x, 2 * mid - top[w - 1 - x].Y);
            c.PolyLineTo(bottom, false, false);
        }
        g.Freeze();
        return g;
    }
}

/// <summary>
/// Drawn over the lanes: the part looped (shaded), its ends, and where it's playing (a line). A click moves the play
/// position there; a drag marks the part to loop.
/// </summary>
public sealed class Timeline : FrameworkElement
{
    private double duration, position, loopStart = -1, loopEnd = -1;
    private bool loop;
    private Point? down;
    private bool dragging;

    /// <summary>Clicked at this time (s).</summary>
    public event Action<double>? Seek;
    /// <summary>Dragged over from this time to that (s).</summary>
    public event Action<double, double>? Marked;

    public Timeline()
    {
        Cursor = Cursors.IBeam;
        Focusable = false;
    }

    public void Set(double duration, double position, double loopStart, double loopEnd, bool loop)
    {
        if (duration == this.duration && position == this.position && loopStart == this.loopStart && loopEnd == this.loopEnd && loop == this.loop) return;
        this.duration = duration;
        this.position = position;
        this.loopStart = loopStart;
        this.loopEnd = loopEnd;
        this.loop = loop;
        InvalidateVisual();
    }

    private double X(double t) => duration <= 0 ? 0 : t / duration * ActualWidth;
    private double TimeAt(double x) => duration <= 0 ? 0 : Math.Clamp(x / Math.Max(1, ActualWidth), 0, 1) * duration;

    protected override void OnRender(DrawingContext dc)
    {
        var size = RenderSize;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(size));
        if (duration <= 0) return;
        if (loopStart >= 0 && loopEnd > loopStart)
        {
            double a = X(loopStart), b = X(loopEnd);
            var accent = (TryFindResource("AccentBrush") as SolidColorBrush)?.Color ?? Colors.DodgerBlue;
            dc.DrawRectangle(Ui.Brush(Color.FromArgb((byte)(loop ? 0x38 : 0x18), accent.R, accent.G, accent.B)), null, new Rect(a, 0, Math.Max(1, b - a), size.Height));
            var edge = Ui.Pen(Ui.Brush(Color.FromArgb((byte)(loop ? 0xC0 : 0x60), accent.R, accent.G, accent.B)), 1);
            dc.DrawLine(edge, new Point(a, 0), new Point(a, size.Height));
            dc.DrawLine(edge, new Point(b, 0), new Point(b, size.Height));
        }
        double p = Math.Round(X(position)) + 0.5;
        dc.DrawLine(Ui.Pen(TryFindResource("TextBrush") as Brush ?? Brushes.White, 1.5), new Point(p, 0), new Point(p, size.Height));
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        down = e.GetPosition(this);
        dragging = false;
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (down is not { } d || !IsMouseCaptured) return;
        var now = e.GetPosition(this);
        if (!dragging && Math.Abs(now.X - d.X) < 5) return;
        dragging = true;
        double a = TimeAt(Math.Min(d.X, now.X)), b = TimeAt(Math.Max(d.X, now.X));
        Set(duration, position, a, b, true);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (down is not { } d) return;
        ReleaseMouseCapture();
        down = null;
        var now = e.GetPosition(this);
        if (dragging) Marked?.Invoke(TimeAt(Math.Min(d.X, now.X)), TimeAt(Math.Max(d.X, now.X)));
        else Seek?.Invoke(TimeAt(now.X));
        dragging = false;
        e.Handled = true;
    }
}
