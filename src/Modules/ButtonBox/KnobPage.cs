using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// A knob page, drawn here and sent to the knob as a picture (240 × 240), in the look chosen for it (the ButtonBox
/// repo's <c>scripts/knob_mockups.py</c>, v3): black, a thin ring from cyan to navy with a navy ring inside it, a red
/// half-disc on the ring where this page is among the others, the profile's icon, its name, the line under
/// it, a dot per page, and PRESS TO LOAD (ACTIVE on the one in use; 4.34.0h: no PROFILES on top), and each function page of the profile in use. Segoe UI Black / Bold stand in for Nunito.
/// </summary>
internal static class KnobPage
{
    public const int Size = 240;

    private static readonly Color Acc = Color.FromRgb(255, 48, 32), Sec = Color.FromRgb(30, 178, 230),
        RingA = Color.FromRgb(30, 178, 230), RingB = Color.FromRgb(12, 70, 160), Inner = Color.FromRgb(10, 52, 120),
        White = Color.FromRgb(240, 240, 240), Grey = Color.FromRgb(110, 110, 110), Dim = Color.FromRgb(60, 60, 60);

    private const double RingR = 113, RingW = 3.2, RingAAt = -60, DiscR = 20.25, C = Size / 2.0;

    private static readonly Typeface Black = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);
    private static readonly Typeface Bold = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    /// <summary>Where page <paramref name="index"/> of <paramref name="count"/> sits on the ring (degrees clockwise
    /// from 12 o'clock): 60° apart, closer when there are more than 4, centred on the top. (4.34.0zh) Never below 9 and 3
    /// o'clock.</summary>
    public static double Angle(int index, int count) =>
        count < 2 ? 0 : (index - (count - 1) / 2.0) * Math.Min(60, 180.0 / (count - 1));

    /// <summary>A profile's page among the profiles (the knob's home): its name (as typed), its subtext, PRESS TO LOAD
    /// or ACTIVE.</summary>
    public static BitmapSource Render(BoxProfile p, int index, int count, bool inUse) =>
        Page("", p.KnobIcon, p.Name, p.KnobCaption, index, count, d =>
        {
            if (inUse) Spaced(d, "ACTIVE", 120, 203, 9, Acc, 1.0);
            else Spaced(d, "PRESS TO LOAD", 120, 203, 9, Grey, 1.0);
        });

    /// <summary>One of the profile in use's functions: the profile's name on top, the function's icon, name and subtext
    /// (PRESS or PRESS TO ADJUST when there's none), and the HOME button (touched, back to the profiles).</summary>
    public static BitmapSource RenderFunction(BoxProfile p, KnobFunction f, int index, int count) =>
        Page(p.Name.ToUpperInvariant(), f.Icon, f.Name, f.Subtext ?? (f.Dial ? "Press to adjust" : "Press"), index, count, d =>
        {
            var pill = new Rect(120 - 30, 213 - 10, 60, 20);
            d.DrawRoundedRectangle(null, new Pen(Brush(Sec), 1.4), pill, 10, 10);
            Spaced(d, "HOME", 120, 213, 8.5, Sec, 1.0);
        });

    private static BitmapSource Page(string caption, string? iconName, string title, string? subtext, int index, int count, Action<DrawingContext> bottom)
    {
        var visual = new DrawingVisual();
        using (var d = visual.RenderOpen())
        {
            d.DrawRectangle(Brushes.Black, null, new Rect(0, 0, Size, Size));
            Ring(d, Angle(index, count));
            if (caption.Length > 0) Spaced(d, Fit(caption, 9.5, Bold, 150), 120, 40, 9.5, Sec, 1.6);
            if (IconLibrary.GeometryOf(iconName) is { } icon && !icon.IsEmpty())
            {
                d.PushTransform(new MatrixTransform(54 / 24.0, 0, 0, 54 / 24.0, 120 - 27, 86 - 27));
                d.DrawGeometry(Brush(Sec), null, icon);
                d.Pop();
            }
            double size = 30;
            while (size > 8 && Text(title, size, Black, White).WidthIncludingTrailingWhitespace > 176) size--;
            Centred(d, Text(title, size, Black, White), 120, 140);
            if (!string.IsNullOrWhiteSpace(subtext)) Spaced(d, Fit(subtext.ToUpperInvariant(), 10, Bold, 170), 120, 162, 10, Sec, 1.0);
            Dots(d, 182, count, index);
            bottom(d);
            if (index > 0) Centred(d, Text("<", 16, Black, Dim), 32, 120);
            if (index < count - 1) Centred(d, Text(">", 16, Black, Dim), 208, 120);
        }
        var bmp = new RenderTargetBitmap(Size, Size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }

    // (4.34.0h) the name of what was just pressed, over the icon: the knob's rectangle for it (firmware 1.9)
    public const int NameX = 40, NameY = 52, NameW = 160, NameH = 66;
    private static readonly Typeface Light = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Light, FontStretches.Normal);

    /// <summary>
    /// (4.34.0h) A name as the knob fades it in over the icon (<see cref="NameX"/>…): the letters' coverage, 0–255 per
    /// pixel of the rectangle, as runs (count 1–255, coverage). Segoe UI Light (the title's family, thin), 20 px or less
    /// to fit, its capitals centred halfway between the top and the profile's name. (4.34.0za) Each word on a line of its
    /// own, every line centred, the lines together centred there.
    /// </summary>
    public static byte[] NameRuns(string name)
    {
        var words = name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) words = new[] { name };
        double size = 20;
        static double Spacing(double sz) => Light.FontFamily.LineSpacing * sz * 0.92;
        while (size > 10 && (words.Max(w => Text(w, size, Light, White).WidthIncludingTrailingWhitespace) > NameW - 8
            || (words.Length - 1) * Spacing(size) + Light.CapsHeight * size + 0.25 * size > NameH - 2)) size--;
        double line = Spacing(size), caps = Light.CapsHeight * size, capsMid = 92 - NameY;
        // the first line's baseline: the capitals of the first to the last line's baseline centred on capsMid, in the rectangle
        double first = capsMid - (words.Length - 1) * line / 2 + caps / 2;
        first = Math.Min(first, NameH - 0.25 * size - (words.Length - 1) * line);
        first = Math.Max(first, caps + 1);
        var visual = new DrawingVisual();
        using (var d = visual.RenderOpen())
            for (int k = 0; k < words.Length; k++)
            {
                var t = Text(Fit(words[k], size, Light, NameW - 8), size, Light, White);
                d.DrawText(t, new Point(NameW / 2.0 - t.WidthIncludingTrailingWhitespace / 2, first + k * line - t.Baseline));
            }
        var bmp = new RenderTargetBitmap(NameW, NameH, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        var px = new byte[NameW * NameH * 4];
        bmp.CopyPixels(px, NameW * 4, 0);
        using var o = new MemoryStream();
        int run = 0;
        byte last = 0;
        for (int i = 0; i < NameW * NameH; i++)
        {
            byte a = px[i * 4 + 3];
            if (run > 0 && (a != last || run == 255)) { o.WriteByte((byte)run); o.WriteByte(last); run = 0; }
            last = a;
            run++;
        }
        o.WriteByte((byte)run);
        o.WriteByte(last);
        return o.ToArray();
    }

    /// <summary>The text, cut short with … to fit a width.</summary>
    private static string Fit(string s, double size, Typeface face, double width)
    {
        if (Text(s, size, face, White).WidthIncludingTrailingWhitespace * 1.15 <= width) return s;
        while (s.Length > 1 && Text(s + "…", size, face, White).WidthIncludingTrailingWhitespace * 1.15 > width) s = s[..^1];
        return s.TrimEnd() + "…";
    }

    /// <summary>The picture as the knob takes it: runs of one colour, each a count (2 bytes, little-endian) and an
    /// RGB565 colour (2 bytes, big-endian, as the panel takes it).</summary>
    public static byte[] Runs(BitmapSource bmp)
    {
        var px = new byte[Size * Size * 4];
        bmp.CopyPixels(px, Size * 4, 0);
        using var o = new MemoryStream();
        int run = 0;
        ushort last = 0;
        for (int i = 0; i < Size * Size; i++)
        {
            int b = px[i * 4], g = px[i * 4 + 1], r = px[i * 4 + 2];
            var c = (ushort)((r >> 3) << 11 | (g >> 2) << 5 | b >> 3);
            if (run > 0 && (c != last || run == ushort.MaxValue)) { Write(o, run, last); run = 0; }
            last = c;
            run++;
        }
        Write(o, run, last);
        return o.ToArray();
    }

    private static void Write(Stream o, int run, ushort c)
    {
        o.WriteByte((byte)run);
        o.WriteByte((byte)(run >> 8));
        o.WriteByte((byte)(c >> 8));
        o.WriteByte((byte)c);
    }

    // ---- drawing (device pixels; angles clockwise from 12 o'clock) ----

    private static Point Polar(double r, double deg)
    {
        double a = deg * Math.PI / 180;
        return new Point(C + r * Math.Sin(a), C - r * Math.Cos(a));
    }

    private static Color Lerp(Color a, Color b, double t) =>
        Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    private static Brush Brush(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static void Ring(DrawingContext d, double bump)
    {
        d.DrawEllipse(null, new Pen(Brush(Inner), 1.4), new Point(C, C), RingR - 7, RingR - 7);
        // the gradient ring: a short arc per degree, each its own colour
        for (int a = 0; a < 360; a++)
        {
            double t = (1 - Math.Cos((a + 0.5 - RingAAt) * Math.PI / 180)) / 2;
            var pen = new Pen(Brush(Lerp(RingA, RingB, t)), RingW) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            var g = new StreamGeometry();
            using (var s = g.Open())
            {
                s.BeginFigure(Polar(RingR, a), false, false);
                s.ArcTo(Polar(RingR, a + 1.2), new Size(RingR, RingR), 0, false, SweepDirection.Clockwise, true, false);
            }
            d.DrawGeometry(null, pen, g);
        }
        // the marker: a disc on the ring line, its outer half cut off at the ring's outer edge
        double outer = RingR + RingW / 2;
        d.PushClip(new EllipseGeometry(new Point(C, C), outer, outer));
        d.DrawEllipse(Brush(Acc), null, Polar(RingR, bump), DiscR, DiscR);
        d.Pop();
    }

    private static FormattedText Text(string s, double size, Typeface face, Color c) =>
        new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, size, Brush(c), 1.0);

    private static void Centred(DrawingContext d, FormattedText t, double x, double y) =>
        d.DrawText(t, new Point(x - t.WidthIncludingTrailingWhitespace / 2, y - t.Height / 2));

    /// <summary>Letter-spaced capitals, centred.</summary>
    private static void Spaced(DrawingContext d, string s, double x, double y, double size, Color c, double spacing)
    {
        var letters = s.Select(ch => Text(ch.ToString(), size, Bold, c)).ToList();
        double total = letters.Sum(l => l.WidthIncludingTrailingWhitespace) + spacing * (letters.Count - 1);
        double cx = x - total / 2;
        foreach (var l in letters)
        {
            d.DrawText(l, new Point(cx, y - l.Height / 2));
            cx += l.WidthIncludingTrailingWhitespace + spacing;
        }
    }

    private static void Dots(DrawingContext d, double y, int n, int active)
    {
        if (n < 2) return;
        double gap = Math.Min(10, 120.0 / (n - 1));
        double x0 = C - gap * (n - 1) / 2;
        for (int i = 0; i < n; i++)
        {
            double r = i == active ? 3.2 : 2.4;
            d.DrawEllipse(Brush(i == active ? Acc : Grey), null, new Point(x0 + gap * i, y), r, r);
        }
    }
}
